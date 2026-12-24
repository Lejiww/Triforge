using System;

namespace Triforge.ZeldaGame;

using static Ram;
using static Misc;

/// <summary>dungeon.c: palettes, the camera, the layer effects.</summary>
public static partial class Dungeon
{
    // ========== Palette and color ==========
    public static void ApplyGrayscaleFixed_Incremental()
    {
        byte a = (byte)(COLDATA_copy0 & 0x1f);
        if (a == overworld_fixed_color_plusminus) return;
        a = (byte)(a + (a < overworld_fixed_color_plusminus ? 1 : -1));
        Dungeon_ApproachFixedColor_variable(a);
    }
    public static void Dungeon_ApproachFixedColor_variable(byte a)
    {
        COLDATA_copy0 = (byte)(a | 0x20);
        COLDATA_copy1 = (byte)(a | 0x40);
        COLDATA_copy2 = (byte)(a | 0x80);
    }
    public static void ApplyPaletteFilter_bounce()
    {
        LoadGfx.ApplyPaletteFilter_bounce();
    }
    // Dungeon_DoubleApplyAndIncrementGrayscale defined above in Module07 section
    public static void Dungeon_HandleTranslucencyAndPalette()
    {
        if (palette_swap_flag != 0)
            LoadGfx.Palette_RevertTranslucencySwap();

        CGWSEL_copy = 2;
        CGADSUB_copy = 0xb3;

        byte torch = dung_num_lit_torches;
        if (dung_want_lights_out == 0)
        {
            byte a;
            if (dung_hdr_bg2_properties == 0)
                a = 0x20;
            else if (dung_hdr_bg2_properties == 7)
                a = 0x32;
            else if (dung_hdr_bg2_properties == 4)
                a = 0x62;
            else if (dung_hdr_bg2_properties == 2)
            {
                LoadGfx.Palette_AssertTranslucencySwap();
                if (RoomStore.RoomByte(dungeon_room_index, 13))
                {
                    for (int i = 0; i < 6; i++)
                        Set_agahnim_pal_setting(i, 0);
                    LoadGfx.Palette_LoadAgahnim();
                }
                a = 0x70;
            }
            else
                a = 0x20;

            CGADSUB_copy = a;
            torch = 3;
        }
        overworld_fixed_color_plusminus = RoomDarkness(torch < kLitTorchesColorPlus.Length ? torch : 0);
        palette_filter_countdown = 31;
        mosaic_target_level = 0;
        darkening_or_lightening_screen = 2;
        overworld_palette_aux_or_main = 0;
        LoadGfx.Palette_Load_DungeonSet();
        LoadGfx.Palette_Load_Sp0L();
        LoadGfx.Palette_Load_Sp5L();
        LoadGfx.Palette_Load_Sp6L();
        subsubmodule_index += 1;
    }
    public static void Dungeon_UpdatePegGFXBuffer(int x, int y)
    {
        // Copy 64 words from g_ram[0xb340 + x] to messaging_buf
        // and 64 words from g_ram[0xb340 + y] to messaging_buf + 128 bytes
        int srcBase = 0xb340;
        for (int i = 0; i < 64; i++)
        {
            ushort val = BitConverter.ToUInt16(g_ram, srcBase + x + i * 2);
            Set_messaging_buf(i, val);
        }
        for (int i = 0; i < 64; i++)
        {
            ushort val = BitConverter.ToUInt16(g_ram, srcBase + y + i * 2);
            Set_messaging_buf(64 + i, val);
        }
        nmi_subroutine_index = 23;
    }

    // ========== Camera ==========
    public static void Dungeon_PrepareNextRoomQuadrantUpload()
    {
        int ofs = (overworld_screen_transition & 0xf) + dung_cur_quadrant_upload;
        int srcBase = kUploadBgSrcs[ofs] / 2;
        int p = 0;
        do
        {
            do
            {
                // UploadVram_32x32 *d = &g_ram[0x1000 + p * 2]; d->row[N].col[M] = d + N*64 + M*2
                int d = 0x1000 + p * 2;
                WriteRamWord(d + 0, Get_dung_bg2(srcBase + XY(0, 0)));    // row0 col0
                WriteRamWord(d + 2, Get_dung_bg2(srcBase + XY(1, 0)));    // row0 col1
                WriteRamWord(d + 64, Get_dung_bg2(srcBase + XY(0, 1)));   // row1 col0
                WriteRamWord(d + 66, Get_dung_bg2(srcBase + XY(1, 1)));   // row1 col1
                WriteRamWord(d + 128, Get_dung_bg2(srcBase + XY(0, 2)));  // row2 col0
                WriteRamWord(d + 130, Get_dung_bg2(srcBase + XY(1, 2)));  // row2 col1
                WriteRamWord(d + 192, Get_dung_bg2(srcBase + XY(0, 3)));  // row3 col0
                WriteRamWord(d + 194, Get_dung_bg2(srcBase + XY(1, 3)));  // row3 col1
                srcBase += 2;
                p += 2;
            } while ((p & 0x1f) != 0);
            srcBase += 224;
            p += 128 - 32;
        } while (p != 0x400);
        dung_cur_quadrant_upload += 4;
        g_ram[0x116] = kUploadBgDsts[ofs]; // BYTE(nmi_load_target_addr)
        nmi_subroutine_index = 1;
        nmi_disable_core_updates = 1;
    }
    public static void DungeonTransition_AdjustCamera_X(byte arg)
    {
        ushort[] kUpDownScroll = { 0, 256, 256, 0 };
        left_right_scroll_target = kUpDownScroll[arg * 2];
        left_right_scroll_target_end = kUpDownScroll[arg * 2 + 1];
    }

    public static void DungeonTransition_AdjustCamera_Y(byte arg)
    {
        ushort[] kUpDownScroll = { 0, 272, 256, 16 };
        up_down_scroll_target = kUpDownScroll[arg];
        up_down_scroll_target_end = kUpDownScroll[arg + 1];
    }

    public static void HandleEdgeTransition_AdjustCameraBoundaries(byte arg)
    {
        ushort[] kCameraBoundsX = { 127, 383, 127, 383 };
        ushort[] kCameraBoundsY = { 120, 376, 136, 392 };
        overworld_screen_transition = arg;
        if ((link_direction & 3) != 0)
        {
            byte t = (byte)((link_direction & 1) != 0 ? 0 : 2);
            if (link_quadrant_x != 0) t += 1;
            camera_x_coord_scroll_low = kCameraBoundsX[t];
            camera_x_coord_scroll_hi = (ushort)(camera_x_coord_scroll_low + 2);
        }
        else
        {
            byte t = (byte)((link_direction & 4) != 0 ? 0 : 2);
            if (link_quadrant_y != 0) t += 1;
            camera_y_coord_scroll_low = kCameraBoundsY[t];
            camera_y_coord_scroll_hi = (ushort)(camera_y_coord_scroll_low + 2);
        }
    }

    public static void Dungeon_AdjustQuadrant()
    {
        composite_of_layout_and_quadrant = (byte)(dung_layout_and_starting_quadrant | link_quadrant_y | link_quadrant_x);
    }
    public static void HandleEdgeTransitionMovementEast_RightBy8() { link_x_coord += 8; Dungeon_StartInterRoomTrans_Right(); }
    public static void HandleEdgeTransitionMovementSouth_DownBy16() { link_y_coord += 16; Dungeon_StartInterRoomTrans_Down(); }
    public static void AdjustQuadrantAndCamera_left()
    {
        link_quadrant_x ^= 1;
        Dungeon_AdjustQuadrant();
        var rb = room_bounds_x; RoomBounds_SubA(ref rb); room_bounds_x = rb;
        SetAndSaveVisitedQuadrantFlags();
    }

    public static void AdjustQuadrantAndCamera_right()
    {
        link_quadrant_x ^= 1;
        Dungeon_AdjustQuadrant();
        var rb = room_bounds_x; RoomBounds_AddA(ref rb); room_bounds_x = rb;
        SetAndSaveVisitedQuadrantFlags();
    }

    public static void AdjustQuadrantAndCamera_up()
    {
        link_quadrant_y ^= 2;
        Dungeon_AdjustQuadrant();
        var rb = room_bounds_y; RoomBounds_SubA(ref rb); room_bounds_y = rb;
        SetAndSaveVisitedQuadrantFlags();
    }

    public static void AdjustQuadrantAndCamera_down()
    {
        link_quadrant_y ^= 2;
        Dungeon_AdjustQuadrant();
        var rb = room_bounds_y; RoomBounds_AddA(ref rb); room_bounds_y = rb;
        SetAndSaveVisitedQuadrantFlags();
    }

    // ========== Layer effects ==========
    // C: dungeon.c:190 (declared [28], only the first 8 are set)
    private static readonly Action[] kDungeon_Effect_Handler = {
        LayerEffect_Nothing,
        LayerEffect_Nothing,
        LayerEffect_Scroll,
        LayerEffect_WaterRapids,
        LayerEffect_Trinexx,
        LayerEffect_Agahnim2,
        LayerEffect_InvisibleFloor,
        LayerEffect_Ganon,
    };

    public static void Dungeon_HandleLayerEffect()
    {
        kDungeon_Effect_Handler[dung_hdr_collision_2]();
    }

    public static void LayerEffect_Nothing() { }

    public static void LayerEffect_Scroll()
    {
        if ((dung_savegame_state_bits & 0x8000) != 0)
        {
            dung_hdr_collision_2 = 0;
            return;
        }
        dung_floor_x_vel = dung_floor_y_vel = 0;
        if ((dung_floor_move_flags & 1) != 0) return;
        int t = Get_dung_some_subpixel(1) + 0x80;
        Set_dung_some_subpixel(1, (byte)t);
        int vel = t >> 8;
        if ((dung_floor_move_flags & 2) != 0)
            vel = -vel;
        if (dung_floor_move_flags < 4)
        {
            dung_floor_x_vel = (ushort)(short)vel;
            dung_floor_x_offs = (ushort)(dung_floor_x_offs - vel);
            BG1HOFS_copy2 = (ushort)(BG2HOFS_copy2 + dung_floor_x_offs);
        }
        else
        {
            dung_floor_y_vel = (ushort)(short)vel;
            dung_floor_y_offs = (ushort)(dung_floor_y_offs - vel);
            BG1VOFS_copy2 = (ushort)(BG2VOFS_copy2 + dung_floor_y_offs);
        }
    }

    public static void LayerEffect_WaterRapids()
    {
        int t = Get_dung_some_subpixel(1) + 0x80;
        Set_dung_some_subpixel(1, (byte)t);
        dung_floor_x_vel = (ushort)(-(t >> 8));
    }

    public static void LayerEffect_Trinexx()
    {
        dung_floor_x_offs += dung_floor_x_vel;
        dung_floor_y_offs += dung_floor_y_vel;
        dung_floor_x_vel = 0;
        dung_floor_y_vel = 0;
    }

    public static void LayerEffect_Agahnim2()
    {
        int j = frame_counter & 0x7f;
        if ((j == 3 || j == 36) && !GameHost.World.FlashesOff)   // port
        {
            Set_main_palette_buffer(0x6d, 0x1d59);
            Set_main_palette_buffer(0x6e, 0x25ff);
            Set_main_palette_buffer(0x77, 0x1a);
            Set_main_palette_buffer(0x6f, 0x1a);
            flag_update_cgram_in_nmi++;
        }
        else if (j == 5 || j == 38)
        {
            Set_main_palette_buffer(0x6d, Get_aux_palette_buffer(0x6d));
            Set_main_palette_buffer(0x6e, Get_aux_palette_buffer(0x6e));
            ushort v = Get_aux_palette_buffer(0x6f);
            Set_main_palette_buffer(0x77, v);
            Set_main_palette_buffer(0x6f, v);
            flag_update_cgram_in_nmi++;
        }
        TS_copy = 2;
    }

    public static void LayerEffect_InvisibleFloor()
    {
        int count = 0;
        for (int i = 0; i < 16; i++)
            count += (Get_dung_object_tilemap_pos(i) & 0x8000) != 0 ? 1 : 0;

        ushort x = 0x2940, y = 0x4e60;
        if (count == 0 && !GameHost.World.InvisibleFloorsShown) x = y = 0;   // port: a mod that sees them

        if (Get_aux_palette_buffer(0x7b) != x)
        {
            Set_main_palette_buffer(0x7b, x);
            Set_aux_palette_buffer(0x7b, x);
            Set_main_palette_buffer(0x7c, y);
            Set_aux_palette_buffer(0x7c, y);
            flag_update_cgram_in_nmi++;
        }
        TS_copy = 2;
    }

    public static void LayerEffect_Ganon()
    {
        int count = 0;
        for (int i = 0; i < 16; i++)
            count += (Get_dung_object_tilemap_pos(i) & 0x8000) != 0 ? 1 : 0;

        byte_7E04C5 = (byte)count;
        if (count == 0)
        {
            TS_copy = 0;
            CGADSUB_copy = 0xb3;
        }
        else if (count == 1)
        {
            TS_copy = 2;
            CGADSUB_copy = 0x70;
        }
        else
        {
            TS_copy = 0;
            CGADSUB_copy = 0x70;
        }
    }
}
