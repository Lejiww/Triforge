namespace Triforge.ZeldaGame;

// Ancilla WRAM arrays (variables.h) exposed as RamByteArray, same names as the C macros.
public static partial class Ram
{
    public static readonly SlotByteArray ancilla_objprio = new SlotByteArray(g_ram, ancilla_objprio_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_U = new SlotByteArray(g_ram, ancilla_U_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_z_vel = new SlotByteArray(g_ram, ancilla_z_vel_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_z_subpixel = new SlotByteArray(g_ram, ancilla_z_subpixel_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_K = new SlotByteArray(g_ram, ancilla_K_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_L = new SlotByteArray(g_ram, ancilla_L_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_A = new SlotByteArray(g_ram, ancilla_A_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_B = new SlotByteArray(g_ram, ancilla_B_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_G = new SlotByteArray(g_ram, ancilla_G_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_arr3 = new SlotByteArray(g_ram, ancilla_arr3_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_arr1 = new SlotByteArray(g_ram, ancilla_arr1_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_S = new SlotByteArray(g_ram, ancilla_S_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_aux_timer = new SlotByteArray(g_ram, ancilla_aux_timer_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_H = new SlotByteArray(g_ram, ancilla_H_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_floor2 = new SlotByteArray(g_ram, ancilla_floor2_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_arr23 = new SlotByteArray(g_ram, ancilla_arr23_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_T = new SlotByteArray(g_ram, ancilla_T_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_arr24 = new SlotByteArray(g_ram, ancilla_arr24_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_tile_attr = new SlotByteArray(g_ram, ancilla_tile_attr_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_R = new SlotByteArray(g_ram, ancilla_R_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_arr4 = new SlotByteArray(g_ram, ancilla_arr4_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_arr26 = new SlotByteArray(g_ram, ancilla_arr26_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_arr25 = new SlotByteArray(g_ram, ancilla_arr25_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_arr22 = new SlotByteArray(g_ram, ancilla_arr22_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_y_subpixel = new SlotByteArray(g_ram, ancilla_y_subpixel_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_x_subpixel = new SlotByteArray(g_ram, ancilla_x_subpixel_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_step = new SlotByteArray(g_ram, ancilla_step_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_item_to_link = new SlotByteArray(g_ram, ancilla_item_to_link_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_timer = new SlotByteArray(g_ram, ancilla_timer_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_dir = new SlotByteArray(g_ram, ancilla_dir_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_oam_idx = new SlotByteArray(g_ram, ancilla_oam_idx_offset, ExtAncillaSlots.Ancillae);
    public static readonly SlotByteArray ancilla_numspr = new SlotByteArray(g_ram, ancilla_numspr_offset, ExtAncillaSlots.Ancillae);
    public static readonly RamByteArray skullwoodsfire_var0 = new RamByteArray(g_ram, 0x10000);
    public static readonly RamByteArray skullwoodsfire_var5 = new RamByteArray(g_ram, 0x10008);
    public static readonly RamUshortArray skullwoodsfire_y_arr = new RamUshortArray(g_ram, 0x10020);
    public static readonly RamUshortArray skullwoodsfire_x_arr = new RamUshortArray(g_ram, 0x10030);
    public static readonly RamUshortArray door_debris_x = new RamUshortArray(g_ram, 0x728);
    public static readonly RamUshortArray door_debris_y = new RamUshortArray(g_ram, 0x732);
    public static readonly RamByteArray door_debris_direction = new RamByteArray(g_ram, 0x73c);
    public static readonly RamByteArray tagalong_y_lo = new RamByteArray(g_ram, 0x1A00);
    public static readonly RamByteArray tagalong_y_hi = new RamByteArray(g_ram, 0x1A14);
    public static readonly RamByteArray tagalong_x_lo = new RamByteArray(g_ram, 0x1A28);
    public static readonly RamByteArray tagalong_x_hi = new RamByteArray(g_ram, 0x1A3C);
    public static readonly RamByteArray save_ow_event_info = new RamByteArray(g_ram, 0xF280);
    public static readonly RamByteArray blastwall_var12 = new RamByteArray(g_ram, 0x10040);
    public static readonly RamByteArray breaktowerseal_var3 = new RamByteArray(g_ram, 0x15800);
    public static readonly RamByteArray breaktowerseal_base_sparkle_y_lo = new RamByteArray(g_ram, 0x15817);
    public static readonly RamByteArray breaktowerseal_base_sparkle_y_hi = new RamByteArray(g_ram, 0x1581F);
    public static readonly RamByteArray breaktowerseal_base_sparkle_x_lo = new RamByteArray(g_ram, 0x15827);
    public static readonly RamByteArray breaktowerseal_base_sparkle_x_hi = new RamByteArray(g_ram, 0x1582F);
    public static readonly RamByteArray breaktowerseal_sparkle_var1 = new RamByteArray(g_ram, 0x15837);
    public static readonly RamByteArray breaktowerseal_sparkle_y_lo = new RamByteArray(g_ram, 0x1584F);
    public static readonly RamByteArray breaktowerseal_sparkle_y_hi = new RamByteArray(g_ram, 0x15867);
    public static readonly RamByteArray breaktowerseal_sparkle_x_lo = new RamByteArray(g_ram, 0x1587F);
    public static readonly RamByteArray breaktowerseal_sparkle_x_hi = new RamByteArray(g_ram, 0x15897);
    public static readonly RamByteArray breaktowerseal_sparkle_var2 = new RamByteArray(g_ram, 0x158AF);
    public static readonly RamByteArray blastwall_var5 = new RamByteArray(g_ram, 0x10000);
    public static readonly RamByteArray blastwall_var6 = new RamByteArray(g_ram, 0x10008);
    public static readonly RamUshortArray blastwall_var10 = new RamUshortArray(g_ram, 0x10020);
    public static readonly RamUshortArray blastwall_var11 = new RamUshortArray(g_ram, 0x10030);
    public static readonly RamByteArray happiness_pond_y_vel = new RamByteArray(g_ram, 0x15800);
    public static readonly RamByteArray happiness_pond_x_vel = new RamByteArray(g_ram, 0x1580C);
    public static readonly RamByteArray happiness_pond_z_vel = new RamByteArray(g_ram, 0x15818);
    public static readonly RamByteArray happiness_pond_y_lo = new RamByteArray(g_ram, 0x15824);
    public static readonly RamByteArray happiness_pond_y_hi = new RamByteArray(g_ram, 0x15830);
    public static readonly RamByteArray happiness_pond_x_lo = new RamByteArray(g_ram, 0x1583C);
    public static readonly RamByteArray happiness_pond_x_hi = new RamByteArray(g_ram, 0x15848);
    public static readonly RamByteArray happiness_pond_z = new RamByteArray(g_ram, 0x15854);
    public static readonly RamByteArray happiness_pond_timer = new RamByteArray(g_ram, 0x15860);
    public static readonly RamByteArray happiness_pond_arr1 = new RamByteArray(g_ram, 0x1586C);
    public static readonly RamByteArray happiness_pond_item_to_link = new RamByteArray(g_ram, 0x1587A);
    public static readonly RamByteArray happiness_pond_y_subpixel = new RamByteArray(g_ram, 0x15886);
    public static readonly RamByteArray happiness_pond_x_subpixel = new RamByteArray(g_ram, 0x15892);
    public static readonly RamByteArray happiness_pond_z_subpixel = new RamByteArray(g_ram, 0x1589E);
    public static readonly RamByteArray happiness_pond_step = new RamByteArray(g_ram, 0x158AA);
    public static readonly RamByteArray weathervane_arr3 = new RamByteArray(g_ram, 0x15800);
    public static readonly RamByteArray weathervane_arr4 = new RamByteArray(g_ram, 0x1580C);
    public static readonly RamByteArray weathervane_arr5 = new RamByteArray(g_ram, 0x15818);
    public static readonly RamByteArray weathervane_arr6 = new RamByteArray(g_ram, 0x15824);
    public static readonly RamByteArray weathervane_arr7 = new RamByteArray(g_ram, 0x15830);
    public static readonly RamByteArray weathervane_arr8 = new RamByteArray(g_ram, 0x1583C);
    public static readonly RamByteArray weathervane_arr9 = new RamByteArray(g_ram, 0x15848);
    public static readonly RamByteArray weathervane_arr10 = new RamByteArray(g_ram, 0x15854);
    public static readonly RamByteArray weathervane_arr11 = new RamByteArray(g_ram, 0x15860);
    public static readonly RamByteArray weathervane_arr12 = new RamByteArray(g_ram, 0x1586C);
    public static readonly RamByteArray quake_arr1 = new RamByteArray(g_ram, 0x15800);
    public static readonly RamByteArray quake_arr2 = new RamByteArray(g_ram, 0x15805);
    public static readonly RamByteArray bombos_arr7 = new RamByteArray(g_ram, 0x15820);
    public static readonly RamByteArray bombos_y_lo = new RamByteArray(g_ram, 0x15824);
    public static readonly RamByteArray bombos_y_hi = new RamByteArray(g_ram, 0x15864);
    public static readonly RamByteArray bombos_x_lo = new RamByteArray(g_ram, 0x158A4);
    public static readonly RamByteArray bombos_x_hi = new RamByteArray(g_ram, 0x158E4);
    public static readonly RamUshortArray bombos_y_coord2 = new RamUshortArray(g_ram, 0x15924);
    public static readonly RamUshortArray bombos_x_coord2 = new RamUshortArray(g_ram, 0x1592C);
    public static readonly RamByteArray bombos_arr3 = new RamByteArray(g_ram, 0x15935);
    public static readonly RamByteArray bombos_arr4 = new RamByteArray(g_ram, 0x15945);
    public static readonly RamUshortArray bombos_y_coord = new RamUshortArray(g_ram, 0x15955);
    public static readonly RamUshortArray bombos_x_coord = new RamUshortArray(g_ram, 0x159D5);
    public static ushort swordbeam_temp_x { get => (ushort)(g_ram[0x1580E] | g_ram[0x1580E + 1] << 8); set { g_ram[0x1580E] = (byte)value; g_ram[0x1580E + 1] = (byte)(value >> 8); } }
    public static ushort swordbeam_temp_y { get => (ushort)(g_ram[0x15810] | g_ram[0x15810 + 1] << 8); set { g_ram[0x15810] = (byte)value; g_ram[0x15810 + 1] = (byte)(value >> 8); } }
    public static readonly RamByteArray swordbeam_arr = new RamByteArray(g_ram, 0x15800);
    public static byte swordbeam_var1 { get => g_ram[0x15804]; set => g_ram[0x15804] = value; }
    public static byte swordbeam_var2 { get => g_ram[0x15808]; set => g_ram[0x15808] = value; }
    public static readonly RamByteArray ether_arr1 = new RamByteArray(g_ram, 0x15800);
    public static byte ether_var2 { get => g_ram[0x15808]; set => g_ram[0x15808] = value; }
    public static ushort ether_y2 { get => (ushort)(g_ram[0x1580A] | g_ram[0x1580A + 1] << 8); set { g_ram[0x1580A] = (byte)value; g_ram[0x1580A + 1] = (byte)(value >> 8); } }
    public static ushort ether_y_adjusted { get => (ushort)(g_ram[0x1580C] | g_ram[0x1580C + 1] << 8); set { g_ram[0x1580C] = (byte)value; g_ram[0x1580C + 1] = (byte)(value >> 8); } }
    public static ushort ether_x2 { get => (ushort)(g_ram[0x1580E] | g_ram[0x1580E + 1] << 8); set { g_ram[0x1580E] = (byte)value; g_ram[0x1580E + 1] = (byte)(value >> 8); } }
    public static readonly RamByteArray bombos_arr1 = new RamByteArray(g_ram, 0x15800);
    public static readonly RamByteArray bombos_arr2 = new RamByteArray(g_ram, 0x15810);
    // C: #define ow_scroll_vars0 (*(OwScrollVars*)(g_ram+0x600))
    public static OwScrollVars ow_scroll_vars0
    {
        get => new OwScrollVars { ystart = (ushort)(g_ram[0x600] | g_ram[0x601] << 8), yend = (ushort)(g_ram[0x602] | g_ram[0x603] << 8),
                                  xstart = (ushort)(g_ram[0x604] | g_ram[0x605] << 8), xend = (ushort)(g_ram[0x606] | g_ram[0x607] << 8) };
    }
}
