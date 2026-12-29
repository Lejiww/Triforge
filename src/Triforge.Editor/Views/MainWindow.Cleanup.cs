using Avalonia;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        private bool Cleaning=>Style is "Erase vegetation" or "Reset ground";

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
                if(m.Design!=null || m.Crossing!=null || m.Cascade!=null)blocked.Add(p);

            bool Plant(PixelPoint p)
            {
                var m=_known.GetValueOrDefault(p);
                if(m?.Terrain is "wild:tree" or "wild:plant")
                    return m.Plant is not (9 or 19 or Seam or Flint);
                if(m!=null && (OnRock(m.Plant) || m.Terrain is "auto:hill" or "wild:soil" && m.Plant is >0 and not (9 or 19 or Seam or Flint)))return true;
                return m?.Terrain is null or "blend:decor" &&
                    map[p.Y,p.X] is 53 or 54 or 113 or 218 or 225 or 226;
            }
            var selected=_mask.Where(p=>reset || Plant(p)).ToHashSet();
            // A canopy can cover many tiles. Never leave its roots or
            // collision behind, even when the brush touched only one leaf.
            foreach(var prop in _propsOnMap)
            {
                if(!prop.Cells.Any(_mask.Contains))continue;
                bool tree=prop.Tree && !prop.Cells.Any(p=>_known.GetValueOrDefault(p)?.Plant==19);
                if(prop.Cells.Any(blocked.Contains) || !reset && !tree && !prop.Cells.Any(Plant))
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
                    if(old!=null || map[p.Y,p.X]!=Fallback)Output[p]=new(Fallback,0);
                }
                else if(m?.Terrain is "wild:tree" or "wild:plant" or "blend:decor")
                    Output[p]=ClearWild(m) with {ClassicDark=m.ClassicDark,Trail=m.Trail};
                else if(m?.Terrain!=null)
                    Output[p]=m with {Foot=0,Stamp=null,Crown=-1,Detail=-1,Plant=0,TreeDepth=null};
                else Output[p]=new(m?.Under>=0?m.Under:Fallback,0);
            }
            if(reset)RefreshCutBanks(blocked);
        }

        private void RefreshCutBanks(HashSet<PixelPoint> blocked)
        {
            var zone=new HashSet<PixelPoint>();
            foreach(var p in Output.Keys)
            {
                if(_known.GetValueOrDefault(p)?.Terrain!="auto:lake" || Output[p].Terrain=="auto:lake")continue;
                for(int y=-2;y<=2;y++)for(int x=-2;x<=2;x++)
                {
                    var q=new PixelPoint(p.X+x,p.Y+y);
                    if(Output.ContainsKey(q) || blocked.Contains(q) ||
                        _known.GetValueOrDefault(q) is not {Terrain:"auto:lake",ClassicDark:false,Crown:<0} lake)continue;
                    int top=SourceTop[q.Y,q.X];
                    if(top<0 || top==lake.Detail)zone.Add(q);
                }
            }
            if(zone.Count==0)return;
            var art=new Dictionary<PixelPoint,uint[]>();
            string Land(PixelPoint p)=>(Output.GetValueOrDefault(p)??_known.GetValueOrDefault(p))?.Terrain;
            _surface.Clear();
            Shore(zone,Land,p=>_known.GetValueOrDefault(p)?.Bank??0,_=>true,p=>art[p]=new uint[256],68);
            foreach(var (p,pixels) in art)
                Output[p]=_known[p] with {Detail=Canopy[p]=Variant(pixels),WaterArt=true,Surface=_surface.GetValueOrDefault(p,0x8888)};
        }
    }
}
