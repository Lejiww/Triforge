using System;

namespace Triforge.ZeldaGame;

using static Ram;
using static Misc;

/// <summary>dungeon.c: loading a room: its header, objects, layout, VRAM.</summary>
public static partial class Dungeon
{
    // ========== VRAM ==========
    public static void Dungeon_Store2x2(ushort pos, ushort t0, ushort t1, ushort t2, ushort t3, byte attr)
    {
        int off = vram_upload_offset >> 1;
        Set_vram_upload_data(off + 2, t0);
        Set_vram_upload_data(off + 5, t1);
        Set_vram_upload_data(off + 8, t2);
        Set_vram_upload_data(off + 11, t3);
        Set_overworld_tileattr(pos, t0);
        Set_overworld_tileattr(pos + 64, t1);
        Set_overworld_tileattr(pos + 1, t2);
        Set_overworld_tileattr(pos + 65, t3);
        Set_dung_bg2_attr_table(pos, attr);
        Set_dung_bg2_attr_table(pos + 64, attr);
        Set_dung_bg2_attr_table(pos + 1, attr);
        Set_dung_bg2_attr_table(pos + 65, attr);
        Set_vram_upload_data(off + 0, Dungeon_MapVramAddr(pos));
        Set_vram_upload_data(off + 3, Dungeon_MapVramAddr((ushort)(pos + 64)));
        Set_vram_upload_data(off + 6, Dungeon_MapVramAddr((ushort)(pos + 1)));
        Set_vram_upload_data(off + 9, Dungeon_MapVramAddr((ushort)(pos + 65)));
        Set_vram_upload_data(off + 1, 0x100);
        Set_vram_upload_data(off + 4, 0x100);
        Set_vram_upload_data(off + 7, 0x100);
        Set_vram_upload_data(off + 10, 0x100);
        Set_vram_upload_data(off + 12, 0xffff);
        vram_upload_offset += 24;
        nmi_load_bg_from_vram = 1;
    }

    public static ushort Dungeon_MapVramAddr(ushort pos)
    {
        pos *= 2;
        return TypeHelpers.Swap16((ushort)(((pos & 0x40) << 4) | ((pos & 0x303f) >> 1) | ((pos & 0xf80) >> 2)));
    }

    public static ushort Dungeon_MapVramAddrNoSwap(ushort pos)
    {
        pos *= 2;
        return (ushort)(((pos & 0x40) << 4) | ((pos & 0x303f) >> 1) | ((pos & 0xf80) >> 2));
    }

    // ========== Room loading ==========
    public static void Dungeon_LoadRoom()
    {
        DungBigRoom.BeforeLoadRoom();   // port: a room loaded while in a mod's big room: an ordinary room again first
        Dungeon_LoadHeader();
        dung_unk6 = 0;
        dung_hdr_collision_2_mirror = dung_hdr_collision_2;
        dung_hdr_collision_2_mirror_PADDING = Get_dung_hdr_tag(0);
        Set_dung_some_subpixel(0, 0x30);
        Set_dung_some_subpixel(1, 0xff);
        dung_floor_move_flags = 0;
        word_7E0420 = 0;
        dung_floor_x_vel = dung_floor_y_vel = 0;
        dung_floor_x_offs = dung_floor_y_offs = 0;
        invisible_door_dir_and_index_x2 = 0xffff;
        dung_blastwall_flag_x = dung_blastwall_flag_y = 0;
        dung_unk_blast_walls_2 = dung_unk_blast_walls_3 = 0;
        water_hdma_var5 = 0;
        dung_num_toggle_floor = 0;
        dung_num_toggle_palace = 0;
        dung_unk2 = 0;
        dung_cur_quadrant_upload = 0;
        dung_num_inter_room_upnorth_stairs = 0;
        dung_num_inter_room_southdown_stairs = 0;
        dung_num_inroom_upnorth_stairs = 0;
        dung_num_inroom_southdown_stairs = 0;
        dung_num_interpseudo_upnorth_stairs = 0;
        dung_num_inroom_upnorth_stairs_water = 0;
        dung_num_activated_water_ladders = 0;
        dung_num_water_ladders = 0;
        dung_some_stairs_unk4 = 0;
        dung_num_stairs_1 = 0;
        dung_num_stairs_2 = 0;
        dung_num_stairs_wet = 0;
        dung_num_inroom_upsouth_stairs_water = 0;
        dung_num_wall_upnorth_spiral_stairs = 0;
        dung_num_wall_downnorth_spiral_stairs = 0;
        dung_num_wall_upnorth_spiral_stairs_2 = 0;
        dung_num_wall_downnorth_spiral_stairs_2 = 0;
        dung_num_inter_room_upnorth_straight_stairs = 0;
        dung_num_inter_room_upsouth_straight_stairs = 0;
        dung_num_inter_room_downnorth_straight_stairs = 0;
        dung_num_inter_room_downsouth_straight_stairs = 0;
        Set_dung_exit_door_addresses(0, 0);
        Set_dung_exit_door_addresses(1, 0);
        Set_dung_exit_door_addresses(2, 0);
        Set_dung_exit_door_addresses(3, 0);
        dung_exit_door_count = 0;
        dung_door_switch_triggered = 0;
        dung_num_star_shaped_switches = 0;
        dung_misc_objs_index = 0;
        dung_index_of_torches = 0;
        dung_num_chests_x2 = 0;
        dung_num_bigkey_locks_x2 = 0;
        dung_unk5 = 0;
        dung_cur_door_idx = 0;

        for (int i = 0; i < 16; i++)
        {
            Set_dung_door_tilemap_address(i, 0);
            Set_door_type_and_slot(i, 0);
            Set_dung_door_direction(i, 0);
            Set_dung_torch_timers(i, 0);
            Set_dung_replacement_tile_state(i, 0);
            Set_dung_object_pos_in_objdata(i, 0);
            Set_dung_object_tilemap_pos(i, 0);
        }

        // --- Room drawing (matching C dungeon.c Dungeon_LoadRoom) ---
        // GetDungeonRoomLayout: get offset into kDungeonRoom for this room
        int cur_p0_off = RoomStore.RoomData(dungeon_room_index);   // port: kDungeonRoomOffs, or a mod's room
        dung_load_ptr_offs = 0;
        RoomDraw_DrawFloors(cur_p0_off);

        ushort old_offs = dung_load_ptr_offs;
        byte[] roomData = Assets.g_asset_ptrs[Assets.kDungeonRoom_idx];
        int roomBase = Assets.g_asset_offsets[Assets.kDungeonRoom_idx];
        dung_layout_and_starting_quadrant = roomData[roomBase + cur_p0_off + dung_load_ptr_offs];

        // GetDefaultRoomLayout: get offset into kDungeonRoomDefault for this layout
        int cur_p1_off = (int)Assets.GetAssetU16(Assets.kDungeonRoomDefaultOffs_idx, dung_layout_and_starting_quadrant >> 2);

        dung_load_ptr_offs = 0;
        RoomDraw_DrawAllObjects_Default(cur_p1_off);

        dung_load_ptr_offs = (ushort)(old_offs + 1);

        RoomDraw_DrawAllObjects(cur_p0_off);  // Layer 1 objects
        dung_load_ptr_offs += 2;

        // Switch to BG2 offsets (draws to dung_bg1 = 0x4000)
        // C reference: memcpy(&dung_line_ptrs_row0, kDungeon_DrawObjectOffsets_BG2, 33)
        // dung_line_ptrs_row0 is at g_ram+0xBF
        Array.Copy(kDungeon_DrawObjectOffsets_BG2, 0, g_ram, 0xBF, 33);
        RoomDraw_DrawAllObjects(cur_p0_off);  // Layer 2 objects to BG2
        dung_load_ptr_offs += 2;

        // Switch to BG1 offsets (draws to dung_bg2 = 0x2000)
        Array.Copy(kDungeon_DrawObjectOffsets_BG1, 0, g_ram, 0xBF, 33);
        RoomDraw_DrawAllObjects(cur_p0_off);  // Layer 3 objects

        // Draw pushable blocks
        for (dung_load_ptr_offs = 0; dung_load_ptr_offs != 0x18C; dung_load_ptr_offs += 4)
        {
            ushort mRoom = BitConverter.ToUInt16(g_ram, 0xF940 + dung_load_ptr_offs);
            ushort mTilemap = BitConverter.ToUInt16(g_ram, 0xF940 + dung_load_ptr_offs + 2);
            if (mRoom == dungeon_room_index)
                DrawObjects_PushableBlock(mTilemap, dung_load_ptr_offs);
        }
        for (int e = 0; e < RoomStore.Blocks.Count; e++)   // port: the mods' rooms' blocks
            if (RoomStore.Blocks[e].room == dungeon_room_index)
                DrawObjects_PushableBlock(RoomStore.Blocks[e].tile, (ushort)(RoomStore.ExtSlot | e * 4));

        // Draw lightable torches
        dung_index_of_torches = dung_index_of_torches_start = dung_misc_objs_index;
        int ti = 0;
        do
        {
            if (Get_dung_torch_data(ti >> 1) == dungeon_room_index)
            {
                ti += 2;
                do
                {
                    ushort t = Get_dung_torch_data(ti >> 1);
                    ti += 2;
                    DrawObjects_LightableTorch(t, ti - 2);
                } while (Get_dung_torch_data(ti >> 1) != 0xffff);
                break;
            }
            ti += 2;
            ushort tt;
            do
            {
                tt = Get_dung_torch_data(ti >> 1);
                ti += 2;
            } while (tt != 0xffff);
        } while (ti != 0x120);
        if (RoomStore.Torches.Count != 0 && RoomStore.Torches.TryGetValue(dungeon_room_index, out var modTorches))
            for (int e = 0; e < modTorches.Length; e++)   // port: a mod's room's torches
                DrawObjects_LightableTorch(modTorches[e], RoomStore.ExtSlot | e * 2);

        dung_load_ptr_offs = 0x120;
        DungBigRoom.AfterLoadRoom();   // port: a mod's big room part with open seams: its outer walls go on across them
        RoomFrame.AfterLoadRoom();     // port: a mod's room's doorways anywhere in its walls
        GameHost.Doors.OnRoomDrawn(dungeon_room_index);   // port: a mod's tiles over the room drawn
    }

    /// <summary>
    /// Port (modding, RoomFrame): a regular doorway's tiles (the game's, kDoorTypeSrcData*) drawn at any 8-pixel tile of
    /// the room's main layer, in a wall of side <paramref name="side"/> (0 top, 1 bottom: 4 x 3 tiles; 2 left, 3 right:
    /// 3 x 4), (tx, ty) its top left. Only the picture: no door of the game's door list.
    /// </summary>
    internal static void RoomDraw_ModDoorway(int side, int tx, int ty)
    {
        ushort bak = dung_line_ptrs_row0;
        int d = XY(tx & 63, ty & 63), t = kDoorType_Regular >> 1;
        dung_line_ptrs_row0 = 0x2000;   // the room's main layer (its walls)
        if (side <= 1)
        {
            ushort src = side == 0 ? kDoorTypeSrcData[t] : kDoorTypeSrcData2[t];
            for (int j = 0; j < 4; j++, d++)
                for (int r = 0; r < 3; r++) DstWrite(d + XY(0, r), SrcPtrRead(src, j * 3 + r));
        }
        else
        {
            ushort src = side == 2 ? kDoorTypeSrcData3[t] : kDoorTypeSrcData4[t];
            for (int j = 0; j < 3; j++, d++)
                for (int r = 0; r < 4; r++) DstWrite(d + XY(0, r), SrcPtrRead(src, j * 4 + r));
        }
        dung_line_ptrs_row0 = bak;
    }

    /// <summary>Port (modding, the map editor): a door place's tilemap byte offset (kDoorPositionToTilemapOffs_*), side 0 top, 1 bottom, 2 left, 3 right.</summary>
    internal static int DoorPlace(int side, int position) => (side switch
    {
        0 => kDoorPositionToTilemapOffs_Up, 1 => kDoorPositionToTilemapOffs_Down, 2 => kDoorPositionToTilemapOffs_Left, _ => kDoorPositionToTilemapOffs_Right,
    })[Math.Clamp(position, 0, 11)];

    /// <summary>Port (modding, Game.Graphics): the main background palette (palette_main_indoors) of header byte 1.</summary>
    internal static int MainPaletteOf(int headerPalette) => kDungPalinfos[headerPalette].pal0;

    /// <summary>
    /// Port (modding, Game.Graphics): a room's data (<paramref name="data"/>, as kDungeonRoom holds a room's: floors,
    /// layout, the three layers' objects and doors) drawn as Dungeon_LoadRoom draws it - floors, the layout's objects,
    /// layers 1-3 - with its tile set's attributes (<paramref name="tileset"/>: the header's byte 2), apart from the game:
    /// its memory is put back as it was, nothing reaches the screen. The two tilemaps (main layer, layer 2; 64 x 64
    /// words each) and the main layer's attributes are returned.
    /// </summary>
    internal static (ushort[] Main, ushort[] Upper, byte[] Attr) DrawRoomApart(byte[] data, int tileset)
    {
        var ram = (byte[])g_ram.Clone();
        var ptr = Assets.g_asset_ptrs[Assets.kDungeonRoom_idx];
        int ofs = Assets.g_asset_offsets[Assets.kDungeonRoom_idx];
        try
        {
            Assets.g_asset_ptrs[Assets.kDungeonRoom_idx] = data;
            Assets.g_asset_offsets[Assets.kDungeonRoom_idx] = 0;
            Array.Clear(g_ram, dung_bg2_offset, 0x4000);
            Array.Copy(kDungeon_DrawObjectOffsets_BG1, 0, g_ram, 0xBF, 33);
            dung_load_ptr_offs = 0;
            RoomDraw_DrawFloors(0);
            ushort old_offs = dung_load_ptr_offs;
            dung_layout_and_starting_quadrant = data[dung_load_ptr_offs];
            dung_load_ptr_offs = 0;
            RoomDraw_DrawAllObjects_Default(Assets.GetAssetU16(Assets.kDungeonRoomDefaultOffs_idx, dung_layout_and_starting_quadrant >> 2));
            dung_load_ptr_offs = (ushort)(old_offs + 1);
            RoomDraw_DrawAllObjects(0);
            dung_load_ptr_offs += 2;
            Array.Copy(kDungeon_DrawObjectOffsets_BG2, 0, g_ram, 0xBF, 33);
            RoomDraw_DrawAllObjects(0);
            dung_load_ptr_offs += 2;
            Array.Copy(kDungeon_DrawObjectOffsets_BG1, 0, g_ram, 0xBF, 33);
            RoomDraw_DrawAllObjects(0);
            aux_tile_theme_index = (byte)tileset;
            Dungeon_LoadCustomTileAttr();
            dung_draw_width_indicator = 0;
            dung_draw_height_indicator = 0;
            Dungeon_LoadBasicAttribute_full(0x1000);
            var main = new ushort[4096];
            var upper = new ushort[4096];
            for (int i = 0; i < 4096; i++)
            {
                main[i] = BitConverter.ToUInt16(g_ram, dung_bg2_offset + i * 2);
                upper[i] = BitConverter.ToUInt16(g_ram, dung_bg1_offset + i * 2);
            }
            var attr = new byte[4096];
            Array.Copy(g_ram, dung_bg2_attr_table_offset, attr, 0, 4096);
            return (main, upper, attr);
        }
        finally
        {
            Assets.g_asset_ptrs[Assets.kDungeonRoom_idx] = ptr;
            Assets.g_asset_offsets[Assets.kDungeonRoom_idx] = ofs;
            Array.Copy(ram, g_ram, ram.Length);
        }
    }

    /// <summary>
    /// Draw objects from kDungeonRoomDefault data (separate asset from room data).
    /// </summary>
    public static void RoomDraw_DrawAllObjects_Default(int level_data_off)
    {
        byte[] ld = Assets.g_asset_ptrs[Assets.kDungeonRoomDefault_idx];
        int ldBase = Assets.g_asset_offsets[Assets.kDungeonRoomDefault_idx];
        for (;;)
        {
            dung_draw_width_indicator = dung_draw_height_indicator = 0;
            ushort d = BitConverter.ToUInt16(ld, ldBase + level_data_off + dung_load_ptr_offs);
            if (d == 0xffff) return;
            if (d == 0xfff0) break;
            RoomData_DrawObject_Default(d, level_data_off);
        }
        for (;;)
        {
            dung_load_ptr_offs += 2;
            ushort d = BitConverter.ToUInt16(ld, ldBase + level_data_off + dung_load_ptr_offs);
            if (d == 0xffff) return;
            RoomData_DrawObject_Door(d);
        }
    }

    public static void RoomData_DrawObject_Default(ushort r0, int level_data_off)
    {
        byte[] ld = Assets.g_asset_ptrs[Assets.kDungeonRoomDefault_idx];
        int ldBase = Assets.g_asset_offsets[Assets.kDungeonRoomDefault_idx];
        ushort offs = dung_load_ptr_offs;
        byte idx = ld[ldBase + level_data_off + offs + 2];
        dung_load_ptr_offs = (ushort)(offs + 3);

        if ((r0 & 0xfc) != 0xfc)
        {
            dung_draw_width_indicator = (ushort)(r0 & 3);
            dung_draw_height_indicator = (ushort)((r0 >> 8) & 3);
            byte x = (byte)((byte)r0 >> 2);
            byte y = (byte)(r0 >> 10);
            ushort dst = (ushort)(y * 64 + x);
            if (idx < 0xf8)
            {
                LoadType1ObjectSubtype1(idx, dst);
            }
            else
            {
                idx = (byte)(((idx & 7) << 4) | (((r0 >> 8) & 3) << 2) | (r0 & 3));
                LoadType1ObjectSubtype3(idx, dst);
            }
        }
        else
        {
            byte x = (byte)(((r0 & 3) << 4) | ((r0 >> 12) & 0xf));
            byte y = (byte)((((r0 >> 8) & 0xf) << 2) | (idx >> 6));
            ushort dst = (ushort)(y * 64 + x);
            LoadType1ObjectSubtype2((byte)(idx & 0x3f), dst);
        }
    }

    public static void DrawObjects_PushableBlock(ushort dsto_x2, ushort slot)
    {
        int x = dung_misc_objs_index >> 1;
        dung_misc_objs_index += 2;
        Set_dung_replacement_tile_state(x, 0);
        Set_dung_object_pos_in_objdata(x, slot);
        Set_dung_object_tilemap_pos(x, dsto_x2);
        int dstIdx = (dsto_x2 >> 1) & 0x1fff;
        Set_replacement_tilemap_UL(x, DstRead(dstIdx + XY(0, 0)));
        Set_replacement_tilemap_LL(x, DstRead(dstIdx + XY(0, 1)));
        Set_replacement_tilemap_UR(x, DstRead(dstIdx + XY(1, 0)));
        Set_replacement_tilemap_LR(x, DstRead(dstIdx + XY(1, 1)));
        RoomDraw_Rightwards2x2(0xe52, dstIdx);
    }

    public static void DrawObjects_LightableTorch(ushort dsto_x2, int slot)
    {
        int x = dung_index_of_torches >> 1;
        dung_index_of_torches += 2;
        Set_dung_object_tilemap_pos(x, dsto_x2);
        Set_dung_object_pos_in_objdata(x, (ushort)slot);
        ushort src_img = 0xec2;
        int dstIdx = (dsto_x2 >> 1) & 0x1fff;
        if ((dsto_x2 & 0x8000) != 0)
        {
            src_img = 0xeca;
            if (dung_num_lit_torches < 3)
                dung_num_lit_torches++;
        }
        RoomDraw_Rightwards2x2(src_img, dstIdx);
    }

    public static void Dungeon_LoadHeader()
    {
        dung_flag_statechange_waterpuzzle = 0;
        dung_flag_somaria_block_switch = 0;
        dung_flag_movable_block_was_pushed = 0;

        short[] kAdjustment = { 256, -256 };

        if (submodule_index == 0)
        {
            dung_loade_bgoffs_h_copy = (ushort)(BG2HOFS_copy2 & ~0x1FF);
            dung_loade_bgoffs_v_copy = (ushort)(BG2VOFS_copy2 & ~0x1FF);
        }
        else if (submodule_index == 21 || (submodule_index < 18 && submodule_index >= 6))
        {
            dung_loade_bgoffs_h_copy = (ushort)((BG2HOFS_copy2 + 0x20) & ~0x1FF);
            dung_loade_bgoffs_v_copy = (ushort)((BG2VOFS_copy2 + 0x20) & ~0x1FF);
        }
        else
        {
            if (((link_direction & 0xf) >> 1) < 2)
            {
                dung_loade_bgoffs_h_copy = (ushort)((BG2HOFS_copy2 + kAdjustment[(link_direction & 0xf) >> 1]) & ~0x1FF);
                dung_loade_bgoffs_v_copy = (ushort)((BG2VOFS_copy2 + 0x20) & ~0x1FF);
            }
            else
            {
                dung_loade_bgoffs_h_copy = (ushort)((BG2HOFS_copy2 + 0x20) & ~0x1FF);
                dung_loade_bgoffs_v_copy = (ushort)((BG2VOFS_copy2 + kAdjustment[(link_direction & 0xf) >> 3]) & ~0x1FF);
            }
        }

        // Read room header from asset
        int hdrIdx = dungeon_room_index;
        int hdrOff = RoomStore.Header(hdrIdx);   // port: kDungeonRoomHeadersOffs, or a mod's room
        byte h0 = Assets.GetAssetU8(Assets.kDungeonRoomHeaders_idx, hdrOff + 0);
        byte h1 = Assets.GetAssetU8(Assets.kDungeonRoomHeaders_idx, hdrOff + 1);
        byte h2 = Assets.GetAssetU8(Assets.kDungeonRoomHeaders_idx, hdrOff + 2);
        byte h3 = Assets.GetAssetU8(Assets.kDungeonRoomHeaders_idx, hdrOff + 3);
        byte h4 = Assets.GetAssetU8(Assets.kDungeonRoomHeaders_idx, hdrOff + 4);
        byte h5 = Assets.GetAssetU8(Assets.kDungeonRoomHeaders_idx, hdrOff + 5);
        byte h6 = Assets.GetAssetU8(Assets.kDungeonRoomHeaders_idx, hdrOff + 6);
        byte h7 = Assets.GetAssetU8(Assets.kDungeonRoomHeaders_idx, hdrOff + 7);
        byte h8 = Assets.GetAssetU8(Assets.kDungeonRoomHeaders_idx, hdrOff + 8);

        dung_bg2_properties_backup = dung_hdr_bg2_properties;
        dung_hdr_bg2_properties = (byte)(h0 >> 5);
        dung_hdr_collision = (byte)((h0 >> 2) & 7);
        dung_want_lights_out_copy = dung_want_lights_out;
        dung_want_lights_out = (byte)(GameHost.World.DarkRoomsLit ? 0 : h0 & 1);   // port: a mod's light in the dark rooms
        var dpi = kDungPalinfos[h1];
        palette_main_indoors = dpi.pal0;
        palette_sp0l = dpi.pal1;
        palette_sp5l = dpi.pal2;
        palette_sp6l = dpi.pal3;
        if (GameHost.Enemies.PalettesFrom(hdrIdx) is int sp and >= 0 && sp < kDungPalinfos.Length)
        {   // port: a mod's room whose sprites take another palette's colors (a boss moved: its own room's)
            palette_sp0l = kDungPalinfos[sp].pal1;
            palette_sp5l = kDungPalinfos[sp].pal2;
            palette_sp6l = kDungPalinfos[sp].pal3;
        }
        aux_tile_theme_index = h2;
        sprite_graphics_index = (byte)(h3 + 0x40);
        dung_hdr_collision_2 = h4;
        Set_dung_hdr_tag(0, h5);
        Set_dung_hdr_tag(1, h6);
        dung_hdr_hole_teleporter_plane = (byte)(h7 & 3);
        Set_dung_hdr_staircase_plane(0, (byte)((h7 >> 2) & 3));
        Set_dung_hdr_staircase_plane(1, (byte)((h7 >> 4) & 3));
        Set_dung_hdr_staircase_plane(2, (byte)((h7 >> 6) & 3));
        Set_dung_hdr_staircase_plane(3, (byte)(h8 & 3));
        Set_dung_hdr_travel_destinations(0, Assets.GetAssetU8(Assets.kDungeonRoomHeaders_idx, hdrOff + 9));
        Set_dung_hdr_travel_destinations(1, Assets.GetAssetU8(Assets.kDungeonRoomHeaders_idx, hdrOff + 10));
        Set_dung_hdr_travel_destinations(2, Assets.GetAssetU8(Assets.kDungeonRoomHeaders_idx, hdrOff + 11));
        Set_dung_hdr_travel_destinations(3, Assets.GetAssetU8(Assets.kDungeonRoomHeaders_idx, hdrOff + 12));
        Set_dung_hdr_travel_destinations(4, Assets.GetAssetU8(Assets.kDungeonRoomHeaders_idx, hdrOff + 13));
        RoomStore.LoadTravel(dungeon_room_index);   // port: a mod's room may lead to any room id
        dung_flag_trapdoors_down = 1;
        dung_overlay_to_load = 0;
        dung_index_x3 = (ushort)(dungeon_room_index * 3);

        ushort x = Get_save_dung_info(dungeon_room_index);
        dung_door_opened = (ushort)(x & 0xf000);
        dung_door_opened_incl_adjacent = (ushort)(dung_door_opened | 0xf00);
        DoorSlots.Clear();
        if (RoomStore.AllDoors(dungeon_room_index))   // port: a mod's room keeps all its doors' state, none starts open
        {
            ulong ext = RoomStore.GetExtDoors(dungeon_room_index);
            dung_door_opened_incl_adjacent = dung_door_opened = (ushort)(dung_door_opened | (ushort)ext);
            DoorSlots.HiIncl = DoorSlots.HiOpened = ext & ~0xffffUL;
            System.Array.Fill(DoorSlots.Twin, -1);   // the other faces' slots: after the room's doors
            DoorSlots.NextTwin = 0;
            while (DoorSlots.NextTwin < DoorSlots.Max && GetRoomDoorInfo(dungeon_room_index, DoorSlots.NextTwin) != 0xffff) DoorSlots.NextTwin++;
        }
        dung_savegame_state_bits = (ushort)((x & 0xff0) << 4);
        dung_quadrants_visited = (byte)(x & 0xf);

        int di = 0;
        for (; GetRoomDoorInfo(dungeon_room_index, di) != 0xffff; di++)
            Set_dung_door_tilemap_address(di, GetRoomDoorInfo(dungeon_room_index, di));
        Set_dung_door_tilemap_address(di, 0);

        if (!RoomStore.IsGameRoom(dungeon_room_index))
        {
            // Port: a mod's room; its neighbours are in its bank (moving between rooms keeps the high byte).
            int r = dungeon_room_index, bank = r & 0xff00;
            if ((r & 0xf) != 0) Dungeon_CheckAdjacentRoomsForOpenDoors(18, r - 1);
            if ((r & 0xf) != 0xf) Dungeon_CheckAdjacentRoomsForOpenDoors(12, r + 1);
            if ((r & 0xf0) != 0) Dungeon_CheckAdjacentRoomsForOpenDoors(6, bank | (r - 16) & 0xff);
            if ((r & 0xf0) != 0xf0) Dungeon_CheckAdjacentRoomsForOpenDoors(0, bank | (r + 16) & 0xff);
            return;
        }
        if (((dungeon_room_index - 1) & 0xf) != 0xf)
            Dungeon_CheckAdjacentRoomsForOpenDoors(18, dungeon_room_index - 1);
        if (((dungeon_room_index + 1) & 0xf) != 0)
            Dungeon_CheckAdjacentRoomsForOpenDoors(12, dungeon_room_index + 1);
        if (dungeon_room_index - 16 >= 0)
            Dungeon_CheckAdjacentRoomsForOpenDoors(6, dungeon_room_index - 16);
        if (dungeon_room_index + 16 < 0x140)
            Dungeon_CheckAdjacentRoomsForOpenDoors(0, dungeon_room_index + 16);
    }

    private static readonly ushort[] kAdjacentDoorLookup = {
        0x00, 0x10, 0x20, 0x30, 0x40, 0x50,
        0x61, 0x71, 0x81, 0x91, 0xa1, 0xb1,
        0x02, 0x12, 0x22, 0x32, 0x42, 0x52,
        0x63, 0x73, 0x83, 0x93, 0xa3, 0xb3,
    };
    private static readonly ushort[] kAdjacentDoorLookup2 = {
        0x61, 0x71, 0x81, 0x91, 0xa1, 0xb1,
        0x0, 0x10, 0x20, 0x30, 0x40, 0x50,
        0x63, 0x73, 0x83, 0x93, 0xa3, 0xb3,
        0x02, 0x12, 0x22, 0x32, 0x42, 0x52,
    };

    // RAM variables defined locally in dungeon.c
    private static ushort adjacent_doors_flags { get => BitConverter.ToUInt16(g_ram, 0x1100); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1100); }
    private static readonly RamUshortArray adjacent_doors = new RamUshortArray(g_ram, 0x1110);

    // C: const uint16 *GetRoomDoorInfo(int room) { return (uint16 *)(kDungeonRoom + kDungeonRoomDoorOffs[room]); }
    private static ushort GetRoomDoorInfo(int room, int i)
    {
        int ofs = Assets.GetAssetOffset(Assets.kDungeonRoom_idx) + RoomStore.Doors(room) + i * 2;   // port: or a mod's room
        return BitConverter.ToUInt16(Assets.GetAssetPtr(Assets.kDungeonRoom_idx), ofs);
    }

    public static void Dungeon_CheckAdjacentRoomsForOpenDoors(int idx, int room)
    {
        Dungeon_LoadAdjacentRoomDoors(room);
        // port: a mod's room's slots, all of them (the game: 8)
        int slots = RoomStore.AllDoors(room) ? DoorSlots.Max : 8;
        int here = RoomStore.AllDoors(dungeon_room_index) ? DoorSlots.NextTwin : 8;
        for (int i = 0; i < slots; i++)
        {
            ushort a = GetAdjacentDoor(i);
            if (a == 0xffff) break;
            a = (ushort)(a & 0xff);
            int j = idx;
            bool found = false;
            for (int k = 0; k < 6; k++)
            {
                if (a == kAdjacentDoorLookup[j])
                {
                    found = true;
                    break;
                }
                j++;
            }
            if (!found) continue;

            byte rev = (byte)kAdjacentDoorLookup2[j];
            for (int jj = 0; jj < here; jj++)
            {
                if ((byte)Get_dung_door_tilemap_address(jj) == rev)
                {
                    byte dk = (byte)(Get_dung_door_tilemap_address(jj) >> 8);
                    if (dk == 0x30) break;
                    if (dk == 0x44 || dk == 0x18)
                    {
                        if (room != dungeon_room_index_prev) break;
                        dung_flag_trapdoors_down = 0;
                    }
                    else
                    {
                        if (!AdjacentOpen(i)) break;
                    }
                    SetDoorIncl(DoorBit(jj, jj));
                    break;
                }
            }
        }
    }

    private static void Dungeon_LoadAdjacentRoomDoors(int room)
    {  // 81b7ef
        adjacent_doors_flags = (ushort)((Get_save_dung_info((ushort)room) & 0xf000) | 0xf00);
        DoorSlots.HiAdjacent = 0;
        if (RoomStore.AllDoors(room))   // port: a mod's room's doors, all its slots, none counted open
        {
            ulong ext = RoomStore.GetExtDoors(room);
            adjacent_doors_flags = (ushort)((Get_save_dung_info((ushort)room) & 0xf000) | (ushort)ext);
            DoorSlots.HiAdjacent = ext & ~0xffffUL;
        }
        for (int i = 0; ; i++)
        {
            ushort a = GetRoomDoorInfo(room, i);
            SetAdjacentDoor(i, a);
            if (a == 0xffff || i >= DoorSlots.Max)
                break;
            if ((a & 0xff00) == 0x4000 || (a & 0xff00) < 0x200)
                SetAdjacentOpen(i);
        }
    }

    public static void Dungeon_LoadAndDrawRoom()
    {  // 82c57b
        byte bak = HDMAEN_copy;
        HDMAEN_copy = 0;
        Dungeon_LoadRoom();
        overworld_screen_transition = 0;
        overworld_map_state = 0;
        for (dung_cur_quadrant_upload = 0; dung_cur_quadrant_upload != 16; )
        {
            TileMapPrep_NotWaterOnTag();
            Nmi.NMI_UploadTilemap();
            Dungeon_PrepareNextRoomQuadrantUpload();
            Nmi.NMI_UploadTilemap();
        }
        HDMAEN_copy = bak;
        nmi_subroutine_index = 0;
        overworld_map_state = 0;
        subsubmodule_index = 0;
    }

    public static void Dungeon_LoadEntrance()
    {
        player_is_indoors = 1;

        if (death_var5 != 0)
        {
            death_var5 = 0;
        }
        else
        {
            overworld_area_index_exit = overworld_area_index;
            TM_copy_exit = (ushort)(TM_copy | (TS_copy << 8));
            BG2VOFS_copy2_exit = BG2VOFS_copy2;
            BG2HOFS_copy2_exit = BG2HOFS_copy2;
            link_y_coord_exit = link_y_coord;
            link_x_coord_exit = link_x_coord;
            camera_y_coord_scroll_low_exit = camera_y_coord_scroll_low;
            camera_x_coord_scroll_low_exit = camera_x_coord_scroll_low;
            overworld_screen_index_exit = overworld_screen_index;
            map16_load_src_off_exit = map16_load_src_off;
            overworld_screen_index = 0;
            overlay_index = 0;
            // ow_scroll_vars0_exit = ow_scroll_vars0 (8 bytes: 0x600 -> 0xC154)
            Array.Copy(g_ram, 0x600, g_ram, 0xC154, 8);
            up_down_scroll_target_exit = up_down_scroll_target;
            up_down_scroll_target_end_exit = up_down_scroll_target_end;
            left_right_scroll_target_exit = left_right_scroll_target;
            left_right_scroll_target_end_exit = left_right_scroll_target_end;
            overworld_unk1_exit = overworld_unk1;
            overworld_unk1_neg_exit = overworld_unk1_neg;
            overworld_unk3_exit = overworld_unk3;
            overworld_unk3_neg_exit = overworld_unk3_neg;
            byte_7EC164 = byte_7E0AA0;
            main_tile_theme_index_exit = main_tile_theme_index;
            aux_tile_theme_index_exit = aux_tile_theme_index;
            sprite_graphics_index_exit = sprite_graphics_index;
        }
        bg1_y_offset = 0;
        bg1_x_offset = 0;
        // WORD(death_var5) = 0
        g_ram[0x10A] = 0;
        g_ram[0x10B] = 0;
        if (BitConverter.ToUInt16(g_ram, 0xF3CC) == 4 || BitConverter.ToUInt16(g_ram, 0x4AA) != 0)
        {
            GameHost.Doors.OnStartingPointLoading(which_starting_point);   // port: a mod's cache of the way out (z3randomizer's AllowStartFromSingleEntranceCave)
            int i = which_starting_point;
            if (GameHost.Story.FirstStartingPoint >= 0 && i == 0 && sram_progress_indicator == 0)
                i = GameHost.Story.FirstStartingPoint;   // port: a mod's adventure starts elsewhere than Link's bed
            // WORD(which_entrance) = kStartingPoint_entrance[i]
            ushort entrance = Assets.GetAssetU8(Assets.kStartingPoint_entrance_idx, i);
            if (i == 2 && GameFaults.Corrected(GameFaults.CellMirrorsToSanctuary))
                entrance = 4;   // port: out of the cell by the mirror: the castle's door (mods)
            g_ram[0x10E] = (byte)entrance;
            g_ram[0x10F] = (byte)(entrance >> 8);
            RoomStore.EntranceHi = RoomStore.StartingPointHi(i);   // port: a mod's starting point into an entrance past 255
            dungeon_room_index = dungeon_room_index2 = Assets.GetAssetU16(Assets.kStartingPoint_rooms_idx, i);
            BG1VOFS_copy = BG2VOFS_copy = BG1VOFS_copy2 = BG2VOFS_copy2 = Assets.GetAssetU16(Assets.kStartingPoint_scrollY_idx, i);
            BG1HOFS_copy = BG2HOFS_copy = BG1HOFS_copy2 = BG2HOFS_copy2 = Assets.GetAssetU16(Assets.kStartingPoint_scrollX_idx, i);
            if (BitConverter.ToUInt16(g_ram, 0xF3C5) != 0 || i >= RoomStore.GameStartingPoints || !GameHost.StoryAnswer(GameHost.kStoryIntro, true))   // port: mods' points, or no intro (mods), place Link
            {
                link_y_coord = Assets.GetAssetU16(Assets.kStartingPoint_playerY_idx, i);
                link_x_coord = Assets.GetAssetU16(Assets.kStartingPoint_playerX_idx, i);
            }
            camera_y_coord_scroll_low = Assets.GetAssetU16(Assets.kStartingPoint_cameraY_idx, i);
            camera_y_coord_scroll_hi = (ushort)(camera_y_coord_scroll_low + 2);
            camera_x_coord_scroll_low = Assets.GetAssetU16(Assets.kStartingPoint_cameraX_idx, i);
            camera_x_coord_scroll_hi = (ushort)(camera_x_coord_scroll_low + 2);
            tilemap_location_calc_mask = 0x1f8;
            ow_entrance_value = Assets.GetAssetU16(Assets.kStartingPoint_doorSettings_idx, i);
            up_down_scroll_target = 0;
            up_down_scroll_target_end = 0x110;
            left_right_scroll_target = 0;
            left_right_scroll_target_end = 0x100;

            room_bounds_y = new RoomBounds {
                a0 = (ushort)(Assets.GetAssetU8(Assets.kStartingPoint_relativeCoords_idx, i * 8 + 0) << 8),
                b0 = (ushort)(Assets.GetAssetU8(Assets.kStartingPoint_relativeCoords_idx, i * 8 + 1) << 8),
                a1 = (ushort)((Assets.GetAssetU8(Assets.kStartingPoint_relativeCoords_idx, i * 8 + 2) << 8) | 0x10),
                b1 = (ushort)((Assets.GetAssetU8(Assets.kStartingPoint_relativeCoords_idx, i * 8 + 3) << 8) | 0x10),
            };
            room_bounds_x = new RoomBounds {
                a0 = (ushort)(Assets.GetAssetU8(Assets.kStartingPoint_relativeCoords_idx, i * 8 + 4) << 8),
                b0 = (ushort)(Assets.GetAssetU8(Assets.kStartingPoint_relativeCoords_idx, i * 8 + 5) << 8),
                a1 = (ushort)(Assets.GetAssetU8(Assets.kStartingPoint_relativeCoords_idx, i * 8 + 6) << 8),
                b1 = (ushort)(Assets.GetAssetU8(Assets.kStartingPoint_relativeCoords_idx, i * 8 + 7) << 8),
            };

            link_direction_facing = 2;
            main_tile_theme_index = Assets.GetAssetU8(Assets.kStartingPoint_blockset_idx, i);
            dung_cur_floor = Assets.GetAssetU8(Assets.kStartingPoint_floor_idx, i);
            g_ram[0x40C] = Assets.GetAssetU8(Assets.kStartingPoint_palace_idx, i); // BYTE(cur_palace_index_x2)
            is_standing_in_doorway = 0;
            byte sb = Assets.GetAssetU8(Assets.kStartingPoint_startingBg_idx, i);
            link_is_on_lower_level = (byte)(sb >> 4);
            link_is_on_lower_level_mirror = (byte)(sb & 0xf);
            byte q1 = Assets.GetAssetU8(Assets.kStartingPoint_quadrant1_idx, i);
            quadrant_fullsize_x = (byte)(q1 >> 4);
            quadrant_fullsize_y = (byte)(q1 & 0xf);
            byte q2 = Assets.GetAssetU8(Assets.kStartingPoint_quadrant2_idx, i);
            link_quadrant_x = (byte)(q2 >> 4);
            link_quadrant_y = (byte)(q2 & 0xf);

            queued_music_control = Assets.GetAssetU8(Assets.kStartingPoint_musicTrack_idx, i);
            if (i == 0 && sram_progress_indicator == 0)
                queued_music_control = 0xff;
            death_var4 = 0;
        }
        else
        {
            int i = RoomStore.Entrance;   // port: entrance ids past 255 (mods)
            dungeon_room_index = dungeon_room_index2 = Assets.GetAssetU16(Assets.kEntranceData_rooms_idx, i);
            BG1VOFS_copy = BG2VOFS_copy = BG1VOFS_copy2 = BG2VOFS_copy2 = Assets.GetAssetU16(Assets.kEntranceData_scrollY_idx, i);
            BG1HOFS_copy = BG2HOFS_copy = BG1HOFS_copy2 = BG2HOFS_copy2 = Assets.GetAssetU16(Assets.kEntranceData_scrollX_idx, i);
            if (BitConverter.ToUInt16(g_ram, 0xF3C5) != 0 || !GameHost.StoryAnswer(GameHost.kStoryIntro, true))   // port: no intro (mods, the editor's games): Link at the door's place
            {
                link_y_coord = Assets.GetAssetU16(Assets.kEntranceData_playerY_idx, i);
                link_x_coord = Assets.GetAssetU16(Assets.kEntranceData_playerX_idx, i);
            }
            camera_y_coord_scroll_low = Assets.GetAssetU16(Assets.kEntranceData_cameraY_idx, i);
            camera_y_coord_scroll_hi = (ushort)(camera_y_coord_scroll_low + 2);
            camera_x_coord_scroll_low = Assets.GetAssetU16(Assets.kEntranceData_cameraX_idx, i);
            camera_x_coord_scroll_hi = (ushort)(camera_x_coord_scroll_low + 2);
            tilemap_location_calc_mask = 0x1f8;
            ow_entrance_value = Assets.GetAssetU16(Assets.kEntranceData_doorSettings_idx, i);
            big_rock_starting_address = 0;
            if (GameHost.Doors.DoorFrameOnArrival() is (int normal, int fancy))
            {
                ow_entrance_value = (ushort)normal;   // port: the door Link came in by (z3randomizer's CacheDoorFrameData)
                big_rock_starting_address = (ushort)fancy;
            }
            up_down_scroll_target = 0;
            up_down_scroll_target_end = 0x110;
            left_right_scroll_target = 0;
            left_right_scroll_target_end = 0x100;

            room_bounds_y = new RoomBounds {
                a0 = (ushort)(Assets.GetAssetU8(Assets.kEntranceData_relativeCoords_idx, i * 8 + 0) << 8),
                b0 = (ushort)(Assets.GetAssetU8(Assets.kEntranceData_relativeCoords_idx, i * 8 + 1) << 8),
                a1 = (ushort)((Assets.GetAssetU8(Assets.kEntranceData_relativeCoords_idx, i * 8 + 2) << 8) | 0x10),
                b1 = (ushort)((Assets.GetAssetU8(Assets.kEntranceData_relativeCoords_idx, i * 8 + 3) << 8) | 0x10),
            };
            room_bounds_x = new RoomBounds {
                a0 = (ushort)(Assets.GetAssetU8(Assets.kEntranceData_relativeCoords_idx, i * 8 + 4) << 8),
                b0 = (ushort)(Assets.GetAssetU8(Assets.kEntranceData_relativeCoords_idx, i * 8 + 5) << 8),
                a1 = (ushort)(Assets.GetAssetU8(Assets.kEntranceData_relativeCoords_idx, i * 8 + 6) << 8),
                b1 = (ushort)(Assets.GetAssetU8(Assets.kEntranceData_relativeCoords_idx, i * 8 + 7) << 8),
            };

            link_direction_facing = (byte)((i == 0 || i == 0x43) ? 2 : 0);
            main_tile_theme_index = Assets.GetAssetU8(Assets.kEntranceData_blockset_idx, i);
            queued_music_control = Audio.ZeldaGetEntranceMusicTrack(i);
            if (queued_music_control == 3 && !GameHost.StoryAnswer(GameHost.kStoryRain, GameHost.Story.WorldStep() < 2))
                queued_music_control = 18;

            dung_cur_floor = Assets.GetAssetU8(Assets.kEntranceData_floor_idx, i);
            g_ram[0x40C] = Assets.GetAssetU8(Assets.kEntranceData_palace_idx, i); // BYTE(cur_palace_index_x2)
            is_standing_in_doorway = Assets.GetAssetU8(Assets.kEntranceData_doorwayOrientation_idx, i);
            byte esb = Assets.GetAssetU8(Assets.kEntranceData_startingBg_idx, i);
            link_is_on_lower_level = (byte)(esb >> 4);
            link_is_on_lower_level_mirror = (byte)(esb & 0xf);
            byte eq1 = Assets.GetAssetU8(Assets.kEntranceData_quadrant1_idx, i);
            quadrant_fullsize_x = (byte)(eq1 >> 4);
            quadrant_fullsize_y = (byte)(eq1 & 0xf);
            byte eq2 = Assets.GetAssetU8(Assets.kEntranceData_quadrant2_idx, i);
            link_quadrant_x = (byte)(eq2 >> 4);
            link_quadrant_y = (byte)(eq2 & 0xf);

            if (dungeon_room_index >= 0x100 && RoomStore.IsGameRoom(dungeon_room_index))   // port: a mod's room keeps its entrance's floor
                dung_cur_floor = 0;
        }
        player_oam_x_offset = player_oam_y_offset = 0x80;
        link_direction_mask_a = link_direction_mask_b = 0xf;
        g_ram[0x24] = 0xff; // BYTE(link_z_coord)
        link_actual_vel_z = 0xff;

        RoomStore.ResetObjects();   // port: the mods' rooms' blocks and torches
        // memcpy movable_block_datas from kMovableBlockDataInit
        {
            var src = Assets.g_asset_ptrs[Assets.kMovableBlockDataInit_idx];
            int srcOff = Assets.g_asset_offsets[Assets.kMovableBlockDataInit_idx];
            int srcSize = (int)Assets.g_asset_sizes[Assets.kMovableBlockDataInit_idx];
            Array.Copy(src, srcOff, g_ram, 0xF940, srcSize);
        }
        // memcpy &movable_block_datas[99] from kTorchDataInit (116 bytes, junk)
        {
            var src = Assets.g_asset_ptrs[Assets.kTorchDataInit_idx];
            int srcOff = Assets.g_asset_offsets[Assets.kTorchDataInit_idx];
            Array.Copy(src, srcOff, g_ram, 0xF940 + 99 * 4, 116);
        }
        // memcpy dung_torch_data from kTorchDataInit
        {
            var src = Assets.g_asset_ptrs[Assets.kTorchDataInit_idx];
            int srcOff = Assets.g_asset_offsets[Assets.kTorchDataInit_idx];
            int srcSize = (int)Assets.g_asset_sizes[Assets.kTorchDataInit_idx];
            Array.Copy(src, srcOff, g_ram, dung_torch_data_offset, srcSize);
        }
        // memcpy &dung_torch_data[144] from kTorchDataJunk
        {
            var src = Assets.g_asset_ptrs[Assets.kTorchDataJunk_idx];
            int srcOff = Assets.g_asset_offsets[Assets.kTorchDataJunk_idx];
            int srcSize = (int)Assets.g_asset_sizes[Assets.kTorchDataJunk_idx];
            Array.Copy(src, srcOff, g_ram, dung_torch_data_offset + 144 * 2, srcSize);
        }

        // memset memorized_tile_addr 0x100 bytes
        Array.Clear(g_ram, memorized_tile_addr_offset, 0x100);
        // memset pots_revealed_in_room 0x280 bytes
        Array.Clear(g_ram, pots_revealed_in_room_offset, 0x280);
        RoomStore.ClearExtPots();   // port: mods' rooms past the game's 0x140
        orange_blue_barrier_state = 0;
        byte_7E04BC = 0;
    }

    public static void RoomDraw_DrawAllObjects(int level_data_off)
    {
        byte[] ld = Assets.g_asset_ptrs[Assets.kDungeonRoom_idx];
        int ldBase = Assets.g_asset_offsets[Assets.kDungeonRoom_idx];
        for (;;)
        {
            dung_draw_width_indicator = dung_draw_height_indicator = 0;
            ushort d = BitConverter.ToUInt16(ld, ldBase + level_data_off + dung_load_ptr_offs);
            if (d == 0xffff) return;
            if (d == 0xfff0) break;
            RoomData_DrawObject(d, level_data_off);
        }
        for (;;)
        {
            dung_load_ptr_offs += 2;
            ushort d = BitConverter.ToUInt16(ld, ldBase + level_data_off + dung_load_ptr_offs);
            if (d == 0xffff) return;
            RoomData_DrawObject_Door(d);
        }
    }

    public static void RoomData_DrawObject_Door(ushort a)
    {
        byte door_type = (byte)(a >> 8);
        int position = (a >> 4) & 0xf;
        switch (a & 3)
        {
            case 0: RoomDraw_Door_North(door_type, position); break;
            case 1: RoomDraw_Door_South(door_type, position); break;
            case 2: RoomDraw_Door_West(door_type, position); break;
            case 3: RoomDraw_Door_East(door_type, position); break;
        }
    }

    public static void RoomData_DrawObject(ushort r0, int level_data_off)
    {
        byte[] ld = Assets.g_asset_ptrs[Assets.kDungeonRoom_idx];
        int ldBase = Assets.g_asset_offsets[Assets.kDungeonRoom_idx];
        ushort offs = dung_load_ptr_offs;
        byte idx = ld[ldBase + level_data_off + offs + 2];
        dung_load_ptr_offs = (ushort)(offs + 3);

        if ((r0 & 0xfc) != 0xfc)
        {
            dung_draw_width_indicator = (ushort)(r0 & 3);
            dung_draw_height_indicator = (ushort)((r0 >> 8) & 3);
            byte x = (byte)((byte)r0 >> 2);
            byte y = (byte)(r0 >> 10);
            ushort dst = (ushort)(y * 64 + x);
            if (idx < 0xf8)
            {
                LoadType1ObjectSubtype1(idx, dst);
            }
            else
            {
                idx = (byte)(((idx & 7) << 4) | (((r0 >> 8) & 3) << 2) | (r0 & 3));
                LoadType1ObjectSubtype3(idx, dst);
            }
        }
        else
        {
            byte x = (byte)(((r0 & 3) << 4) | ((r0 >> 12) & 0xf));
            byte y = (byte)((((r0 >> 8) & 0xf) << 2) | (idx >> 6));
            ushort dst = (ushort)(y * 64 + x);
            LoadType1ObjectSubtype2((byte)(idx & 0x3f), dst);
        }
    }

    private static void LoadType1ObjectSubtype1(byte idx, ushort dsto)
    {
        ushort param1 = kObjectSubtype1Params[idx];
        ushort src = param1;
        int dst = dsto;
        int n;

        switch (idx)
        {
            case 0x00:  // Ceiling [L-R]
            case 0xb8: case 0xb9:  // Blue Switch Block [L-R]
                RoomDraw_GetObjectSize_1to15or32();
                do { RoomDraw_Rightwards2x2(src, dst); dst += XY(2, 0); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x01: case 0x02:  // [N]Wall Horz: [L-R]
            case 0xb6: case 0xb7:  // [N]Wall Decor: 1/2 [L-R]
                RoomDraw_GetObjectSize_1to15or26();
                do { RoomDraw_Object_Nx4(2, src, dst); dst += XY(2, 0); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x03: case 0x04:  // [N]Wall Horz: (LOW) [L-R]
                RoomDraw_GetObjectSize_1to16();
                do
                {
                    Set_dung_bg1(dsto + XY(0, 0), SrcPtrRead(src, 0)); Set_dung_bg2(dsto + XY(0, 0), SrcPtrRead(src, 0));
                    Set_dung_bg1(dsto + XY(0, 1), SrcPtrRead(src, 1)); Set_dung_bg2(dsto + XY(0, 1), SrcPtrRead(src, 1));
                    Set_dung_bg1(dsto + XY(0, 2), SrcPtrRead(src, 2)); Set_dung_bg2(dsto + XY(0, 2), SrcPtrRead(src, 2));
                    Set_dung_bg1(dsto + XY(0, 3), SrcPtrRead(src, 3)); Set_dung_bg2(dsto + XY(0, 3), SrcPtrRead(src, 3));
                    Set_dung_bg1(dsto + XY(1, 0), SrcPtrRead(src, 4)); Set_dung_bg2(dsto + XY(1, 0), SrcPtrRead(src, 4));
                    Set_dung_bg1(dsto + XY(1, 1), SrcPtrRead(src, 5)); Set_dung_bg2(dsto + XY(1, 1), SrcPtrRead(src, 5));
                    Set_dung_bg1(dsto + XY(1, 2), SrcPtrRead(src, 6)); Set_dung_bg2(dsto + XY(1, 2), SrcPtrRead(src, 6));
                    Set_dung_bg1(dsto + XY(1, 3), SrcPtrRead(src, 7)); Set_dung_bg2(dsto + XY(1, 3), SrcPtrRead(src, 7));
                    dsto += (ushort)XY(2, 0);
                } while (--dung_draw_width_indicator != 0);
                break;

            case 0x05: case 0x06:  // [N]Wall Column [L-R]
                RoomDraw_GetObjectSize_1to16();
                do { RoomDraw_Object_Nx4(2, src, dst); dst += XY(6, 0); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x07: case 0x08: case 0x53:  // [N]Wall Pit [L-R]
                RoomDraw_GetObjectSize_1to16();
                do { RoomDraw_Rightwards2x2(src, dst); dst += XY(2, 0); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x09: case 0x0c: case 0x0d: case 0x10: case 0x11: case 0x14:  // / Wall diag (HIGH) [NW]
                Object_SizeAtoAplus15(6);
                do { RoomDraw_DrawObject2x2and1(src, dst); dst += XY(1, -1); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x0a: case 0x0b: case 0x0e: case 0x0f: case 0x12: case 0x13:  // \ Wall diag (HIGH) [SW]
                Object_SizeAtoAplus15(6);
                do { RoomDraw_DrawObject2x2and1(src, dst); dst += XY(1, 1); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x15: case 0x18: case 0x19: case 0x1C: case 0x1D: case 0x20:  // / Wall (LOW) [NW]
                Object_SizeAtoAplus15(6);
                do
                {
                    Set_dung_bg1(dsto + XY(0, 0), SrcPtrRead(src, 0)); Set_dung_bg2(dsto + XY(0, 0), SrcPtrRead(src, 0));
                    Set_dung_bg1(dsto + XY(0, 1), SrcPtrRead(src, 1)); Set_dung_bg2(dsto + XY(0, 1), SrcPtrRead(src, 1));
                    Set_dung_bg1(dsto + XY(0, 2), SrcPtrRead(src, 2)); Set_dung_bg2(dsto + XY(0, 2), SrcPtrRead(src, 2));
                    Set_dung_bg1(dsto + XY(0, 3), SrcPtrRead(src, 3)); Set_dung_bg2(dsto + XY(0, 3), SrcPtrRead(src, 3));
                    Set_dung_bg1(dsto + XY(0, 4), SrcPtrRead(src, 4)); Set_dung_bg2(dsto + XY(0, 4), SrcPtrRead(src, 4));
                    dsto = (ushort)(dsto - 63);  // XY(1,0) - XY(0,2) = 1 - 128 = -127... actually -63 in C ref
                } while (--dung_draw_width_indicator != 0);
                break;

            case 0x16: case 0x17: case 0x1A: case 0x1B: case 0x1E: case 0x1F:  // \ Wall (LOW) [SW]
                Object_SizeAtoAplus15(6);
                do
                {
                    Set_dung_bg1(dsto + XY(0, 0), SrcPtrRead(src, 0)); Set_dung_bg2(dsto + XY(0, 0), SrcPtrRead(src, 0));
                    Set_dung_bg1(dsto + XY(0, 1), SrcPtrRead(src, 1)); Set_dung_bg2(dsto + XY(0, 1), SrcPtrRead(src, 1));
                    Set_dung_bg1(dsto + XY(0, 2), SrcPtrRead(src, 2)); Set_dung_bg2(dsto + XY(0, 2), SrcPtrRead(src, 2));
                    Set_dung_bg1(dsto + XY(0, 3), SrcPtrRead(src, 3)); Set_dung_bg2(dsto + XY(0, 3), SrcPtrRead(src, 3));
                    Set_dung_bg1(dsto + XY(0, 4), SrcPtrRead(src, 4)); Set_dung_bg2(dsto + XY(0, 4), SrcPtrRead(src, 4));
                    dsto = (ushort)(dsto + 65);  // XY(1,1) = 64+1 = 65
                } while (--dung_draw_width_indicator != 0);
                break;

            case 0x21:  // Mini Stairs [L-R]
                dung_draw_width_indicator = (ushort)((dung_draw_width_indicator << 2 | dung_draw_height_indicator) * 2 + 1);
                RoomDraw_1x3_rightwards(2, src, dst); dst += XY(2, 0);
                do { RoomDraw_1x3_rightwards(1, (ushort)(src + 3 * 2), dst); dst += XY(1, 0); } while (--dung_draw_width_indicator != 0);
                RoomDraw_1x3_rightwards(1, (ushort)(src + 6 * 2), dst);
                break;

            case 0x22:  // Horz Rail Thin [L-R]
            {
                Object_SizeAtoAplus15(2);
                if ((DstRead(dst) & 0x3ff) != 0xe2)
                    DstWrite(dst, SrcPtrRead(src, 0));
                n = SrcPtrRead(src, 1);
                do { dst++; DstWrite(dst, (ushort)n); } while (--dung_draw_width_indicator != 0);
                DstWrite(dst + 1, SrcPtrRead(src, 2));
                break;
            }

            case 0x23: case 0x24: case 0x25: case 0x26: case 0x27: case 0x28:
            case 0x29: case 0x2a: case 0x2b: case 0x2c: case 0x2d: case 0x2e:  // Pit [N]Edge [L-R]
            case 0x3f: case 0x40: case 0x41: case 0x42: case 0x43: case 0x44:  // Water Edge [L-R]
            case 0x45: case 0x46: case 0xb3: case 0xb4:
            {
                RoomDraw_GetObjectSize_1to16();
                n = DstRead(dst) & 0x3ff;
                if (n != 0x1db && n != 0x1a6 && n != 0x1dd && n != 0x1fc)
                    DstWrite(dst, SrcPtrRead(src, 0));
                n = SrcPtrRead(src, 1);
                do { dst++; DstWrite(dst, (ushort)n); } while (--dung_draw_width_indicator != 0);
                DstWrite(dst + 1, SrcPtrRead(src, 2));
                break;
            }

            case 0x2f:  // Rail Wall [L-R]
            {
                Object_SizeAtoAplus15(10);
                n = SrcPtrRead(src, 0);
                int srcOff = 1;
                if ((DstRead(dst) & 0x3ff) != 0xe2)
                {
                    DstWrite(dst + XY(0, 0), SrcPtrRead(src, srcOff));
                    DstWrite(dst + XY(1, 0), SrcPtrRead(src, srcOff + 1));
                    DstWrite(dst + XY(1, 1), (ushort)n);
                    DstWrite(dst + XY(0, 1), (ushort)n);
                    dst += 2;
                }
                srcOff += 2;
                do
                {
                    DstWrite(dst + XY(0, 0), SrcPtrRead(src, srcOff));
                    DstWrite(dst + XY(0, 1), (ushort)n);
                    dst++;
                } while (--dung_draw_width_indicator != 0);
                srcOff++;
                DstWrite(dst + XY(0, 0), SrcPtrRead(src, srcOff));
                DstWrite(dst + XY(1, 0), SrcPtrRead(src, srcOff + 1));
                DstWrite(dst + XY(1, 1), (ushort)n);
                DstWrite(dst + XY(0, 1), (ushort)n);
                break;
            }

            case 0x30:  // Rail Wall [L-R] (bottom)
            {
                Object_SizeAtoAplus15(10);
                n = SrcPtrRead(src, 0);
                int srcOff = 1;
                if ((DstRead(dst + XY(0, 1)) & 0x3ff) != 0xe2)
                {
                    DstWrite(dst + XY(0, 0), (ushort)n);
                    DstWrite(dst + XY(1, 0), (ushort)n);
                    DstWrite(dst + XY(0, 1), SrcPtrRead(src, srcOff));
                    DstWrite(dst + XY(1, 1), SrcPtrRead(src, srcOff + 1));
                    dst += 2;
                }
                srcOff += 2;
                do
                {
                    DstWrite(dst + XY(0, 0), (ushort)n);
                    DstWrite(dst + XY(0, 1), SrcPtrRead(src, srcOff));
                    dst++;
                } while (--dung_draw_width_indicator != 0);
                srcOff++;
                DstWrite(dst + XY(0, 0), (ushort)n);
                DstWrite(dst + XY(1, 0), (ushort)n);
                DstWrite(dst + XY(0, 1), SrcPtrRead(src, srcOff));
                DstWrite(dst + XY(1, 1), SrcPtrRead(src, srcOff + 1));
                break;
            }

            case 0x31: case 0x32:  // Unused
            case 0x35: case 0x54: case 0x57: case 0x58: case 0x59: case 0x5A:
                break;

            case 0x33:  // Red Carpet Floor [L-R]
            case 0xb2: case 0xba:  // Floor [L-R]
                RoomDraw_GetObjectSize_1to16();
                do { RoomDraw_4x4(src, dst); dst += XY(4, 0); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x34:  // Red Carpet Floor Trim [L-R]
                Object_SizeAtoAplus15(4);
                n = SrcPtrRead(src, 0);
                do { DstWrite(dst, (ushort)n); dst++; } while (--dung_draw_width_indicator != 0);
                break;

            case 0x36: case 0x37:  // [N]Curtain [L-R]
                RoomDraw_GetObjectSize_1to16();
                do { RoomDraw_4x4(src, dst); dst += XY(6, 0); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x38:  // Statue [L-R]
            {
                // src override: param1 -> 0xe26
                ushort statSrc = (ushort)(param1 - param1 + 0xe26);
                RoomDraw_GetObjectSize_1to16();
                do { RoomDraw_1x3_rightwards(2, statSrc, dst); dst += XY(4, 0); } while (--dung_draw_width_indicator != 0);
                break;
            }

            case 0x39: case 0x3d:  // Column [L-R]
                RoomDraw_GetObjectSize_1to16();
                do { RoomDraw_Object_Nx4(2, src, dst); dst += XY(6, 0); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x3a: case 0x3b:  // [N]Wall Decor: [L-R]
                RoomDraw_GetObjectSize_1to16();
                do { RoomDraw_1x3_rightwards(4, src, dst); dst += XY(8, 0); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x3c:  // Double Chair [L-R]
            {
                RoomDraw_GetObjectSize_1to16();
                do
                {
                    ushort chairSrc = 0x8ca;
                    RoomDraw_Rightwards2x2(chairSrc, dst);
                    RoomDraw_Rightwards2x2((ushort)(chairSrc + 4 * 2), dst + XY(0, 6));
                    dst += 4;
                } while (--dung_draw_width_indicator != 0);
                break;
            }

            case 0x3e: case 0x4b:  // [N]Wall Column [L-R]
                RoomDraw_GetObjectSize_1to16();
                do { RoomDraw_Rightwards2x2(src, dst); dst += XY(14, 0); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x47:  // Waterfall [L-R]
                RoomDraw_GetObjectSize_1to16();
                dung_draw_width_indicator <<= 1;
                RoomDraw_DrawObject2x2and1(src, dst); dst += 1;
                do { RoomDraw_DrawObject2x2and1((ushort)(src + 5 * 2), dst); dst++; } while (--dung_draw_width_indicator != 0);
                RoomDraw_DrawObject2x2and1((ushort)(src + 10 * 2), dst);
                break;

            case 0x48:  // Waterfall variant
                RoomDraw_GetObjectSize_1to16();
                dung_draw_width_indicator <<= 1;
                RoomDraw_1x3_rightwards(1, src, dst); dst += XY(1, 0);
                do
                {
                    DstWrite(dst + XY(0, 0), SrcPtrRead(src, 3));
                    DstWrite(dst + XY(0, 1), SrcPtrRead(src, 4));
                    DstWrite(dst + XY(0, 2), SrcPtrRead(src, 5));
                    dst++;
                } while (--dung_draw_width_indicator != 0);
                RoomDraw_1x3_rightwards(1, (ushort)(src + 6 * 2), dst);
                break;

            case 0x49: case 0x4A:  // Floor Tile 4x2 [L-R]
                RoomDraw_GetObjectSize_1to16();
                RoomDraw_Downwards4x2VariableSpacing(4, src, dst);
                break;

            case 0x4c:  // Bar [L-R]
                RoomDraw_GetObjectSize_1to16();
                dung_draw_width_indicator <<= 1;
                RoomDraw_RightwardBarSegment(src, dst); dst += 1;
                do { RoomDraw_RightwardBarSegment((ushort)(src + 3 * 2), dst); dst += 1; } while (--dung_draw_width_indicator != 0);
                RoomDraw_RightwardBarSegment((ushort)(src + 6 * 2), dst);
                break;

            case 0x4d: case 0x4e: case 0x4f:  // Shelf [L-R]
                RoomDraw_GetObjectSize_1to16();
                RoomDraw_Object_Nx4(1, src, dst); dst += XY(1, 0);
                do { RoomDraw_Object_Nx4(2, (ushort)(src + 4 * 2), dst); dst += XY(2, 0); } while (--dung_draw_width_indicator != 0);
                RoomDraw_RightwardShelfEnd((ushort)(src + 12 * 2), dst);
                break;

            case 0x50:  // Cane Ride [L-R]
                Object_SizeAtoAplus15(2);
                n = SrcPtrRead(src, 0);
                do { DstWrite(dst, (ushort)n); dst++; } while (--dung_draw_width_indicator != 0);
                break;

            case 0x51: case 0x52:  // [N]Canon Hole [L-R]
            case 0x5B: case 0x5C:
                RoomDraw_GetObjectSize_1to16();
                RoomDraw_1x3_rightwards(2, src, dst); dst += XY(2, 0);
                while (--dung_draw_width_indicator != 0)
                { RoomDraw_1x3_rightwards(2, (ushort)(src + 6 * 2), dst); dst += XY(2, 0); }
                RoomDraw_1x3_rightwards(2, (ushort)(src + 12 * 2), dst);
                break;

            case 0x55: case 0x56:  // [N]Wall Torches [L-R]
                RoomDraw_GetObjectSize_1to16();
                RoomDraw_Downwards4x2VariableSpacing(12, src, dst);
                break;

            case 0x5D:  // Large Horz Rail [L-R]
                RoomDraw_GetObjectSize_1to16();
                dung_draw_width_indicator++;
                RoomDraw_1x3_rightwards(2, src, dst); dst += XY(2, 0);
                do { RoomDraw_RightwardBarSegment((ushort)(src + 6 * 2), dst); dst += XY(1, 0); } while (--dung_draw_width_indicator != 0);
                RoomDraw_1x3_rightwards(2, (ushort)(src + 9 * 2), dst);
                break;

            case 0x5E:  // Block [L-R]
            case 0xbb:
                RoomDraw_GetObjectSize_1to16();
                do { RoomDraw_Rightwards2x2(src, dst); dst += XY(4, 0); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x5f:  // Long Horz Rail [L-R]
            {
                Object_SizeAtoAplus15(21);
                if ((DstRead(dst) & 0x3ff) != 0xe2)
                    DstWrite(dst, SrcPtrRead(src, 0));
                n = SrcPtrRead(src, 1);
                do { dst++; DstWrite(dst, (ushort)n); } while (--dung_draw_width_indicator != 0);
                DstWrite(dst + 1, SrcPtrRead(src, 2));
                break;
            }

            case 0x60:  // Ceiling [U-D]
            case 0x92: case 0x93:  // Blue Peg Block [U-D]
                RoomDraw_GetObjectSize_1to15or32();
                do { RoomDraw_Rightwards2x2(src, dst); dst += XY(0, 2); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x61: case 0x62: case 0x90: case 0x91:  // [W]Wall Vert [U-D]
                RoomDraw_GetObjectSize_1to15or26();
                RoomDraw_Downwards4x2VariableSpacing(2 * 64, src, dst);
                break;

            case 0x63: case 0x64:  // [W]Wall Vert (LOW) [U-D]
                RoomDraw_GetObjectSize_1to16();
                do
                {
                    Set_dung_bg1(dsto + XY(0, 0), SrcPtrRead(src, 0)); Set_dung_bg2(dsto + XY(0, 0), SrcPtrRead(src, 0));
                    Set_dung_bg1(dsto + XY(1, 0), SrcPtrRead(src, 1)); Set_dung_bg2(dsto + XY(1, 0), SrcPtrRead(src, 1));
                    Set_dung_bg1(dsto + XY(2, 0), SrcPtrRead(src, 2)); Set_dung_bg2(dsto + XY(2, 0), SrcPtrRead(src, 2));
                    Set_dung_bg1(dsto + XY(3, 0), SrcPtrRead(src, 3)); Set_dung_bg2(dsto + XY(3, 0), SrcPtrRead(src, 3));
                    Set_dung_bg1(dsto + XY(0, 1), SrcPtrRead(src, 4)); Set_dung_bg2(dsto + XY(0, 1), SrcPtrRead(src, 4));
                    Set_dung_bg1(dsto + XY(1, 1), SrcPtrRead(src, 5)); Set_dung_bg2(dsto + XY(1, 1), SrcPtrRead(src, 5));
                    Set_dung_bg1(dsto + XY(2, 1), SrcPtrRead(src, 6)); Set_dung_bg2(dsto + XY(2, 1), SrcPtrRead(src, 6));
                    Set_dung_bg1(dsto + XY(3, 1), SrcPtrRead(src, 7)); Set_dung_bg2(dsto + XY(3, 1), SrcPtrRead(src, 7));
                    dsto += (ushort)XY(0, 2);
                } while (--dung_draw_width_indicator != 0);
                break;

            case 0x65: case 0x66:  // [W]Wall Column [U-D]
                RoomDraw_GetObjectSize_1to16();
                RoomDraw_Downwards4x2VariableSpacing(6 * 64, src, dst);
                break;

            case 0x67: case 0x68:  // [W]Wall Pit [U-D]
            case 0x7d:  // Pipe Ride [U-D]
                RoomDraw_GetObjectSize_1to16();
                do { RoomDraw_Rightwards2x2(src, dst); dst += XY(0, 2); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x69:  // Vert Rail Thin [U-D]
            {
                Object_SizeAtoAplus15(2);
                if ((DstRead(dst) & 0x3ff) != 0xe3)
                    DstWrite(dst, SrcPtrRead(src, 0));
                n = SrcPtrRead(src, 1);
                do { dst += 64; DstWrite(dst, (ushort)n); } while (--dung_draw_width_indicator != 0);
                DstWrite(dst + 64, SrcPtrRead(src, 2));
                break;
            }

            case 0x6a: case 0x6b:  // [W]Pit Edge [U-D]
            case 0x79: case 0x7a:  // Water Edge [U-D]
            case 0x8d: case 0x8e:  // [W]Edge [U-D]
                RoomDraw_GetObjectSize_1to16();
                do { DstWrite(dst, SrcPtrRead(src, 0)); dst += XY(0, 1); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x6c:  // [W]Rail Wall [U-D]
            {
                Object_SizeAtoAplus15(10);
                n = SrcPtrRead(src, 0);
                int srcOff = 1;
                if ((DstRead(dst) & 0x3ff) != 0xe3)
                {
                    DstWrite(dst + XY(0, 0), SrcPtrRead(src, srcOff));
                    DstWrite(dst + XY(0, 1), SrcPtrRead(src, srcOff + 1));
                    DstWrite(dst + XY(1, 0), (ushort)n);
                    DstWrite(dst + XY(1, 1), (ushort)n);
                    dst += XY(0, 2);
                }
                srcOff += 2;
                do
                {
                    DstWrite(dst + XY(0, 0), SrcPtrRead(src, srcOff));
                    DstWrite(dst + XY(1, 0), (ushort)n);
                    dst += XY(0, 1);
                } while (--dung_draw_width_indicator != 0);
                srcOff++;
                DstWrite(dst + XY(0, 0), SrcPtrRead(src, srcOff));
                DstWrite(dst + XY(0, 1), SrcPtrRead(src, srcOff + 1));
                DstWrite(dst + XY(1, 0), (ushort)n);
                DstWrite(dst + XY(1, 1), (ushort)n);
                break;
            }

            case 0x6d:  // [E]Rail Wall [U-D]
            {
                Object_SizeAtoAplus15(10);
                n = SrcPtrRead(src, 0);
                int srcOff = 1;
                if ((DstRead(dst + XY(1, 0)) & 0x3ff) != 0xe3)
                {
                    DstWrite(dst + XY(0, 0), (ushort)n);
                    DstWrite(dst + XY(0, 1), (ushort)n);
                    DstWrite(dst + XY(1, 0), SrcPtrRead(src, srcOff));
                    DstWrite(dst + XY(1, 1), SrcPtrRead(src, srcOff + 1));
                    dst += XY(0, 2);
                }
                srcOff += 2;
                do
                {
                    DstWrite(dst + XY(0, 0), (ushort)n);
                    DstWrite(dst + XY(1, 0), SrcPtrRead(src, srcOff));
                    dst += XY(0, 1);
                } while (--dung_draw_width_indicator != 0);
                srcOff++;
                DstWrite(dst + XY(0, 0), (ushort)n);
                DstWrite(dst + XY(0, 1), (ushort)n);
                DstWrite(dst + XY(1, 0), SrcPtrRead(src, srcOff));
                DstWrite(dst + XY(1, 1), SrcPtrRead(src, srcOff + 1));
                break;
            }

            case 0x6e: case 0x6f:  // Unused
            case 0x72: case 0x7e:
                break;

            case 0x70: case 0x94:  // Red Floor/Wire Floor [U-D]
                RoomDraw_GetObjectSize_1to16();
                do { RoomDraw_4x4(src, dst); dst += XY(0, 4); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x71:  // Red Carpet Floor Trim [U-D]
                Object_SizeAtoAplus15(4);
                do { DstWrite(dst, SrcPtrRead(src, 0)); dst += XY(0, 1); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x73: case 0x74:  // [W]Curtain [U-D]
                RoomDraw_GetObjectSize_1to16();
                do { RoomDraw_4x4(src, dst); dst += XY(0, 6); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x75: case 0x87:  // Column [U-D]
                RoomDraw_GetObjectSize_1to16();
                do { RoomDraw_Object_Nx4(2, src, dst); dst += XY(0, 6); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x76: case 0x77:  // [W]Wall Decor: [U-D]
                RoomDraw_GetObjectSize_1to16();
                do { RoomDraw_Object_Nx4(3, src, dst); dst += XY(0, 8); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x78: case 0x7b:  // [W]Wall Top Column [U-D]
                RoomDraw_GetObjectSize_1to16();
                do { RoomDraw_Rightwards2x2(src, dst); dst += XY(0, 14); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x7c:  // Cane Ride [U-D]
                RoomDraw_GetObjectSize_1to16();
                dung_draw_width_indicator++;
                do { DstWrite(dst, SrcPtrRead(src, 0)); dst += XY(0, 1); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x7f: case 0x80:  // [W]Wall Torches [U-D]
                RoomDraw_GetObjectSize_1to16();
                do { RoomDraw_Object_Nx4(2, src, dst); dst += XY(0, 12); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x81: case 0x82: case 0x83: case 0x84:  // [W]Wall Decor [U-D]
                RoomDraw_GetObjectSize_1to16();
                do { RoomDraw_Object_Nx4(3, src, dst); dst += XY(0, 6); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x85: case 0x86:  // [W]Wall Canon Hole [U-D]
                RoomDraw_GetObjectSize_1to16();
                Object_Draw_3x2(src, dst); dst += XY(0, 2);
                while (--dung_draw_width_indicator != 0)
                { Object_Draw_3x2((ushort)(src + 6 * 2), dst); dst += XY(0, 2); }
                Object_Draw_3x2((ushort)(src + 12 * 2), dst);
                break;

            case 0x88:  // Large Vert Rail [U-D]
                RoomDraw_GetObjectSize_1to16();
                RoomDraw_Rightwards2x2(src, dst); dst += XY(0, 2);
                do
                {
                    DstWrite(dst + XY(0, 0), SrcPtrRead(src, 4));
                    DstWrite(dst + XY(1, 0), SrcPtrRead(src, 5));
                    dst += XY(0, 1);
                } while (--dung_draw_width_indicator != 0);
                RoomDraw_1x3_rightwards(2, (ushort)(src + 6 * 2), dst);
                break;

            case 0x89:  // Block Vert [U-D]
                RoomDraw_GetObjectSize_1to16();
                do { RoomDraw_Rightwards2x2(src, dst); dst += XY(0, 4); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x8a:  // Long Vert Rail [U-D]
            {
                Object_SizeAtoAplus15(21);
                if ((DstRead(dst) & 0x3ff) != 0xe3)
                    DstWrite(dst, SrcPtrRead(src, 0));
                n = SrcPtrRead(src, 1);
                do { dst += XY(0, 1); DstWrite(dst, (ushort)n); } while (--dung_draw_width_indicator != 0);
                DstWrite(dst + XY(0, 1), SrcPtrRead(src, 2));
                break;
            }

            case 0x8b: case 0x8c:  // [W]Vert Jump Edge [U-D]
                Object_SizeAtoAplus15(8);
                do { DstWrite(dst, SrcPtrRead(src, 0)); dst += XY(0, 1); } while (--dung_draw_width_indicator != 0);
                break;

            case 0x8f:  // N/A
                Object_SizeAtoAplus15(2);
                dung_draw_width_indicator <<= 1;
                DstWrite(dst + XY(0, 0), SrcPtrRead(src, 0));
                DstWrite(dst + XY(1, 0), SrcPtrRead(src, 1));
                do
                {
                    DstWrite(dst + XY(0, 1), SrcPtrRead(src, 2));
                    DstWrite(dst + XY(1, 1), SrcPtrRead(src, 3));
                    dst += XY(0, 1);
                } while (--dung_draw_width_indicator != 0);
                break;

            case 0x95:  // Fake Pot [U-D]
                RoomDraw_GetObjectSize_1to16();
                do
                {
                    RoomDraw_SinglePot(src, dst, dsto);
                    dst += XY(0, 2); dsto += (ushort)XY(0, 2);
                } while (--dung_draw_width_indicator != 0);
                break;

            case 0x96:  // Hammer Peg Block [U-D]
                RoomDraw_GetObjectSize_1to16();
                do
                {
                    RoomDraw_HammerPegSingle(src, dst, dsto);
                    dst += XY(0, 2); dsto += (ushort)XY(0, 2);
                } while (--dung_draw_width_indicator != 0);
                break;

            case 0x97: case 0x98: case 0x99: case 0x9a: case 0x9b: case 0x9c: case 0x9d: case 0x9e: case 0x9f:
            case 0xad: case 0xae: case 0xaf:
            case 0xbe: case 0xbf:
                break;  // Unused

            case 0xa0:  // / Ceiling [NW]
            case 0xa5: case 0xa9:
                Object_SizeAtoAplus15(4);
                do
                {
                    Object_Fill_Nx1(dung_draw_width_indicator, src, dst);
                    dst += XY(0, 1);
                } while (--dung_draw_width_indicator != 0);
                break;

            case 0xa1:  // \ Ceiling [SW]
            case 0xa6: case 0xaa:
                Object_SizeAtoAplus15(4);
                n = 1;
                do
                {
                    Object_Fill_Nx1(n++, src, dst);
                    dst += XY(0, 1);
                } while (--dung_draw_width_indicator != 0);
                break;

            case 0xa2:  // \ Ceiling [NE]
            case 0xa7: case 0xab:
                Object_SizeAtoAplus15(4);
                do
                {
                    Object_Fill_Nx1(dung_draw_width_indicator, src, dst);
                    dst += XY(1, 1);
                } while (--dung_draw_width_indicator != 0);
                break;

            case 0xa3:  // / Ceiling [SE]
            case 0xa8: case 0xac:
                Object_SizeAtoAplus15(4);
                do
                {
                    Object_Fill_Nx1(dung_draw_width_indicator, src, dst);
                    dst += XY(1, -1);
                } while (--dung_draw_width_indicator != 0);
                break;

            case 0xa4:  // Hole [4-way]
                Object_Hole(src, dst);
                break;

            case 0xb0: case 0xb1:  // [S]Horz Jump Edge [L-R]
                Object_SizeAtoAplus15(8);
                Object_Fill_Nx1(dung_draw_width_indicator, src, dst);
                break;

            case 0xb5:  // N/A
                RoomDraw_GetObjectSize_1to16();
                do
                {
                    RoomDraw_Object_Nx4(2, 0xb16, dst); dst += XY(2, 0);
                } while (--dung_draw_width_indicator != 0);
                break;

            case 0xbc:  // Fake Pots [L-R]
                RoomDraw_GetObjectSize_1to16();
                do
                {
                    RoomDraw_SinglePot(src, dst, dsto);
                    dst += XY(2, 0); dsto += (ushort)XY(2, 0);
                } while (--dung_draw_width_indicator != 0);
                break;

            case 0xbd:  // Hammer Pegs [L-R]
                RoomDraw_GetObjectSize_1to16();
                do
                {
                    RoomDraw_HammerPegSingle(src, dst, dsto);
                    dst += XY(2, 0); dsto += (ushort)XY(2, 0);
                } while (--dung_draw_width_indicator != 0);
                break;

            case 0xc0: case 0xc2:  // Ceiling Large [4-way]
            {
                n = SrcPtrRead(src, 0);
                for (int y = dung_draw_height_indicator; y >= 0; y--)
                {
                    int dstOrg = dst;
                    for (int x = dung_draw_width_indicator; x >= 0; x--)
                    {
                        DstWrite(dst + XY(0, 0), (ushort)n); DstWrite(dst + XY(1, 0), (ushort)n); DstWrite(dst + XY(2, 0), (ushort)n); DstWrite(dst + XY(3, 0), (ushort)n);
                        DstWrite(dst + XY(0, 1), (ushort)n); DstWrite(dst + XY(1, 1), (ushort)n); DstWrite(dst + XY(2, 1), (ushort)n); DstWrite(dst + XY(3, 1), (ushort)n);
                        DstWrite(dst + XY(0, 2), (ushort)n); DstWrite(dst + XY(1, 2), (ushort)n); DstWrite(dst + XY(2, 2), (ushort)n); DstWrite(dst + XY(3, 2), (ushort)n);
                        DstWrite(dst + XY(0, 3), (ushort)n); DstWrite(dst + XY(1, 3), (ushort)n); DstWrite(dst + XY(2, 3), (ushort)n); DstWrite(dst + XY(3, 3), (ushort)n);
                        dst += XY(4, 0);
                    }
                    dst = dstOrg + XY(0, 4);
                }
                break;
            }

            case 0xc1:  // Chest Pedestal [4-way]
            {
                int dwi = dung_draw_width_indicator + 4;
                int dhi = dung_draw_height_indicator + 1;
                int dstO = dst;
                int si = 0;
                // Upper row
                RoomDraw_1x3_rightwards(3, src, dst); si += 9; dst += XY(3, 0);
                for (int i = dwi; i > 0; i--)
                { RoomDraw_1x3_rightwards(2, (ushort)(src + si * 2), dst); dst += XY(2, 0); }
                RoomDraw_1x3_rightwards(3, (ushort)(src + (si + 6) * 2), dst); si += 6 + 9;
                // Center rows
                dst = dstO + XY(0, 3);
                for (int i = dhi; i > 0; i--)
                {
                    int dt = dst;
                    Object_Draw_3x2((ushort)(src + si * 2), dt); dt += XY(3, 0);
                    for (int j = dwi; j > 0; j--)
                    { RoomDraw_Rightwards2x2((ushort)(src + (si + 6) * 2), dt); dt += XY(2, 0); }
                    Object_Draw_3x2((ushort)(src + (si + 10) * 2), dt);
                    dst += XY(0, 2);
                }
                dstO = dst;
                si += 6 + 4 + 6;
                // Bottom row
                RoomDraw_1x3_rightwards(3, (ushort)(src + si * 2), dst); si += 9; dst += XY(3, 0);
                for (int i = dwi; i > 0; i--)
                { RoomDraw_1x3_rightwards(2, (ushort)(src + si * 2), dst); dst += XY(2, 0); }
                RoomDraw_1x3_rightwards(3, (ushort)(src + (si + 6) * 2), dst);
                // Chest on pedestal
                RoomDraw_Rightwards2x2(0x590, dstO + XY(dwi + 2, -(dhi + 1)));
                break;
            }

            case 0xc3:  // Falling Edge Mask [4-way]
            case 0xd7:  // Overlay tile [4-way]
            {
                dung_draw_width_indicator++;
                dung_draw_height_indicator++;
                n = SrcPtrRead(src, 0);
                do
                {
                    int d = dst;
                    for (int i = dung_draw_width_indicator; i > 0; i--)
                    {
                        DstWrite(d + XY(0, 0), (ushort)n); DstWrite(d + XY(1, 0), (ushort)n); DstWrite(d + XY(2, 0), (ushort)n);
                        DstWrite(d + XY(0, 1), (ushort)n); DstWrite(d + XY(1, 1), (ushort)n); DstWrite(d + XY(2, 1), (ushort)n);
                        DstWrite(d + XY(0, 2), (ushort)n); DstWrite(d + XY(1, 2), (ushort)n); DstWrite(d + XY(2, 2), (ushort)n);
                        d += XY(3, 0);
                    }
                    dst += XY(0, 3);
                } while (--dung_draw_height_indicator != 0);
                break;
            }

            case 0xc4:  // Doorless Room Transition
                src = (ushort)dung_floor_2_filler_tiles;
                goto fill_floor_s1;

            case 0xdb:  // Floor2 [4-way]
                src = (ushort)dung_floor_1_filler_tiles;
                goto fill_floor_s1;

            case 0xc5: case 0xc6: case 0xc7: case 0xc8: case 0xc9: case 0xca:
            case 0xd1: case 0xd2: case 0xd9:
            case 0xdf: case 0xe0: case 0xe1: case 0xe2: case 0xe3: case 0xe4:
            case 0xe5: case 0xe6: case 0xe7: case 0xe8:
            fill_floor_s1:
                dung_draw_width_indicator++;
                dung_draw_height_indicator++;
                do
                {
                    RoomDraw_A_Many32x32Blocks(dung_draw_width_indicator, src, dst);
                    dst += XY(0, 4);
                } while (--dung_draw_height_indicator != 0);
                break;

            case 0xcd:  // Moving Wall Right [4-way]
            {
                if (!RoomDraw_CheckIfWallIsMoved()) return;
                dung_hdr_collision_2_mirror++;
                int size0 = kMovingWall_Sizes0[dung_draw_width_indicator];
                int size1 = kMovingWall_Sizes1[dung_draw_height_indicator];
                MovingWall_FillReplacementBuffer((ushort)(dsto - size1 - 1));
                moving_wall_var2 = (byte)(dung_draw_height_indicator * 2);
                ushort wallSrc = 0x3d8;
                int dst1 = dst - size1;
                int sz1 = size1;
                do
                {
                    int dst2 = dst1;
                    DstWrite(dst2 + XY(0, 0), SrcPtrRead(wallSrc, 0));
                    int n1 = size0 * 2 + 4;
                    do { DstWrite(dst2 + XY(0, 1), SrcPtrRead(wallSrc, 1)); dst2 += XY(0, 1); } while (--n1 != 0);
                    DstWrite(dst2 + XY(0, 1), SrcPtrRead(wallSrc, 2));
                    dst1++;
                } while (--sz1 != 0);
                ushort mwSrc = 0x72a;
                RoomDraw_1x3_rightwards(3, mwSrc, dst);
                dst += XY(0, 3);
                int s0 = size0;
                do { Object_Draw_3x2((ushort)(mwSrc + 9 * 2), dst); dst += XY(0, 2); } while (--s0 != 0);
                RoomDraw_1x3_rightwards(3, (ushort)(mwSrc + 15 * 2), dst);
                break;
            }

            case 0xce:  // Moving Wall Left [4-way]
            {
                if (!RoomDraw_CheckIfWallIsMoved()) return;
                dung_hdr_collision_2_mirror++;
                ushort mwSrc = 0x75a;
                int size1 = kMovingWall_Sizes1[dung_draw_height_indicator];
                int size0 = kMovingWall_Sizes0[dung_draw_width_indicator];
                moving_wall_var2 = (byte)(dung_draw_height_indicator * 2);
                MovingWall_FillReplacementBuffer((ushort)(dsto + 3 + size1));
                int dst1 = dst;
                RoomDraw_1x3_rightwards(3, mwSrc, dst1);
                dst1 += XY(0, 3);
                int s0 = size0;
                do { Object_Draw_3x2((ushort)(mwSrc + 9 * 2), dst1); dst1 += XY(0, 2); } while (--s0 != 0);
                RoomDraw_1x3_rightwards(3, (ushort)(mwSrc + 15 * 2), dst1);
                ushort wallSrc = 0x3d8;
                dst1 = dst + XY(3, 0);
                int sz1 = size1;
                do
                {
                    int dst2 = dst1;
                    DstWrite(dst2 + XY(0, 0), SrcPtrRead(wallSrc, 0));
                    int n1 = size0 * 2 + 4;
                    do { DstWrite(dst2 + XY(0, 1), SrcPtrRead(wallSrc, 1)); dst2 += XY(0, 1); } while (--n1 != 0);
                    DstWrite(dst2 + XY(0, 1), SrcPtrRead(wallSrc, 2));
                    dst1++;
                } while (--sz1 != 0);
                break;
            }

            case 0xd8:  // Water/Lava HDMA
            {
                dung_draw_width_indicator += 2;
                water_hdma_var3 = (ushort)(dung_draw_width_indicator << 4);
                dung_draw_height_indicator += 2;
                water_hdma_var2 = (ushort)(dung_draw_height_indicator << 4);
                water_hdma_var4 = (ushort)(water_hdma_var2 - 24);
                water_hdma_var0 = (ushort)((dsto & 0x3f) << 3);
                water_hdma_var0 += (ushort)((dung_draw_width_indicator << 4) + dung_loade_bgoffs_h_copy);
                water_hdma_var1 = (ushort)((dsto & 0xfc0) >> 3);
                water_hdma_var1 += (ushort)((dung_draw_height_indicator << 4) + dung_loade_bgoffs_v_copy);
                if ((dung_savegame_state_bits & 0x800) != 0)
                {
                    Set_dung_hdr_tag(1, 0);
                    dung_hdr_bg2_properties = 0;
                    dung_num_interpseudo_upnorth_stairs = dung_num_inroom_upnorth_stairs_water;
                    dung_some_stairs_unk4 = dung_num_activated_water_ladders;
                    dung_num_activated_water_ladders = 0;
                    dung_num_inroom_upnorth_stairs_water = 0;
                    dung_num_stairs_wet = dung_num_inroom_upsouth_stairs_water;
                    dung_num_inroom_upsouth_stairs_water = 0;
                    int dwt = dsto + ((dung_draw_width_indicator - 1) << 1) + ((dung_draw_height_indicator - 1) << 7);
                    DrawWaterThing(dwt, 0x1438);
                }
                else
                {
                    ushort flSrc = 0x110;
                    do
                    {
                        RoomDraw_A_Many32x32Blocks(dung_draw_width_indicator, flSrc, dst);
                        dst += XY(0, 4);
                    } while (--dung_draw_height_indicator != 0);
                }
                break;
            }

            case 0xda:  // Water HDMA variant
            {
                dung_draw_width_indicator += 2;
                water_hdma_var3 = (ushort)((dung_draw_width_indicator << 4) - 24);
                dung_draw_height_indicator += 2;
                water_hdma_var4 = (ushort)((dung_draw_height_indicator << 4) - 8);
                water_hdma_var2 = (ushort)(water_hdma_var4 - 24);
                water_hdma_var5 = 0;
                water_hdma_var0 = (ushort)((dsto & 0x3f) << 3);
                water_hdma_var0 += (ushort)((dung_draw_width_indicator << 4) + dung_loade_bgoffs_h_copy);
                water_hdma_var1 = (ushort)((dsto & 0xfc0) >> 3);
                water_hdma_var1 += (ushort)((dung_draw_height_indicator << 4) + dung_loade_bgoffs_v_copy - 8);
                if ((dung_savegame_state_bits & 0x800) != 0)
                {
                    Set_dung_hdr_tag(1, 0);
                }
                else
                {
                    dung_hdr_bg2_properties = 0;
                    dung_num_interpseudo_upnorth_stairs = dung_num_inroom_upnorth_stairs_water;
                    dung_some_stairs_unk4 = dung_num_activated_water_ladders;
                    dung_num_activated_water_ladders = 0;
                    dung_num_inroom_upnorth_stairs_water = 0;
                    dung_num_stairs_wet = dung_num_inroom_upsouth_stairs_water;
                    dung_num_inroom_upsouth_stairs_water = 0;
                }
                n = dung_draw_height_indicator * 2 - 1;
                ushort daSrc = 0x110;
                do
                {
                    int dst2 = dst;
                    int j = dung_draw_width_indicator;
                    do
                    {
                        DstWrite(dst + XY(0, 0), SrcPtrRead(daSrc, 0));
                        DstWrite(dst + XY(1, 0), SrcPtrRead(daSrc, 1));
                        DstWrite(dst + XY(2, 0), SrcPtrRead(daSrc, 2));
                        DstWrite(dst + XY(3, 0), SrcPtrRead(daSrc, 3));
                        DstWrite(dst + XY(0, 1), SrcPtrRead(daSrc, 4));
                        DstWrite(dst + XY(1, 1), SrcPtrRead(daSrc, 5));
                        DstWrite(dst + XY(2, 1), SrcPtrRead(daSrc, 6));
                        DstWrite(dst + XY(3, 1), SrcPtrRead(daSrc, 7));
                        dst += 4;
                    } while (--j != 0);
                    dst = dst2 + XY(0, 2);
                } while (--n != 0);
                break;
            }

            case 0xdc:  // Chest Platform [4-way]
            {
                int cpDsto = dsto | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x1000);
                dung_draw_width_indicator++;
                dung_draw_height_indicator = (ushort)(dung_draw_height_indicator * 2 + 5);
                ushort cpSrc = 0xAB4;
                do { Object_ChestPlatform_Helper(cpSrc, cpDsto); cpDsto += XY(0, 1); } while (--dung_draw_height_indicator != 0);
                Object_ChestPlatform_Helper((ushort)(cpSrc + 1 * 2), cpDsto); cpDsto += XY(0, 1);
                Object_ChestPlatform_Helper((ushort)(cpSrc + 2 * 2), cpDsto);
                break;
            }

            case 0xdd:  // Table / Rock [4-way]
                dung_draw_width_indicator++;
                dung_draw_height_indicator = (ushort)(dung_draw_height_indicator * 2 + 1);
                Object_Table_Helper(src, dst); dst += XY(0, 1);
                do { Object_Table_Helper((ushort)(src + 4 * 2), dst); dst += XY(0, 1); } while (--dung_draw_height_indicator != 0);
                Object_Table_Helper((ushort)(src + 8 * 2), dst); dst += XY(0, 1);
                Object_Table_Helper((ushort)(src + 12 * 2), dst);
                break;

            case 0xde:  // Spike Block [4-way]
                dung_draw_width_indicator++;
                dung_draw_height_indicator++;
                do
                {
                    n = dung_draw_width_indicator;
                    int dst1 = dst;
                    do { RoomDraw_Rightwards2x2(src, dst1); dst1 += XY(2, 0); } while (--n != 0);
                    dst += XY(0, 2);
                } while (--dung_draw_height_indicator != 0);
                break;

            default:
                // Unreachable in C reference (assert(0))
                break;
        }
    }

    private static void LoadType1ObjectSubtype2(byte idx, ushort dsto)
    {
        if (idx >= kObjectSubtype2Params.Length) return;
        ushort paramVal = kObjectSubtype2Params[idx];
        ushort src = paramVal;
        int dst = dsto;
        int i;

        switch (idx)
        {
            case 0x00: case 0x01: case 0x02: case 0x03:
            case 0x04: case 0x05: case 0x06: case 0x07:  // Wall Outer Corner (HIGH) [NW]
            case 0x1c: case 0x24: case 0x25: case 0x29:
                RoomDraw_Object_Nx4(4, src, dst);
                break;

            case 0x08: case 0x09: case 0x0a: case 0x0b:
            case 0x0c: case 0x0d: case 0x0e: case 0x0f:  // Wall Outer Corner (LOW) [NW]
                Object_DrawNx4_BothBgs(4, src, dsto);
                break;

            case 0x10: case 0x11: case 0x12: case 0x13:  // Wall S-Bend (LOW) [N1]
                Object_DrawNx4_BothBgs(3, src, dsto);
                break;

            case 0x14: case 0x15: case 0x16: case 0x17:  // Wall S-Bend (LOW) [W1]
                Object_DrawNx3_BothBgs(4, src, dsto);
                break;

            case 0x18: case 0x19: case 0x1a: case 0x1b:  // Wall Pit Corner [NW]
            case 0x27: case 0x2b: case 0x34:
                RoomDraw_Rightwards2x2(src, dst);
                break;

            case 0x1d: case 0x21: case 0x26:  // Statue
                RoomDraw_1x3_rightwards(2, src, dst);
                break;

            case 0x1e:  // Star Tile Off
                RoomDraw_Rightwards2x2(src, dst);
                break;

            case 0x1f:  // Star Tile On
                i = dung_num_star_shaped_switches >> 1;
                dung_num_star_shaped_switches += 2;
                Set_star_shaped_switches_tile(i, (ushort)(dsto | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x1000)));
                RoomDraw_Rightwards2x2(src, dst);
                break;

            case 0x20:  // Torch Lit
                dung_num_lit_torches++;
                RoomDraw_Rightwards2x2(src, dst);
                break;

            case 0x22: case 0x28:  // Weird Bed
                Object_Draw_5x4(src, dst);
                break;

            case 0x23:  // Table
                RoomDraw_1x3_rightwards(4, src, dst);
                break;

            case 0x2a:  // Wall Painting
                dung_draw_width_indicator = 1;
                RoomDraw_Downwards4x2VariableSpacing(1, src, dst);
                break;

            case 0x2c:  // ???
                RoomDraw_1x3_rightwards(6, src, dst);
                break;

            case 0x2d:  // Floor Stairs Up (room)
            {
                i = dung_num_inter_room_upnorth_stairs >> 1;
                Set_dung_inter_starcases(i, (ushort)(dsto | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x1000)));
                dung_num_inter_room_upnorth_stairs =
                    dung_num_wall_upnorth_spiral_stairs =
                    dung_num_wall_upnorth_spiral_stairs_2 =
                    dung_num_inter_room_upnorth_straight_stairs =
                    dung_num_inter_room_upsouth_straight_stairs =
                    dung_num_inter_room_southdown_stairs =
                    dung_num_wall_downnorth_spiral_stairs =
                    dung_num_wall_downnorth_spiral_stairs_2 =
                    dung_num_inter_room_downnorth_straight_stairs =
                    dung_num_inter_room_downsouth_straight_stairs = (ushort)(dung_num_inter_room_upnorth_stairs + 2);
                RoomDraw_4x4(0x1088, dst);
                break;
            }

            case 0x2e: case 0x2f:  // Floor Stairs Down (room)
            {
                i = dung_num_inter_room_southdown_stairs >> 1;
                Set_dung_inter_starcases(i, (ushort)(dsto | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x1000)));
                dung_num_inter_room_southdown_stairs =
                    dung_num_wall_downnorth_spiral_stairs =
                    dung_num_wall_downnorth_spiral_stairs_2 =
                    dung_num_inter_room_downnorth_straight_stairs =
                    dung_num_inter_room_downsouth_straight_stairs = (ushort)(dung_num_inter_room_southdown_stairs + 2);
                RoomDraw_4x4(0x10A8, dst);
                break;
            }

            case 0x30:  // Unused
                break;

            case 0x31:  // Stairs [N](layer)
            {
                i = dung_num_inroom_southdown_stairs >> 1;
                Set_dung_stairs_table_1(i, dsto);
                dung_num_inroom_southdown_stairs =
                    dung_num_water_ladders =
                    dung_some_stairs_unk4 = (ushort)(dung_num_inroom_southdown_stairs + 2);
                Object_DrawNx4_BothBgs(4, src, dsto);
                break;
            }

            case 0x32:  // Stairs [N](layer) non-submerged
            {
                i = dung_num_interpseudo_upnorth_stairs >> 1;
                Set_dung_stairs_table_1(i, dsto);
                dung_num_interpseudo_upnorth_stairs =
                    dung_num_water_ladders =
                    dung_some_stairs_unk4 = (ushort)(dung_num_interpseudo_upnorth_stairs + 2);
                RoomDraw_4x4(src, dst);
                break;
            }

            case 0x33:  // Stairs Submerged [N](layer)
            {
                if (Get_dung_hdr_tag(1) == 27 && (Get_save_dung_info(dungeon_room_index) & 0x100) == 0)
                {
                    dung_hdr_bg2_properties = 0;
                    src = 0x10C8;
                    // Non-submerged path
                    i = dung_num_interpseudo_upnorth_stairs >> 1;
                    Set_dung_stairs_table_1(i, dsto);
                    dung_num_interpseudo_upnorth_stairs =
                        dung_num_water_ladders =
                        dung_some_stairs_unk4 = (ushort)(dung_num_interpseudo_upnorth_stairs + 2);
                    RoomDraw_4x4(src, dst);
                }
                else
                {
                    i = dung_num_inroom_upnorth_stairs_water >> 1;
                    Set_dung_stairs_table_1(i, dsto);
                    dung_num_inroom_upnorth_stairs_water =
                        dung_num_activated_water_ladders = (ushort)(dung_num_inroom_upnorth_stairs_water + 2);
                    RoomDraw_4x4(0x10C8, dst);
                }
                break;
            }

            case 0x35:  // Water Ladder
            {
                if (Get_dung_hdr_tag(1) == 27 && (Get_save_dung_info(dungeon_room_index) & 0x100) == 0)
                    goto case_inactive_water_ladder_s2;
                Set_dung_stairs_table_1(dung_num_activated_water_ladders >> 1, dsto);
                dung_num_activated_water_ladders += 2;
                dung_draw_width_indicator = 1;
                RoomDraw_Downwards4x2VariableSpacing(1, 0x1108, dst);
                break;
            }

            case 0x36:  // Water Ladder Inactive
            case_inactive_water_ladder_s2:
            {
                Set_dung_stairs_table_1(dung_num_water_ladders >> 1, dsto);
                dung_some_stairs_unk4 = (dung_num_water_ladders += 2);
                Object_Draw_4x2_BothBgs(0x1108, dsto);
                break;
            }

            case 0x37:  // Water Gate Large
            {
                if ((dung_savegame_state_bits & 0x800) == 0)
                {
                    RoomDraw_Object_Nx4(10, src, dst);
                    watergate_var1 = 0xf;
                    watergate_pos = (ushort)(dsto * 2);
                }
                else
                {
                    RoomDraw_Object_Nx4(10, 0x13e8, dst);
                    // Save/restore load state and call water flooring
                    ushort bak0 = dung_load_ptr;
                    ushort bak1 = dung_load_ptr_offs;
                    byte bak2 = dung_load_ptr_bank;
                    RoomTag_OperateWaterFlooring();
                    dung_load_ptr_bank = bak2;
                    dung_load_ptr_offs = bak1;
                    dung_load_ptr = bak0;
                }
                break;
            }

            case 0x38:  // Door Staircase Up R
            {
                i = dung_num_wall_upnorth_spiral_stairs >> 1;
                Set_dung_inter_starcases(i, (ushort)((dsto - 0x40) | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x1000)));
                dung_num_wall_upnorth_spiral_stairs =
                    dung_num_wall_upnorth_spiral_stairs_2 =
                    dung_num_inter_room_upnorth_straight_stairs =
                    dung_num_inter_room_upsouth_straight_stairs =
                    dung_num_inter_room_southdown_stairs =
                    dung_num_wall_downnorth_spiral_stairs =
                    dung_num_wall_downnorth_spiral_stairs_2 =
                    dung_num_inter_room_downnorth_straight_stairs =
                    dung_num_inter_room_downsouth_straight_stairs = (ushort)(dung_num_wall_upnorth_spiral_stairs + 2);
                RoomDraw_1x3_rightwards(4, 0x1148, dst);
                Set_dung_bg2(dsto - 1, (ushort)(Get_dung_bg2(dsto - 1) | 0x2000));
                Set_dung_bg2(dsto + 4, (ushort)(Get_dung_bg2(dsto + 4) | 0x2000));
                break;
            }

            case 0x39:  // Door Staircase Down L
            {
                i = dung_num_wall_downnorth_spiral_stairs >> 1;
                Set_dung_inter_starcases(i, (ushort)((dsto - 0x40) | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x1000)));
                dung_num_wall_downnorth_spiral_stairs =
                    dung_num_wall_downnorth_spiral_stairs_2 =
                    dung_num_inter_room_downnorth_straight_stairs =
                    dung_num_inter_room_downsouth_straight_stairs = (ushort)(dung_num_wall_downnorth_spiral_stairs + 2);
                RoomDraw_1x3_rightwards(4, 0x1160, dst);
                Set_dung_bg2(dsto - 1, (ushort)(Get_dung_bg2(dsto - 1) | 0x2000));
                Set_dung_bg2(dsto + 4, (ushort)(Get_dung_bg2(dsto + 4) | 0x2000));
                break;
            }

            case 0x3a:  // Door Staircase Up R (Lower)
            {
                i = dung_num_wall_upnorth_spiral_stairs_2 >> 1;
                Set_dung_inter_starcases(i, (ushort)((dsto - 0x40) | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x1000)));
                dung_num_wall_upnorth_spiral_stairs_2 =
                    dung_num_inter_room_upnorth_straight_stairs =
                    dung_num_inter_room_upsouth_straight_stairs =
                    dung_num_inter_room_southdown_stairs =
                    dung_num_wall_downnorth_spiral_stairs =
                    dung_num_wall_downnorth_spiral_stairs_2 =
                    dung_num_inter_room_downnorth_straight_stairs =
                    dung_num_inter_room_downsouth_straight_stairs = (ushort)(dung_num_wall_upnorth_spiral_stairs_2 + 2);
                RoomDraw_1x3_rightwards(4, 0x1178, dst);
                Set_dung_bg1(dsto - 1, (ushort)(Get_dung_bg1(dsto - 1) | 0x2000));
                Set_dung_bg1(dsto + 4, (ushort)(Get_dung_bg1(dsto + 4) | 0x2000));
                break;
            }

            case 0x3b:  // Door Staircase Down L (Lower)
            {
                i = dung_num_wall_downnorth_spiral_stairs_2 >> 1;
                Set_dung_inter_starcases(i, (ushort)((dsto - 0x40) | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x1000)));
                dung_num_wall_downnorth_spiral_stairs_2 =
                    dung_num_inter_room_downnorth_straight_stairs =
                    dung_num_inter_room_downsouth_straight_stairs = (ushort)(dung_num_wall_downnorth_spiral_stairs_2 + 2);
                RoomDraw_1x3_rightwards(4, 0x1190, dst);
                Set_dung_bg1(dsto - 1, (ushort)(Get_dung_bg1(dsto - 1) | 0x2000));
                Set_dung_bg1(dsto + 4, (ushort)(Get_dung_bg1(dsto + 4) | 0x2000));
                break;
            }

            case 0x3c:  // Sanctuary Wall
            {
                int swDsto = dsto;
                for (int j = 0; j < 6; j++)
                {
                    ushort v0 = SrcPtrRead(src, j);
                    ushort v0f = (ushort)(v0 | 0x4000);
                    ushort v6 = SrcPtrRead(src, 6 + j);
                    ushort v6f = (ushort)(v6 | 0x4000);
                    Set_dung_bg2(swDsto + 0, v0); Set_dung_bg2(swDsto + 4, v0); Set_dung_bg2(swDsto + 8, v0);
                    Set_dung_bg2(swDsto + 14, v0); Set_dung_bg2(swDsto + 18, v0); Set_dung_bg2(swDsto + 22, v0);
                    Set_dung_bg2(swDsto + 1, v0f); Set_dung_bg2(swDsto + 5, v0f); Set_dung_bg2(swDsto + 9, v0f);
                    Set_dung_bg2(swDsto + 15, v0f); Set_dung_bg2(swDsto + 19, v0f); Set_dung_bg2(swDsto + 23, v0f);
                    Set_dung_bg2(swDsto + 2, v6); Set_dung_bg2(swDsto + 6, v6); Set_dung_bg2(swDsto + 16, v6); Set_dung_bg2(swDsto + 20, v6);
                    Set_dung_bg2(swDsto + 3, v6f); Set_dung_bg2(swDsto + 7, v6f); Set_dung_bg2(swDsto + 17, v6f); Set_dung_bg2(swDsto + 21, v6f);
                    swDsto += XY(0, 1);
                }
                RoomDraw_1x3_rightwards(4, (ushort)(src + 12 * 2), dst + 10);
                break;
            }

            case 0x3e:  // Church Pew
                RoomDraw_1x3_rightwards(6, src, dst);
                break;

            case 0x3f:  // Smithy dwarves hole
            {
                int hDsto = dsto | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x1000);
                for (int j = 0; j < 8; j++)
                {
                    Set_dung_bg2(hDsto + XY(0, 0), SrcPtrRead(src, j * 7 + 0));
                    Set_dung_bg2(hDsto + XY(0, 1), SrcPtrRead(src, j * 7 + 1));
                    Set_dung_bg2(hDsto + XY(0, 2), SrcPtrRead(src, j * 7 + 2));
                    Set_dung_bg2(hDsto + XY(0, 3), SrcPtrRead(src, j * 7 + 3));
                    Set_dung_bg2(hDsto + XY(0, 4), SrcPtrRead(src, j * 7 + 4));
                    Set_dung_bg2(hDsto + XY(0, 5), SrcPtrRead(src, j * 7 + 5));
                    Set_dung_bg2(hDsto + XY(0, 6), SrcPtrRead(src, j * 7 + 6));
                    hDsto += XY(1, 0);
                }
                break;
            }

            default:
                // Unreachable in C reference
                break;
        }
    }

    // port (Game.Rooms.ShowObjectFrom): the tile data a big 10 x 8 decor of subtype 3 draws (Kholdstare's, Trinexx's shell)
    internal static int Subtype3TileData(int idx) => idx == 0x15 ? 0x1dfa : idx == 0x72 ? kObjectSubtype3Params[idx] : -1;

    private static void LoadType1ObjectSubtype3(byte idx, ushort dsto)
    {
        if (idx >= kObjectSubtype3Params.Length) return;
        ushort paramVal = kObjectSubtype3Params[idx];
        ushort src = paramVal;
        int dst = dsto;
        int i;

        switch (idx)
        {
            case 0x00:  // Water Face Closed
            {
                if (Get_dung_hdr_tag(1) == 27)
                { if ((Get_save_dung_info(dungeon_room_index) & 0x100) != 0) goto case_water_face_open_s3; }
                else if (Get_dung_hdr_tag(1) == 25)
                { if ((dung_savegame_state_bits & 0x800) != 0) goto case_water_face_open_s3; }
                word_7E047C = (ushort)(dsto * 2);
                RoomDraw_WaterHoldingObject(3, src, dst);
                break;
            }
            case 0x01:  // Waterfall Face
            case_water_face_open_s3:
                RoomDraw_WaterHoldingObject(5, 0x162c, dst);
                break;

            case 0x02:  // Waterfall Face Longer
                RoomDraw_WaterHoldingObject(7, src, dst);
                break;

            case 0x03: case 0x0e:  // Cane Ride Spawn Block
                dung_unk6++;
                DstWrite(dst, SrcPtrRead(src, 0));
                break;

            case 0x04: case 0x05: case 0x06: case 0x07:  // Cane Ride Node [4-way]
            case 0x08: case 0x09: case 0x0a: case 0x0b: case 0x0c: case 0x0f:
                DstWrite(dst, SrcPtrRead(src, 0));
                break;

            case 0x0d: case 0x17:  // Prison Cell
            {
                ushort cellSrc = 0x1488;
                int cd = dsto | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x1000);
                int dd = cd;
                for (int j = 0; j < 5; j++)
                {
                    Set_dung_bg2(cd + XY(2, 0), SrcPtrRead(cellSrc, 1));
                    Set_dung_bg2(cd + XY(9, 0), SrcPtrRead(cellSrc, 1));
                    Set_dung_bg2(cd + XY(2, 1), SrcPtrRead(cellSrc, 2));
                    Set_dung_bg2(cd + XY(9, 1), (ushort)(SrcPtrRead(cellSrc, 2) | 0x4000));
                    Set_dung_bg2(cd + XY(2, 2), SrcPtrRead(cellSrc, 4));
                    Set_dung_bg2(cd + XY(9, 2), (ushort)(SrcPtrRead(cellSrc, 4) | 0x4000));
                    Set_dung_bg2(cd + XY(2, 3), SrcPtrRead(cellSrc, 5));
                    Set_dung_bg2(cd + XY(9, 3), (ushort)(SrcPtrRead(cellSrc, 5) | 0x4000));
                    cd++;
                }
                Set_dung_bg2(dd + XY(0, 0), SrcPtrRead(cellSrc, 0));
                Set_dung_bg2(dd + XY(15, 0), (ushort)(SrcPtrRead(cellSrc, 0) | 0x4000));
                ushort v1 = SrcPtrRead(cellSrc, 1);
                Set_dung_bg2(dd + XY(1, 0), v1); Set_dung_bg2(dd + XY(7, 0), v1);
                Set_dung_bg2(dd + XY(8, 0), v1); Set_dung_bg2(dd + XY(14, 0), v1);
                Set_dung_bg2(dd + XY(1, 2), SrcPtrRead(cellSrc, 3));
                Set_dung_bg2(dd + XY(14, 2), (ushort)(SrcPtrRead(cellSrc, 3) | 0x4000));
                break;
            }

            case 0x10: case 0x11: case 0x13: case 0x1a: case 0x22: case 0x23:
            case 0x24: case 0x25:
            case 0x3e: case 0x3f: case 0x40: case 0x41: case 0x42:
            case 0x43: case 0x44: case 0x45: case 0x46: case 0x49: case 0x4a: case 0x4f:
            case 0x50: case 0x51: case 0x52: case 0x53: case 0x56: case 0x57: case 0x58: case 0x59:
            case 0x5e: case 0x5f: case 0x63: case 0x64: case 0x65:
            case 0x75: case 0x7c: case 0x7d: case 0x7e:
                RoomDraw_Rightwards2x2(src, dst);
                break;

            case 0x12:  // Rupee Floor
            {
                if ((dung_savegame_state_bits & 0x1000) != 0) return;
                ushort rfSrc = 0x1dd6;
                int rfDst = dsto | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x1000);
                for (int j = 0; j < 3; j++)
                {
                    Set_dung_bg2(rfDst + XY(0, 0), SrcPtrRead(rfSrc, 0)); Set_dung_bg2(rfDst + XY(0, 3), SrcPtrRead(rfSrc, 0)); Set_dung_bg2(rfDst + XY(0, 6), SrcPtrRead(rfSrc, 0));
                    Set_dung_bg2(rfDst + XY(0, 1), SrcPtrRead(rfSrc, 1)); Set_dung_bg2(rfDst + XY(0, 4), SrcPtrRead(rfSrc, 1)); Set_dung_bg2(rfDst + XY(0, 7), SrcPtrRead(rfSrc, 1));
                    rfDst += 2;
                }
                break;
            }

            case 0x14: case 0x4E:  // Down Warp Door
            case 0x67: case 0x68: case 0x6c: case 0x6d: case 0x79:
                RoomDraw_1x3_rightwards(4, src, dst);
                break;

            case 0x15:  // Kholdstare Shell - BG2
                if ((dung_savegame_state_bits & 0x8000) != 0) return;
                RoomDraw_SomeBigDecors(10, 0x1dfa, dsto);
                break;

            case 0x16:  // Single Hammer Peg
                RoomDraw_HammerPegSingle(src, dst, dsto);
                break;

            case 0x18:  // Cell Lock
            {
                i = dung_num_bigkey_locks_x2 >> 1;
                dung_num_bigkey_locks_x2 += 2;
                if (!ChestOpened(i))   // port: more than 6 chests in a mod's room
                {
                    Set_dung_chest_locations(i, (ushort)(dsto * 2));
                    RoomDraw_Rightwards2x2(0x1494, dst);
                }
                else
                {
                    Set_dung_chest_locations(i, 0);
                }
                break;
            }

            case 0x19:  // Chest
            {
                if (main_module_index == 26) return;
                i = dung_num_chests_x2 >> 1;
                dung_num_bigkey_locks_x2 = (dung_num_chests_x2 += 2);

                int h = -1;
                byte ht0 = Get_dung_hdr_tag(0), ht1 = Get_dung_hdr_tag(1);
                if (ht0 == 0x27 || ht0 == 0x3c || ht0 == 0x3e || (ht0 >= 0x29 && ht0 < 0x33))
                    h = 0;
                else if (ht1 == 0x27 || ht1 == 0x3c || ht1 == 0x3e || (ht1 >= 0x29 && ht1 < 0x33))
                    h = 1;

                Set_dung_chest_locations(i, (ushort)(2 * (dsto | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x1000))));
                if (!ChestOpened(i))   // port: more than 6 chests in a mod's room
                {
                    if (h >= 0)
                    {
                        if ((dung_savegame_state_bits & kChestOpenMasks[h]) == 0)
                            return;
                        Set_dung_hdr_tag(h, 0);
                    }
                    RoomDraw_Rightwards2x2(0x149c, dst);
                }
                else
                {
                    Set_dung_chest_locations(i, 0);
                    if (h >= 0)
                        Set_dung_hdr_tag(h, 0);
                    RoomDraw_Rightwards2x2(0x14a4, dst);
                }
                break;
            }

            case 0x1b:  // Stair
            {
                Set_dung_stairs_table_1(dung_num_stairs_1 >> 1, dsto);
                dung_num_stairs_1 += 2;
                goto stair_draw_4x4_bothbgs;
            }

            case 0x1c:  // Stair [S](Layer)
            {
                Set_dung_stairs_table_2(dung_num_stairs_2 >> 1, dsto);
                dung_num_stairs_2 += 2;
                goto stair_draw_4x4_bothbgs;
            }

            stair_draw_4x4_bothbgs:
            {
                int si = 0;
                for (int j = 0; j < 4; j++)
                {
                    Set_dung_bg1(dsto + XY(0, 0), SrcPtrRead(src, si + 0)); Set_dung_bg2(dsto + XY(0, 0), SrcPtrRead(src, si + 0));
                    Set_dung_bg1(dsto + XY(0, 1), SrcPtrRead(src, si + 1)); Set_dung_bg2(dsto + XY(0, 1), SrcPtrRead(src, si + 1));
                    Set_dung_bg1(dsto + XY(0, 2), SrcPtrRead(src, si + 2)); Set_dung_bg2(dsto + XY(0, 2), SrcPtrRead(src, si + 2));
                    Set_dung_bg1(dsto + XY(0, 3), SrcPtrRead(src, si + 3)); Set_dung_bg2(dsto + XY(0, 3), SrcPtrRead(src, si + 3));
                    si += 4; dsto++;
                }
                break;
            }

            case 0x1d:  // Stair Wet [S](Layer)
            {
                Set_dung_stairs_table_2(dung_num_stairs_wet >> 1, dsto);
                dung_num_stairs_wet += 2;
                RoomDraw_4x4(src, dst);
                break;
            }

            case 0x1e:  // Staircase Going Up(Up)
            {
                Set_dung_inter_starcases(dung_num_inter_room_upnorth_straight_stairs >> 1, dsto);
                dung_num_inter_room_upnorth_straight_stairs =
                    dung_num_inter_room_upsouth_straight_stairs =
                    dung_num_inter_room_southdown_stairs =
                    dung_num_wall_downnorth_spiral_stairs =
                    dung_num_wall_downnorth_spiral_stairs_2 =
                    dung_num_inter_room_downnorth_straight_stairs =
                    dung_num_inter_room_downsouth_straight_stairs = (ushort)(dung_num_inter_room_upnorth_straight_stairs + 2);
                RoomDraw_Object_Nx4(4, src, dst);
                break;
            }

            case 0x1f:  // Staircase Going Down (Up)
            {
                Set_dung_inter_starcases(dung_num_inter_room_downnorth_straight_stairs >> 1, dsto);
                dung_num_inter_room_downnorth_straight_stairs =
                    dung_num_inter_room_downsouth_straight_stairs = (ushort)(dung_num_inter_room_downnorth_straight_stairs + 2);
                RoomDraw_Object_Nx4(4, src, dst);
                break;
            }

            case 0x20:  // Staircase Going Up (Down)
            {
                Set_dung_inter_starcases(dung_num_inter_room_upsouth_straight_stairs >> 1, dsto);
                dung_num_inter_room_upsouth_straight_stairs =
                    dung_num_inter_room_southdown_stairs =
                    dung_num_wall_downnorth_spiral_stairs =
                    dung_num_wall_downnorth_spiral_stairs_2 =
                    dung_num_inter_room_downnorth_straight_stairs =
                    dung_num_inter_room_downsouth_straight_stairs = (ushort)(dung_num_inter_room_upsouth_straight_stairs + 2);
                RoomDraw_Object_Nx4(4, src, dst);
                break;
            }

            case 0x21:  // Staircase Going Down (Down)
            {
                Set_dung_inter_starcases(dung_num_inter_room_downsouth_straight_stairs >> 1, dsto);
                dung_num_inter_room_downsouth_straight_stairs = (ushort)(dung_num_inter_room_downsouth_straight_stairs + 2);
                RoomDraw_Object_Nx4(4, src, dst);
                break;
            }

            case 0x26:  // Staircase Going Up (Lower)
            {
                i = dung_num_inter_room_upnorth_straight_stairs >> 1;
                Set_dung_inter_starcases(i, (ushort)(dsto | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x1000)));
                dung_num_inter_room_upnorth_straight_stairs =
                    dung_num_inter_room_upsouth_straight_stairs =
                    dung_num_inter_room_southdown_stairs =
                    dung_num_wall_downnorth_spiral_stairs =
                    dung_num_wall_downnorth_spiral_stairs_2 =
                    dung_num_inter_room_downnorth_straight_stairs =
                    dung_num_inter_room_downsouth_straight_stairs = (ushort)(dung_num_inter_room_upnorth_straight_stairs + 2);
                goto door26_draw;
            }

            case 0x27:  // Staircase Going Down (Lower)
            {
                i = dung_num_inter_room_downnorth_straight_stairs >> 1;
                Set_dung_inter_starcases(i, (ushort)(dsto | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x1000)));
                dung_num_inter_room_downnorth_straight_stairs =
                    dung_num_inter_room_downsouth_straight_stairs = (ushort)(dung_num_inter_room_downnorth_straight_stairs + 2);
                goto door26_draw;
            }

            door26_draw:
            {
                int si = 0;
                for (int j = 0; j < 4; j++)
                {
                    Set_dung_bg1(dsto + XY(0, 0), SrcPtrRead(src, si + 0)); Set_dung_bg2(dsto + XY(0, 0), SrcPtrRead(src, si + 0));
                    Set_dung_bg1(dsto + XY(0, 1), SrcPtrRead(src, si + 1));
                    Set_dung_bg1(dsto + XY(0, 2), SrcPtrRead(src, si + 2));
                    Set_dung_bg1(dsto + XY(0, 3), SrcPtrRead(src, si + 3));
                    si += 4; dsto++;
                }
                dsto = (ushort)(dsto + XY(-4, -4));
                Set_dung_bg2(dsto + XY(0, 0), (ushort)(Get_dung_bg2(dsto + XY(0, 0)) | 0x2000));
                Set_dung_bg2(dsto + XY(0, 1), (ushort)(Get_dung_bg2(dsto + XY(0, 1)) | 0x2000));
                Set_dung_bg2(dsto + XY(0, 2), (ushort)(Get_dung_bg2(dsto + XY(0, 2)) | 0x2000));
                Set_dung_bg2(dsto + XY(0, 3), (ushort)(Get_dung_bg2(dsto + XY(0, 3)) | 0x2000));
                break;
            }

            case 0x28:  // Staircase Going Down (Lower) variant
            {
                i = dung_num_inter_room_upsouth_straight_stairs >> 1;
                Set_dung_inter_starcases(i, (ushort)(dsto | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x1000)));
                dung_num_inter_room_upsouth_straight_stairs =
                    dung_num_inter_room_southdown_stairs =
                    dung_num_wall_downnorth_spiral_stairs =
                    dung_num_wall_downnorth_spiral_stairs_2 =
                    dung_num_inter_room_downnorth_straight_stairs =
                    dung_num_inter_room_downsouth_straight_stairs = (ushort)(dung_num_inter_room_upsouth_straight_stairs + 2);
                goto door28_draw;
            }

            case 0x29:  // Staircase Going Down (Lower) variant 2
            {
                i = dung_num_inter_room_downsouth_straight_stairs >> 1;
                Set_dung_inter_starcases(i, (ushort)(dsto | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x1000)));
                dung_num_inter_room_downsouth_straight_stairs = (ushort)(dung_num_inter_room_downsouth_straight_stairs + 2);
                goto door28_draw;
            }

            door28_draw:
            {
                int si = 0;
                for (int j = 0; j < 4; j++)
                {
                    Set_dung_bg1(dsto + XY(0, 0), SrcPtrRead(src, si + 0));
                    Set_dung_bg1(dsto + XY(0, 1), SrcPtrRead(src, si + 1));
                    Set_dung_bg1(dsto + XY(0, 2), SrcPtrRead(src, si + 2));
                    Set_dung_bg1(dsto + XY(0, 3), SrcPtrRead(src, si + 3)); Set_dung_bg2(dsto + XY(0, 3), SrcPtrRead(src, si + 3));
                    si += 4; dsto++;
                }
                dsto = (ushort)(dsto + XY(-4, 4));
                Set_dung_bg2(dsto + XY(0, 0), (ushort)(Get_dung_bg2(dsto + XY(0, 0)) | 0x2000));
                Set_dung_bg2(dsto + XY(0, 1), (ushort)(Get_dung_bg2(dsto + XY(0, 1)) | 0x2000));
                Set_dung_bg2(dsto + XY(0, 2), (ushort)(Get_dung_bg2(dsto + XY(0, 2)) | 0x2000));
                Set_dung_bg2(dsto + XY(0, 3), (ushort)(Get_dung_bg2(dsto + XY(0, 3)) | 0x2000));
                break;
            }

            case 0x2a:  // Dark Room BG2 Mask
                RoomDraw_SingleLampCone(0x514, 0x16dc);
                RoomDraw_SingleLampCone(0x554, 0x17f6);
                RoomDraw_SingleLampCone(0x1514, 0x1914);
                RoomDraw_SingleLampCone(0x1554, 0x1a2a);
                break;

            case 0x2b:  // Big gray segment
                DrawBigGraySegment(0x1010, src, dst, dsto);
                break;

            case 0x2c:  // Large Pick Up Block
                DrawBigGraySegment(0x2020, 0xe62, dst, dsto);
                DrawBigGraySegment(0x2121, 0xe6a, dst + XY(2, 0), (ushort)(dsto + XY(2, 0)));
                DrawBigGraySegment(0x2222, 0xe72, dst + XY(0, 2), (ushort)(dsto + XY(0, 2)));
                DrawBigGraySegment(0x2323, 0xe7a, dst + XY(2, 2), (ushort)(dsto + XY(2, 2)));
                break;

            case 0x2d:  // Agahnim Altar
            {
                ushort altarSrc = 0x1b4a;
                int d = dsto | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x1000);
                for (int j = 0; j < 14; j++)
                {
                    ushort v;
                    v = SrcPtrRead(altarSrc, j); Set_dung_bg2(d + 0, v); Set_dung_bg2(d + 13, (ushort)(v | 0x4000));
                    v = SrcPtrRead(altarSrc, 14 + j); Set_dung_bg2(d + 1, v); Set_dung_bg2(d + 2, v); Set_dung_bg2(d + 11, (ushort)(v ^ 0x4000)); Set_dung_bg2(d + 12, (ushort)(v ^ 0x4000));
                    v = SrcPtrRead(altarSrc, 28 + j); Set_dung_bg2(d + 3, v); Set_dung_bg2(d + 10, (ushort)(v ^ 0x4000));
                    v = SrcPtrRead(altarSrc, 42 + j); Set_dung_bg2(d + 4, v); Set_dung_bg2(d + 9, (ushort)(v ^ 0x4000));
                    v = SrcPtrRead(altarSrc, 56 + j); Set_dung_bg2(d + 5, v); Set_dung_bg2(d + 8, (ushort)(v ^ 0x4000));
                    v = SrcPtrRead(altarSrc, 70 + j); Set_dung_bg2(d + 6, v); Set_dung_bg2(d + 7, (ushort)(v ^ 0x4000));
                    d += 64;
                }
                break;
            }

            case 0x2e:  // Agahnim Room
                RoomDraw_AgahnimsWindows(dsto);
                break;

            case 0x2f:  // Pot
                RoomDraw_SinglePot(src, dst, dsto);
                break;

            case 0x30:  // ??
                DrawBigGraySegment(0x1212, src, dst, dsto);
                break;

            case 0x31:  // Big Chest
            {
                i = dung_num_chests_x2;
                Set_dung_chest_locations(i >> 1, (ushort)(dsto * 2 | 0x8000 | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x2000)));
                if (ChestOpened(i >> 1))   // port: more than 6 chests in a mod's room
                {
                    Set_dung_chest_locations(i >> 1, 0);
                    dung_num_chests_x2 = dung_num_bigkey_locks_x2 = (ushort)(i + 2);
                    RoomDraw_1x3_rightwards(4, 0x14c4, dst);
                }
                else
                {
                    dung_num_chests_x2 = dung_num_bigkey_locks_x2 = (ushort)(i + 2);
                    RoomDraw_1x3_rightwards(4, 0x14ac, dst);
                }
                break;
            }

            case 0x32:  // Big Chest Open
                RoomDraw_1x3_rightwards(4, src, dst);
                break;

            case 0x33:  // Stairs Submerged [S](layer)
            {
                if (Get_dung_hdr_tag(1) == 27)
                {
                    if ((Get_save_dung_info(dungeon_room_index) & 0x100) == 0)
                    {
                        dung_hdr_bg2_properties = 0;
                        Set_dung_stairs_table_2(dung_num_stairs_wet >> 1, dsto);
                        dung_num_stairs_wet += 2;
                        RoomDraw_4x4(src, dst);
                        break;
                    }
                    CGWSEL_copy = 2;
                    CGADSUB_copy = 0x62;
                }
                Set_dung_stairs_table_2(dung_num_inroom_upsouth_stairs_water >> 1, dsto);
                dung_num_inroom_upsouth_stairs_water += 2;
                RoomDraw_4x4(src, dst);
                break;
            }

            case 0x34: case 0x35: case 0x36: case 0x37: case 0x38: case 0x39:
                break;  // Unused

            case 0x3a: case 0x3b:  // Pipe Ride Mouth [S]
                RoomDraw_1x3_rightwards(4, src, dst);
                RoomDraw_1x3_rightwards(4, (ushort)(src + 12 * 2), dst + XY(0, 3));
                break;

            case 0x3c: case 0x3d: case 0x5c:  // Pipe Ride Mouth [E]
                RoomDraw_Object_Nx4(6, src, dst);
                break;

            case 0x47:  // Bomb Floor
                RoomDraw_BombableFloor(src, dst, dsto);
                break;

            case 0x48: case 0x66: case 0x6b: case 0x7a:  // Fake Bomb Floor
                RoomDraw_4x4(src, dst);
                break;

            case 0x4b: case 0x76: case 0x77:
                RoomDraw_1x3_rightwards(8, src, dst);
                break;

            case 0x4c:
                RoomDraw_SomeBigDecors(6, 0x1f92, dsto);
                break;

            case 0x4d: case 0x5d:  // Forge
                RoomDraw_1x3_rightwards(6, src, dst);
                break;

            case 0x54:
                RoomDraw_FortuneTellerRoom(dsto);
                break;

            case 0x55: case 0x5b:  // Water Troof
            {
                DstWrite(dst + XY(0, 0), SrcPtrRead(src, 0));
                DstWrite(dst + XY(1, 0), SrcPtrRead(src, 1));
                DstWrite(dst + XY(2, 0), SrcPtrRead(src, 2));
                for (int j = 0; j < 3; j++)
                {
                    DstWrite(dst + XY(0, 1), SrcPtrRead(src, 3));
                    DstWrite(dst + XY(1, 1), SrcPtrRead(src, 4));
                    DstWrite(dst + XY(2, 1), SrcPtrRead(src, 5));
                    dst += XY(0, 1);
                }
                DstWrite(dst + XY(0, 1), SrcPtrRead(src, 6));
                DstWrite(dst + XY(1, 1), SrcPtrRead(src, 7));
                DstWrite(dst + XY(2, 1), SrcPtrRead(src, 8));
                break;
            }

            case 0x5a:  // Plate on Table
                RoomDraw_WaterHoldingObject(2, src, dst);
                break;

            case 0x60: case 0x61:  // Left/Right Warp Door
                RoomDraw_1x3_rightwards(3, src, dst);
                RoomDraw_1x3_rightwards(3, (ushort)(src + 9 * 2), dst + XY(0, 3));
                break;

            case 0x62:  // Large decor
            {
                ushort lgSrc = 0x20f6;
                int d = dsto;
                // Write to BG1
                for (int j = 0; j < 22; j++)
                {
                    for (int k = 0; k < 11; k++)
                        Set_dung_bg1(d + XY(0, k), SrcPtrRead(lgSrc, j * 11 + k));
                    d += XY(1, 0);
                }
                d -= XY(1, 0) * 22;
                ushort lgSrc2 = 0x22da;
                for (int j = 0; j < 3; j++)
                {
                    Set_dung_bg1(d + XY(9, 11), SrcPtrRead(lgSrc2, j + 0));
                    Set_dung_bg1(d + XY(9, 12), SrcPtrRead(lgSrc2, j + 3));
                    d += XY(1, 0);
                }
                break;
            }

            case 0x69: case 0x6a: case 0x6e: case 0x6f:  // Crack Wall
                RoomDraw_Object_Nx4(3, src, dst);
                break;

            case 0x70:  // Window Light
                RoomDraw_4x4(src, dst + XY(0, 0));
                RoomDraw_4x4(0x2376, dst + XY(0, 2));
                RoomDraw_4x4(0x2396, dst + XY(0, 6));
                break;

            case 0x71:  // Floor Light Blind BG2
                if ((Get_save_dung_info(101) & 0x100) == 0) return;
                Object_Draw8x8(src, dst);
                break;

            case 0x72:  // TrinexxShell Boss Goo/Shell BG2
                if ((dung_savegame_state_bits & 0x8000) != 0) return;
                RoomDraw_SomeBigDecors(10, src, dsto);
                break;

            case 0x73:  // Entire floor is pit, Bg2 Full Mask
                RoomDraw_FloorChunks(0xe0);
                break;

            case 0x74:  // Boss Entrance
                Object_Draw8x8(src, dst);
                break;

            case 0x78:  // Triforce
                RoomDraw_4x4(src, dst);
                RoomDraw_4x4((ushort)(src + 16 * 2), dst + XY(-2, 4));
                RoomDraw_4x4((ushort)(src + 16 * 2), dst + XY(2, 4));
                break;

            case 0x7b:  // Vitreous Boss
                RoomDraw_A_Many32x32Blocks(5, src, dst);
                RoomDraw_A_Many32x32Blocks(5, src, dst + XY(0, 4));
                break;

            default:
                // Unreachable in C reference
                break;
        }
    }

    public static void RoomDraw_DrawFloors(int level_data_off)
    {
        byte[] ld = Assets.g_asset_ptrs[Assets.kDungeonRoom_idx];
        int ldBase = Assets.g_asset_offsets[Assets.kDungeonRoom_idx];
        // Copy BG2 offsets to dung_line_ptrs_row0 (g_ram+0xBF)
        // C reference: memcpy(&dung_line_ptrs_row0, kDungeon_DrawObjectOffsets_BG2, 33)
        Array.Copy(kDungeon_DrawObjectOffsets_BG2, 0, g_ram, 0xBF, 33);
        byte ft = ld[ldBase + level_data_off + dung_load_ptr_offs++];
        dung_floor_1_filler_tiles = (byte)(ft & 0xf0);
        RoomDraw_FloorChunks(dung_floor_1_filler_tiles);
        // Copy BG1 offsets to dung_line_ptrs_row0 (g_ram+0xBF)
        Array.Copy(kDungeon_DrawObjectOffsets_BG1, 0, g_ram, 0xBF, 33);
        dung_floor_2_filler_tiles = (byte)((ft & 0xf) << 4);
        RoomDraw_FloorChunks(dung_floor_2_filler_tiles);
    }

    public static void RoomDraw_FloorChunks(int src_off)
    {
        for (int i = 0; i < 4; i++)
        {
            int dst = (int)(kDungeon_QuadrantOffsets[i] / 2);
            for (int j = 0; j < 8; j++)
            {
                RoomDraw_A_Many32x32Blocks(8, src_off, dst);
                dst += XY(0, 4);
            }
        }
    }

    // ========== Size helpers ==========
    public static void RoomDraw_GetObjectSize_1to16()
    {
        dung_draw_width_indicator = (ushort)((dung_draw_width_indicator << 2 | dung_draw_height_indicator) + 1);
        dung_draw_height_indicator = 0;
    }

    public static void Object_SizeAtoAplus15(byte a)
    {
        dung_draw_width_indicator = (ushort)((dung_draw_width_indicator << 2 | dung_draw_height_indicator) + a);
        dung_draw_height_indicator = 0;
    }

    public static void RoomDraw_GetObjectSize_1to15or26()
    {
        ushort x = (ushort)(dung_draw_width_indicator << 2 | dung_draw_height_indicator);
        dung_draw_width_indicator = x != 0 ? x : (ushort)26;
    }

    public static void RoomDraw_GetObjectSize_1to15or32()
    {
        ushort x = (ushort)(dung_draw_width_indicator << 2 | dung_draw_height_indicator);
        dung_draw_width_indicator = x != 0 ? x : (ushort)32;
    }
}
