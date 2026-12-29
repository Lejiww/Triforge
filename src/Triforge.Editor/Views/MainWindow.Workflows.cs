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
    internal readonly ToggleButton BuildMode=new(){Content="Build"};
    private readonly StackPanel _modesRow=new(){Orientation=Orientation.Horizontal,Spacing=5};
    private readonly Border _shelf=new(){Background=Ui.Island,IsVisible=false};
    private ScrollViewer _pinScroll;
    private readonly StackPanel _pinsRow=new(){Orientation=Orientation.Horizontal,Spacing=4};
    internal readonly ToggleButton StampMode=new(){Content="Stamp"}, PaintMode=new(){Content="Paint"}, GenerateMode=new(){Content="Generate"};
    internal readonly ToggleButton LibraryLayout=new(){Content="Side panel"}, CanvasLayout=new(){Content="Bar below"};
    private Control _layouts;
    private readonly Button _inspectorToggle=new(){Content="Settings"};
    private readonly List<string> _favorites=["Dirt path","Lake","Cliff","Grove","Meadow","Biome brush","Hills & ramps","Bridges & tunnels","Structures"];
    private bool _canvasFirst, _collapsed;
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
            File.WriteAllLines(LayoutFile,new[]{_canvasFirst?"B":"A"}.Concat(_favorites));
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException){ _state.Text=e.Message; }
    }

    private Control WorkflowBar()
    {
        if(!SelfTesting)
        {
            try
            {
                if(File.Exists(LayoutFile))
                {
                    var lines=File.ReadAllLines(LayoutFile);
                    _canvasFirst=lines.FirstOrDefault()=="B";
                    _favorites.Clear();
                    _favorites.AddRange(lines.Skip(1).Where(x=>x.Length>0).Distinct());
                }
            }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException){ _state.Text=e.Message; }
        }
        StampMode.Click+=(_,_)=>SwitchWorkspace(0);
        PaintMode.Click+=(_,_)=>SwitchWorkspace(1);
        BuildMode.Click+=(_,_)=>SwitchWorkspace(3);
        ToolTip.SetTip(BuildMode,"Place buildings, bridges and tunnels on a project field");
        GenerateMode.Click+=(_,_)=>SwitchWorkspace(2);
        LibraryLayout.Click+=(_,_)=>ChangeLayout(false);
        CanvasLayout.Click+=(_,_)=>ChangeLayout(true);
        _inspectorToggle.Click+=(_,_)=>{_collapsed=!_collapsed;ArrangeWorkspace();};
        ToolTip.SetTip(StampMode,"Use the tile palette and sample blocks from the map");
        ToolTip.SetTip(PaintMode,"Paint terrain directly on this map (T)");
        ToolTip.SetTip(GenerateMode,"Choose a generator and review its settings before creating anything");
        foreach(var b in new Button[]{StampMode,PaintMode,BuildMode,GenerateMode,_inspectorToggle}) _modesRow.Children.Add(b);
        ToolTip.SetTip(LibraryLayout,"The brushes and their settings in a panel at the left");
        ToolTip.SetTip(CanvasLayout,"More room for the map: your brushes in a bar below it");
        _layouts=new StackPanel{Orientation=Orientation.Horizontal,Spacing=4,Children={LibraryLayout,CanvasLayout}};
        var line=new Border{Width=1,Background=Ui.Line,Margin=new Thickness(4,4,10,4)};
        var bar=new DockPanel{Margin=new Thickness(0,4,10,4),Children={Docked(_layouts,Dock.Right),Docked(line,Dock.Left),_modesRow}};
        ArrangeWorkspace();
        return bar;
    }

    private void ChangeLayout(bool canvas)
    {
        _canvasFirst=canvas;
        _collapsed=false;
        StoreWorkspace();
        ArrangeWorkspace();
    }

    private void SwitchWorkspace(int mode)
    {
        if(_painting || _picking || _committingPaint || Shapes is {Inline:false}){ArrangeWorkspace();return;}
        if(Shapes is {Inline:true} draft)
        {
            if(mode==3 && draft.BuildWorkspace || mode==1 && !draft.AreaGenerator && !draft.BuildWorkspace){ArrangeWorkspace();return;}
            if(mode==2 && draft.AreaGenerator){CancelDraft();return;}
            if(draft.HasDraft)
            {
                _state.Text="Apply or cancel this draft first. You can switch layouts at any time.";
                ArrangeWorkspace();
                return;
            }
            LeavePaint();
        }
        HideGenerators();
        if(mode==1)
        {
            if(!CanPaint && !InRoomObjects || EventsOn || _after || _typesView || _mirrorView)
                _state.Text="Choose a visible tile layer to paint.";
            else StartPaint();
        }
        if(mode==3)
        {
            if(_open?.Kind==MapKind.Field && !UpperPainting && !EventsOn && CanPaint && !_worldBroken)
                StartPaint("Structures",build:true);
            else _state.Text="Open the lower layer of a project field to build.";
        }
        if(mode==2) ShowGenerators();
        ArrangeWorkspace();
    }

    private void ArrangeWorkspace()
    {
        bool paint=Shapes is {Inline:true};
        StampMode.IsChecked=!paint && !GeneratorsOpen;
        bool generating=paint && Shapes.AreaGenerator;
        bool building=paint && Shapes.BuildWorkspace;
        BuildMode.IsChecked=building;
        BuildMode.IsEnabled=TerrainTools;
        PaintMode.IsChecked=paint && !generating && !building;
        GenerateMode.IsChecked=GeneratorsOpen || generating;
        PaintMode.IsEnabled=GenerateMode.IsEnabled=TerrainTools;
        _layouts.IsVisible=GeneratorsOpen || paint && !generating && !building;   // (nothing to arrange for the others)
        LibraryLayout.IsChecked=!_canvasFirst;
        CanvasLayout.IsChecked=_canvasFirst;
        _inspectorToggle.IsVisible=_canvasFirst && paint && !generating && !building;
        _inspectorToggle.Content=_collapsed?"Show settings":"Hide settings";
        bool bottom=_canvasFirst && !building && !generating && (paint||GeneratorsOpen);
        _paintHost.IsVisible=!bottom || paint && !_collapsed;
        DockPanel.SetDock(_paintHost,bottom?Dock.Right:Dock.Left);
        _shelf.Child=null;
        _shelf.IsVisible=bottom;
        if(paint)
        {
            Shapes.ArrangePalette(_canvasFirst);
            if(bottom)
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
                var more=new Button{Content="+ Brushes"};
                more.Click+=(_,_)=>{_collapsed=false;ArrangeWorkspace();Shapes.BrowseBrushes();};
                _pinsRow.Children.Add(more);
                _shelf.Child=_pinScroll??=new ScrollViewer{Content=_pinsRow,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,
                    VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,Margin=new Thickness(8,5)};
            }
        }
        if(GeneratorsOpen)
        {
            _paintHost.Children.Remove(_recipes);
            _recipes.Width=bottom?double.NaN:304;
            _recipes.MaxHeight=bottom?178:double.PositiveInfinity;
            if(bottom)_shelf.Child=_recipes;
            else _paintHost.Children.Add(_recipes);
        }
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
        _paintHost.Children[0].IsVisible=true;
        ArrangeWorkspace();
    }

    private void ShowGenerators()
    {
        if(!TerrainTools || _open==null || Shapes!=null)return;
        _paintHost.Children[0].IsVisible=false;
        _map.Ghost=null;
        _paintBar.Children[0].IsVisible=false;
        bool fieldReady=_open.Kind==MapKind.Field && CanTerrain && !_worldBroken && !EventsOn;
        var info=new TextBlock{Margin=new Thickness(14,10),TextWrapping=TextWrapping.Wrap,
            Text=fieldReady?$"Generate   /   {_open.Name}    ·    Choose a tool to configure and preview.     Esc returns to Stamp.":
            "Field tools and World need an editable field on the lower layer.    Esc returns to Stamp."};
        _paintBar.Children.Add(info);
        var panel=new WrapPanel{ItemSpacing=12,LineSpacing=12,Margin=new Thickness(10)};
        StackPanel Group(string heading)
        {
            var group=new StackPanel{Spacing=5,Width=240};
            group.Children.Add(new TextBlock{Text=heading,Classes={"title"},FontSize=14});
            panel.Children.Add(group);
            return group;
        }
        var group=Group("Landscape");
        void Add(string name,(string,bool) icon,string detail,Func<Task> run,bool field=true)
        {
            var button=new Button{Width=240,Padding=new Thickness(10,8),HorizontalContentAlignment=HorizontalAlignment.Left,
                Content=new StackPanel{Spacing=3,Children={Ui.WithText(icon,name,18),
                    new TextBlock{Text=detail,FontSize=12,Opacity=.85,TextWrapping=TextWrapping.Wrap}}}};
            button.Click+=async (_,_)=>{
                if(field && (_open?.Kind!=MapKind.Field || !CanTerrain || _worldBroken || EventsOn))
                {
                    info.Text="Open an editable project field on the lower layer first.";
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
        Add("Terrain",Ui.Terrain,"Generate the whole field from a seed",()=>{OpenGenerator();return Task.CompletedTask;});
        Add("Wilderness",Ui.Blend,"Paint a landscape inside a shape",()=>{StartPaint("Wilderness");return Task.CompletedTask;});
        group=Group("Add to a field");
        Add("Village",Ui.LayerUpper,"Place streets, homes and interiors",()=>ShapePaint("Generate village"));
        Add("Encounters",Ui.LayerEvents,"Place enemies and patrols",()=>ShapePaint("Populate enemies"));
        group=Group("Map tools");
        Add("World",Ui.Map,"Plan connected regions and roads",OpenContinent);
        Add("Polish field",Ui.Grid,"Refresh shores, paths and cliffs",()=>{StartPaint("Polish field");return Task.CompletedTask;});
        if(!fieldReady || !_decor.Depth.TryGetValue(DepthKey,out var marks) ||
            !marks.Values.Any(m=>m.Terrain is "auto:lake" or "auto:cliff" or "auto:path"))
        {
            var polish=GeneratorButtons["Polish field"];
            polish.IsEnabled=false;
            ToolTip.SetTip(polish,"Paint a lake, path or cliff on this field first.");
        }
        group=Group("Interiors");
        Add("Dungeon",Ui.Grid,"Design floors, rooms and locks",()=>{StartDungeonSketch();return DungeonFinished;},false);
        Add("Cave",Ui.LayerLower,"Draw passages and an entrance",()=>{StartCaveSketch();return DungeonFinished;},false);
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
            ["Saplings"]=31,["Wildflowers"]=5,["Ferns"]=6
        };
        internal bool CanPick(string name)=>HasMaterial(name) || NatureBrushes.ContainsKey(name) && HasMaterial("Biome brush");
        internal string BrushKey=>Style=="Biome brush" && Species.SelectedItem is string item && NatureBrushes.ContainsKey(item)?item:Style;
        private string BrushLabel=>Style=="Biome brush" && Species.SelectedItem is string item?item:Style;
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
            if(NatureBrushes.TryGetValue(name,out int species))
            {
                Material.SelectedItem="Biome brush";
                Species.SelectedIndex=species;
            }
            else
            {
                Material.SelectedItem=name;
                if(name=="Biome brush" && NatureBrushes.ContainsKey(BrushKey))Species.SelectedIndex=0;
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
        private static string GroupOf(string name)=>name switch {
            "Structures"=>"Build",
            "Shuffle vegetation" or "Saplings" or "Wildflowers" or "Ferns" or "Meadow" or "Grove" or "Wilderness" or "Biome brush" or "Blend biomes" or "Bushes & rocks"=>"Nature",
            _=>"Terrain"
        };
        private void FilterLibrary()
        {
            string query=_filter.Text?.Trim()??"";
            int i=0;
            foreach(var (name,b) in _quick)
            {
                b.IsVisible=query.Length==0?(GroupOf(name)==_category || _category=="Nature" && name=="Erase vegetation" || _category=="Terrain" && name=="Shuffle vegetation"):name.Contains(query,StringComparison.OrdinalIgnoreCase) ||
                    _symbols[name].Label.Contains(query,StringComparison.OrdinalIgnoreCase) ||
                    name=="Biome brush" && Species.Items.Cast<string>().Any(s=>s.Contains(query,StringComparison.OrdinalIgnoreCase));
                if(!b.IsVisible)continue;
                Grid.SetColumn(b,i%3);
                Grid.SetRow(b,i++/3);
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
            _filter=new TextBox{Watermark="Find a brush…"};
            _filter.TextChanged+=(_,_)=>FilterLibrary();
            _categories=Row();
            foreach(string group in new[]{"Terrain","Nature","Build"})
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
            tools.Children.Insert(3,quick);
            tools.Children.Insert(tools.Children.IndexOf(EraseKind)+1,_pin);
            FilterLibrary();
        }
    }
}
