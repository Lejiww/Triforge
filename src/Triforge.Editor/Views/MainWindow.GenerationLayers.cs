using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        internal readonly CheckBox CreateHills=new(){Content="Create hills",FontSize=13};
        internal readonly CheckBox OverwriteHeight=new(){Content="Overwrite height",FontSize=13};
        internal readonly CheckBox OverwriteTerrain=new(){Content="Overwrite terrain",FontSize=13};
        internal readonly CheckBox AutoLinks=new(){Content="Connect paths",FontSize=13};
        internal readonly CheckBox AutoFalls=new(){Content="Waterfalls",FontSize=13};
        internal readonly CheckBox SpanSaved=new(){Content="Span saved terrain",FontSize=13};
        private bool Routing=>AutoLinks.IsChecked==true && (!Studio || Dial("Connections")>0);
        private bool Cascades=>AutoFalls.IsChecked==true;
        private readonly TextBlock _replacementNote=Muted("");
        private readonly Slider _hillAmount=new(){Minimum=1,Maximum=100,Value=55,Height=34,MinHeight=0};
        internal readonly ComboBox WildHeight=Options(Enumerable.Range(1,MaxHill).Select(n=>$"Maximum hill level · {n}").ToArray());
        private readonly TextBlock _hillAmountLabel=Muted("");
        private int[,] _workingGround,_workingTop;
        private Dictionary<int,DecorBook.Mark> _workingMarks;
        private HashSet<PixelPoint> _coverageCells;
        private HashSet<PixelPoint> _heldLayers;
        private int[,] SourceMap=>_workingGround??_w.Painted;
        private int[,] SourceTop=>_workingTop??_w.UpperOf(_w.OpenKey);
        private Dictionary<int,DecorBook.Mark> SourceMarks=>_workingMarks??_w._decor.Depth.GetValueOrDefault(_w.DepthKey);
        private bool HillsEnabled=>CreateHills.IsChecked==true;
        private bool ResetHeights=>OverwriteHeight.IsChecked==true;
        private bool ResetTerrain=>OverwriteTerrain.IsChecked==true;

        private Control LayerOptions()
        {
            CreateHills.IsChecked=Studio;
            AutoLinks.IsChecked=AutoFalls.IsChecked=Studio;
            ToolTip.SetTip(AutoLinks,"Link paths using bridges, ramps and trails. Tunnels are placed by hand, in Buildings.");
            ToolTip.SetTip(AutoFalls,"Place animated falls where a ledge meets a pool or drops to a lower shelf.");
            ToolTip.SetTip(SpanSaved,"Allow bridges over existing hills and water. Their ground stays intact. Use Remove crossing to lift a deck.");
            ToolTip.SetTip(CreateHills,"Generate hills with walkable ramps. Turn off to stop adding new hills and cliffs.");
            ToolTip.SetTip(OverwriteHeight,"Replace saved hills, cliffs and ramps. Turn off Create hills to flatten them.");
            ToolTip.SetTip(OverwriteTerrain,"Replace painted paths, water, biome floors and generated scenery. Hand-placed objects and crossings stay protected.");
            var rows=new StackPanel{Spacing=2};
            rows.Children.Add(Row(CreateHills,OverwriteHeight));
            rows.Children.Add(Row(OverwriteTerrain,SpanSaved));
            rows.Children.Add(Row(AutoLinks,AutoFalls));
            rows.Children.Add(SkyOptions());
            if(!Studio)
            {
                WildHeight.SelectedIndex=2;
                rows.Children.Add(WildHeight);
                WildHeight.SelectionChanged+=(_,_)=>Change();
                _hillAmountLabel.Width=110;
                _hillAmountLabel.VerticalAlignment=VerticalAlignment.Center;
                rows.Children.Add(new DockPanel{Children={Docked(_hillAmountLabel,Dock.Left),_hillAmount}});
            }
            rows.Children.Add(_replacementNote);
            void Change()
            {
                if(Studio){LayerHelp();StudioChange();return;}
                if(_updating)return;
                _refineMode=false;_previewWater=null;
                Settings();Refresh();
            }
            foreach(var box in new[]{CreateHills,OverwriteHeight,OverwriteTerrain,AutoLinks,AutoFalls,SpanSaved})box.IsCheckedChanged+=(_,_)=>Change();
            _hillAmount.ValueChanged+=(_,_)=>Change();
            LayerHelp();
            return rows;
        }
        private void LayerHelp()
        {
            bool locked=Studio && Locks.Any(k=>k.Key!="Polish" && k.Value.IsChecked==true);
            OverwriteTerrain.IsEnabled=OverwriteHeight.IsEnabled=!locked;
            CreateHills.IsEnabled=!locked;
            AutoLinks.IsEnabled=Locks.GetValueOrDefault("Paths")?.IsChecked!=true;
            SpanSaved.IsEnabled=AutoLinks.IsEnabled && AutoLinks.IsChecked==true;
            AutoFalls.IsEnabled=Locks.GetValueOrDefault("Water")?.IsChecked!=true;
            _hillAmountLabel.Text=$"Hills  {(int)_hillAmount.Value}%";
            _hillAmountLabel.IsVisible=_hillAmount.IsVisible=WildHeight.IsVisible=HillsEnabled;
            _replacementNote.Text=locked?"Unlock preview sections to change replacement options.":
                (ResetHeights?(HillsEnabled?"Rebuild hills. ":"Flatten hills. "):"Keep saved heights. ")+
                (ResetTerrain?"Replace paths, water and growth.":"Keep saved paths and water.");
        }

        // A saved bank or road already has a finished edge. Leave room for
        // that edge instead of pressing a second contour right up against it.
        private HashSet<PixelPoint> AwayFromSaved(HashSet<PixelPoint> free,Func<DecorBook.Mark,bool> match)
        {
            var room=new HashSet<PixelPoint>(free);
            foreach(var (p,m) in _known)
                if(match(m))foreach(var d in Steps)room.Remove(Move(p,d));
            return room;
        }

        // A saved biome floor can support a new hill without being repainted.
        // Keep it out of the other passes, which would replace its palette.
        private HashSet<PixelPoint> HillRoom(HashSet<PixelPoint> free)
        {
            var room=new HashSet<PixelPoint>(free);
            var top=SourceTop;
            var safe=new HashSet<PixelPoint>(_landings);
            ReserveCrossings(safe);
            if(!ResetTerrain)
            {
                var soil=_known.Where(k=>k.Value is { Terrain:"wild:soil", Stamp:null, Rise:0, Detail:<0 } &&
                    top[k.Key.Y,k.Key.X]<0 && OpenSoil(k.Value.Tile) && !safe.Contains(k.Key)).Select(k=>k.Key).ToArray();
                if(Studio && Dial("Coverage")<100)
                    soil=soil.OrderBy(p=>PatchNoise(p,805,(4+Dial("Region size")*.17)*1.6)).Take(soil.Length*Dial("Coverage")/100).ToArray();
                room.UnionWith(soil);
            }
            room.ExceptWith(safe);
            room.RemoveWhere(p=>Steps.Any(d=>{
                var q=Move(p,d);
                return (uint)q.X<_width && (uint)q.Y<_height && top[q.Y,q.X]>=0 && !_known.ContainsKey(q);
            }));
            return AwayFromSaved(room,m=>Elevation(m).Level>0);
        }

        // When the mask cuts a plateau or a pond, rebuild its exposed lip
        // on the inside of the selection. The unselected side stays exact.
        private void FinishCutEdges(Dictionary<PixelPoint,DecorBook.Mark> old,HashSet<PixelPoint> removed,
            Dictionary<PixelPoint,DecorBook.Mark> seated,Dictionary<PixelPoint,int> edgeTop,Func<PixelPoint,bool> outside)
        {
            var rim=new HashSet<PixelPoint>();
            var hills=new Dictionary<PixelPoint,Hill>();
            var water=new HashSet<PixelPoint>();
            var springs=new HashSet<PixelPoint>();
            var roads=new HashSet<PixelPoint>();
            foreach(var p in removed)
            {
                var m=old[p];
                if(seated.ContainsKey(p) || m.Stamp!=null)continue;
                bool high=Elevation(m).Level>0;
                if(!high && m.Terrain is not ("auto:lake" or "auto:path" or "dark:pool"))continue;
                if(!Steps.Any(d=>outside(Move(p,d)) && _known.TryGetValue(Move(p,d),out var n) &&
                    (high?Elevation(n).Level>0:n.Terrain==m.Terrain)))continue;
                rim.Add(p);
                if(high)hills[p]=Elevation(m) with {Ramp=false,Trail=false};
                else if(m.Terrain=="auto:lake")water.Add(p);
                else if(m.Terrain=="auto:path")roads.Add(p);
                else springs.Add(p);
            }
            if(rim.Count==0)return;
            if(water.Count>0)
            {
                var mask=_mask;
                try{_mask=water;PlanTerrain();}
                finally{_mask=mask;}
                foreach(var p in water)
                    if(Output.TryGetValue(p,out var m))Output[p]=m with {Bank=old[p].Bank};
                ContactDetails();
            }
            if(roads.Count>0)
            {
                var net=roads.Concat(_known.Where(k=>k.Value.Terrain=="auto:path" || k.Value.Ramp).Select(k=>k.Key)).ToHashSet();
                var road=new Contour((x,y)=>net.Contains(new(x,y)),true);
                foreach(var p in roads)
                {
                    int floor=SourceMap[p.Y,p.X];
                    Output[p]=new(PathBlend(p,net,floor,road),-1,"auto:path",Under:floor);
                }
            }
            if(springs.Count>0)
            {
                Contour Edge(bool hot)=>new((x,y)=>{
                    var q=new PixelPoint(x,y);
                    var m=springs.Contains(q)?old[q]:_known.GetValueOrDefault(q);
                    return m?.Terrain=="dark:pool" && IsLava(m)==hot;
                },true);
                var spring=Edge(false);var molten=Edge(true);
                foreach(var p in springs)
                {
                    int floor=SourceMap[p.Y,p.X];
                    bool lava=IsLava(old[p]);
                    int id=Canopy[p]=Variant(SpringTile(p,lava?molten:spring,ArtFor(floor),out int surface,lava));
                    Output[p]=new(floor,0,"dark:pool",Under:floor,Detail:id,Surface:surface,Plant:PoolKind(lava),WaterArt:true);
                }
            }
            if(hills.Count>0)PaintHills(hills);
            foreach(var p in rim)
            {
                if(!Output.TryGetValue(p,out var m))continue;
                seated[p]=_known[p]=_workingMarks[p.Y<<16|p.X]=m;
                SourceMap[p.Y,p.X]=m.Tile;
                edgeTop[p]=SourceTop[p.Y,p.X]=Canopy.GetValueOrDefault(p,-1);
            }
            Output.Clear();Canopy.Clear();
        }

        // Only this synchronous preview sees the replacement floor. A cancel,
        // failed render or later seed always starts at the saved field again.
        private void PlanLayers()
        {
            if(Studio && Comparing)return;
            if(!Generating || !Studio && (!HillsEnabled && !ResetHeights && !ResetTerrain || _refineMode))
            {PlanBiome();return;}
            if(Studio && !ResetHeights && !ResetTerrain){PlanGenerator();return;}
            bool whole=Studio || _whole.IsChecked==true;
            if(!whole && _mask.Count==0)return;
            if(_propsOnMap==null)FindProps();
            var original=_known;
            var objects=_propsOnMap;
            int oldSeed=_seed;
            _seed=(int)(WildSeed.Value??0);
            var protectedCells=new HashSet<PixelPoint>();
            ReserveCrossings(protectedCells);
            var occupied=_w._events.Select(ev=>new PixelPoint(ev.X,ev.Y)).ToHashSet();
            if(_w._project.Start is {Room:null} start && start.Map==_w._open.Id)occupied.Add(new(start.X,start.Y));
            // Protect the high ground supporting a span and the original
            // route through it, including its access ramps.
            bool Pool(DecorBook.Mark m)=>m?.Terrain is "auto:lake" or "dark:pool";
            var queue=new Queue<PixelPoint>(original.Where(k=>(k.Value.Crossing!=null || k.Value.Cascade!=null) &&
                (Elevation(k.Value).Level>0 || Pool(k.Value))).Select(k=>k.Key));
            var anchored=new HashSet<PixelPoint>();
            while(queue.TryDequeue(out var q))
            {
                if(!anchored.Add(q))continue;
                foreach(var d in Steps)
                {
                    var n=Move(q,d);
                    var other=original.GetValueOrDefault(n);
                    if(!anchored.Contains(n) && (Pool(original[q])?Pool(other):Elevation(other).Level>0))queue.Enqueue(n);
                }
            }
            protectedCells.UnionWith(anchored);
            _workingGround=(int[,])_w.Painted.Clone();
            _workingTop=(int[,])_w.UpperOf(_w.OpenKey).Clone();
            _workingMarks=new(_w._decor.Depth.GetValueOrDefault(_w.DepthKey)??new());
            _known=new(original);
            var replaced=new Dictionary<PixelPoint,DecorBook.Mark>();
            var clearedTop=new HashSet<PixelPoint>();
            try
            {
                bool InArea(PixelPoint p)=>whole || _mask.Contains(p);
                bool Candidate(PixelPoint p,DecorBook.Mark m)
                {
                    if(!InArea(p) || protectedCells.Contains(p) || occupied.Contains(p))return false;
                    int up=SourceTop[p.Y,p.X];
                    if(up>=0 && up!=m.Detail && up!=m.Crown)return false;
                    if(m.Stamp!=null && m.Terrain!="wild:tree")return false;
                    if(Elevation(m).Level>0)return ResetHeights;
                    return ResetTerrain && (m.Terrain is "auto:lake" or "dark:pool" or "auto:path" or
                        "wild:soil" or "wild:plant" or "wild:tree" || GroundDetail(m));
                }
                var remove=original.Where(k=>Candidate(k.Key,k.Value)).Select(k=>k.Key).ToHashSet();
                // Coverage is evaluated over the union of eligible and open
                // ground. A stamp cut by the boundary stays as one object.
                if(Studio && (Frozen("Ground") || Dial("Coverage")<100))
                {
                    if(Frozen("Ground"))
                    {
                        // Include the selected rim and whole objects even if
                        // those sites were kept out of the open floor pass.
                        _coverageCells=_lastWorld.ReplacementArea;
                        if(_coverageCells!=null)remove.IntersectWith(_coverageCells);
                    }
                    else
                    {
                        var all=OpenCells();all.UnionWith(remove);
                        double scale=4+Dial("Region size")*.17;
                        _coverageCells=all.OrderBy(p=>PatchNoise(p,805,scale*1.6)).Take(all.Count*Dial("Coverage")/100).ToHashSet();
                        remove.IntersectWith(_coverageCells);
                    }
                }
                foreach(var group in original.Where(k=>k.Value.Stamp!=null).GroupBy(k=>k.Value.Stamp))
                    if(group.Any(k=>!remove.Contains(k.Key)))foreach(var k in group)remove.Remove(k.Key);
                var seated=new Dictionary<PixelPoint,DecorBook.Mark>();
                foreach(var p in remove)
                {
                    var m=original[p];
                    int floor=ResetTerrain && m.Biome>0?m.GroundSource:OnHill(m)?m.HillBase-1:
                        m.RefineBase>0?m.RefineBase-1:m.Under>=0?m.Under:m.Tile;
                    if(floor<0 || !OpenSoil(floor) || ResetTerrain && floor>=BookMap.OwnBase)floor=Fallback;
                    if(!OpenSoil(floor))floor=52;
                    if(!Has(floor) && floor<_w._tiles.Count)TerrainPictures[floor]=FieldTile(floor);
                    if(!ResetTerrain && m.Terrain is "wild:tree" or "wild:plant")
                    {
                        // The trunk, crown and its depth anchor stay together
                        // when only the hill underneath them is flattened.
                        int tile=m.Tile==m.Under?floor:Variant(ArtFor(floor),1);
                        var level=m with {Tile=tile,Under=floor,Rise=0,Ramp=false,Trail=false,Ivy=0,HillBase=0,Surface=-1};
                        SourceMap[p.Y,p.X]=tile;
                        seated[p]=_known[p]=_workingMarks[p.Y<<16|p.X]=level;
                        continue;
                    }
                    SourceMap[p.Y,p.X]=floor;
                    if(SourceTop[p.Y,p.X]>=0){SourceTop[p.Y,p.X]=-1;clearedTop.Add(p);}
                    _known.Remove(p);
                    _workingMarks.Remove(p.Y<<16|p.X);
                    replaced[p]=ResetTerrain?new(floor,0):new(floor,0,m.Biome>0?"wild:soil":null,Biome:m.Biome,GroundSource:m.GroundSource);
                }
                var edgeTop=new Dictionary<PixelPoint,int>();
                // Reserved starts and events inside the selection must not
                // acquire a ring of new solid edges around their feet.
                if(!whole || _coverageCells!=null)
                    FinishCutEdges(original,remove,seated,edgeTop,p=>!InArea(p) || _coverageCells?.Contains(p)==false);
                _propsOnMap=objects.Where(o=>!o.Cells.All(p=>remove.Contains(p) && !seated.ContainsKey(p))).ToList();
                if(Studio)PlanGenerator();
                else
                {
                    _heldLayers=new(_known.Keys);
                    if(HillsEnabled)
                    {
                        var room=HillRoom(OpenCells());
                        room.ExceptWith(protectedCells);
                        room.ExceptWith(occupied);
                        if(!whole)room.IntersectWith(_mask);
                        var hills=Heights(room,4+Level(4)*.17,false);
                        PaintHills(hills);
                        foreach(var (p,m) in Output)
                        {
                            if(!hills.ContainsKey(p))continue;
                            _heldLayers.Remove(p);
                            replaced[p]=_known[p]=m;
                            _workingMarks[p.Y<<16|p.X]=m;
                            SourceMap[p.Y,p.X]=m.Tile;
                        }
                        Output.Clear();Canopy.Clear();
                    }
                    PlanBiome();
                }
                bool Included(PixelPoint p)=>InArea(p) && (Studio?
                    _lastWorld.Ground.ContainsKey(p) || _lastWorld.Hills.ContainsKey(p) || _lastWorld.Crags.ContainsKey(p) ||
                    _lastWorld.RouteCells.Contains(p):
                    !_heldLayers.Contains(p));
                foreach(var (p,m) in replaced)if(Included(p))Output.TryAdd(p,m);
                foreach(var p in clearedTop)if(Included(p))Canopy.TryAdd(p,-1);
                foreach(var p in Output.Keys.Concat(Canopy.Keys).Distinct().ToArray())
                {
                    // OpenCells allows ordinary grass at an event or start to
                    // share the surrounding floor palette. Keep that safe floor
                    // instead of punching a square hole in the finished region.
                    bool safeFloor=Studio && SourceMap[p.Y,p.X]==52 && SourceTop[p.Y,p.X]<0 && !_known.ContainsKey(p) &&
                        Output.GetValueOrDefault(p) is {Terrain:"wild:soil",Rise:0,Surface:<1,Crown:<0,Detail:<0,Stamp:null} &&
                        !Canopy.ContainsKey(p);
                    if(Included(p) && !protectedCells.Contains(p) && (!occupied.Contains(p) || safeFloor))continue;
                    Output.Remove(p);Canopy.Remove(p);
                }
                foreach(var (p,m) in seated)Output[p]=m;
                foreach(var (p,id) in edgeTop)if(id>=0 || clearedTop.Contains(p))Canopy[p]=id;
            }
            finally
            {
                _workingGround=_workingTop=null;_workingMarks=null;_coverageCells=_heldLayers=null;
                _known=original;_propsOnMap=objects;_seed=oldSeed;
            }
        }
    }
}
