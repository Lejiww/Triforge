using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The one palette (the Place tab), I Wanna Maker's way: everything that can go on the map open in one list, as
/// pictures, in families that fold - the scenery's objects (whole, as the game's maps have them), the tiles, the doors
/// and ways, the characters (each sprite as the game draws it), the secrets, the events with commands; a room's pieces,
/// doors, chests, pots, blocks and torches. A search box over it; the things used last on top. A click: the thing is
/// the brush (the pencil); on the map a click puts it. No modes: the arrow (Choose &amp; move) chooses what is on the
/// map - an event, a room's piece - and the Edit tab shows it.
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>A thing put by a click (not tiles): what it is and its value (a sprite's type, a secret's code...).</summary>
    public enum PlaceKind { Sprite, Secret, Entrance, Hole, WayOut, Script, Chest, Pot, Block, Torch, Grave, Whirlpool, Flute, RewardChest, InventoryChest, DungeonTrap, WallDoor, RoomPiece, Prefab }

    public sealed record PlaceBrush(PlaceKind Kind, int Value, string Name)
    {
        internal RoomPiece Piece { get; init; }
    }

    private PlaceBrush _placing;
    private readonly StackPanel _editHost = new() { Spacing = 6, Margin = new Thickness(10, 10, 10, 12) };
    private readonly TextBox _search = new() { Classes = { "search" }, Watermark = "Find tiles and objects...", Margin = new Thickness(10, 3, 10, 3) };
    private readonly HashSet<string> _closedFamilies = new() { "Bosses", "Traps", "Things", "Secrets" };
    private readonly List<Recent> _recent = new();
    private (MapKind, int)? _paletteFor;
    private char _routed;   // what the mouse pressed acts on until it is released: 'e' events, 'r' a room's things, 't' tiles, 'p' putting

    /// <summary>A thing used lately (the palette's first family): its name, its picture, how it is chosen again.</summary>
    private sealed record Recent(string Key, string Name, bool Room, Func<Control> Picture, Action Choose);

    private static readonly Dictionary<int, ActorKind> s_spriteKinds = new();

    // ---------------------------------------------------------------- the palette

    /// <summary>The Place tab: the palette of the map open, the search applied.</summary>
    private void BuildPalette()
    {
        if(StampWorkshopActive)_stampBottom=TilesBelow;
        bool stamp=StampAssetPalette;
        _stampToolRow.Children.Clear();
        _paletteHost.Orientation=stamp?Orientation.Horizontal:Orientation.Vertical;
        try { BuildPaletteCore(); }
        finally { FinishStampPalette(stamp); }
    }
    private void BuildPaletteCore()
    {
        bool sameMap = _open != null && _paletteFor == (_open.Kind, _open.Id);
        var offset = _paletteScroll.Offset;
        _paletteHost.Children.Clear();
        _doorThumbnails.Clear();
        _eventRows.Clear();
        _sections.Clear();
        _objectButtons.Clear();
        _objectSpots.Clear();
        _pinnedEvents.Child = null;
        _pinnedEvents.IsVisible = false;
        if (_open == null || _openPicture == null) { ShowTilesetTabs(false); return; }
        _paletteFor = (_open.Kind, _open.Id);
        string find = _search.Text?.Trim() ?? "";
        bool room = InRoomObjects;
        bool area = OpenPaints, field = _open.Kind == MapKind.Field;

        bool events = _layer == EditLayer.Events;
        ShowTilesetTabs(area && !events);
        string tab = area && !events ? PaletteTab : LookTab;
        if (area && !events) { StampOption(MirrorControls()); StampOption(AuthoringStyleControl()); }
        if (room && !events) AddDoorPalette(find);
        if (room && CanEditEvents && find.Length == 0 && (!events || _eventCatalog && !_trapCatalog)) _paletteHost.Children.Add(DungeonKit());
        _search.Watermark = events && !_eventCatalog ? "Find an event on this map…" : room && !events ? "Find room pieces, doors, stairs…" : "Find tiles and objects…";
        if (events)
        {
            var header = EventPaletteHeader();
            if (_compactPalette) _paletteHost.Children.Insert(0, header);
            else
            {
                _pinnedEvents.Child = header;
                _pinnedEvents.IsVisible = true;
            }
            if (_trapCatalog)
            {
                _search.Watermark = "Find a trap…";
                _paletteHost.Children.Add(Muted("Drag a trap onto an empty tile, or select it and click the map."));
                var traps = new WrapPanel { ItemSpacing = 4, LineSpacing = 4, Margin = new Thickness(5, 0) };
                if (room && CanEditEvents) AddDungeonTraps(traps, find);
                foreach (var trap in SpriteFamilyTiles([ActorKind.Hazard], "Traps", find, labeled: true)) traps.Children.Add(trap);
                _paletteHost.Children.Add(traps.Children.Count > 0 ? traps : Muted("No traps match your search."));
                _paletteScroll.Offset = sameMap ? offset : default;
                return;
            }
            if (!_eventCatalog)
            {
                BuildMapEventBrowser(find);
                _paletteScroll.Offset = sameMap ? offset : default;
                return;
            }
        }
        if (TerrainTools && !events && (area || room) && find.Length == 0)
        {
            if (room) _paletteHost.Children.Add(ShapeButton());
            if(room)
            {
                var furnish=new Button {Content="Room presets & furniture…",HorizontalAlignment=HorizontalAlignment.Stretch,
                    HorizontalContentAlignment=HorizontalAlignment.Center,Margin=new Thickness(4,0,4,4)};
                ToolTip.SetTip(furnish,"Choose a furniture layout, pillared hall, walled chamber, or pot cluster.");
                furnish.Click+=(_,_)=>_ = ShapePaint("Furnish room");
                _paletteHost.Children.Add(furnish);
                if(HasHomeLinks(_open.Id))_paletteHost.Children.Add(HomeNavigation(_open.Id));
            }
        }
        if (TerrainTools && area && !events) StampOption(BrushControls());
        if (room && !events && find.Length == 0)
        {
            var connect = new Button { Content = "Connect puzzle objects…", Name = "ConnectRoomObjects",
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(4,0,4,4) };
            connect.Click += (_,_) =>
            {
                if (InRoomObjects) ConnectFromRoom(_open, PinForItem(_open.Id,_ro.Get(_open.Id),_chosenItem));
            };
            _paletteHost.Children.Add(connect);
        }
        if (TerrainTools && room && !events) StampOption(RoomBrushControls());
        // the things used lately (this layer's, this kind of map's)
        var recent = _recent.Where(r => r.Room == room && (r.Key.StartsWith("o:") || r.Key.StartsWith("p:")) != events && Matches(r.Name, find)).Take(5).ToList();
        if (recent.Count > 0 && (find.Length > 0 || !tab.StartsWith("set:") && tab != RecentTab))
            AddFamily("Recently used", Color.Parse("#999999"), recent.Select(r => (Control)Tile(r.Picture(), r.Name, r.Choose, r.Key == CurrentKey)).ToList());

        if (!events && field && _project.Map(_open.Id) is { } fm && (find.Length == 0 || StampAssetPalette))
        {
            if (tab.StartsWith("area:")) AddTilesFrom(fm);
        }
        if (area && _layer == EditLayer.Upper && find.Length == 0)
        {
            // the upper layer: drawn over Link; its passage (RPG Maker's star) for the tiles chosen
            var pass = new Button { Content = "★ / ■  Passage of the tiles chosen", HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(8, 2, 8, 6) };
            pass.Click += (_, _) => ToggleUpperSolid();
            ToolTip.SetTip(pass, "In the upper layer Link passes under a tile (★: a tree top, a roof) unless it is made to stop him (■). The map marks those in red.");
            _paletteHost.Children.Add(new TextBlock { Text = "Drawn over Link. Right-drag over the map to pick several upper tiles.", TextWrapping = TextWrapping.Wrap, Foreground = Ui.Muted, FontSize = 12, Margin = new Thickness(10, 2, 10, 4) });
            _paletteHost.Children.Add(pass);
        }
        if (area && !events)
        {
            // one tileset (RPG Maker's tabs of a chipset); a word looked for: in all of them
            if (find.Length == 0 && tab.StartsWith("set:")) { AddSetPart(int.Parse(tab[4..])); ShowLayerButtons(); _paletteScroll.Offset = sameMap ? offset : default; return; }
            if (find.Length == 0 && tab == RecentTab) { AddRecentTiles(); ShowLayerButtons(); return; }
            // the game's: my objects, the game's objects whole, then every single tile by what the game does with it
            foreach (var sec in _openPicture.Sections.Where(x => !VanillaOnly && x.Set > 0 && find.Length > 0))
                if (Matches("Tiles · " + sec.Name, find))
                    AddChipPart(sec.Name, sec.Tiles.ToArray());
            var source = PaletteSource();
            if (source == null) { _paletteHost.Children.Add(Muted($"Drawing the tiles of {MapCatalog.AreaName(TilesFrom)}...")); return; }
            var mine = MyObjects(find, source);
            if (mine.Count > 0) AddFamily("My objects", Color.Parse("#f2c17d"), mine);
            foreach (var part in Chipset.Objects(source.Objects.Where(o => AllowedBrush(o.Stamp)).ToList(), Palette.ObjectKinds))
            {
                if (!Matches(part.Name, find) && !part.Objects.Any(o => Matches(ObjectName(o.Object), find))) continue;
                int section = AddChipPart(part.Name, part.Cells);
                foreach (var (o, x, y) in part.Objects)
                    _objectSpots.Add((section, new PixelRect(x, y, o.Stamp.GetLength(1), o.Stamp.GetLength(0)), o));
            }
            foreach (var sec in source.Sections.Where(x => x.Set == 0))
                if (Matches("Tiles · " + sec.Name, find))
                    AddChipPart("Tiles · " + sec.Name, sec.Tiles.ToArray());
        }
        else if (area)
        {
            var ways = new List<Control>();
            void Way(PlaceKind k, (string, bool) icon, Color c, string name) { if (Matches(name, find)) ways.Add(PlaceTile(new PlaceBrush(k, 0, name), () => Ui.Badge(icon, c, 38))); }
            Way(PlaceKind.Entrance, Ui.Door, Ui.KindEntrance, "Entrance (a door, a cave, stairs)");
            Way(PlaceKind.Hole, Ui.Hole, Ui.KindHole, "Hole (Link falls into a room)");
            Way(PlaceKind.WayOut, Ui.WayOut, Ui.KindExit, "Way out of a room (where Link comes out)");
            if (!field) AddFamily("Doors & ways", Ui.KindEntrance, ways);
            if (field || _open.Id < 0x90) AddSpriteFamilies(find);
            if (field || _open.Id < 0x80) AddSecrets(SecretCodesHere, Events.SecretName, "under a bush, a rock...", find);
            if (!field && _open.Id < 0x80)
            {
                // the world's ways: a gravestone, a whirlpool, the flute's places moved here
                var world = new List<Control>();
                void World(PlaceKind k, int v, (string, bool) icon, string name) { if (Matches(name, find)) world.Add(PlaceTile(new PlaceBrush(k, v, name), () => Ui.Badge(icon, Color.Parse("#7fc4f0"), 38))); }
                World(PlaceKind.Grave, 0, Ui.Grave, "Gravestone (Link moves it: pushed, dashed into...)");
                World(PlaceKind.Whirlpool, 0, Ui.Bird, "Whirlpool (Link swims in, comes out where it leads)");
                for (int i = 0; i < 8; i++) World(PlaceKind.Flute, i, Ui.Bird, $"Flute spot {i + 1}: moved here");
                AddFamily("World", Color.Parse("#7fc4f0"), world);
            }
        }
        else if (room && !events)
        {
            // the lower layer of a room: its layer 1 or its layer 2 (the upper one is its layer 3, on top)
            if (_layer == EditLayer.Lower && find.Length == 0)
            {
                var seg = new StackPanel { Name = "RoomLayers", Orientation = Orientation.Horizontal, Spacing = 3, Margin = new Thickness(8, 2, 8, 6) };
                foreach (var (l, text, tip) in new[] { (0, "Floor & walls", "The room's layer 1: its floor and walls"), (1, "Layer 2", "The room's layer 2: " + LayerTip(1).Replace("Layer 2 · ", "")) })
                {
                    var b = new ToggleButton { Content = text, Classes = { "pill" }, IsChecked = _roomLowerLayer == l, FontSize = 12 };
                    ToolTip.SetTip(b, tip);
                    b.Click += (_, _) => SetRoomLowerLayer(l);
                    seg.Children.Add(b);
                }
                _paletteHost.Children.Add(seg);
            }
            if (_pieces.Count == 0) _paletteHost.Children.Add(Muted("Drawing the game's pieces in this room's look..."));
            // the pieces of this room's style (the game's rooms with its graphics use them), by heading; then the others
            foreach (var kind in RoomLook.Kinds)
            {
                var list = _pieces.Where(p => p.Here && p.Kind == kind && !DoorPiece(p)).ToList();
                if (list.Count == 0) continue;
                bool all = Matches(kind, find);
                AddFamily(kind, Color.Parse("#c98a5a"), list.Where(p => all || PieceMatches(p, find)).Select(p => (Control)PieceButton(p)).ToList());
            }
            AddFamily(kOtherStyles, Color.Parse("#8a7a6a"), _pieces.Where(p => !p.Here && !DoorPiece(p) && PieceMatches(p, find)).Select(p => (Control)PieceButton(p)).ToList(), closedFirst: true);
            var shape = _ro.Get(_open.Id);
            bool extraRoom = _ro.IsExtra(_open.Id);
            var things = new List<Control>();
            void Thing(PlaceKind k, (string, bool) icon, Color c, string name, bool can)
            {
                if (!Matches(name, find)) return;
                var t = PlaceTile(new PlaceBrush(k, 0, name), () => Ui.Badge(icon, c, 38));
                t.IsEnabled = can;
                things.Add(t);
            }
            Thing(PlaceKind.Chest, Ui.Chest, Ui.KindThing, "Chest (five rupees in it: double click it to change)", true);
            Thing(PlaceKind.Pot, Ui.Pot, Ui.KindThing, "Pot (nothing in it: double click it to change)", true);
            Thing(PlaceKind.Block, Ui.Block, Ui.KindThing, extraRoom ? "Pushable block" : $"Pushable block ({_ro.FreeBlocks} free in the game)", RoomPropAvailable(shape, torch: false));
            Thing(PlaceKind.Torch, Ui.Torch, Ui.KindThing, extraRoom ? "Torch" : $"Torch ({_ro.FreeTorches} free in the game)", RoomPropAvailable(shape, torch: true));
            AddFamily("Room props", Ui.KindThing, things);
        }
        else if (room)
        {
            AddSpriteFamilies(find);
            if (CanEditEvents) AddSecrets(RoomEvents.PotCodes.Where(c => c != 0), RoomEvents.PotName, "in a pot", find);
        }
        if (events && CanEditEvents && Matches("Event with commands (talk, touch, a cutscene...)", find))
            AddFamily("Story events", Ui.KindEvent, new List<Control> { PlaceTile(new PlaceBrush(PlaceKind.Script, 0, "Event with commands (talk, touch, a cutscene...)"), () => Ui.Badge(Ui.Talk, Ui.KindEvent, 38)) });
        if (_paletteDim != null) _paletteDim.Opacity = 1;
        ShowLayerButtons();

        if (_paletteHost.Children.Count == (events && _compactPalette ? 1 : 0) && find.Length > 0) _paletteHost.Children.Add(Muted($"Nothing called \"{find}\" here."));
        _paletteScroll.Offset = sameMap ? offset : default;
    }

    // the things to hide, as the palette's tiles
    private void AddSecrets(IEnumerable<int> codes, Func<int, string> nameOf, string where, string find)
    {
        var tiles = new List<Control>();
        foreach (int code in Once(codes, nameOf))
        {
            string name = $"{nameOf(code)} ({where})";
            if (Matches(name, find)) tiles.Add(PlaceTile(new PlaceBrush(PlaceKind.Secret, code, name), () => SecretPicture(code)));
        }
        AddFamily("Secrets", Ui.KindSecret, tiles);
    }

    private static bool Matches(string name, string find) => find.Length == 0 || name.Contains(find, StringComparison.OrdinalIgnoreCase);

    private const string kOtherStyles = "Other styles' pieces";

    // a piece found by simple words: each word in its name, heading or words ("wall corner", "stairs down", "chest")
    private static bool PieceMatches(RoomPiece p, string find)
    {
        if (find.Length == 0) return true;
        string all = p.Name + " " + p.Kind + " " + p.Words;
        return find.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(w => all.Contains(w, StringComparison.OrdinalIgnoreCase)
            || w.Length > 3 && w.EndsWith('s') && all.Contains(w[..^1], StringComparison.OrdinalIgnoreCase));
    }

    private static Color KindColor(string kind) => kind switch
    {
        _ when kind.Contains("Tree") || kind.Contains("Bush") => Ui.KindDecor,
        _ when kind.Contains("Water") || kind.Contains("Ledge") => Ui.KindGround,
        _ => Ui.KindBuilding,
    };

    private static string ObjectName(MapObject o) => $"{o.Kind} · {o.Stamp.GetLength(1)} × {o.Stamp.GetLength(0)} tiles · {o.Count} in the game's maps";

    // a family: its head (a click folds it) and its things, five to a row
    private void AddFamily(string name, Color color, List<Control> items, bool closedFirst = false)
    {
        if (items.Count == 0) return;
        // (a family closed at first: opened, it says so with a "+" of its name, as the tiles)
        bool closed = (closedFirst ? !_closedFamilies.Contains("+" + name) : _closedFamilies.Contains(name)) && (_search.Text ?? "").Trim().Length == 0;
        var wrap = new WrapPanel { Margin = new Thickness(8, 0, 2, 4), IsVisible = !closed };
        foreach (var i in items) wrap.Children.Add(i);
        _paletteHost.Children.Add(FamilyCard(name, color, items.Count, wrap, closed, tiles: closedFirst));
    }

    // the tiles of a heading: the game's tiles, a click or a drag a block of them
    private void AddTileFamily(string name, List<int> ids, List<uint[]> pictures)
    {
        bool closed = !_closedFamilies.Contains("+" + name) && (_search.Text ?? "").Trim().Length == 0;   // the tiles: closed unless opened
        var grid = new PixelGrid { Zoom = 2, HorizontalAlignment = HorizontalAlignment.Left, Bitmap = Bitmaps.From(Bitmaps.Sheet(pictures, PaletteColumns)) };
        int index = _sections.Count;
        _sections.Add((grid, ids));
        grid.CellPressed += (c, _) => { _paletteDrag = true; _paletteStart = c; ChooseTiles(index, new PixelRect(c, new PixelSize(1, 1))); };
        grid.CellDragged += c => { if (_paletteDrag) ChooseTiles(index, Span(_paletteStart, c)); };
        grid.CellReleased += _ => _paletteDrag = false;
        var holder = new Border { CornerRadius = new CornerRadius(8), ClipToBounds = true, HorizontalAlignment = HorizontalAlignment.Left, Child = grid, Margin = new Thickness(8, 0, 8, 8), IsVisible = !closed };
        _paletteHost.Children.Add(FamilyCard(name, Ui.KindGround, ids.Count, holder, closed, tiles: true));
    }

    // a part of the chipset (RPG Maker's): its name over it, its tiles eight to a row; a click a tile, a drag a block
    // a cell of the chipset with no tile: a quiet checker of the window's colours (not black)
    private static uint[] EmptyChip()
    {
        static uint Of(IBrush b) => ((SolidColorBrush)b).Color is var c ? 0xff000000u | (uint)c.B << 16 | (uint)c.G << 8 | c.R : 0;
        var (dark, light) = EditorLook.Classic ? (0xff2e1f29u, 0xff382630u) : (Of(Ui.Head), Of(Ui.Island2));
        return Enumerable.Range(0, 256).Select(i => ((i % 16 / 8) ^ (i / 16 / 8)) == 0 ? dark : light).ToArray();
    }

    private int AddChipPart(string name, int[] cells, int columns = PaletteColumns, Control bar = null)
    {
        var ids = cells.Select(t => VanillaOnly && !NativeAuthoringTile(t) ? -1 : t).ToList();
        if (VanillaOnly && ids.All(t => t < 0)) return -1;
        var empty = EmptyChip();
        var pics = ids.Select(t => t >= 0 && _openPicture.TilePictures.TryGetValue(t, out var px) ? px : empty).ToList();
        var grid = new PixelGrid { Zoom = 2, HorizontalAlignment = HorizontalAlignment.Left, Bitmap = Bitmaps.From(Bitmaps.Sheet(pics, columns)) };
        int index = _sections.Count;
        _sections.Add((grid, ids));
        grid.CellPressed += (c, _) => { _paletteDrag = true; _paletteStart = c; ChooseTiles(index, new PixelRect(c, new PixelSize(1, 1))); };
        grid.CellDragged += c => { if (_paletteDrag) ChooseTiles(index, Span(_paletteStart, c)); };
        grid.CellReleased += _ => _paletteDrag = false;
        var header=new TextBlock { Text = name, FontSize = 11, FontWeight = FontWeight.Bold, Foreground = Ui.GoldInk, Margin = new Thickness(0, 6, 0, 0), Padding = new Thickness(8, 1), Background = Ui.Chosen, HorizontalAlignment = HorizontalAlignment.Left, Tag = name };
        var picture=new Border { Background = Ui.MapBack, HorizontalAlignment = HorizontalAlignment.Left, Child = grid };
        if(StampAssetPalette)
        {
            grid.Scale=1.5;
            var scroll=new ScrollViewer{Content=picture,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            _paletteHost.Children.Add(new DockPanel{Tag=name,Width=Math.Max(bar==null?225:300,columns*24+33),LastChildFill=true,Children={Docked(header,Dock.Top),scroll}});
            if(bar!=null){bar.Margin=new Thickness(0,4);((DockPanel)_paletteHost.Children[^1]).Children.Insert(1,Docked(bar,Dock.Top));}
        }
        else
        {
            _paletteHost.Children.Add(header);
            if(bar!=null){bar.Margin=new Thickness(8,4);_paletteHost.Children.Add(bar);}
            // (wider than the panel: scrolled sideways by itself)
            if(columns>PaletteColumns){grid.Scale=1.5;_paletteHost.Children.Add(new ScrollViewer{Content=picture,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled});}
            else _paletteHost.Children.Add(picture);
        }
        return index;
    }

    private Control FamilyCard(string name, Color color, int count, Control body, bool closed, bool tiles = false)
    {
        var arrow = new TextBlock { Text = closed ? "▸" : "▾", Foreground = Ui.Muted, Width = 12, VerticalAlignment = VerticalAlignment.Center };
        var head = new DockPanel { Margin = new Thickness(12, 8, 12, 8), Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand) };
        head.Children.Add(Docked(new TextBlock { Text = count.ToString(), Foreground = Ui.Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center }, Dock.Right));
        head.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8,
            Children =
            {
                arrow,
                new Border { Width = 10, Height = 10, CornerRadius = new CornerRadius(3), Background = new SolidColorBrush(color), VerticalAlignment = VerticalAlignment.Center },
                new TextBlock { Text = name, FontWeight = FontWeight.Bold, FontSize = 13, VerticalAlignment = VerticalAlignment.Center },
            },
        });
        head.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(head).Properties.IsLeftButtonPressed) return;
            body.IsVisible = !body.IsVisible;
            arrow.Text = body.IsVisible ? "▾" : "▸";
            string key = tiles ? "+" + name : name;
            if (tiles == body.IsVisible) _closedFamilies.Add(key); else _closedFamilies.Remove(key);
            e.Handled = true;
        };
        if(StampAssetPalette)
        {
            var scroll=new ScrollViewer{Content=body,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
            scroll.Bind(IsVisibleProperty,body.GetObservable(IsVisibleProperty));
            return new Border{Background=Ui.Bg,CornerRadius=new CornerRadius(8),Width=272,Tag=name,Child=new DockPanel{Children={Docked(head,Dock.Top),scroll}}};
        }
        return new Border { Background = Ui.Bg, CornerRadius = new CornerRadius(12), Child = new StackPanel { Children = { head, body } }, Tag = name };
    }

    // a thing of the palette: its picture on a square, its name under the mouse; honey-framed when it is the brush
    private Button Tile(Control picture, string name, Action choose, bool on)
    {
        picture.HorizontalAlignment = HorizontalAlignment.Center;
        picture.VerticalAlignment = VerticalAlignment.Center;
        var b = new Button { Classes = { "obj" }, Width = 58, Height = 58, Padding = new Thickness(4), Content = picture, HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center };
        if (on) b.Classes.Add("on");
        ToolTip.SetTip(b, name);
        b.Click += (_, _) =>
        {
            foreach (var other in _paletteHost.GetVisualDescendantsOf<Button>().Where(x => x.Classes.Contains("obj"))) other.Classes.Remove("on");
            choose();
            b.Classes.Add("on");
        };
        return b;
    }

    // a picture fitted into the palette's square (never larger than twice the game's pixels)
    private static Image Fitted(IImage source, int w, int h, double box = 46)
    {
        double scale = Math.Min(2.0, Math.Min(box / Math.Max(1, w), box / Math.Max(1, h)));
        var img = new Image { Source = source, Width = w * scale, Height = h * scale, Stretch = Stretch.Fill };
        RenderOptions.SetBitmapInterpolationMode(img, BitmapInterpolationMode.None);
        return img;
    }

    private Button ObjectButton(MapObject o, string own = null)
    {
        int h = o.Stamp.GetLength(0), w = o.Stamp.GetLength(1);
        var pic = new Picture(w * 16, h * 16);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (o.Stamp[y, x] >= 0 && _openPicture.TilePictures.TryGetValue(o.Stamp[y, x], out var px))
                    GameEngine.Blit(pic, px, x * 16, y * 16);
        var bmp = Bitmaps.From(pic);
        string name = own ?? ObjectName(o);
        var stamp = (int[,])o.Stamp.Clone();
        void Again()
        {
            ClearChoice();
            _placing = null;
            SetBrush((int[,])stamp.Clone());
            SetTool(PaintTool.Pencil);
            UpdateBrushHint();
        }
        var b = Tile(Fitted(bmp, pic.Width, pic.Height), name, () =>
        {
            Again();   // (its own tiles: it is not one of the chipset's objects, ChooseObject's)
            Remember(new Recent("o:" + string.Join(",", stamp.Cast<int>()), name, false, () => Fitted(bmp, pic.Width, pic.Height), Again));
        }, false);
        _objectButtons.Add((b, o));
        if (own == null)
        {
            var keep = new MenuItem { Header = "Keep in My objects..." };
            keep.Click += (_, _) => _ = KeepFound(o);
            b.ContextMenu = new ContextMenu { Items = { keep } };
        }
        return b;
    }

    private Button PieceButton(RoomPiece p)
    {
        var pic = new Picture(p.W * 8, p.H * 8);
        for (int i = 0; i < p.Rgba.Length; i++)
        {
            uint c = p.Rgba[i];
            int s = i * 4;
            pic.Bgra[s] = (byte)(c >> 16); pic.Bgra[s + 1] = (byte)(c >> 8); pic.Bgra[s + 2] = (byte)c; pic.Bgra[s + 3] = (byte)(c >> 24);
        }
        var bmp = Bitmaps.From(pic);
        string name = $"{p.Name} · {(p.Family == 1 ? "stretchable" : p.Family == 2 ? "a single piece" : "special")}, used {p.Count} times in the game's rooms";
        if(p.Look!=null)name+=$" · Keeps the art from room {p.SourceRoom:X2}";
        void Choose()
        {
            _brushPiece = p;
            _placing = null;
            _templateBrush = null;
            SetTool(PaintTool.Pencil);
            Remember(new Recent("p:" + p.Name + p.Family + p.Id + p.Sx + p.Sy, name, true, () => Fitted(bmp, pic.Width, pic.Height), Choose));
        }
        var button = Tile(Fitted(bmp, pic.Width, pic.Height), name, Choose, p == _brushPiece && _placing == null);
        var brush = new PlaceBrush(PlaceKind.RoomPiece, p.Id, p.Name) { Piece = p };
        StartPlacementDrag(button, brush);
        return button;
    }

    // a thing put by a click (a door, a sprite, a secret, an event...)
    private Button PlaceTile(PlaceBrush brush, Func<Control> picture, bool labeled = false)
    {
        void Choose()
        {
            if (brush.Kind == PlaceKind.Sprite && SpritePlacementProblem(brush) is { } problem)
            {
                _state.Text = problem;
                return;
            }
            _placing = brush;
            _brushPiece = null;
            _templateBrush = null;
            SetTool(PaintTool.Pencil);
            Remember(new Recent(BrushKey(brush), brush.Name, InRoomObjects, picture, Choose));
            UpdateEventPlacementHint();
        }
        var art = picture();
        var (type, variant) = brush.Kind == PlaceKind.Sprite ? SpriteOfBrush(brush.Value) : (-1, 0);
        bool hidden = type >= 0 && SpritePlacementArt.IsHiddenTrap((SpriteId)type);
        Control face = labeled ? new StackPanel
        {
            Spacing = 2,
            Children = { art, new TextBlock { Text = hidden ? brush.Name + "\nHidden trigger" : brush.Name, FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center } },
        } : art;
        art.HorizontalAlignment = HorizontalAlignment.Center;
        var button = Tile(face, brush.Name, Choose, _placing == brush);
        if (brush.Kind != PlaceKind.Sprite || !EventsOn)
        {
            if (brush.Kind is PlaceKind.Chest or PlaceKind.Pot or PlaceKind.Block or PlaceKind.Torch or PlaceKind.Script
                or PlaceKind.Secret or PlaceKind.Entrance or PlaceKind.Hole or PlaceKind.WayOut)
                StartPlacementDrag(button, brush);
            return button;
        }
        if (labeled)
        {
            button.Name = $"MapTrap_{brush.Value:X}";
            button.Width = 82;
            button.Height = hidden ? 104 : 90;
            button.VerticalContentAlignment = VerticalAlignment.Top;
        }
        var problem = SpritePlacementProblem(type, variant);
        const string placeByTile = "Drag onto the map, or click to select.";
        string tip = type switch
        {
            (int)SpriteId.FourWayShooter => "Hidden trigger that fires when Link swings. " + placeByTile,
            (int)SpriteId.Medusa => InRoomObjects
                ? "Hidden trigger that fires periodically. " + placeByTile
                : "Starts hidden outdoors and appears as a Poe at solid terrain. " + placeByTile,
            (int)SpriteId.AntiFairyCircle => "Spawns four circling Anti Fairies. " + placeByTile,
            _ when !InRoomObjects && HiddenOutdoors(type) => HiddenOutdoorsNote(type).TrimStart() + " " + placeByTile,
            _ => placeByTile,
        };
        ToolTip.SetTip(button, $"{brush.Name} · {problem ?? tip}");
        StartPlacementDrag(button, brush);
        return button;
    }

    private static string BrushKey(PlaceBrush b) => $"{b.Kind}:{b.Value}";
    private string CurrentKey => _placing != null ? BrushKey(_placing) : null;

    private void Remember(Recent r)
    {
        _recent.RemoveAll(x => x.Key == r.Key);
        _recent.Insert(0, r);
        if (_recent.Count > 12) _recent.RemoveAt(_recent.Count - 1);
        UpdateBrushHint();
    }

    // the characters: the game's sprites by what they are, each as the game draws it
    private void AddSpriteFamilies(string find)
    {
        if (s_spriteKinds.Count == 0) return;   // (read once the game is up)
        foreach (var (family, kinds) in new (string, ActorKind[])[]
        {
            ("Enemies", new[] { ActorKind.Enemy }),
            ("People", new[] { ActorKind.Npc }),
            ("Bosses", new[] { ActorKind.Boss }),
            ("Traps", new[] { ActorKind.Hazard }),
            ("Things", new[] { ActorKind.Pickup, ActorKind.Prop, ActorKind.Projectile, ActorKind.Effect, ActorKind.Weapon }),
        })
            AddFamily(family, Ui.KindSprite, SpriteFamilyTiles(kinds, family, find));
    }

    private List<Control> SpriteFamilyTiles(ActorKind[] kinds, string family, string find, bool labeled = false)
    {
        bool all = Matches(family, find);
        var tiles = SpriteChoices.Where(s => s_spriteKinds.TryGetValue(s.Type, out var k) && kinds.Contains(k) && (all || Matches(s.Name, find)))
            .Select(s => (Control)PlaceTile(new PlaceBrush(PlaceKind.Sprite, s.Type, s.Name), () => SpritePictureControl(s.Type), labeled)).ToList();
        foreach (var v in _sprites?.Variants ?? new())
            if (kinds.Contains(v.Kind) && (all || Matches(v.Name, find)))
                tiles.Add(PlaceTile(new PlaceBrush(PlaceKind.Sprite, VariantBrush + v.Variant, v.Name), () => SpritePictureControl(v.Id, v.Variant), labeled));
        return tiles;
    }

    private Control SpritePictureControl(int sprite, int variant = 0)
    {
        var holder = new Panel { Width = 46, Height = 46 };
        if (_spritePreviews.TryGetValue((sprite, variant), out var known) && known != null)
        {
            holder.Children.Add(Fitted(known, known.PixelSize.Width, known.PixelSize.Height));
            return holder;
        }
        holder.Children.Add(Ui.Badge(SpritePlacementArt.IsHiddenTrap((SpriteId)sprite) ? Ui.Star : Ui.Talk, Ui.KindSprite, 30));
        _ = FillSprite(holder, sprite, variant);
        return holder;
    }

    private async Task FillSprite(Panel holder, int sprite, int variant)
    {
        var bmp = await SpritePreview(sprite, variant);
        if (bmp == null) return;
        holder.Children.Clear();
        holder.Children.Add(Fitted(bmp, bmp.PixelSize.Width, bmp.PixelSize.Height));
    }

    // a secret's picture: what it makes (a rupee, a chicken...) as the game draws it, else its sign (one at random too)
    private Control SecretPicture(int code)
    {
        int sprite = code == 4 ? -1 : OverworldPlaces.SecretSprite(code);
        // (those that lie on the ground for a moment and are gone have no picture of their own: the item Link would hold up)
        if ((SpriteId)sprite switch
            {
                SpriteId.GreenRupee => ReceiptId.OneRupee, SpriteId.BlueRupee => ReceiptId.FiveRupees, SpriteId.RedRupee => ReceiptId.TwentyRupees,
                SpriteId.Arrows5 => ReceiptId.Arrow, SpriteId.SmallMagic => ReceiptId.SmallMagic, SpriteId.Bee => ReceiptId.Bee, _ => (ReceiptId?)null,
            } is { } item) return ItemPictureControl((int)item);
        if (sprite >= 0) return SpritePictureControl(sprite);
        var icon = code switch { 0x80 => Ui.Hole, 0x82 => Ui.Warp, 0x84 => Ui.Stairs, 0x86 => Ui.Door, 0x88 => Ui.Switch, _ => Ui.Secret };
        return Ui.Badge(icon, Ui.KindSecret, 38);
    }

    /// <summary>The kinds of the game's sprites (enemy, person, boss...), read once the game is up.</summary>
    private static Task ReadSpriteKinds() => s_spriteKinds.Count > 0 ? Task.CompletedTask : GameEngine.Run(() =>
    {
        for (int t = 0; t < 0xf3; t++)
            try { s_spriteKinds[t] = Game.Sprites[(SpriteId)t].Kind; } catch { }
        return 0;
    });

    /// <summary>The search box: the palette shows what matches.</summary>
    private void SearchChanged() { _paletteScroll.Offset = default; BuildPalette(); }

    // ---------------------------------------------------------------- the Edit tab

    /// <summary>The Edit tab: what is chosen on the map (a room's piece and what it holds, or the events of a place).</summary>
    private void BuildEditPanel()
    {
        if (_typesView && OpenPaints) { TileCard(); return; }
        if (!HasSelection && _chosenEvent == null && _chosenItem == null && _inspectCell is { } cell && CellCard(cell)) return;
        if (_selEvents.Count + _selItems.Count > 1 || _selTiles != null && _selEvents.Count + _selItems.Count > 0 || _selTiles is { Width: > 1 } or { Height: > 1 })
        {
            ChoicePanel();
            return;
        }
        if (InRoomObjects && _chosenItem != null && !RoomItemThere(_chosenItem)) { _chosenItem = null; _selItems.Clear(); }   // (undone: the piece is gone)
        if (InRoomObjects && _chosenItem != null && _chosenEvent == null)
        {
            _editHost.Children.Clear();
            _overlay.Children.Clear();
            _editHost.Children.Add(Head($"Room piece · Layer {_chosenItem.Layer + 1}"));
            _editHost.Children.Add(RoomCard(_chosenItem));
            // a chest's content, a pot's secret: its event at the piece's place
            foreach (var ev in _events.Where(e => e.Source is RmChest or RmSecret && _chosenItem.Contains(e.Px >= 0 ? e.Px : e.X * 16 + 8, e.Py >= 0 ? e.Py : e.Y * 16 + 8)))
            {
                if (ev.Source is RmChest ch) ChestEdit(ch);
                else if (ev.Source is RmSecret sec) PotEdit(sec);
            }
            // a pot that hides nothing yet
            if (_chosenItem.Kind == RoomItemKind.Object && _ro.Get(_open.Id).Objects[_chosenItem.Layer][_chosenItem.Index] is var pot && RoomObjectBytes.IsPot(pot)
                && RoomObjectBytes.PotPlace(pot, _chosenItem.Layer) is var place && _rm.Secrets(_open.Id).All(s => s.Position != place))
                PotEdit(new RmSecret(place, 0));
            _editHost.Children.Add(Muted("Drag or use the arrow keys to move. Shift+arrows resize stretchable pieces."));
            if (_roomHit is { } hit && _chosenItem.Contains(hit.X * 8 + 4, hit.Y * 8 + 4))
            {
                AtPoint(EventCell(hit));
                RoomAtPoint(hit);
                PlaceActions(EventCell(hit), false);
            }
            return;
        }
        BuildEventPanel();
    }

    // more than one thing chosen (or tiles): what they are, and what can be done with them all
    private void ChoicePanel()
    {
        _editHost.Children.Clear();
        _overlay.Children.Clear();
        _editHost.Children.Add(Head("Chosen: " + SelectionName()));
        var list = new StackPanel { Spacing = 2, Margin = new Thickness(0, 4) };
        foreach (var g in _selEvents.Select(e => e.Title).Concat(_selItems.Select(i => i.Name)).GroupBy(n => n))
            list.Children.Add(new TextBlock { Text = (g.Count() > 1 ? $"{g.Count()} × " : "") + g.Key, TextTrimming = TextTrimming.CharacterEllipsis });
        if (_selTiles is { } t) list.Children.Add(new TextBlock { Text = $"{t.Width} × {t.Height} tiles from x {t.X}, y {t.Y}" });
        _editHost.Children.Add(list);
        if(CanKit && KitSelected() is {} construction){_editHost.Children.Add(KitCard(construction));return;}
        if(CanKit && _selTiles is {} kitArea && (KitSample(_brush) || KitIntersect(kitArea)))_editHost.Children.Add(KitCard(null));
        var row = new WrapPanel { Margin = new Thickness(0, 6) };
        void Act(string text, string keys, Action a)
        {
            var b = new Button { Content = text, Classes = { "flat" }, Margin = new Thickness(0, 0, 6, 6) };
            ToolTip.SetTip(b, keys);
            b.Click += (_, _) => a();
            row.Children.Add(b);
        }
        Act("Copy", "Ctrl+C", CopyToClipboard);
        Act("Cut", "Ctrl+X", CutToClipboard);
        Act("Duplicate", "Ctrl+D", () => _ = DuplicateSelection());
        Act("Delete", "Del", () => DeleteSelection());
        if (_selTiles != null && _open?.Kind == MapKind.Area && _selEvents.Count + _selItems.Count == 0) Act("Keep as my object...", "In the palette's My objects, with a name", () => _ = KeepSelection());
        _editHost.Children.Add(row);
        _editHost.Children.Add(Muted("Drag them or use the arrows to move them all (Shift: 4 tiles). Esc: choose nothing."));
    }

    // ---------------------------------------------------------------- the mouse on the map

    // the map's cell in the events' 16-pixel cells (a room's pieces use 8-pixel ones)
    private PixelPoint EventCell(PixelPoint c) => InRoomObjects ? new PixelPoint(c.X / 2, c.Y / 2) : c;

    private void MapPressed(PixelPoint c, bool right)
    {
        _map.ArrivalCell=null;
        if(GeneratorsOpen)return;
        if(PaintingOnMap)
        {
            if(Shapes is {Inline:true} draft)
            {
                draft.CanvasMap.BeginDraft(c,right);
                _map.InvalidateVisual();
            }
            return;
        }
        if (_open == null) return;
        // the right button in a layer of tiles: what is under the mouse taken (RPG Maker's way; a drag: a block of tiles)
        if (right) { if (!EventsOn) PickAt(c); return; }
        if (_mirrorView && _open.Kind == MapKind.Area) { ToggleMirrorBlock(c); return; }   // (the mirror's view: a place marked)
        if (_typesView && OpenPaints) { ChooseTypeCell(c); return; }       // (the tiles' types: a tile chosen)
        bool room = InRoomObjects;
        var keys = _map.Modifiers;
        if ((keys & KeyModifiers.Control) != 0 && TravelAt(c)) return;   // (a place's way followed: an entrance, a door...)
        if ((keys & KeyModifiers.Alt) != 0 || _tool == PaintTool.Pick) { PickAt(c); return; }
        if (_tool == PaintTool.Select || EventsOn && _placing == null) { SelectPressed(c); return; }
        if (_tool == PaintTool.Eraser)
        {
            if (room) { _routed = 'x'; _erasing.Clear(); EraseGather(c); return; }
            if (!CanPaint) return;
            _routed = 't';
            BeginStroke(c);
            EraseTiles(new[] { c });
            return;
        }
        if (_placing != null)
        {
            // one thing a cell: a click on a thing there chooses it (a double click opens it)
            var ec = EventCell(c);
            if (_events.FirstOrDefault(e => e.X == ec.X && e.Y == ec.Y && e.Source != null) is { } there)
            {
                ChooseOnly(there);
                if (!_repeatPlacement) SetTool(PaintTool.Select);
                _state.Text = $"{there.Title} is here: a double click opens it.";
                return;
            }
            _routed = 'p';
            _ = PutFromTool(_placing, c);
            return;
        }
        if (room && ActiveGroup != null) { StartGroup(c); return; }
        if (room) { _routed = 'r'; RoomPressed(c, false); return; }
        _routed = 't';
        if (!CanPaint) return;
        if (_tool == PaintTool.Terrain && (!CanTerrain || !TerrainSampleReady))
        {
            _state.Text = "Auto-edge brush: right-drag over a 3 × 3 patch on the map first (edges around, filling in the middle), or 5 × 3 with the inner corners in the 2 × 2 block at its right.";
            return;
        }
        if (_tool==PaintTool.Surface && _surfaceBusy) return;
        if (_tool == PaintTool.Surface && !SurfaceSampleReady)
        {
            _state.Text = "Blend brush: choose a tile that does not move, or right-drag over ground and surface on the map. It only changes ground Link can walk on.";
            return;
        }
        RememberTiles();
        BeginStroke(c);
        if (_tool == PaintTool.Surface && !BeginSurface()) { _painting=false; return; }
        switch (_tool)
        {
            case PaintTool.Pencil:
                // Shift: a straight line from the pencil's last place
                PencilStart(c, (keys & KeyModifiers.Shift) != 0);
                break;
            case PaintTool.Rectangle:
            case PaintTool.Ellipse: ShowRectangle(Span(c, c)); break;
            case PaintTool.Fill: Fill(c); break;
            case PaintTool.Terrain: BeginTerrain(); GrowTerrain(c); break;
            case PaintTool.Surface: GrowSurface(c); break;
        }
    }

    private void BeginStroke(PixelPoint c)
    {
        _painting = true;
        _strokeStart = c;
        _dragLast = c;
        _strokeBefore = (int[,])Painted.Clone();
        ClearTerrainStroke();
        ClearSurfaceStroke();
        StartDepth();
        _rectShown = null;
    }

    private void MapDragged(PixelPoint c)
    {
        if(PaintingOnMap)
        {
            if(Shapes is {Inline:true} draft)
            {
                draft.CanvasMap.DragDraft(c);
                _map.InvalidateVisual();
            }
            return;
        }
        switch (_routed)
        {
            case 'b' or 'm' or 'h': SelectDragged(c); return;
            case 'x': EraseGather(c); return;
            case 'e': EventDragged(EventCell(c)); return;
            case 'j': DragGroup(c); return;
            case 'r': RoomDragged(c); return;
            case 't': break;
            default: return;
        }
        if (_picking) { _map.Chosen = Span(_strokeStart, c); return; }
        if (!_painting) return;
        // the pencil and the eraser leave no hole when the mouse goes fast
        if (_tool == PaintTool.Pencil) PencilTo(c);
        else if (_tool == PaintTool.Terrain) { foreach (var p in LineCells(_dragLast, c)) GrowTerrain(p); }
        else if (_tool == PaintTool.Surface) { foreach(var p in LineCells(_dragLast,c)) GrowSurface(p); }
        else if (_tool == PaintTool.Eraser) EraseTiles(LineCells(_dragLast, c));
        else if (_tool is PaintTool.Rectangle or PaintTool.Ellipse) ShowRectangle(Span(_strokeStart, c));
        _dragLast = c;
    }

    private void MapReleased(PixelPoint c)
    {
        if(PaintingOnMap)
        {
            if(Shapes is {Inline:true} draft)
            {
                draft.CanvasMap.EndDraft(c);
                if(draft.VisitRoom>0 && Find(Maps,MapKind.Room,draft.VisitRoom) is {} room)
                {
                    if(draft.NeedsReview) { _state.Text="Apply or cancel this preview before opening the interior."; return; }
                    LeavePaint();
                    _=Open(room);
                    return;
                }
                _map.InvalidateVisual();
                if(draft.Instant) ApplyPaint(true);
            }
            return;
        }
        char routed = _routed;
        _routed = '\0';
        switch (routed)
        {
            case 'b' or 'm' or 'h':
                _routed = routed; SelectReleased(c); _routed = '\0';
                if (routed == 'b' || routed == 'm' && _moveFrom == c) RevealChoice(c);
                return;
            case 'x': EraseRelease(); return;
            case 'e': EventReleased(EventCell(c)); return;
            case 'j': EndGroup(c); return;
            case 'r': RoomReleased(c); if (_tool == PaintTool.Select && _roomDragFrom == c) RevealChoice(c); return;
            case 't': break;
            default: return;
        }
        if (_picking)
        {
            _picking = false;
            var r = Span(_strokeStart, c);
            var t = Painted;
            var b = new int[r.Height, r.Width];
            for (int y = 0; y < r.Height; y++)
                for (int x = 0; x < r.Width; x++)
                    b[y, x] = t[r.Y + y, r.X + x];
            _map.Chosen = null;
            ClearChoice();
            _placing = null;
            if (b.Length == 1)
                for (int k = 0; k < _sections.Count; k++)
                    if (_sections[k].Ids.IndexOf(b[0, 0]) is int i and >= 0)
                    {
                        _sections[k].Grid.Chosen = new PixelRect(i % _sections[k].Grid.Columns, i / _sections[k].Grid.Columns, 1, 1);
                        break;
                    }
            SetBrush(b);
            if (_tool == PaintTool.Pick) SetTool(PaintTool.Pencil);
            UpdateBrushHint();
            return;
        }
        if (!_painting) return;
        if (_tool == PaintTool.Terrain && c != _dragLast)
            foreach (var p in LineCells(_dragLast, c)) GrowTerrain(p);
        if (_tool == PaintTool.Surface && c != _dragLast)
            foreach(var p in LineCells(_dragLast,c)) GrowSurface(p);
        _painting = false;
        _terrain = null;
        _map.Chosen = null;
        try { EndStroke(); }
        finally { ClearTerrainStroke(); ClearSurfaceStroke(); }
        _ = RefreshSurface();
    }

    /// <summary>The brush of the palette put on the map at a cell (the map's cell: 8 pixels in a room).</summary>
    public async Task Put(PlaceBrush b, PixelPoint c)
    {
        if (!CanEditEvents && b.Kind is not PlaceKind.Block and not PlaceKind.Torch) return;
        bool room = InRoomObjects;
        var ec = EventCell(c);
        if (b.Kind == PlaceKind.Prefab) {await PutPrefab(b,ec);return;}
        if (b.Kind == PlaceKind.Sprite)
        {
            var (type, variant) = SpriteOfBrush(b.Value);
            if (SpritePlacementProblem(type, variant) is { } problem) { _state.Text = problem; return; }
            if (s_spriteKinds.GetValueOrDefault(type) == ActorKind.Hazard && !KitTileIsFree(ec))
            {
                _state.Text = "Choose an empty tile for this trap.";
                return;
            }
        }
        if (b.Kind is PlaceKind.InventoryChest or PlaceKind.RewardChest)
        {
            await PlaceRewardChest(b, ec);
            return;
        }
        if (b.Kind == PlaceKind.DungeonTrap)
        {
            if (!room || !KitTileIsFree(ec) || (b.Value != (int)TrapKind.RollingBalls && b.Value != (int)TrapKind.RoomCannons)) return;
            if (RoomTrapCount() >= 8)
            {
                _state.Text = "This room already uses all eight trap slots.";
                return;
            }
        }
        if (b.Kind == PlaceKind.Script && b.Value is -1 or -2 or -3) { PlaceStoryDraft(ec.X, ec.Y, b.Value); return; }
        if (b.Kind == PlaceKind.Script && b.Value >= 0) { CampaignAction = PlaceEventPreset(b, ec); await CampaignAction; return; }
        int id = _open.Id;
        bool field = _open.Kind == MapKind.Field;
        if (field && b.Kind != PlaceKind.Secret)
        {
            // a project's map: no table of the game's; its people and enemies are events playing the game's sprite
            if (b.Kind == PlaceKind.Script) { await NewEvent(() => NewScript(ec.X, ec.Y)); return; }
            if (b.Kind != PlaceKind.Sprite) { _state.Text = "This cannot go on this map."; return; }
            var (st, variant) = SpriteOfBrush(b.Value);
            var map = _open;
            var sprite = (SpriteId)st;
            if (!SpritePlacementArt.IsHiddenTrap(sprite))
            {
                var preview = await SpritePreview(st, variant);
                if (!ReferenceEquals(map, _open)) return;
                if (preview == null) { _state.Text = "This sprite has no standalone picture for a custom field."; return; }
            }
            if (s_spriteKinds.GetValueOrDefault(st) == ActorKind.Hazard && !KitTileIsFree(ec))
            { _state.Text = "Choose an empty tile for this trap."; return; }
            bool figure = SpritePlacementArt.UseFieldFigure(sprite);
            _lastSpriteType = st;
            var step = Snapshot(id);
            var e = new Triforge.Api.ScriptEvent { Id = _book.NewEventId(), Map = OpenMapKey, X = ec.X, Y = ec.Y, Name = b.Name };
            e.Pages[0] = new EventPage { Sprite = st, EnemyVariant = variant, GameBehavior = !figure, Stepping = !figure };
            _book.Events.Add(e);
            PushEventStep(step);
            await RefreshEvents(true);
            _chosenEvent = _events.FirstOrDefault(x => x.Source is ScriptRef r && r.Id == e.Id);
            _state.Text = $"{b.Name} placed as {(figure ? "an editable figure" : "a native sprite event")}. Undo with Ctrl+Z.{HiddenOutdoorsNote(st)}";
            return;
        }
        switch (b.Kind)
        {
            case PlaceKind.Block: AddBlockOrTorch(false, c); return;
            case PlaceKind.Torch: AddBlockOrTorch(true, c); return;
            case PlaceKind.Script: await NewEvent(() => NewScript(ec.X, ec.Y)); return;   // its window: its commands
            case PlaceKind.Grave when !room: await PutGrave(ec); return;
            case PlaceKind.Whirlpool when !room: await PutWhirlpool(ec); return;
            case PlaceKind.Flute when !room && id < 0x80: PutFlute(b.Value, ec); return;
        }
        Func<object> make = b.Kind switch
        {
            PlaceKind.Sprite when room => () => { var (t, v) = SpriteOfBrush(b.Value); var s = new RmSprite((byte)(ec.Y & 31), (byte)(ec.X & 31), (byte)t) { Variant = v }; SetRoomSpritesOf(l => l.Add(s)); return s; },
            PlaceKind.DungeonTrap when room => () =>
            {
                var trap = new RmSprite((byte)(ec.Y & 31), (byte)(0xe0 | (ec.X & 31)), (byte)b.Value);
                SetRoomSpritesOf(sprites => sprites.Add(trap));
                return trap;
            },
            PlaceKind.Sprite when id < 0x90 => () => { var (t, v) = SpriteOfBrush(b.Value); var s = new OverworldSprite(ec.X, ec.Y, t) { Variant = v }; SetSpritesOf(l => l.Add(s)); return s; },
            PlaceKind.Secret when room => () => HideInRoom(c, b.Value),
            PlaceKind.Secret when field || id < 0x80 => () => Hide(ec.X, ec.Y, b.Value),
            PlaceKind.Entrance when !room => () => { var d = new OverworldDoor(id, ec.X - 1, ec.Y - 1, 1); SetDoorsOf(false, l => l.Add(d)); return d; },
            PlaceKind.Hole when !room => () => { var d = new OverworldDoor(id, ec.X - 1, ec.Y - 1, 1); SetDoorsOf(true, l => l.Add(d)); return d; },
            PlaceKind.WayOut when !room => () =>
            {
                int row = _tables.Exits.Add(0);
                _tables.PlaceExit(row, ExitScreen(id, ec.X, ec.Y), ec.X, Math.Max(0, ec.Y - 1), MapCatalog.IsLarge(id));
                return new ExitRef(row);
            },
            PlaceKind.Chest when room => () => NewRoomObject(RoomObjectBytes.Make(3, 0x19, c.X, c.Y), true),
            PlaceKind.Pot when room => () => NewRoomObject(RoomObjectBytes.Make(3, 0x2f, c.X, c.Y), false),
            _ => null,
        };
        if (make == null) { _state.Text = "This cannot go on this map."; return; }
        if (b.Kind == PlaceKind.Sprite) _lastSpriteType = SpriteOfBrush(b.Value).Type;
        var before = Snapshot(id);
        var made = make();
        await RefreshEvents(false);
        var ev = made == null ? null : _events.FirstOrDefault(e => Equals(e.Source, made));
        if (made != null && ev == null)
        {
            await Revert(before);
            await RefreshEvents(false);
            _state.Text = "This cannot be put there.";
            return;
        }
        _chosenEvent = ev;
        if (ev != null) _evCell = new PixelPoint(ev.X, ev.Y);
        // a door or a hole: where it leads asked at once (its step the assistant's: Cancel takes the door back)
        if (made is OverworldDoor door)
        {
            // an entrance where Link cannot go in: the area's most used door drawn there too (the same step)
            if (b.Kind == PlaceKind.Entrance && _drawDoor && WayIn(door) == DoorWay.Never && _openPicture != null && DoorStamps(_openPicture.Look) is { Count: > 0 } doors)
            {
                before.Before[$"tiles:{id}"] = Capture($"tiles:{id}");
                before.Maps.Add((MapKind.Area, id));
                DrawDoorTiles(door, doors[0].Stamp);
            }
            await RefreshEvents(true);
            _freshDoor = door;
            StartLink(door, b.Kind == PlaceKind.Hole, before);
            return;
        }
        PushEventStep(before);
        await RefreshEvents(true);
        _state.Text = $"{b.Name} put (Undo: Ctrl+Z).{(b.Kind == PlaceKind.Sprite && !room ? HiddenOutdoorsNote(SpriteOfBrush(b.Value).Type) : "")}";
    }

    // Hearts, rupees, bombs, arrows, magic jars and fairies put outdoors: the game hides them in a tree (Prep_Absorbable: the
    // dash of the Pegasus Boots against it makes them fall), as its own in its areas.
    // The pipes (AE-B1) and the Cane of Somaria's platforms (ED, EF-F1; EE is the movable mantle) ride a room's rail tiles: outdoors there are none
    // (the game's own look for one down to the right, and give up: the sprite goes).
    internal static string RailOnly(int type) => type is >= 0xAE and <= 0xB1 or 0xED or >= 0xEF and <= 0xF1
        ? "This one rides a room's rails (its pipe or track tiles): it goes only in a room, on its rail or up and to the left of it."
        : type == 0x28 ? StorytellerWhere : Unused(type);

    // The storyteller takes which one it is from its room (Prep_Storyteller: rooms 0E, 12, 14, 1A); anywhere else its
    // code reads past its tables.
    private const string StorytellerWhere = "The storyteller is one of the game's houses' people: it goes only in its rooms (0E, 12, 14, 1A), where it knows which one it is.";
    internal static string RoomRefuses(int type, int room) => Unused(type) ?? (type == 0x28 && room is not (0x0E or 0x12 or 0x14 or 0x1A) ? StorytellerWhere : null);

    // The two sprites the game never runs (their code is only the C's assert(0)): the telepathic tile (the tiles speak
    // through their room's tags) and the dialogue tester (a debug leftover). The soldier with a cannon (0x6B), whom the game
    // never places either, has his own code (Sprite_6B_CannonTrooper).
    internal static string Unused(int type) => type is 0x2D or 0xB8
        ? "The game never uses this one (it does nothing): " + (type == 0x2D ? "a telepathic tile speaks through its room's tag." : "it is a debug leftover.") : null;

    internal static bool HiddenOutdoors(int type) => type is >= 0xD8 and <= 0xE3;
    private static string HiddenOutdoorsNote(int type) =>
        HiddenOutdoors(type) ? " Outdoors the game keeps it hidden in a tree: it falls when Link dashes into it with the Pegasus Boots." : "";

    // the hint while a thing of the palette is the brush
    private void UpdateBrushHint()
    {
        if (_tool != PaintTool.Pencil || _eventInfo.Parent is not Control chip) return;
        string what = _placing?.Name ?? (InRoomObjects ? _brushPiece?.Name : null);
        if (what == null) { ShowHint(); return; }
        _eventInfo.Text = $"Placing: {what} · click the map · Esc: stop";
        chip.IsVisible = true;
    }

    // ---------------------------------------------------------------- undo, in the order things were done

    // ---- the self test's hands
    internal Task TestPlace(PlaceKind kind, int value, PixelPoint c) => Put(new PlaceBrush(kind, value, kind.ToString()), c);
    /// <summary>The self test's: the game's sprites the event layer's palette offers, by family (as AddSpriteFamilies).</summary>
    internal List<(int Type, string Name, string Family)> TestPaletteSprites()
    {
        var list = new List<(int, string, string)>();
        foreach (var (family, kinds) in new (string, ActorKind[])[]
        {
            ("Enemies", new[] { ActorKind.Enemy }), ("People", new[] { ActorKind.Npc }), ("Bosses", new[] { ActorKind.Boss }),
            ("Traps", new[] { ActorKind.Hazard }), ("Things", new[] { ActorKind.Pickup, ActorKind.Prop, ActorKind.Projectile, ActorKind.Effect, ActorKind.Weapon }),
        })
            foreach (var c in SpriteChoices)
                if (s_spriteKinds.TryGetValue(c.Type, out var k) && kinds.Contains(k)) list.Add((c.Type, c.Name, family));
        return list;
    }
    internal string TestStatus => _state.Text;

    internal int PaletteFamilies => _paletteHost.Children.OfType<Control>().Count(b => b.Tag is string);
    internal void TestSearch(string text) => _search.Text = text;
    internal SideTab Tab => _tab;
    internal string ChosenEventTitle => _chosenEvent?.Title ?? "nothing";
}
