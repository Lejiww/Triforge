using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// A mod's dungeon: its own small keys, big key, map and compass, as the game's dungeons have (the HUD shows them,
/// key doors take its keys, big key doors and chests need its big key). Its rooms belong to it through their
/// entrances: give <see cref="DungeonId"/> as the dungeon of <see cref="EntranceRegistry.AddLike"/>. Kept with each
/// game file. X in it opens its map screen (floors, rooms seen, and with its map all the rooms given by
/// <see cref="AddRoom"/>; with its compass the boss's room and the rooms with chests left).
/// </summary>
public sealed class ModDungeon
{
    internal ModDungeon(Mod mod, string id, int number) { Mod = mod; Id = id; Number = number; }

    /// <summary>The mod it is of (null: one of the game data's own, made by the GD Editor).</summary>
    public Mod Mod { get; }
    /// <summary>Name of the dungeon inside its mod (letters, digits, '_'); full id "ModId.Id".</summary>
    public string Id { get; }
    /// <summary>Its full id: "Mod.Id".</summary>
    public string FullId => Mod == null ? $"data.{Id}" : $"{Mod.Id}.{Id}";
    /// <summary>The dungeon's number for the game (0x20 and up; the game's are 0-13).</summary>
    public int Number { get; }
    /// <summary>Its id, as the game's dungeons have theirs: the dungeon to give an entrance (<see cref="EntranceRegistry.AddLike"/>).</summary>
    public DungeonId DungeonId => (DungeonId)Number;

    // the game's cur_palace_index_x2 of it
    internal int EntranceValue => Number * 2;

    /// <summary>The name its map screen shows (default: its id).</summary>
    public string Name { get; set; }

    /// <summary>
    /// Its own map screen, opened with X in it instead of the engine's (the screen made each time X is pressed; null:
    /// the engine's: floors, rooms seen, Link, the compass's marks).
    /// </summary>
    public Func<ModScreen> MapScreen { get; set; }

    /// <summary>
    /// What it gives once its boss is beaten and the heart container taken (a pendant or a crystal falls, as in the
    /// game's dungeons; its boss room's tag: the game's "prize" tags, RoomTag.GetHeartForPrize...). Null: none.
    /// </summary>
    public DungeonPrize? Prize
    {
        get => DungeonRegistry.Instance.ModPrize(Number);
        set
        {
            if (value is { } p) DungeonRegistry.Instance.SetPrize(Number, p);
            else DungeonRegistry.Instance.ClearModPrize(Number);
        }
    }

    /// <summary>The room of its boss (the compass marks it on the map); null: none.</summary>
    public RoomId? BossRoom { get; set; }
    internal int BossRoomNumber => BossRoom is RoomId id ? (int)id : -1;

    private readonly Dictionary<int, int> _rooms = new();
    internal readonly Dictionary<int, int> Visited = new();

    /// <summary>
    /// A room of the dungeon, on a floor (0 = 1F, 1 = 2F, -1 = B1...): the map screen shows it once Link has the
    /// dungeon's map (rooms Link has been in show anyway, on the floor he was on).
    /// </summary>
    public void AddRoom(RoomId room, int floor = 0) => AddRoom((int)room, floor);
    internal void AddRoom(int room, int floor = 0) => _rooms[room] = floor;
    /// <summary>Takes every room off its map (a dungeon whose rooms change: AddRoom the new ones).</summary>
    public void ClearRooms() => _rooms.Clear();

    internal bool WasVisited(int room) => Visited.ContainsKey(room);

    // The rooms the map shows: those Link has been in, and with the map all the dungeon's. A room given with its floor
    // (AddRoom) is on that floor: the floor Link was on as he came in is the one before the stairs or the hole changed it.
    internal IEnumerable<(int room, int floor)> MapRooms()
    {
        foreach (var (r, f) in Visited)
            yield return (r, _rooms.TryGetValue(r, out int declared) ? declared : f);
        if (HasMap)
            foreach (var (r, f) in _rooms)
                if (!Visited.ContainsKey(r))
                    yield return (r, f);
    }

    /// <summary>Link is in this dungeon now.</summary>
    public bool IsCurrent => WorldRegistry.Instance.IsIndoors && (byte)cur_palace_index_x2 == EntranceValue;

    /// <summary>Small keys Link holds for this dungeon.</summary>
    public int Keys
    {
        get => IsCurrent ? link_num_keys : DungeonStore.GetKeys(EntranceValue);
        set
        {
            byte k = (byte)Math.Clamp(value, 0, 99);
            DungeonStore.SetKeys(EntranceValue, k);
            if (IsCurrent) { link_num_keys = k; Hud.Hud_Rebuild(); }
        }
    }

    /// <summary>Link has its big key (the game file played).</summary>
    public bool HasBigKey { get => DungeonStore.Has(EntranceValue, DungeonStore.BigKey); set => Set(DungeonStore.BigKey, value); }
    /// <summary>Link has its map (the game file played).</summary>
    public bool HasMap { get => DungeonStore.Has(EntranceValue, DungeonStore.Map); set => Set(DungeonStore.Map, value); }
    /// <summary>Link has its compass (the game file played).</summary>
    public bool HasCompass { get => DungeonStore.Has(EntranceValue, DungeonStore.Compass); set => Set(DungeonStore.Compass, value); }

    private void Set(int item, bool on)
    {
        DungeonStore.Items.TryGetValue(Number, out byte b);
        DungeonStore.Items[Number] = (byte)(on ? b | item : b & ~item);
        if (IsCurrent) Hud.Hud_Rebuild();
    }
}
