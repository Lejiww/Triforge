using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;

using Triforge.Modding;

namespace Triforge.Api;

// Game.World.Entrances: what an entrance shuffle needs of the game (its summary is with the class's main part).
public sealed partial class EntranceRegistry
{
    /// <summary>The one EntranceRegistry (<c>Game</c> gives it).</summary>
    internal static readonly EntranceRegistry Instance = new();

    private EntranceRegistry() { }

    /// <summary>The doors drawn opened when Link comes back out of the room he just entered (the game's
    /// ow_entrance_value and big_rock_starting_address: a door's tile position, 0 none), asked as he enters; null: the
    /// entrance's own (the door the game has for it). One mod's answer at a time.</summary>
    public Func<(int Normal, int Fancy)?> DoorFrame
    {
        get => ModHost.Doors.EntranceDoorFrame;
        set => ModHost.Doors.EntranceDoorFrame = value;
    }

    /// <summary>Link walks down into the room he enters (the game: by the tavern's back door); null: the game's. One mod's answer at a time.</summary>
    public Func<bool?> WalkDownInto
    {
        get => ModHost.Doors.WalkDownInto;
        set => ModHost.Doors.WalkDownInto = value;
    }

    /// <summary>The spawn menu's place chosen (0-2) starts Link outside its room's exit, in the overworld. One mod's answer at a time.</summary>
    public Func<int, bool> StartAtExit
    {
        get => ModHost.Doors.StartAtExit;
        set => ModHost.Doors.StartAtExit = value;
    }

    /// <summary>
    /// Where Link comes out of a cave of one door when he did not come in by a door (a starting point in it): an exit
    /// row as <see cref="Exit.Set"/> takes it (area, map16 load offset, scroll y x, Link's y x, camera y x, the two
    /// map loading counters, door 1 2), the doors as the entrance's (z3randomizer's AllowStartFromSingleEntranceCave).
    /// </summary>
    public void SetCaveExit(IReadOnlyList<int> row)
    {
        if (row == null || row.Count != 12)
            throw new ArgumentException("an exit row is 12 values", nameof(row));
        Ram.TM_copy_exit = 0x16;
        Ram.BG2VOFS_copy2_exit = (ushort)row[2];
        Ram.BG2HOFS_copy2_exit = (ushort)row[3];
        Ram.link_y_coord_exit = (ushort)(row[4] + 0x10);
        Ram.link_x_coord_exit = (ushort)row[5];
        Ram.camera_y_coord_scroll_low_exit = (ushort)row[6];
        Ram.camera_x_coord_scroll_low_exit = (ushort)row[7];
        Ram.map16_load_src_off_exit = (ushort)row[1];
        int u1 = (sbyte)(byte)row[8], u3 = (sbyte)(byte)row[9];
        Ram.overworld_unk1_exit = (ushort)u1;
        Ram.overworld_unk3_exit = (ushort)u3;
        Ram.overworld_unk1_neg_exit = (ushort)-u1;
        Ram.overworld_unk3_neg_exit = (ushort)-u3;
        Ram.overworld_area_index_exit = Ram.overworld_screen_index_exit = (ushort)(row[0] & 0xff);
        Ram.ow_entrance_value = (ushort)row[10];
        Ram.big_rock_starting_address = (ushort)row[11];
    }

}
