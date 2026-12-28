using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// RPG Maker 2003's three layers: the lower one (the ground, painted), the upper one (drawn over Link) and the events.
/// The layer chosen decides what the mouse does: in a layer of tiles it draws (the tool: pencil, rectangle, ellipse,
/// fill, select), in the event layer it works the events (choose, move, a double click their window).
/// </summary>
public enum EditLayer { Lower, Upper, Events }

/// <summary>
/// The window made like RPG Maker 2003's (docs/dev/editor-plan3.md): the menu bar, the tool bar (save, undo; the three
/// layers; the zoom; the drawing tools; the database; Test play), at the left the chipset over the map tree, the map
/// alone on the right, the status bar under it. What the old window had in its side column and over its map is in the
/// menus; a thing's settings (its Edit and Map panels) in the Inspector, a window of its own.
/// </summary>
public sealed partial class MainWindow
{
    private EditLayer _layer = EditLayer.Lower;
    private readonly Dictionary<EditLayer, ToggleButton> _layerButtons = new();
    private readonly Dictionary<int, ToggleButton> _zoomButtons = new();
    private readonly TextBlock _paletteTitle = new() { FontWeight = FontWeight.Bold, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock _statusLayer = new() { VerticalAlignment = VerticalAlignment.Center, FontSize = 12 };
    private readonly TextBlock _statusBrush = new() { VerticalAlignment = VerticalAlignment.Center, FontSize = 12, Foreground = Ui.Muted, MaxWidth = 260, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly ScrollViewer _inspectScroll = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private Window _inspector;
    private Border _paletteDim;
    private int _roomLowerLayer;   // a room's lower layer: its layer 1 (0) or its layer 2 (1)
    private bool _showMarksInTiles = true;   // (RPG Maker's: the events seen on every layer, faint on the tile layers)

    /// <summary>The layer chosen: the lower or upper tiles, or the events.</summary>
    public EditLayer Layer => _layer;

    /// <summary>The event layer is the one chosen: the mouse works the events.</summary>
    private bool EventsOn => _layer == EditLayer.Events;

    // ---------------------------------------------------------------- the menu bar

    private Control MenuBar()
    {
        MenuItem Item(string header, Action a, string keys = null, Func<bool> on = null)
        {
            var i = new MenuItem { Header = header };
            if (keys != null) i.InputGesture = SystemKeys.Gesture(keys);
            i.Click += (_, _) => a();
            if (on != null) _menuChecks.Add((i, on));
            return i;
        }
        MenuItem Check(string header, Action a, Func<bool> on, string keys = null)
        {
            var i = Item(header, a, keys);
            i.ToggleType = MenuItemToggleType.CheckBox;
            _menuChecks.Add((i, on));
            return i;
        }
        MenuItem Top(string header, params Control[] items)
        {
            var m = new MenuItem { Header = header };
            foreach (var i in items) m.Items.Add(i);
            m.SubmenuOpened += (_, _) => RefreshMenuChecks();
            return m;
        }
        Separator S() => new();
        var file = Top("_File",
            Item("Save", () => _ = SaveAsk(), "Ctrl+S"),
            Item("Save as a new game data...", () => _ = SaveAsAsk(), "Ctrl+Shift+S"),
            Item("Go back to an earlier save...", () => _ = RestoreBackupAsk()),
            S(),
            Item("Share my game...", () => _ = ShareMyGame()),
            Item("Export this map...", () => _ = ExportMap()),
            Item("Export its events...", () => _ = ExportEvents()),
            Item("Import a map or events...", () => _ = ImportShared()),
            Item("Save the map as a picture...", () => _ = SavePicture()),
            S(),
            Item("Quit", Close));
        var edit = Top("_Edit",
            Item("Undo", Undo, "Ctrl+Z"),
            Item("Redo", Redo, "Ctrl+Y"),
            S(),
            Item("Cut", () => CutSelection(), "Ctrl+X"),
            Item("Copy", () => CopySelection(), "Ctrl+C"),
            Item("Paste", () => _ = Paste(_hoverCell ?? PasteHome()), "Ctrl+V"),
            Item("Duplicate", () => _ = DuplicateSelection(), "Ctrl+D"),
            Item("Delete", () => DeleteChosen(), "Delete"),
            Item("Select all", SelectAll, "Ctrl+A"),
            S(),
            Item("Properties of what is chosen...", () => OpenInspector(SideTab.Edit), "Enter"),
            Item("Keep the tiles chosen as my object...", () => _ = KeepSelection()),
            S(),
            Item("Find on the maps...", FindOnMaps, "Ctrl+F"));
        var storyItems = new Control[3];
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            var m = Check($"Story: {kSteps[i]}", () => _ = SetStory(k), () => _spriteStep == k);
            m.ToggleType = MenuItemToggleType.Radio;
            storyItems[i] = m;
        }
        var view = Top("_View", new Control[]
        {
            Check("Grid", () => SetGrid(!_gridChosen), () => _map.ShowGrid, "Ctrl+G"),
            Check("Events on the tile layers", () => ShowMarks(!_showMarksInTiles), () => _showMarksInTiles, "H"),
            Check("Links: where each door leads", () => SetLinksView(!_linksView), () => _linksView, "K"),
            S(),
            Check("The maps beside, named on the edges", () => SetEdgePills(!_showEdgePills), () => _showEdgePills),
            Check("Areas beside", () => SetBesideView(!_showBeside), () => _showBeside, "N"),
            Check("After its event", () => _ = SetAfterView(!_after), () => _after),
            Check("The mirror's places", () => _ = SetMirrorView(!_mirrorView), () => _mirrorView),
            Check("Tile types (what Link meets)", () => { if (InRoomObjects) SetCollisionView(!_viewCollision); else SetTypesView(!_typesView); }, () => InRoomObjects ? _viewCollision : _typesView, "C"),
            Check("A room's upper and lower floors", () => SetLevelsView(!_viewLevels), () => _viewLevels, "L"),
            Check("Hide the room's layer 1", () => SetLayerHidden(0, !_layerHidden[0]), () => _layerHidden[0]),
            Check("Hide the room's layer 2", () => SetLayerHidden(1, !_layerHidden[1]), () => _layerHidden[1]),
            Check("Hide the room's layer 3", () => SetLayerHidden(2, !_layerHidden[2]), () => _layerHidden[2]),
            S(),
            Check("Floor plan of the dungeon", TogglePlan, () => PlanOn, "Tab"),
            Item("World map (X)...", () => _ = EditWorldMap()),
            S(),
            storyItems[0], storyItems[1], storyItems[2],
            S(),
            Item("Zoom in", () => StepZoom(1), "OemPlus"),
            Item("Zoom out", () => StepZoom(-1), "OemMinus"),
            Item("The whole map", FitMap, "F"),
            S(),
            Check("Inspector", () => { if (_inspector?.IsVisible == true) _inspector.Close(); else OpenInspector(_tab == SideTab.Map ? SideTab.Map : SideTab.Edit); }, () => _inspector?.IsVisible == true, "F4"),
        });
        var mode = Top("_Mode",
            Check("Lower layer", () => SetLayer(EditLayer.Lower), () => _layer == EditLayer.Lower, "F5"),
            Check("Upper layer", () => SetLayer(EditLayer.Upper), () => _layer == EditLayer.Upper, "F6"),
            Check("Events", () => SetLayer(EditLayer.Events), () => _layer == EditLayer.Events, "F7"),
            S(),
            Check("Select", () => SetTool(PaintTool.Select), () => _tool == PaintTool.Select, "S"),
            Check("Pencil", () => SetTool(PaintTool.Pencil), () => _tool == PaintTool.Pencil, "B"),
            Check("Rectangle", () => SetTool(PaintTool.Rectangle), () => _tool == PaintTool.Rectangle, "R"),
            Check("Ellipse", () => SetTool(PaintTool.Ellipse), () => _tool == PaintTool.Ellipse, "O"),
            Check("Fill", () => SetTool(PaintTool.Fill), () => _tool == PaintTool.Fill, "G"),
            Check("Terrain brush", () => SetTool(PaintTool.Terrain), () => _tool == PaintTool.Terrain),
            Check("Blend surfaces", () => SetTool(PaintTool.Surface), () => _tool == PaintTool.Surface),
            Check("Eraser", () => SetTool(PaintTool.Eraser), () => _tool == PaintTool.Eraser, "E"),
            S(),
            Item("Upper layer: the brush's tiles stop Link / Link passes under (★)", ToggleUpperSolid));
        var map = Top("Ma_p",
            Item("Go to a map...", OpenBrowser, "Ctrl+O"),
            Item("Map properties...", () => _ = EditProperties(), "Ctrl+P"),
            Item("Map details (rooms beside, shape, room left)...", () => OpenInspector(SideTab.Map), "M"),
            S(),
            Item("New map...", () => _ = NewMapWindow(FolderOfChoice())),
            Item("New folder", () => NewFolder(FolderOfChoice())),
            Item("Shift map...", () => _ = ShiftMapAsk()),
            S(),
            Item("The map above", () => GoNeighbour(0), "Ctrl+Up"),
            Item("The map below", () => GoNeighbour(1), "Ctrl+Down"),
            Item("The map on the left", () => GoNeighbour(2), "Ctrl+Left"),
            Item("The map on the right", () => GoNeighbour(3), "Ctrl+Right"),
            Item("Back to the map before", () => _ = TravelBack(), "Alt+Left"));
        var tools = Top("_Tools",
            Item("Database...", () => _ = EditDatabase(), "F8"),
            Item("Resources...", () => _ = OpenResources()),
            Item("Game texts...", () => _ = EditTexts(), "Ctrl+M"),
            Item("Switches...", () => _ = EditNames(false)),
            Item("Variables...", () => _ = EditNames(true)),
            Item("Common events...", () => _ = EditCommonEvents()),
            S(),
            Item("Check my game...", () => _ = CheckMyGame()),
            Item("What I changed...", () => _ = WhatIChanged()));
        var game = Top("_Game",
            Item("Test play", () => _ = TestPlay(), "F9"));
        var help = Top("_Help",
            Item("Keys...", ShowKeys, "F1"),
            Item("Guided tour", StartTour));
        var menu = new Menu { Items = { file, edit, view, mode, map, tools, game, help }, VerticalAlignment = VerticalAlignment.Center };
        _tourTargets["menu"] = menu;

        var logo = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 6, 0),
            Children = { Ui.Icon(Ui.Triforce, 16, Ui.Gold), new TextBlock { Text = "GD Editor", Classes = { "title" }, FontSize = 14, VerticalAlignment = VerticalAlignment.Center } },
        };
        var bar = new DockPanel { Height = 32 };
        bar.Children.Add(Docked(TitleChrome.Buttons(this), Dock.Right));
        bar.Children.Add(Docked(new Border { Child = _dataName, Margin = new Thickness(12, 0), VerticalAlignment = VerticalAlignment.Center }, Dock.Right));
        bar.Children.Add(Docked(logo, Dock.Left));
        bar.Children.Add(Docked(menu, Dock.Left));
        bar.Children.Add(new Border { Background = Brushes.Transparent });
        var top = new Border { Background = Ui.Head, Child = bar };
        TitleChrome.Use(this, top);
        return top;
    }

    private readonly List<(MenuItem Item, Func<bool> On)> _menuChecks = new();

    private void RefreshMenuChecks()
    {
        foreach (var (i, on) in _menuChecks)
            try { i.IsChecked = on(); } catch { }
    }

    // ---------------------------------------------------------------- the tool bar

    private Control ToolStrip()
    {
        Border Group(params Control[] items)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
            foreach (var i in items) row.Children.Add(i);
            return new Border { Background = Ui.Bg, CornerRadius = new CornerRadius(9), Padding = new Thickness(3), Child = row, VerticalAlignment = VerticalAlignment.Center };
        }
        ToggleButton Toggle(Control content, string tip, Action click)
        {
            var b = new ToggleButton { Content = content, Classes = { "flat" }, MinHeight = 32, MinWidth = 32, Padding = new Thickness(7, 5), HorizontalContentAlignment = HorizontalAlignment.Center };
            ToolTip.SetTip(b, tip);
            b.Click += (_, _) => click();
            return b;
        }
        Control Labeled((string, bool) icon, string text, string key) => new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 6,
            Children =
            {
                Ui.Icon(icon, 17), new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeight.SemiBold },
                new TextBlock { Text = key, FontSize = 10.5, Opacity = 0.65, VerticalAlignment = VerticalAlignment.Center },
            },
        };

        _saveButton = new Button { Content = Ui.Icon(Ui.Save, 17), Classes = { "flat" }, MinHeight = 32, MinWidth = 32, Padding = new Thickness(7, 5) };
        ToolTip.SetTip(_saveButton, "Save into this game data (Ctrl+S)");
        _saveButton.Click += (_, _) => _ = SaveAsk();
        _tourTargets["save"] = _saveButton;
        _undoButton = new Button { Content = Ui.Icon(Ui.Undo, 17), Classes = { "flat" }, MinHeight = 32, MinWidth = 32, Padding = new Thickness(7, 5) };
        _undoButton.Click += (_, _) => Undo();
        _redoButton = new Button { Content = Ui.Icon(Ui.Redo, 17), Classes = { "flat" }, MinHeight = 32, MinWidth = 32, Padding = new Thickness(7, 5) };
        _redoButton.Click += (_, _) => Redo();

        foreach (var (l, icon, text, key, tip) in new[]
        {
            (EditLayer.Lower, Ui.LayerLower, "Lower layer", "F5", "The lower layer (F5): the ground, painted with the chipset's tiles"),
            (EditLayer.Upper, Ui.LayerUpper, "Upper layer", "F6", "The upper layer (F6): tiles drawn over Link - roofs, tree tops, arches; in a room its layer 3 (on top)"),
            (EditLayer.Events, Ui.LayerEvents, "Events", "F7", "The events (F7): doors, people, enemies, chests, secrets, events with commands; a double click opens one or makes one"),
        })
        {
            var b = Toggle(Labeled(icon, text, key), tip, () => SetLayer(l));
            b.IsChecked = l == _layer;
            _layerButtons[l] = b;
        }
        _tourTargets["layers"] = _layerButtons[EditLayer.Lower].Parent as Control;

        var zooms = new List<Control>();
        foreach (int z in new[] { 1, 2, 3, 4 })
        {
            var b = Toggle(new TextBlock { Text = z + "×", FontWeight = FontWeight.SemiBold }, $"Zoom {z}× (Ctrl+{z})", () => SetScale(z));
            _zoomButtons[z] = b;
            zooms.Add(b);
        }

        var tools = new List<Control>();
        foreach (var (tool, icon, tip) in new[]
        {
            (PaintTool.Select, Ui.Marquee, "Select (S): in a layer of tiles, a rectangle of the map to copy, cut, paste or drag; in a room, its pieces"),
            (PaintTool.Pencil, Ui.Pencil, "Pencil (B): the chipset's tiles where you click and drag (Shift+click: a straight line)"),
            (PaintTool.Rectangle, Ui.Rectangle, "Rectangle (R): drag to fill a rectangle"),
            (PaintTool.Ellipse, Ui.Ellipse, "Ellipse (O): drag to fill an ellipse"),
            (PaintTool.Fill, Ui.Fill, "Fill (G): the tiles alike that touch the one clicked"),
            (PaintTool.Terrain, Ui.Terrain, "Terrain brush: sample 3 x 3 or 5 x 3 (inward corners), drag to grow connected borders"),
            (PaintTool.Surface, Ui.Blend, "Blend surfaces: choose a local material in the palette, then drag to paint connected blends"),
            (PaintTool.Eraser, Ui.Eraser, "Eraser (E): the ground put back (the upper layer: nothing left); in a room, the pieces deleted"),
        })
        {
            var b = Toggle(Ui.Icon(icon, 17), tip, () => SetTool(tool));
            b.IsChecked = tool == _tool;
            _toolButtons[tool] = b;
            tools.Add(b);
        }
        _gridButton = Toggle(Ui.Icon(Ui.Grid, 17), "The grid (Ctrl+G)", () => SetGrid(_gridButton.IsChecked == true));

        var database = Ui.IconButton(Ui.Database, "Database", "The game's database: characters, items, sounds, screens, tilesets... (F8)", () => _ = EditDatabase(), "flat");
        database.MinHeight = 32;
        database.Padding = new Thickness(10, 5);
        _tourTargets["database"] = database;
        var resources = Ui.IconButton(Ui.Picture, "Resources", "Your pictures, sounds and music: where each is used, export, replace", () => _ = OpenResources(), "flat");
        resources.MinHeight = 32;
        resources.Padding = new Thickness(10, 5);

        var test = _testButton = Ui.IconButton(Ui.Play, "Test play", "Play the game with your changes, a new game: Link begins on his start tile (the gold S; right click a tile: Set Link's start here). F9. Your saves are not touched.", () => _ = TestPlay(), "play");
        test.MinHeight = 32;
        test.Padding = new Thickness(12, 5);
        _tourTargets["test"] = test;

        var left = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                Group(_saveButton, _undoButton, _redoButton),
                Group(_layerButtons[EditLayer.Lower], _layerButtons[EditLayer.Upper], _layerButtons[EditLayer.Events]),
                Group(zooms.ToArray()),
                Group(tools.Append(_gridButton).ToArray()),
                Group(database, resources),
            },
        };
        _tourTargets["layers"] = left.Children[1];
        _tourTargets["tools"] = left.Children[3];
        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Children = { test } };
        var bar = new DockPanel { Margin = new Thickness(8, 6) };
        bar.Children.Add(Docked(right, Dock.Right));
        bar.Children.Add(new ScrollViewer { Content = left, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled });
        return new Border { Background = Ui.Island, Child = bar };
    }

    // ---------------------------------------------------------------- the left column: the chipset over the map tree

    private Control LeftColumn()
    {
        var head = new DockPanel { Margin = new Thickness(10, 8, 10, 4) };
        head.Children.Add(_paletteTitle);
        var palette = new DockPanel();
        palette.Children.Add(Docked(head, Dock.Top));
        SurfacePicker.SelectionChanged += (_,_)=>SurfacePickerChanged();
        ToolTip.SetTip(SurfacePicker,"Surface material; original textures reconstructed from your game data.");
        palette.Children.Add(Docked(SurfacePicker,Dock.Top));
        _paletteDim = new Border { Child = _paletteScroll };
        palette.Children.Add(_paletteDim);
        _tourTargets["tabs"] = palette;
        var tree = MapsPanel();
        var grid = new Grid { RowDefinitions = new RowDefinitions("3*,Auto,2*"), Width = 300, Background = Ui.Island };
        grid.Children.Add(palette);
        var split = new GridSplitter { Height = 5, Background = Ui.Bg, ResizeDirection = GridResizeDirection.Rows };
        Grid.SetRow(split, 1);
        grid.Children.Add(split);
        Grid.SetRow(tree, 2);
        grid.Children.Add(tree);
        return new Border { BorderBrush = Ui.Bg, BorderThickness = new Thickness(0, 0, 3, 0), Child = grid };
    }

    // ---------------------------------------------------------------- the status bar

    private Control StatusBar()
    {
        Border Sep() => new() { Width = 1, Height = 14, Background = Ui.Line, Margin = new Thickness(4, 0), VerticalAlignment = VerticalAlignment.Center };
        // the moment of the story the map shows (an area's sprites of that moment)
        var steps = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
        steps.Children.Add(new TextBlock { Text = "Story", FontSize = 11.5, Foreground = Ui.Muted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) });
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            var b = new ToggleButton { Content = kSteps[i], Classes = { "pill" }, IsChecked = i == _spriteStep, FontSize = 11, Padding = new Thickness(7, 1), MinHeight = 18 };
            ToolTip.SetTip(b, i switch
            {
                0 => "The map at the story's beginning (before the castle)",
                1 => "The map in the middle of the story (after the castle, before the tower)",
                _ => "The map at the story's end (after the tower)",
            });
            b.Click += async (_, _) => await SetStory(k);
            _storyButtons.Add(b);
            steps.Children.Add(b);
        }
        _story = new Border { Child = steps, VerticalAlignment = VerticalAlignment.Center };
        foreach (var t in new[] { _where, _cell, _state, _spriteCount }) t.FontSize = 12;
        _where.FontWeight = FontWeight.Bold;
        var left = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center,
            Children = { _where, Sep(), _cell, Sep(), _statusLayer, _statusBrush, Sep(), _story, _spriteCount, _state },
        };
        _eventInfo.FontSize = 11.5;
        _eventInfo.Foreground = Ui.Muted;
        _eventInfo.TextWrapping = TextWrapping.NoWrap;
        _eventInfo.TextTrimming = TextTrimming.CharacterEllipsis;
        var hint = new Border { Child = _eventInfo, Margin = new Thickness(12, 0), VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
        _zoomText.Foreground = Ui.Muted;
        _zoomText.FontWeight = FontWeight.SemiBold;
        _zoomText.FontSize = 12;
        var bar = new DockPanel { Height = 28, Margin = new Thickness(10, 0) };
        bar.Children.Add(Docked(_zoomText, Dock.Right));
        bar.Children.Add(Docked(left, Dock.Left));
        bar.Children.Add(hint);
        return new Border { Background = Ui.Island, Child = bar };
    }

    // ---------------------------------------------------------------- the layers

    /// <summary>The layer chosen (RPG Maker's F5 / F6 / F7): the palette, the tools and what the mouse chooses follow it.</summary>
    public void SetLayer(EditLayer l)
    {
        if (l == EditLayer.Upper && _open != null && !UpperAllowed) { _state.Text = "This map has no upper layer."; ShowLayerButtons(); return; }
        _layer = l;
        _map.RightPicks = l != EditLayer.Events;
        _placing = null;
        _brushPiece = l == EditLayer.Events ? null : _brushPiece;
        _templateBrush = null;
        _doorBrush = false;
        ClearSelection();
        if (InRoomObjects) SetRoomLayer(l switch { EditLayer.Lower => _roomLowerLayer, EditLayer.Upper => 2, _ => -1 });
        if (l == EditLayer.Events) SetTool(PaintTool.Select);
        else if (_tool == PaintTool.Terrain && !CanTerrain || _tool == PaintTool.Surface && !CanSurface) SetTool(PaintTool.Pencil);
        else if (_tool == PaintTool.Select && !InRoomObjects && _lastDrawTool != PaintTool.Select) SetTool(_lastDrawTool);
        ShowLayerButtons();
        ShowUpperView();
        ShowGridNow();
        BuildPalette();
        ShowMarkers();
        UpdateButtons();
        UpdateHint();
        UpdateGhost();
        UpdateCursor();
    }

    private PaintTool _lastDrawTool = PaintTool.Pencil;

    /// <summary>A map opened: the layer chosen kept (its upper one if it has one), a room's layer of pieces with it.</summary>
    private void ApplyLayer()
    {
        if (_layer == EditLayer.Upper && !UpperAllowed) _layer = EditLayer.Lower;
        if (InRoomObjects) _roomLayer = _layer switch { EditLayer.Lower => _roomLowerLayer, EditLayer.Upper => 2, _ => -1 };
        _map.RightPicks = _layer != EditLayer.Events;
        if (_layer == EditLayer.Events && _tool != PaintTool.Select && _placing == null) _tool = PaintTool.Select;
        if (_layer != EditLayer.Events && _tool == PaintTool.Select && !InRoomObjects && _lastDrawTool != PaintTool.Select) _tool = _lastDrawTool;
        if (_tool == PaintTool.Terrain && !CanTerrain || _tool == PaintTool.Surface && !CanSurface) _tool = PaintTool.Pencil;
        SurfacePicker.IsVisible=_tool==PaintTool.Surface;
        foreach (var (k, b) in _toolButtons) b.IsChecked = k == _tool;
        ShowLayerButtons();
        ShowUpperView();
        ShowGridNow();
    }

    /// <summary>Enter: the thing chosen opened - an event its window, a room's piece its settings in the Inspector.</summary>
    private void OpenChosen()
    {
        if (_selEvents.Count == 1 && _selItems.Count == 0 && _selEvents[0].Source != null && CanEditEvents) { _ = EditEvent(_selEvents[0]); return; }
        OpenInspector(SideTab.Edit);
    }

    /// <summary>A room's lower layer: its layer 1 (the floor and walls) or its layer 2 (the other background).</summary>
    public void SetRoomLowerLayer(int l)
    {
        _roomLowerLayer = l;
        if (_layer == EditLayer.Lower && InRoomObjects) SetRoomLayer(l);
        BuildPalette();
    }

    private void ShowLayerButtons()
    {
        foreach (var (k, b) in _layerButtons)
        {
            b.IsChecked = k == _layer;
            b.IsEnabled = _open == null || k != EditLayer.Upper || UpperAllowed;
        }
        _statusLayer.Text = _layer switch
        {
            EditLayer.Lower when InRoomObjects => _roomLowerLayer == 0 ? "Lower layer: floor & walls" : "Lower layer: the room's layer 2",
            EditLayer.Lower => "Lower layer",
            EditLayer.Upper when InRoomObjects => "Upper layer: the room's layer 3 (on top)",
            EditLayer.Upper => "Upper layer: over Link",
            _ => $"Events · {_events.Count(e => e.Source != null)}",
        };
        _paletteTitle.Text = _layer switch
        {
            EditLayer.Events => InRoomObjects || _open?.Kind == MapKind.Room ? "Events · put in the room" : "Events · put on the map",
            _ when InRoomObjects => "Room pieces · " + (_layer == EditLayer.Upper ? "Upper layer" : "Lower layer"),
            _ => "Chipset · " + (_layer == EditLayer.Upper ? "Upper layer" : "Lower layer"),
        };
    }

    private void ShowZoomButtons()
    {
        foreach (var (z, b) in _zoomButtons) b.IsChecked = Math.Abs(_map.Scale - z) < 0.01;
    }

    // ---------------------------------------------------------------- the inspector: the settings of what is chosen, the map's details

    /// <summary>The Inspector: the thing chosen's settings (Edit) or the map's details (Map), in a window of its own.</summary>
    public void OpenInspector(SideTab t)
    {
        ShowTab(t);
        if (SelfTesting) return;   // (the test reads the panels, never shown)
        if (_inspector == null)
        {
            _inspector = new Window
            {
                Title = "Inspector", Width = 380, Height = 620, MinWidth = 300, MinHeight = 300, Background = Ui.Island,
                ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual, CanResize = true,
            };
            var head = new DockPanel { Margin = new Thickness(12, 8) };
            head.Children.Add(Docked(TitleChrome.Buttons(_inspector, false), Dock.Right));
            var title = new TextBlock { Text = "Inspector", Classes = { "title" }, FontSize = 15, VerticalAlignment = VerticalAlignment.Center };
            head.Children.Add(title);
            var top = new Border { Background = Ui.Head, Child = head };
            TitleChrome.Use(_inspector, top);
            var root = new DockPanel();
            root.Children.Add(Docked(top, Dock.Top));
            root.Children.Add(new Border { Background = Ui.Island2, Child = _inspectScroll });
            _inspector.Content = root;
            _inspector.Closed += (_, _) => { _inspector = null; _inspectScroll.Content = null; };
            _inspector.KeyDown += (s, e) => { if (e.Key == Key.Escape) _inspector?.Close(); };
            var p = ((Window)this).Position;
            _inspector.Position = new PixelPoint(p.X + (int)(Bounds.Width * RenderScaling) - 400, p.Y + 90);
            _inspector.Show(this);
        }
        else _inspector.Activate();
    }

    // ---------------------------------------------------------------- the upper layer's view

    // (MainWindow.Upper: the upper layer over the lower one, the lower one dimmed while the upper is drawn)
    private bool UpperAllowed => _open != null && (InRoomObjects || OpenPaints);

    /// <summary>The status bar's brush: what a click puts (and in an upper layer, whether Link passes under it).</summary>
    private void ShowBrushStatus()
    {
        string s = "";
        if (_open != null)
        {
            if (_placing != null) s = _placing.Name;
            else if (InRoomObjects && _brushPiece != null && !EventsOn) s = _brushPiece.Name;
            else if (OpenPaints && !EventsOn && _brush != null && _brush.Cast<int>().Any(t => t >= 0))
            {
                s = $"Brush {_brush.GetLength(1)} × {_brush.GetLength(0)}";
                if (UpperPainting && UpperPassage() is { Length: > 0 } p) s += " · " + p;
            }
        }
        _statusBrush.Text = s;
        _statusBrush.IsVisible = s.Length > 0;
    }

    // ---- the self test's hands
    internal Control InspectorPanel => _inspectScroll;
    internal Control EditPanel => _editHost;
    internal bool PaletteHas(string name) => _paletteHost.Children.OfType<Control>().Any(c => c.Tag is string t && t == name);
    internal bool ToolEnabled(PaintTool t) => CanUseTool(t);

    // ---------------------------------------------------------------- shift map (RPG Maker's)

    /// <summary>The whole map's tiles moved by some tiles (RPG Maker's Shift map): what goes out on a side comes back on the other.</summary>
    private async Task ShiftMapAsk()
    {
        if (_open == null || !CanPaint) { _state.Text = "Only a map of tiles can be shifted."; return; }
        string a = await Dialogs.AskText(this, "Shift map", "How many tiles right and down (negative: left and up), as \"x y\":", "0 1", "Shift");
        if (string.IsNullOrWhiteSpace(a)) return;
        var parts = a.Split(new[] { ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2 || !int.TryParse(parts[0], out int dx) || !int.TryParse(parts[1], out int dy)) { _state.Text = "Two numbers, as \"3 -2\"."; return; }
        ShiftMap(dx, dy);
    }

    /// <summary>The map's tiles (and its upper layer) moved by dx, dy tiles, wrapping round: one step to undo.</summary>
    public void ShiftMap(int dx, int dy)
    {
        if (_open == null || !CanPaint) return;
        var t = Painted;
        int h = t.GetLength(0), w = t.GetLength(1);
        BeginStroke(new PixelPoint(0, 0));
        var before = (int[,])t.Clone();
        var changes = new List<(int, int, int)>();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                changes.Add((x, y, before[((y - dy) % h + h) % h, ((x - dx) % w + w) % w]));
        Apply(changes);
        _painting = false;
        EndStroke();
        _state.Text = $"The map shifted by {dx}, {dy} (Undo: Ctrl+Z).";
    }
}
