using Avalonia;
using Avalonia.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        internal Button PiecesTab;
        private static string[] PieceNames=>["Wall","Window","Red roof","Blue roof","Thatch","Door","Stone","Fence","Paving","Arch","Pillar","Ruins","Steps",..RegionalParts.Select(p=>p.Name)];
        // Panel numbers are one-based. Zero also reads the first release's
        // single-cell modules without implicitly expanding a saved footprint.
        private const int ErasePiece=100000;
        private readonly record struct PartCell(int Kind,int Panel=0);
        private static (int W,int H,int X,int Y) Footprint(int k)=>RegionPart(k) is { } p?(p.W,p.H,0,0):k switch
        {
            18 or 25=>(2,1,0,0),22=>(6,2,2,1),23=>(1,2,0,1),_=>(1,1,0,0)
        };

        // Map16 layouts verified against village 0x18, woods 0x22 and graveyard 0x14.
        private uint[] PieceArt(PartCell cell,Func<int,int,PartCell> at)
        {
            int k=cell.Kind,i=Math.Max(0,cell.Panel-1);
            if(RegionPart(k) is { } region)return RegionalArt(region,cell,at);
            bool Same(int x,int y)=>at(x,y).Kind==k;
            bool Wall(int x)=>at(x,0).Kind is 13 or 14 or 18;
            bool left=Same(-1,0),right=Same(1,0);
            int Roof()
            {
                int col=!left?0:!right?4:!Same(-2,0)?1:!Same(2,0)?3:2;
                bool top=!Same(0,-1),bottom=!Same(0,1);
                int door=at(0,1) is {Kind:18,Panel:1 or 2} d?d.Panel:0;
                if(bottom && door>0)return (k==15?1035:k==16?1470:244)+door;
                if(k==17)return top?(!left?233:!right?235:234):bottom?(!left?243:!right?247:244):!left?237:!right?239:238;
                if(top)return (k==15?1015:1452)+col;
                if(bottom)return k==15?(!left?1034:!right?1038:1035):!left?1469:!right?1473:1470;
                if(!Same(0,2))return (k==15?1026:1464)+col;
                if(k==16 && !Same(0,3) && col is 1 or 3)return col==1?1462:1463;
                return (k==15?1020:1457)+col;
            }
            int bank=k switch {17=>34,19 or 23 or 24=>20,_=>24};
            int id=k switch
            {
                13=>!Wall(-1)?249:!Wall(1)?254:1077,
                14=>at(-1,0).Kind==18 || !Wall(2) && Wall(-2)?253:250,
                15 or 16 or 17=>Roof(),
                18=>251+i,
                19=>883,
                20=>Same(0,-1)||Same(0,1)?242:820,
                21=>970,
                22=>1499+i,
                23=>i==0?890:895,
                24=>912,
                25=>1044+i,
                _=>throw new InvalidOperationException("Unknown building part.")
            };
            var pixels=(uint[])_masonry[(bank,id)].Clone();
            uint grass=_masonry[(bank,52)][0];
            for(int n=0;n<pixels.Length;n++)if(pixels[n]==grass)pixels[n]=0;
            if(k==22 && i is 8 or 9 && at(0,1).Kind==21)
                for(int n=0;n<256;n++)if(pixels[n]==0)pixels[n]=_masonry[(24,970)][n];
            return pixels;
        }

        private Avalonia.Media.Imaging.Bitmap PieceBitmap(int k,bool sample)
        {
            var (w,h,_,_)=Footprint(k);
            if(sample && k is 15 or 16 or 17){w=6;h=4;}
            if(sample && k==20)w=3;
            if(sample && (IsRegionalArea(k)||RegionPart(k)?.Mode is "cloud" or "pit")){w=3;h=3;}
            if(IsWallNetwork(k)){w=sample?10:Math.Max(1,(int)_size.Value);h=sample?10:w+2;}
            if(sample && RegionPart(k)?.Mode=="strip"){if(w==1)w=3;else if(h==1)h=3;}
            var pixels=new uint[w*h*256];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                if(sample && IsWallNetwork(k) && x>=5 && y>=7)continue;
                var (fw,fh,_,_)=Footprint(k);
                var panel=PieceArt(new(k,1+(y%fh)*fw+x%fw),(dx,dy)=>
                    x+dx>=0 && x+dx<w && y+dy>=0 && y+dy<h && (!sample || !IsWallNetwork(k) || x+dx<5 || y+dy<7)?new(k):default);
                for(int j=0;j<16;j++)Array.Copy(panel,16*j,pixels,((16*y+j)*w+x)*16,16);
            }
            return SpriteBitmap(pixels,w*16);
        }

        private void PlanPieces(HashSet<PixelPoint> occupied,HashSet<PixelPoint> blocked,int[,] lower,int[,] upper)
        {
            var parts=_known.Where(k=>k.Value.Piece!=null && upper[k.Key.Y,k.Key.X]==k.Value.Crown &&
                lower[k.Key.Y,k.Key.X]==k.Value.Tile).ToDictionary(k=>k.Key,k=>new PartCell(k.Value.Piece.Type,k.Value.Piece.Panel));
            var touched=new HashSet<PixelPoint>();
            var refused=new HashSet<PixelPoint>();
            bool Available(PixelPoint p,int tool)
            {
                if((uint)p.X>=_width || (uint)p.Y>=_height || occupied.Contains(p) || blocked.Contains(p) || Output.ContainsKey(p))return false;
                if(parts.ContainsKey(p) || touched.Contains(p))return true;
                var m=_known.GetValueOrDefault(p)??new DecorBook.Mark(lower[p.Y,p.X],0);
                if(IsSmartGround(tool) && m.Stamp==null && m.Crown<0 && upper[p.Y,p.X]<0 && m.Design==null && m.Crossing==null && m.Cascade==null && m.Plant==0 && !m.Ramp && m.Rise==0 && GroundPixels(m.Tile)!=null && NativeHazard(m.Tile))return true;
                return m.Stamp==null && !m.Ramp && m.Surface<=0 && m.Crossing==null && m.Cascade==null &&
                    m.Plant==0 && m.Detail<0 && m.Crown<0 && upper[p.Y,p.X]<0 &&
                    (m.Terrain is "wild:soil" or "auto:hill" || m.Terrain==null && OpenSoil(m.Tile)) && GroundPixels(m.Tile)!=null;
            }
            foreach(var b in _plots.Where(b=>b.Kind>=13))
            {
                var (w,h,ox,oy)=Footprint(b.Kind);
                var placed=new HashSet<PixelPoint>();
                var resource=RegionPart(b.Kind);
                var smart=resource is {W:1,H:1}?null:resource?.Smart;
                var layout=smart!=null?SmartLayout(b.Kind,b.Area):null;
                foreach(var p in (layout!=null?new[]{layout.Keys.First()}:b.Area.OrderBy(q=>q.Y).ThenBy(q=>q.X).AsEnumerable()))
                {
                    var cells=layout?.Keys.ToArray()??Enumerable.Range(0,w*h).Select(n=>new PixelPoint(p.X-ox+n%w,p.Y-oy+n/w)).ToArray();
                    if(cells.Any(placed.Contains))continue;
                    if(b.Kind==ErasePiece && !parts.ContainsKey(p))continue;
                    if(!cells.All(q=>Available(q,b.Kind))){refused.Add(p);continue;}
                    // Replacing one panel also lifts its matching doorway or gate.
                    var remove=new HashSet<PixelPoint>();
                    foreach(var q in cells)
                    {
                        if(!parts.TryGetValue(q,out var old))continue;
                        var (span,rows,_,_)=Footprint(old.Kind);
                        if(old.Panel==0 || RegionPart(old.Kind)?.Smart is {X:true} or {Y:true} || RegionPart(old.Kind)?.Mode is "cloud" or "pit"){remove.Add(q);continue;}
                        for(int i=0;i<span*rows;i++)
                        {
                            var t=new PixelPoint(q.X-(old.Panel-1)%span+i%span,q.Y-(old.Panel-1)/span+i/span);
                            if(parts.GetValueOrDefault(t)==new PartCell(old.Kind,i+1))remove.Add(t);
                        }
                    }
                    if(!remove.All(q=>Available(q,b.Kind))){refused.Add(p);continue;}
                    foreach(var t in remove){parts.Remove(t);touched.Add(t);}
                    if(b.Kind==ErasePiece)continue;
                    for(int i=0;i<cells.Length;i++)
                    {
                        var q=cells[i];parts[q]=new(b.Kind,layout?.GetValueOrDefault(q)??i+1);touched.Add(q);placed.Add(q);
                    }
                }
            }
            // Roof ornaments depend on the second column and third row from an edge.
            var redraw=new HashSet<PixelPoint>(touched);
            foreach(var p in touched)for(int i=-3;i<=3;i++)
            {
                if(parts.ContainsKey(new(p.X+i,p.Y)))redraw.Add(new(p.X+i,p.Y));
                if(parts.ContainsKey(new(p.X,p.Y+i)))redraw.Add(new(p.X,p.Y+i));
            }
            foreach(var p in touched)for(int y=-6;y<=6;y++)for(int x=-4;x<=4;x++)
            {var q=new PixelPoint(p.X+x,p.Y+y);if(parts.TryGetValue(q,out var c) && (IsWallNetwork(c.Kind)||RegionPart(c.Kind)?.Mode=="cloud"))redraw.Add(q);}
            foreach(var p in redraw)
            {
                if(blocked.Contains(p) || occupied.Contains(p))continue;
                var m=_known.GetValueOrDefault(p)??new DecorBook.Mark(lower[p.Y,p.X],0);
                if(m.Piece?.Panel==0 && !touched.Contains(p))continue;
                int ground=m.Piece?.Ground??m.Tile;
                if(!parts.TryGetValue(p,out var part))
                {
                    if(m.Piece==null)continue;
                    Canopy[p]=-1;Output[p]=m with{Tile=ground,Crown=-1,Piece=null,Stamp=null};
                    continue;
                }
                int k=part.Kind;
                var art=PieceArt(part,(dx,dy)=>parts.GetValueOrDefault(new(p.X+dx,p.Y+dy)));
                bool onGround=IsSmartGround(k);
                int crown=onGround?-1:Variant(art);
                bool solid=PieceSolid(part);
                int tile=onGround?Variant(art,SmartBehavior(part)):solid?Variant(GroundPixels(ground)??GroundPixels(m.Tile),1):ground;
                if(m.Piece?.Type==k && m.Piece.Panel==part.Panel && m.Crown==crown && m.Tile==tile)continue;
                Canopy[p]=crown;
                Output[p]=m with{Tile=tile,Crown=crown,Stamp=$"piece-{p.X}-{p.Y}",Piece=new(k,ground,part.Panel)};
            }
            if(refused.Count>0 && !_lotWarning)ShowLotWarning(refused,refused.First());
            if(!_lotWarning || refused.Count>0)
                _structureStatus=(Output.Count==0?"No pieces changed.":$"{Output.Count} tiles · one undo step")+(refused.Count==0?"":$" · {refused.Count} blocked. Choose clear ground.");
        }
    }
}
