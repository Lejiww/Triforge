using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Layout;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private readonly ToggleButton _expandedStyle=new(){Name="ExpandedStyle",Content="All tiles",Padding=new Thickness(8,5)};
    private readonly ToggleButton _vanillaStyle=new(){Name="VanillaStyle",Content="Vanilla",Padding=new Thickness(8,5)};
    private readonly ToggleButton _nativePlusStyle=new(){Name="NativePlusStyle",Content="Vanilla+",Padding=new Thickness(8,5)};
    private bool _changingAuthoringStyle;
    internal Task StyleChangeAction=Task.CompletedTask;
    private Control GlobalAuthoringStyle()
    {
        var header=new TextBlock{Text="Allowed",FontWeight=FontWeight.SemiBold,VerticalAlignment=VerticalAlignment.Center,Foreground=Ui.Gold};
        ToolTip.SetTip(header,"Which tiles may be drawn in this project. What is already on the maps stays.");ToolTip.SetTip(_expandedStyle,"All tiles: the game's, your own tilesets, and new ones the editor mixes (soft edges, biomes). What is already on the maps stays.");
        ToolTip.SetTip(_vanillaStyle,"Vanilla: only the game's own tiles. Your own tilesets are hidden.");
        ToolTip.SetTip(_nativePlusStyle,"Vanilla+: the game's own tiles, and corners it lacks put together from the game's own pictures. Nothing new is drawn.");
        _expandedStyle.Click+=(_,_)=>StyleChangeAction=ChangeGlobalStyle(false);
        _vanillaStyle.Click+=(_,_)=>StyleChangeAction=ChangeGlobalStyle(true);
        _nativePlusStyle.Click+=(_,_)=>StyleChangeAction=ChangeGlobalStyle(true,true);
        SyncGlobalStyle();
        return new Border{Background=Ui.Island2,CornerRadius=new CornerRadius(5),Padding=new Thickness(5,3),Child=new StackPanel{Orientation=Orientation.Horizontal,Spacing=4,Children={header,_vanillaStyle,_nativePlusStyle,_expandedStyle}}};
    }
    private void SyncGlobalStyle()
    {
        bool allowed=_project!=null&&_open!=null&&!_worldBroken&&!_changingAuthoringStyle;
        _vanillaStyle.IsChecked=VanillaOnly&&!NativeComposite;_nativePlusStyle.IsChecked=NativeComposite;_expandedStyle.IsChecked=!VanillaOnly;
        _nativePlusStyle.IsEnabled=_vanillaStyle.IsEnabled=_expandedStyle.IsEnabled=allowed;
    }
    private async Task ChangeGlobalStyle(bool vanilla,bool compose=false)
    {
        if(_changingAuthoringStyle||vanilla==VanillaOnly&&compose==NativeComposite||_project==null||_open==null){SyncGlobalStyle();return;}
        _changingAuthoringStyle=true;SyncGlobalStyle();
        try
        {
            int mode=Shapes is {Inline:true} p?p.BuildWorkspace?3:p.AreaGenerator?2:1:GeneratorsOpen?2:0;
            if(mode!=0)
            {
                await ChangeWorkspace(0);
                if(Shapes!=null||GeneratorsOpen)return; // Keep editing leaves the draft and style intact.
            }
            SetAuthoringStyle(vanilla,compose);
            if(mode!=0&&VanillaOnly==vanilla&&NativeComposite==compose)await ChangeWorkspace(mode);
        }
        finally{_changingAuthoringStyle=false;SyncGlobalStyle();}
    }
    internal bool VanillaOnly => _project?.VanillaTilesOnly == true;
    internal bool NativeComposite => VanillaOnly && _project.CompleteNativeCorners;
    private bool NativeAuthoringTile(int tile) => tile == -1 || tile >= 0 && BookMap.GameTile(tile) < (NativeComposite?_tiles.Count:_tiles.GameCount);
    private bool AllowedBrush(int[,] brush) => !VanillaOnly || brush.Cast<int>().All(NativeAuthoringTile);

    internal void SetAuthoringStyle(bool vanilla,bool compose=false)
    {
        if (vanilla == VanillaOnly && compose==NativeComposite || _painting || PaintingOnMap || Shapes != null || _clipboardBusy) return;
        var step = Begin("Allowed tiles: " + (vanilla ? (compose?"Vanilla+":"Vanilla") : "All tiles"), new[] { "world" });
        _project.VanillaTilesOnly = vanilla;
        _project.CompleteNativeCorners=vanilla&&compose;
        End(step);
        if (OpenPaints && !AllowedBrush(_brush)) SetBrush(new[,] { { AreaGround(LookArea) } });
        if (vanilla && _tool == PaintTool.Surface) SetTool(PaintTool.Pencil);
        _recent.Clear();
        BuildPalette();
        _state.Text = (vanilla ? (compose?"Vanilla+: the game's own tiles, with the corners it lacks. ":"Vanilla: only the game's own tiles. ") : "All tiles may be drawn. ") +
            "Nothing on the maps changed. Ctrl+Z takes it back.";
    }

    private Control AuthoringStyleControl()
    {
        var panel = new StackPanel { Spacing = 4, Margin = new Thickness(4, 2, 4, 6) };
        panel.Children.Add(NeighborViewPicker());
        var library = new Button { Content = "Tiles of the whole game…", HorizontalAlignment = HorizontalAlignment.Stretch };
        library.Click += (_, _) => _ = OpenTileLibrary(); panel.Children.Add(library);
        panel.Children.Add(Muted(VanillaOnly ? (NativeComposite?"Vanilla+: the game's own tiles, with the corners it lacks.":"Vanilla: only the game's own tiles. Vanilla+ adds the corners it lacks.") :
            "All tiles: the game's, your own and mixed ones."));
        if (VanillaOnly)
        {
            var generate = new Button { Content = "Make the whole map from the game's tiles…", HorizontalAlignment = HorizontalAlignment.Stretch };
            generate.Click += (_, _) => StartNativeField(); panel.Children.Add(generate);
        }
        return panel;
    }

    private void StartNativeField()
    {
        if (!OpenPaints || UpperPainting || Shapes != null) return;
        StartPaint("Native field");
        Shapes?.PreviewNativeField();
    }

    internal sealed partial class ShapeWindow
    {
        internal void PreviewNativeField()
        {
            Material.SelectedItem = "Native field";
            _instant.IsChecked = false;
            _mask = (from y in Enumerable.Range(0, _height) from x in Enumerable.Range(0, _width) select new PixelPoint(x, y)).ToHashSet();
            Refresh();
        }

        internal readonly ComboBox NativeLandscape=Options("Mixed countryside","Mountain country","Coast and lakes","Wetland","Settlement","Ocean islands");
        internal readonly Slider NativeIslandDensity=new(){Minimum=0,Maximum=100,Value=45,IsSnapToTickEnabled=true,TickFrequency=1};
        internal readonly Slider NativeIslandSize=new(){Minimum=0,Maximum=100,Value=68,IsSnapToTickEnabled=true,TickFrequency=1};
        internal readonly Slider NativeIslandSpacing=new(){Minimum=0,Maximum=100,Value=50,IsSnapToTickEnabled=true,TickFrequency=1};
        private StackPanel _nativeOceanControls;
        internal readonly CheckBox NativeWater=new(){Content="Lake and coast",IsChecked=true};
        internal readonly CheckBox NativeCliffs=new(){Content="Cliffs",IsChecked=true};
        internal readonly CheckBox NativePaths=new(){Content="Paths",IsChecked=true};
        internal readonly CheckBox NativeVegetation=new(){Content="Vegetation",IsChecked=true};
        internal readonly CheckBox NativeBuildings=new(){Content="Buildings (no rooms inside)"};
        internal readonly ComboBox NativeTrailWidth=Options("Narrow (1 tile)","Standard (3 tiles)","Wide (5 tiles)");
        private readonly TextBlock _nativeInfo=Muted("");
        private StackPanel _nativeControls;
        private bool _nativeChanging;
        private readonly Dictionary<(string,ushort,ushort,ushort,ushort),NativeChoice[]> _nativeCorners=new();
        private readonly record struct NativeChoice(int Tile,int Rank,bool Approximate);
        private bool _nativeApproxUsed;
        private int[] _nativeLocalIds;
        private bool NativeWaterAvailable=>_w.LakeAvailable && Has(717);

        private Control NativeFieldControls()
        {
            if(DarkField)NativeLandscape.ItemsSource=NativeLandscape.Items.Cast<string>()
                .Concat(new[]{"Skull Woods","Dark Death Mountain","Misery Mire","Village of Outcasts"}).ToArray();
            NativeLandscape.SelectedIndex=DarkField?DefaultDarkClimate-8+6:0; NativeTrailWidth.SelectedIndex=1;
            if(DarkField)
            {
                int choice=NativeLandscape.SelectedIndex;
                NativeWater.IsChecked=choice==8;NativeCliffs.IsChecked=choice==7;NativePaths.IsChecked=choice==9;
                NativeBuildings.IsChecked=choice==9;NativeVegetation.IsChecked=choice!=7;
            }
            _nativeControls=new StackPanel{Spacing=4,Children={Head("Landscape"),NativeLandscape,
                Row(NativeWater,NativeCliffs),Row(NativePaths,NativeVegetation),Head("Trail width"),NativeTrailWidth,NativeBuildings,
                Muted("Uses only this map's own game tiles. Buildings are only for looks: nobody can go in."),_nativeInfo}};
            _nativeOceanControls=new StackPanel{Spacing=2,IsVisible=false};
            foreach(var (title,slider) in new[]{("Island density",NativeIslandDensity),("Island size",NativeIslandSize),("Island spacing",NativeIslandSpacing)})
            {
                var label=Muted(title+" · "+(int)slider.Value);_nativeOceanControls.Children.Add(label);_nativeOceanControls.Children.Add(slider);
                slider.ValueChanged+=(_,_)=>{label.Text=title+" · "+(int)slider.Value;if(!_nativeChanging&&ApplyButton!=null&&Style=="Native field")Refresh();};
            }
            _nativeControls.Children.Insert(2,_nativeOceanControls);
            NativeLandscape.SelectionChanged+=(_,_)=>{
                _nativeChanging=true;
                _nativeOceanControls.IsVisible=NativeLandscape.SelectedIndex==5;
                NativeWater.IsChecked=NativeLandscape.SelectedIndex is not (1 or 4 or 6 or 7 or 9);
                NativeCliffs.IsChecked=NativeLandscape.SelectedIndex is 0 or 1 or 7;
                NativePaths.IsChecked=NativeLandscape.SelectedIndex is not (2 or 3 or 5 or 6 or 7 or 8);
                NativeVegetation.IsChecked=NativeLandscape.SelectedIndex!=7;NativeBuildings.IsChecked=NativeLandscape.SelectedIndex is 4 or 9;
                _nativeChanging=false;if(ApplyButton!=null && Style=="Native field")Refresh();
            };
            NativeTrailWidth.SelectionChanged+=(_,_)=>{if(ApplyButton!=null && Style=="Native field")Refresh();};
            foreach(var box in new[]{NativeWater,NativeCliffs,NativePaths,NativeVegetation,NativeBuildings})
                box.IsCheckedChanged+=(_,_)=>{if(!_nativeChanging && ApplyButton!=null && Style=="Native field")Refresh();};
            return _nativeControls;
        }
        private void NativeFieldSettings()
        {
            if(_nativeControls==null)return;
            _nativeControls.IsVisible=Style=="Native field" && _w.VanillaOnly;
            NativeWater.IsEnabled=NativeWaterAvailable;
        }
        private void PlanNativeField()
        {
            var reserved = _w._events.Select(e => new PixelPoint(e.X, e.Y)).ToHashSet();
            if(_w._project.Start is {Room:null} start && start.Map==_w._open.Id)reserved.Add(new(start.X,start.Y));
            var old=SourceMarks??new();var top=SourceTop;
            bool Keep(PixelPoint p) => reserved.Contains(p) || top[p.Y,p.X]>=0 || !_w.NativeAuthoringTile(SourceMap[p.Y,p.X]) ||
                old.ContainsKey(p.X|(p.Y<<16)) && _protect.IsChecked==true || _protect.IsChecked == true && !_ground.Contains(SourceMap[p.Y,p.X]);
            var free=_mask.Where(p=>!Keep(p)).ToHashSet();
            var floor = _local.Where(_w.NativeAuthoringTile).Prepend(_base).Where(_w.NativeAuthoringTile).Distinct().ToArray();
            foreach (var p in free)Output[p] = new(floor[Noise(p.X, p.Y) % floor.Length], 0);
            var warnings=new List<string>();_nativeApproxUsed=false;
            void Layer(string tag,HashSet<PixelPoint> shape)
            {
                if(shape.Count==0)return;
                // Keep existing features out of the generator's new footprint and leave each pass transactional.
                var before=new Dictionary<PixelPoint,DecorBook.Mark>(Output);
                try{PlanTerrain(nativeTag:tag,nativeMask:shape);free.ExceptWith(shape);free.ExceptWith(Output.Where(o=>o.Value.Terrain!=null).Select(o=>o.Key));}
                catch(InvalidOperationException){Output.Clear();foreach(var (k,m) in before)Output[k]=m;warnings.Add(tag[5..]+": the game has no fitting corner for this shape");}
            }
            int profile=NativeLandscape.SelectedIndex;
            double scale=Math.Max(3,Math.Min(_width,_height)/4.0);
            if(NativeWater.IsChecked==true && NativeWaterAvailable)
            {
                var water=Patches(free,profile==8?.52:profile is 2 or 3?.34:.20,582,scale,.12,7,cleanupOverride:40);
                if(profile==5){var oceanStart=_w._project.Start is {Room:null} home && home.Map==_w._open.Id?new PixelPoint(home.X,home.Y):(PixelPoint?)null;
                    var ocean=OceanIslands(_width,_height,_seed,(int)NativeIslandDensity.Value,(int)NativeIslandSize.Value,(int)NativeIslandSpacing.Value,68,65,oceanStart);
                    water=free.Where(p=>ocean.Heights[p.Y,p.X]<=0 && !reserved.Any(q=>Math.Abs(q.X-p.X)<=2&&Math.Abs(q.Y-p.Y)<=2)).ToHashSet();}
                if(profile==2)
                {
                    int depth=Math.Max(2,_width/5);
                    water.UnionWith(free.Where(p=>p.X<=depth+(int)(2*Math.Sin(p.Y*.35+_seed))));
                }
                Layer("auto:lake",NativeFootprint(water,free));
            }
            else if(NativeWater.IsChecked==true)warnings.Add("water: this area's tiles have no water");
            if(NativeCliffs.IsChecked==true)
            {
                var cliffs=Patches(free,profile is 1 or 7?.46:.23,15,scale*1.1,.16,7,cleanupOverride:35);
                Layer("auto:cliff",NativeFootprint(cliffs,free));
            }
            var occupied = new HashSet<PixelPoint>();
            void Scatter(List<int[,]> stamps,int probability,string tag,int salt,bool forceOne=false)
            {
                if(stamps.Count==0)return;int placed=0;
                foreach(var p in free.OrderBy(p=>Noise(p.X,p.Y,salt)))
                {
                    if((!forceOne || placed>0) && Noise(p.X,p.Y,salt+1)>=probability)continue;
                    int first=Noise(p.X,p.Y,salt+2);int[,] stamp=null;PixelPoint[] cells=null;
                    // (the one that must be there: whichever of them fits)
                    for(int i=0;i<(forceOne&&placed==0?stamps.Count:1);i++)
                    {
                        var s=stamps[(first+i)%stamps.Count];
                        cells=(from y in Enumerable.Range(0,s.GetLength(0)) from x in Enumerable.Range(0,s.GetLength(1)) select new PixelPoint(p.X+x,p.Y+y)).ToArray();
                        if(cells.All(q=>free.Contains(q)&&!occupied.Contains(q))){stamp=s;break;}
                    }
                    if(stamp==null)continue;
                    placed++;string key=$"native:{salt}:{_seed}:{p.X}:{p.Y}";
                    foreach(var q in cells)
                    {
                        occupied.Add(q);int tile=stamp[q.Y-p.Y,q.X-p.X];if(tile<0)continue;
                        Output[q]=new(tile,p.Y+stamp.GetLength(0),tag,key,Under:Output[q].Tile);
                    }
                }
            }
            var houses=new List<int[,]>();
            if(NativeBuildings.IsChecked==true)
            {
                houses=_objects.Where(k=>k.Key.StartsWith("Buildings & doors")).Select(k=>k.Value).Where(_w.AllowedBrush).Where(a=>a.Length>=9).ToList();
                if(houses.Count==0)warnings.Add("buildings: this area's tiles have no whole building");
                // (one house first: the paths can take the last place that is large enough)
                Scatter(houses,0,"native:building",211,true);
                free.ExceptWith(occupied);
            }
            if(NativePaths.IsChecked==true)
            {
                var paths=NativeTrails(free,1+2*Math.Max(0,NativeTrailWidth.SelectedIndex));
                Layer("auto:path",paths);
            }
            Scatter(houses,Math.Min(240,(int)_density.Value*4),"native:building",211);
            if(NativeVegetation.IsChecked==true)
            {
                if(profile==6)
                {
                    Scatter(_trees.Where(_w.AllowedBrush).ToList(),(int)_density.Value*45,"native:vegetation",93,true);
                    Scatter(_shrubs.Where(_w.AllowedBrush).ToList(),(int)_density.Value*9,"native:vegetation",94);
                }
                else if(profile is 7 or 8 or 9)
                {
                    Scatter(_trees.Where(_w.AllowedBrush).ToList(),(int)_density.Value*(profile==7?4:12),"native:vegetation",93);
                    Scatter(_shrubs.Where(_w.AllowedBrush).ToList(),(int)_density.Value*(profile==8?22:14),"native:vegetation",94);
                }
                else Scatter(_trees.Concat(_shrubs).Where(_w.AllowedBrush).ToList(),(int)_density.Value*14,"native:vegetation",93);
            }
            if(_nativeApproxUsed)warnings.Add("Some corners use the closest game tile: check where Link can walk there.");
            _nativeInfo.Text=warnings.Count==0?"Only the game's own tiles are used.":string.Join("; ",warnings);
        }

        // Native shores and faces occupy several neighboring whole tiles.
        // Drop one-cell spikes and narrow dangling bits from automatic masks.
        // A protected tile is never included; map-edge continuations stay open.
        private HashSet<PixelPoint> NativeFootprint(HashSet<PixelPoint> shape,HashSet<PixelPoint> free)
        {
            if(shape.Count==0)return shape;
            bool At(PixelPoint p)=>shape.Contains(new(Math.Clamp(p.X,0,_width-1),Math.Clamp(p.Y,0,_height-1)));
            var thick=new HashSet<PixelPoint>();
            foreach(var p in shape)
            {
                if(Enumerable.Range(-1,3).Any(y=>Enumerable.Range(-1,3).Any(x=>!At(new(p.X+x,p.Y+y)))))continue;
                for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)
                {
                    var n=new PixelPoint(p.X+x,p.Y+y);
                    if(shape.Contains(n)&&free.Contains(n))thick.Add(n);
                }
            }
            // Do not silently remove a feature on a small or tightly edited map.
            if(thick.Count==0)return shape;
            // Close tiny inward notches, but keep the broad silhouette and any
            // user-protected cells. These are the shapes the native bank set supports.
            var fill=free.Where(p=>!thick.Contains(p)&&Steps.Count(d=>thick.Contains(Move(p,d)))>=3).ToArray();
            thick.UnionWith(fill);
            return thick;
        }

        // Build one connected network through available ground, rather than stamping a
        // W-E stripe which abruptly disappears into lakes or cliffs. Prefer broad land,
        // but still permit narrow passages; widen only over connected, available cells.
        private HashSet<PixelPoint> NativeTrails(HashSet<PixelPoint> free,int width)
        {
            if(free.Count==0)return new();
            var seen=new HashSet<PixelPoint>();var largest=new HashSet<PixelPoint>();
            foreach(var root in free.OrderBy(p=>p.Y).ThenBy(p=>p.X))
            {
                if(!seen.Add(root))continue;
                var region=new HashSet<PixelPoint>{root};var q=new Queue<PixelPoint>();q.Enqueue(root);
                while(q.TryDequeue(out var p))
                    foreach(var d in Steps)
                    {
                        var next=Move(p,d);
                        if(free.Contains(next)&&seen.Add(next)){region.Add(next);q.Enqueue(next);}
                    }
                if(region.Count>largest.Count)largest=region;
            }
            int radius=width/2;
            var hub=largest.OrderBy(p=>Math.Abs(p.X-_width/2)+Math.Abs(p.Y-_height/2)).ThenBy(p=>p.Y).ThenBy(p=>p.X).First();
            var prev=new Dictionary<PixelPoint,PixelPoint>{{hub,hub}};
            var cost=new Dictionary<PixelPoint,double>{{hub,0}};
            var queue=new PriorityQueue<PixelPoint,double>();queue.Enqueue(hub,0);
            while(queue.TryDequeue(out var p,out var c))
            {
                if(c>cost[p])continue;
                foreach(var d in Steps)
                {
                    var n=Move(p,d);if(!largest.Contains(n))continue;
                    int blocked=Steps.Count(s=>!largest.Contains(Move(n,s)));
                    double next=c+1+blocked*radius*1.4+PatchNoise(n,464,4.8)*1.8;
                    if(next>=cost.GetValueOrDefault(n,double.MaxValue))continue;
                    cost[n]=next;prev[n]=p;queue.Enqueue(n,next);
                }
            }
            var roads=new HashSet<PixelPoint>{hub};
            foreach(var target in new[]{new PixelPoint(0,_height/2),new PixelPoint(_width-1,_height/2),
                                        new PixelPoint(_width/2,_height-1)})
            {
                var end=largest.OrderBy(p=>Math.Abs(p.X-target.X)+Math.Abs(p.Y-target.Y)).ThenBy(p=>p.Y).ThenBy(p=>p.X).First();
                for(var p=end;;p=prev[p]){roads.Add(p);if(p==hub)break;}
            }
            for(int i=0;i<radius;i++)
            {
                var expanded=roads.SelectMany(p=>Steps.Select(d=>Move(p,d))).Where(largest.Contains).ToArray();
                roads.UnionWith(expanded);
            }
            return roads;
        }

        // Original native path pieces, including the game's four concave corners.
        // They already agree at their borders. For a one-tile channel, preserve a
        // continuous dirt centre rather than guessing two incompatible cut edges.
        private int NativePathTile(PixelPoint p,HashSet<PixelPoint> shape)
        {
            bool At(int x,int y)=>shape.Contains(new(p.X+x,p.Y+y));
            bool l=At(-1,0),r=At(1,0),u=At(0,-1),d=At(0,1);
            int col=!l&&r?0:l&&!r?2:1,row=!u&&d?0:u&&!d?2:1;
            int[,] sample={{158,159,380},{169,198,377},{173,165,172}};
            int tile=sample[row,col];
            if(l&&r&&u&&d)
            {
                var missing=new[]{(!At(-1,-1),163),(!At(1,-1),511),(!At(-1,1),452),(!At(1,1),164)}
                    .Where(c=>c.Item1).ToArray();
                if(missing.Length==1 && Has(missing[0].Item2))tile=missing[0].Item2;
                else if(Has(171) && Noise(p.X,p.Y)<_density.Value*14)tile=171;
            }
            // A tile absent from the current look must not be blindly borrowed
            // from a different graphics bank.
            return Has(tile)&&tile<_w._tiles.GameCount?tile:-1;
        }

        // The square families used by Edge for natural ground, banks and ledges.
        // Other native art may share walk/water/wall collision (tree crowns, fences,
        // waterfall foam). Penalize those unrelated graphics when rounding a bank.
        private static readonly HashSet<int> NativeTerrainGraphics=new()
        {
            0xaa,0xa0,0xa1,0xa2,0xa4,0xaf,0xb0,0xb1,0xb2,0xb4,0xbe,
            0x43,0x44,0x46,0x4c,0x4d,0x4e,0x4f,0x52,0x53,0x54,0x56,0x5b,0x5c,0x5d,
            0x60,0x61,0x62,0x64,0x66,0x6a,0x6c,0x6d,0x74,0x76,0x7a,0x7b,0x7c,0x7d,
            0x80,0x81,0x82,0x83,0x1c0,0x1c1,0x1c2,0x1c3,0x1c5,0x1d0,0x1d1,0x1d2,0x1d3,0x1d4,0x1fe,
            // Additional original sloping banks, dark middle cliff faces and
            // diagonal lip pieces found in real native ponds and ledges.
            0x40,0x41,0x42,0x47,0x48,0x50,0x51,0x63,0x86,0x87,0x94,0x96,0x97,0xa7,0xa8,0xb7,0xb8,
            0x1ce,0x1e0,0x1f0,0x1f2,
            0x8c,0x8d,0x8e,0x8f,0x9c,0x9e,0xba
        };

        // The animated wet lip is different from the dark rock face (1F0/1F2)
        // which both dry cliffs and recessed lakes legitimately use.
        private static bool NativeWetGraphic(int g)=>g is >=0x1c0 and <=0x1df or 0x1fe;

        private static int NativeCollisionClass(int type)=>type switch
        {
            0 or 4 or 5 or 6 or 7 or 0x40 or 0x48 or 0x4a => 0,
            0x08 or 0x09 => 1,
            0x01 or 0x02 or 0x03 or 0x26 or 0x27 or 0x43 or >=0x10 and <=0x13 => 2,
            >=0x18 and <=0x1b or >=0x28 and <=0x2f=>3,
            _=>100+type // never introduce unrelated special behaviors
        };
        private int NativeCorner(ushort[] words,string terrainTag)
        {
            var choice=NativeChoices(words,terrainTag)[0];
            _nativeApproxUsed|=choice.Approximate;
            return choice.Tile;
        }

        private NativeChoice[] NativeChoices(ushort[] words,string terrainTag)
        {
            // Prefer exact behavior in every quadrant, then whole native pieces with matching
            // water/ledge/wall families. Never allocate an invented tile for a missing corner.
            var model=_w._tiles;var key=(terrainTag,words[0],words[1],words[2],words[3]);
            if(_nativeCorners.TryGetValue(key,out var known))return known;
            var wanted=words.Select(w=>model.TypeOf(w)).ToArray();var families=wanted.Select(NativeCollisionClass).ToArray();
            // Only tiles the actual source look uses. This is crucial: a native ID may depict a
            // different object in another graphics bank even when its collision type matches.
            _nativeLocalIds??=_w._openPicture.PaletteIds.Where(t=>t>=0 && t<model.GameCount).Distinct().ToArray();
            var candidates=new List<NativeChoice>();
            var cleanCandidates=new List<NativeChoice>();
            int wantedWater=families.Count(c=>c==1);
            bool bank=terrainTag is "auto:lake" or "auto:cliff";
            foreach(int t in _nativeLocalIds)
            {
                // Wet-bank graphics can have wall or ledge collision as well as
                // water collision. Never insert blue shoreline art into a dry cliff.
                if(terrainTag!="auto:lake" && Enumerable.Range(0,4).Any(q=>NativeWetGraphic(model.Square(t,q)&511)))continue;
                int matches=0,graphics=0,oriented=0,types=0,behavior=0,common=0,pixels=0,foreign=0,colourDistance=0;
                int[] actual=Enumerable.Range(0,4).Select(q=>model.TypeOf(model.Square(t,q))).ToArray();
                var classes=actual.Select(NativeCollisionClass).ToArray();
                if(!bank && classes.Any(c=>!families.Contains(c) && !(c is 2 or 3 && families.Any(f=>f is 2 or 3))))continue;
                if(bank)
                {
                    // A complete native corner can move a lip across one quadrant.
                    // Keep actual water and cliffs, but let the joint solver choose
                    // the supported native shape rather than pinning every 8px family.
                    int water=classes.Count(c=>c==1);
                    if(classes.Any(c=>c>=100&&!families.Contains(c)))continue;
                    if(terrainTag=="auto:cliff"&&water!=0)continue;
                    if(terrainTag=="auto:lake"&&(wantedWater>=2&&water==0 || wantedWater==0&&water>1 || Math.Abs(wantedWater-water)>2))continue;
                    if(families.Any(c=>c is 2 or 3)&&!classes.Any(c=>c is 2 or 3)&&water==0)continue;
                }
                else
                {
                    if(families.Contains(1) && !classes.Contains(1))continue;
                    if(families.Any(c=>c is 2 or 3) && !classes.Any(c=>c is 2 or 3))continue;
                }
                if(families.Where(c=>c>=100).Distinct().Any(c=>!classes.Contains(c)))continue;
                for(int q=0;q<4;q++)
                {
                    ushort sq=model.Square(t,q);
                    if(!NativeTerrainGraphics.Contains(sq&511) && (sq&511)!=(words[q]&511))foreign++;
                    if(sq==words[q])matches++;
                    else if((sq&511)==(words[q]&511))
                    {
                        graphics++;
                        if((sq&0xc000)==(words[q]&0xc000))oriented++;
                    }
                    // Compare visible pixels including palette and orientation, not
                    // just the square index. This favors compatible grass lips and
                    // water banks rather than a rotated rock or unrelated object.
                    int a=sq,b=words[q];
                    var ap=_atlas.Squares[a&511];var bp=_atlas.Squares[b&511];
                    var ac=_atlas.Colors[(a>>10)&7];var bc=_atlas.Colors[(b>>10)&7];
                    for(int j=0;j<64;j++)
                    {
                        int ai=j^((a&0x4000)!=0?7:0)^((a&0x8000)!=0?56:0);
                        int bi=j^((b&0x4000)!=0?7:0)^((b&0x8000)!=0?56:0);
                        uint ca=ac[ap[ai]],cb=bc[bp[bi]];
                        if(ca==cb)pixels++;
                        else colourDistance+=Math.Abs((int)(ca&255)-(int)(cb&255))+
                            Math.Abs((int)((ca>>8)&255)-(int)((cb>>8)&255))+
                            Math.Abs((int)((ca>>16)&255)-(int)((cb>>16)&255));
                    }
                    if(actual[q]==wanted[q])types++;if(classes[q]==families[q])behavior++;
                }
                foreach(int c in families.Distinct())common+=Math.Min(classes.Count(v=>v==c),families.Count(v=>v==c));
                // Pixel agreement is especially useful for missing composite corners.
                // Exact whole squares, correct orientation and matching collision still
                // outrank visually similar but incompatible pieces.
                int rank=matches*2048+oriented*512+graphics*128+pixels*12+behavior*512+common*128+types*64-foreign*6000-colourDistance/12;
                var candidate=new NativeChoice(t,rank,types!=4 || pixels<256);
                candidates.Add(candidate);
                if(foreign==0) cleanCandidates.Add(candidate);
            }
            if(candidates.Count==0)throw new InvalidOperationException("The game has no tile for this corner. Change the shape a little, or set Allowed to All tiles.");
            if(bank && cleanCandidates.Count>0)candidates=cleanCandidates;
            if(bank)
            {
                NativeReferencePairs();
                var authored=terrainTag=="auto:lake"?_nativeLakeTiles:_nativeDryTiles;
                // Favor matching pieces from the same real shoreline/ledge family,
                // rather than inserting a dark raised-cliff cap into a wet lake bank.
                // Keep whole flat floor where the recipe calls for it.
                if(authored.Count>0 && !words.All(w=>w==0x08aa))
                {
                    var local=candidates.Where(c=>authored.Contains(c.Tile)).ToList();
                    if(local.Count>0)candidates=local;
                }
            }
            return _nativeCorners[key]=candidates.OrderByDescending(c=>c.Rank).ThenBy(c=>c.Tile).Take(bank?42:18).ToArray();
        }

    }
}
