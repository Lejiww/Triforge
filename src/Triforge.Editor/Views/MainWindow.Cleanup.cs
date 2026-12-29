using Avalonia;
using Avalonia.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        internal readonly ComboBox ResetFloor=Options("Flatten to biome floor","Reset to plain ground");
        internal readonly ComboBox EraseKind=Options("All vegetation","Trees and saplings","Bushes and brambles","Grass, flowers and ferns");
        private bool Cleaning=>Style is "Erase vegetation" or "Reset ground";

        private static bool ClassicBank(DecorBook.Mark m)=>m is {Terrain:"auto:lake",WaterArt:true} &&
            (m.ClassicDark || m.Tile==m.Under && m.Detail>=0);

        // Work only on the draft. The regular shape commit records both layers,
        // collision and stamp metadata together for undo.
        private void PlanCleanup()
        {
            if(_mask.Count==0)return;
            if(_propsOnMap==null)FindProps();
            bool reset=Style=="Reset ground";
            var top=SourceTop;
            var map=SourceMap;
            var blocked=_w._events.Select(e=>new PixelPoint(e.X,e.Y)).ToHashSet();
            foreach(var (p,m) in _known)
                if(m.Piece!=null || m.Design!=null || m.Crossing!=null || m.Cascade!=null)blocked.Add(p);

            bool Include(int kind)=>EraseKind.SelectedIndex==0 || EraseKind.SelectedIndex==kind;
            bool Plant(PixelPoint p)
            {
                var m=_known.GetValueOrDefault(p);
                if(m?.Terrain=="wild:tree")return Include(1) && m.Plant!=19;
                if(m!=null && (m.Terrain=="wild:plant" || OnRock(m.Plant) ||
                    m.Terrain is "auto:hill" or "wild:soil" && m.Plant>0))
                    return m.Plant is not (9 or 19 or Seam or Flint) && Include(m.Plant is 4 or Bramble?2:3);
                if(m?.Terrain is not (null or "blend:decor"))return false;
                int tile=map[p.Y,p.X];
                return tile==54?Include(2):Include(3) && tile is 53 or 113 or 218 or 225 or 226;
            }
            var selected=_mask.Where(p=>reset || Plant(p)).ToHashSet();
            // A canopy can cover many tiles. Never leave its roots or
            // collision behind, even when the brush touched only one leaf.
            foreach(var prop in _propsOnMap)
            {
                if(!prop.Cells.Any(_mask.Contains))continue;
                // Older Classic boulders were saved as 2 x 2 crowns with no plant code.
                bool rock=prop.Cells.Any(p=>_known.GetValueOrDefault(p)?.Plant==19) ||
                    prop.Cells.All(p=>_known.GetValueOrDefault(p) is {Terrain:"wild:tree",Plant:0}) &&
                    prop.Cells.Max(p=>p.X)-prop.Cells.Min(p=>p.X)<2 &&
                    prop.Cells.Max(p=>p.Y)-prop.Cells.Min(p=>p.Y)<2;
                bool matches=prop.Tree?Include(1) && !rock:prop.Cells.Any(Plant);
                if(prop.Cells.Any(blocked.Contains) || !reset && !matches)
                    blocked.UnionWith(prop.Cells);
                else selected.UnionWith(prop.Cells);
            }
            selected.ExceptWith(blocked);
            var flatten=new Dictionary<PixelPoint,Hill>();
            foreach(var p in selected)
            {
                var m=_known.GetValueOrDefault(p);
                if(reset && _mask.Contains(p) && (OnHill(m) || m?.Terrain=="auto:cliff"))flatten[p]=default;
            }
            PaintHills(flatten);
            foreach(var p in selected)
            {
                var m=Output.GetValueOrDefault(p)??_known.GetValueOrDefault(p);
                bool flat=reset && _mask.Contains(p);
                var old=_known.GetValueOrDefault(p);
                int id=top[p.Y,p.X];
                if(id>=0 && (id==old?.Detail || id==old?.Crown))Canopy[p]=-1;
                if(flat)
                {
                    // A generic grass tile cuts a bright square into a shaded
                    // biome. Recover the walkable bed beneath the feature.
                    int bed=old==null?-1:OnHill(old)?old.HillBase-1:old.Under>=0?old.Under:
                        old.Terrain=="wild:soil"?old.Tile:-1;
                    if(ResetFloor.SelectedIndex==0 && old?.Biome>0 && bed>=0 && OpenSoil(bed))
                    {
                        var cleared=new DecorBook.Mark(bed,0,"wild:soil",Biome:old.Biome,
                            GroundSource:old.GroundSource,ClassicDark:old.ClassicDark);
                        if(old!=cleared)Output[p]=cleared;
                    }
                    else if(old!=null || map[p.Y,p.X]!=Fallback)Output[p]=new(Fallback,0);
                }
                else if(m?.Terrain is "wild:tree" or "wild:plant" or "blend:decor")
                    Output[p]=ClearWild(m) with {ClassicDark=m.ClassicDark,Trail=m.Trail};
                else if(m?.Terrain!=null)
                    Output[p]=m with {Foot=0,Stamp=null,Crown=-1,Detail=-1,Plant=0,TreeDepth=null};
                else Output[p]=new(m?.Under>=0?m.Under:Fallback,0);
            }
            // Hill reflow can reach several tiles beyond the brush.
            foreach(var p in blocked){Output.Remove(p);Canopy.Remove(p);}
            if(reset)
            {
                RefreshCutPaths(blocked);
                RefreshCutBanks(blocked);
            }
        }

        // Trim only the exposed ends. Keep the existing road grain, palette
        // and collision instead of repainting the whole network.
        private void RefreshCutPaths(HashSet<PixelPoint> blocked)
        {
            var cut=Output.Keys.Where(p=>_known.GetValueOrDefault(p)?.Terrain=="auto:path" &&
                Output[p].Terrain!="auto:path").ToHashSet();
            if(cut.Count==0)return;
            var near=new HashSet<PixelPoint>();
            foreach(var p in cut)
                foreach(var step in Steps)
                {
                    var q=new PixelPoint(p.X+step.X,p.Y+step.Y);
                    if(!blocked.Contains(q) && !Output.ContainsKey(q) &&
                        _known.GetValueOrDefault(q) is {Terrain:"auto:path",Crown:<0,Detail:<0,Stamp:null} &&
                        SourceTop[q.Y,q.X]<0)near.Add(q);
                }
            var road=new Contour((x,y)=>!cut.Contains(new(x,y)) &&
                _known.GetValueOrDefault(new(x,y)) is {Terrain:"auto:path"} or {Ramp:true},true);
            foreach(var p in near)
            {
                var m=_known[p];
                var original=ArtFor(m.Tile);
                var floor=ArtFor(m.Under>=0?m.Under:Fallback);
                var pixels=(uint[])original.Clone();
                for(int k=0;k<256;k++)
                {
                    int x=p.X*16+k%16,y=p.Y*16+k/16;
                    double d=road.Sample(x,y).d;
                    if(d<2.4)pixels[k]=RoadInk(x,y,d,floor[k]);
                }
                if(!original.AsSpan().SequenceEqual(pixels))Output[p]=m with {Tile=Variant(pixels)};
            }
        }

        private void RefreshCutBanks(HashSet<PixelPoint> blocked,HashSet<PixelPoint> brush=null)
        {
            var zone=brush??new HashSet<PixelPoint>();
            if(brush==null)foreach(var p in Output.Keys)
            {
                if(!Wet(_known.GetValueOrDefault(p)) || Wet(Output[p]))continue;
                for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++)
                {
                    var q=new PixelPoint(p.X+x,p.Y+y);
                    if(Output.ContainsKey(q) || blocked.Contains(q) ||
                        _known.GetValueOrDefault(q) is not {Terrain:"auto:lake" or "dark:pool",Crown:<0} lake)continue;
                    int top=SourceTop[q.Y,q.X];
                    if(top<0 || top==lake.Detail)zone.Add(q);
                }
            }
            if(zone.Count==0)return;
            var art=new Dictionary<PixelPoint,uint[]>();
            string Land(PixelPoint p)=>(Output.GetValueOrDefault(p)??_known.GetValueOrDefault(p))?.Terrain;
            DecorBook.Mark At(int x,int y)=>Output.GetValueOrDefault(new(x,y))??_known.GetValueOrDefault(new(x,y));
            var shore=new Contour((x,y)=>At(x,y)?.Terrain=="auto:lake",true);
            var pools=new Contour((x,y)=>At(x,y) is {Terrain:"dark:pool"} m && !IsLava(m),true);
            var lava=new Contour((x,y)=>IsLava(At(x,y)),true);
            foreach(var p in zone.ToArray())
            {
                var m=_known[p];
                if(m.Terrain=="dark:pool")
                {
                    var pixels=SpringTile(p,IsLava(m)?lava:pools,ArtFor(m.Under>=0?m.Under:m.Tile),out int surface,IsLava(m));
                    Output[p]=m with {Detail=Canopy[p]=Variant(pixels),Surface=surface};
                }
                else if(ClassicBank(m))
                {
                    if(_regionTiles!=null && m.Under>=0)
                    {
                        ClassicWater(p,shore,m with {Tile=m.Under});
                        Output[p]=Output[p] with {Tile=m.Tile};
                    }
                }
                else continue;
                zone.Remove(p);
            }
            if(zone.Count==0)return;
            _surface.Clear();
            Shore(zone,Land,p=>_known.GetValueOrDefault(p)?.Bank??0,_=>true,p=>art[p]=new uint[256],68);
            foreach(var (p,pixels) in art)
                Output[p]=_known[p] with {Detail=Canopy[p]=Variant(pixels),WaterArt=true,Surface=_surface.GetValueOrDefault(p,0x8888)};
        }
    }
}
