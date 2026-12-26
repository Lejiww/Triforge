using System;
using Triforge.Snes;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>Port: the rooms of the game's dungeon Link is in, as its map (X) lays them out, for a map drawn elsewhere. Reads only.</summary>
public static partial class Messaging
{
    /// <summary>No room at that place of a floor.</summary>
    internal const int NoRoom = 0xf;

    /// <summary>Link is in a dungeon of the game that has a map.</summary>
    internal static bool InMappedDungeon => player_is_indoors != 0 && cur_palace_index_x2 >> 1 < kDungMap_Tab5.Length;

    /// <summary>The dungeon's floors, from the lowest (-1: the first basement) to the highest (0: the ground floor).</summary>
    internal static (int Low, int High) DungeonFloors()
    {
        int t = kDungMap_Tab5[cur_palace_index_x2 >> 1];
        return (-(t & 0xf), (t >> 4 & 0xf) - 1);
    }

    /// <summary>The 25 rooms of a floor, five a row (<see cref="NoRoom"/>: none there).</summary>
    internal static int[] DungeonFloorRooms(int floor)
    {
        var rooms = new int[25];
        Array.Fill(rooms, NoRoom);
        var layout = GetDungmapFloorLayout();
        int from = (floor - DungeonFloors().Low) * 25;
        if (layout.ptr != null && from >= 0 && from + 25 <= layout.size)
            for (int i = 0; i < 25; i++)
                rooms[i] = layout.ptr[layout.offset + from + i];
        return rooms;
    }

    /// <summary>A floor's side on the map, in tiles: five rooms of 2 x 2.</summary>
    internal const int FloorTiles = 10;

    private const int kBlankTile = 0xb00;

    /// <summary>
    /// A floor as the map draws it, 10 x 10 tiles (0: nothing there): each quarter of a room in its own shape once Link was in
    /// it, and with the dungeon's map all the others, dim.
    /// </summary>
    internal static ushort[] DungeonFloorTiles(int floor)
    {
        var tiles = new ushort[FloorTiles * FloorTiles];
        var layout = GetDungmapFloorLayout();
        var rooms = DungeonFloorRooms(floor);
        int mask = kUpperBitmasks[cur_palace_index_x2 >> 1], here = DungeonMapRoom();
        for (int i = 0; i < rooms.Length; i++)
        {
            if (rooms[i] == NoRoom)
                continue;
            int count = 0;   // (as DungeonMap_DrawSingleRowOfRooms finds the room's shape)
            for (int k = 0; layout.ptr[layout.offset + k] != rooms[i]; k++)
                count += layout.ptr[layout.offset + k] != NoRoom ? 1 : 0;
            int shape = GetOtherDungmapInfo(count) * 4, seen = (Get_save_dung_info(rooms[i]) | (rooms[i] == here ? dung_quadrants_visited : 0)) & 0xf;
            for (int q = 0; q < 4; q++)
                if (DungeonMap_RoomQuadrant(kDungMap_Tab23[shape + q], seen, 8 >> q, mask) is var tile && tile != kBlankTile)
                    tiles[(i / 5 * 2 + q / 2) * FloorTiles + i % 5 * 2 + q % 2] = tile;
        }
        return tiles;
    }

    /// <summary>The picture of <see cref="DungeonFloorTiles"/>, 80 x 80, with the map's own graphics and colors from the game's data.</summary>
    internal static Ppu.ExtImage DungeonFloorPicture(ushort[] tiles) => LoadGfx.DungeonMapPicture(tiles, FloorTiles, cur_palace_index_x2 >> 1);

    /// <summary>The boss's skull, and where the map puts it in his room (pixels of the 16 a room has).</summary>
    internal static (Ppu.ExtImage Picture, int X, int Y) DungeonBossMark()
    {
        int dung = cur_palace_index_x2 >> 1, at = kDungMap_Tab37[dung];
        return (LoadGfx.DungeonMapSkull(dung), at >> 8 & 0xff, at & 0xff);
    }

    /// <summary>The room Link is in, as the map shows it (three rooms stand for others there).</summary>
    internal static int DungeonMapRoom()
    {
        int at = Array.IndexOf(kDungMap_Tab21, dungeon_room_index);
        return (at < 0 ? dungeon_room_index : kDungMap_Tab22[at]) & 0xff;
    }

    /// <summary>The boss's room and its floor, as the compass shows it; null: no compass, no boss there, or it is beaten.</summary>
    internal static (int Room, int Floor)? DungeonBoss()
    {
        int dung = cur_palace_index_x2 >> 1, room = (byte)kDungMap_Tab25[dung];
        return HasDungeonCompass && kDungMap_Tab28[dung] >= 0 && (Get_save_dung_info(room) & 0x800) == 0 ? (room, (sbyte)kDungMap_Tab28[dung]) : null;
    }

    internal static bool HasDungeonMap => (link_dungeon_map & kUpperBitmasks[cur_palace_index_x2 >> 1]) != 0;
    private static bool HasDungeonCompass => (link_compass & kUpperBitmasks[cur_palace_index_x2 >> 1]) != 0;
}
