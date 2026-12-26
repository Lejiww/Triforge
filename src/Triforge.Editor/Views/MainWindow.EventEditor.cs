using Avalonia;
using Avalonia.Controls;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.ZeldaGame;

namespace Triforge.Editor.Views;

/// <summary>
/// The event window (RPG Maker's event editor) and the event layer's right button: on an event, a menu to open its
/// window (or any event of the place); anywhere, New ... here (a sprite, a secret, an entrance, a hole, a way out; in a
/// room a sprite, a chest, a pot, a door). The window holds everything the game's tables keep for that event:
/// <list type="bullet">
/// <item>an entrance or hole: its place, the entrance it takes (a new one made from it), and that entrance's arrival -
/// the room, Link's place (chosen on the room's picture), the view made from it as the game's entrances have it, the
/// layer, the doorway, the dungeon, the floor, the graphics, the music, the door drawn outside - and every raw value;</item>
/// <item>a way out: the room it is the way out of, the area, Link's place, the view, the doors drawn opened, raw values;</item>
/// <item>where Link comes into a room and the game's starting points: the arrival as above;</item>
/// <item>a sprite (the world's: the steps of the story it is in; a room's: subtype, upper floor, overlord, the key it
/// drops), a secret, a chest (its content, a big chest), a pot, a room's door (wall, place, type).</item>
/// </list>
/// </summary>
public sealed partial class MainWindow
{
    private EventTables _tables;
    private const string E = EventTables.E, X = EventTables.X, S = EventTables.S;

    // ---------------------------------------------------------------- the right button

    // the right button's "New here": a new event of each kind at a cell (16-pixel), its window opened
    private List<MenuItem> NewItems(PixelPoint c)
    {
        var menu = new List<MenuItem>();
        void New(string text, Func<object> make)
        {
            var item = new MenuItem { Header = text, IsEnabled = CanEditEvents };
            item.Click += (_, _) => _ = NewEvent(make);
            menu.Add(item);
        }
        New("New event with commands here", () => NewScript(c.X, c.Y));
        foreach (var q in QuickEvents) { var k = q; New($"Quick event: {k.Name}", () => NewQuick(k.Kind, c.X, c.Y)); }
        if (_open.Kind == MapKind.Area)
        {
            int a = _open.Id;
            if (a < 0x90) New("New sprite here", () => { var s = new OverworldSprite(c.X, c.Y, _lastSpriteType); SetSpritesOf(l => l.Add(s)); return s; });
            if (a < 0x80) New("New secret here", () => { var s = new OverworldSecret(c.X, c.Y, (SecretKind)1); SetSecretsOf(l => l.Add(s)); return s; });
            New("New entrance here", () => { var d = new OverworldDoor(a, c.X - 1, c.Y - 1, 1); SetDoorsOf(false, l => l.Add(d)); return d; });
            New("New hole here", () => { var d = new OverworldDoor(a, c.X - 1, c.Y - 1, 1); SetDoorsOf(true, l => l.Add(d)); return d; });
            New("New way out here", () =>
            {
                int row = _tables.Exits.Add(0);
                _tables.PlaceExit(row, ExitScreen(a, c.X, c.Y), c.X, c.Y - 1, MapCatalog.IsLarge(a));
                return new ExitRef(row);
            });
        }
        else
        {
            int r = _open.Id;
            New("New sprite here", () => { var s = new RmSprite((byte)(c.Y & 31), (byte)(c.X & 31), (byte)_lastSpriteType); SetRoomSpritesOf(l => l.Add(s)); return s; });
            New("New chest here", () => NewRoomObject(RoomObjectBytes.Make(3, 0x19, c.X * 2, c.Y * 2), true));
            New("New pot here", () => NewRoomObject(RoomObjectBytes.Make(3, 0x2f, c.X * 2, c.Y * 2), false));
            New("New door", () =>
            {
                var shape = _ro.Get(r);
                int l = shape.Doors[0].Count > 0 ? 0 : shape.Doors[1].Count > 0 ? 1 : 2;
                shape.Doors[l].Add(new RoomDoor(Facing.Up, 1, RoomDoorType.Normal));
                _ro.Set(r, shape);
                return new DoorRef(l, shape.Doors[l].Count - 1);
            });
        }
        return menu;
    }

    // the screen of an area (a large one: the quarter the tile is in) an exit's ScreenIndex names
    private static int ExitScreen(int area, int tx, int ty) =>
        MapCatalog.IsLarge(area) && area < 0x80 ? area + (tx >= 32 ? 1 : 0) + (ty >= 32 ? 8 : 0) : area;

    // a chest or a pot put in the room open (its content: five rupees, nothing), the event that shows it
    private object NewRoomObject(RoomObject o, bool chest)
    {
        int room = _open.Id;
        var shape = _ro.Get(room);
        int layer = 0;
        shape.Objects[layer].Add(o);
        int index = shape.Objects.Take(layer).Sum(l => l.Count(RoomObjectBytes.IsChest)) + shape.Objects[layer].Count(RoomObjectBytes.IsChest) - 1;
        _ro.Set(room, shape);
        if (!chest) return null;
        var chests = _rm.ChestsOf(room);
        var mine = new RmChest(room, false, (int)ReceiptId.FiveRupees);
        chests.Insert(Math.Min(index, chests.Count), mine);
        _rm.SetChests(room, chests);
        return mine;
    }

    private async Task NewEvent(Func<object> make)
    {
        if (!CanEditEvents) return;
        var before = Snapshot(_open.Id);
        var made = make();
        await RefreshEvents(false);
        var ev = made == null ? null : _events.FirstOrDefault(e => Equals(e.Source, made));
        if (ev == null)
        {
            // a pot: nothing to set but its place (kept); others: the event not shown (outside the map) - undone
            if (made != null) { await Revert(before); await RefreshEvents(false); _state.Text = "This event cannot be put there."; return; }
            PushEventStep(before);
            await RefreshEvents(true);
            return;
        }
        await EditEvent(ev, before);
    }

    // ---------------------------------------------------------------- the window

    /// <summary>The event's window; OK keeps its changes as one step to undo, Cancel puts everything back.</summary>
    internal async Task EditEvent(MapEvent ev, Step before = null)
    {
        if (!CanEditEvents || ev.Source == null) return;
        int id = _open.Id;
        bool isNew = before != null;
        before ??= Snapshot(id);
        var w = MakeEventWindow(ev);
        if (w == null) { if (isNew) PushEventStep(before); else Discard(before); return; }
        // Apply (RPG Maker's): the changes so far kept as a step to undo and shown on the map, the window left open
        w.Apply = () => { PushEventStep(before); before = Snapshot(id); isNew = false; _ = RefreshEvents(true); };
        _openEventWindow = w;
        if (TestEventWindow != null) TestEventWindow(w);
        else await w.ShowDialog(this);
        _openEventWindow = null;
        if (w.Ok || _deleted)
        {
            _deleted = false;
            PushEventStep(before);
            await RefreshEvents(true);
        }
        else
        {
            await Revert(before);
            await RefreshEvents(false);
        }
    }

    private bool _deleted;
    private EventWindow _openEventWindow;
    /// <summary>The self test's hand: the window given to it instead of shown (it sets and closes it).</summary>
    internal Action<EventWindow> TestEventWindow;

    internal EventTables Tables => _tables;
    internal Task TestNewEvent(Func<object> make) => NewEvent(make);
    internal static int TestExitScreen(int area, int x, int y) => ExitScreen(area, x, y);

    private void PushEventStep(Step before) => End(before);

    /// <summary>The events (and a room's picture) shown again after a change; <paramref name="changed"/>: the map marked changed.</summary>
    private async Task RefreshEvents(bool changed)
    {
        var n = _open;
        if (n.Kind == MapKind.Room && _ro.Has(n.Id))
        {
            var offset = _mapScroll.Offset;
            var mp = await GameEngine.Room(n.Id, _props.Header(n.Id), _ro.Get(n.Id));
            if (_open != n) return;
            _drawn[(n.Kind, n.Id)] = mp;
            _openPicture = mp;
            _map.Bitmap = Bitmaps.From(mp.Picture);
            _mapScroll.Offset = offset;
            await RefreshItems();
        }
        await LoadEvents(n);
        if (_open != n) return;
        BuildEditPanel();
        UpdateButtons();
    }

    private EventWindow MakeEventWindow(MapEvent ev)
    {
        // each kind's settings; the source followed through its changes (the model's records are replaced)
        switch (ev.Source)
        {
            case OverworldDoor d: return DoorWindow(d, ev.Kind == EventKind.Hole);
            case ExitRef x: return ExitWindow(x.Index);
            case EntranceRef e: return new EventWindow("Link comes in: " + Events.EntranceName(e.Entrance), "Where Link arrives in this room through this entrance",
                w => ArrivalPages(w, _tables.Entrances, E, e.Entrance, false));
            case StartRef s: return new EventWindow("Game start: " + Events.StartName(s.Index), "Where a game file starts (the game's starting points)",
                w => { StartPage(w, s.Index); ArrivalPages(w, _tables.Starts, S, s.Index, true); });
            case OverworldSprite s: return OwSpriteWindow(s);
            case OverworldSecret s: return OwSecretWindow(s);
            case RmSprite s: return RoomSpriteWindow(s);
            case RmChest c: return ChestWindow(c);
            case RmSecret s: return PotWindow(s);
            case DoorRef d: return RoomDoorWindow(d);
            case ScriptRef s: return ScriptWindow(s.Id);
        }
        return null;
    }

    private Control DeleteButton(EventWindow w, Action delete) => EventWindow.Buttons(EventWindow.Action("Delete this event", async () =>
    {
        if (await AskYesNo(w, "Delete the event", "This event deleted from the map (Ctrl+Z on the map brings it back).", "Delete it", "Keep it") != 0) return;
        delete(); _deleted = true; w.CloseNow();
    }));

    // ---------------------------------------------------------------- lists of the game's values

    /// <summary>The project's own maps (zelda3_world.json).</summary>
    private List<(int, string)> FieldChoices => _project.Maps.Select(m => (m.Id, $"{m.Name}  ({m.Width} × {m.Height})")).ToList();
    private List<(int, string)> OwnRoomChoices => _places.Rooms.OrderBy(r => r.Place).ThenByDescending(r => r.Floor).ThenBy(r => r.Id).Select(r => (r.Id, $"{MapCatalog.Title(r.Id)}  ({r.Id:X3})")).ToList();
    private List<(int, string)> RoomsNow => OwnRoomChoices.Concat(RoomChoices).ToList();
    private static List<(int, string)> RoomChoices => Enumerable.Range(0, MapCatalog.RoomCount).Select(r => (r, $"{MapCatalog.Title(r)}  ({r:X3})")).ToList();
    private static List<(int, string)> AreaChoices => Enumerable.Range(0, 0x80).Concat(new[] { 0x80, 0x81, 0x82, 0x89, 0x8a })
        .Select(a => (a, $"{MapCatalog.AreaName(a)}  ({a:X2})")).ToList();
    private static List<(int, string)> MusicChoices => Enum.GetValues<MusicTrack>().Select(m => ((int)m, Events.Words(m.ToString()))).Where(m => m.Item1 is >= 0 and < 256).Distinct()
        .Append((0xf2, "Keep the music that plays")).Append((0xff, "The story's music (the game decides)")).OrderBy(m => m.Item1).ToList();
    private static List<(int, string)> DungeonChoices => new List<(int, string)> { (0xff, "None (not a dungeon)") }
        .Concat(Enum.GetValues<DungeonId>().Where(d => (int)d is >= 0 and < 14).Select(d => ((int)d * 2, Events.Words(d.ToString())))).ToList();
    private static List<(int, string)> FloorChoices => Enumerable.Range(-8, 16).Select(f => (f & 0xff, f >= 0 ? $"{f + 1}F" : $"B{-f}")).ToList();
    private static readonly (int, string)[] kLayers = { (0x00, "Upper layer"), (0x11, "Lower layer"), (0x01, "Upper layer (the lower one behind)"), (0x10, "Lower layer (the upper one behind)") };
    private static readonly (int, string)[] kDoorways = { (0, "No"), (1, "Yes: a doorway of a top or bottom wall"), (2, "Yes: a doorway of a side wall") };

    // the graphics an entrance loads, each with the entrances that use it
    private List<(int, string)> GraphicsChoices(ColumnTable t, string p) => Enumerable.Range(0, 0x20)
        .Select(g => (g, ChoiceWords.Like(Enumerable.Range(0, _tables.Entrances.Count).Where(e => _tables.Entrances.Get(E + "blockset", e) == g).Take(2).Select(Events.EntranceName)))).ToList() is var l ? ChoiceWords.Apart(l) : null;

    private List<(int, string)> EntranceChoicesNow => Enumerable.Range(0, _tables.Entrances.Count)
        .Select(e => (e, $"{Events.EntranceName(e)}  →  {MapCatalog.Title(_tables.Entrances.Get(E + "rooms", e))}")).ToList();

    // ---------------------------------------------------------------- an arrival (an entrance, a starting point)

    private bool _autoView = true;

    private int LayoutOf(int room) => _ro.Has(room) ? _ro.Get(room).LayoutByte >> 2 : 0;

    /// <summary>Link's arrival in a room through a row of the entrances' or the starting points' table.</summary>
    private void ArrivalPages(EventWindow w, ColumnTable t, string p, int row, bool start)
    {
        int room = t.Get(p + "rooms", row);
        int x = t.Get(p + "playerX", row) & 0x1ff, y = t.Get(p + "playerY", row) & 0x1ff;
        void Place(int r, int nx, int ny)
        {
            if (_autoView) _tables.PlaceLink(t, p, row, r, nx, ny, LayoutOf(r));
            else
            {
                t.Set(p + "rooms", row, r);
                t.Set(p + "playerX", row, (r & 15) * 512 + nx);
                t.Set(p + "playerY", row, (r >> 4) * 512 + ny);
            }
        }
        var a = w.Page("Arrival");
        a.Children.Add(EventWindow.Row("Room", w.Choice(RoomChoices, room, r => Place(r, x, y), true), "The room Link comes into"));
        var pick = EventWindow.Action("Choose on the room...", async () =>
        {
            int r = t.Get(p + "rooms", row);
            var mp = r < MapCatalog.RoomCount ? await GameEngine.Room(r, _props.Header(r), _ro.Get(r)) : null;
            if (mp == null) return;
            var pw = new PlacePickWindow($"Where Link stands - {MapCatalog.Title(r)}", mp.Picture, 8, new PixelPoint((x + 8) / 8, (y + 20) / 8));
            await pw.ShowDialog(w);
            if (pw.Chosen is { } c) { Place(r, Math.Clamp(c.X * 8 - 8, 0, 495), Math.Clamp(c.Y * 8 - 20, 0, 487)); w.Rebuild(); }
        }, "Click on the room's picture where Link stands (his feet)");
        a.Children.Add(EventWindow.Row("Link's place, x", w.Number(x, 0, 511, v => Place(room, v, y), rebuild: true), "Pixels from the room's left (Link's top left)", pick));
        a.Children.Add(EventWindow.Row("Link's place, y", w.Number(y, 0, 511, v => Place(room, x, v), rebuild: true), "Pixels from the room's top (Link's top left)"));
        a.Children.Add(w.Check("The view follows Link's place, as the game's entrances have it (scroll, camera, bounds, quarters)", _autoView, v => _autoView = v));
        a.Children.Add(EventWindow.Row("Layer", w.Choice(kLayers, t.Get(p + "startingBg", row), v => t.Set(p + "startingBg", row, v)), "The layer Link walks on when he arrives"));
        a.Children.Add(EventWindow.Row("In a doorway", w.Choice(kDoorways, t.Get(p + "doorwayOrientation", row), v => t.Set(p + "doorwayOrientation", row, v)),
            "Link arrives standing in a doorway of the room's wall (he walks in through it)"));

        var d = w.Page("Dungeon & music");
        d.Children.Add(EventWindow.Row("Dungeon", w.Choice(DungeonChoices, t.Get(p + "palace", row), v => t.Set(p + "palace", row, v)), "The dungeon Link is in (its map, its keys, its compass)"));
        d.Children.Add(EventWindow.Row("Floor", w.Choice(FloorChoices, t.Get(p + "floor", row), v => t.Set(p + "floor", row, v)), "The floor shown on the dungeon's map"));
        d.Children.Add(EventWindow.Row("Graphics", w.Choice(GraphicsChoices(t, p), t.Get(p + "blockset", row), v => t.Set(p + "blockset", row, v)), "The main graphics loaded (walls, floors, Link's surroundings)"));
        d.Children.Add(EventWindow.Row("Music", w.Choice(MusicChoices, t.Get(p + "musicTrack", row), v => t.Set(p + "musicTrack", row, v)), "The music that starts when Link comes in"));
        d.Children.Add(EventWindow.Row("Door drawn outside", w.Number(t.Get(p + "doorSettings", row), 0, 0xffff, v => t.Set(p + "doorSettings", row, v), hex: true),
            "The overworld's door drawn opened when Link goes out again (its map16 place; 0: none)"));

        var adv = w.Page("Advanced");
        adv.Children.Add(EventWindow.Note("The game's own values, as its table holds them (world pixels; the view's bounds in 256-pixel steps). Changing Link's place on the first tab makes them again."));
        foreach (var (col, label) in new[] { ("rooms", "Room"), ("playerX", "Link, world x"), ("playerY", "Link, world y"), ("scrollX", "Scroll x"), ("scrollY", "Scroll y"),
            ("cameraX", "Camera x threshold"), ("cameraY", "Camera y threshold"), ("quadrant1", "Quarters shown together"), ("quadrant2", "Link's quarter") })
        {
            string c = p + col;
            adv.Children.Add(EventWindow.Row(label, w.Number(t.Get(c, row), 0, 0xffff, v => t.Set(c, row, v), hex: true)));
        }
        string[] rel = { "View bound: top", "View bound: top (2)", "View bound: bottom", "View bound: bottom (2)", "View bound: left", "View bound: left (2)", "View bound: right", "View bound: right (2)" };
        for (int k = 0; k < 8; k++)
        {
            int kk = k;
            adv.Children.Add(EventWindow.Row(rel[k], w.Number(t.Get(p + "relativeCoords", row, k), 0, 0xff, v => t.Set(p + "relativeCoords", row, v, kk), hex: true)));
        }
    }

    private void StartPage(EventWindow w, int row)
    {
        var s = w.Page("Start");
        s.Children.Add(EventWindow.Note("A game file starts here: the game's starting points are the house, the sanctuary, the castle, the mountain's caves..., chosen by the story."));
        s.Children.Add(EventWindow.Row("Stands for the entrance", w.Choice(EntranceChoicesNow, _tables.Starts.Get(S + "entrance", row), v => _tables.Starts.Set(S + "entrance", row, v)),
            "The entrance the game counts Link as having come through (where he goes out, the dungeon's doors)"));
    }

    // ---------------------------------------------------------------- an entrance or a hole of the overworld

    private EventWindow DoorWindow(OverworldDoor d0, bool hole)
    {
        var cur = d0;
        int area = _open.Id;
        string kind = hole ? "Hole" : "Entrance";
        return new EventWindow($"{kind}: {Events.EntranceName(d0.Entrance)}", hole ? "A hole Link falls into, and where he lands" : "A door, a cave or stairs, and where it leads", w =>
        {
            w.SetTitle($"{kind}: {Events.EntranceName(cur.Entrance)}", hole ? "A hole Link falls into, and where he lands" : "A door, a cave or stairs, and where it leads");
            void Set(OverworldDoor now) { var old = cur; SetDoorsOf(hole, l => Replace(l, old, now)); cur = now; }
            var g = w.Page(hole ? "Hole" : "Door");
            int n = MapCatalog.IsLarge(area) ? 63 : 31;
            g.Children.Add(EventWindow.Row("Place, x", w.Number(cur.X + 1, 0, n, v => Set(cur with { X = v - 1 })), "The tile (16 pixels) of the door's middle, from the area's left"));
            g.Children.Add(EventWindow.Row("Place, y", w.Number(cur.Y + 1, 0, n, v => Set(cur with { Y = v - 1 })), "The tile of the door's bottom, from the area's top"));
            g.Children.Add(EventWindow.Row("Takes the entrance", w.Choice(EntranceChoicesNow, cur.Entrance, v => Set(cur with { Entrance = v }), true), "The entrance the game uses: where Link arrives and how"));
            int shared = _ow.Entrances.Count(x => x.Entrance == cur.Entrance) + _ow.Holes.Count(x => x.Entrance == cur.Entrance) - 1;
            if (shared > 0)
                g.Children.Add(EventWindow.Note($"{shared} other door(s) or hole(s) of the game take this entrance too: a change of its arrival changes theirs. A new entrance keeps this one apart."));
            g.Children.Add(EventWindow.Buttons(EventWindow.Action("New entrance (a copy of this one)", () =>
            {
                if (_tables.Entrances.Count >= 255) { _state.Text = "The game has room for 255 entrances: they are all used (a door can take one that another door takes)."; return; }
                int e = _tables.Entrances.Add(cur.Entrance);
                Set(cur with { Entrance = e });
                w.Rebuild();
            }, "A new entrance of its own for this door, made like the one it takes now (the game has room for 255)")));
            g.Children.Add(DeleteButton(w, () => SetDoorsOf(hole, l => l.RemoveAt(l.FindIndex(x => ReferenceEquals(x, cur))))));
            ArrivalPages(w, _tables.Entrances, E, cur.Entrance, false);
        });
    }

    // ---------------------------------------------------------------- a way out (an exit)

    private EventWindow ExitWindow(int row)
    {
        var t = _tables.Exits;
        return new EventWindow("Way out", "Where Link comes out of a room onto the overworld", w =>
        {
            int room = t.Get("kExitDataRooms", row), screen = t.Get(X + "ScreenIndex", row);
            int area = MapCatalog.IsLarge(screen) && screen < 0x80 ? AreaOfScreen(screen) : screen;
            int ox = (area & 7) * 512, oy = (area >> 3 & 7) * 512;
            int tx = (t.Get(X + "XCoord", row) - ox) / 16, ty = (t.Get(X + "YCoord", row) - oy) / 16;
            bool large = MapCatalog.IsLarge(area);
            void Place(int a, int x, int y) => _tables.PlaceExit(row, ExitScreen(a, x, y), x, y, MapCatalog.IsLarge(a));
            w.SetTitle("Way out of " + MapCatalog.Title(room), "Where Link comes out of a room onto the overworld");
            var g = w.Page("Way out");
            g.Children.Add(EventWindow.Row("Way out of the room", w.Choice(RoomChoices, room, v => t.Set("kExitDataRooms", row, v), true), "The room Link leaves outdoors (the game takes the last way out listed for a room)"));
            int last = -1;
            for (int k = 0; k < t.Count; k++) if (t.Get("kExitDataRooms", k) == room) last = k;
            if (last != row) g.Children.Add(EventWindow.Note("Another way out of this room comes later in the game's list: the game takes that one, not this."));
            g.Children.Add(EventWindow.Row("Area", w.Choice(AreaChoices, area, v => Place(v, tx, ty), true), "The area Link comes out into"));
            int n = large ? 63 : 31;
            var pick = EventWindow.Action("Choose on the area...", async () =>
            {
                var mp = _drawn.TryGetValue((MapKind.Area, area), out var known) ? known : await GameEngine.Area(area, _work.TryGetValue(area, out var tiles) ? (int[,])tiles.Clone() : null);
                var pw = new PlacePickWindow($"Where Link comes out - {MapCatalog.AreaName(area)}", mp.Picture, 16, new PixelPoint(tx, ty + 1));
                await pw.ShowDialog(w);
                if (pw.Chosen is { } c) { Place(area, c.X, Math.Max(0, c.Y - 1)); w.Rebuild(); }
            }, "Click on the area's picture where Link stands");
            g.Children.Add(EventWindow.Row("Link's place, x", w.Number(tx, 0, n, v => Place(area, v, ty), rebuild: true), "The tile (16 pixels) from the area's left", pick));
            g.Children.Add(EventWindow.Row("Link's place, y", w.Number(ty, 0, n, v => Place(area, tx, v), rebuild: true), "The tile from the area's top"));
            g.Children.Add(EventWindow.Note("The view (scroll, camera, the map's loading place) is made from Link's place, as the API's ways out have it."));
            g.Children.Add(DeleteButton(w, () => t.Set("kExitDataRooms", row, 0xfffe)));
            var dr = w.Page("Doors");
            dr.Children.Add(EventWindow.Note("The overworld's door drawn opened when Link comes out (its map16 place in the area's tilemap; 0: none). A plain door, or a big one (a palace's)."));
            dr.Children.Add(EventWindow.Row("Door drawn opened", w.Number(t.Get(X + "NormalDoor", row), 0, 0xffff, v => t.Set(X + "NormalDoor", row, v), hex: true)));
            dr.Children.Add(EventWindow.Row("Big door drawn opened", w.Number(t.Get(X + "FancyDoor", row), 0, 0xffff, v => t.Set(X + "FancyDoor", row, v), hex: true)));
            var adv = w.Page("Advanced");
            adv.Children.Add(EventWindow.Note("The game's own values, as its table holds them (world pixels). Changing Link's place makes them again."));
            foreach (var (col, label, max) in new[] { (X + "ScreenIndex", "Screen", 0xff), (X + "XCoord", "Link, world x", 0xffff), (X + "YCoord", "Link, world y", 0xffff),
                (X + "ScrollX", "Scroll x", 0xffff), (X + "ScrollY", "Scroll y", 0xffff), (X + "CameraXScroll", "Camera x threshold", 0xffff), (X + "CameraYScroll", "Camera y threshold", 0xffff),
                (X + "Map16LoadSrcOff", "Map loading place", 0xffff), (X + "Unk1", "View fine offset 1", 0xff), (X + "Unk3", "View fine offset 2", 0xff) })
            {
                string c = col;
                adv.Children.Add(EventWindow.Row(label, w.Number(t.Get(c, row), 0, max, v => t.Set(c, row, v), hex: true)));
            }
        });
    }

    // the large area a screen belongs to (its top left screen)
    private static int AreaOfScreen(int s)
    {
        foreach (int a in new[] { s, s - 1, s - 8, s - 9 })
            if (a >= 0 && a < 0x80 && MapCatalog.IsLarge(a) && OverworldMaps.ScreensOf(a, true).Contains(s)) return a;
        return s;
    }

    // ---------------------------------------------------------------- the world's sprites and secrets

    private EventWindow OwSpriteWindow(OverworldSprite s0)
    {
        var cur = s0;
        int area = _open.Id;
        return new EventWindow("Sprite: " + Events.SpriteName(s0.Type), "A sprite of the area", w =>
        {
            w.SetTitle("Sprite: " + Events.SpriteName(cur.Type), "A sprite of the area");
            bool[] at = Enumerable.Range(0, 3).Select(st => _ow.Sprites(area, st).Contains(cur)).ToArray();
            // a change made in every step of the story it is in
            void Set(OverworldSprite now)
            {
                for (int st = 0; st < 3; st++)
                {
                    var l = _ow.Sprites(area, st).ToList();
                    int i = l.IndexOf(cur);
                    if (i < 0) continue;
                    l[i] = now;
                    _ow.SetSprites(area, st, l);
                }
                cur = now;
            }
            var g = w.Page("Sprite");
            g.Children.Add(EventWindow.Row("Type", w.Choice(SpriteChoices, cur.Type, v => { _lastSpriteType = v; Set(cur with { Type = v, Variant = 0 }); }, true)));
            if (VariantOf(cur.Variant) is { } own) g.Children.Add(EventWindow.Row("Its own", new TextBlock { Text = own.Name + " (the database's)", VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center }));
            int n = MapCatalog.IsLarge(area) ? 63 : 31;
            g.Children.Add(EventWindow.Row("Place, x", w.Number(cur.X, 0, n, v => Set(cur with { X = v })), "The tile (16 pixels) from the area's left"));
            g.Children.Add(EventWindow.Row("Place, y", w.Number(cur.Y, 0, n, v => Set(cur with { Y = v })), "The tile from the area's top"));
            g.Children.Add(EventWindow.Head("In the story's steps"));
            g.Children.Add(EventWindow.Note("The game keeps an area's sprites three times: at the world's beginning (before the castle), after the castle, after the tower."));
            for (int st = 0; st < 3; st++)
            {
                int k = st;
                g.Children.Add(w.Check(kSteps[st], at[st], on =>
                {
                    var l = _ow.Sprites(area, k).ToList();
                    if (on && !l.Contains(cur)) l.Add(cur);
                    if (!on) l.Remove(cur);
                    _ow.SetSprites(area, k, l);
                }));
            }
            w.OkCheck = () => Enumerable.Range(0, 3).Any(st => _ow.Sprites(area, st).Contains(cur)) ? null : "The sprite is in no step of the story: tick one, or delete it.";
            g.Children.Add(DeleteButton(w, () => { for (int st = 0; st < 3; st++) { var l = _ow.Sprites(area, st).ToList(); l.Remove(cur); _ow.SetSprites(area, st, l); } }));
        });
    }

    private EventWindow OwSecretWindow(OverworldSecret s0)
    {
        var cur = s0;
        int area = _open.Id;
        return new EventWindow("Secret: " + Events.SecretName((int)s0.What), "Under a bush, a rock or the ground", w =>
        {
            void Set(OverworldSecret now) { var old = cur; SetSecretsOf(l => Replace(l, old, now)); cur = now; }
            var g = w.Page("Secret");
            var codes = OverworldPlaces.SecretCodes;
            g.Children.Add(EventWindow.Row("What it hides", w.Choice(codes.Select(c => (c, Events.SecretName(c))), (int)cur.What, v => Set(cur with { What = (SecretKind)v }))));
            int n = MapCatalog.IsLarge(area) ? 63 : 31;
            g.Children.Add(EventWindow.Row("Place, x", w.Number(cur.X, 0, n, v => Set(cur with { X = v }))));
            g.Children.Add(EventWindow.Row("Place, y", w.Number(cur.Y, 0, n, v => Set(cur with { Y = v }))));
            g.Children.Add(EventWindow.Note("It shows when Link lifts, cuts or bombs what is on that tile (a bush, a rock, a mound to dig)."));
            g.Children.Add(DeleteButton(w, () => SetSecretsOf(l => l.RemoveAt(l.FindIndex(x => ReferenceEquals(x, cur))))));
        });
    }

    // ---------------------------------------------------------------- a room's sprites, chests, pots, doors

    private static readonly (int, string)[] kKeyDrops = { (0, "Nothing"), (1, "The room's small key"), (2, "The dungeon's big key") };

    private EventWindow RoomSpriteWindow(RmSprite s0)
    {
        var cur = s0;
        int room = _open.Id;
        return new EventWindow(s0.IsOverlord ? Events.OverlordName(s0.Type) : "Sprite: " + Events.SpriteName(s0.Type), "A sprite of the room", w =>
        {
            w.SetTitle(cur.IsOverlord ? Events.OverlordName(cur.Type) : "Sprite: " + Events.SpriteName(cur.Type), cur.IsOverlord ? "An invisible maker of sprites of the room" : "A sprite of the room");
            void Set(RmSprite now) { var old = cur; SetRoomSpritesOf(l => Replace(l, old, now)); cur = now; }
            var g = w.Page("Sprite");
            g.Children.Add(w.Check("An invisible maker of sprites (falling tiles, enemies that keep coming, moving floors...)", cur.IsOverlord,
                on => Set(new RmSprite(cur.B0, (byte)(on ? cur.B1 | 0xe0 : cur.B1 & 0x1f), on ? (byte)1 : (byte)_lastSpriteType)), true));
            if (cur.IsOverlord)
                g.Children.Add(EventWindow.Row("What it makes", w.Choice(Events.OverlordChoices, cur.Type, v => Set(cur with { Type = (byte)v }), true), "What the invisible maker does in the room"));
            else
                g.Children.Add(EventWindow.Row("Type", w.Choice(SpriteChoices, cur.Type, v => { _lastSpriteType = v; Set(cur with { Type = (byte)v, Variant = 0 }); }, true)));
                if (VariantOf(cur.Variant) is { } own) g.Children.Add(EventWindow.Row("Its own", new TextBlock { Text = own.Name + " (the database's)", VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center }));
            g.Children.Add(EventWindow.Row("Place, x", w.Number(cur.X, 0, 31, v => Set(cur.At(v, cur.Y))), "The tile (16 pixels) from the room's left"));
            g.Children.Add(EventWindow.Row("Place, y", w.Number(cur.Y, 0, 31, v => Set(cur.At(cur.X, v))), "The tile from the room's top"));
            g.Children.Add(w.Check("On the upper floor (a room with two floors)", (cur.B0 & 0x80) != 0, on => Set(cur with { B0 = (byte)(cur.B0 & 0x7f | (on ? 0x80 : 0)) })));
            if (!cur.IsOverlord)
            {
                int sub = (cur.B0 >> 5 & 3) << 3 | cur.B1 >> 5;
                g.Children.Add(EventWindow.Row("Its setting", w.Number(sub, 0, 30, v => Set(cur with { B0 = (byte)(cur.B0 & 0x9f | (v >> 3 & 3) << 5), B1 = (byte)(cur.B1 & 0x1f | (v & 7) << 5) })),
                    "The sprite's own setting (a soldier's walk, a switch's kind...): what it means is the sprite's"));
                var list = _rm.Sprites(room).ToList();
                int i = list.FindIndex(x => ReferenceEquals(x, cur));
                int drop = i >= 0 && i + 1 < list.Count && list[i + 1].IsKeyDrop ? (list[i + 1].B0 == 0xfd ? 2 : 1) : 0;
                g.Children.Add(EventWindow.Row("Drops when defeated", w.Choice(kKeyDrops, drop, v => SetRoomSpritesOf(l =>
                {
                    int k = l.FindIndex(x => ReferenceEquals(x, cur));
                    if (k < 0) return;
                    if (k + 1 < l.Count && l[k + 1].IsKeyDrop) l.RemoveAt(k + 1);
                    if (v > 0) l.Insert(k + 1, new RmSprite(v == 2 ? (byte)0xfd : (byte)0xfe, 0, 0xe4));
                }))));
            }
            g.Children.Add(DeleteButton(w, () => SetRoomSpritesOf(l =>
            {
                int k = l.FindIndex(x => ReferenceEquals(x, cur));
                if (k < 0) return;
                l.RemoveAt(k);
                if (k < l.Count && l[k].IsKeyDrop) l.RemoveAt(k);
            })));
        });
    }

    private EventWindow ChestWindow(RmChest c0)
    {
        var cur = c0;
        int room = _open.Id;
        return new EventWindow((c0.Big ? "Big chest: " : "Chest: ") + Events.ItemName((ReceiptId)c0.Item), "A chest of the room", w =>
        {
            w.SetTitle((cur.Big ? "Big chest: " : "Chest: ") + Events.ItemName((ReceiptId)cur.Item), "A chest of the room");
            void Set(RmChest now) { var old = cur; SetRoomChestsOf(l => Replace(l, old, now)); cur = now; }
            var g = w.Page("Chest");
            g.Children.Add(EventWindow.Row("Holds", w.Choice(ItemChoices.Select(x => (x.Item, x.Name)), cur.Item, v => Set(cur with { Item = v }), true)));
            g.Children.Add(w.Check("A big chest (the dungeon's big key opens it)", cur.Big, big =>
            {
                // the chest object itself changes (the n-th chest of the room)
                int n = _rm.ChestsOf(room).FindIndex(x => ReferenceEquals(x, cur));
                var shape = _ro.Get(room);
                int k = 0;
                for (int l = 0; l < 3; l++)
                    for (int i = 0; i < shape.Objects[l].Count; i++)
                        if (RoomObjectBytes.IsChest(shape.Objects[l][i]) && k++ == n)
                        {
                            var o = shape.Objects[l][i];
                            shape.Objects[l][i] = RoomObjectBytes.Make(3, big ? 0x31 : 0x19, o.X, o.Y);
                        }
                _ro.Set(room, shape);
                Set(cur with { Big = big });
            }, true));
            g.Children.Add(EventWindow.Note("The chest's place: the room's objects (the Objects layer)."));
            g.Children.Add(DeleteButton(w, () =>
            {
                int n = _rm.ChestsOf(room).FindIndex(x => ReferenceEquals(x, cur));
                var shape = _ro.Get(room);
                int k = 0;
                for (int l = 0; l < 3; l++)
                    for (int i = 0; i < shape.Objects[l].Count; i++)
                        if (RoomObjectBytes.IsChest(shape.Objects[l][i]) && k++ == n) { shape.Objects[l].RemoveAt(i); goto done; }
                done:
                _ro.Set(room, shape);
                SetRoomChestsOf(l => l.RemoveAt(n));
            }));
        });
    }

    private EventWindow PotWindow(RmSecret s0)
    {
        var cur = s0;
        return new EventWindow("Pot: " + RoomEvents.PotName(s0.Data), "What a pot of the room hides", w =>
        {
            void Set(RmSecret now) { var old = cur; SetRoomSecretsOf(l => Replace(l, old, now)); cur = now; }
            var g = w.Page("Pot");
            var codes = RoomEvents.PotCodes;
            g.Children.Add(EventWindow.Row("Hides", w.Choice(codes.Select(c => (c, RoomEvents.PotName(c))), cur.Data, v => Set(cur with { Data = (byte)v }))));
            g.Children.Add(EventWindow.Row("Place, x", w.Number(cur.X8, 0, 63, v => Set(cur with { Position = (ushort)(cur.Position & 0x2000 | (cur.Y8 * 64 + v) * 2) })), "The pot's top left tile (8 pixels)"));
            g.Children.Add(EventWindow.Row("Place, y", w.Number(cur.Y8, 0, 63, v => Set(cur with { Position = (ushort)(cur.Position & 0x2000 | (v * 64 + cur.X8) * 2) }))));
            g.Children.Add(w.Check("A pot of the room's second background (layer 2)", (cur.Position & 0x2000) != 0, on => Set(cur with { Position = (ushort)(cur.Position & 0x1fff | (on ? 0x2000 : 0)) })));
            g.Children.Add(DeleteButton(w, () => SetRoomSecretsOf(l => l.RemoveAt(l.FindIndex(x => ReferenceEquals(x, cur))))));
        });
    }

    private EventWindow RoomDoorWindow(DoorRef r)
    {
        int room = _open.Id;
        return new EventWindow("Door", "A door of the room", w =>
        {
            var shape = _ro.Get(room);
            if (r.Index >= shape.Doors[r.Layer].Count) return;
            var d = shape.Doors[r.Layer][r.Index];
            w.SetTitle(Events.Words(d.DoorType.ToString()) + " door", "A door of the room");
            void Set(int side, int pos, int type)
            {
                var s = _ro.Get(room);
                var od = s.Doors[r.Layer][r.Index];
                s.Doors[r.Layer][r.Index] = new RoomDoor((byte)(od.Lo & 0x0c | side & 3 | (pos & 15) << 4), (byte)type);
                _ro.Set(room, s);
            }
            var g = w.Page("Door");
            g.Children.Add(EventWindow.Row("Wall", w.Choice(RoomLook.Sides.Select((n, i) => (i, n)), (int)d.Side & 3, v => Set(v, d.Position, d.Type), true)));
            g.Children.Add(EventWindow.Row("Place along it", w.Choice(Enumerable.Range(0, 12).Select(i => (i, $"{i + 1}" + (i < 6 ? " (outer half)" : " (inner half)"))), Math.Min(d.Position, 11), v => Set((int)d.Side & 3, v, d.Type), true),
                "The game's door places: 1-6 in the room's outer wall, 7-12 in the wall between its halves"));
            g.Children.Add(EventWindow.Row("Type", w.Choice(RoomLook.DoorTypes, d.Type, v => Set((int)d.Side & 3, d.Position, v), true)));
            g.Children.Add(EventWindow.Note("A door of the outer wall leads to the next room of the game's 16-wide grid that way."));
            g.Children.Add(DeleteButton(w, () => { var s = _ro.Get(room); s.Doors[r.Layer].RemoveAt(r.Index); _ro.Set(room, s); }));
        });
    }
}
