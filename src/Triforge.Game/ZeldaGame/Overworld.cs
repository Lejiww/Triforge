using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.Assets;
using static Triforge.ZeldaGame.Player;
using static Triforge.ZeldaGame.LoadGfx;

namespace Triforge.ZeldaGame;

/// <summary>
/// Overworld module - handles outdoor gameplay, screen transitions,
/// scrolling, map loading, mirror warps, whirlpools, and more.
/// Ported from zelda3 overworld.c / overworld.h.
/// </summary>
public static partial class Overworld
{
    // ========== Static Data Tables ==========
    public static readonly ushort[] kOverworld_OffsetBaseX = {
        0,     0, 0x400, 0x600, 0x600, 0xa00, 0xa00, 0xe00,
        0,     0, 0x400, 0x600, 0x600, 0xa00, 0xa00, 0xe00,
        0, 0x200, 0x400, 0x600, 0x800, 0xa00, 0xc00, 0xe00,
        0,     0, 0x400, 0x600, 0x600, 0xa00, 0xc00, 0xc00,
        0,     0, 0x400, 0x600, 0x600, 0xa00, 0xc00, 0xc00,
        0, 0x200, 0x400, 0x600, 0x800, 0xa00, 0xc00, 0xe00,
        0,     0, 0x400, 0x600, 0x800, 0xa00, 0xa00, 0xe00,
        0,     0, 0x400, 0x600, 0x800, 0xa00, 0xa00, 0xe00,
        // Padding (not in the C table, which has 64 entries): Overworld_LoadGFXAndScreenSize indexes it with
        // overworld_screen_index & 0xbf, which reads past the end for special areas (0x80..0xbf); the value
        // is overwritten right after by Overworld_EnterSpecialArea.
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
    };

    public static readonly ushort[] kOverworld_OffsetBaseY = {
            0,     0,     0,     0,     0,     0,     0,     0,
            0,     0, 0x200,     0,     0,     0,     0, 0x200,
        0x400, 0x400, 0x400, 0x400, 0x400, 0x400, 0x400, 0x400,
        0x600, 0x600, 0x600, 0x600, 0x600, 0x600, 0x600, 0x600,
        0x600, 0x600, 0x800, 0x600, 0x600, 0x800, 0x600, 0x600,
        0xa00, 0xa00, 0xa00, 0xa00, 0xa00, 0xa00, 0xa00, 0xa00,
        0xc00, 0xc00, 0xc00, 0xc00, 0xc00, 0xc00, 0xc00, 0xc00,
        0xc00, 0xc00, 0xe00, 0xe00, 0xe00, 0xc00, 0xc00, 0xe00,
        // Padding (not in the C table, which has 64 entries): Overworld_LoadGFXAndScreenSize indexes it with
        // overworld_screen_index & 0xbf, which reads past the end for special areas (0x80..0xbf); the value
        // is overwritten right after by Overworld_EnterSpecialArea.
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
    };

    private static readonly ushort[] kOverworld_UpDownScrollTarget = {
        0xff20, 0xff20, 0xff20, 0xff20, 0xff20, 0xff20, 0xff20, 0xff20,
        0xff20, 0xff20,  0x120, 0xff20, 0xff20, 0xff20, 0xff20,  0x120,
         0x320,  0x320,  0x320,  0x320,  0x320,  0x320,  0x320,  0x320,
         0x520,  0x520,  0x520,  0x520,  0x520,  0x520,  0x520,  0x520,
         0x520,  0x520,  0x720,  0x520,  0x520,  0x720,  0x520,  0x520,
         0x920,  0x920,  0x920,  0x920,  0x920,  0x920,  0x920,  0x920,
         0xb20,  0xb20,  0xb20,  0xb20,  0xb20,  0xb20,  0xb20,  0xb20,
         0xb20,  0xb20,  0xd20,  0xd20,  0xd20,  0xb20,  0xb20,  0xd20,
    };

    private static readonly ushort[] kOverworld_LeftRightScrollTarget = {
        0xff00, 0xff00, 0x300, 0x500, 0x500, 0x900, 0x900, 0xd00,
        0xff00, 0xff00, 0x300, 0x500, 0x500, 0x900, 0x900, 0xd00,
        0xff00,  0x100, 0x300, 0x500, 0x700, 0x900, 0xb00, 0xd00,
        0xff00, 0xff00, 0x300, 0x500, 0x500, 0x900, 0xb00, 0xb00,
        0xff00, 0xff00, 0x300, 0x500, 0x500, 0x900, 0xb00, 0xb00,
        0xff00,  0x100, 0x300, 0x500, 0x700, 0x900, 0xb00, 0xd00,
        0xff00, 0xff00, 0x300, 0x500, 0x700, 0x900, 0x900, 0xd00,
        0xff00, 0xff00, 0x300, 0x500, 0x700, 0x900, 0x900, 0xd00,
    };

    private static ushort[] kSecondaryOverlayPerOw => VersionTables.Words("kSecondaryOverlayPerOw", kSecondaryOverlayPerOw_Own);
    private static readonly ushort[] kSecondaryOverlayPerOw_Own = {
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0x1c0c, 0x1c0c, 0, 0, 0, 0, 0, 0, 0x1c0c, 0x1c0c, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0x3b0, 0x180c, 0x180c, 0x288, 0, 0, 0, 0, 0, 0x180c, 0x180c, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x1ab6, 0x1ab6, 0, 0xe2e, 0xe2e, 0, 0, 0,
        0x1ab6, 0x1ab6, 0, 0xe2e, 0xe2e, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x3b0, 0, 0, 0x288,
        0, 0, 0, 0, 0, 0, 0, 0,
    };

    private static readonly ushort[] kOverworld_DrawStrip_Tab = { 0x3d0, 0x410, 0xf410 };
    private static readonly ushort[] kOverworld_Func2_Tab = { 8, 4, 2, 1 };

    private static readonly ushort[] kOverworld_Entrance_Tab0 = {
        0xfe, 0xc5, 0xfe, 0x114, 0x115, 0x175, 0x156, 0xf5, 0xe2, 0x1ef, 0x119, 0xfe, 0x172, 0x177, 0x13f, 0x172, 0x112, 0x161, 0x172, 0x14c, 0x156, 0x1ef, 0xfe, 0xfe, 0xfe, 0x10b, 0x173, 0x143, 0x149, 0x175, 0x103, 0x100,
        0x1cc, 0x15e, 0x167, 0x128, 0x131, 0x112, 0x16d, 0x163, 0x173, 0xfe, 0x113, 0x177,
    };

    private static readonly ushort[] kOverworld_Entrance_Tab1 = {
        0x14a, 0xc4, 0x14f, 0x115, 0x114, 0x174, 0x155, 0xf5, 0xee, 0x1eb, 0x118, 0x146, 0x171, 0x155, 0x137, 0x174, 0x173, 0x121, 0x164, 0x155, 0x157, 0x128, 0x114, 0x123, 0x113, 0x109, 0x118, 0x161, 0x149, 0x117, 0x174, 0x101,
        0x1cc, 0x131, 0x51, 0x14e, 0x131, 0x112, 0x17a, 0x163, 0x172, 0x1bd, 0x152, 0x167,
    };

    private static ushort[] kDwPaletteAnim => VersionTables.Words("kDwPaletteAnim", kDwPaletteAnim_Own);
    private static readonly ushort[] kDwPaletteAnim_Own = {
        0x884, 0xcc7, 0x150a, 0x154d, 0x7ff6, 0x5944, 0x7ad1,
        0x884, 0xcc7, 0x150a, 0x154d, 0x5bff, 0x7ad1, 0x21af,
        0x1084, 0x48c0, 0x6186, 0x7e6d, 0x7fe0, 0x5944, 0x7e20,
        0x1084, 0x000e, 0x1059, 0x291f, 0x7fe0, 0x5944, 0x7e20,
        0x1084, 0x1508, 0x196c, 0x21af, 0x7ff6, 0x1d4c, 0x7ad1,
    };

    private static ushort[] kDwPaletteAnim2 => VersionTables.Words("kDwPaletteAnim2", kDwPaletteAnim2_Own);
    private static readonly ushort[] kDwPaletteAnim2_Own = {
        0x7fff, 0x884, 0x1cc8, 0x1dce, 0x3694, 0x4718, 0x1d4a, 0x18ac,
        0x7fff, 0x1908, 0x2d2f, 0x3614, 0x4eda, 0x471f, 0x1d4a, 0x390f,
        0x7fff, 0x34cd, 0x5971, 0x5635, 0x7f1b, 0x7fff, 0x1d4a, 0x3d54,
        0x7fff, 0x1908, 0x2d2f, 0x3614, 0x4eda, 0x471f, 0x1d4a, 0x390f,
        0x7fff, 0x884, 0x52a, 0x21ef, 0x3ab5, 0x4b39, 0x1d4c, 0x18ac,
    };

    private static readonly ushort[] kSpecialSwitchArea_Map8 = { 0x105, 0x1e4, 0xad, 0xb9 };
    private static ushort[] kSpecialSwitchArea_Screen => VersionTables.Words("kSpecialSwitchArea_Screen", kSpecialSwitchArea_Screen_Own);
    private static readonly ushort[] kSpecialSwitchArea_Screen_Own = { 0, 45, 15, 129 };
    private static byte[] kSpecialSwitchArea_Direction => VersionTables.LowBytes("kSpecialSwitchArea_Direction", kSpecialSwitchArea_Direction_Own);
    private static readonly byte[] kSpecialSwitchArea_Direction_Own = { 8, 2, 8, 8 };
    private static readonly ushort[] kSpecialSwitchArea_Exit = { 0x180, 0x181, 0x182, 0x189 };

    public static readonly byte[] kVariousPacks = {
        0x3a, 0x3b, 0x3c, 0x3d, 0x3e, 0x5b, 0x01, 0x5a,
        0x42, 0x43, 0x44, 0x45, 0x3f, 0x59, 0x0b, 0x5a
    };

    private static readonly ushort[] kSpecialSwitchAreaB_Map8 = { 0x17c, 0x1e4, 0xad };
    private static readonly ushort[] kSpecialSwitchAreaB_Screen = { 0x80, 0x80, 0x81 };
    private static ushort[] kSpecialSwitchAreaB_Direction => VersionTables.Words("kSpecialSwitchAreaB_Direction", kSpecialSwitchAreaB_Direction_Own);
    private static readonly ushort[] kSpecialSwitchAreaB_Direction_Own = { 4, 1, 4 };

    private static readonly short[] kSwitchAreaTab0 = { 0xf80, 0xf80, 0x3f, 0x3f };
    private static readonly short[] kSwitchAreaTab1 = {
        0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x1060, 0x1060, 0x1060, 0x1060, 0x60,
        0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60,
        0x60, 0x60, 0x60, 0x1060, 0x1060, 0x60, 0x1060, 0x1060, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60,
        0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x60, 0x1060, 0x1060, 0x60,
        0x80, 0x80, 0x40, 0x80, 0x80, 0x80, 0x80, 0x40, 0x1080, 0x1080, 0x40, 0x1080, 0x1080, 0x1080, 0x1080, 0x40,
        0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x80, 0x80, 0x40, 0x80, 0x80, 0x40, 0x80, 0x80,
        0x1080, 0x1080, 0x40, 0x1080, 0x1080, 0x40, 0x1080, 0x1080, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40,
        0x80, 0x80, 0x40, 0x40, 0x40, 0x80, 0x80, 0x40, 0x1080, 0x1080, 0x40, 0x40, 0x40, 0x1080, 0x1080, 0x40,
        0x1800, 0x1840, 0x1800, 0x1800, 0x1840, 0x1800, 0x1840, 0x1800, 0x1800, 0x1840, 0x1800, 0x1800, 0x1840, 0x1800, 0x1840, 0x1800,
        0x1800, 0x1800, 0x1800, 0x1800, 0x1800, 0x1800, 0x1800, 0x1800, 0x1800, 0x1840, 0x1800, 0x1800, 0x1840, 0x1800, 0x1800, 0x1840,
        0x1800, 0x1840, 0x1800, 0x1800, 0x1840, 0x1800, 0x1800, 0x1840, 0x1800, 0x1800, 0x1800, 0x1800, 0x1800, 0x1800, 0x1800, 0x1800,
        0x1800, 0x1840, 0x1800, 0x1800, 0x1800, 0x1800, 0x1840, 0x1800, 0x1800, 0x1840, 0x1800, 0x1800, 0x1800, 0x1800, 0x1840, 0x1800,
        0x2000, 0x2040, 0x1000, 0x2000, 0x2040, 0x2000, 0x2040, 0x1000, 0x2000, 0x2040, 0x1000, 0x2000, 0x2040, 0x2000, 0x2040, 0x1000,
        0x1000, 0x1000, 0x1000, 0x1000, 0x1000, 0x1000, 0x1000, 0x1000, 0x2000, 0x2040, 0x1000, 0x2000, 0x2040, 0x1000, 0x2000, 0x2040,
        0x2000, 0x2040, 0x1000, 0x2000, 0x2040, 0x1000, 0x2000, 0x2040, 0x1000, 0x1000, 0x1000, 0x1000, 0x1000, 0x1000, 0x1000, 0x1000,
        0x2000, 0x2040, 0x1000, 0x1000, 0x1000, 0x2000, 0x2040, 0x1000, 0x2000, 0x2040, 0x1000, 0x1000, 0x1000, 0x2000, 0x2040, 0x1000,
    };

    private static readonly short[] kSwitchAreaTab3 = { 2, -2, 16, -16 };

    private static readonly byte[] kOverworldAreaHeads = {
        0,  0,  2,  3,  3,  5,  5,  7,
        0,  0, 10,  3,  3,  5,  5, 15,
        16, 17, 18, 19, 20, 21, 22, 23,
        24, 24, 26, 27, 27, 29, 30, 30,
        24, 24, 34, 27, 27, 37, 30, 30,
        40, 41, 42, 43, 44, 45, 46, 47,
        48, 48, 50, 51, 52, 53, 53, 55,
        48, 48, 58, 59, 60, 53, 53, 63,
    };

    internal static readonly ushort[] kOverworld_Size1 = { 0x11e, 0x31e };
    internal static readonly ushort[] kOverworld_Size2 = { 0x100, 0x300 };
    private static readonly ushort[] kOverworld_UpDownScrollSize = { 0x2e0, 0x4e0 };
    private static readonly ushort[] kOverworld_LeftRightScrollSize = { 0x300, 0x500 };
    private static readonly short[] kOverworld_Func6B_Tab1 = { -8, 8, -8, 8 };
    private static readonly ushort[] kOverworld_Func6B_Tab2 = { 27, 27, 30, 30 };
    private static readonly short[] kOverworld_Func6B_Tab3 = { -0x70, 0x70, -0x70, 0x70 };
    internal static readonly short[] kOverworld_Func6B_AreaDelta = { -8, 8, -1, 1 };
    private static readonly byte[] kOverworld_Func8_tab = { 0xe0, 8, 0xe0, 0x10 };

    private static ushort[] kDoorAnimTiles => VersionTables.Words("kDoorAnimTiles", kDoorAnimTiles_Own);
    private static readonly ushort[] kDoorAnimTiles_Own = {
        0xda8, 0xda9, 0xdaa, 0xdab,
        0xdac, 0xdad, 0xdae, 0xdaf,
        0xdb0, 0xdb1, 0xdb2, 0xdb3,
        0xdb6, 0xdb7, 0xdb8, 0xdb9,
        0xdba, 0xdbb, 0xdbc, 0xdbd,
        0xdcd, 0xdce, 0xdcf, 0xdd0,
        0xdd3, 0xdd4, 0xdd5, 0xdd6,
        0xdd7, 0xdd8, 0xdd9, 0xdda,
        0xdd1, 0xdd2, 0xdd3, 0xdd4,
        0xdd1, 0xdd2, 0xdd7, 0xdd8,
        0x918, 0x919, 0x91a, 0x91b,
        0xddb, 0xddc, 0xddd, 0xdde,
        0xdd1, 0xdd2, 0xddb, 0xddc,
        0xe21, 0xe22, 0xe23, 0xe24,
    };

    private static readonly ushort[] kTileBelow = { 0xDCC, 0x212, 0xFFFF, 0xDB4 };

    // Helper: sign8/sign16/swap16
    private static bool sign8(int v) => (v & 0x80) != 0;
    private static bool sign16(int v) => (v & 0x8000) != 0;
    private static ushort swap16(ushort v) => (ushort)((v >> 8) | (v << 8));

    // ow_scroll_vars are at g_ram+0x600 (OwScrollVars = 4 ushorts = 8 bytes)
    // ow_scroll_vars0 at 0x600, ow_scroll_vars1 at 0x608
    private static ushort OW0_ystart { get => BitConverter.ToUInt16(g_ram, 0x600); set => BitConverter.TryWriteBytes(g_ram.AsSpan(0x600), value); }
    private static ushort OW0_yend   { get => BitConverter.ToUInt16(g_ram, 0x602); set => BitConverter.TryWriteBytes(g_ram.AsSpan(0x602), value); }
    private static ushort OW0_xstart { get => BitConverter.ToUInt16(g_ram, 0x604); set => BitConverter.TryWriteBytes(g_ram.AsSpan(0x604), value); }
    private static ushort OW0_xend   { get => BitConverter.ToUInt16(g_ram, 0x606); set => BitConverter.TryWriteBytes(g_ram.AsSpan(0x606), value); }
    private static ushort OW1_ystart { get => BitConverter.ToUInt16(g_ram, 0x608); set => BitConverter.TryWriteBytes(g_ram.AsSpan(0x608), value); }
    private static ushort OW1_xstart { get => BitConverter.ToUInt16(g_ram, 0x60C); set => BitConverter.TryWriteBytes(g_ram.AsSpan(0x60C), value); }

    // ow_scroll_vars0_exit at 0xC154
    private static ushort OW0_exit_ystart { get => BitConverter.ToUInt16(g_ram, 0xC154); set => BitConverter.TryWriteBytes(g_ram.AsSpan(0xC154), value); }
    private static ushort OW0_exit_yend   { get => BitConverter.ToUInt16(g_ram, 0xC156); set => BitConverter.TryWriteBytes(g_ram.AsSpan(0xC156), value); }
    private static ushort OW0_exit_xstart { get => BitConverter.ToUInt16(g_ram, 0xC158); set => BitConverter.TryWriteBytes(g_ram.AsSpan(0xC158), value); }
    private static ushort OW0_exit_xend   { get => BitConverter.ToUInt16(g_ram, 0xC15A); set => BitConverter.TryWriteBytes(g_ram.AsSpan(0xC15A), value); }

    // Mirror HDMA vars at g_ram+0x6A0 (MirrorHdmaVars struct)
    private const int MV = 0x6A0;
    private static ushort mirror_vars_var0 { get => BitConverter.ToUInt16(g_ram, MV); set => BitConverter.TryWriteBytes(g_ram.AsSpan(MV), value); }
    private static ushort mirror_vars_var1_0 { get => BitConverter.ToUInt16(g_ram, MV + 2); set => BitConverter.TryWriteBytes(g_ram.AsSpan(MV + 2), value); }
    private static ushort mirror_vars_var1_1 { get => BitConverter.ToUInt16(g_ram, MV + 4); set => BitConverter.TryWriteBytes(g_ram.AsSpan(MV + 4), value); }
    private static ushort mirror_vars_var3_0 { get => BitConverter.ToUInt16(g_ram, MV + 6); set => BitConverter.TryWriteBytes(g_ram.AsSpan(MV + 6), value); }
    private static ushort mirror_vars_var3_1 { get => BitConverter.ToUInt16(g_ram, MV + 8); set => BitConverter.TryWriteBytes(g_ram.AsSpan(MV + 8), value); }
    private static ushort mirror_vars_var5 { get => BitConverter.ToUInt16(g_ram, MV + 0xA); set => BitConverter.TryWriteBytes(g_ram.AsSpan(MV + 0xA), value); }
    private static ushort mirror_vars_var6 { get => BitConverter.ToUInt16(g_ram, MV + 0xC); set => BitConverter.TryWriteBytes(g_ram.AsSpan(MV + 0xC), value); }
    private static ushort mirror_vars_var7 { get => BitConverter.ToUInt16(g_ram, MV + 0xE); set => BitConverter.TryWriteBytes(g_ram.AsSpan(MV + 0xE), value); }
    private static ushort mirror_vars_var8 { get => BitConverter.ToUInt16(g_ram, MV + 0x10); set => BitConverter.TryWriteBytes(g_ram.AsSpan(MV + 0x10), value); }
    private static ushort mirror_vars_var9 { get => BitConverter.ToUInt16(g_ram, MV + 0x12); set => BitConverter.TryWriteBytes(g_ram.AsSpan(MV + 0x12), value); }
    private static ushort mirror_vars_var10 { get => BitConverter.ToUInt16(g_ram, MV + 0x14); set => BitConverter.TryWriteBytes(g_ram.AsSpan(MV + 0x14), value); }
    private static ushort mirror_vars_var11 { get => BitConverter.ToUInt16(g_ram, MV + 0x16); set => BitConverter.TryWriteBytes(g_ram.AsSpan(MV + 0x16), value); }
    private static byte mirror_vars_ctr2 { get => g_ram[MV + 0x1A]; set => g_ram[MV + 0x1A] = value; }
    private static byte mirror_vars_ctr { get => g_ram[MV + 0x1B]; set => g_ram[MV + 0x1B] = value; }

    // XY helper for map indexing
    private static int XY(int x, int y) => y * 64 + x;

    private static void Sprite_ReloadAll_Overworld() { Sprite.Sprite_ReloadAll_Overworld(); }
    private static void Sprite_OverworldReloadAll_justLoad() { Sprite.Sprite_OverworldReloadAll_justLoad(); }
    private static void Sprite_InitializeMirrorPortal() { Sprite.Sprite_InitializeMirrorPortal(); }
    private static void Sprite_InitializeSlots() { Sprite.Sprite_InitializeSlots(); }
    private static void Sprite_SpawnImmediatelySmashedTerrain(int kind, int x, int y) { Sprite.Sprite_SpawnImmediatelySmashedTerrain((byte)kind, (ushort)x, (ushort)y); }
    private static void AncillaAdd_BushPoof(int x, int y) { Ancilla.AncillaAdd_BushPoof((ushort)x, (ushort)y); }
    private static void Hud_HandleItemSwitchInputs() { Hud.Hud_HandleItemSwitchInputs(); }
    private static void Hud_SuperBombIndicator() { Hud.Hud_SuperBombIndicator(); }
    private static void Hud_FloorIndicator() { Hud.Hud_FloorIndicator(); }
    // port: the mirror's passage (Module09_MirrorWarp) names the other world's area at once, while the one Link leaves stays
    // on the screen until all of it is white: only then are the other's tiles and map put there (AnimateMirrorWarp, its step 7).
    internal static bool MirrorLeaves =>
        main_module_index == 9 && submodule_index is 35 or 44 && subsubmodule_index != 0 && overworld_map_state < 8;
    /// <summary>port: overworld_area_index as the screen has it, the one left through the mirror until it is white.</summary>
    public static int ShownArea => overworld_area_index ^ (MirrorLeaves ? 0x40 : 0);
    /// <summary>port: overworld_screen_index the same way.</summary>
    public static int ShownScreen => overworld_screen_index ^ (MirrorLeaves ? 0x40 : 0);

    /// <summary>
    /// The area whose look the screen has (its colours, backdrop, graphics, animated tiles): the screen itself, or in a
    /// mod's world the game area its area looks like (a dark world one: the dark world's colours; Death Mountain: the
    /// mountain's).
    /// </summary>
    internal static int LookScreen
    {
        get
        {
            int si = overworld_screen_index;
            if (si >= 0x80 || GameHost.InModWorld is not { } w) return si;
            return w.PropsArea(si & 0x3f) | (si & 0x40);   // port: a mod's world
        }
    }

    /// <summary>port: the animated tiles loaded are the clouds under Death Mountain, of either world, in the water's place (the rule of every
    /// DecompressAnimatedOverworldTiles).</summary>
    internal static bool CloudsForWater => (LookScreen & 0xbf) is 3 or 5 or 7;

    public static void OverworldLoadScreensPaletteSet()
    {
        int look = LookScreen;   // port: a mod's world (the screen's in the game)
        byte sc = (byte)(look & 0x3f);
        byte x = (byte)((sc == 3 || sc == 5 || sc == 7) ? 2 : 0);
        x += (byte)((look & 0x40) != 0 ? 1 : 0);
        LoadGfx.Overworld_LoadAreaPalettesEx(x);
    }

    public static void Overworld_LoadPalettes(int bg, int spr)
    {
        overworld_palette_aux_or_main = 0;
        int dIdx = bg * 3;
        sbyte d0 = LoadGfx.kOwBgPalInfo[dIdx + 0];
        sbyte d1 = LoadGfx.kOwBgPalInfo[dIdx + 1];
        sbyte d2 = LoadGfx.kOwBgPalInfo[dIdx + 2];
        if (d0 >= 0) overworld_palette_aux1_bp2to4_hi = (byte)d0;
        if (d1 >= 0) overworld_palette_aux2_bp5to7_hi = (byte)d1;
        if (d2 >= 0) overworld_palette_aux3_bp7_lo = (byte)d2;

        int sIdx = spr * 2;
        sbyte s0 = LoadGfx.kOwSprPalInfo[sIdx + 0];
        sbyte s1 = LoadGfx.kOwSprPalInfo[sIdx + 1];
        if (s0 >= 0) palette_sp5l = (byte)s0;
        if (s1 >= 0) palette_sp6l = (byte)s1;
        LoadGfx.Palette_Load_OWBG1();
        LoadGfx.Palette_Load_OWBG2();
        LoadGfx.Palette_Load_OWBG3();
        LoadGfx.Palette_Load_Sp5L();
        LoadGfx.Palette_Load_Sp6L();
        GameHost.InModWorld?.Palette();   // port: a mod's world's colors
    }

    /// <summary>port: of <see cref="Overworld_LoadPalettes"/>, only the palettes the area sets itself (not those it leaves as they are, -1).</summary>
    internal static void LoadOwnPalettes(int bg, int spr)
    {
        overworld_palette_aux_or_main = 0;
        var b = LoadGfx.kOwBgPalInfo.AsSpan(bg * 3, 3);
        var s = LoadGfx.kOwSprPalInfo.AsSpan(spr * 2, 2);
        if (b[0] >= 0) { overworld_palette_aux1_bp2to4_hi = (byte)b[0]; LoadGfx.Palette_Load_OWBG1(); }
        if (b[1] >= 0) { overworld_palette_aux2_bp5to7_hi = (byte)b[1]; LoadGfx.Palette_Load_OWBG2(); }
        if (b[2] >= 0) { overworld_palette_aux3_bp7_lo = (byte)b[2]; LoadGfx.Palette_Load_OWBG3(); }
        if (s[0] >= 0) { palette_sp5l = (byte)s[0]; LoadGfx.Palette_Load_Sp5L(); }
        if (s[1] >= 0) { palette_sp6l = (byte)s[1]; LoadGfx.Palette_Load_Sp6L(); }
    }

    private static void Palette_SpecialOw()
    {
        ushort c = Palette_GetOwBgColor();
        aux_palette_buffer[0] = c;
        aux_palette_buffer[32] = c;
        LoadGfx.SetBackdropcolorBlack();
    }

    public static void SpecialOverworld_CopyPalettesToCache()
    {
        for (int i = 32; i < 32 * 8; i++)
            main_palette_buffer[i] = 0;
        for (int i = 0; i < 8; i++)
        {
            main_palette_buffer[i] = aux_palette_buffer[i];
            main_palette_buffer[i + 0x8] = aux_palette_buffer[i + 0x8];
            main_palette_buffer[i + 0x10] = aux_palette_buffer[i + 0x10];
            main_palette_buffer[i + 0x18] = aux_palette_buffer[i + 0x18];
            main_palette_buffer[i + 0xd8] = aux_palette_buffer[i + 0xd8];
            main_palette_buffer[i + 0xe8] = aux_palette_buffer[i + 0xe8];
            main_palette_buffer[i + 0xf0] = aux_palette_buffer[i + 0xf0];
            main_palette_buffer[i + 0xf8] = aux_palette_buffer[i + 0xf8];
        }
        MOSAIC_copy = 0xf7;
        mosaic_level = 0xf7;
        flag_update_cgram_in_nmi++;
    }

    private static void Follower_Initialize() { Tagalong.Follower_Initialize(); }
    private static void Follower_Disable() { Tagalong.Follower_Disable(); }
    private static void ApplyPaletteFilter_bounce() { LoadGfx.ApplyPaletteFilter_bounce(); }

    private static void PaletteFilter_IsolateWhirlpoolBlue()
    {
        for (int i = 0x20; i != 0x100; i++)
        {
            ushort t = main_palette_buffer[i];
            if ((t & 0x3e0) != 0)
                t -= 0x20;
            if ((t & 0x1f) != 0)
                t -= 1;
            main_palette_buffer[i] = t;
        }
        main_palette_buffer[0] = main_palette_buffer[32];
        if (++palette_filter_countdown == 31)
        {
            palette_filter_countdown = 0;
            subsubmodule_index++;
            mosaic_level = 0xf0;
        }
        BGMODE_copy = 9;
        MOSAIC_copy = (byte)(mosaic_level | 3);
        flag_update_cgram_in_nmi++;
    }

    private static void PaletteFilter_WhirlpoolRestoreRedGreen()
    {
        for (int i = 0x20; i != 0x100; i++)
        {
            ushort u0 = (ushort)(aux_palette_buffer[i] & 0x3e0);
            ushort u1 = (ushort)(aux_palette_buffer[i] & 0x1f);
            ushort t = main_palette_buffer[i];
            if ((t & 0x3e0) != u0)
                t += 0x20;
            if ((t & 0x1f) != u1)
                t += 1;
            main_palette_buffer[i] = t;
        }
        main_palette_buffer[0] = main_palette_buffer[32];
        if (++palette_filter_countdown == 31)
        {
            palette_filter_countdown = 0;
            subsubmodule_index++;
        }
        flag_update_cgram_in_nmi++;
    }

    private static void PaletteFilter_WhirlpoolRestoreBlue()
    {
        if ((frame_counter & 1) != 0)
        {
            for (int i = 0x20; i != 0x100; i++)
            {
                ushort u = (ushort)(aux_palette_buffer[i] & 0x7c00);
                ushort t = main_palette_buffer[i];
                if ((t & 0x7C00) != u)
                    t -= 0x400;
                main_palette_buffer[i] = t;
            }
            main_palette_buffer[0] = main_palette_buffer[32];
            if ((palette_filter_countdown & 1) == 0)
                mosaic_level = (byte)(mosaic_level - 16);
            if (++palette_filter_countdown == 31)
            {
                palette_filter_countdown = 0;
                subsubmodule_index++;
                mosaic_level = 0;
            }
        }
        BGMODE_copy = 9;
        MOSAIC_copy = (byte)(mosaic_level | 3);
        flag_update_cgram_in_nmi++;
    }

    private static void Dungeon_ApproachFixedColor(byte a) { Dungeon.Dungeon_ApproachFixedColor_variable(a); }
    private static void IrisSpotlight_close_() { IrisSpotlight_close(); }
    private static void DisplaySelectMenu_() { Messaging.DisplaySelectMenu(); }
    private static bool DidPressButtonForMap_() { return Messaging.DidPressButtonForMap(); }
    private static void Overworld_LoadOverlayAndMap_() { Messaging.Overworld_LoadOverlayAndMap(); }
    private static void Main_ShowTextMessage_() { Misc.Main_ShowTextMessage(); }

    // ========== ROM data accessors ==========
    internal static byte KOverworldMapIsSmall(int i) => GameHost.InModWorld?.IsSmall(i & 0x3f) ?? GetAssetU8(kOverworldMapIsSmall_idx, i);   // port: a mod's world's layout
    // Port: the per-area layout tables, from a mod's world's own layout while Link is in one.
    /// <summary>The game's own layout: the area (its top left cell) cell <paramref name="cell"/> (0-63) belongs to.</summary>
    public static int GameAreaHead(int cell) => OwLayout.Custom ? OwLayout.Head(cell) : kOverworldAreaHeads[cell & 0x3f];   // port: the data's layout (OwLayout)
    /// <summary>The C's own kOverworldAreaHeads (the game's layout).</summary>
    public static int GameAreaHeadOfC(int cell) => kOverworldAreaHeads[cell & 0x3f];
    public static ushort OffsetBaseX(int i) => GameHost.InModWorld is { } w ? (ushort)((w.AreaHead(i & 0x3f) & 7) * 0x200) : OwLayout.Custom ? OwLayout.OffsetBaseX(i) : kOverworld_OffsetBaseX[i];
    public static ushort OffsetBaseY(int i) => GameHost.InModWorld is { } w ? (ushort)((w.AreaHead(i & 0x3f) >> 3) * 0x200) : OwLayout.Custom ? OwLayout.OffsetBaseY(i) : kOverworld_OffsetBaseY[i];
    // Port: the camera's span in an area (kOverworld_Size1 / Size2), a mod's area of any size from its width and height.
    internal static int AreaSize1(int big, int area) => GameHost.InModWorld is { } w ? w.AreaHeight(area & 0x3f) * 0x200 - 0xe2 : kOverworld_Size1[big];
    internal static int AreaSize2(int big, int area) => GameHost.InModWorld is { } w ? w.AreaWidth(area & 0x3f) * 0x200 - 0x100 : kOverworld_Size2[big];
    private static ushort UpDownScrollTarget(int i) => GameHost.InModWorld != null || OwLayout.Custom ? (ushort)(OffsetBaseY(i) - 0xe0) : kOverworld_UpDownScrollTarget[i];
    private static ushort LeftRightScrollTarget(int i) => GameHost.InModWorld != null || OwLayout.Custom ? (ushort)(OffsetBaseX(i) - 0x100) : kOverworld_LeftRightScrollTarget[i];
    // Port: in a mod's world, an area's look comes from the game area it names (GameHost.InModWorld).
    private static byte KOverworldAuxTileThemeIndexes(int i) => GetAssetU8(kOverworldAuxTileThemeIndexes_idx, GameHost.InModWorld?.PropsArea(i) ?? i);
    /// <summary>The background palette set of game area <paramref name="i"/> (the open world's switch).</summary>
    public static byte BgPaletteOf(int i) => KOverworldBgPalettes(i);
    /// <summary>The aux tile set of game area <paramref name="i"/> (the open world's banks).</summary>
    public static byte AuxThemeOf(int i) => KOverworldAuxTileThemeIndexes(i);
    private static byte KOverworldBgPalettes(int i) => GetAssetU8(kOverworldBgPalettes_idx, GameHost.InModWorld?.PropsArea(i) ?? i);

    // ========== Module Entry Points ==========

    public static void Module08_OverworldLoad()
    {
        switch (submodule_index)
        {
            case 0: PreOverworld_LoadProperties(); break;
            case 1: PreOverworld_LoadOverlays(); break;
            case 2: Module08_02_LoadAndAdvance(); break;
        }
    }

    public static void Module09_Overworld()
    {
        // Dispatch to submodule
        switch (submodule_index)
        {
            case 0: Module09_00_PlayerControl(); break;
            case 1: Module09_LoadAuxGFX(); break;
            case 2: Overworld_FinishTransGfx(); break;
            case 3: Module09_LoadNewMapAndGFX(); break;
            case 4: Module09_LoadNewSprites(); break;
            case 5: Overworld_StartScrollTransition(); break;
            case 6: Overworld_RunScrollTransition(); break;
            case 7: Overworld_EaseOffScrollTransition(); break;
            case 8: Overworld_FinalizeEntryOntoScreen(); break;
            case 9: Module09_09_OpenBigDoorFromExiting(); break;
            case 10: Module09_0A_WalkFromExiting_FacingDown(); break;
            case 11: Module09_0B_WalkFromExiting_FacingUp(); break;
            case 12: Module09_0C_OpenBigDoor(); break;
            case 13: Overworld_StartMosaicTransition(); break;
            case 14: PreOverworld_LoadOverlays(); break;
            case 15: Module09_LoadAuxGFX(); break;
            case 16: Overworld_FinishTransGfx(); break;
            case 17: Module09_LoadNewMapAndGFX(); break;
            case 18: Module09_LoadNewSprites(); break;
            case 19: Overworld_StartScrollTransition(); break;
            case 20: Overworld_RunScrollTransition(); break;
            case 21: Overworld_EaseOffScrollTransition(); break;
            case 22: Module09_FadeBackInFromMosaic(); break;
            case 23: Overworld_StartMosaicTransition(); break;
            case 24: Overworld_Func18(); break;
            case 25: Overworld_Func19(); break;
            case 26: Module09_LoadAuxGFX(); break;
            case 27: Overworld_FinishTransGfx(); break;
            case 28: Overworld_Func1C(); break;
            case 29: Overworld_Func1D(); break;
            case 30: Overworld_Func1E(); break;
            case 31: Overworld_Func1F(); break;
            case 32: Overworld_LoadOverlays2(); break;
            case 33: Overworld_LoadAmbientOverlayFalse(); break;
            case 34: Overworld_Func22(); break;
            case 35: Module09_MirrorWarp(); break;
            case 36: Overworld_StartMosaicTransition(); break;
            case 37: Overworld_LoadOverlays(); break;
            case 38: Module09_LoadAuxGFX(); break;
            case 39: Overworld_FinishTransGfx(); break;
            case 40: Overworld_LoadAndBuildScreen(); break;
            case 41: Module09_FadeBackInFromMosaic(); break;
            case 42: Module09_2A_RecoverFromDrowning(); break;
            case 43: Overworld_Func2B(); break;
            case 44: Module09_MirrorWarp(); break;
            case 45: Overworld_WeathervaneExplosion(); break;
            case 46: Module09_2E_Whirlpool(); break;
            case 47: Overworld_Func2F(); break;
            default: break;
        }

        int bg2x = BG2HOFS_copy2;
        int bg2y = BG2VOFS_copy2;
        int bg1x = BG1HOFS_copy2;
        int bg1y = BG1VOFS_copy2;

        BG2HOFS_copy2 = BG2HOFS_copy = (ushort)(bg2x + bg1_x_offset);
        BG2VOFS_copy2 = BG2VOFS_copy = (ushort)(bg2y + bg1_y_offset);
        BG1HOFS_copy2 = BG1HOFS_copy = (ushort)(bg1x + bg1_x_offset);
        BG1VOFS_copy2 = BG1VOFS_copy = (ushort)(bg1y + bg1_y_offset);

        Sprite.Sprite_Main();

        BG2HOFS_copy2 = (ushort)bg2x;
        BG2VOFS_copy2 = (ushort)bg2y;
        BG1HOFS_copy2 = (ushort)bg1x;
        BG1VOFS_copy2 = (ushort)bg1y;

        PlayerOam.LinkOam_Main();
        if (Partners.On && submodule_index == 0) Partners.DrawOthers(PlayerOam.DrawPartner);   // port
        Hud.Hud_RefillLogic();
        OverworldOverlay_HandleRain();
    }

    // ========== Module 8 submodules ==========
    public static void PreOverworld_LoadProperties()
    {
        CGWSEL_copy = 0x82;
        dung_unk6 = 0;
        AdjustLinkBunnyStatus();
        if (main_module_index == 8)
        {
            LoadOverworldFromDungeon();
            GameHost.Doors.OnOverworldFromDungeon();   // port: mods' fixes for doors leading elsewhere
        }
        else
            LoadOverworldFromSpecialOverworld();
        Overworld_SetSongList();
        link_num_keys = GameHost.KeysOutsideDungeons;   // port: universal keys
        Hud.Hud_RefillLogic();

        byte sc = (byte)overworld_screen_index;
        byte ow_anim_tiles = 0x58;
        byte xt = 2;
        byte dr = (byte)RoomStore.Here;

        bool doDark = false;
        if (sc == 3 || sc == 5 || sc == 7)
        {
            xt = 2;
        }
        else if (sc == 0x43 || sc == 0x45 || sc == 0x47)
        {
            xt = 9;
        }
        else if ((ow_anim_tiles = 0x5a) != 0 && sc >= 0x40)  // C: else if (ow_anim_tiles = 0x5a, sc >= 0x40)
        {
            doDark = true;
        }
        else if ((dr == 0xe3 || dr == 0x18) && !Overworld.MusicByRules || dr == 0x2f || (dr == 0x1f && sc == 0x18))
        {
            xt = (byte)(GameHost.Story.WorldStep() < 3 ? 7 : 2);
        }
        else
        {
            xt = (byte)((savegame_has_master_sword_flags & 0x40) != 0 ? 2 : 5);
            if (dr != 0 && dr != 0xe1)
                doDark = true;
        }
        if (doDark)
        {
            xt = 0xf3;
            if (queued_music_control == 0xf2)
                goto setsong;
            xt = (byte)(GameHost.StoryAnswer(GameHost.kStoryRain, GameHost.Story.WorldStep() < 2) ? 3 : 2);
        }
        if (savegame_is_darkworld != 0)
        {
            xt = (byte)(sc == 0x40 || sc == 0x43 || sc == 0x45 || sc == 0x47 ? 13 : 9);
            if (!GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0))
                xt = 4;
        }
        setsong:
        if (ParallelWorlds.On) (xt, ow_anim_tiles) = ParallelWorlds.SongAtLoad(sc);
        if (GameHost.InModWorld != null) ow_anim_tiles = (byte)((LookScreen & 0xbf) is 3 or 5 or 7 ? 0x58 : 0x5a);   // port: the look's animated tiles
        xt = (byte)GameHost.World.SongFor(xt);   // port: a mod's song for the area (the game's choice given)
        queued_music_control = xt;
        DecompressAnimatedOverworldTiles(ow_anim_tiles);
        InitializeTilesets();
        OverworldLoadScreensPaletteSet();
        Overworld_LoadPalettes(KOverworldBgPalettes(sc), Get_overworld_sprite_palettes(sc));
        Palette_SetOwBgColor();
        if (main_module_index == 8)
            Overworld_LoadPalettesInner();
        else
            SpecialOverworld_CopyPalettesToCache();

        Overworld_SetFixedColAndScroll();
        overworld_fixed_color_plusminus = 0;
        Follower_Initialize();

        if (((byte)overworld_screen_index & 0x3f) == 0)
            DecodeAnimatedSpriteTile_variable(0x1e);
        saved_module_for_menu = 9;
        Sprite_ReloadAll_Overworld();
        if (GameHost.InHomeWorld(overworld_screen_index) && GameHost.InModWorld == null)   // port: the light world (inverted: the dark one); a mod's world has no mirror's portal (its cells are the Light World's numbers: the portal would stand in cell 0)
            Sprite_InitializeMirrorPortal();
        sound_effect_ambient = (byte)(GameHost.StoryAnswer(GameHost.kStoryRain, GameHost.Story.WorldStep() < 2) ? 1 : 5);
        if (follower_indicator == 6)
            follower_indicator = 0;

        is_standing_in_doorway = 0;
        button_mask_b_y = 0;
        button_b_frames = 0;
        link_cant_change_direction = 0;
        link_speed_setting = 0;
        draw_water_ripples_or_grass = 0;
        Dungeon.Dungeon_ResetTorchBackgroundAndPlayerInner();
        if (!GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0) && GameHost.IsBunnyWorld(savegame_is_darkworld != 0))
        {
            link_is_bunny = link_is_bunny_mirror = 1;
            link_player_handler_state = kPlayerState_PermaBunny;
            LoadGearPalettes_bunny();
        }
        BGMODE_copy = 9;
        dung_want_lights_out = 0;
        dung_hdr_collision = 0;
        link_is_on_lower_level = 0;
        link_is_on_lower_level_mirror = 0;
        submodule_index++;
        flag_update_hud_in_nmi++;
        dung_savegame_state_bits = 0;
        LoadOWMusicIfNeeded();
    }

    public static void AdjustLinkBunnyStatus()
    {
        if (GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0))
            ForceNonbunnyStatus();
    }

    // port: what PreOverworld_LoadProperties does to Link in the dark world without the pearl (asked by the mods, and there)
    public static void ForceBunnyStatus()
    {
        link_is_bunny = link_is_bunny_mirror = 1;
        link_player_handler_state = kPlayerState_PermaBunny;
        LoadGearPalettes_bunny();
    }

    public static void ForceNonbunnyStatus()
    {
        link_player_handler_state = kPlayerState_Ground;
        link_timer_tempbunny = 0;
        if (ParallelWorlds.Of123)
            link_is_running = 0;   // (07:FF50)
        link_need_for_poof_for_transform = 0;
        link_is_bunny = 0;
        link_is_bunny_mirror = 0;
        if ((enhanced_features0 & Features.kFeatures0_TurnWhileDashing) != 0)
            link_is_running = 0;
    }

    public static void PreOverworld_LoadOverlays()
    {
        sound_effect_ambient = 5;
        Overworld_LoadOverlays2();
    }

    public static void Module08_02_LoadAndAdvance()
    {
        Overworld_LoadAndBuildScreen();
        OpenWorld.SetCameraAtLoad();   // port: the open world's camera and its bounds set while the screen is still dark (no slide once seen)
        main_module_index = 16;
        submodule_index = 0;
        subsubmodule_index = 0;
    }

    // ========== Module 9 submodules ==========
    private static readonly System.Action s_partnerTurn = Module09_00_PlayerControl;   // port
    public static void Module09_00_PlayerControl()
    {
        if ((flag_custom_spell_anim_active | flag_is_link_immobilized | flag_block_link_menu | trigger_special_entrance) == 0)
        {
            if ((filtered_joypad_H & 0x10) != 0)
            {
                overworld_map_state = 0;
                submodule_index = 1;
                saved_module_for_menu = main_module_index;
                main_module_index = 14;
                return;
            }
            if (DidPressButtonForMap_() && !GameHost.Menus.MapOpens())
                return;   // port: a mod shows something else for the map
            if (DidPressButtonForMap_() && GameHost.InModWorld is { } mapWorld && mapWorld.GameMapPoint() == null)
            {
                mapWorld.OpenMap();   // port: a mod's world has its own map screen
                return;
            }
            if (DidPressButtonForMap_())
            {
                overworld_map_state = 0;
                submodule_index = 7;
                saved_module_for_menu = main_module_index;
                main_module_index = 14;
                return;
            }
            if (GameHost.PortAdditions)
            {
                // Port customisation: Select opens the options screen (new press, so closing it with Select
                // does not open it again while the button is still held).
                if ((filtered_joypad_H & 0x20) != 0)
                {
                    GameHost.Services.OpenOptions();   // HD, over the paused game
                    return;
                }
            }
            else if ((joypad1H_last & 0x20) != 0)
            {
                DisplaySelectMenu_();
                return;
            }
            Hud_HandleItemSwitchInputs();
            if (Hud.ItemLineOpen)
                return;   // port: L or R kept down
        }
        if (trigger_special_entrance != 0)
            Overworld_AnimateEntrance();
        Link_Main();
        if (Partners.On && Partners.EachOther(s_partnerTurn)) return;   // port: several players on one computer
        if (super_bomb_indicator_unk2 != 0xff)
            Hud_SuperBombIndicator();
        current_area_of_player = (ushort)((link_y_coord & 0x1e00) >> 5 | (link_x_coord & 0x1e00) >> 8);
        Graphics_LoadChrHalfSlot();
        OpenWorld.SetCameraBounds();   // port: the open world: the camera goes on into the areas that look alike
        Overworld_OperateCameraScroll();
        OpenWorld.KeepToWalls();   // port: the open world: the view stays on Link's side of a border nobody can walk over
        if (main_module_index != 11)
        {
            Overworld_UseEntrance();
            Overworld_DwDeathMountainPaletteAnimation();
            OverworldHandleTransitions();
        }
        else
        {
            ScrollAndCheckForSOWExit();
        }
    }

    public static void Graphics_LoadChrHalfSlot() { LoadGfx.Graphics_LoadChrHalfSlot(); }

    public static void OverworldHandleTransitions()
    {
        if ((byte)overworld_screen_trans_dir_bits2 != 0)
            OverworldHandleMapScroll();
        if (OpenWorld.HandleTransitions())
            return;   // port: the open world: Link walked into an area that looks like his, no transition

        int dir;
        ushort x, y, t;
        if (link_y_vel != 0)
        {
            dir = link_direction & 12;
            t = (ushort)(link_y_coord - OffsetBaseY((byte)current_area_of_player >> 1));
            if (t < VersionTables.Byte("kOverworld_EdgeTransitionTop", 4)) { y = 6; x = 8; goto compare; }
            if (t >= overworld_right_bottom_bound_for_scroll) { y = 4; x = 4; goto compare; }
        }
        if (link_x_vel != 0)
        {
            dir = link_direction & 3;
            t = (ushort)(link_x_coord - OffsetBaseX((byte)current_area_of_player >> 1));
            if (t < 6) { y = 2; x = 2; goto compare; }
            if (t >= (ushort)(OwBigArea.BoundX(overworld_right_bottom_bound_for_scroll) + 4)) { y = 0; x = 1; goto compare; }   // port: an area as wide as it likes
        }
        Overworld_CheckSpecialSwitchArea();
        return;

        compare:
        if (x == dir && !Link_CheckForEdgeScreenTransition()
            && !OpenWorld.OpenToward((current_area_of_player + kSwitchAreaTab3[y >> 1]) >> 1))   // port: the open world: Link walks on into it
        {
            // after
            y >>= 1;
            OpenWorld.Settle();   // port: another player, who had walked on into the next area: it is the game's from now on
            OwWalls.GiveBack();   // port: the transition counts on the game's own camera
            if (GameHost.InModWorld is { } mw && !mw.EnterCell(((current_area_of_player + kSwitchAreaTab3[y]) >> 1) & 0x3f, y))
                return;   // port: the edge of a mod's world
            Dungeon.Dungeon_ResetTorchBackgroundAndPlayerInner();
            OpenWorld.LoadFromInside((byte)DirToEnum(dir));   // port: ... and on a view inside the area
            map16_load_src_off = OwBigArea.CanonicalSrc(map16_load_src_off);   // port: leaving an area of any size (its window's offset)
            map16_load_src_off = (ushort)(map16_load_src_off & kSwitchAreaTab0[y]);
            int pushed = ((current_area_of_player + kSwitchAreaTab3[y]) >> 1) & 0x3f;
            map16_load_src_off = (ushort)(map16_load_src_off + (GameHost.InModWorld is { } sw   // port: a mod's world has its own layout
                ? OwBigArea.SwitchAreaOffset(sw, y, pushed) ?? sw.SwitchAreaOffset(y, pushed) : OwLayout.Custom ? OwLayout.SwitchAreaOffset(y, pushed) : kSwitchAreaTab1[y * 64 + pushed]));

            byte old_screen = (byte)overworld_screen_index;
            if (old_screen == 0x2a)
                sound_effect_ambient = 0x80;

            byte new_area = (byte)((GameHost.InModWorld?.AreaHead(pushed) ?? (ParallelWorlds.On ? ParallelWorlds.Maze(old_screen & 0x3f, pushed) : GameAreaHead(pushed))) | savegame_is_darkworld);   // port: a mod's world has its own layout
            g_ram[0x8A] = new_area; // BYTE(overworld_screen_index)
            g_ram[0x40A] = new_area; // BYTE(overworld_area_index)

            if (Overworld.MusicByRules)
                OverworldTransition_SongByRules(old_screen, new_area);
            else if (!GameHost.IsBunnyWorld(savegame_is_darkworld != 0) || GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0))
            {
                byte music = Get_overworld_music(new_area);
                if ((music & 0xf0) == 0)
                    sound_effect_ambient = 5;
                if (!Audio.ZeldaIsPlayingMusicTrack((byte)(music & 0xf)))
                    music_control = 0xf1;
            }
            Overworld_LoadGFXAndScreenSize();
            if (GameCode.Has(CodeDifference.OverworldTransitionAddsSubmodule)) submodule_index++; else submodule_index = 1;
            g_ram[0x410] = (byte)dir; // BYTE(overworld_screen_trans_dir_bits)
            g_ram[0x416] = (byte)dir; // BYTE(overworld_screen_trans_dir_bits2)
            byte_7E069C = overworld_screen_transition = (byte)DirToEnum(dir);
            g_ram[0x696] = 0; // BYTE(ow_entrance_value)
            g_ram[0x698] = 0; // BYTE(big_rock_starting_address)
            transition_counter = 0;

            if (GameHost.InModWorld == null && (ParallelWorlds.On ? ParallelWorlds.FadesAt(old_screen) || ParallelWorlds.FadesAt((byte)overworld_screen_index)
                    : (old_screen & 0x3f) == 0 || ((byte)overworld_screen_index & 0xbf) == 0)   // port: the Lost Woods' fog: the game's own area 0
                || OpenWorld.Enabled && old_screen < 0x80)   // port: the open world: a border between areas that do not look alike fades (the C's mosaic transition)
            {
                OpenWorld.PlainFade = OpenWorld.Enabled && (old_screen & 0x3f) != 0 && ((byte)overworld_screen_index & 0x3f) != 0
                    && !(ParallelWorlds.On && (ParallelWorlds.FadesAt(old_screen) || ParallelWorlds.FadesAt((byte)overworld_screen_index)));
                subsubmodule_index = 0;
                submodule_index = 13;
                MOSAIC_copy = 0;
                mosaic_level = 0;
            }
            else
            {
                byte sc = (byte)overworld_screen_index;
                Overworld_LoadPalettes(KOverworldBgPalettes(sc), Get_overworld_sprite_palettes(sc));
                Overworld_CopyPalettesToCache();
            }
            return;
        }
        Overworld_CheckSpecialSwitchArea();
    }

    public static void Overworld_LoadGFXAndScreenSize()
    {
        int i = (byte)overworld_screen_index;
        incremental_counter_for_vram = 0;
        sprite_graphics_index = Get_overworld_sprite_gfx(i);
        aux_tile_theme_index = KOverworldAuxTileThemeIndexes(i);

        overworld_area_is_big_backup = (byte)overworld_area_is_big;
        g_ram[0x712] = (byte)(KOverworldMapIsSmall(i & 0x3f) != 0 ? 0 : 0x20);
        g_ram[0x717] = (byte)(KOverworldMapIsSmall(i & 0x3f) != 0 ? 1 : 3);
        main_tile_theme_index = (byte)((LookScreen & 0x40) != 0 ? 0x21 : 0x20);   // port: LookScreen (a mod's world)
        misc_sprites_graphics_index = kVariousPacks[6 + ((LookScreen & 0x40) != 0 ? 8 : 0)];

        int j = overworld_screen_index & 0xbf;
        overworld_offset_base_y = OffsetBaseY(j);
        overworld_offset_base_x = (ushort)(OffsetBaseX(j) >> 3);

        int m = overworld_area_is_big != 0 ? 0x3f0 : 0x1f0;
        overworld_offset_mask_y = (ushort)m;
        overworld_offset_mask_x = (ushort)(m >> 3);
        OwBigArea.OnScreenSize();   // port: a mod's area of any size: its bottom bound, its window's base and masks
    }

    public static void LoadGFXAndScreenSize() { Overworld_LoadGFXAndScreenSize(); }

    public static void ScrollAndCheckForSOWExit()
    {
        if ((byte)overworld_screen_trans_dir_bits2 != 0)
            OverworldHandleMapScroll();

        // Overworld_GetMap16OfLink_Mult8 inline
        int xc = (link_x_coord + 8) >> 3, yc = link_y_coord + 12;
        int pos = ((yc - overworld_offset_base_y) & overworld_offset_mask_y) * 8 +
                  ((xc - overworld_offset_base_x) & overworld_offset_mask_x);
        int mapIdx = Get_dung_bg2(pos >> 1);
        int a0 = GetAssetU16(kMap16ToMap8_idx, mapIdx * 4) & 0x1ff;

        for (int i = 2; i >= 0; i--)
        {
            if (kSpecialSwitchAreaB_Map8[i] == a0 && kSpecialSwitchAreaB_Screen[i] == overworld_screen_index)
            {
                link_direction = (byte)kSpecialSwitchAreaB_Direction[i];
                byte_7E069C = overworld_screen_transition = (byte)DirToEnum(link_direction);
                submodule_index = 36;
                subsubmodule_index = 0;
                g_ram[0xA0] = 0; // BYTE(dungeon_room_index)
                break;
            }
        }
    }

    /// <summary>
    /// The floodgate's water back as Link leaves for another area (the C's four lines, in Module09_LoadAuxGFX and
    /// FluteMenu_LoadSelectedScreen). Port: a mod keeps it drained for good (the dam may be on the other side of the world).
    /// </summary>
    public static void FloodgateFills()
    {
        if (GameHost.World.FloodgateStays)
            return;
        Set_save_ow_event_info(0x3b, (byte)(Get_save_ow_event_info(0x3b) & ~0x20));
        Set_save_ow_event_info(0x7b, (byte)(Get_save_ow_event_info(0x7b) & ~0x20));
        Set_save_dung_info(267, (ushort)(Get_save_dung_info(267) & ~0x80));
        Set_save_dung_info(40, (ushort)(Get_save_dung_info(40) & ~0x100));
    }

    public static void Module09_LoadAuxGFX()
    {
        FloodgateFills();
        LoadTransAuxGFX();
        PrepTransAuxGfx();
        nmi_disable_core_updates = nmi_subroutine_index = 9;
        submodule_index++;
    }

    public static void Overworld_FinishTransGfx()
    {
        nmi_disable_core_updates = nmi_subroutine_index = 10;
        submodule_index++;
    }

    public static void Module09_LoadNewMapAndGFX()
    {
        word_7E04C8 = 0;
        SomeTileMapChange();
        nmi_disable_core_updates++;
        CreateInitialNewScreenMapToScroll();
        LoadNewSpriteGFXSet();
    }

    public static void Module09_LoadNewSprites()
    {
        if (overworld_screen_transition == 1)
        {
            BG2VOFS_copy2 += 2;
            link_y_coord += 2;
        }
        SetCameraForScroll();
        Sprite_OverworldReloadAll_justLoad();
        num_memorized_tiles = 0;
        if (!GameHost.StoryAnswer(GameHost.kStoryRain, GameHost.Story.WorldStep() < 2) && submodule_index != 18)
            Overworld_SetFixedColAndScroll();
        Overworld_StartScrollTransition();
    }

    /// <summary>
    /// Port: the scroll to the next area ends only with the camera exactly on its target, and loads the new map on every second
    /// step: it counts on a camera that stands at the edge Link leaves by. From a place the game never lets him walk to (the
    /// Mirror to the Dark World option) it may stand beside it, no whole number of steps away: the scroll would go on for ever.
    /// It is put at the edge then, and only then.
    /// </summary>
    private static void SetCameraForScroll()
    {
        int y = overworld_screen_transition, d = kOverworld_Func6B_Tab1[y];
        ushort target = BitConverter.ToUInt16(g_ram, 0x610 + y * 2); // up_down_scroll_target[y]
        if ((((y < 2 ? BG2VOFS_copy2 : BG2HOFS_copy2) - target) & 7) == 0)
            return;
        if (y < 2)
            BG2VOFS_copy2 = (ushort)(target - d * 28);
        else
            BG2HOFS_copy2 = (ushort)(target - d * 32);
    }

    public static void Overworld_StartScrollTransition()
    {
        submodule_index++;
        if ((byte)overworld_screen_trans_dir_bits >= 4)
        {
            g_ram[0x416] = g_ram[0x410]; // BYTE(bits2) = BYTE(bits)
            OverworldTransitionScrollAndLoadMap();
            g_ram[0x416] = 0;
        }
    }

    public static void Overworld_RunScrollTransition()
    {
        Link_HandleMovingAnimation_FullLongEntry();
        Graphics_IncrementalVRAMUpload();
        int rv = OverworldScrollTransition();
        if ((rv & 0xf) == 0)
        {
            g_ram[0x416] = g_ram[0x410];
            OverworldTransitionScrollAndLoadMap();
            g_ram[0x416] = 0;
        }
    }

    public static void Overworld_EaseOffScrollTransition()
    {
        bool small = OwBigArea.TransSmall(g_ram[0x410], KOverworldMapIsSmall((byte)overworld_screen_index) != 0);   // port: per axis in an area of any size
        if (small)
        {
            g_ram[0x416] = g_ram[0x410];
            OverworldTransitionScrollAndLoadMap();
            g_ram[0x416] = 0;
        }
        if (++subsubmodule_index < 8)
            return;
        if ((g_ram[0x410] == 8 || g_ram[0x410] == 2) && subsubmodule_index < 9)
            return;

        subsubmodule_index = 0;
        g_ram[0x410] = 0;

        if (small)
        {
            map16_load_src_off = orange_blue_barrier_state;
            map16_load_dst_off = word_7EC174;
            map16_load_var2 = word_7EC176;
        }
        submodule_index++;
        Follower_Disable();
    }

    public static void Module09_0A_WalkFromExiting_FacingDown()
    {
        link_direction_last = 4;
        Link_HandleMovingAnimation_FullLongEntry();
        link_y_coord += 1;
        if (--ow_countdown_transition != 0)
            return;
        submodule_index = 0;
        link_y_coord += 3;
        link_y_vel = 3;
        Overworld_OperateCameraScroll();
        if ((byte)overworld_screen_trans_dir_bits2 != 0)
            OverworldHandleMapScroll();
    }

    public static void Module09_0B_WalkFromExiting_FacingUp()
    {
        Link_HandleMovingAnimation_FullLongEntry();
        link_y_coord -= 1;
        if (--ow_countdown_transition != 0)
            return;
        submodule_index = 0;
    }

    public static void Module09_09_OpenBigDoorFromExiting()
    {
        if ((byte)door_animation_step_indicator != 3)
        {
            Overworld_DoMapUpdate32x32_conditional();
            return;
        }
        ow_countdown_transition = 36;
        g_ram[0x416] = 0;
        submodule_index++;
    }

    public static void Module09_0C_OpenBigDoor()
    {
        if ((byte)door_animation_step_indicator != 3)
        {
            Overworld_DoMapUpdate32x32_conditional();
            return;
        }
        submodule_index = 0;
        subsubmodule_index = 0;
        g_ram[0x416] = 0;
    }

    public static void Overworld_DoMapUpdate32x32_B()
    {
        Overworld_DoMapUpdate32x32();
        g_ram[0x692] = 0; // BYTE(door_open_closed_counter)
    }

    public static void Overworld_DoMapUpdate32x32_conditional()
    {
        if ((door_open_closed_counter & 7) != 0)
            g_ram[0x692]++; // BYTE(door_open_closed_counter)++
        else
            Overworld_DoMapUpdate32x32();
    }

    public static void Overworld_DoMapUpdate32x32()
    {
        int i = num_memorized_tiles >> 1;
        int j = door_open_closed_counter >> 1;

        Set_memorized_tile_addr(i, big_rock_starting_address);
        Set_memorized_tile_value(i, kDoorAnimTiles[j + 0]);
        Overworld_DrawMap16_Persist(big_rock_starting_address, kDoorAnimTiles[j + 0]);

        Set_memorized_tile_addr(i + 1, (ushort)(big_rock_starting_address + 2));
        Set_memorized_tile_value(i + 1, kDoorAnimTiles[j + 1]);
        Overworld_DrawMap16_Persist((ushort)(big_rock_starting_address + 2), kDoorAnimTiles[j + 1]);

        Set_memorized_tile_addr(i + 2, (ushort)(big_rock_starting_address + 0x80));
        Set_memorized_tile_value(i + 2, kDoorAnimTiles[j + 2]);
        Overworld_DrawMap16_Persist((ushort)(big_rock_starting_address + 0x80), kDoorAnimTiles[j + 2]);

        Set_memorized_tile_addr(i + 3, (ushort)(big_rock_starting_address + 0x82));
        Set_memorized_tile_value(i + 3, kDoorAnimTiles[j + 3]);
        Overworld_DrawMap16_Persist((ushort)(big_rock_starting_address + 0x82), kDoorAnimTiles[j + 3]);

        Set_vram_upload_data(vram_upload_offset >> 1, 0xffff);
        num_memorized_tiles += 8;
        door_animation_step_indicator += (ushort)(door_open_closed_counter == 32 ? 2 : 1);
        nmi_load_bg_from_vram = 1;
        g_ram[0x692]++; // BYTE(door_open_closed_counter)++
    }

    public static void Overworld_StartMosaicTransition()
    {
        ConditionalMosaicControl();
        switch (subsubmodule_index)
        {
            case 0:
                if (Overworld.MusicByRules)
                    MosaicTransition_FadeSongByRules();
                else if ((byte)overworld_screen_index != 0x80)
                {
                    if (!Audio.ZeldaIsPlayingMusicTrack((byte)(Get_overworld_music((byte)overworld_screen_index) & 0xf)))
                        music_control = 0xf1;
                }
                Dungeon.ResetTransitionPropsAndAdvance_ResetInterface();
                break;
            case 1:
                ApplyPaletteFilter_bounce();
                break;
            default:
                INIDISP_copy = 0x80;
                OpenWorld.ViewInside();   // port: the open world: the view back in the area Link leaves, now that it is dark
                subsubmodule_index = 0;
                if ((overworld_screen_index & 0x3f) == 0)
                    DecodeAnimatedSpriteTile_variable(0x1e);
                if ((byte)overworld_area_index != 0 && main_module_index != 11)
                {
                    TM_copy = 0x16;
                    TS_copy = 1;
                    CGWSEL_copy = 0x82;
                    CGADSUB_copy = 0x20;
                    submodule_index++;
                    return;
                }
                if (submodule_index == 36)
                {
                    LoadOverworldFromSpecialOverworld();
                    if ((overworld_screen_index & 0x3f) == 0)
                        DecodeAnimatedSpriteTile_variable(0x1e);
                }
                submodule_index++;
                break;
        }
    }

    public static void Overworld_LoadOverlays()
    {
        Sprite_InitializeSlots();
        Sprite_ReloadAll_Overworld();
        link_state_bits = 0;
        link_picking_throw_state = 0;
        sound_effect_ambient = 5;
        Overworld_LoadOverlays2();
    }

    public static void Overworld_LoadOverlays2()
    {
        overworld_screen_index_prev = overworld_screen_index;
        map16_load_src_off_prev = map16_load_src_off;
        map16_load_var2_prev = map16_load_var2;
        map16_load_dst_off_prev = map16_load_dst_off;
        overworld_screen_transition_prev = overworld_screen_transition;
        overworld_screen_trans_dir_bits_prev = overworld_screen_trans_dir_bits;
        overworld_screen_trans_dir_bits2_prev = overworld_screen_trans_dir_bits2;

        overlay_index = 0;
        BG1VOFS_subpixel = 0;
        BG1HOFS_subpixel = 0;

        int si = overworld_screen_index;
        ushort xv;
        if (si >= 0x80)
        {
            if (ParallelWorlds.On) goto getout;   // (02:AF55: its special places have no overlay)
            xv = 0x97;
            if (dungeon_room_index == 0x180)
            {
                if ((Get_save_ow_event_info(0x80) & 0x40) != 0)
                    goto getout;
                goto load_overlay;
            }
            if (dungeon_room_index == 0x181) { xv = 0x94; goto load_overlay; }
            if (dungeon_room_index == 0x189) { xv = 0x93; goto load_overlay; }
            if (dungeon_room_index == 0x182 || dungeon_room_index == 0x183)
                sound_effect_ambient = 1;
            getout:
            TS_copy = 0;
            submodule_index++;
            return;
        }

        int li = GameHost.InModWorld?.PropsArea(si) ?? si;   // port: a mod's area has the overlay of the game area it looks like
        if (ParallelWorlds.On) { xv = ParallelWorlds.Overlay(li); goto load_overlay; }
        if ((li & 0x3f) == 0)
        {
            xv = (ushort)((li & 0x40) == 0 && (Get_save_ow_event_info(0x80) & 0x40) != 0 ? 0x9e : 0x9d);
            goto load_overlay;
        }

        if (li == 3 || li == 5 || li == 7) { xv = 0x95; goto load_overlay; }
        if (li == 0x43 || li == 0x45 || li == 0x47) { xv = 0x9c; goto load_overlay; }

        // C: comma-operator sets xv=0x9c before this block (side effect of si==0x43/45/47 check)
        // If si==0x70 and event flag set, C keeps xv=0x9c. Otherwise xv=0x9f.
        if (li == 0x70)
        {
            if ((Get_save_ow_event_info(0x70) & 0x20) == 0)
                xv = 0x9f;
            else
                xv = 0x9c; // C: leftover from comma-operator, not 0x9f/0x96
        }
        else
        {
            xv = (ushort)(GameHost.StoryAnswer(GameHost.kStoryRain, GameHost.Story.WorldStep() < 2) ? 0x9f : 0x96);
        }

        load_overlay:
        map16_load_src_off = 0x390;
        overlay_index = overworld_screen_index = xv;
        map16_load_var2 = (ushort)(((map16_load_src_off - 0x400) & 0xf80) >> 7);
        map16_load_dst_off = (ushort)(((map16_load_src_off - 0x10) & 0x3e) >> 1);
        overworld_screen_transition = 0;
        overworld_screen_trans_dir_bits = 0;
        overworld_screen_trans_dir_bits2 = 0;
        CGWSEL_copy = 0x82;
        TM_copy = 0x16;
        TS_copy = 1;
        if (!Overworld.MusicByRules)
            sound_effect_ambient = (byte)(Get_overworld_music((byte)overworld_screen_index) >> 4);
        else if (xv == 0x9f)
            sound_effect_ambient = 1;   // (the rain overlay)

        if (xv == 0x97 || xv == 0x94 || xv == 0x93 || xv == 0x9d || xv == 0x9e || xv == 0x9f)
            CGADSUB_copy = 0x72;
        else if (xv == 0x95 || xv == 0x9c || (byte)overworld_screen_index_prev == (ParallelWorlds.On ? 0x43 : 0x5b) ||   // (02:B07B)
                 ((byte)overworld_screen_index_prev == 0x1b && (submodule_index == 35 || submodule_index == 44)))
            CGADSUB_copy = 0x20;
        else
        {
            TS_copy = 0;
            CGADSUB_copy = 0x20;
        }

        LoadOverworldOverlay();
        if ((byte)overlay_index == 0x94)
            BG1VOFS_copy2 |= 0x100;

        overworld_screen_index = overworld_screen_index_prev;
        map16_load_src_off = map16_load_src_off_prev;
        map16_load_var2 = map16_load_var2_prev;
        map16_load_dst_off = map16_load_dst_off_prev;
        overworld_screen_transition = overworld_screen_transition_prev;
        overworld_screen_trans_dir_bits = overworld_screen_trans_dir_bits_prev;
        overworld_screen_trans_dir_bits2 = overworld_screen_trans_dir_bits2_prev;
    }

    public static void Module09_FadeBackInFromMosaic()
    {
        Overworld_ResetMosaicDown();
        switch (subsubmodule_index)
        {
            case 0:
            {
                byte sc = (byte)overworld_screen_index;
                Overworld_LoadPalettes(KOverworldBgPalettes(sc), Get_overworld_sprite_palettes(sc));
                if (OpenWorld.PlainFade)   // port: the open world: it fades where the C scrolls, which sets this color too (Module09_LoadNewSprites)
                {
                    ushort p = Backdrop((ushort)LookScreen);
                    Set_aux_palette_buffer(0, p);
                    Set_aux_palette_buffer(32, p);
                }
                OverworldMosaicTransition_LoadSpriteGraphicsAndSetMosaic();
                OpenWorld.SetCameraAtLoad();   // port: the open world: the view put where it may be while the screen is still dark
                break;
            }
            case 1:
                Graphics_IncrementalVRAMUpload();
                ApplyPaletteFilter_bounce();
                break;
            default:
                last_music_control = music_unk1;
                OpenWorld.PlainFade = false;
                if (Overworld.MusicByRules)
                    MosaicTransition_SongByRules();
                else if ((byte)overworld_screen_index != 0x80 && (byte)overworld_screen_index != 0x2a)
                {
                    byte m = Get_overworld_music((byte)overworld_screen_index);
                    sound_effect_ambient = (byte)((m >> 4) != 0 ? (m >> 4) : 5);
                    if (!Audio.ZeldaIsPlayingMusicTrack((byte)(m & 0xf)))
                        music_control = (byte)(m & 0xf);
                }
                submodule_index = 8;
                subsubmodule_index = 0;
                if (main_module_index == 11)
                {
                    main_module_index = 9;
                    submodule_index = 31;
                    ow_countdown_transition = 12;
                }
                break;
        }
    }

    public static void Overworld_Func1C()
    {
        Overworld_ResetMosaicDown();
        switch (subsubmodule_index)
        {
            case 0:
                OverworldMosaicTransition_LoadSpriteGraphicsAndSetMosaic();
                break;
            case 1:
                Graphics_IncrementalVRAMUpload();
                ApplyPaletteFilter_bounce();
                break;
            default:
                if (GameCode.Has(CodeDifference.SpecialOverworldGroveOnly) ? (byte)overworld_screen_index != 0x80 : (byte)overworld_screen_index < 0x80)
                    music_control = (byte)((overworld_screen_index & 0x3f) != 0 ? 2 : 5);
                submodule_index = 8;
                subsubmodule_index = 0;
                break;
        }
    }

    public static void OverworldMosaicTransition_LoadSpriteGraphicsAndSetMosaic()
    {
        LoadNewSpriteGFXSet();
        INIDISP_copy = 0xf;
        HDMAEN_copy = 0x80;
        g_ram[0xC007] = (byte)(mosaic_target_level - 1); // BYTE(palette_filter_countdown)
        mosaic_target_level = 0;
        g_ram[0xC009] = 2; // BYTE(darkening_or_lightening_screen)
        subsubmodule_index++;
    }

    public static void Overworld_Func22()
    {
        if (++INIDISP_copy == 15)
        {
            submodule_index = 0;
            subsubmodule_index = 0;
        }
    }

    public static void Overworld_Func18()
    {
        link_maybe_swim_faster = 0;
        byte m = main_module_index;
        byte sub = submodule_index;
        Overworld_EnterSpecialArea();
        Overworld_LoadOverlays();
        submodule_index = (byte)(sub + 1);
        main_module_index = m;
    }

    public static void Overworld_Func19()
    {
        byte m = main_module_index;
        byte sub = submodule_index;
        Module08_02_LoadAndAdvance();
        submodule_index = (byte)(sub + 1);
        main_module_index = m;
    }

    public static void Overworld_Func1D() { /* assert(0) in C */ }
    public static void Overworld_Func1E() { /* assert(0) in C */ }

    public static void Overworld_Func1F()
    {
        Link_HandleMovingAnimation_FullLongEntry();
        int vel = (byte_7E069C & 1) != 0 ? 1 : -1;
        if ((byte_7E069C & 2) != 0)
        {
            link_x_coord = (ushort)(link_x_coord + vel);
            link_x_vel = (byte)vel;
        }
        else
        {
            link_y_coord = (ushort)(link_y_coord + vel);
            link_y_vel = (byte)vel;
        }
        if (--ow_countdown_transition == 0)
        {
            main_module_index = 9;
            subsubmodule_index = submodule_index = 0;
        }
        Overworld_OperateCameraScroll();
    }

    public static void Overworld_Func2B() { Palette_AnimGetMasterSword(); }

    public static void Overworld_Func2F()
    {
        Set_dung_bg2(0x720 / 2, 0x212);
        Overworld_Memorize_Map16_Change(0x720, 0x212);
        Overworld_DrawMap16(0x720, 0x212);
        nmi_load_bg_from_vram = 1;
        submodule_index = 0;
    }

    // ========== Mirror warp ==========
    public static void Module09_MirrorWarp()
    {
        nmi_disable_core_updates++;
        switch (subsubmodule_index)
        {
            case 0:
                if ((byte)overworld_screen_index >= 0x80)
                {
                    submodule_index = 0;
                    subsubmodule_index = 0;
                    overworld_map_state = 0;
                    return;
                }
                music_control = 8;
                flag_overworld_area_did_change = 8;
                if (GameFaults.Corrected(GameFaults.RaceSharesItsFlag)) SpriteMain.RaceLeft = 8;
                countdown_for_blink = 0x90;
                InitializeMirrorHDMA();
                GameHost.World.ModWorld?.Leave();   // port: the mirror goes between the game's own worlds
                savegame_is_darkworld ^= 0x40;
                word_7E04C8 = 0;
                g_ram[0x8A] = g_ram[0x40A] = (byte)((overworld_screen_index & 0x3f) | savegame_is_darkworld);
                overworld_map_state = 0;
                PaletteFilter_InitializeWhiteFilter();
                Overworld_LoadGFXAndScreenSize();
                subsubmodule_index++;
                break;
            case 1:
                subsubmodule_index++;
                HDMAEN_copy = 0xc0;
                goto case 2;
            case 2:
                MirrorWarp_BuildWavingHDMATable();
                break;
            case 3:
                MirrorWarp_BuildDewavingHDMATable();
                break;
            default:
                MirrorWarp_FinalizeAndLoadDestination();
                break;
        }
    }

    public static void MirrorWarp_FinalizeAndLoadDestination()
    {
        ZeldaRtl.HdmaSetup(0, 0xf2fb, 0x41, 0, 0x26, 0); // WH0 = 0x26
        IrisSpotlight_ResetTable();
        palette_filter_countdown = 0;
        darkening_or_lightening_screen = 0;
        ReloadPreviouslyLoadedSheets();
        Overworld_SetSongList();
        HDMAEN_copy = 0x80;
        if (Overworld.MusicByRules)
            MirrorWarp_SongByRules();
        else
        {
            byte m = Get_overworld_music((byte)overworld_screen_index);
            music_control = (byte)(m & 0xf);
            sound_effect_ambient = (byte)(m >> 4);
            if (GameHost.IsBunnyWorld((byte)overworld_screen_index >= 0x40) && !GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0))
                music_control = 4;
        }

        saved_module_for_menu = submodule_index;
        submodule_index = 0;
        subsubmodule_index = 0;
        overworld_map_state = 0;
        nmi_disable_core_updates = 0;
    }

    public static void Overworld_DrawScreenAtCurrentMirrorPosition()
    {
        ushort bak1 = map16_load_src_off;
        ushort bak2 = map16_load_dst_off;
        ushort bak3 = map16_load_var2;
        if (KOverworldMapIsSmall((byte)overworld_screen_index) != 0)
        {
            map16_load_src_off = 0x390;
            map16_load_var2 = (ushort)(((0x390 - 0x400) & 0xf80) >> 7);
            map16_load_dst_off = (ushort)(((0x390 - 0x10) & 0x3e) >> 1);
        }
        Overworld_DrawQuadrantsAndOverlays();
        if (submodule_index == 44)
            MirrorBonk_RecoverChangedTiles();
        map16_load_var2 = bak3;
        map16_load_dst_off = bak2;
        map16_load_src_off = bak1;
    }

    public static void MirrorWarp_LoadSpritesAndColors()
    {
        countdown_for_blink = 0x90;
        ushort bak1 = map16_load_src_off;
        ushort bak2 = map16_load_dst_off;
        ushort bak3 = map16_load_var2;
        if (KOverworldMapIsSmall((byte)overworld_screen_index) != 0)
        {
            map16_load_src_off = 0x390;
            map16_load_var2 = (ushort)(((0x390 - 0x400) & 0xf80) >> 7);
            map16_load_dst_off = (ushort)(((0x390 - 0x10) & 0x3e) >> 1);
        }
        Map16ToMap8(0x2000, 0);
        map16_load_var2 = bak3;
        map16_load_dst_off = bak2;
        map16_load_src_off = bak1;
        OverworldLoadScreensPaletteSet();
        byte sc = (byte)overworld_screen_index;
        Overworld_LoadPalettes(KOverworldBgPalettes(sc), Get_overworld_sprite_palettes(sc));
        Palette_SpecialOw();
        Overworld_SetFixedColAndScroll();
        if ((byte)overworld_screen_index == 0x1b || (byte)overworld_screen_index == 0x5b)
            TS_copy = 1;
        for (int i = 0; i < 16 * 6; i++)
            Set_main_palette_buffer(32 + i, 0x7fff);
        Set_main_palette_buffer(0, 0x7fff);
        if (overworld_screen_index == 0x5b)
        {
            Set_main_palette_buffer(0, 0);
            Set_main_palette_buffer(32, 0);
        }
        Sprite.Sprite_ResetAll();
        Sprite_ReloadAll_Overworld();
        Link_ItemReset_FromOverworldThings();
        Dungeon.Dungeon_ResetTorchBackgroundAndPlayerInner();
        link_player_handler_state = kPlayerState_Mirror;
        if (GameHost.InHomeWorld(overworld_screen_index) && GameHost.InModWorld == null)   // port: the light world (inverted: the dark one); a mod's world has no mirror's portal (its cells are the Light World's numbers: the portal would stand in cell 0)
            Sprite_InitializeMirrorPortal();
    }

    public static void InitializeMirrorHDMA()
    {
        HDMAEN_copy = 0;
        mirror_vars_var0 = 0;
        mirror_vars_var6 = 0;
        mirror_vars_var5 = 0;
        mirror_vars_var7 = 0;
        mirror_vars_var8 = 0;
        mirror_vars_var10 = mirror_vars_var11 = 8;
        mirror_vars_var9 = 21;
        mirror_vars_var1_0 = unchecked((ushort)(-0x200));
        mirror_vars_var1_1 = 0x200;
        mirror_vars_var3_0 = unchecked((ushort)(-0x40));
        mirror_vars_var3_1 = 0x40;

        ZeldaRtl.HdmaSetup(0xF2FB, 0xF2FB, 0x42, unchecked((byte)Snes.SnesRegs.BG1HOFS), unchecked((byte)Snes.SnesRegs.BG2HOFS), 0);

        ushort v = BG2HOFS_copy2;
        for (int i = 0; i < 240; i++)
            Set_hdma_table_dynamic(i, v);
        HDMAEN_copy = 0xc0;
    }

    public static void MirrorWarp_BuildWavingHDMATable()
    {
        MirrorWarp_RunAnimationSubmodules();
        if ((frame_counter & 1) != 0)
            return;

        int y = 240 - 8;
        do
        {
            ushort val = Get_hdma_table_dynamic(y - 8);
            Set_hdma_table_dynamic(y, val);
            Set_hdma_table_dynamic(y + 2, val);
            Set_hdma_table_dynamic(y + 4, val);
            Set_hdma_table_dynamic(y + 6, val);
            y -= 8;
        } while (y != 0);

        int idx = mirror_vars_var0 >> 1;
        ushort[] var1 = { mirror_vars_var1_0, mirror_vars_var1_1 };
        ushort[] var3 = { mirror_vars_var3_0, mirror_vars_var3_1 };
        int t = (short)mirror_vars_var6 + (short)var3[idx];
        if (!sign16((int)(t - var1[idx]) ^ (int)var1[idx]))
        {
            t = var1[idx];
            mirror_vars_var5 = 0;
            mirror_vars_var7 = 0;
            mirror_vars_var0 ^= 2;
        }
        mirror_vars_var6 = (ushort)t;
        t += mirror_vars_var7;
        mirror_vars_var7 = (ushort)(t & 0xff);
        if (sign16(t))
            t |= 0xff;
        else
            t &= ~0xff;
        t = mirror_vars_var5 + swap16((ushort)t);
        mirror_vars_var5 = (ushort)t;
        if (palette_filter_countdown >= 0x30 && (t & ~7) == 0)
        {
            mirror_vars_var1_0 = unchecked((ushort)(-0x100));
            mirror_vars_var1_1 = 0x100;
            subsubmodule_index++;
            t = 0;
        }
        ushort hv = (ushort)(t + BG2HOFS_copy2);
        Set_hdma_table_dynamic(0, hv);
        Set_hdma_table_dynamic(2, hv);
        Set_hdma_table_dynamic(4, hv);
        Set_hdma_table_dynamic(6, hv);
    }

    public static void MirrorWarp_BuildDewavingHDMATable()
    {
        MirrorWarp_RunAnimationSubmodules();
        if ((frame_counter & 1) != 0)
            return;
        int y = 240 - 8;
        do
        {
            ushort val = Get_hdma_table_dynamic(y - 8);
            Set_hdma_table_dynamic(y, val);
            Set_hdma_table_dynamic(y + 2, val);
            Set_hdma_table_dynamic(y + 4, val);
            Set_hdma_table_dynamic(y + 6, val);
            y -= 8;
        } while (y != 0);

        ushort t = (ushort)(Get_hdma_table_dynamic(0xc0) | Get_hdma_table_dynamic(0xc8) | Get_hdma_table_dynamic(0xd0) | Get_hdma_table_dynamic(0xd8));
        if (t == BG2HOFS_copy2)
        {
            HDMAEN_copy = 0;
            subsubmodule_index++;
            Overworld_SetFixedColAndScroll();
            if ((overworld_screen_index & 0x3f) != 0x1b)
            {
                BG1HOFS_copy2 = BG1HOFS_copy = BG2HOFS_copy = BG2HOFS_copy2;
                BG1VOFS_copy2 = BG1VOFS_copy = BG2VOFS_copy = BG2VOFS_copy2;
            }
        }
    }

    // ========== Whirlpool ==========
    public static void Module09_2E_Whirlpool()
    {
        nmi_disable_core_updates++;
        switch (subsubmodule_index)
        {
            case 0:
                sound_effect_1 = 0x34;
                if (!Overworld.MusicByRules)
                    sound_effect_ambient = 5;
                overworld_map_state = 0;
                palette_filter_countdown = 0;
                subsubmodule_index++;
                break;
            case 1: PaletteFilter_WhirlpoolBlue(); break;
            case 2: PaletteFilter_IsolateWhirlpoolBlue(); break;
            case 3:
                COLDATA_copy2 = 0x9f;
                overworld_palette_aux_or_main = 0;
                hud_palette = 0;
                FindPartnerWhirlpoolExit();
                g_ram[0xB2] = 0; // BYTE(dung_draw_width_indicator)
                Overworld_LoadOverlays2();
                submodule_index--;
                nmi_subroutine_index = 12;
                flag_update_cgram_in_nmi = 0;
                COLDATA_copy2 = 0x80;
                INIDISP_copy = 0xf;
                nmi_disable_core_updates++;
                subsubmodule_index++;
                break;
            case 4:
            case 6:
                nmi_subroutine_index = 13;
                nmi_disable_core_updates++;
                subsubmodule_index++;
                break;
            case 5:
                Overworld_LoadOverlayAndMap_();
                nmi_subroutine_index = 12;
                INIDISP_copy = 0xf;
                nmi_disable_core_updates++;
                subsubmodule_index++;
                break;
            case 7:
                Module09_LoadAuxGFX();
                submodule_index--;
                subsubmodule_index++;
                break;
            case 8:
                Overworld_FinishTransGfx();
                INIDISP_copy = 0xf;
                nmi_disable_core_updates++;
                submodule_index--;
                subsubmodule_index++;
                break;
            case 9:
            {
                overworld_palette_aux_or_main = 0;
                Palette_Load_SpriteMain();
                LoadGfx.Palette_Load_SpriteEnvironment();
                Palette_Load_Sp0L();
                Palette_Load_HUD();
                Palette_Load_OWBGMain();
                byte sc = (byte)overworld_screen_index;
                Overworld_LoadPalettes(KOverworldBgPalettes(sc), Get_overworld_sprite_palettes(sc));
                Palette_SetOwBgColor();
                Overworld_SetFixedColAndScroll();
                LoadNewSpriteGFXSet();
                COLDATA_copy2 = 0x80;
                INIDISP_copy = 0xf;
                nmi_disable_core_updates++;
                subsubmodule_index++;
                break;
            }
            case 10:
                PaletteFilter_WhirlpoolRestoreRedGreen();
                if ((byte)palette_filter_countdown != 0)
                    PaletteFilter_WhirlpoolRestoreRedGreen();
                break;
            case 11:
                Graphics_IncrementalVRAMUpload();
                PaletteFilter_WhirlpoolRestoreBlue();
                break;
            case 12:
                countdown_for_blink = 144;
                ReloadPreviouslyLoadedSheets();
                HDMAEN_copy = 0x80;
                if (!Overworld.MusicByRules)
                    sound_effect_ambient = (byte)(Get_overworld_music((byte)overworld_screen_index) >> 4);
                music_control = (byte)(savegame_is_darkworld != 0 ? 9 : 2);
                if (GameHost.World.WhirlpoolRow >= 0) SettleAfterOwnWhirlpool();   // port: Game.World.Map.TakeWhirlpool
                submodule_index = 0;
                subsubmodule_index = 0;
                overworld_map_state = 0;
                nmi_disable_core_updates = 0;
                break;
        }
    }

    // ========== Drowning ==========
    public static void Module09_2A_RecoverFromDrowning()
    {
        switch (subsubmodule_index)
        {
            case 0: Module09_2A_00_ScrollToLand(); break;
            default:
                RecoverPositionAfterDrowning();
                if (GameFaults.Corrected(GameFaults.DrownedElsewhere) && !InCurrentArea())
                {
                    // port: put back on the shore of another area than the one shown: nothing moves on from there
                    link_player_handler_state = Player.kPlayerState_HoldUpItem;
                    link_animation_steps = 0; g_ram[0x67] = 0; link_direction_facing = 2;
                    flag_custom_spell_anim_active = 0; flag_is_link_immobilized = 0; flag_block_link_menu = 0;
                }
                break;
        }
    }

    // port: Link's coordinates are in the area the game has loaded (a large one's other quarters too).
    private static bool InCurrentArea()
    {
        int at = (link_y_coord & 0x1e00) >> 6 | (link_x_coord & 0x1e00) >> 9;
        byte here = (byte)overworld_screen_index;
        return here >= 0x80 ? (at & 0x3f) == 0 && here == 0x80 || (at & 0x3f) is 1 or 2 or 9 or 10 && here == 0x81
            : kOverworldAreaHeads[at & 0x3f] == (here & 0x3f);
    }

    public static void Module09_2A_00_ScrollToLand()
    {
        ushort x = link_x_coord;
        ushort xd = 0;
        if (x != link_x_coord_cached)
        {
            short d = (short)(x > link_x_coord_cached ? -1 : 1);
            x = (ushort)(x + d);
            if (x != link_x_coord_cached)
                x = (ushort)(x + d);
            xd = (ushort)(x - link_x_coord);
            link_x_coord = x;
        }
        ushort y = link_y_coord;
        ushort yd = 0;
        if (y != link_y_coord_cached)
        {
            short d = (short)(y > link_y_coord_cached ? -1 : 1);
            y = (ushort)(y + d);
            if (y != link_y_coord_cached)
                y = (ushort)(y + d);
            yd = (ushort)(y - link_y_coord);
            link_y_coord = y;
        }
        link_y_vel = (byte)yd;
        link_x_vel = (byte)xd;
        if (y == link_y_coord_cached && x == link_x_coord_cached)
        {
            subsubmodule_index++;
            link_incapacitated_timer = 0;
            set_when_damaging_enemies = 0;
        }
        Overworld_OperateCameraScroll();
        if ((byte)overworld_screen_trans_dir_bits2 != 0)
            OverworldHandleMapScroll();
    }

    public static void RecoverPositionAfterDrowning()
    {
        link_x_coord = link_x_coord_cached;
        link_y_coord = link_y_coord_cached;
        OW0_ystart = room_scroll_vars_y_vofs1_cached;
        OW0_xstart = room_scroll_vars_y_vofs2_cached;
        OW1_ystart = room_scroll_vars_x_vofs1_cached;
        OW1_xstart = room_scroll_vars_x_vofs2_cached;

        up_down_scroll_target = up_down_scroll_target_cached;
        up_down_scroll_target_end = up_down_scroll_target_end_cached;
        left_right_scroll_target = left_right_scroll_target_cached;
        left_right_scroll_target_end = left_right_scroll_target_end_cached;

        if (player_is_indoors != 0 || GameCode.Has(CodeDifference.DrowningRestoresCameraOutdoors))
        {
            OwWalls.Without(static () =>   // port: what was remembered is the game's own camera
            {
                camera_y_coord_scroll_low = camera_y_coord_scroll_low_cached;
                camera_y_coord_scroll_hi = (ushort)(camera_y_coord_scroll_low + 2);
                camera_x_coord_scroll_low = camera_x_coord_scroll_low_cached;
                camera_x_coord_scroll_hi = (ushort)(camera_x_coord_scroll_low + 2);
            });
        }
        // WORD(quadrant_fullsize_x) = WORD(quadrant_fullsize_x_cached)
        g_ram[0xA6] = g_ram[0xC19C];
        g_ram[0xA7] = g_ram[0xC19D];
        // WORD(link_quadrant_x) = WORD(link_quadrant_x_cached)
        g_ram[0xA9] = g_ram[0xC19E];
        g_ram[0xAA] = g_ram[0xC19F];

        if (player_is_indoors == 0)
        {
            camera_y_coord_scroll_hi = (ushort)(camera_y_coord_scroll_low - 2);
            camera_x_coord_scroll_hi = (ushort)(camera_x_coord_scroll_low - 2);
        }

        link_direction_facing = link_direction_facing_cached;
        link_is_on_lower_level = link_is_on_lower_level_cached;
        link_is_on_lower_level_mirror = link_is_on_lower_level_mirror_cached;
        is_standing_in_doorway = is_standing_in_doorway_cahed;
        dung_cur_floor = dung_cur_floor_cached;
        link_visibility_status = 0;
        countdown_for_blink = 0x90;
        Dungeon.Dungeon_PlayBlipAndCacheQuadrantVisits();
        link_disable_sprite_damage = 0;
        Link_ResetStateAfterDamagingPit();
        tagalong_var5 = 0;
        Follower_Initialize();
        dung_flag_statechange_waterpuzzle = 0;
        overworld_map_state = 0;
        subsubmodule_index = 0;
        overworld_screen_transition = 0;
        submodule_index = 0;
        if (link_health_current == 0)
        {
            mapbak_TM = TM_copy;
            mapbak_TS = TS_copy;
            saved_module_for_menu = main_module_index;
            main_module_index = 18;
            submodule_index = 1;
            countdown_for_blink = 0;
        }
    }

    public static void TakeDamageFromPit()
    {
        link_visibility_status = 12;
        if (!Partners.On)   // port: several players: he comes back by himself, the others play on
            submodule_index = (byte)(player_is_indoors != 0 ? 20 : 42);
        byte fall = GameHost.Player.DamageFromFall(8);   // port: mods
        if (ExtStats.On) { link_health_current = ExtStats.Damage(fall); if (Partners.On) Partners.ComesBack(); return; }   // port: Link's counters past the game's limits (mods)
        link_health_current -= fall;
        if (link_health_current >= 0xa8)
            link_health_current = 0;
        if (Partners.On) Partners.ComesBack();   // port
    }

    // ========== Weathervane ==========
    public static void Overworld_WeathervaneExplosion() { /* empty by design in C source */ }

    // ========== Camera ==========
    public static void Overworld_OperateCameraScroll()
    {
        if (ExtCamera.Leads && ExtCamera.Run(Overworld_OperateCameraScroll))   // port: a mod leads the camera (cutscene)
            return;
        int z = (allow_scroll_z != 0 && link_z_coord != 0xffff) ? link_z_coord : 0;
        ushort y = (ushort)(link_y_coord - z + 12);

        if (link_y_vel != 0)
        {
            int vy = sign8(link_y_vel) ? -1 : 1;
            int av = sign8(link_y_vel) ? (link_y_vel ^ 0xff) + 1 : link_y_vel;
            ushort r4 = 0;
            do
            {
                if (sign8(link_y_vel))
                {
                    if (y <= camera_y_coord_scroll_low)
                        r4 = (ushort)(r4 + OverworldCameraBoundaryCheck(6, 0, vy, 0));
                }
                else
                {
                    if (y >= camera_y_coord_scroll_hi)
                        r4 = (ushort)(r4 + OverworldCameraBoundaryCheck(6, 2, vy, 0));
                }
            } while (--av > 0);
            BitConverter.TryWriteBytes(g_ram.AsSpan(byte_7E069E_offset), r4);
            byte oi = (byte)overlay_index;
            if (oi != 0x97 && oi != 0x9d && r4 != 0)
            {
                ushort subp;
                if (oi == 0xb5 || oi == 0xbe)
                {
                    subp = (ushort)((r4 & 3) << 14);
                    r4 >>= 2;
                    if (r4 >= 0x3000) r4 |= 0xf000;
                }
                else
                {
                    subp = (ushort)((r4 & 1) << 15);
                    r4 >>= 1;
                    if (r4 >= 0x7000) r4 |= 0xf000;
                }
                uint tmp = (uint)(BG1VOFS_subpixel | (BG1VOFS_copy2 << 16));
                tmp += (uint)(subp | (r4 << 16));
                BG1VOFS_subpixel = (ushort)tmp;
                BG1VOFS_copy2 = (ushort)(tmp >> 16);
                if ((overworld_screen_index & 0x3f) == 0x1b)
                {
                    if (BG1VOFS_copy2 <= 0x600)
                    {
                        BG1VOFS_copy2 = OpenWorld.SkyTop;
                        if (BG1VOFS_copy2 < 0x600) BG1VOFS_subpixel = 0;   // port: the view above the area's top, the sky with the ground
                    }
                    else if (BG1VOFS_copy2 >= 0x6c0) BG1VOFS_copy2 = 0x6c0;
                }
            }
        }

        ushort xp = (ushort)(link_x_coord + 8);
        if (link_x_vel != 0)
        {
            int vx = sign8(link_x_vel) ? -1 : 1;
            int ax = sign8(link_x_vel) ? (link_x_vel ^ 0xff) + 1 : link_x_vel;
            ushort r4 = 0;
            do
            {
                if (sign8(link_x_vel))
                {
                    if (xp <= camera_x_coord_scroll_low)
                        r4 = (ushort)(r4 + OverworldCameraBoundaryCheck(0, 4, vx, 4));
                }
                else
                {
                    if (xp >= camera_x_coord_scroll_hi)
                        r4 = (ushort)(r4 + OverworldCameraBoundaryCheck(0, 6, vx, 4));
                }
            } while (--ax > 0);
            BitConverter.TryWriteBytes(g_ram.AsSpan(byte_7E069E_offset + 1), r4);  // WORD(byte_7E069E[1])
            byte oi = (byte)overlay_index;
            if (oi != 0x97 && oi != 0x9d && r4 != 0)
            {
                ushort subp;
                if (oi == 0x95 || oi == 0x9e)
                {
                    subp = (ushort)((r4 & 3) << 14);
                    r4 >>= 2;
                    if (r4 >= 0x3000) r4 |= 0xf000;
                }
                else
                {
                    subp = (ushort)((r4 & 1) << 15);
                    r4 >>= 1;
                    if (r4 >= 0x7000) r4 |= 0xf000;
                }
                uint tmp = (uint)(BG1HOFS_subpixel | (BG1HOFS_copy2 << 16));
                tmp += (uint)(subp | (r4 << 16));
                BG1HOFS_subpixel = (ushort)tmp;
                BG1HOFS_copy2 = (ushort)(tmp >> 16);
            }
        }

        if ((byte)overworld_screen_index != 0x47 || ParallelWorlds.On)   // (02:BCFF)
        {
            if ((byte)overlay_index == 0x9c)
            {
                uint tmp = (uint)(BG1VOFS_subpixel | (BG1VOFS_copy2 << 16));
                tmp -= 0x2000;
                BG1VOFS_subpixel = (ushort)tmp;
                BG1VOFS_copy2 = (ushort)((tmp >> 16) + BitConverter.ToUInt16(g_ram, byte_7E069E_offset));
                BG1HOFS_copy2 = BG2HOFS_copy2;
            }
            else if ((byte)overlay_index == 0x97 || (byte)overlay_index == 0x9d)
            {
                uint tmp = (uint)(BG1VOFS_subpixel | (BG1VOFS_copy2 << 16));
                tmp += 0x2000;
                BG1VOFS_subpixel = (ushort)tmp;
                BG1VOFS_copy2 = (ushort)(tmp >> 16);
                tmp = (uint)(BG1HOFS_subpixel | (BG1HOFS_copy2 << 16));
                tmp += 0x2000;
                BG1HOFS_subpixel = (ushort)tmp;
                BG1HOFS_copy2 = (ushort)(tmp >> 16);
            }
        }

        if (dungeon_room_index == 0x181)
        {
            BG1VOFS_copy2 = (ushort)(BG2VOFS_copy2 | 0x100);
            BG1HOFS_copy2 = BG2HOFS_copy2;
        }
    }

    public static int OverworldCameraBoundaryCheck(int xa, int ya, int vd, int r8)
    {  // 82bd62
        ya >>= 1; r8 >>= 1;

        // C pointer arithmetic over consecutive uint16 WRAM variables:
        int xp = xa != 0 ? 0xE8 : 0xE2;          // &BG2VOFS_copy2 : &BG2HOFS_copy2
        int yp = 0x600 + ya * 2;                 // &(&ow_scroll_vars0.ystart)[ya]
        const int unk1 = 0x624;                  // &overworld_unk1
        const int scrollHi = 0x61A;              // &camera_y_coord_scroll_hi
        const int scrollLow = 0x618;             // &camera_y_coord_scroll_low
        if (WORD(xp) == WORD(yp))
        {
            WORD_SET(unk1 + ya * 2, 0);
            WORD_SET(unk1 + (ya ^ 1) * 2, 0);
            return 0;
        }
        WORD_SET(xp, (ushort)(WORD(xp) + vd));

        int tt = vd + WORD(scrollHi + r8 * 2);
        WORD_SET(scrollHi + r8 * 2, (ushort)tt);
        WORD_SET(scrollLow + r8 * 2, (ushort)(tt + 2));
        int op = unk1 + ya * 2;
        WORD_SET(op, (ushort)(WORD(op) + 1));
        if (!sign16((ushort)(WORD(op) - 0x10)))
        {
            WORD_SET(op, (ushort)(WORD(op) - 0x10));
            overworld_screen_trans_dir_bits2 |= kOverworld_Func2_Tab[ya];
        }
        WORD_SET(unk1 + (ya ^ 1) * 2, (ushort)-WORD(unk1 + ya * 2));
        return vd;

        static ushort WORD(int a) => BitConverter.ToUInt16(g_ram, a);
        static void WORD_SET(int a, ushort v) { g_ram[a] = (byte)v; g_ram[a + 1] = (byte)(v >> 8); }
    }

    public static int OverworldScrollTransition()
    {
        transition_counter++;
        int y = overworld_screen_transition;
        int d = kOverworld_Func6B_Tab1[y];
        int rv;
        if (y < 2)
        {
            Set_byte_7E069E(0, (byte)d);
            BG2VOFS_copy2 = (ushort)(BG2VOFS_copy2 + d);
            rv = BG2VOFS_copy2;
            if ((byte)overworld_screen_index != 0x1b && (byte)overworld_screen_index != 0x5b)
                BG1VOFS_copy2 = BG2VOFS_copy2;
            if (transition_counter >= VersionTables.Words("kOverworld_Func6B_Tab2", kOverworld_Func6B_Tab2)[y])
                link_y_coord = (ushort)(link_y_coord + d);
            ushort target = BitConverter.ToUInt16(g_ram, 0x610 + y * 2); // up_down_scroll_target[y]
            if (rv != target)
                return rv;
            if (y == 0) BG2VOFS_copy2 -= 2;
            link_y_coord &= unchecked((ushort)~7);
            camera_y_coord_scroll_hi = (ushort)(link_y_coord + kOverworld_Func6B_Tab3[y] + 11);
            camera_y_coord_scroll_low = (ushort)(camera_y_coord_scroll_hi + 2);
            overworld_unk1 = overworld_unk1_neg = 0;
        }
        else
        {
            Set_byte_7E069E(1, (byte)d);
            BG2HOFS_copy2 = (ushort)(BG2HOFS_copy2 + d);
            rv = BG2HOFS_copy2;
            if ((byte)overworld_screen_index != 0x1b && (byte)overworld_screen_index != 0x5b)
                BG1HOFS_copy2 = BG2HOFS_copy2;
            if (transition_counter >= VersionTables.Words("kOverworld_Func6B_Tab2", kOverworld_Func6B_Tab2)[y])
                link_x_coord = (ushort)(link_x_coord + d);
            ushort target = BitConverter.ToUInt16(g_ram, 0x610 + y * 2);
            if (rv != target)
                return rv;
            link_x_coord &= unchecked((ushort)~7);
            camera_x_coord_scroll_hi = (ushort)(link_x_coord + kOverworld_Func6B_Tab3[y] + 11);
            camera_x_coord_scroll_low = (ushort)(camera_x_coord_scroll_hi + 2);
            overworld_unk3 = overworld_unk3_neg = 0;
        }
        Overworld_SetCameraBoundaries(overworld_area_is_big != 0 ? 1 : 0, (current_area_of_player >> 1) + kOverworld_Func6B_AreaDelta[y]);

        flag_overworld_area_did_change = 1;
        if (GameFaults.Corrected(GameFaults.RaceSharesItsFlag)) SpriteMain.RaceLeft = 1;
        submodule_index += 1;
        subsubmodule_index = 0;
        transition_counter = 0;
        Sprite_InitializeSlots();
        return rv;
    }

    public static void Overworld_SetCameraBoundaries(int big, int area)
    {
        if (GameHost.InModWorld is { } mw)
        {
            // port: a mod's area of any size: the tables' values (kOverworld_Size1...) for its width and height
            // (a map of the game data's own: its size in tiles, the camera stopping at its edge)
            int w = mw.AreaWidth(area & 0x3f), h = mw.AreaHeight(area & 0x3f);
            int pw = mw.AreaPixelWidth(area & 0x3f), ph = mw.AreaPixelHeight(area & 0x3f);
            OW0_ystart = OffsetBaseY(area);
            OW0_yend = (ushort)(OW0_ystart + ph - 0xe2);
            OW0_xstart = OffsetBaseX(area);
            OW0_xend = (ushort)(OW0_xstart + pw - 0x100);
            up_down_scroll_target = UpDownScrollTarget(area);
            up_down_scroll_target_end = (ushort)(up_down_scroll_target + h * 0x200 + 0xe0);
            left_right_scroll_target = LeftRightScrollTarget(area);
            left_right_scroll_target_end = (ushort)(left_right_scroll_target + w * 0x200 + 0x100);
            return;
        }
        OW0_ystart = OffsetBaseY(area);
        OW0_yend = (ushort)(OW0_ystart + kOverworld_Size1[big]);
        OW0_xstart = OffsetBaseX(area);
        OW0_xend = (ushort)(OW0_xstart + kOverworld_Size2[big]);
        up_down_scroll_target = UpDownScrollTarget(area);
        up_down_scroll_target_end = (ushort)(up_down_scroll_target + kOverworld_UpDownScrollSize[big]);
        left_right_scroll_target = LeftRightScrollTarget(area);
        left_right_scroll_target_end = (ushort)(left_right_scroll_target + kOverworld_LeftRightScrollSize[big]);
    }

    public static void Overworld_FinalizeEntryOntoScreen()
    {
        Link_HandleMovingAnimation_FullLongEntry();
        int d = (byte_7E069C & 1) != 0 ? 2 : -2;
        if ((byte_7E069C & 2) != 0)
            link_x_coord = (ushort)(d += link_x_coord);
        else
            link_y_coord = (ushort)(d += link_y_coord);
        if ((d & 0xfe) == kOverworld_Func8_tab[byte_7E069C])
        {
            submodule_index = 0;
            subsubmodule_index = 0;
            if (Overworld.MusicByRules)
            {
                if (music_unk1 == 0xf1)
                    music_control = SongAfterEdge();
            }
            else
            {
                byte m = Get_overworld_music((byte)overworld_screen_index);
                sound_effect_ambient = (byte)(m >> 4);
                if (music_unk1 == 0xf1)
                    music_control = (byte)(m & 0xf);
            }
        }
        Overworld_OperateCameraScroll();
        if ((byte)overworld_screen_trans_dir_bits2 != 0)
            OverworldHandleMapScroll();
    }

    // ========== Mosaic ==========
    public static void ConditionalMosaicControl()
    {
        if ((palette_filter_countdown & 1) != 0)
            mosaic_level += 0x10;
        BGMODE_copy = 9;
        MOSAIC_copy = OpenWorld.PlainFade ? (byte)0 : (byte)(mosaic_level | 7);   // port: the open world's fade has no mosaic
    }

    public static void Overworld_ResetMosaicDown()
    {
        if ((palette_filter_countdown & 1) != 0)
            mosaic_level -= 0x10;
        BGMODE_copy = 9;
        MOSAIC_copy = OpenWorld.PlainFade ? (byte)0 : (byte)(mosaic_level | 7);   // port: the open world's fade has no mosaic
    }

    public static void Overworld_ResetMosaic_alwaysIncrease()
    {
        mosaic_level += 0x10;
        BGMODE_copy = 9;
        MOSAIC_copy = OpenWorld.PlainFade ? (byte)0 : (byte)(mosaic_level | 7);   // port: the open world's fade has no mosaic
    }

    public static void PaletteFilter_InitializeWhiteFilter() { LoadGfx.PaletteFilter_InitializeWhiteFilter(); }

    // ========== Song ==========
    public static void Overworld_SetSongList()
    {
        if (GameCode.Has(CodeDifference.OverworldMusicByRules))
            return;   // (no such list: its music by rules)
        byte r0 = 2;
        int y = 0xc0;
        int step = GameHost.Story.WorldStep();   // port: the world's step (mods: Game.Story.WorldStep)
        if (step < 3)
        {
            y = 0x80;
            if (ParallelWorlds.Of123 ? GearStory.Sword != 4 : GearStory.StorySword < 2)
            {
                r0 = 5;
                y = 0x40;
                if (step < 2)
                    y = 0;
            }
        }
        byte[] srcData = GetAssetPtr(kOwMusicSets_idx);
        int srcOff = GetAssetOffset(kOwMusicSets_idx) + y;
        for (int i = 0; i < 64; i++)
            Set_overworld_music(i, srcData[srcOff + i]);
        byte[] src2Data = GetAssetPtr(kOwMusicSets2_idx);
        int src2Off = GetAssetOffset(kOwMusicSets2_idx);
        for (int i = 0; i < 96; i++)
            Set_overworld_music(64 + i, src2Data[src2Off + i]);
        Set_overworld_music(128, r0);
        if (ParallelWorlds.Of123) ParallelWorlds.OtherSongs();
    }

    public static void SetSongList() { Overworld_SetSongList(); }
    public static void LoadOWMusicIfNeeded() { Dungeon.LoadOWMusicIfNeeded(); }

    // ========== Sprite properties ==========
    public static void Sprite_LoadGraphicsProperties()
    {
        byte[] srcGfx = GetAssetPtr(kOverworldSpriteGfx_idx);
        int gfxOff = GetAssetOffset(kOverworldSpriteGfx_idx);
        byte[] srcPal = GetAssetPtr(kOverworldSpritePalettes_idx);
        int palOff = GetAssetOffset(kOverworldSpritePalettes_idx);
        for (int i = 0; i < 64; i++)
        {
            Set_overworld_sprite_gfx(64 + i, srcGfx[gfxOff + 0xc0 + i]);
            Set_overworld_sprite_palettes(64 + i, srcPal[palOff + 0xc0 + i]);
        }
        Sprite_LoadGraphicsProperties_light_world_only();
    }

    public static void Sprite_LoadGraphicsProperties_light_world_only()
    {
        int step = GameHost.Story.WorldStep();   // port: the world's step (mods: Game.Story.WorldStep)
        int i = step < 2 ? 0 : step != 3 ? 1 : 2;
        byte[] srcGfx = GetAssetPtr(kOverworldSpriteGfx_idx);
        int gfxOff = GetAssetOffset(kOverworldSpriteGfx_idx);
        byte[] srcPal = GetAssetPtr(kOverworldSpritePalettes_idx);
        int palOff = GetAssetOffset(kOverworldSpritePalettes_idx);
        for (int j = 0; j < 64; j++)
        {
            Set_overworld_sprite_gfx(j, srcGfx[gfxOff + i * 64 + j]);
            Set_overworld_sprite_palettes(j, srcPal[palOff + i * 64 + j]);
        }
    }

    // ========== Tile interaction ==========
    // C: overworld.c:2655 - simple lookup (used in some overworld contexts)
    public static byte Overworld_ReadTileAttribute(ushort x, ushort y)
    {
        int t = (x - overworld_offset_base_x) & overworld_offset_mask_x;
        t |= ((y - overworld_offset_base_y) & overworld_offset_mask_y) << 3;
        byte rv = GetAssetU8(kSomeTileAttr_idx, OwBigArea.TryReadOutside(x, y, out ushort far) || OpenWorld.TryReadOutside(x, y, out far) ? far : Get_dung_bg2(t >> 1));   // port: past the window of an area of any size
        rv = GameHost.World.TileAttrAt(x << 3, y, rv);   // port: a mod's tile behavior
        return rv;
    }

    /// <summary>The first part of Overworld_SetFixedColAndScroll: the color behind an area's ground.</summary>
    private static ushort Backdrop(ushort si)
    {
        // (the backdrop's colours: a version's own, VersionTables)
        ushort light = VersionTables.Word("kSetFixedCol_Light", 0x2669), dark = VersionTables.Word("kSetFixedCol_Dark", 0x2A32);
        ushort p = VersionTables.Word("kSetFixedCol_Special", 0x19C6);
        if (si == 0x80)
        {
            if (dungeon_room_index == 0x181)
            {
                p = (si & 0x40) != 0 ? dark : light;
            }
        }
        else if (si != 0x81)
        {
            p = 0;
            if (si != 0x5b && (si & 0xbf) != 3 && (si & 0xbf) != 5 && (si & 0xbf) != 7)
                p = (si & 0x40) != 0 ? dark : light;
        }
        return p != 0 ? GameHost.World.GroundColor(p) : p;   // port: the host's own colour
    }

    public static void Overworld_SetFixedColAndScroll()
    {
        TS_copy = 0;
        ushort si = (ushort)LookScreen;   // port: a mod's world
        if (si == 0x80 && dungeon_room_index == 0x181)
            TS_copy = 1;
        ushort p = Backdrop(si);
        Set_main_palette_buffer(0, p);
        Set_aux_palette_buffer(0, p);
        Set_main_palette_buffer(32, p);
        Set_aux_palette_buffer(32, p);

        COLDATA_copy0 = 0x20;
        COLDATA_copy1 = 0x40;
        COLDATA_copy2 = 0x80;

        if (ParallelWorlds.On)   // 0B:FED0: only the other world has an overlay at once (its rain)
        {
            if (si == 0x70)
                goto getout;
            if ((si & 0x40) == 0 && si != 0x80)
            {
                flag_update_cgram_in_nmi += 1;
                return;
            }
        }
        else if (si != 0 && si != 0x40 && si != 0x5b)
        {
            if (si == 0x70)
                goto getout;
            // (a version's own colours, VersionTables: the ROM's X then Y, $9C from X's low byte, $9D-$9E from Y)
            uint cv = FixedColor("kSetFixedCol_MountainX", 0x4c26, "kSetFixedCol_MountainY", 0x8c4c);
            if (si != 3 && si != 5 && si != 7)
            {
                cv = FixedColor("kSetFixedCol_DarkMountainX", 0x4a26, "kSetFixedCol_DarkMountainY", 0x874a);
                if (si != 0x43 && si != 0x45)
                {
                    flag_update_cgram_in_nmi += 1;
                    return;
                }
            }
            COLDATA_copy0 = (byte)(cv);
            COLDATA_copy1 = (byte)(cv >> 8);
            COLDATA_copy2 = (byte)(cv >> 16);
        }

        if (submodule_index != 4)
        {
            BG1VOFS_copy2 = BG2VOFS_copy2;
            BG1HOFS_copy2 = BG2HOFS_copy2;
            if ((si & 0x3f) == 0x1b)
            {
                short yv = (short)(BG2HOFS_copy2 - 0x778);
                yv >>= 1;
                BG1HOFS_copy2 = (ushort)(BG2HOFS_copy2 - yv);
                ushort a = BG1VOFS_copy2;
                if (OpenWorld.SkyTop < 0x600)   // port: the view above the area's top
                {
                    BG1VOFS_copy2 = OpenWorld.SkyTop;
                }
                else if (a >= 0x6C0)
                {
                    a = (ushort)((a - 0x600) & 0x3ff);
                    BG1VOFS_copy2 = (ushort)(a < 0x180 ? (a >> 1) | 0x600 : 0x6c0);
                }
                else
                {
                    BG1VOFS_copy2 = (ushort)((a & 0xff) >> 1 | 0x600);
                }
            }
        }
        else
        {
            if ((si & 0x3f) == 0x1b)
            {
                BG1HOFS_copy2 = (ushort)(g_ram[0x410] != 8 ? 0x838 : BG2HOFS_copy2);
                BG1VOFS_copy2 = 0x6c0;
            }
        }
        getout:
        TS_copy = 1;
        flag_update_cgram_in_nmi++;
    }

    public static void Overworld_Memorize_Map16_Change(ushort pos, ushort value)
    {
        if (value == 0xdc5 || value == 0xdc9)
            return;
        int x = num_memorized_tiles;
        Set_memorized_tile_value(x >> 1, value);
        Set_memorized_tile_addr(x >> 1, pos);
        num_memorized_tiles = (ushort)(x + 2);
    }

    public static void HandlePegPuzzles(ushort pos)
    {
        if (overworld_screen_index == 7)
        {
            if ((Get_save_ow_event_info(7) & 0x20) != 0 || GameHost.World.Inverted)   // port: inverted, solved (TurtleRockPegSolved)
                return;
            ReadOnlySpan<ushort> kPegs = GameHost.World.TurtleRockPegs ?? [0x826, 0x5a0, 0x81a];   // port: the host's order
            if (word_7E04C8 != 0xffff && kPegs[word_7E04C8 >> 1] == pos)
            {
                BitConverter.TryWriteBytes(g_ram.AsSpan(0x12E), (ushort)0x2d00);
                word_7E04C8 += 2;
                if (word_7E04C8 == 6)
                {
                    BitConverter.TryWriteBytes(g_ram.AsSpan(0x12E), (ushort)0x1b00);
                    Set_save_ow_event_info(7, (byte)(Get_save_ow_event_info(7) | 0x20));
                    submodule_index = 47;
                }
            }
            else
            {
                BitConverter.TryWriteBytes(g_ram.AsSpan(0x12E), (ushort)0x3c);
                word_7E04C8 = 0xffff;
            }
        }
        else if (overworld_screen_index == 98)
        {
            if (++word_7E04C8 == 22)
            {
                Set_save_ow_event_info(0x62, (byte)(Get_save_ow_event_info(0x62) | 0x20));
                sound_effect_2 = 27;
                door_open_closed_counter = 0x50;
                big_rock_starting_address = 0xd20;
                Overworld_DoMapUpdate32x32_B();
            }
        }
    }

    public static void GanonTowerEntrance_Func1()
    {
        if (subsubmodule_index == 0)
        {
            sound_effect_1 = 0x2e;
            Palette_AnimGetMasterSword2();
        }
        else
        {
            PaletteFilter_BlindingWhite();
            if ((ushort)darkening_or_lightening_screen == 255)
            {
                palette_filter_countdown = 255;
                subsubmodule_index++;
            }
            else
            {
                Palette_AnimGetMasterSword3();
            }
        }
    }

    public static void Overworld_CheckSpecialSwitchArea()
    {
        if (GameHost.InModWorld != null)
            return;   // port: no way into the game's special areas from a mod's world
        int xc = (link_x_coord + 8) >> 3, yc = link_y_coord + 12;
        int pos = ((yc - overworld_offset_base_y) & overworld_offset_mask_y) * 8 +
                  ((xc - overworld_offset_base_x) & overworld_offset_mask_x);
        int mapIdx = Get_dung_bg2(pos >> 1);
        int a = GetAssetU16(kMap16ToMap8_idx, mapIdx * 4) & 0x1ff;

        for (int i = 3; i >= 0; i--)
        {
            if (kSpecialSwitchArea_Map8[i] == a && kSpecialSwitchArea_Screen[i] == overworld_screen_index)
            {
                dungeon_room_index = kSpecialSwitchArea_Exit[i];
                g_ram[0x410] = g_ram[0x416] = link_direction = kSpecialSwitchArea_Direction[i];
                ushort dirEnum = (ushort)DirToEnum(link_direction);
                // WORD(byte_7E069C) = WORD(overworld_screen_transition) = DirToEnum(link_direction)
                BitConverter.TryWriteBytes(g_ram.AsSpan(0x418), dirEnum);
                BitConverter.TryWriteBytes(g_ram.AsSpan(0x69C), dirEnum);
                submodule_index = 23;
                main_module_index = 11;
                break;
            }
        }
    }

    public static ushort Overworld_ToolAndTileInteraction(ushort x, ushort y)  // 9bbd82
    {
        word_7E04B2 = 0;
        index_of_interacting_tile = 0;
        ushort pos = (ushort)(((y - overworld_offset_base_y) & overworld_offset_mask_y) * 8 +
            ((x - overworld_offset_base_x) & overworld_offset_mask_x));
        ushort attr = Get_overworld_tileattr(pos >> 1), yv;
        ushort result;

        if ((link_item_in_hand & 2) == 0) {
            if ((link_item_in_hand & 0x40) == 0) {
                if (attr == 0x34 || attr == 0x71 || attr == 0x35 || attr == 0x10d ||
                    attr == 0x10f || attr == 0xe1 || attr == 0xe2 || attr == 0xda ||
                    attr == 0xf8 || attr == 0x10e) {  // shovelable
                    if (link_position_mode != 1)
                        return OwnTileNumber(attr);
                    if (overworld_screen_index == 0x2a && pos == 0x492 && !(ParallelWorlds.Of123 && g_ram[0xF34C] is 2 or 3))   // (1B:BE55)
                        word_7E04B2 = pos;
                    yv = 0xdc9;
                    goto check_secret;
                } else if (attr == 0x37e) {  // isThickGrass
                    if (link_position_mode == 1)
                        return OwnTileNumber(attr);
                    scratch_0 = (ushort)(x * 8 - 8);
                    scratch_1 = (ushort)((y - 8) & ~7);
                    index_of_interacting_tile = 3;
                    yv = 0xdc5;
                    goto check_secret;
                }
            }
            if ((yv = 2) != 0 && attr == 0x36 || (yv = 4) != 0 && attr == 0x72a) {
                // is_bush
                if (link_position_mode != 1) {
                    scratch_0 = (ushort)((x & ~1) * 8);
                    scratch_1 = (ushort)(y & ~0xf);
                    index_of_interacting_tile = yv;
                    yv = (ushort)((attr == 0x72a) ? 0xdc8 : 0xdc7);
                    goto check_secret;
                }
                goto after_memoize;
            }
            return OwnTileNumber(attr);
        } else {  // else_1
            if (attr == 0x21b) {
                sound_effect_1 = 17;
                HandlePegPuzzles(pos);
                GameHost.Events.OnPegPounded(x * 8 & ~15 | 8, y & ~15 | 8);   // port: mods
                yv = 0xdcb;
                goto memoize_getout;
            } else { // else_3
                Overworld_PickHammerSfx(attr);
                return OwnTileNumber(attr);
            }
        }
    check_secret:
        result = Overworld_RevealSecret(pos);
        if (result != 0)
            yv = result;
    memoize_getout:
        Set_overworld_tileattr(pos >> 1, yv);
        Overworld_Memorize_Map16_Change(pos, yv);
        Overworld_DrawMap16(pos, yv);
        nmi_load_bg_from_vram = 1;
    after_memoize:
        ushort t;
        t = GetAssetU16(kMap16ToMap8_idx, attr * 4 + ((y & 8) >> 2) + (x & 1));
        attr = GetAssetU8(kMap8DataToTileAttr_idx, t & 0x1ff);
        if (index_of_interacting_tile != 0) {
            Sprite_SpawnImmediatelySmashedTerrain((byte)index_of_interacting_tile, scratch_0, scratch_1);
            AncillaAdd_BushPoof(scratch_0, scratch_1);
            GameHost.Events.OnTerrainBroken(index_of_interacting_tile == 3 ? 1 : index_of_interacting_tile == 2 ? 2 : 3, scratch_0, scratch_1);   // port: mods
        }
        return attr;
    }

    public static byte ToolAndTileInteraction(ushort x, ushort y) => (byte)Overworld_ToolAndTileInteraction(x, y);

    /// <summary>
    /// A 16x16 tile's number as the version of the game numbers it (port: the data numbers the tiles as the USA's;
    /// VersionTables kMap16ToOwnNumber, absent for the USA). Overworld_ToolAndTileInteraction returns the tile's own
    /// number where its callers take a tile type (its low byte): a version that numbers its tiles otherwise reads
    /// another type there (Japan 1.0: tile 0xA9D, the USA's 0xAA3, is type 0x9D).
    /// </summary>
    private static ushort OwnTileNumber(ushort usa)
    {
        byte[] own = VersionTables.Bytes("kMap16ToOwnNumber", null);
        return own != null && usa * 2 + 1 < own.Length ? (ushort)(own[usa * 2] | own[usa * 2 + 1] << 8) : usa;
    }

    public static void Overworld_PickHammerSfx(ushort a)
    {
        ushort attr = GetAssetU8(kMap8DataToTileAttr_idx, GetAssetU16(kMap16ToMap8_idx, a * 4) & 0x1ff);
        byte y;
        if (attr < 0x50) return;
        else if (attr < 0x52) y = 26;
        else if (attr < 0x54) y = 17;
        else if (attr < 0x58) y = 5;
        else return;
        sound_effect_1 = y;
    }

    // ========== Overworld drawing ==========
    public static void Overworld_DrawMap16_Persist(ushort pos, ushort value)
    {
        Set_dung_bg2(pos >> 1, value);
        Overworld_DrawMap16(pos, value);
    }

    public static void Overworld_DrawMap16(ushort pos, ushort value)
    {
        pos = Overworld_FindMap16VRAMAddress(pos);
        int off = vram_upload_offset >> 1;
        Set_vram_upload_data(off + 0, swap16(pos));
        Set_vram_upload_data(off + 1, 0x300);
        Set_vram_upload_data(off + 2, GetAssetU16(kMap16ToMap8_idx, value * 4 + 0));
        Set_vram_upload_data(off + 3, GetAssetU16(kMap16ToMap8_idx, value * 4 + 1));
        Set_vram_upload_data(off + 4, swap16((ushort)(pos + 0x20)));
        Set_vram_upload_data(off + 5, 0x300);
        Set_vram_upload_data(off + 6, GetAssetU16(kMap16ToMap8_idx, value * 4 + 2));
        Set_vram_upload_data(off + 7, GetAssetU16(kMap16ToMap8_idx, value * 4 + 3));
        Set_vram_upload_data(off + 8, 0xffff);
        vram_upload_offset += 16;
    }

    public static void Overworld_AlterTileHardcore(ushort pos, ushort value)  // 9bc9de
    {
        Set_dung_bg2(pos >> 1, value);
        pos = Overworld_FindMap16VRAMAddress(pos);
        int off = vram_upload_offset >> 1;
        Set_vram_upload_data(off + 0, swap16(pos));
        Set_vram_upload_data(off + 1, 0x300);
        Set_vram_upload_data(off + 2, GetAssetU16(kMap16ToMap8_idx, value * 4 + 0));
        Set_vram_upload_data(off + 3, GetAssetU16(kMap16ToMap8_idx, value * 4 + 1));
        Set_vram_upload_data(off + 4, swap16((ushort)(pos + 0x20)));
        Set_vram_upload_data(off + 5, 0x300);
        Set_vram_upload_data(off + 6, GetAssetU16(kMap16ToMap8_idx, value * 4 + 2));
        Set_vram_upload_data(off + 7, GetAssetU16(kMap16ToMap8_idx, value * 4 + 3));
        Set_vram_upload_data(off + 8, 0xffff);
        vram_upload_offset += 16;
    }

    public static ushort Overworld_FindMap16VRAMAddress(ushort addr)
    {
        return (ushort)(((addr & 0x3f) >= 0x20 ? 0x400 : 0) +
                        ((addr & 0xfff) >= 0x800 ? 0x800 : 0) +
                        (addr & 0x1f) +
                        ((addr & 0x780) >> 1));
    }

    // ========== Map drawing ==========
    public static void Overworld_DrawQuadrantsAndOverlays()
    {
        Overworld_DecompressAndDrawAllQuadrants();
        for (int i = 0; i < 16 * 4; i++)
            Set_dung_bg1(i, 0xdc4);
        ushort pos = ow_entrance_value;
        if (pos != 0 && pos != 0xffff)
        {
            if (pos < 0x8000)
            {
                Set_dung_bg2(pos >> 1, 0xDA4);
                Overworld_Memorize_Map16_Change(pos, 0xda4);
                Set_dung_bg2((pos + 2) >> 1, 0xda6);
                Overworld_Memorize_Map16_Change((ushort)(pos + 2), 0xda6);
            }
            else
            {
                pos &= 0x1fff;
                Set_dung_bg2(pos >> 1, 0xdb4);
                Overworld_Memorize_Map16_Change(pos, 0xdb4);
                Set_dung_bg2((pos + 2) >> 1, 0xdb5);
                Overworld_Memorize_Map16_Change((ushort)(pos + 2), 0xdb5);
            }
            ow_entrance_value = 0;
        }
        Overworld_HandleOverlaysAndBombDoors();
        OpenWorld.OnAreaMapBuilt();   // port: the open world keeps the whole world's map
    }

    public static void Overworld_HandleOverlaysAndBombDoors()
    {
        if (GameHost.InModWorld != null)
            return;   // port: the game's overlays and bombed doors belong to its own areas
        if (GameHost.World.Inverted)
        {
            // port: the light world's two rocks the game puts are not in the inverted world (HardcodedRocks)
        }
        else if (overworld_screen_index == 0x33 && !ParallelWorlds.On)   // (02:EF31, EF3A)
            Set_dung_bg2(340, 0x20f);
        else if (overworld_screen_index == 0x2f && !ParallelWorlds.On)
            Set_dung_bg2(1497, 0x20f);
        if ((byte)overworld_screen_index < 0x80 && (Get_save_ow_event_info((byte)overworld_screen_index) & 0x20) != 0)
            Overworld_LoadEventOverlay();
        if ((Get_save_ow_event_info((byte)overworld_screen_index) & 2) != 0)
        {
            int pos = kSecondaryOverlayPerOw[overworld_screen_index] >> 1;
            Set_dung_bg2(pos + 0, 0xdb4);
            Set_dung_bg2(pos + 1, 0xdb5);
        }
    }

    public static void Overworld_DecompressAndDrawAllQuadrants()
    {
        OwExtTilemap.OnAreaDecompress();  // port: keep the old area for the extended tilemap
        int si = overworld_screen_index;
        var mw = GameHost.InModWorld;   // port: a mod's world takes each cell's map from a game cell
        if (mw != null && OwBigArea.Decode(mw, si))
            return;   // port: an area of any size: all its cells, the window into dung_bg2
        Overworld_DecompressAndDrawOneQuadrant(0x2000, mw?.MapArea(si) ?? si + 0);
        Overworld_DecompressAndDrawOneQuadrant(0x2040, mw?.MapArea(si + 1) ?? si + 1);
        Overworld_DecompressAndDrawOneQuadrant(0x3000, mw?.MapArea(si + 8) ?? si + 8);
        Overworld_DecompressAndDrawOneQuadrant(0x3040, mw?.MapArea(si + 9) ?? si + 9);
        OwBorders.Mend(si);   // port: the open world, where two areas do not meet
        GameHost.World.OnOverworldDecoded(si);   // port: mods' tiles over the area's map
    }

    public static void Overworld_DecompressAndDrawOneQuadrant(int dst_off, int screen)
    {
        // Decompress hibytes using FindInAssetArray
        MemBlk hiBlk = kOverworld_Hibytes_Comp(screen);
        Decompress_bank02(0x14400, hiBlk.ptr, hiBlk.offset);
        for (int i = 0; i < 256; i++)
            g_ram[0x14001 + i * 2] = g_ram[0x14400 + i];

        // Decompress lobytes using FindInAssetArray
        MemBlk loBlk = kOverworld_Lobytes_Comp(screen);
        Decompress_bank02(0x14400, loBlk.ptr, loBlk.offset);
        for (int i = 0; i < 256; i++)
            g_ram[0x14000 + i * 2] = g_ram[0x14400 + i];

        // map16_decode_last
        BitConverter.TryWriteBytes(g_ram.AsSpan(0x14440), (ushort)0xffff);

        int srcOff = 0x14000;
        int dstIdx = dst_off;
        for (int j = 0; j < 16; j++)
        {
            for (int i = 0; i < 16; i++)
            {
                ushort input = (ushort)(BitConverter.ToUInt16(g_ram, srcOff) * 2);
                srcOff += 2;
                Overworld_ParseMap32Definition(dstIdx, input);
                dstIdx += 4; // 2 ushorts
            }
            dstIdx += 96 * 2; // 96 ushorts
        }
    }

    public static void Overworld_ParseMap32Definition(int dst_off, ushort input)
    {
        ushort a = (ushort)(input & ~7);
        ushort last = BitConverter.ToUInt16(g_ram, 0x14440); // map16_decode_last
        if (a != last)
        {
            BitConverter.TryWriteBytes(g_ram.AsSpan(0x14440), a); // map16_decode_last = a
            BitConverter.TryWriteBytes(g_ram.AsSpan(0x14442), (ushort)(a >> 1)); // map16_decode_tmp = a >> 1
            int x = (a >> 1) + (a >> 2);

            // Decode map32 -> map16 using the 4 asset tables (indices 60-63)
            byte[] d0 = GetAssetPtr(kMap32ToMap16_0_idx);
            int o0 = GetAssetOffset(kMap32ToMap16_0_idx) + x;
            g_ram[0x14400 + 0] = d0[o0 + 0]; // map16_decode_0[0]
            g_ram[0x14400 + 2] = d0[o0 + 1]; // map16_decode_0[2]
            g_ram[0x14400 + 4] = d0[o0 + 2]; // map16_decode_0[4]
            g_ram[0x14400 + 6] = d0[o0 + 3]; // map16_decode_0[6]
            g_ram[0x14400 + 1] = (byte)(d0[o0 + 4] >> 4);  // map16_decode_0[1]
            g_ram[0x14400 + 3] = (byte)(d0[o0 + 4] & 0xf); // map16_decode_0[3]
            g_ram[0x14400 + 5] = (byte)(d0[o0 + 5] >> 4);  // map16_decode_0[5]
            g_ram[0x14400 + 7] = (byte)(d0[o0 + 5] & 0xf); // map16_decode_0[7]

            byte[] d1 = GetAssetPtr(kMap32ToMap16_1_idx);
            int o1 = GetAssetOffset(kMap32ToMap16_1_idx) + x;
            g_ram[0x14410 + 0] = d1[o1 + 0];
            g_ram[0x14410 + 2] = d1[o1 + 1];
            g_ram[0x14410 + 4] = d1[o1 + 2];
            g_ram[0x14410 + 6] = d1[o1 + 3];
            g_ram[0x14410 + 1] = (byte)(d1[o1 + 4] >> 4);
            g_ram[0x14410 + 3] = (byte)(d1[o1 + 4] & 0xf);
            g_ram[0x14410 + 5] = (byte)(d1[o1 + 5] >> 4);
            g_ram[0x14410 + 7] = (byte)(d1[o1 + 5] & 0xf);

            byte[] d2 = GetAssetPtr(kMap32ToMap16_2_idx);
            int o2 = GetAssetOffset(kMap32ToMap16_2_idx) + x;
            g_ram[0x14420 + 0] = d2[o2 + 0];
            g_ram[0x14420 + 2] = d2[o2 + 1];
            g_ram[0x14420 + 4] = d2[o2 + 2];
            g_ram[0x14420 + 6] = d2[o2 + 3];
            g_ram[0x14420 + 1] = (byte)(d2[o2 + 4] >> 4);
            g_ram[0x14420 + 3] = (byte)(d2[o2 + 4] & 0xf);
            g_ram[0x14420 + 5] = (byte)(d2[o2 + 5] >> 4);
            g_ram[0x14420 + 7] = (byte)(d2[o2 + 5] & 0xf);

            byte[] d3 = GetAssetPtr(kMap32ToMap16_3_idx);
            int o3 = GetAssetOffset(kMap32ToMap16_3_idx) + x;
            g_ram[0x14430 + 0] = d3[o3 + 0];
            g_ram[0x14430 + 2] = d3[o3 + 1];
            g_ram[0x14430 + 4] = d3[o3 + 2];
            g_ram[0x14430 + 6] = d3[o3 + 3];
            g_ram[0x14430 + 1] = (byte)(d3[o3 + 4] >> 4);
            g_ram[0x14430 + 3] = (byte)(d3[o3 + 4] & 0xf);
            g_ram[0x14430 + 5] = (byte)(d3[o3 + 5] >> 4);
            g_ram[0x14430 + 7] = (byte)(d3[o3 + 5] & 0xf);
        }
        // Write decoded values: dst[0], dst[1], dst[64], dst[65]
        // C: map16_decode_0[input & 7] uses byte offsets, NOT word offsets
        int slot = input & 7;
        ushort v0 = BitConverter.ToUInt16(g_ram, 0x14400 + slot);
        ushort v1 = BitConverter.ToUInt16(g_ram, 0x14410 + slot);
        ushort v2 = BitConverter.ToUInt16(g_ram, 0x14420 + slot);
        ushort v3 = BitConverter.ToUInt16(g_ram, 0x14430 + slot);
        // dst[0] = v0, dst[64] = v2, dst[1] = v1, dst[65] = v3
        BitConverter.TryWriteBytes(g_ram.AsSpan(dst_off), v0);
        BitConverter.TryWriteBytes(g_ram.AsSpan(dst_off + 128), v2);
        BitConverter.TryWriteBytes(g_ram.AsSpan(dst_off + 2), v1);
        BitConverter.TryWriteBytes(g_ram.AsSpan(dst_off + 130), v3);
    }

    public static void OverworldLoad_LoadSubOverlayMap32()
    {
        Overworld_DecompressAndDrawOneQuadrant(0x4000, overworld_screen_index);
    }

    public static void LoadOverworldOverlay()
    {
        OverworldLoad_LoadSubOverlayMap32();
        Map16ToMap8(0x4000, 0x1000);
        nmi_subroutine_index = nmi_disable_core_updates = 4;
        submodule_index++;
    }

    public static void Map16ToMap8(int src_off, int r20)
    {
        map16_load_src_off += 0x1000;
        int n = 32;
        int r14 = 0;
        int r10off = 0; // index into word_7F4000 area (pairs of ushorts written at g_ram[0x14000+...])
        do
        {
            OverworldCopyMap16ToBuffer(src_off, (ushort)r20, r14, r10off);
            r14 += 0x100;
            r10off += 4; // 2 ushorts = 4 bytes
            map16_load_src_off -= 0x80;
            map16_load_var2 = (ushort)((map16_load_var2 - 1) & 0x1f);
        } while (--n > 0);
    }

    private static void OverworldCopyMap16ToBuffer(int src_off, ushort r20, int r14, int r10off)
    {
        // Copy map16 values into temp buffer at g_ram[0x500] in wrapped order
        int yr = (map16_load_src_off - 0x410) & 0x1fff;
        int xr = map16_load_dst_off;
        if (OwBigArea.WrapX || OwBigArea.WrapY)
        {
            // port: an area one cell wide (or high) of a mod's world: that axis wraps on its 32 tiles, as the VRAM does
            int r = yr >> 7, c = (yr & 0x7f) >> 1;
            if (OwBigArea.WrapY)
                r &= 31;
            for (int nn = 0; nn < 32; nn++)
            {
                int cc = OwBigArea.WrapX ? (c + nn) & 31 : c + nn;
                Set_dung_replacement_tile_state(xr, BitConverter.ToUInt16(g_ram, src_off + ((r * 0x80 + cc * 2) & 0x1fff)));
                xr = (xr + 1) & 0x1f;
            }
        }
        else
        for (int nn = 0; nn < 32; nn++)
        {
            ushort val = BitConverter.ToUInt16(g_ram, src_off + yr);
            Set_dung_replacement_tile_state(xr, val);
            xr = (xr + 1) & 0x1f;
            yr = (yr + 2) & 0x1fff;
        }

        // Build VRAM stripe data
        ushort r0 = 0;
        int of = map16_load_var2;
        if (of >= 0x10)
        {
            of &= 0xf;
            r0 = 0x800;
        }
        r0 += (ushort)(of * 64);

        int tmpIdx = 0;
        for (int i = 0; i < 2; i++, r0 += 0x400, r14 += 0x40)
        {
            // Write VRAM address header
            ushort vramAddr = (ushort)(r0 | r20);
            // Store into word_7F4000 area
            BitConverter.TryWriteBytes(g_ram.AsSpan(0x14000 + r10off + i * 2), vramAddr);

            for (int j = 0; j < 16; j++, r14 += 4)
            {
                ushort k = Get_dung_replacement_tile_state(tmpIdx++);
                // Read map8 tile data: 4 ushorts per map16 tile
                ushort m0 = GetAssetU16(kMap16ToMap8_idx, k * 4 + 0);
                ushort m1 = GetAssetU16(kMap16ToMap8_idx, k * 4 + 1);
                ushort m2 = GetAssetU16(kMap16ToMap8_idx, k * 4 + 2);
                ushort m3 = GetAssetU16(kMap16ToMap8_idx, k * 4 + 3);
                // Write into dung_bg2_attr_table
                g_ram[dung_bg2_attr_table_offset + r14 + 0] = (byte)(m0 & 0xff);
                g_ram[dung_bg2_attr_table_offset + r14 + 1] = (byte)(m0 >> 8);
                g_ram[dung_bg2_attr_table_offset + r14 + 64] = (byte)(m2 & 0xff);
                g_ram[dung_bg2_attr_table_offset + r14 + 65] = (byte)(m2 >> 8);
                g_ram[dung_bg2_attr_table_offset + r14 + 2] = (byte)(m1 & 0xff);
                g_ram[dung_bg2_attr_table_offset + r14 + 3] = (byte)(m1 >> 8);
                g_ram[dung_bg2_attr_table_offset + r14 + 66] = (byte)(m3 & 0xff);
                g_ram[dung_bg2_attr_table_offset + r14 + 67] = (byte)(m3 >> 8);
            }
        }
    }

    // ========== Ambient / Build ==========
    public static void Overworld_LoadAmbientOverlay(bool load_map_data)
    {
        ushort bak1 = map16_load_src_off, bak2 = map16_load_dst_off, bak3 = map16_load_var2;
        if (KOverworldMapIsSmall((byte)overworld_screen_index) != 0)
        {
            map16_load_src_off = 0x390;
            map16_load_var2 = (ushort)(((0x390 - 0x400) & 0xf80) >> 7);
            map16_load_dst_off = (ushort)(((0x390 - 0x10) & 0x3e) >> 1);
        }
        if (load_map_data) Overworld_DrawQuadrantsAndOverlays();
        Map16ToMap8(0x2000, 0);
        map16_load_var2 = bak3;
        map16_load_dst_off = bak2;
        map16_load_src_off = bak1;
        nmi_subroutine_index = 4;
        nmi_disable_core_updates = 4;
        submodule_index++;
        INIDISP_copy = 0;
    }

    public static void Overworld_LoadAmbientOverlayFalse() { Overworld_LoadAmbientOverlay(false); }
    public static void Overworld_LoadAndBuildScreen() { Overworld_LoadAmbientOverlay(true); }

    // ========== uvram stripe helpers ==========
    // C: uint16 *dst into uvram.data (= &g_ram[0x1100]). dst is a word index relative to uvram.data.
    private const int kUvramData = 0x1100;
    private static void UvramSet(int dst, ushort v) { g_ram[kUvramData + dst * 2] = (byte)v; g_ram[kUvramData + dst * 2 + 1] = (byte)(v >> 8); }

    public static void TriggerAndFinishMapLoadStripe_Y(int n)  // 82ef7a
    {
        g_ram[0x416] = 8;  // BYTE(overworld_screen_trans_dir_bits2) = 8
        nmi_subroutine_index = 3;
        int dst = 0;
        UvramSet(dst++, 0x80);
        do {
            dst = BufferAndBuildMap16Stripes_Y(dst);
            map16_load_src_off -= 0x80;
            map16_load_var2 = (ushort)((map16_load_var2 - 1) & 0x1f);
        } while (--n != 0);
        UvramSet(dst, 0xffff);
    }

    public static void TriggerAndFinishMapLoadStripe_X(int n)  // 82efb3
    {
        g_ram[0x416] = 2;  // BYTE(overworld_screen_trans_dir_bits2) = 2
        nmi_subroutine_index = 3;
        int dst = 0;
        UvramSet(dst++, 0x8040);
        do {
            dst = BufferAndBuildMap16Stripes_X(dst);
            map16_load_src_off -= 2;
            map16_load_dst_off = (ushort)((map16_load_dst_off - 1) & 0x1f);
        } while (--n != 0);
        UvramSet(dst, 0xffff);
    }

    public static void SomeTileMapChange()
    {
        Overworld_DecompressAndDrawAllQuadrants();
        for (int i = 0; i < 64; i++)
            Set_dung_bg1(i, 0xdc4);
        Overworld_HandleOverlaysAndBombDoors();
        OpenWorld.OnAreaMapBuilt();   // port: the open world keeps the whole world's map
        submodule_index++;
    }

    public static void CreateInitialNewScreenMapToScroll()
    {
        if (!OwBigArea.TransSmall(g_ram[0x416], KOverworldMapIsSmall((byte)overworld_screen_index) != 0))   // port: per axis in an area of any size
        {
            switch (g_ram[0x416])
            {
                case 1: CreateInitialOWScreenView_Big_East(); break;
                case 2: CreateInitialOWScreenView_Big_West(); break;
                case 4: CreateInitialOWScreenView_Big_South(); break;
                case 8: CreateInitialOWScreenView_Big_North(); break;
                default: submodule_index = 0; break;
            }
        }
        else
        {
            switch (g_ram[0x416])
            {
                case 1: CreateInitialOWScreenView_Small_East(); break;
                case 2: CreateInitialOWScreenView_Small_West(); break;
                case 4: CreateInitialOWScreenView_Small_South(); break;
                case 8: CreateInitialOWScreenView_Small_North(); break;
                default: submodule_index = 0; break;
            }
        }
    }

    public static void CreateInitialOWScreenView_Big_North() { map16_load_src_off += 0x380; map16_load_var2 = 31; TriggerAndFinishMapLoadStripe_Y(7); }
    public static void CreateInitialOWScreenView_Big_South() { ushort pos = map16_load_src_off; while (pos >= 0x80) pos -= 0x80; map16_load_src_off = (ushort)(pos + 0x780); map16_load_var2 = 7; TriggerAndFinishMapLoadStripe_Y(8); map16_load_var2 = (ushort)((map16_load_var2 + 9) & 0x1f); map16_load_src_off -= 0xB80; }
    public static void CreateInitialOWScreenView_Big_West() { map16_load_src_off += 14; map16_load_dst_off = 31; TriggerAndFinishMapLoadStripe_X(7); }
    public static void CreateInitialOWScreenView_Big_East() { map16_load_src_off = (ushort)(map16_load_src_off - 0x60 + 0x1e); map16_load_dst_off = 7; TriggerAndFinishMapLoadStripe_X(8); map16_load_dst_off = (ushort)((map16_load_dst_off + 9) & 0x1f); map16_load_src_off -= 0x2e; }
    public static void CreateInitialOWScreenView_Small_North() { orange_blue_barrier_state = (ushort)(map16_load_src_off - 0x700); word_7EC174 = map16_load_dst_off; word_7EC176 = 10; map16_load_src_off = 0x1390; map16_load_dst_off = 0; map16_load_var2 = 31; TriggerAndFinishMapLoadStripe_Y(7); }
    public static void CreateInitialOWScreenView_Small_South() { orange_blue_barrier_state = (ushort)(byte)map16_load_src_off; word_7EC174 = map16_load_dst_off; word_7EC176 = 24; map16_load_src_off = 0x790; map16_load_dst_off = 0; map16_load_var2 = 7; TriggerAndFinishMapLoadStripe_Y(8); map16_load_var2 = (ushort)((map16_load_var2 + 9) & 0x1f); map16_load_src_off -= 0xB80; }
    public static void CreateInitialOWScreenView_Small_West() { orange_blue_barrier_state = (ushort)(map16_load_src_off - 0x20); word_7EC174 = 8; word_7EC176 = map16_load_var2; map16_load_src_off = 0x44e; map16_load_var2 = 0; map16_load_dst_off = 31; TriggerAndFinishMapLoadStripe_X(7); }
    public static void CreateInitialOWScreenView_Small_East() { orange_blue_barrier_state = (ushort)(map16_load_src_off - 0x60); word_7EC174 = 0x18; word_7EC176 = map16_load_var2; map16_load_src_off = 0x41e; map16_load_var2 = 0; map16_load_dst_off = 7; TriggerAndFinishMapLoadStripe_X(8); map16_load_dst_off = (ushort)((map16_load_dst_off + 9) & 0x1f); map16_load_src_off -= 0x2e; }

    // ========== Map scroll transition ==========
    public static void OverworldTransitionScrollAndLoadMap()  // 82f20e
    {
        int dst = 0;
        switch ((byte)overworld_screen_trans_dir_bits2) {
        case 1: dst = BuildFullStripeDuringTransition_East(dst); break;
        case 2: dst = BuildFullStripeDuringTransition_West(dst); break;
        case 4: dst = BuildFullStripeDuringTransition_South(dst); break;
        case 8: dst = BuildFullStripeDuringTransition_North(dst); break;
        default:
            submodule_index = 0;
            break;
        }
        UvramSet(dst + 0, 0xffff);
        UvramSet(dst + 1, 0xffff);
        if (dst != 0)
            nmi_subroutine_index = 3;
    }

    private static int BuildFullStripeDuringTransition_North(int dst)  // 82f218
    {
        UvramSet(dst++, 0x80);
        dst = BufferAndBuildMap16Stripes_Y(dst);
        map16_load_src_off -= 0x80;
        map16_load_var2 = (ushort)((map16_load_var2 - 1) & 0x1f);
        return dst;
    }

    private static int BuildFullStripeDuringTransition_South(int dst)  // 82f238
    {
        UvramSet(dst++, 0x80);
        dst = BufferAndBuildMap16Stripes_Y(dst);
        map16_load_src_off += 0x80;
        map16_load_var2 = (ushort)((map16_load_var2 + 1) & 0x1f);
        return dst;
    }

    private static int BuildFullStripeDuringTransition_West(int dst)  // 82f241
    {
        UvramSet(dst++, 0x8040);
        dst = BufferAndBuildMap16Stripes_X(dst);
        map16_load_src_off -= 2;
        map16_load_dst_off = (ushort)((map16_load_dst_off - 1) & 0x1f);
        return dst;
    }

    private static int BuildFullStripeDuringTransition_East(int dst)  // 82f24a
    {
        UvramSet(dst++, 0x8040);
        dst = BufferAndBuildMap16Stripes_X(dst);
        map16_load_src_off += 2;
        map16_load_dst_off = (ushort)((map16_load_dst_off + 1) & 0x1f);
        return dst;
    }

    public static void OverworldHandleMapScroll()  // 82f273
    {
        OwBigArea.Recenter();   // port: an area larger than 2 x 2 cells: its window follows the view
        int dst = 0;
        switch ((byte)overworld_screen_trans_dir_bits2) {
        case 1:
            dst = CheckForNewlyLoadedMapAreas_East(dst);
            g_ram[0x416] = 0;  // BYTE(overworld_screen_trans_dir_bits2)
            break;
        case 2:
            dst = CheckForNewlyLoadedMapAreas_West(dst);
            g_ram[0x416] = 0;
            break;
        case 4:
            dst = CheckForNewlyLoadedMapAreas_South(dst);
            g_ram[0x416] = 0;
            break;
        case 5:
        case 6:
            dst = CheckForNewlyLoadedMapAreas_South(dst);
            g_ram[0x416] &= 3;
            break;
        case 8:
            dst = CheckForNewlyLoadedMapAreas_North(dst);
            g_ram[0x416] = 0;
            break;
        case 9:
        case 10:
            dst = CheckForNewlyLoadedMapAreas_North(dst);
            g_ram[0x416] &= 3;
            break;
        default:
            submodule_index = 0;
            break;
        }
        UvramSet(dst + 0, 0xffff);
        UvramSet(dst + 1, 0xffff);
        if (dst != 0)
            nmi_subroutine_index = 3;
        overworld_screen_transition = (byte)overworld_screen_trans_dir_bits2;
    }

    private static int CheckForNewlyLoadedMapAreas_North(int dst)  // 82f2dd
    {
        if (sign16((ushort)(map16_load_src_off - 0x80)))
            return dst;
        if (!OwBigArea.SmallY(KOverworldMapIsSmall((byte)overworld_screen_index) != 0)) {   // port: per axis in an area of any size
            UvramSet(dst++, 0x80);
            dst = BufferAndBuildMap16Stripes_Y(dst);
        }
        map16_load_src_off -= 0x80;
        map16_load_var2 = (ushort)((map16_load_var2 - 1) & 0x1f);
        return dst;
    }

    private static int CheckForNewlyLoadedMapAreas_South(int dst)  // 82f311
    {
        if (map16_load_src_off >= 0x1800)
            return dst;
        if (!OwBigArea.SmallY(KOverworldMapIsSmall((byte)overworld_screen_index) != 0)) {   // port: per axis in an area of any size
            UvramSet(dst++, 0x80);
            dst = BufferAndBuildMap16Stripes_Y(dst);
        }
        map16_load_src_off += 0x80;
        map16_load_var2 = (ushort)((map16_load_var2 + 1) & 0x1f);
        return dst;
    }

    private static int CheckForNewlyLoadedMapAreas_West(int dst)  // 82f345
    {
        ushort pos = map16_load_src_off;
        while (pos >= 0x80)
            pos -= 0x80;
        if (pos == 0)
            return dst;
        if (!OwBigArea.SmallX(KOverworldMapIsSmall((byte)overworld_screen_index) != 0)) {   // port: per axis in an area of any size
            UvramSet(dst++, 0x8040);
            dst = BufferAndBuildMap16Stripes_X(dst);
        }
        map16_load_src_off -= 2;
        map16_load_dst_off = (ushort)((map16_load_dst_off - 1) & 0x1f);
        return dst;
    }

    private static int CheckForNewlyLoadedMapAreas_East(int dst)  // 82f37f
    {
        ushort pos = map16_load_src_off;
        while (pos >= 0x80)
            pos -= 0x80;
        if (pos >= 0x60)
            return dst;
        if (!OwBigArea.SmallX(KOverworldMapIsSmall((byte)overworld_screen_index) != 0)) {   // port: per axis in an area of any size
            UvramSet(dst++, 0x8040);
            dst = BufferAndBuildMap16Stripes_X(dst);
        }
        map16_load_src_off += 2;
        map16_load_dst_off = (ushort)((map16_load_dst_off + 1) & 0x1f);
        return dst;
    }

    private static int BufferAndBuildMap16Stripes_X(int dst)  // 82f3b9
    {
        ushort pos = (ushort)(map16_load_src_off - kOverworld_DrawStrip_Tab[(overworld_screen_trans_dir_bits2 >> 1) & 1]);
        int d = map16_load_var2;
        int tmp = 0;  // uint16 *tmp = dung_replacement_tile_state
        if (OwBigArea.WrapY)
        {
            // port: an area one cell high of a mod's world: the column's 32 tiles wrap on its rows, as the VRAM does. The
            // column is the game's (pos read as it reads it: a column past 63 is the next row's, as when a transition
            // from the right puts map16_load_src_off at column 64), the rows wrap on 32.
            int rs = pos >> 7, c = (pos & 0x7f) >> 1;
            for (int i = 0; i < 32; i++) {
                Set_dung_replacement_tile_state(tmp + d, Get_dung_bg2(((rs + i) & 31) * 64 + c));
                d = (d + 1) & 0x1f;
            }
        }
        else
        for (int i = 0; i < 32; i++) {
            Set_dung_replacement_tile_state(tmp + d, (ushort)((pos >= 0x2000) ? 0 : Get_dung_bg2(pos >> 1)));
            d = (d + 1) & 0x1f; pos += 128;
        }
        ushort r0 = 0, of = map16_load_dst_off;
        if (of >= 0x10) {
            of &= 0xf; r0 = 0x400;
        }
        r0 += (ushort)(of * 2);
        for (int i = 0; i < 2; i++, r0 += 0x800) {
            UvramSet(dst + 0, r0);
            UvramSet(dst + 33, (ushort)(r0 + 1));
            dst++;
            for (int j = 0; j < 16; j++) {
                int k = Get_dung_replacement_tile_state(tmp++);
                int s = k * 4;
                UvramSet(dst + 0, GetAssetU16(kMap16ToMap8_idx, s + 0));
                UvramSet(dst + 33, GetAssetU16(kMap16ToMap8_idx, s + 1));
                UvramSet(dst + 1, GetAssetU16(kMap16ToMap8_idx, s + 2));
                UvramSet(dst + 34, GetAssetU16(kMap16ToMap8_idx, s + 3));
                dst += 2;
            }
            dst += 33;
        }
        return dst;
    }

    private static int BufferAndBuildMap16Stripes_Y(int dst)  // 82f482
    {
        ushort pos = (ushort)(map16_load_src_off - kOverworld_DrawStrip_Tab[1 + ((overworld_screen_trans_dir_bits2 >> 2) & 1)]);
        int d = map16_load_dst_off;
        int tmp = 0;  // uint16 *tmp = dung_replacement_tile_state
        if (OwBigArea.WrapX)
        {
            // port: an area one cell wide of a mod's world: the row's 32 tiles wrap on its columns, as the VRAM does
            int r = OwBigArea.SrcRow(map16_load_src_off) + ((overworld_screen_trans_dir_bits2 >> 2 & 1) != 0 ? 24 : -8);
            int c0 = OwBigArea.SrcCol(map16_load_src_off) - 8;
            for (int i = 0; i < 32; i++) {
                Set_dung_replacement_tile_state(tmp + d, (ushort)((uint)r < 64 ? Get_dung_bg2(r * 64 + ((c0 + i) & 31)) : 0));
                d = (d + 1) & 0x1f;
            }
        }
        else
        for (int i = 0; i < 32; i++) {
            Set_dung_replacement_tile_state(tmp + d, (ushort)((pos >= 0x2000) ? 0 : Get_dung_bg2(pos >> 1)));
            pos += 2;
            d = (d + 1) & 0x1f;
        }
        ushort r0 = 0, of = map16_load_var2;
        if (of >= 0x10) {
            of &= 0xf; r0 = 0x800;
        }
        r0 += (ushort)(of * 64);
        for (int i = 0; i < 2; i++, r0 += 0x400) {
            UvramSet(dst++, r0);
            for (int j = 0; j < 16; j++) {
                int k = Get_dung_replacement_tile_state(tmp++);
                int s = k * 4;
                UvramSet(dst + 0, GetAssetU16(kMap16ToMap8_idx, s + 0));
                UvramSet(dst + 32, GetAssetU16(kMap16ToMap8_idx, s + 2));
                UvramSet(dst + 1, GetAssetU16(kMap16ToMap8_idx, s + 1));
                UvramSet(dst + 33, GetAssetU16(kMap16ToMap8_idx, s + 3));
                dst += 2;
            }
            dst += 32;
        }
        return dst;
    }

    // ========== Rain overlay ==========
    public static void OverworldOverlay_HandleRain()
    {
        ReadOnlySpan<byte> kX = [1, 0, 1, 0];
        ReadOnlySpan<byte> kY = [0, 17, 0, 17];
        byte bright = GameHost.World.FlashesOff ? (byte)0x72 : (byte)0x32;   // port
        if (ParallelWorlds.On ? !ParallelWorlds.Rains()
            : (byte)overworld_screen_index != 0x70 && !GameHost.StoryAnswer(GameHost.kStoryRain, GameHost.Story.WorldStep() < 2) || (Get_save_ow_event_info(0x70) & 0x20) != 0)
            return;
        if (frame_counter == 3 || frame_counter == 88)
            CGADSUB_copy = bright;
        else if (frame_counter == 5 || frame_counter == 44 || frame_counter == 90)
            CGADSUB_copy = 0x72;
        else if (frame_counter == 36)
        {
            sound_effect_1 = 54;
            CGADSUB_copy = bright;
        }
        if ((frame_counter & (ParallelWorlds.On && (overworld_screen_index & 0x40) != 0 ? 7 : 3)) != 0) return;   // (07:FC53)
        int i = (move_overlay_ctr + 1) & 3;
        move_overlay_ctr = (byte)i;
        BG1HOFS_copy2 += (ushort)(kX[i] << 8);
        BG1VOFS_copy2 += (ushort)(kY[i] << 8);
    }

    // ========== Entry / Exit ==========
    public static void LoadOverworldFromDungeon()
    {
        player_is_indoors = 0;
        hdr_dungeon_dark_with_lantern = 0;
        BitConverter.TryWriteBytes(g_ram.AsSpan(0xC017), (ushort)0); // WORD(overworld_fixed_color_plusminus)
        if (GameFaults.Corrected(GameFaults.LedgeJumpKept)) about_to_jump_off_ledge = 0;
        cur_palace_index_x2 = 0xff;
        num_memorized_tiles = 0;

        if (GameHost.World.ModWorld?.TakePendingExit() is int warpExit)
        {
            LoadOverworldFromExit(warpExit);   // port: a mod's warp arrives where that exit puts Link,
            ow_entrance_value = 0;             // with no door to open there
            big_rock_starting_address = 0;
            if (GameHost.InModWorld != null)  // a mod's world is laid out like the Light World
                overworld_area_index = overworld_screen_index = (ushort)(overworld_screen_index & 0x3f);
        }
        else if (!RoomStore.IsGameRoom(dungeon_room_index) && GameHost.Doors.ExitOf(dungeon_room_index) is int roomExit)
        {
            LoadOverworldFromExit(roomExit);   // port: a mod's room leading out where its mod chose
        }
        else if (RoomStore.Here != 0x104 && RoomStore.Here < 0x180 && RoomStore.Here >= 0x100
                 || !RoomStore.IsGameRoom(RoomStore.Here))   // port: a mod's room: the door Link came in by
        {
            LoadCachedEntranceProperties();
        }
        else
        {
            int k = 79;
            do k--; while (k >= 0 && GetAssetU16(kExitDataRooms_idx, k) != RoomStore.Here);
            if (k >= 0)
                LoadOverworldFromExit(k);
            else
                LoadCachedEntranceProperties();   // port: a mod's way out of a room of the game that has none
        }
        Overworld_LoadNewScreenProperties();
    }

    // The table part of LoadOverworldFromDungeon: Link and the camera as exit k of kExitData puts them.
    private static void LoadOverworldFromExit(int k)
    {
        BG1VOFS_copy2 = BG2VOFS_copy2 = BG1VOFS_copy = BG2VOFS_copy = GetAssetU16(kExitData_ScrollY_idx, k);
        BG1HOFS_copy2 = BG2HOFS_copy2 = BG1HOFS_copy = BG2HOFS_copy = GetAssetU16(kExitData_ScrollX_idx, k);
        link_y_coord = GetAssetU16(kExitData_YCoord_idx, k);
        link_x_coord = GetAssetU16(kExitData_XCoord_idx, k);
        map16_load_src_off = GetAssetU16(kExitData_Map16LoadSrcOff_idx, k);
        map16_load_var2 = (ushort)(((map16_load_src_off - 0x400) & 0xf80) >> 7);
        map16_load_dst_off = (ushort)(((map16_load_src_off - 0x10) & 0x3e) >> 1);
        camera_y_coord_scroll_low = GetAssetU16(kExitData_CameraYScroll_idx, k);
        camera_y_coord_scroll_hi = (ushort)(camera_y_coord_scroll_low - 2);
        camera_x_coord_scroll_low = GetAssetU16(kExitData_CameraXScroll_idx, k);
        camera_x_coord_scroll_hi = (ushort)(camera_x_coord_scroll_low - 2);
        BitConverter.TryWriteBytes(g_ram.AsSpan(0x2F), (ushort)2); // WORD(link_direction_facing)
        ow_entrance_value = GetAssetU16(kExitData_NormalDoor_idx, k);
        big_rock_starting_address = GetAssetU16(kExitData_FancyDoor_idx, k);
        // C: kExitData_ScreenIndex is uint8*, kExitData_Unk1/Unk3 are int8*
        overworld_area_index = overworld_screen_index = GetAssetU8(kExitData_ScreenIndex_idx, k);
        overworld_unk1 = (ushort)(sbyte)GetAssetU8(kExitData_Unk1_idx, k);
        overworld_unk3 = (ushort)(sbyte)GetAssetU8(kExitData_Unk3_idx, k);
        overworld_unk1_neg = (ushort)(-(short)overworld_unk1);
        overworld_unk3_neg = (ushort)(-(short)overworld_unk3);
    }

    public static void Overworld_LoadNewScreenProperties()
    {
        tilemap_location_calc_mask = unchecked((ushort)~7);
        Overworld_LoadGFXAndScreenSize();
        g_ram[0x716] = VersionTables.Byte("kOwNewScreen_BottomBound", 0xe4); // BYTE(overworld_right_bottom_bound_for_scroll)
        overworld_area_is_big &= 0xff;
        Overworld_SetCameraBoundaries(overworld_area_is_big != 0 ? 1 : 0, overworld_screen_index & 0x3f);
        link_quadrant_x = 0;
        link_quadrant_y = 2;
        quadrant_fullsize_x = 2;
        quadrant_fullsize_y = 2;
        player_oam_x_offset = player_oam_y_offset = 0x80;
        link_direction_mask_a = link_direction_mask_b = 0xf;
        g_ram[0x24] = 0xff; // BYTE(link_z_coord)
        link_actual_vel_z = 0xff;
    }

    public static void LoadCachedEntranceProperties()
    {
        overworld_area_index = overworld_area_index_exit;
        g_ram[0x1C] = g_ram[0xC142]; g_ram[0x1D] = g_ram[0xC143]; // WORD(TM_copy) = WORD(TM_copy_exit)
        BG2VOFS_copy2 = BG2VOFS_copy = BG1VOFS_copy2 = BG1VOFS_copy = BG2VOFS_copy2_exit;
        BG2HOFS_copy2 = BG2HOFS_copy = BG1HOFS_copy2 = BG1HOFS_copy = BG2HOFS_copy2_exit;
        link_x_coord = link_x_coord_exit;
        link_y_coord = link_y_coord_exit;
        if (dungeon_room_index < (ParallelWorlds.Of123 ? 0x127 : 0x124))   // (02:E60D)
            link_y_coord -= (ushort)(ParallelWorlds.Of123 ? 8 : 0x10);
        BitConverter.TryWriteBytes(g_ram.AsSpan(0x2F), (ushort)2);
        if (ow_entrance_value == 0xffff)
        {
            link_y_coord += 0x20;
            BitConverter.TryWriteBytes(g_ram.AsSpan(0x2F), (ushort)0);
        }
        overworld_screen_index = overworld_screen_index_exit;
        map16_load_src_off = map16_load_src_off_exit;
        map16_load_var2 = (ushort)(((map16_load_src_off - 0x400) & 0xf80) >> 7);
        map16_load_dst_off = (ushort)(((map16_load_src_off - 0x10) & 0x3e) >> 1);
        camera_y_coord_scroll_low = camera_y_coord_scroll_low_exit;
        camera_y_coord_scroll_hi = (ushort)(camera_y_coord_scroll_low - 2);
        camera_x_coord_scroll_low = camera_x_coord_scroll_low_exit;
        camera_x_coord_scroll_hi = (ushort)(camera_x_coord_scroll_low - 2);
        // Copy scroll vars
        BitConverter.TryWriteBytes(g_ram.AsSpan(0x600), OW0_exit_ystart);
        BitConverter.TryWriteBytes(g_ram.AsSpan(0x602), OW0_exit_yend);
        BitConverter.TryWriteBytes(g_ram.AsSpan(0x604), OW0_exit_xstart);
        BitConverter.TryWriteBytes(g_ram.AsSpan(0x606), OW0_exit_xend);
        up_down_scroll_target = up_down_scroll_target_exit;
        up_down_scroll_target_end = up_down_scroll_target_end_exit;
        left_right_scroll_target = left_right_scroll_target_exit;
        left_right_scroll_target_end = left_right_scroll_target_end_exit;
        overworld_unk1 = overworld_unk1_exit;
        overworld_unk1_neg = overworld_unk1_neg_exit;
        overworld_unk3 = overworld_unk3_exit;
        overworld_unk3_neg = overworld_unk3_neg_exit;
        byte_7E0AA0 = byte_7EC164;
        main_tile_theme_index = main_tile_theme_index_exit;
        aux_tile_theme_index = aux_tile_theme_index_exit;
        sprite_graphics_index = sprite_graphics_index_exit;
    }

    public static void Overworld_EnterSpecialArea()
    {
        OwWalls.GiveBack();   // port: the camera to come back to is the game's own
        num_memorized_tiles = 0;
        overworld_area_index_spexit = overworld_area_index;
        TM_copy_spexit = g_ram[0x1C]; // BYTE(TM_copy)
        g_ram[0xC103] = g_ram[0x1D]; // high byte
        BG2VOFS_copy2_spexit = BG2VOFS_copy2;
        BG2HOFS_copy2_spexit = BG2HOFS_copy2;
        link_x_coord_spexit = link_x_coord;
        link_y_coord_spexit = link_y_coord;
        camera_y_coord_scroll_low_spexit = camera_y_coord_scroll_low;
        camera_x_coord_scroll_low_spexit = camera_x_coord_scroll_low;
        overworld_screen_index_spexit = overworld_screen_index;
        map16_load_src_off_spexit = map16_load_src_off;
        room_scroll_vars0_ystart_spexit = OW0_ystart;
        room_scroll_vars0_yend_spexit = OW0_yend;
        room_scroll_vars0_xstart_spexit = OW0_xstart;
        room_scroll_vars0_xend_spexit = OW0_xend;
        up_down_scroll_target_spexit = up_down_scroll_target;
        up_down_scroll_target_end_spexit = up_down_scroll_target_end;
        left_right_scroll_target_spexit = left_right_scroll_target;
        left_right_scroll_target_end_spexit = left_right_scroll_target_end;
        overworld_unk1_spexit = overworld_unk1;
        overworld_unk1_neg_spexit = overworld_unk1_neg;
        overworld_unk3_spexit = overworld_unk3;
        overworld_unk3_neg_spexit = overworld_unk3_neg;
        byte_7EC124 = byte_7E0AA0;
        main_tile_theme_index_spexit = main_tile_theme_index;
        aux_tile_theme_index_spexit = aux_tile_theme_index;
        sprite_graphics_index_spexit = sprite_graphics_index;
        LoadOverworldFromDungeon();
        if (dungeon_room_index == 0x1010)
            dungeon_room_index = 0x182;

        byte roombak = (byte)dungeon_room_index;
        int i = (byte)((byte)dungeon_room_index - 0x80);
        g_ram[0xA0] = (byte)i; // BYTE(dungeon_room_index) -= 0x80
        link_direction_facing = GetAssetU8(kSpExit_Dir_idx, i);
        incremental_counter_for_vram = 0;
        sprite_graphics_index = GetAssetU8(kSpExit_SprGfx_idx, i);
        aux_tile_theme_index = GetAssetU8(kSpExit_AuxGfx_idx, i);
        Overworld_LoadPalettes(GetAssetU8(kSpExit_PalBg_idx, i), GetAssetU8(kSpExit_PalSpr_idx, i));

        int j = (byte)dungeon_room_index & 0x3f;
        overworld_offset_base_y = GetAssetU16(kSpExit_Top_idx, j);
        overworld_offset_base_x = (ushort)(GetAssetU16(kSpExit_LeftEdgeOfMap_idx, j) >> 3);
        overworld_offset_mask_y = 0x3f0;
        overworld_offset_mask_x = (ushort)(0x3f0 >> 3);

        int k = (byte)dungeon_room_index & 0x7f;
        OW0_ystart = GetAssetU16(kSpExit_Top_idx, k);
        OW0_yend = GetAssetU16(kSpExit_Bottom_idx, k);
        OW0_xstart = GetAssetU16(kSpExit_Left_idx, k);
        OW0_xend = GetAssetU16(kSpExit_Right_idx, k);
        up_down_scroll_target = GetAssetU16(kSpExit_Tab4_idx, k);
        up_down_scroll_target_end = (ushort)GetAssetI16(kSpExit_Tab5_idx, k);
        left_right_scroll_target = (ushort)GetAssetI16(kSpExit_Tab6_idx, k);
        left_right_scroll_target_end = GetAssetU16(kSpExit_Tab7_idx, k);

        g_ram[0xA0] = roombak; // BYTE(dungeon_room_index) = roombak
        Palette_SpecialOw();
    }

    public static void LoadOverworldFromSpecialOverworld()
    {
        num_memorized_tiles = 0;
        overworld_area_index = overworld_area_index_spexit;
        g_ram[0x1C] = TM_copy_spexit; // WORD(TM_copy) = WORD(TM_copy_spexit)
        g_ram[0x1D] = g_ram[0xC103];
        BG2VOFS_copy2 = BG2VOFS_copy = BG1VOFS_copy2 = BG1VOFS_copy = BG2VOFS_copy2_spexit;
        BG2HOFS_copy2 = BG2HOFS_copy = BG1HOFS_copy2 = BG1HOFS_copy = BG2HOFS_copy2_spexit;
        link_x_coord = link_x_coord_spexit;
        link_y_coord = link_y_coord_spexit;
        overworld_screen_index = overworld_screen_index_spexit;
        map16_load_src_off = map16_load_src_off_spexit;
        map16_load_var2 = (ushort)(((map16_load_src_off - 0x400) & 0xf80) >> 7);
        map16_load_dst_off = (ushort)(((map16_load_src_off - 0x10) & 0x3e) >> 1);
        camera_y_coord_scroll_low = camera_y_coord_scroll_low_spexit;
        camera_y_coord_scroll_hi = (ushort)(camera_y_coord_scroll_low - 2);
        camera_x_coord_scroll_low = camera_x_coord_scroll_low_spexit;
        camera_x_coord_scroll_hi = (ushort)(camera_x_coord_scroll_low - 2);
        OW0_ystart = room_scroll_vars0_ystart_spexit;
        OW0_yend = room_scroll_vars0_yend_spexit;
        OW0_xstart = room_scroll_vars0_xstart_spexit;
        OW0_xend = room_scroll_vars0_xend_spexit;
        up_down_scroll_target = up_down_scroll_target_spexit;
        up_down_scroll_target_end = up_down_scroll_target_end_spexit;
        left_right_scroll_target = left_right_scroll_target_spexit;
        left_right_scroll_target_end = left_right_scroll_target_end_spexit;
        overworld_unk1 = overworld_unk1_spexit;
        overworld_unk1_neg = overworld_unk1_neg_spexit;
        overworld_unk3 = overworld_unk3_spexit;
        overworld_unk3_neg = overworld_unk3_neg_spexit;
        byte_7E0AA0 = byte_7EC124;
        main_tile_theme_index = main_tile_theme_index_spexit;
        aux_tile_theme_index = aux_tile_theme_index_spexit;
        sprite_graphics_index = sprite_graphics_index_spexit;
        byte sc = (byte)overworld_screen_index;
        Overworld_LoadPalettes(KOverworldBgPalettes(sc), Get_overworld_sprite_palettes(sc));
        Palette_SpecialOw();
        link_quadrant_x = 0;
        link_quadrant_y = 2;
        quadrant_fullsize_x = 2;
        quadrant_fullsize_y = 2;
        player_oam_x_offset = player_oam_y_offset = 0x80;
        link_direction_mask_a = link_direction_mask_b = 0xf;
        g_ram[0x24] = 0xff; // BYTE(link_z_coord)
        link_actual_vel_z = 0xff;
        Player.Link_ResetSwimmingState();
        Overworld_LoadGFXAndScreenSize();
        g_ram[0x716] = 228; // BYTE(overworld_right_bottom_bound_for_scroll) = 228
        overworld_area_is_big &= 0xff;
    }

    // ========== Flute / Bird Travel ==========
    public static void FluteMenu_LoadTransport()
    {
        num_memorized_tiles = 0;
        int k = Get_birdtravel_var1(0);
        // WORD(birdtravel_var1[0]) <<= 1
        ushort val = (ushort)(BitConverter.ToUInt16(g_ram, birdtravel_var1_offset) << 1);
        BitConverter.TryWriteBytes(g_ram.AsSpan(birdtravel_var1_offset), val);
        Overworld_LoadBirdTravelPos(k);
    }

    public static void Overworld_LoadBirdTravelPos(int k)
    {
        GameHost.World.ModWorld?.Leave();   // port: the bird flies over the game's own overworld
        BG1VOFS_copy2 = BG2VOFS_copy2 = BG1VOFS_copy = BG2VOFS_copy = BirdPlaces.Get(kBirdTravel_ScrollY_idx, k);
        BG1HOFS_copy2 = BG2HOFS_copy2 = BG1HOFS_copy = BG2HOFS_copy = BirdPlaces.Get(kBirdTravel_ScrollX_idx, k);
        link_y_coord = BirdPlaces.Get(kBirdTravel_LinkYCoord_idx, k);
        link_x_coord = BirdPlaces.Get(kBirdTravel_LinkXCoord_idx, k);
        overworld_unk1 = (ushort)GetAssetI8(kBirdTravel_Unk1_idx, k);
        overworld_unk3 = (ushort)GetAssetI8(kBirdTravel_Unk3_idx, k);
        overworld_unk1_neg = (ushort)(-(short)overworld_unk1);
        overworld_unk3_neg = (ushort)(-(short)overworld_unk3);
        overworld_area_index = overworld_screen_index = BirdPlaces.Get(kBirdTravel_ScreenIndex_idx, k);
        map16_load_src_off = BirdPlaces.Get(kBirdTravel_Map16LoadSrcOff_idx, k);
        map16_load_var2 = (ushort)(((map16_load_src_off - 0x400) & 0xf80) >> 7);
        map16_load_dst_off = (ushort)(((map16_load_src_off - 0x10) & 0x3e) >> 1);
        camera_y_coord_scroll_low = BirdPlaces.Get(kBirdTravel_CameraYScroll_idx, k);
        camera_y_coord_scroll_hi = (ushort)(camera_y_coord_scroll_low - 2);
        camera_x_coord_scroll_low = BirdPlaces.Get(kBirdTravel_CameraXScroll_idx, k);
        camera_x_coord_scroll_hi = (ushort)(camera_x_coord_scroll_low - 2);
        ow_entrance_value = 0;
        big_rock_starting_address = 0;
        Overworld_LoadNewScreenProperties();
        Sprite.Sprite_ResetAll();
        Sprite_ReloadAll_Overworld();
        is_standing_in_doorway = 0;
        Dungeon.Dungeon_ResetTorchBackgroundAndPlayerInner();
    }

    public static void FluteMenu_LoadSelectedScreenPalettes()
    {
        OverworldLoadScreensPaletteSet();
        byte sc = (byte)overworld_screen_index;
        Overworld_LoadPalettes(KOverworldBgPalettes(sc), Get_overworld_sprite_palettes(sc));
        Palette_SetOwBgColor();
        Overworld_LoadPalettesInner();
    }

    // ========== Whirlpool exit ==========
    public static void FindPartnerWhirlpoolExit()
    {
        GameHost.World.ModWorld?.Leave();   // port: whirlpools join the game's own lakes
        if (GameHost.World.WhirlpoolRow >= 0)
        {
            FollowOwnWhirlpool(GameHost.World.WhirlpoolRow);   // port: Game.World.Map.TakeWhirlpool
            return;
        }
        byte[] wpData = GetAssetPtr(kWhirlpoolAreas_idx);
        int wpOff = GetAssetOffset(kWhirlpoolAreas_idx);
        int wpSize = (int)(GetAssetSize(kWhirlpoolAreas_idx) / 2);
        int j = Util.FindInWordArray(wpData, wpOff, overworld_screen_index, wpSize);
        if (j >= 0)
        {
            num_memorized_tiles = 0;
            Overworld_LoadBirdTravelPos(j + 9);
        }
    }

    // port: a whirlpool leading anywhere (Game.World.Map.TakeWhirlpool), to the other world too: what the mirror and the
    // flute change on the way (the world, its songs and its graphics).
    private static void FollowOwnWhirlpool(int row)
    {
        byte world = (byte)(GetAssetU16(kBirdTravel_ScreenIndex_idx, row) & 0x40);
        bool crosses = world != savegame_is_darkworld;
        savegame_is_darkworld = world;
        num_memorized_tiles = 0;
        Overworld_LoadBirdTravelPos(row);
        byte t = (byte)((byte)overworld_screen_index & 0xbf);
        LoadGfx.DecompressAnimatedOverworldTiles((byte)(t is 3 or 5 or 7 ? 0x58 : 0x5a));
        if (!crosses)
            return;
        Overworld_SetSongList();
        LoadGfx.InitializeTilesets();
        Player.HandleFollowersAfterMirroring();
    }

    // port: its end: Link may be on a bank as well as in the water (the game's own whirlpools always lead from water to
    // water): the state he comes out of the mirror in makes him stand or swim as the ground under him says.
    private static void SettleAfterOwnWhirlpool()
    {
        Player.Link_ItemReset_FromOverworldThings();
        last_light_vs_dark_world = (byte)(overworld_screen_index & 0x40);   // (his own choice: never sent back)
        link_player_handler_state = kPlayerState_Mirror;
        GameHost.World.OnWhirlpoolOver();
    }

    // ========== Secrets ==========
    public static ushort Overworld_RevealSecret(ushort pos)
    {
        g_ram[0xB9C] = 0; // BYTE(dung_secrets_unk1)

        if (overworld_screen_index >= 0x80)
        {
            AdjustSecretForPowder();
            return 0;
        }

        byte data;
        if (GameHost.InModWorld is { } mw)
        {
            // port: a mod's world has no game secrets; the mod's own, by the area's tile
            var (tx, ty) = OwBigArea.AreaTile(pos);
            int code = mw.SecretAt(mw.AreaHead(overworld_area_index & 0x3f), tx, ty);
            if (code < 0)
            {
                AdjustSecretForPowder();
                return 0;
            }
            data = (byte)code;
        }
        else
        {
        // Look up secret data using kOverworldSecrets + kOverworldSecrets_Offs assets
        byte[] secretsData = GetAssetPtr(kOverworldSecrets_idx);
        int secretsBase = GetAssetOffset(kOverworldSecrets_idx);
        ushort secretsOffs = GetAssetU16(kOverworldSecrets_Offs_idx, overworld_screen_index);
        int ptr = secretsBase + secretsOffs;

        for (; ; )
        {
            ushort x = BitConverter.ToUInt16(secretsData, ptr);
            if (x == 0xffff)
            {
                AdjustSecretForPowder();
                return 0;
            }
            if ((ushort)(x & 0x7fff) == pos)
                break;
            ptr += 3;
        }
        data = secretsData[ptr + 2];
        }
        if (data != 0 && data < 0x80)
            g_ram[0xB9C] |= data; // BYTE(dung_secrets_unk1) |= data
        if (data < 0x80)
        {
            AdjustSecretForPowder();
            return 0; // carry set
        }

        g_ram[0xB9C] = 0xff; // BYTE(dung_secrets_unk1) = 0xff
        if (data != 0x84 && (Get_save_ow_event_info((byte)overworld_screen_index) & 2) == 0)
        {
            if (overworld_screen_index == (ParallelWorlds.On ? 0x61 : 0x5b) && follower_indicator != 13)   // (1B:C90D)
            {
                AdjustSecretForPowder();
                return 0;
            }
            sound_effect_2 = 0x1b;
        }
        else if (data == 0x82 && (enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0)
        {
            sound_effect_2 = 0x1b;
        }
        AdjustSecretForPowder();
        return kTileBelow[(data & 0xf) >> 1];
    }

    public static void AdjustSecretForPowder()
    {
        if ((link_item_in_hand & 0x40) != 0)
            dung_secrets_unk1 = 4;
    }

    // ========== Palette animation ==========
    public static void Palette_AnimGetMasterSword()
    {
        if (subsubmodule_index == 0)
        {
            Palette_AnimGetMasterSword2();
        }
        else
        {
            PaletteFilter_BlindingWhite();
            if ((ushort)darkening_or_lightening_screen == 0xff)
            {
                for (int i = 0; i < 8; i++)
                {
                    Set_main_palette_buffer(0x58 + i, 0);
                    Set_aux_palette_buffer(0x58 + i, 0);
                }
                palette_filter_countdown = 0;
                darkening_or_lightening_screen = 0;
                submodule_index = 0;
            }
            else
            {
                Palette_AnimGetMasterSword3();
            }
        }
    }

    public static void Palette_AnimGetMasterSword2()
    {
        for (int i = 0; i < 256; i++)
        {
            Set_mapbak_palette(i, Get_aux_palette_buffer(i));
            Set_aux_palette_buffer(i, 0x7fff);
        }
        Set_main_palette_buffer(32, Get_main_palette_buffer(0));
        palette_filter_countdown = 0;
        darkening_or_lightening_screen = 2;
        subsubmodule_index++;
    }

    public static void Palette_AnimGetMasterSword3()
    {
        if (darkening_or_lightening_screen != 0 || palette_filter_countdown != 31)
            return;
        for (int i = 0; i < 256; i++)
            Set_aux_palette_buffer(i, Get_mapbak_palette(i));
        TS_copy = 0;
    }

    public static void Overworld_DwDeathMountainPaletteAnimation()
    {
        if (trigger_special_entrance != 0 || ParallelWorlds.On)   // (0E:F587: an RTL)
            return;
        byte sc = (byte)overworld_screen_index;
        if (sc != 0x43 && sc != 0x45 && sc != 0x47)
            return;
        byte fc = frame_counter;
        if (fc == 5 || fc == 44 || fc == 90)
        {
            for (int i = 1; i < 8; i++)
            {
                Set_main_palette_buffer(0x30 + i, Get_aux_palette_buffer(0x30 + i));
                Set_main_palette_buffer(0x38 + i, Get_aux_palette_buffer(0x38 + i));
                Set_main_palette_buffer(0x48 + i, Get_aux_palette_buffer(0x48 + i));
                Set_main_palette_buffer(0x70 + i, Get_aux_palette_buffer(0x70 + i));
                Set_main_palette_buffer(0x78 + i, Get_aux_palette_buffer(0x78 + i));
            }
        }
        else if (fc == 3 || fc == 36 || fc == 88)
        {
            if (fc == 36) sound_effect_1 = 54;
            for (int i = 1; i < 8 && !GameHost.World.FlashesOff; i++)   // port: the thunder without its light
            {
                Set_main_palette_buffer(0x30 + i, kDwPaletteAnim[i - 1 + 0]);
                Set_main_palette_buffer(0x38 + i, kDwPaletteAnim[i - 1 + 7]);
                Set_main_palette_buffer(0x48 + i, kDwPaletteAnim[i - 1 + 14]);
                Set_main_palette_buffer(0x70 + i, kDwPaletteAnim[i - 1 + 21]);
                Set_main_palette_buffer(0x78 + i, kDwPaletteAnim[i - 1 + 28]);
            }
        }
        flag_update_cgram_in_nmi++;
        int yy = 32;
        if (sc == 0x43 || sc == 0x45)
        {
            if ((Get_save_ow_event_info(0x43) & 0x20) != 0) return;
            yy = (frame_counter & 0xc) * 2;
        }
        for (int i = 0; i < 8 && !GameHost.World.FlashesOff; i++)   // port
            Set_main_palette_buffer(0x68 + i, kDwPaletteAnim2[yy + i]);
    }

    // ========== Event overlay ==========
    /// <summary>
    /// port: the game data's own tiles after an area's event (the GD Editor's, from its database): an area here draws
    /// these (x, y, map16 tile; 64 tiles to a row from its top left) instead of the game's; null (no database): the game's.
    /// </summary>
    public static System.Collections.Generic.Dictionary<int, int[][]> EventOverlays;

    public static void Overworld_LoadEventOverlay()
    {
        int si = overworld_screen_index;
        if (EventOverlays != null && EventOverlays.TryGetValue(si, out var own))
        {
            foreach (var p in own) Set_dung_bg2(XY(p[0], p[1]), (ushort)p[2]);   // port: the game data's own (EventOverlays)
            return;
        }
        if (ParallelWorlds.On && si != 0x70)
            return;   // (0E:F664: its table has nothing for any other area)
        switch (si)
        {
            case 0: case 1: case 2:
                Set_dung_bg2(XY(11, 16), 0xe32); Set_dung_bg2(XY(12, 16), 0xe32);
                Set_dung_bg2(XY(13, 16), 0xe32); Set_dung_bg2(XY(14, 16), 0xe32);
                Set_dung_bg2(XY(11, 17), 0xe32); Set_dung_bg2(XY(14, 17), 0xe32);
                Set_dung_bg2(XY(12, 17), 0xe33); Set_dung_bg2(XY(13, 17), 0xe34);
                Set_dung_bg2(XY(11, 18), 0xe35); Set_dung_bg2(XY(12, 18), 0xe36);
                Set_dung_bg2(XY(13, 18), 0xe37); Set_dung_bg2(XY(14, 18), 0xe38);
                Set_dung_bg2(XY(11, 19), 0xe39); Set_dung_bg2(XY(12, 19), 0xe3a);
                Set_dung_bg2(XY(13, 19), 0xe3b); Set_dung_bg2(XY(14, 19), 0xe3c);
                Set_dung_bg2(XY(12, 20), 0xe3d); Set_dung_bg2(XY(13, 20), 0xe3e);
                break;
            case 3: case 4: case 5: case 6: case 7:
                Set_dung_bg2(XY(16, 14), 0x212);
                break;
            case 8: case 9: case 10: case 11: case 12: case 13: case 14: case 15: case 16: case 17: case 18: case 19:
                Overworld_LoadEventOverlay_Stump(XY(3, 10));
                break;
            case 20:
                Set_dung_bg2(XY(25, 10), 0xdd1); Set_dung_bg2(XY(26, 10), 0xdd2);
                Set_dung_bg2(XY(25, 11), 0xdd7); Set_dung_bg2(XY(26, 11), 0xdd8);
                Set_dung_bg2(XY(25, 12), 0xdd9); Set_dung_bg2(XY(26, 12), 0xdda);
                break;
            case 21: case 22: case 23: case 24: case 25: case 32: case 33:
                Set_dung_bg2(XY(31, 24), 0xe21); Set_dung_bg2(XY(33, 24), 0xe21);
                Set_dung_bg2(XY(32, 24), 0xe22); Set_dung_bg2(XY(31, 25), 0xe23);
                Set_dung_bg2(XY(32, 25), 0xe24); Set_dung_bg2(XY(33, 25), 0xe25);
                break;
            case 26: case 27: case 28: case 35: case 36:
                Set_dung_bg2(XY(30, 39), 0xdc1); Set_dung_bg2(XY(31, 39), 0xdc2);
                Set_dung_bg2(XY(30, 40), 0xdbe); Set_dung_bg2(XY(31, 40), 0xdbf);
                Set_dung_bg2(XY(32, 39), 0xdc2); Set_dung_bg2(XY(33, 39), 0xdc3);
                Set_dung_bg2(XY(32, 40), 0xdbf); Set_dung_bg2(XY(33, 40), 0xdc0);
                break;
            case 29: case 30: case 31: case 34: case 37: case 38: case 39: case 40: case 41: case 42: case 43: case 107:
                Overworld_LoadEventOverlay_Stump(XY(24, 6));
                break;
            case 44: case 45: case 46: case 47: case 48: case 49: case 56: case 57:
                Overworld_LoadEventOverlay_Stump(XY(44, 6));
                break;
            case 50: case 51: case 52: case 53: case 54: case 55: case 119:
                Overworld_LoadEventOverlay_Stump(XY(6, 8));
                break;
            case 58:
                Overworld_LoadEventOverlay_Stump(XY(15, 20));
                break;
            case 59: case 123:
                Overworld_LoadEventOverlay_LostWoods();
                break;
            case 60: case 61: case 62: case 63: case 64: case 65: case 72: case 73:
                Set_dung_bg2(XY(8, 11), 0xe13); Set_dung_bg2(XY(11, 11), 0xe14);
                Set_dung_bg2(XY(8, 12), 0xe15); Set_dung_bg2(XY(9, 12), 0xe16);
                Set_dung_bg2(XY(10, 12), 0xe17); Set_dung_bg2(XY(11, 12), 0xe18);
                Set_dung_bg2(XY(9, 13), 0xe19); Set_dung_bg2(XY(10, 13), 0xe1a);
                Set_dung_bg2(XY(9, 16), 0xe06); Set_dung_bg2(XY(10, 16), 0xe06);
                Set_dung_bg2(XY(8, 14), 0xe07); Set_dung_bg2(XY(8, 15), 0xe07);
                Set_dung_bg2(XY(9, 14), 0xe08); Set_dung_bg2(XY(9, 15), 0xe08);
                Set_dung_bg2(XY(10, 14), 0xe09); Set_dung_bg2(XY(10, 15), 0xe09);
                Set_dung_bg2(XY(11, 14), 0xe0a); Set_dung_bg2(XY(11, 15), 0xe0a);
                break;
            case 66: case 67: case 68: case 75: case 76:
                Set_dung_bg2(XY(47, 8), 0xe96); Set_dung_bg2(XY(48, 8), 0xe97);
                Set_dung_bg2(XY(47, 9), 0xe9c); Set_dung_bg2(XY(47, 10), 0xe9c);
                Set_dung_bg2(XY(48, 9), 0xe9d); Set_dung_bg2(XY(48, 10), 0xe9d);
                Set_dung_bg2(XY(47, 11), 0xe9a); Set_dung_bg2(XY(48, 11), 0xe9b);
                break;
            case 69: case 70: case 77: case 78:
                Overworld_LoadEventOverlay_Stump(XY(52, 16));
                break;
            case 71:
                Set_dung_bg2(XY(15, 19), 0xe78); Set_dung_bg2(XY(16, 19), 0xe79);
                Set_dung_bg2(XY(17, 19), 0xe7a); Set_dung_bg2(XY(18, 19), 0xe7b);
                Set_dung_bg2(XY(15, 20), 0xe7c); Set_dung_bg2(XY(16, 20), 0xe7d);
                Set_dung_bg2(XY(17, 20), 0xe7e); Set_dung_bg2(XY(18, 20), 0xe7f);
                Set_dung_bg2(XY(15, 21), 0xe80); Set_dung_bg2(XY(16, 21), 0xe81);
                Set_dung_bg2(XY(17, 21), 0xe82); Set_dung_bg2(XY(18, 21), 0xe83);
                Set_dung_bg2(XY(15, 22), 0xe84); Set_dung_bg2(XY(16, 22), 0xe85);
                Set_dung_bg2(XY(17, 22), 0xe86); Set_dung_bg2(XY(18, 22), 0xe87);
                break;
            case 74: case 79: case 80: case 81: case 82: case 83: case 84: case 85:
            case 86: case 87: case 88: case 89: case 96: case 97:
                Set_dung_bg2(XY(31, 26), 0xe1b); Set_dung_bg2(XY(32, 26), 0xe1c);
                Set_dung_bg2(XY(31, 27), 0xe1d); Set_dung_bg2(XY(32, 27), 0xe1e);
                Set_dung_bg2(XY(31, 28), 0xe1f); Set_dung_bg2(XY(32, 28), 0xe20);
                break;
            case 90: case 91: case 92: case 99: case 100:
                if (GameHost.World.Inverted)
                    break;   // port: no hole on the inverted world's pyramid (Draw_PyramidOverlay)
                Set_dung_bg2(XY(30, 7), 0xe3f); Set_dung_bg2(XY(31, 7), 0xe40); Set_dung_bg2(XY(32, 7), 0xe41);
                Set_dung_bg2(XY(30, 8), 0xe42); Set_dung_bg2(XY(31, 8), 0xe43); Set_dung_bg2(XY(32, 8), 0xe44);
                Set_dung_bg2(XY(30, 9), 0xe45); Set_dung_bg2(XY(31, 9), 0xe46); Set_dung_bg2(XY(32, 9), 0xe47);
                break;
            case 93: case 94: case 95: case 102: case 103:
                Set_dung_bg2(XY(51, 3), 0xe31);
                Set_dung_bg2(XY(53, 4), 0xe2d); Set_dung_bg2(XY(53, 5), 0xe2e); Set_dung_bg2(XY(53, 6), 0xe2f);
                break;
            case 98:
                Overworld_LoadEventOverlay_Stump(XY(16, 26));
                break;
            case 101: case 104: case 105: case 106: case 108: case 109: case 110: case 111:
            case 112: case 113: case 120: case 121:
                Set_dung_bg2(XY(17, 10), 0xe64); Set_dung_bg2(XY(18, 10), 0xe65);
                Set_dung_bg2(XY(19, 10), 0xe66); Set_dung_bg2(XY(20, 10), 0xe67);
                Set_dung_bg2(XY(17, 11), 0xe68); Set_dung_bg2(XY(18, 11), 0xe69);
                Set_dung_bg2(XY(19, 11), 0xe6a); Set_dung_bg2(XY(20, 11), 0xe6b);
                Set_dung_bg2(XY(17, 12), 0xe6c); Set_dung_bg2(XY(18, 12), 0xe6d);
                Set_dung_bg2(XY(19, 12), 0xe6e); Set_dung_bg2(XY(20, 12), 0xe6f);
                Set_dung_bg2(XY(17, 13), 0xe70); Set_dung_bg2(XY(18, 13), 0xe71);
                Set_dung_bg2(XY(19, 13), 0xe72); Set_dung_bg2(XY(20, 13), 0xe73);
                Set_dung_bg2(XY(17, 14), 0xe74); Set_dung_bg2(XY(18, 14), 0xe75);
                Set_dung_bg2(XY(19, 14), 0xe76); Set_dung_bg2(XY(20, 14), 0xe77);
                break;
            default:
                break; // cases 114-118, 122, 124-127 are unhandled in C ref
        }
    }

    private static void Overworld_LoadEventOverlay_Stump(int x)
    {
        Set_dung_bg2(x + XY(0, 0), 0x918); Set_dung_bg2(x + XY(1, 0), 0x919);
        Set_dung_bg2(x + XY(0, 1), 0x91a); Set_dung_bg2(x + XY(1, 1), 0x91b);
    }

    private static void Overworld_LoadEventOverlay_LostWoods()
    {
        Set_dung_bg2(XY(22, 7), 0xddf); Set_dung_bg2(XY(18, 8), 0xddf);
        Set_dung_bg2(XY(16, 9), 0xddf); Set_dung_bg2(XY(15, 10), 0xddf);
        Set_dung_bg2(XY(14, 12), 0xddf); Set_dung_bg2(XY(26, 14), 0xddf);
        Set_dung_bg2(XY(23, 7), 0xde0); Set_dung_bg2(XY(17, 9), 0xde0);
        Set_dung_bg2(XY(24, 7), 0xde1); Set_dung_bg2(XY(28, 8), 0xde1);
        Set_dung_bg2(XY(29, 9), 0xde1); Set_dung_bg2(XY(21, 11), 0xde1);
        Set_dung_bg2(XY(29, 14), 0xde1);
        Set_dung_bg2(XY(19, 8), 0xde2); Set_dung_bg2(XY(20, 8), 0xde2);
        Set_dung_bg2(XY(21, 8), 0xde2); Set_dung_bg2(XY(25, 8), 0xde2);
        Set_dung_bg2(XY(26, 8), 0xde2); Set_dung_bg2(XY(27, 8), 0xde2);
        Set_dung_bg2(XY(22, 8), 0xde3); Set_dung_bg2(XY(18, 9), 0xde3);
        Set_dung_bg2(XY(16, 10), 0xde3); Set_dung_bg2(XY(15, 12), 0xde3);
        Set_dung_bg2(XY(23, 8), 0xde4); Set_dung_bg2(XY(19, 9), 0xde4);
        Set_dung_bg2(XY(20, 9), 0xde4); Set_dung_bg2(XY(24, 9), 0xde4);
        Set_dung_bg2(XY(27, 9), 0xde4); Set_dung_bg2(XY(17, 10), 0xde4);
        Set_dung_bg2(XY(18, 10), 0xde4); Set_dung_bg2(XY(19, 10), 0xde4);
        Set_dung_bg2(XY(28, 10), 0xde4); Set_dung_bg2(XY(16, 11), 0xde4);
        Set_dung_bg2(XY(17, 11), 0xde4); Set_dung_bg2(XY(18, 11), 0xde4);
        Set_dung_bg2(XY(19, 11), 0xde4); Set_dung_bg2(XY(16, 12), 0xde4);
        Set_dung_bg2(XY(17, 12), 0xde4); Set_dung_bg2(XY(15, 13), 0xde4);
        Set_dung_bg2(XY(16, 13), 0xde4); Set_dung_bg2(XY(15, 14), 0xde4);
        Set_dung_bg2(XY(16, 14), 0xde4); Set_dung_bg2(XY(19, 16), 0xde4);
        Set_dung_bg2(XY(19, 17), 0xde4); Set_dung_bg2(XY(20, 17), 0xde4);
        Set_dung_bg2(XY(19, 18), 0xde4);
        Set_dung_bg2(XY(24, 8), 0xde5); Set_dung_bg2(XY(28, 9), 0xde5);
        Set_dung_bg2(XY(20, 11), 0xde5); Set_dung_bg2(XY(21, 12), 0xde5);
        Set_dung_bg2(XY(21, 9), 0xde6); Set_dung_bg2(XY(25, 9), 0xde6);
        Set_dung_bg2(XY(20, 10), 0xde6); Set_dung_bg2(XY(28, 11), 0xde6);
        Set_dung_bg2(XY(21, 17), 0xde6); Set_dung_bg2(XY(20, 18), 0xde6);
        Set_dung_bg2(XY(22, 9), 0xde7); Set_dung_bg2(XY(24, 10), 0xde7);
        Set_dung_bg2(XY(15, 15), 0xde7); Set_dung_bg2(XY(16, 15), 0xde7);
        Set_dung_bg2(XY(19, 19), 0xde7); Set_dung_bg2(XY(28, 19), 0xde7);
        Set_dung_bg2(XY(23, 9), 0xde8); Set_dung_bg2(XY(26, 9), 0xde8);
        Set_dung_bg2(XY(27, 10), 0xde8); Set_dung_bg2(XY(17, 15), 0xde8);
        Set_dung_bg2(XY(18, 16), 0xde8);
        Set_dung_bg2(XY(23, 10), 0xde9); Set_dung_bg2(XY(26, 10), 0xde9);
        Set_dung_bg2(XY(14, 15), 0xde9); Set_dung_bg2(XY(17, 16), 0xde9);
        Set_dung_bg2(XY(26, 18), 0xde9); Set_dung_bg2(XY(27, 19), 0xde9);
        Set_dung_bg2(XY(29, 10), 0xdea); Set_dung_bg2(XY(28, 12), 0xdea);
        Set_dung_bg2(XY(28, 13), 0xdea); Set_dung_bg2(XY(29, 18), 0xdea);
        Set_dung_bg2(XY(15, 11), 0xdeb); Set_dung_bg2(XY(27, 11), 0xdeb);
        Set_dung_bg2(XY(27, 12), 0xdeb); Set_dung_bg2(XY(14, 13), 0xdeb);
        Set_dung_bg2(XY(27, 13), 0xdeb); Set_dung_bg2(XY(14, 14), 0xdeb);
        Set_dung_bg2(XY(18, 17), 0xdeb); Set_dung_bg2(XY(18, 18), 0xdeb);
        Set_dung_bg2(XY(18, 12), 0xdec); Set_dung_bg2(XY(17, 13), 0xdec);
        Set_dung_bg2(XY(19, 12), 0xded); Set_dung_bg2(XY(20, 12), 0xdee);
        Set_dung_bg2(XY(18, 13), 0xdef); Set_dung_bg2(XY(27, 15), 0xdef);
        Set_dung_bg2(XY(19, 13), 0xdf0); Set_dung_bg2(XY(19, 14), 0xdf0);
        Set_dung_bg2(XY(20, 14), 0xdf0); Set_dung_bg2(XY(21, 14), 0xdf0);
        Set_dung_bg2(XY(21, 15), 0xdf0); Set_dung_bg2(XY(27, 16), 0xdf0);
        Set_dung_bg2(XY(28, 16), 0xdf0);
        Set_dung_bg2(XY(20, 13), 0xdf1); Set_dung_bg2(XY(28, 15), 0xdf1);
        Set_dung_bg2(XY(21, 13), 0xdf2);
        Set_dung_bg2(XY(17, 14), 0xdf3); Set_dung_bg2(XY(18, 15), 0xdf3);
        Set_dung_bg2(XY(20, 16), 0xdf3);
        Set_dung_bg2(XY(18, 14), 0xdf4);
        Set_dung_bg2(XY(19, 15), 0xdf5); Set_dung_bg2(XY(20, 15), 0xdf6);
        Set_dung_bg2(XY(27, 17), 0xdf6);
        Set_dung_bg2(XY(26, 15), 0xdf7); Set_dung_bg2(XY(29, 15), 0xdf8);
        Set_dung_bg2(XY(21, 16), 0xdf9); Set_dung_bg2(XY(26, 16), 0xdfa);
        Set_dung_bg2(XY(29, 16), 0xdfb); Set_dung_bg2(XY(26, 17), 0xdfc);
        Set_dung_bg2(XY(28, 17), 0xdfd); Set_dung_bg2(XY(29, 17), 0xdfe);
        Set_dung_bg2(XY(27, 18), 0xdff); Set_dung_bg2(XY(28, 18), 0xe00);
        Set_dung_bg2(XY(21, 10), 0xe01); Set_dung_bg2(XY(25, 10), 0xe01);
        Set_dung_bg2(XY(21, 18), 0xe01);
        Set_dung_bg2(XY(29, 11), 0xe02); Set_dung_bg2(XY(20, 19), 0xe02);
        Set_dung_bg2(XY(29, 19), 0xe02);
        Set_dung_bg2(XY(18, 19), 0xe03);
        Set_dung_bg2(XY(27, 14), 0xe04); Set_dung_bg2(XY(28, 14), 0xe05);
    }
    public static void Ancilla_TerminateWaterfallSplashes()
    {
        if ((byte)overworld_screen_index == 0xf)
        {
            for (int i = 4; i >= 0; i--)
            {
                if (Get_ancilla_type(i) == 0x41)
                    Set_ancilla_type(i, 0);
            }
        }
    }

    // ========== Pit / Entrance ==========
    public static void Overworld_GetPitDestination()
    {
        ushort x = (ushort)(link_x_coord & ~7);
        ushort y = (ushort)(link_y_coord & ~7);
        ushort pos = (ushort)(((y - overworld_offset_base_y) & overworld_offset_mask_y) << 3);
        pos += (ushort)(((x >> 3) - overworld_offset_base_x) & overworld_offset_mask_x);

        int i = (int)GetAssetSize(kFallHole_Pos_idx) / 2 - 1;   // port: 36 / 2, or mods' holes added
        int key = GameHost.InModWorld?.AreaKey(overworld_area_index) ?? overworld_area_index;
        key = OwBigArea.DoorKey(key, ref pos);   // port: an area of any size keeps its holes per cell
        for (; ; )
        {
            if ((ParallelWorlds.On || GetAssetU16(kFallHole_Pos_idx, i) == pos) && GetAssetU16(kFallHole_Area_idx, i) == key)
                break;
            if (--i < 0)
            {
                savegame_is_darkworld = 0;
                which_entrance = 130;
                byte_7E010F = 0;
                return;
            }
        }
        which_entrance = GetAssetU8(kFallHole_Entrances_idx, i);
        RoomStore.EntranceHi = RoomStore.HoleHi(i);   // port: entrance ids past 255 (mods)
        byte_7E010F = 0;
    }

    public static void Overworld_UseEntrance()
    {
        if (GameHost.World.Inverted && link_player_handler_state == Player.kPlayerState_Mirror
            && (overworld_screen_index & 0x40) != last_light_vs_dark_world)
            return;   // port: no door while bonking back from the mirror (PreventEnterOnBonk)
        ushort xc = (ushort)(link_x_coord >> 3), yc = (ushort)(link_y_coord + 7);
        ushort pos = (ushort)(((yc - overworld_offset_base_y) & overworld_offset_mask_y) * 8 +
            ((xc - overworld_offset_base_x) & overworld_offset_mask_x));

        int x = Get_dung_bg2(pos >> 1) * 4;
        bool skipToAfter = false;

        if (link_direction_facing == 0)
        {
            ushort a = (ushort)(GetAssetU16(kMap16ToMap8_idx, x + 1) & 0x41ff);

            // Check for simple door draw (0xe9)
            if (a == 0xe9)
            {
                if (Overworld_DoorKeptShut(pos)) return;   // port: a mod keeps it shut
                Overworld_UseEntrance_DrawDoor(pos);
                return;
            }

            // Check for castle door (0x149 or 0x169) - no pos adjustment
            if (a == 0x149 || a == 0x169)
            {
                if (Overworld_UseEntrance_HandleDoor(a, pos))
                    return;
                skipToAfter = true;
            }

            if (!skipToAfter)
            {
                x = Get_dung_bg2((pos >> 1) + 1) * 4;
                a = (ushort)(GetAssetU16(kMap16ToMap8_idx, x) & 0x41ff);
                if (a == 0x40e9)
                {
                    pos -= 2;
                    if (Overworld_DoorKeptShut(pos)) return;   // port: a mod keeps it shut
                    Overworld_UseEntrance_DrawDoor(pos);
                    return;
                }
                if (a == 0x4149 || a == 0x4169)
                {
                    pos -= 2;
                    if (Overworld_UseEntrance_HandleDoor(a, pos))
                        return;
                }
            }
        }
        // after:
        ushort map8_2 = (ushort)(GetAssetU16(kMap16ToMap8_idx, x + 2) & 0x1ff);
        ushort map8_3 = (ushort)(GetAssetU16(kMap16ToMap8_idx, x + 3) & 0x1ff);
        if (!LookupInOwEntranceTab(map8_2, map8_3))
        {
            big_key_door_message_triggered = 0;
            return;
        }

        int lx = LookupInOwEntranceTab2(pos);
        if (lx < 0)
            return;

        byte entId = GetAssetU8(kOverworld_Entrance_Id_idx, lx);
        int entHi = RoomStore.DoorHi(lx);   // port: entrance ids past 255 (mods)
        if (follower_dropped == 0 && (link_pose_for_item == 1 || entHi == 0 && !CanEnterWithTagalong(entId - 1)))
        {
            if (big_key_door_message_triggered == 0)
            {
                big_key_door_message_triggered = 1;
                dialogue_message_index = 5;
                Main_ShowTextMessage_();
            }
        }
        else if (GameHost.Doors.EnterEntrance(entHi << 8 | entId, lx, true) is var shut && shut != -1)
        {
            // port: a mod keeps this door shut, its message shown once as the game's own refusal above (-2: it took
            // Link elsewhere itself, a mod world's warp)
            if (shut >= 0 && big_key_door_message_triggered == 0)
            {
                big_key_door_message_triggered = 1;
                dialogue_message_index = (ushort)shut;
                Main_ShowTextMessage_();
            }
        }
        else
        {
            which_entrance = entHi == 0 ? ParallelWorlds.EntranceTaken(entId) : entId;
            RoomStore.EntranceHi = entHi;   // port: entrance ids past 255 (mods)
            GameHost.Doors.OnDoorTaken(lx);   // port: which door (z3randomizer's StoreLastOverworldDoorID)
            link_auxiliary_state = 0;
            link_incapacitated_timer = 0;
            main_module_index = 15;
            saved_module_for_menu = 6;
            submodule_index = 0;
            subsubmodule_index = 0;
        }
    }

    /// <summary>Port: a door Link pushes, that a mod keeps shut (Game.Events.World.EntranceEntering): it stays closed and
    /// the mod's text shows once, as the game's own refusal (until Link steps away).</summary>
    private static bool Overworld_DoorKeptShut(ushort pos)
    {
        int lx = LookupInOwEntranceTab2(pos);
        if (lx < 0)
            return false;
        int shut = GameHost.Doors.EnterEntrance(RoomStore.DoorHi(lx) << 8 | GetAssetU8(kOverworld_Entrance_Id_idx, lx), lx, false);
        if (shut == -1)
            return false;
        if (shut == -2)
            return true;   // a mod took Link elsewhere (a warp): the door stays as it is
        if (big_key_door_message_triggered == 0)
        {
            big_key_door_message_triggered = 1;
            dialogue_message_index = (ushort)shut;
            Main_ShowTextMessage_();
        }
        return true;
    }

    private static void Overworld_UseEntrance_DrawDoor(ushort pos)
    {
        Overworld_DrawMap16_Persist(pos, 0xDA4);
        Overworld_DrawMap16_Persist((ushort)(pos + 2), 0xDA6);
        sound_effect_2 = 21;
        nmi_load_bg_from_vram = 1;
    }

    // Returns true if the entrance was handled (caller should return), false to fall through to "after"
    private static bool Overworld_UseEntrance_HandleDoor(ushort a, ushort pos)
    {
        door_open_closed_counter = 0;
        if ((a & 0x20) != 0)
        {
            // 0x169 type
            if (GameHost.World.AgahnimDoorLocks() ?? (ParallelWorlds.On ? ParallelWorlds.GateIsADoor() : (sram_progress_indicator & 0xf) >= 3))   // port: a mod's lock
                return false; // skip to "after"
            door_open_closed_counter = 24;
        }
        big_rock_starting_address = (ushort)(pos - 0x80);
        sound_effect_2 = 21;
        subsubmodule_index = 0;
        g_ram[0x690] = 0; // BYTE(door_animation_step_indicator) = 0
        submodule_index = 12;
        return true;
    }

    // ========== Bunny ==========
    // Already defined above: AdjustLinkBunnyStatus, ForceNonbunnyStatus

    // ========== Mirror bonk ==========
    public static void MirrorBonk_RecoverChangedTiles()
    {
        int end = num_memorized_tiles >> 1;
        for (int i = 0; i != end; i++)
        {
            ushort pos = Get_memorized_tile_addr(i);
            Set_dung_bg2(pos >> 1, Get_memorized_tile_value(i));
        }
    }

    public static int Decompress_bank02(int dstOff, byte[] src, int srcOff)
    {
        int dstOrg = dstOff;
        for (; ; )
        {
            byte cmd = src[srcOff++];
            if (cmd == 0xff) return dstOff - dstOrg;
            int len;
            if ((cmd & 0xe0) != 0xe0)
            {
                len = (cmd & 0x1f) + 1;
                cmd &= 0xe0;
            }
            else
            {
                len = src[srcOff++];
                len += ((cmd & 3) << 8) + 1;
                cmd = (byte)((cmd << 3) & 0xe0);
            }
            if (cmd == 0)
            {
                for (int i = 0; i < len; i++) g_ram[dstOff++] = src[srcOff++];
            }
            else if ((cmd & 0x80) != 0)
            {
                int offs = src[srcOff++] << 8;
                offs |= src[srcOff++];
                for (int i = 0; i < len; i++) g_ram[dstOff++] = g_ram[dstOrg + offs++];
            }
            else if ((cmd & 0x40) == 0)
            {
                byte v = src[srcOff++];
                for (int i = 0; i < len; i++) g_ram[dstOff++] = v;
            }
            else if ((cmd & 0x20) == 0)
            {
                byte lo = src[srcOff++], hi = src[srcOff++];
                while (len > 0)
                {
                    g_ram[dstOff++] = lo;
                    if (--len == 0) break;
                    g_ram[dstOff++] = hi;
                    --len;
                }
            }
            else
            {
                byte v = src[srcOff++];
                for (int i = 0; i < len; i++) g_ram[dstOff++] = v++;
            }
        }
    }

    // ========== Query functions ==========
    public static bool LookupInOwEntranceTab(ushort r0, ushort r2)
    {
        for (int i = kOverworld_Entrance_Tab0.Length - 1; i >= 0; i--)
        {
            if (r0 == kOverworld_Entrance_Tab0[i] && r2 == kOverworld_Entrance_Tab1[i])
                return true;
        }
        return false;
    }

    /// <summary>port: the bottom two squares of a doorway tile (the pairs Overworld_UseEntrance looks for), for the GD Editor.</summary>
    public static (int Left, int Right)[] DoorwaySquares() => System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0, kOverworld_Entrance_Tab0.Length), i => ((int)kOverworld_Entrance_Tab0[i], (int)kOverworld_Entrance_Tab1[i])));

    public static int LookupInOwEntranceTab2(ushort pos)
    {
        int key = GameHost.InModWorld?.AreaKey(overworld_area_index) ?? overworld_area_index;
        key = OwBigArea.DoorKey(key, ref pos);   // port: an area of any size keeps its doors per cell
        for (int i = (int)GetAssetSize(kOverworld_Entrance_Pos_idx) / 2 - 1; i >= 0; i--)   // port: 128, or mods' doors added
        {
            if (pos == GetAssetU16(kOverworld_Entrance_Pos_idx, i) && key == GetAssetU16(kOverworld_Entrance_Area_idx, i))
                return i;
        }
        return -1;
    }

    public static bool CanEnterWithTagalong(int e)
    {
        byte t = follower_indicator;
        return t == 0 || t == 5 || t == 14 || t == 1 || ((t == 7 || t == 8) && (e >= 59 || GameHost.World.SmithEntersAnyDoor));
    }

    public static int DirToEnum(int dir)
    {
        int xx = 3;
        while ((dir & 1) == 0) { xx--; dir >>= 1; }
        return xx;
    }

    public static ushort Overworld_GetSignText(int area)
    {
        return GetAssetU16(kOverworld_SignText_idx, area);
    }

    // Returns the byte offset of the sprite list inside GetAssetPtr(kOverworldSprites_idx).
    public static int GetOverworldSpritePtr(int area)
    {
        int step = GameHost.Story.WorldStep();   // port: the world's step (mods: Game.Story.WorldStep)
        int base_ = (step == 3) ? 2 :
          (step == 2) ? 1 : 0;
        return GetAssetOffset(kOverworldSprites_idx) + GetAssetU16(kOverworldSpriteOffs_idx, area + base_ * 144);
    }

    public static byte GetOverworldBgPalette(int idx)
    {
        return GetAssetU8(kOverworldBgPalettes_idx, idx);
    }

    // ========== Entrance animation ==========
    public static void Overworld_AnimateEntrance()
    {
        if (GameHost.World.Inverted && (overworld_screen_index & 0x40) == 0)
        {
            trigger_special_entrance = 0;   // port: no entrance animation in the inverted light world (AnimatedEntranceFix)
            flag_is_link_immobilized = flag_unk1 = nmi_disable_core_updates = 0;
            return;
        }
        byte j = trigger_special_entrance;
        flag_is_link_immobilized = j;
        flag_unk1 = j;
        nmi_disable_core_updates = j;
        switch (j)
        {
            case 1: Overworld_AnimateEntrance_PoD(); break;
            case 2: Overworld_AnimateEntrance_Skull(); break;
            case 3: Overworld_AnimateEntrance_Mire(); break;
            case 4: Overworld_AnimateEntrance_TurtleRock(); break;
            case 5: Overworld_AnimateEntrance_GanonsTower(); break;
        }
    }

    public static void Overworld_AnimateEntrance_PoD()
    {
        switch (subsubmodule_index)
        {
            case 0:
                if (++overworld_entrance_sequence_counter != 0x40) return;
                OverworldEntrance_AdvanceAndBoom();
                Set_save_ow_event_info(0x5e, (byte)(Get_save_ow_event_info(0x5e) | 0x20));
                Overworld_DrawMap16_Persist(0x1e6, 0xe31);
                Overworld_DrawMap16_Persist(0x2ea, 0xe30);
                Overworld_DrawMap16_Persist(0x26a, 0xe26);
                Overworld_DrawMap16_Persist(0x2ea, 0xe27);
                nmi_load_bg_from_vram = 1;
                break;
            case 1:
                if (++overworld_entrance_sequence_counter != VersionTables.Byte("kPoDEntrance_Step1", 0x20)) return;
                OverworldEntrance_AdvanceAndBoom();
                Overworld_DrawMap16_Persist(0x26a, 0xe28);
                Overworld_DrawMap16_Persist(0x2ea, 0xe29);
                nmi_load_bg_from_vram = 1;
                break;
            case 2:
                if (++overworld_entrance_sequence_counter != VersionTables.Byte("kPoDEntrance_Step2", 0x20)) return;
                OverworldEntrance_AdvanceAndBoom();
                Overworld_DrawMap16_Persist(0x26a, 0xe2a);
                Overworld_DrawMap16_Persist(0x2ea, 0xe2b);
                Overworld_DrawMap16_Persist(0x36a, 0xe2c);
                nmi_load_bg_from_vram = 1;
                break;
            case 3:
                if (++overworld_entrance_sequence_counter != VersionTables.Byte("kPoDEntrance_Step3", 0x20)) return;
                OverworldEntrance_AdvanceAndBoom();
                Overworld_DrawMap16_Persist(0x26a, 0xe2d);
                Overworld_DrawMap16_Persist(0x2ea, 0xe2e);
                Overworld_DrawMap16_Persist(0x36a, 0xe2f);
                nmi_load_bg_from_vram = 1;
                break;
            case 4:
                if (++overworld_entrance_sequence_counter != VersionTables.Byte("kPoDEntrance_Step4", 0x20)) return;
                OverworldEntrance_PlayJingle();
                break;
        }
    }

    public static void Overworld_AnimateEntrance_Skull()
    {
        switch (subsubmodule_index)
        {
            case 0:
                if (++overworld_entrance_sequence_counter != 4) return;
                overworld_entrance_sequence_counter = 0;
                subsubmodule_index++;
                Overworld_DrawMap16_Persist(0x409 * 2, 0xe06);
                Overworld_DrawMap16_Persist(0x40a * 2, 0xe06);
                Set_save_ow_event_info((byte)overworld_screen_index, (byte)(Get_save_ow_event_info((byte)overworld_screen_index) | 0x20));
                nmi_load_bg_from_vram = 1;
                sound_effect_2 = 0x16;
                break;
            case 1:
                if (++overworld_entrance_sequence_counter != 12) return;
                overworld_entrance_sequence_counter = 0;
                subsubmodule_index++;
                Overworld_DrawMap16_Persist(0x3c8 * 2, 0xe07); Overworld_DrawMap16_Persist(0x3c9 * 2, 0xe08);
                Overworld_DrawMap16_Persist(0x3ca * 2, 0xe09); Overworld_DrawMap16_Persist(0x3cb * 2, 0xe0a);
                nmi_load_bg_from_vram = 1;
                sound_effect_2 = 0x16;
                break;
            case 2:
                if (++overworld_entrance_sequence_counter != 12) return;
                overworld_entrance_sequence_counter = 0;
                subsubmodule_index++;
                Overworld_DrawMap16_Persist(0x388 * 2, 0xe07); Overworld_DrawMap16_Persist(0x389 * 2, 0xe08);
                Overworld_DrawMap16_Persist(0x38a * 2, 0xe09); Overworld_DrawMap16_Persist(0x38b * 2, 0xe0a);
                nmi_load_bg_from_vram = 1;
                sound_effect_2 = 0x16;
                break;
            case 3:
                if (++overworld_entrance_sequence_counter != 12) return;
                overworld_entrance_sequence_counter = 0;
                subsubmodule_index++;
                Overworld_DrawMap16_Persist(0x2c8 * 2, 0xe11); Overworld_DrawMap16_Persist(0x2cb * 2, 0xe12);
                Overworld_DrawMap16_Persist(0x308 * 2, 0xe0d); Overworld_DrawMap16_Persist(0x309 * 2, 0xe0e);
                Overworld_DrawMap16_Persist(0x30a * 2, 0xe0f); Overworld_DrawMap16_Persist(0x30b * 2, 0xe10);
                Overworld_DrawMap16_Persist(0x349 * 2, 0xe0b); Overworld_DrawMap16_Persist(0x34a * 2, 0xe0c);
                nmi_load_bg_from_vram = 1;
                sound_effect_2 = 0x16;
                break;
            case 4:
                if (++overworld_entrance_sequence_counter != 12) return;
                overworld_entrance_sequence_counter = 0;
                subsubmodule_index++;
                Overworld_DrawMap16_Persist(0x2c8 * 2, 0xe13); Overworld_DrawMap16_Persist(0x2cb * 2, 0xe14);
                Overworld_DrawMap16_Persist(0x308 * 2, 0xe15); Overworld_DrawMap16_Persist(0x309 * 2, 0xe16);
                Overworld_DrawMap16_Persist(0x30a * 2, 0xe17); Overworld_DrawMap16_Persist(0x30b * 2, 0xe18);
                Overworld_DrawMap16_Persist(0x349 * 2, 0xe19); Overworld_DrawMap16_Persist(0x34a * 2, 0xe1a);
                nmi_load_bg_from_vram = 1;
                sound_effect_2 = 0x16;
                OverworldEntrance_PlayJingle();
                break;
        }
    }

    private static readonly byte[] kMiseryMireEntranceBits = {
        0xff, 0xf7, 0xf7, 0xfb, 0xee, 0xee, 0xee, 0xee, 0xee, 0xee, 0xaa, 0xaa, 0xaa, 0xaa, 0xaa, 0xaa,
        0xaa, 0x88, 0x88, 0x88, 0x88, 0x80, 0x80, 0x80, 0x80, 0x80,
    };

    public static void Overworld_AnimateEntrance_Mire()
    {
        int j;
        if (subsubmodule_index >= 2)
        {
            bg1_x_offset = (ushort)((frame_counter & 1) != 0 ? 0xffff : 1);
            bg1_y_offset = (ushort)(-(short)bg1_x_offset);
        }
        switch (subsubmodule_index)
        {
            case 0:
                if ((j = ++overworld_entrance_sequence_counter) < 32) break;
                j -= 32;
                if (j == 207) { subsubmodule_index = 1; overworld_entrance_sequence_counter = 0; }
                TS_copy = (byte)((kMiseryMireEntranceBits[j >> 3] & (0x80 >> (j & 7))) != 0 ? 1 : 0);
                break;
            case 1:
            case 2:
                if ((j = ++overworld_entrance_sequence_counter) == 16)
                {
                    subsubmodule_index++;
                    sound_effect_ambient = 7;
                }
                if (j != 72) break;
                OverworldEntrance_AdvanceAndBoom();
                Set_save_ow_event_info((byte)overworld_screen_index, (byte)(Get_save_ow_event_info((byte)overworld_screen_index) | 0x20));
                j = 0xe48;
                Overworld_AnimateEntrance_Mire_Draw2(j);
                break;
            case 3:
                if ((j = ++overworld_entrance_sequence_counter) != 72) break;
                OverworldEntrance_AdvanceAndBoom();
                j = 0xe54;
                Overworld_DrawMap16_Persist(0x5a2, (ushort)(j++)); Overworld_DrawMap16_Persist(0x5a4, (ushort)(j++));
                Overworld_DrawMap16_Persist(0x5a6, (ushort)(j++)); Overworld_DrawMap16_Persist(0x5a8, (ushort)(j++));
                Overworld_AnimateEntrance_Mire_Draw2(j);
                break;
            case 4:
                if ((j = ++overworld_entrance_sequence_counter) != 80) break;
                OverworldEntrance_AdvanceAndBoom();
                j = 0xe64;
                Overworld_DrawMap16_Persist(0x522, (ushort)(j++)); Overworld_DrawMap16_Persist(0x524, (ushort)(j++));
                Overworld_DrawMap16_Persist(0x526, (ushort)(j++)); Overworld_DrawMap16_Persist(0x528, (ushort)(j++));
                Overworld_DrawMap16_Persist(0x5a2, (ushort)(j++)); Overworld_DrawMap16_Persist(0x5a4, (ushort)(j++));
                Overworld_DrawMap16_Persist(0x5a6, (ushort)(j++)); Overworld_DrawMap16_Persist(0x5a8, (ushort)(j++));
                Overworld_AnimateEntrance_Mire_Draw2(j);
                break;
            case 5:
                if ((j = ++overworld_entrance_sequence_counter) != 128) break;
                OverworldEntrance_PlayJingle();
                sound_effect_ambient = 5;
                break;
        }
    }

    private static void Overworld_AnimateEntrance_Mire_Draw2(int j)
    {
        Overworld_DrawMap16_Persist(0x622, (ushort)(j++)); Overworld_DrawMap16_Persist(0x624, (ushort)(j++));
        Overworld_DrawMap16_Persist(0x626, (ushort)(j++)); Overworld_DrawMap16_Persist(0x628, (ushort)(j++));
        Overworld_DrawMap16_Persist(0x6a2, (ushort)(j++)); Overworld_DrawMap16_Persist(0x6a4, (ushort)(j++));
        Overworld_DrawMap16_Persist(0x6a6, (ushort)(j++)); Overworld_DrawMap16_Persist(0x6a8, (ushort)(j++));
        Overworld_DrawMap16_Persist(0x722, (ushort)(j++)); Overworld_DrawMap16_Persist(0x724, (ushort)(j++));
        Overworld_DrawMap16_Persist(0x726, (ushort)(j++)); Overworld_DrawMap16_Persist(0x728, (ushort)j);
        nmi_load_bg_from_vram = 1;
    }

    public static void Overworld_AnimateEntrance_TurtleRock()
    {
        bg1_x_offset = (ushort)((frame_counter & 1) != 0 ? 0xffff : 1);
        bg1_y_offset = (ushort)(-(short)bg1_x_offset);
        switch (subsubmodule_index)
        {
            case 0:
                Set_save_ow_event_info((byte)overworld_screen_index, (byte)(Get_save_ow_event_info((byte)overworld_screen_index) | 0x20));
                Dungeon_ApproachFixedColor(0);
                Set_vram_upload_data(0, 0x10);
                goto common;
            case 1: Set_vram_upload_data(0, 0x14); goto common;
            case 2: Set_vram_upload_data(0, 0x18); goto common;
            case 3: Set_vram_upload_data(0, 0x1c); goto common;
            case 4:
                for (int i = 0; i < 8; i++)
                {
                    Set_main_palette_buffer(0x58 + i, 0);
                    Set_aux_palette_buffer(0x68 + i, 0);
                }
                BG1VOFS_copy2 = BG2VOFS_copy2;
                BG1HOFS_copy2 = BG2HOFS_copy2;
                subsubmodule_index++;
                flag_update_cgram_in_nmi++;
                break;
            case 5:
                OverworldEntrance_DrawManyTR();
                TS_copy = 1;
                CGWSEL_copy = 2;
                CGADSUB_copy = 0x22;
                // Modify VRAM upload data: add 0x10 to addresses, replace 0x8aa with 0x1e3
                {
                    int off = 0;
                    int end = vram_upload_offset >> 1;
                    do {
                        Set_vram_upload_data(off, (ushort)(Get_vram_upload_data(off) | 0x10));
                        if (Get_vram_upload_data(off + 2) == 0x8aa)
                            Set_vram_upload_data(off + 2, 0x1e3);
                        if (Get_vram_upload_data(off + 3) == 0x8aa)
                            Set_vram_upload_data(off + 3, 0x1e3);
                    } while ((off += 4) != end);
                }
                some_menu_ctr = (byte)(GameCode.Has(CodeDifference.TurtleRockEntranceShorter) ? 0xd0 : 0); // turtlerock_ctr
                subsubmodule_index++;
                break;
            case 6:
                if ((frame_counter & 1) == 0)
                {
                    if ((some_menu_ctr & 7) == 0)
                    {
                        PaletteFilter_RestoreAdditive(0xb0, 0xc0);
                        PaletteFilter_RestoreSubtractive(0xd0, 0xe0);
                        flag_update_cgram_in_nmi++;
                        sound_effect_2 = 2;
                    }
                    if (--some_menu_ctr == 0)
                    {
                        some_menu_ctr = 0x30;
                        subsubmodule_index++;
                    }
                }
                break;
            case 7:
                if ((frame_counter & 1) == 0 && (some_menu_ctr & 7) == 0)
                    sound_effect_2 = 2;
                if (--some_menu_ctr == 0)
                {
                    OverworldEntrance_DrawManyTR();
                    TS_copy = 0;
                    CGWSEL_copy = 0x82;
                    CGADSUB_copy = 0x20;
                    subsubmodule_index++;
                    sound_effect_ambient = 5;
                }
                break;
            case 8:
                OverworldEntrance_PlayJingle();
                break;
        }
        return;
    common:
        Set_vram_upload_data(1, 0xfe47);
        Set_vram_upload_data(2, 0x1e3);
        g_ram[vram_upload_data_offset + 6] = 0xff; // BYTE(vram_upload_data[3])
        subsubmodule_index++;
        nmi_load_bg_from_vram = 1;
    }

    private static void OverworldEntrance_DrawManyTR()
    {
        int j = 0xe78;
        Overworld_DrawMap16_Persist(0x99e, (ushort)(j++)); Overworld_DrawMap16_Persist(0x9a0, (ushort)(j++));
        Overworld_DrawMap16_Persist(0x9a2, (ushort)(j++)); Overworld_DrawMap16_Persist(0x9a4, (ushort)(j++));
        Overworld_DrawMap16_Persist(0xa1e, (ushort)(j++)); Overworld_DrawMap16_Persist(0xa20, (ushort)(j++));
        Overworld_DrawMap16_Persist(0xa22, (ushort)(j++)); Overworld_DrawMap16_Persist(0xa24, (ushort)(j++));
        Overworld_DrawMap16_Persist(0xa9e, (ushort)(j++)); Overworld_DrawMap16_Persist(0xaa0, (ushort)(j++));
        Overworld_DrawMap16_Persist(0xaa2, (ushort)(j++)); Overworld_DrawMap16_Persist(0xaa4, (ushort)(j++));
        Overworld_DrawMap16_Persist(0xb1e, (ushort)(j++)); Overworld_DrawMap16_Persist(0xb20, (ushort)(j++));
        Overworld_DrawMap16_Persist(0xb22, (ushort)(j++)); Overworld_DrawMap16_Persist(0xb24, (ushort)j);
        nmi_load_bg_from_vram = 1;
        nmi_disable_core_updates = 1;
    }

    public static void Overworld_AnimateEntrance_GanonsTower()
    {
        switch (subsubmodule_index)
        {
            case 0:
            case 1:
                Set_save_ow_event_info((byte)overworld_screen_index, (byte)(Get_save_ow_event_info((byte)overworld_screen_index) | 0x20));
                GanonTowerEntrance_Func1();
                break;
            case 2:
                GanonTowerEntrance_Func1();
                if (TS_copy == 0)
                {
                    TS_copy = 1;
                    if (++some_menu_ctr == 3)
                    {
                        some_menu_ctr = 0;
                        sound_effect_ambient = 7;
                    }
                    else
                    {
                        subsubmodule_index = 0;
                    }
                }
                break;
            case 3:
                if (++some_menu_ctr != 48) return;
                OverworldEntrance_AdvanceAndBoom();
                Overworld_DrawMap16_Persist(0x45e, 0xe88); Overworld_DrawMap16_Persist(0x460, 0xe89);
                Overworld_DrawMap16_Persist(0x4de, 0xea2); Overworld_DrawMap16_Persist(0x4e0, 0xea3);
                Overworld_DrawMap16_Persist(0x55e, 0xe8a); Overworld_DrawMap16_Persist(0x560, 0xe8b);
                nmi_load_bg_from_vram = 1;
                break;
            case 4:
                if (++some_menu_ctr != 48) return;
                OverworldEntrance_AdvanceAndBoom();
                Overworld_DrawMap16_Persist(0x45e, 0xe8c); Overworld_DrawMap16_Persist(0x460, 0xe8d);
                Overworld_DrawMap16_Persist(0x4de, 0xe8e); Overworld_DrawMap16_Persist(0x4e0, 0xe8f);
                Overworld_DrawMap16_Persist(0x55e, 0xe90); Overworld_DrawMap16_Persist(0x560, 0xe91);
                nmi_load_bg_from_vram = 1;
                break;
            case 5:
                if (++some_menu_ctr != 52) return;
                OverworldEntrance_AdvanceAndBoom();
                Overworld_DrawMap16_Persist(0x45e, 0xe92); Overworld_DrawMap16_Persist(0x460, 0xe93);
                Overworld_DrawMap16_Persist(0x4de, 0xe94); Overworld_DrawMap16_Persist(0x4e0, 0xe94);
                Overworld_DrawMap16_Persist(0x55e, 0xe95); Overworld_DrawMap16_Persist(0x560, 0xe95);
                nmi_load_bg_from_vram = 1;
                break;
            case 6:
                if (++some_menu_ctr != 32) return;
                OverworldEntrance_AdvanceAndBoom();
                Overworld_DrawMap16_Persist(0x45e, 0xe96); Overworld_DrawMap16_Persist(0x460, 0xe97);
                Overworld_DrawMap16_Persist(0x4de, 0xe98); Overworld_DrawMap16_Persist(0x4e0, 0xe99);
                nmi_load_bg_from_vram = 1;
                break;
            case 7:
                if (++some_menu_ctr != 32) return;
                OverworldEntrance_AdvanceAndBoom();
                Overworld_DrawMap16_Persist(0x4de, 0xe9a); Overworld_DrawMap16_Persist(0x4e0, 0xe9b);
                nmi_load_bg_from_vram = 1;
                break;
            case 8:
                if (++some_menu_ctr != 32) return;
                OverworldEntrance_AdvanceAndBoom();
                Overworld_DrawMap16_Persist(0x4de, 0xe9c); Overworld_DrawMap16_Persist(0x4e0, 0xe9d);
                Overworld_DrawMap16_Persist(0x55e, 0xe9e); Overworld_DrawMap16_Persist(0x560, 0xe9f);
                nmi_load_bg_from_vram = 1;
                break;
            case 9:
                if (++some_menu_ctr != 32) return;
                OverworldEntrance_AdvanceAndBoom();
                Overworld_DrawMap16_Persist(0x55e, 0xe9a); Overworld_DrawMap16_Persist(0x560, 0xe9b);
                nmi_load_bg_from_vram = 1;
                break;
            case 10:
                if (++some_menu_ctr != 32) return;
                OverworldEntrance_AdvanceAndBoom();
                Overworld_DrawMap16_Persist(0x55e, 0xe9c); Overworld_DrawMap16_Persist(0x560, 0xe9d);
                Overworld_DrawMap16_Persist(0x5de, 0xea0); Overworld_DrawMap16_Persist(0x5e0, 0xea1);
                nmi_load_bg_from_vram = 1;
                break;
            case 11:
                if (++some_menu_ctr != 32) return;
                sound_effect_ambient = 5;
                OverworldEntrance_AdvanceAndBoom();
                Overworld_DrawMap16_Persist(0x5de, 0xe9a); Overworld_DrawMap16_Persist(0x5e0, 0xe9b);
                nmi_load_bg_from_vram = 1;
                break;
            case 12:
                if (++some_menu_ctr != 72) return;
                OverworldEntrance_PlayJingle();
                some_menu_ctr = 0;
                music_control = 13;
                sound_effect_ambient = 9;
                break;
        }
    }


    private static void OverworldEntrance_AdvanceAndBoom()
    {
        subsubmodule_index++;
        overworld_entrance_sequence_counter = 0;
        sound_effect_1 = 12;
        sound_effect_2 = 7;
    }

    private static void OverworldEntrance_PlayJingle()
    {
        sound_effect_2 = 27;
        trigger_special_entrance = 0;
        subsubmodule_index = 0;
        nmi_disable_core_updates = 0;
        flag_is_link_immobilized = 0;
        flag_unk1 = 0;
        bg1_x_offset = 0;
        bg1_y_offset = 0;
    }

    // ========== Lifting / Bombs ==========
    public static ushort Overworld_GetLinkMap16Coords(ref Point16U xy)
    {
        ushort x = (ushort)((link_x_coord + ZeldaRtl.kGetBestActionToPerformOnTile_x[link_direction_facing >> 1]) & ~0xf);
        ushort y = (ushort)((link_y_coord + ZeldaRtl.kGetBestActionToPerformOnTile_y[link_direction_facing >> 1]) & ~0xf);
        xy.x = x;
        xy.y = y;
        ushort rv = (ushort)(((y - overworld_offset_base_y) & overworld_offset_mask_y) << 3);
        return (ushort)(rv + (((x >> 3) - overworld_offset_base_x) & overworld_offset_mask_x));
    }

    public static byte Overworld_HandleLiftableTiles(ref Point16U pt_arg)
    {
        ushort pos = Overworld_GetLinkMap16Coords(ref pt_arg);
        Point16U pt = pt_arg;
        if (LooseThings.Here != null)   // port: tiles a mod brought
        {
            int lx = link_x_coord + ZeldaRtl.kGetBestActionToPerformOnTile_x[link_direction_facing >> 1], ly = link_y_coord + ZeldaRtl.kGetBestActionToPerformOnTile_y[link_direction_facing >> 1];
            if (LooseThings.Here.Lift(lx, ly, 0, ref pt_arg) is >= 0 and var loose)
                return (byte)loose;
            LooseThings.Here.GameLifted(pt.x, pt.y, 0);
        }
        ushort a = Get_dung_bg2(pos >> 1);
        ushort y = 0;
        // Check rock pile tiles
        bool isRockPile = false;
        if (a == 0x36d) { y = 0; isRockPile = true; }
        else if (a == 0x36e) { y = 1; isRockPile = true; }
        else if (a == 0x374) { y = 2; isRockPile = true; }
        else if (a == 0x375) { y = 3; isRockPile = true; }
        else if (a == 0x23b) { y = 0; isRockPile = true; }
        else if (a == 0x23c) { y = 1; isRockPile = true; }
        else if (a == 0x23d) { y = 2; isRockPile = true; }
        else if (a == 0x23e) { y = 3; isRockPile = true; }
        if (isRockPile)
            return SmashRockPile_fromLift(a, pos, y, pt);

        // Check small liftable objects
        bool isSmallObj = false;
        if (a == 0x36) { y = 0xdc7; isSmallObj = true; }
        else if (a == 0x72a) { y = 0xdc8; isSmallObj = true; }
        else if (a == 0x20f) { y = 0xdca; isSmallObj = true; }
        else if (a == 0x239) { y = 0xdca; isSmallObj = true; }
        else if (a == 0x101) { y = 0xdc6; isSmallObj = true; }
        if (isSmallObj)
            return Overworld_LiftingSmallObj(a, pos, y, pt);

        // Fallback: look up map8 tile attribute
        ushort t = (ushort)(a * 4 + ((pt.x & 8) != 0 ? 2 : 0) + ((pt.y & 8) != 0 ? 1 : 0));
        return GetAssetU8(kMap8DataToTileAttr_idx, GetAssetU16(kMap16ToMap8_idx, t) & 0x1ff);
    }

    public static byte Overworld_LiftingSmallObj(ushort a, ushort pos, ushort y, Point16U pt)
    {
        ushort secret = Overworld_RevealSecret(pos);
        if (secret != 0)
            y = secret;
        Set_dung_bg2(pos >> 1, y);
        Overworld_Memorize_Map16_Change(pos, y);
        Overworld_DrawMap16(pos, y);
        nmi_load_bg_from_vram = 1;
        if (a != 0x101)   // port: mods (a bush, a dark bush, a rock lifted)
            GameHost.Events.OnTerrainBroken(a == 0x36 ? 2 : a == 0x72a ? 3 : 4, link_x_coord + 8, link_y_coord + 12);
        ushort t = (ushort)(a * 4 + ((pt.x & 8) != 0 ? 2 : 0) + ((pt.y & 8) != 0 ? 1 : 0));
        return GetAssetU8(kMap8DataToTileAttr_idx, GetAssetU16(kMap16ToMap8_idx, t) & 0x1ff);
    }

    private static readonly sbyte[] kBigRockTab1 = { 0, -1, -64, -65 };
    private static readonly sbyte[] kBigRockTabY = { 0, 0, -64, -64 };
    private static readonly sbyte[] kBigRockTabX = { 0, -1, 0, -1 };

    public static int Overworld_SmashRockPile(bool down_one_tile, ref Point16U pt)
    {
        ushort bak = link_y_coord;
        link_y_coord = (ushort)(link_y_coord + (down_one_tile ? 8 : 0));
        ushort pos = Overworld_GetLinkMap16Coords(ref pt);
        if (LooseThings.Here != null && LooseThings.Here.Dash(link_x_coord + ZeldaRtl.kGetBestActionToPerformOnTile_x[link_direction_facing >> 1],
                link_y_coord + ZeldaRtl.kGetBestActionToPerformOnTile_y[link_direction_facing >> 1], LooseThings.Level, ref pt) is >= 0 and var loose)
        {
            link_y_coord = bak;
            return loose == 0 ? -1 : loose;   // port: tiles a mod brought
        }
        link_y_coord = bak;
        if (player_is_indoors != 0 && LooseThings.Here != null)
            return -1;   // port: (a mod's tiles are run into indoors: no map lies here)
        ushort a = Get_dung_bg2(pos >> 1);
        ushort y = 0;
        bool isRock = false;
        if (a == 0x226) { y = 0; isRock = true; }
        else if (a == 0x227) { y = 1; isRock = true; }
        else if (a == 0x228) { y = 2; isRock = true; }
        else if (a == 0x229) { y = 3; isRock = true; }
        if (isRock)
            return SmashRockPile_fromLift(a, pos, y, pt);
        if (a == 0x36)
            return Overworld_LiftingSmallObj(a, pos, 0xDC7, pt);
        return -1;
    }

    public static byte SmashRockPile_fromLift(ushort a, ushort pos, ushort y, Point16U pt)
    {
        pos = (ushort)(2 * ((pos >> 1) + kBigRockTab1[y]));
        big_rock_starting_address = pos;
        door_open_closed_counter = 40;
        GameHost.Events.OnTerrainBroken(6, link_x_coord + 8, link_y_coord + 12);   // port: mods (a big rock lifted)

        // Save pt coords in g_ram[0..3]
        BitConverter.TryWriteBytes(g_ram.AsSpan(0), pt.y);
        BitConverter.TryWriteBytes(g_ram.AsSpan(2), pt.x);

        ushort secret = Overworld_RevealSecret(pos);

        // Restore pt coords
        pt.y = BitConverter.ToUInt16(g_ram, 0);
        pt.x = BitConverter.ToUInt16(g_ram, 2);

        if (secret == 0xffff)
        {
            Set_save_ow_event_info((byte)overworld_screen_index, (byte)(Get_save_ow_event_info((byte)overworld_screen_index) | 0x20));
            sound_effect_2 = 27;
            door_open_closed_counter = 80;
        }
        pt.x = (ushort)(pt.x + kBigRockTabX[y] * 2);
        pt.y = (ushort)(pt.y + kBigRockTabY[y] * 2);

        Overworld_DoMapUpdate32x32_B();

        ushort t = (ushort)(a * 4 + ((pt.x & 8) != 0 ? 2 : 0) + ((pt.y & 8) != 0 ? 1 : 0));
        return GetAssetU8(kMap8DataToTileAttr_idx, GetAssetU16(kMap16ToMap8_idx, t) & 0x1ff);
    }

    public static void Overworld_BombTiles32x32(ushort x, ushort y)
    {
        x = (ushort)((x - 23) & ~7);
        y = (ushort)((y - 20) & ~7);

        for (int yy = 3; yy != 0; yy--, y += 16)
        {
            for (int xx = 3, xt = x; xx != 0; xx--, xt += 16)
            {
                Overworld_BombTile(xt, y);
            }
        }
        word_7E0486 = x;
        word_7E0488 = y;
    }

    public static void Overworld_BombTile(int x, int y)
    {
        int pos = (((y - overworld_offset_base_y) & overworld_offset_mask_y) << 3) +
            (((x >> 3) - overworld_offset_base_x) & overworld_offset_mask_x);
        if (OwBigArea.FarBegin(x >> 3, y, pos, 2, 1))
        {
            // port: a bomb past the window of a mod's area of any size: its tiles from (and back to) the whole map
            Overworld_BombTileAt(x, y, pos);
            OwBigArea.FarEnd();
            return;
        }
        Overworld_BombTileAt(x, y, pos);
    }

    // Port: the body of Overworld_BombTile once pos is known (OwBigArea brackets it past the window of a big area).
    private static void Overworld_BombTileAt(int x, int y, int pos)
    {
        int a;
        if (LooseThings.Here != null && LooseThings.Here.Covers(x, y, 0))
            return;   // port: under a mod's tiles
        if (follower_indicator == 13)
            goto label_a;

        a = Get_dung_bg2(pos >> 1);

        int k, j;
        if (a == 0x36)
        {
            k = 2; j = 0xdc7;
        }
        else if (a == 0x72a)
        {
            k = 4; j = 0xdc8;
        }
        else if (a == 0x37e)
        {
            k = 3; j = 0xdc5;
        }
        else
        {
            goto label_a;
        }
        a = Overworld_RevealSecret((ushort)pos);
        if (a == 0)
            a = j;
        Set_dung_bg2(pos >> 1, (ushort)a);
        Overworld_Memorize_Map16_Change((ushort)pos, (ushort)a);
        Overworld_DrawMap16((ushort)pos, (ushort)a);

        Sprite_SpawnImmediatelySmashedTerrain(k, x & ~7, y & ~7);
        nmi_load_bg_from_vram = 1;
        return;

    label_a:
        a = Overworld_RevealSecret((ushort)pos);
        if (a == 0xdb4)
        {
            Set_dung_bg2(pos >> 1, (ushort)a);
            Overworld_Memorize_Map16_Change((ushort)pos, (ushort)a);
            Overworld_DrawMap16((ushort)pos, (ushort)a);

            Set_dung_bg2((pos >> 1) + 1, 0xDB5);
            Overworld_Memorize_Map16_Change((ushort)pos, 0xDB5);
            Overworld_DrawMap16((ushort)(pos + 2), 0xDB5);
            nmi_load_bg_from_vram = 1;
            Set_save_ow_event_info((byte)overworld_screen_index, (byte)(Get_save_ow_event_info((byte)overworld_screen_index) | 2));
            if (ParallelWorlds.On && (byte)overworld_screen_index == 0x61)   // (1B:C205: the same wall in the other world)
                Set_save_ow_event_info(0x21, (byte)(Get_save_ow_event_info(0x21) | 2));
        }
    }

    // ========== Secrets ==========
    public static void Overworld_AlterWeathervane()
    {
        if (GameHost.World.Inverted)
            return;   // port: the inverted world keeps its weathervane (Rom.py 0xDC21D)
        door_open_closed_counter = 0x68;
        big_rock_starting_address = 0xc3e;
        Overworld_DoMapUpdate32x32_B();
        Overworld_DrawMap16_Persist(0xc42, 0xe21);
        Overworld_DrawMap16_Persist(0xcc2, 0xe25);
        Set_save_ow_event_info(0x18, (byte)(Get_save_ow_event_info(0x18) | 0x20));
        nmi_load_bg_from_vram = 1;
    }

    public static void OpenGargoylesDomain()
    {
        Overworld_DrawMap16_Persist(0xd3e, 0xe1b);
        Overworld_DrawMap16_Persist(0xd40, 0xe1c);
        Overworld_DrawMap16_Persist(0xdbe, 0xe1d);
        Overworld_DrawMap16_Persist(0xdc0, 0xe1e);
        Overworld_DrawMap16_Persist(0xe3e, 0xe1f);
        Overworld_DrawMap16_Persist(0xe40, 0xe20);
        Set_save_ow_event_info(0x58, (byte)(Get_save_ow_event_info(0x58) | 0x20));
        sound_effect_2 = 0x1b;
        nmi_load_bg_from_vram = 1;
    }

    public static void CreatePyramidHole()
    {
        if (GameHost.World.Inverted)
        {
            // port: the inverted world's hole is in the castle's court (z3randomizer's Overworld_CreatePyramidHoleModified)
            (int Pos, int Tile)[] hole =
            {
                (0x440, 0xe3f), (0x4bc, 0xe40), (0x4be, 0xe41), (0x4c0, 0xe42), (0x4c2, 0xe43),
                (0x53c, 0xe44), (0x53e, 0xe45), (0x540, 0xe46), (0x542, 0xe47), (0x5be, 0x493), (0x5c0, 0x494),
            };
            foreach (var (pos, tile) in hole)
                Overworld_DrawMap16_Persist((ushort)pos, (ushort)tile);
            BitConverter.TryWriteBytes(g_ram.AsSpan(0x12D), (ushort)0x3515);
            Set_save_ow_event_info(0x5b, (byte)(Get_save_ow_event_info(0x5b) | 0x20));
            sound_effect_2 = 3;
            nmi_load_bg_from_vram = 1;
            return;
        }
        Overworld_DrawMap16_Persist(0x3bc, 0xe3f);
        Overworld_DrawMap16_Persist(0x3be, 0xe40);
        Overworld_DrawMap16_Persist(0x3c0, 0xe41);
        Overworld_DrawMap16_Persist(0x43c, 0xe42);
        Overworld_DrawMap16_Persist(0x43e, 0xe43);
        Overworld_DrawMap16_Persist(0x440, 0xe44);
        Overworld_DrawMap16_Persist(0x4bc, 0xe45);
        Overworld_DrawMap16_Persist(0x4be, 0xe46);
        Overworld_DrawMap16_Persist(0x4c0, 0xe47);
        BitConverter.TryWriteBytes(g_ram.AsSpan(0x12D), (ushort)0x3515); // WORD(sound_effect_ambient)
        Set_save_ow_event_info(0x5b, (byte)(Get_save_ow_event_info(0x5b) | 0x20));
        sound_effect_2 = 3;
        nmi_load_bg_from_vram = 1;
    }

    // ========== Palette loading ==========
    public static void Overworld_LoadPalettesInner()
    {
        overworld_pal_unk1 = palette_main_indoors;
        overworld_pal_unk2 = overworld_palette_aux3_bp7_lo;
        overworld_pal_unk3 = byte_7E0AB7;
        darkening_or_lightening_screen = 2;
        palette_filter_countdown = 0;
        BitConverter.TryWriteBytes(g_ram.AsSpan(0xC00B), (ushort)0); // WORD(mosaic_target_level)
        Overworld_CopyPalettesToCache();
    }

    public static void SetTargetOverworldWarpToPyramid()
    {
        if (main_module_index != 21) return;
        LoadOverworldFromDungeon();
        DecompressAnimatedOverworldTiles(0x5a);
        ResetAncillaAndCutscene();
    }

    private static readonly byte[] kSpotlightClose_DirTab = { 8, 4, 2, 1 };
    public static void Module0F_SpotlightClose()
    {
        Sprite.Sprite_Main();
        if (submodule_index == 0)
            Dungeon.PrepExitWithSpotlight();
        else
            Spotlight_ConfigureTableAndControl();

        if (player_is_indoors == 0)
        {
            if ((byte)overworld_screen_index == 0xf)
                draw_water_ripples_or_grass = 1;
            link_speed_setting = 6;
            Player.Link_HandleVelocity();
            link_x_vel = link_y_vel = 0;
        }

        int i = link_direction_facing >> 1;
        if (player_is_indoors == 0)
            i = (GameHost.Doors.WalksDownInto() ?? RoomStore.Entrance == 0x43) ? 1 : 0;   // port: entrance ids past 255 (mods); a mod's (the tavern's back door)
        link_direction = link_direction_last = kSpotlightClose_DirTab[i];
        if (GameHost.World.ModWorld?.PeekArrivalFacing() is int keep)
        {
            // port: a mod's warp as across an area's edge (Game.Worlds.Warp with a facing): Link keeps facing his way
            // and stands while the screen closes, instead of turning up and walking off
            link_direction_facing = (byte)keep;
            link_direction = link_direction_last = 0;
        }

        Player.Link_HandleMovingAnimation_FullLongEntry();
        PlayerOam.LinkOam_Main();
    }

    // C: overworld.c:673-680
    public static void Module10_SpotlightOpen()
    {
        Sprite.Sprite_Main();
        if (submodule_index == 0)
            Dungeon.Module10_00_OpenIris();
        else
            Spotlight_ConfigureTableAndControl();
        if (GameHost.World.ModWorld?.PeekArrivalFacing() is int keep)
            link_direction_facing = (byte)keep;   // port: a mod's warp keeps Link's facing (Game.Worlds.Warp with a facing)
        PlayerOam.LinkOam_Main();
    }

    public static void DecompressEnemyDamageSubclasses()
    {
        int assetIdx = Assets.kEnemyDamageData_idx;
        byte[] assetData = Assets.GetAssetPtr(assetIdx);
        int assetOff = Assets.GetAssetOffset(assetIdx);
        int assetSize = (int)Assets.GetAssetSize(assetIdx);

        Array.Copy(assetData, assetOff, g_ram, 0x14000, assetSize);  // memcpy(tmp, kEnemyDamageData, kEnemyDamageData_SIZE)

        int tmp = 0x14000;
        for (int i = 0; i < 0x1000; i += 2)
        {
            byte t = g_ram[tmp++];
            enemy_damage_data[i] = (byte)(t >> 4);
            enemy_damage_data[i + 1] = (byte)(t & 0xf);
        }
    }

    public static void ResetAncillaAndCutscene()
    {  // 829e6e
        Ancilla.Ancilla_TerminateSelectInteractives(0);
        link_disable_sprite_damage = 0;
        button_b_frames = 0;
        button_mask_b_y = 0;
        link_force_hold_sword_up = 0;
        flag_is_link_immobilized = 0;
    }

    // C: overworld.c:634-671
    public static void OpenSpotlight_Next2()
    {  // 829a37
        if (main_module_index != 9)
        {
            EnableForceBlank();
            Player.Link_ItemReset_FromOverworldThings();
        }
        if (main_module_index == 9)
        {
            if (RoomStore.Here != 0x20)
                submodule_index = (byte)(link_direction_facing != 0 ? 0xa : 0xb);
            if (GameHost.World.ModWorld?.TakeArrivalFacing() is int facing)
            {
                link_direction_facing = (byte)facing;   // port: a mod's warp arriving as at an edge, no walk out of a door
                submodule_index = 0;
            }
            ow_countdown_transition = 16;
            if (((byte)ow_entrance_value | (byte)big_rock_starting_address) != 0 && (big_rock_starting_address >> 8) != 0)
            {  // wtf
                g_ram[0x692] = (byte)((big_rock_starting_address & 0x8000) != 0 ? 0x18 : 0);  // BYTE(door_open_closed_counter)
                big_rock_starting_address &= 0x7fff;
                g_ram[0x690] = 0;  // BYTE(door_animation_step_indicator)
                submodule_index = 9;
                subsubmodule_index = 0;
                sound_effect_2 = 21;
            }
        }
        W12SEL_copy = 0;
        W34SEL_copy = 0;
        WOBJSEL_copy = 0;
        TMW_copy = 0;
        TSW_copy = 0;
        link_force_hold_sword_up = 0;
        byte sc = (byte)LookScreen;   // port: a mod's world
        // (a version's own colours, VersionTables: the ROM's X then Y)
        uint cv = sc == 3 || sc == 5 || sc == 7 ? FixedColor("kOpenSpotlight2_MountainX", 0x4c26, "kOpenSpotlight2_MountainY", 0x8c4c)
            : sc == 0x43 || sc == 0x45 || sc == 0x47 ? FixedColor("kOpenSpotlight2_DarkMountainX", 0x4a26, "kOpenSpotlight2_DarkMountainY", 0x874a)
            : 0;
        if (cv != 0)
        {
            COLDATA_copy0 = (byte)cv;
            COLDATA_copy1 = (byte)(cv >> 8);
            COLDATA_copy2 = (byte)(cv >> 16);
        }
    }

    public static void Spotlight_ConfigureTableAndControl()
    {
        IrisSpotlight_ConfigureTable();
        is_nmi_thread_active = 0;
        nmi_flag_update_polyhedral = 0;
        if (submodule_index != 0)
            return;
        if (main_module_index == 6)
            link_y_coord = link_y_coord_exit;
        OpenSpotlight_Next2();
    }
}
