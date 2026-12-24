using System;
using System.Diagnostics;

namespace Triforge.ZeldaGame;

/// <summary>
/// Tile collision detection for player movement.
/// Ported from tile_detect.c / tile_detect.h
/// </summary>
public static partial class TileDetect
{
    private static readonly byte[] kDetectTiles_tab0 = { 8, 24, 0, 15 };
    private static readonly byte[] kDetectTiles_tab1 = { 0, 0, 8, 8 };
    private static readonly byte[] kDetectTiles_tab2 = { 8, 8, 16, 16 };
    private static readonly byte[] kDetectTiles_tab3 = { 15, 15, 23, 23 };
    private static readonly sbyte[] kDetectTiles_tab4 = { 7, 24, -1, 16 };
    private static readonly byte[] kDetectTiles_tab5 = { 0, 0, 8, 8 };
    private static readonly byte[] kDetectTiles_tab6 = { 15, 15, 23, 23 };

    public static void TileDetect_Movement_Y(ushort direction)
    {
        Debug.Assert(direction < 4);
        TileDetect_ResetState();
        Ram.tiledetect_pit_tile = 0;

        Ram.Set_tiledetect_which_y_pos(0, (ushort)(Ram.link_y_coord + kDetectTiles_tab0[direction]));
        ushort y = (ushort)(Ram.Get_tiledetect_which_y_pos(0) & Ram.tilemap_location_calc_mask);
        ushort x0 = (ushort)(((Ram.link_x_coord + kDetectTiles_tab1[direction]) & Ram.tilemap_location_calc_mask) >> 3);
        ushort x1 = (ushort)(((Ram.link_x_coord + kDetectTiles_tab2[direction]) & Ram.tilemap_location_calc_mask) >> 3);
        ushort x2 = (ushort)(((Ram.link_x_coord + kDetectTiles_tab3[direction]) & Ram.tilemap_location_calc_mask) >> 3);
        Ram.scratch_1 = (ushort)x2;
        TileDetection_Execute(x0, y, 1);
        TileDetection_Execute(x1, y, 2);
        TileDetection_Execute(x2, y, 4);
    }

    public static void TileDetect_Movement_X(ushort direction)
    {
        Debug.Assert(direction < 4);
        TileDetect_ResetState();
        Ram.tiledetect_pit_tile = 0;

        ushort x = (ushort)(((Ram.link_x_coord + kDetectTiles_tab0[direction]) & Ram.tilemap_location_calc_mask) >> 3);
        ushort y0 = (ushort)((Ram.link_y_coord + kDetectTiles_tab1[direction]) & Ram.tilemap_location_calc_mask);
        Ram.Set_tiledetect_which_y_pos(0, (ushort)(Ram.link_y_coord + kDetectTiles_tab2[direction]));
        ushort y1 = (ushort)(Ram.Get_tiledetect_which_y_pos(0) & Ram.tilemap_location_calc_mask);
        Ram.Set_tiledetect_which_y_pos(1, (ushort)(Ram.link_y_coord + kDetectTiles_tab3[direction]));
        ushort y2 = (ushort)(Ram.Get_tiledetect_which_y_pos(1) & Ram.tilemap_location_calc_mask);
        TileDetection_Execute(x, y0, 1);
        TileDetection_Execute(x, y1, 2);
        TileDetection_Execute(x, y2, 4);
    }

    public static void TileDetect_Movement_VerticalSlopes(ushort direction)
    {
        Debug.Assert(direction < 4);
        TileDetect_ResetState();
        Ram.tiledetect_pit_tile = 0;

        ushort y = (ushort)((Ram.link_y_coord + kDetectTiles_tab4[direction]) & Ram.tilemap_location_calc_mask);
        ushort x0 = (ushort)(((Ram.link_x_coord + kDetectTiles_tab5[direction]) & Ram.tilemap_location_calc_mask) >> 3);
        ushort x1 = (ushort)(((Ram.link_x_coord + kDetectTiles_tab6[direction]) & Ram.tilemap_location_calc_mask) >> 3);
        TileDetection_Execute(x0, y, 1);
        TileDetection_Execute(x1, y, 2);
    }

    public static void TileDetect_Movement_HorizontalSlopes(ushort direction)
    {
        Debug.Assert(direction < 4);
        TileDetect_ResetState();
        Ram.tiledetect_pit_tile = 0;

        ushort x = (ushort)(((Ram.link_x_coord + kDetectTiles_tab4[direction]) & Ram.tilemap_location_calc_mask) >> 3);
        ushort y0 = (ushort)((Ram.link_y_coord + kDetectTiles_tab5[direction]) & Ram.tilemap_location_calc_mask);
        ushort y1 = (ushort)((Ram.link_y_coord + kDetectTiles_tab6[direction]) & Ram.tilemap_location_calc_mask);
        TileDetection_Execute(x, y0, 1);
        TileDetection_Execute(x, y1, 2);
    }

    private static readonly short[] kDoSwordInteractionWithTiles_y_C = { 20, 20, 20, 20, 4, 28, 16, 16, 22, 22, 22, 22, 4, 24, 16, 16, 16, 16, 16, 16, 20, 20, 23, 23, -4, 36, 16, 16, 4, 28, 16, 16, 4, 28, 16, 16, 4, 4, 28, 28 };

    public static void TileDetect_MainHandler(byte item)
    {
        Ram.tiledetect_pit_tile = 0;
        TileDetect_ResetState();
        ushort o;

        if (item == 8)
        {
            int a = Ram.state_for_spin_attack - 2;
            if (a < 0 || a >= 8)
                return;
            byte[] kDoSwordInteractionWithTiles_o = { 10, 6, 14, 2, 12, 4, 8, 0 };
            o = (ushort)(kDoSwordInteractionWithTiles_o[a] + 0x40);
        }
        else
        {
            o = (ushort)(item * 8 + Ram.link_direction_facing);
        }
        o >>= 1;

        sbyte[] kDoSwordInteractionWithTiles_x = { 8, 8, 8, 8, 6, 8, -1, 22, 19, 19, 0, 19, 6, 8, -1, 22, 8, 8, 8, 8, 8, 8, 0, 15, 6, 8, -10, 29, 6, 8, -6, 22, 6, 8, -4, 22, -4, 22, -4, 22 };
        short[] kDoSwordInteractionWithTiles_y = VersionTables.Shorts("kDoSwordInteractionWithTiles_y", kDoSwordInteractionWithTiles_y_C);
        ushort x = (ushort)(((Ram.link_x_coord + kDoSwordInteractionWithTiles_x[o]) & Ram.tilemap_location_calc_mask) >> 3);
        ushort y = (ushort)((Ram.link_y_coord + kDoSwordInteractionWithTiles_y[o]) & Ram.tilemap_location_calc_mask);

        if (item == 1 || item == 2 || item == 3 || item == 6 || item == 7 || item == 8)
        {
            TileBehavior_HandleItemAndExecute(x, y);
            return;
        }

        TileDetection_Execute(x, y, 1);

        if (item == 5)
            return;

        if ((Ram.tiledetect_thick_grass & 0x10) != 0)
        {
            byte tx = (byte)((Ram.link_x_coord + 0) & 0xf);
            byte ty = (byte)((Ram.link_y_coord + 8) & 0xf);

            if ((ty < 4 || ty >= 11) && (tx < 4 || tx >= 12) && Ram.countdown_for_blink == 0 && Ram.link_auxiliary_state == 0)
            {
                if (Ram.player_is_indoors != 0)
                {
                    if (DungBigRoom.GlideBeforeExit())
                        return;   // port: a mod's big room: the view first glides inside the part Link warps from
                    Dungeon.Dungeon_FlagRoomData_Quadrants();
                    Misc.Ancilla_Sfx2_Near(0x33);
                    Ram.link_speed_setting = 0;
                    Ram.submodule_index = 21;
                    Ram.g_ram[0xA2] = (byte)Ram.dungeon_room_index; // BYTE(dungeon_room_index_prev) = dungeon_room_index
                    Ram.g_ram[0xA0] = Ram.Get_dung_hdr_travel_destinations(0); // BYTE(dungeon_room_index) = destinations[0]
                    if (RoomStore.CurTravelHi[0] >= 0) Ram.g_ram[0xA1] = (byte)RoomStore.CurTravelHi[0];   // port: a mod's hole to another bank
                    Player.HandleLayerOfDestination();
                }
                else if (Ram.link_triggered_by_whirlpool_sprite == 0)
                {
                    Player.DoSwordInteractionWithTiles_Mirror();
                }
            }
        }
        else
        {
            Ram.link_triggered_by_whirlpool_sprite = 0;
            if ((Ram.tiledetect_thick_grass & 1) != 0)
            {
                Ram.draw_water_ripples_or_grass = 2;
                if (!Player.Link_PermissionForSloshSounds() && Ram.link_auxiliary_state == 0)
                    Misc.Ancilla_Sfx2_Near(26);
                return;
            }

            if ((Ram.tiledetect_shallow_water & 1) != 0)
            {
                Ram.draw_water_ripples_or_grass = 1;

                if (Ram.player_is_indoors == 0 && Ram.link_is_in_deep_water != 0 && Ram.link_is_bunny_mirror == 0)
                {
                    if (Ram.link_item_flippers != 0)
                    {
                        Ram.link_is_in_deep_water = 0;
                        Ram.link_direction_last = Ram.link_some_direction_bits;
                        Ram.link_player_handler_state = 0;
                    }
                }
                else if (!Player.Link_PermissionForSloshSounds())
                {
                    if ((byte)Ram.overworld_screen_index == 0x70)
                        Misc.Ancilla_Sfx2_Near(27);
                    else if (Ram.link_auxiliary_state == 0)
                        Misc.Ancilla_Sfx2_Near(28);
                }
                return;
            }

            if (Ram.player_is_indoors == 0 && Ram.link_is_in_deep_water == 0 && (Ram.tiledetect_deepwater & 1) != 0)
            {
                Ram.draw_water_ripples_or_grass = 1;
                if (!Player.Link_PermissionForSloshSounds())
                {
                    if ((byte)Ram.overworld_screen_index == 0x70)
                        Misc.Ancilla_Sfx2_Near(27);
                    else if (Ram.link_auxiliary_state == 0)
                        Misc.Ancilla_Sfx2_Near(28);
                }
                return;
            }
        }

        // else_6
        Ram.draw_water_ripples_or_grass = 0;

        if ((Ram.tiledetect_spike_floor_and_tile_triggers & 1) != 0)
        {
            Ram.byte_7E02ED = 1;
            return;
        }

        Ram.byte_7E02ED = 0;

        if ((Ram.tiledetect_spike_floor_and_tile_triggers & 0x10) != 0)
        {
            Ram.link_give_damage = 0;
            if (Ram.link_cape_mode == 0 && !(Player.SearchForByrnaSpark() && !GameHost.Items.ByrnaNoProtection) && Ram.countdown_for_blink == 0)   // port: Game.ItemFunctions
            {
                Ram.link_need_for_poof_for_transform = 0;
                Ram.link_timer_tempbunny = 0;
                if (GameHost.StoryAnswer(GameHost.kStoryMoonPearl, Ram.link_item_moon_pearl != 0))
                {
                    Ram.link_is_bunny = 0;
                    Ram.link_is_bunny_mirror = 0;
                }
                Ram.link_give_damage = GameHost.World.SpikeFloorDamage(8);   // port: Game.Rules.World
                Player.Link_CancelDash();
                return;
            }
        }

        if ((Ram.tiledetect_icy_floor & 0x11) != 0)
        {
            if (Ram.link_flag_moving != 0)
            {
                if (Ram.link_num_orthogonal_directions != 0)
                    Ram.link_direction_last = Ram.link_some_direction_bits;
            }
            else
            {
                if ((Ram.link_direction & 0xC) != 0)
                    Ram.swimcoll_var7[0] = 0x180;
                if ((Ram.link_direction & 3) != 0)
                    Ram.swimcoll_var7[0] = 0x180;

                Ram.link_flag_moving = (byte)((Ram.tiledetect_icy_floor & 1) != 0 ? 1 : 2);
                Ram.link_some_direction_bits = Ram.link_direction_last;
                Player.Link_ResetSwimmingState();
            }
        }
        else
        {
            if (Ram.link_player_handler_state != 4)
            {
                if (Ram.link_flag_moving != 0)
                    Ram.link_direction_last = Ram.link_some_direction_bits;
                Player.Link_ResetSwimmingState();
            }
            Ram.link_flag_moving = 0;
        }

        if ((Ram.bitfield_spike_cactus_tiles & 0x10) != 0 && Ram.countdown_for_blink == 0)
            Ram.countdown_for_blink = 58;
    }

    private static void TileBehavior_HandleItemAndExecute(ushort x, ushort y)
    {
        byte tile = Misc.HandleItemTileAction_Overworld(x, y);
        TileDetect_ExecuteInner(tile, 0, 1, false);
    }

    public static void Player_TileDetectNearby()
    {
        TileDetect_ResetState();
        Ram.tiledetect_pit_tile = 0;

        ushort x0 = (ushort)(((Ram.link_x_coord + kDetectTiles_tab1[0]) & Ram.tilemap_location_calc_mask) >> 3);
        ushort x1 = (ushort)(((Ram.link_x_coord + kDetectTiles_tab3[0]) & Ram.tilemap_location_calc_mask) >> 3);
        ushort y0 = (ushort)((Ram.link_y_coord + kDetectTiles_tab1[2]) & Ram.tilemap_location_calc_mask);
        ushort y1 = (ushort)((Ram.link_y_coord + kDetectTiles_tab3[2]) & Ram.tilemap_location_calc_mask);

        Ram.scratch_1 = y0;
        TileDetection_Execute(x0, y0, 8);
        TileDetection_Execute(x0, y1, 2);
        TileDetection_Execute(x1, y0, 4);
        TileDetection_Execute(x1, y1, 1);
    }

    public static void Hookshot_CheckTileCollision(int k)
    {
        byte bak0 = (byte)Ram.dungeon_room_index;
        byte bak1 = Ram.link_is_on_lower_level;

        if (Ram.Get_ancilla_arr1(k) != 0)
        {
            if ((byte)Ram.kind_of_in_room_staircase == 0)
                Ram.g_ram[0xA0] += 0x10;  // BYTE(dungeon_room_index) += 0x10
            Ram.link_is_on_lower_level ^= 1;
        }

        ushort xv = Ancilla.Ancilla_GetX(k), yv = Ancilla.Ancilla_GetY(k);
        int dir = Ram.Get_ancilla_dir(k);

        Ram.tiledetect_pit_tile = 0;
        TileDetect_ResetState();
        if (Ram.dung_hdr_collision == 2)
        {
            Ram.link_is_on_lower_level = 1;
            Hookshot_CheckSingleLayerTileCollision(
                (ushort)(xv + Ram.BG1HOFS_copy2 - Ram.BG2HOFS_copy2),
                (ushort)(yv + Ram.BG1VOFS_copy2 - Ram.BG2VOFS_copy2), dir);
            Ram.link_is_on_lower_level = 0;
        }
        Hookshot_CheckSingleLayerTileCollision(xv, yv, dir);

        Ram.link_is_on_lower_level = bak1;
        Ram.dungeon_room_index = (ushort)((Ram.dungeon_room_index & 0xFF00) | bak0);
    }

    public static void Hookshot_CheckSingleLayerTileCollision(ushort x, ushort y, int dir)
    {
        byte[] kHookShot_CheckColl_X = { 0, 15, 0, 15, 0, 0, 8, 8 };
        byte[] kHookShot_CheckColl_Y = { 0, 0, 7, 7, 0, 15, 0, 15 };
        ushort y0 = (ushort)((y + kHookShot_CheckColl_Y[dir * 2 + 0]) & Ram.tilemap_location_calc_mask);
        ushort y1 = (ushort)((y + kHookShot_CheckColl_Y[dir * 2 + 1]) & Ram.tilemap_location_calc_mask);
        ushort x0 = (ushort)(((x + kHookShot_CheckColl_X[dir * 2 + 0]) & Ram.tilemap_location_calc_mask) >> 3);
        ushort x1 = (ushort)(((x + kHookShot_CheckColl_X[dir * 2 + 1]) & Ram.tilemap_location_calc_mask) >> 3);
        TileDetection_Execute(x0, y0, 1);
        TileDetection_Execute(x1, y1, 2);
    }

    public static void HandleNudgingInADoor(sbyte speed)
    {
        byte y;
        if ((Ram.link_last_direction_moved_towards & 2) != 0)
            y = (byte)((byte)Ram.link_y_coord < 0x80 ? 1 : 0);
        else
            y = (byte)((byte)Ram.link_x_coord < 0x80 ? 3 : 2);

        Ram.tiledetect_pit_tile = 0;
        TileDetect_ResetState();

        sbyte[] kDetectTiles_7_Y = { 8, 23, 16, 16 };
        sbyte[] kDetectTiles_7_X = { 8, 8, 0, 15 };

        ushort x0 = (ushort)(((Ram.link_x_coord + kDetectTiles_7_X[y]) & Ram.tilemap_location_calc_mask) >> 3);
        ushort y0 = (ushort)((Ram.link_y_coord + kDetectTiles_7_Y[y]) & Ram.tilemap_location_calc_mask);

        TileDetection_Execute(x0, y0, 1);

        if (((Ram.R14 | Ram.detection_of_ledge_tiles_horiz_uphoriz) & 3) == 0)
        {
            if (((Ram.tiledetect_vertical_ledge | Ram.detection_of_unknown_tile_types) & 0x33) == 0)
                return;
        }

        if ((Ram.link_last_direction_moved_towards & 2) != 0)
            Ram.link_y_coord = (ushort)(Ram.link_y_coord - speed);
        else
            Ram.link_x_coord = (ushort)(Ram.link_x_coord - speed);
    }

    public static void TileCheckForMirrorBonk()
    {
        Ram.tiledetect_pit_tile = 0;
        TileDetect_ResetState();

        ushort x0 = (ushort)(((Ram.link_x_coord + 2) & Ram.tilemap_location_calc_mask) >> 3);
        ushort x1 = (ushort)(((Ram.link_x_coord + 13) & Ram.tilemap_location_calc_mask) >> 3);
        ushort y0 = (ushort)((Ram.link_y_coord + 10) & Ram.tilemap_location_calc_mask);
        ushort y1 = (ushort)((Ram.link_y_coord + 21) & Ram.tilemap_location_calc_mask);

        Ram.scratch_1 = y0;
        TileDetection_Execute(x0, y0, 8);
        TileDetection_Execute(x0, y1, 2);
        TileDetection_Execute(x1, y0, 4);
        TileDetection_Execute(x1, y1, 1);
    }

    public static void TileDetect_SwordSwingDeepInDoor(byte dw)
    {
        Ram.tiledetect_pit_tile = 0;
        TileDetect_ResetState();

        sbyte[] kDoorwayDetectX = { 8, 8, -1, 16 };
        sbyte[] kDoorwayDetectY = { -1, 24, 16, 16 };
        int o = (dw - 1) * 2;
        ushort x0 = (ushort)(((Ram.link_x_coord + kDoorwayDetectX[o + 0]) & Ram.tilemap_location_calc_mask) >> 3);
        ushort x1 = (ushort)(((Ram.link_x_coord + kDoorwayDetectX[o + 1]) & Ram.tilemap_location_calc_mask) >> 3);
        ushort y0 = (ushort)((Ram.link_y_coord + kDoorwayDetectY[o + 0]) & Ram.tilemap_location_calc_mask);
        ushort y1 = (ushort)((Ram.link_y_coord + kDoorwayDetectY[o + 1]) & Ram.tilemap_location_calc_mask);
        TileDetection_Execute(x0, y0, 1);
        TileDetection_Execute(x1, y1, 2);
    }

    public static void TileDetect_ResetState()
    {
        Ram.R12 = 0;
        Ram.R14 = 0;
        Ram.tiledetect_diagonal_tile = 0;
        Ram.tiledetect_stair_tile = 0;
        Ram.tiledetect_pit_tile = 0;
        Ram.tiledetect_inroom_staircase = 0;
        Ram.tiledetect_var2 = 0;
        Ram.tiledetect_var1 = 0;
        Ram.tiledetect_moving_floor_tiles = 0;
        Ram.tiledetect_deepwater = 0;
        Ram.tiledetect_normal_tiles = 0;
        Ram.tiledetect_icy_floor = 0;
        Ram.tiledetect_water_staircase = 0;
        Ram.tiledetect_thick_grass = 0;
        Ram.tiledetect_shallow_water = 0;
        Ram.tiledetect_destruction_aftermath = 0;
        Ram.tiledetect_read_something = 0;
        Ram.tiledetect_vertical_ledge = 0;
        Ram.detection_of_ledge_tiles_horiz_uphoriz = 0;
        Ram.tiledetect_ledges_down_leftright = 0;
        Ram.detection_of_unknown_tile_types = 0;
        Ram.tiledetect_chest = 0;
        Ram.tiledetect_key_lock_gravestones = 0;
        Ram.bitfield_spike_cactus_tiles = 0;
        Ram.tiledetect_spike_floor_and_tile_triggers = 0;
        Ram.bitmask_for_dashable_tiles = 0;
        Ram.tiledetect_misc_tiles = 0;
        Ram.tiledetect_var4 = 0;
    }

    public static void TileDetection_Execute(ushort x, ushort y, ushort bits)
    {
        byte tile;
        ushort offs = 0;
        if (Ram.player_is_indoors != 0)
        {
            Ram.force_move_any_direction = (ushort)(Ram.force_move_any_direction & 0xff);
            offs = (ushort)((y & ~7) * 8 + (x & 63) + (Ram.link_is_on_lower_level != 0 ? 0x1000 : 0));
            tile = Ram.Get_dung_bg2_attr_table(offs);
            if (DungBigRoom.TryAttrNearLink(x, y, offs & 0x1000, out byte bigAttr))
                tile = bigAttr;   // port: a mod's big room: the tile is in another part
            if (Ram.cheatWalkThroughWalls != 0)
                tile = 0;
            Ram.link_tile_below = tile;
        }
        else
        {
            tile = Overworld_GetTileAttributeAtLocation(x, y);
        }
        TileDetect_ExecuteInner(tile, offs, bits, Ram.player_is_indoors != 0);
    }

    public static void TileDetect_ExecuteInner(byte tile, ushort offs, ushort bits, bool is_indoors)
    {
        byte[] word_87DC55 = { 4, 0, 6, 2 };
        if (Ram.cheatWalkThroughWalls != 0)
            tile = 0;

        switch (tile)
        {
            case 0x00: case 0x05: case 0x06: case 0x07: case 0x14: case 0x15: case 0x16: case 0x17:
            case 0x21: case 0x23: case 0x24: case 0x25: case 0x38: case 0x39: case 0x3a: case 0x3b:
            case 0x3c: case 0x41: case 0x45: case 0x47: case 0x49: case 0x5e: case 0x5f: case 0x61:
            case 0x62: case 0x64: case 0x65: case 0x66: case 0xa6: case 0xa7: case 0xbe: case 0xbf:
            case 0xd0: case 0xd1: case 0xd2: case 0xd3: case 0xd4: case 0xd5: case 0xd6: case 0xd7:
            case 0xd8: case 0xd9: case 0xda: case 0xdb: case 0xdc: case 0xdd: case 0xde: case 0xdf:
            case 0xe0: case 0xe1: case 0xe2: case 0xe3: case 0xe4: case 0xe5: case 0xe6: case 0xe7:
            case 0xe8: case 0xe9: case 0xea: case 0xeb: case 0xec: case 0xed: case 0xee: case 0xef:
                if (!is_indoors)
                    Ram.tiledetect_normal_tiles |= bits;
                break;
            case 0x01: case 0x02: case 0x03:
            case 0x26: case 0x43:
                Ram.R14 |= bits;
                break;
            case 0x6c: case 0x6d: case 0x6e: case 0x6f:
                if (is_indoors) Ram.R14 |= bits;
                else Ram.tiledetect_normal_tiles |= bits;
                break;
            case 0x04:
                if (is_indoors) Ram.R14 |= bits;
                else Ram.tiledetect_thick_grass |= bits;
                break;
            case 0x0b:
                if (is_indoors) { Ram.R14 |= bits; }
                else { Ram.index_of_interacting_tile = tile; Ram.tiledetect_deepwater |= (ushort)(bits << 4); }
                break;
            case 0x08:
                Ram.tiledetect_deepwater |= bits;
                break;
            case 0x09:
                Ram.tiledetect_shallow_water |= bits;
                break;
            case 0x0a:
                Ram.tiledetect_normal_tiles |= bits;
                break;
            case 0x0c:
                Ram.tiledetect_moving_floor_tiles |= bits;
                break;
            case 0x0d:
                if (Ram.flag_block_link_menu == 0 && (Ram.dung_savegame_state_bits & 0x8000) == 0)
                    Ram.tiledetect_spike_floor_and_tile_triggers |= (byte)(bits << 4);
                break;
            case 0x0e:
                Ram.tiledetect_icy_floor |= bits;
                break;
            case 0x0f:
                Ram.tiledetect_icy_floor |= (ushort)(bits << 4);
                break;
            case 0x10: case 0x11: case 0x12: case 0x13:
                Ram.R12 |= bits;
                Ram.tiledetect_diag_state = word_87DC55[tile & 3];
                break;
            case 0x18: case 0x19: case 0x1a: case 0x1b:
                Ram.tiledetect_diagonal_tile |= bits;
                Ram.R12 |= bits;
                Ram.tiledetect_diag_state = word_87DC55[tile & 3];
                break;
            case 0x1c:
                Ram.tiledetect_water_staircase |= bits;
                break;
            case 0x1d:
                Ram.index_of_interacting_tile = tile;
                Ram.tiledetect_inroom_staircase |= bits;
                Ram.tiledetect_stair_tile |= (byte)bits;
                break;
            case 0x1e: case 0x1f:
                Ram.index_of_interacting_tile = tile;
                Ram.tiledetect_inroom_staircase |= bits;
                Ram.tiledetect_stair_tile |= (byte)bits;
                break;
            case 0x20: case 0xb0: case 0xb1: case 0xb2: case 0xb3: case 0xb4: case 0xb5:
            case 0xb6: case 0xb7: case 0xb8: case 0xb9: case 0xba: case 0xbb: case 0xbc: case 0xbd:
                if (Ram.player_on_somaria_platform == 0)
                    Ram.tiledetect_pit_tile |= (byte)bits;
                break;
            case 0x22: case 0x30: case 0x31: case 0x32: case 0x33: case 0x34: case 0x35: case 0x36: case 0x37:
                Ram.tiledetect_stair_tile |= (byte)bits;
                break;
            case 0x27:
                Ram.R14 |= bits;
                Ram.tiledetect_misc_tiles |= bits;
                break;
            case 0x28:
                Ram.index_of_interacting_tile = tile;
                Ram.tiledetect_vertical_ledge |= (byte)bits;
                break;
            case 0x29:
                Ram.index_of_interacting_tile = tile;
                Ram.tiledetect_vertical_ledge |= (byte)(bits << 4);
                break;
            case 0x2a: case 0x2b:
                Ram.index_of_interacting_tile = tile;
                Ram.detection_of_ledge_tiles_horiz_uphoriz |= (byte)bits;
                break;
            case 0x2c: case 0x2e:
                Ram.index_of_interacting_tile = tile;
                Ram.detection_of_ledge_tiles_horiz_uphoriz |= (byte)(bits << 4);
                break;
            case 0x2d: case 0x2f:
                Ram.index_of_interacting_tile = tile;
                Ram.tiledetect_ledges_down_leftright |= (byte)bits;
                break;
            case 0x3d: case 0x3e: case 0x3f:
                Ram.index_of_interacting_tile = tile;
                Ram.tiledetect_inroom_staircase |= (ushort)(bits << 4);
                Ram.tiledetect_stair_tile |= (byte)bits;
                break;
            case 0x40:
                Ram.tiledetect_thick_grass |= bits;
                break;
            case 0x44:
                if (Ram.flag_block_link_menu == 0 && (Ram.dung_savegame_state_bits & 0x8000) == 0)
                    Ram.bitfield_spike_cactus_tiles |= (byte)bits;
                else
                    Ram.R14 |= bits;
                break;
            case 0x46:
                Ram.tiledetect_spike_floor_and_tile_triggers |= (byte)bits;
                Ram.R14 |= bits;
                break;
            case 0x48: case 0x4a:
                Ram.tiledetect_destruction_aftermath |= bits;
                Ram.tiledetect_normal_tiles |= bits;
                break;
            case 0x4b:
                Ram.tiledetect_thick_grass |= (ushort)(bits << 4);
                break;
            case 0x50: case 0x51: case 0x52: case 0x53: case 0x54: case 0x55: case 0x56:
            {
                byte[] kTile50data = { 0x54, 0x52, 0x50, 0x51, 0x53, 0x55, 0x56 };
                for (int i = 6; i >= 0; i--)
                {
                    if (kTile50data[i] == tile)
                    {
                        if (tile == 0x50 || tile == 0x51)
                            Ram.bitmask_for_dashable_tiles |= (byte)(bits << 4);
                        Ram.tiledetect_read_something |= bits;
                        Ram.interacting_with_liftable_tile_x2 = (byte)(i * 2);
                        Ram.R14 |= bits;
                        Ram.tiledetect_misc_tiles |= bits;
                        break;
                    }
                }
                break;
            }
            case 0x57:
                Ram.R14 |= bits;
                Ram.bitmask_for_dashable_tiles |= (byte)(bits << 4);
                break;
            case 0x58: case 0x59: case 0x5a: case 0x5b: case 0x5c: case 0x5d:
                Ram.tiledetect_misc_tiles |= bits;
                Ram.index_of_interacting_tile = tile;
                int chest = tile - 0x58;
                if (tile == 0x5d && Ram.dung_num_bigkey_locks_x2 > 12)   // port: more than 6 chests in a mod's room
                {
                    RoomStore.TouchChest(offs, Ram.dung_num_bigkey_locks_x2 >> 1);
                    chest = RoomStore.ExtChestTouched;
                }
                if (Ram.Get_dung_chest_locations(chest) >= 0x8000)
                {
                    Ram.R14 |= bits;
                    Ram.tiledetect_key_lock_gravestones |= (byte)(bits << 4);
                    if ((bits & 2) != 0)
                        Ram.tiledetect_tile_type = tile;
                }
                else
                {
                    Ram.tiledetect_chest |= bits;
                    Ram.R14 |= bits;
                }
                break;
            case 0x60:
                if (is_indoors)
                {
                    if (Ram.Get_dung_bg2_attr_table((ushort)(offs + 64)) == 0x60)
                        Ram.tiledetect_misc_tiles |= (ushort)(bits << 8);
                    else
                        Ram.tiledetect_misc_tiles |= (ushort)(bits << 12);
                }
                else
                {
                    Ram.tiledetect_normal_tiles |= bits;
                }
                break;
            case 0x63:
                Ram.tiledetect_misc_tiles |= bits;
                Ram.index_of_interacting_tile = tile;
                Ram.tiledetect_chest |= bits;
                Ram.R14 |= bits;
                break;
            case 0x67:
                Ram.R14 |= bits;
                Ram.tiledetect_misc_tiles |= bits;
                Ram.bitfield_spike_cactus_tiles |= (byte)(bits << 4);
                break;
            case 0x68:
                Ram.tiledetect_var4 |= bits;
                break;
            case 0x69:
                Ram.tiledetect_var4 |= (ushort)(bits << 4);
                break;
            case 0x6a:
                Ram.tiledetect_var4 |= (ushort)(bits << 8);
                break;
            case 0x6b:
                Ram.tiledetect_var4 |= (ushort)(bits << 12);
                break;
            case 0x70: case 0x71: case 0x72: case 0x73: case 0x74: case 0x75: case 0x76: case 0x77:
            case 0x78: case 0x79: case 0x7a: case 0x7b: case 0x7c: case 0x7d: case 0x7e: case 0x7f:
                if ((bits & 2) != 0)
                    Ram.tiledetect_var2 |= (ushort)(1 << (tile & 0xf));
                Ram.R14 |= bits;
                Ram.tiledetect_misc_tiles |= bits;
                break;
            case 0x80: case 0x81: case 0x84: case 0x85: case 0x86: case 0x87:
            case 0x88: case 0x89: case 0x8a: case 0x8b: case 0x8c: case 0x8d:
                Ram.R14 |= (ushort)(bits << 4);
                Ram.tiledetect_var1 = (ushort)(2 * (tile & 1));
                break;
            case 0x82: case 0x83:
                Ram.R14 |= (ushort)((bits << 4) | (bits << 8));
                Ram.tiledetect_var1 = (ushort)(2 * (tile & 1));
                break;
            case 0x8e: case 0x8f:
                Ram.R14 |= (ushort)(bits << 4);
                Ram.bitmask_for_dashable_tiles |= (byte)bits;
                Ram.tiledetect_var1 = 0;
                break;
            case 0x90: case 0x91: case 0x92: case 0x93: case 0x94: case 0x95: case 0x96: case 0x97:
                Ram.room_transitioning_flags = 1;
                Ram.R14 |= (ushort)((bits << 4) | (bits << 8));
                Ram.tiledetect_var1 = (ushort)(2 * (tile & 1));
                break;
            case 0x98: case 0x99: case 0x9a: case 0x9b: case 0x9c: case 0x9d: case 0x9e: case 0x9f:
            case 0xa8: case 0xa9: case 0xaa: case 0xab: case 0xac: case 0xad: case 0xae: case 0xaf:
                Ram.room_transitioning_flags = 3;
                Ram.R14 |= (ushort)((bits << 4) | (bits << 8));
                Ram.tiledetect_var1 = (ushort)(2 * (tile & 1));
                break;
            case 0xa0: case 0xa1: case 0xa4: case 0xa5:
                Ram.room_transitioning_flags = 2;
                Ram.R14 |= (ushort)(bits << 4);
                Ram.tiledetect_var1 = (ushort)(2 * (tile & 1));
                break;
            case 0xa2: case 0xa3:
                Ram.room_transitioning_flags = 2;
                Ram.R14 |= (ushort)((bits << 4) | (bits << 8));
                Ram.tiledetect_var1 = (ushort)(2 * (tile & 1));
                break;
            case 0xc0: case 0xc1: case 0xc2: case 0xc3: case 0xc4: case 0xc5: case 0xc6: case 0xc7:
            case 0xc8: case 0xc9: case 0xca: case 0xcb: case 0xcc: case 0xcd: case 0xce: case 0xcf:
                Ram.R14 |= bits;
                Ram.tiledetect_misc_tiles |= bits;
                break;
            case 0xf0: case 0xf1: case 0xf2: case 0xf3: case 0xf4: case 0xf5: case 0xf6: case 0xf7:
            case 0xf8: case 0xf9: case 0xfa: case 0xfb: case 0xfc: case 0xfd: case 0xfe: case 0xff:
                Ram.R14 |= bits;
                Ram.tiledetect_misc_tiles |= (ushort)(bits << 4);
                break;
            case 0x42:
                if (!is_indoors)
                {
                    Ram.tiledetect_key_lock_gravestones |= (byte)bits;
                    Ram.R14 |= bits;
                }
                break;
            case 0x4c: case 0x4d:
                if (!is_indoors)
                {
                    Ram.index_of_interacting_tile = tile;
                    Ram.detection_of_unknown_tile_types |= (byte)bits;
                }
                break;
            case 0x4e: case 0x4f:
                if (!is_indoors)
                {
                    Ram.index_of_interacting_tile = tile;
                    Ram.detection_of_unknown_tile_types |= (byte)(bits << 4);
                }
                break;
            default:
                break;
        }
    }

    // C: tile_detect.c:14-29 - full Map16->Map8->TileAttr pipeline with slope bit
    public static byte Overworld_GetTileAttributeAtLocation(ushort x, ushort y)
    {
        ushort t;
        t = (ushort)(((y - Ram.overworld_offset_base_y) & Ram.overworld_offset_mask_y) * 8);
        t |= (ushort)((x - Ram.overworld_offset_base_x) & Ram.overworld_offset_mask_x);
        t = (ushort)((OwBigArea.TryReadOutside(x, y, out ushort far) || OpenWorld.TryReadOutside(x, y, out far) ? far : Ram.Get_overworld_tileattr(t >> 1)) * 4);   // port: past the window of an area of any size
        t |= (ushort)((y & 8) >> 2);
        t |= (ushort)(x & 1);
        t = Assets.GetAssetU16(Assets.kMap16ToMap8_idx, t);
        byte rv = GameHost.World.TileAttrsOf(Ram.overworld_screen_index) is { } own
            ? own[t & 0x1ff]   // port: an area's own attributes of the map8 tiles (a mod's)
            : Assets.GetAssetU8(Assets.kMap8DataToTileAttr_idx, t & 0x1ff);
        if (rv >= 0x10 && rv < 0x1C)
            rv |= (byte)((t >> 14) & 1);
        rv = GameHost.World.TileAttrAt(x << 3, y, rv);   // port: a mod's tile behavior
        return rv;
    }
}
