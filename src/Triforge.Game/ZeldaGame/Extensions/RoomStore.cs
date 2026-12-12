using System.Collections.Generic;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding): where each dungeon room's data is. The game reads a room's header, objects, doors, sprites,
/// secrets and telepathy text through a 16-bit offset table per kind (kDungeonRoomOffs...), built for 0x140
/// rooms. Mods that change or add rooms (Api.ModRooms) put their data at the end of the same assets and
/// list its offsets here: rooms 0x128-0x17F, 0x200-0xFFF and 0x1100-0x7FFF (the game's own rooms are 0x00-0x127,
/// its special rooms 0x180-0x1FF and the ids of its special exits 0x1000-0x10FF). The room grid is 16 rooms wide; a mod's room sits at grid place room & 0x7FF (128 rows of
/// 512 pixels fill Link's 16-bit coordinates), so rooms 0x800 apart share a place without ever meeting. Rooms nobody changed are read from the game's own
/// tables, exactly as the C does. The per-room save flags of the mods' rooms past the save file's 0x140 words live
/// in <see cref="ExtFlags"/> / <see cref="ExtPots"/>, saved by the modding layer with the game file.
/// </summary>
public static class RoomStore
{
    public const int GameRooms = 0x140, MaxRooms = 0x8000;

    public static readonly Dictionary<int, int> DataOffs = new(), DoorOffs = new(), HeaderOffs = new(),
        SpriteOffs = new(), SecretOffs = new();
    public static readonly Dictionary<int, ushort> TeleMsg = new();

    /// <summary>save_dung_info / pots_revealed_in_room of the mods' rooms past 0x140 (absent: 0); null until a mod adds such a room.</summary>
    public static Dictionary<int, ushort> ExtFlags, ExtPots;

    /// <summary>
    /// Port: the opened doors of the mods' rooms, every one of a room's door slots (DoorSlots.Max; the low 16 bits as
    /// dung_door_opened: 0x8000 >> slot, then 1 &lt;&lt; slot): the game's file keeps the first 4 only (save_dung_info
    /// 0xF000) and starts the 5th to 8th open, so a mod's room may have any of its doors locked, blown or shut and
    /// remembered. Kept with the game file.
    /// </summary>
    public static readonly Dictionary<int, ulong> ExtDoors = new();   // low 16 bits: dung_door_opened's; 16+: 1 << slot

    internal static ulong GetExtDoors(int room) => ExtDoors.TryGetValue(room, out ulong v) ? v : 0;
    internal static void SetExtDoors(int room, ulong v) { if (v != 0) ExtDoors[room] = v; else ExtDoors.Remove(room); }

    /// <summary>Port: a mod's room, its doors' opened state in <see cref="ExtDoors"/> (all its slots), not the game's 4.</summary>
    // (an id of the game's table past its rooms, 0x128-0x13F, nobody filled - the game's spiral stairs read 0x11D + 0x10 - is the
    // game's own reading, its 8 slots: ZeldaDiff chapter 2, frame 11808)
    public static bool AllDoors(int room) => !IsGameRoom(room) && (room >= GameRooms || DoorOffs.ContainsKey(room));

    internal static ushort GetExt(Dictionary<int, ushort> d, int room) => d.TryGetValue(room, out ushort v) ? v : (ushort)0;
    internal static void SetExt(Dictionary<int, ushort> d, int room, ushort v) { if (v != 0) d[room] = v; else d.Remove(room); }

    /// <summary>Place of a room in the grid (its coordinates): the id for the game's rooms, id &amp; 0x7FF for a mod's.</summary>
    public static int Grid(int room) => IsGameRoom(room) ? room : room & 0x7ff;

    /// <summary>Offsets of an empty room in the extended assets, for a mod's room id no mod made (null: none yet).</summary>
    public static (int data, int doors, int header, int sprites, int secrets)? Empty;

    private static int Find(Dictionary<int, int> d, int room, int asset, System.Func<(int, int, int, int, int), int> empty)
    {
        if (d.Count != 0 && d.TryGetValue(room, out int o))
            return o;
        if (room >= GameRooms && Empty is { } e && !IsGameRoom(room))
            return empty(e);
        return Assets.GetAssetU16(asset, room);
    }

    public static int RoomData(int room) => Find(DataOffs, room, Assets.kDungeonRoomOffs_idx, e => e.Item1);

    public static int Doors(int room) => Find(DoorOffs, room, Assets.kDungeonRoomDoorOffs_idx, e => e.Item2);

    public static int Header(int room) => Find(HeaderOffs, room, Assets.kDungeonRoomHeadersOffs_idx, e => e.Item3);

    public static int Sprites(int room) => Find(SpriteOffs, room, Assets.kDungeonSpriteOffs_idx, e => e.Item4);

    /// <summary>Offset of the room's secrets list inside kDungeonSecrets (whose first 0x280 bytes are the game's offsets).</summary>
    public static int Secrets(int room) => Find(SecretOffs, room, Assets.kDungeonSecrets_idx, e => e.Item5);

    public static ushort Telepathy(int room) =>
        TeleMsg.Count != 0 && TeleMsg.TryGetValue(room, out ushort m) ? m
        : room >= GameRooms && Empty != null && !IsGameRoom(room) ? (ushort)0 : Assets.GetAssetU16(Assets.kDungeonRoomTeleMsg_idx, room);

    // Ram.Get/Set_save_dung_info and _pots_revealed_in_room for the mods' rooms past the save file's table (the
    // game's special rooms 0x180-0x1FF read past it like the C).
    internal static bool IsExt(int room) => room >= GameRooms && ExtFlags != null && room < MaxRooms && !IsSpecial(room);

    // The game's special rooms (0x180-0x1FF) and the ids of its special exits (0x1000-0x10FF, kExitDataRooms).
    private static bool IsSpecial(int room) => room >= 0x180 && room < 0x200 || room >= 0x1000 && room < 0x1100;

    /// <summary>
    /// A room of the game (its rooms and special rooms), as opposed to a mod's new room. The game's tests on the low
    /// byte of a room id ((byte)dungeon_room_index == 0x89...) only apply to its rooms: a mod's room 0x289 is not 0x89.
    /// </summary>
    public static bool IsGameRoom(int room) => room < 0x128 || IsSpecial(room) || room >= MaxRooms;

    /// <summary>(byte)room == low, for a room of the game only (see IsGameRoom).</summary>
    public static bool RoomByte(int room, int low) => (byte)room == low && IsGameRoom(room);

    /// <summary>
    /// Port: high bytes of the current room's travel destinations (hole, stairs 0-3: header bytes 9-13), when its mod
    /// gave full room ids; -1: the game's way (low byte, or the room id itself for a teleport edge).
    /// </summary>
    public static readonly int[] CurTravelHi = { -1, -1, -1, -1, -1 };
    public static readonly Dictionary<int, byte[]> TravelHi = new();

    /// <summary>Called by Dungeon_LoadHeader for the room being loaded.</summary>
    public static void LoadTravel(int room)
    {
        if (TravelHi.Count != 0 && TravelHi.TryGetValue(room, out var hi))
            for (int i = 0; i < 5; i++) CurTravelHi[i] = hi[i];
        else
            for (int i = 0; i < 5; i++) CurTravelHi[i] = -1;
    }

    /// <summary>The full room id a travel destination leads to: the game's low byte with the mod's high byte.</summary>
    public static ushort TravelRoom(int i, ushort current, byte low, bool keepHigh) =>
        CurTravelHi[i] >= 0 ? (ushort)(CurTravelHi[i] << 8 | low) : keepHigh ? (ushort)(current & 0xff00 | low) : low;

    // ---- Pushable blocks and lightable torches of the mods' rooms ----
    // The game keeps them in two WRAM tables filled on entering a dungeon (movable_block_datas: 99 blocks of
    // (room, tile); dung_torch_data: per room, its torch tiles), changed as blocks fall to the floor below or
    // torches go out. The mods' rooms have theirs here, as many as they like, with the same life: filled from
    // the mods' room definitions by ResetObjects (where the game fills its tables), changed by the game code.
    // A slot with bit 15 set (dung_object_pos_in_objdata) is one of these.

    /// <summary>The mods' rooms' blocks and torches, as their definitions give them (tile word: (y * 64 + x) * 2, bit 14 the upper layer; torches: bit 15 lit).</summary>
    public static readonly Dictionary<int, ushort[]> ModBlocks = new(), ModTorches = new();

    /// <summary>Blocks now (room, tile word), and torches now per room.</summary>
    public static readonly List<(ushort room, ushort tile)> Blocks = new();
    public static readonly Dictionary<int, ushort[]> Torches = new();

    public const ushort ExtSlot = 0x8000;

    /// <summary>Called where the game fills movable_block_datas / dung_torch_data (entering a dungeon).</summary>
    public static void ResetObjects()
    {
        Blocks.Clear();
        Torches.Clear();
        foreach (var (room, tiles) in ModBlocks)
            foreach (ushort t in tiles)
                Blocks.Add(((ushort)room, t));
        foreach (var (room, tiles) in ModTorches)
            Torches[room] = (ushort[])tiles.Clone();
    }

    /// <summary>The game code's movable_block_datas[k] write (a block fell to the room below), for a mods' block slot.</summary>
    public static void SetBlock(int slot, ushort room, ushort tile)
    {
        int e = (slot & 0x7fff) >> 2;
        if (e < Blocks.Count)
            Blocks[e] = (room, tile);
    }

    /// <summary>The game code's dung_torch_data write (a torch went out), for a mods' torch slot.</summary>
    public static void SetTorch(int room, int slot, ushort tile)
    {
        if (Torches.TryGetValue(room, out var t) && ((slot & 0x7fff) >> 1) < t.Length)
            t[(slot & 0x7fff) >> 1] = tile;
    }

    // ---- Entrance ids past 255 (mods) ----
    // The game keeps the entrance in one byte (which_entrance) and its doors' and holes' entrances in byte tables.
    // A mod's entrance 256 and on keeps its high part here: set with the low byte where a mod's door, hole or
    // EnterEntrance takes Link in, back to 0 whenever the game writes which_entrance itself.

    /// <summary>High part of the entrance id (which_entrance holds the low byte).</summary>
    public static int EntranceHi;
    /// <summary>The whole entrance id (the game's 0-132: which_entrance).</summary>
    public static int Entrance => Ram.which_entrance | EntranceHi << 8;
    /// <summary>High parts of the entrances of overworld doors / holes, by their index in the door / hole tables.</summary>
    public static readonly Dictionary<int, int> DoorEntranceHi = new(), HoleEntranceHi = new();
    public static int DoorHi(int i) => DoorEntranceHi.TryGetValue(i, out int v) ? v : 0;
    public static int HoleHi(int i) => HoleEntranceHi.TryGetValue(i, out int v) ? v : 0;
    /// <summary>The game's starting points (kStartingPoint_*: 0 Link's house ... 6 the dark world's mountain); mods' come after.</summary>
    public const int GameStartingPoints = 7;
    /// <summary>High parts of the entrances of mods' starting points, by starting point.</summary>
    public static readonly Dictionary<int, int> StartingPointEntranceHi = new();
    public static int StartingPointHi(int i) => StartingPointEntranceHi.TryGetValue(i, out int v) ? v : 0;

    // ---- Chests past the game's 6 in a room (mods' rooms only) ----
    // The game keeps 6 chest places (dung_chest_locations) and 6 opened bits per room (bits 8-13 of the room's save
    // word), and tells chests apart by their tile behavior 0x58-0x5D. A mod's room may hold more: the places from
    // the 7th on are kept here, those chests get behavior 0x5D like the 6th, and which one Link touches is found by
    // where it is; whether they are open is kept per room with the game file.

    /// <summary>Places of the chests (and big key locks) 7th and on, as dung_chest_locations holds them.</summary>
    public static readonly List<ushort> ExtChestLocations = new();
    /// <summary>Opened chests 7th and on (index from 6) of each room.</summary>
    public static readonly Dictionary<int, HashSet<int>> ExtChestsOpen = new();
    /// <summary>The chest whose tiles Link touched last (behavior 0x5D in a room with more than 6 chests).</summary>
    public static int ExtChestTouched = 5;

    public static ushort GetChestLocation(int i) => i - 6 < ExtChestLocations.Count ? ExtChestLocations[i - 6] : (ushort)0;

    public static void SetChestLocation(int i, ushort v)
    {
        while (ExtChestLocations.Count <= i - 6)
            ExtChestLocations.Add(0);
        ExtChestLocations[i - 6] = v;
    }

    public static bool ExtChestOpen(int room, int i) => ExtChestsOpen.TryGetValue(room, out var s) && s.Contains(i);

    public static void SetExtChestOpen(int room, int i)
    {
        if (!ExtChestsOpen.TryGetValue(room, out var s))
            ExtChestsOpen[room] = s = new HashSet<int>();
        s.Add(i);
    }

    /// <summary>
    /// Behavior 0x5D with more than 6 chests in the room: which chest has a tile at <paramref name="offs"/> (the
    /// tile behavior table's index, as TileDetection_Execute has it).
    /// </summary>
    public static void TouchChest(int offs, int count)
    {
        for (int i = 5; i < count; i++)
        {
            int j = ((Ram.Get_dung_chest_locations(i) & 0x7fff) >> 1) & 0x1fff;
            int dx = (offs & 63) - (j & 63), dy = ((offs & 0x1fff) >> 6) - (j >> 6);
            if ((offs & 0x1000) == (j & 0x1000) && dx >= 0 && dx < 4 && dy >= 0 && dy < 3)
            {
                ExtChestTouched = i;
                return;
            }
        }
    }

    /// <summary>The game clears the revealed pots on entering a dungeon (memset of pots_revealed_in_room).</summary>
    public static void ClearExtPots()
    {
        ExtPots?.Clear();
    }
}
