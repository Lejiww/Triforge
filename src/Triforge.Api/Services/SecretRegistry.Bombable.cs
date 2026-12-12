using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

// Game.World.Secrets: the rooms' walls and the caves a bomb opens (its summary is with the class's main part).
public sealed partial class SecretRegistry
{
    /// <summary>The one SecretRegistry (<c>Game</c> gives it).</summary>
    internal static readonly SecretRegistry Instance = new();

    private SecretRegistry() { }

    /// <summary>Where they are (world pixels, the wall's or the cave mouth's top left).</summary>
    public List<(int X, int Y)> BombableWalls()
    {
        var l = new List<(int, int)>();
        if (main_module_index != 7 && main_module_index != 9)
            return l;
        if (player_is_indoors != 0)
        {
            int slots = RoomStore.AllDoors(dungeon_room_index) ? DoorSlots.Max : 16;   // a mod's room: all its slots
            for (int j = 0; j < slots; j++)
            {
                int type = Get_door_type_and_slot(j) & 0xfe;
                if (type != Triforge.ZeldaGame.Dungeon.kDoorType_BreakableWall && type != 0x2a && type != 0x2e)
                    continue;
                int addr = Get_dung_door_tilemap_address(j), cell = (addr >> 1) & 0xfff;
                bool shut = false;
                foreach (int d in new[] { 0, 1, 64, 65 })
                {
                    int at = (cell + d) & 0xfff, attr = Get_dung_bg2_attr_table(at);
                    if ((attr & 0xf0) == 0xf0 && DoorSlots.SlotAt(at, attr) == j) shut = true;
                }
                if (shut)
                    l.Add((((addr & 0x7e) << 2) + dung_loade_bgoffs_h_copy, ((addr & 0x1f80) >> 4) + dung_loade_bgoffs_v_copy));
            }
            return l;
        }
        if (overworld_screen_index >= 0x80 || GameHost.InModWorld != null || (Get_save_ow_event_info((byte)overworld_screen_index) & 2) != 0)
            return l;
        byte[] data = Assets.GetAssetPtr(Assets.kOverworldSecrets_idx);
        int ptr = Assets.GetAssetOffset(Assets.kOverworldSecrets_idx) + Assets.GetAssetU16(Assets.kOverworldSecrets_Offs_idx, overworld_screen_index);
        for (; ; ptr += 3)
        {
            ushort pos = BitConverter.ToUInt16(data, ptr);
            if (pos == 0xffff)
                break;
            if (data[ptr + 2] != 0x84)
                continue;
            pos &= 0x7fff;
            l.Add(((overworld_offset_base_x << 3) + (pos & 0x7f) * 8, overworld_offset_base_y + (pos >> 7) * 16));
        }
        return l;
    }
}
