using System;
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
