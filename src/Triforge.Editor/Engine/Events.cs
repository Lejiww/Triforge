using System.Text;
using Triforge.Api;
using Triforge.ZeldaGame;

namespace Triforge.Editor.Engine;

/// <summary>What an event of a map is (its colour and letter on the map).</summary>
public enum EventKind { Entrance, Hole, Exit, Sprite, Chest, Secret, Door, Start, GameStart, Script, Travel, Grave, Gate }

/// <summary>One of the story's gates (GameState.Gates: a StoryRule), where it stands on the map.</summary>
public sealed record GateRef(Triforge.Api.StoryRule Rule);

/// <summary>Where a new game starts on a map of the project's own (zelda3_world.json).</summary>
public sealed record FieldStartRef;
/// <summary>An exit of the game's table (kExitData: its row).</summary>
public sealed record ExitRef(int Index);
/// <summary>An entrance of the game's table (kEntranceData: its number), where Link comes into a room.</summary>
public sealed record EntranceRef(int Entrance);
/// <summary>One of the game's starting points (kStartingPoint: its row).</summary>
public sealed record StartRef(int Index);
/// <summary>Where the bird puts Link (kBirdTravel: its row - a flute's place, the pyramid, a whirlpool's end).</summary>
public sealed record BirdRef(int Row);
/// <summary>A gravestone Link moves (the database's list, else the game's: its place in it).</summary>
public sealed record GraveRef(int Index);
/// <summary>A door of a room (its layer's list, its place in it).</summary>
public sealed record DoorRef(int Layer, int Index);

/// <summary>
/// An event of a map, as RPG Maker's event layer shows them: the middle of what it is on the map (pixels: a door's
/// middle, a hole's, Link's body for where he comes out), its cell (16 x 16: where it is chosen), its kind, its name,
/// what it is in words, and the map it leads to (a room, an area), if any.
/// </summary>
public sealed record MapEvent(EventKind Kind, int Px, int Py, string Title, string Detail, MapKind ToKind = MapKind.Folder, int To = -1)
{
    public int X => Px / 16;
    public int Y => Py / 16;
    public bool Leads => To >= 0;
    /// <summary>What it is in the editor's model of the game data (an OverworldSprite, OverworldSecret, OverworldDoor), when it can be changed.</summary>
    public object Source { get; init; }
}

/// <summary>
/// The events of the game's maps, read from the game data loaded (call on the engine's thread):
/// an overworld area's entrances (kOverworld_Entrance_*: where each door, cave or stairs is, the room it leads to),
/// holes (kFallHole_*), the places Link comes out of rooms (kExitData_*), its sprites (kOverworldSprites, the world's
/// middle step: after the castle, before the tower), the secrets under its bushes and rocks (kOverworldSecrets);
/// a room's sprites, chests and their contents, pots' secrets, doors (and the room each leads to), where Link comes in
/// from outside, its stairs and hole (the room's header).
/// </summary>
public static class Events
{
    // the overworld's sprites of the world's middle step (the game's lists: 0 the beginning, 1 the first part, 2 the second)
    public const int SpriteStep = 1;

    /// <summary>A name of the game's (an enum's) in words: "ArmosKnight" is "Armos knight".</summary>
    public static string Words(string id)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < id.Length; i++)
        {
            char c = id[i];
            if (i > 0 && (char.IsUpper(c) && !char.IsUpper(id[i - 1]) || char.IsDigit(c) && !char.IsDigit(id[i - 1]))) sb.Append(' ').Append(char.ToLowerInvariant(c));
            else sb.Append(c);
        }
        return sb.ToString();
    }

    /// <summary>An overlord (the rooms' invisible makers of sprites) in words, by the game's number (Overlord_ExecuteSingle).</summary>
    public static string OverlordName(int type) => type switch
    {
        1 => "Target of the cannons", 2 => "Cannons all around the room", 3 => "Cannon from above", 4 => "Stalfos that keep coming",
        5 => "Stalfos falling from the ceiling", 6 or 26 => "Snakes from a wrong switch", 7 => "Moving floor", 8 => "Blobs that keep coming",
        9 => "Wallmasters from the ceiling", >= 10 and <= 15 => $"Falling floor squares ({(type - 9)})", >= 16 and <= 19 => $"Pirogusu from the wall ({type - 15})",
        20 => "Flying floor tiles", 21 => "Wizzrobes that keep coming", 22 => "Zoros from a hole", 23 => "Pot trap", 24 => "Invisible Stalfos",
        25 => "Armos knights' dance", _ => "A sprite maker",
    };

    /// <summary>Every overlord, for a list.</summary>
    public static List<(int, string)> OverlordChoices => Enumerable.Range(1, 0x1a).Select(t => (t, OverlordName(t))).ToList();

    /// <summary>What a secret's code is, in words.</summary>
    public static string SecretName(int code) => code switch
    {
        0 => "Nothing",
        4 => "A random item",
        0x80 => "A hole opens",
        0x82 => "A warp to the other world",
        0x84 => "A staircase down",
        0x86 => "A cave mouth a bomb opens",
        0x88 => "A switch",
        >= 1 and <= 21 => OverworldPlaces.SecretSprite(code) is > 0 and var s ? SpriteName(s) : "Nothing",
        _ => "Something",
    };

    public static string SpriteName(int type) => Enum.IsDefined((SpriteId)type) ? Words(((SpriteId)type).ToString()) : "A sprite";
    public static string ItemName(ReceiptId id) => Enum.IsDefined(id) ? Words(id.ToString()) : "An item";
    public static string EntranceName(int e) => (uint)e < GameNames.Entrances.Length ? GameNames.Entrances[e] : $"New entrance {e}";

    /// <summary>One of the game's starting points (kStartingPoint's rows: the house, the sanctuary, the mountain's cave...).</summary>
    public static string StartName(int i) => $"Starting point {i + 1}";

    // an entrance's place is the map16 tile Link's upper body is in at the door's left (Overworld_UseEntrance: his
    // place + 7 down): the door itself is under it, two tiles wide; its middle
    public static int DoorPx(int x) => x * 16 + 16;
    public static int DoorPy(int y) => y * 16 + 24;

    private static int[] ScreensOf(int area) => OverworldMaps.ScreensOf(area, MapCatalog.IsLarge(area));

    /// <summary>
    /// An overworld area's events (cells of its map: 16-pixel tiles from its top left): its entrances, holes, sprites
    /// (of the world's step <paramref name="step"/>) and secrets from the editor's <paramref name="model"/> (as changed),
    /// the ways out of rooms from the game data loaded.
    /// </summary>
    public static List<MapEvent> OfArea(int area, Func<int, string> roomName, OverworldPlaces model, int step = SpriteStep, EventTables tables = null)
    {
        var list = new List<MapEvent>();
        int n = MapCatalog.IsLarge(area) ? 64 : 32;
        bool Inside(int x, int y) => x >= 0 && y >= 0 && x < n && y < n;
        int RoomOf(int e) => tables != null && e < tables.Entrances.Count ? tables.Entrances.Get(EventTables.E + "rooms", e) : Assets.GetAssetU16(Assets.kEntranceData_rooms_idx, e);
        foreach (var d in model.Entrances.Where(d => d.Area == area && Inside(d.X, d.Y)))
        {
            int room = RoomOf(d.Entrance);
            list.Add(new MapEvent(EventKind.Entrance, DoorPx(d.X), DoorPy(d.Y), EntranceName(d.Entrance), "Leads to " + roomName(room), MapKind.Room, room) { Source = d });
        }
        foreach (var d in model.Holes.Where(d => d.Area == area && Inside(d.X, d.Y)))
        {
            int room = RoomOf(d.Entrance);
            list.Add(new MapEvent(EventKind.Hole, d.X * 16 + 16, d.Y * 16 + 16, "Hole: " + EntranceName(d.Entrance), "Falls into " + roomName(room), MapKind.Room, room) { Source = d });
        }
        list.AddRange(ExitsOf(area, roomName, tables));
        foreach (var s in model.Sprites(area, step).Where(s => Inside(s.X, s.Y)))
            list.Add(new MapEvent(EventKind.Sprite, s.X * 16 + 8, s.Y * 16 + 8, SpriteName(s.Type), "A sprite of the area") { Source = s });
        foreach (var s in model.Secrets(area).Where(s => Inside(s.X, s.Y)))
            list.Add(new MapEvent(EventKind.Secret, s.X * 16 + 8, s.Y * 16 + 8, Events.SecretName((int)s.What), "Under a bush, a rock or the ground") { Source = s });
        return list;
    }

    /// <summary>The same events read straight from the game data loaded, as the game reads them (the self test's check).</summary>
    public static List<MapEvent> OfAreaInTheGame(int area, Func<int, string> roomName, int step = SpriteStep)
    {
        var list = new List<MapEvent>();
        int n = MapCatalog.IsLarge(area) ? 64 : 32;
        bool Inside(int x, int y) => x >= 0 && y >= 0 && x < n && y < n;

        // doors, caves and stairs into rooms (the map16 grid's byte offsets, 64 tiles to a row)
        int count = (int)Assets.GetAssetSize(Assets.kOverworld_Entrance_Pos_idx) / 2;
        for (int i = 0; i < count; i++)
        {
            if (Assets.GetAssetU16(Assets.kOverworld_Entrance_Area_idx, i) != area) continue;
            int pos = Assets.GetAssetU16(Assets.kOverworld_Entrance_Pos_idx, i) / 2;
            int e = Assets.GetAssetU8(Assets.kOverworld_Entrance_Id_idx, i);
            int room = Assets.GetAssetU16(Assets.kEntranceData_rooms_idx, e);
            if (Inside(pos % 64, pos / 64))
                list.Add(new MapEvent(EventKind.Entrance, DoorPx(pos % 64), DoorPy(pos / 64), EntranceName(e), "Leads to " + roomName(room), MapKind.Room, room));
        }
        count = (int)Assets.GetAssetSize(Assets.kFallHole_Pos_idx) / 2;
        for (int i = 0; i < count; i++)
        {
            if (Assets.GetAssetU16(Assets.kFallHole_Area_idx, i) != area) continue;
            int pos = Assets.GetAssetU16(Assets.kFallHole_Pos_idx, i) / 2;
            int e = Assets.GetAssetU8(Assets.kFallHole_Entrances_idx, i);
            int room = Assets.GetAssetU16(Assets.kEntranceData_rooms_idx, e);
            if (Inside(pos % 64, pos / 64))
                list.Add(new MapEvent(EventKind.Hole, pos % 64 * 16 + 16, pos / 64 * 16 + 16, "Hole: " + EntranceName(e), "Falls into " + roomName(room), MapKind.Room, room));
        }
        list.AddRange(ExitsOf(area, roomName));
        AddSpritesAndSecrets(list, area, step, Inside);
        return list;
    }

    // where Link comes out of rooms (world pixels; the area's top left at its screen's place in the world's 8 x 8)
    private static List<MapEvent> ExitsOf(int area, Func<int, string> roomName, EventTables tables = null)
    {
        var list = new List<MapEvent>();
        int n = MapCatalog.IsLarge(area) ? 64 : 32;
        bool Inside(int x, int y) => x >= 0 && y >= 0 && x < n && y < n;
        var screens = ScreensOf(area);
        var t = tables?.Exits;
        int exits = t?.Count ?? (int)Assets.GetAssetSize(Assets.kExitDataRooms_idx) / 2;
        int Get(string col, int idx, int k) => t != null ? t.Get(col, k) : col switch
        {
            "kExitData_ScreenIndex" => Assets.GetAssetU8(idx, k),
            _ => Assets.GetAssetU16(idx, k),
        };
        for (int k = 0; k < exits; k++)
        {
            int s = Get("kExitData_ScreenIndex", Assets.kExitData_ScreenIndex_idx, k);
            if (s >= 0x80 || !screens.Contains(s)) continue;
            int a = area & 0x3f;
            // Link's place is his top left: where he stands (his feet) 8 right, 20 down
            int px = Get("kExitData_XCoord", Assets.kExitData_XCoord_idx, k) - (a & 7) * 512 + 8;
            int py = Get("kExitData_YCoord", Assets.kExitData_YCoord_idx, k) - (a >> 3) * 512 + 20;
            int x = px >> 4, y = py >> 4;
            int room = Get("kExitDataRooms", Assets.kExitDataRooms_idx, k);
            if (room >= MapCatalog.RoomCount) continue;   // the game's special ways (the bird, the end, unused)
            if (Inside(x, y))
                list.Add(new MapEvent(EventKind.Exit, px, py, "Way out of " + roomName(room), "Link comes out here", MapKind.Room, room) { Source = t != null ? new ExitRef(k) : null });
        }
        return list;
    }

    private static void AddSpritesAndSecrets(List<MapEvent> list, int area, int step, Func<int, int, bool> Inside)
    {
        // sprites (y, x, type; 0xff ends the list)
        if (area < 0x90)
        {
            int idx = (area >= 0x80 ? area - 0x80 + 128 : area) + step * 144;
            if (idx * 2 < Assets.GetAssetSize(Assets.kOverworldSpriteOffs_idx))
            {
                var d = Assets.GetAssetPtr(Assets.kOverworldSprites_idx);
                int p = Assets.GetAssetOffset(Assets.kOverworldSprites_idx) + Assets.GetAssetU16(Assets.kOverworldSpriteOffs_idx, idx);
                for (; p + 2 < d.Length && d[p] != 0xff; p += 3)
                    if (Inside(d[p + 1], d[p]))
                        list.Add(new MapEvent(EventKind.Sprite, d[p + 1] * 16 + 8, d[p] * 16 + 8, SpriteName(d[p + 2]), "A sprite of the area (the world's middle step)"));
            }
        }
        // secrets under bushes, rocks, ground
        if (area < 0x80)
        {
            var d = Assets.GetAssetPtr(Assets.kOverworldSecrets_idx);
            int o = Assets.GetAssetOffset(Assets.kOverworldSecrets_idx);
            for (int p = o + Assets.GetAssetU16(Assets.kOverworldSecrets_Offs_idx, area); d[p] != 0xff || d[p + 1] != 0xff; p += 3)
            {
                int pos = ((d[p] | d[p + 1] << 8) & 0x7fff) / 2;
                if (Inside(pos % 64, pos / 64))
                    list.Add(new MapEvent(EventKind.Secret, pos % 64 * 16 + 8, pos / 64 * 16 + 8, Events.SecretName(d[p + 2]), "Under a bush, a rock or the ground"));
            }
        }
    }

    private static readonly ushort[][] kDoorPlaces = RoomLook.DoorPlaces;

    /// <summary>
    /// A room's events (cells of its 512 x 512 picture: 16-pixel tiles): its sprites, chests' contents and pots'
    /// secrets from the editor's <paramref name="model"/> (as changed; null: the game data loaded), the rest from the
    /// game data loaded (its entrances), its objects and doors from <paramref name="shape"/> (the Rooms tool's, as
    /// changed; null: the game data loaded).
    /// </summary>
    public static List<MapEvent> OfRoom(int room, Func<int, string> roomName, RoomEvents model = null, RoomShape shape = null, EventTables tables = null)
    {
        var list = new List<MapEvent>();
        var d = Game.World.Rooms[room].Original;
        if (shape != null) GameEngine.ShapeInto(d, shape);
        var sprites = model != null ? model.Sprites(room) : d.Sprites.Select(s => new RmSprite(s.B0, s.B1, s.Type)).ToList();
        foreach (var s in sprites)
            if (!s.IsKeyDrop)
                list.Add(new MapEvent(EventKind.Sprite, s.X * 16 + 8, s.Y * 16 + 8, s.IsOverlord ? OverlordName(s.Type) : SpriteName(s.Type),
                    (s.B0 & 0x80) != 0 ? "On the upper floor" : "A sprite of the room") { Source = model != null ? s : null });
        // chests: the chest objects in order, each with the next content of the room's list
        int chest = 0;
        var contents = model != null ? model.ChestsOf(room) : d.Chests.Select(c => new RmChest(room, c.IsBig, (int)c.Item)).ToList();
        foreach (var layer in d.Objects)
            foreach (var o in layer)
            {
                if (o.B2 < 0xf8 || o.B0 >= 0xfc) continue;
                int id = (o.B2 - 0xf8) << 4 | (o.B1 & 3) << 2 | (o.B0 & 3);
                if (id != 0x19 && id != 0x31) continue;
                bool big = id == 0x31;
                var content = chest < contents.Count ? contents[chest] : null;
                string what = content != null ? ItemName((ReceiptId)content.Item) : "Empty";
                chest++;
                list.Add(new MapEvent(EventKind.Chest, o.X * 8 + (big ? 16 : 8), o.Y * 8 + 8, (big ? "Big chest: " : "Chest: ") + what, big ? "Opens with the big key" : "A chest")
                    { Source = model != null ? content : null });
            }
        var secrets = model != null ? model.Secrets(room) : d.Secrets.Select(s => new RmSecret(s.Position, s.Data)).ToList();
        foreach (var sec in secrets)
            list.Add(new MapEvent(EventKind.Secret, sec.X8 * 8 + 8, sec.Y8 * 8 + 8, "Under a pot: " + RoomEvents.PotName(sec.Data).ToLowerInvariant(), "Lifted, it gives it")
                { Source = model != null ? sec : null });
        // doors, and where each leads: a door in the room's outer wall to the next room of the game's 16-wide grid that
        // way, a door in the wall between the room's halves (a room is 2 x 2 screens) within the room, the dungeon's
        // doors out to the overworld outside
        for (int layer = 0; layer < d.Doors.Length; layer++)
            foreach (var door in d.Doors[layer])
            {
                int side = (int)door.Side & 3, pos = door.Position;
                if (pos >= 12) continue;
                int t = kDoorPlaces[side][pos] / 2;
                // the game's places: up and left 0-5 in the outer wall; down and right 6-11
                bool outer = side is 0 or 2 ? pos < 6 : pos >= 6;
                var type = door.DoorType;
                bool outside = type is RoomDoorType.Entrance or RoomDoorType.LargeEntrance or RoomDoorType.LargeEntrance2
                    or RoomDoorType.CaveEntrance or RoomDoorType.CaveEntrance2 or RoomDoorType.ExitToOverworld or RoomDoorType.WaterfallTunnel;
                int to = side switch { 0 => room - 16, 1 => room + 16, 2 => room - 1, _ => room + 1 };
                bool leads = outer && !outside && to >= 0 && to < MapCatalog.RoomCount && ((to & 0xf0) == (room & 0xf0) || side < 2);
                string what = outside ? "Leads outside" : !outer ? "Between the room's halves" : leads ? "Leads to " + roomName(to) : "A door";
                // a door is 4 tiles wide and 3 high in a top or bottom wall, 3 wide and 4 high in a side wall: its middle
                list.Add(new MapEvent(EventKind.Door, t % 64 * 8 + (side < 2 ? 16 : 12), t / 64 * 8 + (side < 2 ? 12 : 16), Words(type.ToString()) + " door", what,
                    leads ? MapKind.Room : MapKind.Folder, leads ? to : -1) { Source = shape != null ? new DoorRef(layer, d.Doors[layer].IndexOf(door)) : null });
            }
        // where Link comes in from outside (the entrances that lead here: his place in the room)
        int entrances = tables?.Entrances.Count ?? GameNames.Entrances.Length;
        for (int e = 0; e < entrances; e++)
        {
            int to = tables != null ? tables.Entrances.Get(EventTables.E + "rooms", e) : Assets.GetAssetU16(Assets.kEntranceData_rooms_idx, e);
            if (to != room) continue;
            int x = (tables != null ? tables.Entrances.Get(EventTables.E + "playerX", e) : Assets.GetAssetU16(Assets.kEntranceData_playerX_idx, e)) & 0x1ff;
            int y = (tables != null ? tables.Entrances.Get(EventTables.E + "playerY", e) : Assets.GetAssetU16(Assets.kEntranceData_playerY_idx, e)) & 0x1ff;
            list.Add(new MapEvent(EventKind.Start, x + 8, y + 20, "Link comes in: " + EntranceName(e), "From outside") { Source = tables != null ? new EntranceRef(e) : null });
        }
        // the game's starting points in this room (the house, the sanctuary...: where a game file starts)
        if (tables != null)
            for (int i = 0; i < tables.Starts.Count; i++)
            {
                if (tables.Starts.Get(EventTables.S + "rooms", i) != room) continue;
                int x = tables.Starts.Get(EventTables.S + "playerX", i) & 0x1ff, y = tables.Starts.Get(EventTables.S + "playerY", i) & 0x1ff;
                list.Add(new MapEvent(EventKind.GameStart, x + 8, y + 20, "Game starts here: " + StartName(i), "Where a game file starts") { Source = new StartRef(i) });
            }
        return list;
    }

    /// <summary>A room's stairs and hole (its header): where each leads.</summary>
    public static List<(string Text, int Room)> WaysOf(int room, Func<int, string> roomName)
    {
        return MapCatalog.RealWays(room).Select(w => ($"{w.Way}: {roomName(w.Room)}", w.Room)).ToList();
    }
}
