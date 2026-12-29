using Avalonia;
using Avalonia.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        internal readonly ComboBox BlendScope=Options("Edges and details","Edges only","Paths only","Shorelines only","Ground details only");
        private bool Shuffling=>Style=="Shuffle vegetation";
        private bool Finishing=>Shuffling || Style=="Blend terrain";

        private void PlanFinish()
        {
            if(_propsOnMap==null)FindProps();
            var safe=_w._events.Select(e=>new PixelPoint(e.X,e.Y)).ToHashSet();
            ReserveCrossings(safe);
            if(_w._project.Start is {Room:null} s && s.Map==_w._open.Id)safe.Add(new(s.X,s.Y));
            foreach(var (p,m) in _known)
                if(m.Piece!=null || m.Design!=null || m.Cascade!=null || m.Crossing!=null)safe.Add(p);
            if(Shuffling)ShufflePlants(safe);
            else
            {
                int scope=BlendScope.SelectedIndex;
                if(scope is 0 or 1 or 4)RefineGround(false);
                if(scope==4)
                {
                    foreach(var p in safe)Output.Remove(p);
                    return;
                }
                var roads=_known.Where(k=>k.Value.Terrain=="auto:path" || k.Value.Ramp).Select(k=>k.Key).ToHashSet();
                var bends=new Contour((x,y)=>roads.Contains(new(x,y)),true);
                var wet=new HashSet<PixelPoint>();
                foreach(var p in _mask)
                {
                    if(safe.Contains(p) || !_known.TryGetValue(p,out var m) || m.Stamp!=null || m.Crown>=0)continue;
                    int top=SourceTop[p.Y,p.X];
                    if(top>=0 && top!=m.Detail)continue;
                    if(scope!=2 && Wet(m) && m.Bank>=0 && Steps.Any(d=>InField(new PixelPoint(p.X+d.X,p.Y+d.Y)) && !Wet(_known.GetValueOrDefault(new PixelPoint(p.X+d.X,p.Y+d.Y)))))
                        wet.Add(p);
                    if(scope==3 || m.Terrain!="auto:path" || m.Detail>=0 || m.Under<0)continue;
                    int id=PathBlend(p,roads,m.Under,bends,m.Biome>=10?9:0);
                    if(id!=m.Tile)Output[p]=m with {Tile=id};
                }
                if(wet.Count>0)
                {
                    RefreshCutBanks(safe,wet);
                    foreach(var p in Output.Keys.ToArray())
                    {
                        if(!Wet(_known.GetValueOrDefault(p)))continue;
                        // A cosmetic brush must never move the swim boundary.
                        var old=_known[p];
                        if(Output[p].Surface==old.Surface && Output[p].Detail!=old.Detail)continue;
                        Output.Remove(p);Canopy.Remove(p);
                    }
                }
            }
            foreach(var p in safe){Output.Remove(p);Canopy.Remove(p);}
        }

        private void ShufflePlants(HashSet<PixelPoint> safe)
        {
            bool Include(int kind)=>EraseKind.SelectedIndex==0 || EraseKind.SelectedIndex==kind;
            var top=SourceTop;
            bool night=(_w.LookArea&0x40)!=0 || _w._decor.WorldPairs?.Any(pair=>pair.Dark==_w._open.Id)==true;
            if(Include(1))foreach(var group in _propsOnMap)
            {
                if(!group.Tree || !group.Cells.Any(_mask.Contains) || group.Cells.Any(safe.Contains))continue;
                var cells=group.Cells.ToHashSet();
                if(cells.Any(p=>_known.GetValueOrDefault(p) is not
                    {Terrain:"wild:tree",Crown:>=0,TreeDepth:null,Plant:not (19 or Cap)} m || top[p.Y,p.X]!=m.Crown))continue;
                int left=cells.Min(p=>p.X),right=cells.Max(p=>p.X);
                if(right-left<2)continue;
                // Use the root's biome, even when the crown crosses a seam.
                // Never crop a larger variant to fit a smaller stamp.
                int width=right-left+1,first=cells.Min(p=>p.Y),height=cells.Max(p=>p.Y)-first+1;
                var root=cells.Where(Root).OrderByDescending(p=>p.Y).ThenBy(p=>p.X).FirstOrDefault();
                if(!cells.Contains(root) || !Root(root))continue;
                int family=LocalFamily(root);
                if((width,height) is (3,3) or (4,5) or (6,7) && family<8 &&
                    !night && !_known[root].ClassicDark && _known[root].Plant!=23 && _known[root].Biome<10 && cells.All(p=>!OnHill(_known[p])))
                {
                    int roll=Noise(left,first,616);
                    bool changed=false;
                    for(int attempt=0;attempt<4 && !changed;attempt++)
                    {
                        int v=(roll+attempt)%4;
                        var art=width==3?Sapling(family,v):RegionalTree(family,v,width==6);
                        var pieces=new Dictionary<PixelPoint,uint[]>();
                        bool fits=true;
                        for(int y=0;y<height && fits;y++)for(int x=0;x<width;x++)
                        {
                            var q=new PixelPoint(left+x,first+y);
                            var tile=new uint[256];
                            for(int j=0;j<16;j++)Array.Copy(art,((y*16+j)*width+x)*16,tile,j*16,16);
                            if(tile.Any(c=>c!=0)!=cells.Contains(q)){fits=false;break;}
                            if(cells.Contains(q) && !tile.AsSpan().SequenceEqual(ArtFor(_known[q].Crown)))pieces[q]=tile;
                        }
                        if(!fits || pieces.Count==0)continue;
                        foreach(var (q,tile) in pieces)Output[q]=_known[q] with {Crown=Canopy[q]=Variant(tile)};
                        changed=true;
                    }
                    if(changed)continue;
                }
                // Mirror native artwork only when every piece and solid root
                // has a counterpart. Layered tree stands stay intact.
                PixelPoint Other(PixelPoint p)=>new(left+right-p.X,p.Y);
                bool Root(PixelPoint p)=>_known[p].Tile!=_known[p].Under;
                if(cells.Any(p=>!cells.Contains(Other(p)) || Root(p)!=Root(Other(p))))continue;
                foreach(var p in cells)
                {
                    var m=_known[p];
                    var source=ArtFor(_known[Other(p)].Crown);
                    var pixels=new uint[256];
                    for(int k=0;k<256;k++)pixels[k]=source[k^15];
                    if(pixels.AsSpan().SequenceEqual(ArtFor(m.Crown)))continue;
                    Output[p]=m with {Crown=Canopy[p]=Variant(pixels)};
                }
            }
            foreach(var p in _mask)
            {
                if(safe.Contains(p))continue;
                var m=_known.GetValueOrDefault(p);
                int roll=Noise(p.X,p.Y,2718);
                if(m==null)
                {
                    int old=SourceMap[p.Y,p.X];
                    if(!Include(3) || top[p.Y,p.X]>=0 || old is not (53 or 113 or 218 or 225 or 226))continue;
                    var choices=new[]{53,113,218,225,226}.Where(id=>id!=old && Has(id) &&
                        _w._tiles.Types(id).SequenceEqual(_w._tiles.Types(old))).ToArray();
                    if(choices.Length>0)Output[p]=new(choices[roll%choices.Length],0);
                    continue;
                }
                if(m.Terrain is not ("wild:plant" or "auto:hill" or "wild:soil") || m.Detail<0 ||
                    m.Stamp!=null || m.Crown>=0 || top[p.Y,p.X]!=m.Detail || m.Ramp ||
                    m.Plant is not (4 or 5 or 6 or 7 or 8 or 21 or 22 or Bramble))continue;
                bool shrub=m.Plant is 4 or Bramble;
                if(!Include(shrub?2:3))continue;
                int family=LocalFamily(p);
                bool dark=m.ClassicDark || family>=8 || m.Biome is >=10 and <=15 || m.Plant is 21 or 22 ||
                    night && m.Biome==0;
                if(dark && family<8)family=8;
                var previous=_classicOverride;
                try
                {
                    _classicOverride=dark && m.Plant is not (21 or 22) && (m.ClassicDark || m.Biome==0);
                    if(m.Biome==14 && !ClassicDark)family=11;
                    int[] kinds=dark?(ClassicDark?[5,6]:[21,22]):family switch
                    {
                        4=>[7,6,8,5],5 or 6=>[8,6],3=>[6,8,5],_=>[5,6,8]
                    };
                    for(int i=0;i<12;i++)
                    {
                        int v=(roll/7+i)%6;
                        int kind=shrub?m.Plant:kinds[(roll+i)%kinds.Length];
                        uint[] art=shrub?RegionalProp(family,Bramble,v):
                            dark?SpectralFlower(kind is 5 or 21?21:22,v):Flora(kind,v);
                        if(m.Rise>0)art=HillPlant(art,m,false,true);
                        if(art.AsSpan().SequenceEqual(ArtFor(m.Detail)))continue;
                        Output[p]=m with {Plant=kind,Detail=Canopy[p]=Variant(art)};
                        break;
                    }
                }
                finally{_classicOverride=previous;}
            }
        }
    }
}
