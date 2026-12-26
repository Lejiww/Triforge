using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// The game data's own places and rooms beyond the game's (the GD Editor's "as many rooms as you want"), kept beside
/// its zelda3_assets.dat in <see cref="FileName"/>: the places made (a dungeon, a house, a cave: a name, floors, a
/// dungeon number of their own for keys, a boss room), the rooms made (ids past the game's 296, as a mod's: their
/// bytes in the game's own formats - objects and doors, header, sprites, pot secrets -, chests, blocks, torches, the
/// high bytes of their stairs' and hole's rooms), and the game's own rooms the editor put on a floor. The game reads it
/// at the start (<see cref="Apply"/>): the rooms as a mod's rooms, the dungeons as a mod's dungeons. A game data without
/// it plays the original game.
/// </summary>
internal sealed class RoomBook
{
    /// <summary>The file beside the game data.</summary>
    public const string FileName = "zelda3_rooms.json";

    public int Version { get; set; } = 1;
    public List<BookPlace> Places { get; set; } = new();
    public List<BookRoom> Rooms { get; set; } = new();
    /// <summary>The next place's id: ids are never given twice.</summary>
    public int NextPlaceId { get; set; } = 1;

    public bool IsEmpty => Places.Count == 0 && Rooms.Count == 0;

    private static readonly JsonSerializerOptions kJson = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public string ToJson() => JsonSerializer.Serialize(this, kJson);
    public static RoomBook FromJson(string json) => JsonSerializer.Deserialize<RoomBook>(json, kJson) ?? new RoomBook();
    public RoomBook Clone() => FromJson(ToJson());

    /// <summary>The book beside a game data (an empty one when it has none).</summary>
    public static RoomBook Beside(string assetsFile)
    {
        string path = PathBeside(assetsFile);
        return path != null && File.Exists(path) ? FromJson(File.ReadAllText(path)) : new RoomBook();
    }

    public static string PathBeside(string assetsFile) =>
        string.IsNullOrEmpty(assetsFile) ? null : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(assetsFile)) ?? "", FileName);

    /// <summary>Written beside a game data (an empty book: the file taken away).</summary>
    public void WriteBeside(string assetsFile)
    {
        string path = PathBeside(assetsFile);
        if (IsEmpty) { if (File.Exists(path)) File.Delete(path); return; }
        File.WriteAllText(path + ".new", ToJson());
        File.Move(path + ".new", path, true);
    }

    public BookPlace Place(int id) => Places.FirstOrDefault(p => p.Id == id);
    public BookRoom Room(int id) => Rooms.FirstOrDefault(r => r.Id == id);

    /// <summary>The high bytes the places' floors already have.</summary>
    public HashSet<int> BanksUsed() => Places.SelectMany(p => p.Floors.Select(f => f.Bank)).ToHashSet();

    /// <summary>A bank (a room id's high byte: 256 rooms, a 16 x 16 grid) no place has yet; -1: none left.</summary>
    public int FreeBank()
    {
        var used = BanksUsed();
        // ids 0x200-0x7FF, then 0x800-0xFFF, then past the game's special exits (0x1000-0x10FF)
        foreach (int b in Enumerable.Range(0x02, 0x0e).Concat(Enumerable.Range(0x11, 0x6f)))
            if (!used.Contains(b)) return b;
        return -1;
    }

    // ---------------------------------------------------------------- the game's start

    private static readonly Dictionary<int, ModDungeon> s_dungeons = new();

    /// <summary>The dungeon (its number for the game) a place of the book is, once applied; null: none.</summary>
    public static ModDungeon DungeonOf(int room) => s_rooms.TryGetValue(room, out var p) && s_dungeons.TryGetValue(p, out var d) ? d : null;
    private static readonly Dictionary<int, int> s_rooms = new();   // room -> place
    private static readonly Dictionary<int, int> s_floors = new();  // room -> floor (0 = 1F, -1 = B1)

    /// <summary>The floor of a room of the book (0 = 1F, -1 = B1...); 0 for any other.</summary>
    public static int FloorOf(int room) => s_floors.TryGetValue(room, out int f) ? f : 0;

    /// <summary>A room of the game data's own (read from the book).</summary>
    public static bool IsMade(int room) => s_rooms.ContainsKey(room);

    /// <summary>
    /// Read beside the game data played: its rooms given to the game as a mod's, its dungeons made as a mod's (their
    /// keys, big key, map, compass; the map screen shows their floors). True when there are some.
    /// </summary>
    public static bool Apply(string assetsFile)
    {
        RoomBook book;
        try { book = Beside(assetsFile); }
        catch (Exception e) { Game.Log.Error("Rooms", "The game data's rooms could not be read: " + e.Message); return false; }
        if (book.IsEmpty) return false;
        foreach (var r in book.Rooms)
        {
            try { Game.World.Rooms[(RoomId)r.Id].Set(r.Definition()); }
            catch (Exception e) { Game.Log.Error("Rooms", $"Room {r.Id:X}: " + e.Message); }
        }
        foreach (var p in book.Places.Where(p => p.Kind == PlaceKind.Dungeon))
        {
            var d = Game.World.Dungeons.CreateForData("p" + p.Id, string.IsNullOrWhiteSpace(p.Name) ? "Dungeon" : p.Name);
            if (d == null) break;
            d.BossRoom = p.BossRoom < 0 ? null : (RoomId)p.BossRoom;
            s_dungeons[p.Id] = d;
        }
        foreach (var r in book.Rooms)
        {
            s_rooms[r.Id] = r.Place;
            s_floors[r.Id] = r.Floor;
            if (s_dungeons.TryGetValue(r.Place, out var d)) d.AddRoom((RoomId)r.Id, r.Floor);
        }
        // before the story begins the game puts Link in his bed in whatever room he enters (only his house then): never in a room made
        Game.Story.SetRule(StoryRule.Intro, () => Game.Story.OriginalRuleHolds(StoryRule.Intro) && !(Game.World.Room is { } r && IsMade((int)r)));
        return true;
    }
}

/// <summary>What a place of the book is.</summary>
internal enum PlaceKind { Dungeon, House, Cave }

/// <summary>A place made: a dungeon, a house or a cave, its floors (each a bank of room ids: a 16 x 16 grid of its own).</summary>
internal sealed class BookPlace
{
    public int Id { get; set; }
    public string Name { get; set; }
    public PlaceKind Kind { get; set; }
    /// <summary>The project's folder it is in, in the editor's map tree (0: the top; the game does not read it).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Folder { get; set; }
    /// <summary>Its boss's room (-1: none).</summary>
    public int BossRoom { get; set; } = -1;
    public List<BookFloor> Floors { get; set; } = new();
}

/// <summary>A floor of a place (0 = 1F, -1 = B1...): the bank (high byte) its rooms' ids are in.</summary>
internal sealed class BookFloor
{
    public int Floor { get; set; }
    public int Bank { get; set; }
}

/// <summary>A room made: its id, name, place and floor, its bytes in the game's formats.</summary>
internal sealed class BookRoom
{
    public int Id { get; set; }
    public string Name { get; set; }
    /// <summary>The place it is in (the book's place id).</summary>
    public int Place { get; set; }
    public int Floor { get; set; }
    /// <summary>Its header (14 bytes, hex).</summary>
    public string Header { get; set; }
    /// <summary>Its floors and layout bytes, its objects and doors (kDungeonRoom's format, hex).</summary>
    public string Data { get; set; }
    /// <summary>Its sprites (kDungeonSprites' format: the sort byte, 3 bytes each, 0xFF; hex).</summary>
    public string Sprites { get; set; }
    /// <summary>Its pots' secrets (3 bytes each, then 0xFFFF; hex).</summary>
    public string Secrets { get; set; }
    /// <summary>Its chests' contents, in the order of its chests: (item, big).</summary>
    public List<int[]> Chests { get; set; } = new();
    /// <summary>Its blocks' and torches' places (the game's tile words).</summary>
    public List<int> Blocks { get; set; } = new();
    public List<int> Torches { get; set; } = new();
    /// <summary>The high bytes of its hole's and stairs' rooms (-1: the room's own bank).</summary>
    public int[] TravelHigh { get; set; } = { -1, -1, -1, -1, -1 };

    /// <summary>The room as the game takes it.</summary>
    public RoomDefinition Definition()
    {
        byte[] data = Convert.FromHexString(Data ?? "0000FFFFFFFFF0FFFFFF"), hdr = Convert.FromHexString(Header ?? new string('0', 28));
        byte[] spr = Convert.FromHexString(Sprites ?? "00FF"), sec = Convert.FromHexString(Secrets ?? "FFFF");
        var d = RoomDefinition.Decode(data, 0, hdr, 0, spr, 0, sec, 0);
        foreach (var c in Chests) if (c.Length >= 2) d.Chests.Add(new RoomChest((ReceiptId)c[0], c[1] != 0));
        foreach (int b in Blocks) d.Blocks.Add(RoomBlock.FromStored((ushort)b));
        foreach (int t in Torches) d.Torches.Add(RoomTorch.FromStored((ushort)t));
        // the ways down and up that lead out of the room's own bank
        if (TravelHigh.Length > 0 && TravelHigh[0] >= 0)
            d.HoleDestination = (RoomId)(TravelHigh[0] << 8 | d.Header[9]);
        for (int i = 0; i < 4 && i + 1 < TravelHigh.Length; i++)
            if (TravelHigh[i + 1] >= 0)
                d.SetStairDestination(i, (RoomId)(TravelHigh[i + 1] << 8 | d.Header[10 + i]));
        return d;
    }
}
