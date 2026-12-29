using Avalonia;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        private static uint Shade(uint c,int n)
        {
            uint Adjust(int shift)=>(uint)Math.Clamp((int)((c>>shift)&255)*n/100,0,255)<<shift;
            return 0xff000000u|Adjust(0)|Adjust(8)|Adjust(16);
        }

        // One contour for the road and the little fillets on the other side
        // of a bend. The capsule keeps diagonal one-cell trails connected.
        private uint RoadInk(int x,int y,double d,uint edge)
        {
            int i=(y&15)*16+(x&15),phase=((x>>4)^(y>>4))&1;
            var material=_w._openPicture.TilePictures.GetValueOrDefault(198);
            uint soil=material?[phase==0?i:i^15]??_atlas.Colors[2][7];
            int grain=((x*17+y*47+x*y*13+phase*7)^(x*3+y*5))&31;
            d+=(grain-15)*.023;
            return d<.6 ? edge : d<1.35 ? Shade(edge,81) : d<2.2 ? Shade(edge,67) :
                d<2.8 ? Shade(soil,83) : soil;
        }
        private int PathBlend(PixelPoint p,HashSet<PixelPoint> shape,int under,Contour road,int climate=-1,bool fringe=false)
        {
            var ground=GroundPixels(under);
            var pixels=new uint[256];
            // The road retains the native dirt grain. Use a local stone or
            // earth sample for the darker and drier palettes.
            var tint=climate>=8?ShadowFloor(climate switch{8=>10,9=>11,10=>12,12=>15,_=>14},5):
                climate is 4 or 5 or 6?SurfaceArt(climate switch{4=>17,5=>14,_=>16},0):null;
            int amount=climate>=8?58:climate==4?36:23;
            bool left=shape.Contains(new(p.X-1,p.Y)),right=shape.Contains(new(p.X+1,p.Y)),
                north=shape.Contains(new(p.X,p.Y-1)),south=shape.Contains(new(p.X,p.Y+1));
            Span<bool> corner=stackalloc bool[4];
            for(int k=0;k<4;k++)
            {
                int dx=(k&1)*2-1,dy=(k&2)-1;
                corner[k]=shape.Contains(new(p.X+dx,p.Y+dy)) && !shape.Contains(new(p.X+dx,p.Y)) && !shape.Contains(new(p.X,p.Y+dy));
            }
            for(int y=0;y<16;y++)for(int x=0;x<16;x++)
            {
                int i=y*16+x;
                int wx=p.X*16+x,wy=p.Y*16+y;
                double d=road.Sample(wx,wy).d;
                if(climate>=0 && !fringe)
                {
                    // Broad smoothing must not erase the centre of a trail
                    // that narrows down to one cell between two banks.
                    double xdist=(x<8?left:right)?0:Math.Abs(x-7.5);
                    double ydist=(y<8?north:south)?0:Math.Abs(y-7.5);
                    double stem=Math.Min(xdist*xdist+(y-7.5)*(y-7.5),ydist*ydist+(x-7.5)*(x-7.5));
                    if(stem<36)d=Math.Max(d,6-Math.Sqrt(stem));
                }
                if(!fringe && corner[(x>>3)+2*(y>>3)])
                    d=Math.Max(d,5.4-.707*Math.Abs(Math.Abs(x-7.5)-Math.Abs(y-7.5)));
                uint edge=ground!=null && (ground[i]>>24)==255?ground[i]:_atlas.Colors[2][6];
                pixels[i]=RoadInk(wx,wy,d,edge);
                if(tint!=null && d>=2.2)pixels[i]=Tint(pixels[i],climate>=8?tint[119]:tint[i],amount);
            }
            return fringe && ground!=null && pixels.AsSpan().SequenceEqual(ground)?under:Variant(pixels);
        }

        // The contour extends beyond the logical road at inside bends. Sample
        // that same curve on dry ground without widening the route or collision.
        private void FinishRoadEdges(HashSet<PixelPoint> paths,HashSet<PixelPoint> net,Contour contour,
            Func<PixelPoint,bool> allowed,Func<PixelPoint,int> climate)
        {
            var seen=new HashSet<PixelPoint>();
            foreach(var cell in paths)
            foreach(var step in Steps)
            {
                var p=new PixelPoint(cell.X+step.X,cell.Y+step.Y);
                if(!InField(p) || net.Contains(p) || !seen.Add(p) || !allowed(p))continue;
                if(!(net.Contains(new(p.X-1,p.Y)) || net.Contains(new(p.X+1,p.Y))) ||
                   !(net.Contains(new(p.X,p.Y-1)) || net.Contains(new(p.X,p.Y+1))))continue;
                var m=RouteMark(p)??new(SourceMap[p.Y,p.X],0);
                if(m.Terrain is not (null or "wild:soil") || m.Stamp!=null || m.Crossing!=null ||
                    m.Cascade!=null || m.Design!=null || m.Detail>=0 || m.Crown>=0 || SourceTop[p.Y,p.X]>=0)continue;
                int tile=PathBlend(p,net,m.Tile,contour,climate(p),fringe:true);
                if(tile!=m.Tile)Output[p]=m with {Tile=tile,Terrain="wild:soil"};
            }
        }

        private void RoundPathGaps(HashSet<PixelPoint> zone,Func<PixelPoint,string> land,
            Func<PixelPoint,bool> editable, Func<PixelPoint,uint[]> canvas)
        {
            bool Road(int x,int y)=>land(new(x,y))=="auto:path";
            var road=new Contour(Road,true);
            foreach(var p in zone)
            {
                int x=p.X,y=p.Y;
                var mark=Output.GetValueOrDefault(p)??_known.GetValueOrDefault(p);
                bool region=mark?.Biome>0 && mark.Terrain is null or "wild:soil";
                if(!editable(p) || !region && (land(p)!=null || !_ground.Contains(mark?.Tile??_w.Painted[y,x]))
                    || !(Road(x-1,y)||Road(x+1,y)) || !(Road(x,y-1)||Road(x,y+1)))continue;
                for(int j=0;j<16;j++)for(int i=0;i<16;i++)
                {
                    int wx=x*16+i,wy=y*16+j;
                    double d=road.Sample(wx,wy).d;
                    uint under=region?GroundPixels(mark.Tile)[j*16+i]:_atlas.Colors[2][6];
                    uint c=RoadInk(wx,wy,d,under);
                    if(c!=under)canvas(p)[j*16+i]=c;
                }
            }
        }

        private sealed class Prop
        {
            internal string Key;
            internal bool Tree;
            internal bool Fragment;
            internal int Base;
            internal List<PixelPoint> Cells=new();
        }
        private List<Prop> _propsOnMap;
        private Dictionary<PixelPoint,DecorBook.Mark> _known;
        private int Fallback => Has(52) && _ground.Contains(52)?52:_base;

        // The game's trees, bushes and rocks of several tiles, trees first, the largest first.
        private IEnumerable<int[,]> NativeStamps()=>
            _trees.Concat(_shrubs).Concat(_w._openPicture.Objects.Where(o=>o.Kind=="Trees & big things" || o.Kind=="Bushes & rocks").Select(o=>o.Stamp))
                .Where(a=>a.Length>1 && a.Length<=64).Distinct().OrderByDescending(a=>_trees.Contains(a)).ThenByDescending(a=>a.Length);

        private void FindProps()
        {
            var map=_w.Painted;
            _known=new();
            _propsOnMap=new();
            if(_w._decor.Depth.TryGetValue(_w.DepthKey,out var saved))
                foreach(var (key,m) in saved)
                {
                    var p=new PixelPoint(key&65535,key>>16);
                    if((uint)p.X<_width && (uint)p.Y<_height && map[p.Y,p.X]==m.Tile)_known[p]=m;
                }
            var taken=new HashSet<PixelPoint>();
            // A stable stamp identifier keeps adjacent trees with the same
            // baseline distinct, even when several have already been clipped.
            foreach(var group in _known.Where(k=>k.Value.Stamp!=null).GroupBy(k=>k.Value.Stamp))
            {
                // Buildings have an upper panel at every cell, but never grow
                // roots or lose a corner when a neighbouring bank is redrawn.
                if(group.Any(k=>k.Value.Design!=null)){taken.UnionWith(group.Select(k=>k.Key));continue;}
                var prop=new Prop { Key=group.Key,Base=group.Max(k=>k.Value.Foot),Cells=group.Select(k=>k.Key).ToList() };
                prop.Tree=group.Any(k=>k.Value.Crown>=0) || _trees.Any(a=>group.Any(k=>k.Value.Tile==a[0,0]));
                taken.UnionWith(prop.Cells); _propsOnMap.Add(prop);
            }
            // Projects saved before stamp identities: match exact patterns.
            // For a damaged tree require a matching saved foot and an overlap
            // with tagged terrain at the missing squares.
            foreach(var a in NativeStamps())
            {
                int h=a.GetLength(0),w=a.GetLength(1);
                bool tree=_trees.Contains(a);
                var parts=new List<(int x,int y,int id)>();
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(a[y,x]>=0)parts.Add((x,y,a[y,x]));
                if(parts.Count<2)continue;
                var first=parts[0];
                for(int y=0;y<=_height-h;y++)for(int x=0;x<=_width-w;x++)
                {
                    if(map[y+first.y,x+first.x]!=first.id && (!tree || !_known.ContainsKey(new(x+first.x,y+first.y))))continue;
                    var match=new Prop{Key=Guid.NewGuid().ToString("N"),Tree=tree,Base=y+h};
                    bool valid=true,allMarked=true;
                    foreach(var part in parts)
                    {
                        var p=new PixelPoint(x+part.x,y+part.y);
                        if(taken.Contains(p)){valid=false;break;}
                        var m=_known.GetValueOrDefault(p);
                        if(map[p.Y,p.X]==part.id && m?.Terrain==null)
                        {
                            if(m?.Foot!=y+h)allMarked=false;
                            match.Cells.Add(p);
                        }
                        else if(tree && m?.Terrain!=null) match.Fragment=true;
                        else {valid=false;break;}
                    }
                    if(!valid || match.Cells.Count==0 || (match.Fragment && !allMarked))continue;
                    taken.UnionWith(match.Cells);_propsOnMap.Add(match);
                }
            }
        }

        private void ResolveScenery()
        {
            if(_protect.IsChecked==true && !Refining)return;
            if(_propsOnMap==null)FindProps();
            var map=_w.Painted;
            var top=_w.UpperOf(_w.OpenKey);
            var events=_w._events.Select(e=>new PixelPoint(e.X,e.Y)).ToHashSet();
            foreach(var prop in _propsOnMap)
            {
                if(PaintThroughWildTree(prop,events,top))continue;
                var hits=prop.Cells.Where(p=>Output.ContainsKey(p) && _known.GetValueOrDefault(p)?.Crown is not >=0).ToArray();
                bool repair=prop.Fragment && Refining && prop.Cells.Any(p=>
                {
                    for(int y=p.Y-1;y<=p.Y+1;y++)for(int x=p.X-1;x<=p.X+1;x++)
                        if(Matches(_known.GetValueOrDefault(new(x,y))?.Terrain))return true;
                    return false;
                });
                if(hits.Length==0 && !repair)continue;
                if(prop.Cells.Any(events.Contains))
                {
                    foreach(var p in hits)Output.Remove(p);
                    continue;
                }
                // Preserve a tree whose roots are outside the stroke. Lift
                // only the contacted leaves into transparent foreground tiles.
                int mid=prop.Cells.Min(p=>p.X)+prop.Cells.Max(p=>p.X);
                bool lift=CustomField && AutoTerrain && Blends.IsChecked==true && prop.Tree && !prop.Fragment &&
                    hits.All(p=>(p.Y!=prop.Base-2 || Math.Abs(2*p.X-mid)>1) &&
                        (top[p.Y,p.X]<0 || top[p.Y,p.X]==_known.GetValueOrDefault(p)?.Detail) &&
                        _w._openPicture.TilePictures.ContainsKey(map[p.Y,p.X]));
                foreach(var p in prop.Cells)
                {
                    var mark=_known.GetValueOrDefault(p);
                    if(lift)
                    {
                        if(!Output.TryGetValue(p,out var target))
                        {
                            if(mark?.Stamp!=prop.Key)
                                Output[p]=new(map[p.Y,p.X],prop.Base,Stamp:prop.Key,Under:mark?.Under??-1);
                            continue;
                        }
                        if(mark?.Crown>=0)continue;
                        var px=(uint[])_w._openPicture.TilePictures[map[p.Y,p.X]].Clone();
                        uint grass=_atlas.Colors[2][6];
                        for(int i=0;i<px.Length;i++)if(px[i]==grass)px[i]=0;
                        int crown=Canopy[p]=Variant(px);
                        Output[p]=target with {Stamp=prop.Key,Crown=crown};
                    }
                    else if(mark?.Crown>=0)
                    {
                        if(top[p.Y,p.X]==mark.Crown || top[p.Y,p.X]==mark.Detail)Canopy[p]=-1;
                        Output[p]=Output.GetValueOrDefault(p,mark) with {Stamp=null,Crown=-1};
                    }
                    else if(!Output.ContainsKey(p))
                    {
                        int under=mark?.Under??-1;
                        Output[p]=new(under>=0 && Has(under)?under:Fallback,0);
                    }
                }
            }
        }
    }
}
