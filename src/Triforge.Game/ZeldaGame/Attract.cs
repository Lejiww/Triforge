using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.ZeldaRtl;
using static Triforge.ZeldaGame.Sprite;
using static Triforge.ZeldaGame.LoadGfx;
using static Triforge.ZeldaGame.Overworld;
using static Triforge.ZeldaGame.Ending;
using Triforge.Snes;

namespace Triforge.ZeldaGame;

public static partial class Attract
{
    private static bool sign8(int v) => (v & 0x80) != 0;
    private static bool sign16(int v) => (v & 0x8000) != 0;

    // AttractOamInfo: { x, y, charnum, flags, ext }
    private struct AttractOamInfo
    {
        public sbyte x, y;
        public byte c, f, e;
        public AttractOamInfo(int x, int y, int c, int f, int e)
        {
            this.x = (sbyte)x; this.y = (sbyte)y;
            this.c = (byte)c; this.f = (byte)f; this.e = (byte)e;
        }
    }

    // ========== DATA TABLES ==========

    private static readonly ushort[] kMapMode_Zooms1 = {
        375, 374, 373, 373, 372, 371, 371, 370, 369, 369, 368, 367, 367, 366, 365, 365,
        364, 363, 363, 361, 361, 360, 359, 359, 358, 357, 357, 356, 355, 355, 354, 354,
        353, 352, 352, 351, 351, 350, 349, 349, 348, 348, 347, 346, 346, 345, 345, 344,
        343, 343, 342, 342, 341, 341, 340, 339, 339, 338, 338, 337, 337, 336, 335, 335,
        334, 334, 333, 333, 332, 332, 331, 331, 330, 330, 328, 327, 327, 326, 326, 325,
        325, 324, 324, 323, 323, 322, 322, 321, 321, 320, 320, 319, 319, 318, 318, 317,
        317, 316, 316, 315, 315, 314, 314, 313, 313, 312, 312, 311, 311, 310, 310, 309,
        309, 309, 308, 308, 307, 307, 306, 306, 305, 305, 304, 304, 303, 303, 303, 302,
        302, 301, 301, 300, 300, 299, 299, 299, 298, 298, 297, 297, 295, 295, 294, 294,
        294, 293, 293, 292, 292, 292, 291, 291, 290, 290, 289, 289, 289, 288, 288, 287,
        287, 287, 286, 286, 285, 285, 285, 284, 284, 283, 283, 283, 282, 282, 281, 281,
        281, 280, 280, 279, 279, 279, 278, 278, 278, 277, 277, 276, 276, 276, 275, 275,
        275, 274, 274, 273, 273, 273, 272, 272, 272, 271, 271, 271, 270, 270, 269, 269,
        269, 268, 268, 268, 267, 267, 267, 266, 266, 266, 265, 265, 265, 264, 264, 264,
        263, 263, 262, 262, 262, 261, 261, 261, 260, 260, 260, 259, 259, 259, 258, 258,
    };

    private static readonly ushort[] kMapMode_Zooms2 = {
        136, 136, 135, 135, 135, 135, 135, 134, 134, 134, 133, 133, 133, 133, 132, 132,
        132, 132, 132, 131, 131, 131, 130, 130, 130, 130, 130, 129, 129, 129, 129, 129,
        128, 128, 128, 127, 127, 127, 127, 127, 126, 126, 126, 126, 126, 125, 125, 125,
        124, 124, 124, 124, 124, 124, 123, 123, 123, 123, 123, 122, 122, 122, 121, 121,
        121, 121, 121, 121, 120, 120, 120, 120, 120, 120, 119, 119, 119, 118, 118, 118,
        118, 118, 118, 117, 117, 117, 117, 117, 117, 116, 116, 116, 116, 115, 115, 115,
        115, 115, 115, 114, 114, 114, 114, 114, 114, 113, 113, 113, 113, 112, 112, 112,
        112, 112, 112, 112, 111, 111, 111, 111, 111, 111, 110, 110, 110, 110, 110, 109,
        109, 109, 109, 109, 109, 108, 108, 108, 108, 108, 108, 108, 107, 107, 107, 107,
        107, 106, 106, 106, 106, 106, 106, 106, 105, 105, 105, 105, 105, 105, 105, 104,
        104, 104, 104, 104, 103, 103, 103, 103, 103, 103, 103, 103, 102, 102, 102, 102,
        102, 102, 102, 101, 101, 101, 101, 101, 101, 100, 100, 100, 100, 100, 100, 100,
        100,  99,  99,  99,  99,  99,  99,  99,  99,  98,  98,  98,  98,  98,  97,  97,
         97,  97,  97,  97,  97,  97,  97,  96,  96,  96,  96,  96,  96,  96,  96,  96,
         95,  95,  95,  95,  95,  95,  95,  94,  94,  94,  94,  94,  94,  94,  94,  94,
    };

    private static readonly byte[] kAttract_Legendgraphics_0 = {
        0x61, 0x65, 0x40, 0x28,    0, 0x35, 0x61, 0x85, 0x40, 0x28, 0x10, 0x35, 0x61, 0xa5,    0, 0x29,
           1, 0x35,    2, 0x35,    1, 0x35,    2, 0x35,    1, 0x35,    2, 0x35,    1, 0x35,    2, 0x35,
           1, 0x35,    3, 0x31,    3, 0x71,    2, 0x35,    1, 0x35,    2, 0x35,    1, 0x35,    2, 0x35,
           1, 0x35,    2, 0x35,    1, 0x35,    2, 0x35,    1, 0x35, 0x61, 0xc5,    0, 0x29, 0x11, 0x35,
        0x12, 0x35, 0x11, 0x35, 0x12, 0x35, 0x11, 0x35, 0x12, 0x35, 0x11, 0x35, 0x12, 0x35, 0x11, 0x35,
        0x13, 0x35, 0x13, 0x75, 0x12, 0x35, 0x11, 0x35, 0x12, 0x35, 0x11, 0x35, 0x12, 0x35, 0x11, 0x35,
        0x12, 0x35, 0x11, 0x35, 0x12, 0x35, 0x11, 0x35, 0x61, 0xe5,    0, 0x29, 0x20, 0x35, 0x21, 0x35,
        0x20, 0x35, 0x21, 0x35, 0x20, 0x35, 0x21, 0x35, 0x20, 0x35, 0x21, 0x35, 0x20, 0x35, 0x21, 0x35,
        0x20, 0x35, 0x21, 0x35, 0x20, 0x35, 0x21, 0x35, 0x20, 0x35, 0x21, 0x35, 0x20, 0x35, 0x21, 0x35,
        0x20, 0x35, 0x21, 0x35, 0x20, 0x35, 0x62,    5, 0x40, 0x28,    0, 0xb5, 0xff, 0x61,
    };

    private static readonly byte[] kAttract_Legendgraphics_1 = {
        0x61, 0x65, 0x40, 0x28,    0, 0x35, 0x61, 0x85,    0, 0x13, 0x10, 0x35, 0x4e, 0x75, 0x6e, 0x35,
        0x10, 0x35, 0x4e, 0x35, 0x10, 0x35, 0x4c, 0x35, 0x10, 0x35, 0x4e, 0x75, 0x49, 0x35, 0x61, 0x8f,
        0x40,    8, 0x10, 0x35, 0x61, 0x94,    0,  0xb, 0x4e, 0x75, 0x6e, 0x35, 0x10, 0x35, 0x4e, 0x35,
        0x10, 0x35, 0x4c, 0x35, 0x61, 0xa5,    0, 0x29, 0x5f, 0x75, 0x5e, 0x75, 0x7e, 0x35, 0x7f, 0x35,
        0x5e, 0x35, 0x5f, 0x35, 0x4d, 0x35, 0x5f, 0x75, 0x5e, 0x75, 0x4a, 0x35, 0x4b, 0x35, 0x10, 0x35,
        0x49, 0x75, 0x10, 0x35, 0x5f, 0x75, 0x5e, 0x75, 0x7e, 0x35, 0x7f, 0x35, 0x5e, 0x35, 0x5f, 0x35,
        0x4d, 0x35, 0x61, 0xc5,    0, 0x29, 0x50, 0x35, 0x51, 0x35, 0x52, 0x35, 0x53, 0x35, 0x54, 0x35,
        0x55, 0x35, 0x56, 0x35, 0x57, 0x35, 0x58, 0x35, 0x59, 0x35, 0x5a, 0x35, 0x5b, 0x35, 0x5c, 0x35,
        0x5d, 0x35, 0x50, 0x35, 0x51, 0x35, 0x52, 0x35, 0x53, 0x35, 0x54, 0x35, 0x55, 0x35, 0x56, 0x35,
        0x61, 0xe5,    0, 0x29, 0x60, 0x35, 0x61, 0x35, 0x62, 0x35, 0x63, 0x35, 0x64, 0x35, 0x65, 0x35,
        0x66, 0x35, 0x67, 0x35, 0x68, 0x35, 0x69, 0x35, 0x6a, 0x35, 0x6b, 0x35, 0x6c, 0x35, 0x6d, 0x35,
        0x60, 0x35, 0x61, 0x35, 0x62, 0x35, 0x63, 0x35, 0x64, 0x35, 0x65, 0x35, 0x66, 0x35, 0x62,    5,
           0, 0x29, 0x70, 0x35, 0x71, 0x35, 0x72, 0x35, 0x73, 0x35, 0x74, 0x35, 0x75, 0x35, 0x76, 0x35,
        0x77, 0x35, 0x78, 0x35, 0x79, 0x35, 0x7a, 0x35, 0x7b, 0x35, 0x7c, 0x35, 0x7d, 0x35, 0x70, 0x35,
        0x71, 0x35, 0x72, 0x35, 0x73, 0x35, 0x74, 0x35, 0x75, 0x35, 0x76, 0x35, 0xff, 0x61,
    };

    private static readonly byte[] kAttract_Legendgraphics_2 = {
        0x61, 0x65, 0x40, 0x28,    0, 0x35, 0x61, 0x85, 0x40, 0x28, 0x10, 0x35, 0x61, 0xa5,    0, 0x1d,
        0x22, 0x35, 0x23, 0x35, 0x10, 0x35, 0x22, 0x35, 0x23, 0x35, 0x10, 0x35, 0x22, 0x35, 0x23, 0x35,
        0x10, 0x35, 0x22, 0x35, 0x23, 0x35, 0x10, 0x35, 0x10, 0x75, 0x23, 0x75, 0x22, 0x75, 0x61, 0xb4,
        0x40,    6, 0x10, 0x35, 0x61, 0xb8,    0,    3, 0x23, 0x75, 0x22, 0x75, 0x61, 0xc5,    0, 0x29,
           4, 0x35,    5, 0x35,    6, 0x35,    4, 0x35,    5, 0x35,    6, 0x35,    4, 0x35,    5, 0x35,
           6, 0x35,    4, 0x35,    5, 0x35,    6, 0x35,    6, 0x75,    5, 0x75,    4, 0x75, 0x10, 0x75,
        0x23, 0x75, 0x22, 0x75,    6, 0x75,    5, 0x75,    4, 0x75, 0x61, 0xe5,    0, 0x29, 0x14, 0x35,
        0x15, 0x35, 0x16, 0x35, 0x14, 0x35, 0x15, 0x35, 0x16, 0x35, 0x14, 0x35, 0x15, 0x35, 0x16, 0x35,
        0x14, 0x35, 0x15, 0x35, 0x16, 0x35, 0x16, 0x75, 0x15, 0x75, 0x14, 0x75,    6, 0x75,    5, 0x75,
           4, 0x75, 0x16, 0x75, 0x15, 0x75, 0x14, 0x75, 0x62,    5,    0, 0x29, 0x24, 0x35, 0x25, 0x35,
        0x26, 0x35, 0x24, 0x35, 0x25, 0x35, 0x26, 0x35, 0x24, 0x35, 0x25, 0x35, 0x26, 0x35, 0x24, 0x35,
        0x25, 0x35, 0x26, 0x35, 0x26, 0x75, 0x25, 0x75, 0x24, 0x75, 0x26, 0x75, 0x25, 0x75, 0x24, 0x75,
        0x26, 0x75, 0x25, 0x75, 0x24, 0x75, 0xff, 0x61,
    };

    private static readonly byte[] kAttract_Legendgraphics_3 = {
        0x61, 0x65,    0, 0x29,    0, 0x35,    0, 0x35, 0x1b, 0x35, 0x30, 0x35, 0x31, 0x35, 0x32, 0x35,
           0, 0x35,    0, 0x35,    0, 0x35, 0x33, 0x35, 0x41, 0x35, 0x41, 0x75, 0x33, 0x75,    0, 0x75,
           0, 0x75,    0, 0x75, 0x32, 0x75, 0x31, 0x75, 0x30, 0x75, 0x1b, 0x75,    0, 0x75, 0x61, 0x85,
        0x40, 0x1e, 0x10, 0x35, 0x61, 0x86,    0,    9, 0x34, 0x35,  0xb, 0x35, 0x40, 0x35, 0x41, 0x35,
        0x42, 0x35, 0x61, 0x95,    0,    9, 0x42, 0x75, 0x41, 0x75, 0x40, 0x75,  0xb, 0x75, 0x34, 0x75,
        0x61, 0xa5,    0, 0x29, 0x43, 0x35, 0x44, 0x35,    7, 0x35,    8, 0x35,    9, 0x35,  0xa, 0x35,
        0x10, 0x35,  0xc, 0x35,  0xd, 0x35,  0xe, 0x35,  0xf, 0x35,  0xf, 0x75,  0xe, 0x75,  0xd, 0x75,
         0xc, 0x75, 0x10, 0x75,  0xa, 0x75,    9, 0x75,    8, 0x75,    7, 0x75, 0x44, 0x75, 0x61, 0xc5,
           0, 0x29, 0x35, 0x35, 0x36, 0x35, 0x17, 0x35, 0x18, 0x35, 0x19, 0x35, 0x1a, 0x35, 0x10, 0x35,
        0x1c, 0x35, 0x1d, 0x35, 0x1e, 0x35, 0x1f, 0x35, 0x1f, 0x75, 0x1e, 0x75, 0x1d, 0x75, 0x1c, 0x75,
        0x10, 0x75, 0x1a, 0x75, 0x19, 0x75, 0x18, 0x75, 0x17, 0x75, 0x36, 0x75, 0x61, 0xe5,    0, 0x29,
        0x45, 0x35, 0x46, 0x35, 0x27, 0x35, 0x28, 0x35, 0x29, 0x35, 0x2a, 0x35, 0x2b, 0x35, 0x2c, 0x35,
        0x2d, 0x35, 0x2e, 0x35, 0x2f, 0x35, 0x2f, 0x75, 0x2e, 0x75, 0x2d, 0x75, 0x2c, 0x75, 0x2b, 0x75,
        0x2a, 0x75, 0x29, 0x75, 0x28, 0x75, 0x27, 0x75, 0x46, 0x75, 0x62,    5,    0, 0x29, 0x47, 0x35,
        0x48, 0x35, 0x37, 0x35, 0x38, 0x35, 0x39, 0x35, 0x3a, 0x35, 0x3b, 0x35, 0x3c, 0x35, 0x3d, 0x35,
        0x3e, 0x35, 0x3f, 0x35, 0x3f, 0x75, 0x3e, 0x75, 0x3d, 0x75, 0x3c, 0x75, 0x3b, 0x75, 0x3a, 0x75,
        0x39, 0x75, 0x38, 0x75, 0x37, 0x75, 0x48, 0x75, 0xff, 0x00,
    };

    // ========== MODULE00_INTRO ==========
    // Delegates to Ending.Module00_Intro() which has the full implementation.
    public static void Module00_Intro()
    {
        Ending.Module00_Intro();
    }

    // ========== ATTRACT SPRITE DRAWING ==========

    // C: Attract_DrawSpriteSet2(const AttractOamInfo *p, int n) with p = &array[startIdx]
    private static void Attract_DrawSpriteSet2(AttractOamInfo[] p, int startIdx, int n)
    {
        int oam = Oam.oam_buf + (attract_oam_idx + 64) * 4;
        attract_oam_idx = (byte)(attract_oam_idx + n);
        for (; n-- != 0; oam += 4)
            Oam.SetOamPlain(oam, (byte)(attract_x_base + p[startIdx + n].x), (byte)(attract_y_base + p[startIdx + n].y), p[startIdx + n].c, p[startIdx + n].f, p[startIdx + n].e);
    }

    // Overload for starting at index 0
    private static void Attract_DrawSpriteSet2(AttractOamInfo[] p, int n)
    {
        Attract_DrawSpriteSet2(p, 0, n);
    }

    // ========== ZELDA PRISON SCENES ==========

    private static readonly AttractOamInfo[] kZeldaPrison_Oams0 = {
        new(5, 25, 0x6c, 0x38, 2),
        new(11, 25, 0x6c, 0x38, 2),
        new(0,  0, 0x84, 0x3b, 2),
        new(16,  0, 0x84, 0x7b, 2),
        new(0, 16, 0xa4, 0x3b, 2),
        new(16, 16, 0xa4, 0x7b, 2),
    };

    /// <summary>
    /// What the original's sprite-set drawing leaves in attract_var7 ($2D): the address of the last set's size, which
    /// the C writes as the USA's ROM leaves it; another version leaves its own address there (VersionTables;
    /// an empty table: a version whose code leaves nothing there).
    /// </summary>
    private static void LeaveSpriteSetPointer(string table, ushort usa)
    {
        ushort[] left = VersionTables.Words(table, new[] { usa });
        if (left.Length != 0)
            attract_var7 = left[0];
    }

    public static void Attract_ZeldaPrison_Case0()
    {
        if (attract_var4 == 0)
            attract_var5++;
        if ((frame_counter & 1) != 0)
            attract_vram_dst--;
        attract_x_base = 0x58;
        attract_y_base = attract_var9;
        Attract_DrawSpriteSet2(kZeldaPrison_Oams0, 6);
        LeaveSpriteSetPointer("kAttract_Var7_ZeldaPrison", 0xf8d9);
    }

    private static readonly AttractOamInfo[] kZeldaPrison_Oams1 = {
        new(5, 25, 0x6c, 0x38, 2), new(11, 25, 0x6c, 0x38, 2),
        new(0,  0, 0x84, 0x3b, 2), new(16,  0, 0x84, 0x7b, 2),
        new(0, 16, 0xa4, 0x3b, 2), new(16, 16, 0xa4, 0x7b, 2),

        new(5, 25, 0x6c, 0x38, 2), new(11, 25, 0x6c, 0x38, 2),
        new(0,  0, 0xc4, 0x3b, 2), new(16,  0, 0xc2, 0x3b, 2),
        new(0, 16, 0xe4, 0x3b, 2), new(16, 16, 0xe6, 0x3b, 2),

        new(5, 25, 0x6c, 0x38, 2), new(11, 25, 0x6c, 0x38, 2),
        new(0,  0, 0x88, 0x3b, 2), new(16,  0, 0x8a, 0x3b, 2),
        new(0, 16, 0xa8, 0x3b, 2), new(16, 16, 0xaa, 0x3b, 2),

        new(5, 25, 0x6c, 0x38, 2), new(11, 25, 0x6c, 0x38, 2),
        new(0,  0, 0x82, 0x3b, 2), new(16,  0, 0x82, 0x7b, 2),
        new(0, 16, 0xa2, 0x3b, 2), new(16, 16, 0xa2, 0x7b, 2),

        new(5, 25, 0x6c, 0x38, 2), new(11, 25, 0x6c, 0x38, 2),
        new(0,  0, 0x80, 0x3b, 2), new(16,  0, 0x80, 0x7b, 2),
        new(0, 16, 0xa0, 0x3b, 2), new(16, 16, 0xa0, 0x7b, 2),
    };

    public static void Attract_ZeldaPrison_Case1()
    {
        int k;
        bool textBranch = false;
        if (attract_var10 < 0x80)
        {
            Attract_ShowTimedTextMessage();
            if (oam_priority_value != 0)
                textBranch = true;
        }
        if (textBranch)
        {
            k = 4;
        }
        else if (attract_var9 != 0x6e)
        {
            attract_var9--;
            k = 0;
        }
        else
        {
            if (attract_var10 < 31 && (attract_var10 & 1) == 0)
                INIDISP_copy--;
            if (--attract_var10 == 0)
            {
                attract_sequence++;
                attract_state -= 2;
                return;
            }

            k = attract_var10 >= 0xc0 ? 0 :
                attract_var10 >= 0xb8 ? 1 :
                attract_var10 >= 0xb0 ? 2 :
                attract_var10 >= 0xa0 ? 3 : 4;
        }
        if ((frame_counter & 1) != 0)
            attract_vram_dst--;
        attract_x_base = 0x58;
        attract_y_base = attract_var9;
        Attract_DrawSpriteSet2(kZeldaPrison_Oams1, k * 6, 6);
    }

    public static void Attract_ZeldaPrison_DrawA()
    {
        int oam = Oam.oam_buf + (64 + attract_oam_idx) * 4;
        byte ext = (byte)(attract_x_base_hi != 0 ? 3 : 2);
        int j = (attract_var1 >> 3) & 1;
        Oam.SetOamPlain(oam + 0 * 4, attract_x_base, (byte)(attract_y_base + j), 6, 0x3d, ext);
        Oam.SetOamPlain(oam + 1 * 4, attract_x_base, (byte)(attract_y_base + 10), (byte)(j != 0 ? 10 : 8), 0x3d, ext);
        attract_oam_idx += 2;
    }

    // ========== MAIDEN WARP SCENES ==========

    public static void Attract_MaidenWarp_Case0()
    {
        if (attract_var11 != 0)
            attract_var5++;
    }

    private static readonly AttractOamInfo[] kZeldaPrison_MaidenWarpCase1_Oam = {
        new(0,  0, 0xce, 0x35, 0), new(28,  0, 0xce, 0x35, 0),
        new(-2,  3, 0x26, 0x75, 0), new(30,  3, 0x26, 0x35, 0),
        new(-2, 11, 0x36, 0x75, 0), new(30, 11, 0x36, 0x35, 0),
        new(0, 16, 0x26, 0x75, 0), new(28, 16, 0x26, 0x35, 0),
        new(0, 24, 0x36, 0x75, 0), new(28, 24, 0x36, 0x35, 0),
        new(2, 16, 0x20, 0x35, 2), new(18, 16, 0x20, 0x75, 2),
        new(2, 32, 0x20, 0xb5, 2), new(18, 32, 0x20, 0xf5, 2),
        new(0,  0, 0xce, 0x37, 0), new(28,  0, 0xce, 0x37, 0),
        new(-2,  3, 0x26, 0x77, 0), new(30,  3, 0x26, 0x37, 0),
        new(-2, 11, 0x36, 0x77, 0), new(30, 11, 0x36, 0x37, 0),
        new(0, 16, 0x26, 0x77, 0), new(28, 16, 0x26, 0x37, 0),
        new(0, 24, 0x36, 0x77, 0), new(28, 24, 0x36, 0x37, 0),
        new(2, 16, 0x22, 0x37, 2), new(18, 16, 0x22, 0x77, 2),
        new(2, 32, 0x22, 0xb7, 2), new(18, 32, 0x22, 0xf7, 2),
    };

    private static readonly byte[] kAttract_MaidenWarp_Case1_Num = { 2, 2, 2, 6, 6, 10, 10, 14 };

    public static void Attract_MaidenWarp_Case1()
    {
        int k = frame_counter >> 2 & 1;
        attract_x_base = 110;
        attract_y_base = 72;
        Attract_DrawSpriteSet2(kZeldaPrison_MaidenWarpCase1_Oam, k * 14, kAttract_MaidenWarp_Case1_Num[attract_var21 >> 1 & 7]);

        if (attract_var21 == 0 && attract_var20 == 0x70)
            sound_effect_2 = 0x27;

        if (attract_var21 == 15)
        {
            attract_var5++;
        }
        else
        {
            if (attract_var21 == 6)
            {
                intro_times_pal_flash = 0x90;
                sound_effect_2 = 0x2b;
            }
            if (attract_var20 != 0)
                attract_var20--;
            else
                attract_var21++;
        }
    }

    private static readonly byte[] kMaidenWarp_Case2_Num = { 4, 4, 8, 8, 12, 12, 14, 14 };

    private static readonly AttractOamInfo[] kAttract_MaidenWarpCase2_Oam = {
        new(0,  0, 0xce, 0x35, 0), new(28,  0, 0xce, 0x35, 0),
        new(-2,  3, 0x26, 0x75, 0), new(30,  3, 0x26, 0x35, 0),
        new(-2, 11, 0x36, 0x75, 0), new(30, 11, 0x36, 0x35, 0),
        new(0, 16, 0x26, 0x75, 0), new(28, 16, 0x26, 0x35, 0),
        new(0, 24, 0x36, 0x75, 0), new(28, 24, 0x36, 0x35, 0),
        new(2, 16, 0x20, 0x35, 2), new(18, 16, 0x20, 0x75, 2),
        new(2, 32, 0x20, 0xb5, 2), new(18, 32, 0x20, 0xf5, 2),
        new(0,  0, 0xce, 0x37, 0), new(28,  0, 0xce, 0x37, 0),
        new(-2,  3, 0x26, 0x77, 0), new(30,  3, 0x26, 0x37, 0),
        new(-2, 11, 0x36, 0x77, 0), new(30, 11, 0x36, 0x37, 0),
        new(0, 16, 0x26, 0x77, 0), new(28, 16, 0x26, 0x37, 0),
        new(0, 24, 0x36, 0x77, 0), new(28, 24, 0x36, 0x37, 0),
        new(2, 16, 0x22, 0x37, 2), new(18, 16, 0x22, 0x77, 2),
        new(2, 32, 0x22, 0xb7, 2), new(18, 32, 0x22, 0xf7, 2),
    };

    public static void Attract_MaidenWarp_Case2()
    {
        attract_x_base = 110;
        attract_y_base = 72;
        int k = frame_counter >> 2 & 1;
        int n = kMaidenWarp_Case2_Num[attract_var21 >> 1 & 7];
        Attract_DrawSpriteSet2(kAttract_MaidenWarpCase2_Oam, k * 14 + (14 - n), n);
        if (attract_var21 == 0)
        {
            if (--attract_var19 == 0)
                attract_var5++;
        }
        else
        {
            attract_var21--;
        }
    }

    private static readonly AttractOamInfo[] kAttract_MaidenWarpCase3_Oam = {
        new(0,  0, 0xc6, 0x3d, 2),
        new(0,  0, 0x24, 0x35, 2),
        new(16,  0, 0x24, 0x75, 2),
    };
    private static readonly byte[] kMaidenWarp_Case3_Xbase = { 0x78, 0x70 };

    public static void Attract_MaidenWarp_Case3()
    {
        if (attract_var21 == 6)
        {
            attract_var15++;
            sound_effect_1 = 51;
        }
        else if (attract_var21 == 0x40)
        {
            attract_var21 = 224;
            attract_var5++;
        }
        else if (attract_var21 < 0xf)
        {
            int k = attract_var21 >> 3 & 1;
            attract_x_base = kMaidenWarp_Case3_Xbase[k];
            attract_y_base = 0x60;
            Attract_DrawSpriteSet2(kAttract_MaidenWarpCase3_Oam, k, k != 0 ? 2 : 1);
        }
        attract_var21++;
    }

    public static void Attract_MaidenWarp_Case4()
    {
        Attract_ShowTimedTextMessage();
        if (oam_priority_value == 0)
        {
            if (attract_var21 < 31 && (attract_var21 & 1) == 0)
                INIDISP_copy--;
            if (--attract_var21 == 0)
                attract_var22++;
        }
    }

    // ========== DUNGEON LOADING HELPERS ==========

    public static void Dungeon_LoadAndDrawEntranceRoom(byte a)
    {
        attract_room_index = a;
        Dungeon.Dungeon_LoadEntrance();
        dung_num_lit_torches = 0;
        hdr_dungeon_dark_with_lantern = 0;
        Dungeon.Dungeon_LoadAndDrawRoom();
        Dungeon.Dungeon_ResetTorchBackgroundAndPlayer();
    }

    public static void Dungeon_SaveAndLoadLoadAllPalettes(byte a, byte k)
    {
        sprite_graphics_index = k;
        main_tile_theme_index = a;
        aux_tile_theme_index = a;
        InitializeTilesets();
        overworld_palette_aux_or_main = 0x200;
        flag_update_cgram_in_nmi++;
        Palette_BgAndFixedColor_Black();
        Palette_Load_Sp0L();
        Palette_Load_SpriteMain();
        Palette_Load_Sp5L();
        Palette_Load_Sp6L();
        Palette_Load_SpriteEnvironment_Dungeon();
        Palette_Load_HUD();
        Palette_Load_DungeonSet();
    }

    // ========== MODULE14_ATTRACT ==========

    public static void Module14_Attract()
    {
        byte st = attract_state;
        if (INIDISP_copy != 0 && INIDISP_copy != 128 && st != 0 && st != 2 && st != 6 && (filtered_joypad_H & 0x90) != 0)
            attract_state = st = 9;

        switch (st)
        {
            case 0: Attract_Fade(); break;
            case 1: Attract_InitGraphics(); break;
            case 2: Attract_FadeOutSequence(); break;
            case 3: Attract_LoadNewScene(); break;
            case 4: Attract_FadeInSequence(); break;
            case 5: Attract_EnactStory(); break;
            case 6: Attract_FadeOutSequence(); break;
            case 7: Attract_LoadNewScene(); break;
            case 8: Attract_EnactStory(); break;
            case 9: Attract_SkipToFileSelect(); break;
        }
    }

    // ========== ATTRACT SUBSTATES ==========

    // how long the attract mode's texts stay (as long as a version's texts: VersionTables)
    private static readonly ushort[] kAttract_LegendFrames = { 0x1010 };
    private static readonly ushort[] kAttract_ThroneRoomTextFrames = { 0x210 };
    private static readonly ushort[] kAttract_PrisonTextFrames = { 0x240 };

    public static void Attract_Fade()
    {
        if (!GameCode.Has(CodeDifference.TitleWithoutSword))
        {
            Intro_HandleAllTriforceAnimations();
            intro_did_run_step = 0;
            is_nmi_thread_active = 0;
            Intro_PeriodicSwordAndIntroFlash();
        }
        if (INIDISP_copy != 0)
        {
            INIDISP_copy--;
            return;
        }
        EnableForceBlank();
        irq_flag = 255;
        is_nmi_thread_active = 0;
        nmi_flag_update_polyhedral = 0;
        attract_state++;
    }

    public static void Attract_InitGraphics()
    {
        // memset(&attract_var12, 0, 0x51) - clear 0x51 bytes starting at attract_var12's address
        // attract_var12 is at g_ram offset 0x20 in the attract variable block
        // The C code clears from &attract_var12 for 0x51 bytes
        Array.Clear(Ram.g_ram, 0x20, 0x51);

        EraseTileMaps_normal();
        Attract_LoadBG3GFX();
        bool owPalette = !GameCode.Has(CodeDifference.AttractWithoutOverworldPalette);
        if (owPalette)
            overworld_palette_mode = 4;
        hud_palette = 1;
        overworld_palette_aux_or_main = 0;
        Palette_Load_HUD();
        overworld_palette_aux_or_main = 0x200;
        if (owPalette)
            Palette_Load_OWBGMain();
        Palette_Load_HUD();
        Palette_Load_LinkArmorAndGloves();
        main_palette_buffer[0x1d] = 0x3800;
        flag_update_cgram_in_nmi++;
        Ram.g_ram[0xEA] = 20; // BYTE(BG3VOFS_copy2) = 20
        Attract_BuildBackgrounds();
        messaging_module = 0;
        dialogue_message_index = 0x112;
        BG2VOFS_copy2 = 0;
        attract_legend_ctr = VersionTables.Words("kAttract_LegendFrames", kAttract_LegendFrames)[0];   // (as long as its text)
        attract_state += 3;
        ZeldaRtl.HdmaSetup(0xCFA87, 0xCFA94, 1, (byte)(SnesRegs.WH0 & 0xFF), (byte)(SnesRegs.WH2 & 0xFF), 0);
        HDMAEN_copy = 0xc0;

        W12SEL_copy = 0;
        W34SEL_copy = 0;
        WOBJSEL_copy = 0xb0;
        TMW_copy = 3;
        TSW_copy = 0;
        COLDATA_copy0 = 0x25;
        COLDATA_copy1 = 0x45;
        COLDATA_copy2 = 0x85;
        CGWSEL_copy = 0x10;
        CGADSUB_copy = 0xa3;

        music_control = 6;
        attract_legend_flag++;
    }

    public static void Attract_FadeInStep()
    {
        if (INIDISP_copy != 15)
        {
            if (sign8(--link_speed_setting))
            {
                INIDISP_copy++;
                link_speed_setting = 1;
            }
        }
        else
        {
            attract_var18++;
        }
    }

    public static void Attract_FadeInSequence()
    {
        if (INIDISP_copy != 15)
        {
            if (sign8(--link_speed_setting))
            {
                INIDISP_copy++;
                link_speed_setting = 1;
            }
        }
        else
        {
            attract_state++;
        }
    }

    public static void Attract_FadeOutSequence()
    {
        if (INIDISP_copy != 0)
        {
            if (sign8(--link_speed_setting))
            {
                INIDISP_copy--;
                link_speed_setting = 1;
            }
        }
        else
        {
            EnableForceBlank();
            EraseTileMaps_normal();
            attract_state++;
        }
    }

    // ========== SCENE LOADING ==========

    public static void Attract_LoadNewScene()
    {
        switch (attract_sequence)
        {
            case 0: AttractScene_PolkaDots(); break;
            case 1: AttractScene_WorldMap(); break;
            case 2: AttractScene_ThroneRoom(); break;
            case 3: Attract_PrepZeldaPrison(); break;
            case 4: Attract_PrepMaidenWarp(); break;
            case 5: AttractScene_EndOfStory(); break;
        }
    }

    public static void AttractScene_PolkaDots()
    {
        attract_next_legend_gfx = 0;
        attract_state++;
        INIDISP_copy = 0;
    }

    public static void AttractScene_WorldMap()
    {
        ZeldaRtl.PpuWrite(SnesRegs.BG1SC, 0x13);
        ZeldaRtl.PpuWrite(SnesRegs.BG2SC, 0x3);
        CGWSEL_copy = 0x80;
        CGADSUB_copy = 0x21;
        BGMODE_copy = 7;
        Messaging.WorldMap_LoadLightWorldMap();
        M7Y_copy = 0xed;
        M7X_copy = 0x100;
        BG1HOFS_copy = 0x80;
        BG1VOFS_copy = 0xc0;
        timer_for_mode7_zoom = 255;
        Attract_ControlMapZoom();
        attract_var10 = 1;
        attract_state++;
        INIDISP_copy = 0;
    }

    public static void AttractScene_ThroneRoom()
    {
        HDMAEN_copy = 0;
        CGWSEL_copy = 2;
        CGADSUB_copy = 0x20;
        misc_sprites_graphics_index = 10;
        LoadCommonSprites();
        ushort bak0 = attract_var12;
        ushort bak1 = BitConverter.ToUInt16(Ram.g_ram, 0x22); // WORD(attract_state)
        Dungeon_LoadAndDrawEntranceRoom(0x74);
        BitConverter.GetBytes(bak1).CopyTo(Ram.g_ram, 0x22); // WORD(attract_state) = bak1
        attract_var12 = bak0;
        palette_main_indoors = 0;
        palette_sp0l = 0;
        palette_sp5l = 14;
        palette_sp6l = 3;
        Dungeon_SaveAndLoadLoadAllPalettes(0, 0x7e);

        main_palette_buffer[0x1d] = 0x3800;
        messaging_module = 0;
        dialogue_message_index = 0x113;
        attract_var10 = 2;
        attract_var13 = 0xe0;
        oam_priority_value = VersionTables.Words("kAttract_ThroneRoomTextFrames", kAttract_ThroneRoomTextFrames)[0];

        Attract_PrepFinish();
    }

    public static void Attract_PrepFinish()
    {
        attract_state++;
        INIDISP_copy = 0;
        Ram.g_ram[0xEA] = 0; // BYTE(BG3VOFS_copy2) = 0
        BG2HOFS_copy &= 0x1ff;
        BG2VOFS_copy &= 0x1ff;
        BG2HOFS_copy2 &= 0x1ff;
        BG2VOFS_copy2 &= 0x1ff;
    }

    public static void Attract_PrepZeldaPrison()
    {
        CGWSEL_copy = 0;
        CGADSUB_copy = 0;

        ushort bak0 = attract_var12;
        ushort bak1 = BitConverter.ToUInt16(Ram.g_ram, 0x22); // WORD(attract_state)
        Dungeon_LoadAndDrawEntranceRoom(0x73);
        BitConverter.GetBytes(bak1).CopyTo(Ram.g_ram, 0x22); // WORD(attract_state) = bak1
        attract_var12 = bak0;

        palette_main_indoors = 2;
        palette_sp0l = 0;
        palette_sp5l = 14;
        palette_sp6l = 3;
        Dungeon_SaveAndLoadLoadAllPalettes(1, 0x7f);
        main_palette_buffer[0x1d] = 0x3800;

        messaging_module = 0;
        dialogue_message_index = 0x114;

        attract_var9 = 148;
        attract_vram_dst = 0x68;
        attract_var1 = 0;
        attract_var3 = 0;
        attract_x_base_hi = 0;
        attract_var17 = 0;
        attract_var18 = 0;
        attract_var10 = 255;
        oam_priority_value = VersionTables.Words("kAttract_PrisonTextFrames", kAttract_PrisonTextFrames)[0];
        Attract_PrepFinish();
    }

    public static void Attract_PrepMaidenWarp()
    {
        ushort bak0 = attract_var12;
        ushort bak1 = BitConverter.ToUInt16(Ram.g_ram, 0x22); // WORD(attract_state)
        Dungeon_LoadAndDrawEntranceRoom(0x75);
        BitConverter.GetBytes(bak1).CopyTo(Ram.g_ram, 0x22); // WORD(attract_state) = bak1
        attract_var12 = bak0;

        palette_main_indoors = 0;
        palette_sp0l = 0;
        palette_sp5l = 14;
        palette_sp6l = 3;

        overworld_palette_aux_or_main = 0;
        Palette_Load_Sp0L();
        Palette_Load_SpriteMain();
        Palette_Load_Sp5L();
        Palette_Load_Sp6L();
        Palette_Load_SpriteEnvironment_Dungeon();
        Palette_Load_HUD();
        Palette_Load_DungeonSet();
        Dungeon_SaveAndLoadLoadAllPalettes(2, 0x7f);
        aux_palette_buffer[0x1d] = main_palette_buffer[0x1d] = 0x3800;

        messaging_module = 0;
        dialogue_message_index = 0x115;
        attract_var10 = 255;
        Ram.g_ram[0x30] = 112; // BYTE(attract_vram_dst) = 112
        attract_var19 = 112;
        attract_var20 = 112;
        attract_var1 = 8;
        attract_var17 = 0;
        attract_var21 = 0;
        attract_var15 = 0;
        attract_var18 = 0;
        attract_var5 = 0;
        attract_var11 = 0;

        oam_priority_value = 0xc0;
        Attract_PrepFinish();
    }

    public static void AttractScene_EndOfStory()
    {
        Messaging.Attract_SetUpConclusionHDMA();
        Death_Func31();
    }

    public static void Death_Func31()
    {
        nmi_disable_core_updates++;
        Ending.Intro_InitializeMemory_darken();
        Overworld_LoadAllPalettes();
        if (Messaging.JapaneseText.On) Messaging.JapaneseText.DecompressFontGFX();   // Japan 1.0: 0C:F046
        Ram.g_ram[0xEA] = 0; // BYTE(BG3VOFS_copy2) = 0
        M7Y_copy = 0;
        M7X_copy = 0;
        BG1HOFS_copy = 0;
        BG1VOFS_copy = 0;
        if (!GameCode.Has(CodeDifference.TitleWithoutSword))
        {
            BG2HOFS_copy = 0;
            BG2VOFS_copy = 0;
        }
        music_control = 0xF1;
        attract_sequence = 0;
        main_module_index = 0;
        submodule_index = subsubmodule_index = (byte)(GameCode.Has(CodeDifference.TitleWithoutSword) ? 8 : 10);   // the triforce again
    }

    // ========== ENACT STORY ==========

    public static void Attract_EnactStory()
    {
        switch (attract_sequence)
        {
            case 0: AttractDramatize_PolkaDots(); break;
            case 1: AttractDramatize_WorldMap(); break;
            case 2: Attract_ThroneRoom(); break;
            case 3: AttractDramatize_Prison(); break;
            case 4: AttractDramatize_AgahnimAltar(); break;
        }
    }

    public static void AttractDramatize_PolkaDots()
    {
        if ((frame_counter & VersionTables.Byte("kAttractPolkaDots_Mask", 3)) == 0)
        {
            Ram.g_ram[0x124]++; // BYTE(BG1VOFS_copy)++
            Ram.g_ram[0x120]++; // BYTE(BG1HOFS_copy)++
            Ram.g_ram[0x122]++; // BYTE(BG2VOFS_copy)++
            Ram.g_ram[0x11E]--; // BYTE(BG2HOFS_copy)--
        }

        if (attract_legend_flag != 0)
        {
            Attract_BuildNextImageTileMap();
            attract_legend_flag = 0;
            attract_next_legend_gfx += 2;
        }
        joypad1L_last = 0;
        filtered_joypad_L = 0;
        filtered_joypad_H = 0;
        Messaging.RenderText();
        attract_legend_ctr--;
        if (attract_legend_ctr == 0)
        {
            attract_sequence++;
            attract_state -= 3;
        }
        else
        {
            if (attract_legend_ctr < 0x18 && (attract_legend_ctr & 1) != 0)
                INIDISP_copy--;
        }
    }

    public static void AttractDramatize_WorldMap()
    {
        if (timer_for_mode7_zoom != VersionTables.Byte("kAttractMap_ZoomEnd", 0))
        {
            if (timer_for_mode7_zoom < VersionTables.Byte("kAttractMap_FadeFrom", 15))
                INIDISP_copy--;
            if (--attract_var10 == 0)
            {
                attract_var10 = 1;
                timer_for_mode7_zoom -= VersionTables.Byte("kAttractMap_ZoomStep", 1);
                Attract_ControlMapZoom();
            }
        }
        else
        {
            EnableForceBlank();
            BGMODE_copy = 9;
            EraseTileMaps_normal();
            attract_sequence++;
            attract_state -= 2;
        }
    }

    // ========== THRONE ROOM ==========

    private static readonly AttractOamInfo[] kThroneRoom_Oams = {
        new(16, 16, 0x2a, 0x7b, 2), new(0, 16, 0x2a, 0x3b, 2),
        new(16,  0, 0x0a, 0x7b, 2), new(0,  0, 0x0a, 0x3b, 2),
        new(0,  0, 0x0c, 0x31, 2), new(16,  0, 0x0e, 0x31, 2),
        new(32,  0, 0x0c, 0x71, 2), new(0, 16, 0x2c, 0x31, 2),
        new(16, 16, 0x2e, 0x31, 2), new(32, 16, 0x2c, 0x71, 2),
    };
    private static readonly byte[] kThroneRoom_OamOffs = { 0, 4, 10 };
    private static readonly sbyte[] kAttract_ThroneRoom_Xbase = { 80, 104 };
    private static readonly sbyte[] kAttract_ThroneRoom_Ybase = { 88, 32 };

    public static void Attract_ThroneRoom()
    {
        attract_oam_idx = 0;
        if (attract_var15 == 0)
        {
            if (INIDISP_copy != 15)
                INIDISP_copy++;
            else
                attract_var15++;
        }
        if (BG2VOFS_copy == 0)
        {
            Attract_ShowTimedTextMessage();
            if (oam_priority_value == 0)
            {
                if (attract_var13 < 31 && (attract_var13 & 1) == 0)
                    INIDISP_copy--;
                if (--attract_var13 == 0)
                {
                    attract_sequence++;
                    attract_state++;
                    return;
                }
            }
        }
        else
        {
            BG2VOFS_copy--;
            BG1VOFS_copy--;
        }
        for (int i = 1; i >= 0; i--)
        {
            int oamOff = kThroneRoom_OamOffs[i];
            int n = kThroneRoom_OamOffs[i + 1] - kThroneRoom_OamOffs[i];
            int y = kAttract_ThroneRoom_Ybase[i] - (int)(short)BG2VOFS_copy;
            if (!sign16(y + 32))
            {
                attract_x_base = (byte)kAttract_ThroneRoom_Xbase[i];
                attract_y_base = (byte)y;
                Attract_DrawSpriteSet2(kThroneRoom_Oams, oamOff, n);
            }
        }

        LeaveSpriteSetPointer("kAttract_Var7_ThroneRoom", 0xf8a7);
    }

    // ========== PRISON DRAMATIZATION ==========

    private static readonly byte[] kAttract_ZeldaPrison_Tab0 = { 0, 1, 2, 3, 4, 5, 5, 5, 4, 4, 3, 3, 2, 2, 1, 1 };
    private static readonly sbyte[] kZeldaPrison_Soldier_X = { 32, -12 };
    private static readonly sbyte[] kZeldaPrison_Soldier_Y = { 24, 24 };
    private static readonly byte[] kZeldaPrison_Soldier_Dir = { 1, 1 };
    private static readonly byte[] kZeldaPrison_Soldier_Flags = { 9, 7 };

    public static void AttractDramatize_Prison()
    {
        attract_oam_idx = 0;
        if (attract_var18 == 0)
            Attract_FadeInStep();
        attract_x_base = 56;
        Attract_DrawZelda();
        if (attract_var10 >= 192)
        {
            attract_y_base = 112;
            attract_var17--;
            if (sign8(attract_var17))
                attract_var17 = 0xf;
            int t = attract_vram_dst + kAttract_ZeldaPrison_Tab0[attract_var17];
            attract_x_base_hi = (byte)(t >> 8);
            attract_x_base = (byte)t;
            Attract_ZeldaPrison_DrawA();

            for (int k = 1; k >= 0; k--)
            {
                SpritePrep_ResetProperties(k * 2);
                int x = kZeldaPrison_Soldier_X[k] + attract_vram_dst + 0x100;
                attract_var4 = (byte)x;
                Sprite_SimulateSoldier(k * 2,
                                       (ushort)x, (ushort)(attract_y_base + kZeldaPrison_Soldier_Y[k]),
                                       kZeldaPrison_Soldier_Dir[k], kZeldaPrison_Soldier_Flags[k], attract_var3);
            }

            attract_var1++;
            if ((attract_var1 & 7) == 0)
            {
                if (attract_var3 == 2)
                {
                    attract_var3 = 0xff;
                    if (Ram.g_ram[0x31] == 0 && (attract_var1 & 8) != 0) // HIBYTE(attract_vram_dst) == 0
                        sound_effect_2 = 4;
                }
                attract_var3++;
            }
        }

        switch (attract_var5)
        {
            case 0: Attract_ZeldaPrison_Case0(); break;
            case 1: Attract_ZeldaPrison_Case1(); break;
        }
    }

    // ========== AGAHNIM ALTAR DRAMATIZATION ==========

    private static readonly byte[] kMaidenWarp_Soldier_X = { 48, 192, 48, 192, 80, 160 };
    private static readonly byte[] kMaidenWarp_Soldier_Y = { 112, 112, 152, 152, 192, 192 };
    private static readonly byte[] kMaidenWarp_Soldier_Dir = { 0, 1, 0, 1, 3, 3 };
    private static readonly byte[] kMaidenWarp_Soldier_Flags = { 9, 9, 9, 9, 7, 9 };

    public static void AttractDramatize_AgahnimAltar()
    {
        if (attract_var22 != 0)
        {
            attract_sequence++;
            attract_state -= 2;
            return;
        }
        attract_oam_idx = 0;
        HandleScreenFlash();
        if (attract_var18 == 0)
            Attract_FadeInStep();
        if (attract_var17 != 255)
            attract_var17++;
        if ((intro_times_pal_flash & 4) != 0)
            sound_effect_2 = 0x2b;
        switch (attract_var5)
        {
            case 0: Attract_MaidenWarp_Case0(); break;
            case 1: Attract_MaidenWarp_Case1(); break;
            case 2: Attract_MaidenWarp_Case2(); break;
            case 3: Attract_MaidenWarp_Case3(); break;
            case 4: Attract_MaidenWarp_Case4(); break;
        }

        for (int k = 5; k >= 0; k--)
        {
            SpritePrep_ResetProperties(k);
            Sprite_SimulateSoldier(k, kMaidenWarp_Soldier_X[k], kMaidenWarp_Soldier_Y[k],
                                   kMaidenWarp_Soldier_Dir[k], kMaidenWarp_Soldier_Flags[k], 0);
        }

        if (attract_var17 >= 0xa0)
        {
            if (Ram.g_ram[0x30] != 0x60) // BYTE(attract_vram_dst) != 0x60
            {
                if (--attract_var1 == 0)
                {
                    Ram.g_ram[0x30]--; // BYTE(attract_vram_dst)--
                    attract_var1 = 8;
                }
            }
            else
            {
                attract_var11++;
            }
        }

        if (attract_var15 == 0)
        {
            AttractOamInfo[] kZeldaPrison_MaidenWarp0 = {
                new(0,  0, 0x03, 0x3d, 2), new(8,  0, 0x04, 0x3d, 2),
                new(0,  0, 0x00, 0x3d, 2), new(8,  0, 0x01, 0x3d, 2),
            };

            attract_x_base = 116;
            attract_y_base = (byte)attract_vram_dst;
            Attract_DrawSpriteSet2(kZeldaPrison_MaidenWarp0, Ram.g_ram[0x30] == 0x70 ? 0 : 2, 2);

            byte[] kAttract_MaidenWarp_Xbase = { 4, 4, 3, 3, 2, 2, 1, 0 };
            AttractOamInfo[] kZeldaPrison_MaidenWarp1 = {
                new(0,  0, 0x6c, 0x38, 2), new(0,  0, 0x6c, 0x38, 2),
                new(0,  0, 0x6c, 0x38, 2), new(0,  0, 0x6c, 0x38, 2),
                new(0,  0, 0x6c, 0x38, 2), new(2,  0, 0x6c, 0x38, 2),
                new(0,  0, 0x6c, 0x38, 2), new(2,  0, 0x6c, 0x38, 2),
                new(0,  0, 0x6c, 0x38, 2), new(4,  0, 0x6c, 0x38, 2),
                new(0,  0, 0x6c, 0x38, 2), new(4,  0, 0x6c, 0x38, 2),
                new(0,  0, 0x6c, 0x38, 2), new(6,  0, 0x6c, 0x38, 2),
                new(0,  0, 0x6c, 0x38, 2), new(8,  0, 0x6c, 0x38, 2),
            };
            int k2 = 7;
            if (Ram.g_ram[0x30] < 0x68) // BYTE(attract_vram_dst) < 0x68
                k2 = (Ram.g_ram[0x30] - 0x68) & 7;
            attract_x_base = (byte)(0x74 + kAttract_MaidenWarp_Xbase[k2]);
            attract_y_base = 0x76;
            Attract_DrawSpriteSet2(kZeldaPrison_MaidenWarp1, k2 * 2, 2);
        }

        AttractOamInfo[] kZeldaPrison_MaidenWarp2 = {
            new(5, 25, 0x6c, 0x38, 2), new(11, 25, 0x6c, 0x38, 2),
            new(0,  0, 0x82, 0x3b, 2), new(16,  0, 0x82, 0x7b, 2),
            new(0, 16, 0xa2, 0x3b, 2), new(16, 16, 0xa2, 0x7b, 2),
            new(5, 25, 0x6c, 0x38, 2), new(11, 25, 0x6c, 0x38, 2),
            new(0,  0, 0x80, 0x3b, 2), new(16,  0, 0x82, 0x7b, 2),
            new(0, 16, 0xa0, 0x3b, 2), new(16, 16, 0xa2, 0x7b, 2),
            new(5, 25, 0x6c, 0x38, 2), new(11, 25, 0x6c, 0x38, 2),
            new(0,  0, 0x82, 0x3b, 2), new(16,  0, 0x82, 0x7b, 2),
            new(0, 16, 0xa2, 0x3b, 2), new(16, 16, 0xa2, 0x7b, 2),
            new(5, 25, 0x6c, 0x38, 2), new(11, 25, 0x6c, 0x38, 2),
            new(0,  0, 0x82, 0x3b, 2), new(16,  0, 0x80, 0x7b, 2),
            new(0, 16, 0xa2, 0x3b, 2), new(16, 16, 0xa0, 0x7b, 2),
            new(5, 25, 0x6c, 0x38, 2), new(11, 25, 0x6c, 0x38, 2),
            new(0,  0, 0x82, 0x3b, 2), new(16,  0, 0x82, 0x7b, 2),
            new(0, 16, 0xa2, 0x3b, 2), new(16, 16, 0xa2, 0x7b, 2),
            new(5, 25, 0x6c, 0x38, 2), new(11, 25, 0x6c, 0x38, 2),
            new(0,  0, 0x80, 0x3b, 2), new(16,  0, 0x82, 0x7b, 2),
            new(0, 16, 0xa0, 0x3b, 2), new(16, 16, 0xa2, 0x7b, 2),
            new(5, 25, 0x6c, 0x38, 2), new(11, 25, 0x6c, 0x38, 2),
            new(0,  0, 0x82, 0x3b, 2), new(16,  0, 0x82, 0x7b, 2),
            new(0, 16, 0xa2, 0x3b, 2), new(16, 16, 0xa2, 0x7b, 2),
            new(5, 25, 0x6c, 0x38, 2), new(11, 25, 0x6c, 0x38, 2),
            new(0,  0, 0x80, 0x3b, 2), new(16,  0, 0x80, 0x7b, 2),
            new(0, 16, 0xa0, 0x3b, 2), new(16, 16, 0xa0, 0x7b, 2),
        };
        int k3 = attract_var17 >> 5 & 7;
        attract_x_base = 112;
        attract_y_base = 70;
        Attract_DrawSpriteSet2(kZeldaPrison_MaidenWarp2, k3 * 6, 6);
    }

    // ========== SKIP TO FILE SELECT ==========

    public static void Attract_SkipToFileSelect()
    {
        if (--INIDISP_copy != 0)
            return;
        EnableForceBlank();
        ZeldaRtl.PpuWrite(SnesRegs.BG1SC, 0x13);
        ZeldaRtl.PpuWrite(SnesRegs.BG2SC, 0x3);
        Messaging.Attract_SetUpConclusionHDMA();
        M7Y_copy = 0;
        M7X_copy = 0;
        BG1HOFS_copy = 0;
        BG1VOFS_copy = 0;
        BG3VOFS_copy2 = 0;
        if (Messaging.JapaneseText.On) Messaging.JapaneseText.DecompressFontGFX();   // Japan 1.0: 0C:F675
        Ending.FadeMusicAndResetSRAMMirror();
    }

    // ========== LEGEND TILEMAP ==========

    private static readonly byte[][] kAttract_LegendGraphics_pointers = {
        kAttract_Legendgraphics_0,
        kAttract_Legendgraphics_1,
        kAttract_Legendgraphics_2,
        kAttract_Legendgraphics_3,
    };
    private static readonly int[] kAttract_LegendGraphics_sizes = { 157+1, 237+1, 199+1, 265+1 };

    public static void Attract_BuildNextImageTileMap()
    {
        int i = attract_next_legend_gfx >> 1;
        byte[] own = kAttract_LegendGraphics_pointers[i];
        byte[] src = VersionTables.Bytes("kAttract_Legendgraphics_" + i, own);   // (another version's own pictures)
        Array.Copy(src, 0, Ram.g_ram, 0x1002, src == own ? kAttract_LegendGraphics_sizes[i] : src.Length);
        nmi_load_bg_from_vram = 1;
    }

    // ========== TIMED TEXT ==========

    public static void Attract_ShowTimedTextMessage()
    {
        attract_var12 = BG2VOFS_copy2;
        Ram.g_ram[0xF2] = 0; // BYTE(joypad1L_last) = 0
        Ram.g_ram[0xF6] = 0; // BYTE(filtered_joypad_L) = 0
        Ram.g_ram[0xF4] = 0; // BYTE(filtered_joypad_H) = 0
        Messaging.RenderText();
        if (oam_priority_value != 0)
            oam_priority_value--;
    }

    // ========== MAP ZOOM ==========

    public static void Attract_ControlMapZoom()
    {
        for (int i = 240 - 1; i >= 0; i--)
            hdma_table_dynamic[i] = (ushort)(kMapMode_Zooms1[i] * timer_for_mode7_zoom >> 8);
    }

    // ========== BUILD BACKGROUNDS ==========

    private static readonly ushort[] kAttract_CopyToVram_Tab0 = {
        0x1a0, 0x9a6, 0x89a5, 0x1a0, 0x9a5, 0x1a0, 0x1a0, 0x89a6,
        0x49a5, 0x1a0, 0x1a0, 0x49a5, 0x1a0, 0x89a5, 0xc9a5, 0x1a0,
    };
    private static readonly ushort[] kAttract_CopyToVram_Tab1 = { 0x9a1, 0x9a2, 0x9a3, 0x9a4 };

    public static void Attract_BuildBackgrounds()
    {
        BGMODE_copy = 9;
        TM_copy = 0x17;
        TS_copy = 0;

        ZeldaRtl.PpuWrite(SnesRegs.BG1SC, 0x10);
        ZeldaRtl.PpuWrite(SnesRegs.BG2SC, 0x0);

        {
            int k = 0;
            int pIdx = 0;
            do
            {
                int j = k & 3;
                do
                {
                    BitConverter.GetBytes(kAttract_CopyToVram_Tab0[pIdx + j]).CopyTo(Ram.g_ram, 0x1006 + k * 2);
                    k++;
                    j++;
                } while ((j & 3) != 0);
            } while ((k & 0x1f) != 0 || (k != 0x80 && (pIdx += 4) >= 0));
            Attract_TriggerBGDMA(0x1000);
        }

        {
            int k = 0;
            do
            {
                int j = k & 1;
                int pBase = (k & 0x20) >> 4;
                do
                {
                    BitConverter.GetBytes(kAttract_CopyToVram_Tab1[pBase + j]).CopyTo(Ram.g_ram, 0x1006 + k * 2);
                    k++;
                    j++;
                } while ((j & 1) != 0);
            } while (k != 0x80);
            Attract_TriggerBGDMA(0);
        }
        attract_vram_dst = 0;
    }

    public static void Attract_TriggerBGDMA(ushort dstv)
    {
        int dstIdx = dstv;
        for (int i = 0; i < 8; i++)
        {
            for (int j = 0; j < 0x80; j++)
                Env.vram[dstIdx + j] = BitConverter.ToUInt16(Ram.g_ram, 0x1006 + j * 2);
            dstIdx += 0x80;
        }
    }

    // ========== DRAW PRELOADED SPRITE ==========

    public static void Attract_DrawPreloadedSprite(byte[] xp, byte[] yp, byte[] cp, byte[] fp, byte[] ep, int n)  // 8cf9b5
    {
        int oam = Oam.oam_buf + (attract_oam_idx + 64) * 4;
        attract_oam_idx = (byte)(attract_oam_idx + n + 1);
        do
        {
            Oam.SetOamPlain(oam, (byte)(attract_x_base + xp[n]), (byte)(attract_y_base + yp[n]), cp[n], fp[n], ep[n]);
            oam += 4;
        } while (--n >= 0);
    }

    // ========== DRAW ZELDA ==========

    public static void Attract_DrawZelda()  // 8cf9e8
    {
        int oam = Oam.oam_buf + (64 + attract_oam_idx) * 4;
        Oam.SetOamPlain(oam + 0 * 4, 0x60, attract_x_base, 0x28, 0x29, 2);
        Oam.SetOamPlain(oam + 1 * 4, 0x60, (byte)(attract_x_base + 10), 0x2a, 0x29, 2);
        attract_oam_idx += 2;
    }

    // ========== SIMULATE SOLDIER ==========

    private static readonly byte[] kSimulateSoldier_Gfx = { 11, 4, 0, 7 };

    public static void Sprite_SimulateSoldier(int k, ushort x, ushort y, byte dir, byte flags, byte gfx)
    {
        Sprite_SetX(k, x);
        Sprite_SetY(k, y);
        sprite_z[k] = 0;
        Sprite_Get16BitCoords(k);
        sprite_D[k] = dir;
        sprite_head_dir[k] = dir;
        sprite_graphics[k] = (byte)(kSimulateSoldier_Gfx[dir] + gfx);
        sprite_flags3[k] = 16;
        sprite_obj_prio[k] = 0;
        sprite_oam_flags[k] = (byte)(flags | 0x30);
        sprite_type[k] = (byte)((flags == 9 && !GameCode.Has(CodeDifference.AttractSpearGuardsOnly)) ? 0x41 : 0x43);
        sprite_flags2[k] = 7;
        int oam_idx2 = k * 8;
        oam_cur_ptr = (ushort)(0x800 + oam_idx2 * 4);
        oam_ext_cur_ptr = (ushort)(0xa20 + oam_idx2);
        SpriteMain.Guard_HandleAllAnimation(k);
    }

}
