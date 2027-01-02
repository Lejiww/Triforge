using System;

namespace Triforge.ZeldaGame;

using static Ram;
using static Misc;

/// <summary>dungeon.c: the dungeon module's submodules.</summary>
public static partial class Dungeon
{
    // ========== Submodule handlers ==========

    private static readonly System.Action s_partnerTurn = Module07_00_PlayerControl;   // port
    public static void Module07_00_PlayerControl()
    {
        if ((flag_custom_spell_anim_active | flag_is_link_immobilized | flag_block_link_menu) == 0
            // port: Game.Rules.World, a boss's heart taken
            || GameHost.World.MenuAfterBoss && (dung_savegame_state_bits & 0x8000) != 0 && (flag_custom_spell_anim_active | flag_is_link_immobilized) == 0)
        {
            if ((filtered_joypad_H & 0x10) != 0)
            {  // start
                overworld_map_state = 0;
                submodule_index = 1;
                saved_module_for_menu = main_module_index;
                main_module_index = 14;
                return;
            }
            else if (Messaging.DidPressButtonForMap())
            {  // x
                if (ParallelWorlds.On && !DungeonStore.IsMod(cur_palace_index_x2)) { }   // 02:8908: its dungeons have no map
                else if (DungeonStore.IsMod(cur_palace_index_x2))
                    GameHost.Menus.OpenModDungeonMap();   // port: a mod's dungeon has the mods' map screen
                else if ((byte)cur_palace_index_x2 != 0xff && !RoomStore.RoomByte(dungeon_room_index, 0))
                {
                    overworld_map_state = 0;
                    submodule_index = 3;
                    saved_module_for_menu = main_module_index;
                    main_module_index = 14;
                    return;
                }
            }
            else if (GameHost.PortAdditions)
            {  // port customisation: Select opens the options screen
                if ((filtered_joypad_H & 0x20) != 0)
                {
                    GameHost.Services.OpenOptions();   // HD, over the paused game
                    return;
                }
            }
            else if ((joypad1H_last & 0x20) != 0)
            {  // select
                if (GameHost.StoryAnswer(GameHost.kStoryEquipment, GearStory.CanFight) || ParallelWorlds.Of123)   // (02:8925)
                {
                    overworld_map_state = 0;
                    Messaging.DisplaySelectMenu();
                    return;
                }
            }
            Hud.Hud_HandleItemSwitchInputs();
            if (Hud.ItemLineOpen)
                return;   // port: L or R kept down
        }
        if (!Partners.On || DungBigRoom.BeginTurn())   // port: several players, a mod's big room: something moves in another one's part
            Player.Link_Main();
        if (Partners.On) Partners.EachOther(s_partnerTurn);   // port: several players on one computer
    }

    public static void Module07_01_SubtileTransition()
    {
        link_y_coord_prev = link_y_coord;
        link_x_coord_prev = link_x_coord;
        Player.Link_HandleMovingAnimation_FullLongEntry();
        switch (subsubmodule_index)
        {
            case 0: DungeonTransition_Subtile_PrepTransition(); break;
            case 1: DungeonTransition_Subtile_ApplyFilter(); break;
            case 2: DungeonTransition_Subtile_ResetShutters(); break;
            case 3: DungeonTransition_ScrollRoom(); break;
            case 4: DungeonTransition_FindSubtileLanding(); break;
            case 5: Dungeon_IntraRoomTrans_State5(); break;
            case 6: DungeonTransition_Subtile_ApplyFilter(); break;
            case 7: DungeonTransition_Subtile_TriggerShutters(); break;
        }
    }

    public static void Module07_02_SupertileTransition()
    {
        link_y_coord_prev = link_y_coord;
        link_x_coord_prev = link_x_coord;
        if (subsubmodule_index != 0)
        {
            if (subsubmodule_index >= 7)
                LoadGfx.Graphics_IncrementalVRAMUpload();
            Dungeon_LoadAttribute_Selectable();
        }
        Player.Link_HandleMovingAnimation_FullLongEntry();
        switch (subsubmodule_index)
        {
            case 0: Module07_02_00_InitializeTransition(); break;
            case 1: Module07_02_01_LoadNextRoom(); break;
            case 2: Module07_02_FadedFilter(); break;
            case 3: Dungeon_InterRoomTrans_State3(); break;
            case 4: Dungeon_InterRoomTrans_State4(); break;
            case 5: Dungeon_InterRoomTrans_notDarkRoom(); break;
            case 6: Dungeon_InterRoomTrans_State4(); break;
            case 7: Dungeon_InterRoomTrans_State7(); break;
            case 8: DungeonTransition_ScrollRoom(); break;
            case 9: Dungeon_InterRoomTrans_State9(); break;
            case 10: Dungeon_InterRoomTrans_State10(); break;
            case 11: Dungeon_InterRoomTrans_State9(); break;
            case 12: Dungeon_InterRoomTrans_State12(); break;
            case 13: Dungeon_InterRoomTrans_State13(); break;
            case 14: Module07_02_FadedFilter(); break;
            case 15: Dungeon_InterRoomTrans_State15(); break;
        }
    }

    // C: dungeon.c:6846
    public static void Module07_03_OverlayChange()
    {
        int overlay_p = Assets.GetAssetU16(Assets.kDungeonRoomOverlayOffs_idx, dung_overlay_to_load);
        Dungeon_DrawRoomOverlay(overlay_p);
        int dst_pos = 0;
        for (;;)
        {
            ushort a = (ushort)(Assets.GetAssetU8(Assets.kDungeonRoomOverlay_idx, overlay_p) | Assets.GetAssetU8(Assets.kDungeonRoomOverlay_idx, overlay_p + 1) << 8);
            if (a == 0xffff)
                break;
            int p = (Assets.GetAssetU8(Assets.kDungeonRoomOverlay_idx, overlay_p + 0) >> 2) | (Assets.GetAssetU8(Assets.kDungeonRoomOverlay_idx, overlay_p + 1) >> 2) << 6;
            dst_pos = Misc.Dungeon_PrepOverlayDma_nextPrep(dst_pos, (ushort)(p * 2));
            Dungeon_DrawRoomOverlay_Apply(p);
            overlay_p += 3;
        }
        nmi_copy_packets_flag = 1;
        submodule_index = 0;
    }

    // C: dungeon.c:6184 (src = kDungeonRoomOverlay + src)
    public static void Dungeon_DrawRoomOverlay(int src)
    {
        const int A = Assets.kDungeonRoomOverlay_idx;
        for (;;)
        {
            dung_draw_width_indicator = 0;
            dung_draw_height_indicator = 0;
            ushort a = (ushort)(Assets.GetAssetU8(A, src) | Assets.GetAssetU8(A, src + 1) << 8);
            if (a == 0xffff)
                break;
            int p = (Assets.GetAssetU8(A, src + 0) >> 2) | (Assets.GetAssetU8(A, src + 1) >> 2) << 6;
            byte type = Assets.GetAssetU8(A, src + 2);
            if (type == 0xa4)
            {
                ushort v = SrcPtrRead(0x5aa, 0);
                Set_dung_bg2(p + XY(0, 1), v); Set_dung_bg2(p + XY(1, 1), v); Set_dung_bg2(p + XY(2, 1), v); Set_dung_bg2(p + XY(3, 1), v);
                Set_dung_bg2(p + XY(0, 2), v); Set_dung_bg2(p + XY(1, 2), v); Set_dung_bg2(p + XY(2, 2), v); Set_dung_bg2(p + XY(3, 2), v);
                v = SrcPtrRead(0x63c, 1);
                Set_dung_bg2(p + XY(0, 0), v); Set_dung_bg2(p + XY(1, 0), v); Set_dung_bg2(p + XY(2, 0), v); Set_dung_bg2(p + XY(3, 0), v);
                v = SrcPtrRead(0x642, 1);
                Set_dung_bg2(p + XY(0, 3), v); Set_dung_bg2(p + XY(1, 3), v); Set_dung_bg2(p + XY(2, 3), v); Set_dung_bg2(p + XY(3, 3), v);
            }
            else
            {
                ushort sp = dung_floor_2_filler_tiles;
                ushort v = SrcPtrRead(sp, 0);
                Set_dung_bg2(p + XY(0, 0), v); Set_dung_bg2(p + XY(2, 0), v); Set_dung_bg2(p + XY(0, 2), v); Set_dung_bg2(p + XY(2, 2), v);
                v = SrcPtrRead(sp, 1);
                Set_dung_bg2(p + XY(1, 0), v); Set_dung_bg2(p + XY(3, 0), v); Set_dung_bg2(p + XY(1, 2), v); Set_dung_bg2(p + XY(3, 2), v);
                v = SrcPtrRead(sp, 4);
                Set_dung_bg2(p + XY(0, 1), v); Set_dung_bg2(p + XY(2, 1), v); Set_dung_bg2(p + XY(0, 3), v); Set_dung_bg2(p + XY(2, 3), v);
                v = SrcPtrRead(sp, 5);
                Set_dung_bg2(p + XY(1, 1), v); Set_dung_bg2(p + XY(3, 1), v); Set_dung_bg2(p + XY(1, 3), v); Set_dung_bg2(p + XY(3, 3), v);
            }
            src += 3;
        }
    }

    // C: dungeon.c:6385
    public static void Dungeon_DrawRoomOverlay_Apply(int p)
    {
        for (int j = 0; j < 4; j++, p += 64)
        {
            for (int i = 0; i < 4; i++)
            {
                ushort t = (ushort)(Get_dung_bg2(p + i) & 0x3fe);
                Set_dung_bg2_attr_table(p + i, (byte)((t == 0xee || t == 0xfe) ? 0 : 0x20));
            }
        }
    }
    public static void Module07_04_UnlockDoor() { Dungeon_OpeningLockedDoor_Combined(false); }
    public static void Module07_05_ControlShutters() { OperateShutterDoors(); }

    // C: dungeon.c:6871 - Fat inter-room stairs (17-state machine)
    public static void Module07_06_FatInterRoomStairs()
    {
        if (subsubmodule_index >= 3) Dungeon_LoadAttribute_Selectable();
        if (subsubmodule_index >= 13)
        {
            LoadGfx.Graphics_IncrementalVRAMUpload();
            if (staircase_var1 == 0) goto dispatch;
            if (staircase_var1-- == 0x10) link_speed_modifier = 2;
            link_direction = (byte)((which_staircase_index & 4) != 0 ? 4 : 8);
            Player.Link_HandleVelocity();
            Dungeon_HandleCamera();
        }
        Player.Link_HandleMovingAnimation_FullLongEntry();
        dispatch:
        switch (subsubmodule_index)
        {
            case 0: ResetTransitionPropsAndAdvance_ResetInterface(); break;
            case 1: LoadGfx.ApplyPaletteFilter_bounce(); if ((byte)palette_filter_countdown != 0) LoadGfx.ApplyPaletteFilter_bounce(); break;
            case 2: Dungeon_InitializeRoomFromSpecial(); break;
            case 3: DungeonTransition_TriggerBGC34UpdateAndAdvance(); break;
            case 4: DungeonTransition_TriggerBGC56UpdateAndAdvance(); break;
            case 5: DungeonTransition_LoadSpriteGFX(); break;
            case 6: DungeonTransition_AdjustForFatStairScroll(); break;
            case 7: Dungeon_InterRoomTrans_State4(); break;
            case 8: Dungeon_InterRoomTrans_notDarkRoom(); break;
            case 9: Dungeon_InterRoomTrans_State4(); break;
            case 10: Dungeon_SpiralStaircase11(); break;
            case 11: Dungeon_SpiralStaircase12(); break;
            case 12: Dungeon_SpiralStaircase11(); break;
            case 13: Dungeon_SpiralStaircase12(); break;
            case 14: Dungeon_DoubleApplyAndIncrementGrayscale(); break;
            case 15: Dungeon_Staircase14(); break;
            case 16:
                if ((byte)darkening_or_lightening_screen == 0 && (byte)palette_filter_countdown == 0 && overworld_map_state == 5)
                    ResetThenCacheRoomEntryProperties();
                break;
        }
    }
    private static void Dungeon_DoubleApplyAndIncrementGrayscale()
    {
        LoadGfx.ApplyPaletteFilter_bounce(); LoadGfx.ApplyPaletteFilter_bounce();
        ApplyGrayscaleFixed_Incremental();
    }
    // C: dungeon.c:299
    private static readonly Action[] kDungeon_Submodule_7_DownFloorTrans = {
        Module07_07_00_HandleMusicAndResetRoom,
        ApplyPaletteFilter_bounce,
        Dungeon_InitializeRoomFromSpecial,
        DungeonTransition_TriggerBGC34UpdateAndAdvance,
        DungeonTransition_TriggerBGC56UpdateAndAdvance,
        DungeonTransition_LoadSpriteGFX,
        Module07_07_06_SyncBG1and2,
        Dungeon_InterRoomTrans_State4,
        Dungeon_InterRoomTrans_notDarkRoom,
        Dungeon_InterRoomTrans_State4,
        Dungeon_InterRoomTrans_notDarkRoom,
        Dungeon_InterRoomTrans_State4,
        Dungeon_InterRoomTrans_notDarkRoom,
        Dungeon_InterRoomTrans_State4,
        Dungeon_Staircase14,
        Module07_07_0F_FallingFadeIn,
        Module07_07_10_LandLinkFromFalling,
        Module07_07_11_CacheRoomAndSetMusic,
    };

    public static void Module07_07_FallingTransition()
    {
        if (subsubmodule_index >= 6)
        {
            LoadGfx.Graphics_IncrementalVRAMUpload();
            Dungeon_LoadAttribute_Selectable();
            ApplyGrayscaleFixed_Incremental();
        }
        kDungeon_Submodule_7_DownFloorTrans[subsubmodule_index]();
    }

    public static void Module07_07_00_HandleMusicAndResetRoom()
    {
        if (RoomStore.Here == 0x10 || (ParallelWorlds.On ? ParallelWorlds.TowerTop() : RoomStore.Here == 7 || RoomStore.Here == 0x17))
            music_control = 0xf1;
        ResetTransitionPropsAndAdvance_ResetInterface();
    }

    public static void Module07_07_06_SyncBG1and2()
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
        WaterFlood_BuildOneQuadrantForVRAM();
        subsubmodule_index++;
    }

    public static void Module07_07_0F_FallingFadeIn()
    {
        ApplyPaletteFilter_bounce();
        if ((byte)darkening_or_lightening_screen != 0)
            return;
        // HIBYTE(tiledetect_which_y_pos[0]) = HIBYTE(link_y_coord) + (BYTE(link_y_coord) >= BYTE(tiledetect_which_y_pos[0]))
        g_ram[0x52] = (byte)((link_y_coord >> 8) + ((byte)link_y_coord >= g_ram[0x51] ? 1 : 0));
        Dungeon_SetBossMusicUnorthodox();
        if (!ParallelWorlds.On && (RoomStore.RoomByte(dungeon_room_index, 0x89) || RoomStore.RoomByte(dungeon_room_index, 0x4f)))   // (02:8EB9: none in it)
            return;
        if (!ParallelWorlds.On && RoomStore.RoomByte(dungeon_room_index, 0xA7))
        {
            hud_floor_changed_timer = 0;
            dung_cur_floor = 1;
            return;
        }
        dung_cur_floor--;
        Dungeon_PlayBlipAndCacheQuadrantVisits();
    }

    public static void Module07_07_10_LandLinkFromFalling()
    {
        Player.HandleDungeonLandingFromPit();
        if (submodule_index != 0)
            return;
        submodule_index = 7;
        subsubmodule_index = 17;
        load_chr_halfslot_even_odd = 1;
        LoadGfx.Graphics_LoadChrHalfSlot();
    }

    public static void Module07_07_11_CacheRoomAndSetMusic()
    {
        if (overworld_map_state == 5)
        {
            ResetThenCacheRoomEntryProperties();
            Dungeon_PlayMusicIfDefeated();
            LoadGfx.Graphics_LoadChrHalfSlot();
        }
    }

    // C: dungeon.c:359
    private static readonly Action[] kDungeon_StraightStaircaseDown = {
        Module07_08_00_InitStairs,
        Module07_08_01_ClimbStairs,
    };

    // straight staircase going down when walking south
    public static void Module07_08_NorthIntraRoomStairs()
    {
        byte t = staircase_var1;
        if (t != 0)
        {
            staircase_var1--;
            if (t == 20)
                link_speed_modifier = 2;
            Player.Link_HandleVelocity();
            Player.ApplyLinksMovementToCamera();
            Dungeon_HandleCamera();
            Player.Link_HandleMovingAnimation_FullLongEntry();
        }
        kDungeon_StraightStaircaseDown[subsubmodule_index]();
    }

    public static void Module07_08_00_InitStairs()
    {
        draw_water_ripples_or_grass = 0;

        byte v1 = 0x3c, sfx = 25;
        if ((link_direction & 8) != 0)
        {
            v1 = 0x38; sfx = 23;
            link_is_on_lower_level_mirror = 0;
            if ((byte)kind_of_in_room_staircase != 2)
                link_is_on_lower_level = 0;
        }
        staircase_var1 = v1;
        sound_effect_1 = sfx;
        link_speed_modifier = 1;
        subsubmodule_index++;
    }

    public static void Module07_08_01_ClimbStairs()
    {
        if (staircase_var1 != 0)
            return;
        if ((link_direction & 4) != 0)
        {
            link_is_on_lower_level_mirror = 1;
            if ((byte)kind_of_in_room_staircase != 2)
                link_is_on_lower_level = 1;
        }
        subsubmodule_index = 0;
        overworld_screen_transition = 0;
        submodule_index = 0;
        SetAndSaveVisitedQuadrantFlags();
    }

    public static void Module07_09_OpenCrackedDoor() { OpenCrackedDoor(); }
    public static void Module07_0A_ChangeBrightness()
    {
        // C reference (829014): gradually adjust COLDATA toward target, then return to main loop
        OrientLampLightCone();
        ApplyGrayscaleFixed_Incremental();
        if ((COLDATA_copy0 & 0x1f) != overworld_fixed_color_plusminus)
            return;
        submodule_index = 0;
        subsubmodule_index = 0;
    }
    // C: dungeon.c:7179 - Drain swamp pool (6-state machine)
    private static readonly sbyte[] kTurnOffWater_Tab0 = { -1, -1, -1, 1, -1, -1, -1, 1, -1, -1, -1, 1, -1, -1, -1, 1 };
    public static void Module07_0B_DrainSwampPool()
    {
        switch (subsubmodule_index)
        {
            case 0:
                if ((turn_on_off_water_ctr & 7) == 0)
                {
                    int k = (turn_on_off_water_ctr >> 2) & 3;
                    if (water_hdma_var2 == water_hdma_var4) { Dungeon_SetAttrForActivatedWaterOff(); return; }
                    water_hdma_var2 = (ushort)(water_hdma_var2 + kTurnOffWater_Tab0[k]);
                    water_hdma_var3 = (ushort)(water_hdma_var3 + kTurnOffWater_Tab0[k]);
                }
                turn_on_off_water_ctr++;
                LoadGfx.AdjustWaterHDMAWindow(); break;
            case 1:
                ushort v = SrcPtrRead(0x1e0, 0);
                for (int i = 0; i < 0x1000; i++) Set_dung_bg1(i, v);
                dung_cur_quadrant_upload = 0; subsubmodule_index++; break;
            case 2: case 3: case 4: case 5:
                Dungeon_FloodSwampWater_PrepTileMap(); break;
        }
    }

    // C: dungeon.c:7210 - Flood swamp water (12-state machine)
    private static readonly sbyte[] kTurnOnWater_Tab0 = { 1, -1, 1, -1 };
    private static readonly sbyte[] kTurnOnWater_Tab1 = { 1, 2, 1, -1 };
    private static readonly sbyte[] kTurnOnWater_Tab2 = { 1, 1, 1, -1 };
    public static void Module07_0C_FloodSwampWater()
    {
        switch (subsubmodule_index)
        {
            case 0: case 1: case 2: case 3:
                Dungeon_FloodSwampWater_PrepTileMap(); break;
            case 4: case 5: case 6: case 7: case 8:
                if (--turn_on_off_water_ctr == 0)
                {
                    turn_on_off_water_ctr = 4;
                    int depth = ++subsubmodule_index - 4;
                    water_hdma_var3 = 8; water_hdma_var5 = 0; water_hdma_var2 = 0x30;
                    Dungeon_AdjustWaterVomit(0x1654 + 0x10, depth);
                }
                break;
            case 9:
                W12SEL_copy = 3; W34SEL_copy = 0; WOBJSEL_copy = 0;
                TMW_copy = 22; TSW_copy = 1; TS_copy = 1;
                CGWSEL_copy = 2; CGADSUB_copy = 98;
                turn_on_off_water_ctr = 0; subsubmodule_index++; goto case 10;
            case 10:
            {
                int k = turn_on_off_water_ctr & 3;
                ushort r0 = (ushort)(0x688 - BG2VOFS_copy2 - 0x24);
                water_hdma_var3 = (ushort)(water_hdma_var3 + kTurnOnWater_Tab0[k]);
                water_hdma_var5 = (ushort)(water_hdma_var5 + kTurnOnWater_Tab1[k]);
                if (water_hdma_var5 >= r0) { dung_hdr_bg2_properties = 7; subsubmodule_index++; }
                turn_on_off_water_ctr++;
                spotlight_y_lower = (ushort)(0x688 - BG2VOFS_copy2 - water_hdma_var2);
                spotlight_y_upper = (ushort)(spotlight_y_lower + water_hdma_var5);
                LoadGfx.AdjustWaterHDMAWindow_X(spotlight_y_upper);
                break;
            }
            case 11:
                if ((turn_on_off_water_ctr & 7) == 0)
                {
                    int k = (turn_on_off_water_ctr >> 2) & 3;
                    if (water_hdma_var2 == water_hdma_var4) { Dungeon_SetAttrForActivatedWater(); return; }
                    water_hdma_var2 = (ushort)(water_hdma_var2 + kTurnOnWater_Tab2[k]);
                    water_hdma_var3 = (ushort)(water_hdma_var3 + kTurnOnWater_Tab2[k]);
                    ushort a = (ushort)(water_hdma_var4 - water_hdma_var2);
                    if (a == 0 || a == 8) Dungeon_AdjustWaterVomit((ushort)(a == 0 ? 0x16b4 : 0x168c), 5);
                }
                turn_on_off_water_ctr++;
                LoadGfx.AdjustWaterHDMAWindow(); break;
        }
    }
    // C: dungeon.c:5953 (src = SrcPtr(srcOff))
    private static void Dungeon_AdjustWaterVomit(ushort srcOff, int depth)
    {
        int s = 0;
        int dsto = (word_7E047C >> 1) + XY(0, 2);
        int dst = dsto;
        do
        {
            Set_dung_bg2(dst + 0, SrcPtrRead(srcOff, s + 0));
            Set_dung_bg2(dst + 1, SrcPtrRead(srcOff, s + 1));
            Set_dung_bg2(dst + 2, SrcPtrRead(srcOff, s + 2));
            Set_dung_bg2(dst + 3, SrcPtrRead(srcOff, s + 3));
            dst += XY(0, 1); s += 4;
        } while (--depth != 0);
        int vram = 0;
        for (int i = 0; i < 4; i++)
        {
            int d = dsto;
            Set_vram_upload_data(vram + 0, Dungeon_MapVramAddr((ushort)dsto));
            Set_vram_upload_data(vram + 1, 0x980);
            Set_vram_upload_data(vram + 2, Get_dung_bg2(d + XY(0, 0)));
            Set_vram_upload_data(vram + 3, Get_dung_bg2(d + XY(0, 1)));
            Set_vram_upload_data(vram + 4, Get_dung_bg2(d + XY(0, 2)));
            Set_vram_upload_data(vram + 5, Get_dung_bg2(d + XY(0, 3)));
            Set_vram_upload_data(vram + 6, Get_dung_bg2(d + XY(0, 4)));
            vram += 7; dsto++;
        }
        Set_vram_upload_data(vram, 0xffff);
        nmi_load_bg_from_vram = 1;
    }

    // C: dungeon.c:7278 - Flood dam (6-state machine)
    private static readonly Action[] kWatergateFuncs_arr = {
        FloodDam_PrepTiles_init, Watergate_Main_State1, Watergate_Main_State1,
        Watergate_Main_State1, FloodDam_Expand, FloodDam_Fill
    };
    public static void Module07_0D_FloodDam()
    {
        LoadGfx.FloodDam_PrepFloodHDMA();
        kWatergateFuncs_arr[subsubmodule_index]();
    }
    private static void FloodDam_PrepTiles_init()
    {
        dung_cur_quadrant_upload = 0; overworld_screen_transition = 0;
        WaterFlood_BuildOneQuadrantForVRAM(); dung_cur_quadrant_upload += 4; subsubmodule_index++;
    }
    private static void Watergate_Main_State1()
    {
        overworld_screen_transition = 0;
        WaterFlood_BuildOneQuadrantForVRAM(); dung_cur_quadrant_upload += 4; subsubmodule_index++;
    }
    private static void FloodDam_Expand()
    {
        watergate_var1++;
        water_hdma_var3 = (ushort)(watergate_var1 >> 1);
        byte r0 = (byte)(water_hdma_var3 - 8);
        g_ram[0x676] = (byte)word_7E0678; // BYTE(spotlight_y_upper)
        g_ram[0x67A] += 1;  // BYTE(spotlight_var4) += 1
        g_ram[0x684] = (byte)(spotlight_var4 + r0); // BYTE(water_hdma_var2)

        if ((watergate_var1 & 0xf) != 0)
            return;

        if (watergate_var1 == 64)
            subsubmodule_index++;

        RoomDraw_Object_Nx4_Bg2(10, kWatergateSrcs1[(watergate_var1 >> 4) - 1], watergate_pos >> 1);
        int pos = watergate_pos;
        int n = 3;
        int dma_ptr = 0;
        do
        {
            dma_ptr = Misc.Dungeon_PrepOverlayDma_watergate(dma_ptr, (ushort)pos, 0x881, 4);
            pos += 6;
        } while (--n != 0);
        nmi_copy_packets_flag = 1;
    }
    private static readonly ushort[] kWatergateSrcs1 = { 0x12f8, 0x1348, 0x1398, 0x13e8 };
    /// <summary>Port: the first tile of a dam's gate drawn open (what the picture's water is read by).</summary>
    internal static ushort OpenGateTile => SrcPtrRead(kWatergateSrcs1[3], 0);
    private static void FloodDam_Fill()
    {
        g_ram[0x684]++; // BYTE(water_hdma_var2)++
        byte t = (byte)(g_ram[0x684] + (byte)spotlight_y_upper);
        if (t >= 225)
        {
            dung_cur_quadrant_upload = 0; submodule_index = 0; subsubmodule_index = 0;
            TMW_copy = 0; TSW_copy = 0; LoadGfx.IrisSpotlight_ResetTable();
        }
    }
    // C: dungeon.c:329
    private static readonly Action[] kDungeon_SpiralStaircase = {
        Module07_0E_00_InitPriorityAndScreens,
        Module07_0E_01_HandleMusicAndResetProps,
        Module07_0E_02_ApplyFilterIf,
        Dungeon_InitializeRoomFromSpecial,
        DungeonTransition_TriggerBGC34UpdateAndAdvance,
        DungeonTransition_TriggerBGC56UpdateAndAdvance,
        DungeonTransition_LoadSpriteGFX,
        Dungeon_SyncBackgroundsFromSpiralStairs,
        Dungeon_InterRoomTrans_State4,
        Dungeon_InterRoomTrans_notDarkRoom,
        Dungeon_InterRoomTrans_State4,
        Dungeon_SpiralStaircase11,
        Dungeon_SpiralStaircase12,
        Dungeon_SpiralStaircase11,
        Dungeon_SpiralStaircase12,
        Dungeon_DoubleApplyAndIncrementGrayscale,
        Dungeon_AdvanceThenSetBossMusicUnorthodox,
        Dungeon_SpiralStaircase17,
        Dungeon_SpiralStaircase18,
        Module07_0E_13_SetRoomAndLayerAndCache,
    };

    public static void Module07_0E_SpiralStairs()
    {
        if (subsubmodule_index >= 7)
        {
            LoadGfx.Graphics_IncrementalVRAMUpload();
            Dungeon_LoadAttribute_Selectable();
        }
        HandleLinkOnSpiralStairs();
        kDungeon_SpiralStaircase[subsubmodule_index]();
    }

    public static void Module07_0E_01_HandleMusicAndResetProps()
    {
        if ((RoomStore.Here == 7 || RoomStore.Here == 23 && !Audio.ZeldaIsPlayingMusicTrack(17)) && (link_which_pendants & 1) == 0)
            music_control = 0xf1;
        staircase_var1 = (byte)((which_staircase_index & 4) != 0 ? 106 : 88);
        overworld_map_state = 0;
        ResetTransitionPropsAndAdvanceSubmodule();
    }

    public static void Module07_0E_02_ApplyFilterIf()
    {
        if (staircase_var1 < 9)
        {
            ApplyPaletteFilter_bounce();
            if (palette_filter_countdown != 0)
                ApplyPaletteFilter_bounce();
        }
        if (staircase_var1 != 0)
        {
            staircase_var1--;
            return;
        }
        tagalong_var5 = link_visibility_status = 12;
    }

    public static void Dungeon_SyncBackgroundsFromSpiralStairs()
    {
        if (follower_indicator == 6 && RoomStore.RoomByte(dungeon_room_index, 100))
            follower_indicator = 0;
        byte bak = link_is_on_lower_level;
        link_y_coord += (ushort)((which_staircase_index & 4) != 0 ? 48 : -48);
        link_is_on_lower_level = (byte)kTeleportPitLevel2[cur_staircase_plane];
        SpiralStairs_MakeNearbyWallsHighPriority_Exiting();
        link_is_on_lower_level = bak;
        link_y_coord += (ushort)((which_staircase_index & 4) != 0 ? -48 : 48);
        BG1HOFS_copy2 = BG2HOFS_copy2;
        BG1VOFS_copy2 = BG2VOFS_copy2;
        Dungeon_AdjustForRoomLayout();
        byte ts = (byte)kSpiralTab1[dung_hdr_bg2_properties], tm = 0x16;
        if (sign8(ts))
        {
            tm = 0x17; ts = 0;
        }
        if (dung_hdr_bg2_properties == 2)
            ts = 3;
        TM_copy = tm;
        TS_copy = ts;
        dung_cur_floor += (byte)((which_staircase_index & 4) != 0 ? -1 : 1);
        staircase_var1 = 24;
        Dungeon_PlayBlipAndCacheQuadrantVisits();
        Hud.Hud_RestoreTorchBackground();
        Dungeon_InterRoomTrans_notDarkRoom();
    }

    public static void Dungeon_AdvanceThenSetBossMusicUnorthodox()
    {
        Dungeon_ResetTorchBackgroundAndPlayerInner();
        staircase_var1 = 0x38;
        subsubmodule_index++;
        Dungeon_SetBossMusicUnorthodox();
    }

    public static void Dungeon_SetBossMusicUnorthodox()
    {
        byte x = 0x1c;
        if (RoomStore.Here != 16)
        {
            x = 0x15;
            if (RoomStore.Here != 7 && !(ParallelWorlds.On && RoomStore.Here == 0xa4))   // (07:FEF7)
            {
                x = GameHost.World.HeraMusic;   // port: a mod's (the game: 0x11)
                if ((ParallelWorlds.On ? !ParallelWorlds.TowerTop() : RoomStore.Here != 23) || Audio.ZeldaIsPlayingMusicTrack(x))
                    return;
            }
            if (music_unk1 != 0xf1 && (link_which_pendants & 1) != 0)
                return;
        }
        music_control = x;
    }

    public static void Dungeon_SpiralStaircase17()
    {
        SpiralStairs_FindLandingSpot();
        if (--staircase_var1 == 0)
        {
            staircase_var1 = (byte)((which_staircase_index & 4) != 0 ? 10 : 24);
            subsubmodule_index++;
        }
    }

    public static void Dungeon_SpiralStaircase18()
    {
        SpiralStairs_FindLandingSpot();
        if (--staircase_var1 == 0)
        {
            subsubmodule_index++;
            overworld_map_state = 0;
        }
    }

    public static void Module07_0E_00_InitPriorityAndScreens()
    {
        SpiralStairs_MakeNearbyWallsHighPriority_Entering();
        if (link_is_on_lower_level != 0)
        {
            TM_copy &= 0xf;
            TS_copy |= 0x10;
            link_is_on_lower_level = 3;
        }
        subsubmodule_index++;
    }

    public static void Module07_0E_13_SetRoomAndLayerAndCache()
    {
        link_is_on_lower_level_mirror = (byte)kTeleportPitLevel1[cur_staircase_plane];
        link_is_on_lower_level = (byte)kTeleportPitLevel2[cur_staircase_plane];
        TM_copy |= 0x10;
        TS_copy &= 0xf;
        if ((which_staircase_index & 4) == 0)
            SpiralStairs_MakeNearbyWallsLowPriority();
        g_ram[0x48E] = (byte)dungeon_room_index;  // BYTE(dungeon_room_index2) = BYTE(dungeon_room_index)
        ResetThenCacheRoomEntryProperties();
    }

    public static void RepositionLinkAfterSpiralStairs()
    {
        link_visibility_status = 0;
        tagalong_var5 = 0;

        int i = (cur_staircase_plane == 0 && byte_7E0492 != 0) ? 1 : 0;
        i += (which_staircase_index & 4) != 0 ? 2 : 0;

        link_x_coord += (ushort)kSpiralStaircaseX[i];
        link_y_coord += (ushort)kSpiralStaircaseY[i];

        if ((TM_copy & 0x10) != 0)
        {
            if (cur_staircase_plane == 2)
            {
                link_is_on_lower_level = 3;
                TM_copy &= 0xf;
                TS_copy |= 0x10;
                if (byte_7E0492 != 2)
                    link_y_coord += 24;
            }
            Tagalong.Follower_Initialize();
        }
        else
        {
            if (cur_staircase_plane != 2)
            {
                TM_copy |= 0x10;
                TS_copy &= 0xf;
                if (byte_7E0492 != 2)
                    link_y_coord -= 24;
            }
            Tagalong.Follower_Initialize();
        }
    }

    public static void SpiralStairs_MakeNearbyWallsHighPriority_Exiting()
    {
        if ((which_staircase_index & 4) != 0)
            return;
        int lf = (word_7E048C + 8) & 0x7f;
        int x = 0, p;
        while ((((p = Get_dung_inter_starcases(x)) * 2) & 0x7f) != lf)
            x++;
        p -= 4;
        word_7E048C = (ushort)(p * 2);
        int dst = p;
        for (int i = 0; i < 5; i++)
        {
            Set_dung_bg2(dst + XY(0, 0), (ushort)(Get_dung_bg2(dst + XY(0, 0)) | 0x2000));
            Set_dung_bg2(dst + XY(0, 1), (ushort)(Get_dung_bg2(dst + XY(0, 1)) | 0x2000));
            Set_dung_bg2(dst + XY(0, 2), (ushort)(Get_dung_bg2(dst + XY(0, 2)) | 0x2000));
            Set_dung_bg2(dst + XY(0, 3), (ushort)(Get_dung_bg2(dst + XY(0, 3)) | 0x2000));
            dst += 1;
        }
    }

    // C: dungeon.c:6831
    public static void Dungeon_PlayMusicIfDefeated()
    {
        byte x = 0x14;
        if (RoomStore.Here != 18)
        {
            x = 0x10;
            if (RoomStore.Here != 2)
            {
                if (Array.IndexOf(kBossRooms, dungeon_room_index) < 0)
                    return;
                if (Sprite.Sprite_CheckIfScreenIsClear())
                    return;
                x = 0x15;
            }
        }
        music_control = x;
    }

    public static void Module07_0F_LandingWipe()
    {
        // C reference (82931d): dispatch to subsubmodule, then animate Link
        switch (subsubmodule_index)
        {
            case 0: Module07_0F_00_InitSpotlight(); break;
            case 1: Module07_0F_01_OperateSpotlight(); break;
        }
        Player.Link_HandleMovingAnimation_FullLongEntry();
        PlayerOam.LinkOam_Main();
    }

    private static void Module07_0F_00_InitSpotlight()
    {
        // C reference (82932d): open the iris spotlight and advance
        LoadGfx.Spotlight_open();
        subsubmodule_index++;
    }

    private static void Module07_0F_01_OperateSpotlight()
    {
        // C reference (829334): run sprites, configure spotlight table each frame
        Sprite.Sprite_Main();
        LoadGfx.IrisSpotlight_ConfigureTable();
        if (submodule_index == 0)
        {
            // Spotlight animation completed - clean up window registers
            W12SEL_copy = 0;
            W34SEL_copy = 0;
            WOBJSEL_copy = 0;
            TMW_copy = 0;
            TSW_copy = 0;
            subsubmodule_index = 0;
            if (queued_music_control != 0xff)
                music_control = queued_music_control;
        }
    }
    // C: dungeon.c:355
    private static readonly Action[] kDungeon_StraightStaircase = {
        Module07_10_00_InitStairs,
        Module07_10_01_ClimbStairs,
    };

    // port (the option "Bug fixes", and always in rooms that a mod joins): out of a drained pool by its south stairs, Link is at the top; down them, in the pool.
    // The original only turns the level it remembers over, but the door that leads into the pool may have written that level already (Swamp Palace, back from the
    // waterfalls, rooms 0x66 to 0x76): it comes out the wrong way round, and the next spiral stairs put him 26 pixels too high, on themselves: he goes straight
    // down again. The stairs to the north (Module07_08) write it, in the original too.
    private static bool PoolStairsCorrected =>
        (byte)kind_of_in_room_staircase == 2 && ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0 || DungBigRoom.Active);

    // straight staircase going up when walking south
    public static void Module07_10_SouthIntraRoomStairs()
    {
        byte t = staircase_var1;
        if (t != 0)
        {
            staircase_var1--;
            if (t == 20)
                link_speed_modifier = 2;
            Player.Link_HandleVelocity();
            Player.ApplyLinksMovementToCamera();
            Dungeon_HandleCamera();
            Player.Link_HandleMovingAnimation_FullLongEntry();
        }
        kDungeon_StraightStaircase[subsubmodule_index]();
    }

    public static void Module07_10_00_InitStairs()
    {
        byte v1 = 0x3c, sfx = 25;
        if ((link_direction & 4) != 0)
        {
            v1 = 0x38; sfx = 23;
            link_is_on_lower_level_mirror = (byte)(PoolStairsCorrected ? 0 : link_is_on_lower_level_mirror ^ 1);
            if ((byte)kind_of_in_room_staircase != 2)
                link_is_on_lower_level ^= 1;
        }
        staircase_var1 = v1;
        sound_effect_1 = sfx;
        link_speed_modifier = 1;
        subsubmodule_index++;
    }

    public static void Module07_10_01_ClimbStairs()
    {
        if (staircase_var1 != 0)
            return;
        if ((link_direction & 8) != 0)
        {
            link_is_on_lower_level_mirror = (byte)(PoolStairsCorrected ? 1 : link_is_on_lower_level_mirror ^ 1);
            if ((byte)kind_of_in_room_staircase != 2)
                link_is_on_lower_level ^= 1;
        }
        subsubmodule_index = 0;
        overworld_screen_transition = 0;
        submodule_index = 0;
        SetAndSaveVisitedQuadrantFlags();
    }

    // C: dungeon.c:363
    private static readonly Action[] kDungeon_StraightStairs = {
        Module07_11_00_PrepAndReset,
        Module07_11_01_FadeOut,
        Module07_11_02_LoadAndPrepRoom,
        Module07_11_03_FilterAndLoadBGChars,
        Module07_11_04_FilterDoBGAndResetSprites,
        Dungeon_SpiralStaircase11,
        Dungeon_SpiralStaircase12,
        Dungeon_SpiralStaircase11,
        Dungeon_SpiralStaircase12,
        Module07_11_09_LoadSpriteGraphics,
        Module07_11_0A_ScrollCamera,
        Module07_11_0B_PrepDestination,
        Dungeon_InterRoomTrans_State4,
        Dungeon_InterRoomTrans_notDarkRoom,
        Dungeon_InterRoomTrans_State4,
        Dungeon_DoubleApplyAndIncrementGrayscale,
        Module07_11_19_SetSongAndFilter,
        Module07_11_11_KeepSliding,
        ResetThenCacheRoomEntryProperties,
    };

    // This is used for straight inter room stairs for example stairs to throne room in first dung
    public static void Module07_11_StraightInterroomStairs()
    {
        if (subsubmodule_index >= 3)
            Dungeon_LoadAttribute_Selectable();
        if (subsubmodule_index >= 13)
            LoadGfx.Graphics_IncrementalVRAMUpload();
        if (staircase_var1 != 0)
        {
            if (staircase_var1-- == 16)
                link_speed_modifier = 2;
            link_direction = (byte)((submodule_index == 18) ? 8 : 4);
            Player.Link_HandleVelocity();
        }
        Player.Link_HandleMovingAnimation_FullLongEntry();
        kDungeon_StraightStairs[subsubmodule_index]();
    }

    public static void Module07_11_00_PrepAndReset()
    {
        if (link_is_running != 0)
        {
            link_is_running = 0;
            link_speed_setting = 2;
        }
        sound_effect_1 = (byte)((which_staircase_index & 4) != 0 ? 24 : 22);
        if (RoomStore.Here == 48 || RoomStore.Here == 64)
            music_control = 0xf1;
        ResetTransitionPropsAndAdvance_ResetInterface();
    }

    public static void Module07_11_01_FadeOut()
    {
        if (staircase_var1 < 9)
        {
            ApplyPaletteFilter_bounce();
            if ((byte)palette_filter_countdown == 23)
                subsubmodule_index++;
        }
    }

    public static void Module07_11_02_LoadAndPrepRoom()
    {
        ApplyPaletteFilter_bounce();
        Dungeon_LoadRoom();
        RoomFrame.StairsArrival();   // port: a mod's room: Link into its arrival quadrant
        Dungeon_RestoreStarTileChr();
        LoadGfx.LoadTransAuxGFX();
        Dungeon_LoadCustomTileAttr();
        Dungeon_AdjustForRoomLayout();
        Tagalong.Follower_Initialize();
        subsubmodule_index++;
    }

    public static void Module07_11_03_FilterAndLoadBGChars()
    {
        ApplyPaletteFilter_bounce();
        DungeonTransition_TriggerBGC34UpdateAndAdvance();
    }

    public static void Module07_11_04_FilterDoBGAndResetSprites()
    {
        ApplyPaletteFilter_bounce();
        DungeonTransition_TriggerBGC56UpdateAndAdvance();
        g_ram[0x48E] = (byte)dungeon_room_index;  // BYTE(dungeon_room_index2) = BYTE(dungeon_room_index)
        Dungeon_ResetSprites();
    }

    public static void Module07_11_0B_PrepDestination()
    {
        byte ts = (byte)kSpiralTab1[dung_hdr_bg2_properties], tm = 0x16;
        if (sign8(ts))
        {
            tm = 0x17; ts = 0;
        }
        TM_copy = tm;
        TS_copy = ts;

        link_speed_modifier = 1;
        dung_cur_floor += (byte)((which_staircase_index & 4) != 0 ? -1 : 1);
        staircase_var1 = (byte)((which_staircase_index & 4) != 0 ? 0x32 : 0x3c);
        sound_effect_1 = (byte)((which_staircase_index & 4) != 0 ? 25 : 23);

        byte r0 = 0;
        if (link_is_on_lower_level != 0)
        {
            link_y_coord += (ushort)((submodule_index == 18) ? -32 : 32);
            r0++;
        }
        link_is_on_lower_level_mirror = (byte)kTeleportPitLevel1[cur_staircase_plane];
        link_is_on_lower_level = (byte)kTeleportPitLevel2[cur_staircase_plane];
        if (link_is_on_lower_level != 0)
        {
            link_y_coord += (ushort)((submodule_index == 18) ? -32 : 32);
            r0++;
        }

        if (r0 == 0)
        {
            if (submodule_index == 18)
            {
                link_y_coord += (ushort)((which_staircase_index & 4) != 0 ? -24 : -8);
            }
            else
            {
                link_y_coord += 12;
            }
        }

        Dungeon_PlayBlipAndCacheQuadrantVisits();
        Hud.Hud_RestoreTorchBackground();
        Dungeon_InterRoomTrans_notDarkRoom();
    }

    public static void Module07_11_09_LoadSpriteGraphics()
    {
        ApplyPaletteFilter_bounce();
        subsubmodule_index--;
        LoadGfx.LoadNewSpriteGFXSet();
        Dungeon_HandleTranslucencyAndPalette();
    }

    public static void Module07_11_19_SetSongAndFilter()
    {
        if (overworld_map_state == 5 && (byte)darkening_or_lightening_screen == 0)
        {
            subsubmodule_index++;
            if (RoomStore.Here == 48)
                music_control = 0x1c;
            else if (RoomStore.Here == 64)
                music_control = 0x10;
        }
        ApplyGrayscaleFixed_Incremental();
    }

    public static void Module07_11_11_KeepSliding()
    {
        if (staircase_var1 == 0)
            subsubmodule_index++;
        else
            ApplyGrayscaleFixed_Incremental();
    }

    // C: dungeon.c:8191
    public static void Module07_11_0A_ScrollCamera()
    {
        link_visibility_status = tagalong_var5 = 12;
        int i = overworld_screen_transition;
        BG1VOFS_copy2 = BG2VOFS_copy2 = (ushort)((BG2VOFS_copy2 + kStaircaseTab3[i]) & ~3);
        if ((BG1VOFS_copy2 & 0x1fc) == BitConverter.ToUInt16(g_ram, 0x610 + i * 2))  // (&up_down_scroll_target)[i]
        {
            if (submodule_index >= 18)
                i += 2;
            link_y_coord += (ushort)kStaircaseTab5[i];
            link_visibility_status = tagalong_var5 = 0;
            subsubmodule_index++;
        }
    }

    public static void Module07_14_RecoverFromFall()
    {
        switch (subsubmodule_index)
        {
            case 0:
                Module07_14_00_ScrollCamera();
                break;
            case 1:
                Overworld.RecoverPositionAfterDrowning();
                break;
        }
    }

    public static void Module07_14_00_ScrollCamera()
    {
        for (int i = 0; i < 2; i++)
        {
            if (BG2HOFS_copy2 != BG2HOFS_copy2_cached)
                BG2HOFS_copy2 += (ushort)(BG2HOFS_copy2 < BG2HOFS_copy2_cached ? 1 : -1);
            if (BG2VOFS_copy2 != BG2VOFS_copy2_cached)
                BG2VOFS_copy2 += (ushort)(BG2VOFS_copy2 < BG2VOFS_copy2_cached ? 1 : -1);
        }
        if (BG2HOFS_copy2 == BG2HOFS_copy2_cached && BG2VOFS_copy2 == BG2VOFS_copy2_cached)
            subsubmodule_index++;
        if (hdr_dungeon_dark_with_lantern == 0)
            MirrorBg1Bg2Offs();
    }

    // C: dungeon.c:384
    private static readonly Action[] kDungeon_Teleport = {
        ResetTransitionPropsAndAdvance_ResetInterface,
        Module07_15_01_ApplyMosaicAndFilter,
        Dungeon_InitializeRoomFromSpecial,
        DungeonTransition_LoadSpriteGFX,
        Module07_15_04_SyncRoomPropsAndBuildOverlay,
        Dungeon_InterRoomTrans_State4,
        Dungeon_InterRoomTrans_notDarkRoom,
        Dungeon_InterRoomTrans_State4,
        Dungeon_InterRoomTrans_notDarkRoom,
        Dungeon_InterRoomTrans_State4,
        Dungeon_InterRoomTrans_notDarkRoom,
        Dungeon_InterRoomTrans_State4,
        Dungeon_Staircase14,
        Module07_15_0E_FadeInFromWarp,
        Module07_15_0F_FinalizeAndCacheEntry,
    };

    public static void Module07_15_WarpPad()
    {
        if (subsubmodule_index >= 3)
        {
            LoadGfx.Graphics_IncrementalVRAMUpload();
            Dungeon_LoadAttribute_Selectable();
        }
        kDungeon_Teleport[subsubmodule_index]();
    }

    public static void Module07_15_01_ApplyMosaicAndFilter()
    {
        Overworld.ConditionalMosaicControl();
        MOSAIC_copy = (byte)(mosaic_level | 3);
        ApplyPaletteFilter_bounce();
    }

    public static void Module07_15_04_SyncRoomPropsAndBuildOverlay()
    {
        ApplyGrayscaleFixed_Incremental();
        if (RoomStore.Here == 0x17)
            dung_cur_floor = 4;
        MirrorBg1Bg2Offs();
        Dungeon_AdjustForRoomLayout();
        byte ts = (byte)kSpiralTab1[dung_hdr_bg2_properties], tm = 0x16;
        if (sign8(ts))
        {
            tm = 0x17; ts = 0;
        }
        TM_copy = tm;
        TS_copy = ts;
        WaterFlood_BuildOneQuadrantForVRAM();
        subsubmodule_index++;
    }

    public static void Module07_15_0E_FadeInFromWarp()
    {
        if ((palette_filter_countdown & 1) != 0 && mosaic_level != 0)
            mosaic_level -= 0x10;
        BGMODE_copy = 9;
        MOSAIC_copy = (byte)(mosaic_level | 3);
        ApplyPaletteFilter_bounce();
    }

    public static void Module07_15_0F_FinalizeAndCacheEntry()
    {
        if (overworld_map_state == 5)
        {
            SetAndSaveVisitedQuadrantFlags();
            submodule_index = 0;
            ResetThenCacheRoomEntryProperties();
        }
    }
    // C: dungeon.c:7660 - Peg update (5-phase, acts every 4th frame)
    public static void Module07_16_UpdatePegs()
    {
        if ((++subsubmodule_index & 3) != 0) return;
        switch (subsubmodule_index >> 2)
        {
            case 0: case 1: LoadGfx.Module07_16_UpdatePegs_Step1(); break;
            case 2: LoadGfx.Module07_16_UpdatePegs_Step2(); break;
            case 3: LoadGfx.RecoverPegGFXFromMapping(); break;
            case 4:
                Dungeon_FlipCrystalPegAttribute();
                subsubmodule_index = 0; submodule_index = 0;
                break;
        }
    }
    // Dungeon_FlipCrystalPegAttribute defined below in dungeon attribute section
    // C: dungeon.c:7676
    public static void Module07_17_PressurePlate()
    {
        if (--subsubmodule_index != 0) return;
        link_y_coord -= 2;
        Dungeon_UpdateTileMapWithCommonTile((word_7E04B6 & 0x3f) << 3, (word_7E04B6 >> 3) & 0x1f8, 0xe, inRoom: true);
        submodule_index = (byte)saved_module_for_menu;
    }
    // C: dungeon.c:7684 - Rescued maiden cutscene (11 states)
    private static readonly ushort[] kCrystal_Tab0 = { 0x1618, 0x1658, 0x1658, 0x1618, 0x658, 0x1618, 0x1658 };
    public static void Module07_18_RescuedMaiden()
    {
        switch (subsubmodule_index)
        {
            case 0:
                LoadGfx.PaletteFilter_RestoreBGSubstractiveStrict();
                Ram.Set_main_palette_buffer(0, Ram.Get_main_palette_buffer(32));
                if ((byte)darkening_or_lightening_screen != 255) return;
                for (int i = 0; i < 0x1000; i++) { Set_dung_bg2(i, 0x1ec); Set_dung_bg1(i, 0x1ec); }
                bg1_y_offset = bg1_x_offset = 0; dung_floor_x_offs = dung_floor_y_offs = 0;
                overworld_screen_transition = 0; dung_cur_quadrant_upload = 0;
                subsubmodule_index++; break;
            case 1:
                LoadGfx.PaletteFilter_Crystal();
                TS_copy = 1; flag_is_link_immobilized = 2;
                {
                    int j = Array.IndexOf(kBossRooms, dungeon_room_index) - 4;
                    int dst = kCrystal_Tab0[j] >> 1;
                    for (int n = 0, t = 0; n != 4; n++)
                    {
                        for (int ii = 0; ii != 8; ii++, t++)
                        {
                            Set_dung_bg1(dst + ii + XY(0, 0), (ushort)(0x1f80 | t));
                            Set_dung_bg1(dst + ii + XY(0, 4), (ushort)(0x1f88 | t));
                        }
                        t += 8; dst += XY(0, 1);
                    }
                }
                subsubmodule_index++; break;
            case 2: case 4: case 6: case 8: Dungeon_InterRoomTrans_notDarkRoom(); break;
            case 3: case 5: case 7: case 9: Dungeon_InterRoomTrans_State4(); break;
            case 10:
                is_nmi_thread_active++;
                Ending.Polyhedral_InitializeThread();
                CrystalCutscene_Initialize();
                submodule_index = 0;
                subsubmodule_index = 0;
                break;
        }
    }
    // C: dungeon.c:7734
    public static void Module07_19_MirrorFade()
    {
        Overworld.Overworld_ResetMosaic_alwaysIncrease();
        if (--INIDISP_copy == 0)
        {
            main_module_index = 5; submodule_index = 0;
            nmi_load_bg_from_vram = 0; last_music_control = music_unk1;
            if (palette_swap_flag != 0) LoadGfx.Palette_RevertTranslucencySwap();
        }
    }
    // C: dungeon.c:7747 - Triforce door opening animation
    private static readonly ushort[] kOpenGanonDoor_Tab = { 0x2556, 0x2596, 0x25d6, 0x2616 };
    public static void Module07_1A_RoomDraw_OpenTriforceDoor_bounce()
    {
        flag_is_link_immobilized = 1;
        if (R16 != 0) { if (--g_ram[0xC8] != 0 || --g_ram[0xC9] != 0) return;  // --BYTE(R16) || --HIBYTE(R16)
        sound_effect_ambient = 21; link_force_hold_sword_up = 0; link_cant_change_direction = 0; }
        flag_is_link_immobilized = 0;
        if ((++subsubmodule_index & 3) != 0) return;
        ushort srcOff = kOpenGanonDoor_Tab[(subsubmodule_index - 4) >> 2];
        for (int i = 0; i < 8; i++)
        {
            Set_dung_bg2(XY(44 + i, 3), SrcPtrRead(srcOff, i * 4 + 0));
            Set_dung_bg2(XY(44 + i, 4), SrcPtrRead(srcOff, i * 4 + 1));
            Set_dung_bg2(XY(44 + i, 5), SrcPtrRead(srcOff, i * 4 + 2));
            Set_dung_bg2(XY(44 + i, 6), SrcPtrRead(srcOff, i * 4 + 3));
        }
        Misc.Dungeon_PrepOverlayDma_watergate(0, 0x1d8, 0x881, 8);
        if (subsubmodule_index == 16)
        {
            WriteAttr2(XY(44, 5), 0x202); WriteAttr2(XY(44, 6), 0x202);
            WriteAttr2(XY(50, 5), 0x200); WriteAttr2(XY(50, 6), 0x200);
            for (int i = 0; i < 6; i += 2)
                for (int r = 0; r < 7; r++) WriteAttr2(XY(45 + i, r), 0);
            if (ParallelWorlds.On && g_ram[0xF358] != 0)
                music_control = 0x1c;   // (01:F6A1, 07:FD4E: the second quest's room, no way up)
            else
            {
                var rb = room_bounds_y; rb.a0 = unchecked((ushort)(-64)); room_bounds_y = rb;
                if (ParallelWorlds.On) dungeon_room_index = 0;
            }
            submodule_index = 0; subsubmodule_index = 0;
        }
        nmi_copy_packets_flag = 1;
    }
}
