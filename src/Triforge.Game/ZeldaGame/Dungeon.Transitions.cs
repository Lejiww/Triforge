using System;

namespace Triforge.ZeldaGame;

using static Ram;
using static Misc;

/// <summary>dungeon.c: the transitions between rooms and floors, the spotlight, the room bounds.</summary>
public static partial class Dungeon
{
    // ========== Transition sub-states ==========
    public static void DungeonTransition_Subtile_PrepTransition()
    {
        darkening_or_lightening_screen = 0;
        palette_filter_countdown = 0;
        mosaic_target_level = 31;
        unused_config_gfx = 0;
        dung_flag_somaria_block_switch = 0;
        dung_flag_statechange_waterpuzzle = 0;
        subsubmodule_index++;
    }

    public static void DungeonTransition_Subtile_ApplyFilter()
    {
        if (dung_want_lights_out == 0)
        {
            subsubmodule_index++;
            return;
        }
        ApplyPaletteFilter_bounce();
        if ((byte)palette_filter_countdown != 0)
            ApplyPaletteFilter_bounce();
    }

    public static void DungeonTransition_Subtile_ResetShutters()
    {
        Ram.g_ram[0x468] = 0; // dung_flag_trapdoors_down low byte
        Ram.g_ram[0x690] = 7; // door_animation_step_indicator low byte
        byte bak = submodule_index;
        OperateShutterDoors();
        submodule_index = bak;
        Ram.g_ram[0xC007] = 31; // palette_filter_countdown low byte
        mosaic_target_level = 0;
        subsubmodule_index++;
    }

    public static void DungeonTransition_Subtile_TriggerShutters()
    {
        ResetThenCacheRoomEntryProperties();
        if (Ram.g_ram[0x468] == 0) // dung_flag_trapdoors_down low byte
        {
            Ram.g_ram[0x468] = (byte)(Ram.g_ram[0x468] + 1);
            Ram.g_ram[0x68E] = 0; // dung_cur_door_pos low byte
            Ram.g_ram[0x690] = 0; // door_animation_step_indicator low byte
            submodule_index = 5;
        }
    }

    public static void Module07_02_00_InitializeTransition()
    {
        byte bak = hdr_dungeon_dark_with_lantern;
        ResetTransitionPropsAndAdvanceSubmodule();
        hdr_dungeon_dark_with_lantern = bak;
    }

    public static void Module07_02_01_LoadNextRoom()
    {
        Dungeon_LoadRoom();
        LoadGfx.ResetStarTileGraphics();
        LoadGfx.LoadTransAuxGFX_sprite();
        subsubmodule_index++;
        overworld_map_state = 0;
        Ram.g_ram[0x48E] = (byte)dungeon_room_index; // BYTE(dungeon_room_index2)
        Dungeon_ResetSprites();
        if (hdr_dungeon_dark_with_lantern == 0)
            MirrorBg1Bg2Offs();
        hdr_dungeon_dark_with_lantern = 0;
    }

    public static void Dungeon_InterRoomTrans_State3()
    {
        if ((dung_want_lights_out | dung_want_lights_out_copy) != 0)
            TS_copy = 0;
        Dungeon_AdjustForRoomLayout();
        LoadGfx.LoadNewSpriteGFXSet();
        MirrorBg1Bg2Offs();
        WaterFlood_BuildOneQuadrantForVRAM();
        subsubmodule_index++;
    }

    // C: dungeon.c:6740 - VRAM quadrant upload (NOT palette filter!)
    public static void Dungeon_InterRoomTrans_State4()
    {
        Dungeon_PrepareNextRoomQuadrantUpload();
        subsubmodule_index++;
    }

    public static void Dungeon_InterRoomTrans_notDarkRoom()
    {
        WaterFlood_BuildOneQuadrantForVRAM();
        subsubmodule_index++;
    }

    // C: dungeon.c:6789 - uses kSpiralTab1 defined elsewhere
    public static void Dungeon_InterRoomTrans_State7()
    {
        BG1HOFS_copy2 = BG2HOFS_copy2;
        BG1VOFS_copy2 = BG2VOFS_copy2;
        if (dungeon_room_index != 54 && dungeon_room_index != 56)
        {
            ushort y = (ushort)(kSpiralTab1[dung_hdr_bg2_properties] != 0 ? 0x116 : 0x16);
            if (y != (TM_copy | (TS_copy << 8)) && (TM_copy == 0x17 || (TM_copy | TS_copy) != 0x17))
            { TM_copy = (byte)y; TS_copy = (byte)(y >> 8); }
        }
        DungeonTransition_RunFiltering();
    }

    // C: dungeon.c:6728
    public static void Dungeon_InterRoomTrans_State9()
    {
        if ((dung_want_lights_out | dung_want_lights_out_copy) != 0)
            LoadGfx.ApplyPaletteFilter_bounce();
        Dungeon_InterRoomTrans_State4();
    }

    // C: dungeon.c:6711
    public static void Dungeon_InterRoomTrans_State10()
    {
        if ((dung_want_lights_out | dung_want_lights_out_copy) != 0)
            LoadGfx.ApplyPaletteFilter_bounce();
        Dungeon_InterRoomTrans_notDarkRoom();
    }

    // C: dungeon.c:6717
    public static void Dungeon_SpiralStaircase11()
    {
        LoadGfx.ApplyPaletteFilter_bounce();
        WaterFlood_BuildOneQuadrantForVRAM();
        subsubmodule_index++;
    }

    // C: dungeon.c:6734
    public static void Dungeon_SpiralStaircase12()
    {
        LoadGfx.ApplyPaletteFilter_bounce();
        Dungeon_PrepareNextRoomQuadrantUpload();
        subsubmodule_index++;
    }

    // C: dungeon.c:6745
    public static void Dungeon_InterRoomTrans_State12()
    {
        if (submodule_index == 2)
        {
            if (overworld_map_state != 5) return;
            SubtileTransitionCalculateLanding();
            if ((dung_want_lights_out | dung_want_lights_out_copy) != 0)
                LoadGfx.ApplyPaletteFilter_bounce();
        }
        subsubmodule_index++;
        Dungeon_ResetTorchBackgroundAndPlayer();
    }

    // C: dungeon.c:6757
    public static void Dungeon_Staircase14()
    {
        subsubmodule_index++;
        Dungeon_ResetTorchBackgroundAndPlayer();
    }

    // C: dungeon.c:8229
    public static void Dungeon_InterRoomTrans_State13()
    {
        if ((dung_want_lights_out | dung_want_lights_out_copy) != 0)
            LoadGfx.ApplyPaletteFilter_bounce();
        Dungeon_IntraRoomTrans_State5();
    }

    // C: dungeon.c:6820
    public static void Dungeon_InterRoomTrans_State15()
    {
        ResetThenCacheRoomEntryProperties();
        if ((byte)dung_flag_trapdoors_down == 0 && (!RoomStore.RoomByte(dungeon_room_index, 172) || (dung_savegame_state_bits & 0x3000) != 0))
        {
            g_ram[0x468] = 1; // BYTE(dung_flag_trapdoors_down) = 1
            g_ram[0x68E] = 0; // BYTE(dung_cur_door_pos) = 0
            g_ram[0x690] = 0; // BYTE(door_animation_step_indicator) = 0
            submodule_index = 5;
        }
        Dungeon_PlayMusicIfDefeated();
    }

    // C: dungeon.c:8235
    public static void Dungeon_IntraRoomTrans_State5()
    {
        Player.Link_HandleMovingAnimation_FullLongEntry();
        if (!DungeonTransition_MoveLinkOutDoor())
            return;
        if (byte_7E004E == 2 || byte_7E004E == 4)
            is_standing_in_doorway = 0;
        // C note: tiledetect_diag_state is not written here
        g_ram[0x49] = 0;  // BYTE(force_move_any_direction) = 0
        byte_7E004E = 0;
        overworld_screen_transition = 0;
        subsubmodule_index++;
    }

    public static void Module07_02_FadedFilter()
    {
        if ((dung_want_lights_out | dung_want_lights_out_copy) != 0)
        {
            LoadGfx.ApplyPaletteFilter_bounce();
            if ((byte)palette_filter_countdown != 0)
                LoadGfx.ApplyPaletteFilter_bounce();
        }
        else
            subsubmodule_index++;
    }

    public static void DungeonTransition_RunFiltering()
    {
        if ((dung_want_lights_out | dung_want_lights_out_copy) != 0)
        {
            overworld_fixed_color_plusminus = kLitTorchesColorPlus[dung_want_lights_out != 0 ? dung_num_lit_torches : 3];
            Dungeon_ApproachFixedColor_variable(overworld_fixed_color_plusminus);
            mosaic_target_level = 0;
        }
        Dungeon_HandleTranslucencyAndPalette();
    }

    // C: dungeon.c:6928
    public static void ResetTransitionPropsAndAdvanceSubmodule()
    {
        g_ram[0xC011] = 0; g_ram[0xC012] = 0; // WORD(mosaic_level) = 0
        darkening_or_lightening_screen = 0;
        palette_filter_countdown = 0;
        mosaic_target_level = 31;
        unused_config_gfx = 0;
        dung_num_lit_torches = 0;
        if (hdr_dungeon_dark_with_lantern != 0) { CGWSEL_copy = 0x02; CGADSUB_copy = 0xB3; }
        hdr_dungeon_dark_with_lantern = 0;
        Dungeon_ResetTorchBackgroundAndPlayerInner();
        LoadGfx.Overworld_CopyPalettesToCache();
        subsubmodule_index++;
    }

    // C: dungeon.c:6923
    public static void ResetTransitionPropsAndAdvance_ResetInterface()
    {
        overworld_map_state = 0;
        ResetTransitionPropsAndAdvanceSubmodule();
    }

    // C: dungeon.c:8165 - uses kStaircaseTab3/4 defined elsewhere
    public static void DungeonTransition_ScrollRoom()
    {
        transition_counter++;
        int i = overworld_screen_transition;
        bg1_y_offset = bg1_x_offset = 0;
        ushort t;
        if (i >= 2)
        {
            t = BG1HOFS_copy2 = BG2HOFS_copy2 = (ushort)((BG2HOFS_copy2 + kStaircaseTab3[i]) & ~1);
            if (transition_counter >= kStaircaseTab4[i]) link_x_coord = (ushort)(link_x_coord + kStaircaseTab3[i]);
        }
        else
        {
            t = BG1VOFS_copy2 = BG2VOFS_copy2 = (ushort)((BG2VOFS_copy2 + kStaircaseTab3[i]) & ~1);
            if (transition_counter >= kStaircaseTab4[i]) link_y_coord = (ushort)(link_y_coord + kStaircaseTab3[i]);
        }
        if ((t & 0x1fc) == BitConverter.ToUInt16(g_ram, 0x610 + i * 2))
        {
            SetAndSaveVisitedQuadrantFlags();
            subsubmodule_index++;
            transition_counter = 0;
            if (submodule_index == 2) WaterFlood_BuildOneQuadrantForVRAM();
        }
    }

    // C: dungeon.c:8204
    public static void DungeonTransition_FindSubtileLanding()
    {
        Dungeon_ResetTorchBackgroundAndPlayerInner();
        SubtileTransitionCalculateLanding();
        subsubmodule_index++;
        Set_save_dung_info(dungeon_room_index, (ushort)(Get_save_dung_info(dungeon_room_index) | dung_quadrants_visited));
    }

    // C: dungeon.c:8211 - uses kStaircaseTab2 defined elsewhere
    private static void SubtileTransitionCalculateLanding()
    {
        int st = overworld_screen_transition;
        int a = CalculateTransitionLanding();
        if (a == 2) a = 1; else if (a == 4) a = 2;
        a += st * 5;
        sbyte v = kStaircaseTab2[a];
        v -= (sbyte)(v < 0 ? -8 : 8);
        if ((st & 2) != 0) g_ram[0x22] = (byte)v; // BYTE(link_x_coord)
        else g_ram[0x20] = (byte)v; // BYTE(link_y_coord)
        link_visibility_status = 0;
    }

    // ========== Spotlight ==========
    public static void PrepExitWithSpotlight() { LoadGfx.Dungeon_PrepExitWithSpotlight(); }
    // C: overworld.c:682-685 - Start spotlight open animation
    public static void Module10_00_OpenIris() { LoadGfx.Spotlight_open(); submodule_index++; }

    // Internal transition helpers needed by Module07 handlers
    private static void Dungeon_InitializeRoomFromSpecial()
    {
        Dungeon_AdjustAfterSpiralStairs();
        Dungeon_LoadRoom();
        RoomFrame.StairsArrival();   // port: a mod's room: Link into its arrival quadrant
        LoadGfx.ResetStarTileGraphics();
        LoadGfx.LoadTransAuxGFX();
        Dungeon_LoadCustomTileAttr();
        g_ram[0x48E] = (byte)dungeon_room_index;  // BYTE(dungeon_room_index2) = BYTE(dungeon_room_index)
        Tagalong.Follower_Initialize();
        subsubmodule_index += 1;
    }
    private static void DungeonTransition_TriggerBGC34UpdateAndAdvance()
    {
        LoadGfx.PrepTransAuxGfx();
        nmi_subroutine_index = nmi_disable_core_updates = 9;
        subsubmodule_index += 1;
    }
    private static void DungeonTransition_TriggerBGC56UpdateAndAdvance()
    {
        nmi_subroutine_index = nmi_disable_core_updates = 10;
        subsubmodule_index += 1;
    }
    private static void DungeonTransition_AdjustForFatStairScroll()
    {
        MirrorBg1Bg2Offs();
        Dungeon_AdjustForRoomLayout();
        byte ts = (byte)kSpiralTab1[dung_hdr_bg2_properties];
        byte tm = 0x16;
        if (sign8(ts))
        {
            tm = 0x17; ts = 0;
        }
        TM_copy = tm;
        TS_copy = ts;

        link_speed_modifier = 1;
        if ((which_staircase_index & 4) != 0)
        {
            dung_cur_floor--;
            staircase_var1 = 32;
            sound_effect_1 = 0x19;
        }
        else
        {
            dung_cur_floor++;
            staircase_var1 = 48;
            sound_effect_1 = 0x17;
        }
        sound_effect_2 = 0x24;
        Dungeon_PlayBlipAndCacheQuadrantVisits();
        Dungeon_InterRoomTrans_notDarkRoom();
    }
    private static void Dungeon_RestoreStarTileChr() { LoadGfx.Dungeon_RestoreStarTileChr(); }
    private static bool sign8(byte v) => (v & 0x80) != 0;
    // Transition helper functions
    // C: dungeon.c:8248
    private static bool DungeonTransition_MoveLinkOutDoor()
    {
        byte x = (byte)kStaircaseTab2[byte_7E004E + overworld_screen_transition * 5];
        int r0 = (overworld_screen_transition & 1) != 0 ? -2 : 2;
        if ((overworld_screen_transition & 2) == 0)
        {
            link_y_coord += (ushort)r0;
            return ((byte)link_y_coord & 0xfe) == x;
        }
        else
        {
            link_x_coord += (ushort)r0;
            return ((byte)link_x_coord & 0xfe) == x;
        }
    }

    // C: dungeon.c:8260
    private static byte CalculateTransitionLanding()
    {
        int pos = ((link_y_coord + 12) & 0x1f8) << 3;
        pos |= ((link_x_coord + 8) & 0x1f8) >> 3;
        pos |= (link_is_on_lower_level != 0 ? 0x1000 : 0);
        byte a = Get_dung_bg2_attr_table(pos);
        byte r = (byte)((a == 0 || a == 9) ? 0 :
          ((a &= 0x8e) == 0x80) ? 1 :
          (a == 0x82) ? 2 :
          (a == 0x84 || a == 0x88) ? 3 :
          (a == 0x86) ? 4 : 2);
        return byte_7E004E = r;
    }

    // ========== Room bounds ==========
    public static void RoomBounds_AddA(ref RoomBounds r) { r.a0 += 0x100; r.a1 += 0x100; }
    public static void RoomBounds_AddB(ref RoomBounds r) { r.b0 += 0x200; r.b1 += 0x200; }
    public static void RoomBounds_SubB(ref RoomBounds r) { r.b0 -= 0x200; r.b1 -= 0x200; }
    public static void RoomBounds_SubA(ref RoomBounds r) { r.a0 -= 0x100; r.a1 -= 0x100; }

    // ========== Inter-room transitions ==========
    public static void Dungeon_StartInterRoomTrans_Left()
    {
        DungBigRoom.Deactivate();   // port: leaving a mod's big room by its edge: an ordinary room again
        link_quadrant_x ^= 1;
        Dungeon_AdjustQuadrant();
        var rb = room_bounds_x;
        RoomBounds_SubA(ref rb);
        room_bounds_x = rb;
        Dung_SaveDataForCurrentRoom();
        DungeonTransition_AdjustCamera_X((byte)(link_quadrant_x ^ 1));
        HandleEdgeTransition_AdjustCameraBoundaries(3);
        submodule_index = 1;
        if (link_quadrant_x != 0)
        {
            rb = room_bounds_x;
            RoomBounds_SubB(ref rb);
            room_bounds_x = rb;
            Ram.g_ram[0xA2] = (byte)dungeon_room_index; // BYTE(dungeon_room_index_prev)
            if ((link_tile_below & 0xcf) == 0x89)
            {
                dungeon_room_index = RoomStore.TravelRoom(3, dungeon_room_index, Get_dung_hdr_travel_destinations(3), false);
                Dungeon_AdjustForTeleportDoors((byte)(dungeon_room_index + 1), 0xff);
            }
            else
            {
                if ((byte)dungeon_room_index != (byte)dungeon_room_index2)
                {
                    Ram.g_ram[0xA2] = (byte)dungeon_room_index2;
                    Dungeon_AdjustAfterSpiralStairs();
                }
                dungeon_room_index--;
            }
            submodule_index = 2;
            if ((room_transitioning_flags & 1) != 0)
            {
                link_is_on_lower_level ^= 1;
                link_is_on_lower_level_mirror = link_is_on_lower_level;
            }
            if ((room_transitioning_flags & 2) != 0)
                cur_palace_index_x2 ^= 2;
        }
        room_transitioning_flags = 0;
        quadrant_fullsize_y = (byte)((dung_blastwall_flag_y != 0 || (kLayoutQuadrantFlags[composite_of_layout_and_quadrant] & (link_quadrant_y != 0 ? 8 : 4)) == 0) ? 2 : 0);
    }

    public static void Dung_StartInterRoomTrans_Left_Plus()
    {
        link_x_coord -= 8;
        Dungeon_StartInterRoomTrans_Left();
    }

    public static void Dungeon_StartInterRoomTrans_Up()
    {
        DungBigRoom.Deactivate();   // port: leaving a mod's big room by its edge: an ordinary room again
        link_quadrant_y ^= 2;
        Dungeon_AdjustQuadrant();
        var rb = room_bounds_y;
        RoomBounds_SubA(ref rb);
        room_bounds_y = rb;
        Dung_SaveDataForCurrentRoom();
        DungeonTransition_AdjustCamera_Y((byte)(link_quadrant_y ^ 2));
        HandleEdgeTransition_AdjustCameraBoundaries(1);
        submodule_index = 1;
        if (link_quadrant_y != 0)
        {
            rb = room_bounds_y;
            RoomBounds_SubB(ref rb);
            room_bounds_y = rb;
            Ram.g_ram[0xA2] = (byte)dungeon_room_index;
            if (link_tile_below == 0x8e)
            {
                Dung_HandleExitToOverworld();
                return;
            }
            if (dungeon_room_index == GameHost.Story.EndingRoom)   // port: mods may move or remove the ending (-1)
            {
                SaveDungeonKeys();
                main_module_index = 25;
                submodule_index = 0;
                subsubmodule_index = 0;
                return;
            }
            if ((byte)dungeon_room_index2 == (byte)dungeon_room_index)
            {
                Ram.g_ram[0xA2] = (byte)dungeon_room_index2;
                Dungeon_AdjustAfterSpiralStairs();
            }
            Ram.g_ram[0xA0] = (byte)(Ram.g_ram[0xA0] - 0x10); // BYTE(dungeon_room_index) -= 0x10
            submodule_index = 2;
            if ((room_transitioning_flags & 1) != 0)
            {
                link_is_on_lower_level ^= 1;
                link_is_on_lower_level_mirror = link_is_on_lower_level;
            }
            if ((room_transitioning_flags & 2) != 0)
                cur_palace_index_x2 ^= 2;
        }
        room_transitioning_flags = 0;
        quadrant_fullsize_x = (byte)((dung_blastwall_flag_x != 0 || (kLayoutQuadrantFlags[composite_of_layout_and_quadrant] & (link_quadrant_x != 0 ? 2 : 1)) == 0) ? 2 : 0);
    }

    public static void Dungeon_StartInterRoomTrans_Down()
    {
        DungBigRoom.Deactivate();   // port: leaving a mod's big room by its edge: an ordinary room again
        link_quadrant_y ^= 2;
        Dungeon_AdjustQuadrant();
        var rb = room_bounds_y;
        RoomBounds_AddA(ref rb);
        room_bounds_y = rb;
        Dung_SaveDataForCurrentRoom();
        DungeonTransition_AdjustCamera_Y(link_quadrant_y);
        HandleEdgeTransition_AdjustCameraBoundaries(0);
        submodule_index = 1;
        if (link_quadrant_y == 0)
        {
            rb = room_bounds_y;
            RoomBounds_AddB(ref rb);
            room_bounds_y = rb;
            Ram.g_ram[0xA2] = (byte)dungeon_room_index;
            if (link_tile_below == 0x8e)
            {
                Dung_HandleExitToOverworld();
                return;
            }
            if ((byte)dungeon_room_index != (byte)dungeon_room_index2)
            {
                Ram.g_ram[0xA2] = (byte)dungeon_room_index2;
                Dungeon_AdjustAfterSpiralStairs();
            }
            Ram.g_ram[0xA0] = (byte)(Ram.g_ram[0xA0] + 16);
            submodule_index = 2;
            if ((room_transitioning_flags & 1) != 0)
            {
                link_is_on_lower_level ^= 1;
                link_is_on_lower_level_mirror = link_is_on_lower_level;
            }
            if ((room_transitioning_flags & 2) != 0)
                cur_palace_index_x2 ^= 2;
        }
        room_transitioning_flags = 0;
        quadrant_fullsize_x = (byte)((dung_blastwall_flag_x != 0 || (kLayoutQuadrantFlags[composite_of_layout_and_quadrant] & (link_quadrant_x != 0 ? 2 : 1)) == 0) ? 2 : 0);
    }

    public static void Dungeon_StartInterRoomTrans_Right()
    {
        DungBigRoom.Deactivate();   // port: leaving a mod's big room by its edge: an ordinary room again
        link_quadrant_x ^= 1;
        Dungeon_AdjustQuadrant();
        var rb = room_bounds_x;
        RoomBounds_AddA(ref rb);
        room_bounds_x = rb;
        Dung_SaveDataForCurrentRoom();
        DungeonTransition_AdjustCamera_X(link_quadrant_x);
        HandleEdgeTransition_AdjustCameraBoundaries(2);
        submodule_index = 1;
        if (link_quadrant_x == 0)
        {
            rb = room_bounds_x;
            RoomBounds_AddB(ref rb);
            room_bounds_x = rb;
            Ram.g_ram[0xA2] = (byte)dungeon_room_index;
            if ((link_tile_below & 0xcf) == 0x89)
            {
                dungeon_room_index = RoomStore.TravelRoom(4, dungeon_room_index, Get_dung_hdr_travel_destinations(4), false);
                Dungeon_AdjustForTeleportDoors((byte)(dungeon_room_index - 1), 1);
            }
            else
            {
                if ((byte)dungeon_room_index != (byte)dungeon_room_index2)
                {
                    Ram.g_ram[0xA2] = (byte)dungeon_room_index2;
                    Dungeon_AdjustAfterSpiralStairs();
                }
                dungeon_room_index += 1;
            }
            submodule_index = 2;
            if ((room_transitioning_flags & 1) != 0)
            {
                link_is_on_lower_level ^= 1;
                link_is_on_lower_level_mirror = link_is_on_lower_level;
            }
            if ((room_transitioning_flags & 2) != 0)
                cur_palace_index_x2 ^= 2;
        }
        room_transitioning_flags = 0;
        quadrant_fullsize_y = (byte)((dung_blastwall_flag_y != 0 || (kLayoutQuadrantFlags[composite_of_layout_and_quadrant] & (link_quadrant_y != 0 ? 8 : 4)) == 0) ? 2 : 0);
    }

    // ========== Edge Transitions ==========
    public static void Dungeon_TryScreenEdgeTransition()
    {
        int dir;
        if (link_y_vel != 0)
        {
            // port: in a mod's big room only the rectangle's outer edges are edges (DungBigRoom.EdgeY)
            int y = DungBigRoom.Active ? DungBigRoom.EdgeY(link_y_coord) : link_y_coord & 0x1ff;
            if (y < VersionTables.Byte("kDungeon_EdgeTransitionTop", 4)) { dir = 3; goto trigger_trans; }
            if (y >= 476) { dir = 2; goto trigger_trans; }
        }
        if (link_x_vel != 0)
        {
            int x = DungBigRoom.Active ? DungBigRoom.EdgeX(link_x_coord) : link_x_coord & 0x1ff;
            if (x < 8) { dir = 1; goto trigger_trans; }
            if (x >= 489) { dir = 0; goto trigger_trans; }
        }
        return;

    trigger_trans:
        if (DungBigRoom.GlideBeforeExit())
            return;   // port: a mod's big room: the view first glides inside the part Link leaves from
        if (!Player.Link_CheckForEdgeScreenTransition() && main_module_index == 7)
        {
            Dungeon_HandleEdgeTransitionMovement(dir);
            if (main_module_index == 7)
                submodule_index = 2;
        }
    }

    private static readonly byte[] kLimitDirectionOnOneAxis = { 0x3, 0x3, 0xc, 0xc };

    public static void Dungeon_HandleEdgeTransitionMovement(int dir)
    {
        link_direction &= kLimitDirectionOnOneAxis[dir];
        switch (dir)
        {
            case 0: Dungeon_StartInterRoomTrans_Right(); break;
            case 1: Dungeon_StartInterRoomTrans_Left(); break;
            case 2: Dungeon_StartInterRoomTrans_Down(); break;
            case 3: Dungeon_StartInterRoomTrans_Up(); break;
        }
    }
}
