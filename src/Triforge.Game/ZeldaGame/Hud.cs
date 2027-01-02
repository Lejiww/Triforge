using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.Features;

namespace Triforge.ZeldaGame;

public static partial class Hud
{
    // --- Constants ---
    private const int kNewStyleInventory = 0;
    private static int kHudItemCount => kNewStyleInventory != 0 || PwMenu ? 24 : 20;
    private static int kHudItemsPerRow => kNewStyleInventory != 0 || PwMenu ? 6 : 5;

    private const int kHudItem_Bombs = 4;
    private const int kHudItem_Mushroom = 5;
    private const int kHudItem_Hammer = 12;
    internal const int kHudItem_Flute = 13;
    private const int kHudItem_BookMudora = 15;
    private const int kHudItem_BottleOld = 16;
    private const int kHudItem_Shovel = 16;
    internal const int kHudItem_Bottle1 = 21;
    private const int kHudItem_Bottle2 = 22;
    private const int kHudItem_Bottle3 = 23;
    private const int kHudItem_Bottle4 = 24;

    // Joypad constants
    private const byte kJoypadH_Start = 0x10;
    private const byte kJoypadH_Select = 0x20;
    private const byte kJoypadH_Y = 0x40;
    private const byte kJoypadH_B = 0x80;
    private const byte kJoypadH_Up = 0x08;
    private const byte kJoypadH_Down = 0x04;
    private const byte kJoypadH_Left = 0x02;
    private const byte kJoypadH_Right = 0x01;

    private const byte kJoypadL_A = 0x80;
    internal const byte kJoypadL_X = 0x40;
    internal const byte kJoypadL_L = 0x20;
    internal const byte kJoypadL_R = 0x10;

    private static bool sign8(int v) => (v & 0x80) != 0;

    // --- ItemBoxGfx struct ---
    private struct ItemBoxGfx
    {
        public ushort v0, v1, v2, v3;
        public ItemBoxGfx(ushort a, ushort b, ushort c, ushort d) { v0 = a; v1 = b; v2 = c; v3 = d; }
    }

    // HUDXY macro
    private static int HUDXY(int x, int y) => x + y * 32;

    // --- Helper: read/write uvram_screen as ushort array at g_ram+0x1000 ---
    private static ushort uvram_read(int index)
        => BitConverter.ToUInt16(g_ram, 0x1000 + index * 2);
    private static void uvram_write(int index, ushort value)
        => BitConverter.TryWriteBytes(g_ram.AsSpan(0x1000 + index * 2), value);

    // --- Helper: hud_tile_indices_buffer as ushort array at g_ram+0xC700 ---
    private static ushort hud_read(int index)
        => BitConverter.ToUInt16(g_ram, 0xC700 + index * 2);
    private static void hud_write(int index, ushort value)
        => BitConverter.TryWriteBytes(g_ram.AsSpan(0xC700 + index * 2), value);

    // --- Helper: link_bottle_info ---
    private static byte get_link_bottle_info(int i) => g_ram[0xF35C + i];
    private static void set_link_bottle_info(int i, byte v) => g_ram[0xF35C + i] = v;

    // --- Helper: hud_inventory_order at g_ram+0x225 ---
    private static byte get_hud_inventory_order(int i) => g_ram[0x225 + i];
    private static void set_hud_inventory_order(int i, byte v) => g_ram[0x225 + i] = v;

    // --- Helper: hud_cur_item_x / _l / _r ---
    private static byte hud_cur_item_x { get => g_ram[0x656]; set => g_ram[0x656] = value; }
    private static byte hud_cur_item_l { get => g_ram[0x657]; set => g_ram[0x657] = value; }
    private static byte hud_cur_item_r { get => g_ram[0x658]; set => g_ram[0x658] = value; }

    // --- Helper: item from link_item_bow base (0xF340 + offset) ---
    private static byte get_link_item(int offset) => g_ram[0xF340 + offset];

    // --- Lookup tables ---
    public static byte[] kMaxBombsForLevel => VersionTables.Bytes("kMaxBombsForLevel", kMaxBombsForLevel_Own);
    private static readonly byte[] kMaxBombsForLevel_Own = { 10, 15, 20, 25, 30, 35, 40, 50 };
    public static byte[] kMaxArrowsForLevel => VersionTables.Bytes("kMaxArrowsForLevel", kMaxArrowsForLevel_Own);
    private static readonly byte[] kMaxArrowsForLevel_Own = { 30, 35, 40, 45, 50, 55, 60, 70 };
    private static readonly byte[] kMaxHealthForLevel = { 9, 9, 9, 9, 9, 9, 9, 9, 17, 17, 17, 17, 17, 17, 17, 25, 25, 25, 25, 25, 25 };

    private static readonly ushort[] kHudItemInVramPtr_New = {
        (ushort)HUDXY(2,  7), (ushort)HUDXY(5,  7), (ushort)HUDXY(8,  7), (ushort)HUDXY(11,  7), (ushort)HUDXY(14,  7), (ushort)HUDXY(17, 7),
        (ushort)HUDXY(2, 10), (ushort)HUDXY(5, 10), (ushort)HUDXY(8, 10), (ushort)HUDXY(11, 10), (ushort)HUDXY(14, 10), (ushort)HUDXY(17, 10),
        (ushort)HUDXY(2, 13), (ushort)HUDXY(5, 13), (ushort)HUDXY(8, 13), (ushort)HUDXY(11, 13), (ushort)HUDXY(14, 13), (ushort)HUDXY(17, 13),
        (ushort)HUDXY(2, 16), (ushort)HUDXY(5, 16), (ushort)HUDXY(8, 16), (ushort)HUDXY(11, 16), (ushort)HUDXY(14, 16), (ushort)HUDXY(17, 16),
    };

    private static readonly ushort[] kHudItemInVramPtr_Old = {
        (ushort)HUDXY(4,  7), (ushort)HUDXY(7,  7), (ushort)HUDXY(10,  7), (ushort)HUDXY(13,  7), (ushort)HUDXY(16,  7),
        (ushort)HUDXY(4, 10), (ushort)HUDXY(7, 10), (ushort)HUDXY(10, 10), (ushort)HUDXY(13, 10), (ushort)HUDXY(16, 10),
        (ushort)HUDXY(4, 13), (ushort)HUDXY(7, 13), (ushort)HUDXY(10, 13), (ushort)HUDXY(13, 13), (ushort)HUDXY(16, 13),
        (ushort)HUDXY(4, 16), (ushort)HUDXY(7, 16), (ushort)HUDXY(10, 16), (ushort)HUDXY(13, 16), (ushort)HUDXY(16, 16),
    };

    private static ushort[] kHudItemInVramPtr => PwMenu ? PwMenuPlaces : kNewStyleInventory != 0 ? kHudItemInVramPtr_New : kHudItemInVramPtr_Old;

    // --- Item graphics tables ---
    private static readonly ItemBoxGfx[] kHudItemBottles = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x2044, 0x2045, 0x2046, 0x2047),
        new(0x2837, 0x2838, 0x2cc3, 0x2cd3),
        new(0x24d2, 0x64d2, 0x24e2, 0x24e3),
        new(0x3cd2, 0x7cd2, 0x3ce2, 0x3ce3),
        new(0x2cd2, 0x6cd2, 0x2ce2, 0x2ce3),
        new(0x2855, 0x6855, 0x2c57, 0x2c5a),
        new(0x2837, 0x2838, 0x2839, 0x283a),
        new(0x2837, 0x2838, 0x2839, 0x283a),
        new(0x2837, 0x2838, 0x2c39, 0x2c3a),   // port: something a mod put in it (BottleContent.Held), in blue water
    };
    private static readonly ItemBoxGfx[] kHudItemBow = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x28ba, 0x28e9, 0x28e8, 0x28cb),
        new(0x28ba, 0x284a, 0x2849, 0x28cb),
        new(0x28ba, 0x28e9, 0x28e8, 0x28cb),
        new(0x28ba, 0x28bb, 0x24ca, 0x28cb),
    };
    private static readonly ItemBoxGfx[] kHudItemBoomerang = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x2cb8, 0x2cb9, 0x2cf5, 0x2cc9),
        new(0x24b8, 0x24b9, 0x24f5, 0x24c9),
    };
    private static readonly ItemBoxGfx[] kHudItemHookshot = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x24f5, 0x24f6, 0x24c0, 0x24f5),
    };
    private static readonly ItemBoxGfx[] kHudItemBombs = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x2cb2, 0x2cb3, 0x2cc2, 0x6cc2),
    };
    private static readonly ItemBoxGfx[] kHudItemMushroom = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x2444, 0x2445, 0x2446, 0x2447),
        new(0x203b, 0x203c, 0x203d, 0x203e),
    };
    private static readonly ItemBoxGfx[] kHudItemFireRod = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x24b0, 0x24b1, 0x24c0, 0x24c1),
    };
    private static readonly ItemBoxGfx[] kHudItemIceRod = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x2cb0, 0x2cbe, 0x2cc0, 0x2cc1),
    };
    private static readonly ItemBoxGfx[] kHudItemBombos = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x287d, 0x287e, 0xe87e, 0xe87d),
    };
    private static readonly ItemBoxGfx[] kHudItemEther = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x2876, 0x2877, 0xE877, 0xE876),
    };
    private static readonly ItemBoxGfx[] kHudItemQuake = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x2866, 0x2867, 0xE867, 0xE866),
    };
    private static readonly ItemBoxGfx[] kHudItemTorch = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x24bc, 0x24bd, 0x24cc, 0x24cd),
    };
    private static readonly ItemBoxGfx[] kHudItemHammer = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x20b6, 0x20b7, 0x20c6, 0x20c7),
    };
    private static readonly ItemBoxGfx[] kHudItemFlute = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x20d0, 0x20d1, 0x20e0, 0x20e1),
        new(0x2cd4, 0x2cd5, 0x2ce4, 0x2ce5),
        new(0x2cd4, 0x2cd5, 0x2ce4, 0x2ce5),
    };
    private static readonly ItemBoxGfx[] kHudItemBugNet = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x3c40, 0x3c41, 0x2842, 0x3c43),
    };
    private static readonly ItemBoxGfx[] kHudItemBookMudora = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x3ca5, 0x3ca6, 0x3cd8, 0x3cd9),
    };
    private static readonly ItemBoxGfx[] kHudItemCaneSomaria = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x24dc, 0x24dd, 0x24ec, 0x24ed),
    };
    private static readonly ItemBoxGfx[] kHudItemCaneByrna = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x2cdc, 0x2cdd, 0x2cec, 0x2ced),
    };
    private static readonly ItemBoxGfx[] kHudItemCape = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x24b4, 0x24b5, 0x24c4, 0x24c5),
    };
    private static readonly ItemBoxGfx[] kHudItemMirror = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x28de, 0x28df, 0x28ee, 0x28ef),
        new(0x2c62, 0x2c63, 0x2c72, 0x2c73),
        new(0x2886, 0x2887, 0x2888, 0x2889),
    };
    private static readonly ItemBoxGfx[] kHudItemGloves = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x2130, 0x2131, 0x2140, 0x2141),
        new(0x28da, 0x28db, 0x28ea, 0x28eb),
    };
    private static readonly ItemBoxGfx[] kHudItemBoots = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x3429, 0x342a, 0x342b, 0x342c),
    };
    private static readonly ItemBoxGfx[] kHudItemFlippers = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x2c9a, 0x2c9b, 0x2c9d, 0x2c9e),
    };
    private static readonly ItemBoxGfx[] kHudItemMoonPearl = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x2433, 0x2434, 0x2435, 0x2436),
    };
    private static readonly ItemBoxGfx[] kHudItemEmpty = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
    };
    private static readonly ItemBoxGfx[] kHudItemSword = {
        new(0x20f5, 0x20f5, 0x20f5, 0x20f5),
        new(0x2c64, 0x2cce, 0x2c75, 0x3d25),
        new(0x2c8a, 0x2c65, 0x2474, 0x3d26),
        new(0x248a, 0x2465, 0x3c74, 0x2d48),
        new(0x288a, 0x2865, 0x2c74, 0x2d39),
    };
    private static readonly ItemBoxGfx[] kHudItemShield = {
        new(0x24f5, 0x24f5, 0x24f5, 0x24f5),
        new(0x2cfd, 0x6cfd, 0x2cfe, 0x6cfe),
        new(0x34ff, 0x74ff, 0x349f, 0x749f),
        new(0x2880, 0x2881, 0x288d, 0x288e),
    };
    private static readonly ItemBoxGfx[] kHudItemArmor = {
        new(0x3c68, 0x7c68, 0x3c78, 0x7c78),
        new(0x2c68, 0x6c68, 0x2c78, 0x6c78),
        new(0x2468, 0x6468, 0x2478, 0x6478),
    };

    private static readonly ItemBoxGfx[][] kHudItemBoxGfxPtrs = {
        kHudItemBow,          // 1
        kHudItemBoomerang,    // 2
        kHudItemHookshot,     // 3
        kHudItemBombs,        // 4
        kHudItemMushroom,     // 5
        kHudItemFireRod,      // 6
        kHudItemIceRod,       // 7
        kHudItemBombos,       // 8
        kHudItemEther,        // 9
        kHudItemQuake,        // 10
        kHudItemTorch,        // 11
        kHudItemHammer,       // 12
        kHudItemFlute,        // 13
        kHudItemBugNet,       // 14
        kHudItemBookMudora,   // 15
        kHudItemBottles,      // 16
        kHudItemCaneSomaria,  // 17
        kHudItemCaneByrna,    // 18
        kHudItemCape,         // 19
        kHudItemMirror,       // 20
        kHudItemGloves,       // 21 (ability)
        kHudItemBoots,        // 22 (ability)
        kHudItemFlippers,     // 23 (ability)
        kHudItemMoonPearl,    // 24 (ability)
        kHudItemEmpty,        // 25
        kHudItemSword,        // 26
        kHudItemShield,       // 27
        kHudItemArmor,        // 28
        kHudItemBottles,      // 29 (bottle dup)
        kHudItemBottles,      // 30 (bottle dup)
        kHudItemBottles,      // 31 (bottle dup)
        kHudItemBottles,      // 32 (bottle dup)
    };

    private static readonly ushort[,] kUpdateMagicPowerTilemap = {
        {0x3cf5, 0x3cf5, 0x3cf5, 0x3cf5},
        {0x3cf5, 0x3cf5, 0x3cf5, 0x3c5f},
        {0x3cf5, 0x3cf5, 0x3cf5, 0x3c4c},
        {0x3cf5, 0x3cf5, 0x3cf5, 0x3c4d},
        {0x3cf5, 0x3cf5, 0x3cf5, 0x3c4e},
        {0x3cf5, 0x3cf5, 0x3c5f, 0x3c5e},
        {0x3cf5, 0x3cf5, 0x3c4c, 0x3c5e},
        {0x3cf5, 0x3cf5, 0x3c4d, 0x3c5e},
        {0x3cf5, 0x3cf5, 0x3c4e, 0x3c5e},
        {0x3cf5, 0x3c5f, 0x3c5e, 0x3c5e},
        {0x3cf5, 0x3c4c, 0x3c5e, 0x3c5e},
        {0x3cf5, 0x3c4d, 0x3c5e, 0x3c5e},
        {0x3cf5, 0x3c4e, 0x3c5e, 0x3c5e},
        {0x3c5f, 0x3c5e, 0x3c5e, 0x3c5e},
        {0x3c4c, 0x3c5e, 0x3c5e, 0x3c5e},
        {0x3c4d, 0x3c5e, 0x3c5e, 0x3c5e},
        {0x3c4e, 0x3c5e, 0x3c5e, 0x3c5e},
    };

    private static readonly ushort[] kDungFloorIndicator_Gfx0 = { 0x2508, 0x2509, 0x2509, 0x250a, 0x250b, 0x250c, 0x250d, 0x251d, 0xe51c, 0x250e, 0x7f };
    private static readonly ushort[] kDungFloorIndicator_Gfx1 = { 0x2518, 0x2519, 0xa509, 0x251a, 0x251b, 0x251c, 0x2518, 0xa51d, 0xe50c, 0xa50e, 0x7f };

    private static readonly byte[] kSwitchLR_palettes = { 7, 3, 4, 4 };

    // ============================================================
    // Draw helpers
    // ============================================================

    private static void Hud_DrawItem(int dstIdx, ItemBoxGfx src)
    {
        uvram_write(dstIdx, src.v0);
        uvram_write(dstIdx + 1, src.v1);
        uvram_write(dstIdx + 32, src.v2);
        uvram_write(dstIdx + 33, src.v3);
    }

    private static void Hud_DrawItem_Hud(int dstIdx, ItemBoxGfx src)
    {
        hud_write(dstIdx, src.v0);
        hud_write(dstIdx + 1, src.v1);
        hud_write(dstIdx + 32, src.v2);
        hud_write(dstIdx + 33, src.v3);
    }

    private static void Hud_DrawNxN(int dstIdx, ushort[] src, int srcOffset, int w, int h)
    {
        int si = srcOffset;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
                uvram_write(dstIdx + x, src[si + x]);
            dstIdx += 32;
            si += w;
        }
    }

    private static void Hud_Copy2x2(int dstIdx, int srcIdx)
    {
        uvram_write(dstIdx, uvram_read(srcIdx));
        uvram_write(dstIdx + 1, uvram_read(srcIdx + 1));
        uvram_write(dstIdx + 32, uvram_read(srcIdx + 32));
        uvram_write(dstIdx + 33, uvram_read(srcIdx + 33));
    }

    internal static void Hud_DrawBox(int baseIdx, int x1, int y1, int x2, int y2, byte palette)
    {
        Hud_DrawBoxBorder(baseIdx, x1, y1, x2, y2, palette);
        for (int y = y1 + 1; y < y2; y++)
            for (int x = x1 + 1; x < x2; x++)
                uvram_write(baseIdx + HUDXY(x, y), 0x24F5);
    }

    /// <summary>Hud_DrawBox's corners and sides only (port: split so that a version drawing its words before its
    /// border draws the same).</summary>
    private static void Hud_DrawBoxBorder(int baseIdx, int x1, int y1, int x2, int y2, byte palette)
    {
        ushort t;
        int pp = palette << 10;

        t = (ushort)(0x20fb | pp);
        uvram_write(baseIdx + HUDXY(x1, y1), t);
        uvram_write(baseIdx + HUDXY(x2, y1), (ushort)(t + 0x4000));
        uvram_write(baseIdx + HUDXY(x1, y2), (ushort)(t + 0x8000));
        uvram_write(baseIdx + HUDXY(x2, y2), (ushort)(t + 0xc000));

        t = (ushort)(0x20fc | pp);
        for (int y = y1 + 1; y < y2; y++)
        {
            uvram_write(baseIdx + HUDXY(x1, y), t);
            uvram_write(baseIdx + HUDXY(x2, y), (ushort)(t + 0x4000));
        }

        t = (ushort)(0x20f9 | pp);
        for (int x = x1 + 1; x < x2; x++)
        {
            uvram_write(baseIdx + HUDXY(x, y1), t);
            uvram_write(baseIdx + HUDXY(x, y2), (ushort)(t + 0x8000));
        }
    }

    private static void Hud_DrawFlashingCircle(int p, byte palette)
    {
        int pp = palette << 10;
        uvram_write(p + HUDXY(0, -1), (ushort)(pp | 0x2061));
        uvram_write(p + HUDXY(1, -1), (ushort)(pp | 0x2061 | 0x4000));
        uvram_write(p + HUDXY(-1, 0), (ushort)(pp | 0x2070));
        uvram_write(p + HUDXY(2, 0), (ushort)(pp | 0x2070 | 0x4000));
        uvram_write(p + HUDXY(-1, 1), (ushort)(pp | 0xa070));
        uvram_write(p + HUDXY(2, 1), (ushort)(pp | 0xa070 | 0x4000));
        uvram_write(p + HUDXY(0, 2), (ushort)(pp | 0xa061));
        uvram_write(p + HUDXY(1, 2), (ushort)(pp | 0xa061 | 0x4000));
        uvram_write(p + HUDXY(-1, -1), (ushort)(pp | 0x2060));
        uvram_write(p + HUDXY(2, -1), (ushort)(pp | 0x2060 | 0x4000));
        uvram_write(p + HUDXY(2, 2), (ushort)(pp | 0x2060 | 0xC000));
        uvram_write(p + HUDXY(-1, 2), (ushort)(pp | 0x2060 | 0x8000));
    }

    private static void DrawHudComponents(int dstIdx, ReadOnlySpan<ushort> src, int w, int h)
    {
        int si = 0;
        for (int row = 0; row < h; row++)
        {
            for (int x = 0; x < w; x++)
                hud_write(dstIdx + x, src[si + x]);
            dstIdx += 32;
            si += w;
        }
    }

    // ============================================================
    // Public API
    // ============================================================

    public static void RefreshIcon()
    {
        Hud_RefreshIcon();
    }

    public static void Rebuild()
    {
        Hud_Rebuild();
    }

    public static void RebuildIndoor()
    {
        Hud_RebuildIndoor();
    }

    public static void SearchForEquippedItem()
    {
        Hud_SearchForEquippedItem();
    }

    public static void UpdateEquippedItem()
    {
        Hud_UpdateEquippedItem();
    }

    public static bool RefillMagicPower()
    {
        return Hud_RefillMagicPower();
    }

    public static bool RefillHealth()
    {
        return Hud_RefillHealth();
    }

    public static void RefillLogic()
    {
        Hud_RefillLogic();
    }

    public static void RenderText()
    {
        Messaging.RenderText();
    }

    // ============================================================
    // Internal functions
    // ============================================================

    public static void Hud_RefreshIcon()
    {
        Hud_SearchForEquippedItem();
        Hud_UpdateHud();
        Hud_Rebuild();
        overworld_map_state = 0;
    }

    public static byte CheckPalaceItemPosession()
    {
        switch (cur_palace_index_x2 >> 1)
        {
            case 2: return (byte)(link_item_bow != 0 ? 1 : 0);
            case 3: return (byte)(link_item_gloves != 0 ? 1 : 0);
            case 5: return (byte)(link_item_hookshot != 0 ? 1 : 0);
            case 6: return (byte)(link_item_hammer != 0 ? 1 : 0);
            case 7: return (byte)(link_item_cane_somaria != 0 ? 1 : 0);
            case 8: return (byte)(link_item_fire_rod != 0 ? 1 : 0);
            case 9: return (byte)(link_armor != 0 ? 1 : 0);
            case 10: return (byte)(link_item_moon_pearl != 0 ? 1 : 0);
            case 11: return (byte)(link_item_gloves != 1 ? 1 : 0);
            case 12: return (byte)(link_shield_type == 3 ? 1 : 0);
            case 13: return (byte)(link_armor == 2 ? 1 : 0);
            default: return 0;
        }
    }

    private static int Hud_GetItemPosition(int item)
    {
        if (item <= 0)
            return -1;
        item = PlaceOf((byte)item);
        if (get_hud_inventory_order(0) != 0)
        {
            int i = 0;
            for (; i < kHudItemCount - 1 && get_hud_inventory_order(i) != item; i++) { }
            return i;
        }
        else
        {
            return item != 0 ? item - 1 : item;
        }
    }

    // uint8 *item pointers to hud_cur_item / hud_cur_item_x / _l / _r are WRAM byte addresses.
    private static byte GetItemByIndex(int item_p) => g_ram[item_p];

    private static void SetItemByIndex(int item_p, byte val) => g_ram[item_p] = val;

    private static void Hud_GotoPrevItem(int itemIdx, byte first_item_index)
    {
        byte item = PlaceOf(GetItemByIndex(itemIdx));
        if (get_hud_inventory_order(0) != 0)
        {
            int pos = Hud_GetItemPosition(item);
            item = (pos == 0 && first_item_index == 0) ? (byte)0 :
                get_hud_inventory_order((pos <= 0 ? kHudItemCount : pos) - 1);
        }
        else
        {
            item = (item > first_item_index) ? (byte)(item - 1) : (byte)kHudItemCount;
        }
        SetItemByIndex(itemIdx, item);
    }

    private static void Hud_GotoNextItem(int itemIdx, byte first_item_index)
    {
        byte item = PlaceOf(GetItemByIndex(itemIdx));
        if (get_hud_inventory_order(0) != 0)
        {
            int i = Hud_GetItemPosition(item);
            item = get_hud_inventory_order(((uint)i >= kHudItemCount - 1) ? 0 : i + 1);
        }
        else
        {
            item = (item < kHudItemCount) ? (byte)(item + 1) : first_item_index;
        }
        SetItemByIndex(itemIdx, item);
    }

    // the floor's sign, a row lower in the wide status display (0A:FD28)
    private static int FloorSign => PwStatus ? 32 : 0;

    public static void Hud_FloorIndicator()
    {
        ushort a = hud_floor_changed_timer;
        if (a == 0)
        {
            Hud_RemoveSuperBombIndicator();
            return;
        }
        a += 1;
        if (a == 0xc0)
            a = 0;
        // WORD(hud_floor_changed_timer) = a
        BitConverter.TryWriteBytes(g_ram.AsSpan(0x4A0), a);

        // port: the tiles around the floor's number, a version's own where it names its floors its own way (VersionTables)
        ushort[] usa = { 0x251e, 0x251f, 0x2520, 0x250f };
        ushort[] kBase = GameCode.Has(CodeDifference.PalFloorNames) ? VersionTables.Words("kHudFloorIndicator_Base", usa) : usa;   // f2, 134, 132, f4
        hud_write(FloorSign + 0xf2 / 2, kBase[0]);
        hud_write(FloorSign + 0x134 / 2, kBase[1]);
        hud_write(FloorSign + 0x132 / 2, kBase[2]);
        hud_write(FloorSign + 0xf4 / 2, kBase[3]);

        int k = 0, j;

        if (!sign8(dung_cur_floor))
        {
            if (BitConverter.ToUInt16(g_ram, 0xA4) == 0 && RoomStore.Here != 2 && GameHost.StoryAnswer(GameHost.kStoryRain, GameHost.Story.WorldStep() < 2))
                sound_effect_ambient = 3;
            j = dung_cur_floor;
            if (GameCode.Has(CodeDifference.PalFloorNames))
            {
                if (j == 0)
                {
                    Hud_DrawGroundFloorWord();
                    return;
                }
                j--;   // the upper floors from 1
            }
        }
        else
        {
            sound_effect_ambient = 5;
            k++;
            j = dung_cur_floor ^ 0xff;
        }
        if (j >= kDungFloorIndicator_Gfx0.Length)
        {
            Hud_RemoveSuperBombIndicator();   // port: a mod's dungeon higher or deeper than the game has numbers for: none shown
            return;
        }
        hud_write(k + FloorSign + 0xf2 / 2, kDungFloorIndicator_Gfx0[j]);
        hud_write(k + FloorSign + 0x132 / 2, kDungFloorIndicator_Gfx1[j]);
        flag_update_hud_in_nmi++;
    }

    public static void Hud_RemoveSuperBombIndicator()
    {
        hud_write(FloorSign + 0xf2 / 2, 0x7f);
        hud_write(FloorSign + 0x132 / 2, 0x7f);
        hud_write(FloorSign + 0xf4 / 2, 0x7f);
        hud_write(FloorSign + 0x134 / 2, 0x7f);
    }

    public static void Hud_SuperBombIndicator()
    {
        if (super_bomb_indicator_unk1 == 0)
        {
            if (sign8(super_bomb_indicator_unk2))
                goto remove;
            super_bomb_indicator_unk2--;
            super_bomb_indicator_unk1 = 62;
        }
        super_bomb_indicator_unk1--;
        if (sign8(super_bomb_indicator_unk2))
            goto remove;
        goto skip_remove;
    remove:
        super_bomb_indicator_unk2 = 0xff;
        Hud_RemoveSuperBombIndicator();
        return;
    skip_remove:;

        int r = super_bomb_indicator_unk2 % 10;
        int q = super_bomb_indicator_unk2 / 10;

        int j2 = sign8(r - 1) ? 9 : r - 1;
        hud_write(FloorSign + 0xf4 / 2, kDungFloorIndicator_Gfx0[j2]);
        hud_write(FloorSign + 0x134 / 2, kDungFloorIndicator_Gfx1[j2]);

        j2 = sign8(q - 1) ? 10 : q - 1;
        hud_write(FloorSign + 0xf2 / 2, kDungFloorIndicator_Gfx0[j2]);
        hud_write(FloorSign + 0x132 / 2, kDungFloorIndicator_Gfx1[j2]);
    }

    internal static int MaxRupees()
    {
        if (GameHost.Items.RupeeCapacity is >= 0 and var own)   // port: the host's own
            return own;
        return (Features.enhanced_features0 & kFeatures0_CarryMoreRupees) != 0 || ParallelWorlds.On ? 9999 : 999;
    }

    public static void Hud_RefillLogic()
    {
        if (ExtStats.On) { Hud_RefillLogicExt(); return; }   // port: Link's counters past the game's limits (mods)
        if (overworld_map_state != 0)
            return;
        if (link_magic_filler != 0)
        {
            if (link_magic_power >= 128)
            {
                link_magic_power = 128;
                link_magic_filler = 0;
            }
            else
            {
                link_magic_filler--;
                link_magic_power++;
                if ((frame_counter & 3) == 0 && sound_effect_1 == 0)
                    sound_effect_1 = 45;
            }
        }

        ushort a = link_rupees_actual;
        if (a != link_rupees_goal)
        {
            if (a >= link_rupees_goal)
            {
                a--;
                if ((short)a < 0)
                    link_rupees_goal = a = 0;
            }
            else
            {
                int m = MaxRupees();
                a++;
                if (a > m)
                    link_rupees_goal = a = (ushort)m;
            }
            link_rupees_actual = a;
            if (sound_effect_1 == 0)
            {
                if ((rupee_sfx_sound_delay++ & 7) == 0)
                    sound_effect_1 = 41;
            }
            else
            {
                rupee_sfx_sound_delay = 0;
            }
        }
        else
        {
            rupee_sfx_sound_delay = 0;
        }

        if (link_bomb_filler != 0)
        {
            link_bomb_filler--;
            if (link_item_bombs != BombCapacity())   // port: the host's own
                link_item_bombs++;
        }

        if (link_arrow_filler != 0)
        {
            link_arrow_filler--;
            if (link_num_arrows != ArrowCapacity())   // port: the host's own
                link_num_arrows++;
            if (link_item_bow != 0 && (link_item_bow & 1) == 1)
            {
                link_item_bow++;
                Hud_RefreshIcon();
            }
        }

        if (flag_is_link_immobilized == 0 && link_hearts_filler == 0 &&
            link_health_current < kMaxHealthForLevel[link_health_capacity >> 3]
            && (link_health_capacity > 8 || !GameFaults.Corrected(GameFaults.OneHeartBeeps)))
        {
            if (link_lowlife_countdown_timer_beep != 0)
            {
                link_lowlife_countdown_timer_beep--;
            }
            else if (sound_effect_1 == 0)
            {
                int beep = GameHost.Menus.HeartBeep;   // port: the host's own rate
                if (beep < 0 ? (Features.enhanced_features0 & kFeatures0_DisableLowHealthBeep) == 0 : beep > 0)
                    sound_effect_1 = 43;
                link_lowlife_countdown_timer_beep = beep > 0 ? (byte)(beep - 1) : (byte)(32 - 1);
            }
        }

        if (is_doing_heart_animation != 0)
            goto doing_animation;
        if (link_hearts_filler != 0)
        {
            if (link_health_current < link_health_capacity)
            {
                link_health_current += 8;
                if (link_health_current >= link_health_capacity)
                    link_health_current = link_health_capacity;

                if (sound_effect_2 == 0)
                    sound_effect_2 = 13;

                link_hearts_filler -= 8;
                is_doing_heart_animation++;
                animate_heart_refill_countdown = 7;
                goto doing_animation;
            }
            link_health_current = link_health_capacity;
            link_hearts_filler = 0;
        }
        if (PwStatus)
        {
            PwStatus_EachFrame();
            return;
        }
        Hud_Update_Hearts();
        Hud_Update_Magic();
        Hud_Update_Inventory();
        flag_update_hud_in_nmi++;
        return;
    doing_animation:
        Hud_Update_Magic();
        Hud_Update_Inventory();
        Hud_AnimateHeartRefill();
        flag_update_hud_in_nmi++;
    }

    public static void Hud_Module_Run()
    {
        byte_7E0206++;
        switch (overworld_map_state)
        {
            case 0: Hud_ClearTileMap(); break;
            case 1: Hud_Init(); break;
            case 2: Hud_BringMenuDown(); break;
            case 3: Hud_ChooseNextMode(); break;
            case 4: Hud_NormalMenu(); break;
            case 5: Hud_UpdateHud(); break;
            case 6: Hud_CloseMenu(); break;
            case 7: Hud_GotoBottleMenu(); break;
            case 8: Hud_InitBottleMenu(); break;
            case 9: Hud_ExpandBottleMenu(); break;
            case 10: Hud_BottleMenu(); break;
            case 11: Hud_EraseBottleMenu(); break;
            case 12: Hud_RestoreNormalMenu(); break;
        }
    }

    private static void Hud_ClearTileMap()
    {
        for (int i = 0; i < 1024; i++)
            BitConverter.TryWriteBytes(g_ram.AsSpan(0x1000 + i * 2), (ushort)0x207f);
        sound_effect_2 = MenuSound(17);
        nmi_subroutine_index = 1;
        g_ram[0x116] = 0x22; // BYTE(nmi_load_target_addr)
        overworld_map_state++;
    }

    private static bool Hud_HaveAnyItems()
    {
        for (int i = 0; i < 20; i++)
            if (get_link_item(i) != 0)
                return true;
        return false;
    }

    private static void Hud_Init()
    {
        if (PwMenu)
            PwMenu_FindBottle();
        Hud_SearchForEquippedItem();
        ModItems_OnMenuOpen();   // port: mods' items page
        GameHost.Menus.OnItemMenuOpened();   // port: the mods' inventory pages, the game's first
        if (PwMenu)
        {
            PwMenu_Draw();
        }
        else
        {
            Hud_DrawYButtonItems();
            Hud_DrawAbilityBox();
            Hud_DrawProgressIcons();
            Hud_DrawEquipmentBox();
        }
        Hud_DrawSelectedYButtonItem();

        if (Hud_HaveAnyItems())
        {
            int first_bottle = 0;
            while (first_bottle < 4 && get_link_bottle_info(first_bottle) == 0)
                first_bottle++;
            if (first_bottle == 4)
                link_item_bottle_index = 0;
            else if (link_item_bottle_index == 0)
                link_item_bottle_index = (byte)(first_bottle + 1);

            if (hud_cur_item == kHudItem_BottleOld && kNewStyleInventory == 0 && !PwMenu)
            {
                timer_for_flashing_circle = 16;
                Hud_DrawBottleMenu();
            }
        }

        timer_for_flashing_circle = 16;
        nmi_subroutine_index = 1;
        g_ram[0x116] = 0x22; // BYTE(nmi_load_target_addr)
        overworld_map_state++;
    }

    private static void Hud_BringMenuDown()
    {
        ushort end = unchecked((ushort)(0xff00 | VersionTables.Byte("kHud_MenuDownEnd", 0x18)));
        BG3VOFS_copy2 -= GameHost.Menus.MenuStep is > 0 and var step ? (ushort)Math.Min(step, (ushort)(BG3VOFS_copy2 - end))   // port: the host's own speed
            : VersionTables.Byte("kHud_MenuDownStep", 8);
        if (BG3VOFS_copy2 == end)
            overworld_map_state++;
    }

    private static void Hud_ChooseNextMode()
    {
        if (Hud_HaveAnyItems() || ModItemHost != null)
        {
            nmi_subroutine_index = 1;
            g_ram[0x116] = 0x22; // BYTE(nmi_load_target_addr)

            Hud_DrawSelectedYButtonItem();

            overworld_map_state = (!s_modPage && hud_cur_item == kHudItem_BottleOld && kNewStyleInventory == 0 && !PwMenu) ? (byte)10 : (byte)4;
        }
        else
        {
            // port: no item, the menu waits for a button: L / R still turn the mods' inventory pages
            if (GameHost.Menus.ItemMenuTakesInput((Features.enhanced_features0 & kFeatures0_SwitchLR) != 0))
                return;
            if (filtered_joypad_H != 0)
                overworld_map_state = 5;
        }
    }

    private static bool Hud_DoWeHaveThisItem(byte item)
    {
        if (item == 0)
            return true;

        if (item == kHudItem_Flute && kNewStyleInventory != 0)
            return link_item_flute >= 2;

        if (item == kHudItem_Shovel && kNewStyleInventory != 0)
            return link_item_flute >= 1;

        if (item >= kHudItem_Bottle1)
            return get_link_bottle_info(item - kHudItem_Bottle1) != 0 && PwMenu_BottleFound(item);

        if (item == kHudItem_BottleOld && PwMenu && !ShovelHasItsPlace)
            return false;   // (0D:E583: only a bottle on Y has that number)

        return get_link_item(item - 1) != 0;
    }

    private static void Hud_EquipPrevItem(int itemIdx)
    {
        do
        {
            Hud_GotoPrevItem(itemIdx, (byte)(itemIdx == 0x202 ? 1 : 0));  // item == &hud_cur_item
        } while (!Hud_DoWeHaveThisItem(GetItemByIndex(itemIdx)));
    }

    private static void Hud_EquipNextItem(int itemIdx)
    {
        do
        {
            Hud_GotoNextItem(itemIdx, (byte)(itemIdx == 0x202 ? 1 : 0));  // item == &hud_cur_item
        } while (!Hud_DoWeHaveThisItem(GetItemByIndex(itemIdx)));
    }

    private static void Hud_EquipItemAbove(int itemIdx) => Hud_EquipByRows(itemIdx, kHudItemsPerRow, up: true);

    private static void Hud_EquipItemBelow(int itemIdx) =>
        Hud_EquipByRows(itemIdx, GetItemByIndex(itemIdx) == 0 ? 1 : (kHudItemsPerRow), up: false);

    // The loop of both. port: the C's never ends when Link has nothing in that column (X, L or R still empty, or an item he
    // lost since: the game was stopped by Windows). Every row seen once, it goes on one place at a time, and with nothing at
    // all the button keeps what it had.
    private static void Hud_EquipByRows(int itemIdx, int num, bool up)
    {
        byte had = GetItemByIndex(itemIdx);
        for (int turn = 0; turn < 2 * kHudItemCount; turn++)
        {
            if (turn == kHudItemCount)
                num = 1;
            for (int i = 0; i < num; i++)
            {
                if (up)
                    Hud_GotoPrevItem(itemIdx, 1);
                else
                    Hud_GotoNextItem(itemIdx, 1);
            }
            if (Hud_DoWeHaveThisItem(GetItemByIndex(itemIdx)))
                return;
        }
        SetItemByIndex(itemIdx, had);
    }

    // port: a menu there at once has the cursor's sound, not the one of its way down or up
    private static byte MenuSound(byte game) => GameHost.Menus.MenuStep >= 232 ? (byte)32 : game;

    internal static int GetCurrentItemButtonIndex()
    {
        if ((Features.enhanced_features0 & kFeatures0_SwitchLR) != 0)
        {
            return FourthItem.IsDown ? 1 :   // port (the C: X held)
                   (joypad1L_last & kJoypadL_L) != 0 ? 2 :
                   (joypad1L_last & kJoypadL_R) != 0 ? 3 : 0;
        }
        return 0;
    }

    internal static int GetCurrentItemButtonPtr(int i)
    {
        return (i == 0) ? 0x202 :  // &hud_cur_item
               (i == 1) ? 0x656 :  // &hud_cur_item_x
               (i == 2) ? 0x657 : 0x658;  // &hud_cur_item_l : &hud_cur_item_r
    }

    private static void Hud_NormalMenu()
    {
        // port: L / R turn the mods' inventory pages; on one of them the game's menu waits (none without them)
        if (GameHost.Menus.ItemMenuTakesInput((Features.enhanced_features0 & kFeatures0_SwitchLR) != 0))
            return;
        timer_for_flashing_circle++;
        if (joypad1H_last == 0)
            g_ram[0xBD] = 0; // BYTE(hud_tmp1) = 0

        if ((filtered_joypad_H & kJoypadH_Start) != 0)
        {
            overworld_map_state = 5;
            sound_effect_2 = MenuSound(18);
            return;
        }

        // Port customisation: Select opens the options (HD, over the paused game; the menu waits under them). Still held on
        // the next frame, it must not open the C's save box too.
        if (GameHost.PortAdditions)
        {
            if ((filtered_joypad_H & kJoypadH_Select) != 0)
            {
                GameHost.Services.OpenOptions();
                return;
            }
        }
        else if ((joypad1H_last & kJoypadH_Select) != 0 && GameHost.StoryAnswer(GameHost.kStoryEquipment, sram_progress_indicator != 0))
        {
            // (one step from the top, so that Hud_CloseMenu closes at once: 8 in the C, more in the PAL versions)
            BG3VOFS_copy2 = (ushort)-VersionTables.Byte("kHud_MenuUpStep", 8);
            Hud_CloseMenu();
            Messaging.DisplaySelectMenu();
            return;
        }

        if ((joypad1H_last & kJoypadH_Y) != 0 && !FourthItem.IsDown && (Features.enhanced_features0 & kFeatures0_SwitchLR) != 0)
        {
            if ((filtered_joypad_H & kJoypadH_Up) != 0)
                Hud_ReorderItem(-kHudItemsPerRow);
            else if ((filtered_joypad_H & kJoypadH_Down) != 0)
                Hud_ReorderItem(kHudItemsPerRow);
            else if ((filtered_joypad_H & kJoypadH_Left) != 0)
                Hud_ReorderItem(-1);
            else if ((filtered_joypad_H & kJoypadH_Right) != 0)
                Hud_ReorderItem(1);
        }
        else if (g_ram[0xBD] == 0) // !BYTE(hud_tmp1)
        {
            int btn_index = GetCurrentItemButtonIndex();
            int itemIdx = GetCurrentItemButtonPtr(btn_index);
            ushort old_item = GetItemByIndex(itemIdx);
            bool oldModPage = s_modPage;
            int oldModCursor = s_modCursor;
            bool picked = true;   // a direction (or the debug delete) acted
            if (ModItems_MenuInput(itemIdx, btn_index)) { }   // port: mods' items page
            else if (GameCode.Has(CodeDifference.SecondPadDeletesItem) && (g_ram[0xF7] & 0x10) != 0)
                g_ram[0xF33F + hud_cur_item] = 0;   // Japan 1.0's debug: the selected item taken away
            else if ((filtered_joypad_H & kJoypadH_Up) != 0)
                Hud_EquipItemAbove(itemIdx);
            else if ((filtered_joypad_H & kJoypadH_Down) != 0)
                Hud_EquipItemBelow(itemIdx);
            else if ((filtered_joypad_H & kJoypadH_Left) != 0)
                Hud_EquipPrevItem(itemIdx);
            else if ((filtered_joypad_H & kJoypadH_Right) != 0)
                Hud_EquipNextItem(itemIdx);
            else if (GameHost.PortAdditions && btn_index != 0 && (filtered_joypad_H & kJoypadH_B) != 0)
                SetItemByIndex(itemIdx, 0);   // port: X, L or R held, B takes its item off (Left before the first one does too)
            else
                picked = false;
            if (picked || !GameCode.Has(CodeDifference.MenuCursorHeldByDirectionsOnly))
                g_ram[0xBD] = filtered_joypad_H; // BYTE(hud_tmp1) = filtered_joypad_H
            if (GetItemByIndex(itemIdx) != old_item || s_modPage != oldModPage || s_modCursor != oldModCursor)
            {
                timer_for_flashing_circle = 16;
                sound_effect_2 = 32;
            }
        }
        Hud_DrawYButtonItems();
        Hud_DrawSelectedYButtonItem();
        if (hud_cur_item == kHudItem_BottleOld && kNewStyleInventory == 0 && !PwMenu && !s_modPage)
            overworld_map_state = 7;

        nmi_subroutine_index = 1;
        g_ram[0x116] = 0x22; // BYTE(nmi_load_target_addr)
    }

    private static void Hud_UpdateHud()
    {
        overworld_map_state++;
        Hud_Rebuild();
        Hud_UpdateEquippedItem();
    }

    internal static byte Hud_LookupInventoryItem(byte item)
    {
        ReadOnlySpan<byte> kHudItemToItemOrg = [
            0,
            3,  2, 14, 1,  10,  5,
            6, 15, 16, 17,  9,  4,
            8,  7, 12, 11, 18, 13,
            19, 20,
        ];

        ReadOnlySpan<byte> kHudItemToItemNew = [
            0,
            3,  2, 14, 1,  10,  5,
            6, 15, 16, 17,  9,  4,
            8,  7, 12, 21, 18, 13,
            19, 20, 11, 11, 11, 11,
        ];
        if (item >= kHudItem_Bottle1 && (PwMenu || kNewStyleInventory == 0))
            return 11;   // (Parallel Worlds: its table's 16th item, where a bottle is once on Y; port: a bottle of its own on X, L or R)
        return kNewStyleInventory != 0 ? kHudItemToItemNew[item] : kHudItemToItemOrg[item];
    }

    public static void Hud_UpdateEquippedItem()
    {
        if (hud_cur_item >= kHudItem_Bottle1)
            link_item_bottle_index = (byte)(hud_cur_item - kHudItem_Bottle1 + 1);

        current_item_y = Hud_LookupInventoryItem(hud_cur_item);
        if (ModItems_Equipped)
            current_item_y = 0;   // port: a mod's item on Y
    }

    internal static void Hud_CloseMenu()
    {
        BG3VOFS_copy2 += GameHost.Menus.MenuStep is > 0 and var step ? (ushort)Math.Min(step, (ushort)-BG3VOFS_copy2)   // port: the host's own speed
            : VersionTables.Byte("kHud_MenuUpStep", 8);
        if (BG3VOFS_copy2 != 0)
            return;
        Hud_Rebuild();
        overworld_map_state = 0;
        submodule_index = 0;
        main_module_index = saved_module_for_menu;
        if (submodule_index != 0)
            Hud_RestoreTorchBackground();
        if (current_item_y != 5 && current_item_y != 6)
        {
            eq_debug_variable = 2;
            link_debug_value_1 = 0;
        }
        else
        {
            eq_debug_variable = 0;
        }
    }

    private static void Hud_GotoBottleMenu()
    {
        bottle_menu_expand_row = 0;
        overworld_map_state++;
    }

    private static void Hud_InitBottleMenu()
    {
        int r = bottle_menu_expand_row;
        int dstBase = kNewStyleInventory != 0 ? 1 : 0;
        for (int i = 21; i <= 30; i++)
            uvram_write(dstBase + HUDXY(i, 11 + r), 0x207f);

        if (++bottle_menu_expand_row == 19)
        {
            overworld_map_state++;
            bottle_menu_expand_row = 17;
        }
        nmi_subroutine_index = 1;
        g_ram[0x116] = 0x22; // BYTE(nmi_load_target_addr)
    }

    private static readonly ushort[] kBottleMenuTop = { 0x28FB, 0x28F9, 0x28F9, 0x28F9, 0x28F9, 0x28F9, 0x28F9, 0x28F9, 0x28F9, 0x68FB };
    private static readonly ushort[] kBottleMenuTop2 = { 0x28FC, 0x24F5, 0x24F5, 0x24F5, 0x24F5, 0x24F5, 0x24F5, 0x24F5, 0x24F5, 0x68FC };
    private static readonly ushort[] kBottleMenuBottom = { 0xA8FB, 0xA8F9, 0xA8F9, 0xA8F9, 0xA8F9, 0xA8F9, 0xA8F9, 0xA8F9, 0xA8F9, 0xE8FB };

    private static void Hud_ExpandBottleMenu()
    {
        int r = bottle_menu_expand_row;
        int dstBase = kNewStyleInventory != 0 ? 1 : 0;
        for (int i = 0; i < 10; i++)
        {
            uvram_write(dstBase + HUDXY(21 + i, 11 + r), kBottleMenuTop[i]);
            uvram_write(dstBase + HUDXY(21 + i, 12 + r), kBottleMenuTop2[i]);
            uvram_write(dstBase + HUDXY(21 + i, 29), kBottleMenuBottom[i]);
        }

        if (sign8(--bottle_menu_expand_row))
            overworld_map_state++;
        nmi_subroutine_index = 1;
        g_ram[0x116] = 0x22; // BYTE(nmi_load_target_addr)
    }

    private static void Hud_BottleMenu()
    {
        if (GameHost.Menus.ItemMenuTakesInput((Features.enhanced_features0 & kFeatures0_SwitchLR) != 0))   // port: as Hud_NormalMenu
            return;
        timer_for_flashing_circle++;
        if ((filtered_joypad_H & kJoypadH_Start) != 0)
        {
            sound_effect_2 = MenuSound(18);
            overworld_map_state = 5;
        }
        else if ((filtered_joypad_H & (kJoypadH_Left | kJoypadH_Right)) != 0)
        {
            if (ModItems_MenuInput(0x202, 0)) { }   // port: mods' items page (past the last item)
            else if ((filtered_joypad_H & kJoypadH_Left) != 0)
                Hud_EquipPrevItem(0x202);  // &hud_cur_item
            else
                Hud_EquipNextItem(0x202);  // &hud_cur_item
            timer_for_flashing_circle = 16;
            sound_effect_2 = 32;
            Hud_DrawYButtonItems();
            Hud_DrawSelectedYButtonItem();
            overworld_map_state++;
            bottle_menu_expand_row = 0;
            return;
        }
        Hud_DrawBottleMenu_Update();
        if ((filtered_joypad_H & (kJoypadH_Down | kJoypadH_Up)) != 0)
        {
            byte old_val = (byte)(link_item_bottle_index - 1), val = old_val;

            if ((filtered_joypad_H & kJoypadH_Up) != 0)
            {
                do
                {
                    val = (byte)((val - 1) & 3);
                } while (get_link_bottle_info(val) == 0);
            }
            else
            {
                do
                {
                    val = (byte)((val + 1) & 3);
                } while (get_link_bottle_info(val) == 0);
            }
            if (old_val != val)
            {
                link_item_bottle_index = (byte)(val + 1);
                timer_for_flashing_circle = 16;
                sound_effect_2 = 32;
            }
        }
    }

    private static void Hud_DrawBottleMenu()
    {
        int dstBase = kNewStyleInventory != 0 ? 1 : 0;
        Hud_DrawBox(dstBase, 21, 11, 30, 29, 2);
        for (int i = 0; i < 4; i++)
            Hud_DrawItem(dstBase + HUDXY(25, 13 + i * 4), kHudItemBottles[get_link_bottle_info(i)]);
        ItemBoxGfx p = kHudItemBottles[get_link_bottle_info(link_item_bottle_index - 1)];
        Hud_DrawItem(kHudItemInVramPtr[15], p);
        if ((timer_for_flashing_circle & 0x10) != 0)
            Hud_DrawFlashingCircle(dstBase + HUDXY(25, 13 + (link_item_bottle_index - 1) * 4), 7);
    }

    private static void Hud_DrawBottleMenu_Update()
    {
        Hud_DrawBottleMenu();
        Hud_DrawSelectedYButtonItem();

        nmi_subroutine_index = 1;
        g_ram[0x116] = 0x22; // BYTE(nmi_load_target_addr)
    }

    private static void Hud_EraseBottleMenu()
    {
        int dstBase = kNewStyleInventory != 0 ? 1 : 0;
        int r = bottle_menu_expand_row;
        for (int i = 0; i < 10; i++)
            uvram_write(dstBase + HUDXY(21 + i, 11 + r), 0x207f);
        if (++bottle_menu_expand_row == 19)
            overworld_map_state++;
        nmi_subroutine_index = 1;
        g_ram[0x116] = 0x22; // BYTE(nmi_load_target_addr)
    }

    private static void Hud_RestoreNormalMenu()
    {
        Hud_DrawProgressIcons();
        Hud_DrawEquipmentBox();
        overworld_map_state = 4;
        nmi_subroutine_index = 1;
        g_ram[0x116] = 0x22; // BYTE(nmi_load_target_addr)
    }

    public static void Hud_SearchForEquippedItem()
    {
        if (!Hud_HaveAnyItems())
        {
            hud_cur_item = 0;
            hud_var1 = 0;
        }
        else
        {
            if (hud_cur_item == 0)
                hud_cur_item = 1;
            if (!Hud_DoWeHaveThisItem(hud_cur_item))
                Hud_EquipNextItem(0x202);  // &hud_cur_item
        }
    }

    private static ItemBoxGfx Hud_GetIconForItem(int i)
    {
        if (i <= 0)
            return kHudItemEmpty[0];
        if (PwMenu)
            return PwIconNow(i);

        if (i >= kHudItem_Bottle1)
            return kHudItemBottles[get_link_bottle_info(i - kHudItem_Bottle1)];
        if (i == kHudItem_Shovel && kNewStyleInventory != 0)
            return kHudItemFlute[link_item_flute >= 1 ? 1 : 0];

        byte item_val = get_link_item(i - 1);
        if (i == kHudItem_Bombs)
            item_val = (byte)(item_val != 0 ? 1 : 0);
        else if (i == kHudItem_BottleOld && kNewStyleInventory == 0)
            item_val = link_item_bottle_index != 0 ? get_link_bottle_info(link_item_bottle_index - 1) : (byte)0;
        return kHudItemBoxGfxPtrs[i - 1][item_val];
    }

    private static void CopyTilesForSwitchLR(int switch_lr)
    {
        // This modifies VRAM tiles for the L/R button indicators.
        // In C code it uses PV macro to construct 2bpp tile data and memcpy to g_zenv.vram.
        // For the C# port, we write directly to ZeldaRtl.Env.vram if available.
        if (ZeldaRtl.Env?.vram == null) return;
        ushort[] vram = ZeldaRtl.Env.vram;

        if (switch_lr == 3)
        {
            ushort[] kTopOfR = PV_BuildTiles(new int[,] {
                {1,1,1,1,1,1,3,3}, {1,1,1,1,1,1,1,3}, {1,1,1,1,1,1,1,1}, {1,1,1,3,3,1,1,1},
                {1,1,1,3,3,1,1,1}, {1,1,1,3,3,1,1,1}, {1,1,1,3,3,1,1,1}, {1,1,1,1,1,1,1,3}
            });
            Array.Copy(kTopOfR, 0, vram, 0x7000 + 0xc * 8, 8);

            ushort[] kBottomOfR = PV_BuildTiles(new int[,] {
                {1,1,1,1,1,1,3,3}, {1,1,1,3,1,1,1,3}, {1,1,1,3,3,1,1,1}, {1,1,1,3,3,1,1,1},
                {1,1,1,3,3,1,1,1}, {1,1,1,3,3,1,1,1}, {1,1,1,3,3,1,1,1}, {1,1,1,3,3,1,1,1}
            });
            Array.Copy(kBottomOfR, 0, vram, 0x7000 + 0xd * 8, 8);
        }
        else if (switch_lr == 2)
        {
            ushort[] kTopOfL = PV_BuildTiles(new int[,] {
                {1,1,1,3,3,3,3,3}, {1,1,1,3,3,3,3,3}, {1,1,1,3,3,3,3,3}, {1,1,1,3,3,3,3,3},
                {1,1,1,3,3,3,3,3}, {1,1,1,3,3,3,3,3}, {1,1,1,3,3,3,3,3}, {1,1,1,3,3,3,3,3}
            });
            Array.Copy(kTopOfL, 0, vram, 0x7000 + 0xe * 8, 8);

            ushort[] kBottomOfL = PV_BuildTiles(new int[,] {
                {1,1,1,3,3,3,3,3}, {1,1,1,3,3,3,3,3}, {1,1,1,3,3,3,3,3}, {1,1,1,3,3,3,3,3},
                {1,1,1,3,3,3,3,3}, {1,1,1,1,1,1,1,1}, {1,1,1,1,1,1,1,1}, {1,1,1,1,1,1,1,1}
            });
            Array.Copy(kBottomOfL, 0, vram, 0x7000 + 0xf * 8, 8);
        }
    }

    private static ushort[] PV_BuildTiles(int[,] data)
    {
        ushort[] result = new ushort[8];
        for (int row = 0; row < 8; row++)
        {
            int lo = 0, hi = 0;
            for (int col = 0; col < 8; col++)
            {
                int bit = 7 - col;
                lo |= (data[row, col] & 1) << bit;
                hi |= ((data[row, col] >> 1) & 1) << bit;
            }
            result[row] = (ushort)(lo | (hi << 8));
        }
        return result;
    }

    private static void Hud_DrawYButtonItems()
    {
        if (PwMenu)
        {
            PwMenu_DrawItems();
            return;
        }
        int x = kNewStyleInventory != 0 ? 0 : 1;

        int btn_index = GetCurrentItemButtonIndex();
        CopyTilesForSwitchLR(btn_index);
        Hud_DrawBox(0, x, 5, 20 - x, 19, kSwitchLR_palettes[btn_index]);

        ushort[][] kEquipmentLetterTiles = {
            new ushort[] {0x3CF0, 0x3CF1},  // Y
            new ushort[] {0x2CF0, 0x2CF0 | 0x8000},  // X
            new ushort[] {(ushort)(0x200E | 4 << 10), (ushort)(0x200F | 4 << 10)},  // L
            new ushort[] {(ushort)(0x200C | 4 << 10), (ushort)(0x200D | 4 << 10)},  // R
        };

        if (kNewStyleInventory == 0)
        {
            uvram_write(HUDXY(2, 6), kEquipmentLetterTiles[btn_index][0]);
            uvram_write(HUDXY(2, 7), kEquipmentLetterTiles[btn_index][1]);
        }
        // "ITEM" (port: a version that draws no such word holds none: VersionTables)
        ushort[] kItemLabel = VersionTables.Words("kHudItemLabel", new ushort[] { 0x246E, 0x246F });
        for (int k = 0; k < kItemLabel.Length; k++)
            uvram_write(HUDXY(x + 2 + k, 5), kItemLabel[k]);

        if (ModItems_DrawGrid())   // port: mods' items page
            return;
        for (int i = 0; i < kHudItemCount; i++)
        {
            int j = get_hud_inventory_order(i);
            Hud_DrawItem(kHudItemInVramPtr[i], Hud_GetIconForItem(j == 0 ? i + 1 : j));
        }
    }

    private static void Hud_DrawAbilityBox()
    {
        ushort[] kHudAbilityText = VersionTables.Words("kHudAbilityText", new ushort[] {
            0x2cf5, 0x2cf5, 0x2cf5, 0x2cf5, 0x2cf5, 0x2d5b, 0x2d58, 0x2d55, 0x2d63, 0x2d27,
            0x2cf5, 0x2cf5, 0x2cf5, 0x2cf5, 0x2cf5, 0x2cf5, 0x2d61, 0x2d54, 0x2d50, 0x2d53,
            0x2cf5, 0x2cf5, 0x2cf5, 0x2cf5, 0x2cf5, 0x2cf5, 0x2d63, 0x2d50, 0x2d5b, 0x2d5a,
            0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f,
            0x2cf5, 0x2cf5, 0x2c2e, 0x2cf5, 0x2cf5, 0x2d5f, 0x2d64, 0x2d5b, 0x2d5b, 0x2cf5,
            0x2cf5, 0x2cf5, 0x2cf5, 0x2cf5, 0x2cf5, 0x2cf5, 0x2d61, 0x2d64, 0x2d5d, 0x2cf5,
            0x2cf5, 0x2cf5, 0x2cf5, 0x2cf5, 0x2cf5, 0x2cf5, 0x2d62, 0x2d66, 0x2d58, 0x2d5c,
            0x2cf5, 0x2cf5, 0x2cf5, 0x207f, 0x207f, 0x2c01, 0x2c18, 0x2c28, 0x207f, 0x207f,
        });
        ushort[] kHudGlovesText = VersionTables.Words("kHudGlovesText", new ushort[] {
            0x2cf5, 0x2cf5, 0x2cf5, 0x2cf5, 0x2cf5, 0x2d5b, 0x2d58, 0x2d55, 0x2d63, 0x2d28,
            0x2cf5, 0x2cf5, 0x2cf5, 0x2cf5, 0x2cf5, 0x2d5b, 0x2d58, 0x2d55, 0x2d63, 0x2d29,
        });

        int x = kNewStyleInventory != 0 ? 0 : 1;
        Hud_DrawBox(0, x, 21, 19, 29, 1);

        // The Chinese ROM uses aligned rows, while its code follows Japan 1.0's four-word routine.
        bool chineseAligned = ChineseRomUi.Active() && GameCode.Has(CodeDifference.AbilityTextInFours);
        bool aligned = GameCode.Has(CodeDifference.AbilityTextInFoursAligned) || chineseAligned;
        bool fours = aligned || GameCode.Has(CodeDifference.AbilityTextInFours);
        int column = aligned ? VersionTables.Byte("kHudAbilityText_Column", chineseAligned ? (byte)3 : (byte)4) : 3;   // (the four words' and the gloves')
        if (fours)
        {
            Hud_DrawAbilityTextInFours(kHudAbilityText, aligned, column);
            Hud_DrawBoxBorder(0, x, 21, 19, 29, 1);   // its border drawn after its words (0D:E74C)
        }
        else
        {
            byte flags = link_ability_flags;
            for (int i = 0; i < 2; i++, flags <<= 1)
            {
                for (int j2 = 0; j2 < 3; j2++, flags <<= 1)
                {
                    if ((flags & 0x80) != 0)
                        Hud_DrawNxN(HUDXY(4 + j2 * 5, 22 + i * 2), kHudAbilityText, i * 40 + j2 * 10, 5, 2);
                }
            }
        }
        if (kNewStyleInventory == 0)
        {
            uvram_write(HUDXY(2, 22), 0xA4F0);
            uvram_write(HUDXY(2, 23), 0x24F2);
        }
        // "DO" (port: a version that draws no such word holds none: VersionTables)
        ushort[] kDoLabel = VersionTables.Words("kHudDoLabel", new ushort[] { 0x2482, 0x2483 });
        for (int k = 0; k < kDoLabel.Length; k++)
            uvram_write(HUDXY(x + 2 + k, 21), kDoLabel[k]);

        Hud_DrawItem(HUDXY(8, 27), kHudItemGloves[link_item_gloves]);
        Hud_DrawItem(HUDXY(4, 27), kHudItemBoots[link_item_boots]);
        Hud_DrawItem(HUDXY(12, 27), kHudItemFlippers[link_item_flippers]);
        Hud_DrawItem(HUDXY(16, 27), kHudItemMoonPearl[link_item_moon_pearl]);
        if (link_item_gloves != 0)
            Hud_DrawNxN(HUDXY(fours ? column : 4, 22), kHudGlovesText,
                        (link_item_gloves != 1 ? 1 : 0) * 10, 5, 2);
    }

    private static void Hud_DrawProgressIcons()
    {
        if (GameHost.Menus.PrizesTogether && !PwMenu)
            DrawPrizesTogether();   // port
        else if (sram_progress_indicator < 3)
            Hud_DrawProgressIcons_Pendants();
        else
            Hud_DrawProgressIcons_Crystals();
    }

    private static readonly ItemBoxGfx[] kHudPendants0 = {
        new(0x313b, 0x313c, 0x313d, 0x313e),
        new(0x252b, 0x252c, 0x252d, 0x252e),
    };
    private static readonly ItemBoxGfx[] kHudPendants1 = {
        new(0x313b, 0x313c, 0x313d, 0x313e),
        new(0x2d2b, 0x2d2c, 0x2d2d, 0x2d2e),
    };
    private static readonly ItemBoxGfx[] kHudPendants2 = {
        new(0x313b, 0x313c, 0x313d, 0x313e),
        new(0x3d2b, 0x3d2c, 0x3d2d, 0x3d2e),
    };

    private static void Hud_DrawProgressIcons_Pendants()
    {
        ushort[] kProgressIconPendantsBg = VersionTables.Words("kProgressIconPendantsBg", new ushort[] {
            0x28fb, 0x28f9, 0x28f9, 0x28f9, 0x28f9, 0x28f9, 0x28f9, 0x28f9, 0x28f9, 0x68fb,
            0x28fc, 0x2521, 0x2522, 0x2523, 0x2524, 0x253f, 0x24f5, 0x24f5, 0x24f5, 0x68fc,
            0x28fc, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x68fc,
            0x28fc, 0x24f5, 0x24f5, 0x24f5, 0x213b, 0x213c, 0x24f5, 0x24f5, 0x24f5, 0x68fc,
            0x28fc, 0x24f5, 0x24f5, 0x24f5, 0x213d, 0x213e, 0x24f5, 0x24f5, 0x24f5, 0x68fc,
            0x28fc, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x68fc,
            0x28fc, 0x24f5, 0x213b, 0x213c, 0x24f5, 0x24f5, 0x213b, 0x213c, 0x24f5, 0x68fc,
            0x28fc, 0x24f5, 0x213d, 0x213e, 0x24f5, 0x24f5, 0x213d, 0x213e, 0x24f5, 0x68fc,
            0xa8fb, 0xa8f9, 0xa8f9, 0xa8f9, 0xa8f9, 0xa8f9, 0xa8f9, 0xa8f9, 0xa8f9, 0xe8fb,
        });
        int dstBase = kNewStyleInventory != 0 ? HUDXY(22, 11) : HUDXY(21, 11);
        Hud_DrawNxN(dstBase, kProgressIconPendantsBg, 0, 10, 9);
        Hud_DrawItem(dstBase + HUDXY(4, 3), kHudPendants0[(link_which_pendants >> 0) & 1]);
        Hud_DrawItem(dstBase + HUDXY(2, 6), kHudPendants1[(link_which_pendants >> 1) & 1]);
        Hud_DrawItem(dstBase + HUDXY(6, 6), kHudPendants2[(link_which_pendants >> 2) & 1]);
    }

    private static void Hud_DrawProgressIcons_Crystals()
    {
        ushort[] kProgressIconCrystalsBg = VersionTables.Words("kProgressIconCrystalsBg", new ushort[] {
            0x28fb, 0x28f9, 0x28f9, 0x28f9, 0x28f9, 0x28f9, 0x28f9, 0x28f9, 0x28f9, 0x68fb,
            0x28fc, 0x252f, 0x2534, 0x2535, 0x2536, 0x2537, 0x24f5, 0x24f5, 0x24f5, 0x68fc,
            0x28fc, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x68fc,
            0x28fc, 0x24f5, 0x24f5, 0x3146, 0x3147, 0x3146, 0x3147, 0x24f5, 0x24f5, 0x68fc,
            0x28fc, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x68fc,
            0x28fc, 0x24f5, 0x3146, 0x3147, 0x3146, 0x3147, 0x3146, 0x3147, 0x24f5, 0x68fc,
            0x28fc, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x68fc,
            0x28fc, 0x24f5, 0x24f5, 0x3146, 0x3147, 0x3146, 0x3147, 0x24f5, 0x24f5, 0x68fc,
            0xa8fb, 0xa8f9, 0xa8f9, 0xa8f9, 0xa8f9, 0xa8f9, 0xa8f9, 0xa8f9, 0xa8f9, 0xe8fb,
        });

        int dstBase = kNewStyleInventory != 0 ? HUDXY(22, 11) : HUDXY(21, 11);
        Hud_DrawNxN(dstBase, kProgressIconCrystalsBg, 0, 10, 9);

        byte f = link_has_crystals;
        if ((f & 1) != 0) { uvram_write(dstBase + HUDXY(3, 3), 0x2D44); uvram_write(dstBase + HUDXY(4, 3), 0x2D45); }
        if ((f & 2) != 0) { uvram_write(dstBase + HUDXY(5, 3), 0x2D44); uvram_write(dstBase + HUDXY(6, 3), 0x2D45); }
        if ((f & 4) != 0) { uvram_write(dstBase + HUDXY(2, 5), 0x2D44); uvram_write(dstBase + HUDXY(3, 5), 0x2D45); }
        if ((f & 8) != 0) { uvram_write(dstBase + HUDXY(4, 5), 0x2D44); uvram_write(dstBase + HUDXY(5, 5), 0x2D45); }
        if ((f & 16) != 0) { uvram_write(dstBase + HUDXY(6, 5), 0x2D44); uvram_write(dstBase + HUDXY(7, 5), 0x2D45); }
        if ((f & 32) != 0) { uvram_write(dstBase + HUDXY(3, 7), 0x2D44); uvram_write(dstBase + HUDXY(4, 7), 0x2D45); }
        if ((f & 64) != 0) { uvram_write(dstBase + HUDXY(5, 7), 0x2D44); uvram_write(dstBase + HUDXY(6, 7), 0x2D45); }
    }

    private static void Hud_DrawSelectedYButtonItem()
    {
        ChineseRomUi.ClearItemDescription();
        if (PwMenu)
        {
            PwMenu_DrawSelected();
            return;
        }
        int dstBoxBase = kNewStyleInventory != 0 ? 1 : 0;

        int btn_index = GetCurrentItemButtonIndex();
        int item = GetItemByIndex(GetCurrentItemButtonPtr(btn_index));
        Hud_DrawBox(dstBoxBase, 21, 5, 21 + 9, 10, kSwitchLR_palettes[btn_index]);
        if (btn_index == 0 && ModItems_DrawSelected(dstBoxBase, kSwitchLR_palettes[btn_index]))   // port: mods' items page
            return;
        if (GameCode.Has(CodeDifference.SelectedItemOnlyWithItems) && !Hud_HaveAnyItems())
            return;

        if (item != 0)
        {
            int p = kHudItemInVramPtr[Hud_GetItemPosition(item)];
            if (IsOneOfBottles(item) && kNewStyleInventory == 0)   // port: a bottle of its own on X, L or R, as it is
                Hud_DrawItem(dstBoxBase + HUDXY(25, 6), Hud_GetIconForItem(item));
            else
                Hud_Copy2x2(dstBoxBase + HUDXY(25, 6), p);
            if ((timer_for_flashing_circle & 0x10) != 0)
                Hud_DrawFlashingCircle(p, kSwitchLR_palettes[btn_index]);
        }

        var (src_p, src_offset) = Hud_ItemName(item, btn_index);
        Hud_DrawNxN(dstBoxBase + HUDXY(22, 8), src_p, src_offset, 8, 2);
        ChineseRomUi.SetItemDescription(item, 0);
    }

    // port: the name of an item as the menu shows it, eight tiles by two (apart from the C's function: Hud_ItemLine shows it too)
    private static (ushort[] Text, int At) Hud_ItemName(int item, int btn_index)
    {
        ushort[] kHudBottlesItemText = VersionTables.Words("kHudBottlesItemText", new ushort[] {
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x255c, 0x2564, 0x2562, 0x2557, 0x2561, 0x255e, 0x255e, 0x255c,
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x2551, 0x255e, 0x2563, 0x2563, 0x255b, 0x2554, 0x24f5, 0x24f5,
            0x255b, 0x2558, 0x2555, 0x2554, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x255c, 0x2554, 0x2553, 0x2558, 0x2552, 0x2558, 0x255d, 0x2554,
            0x255c, 0x2550, 0x2556, 0x2558, 0x2552, 0x24f5, 0x24f5, 0x24f5, 0x255c, 0x2554, 0x2553, 0x2558, 0x2552, 0x2558, 0x255d, 0x2554,
            0x2552, 0x2564, 0x2561, 0x2554, 0x256a, 0x2550, 0x255b, 0x255b, 0x255c, 0x2554, 0x2553, 0x2558, 0x2552, 0x2558, 0x255d, 0x2554,
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x2555, 0x2550, 0x2554, 0x2561, 0x2558, 0x2554, 0x24f5, 0x24f5,
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x2551, 0x2554, 0x2554, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5,
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x2556, 0x255e, 0x255e, 0x2553, 0x24f5, 0x2551, 0x2554, 0x2554,
        });
        ushort[] kHudMushroomItemText = VersionTables.Words("kHudMushroomItemText", new ushort[] {
            0x255c, 0x2550, 0x2556, 0x2558, 0x2552, 0x24f5, 0x24f5, 0x24f5,
            0x24f5, 0x255f, 0x255e, 0x2566, 0x2553, 0x2554, 0x2561, 0x24f5,
        });
        ushort[] kHudFluteItemText = VersionTables.Words("kHudFluteItemText", new ushort[] {
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x2555, 0x255b, 0x2564, 0x2563, 0x2554, 0x24f5, 0x24f5, 0x24f5,
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x2555, 0x255b, 0x2564, 0x2563, 0x2554, 0x24f5, 0x24f5, 0x24f5,
        });
        ushort[] kHudMirrorItemText = VersionTables.Words("kHudMirrorItemText", new ushort[] {
            0x255c, 0x2550, 0x2556, 0x2558, 0x2552, 0x24f5, 0x24f5, 0x24f5,
            0x24f5, 0x24f5, 0x255c, 0x2558, 0x2561, 0x2561, 0x255e, 0x2561,
        });
        ushort[] kHudBowItemText = VersionTables.Words("kHudBowItemText", new ushort[] {
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x256b, 0x256c, 0x256e, 0x256f, 0x257c, 0x257d, 0x257e, 0x257f,
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x256b, 0x256c, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5,
            0x256b, 0x256c, 0x24f5, 0x256e, 0x256f, 0x24f5, 0x24f5, 0x24f5, 0x2578, 0x2579, 0x257a, 0x257b, 0x257c, 0x257d, 0x257e, 0x257f,
        });
        ushort[] kHudItemText = VersionTables.Words("kHudItemText", new ushort[] {
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x256b, 0x256c, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5,
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x2570, 0x2571, 0x2572, 0x2573, 0x2574, 0x2575, 0x2576, 0x2577,
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x2557, 0x255e, 0x255e, 0x255a, 0x2562, 0x2557, 0x255e, 0x2563,
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x2551, 0x255e, 0x255c, 0x2551, 0x24f5, 0x24f5, 0x24f5, 0x24f5,
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x255c, 0x2564, 0x2562, 0x2557, 0x2561, 0x255e, 0x255e, 0x255c,
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x2555, 0x2558, 0x2561, 0x2554, 0x2561, 0x255e, 0x2553, 0x24f5,
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x2558, 0x2552, 0x2554, 0x2561, 0x255e, 0x2553, 0x24f5, 0x24f5,
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x2551, 0x255e, 0x255c, 0x2551, 0x255e, 0x2562, 0x24f5, 0x24f5,
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x2554, 0x2563, 0x2557, 0x2554, 0x2561, 0x24f5, 0x24f5, 0x24f5,
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x2560, 0x2564, 0x2550, 0x255a, 0x2554, 0x24f5, 0x24f5, 0x24f5,
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x255b, 0x2550, 0x255c, 0x255f, 0x24f5, 0x24f5, 0x24f5, 0x24f5,
            0x255c, 0x2550, 0x2556, 0x2558, 0x2552, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x2557, 0x2550, 0x255c, 0x255c, 0x2554, 0x2561,
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x2562, 0x2557, 0x255e, 0x2565, 0x2554, 0x255b, 0x24f5, 0x24f5,
            0x2400, 0x2401, 0x2402, 0x2403, 0x2404, 0x2405, 0x2406, 0x2407, 0x2408, 0x2409, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5,
            0x2551, 0x255e, 0x255e, 0x255a, 0x24f5, 0x255e, 0x2555, 0x24f5, 0x255c, 0x2564, 0x2553, 0x255e, 0x2561, 0x2550, 0x24f5, 0x24f5,
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x255c, 0x2564, 0x2562, 0x2557, 0x2561, 0x255e, 0x255e, 0x255c,
            0x2552, 0x2550, 0x255d, 0x2554, 0x24f5, 0x255e, 0x2555, 0x24f5, 0x24f5, 0x2562, 0x255e, 0x255c, 0x2550, 0x2561, 0x2558, 0x2550,
            0x2552, 0x2550, 0x255d, 0x2554, 0x24f5, 0x255e, 0x2555, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x2551, 0x2568, 0x2561, 0x255d, 0x2550,
            0x255c, 0x2550, 0x2556, 0x2558, 0x2552, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x2552, 0x2550, 0x255f, 0x2554, 0x24f5,
            0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5, 0x24f5,
        });

        // "NOT ASSIGNED" text
        ushort L(char c) => (ushort)(c == ' ' ? 0x24f5 : 0x2550 + c - 'A');
        ushort[] kNotAssignedItemText = {
            L('N'), L('O'), L('T'), L(' '), L(' '), L(' '), L(' '), L(' '),
            L('A'), L('S'), L('S'), L('I'), L('G'), L('N'), L('E'), L('D'),
        };

        // port: X, L and R keep an item Link gave away (the mushroom, once the witch has it): the C then reads before its tables,
        // here it has its plain name
        ushort[] src_p;
        int src_offset;
        if (item == kHudItem_BottleOld && kNewStyleInventory == 0 && link_item_bottle_index != 0)
        {
            src_p = kHudBottlesItemText;
            src_offset = (get_link_bottle_info(link_item_bottle_index - 1) - 1) * 16;
            if (get_link_bottle_info(link_item_bottle_index - 1) == 9) { src_p = HeldBottleText(link_item_bottle_index - 1); src_offset = 0; }   // port: a mod's
        }
        else if (item == 5 && link_item_mushroom > 1)
        {
            src_p = kHudMushroomItemText;
            src_offset = (link_item_mushroom - 2) * 16;
        }
        else if (item == 20 && link_item_mirror > 1)
        {
            src_p = kHudMirrorItemText;
            src_offset = (link_item_mirror - 2) * 16;
        }
        else if (item == 13 && link_item_flute > 1)
        {
            src_p = kHudFluteItemText;
            src_offset = (link_item_flute - 2) * 16;
        }
        else if (item == 1 && link_item_bow > 1)
        {
            src_p = kHudBowItemText;
            src_offset = (link_item_bow - 2) * 16;
        }
        else if (item >= kHudItem_Bottle1 && item <= kHudItem_Bottle4)
        {
            src_p = kHudBottlesItemText;
            src_offset = (get_link_bottle_info(item - kHudItem_Bottle1) - 1) * 16;
            if (get_link_bottle_info(item - kHudItem_Bottle1) == 9) { src_p = HeldBottleText(item - kHudItem_Bottle1); src_offset = 0; }   // port: a mod's
        }
        else if (item == kHudItem_Shovel)
        {
            src_p = kHudItemText;
            src_offset = (13 - 1) * 16;
        }
        else if (item == 0)
        {
            if (btn_index != 0) { src_p = kNotAssignedItemText; src_offset = 0; }
            else { src_p = kHudItemText; src_offset = (20 - 1) * 16; }
        }
        else
        {
            src_p = kHudItemText;
            src_offset = (item - 1) * 16;
        }
        return SeriesNames.MenuName(src_p, src_offset);   // port
    }

    private static readonly ItemBoxGfx[] kHudItemHeartPieces = {
        new(0x2484, 0x6484, 0x2485, 0x6485),
        new(0x24ad, 0x6484, 0x2485, 0x6485),
        new(0x24ad, 0x6484, 0x24ae, 0x6485),
        new(0x24ad, 0x64ad, 0x24ae, 0x6485),
    };

    private static void Hud_DrawEquipmentBox()
    {
        int dstBase = kNewStyleInventory != 0 ? 1 : 0;

        Hud_DrawBox(dstBase, 21, 21, 30, 29, 2);

        for (int i = 0; i < 8; i++)
            uvram_write(dstBase + HUDXY(22 + i, 25), 0x28D7);

        ushort[] kHudEquipmentDungeonItemText = VersionTables.Words("kHudEquipmentDungeonItemText", new ushort[] {
            0x2479, 0x247a, 0x247b, 0x247c, 0x248c, 0x24f5, 0x24f5, 0x24f5,
            0x2469, 0x246a, 0x246b, 0x246c, 0x246d, 0x246e, 0x246f, 0x24f5,
        });
        for (int i = 0; i < 8; i++)
        {
            uvram_write(dstBase + HUDXY(22 + i, 22), kHudEquipmentDungeonItemText[i]);
            uvram_write(dstBase + HUDXY(22 + i, 26), kHudEquipmentDungeonItemText[8 + i]);
        }

        if (cur_palace_index_x2 == 0xff)
        {
            for (int i = 0; i < 8; i++)
                uvram_write(dstBase + HUDXY(22 + i, 26), 0x24F5);
            Hud_DrawItem(dstBase + HUDXY(25, 27), kHudItemHeartPieces[link_heart_pieces]);
        }
        Hud_DrawItem(dstBase + HUDXY(22, 23), kHudItemSword[link_sword_type == 0xff ? 0 : link_sword_type]);
        Hud_DrawItem(dstBase + HUDXY(25, 23), kHudItemShield[link_shield_type]);
        Hud_DrawItem(dstBase + HUDXY(28, 23), kHudItemArmor[link_armor]);

        ItemBoxGfx[] kHudItemPalaceItem = {
            new(0x28d6, 0x68d6, 0x28e6, 0x28e7),
            new(0x354b, 0x354c, 0x354d, 0x354e),
        };
        ItemBoxGfx[] kHudItemDungeonMap = {
            new(0x28de, 0x28df, 0x28ee, 0x28ef),
        };
        ItemBoxGfx[] kHudItemDungeonCompass = {
            new(0x24bf, 0x64bf, 0x2ccf, 0x6ccf),
        };
        if (DungeonStore.IsMod(cur_palace_index_x2) ? DungeonStore.Has(cur_palace_index_x2, DungeonStore.BigKey) :   // port
            cur_palace_index_x2 != 0xff &&
           ((link_bigkey << (int)(cur_palace_index_x2 >> 1)) & 0x8000) != 0)
        {
            if (!GameHost.Menus.HideMenuBigKey)   // port: a mod draws its own big key there
                Hud_DrawItem(dstBase + HUDXY(28, 27), kHudItemPalaceItem[CheckPalaceItemPosession()]);
        }
        if (DungeonStore.IsMod(cur_palace_index_x2) ? DungeonStore.Has(cur_palace_index_x2, DungeonStore.Map) :   // port
            cur_palace_index_x2 != 0xff &&
           ((link_dungeon_map << (int)(cur_palace_index_x2 >> 1)) & 0x8000) != 0)
        {
            Hud_DrawItem(dstBase + HUDXY(22, 27), kHudItemDungeonMap[0]);
        }
        if (DungeonStore.IsMod(cur_palace_index_x2) ? DungeonStore.Has(cur_palace_index_x2, DungeonStore.Compass) :   // port
            cur_palace_index_x2 != 0xff &&
           ((link_compass << (int)(cur_palace_index_x2 >> 1)) & 0x8000) != 0)
        {
            Hud_DrawItem(dstBase + HUDXY(25, 27), kHudItemDungeonCompass[0]);
        }
    }

    private static void Hud_IntToDecimal(uint number, byte[] outArr)
    {
        outArr[0] = (byte)(number / 1000 + 0x90);
        number %= 1000;
        outArr[1] = (byte)(number / 100 + 0x90);
        number %= 100;
        outArr[2] = (byte)(number / 10 + 0x90);
        outArr[3] = (byte)(number % 10 + 0x90);
    }

    public static bool Hud_RefillHealth()
    {
        if (link_health_current >= link_health_capacity)
        {
            link_health_current = link_health_capacity;
            link_hearts_filler = 0;
            return (is_doing_heart_animation == 0);
        }
        link_hearts_filler = 160;
        return false;
    }

    private static void Hud_AnimateHeartRefill()
    {
        if (ExtStats.On) { Hud_AnimateHeartRefillExt(); return; }   // port: Link's counters past the game's limits (mods)
        if (--animate_heart_refill_countdown != 0)
            return;
        ushort n = (ushort)(((ushort)((link_health_current & ~7) - 1) >> 3) << 1);
        int pBase = PwStatus ? kPwHearts : HUDXY(20, 1);
        if (n >= 20)
        {
            n -= 20;
            pBase += 0x20;
        }
        n &= 0xff;
        animate_heart_refill_countdown = 1;

        ReadOnlySpan<ushort> kAnimHeartPartial = [0x24A3, 0x24A4, 0x24A3, 0x24A0];
        hud_write(pBase + (n >> 1), kAnimHeartPartial[animate_heart_refill_countdown_subpos]);

        animate_heart_refill_countdown_subpos = (byte)((animate_heart_refill_countdown_subpos + 1) & 3);
        if (animate_heart_refill_countdown_subpos == 0)
        {
            Hud_Rebuild();
            is_doing_heart_animation = 0;
        }
    }

    public static bool Hud_RefillMagicPower()
    {
        if (link_magic_power >= 0x80)
            return true;
        link_magic_filler = 0x80;
        return false;
    }

    public static void Hud_RestoreTorchBackground()
    {
        if (!GameHost.World.LampLights(link_item_torch != 0) || dung_want_lights_out == 0 || hdr_dungeon_dark_with_lantern != 0 ||   // port: Game.Rules.World
            dung_num_lit_torches != 0)
            return;
        hdr_dungeon_dark_with_lantern = 1;
        if (dung_hdr_bg2_properties != 2)
            TS_copy = 1;
    }

    public static void Hud_RebuildIndoor()
    {
        overworld_fixed_color_plusminus = 0;
        link_num_keys = GameHost.KeysOutsideDungeons;   // port: universal keys
        Hud_Rebuild();
    }

    private static void Hud_UpdateItemBox()
    {
        if (PwStatus)
        {
            PwStatus_ItemBox();
            return;
        }
        if (ModItems_Equipped)   // port: a mod's item on Y; the mods' layer draws its icon over the box
            Hud_DrawItem_Hud(HUDXY(5, 1), kModItemEmpty);
        else if (hud_cur_item != 0)
            Hud_DrawItem_Hud(HUDXY(5, 1), Hud_GetIconForItem(hud_cur_item));
    }

    private static void Hud_UpdateHearts_Inner(int dstIdx, ReadOnlySpan<ushort> src, int n)
    {
        int x = 0;
        while (n > 0)
        {
            if (x >= 10)
            {
                dstIdx += 0x20;
                x = 0;
            }
            hud_write(dstIdx + x, src[n >= 5 ? 2 : 1]);
            x++;
            n -= 8;
        }
    }

    private static void Hud_Update_Hearts()
    {
        if (PwStatus)
        {
            PwStatus_Hearts();
            return;
        }
        if (ExtStats.On) { Hud_Update_HeartsExt(); return; }   // port: Link's counters past the game's limits (mods)
        ReadOnlySpan<ushort> kHudItemBoxTab1 = [0x24A2, 0x24A2, 0x24A2];
        ReadOnlySpan<ushort> kHudItemBoxTab2 = [0x24A2, 0x24A1, 0x24A0];
        Hud_UpdateHearts_Inner(HUDXY(20, 1), kHudItemBoxTab1, link_health_capacity);
        Hud_UpdateHearts_Inner(HUDXY(20, 1), kHudItemBoxTab2, (link_health_current + 3) & ~3);
    }

    private static void Hud_Update_Magic()
    {
        if (PwStatus)
            return;   // (in PwStatus_Counters)
        int dst = HUDXY(2, 0);
        if (link_magic_consumption >= 1)
        {
            hud_write(dst + HUDXY(0, 0), 0x28F7);
            bool quarter = link_magic_consumption >= 2 && GameHost.PortAdditions;   // port: a mod's quarter magic
            hud_write(dst + HUDXY(1, 0), quarter ? (ushort)(0x2800 | LoadGfx.HudQuarterTile) : (ushort)0x2851);
            hud_write(dst + HUDXY(2, 0), quarter ? (ushort)(0x2801 + LoadGfx.HudQuarterTile) : (ushort)0x28FA);
        }
        int idx = (link_magic_power + 7) >> 3;
        hud_write(dst + HUDXY(1, 1), kUpdateMagicPowerTilemap[idx, 0]);
        hud_write(dst + HUDXY(1, 2), kUpdateMagicPowerTilemap[idx, 1]);
        hud_write(dst + HUDXY(1, 3), kUpdateMagicPowerTilemap[idx, 2]);
        hud_write(dst + HUDXY(1, 4), kUpdateMagicPowerTilemap[idx, 3]);
    }

    private static void Hud_Update_Inventory()
    {
        if (PwStatus)
        {
            PwStatus_Counters();
            return;
        }
        if (ExtStats.On) { Hud_Update_InventoryExt(); return; }   // port: Link's counters past the game's limits (mods)
        byte[] d = new byte[4];
        Hud_IntToDecimal(link_rupees_actual, d);

        ushort base_tile_normal = 0x2400;
        ushort base_tile_max = (Features.enhanced_features0 & kFeatures0_ShowMaxItemsInYellow) != 0 ? (ushort)0x3400 : (ushort)0x2400;

        int inv_offs = (d[0] == 0x90 && !WideCounters) ? 1 : 0;   // port: the host's capacity of four digits always shows them

        ReadOnlySpan<ushort> kHudInventoryBg = [
            0x207f, 0x207f, 0x3ca8, 0x207f, 0x207f, 0x2c88, 0x2c89, 0x207f, 0x20a7, 0x20a9, 0x207f, 0x2871, 0x207f,
            0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f,
        ];

        int dstIdx = HUDXY(8, 0);
        for (int i = 0; i < 12; i++)
            hud_write(dstIdx + HUDXY(0, 0) + i, kHudInventoryBg[inv_offs + i]);
        for (int i = 0; i < 12; i++)
            hud_write(dstIdx + HUDXY(0, 1) + i, kHudInventoryBg[13 + inv_offs + i]);

        if (link_item_bow != 0)
        {
            if (link_item_bow >= 3)
            {
                int silver = inv_offs == 0 && GameHost.PortAdditions ? 16 : 15;   // port: four digits of rupees move the plain arrow, the C leaves the silver one behind
                hud_write(HUDXY(silver, 0), 0x2486);
                hud_write(HUDXY(silver + 1, 0), 0x2487);
                link_item_bow = (byte)(link_num_arrows != 0 ? 4 : 3);
            }
            else
            {
                link_item_bow = (byte)(link_num_arrows != 0 ? 2 : 1);
            }
        }

        ushort base_tile = (link_rupees_actual == MaxRupees()) ? base_tile_max : base_tile_normal;
        if (inv_offs == 0)
        {
            dstIdx++;
            hud_write(dstIdx + HUDXY(-1, 1), (ushort)(base_tile | d[0]));
        }
        hud_write(dstIdx + HUDXY(0, 1), (ushort)(base_tile | d[1]));
        hud_write(dstIdx + HUDXY(1, 1), (ushort)(base_tile | d[2]));
        hud_write(dstIdx + HUDXY(2, 1), (ushort)(base_tile | d[3]));

        Hud_IntToDecimal(link_item_bombs, d);
        base_tile = (link_item_bombs == BombCapacity()) ? base_tile_max : base_tile_normal;
        hud_write(dstIdx + HUDXY(4, 1), (ushort)(base_tile | d[2]));
        hud_write(dstIdx + HUDXY(5, 1), (ushort)(base_tile | d[3]));

        Hud_IntToDecimal(link_num_arrows, d);
        base_tile = (link_num_arrows == ArrowCapacity()) ? base_tile_max : base_tile_normal;
        hud_write(dstIdx + HUDXY(7, 1), (ushort)(base_tile | d[2]));
        hud_write(dstIdx + HUDXY(8, 1), (ushort)(base_tile | d[3]));

        d[3] = 0x7f;
        if (link_num_keys != 0xff)
            Hud_IntToDecimal(link_num_keys, d);
        hud_write(dstIdx + HUDXY(10, 1), (ushort)(0x2400 | d[3]));
        if (WideCounters && link_num_keys != 0xff && link_num_keys >= 10)   // port: ten keys and more
            hud_write(dstIdx + HUDXY(9, 1), (ushort)(0x2400 | d[2]));
        if (hud_read(dstIdx + HUDXY(10, 1)) == 0x247f || GameHost.Menus.HideHudKeyIcon)   // port: a mod draws its own key
            hud_write(dstIdx + HUDXY(10, 0), 0x247f);
    }

    public static void Hud_Rebuild()
    {
        if (PwStatus)
        {
            PwStatus_Rebuild();
            return;
        }
        if (hud_read(HUDXY(8, 2)) == 0)
        {
            for (int i = 0; i < 165; i++)
                hud_write(i, 0x207f);
        }

        ReadOnlySpan<ushort> kHudTilemapLeftPart = [
            0x207f, 0x207f, 0x2850, 0xa856, 0x2852, 0x285b, 0x285b, 0x285c,
            0x207f, 0x207f, 0x2854, 0x2871, 0x2858, 0x207f, 0x207f, 0x285d,
            0x207f, 0x207f, 0x2854, 0x304e, 0x2858, 0x207f, 0x207f, 0x285d,
            0x207f, 0x207f, 0x2854, 0x305e, 0x2859, 0xa85b, 0xa85b, 0xa85c,
            0x207f, 0x207f, 0x2854, 0x305e, 0x6854, 0x207f, 0x207f, 0x207f,
            0x207f, 0x207f, 0xa850, 0x2856, 0xe850, 0, 0, 0,
        ];
        DrawHudComponents(0, kHudTilemapLeftPart, 8, 6);

        ushort[] kHudTilemapRightPart = VersionTables.WordsPrefix("kHudTilemapRightPart", new ushort[] {
            0x207f, 0x207f, 0x288b, 0x288f, 0x24ab, 0x24ac, 0x688f, 0x688b, 0x207f, 0x207f, 0x207f, 0x207f,
            0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f,
            0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f,
            0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f,
            0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f, 0x207f,
        });
        DrawHudComponents(HUDXY(20, 0), kHudTilemapRightPart, 12, 5);

        Hud_Update_Hearts();
        Hud_Update_Magic();
        Hud_Update_Inventory();
        Hud_UpdateItemBox();
        flag_update_hud_in_nmi++;
    }

    public static ushort[] Hud_GetItemBoxPtr(int item)
    {
        // kHudItemBoxGfxPtrs[item]->v: flattened so callers can do pointer arithmetic (4 uint16 per entry)
        ItemBoxGfx[] t = PwMenu ? PwIconsOf(item) : kHudItemBoxGfxPtrs[item];
        ushort[] v = new ushort[t.Length * 4];
        for (int i = 0; i < t.Length; i++)
        {
            v[i * 4 + 0] = t[i].v0; v[i * 4 + 1] = t[i].v1;
            v[i * 4 + 2] = t[i].v2; v[i * 4 + 3] = t[i].v3;
        }
        return v;
    }

    public static void Hud_HandleItemSwitchInputs()
    {
        if (!(GameHost.Menus.LRSwapItems ?? (Features.enhanced_features0 & kFeatures0_SwitchLR) != 0))   // port: the host's word first
            return;
        if (ParallelWorlds.Looks)   // port: X with L or R has its own use there
            return;
        ItemLine_Hold();   // port: L or R kept down

        bool direction;

        if ((filtered_joypad_L & kJoypadL_L) != 0 && hud_cur_item_l == 0)
            direction = (hud_cur_item_r != 0);
        else if ((filtered_joypad_L & kJoypadL_R) != 0 && hud_cur_item_r == 0)
            direction = true;
        else
            return;

        byte item = ItemOnY, bottle = link_item_bottle_index;
        for (int i = 0; i < kHudItemCount; i++)
        {
            if (!direction)
                Hud_GotoPrevItem_Direct(ref item, 1);
            else
                Hud_GotoNextItem_Direct(ref item, 1);
            if (Hud_DoWeHaveThisItem(item) && ((Features.enhanced_features0 & kFeatures0_SwitchLRLimit) == 0 || Hud_GetItemPosition(item) <= 3))
            {
                link_item_bottle_index = bottle;   // (a bottle looked at is not yet the one in use)
                if (item != ItemOnY)
                {
                    PutOnY(item);
                    sound_effect_2 = 32;
                    Hud_UpdateEquippedItem();
                    Hud_UpdateItemBox();
                    flag_update_hud_in_nmi++;
                }
                return;
            }
        }
        link_item_bottle_index = bottle;
    }

    // Direct ref-based versions for Hud_HandleItemSwitchInputs (operates on local var)
    private static void Hud_GotoPrevItem_Direct(ref byte item, byte first_item_index)
    {
        if (get_hud_inventory_order(0) != 0)
        {
            int pos = Hud_GetItemPosition(item);
            item = (pos == 0 && first_item_index == 0) ? (byte)0 :
                get_hud_inventory_order((pos <= 0 ? kHudItemCount : pos) - 1);
        }
        else
        {
            item = (item > first_item_index) ? (byte)(item - 1) : (byte)kHudItemCount;
        }
    }

    private static void Hud_GotoNextItem_Direct(ref byte item, byte first_item_index)
    {
        if (get_hud_inventory_order(0) != 0)
        {
            int i = Hud_GetItemPosition(item);
            item = get_hud_inventory_order(((uint)i >= kHudItemCount - 1) ? 0 : i + 1);
        }
        else
        {
            item = (item < kHudItemCount) ? (byte)(item + 1) : first_item_index;
        }
    }

    private static void Hud_ReorderItem(int direction)
    {
        if (get_hud_inventory_order(0) == 0)
        {
            for (int i = 0; i < 24; i++)
                set_hud_inventory_order(i, (byte)(i + 1));
        }
        int old_pos = Hud_GetItemPosition(hud_cur_item), new_pos = old_pos + direction;
        if (new_pos < 0)
            new_pos += kHudItemCount;
        else if (new_pos >= kHudItemCount)
            new_pos -= kHudItemCount;
        byte t = get_hud_inventory_order(old_pos);
        set_hud_inventory_order(old_pos, get_hud_inventory_order(new_pos));
        set_hud_inventory_order(new_pos, t);
        Hud_DrawYButtonItems();
        sound_effect_2 = 32;
    }
}
