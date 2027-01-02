using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal readonly ToggleButton BuildMode=new(){Content="Buildings"};
    internal readonly ToggleButton EventMode=new(){Name="EventPlacementMode",Content="Events"};
    private readonly StackPanel _modesRow=new(){Orientation=Orientation.Horizontal,Spacing=5};
    private readonly Border _shelf=new(){Background=Ui.Island,IsVisible=false};
    private ScrollViewer _pinScroll;
    private readonly StackPanel _pinsRow=new(){Orientation=Orientation.Horizontal,Spacing=4};
    internal readonly ToggleButton StampMode=new(){Name="TilesMode",Content="Tiles"}, PaintMode=new(){Name="TerrainMode",Content=TerrainName}, GenerateMode=new(){Content="Generate"};
    internal readonly ToggleButton LibraryLayout=new(){Content="Side panel"}, CanvasLayout=new(){Content="Bar below"};
    private Control _layouts;
    private readonly Button _inspectorToggle=new(){Content="Settings"};
    private readonly List<string> _favorites=["Dirt path","Lake","Cliff","Grove","Meadow","Biome brush","Hills & ramps","Bridges & tunnels","Structures"];
    private bool _collapsed;
    private bool _modifierMapMenu=true;
    private Control _recipes;
    internal readonly Dictionary<string,Button> GeneratorButtons=new();
    private void FitGenerator(Window window)
    {
        if(Screens.ScreenFromWindow(this) is not {} screen)return;
        double width=screen.WorkingArea.Width/screen.Scaling-32;
        double height=screen.WorkingArea.Height/screen.Scaling-54;
        if(window.Width>width || window.Height>height)window.WindowState=WindowState.Maximized;
        window.WindowStartupLocation=WindowStartupLocation.CenterOwner;
    }
    private string LayoutFile=>Path.Combine(TerrainFolder,"gd-workspace.txt");
    private bool GeneratorsOpen=>_recipes!=null;
    private void StoreWorkspace()
    {
        if(SelfTesting)return;
        try
        {
            Directory.CreateDirectory(TerrainFolder);
            // (the panels' places are in gd-layouts.json; here they are only for an older editor that reads this file)
            File.WriteAllLines(LayoutFile,OldDockLines().Concat(_favorites));
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){ _state.Text=e.Message; }
    }

    private Control WorkflowBar()
    {
        Func<Docking.DockLayout> old=null;
        if(!SelfTesting)
        {
            try
            {
                if(File.Exists(LayoutFile))
                {
                    var lines=File.ReadAllLines(LayoutFile);
                    old=()=>OldDocks(lines);
                    _favorites.Clear();
                    var menu=lines.FirstOrDefault(x=>x.StartsWith("@mapmenu "));
                    if(menu!=null&&bool.TryParse(menu[9..],out var modifier))_modifierMapMenu=modifier;
                    _favorites.AddRange(lines.Skip(1).Where(x=>x.Length>0 && !x.StartsWith("@")).Distinct());
                }
            }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException){ _state.Text=e.Message; }
        }
        LoadLayouts(old);
        _map.ModifiedContext=_modifierMapMenu;
        StampMode.Click+=(_,_)=>SwitchWorkspace(0);
        PaintMode.Click+=(_,_)=>SwitchWorkspace(1);
        BuildMode.Click+=(_,_)=>SwitchWorkspace(3);
        ToolTip.SetTip(BuildMode,"Houses, shops, castles, walls and bridges, on the ground layer of an outside map of your own");
        GenerateMode.Click+=(_,_)=>SwitchWorkspace(2);
        EventMode.Click+=(_,_)=>SwitchWorkspace(4);
        LibraryLayout.Click+=(_,_)=>ChangeLayout(false);
        CanvasLayout.Click+=(_,_)=>ChangeLayout(true);
        _inspectorToggle.Click+=(_,_)=>{_collapsed=!_collapsed;ArrangeWorkspace();};
        ToolTip.SetTip(EventMode,"People, enemies, chests, doors to other maps and everything that happens (F7)");
        ToolTip.SetTip(StampMode,"The tileset: choose tiles and draw them on the map, one at a time or several as a stamp");
        ToolTip.SetTip(GenerateMode,"Let the editor make a whole map, a village, a world, a dungeon or a cave. You see it before anything changes");
        ModeTab(StampMode,"#86ceff","M3 3H10V10H3ZM14 3H21V10H14ZM3 14H10V21H3ZM14 14H21V21H14Z");
        ModeTab(PaintMode,"#86dfad","M9 13L18 3Q22 1 21 6L12 16ZM9 13C3 13 6 19 2 20Q12 23 12 16"); NameTerrainTab();
        ModeTab(BuildMode,"#ffab84","M2 11L12 2L22 11M5 9V21H19V9M10 21V14H14V21");
        ModeTab(EventMode,"#f1c17e",Ui.LayerEvents.Data);
        ModeTab(GenerateMode,"#c7a6ff","M10 4L12 11L19 13L12 15L10 22L8 15L1 13L8 11ZM19 1V7M16 4H22");
        _workspaceRoot.SizeChanged += (_,_) => {
            bool compact=_workspaceRoot.Bounds.Width<1120;
            foreach(var button in _modeColors.Keys)
                if(button.Content is StackPanel panel&&panel.Children.LastOrDefault() is TextBlock label)label.IsVisible=!compact;
            Avalonia.Threading.Dispatcher.UIThread.Post(()=>{UpdateQuickPlacementBar();ApplyEventListDockLayout();if(StampWorkshopActive)ArrangeStampOptions();}); };
        _inspectDock.PropertyChanged += (_,e) => { if(e.Property==IsVisibleProperty) SyncDocks(); };
        ToolTip.SetTip(LibraryLayout,"Show the brushes beside the map");
        ToolTip.SetTip(CanvasLayout,"More room for the map: your brushes in a bar below it");
        var line=new Border{Width=1,Background=Ui.Line,Margin=new Thickness(4,4,10,4)};
        var modeAndPlacement=new WrapPanel{ItemSpacing=12,LineSpacing=4,VerticalAlignment=VerticalAlignment.Center,
            Children={_modesRow,GlobalAuthoringStyle(),WorkspacePanelsBar()}};
        var bar=new DockPanel{Margin=new Thickness(0,4,10,4),Children={Docked(line,Dock.Left),modeAndPlacement}};
        ArrangeWorkspace();
        return bar;
    }

    // The same tool draws hills and lakes outside and walls and floors in a room: the tab says which.
    private const string TerrainName = "Terrain";
    private string TerrainTabName => InRoomObjects || _open?.Kind == MapKind.Room ? "Walls & floors" : TerrainName;
    private void NameTerrainTab()
    {
        string name = TerrainTabName;
        ToolTip.SetTip(PaintMode, name == TerrainName
            ? "Paths, lakes, cliffs, trees and plants: draw the shape, the edges and corners are set for you (T)"
            : "Draw walls, floors, passages, pits and furniture in the room: the edges and corners are set for you (T)");
        if (PaintMode.Content is StackPanel panel && panel.Children.LastOrDefault() is TextBlock label) label.Text = name;
        Avalonia.Automation.AutomationProperties.SetName(PaintMode, name);
    }

    private void ChangeLayout(bool canvas)
    {
        _canvasFirst=canvas;
        _mapFocus=false;
        _collapsed=false;
        KeepLayout();
        ArrangeWorkspace();
    }

    internal Task WorkspaceSwitch = Task.CompletedTask;
    internal Func<bool,int> TestSwitchChoice;

    private void SwitchWorkspace(int mode) => WorkspaceSwitch = ChangeWorkspace(mode);

    private async Task ChangeWorkspace(int mode)
    {
        // Restore the actual selection while a request is pending. Nothing leaves the map
        // before the destination is checked and the author has dealt with the preview.
        ArrangeWorkspace();
        if (_painting || _picking || _committingPaint || _preparingPaint || _askingDraft ||
            Shapes is { Inline:false } or { Drawing:true } || !GeneratorCommit.IsCompleted) return;
        if (mode == 0 && StampMode.IsChecked == true || mode == 1 && PaintMode.IsChecked == true ||
            mode == 2 && GenerateMode.IsChecked == true && GeneratorsOpen || mode == 3 && BuildMode.IsChecked == true || mode==4 && EventMode.IsChecked==true) return;
        var node = _open;
        if (node == null || mode is 1 or 2 or 3 && !TerrainTools) return;
        string target = mode switch { 1 => TerrainTabName, 2 => "Generate", 3 => "Buildings", 4=>"Events", _ => "Tiles" };
        string unavailable = mode switch
        {
            4 when !CanEditEvents || _bookBroken => "This map cannot hold events.",
            3 when node.Kind != MapKind.Field || !CanPaint || _worldBroken => "Buildings need an outside map of your own. Choose Tiles, then open one in the map list or make one with New map > Outside.",
            1 when !CanPaint && !InRoomObjects => "This map has no tiles to draw on. Choose Tiles, then open an outside map or a room.",
            1 or 3 when _after || _typesView || _mirrorView => "Choose Tiles and close the tile types or the view after the event before using " + target + ".",
            _ => null
        };
        if (unavailable != null)
        {
            _state.Text = unavailable;
            if (!SelfTesting) await Dialogs.Ask(this, target, unavailable, "OK");
            return;
        }

        if (Shapes is { Inline:true } draft)
        {
            if (draft.NeedsReview || !draft.Pending.IsCompleted)
            {
                _askingDraft = true;
                try
                {
                    var pending = draft.Pending;
                    await pending;
                    if (Shapes != draft || draft.Pending != pending || draft.Drawing || _open != node) return;
                    if (draft.NeedsReview)
                    {
                        bool canApply = draft.ApplyButton.IsEnabled && draft.Original.IsChecked != true;
                        int choice = SelfTesting ? TestSwitchChoice?.Invoke(canApply) ?? -1 :
                            await Dialogs.SwitchPreview(this, target, canApply);
                        if (Shapes != draft || _open != node || pending != draft.Pending || choice < 0) return;
                        if (canApply && choice == 0)
                        {
                            var before = Position;
                            await (PaintCommit = FinishPaint(false,false));
                            if (Shapes != null || _open != node || Position == before) return;
                        }
                        else if (choice != (canApply ? 1 : 0)) return;
                    }
                }
                finally { _askingDraft = false; }
            }
            if (Shapes == draft) LeavePaint();
            if (Shapes != null) return;
        }
        HideGenerators();
        if (mode == 3 || mode == 1 && EventsOn ||
            mode == 2 && node.Kind == MapKind.Field && (EventsOn || UpperPainting))
        {
            if (_layer != EditLayer.Lower) SetLayer(EditLayer.Lower);
        }
        if(mode==0 && EventsOn) SetLayer(_stampLastLayer==EditLayer.Upper && UpperAllowed?EditLayer.Upper:EditLayer.Lower);
        if(mode==4){SetLayer(EditLayer.Events);InspectMode();}
        if (mode == 1) StartPaint();
        if (mode == 3) StartPaint("Structures",build:true);
        if (mode == 2) ShowGenerators();
        ArrangeWorkspace();
    }

    private void ArrangeWorkspace()
    {
        UpdateQuickPlacementBar();
        NameTerrainTab();
        bool paint=Shapes is {Inline:true};
        if ((paint || GeneratorsOpen) && InspectorVisible) HideInspector(false);
        StampMode.IsChecked=!paint && !GeneratorsOpen && !EventsOn;
        EventMode.IsChecked=!paint && !GeneratorsOpen && EventsOn;
        EventMode.IsEnabled=_open!=null && CanEditEvents && !_bookBroken;
        bool generating=paint && Shapes.AreaGenerator;
        bool building=paint && Shapes.BuildWorkspace;
        BuildMode.IsChecked=building;
        BuildMode.IsEnabled=TerrainTools;
        PaintMode.IsChecked=paint && !generating && !building;
        GenerateMode.IsChecked=GeneratorsOpen || generating;
        PaintMode.IsEnabled=GenerateMode.IsEnabled=TerrainTools;
        bool roomPaint=paint && Shapes.RoomCanvas;
        _layouts.IsVisible=GeneratorsOpen || paint;
        LibraryLayout.IsChecked=!_canvasFirst;
        CanvasLayout.IsChecked=_canvasFirst;
        _inspectorToggle.IsVisible=_canvasFirst && paint && !generating && !building && !roomPaint;
        _inspectorToggle.Content=_collapsed?"Show library":"Hide library";
        bool bottom=_canvasFirst && (paint||GeneratorsOpen);
        bool fullBottom=bottom&&(building||generating||roomPaint||GeneratorsOpen);
        _shelf.Child=null;
        if(paint)
        {
            Shapes.CompactActions.IsVisible = true;
            if (!roomPaint) Shapes.ArrangePalette(_canvasFirst);
            if(bottom&&!fullBottom)
            {
                _pinsRow.Children.Clear();
                foreach(string name in _favorites.Where(Shapes.CanPick))
                {
                    string style=name;
                    var chip=new ToggleButton{Content=Shapes.Chip(style),IsChecked=style==Shapes.BrushKey};
                    chip.Click+=(_,_)=>{
                        if(Shapes is not {Inline:true} p)return;
                        p.PickBrush(style);
                        chip.IsChecked=true;
                        _map.Focus();
                    };
                    chip.Tag=style;
                    _pinsRow.Children.Add(chip);
                }
                var more=new Button{Content="All brushes"};
                more.Click+=(_,_)=>{_collapsed=false;ArrangeWorkspace();Shapes.BrowseBrushes();};
                _pinsRow.Children.Add(more);
                _shelf.Child=_pinScroll??=new ScrollViewer{Content=_pinsRow,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,
                    VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,Margin=new Thickness(8,5)};
            }
        }
        if(GeneratorsOpen)
        {
            _recipes.Width=double.NaN;
            _recipes.MaxHeight=double.PositiveInfinity;
            if(!_paintHost.Children.Contains(_recipes))_paintHost.Children.Add(_recipes);
        }
        ArrangeStampWorkshop();
        ApplyWorkspacePanelVisibility();
        SyncGlobalStyle();
    }

    private void HideGenerators()
    {
        if(!GeneratorsOpen)return;
        _shelf.Child=null;
        _paintHost.Children.Remove(_recipes);
        GeneratorButtons.Clear();
        _recipes=null;
        _paintBar.Children.RemoveAt(1);
        _paintBar.Children[0].IsVisible=true;
        UpdateGhost();
        UpdateHint();
        ArrangeWorkspace();
    }

    private void ShowGenerators()
    {
        if(!TerrainTools || _open==null || Shapes!=null)return;
        _map.Ghost=null;
        _paintBar.Children[0].IsVisible=false;
        bool fieldReady=_open.Kind==MapKind.Field && CanTerrain && !_worldBroken && !EventsOn;
        var info=new TextBlock{Margin=new Thickness(14,10),TextWrapping=TextWrapping.Wrap,
            Text=fieldReady?$"Generate   /   {_open.Name}    ·    Choose what to make. You see it before anything changes.     Esc goes back to Tiles.":
            "Most of these need an outside map of your own with its ground layer chosen.    Esc goes back to Tiles."};
        _paintBar.Children.Add(info);
        var panel=new WrapPanel{ItemSpacing=12,LineSpacing=12,Margin=new Thickness(10)};
        panel.SizeChanged += (_,e) =>
        {
            var columns = Math.Clamp((int)((e.NewSize.Width + 12) / 264), 1, 4);
            double width = Math.Max(206, Math.Floor((e.NewSize.Width - 12 * (columns-1)) / columns));
            foreach (var card in panel.Children) card.Width = width;
        };
        StackPanel Group(string heading)
        {
            var group=new StackPanel{Spacing=5,Width=260};
            group.Children.Add(new TextBlock{Text=heading,Classes={"title"},FontSize=14});
            panel.Children.Add(group);
            return group;
        }
        var group=Group("This map");
        void Add(string name,(string,bool) icon,string detail,Func<Task> run,bool field=true,string shown=null)
        {
            var button=new Button{HorizontalAlignment=HorizontalAlignment.Stretch,Padding=new Thickness(10,8),HorizontalContentAlignment=HorizontalAlignment.Left,
                Content=new StackPanel{Spacing=3,Children={Ui.WithText(icon,shown??name,18),
                    new TextBlock{Text=detail,FontSize=12,Opacity=.85,TextWrapping=TextWrapping.Wrap}}}};
            button.Click+=async (_,_)=>{
                if(field && (_open?.Kind!=MapKind.Field || !CanTerrain || _worldBroken || EventsOn))
                {
                    info.Text="Open an outside map of your own and choose its ground layer (F5) first.";
                    return;
                }
                if(!GeneratorCommit.IsCompleted || Shapes!=null || DungeonTool!=null || WorldDialog!=null)return;
                try
                {
                    panel.IsEnabled=false;
                    await run();
                }
                catch(Exception ex){info.Text=ex.Message;}
                finally
                {
                    panel.IsEnabled=true;
                    if(GeneratorsOpen && Shapes==null)button.Focus();
                }
            };
            button.IsEnabled=!field || fieldReady;
            group.Children.Add(button);
            GeneratorButtons[name]=button;
        }
        Add("Terrain",Ui.Terrain,"Hills, water, paths and plants for all of this map",()=>{OpenGenerator();return Task.CompletedTask;},shown:"Whole map");
        Add("Wilderness",Ui.Blend,"The same inside a shape you draw",()=>{StartPaint("Wilderness");return Task.CompletedTask;},shown:"Part of the map");
        group=Group("Fill and clean up");
        Add("Encounters",Ui.LayerEvents,"Put groups of enemies and some people on the map",()=>ShapePaint("Populate enemies"),shown:"Enemies and people");
        Add("Polish field",Ui.Grid,"Draw the edges of shores, paths and cliffs again",()=>{StartPaint("Polish field");return Task.CompletedTask;},shown:"Clean up edges");
        if(!fieldReady || !_decor.Depth.TryGetValue(DepthKey,out var marks) ||
            !marks.Values.Any(m=>m.Terrain is "auto:lake" or "auto:cliff" or "auto:path"))
        {
            var polish=GeneratorButtons["Polish field"];
            polish.IsEnabled=false;
            ToolTip.SetTip(polish,"Draw a lake, a path or a cliff on this map first.");
        }
        group=Group("Villages and worlds");
        Add("Village",Ui.LayerUpper,"Houses with or without rooms inside",()=>ShapePaint("Generate village"));
        Add("World",Ui.Map,"Many outside maps that join each other",OpenContinent);
        group=Group("Rooms");
        Add("Dungeon",Ui.Grid,"Floors, rooms, keys and locks",()=>{StartDungeonSketch();return DungeonFinished;},false);
        Add("Cave",Ui.LayerLower,"Draw its passages and its entrance",()=>{StartCaveSketch();return DungeonFinished;},false);
        _recipes=new ScrollViewer{Content=panel,Background=Ui.Island,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        ArrangeWorkspace();
        UpdateHint();
    }

    internal sealed partial class ShapeWindow
    {
        internal bool HasDraft=>_dragging || _mask.Count>0 || _hillDraft.Count>0 || _regionDraft.Count>0 || _plots.Count>0 || ApplyButton.IsEnabled;
        internal bool HasMaterial(string name)=>_styles.Contains(name);
        private readonly Dictionary<string,(string Path,string Label)> _symbols=new();
        private static readonly Dictionary<string,int> NatureBrushes=new()
        {
            ["Saplings"]=31,["Wildflowers"]=5,["Ferns"]=6,["Skull Woods tree"]=19,["Dark water"]=20,["Dark flowers"]=21,["Dark moss"]=22,["Dark boulders"]=23,["Dark sprouts"]=24,["Liftable skulls"]=25,["Dark shrubs"]=26
        };
        internal bool CanPick(string name)=>HasMaterial(name) || NatureBrushes.ContainsKey(name) && HasMaterial("Biome brush");
        internal string BrushKey=>Style=="Biome brush" ? NatureBrushes.FirstOrDefault(k=>k.Value==Species.SelectedIndex && (k.Value<19 || k.Value==31 || ClassicDark)).Key??Style:Style;
        private string BrushLabel=>Style=="Biome brush" && Species.SelectedItem is string item?DarkLabel(item):DisplayName(Style);
        private bool _browsing;

        internal void BrowseBrushes()
        {
            _browsing=true;
            ArrangePalette(_w._canvasFirst);
            _filter.Focus();
            _filter.SelectAll();
        }

        internal void PickBrush(string name)
        {
            if(!CanPick(name))return;
            if(NatureBrushes.TryGetValue(name,out int species))
            {
                Material.SelectedItem="Biome brush";
                if(species is >=19 and <=26)DarkCollection.SelectedIndex=0;
                Species.SelectedIndex=species;
            }
            else
            {
                Material.SelectedItem=name;
                if(name=="Biome brush" && NatureBrushes.ContainsKey(BrushKey))Species.SelectedIndex=DarkField?19:0;
            }
            _browsing=false;
            _filter.Text="";
            _category=GroupOf(name);
            FilterLibrary();
            ArrangePalette(_w._canvasFirst);
            _w._map.Focus();
        }

        private Grid _library;
        private Button _pin;
        private TextBox _filter;
        private StackPanel _categories;
        private string _category="Terrain";
        private string GroupOf(string name)=>NatureBrushes.ContainsKey(name)?"Nature":_objects.ContainsKey(name)?(_objectLabels.GetValueOrDefault(name,"").StartsWith("Tree") || name.StartsWith("Bushes & rocks")?"Nature":"Objects"):name switch {
            "Structures" or "Bridges & tunnels"=>"Objects",
            "Shuffle vegetation" or "Saplings" or "Wildflowers" or "Ferns" or "Meadow" or "Grove" or "Wilderness" or "Biome brush" or "Blend biomes" or "Bushes & rocks"=>"Nature",
            _=>"Terrain"
        };
        private void FilterLibrary()
        {
            string query=_filter.Text?.Trim()??"";
            int i=0,across=_library.ColumnDefinitions.Count;
            foreach(var (name,b) in _quick)
            {
                b.IsVisible=query.Length==0?(GroupOf(name)==_category || _category=="Nature" && name=="Erase vegetation" || _category=="Terrain" && name=="Shuffle vegetation"):name.Contains(query,StringComparison.OrdinalIgnoreCase) ||
                    _symbols[name].Label.Contains(query,StringComparison.OrdinalIgnoreCase) ||
                    name=="Biome brush" && Species.Items.Cast<string>().Any(s=>s.Contains(query,StringComparison.OrdinalIgnoreCase));
                if(!b.IsVisible)continue;
                Grid.SetColumn(b,i%across);
                Grid.SetRow(b,i++/across);
            }
            foreach(var b in _categories.Children.OfType<ToggleButton>())b.IsChecked=query.Length==0 && b.Content as string==_category;
        }

        internal void ArrangePalette(bool canvas)
        {
            if(AreaGenerator || BuildWorkspace)return;
            _library.IsVisible=_filter.IsVisible=_categories.IsVisible=!canvas || _browsing;
            _pin.Content=_w._favorites.Contains(BrushKey)?"★  Unpin brush":"☆  Pin brush";
            foreach(var button in _w._pinsRow.Children.OfType<ToggleButton>())
                button.IsChecked=button.Tag as string==BrushKey;
        }

        private void LibraryControls(StackPanel tools,Grid quick)
        {
            _library=quick;
            _filter=new TextBox{PlaceholderText="Find a brush…"};
            _filter.TextChanged+=(_,_)=>FilterLibrary();
            _categories=Row();
            foreach(string group in new[]{"Terrain","Nature","Objects"})
            {
                var b=new ToggleButton{Content=group,Padding=new Thickness(9,5)};
                b.Click+=(_,_)=>{_category=group;_filter.Text="";FilterLibrary();};
                _categories.Children.Add(b);
            }
            _pin=ActionButton("Pin",()=>{
                if(!_w._favorites.Remove(BrushKey))_w._favorites.Insert(0,BrushKey);
                _w.StoreWorkspace();
                _w.ArrangeWorkspace();
            });
            Species.SelectionChanged+=(_,_)=>ArrangePalette(_w._canvasFirst);
            Material.SelectionChanged+=(_,_)=>{_category=GroupOf(Style);FilterLibrary();ArrangePalette(_w._canvasFirst);};
            tools.Children.Insert(1,_categories);
            tools.Children.Insert(2,_filter);
            var gallery=new ScrollViewer{Content=quick,MaxHeight=180,HorizontalScrollBarVisibility=Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled};
            gallery.Bind(IsVisibleProperty,quick.GetObservable(IsVisibleProperty));
            tools.Children.Insert(3,gallery);
            tools.Children.Insert(tools.Children.IndexOf(EraseKind)+1,_pin);
            FilterLibrary();
        }
    }
}
