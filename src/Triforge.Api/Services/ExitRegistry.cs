using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;
using A = Triforge.ZeldaGame.Assets;

namespace Triforge.Api;

/// <summary>
/// Exits: where Link lands on the overworld when he leaves a room outdoors, or where a warp puts him (kExitData:
/// area, Link, scroll, camera). The game has 79, each the way out of one of its rooms
/// (<c>Game.World.Exits[RoomId.Sanctuary]</c>); mods add more with <see cref="Add"/>, as many as they
/// like. Use one with <see cref="Room.Exit"/>, <see cref="ModWorldRegistry.AddWarp"/> or <see cref="ModWorldRegistry.Warp(ModWorld, Exit)"/>;
/// change where one puts Link with <see cref="Exit.Set"/>.
/// </summary>
public sealed partial class ExitRegistry
{
    /// <summary>The one ExitRegistry (<c>Game</c> gives it).</summary>
    internal static readonly ExitRegistry Instance = new();

    private ExitRegistry() { }

    private readonly Dictionary<int, Exit> _exits = new();

    /// <summary>The game's exit out of one of its rooms (throws when the room has none: <see cref="Find"/>).</summary>
    public Exit this[RoomId room] => Find(room) ?? throw new KeyNotFoundException($"no exit out of {room}");

    /// <summary>The game's exit out of one of its rooms, or null.</summary>
    public Exit Find(RoomId room)
    {
        var rooms = GameData.Instance.Assets.Get("kExitDataRooms");
        for (int i = 0; i < rooms.Length / 2; i++)
            if ((rooms[i * 2] | rooms[i * 2 + 1] << 8) == (int)room)
                return this[i];
        return null;
    }

    /// <summary>Every exit: the game's, then the mods'.</summary>
    public IEnumerable<Exit> All { get { for (int i = 0; i < Count; i++) yield return this[i]; } }

    internal Exit this[int id] => (uint)id < (uint)Count ? _exits.TryGetValue(id, out var e) ? e : _exits[id] = new Exit(id)
        : throw new ArgumentOutOfRangeException(nameof(id), $"no exit {id}");

    /// <summary>Number of exits (the game's and the mods').</summary>
    public int Count => (int)A.GetAssetSize(A.kExitDataRooms_idx) / 2;

    /// <summary>
    /// Adds an exit putting Link at tile (tileX, tileY) of an area (16-pixel tiles from the area's top left, like
    /// <see cref="WorldRegistry.Overworld"/>; area 0x40 and up: the Dark World; for a large area, its top left area index),
    /// facing down, with the view around him.
    /// </summary>
    public Exit Add(AreaId area, int tileX, int tileY)
    {
        if ((int)area < 0 || (int)area > 0x7f)
            throw new ArgumentOutOfRangeException(nameof(area));
        int a = (int)area & 0x3f;
        var baseX = GameData.Instance.Tables.Get<ushort>("kOverworld_OffsetBaseX");
        var baseY = GameData.Instance.Tables.Get<ushort>("kOverworld_OffsetBaseY");
        int size = ModWorldRegistry.Instance.IsLarge(a) ? 1024 : 512;
        return this[AddAt((int)area, baseX[a], baseY[a], size, size, tileX, tileY)];
    }

    // An exit at a tile of an area whose top left is world pixel (ox, oy), sizeX x sizeY pixels (a mod's world gives
    // its own layout's).
    internal int AddAt(int area, int ox, int oy, int sizeX, int sizeY, int tileX, int tileY)
    {
        if (tileX < 0 || tileY < 0 || tileX >= sizeX / 16 || tileY >= sizeY / 16)
            throw new ArgumentOutOfRangeException(nameof(tileX), $"The area is {sizeX / 16} x {sizeY / 16} tiles");
        int x = ox + tileX * 16, y = oy + tileY * 16;

        // The view: Link in its middle, inside the area, on a 16-pixel boundary (so the map loading counters are 0
        // and the first map16 row / column to load is the view's own).
        int sx = Math.Clamp(x - 0x78, ox, ox + sizeX - 0x100) & ~15;
        // (its lowest is 0xe2 above the area's end, as the game keeps it: 2 lines lower, a walk south never came to that end and
        // the view went on for ever)
        int sy = Math.Clamp(y - 0x70, oy, oy + sizeY - 0xe2) & ~15;
        // map16_load_src_off: the view's top left tile in the map buffer; an area larger than 2 x 2 cells has a
        // window of 2 x 2 cells of its map there, put where the view is (OwBigArea).
        int vr = (sy - oy) / 16, vc = (sx - ox) / 16;
        int src = (vr - OwBigArea.WindowOrigin(vr, sizeY / 512)) * 0x80 + (vc - OwBigArea.WindowOrigin(vc, sizeX / 512)) * 2;

        Append8("kExitData_ScreenIndex", area);
        Append16("kExitDataRooms", 0xfffe);   // no room leads here by the game's search
        Append16("kExitData_Map16LoadSrcOff", src);
        Append16("kExitData_ScrollX", sx);
        Append16("kExitData_ScrollY", sy);
        Append16("kExitData_XCoord", x);
        Append16("kExitData_YCoord", y);
        Append16("kExitData_CameraXScroll", sx + 0x85);   // where the view starts following Link
        Append16("kExitData_CameraYScroll", sy + 0x6d);
        Append16("kExitData_NormalDoor", 0);              // no door to draw opened
        Append16("kExitData_FancyDoor", 0);
        Append8("kExitData_Unk1", 0);
        Append8("kExitData_Unk3", 0);
        return Count - 1;
    }

    // the exit table's columns, in the order of the values SetRow takes (the room column is not written)
    private readonly (string Asset, bool Word)[] kColumns =
    {
        ("kExitData_ScreenIndex", false), ("kExitData_Map16LoadSrcOff", true), ("kExitData_ScrollY", true),
        ("kExitData_ScrollX", true), ("kExitData_YCoord", true), ("kExitData_XCoord", true),
        ("kExitData_CameraYScroll", true), ("kExitData_CameraXScroll", true), ("kExitData_Unk1", false),
        ("kExitData_Unk3", false), ("kExitData_NormalDoor", true), ("kExitData_FancyDoor", true),
    };

    // the game's rows of the exits changed (to put back)
    private readonly Dictionary<int, int[]> s_gameRows = new();

    internal void SetRow(int exit, IReadOnlyList<int> values)
    {
        if (exit < 0 || exit >= Count)
            throw new ArgumentOutOfRangeException(nameof(exit));
        if (values == null || values.Count != kColumns.Length)
            throw new ArgumentException($"an exit row is {kColumns.Length} values", nameof(values));
        s_gameRows.TryAdd(exit, GetRow(exit));
        for (int c = 0; c < kColumns.Length; c++)
        {
            var (asset, word) = kColumns[c];
            var b = GameData.Instance.Assets.Get(asset);
            if (word)
            {
                b[exit * 2] = (byte)values[c];
                b[exit * 2 + 1] = (byte)(values[c] >> 8);
            }
            else
                b[exit] = (byte)values[c];
            GameData.Instance.Assets.Replace(asset, b);
        }
    }

    internal int[] GetRow(int exit)
    {
        if (exit < 0 || exit >= Count)
            throw new ArgumentOutOfRangeException(nameof(exit));
        var row = new int[kColumns.Length];
        for (int c = 0; c < kColumns.Length; c++)
        {
            var (asset, word) = kColumns[c];
            var b = GameData.Instance.Assets.Get(asset);
            row[c] = word ? b[exit * 2] | b[exit * 2 + 1] << 8 : b[exit];
        }
        return row;
    }

    internal bool IsChanged(int exit) => s_gameRows.ContainsKey(exit);

    internal void RestoreRow(int exit)
    {
        if (s_gameRows.Remove(exit, out var row))
        {
            SetRow(exit, row);
            s_gameRows.Remove(exit);
        }
    }

    private void Append8(string asset, int v)
    {
        var a = GameData.Instance.Assets.Get(asset);
        var b = new byte[a.Length + 1];
        a.CopyTo(b, 0);
        b[^1] = (byte)v;
        GameData.Instance.Assets.Replace(asset, b);
    }

    private void Append16(string asset, int v)
    {
        var a = GameData.Instance.Assets.Get(asset);
        var b = new byte[a.Length + 2];
        a.CopyTo(b, 0);
        b[^2] = (byte)v;
        b[^1] = (byte)(v >> 8);
        GameData.Instance.Assets.Replace(asset, b);
    }
}

/// <summary>
/// An exit (<see cref="WorldRegistry.Exits"/>): where it puts Link on the overworld, as the game stores it - 12 values
/// (Archipelago's door_addresses order without the room): area, map16 load offset, scroll y, scroll x, Link's y,
/// Link's x, camera y, camera x, the two map loading counters (unknown 1, 2), the doors drawn opened (door 1, 2).
/// </summary>
public sealed class Exit
{
    internal Exit(int id) => Number = id;

    internal int Number { get; }
    private int Id => Number;

    /// <summary>The room of the game's it is the way out of; null: none (a mod's exit).</summary>
    public RoomId? Room
    {
        get
        {
            var rooms = GameData.Instance.Assets.Get("kExitDataRooms");
            int r = rooms[Number * 2] | rooms[Number * 2 + 1] << 8;
            return r < 0x1000 ? (RoomId)r : null;
        }
    }

    /// <summary>Its 12 values now (a copy).</summary>
    public IReadOnlyList<int> Values => ExitRegistry.Instance.GetRow(Id);

    /// <summary>The overworld area it puts Link in.</summary>
    public AreaId Area => (AreaId)Values[0];

    /// <summary>Makes it put Link elsewhere (its 12 values); the rooms leading to it stay the same.</summary>
    public void Set(IReadOnlyList<int> values) => ExitRegistry.Instance.SetRow(Id, values);

    /// <summary>A mod changed it (<see cref="Set"/>).</summary>
    public bool IsChanged => ExitRegistry.Instance.IsChanged(Id);

    /// <summary>The game's own values back.</summary>
    public void Reset() => ExitRegistry.Instance.RestoreRow(Id);

    /// <summary>Its room (its number when it has no room) and its area, for logs.</summary>
    public override string ToString() => Room is { } r ? $"exit of {r} ({Area})" : $"exit {Id} ({Area})";
}
