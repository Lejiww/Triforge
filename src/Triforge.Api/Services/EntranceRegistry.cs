using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;
using A = Triforge.ZeldaGame.Assets;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// Entrances: how Link gets into a room from the overworld (door or hole), with the camera, the floor, the music
/// and the dungeon he is in. The game has 133 (ids 0-132); mods add any number more (ids past 255 too).
/// <para>What a mod that leads the game's doors elsewhere (an entrance shuffle) asks of them: a door led to another
/// entrance (<see cref="RedirectDoor"/>, <see cref="RedirectHole"/>), the doors drawn opened (<see cref="DoorFrame"/>),
/// the way into a room (<see cref="WalkDownInto"/>), a start outside a cave (<see cref="StartAtExit"/>,
/// <see cref="SetCaveExit"/>); the rules it turns are <see cref="WorldRules"/>' (followers, floodgate, powder, the
/// medallions), the moments it hooks <see cref="EventHub.WorldEvents"/>' (RoomLeft, RoomDrawn, DoorTaken,
/// StartingPointLoading).</para>
/// </summary>
public sealed partial class EntranceRegistry : IReadOnlyList<Entrance>
{
    // The entrance tables (kEntranceData_*): asset name, bytes per entrance, whether it holds absolute coordinates.
    private readonly (string asset, int size)[] kFields =
    {
        ("kEntranceData_rooms", 2), ("kEntranceData_relativeCoords", 8), ("kEntranceData_scrollX", 2),
        ("kEntranceData_scrollY", 2), ("kEntranceData_playerX", 2), ("kEntranceData_playerY", 2),
        ("kEntranceData_cameraX", 2), ("kEntranceData_cameraY", 2), ("kEntranceData_blockset", 1),
        ("kEntranceData_floor", 1), ("kEntranceData_palace", 1), ("kEntranceData_doorwayOrientation", 1),
        ("kEntranceData_startingBg", 1), ("kEntranceData_quadrant1", 1), ("kEntranceData_quadrant2", 1),
        ("kEntranceData_doorSettings", 2), ("kEntranceData_musicTrack", 1),
    };

    /// <summary>Number of entrances (the game's and the mods').</summary>
    public int Count => (int)A.GetAssetSize(A.kEntranceData_rooms_idx) / 2;

    private readonly Dictionary<int, Entrance> _objects = new();

    /// <summary>An entrance: the game's (<c>Entrances[EntranceId.Sanctuary]</c>) or a mod's (its number, AddLike's).</summary>
    public Entrance this[EntranceId id] => (uint)id < (uint)Count
        ? _objects.TryGetValue((int)id, out var e) ? e : _objects[(int)id] = new Entrance(id)
        : throw new ArgumentOutOfRangeException(nameof(id), $"no entrance {(int)id}");

    Entrance IReadOnlyList<Entrance>.this[int index] => this[(EntranceId)index];

    /// <summary>Walks every entrance by its number, 0 to <see cref="Count"/> - 1.</summary>
    public IEnumerator<Entrance> GetEnumerator()
    {
        for (int i = 0; i < Count; i++)
            yield return this[(EntranceId)i];
    }

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>
    /// Adds an entrance made like an existing one (same position in its room, camera, starting quadrant, doorway,
    /// floor, music, dungeon) but leading into <paramref name="room"/>; its dungeon (a mod's: <see cref="ModDungeon.DungeonId"/>;
    /// <see cref="DungeonId.None"/>: none) and music given replace the copied ones. Returns its id.
    /// </summary>
    public EntranceId AddLike(EntranceId existing, RoomId room, DungeonId? dungeon = null, MusicTrack? music = null) => AddLike(existing, (int)room, dungeon, music);
    internal EntranceId AddLike(EntranceId existing, int room, DungeonId? dungeon = null, MusicTrack? music = null)
    {
        if (room < 0 || room > RoomRegistry.Instance.Last)
            throw new ArgumentOutOfRangeException(nameof(room));
        int n = Count;
        if ((int)existing < 0 || (int)existing >= n)
            throw new ArgumentOutOfRangeException(nameof(existing));
        int oldRoom = U16("kEntranceData_rooms", (int)existing);
        // World coordinates: rooms are 512 x 512 pixels laid out 16 per row.
        int dx = ((room & 15) - (oldRoom & 15)) * 512, dy = ((RoomStore.Grid(room) >> 4) - (RoomStore.Grid(oldRoom) >> 4)) * 512;
        foreach (var (asset, size) in kFields)
        {
            var a = GameData.Instance.Assets.Get(asset);
            var b = new byte[a.Length + size];
            a.CopyTo(b, 0);
            Array.Copy(a, (int)existing * size, b, n * size, size);
            int o = n * size;
            switch (asset)
            {
                case "kEntranceData_rooms": Put16(b, o, room); break;
                case "kEntranceData_scrollX": case "kEntranceData_playerX": Put16(b, o, BitConverter.ToUInt16(b, o) + dx); break;
                case "kEntranceData_scrollY": case "kEntranceData_playerY": Put16(b, o, BitConverter.ToUInt16(b, o) + dy); break;
                // kEntranceData_cameraX / Y: the scroll thresholds are in room pixels (Link's x & 0x1FF): unchanged.
                case "kEntranceData_relativeCoords":   // camera bounds, high bytes: 4 for y, then 4 for x
                    for (int i = 0; i < 4; i++) b[o + i] = (byte)(b[o + i] + (dy >> 8));
                    for (int i = 4; i < 8; i++) b[o + i] = (byte)(b[o + i] + (dx >> 8));
                    break;
                case "kEntranceData_palace": if (dungeon is { } dg) b[o] = dg == DungeonId.None ? (byte)0xff : (byte)((int)dg * 2); break;
                case "kEntranceData_musicTrack": if ((int?)music is int mu) b[o] = (byte)mu; break;
            }
            GameData.Instance.Assets.Replace(asset, b);
        }
        return (EntranceId)n;
    }

    // ---- in a save state: the entrance Link came by, when a mod made it. Its number is only worth for the session (a mod may add some
    // as the game goes): the state keeps what it says, and it is found, or added, again.

    /// <summary>What the entrance says, field by field; null for one of the game's own.</summary>
    internal Dictionary<string, byte[]> Record(int entrance)
    {
        if (entrance < GameEntrances || entrance >= Count) return null;
        var d = new Dictionary<string, byte[]>();
        foreach (var (asset, size) in kFields) d[asset] = GameData.Instance.Assets.Get(asset).AsSpan(entrance * size, size).ToArray();
        return d;
    }

    /// <summary>The number, in this session, of the entrance a state came by: the same, another that says the same, or a new one. Without its
    /// record (a state made before), a number nobody has becomes an entrance into the room.</summary>
    internal int Find(int entrance, Dictionary<string, byte[]> record, int room)
    {
        if (record == null) return entrance < Count ? entrance : (int)RoomArrival.MakeFor(room);
        bool Same(int n)
        {
            foreach (var (asset, size) in kFields)
                if (!record.TryGetValue(asset, out var v) || !GameData.Instance.Assets.Get(asset).AsSpan(n * size, size).SequenceEqual(v)) return false;
            return true;
        }
        if (entrance < Count && Same(entrance)) return entrance;
        for (int n = GameEntrances; n < Count; n++) if (Same(n)) return n;
        foreach (var (asset, size) in kFields) if (!record.TryGetValue(asset, out var v) || v.Length != size) return (int)RoomArrival.MakeFor(room);
        int added = Count;
        foreach (var (asset, _) in kFields)
        {
            var a = GameData.Instance.Assets.Get(asset);
            var b = new byte[a.Length + record[asset].Length];
            a.CopyTo(b, 0);
            record[asset].CopyTo(b, a.Length);
            GameData.Instance.Assets.Replace(asset, b);
        }
        return added;
    }
    private const int GameEntrances = 133;

    /// <summary>
    /// Adds an entrance into a room onto a tile (16 pixels; Link's feet there, the view on him): made like the game's
    /// entrance into that room nearest the tile, else like a house's door (a room of a mod's or of one's own) or its
    /// dungeon's. Its dungeon, music and floor given replace those. Returns its id (to a door: <see cref="AddOverworldDoor"/>,
    /// <see cref="RedirectDoor"/>; a warp: <see cref="WorldRegistry.EnterEntrance"/>).
    /// </summary>
    public EntranceId Add(RoomId room, int tileX, int tileY, DungeonId? dungeon = null, MusicTrack? music = null, int? floor = null) => Add((int)room, tileX, tileY, dungeon, music, floor);
    internal EntranceId Add(int room, int tileX, int tileY, DungeonId? dungeon = null, MusicTrack? music = null, int? floor = null)
    {
        if (room < 0 || room > RoomRegistry.Instance.Last)
            throw new ArgumentOutOfRangeException(nameof(room));
        int like = RoomArrival.NearestEntrance(room, tileX, tileY);
        var e = like >= 0 ? AddLike((EntranceId)like, room, dungeon, music) : RoomArrival.MakeFor(room);
        RoomArrival.Place((int)e, room, tileX, tileY, like < 0);
        var entrance = this[e];
        if (like < 0 && dungeon is { } d) entrance.Dungeon = d;
        if (like < 0 && music is { } m) entrance.Music = m;
        if (floor is { } f) entrance.Floor = f;
        return e;
    }

    /// <summary>Room an entrance leads into.</summary>
    public RoomId RoomOf(EntranceId entrance) => (RoomId)U16("kEntranceData_rooms", (int)entrance);

    /// <summary>
    /// Makes every overworld door (and hole) that led to <paramref name="from"/> lead to <paramref name="to"/>.
    /// </summary>
    public void Redirect(EntranceId from, EntranceId to)
    {
        var ids = GameData.Instance.Assets.Get("kOverworld_Entrance_Id");
        for (int i = 0; i < ids.Length; i++)
            if ((ids[i] | RoomStore.DoorEntranceHi.GetValueOrDefault(i) << 8) == (int)from)
                SetId(ids, RoomStore.DoorEntranceHi, i, (int)to);
        GameData.Instance.Assets.Replace("kOverworld_Entrance_Id", ids);
        var holes = GameData.Instance.Assets.Get("kFallHole_Entrances");
        for (int i = 0; i < holes.Length; i++)
            if ((holes[i] | RoomStore.HoleEntranceHi.GetValueOrDefault(i) << 8) == (int)from)
                SetId(holes, RoomStore.HoleEntranceHi, i, (int)to);
        GameData.Instance.Assets.Replace("kFallHole_Entrances", holes);
    }

    /// <summary>
    /// Makes one overworld door lead to <paramref name="to"/>: the door at place <paramref name="door"/>
    /// of the game's door table (from 0; doors sharing its entrance, such as the fairies' caves, keep theirs).
    /// Returns the entrance it led to. <paramref name="label"/> names the place in the menu shown when another mod
    /// uses the same door (Game.Events.World.EntranceEntering's warps; else the mod's name). Led back to its game entrance,
    /// the door is the game's again.
    /// </summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    public EntranceId RedirectDoor(int door, EntranceId to, string label = null)
    {
        var ids = GameData.Instance.Assets.Get("kOverworld_Entrance_Id");
        if (door < 0 || door >= ids.Length)
            throw new ArgumentOutOfRangeException(nameof(door));
        int before = ids[door] | RoomStore.DoorEntranceHi.GetValueOrDefault(door) << 8;
        s_gameEntrance.TryAdd(door, before);
        if ((int)to == s_gameEntrance[door])
            s_redirectedBy.Remove(door);
        else
            s_redirectedBy[door] = (ModLoader.OwnerOf(System.Reflection.Assembly.GetCallingAssembly()), label);
        SetId(ids, RoomStore.DoorEntranceHi, door, (int)to);
        GameData.Instance.Assets.Replace("kOverworld_Entrance_Id", ids);
        return (EntranceId)before;
    }

    /// <summary>
    /// Makes one overworld hole lead to <paramref name="to"/>: the hole at place <paramref name="hole"/>
    /// of the game's hole table (from 0; kFallHole_Entrances). Returns the entrance it led to.
    /// </summary>
    public EntranceId RedirectHole(int hole, EntranceId to)
    {
        var holes = GameData.Instance.Assets.Get("kFallHole_Entrances");
        if (hole < 0 || hole >= holes.Length)
            throw new ArgumentOutOfRangeException(nameof(hole));
        int before = holes[hole] | RoomStore.HoleEntranceHi.GetValueOrDefault(hole) << 8;
        SetId(holes, RoomStore.HoleEntranceHi, hole, (int)to);
        GameData.Instance.Assets.Replace("kFallHole_Entrances", holes);
        return (EntranceId)before;
    }

    /// <summary>The entrance an overworld door leads to now (its place in the game's door table).</summary>
    public EntranceId DoorEntrance(int door) =>
        (EntranceId)(GameData.Instance.Assets.Get("kOverworld_Entrance_Id")[door] | RoomStore.DoorEntranceHi.GetValueOrDefault(door) << 8);

    // the doors mods led elsewhere: the entrance each had in the game, the mod and the place's name
    private readonly Dictionary<int, int> s_gameEntrance = new();
    private readonly Dictionary<int, (Mod Mod, string Label)> s_redirectedBy = new();

    /// <summary>The entrance a door had in the game (before RedirectDoor).</summary>
    internal int GameEntranceOf(int door, int now) => s_gameEntrance.TryGetValue(door, out int e) ? e : now;

    /// <summary>The mod that led that door elsewhere (RedirectDoor) and its name for the place, null if none.</summary>
    internal (Mod Mod, string Label)? RedirectOf(int door) => s_redirectedBy.TryGetValue(door, out var r) ? r : null;

    // An entrance id in a door or hole table: the low byte there, the high part (past 255) kept by RoomStore.
    private void SetId(byte[] table, Dictionary<int, int> hi, int i, int entrance)
    {
        table[i] = (byte)entrance;
        if (entrance >> 8 != 0)
            hi[i] = entrance >> 8;
        else
            hi.Remove(i);
    }

    /// <summary>
    /// Adds an overworld door: the map16 tile at (tileX, tileY) of an area (16-pixel tiles from the area's top
    /// left) leads to <paramref name="entrance"/>. The tile must look like a door to the game (its door tiles, e.g.
    /// placed with Game.World.Overworld).
    /// </summary>
    public void AddOverworldDoor(AreaId area, int tileX, int tileY, EntranceId entrance)
    {
        // Pos as Overworld_UseEntrance computes it: ((y & mask) << 3) + ((x >> 3) & mask), x / y in pixels.
        int pos = (tileY * 16 << 3) + (tileX * 16 >> 3);
        Append16("kOverworld_Entrance_Area", (int)area);
        Append16("kOverworld_Entrance_Pos", pos);
        var ids = GameData.Instance.Assets.Get("kOverworld_Entrance_Id");
        var b = new byte[ids.Length + 1];
        ids.CopyTo(b, 0);
        SetId(b, RoomStore.DoorEntranceHi, ids.Length, (int)entrance);
        GameData.Instance.Assets.Replace("kOverworld_Entrance_Id", b);
    }

    /// <summary>Takes away the overworld door at (tileX, tileY) of an area (the game's or a mod's).</summary>
    public void RemoveOverworldDoor(AreaId area, int tileX, int tileY)
    {
        int pos = (tileY * 16 << 3) + (tileX * 16 >> 3);
        var areas = GameData.Instance.Assets.Get("kOverworld_Entrance_Area");
        var poss = GameData.Instance.Assets.Get("kOverworld_Entrance_Pos");
        bool changed = false;
        for (int i = 0; i * 2 + 1 < areas.Length && i * 2 + 1 < poss.Length; i++)
            if (BitConverter.ToUInt16(areas, i * 2) == (int)area && BitConverter.ToUInt16(poss, i * 2) == pos)
            {
                Put16(areas, i * 2, 0xffff);   // no (int)area has that key: never found again
                changed = true;
            }
        if (changed)
            GameData.Instance.Assets.Replace("kOverworld_Entrance_Area", areas);
    }

    private void Append16(string asset, int v)
    {
        var a = GameData.Instance.Assets.Get(asset);
        var b = new byte[a.Length + 2];
        a.CopyTo(b, 0);
        Put16(b, a.Length, v);
        GameData.Instance.Assets.Replace(asset, b);
    }

    private int U16(string asset, int i) => BitConverter.ToUInt16(GameData.Instance.Assets.Get(asset), i * 2);
    private void Put16(byte[] b, int o, int v) { b[o] = (byte)v; b[o + 1] = (byte)(v >> 8); }
}
