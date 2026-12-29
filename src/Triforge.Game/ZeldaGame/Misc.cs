using System;
using System.Diagnostics;
using Triforge.Snes;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port of misc.c - Module_MainRouting, NMI_PrepareSprites, and all misc functions.
/// </summary>
public static partial class Misc
{
    // --- Data Tables ---

    public static readonly byte[] kReceiveItem_Tab1 = {
        0, 0, 0, 0, 0, 2, 2, 0, 0, 0, 0, 0, 0, 2, 2, 2,
        2, 2, 2, 0, 2, 0, 2, 2, 0, 2, 2, 2, 2, 2, 2, 2,
        2, 2, 2, 2, 0, 2, 2, 2, 2, 2, 0, 2, 2, 2, 2, 2,
        2, 2, 2, 2, 0, 0, 0, 2, 2, 2, 2, 2, 2, 2, 2, 2,
        2, 2, 0, 0, 2, 0, 2, 2, 2, 0, 2, 2,
    };

    private static readonly sbyte[] kReceiveItem_Tab2 = {
        -5, -5, -5, -5, -5, -4, -4, -5, -5, -4, -4, -4, -2, -4, -4, -4,
        -4, -4, -4, -4, -4, -4, -4, -4, -4, -4, -4, -4, -4, -4, -4, -4,
        -4, -4, -4, -5, -4, -4, -4, -4, -4, -4, -2, -4, -4, -4, -4, -4,
        -4, -4, -4, -4, -2, -2, -2, -4, -4, -4, -4, -4, -4, -4, -4, -4,
        -4, -4, -2, -2, -4, -2, -4, -4, -4, -5, -4, -4,
    };

    private static readonly byte[] kReceiveItem_Tab3 = {
        4, 4, 4, 4, 4, 0, 0, 4, 4, 4, 4, 4, 5, 0, 0, 0,
        0, 0, 0, 4, 0, 4, 0, 0, 4, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 4, 0, 0, 0, 0, 0, 5, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 4, 4, 4, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 4, 4, 0, 4, 0, 0, 0, 4, 0, 0,
    };

    public static readonly byte[] kReceiveItemGfx = {
        6, 0x18, 0x18, 0x18, 0x2d, 0x20, 0x2e, 9, 9, 0xa, 8, 5, 0x10, 0xb, 0x2c, 0x1b,
        0x1a, 0x1c, 0x14, 0x19, 0xc, 7, 0x1d, 0x2f, 7, 0x15, 0x12, 0xd, 0xd, 0xe, 0x11, 0x17,
        0x28, 0x27, 4, 4, 0xf, 0x16, 3, 0x13, 1, 0x1e, 0x10, 0, 0, 0, 0, 0,
        0, 0x30, 0x22, 0x21, 0x24, 0x24, 0x24, 0x23, 0x23, 0x23, 0x29, 0x2a, 0x2c, 0x2b, 3, 3,
        0x34, 0x35, 0x31, 0x33, 2, 0x32, 0x36, 0x37, 0x2c, 6, 0xc, 0x38,
    };

    public static ushort[] kMemoryLocationToGiveItemTo => VersionTables.Words("kMemoryLocationToGiveItemTo", kMemoryLocationToGiveItemTo_Own);
    private static readonly ushort[] kMemoryLocationToGiveItemTo_Own = {
        0xf359, 0xf359, 0xf359, 0xf359, 0xf35a, 0xf35a, 0xf35a, 0xf345,
        0xf346, 0xf34b, 0xf342, 0xf340, 0xf341, 0xf344, 0xf35c, 0xf347,
        0xf348, 0xf349, 0xf34a, 0xf34c, 0xf34c, 0xf350, 0xf35c, 0xf36b,
        0xf351, 0xf352, 0xf353, 0xf354, 0xf354, 0xf34e, 0xf356, 0xf357,
        0xf37a, 0xf34d, 0xf35b, 0xf35b, 0xf36f, 0xf364, 0xf36c, 0xf375,
        0xf375, 0xf344, 0xf341, 0xf35c, 0xf35c, 0xf35c, 0xf36d, 0xf36e,
        0xf36e, 0xf375, 0xf366, 0xf368, 0xf360, 0xf360, 0xf360, 0xf374,
        0xf374, 0xf374, 0xf340, 0xf340, 0xf35c, 0xf35c, 0xf36c, 0xf36c,
        0xf360, 0xf360, 0xf372, 0xf376, 0xf376, 0xf373, 0xf360, 0xf360,
        0xf35c, 0xf359, 0xf34c, 0xf355,
    };

    private static readonly sbyte[] kValueToGiveItemTo = {
         1,  2,  3,  4,  1,  2,  3,  1,  1,  1,  1,  1,  1,  2, -1,  1,
         1,  1,  1,  1,  2,  1, -1, -1,  1,  1,  2,  1,  2,  1,  1,  1,
        -1,  1, -1,  2, -1, -1, -1, -1, -1, -1,  2, -1, -1, -1, -1, -1,
        -1, -1, -1, -1, -1, -5,-20, -1, -1, -1,  1,  3, -1, -1, -1, -1,
       -100,-50, -1,  1, 10, -1, -1, -1, -1,  1,  3,  1,
    };

    private static readonly byte[] kDungeon_DefaultAttr = {
        1, 1, 1, 0, 2, 1, 2, 0, 1, 1, 2, 2, 2, 2, 2, 2,
        2, 2, 2, 0, 0, 1, 0, 0, 2, 0, 0, 2, 2, 2, 2, 2,
        2, 2, 2, 2, 1, 1, 1, 2, 2, 2, 2, 2, 1, 1, 0, 0,
        2, 2, 2, 2, 2, 2, 1, 2, 2, 2, 2, 2, 1, 1, 0, 0,
        0, 0, 0, 0x2a, 1, 0x20, 1, 1, 4, 1, 1, 0x18, 1, 2, 0x1c, 1,
        0x28, 0x28, 0x2a, 0x2a, 1, 2, 1, 1, 4, 0, 0, 0, 0x28, 1, 0xa, 0,
        1, 1, 0xc, 0xc, 2, 2, 2, 2, 0x28, 0x2a, 0x20, 0x20, 0x20, 2, 8, 0,
        4, 4, 1, 1, 1, 2, 2, 2, 0, 0, 0x20, 0x20, 0, 2, 0, 0,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 2, 2,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 0x18, 0x10, 0x10, 1, 1, 1,
        1, 1, 4, 4, 4, 4, 4, 4, 1, 2, 2, 0, 0, 0, 0, 0,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 2, 2,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x62, 0x62,
        0, 0, 0x24, 0x24, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x62, 0x62,
        0x27, 2, 2, 2, 0x27, 0x27, 1, 0, 0, 0, 0, 0x24, 0, 0, 0, 0,
        0x27, 0x27, 0x27, 0x27, 0x27, 0x10, 2, 1, 0, 0, 0, 0x24, 0, 0, 0, 0,
        0x27, 2, 2, 2, 0x27, 0x27, 0x27, 0x27, 2, 2, 2, 0x24, 0, 0, 0, 0,
        0x27, 0x27, 0x27, 0x27, 0x27, 0x20, 2, 2, 1, 2, 2, 0x23, 2, 0, 0, 0,
        0x27, 0x27, 0x27, 0x27, 0x27, 0x20, 2, 0x27, 2, 0x54, 0, 0, 0x27, 2, 2, 2,
        0x27, 0x27, 0x27, 0x27, 0x27, 0x27, 2, 0x27, 2, 0x54, 0, 0, 0x27, 2, 2, 2,
        0x27, 0x27, 0, 0x27, 0x60, 0x60, 1, 1, 1, 1, 2, 2, 0xd, 0, 0, 0x4b,
        0x67, 0x67, 0x67, 0x67, 0x66, 0x66, 0x66, 0x66, 0, 0, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20,
        0x27, 0x63, 0x27, 0x55, 0x55, 1, 0x44, 0, 1, 0x20, 2, 2, 0x1c, 0x3a, 0x3b, 0,
        0x27, 0x63, 0x27, 0x53, 0x53, 1, 0x44, 1, 0xd, 0, 0, 0, 9, 9, 9, 9,
    };

    // --- NMI_PrepareSprites data tables ---
    internal static readonly ushort[] kLinkDmaSources1 = {
        0x8080, 0x8080, 0x8080, 0x8080, 0x8080, 0x8040, 0x8040, 0x8040, 0x8040, 0x8040, 0x8000, 0x8000, 0x8000, 0x8000, 0x8000, 0x8000,
        0x9440, 0x8080, 0x8080, 0x8080, 0x9400, 0x8040, 0x80c0, 0x80c0, 0x8000, 0x8000, 0x8000, 0x8000, 0x8000, 0x8000, 0x8000, 0x8000,
        0x8080, 0x8080, 0x8080, 0x8080, 0x8080, 0x8040, 0x8040, 0x8040, 0x8040, 0x8040, 0x8000, 0xa8c0, 0xa900, 0x8000, 0xa8c0, 0xa900,
        0x9100, 0x8080, 0x8080, 0x90c0, 0x8040, 0x8000, 0x8000, 0x8000, 0x8000, 0x8000, 0x8000, 0x9a00, 0x9140, 0x9180, 0x8000, 0x9500,
        0x9480, 0x94c0, 0x94c0, 0x9ae0, 0x8080, 0x8080, 0x9a60, 0x80c0, 0x80c0, 0x9aa0, 0x8000, 0x8000, 0x9aa0, 0x8000, 0x8000, 0x8080,
        0x8080, 0x8100, 0x8100, 0x85c0, 0x8000, 0x8000, 0x85c0, 0x8000, 0x8000, 0xadc0, 0xadc0, 0xadc0, 0xadc0, 0xadc0, 0xad40, 0xad40,
        0xad40, 0xad40, 0xad40, 0xad80, 0xad80, 0xad80, 0xad80, 0xad80, 0xad80, 0x8040, 0x9400, 0x8040, 0x8000, 0x8080, 0x8080, 0x9440,
        0x8000, 0x8000, 0x8000, 0x8000, 0x8080, 0x8040, 0x8040, 0x8000, 0x8000, 0x8000, 0x8000, 0x8000, 0x8000, 0xc440, 0x8140, 0x8140,
        0xca40, 0x8000, 0x8000, 0x8000, 0x8000, 0x8000, 0x8000, 0x8040, 0x85c0, 0x8040, 0x85c0, 0x8100, 0x80c0, 0x91c0, 0x8080, 0x8080,
        0x8040, 0x8040, 0x8000, 0x8000, 0x8000, 0x8000, 0x8080, 0x8080, 0x9100, 0xa0c0, 0xa100, 0xa100, 0xa1c0, 0xa400, 0xa440, 0xa1c0,
        0xa400, 0xa440, 0x8080, 0xc480, 0x8080, 0x8040, 0x8040, 0xca80, 0xca80, 0xca00, 0xc400, 0xca00, 0xc400, 0x81c0, 0x8080, 0x8080,
        0x8080, 0x8080, 0x8080, 0x8080, 0x8080, 0x8080, 0x8040, 0x8040, 0x8040, 0x8040, 0x8040, 0x8040, 0x8040, 0x8000, 0xa8c0, 0xa900,
        0x8000, 0x8000, 0xa8c0, 0xa900, 0x8000, 0xa8c0, 0xa900, 0x8000, 0x8000, 0xa8c0, 0xa900, 0x8040, 0x8040, 0x8040, 0x8080, 0x8080,
        0x8040, 0x8040, 0x8040, 0x8040, 0x8000, 0x8000, 0x8000, 0x8000, 0xd080, 0x8080, 0x90c0, 0xd000, 0x9080, 0xd040, 0x9080, 0xd040,
        0xd080, 0xd080, 0xd080, 0xd080, 0xd080, 0xd000, 0xd000, 0xd000, 0xd000, 0xd000, 0xd040, 0xd040, 0xd040, 0xd040, 0xd040, 0xd040,
        0x8040, 0xd000, 0x85c0, 0x85c0, 0x85c0, 0xdc40, 0xdc40, 0xdc40, 0x85c0, 0x85c0, 0x85c0, 0xdc40, 0xdc40, 0xdc40, 0xe1c0, 0xd000,
        0x8000, 0xe400, 0xe400, 0xe440, 0x90c0, 0x90c0, 0xd000, 0x8000, 0x8000, 0xd040, 0x8000, 0x8000, 0xd040, 0xe400, 0xe400, 0xe400,
        0x9080, 0xa5c0, 0xac40, 0xe480, 0x8180, 0x90c0, 0x80c0, 0xe180, 0xd000, 0xe4c0, 0xe4c0, 0xe840, 0xe840, 0xe840, 0xe540, 0xe540,
        0xe540, 0xe900, 0xe900, 0xe900, 0xe900, 0x8080, 0x8080, 0x8000, 0xa9c0, 0x8080, 0x8140, 0x91c0, 0x8040, 0xa800, 0xa840,
    };
    internal static readonly ushort[] kLinkDmaSources2 = {
        0x8840, 0x8800, 0x8580, 0x8800, 0x8580, 0x84c0, 0x8500, 0x8540, 0x8500, 0x8540, 0x8400, 0x8440, 0x8480, 0x8400, 0x8440, 0x8480,
        0x9640, 0x8c40, 0x8c80, 0xad00, 0x9600, 0x8980, 0x8c00, 0xacc0, 0x8880, 0x88c0, 0x8900, 0x8940, 0x8880, 0x88c0, 0x8900, 0x8940,
        0xb0c0, 0xb100, 0xb140, 0xb100, 0xb140, 0xb000, 0xb040, 0xb080, 0xec80, 0xecc0, 0xb180, 0xd440, 0xb1c0, 0xb180, 0xd440, 0xb1c0,
        0x8c80, 0xad00, 0x95c0, 0x99c0, 0xb440, 0x9580, 0xb480, 0xb4c0, 0x9580, 0xb480, 0xb4c0, 0x9c20, 0x8000, 0x8000, 0x8000, 0x9700,
        0x9680, 0x96c0, 0x96c0, 0x9ce0, 0x8c80, 0xb540, 0x9c60, 0xb580, 0x8c00, 0x9ca0, 0x8900, 0xb500, 0x9ca0, 0x8900, 0xb500, 0x8c40,
        0xec40, 0x8c00, 0xec00, 0x8dc0, 0x9540, 0x89c0, 0x8dc0, 0x9540, 0x89c0, 0xb940, 0xb980, 0xb9c0, 0xb980, 0xb9c0, 0xb5c0, 0xb800,
        0xb840, 0xb800, 0xb840, 0xb880, 0xb8c0, 0xb900, 0xb880, 0xb8c0, 0xb900, 0x8980, 0x9600, 0xbcc0, 0x8400, 0xbc80, 0x8c40, 0x9640,
        0xa040, 0xa080, 0xa000, 0xbc40, 0xbd40, 0x8500, 0xbd00, 0xbd80, 0xbd80, 0x88c0, 0x8900, 0xe9c0, 0x8900, 0xc640, 0xc040, 0xc000,
        0xcc40, 0x8940, 0x88c0, 0x8900, 0xe9c0, 0x8900, 0x8940, 0x8d40, 0x8d80, 0x8d40, 0x8d80, 0xbd00, 0xb000, 0xb000, 0xa480, 0xa480,
        0xa480, 0xa480, 0xac00, 0xac00, 0xac00, 0xac00, 0xa140, 0xa180, 0xa180, 0xa4c0, 0xa4c0, 0xa500, 0x9d40, 0x9d80, 0x9dc0, 0x9d40,
        0x9d80, 0x9dc0, 0x8d00, 0xc680, 0xc180, 0xc140, 0x8c00, 0xcc80, 0xcc80, 0xcc00, 0xc600, 0xcc00, 0xc600, 0xbd00, 0x8580, 0x8800,
        0xc9c0, 0xccc0, 0xcdc0, 0xcd00, 0xcd40, 0xcd80, 0x8500, 0x8540, 0xc940, 0xc980, 0x8540, 0xc940, 0xc980, 0x8440, 0x8480, 0xc1c0,
        0xc900, 0xc580, 0xc5c0, 0xc8c0, 0x8440, 0x8480, 0xc1c0, 0xc900, 0xc580, 0xc5c0, 0xc8c0, 0xbd00, 0xacc0, 0xc040, 0xd540, 0xd580,
        0xd4c0, 0xd500, 0xd4c0, 0xd500, 0xd440, 0xd480, 0xd440, 0xd480, 0xd1c0, 0xd400, 0xd100, 0xd100, 0xd140, 0xd180, 0xd140, 0xd180,
        0xb0c0, 0xb100, 0xb140, 0xb100, 0xb140, 0xdd40, 0xdd80, 0xddc0, 0xdd80, 0xddc0, 0xdc80, 0xdcc0, 0xdd00, 0xdc80, 0xdcc0, 0xdd00,
        0xd100, 0xd100, 0xe000, 0xe040, 0xe080, 0xe0c0, 0xe100, 0xe140, 0xe000, 0xe040, 0xe080, 0xe0c0, 0xe100, 0xe140, 0x8000, 0xd0c0,
        0x8000, 0xb940, 0xb980, 0xb940, 0xdd40, 0xdd80, 0xdd40, 0xdc80, 0xdcc0, 0xc0c0, 0xdc80, 0xdcc0, 0xc0c0, 0xb9c0, 0xb980, 0xb9c0,
        0xa560, 0xa5a0, 0xac80, 0xed00, 0x8000, 0x8cc0, 0xbd00, 0xe380, 0xbdc0, 0xe500, 0xe500, 0xe880, 0xe8c0, 0xe8c0, 0xe800, 0xe5c0,
        0xe5c0, 0xe940, 0xe980, 0xe940, 0xe980, 0xbd40, 0x8c80, 0xa080, 0x8000, 0xa980, 0xbd00, 0xbdc0, 0xb400, 0xa880, 0xedc0,
    };
    internal static readonly ushort[] kLinkDmaSources3 = {
        0x9a40, 0x9e00, 0x9d20, 0x9f20, 0x9b20, 0xbc20, 0xbc20, 0xbe20, 0xbe20, 0xbe00, 0xbe00, 0xbe00, 0xbe00, 0xa540, 0xa540, 0xa540,
        0xa540, 0xbc00, 0xbc00, 0xbc00, 0xbc00, 0xa740, 0xa740, 0xa740, 0xa740, 0xe780, 0xe780,
    };
    internal static readonly ushort[] kLinkDmaSources4 = { 0x9000, 0x9020, 0x9060, 0x91e0, 0x90a0, 0x90c0, 0x9100, 0x9140 };
    internal static readonly ushort[] kLinkDmaSources5 = { 0x9300, 0x9340, 0x9380 };
    internal static readonly ushort[] kLinkDmaSources6 = {
        0x9480, 0x94c0, 0x94e0, 0x95c0, 0x9500, 0x9520, 0x9540, 0x9480, 0x9640, 0x9680, 0x96a0, 0x9780, 0x96c0, 0x96e0, 0x9700, 0x9480,
        0x9800, 0x9840, 0x98a0, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9ac0, 0x9b00, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480,
        0x9bc0, 0x9c00, 0x9c40, 0x9c80, 0x9cc0, 0x9d00, 0x9d40, 0x9480, 0x9f40, 0x9f80, 0x9fc0, 0x9fe0, 0xa000, 0x9480, 0x9480, 0x9480,
        0xa100, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480,
        0x98c0, 0x9900, 0x99c0, 0x99e0, 0x9a00, 0x9a20, 0x9a40, 0x9a60, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480,
        0x9a80, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480,
        0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480,
        0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480, 0x9480,
    };
    internal static readonly ushort[] kLinkDmaSources7 = { 0xe0, 0xe0, 0x60, 0x80, 0x1c0, 0xe0, 0x40, 0, 0x80, 0, 0x40, 0, 0, 0, 0, 0 };
    private static readonly ushort[] kLinkDmaCtrs0 = { 14, 4, 6, 16, 6, 8 };
    private static readonly ushort[] kLinkDmaSources9 = { 0, 0x20, 0x40, 0, 0x20, 0x40, 0, 0x40, 0x80, 0, 0x40, 0x80, 0xb340, 0xb400, 0xb4c0 };
    private static readonly ushort[] kLinkDmaSources8 = { 0xa480, 0xa4c0, 0xa500, 0xa540 };

    // --- SrcPtr helpers ---
    public static ushort SrcPtrRead(ushort src, int index)
    {
        int off = Assets.kPredefinedTileData_Offset + (src >> 1) * 2 + index * 2;
        return BitConverter.ToUInt16(Assets.kPredefinedTileData_Ptr, off);
    }

    // --- PlaySfx_SetPan ---
    private static byte PlaySfx_SetPan(byte a)
    {
        g_ram[0xCF8] = a;
        return (byte)(a | Link_CalculateSfxPan());
    }

    // --- Module routing ---
    public static void Module_MainRouting()
    {
        switch (main_module_index)
        {
            case 0: Attract.Module00_Intro(); break;
            case 1: SelectFile.Module01_FileSelect(); break;
            case 2: SelectFile.Module02_CopyFile(); break;
            case 3: SelectFile.Module03_KILLFile(); break;
            case 4: SelectFile.Module04_NameFile(); break;
            case 5: Module05_LoadFile(); break;
            case 6: Dungeon.Module_PreDungeon(); break;
            case 7: Dungeon.Module07_Dungeon(); break;
            case 8: Overworld.Module08_OverworldLoad(); break;
            case 9: Overworld.Module09_Overworld(); break;
            case 10: Overworld.Module08_OverworldLoad(); break;
            case 11: Overworld.Module09_Overworld(); break;
            case 12: Module_Unknown0(); break;
            case 13: Module_Unknown1(); break;
            case 14: Messaging.Module0E_Interface(); break;
            case 15: Overworld.Module0F_SpotlightClose(); break;
            case 16: Overworld.Module10_SpotlightOpen(); break;
            case 17: Dungeon.Module11_DungeonFallingEntrance(); break;
            case 18: Dungeon.Module12_GameOver(); break;
            case 19: Module13_BossVictory_Pendant(); break;
            case 20: Attract.Module14_Attract(); break;
            case 21: Module15_MirrorWarpFromAga(); break;
            case 22: Module16_BossVictory_Crystal(); break;
            case 23: Module17_SaveAndQuit(); break;
            case 24: Dungeon.Module18_GanonEmerges(); break;
            case 25: Ending.Module19_TriforceRoom(); break;
            case 26: Ending.Module1A_Credits(); break;
            case 27: Messaging.Module1B_SpawnSelect(); break;
        }
    }

    public static void Module_Unknown0() { Debug.Assert(false, "Module_Unknown0 reached"); }
    public static void Module_Unknown1() { Debug.Assert(false, "Module_Unknown1 reached"); }

    // --- Sound functions ---
    public static byte Ancilla_Sfx2_Near(byte a) => sound_effect_1 = PlaySfx_SetPan(a);
    public static void Ancilla_Sfx3_Near(byte a) { sound_effect_2 = PlaySfx_SetPan(a); }

    public static void Sound_LoadIntroSongBank() { Audio.LoadSongBank(Assets.g_asset_ptrs[Assets.kSoundBank_intro_idx], Assets.g_asset_offsets[Assets.kSoundBank_intro_idx]); }
    public static void LoadOverworldSongs() { Audio.LoadSongBank(Assets.g_asset_ptrs[Assets.kSoundBank_intro_idx], Assets.g_asset_offsets[Assets.kSoundBank_intro_idx]); }
    public static void LoadDungeonSongs() { Audio.LoadSongBank(Assets.g_asset_ptrs[Assets.kSoundBank_indoor_idx], Assets.g_asset_offsets[Assets.kSoundBank_indoor_idx]); }
    public static void LoadCreditsSongs() { Audio.LoadSongBank(Assets.g_asset_ptrs[Assets.kSoundBank_ending_idx], Assets.g_asset_offsets[Assets.kSoundBank_ending_idx]); }

    // --- LoadDungeonRoomRebuildHUD ---
    public static void LoadDungeonRoomRebuildHUD()
    {
        mosaic_level = 0;
        MOSAIC_copy = 7;
        Hud.Hud_SearchForEquippedItem();
        Hud.Hud_Rebuild();
        Hud.Hud_UpdateEquippedItem();
        Dungeon.Module_PreDungeon();
    }

    // --- KillAgahnim sequence ---
    private static void KillAgahnim_LoadMusic()
    {
        nmi_disable_core_updates = 0;
        overworld_map_state++;
        submodule_index++;
        Overworld.LoadOWMusicIfNeeded();
    }

    private static void KillAghanim_Init()
    {
        music_control = 8;
        g_ram[0x410] = 8; // BYTE(overworld_screen_trans_dir_bits)
        Overworld.InitializeMirrorHDMA();
        overworld_map_state = 0;
        Overworld.PaletteFilter_InitializeWhiteFilter();
        Overworld.LoadGFXAndScreenSize();
        submodule_index++;
        link_player_handler_state = PlayerState.Mirror;
        bg1_x_offset = 0;
        bg1_y_offset = 0;
        dung_savegame_state_bits = 0;
        BitConverter.TryWriteBytes(g_ram.AsSpan(0x30), (ushort)0); // WORD(link_y_vel) = 0
        Set_main_palette_buffer(0, 0x7fff);
        Set_main_palette_buffer(32, 0x7fff);
        Ancilla.Ancilla_TerminateSelectInteractives(0);
        Player.Link_ResetProperties_A();
    }

    private static void KillAghanim_Func2()
    {
        HDMAEN_copy = 192;
        Overworld.MirrorWarp_BuildWavingHDMATable();
        submodule_index++;
        subsubmodule_index = 0;
    }

    private static void KillAghanim_Func3()
    {
        Overworld.MirrorWarp_BuildWavingHDMATable();
        if (subsubmodule_index != 0) { subsubmodule_index = 0; submodule_index++; }
    }

    private static void KillAghanim_Func4()
    {
        Overworld.MirrorWarp_BuildDewavingHDMATable();
        if (subsubmodule_index != 0) { subsubmodule_index = 0; submodule_index++; }
    }

    private static void KillAghanim_Func5()
    {
        ZeldaRtl.HdmaSetup(0, 0xf2fb, 0x41, 0, unchecked((byte)SnesRegs.WH0), 0);
        for (int i = 0; i < 240; i++)
            BitConverter.TryWriteBytes(g_ram.AsSpan(hdma_table_dynamic_offset + i * 2), (ushort)0xff00);
        palette_filter_countdown = 0;
        darkening_or_lightening_screen = 0;
        dialogue_message_index = 0x35;
        Main_ShowTextMessage();
        LoadGfx.ReloadPreviouslyLoadedSheets();
        Hud.Hud_RebuildIndoor();
        HDMAEN_copy = 0x80;
        main_module_index = 21;
        submodule_index = 6;
        subsubmodule_index = 24;
    }

    private static void KillAghanim_Func6()
    {
        byte v = subsubmodule_index; v--; subsubmodule_index = v;
        if (v == 0) { submodule_index++; sound_effect_ambient = 9; }
    }

    private static void KillAghanim_Func7()
    {
        Hud.RenderText();
        if (submodule_index == 0)
        {
            overworld_map_state = 0;
            sound_effect_ambient = 5;
            if (!GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0))
            {
                dialogue_message_index = 0x36;
                Main_ShowTextMessage();
                sound_effect_ambient = 0;
                main_module_index = 21;
                submodule_index = 8;
            }
            else
            {
                submodule_index = 9;
            }
        }
    }

    private static void KillAghanim_Func8()
    {
        Hud.RenderText();
        if (submodule_index == 0) { subsubmodule_index = 32; submodule_index = 12; }
    }

    private static void KillAghanim_Func12()
    {
        byte v = subsubmodule_index; v--; subsubmodule_index = v;
        if (v != 0) return;
        Overworld.ResetAncillaAndCutscene();
        Overworld.SetSongList();
        bool writes = GameHost.Story.GameWritesEvent(GameHost.kEvPyramidOpened);   // port: story event (mods)
        if (writes)
            g_ram[save_ow_event_info_offset + 0x1b] |= 32;
        g_ram[0x40C] = 255; // BYTE(cur_palace_index_x2) = 255
        submodule_index = 0;
        overworld_map_state = 0;
        nmi_disable_core_updates = 0;
        main_module_index = 9;
        g_ram[0xE6] = 0; // BYTE(BG1VOFS_copy2) = 0
        music_control = (byte)(GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0) ? 9 : 4);
        if (writes)
            savegame_map_icons_indicator = 6;
    }

    // --- Boss Victory ---
    private static readonly Action[] kModule_BossVictory = {
        BossVictory_Heal, Dungeon_StartVictorySpin, Dungeon_RunVictorySpin,
        Dungeon_CloseVictorySpin, Dungeon.PrepExitWithSpotlight, Overworld.Spotlight_ConfigureTableAndControl,
    };

    private static readonly Action[] kModule_KillAgahnim = {
        KillAgahnim_LoadMusic, KillAghanim_Init, KillAghanim_Func2, KillAghanim_Func3,
        KillAghanim_Func4, KillAghanim_Func5, KillAghanim_Func6, KillAghanim_Func7,
        KillAghanim_Func8, BossVictory_Heal, Dungeon_StartVictorySpin, Dungeon_RunVictorySpin,
        KillAghanim_Func12,
    };

    public static void Module13_BossVictory_Pendant()
    {
        kModule_BossVictory[submodule_index]();
        Sprite.Sprite_Main();
        PlayerOam.LinkOam_Main();
    }

    public static void BossVictory_Heal()
    {
        if (!Hud.Hud_RefillMagicPower()) overworld_map_state++;
        if (!Hud.Hud_RefillHealth()) overworld_map_state++;
        if (overworld_map_state == 0)
        {
            button_mask_b_y &= unchecked((byte)~0x40);
            Dungeon.ResetTorchBackgroundAndPlayerInner();
            link_direction_facing = 2;
            link_direction_last = 2 << 1;
            flag_update_hud_in_nmi++;
            submodule_index++;
            subsubmodule_index = 16;
            flag_is_link_immobilized++;
        }
        overworld_map_state = 0;
        Hud.Hud_RefillLogic();
    }

    public static void Dungeon_StartVictorySpin()
    {
        byte v = subsubmodule_index; v--; subsubmodule_index = v;
        if (v != 0) return;
        flag_is_link_immobilized = 0;
        link_direction_facing = 2;
        Player.Link_AnimateVictorySpin();
        Ancilla.Ancilla_TerminateSelectInteractives(0);
        Ancilla.AncillaAdd_VictorySpin();
        submodule_index++;
    }

    public static void Dungeon_RunVictorySpin()
    {
        Player.Link_Main();
        if (link_player_handler_state != 0) return;
        if (((link_sword_type + 1) & 0xfe) != 0) sound_effect_1 = 0x2C;
        link_force_hold_sword_up = 1;
        subsubmodule_index = 32;
        submodule_index++;
    }

    public static void Dungeon_CloseVictorySpin()
    {
        byte v = subsubmodule_index; v--; subsubmodule_index = v;
        if (v != 0) return;
        submodule_index++;
        link_y_vel = 0;
        link_x_vel = 0;
        overworld_fixed_color_plusminus = 0;
    }

    public static void Module15_MirrorWarpFromAga()
    {
        kModule_KillAgahnim[submodule_index]();
        if (submodule_index < 2 || submodule_index >= 5) { Sprite.Sprite_Main(); PlayerOam.LinkOam_Main(); }
    }

    public static void Module16_BossVictory_Crystal()
    {
        switch (submodule_index)
        {
            case 0: BossVictory_Heal(); break;
            case 1: Dungeon_StartVictorySpin(); break;
            case 2: Dungeon_RunVictorySpin(); break;
            case 3: Dungeon_CloseVictorySpin(); break;
            case 4: Module16_04_FadeAndEnd(); break;
        }
        Sprite.Sprite_Main();
        PlayerOam.LinkOam_Main();
    }

    public static void Module16_04_FadeAndEnd()
    {
        byte v = INIDISP_copy; v--; INIDISP_copy = v;
        if (v != 0) return;
        bg1_x_offset = 0; bg1_y_offset = 0;
        link_y_vel = 0; flag_is_link_immobilized = 0;
        LoadGfx.Palette_RevertTranslucencySwap();
        link_player_handler_state = PlayerState.Ground;
        link_receiveitem_index = 0; link_pose_for_item = 0;
        link_disable_sprite_damage = 0;
        main_module_index = saved_module_for_menu;
        submodule_index = 0; subsubmodule_index = 0;
        Overworld.OpenSpotlight_Next2();
    }

    // --- Module05_LoadFile ---
    /// <summary>The line of the screen the polyhedron (the triforce) is drawn from in the game (virq_trigger); a PAL
    /// version's own.</summary>
    private static readonly byte[] kVirqTrigger_Game = { 48 };

    public static void Module05_LoadFile()
    {  // 828136
        LoadGfx.EnableForceBlank();
        overworld_map_state = 0; dung_unk6 = 0;
        g_ram[0x2D4] = 0; g_ram[0x2D7] = 0;
        tagalong_var5 = 0; g_ram[0x379] = 0; g_ram[0x3FD] = 0;
        LoadGfx.EraseTileMaps_normal();
        LoadGfx.LoadDefaultGraphics();
        Sprite.LoadGraphicsProperties();
        Init_LoadDefaultTileAttr();
        LoadGfx.DecompressSwordGraphics();
        LoadGfx.DecompressShieldGraphics();
        Player.Link_Initialize();
        LoadGfx.LoadFollowerGraphics();
        sprite_gfx_subset_0 = 70; sprite_gfx_subset_1 = 70;
        sprite_gfx_subset_2 = 70; sprite_gfx_subset_3 = 70;
        word_7E02CD = 0x200; virq_trigger = VersionTables.Bytes("kVirqTrigger_Game", kVirqTrigger_Game)[0];   // (a PAL version's own line)
        if (ParallelWorlds.On) ParallelWorlds.StartClock();
        if (GameHost.Story.StartsOutdoors())
        {
            // port: a GD Editor project starts on its own map: out as the Dark World's files start (Module08 at an exit)
            player_is_indoors = 0;
            Hud.Hud_SearchForEquippedItem(); Hud.Hud_Rebuild(); Hud.Hud_UpdateEquippedItem();
            death_var5 = 0; death_var4 = 0;
            main_module_index = 8; submodule_index = 0; subsubmodule_index = 0;
            return;
        }
        if (!GameHost.InHomeWorld(savegame_is_darkworld))   // port: inverted, the light world (Rom.py 0x0280A6, "spawn logic")
        {
            if (player_is_indoors != 0) { LoadDungeonRoomRebuildHUD(); return; }
            Hud.Hud_SearchForEquippedItem(); Hud.Hud_Rebuild(); Hud.Hud_UpdateEquippedItem();
            death_var5 = 0; dungeon_room_index = 32;
            main_module_index = 8; submodule_index = 0; subsubmodule_index = 0; death_var4 = 0;
        }
        else
        {
            if (mosaic_level != 0 || (death_var5 != 0 && death_var4 == 0) ||
                !GameHost.StoryAnswer(GameHost.kStorySpawnMenu, !(sram_progress_indicator < 2 || which_starting_point == 5)))
            { LoadDungeonRoomRebuildHUD(); return; }
            dialogue_message_index = (ushort)(link_item_mirror == 2 ? 0x185 : 0x184);
            if (!GameHost.Story.HasSpawnBox)   // port: four places, the mods' box instead (Module1B_SpawnSelect)
                Main_ShowTextMessage();
            Dungeon.LoadPalettes();
            INIDISP_copy = 15; TM_copy = 4; TS_copy = 0; main_module_index = 27;
        }
    }

    // --- Module17_SaveAndQuit ---
    public static void Module17_SaveAndQuit()
    {
        if (GameFaults.Corrected(GameFaults.LedgeJumpKept)) about_to_jump_off_ledge = 0;
        switch (submodule_index)
        {
            case 0: submodule_index++; goto case 1;
            case 1:
                byte v = INIDISP_copy; v--; INIDISP_copy = v;
                if (v == 0) { MOSAIC_copy = 15; subsubmodule_index = 1; Messaging.Death_Func15(false); }
                break;
        }
        Sprite.Sprite_Main(); PlayerOam.LinkOam_Main();
    }

    // --- WallMaster_SendPlayerToLastEntrance ---
    public static void WallMaster_SendPlayerToLastEntrance()
    {
        Dungeon.SaveDungeonKeys(); Dungeon.Dungeon_FlagRoomData_Quadrants();
        Sprite.ResetAll();
        death_var4 = 0; main_module_index = 17; submodule_index = 0;
        nmi_load_bg_from_vram = 0;
        Player.ResetSomeThingsAfterDeath(17);
    }

    // --- GetRandomNumber ---
    public static byte GetRandomNumber()
    {
        byte t = (byte)(g_ram[0xFA1] + frame_counter);
        t = (byte)(((t & 1) != 0) ? (t >> 1) : ((t >> 1) ^ 0xb8));
        g_ram[0xFA1] = t;
        return t;
    }

    // --- SFX Pan functions ---
    public static byte Link_CalculateSfxPan() => CalculateSfxPan(link_x_coord);

    public static byte Sprite_CalculateSfxPan(int k) => CalculateSfxPan(Sprite.Sprite_GetX(k));

    public static byte CalculateSfxPan(ushort x)
    {
        ReadOnlySpan<byte> kPanTable = [0, 0x80, 0x40];
        int o = 0;
        int diff = (ushort)(x - BG2HOFS_copy2 - 80);
        if (diff >= 80) o = 1 + ((short)(x - BG2HOFS_copy2 - 80) >= 0 ? 1 : 0);
        return kPanTable[o];
    }

    public static byte CalculateSfxPan_Arbitrary(byte a)
    {
        ReadOnlySpan<byte> kTorchPans = [0x80, 0x80, 0x80, 0, 0, 0x40, 0x40, 0x40];
        return kTorchPans[((a - (byte)BG2HOFS_copy2) >> 5) & 7];
    }

    public static void SpriteSfx_QueueSfx1WithPan(int k, byte a) { if (sound_effect_ambient == 0) sound_effect_ambient = (byte)(a | Sprite_CalculateSfxPan(k)); }
    public static void SpriteSfx_QueueSfx2WithPan(int k, byte a) { if (sound_effect_1 == 0) sound_effect_1 = (byte)(a | Sprite_CalculateSfxPan(k)); }
    public static void SpriteSfx_QueueSfx3WithPan(int k, byte a) { if (sound_effect_2 == 0) sound_effect_2 = (byte)(a | Sprite_CalculateSfxPan(k)); }

    // --- Init_LoadDefaultTileAttr ---
    public static void Init_LoadDefaultTileAttr()
    {
        Array.Copy(kDungeon_DefaultAttr, 0, g_ram, attributes_for_tile_offset, 0x140);
        Array.Copy(kDungeon_DefaultAttr, 0x140, g_ram, attributes_for_tile_offset + 0x1c0, 64);
    }

    // --- Main_ShowTextMessage ---
    public static void Main_ShowTextMessage()
    {
        if (main_module_index != 14)
        {
            g_ram[0x223] = 0;
            messaging_module = 0;
            submodule_index = 2;
            saved_module_for_menu = main_module_index;
            main_module_index = 14;
        }
    }

    // --- HandleItemTileAction_Overworld ---
    public static byte HandleItemTileAction_Overworld(ushort x, ushort y)
    {
        if (player_is_indoors != 0) return Dungeon.HandleItemTileAction_Dungeon(x, y);
        else return Overworld.ToolAndTileInteraction(x, y);
    }

    // --- TriforceRoom_LinkApproachTriforce ---
    public static void TriforceRoom_LinkApproachTriforce()
    {
        byte y = (byte)link_y_coord;
        if (y < 152)
        {
            link_animation_steps = 0; link_direction = 0; link_direction_last = 0;
            byte timer = link_delay_timer_spin_attack; timer--;
            link_delay_timer_spin_attack = timer;
            if (timer == 0) { link_pose_for_item = 2; subsubmodule_index++; }
        }
        else
        {
            if (y < 169) link_speed_setting = 0x14;
            link_direction = 8; link_direction_last = 8;
            link_direction_facing = 0; link_delay_timer_spin_attack = 64;
        }
    }

    // --- Dungeon_LightTorch ---
    public static void Dungeon_LightTorch()
    {
        byte b333 = g_ram[0x333];
        if ((b333 & 0xf0) != 0xc0) { g_ram[0x333] = 0; return; }
        byte r8val = (byte)(RoomStore.RoomByte(dungeon_room_index, 0) ? 0x80 : 0xc0);
        int torch = ObjectSlots.Torch(b333);
        int i = torch + (dung_index_of_torches_start >> 1);
        ushort tilemapPos = Get_dung_object_tilemap_pos(i);
        if ((tilemapPos & 0x8000) != 0) return;
        tilemapPos |= 0x8000;
        Set_dung_object_tilemap_pos(i, tilemapPos);
        ushort opos = Get_dung_object_pos_in_objdata(i);
        if (r8val == 0)
            BitConverter.TryWriteBytes(g_ram.AsSpan(dung_torch_data_offset + opos * 2), tilemapPos);
        ushort x = (ushort)(tilemapPos & 0x3fff);
        RoomDraw_AdjustTorchLightingChange(x, 0xeca, x);
        GameHost.Events.OnTorchChanged((link_x_coord & 0xfe00) + ((x & 0x7e) << 2), (link_y_coord & 0xfe00) + ((x & 0x1f80) >> 4), true);   // port: mods
        sound_effect_1 = (byte)(42 | CalculateSfxPan_Arbitrary((byte)((x & 0x7f) * 2)));
        nmi_copy_packets_flag = 1;
        if (dung_want_lights_out != 0)
        {
            byte numLit = dung_num_lit_torches; numLit++;
            dung_num_lit_torches = numLit;
            if ((byte)(numLit - 1) < 3)
            {
                TS_copy = 0;
                overworld_fixed_color_plusminus = Dungeon.RoomDarkness(numLit);
                submodule_index = 10; subsubmodule_index = 0;
            }
        }
        Set_dung_torch_timers(torch, r8val);
        g_ram[0x333] = 0;
    }

    // --- RoomDraw_AdjustTorchLightingChange ---
    public static void RoomDraw_AdjustTorchLightingChange(ushort x, ushort y, ushort r8)
    {
        byte[] ptr = Assets.kPredefinedTileData_Ptr;
        int srcOff = Assets.kPredefinedTileData_Offset + (y >> 1) * 2;
        int xh = x >> 1;
        int owBase = overworld_tileattr_offset;
        BitConverter.TryWriteBytes(g_ram.AsSpan(owBase + xh * 2), BitConverter.ToUInt16(ptr, srcOff + 0));
        BitConverter.TryWriteBytes(g_ram.AsSpan(owBase + (xh + 64) * 2), BitConverter.ToUInt16(ptr, srcOff + 2));
        BitConverter.TryWriteBytes(g_ram.AsSpan(owBase + (xh + 1) * 2), BitConverter.ToUInt16(ptr, srcOff + 4));
        BitConverter.TryWriteBytes(g_ram.AsSpan(owBase + (xh + 65) * 2), BitConverter.ToUInt16(ptr, srcOff + 6));
        Dungeon_PrepOverlayDma_nextPrep(0, r8);
    }

    public static int Dungeon_PrepOverlayDma_nextPrep(int dst, ushort r8)
    {
        ushort r6 = (ushort)(0x880 + ((r8 & 0x3f) >= 0x3a ? 1 : 0));
        return Dungeon_PrepOverlayDma_watergate(dst, r8, r6, 4);
    }

    public static int Dungeon_PrepOverlayDma_watergate(int dst, ushort r8, ushort r6, int loops)
    {
        int vtb = vram_upload_tile_buf_offset;
        int owBase = overworld_tileattr_offset;
        for (int k = 0; k < loops; k++)
        {
            int xIdx = r8 >> 1;
            ushort vAddr = (ushort)(((r8 & 0x40) << 4) | ((r8 & 0x303f) >> 1) | ((r8 & 0xf80) >> 2));
            BitConverter.TryWriteBytes(g_ram.AsSpan(vtb + dst * 2), vAddr);
            BitConverter.TryWriteBytes(g_ram.AsSpan(vtb + (dst + 1) * 2), r6);
            BitConverter.TryWriteBytes(g_ram.AsSpan(vtb + (dst + 2) * 2), BitConverter.ToUInt16(g_ram, owBase + xIdx * 2));
            if ((r6 & 1) == 0)
            {
                BitConverter.TryWriteBytes(g_ram.AsSpan(vtb + (dst + 3) * 2), BitConverter.ToUInt16(g_ram, owBase + (xIdx + 1) * 2));
                BitConverter.TryWriteBytes(g_ram.AsSpan(vtb + (dst + 4) * 2), BitConverter.ToUInt16(g_ram, owBase + (xIdx + 2) * 2));
                BitConverter.TryWriteBytes(g_ram.AsSpan(vtb + (dst + 5) * 2), BitConverter.ToUInt16(g_ram, owBase + (xIdx + 3) * 2));
                r8 += 128;
            }
            else
            {
                BitConverter.TryWriteBytes(g_ram.AsSpan(vtb + (dst + 3) * 2), BitConverter.ToUInt16(g_ram, owBase + (xIdx + 64) * 2));
                BitConverter.TryWriteBytes(g_ram.AsSpan(vtb + (dst + 4) * 2), BitConverter.ToUInt16(g_ram, owBase + (xIdx + 128) * 2));
                BitConverter.TryWriteBytes(g_ram.AsSpan(vtb + (dst + 5) * 2), BitConverter.ToUInt16(g_ram, owBase + (xIdx + 192) * 2));
                r8 += 2;
            }
            dst += 6;
        }
        BitConverter.TryWriteBytes(g_ram.AsSpan(vtb + dst * 2), (ushort)0xffff);
        return dst;
    }

    // --- NMI_PrepareSprites ---
    public static void NMI_PrepareSprites()
    {
        for (int i = 0; i < 32; i++)
        {
            g_ram[extended_oam_offset + i] = (byte)(
                g_ram[bytewise_extended_oam_offset + 3 + 4 * i] << 6 |
                g_ram[bytewise_extended_oam_offset + 2 + 4 * i] << 4 |
                g_ram[bytewise_extended_oam_offset + 1 + 4 * i] << 2 |
                g_ram[bytewise_extended_oam_offset + 0 + 4 * i]);
        }

        dma_source_addr_3 = kLinkDmaSources1[link_dma_graphics_index >> 1];
        dma_source_addr_0 = (ushort)(dma_source_addr_3 + 0x200);
        dma_source_addr_4 = kLinkDmaSources2[link_dma_graphics_index >> 1];
        dma_source_addr_1 = (ushort)(dma_source_addr_4 + 0x200);
        dma_source_addr_5 = kLinkDmaSources3[link_dma_var1 >> 1];
        dma_source_addr_2 = kLinkDmaSources3[link_dma_var2 >> 1];
        dma_source_addr_6 = kLinkDmaSources4[link_dma_var3 >> 1];
        dma_source_addr_11 = (ushort)(dma_source_addr_6 + 0x180);
        if (link_dma_var4 == 0x8b) dma_source_addr_7 = 0xe099;
        else dma_source_addr_7 = kLinkDmaSources5[link_dma_var4 >> 1];
        dma_source_addr_12 = (ushort)(dma_source_addr_7 + 0xc0);
        int j = (link_dma_var5 & 0xf8) >> 3;
        dma_source_addr_8 = kLinkDmaSources6[link_dma_var5];
        dma_source_addr_13 = (ushort)(dma_source_addr_8 + kLinkDmaSources7[j]);
        dma_source_addr_10 = kLinkDmaSources8[pushedblocks_some_index & 3];
        dma_source_addr_15 = (ushort)(dma_source_addr_10 + 0x100);

        ushort bgAnim = bg_tile_animation_countdown; bgAnim--;
        bg_tile_animation_countdown = bgAnim;
        if (bgAnim == 0)
        {
            byte ovByte = g_ram[0x8C];
            bg_tile_animation_countdown = (ushort)((ovByte == 0xb5 || ovByte == 0xbc) ? 0x17 : 9);
            ushort t = (ushort)(word_7EC00F + 0x400);
            if (t == 0xc00) t = 0;
            word_7EC00F = t;
            animated_tile_data_src = (ushort)(0xa680 + word_7EC00F);
        }

        ushort w13 = word_7EC013; w13--;
        word_7EC013 = w13;
        if (w13 == 0)
        {
            int t = word_7EC015 + 2;
            if (t == 12) t = 0;
            word_7EC015 = (ushort)t;
            word_7EC013 = kLinkDmaCtrs0[t >> 1];
            dma_source_addr_9 = (ushort)(kLinkDmaSources9[t >> 1] + 0xb280);
            dma_source_addr_14 = (ushort)(dma_source_addr_9 + 0x60);
        }

        dma_source_addr_16 = (ushort)(0xB940 + dma_var6 * 2);
        dma_source_addr_18 = (ushort)(dma_source_addr_16 + 0x200);
        dma_source_addr_17 = (ushort)(0xB940 + dma_var7 * 2);
        dma_source_addr_19 = (ushort)(dma_source_addr_17 + 0x200);
        dma_source_addr_20 = (ushort)(0xB540 + flag_travel_bird * 2);
        dma_source_addr_21 = (ushort)(dma_source_addr_20 + 0x200);
    }

    // --- AncillaAdd_ItemReceipt ---
    public static void AncillaAdd_ItemReceipt(byte ain, byte yin, int chest_pos)
    {
        int ancilla = Ancilla.Ancilla_AddAncilla(ain, yin);
        if (ancilla < 0) ancilla = ItemReceipts.MakeRoom(ain, yin);   // port: the item is never lost
        if (ancilla < 0) return;

        flag_is_link_immobilized = (byte)(link_receiveitem_index == 0x20 ? 2 : 1);
        int j = link_receiveitem_index;
        if (j == 0) g_ram[kMemoryLocationToGiveItemTo[4]] = (byte)kValueToGiveItemTo[0];

        sbyte v = kValueToGiveItemTo[j];
        int memLoc = kMemoryLocationToGiveItemTo[j];
        if (v >= 0) g_ram[memLoc] = (byte)v;
        if (j == 0x12 && player_is_indoors != 0)
            Hud.Hud_RestoreTorchBackground();   // port: the lamp got in a dark room lights it at once (the game: from the next room)

        if (j == 0x1f) link_is_bunny = 0;
        else if (j == 0x4b || j == 0x1e) link_ability_flags |= (byte)(j == 0x4b ? 4 : 2);

        byte t = 0;
        if (j == 0x1b || j == 0x1c) { LoadGfx.Palette_UpdateGlovesColor(); }
        else if (j == 0x37 || j == 0x38 || j == 0x39)
        {
            t = j == 0x37 ? (byte)4 : j == 0x38 ? (byte)1 : (byte)2;
            g_ram[memLoc] |= t;
            if (GameHost.Story.GameWritesEvent(GameHost.kEvPendantGot) && (g_ram[memLoc] & 7) == 7) savegame_map_icons_indicator = 4;   // port: story event (mods)
            overworld_map_state++;
        }
        else if (j == 0x22) { if (g_ram[memLoc] == 0) g_ram[memLoc] = 1; }
        else if ((j == 0x25 || j == 0x32 || j == 0x33) && DungeonStore.IsMod(g_ram[0x40C]))
        {
            DungeonStore.Give(g_ram[0x40C], DungeonStore.ItemOfReceipt(j));   // port: a mod's dungeon
        }
        else if (j == 0x25 || j == 0x32 || j == 0x33)
        {
            ushort wv = BitConverter.ToUInt16(g_ram, memLoc);
            wv |= (ushort)(0x8000 >> (g_ram[0x40C] >> 1));
            BitConverter.TryWriteBytes(g_ram.AsSpan(memLoc), wv);
        }
        else if (j == 0x3e) { if ((link_state_bits & 0x80) != 0) link_picking_throw_state = 2; }
        else if (j == 0x20)
        {
            overworld_map_state++;
            for (int ii = 4; ii >= 0; ii--)
            {
                byte atype = ancilla_type[ii];
                if (atype == 7 || atype == 0x2c) { ancilla_type[ii] = 0; link_state_bits = 0; link_picking_throw_state = 0; }
            }
            if (link_cape_mode != 0)
            {
                link_bunny_transform_timer = 32; link_disable_sprite_damage = 0; link_cape_mode = 0;
                Ancilla.AncillaAdd_CapePoof(0x23, 4);
                sound_effect_1 = (byte)(0x15 | Link_CalculateSfxPan());
            }
        }
        else if (j == 0x29) { if (link_item_mushroom != 2 || ParallelWorlds.Of123) { g_ram[memLoc] = 1; Hud.Hud_RefreshIcon(); } }
        else if (j == 0x24 || (item_receipt_method != 2 && (j == 0x27 || j == 0x28 || j == 0x31)))
        {
            t = j == 0x24 ? (byte)1 : j == 0x28 ? (byte)3 : j == 0x31 ? (byte)10 : (byte)1; g_ram[memLoc] += t; if (g_ram[memLoc] > 99) g_ram[memLoc] = 99; Hud.Hud_RefreshIcon();
            if (j == 0x24 && GameHost.Items.UniversalKeys && cur_palace_index_x2 == 0xff)
                Set_link_keys_earned_per_dungeon(0, link_num_keys);   // port: a universal key found outside the dungeons kept
        }
        else if (j == 0x17) { g_ram[memLoc] = (byte)((g_ram[memLoc] + 1) & 3); sound_effect_2 = (byte)(0x2d | Link_CalculateSfxPan()); }
        else if (j == ParallelWorlds.MasterSword) { Overworld.SetSongList(); }
        else { ItemReceipt_GiveBottledItem((byte)j); }

        byte gfx = kReceiveItemGfx[j];
        if (gfx == 0xff) gfx = 0;
        else if (gfx == 0x20 || gfx == 0x2d || gfx == 0x2e) { LoadGfx.DecompressShieldGraphics(); LoadGfx.Palette_Load_Shield(); }
        LoadGfx.DecodeAnimatedSpriteTile_variable(gfx);
        if ((gfx == 6 || gfx == 0x18) && j != 0) { LoadGfx.DecompressSwordGraphics(); LoadGfx.Palette_Load_Sword(); }

        ancilla_item_to_link[ancilla] = (byte)j;
        ancilla_arr1[ancilla] = 0;
        // port: GameFaults.CeremonyFollowsSword: the light, the music and the woods' mist are the pedestal's, whatever it gives
        bool ceremony = GameFaults.Corrected(GameFaults.CeremonyFollowsSword)
            ? player_is_indoors == 0 && (byte)overworld_screen_index == 0x80 && (byte)overlay_index == 0x97 : j == ParallelWorlds.MasterSword;
        if (ceremony && item_receipt_method != 2)
        {
            ancilla_timer[ancilla] = 160; submodule_index = 43;
            g_ram[0xC007] = 0; Ancilla.AncillaAdd_MSCutscene(0x35, 4);
            ancilla_arr3[ancilla] = 2;
        }
        else { ancilla_arr3[ancilla] = 9; }
        ancilla_arr4[ancilla] = 5;
        ancilla_step[ancilla] = item_receipt_method;
        bool prize = j == 0x20 || j == 0x37 || j == 0x38 || j == 0x39 || HeldItem.DungeonPrize && j != 0x26;   // port: a mod's own prize too
        ancilla_aux_timer[ancilla] = prize ? (byte)0x68 : j == 0x26 ? (byte)0x2 : (byte)(item_receipt_method != 0 ? 0x38 : 0x60);

        int rx, ry;
        if (item_receipt_method == 1)
        {
            ry = (chest_pos & 0x1f80) >> 4; rx = (chest_pos & 0x7e) << 2;
            ry += dung_loade_bgoffs_v_copy & ~0xff; rx += dung_loade_bgoffs_h_copy & ~0xff;
            ry += kReceiveItem_Tab2[j]; rx += kReceiveItem_Tab3[j];
        }
        else
        {
            if (ancilla_step[ancilla] == 0 && j == ParallelWorlds.MasterSword) sound_effect_1 = (byte)(Link_CalculateSfxPan() | 0x2c);
            else if (prize) music_control = (byte)(Link_CalculateSfxPan() | 0x13);
            else if (j != 0x3e && j != 0x17) sound_effect_2 = (byte)(Link_CalculateSfxPan() | 0xf);
            int method = item_receipt_method == 3 ? 0 : item_receipt_method;
            rx = (method != 0) ? kReceiveItem_Tab3[j] : (kReceiveItem_Tab1[j] == 0) ? 10 : (j == 0x20) ? 0 : 6;
            rx += link_x_coord;
            ry = method != 0 ? kReceiveItem_Tab2[j] : -14;
            ry += link_y_coord + (method == 2 ? -8 : 0);
        }
        Ancilla.Ancilla_SetXY(ancilla, rx, ry);
    }

    public static void ItemReceipt_GiveBottledItem(byte item)
    {
        ReadOnlySpan<byte> kBottleList = [0x16, 0x2b, 0x2c, 0x2d, 0x3d, 0x3c, 0x48];
        ReadOnlySpan<byte> kPotionList = [0x2e, 0x2f, 0x30, 0xff, 0xe];
        int j = Util.FindInByteArray(kBottleList, item, 7);
        if (j >= 0) { for (int i = 0; i < 4; i++) if (g_ram[link_bottle_info_offset + i] < 2) { g_ram[link_bottle_info_offset + i] = (byte)(j + 2); return; } }
        j = Util.FindInByteArray(kPotionList, item, 5);
        if (j >= 0) { for (int i = 0; i < 4; i++) if (g_ram[link_bottle_info_offset + i] == 2) { g_ram[link_bottle_info_offset + i] = (byte)(j + 3); return; } }
    }
}
