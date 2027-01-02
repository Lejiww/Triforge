using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;
using BookKind = Triforge.Modding.PlaceKind;

namespace Triforge.Editor.Views;

/// <summary>
/// More › Check my game: what would go wrong when the game data is played - doors leading nowhere, exits to no place,
/// rooms no way leads to, chests with nothing in them, dungeons with fewer keys than locked doors, sprites whose
/// pictures their room does not load (with Fix: a graphics set that has them), events that hold Link for ever, rooms with
/// more sprites than the game shows, tables almost full. Each check is made on the game data it was made from too: only
/// what the original game does not have already is said (the game's own oddities are not the maker's problems).
/// </summary>
public sealed partial class MainWindow
{
    private ToolListWindow _checkWindow;

    /// <summary>A problem found: its heading, its words, where (a map), its fix.</summary>
    internal sealed record Problem(string Group, string Key, string Title, string Detail, MapKind Kind, int Map, Func<Task> Fix = null);

    private async Task CheckMyGame()
    {
        if (_checkWindow is { IsVisible: true }) { _checkWindow.Activate(); await _checkWindow.Fill(); return; }
        _checkWindow = new ToolListWindow("Check my game for problems", "What would go wrong when it is played. Each is a click away from its map; what the original game has already is not said.",
            async _ => (await Problems()).Select(p => new ToolListWindow.Row(p.Group, p.Title, p.Detail, () => GoToMap(p.Kind, p.Map), p.Fix != null ? "Fix" : null, p.Fix == null ? null : () => Drafting() ? Task.CompletedTask : p.Fix())).ToList());
        _checkWindow.Show(this);
    }

    /// <summary>A map opened (an area, a room) as a click in the maps' list would.</summary>
    internal async Task GoToMap(MapKind kind, int id)
    {
        if (Drafting() || Find(Maps, kind, id) is not { } node) return;
        Select(node);
        await Open(node);
        Activate();
    }

    // (the lists - what is wrong, what is found, what changed - stay on the screen while something is drawn: what they do waits)
    private bool Drafting()
    {
        if (Shapes == null && !PaintingOnMap) return false;
        _state.Text = "Apply or cancel what you are drawing first.";
        Activate();
        return true;
    }

    private sealed record Models(RoomObjects Ro, RoomEvents Rm, MapProperties Props, EventTables Tables, OverworldPlaces Ow);

    /// <summary>The problems of the game data as it is now, less those the original game data has too.</summary>
    internal async Task<List<Problem>> Problems()
    {
        var now = Find(new Models(_ro, _rm, _props, _tables, _ow), true);
        HashSet<string> before = new();
        try
        {
            var f = new GameDataFile(OriginalDataPath() ?? _data.DataPath);
            before = Find(new Models(new RoomObjects(f), new RoomEvents(f), new MapProperties(f), new EventTables(f), new OverworldPlaces(f)), false).Select(p => p.Key).ToHashSet();
        }
        catch (Exception) { }
        _sets ??= await SpriteSetsModel.Load();
        var needs = await SpriteNeeds(RoomTypes());
        var list = now.Where(p => !before.Contains(p.Key)).ToList();
        list.AddRange(GraphicsProblems(needs));
        foreach (var t in TilesetsWithoutPicture())
        {
            var maps = _project.Maps.Where(m => HasTileset(m, t.Id)).ToList();
            list.Add(new("Tilesets", $"tileset:{t.Id}", "A tileset without its picture", $"{t.Name}: " + (maps.Count == 0 ? "no map has it" : string.Join(", ", maps.Take(4).Select(m => m.Name)) + ": the ground is shown in place of its tiles")
                + " (Database, Tilesets, Re-import)", MapKind.Field, maps.FirstOrDefault()?.Id ?? -1));
        }
        return list.OrderBy(p => kOrder.IndexOf(p.Group)).ThenBy(p => p.Title).ToList();
    }

    private static readonly List<string> kOrder = new() { "Doors and exits", "Rooms", "Chests and keys", "Sprites", "Tilesets", "Events", "Tables" };

    private IEnumerable<int> MadeRooms() => _places.Rooms.Select(r => r.Id);

    // every check that reads the tables (the original game data's models too)
    private List<Problem> Find(Models m, bool mine)
    {
        var l = new List<Problem>();
        bool Known(int room) => room >= 0 && room < MapCatalog.RoomCount || mine && _places.Room(room) != null;
        string RoomName(int room) => mine ? MapCatalog.Title(room) : "";

        // ---- doors to nowhere: an area's door (or hole) to no entrance, an entrance to no room
        var (doors, holes) = m.Ow.AllDoors();
        foreach (var d in doors.Concat(holes))
            if (d.Entrance < 0 || d.Entrance >= m.Tables.Entrances.Count)
                l.Add(new("Doors and exits", $"door:{d.Area}:{d.X}:{d.Y}", "A door that leads nowhere", $"{(mine ? MapCatalog.AreaName(d.Area) : "")}: its entrance {d.Entrance} is not in the game data", MapKind.Area, d.Area));
        for (int e = 0; e < m.Tables.Entrances.Count; e++)
        {
            int room = m.Tables.Entrances.Get(EventTables.E + "rooms", e);
            if (!Known(room))
                l.Add(new("Doors and exits", $"entrance:{e}:{room}", "An entrance to a room that is not there", $"{(mine ? Events.EntranceName(e) : "")}: it leads to room {room}, which the game data does not have", MapKind.Area, -1));
        }
        // ---- exits to no place: a room's way out to no room, or to no area
        for (int x = 0; x < m.Tables.Exits.Count; x++)
        {
            int room = m.Tables.Exits.Get("kExitDataRooms", x), area = m.Tables.Exits.Get(EventTables.X + "ScreenIndex", x);
            if (!Known(room)) l.Add(new("Doors and exits", $"exitroom:{x}:{room}", "A way out of a room that is not there", $"room {room}", MapKind.Area, area));
            else if (area >= 0xa0) l.Add(new("Doors and exits", $"exitarea:{x}:{area}", "A way out to no place", $"{RoomName(room)}: area {area}", MapKind.Room, room));
        }

        // ---- the rooms: chests without content, keys, sprites beyond the game's 16
        var rooms = Enumerable.Range(0, MapCatalog.RoomCount).Concat(mine ? MadeRooms() : Enumerable.Empty<int>()).ToList();
        var keyDoors = new Dictionary<int, int>();
        var keys = new Dictionary<int, int>();
        var bigDoors = new HashSet<int>();
        var bigKeys = new HashSet<int>();
        foreach (int room in rooms)
        {
            RoomShape shape;
            try { shape = m.Ro.Get(room); } catch (Exception) { continue; }
            int chests = Enumerable.Range(0, 3).Sum(k => shape.Objects[k].Count(RoomObjectBytes.IsChest));
            var contents = m.Rm.ChestsOf(room);
            if (chests > contents.Count)
                l.Add(new("Chests and keys", $"chest:{room}:{chests}:{contents.Count}", chests - contents.Count == 1 ? "A chest with nothing in it" : $"{chests - contents.Count} chests with nothing in them",
                    $"{RoomName(room)}: {chests} chest{(chests > 1 ? "s" : "")}, {contents.Count} with something in (click a chest on the map: its content)", MapKind.Room, room));
            var sprites = m.Rm.Sprites(room);
            int shown = sprites.Count(s => !s.IsOverlord && !s.IsKeyDrop);
            if (shown > 16) l.Add(new("Sprites", $"many:{room}", $"{shown} sprites in one room", $"{RoomName(room)}: the game keeps 16 at most (the others never come)", MapKind.Room, room));

            int dungeon = DungeonOf(room, mine);
            int faces = Enumerable.Range(0, 3).Sum(k => shape.Doors[k].Count(d => d.DoorType == RoomDoorType.SmallKey));
            int found = contents.Count(c => c.Item == (int)ReceiptId.SmallKey) + sprites.Count(s => s.IsKeyDrop || s.Type == kSmallKey)
                + m.Rm.Secrets(room).Count(s => OverworldPlaces.SecretSprite(s.Data) == kSmallKey);
            if (dungeon < 0)
            {
                if (found > 0) l.Add(new("Chests and keys", $"keyout:room:{room}:{found}", kKeyOutside, $"{RoomName(room)}: {kKeyAdvice}", MapKind.Room, room));
                if (faces > 0) l.Add(new("Chests and keys", $"lockout:{room}:{faces}", "A locked door outside a dungeon", $"{RoomName(room)}: {kKeyAdvice}", MapKind.Room, room));
                continue;
            }
            keyDoors[dungeon] = keyDoors.GetValueOrDefault(dungeon) + faces;
            keys[dungeon] = keys.GetValueOrDefault(dungeon) + found;
            if (Enumerable.Range(0, 3).Any(k => shape.Doors[k].Any(d => d.DoorType == RoomDoorType.BigKey)) || contents.Any(c => c.Big)) bigDoors.Add(dungeon);
            if (contents.Any(c => c.Item == (int)ReceiptId.BigKey)) bigKeys.Add(dungeon);
        }
        foreach (var (dungeon, faces) in keyDoors)
        {
            int doorsNeed = (faces + 1) / 2, have = keys.GetValueOrDefault(dungeon);
            if (doorsNeed > have)
                l.Add(new("Chests and keys", $"keys:{dungeon}:{doorsNeed - have}", "Fewer small keys than locked doors", $"{(mine ? DungeonName(dungeon) : "")}: {doorsNeed} locked doors, {have} keys (chests, pots, enemies)", MapKind.Room, FirstRoom(dungeon, mine)));
        }
        foreach (int dungeon in bigDoors.Where(d => !bigKeys.Contains(d)))
            l.Add(new("Chests and keys", $"bigkey:{dungeon}", "A big key door or big chest, and no big key", $"{(mine ? DungeonName(dungeon) : "")}: no chest holds its big key", MapKind.Room, FirstRoom(dungeon, mine)));

        // ---- the game's tables of blocks and torches almost full (the original's own fullness not said)
        int here = mine && _open?.Kind == MapKind.Room ? _open.Id : 0;
        if (m.Ro.FreeBlocks <= 2) l.Add(new("Tables", "blocks", "Few pushable blocks left", $"{m.Ro.FreeBlocks} free in the game's table of blocks (every room's)", MapKind.Room, here));
        if (m.Ro.FreeTorches <= 2) l.Add(new("Tables", "torches", "Few torches left", $"{m.Ro.FreeTorches} free in the game's table of torches (every room's)", MapKind.Room, here));

        if (!mine) return l;

        // ---- the ways made of events: the doorsteps, landings and transfers into a room
        var led = new Dictionary<string, List<int>>();
        void Leads(string map, string title, IEnumerable<EventCommand> commands)
        {
            foreach (int to in commands.Where(c => c.Op == "transfer" && c.Arg(0) == 2).Select(c => c.Arg(1)).Distinct())
            {
                if (!led.TryGetValue(map, out var ways)) led[map] = ways = new();
                ways.Add(to);
                if (Known(to)) continue;
                var (kind, id) = MapOfKey(map);
                l.Add(new("Doors and exits", $"transfer:{map}:{title}:{to}", "An event that leads to a room that is not there", $"{title}: it leads to room {to}, which the game data does not have", kind, id));
            }
            foreach (int to in commands.Where(c => c.Op == "transfer" && c.Arg(0) == 3).Select(c => c.Arg(1)).Distinct())
            {
                if (_project.Map(to) != null) continue;
                var (kind, id) = MapOfKey(map);
                l.Add(new("Doors and exits", $"transfermap:{map}:{title}:{to}", "An event that leads to a map that is not there", $"{title}: it leads to a map that is no longer in the project", kind, id));
            }
        }
        foreach (var ev in _book.Events) Leads(ev.Map, ev.Name.Length > 0 ? ev.Name : "An event", ev.Pages.SelectMany(p => p.Commands));
        foreach (var ev in _book.Common) Leads("", ev.Name.Length > 0 ? ev.Name : "A common event", ev.Commands);

        // ---- small keys given by an event where the game counts none
        foreach (var ev in _book.Events)
        {
            var (kind, id) = MapOfKey(ev.Map);
            if (kind == MapKind.Room && DungeonOf(id, true) >= 0) continue;
            if (ev.Pages.Any(p => p.Sprite == kSmallKey && p.GameBehavior || p.Commands.Any(c => c.Op == "keys" && c.Arg(0) > 0 || c.Op == "item" && c.Arg(0) == (int)ReceiptId.SmallKey)))
                l.Add(new("Chests and keys", $"keyout:event:{ev.Id}", kKeyOutside, $"{(ev.Name.Length > 0 ? ev.Name : "An event")}: {kKeyAdvice}", kind, id));
        }

        // ---- made rooms no way leads to
        var reached = new HashSet<int>();
        var todo = new Queue<int>(led.Where(w => !w.Key.StartsWith("room:")).SelectMany(w => w.Value));
        for (int e = 0; e < m.Tables.Entrances.Count; e++) todo.Enqueue(m.Tables.Entrances.Get(EventTables.E + "rooms", e));
        for (int s = 0; s < m.Tables.Starts.Count; s++) todo.Enqueue(m.Tables.Starts.Get(EventTables.S + "rooms", s));
        while (todo.Count > 0)
        {
            int r = todo.Dequeue();
            if (!reached.Add(r)) continue;
            foreach (var (_, to) in WaysOut(r)) todo.Enqueue(to);
            foreach (int to in led.GetValueOrDefault(EventBook.MapKey(true, r)) ?? new()) todo.Enqueue(to);
            // (a made room's doors: the rooms of its place with doors of their own)
            if (_places.Room(r) is { } br)
                foreach (var o in _places.Rooms.Where(x => x.Place == br.Place && x.Floor == br.Floor))
                    if (Enumerable.Range(0, 3).Any(k => m.Ro.Get(o.Id).Doors[k].Count > 0)) todo.Enqueue(o.Id);
        }
        foreach (int room in MadeRooms().Where(r => !reached.Contains(r)))
            l.Add(new("Rooms", $"alone:{room}", "A room no way leads to", $"{MapCatalog.Title(room)}: no entrance, stairs, hole or door reaches it (Links: K)", MapKind.Room, room));

        // ---- events that hold Link for ever: an Autorun page that never changes what started it
        string[] ends = { "switch", "variable", "selfswitch", "erase", "transfer", "exit" };
        foreach (var ev in _book.Events)
            for (int p = 0; p < ev.Pages.Count; p++)
            {
                var page = ev.Pages[p];
                if (page.Trigger != EventTrigger.Autorun || page.Commands.Any(c => ends.Contains(c.Op))) continue;
                var (kind, id) = MapOfKey(ev.Map);
                l.Add(new("Events", $"frozen:{ev.Id}:{p}", $"\"{(ev.Name.Length > 0 ? ev.Name : "An event")}\" holds Link for ever",
                    $"page {p + 1} runs by itself (Autorun) and never turns a switch, a variable or itself off, nor erases itself or takes Link away", kind, id));
            }
        return l;
    }

    private const int kSmallKey = (int)SpriteId.SmallKey;
    private const string kKeyOutside = "A small key outside a dungeon",
        kKeyAdvice = "the game counts small keys in dungeons only. Use a place of the kind Dungeon, or a switch in place of the key";

    private static (MapKind, int) MapOfKey(string key) =>
        key.StartsWith("room:") && int.TryParse(key[5..], System.Globalization.NumberStyles.HexNumber, null, out int r) ? (MapKind.Room, r)
        : key.StartsWith("area:") && int.TryParse(key[5..], System.Globalization.NumberStyles.HexNumber, null, out int a) ? (MapKind.Area, a)
        : key.StartsWith("map:") && int.TryParse(key[4..], System.Globalization.NumberStyles.HexNumber, null, out int m) ? (MapKind.Field, m) : (MapKind.Area, -1);

    // a room's dungeon: the game's (its floors' map), a made place's (1000 on), -1 none
    private int DungeonOf(int room, bool mine)
    {
        if (room < MapCatalog.RoomCount) return MapCatalog.FloorOf.TryGetValue(room, out var f) ? f.Dungeon : -1;
        return mine && PlaceOfRoom(room) is { Kind: BookKind.Dungeon } p ? 1000 + p.Id : -1;
    }

    private string DungeonName(int d) => d >= 1000 ? _places.Place(d - 1000)?.Name ?? "A dungeon" : MapCatalog.DungeonName(d);

    private int FirstRoom(int dungeon, bool mine) =>
        dungeon >= 1000 ? _places.Rooms.FirstOrDefault(r => r.Place == dungeon - 1000)?.Id ?? 0
        : MapCatalog.FloorOf.Where(kv => kv.Value.Dungeon == dungeon).Select(kv => kv.Key).DefaultIfEmpty(0).Min();

    // ---------------------------------------------------------------- sprites whose pictures their room does not load

    // each room's sprite types (not overlords, not key drops)
    private Dictionary<int, List<int>> RoomTypes()
    {
        var d = new Dictionary<int, List<int>>();
        foreach (int room in Enumerable.Range(0, MapCatalog.RoomCount).Concat(MadeRooms()))
            d[room] = _rm.Sprites(room).Where(s => !s.IsOverlord && !s.IsKeyDrop).Select(s => (int)s.Type).Distinct().ToList();
        return d;
    }

    private readonly Dictionary<int, (int Slot, int Sheet)[]> _needs = new();

    // what each sprite type takes from a graphics set's four slots (its first picture as the game draws it where it lives)
    private async Task<Dictionary<int, List<int>>> SpriteNeeds(Dictionary<int, List<int>> rooms)
    {
        var types = rooms.Values.SelectMany(t => t).Distinct().Where(t => !_needs.ContainsKey(t)).ToList();
        if (types.Count > 0)
            await GameEngine.Run(() =>
            {
                foreach (int t in types)
                {
                    try
                    {
                        var f = Game.Sprites[(SpriteId)t].Pictures.Frame(0);
                        _needs[t] = f == null ? Array.Empty<(int, int)>() : f.Pieces.Select(p => (p.Char & 0x1ff) >> 6).Where(b => b >= 4 && b < 8 && f.BlockSheets.Length > b)
                            .Select(b => (b - 4, f.BlockSheets[b])).Distinct().ToArray();
                    }
                    catch (Exception) { _needs[t] = Array.Empty<(int, int)>(); }
                }
                return true;
            });
        return rooms;
    }

    // the sprites a room's graphics set lacks, against the game data it was made from: only rooms the maker changed
    private IEnumerable<Problem> GraphicsProblems(Dictionary<int, List<int>> rooms)
    {
        Dictionary<int, List<int>> before = null;
        Func<int, int> setBefore = null;
        try
        {
            var f = new GameDataFile(OriginalDataPath() ?? _data.DataPath);
            var rm = new RoomEvents(f);
            var props = new MapProperties(f);
            before = Enumerable.Range(0, MapCatalog.RoomCount).ToDictionary(r => r, r => rm.Sprites(r).Where(s => !s.IsOverlord && !s.IsKeyDrop).Select(s => (int)s.Type).Distinct().ToList());
            setBefore = r => props.Header(r)[3] + 0x40;
        }
        catch (Exception) { }
        foreach (var (room, types) in rooms)
        {
            int set = _props.Header(room)[3] + 0x40;
            if (set >= SpriteSetsModel.Count) continue;
            var slots = _sets.Sets[set];
            var lacking = types.Where(t => _needs.TryGetValue(t, out var n) && n.Any(x => slots[x.Slot] != 0 && slots[x.Slot] != x.Sheet)).ToList();
            // (the same sprites in the same set as the original game: the game's own way, left alone)
            if (before != null && before.TryGetValue(room, out var was) && setBefore(room) == set) lacking = lacking.Where(t => !was.Contains(t)).ToList();
            if (lacking.Count == 0) continue;
            int r = room;
            yield return new Problem("Sprites", $"gfx:{room}", "Sprites drawn with the wrong pictures",
                $"{MapCatalog.Title(room)}: its graphics set lacks the pictures of {string.Join(", ", lacking.Select(t => Events.SpriteName(t)))}" + (SetFor(types, room) is int good ? $" (Fix: the sprites' graphics {SetWords(good)})" : " (no graphics set has them all: take one away)"),
                MapKind.Room, room, SetFor(types, room) is int g ? () => FixGraphics(r, g) : null);
        }
    }

    // a rooms' graphics set (64-143) with every picture these sprites take, the room's own first
    private int? SetFor(List<int> types, int room)
    {
        var want = types.SelectMany(t => _needs.GetValueOrDefault(t) ?? Array.Empty<(int, int)>()).Distinct().ToList();
        if (want.GroupBy(x => x.Slot).Any(g => g.Count() > 1)) return null;
        int own = _props.Header(room)[3] + 0x40;
        foreach (int s in new[] { own }.Concat(Enumerable.Range(0x40, SpriteSetsModel.Count - 0x40)))
            if (s < SpriteSetsModel.Count && want.All(x => _sets.Sets[s][x.Slot] == x.Sheet)) return s == own ? null : s;
        return null;
    }

    // a rooms' graphics set in words: the rooms that use it
    private string SetWords(int set)
    {
        var rooms = Enumerable.Range(0, MapCatalog.RoomCount).Where(r => _props.Header(r)[3] + 0x40 == set).Select(MapCatalog.Title).Where(t => !t.StartsWith("Room ")).Take(2).ToList();
        return rooms.Count == 0 ? $"of an unused set ({set - 0x40})" : ChoiceWords.Like(rooms).ToLowerInvariant()[..4] + ChoiceWords.Like(rooms)[4..];
    }

    private async Task FixGraphics(int room, int set)
    {
        var step = Begin($"{MapCatalog.Title(room)}: the sprites' graphics {SetWords(set)}", new[] { "props" });
        var h = _props.Header(room);
        h[3] = (byte)(set - 0x40);
        _props.SetHeader(room, h);
        End(step);
        _drawn.Remove((MapKind.Room, room));
        if (_open?.Kind == MapKind.Room && _open.Id == room) await Open(_open);
    }
}
