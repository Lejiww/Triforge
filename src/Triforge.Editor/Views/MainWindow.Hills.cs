using Avalonia;
using Avalonia.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal const int MaxHill = FieldTerrain.MaxHillLevel;
    internal const int OpenRamp = MaxHill, CloseRamp = MaxHill+1, HangVines = MaxHill+2,
        TrimVines = MaxHill+3, FlattenHill = MaxHill+4, AutoTerrace = MaxHill+5,
        RaiseHill=MaxHill+6, LowerHill=MaxHill+7, ContinueHillEdge=MaxHill+8, CloseHillEdge=MaxHill+9;
    // The south-facing lip recedes 10.7 pixels per additional level.
    internal static int FaceHeight(int drop) => 21 + (int)Math.Round(10.7 * (Math.Clamp(drop,1,MaxHill)-1));
    internal static int FaceRows(int drop) => (FaceHeight(drop)+8+15)/16;

    internal sealed partial class ShapeWindow
    {
        private bool Hills=>Style=="Hills & ramps";
        internal readonly ComboBox HillTool=Options("Level 1 · Foothill","Level 2 · Ridge","Level 3 · Summit",
            "Level 4","Level 5","Level 6","Level 7 · High peak",
            "Open ramp","Close ramp","Hang vines","Trim vines","Flatten to ground","Terraced hill · auto ramp",
            "Raise one level","Lower one level","Continue cliff off map","Close cliff at map edge");
        internal readonly ComboBox TerraceHeight=Options(Enumerable.Range(1,MaxHill).Select(n=>$"Up to level {n}").ToArray());
        internal readonly CheckBox ContinueEdges=new(){Content="Open cliff edges",IsChecked=true};
        internal readonly CheckBox ShowSlopes=new(){Content="Show ledges and crossings"};
        internal readonly Button RebuildHills=new(){Content="Rebuild saved edges"};
        private readonly record struct Hill(int Level,bool Ramp,int Ivy,bool Trail=false,bool OpenEdge=false);
        private Dictionary<PixelPoint,Hill> _hillDraft=new();
        private readonly Dictionary<PixelPoint,Hill> _trail=new();
        private readonly Stack<Dictionary<PixelPoint,Hill>> _hillUndo=new();
        private int _newRamps,_converted;
        private void HillSettings()
        {
            HillTool.IsVisible=ShowSlopes.IsVisible=RebuildHills.IsVisible=ContinueEdges.IsVisible=Hills;
            RebuildHills.IsEnabled=Hills && _w._decor.Depth.GetValueOrDefault(_w.DepthKey)?.Values.Any(m=>Elevation(m).Level>0)==true;
            TerraceHeight.IsVisible=Hills && HillTool.SelectedIndex==AutoTerrace;
            if(!Hills)return;
            _amount.IsVisible=_density.IsVisible=_shuffle.IsVisible=_protect.IsVisible=false;
            _note.Text=HillTool.SelectedIndex switch {
                OpenRamp=>"Drag from low ground across a ledge onto the top. Leave 3 or more tiles of width for a broad ramp.",
                CloseRamp=>"Brush across an existing ramp to rebuild the rock face.",
                HangVines=>"Brush over a ledge. Vines trail down the exposed rock and stop at crossings.",
                TrimVines=>"Brush over a ledge to clear its trailing vines.",
                FlattenHill=>"Restore the ground beneath a hill. Nearby rock faces reshape automatically.",
                AutoTerrace=>"A broad stroke steps inward and opens a ramp. Try 24 × 24 for three levels or 28 × 28 for seven.",
                RaiseHill=>"Raise selected terrain by one level without equalizing its heights.",
                LowerHill=>"Lower selected terrain one level. Level zero restores the original ground.",
                ContinueHillEdge=>"Draw high ground up to the map's edge and the hill goes on past it.",
                CloseHillEdge=>"Restore the closed contour at the selected map boundary.",
                _=>"Draw one level for a sheer face. Nest smaller strokes to shape each terrace. Drag Open ramp from the foot to the top."};
            _help.Text=ShowSlopes.IsChecked==true?"Red marks solid ledges. Gold marks open ramps. Scenery can still block movement.":
                "Change tools between strokes. Right-drag lifts a draft. Touching an old cliff converts it to a hill.";
        }
        private static Hill Elevation(DecorBook.Mark m)=>m?.Rise>0?
            new(Math.Clamp(m.Rise,1,MaxHill),m.Ramp,m.Ivy,m.Trail,m.OpenHillEdge):m?.Terrain=="auto:cliff"?new(1,false,0):default;
        private void CommitHills(bool record=true)
        {
            if(_propsOnMap==null)FindProps();
            if(record && _mask.Count>0)_hillUndo.Push(new(_hillDraft));
            if(!_regionErase && HillTool.SelectedIndex==AutoTerrace){Terrace();_mask.Clear();return;}
            foreach(var p in _mask)
            {
                if(_regionErase){_hillDraft.Remove(p);continue;}
                var old=_hillDraft.GetValueOrDefault(p,Elevation(_known.GetValueOrDefault(p)));
                int mode=HillTool.SelectedIndex;
                if(mode<0 || old.Level==0 && mode>=MaxHill && mode!=RaiseHill)continue;
                if((mode is ContinueHillEdge or CloseHillEdge) && !OnMapEdge(p))continue;
                bool open=OnMapEdge(p) && ContinueEdges.IsChecked==true;
                _hillDraft[p]=mode switch {
                    OpenRamp=>old with {Ramp=true},CloseRamp=>old with {Ramp=false,Trail=false},
                    HangVines=>old with {Ivy=1},TrimVines=>old with {Ivy=-1},FlattenHill=>default,
                    RaiseHill=>old with {Level=Math.Min(MaxHill,old.Level+1),Ramp=old.Trail || old.Level==MaxHill && old.Ramp,OpenEdge=OnMapEdge(p)?open:old.OpenEdge},
                    LowerHill=>old.Level<=1?default:old with {Level=old.Level-1,Ramp=old.Trail},
                    ContinueHillEdge=>old with {OpenEdge=true},CloseHillEdge=>old with {OpenEdge=false},
                    _=>old with {Level=mode+1,Ramp=old.Trail || old.Level==mode+1 && old.Ramp,OpenEdge=OnMapEdge(p)?open:old.OpenEdge}};
            }
            _mask.Clear();
        }
        private bool OnMapEdge(PixelPoint p)=>p.X==0 || p.Y==0 || p.X==_width-1 || p.Y==_height-1;
        // Inset the actual stroke, including coves and cutouts. Search from
        // its deepest point for a clear approach, favoring the visible face.
        private void Terrace()
        {
            PixelPoint[] dirs=[new(0,1),new(1,0),new(-1,0),new(0,-1)];
            var ground=SourceMap;
            var top=SourceTop;
            bool Free(PixelPoint p,bool approach)
            {
                int x=p.X,y=p.Y;
                if((uint)x>=_width || (uint)y>=_height || top[y,x]>=0)return false;
                var m=_known.GetValueOrDefault(p);
                if(m?.Stamp!=null || m?.Terrain is "auto:lake" or "wild:plant")return false;
                if(_hillDraft.TryGetValue(p,out var draft))return !approach || draft.Level==0;
                if(m?.Terrain=="auto:path")return approach;
                if(Elevation(m).Level>0)return !approach;
                int tile=ground[y,x];
                return m?.Terrain=="wild:soil" || _ground.Contains(tile) && tile>=0 && tile<_w._tiles.Count &&
                    _w._tiles.Types(tile).All(v=>v is 0 or 0x40 or 0x48 or 0x4a or 0x4b);
            }
            var cells=_mask.Where(p=>Free(p,false)).ToHashSet();
            if(cells.Count==0)return;
            var distance=new Dictionary<PixelPoint,int>();
            var wave=new Queue<PixelPoint>();
            foreach(var p in cells)
                if(dirs.Any(d=>!cells.Contains(new(p.X+d.X,p.Y+d.Y))))
                {distance[p]=0;wave.Enqueue(p);}
            while(wave.TryDequeue(out var p))
                for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)
                {
                    var q=new PixelPoint(p.X+x,p.Y+y);
                    if(cells.Contains(q) && distance.TryAdd(q,distance[p]+1))wave.Enqueue(q);
                }
            int max=distance.Values.Max();
            int limit=Math.Clamp(TerraceHeight.SelectedIndex+1,1,MaxHill);
            int spacing=limit>3?2:3;
            int step=Math.Max(spacing,(max+1)/limit);
            int levels=Math.Clamp((max+1)/spacing,1,limit);
            foreach(var p in cells)
                _hillDraft[p]=new(Math.Min(levels,1+distance[p]/step),false,0,OpenEdge:OnMapEdge(p)&&ContinueEdges.IsChecked==true);
            double cx=cells.Average(p=>p.X),cy=cells.Average(p=>p.Y);
            var peak=cells.Where(p=>distance[p]==max).MinBy(p=>Math.Abs(p.X-cx)+Math.Abs(p.Y-cy));
            var back=new Dictionary<PixelPoint,PixelPoint>{{peak,peak}};
            var routes=new Queue<(PixelPoint p,int cost)>();
            routes.Enqueue((peak,0));
            int best=int.MaxValue;
            var exit=peak;
            while(routes.TryDequeue(out var node))
            {
                for(int i=0;i<dirs.Length;i++)
                {
                    var p=node.p;
                    var n=new PixelPoint(p.X+dirs[i].X,p.Y+dirs[i].Y);
                    if(cells.Contains(n))
                    {
                        if(back.TryAdd(n,p))routes.Enqueue((n,node.cost+1));
                        continue;
                    }
                    if(_mask.Contains(n) || !Free(n,true))continue;
                    int cost=node.cost*2+Math.Abs(p.X-peak.X)+i*5+Math.Max(0,peak.Y-p.Y);
                    if(cost<best){best=cost;exit=p;}
                }
            }
            if(best==int.MaxValue)return;
            for(var p=exit;;p=back[p])
            {
                for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)
                {
                    var q=new PixelPoint(p.X+x,p.Y+y);
                    if(cells.Contains(q))_hillDraft[q]=_hillDraft[q] with {Ramp=true};
                }
                if(p==peak)break;
            }
        }

        private void ClearHills()
        {
            if(_hillDraft.Count>0){_hillUndo.Push(_hillDraft);_hillDraft=new();}
            Refresh();
        }
        private void RebuildSavedHills()
        {
            if(_known==null)FindProps();
            _hillUndo.Push(new(_hillDraft));
            foreach(var (p,m) in _known)
                if(Elevation(m) is {Level:>0} h)_hillDraft.TryAdd(p,h);
            Refresh();
        }
        private void UndoHills()
        {
            if(_hillUndo.TryPop(out var old)){_hillDraft=old;Refresh();}
        }
        private void HillPreview(Picture pic)
        {
            if(!Studio)HillSettings();
            if(_hillDraft.Count>0)_count.Text=Output.Count==0?"No change here. Try open ground or a marked cliff.":
                $"{Output.Count} tiles  ·  one undo step"+(_newRamps>0?$"\n{_newRamps} ramp tiles":"")+
                (_converted>0?$"\n{_converted} old cliff tiles converted":"");
            if(!ShowSlopes.IsChecked.GetValueOrDefault())return;
            if(Studio && !Comparing)
                foreach(var p in _isolated)
                for(int j=0;j<16;j++)for(int i=0;i<16;i++)
                {
                    if((i+j)%8>=4)continue;
                    int k=((p.Y*16+j)*pic.Width+p.X*16+i)*4;
                    pic.Bgra[k]=(byte)((pic.Bgra[k]+225)/2);
                    pic.Bgra[k+1]/=2;
                    pic.Bgra[k+2]=(byte)((pic.Bgra[k+2]+252)/2);
                }
            if(_propsOnMap==null)FindProps();
            foreach(var p in _known.Keys.Concat(Output.Keys).Distinct())
            {
                var m=Output.GetValueOrDefault(p)??_known[p];
                if(m.Rise<=0 && m.Terrain!="auto:cliff")continue;
                for(int j=0;j<16;j++)for(int i=0;i<16;i++)
                {
                    int q=(i>>3)+2*(j>>3);
                    bool wall=((m.Surface>>(q*4))&15)==1;
                    if(!wall && !m.Ramp)continue;
                    int k=((p.Y*16+j)*pic.Width+p.X*16+i)*4;
                    pic.Bgra[k]=(byte)((pic.Bgra[k]+66)/2);
                    pic.Bgra[k+1]=(byte)((pic.Bgra[k+1]+(wall?32:225))/2);
                    pic.Bgra[k+2]=(byte)((pic.Bgra[k+2]+255)/2);
                }
            }
        }

        private sealed class HillTile
        {
            internal readonly uint[] Pixels=new uint[256];
            internal readonly byte[] Face=new byte[256];
            internal int Surface,Source;
            internal bool Landing;
        }
        private static bool OnHill(DecorBook.Mark m)=>m?.Rise>0;
        private static bool Plateau(DecorBook.Mark m)=>OnHill(m) && !m.Ramp && m.Surface==0;
        private void PaintHills(Dictionary<PixelPoint,Hill> draft,bool detached=false)
        {
            _newRamps=_converted=0;
            if(draft.Count==0)return;
            if(_propsOnMap==null)FindProps();
            var map=SourceMap;
            var upper=SourceTop;
            var blocked=detached?new HashSet<PixelPoint>():_w._events.Select(e=>new PixelPoint(e.X,e.Y)).ToHashSet();
            if(!detached && _w._project.Start is {Room:null} s && s.Map==_w._open.Id)blocked.Add(new(s.X,s.Y));
            var levels=new Hill[_height,_width];
            foreach(var (p,m) in _known)levels[p.Y,p.X]=Elevation(m);
            bool Inside(int x,int y)=>(uint)x<_width && (uint)y<_height;
            Hill At(int x,int y)=>Inside(x,y)?levels[y,x]:default;
            var changed=new HashSet<PixelPoint>();
            foreach(var (p,h) in draft)
            {
                var m=_known.GetValueOrDefault(p);
                // Blend may recolor an existing roof, never change its elevation.
                if(m?.Crossing is {} span && !(BlendingRegions && span.Tunnel && OnHill(m) && h==Elevation(m)))continue;
                if(blocked.Contains(p) && m?.Terrain=="auto:cliff" && h.Level==0)continue;
                if(!OnHill(m) && m?.Terrain!="auto:cliff")
                {
                    if(m?.Terrain is not ("wild:soil" or "wild:tree" or "wild:plant"))
                    {
                        if(m?.Terrain!=null || m?.Stamp!=null || !RegionalGround(map[p.Y,p.X]))continue;
                    }
                }
                if(!Hills && At(p.X,p.Y)==h && m?.Terrain!="auto:cliff" && !Output.ContainsKey(p) && !_trail.ContainsKey(p))continue;
                levels[p.Y,p.X]=h;
                changed.Add(p);
            }
            if(changed.Count==0)return;

            // Migrate only the connected cliff touched by this edit. A partial
            // conversion would leave an obsolete upper ledge across the join.
            var visit=new Queue<PixelPoint>(changed);
            var visited=new HashSet<PixelPoint>(changed);
            while(visit.TryDequeue(out var p))
                for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)
                {
                    var n=new PixelPoint(p.X+i,p.Y+j);
                    if(_known.GetValueOrDefault(n)?.Terrain!="auto:cliff" || !visited.Add(n))continue;
                    changed.Add(n);visit.Enqueue(n);
                }
            int peak=1;
            foreach(var h in levels)peak=Math.Max(peak,h.Level);
            // A lowered wall still needs its original full footprint redrawn.
            foreach(var p in changed)peak=Math.Max(peak,Elevation(_known.GetValueOrDefault(p)).Level);
            int radius=peak<=3?5:FaceRows(peak)+3;
            var dirty=new HashSet<PixelPoint>(changed);
            foreach(var p in changed)
                for(int j=-radius;j<=radius;j++)for(int i=-radius;i<=radius;i++)
                {
                    var q=new PixelPoint(p.X+i,p.Y+j);
                    if(At(q.X,q.Y).Level>0 && (_known.GetValueOrDefault(q)?.Terrain!="auto:cliff" || changed.Contains(q)))dirty.Add(q);
                }
            var faces=new Dictionary<PixelPoint,HillTile>();
            Hill ContourAt(int x,int y)
            {
                if(Inside(x,y))return At(x,y);
                var edge=At(Math.Clamp(x,0,_width-1),Math.Clamp(y,0,_height-1));
                return edge.OpenEdge?edge:default;
            }
            var layers=HillContours(ContourAt,peak);
            // Keep a placed event or the player start on a continuous floor.
            // Cutting a one-cell hole here would enclose it in a circular wall.
            foreach(var p in blocked.Where(dirty.Contains))
            {
                var h=At(p.X,p.Y);
                if(h.Level>0 && layers[h.Level-1].Sample(p.X*16+8,p.Y*16+8).d<(h.Level<=3?28:FaceHeight(h.Level)+8))
                    levels[p.Y,p.X]=h with {Ramp=true};
            }
            var ramp=new Contour((x,y)=>At(x,y).Ramp ||
                (Output.GetValueOrDefault(new(x,y))??_known.GetValueOrDefault(new(x,y)))?.Terrain=="auto:path",true);
            var solids=new HashSet<PixelPoint>();
            foreach(var (p,m) in _known)
                if(m.Terrain is "wild:tree" or "wild:plant" && m.Tile!=m.Under)solids.Add(p);
            foreach(var p in dirty.OrderBy(p=>p.Y).ThenBy(p=>p.X))
            {
                var h=At(p.X,p.Y);
                var m=Output.GetValueOrDefault(p)??_known.GetValueOrDefault(p);
                bool lifted=m?.Terrain is "wild:tree" or "wild:plant";
                int source=OnHill(m)?m.HillBase-1:m?.Terrain=="auto:cliff" || lifted?m.Under:map[p.Y,p.X];
                if(Studio && m?.Terrain=="wild:soil")source=m.Tile;
                if(source<0)source=Fallback;
                var tile=new HillTile{Source=source};
                faces.Add(p,tile);
                if(h.Level==0)continue;
                var ground=source>=BookMap.OwnBase?TerrainPictures.GetValueOrDefault(source)??_w.UpperPixels(source):FieldTile(source);
                if(ground==null)throw new InvalidOperationException("The original hill ground is missing. Restore its tileset.");
                RenderHill(p,h,ground,tile,layers,ramp,solids.Contains(p),blocked.Contains(p));
            }
            Drapes(faces,At);
            foreach(var (p,tile) in faces)
            {
                var h=At(p.X,p.Y);
                if(h.Ramp && !h.Trail && !tile.Landing)h=h with {Ramp=false};
                var m=Output.GetValueOrDefault(p)??_known.GetValueOrDefault(p);
                bool oldCliff=m?.Terrain=="auto:cliff";
                if(oldCliff)_converted++;
                bool lifted=m?.Terrain is "wild:tree" or "wild:plant";
                int floor=h.Level==0?tile.Source:Variant(tile.Pixels,tile.Surface==0x1111?1:0);
                int painted=solids.Contains(p)?Variant(h.Level==0?GroundPixels(tile.Source)??_w.UpperPixels(tile.Source)??FieldTile(tile.Source):tile.Pixels,1):floor;
                var next=m??new DecorBook.Mark(map[p.Y,p.X],0);
                if(oldCliff || next.Terrain==null && next.Detail>=0)
                {
                    if(upper[p.Y,p.X]==next.Detail && next.Detail>=0)Canopy[p]=next.Crown;
                    next=next with {Detail=-1};
                }
                string kind=lifted?m.Terrain:h.Level>0?"auto:hill":
                    next.Biome>0 || tile.Source>=BookMap.OwnBase?"wild:soil":null;
                next=next with {Tile=painted,Terrain=kind,Under=lifted?floor:-1,RefineBase=0,
                    HillBase=h.Level==0?0:tile.Source+1,Rise=h.Level,Ramp=h.Ramp,Trail=h.Trail,Ivy=h.Ivy,
                    Surface=h.Level>0?tile.Surface:-1,OpenHillEdge=h.Level>0 && h.OpenEdge};
                // Re-seat a mineral seam on the new face, or expose the
                // original ground when a crossing opens or the hill is removed.
                if(m?.Plant is Flint or Bramble && (h.Ramp || h.Level>0 && tile.Surface!=0) && upper[p.Y,p.X]==m.Detail)
                {
                    Canopy[p]=-1;
                    next=next with {Plant=0,Detail=-1,Terrain="auto:hill",Under=-1};
                }
                if(m!=null && (m.Plant==Seam || OnRock(m.Plant)) && (upper[p.Y,p.X]==m.Detail || upper[p.Y,p.X]<0))
                {
                    if(h.Ramp || h.Level==0 && !lifted || !lifted && tile.Surface==0)
                    {
                        Canopy[p]=-1;
                        next=next with {Plant=0,Detail=-1,Terrain=lifted?"auto:hill":kind,Under=-1};
                    }
                    else
                    {
                        if(h.Level>0 && tile.Surface>0)next=next with {Terrain="auto:hill",Under=-1};
                        var bed=h.Level==0?GroundPixels(tile.Source)??_w.UpperPixels(tile.Source)??FieldTile(tile.Source):tile.Pixels;
                        next=next with {Detail=Canopy[p]=Variant(OnRock(next.Plant)?LedgePlant(p,next,bed):Outcrop(p,next,bed))};
                    }
                }
                if(next==m && !Output.ContainsKey(p))continue;
                Output[p]=next;
                if(h.Ramp)_newRamps++;
            }
        }
    }
}
