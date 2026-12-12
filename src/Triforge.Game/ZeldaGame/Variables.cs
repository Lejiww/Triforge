using System;

namespace Triforge.ZeldaGame;

/// <summary>
/// Static class providing access to SNES RAM variables.
/// All variables read/write from the shared g_ram byte array,
/// faithfully replicating the C macro-based RAM access pattern.
/// </summary>
public static partial class Ram
{
    public static byte[] g_ram = new byte[131072];
    public static byte[] sram = new byte[8192];

    // --- Scalar Properties ---
    public static byte main_module_index { get => g_ram[0x10]; set => g_ram[0x10] = value; }
    public static byte submodule_index { get => g_ram[0x11]; set => g_ram[0x11] = value; }
    public static byte nmi_boolean { get => g_ram[0x12]; set => g_ram[0x12] = value; }
    public static byte INIDISP_copy { get => g_ram[0x13]; set => g_ram[0x13] = value; }
    public static byte nmi_load_bg_from_vram { get => g_ram[0x14]; set => g_ram[0x14] = value; }
    public static byte flag_update_cgram_in_nmi { get => g_ram[0x15]; set => g_ram[0x15] = value; }
    public static byte flag_update_hud_in_nmi { get => g_ram[0x16]; set => g_ram[0x16] = value; }
    public static byte nmi_subroutine_index { get => g_ram[0x17]; set => g_ram[0x17] = value; }
    public static byte nmi_copy_packets_flag { get => g_ram[0x18]; set => g_ram[0x18] = value; }
    public static byte nmi_update_tilemap_dst { get => g_ram[0x19]; set => g_ram[0x19] = value; }
    public static byte frame_counter { get => g_ram[0x1A]; set => g_ram[0x1A] = value; }
    public static byte player_is_indoors { get => g_ram[0x1B]; set => g_ram[0x1B] = value; }
    public static byte TM_copy { get => g_ram[0x1C]; set => g_ram[0x1C] = value; }
    public static byte TS_copy { get => g_ram[0x1D]; set => g_ram[0x1D] = value; }
    public static byte TMW_copy { get => g_ram[0x1E]; set => g_ram[0x1E] = value; }
    public static byte TSW_copy { get => g_ram[0x1F]; set => g_ram[0x1F] = value; }
    public static ushort link_y_coord { get => BitConverter.ToUInt16(g_ram, 0x20); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x20); }
    public static ushort link_x_coord { get => BitConverter.ToUInt16(g_ram, 0x22); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x22); }
    public static ushort link_z_coord { get => BitConverter.ToUInt16(g_ram, 0x24); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x24); }
    public static byte link_direction_last { get => g_ram[0x26]; set => g_ram[0x26] = value; }
    public static byte link_actual_vel_y { get => g_ram[0x27]; set => g_ram[0x27] = value; }
    public static byte link_actual_vel_x { get => g_ram[0x28]; set => g_ram[0x28] = value; }
    public static byte link_actual_vel_z { get => g_ram[0x29]; set => g_ram[0x29] = value; }
    public static byte link_subpixel_y { get => g_ram[0x2A]; set => g_ram[0x2A] = value; }
    public static byte link_subpixel_x { get => g_ram[0x2B]; set => g_ram[0x2B] = value; }
    public static byte link_subpixel_z { get => g_ram[0x2C]; set => g_ram[0x2C] = value; }
    public static byte link_counter_var1 { get => g_ram[0x2D]; set => g_ram[0x2D] = value; }
    public static byte link_animation_steps { get => g_ram[0x2E]; set => g_ram[0x2E] = value; }
    public static byte link_direction_facing { get => g_ram[0x2F]; set => g_ram[0x2F] = value; }
    public static byte link_y_vel { get => g_ram[0x30]; set => g_ram[0x30] = value; }
    public static byte link_x_vel { get => g_ram[0x31]; set => g_ram[0x31] = value; }
    public static ushort link_y_coord_original { get => BitConverter.ToUInt16(g_ram, 0x32); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x32); }
    public static byte byte_7E0034 { get => g_ram[0x34]; set => g_ram[0x34] = value; }
    public static byte byte_7E0035 { get => g_ram[0x35]; set => g_ram[0x35] = value; }
    public static ushort tiledetect_diagonal_tile { get => BitConverter.ToUInt16(g_ram, 0x38); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x38); }
    public static byte button_mask_b_y { get => g_ram[0x3A]; set => g_ram[0x3A] = value; }
    public static byte bitfield_for_a_button { get => g_ram[0x3B]; set => g_ram[0x3B] = value; }
    public static byte button_b_frames { get => g_ram[0x3C]; set => g_ram[0x3C] = value; }
    public static byte link_delay_timer_spin_attack { get => g_ram[0x3D]; set => g_ram[0x3D] = value; }
    public static byte link_y_coord_safe_return_lo { get => g_ram[0x3E]; set => g_ram[0x3E] = value; }
    public static byte link_x_coord_safe_return_lo { get => g_ram[0x3F]; set => g_ram[0x3F] = value; }
    public static byte link_y_coord_safe_return_hi { get => g_ram[0x40]; set => g_ram[0x40] = value; }
    public static byte link_x_coord_safe_return_hi { get => g_ram[0x41]; set => g_ram[0x41] = value; }
    public static byte link_direction_mask_a { get => g_ram[0x42]; set => g_ram[0x42] = value; }
    public static byte link_direction_mask_b { get => g_ram[0x43]; set => g_ram[0x43] = value; }
    public static byte player_oam_y_offset { get => g_ram[0x44]; set => g_ram[0x44] = value; }
    public static byte player_oam_x_offset { get => g_ram[0x45]; set => g_ram[0x45] = value; }
    public static byte link_incapacitated_timer { get => g_ram[0x46]; set => g_ram[0x46] = value; }
    public static byte set_when_damaging_enemies { get => g_ram[0x47]; set => g_ram[0x47] = value; }
    public static byte bitmask_of_dragstate { get => g_ram[0x48]; set => g_ram[0x48] = value; }
    public static ushort force_move_any_direction { get => BitConverter.ToUInt16(g_ram, 0x49); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x49); }
    public static byte link_visibility_status { get => g_ram[0x4B]; set => g_ram[0x4B] = value; }
    public static byte cape_decrement_counter { get => g_ram[0x4C]; set => g_ram[0x4C] = value; }
    public static byte link_auxiliary_state { get => g_ram[0x4D]; set => g_ram[0x4D] = value; }
    public static byte byte_7E004E { get => g_ram[0x4E]; set => g_ram[0x4E] = value; }
    public static byte index_of_dashing_sfx { get => g_ram[0x4F]; set => g_ram[0x4F] = value; }
    public static byte link_cant_change_direction { get => g_ram[0x50]; set => g_ram[0x50] = value; }
    public static byte link_cape_mode { get => g_ram[0x55]; set => g_ram[0x55] = value; }
    public static byte link_is_bunny { get => g_ram[0x56]; set => g_ram[0x56] = value; }
    public static byte link_speed_modifier { get => g_ram[0x57]; set => g_ram[0x57] = value; }
    public static byte tiledetect_stair_tile { get => g_ram[0x58]; set => g_ram[0x58] = value; }
    public static byte tiledetect_pit_tile { get => g_ram[0x59]; set => g_ram[0x59] = value; }
    public static byte link_this_controls_sprite_oam { get => g_ram[0x5A]; set => g_ram[0x5A] = value; }
    public static byte player_near_pit_state { get => g_ram[0x5B]; set => g_ram[0x5B] = value; }
    public static byte byte_7E005C { get => g_ram[0x5C]; set => g_ram[0x5C] = value; }
    public static byte link_player_handler_state { get => g_ram[0x5D]; set => g_ram[0x5D] = value; }
    public static byte link_speed_setting { get => g_ram[0x5E]; set => g_ram[0x5E] = value; }
    public static ushort tiledetect_var2 { get => BitConverter.ToUInt16(g_ram, 0x5F); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x5F); }
    public static byte gravestone_push_timeout { get => g_ram[0x61]; set => g_ram[0x61] = value; }
    public static ushort tiledetect_var1 { get => BitConverter.ToUInt16(g_ram, 0x62); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x62); }
    public static ushort oam_priority_value { get => BitConverter.ToUInt16(g_ram, 0x64); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x64); }
    public static byte link_last_direction_moved_towards { get => g_ram[0x66]; set => g_ram[0x66] = value; }
    public static byte link_direction { get => g_ram[0x67]; set => g_ram[0x67] = value; }
    public static byte link_y_page_movement_delta { get => g_ram[0x68]; set => g_ram[0x68] = value; }
    public static byte link_x_page_movement_delta { get => g_ram[0x69]; set => g_ram[0x69] = value; }
    public static byte link_num_orthogonal_directions { get => g_ram[0x6A]; set => g_ram[0x6A] = value; }
    public static byte link_moving_against_diag_tile { get => g_ram[0x6B]; set => g_ram[0x6B] = value; }
    public static byte is_standing_in_doorway { get => g_ram[0x6C]; set => g_ram[0x6C] = value; }
    public static byte moving_against_diag_deadlocked { get => g_ram[0x6D]; set => g_ram[0x6D] = value; }
    public static ushort tiledetect_diag_state { get => BitConverter.ToUInt16(g_ram, 0x6E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x6E); }
    public static byte byte_7E0071 { get => g_ram[0x71]; set => g_ram[0x71] = value; }
    public static byte scratch_b { get => g_ram[0x72]; set => g_ram[0x72] = value; }
    public static byte scratch_a { get => g_ram[0x73]; set => g_ram[0x73] = value; }
    public static byte scratch_c { get => g_ram[0x74]; set => g_ram[0x74] = value; }
    public static byte scratch_d { get => g_ram[0x75]; set => g_ram[0x75] = value; }
    public static ushort index_of_interacting_tile { get => BitConverter.ToUInt16(g_ram, 0x76); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x76); }
    public static byte allow_scroll_z { get => g_ram[0x78]; set => g_ram[0x78] = value; }
    public static byte link_spin_attack_step_counter { get => g_ram[0x79]; set => g_ram[0x79] = value; }
    public static byte last_light_vs_dark_world { get => g_ram[0x7B]; set => g_ram[0x7B] = value; }
    public static ushort word_7E007E { get => BitConverter.ToUInt16(g_ram, 0x7E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x7E); }
    public static ushort map16_load_src_off { get => BitConverter.ToUInt16(g_ram, 0x84); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x84); }
    public static ushort map16_load_dst_off { get => BitConverter.ToUInt16(g_ram, 0x86); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x86); }
    public static ushort map16_load_var2 { get => BitConverter.ToUInt16(g_ram, 0x88); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x88); }
    public static ushort overworld_screen_index { get => BitConverter.ToUInt16(g_ram, 0x8A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x8A); }
    public static ushort overlay_index { get => BitConverter.ToUInt16(g_ram, 0x8C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x8C); }
    public static ushort oam_cur_ptr { get => BitConverter.ToUInt16(g_ram, 0x90); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x90); }
    public static ushort oam_ext_cur_ptr { get => BitConverter.ToUInt16(g_ram, 0x92); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x92); }
    public static byte BGMODE_copy { get => g_ram[0x94]; set => g_ram[0x94] = value; }
    public static byte MOSAIC_copy { get => g_ram[0x95]; set => g_ram[0x95] = value; }
    public static byte W12SEL_copy { get => g_ram[0x96]; set => g_ram[0x96] = value; }
    public static byte W34SEL_copy { get => g_ram[0x97]; set => g_ram[0x97] = value; }
    public static byte WOBJSEL_copy { get => g_ram[0x98]; set => g_ram[0x98] = value; }
    public static byte CGWSEL_copy { get => g_ram[0x99]; set => g_ram[0x99] = value; }
    public static byte CGADSUB_copy { get => g_ram[0x9A]; set => g_ram[0x9A] = value; }
    public static byte HDMAEN_copy { get => g_ram[0x9B]; set => g_ram[0x9B] = value; }
    public static byte COLDATA_copy0 { get => g_ram[0x9C]; set => g_ram[0x9C] = value; }
    public static byte COLDATA_copy1 { get => g_ram[0x9D]; set => g_ram[0x9D] = value; }
    public static byte COLDATA_copy2 { get => g_ram[0x9E]; set => g_ram[0x9E] = value; }
    public static ushort dungeon_room_index { get => BitConverter.ToUInt16(g_ram, 0xA0); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xA0); }
    public static ushort dungeon_room_index_prev { get => BitConverter.ToUInt16(g_ram, 0xA2); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xA2); }
    public static byte dung_cur_floor { get => g_ram[0xA4]; set => g_ram[0xA4] = value; }
    public static byte quadrant_fullsize_x { get => g_ram[0xA6]; set => g_ram[0xA6] = value; }
    public static byte quadrant_fullsize_y { get => g_ram[0xA7]; set => g_ram[0xA7] = value; }
    public static byte composite_of_layout_and_quadrant { get => g_ram[0xA8]; set => g_ram[0xA8] = value; }
    public static byte link_quadrant_x { get => g_ram[0xA9]; set => g_ram[0xA9] = value; }
    public static byte link_quadrant_y { get => g_ram[0xAA]; set => g_ram[0xAA] = value; }
    public static byte dung_hdr_collision_2 { get => g_ram[0xAD]; set => g_ram[0xAD] = value; }
    public static byte subsubmodule_index { get => g_ram[0xB0]; set => g_ram[0xB0] = value; }
    public static byte subsubmodule_index_PADDING { get => g_ram[0xB1]; set => g_ram[0xB1] = value; }
    public static ushort dung_draw_width_indicator { get => BitConverter.ToUInt16(g_ram, 0xB2); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xB2); }
    public static ushort dung_draw_height_indicator { get => BitConverter.ToUInt16(g_ram, 0xB4); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xB4); }
    public static ushort dung_load_ptr { get => BitConverter.ToUInt16(g_ram, 0xB7); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xB7); }
    public static byte dung_load_ptr_bank { get => g_ram[0xB9]; set => g_ram[0xB9] = value; }
    public static ushort dung_load_ptr_offs { get => BitConverter.ToUInt16(g_ram, 0xBA); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xBA); }
    public static ushort hud_tmp1 { get => BitConverter.ToUInt16(g_ram, 0xBD); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xBD); }
    public static byte some_menu_ctr { get => g_ram[0xc8]; set => g_ram[0xc8] = value; }
    public static ushort dung_line_ptrs_row3 { get => BitConverter.ToUInt16(g_ram, 0xDA); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xDA); }
    public static ushort dung_line_ptrs_row4 { get => BitConverter.ToUInt16(g_ram, 0xDD); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xDD); }
    public static ushort BG1HOFS_copy2 { get => BitConverter.ToUInt16(g_ram, 0xE0); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xE0); }
    public static ushort BG2HOFS_copy2 { get => BitConverter.ToUInt16(g_ram, 0xE2); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xE2); }
    public static ushort BG3HOFS_copy2 { get => BitConverter.ToUInt16(g_ram, 0xE4); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xE4); }
    public static ushort BG1VOFS_copy2 { get => BitConverter.ToUInt16(g_ram, 0xE6); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xE6); }
    public static ushort BG2VOFS_copy2 { get => BitConverter.ToUInt16(g_ram, 0xE8); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xE8); }
    public static ushort BG3VOFS_copy2 { get => BitConverter.ToUInt16(g_ram, 0xEA); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xEA); }
    public static ushort tilemap_location_calc_mask { get => BitConverter.ToUInt16(g_ram, 0xEC); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xEC); }
    public static byte link_is_on_lower_level { get => g_ram[0xEE]; set => g_ram[0xEE] = value; }
    public static byte room_transitioning_flags { get => g_ram[0xEF]; set => g_ram[0xEF] = value; }
    public static byte joypad1H_last { get => g_ram[0xF0]; set => g_ram[0xF0] = value; }
    public static byte joypad1L_last { get => g_ram[0xF2]; set => g_ram[0xF2] = value; }
    public static byte filtered_joypad_H { get => g_ram[0xF4]; set => g_ram[0xF4] = value; }
    public static byte filtered_joypad_L { get => g_ram[0xF6]; set => g_ram[0xF6] = value; }
    public static byte joypad1H_last2 { get => g_ram[0xF8]; set => g_ram[0xF8] = value; }
    public static byte byte_7E00F9 { get => g_ram[0xF9]; set => g_ram[0xF9] = value; }
    public static byte joypad1L_last2 { get => g_ram[0xFA]; set => g_ram[0xFA] = value; }
    public static ushort dung_unk2 { get => BitConverter.ToUInt16(g_ram, 0xFC); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xFC); }
    public static byte virq_trigger { get => g_ram[0xFF]; set => g_ram[0xFF] = value; }
    public static ushort link_dma_graphics_index { get => BitConverter.ToUInt16(g_ram, 0x100); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x100); }
    public static ushort link_dma_var1 { get => BitConverter.ToUInt16(g_ram, 0x102); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x102); }
    public static ushort link_dma_var2 { get => BitConverter.ToUInt16(g_ram, 0x104); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x104); }
    public static byte link_dma_var3 { get => g_ram[0x107]; set => g_ram[0x107] = value; }
    public static byte link_dma_var4 { get => g_ram[0x108]; set => g_ram[0x108] = value; }
    public static byte link_dma_var5 { get => g_ram[0x109]; set => g_ram[0x109] = value; }
    public static byte death_var5 { get => g_ram[0x10A]; set => g_ram[0x10A] = value; }
    public static byte saved_module_for_menu { get => g_ram[0x10C]; set => g_ram[0x10C] = value; }
    public static byte which_entrance { get => g_ram[0x10E]; set { g_ram[0x10E] = value; RoomStore.EntranceHi = 0; } }   // port: entrance ids past 255 (mods)
    public static byte byte_7E010F { get => g_ram[0x10F]; set => g_ram[0x10F] = value; }
    public static ushort dung_index_x3 { get => BitConverter.ToUInt16(g_ram, 0x110); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x110); }
    public static byte flag_custom_spell_anim_active { get => g_ram[0x112]; set => g_ram[0x112] = value; }
    public static byte link_tile_below { get => g_ram[0x114]; set => g_ram[0x114] = value; }
    public static byte link_tile_below_PADDING { get => g_ram[0x115]; set => g_ram[0x115] = value; }
    public static ushort nmi_load_target_addr { get => BitConverter.ToUInt16(g_ram, 0x116); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x116); }
    public static ushort nmi_update_tilemap_src { get => BitConverter.ToUInt16(g_ram, 0x118); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x118); }
    public static ushort bg1_x_offset { get => BitConverter.ToUInt16(g_ram, 0x11A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x11A); }
    public static ushort bg1_y_offset { get => BitConverter.ToUInt16(g_ram, 0x11C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x11C); }
    public static ushort BG2HOFS_copy { get => BitConverter.ToUInt16(g_ram, 0x11E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x11E); }
    public static ushort BG1HOFS_copy { get => BitConverter.ToUInt16(g_ram, 0x120); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x120); }
    public static ushort BG2VOFS_copy { get => BitConverter.ToUInt16(g_ram, 0x122); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x122); }
    public static ushort BG1VOFS_copy { get => BitConverter.ToUInt16(g_ram, 0x124); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x124); }
    public static byte transition_counter { get => g_ram[0x126]; set => g_ram[0x126] = value; }
    public static byte irq_flag { get => g_ram[0x128]; set => g_ram[0x128] = value; }
    public static byte is_nmi_thread_active { get => g_ram[0x12A]; set => g_ram[0x12A] = value; }
    public static byte music_control { get => g_ram[0x12C]; set => g_ram[0x12C] = value; }
    public static byte sound_effect_ambient { get => g_ram[0x12D]; set => g_ram[0x12D] = value; }
    public static byte sound_effect_1 { get => g_ram[0x12E]; set => g_ram[0x12E] = value; }
    public static byte sound_effect_2 { get => g_ram[0x12F]; set => g_ram[0x12F] = value; }
    public static byte music_unk1 { get => g_ram[0x130]; set => g_ram[0x130] = value; }
    public static byte sound_effect_ambient_last { get => g_ram[0x131]; set => g_ram[0x131] = value; }
    public static byte queued_music_control { get => g_ram[0x132]; set => g_ram[0x132] = value; }
    public static byte last_music_control { get => g_ram[0x133]; set => g_ram[0x133] = value; }
    public static ushort animated_tile_vram_addr { get => BitConverter.ToUInt16(g_ram, 0x134); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x134); }
    public static byte flag_which_music_type { get => g_ram[0x136]; set => g_ram[0x136] = value; }
    public static ushort stk_return_addr { get => BitConverter.ToUInt16(g_ram, 0x1FE); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1FE); }
    public static byte overworld_map_state { get => g_ram[0x200]; set => g_ram[0x200] = value; }
    public static byte hud_cur_item { get => g_ram[0x202]; set => g_ram[0x202] = value; }
    public static byte hud_var1 { get => g_ram[0x204]; set => g_ram[0x204] = value; }
    public static byte bottle_menu_expand_row { get => g_ram[0x205]; set => g_ram[0x205] = value; }
    public static byte byte_7E0206 { get => g_ram[0x206]; set => g_ram[0x206] = value; }
    public static byte timer_for_flashing_circle { get => g_ram[0x207]; set => g_ram[0x207] = value; }
    public static byte animate_heart_refill_countdown { get => g_ram[0x208]; set => g_ram[0x208] = value; }
    public static byte animate_heart_refill_countdown_subpos { get => g_ram[0x209]; set => g_ram[0x209] = value; }
    public static byte is_doing_heart_animation { get => g_ram[0x20A]; set => g_ram[0x20A] = value; }
    public static byte link_debug_value_1 { get => g_ram[0x20B]; set => g_ram[0x20B] = value; }
    public static byte dungmap_init_state { get => g_ram[0x20D]; set => g_ram[0x20D] = value; }
    public static ushort dungmap_cur_floor { get => BitConverter.ToUInt16(g_ram, 0x20E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x20E); }
    public static byte dungmap_var2 { get => g_ram[0x210]; set => g_ram[0x210] = value; }
    public static ushort dungmap_idx { get => BitConverter.ToUInt16(g_ram, 0x211); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x211); }
    public static ushort dungmap_var4 { get => BitConverter.ToUInt16(g_ram, 0x213); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x213); }
    public static ushort dungmap_var3 { get => BitConverter.ToUInt16(g_ram, 0x215); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x215); }
    public static ushort dungmap_var5 { get => BitConverter.ToUInt16(g_ram, 0x217); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x217); }
    public static ushort word_7E0219 { get => BitConverter.ToUInt16(g_ram, 0x219); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x219); }
    public static ushort word_7E021D { get => BitConverter.ToUInt16(g_ram, 0x21D); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x21D); }
    public static ushort word_7E021F { get => BitConverter.ToUInt16(g_ram, 0x21F); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x21F); }
    public static ushort word_7E0221 { get => BitConverter.ToUInt16(g_ram, 0x221); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x221); }
    public static byte byte_7E0223 { get => g_ram[0x223]; set => g_ram[0x223] = value; }
    public static ushort tiledetect_inroom_staircase { get => BitConverter.ToUInt16(g_ram, 0x2C0); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x2C0); }
    public static byte byte_7E02C2 { get => g_ram[0x2C2]; set => g_ram[0x2C2] = value; }
    public static byte pushedblocks_some_index { get => g_ram[0x2C3]; set => g_ram[0x2C3] = value; }
    public static byte pushedblocks_maybe_timeout { get => g_ram[0x2C4]; set => g_ram[0x2C4] = value; }
    public static byte byte_7E02C5 { get => g_ram[0x2C5]; set => g_ram[0x2C5] = value; }
    public static byte link_recoilmode_timer { get => g_ram[0x2C6]; set => g_ram[0x2C6] = value; }
    public static byte link_actual_vel_z_copy { get => g_ram[0x2C7]; set => g_ram[0x2C7] = value; }
    public static byte byte_7E02C9 { get => g_ram[0x2C9]; set => g_ram[0x2C9] = value; }
    public static byte fallhole_var2 { get => g_ram[0x2CA]; set => g_ram[0x2CA] = value; }
    public static byte swimming_countdown { get => g_ram[0x2CB]; set => g_ram[0x2CB] = value; }
    public static byte byte_7E02CC { get => g_ram[0x2CC]; set => g_ram[0x2CC] = value; }
    public static ushort word_7E02CD { get => BitConverter.ToUInt16(g_ram, 0x2CD); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x2CD); }
    public static byte tagalong_var2 { get => g_ram[0x2CF]; set => g_ram[0x2CF] = value; }
    public static byte tagalong_var3 { get => g_ram[0x2D0]; set => g_ram[0x2D0] = value; }
    public static byte tagalong_var7 { get => g_ram[0x2D1]; set => g_ram[0x2D1] = value; }
    public static byte timer_tagalong_reacquire { get => g_ram[0x2D2]; set => g_ram[0x2D2] = value; }
    public static byte tagalong_var1 { get => g_ram[0x2D3]; set => g_ram[0x2D3] = value; }
    public static byte byte_7E02D4 { get => g_ram[0x2D4]; set => g_ram[0x2D4] = value; }
    public static byte tagalong_var4 { get => g_ram[0x2D6]; set => g_ram[0x2D6] = value; }
    public static byte byte_7E02D7 { get => g_ram[0x2D7]; set => g_ram[0x2D7] = value; }
    public static byte link_receiveitem_index { get => g_ram[0x2D8]; set => g_ram[0x2D8] = value; }
    public static byte link_receiveitem_var1 { get => g_ram[0x2D9]; set => g_ram[0x2D9] = value; }
    public static byte link_pose_for_item { get => g_ram[0x2DA]; set => g_ram[0x2DA] = value; }
    public static byte link_triggered_by_whirlpool_sprite { get => g_ram[0x2DB]; set => g_ram[0x2DB] = value; }
    public static ushort link_x_coord_copy { get => BitConverter.ToUInt16(g_ram, 0x2DC); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x2DC); }
    public static ushort link_y_coord_copy { get => BitConverter.ToUInt16(g_ram, 0x2DE); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x2DE); }
    public static byte link_is_bunny_mirror { get => g_ram[0x2E0]; set => g_ram[0x2E0] = value; }
    public static byte link_is_transforming { get => g_ram[0x2E1]; set => g_ram[0x2E1] = value; }
    public static byte link_bunny_transform_timer { get => g_ram[0x2E2]; set => g_ram[0x2E2] = value; }
    public static byte link_sword_delay_timer { get => g_ram[0x2E3]; set => g_ram[0x2E3] = value; }
    public static byte flag_is_link_immobilized { get => g_ram[0x2E4]; set => g_ram[0x2E4] = value; }
    public static ushort tiledetect_chest { get => BitConverter.ToUInt16(g_ram, 0x2E5); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x2E5); }
    public static byte tiledetect_key_lock_gravestones { get => g_ram[0x2E7]; set => g_ram[0x2E7] = value; }
    public static byte bitfield_spike_cactus_tiles { get => g_ram[0x2E8]; set => g_ram[0x2E8] = value; }
    public static byte item_receipt_method { get => g_ram[0x2E9]; set => g_ram[0x2E9] = value; }
    public static ushort tiledetect_tile_type { get => BitConverter.ToUInt16(g_ram, 0x2EA); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x2EA); }
    public static byte flag_is_ancilla_to_pick_up { get => g_ram[0x2EC]; set => g_ram[0x2EC] = value; }
    public static byte byte_7E02ED { get => g_ram[0x2ED]; set => g_ram[0x2ED] = value; }
    public static byte tiledetect_spike_floor_and_tile_triggers { get => g_ram[0x2EE]; set => g_ram[0x2EE] = value; }
    public static byte bitmask_for_dashable_tiles { get => g_ram[0x2EF]; set => g_ram[0x2EF] = value; }
    public static byte byte_7E02F0 { get => g_ram[0x2F0]; set => g_ram[0x2F0] = value; }
    public static byte link_dash_ctr { get => g_ram[0x2F1]; set => g_ram[0x2F1] = value; }
    public static byte tagalong_event_flags { get => g_ram[0x2F2]; set => g_ram[0x2F2] = value; }
    public static byte byte_7E02F3 { get => g_ram[0x2F3]; set => g_ram[0x2F3] = value; }
    public static byte flag_is_sprite_to_pick_up_cached { get => g_ram[0x2F4]; set => g_ram[0x2F4] = value; }
    public static byte player_on_somaria_platform { get => g_ram[0x2F5]; set => g_ram[0x2F5] = value; }
    public static ushort tiledetect_misc_tiles { get => BitConverter.ToUInt16(g_ram, 0x2F6); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x2F6); }
    public static byte link_want_make_noise_when_dashed { get => g_ram[0x2F8]; set => g_ram[0x2F8] = value; }
    public static byte tagalong_var5 { get => g_ram[0x2F9]; set => g_ram[0x2F9] = value; }
    public static byte link_is_near_moveable_statue { get => g_ram[0x2FA]; set => g_ram[0x2FA] = value; }
    public static byte player_handler_timer { get => g_ram[0x300]; set => g_ram[0x300] = value; }
    public static byte link_item_in_hand { get => g_ram[0x301]; set => g_ram[0x301] = value; }
    public static byte fallhole_var1 { get => g_ram[0x302]; set => g_ram[0x302] = value; }
    public static byte current_item_y { get => g_ram[0x303]; set => g_ram[0x303] = value; }
    public static byte current_item_active { get => g_ram[0x304]; set => g_ram[0x304] = value; }
    public static byte debug_var2 { get => g_ram[0x305]; set => g_ram[0x305] = value; }
    public static byte unused_2 { get => g_ram[0x306]; set => g_ram[0x306] = value; }
    public static byte eq_selected_rod { get => g_ram[0x307]; set => g_ram[0x307] = value; }
    public static byte link_state_bits { get => g_ram[0x308]; set => g_ram[0x308] = value; }
    public static byte link_picking_throw_state { get => g_ram[0x309]; set => g_ram[0x309] = value; }
    public static byte some_animation_timer_steps { get => g_ram[0x30A]; set => g_ram[0x30A] = value; }
    public static byte some_animation_timer { get => g_ram[0x30B]; set => g_ram[0x30B] = value; }
    public static byte link_var30d { get => g_ram[0x30D]; set => g_ram[0x30D] = value; }
    public static byte link_var30e { get => g_ram[0x30E]; set => g_ram[0x30E] = value; }
    public static ushort dung_floor_y_vel { get => BitConverter.ToUInt16(g_ram, 0x310); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x310); }
    public static ushort dung_floor_x_vel { get => BitConverter.ToUInt16(g_ram, 0x312); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x312); }
    public static byte flag_is_sprite_to_pick_up { get => g_ram[0x314]; set => g_ram[0x314] = value; }
    public static byte tile_coll_flag { get => g_ram[0x315]; set => g_ram[0x315] = value; }
    public static byte byte_7E0316 { get => g_ram[0x316]; set => g_ram[0x316] = value; }
    public static byte byte_7E0317 { get => g_ram[0x317]; set => g_ram[0x317] = value; }
    public static ushort related_to_moving_floor_y { get => BitConverter.ToUInt16(g_ram, 0x318); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x318); }
    public static ushort related_to_moving_floor_x { get => BitConverter.ToUInt16(g_ram, 0x31A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x31A); }
    public static byte state_for_spin_attack { get => g_ram[0x31C]; set => g_ram[0x31C] = value; }
    public static byte step_counter_for_spin_attack { get => g_ram[0x31D]; set => g_ram[0x31D] = value; }
    public static byte link_spin_offsets { get => g_ram[0x31E]; set => g_ram[0x31E] = value; }
    public static byte countdown_for_blink { get => g_ram[0x31F]; set => g_ram[0x31F] = value; }
    public static ushort tiledetect_moving_floor_tiles { get => BitConverter.ToUInt16(g_ram, 0x320); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x320); }
    public static byte byte_7E0322 { get => g_ram[0x322]; set => g_ram[0x322] = value; }
    public static byte link_direction_facing_mirror { get => g_ram[0x323]; set => g_ram[0x323] = value; }
    public static byte byte_7E0324 { get => g_ram[0x324]; set => g_ram[0x324] = value; }
    public static byte byte_7E0325 { get => g_ram[0x325]; set => g_ram[0x325] = value; }
    public static byte link_maybe_swim_faster { get => g_ram[0x32A]; set => g_ram[0x32A] = value; }
    public static byte byte_7E0333 { get => g_ram[0x333]; set => g_ram[0x333] = value; }
    public static byte link_some_direction_bits { get => g_ram[0x340]; set => g_ram[0x340] = value; }
    public static ushort tiledetect_deepwater { get => BitConverter.ToUInt16(g_ram, 0x341); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x341); }
    public static ushort tiledetect_normal_tiles { get => BitConverter.ToUInt16(g_ram, 0x343); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x343); }
    public static byte link_is_in_deep_water { get => g_ram[0x345]; set => g_ram[0x345] = value; }
    public static ushort link_palette_bits_of_oam { get => BitConverter.ToUInt16(g_ram, 0x346); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x346); }
    public static ushort tiledetect_icy_floor { get => BitConverter.ToUInt16(g_ram, 0x348); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x348); }
    public static byte link_flag_moving { get => g_ram[0x34A]; set => g_ram[0x34A] = value; }
    public static byte eq_debug_variable { get => g_ram[0x34B]; set => g_ram[0x34B] = value; }
    public static ushort tiledetect_water_staircase { get => BitConverter.ToUInt16(g_ram, 0x34C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x34C); }
    public static byte byte_7E034E { get => g_ram[0x34E]; set => g_ram[0x34E] = value; }
    public static byte link_swim_hard_stroke { get => g_ram[0x34F]; set => g_ram[0x34F] = value; }
    public static byte link_debug_value_2 { get => g_ram[0x350]; set => g_ram[0x350] = value; }
    public static byte draw_water_ripples_or_grass { get => g_ram[0x351]; set => g_ram[0x351] = value; }
    public static ushort sort_sprites_offset_into_oam_buffer { get => BitConverter.ToUInt16(g_ram, 0x352); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x352); }
    public static byte value_computed_for_player_oam { get => g_ram[0x354]; set => g_ram[0x354] = value; }
    public static byte secondary_water_grass_timer { get => g_ram[0x355]; set => g_ram[0x355] = value; }
    public static byte primary_water_grass_timer { get => g_ram[0x356]; set => g_ram[0x356] = value; }
    public static ushort tiledetect_thick_grass { get => BitConverter.ToUInt16(g_ram, 0x357); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x357); }
    public static ushort tiledetect_shallow_water { get => BitConverter.ToUInt16(g_ram, 0x359); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x359); }
    public static ushort tiledetect_destruction_aftermath { get => BitConverter.ToUInt16(g_ram, 0x35B); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x35B); }
    public static ushort oam_priority_value_2 { get => BitConverter.ToUInt16(g_ram, 0x35D); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x35D); }
    public static byte flag_for_boomerang_in_place { get => g_ram[0x35F]; set => g_ram[0x35F] = value; }
    public static byte link_electrocute_on_touch { get => g_ram[0x360]; set => g_ram[0x360] = value; }
    public static byte link_actual_vel_z_mirror { get => g_ram[0x362]; set => g_ram[0x362] = value; }
    public static byte link_actual_vel_z_copy_mirror { get => g_ram[0x363]; set => g_ram[0x363] = value; }
    public static ushort link_z_coord_mirror { get => BitConverter.ToUInt16(g_ram, 0x364); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x364); }
    public static ushort tiledetect_read_something { get => BitConverter.ToUInt16(g_ram, 0x366); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x366); }
    public static byte interacting_with_liftable_tile_x1 { get => g_ram[0x368]; set => g_ram[0x368] = value; }
    public static byte interacting_with_liftable_tile_x1b { get => g_ram[0x369]; set => g_ram[0x369] = value; }
    public static byte interacting_with_liftable_tile_x2 { get => g_ram[0x36A]; set => g_ram[0x36A] = value; }
    public static byte player_unk1 { get => g_ram[0x36B]; set => g_ram[0x36B] = value; }
    public static byte tile_action_index { get => g_ram[0x36C]; set => g_ram[0x36C] = value; }
    public static byte tiledetect_vertical_ledge { get => g_ram[0x36D]; set => g_ram[0x36D] = value; }
    public static byte detection_of_ledge_tiles_horiz_uphoriz { get => g_ram[0x36E]; set => g_ram[0x36E] = value; }
    public static byte tiledetect_ledges_down_leftright { get => g_ram[0x36F]; set => g_ram[0x36F] = value; }
    public static byte detection_of_unknown_tile_types { get => g_ram[0x370]; set => g_ram[0x370] = value; }
    public static byte link_timer_push_get_tired { get => g_ram[0x371]; set => g_ram[0x371] = value; }
    public static byte link_is_running { get => g_ram[0x372]; set => g_ram[0x372] = value; }
    public static byte link_give_damage { get => g_ram[0x373]; set => g_ram[0x373] = value; }
    public static byte link_countdown_for_dash { get => g_ram[0x374]; set => g_ram[0x374] = value; }
    public static byte link_timer_jump_ledge { get => g_ram[0x375]; set => g_ram[0x375] = value; }
    public static byte link_grabbing_wall { get => g_ram[0x376]; set => g_ram[0x376] = value; }
    public static byte link_unk_master_sword { get => g_ram[0x377]; set => g_ram[0x377] = value; }
    public static byte countdown_timer_for_staircases { get => g_ram[0x378]; set => g_ram[0x378] = value; }
    public static byte byte_7E0379 { get => g_ram[0x379]; set => g_ram[0x379] = value; }
    public static byte link_position_mode { get => g_ram[0x37A]; set => g_ram[0x37A] = value; }
    public static byte link_disable_sprite_damage { get => g_ram[0x37B]; set => g_ram[0x37B] = value; }
    public static byte player_sleep_in_bed_state { get => g_ram[0x37C]; set => g_ram[0x37C] = value; }
    public static byte link_pose_during_opening { get => g_ram[0x37D]; set => g_ram[0x37D] = value; }
    public static byte related_to_hookshot { get => g_ram[0x37E]; set => g_ram[0x37E] = value; }
    public static byte cheatWalkThroughWalls { get => g_ram[0x37F]; set => g_ram[0x37F] = value; }
    public static ushort boomerang_temp_y { get => BitConverter.ToUInt16(g_ram, 0x399); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x399); }
    public static ushort boomerang_temp_x { get => BitConverter.ToUInt16(g_ram, 0x39B); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x39B); }
    public static byte hookshot_effect_index { get => g_ram[0x39D]; set => g_ram[0x39D] = value; }
    public static byte ancilla_alloc_rotate { get => g_ram[0x3C4]; set => g_ram[0x3C4] = value; }
    public static byte link_something_with_hookshot { get => g_ram[0x3E9]; set => g_ram[0x3E9] = value; }
    public static byte link_force_hold_sword_up { get => g_ram[0x3EF]; set => g_ram[0x3EF] = value; }
    public static byte flute_countdown { get => g_ram[0x3F0]; set => g_ram[0x3F0] = value; }
    public static ushort tiledetect_var4 { get => BitConverter.ToUInt16(g_ram, 0x3F1); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x3F1); }
    public static byte link_on_conveyor_belt { get => g_ram[0x3F3]; set => g_ram[0x3F3] = value; }
    public static byte dung_unk6 { get => g_ram[0x3F4]; set => g_ram[0x3F4] = value; }
    public static ushort link_timer_tempbunny { get => BitConverter.ToUInt16(g_ram, 0x3F5); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x3F5); }
    public static byte link_need_for_poof_for_transform { get => g_ram[0x3F7]; set => g_ram[0x3F7] = value; }
    public static byte link_need_for_pullforrupees_sprite { get => g_ram[0x3F8]; set => g_ram[0x3F8] = value; }
    public static byte hookshot_var1 { get => g_ram[0x3F9]; set => g_ram[0x3F9] = value; }
    public static ushort bit9_of_xcoord { get => BitConverter.ToUInt16(g_ram, 0x3FA); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x3FA); }
    public static byte is_archer_or_shovel_game { get => g_ram[0x3FC]; set => g_ram[0x3FC] = value; }
    public static byte byte_7E03FD { get => g_ram[0x3FD]; set => g_ram[0x3FD] = value; }
    public static ushort dung_door_opened { get => BitConverter.ToUInt16(g_ram, 0x400); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x400); }
    public static ushort dung_savegame_state_bits { get => BitConverter.ToUInt16(g_ram, 0x402); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x402); }
    public static ushort word_7E0405 { get => BitConverter.ToUInt16(g_ram, 0x405); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x405); }
    public static ushort dung_quadrants_visited { get => BitConverter.ToUInt16(g_ram, 0x408); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x408); }
    public static ushort overworld_area_index { get => BitConverter.ToUInt16(g_ram, 0x40A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x40A); }
    public static ushort cur_palace_index_x2 { get => BitConverter.ToUInt16(g_ram, 0x40C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x40C); }
    public static ushort dung_layout_and_starting_quadrant { get => BitConverter.ToUInt16(g_ram, 0x40E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x40E); }
    public static ushort overworld_screen_trans_dir_bits { get => BitConverter.ToUInt16(g_ram, 0x410); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x410); }
    public static byte incremental_counter_for_vram { get => g_ram[0x412]; set => g_ram[0x412] = value; }
    public static byte dung_hdr_bg2_properties { get => g_ram[0x414]; set => g_ram[0x414] = value; }
    public static byte dung_hdr_bg2_properties_PADDING { get => g_ram[0x415]; set => g_ram[0x415] = value; }
    public static ushort overworld_screen_trans_dir_bits2 { get => BitConverter.ToUInt16(g_ram, 0x416); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x416); }
    public static byte overworld_screen_transition { get => g_ram[0x418]; set => g_ram[0x418] = value; }
    public static byte overworld_screen_transition_ALWAYSZERO { get => g_ram[0x419]; set => g_ram[0x419] = value; }
    public static ushort dung_floor_move_flags { get => BitConverter.ToUInt16(g_ram, 0x41A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x41A); }
    public static byte moving_wall_var2 { get => g_ram[0x41E]; set => g_ram[0x41E] = value; }
    public static ushort word_7E0420 { get => BitConverter.ToUInt16(g_ram, 0x420); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x420); }
    public static ushort dung_floor_x_offs { get => BitConverter.ToUInt16(g_ram, 0x422); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x422); }
    public static ushort dung_floor_y_offs { get => BitConverter.ToUInt16(g_ram, 0x424); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x424); }
    public static byte dung_hdr_collision_2_mirror { get => g_ram[0x428]; set => g_ram[0x428] = value; }
    public static byte dung_hdr_collision_2_mirror_PADDING { get => g_ram[0x429]; set => g_ram[0x429] = value; }
    public static ushort moving_wall_var1 { get => BitConverter.ToUInt16(g_ram, 0x42A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x42A); }
    public static ushort dung_misc_objs_index { get => BitConverter.ToUInt16(g_ram, 0x42C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x42C); }
    public static ushort dung_index_of_torches { get => BitConverter.ToUInt16(g_ram, 0x42E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x42E); }
    public static byte dung_door_switch_triggered { get => g_ram[0x430]; set => g_ram[0x430] = value; }
    public static ushort dung_num_star_shaped_switches { get => BitConverter.ToUInt16(g_ram, 0x432); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x432); }
    public static ushort invisible_door_dir_and_index_x2 { get => BitConverter.ToUInt16(g_ram, 0x436); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x436); }
    public static ushort dung_num_inter_room_upnorth_stairs { get => BitConverter.ToUInt16(g_ram, 0x438); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x438); }
    public static ushort dung_num_inter_room_southdown_stairs { get => BitConverter.ToUInt16(g_ram, 0x43A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x43A); }
    public static ushort dung_num_inroom_upnorth_stairs { get => BitConverter.ToUInt16(g_ram, 0x43C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x43C); }
    public static ushort dung_num_inroom_southdown_stairs { get => BitConverter.ToUInt16(g_ram, 0x43E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x43E); }
    public static ushort dung_num_interpseudo_upnorth_stairs { get => BitConverter.ToUInt16(g_ram, 0x440); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x440); }
    public static ushort dung_num_inroom_upnorth_stairs_water { get => BitConverter.ToUInt16(g_ram, 0x442); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x442); }
    public static ushort dung_num_activated_water_ladders { get => BitConverter.ToUInt16(g_ram, 0x444); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x444); }
    public static ushort dung_num_water_ladders { get => BitConverter.ToUInt16(g_ram, 0x446); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x446); }
    public static ushort dung_some_stairs_unk4 { get => BitConverter.ToUInt16(g_ram, 0x448); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x448); }
    public static ushort kind_of_in_room_staircase { get => BitConverter.ToUInt16(g_ram, 0x44A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x44A); }
    public static ushort dung_num_toggle_floor { get => BitConverter.ToUInt16(g_ram, 0x44E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x44E); }
    public static ushort dung_num_toggle_palace { get => BitConverter.ToUInt16(g_ram, 0x450); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x450); }
    public static byte dung_blastwall_flag_x { get => g_ram[0x452]; set => g_ram[0x452] = value; }
    public static byte dung_blastwall_flag_y { get => g_ram[0x453]; set => g_ram[0x453] = value; }
    public static ushort dung_unk_blast_walls_2 { get => BitConverter.ToUInt16(g_ram, 0x454); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x454); }
    public static ushort dung_unk_blast_walls_3 { get => BitConverter.ToUInt16(g_ram, 0x456); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x456); }
    public static byte hdr_dungeon_dark_with_lantern { get => g_ram[0x458]; set => g_ram[0x458] = value; }
    public static byte hdr_dungeon_dark_with_lantern_PADDING { get => g_ram[0x459]; set => g_ram[0x459] = value; }
    public static byte dung_num_lit_torches { get => g_ram[0x45A]; set => g_ram[0x45A] = value; }
    public static byte dung_num_lit_torches_PADDING { get => g_ram[0x45B]; set => g_ram[0x45B] = value; }
    public static byte dung_cur_quadrant_upload { get => g_ram[0x45C]; set => g_ram[0x45C] = value; }
    public static byte dung_cur_quadrant_upload_PADDING { get => g_ram[0x45D]; set => g_ram[0x45D] = value; }
    public static ushort word_7E045E { get => BitConverter.ToUInt16(g_ram, 0x45E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x45E); }
    public static ushort dung_cur_door_idx { get => BitConverter.ToUInt16(g_ram, 0x460); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x460); }
    public static byte which_staircase_index { get => g_ram[0x462]; set => g_ram[0x462] = value; }
    public static byte which_staircase_index_PADDING { get => g_ram[0x463]; set => g_ram[0x463] = value; }
    public static byte staircase_var1 { get => g_ram[0x464]; set => g_ram[0x464] = value; }
    public static ushort related_to_trapdoors_somehow { get => BitConverter.ToUInt16(g_ram, 0x466); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x466); }
    public static ushort dung_flag_trapdoors_down { get => BitConverter.ToUInt16(g_ram, 0x468); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x468); }
    public static ushort dung_floor_2_filler_tiles { get => BitConverter.ToUInt16(g_ram, 0x46A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x46A); }
    public static byte dung_hdr_collision { get => g_ram[0x46C]; set => g_ram[0x46C] = value; }
    public static byte watergate_var1 { get => g_ram[0x470]; set => g_ram[0x470] = value; }
    public static byte watergate_var1_PADDING { get => g_ram[0x471]; set => g_ram[0x471] = value; }
    public static ushort watergate_pos { get => BitConverter.ToUInt16(g_ram, 0x472); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x472); }
    public static byte push_block_direction { get => g_ram[0x474]; set => g_ram[0x474] = value; }
    public static byte link_is_on_lower_level_mirror { get => g_ram[0x476]; set => g_ram[0x476] = value; }
    public static ushort dung_index_of_torches_start { get => BitConverter.ToUInt16(g_ram, 0x478); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x478); }
    public static byte about_to_jump_off_ledge { get => g_ram[0x47A]; set => g_ram[0x47A] = value; }
    public static ushort word_7E047C { get => BitConverter.ToUInt16(g_ram, 0x47C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x47C); }
    public static ushort dung_num_wall_upnorth_spiral_stairs { get => BitConverter.ToUInt16(g_ram, 0x47E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x47E); }
    public static ushort dung_num_wall_downnorth_spiral_stairs { get => BitConverter.ToUInt16(g_ram, 0x480); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x480); }
    public static ushort dung_num_wall_upnorth_spiral_stairs_2 { get => BitConverter.ToUInt16(g_ram, 0x482); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x482); }
    public static ushort dung_num_wall_downnorth_spiral_stairs_2 { get => BitConverter.ToUInt16(g_ram, 0x484); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x484); }
    public static ushort word_7E0486 { get => BitConverter.ToUInt16(g_ram, 0x486); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x486); }
    public static ushort word_7E0488 { get => BitConverter.ToUInt16(g_ram, 0x488); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x488); }
    public static byte cur_staircase_plane { get => g_ram[0x48A]; set => g_ram[0x48A] = value; }
    public static ushort word_7E048C { get => BitConverter.ToUInt16(g_ram, 0x48C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x48C); }
    public static ushort dungeon_room_index2 { get => BitConverter.ToUInt16(g_ram, 0x48E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x48E); }
    public static ushort dung_floor_1_filler_tiles { get => BitConverter.ToUInt16(g_ram, 0x490); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x490); }
    public static byte byte_7E0492 { get => g_ram[0x492]; set => g_ram[0x492] = value; }
    public static byte move_overlay_ctr { get => g_ram[0x494]; set => g_ram[0x494] = value; }
    public static ushort dung_num_chests_x2 { get => BitConverter.ToUInt16(g_ram, 0x496); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x496); }
    public static ushort dung_num_bigkey_locks_x2 { get => BitConverter.ToUInt16(g_ram, 0x498); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x498); }
    public static ushort dung_num_stairs_1 { get => BitConverter.ToUInt16(g_ram, 0x49A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x49A); }
    public static ushort dung_num_stairs_2 { get => BitConverter.ToUInt16(g_ram, 0x49C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x49C); }
    public static ushort dung_num_stairs_wet { get => BitConverter.ToUInt16(g_ram, 0x49E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x49E); }
    public static byte hud_floor_changed_timer { get => g_ram[0x4A0]; set => g_ram[0x4A0] = value; }
    public static ushort dung_num_inter_room_upnorth_straight_stairs { get => BitConverter.ToUInt16(g_ram, 0x4A2); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x4A2); }
    public static ushort dung_num_inter_room_upsouth_straight_stairs { get => BitConverter.ToUInt16(g_ram, 0x4A4); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x4A4); }
    public static ushort dung_num_inter_room_downnorth_straight_stairs { get => BitConverter.ToUInt16(g_ram, 0x4A6); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x4A6); }
    public static ushort dung_num_inter_room_downsouth_straight_stairs { get => BitConverter.ToUInt16(g_ram, 0x4A8); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x4A8); }
    public static byte death_var4 { get => g_ram[0x4AA]; set => g_ram[0x4AA] = value; }
    public static ushort num_memorized_tiles { get => BitConverter.ToUInt16(g_ram, 0x4AC); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x4AC); }
    public static ushort dung_num_inroom_upsouth_stairs_water { get => BitConverter.ToUInt16(g_ram, 0x4AE); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x4AE); }
    public static ushort dung_unk5 { get => BitConverter.ToUInt16(g_ram, 0x4B0); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x4B0); }
    public static ushort word_7E04B2 { get => BitConverter.ToUInt16(g_ram, 0x4B2); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x4B2); }
    public static byte super_bomb_indicator_unk2 { get => g_ram[0x4B4]; set => g_ram[0x4B4] = value; }
    public static byte super_bomb_indicator_unk1 { get => g_ram[0x4B5]; set => g_ram[0x4B5] = value; }
    public static ushort word_7E04B6 { get => BitConverter.ToUInt16(g_ram, 0x4B6); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x4B6); }
    public static ushort big_key_door_message_triggered { get => BitConverter.ToUInt16(g_ram, 0x4B8); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x4B8); }
    public static byte dung_overlay_to_load { get => g_ram[0x4BA]; set => g_ram[0x4BA] = value; }
    public static byte byte_7E04BC { get => g_ram[0x4BC]; set => g_ram[0x4BC] = value; }
    public static byte byte_7E04BE { get => g_ram[0x4BE]; set => g_ram[0x4BE] = value; }
    public static byte byte_7E04BF { get => g_ram[0x4BF]; set => g_ram[0x4BF] = value; }
    public static byte byte_7E04C0 { get => g_ram[0x4C0]; set => g_ram[0x4C0] = value; }
    public static byte byte_7E04C1 { get => g_ram[0x4C1]; set => g_ram[0x4C1] = value; }
    public static byte byte_7E04C2 { get => g_ram[0x4C2]; set => g_ram[0x4C2] = value; }
    public static byte minigame_credits { get => g_ram[0x4C4]; set => g_ram[0x4C4] = value; }
    public static byte byte_7E04C5 { get => g_ram[0x4C5]; set => g_ram[0x4C5] = value; }
    public static byte trigger_special_entrance { get => g_ram[0x4C6]; set => g_ram[0x4C6] = value; }
    public static byte flag_skip_call_tag_routines { get => g_ram[0x4C7]; set => g_ram[0x4C7] = value; }
    public static ushort word_7E04C8 { get => BitConverter.ToUInt16(g_ram, 0x4C8); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x4C8); }
    public static byte link_lowlife_countdown_timer_beep { get => g_ram[0x4CA]; set => g_ram[0x4CA] = value; }

    // room_bounds_y at 0x600 (RoomBounds struct: a0,b0,a1,b1 each ushort)
    public static RoomBounds room_bounds_y
    {
        get => new RoomBounds
        {
            a0 = BitConverter.ToUInt16(g_ram, 0x600),
            b0 = BitConverter.ToUInt16(g_ram, 0x602),
            a1 = BitConverter.ToUInt16(g_ram, 0x604),
            b1 = BitConverter.ToUInt16(g_ram, 0x606),
        };
        set
        {
            BitConverter.GetBytes(value.a0).CopyTo(g_ram, 0x600);
            BitConverter.GetBytes(value.b0).CopyTo(g_ram, 0x602);
            BitConverter.GetBytes(value.a1).CopyTo(g_ram, 0x604);
            BitConverter.GetBytes(value.b1).CopyTo(g_ram, 0x606);
        }
    }
    // room_bounds_x at 0x608
    public static RoomBounds room_bounds_x
    {
        get => new RoomBounds
        {
            a0 = BitConverter.ToUInt16(g_ram, 0x608),
            b0 = BitConverter.ToUInt16(g_ram, 0x60A),
            a1 = BitConverter.ToUInt16(g_ram, 0x60C),
            b1 = BitConverter.ToUInt16(g_ram, 0x60E),
        };
        set
        {
            BitConverter.GetBytes(value.a0).CopyTo(g_ram, 0x608);
            BitConverter.GetBytes(value.b0).CopyTo(g_ram, 0x60A);
            BitConverter.GetBytes(value.a1).CopyTo(g_ram, 0x60C);
            BitConverter.GetBytes(value.b1).CopyTo(g_ram, 0x60E);
        }
    }

    // Mirror warp counters
    public static byte mirror_ctr { get => g_ram[0x6BB]; set => g_ram[0x6BB] = value; }  // mirror_vars.ctr
    public static byte mirror_ctr2 { get => g_ram[0x6BA]; set => g_ram[0x6BA] = value; }  // mirror_vars.ctr2

    // Additional dungeon variables
    public static ushort vram_upload_offset { get => BitConverter.ToUInt16(g_ram, 0x1000); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1000); }
    public static ushort up_down_scroll_target { get => BitConverter.ToUInt16(g_ram, 0x610); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x610); }
    public static ushort up_down_scroll_target_end { get => BitConverter.ToUInt16(g_ram, 0x612); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x612); }
    public static ushort left_right_scroll_target { get => BitConverter.ToUInt16(g_ram, 0x614); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x614); }
    public static ushort left_right_scroll_target_end { get => BitConverter.ToUInt16(g_ram, 0x616); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x616); }
    public static ushort camera_y_coord_scroll_low { get => BitConverter.ToUInt16(g_ram, 0x618); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x618); }
    public static ushort camera_y_coord_scroll_hi { get => BitConverter.ToUInt16(g_ram, 0x61A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x61A); }
    public static ushort camera_x_coord_scroll_low { get => BitConverter.ToUInt16(g_ram, 0x61C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x61C); }
    public static ushort camera_x_coord_scroll_hi { get => BitConverter.ToUInt16(g_ram, 0x61E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x61E); }
    public static ushort BG1HOFS_subpixel { get => BitConverter.ToUInt16(g_ram, 0x620); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x620); }
    public static ushort BG1VOFS_subpixel { get => BitConverter.ToUInt16(g_ram, 0x622); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x622); }
    public static ushort overworld_unk1 { get => BitConverter.ToUInt16(g_ram, 0x624); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x624); }
    public static ushort overworld_unk1_neg { get => BitConverter.ToUInt16(g_ram, 0x626); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x626); }
    public static ushort overworld_unk3 { get => BitConverter.ToUInt16(g_ram, 0x628); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x628); }
    public static ushort overworld_unk3_neg { get => BitConverter.ToUInt16(g_ram, 0x62A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x62A); }
    public static ushort dung_loade_bgoffs_h_copy { get => BitConverter.ToUInt16(g_ram, 0x62C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x62C); }
    public static ushort dung_loade_bgoffs_v_copy { get => BitConverter.ToUInt16(g_ram, 0x62E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x62E); }
    public static byte byte_7E0630 { get => g_ram[0x630]; set => g_ram[0x630] = value; }
    public static byte byte_7E0631 { get => g_ram[0x631]; set => g_ram[0x631] = value; }
    public static byte byte_7E0635 { get => g_ram[0x635]; set => g_ram[0x635] = value; }
    public static byte overworld_map_flags { get => g_ram[0x636]; set => g_ram[0x636] = value; }
    public static byte timer_for_mode7_zoom { get => g_ram[0x637]; set => g_ram[0x637] = value; }
    public static ushort M7X_copy { get => BitConverter.ToUInt16(g_ram, 0x638); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x638); }
    public static ushort M7Y_copy { get => BitConverter.ToUInt16(g_ram, 0x63A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x63A); }
    public static byte dung_hdr_hole_teleporter_plane { get => g_ram[0x63C]; set => g_ram[0x63C] = value; }
    public static byte dung_flag_movable_block_was_pushed { get => g_ram[0x641]; set => g_ram[0x641] = value; }
    public static byte dung_flag_statechange_waterpuzzle { get => g_ram[0x642]; set => g_ram[0x642] = value; }
    public static byte dung_flag_somaria_block_switch { get => g_ram[0x646]; set => g_ram[0x646] = value; }
    public static byte mosaic_inc_or_dec { get => g_ram[0x647]; set => g_ram[0x647] = value; }
    public static ushort spotlight_var3 { get => BitConverter.ToUInt16(g_ram, 0x670); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x670); }
    public static ushort spotlight_y_lower { get => BitConverter.ToUInt16(g_ram, 0x674); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x674); }
    public static ushort spotlight_y_upper { get => BitConverter.ToUInt16(g_ram, 0x676); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x676); }
    public static ushort word_7E0678 { get => BitConverter.ToUInt16(g_ram, 0x678); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x678); }
    public static ushort spotlight_var4 { get => BitConverter.ToUInt16(g_ram, 0x67A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x67A); }
    public static ushort spotlight_var1 { get => BitConverter.ToUInt16(g_ram, 0x67C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x67C); }
    public static ushort spotlight_var2 { get => BitConverter.ToUInt16(g_ram, 0x67E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x67E); }
    public static ushort water_hdma_var0 { get => BitConverter.ToUInt16(g_ram, 0x680); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x680); }
    public static ushort water_hdma_var1 { get => BitConverter.ToUInt16(g_ram, 0x682); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x682); }
    public static ushort water_hdma_var2 { get => BitConverter.ToUInt16(g_ram, 0x684); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x684); }
    public static ushort water_hdma_var3 { get => BitConverter.ToUInt16(g_ram, 0x686); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x686); }
    public static ushort water_hdma_var4 { get => BitConverter.ToUInt16(g_ram, 0x688); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x688); }
    public static ushort water_hdma_var5 { get => BitConverter.ToUInt16(g_ram, 0x68A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x68A); }
    public static ushort dung_door_opened_incl_adjacent { get => BitConverter.ToUInt16(g_ram, 0x68C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x68C); }
    public static ushort dung_cur_door_pos { get => BitConverter.ToUInt16(g_ram, 0x68E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x68E); }
    public static ushort door_animation_step_indicator { get => BitConverter.ToUInt16(g_ram, 0x690); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x690); }
    public static ushort door_open_closed_counter { get => BitConverter.ToUInt16(g_ram, 0x692); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x692); }
    public static ushort dung_which_key_x2 { get => BitConverter.ToUInt16(g_ram, 0x694); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x694); }
    public static ushort ow_entrance_value { get => BitConverter.ToUInt16(g_ram, 0x696); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x696); }
    public static ushort big_rock_starting_address { get => BitConverter.ToUInt16(g_ram, 0x698); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x698); }
    public static byte ow_countdown_transition { get => g_ram[0x69A]; set => g_ram[0x69A] = value; }
    public static byte byte_7E069C { get => g_ram[0x69C]; set => g_ram[0x69C] = value; }
    public static ushort current_area_of_player { get => BitConverter.ToUInt16(g_ram, 0x700); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x700); }
    public static ushort overworld_offset_base_y { get => BitConverter.ToUInt16(g_ram, 0x708); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x708); }
    public static ushort overworld_offset_mask_y { get => BitConverter.ToUInt16(g_ram, 0x70A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x70A); }
    public static ushort overworld_offset_base_x { get => BitConverter.ToUInt16(g_ram, 0x70C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x70C); }
    public static ushort overworld_offset_mask_x { get => BitConverter.ToUInt16(g_ram, 0x70E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x70E); }
    public static byte nmi_disable_core_updates { get => g_ram[0x710]; set => g_ram[0x710] = value; }
    public static ushort overworld_area_is_big { get => BitConverter.ToUInt16(g_ram, 0x712); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x712); }
    public static byte overworld_area_is_big_backup { get => g_ram[0x714]; set => g_ram[0x714] = value; }
    public static ushort overworld_right_bottom_bound_for_scroll { get => BitConverter.ToUInt16(g_ram, 0x716); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x716); }
    public static ushort vwf_flag_next_line { get => BitConverter.ToUInt16(g_ram, 0x720); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x720); }
    public static ushort vwf_curline { get => BitConverter.ToUInt16(g_ram, 0x722); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x722); }
    public static ushort vwf_var1 { get => BitConverter.ToUInt16(g_ram, 0x724); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x724); }
    public static ushort vwf_line_ptr { get => BitConverter.ToUInt16(g_ram, 0x726); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x726); }
    public static byte byte_7E0AA0 { get => g_ram[0xAA0]; set => g_ram[0xAA0] = value; }
    public static byte main_tile_theme_index { get => g_ram[0xAA1]; set => g_ram[0xAA1] = value; }
    public static byte aux_tile_theme_index { get => g_ram[0xAA2]; set => g_ram[0xAA2] = value; }
    public static byte sprite_graphics_index { get => g_ram[0xAA3]; set => g_ram[0xAA3] = value; }
    public static byte misc_sprites_graphics_index { get => g_ram[0xAA4]; set => g_ram[0xAA4] = value; }
    public static ushort unused_config_gfx { get => BitConverter.ToUInt16(g_ram, 0xAA6); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAA6); }
    public static ushort overworld_palette_aux_or_main { get => BitConverter.ToUInt16(g_ram, 0xAA8); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAA8); }
    public static byte load_chr_halfslot_even_odd { get => g_ram[0xAAA]; set => g_ram[0xAAA] = value; }
    public static byte palette_sp0l { get => g_ram[0xAAC]; set => g_ram[0xAAC] = value; }
    public static byte palette_sp5l { get => g_ram[0xAAD]; set => g_ram[0xAAD] = value; }
    public static byte palette_sp6l { get => g_ram[0xAAE]; set => g_ram[0xAAE] = value; }
    public static byte byte_7E0AB0 { get => g_ram[0xAB0]; set => g_ram[0xAB0] = value; }
    public static byte palette_sp6r_indoors { get => g_ram[0xAB1]; set => g_ram[0xAB1] = value; }
    public static byte hud_palette { get => g_ram[0xAB2]; set => g_ram[0xAB2] = value; }
    public static byte overworld_palette_mode { get => g_ram[0xAB3]; set => g_ram[0xAB3] = value; }
    public static byte overworld_palette_aux1_bp2to4_hi { get => g_ram[0xAB4]; set => g_ram[0xAB4] = value; }
    public static byte overworld_palette_aux2_bp5to7_hi { get => g_ram[0xAB5]; set => g_ram[0xAB5] = value; }
    public static byte palette_main_indoors { get => g_ram[0xAB6]; set => g_ram[0xAB6] = value; }
    public static byte byte_7E0AB7 { get => g_ram[0xAB7]; set => g_ram[0xAB7] = value; }
    public static byte overworld_palette_aux3_bp7_lo { get => g_ram[0xAB8]; set => g_ram[0xAB8] = value; }
    public static byte palette_swap_flag { get => g_ram[0xABD]; set => g_ram[0xABD] = value; }
    public static byte flag_overworld_area_did_change { get => g_ram[0xABF]; set => g_ram[0xABF] = value; }
    public static ushort dma_source_addr_6 { get => BitConverter.ToUInt16(g_ram, 0xAC0); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAC0); }
    public static ushort dma_source_addr_11 { get => BitConverter.ToUInt16(g_ram, 0xAC2); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAC2); }
    public static ushort dma_source_addr_7 { get => BitConverter.ToUInt16(g_ram, 0xAC4); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAC4); }
    public static ushort dma_source_addr_12 { get => BitConverter.ToUInt16(g_ram, 0xAC6); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAC6); }
    public static ushort dma_source_addr_8 { get => BitConverter.ToUInt16(g_ram, 0xAC8); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAC8); }
    public static ushort dma_source_addr_13 { get => BitConverter.ToUInt16(g_ram, 0xACA); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xACA); }
    public static ushort dma_source_addr_3 { get => BitConverter.ToUInt16(g_ram, 0xACC); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xACC); }
    public static ushort dma_source_addr_0 { get => BitConverter.ToUInt16(g_ram, 0xACE); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xACE); }
    public static ushort dma_source_addr_4 { get => BitConverter.ToUInt16(g_ram, 0xAD0); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAD0); }
    public static ushort dma_source_addr_1 { get => BitConverter.ToUInt16(g_ram, 0xAD2); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAD2); }
    public static ushort dma_source_addr_5 { get => BitConverter.ToUInt16(g_ram, 0xAD4); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAD4); }
    public static ushort dma_source_addr_2 { get => BitConverter.ToUInt16(g_ram, 0xAD6); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAD6); }
    public static ushort dma_source_addr_10 { get => BitConverter.ToUInt16(g_ram, 0xAD8); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAD8); }
    public static ushort dma_source_addr_15 { get => BitConverter.ToUInt16(g_ram, 0xADA); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xADA); }
    public static ushort animated_tile_data_src { get => BitConverter.ToUInt16(g_ram, 0xADC); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xADC); }
    public static ushort dma_source_addr_9 { get => BitConverter.ToUInt16(g_ram, 0xAE0); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAE0); }
    public static ushort dma_source_addr_14 { get => BitConverter.ToUInt16(g_ram, 0xAE2); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAE2); }
    public static ushort dma_var6 { get => BitConverter.ToUInt16(g_ram, 0xAE8); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAE8); }
    public static ushort dma_var7 { get => BitConverter.ToUInt16(g_ram, 0xAEA); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAEA); }
    public static ushort dma_source_addr_16 { get => BitConverter.ToUInt16(g_ram, 0xAEC); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAEC); }
    public static ushort dma_source_addr_18 { get => BitConverter.ToUInt16(g_ram, 0xAEE); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAEE); }
    public static ushort dma_source_addr_17 { get => BitConverter.ToUInt16(g_ram, 0xAF0); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAF0); }
    public static ushort dma_source_addr_19 { get => BitConverter.ToUInt16(g_ram, 0xAF2); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAF2); }
    public static ushort flag_travel_bird { get => BitConverter.ToUInt16(g_ram, 0xAF4); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAF4); }
    public static ushort dma_source_addr_20 { get => BitConverter.ToUInt16(g_ram, 0xAF6); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAF6); }
    public static ushort dma_source_addr_21 { get => BitConverter.ToUInt16(g_ram, 0xAF8); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xAF8); }
    public static byte repulsespark_floor_status { get => g_ram[0xB68]; set => g_ram[0xB68] = value; }
    public static byte byte_7E0B69 { get => g_ram[0xB69]; set => g_ram[0xB69] = value; }
    public static byte sprite_limit_instance { get => g_ram[0xB6A]; set => g_ram[0xB6A] = value; }
    public static byte link_prevent_from_moving { get => g_ram[0xB7B]; set => g_ram[0xB7B] = value; }
    public static ushort drag_player_x { get => BitConverter.ToUInt16(g_ram, 0xB7C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xB7C); }
    public static ushort drag_player_y { get => BitConverter.ToUInt16(g_ram, 0xB7E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xB7E); }
    public static byte byte_7E0B88 { get => g_ram[0xB88]; set => g_ram[0xB88] = value; }
    public static byte archery_game_arrows_left { get => g_ram[0xB99]; set => g_ram[0xB99] = value; }
    public static byte archery_game_out_of_arrows { get => g_ram[0xB9A]; set => g_ram[0xB9A] = value; }
    public static byte byte_7E0B9B { get => g_ram[0xB9B]; set => g_ram[0xB9B] = value; }
    public static ushort dung_secrets_unk1 { get => BitConverter.ToUInt16(g_ram, 0xB9C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xB9C); }
    public static byte byte_7E0B9E { get => g_ram[0xB9E]; set => g_ram[0xB9E] = value; }
    public static byte damage_type_determiner { get => g_ram[0xCF2]; set => g_ram[0xCF2] = value; }
    public static byte damage_type_determiner_PADDING { get => g_ram[0xCF3]; set => g_ram[0xCF3] = value; }
    public static byte activate_bomb_trap_overlord { get => g_ram[0xCF4]; set => g_ram[0xCF4] = value; }
    public static ushort dungmap_var6 { get => BitConverter.ToUInt16(g_ram, 0xCF5); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xCF5); }
    public static byte overworld_secret_subst_ctr { get => g_ram[0xCF7]; set => g_ram[0xCF7] = value; }
    public static byte byte_7E0CF8 { get => g_ram[0xCF8]; set => g_ram[0xCF8] = value; }
    public static byte item_drop_luck { get => g_ram[0xCF9]; set => g_ram[0xCF9] = value; }
    public static byte luck_kill_counter { get => g_ram[0xCFA]; set => g_ram[0xCFA] = value; }
    public static byte num_sprites_killed { get => g_ram[0xCFB]; set => g_ram[0xCFB] = value; }
    public static byte number_of_times_hurt_by_sprites { get => g_ram[0xCFC]; set => g_ram[0xCFC] = value; }
    public static byte rupee_sfx_sound_delay { get => g_ram[0xCFD]; set => g_ram[0xCFD] = value; }
    public static ushort word_7E0CFE { get => BitConverter.ToUInt16(g_ram, 0xCFE); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xCFE); }
    public static byte cur_object_index { get => g_ram[0xFA0]; set => g_ram[0xFA0] = value; }
    public static byte byte_7E0FA1 { get => g_ram[0xFA1]; set => g_ram[0xFA1] = value; }
    public static byte sprite_tiletype { get => g_ram[0xFA5]; set => g_ram[0xFA5] = value; }
    public static ushort dungmap_var7 { get => BitConverter.ToUInt16(g_ram, 0xFA8); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xFA8); }
    public static ushort dungmap_var8 { get => BitConverter.ToUInt16(g_ram, 0xFAA); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xFAA); }
    public static byte repulsespark_timer { get => g_ram[0xFAC]; set => g_ram[0xFAC] = value; }
    public static byte repulsespark_x_lo { get => g_ram[0xFAD]; set => g_ram[0xFAD] = value; }
    public static byte repulsespark_y_lo { get => g_ram[0xFAE]; set => g_ram[0xFAE] = value; }
    public static byte repulsespark_anim_delay { get => g_ram[0xFAF]; set => g_ram[0xFAF] = value; }
    public static byte byte_7E0FB0 { get => g_ram[0xFB0]; set => g_ram[0xFB0] = value; }
    public static byte byte_7E0FB1 { get => g_ram[0xFB1]; set => g_ram[0xFB1] = value; }
    public static byte byte_7E0FB2 { get => g_ram[0xFB2]; set => g_ram[0xFB2] = value; }
    public static byte sort_sprites_setting { get => g_ram[0xFB3]; set => g_ram[0xFB3] = value; }
    public static byte garnish_active { get => g_ram[0xFB4]; set => g_ram[0xFB4] = value; }
    public static byte tmp_counter { get => g_ram[0xFB5]; set => g_ram[0xFB5] = value; }
    public static byte byte_7E0FB6 { get => g_ram[0xFB6]; set => g_ram[0xFB6] = value; }
    public static byte spr_ranged_based_toggler { get => g_ram[0xFB7]; set => g_ram[0xFB7] = value; }
    public static ushort sprcoll_x_size { get => BitConverter.ToUInt16(g_ram, 0xFB8); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xFB8); }
    public static ushort sprcoll_y_size { get => BitConverter.ToUInt16(g_ram, 0xFBA); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xFBA); }
    public static ushort sprcoll_x_base { get => BitConverter.ToUInt16(g_ram, 0xFBC); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xFBC); }
    public static ushort sprcoll_y_base { get => BitConverter.ToUInt16(g_ram, 0xFBE); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xFBE); }
    public static byte flag_unk1 { get => g_ram[0xFC1]; set => g_ram[0xFC1] = value; }
    public static ushort link_x_coord_prev { get => BitConverter.ToUInt16(g_ram, 0xFC2); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xFC2); }
    public static ushort link_y_coord_prev { get => BitConverter.ToUInt16(g_ram, 0xFC4); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xFC4); }
    public static byte byte_7E0FC6 { get => g_ram[0xFC6]; set => g_ram[0xFC6] = value; }
    public static byte debug_game_frozen { get => g_ram[0xFD7]; set => g_ram[0xFD7] = value; }
    public static ushort cur_sprite_x { get => BitConverter.ToUInt16(g_ram, 0xFD8); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xFD8); }
    public static ushort cur_sprite_y { get => BitConverter.ToUInt16(g_ram, 0xFDA); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xFDA); }
    public static byte sprite_alert_flag { get => g_ram[0xFDC]; set => g_ram[0xFDC] = value; }
    public static byte byte_7E0FDD { get => g_ram[0xFDD]; set => g_ram[0xFDD] = value; }
    public static byte byte_7E0FDE { get => g_ram[0xFDE]; set => g_ram[0xFDE] = value; }
    public static byte byte_7E0FF8 { get => g_ram[0xFF8]; set => g_ram[0xFF8] = value; }
    public static byte intro_times_pal_flash { get => g_ram[0xFF9]; set => g_ram[0xFF9] = value; }
    public static byte alt_sprites_flag { get => g_ram[0xFFA]; set => g_ram[0xFFA] = value; }
    public static byte byte_7E0FFB { get => g_ram[0xFFB]; set => g_ram[0xFFB] = value; }
    public static byte flag_block_link_menu { get => g_ram[0xFFC]; set => g_ram[0xFFC] = value; }
    public static byte byte_7E0FFD { get => g_ram[0xFFD]; set => g_ram[0xFFD] = value; }
    public static byte byte_7E0FFE { get => g_ram[0xFFE]; set => g_ram[0xFFE] = value; }
    public static byte is_in_dark_world { get => g_ram[0xFFF]; set => g_ram[0xFFF] = value; }
    public static ushort word_7E1800 { get => BitConverter.ToUInt16(g_ram, 0x1800); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1800); }
    public static ushort word_7E1806 { get => BitConverter.ToUInt16(g_ram, 0x1806); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1806); }
    public static ushort word_7E197E { get => BitConverter.ToUInt16(g_ram, 0x197E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x197E); }
    public static ushort dung_exit_door_count { get => BitConverter.ToUInt16(g_ram, 0x19E0); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x19E0); }
    public static ushort text_msgbox_topleft_copy { get => BitConverter.ToUInt16(g_ram, 0x1CD0); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1CD0); }
    public static ushort text_msgbox_topleft { get => BitConverter.ToUInt16(g_ram, 0x1CD2); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1CD2); }
    public static byte text_render_state { get => g_ram[0x1CD4]; set => g_ram[0x1CD4] = value; }
    public static byte vwf_line_speed_cur { get => g_ram[0x1CD5]; set => g_ram[0x1CD5] = value; }
    public static byte vwf_line_speed { get => g_ram[0x1CD6]; set => g_ram[0x1CD6] = value; }
    public static byte text_incremental_state { get => g_ram[0x1CD7]; set => g_ram[0x1CD7] = value; }
    public static byte messaging_module { get => g_ram[0x1CD8]; set => g_ram[0x1CD8] = value; }
    public static ushort dialogue_msg_read_pos { get => BitConverter.ToUInt16(g_ram, 0x1CD9); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1CD9); }
    public static byte dialogue_text_color { get => g_ram[0x1CDC]; set => g_ram[0x1CDC] = value; }
    public static ushort dialogue_msg_src_offs { get => BitConverter.ToUInt16(g_ram, 0x1CDD); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1CDD); }
    public static byte byte_7E1CDF { get => g_ram[0x1CDF]; set => g_ram[0x1CDF] = value; }
    public static ushort text_wait_countdown { get => BitConverter.ToUInt16(g_ram, 0x1CE0); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1CE0); }
    public static ushort text_tilemap_cur { get => BitConverter.ToUInt16(g_ram, 0x1CE2); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1CE2); }
    public static byte text_next_position { get => g_ram[0x1CE6]; set => g_ram[0x1CE6] = value; }
    public static byte choice_in_multiselect_box { get => g_ram[0x1CE8]; set => g_ram[0x1CE8] = value; }
    public static byte text_wait_countdown2 { get => g_ram[0x1CE9]; set => g_ram[0x1CE9] = value; }
    public static byte dialogue_scroll_speed { get => g_ram[0x1CEA]; set => g_ram[0x1CEA] = value; }
    public static ushort dialogue_message_index { get => BitConverter.ToUInt16(g_ram, 0x1CF0); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1CF0); }
    public static byte choice_in_multiselect_box_bak { get => g_ram[0x1CF4]; set => g_ram[0x1CF4] = value; }
    public static byte intro_step_index { get => g_ram[0x1E00]; set => g_ram[0x1E00] = value; }
    public static byte intro_step_timer { get => g_ram[0x1E01]; set => g_ram[0x1E01] = value; }
    public static byte intro_want_double_ret { get => g_ram[0x1E02]; set => g_ram[0x1E02] = value; }
    public static ushort intro_sprite_alloc { get => BitConverter.ToUInt16(g_ram, 0x1E08); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1E08); }
    public static byte intro_frame_ctr { get => g_ram[0x1E0A]; set => g_ram[0x1E0A] = value; }
    public static ushort triforce_ctr { get => BitConverter.ToUInt16(g_ram, 0x1E0C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1E0C); }
    public static byte intro_did_run_step { get => g_ram[0x1F00]; set => g_ram[0x1F00] = value; }
    public static byte poly_config_color_mode { get => g_ram[0x1F01]; set => g_ram[0x1F01] = value; }
    public static byte poly_config1 { get => g_ram[0x1F02]; set => g_ram[0x1F02] = value; }
    public static byte poly_which_model { get => g_ram[0x1F03]; set => g_ram[0x1F03] = value; }
    public static byte poly_a { get => g_ram[0x1F04]; set => g_ram[0x1F04] = value; }
    public static byte poly_b { get => g_ram[0x1F05]; set => g_ram[0x1F05] = value; }
    public static byte poly_base_x { get => g_ram[0x1F06]; set => g_ram[0x1F06] = value; }
    public static byte poly_base_y { get => g_ram[0x1F07]; set => g_ram[0x1F07] = value; }
    public static ushort poly_var1 { get => BitConverter.ToUInt16(g_ram, 0x1F08); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1F08); }
    public static ushort thread_other_stack { get => BitConverter.ToUInt16(g_ram, 0x1F0A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1F0A); }
    public static byte nmi_flag_update_polyhedral { get => g_ram[0x1F0C]; set => g_ram[0x1F0C] = value; }
    public static byte poly_config_num_vertex { get => g_ram[0x1F3F]; set => g_ram[0x1F3F] = value; }
    public static byte poly_config_num_polys { get => g_ram[0x1F40]; set => g_ram[0x1F40] = value; }
    public static ushort poly_fromlut_ptr2 { get => BitConverter.ToUInt16(g_ram, 0x1F41); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1F41); }
    public static ushort poly_fromlut_ptr4 { get => BitConverter.ToUInt16(g_ram, 0x1F43); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1F43); }
    public static byte poly_fromlut_z { get => g_ram[0x1F45]; set => g_ram[0x1F45] = value; }
    public static byte poly_fromlut_y { get => g_ram[0x1F46]; set => g_ram[0x1F46] = value; }
    public static byte poly_fromlut_x { get => g_ram[0x1F47]; set => g_ram[0x1F47] = value; }
    public static ushort poly_f0 { get => BitConverter.ToUInt16(g_ram, 0x1F48); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1F48); }
    public static ushort poly_f1 { get => BitConverter.ToUInt16(g_ram, 0x1F4A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1F4A); }
    public static ushort poly_f2 { get => BitConverter.ToUInt16(g_ram, 0x1F4C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1F4C); }
    public static byte poly_num_vertex_in_poly { get => g_ram[0x1F4E]; set => g_ram[0x1F4E] = value; }
    public static byte poly_raster_color_config { get => g_ram[0x1F4F]; set => g_ram[0x1F4F] = value; }
    public static ushort poly_sin_a { get => BitConverter.ToUInt16(g_ram, 0x1F50); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1F50); }
    public static ushort poly_cos_a { get => BitConverter.ToUInt16(g_ram, 0x1F52); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1F52); }
    public static ushort poly_sin_b { get => BitConverter.ToUInt16(g_ram, 0x1F54); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1F54); }
    public static ushort poly_cos_b { get => BitConverter.ToUInt16(g_ram, 0x1F56); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1F56); }
    public static ushort poly_e0 { get => BitConverter.ToUInt16(g_ram, 0x1F58); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1F58); }
    public static ushort poly_e2 { get => BitConverter.ToUInt16(g_ram, 0x1F5A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1F5A); }
    public static ushort poly_e3 { get => BitConverter.ToUInt16(g_ram, 0x1F5C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1F5C); }
    public static ushort poly_e1 { get => BitConverter.ToUInt16(g_ram, 0x1F5E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1F5E); }
    public static ushort poly_tmp0 { get => BitConverter.ToUInt16(g_ram, 0x1FB0); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1FB0); }
    public static ushort poly_tmp1 { get => BitConverter.ToUInt16(g_ram, 0x1FB2); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1FB2); }
    public static ushort poly_raster_color0 { get => BitConverter.ToUInt16(g_ram, 0x1FB5); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1FB5); }
    public static ushort poly_raster_color1 { get => BitConverter.ToUInt16(g_ram, 0x1FB7); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1FB7); }
    public static ushort poly_raster_dst_ptr { get => BitConverter.ToUInt16(g_ram, 0x1FB9); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1FB9); }
    public static byte poly_tmp2 { get => g_ram[0x1FBC]; set => g_ram[0x1FBC] = value; }
    public static byte poly_arr_xy_coords_minus1 { get => g_ram[0x1FBF]; set => g_ram[0x1FBF] = value; }
    public static byte poly_total_num_steps { get => g_ram[0x1FE0]; set => g_ram[0x1FE0] = value; }
    public static byte poly_x0_cur { get => g_ram[0x1FE1]; set => g_ram[0x1FE1] = value; }
    public static byte poly_y0_cur { get => g_ram[0x1FE2]; set => g_ram[0x1FE2] = value; }
    public static byte poly_x0_target { get => g_ram[0x1FE3]; set => g_ram[0x1FE3] = value; }
    public static byte poly_y0_trig { get => g_ram[0x1FE4]; set => g_ram[0x1FE4] = value; }
    public static ushort poly_x0_frac { get => BitConverter.ToUInt16(g_ram, 0x1FE5); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1FE5); }
    public static ushort poly_x0_step { get => BitConverter.ToUInt16(g_ram, 0x1FE7); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1FE7); }
    public static byte poly_cur_vertex_idx0 { get => g_ram[0x1FE9]; set => g_ram[0x1FE9] = value; }
    public static byte poly_x1_cur { get => g_ram[0x1FEA]; set => g_ram[0x1FEA] = value; }
    public static byte poly_y1_cur { get => g_ram[0x1FEB]; set => g_ram[0x1FEB] = value; }
    public static byte poly_x1_target { get => g_ram[0x1FEC]; set => g_ram[0x1FEC] = value; }
    public static byte poly_y1_trig { get => g_ram[0x1FED]; set => g_ram[0x1FED] = value; }
    public static ushort poly_x1_frac { get => BitConverter.ToUInt16(g_ram, 0x1FEE); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1FEE); }
    public static ushort poly_x1_step { get => BitConverter.ToUInt16(g_ram, 0x1FF0); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1FF0); }
    public static byte poly_cur_vertex_idx1 { get => g_ram[0x1FF2]; set => g_ram[0x1FF2] = value; }
    public static ushort poly_raster_numfull { get => BitConverter.ToUInt16(g_ram, 0x1FFA); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1FFA); }
    public static ushort word_7E6000 { get => BitConverter.ToUInt16(g_ram, 0x6000); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x6000); }
    public static ushort word_7E8000 { get => BitConverter.ToUInt16(g_ram, 0x8000); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x8000); }
    public static byte dung_want_lights_out { get => g_ram[0xC005]; set => g_ram[0xC005] = value; }
    public static byte dung_want_lights_out_copy { get => g_ram[0xC006]; set => g_ram[0xC006] = value; }
    public static ushort palette_filter_countdown { get => BitConverter.ToUInt16(g_ram, 0xC007); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC007); }
    public static ushort darkening_or_lightening_screen { get => BitConverter.ToUInt16(g_ram, 0xC009); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC009); }
    public static byte mosaic_target_level { get => g_ram[0xC00B]; set => g_ram[0xC00B] = value; }
    public static byte mosaic_target_level_PADDING { get => g_ram[0xC00C]; set => g_ram[0xC00C] = value; }
    public static ushort bg_tile_animation_countdown { get => BitConverter.ToUInt16(g_ram, 0xC00D); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC00D); }
    public static ushort word_7EC00F { get => BitConverter.ToUInt16(g_ram, 0xC00F); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC00F); }
    public static byte mosaic_level { get => g_ram[0xC011]; set => g_ram[0xC011] = value; }
    public static ushort word_7EC013 { get => BitConverter.ToUInt16(g_ram, 0xC013); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC013); }
    public static ushort word_7EC015 { get => BitConverter.ToUInt16(g_ram, 0xC015); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC015); }
    public static byte overworld_fixed_color_plusminus { get => g_ram[0xC017]; set => g_ram[0xC017] = value; }
    public static ushort overworld_area_index_spexit { get => BitConverter.ToUInt16(g_ram, 0xC100); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC100); }
    public static byte TM_copy_spexit { get => g_ram[0xC102]; set => g_ram[0xC102] = value; }
    public static ushort BG2VOFS_copy2_spexit { get => BitConverter.ToUInt16(g_ram, 0xC104); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC104); }
    public static ushort BG2HOFS_copy2_spexit { get => BitConverter.ToUInt16(g_ram, 0xC106); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC106); }
    public static ushort link_y_coord_spexit { get => BitConverter.ToUInt16(g_ram, 0xC108); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC108); }
    public static ushort link_x_coord_spexit { get => BitConverter.ToUInt16(g_ram, 0xC10A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC10A); }
    public static ushort overworld_screen_index_spexit { get => BitConverter.ToUInt16(g_ram, 0xC10C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC10C); }
    public static ushort map16_load_src_off_spexit { get => BitConverter.ToUInt16(g_ram, 0xC10E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC10E); }
    public static ushort camera_y_coord_scroll_low_spexit { get => BitConverter.ToUInt16(g_ram, 0xC110); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC110); }
    public static ushort camera_x_coord_scroll_low_spexit { get => BitConverter.ToUInt16(g_ram, 0xC112); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC112); }
    public static ushort room_scroll_vars0_ystart_spexit { get => BitConverter.ToUInt16(g_ram, 0xC114); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC114); }
    public static ushort room_scroll_vars0_yend_spexit { get => BitConverter.ToUInt16(g_ram, 0xC116); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC116); }
    public static ushort room_scroll_vars0_xstart_spexit { get => BitConverter.ToUInt16(g_ram, 0xC118); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC118); }
    public static ushort room_scroll_vars0_xend_spexit { get => BitConverter.ToUInt16(g_ram, 0xC11A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC11A); }
    public static ushort up_down_scroll_target_spexit { get => BitConverter.ToUInt16(g_ram, 0xC11C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC11C); }
    public static ushort up_down_scroll_target_end_spexit { get => BitConverter.ToUInt16(g_ram, 0xC11E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC11E); }
    public static ushort left_right_scroll_target_spexit { get => BitConverter.ToUInt16(g_ram, 0xC120); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC120); }
    public static ushort left_right_scroll_target_end_spexit { get => BitConverter.ToUInt16(g_ram, 0xC122); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC122); }
    public static byte byte_7EC124 { get => g_ram[0xC124]; set => g_ram[0xC124] = value; }
    public static byte main_tile_theme_index_spexit { get => g_ram[0xC125]; set => g_ram[0xC125] = value; }
    public static byte aux_tile_theme_index_spexit { get => g_ram[0xC126]; set => g_ram[0xC126] = value; }
    public static byte sprite_graphics_index_spexit { get => g_ram[0xC127]; set => g_ram[0xC127] = value; }
    public static ushort overworld_unk1_spexit { get => BitConverter.ToUInt16(g_ram, 0xC12A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC12A); }
    public static ushort overworld_unk1_neg_spexit { get => BitConverter.ToUInt16(g_ram, 0xC12C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC12C); }
    public static ushort overworld_unk3_spexit { get => BitConverter.ToUInt16(g_ram, 0xC12E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC12E); }
    public static ushort overworld_unk3_neg_spexit { get => BitConverter.ToUInt16(g_ram, 0xC130); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC130); }
    public static ushort overworld_area_index_exit { get => BitConverter.ToUInt16(g_ram, 0xC140); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC140); }
    public static ushort TM_copy_exit { get => BitConverter.ToUInt16(g_ram, 0xC142); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC142); }
    public static ushort BG2VOFS_copy2_exit { get => BitConverter.ToUInt16(g_ram, 0xC144); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC144); }
    public static ushort BG2HOFS_copy2_exit { get => BitConverter.ToUInt16(g_ram, 0xC146); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC146); }
    public static ushort link_y_coord_exit { get => BitConverter.ToUInt16(g_ram, 0xC148); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC148); }
    public static ushort link_x_coord_exit { get => BitConverter.ToUInt16(g_ram, 0xC14A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC14A); }
    public static ushort overworld_screen_index_exit { get => BitConverter.ToUInt16(g_ram, 0xC14C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC14C); }
    public static ushort map16_load_src_off_exit { get => BitConverter.ToUInt16(g_ram, 0xC14E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC14E); }
    public static ushort camera_y_coord_scroll_low_exit { get => BitConverter.ToUInt16(g_ram, 0xC150); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC150); }
    public static ushort camera_x_coord_scroll_low_exit { get => BitConverter.ToUInt16(g_ram, 0xC152); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC152); }
    public static ushort up_down_scroll_target_exit { get => BitConverter.ToUInt16(g_ram, 0xC15C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC15C); }
    public static ushort up_down_scroll_target_end_exit { get => BitConverter.ToUInt16(g_ram, 0xC15E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC15E); }
    public static ushort left_right_scroll_target_exit { get => BitConverter.ToUInt16(g_ram, 0xC160); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC160); }
    public static ushort left_right_scroll_target_end_exit { get => BitConverter.ToUInt16(g_ram, 0xC162); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC162); }
    public static byte byte_7EC164 { get => g_ram[0xC164]; set => g_ram[0xC164] = value; }
    public static byte main_tile_theme_index_exit { get => g_ram[0xC165]; set => g_ram[0xC165] = value; }
    public static byte aux_tile_theme_index_exit { get => g_ram[0xC166]; set => g_ram[0xC166] = value; }
    public static byte sprite_graphics_index_exit { get => g_ram[0xC167]; set => g_ram[0xC167] = value; }
    public static ushort overworld_unk1_exit { get => BitConverter.ToUInt16(g_ram, 0xC16A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC16A); }
    public static ushort overworld_unk1_neg_exit { get => BitConverter.ToUInt16(g_ram, 0xC16C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC16C); }
    public static ushort overworld_unk3_exit { get => BitConverter.ToUInt16(g_ram, 0xC16E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC16E); }
    public static ushort overworld_unk3_neg_exit { get => BitConverter.ToUInt16(g_ram, 0xC170); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC170); }
    public static ushort orange_blue_barrier_state { get => BitConverter.ToUInt16(g_ram, 0xC172); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC172); }
    public static ushort word_7EC174 { get => BitConverter.ToUInt16(g_ram, 0xC174); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC174); }
    public static ushort word_7EC176 { get => BitConverter.ToUInt16(g_ram, 0xC176); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC176); }
    public static ushort BG2HOFS_copy2_cached { get => BitConverter.ToUInt16(g_ram, 0xC180); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC180); }
    public static ushort BG2VOFS_copy2_cached { get => BitConverter.ToUInt16(g_ram, 0xC182); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC182); }
    public static ushort link_y_coord_cached { get => BitConverter.ToUInt16(g_ram, 0xC184); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC184); }
    public static ushort link_x_coord_cached { get => BitConverter.ToUInt16(g_ram, 0xC186); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC186); }
    public static ushort room_scroll_vars_y_vofs1_cached { get => BitConverter.ToUInt16(g_ram, 0xC188); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC188); }
    public static ushort room_scroll_vars_y_vofs2_cached { get => BitConverter.ToUInt16(g_ram, 0xC18A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC18A); }
    public static ushort room_scroll_vars_x_vofs1_cached { get => BitConverter.ToUInt16(g_ram, 0xC18C); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC18C); }
    public static ushort room_scroll_vars_x_vofs2_cached { get => BitConverter.ToUInt16(g_ram, 0xC18E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC18E); }
    public static ushort up_down_scroll_target_cached { get => BitConverter.ToUInt16(g_ram, 0xC190); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC190); }
    public static ushort up_down_scroll_target_end_cached { get => BitConverter.ToUInt16(g_ram, 0xC192); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC192); }
    public static ushort left_right_scroll_target_cached { get => BitConverter.ToUInt16(g_ram, 0xC194); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC194); }
    public static ushort left_right_scroll_target_end_cached { get => BitConverter.ToUInt16(g_ram, 0xC196); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC196); }
    public static ushort camera_y_coord_scroll_low_cached { get => BitConverter.ToUInt16(g_ram, 0xC198); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC198); }
    public static ushort camera_x_coord_scroll_low_cached { get => BitConverter.ToUInt16(g_ram, 0xC19A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC19A); }
    public static byte quadrant_fullsize_x_cached { get => g_ram[0xC19C]; set => g_ram[0xC19C] = value; }
    public static byte quadrant_fullsize_y_cached { get => g_ram[0xC19D]; set => g_ram[0xC19D] = value; }
    public static byte link_quadrant_x_cached { get => g_ram[0xC19E]; set => g_ram[0xC19E] = value; }
    public static byte link_quadrant_y_cached { get => g_ram[0xC19F]; set => g_ram[0xC19F] = value; }
    public static byte link_direction_facing_cached { get => g_ram[0xC1A6]; set => g_ram[0xC1A6] = value; }
    public static byte link_is_on_lower_level_cached { get => g_ram[0xC1A7]; set => g_ram[0xC1A7] = value; }
    public static byte link_is_on_lower_level_mirror_cached { get => g_ram[0xC1A8]; set => g_ram[0xC1A8] = value; }
    public static byte is_standing_in_doorway_cahed { get => g_ram[0xC1A9]; set => g_ram[0xC1A9] = value; }
    public static byte dung_cur_floor_cached { get => g_ram[0xC1AA]; set => g_ram[0xC1AA] = value; }
    public static ushort mapbak_BG1HOFS_copy2 { get => BitConverter.ToUInt16(g_ram, 0xC200); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC200); }
    public static ushort mapbak_BG2HOFS_copy2 { get => BitConverter.ToUInt16(g_ram, 0xC202); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC202); }
    public static ushort mapbak_BG1VOFS_copy2 { get => BitConverter.ToUInt16(g_ram, 0xC204); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC204); }
    public static ushort mapbak_BG2VOFS_copy2 { get => BitConverter.ToUInt16(g_ram, 0xC206); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC206); }
    public static byte dung_bg2_properties_backup { get => g_ram[0xC208]; set => g_ram[0xC208] = value; }
    public static byte overworld_pal_unk1 { get => g_ram[0xC20A]; set => g_ram[0xC20A] = value; }
    public static byte overworld_pal_unk2 { get => g_ram[0xC20B]; set => g_ram[0xC20B] = value; }
    public static byte overworld_pal_unk3 { get => g_ram[0xC20C]; set => g_ram[0xC20C] = value; }
    public static byte mapbak_main_tile_theme_index { get => g_ram[0xC20E]; set => g_ram[0xC20E] = value; }
    public static byte mapbak_sprite_graphics_index { get => g_ram[0xC20F]; set => g_ram[0xC20F] = value; }
    public static byte mapbak_aux_tile_theme_index { get => g_ram[0xC210]; set => g_ram[0xC210] = value; }
    public static byte mapbak_TM { get => g_ram[0xC211]; set => g_ram[0xC211] = value; }
    public static byte mapbak_TS { get => g_ram[0xC212]; set => g_ram[0xC212] = value; }
    public static ushort overworld_screen_index_prev { get => BitConverter.ToUInt16(g_ram, 0xC213); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC213); }
    public static ushort map16_load_src_off_prev { get => BitConverter.ToUInt16(g_ram, 0xC215); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC215); }
    public static ushort map16_load_var2_prev { get => BitConverter.ToUInt16(g_ram, 0xC217); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC217); }
    public static ushort map16_load_dst_off_prev { get => BitConverter.ToUInt16(g_ram, 0xC219); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC219); }
    public static byte overworld_screen_transition_prev { get => g_ram[0xC21B]; set => g_ram[0xC21B] = value; }
    public static ushort overworld_screen_trans_dir_bits_prev { get => BitConverter.ToUInt16(g_ram, 0xC21D); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC21D); }
    public static ushort overworld_screen_trans_dir_bits2_prev { get => BitConverter.ToUInt16(g_ram, 0xC21F); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC21F); }
    public static ushort mapbak_bg1_x_offset { get => BitConverter.ToUInt16(g_ram, 0xC221); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC221); }
    public static ushort mapbak_bg1_y_offset { get => BitConverter.ToUInt16(g_ram, 0xC223); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC223); }
    public static ushort mapbak_CGWSEL { get => BitConverter.ToUInt16(g_ram, 0xC225); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xC225); }
    public static byte music_unk1_death { get => g_ram[0xC227]; set => g_ram[0xC227] = value; }
    public static byte sound_effect_ambient_last_death { get => g_ram[0xC228]; set => g_ram[0xC228] = value; }
    public static byte mapbak_HDMAEN { get => g_ram[0xC229]; set => g_ram[0xC229] = value; }
    public static byte byte_7EC22F { get => g_ram[0xC22F]; set => g_ram[0xC22F] = value; }
    public static byte aux_bg_subset_0 { get => g_ram[0xC2F8]; set => g_ram[0xC2F8] = value; }
    public static byte aux_bg_subset_1 { get => g_ram[0xC2F9]; set => g_ram[0xC2F9] = value; }
    public static byte aux_bg_subset_2 { get => g_ram[0xC2FA]; set => g_ram[0xC2FA] = value; }
    public static byte aux_bg_subset_3 { get => g_ram[0xC2FB]; set => g_ram[0xC2FB] = value; }
    public static byte sprite_gfx_subset_0 { get => g_ram[0xC2FC]; set => g_ram[0xC2FC] = value; }
    public static byte sprite_gfx_subset_1 { get => g_ram[0xC2FD]; set => g_ram[0xC2FD] = value; }
    public static byte sprite_gfx_subset_2 { get => g_ram[0xC2FE]; set => g_ram[0xC2FE] = value; }
    public static byte sprite_gfx_subset_3 { get => g_ram[0xC2FF]; set => g_ram[0xC2FF] = value; }
    public static ushort word_7EE000 { get => BitConverter.ToUInt16(g_ram, 0xE000); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xE000); }
    public static ushort savegame_has_master_sword_flags { get => BitConverter.ToUInt16(g_ram, 0xF300); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xF300); }
    public static byte byte_7EF33F { get => g_ram[0xF33F]; set => g_ram[0xF33F] = value; }
    public static byte link_item_bow { get => g_ram[0xF340]; set => g_ram[0xF340] = value; }
    public static byte link_item_boomerang { get => g_ram[0xF341]; set => g_ram[0xF341] = value; }
    public static byte link_item_hookshot { get => g_ram[0xF342]; set => g_ram[0xF342] = value; }
    public static byte link_item_bombs { get => g_ram[0xF343]; set => g_ram[0xF343] = value; }
    public static byte link_item_mushroom { get => g_ram[0xF344]; set => g_ram[0xF344] = value; }
    public static byte link_item_fire_rod { get => g_ram[0xF345]; set => g_ram[0xF345] = value; }
    public static byte link_item_ice_rod { get => g_ram[0xF346]; set => g_ram[0xF346] = value; }
    public static byte link_item_bombos_medallion { get => g_ram[0xF347]; set => g_ram[0xF347] = value; }
    public static byte link_item_ether_medallion { get => g_ram[0xF348]; set => g_ram[0xF348] = value; }
    public static byte link_item_quake_medallion { get => g_ram[0xF349]; set => g_ram[0xF349] = value; }
    public static byte link_item_torch { get => g_ram[0xF34A]; set => g_ram[0xF34A] = value; }
    public static byte link_item_hammer { get => g_ram[0xF34B]; set => g_ram[0xF34B] = value; }
    public static byte link_item_flute { get => g_ram[0xF34C]; set => g_ram[0xF34C] = value; }
    public static byte link_item_bug_net { get => g_ram[0xF34D]; set => g_ram[0xF34D] = value; }
    public static byte link_item_book_of_mudora { get => g_ram[0xF34E]; set => g_ram[0xF34E] = value; }
    public static byte link_item_bottle_index { get => g_ram[0xF34F]; set => g_ram[0xF34F] = value; }
    public static byte link_item_cane_somaria { get => g_ram[0xF350]; set => g_ram[0xF350] = value; }
    public static byte link_item_cane_byrna { get => g_ram[0xF351]; set => g_ram[0xF351] = value; }
    public static byte link_item_cape { get => g_ram[0xF352]; set => g_ram[0xF352] = value; }
    public static byte link_item_mirror { get => g_ram[0xF353]; set => g_ram[0xF353] = value; }
    public static byte link_item_gloves { get => g_ram[0xF354]; set => g_ram[0xF354] = value; }
    public static byte link_item_boots { get => g_ram[0xF355]; set => g_ram[0xF355] = value; }
    public static byte link_item_flippers { get => g_ram[0xF356]; set => g_ram[0xF356] = value; }
    public static byte link_item_moon_pearl { get => g_ram[0xF357]; set => g_ram[0xF357] = value; }
    public static byte link_sword_type { get => g_ram[0xF359]; set => g_ram[0xF359] = value; }
    public static byte link_shield_type { get => g_ram[0xF35A]; set => g_ram[0xF35A] = value; }
    public static byte link_armor { get => g_ram[0xF35B]; set => g_ram[0xF35B] = value; }
    public static ushort link_rupees_goal { get => BitConverter.ToUInt16(g_ram, 0xF360); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xF360); }
    public static ushort link_rupees_actual { get => BitConverter.ToUInt16(g_ram, 0xF362); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xF362); }
    public static ushort link_compass { get => BitConverter.ToUInt16(g_ram, 0xF364); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xF364); }
    public static ushort link_bigkey { get => BitConverter.ToUInt16(g_ram, 0xF366); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xF366); }
    public static ushort link_dungeon_map { get => BitConverter.ToUInt16(g_ram, 0xF368); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xF368); }
    public static byte link_rupees_in_pond { get => g_ram[0xF36A]; set => g_ram[0xF36A] = value; }
    public static byte link_heart_pieces { get => g_ram[0xF36B]; set => g_ram[0xF36B] = value; }
    public static byte link_health_capacity { get => g_ram[0xF36C]; set => g_ram[0xF36C] = value; }
    public static byte link_health_current { get => g_ram[0xF36D]; set => g_ram[0xF36D] = value; }
    public static byte link_magic_power { get => g_ram[0xF36E]; set => g_ram[0xF36E] = value; }
    public static byte link_num_keys { get => g_ram[0xF36F]; set => g_ram[0xF36F] = value; }
    public static byte link_bomb_upgrades { get => g_ram[0xF370]; set => g_ram[0xF370] = value; }
    public static byte link_arrow_upgrades { get => g_ram[0xF371]; set => g_ram[0xF371] = value; }
    public static byte link_hearts_filler { get => g_ram[0xF372]; set => g_ram[0xF372] = value; }
    public static byte link_magic_filler { get => g_ram[0xF373]; set => g_ram[0xF373] = value; }
    public static byte link_which_pendants { get => g_ram[0xF374]; set => g_ram[0xF374] = value; }
    public static byte link_bomb_filler { get => g_ram[0xF375]; set => g_ram[0xF375] = value; }
    public static byte link_arrow_filler { get => g_ram[0xF376]; set => g_ram[0xF376] = value; }
    public static byte link_num_arrows { get => g_ram[0xF377]; set => g_ram[0xF377] = value; }
    public static byte link_ability_flags { get => g_ram[0xF379]; set => g_ram[0xF379] = value; }
    public static byte link_has_crystals { get => g_ram[0xF37A]; set => g_ram[0xF37A] = value; }
    public static byte link_magic_consumption { get => g_ram[0xF37B]; set => g_ram[0xF37B] = value; }
    public static byte sram_progress_indicator { get => g_ram[0xF3C5]; set => g_ram[0xF3C5] = value; }
    public static byte sram_progress_flags { get => g_ram[0xF3C6]; set => g_ram[0xF3C6] = value; }
    public static byte savegame_map_icons_indicator { get => g_ram[0xF3C7]; set => g_ram[0xF3C7] = value; }
    public static byte which_starting_point { get => g_ram[0xF3C8]; set => g_ram[0xF3C8] = value; }
    public static byte sram_progress_indicator_3 { get => g_ram[0xF3C9]; set => g_ram[0xF3C9] = value; }
    public static byte savegame_is_darkworld { get => g_ram[0xF3CA]; set => g_ram[0xF3CA] = value; }
    public static byte follower_indicator { get => g_ram[0xF3CC]; set => g_ram[0xF3CC] = value; }
    public static ushort saved_tagalong_y { get => BitConverter.ToUInt16(g_ram, 0xF3CD); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xF3CD); }
    public static ushort saved_tagalong_x { get => BitConverter.ToUInt16(g_ram, 0xF3CF); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xF3CF); }
    public static byte saved_tagalong_indoors { get => g_ram[0xF3D1]; set => g_ram[0xF3D1] = value; }
    public static byte saved_tagalong_floor { get => g_ram[0xF3D2]; set => g_ram[0xF3D2] = value; }
    public static byte follower_dropped { get => g_ram[0xF3D3]; set => g_ram[0xF3D3] = value; }
    public static ushort death_save_counter { get => BitConverter.ToUInt16(g_ram, 0xF403); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xF403); }
    public static ushort death_var2 { get => BitConverter.ToUInt16(g_ram, 0xF405); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xF405); }
    public static ushort word_7EF4FE { get => BitConverter.ToUInt16(g_ram, 0xF4FE); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xF4FE); }
    public static byte skullwoodsfire_var4 { get => g_ram[0x10010]; set => g_ram[0x10010] = value; }
    public static byte blastwall_var4 { get => g_ram[0x10011]; set => g_ram[0x10011] = value; }
    public static ushort skullwoodsfire_var9 { get => BitConverter.ToUInt16(g_ram, 0x10018); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x10018); }
    public static ushort skullwoodsfire_var11 { get => BitConverter.ToUInt16(g_ram, 0x1001A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1001A); }
    public static byte blastwall_var7 { get => g_ram[0x1001C]; set => g_ram[0x1001C] = value; }
    public static ushort skullwoodsfire_var10 { get => BitConverter.ToUInt16(g_ram, 0x10026); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x10026); }
    public static ushort skullwoodsfire_var12 { get => BitConverter.ToUInt16(g_ram, 0x10036); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x10036); }
    public static ushort word_7F1000 { get => BitConverter.ToUInt16(g_ram, 0x11000); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x11000); }
    public static ushort word_7F1010 { get => BitConverter.ToUInt16(g_ram, 0x11010); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x11010); }
    public static byte byte_7F11FA { get => g_ram[0x111FA]; set => g_ram[0x111FA] = value; }
    public static byte byte_7F11FB { get => g_ram[0x111FB]; set => g_ram[0x111FB] = value; }
    public static byte byte_7F11FC { get => g_ram[0x111FC]; set => g_ram[0x111FC] = value; }
    public static byte byte_7F11FD { get => g_ram[0x111FD]; set => g_ram[0x111FD] = value; }
    public static byte byte_7F11FE { get => g_ram[0x111FE]; set => g_ram[0x111FE] = value; }
    public static byte byte_7F11FF { get => g_ram[0x111FF]; set => g_ram[0x111FF] = value; }
    public static ushort word_7F1FC0 { get => BitConverter.ToUInt16(g_ram, 0x11FC0); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x11FC0); }
    public static ushort word_7F4000 { get => BitConverter.ToUInt16(g_ram, 0x14000); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x14000); }
    public static ushort word_7F4002 { get => BitConverter.ToUInt16(g_ram, 0x14002); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x14002); }
    public static ushort word_7F4004 { get => BitConverter.ToUInt16(g_ram, 0x14004); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x14004); }
    public static ushort word_7F4006 { get => BitConverter.ToUInt16(g_ram, 0x14006); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x14006); }
    public static ushort map16_decode_last { get => BitConverter.ToUInt16(g_ram, 0x14440); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x14440); }
    public static ushort map16_decode_tmp { get => BitConverter.ToUInt16(g_ram, 0x14442); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x14442); }
    public static byte breaktowerseal_var4 { get => g_ram[0x15808]; set => g_ram[0x15808] = value; }
    public static ushort breaktowerseal_x { get => BitConverter.ToUInt16(g_ram, 0x1580E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1580E); }
    public static ushort breaktowerseal_y { get => BitConverter.ToUInt16(g_ram, 0x15810); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x15810); }
    public static byte breaktowerseal_var5 { get => g_ram[0x15812]; set => g_ram[0x15812] = value; }
    public static ushort word_7F8000 { get => BitConverter.ToUInt16(g_ram, 0x18000); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x18000); }
    public static ushort word_7F9B52 { get => BitConverter.ToUInt16(g_ram, 0x19B52); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x19B52); }
    public static ushort word_7F9B54 { get => BitConverter.ToUInt16(g_ram, 0x19B54); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x19B54); }
    public static ushort word_7F9B56 { get => BitConverter.ToUInt16(g_ram, 0x19B56); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x19B56); }
    public static ushort word_7F9B58 { get => BitConverter.ToUInt16(g_ram, 0x19B58); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x19B58); }
    public static ushort word_7FA000 { get => BitConverter.ToUInt16(g_ram, 0x1A000); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1A000); }
    public static ushort word_7FC000 { get => BitConverter.ToUInt16(g_ram, 0x1C000); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1C000); }
    public static ushort word_7FFD02 { get => BitConverter.ToUInt16(g_ram, 0x1FD02); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1FD02); }
    public static ushort attract_var12 { get => BitConverter.ToUInt16(g_ram, 0x20); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x20); }
    public static byte attract_state { get => g_ram[0x22]; set => g_ram[0x22] = value; }
    public static byte attract_sequence { get => g_ram[0x23]; set => g_ram[0x23] = value; }
    public static byte attract_var10 { get => g_ram[0x25]; set => g_ram[0x25] = value; }
    public static byte attract_next_legend_gfx { get => g_ram[0x26]; set => g_ram[0x26] = value; }
    public static byte attract_legend_flag { get => g_ram[0x27]; set => g_ram[0x27] = value; }
    public static byte attract_x_base { get => g_ram[0x28]; set => g_ram[0x28] = value; }
    public static byte attract_y_base { get => g_ram[0x29]; set => g_ram[0x29] = value; }
    public static byte attract_oam_idx { get => g_ram[0x2A]; set => g_ram[0x2A] = value; }
    public static byte attract_var9 { get => g_ram[0x2B]; set => g_ram[0x2B] = value; }
    public static byte attract_var13 { get => g_ram[0x2C]; set => g_ram[0x2C] = value; }
    public static ushort attract_var7 { get => BitConverter.ToUInt16(g_ram, 0x2D); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x2D); }
    public static ushort attract_vram_dst { get => BitConverter.ToUInt16(g_ram, 0x30); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x30); }
    public static byte attract_var1 { get => g_ram[0x32]; set => g_ram[0x32] = value; }
    public static byte attract_var3 { get => g_ram[0x33]; set => g_ram[0x33] = value; }
    public static byte attract_var4 { get => g_ram[0x34]; set => g_ram[0x34] = value; }
    public static byte attract_x_base_hi { get => g_ram[0x40]; set => g_ram[0x40] = value; }
    public static byte attract_var17 { get => g_ram[0x50]; set => g_ram[0x50] = value; }
    public static byte attract_var21 { get => g_ram[0x51]; set => g_ram[0x51] = value; }
    public static byte attract_var15 { get => g_ram[0x52]; set => g_ram[0x52] = value; }
    public static byte attract_var22 { get => g_ram[0x5D]; set => g_ram[0x5D] = value; }
    public static byte attract_var18 { get => g_ram[0x5F]; set => g_ram[0x5F] = value; }
    public static byte attract_var5 { get => g_ram[0x60]; set => g_ram[0x60] = value; }
    public static byte attract_var11 { get => g_ram[0x61]; set => g_ram[0x61] = value; }
    public static byte attract_var19 { get => g_ram[0x62]; set => g_ram[0x62] = value; }
    public static byte attract_var20 { get => g_ram[0x63]; set => g_ram[0x63] = value; }
    public static byte selectfile_var6 { get => g_ram[0xCC]; set => g_ram[0xCC] = value; }
    public static byte attract_room_index { get => g_ram[0x10E]; set => g_ram[0x10E] = value; }
    public static ushort attract_legend_ctr { get => BitConverter.ToUInt16(g_ram, 0x200); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x200); }
    public static ushort selectfile_var8 { get => BitConverter.ToUInt16(g_ram, 0x630); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x630); }
    public static byte selectfile_var3 { get => g_ram[0xB10]; set => g_ram[0xB10] = value; }
    public static byte selectfile_var7 { get => g_ram[0xB11]; set => g_ram[0xB11] = value; }
    public static byte selectfile_var4 { get => g_ram[0xB12]; set => g_ram[0xB12] = value; }
    public static byte selectfile_var9 { get => g_ram[0xB13]; set => g_ram[0xB13] = value; }
    public static byte selectfile_var11 { get => g_ram[0xB14]; set => g_ram[0xB14] = value; }
    public static byte selectfile_var5 { get => g_ram[0xB15]; set => g_ram[0xB15] = value; }
    public static byte selectfile_var10 { get => g_ram[0xB16]; set => g_ram[0xB16] = value; }
    public static byte selectfile_var2 { get => g_ram[0xB9D]; set => g_ram[0xB9D] = value; }
    public static byte blastwall_var1 { get => g_ram[0x10010]; set => g_ram[0x10010] = value; }
    public static ushort blastwall_var8 { get => BitConverter.ToUInt16(g_ram, 0x10018); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x10018); }
    public static ushort blastwall_var9 { get => BitConverter.ToUInt16(g_ram, 0x1001A); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1001A); }
    public static byte weathervane_var13 { get => g_ram[0x15878]; set => g_ram[0x15878] = value; }
    public static byte weathervane_var14 { get => g_ram[0x15879]; set => g_ram[0x15879] = value; }
    public static ushort weathervane_var2 { get => BitConverter.ToUInt16(g_ram, 0x158B6); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x158B6); }
    public static byte weathervane_var1 { get => g_ram[0x158B8]; set => g_ram[0x158B8] = value; }
    public static ushort scratch_0 { get => BitConverter.ToUInt16(g_ram, 0x72); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x72); }
    public static ushort scratch_1 { get => BitConverter.ToUInt16(g_ram, 0x74); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x74); }
    public static byte quake_var5 { get => g_ram[0x1580A]; set => g_ram[0x1580A] = value; }
    public static ushort quake_var1 { get => BitConverter.ToUInt16(g_ram, 0x1580B); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1580B); }
    public static ushort quake_var2 { get => BitConverter.ToUInt16(g_ram, 0x1580D); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1580D); }
    public static byte quake_var4 { get => g_ram[0x1580F]; set => g_ram[0x1580F] = value; }
    public static ushort ether_y3 { get => BitConverter.ToUInt16(g_ram, 0x15810); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x15810); }
    public static byte ether_var1 { get => g_ram[0x15812]; set => g_ram[0x15812] = value; }
    public static ushort ether_y { get => BitConverter.ToUInt16(g_ram, 0x15813); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x15813); }
    public static ushort ether_x { get => BitConverter.ToUInt16(g_ram, 0x15815); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x15815); }
    public static ushort quake_var3 { get => BitConverter.ToUInt16(g_ram, 0x1581E); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x1581E); }
    public static byte bombos_var4 { get => g_ram[0x15934]; set => g_ram[0x15934] = value; }
    public static byte bombos_var3 { get => g_ram[0x15A55]; set => g_ram[0x15A55] = value; }
    public static byte bombos_var2 { get => g_ram[0x15A56]; set => g_ram[0x15A56] = value; }
    public static byte bombos_var1 { get => g_ram[0x15A57]; set => g_ram[0x15A57] = value; }
    public static byte turn_on_off_water_ctr { get => g_ram[0x424]; set => g_ram[0x424] = value; }
    public static byte overworld_entrance_sequence_counter { get => g_ram[0xc8]; set => g_ram[0xc8] = value; }
    public static ushort dung_line_ptrs_row0 { get => BitConverter.ToUInt16(g_ram, 0xbf); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xbf); }
    public static ushort R10 { get => BitConverter.ToUInt16(g_ram, 10); set => BitConverter.GetBytes(value).CopyTo(g_ram, 10); }
    public static ushort R12 { get => BitConverter.ToUInt16(g_ram, 12); set => BitConverter.GetBytes(value).CopyTo(g_ram, 12); }
    public static ushort R14 { get => BitConverter.ToUInt16(g_ram, 14); set => BitConverter.GetBytes(value).CopyTo(g_ram, 14); }
    public static ushort R16 { get => BitConverter.ToUInt16(g_ram, 0xc8); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xc8); }
    public static ushort R18 { get => BitConverter.ToUInt16(g_ram, 0xca); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xca); }
    public static ushort R20 { get => BitConverter.ToUInt16(g_ram, 0xcc); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0xcc); }

    // --- Array Offset Constants ---
    // For array-type variables, use these offsets with g_ram directly.
    public const int tiledetect_which_y_pos_offset = 0x51;
    public const int dung_hdr_tag_offset = 0xAE;
    public const int ancilla_objprio_offset = 0x280;
    public const int ancilla_U_offset = 0x28A;
    public const int ancilla_z_vel_offset = 0x294;
    public const int ancilla_z_offset = 0x29E;
    public const int ancilla_z_subpixel_offset = 0x2A8;
    public const int swimcoll_var3_offset = 0x326;
    public const int swimcoll_var5_offset = 0x32B;
    public const int swimcoll_var1_offset = 0x32F;
    public const int swimcoll_var9_offset = 0x334;
    public const int swimcoll_var11_offset = 0x338;
    public const int swimcoll_var7_offset = 0x33C;
    public const int ancilla_K_offset = 0x380;
    public const int ancilla_L_offset = 0x385;
    public const int ancilla_A_offset = 0x38A;
    public const int ancilla_B_offset = 0x38F;
    public const int ancilla_G_offset = 0x394;
    public const int ancilla_arr3_offset = 0x39F;
    public const int ancilla_arr1_offset = 0x3A4;
    public const int ancilla_S_offset = 0x3A9;
    public const int ancilla_aux_timer_offset = 0x3B1;
    public const int door_debris_x_offset = 0x728;
    public const int door_debris_y_offset = 0x732;
    public const int door_debris_direction_offset = 0x73c;
    public const int ancilla_arr26_offset = 0x741;
    public const int ancilla_arr25_offset = 0x746;
    public const int ancilla_arr22_offset = 0x74b;
    public const int ancilla_H_offset = 0x3C5;
    public const int ancilla_floor2_offset = 0x3CA;
    public const int ancilla_arr23_offset = 0x3CF;
    public const int ancilla_T_offset = 0x3D5;
    public const int ancilla_arr24_offset = 0x3DB;
    public const int ancilla_tile_attr_offset = 0x3E4;
    public const int ancilla_R_offset = 0x3EA;
    public const int dung_some_subpixel_offset = 0x41C;
    public const int dung_torch_timers_offset = 0x4F0;
    public const int dung_replacement_tile_state_offset = 0x500;
    public const int dung_object_pos_in_objdata_offset = 0x520;
    public const int dung_object_tilemap_pos_offset = 0x540;
    public const int replacement_tilemap_UL_offset = 0x560;
    public const int replacement_tilemap_LL_offset = 0x580;
    public const int replacement_tilemap_UR_offset = 0x5A0;
    public const int replacement_tilemap_LR_offset = 0x5C0;
    public const int pushedblocks_x_hi_offset = 0x5E0;
    public const int pushedblocks_x_lo_offset = 0x5E4;
    public const int pushedblocks_target_offset = 0x5E8;
    public const int pushedblocks_y_hi_offset = 0x5EC;
    public const int pushedblocks_y_lo_offset = 0x5F0;
    public const int pushedblocks_subpixel_offset = 0x5F4;
    public const int pushedblock_facing_offset = 0x5F8;
    public const int index_of_changable_dungeon_objs_offset = 0x5FC;
    public const int dung_hdr_staircase_plane_offset = 0x63D;
    public const int byte_7E069E_offset = 0x69E;
    public const int dung_toggle_floor_pos_offset = 0x6C0;
    public const int dung_toggle_palace_pos_offset = 0x6D0;
    public const int dung_chest_locations_offset = 0x6E0;
    public const int dung_stairs_table_2_offset = 0x6EC;
    public const int extended_oam_offset = 0xA00;
    public const int bytewise_extended_oam_offset = 0xA20;
    public const int overlord_type_offset = 0xB00;
    public const int overlord_x_lo_offset = 0xB08;
    public const int overlord_x_hi_offset = 0xB10;
    public const int overlord_y_lo_offset = 0xB18;
    public const int overlord_y_hi_offset = 0xB20;
    public const int overlord_gen1_offset = 0xB28;
    public const int overlord_gen2_offset = 0xB30;
    public const int overlord_gen3_offset = 0xB38;
    public const int overlord_floor_offset = 0xB40;
    public const int overlord_offset_sprite_pos_offset = 0xB48;
    public const int sprite_stunned_offset = 0xB58;
    public const int sprite_flags_offset = 0xB6B;
    public const int dungeon_room_history_offset = 0xB80;
    public const int sprite_obj_prio_offset = 0xB89;
    public const int sprite_ignore_projectile_offset = 0xBA0;
    public const int sprite_unk2_offset = 0xBB0;
    public const int sprite_N_offset = 0xBC0;
    public const int sprite_flags5_offset = 0xBE0;
    public const int ancilla_arr4_offset = 0xBF0;
    public const int ancilla_y_lo_offset = 0xBFA;
    public const int ancilla_x_lo_offset = 0xC04;
    public const int ancilla_y_hi_offset = 0xC0E;
    public const int ancilla_x_hi_offset = 0xC18;
    public const int ancilla_y_vel_offset = 0xC22;
    public const int ancilla_x_vel_offset = 0xC2C;
    public const int ancilla_y_subpixel_offset = 0xC36;
    public const int ancilla_x_subpixel_offset = 0xC40;
    public const int ancilla_type_offset = 0xC4A;
    public const int ancilla_step_offset = 0xC54;
    public const int ancilla_item_to_link_offset = 0xC5E;
    public const int ancilla_timer_offset = 0xC68;
    public const int ancilla_dir_offset = 0xC72;
    public const int ancilla_floor_offset = 0xC7C;
    public const int ancilla_oam_idx_offset = 0xC86;
    public const int ancilla_numspr_offset = 0xC90;
    public const int sprite_room_offset = 0xC9A;
    public const int sprite_defl_bits_offset = 0xCAA;
    public const int sprite_die_action_offset = 0xCBA;
    public const int overlord_spawned_in_area_offset = 0xCCA;
    public const int sprite_bump_damage_offset = 0xCD2;
    public const int sprite_give_damage_offset = 0xCE2;
    public const int sprite_y_lo_offset = 0xD00;
    public const int sprite_x_lo_offset = 0xD10;
    public const int sprite_y_hi_offset = 0xD20;
    public const int sprite_x_hi_offset = 0xD30;
    public const int sprite_y_vel_offset = 0xD40;
    public const int sprite_x_vel_offset = 0xD50;
    public const int sprite_y_subpixel_offset = 0xD60;
    public const int sprite_x_subpixel_offset = 0xD70;
    public const int sprite_ai_state_offset = 0xD80;
    public const int sprite_A_offset = 0xD90;
    public const int sprite_B_offset = 0xDA0;
    public const int sprite_C_offset = 0xDB0;
    public const int sprite_graphics_offset = 0xDC0;
    public const int sprite_state_offset = 0xDD0;
    public const int sprite_D_offset = 0xDE0;
    public const int sprite_delay_main_offset = 0xDF0;
    public const int sprite_delay_aux1_offset = 0xE00;
    public const int sprite_delay_aux2_offset = 0xE10;
    public const int sprite_type_offset = 0xE20;
    public const int sprite_subtype_offset = 0xE30;
    public const int sprite_flags2_offset = 0xE40;
    public const int sprite_health_offset = 0xE50;
    public const int sprite_flags3_offset = 0xE60;
    public const int sprite_wallcoll_offset = 0xE70;
    public const int sprite_subtype2_offset = 0xE80;
    public const int sprite_E_offset = 0xE90;
    public const int sprite_F_offset = 0xEA0;
    public const int sprite_head_dir_offset = 0xEB0;
    public const int sprite_anim_clock_offset = 0xEC0;
    public const int sprite_G_offset = 0xED0;
    public const int sprite_delay_aux3_offset = 0xEE0;
    public const int sprite_hit_timer_offset = 0xEF0;
    public const int sprite_pause_offset = 0xF00;
    public const int sprite_delay_aux4_offset = 0xF10;
    public const int sprite_floor_offset = 0xF20;
    public const int sprite_y_recoil_offset = 0xF30;
    public const int sprite_x_recoil_offset = 0xF40;
    public const int sprite_oam_flags_offset = 0xF50;
    public const int sprite_flags4_offset = 0xF60;
    public const int sprite_z_offset = 0xF70;
    public const int sprite_z_vel_offset = 0xF80;
    public const int sprite_z_subpos_offset = 0xF90;
    public const int prizes_arr1_offset = 0xFC7;
    public const int oam_region_base_offset = 0xFE0;
    public const int oam_alloc_arr1_offset = 0xFEC;
    public const int door_type_and_slot_offset = 0x1980;
    public const int dung_door_tilemap_address_offset = 0x19A0;
    public const int dung_door_direction_offset = 0x19C0;
    public const int dung_exit_door_addresses_offset = 0x19E2;
    public const int tagalong_y_lo_offset = 0x1A00;
    public const int tagalong_y_hi_offset = 0x1A14;
    public const int tagalong_x_lo_offset = 0x1A28;
    public const int tagalong_x_hi_offset = 0x1A3C;
    public const int tagalong_z_offset = 0x1A50;
    public const int tagalong_layerbits_offset = 0x1A64;
    public const int bird_travel_x_lo_offset = 0x1AB0;
    public const int bird_travel_x_hi_offset = 0x1AC0;
    public const int bird_travel_y_lo_offset = 0x1AD0;
    public const int bird_travel_y_hi_offset = 0x1AE0;
    public const int birdtravel_var1_offset = 0x1AF0;
    public const int dialogue_number_offset = 0x1CF2;
    public const int alt_sprite_state_offset = 0x1D00;
    public const int alt_sprite_type_offset = 0x1D10;
    public const int alt_sprite_x_lo_offset = 0x1D20;
    public const int alt_sprite_x_hi_offset = 0x1D30;
    public const int alt_sprite_y_lo_offset = 0x1D40;
    public const int alt_sprite_y_hi_offset = 0x1D50;
    public const int alt_sprite_graphics_offset = 0x1D60;
    public const int alt_sprite_A_offset = 0x1D70;
    public const int alt_sprite_head_dir_offset = 0x1D80;
    public const int alt_sprite_oam_flags_offset = 0x1D90;
    public const int alt_sprite_obj_prio_offset = 0x1DA0;
    public const int alt_sprite_D_offset = 0x1DB0;
    public const int alt_sprite_flags2_offset = 0x1DC0;
    public const int alt_sprite_floor_offset = 0x1DD0;
    public const int alt_sprite_spawned_flag_offset = 0x1DE0;
    public const int alt_sprite_flags3_offset = 0x1DF0;
    public const int intro_sprite_isinited_offset = 0x1E10;
    public const int intro_sprite_subtype_offset = 0x1E18;
    public const int intro_sprite_state_offset = 0x1E20;
    public const int intro_x_subpixel_offset = 0x1E28;
    public const int intro_x_lo_offset = 0x1E30;
    public const int intro_x_hi_offset = 0x1E38;
    public const int intro_y_subpixel_offset = 0x1E40;
    public const int intro_y_lo_offset = 0x1E48;
    public const int intro_y_hi_offset = 0x1E50;
    public const int intro_x_vel_offset = 0x1E58;
    public const int intro_y_vel_offset = 0x1E60;
    public const int poly_arr_x_offset = 0x1F60;
    public const int poly_arr_y_offset = 0x1F88;
    public const int poly_xy_coords_offset = 0x1FC0;
    public const int dung_bg2_offset = 0x2000;
    public const int dung_bg1_offset = 0x4000;
    public const int dung_hdr_travel_destinations_offset = 0xC000;
    public const int agahnim_pal_setting_offset = 0xC019;
    public const int vwf_arr_offset = 0xC230;
    public const int aux_palette_buffer_offset = 0xC300;
    public const int main_palette_buffer_offset = 0xC500;
    public const int hud_tile_indices_buffer_offset = 0xC700;
    public const int moving_wall_arr1_offset = 0xC880;
    public const int polyhedral_buffer_offset = 0xE800;
    public const int save_dung_info_offset = 0xF000;
    public const int save_ow_event_info_offset = 0xF280;
    public const int link_bottle_info_offset = 0xF35C;
    public const int link_keys_earned_per_dungeon_offset = 0xF37C;
    public const int deaths_per_palace_offset = 0xF3E7;
    public const int pots_revealed_in_room_offset = 0xF580;
    public const int memorized_tile_addr_offset = 0xF800;
    public const int memorized_tile_value_offset = 0xFA00;
    public const int word_7EFA40_offset = 0xFA40;
    public const int dung_torch_data_offset = 0xFB40;
    public const int overworld_sprite_gfx_offset = 0xFCC0;
    public const int overworld_sprite_palettes_offset = 0xFD40;
    public const int attributes_for_tile_offset = 0xFE00;
    public const int skullwoodsfire_var0_offset = 0x10000;
    public const int skullwoodsfire_var5_offset = 0x10008;
    public const int skullwoodsfire_y_arr_offset = 0x10020;
    public const int skullwoodsfire_x_arr_offset = 0x10030;
    public const int blastwall_var12_offset = 0x10040;
    public const int messaging_text_buffer_offset = 0x11200;
    public const int dung_bg2_attr_table_offset = 0x12000;
    public const int dung_bg1_attr_table_offset = 0x13000;
    public const int map16_decode_0_offset = 0x14400;
    public const int map16_decode_1_offset = 0x14410;
    public const int map16_decode_2_offset = 0x14420;
    public const int map16_decode_3_offset = 0x14430;
    public const int breaktowerseal_var3_offset = 0x15800;
    public const int breaktowerseal_base_sparkle_y_lo_offset = 0x15817;
    public const int breaktowerseal_base_sparkle_y_hi_offset = 0x1581F;
    public const int breaktowerseal_base_sparkle_x_lo_offset = 0x15827;
    public const int breaktowerseal_base_sparkle_x_hi_offset = 0x1582F;
    public const int breaktowerseal_sparkle_var1_offset = 0x15837;
    public const int breaktowerseal_sparkle_y_lo_offset = 0x1584F;
    public const int breaktowerseal_sparkle_y_hi_offset = 0x15867;
    public const int breaktowerseal_sparkle_x_lo_offset = 0x1587F;
    public const int breaktowerseal_sparkle_x_hi_offset = 0x15897;
    public const int breaktowerseal_sparkle_var2_offset = 0x158AF;
    public const int overworld_music_offset = 0x15B00;
    public const int freeRam_offset = 0x15BA0;
    public const int enemy_damage_data_offset = 0x16000;
    public const int hdma_table_unused_offset = 0x17000;
    public const int kTextDialoguePointers_offset = 0x171C0;
    public const int mapbak_palette_offset = 0x1DD80;
    public const int sprite_where_in_room_offset = 0x1DF80;
    public const int overworld_sprite_was_loaded_offset = 0x1EF80;
    public const int garnish_type_offset = 0x1F800;
    public const int garnish_y_lo_offset = 0x1F81E;
    public const int garnish_x_lo_offset = 0x1F83C;
    public const int garnish_y_hi_offset = 0x1F85A;
    public const int garnish_x_hi_offset = 0x1F878;
    public const int garnish_y_vel_offset = 0x1F896;
    public const int garnish_x_vel_offset = 0x1F8B4;
    public const int garnish_y_subpixel_offset = 0x1F8D2;
    public const int garnish_x_subpixel_offset = 0x1F8F0;
    public const int garnish_countdown_offset = 0x1F90E;
    public const int garnish_sprite_offset = 0x1F92C;
    public const int garnish_anim_5_offset = 0x1F94A;
    public const int garnish_floor_offset = 0x1F968;
    public const int sprite_I_offset = 0x1F9C2;
    public const int garnish_oam_flags_offset = 0x1F9FE;
    public const int sprite_unk3_offset = 0x1FA1C;
    public const int sprite_unk4_offset = 0x1FA2C;
    public const int sprite_unk5_offset = 0x1FA3C;
    public const int sprite_unk1_offset = 0x1FA4C;
    public const int swamola_x_lo_offset = 0x1FA5C;
    public const int alt_sprite_C_offset = 0x1FA6C;
    public const int alt_sprite_E_offset = 0x1FA7C;
    public const int alt_sprite_subtype2_offset = 0x1FA8C;
    public const int alt_sprite_height_above_shadow_offset = 0x1FA9C;
    public const int alt_sprite_delay_main_offset = 0x1FAAC;
    public const int byte_7FFABC_offset = 0x1FABC;
    public const int alt_sprite_I_offset = 0x1FACC;
    public const int alt_sprite_maybe_ignore_projectile_offset = 0x1FADC;
    public const int swamola_x_hi_offset = 0x1FB1C;
    public const int swamola_y_lo_offset = 0x1FBDC;
    public const int moldorm_x_lo_offset = 0x1FC00;
    public const int moldorm_x_hi__offset = 0x1FC80;
    public const int swamola_y_hi_offset = 0x1FC9C;
    public const int moldorm_y_lo_offset = 0x1FD00;
    public const int swamola_target_x_lo_offset = 0x1FD5C;
    public const int swamola_target_x_hi_offset = 0x1FD62;
    public const int swamola_target_y_lo_offset = 0x1FD68;
    public const int swamola_target_y_hi_offset = 0x1FD6E;
    public const int beamos_x_lo_offset = 0x1FD80;
    public const int beamos_x_hi_offset = 0x1FE00;
    public const int beamos_y_lo_offset = 0x1FE80;
    public const int beamos_y_hi_offset = 0x1FF00;
    public const int selectfile_arr1_offset = 0xBF;
    public const int selectfile_arr2_offset = 0xCA;
    public const int blastwall_var5_offset = 0x10000;
    public const int blastwall_var6_offset = 0x10008;
    public const int blastwall_var10_offset = 0x10020;
    public const int blastwall_var11_offset = 0x10030;
    public const int happiness_pond_y_vel_offset = 0x15800;
    public const int happiness_pond_x_vel_offset = 0x1580C;
    public const int happiness_pond_z_vel_offset = 0x15818;
    public const int happiness_pond_y_lo_offset = 0x15824;
    public const int happiness_pond_y_hi_offset = 0x15830;
    public const int happiness_pond_x_lo_offset = 0x1583C;
    public const int happiness_pond_x_hi_offset = 0x15848;
    public const int happiness_pond_z_offset = 0x15854;
    public const int happiness_pond_timer_offset = 0x15860;
    public const int happiness_pond_arr1_offset = 0x1586C;
    public const int happiness_pond_item_to_link_offset = 0x1587A;
    public const int happiness_pond_y_subpixel_offset = 0x15886;
    public const int happiness_pond_x_subpixel_offset = 0x15892;
    public const int happiness_pond_z_subpixel_offset = 0x1589E;
    public const int happiness_pond_step_offset = 0x158AA;
    public const int weathervane_arr3_offset = 0x15800;
    public const int weathervane_arr4_offset = 0x1580C;
    public const int weathervane_arr5_offset = 0x15818;
    public const int weathervane_arr6_offset = 0x15824;
    public const int weathervane_arr7_offset = 0x15830;
    public const int weathervane_arr8_offset = 0x1583C;
    public const int weathervane_arr9_offset = 0x15848;
    public const int weathervane_arr10_offset = 0x15854;
    public const int weathervane_arr11_offset = 0x15860;
    public const int weathervane_arr12_offset = 0x1586C;
    public const int messaging_buf_offset = 0x10000;
    public const int quake_arr1_offset = 0x15800;
    public const int quake_arr2_offset = 0x15805;
    public const int bombos_arr7_offset = 0x15820;
    public const int bombos_y_lo_offset = 0x15824;
    public const int bombos_y_hi_offset = 0x15864;
    public const int bombos_x_lo_offset = 0x158A4;
    public const int bombos_x_hi_offset = 0x158E4;
    public const int bombos_y_coord2_offset = 0x15924;
    public const int bombos_x_coord2_offset = 0x1592C;
    public const int bombos_arr3_offset = 0x15935;
    public const int bombos_arr4_offset = 0x15945;
    public const int bombos_y_coord_offset = 0x15955;
    public const int bombos_x_coord_offset = 0x159D5;
    public const int sprite_N_word_offset = 0xBC0;
    public const int sprite_where_in_overworld_offset = 0x1DF80;
    public const int alt_sprite_B_offset = 0x1FA5C;
    public const int vram_upload_data_offset = 0x1002;
    public const int vram_upload_tile_buf_offset = 0x1100;
    public const int overworld_tileattr_offset = 0x2000;
    public const int star_shaped_switches_tile_offset = 0x6A0;
    public const int dung_inter_starcases_offset = 0x6B0;
    public const int dung_stairs_table_1_offset = 0x6B8;
    public const int hdma_table_dynamic_orig_pos_offset = 0x1B00;
    public const int hdma_table_dynamic_offset = 0x1DBA0;
    public const int msu_resume_info_offset = 0x1DB60;
    public const int msu_resume_info_alt_offset = 0x1DB20;

    // --- Array Access Helper Methods ---

    public static ushort Get_tiledetect_which_y_pos(int i) => BitConverter.ToUInt16(g_ram, 0x51 + i * 2);
    public static void Set_tiledetect_which_y_pos(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x51 + i * 2);
    public static byte Get_dung_hdr_tag(int i) => g_ram[0xAE + i];
    public static void Set_dung_hdr_tag(int i, byte v) => g_ram[0xAE + i] = v;
    public static byte Get_ancilla_objprio(int i) => ancilla_objprio[i];
    public static void Set_ancilla_objprio(int i, byte v) => ancilla_objprio[i] = v;
    public static byte Get_ancilla_U(int i) => ancilla_U[i];
    public static void Set_ancilla_U(int i, byte v) => ancilla_U[i] = v;
    public static byte Get_ancilla_z_vel(int i) => ancilla_z_vel[i];
    public static void Set_ancilla_z_vel(int i, byte v) => ancilla_z_vel[i] = v;
    public static byte Get_ancilla_z(int i) => ancilla_z[i];
    public static void Set_ancilla_z(int i, byte v) => ancilla_z[i] = v;
    public static byte Get_ancilla_z_subpixel(int i) => ancilla_z_subpixel[i];
    public static void Set_ancilla_z_subpixel(int i, byte v) => ancilla_z_subpixel[i] = v;
    public static ushort Get_swimcoll_var3(int i) => BitConverter.ToUInt16(g_ram, 0x326 + i * 2);
    public static void Set_swimcoll_var3(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x326 + i * 2);
    public static ushort Get_swimcoll_var5(int i) => BitConverter.ToUInt16(g_ram, 0x32B + i * 2);
    public static void Set_swimcoll_var5(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x32B + i * 2);
    public static ushort Get_swimcoll_var1(int i) => BitConverter.ToUInt16(g_ram, 0x32F + i * 2);
    public static void Set_swimcoll_var1(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x32F + i * 2);
    public static ushort Get_swimcoll_var9(int i) => BitConverter.ToUInt16(g_ram, 0x334 + i * 2);
    public static void Set_swimcoll_var9(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x334 + i * 2);
    public static ushort Get_swimcoll_var11(int i) => BitConverter.ToUInt16(g_ram, 0x338 + i * 2);
    public static void Set_swimcoll_var11(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x338 + i * 2);
    public static ushort Get_swimcoll_var7(int i) => BitConverter.ToUInt16(g_ram, 0x33C + i * 2);
    public static void Set_swimcoll_var7(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x33C + i * 2);
    public static byte Get_ancilla_K(int i) => ancilla_K[i];
    public static void Set_ancilla_K(int i, byte v) => ancilla_K[i] = v;
    public static byte Get_ancilla_L(int i) => ancilla_L[i];
    public static void Set_ancilla_L(int i, byte v) => ancilla_L[i] = v;
    public static byte Get_ancilla_A(int i) => ancilla_A[i];
    public static void Set_ancilla_A(int i, byte v) => ancilla_A[i] = v;
    public static byte Get_ancilla_B(int i) => ancilla_B[i];
    public static void Set_ancilla_B(int i, byte v) => ancilla_B[i] = v;
    public static byte Get_ancilla_G(int i) => ancilla_G[i];
    public static void Set_ancilla_G(int i, byte v) => ancilla_G[i] = v;
    public static byte Get_ancilla_arr3(int i) => ancilla_arr3[i];
    public static void Set_ancilla_arr3(int i, byte v) => ancilla_arr3[i] = v;
    public static byte Get_ancilla_arr1(int i) => ancilla_arr1[i];
    public static void Set_ancilla_arr1(int i, byte v) => ancilla_arr1[i] = v;
    public static byte Get_ancilla_S(int i) => ancilla_S[i];
    public static void Set_ancilla_S(int i, byte v) => ancilla_S[i] = v;
    public static byte Get_ancilla_aux_timer(int i) => ancilla_aux_timer[i];
    public static void Set_ancilla_aux_timer(int i, byte v) => ancilla_aux_timer[i] = v;
    public static ushort Get_door_debris_x(int i) => BitConverter.ToUInt16(g_ram, 0x728 + i * 2);
    public static void Set_door_debris_x(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x728 + i * 2);
    public static ushort Get_door_debris_y(int i) => BitConverter.ToUInt16(g_ram, 0x732 + i * 2);
    public static void Set_door_debris_y(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x732 + i * 2);
    public static byte Get_door_debris_direction(int i) => g_ram[0x73c + i];
    public static void Set_door_debris_direction(int i, byte v) => g_ram[0x73c + i] = v;
    public static byte Get_ancilla_arr26(int i) => ancilla_arr26[i];
    public static void Set_ancilla_arr26(int i, byte v) => ancilla_arr26[i] = v;
    public static byte Get_ancilla_arr25(int i) => ancilla_arr25[i];
    public static void Set_ancilla_arr25(int i, byte v) => ancilla_arr25[i] = v;
    public static byte Get_ancilla_arr22(int i) => ancilla_arr22[i];
    public static void Set_ancilla_arr22(int i, byte v) => ancilla_arr22[i] = v;
    public static byte Get_ancilla_H(int i) => ancilla_H[i];
    public static void Set_ancilla_H(int i, byte v) => ancilla_H[i] = v;
    public static byte Get_ancilla_floor2(int i) => ancilla_floor2[i];
    public static void Set_ancilla_floor2(int i, byte v) => ancilla_floor2[i] = v;
    public static byte Get_ancilla_arr23(int i) => ancilla_arr23[i];
    public static void Set_ancilla_arr23(int i, byte v) => ancilla_arr23[i] = v;
    public static byte Get_ancilla_T(int i) => ancilla_T[i];
    public static void Set_ancilla_T(int i, byte v) => ancilla_T[i] = v;
    public static byte Get_ancilla_arr24(int i) => ancilla_arr24[i];
    public static void Set_ancilla_arr24(int i, byte v) => ancilla_arr24[i] = v;
    public static byte Get_ancilla_tile_attr(int i) => ancilla_tile_attr[i];
    public static void Set_ancilla_tile_attr(int i, byte v) => ancilla_tile_attr[i] = v;
    public static byte Get_ancilla_R(int i) => ancilla_R[i];
    public static void Set_ancilla_R(int i, byte v) => ancilla_R[i] = v;
    public static byte Get_dung_some_subpixel(int i) => g_ram[0x41C + i];
    public static void Set_dung_some_subpixel(int i, byte v) => g_ram[0x41C + i] = v;
    public static byte Get_dung_torch_timers(int i) => g_ram[0x4F0 + i];
    public static void Set_dung_torch_timers(int i, byte v) => g_ram[0x4F0 + i] = v;
    public static ushort Get_dung_replacement_tile_state(int i) => BitConverter.ToUInt16(g_ram, 0x500 + i * 2);
    public static void Set_dung_replacement_tile_state(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x500 + i * 2);
    public static ushort Get_dung_object_pos_in_objdata(int i) => BitConverter.ToUInt16(g_ram, 0x520 + i * 2);
    public static void Set_dung_object_pos_in_objdata(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x520 + i * 2);
    public static ushort Get_dung_object_tilemap_pos(int i) => BitConverter.ToUInt16(g_ram, 0x540 + i * 2);
    public static void Set_dung_object_tilemap_pos(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x540 + i * 2);
    public static ushort Get_replacement_tilemap_UL(int i) => BitConverter.ToUInt16(g_ram, 0x560 + i * 2);
    public static void Set_replacement_tilemap_UL(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x560 + i * 2);
    public static ushort Get_replacement_tilemap_LL(int i) => BitConverter.ToUInt16(g_ram, 0x580 + i * 2);
    public static void Set_replacement_tilemap_LL(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x580 + i * 2);
    public static ushort Get_replacement_tilemap_UR(int i) => BitConverter.ToUInt16(g_ram, 0x5A0 + i * 2);
    public static void Set_replacement_tilemap_UR(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x5A0 + i * 2);
    public static ushort Get_replacement_tilemap_LR(int i) => BitConverter.ToUInt16(g_ram, 0x5C0 + i * 2);
    public static void Set_replacement_tilemap_LR(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x5C0 + i * 2);
    public static ushort Get_pushedblocks_x_hi(int i) => BitConverter.ToUInt16(g_ram, 0x5E0 + i * 2);
    public static void Set_pushedblocks_x_hi(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x5E0 + i * 2);
    public static ushort Get_pushedblocks_x_lo(int i) => BitConverter.ToUInt16(g_ram, 0x5E4 + i * 2);
    public static void Set_pushedblocks_x_lo(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x5E4 + i * 2);
    public static ushort Get_pushedblocks_target(int i) => BitConverter.ToUInt16(g_ram, 0x5E8 + i * 2);
    public static void Set_pushedblocks_target(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x5E8 + i * 2);
    public static ushort Get_pushedblocks_y_hi(int i) => BitConverter.ToUInt16(g_ram, 0x5EC + i * 2);
    public static void Set_pushedblocks_y_hi(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x5EC + i * 2);
    public static ushort Get_pushedblocks_y_lo(int i) => BitConverter.ToUInt16(g_ram, 0x5F0 + i * 2);
    public static void Set_pushedblocks_y_lo(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x5F0 + i * 2);
    public static ushort Get_pushedblocks_subpixel(int i) => BitConverter.ToUInt16(g_ram, 0x5F4 + i * 2);
    public static void Set_pushedblocks_subpixel(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x5F4 + i * 2);
    public static ushort Get_pushedblock_facing(int i) => BitConverter.ToUInt16(g_ram, 0x5F8 + i * 2);
    public static void Set_pushedblock_facing(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x5F8 + i * 2);
    public static byte Get_index_of_changable_dungeon_objs(int i) => g_ram[0x5FC + i];
    public static void Set_index_of_changable_dungeon_objs(int i, byte v) => g_ram[0x5FC + i] = v;
    public static byte Get_dung_hdr_staircase_plane(int i) => g_ram[0x63D + i];
    public static void Set_dung_hdr_staircase_plane(int i, byte v) => g_ram[0x63D + i] = v;
    public static byte Get_byte_7E069E(int i) => g_ram[0x69E + i];
    public static void Set_byte_7E069E(int i, byte v) => g_ram[0x69E + i] = v;
    public static ushort Get_dung_toggle_floor_pos(int i) => BitConverter.ToUInt16(g_ram, 0x6C0 + i * 2);
    public static void Set_dung_toggle_floor_pos(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x6C0 + i * 2);
    public static ushort Get_dung_toggle_palace_pos(int i) => BitConverter.ToUInt16(g_ram, 0x6D0 + i * 2);
    public static void Set_dung_toggle_palace_pos(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x6D0 + i * 2);
    // port: the game has 6; a mod's room's 7th and on are kept outside the RAM (RoomStore)
    public static ushort Get_dung_chest_locations(int i) => i < 6 ? BitConverter.ToUInt16(g_ram, 0x6E0 + i * 2) : RoomStore.GetChestLocation(i);
    public static void Set_dung_chest_locations(int i, ushort v) { if (i < 6) BitConverter.GetBytes(v).CopyTo(g_ram, 0x6E0 + i * 2); else RoomStore.SetChestLocation(i, v); }
    public static ushort Get_dung_stairs_table_2(int i) => BitConverter.ToUInt16(g_ram, 0x6EC + i * 2);
    public static void Set_dung_stairs_table_2(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x6EC + i * 2);
    public static byte Get_extended_oam(int i) => g_ram[0xA00 + i];
    public static void Set_extended_oam(int i, byte v) => g_ram[0xA00 + i] = v;
    public static byte Get_bytewise_extended_oam(int i) => g_ram[0xA20 + i];
    public static void Set_bytewise_extended_oam(int i, byte v) => g_ram[0xA20 + i] = v;
    public static byte Get_overlord_type(int i) => g_ram[0xB00 + i];
    public static void Set_overlord_type(int i, byte v) => g_ram[0xB00 + i] = v;
    public static byte Get_overlord_x_lo(int i) => g_ram[0xB08 + i];
    public static void Set_overlord_x_lo(int i, byte v) => g_ram[0xB08 + i] = v;
    public static byte Get_overlord_x_hi(int i) => g_ram[0xB10 + i];
    public static void Set_overlord_x_hi(int i, byte v) => g_ram[0xB10 + i] = v;
    public static byte Get_overlord_y_lo(int i) => g_ram[0xB18 + i];
    public static void Set_overlord_y_lo(int i, byte v) => g_ram[0xB18 + i] = v;
    public static byte Get_overlord_y_hi(int i) => g_ram[0xB20 + i];
    public static void Set_overlord_y_hi(int i, byte v) => g_ram[0xB20 + i] = v;
    public static byte Get_overlord_gen1(int i) => g_ram[0xB28 + i];
    public static void Set_overlord_gen1(int i, byte v) => g_ram[0xB28 + i] = v;
    public static byte Get_overlord_gen2(int i) => g_ram[0xB30 + i];
    public static void Set_overlord_gen2(int i, byte v) => g_ram[0xB30 + i] = v;
    public static byte Get_overlord_gen3(int i) => g_ram[0xB38 + i];
    public static void Set_overlord_gen3(int i, byte v) => g_ram[0xB38 + i] = v;
    public static byte Get_overlord_floor(int i) => g_ram[0xB40 + i];
    public static void Set_overlord_floor(int i, byte v) => g_ram[0xB40 + i] = v;
    public static ushort Get_overlord_offset_sprite_pos(int i) => BitConverter.ToUInt16(g_ram, 0xB48 + i * 2);
    public static void Set_overlord_offset_sprite_pos(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0xB48 + i * 2);
    public static byte Get_sprite_stunned(int i) => sprite_stunned[i];
    public static void Set_sprite_stunned(int i, byte v) => sprite_stunned[i] = v;
    public static byte Get_sprite_flags(int i) => sprite_flags[i];
    public static void Set_sprite_flags(int i, byte v) => sprite_flags[i] = v;
    public static ushort Get_dungeon_room_history(int i) => BitConverter.ToUInt16(g_ram, 0xB80 + i * 2);
    public static void Set_dungeon_room_history(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0xB80 + i * 2);
    public static byte Get_sprite_obj_prio(int i) => sprite_obj_prio[i];
    public static void Set_sprite_obj_prio(int i, byte v) => sprite_obj_prio[i] = v;
    public static byte Get_sprite_ignore_projectile(int i) => sprite_ignore_projectile[i];
    public static void Set_sprite_ignore_projectile(int i, byte v) => sprite_ignore_projectile[i] = v;
    public static byte Get_sprite_unk2(int i) => sprite_unk2[i];
    public static void Set_sprite_unk2(int i, byte v) => sprite_unk2[i] = v;
    public static byte Get_sprite_N(int i) => sprite_N[i];
    public static void Set_sprite_N(int i, byte v) => sprite_N[i] = v;
    public static byte Get_sprite_flags5(int i) => sprite_flags5[i];
    public static void Set_sprite_flags5(int i, byte v) => sprite_flags5[i] = v;
    public static byte Get_ancilla_arr4(int i) => ancilla_arr4[i];
    public static void Set_ancilla_arr4(int i, byte v) => ancilla_arr4[i] = v;
    public static byte Get_ancilla_y_lo(int i) => ancilla_y_lo[i];
    public static void Set_ancilla_y_lo(int i, byte v) => ancilla_y_lo[i] = v;
    public static byte Get_ancilla_x_lo(int i) => ancilla_x_lo[i];
    public static void Set_ancilla_x_lo(int i, byte v) => ancilla_x_lo[i] = v;
    public static byte Get_ancilla_y_hi(int i) => ancilla_y_hi[i];
    public static void Set_ancilla_y_hi(int i, byte v) => ancilla_y_hi[i] = v;
    public static byte Get_ancilla_x_hi(int i) => ancilla_x_hi[i];
    public static void Set_ancilla_x_hi(int i, byte v) => ancilla_x_hi[i] = v;
    public static byte Get_ancilla_y_vel(int i) => ancilla_y_vel[i];
    public static void Set_ancilla_y_vel(int i, byte v) => ancilla_y_vel[i] = v;
    public static byte Get_ancilla_x_vel(int i) => ancilla_x_vel[i];
    public static void Set_ancilla_x_vel(int i, byte v) => ancilla_x_vel[i] = v;
    public static byte Get_ancilla_y_subpixel(int i) => ancilla_y_subpixel[i];
    public static void Set_ancilla_y_subpixel(int i, byte v) => ancilla_y_subpixel[i] = v;
    public static byte Get_ancilla_x_subpixel(int i) => ancilla_x_subpixel[i];
    public static void Set_ancilla_x_subpixel(int i, byte v) => ancilla_x_subpixel[i] = v;
    public static byte Get_ancilla_type(int i) => ancilla_type[i];
    public static void Set_ancilla_type(int i, byte v) => ancilla_type[i] = v;
    public static byte Get_ancilla_step(int i) => ancilla_step[i];
    public static void Set_ancilla_step(int i, byte v) => ancilla_step[i] = v;
    public static byte Get_ancilla_item_to_link(int i) => ancilla_item_to_link[i];
    public static void Set_ancilla_item_to_link(int i, byte v) => ancilla_item_to_link[i] = v;
    public static byte Get_ancilla_timer(int i) => ancilla_timer[i];
    public static void Set_ancilla_timer(int i, byte v) => ancilla_timer[i] = v;
    public static byte Get_ancilla_dir(int i) => ancilla_dir[i];
    public static void Set_ancilla_dir(int i, byte v) => ancilla_dir[i] = v;
    public static byte Get_ancilla_floor(int i) => ancilla_floor[i];
    public static void Set_ancilla_floor(int i, byte v) => ancilla_floor[i] = v;
    public static byte Get_ancilla_oam_idx(int i) => ancilla_oam_idx[i];
    public static void Set_ancilla_oam_idx(int i, byte v) => ancilla_oam_idx[i] = v;
    public static byte Get_ancilla_numspr(int i) => ancilla_numspr[i];
    public static void Set_ancilla_numspr(int i, byte v) => ancilla_numspr[i] = v;
    public static byte Get_sprite_room(int i) => sprite_room[i];
    public static void Set_sprite_room(int i, byte v) => sprite_room[i] = v;
    public static byte Get_sprite_defl_bits(int i) => sprite_defl_bits[i];
    public static void Set_sprite_defl_bits(int i, byte v) => sprite_defl_bits[i] = v;
    public static byte Get_sprite_die_action(int i) => sprite_die_action[i];
    public static void Set_sprite_die_action(int i, byte v) => sprite_die_action[i] = v;
    public static byte Get_overlord_spawned_in_area(int i) => g_ram[0xCCA + i];
    public static void Set_overlord_spawned_in_area(int i, byte v) => g_ram[0xCCA + i] = v;
    public static byte Get_sprite_bump_damage(int i) => sprite_bump_damage[i];
    public static void Set_sprite_bump_damage(int i, byte v) => sprite_bump_damage[i] = v;
    public static byte Get_sprite_give_damage(int i) => sprite_give_damage[i];
    public static void Set_sprite_give_damage(int i, byte v) => sprite_give_damage[i] = v;
    public static byte Get_sprite_y_lo(int i) => sprite_y_lo[i];
    public static void Set_sprite_y_lo(int i, byte v) => sprite_y_lo[i] = v;
    public static byte Get_sprite_x_lo(int i) => sprite_x_lo[i];
    public static void Set_sprite_x_lo(int i, byte v) => sprite_x_lo[i] = v;
    public static byte Get_sprite_y_hi(int i) => sprite_y_hi[i];
    public static void Set_sprite_y_hi(int i, byte v) => sprite_y_hi[i] = v;
    public static byte Get_sprite_x_hi(int i) => sprite_x_hi[i];
    public static void Set_sprite_x_hi(int i, byte v) => sprite_x_hi[i] = v;
    public static byte Get_sprite_y_vel(int i) => sprite_y_vel[i];
    public static void Set_sprite_y_vel(int i, byte v) => sprite_y_vel[i] = v;
    public static byte Get_sprite_x_vel(int i) => sprite_x_vel[i];
    public static void Set_sprite_x_vel(int i, byte v) => sprite_x_vel[i] = v;
    public static byte Get_sprite_y_subpixel(int i) => sprite_y_subpixel[i];
    public static void Set_sprite_y_subpixel(int i, byte v) => sprite_y_subpixel[i] = v;
    public static byte Get_sprite_x_subpixel(int i) => sprite_x_subpixel[i];
    public static void Set_sprite_x_subpixel(int i, byte v) => sprite_x_subpixel[i] = v;
    public static byte Get_sprite_ai_state(int i) => sprite_ai_state[i];
    public static void Set_sprite_ai_state(int i, byte v) => sprite_ai_state[i] = v;
    public static byte Get_sprite_A(int i) => sprite_A[i];
    public static void Set_sprite_A(int i, byte v) => sprite_A[i] = v;
    public static byte Get_sprite_B(int i) => sprite_B[i];
    public static void Set_sprite_B(int i, byte v) => sprite_B[i] = v;
    public static byte Get_sprite_C(int i) => sprite_C[i];
    public static void Set_sprite_C(int i, byte v) => sprite_C[i] = v;
    public static byte Get_sprite_graphics(int i) => sprite_graphics[i];
    public static void Set_sprite_graphics(int i, byte v) => sprite_graphics[i] = v;
    public static byte Get_sprite_state(int i) => sprite_state[i];
    public static void Set_sprite_state(int i, byte v) => sprite_state[i] = v;
    public static byte Get_sprite_D(int i) => sprite_D[i];
    public static void Set_sprite_D(int i, byte v) => sprite_D[i] = v;
    public static byte Get_sprite_delay_main(int i) => sprite_delay_main[i];
    public static void Set_sprite_delay_main(int i, byte v) => sprite_delay_main[i] = v;
    public static byte Get_sprite_delay_aux1(int i) => sprite_delay_aux1[i];
    public static void Set_sprite_delay_aux1(int i, byte v) => sprite_delay_aux1[i] = v;
    public static byte Get_sprite_delay_aux2(int i) => sprite_delay_aux2[i];
    public static void Set_sprite_delay_aux2(int i, byte v) => sprite_delay_aux2[i] = v;
    public static byte Get_sprite_type(int i) => sprite_type[i];
    public static void Set_sprite_type(int i, byte v) => sprite_type[i] = v;
    public static byte Get_sprite_subtype(int i) => sprite_subtype[i];
    public static void Set_sprite_subtype(int i, byte v) => sprite_subtype[i] = v;
    public static byte Get_sprite_flags2(int i) => sprite_flags2[i];
    public static void Set_sprite_flags2(int i, byte v) => sprite_flags2[i] = v;
    public static byte Get_sprite_health(int i) => sprite_health[i];
    public static void Set_sprite_health(int i, byte v) => sprite_health[i] = v;
    public static byte Get_sprite_flags3(int i) => sprite_flags3[i];
    public static void Set_sprite_flags3(int i, byte v) => sprite_flags3[i] = v;
    public static byte Get_sprite_wallcoll(int i) => sprite_wallcoll[i];
    public static void Set_sprite_wallcoll(int i, byte v) => sprite_wallcoll[i] = v;
    public static byte Get_sprite_subtype2(int i) => sprite_subtype2[i];
    public static void Set_sprite_subtype2(int i, byte v) => sprite_subtype2[i] = v;
    public static byte Get_sprite_E(int i) => sprite_E[i];
    public static void Set_sprite_E(int i, byte v) => sprite_E[i] = v;
    public static byte Get_sprite_F(int i) => sprite_F[i];
    public static void Set_sprite_F(int i, byte v) => sprite_F[i] = v;
    public static byte Get_sprite_head_dir(int i) => sprite_head_dir[i];
    public static void Set_sprite_head_dir(int i, byte v) => sprite_head_dir[i] = v;
    public static byte Get_sprite_anim_clock(int i) => sprite_anim_clock[i];
    public static void Set_sprite_anim_clock(int i, byte v) => sprite_anim_clock[i] = v;
    public static byte Get_sprite_G(int i) => sprite_G[i];
    public static void Set_sprite_G(int i, byte v) => sprite_G[i] = v;
    public static byte Get_sprite_delay_aux3(int i) => sprite_delay_aux3[i];
    public static void Set_sprite_delay_aux3(int i, byte v) => sprite_delay_aux3[i] = v;
    public static byte Get_sprite_hit_timer(int i) => sprite_hit_timer[i];
    public static void Set_sprite_hit_timer(int i, byte v) => sprite_hit_timer[i] = v;
    public static byte Get_sprite_pause(int i) => sprite_pause[i];
    public static void Set_sprite_pause(int i, byte v) => sprite_pause[i] = v;
    public static byte Get_sprite_delay_aux4(int i) => sprite_delay_aux4[i];
    public static void Set_sprite_delay_aux4(int i, byte v) => sprite_delay_aux4[i] = v;
    public static byte Get_sprite_floor(int i) => sprite_floor[i];
    public static void Set_sprite_floor(int i, byte v) => sprite_floor[i] = v;
    public static byte Get_sprite_y_recoil(int i) => sprite_y_recoil[i];
    public static void Set_sprite_y_recoil(int i, byte v) => sprite_y_recoil[i] = v;
    public static byte Get_sprite_x_recoil(int i) => sprite_x_recoil[i];
    public static void Set_sprite_x_recoil(int i, byte v) => sprite_x_recoil[i] = v;
    public static byte Get_sprite_oam_flags(int i) => sprite_oam_flags[i];
    public static void Set_sprite_oam_flags(int i, byte v) => sprite_oam_flags[i] = v;
    public static byte Get_sprite_flags4(int i) => sprite_flags4[i];
    public static void Set_sprite_flags4(int i, byte v) => sprite_flags4[i] = v;
    public static byte Get_sprite_z(int i) => sprite_z[i];
    public static void Set_sprite_z(int i, byte v) => sprite_z[i] = v;
    public static byte Get_sprite_z_vel(int i) => sprite_z_vel[i];
    public static void Set_sprite_z_vel(int i, byte v) => sprite_z_vel[i] = v;
    public static byte Get_sprite_z_subpos(int i) => sprite_z_subpos[i];
    public static void Set_sprite_z_subpos(int i, byte v) => sprite_z_subpos[i] = v;
    public static byte Get_prizes_arr1(int i) => g_ram[0xFC7 + i];
    public static void Set_prizes_arr1(int i, byte v) => g_ram[0xFC7 + i] = v;
    public static ushort Get_oam_region_base(int i) => BitConverter.ToUInt16(g_ram, 0xFE0 + i * 2);
    public static void Set_oam_region_base(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0xFE0 + i * 2);
    public static ushort Get_oam_alloc_arr1(int i) => BitConverter.ToUInt16(g_ram, 0xFEC + i * 2);
    public static void Set_oam_alloc_arr1(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0xFEC + i * 2);
    // (port: a mod's room's door slots 16+ are DoorSlots')
    public static ushort Get_door_type_and_slot(int i) => i >= 16 ? DoorSlots.GetTypeAndSlot(i) : BitConverter.ToUInt16(g_ram, 0x1980 + i * 2);
    public static void Set_door_type_and_slot(int i, ushort v) { if (i >= 16) DoorSlots.SetTypeAndSlot(i, v); else BitConverter.GetBytes(v).CopyTo(g_ram, 0x1980 + i * 2); }
    public static ushort Get_dung_door_tilemap_address(int i) => i >= 16 ? DoorSlots.GetTilemap(i) : BitConverter.ToUInt16(g_ram, 0x19A0 + i * 2);
    public static void Set_dung_door_tilemap_address(int i, ushort v) { if (i >= 16) DoorSlots.SetTilemap(i, v); else BitConverter.GetBytes(v).CopyTo(g_ram, 0x19A0 + i * 2); }
    public static ushort Get_dung_door_direction(int i) => i >= 16 ? DoorSlots.GetDirection(i) : BitConverter.ToUInt16(g_ram, 0x19C0 + i * 2);
    public static void Set_dung_door_direction(int i, ushort v) { if (i >= 16) DoorSlots.SetDirection(i, v); else BitConverter.GetBytes(v).CopyTo(g_ram, 0x19C0 + i * 2); }
    public static ushort Get_dung_exit_door_addresses(int i) => BitConverter.ToUInt16(g_ram, 0x19E2 + i * 2);
    public static void Set_dung_exit_door_addresses(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x19E2 + i * 2);
    public static byte Get_tagalong_y_lo(int i) => g_ram[0x1A00 + i];
    public static void Set_tagalong_y_lo(int i, byte v) => g_ram[0x1A00 + i] = v;
    public static byte Get_tagalong_y_hi(int i) => g_ram[0x1A14 + i];
    public static void Set_tagalong_y_hi(int i, byte v) => g_ram[0x1A14 + i] = v;
    public static byte Get_tagalong_x_lo(int i) => g_ram[0x1A28 + i];
    public static void Set_tagalong_x_lo(int i, byte v) => g_ram[0x1A28 + i] = v;
    public static byte Get_tagalong_x_hi(int i) => g_ram[0x1A3C + i];
    public static void Set_tagalong_x_hi(int i, byte v) => g_ram[0x1A3C + i] = v;
    public static byte Get_tagalong_z(int i) => g_ram[0x1A50 + i];
    public static void Set_tagalong_z(int i, byte v) => g_ram[0x1A50 + i] = v;
    public static byte Get_tagalong_layerbits(int i) => g_ram[0x1A64 + i];
    public static void Set_tagalong_layerbits(int i, byte v) => g_ram[0x1A64 + i] = v;
    public static byte Get_bird_travel_x_lo(int i) => g_ram[0x1AB0 + i];
    public static void Set_bird_travel_x_lo(int i, byte v) => g_ram[0x1AB0 + i] = v;
    public static byte Get_bird_travel_x_hi(int i) => g_ram[0x1AC0 + i];
    public static void Set_bird_travel_x_hi(int i, byte v) => g_ram[0x1AC0 + i] = v;
    public static byte Get_bird_travel_y_lo(int i) => g_ram[0x1AD0 + i];
    public static void Set_bird_travel_y_lo(int i, byte v) => g_ram[0x1AD0 + i] = v;
    public static byte Get_bird_travel_y_hi(int i) => g_ram[0x1AE0 + i];
    public static void Set_bird_travel_y_hi(int i, byte v) => g_ram[0x1AE0 + i] = v;
    public static byte Get_birdtravel_var1(int i) => g_ram[0x1AF0 + i];
    public static void Set_birdtravel_var1(int i, byte v) => g_ram[0x1AF0 + i] = v;
    public static byte Get_dialogue_number(int i) => g_ram[0x1CF2 + i];
    public static void Set_dialogue_number(int i, byte v) => g_ram[0x1CF2 + i] = v;
    public static byte Get_alt_sprite_state(int i) => g_ram[0x1D00 + i];
    public static void Set_alt_sprite_state(int i, byte v) => g_ram[0x1D00 + i] = v;
    public static byte Get_alt_sprite_type(int i) => g_ram[0x1D10 + i];
    public static void Set_alt_sprite_type(int i, byte v) => g_ram[0x1D10 + i] = v;
    public static byte Get_alt_sprite_x_lo(int i) => g_ram[0x1D20 + i];
    public static void Set_alt_sprite_x_lo(int i, byte v) => g_ram[0x1D20 + i] = v;
    public static byte Get_alt_sprite_x_hi(int i) => g_ram[0x1D30 + i];
    public static void Set_alt_sprite_x_hi(int i, byte v) => g_ram[0x1D30 + i] = v;
    public static byte Get_alt_sprite_y_lo(int i) => g_ram[0x1D40 + i];
    public static void Set_alt_sprite_y_lo(int i, byte v) => g_ram[0x1D40 + i] = v;
    public static byte Get_alt_sprite_y_hi(int i) => g_ram[0x1D50 + i];
    public static void Set_alt_sprite_y_hi(int i, byte v) => g_ram[0x1D50 + i] = v;
    public static byte Get_alt_sprite_graphics(int i) => g_ram[0x1D60 + i];
    public static void Set_alt_sprite_graphics(int i, byte v) => g_ram[0x1D60 + i] = v;
    public static byte Get_alt_sprite_A(int i) => g_ram[0x1D70 + i];
    public static void Set_alt_sprite_A(int i, byte v) => g_ram[0x1D70 + i] = v;
    public static byte Get_alt_sprite_head_dir(int i) => g_ram[0x1D80 + i];
    public static void Set_alt_sprite_head_dir(int i, byte v) => g_ram[0x1D80 + i] = v;
    public static byte Get_alt_sprite_oam_flags(int i) => g_ram[0x1D90 + i];
    public static void Set_alt_sprite_oam_flags(int i, byte v) => g_ram[0x1D90 + i] = v;
    public static byte Get_alt_sprite_obj_prio(int i) => g_ram[0x1DA0 + i];
    public static void Set_alt_sprite_obj_prio(int i, byte v) => g_ram[0x1DA0 + i] = v;
    public static byte Get_alt_sprite_D(int i) => g_ram[0x1DB0 + i];
    public static void Set_alt_sprite_D(int i, byte v) => g_ram[0x1DB0 + i] = v;
    public static byte Get_alt_sprite_flags2(int i) => g_ram[0x1DC0 + i];
    public static void Set_alt_sprite_flags2(int i, byte v) => g_ram[0x1DC0 + i] = v;
    public static byte Get_alt_sprite_floor(int i) => g_ram[0x1DD0 + i];
    public static void Set_alt_sprite_floor(int i, byte v) => g_ram[0x1DD0 + i] = v;
    public static byte Get_alt_sprite_spawned_flag(int i) => g_ram[0x1DE0 + i];
    public static void Set_alt_sprite_spawned_flag(int i, byte v) => g_ram[0x1DE0 + i] = v;
    public static byte Get_alt_sprite_flags3(int i) => g_ram[0x1DF0 + i];
    public static void Set_alt_sprite_flags3(int i, byte v) => g_ram[0x1DF0 + i] = v;
    public static byte Get_intro_sprite_isinited(int i) => g_ram[0x1E10 + i];
    public static void Set_intro_sprite_isinited(int i, byte v) => g_ram[0x1E10 + i] = v;
    public static byte Get_intro_sprite_subtype(int i) => g_ram[0x1E18 + i];
    public static void Set_intro_sprite_subtype(int i, byte v) => g_ram[0x1E18 + i] = v;
    public static byte Get_intro_sprite_state(int i) => g_ram[0x1E20 + i];
    public static void Set_intro_sprite_state(int i, byte v) => g_ram[0x1E20 + i] = v;
    public static byte Get_intro_x_subpixel(int i) => g_ram[0x1E28 + i];
    public static void Set_intro_x_subpixel(int i, byte v) => g_ram[0x1E28 + i] = v;
    public static byte Get_intro_x_lo(int i) => g_ram[0x1E30 + i];
    public static void Set_intro_x_lo(int i, byte v) => g_ram[0x1E30 + i] = v;
    public static byte Get_intro_x_hi(int i) => g_ram[0x1E38 + i];
    public static void Set_intro_x_hi(int i, byte v) => g_ram[0x1E38 + i] = v;
    public static byte Get_intro_y_subpixel(int i) => g_ram[0x1E40 + i];
    public static void Set_intro_y_subpixel(int i, byte v) => g_ram[0x1E40 + i] = v;
    public static byte Get_intro_y_lo(int i) => g_ram[0x1E48 + i];
    public static void Set_intro_y_lo(int i, byte v) => g_ram[0x1E48 + i] = v;
    public static byte Get_intro_y_hi(int i) => g_ram[0x1E50 + i];
    public static void Set_intro_y_hi(int i, byte v) => g_ram[0x1E50 + i] = v;
    public static byte Get_intro_x_vel(int i) => g_ram[0x1E58 + i];
    public static void Set_intro_x_vel(int i, byte v) => g_ram[0x1E58 + i] = v;
    public static byte Get_intro_y_vel(int i) => g_ram[0x1E60 + i];
    public static void Set_intro_y_vel(int i, byte v) => g_ram[0x1E60 + i] = v;
    public static byte Get_poly_arr_x(int i) => g_ram[0x1F60 + i];
    public static void Set_poly_arr_x(int i, byte v) => g_ram[0x1F60 + i] = v;
    public static byte Get_poly_arr_y(int i) => g_ram[0x1F88 + i];
    public static void Set_poly_arr_y(int i, byte v) => g_ram[0x1F88 + i] = v;
    public static byte Get_poly_xy_coords(int i) => g_ram[0x1FC0 + i];
    public static void Set_poly_xy_coords(int i, byte v) => g_ram[0x1FC0 + i] = v;
    public static ushort Get_dung_bg2(int i) => BitConverter.ToUInt16(g_ram, 0x2000 + i * 2);
    public static void Set_dung_bg2(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x2000 + i * 2);
    public static ushort Get_dung_bg1(int i) => BitConverter.ToUInt16(g_ram, 0x4000 + i * 2);
    public static void Set_dung_bg1(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x4000 + i * 2);
    public static byte Get_dung_hdr_travel_destinations(int i) => g_ram[0xC000 + i];
    public static void Set_dung_hdr_travel_destinations(int i, byte v) => g_ram[0xC000 + i] = v;
    public static ushort Get_agahnim_pal_setting(int i) => BitConverter.ToUInt16(g_ram, 0xC019 + i * 2);
    public static void Set_agahnim_pal_setting(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0xC019 + i * 2);
    public static byte Get_vwf_arr(int i) => g_ram[0xC230 + i];
    public static void Set_vwf_arr(int i, byte v) => g_ram[0xC230 + i] = v;
    public static ushort Get_aux_palette_buffer(int i) => BitConverter.ToUInt16(g_ram, 0xC300 + i * 2);
    public static void Set_aux_palette_buffer(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0xC300 + i * 2);
    public static ushort Get_main_palette_buffer(int i) => BitConverter.ToUInt16(g_ram, 0xC500 + i * 2);
    public static void Set_main_palette_buffer(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0xC500 + i * 2);
    public static ushort Get_hud_tile_indices_buffer(int i) => BitConverter.ToUInt16(g_ram, 0xC700 + i * 2);
    public static void Set_hud_tile_indices_buffer(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0xC700 + i * 2);
    public static ushort Get_moving_wall_arr1(int i) => BitConverter.ToUInt16(g_ram, 0xC880 + i * 2);
    public static void Set_moving_wall_arr1(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0xC880 + i * 2);
    public static byte Get_polyhedral_buffer(int i) => g_ram[0xE800 + i];
    public static void Set_polyhedral_buffer(int i, byte v) => g_ram[0xE800 + i] = v;
    // Port: rooms 0x140+ (mods' rooms only) keep their flags in RoomStore, past the save file's table.
    public static ushort Get_save_dung_info(int i) => RoomStore.IsExt(i) ? RoomStore.GetExt(RoomStore.ExtFlags, i) : BitConverter.ToUInt16(g_ram, 0xF000 + i * 2);
    public static void Set_save_dung_info(int i, ushort v) { if (RoomStore.IsExt(i)) RoomStore.SetExt(RoomStore.ExtFlags, i, v); else BitConverter.GetBytes(v).CopyTo(g_ram, 0xF000 + i * 2); }
    public static byte Get_save_ow_event_info(int i) => g_ram[0xF280 + i];
    public static void Set_save_ow_event_info(int i, byte v) => g_ram[0xF280 + i] = v;
    public static byte Get_link_bottle_info(int i) => g_ram[0xF35C + i];
    public static void Set_link_bottle_info(int i, byte v) => g_ram[0xF35C + i] = v;
    // port: universal small keys (GameHost.Items.UniversalKeys): one count, the castle's, for every dungeon of the game
    public static byte Get_link_keys_earned_per_dungeon(int i) => g_ram[0xF37C + (GameHost.Items.UniversalKeys && i < 16 ? 0 : i)];
    public static void Set_link_keys_earned_per_dungeon(int i, byte v) => g_ram[0xF37C + (GameHost.Items.UniversalKeys && i < 16 ? 0 : i)] = v;
    public static ushort Get_deaths_per_palace(int i) => BitConverter.ToUInt16(g_ram, 0xF3E7 + i * 2);
    public static void Set_deaths_per_palace(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0xF3E7 + i * 2);
    public static ushort Get_pots_revealed_in_room(int i) => RoomStore.IsExt(i) ? RoomStore.GetExt(RoomStore.ExtPots, i) : BitConverter.ToUInt16(g_ram, 0xF580 + i * 2);
    public static void Set_pots_revealed_in_room(int i, ushort v) { if (RoomStore.IsExt(i)) RoomStore.SetExt(RoomStore.ExtPots, i, v); else BitConverter.GetBytes(v).CopyTo(g_ram, 0xF580 + i * 2); }
    public static ushort Get_memorized_tile_addr(int i) => BitConverter.ToUInt16(g_ram, 0xF800 + i * 2);
    public static void Set_memorized_tile_addr(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0xF800 + i * 2);
    public static ushort Get_memorized_tile_value(int i) => BitConverter.ToUInt16(g_ram, 0xFA00 + i * 2);
    public static void Set_memorized_tile_value(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0xFA00 + i * 2);
    public static ushort Get_word_7EFA40(int i) => BitConverter.ToUInt16(g_ram, 0xFA40 + i * 2);
    public static void Set_word_7EFA40(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0xFA40 + i * 2);
    public static ushort Get_dung_torch_data(int i) => BitConverter.ToUInt16(g_ram, 0xFB40 + i * 2);
    public static void Set_dung_torch_data(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0xFB40 + i * 2);
    public static byte Get_overworld_sprite_gfx(int i) => g_ram[0xFCC0 + (GameHost.InModWorld?.PropsArea(i) ?? i)];   // port: mod's world
    public static void Set_overworld_sprite_gfx(int i, byte v) => g_ram[0xFCC0 + i] = v;
    public static byte Get_overworld_sprite_palettes(int i) => g_ram[0xFD40 + (GameHost.InModWorld?.PropsArea(i) ?? i)];   // port: mod's world
    public static void Set_overworld_sprite_palettes(int i, byte v) => g_ram[0xFD40 + i] = v;
    public static byte Get_attributes_for_tile(int i) => g_ram[0xFE00 + i];
    public static void Set_attributes_for_tile(int i, byte v) => g_ram[0xFE00 + i] = v;
    public static byte Get_skullwoodsfire_var0(int i) => g_ram[0x10000 + i];
    public static void Set_skullwoodsfire_var0(int i, byte v) => g_ram[0x10000 + i] = v;
    public static byte Get_skullwoodsfire_var5(int i) => g_ram[0x10008 + i];
    public static void Set_skullwoodsfire_var5(int i, byte v) => g_ram[0x10008 + i] = v;
    public static ushort Get_skullwoodsfire_y_arr(int i) => BitConverter.ToUInt16(g_ram, 0x10020 + i * 2);
    public static void Set_skullwoodsfire_y_arr(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x10020 + i * 2);
    public static ushort Get_skullwoodsfire_x_arr(int i) => BitConverter.ToUInt16(g_ram, 0x10030 + i * 2);
    public static void Set_skullwoodsfire_x_arr(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x10030 + i * 2);
    public static byte Get_blastwall_var12(int i) => g_ram[0x10040 + i];
    public static void Set_blastwall_var12(int i, byte v) => g_ram[0x10040 + i] = v;
    public static byte Get_messaging_text_buffer(int i) => g_ram[0x11200 + i];
    public static void Set_messaging_text_buffer(int i, byte v) => g_ram[0x11200 + i] = v;
    public static byte Get_dung_bg2_attr_table(int i) => g_ram[0x12000 + i];
    public static void Set_dung_bg2_attr_table(int i, byte v) => g_ram[0x12000 + i] = v;
    public static byte Get_dung_bg1_attr_table(int i) => g_ram[0x13000 + i];
    public static void Set_dung_bg1_attr_table(int i, byte v) => g_ram[0x13000 + i] = v;
    public static byte Get_map16_decode_0(int i) => g_ram[0x14400 + i];
    public static void Set_map16_decode_0(int i, byte v) => g_ram[0x14400 + i] = v;
    public static byte Get_map16_decode_1(int i) => g_ram[0x14410 + i];
    public static void Set_map16_decode_1(int i, byte v) => g_ram[0x14410 + i] = v;
    public static byte Get_map16_decode_2(int i) => g_ram[0x14420 + i];
    public static void Set_map16_decode_2(int i, byte v) => g_ram[0x14420 + i] = v;
    public static byte Get_map16_decode_3(int i) => g_ram[0x14430 + i];
    public static void Set_map16_decode_3(int i, byte v) => g_ram[0x14430 + i] = v;
    public static byte Get_breaktowerseal_var3(int i) => g_ram[0x15800 + i];
    public static void Set_breaktowerseal_var3(int i, byte v) => g_ram[0x15800 + i] = v;
    public static byte Get_breaktowerseal_base_sparkle_y_lo(int i) => g_ram[0x15817 + i];
    public static void Set_breaktowerseal_base_sparkle_y_lo(int i, byte v) => g_ram[0x15817 + i] = v;
    public static byte Get_breaktowerseal_base_sparkle_y_hi(int i) => g_ram[0x1581F + i];
    public static void Set_breaktowerseal_base_sparkle_y_hi(int i, byte v) => g_ram[0x1581F + i] = v;
    public static byte Get_breaktowerseal_base_sparkle_x_lo(int i) => g_ram[0x15827 + i];
    public static void Set_breaktowerseal_base_sparkle_x_lo(int i, byte v) => g_ram[0x15827 + i] = v;
    public static byte Get_breaktowerseal_base_sparkle_x_hi(int i) => g_ram[0x1582F + i];
    public static void Set_breaktowerseal_base_sparkle_x_hi(int i, byte v) => g_ram[0x1582F + i] = v;
    public static byte Get_breaktowerseal_sparkle_var1(int i) => g_ram[0x15837 + i];
    public static void Set_breaktowerseal_sparkle_var1(int i, byte v) => g_ram[0x15837 + i] = v;
    public static byte Get_breaktowerseal_sparkle_y_lo(int i) => g_ram[0x1584F + i];
    public static void Set_breaktowerseal_sparkle_y_lo(int i, byte v) => g_ram[0x1584F + i] = v;
    public static byte Get_breaktowerseal_sparkle_y_hi(int i) => g_ram[0x15867 + i];
    public static void Set_breaktowerseal_sparkle_y_hi(int i, byte v) => g_ram[0x15867 + i] = v;
    public static byte Get_breaktowerseal_sparkle_x_lo(int i) => g_ram[0x1587F + i];
    public static void Set_breaktowerseal_sparkle_x_lo(int i, byte v) => g_ram[0x1587F + i] = v;
    public static byte Get_breaktowerseal_sparkle_x_hi(int i) => g_ram[0x15897 + i];
    public static void Set_breaktowerseal_sparkle_x_hi(int i, byte v) => g_ram[0x15897 + i] = v;
    public static byte Get_breaktowerseal_sparkle_var2(int i) => g_ram[0x158AF + i];
    public static void Set_breaktowerseal_sparkle_var2(int i, byte v) => g_ram[0x158AF + i] = v;
    public static byte Get_overworld_music(int i) => GameHost.InModWorld is { } mw ? ModWorldMusic(mw, i)   // port: mod's world
        : GameHost.World.PlaysSongList && GameCode.Has(CodeDifference.OverworldMusicByRules) ? Overworld.SongListOutsideRam(i) : g_ram[0x15B00 + i];   // port: a version with no list in RAM
    // port: a mod's world area's music: its own track (a mod's choice) with the ambient sound of the game area it looks like
    private static byte ModWorldMusic(IModWorldHost mw, int i)
    {
        int area = mw.PropsArea(i);
        byte m = GameCode.Has(CodeDifference.OverworldMusicByRules) ? Overworld.SongListOutsideRam(area) : g_ram[0x15B00 + area];
        return mw.MusicOf(i) is int t and >= 0 ? (byte)(m & 0xf0 | t & 0x0f) : m;
    }
    public static void Set_overworld_music(int i, byte v) => g_ram[0x15B00 + i] = v;
    public static byte Get_freeRam(int i) => g_ram[0x15BA0 + i];
    public static void Set_freeRam(int i, byte v) => g_ram[0x15BA0 + i] = v;
    public static byte Get_enemy_damage_data(int i) => g_ram[0x16000 + i];
    public static void Set_enemy_damage_data(int i, byte v) => g_ram[0x16000 + i] = v;
    public static ushort Get_hdma_table_unused(int i) => BitConverter.ToUInt16(g_ram, 0x17000 + i * 2);
    public static void Set_hdma_table_unused(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x17000 + i * 2);
    public static byte Get_kTextDialoguePointers(int i) => g_ram[0x171C0 + i];
    public static void Set_kTextDialoguePointers(int i, byte v) => g_ram[0x171C0 + i] = v;
    public static ushort Get_mapbak_palette(int i) => BitConverter.ToUInt16(g_ram, 0x1DD80 + i * 2);
    public static void Set_mapbak_palette(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x1DD80 + i * 2);
    public static ushort Get_sprite_where_in_room(int i) => BitConverter.ToUInt16(g_ram, 0x1DF80 + i * 2);
    public static void Set_sprite_where_in_room(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x1DF80 + i * 2);
    public static byte Get_overworld_sprite_was_loaded(int i) => g_ram[0x1EF80 + i];
    public static void Set_overworld_sprite_was_loaded(int i, byte v) => g_ram[0x1EF80 + i] = v;
    public static byte Get_garnish_type(int i) => garnish_type[i];
    public static void Set_garnish_type(int i, byte v) => garnish_type[i] = v;
    public static byte Get_garnish_y_lo(int i) => garnish_y_lo[i];
    public static void Set_garnish_y_lo(int i, byte v) => garnish_y_lo[i] = v;
    public static byte Get_garnish_x_lo(int i) => garnish_x_lo[i];
    public static void Set_garnish_x_lo(int i, byte v) => garnish_x_lo[i] = v;
    public static byte Get_garnish_y_hi(int i) => garnish_y_hi[i];
    public static void Set_garnish_y_hi(int i, byte v) => garnish_y_hi[i] = v;
    public static byte Get_garnish_x_hi(int i) => garnish_x_hi[i];
    public static void Set_garnish_x_hi(int i, byte v) => garnish_x_hi[i] = v;
    public static byte Get_garnish_y_vel(int i) => garnish_y_vel[i];
    public static void Set_garnish_y_vel(int i, byte v) => garnish_y_vel[i] = v;
    public static byte Get_garnish_x_vel(int i) => garnish_x_vel[i];
    public static void Set_garnish_x_vel(int i, byte v) => garnish_x_vel[i] = v;
    public static byte Get_garnish_y_subpixel(int i) => garnish_y_subpixel[i];
    public static void Set_garnish_y_subpixel(int i, byte v) => garnish_y_subpixel[i] = v;
    public static byte Get_garnish_x_subpixel(int i) => garnish_x_subpixel[i];
    public static void Set_garnish_x_subpixel(int i, byte v) => garnish_x_subpixel[i] = v;
    public static byte Get_garnish_countdown(int i) => garnish_countdown[i];
    public static void Set_garnish_countdown(int i, byte v) => garnish_countdown[i] = v;
    public static byte Get_garnish_sprite(int i) => garnish_sprite[i];
    public static void Set_garnish_sprite(int i, byte v) => garnish_sprite[i] = v;
    public static byte Get_garnish_anim_5(int i) => garnish_anim_5[i];
    public static void Set_garnish_anim_5(int i, byte v) => garnish_anim_5[i] = v;
    public static byte Get_garnish_floor(int i) => garnish_floor[i];
    public static void Set_garnish_floor(int i, byte v) => garnish_floor[i] = v;
    public static byte Get_sprite_I(int i) => sprite_I[i];
    public static void Set_sprite_I(int i, byte v) => sprite_I[i] = v;
    public static byte Get_garnish_oam_flags(int i) => garnish_oam_flags[i];
    public static void Set_garnish_oam_flags(int i, byte v) => garnish_oam_flags[i] = v;
    public static byte Get_sprite_unk3(int i) => sprite_unk3[i];
    public static void Set_sprite_unk3(int i, byte v) => sprite_unk3[i] = v;
    public static byte Get_sprite_unk4(int i) => sprite_unk4[i];
    public static void Set_sprite_unk4(int i, byte v) => sprite_unk4[i] = v;
    public static byte Get_sprite_unk5(int i) => sprite_unk5[i];
    public static void Set_sprite_unk5(int i, byte v) => sprite_unk5[i] = v;
    public static byte Get_sprite_unk1(int i) => sprite_unk1[i];
    public static void Set_sprite_unk1(int i, byte v) => sprite_unk1[i] = v;
    public static byte Get_swamola_x_lo(int i) => g_ram[0x1FA5C + i];
    public static void Set_swamola_x_lo(int i, byte v) => g_ram[0x1FA5C + i] = v;
    public static byte Get_alt_sprite_C(int i) => g_ram[0x1FA6C + i];
    public static void Set_alt_sprite_C(int i, byte v) => g_ram[0x1FA6C + i] = v;
    public static byte Get_alt_sprite_E(int i) => g_ram[0x1FA7C + i];
    public static void Set_alt_sprite_E(int i, byte v) => g_ram[0x1FA7C + i] = v;
    public static byte Get_alt_sprite_subtype2(int i) => g_ram[0x1FA8C + i];
    public static void Set_alt_sprite_subtype2(int i, byte v) => g_ram[0x1FA8C + i] = v;
    public static byte Get_alt_sprite_height_above_shadow(int i) => g_ram[0x1FA9C + i];
    public static void Set_alt_sprite_height_above_shadow(int i, byte v) => g_ram[0x1FA9C + i] = v;
    public static byte Get_alt_sprite_delay_main(int i) => g_ram[0x1FAAC + i];
    public static void Set_alt_sprite_delay_main(int i, byte v) => g_ram[0x1FAAC + i] = v;
    public static byte Get_byte_7FFABC(int i) => g_ram[0x1FABC + i];
    public static void Set_byte_7FFABC(int i, byte v) => g_ram[0x1FABC + i] = v;
    public static byte Get_alt_sprite_I(int i) => g_ram[0x1FACC + i];
    public static void Set_alt_sprite_I(int i, byte v) => g_ram[0x1FACC + i] = v;
    public static byte Get_alt_sprite_maybe_ignore_projectile(int i) => g_ram[0x1FADC + i];
    public static void Set_alt_sprite_maybe_ignore_projectile(int i, byte v) => g_ram[0x1FADC + i] = v;
    public static byte Get_swamola_x_hi(int i) => g_ram[0x1FB1C + i];
    public static void Set_swamola_x_hi(int i, byte v) => g_ram[0x1FB1C + i] = v;
    public static byte Get_swamola_y_lo(int i) => g_ram[0x1FBDC + i];
    public static void Set_swamola_y_lo(int i, byte v) => g_ram[0x1FBDC + i] = v;
    public static byte Get_moldorm_x_lo(int i) => g_ram[0x1FC00 + i];
    public static void Set_moldorm_x_lo(int i, byte v) => g_ram[0x1FC00 + i] = v;
    public static byte Get_moldorm_x_hi_(int i) => g_ram[0x1FC80 + i];
    public static void Set_moldorm_x_hi_(int i, byte v) => g_ram[0x1FC80 + i] = v;
    public static byte Get_swamola_y_hi(int i) => g_ram[0x1FC9C + i];
    public static void Set_swamola_y_hi(int i, byte v) => g_ram[0x1FC9C + i] = v;
    public static byte Get_moldorm_y_lo(int i) => g_ram[0x1FD00 + i];
    public static void Set_moldorm_y_lo(int i, byte v) => g_ram[0x1FD00 + i] = v;
    public static byte Get_swamola_target_x_lo(int i) => g_ram[0x1FD5C + i];
    public static void Set_swamola_target_x_lo(int i, byte v) => g_ram[0x1FD5C + i] = v;
    public static byte Get_swamola_target_x_hi(int i) => g_ram[0x1FD62 + i];
    public static void Set_swamola_target_x_hi(int i, byte v) => g_ram[0x1FD62 + i] = v;
    public static byte Get_swamola_target_y_lo(int i) => g_ram[0x1FD68 + i];
    public static void Set_swamola_target_y_lo(int i, byte v) => g_ram[0x1FD68 + i] = v;
    public static byte Get_swamola_target_y_hi(int i) => g_ram[0x1FD6E + i];
    public static void Set_swamola_target_y_hi(int i, byte v) => g_ram[0x1FD6E + i] = v;
    public static byte Get_beamos_x_lo(int i) => g_ram[0x1FD80 + i];
    public static void Set_beamos_x_lo(int i, byte v) => g_ram[0x1FD80 + i] = v;
    public static byte Get_beamos_x_hi(int i) => g_ram[0x1FE00 + i];
    public static void Set_beamos_x_hi(int i, byte v) => g_ram[0x1FE00 + i] = v;
    public static byte Get_beamos_y_lo(int i) => g_ram[0x1FE80 + i];
    public static void Set_beamos_y_lo(int i, byte v) => g_ram[0x1FE80 + i] = v;
    public static byte Get_beamos_y_hi(int i) => g_ram[0x1FF00 + i];
    public static void Set_beamos_y_hi(int i, byte v) => g_ram[0x1FF00 + i] = v;
    public static ushort Get_selectfile_arr1(int i) => BitConverter.ToUInt16(g_ram, 0xBF + i * 2);
    public static void Set_selectfile_arr1(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0xBF + i * 2);
    public static byte Get_selectfile_arr2(int i) => g_ram[0xCA + i];
    public static void Set_selectfile_arr2(int i, byte v) => g_ram[0xCA + i] = v;
    public static byte Get_blastwall_var5(int i) => g_ram[0x10000 + i];
    public static void Set_blastwall_var5(int i, byte v) => g_ram[0x10000 + i] = v;
    public static byte Get_blastwall_var6(int i) => g_ram[0x10008 + i];
    public static void Set_blastwall_var6(int i, byte v) => g_ram[0x10008 + i] = v;
    public static ushort Get_blastwall_var10(int i) => BitConverter.ToUInt16(g_ram, 0x10020 + i * 2);
    public static void Set_blastwall_var10(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x10020 + i * 2);
    public static ushort Get_blastwall_var11(int i) => BitConverter.ToUInt16(g_ram, 0x10030 + i * 2);
    public static void Set_blastwall_var11(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x10030 + i * 2);
    public static byte Get_happiness_pond_y_vel(int i) => g_ram[0x15800 + i];
    public static void Set_happiness_pond_y_vel(int i, byte v) => g_ram[0x15800 + i] = v;
    public static byte Get_happiness_pond_x_vel(int i) => g_ram[0x1580C + i];
    public static void Set_happiness_pond_x_vel(int i, byte v) => g_ram[0x1580C + i] = v;
    public static byte Get_happiness_pond_z_vel(int i) => g_ram[0x15818 + i];
    public static void Set_happiness_pond_z_vel(int i, byte v) => g_ram[0x15818 + i] = v;
    public static byte Get_happiness_pond_y_lo(int i) => g_ram[0x15824 + i];
    public static void Set_happiness_pond_y_lo(int i, byte v) => g_ram[0x15824 + i] = v;
    public static byte Get_happiness_pond_y_hi(int i) => g_ram[0x15830 + i];
    public static void Set_happiness_pond_y_hi(int i, byte v) => g_ram[0x15830 + i] = v;
    public static byte Get_happiness_pond_x_lo(int i) => g_ram[0x1583C + i];
    public static void Set_happiness_pond_x_lo(int i, byte v) => g_ram[0x1583C + i] = v;
    public static byte Get_happiness_pond_x_hi(int i) => g_ram[0x15848 + i];
    public static void Set_happiness_pond_x_hi(int i, byte v) => g_ram[0x15848 + i] = v;
    public static byte Get_happiness_pond_z(int i) => g_ram[0x15854 + i];
    public static void Set_happiness_pond_z(int i, byte v) => g_ram[0x15854 + i] = v;
    public static byte Get_happiness_pond_timer(int i) => g_ram[0x15860 + i];
    public static void Set_happiness_pond_timer(int i, byte v) => g_ram[0x15860 + i] = v;
    public static byte Get_happiness_pond_arr1(int i) => g_ram[0x1586C + i];
    public static void Set_happiness_pond_arr1(int i, byte v) => g_ram[0x1586C + i] = v;
    public static byte Get_happiness_pond_item_to_link(int i) => g_ram[0x1587A + i];
    public static void Set_happiness_pond_item_to_link(int i, byte v) => g_ram[0x1587A + i] = v;
    public static byte Get_happiness_pond_y_subpixel(int i) => g_ram[0x15886 + i];
    public static void Set_happiness_pond_y_subpixel(int i, byte v) => g_ram[0x15886 + i] = v;
    public static byte Get_happiness_pond_x_subpixel(int i) => g_ram[0x15892 + i];
    public static void Set_happiness_pond_x_subpixel(int i, byte v) => g_ram[0x15892 + i] = v;
    public static byte Get_happiness_pond_z_subpixel(int i) => g_ram[0x1589E + i];
    public static void Set_happiness_pond_z_subpixel(int i, byte v) => g_ram[0x1589E + i] = v;
    public static byte Get_happiness_pond_step(int i) => g_ram[0x158AA + i];
    public static void Set_happiness_pond_step(int i, byte v) => g_ram[0x158AA + i] = v;
    public static byte Get_weathervane_arr3(int i) => g_ram[0x15800 + i];
    public static void Set_weathervane_arr3(int i, byte v) => g_ram[0x15800 + i] = v;
    public static byte Get_weathervane_arr4(int i) => g_ram[0x1580C + i];
    public static void Set_weathervane_arr4(int i, byte v) => g_ram[0x1580C + i] = v;
    public static byte Get_weathervane_arr5(int i) => g_ram[0x15818 + i];
    public static void Set_weathervane_arr5(int i, byte v) => g_ram[0x15818 + i] = v;
    public static byte Get_weathervane_arr6(int i) => g_ram[0x15824 + i];
    public static void Set_weathervane_arr6(int i, byte v) => g_ram[0x15824 + i] = v;
    public static byte Get_weathervane_arr7(int i) => g_ram[0x15830 + i];
    public static void Set_weathervane_arr7(int i, byte v) => g_ram[0x15830 + i] = v;
    public static byte Get_weathervane_arr8(int i) => g_ram[0x1583C + i];
    public static void Set_weathervane_arr8(int i, byte v) => g_ram[0x1583C + i] = v;
    public static byte Get_weathervane_arr9(int i) => g_ram[0x15848 + i];
    public static void Set_weathervane_arr9(int i, byte v) => g_ram[0x15848 + i] = v;
    public static byte Get_weathervane_arr10(int i) => g_ram[0x15854 + i];
    public static void Set_weathervane_arr10(int i, byte v) => g_ram[0x15854 + i] = v;
    public static byte Get_weathervane_arr11(int i) => g_ram[0x15860 + i];
    public static void Set_weathervane_arr11(int i, byte v) => g_ram[0x15860 + i] = v;
    public static byte Get_weathervane_arr12(int i) => g_ram[0x1586C + i];
    public static void Set_weathervane_arr12(int i, byte v) => g_ram[0x1586C + i] = v;
    public static ushort Get_messaging_buf(int i) => BitConverter.ToUInt16(g_ram, 0x10000 + i * 2);
    public static void Set_messaging_buf(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x10000 + i * 2);
    public static byte Get_quake_arr1(int i) => g_ram[0x15800 + i];
    public static void Set_quake_arr1(int i, byte v) => g_ram[0x15800 + i] = v;
    public static byte Get_quake_arr2(int i) => g_ram[0x15805 + i];
    public static void Set_quake_arr2(int i, byte v) => g_ram[0x15805 + i] = v;
    public static byte Get_bombos_arr7(int i) => g_ram[0x15820 + i];
    public static void Set_bombos_arr7(int i, byte v) => g_ram[0x15820 + i] = v;
    public static byte Get_bombos_y_lo(int i) => g_ram[0x15824 + i];
    public static void Set_bombos_y_lo(int i, byte v) => g_ram[0x15824 + i] = v;
    public static byte Get_bombos_y_hi(int i) => g_ram[0x15864 + i];
    public static void Set_bombos_y_hi(int i, byte v) => g_ram[0x15864 + i] = v;
    public static byte Get_bombos_x_lo(int i) => g_ram[0x158A4 + i];
    public static void Set_bombos_x_lo(int i, byte v) => g_ram[0x158A4 + i] = v;
    public static byte Get_bombos_x_hi(int i) => g_ram[0x158E4 + i];
    public static void Set_bombos_x_hi(int i, byte v) => g_ram[0x158E4 + i] = v;
    public static ushort Get_bombos_y_coord2(int i) => BitConverter.ToUInt16(g_ram, 0x15924 + i * 2);
    public static void Set_bombos_y_coord2(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x15924 + i * 2);
    public static ushort Get_bombos_x_coord2(int i) => BitConverter.ToUInt16(g_ram, 0x1592C + i * 2);
    public static void Set_bombos_x_coord2(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x1592C + i * 2);
    public static byte Get_bombos_arr3(int i) => g_ram[0x15935 + i];
    public static void Set_bombos_arr3(int i, byte v) => g_ram[0x15935 + i] = v;
    public static byte Get_bombos_arr4(int i) => g_ram[0x15945 + i];
    public static void Set_bombos_arr4(int i, byte v) => g_ram[0x15945 + i] = v;
    public static ushort Get_bombos_y_coord(int i) => BitConverter.ToUInt16(g_ram, 0x15955 + i * 2);
    public static void Set_bombos_y_coord(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x15955 + i * 2);
    public static ushort Get_bombos_x_coord(int i) => BitConverter.ToUInt16(g_ram, 0x159D5 + i * 2);
    public static void Set_bombos_x_coord(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x159D5 + i * 2);
    public static ushort Get_sprite_N_word(int i) => sprite_N_word[i];
    public static void Set_sprite_N_word(int i, ushort v) => sprite_N_word[i] = v;
    public static byte Get_sprite_where_in_overworld(int i) => g_ram[0x1DF80 + i];
    public static void Set_sprite_where_in_overworld(int i, byte v) => g_ram[0x1DF80 + i] = v;
    public static byte Get_alt_sprite_B(int i) => g_ram[0x1FA5C + i];
    public static void Set_alt_sprite_B(int i, byte v) => g_ram[0x1FA5C + i] = v;
    public static ushort Get_vram_upload_data(int i) => BitConverter.ToUInt16(g_ram, 0x1002 + i * 2);
    public static void Set_vram_upload_data(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x1002 + i * 2);
    public static ushort Get_vram_upload_tile_buf(int i) => BitConverter.ToUInt16(g_ram, 0x1100 + i * 2);
    public static void Set_vram_upload_tile_buf(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x1100 + i * 2);
    public static ushort Get_overworld_tileattr(int i) => BitConverter.ToUInt16(g_ram, 0x2000 + i * 2);
    public static void Set_overworld_tileattr(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x2000 + i * 2);
    public static ushort Get_star_shaped_switches_tile(int i) => BitConverter.ToUInt16(g_ram, 0x6A0 + i * 2);
    public static void Set_star_shaped_switches_tile(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x6A0 + i * 2);
    public static ushort Get_dung_inter_starcases(int i) => BitConverter.ToUInt16(g_ram, 0x6B0 + i * 2);
    public static void Set_dung_inter_starcases(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x6B0 + i * 2);
    public static ushort Get_dung_stairs_table_1(int i) => BitConverter.ToUInt16(g_ram, 0x6B8 + i * 2);
    public static void Set_dung_stairs_table_1(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x6B8 + i * 2);
    public static ushort Get_hdma_table_dynamic_orig_pos(int i) => BitConverter.ToUInt16(g_ram, 0x1B00 + i * 2);
    public static void Set_hdma_table_dynamic_orig_pos(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x1B00 + i * 2);
    public static ushort Get_hdma_table_dynamic(int i) => BitConverter.ToUInt16(g_ram, 0x1DBA0 + i * 2);
    public static void Set_hdma_table_dynamic(int i, ushort v) => BitConverter.GetBytes(v).CopyTo(g_ram, 0x1DBA0 + i * 2);
    public static byte Get_msu_resume_info(int i) => g_ram[0x1DB60 + i];
    public static void Set_msu_resume_info(int i, byte v) => g_ram[0x1DB60 + i] = v;
    public static byte Get_msu_resume_info_alt(int i) => g_ram[0x1DB20 + i];
    public static void Set_msu_resume_info_alt(int i, byte v) => g_ram[0x1DB20 + i] = v;

    // --- RAM Address Constants (kRam_ prefix) ---
    public const int kRam_APUI00 = 0x648;
    public const int kRam_BugsFixed = 0x64a;
    public const int kRam_Features0 = 0x64C;
    public const int kRam_CrystalRotateCounter = 0x649;
    public const int kRam_FlagTravelBird = 0xAF4;
    public const int kRam_HudTileIndicesBuffer = 0xC700;
    public const int kRam_MainPaletteBuffer = 0xC500;
    public const int kRam_UvramData = 0xCA00;
    public const int kRam_NmiLoadTargetAddr = 0x116;
    public const int kRam_Word7F4000 = 0x14000;

    // Bug fix version constants
    public const byte kBugFix_PolyRenderer = 1;
    public const byte kBugFix_AncillaOverwrites = 1;
    public const byte kBugFix_Latest = 1;

    // Enhanced features (uint32 at kRam_Features0)
    public static uint enhanced_features0
    {
        get => BitConverter.ToUInt32(g_ram, kRam_Features0);
        set => BitConverter.GetBytes(value).CopyTo(g_ram, kRam_Features0);
    }

    // --- Array-style RAM accessors (matching C macros like (uint8*)(g_ram+offset)) ---
    public static readonly SlotByteArray ancilla_type = new SlotByteArray(g_ram, 0xC4A, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_floor = new SlotByteArray(g_ram, 0xC7C, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_x_lo = new SlotByteArray(g_ram, 0xC04, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_x_hi = new SlotByteArray(g_ram, 0xC18, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_y_lo = new SlotByteArray(g_ram, 0xBFA, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_y_hi = new SlotByteArray(g_ram, 0xC0E, ExtAncillaSlots.Ancillae);

    // Sprite arrays (16 slots, indexed by sprite slot k)
    public static readonly SpriteByteArray sprite_y_lo = new SpriteByteArray(g_ram, 0xD00);
    public static readonly SpriteByteArray sprite_x_lo = new SpriteByteArray(g_ram, 0xD10);
    public static readonly SpriteByteArray sprite_y_hi = new SpriteByteArray(g_ram, 0xD20);
    public static readonly SpriteByteArray sprite_x_hi = new SpriteByteArray(g_ram, 0xD30);
    public static readonly SpriteByteArray sprite_y_vel = new SpriteByteArray(g_ram, 0xD40);
    public static readonly SpriteByteArray sprite_x_vel = new SpriteByteArray(g_ram, 0xD50);
    public static readonly SpriteByteArray sprite_y_subpixel = new SpriteByteArray(g_ram, 0xD60);
    public static readonly SpriteByteArray sprite_x_subpixel = new SpriteByteArray(g_ram, 0xD70);
    public static readonly SpriteByteArray sprite_ai_state = new SpriteByteArray(g_ram, 0xD80);
    public static readonly SpriteByteArray sprite_A = new SpriteByteArray(g_ram, 0xD90);
    public static readonly SpriteByteArray sprite_B = new SpriteByteArray(g_ram, 0xDA0);
    public static readonly SpriteByteArray sprite_C = new SpriteByteArray(g_ram, 0xDB0);
    public static readonly SpriteByteArray sprite_graphics = new SpriteByteArray(g_ram, 0xDC0);
    public static readonly SpriteByteArray sprite_state = new SpriteByteArray(g_ram, 0xDD0);
    public static readonly SpriteByteArray sprite_D = new SpriteByteArray(g_ram, 0xDE0);
    public static readonly SpriteByteArray sprite_delay_main = new SpriteByteArray(g_ram, 0xDF0);
    public static readonly SpriteByteArray sprite_delay_aux1 = new SpriteByteArray(g_ram, 0xE00);
    public static readonly SpriteByteArray sprite_delay_aux2 = new SpriteByteArray(g_ram, 0xE10);
    public static readonly SpriteByteArray sprite_type = new SpriteByteArray(g_ram, 0xE20);
    public static readonly SpriteByteArray sprite_subtype = new SpriteByteArray(g_ram, 0xE30);
    public static readonly SpriteByteArray sprite_flags2 = new SpriteByteArray(g_ram, 0xE40);
    public static readonly SpriteByteArray sprite_health = new SpriteByteArray(g_ram, 0xE50);
    public static readonly SpriteByteArray sprite_flags3 = new SpriteByteArray(g_ram, 0xE60);
    public static readonly SpriteByteArray sprite_wallcoll = new SpriteByteArray(g_ram, 0xE70);
    public static readonly SpriteByteArray sprite_subtype2 = new SpriteByteArray(g_ram, 0xE80);
    public static readonly SpriteByteArray sprite_E = new SpriteByteArray(g_ram, 0xE90);
    public static readonly SpriteByteArray sprite_F = new SpriteByteArray(g_ram, 0xEA0);
    public static readonly SpriteByteArray sprite_head_dir = new SpriteByteArray(g_ram, 0xEB0);
    public static readonly SpriteByteArray sprite_anim_clock = new SpriteByteArray(g_ram, 0xEC0);
    public static readonly SpriteByteArray sprite_G = new SpriteByteArray(g_ram, 0xED0);
    public static readonly SpriteByteArray sprite_delay_aux3 = new SpriteByteArray(g_ram, 0xEE0);
    public static readonly SpriteByteArray sprite_hit_timer = new SpriteByteArray(g_ram, 0xEF0);
    public static readonly SpriteByteArray sprite_pause = new SpriteByteArray(g_ram, 0xF00);
    public static readonly SpriteByteArray sprite_delay_aux4 = new SpriteByteArray(g_ram, 0xF10);
    public static readonly SpriteByteArray sprite_floor = new SpriteByteArray(g_ram, 0xF20);
    public static readonly SpriteByteArray sprite_y_recoil = new SpriteByteArray(g_ram, 0xF30);
    public static readonly SpriteByteArray sprite_x_recoil = new SpriteByteArray(g_ram, 0xF40);
    public static readonly SpriteByteArray sprite_oam_flags = new SpriteByteArray(g_ram, 0xF50);
    public static readonly SpriteByteArray sprite_flags4 = new SpriteByteArray(g_ram, 0xF60);
    public static readonly SpriteByteArray sprite_z = new SpriteByteArray(g_ram, 0xF70);
    public static readonly SpriteByteArray sprite_z_vel = new SpriteByteArray(g_ram, 0xF80);
    public static readonly SpriteByteArray sprite_z_subpos = new SpriteByteArray(g_ram, 0xF90);
    public static readonly SpriteByteArray sprite_stunned = new SpriteByteArray(g_ram, 0xB58);
    public static readonly SpriteByteArray sprite_flags = new SpriteByteArray(g_ram, 0xB6B);
    public static readonly SpriteByteArray sprite_obj_prio = new SpriteByteArray(g_ram, 0xB89);
    public static readonly SpriteByteArray sprite_ignore_projectile = new SpriteByteArray(g_ram, 0xBA0);
    public static readonly SpriteByteArray sprite_unk2 = new SpriteByteArray(g_ram, 0xBB0);
    public static readonly SpriteByteArray sprite_N = new SpriteByteArray(g_ram, 0xBC0);
    public static readonly SpriteByteArray sprite_flags5 = new SpriteByteArray(g_ram, 0xBE0);
    public static readonly SpriteByteArray sprite_room = new SpriteByteArray(g_ram, 0xC9A);
    public static readonly SpriteByteArray sprite_defl_bits = new SpriteByteArray(g_ram, 0xCAA);
    public static readonly SpriteByteArray sprite_die_action = new SpriteByteArray(g_ram, 0xCBA);
    public static readonly SpriteByteArray sprite_bump_damage = new SpriteByteArray(g_ram, 0xCD2);
    public static readonly SpriteByteArray sprite_give_damage = new SpriteByteArray(g_ram, 0xCE2);
    public static readonly RamByteArray prizes_arr1 = new RamByteArray(g_ram, 0xFC7);
    public static readonly SpriteByteArray sprite_unk1 = new SpriteByteArray(g_ram, 0x1FA4C);
    public static readonly SpriteByteArray sprite_unk3 = new SpriteByteArray(g_ram, 0x1FA1C);
    public static readonly SpriteByteArray sprite_unk4 = new SpriteByteArray(g_ram, 0x1FA2C);
    public static readonly SpriteByteArray sprite_unk5 = new SpriteByteArray(g_ram, 0x1FA3C);
    public static readonly SpriteByteArray sprite_I = new SpriteByteArray(g_ram, 0x1F9C2);
    public static readonly SpriteUshortArray sprite_N_word = new SpriteUshortArray(g_ram, 0xBC0);
    public static readonly RoomUshortArray sprite_where_in_room = new RoomUshortArray(g_ram, 0x1DF80, 0x800);   // by room, not by sprite slot
    public static readonly RamByteArray overworld_sprite_was_loaded = new RamByteArray(g_ram, 0x1EF80);
    public static readonly RamUshortArray overlord_offset_sprite_pos = new RamUshortArray(g_ram, 0xB48);
    public static readonly RamByteArray oam_region_base_bytes = new RamByteArray(g_ram, 0xFE0);
    public static readonly RamUshortArray oam_region_base = new RamUshortArray(g_ram, 0xFE0);
    public static readonly RamUshortArray oam_alloc_arr1 = new RamUshortArray(g_ram, 0xFEC);
    public static readonly RamByteArray bytewise_extended_oam = new RamByteArray(g_ram, 0xA20);
    public static readonly RamByteArray dung_bg2_attr_table = new RamByteArray(g_ram, 0x12000);
    public static readonly RamByteArray sprite_where_in_overworld = new RamByteArray(g_ram, 0x1DF80);   // by map position, not by sprite slot
    public static readonly RamByteArray byte_7FFABC = new RamByteArray(g_ram, 0x1FABC);
    public static readonly RamByteArray byte_7E069E = new RamByteArray(g_ram, 0x69E);
    public static readonly RamByteArray enemy_damage_data = new RamByteArray(g_ram, 0x16000);

    // Alt sprite arrays (for cached sprites during room transitions)
    public static readonly RamByteArray alt_sprite_state = new RamByteArray(g_ram, 0x1D00);
    public static readonly RamByteArray alt_sprite_type = new RamByteArray(g_ram, 0x1D10);
    public static readonly RamByteArray alt_sprite_x_lo = new RamByteArray(g_ram, 0x1D20);
    public static readonly RamByteArray alt_sprite_x_hi = new RamByteArray(g_ram, 0x1D30);
    public static readonly RamByteArray alt_sprite_y_lo = new RamByteArray(g_ram, 0x1D40);
    public static readonly RamByteArray alt_sprite_y_hi = new RamByteArray(g_ram, 0x1D50);
    public static readonly RamByteArray alt_sprite_graphics = new RamByteArray(g_ram, 0x1D60);
    public static readonly RamByteArray alt_sprite_A = new RamByteArray(g_ram, 0x1D70);
    public static readonly RamByteArray alt_sprite_head_dir = new RamByteArray(g_ram, 0x1D80);
    public static readonly RamByteArray alt_sprite_oam_flags = new RamByteArray(g_ram, 0x1D90);
    public static readonly RamByteArray alt_sprite_obj_prio = new RamByteArray(g_ram, 0x1DA0);
    public static readonly RamByteArray alt_sprite_D = new RamByteArray(g_ram, 0x1DB0);
    public static readonly RamByteArray alt_sprite_flags2 = new RamByteArray(g_ram, 0x1DC0);
    public static readonly RamByteArray alt_sprite_floor = new RamByteArray(g_ram, 0x1DD0);
    public static readonly RamByteArray alt_sprite_spawned_flag = new RamByteArray(g_ram, 0x1DE0);
    public static readonly RamByteArray alt_sprite_flags3 = new RamByteArray(g_ram, 0x1DF0);
    // Additional alt sprite arrays needed by UncacheAndExecuteSprite
    public static readonly RamByteArray alt_sprite_B = new RamByteArray(g_ram, 0x1FA5C);
    public static readonly RamByteArray alt_sprite_C = new RamByteArray(g_ram, 0x1FA6C);
    public static readonly RamByteArray alt_sprite_E = new RamByteArray(g_ram, 0x1FA7C);
    public static readonly RamByteArray alt_sprite_subtype2 = new RamByteArray(g_ram, 0x1FA8C);
    public static readonly RamByteArray alt_sprite_height_above_shadow = new RamByteArray(g_ram, 0x1FA9C);
    public static readonly RamByteArray alt_sprite_delay_main = new RamByteArray(g_ram, 0x1FAAC);
    public static readonly RamByteArray alt_sprite_I = new RamByteArray(g_ram, 0x1FACC);
    public static readonly RamByteArray alt_sprite_maybe_ignore_projectile = new RamByteArray(g_ram, 0x1FADC);

    // Garnish arrays
    public static readonly SlotByteArray garnish_type = new SlotByteArray(g_ram, 0x1F800, ExtAncillaSlots.Garnish);
    public static readonly SlotByteArray garnish_y_lo = new SlotByteArray(g_ram, 0x1F81E, ExtAncillaSlots.Garnish);
    public static readonly SlotByteArray garnish_x_lo = new SlotByteArray(g_ram, 0x1F83C, ExtAncillaSlots.Garnish);
    public static readonly SlotByteArray garnish_y_hi = new SlotByteArray(g_ram, 0x1F85A, ExtAncillaSlots.Garnish);
    public static readonly SlotByteArray garnish_x_hi = new SlotByteArray(g_ram, 0x1F878, ExtAncillaSlots.Garnish);
    public static readonly SlotByteArray garnish_y_vel = new SlotByteArray(g_ram, 0x1F896, ExtAncillaSlots.Garnish);
    public static readonly SlotByteArray garnish_x_vel = new SlotByteArray(g_ram, 0x1F8B4, ExtAncillaSlots.Garnish);
    public static readonly SlotByteArray garnish_y_subpixel = new SlotByteArray(g_ram, 0x1F8D2, ExtAncillaSlots.Garnish);
    public static readonly SlotByteArray garnish_x_subpixel = new SlotByteArray(g_ram, 0x1F8F0, ExtAncillaSlots.Garnish);
    public static readonly SlotByteArray garnish_countdown = new SlotByteArray(g_ram, 0x1F90E, ExtAncillaSlots.Garnish);
    public static readonly SlotByteArray garnish_sprite = new SlotByteArray(g_ram, 0x1F92C, ExtAncillaSlots.Garnish);
    public static readonly SlotByteArray garnish_floor = new SlotByteArray(g_ram, 0x1F968, ExtAncillaSlots.Garnish);
    public static readonly SlotByteArray garnish_anim_5 = new SlotByteArray(g_ram, 0x1F94A, ExtAncillaSlots.Garnish);
    public static readonly SlotByteArray garnish_oam_flags = new SlotByteArray(g_ram, 0x1F9FE, ExtAncillaSlots.Garnish);

    // Overlord arrays
    public static readonly RamByteArray overlord_type = new RamByteArray(g_ram, 0xB00);
    public static readonly RamByteArray overlord_x_lo = new RamByteArray(g_ram, 0xB08);
    public static readonly RamByteArray overlord_x_hi = new RamByteArray(g_ram, 0xB10);
    public static readonly RamByteArray overlord_y_lo = new RamByteArray(g_ram, 0xB18);
    public static readonly RamByteArray overlord_y_hi = new RamByteArray(g_ram, 0xB20);
    public static readonly RamByteArray overlord_gen1 = new RamByteArray(g_ram, 0xB28);
    public static readonly RamByteArray overlord_gen2 = new RamByteArray(g_ram, 0xB30);
    public static readonly RamByteArray overlord_gen3 = new RamByteArray(g_ram, 0xB38);
    public static readonly RamByteArray overlord_floor = new RamByteArray(g_ram, 0xB40);
    public static readonly RamByteArray overlord_spawned_in_area = new RamByteArray(g_ram, 0xCCA);

    // Bird travel arrays
    public static readonly RamByteArray bird_travel_x_lo = new RamByteArray(g_ram, 0x1AB0);
    public static readonly RamByteArray bird_travel_x_hi = new RamByteArray(g_ram, 0x1AC0);
    public static readonly RamByteArray bird_travel_y_lo = new RamByteArray(g_ram, 0x1AD0);
    public static readonly RamByteArray bird_travel_y_hi = new RamByteArray(g_ram, 0x1AE0);
    public static readonly RamUshortArray dungeon_room_history = new RamUshortArray(g_ram, 0xB80);
    public static readonly RamUshortArray swimcoll_var1 = new RamUshortArray(g_ram, 0x32F);
    public static readonly RamUshortArray swimcoll_var3 = new RamUshortArray(g_ram, 0x326);
    public static readonly RamUshortArray swimcoll_var5 = new RamUshortArray(g_ram, 0x32B);
    public static readonly RamUshortArray swimcoll_var7 = new RamUshortArray(g_ram, 0x33C);
    public static readonly RamUshortArray swimcoll_var9 = new RamUshortArray(g_ram, 0x334);
    public static readonly RamUshortArray swimcoll_var11 = new RamUshortArray(g_ram, 0x338);

    // Moldorm segment arrays (byte-indexed)
    public static readonly RamByteArray moldorm_x_lo = new RamByteArray(g_ram, 0x1FC00);
    public static readonly RamByteArray moldorm_x_hi = new RamByteArray(g_ram, 0x1FC80);
    public static readonly RamByteArray moldorm_y_lo = new RamByteArray(g_ram, 0x1FD00);
    public static readonly RamByteArray moldorm_y_hi = new RamByteArray(g_ram, 0x1FD80);

    // Chain chomp history arrays (uint16-indexed)
    public static readonly RamUshortArray chainchomp_x_hist = new RamUshortArray(g_ram, 0x1FC00);
    public static readonly RamUshortArray chainchomp_y_hist = new RamUshortArray(g_ram, 0x1FD00);

    // Beamos arrays
    public static readonly RamByteArray beamos_x_hi = new RamByteArray(g_ram, 0x1FE00);

    // Ancilla velocity and z arrays
    public static readonly SlotByteArray ancilla_x_vel = new SlotByteArray(g_ram, 0xC2C, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_y_vel = new SlotByteArray(g_ram, 0xC22, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_z = new SlotByteArray(g_ram, 0x29E, ExtAncillaSlots.Ancillae);

    // --- Special Aliases and Additional Variables ---

    // srm_var1 - from sram
    public static ushort srm_var1 { get => BitConverter.ToUInt16(sram, 0x1ffe); set => BitConverter.GetBytes(value).CopyTo(sram, 0x1ffe); }

    // R10-R20 scratch registers (aliases defined earlier in this file)

    // Convenience: BYTE/WORD access helpers for specific offsets
    public static byte BYTE_at(int offset) => g_ram[offset];
    public static void BYTE_at(int offset, byte value) => g_ram[offset] = value;
    public static ushort WORD_at(int offset) => BitConverter.ToUInt16(g_ram, offset);
    public static void WORD_at(int offset, ushort value) => BitConverter.GetBytes(value).CopyTo(g_ram, offset);

    // --- Palette buffers as indexable arrays ---
    public static readonly RamUshortArray main_palette_buffer = new RamUshortArray(g_ram, main_palette_buffer_offset);
    public static readonly RamUshortArray aux_palette_buffer = new RamUshortArray(g_ram, aux_palette_buffer_offset);

    // --- HDMA tables ---
    public static readonly RamUshortArray hdma_table_dynamic = new RamUshortArray(g_ram, 0x1DBA0);
    public static readonly RamUshortArray hdma_table_unused = new RamUshortArray(g_ram, 0x17000);

    // --- Upper bitmasks (used by palette filtering) ---
    public static readonly ushort[] kUpperBitmasks = {
        0x8000,0x4000,0x2000,0x1000,0x800,0x400,0x200,0x100,
        0x80,0x40,0x20,0x10,0x8,0x4,0x2,0x1
    };
}