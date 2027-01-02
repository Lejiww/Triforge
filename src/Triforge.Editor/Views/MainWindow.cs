using Triforge.Api;
using System.Text.Json;
using System.Text.Json.Nodes;
using Avalonia;
using Avalonia.LogicalTree;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The ways of painting tiles, as RPG Maker's: a pencil, a filled rectangle, a filled ellipse, a fill of the same
/// tiles, the eraser (the ground put back; in a room: its pieces deleted); the arrow (choose, move, copy) everywhere,
/// the pencil in a room (put the piece chosen).
/// </summary>
public enum PaintTool { Pencil, Rectangle, Fill, Select, Ellipse, Eraser, Terrain, Surface, Pick }

/// <summary>The side column's three tabs: put things on the map, change the thing chosen, the map itself.</summary>
public enum SideTab { Place, Edit, Map }

/// <summary>
/// The editor: the top bar (Go to a map, the floor plan, the database, Test here, Save, More), the map itself in the
/// middle with its view and layers over it, the column at the right (Place, Edit, Map) and the tools under it. Maps are drawn by the game's engine and kept once drawn.
/// Painting (the overworld's areas): the brush is the tiles chosen in the palette (a click, or a drag for several) or
/// taken from the map (the right button, a click or a drag); the pencil puts it where the mouse goes, the rectangle
/// fills a rectangle with it, the fill fills the tiles alike that touch. Each stroke can be undone (per map). Save
/// writes the game data open; Save as writes a new game data beside it in the launcher's list.
/// </summary>
public sealed partial class MainWindow : Window
{
    public const int PaletteColumns = 8;

    private GameDataChoice _data;
    private readonly PixelGrid _map = new() { Zoom = 2, MapMode = true, RightPicks = true, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
    private readonly StackPanel _paletteHost = new() { Spacing = 6, Margin = new Thickness(10, 4, 10, 12) };
    private readonly StackPanel _mapHost = new() { Spacing = 8, Margin = new Thickness(10, 10, 10, 12) };
    private readonly StackPanel _hud = new() { Orientation = Orientation.Horizontal, Spacing = 14 };
    private readonly TextBlock _zoomText = new() { FontWeight = FontWeight.ExtraBold, MinWidth = 32, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.White };
    private readonly Image _mapThumb = new() { Width = 44, Height = 30, Stretch = Stretch.UniformToFill };
    private readonly TextBlock _mapPath = new() { FontSize = 11.5, Foreground = Ui.Muted };
    private Action _fitTopBar;   // the top bar made to fit (TopBar)
    private readonly TextBlock _mapName = new() { FontSize = 15, FontWeight = FontWeight.Bold, MaxWidth = 260, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly Dictionary<SideTab, ToggleButton> _tabButtons = new();
    private readonly List<ToggleButton> _storyButtons = new();
    private Border _story;
    private ToggleButton _eyeButton;
    private SideTab _tab = SideTab.Place;
    private bool _showObjects = true;
    private readonly List<(PixelGrid Grid, List<int> Ids)> _sections = new();
    private readonly List<(Button Button, MapObject Object)> _objectButtons = new();
    private readonly List<(int Section, PixelRect Rect, MapObject Object)> _objectSpots = new();   // the game's objects in the chipset
    private readonly ScrollViewer _mapScroll;
    private readonly ScrollViewer _paletteScroll;
    private readonly TextBlock _where = new() { VerticalAlignment = VerticalAlignment.Center, FontSize = 12.5, Foreground = Brushes.White };
    private readonly TextBlock _spriteCount = new() { VerticalAlignment = VerticalAlignment.Center, FontSize = 12.5, IsVisible = false };
    private readonly TextBlock _cell = new() { VerticalAlignment = VerticalAlignment.Center, FontSize = 12.5, Foreground = Brushes.White, IsVisible = false };
    private readonly TextBlock _state = new() { VerticalAlignment = VerticalAlignment.Center, FontSize = 12.5, Foreground = Ui.Soft };
    private readonly TextBlock _dataName = new() { FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Foreground = Ui.Muted };
    private readonly PictureCache _drawn = new();
    private readonly Dictionary<PaintTool, ToggleButton> _toolButtons = new();
    private ToggleButton _gridButton;
    private Button _undoButton, _redoButton, _saveButton;
    private MapNode _open;
    private MapPicture _openPicture;
    private int _request;

    // the game data being changed
    private GameDataFile _file;
    private OverworldMaps _maps;
    private readonly Dictionary<int, int[,]> _work = new();   // each area opened: its tiles as they are now

    // painting
    private PaintTool _tool = PaintTool.Pencil;
    private int[,] _brush = { { 0 } };
    private int[,] _strokeBefore;
    private PixelPoint _strokeStart;
    private PixelRect? _rectShown;
    private bool _picking, _painting, _paletteDrag;
    private PixelPoint _paletteStart;
    private PixelGrid _paletteGrid;

    // the event layer (RPG Maker's): the map's events shown, painting off
    // the mouse chooses things (the arrow): the events (and a room's pieces)
    private bool _eventMode => _layer == EditLayer.Events;
    private List<MapEvent> _events = new();
    private MapEvent _cameFrom;   // the event followed to the map open (a double click): where Link arrives is shown
    private readonly WrapPanel _ways = new();
    private readonly TextBlock _eventInfo = new() { VerticalAlignment = VerticalAlignment.Center, FontSize = 12.5, Foreground = Brushes.White, TextWrapping = TextWrapping.Wrap };
    private static readonly Dictionary<EventKind, (Color Color, string Letter, string Name)> kEventLook = new()
    {
        [EventKind.Entrance] = (Ui.KindEntrance, "E", "Entrances"),
        [EventKind.Hole] = (Ui.KindHole, "H", "Holes"),
        [EventKind.Exit] = (Ui.KindExit, "X", "Ways out"),
        [EventKind.Door] = (Color.Parse("#8fb4ff"), "D", "Doors"),
        [EventKind.Start] = (Ui.KindStart, "L", "Link comes in"),
        [EventKind.Sprite] = (Ui.KindSprite, "S", "Sprites"),
        [EventKind.Chest] = (Ui.KindThing, "C", "Chests"),
        [EventKind.Secret] = (Ui.KindSecret, "?", "Secrets"),
        [EventKind.GameStart] = (Color.Parse("#f2c17d"), "S", "Game starts"),
        [EventKind.Script] = (Ui.KindEvent, "!", "Events with commands"),
        [EventKind.Travel] = (Color.Parse("#7fc4f0"), "B", "Bird and whirlpool places"),
        [EventKind.Grave] = (Color.Parse("#b8b0a0"), "T", "Gravestones"),
        [EventKind.Gate] = (Color.Parse("#e0a050"), "G", "The story's gates"),
    };

    /// <summary>The map tree's folders and maps (filled once the game is up).</summary>
    public List<MapNode> Maps { get; private set; } = new();

    /// <summary>Done once the game is up and the tree filled (the self test waits for it).</summary>
    public Task Ready { get; }

    /// <summary>Changes not saved yet.</summary>
    public bool Unsaved => !AtSaved || _inlineDialogueStep != null && BookChanged;

    public MainWindow(GameDataChoice data)
    {
        _data = data;
        Width = 1400;
        Height = 860;
        MinWidth = 900;
        MinHeight = 560;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ShowTitle();

        _mapScroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            BringIntoViewOnFocusChange = false,   // (the first click on the map moved it by its margin)
            // the map in the middle of the view when it is smaller than it
            Content = _mapPad = new Border { Padding = new Thickness(24), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Child = new Panel { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Children = { _besideLayer, _map, _overlay } } },
        };
        _paletteScroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = _paletteHost,
        };

        _map.Scale = 2 / UiSize.Scale;
        _map.HoverChanged += c =>
        {
            _lastHover = c;
            Hovered(c);
        };
        _map.CellDoubleClicked += MapDoubleClicked;
        _map.MiddleClicked += c => { if (_open == null || PaintingOnMap) return; PickAt(c); if (_picking) MapReleased(c); };   // (the pipette: one tile at once)
        _map.Panned += d => _mapScroll.Offset += d;
        _map.ContextAt += MapContext;
        _map.Wheeled += (p, d) => StepZoom(d > 0 ? 1 : -1, p);
        _map.StrokeKept += () => _state.Text = "Stroke kept (Undo: Ctrl+Z).";
        _map.CellPressed += MapPressed;
        _map.CellDragged += MapDragged;
        _map.CellReleased += MapReleased;
        EnablePlacementDrops();
        _search.TextChanged += (_, _) => SearchChanged();

        // the map alone on the right (RPG Maker's): only the views that belong to the map over it
        var mapArea = new Panel { Background = Ui.MapBack, ClipToBounds = true };
        mapArea.Children.Add(_mapScroll);
        mapArea.Children.Add(OverMap(LegendHost(), HorizontalAlignment.Right, VerticalAlignment.Bottom));
        LayersPanel();   // (its views are the View menu's; its legends shown by LegendHost)
        AddEdgePills(mapArea);
        AddPlanLayer(mapArea);
        AddLinkLayer(mapArea);

        _paintHost = new Panel();   // (the tools of Paint, Build and Generate)
        StampPanels();
        var root = _workspaceRoot = new DockPanel { Background = Ui.Bg };
        _paintBar = new Panel { Children = { ToolStrip() } };
        root.Children.Add(Docked(WorkspaceCommands(), Dock.Top));
        root.Children.Add(Docked(_contextBar,Dock.Top));
        root.Children.Add(Docked(StatusBar(), Dock.Bottom));
        root.Children.Add(Docked(_shelf,Dock.Bottom));
        root.Children.Add(BuildDocks(new FrameBox(mapArea, "main", 9)));
        var title = MenuBar();
        _paintChrome = [_tourTargets["menu"], root.Children[2], ..mapArea.Children.Skip(1)];
        Content = new Panel { Children = { EditorPages(title, WorkflowBar(), root), BrowserLayer(), TourLayer() } };
        _tourTargets["map"] = mapArea;
        _tourTargets["go"] = _where;

        _state.Text = "Starting the game...";
        Current = this;
        Opened += (_, _) => _shown.TrySetResult();
        Ready = Start();
        KeyDown += OnKey;
        KeyUp += OnKeyUp;
        Closing += OnClosing;
        Closed += (_, _) => { ReleaseBlends(); ReleaseTilesets(); };
        _ = Task.Run(() => { ForgetOldBlends(); ForgetOldTilesets(); });
        Closed += (_, _) => StopTest();   // (a test still running closes with the editor)
        Closed += (_, _) => { ReleaseLock(); _autosave?.Stop(); try { if (_testGame is { HasExited: false }) _testGame.Kill(); } catch { } };
        UpdateButtons();
        void Relook() { if (_open != null) BuildPalette(); RefreshTree(); }
        EditorLook.Changed += Relook;
        Closed += (_, _) => EditorLook.Changed -= Relook;
    }

    private static Control OverMap(Control c, HorizontalAlignment h, VerticalAlignment v)
    {
        c.HorizontalAlignment = h;
        c.VerticalAlignment = v;
        c.Margin = new Thickness(12, 10, h == HorizontalAlignment.Right ? 22 : 12, v == VerticalAlignment.Bottom ? 20 : 10);
        return c;
    }

    private static Control Docked(Control c, Dock d) { DockPanel.SetDock(c, d); return c; }

    private void ShowTitle()
    {
        Title = $"Triforge GD Editor - {_data.Name}" + (Unsaved ? " *" : "");
        _dataName.Text = _data.Name + (Unsaved ? "  \u25CF" : "");
    }

    private async Task Start()
    {
        try { await StartUp(); }
        catch (Exception e)
        {
            _state.Text = "This game data could not be opened: " + e.Message;
            if (TestEventWindow == null && TestDatabaseWindow == null && !SelfTesting)
            {
                await WhenShown();
                await Dialogs.Ask(this, "This game data could not be opened", e.Message, "Close");
                _closeAsked = true;
                Close();
            }
            throw;
        }
    }

    /// <summary>The self test runs the editor (no questions asked of a player).</summary>
    internal static bool SelfTesting;

    private async Task StartUp()
    {
        if (!SelfTesting)
        {
            if (!TakeLock())
            {
                await WhenShown();
                await Dialogs.Ask(this, "Already open", $"\"{_data.Name}\" is already open in another GD Editor window.", "OK");
                _closeAsked = true;
                Close();
                return;
            }
            if (RepairInterruptedSave(DataFolder, OwnedNames) is { } repaired) _state.Text = repaired;
            await OfferRecovery();
        }
        string broken = CheckSideFiles();
        _file = new GameDataFile(_data.DataPath);
        InitializeClipboardIdentity();
        _maps = new OverworldMaps(_file);
        _ow = new OverworldPlaces(_file);
        _rm = new RoomEvents(_file);
        _props = new MapProperties(_file);
        _ro = new RoomObjects(_file);
        _tables = new EventTables(_file);
        _tiles = new OverworldTiles(_file);
        GameEngine.GameTileCount = OverworldTiles.GameTiles;
        StartAnim();
        _tables.UseLayouts(r => _ro.Get(r).LayoutByte >> 2);
        LoadBook();
        LoadPlaces();
        LoadWorld();
        LoadDecor();
        bool variants = TagVariants();
        await GameEngine.Start(_data.DataPath);
        RoomLook.ResetUsage(_places,_decor);
        _ro.LoadArt(_places,true);
        if (variants) _sprites ??= await GameSprites.Load(_data.DataPath);   // (their names for the maps; their places written back on Save)
        _areaLooks = await GameEngine.Run(() => Enumerable.Range(0, 0x80).Select(a => Triforge.Api.Game.World.Overworld.GameAreaLook((Triforge.Api.AreaId)a)).ToArray());
        _doorStamps.Clear();
        FillWorldTiles();
        ConvertScenes();
        await BuildMaps();
        await ReadSpriteKinds();
        _texts = new GameTexts(_file);
        _textsBy.Clear();
        try { await _texts.Load(); _textsBy[_texts.Language] = _texts; }
        catch (Exception e) { _state.Text = "The game's texts could not be read: " + e.Message; }   // (the maps open all the same)
        _state.Text = "";
        StartAutosave();
        if (broken != null && !SelfTesting) _ = Dialogs.Ask(this, "Some files could not be read", broken, "OK");
        // the first area of the Light World opened, as RPG Maker opens the first map (a project begun empty: its first map)
        var light = Maps[0].Children.FirstOrDefault(c => c.Name == "Light World");
        var first = EmptyProject ? FirstField() : light?.Children.FirstOrDefault(c => c.Id == 0x2c) ?? light?.Children.FirstOrDefault() ?? FirstField();
        if (!SelfTesting && LegacyStoryEnabled && first != null && Environment.GetCommandLineArgs().Contains("--story-overview"))
        {
            _npcStudio = Environment.GetCommandLineArgs().Contains("--npc-studio");
            var entry = _npcStudio ? _book.Events.FirstOrDefault(e => NpcRole(e) == "Shopkeeper") : _book.Events.FirstOrDefault();
            bool puzzleStart = Environment.GetCommandLineArgs().Contains("--room-puzzles");
            await Open(_npcStudio || puzzleStart ? first : StoryMap(entry?.Map) ?? first);
            string connect = Environment.GetCommandLineArgs().FirstOrDefault(x => x.StartsWith("--connect-room="));
            if (puzzleStart && Environment.GetCommandLineArgs().Contains("--door-groups") && _book.DoorGroups?.FirstOrDefault() is {} example)
                _puzzleRoom=example.Room;
            if (puzzleStart && connect != null && StoryMap("room:" + connect.Split('=').Last()) is {} room && _ro.Has(room.Id))
                ConnectFromRoom(room, null);
            else
            {
                ShowStory(entry?.Id ?? 0, puzzleStart);
                if (!puzzleStart && entry!=null && Environment.GetCommandLineArgs().Contains("--scene-stage")) StoryForm(entry);
            }
            return;
        }
        if (!SelfTesting && Environment.GetCommandLineArgs().Contains("--world-overview") &&
            _project.Maps.FirstOrDefault(m=>m.Region!=null && (m.Look==NightLook || !Environment.GetCommandLineArgs().Contains("--dark-overview"))) is {} source && Find(Maps,MapKind.Field,source.Id) is {} initial)
        {
            await Open(initial);
            ShowOverview();
            return;
        }
        if (Environment.GetCommandLineArgs().FirstOrDefault(s=>s.StartsWith("--paint-room=")) is {} startRoom &&
            int.TryParse(startRoom.Split('=').Last(),System.Globalization.NumberStyles.HexNumber,null,out int paintRoom) &&
            _ro.Has(paintRoom) && Find(Maps,MapKind.Room,paintRoom) is {} painting)
        {
            TerrainTools=true;
            await Open(painting);
            SetLayer(EditLayer.Lower);
            await ChangeWorkspace(1);
            if(Environment.GetCommandLineArgs().Contains("--carve"))Shapes?.StartCarving();
            _mapScroll.UpdateLayout();
            FitMap();
            return;
        }
        if(!SelfTesting && first!=null && Environment.GetCommandLineArgs().Contains("--build-pieces"))
        {
            TerrainTools=true;
            await Open(first);
            SwitchWorkspace(3);
            if(Shapes is {BuildWorkspace:true} builder)builder.HouseTool.SelectedIndex=13;
            return;
        }
        if (!SelfTesting && first != null && Environment.GetCommandLineArgs().Contains("--inspect"))
        {
            await Open(first);
            InspectMode();
            _mapScroll.UpdateLayout();
            FitMap();
            return;
        }
        if (first != null)
        {
            await Open(first);
            // The editor opens on the map with its tileset beside it: drawing the map comes first, its events have their tab.
            if (!SelfTesting && !LegacyStoryEnabled)
            {
                if (Environment.GetCommandLineArgs().Contains("--campaign")) { await EnterMapEvents(); ShowCampaign(); }
                else _state.Text = "Choose a tile and draw on the map. Press Ctrl+K to find any tool.";
            }
        }
        Avalonia.Threading.Dispatcher.UIThread.Post(TourOnFirstStart, Avalonia.Threading.DispatcherPriority.Background);
    }

    /// <summary>Opens a map of the game (Go to a map's choice).</summary>
    public void Select(MapNode n) { if (n != null && n.Kind != MapKind.Folder) _ = Open(n); }

    /// <summary>Opens a map: drawn by the game the first time, then kept (with its changes).</summary>
    public async Task Open(MapNode n)
    {
        if (_clipboardApplying) { _state.Text = "Wait for the clipboard edit to finish before changing maps."; return; }
        if(_open!=n)_map.ArrivalCell=null;
        FinishInlineDialogue();
        int request = ++_request;
        if (_open != n) { LeaveAfter(); if (_mirrorView) { _mirrorView = false; _mirrorBonks = null; _map.Overlay = null; } _typeCell = null; if (n.Kind is not (MapKind.Area or MapKind.Field)) _typesView = false; }
        if (_open != n) { _inspectCell = _roomHit = null; _inspectScroll.Offset = default; _evCell = null; _chosenEvent = null; _chosenItem = null; _items = new(); _roomCell = null; _pieces = new(); _selEvents.Clear(); _selItems.Clear(); _selTiles = null; _map.Chosen = null; ResetLayers(); }
        _open = n;
        for (var p = n.Parent; p != null; p = p.Parent) _treeOpen.Add(OpenKeyOf(p));   // (the map open shown in the tree)
        RefreshTree();
        // its row in view (once laid out), as RPG Maker's tree keeps the map open in sight
        var openRow = _rowsShown.FirstOrDefault(r => r.Node == n).Row;
        if (openRow != null) Avalonia.Threading.Dispatcher.UIThread.Post(() => openRow.BringIntoView(), Avalonia.Threading.DispatcherPriority.Background);
        ClosePlan();
        ShowEdges();
        _where.Text = n.Label;
        _mapName.Text = n.Label;
        _fitTopBar?.Invoke();
        _mapPath.Text = MapPlace(n);
        ShowStory();
        // A map picture can be cached independently of its editable tile array (for
        // example, by a destination preview). Rebuild a cold painting map from its
        // own data rather than accepting a picture with no working tiles behind it.
        if (n.Kind is MapKind.Area or MapKind.Field && !_work.ContainsKey(OpenKey))
            _drawn.Remove((n.Kind, n.Id));
        if (!_drawn.TryGetValue((n.Kind, n.Id), out var mp))
        {
            _state.Text = "Drawing the map...";
            try
            {
                if (n.Kind == MapKind.Area)
                {
                    if (!_work.TryGetValue(n.Id, out var tiles)) _work[n.Id] = tiles = LoadTiles(n.Id);
                    mp = await GameEngine.Area(n.Id, (int[,])tiles.Clone());
                }
                else if (n.Kind == MapKind.Field)
                {
                    // a project's own map: its tiles drawn with the graphics and colours of the game area it takes them from
                    if (!_work.TryGetValue(FieldKey(n.Id), out var tiles)) _work[FieldKey(n.Id)] = tiles = BookTiles(n.Id);
                    var own = OwnOf(n.Id);
                    mp = await GameEngine.Area(_project.Map(n.Id)?.Look ?? 0x2c, (int[,])tiles.Clone(), own);
                }
                else
                    mp = await GameEngine.Room(n.Id, _props.Header(n.Id), _ro.Has(n.Id) ? _ro.Get(n.Id) : null);
            }
            catch (Exception e)
            {
                if (request == _request) _state.Text = "This map could not be drawn: " + e.Message;
                return;
            }
            _drawn[(n.Kind, n.Id)] = mp;
        }
        if (request != _request) return;
        _openPicture = mp;
        OverworldTiles.OwnTypes = n.Kind == MapKind.Field ? _project.TypesOf(_project.Map(n.Id)) : null;
        ShowRoomPicture();
        _animDirty = true;
        if (_typesView) ShowTypes();
        _mapThumb.Source = Bitmaps.From(mp.Picture);
        _mapScroll.Offset = default;
        _items = new();
        ApplyLayer();
        ShowLayers();
        SetRoomGrid();
        BuildPalette();
        UpdateGhost();
        await LoadEvents(n);
        if (request != _request) return;
        int w = mp.Picture.Width / 16, h = mp.Picture.Height / 16;
        _state.Text = n.Kind == MapKind.Room
            ? (mp.ByTheGame ? "" : "The game could not enter this room - ") + $"{w} × {h} tiles"
            : (mp.ByTheGame ? "" : "Drawn by the editor (the game could not go there) - ") + $"{w} × {h} tiles";
        await LoadRoomObjects(n);
        if (request != _request) return;
        ShowEdges();
        ShowBeside();
        UpdateButtons();
    }

    private bool CanPaint => OpenPaints && _openPicture != null && _work.ContainsKey(OpenKey);

    // ---------------------------------------------------------------- the brush

    private static PixelRect Span(PixelPoint a, PixelPoint b) =>
        new(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X) + 1, Math.Abs(a.Y - b.Y) + 1);

    private static TextBlock Head(string text) => new() { Text = text, Classes = { "head" }, Margin = new Thickness(2, 8, 0, 2) };

    /// <summary>The tiles' families open (false) or as they were (true); the self test's way to the tiles.</summary>
    public void ShowPalette(bool objects)
    {
        if (!objects && _openPicture != null)
            foreach (var sec in _openPicture.Sections) _closedFamilies.Add("+Tiles · " + sec.Name);
        if (_open != null) BuildPalette();
    }

    /// <summary>The brush: a whole object of the palette (its ground left as it is).</summary>
    public void ChooseObject(int index)
    {
        if (index < 0 || index >= _objectSpots.Count) return;
        var (section, r, _) = _objectSpots[index];
        ChooseTiles(section, r);
        if (_tool != PaintTool.Pencil) SetTool(PaintTool.Pencil);
    }

    /// <summary>The brush: the tiles of a block of a heading of the palette.</summary>
    public void ChooseTiles(int section, PixelRect r)
    {
        if (section < 0 || section >= _sections.Count) return;
        var (grid, ids) = _sections[section];
        int columns = grid.Columns, rows = (ids.Count + columns - 1) / columns;
        r = new PixelRect(r.X, r.Y, Math.Min(r.Width, columns - r.X), Math.Min(r.Height, rows - r.Y));
        if (r.Width <= 0 || r.Height <= 0) return;
        var b = new int[r.Height, r.Width];
        for (int y = 0; y < r.Height; y++)
            for (int x = 0; x < r.Width; x++)
            {
                int i = (r.Y + y) * columns + r.X + x;
                b[y, x] = i < ids.Count ? ids[i] : -1;
            }
        if (!b.Cast<int>().Any(v => v >= 0)) return;
        ClearChoice();
        grid.Chosen = r;
        _paletteGrid = grid;
        _placing = null;
        if (OpenPaints) SetBrush(b);
        if (_tool == PaintTool.Select) SetTool(PaintTool.Pencil);
        UpdateBrushHint();
    }

    private void ClearChoice()
    {
        foreach (var (g, _) in _sections) g.Chosen = null;
        foreach (var (b, _) in _objectButtons) b.Classes.Remove("on");
        _paletteGrid = null;
    }

    private void SetBrush(int[,] b)
    {
        if (!AllowedBrush(b)) { _state.Text = "These tiles are not allowed now. Set Allowed to All tiles at the top to draw with them."; return; }
        _brush = b;
        SyncEdgeToggle();
        _map.HoverSize = (_tool == PaintTool.Surface && SurfaceSampleReady || _tool == PaintTool.Terrain && TerrainBrushRules.IsSample(b)) ? new PixelSize(3,3) : _tool is PaintTool.Pencil or PaintTool.Terrain ? new PixelSize(b.GetLength(1), b.GetLength(0)) : new PixelSize(1, 1);
        UpdateGhost();
        StampRandomCursor(); RefreshStampScratch();
    }

    // ---------------------------------------------------------------- painting on the map

    // the brush put with its top left on c (the pencil)
    private void Stamp(PixelPoint c)
    {
        if(StampRandomTile(c.X,c.Y) is int random)
        {
            var at=Painted;
            if((uint)c.X<at.GetLength(1)&&(uint)c.Y<at.GetLength(0)&&KeepDepth(c.X,c.Y,random,c.Y+1,null))Apply(new[]{(c.X,c.Y,random)});
            return;
        }
        string stamp=TerrainTools && _brush.Length>1?Guid.NewGuid().ToString("N"):null;
        var t = Painted;
        var changes = new List<(int X, int Y, int Tile)>();
        for (int y = 0; y < _brush.GetLength(0); y++)
            for (int x = 0; x < _brush.GetLength(1); x++)
            {
                int tx = c.X + x, ty = c.Y + y, v = _brush[y, x];
                if (v < 0 || tx < 0 || ty < 0 || tx >= t.GetLength(1) || ty >= t.GetLength(0)) continue;
                if (KeepDepth(tx,ty,v,c.Y + _brush.GetLength(0),stamp)) changes.Add((tx, ty, v));
            }
        Apply(changes);
    }

    // the brush repeated over a rectangle (the ellipse: over the ellipse it holds) from the stroke's start, the tiles left by the last one put back
    private void ShowRectangle(PixelRect r)
    {
        var changes = new List<(int, int, int)>();
        if (_rectShown is { } old)
            for (int y = old.Y; y < old.Bottom; y++)
                for (int x = old.X; x < old.Right; x++)
                    if (!r.Contains(new PixelPoint(x, y))) changes.Add((x, y, _strokeBefore[y, x]));
        bool ellipse = _tool == PaintTool.Ellipse;
        for (int y = r.Y; y < r.Bottom; y++)
            for (int x = r.X; x < r.Right; x++)
                changes.Add((x, y, !ellipse || InEllipse(r, x, y) ? ShapeTile(r, x, y) : _strokeBefore[y, x]));
        _rectShown = r;
        _map.Chosen = r;
        Apply(changes);
    }

    // the brush repeated over the tiles alike that touch the one clicked (up, down, left, right)
    private void Fill(PixelPoint c)
    {
        if ((_map.Modifiers & KeyModifiers.Shift) != 0) { FillAlike(c); return; }   // (everywhere on the map)
        var t = Painted;
        int h = t.GetLength(0), w = t.GetLength(1), from = t[c.Y, c.X];
        var seen = new bool[h, w];
        var todo = new Stack<PixelPoint>();
        todo.Push(c);
        var changes = new List<(int, int, int)>();
        while (todo.Count > 0)
        {
            var p = todo.Pop();
            if (p.X < 0 || p.Y < 0 || p.X >= w || p.Y >= h || seen[p.Y, p.X] || t[p.Y, p.X] != from) continue;
            seen[p.Y, p.X] = true;
            changes.Add((p.X, p.Y, BrushAt(p.X, p.Y)));
            todo.Push(new PixelPoint(p.X + 1, p.Y)); todo.Push(new PixelPoint(p.X - 1, p.Y));
            todo.Push(new PixelPoint(p.X, p.Y + 1)); todo.Push(new PixelPoint(p.X, p.Y - 1));
        }
        Apply(changes);
    }

    private int BrushAt(int x, int y)
    {
        int bh = _brush.GetLength(0), bw = _brush.GetLength(1);
        int v = _brush[((y - _strokeStart.Y) % bh + bh) % bh, ((x - _strokeStart.X) % bw + bw) % bw];
        if(StampRandomTile(x,y) is int random) v=random;
        return v < 0 ? _strokeBefore[y, x] : v;
    }

    /// <summary>Tiles changed on the open area: its tiles, its picture.</summary>
    private void Apply(IEnumerable<(int X, int Y, int Tile)> changes, bool deferPictures = false)
    {
        if(ExtraLayerPainting){ApplyAuthoredUpper(changes);return;}
        if (UpperPainting)
        {
            var upper=UpperOf(OpenKey);
            ApplyUpper(changes.Select(c=>
            {
                var p=new PixelPoint(c.X,c.Y);
                return c.Tile<0 && Raised(p,upper[c.Y,c.X])?(c.X,c.Y,UnderStamp(p)):c;
            }));
            return;
        }
        var t = Painted;
        var pic = _openPicture.Picture;
        int minX = int.MaxValue, minY = int.MaxValue, maxX = -1, maxY = -1;
        foreach (var (x, y, tile) in changes)
        {
            if (t[y, x] == tile) continue;
            t[y, x] = tile;
            if (!deferPictures && PictureOf(tile) is { } px)
                GameEngine.Blit(pic, px, x * 16, y * 16);
            _animDirty = true;
            minX = Math.Min(minX, x); minY = Math.Min(minY, y); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y);
        }
        if (maxX < 0) return;
        Bitmaps.Update(_map.Bitmap, pic, new PixelRect(minX * 16, minY * 16, (maxX - minX + 1) * 16, (maxY - minY + 1) * 16));
        _map.InvalidateVisual();
    }

    private void EndStroke(object tilesBefore = null, bool redrawTerrain = false, BlendChange blend = null, bool clearSite = false, InteriorEdit homes = null, Triforge.Modding.FieldOverlay sky = null)
    {
        if (_after) { AfterStrokeEnd(); return; }
        if(ExtraLayerPainting)
        {
            var up=ActiveUpper;
            if(Same(_strokeBefore,up))return;
            var extraStep=Begin($"Paint layer {_activeExtraLayer} • {_open.Name}",Array.Empty<string>(),session:false);
            extraStep.Before[AuthoredUpperPart]=_strokeBefore;extraStep.After[AuthoredUpperPart]=(int[,])up.Clone();Push(extraStep);
            return;
        }
        if(blend==null || UpperPainting)GuardPassages();
        if (UpperPainting)
        {
            // the upper layer: kept in the book (no table of the game to fill)
            var up = UpperOf(OpenKey);
            if (Same(_strokeBefore, up) && !DepthChanged()) return;
            string uw = _tool switch { PaintTool.Eraser => "Erase the upper layer of ", PaintTool.Fill => "Fill the upper layer of ", _ => "Paint the upper layer of " };
            var us = Begin(uw + _open.Name, Array.Empty<string>(), session: false);
            us.Before[$"upper:{OpenKey}"] = _strokeBefore;
            us.After[$"upper:{OpenKey}"] = (int[,])up.Clone();
            FinishDepth(us);
            Push(us);
            if(_open?.Kind==MapKind.Field && us.After.ContainsKey("depth:"+DepthKey))ShowUpperView();
            return;
        }
        var after = _work[OpenKey];
        if (Same(_strokeBefore, after) && !DepthChanged() && !TerrainChanged() && blend?.Upper==null && blend?.After==null && homes==null) return;
        if (_tool == PaintTool.Surface) ForgetUnusedSurfaces();
        try { StoreTiles(OpenKey, after); }
        catch (TableFullException e)
        {
            if (tilesBefore != null) _tiles.Restore(tilesBefore);
            if (blend?.Before!=null) RestoreSheet(blend.Before);
            if (blend?.Upper!=null) PutUpper(OpenKey,blend.Upper);
            // the stroke taken back: the map as it was
            var back = new List<(int, int, int)>();
            for (int y = 0; y < after.GetLength(0); y++)
                for (int x = 0; x < after.GetLength(1); x++)
                    if (after[y, x] != _strokeBefore[y, x]) back.Add((x, y, _strokeBefore[y, x]));
            Apply(back);
            StoreTiles(OpenKey, _work[OpenKey]);
            _state.Text = e.Message;
            if (!SelfTesting) _ = Dialogs.Ask(this, "The game's table is full", e.Message, "OK");
            return;
        }
        string what = _tool switch { PaintTool.Eraser => "Erase on ", PaintTool.Rectangle => "Rectangle on ", PaintTool.Ellipse => "Ellipse on ", PaintTool.Fill => "Fill on ", PaintTool.Terrain => "Auto edges on ", PaintTool.Surface => "Blend ground on ", _ => "Paint " };
        if(blend==null && _marksBefore!=null && _upper.TryGetValue(OpenKey,out var existingUpper))
        {
            // A pencil or fill on the lower layer can invalidate a generated
            // overlay. Never remove upper tiles the painter placed by hand.
            var clear=new List<(int,int,int)>();
            foreach(var (k,m) in _marksBefore)
            {
                int x=k&65535,y=k>>16;
                if((uint)x>=after.GetLength(1) || (uint)y>=after.GetLength(0) || _strokeBefore[y,x]!=m.Tile || after[y,x]==m.Tile)continue;
                int top=existingUpper[y,x];
                if(top>=0 && (top==m.Detail || top==m.Crown))clear.Add((x,y,-1));
            }
            if(clear.Count>0)
            {
                blend=new(null,null,(int[,])existingUpper.Clone());
                ApplyUpper(clear);
            }
        }
        var step = Begin(what + _open.Name, Array.Empty<string>(), session: false);
        step.RedrawTerrain = redrawTerrain;
        if(sky!=null && _open.Kind==MapKind.Field && _project.Map(_open.Id) is {} field)
        {
            step.Before[$"sky:{field.Id}"]=field.Overlay;
            step.After[$"sky:{field.Id}"]=field.Overlay=sky;
        }
        if(blend?.Before!=null)
        {
            step.Before["blends"]=blend.Before;
            step.After["blends"]=blend.After;
        }
        if(blend?.Upper!=null)
        {
            step.Before[$"upper:{OpenKey}"]=blend.Upper;
            step.After[$"upper:{OpenKey}"]=(int[,])UpperOf(OpenKey).Clone();
            if(clearSite)FinishSiteClearing(step,blend.Upper);
        }
        if (tilesBefore != null)
        {
            step.Before["tileset"] = tilesBefore;
            step.After["tileset"] = _tiles.Snapshot();
        }
        step.Before[$"tiles:{OpenKey}"] = _strokeBefore;
        step.After[$"tiles:{OpenKey}"] = (int[,])after.Clone();
        FinishTerrain(step);
        FinishSurface(step);
        FinishDepth(step);
        if(homes!=null)CommitHomes(step,homes);
        Push(step);
    }

    private static bool Same(int[,] a, int[,] b)
    {
        if (a.Length != b.Length) return false;
        for (int y = 0; y < a.GetLength(0); y++)
            for (int x = 0; x < a.GetLength(1); x++)
                if (a[y, x] != b[y, x]) return false;
        return true;
    }


    // ---------------------------------------------------------------- saving

    /// <summary>Writes the changes into the game data open.</summary>
    public bool Save()
    {
        FinishInlineDialogue();
        try { SaveWhole(); }
        catch (Exception e)
        {
            NotSaved(e);
            return false;
        }
        MarkAllSaved();
        ShowTitle();
        UpdateButtons();
        _state.Text = $"Saved into \"{_data.Name}\".";
        TellTilesetsWithoutPicture();
        return true;
    }

    // Said at the save, once for each: its tiles will not show in the game.
    private readonly HashSet<int> _tilesetsTold = new();
    private void TellTilesetsWithoutPicture()
    {
        var lost = TilesetsWithoutPicture();
        if (lost.Count == 0) return;
        string names = string.Join(", ", lost.Select(t => $"\"{t.Name}\""));
        _state.Text += $" The picture of the tileset {names} is missing: Database, Tilesets, Re-import.";
        if (lost.All(t => !_tilesetsTold.Add(t.Id)) || SelfTesting) return;
        _ = Dialogs.Ask(this, "A tileset without its picture", $"Everything is saved, but the picture of {names} is not there any more: in the game, the maps show their ground in place of its tiles.\n\nOpen the database on Tilesets, choose it, then Re-import: its tiles' types and your maps stay as they are.", "OK");
    }

    /// <summary>
    /// A launcher's game data changed by the editor is marked so (rom.json's edited): the launcher never makes it again
    /// from its ROM, which would undo the changes.
    /// </summary>
    private void NotSaved(Exception e)
    {
        _state.Text = "Not saved: " + e.Message;
        if (!SelfTesting) _ = Dialogs.Ask(this, "Not saved", e.Message + "\n\nNothing was changed on the disk: the game data is as it was at the last save, and your changes are still here.", "OK");
    }

    private static void MarkEdited(string folder)
    {
        string path = Path.Combine(folder, "rom.json");
        if (!File.Exists(path) || JsonNode.Parse(File.ReadAllText(path)) is not JsonObject json) return;
        string key = json.Select(p => p.Key).FirstOrDefault(x => string.Equals(x, "edited", StringComparison.OrdinalIgnoreCase)) ?? "edited";
        if (json[key]?.GetValue<bool>() == true) return;
        json[key] = true;
        File.WriteAllText(path, json.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
    }

    /// <summary>
    /// Writes the game data, with the changes, as a new game data of the launcher's list (beside the one open, its
    /// rom.json as the launcher writes a tool's: edited, made from the one open), then goes on with it.
    /// </summary>
    public bool SaveAs(string name)
    {
        FinishInlineDialogue();
        try
        {
            string folder = Path.GetDirectoryName(_data.DataPath);
            string roms = Path.GetDirectoryName(folder);
            var json = File.Exists(Path.Combine(folder, "rom.json")) ? JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "rom.json"))) as JsonObject : null;
            if (json == null || roms == null) throw new InvalidOperationException("This game data is not one of the launcher's.");
            string id = Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(20));
            string dir = Path.Combine(roms, id), making = dir + Staging;
            // the whole game data copied (everything beside it: tables, database, pictures, music, events, title clip;
            // not its ROM, its rom.json made below), the changes written into the copy, then put in the launcher's list
            if (Directory.Exists(making)) Directory.Delete(making, true);
            CopyTree(folder, making, name => name.Equals("rom.json", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".sfc", StringComparison.OrdinalIgnoreCase) || name.Contains(".broken-"));
            string data = Path.Combine(making, Path.GetFileName(_data.DataPath));
            WriteDataInto(data);
            string Key(string k) => json.Select(p => p.Key).FirstOrDefault(x => string.Equals(x, k, StringComparison.OrdinalIgnoreCase)) ?? k;
            json[Key("sha1")] = id;
            json[Key("name")] = name;
            json[Key("edited")] = true;
            json[Key("base")] = string.IsNullOrEmpty(_data.Id) ? Path.GetFileName(folder) : _data.Id;
            json[Key("added")] = DateTime.Now;
            File.WriteAllText(Path.Combine(making, "rom.json"), json.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            Directory.Move(making, dir);
            DropRecovery();
            ReleaseLock();
            _data = new GameDataChoice(name, id, Path.Combine(dir, Path.GetFileName(_data.DataPath)));
            if (!SelfTesting) TakeLock();
        }
        catch (Exception e)
        {
            NotSaved(e);
            return false;
        }
        MarkAllSaved();
        ShowTitle();
        UpdateButtons();
        _state.Text = $"Saved as \"{name}\": a new game data, in the launcher's list.";
        return true;
    }

    private async Task<bool> SaveAsAsk()
    {
        string name = await Dialogs.AskText(this, "Save as a new game data", "Its name, as the launcher will show it:", _data.Name + " (2)", "Save");
        return !string.IsNullOrWhiteSpace(name) && SaveAs(name.Trim());
    }

    private bool _closeAsked;
    private async void OnClosing(object sender, WindowClosingEventArgs e)
    {
        if (_storyDraft != null) { e.Cancel = true; _ = Dialogs.Ask(this, "Event draft", "Apply or cancel your event before closing.", "OK"); return; }
        if(PaintingOnMap){ e.Cancel=true; _=AskCancelDraft(); return; }
        if(Shapes?.Studio==true){ e.Cancel=true; _=LeaveTerrain(); return; }
        if (!Unsaved || _closeAsked) return;
        e.Cancel = true;
        int a = await Dialogs.Ask(this, "Save the changes?", $"\"{_data.Name}\" has changes that are not saved.", "Save", "Don't save", "Cancel");
        if (a == 2 || a < 0) return;
        if (a == 0 && !await SaveAsk()) return;
        if (a == 1) DropRecovery();   // (thrown away: not offered back)
        _closeAsked = true;
        Close();
    }

    // ---------------------------------------------------------------- menu, tool bar, status line

    /// <summary>The map shows the story's beginning (0), middle (1) or end (2): its sprites of that moment.</summary>
    public async Task SetStory(int step)
    {
        _spriteStep = step;
        for (int i = 0; i < _storyButtons.Count; i++) _storyButtons[i].IsChecked = i == step;
        if (_open != null) await LoadEvents(_open);
    }

    // the moment of the story counts for the overworld's areas only (their sprites)
    private void ShowStory() => _story.IsVisible = _open?.Kind == MapKind.Area && _open.Id < 0x90;

    /// <summary>Shows a tab of the side column: Place (the palette), Edit (what is chosen on the map), Map (the map itself).</summary>
    public void ShowTab(SideTab t)
    {
        if (t == SideTab.Place && InspectorVisible) t = SideTab.Edit;
        if (_tab != t) _inspectScroll.Offset = default;
        _tab = t;
        _selectionTab.IsChecked = t == SideTab.Edit;
        _detailsTab.IsChecked = t == SideTab.Map;
        foreach (var (k, b) in _tabButtons) b.IsChecked = k == t;
        // (the palette is always at the left; Edit and Map are the Inspector's)
        if (t != SideTab.Place) _inspectScroll.Content = t == SideTab.Edit ? _editHost : _mapHost;
        if (t == SideTab.Edit) BuildEditPanel();
        if (t == SideTab.Map) { BuildMapPanel(); _inspectScroll.Offset = default; }
        if (InRoomObjects) ShowRoomBoxes();   // (the room's parts shown with the Map tab)
    }

    /// <summary>The Map tab: the map open (its picture, name, size), its properties, where it leads.</summary>
    private void BuildMapPanel()
    {
        _mapHost.Children.Clear();
        if (_open == null || _openPicture == null) return;
        int w = _openPicture.Picture.Width / 16, h = _openPicture.Picture.Height / 16;
        var thumb = new Image { Source = _map.Bitmap, Width = 52, Height = 52, Stretch = Stretch.UniformToFill };
        RenderOptions.SetBitmapInterpolationMode(thumb, BitmapInterpolationMode.None);
        _mapHost.Children.Add(new Border
        {
            Classes = { "card" },
            Child = new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 12,
                Children =
                {
                    new Border { CornerRadius = new CornerRadius(12), ClipToBounds = true, Child = thumb },
                    new StackPanel
                    {
                        VerticalAlignment = VerticalAlignment.Center,
                        Children =
                        {
                            new TextBlock { Text = _open.Label, Classes = { "title" }, FontSize = 17, TextWrapping = TextWrapping.Wrap, MaxWidth = 250 },
                            new TextBlock { Text = $"{MapPlace(_open)} · {w} × {h} tiles", Foreground = Ui.Muted, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, MaxWidth = 250 },
                        },
                    },
                },
            },
        });
        ShapeCards();
        RoomCard();
        WaysCard();
        MadeRoomCard();
        MapSettings(_open);
        if (_ways.Children.Count > 0)
        {
            _mapHost.Children.Add(Section("Leads to", "its stairs, its hole, its doors"));
            (_ways.Parent as Panel)?.Children.Remove(_ways);
            _mapHost.Children.Add(_ways);
        }
        // how much room the game's tables still have (a full one refuses, it never breaks the game data)
        _mapHost.Children.Add(Section("Room left", "in the game's tables"));
        _mapHost.Children.Add(Rows(
            ("Overworld", Wrap($"{OverworldMaps.MaxPieces - _maps.PieceCount:N0} new groups of 2 × 2 tiles")),
            ("Entrances", Wrap($"{Math.Max(0, 256 - _tables.Entrances.Count)} new ones")),
            ("Blocks, torches", Wrap($"{_ro.FreeBlocks} blocks, {_ro.FreeTorches} torch places"))));
    }

    // where a map is: its folders in the tree (the Light World; a dungeon and its floor)
    private static string MapPlace(MapNode n)
    {
        var l = new List<string>();
        if (n.Kind == MapKind.Field || n.Place != 0) { for (var p = n.Parent; p != null; p = p.Parent) l.Insert(0, p.Name); return string.Join(" › ", l); }   // (the project's folders, its name first)
        for (var p = n.Parent; p != null && p.Parent != null; p = p.Parent) l.Insert(0, p.Label);
        return l.Count == 0 ? (n.Kind == MapKind.Room ? "Room" : "Area") : string.Join(" › ", l);
    }

    private void UpdateButtons()
    {
        if (_undoButton == null) return;
        _undoButton.IsEnabled = CanUndo(true);
        _redoButton.IsEnabled = CanUndo(false);
        ToolTip.SetTip(_undoButton, UndoLabel(true) is { } u ? $"Undo: {u} (Ctrl+Z)" : "Undo (Ctrl+Z)");
        ToolTip.SetTip(_redoButton, UndoLabel(false) is { } r ? $"Redo: {r} (Ctrl+Y)" : "Redo (Ctrl+Y)");
        _saveButton.IsEnabled = Unsaved;
        foreach (var (t, b) in _toolButtons) b.IsEnabled = CanUseTool(t);
        ShowLayerButtons();
        ShowZoomButtons();
        RefreshMenuChecks();
    }

    // the arrow everywhere; the pencil with a brush; the eraser for an area's tiles or a room's pieces; the shapes and the fill for an area's tiles
    private bool CanUseTool(PaintTool t) => _open != null && (_layer == EditLayer.Events ? t == PaintTool.Select || t == PaintTool.Pencil && _placing != null : t switch
    {
        PaintTool.Select => true,
        PaintTool.Pencil => CanPaint || InRoomObjects || _placing != null,
        PaintTool.Eraser or PaintTool.Pick => CanPaint || InRoomObjects,
        PaintTool.Terrain => CanTerrain,
        PaintTool.Surface => CanSurface,
        _ => CanPaint,
    });

    public void SetTool(PaintTool t)
    {
        if (_open != null && !CanUseTool(t)) return;
        if (t == PaintTool.Select) { _placing = null; _brushPiece = null; _templateBrush = null; ActiveGroup = null; }
        if (t != PaintTool.Pencil || _brushPiece != null || _placing != null || _templateBrush != null || _doorBrush) ActiveGroup = null;
        if (t is PaintTool.Rectangle or PaintTool.Ellipse or PaintTool.Fill or PaintTool.Eraser or PaintTool.Terrain or PaintTool.Surface or PaintTool.Pick) _placing = null;
        if (t != PaintTool.Select && _band != null) { _band = null; _map.Band = null; }
        if (_doorBrush && (t != PaintTool.Pencil || _placing != null || _brushPiece != null || _templateBrush != null))
        {
            _doorBrush = false;
            _map.Floating = null;
            ShowRoomBoxes();
        }
        if (t != PaintTool.Pencil) _templateBrush = null;
        if (t != PaintTool.Select)
        {
            ForgetInspectCell();
            if (_inspectDock.IsVisible && _tab == SideTab.Edit) HideInspector(false);
        }
        _tool = t;
        _map.RightPicks = !EventsOn && !InRoomObjects && t != PaintTool.Select;
        SurfacePicker.IsVisible=t==PaintTool.Surface;
        if (_layer != EditLayer.Events && t != PaintTool.Pick) _lastDrawTool = t;
        foreach (var (k, b) in _toolButtons) b.IsChecked = k == t;
        RefreshMenuChecks();
        if (InRoomObjects) SetRoomHover();
        else _map.HoverSize = (t == PaintTool.Surface && SurfaceSampleReady || t == PaintTool.Terrain && TerrainSampleReady) ? new PixelSize(3,3) : (t is PaintTool.Pencil or PaintTool.Terrain) && _placing == null ? new PixelSize(_brush.GetLength(1), _brush.GetLength(0)) : new PixelSize(1, 1);
        if (_open != null) RefreshView();
        UpdateBrushHint();
        UpdateGhost();
        StampRandomCursor();
        UpdateCursor();
        UpdateQuickPlacementBar();
    }

    public void SetZoom(int z) => SetScale(Math.Clamp(z, 1, 8));

    /// <summary>The events shown on the map while placing (always shown in Edit).</summary>
    public void ShowMarks(bool on)
    {
        _showMarksInTiles = on;
        RefreshMenuChecks();
        ShowMarkers();
    }

    private static readonly Dictionary<string, Geometry> s_glyphs = new();
    private static Geometry Glyph(string data) => s_glyphs.TryGetValue(data, out var g) ? g : s_glyphs[data] = Geometry.Parse(data);

    /// <summary>
    /// The game's sprites of the map open (an area's in the story's step shown, a room's but its overlords, the events
    /// playing a sprite's own behavior), against the 16 the game runs at once: shown under the map, warm past 16.
    /// </summary>
    internal int SpriteCount()
    {
        if (_open == null) return 0;
        return _events.Count(e => e.Source switch
        {
            OverworldSprite => true,
            RmSprite s => !s.IsOverlord,
            ScriptRef r => Script(r.Id) is { Pages.Count: > 0 } ev && ev.Pages[0] is { Sprite: >= 0, GameBehavior: true },
            _ => false,
        });
    }

    internal string SpriteCountText => _spriteCount.IsVisible ? _spriteCount.Text : "";

    private void ShowSpriteCount()
    {
        int n = SpriteCount();
        _spriteCount.IsVisible = _open != null && n > 0;
        _spriteCount.Text = n > 16 ? $"Sprites {n} / 16: the game runs 16 at once" : $"Sprites {n} / 16";
        _spriteCount.Foreground = n > 16 ? new SolidColorBrush(Color.Parse("#ff9a6a")) : Ui.Soft;
        ToolTip.SetTip(_spriteCount, "The game's sprites on this map (with the events playing a sprite's own behavior): the game runs 16 at once, the ones past it do not appear.");
    }

    private void ShowMarkers()
    {
        ShowSpriteCount();
        bool shown = _eventMode || _showMarksInTiles;
        ShowPrefabArt(shown);
        _map.Markers = shown ? _events.Select(ev =>
        {
            var (badge, badgeColor) = LevelBadge(ev);
            if (badge == null && ev.Kind == EventKind.Entrance && ev.Source is OverworldDoor od && WayIn(od) == DoorWay.Never) (badge, badgeColor) = ("!", Color.Parse("#e7766f"));   // (Link never goes in)
            return new PixelGrid.Marker(ev.X, ev.Y, kEventLook[ev.Kind].Color, kEventLook[ev.Kind].Letter, ev.Px, ev.Py, EventPicture(ev),
                Glyph(kEventIcon[ev.Kind].Data), kEventIcon[ev.Kind].Stroked, _selEvents.Contains(ev) && _selEvents.Count > 1, _lifting && _selEvents.Contains(ev), badge, badgeColor);
        }).ToList() : null;
        ShowLink();
        ShowLinks();
        _map.MarkedCell = _chosenEvent != null || _eventMode ? _evCell : null;
        _map.MarkerOpacity = _eventMode ? 1 : 0.5;
    }

    /// <summary>The hint over the map's top right corner: what the mouse does now.</summary>
    private void ShowHint() => UpdateHint();

    private bool _gridChosen;

    /// <summary>The grid shown (the event layer always shows it, as RPG Maker's: each tile an event's place).</summary>
    public void SetGrid(bool on)
    {
        _gridChosen = on;
        ShowGridNow();
    }

    private void ShowGridNow()
    {
        bool on = _gridChosen || _layer == EditLayer.Events;
        _map.ShowGrid = on;
        if (_gridButton != null) _gridButton.IsChecked = on;
    }

    // the top bar's words (the logo's, Floor plan, Database, Test here) hidden in a narrow window: their icons stay, their tips say them
    private readonly List<Control> _compactLabels = new();
    private bool? _compact;

    private void Compact(bool on)
    {
        if (_compact == on) return;
        _compact = on;
        foreach (var c in _compactLabels.Where(c => c != null))
            foreach (var t in c.GetLogicalDescendants().OfType<TextBlock>()) t.IsVisible = !on;
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        if (_storyDraft != null) return;
        if (!TourShown && e.Key == Key.F1 && e.KeyModifiers.AsCtrl() == KeyModifiers.Control)
        {
            OpenGuide();
            e.Handled = true;
            return;
        }
        if (!TourShown && e.Key == Key.K && e.KeyModifiers.AsCtrl() == KeyModifiers.Control)
        {
            OpenFindTool();
            e.Handled = true;
            return;
        }
        if(_overview!=null || _storyView != null || _campaignView != null)
        {
            if (_campaignView != null && e.Key == Key.F7) { CampaignAction = EnterMapEvents(); e.Handled = true; }
            else if (_campaignView != null && !Typing(e.Source) && e.KeyModifiers.AsCtrl() == KeyModifiers.Control && e.Key is Key.Z or Key.Y)
            {
                CampaignAction = CampaignHistory(e.Key == Key.Z);
                e.Handled = true;
            }
            else if (e.Key==Key.Escape && _cancelStoryGesture!=null)
            {
                _cancelStoryGesture();
                e.Handled=true;
            }
            else if(e.Key==Key.Escape && _overview?.CancelMove()==true)e.Handled=true;
            else if(e.Key==Key.Escape)ShowEditor();
            else if(_overview!=null && !Typing(e.Source) && e.KeyModifiers==KeyModifiers.None && _overview.DirectKey(e.Key))e.Handled=true;
            else if(_overview!=null && !Typing(e.Source) && e.KeyModifiers.AsCtrl()==KeyModifiers.Control && e.Key is Key.Z or Key.Y)
            {_overview.Pending=_overview.History(e.Key==Key.Z);e.Handled=true;}
            else if(e.Key==Key.S && e.KeyModifiers.AsCtrl()==KeyModifiers.Control){_=SaveAsk();e.Handled=true;}
            return;
        }
        if(e.Key==Key.Tab && e.KeyModifiers==KeyModifiers.None && !TourShown && Shapes?.Studio!=true && !Typing(e.Source) && !_painting)
        { SetMapFocus(!_mapFocus);e.Handled=true;return; }
        if ((GeneratorsOpen || PaintingOnMap) && !TourShown && Shapes?.Studio != true && !Typing(e.Source))
        {
            if (WorkspaceKey(e)) { e.Handled = true; return; }
        }
        if(GeneratorsOpen && Shapes==null)
        {
            if (e.Key == Key.Escape) { HideGenerators(); e.Handled = true; }
            else if (e.Key == Key.S && e.KeyModifiers.AsCtrl() == KeyModifiers.Control) { _ = SaveAsk(); e.Handled = true; }
            else if (e.Key == Key.T && e.KeyModifiers == KeyModifiers.None && !Typing(e.Source)) { SwitchWorkspace(1); e.Handled = true; }
            return;
        }
        if(PaintingOnMap) { PaintKey(e); return; }
        if(Shapes?.Studio==true)
        {
            if(e.Key==Key.Escape) { _=LeaveTerrain(); e.Handled=true; }
            return;
        }
        // the guided tour: its own keys only
        if (TourShown)
        {
            if (e.Key == Key.Escape) EndTour();
            else if (e.Key is Key.Enter or Key.Right or Key.Space) NextTourStep();
            e.Handled = true;
            return;
        }
        if (e.Key == Key.F1 && e.KeyModifiers.AsCtrl() == KeyModifiers.None) { ShowKeys(); e.Handled = true; return; }
        // a field, a list, a number being used: its keys are its own (only the save and the window's keys go on)
        if (Typing(e.Source))
        {
            if (e.KeyModifiers.AsCtrl() == KeyModifiers.Control && e.Key == Key.S) { _ = SaveAsk(); e.Handled = true; }
            return;
        }
        if (e.Key is Key.LeftAlt or Key.RightAlt) { _alt = true; UpdateCursor(); e.Handled = true; return; }
        if (e.Key == Key.Space && e.KeyModifiers.AsCtrl() == KeyModifiers.None)
        {
            // Space held: the left button moves the view
            _space = true;
            _map.PanKey = true;
            UpdateCursor();
            e.Handled = true;
            return;
        }
        if (e.Key is Key.Left or Key.Right or Key.Up or Key.Down && e.KeyModifiers.AsCtrl() is KeyModifiers.None or KeyModifiers.Shift)
        {
            bool shift = e.KeyModifiers.AsCtrl() == KeyModifiers.Shift;
            // a room's one piece: its own keys (Shift: a stretchable piece's size)
            if (InRoomObjects && _selItems.Count <= 1 && _selEvents.Count == 0 && _selTiles == null && RoomKey(e.Key, shift)) { e.Handled = true; return; }
            if (HasSelection)
            {
                int n = shift ? 4 : 1;
                if (InRoomObjects && _selEvents.Count > 0) n *= 2;   // (a room's events go by 16 pixels)
                int dx = e.Key == Key.Left ? -n : e.Key == Key.Right ? n : 0, dy = e.Key == Key.Up ? -n : e.Key == Key.Down ? n : 0;
                _ = MoveSelection(dx, dy);
                e.Handled = true;
            }
            return;
        }
        if (e.Key == Key.Left && e.KeyModifiers.AsCtrl() == KeyModifiers.Alt && !_painting) { _ = TravelBack(); e.Handled = true; return; }
        if (e.KeyModifiers.AsCtrl() == KeyModifiers.None && !_painting)
        {
            if (e.Key == Key.Escape && _browser.IsVisible) { CloseBrowser(); e.Handled = true; return; }
            if (e.Key == Key.Escape && PlanOn) { ClosePlan(); e.Handled = true; return; }
            if (e.Key == Key.Escape)
            {
                bool cancelPlacement = EventsOn || ActiveGroup != null || _doorBrush || _placing != null || _templateBrush != null || InRoomObjects && _brushPiece != null;
                _placing = null; _templateBrush = null;
                if (cancelPlacement) { _brushPiece = null; SetTool(PaintTool.Select); _state.Text = "Placement cancelled."; }
                ClearSelection(); ShowGuides(); UpdateGhost(); UpdateHint(); e.Handled = true; return;
            }
            if (TerrainTools && e.Key == Key.T && (InRoomObjects || CanPaint && !EventsOn)) { SwitchWorkspace(1); e.Handled = true; return; }
            if (TerrainTools && e.Key == Key.J && InRoomObjects && !EventsOn) { _ = CaptureGroup(); e.Handled = true; return; }
            if (TerrainTools && e.Key == Key.J && CanPaint && !EventsOn) { _ = BuildBrush(); e.Handled = true; return; }
            if (e.Key == Key.F8) { _ = EditDatabase(); e.Handled = true; }
            else if (e.Key == Key.F9) { _ = TestPlay(); e.Handled = true; }
            else if (e.Key == Key.F5) { SetLayer(EditLayer.Lower); e.Handled = true; }
            else if (e.Key == Key.F6) { SetLayer(EditLayer.Upper); e.Handled = true; }
            else if (e.Key == Key.F7) { ChooseMapLayer(EditLayer.Events); e.Handled = true; }
            else if (e.Key == Key.F4) { ToggleInspector(); e.Handled = true; }
            else if (e.Key == Key.Enter && HasSelection) { OpenChosen(); e.Handled = true; }
            else if (e.Key is Key.Delete or Key.Back) { DeleteChosen(); e.Handled = true; }
            else if (e.Key is Key.V or Key.S or Key.A) { InspectMode(); e.Handled = true; }
            else if (e.Key is Key.B or Key.P) { SetTool(PaintTool.Pencil); e.Handled = true; }
            else if (e.Key == Key.R) { SetTool(PaintTool.Rectangle); e.Handled = true; }
            else if (e.Key == Key.O) { SetTool(PaintTool.Ellipse); e.Handled = true; }
            else if (e.Key == Key.G) { SetTool(PaintTool.Fill); e.Handled = true; }
            else if (e.Key == Key.E) { SetTool(PaintTool.Eraser); e.Handled = true; }
            else if (e.Key == Key.I) { SetTool(PaintTool.Pick); e.Handled = true; }
            else if (e.Key is Key.X or Key.Y && CanPaint && !EventsOn && !InRoomObjects) { _ = MirrorStamp(e.Key == Key.Y); e.Handled = true; }
            else if (e.Key == Key.F) { FitMap(); e.Handled = true; }
            else if (e.Key == Key.C && InRoomObjects) { SetCollisionView(!_viewCollision); e.Handled = true; }
            else if (e.Key == Key.C && OpenPaints) { SetTypesView(!_typesView); e.Handled = true; }
            else if (e.Key == Key.L && InRoomObjects) { SetLevelsView(!_viewLevels); e.Handled = true; }
            else if (e.Key == Key.K) { SetLinksView(!_linksView); e.Handled = true; }
            else if (e.Key == Key.N && OpenPaints) { SetBesideView(!_showBeside); e.Handled = true; }
            else if (e.Key == Key.H) { ShowMarks(!_showMarksInTiles); e.Handled = true; }
            else if(e.Key>=Key.D1&&e.Key<=Key.D9){ChooseNumberedLayer((int)e.Key-(int)Key.D1+1);e.Handled=true;}
            else if(e.Key>=Key.NumPad1&&e.Key<=Key.NumPad9){ChooseNumberedLayer((int)e.Key-(int)Key.NumPad1+1);e.Handled=true;}
            else if (e.Key == Key.M) { OpenInspector(SideTab.Map, true); e.Handled = true; }
            else if (e.Key is Key.OemPlus or Key.Add) { StepZoom(1); e.Handled = true; }
            else if (e.Key is Key.OemMinus or Key.Subtract) { StepZoom(-1); e.Handled = true; }
            return;
        }
        if (e.KeyModifiers.AsCtrl() == (KeyModifiers.Control | KeyModifiers.Shift))
        {
            if (e.Key == Key.S) { _ = SaveAsAsk(); e.Handled = true; }
            else if (e.Key == Key.Z) { Redo(); e.Handled = true; }
            return;
        }
        if (e.KeyModifiers.AsCtrl() != KeyModifiers.Control) return;
        if (e.Key is >= Key.D1 and <= Key.D8) { SetZoom(e.Key - Key.D0); e.Handled = true; }
        else if (e.Key == Key.D0) { FitMap(); e.Handled = true; }
        else if (e.Key == Key.G) { SetGrid(!_gridChosen); e.Handled = true; }
        else if (e.Key == Key.Z) { Undo(); e.Handled = true; }
        else if (e.Key == Key.Y) { Redo(); e.Handled = true; }
        else if (e.Key == Key.S) { _ = SaveAsk(); e.Handled = true; }
        else if (e.Key == Key.P) { _ = EditProperties(); e.Handled = true; }
        else if (e.Key == Key.F) { FindOnMaps(); e.Handled = true; }
        else if (e.Key == Key.O) { OpenBrowser(); e.Handled = true; }
        else if (e.Key == Key.Enter && _selEvents.Count == 1 && LeadsTo(_selEvents[0]) != null) { Travel(_selEvents[0]); e.Handled = true; }
        else if (e.Key == Key.M) { _ = EditTexts(); e.Handled = true; }
        else if (e.Key == Key.C) { CopyToClipboard(); e.Handled = true; }
        else if (e.Key == Key.X) { CutToClipboard(); e.Handled = true; }
        else if (e.Key == Key.V) { PasteFromClipboard(_hoverCell ?? PasteHome()); e.Handled = true; }
        else if (e.Key == Key.D) { _ = DuplicateSelection(); e.Handled = true; }
        else if (e.Key == Key.A) { SelectAll(); e.Handled = true; }
        else if (e.Key is Key.Up or Key.Down or Key.Left or Key.Right) { GoNeighbour(e.Key switch { Key.Up => 0, Key.Down => 1, Key.Left => 2, _ => 3 }); e.Handled = true; }
    }

    // where Ctrl+V pastes with the mouse off the map: the view's top left corner
    private PixelPoint PasteHome()
    {
        var p = _mapScroll.TranslatePoint(new Point(40, 40), _map) ?? default;
        double cell = (InRoomObjects ? 8 : 16) * _map.Scale;
        return new PixelPoint(Math.Max(0, (int)(p.X / cell)), Math.Max(0, (int)(p.Y / cell)));
    }

    // ---------------------------------------------------------------- the game's texts

    private GameTexts _texts;
    // the game's texts in each language of the game data read so far (the first: its own); _texts the one edited
    private readonly Dictionary<string, GameTexts> _textsBy = new();

    /// <summary>The game's texts edited in another language of the game data (read the first time): the engine's texts and letters with them.</summary>
    internal async Task<GameTexts> UseLanguage(string lang)
    {
        if (_texts != null && _texts.Language == lang) return _texts;
        await GameEngine.Run(() => { GameEngine.UseLanguage(lang); return 0; });
        if (!_textsBy.TryGetValue(lang, out var t))
        {
            t = new GameTexts(_file);
            await t.Load();
            _textsBy[lang] = t;
        }
        _texts = t;
        return t;
    }
    internal GameTexts TextsModel => _texts;

    private GameSheets _sheets;
    private GameSprites _sprites;
    private LinkModel _link;
    private SpriteSetsModel _sets;
    internal SpriteSetsModel SetsModelShown => _sets;
    internal LinkModel LinkModelShown => _link;
    internal GameSprites SpritesModel => _sprites;
    internal GameSheets Sheets => _sheets;

    /// <summary>The game's database (F9): its graphics sheets; OK keeps the changes (written on Save).</summary>
    public async Task EditDatabase() => await EditDatabase(null, 0);

    /// <summary>The database opened at a category (Texts: at a message).</summary>
    public async Task EditDatabase(string category, int message)
    {
        await Ready;
        if (_file == null) return;
        _sheets ??= await GameSheets.Load();
        _sprites ??= await GameSprites.Load(_data.DataPath);
        _link ??= LinkModel.Load(_file, _sprites.Gloves);
        _sets ??= await SpriteSetsModel.Load();
        var stagedBefore = EventFiles.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var step = Begin("Change the database", new[] { "db", "texts", "props", "tables", "rmall", "book", "world" }, MapNode.None);
        var w = new DatabaseWindow(_sheets, _sprites, _link, _sets, _data.Name);
        w.CanPlaceInventoryChest = CanEditEvents && _openEventWindow == null;
        w.TrapPlacementProblem = s => _openEventWindow != null ? "Close the event editor to place a trap." : SpritePlacementProblem(s.Id, s.Variant);
        var places = SpritePlaces();
        w.UseWhere(t => places.TryGetValue(t, out var l) ? l : new List<SpritePlace>());
        w.UseWorld(DungeonRooms);
        if (_texts != null) w.UseTexts(_texts, UsedBy, UseLanguage);
        // the window's one Undo: the database and the texts as the editor's journal keeps them
        var parts = new[] { "db", "texts", "props", "tables", "rmall", "book", "world" };
        void BindBook() => w.UseBook(_book, (owner, variable, now, set) => NamePick(owner, variable, now, set));
        w.UseJournal(() => parts.Select(Capture).ToArray(), async v =>
        {
            var all = (object[])v;
            for (int i = 0; i < parts.Length; i++)
                if (!Same(parts[i], Capture(parts[i]), all[i])) await Put(parts[i], all[i]);
            BindBook();
        }, (a, b) => Enumerable.Range(0, parts.Length).All(i => Same(parts[i], ((object[])a)[i], ((object[])b)[i])));
        w.UseProps(_props);
        BindBook();
        w.PickInventorySprite = PickItemArtwork;
        w.TryInventoryItem = TryInventoryItem;
        w.TryEnemy = (type, variant, combat) => TryEnemy(type, variant, combat);
        w.EditInventoryCommands = EditItemCommands;
        // the project's name (a game data alone has none: it is not made a project here)
        w.EditCommon = async () => { await EditCommonEvents(w); BindBook(); };
        w.UseProject(() => _project.Name ?? "", _project.IsEmpty || _worldBroken ? null : v => _project.Name = string.IsNullOrWhiteSpace(v) ? _project.Name : v.Trim(), EmptyProject);
        w.UseRooms(_rm, _tables, DungeonRoomIds);
        w.UseTilesets(() => _project.Tilesets ?? new(), TilesetFile, NewTileset, TakeTilesetAgain, SetTilesetType, RenameTileset, RemoveTileset, !_project.IsEmpty && !_worldBroken);
        w.UseResources(id => _project.Maps.Where(m => HasTileset(m, id)).Select(m => m.Name).ToList(), t => _project.Maps.Where(m => m.Music == t).Select(m => m.Name).ToList());
        w.ReceiptPictures = ReceiptPicture;
        w.OriginalData = OriginalDataPath() ?? _data.DataPath;
        try { w.GameCredits = (Triforge.Api.StoryCredits.CaptionsOf(_file.Get("kEnding0_Offs"), _file.Get("kEnding0_Data"), _file.Get("kEnding_MapData")), Triforge.Api.StoryCredits.StaffNotation(_file.Get("kEnding_Credits_Offs"), _file.Get("kEnding_Credits_Text"), _file.Get("kEnding_MapData"))); }
        catch (Exception) { w.GameCredits = default; }   // (a game data without them: no credits page)
        if (category != null) w.ShowCategory(category, message);
        if (TestDatabaseWindow != null) TestDatabaseWindow(w); else await w.ShowDialog(this);
        if (w.PutBackDone != null) await w.PutBackDone;
        // Cancel: whatever the window could not put back, put back from the journal
        if (w.Ok) End(step);
        else
        {
            await Revert(step);
            foreach (string file in EventFiles.Keys.Where(key => !stagedBefore.Contains(key)).ToArray()) EventFiles.Remove(file);
        }
        TilesetsChanged();
        RefreshSpritePreviews();   // the database's current art, colours and size, including Cancel
        // the maps drawn again with the graphics as they are now
        if (w.Ok && step.Before.Count > 0 && _open != null) { foreach (var k in _drawn.Keys.ToList()) if (k != (_open.Kind, _open.Id)) _drawn.Remove(k); }
        ShowTitle();
        UpdateButtons();
        if (w.Ok && w.InventoryChestReward > 0) await ArmInventoryChest(w.InventoryChestReward);
        if (w.Ok && w.TrapPlacement is { } trap) await ArmTrap(trap);
    }

    /// <summary>
    /// Where each sprite type is placed in the game data as it is now: every area's lists (the story's three moments)
    /// and every room's (the database's Where tab, its cards' filter by world).
    /// </summary>
    internal Dictionary<int, List<SpritePlace>> SpritePlaces()
    {
        var found = new Dictionary<int, Dictionary<string, (string World, int Count, SortedSet<int> Steps)>>();
        void Add(int type, string map, string world, int step)
        {
            if (!found.TryGetValue(type, out var d)) found[type] = d = new();
            (string World, int Count, SortedSet<int> Steps) e = d.TryGetValue(map, out var have) ? have : (world, 0, new SortedSet<int>());
            if (step >= 0) e.Steps.Add(step);
            d[map] = (e.World, e.Count + 1, e.Steps);
        }
        if (_ow != null)
            for (int a = 0; a < 0x90; a++)
            {
                string world = a < 0x40 ? "Light World" : a < 0x80 ? "Dark World" : "Special Areas";
                var seen = new HashSet<(int, int, int)>();
                for (int st = 0; st < 3; st++)
                    foreach (var s in _ow.Sprites(a, st))
                    {
                        // a sprite in several moments of the story counted once
                        if (seen.Add((s.X, s.Y, s.Type))) Add(s.Type, MapCatalog.AreaName(a), world, st);
                        else Add2(s.Type, MapCatalog.AreaName(a), st);
                    }
            }
        if (_rm != null)
            for (int r = 0; r < MapCatalog.RoomCount; r++)
                foreach (var s in _rm.Sprites(r))
                    if (!s.IsOverlord && !s.IsKeyDrop) Add(s.Type, MapCatalog.Title(r), "Rooms", -1);
        void Add2(int type, string map, int step) { if (found.TryGetValue(type, out var d) && d.TryGetValue(map, out var e)) e.Steps.Add(step); }
        string[] steps = { "beginning", "middle", "end" };
        return found.ToDictionary(p => p.Key, p => p.Value.Select(m => new SpritePlace(m.Key, m.Value.World, m.Value.Count,
            m.Value.Steps.Count is 0 or 3 ? "" : string.Join(", ", m.Value.Steps.Select(x => steps[x])))).OrderBy(x => x.World).ThenBy(x => x.Map).ToList());
    }

    // a dungeon's rooms by floor (the maps' tree)
    private List<(string, string)> DungeonRooms(string dungeon)
    {
        var d = Maps.FirstOrDefault()?.Children.FirstOrDefault(c => c.Name == "Dungeons")?.Children.FirstOrDefault(c => c.Name == dungeon);
        var l = new List<(string, string)>();
        if (d == null) return l;
        foreach (var f in d.Children)
            if (f.Kind == MapKind.Folder) foreach (var r in f.Children) l.Add((f.Name, r.Name));
            else l.Add(("", f.Name));
        return l;
    }

    // a dungeon's rooms (the database's: its boss, its chests)
    private List<int> DungeonRoomIds(string dungeon)
    {
        var d = Maps.FirstOrDefault()?.Children.FirstOrDefault(c => c.Name == "Dungeons")?.Children.FirstOrDefault(c => c.Name == dungeon);
        var l = new List<int>();
        if (d == null) return l;
        foreach (var f in d.Children)
            if (f.Kind == MapKind.Folder) l.AddRange(f.Children.Where(r => r.Kind == MapKind.Room).Select(r => r.Id));
            else if (f.Kind == MapKind.Room) l.Add(f.Id);
        return l.Distinct().ToList();
    }

    // ---- the self test's hands (--db7c)
    internal List<RmChest> TestDungeonChests(string dungeon) => DungeonRoomIds(dungeon).SelectMany(r => _rm.ChestsOf(r)).ToList();
    internal IReadOnlyList<RmSprite> TestRoomSprites(int room) => _rm.Sprites(room);
    internal List<int> TestEntranceMusic(int dungeon) => Enumerable.Range(0, _tables.Entrances.Count)
        .Where(e => _tables.Entrances.Get(EventTables.E + "palace", e) == dungeon * 2).Select(e => _tables.Entrances.Get(EventTables.E + "musicTrack", e)).ToList();

    /// <summary>The self test's hand: the database window given to it.</summary>
    internal Action<DatabaseWindow> TestDatabaseWindow;

    /// <summary>The game's texts window, at a message; OK keeps the changes (written on Save).</summary>
    public async Task EditTexts(int message = 0)
    {
        if (_texts == null) return;
        await EditDatabase("Texts", message);   // (the texts are the database's now)
    }


    /// <summary>What shows a message: the areas whose signs say it, the rooms whose telepathic tile does.</summary>
    internal string UsedBy(int message)
    {
        var l = new List<string>();
        for (int a = 0; a < Math.Min(0x80, _tables.Signs.Count); a++)
            if (_tables.Signs.Get("kOverworld_SignText", a) == message) l.Add("the signs of " + MapCatalog.AreaName(a));
        for (int r = 0; r < Math.Min(MapCatalog.RoomCount, _tables.Telepathy.Count); r++)
            if (_tables.Telepathy.Get("kDungeonRoomTeleMsg", r) == message) l.Add("the telepathic tile of " + MapCatalog.Title(r));
        foreach (int t in People.SayersOf(message)) l.Add(People.Names.TryGetValue(t, out var who) ? who : $"sprite 0x{t:X2}");
        return string.Join(", ", l.Distinct());
    }

    // ---------------------------------------------------------------- the map's properties

    private MapProperties _props;
    internal MapProperties PropsModel => _props;

    // ---------------------------------------------------------------- the event layer

    /// <summary>
    /// The old event layer, for the self test: on, the arrow and the Edit tab (the mouse chooses the map's events);
    /// off, the Place tab and the pencil (the arrow in a room: its pieces).
    /// </summary>
    public void SetEventMode(bool on)
    {
        SetLayer(on ? EditLayer.Events : EditLayer.Lower);
        ShowTab(on ? SideTab.Edit : SideTab.Place);
    }

    /// <summary>The map's marks, the panel of the tab shown and the hint, after the events or the tool changed.</summary>
    private void RefreshView()
    {
        ResolveSelection();
        ShowMarkers();
        SetRoomGrid();
        if (_tab == SideTab.Edit) BuildEditPanel();
        if (_tab == SideTab.Map) BuildMapPanel();
        UpdateHint();
        UpdateButtons();
    }

    private async Task LoadEvents(MapNode n)
    {
        var (events, ways) = n.Kind == MapKind.Field ? (FieldMarks(n.Id), new List<(string, int)>()) : await GameEngine.Run(() => n.Kind == MapKind.Area
            ? (Events.OfArea(n.Id, MapCatalog.Title, _ow, _spriteStep, _tables), new List<(string, int)>())
            : (Events.OfRoom(n.Id, MapCatalog.Title, _rm, _ro.Has(n.Id) ? _ro.Get(n.Id) : null, _tables), Events.WaysOf(n.Id, MapCatalog.Title)));
        if (_open != n) return;
        if (n.Kind == MapKind.Area && n.Id < 0x80 && _sprites == null) { _sprites = await GameSprites.Load(_data.DataPath); if (_open != n) return; }   // (the gravestones, the flute's marks: the database's)
        if (n.Kind == MapKind.Area && _gameOverlays == null) { _gameOverlays = await GameEngine.GameEventOverlays(); if (_open != n) return; }   // (an entrance opened by its area's event)
        _events = events.Concat(n.Kind == MapKind.Room ? RoomStartMark(n.Id) : Enumerable.Empty<MapEvent>()).Concat(ScriptEvents()).Concat(WorldMarks(n)).ToList();
        _events.AddRange(GateMarks(n, _events));
        _ways.Children.Clear();
        foreach (var (text, room) in ways)
        {
            var b = new Button { Content = text, Margin = new Thickness(0, 0, 6, 6), FontSize = 12.5 };
            b.Click += (_, _) => { if (Find(Maps, MapKind.Room, room) is { } node) Select(node); };
            _ways.Children.Add(b);
        }
        RefreshView();
        // followed from another map: the place Link arrives at in view, marked
        if (EventsOn) BuildPalette();
        if (_cameFrom is { } from)
        {
            _cameFrom = null;
            var here = _events.FirstOrDefault(e => e.ToKind == from.ToKind && e.To == from.To && from.To >= 0)
                ?? (n.Kind == MapKind.Room ? _events.FirstOrDefault(e => e.Kind == EventKind.Start) : null);
            if (here != null)
            {
                _map.MarkedCell = new PixelPoint(here.X, here.Y);
                Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                {
                    double z = _map.Scale * 16, vw = _mapScroll.Viewport.Width, vh = _mapScroll.Viewport.Height;
                    _mapScroll.Offset = new Vector(Math.Max(0, here.X * z + 18 - vw / 2), Math.Max(0, here.Y * z + 18 - vh / 2));
                    ShowEventsAt(new PixelPoint(here.X, here.Y));
                }, Avalonia.Threading.DispatcherPriority.Background);
            }
        }
    }

    // "12 entrances, 3 ways out, 40 sprites..." for the map open
    private string Summary()
    {
        if (_events.Count == 0) return "No events on this map";
        static string One(string many) => many switch { "Ways out" => "way out", "Link comes in" => "link comes in", _ => many.TrimEnd('s').ToLowerInvariant() };
        return string.Join(" \u00B7 ", _events.GroupBy(e => e.Kind).OrderBy(g => g.Key)
            .Select(g => g.Key == EventKind.Start ? $"Link comes in ({g.Count()})" : g.Count() == 1 ? $"1 {One(kEventLook[g.Key].Name)}" : $"{g.Count()} {kEventLook[g.Key].Name.ToLowerInvariant()}"));
    }

    private void ShowEventsAt(PixelPoint? c) => UpdateHint();

    private void GoTo(PixelPoint c)
    {
        GoToEvent(_events.FirstOrDefault(e => e.X == c.X && e.Y == c.Y && e.Leads));
    }

    private void GoToEvent(MapEvent ev)
    {
        if (ev == null || Find(Maps, ev.ToKind, ev.To) is not { } node) return;
        _cameFrom = ev with { To = _open?.Id ?? -1, ToKind = _open?.Kind ?? MapKind.Folder };
        Select(node);
    }

    private static MapNode Find(IEnumerable<MapNode> nodes, MapKind kind, int id)
    {
        foreach (var n in nodes)
        {
            if (n.Kind == kind && n.Id == id) return n;
            if (Find(n.Children, kind, id) is { } f) return f;
        }
        return null;
    }

    // ---- the self test's hands
    internal IReadOnlyList<MapEvent> OpenEvents => _events;
    internal MapNode OpenNode => _open;
    internal string DataPath => _data.DataPath;
    internal void TestGoTo(PixelPoint c) => GoTo(c);
    internal PixelGrid MapGrid => _map;
    internal int SectionCount => _sections.Count;
    internal int ObjectCount => _objectSpots.Count;
    internal int[,] OpenTiles => _open != null && _work.TryGetValue(OpenKey, out var t) ? t : null;
    internal MapPicture OpenPicture => _openPicture;
}
