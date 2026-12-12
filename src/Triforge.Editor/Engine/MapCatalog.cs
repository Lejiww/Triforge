using Triforge.Api;
using Triforge.ZeldaGame;

namespace Triforge.Editor.Engine;

/// <summary>What a map of the tree is: a folder, an overworld area, a room, or an outdoor map of the project's own
/// (any size, made in the editor: zelda3_world.json; its Id the book's map id).</summary>
public enum MapKind { Folder, Area, Room, Field }

/// <summary>A line of the map tree: a folder of maps, or a map the editor opens.</summary>
public sealed class MapNode
{
    public string Name { get; init; }
    public MapKind Kind { get; init; }
    /// <summary>The area (0x00-0x9F), the room (0x000-0x127), the project's map (its id in the book), or the project's folder (its id in the book).</summary>
    public int Id { get; init; }
    /// <summary>A folder of the project's own map tree (Id: its id in the book).</summary>
    public bool OwnFolder { get; init; }
    public List<MapNode> Children { get; } = new();
    /// <summary>The place made in the editor it is part of (a dungeon, house or cave of the game data's own; 0: the game's).</summary>
    public int Place { get; init; }
    /// <summary>The folder it is in (the status line says where the map is).</summary>
    public MapNode Parent { get; set; }
    public override string ToString() => Name;

    public MapNode Add(MapNode child) { child.Parent = this; Children.Add(child); return child; }

    /// <summary>No map (a change of the whole game data: names, common events, the database).</summary>
    public static readonly MapNode None = new() { Name = "", Kind = MapKind.Folder };

    /// <summary>Changed since the last save (a dot after its name in the tree).</summary>
    public bool Changed
    {
        get => _changed;
        set => _changed = value;
    }
    private bool _changed;

    /// <summary>Its name in the tree, with its dot when changed.</summary>
    public string Label => Changed ? Name + "  \u25CF" : Name;


    /// <summary>"Light World > Kakariko Village".</summary>
    public string Path => Parent == null || Parent.Parent == null ? Name : $"{Parent.Path} > {Name}";
}

/// <summary>
/// Every map of the game, as the tree shows them (RPG Maker's map tree): the Light World's and the Dark World's areas
/// (a large area once, its four screens together), the special areas, each dungeon floor by floor (the rooms of the
/// game's own dungeon map, its floors named as the game names them: B2, B1, 1F...), the houses and caves by the
/// entrance that leads there, and the rooms no entrance or dungeon map names.
/// </summary>
public static class MapCatalog
{
    /// <summary>The special areas the game plays in (the large Zora's Domain once): the Master Sword's grove, Zora's
    /// Domain, the Triforce's room.</summary>
    public static readonly int[] SpecialAreas = { 0x80, 0x81, 0x88 };
    /// <summary>Their screens (Zora's Domain is four).</summary>
    public static readonly int[] SpecialScreens = { 0x80, 0x81, 0x82, 0x89, 0x8a, 0x88 };
    private static readonly string[] kSpecialNames = { "Master Sword's Grove", "Zora's Domain", "Triforce Room" };

    private static readonly string[] kDungeons =
    {
        "Hyrule Castle Sewers", "Hyrule Castle", "Eastern Palace", "Desert Palace", "Agahnim's Tower", "Swamp Palace",
        "Palace of Darkness", "Misery Mire", "Skull Woods", "Ice Palace", "Tower of Hera", "Thieves' Town",
        "Turtle Rock", "Ganon's Tower",
    };
    // the game's dungeon map (Messaging's kDungMap_Tab5): low nibble the floors under 1F, high nibble 1F and above
    private static readonly ushort[] kFloors = { 0x21, 0x23, 0x20, 0x21, 0x70, 0x12, 0x11, 0x212, 2, 0x217, 0x160, 0x12, 0x113, 0x171 };
    // the order of the game's story, as the tree lists them
    private static readonly int[] kDungeonOrder = { 1, 0, 2, 3, 10, 4, 6, 5, 8, 11, 9, 7, 12, 13 };

    public const int RoomCount = 0x128;

    public static bool IsLarge(int area) =>
        area < 0x80 ? Assets.GetAssetU8(Assets.kOverworldMapIsSmall_idx, area & 0x3f) == 0 : area == 0x81;

    /// <summary>The game area's name: a large one without its corner (Lake Hylia, not Lake Hylia NW).</summary>
    public static string AreaName(int area)
    {
        if (OwnName?.Invoke(area) is { Length: > 0 } own) return own;
        return GameAreaName(area);
    }

    /// <summary>The game data's own area names (the database's), null: the game's.</summary>
    public static Func<int, string> OwnName;

    /// <summary>The game's name of an area.</summary>
    public static string GameAreaName(int area)
    {
        int s = Array.IndexOf(SpecialAreas, area);
        if (s >= 0) return kSpecialNames[s];
        if ((uint)area >= GameNames.Areas.Length) return "Special area";
        string n = GameNames.Areas[area];
        foreach (var c in new[] { " NW", " NE", " SW", " SE" })
            if (n.EndsWith(c)) return IsLarge(area) ? n[..^3] : n[..^3] + c switch { " NW" => " (north-west)", " NE" => " (north-east)", " SW" => " (south-west)", _ => " (south-east)" };
        return n;
    }

    /// <summary>The tree, built from the game data loaded (call on the engine's thread).</summary>
    public static List<MapNode> Build()
    {
        var roots = new List<MapNode>();
        var light = new MapNode { Name = "Light World", Kind = MapKind.Folder };
        var dark = new MapNode { Name = "Dark World", Kind = MapKind.Folder };
        // a large area once: its top left screen (the screens read row by row, a large one's other three skipped)
        var covered = new HashSet<int>();
        for (int a = 0; a < 0x80; a++)
        {
            if (covered.Contains(a)) continue;
            if (IsLarge(a))
                foreach (int q in new[] { a + 1, a + 8, a + 9 }) covered.Add(q);
            (a < 0x40 ? light : dark).Add(new MapNode { Name = AreaName(a), Kind = MapKind.Area, Id = a });
        }
        Sort(light);
        Sort(dark);
        var special = new MapNode { Name = "Special Areas", Kind = MapKind.Folder };
        foreach (int a in SpecialAreas)
            special.Add(new MapNode { Name = AreaName(a), Kind = MapKind.Area, Id = a });
        roots.Add(light);
        roots.Add(dark);
        roots.Add(special);

        var listed = new HashSet<int>();
        RoomTitles.Clear();
        FloorOf.Clear();
        var entranceOf = new Dictionary<int, string>();
        for (int e = 0; e < GameNames.Entrances.Length; e++)
        {
            int r = Assets.GetAssetU16(Assets.kEntranceData_rooms_idx, e);
            if (r < RoomCount) entranceOf.TryAdd(r, Clean(GameNames.Entrances[e]));
        }
        var dungeons = new MapNode { Name = "Dungeons", Kind = MapKind.Folder };
        foreach (int d in kDungeonOrder)
        {
            var dn = dungeons.Add(new MapNode { Name = kDungeons[d], Kind = MapKind.Folder });
            var layout = Assets.kDungMap_FloorLayout(d);
            int floors = (int)layout.size / 25;
            int under = kFloors[d] & 0xf;
            // top floor first, as the game's dungeon map lists them
            for (int f = floors - 1; f >= 0; f--)
            {
                int floor = f - under;
                var fn = new MapNode { Name = floor < 0 ? $"B{-floor}" : $"{floor + 1}F", Kind = MapKind.Folder };
                var seen = new HashSet<int>();
                var used = new Dictionary<string, int>();
                for (int i = 0; i < 25; i++)
                {
                    int r = layout.ptr[layout.offset + f * 25 + i];
                    if (r == 0xf || !seen.Add(r)) continue;
                    listed.Add(r);
                    FloorOf[r] = (d, floor);
                    string name = RoomName(r, entranceOf) ?? (ContentName(r) is { } c ? $"{c} ({PlaceName(i)[..^5].ToLowerInvariant()})" : PlaceName(i));
                    used[name] = used.TryGetValue(name, out int k) ? k + 1 : 1;
                    if (used[name] > 1) name += " " + used[name];
                    fn.Add(new MapNode { Name = name, Kind = MapKind.Room, Id = r });
                    RoomTitles[r] = $"{kDungeons[d]} {fn.Name}, {name}";
                }
                if (fn.Children.Count > 0) dn.Add(fn);
            }
        }
        roots.Add(dungeons);

        // houses and caves: the room each of the game's entrances leads to, named after the entrance
        var houses = new MapNode { Name = "Houses & Caves", Kind = MapKind.Folder };
        var byRoom = new Dictionary<int, string>();
        for (int e = 0; e < GameNames.Entrances.Length; e++)
        {
            int r = Assets.GetAssetU16(Assets.kEntranceData_rooms_idx, e);
            if (r >= RoomCount || listed.Contains(r) || byRoom.ContainsKey(r)) continue;
            byRoom[r] = Clean(GameNames.Entrances[e]);
        }
        foreach (var (r, name) in byRoom.OrderBy(p => p.Value, StringComparer.OrdinalIgnoreCase))
        {
            listed.Add(r);
            houses.Add(new MapNode { Name = name, Kind = MapKind.Room, Id = r });
            RoomTitles[r] = name;
        }
        roots.Add(houses);

        // every other room of the game (reached by stairs, holes, or unused)
        var others = new MapNode { Name = "Other Rooms", Kind = MapKind.Folder };
        var reached = WaysInto();
        for (int r = 0; r < RoomCount; r++)
            if (!listed.Contains(r))
            {
                // named by what is in it, else by the room whose stairs or hole lead to it
                string name = RoomName(r, entranceOf)
                    ?? (reached.TryGetValue(r, out var from) && RoomTitles.TryGetValue(from.Room, out var t) ? $"{from.Way} from {t}" : $"Room {r}");
                others.Add(new MapNode { Name = name, Kind = MapKind.Room, Id = r });
                RoomTitles[r] = name;
            }
        // the rooms named by what is in them first, then the others by number
        var sorted = others.Children.OrderBy(c => c.Name.StartsWith("Room ") ? 1 : 0).ThenBy(c => c.Name.StartsWith("Room ") ? c.Id.ToString("D4") : c.Name, StringComparer.OrdinalIgnoreCase).ToList();
        others.Children.Clear();
        others.Children.AddRange(sorted);
        roots.Add(others);
        // the game itself at the top, as RPG Maker's project
        var game = new MapNode { Name = "A Link to the Past", Kind = MapKind.Folder };
        foreach (var r in roots) game.Add(r);
        return new List<MapNode> { game };
    }

    /// <summary>A dungeon's name (its number in the game's tables).</summary>
    /// <summary>
    /// Whether the game shows a room of its own in the dark world (the save's world, kept as Link goes in: the dark world's
    /// dungeons, the houses and caves entered from a dark world area): its pots are skulls there (RoomDraw_SinglePot).
    /// </summary>
    public static bool IsDarkWorldRoom(int room)
    {
        if (room < 0 || room >= RoomCount) return false;
        if (FloorOf.TryGetValue(room, out var f)) return f.Dungeon is 5 or 6 or 7 or 8 or 9 or 11 or 12 or 13;
        int count = (int)Assets.GetAssetSize(Assets.kOverworld_Entrance_Pos_idx) / 2;
        for (int i = 0; i < count; i++)
            if (Assets.GetAssetU16(Assets.kOverworld_Entrance_Area_idx, i) is >= 0x40 and < 0x80
                && Assets.GetAssetU16(Assets.kEntranceData_rooms_idx, Assets.GetAssetU8(Assets.kOverworld_Entrance_Id_idx, i)) == room)
                return true;
        return false;
    }

    public static string DungeonName(int dungeon) => dungeon >= 0 && dungeon < kDungeons.Length ? kDungeons[dungeon]
        : PlaceNames.TryGetValue(dungeon, out var n) ? n : $"Dungeon {dungeon}";

    /// <summary>The places made in the editor, by their number on the plan (0x100 + their id): their names.</summary>
    public static readonly Dictionary<int, string> PlaceNames = new();

    /// <summary>Each room's name in full ("Eastern Palace 1F, Big chest room"), for what leads to it.</summary>
    public static readonly Dictionary<int, string> RoomTitles = new();

    /// <summary>The dungeon and floor (0 = 1F, -1 = B1...) of each room of the game's dungeon maps.</summary>
    public static readonly Dictionary<int, (int Dungeon, int Floor)> FloorOf = new();

    /// <summary>
    /// The rooms a room's stairs and hole really lead to. The room's header holds four stairs' rooms and a hole's room
    /// whether it has them or not; a stairs' room is kept when its own stairs lead back here, or when it is on the floor
    /// above or below in the same dungeon; a hole's when it is lower in the same dungeon.
    /// </summary>
    public static List<(string Way, int Room)> RealWays(int room)
    {
        var d = Triforge.Api.Game.World.Rooms[room].Original;
        var r = new List<(string, int)>();
        bool Mapped(int a, out (int Dungeon, int Floor) f) => FloorOf.TryGetValue(a, out f);
        for (int i = 0; i < 4; i++)
        {
            int to = (int)d.StairDestination(i);
            if (to <= 0 || to == room || to >= RoomCount || r.Any(w => w.Item2 == to)) continue;
            var back = Triforge.Api.Game.World.Rooms[to].Original;
            bool mutual = Enumerable.Range(0, 4).Any(k => (int)back.StairDestination(k) == room);
            bool next = Mapped(room, out var a) && Mapped(to, out var b) && a.Dungeon == b.Dungeon && Math.Abs(a.Floor - b.Floor) == 1;
            if (mutual || next) r.Add(("Stairs", to));
        }
        int hole = (int)d.HoleDestination;
        if (hole > 0 && hole != room && hole < RoomCount && Mapped(room, out var h1) && Mapped(hole, out var h2) && h1.Dungeon == h2.Dungeon && h2.Floor < h1.Floor)
            r.Add(("Hole", hole));
        return r;
    }

    /// <summary>A room's name in full, or "Room n".</summary>
    public static string Title(int room) => RoomTitles.TryGetValue(room, out var t) ? t : $"Room {room}";

    private static readonly HashSet<int> kBosses = new()
    {
        (int)SpriteId.ArmosKnight, (int)SpriteId.Lanmolas, (int)SpriteId.Moldorm, (int)SpriteId.HelmasaurKing, (int)SpriteId.Arrghus,
        (int)SpriteId.Mothula, (int)SpriteId.Kholdstare, (int)SpriteId.Vitreous, (int)SpriteId.Agahnim,
    };

    /// <summary>
    /// A room's name from what it holds: the entrance that leads to it, else its boss ("Moldorm's lair"), else its
    /// big chest, else its chests' contents ("Chest: map"); null when it holds none of these.
    /// </summary>
    private static string RoomName(int r, Dictionary<int, string> entranceOf)
    {
        if (entranceOf.TryGetValue(r, out var e)) return e;
        var d = Triforge.Api.Game.World.Rooms[r].Original;
        foreach (var sp in d.Sprites)
        {
            if (sp.B0 >= 0xfd) continue;
            if (kBosses.Contains(sp.Type)) return Events.SpriteName(sp.Type) + "'s lair";
            if (Events.SpriteName(sp.Type).StartsWith("Trinexx", StringComparison.Ordinal)) return "Trinexx's lair";
            if (Events.SpriteName(sp.Type).StartsWith("Blind", StringComparison.Ordinal)) return "Blind's lair";
        }
        bool big = d.Objects.SelectMany(l => l).Any(o => o.B2 >= 0xf8 && o.B0 < 0xfc && ((o.B2 - 0xf8) << 4 | (o.B1 & 3) << 2 | (o.B0 & 3)) == 0x31);
        if (big) return "Big chest room";
        if (d.Chests.Count == 1) return "Chest: " + Events.ItemName(d.Chests[0].Item).ToLowerInvariant();
        if (d.Chests.Count > 1) return "Chests: " + string.Join(", ", d.Chests.Select(c => Events.ItemName(c.Item).ToLowerInvariant()));
        return null;
    }

    /// <summary>
    /// What an unnamed room is about: its puzzle (the game's tags: "Torch room", "Block puzzle"...), else its enemies
    /// ("Stalfos room"), else null.
    /// </summary>
    private static string ContentName(int r)
    {
        var d = Triforge.Api.Game.World.Rooms[r].Original;
        foreach (var tag in new[] { d.Tag1, d.Tag2 })
        {
            string t = tag.ToString();
            string w = t switch
            {
                _ when t.StartsWith("LightTorches") => "Torch room",
                _ when t.StartsWith("MoveBlock") || t == "KillToMoveBlockSE" => "Block puzzle",
                "PullLeverToOpen" or "LeverBombsWall" => "Lever room",
                "SwitchHoldToOpen" or "SwitchToggleToOpen" or "SwitchBombsWall" => "Switch room",
                _ when t.Contains("Water") => "Water room",
                _ when t.StartsWith("SecretWall") => "Secret wall room",
                _ when t.Contains("Holes") => "Holes room",
                _ when t.StartsWith("KillFor") || t == "ClearQuadrantForChest" || t == "ClearRoomForChest" => "Fight for a chest",
                _ when t.StartsWith("KillToOpen") || t is "ClearQuadrantToOpen" or "ClearRoomToOpen" or "KillToClearLevel" => "Fight room",
                _ => null,
            };
            if (w != null) return w;
        }
        var enemy = d.Sprites.Where(sp => sp.B0 < 0xfd && (sp.B1 & 0xe0) != 0xe0).GroupBy(sp => sp.Type).OrderByDescending(g => g.Count()).FirstOrDefault();
        if (enemy == null) return null;
        string name = Events.SpriteName(enemy.Key);
        return name == "A sprite" ? null : name + " room";
    }

    /// <summary>A room's place on its floor of the game's dungeon map (5 x 5): "North-west room".</summary>
    private static string PlaceName(int i)
    {
        int row = i / 5, col = i % 5;
        string ns = row < 2 ? "North" : row > 2 ? "South" : "", we = col < 2 ? "west" : col > 2 ? "east" : "";
        string w = ns.Length > 0 && we.Length > 0 ? $"{ns}-{we}" : ns.Length > 0 ? ns : we.Length > 0 ? char.ToUpperInvariant(we[0]) + we[1..] : "Middle";
        return w + " room";
    }

    /// <summary>The rooms the game's stairs and holes lead to, with the first room that leads there.</summary>
    private static Dictionary<int, (int Room, string Way)> WaysInto()
    {
        var r = new Dictionary<int, (int, string)>();
        for (int room = 0; room < RoomCount; room++)
            foreach (var (way, to) in RealWays(room))
                r.TryAdd(to, (room, way == "Hole" ? "Under the hole" : "Stairs"));
        return r;
    }

    /// <summary>"Kakariko Elder's House West" stays; the entrance's side words that only say which door are kept.</summary>
    private static string Clean(string entrance) => entrance;

    private static void Sort(MapNode folder)
    {
        var sorted = folder.Children.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToList();
        folder.Children.Clear();
        folder.Children.AddRange(sorted);
    }
}
