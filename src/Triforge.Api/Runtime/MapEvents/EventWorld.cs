using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// The game's world as the events change it (the plan's phase 6.B): a tile of the map Link is in made like another of
/// the same map, at once (as the game draws a lifted bush or a pushed block: its tile, what Link meets there, its
/// picture sent to the screen) and kept in the game file (put again each time Link comes into that map); the room's
/// shutter doors opened or closed with the game's own animation; a room's chests and its boss; a dungeon's map,
/// compass and big key; the pendants and crystals; the story's step.
/// </summary>
internal static class EventWorld
{
    private static ModFileData Data => Game.Scripts.SavedValues;
    private static string TilesKey(string map) => "Tiles:" + map;

    // ---------------------------------------------------------------- tiles

    // an area's 16-pixel tile in the game's tilemap of the area Link is in (the place the game's own code finds it at)
    private static ushort AreaPos(int tx, int ty)
    {
        int wx = (Game.Memory.overworld_area_index & 7) * 512 + tx * 16, wy = ((Game.Memory.overworld_area_index & 0x3f) >> 3) * 512 + ty * 16;
        return (ushort)(((wy - Game.Memory.overworld_offset_base_y) & Game.Memory.overworld_offset_mask_y) * 8 | (((wx >> 3) - Game.Memory.overworld_offset_base_x) & Game.Memory.overworld_offset_mask_x));
    }

    // a room's 8-pixel cell (its lower layer, 64 x 64 of them)
    private static int RoomCell(int tx, int ty) => (ty * 2) * 64 + tx * 2;

    /// <summary>What a tile of the map Link is in is now (an area: its 16 x 16 tile; a room: its 4 small tiles and their kinds).</summary>
    private static int[] Read(bool room, int tx, int ty)
    {
        if (!room) return new[] { (int)Game.Memory.Get_overworld_tileattr(AreaPos(tx, ty) >> 1) };
        int p = RoomCell(tx, ty);
        int[] at = { p, p + 1, p + 64, p + 65 };
        return at.Select(i => (int)Game.Memory.Get_dung_bg2(i)).Concat(at.Select(i => (int)Game.Memory.Get_dung_bg2_attr_table(i))).ToArray();
    }

    /// <summary>A tile of the map Link is in made what <paramref name="v"/> holds, its picture sent to the screen.</summary>
    private static void Write(bool room, int tx, int ty, int[] v)
    {
        if (!room)
        {
            Game.World.Overworld.ShowTile(tx, ty, v[0]);
            return;
        }
        if (v.Length < 8) return;
        Game.World.Rooms.ShowTile(tx, ty, v.Take(4).Select(t => (ushort)t).ToArray(), v.Skip(4).Take(4).Select(t => (byte)t).ToArray());
    }

    private static bool InRoom(string map) => map.StartsWith("room");

    /// <summary>
    /// A tile of the map Link is in (<paramref name="map"/>) made like the one at (<paramref name="fx"/>, <paramref name="fy"/>)
    /// of the same map (16-pixel tiles from its top left), now and each time Link comes in again (kept in the game file).
    /// </summary>
    public static bool ChangeTile(string map, int x, int y, int fx, int fy)
    {
        if (map == null) return false;
        var (nx, ny) = map.StartsWith("map") ? WorldBook.LastTile(Convert.ToInt32(map[4..], 16)) : InRoom(map) ? (31, 31) : (63, 63);
        if (map != MapEventRunner.MapNow() || x < 0 || y < 0 || fx < 0 || fy < 0 || x > nx || y > ny || fx > nx || fy > ny) return false;
        bool room = InRoom(map);
        var v = Read(room, fx, fy);
        Write(room, x, y, v);
        var kept = Data.Get<List<int[]>>(TilesKey(map), null) ?? new();
        kept.RemoveAll(k => k.Length > 2 && k[0] == x && k[1] == y);
        kept.Add(new[] { x, y }.Concat(v).ToArray());
        Data.Set(TilesKey(map), kept);
        return true;
    }

    /// <summary>The tiles the events changed in a map, put again as Link comes into it (a few each frame, as the game sends tiles).</summary>
    public static IEnumerable<int[]> Changed(string map) => Data.Get<List<int[]>>(TilesKey(map), null) ?? Enumerable.Empty<int[]>();

    public static void PutBack(string map, int[] k)
    {
        if (map != MapEventRunner.MapNow() || k.Length < 3) return;
        Write(InRoom(map), k[0], k[1], k[2..]);
    }

    // ---------------------------------------------------------------- the room's shutter doors

    /// <summary>The room's shutter doors opened (or closed) as the game does when its enemies are beaten: their animation, their sound.</summary>
    public static bool Shutters(bool open)
    {
        if (Game.Memory.player_is_indoors == 0 || Game.Memory.main_module_index != 7 || Game.Memory.submodule_index != 0) return false;
        int down = open ? 0 : 1;
        if (Game.Memory.dung_flag_trapdoors_down == down) return true;
        Game.Memory.dung_flag_trapdoors_down = (byte)down;
        Game.Memory.dung_cur_door_pos = 0;
        Game.Memory.door_animation_step_indicator = 0;
        Game.Memory.sound_effect_2 = (byte)(open ? 0x1b : 0x25);
        Game.Memory.submodule_index = 5;
        return true;
    }

    // ---------------------------------------------------------------- rooms, dungeons, prizes, the story

    private static Room RoomOf(string map) =>
        map != null && InRoom(map) && int.TryParse(map[(map.IndexOf(':') + 1)..], System.Globalization.NumberStyles.HexNumber, null, out int id) ? Game.World.Rooms[(RoomId)id] : null;

    /// <summary>A chest of a room (0-5) opened or closed in the game file (a room Link is in: as it is drawn next).</summary>
    public static void SetChest(string map, int chest, bool opened) => RoomOf(map)?.SetChestOpened(Math.Clamp(chest, 0, 5), opened);
    public static bool ChestOpened(string map, int chest) => RoomOf(map)?.IsChestOpened(Math.Clamp(chest, 0, 5)) ?? false;

    // the game file's boss mark of a room (its flags' 0x800)
    public static void SetBoss(string map, bool beaten) { if (RoomOf(map) is { } r) r.Flags = beaten ? r.Flags | 0x800 : r.Flags & ~0x800; }
    public static bool BossBeaten(string map) => RoomOf(map) is { } r && (r.Flags & 0x800) != 0;

    /// <summary>A dungeon of the game: the one Link is in (-1), or its number.</summary>
    private static Triforge.Api.Dungeon DungeonOf(int d)
    {
        if (d < 0) return Game.World.CurrentDungeon;
        return d < Game.World.Dungeons.Count ? Game.World.Dungeons[(DungeonId)d] : null;
    }

    /// <summary>A dungeon's map (0), compass (1) or big key (2) given or taken.</summary>
    public static void SetDungeonItem(int dungeon, int what, bool has)
    {
        if (DungeonOf(dungeon) is not { } d) return;
        if (what == 0) d.HasMap = has; else if (what == 1) d.HasCompass = has; else d.HasBigKey = has;
    }

    public static bool HasDungeonItem(int dungeon, int what) => DungeonOf(dungeon) is { } d && (what == 0 ? d.HasMap : what == 1 ? d.HasCompass : d.HasBigKey);

    /// <summary>A pendant (kind 0: 1 Courage, 2 Power, 3 Wisdom) or a crystal (kind 1: 1-7) given or taken.</summary>
    public static void SetPrize(int kind, int number, bool has)
    {
        if (number == 0)   // (the dungeon Link is in: its own prize, as the game gives it - a mod's dungeon has none of the game's)
        {
            int own = Game.World.Dungeons.PrizeBitHere;
            if (own == 0) return;
            if (kind == 0) Game.Memory.link_which_pendants = (byte)(has ? Game.Memory.link_which_pendants | own : Game.Memory.link_which_pendants & ~own);
            else Game.Memory.link_has_crystals = (byte)(has ? Game.Memory.link_has_crystals | own : Game.Memory.link_has_crystals & ~own);
            return;
        }
        int bit = new DungeonPrize(kind == 0 ? PrizeKind.Pendant : PrizeKind.Crystal, Math.Clamp(number, 1, kind == 0 ? 3 : 7)).Bit;
        if (kind == 0) Game.Memory.link_which_pendants = (byte)(has ? Game.Memory.link_which_pendants | bit : Game.Memory.link_which_pendants & ~bit);
        else Game.Memory.link_has_crystals = (byte)(has ? Game.Memory.link_has_crystals | bit : Game.Memory.link_has_crystals & ~bit);
    }

    public static bool HasPrize(int kind, int number) =>
        new DungeonPrize(kind == 0 ? PrizeKind.Pendant : PrizeKind.Crystal, Math.Clamp(number, 1, kind == 0 ? 3 : 7)).Has;

    /// <summary>How many pendants (0) or crystals (1) Link has.</summary>
    public static int PrizeCount(int kind) => System.Numerics.BitOperations.PopCount(kind == 0 ? (uint)(Game.Memory.link_which_pendants & 7) : (uint)(Game.Memory.link_has_crystals & 0x7f));
}
