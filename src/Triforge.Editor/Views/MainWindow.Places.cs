using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;
using BookKind = Triforge.Modding.PlaceKind;

namespace Triforge.Editor.Views;

/// <summary>
/// The game data's own places: dungeons, houses and caves made in the editor, with as many floors and rooms as wanted
/// (rooms past the game's 296, each floor a 16 x 16 grid of its own). Kept beside the game data in zelda3_rooms.json
/// (RoomBook), which the game reads at its start: without it the game plays as the original. While the editor is open
/// the rooms made live in its models like the game's (pieces, doors, sprites, chests, pots, header); the book holds
/// their names, places and floors. A new place (its name, a dungeon, house or cave, its look, its first room), a new
/// room on an empty place of the floor plan (empty, a template, a copy of a room beside; doors to the rooms beside), a
/// floor above or below, a room renamed or deleted, the boss's room: each one step to undo.
/// </summary>
public sealed partial class MainWindow
{
    private RoomBook _places = new();
    private bool _placesBroken;

    /// <summary>The plan's number of a place made (its "dungeon"): 0x100 + its id.</summary>
    private const int PlaceKey = 0x100;
    private static int KeyOf(BookPlace p) => PlaceKey + p.Id;
    private BookPlace PlaceOfKey(int key) => key >= PlaceKey ? _places.Place(key - PlaceKey) : null;
    private BookPlace PlaceOfRoom(int room) => _places.Room(room) is { } r ? _places.Place(r.Place) : null;

    private static int GridY(int id) => id >= MapCatalog.RoomCount ? id >> 4 & 15 : id >> 4;

    private static readonly string[] kKindWords = { "Dungeon", "House", "Cave" };
    private const string kEmptyRoomData = "0000FFFFFFFFF0FFFFFF";

    // ---------------------------------------------------------------- the book into the models, the models into the book

    private void LoadPlaces()
    {
        _placesBroken = false;
        try { _places = RoomBook.Beside(_data.DataPath); }
        catch (Exception e) { _places = new RoomBook(); _placesBroken = true; _state.Text = "The game data's own rooms could not be read: " + e.Message; }
        foreach (var r in _places.Rooms) PutRoomModels(r);
    }

    // a room of the book into the editor's models
    private void PutRoomModels(BookRoom r)
    {
        var shape = RoomShape.Decode(Convert.FromHexString(r.Data ?? kEmptyRoomData), 0, out _);
        shape.Blocks = r.Blocks.Select(b => (ushort)b).ToList();
        shape.Torches = r.Torches.Select(t => (ushort)t).ToList();
        _ro.PutExtra(r.Id, shape);
        byte[] spr = Convert.FromHexString(r.Sprites ?? "00FF"), sec = Convert.FromHexString(r.Secrets ?? "FFFF");
        var sprites = new List<RmSprite>();
        for (int p = 1; p + 2 < spr.Length && spr[p] != 0xff; p += 3) sprites.Add(new RmSprite(spr[p], spr[p + 1], spr[p + 2]));
        var secrets = new List<RmSecret>();
        for (int p = 0; p + 2 < sec.Length && (sec[p] | sec[p + 1] << 8) != 0xffff; p += 3) secrets.Add(new RmSecret((ushort)(sec[p] | sec[p + 1] << 8), sec[p + 2]));
        _rm.PutExtra(r.Id, spr.Length > 0 ? spr[0] : (byte)0, sprites, secrets, r.Chests.Where(c => c.Length >= 2).Select(c => new RmChest(r.Id, c[1] != 0, c[0])));
        var h = new byte[14];
        if (r.Header != null) Convert.FromHexString(r.Header).AsSpan(0, Math.Min(14, r.Header.Length / 2)).CopyTo(h);
        _props.PutExtra(r.Id, h);
    }

    // a room's bytes from the editor's models into its line of the book
    private void FillRoomBytes(BookRoom r)
    {
        var s = _ro.Get(r.Id);
        r.Data = Convert.ToHexString(s.Encode(out _));
        r.Blocks = s.Blocks.Select(b => (int)b).ToList();
        r.Torches = s.Torches.Select(t => (int)t).ToList();
        r.Header = Convert.ToHexString(_props.Header(r.Id));
        var spr = new List<byte> { _rm.SpriteSort(r.Id) };
        foreach (var x in _rm.Sprites(r.Id)) { spr.Add(x.B0); spr.Add(x.B1); spr.Add(x.Type); }
        spr.Add(0xff);
        r.Sprites = Convert.ToHexString(spr.ToArray());
        var sec = new List<byte>();
        foreach (var x in _rm.Secrets(r.Id)) { sec.Add((byte)x.Position); sec.Add((byte)(x.Position >> 8)); sec.Add(x.Data); }
        sec.Add(0xff); sec.Add(0xff);
        r.Secrets = Convert.ToHexString(sec.ToArray());
        r.Chests = _rm.ChestsOf(r.Id).Select(c => new[] { c.Item, c.Big ? 1 : 0 }).ToList();
    }

    /// <summary>The book as it is now (the rooms' bytes from the models): what is saved, what a step keeps.</summary>
    private string RoomsJson()
    {
        var b = _places.Clone();
        foreach (var r in b.Rooms) FillRoomBytes(r);
        return b.ToJson();
    }

    /// <summary>The places and rooms put back as a step kept them.</summary>
    private void LoadPlacesJson(string json)
    {
        foreach (int r in _ro.Extras.ToList())
        {
            _ro.DropExtra(r); _rm.DropExtra(r); _props.PutExtra(r, null);
            _drawn.Remove((MapKind.Room, r)); _thumbs.Remove((MapKind.Room, r));
        }
        _places = RoomBook.FromJson(json);
        foreach (var r in _places.Rooms) PutRoomModels(r);
        PlacesInTree();
        // the room open gone (its making undone): one of its place's, else the place's plan closed
        if (_open?.Kind == MapKind.Room && !_ro.Has(_open.Id))
            _open = Find(Maps, MapKind.Room, _places.Rooms.FirstOrDefault()?.Id ?? 0x104) ?? Find(Maps, MapKind.Room, 0x104);
        if (PlanOn) ShowFloor(_planDungeon, _planFloor);
    }

    /// <summary>Written beside the game data (none: the file taken away).</summary>
    private void WritePlaces(string dataPath)
    {
        if (_placesBroken && _places.IsEmpty) return;   // (a file that could not be read is left as it is)
        RoomBook.FromJson(RoomsJson()).WriteBeside(dataPath);
    }

    // ---------------------------------------------------------------- the tree

    /// <summary>The game's maps (the catalog), then the places made in their folders.</summary>
    private async Task BuildMaps()
    {
        Maps = await GameEngine.Run(MapCatalog.Build);
        _gamePlaces = Maps.Count == 0 ? new() : Maps[0].Children.ToDictionary(c => c.Name, c => c.Children.ToList());
        PlacesInTree();
    }

    // the game's own folders (Dungeons, Houses & Caves...) and what they hold: the looks a new place can take. An empty
    // project does not show them in its tree
    private Dictionary<string, List<MapNode>> _gamePlaces = new();
    private List<MapNode> GamePlaces(string folder) => _gamePlaces.TryGetValue(folder, out var l) ? l : new();

    // the places made as the tree shows them (each in its folder of the project's: FieldsInTree)
    private readonly List<(BookPlace Place, MapNode Node)> _placeNodes = new();

    /// <summary>The places made, a dungeon's or the houses' and caves' (the browser, the ways in).</summary>
    private IEnumerable<MapNode> OwnPlaces(bool dungeons) => _placeNodes.Where(p => p.Place.Kind == BookKind.Dungeon == dungeons).Select(p => p.Node);

    /// <summary>The folder's row of a place made (not its floors').</summary>
    private static bool IsPlaceRow(MapNode n) => n.Kind == MapKind.Folder && n.Place != 0 && n.Parent?.Place != n.Place;

    /// <summary>The places made put in the tree, in the project's own folders, their rooms on their floors.</summary>
    private void PlacesInTree()
    {
        foreach (var k in MapCatalog.FloorOf.Keys.Where(k => k >= MapCatalog.RoomCount).ToList()) MapCatalog.FloorOf.Remove(k);
        foreach (var k in MapCatalog.RoomTitles.Keys.Where(k => k >= MapCatalog.RoomCount).ToList()) MapCatalog.RoomTitles.Remove(k);
        MapCatalog.PlaceNames.Clear();
        if (Maps.Count == 0) return;
        _placeNodes.Clear();
        foreach (var p in _places.Places)
        {
            MapCatalog.PlaceNames[KeyOf(p)] = p.Name;
            var pn = new MapNode { Name = p.Name, Kind = MapKind.Folder, Place = p.Id };
            foreach (var f in p.Floors.OrderByDescending(f => f.Floor))
            {
                var fn = pn.Add(new MapNode { Name = FloorName(f.Floor), Kind = MapKind.Folder, Place = p.Id });
                foreach (var r in _places.Rooms.Where(r => r.Place == p.Id && r.Floor == f.Floor).OrderBy(r => r.Id))
                {
                    fn.Add(new MapNode { Name = r.Name, Kind = MapKind.Room, Id = r.Id, Place = p.Id });
                    MapCatalog.FloorOf[r.Id] = (KeyOf(p), f.Floor);
                    MapCatalog.RoomTitles[r.Id] = $"{p.Name} {fn.Name}, {r.Name}";
                }
            }
            _placeNodes.Add((p, pn));
        }
        FieldsInTree();
        if (_open != null && Find(Maps, _open.Kind, _open.Id) is { } again && again != _open)
        {
            _open = again;
            _mapName.Text = _where.Text = again.Label;
            _mapPath.Text = MapPlace(again);
        }
        if (_browser?.IsVisible == true) ShowBrowserTab();
    }

    // ---------------------------------------------------------------- the ways out of a room

    /// <summary>
    /// A room's stairs and hole and the rooms they lead to: the game's from its tables; a room made, those the editor
    /// set (their room's high byte given).
    /// </summary>
    private IEnumerable<(string Way, int To)> WaysOut(int room)
    {
        if (room < MapCatalog.RoomCount) { foreach (var w in MapCatalog.RealWays(room)) yield return w; yield break; }
        if (_places.Room(room) is not { } r) yield break;
        var h = _props.Header(room);
        for (int k = 0; k < 5 && k < r.TravelHigh.Length; k++)
            if (r.TravelHigh[k] >= 0) yield return (k == 0 ? "Hole" : $"Stairs {k}", r.TravelHigh[k] << 8 | h[9 + k]);
    }

    // ---------------------------------------------------------------- a new place

    /// <summary>The looks a new place can take: each game dungeon (its entrance's room), a house, a cave.</summary>
    private List<(string Name, int Room)> Looks(BookKind kind)
    {
        var l = new List<(string, int)>();
        if (kind == BookKind.Dungeon)
        {
            foreach (var d in GamePlaces("Dungeons"))
            {
                // the room its main entrance leads to, else its first room
                var rooms = All(d).Where(n => n.Kind == MapKind.Room).ToList();
                var entry = rooms.FirstOrDefault(n => n.Name == d.Name) ?? rooms.FirstOrDefault(n => n.Name.Contains("ntrance")) ?? rooms.FirstOrDefault();
                if (entry != null) l.Add((d.Name, entry.Id));
            }
        }
        else
        {
            var rooms = GamePlaces("Houses & Caves").SelectMany(n => All(n).Prepend(n)).Where(n => n.Kind == MapKind.Room).ToList();
            string[] words = kind == BookKind.Cave ? new[] { "Cave", "Grotto", "Hideout" } : new[] { "House", "Shop", "Hut", "Inn", "Tavern", "Home" };
            foreach (var n in rooms.Where(n => words.Any(w => n.Name.Contains(w, StringComparison.OrdinalIgnoreCase))).Take(8)) l.Add((n.Name, n.Id));
            if (l.Count == 0 && rooms.Count > 0) l.Add((rooms[0].Name, rooms[0].Id));
        }
        return l;
    }

    // a new room's header: the look's, without what the room it comes from does (its tags, effect, darkness, ways)
    private static byte[] NewHeader(byte[] look)
    {
        var h = (byte[])look.Clone();
        h[0] &= 0xfe;
        for (int i = 4; i < 14; i++) h[i] = 0;
        return h;
    }

    /// <summary>A new place made with its first room (one step to undo); the first room's id.</summary>
    private int MakePlace(string name, BookKind kind, int lookRoom, RoomTemplates.Template first, bool go = true, int folder = 0)
    {
        int bank = _places.FreeBank();
        if (bank < 0) { _state.Text = "No room left for a new floor (every bank of room ids is used)."; return -1; }
        var step = Begin($"New {kKindWords[(int)kind].ToLowerInvariant()}: {name}", new[] { "rooms" }, MapNode.None, session: false);
        var p = new BookPlace { Id = Math.Max(_places.NextPlaceId, _places.Places.Select(x => x.Id).DefaultIfEmpty(0).Max() + 1), Name = name, Kind = kind, Folder = folder };
        _places.NextPlaceId = p.Id + 1;
        p.Floors.Add(new BookFloor { Floor = 0, Bank = bank });
        _places.Places.Add(p);
        int id = bank << 8 | 7 << 4 | 7;
        NewRoomNow(p, 0, id, first, -1, lookRoom, kind == BookKind.Dungeon ? "Entrance" : name);
        End(step);
        _treeOpen.Add("own:" + folder);
        PlacesInTree();
        if (!go) return id;
        CloseBrowser();
        if (Find(Maps, MapKind.Room, id) is { } n) { Select(n); ShowInTree(n); }
        _state.Text = $"\"{name}\" made: its first room is open. Tab shows its floor plan: a click on an empty place makes a room there.";
        return id;
    }

    // a room into the models and the book (inside a step)
    private void NewRoomNow(BookPlace p, int floor, int id, RoomTemplates.Template t, int copyOf, int lookRoom, string name)
    {
        RoomShape shape;
        byte[] header;
        if (copyOf >= 0)
        {
            shape = _ro.Get(copyOf);
            header = _props.Header(copyOf);
            for (int i = 7; i < 14; i++) header[i] = 0;   // (its ways: set again in the copy)
            _rm.PutExtra(id, _rm.SpriteSort(copyOf), _rm.Sprites(copyOf), _rm.Secrets(copyOf), _rm.ChestsOf(copyOf));
        }
        else
        {
            var look = _ro.Get(lookRoom);
            shape = new RoomShape { FloorByte = look.FloorByte, LayoutByte = 7 << 2 };
            shape.Objects[0].AddRange(RoomTemplates.Build(t, RoomTemplates.Tiles(RoomTemplates.Parts[7][0])));
            header = NewHeader(_props.Header(lookRoom));
            _rm.PutExtra(id, 0, Array.Empty<RmSprite>(), Array.Empty<RmSecret>(), Array.Empty<RmChest>());
        }
        _ro.PutExtra(id, shape);
        _props.PutExtra(id, header);
        _places.Rooms.Add(new BookRoom { Id = id, Name = name, Place = p.Id, Floor = floor });
        _drawn.Remove((MapKind.Room, id));
        _thumbs.Remove((MapKind.Room, id));
    }

    // a room's name not used yet in its place ("Room 2", "Room 3"...)
    private string NewRoomName(BookPlace p)
    {
        var used = _places.Rooms.Where(r => r.Place == p.Id).Select(r => r.Name).ToHashSet();
        for (int k = used.Count + 1; ; k++) if (!used.Contains($"Room {k}")) return $"Room {k}";
    }

    // the look of a place: the room its new rooms take their graphics from (one of its rooms beside, else its first)
    private int StyleRoomOf(BookPlace p, int floor, int x, int y)
    {
        var f = p.Floors.FirstOrDefault(f => f.Floor == floor);
        if (f != null)
            for (int side = 0; side < 4; side++)
            {
                int to = GridStep(f.Bank << 8 | y << 4 | x, side);
                if (to >= 0 && _ro.IsExtra(to)) return to;
            }
        return _places.Rooms.FirstOrDefault(r => r.Place == p.Id)?.Id ?? 0x104;
    }

    // ---------------------------------------------------------------- a new room on the plan

    private readonly Border _newRoomPanel = new()
    {
        IsVisible = false, Padding = new Thickness(18, 14), MaxWidth = 560, CornerRadius = new CornerRadius(14),
        Background = Ui.Bg, BorderBrush = Ui.Gold, BorderThickness = new Thickness(1),
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        BoxShadow = BoxShadows.Parse("0 12 40 0 #aa000000"),
    };
    private (int X, int Y) _newRoomAt;

    /// <summary>The empty places of a floor where a room can go: beside its rooms (a place made only; the game's floors are its own).</summary>
    private List<(int X, int Y)> EmptyPlaces(int dungeon, int floor, List<FloorPlan.Room> rooms)
    {
        var l = new List<(int, int)>();
        if (PlaceOfKey(dungeon) is not { } p) return l;
        var taken = rooms.Select(r => (r.X, r.Y)).ToHashSet();
        if (rooms.Count == 0)
        {
            // an empty floor: under the rooms of the floor beside, else the middle
            var near = _places.Rooms.Where(r => r.Place == p.Id).OrderBy(r => Math.Abs(r.Floor - floor)).Select(r => (r.Id & 15, GridY(r.Id))).Take(1).ToList();
            return near.Count > 0 ? near : new List<(int, int)> { (7, 7) };
        }
        foreach (var r in rooms)
            foreach (var (dx, dy) in new[] { (0, -1), (0, 1), (-1, 0), (1, 0) })
            {
                int x = r.X + dx, y = r.Y + dy;
                if (x is >= 0 and < 16 && y is >= 0 and < 16 && !taken.Contains((x, y)) && !l.Contains((x, y))) l.Add((x, y));
            }
        return l;
    }

    /// <summary>A click on an empty place of the plan: what the new room starts as.</summary>
    private void AskNewRoom(int x, int y)
    {
        if (PlaceOfKey(_planDungeon) is not { } p) return;
        _newRoomAt = (x, y);
        var f = p.Floors.First(f => f.Floor == _planFloor);
        int id = f.Bank << 8 | y << 4 | x;
        var stack = new StackPanel { Spacing = 10 };
        stack.Children.Add(new TextBlock { Text = "A new room here", FontSize = 17, FontWeight = FontWeight.SemiBold });
        stack.Children.Add(new TextBlock { Text = "It takes the look of the rooms beside it. Choose what it starts as:", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap });
        var doors = new CheckBox { Content = "Doors to the rooms beside (in the middle of the walls they share)", IsChecked = true };
        var wrap = new WrapPanel();
        foreach (var (t, sign, name, words) in RoomTemplates.Templates)
        {
            var b = ChoiceCard(sign, name, words);
            var tt = t;
            b.Click += (_, _) => MakeRoom(x, y, tt, -1, doors.IsChecked == true);
            wrap.Children.Add(b);
        }
        stack.Children.Add(wrap);
        var beside = Enumerable.Range(0, 4).Select(s => GridStep(id, s)).Where(r => r >= 0 && _ro.IsExtra(r)).ToList();
        if (beside.Count > 0)
        {
            stack.Children.Add(new TextBlock { Text = "Or a copy of a room beside", FontWeight = FontWeight.SemiBold });
            var copies = new WrapPanel();
            foreach (int r in beside)
            {
                var b = new Button { Content = "⧉ " + (_places.Room(r)?.Name ?? MapCatalog.Title(r)), Margin = new Thickness(0, 0, 6, 6) };
                ToolTip.SetTip(b, "Its pieces, doors, sprites, chests and pots, its properties");
                int rr = r;
                b.Click += (_, _) => MakeRoom(x, y, RoomTemplates.Template.Empty, rr, doors.IsChecked == true);
                copies.Children.Add(b);
            }
            stack.Children.Add(copies);
        }
        stack.Children.Add(doors);
        var cancel = new Button { Content = "Cancel", HorizontalAlignment = HorizontalAlignment.Right };
        cancel.Click += (_, _) => _newRoomPanel.IsVisible = false;
        stack.Children.Add(cancel);
        _newRoomPanel.Child = stack;
        _newRoomPanel.IsVisible = true;
    }

    // a card: a sign, a name, its words as a tooltip
    private static Button ChoiceCard(string sign, string name, string words)
    {
        var b = new Button
        {
            Width = 118, Height = 92, Margin = new Thickness(0, 0, 8, 8), HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center,
            Content = new StackPanel
            {
                Spacing = 4, HorizontalAlignment = HorizontalAlignment.Center,
                Children =
                {
                    new TextBlock { Text = sign, FontSize = 26, HorizontalAlignment = HorizontalAlignment.Center },
                    new TextBlock { Text = name, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, FontSize = 12.5 },
                },
            },
        };
        ToolTip.SetTip(b, words);
        return b;
    }

    /// <summary>A new room at a place of the plan's floor (one step to undo); its id, -1 when it could not be made.</summary>
    private int MakeRoom(int x, int y, RoomTemplates.Template t, int copyOf, bool doors)
    {
        _newRoomPanel.IsVisible = false;
        if (PlaceOfKey(_planDungeon) is not { } p || p.Floors.FirstOrDefault(f => f.Floor == _planFloor) is not { } f) return -1;
        int id = f.Bank << 8 | y << 4 | x;
        if (_ro.Has(id)) return -1;
        var step = Begin($"{p.Name}: new room", new[] { "rooms" }, MapNode.None, session: false);
        string name = NewRoomName(p);
        NewRoomNow(p, _planFloor, id, t, copyOf, StyleRoomOf(p, _planFloor, x, y), name);
        if (doors) DoorsBeside(id);
        End(step);
        PlacesInTree();
        ShowFloor(_planDungeon, _planFloor);
        _state.Text = $"\"{name}\" made. A click on it opens it.";
        return id;
    }

    // the door place in the middle of a wall's outer part
    private static int MiddlePlace(int side)
    {
        int best = 0, bestD = int.MaxValue;
        for (int pos = 0; pos < 12; pos++)
        {
            if (!IsOuterPlace(side, pos)) continue;
            var (x, y, w, h) = RoomLook.DoorFrame(side, pos);
            int d = Math.Abs((side < 2 ? x + w / 2 : y + h / 2) - 256);
            if (d < bestD) { bestD = d; best = pos; }
        }
        return best;
    }

    // a door on a wall of a room made, unless one leads that way already
    private void DoorOn(int room, int side, byte type = (byte)RoomDoorType.Normal)
    {
        var s = _ro.Get(room);
        if (s.Doors.SelectMany(d => d).Any(d => ((int)d.Side & 3) == side && IsOuterPlace(side, Math.Min(d.Position, 11)) && !IsExitType(d.Type))) return;
        int l = s.Doors[0].Count > 0 ? 0 : s.Doors[1].Count > 0 ? 1 : 2;
        s.Doors[l].Add(new RoomDoor((byte)(side | MiddlePlace(side) << 4), type));
        _ro.Set(room, s);
        _drawn.Remove((MapKind.Room, room));
        _thumbs.Remove((MapKind.Room, room));
    }

    // doors between a room and the rooms made beside it (the same place in both walls: they meet)
    private void DoorsBeside(int id)
    {
        for (int side = 0; side < 4; side++)
        {
            int to = GridStep(id, side);
            if (to < 0 || !_ro.IsExtra(to)) continue;
            // (a key's door already in the wall beyond: this face the same - the game counts it open otherwise)
            var beyond = _ro.Get(to).Doors.SelectMany(d => d).FirstOrDefault(d => ((int)d.Side & 3) == (side ^ 1) && IsOuterPlace(side ^ 1, Math.Min(d.Position, 11)) && !IsExitType(d.Type));
            DoorOn(id, side, IsPairedDoor(beyond.Type) ? beyond.Type : (byte)RoomDoorType.Normal);
            DoorOn(to, side ^ 1);
        }
    }

    // ---------------------------------------------------------------- floors

    private void AddFloorButtons(BookPlace p)
    {
        var up = new Button { Content = "+ Floor above", Margin = new Thickness(6, 0, 0, 0) };
        ToolTip.SetTip(up, "A new floor over the top one, with a first room");
        up.Click += (_, _) => AddFloor(p, true);
        var down = new Button { Content = "+ Floor below" };
        ToolTip.SetTip(down, "A new floor under the lowest one, with a first room");
        down.Click += (_, _) => AddFloor(p, false);
        _floorBar.Children.Add(up);
        _floorBar.Children.Add(down);
    }

    /// <summary>A floor above the top one or below the lowest, with a first room at the place of the room open; shown.</summary>
    private int AddFloor(BookPlace p, bool above)
    {
        int bank = _places.FreeBank();
        if (bank < 0) { _state.Text = "No room left for a new floor (every bank of room ids is used)."; return -1; }
        int floor = above ? p.Floors.Max(f => f.Floor) + 1 : p.Floors.Min(f => f.Floor) - 1;
        var step = Begin($"{p.Name}: floor {FloorName(floor)}", new[] { "rooms" }, MapNode.None, session: false);
        p.Floors.Add(new BookFloor { Floor = floor, Bank = bank });
        int at = _open?.Kind == MapKind.Room && _places.Room(_open.Id)?.Place == p.Id ? _open.Id & 0xff : 0x77;
        int id = bank << 8 | at;
        NewRoomNow(p, floor, id, RoomTemplates.Template.Empty, -1, StyleRoomOf(p, floor, at & 15, at >> 4), NewRoomName(p));
        End(step);
        PlacesInTree();
        if (PlanOn) ShowFloor(KeyOf(p), floor);
        _state.Text = $"Floor {FloorName(floor)} made, with a room. Stairs lead there once a stairs' \"Leads to\" names it.";
        return floor;
    }

    // the place's name on the plan's bar: a click renames it
    private Control PlaceNameButton(BookPlace p)
    {
        var b = new Button { Content = "✎ " + p.Name, FontWeight = FontWeight.Bold, Classes = { "flat" } };
        ToolTip.SetTip(b, $"Rename the {kKindWords[(int)p.Kind].ToLowerInvariant()}");
        b.Click += async (_, _) =>
        {
            string name = await Dialogs.AskText(this, "Rename", "Its name (the editor's tree and the game's map screen show it):", p.Name, "Rename");
            if (!string.IsNullOrWhiteSpace(name)) RenamePlace(p.Id, name.Trim());
        };
        return b;
    }

    private void RenamePlace(int place, string name)
    {
        if (_places.Place(place) is not { } p || p.Name == name) return;
        var step = Begin($"{p.Name} renamed {name}", new[] { "rooms" }, MapNode.None, session: false);
        p.Name = name;
        End(step);
        PlacesInTree();
        if (PlanOn) ShowFloor(_planDungeon, _planFloor);
    }

    // ---------------------------------------------------------------- a room made: its card

    /// <summary>The Map tab's card of a room made: its name, the boss's room, delete it.</summary>
    private void MadeRoomCard()
    {
        if (_open?.Kind != MapKind.Room || _places.Room(_open.Id) is not { } r || _places.Place(r.Place) is not { } p) return;
        _mapHost.Children.Add(Section($"In {p.Name}", $"{kKindWords[(int)p.Kind].ToLowerInvariant()} made in the editor"));
        var name = new TextBox { Text = r.Name, MaxLength = 40, Margin = new Thickness(0, 0, 0, 8) };
        ToolTip.SetTip(name, "The room's name (Enter)");
        void Commit() { if (!string.IsNullOrWhiteSpace(name.Text) && name.Text.Trim() != r.Name) RenameRoom(r.Id, name.Text.Trim()); }
        name.KeyDown += (_, e) => { if (e.Key == Key.Enter) { Commit(); e.Handled = true; } };
        name.LostFocus += (_, _) => Commit();
        _mapHost.Children.Add(name);
        if (p.Kind == BookKind.Dungeon)
        {
            var boss = new CheckBox { Content = "The boss's room (the compass shows it)", IsChecked = p.BossRoom == r.Id, Margin = new Thickness(0, 0, 0, 6) };
            boss.IsCheckedChanged += (_, _) => SetBossRoom(p.Id, boss.IsChecked == true ? r.Id : -1);
            _mapHost.Children.Add(boss);
        }
        var del = new Button { Content = "Delete this room", Margin = new Thickness(0, 0, 6, 6) };
        ToolTip.SetTip(del, "The room taken away, and the doors of the rooms beside that led to it (one step to undo)");
        del.Click += (_, _) => DeleteRoom(r.Id);
        _mapHost.Children.Add(del);
    }

    private void RenameRoom(int room, string name)
    {
        if (_places.Room(room) is not { } r) return;
        var step = Begin($"{r.Name} renamed {name}", new[] { "rooms" }, session: false);
        r.Name = name;
        End(step);
        PlacesInTree();
        if (_tab == SideTab.Map && _open?.Id == room) BuildMapPanel();
    }

    private void SetBossRoom(int place, int room)
    {
        if (_places.Place(place) is not { } p || p.BossRoom == room) return;
        var step = Begin(room >= 0 ? $"{p.Name}: the boss's room" : $"{p.Name}: no boss's room", new[] { "rooms" }, session: false);
        p.BossRoom = room;
        End(step);
    }

    /// <summary>A room made taken away (and the doors beside that led to it); one step to undo.</summary>
    private void DeleteRoom(int room)
    {
        if (_places.Room(room) is not { } r || _places.Place(r.Place) is not { } p) return;
        if (_places.Rooms.Count(x => x.Place == p.Id) == 1) { _state.Text = "The last room of a place stays (delete the place from its floor plan)."; return; }
        var step = Begin($"{p.Name}: {r.Name} deleted", new[] { "rooms", "world" }, MapNode.None, session: false);
        if (_project.Start?.Room == room) _project.Start = null;
        for (int side = 0; side < 4; side++)
        {
            int to = GridStep(room, side);
            if (to < 0 || !_ro.IsExtra(to)) continue;
            var s = _ro.Get(to);
            int back = side ^ 1;
            for (int l = 0; l < 3; l++) s.Doors[l].RemoveAll(d => ((int)d.Side & 3) == back && IsOuterPlace(back, Math.Min(d.Position, 11)) && !IsExitType(d.Type));
            _ro.Set(to, s);
            _drawn.Remove((MapKind.Room, to));
        }
        _ro.DropExtra(room); _rm.DropExtra(room); _props.PutExtra(room, null);
        _places.Rooms.Remove(r);
        if (p.BossRoom == room) p.BossRoom = -1;
        End(step);
        var next = _places.Rooms.First(x => x.Place == p.Id);
        PlacesInTree();
        if (Find(Maps, MapKind.Room, next.Id) is { } n) Select(n);
        _state.Text = $"\"{r.Name}\" deleted.";
    }

    // a place and its rooms out of the models and the book (inside a step on "rooms" and "world")
    private void DropPlace(BookPlace p)
    {
        foreach (var r in _places.Rooms.Where(r => r.Place == p.Id).ToList())
        {
            _ro.DropExtra(r.Id); _rm.DropExtra(r.Id); _props.PutExtra(r.Id, null);
            _places.Rooms.Remove(r);
            if (_project.Start?.Room == r.Id) _project.Start = null;
        }
        _places.Places.Remove(p);
    }

    /// <summary>A place made taken away, all its rooms; one step to undo.</summary>
    private void DeletePlace(int place)
    {
        if (_places.Place(place) is not { } p) return;
        var step = Begin($"{p.Name} deleted", new[] { "rooms", "world" }, MapNode.None, session: false);
        DropPlace(p);
        End(step);
        ClosePlan();
        PlacesInTree();
        if (_open?.Kind == MapKind.Room && !_ro.Has(_open.Id) && Find(Maps, MapKind.Room, 0x104) is { } n) Select(n);
        _state.Text = $"\"{p.Name}\" deleted (Ctrl+Z brings it back).";
    }

    // ---------------------------------------------------------------- the new place window

    /// <summary>A new dungeon, house or cave: its name, kind, look and first room (a window), then made and opened.</summary>
    private async Task NewPlaceWindow(BookKind kind, int folder = 0)
    {
        var w = new Window
        {
            Title = "A new place", Width = 760, Height = 640, CanResize = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false,
            Background = Ui.Bg,
        };
        var name = new TextBox { Text = "New " + kKindWords[(int)kind].ToLowerInvariant(), MaxLength = 40, Width = 320, HorizontalAlignment = HorizontalAlignment.Left };
        var kinds = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        var looks = new WrapPanel();
        int look = -1;
        var template = RoomTemplates.Template.Empty;
        var firsts = new WrapPanel();
        var made = false;
        void ShowLooks()
        {
            looks.Children.Clear();
            var l = Looks(kind);
            look = l.Count > 0 ? l[0].Room : -1;
            foreach (var (n, room) in l)
            {
                var img = new Image { Width = 128, Height = 96, Stretch = Stretch.UniformToFill };
                RenderOptions.SetBitmapInterpolationMode(img, Avalonia.Media.Imaging.BitmapInterpolationMode.None);
                if (Find(GamePlaces(kind == BookKind.Dungeon ? "Dungeons" : "Houses & Caves"), MapKind.Room, room) is { } node) Thumb(node, img);
                var b = new ToggleButton
                {
                    Width = 148, Margin = new Thickness(0, 0, 8, 8), IsChecked = room == look, Padding = new Thickness(6),
                    Content = new StackPanel { Spacing = 4, Children = { new Border { CornerRadius = new CornerRadius(8), ClipToBounds = true, Child = img }, new TextBlock { Text = n, TextTrimming = TextTrimming.CharacterEllipsis, FontSize = 12.5 } } },
                };
                ToolTip.SetTip(b, $"Its walls, floors and colours as in {n}");
                int rr = room;
                b.Click += (_, _) => { look = rr; foreach (var c in looks.Children.OfType<ToggleButton>()) c.IsChecked = c == b; };
                looks.Children.Add(b);
            }
        }
        foreach (BookKind k in Enum.GetValues<BookKind>())
        {
            var b = new ToggleButton { Content = new[] { "🏰 Dungeon", "🏠 House", "⛰ Cave" }[(int)k], IsChecked = k == kind, Classes = { "pill" }, Padding = new Thickness(14, 6) };
            ToolTip.SetTip(b, k switch
            {
                BookKind.Dungeon => "Its own small keys, big key, map and compass; its floors on the map screen",
                BookKind.House => "A house or a shop: no keys, no map",
                _ => "A cave: no keys, no map",
            });
            var kk = k;
            b.Click += (_, _) =>
            {
                if (name.Text == "New " + kKindWords[(int)kind].ToLowerInvariant()) name.Text = "New " + kKindWords[(int)kk].ToLowerInvariant();
                kind = kk;
                foreach (var c in kinds.Children.OfType<ToggleButton>()) c.IsChecked = c == b;
                ShowLooks();
            };
            kinds.Children.Add(b);
        }
        foreach (var (t, sign, tn, words) in RoomTemplates.Templates)
        {
            var b = ChoiceCard(sign, tn, words);
            b.Classes.Add("pick");
            if (t == template) b.BorderBrush = Ui.Gold;
            var tt = t;
            b.Click += (_, _) => { template = tt; foreach (var c in firsts.Children.OfType<Button>()) c.BorderBrush = c == b ? Ui.Gold : null; };
            firsts.Children.Add(b);
        }
        ShowLooks();
        var make = new Button { Content = "Make it", MinWidth = 110, IsDefault = true, HorizontalContentAlignment = HorizontalAlignment.Center };
        var cancel = new Button { Content = "Cancel", MinWidth = 96, IsCancel = true, HorizontalContentAlignment = HorizontalAlignment.Center };
        make.Click += (_, _) => { if (!string.IsNullOrWhiteSpace(name.Text) && look >= 0) { made = true; w.Close(); } };
        cancel.Click += (_, _) => w.Close();
        TextBlock Head(string t) => new() { Text = t, FontWeight = FontWeight.SemiBold, Foreground = Ui.Gold, Margin = new Thickness(0, 6, 0, 0) };
        w.Content = new DockPanel
        {
            Margin = new Thickness(22),
            Children =
            {
                Docked(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 12, 0, 0), Children = { cancel, make } }, Dock.Bottom),
                new ScrollViewer
                {
                    Content = new StackPanel
                    {
                        Spacing = 8,
                        Children =
                        {
                            new TextBlock { Text = "A new place", FontSize = 20, FontWeight = FontWeight.SemiBold },
                            new TextBlock { Text = "As many rooms and floors as you want, beside the game's: the game plays them, the original game stays as it is.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                            Head("Its name"), name, Head("What it is"), kinds, Head("Its look"), looks, Head("Its first room"), firsts,
                        },
                    },
                },
            },
        };
        w.Opened += (_, _) => { name.Focus(); name.SelectAll(); };
        if (SelfTesting) { _newPlaceWindow = w; w.Show(this); await Task.Delay(1); return; }
        await w.ShowDialog(this);
        if (!made) return;
        MakePlace(name.Text.Trim(), kind, look, template, folder: folder);
    }

    private Window _newPlaceWindow;

    // ---- the self test's hands
    internal string TestRoomsJson => RoomsJson();
    internal int TestMakePlace(string name, int kind, int look, int template = 0, int folder = 0) => MakePlace(name, (BookKind)kind, look, (RoomTemplates.Template)template, folder: folder);
    internal int TestMakeRoom(int x, int y, int template, int copyOf = -1, bool doors = true) => MakeRoom(x, y, (RoomTemplates.Template)template, copyOf, doors);
    internal void TestAskNewRoom(int x, int y) => AskNewRoom(x, y);
    internal bool NewRoomAsked => _newRoomPanel.IsVisible;
    internal int TestAddFloor(int place, bool above) => AddFloor(_places.Place(place), above);
    internal void TestDeleteRoom(int room) => DeleteRoom(room);
    internal void TestDeletePlace(int place) => DeletePlace(place);
    internal void TestRenamePlace(int place, string name) => RenamePlace(place, name);
    internal void TestRenameRoom(int room, string name) => RenameRoom(room, name);
    internal void TestSetBoss(int place, int room) => SetBossRoom(place, room);
    internal int PlaceCount => _places.Places.Count;
    internal int MadeRoomCount => _places.Rooms.Count;
    internal int PlaceIdOf(int room) => _places.Room(room)?.Place ?? -1;
    internal int BossOf(int place) => _places.Place(place)?.BossRoom ?? -2;
    internal List<(string Name, int Room)> TestLooks(int kind) => Looks((BookKind)kind);
    internal Task TestNewPlaceWindow(int kind) => NewPlaceWindow((BookKind)kind);
    internal Window NewPlaceWindowShown => _newPlaceWindow;
    internal int PlanDungeon => _planDungeon;
    internal void TestSetRoomHeader(int b, int v)
    {
        var step = Begin($"{_open.Name}: header", new[] { "props" }, session: false);
        var x = _props.Header(_open.Id); x[b] = (byte)v; _props.SetHeader(_open.Id, x);
        End(step);
        _drawn.Remove((MapKind.Room, _open.Id));
    }
}
