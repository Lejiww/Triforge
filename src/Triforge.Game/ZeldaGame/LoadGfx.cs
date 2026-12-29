using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.ZeldaRtl;
using Triforge.Diagnostics;
using Triforge.Snes;

namespace Triforge.ZeldaGame;

/// <summary>
/// Graphics loading, decompression, palette management, and spotlight effects.
/// Ported from zelda3-reference/src/load_gfx.c
/// </summary>
public static partial class LoadGfx
{
    // Glove colors (allow override)
    public static ushort[] kGlovesColor = { 0x52f6, 0x376 };

    private static readonly ushort[] kPaletteFilteringBits = {
        0xffff,0xffff,0xfffe,0xffff,0x7fff,0x7fff,0x7fdf,0xfbff,0x7f7f,0x7f7f,0x7df7,0xefbf,0x7bdf,0x7bdf,0x77bb,0xddef,
        0x7777,0x7777,0x6edd,0xbb77,0x6db7,0x6db7,0x5b6d,0xb6db,0x5b5b,0x5b5b,0x56b6,0xad6b,0x5555,0xad6b,0x5555,0xaaab,
        0x5555,0x5555,0x2a55,0x5555,0x2a55,0x2a55,0x294a,0x5295,0x2525,0x2525,0x2492,0x4925,0x1249,0x1249,0x1122,0x4489,
        0x1111,0x1111,0x844,0x2211,0x421,0x421,0x208,0x1041,0x101,0x101,0x20,0x401,1,1,0,1,
    };
    private static readonly ushort[] kPaletteFilter_Agahnim_Tab = { 0x160, 0x180, 0x1a0 };

    public static readonly byte[,] kMainTilesets = {
        {0,1,16,6,14,31,24,15},{0,1,16,8,14,34,27,15},{0,1,16,6,14,31,24,15},{0,1,19,7,14,35,28,15},
        {0,1,16,7,14,33,24,15},{0,1,16,9,14,32,25,15},{2,3,18,11,14,33,26,15},{0,1,17,12,14,36,27,15},
        {0,1,17,8,14,34,27,15},{0,1,17,12,14,37,26,15},{0,1,17,12,14,38,27,15},{0,1,20,10,14,39,29,15},
        {0,1,17,10,14,40,30,15},{2,3,18,11,14,41,22,15},{0,1,21,13,14,42,24,15},{0,1,16,7,14,35,28,15},
        {0,1,19,7,14,4,5,15},{0,1,19,7,14,4,5,15},{0,1,16,9,14,32,27,15},{0,1,16,9,14,42,23,15},
        {2,3,18,11,14,33,28,15},{0,8,17,27,34,46,93,91},{0,8,16,24,32,43,93,91},{0,8,16,24,32,43,93,91},
        {58,59,60,61,83,77,62,91},{66,67,68,69,32,43,63,93},{0,8,16,24,32,43,93,91},{0,8,16,24,32,43,93,91},
        {0,8,16,24,32,43,93,91},{0,8,16,24,32,43,93,91},{0,8,16,24,32,43,93,91},{113,114,113,114,32,43,93,91},
        {58,59,60,61,83,77,62,91},{66,67,68,69,32,43,63,89},{0,114,113,114,32,43,93,15},{22,57,29,23,64,65,57,30},
        {0,70,57,114,64,65,57,15},
    };

    public static readonly byte[,] kSpriteTilesets = new byte[144, 4];
    /// <summary>port: kSpriteTilesets as the C has it (before a version's own table), for the editor's "as in the original game".</summary>
    public static readonly byte[,] kSpriteTilesetsC = new byte[144, 4];
    public static readonly byte[,] kAuxTilesets = new byte[82, 4];

    private static readonly ushort[] kSpotlight_delta_size_Words = { unchecked((ushort)-7), 7, 7, 7 };
    private static readonly ushort[] kSpotlight_goal_Words = { 0, 126, 35, 126 };

    private static readonly byte[] kConfigureSpotlightTable_Helper_Tab = {
        0xff,0xff,0xff,0xff,0xff,0xff,0xff,0xff,0xff,0xff,0xff,0xff,0xfe,0xfe,0xfe,0xfe,0xfd,0xfd,0xfd,0xfd,0xfc,0xfc,0xfc,0xfb,0xfb,0xfb,0xfa,0xfa,0xf9,0xf9,0xf8,0xf8,
        0xf7,0xf7,0xf6,0xf6,0xf5,0xf5,0xf4,0xf3,0xf3,0xf2,0xf1,0xf1,0xf0,0xef,0xee,0xee,0xed,0xec,0xeb,0xea,0xe9,0xe9,0xe8,0xe7,0xe6,0xe5,0xe4,0xe3,0xe2,0xe1,0xdf,0xde,
        0xdd,0xdc,0xdb,0xda,0xd8,0xd7,0xd6,0xd5,0xd3,0xd2,0xd0,0xcf,0xcd,0xcc,0xca,0xc9,0xc7,0xc6,0xc4,0xc2,0xc1,0xbf,0xbd,0xbb,0xb9,0xb7,0xb6,0xb4,0xb1,0xaf,0xad,0xab,
        0xa9,0xa7,0xa4,0xa2,0x9f,0x9d,0x9a,0x97,0x95,0x92,0x8f,0x8c,0x89,0x86,0x82,0x7f,0x7b,0x78,0x74,0x70,0x6c,0x67,0x63,0x5e,0x59,0x53,0x4d,0x46,0x3f,0x37,0x2d,0x1f,
        0,
    };

    private static readonly byte[] kMirrorWarp_LoadNext_NmiLoad = { 0, 14, 15, 16, 17, 0, 0, 0, 0, 0, 0, 18, 19, 20, 0 };
    private static readonly byte[] kGraphicsHalfSlotPacks = { 1,1,8,8,9,9,2,2,2,2,3,3,4,4,5,5,8,8,8,8 };
    private static readonly sbyte[] kGraphicsLoadSp6 = { 10,-1,3,-1,0,-1,-1,-1,1,-1,2,-1,0,-1,-1,-1,-1,-1,-1,-1 };

    private static readonly ushort[] kSwordTypeToGfxOffs = { 0, 0, 0x120, 0x120, 0x120 };
    private static readonly ushort[] kShieldTypeToGfxOffs = { 0x660, 0x660, 0x6f0, 0x900 };
    private static readonly ushort[] kTagalongWhich = { 0, 0x600, 0x300, 0x300, 0x300, 0, 0, 0x900, 0x600, 0x600, 0x900, 0x900, 0x600, 0x900 };
    internal static readonly ushort[] kDecodeAnimatedSpriteTile_Tab = {
        0x9c0,0x30,0x60,0x90,0xc0,0x300,0x318,0x330,0x348,0x360,0x378,0x390,0x930,0x3f0,0x420,0x450,
        0x468,0x600,0x630,0x660,0x690,0x6c0,0x6f0,0x720,0x750,0x768,0x900,0x930,0x960,0x990,0x9f0,0,
        0xf0,0xa20,0xa50,0x660,0x600,0x618,0x630,0x648,0x678,0x6d8,0x6a8,0x708,0x738,0x768,0x960,0x900,
        0x3c0,0x990,0x9a8,0x9c0,0x9d8,0xa08,0xa38,0x600,0x630,
    };

    internal static readonly sbyte[] kOwBgPalInfo = {
        0,-1,7, 0,1,7, 0,2,7, 0,3,7, 0,4,7, 0,5,7, 0,6,7, 7,6,5,
        0,8,7, 0,9,7, 0,10,7, 0,11,7, 0,-1,7, 0,-1,7, 3,4,7, 4,4,3,
        16,-1,6, 16,1,6, 16,17,6, 16,3,6, 16,4,6, 16,5,6, 16,6,6, 18,19,4,
        18,5,4, 16,9,6, 16,11,6, 16,12,6, 16,13,6, 16,14,6, 16,15,6,
    };
    internal static readonly sbyte[] kOwSprPalInfo = {
        -1,-1, 3,10, 3,6, 3,1, 0,2, 3,14, 3,2, 19,1, 11,12, 17,1, 7,5, 17,0,
        9,11, 15,5, 3,5, 3,7, 15,2, 10,2, 5,1, 12,14,
    };

    // Palette offset constants
    private const int kPal_sp0l = 0x102;
    private const int kPal_sp0r = 0x112;
    private const int kPal_sp1to4 = 0x122;
    private const int kPal_sp5l = 0x1a2;
    private const int kPal_Sword = 0x1b2;
    private const int kPal_Shield = 0x1b8;
    private const int kPal_sp6l = 0x1c2;
    private const int kPal_sp6r = 0x1d2;
    private const int kPal_sp7l = 0x1e2;
    private const int kPal_sp7r = 0x1f2;
    private const int kPal_ArmorGloves = 0x1e2;
    private const int kPal_PalaceMap = 0x182;

    public const int kSrmOffs_Gloves = 0x354;
    public const int kSrmOffs_Sword = 0x359;
    public const int kSrmOffs_Shield = 0x35a;
    public const int kSrmOffs_Armor = 0x35b;
    public const int kSrmOffs_DiedCounter = 0x405;
    public const int kSrmOffs_Name = 0x3d9;
    public const int kSrmOffs_Health = 0x36c;

    private static byte[] g_ram => ZeldaRtl.g_ram;
    private static ZeldaEnv Env => ZeldaRtl.Env;

    private static bool sign8(int v) => (v & 0x80) != 0;
    private static bool sign16(int v) => (v & 0x8000) != 0;

    // Helper: read a little-endian uint16 from a byte array
    private static ushort WORD(byte[] data, int offset)
    {
        return (ushort)(data[offset] | (data[offset + 1] << 8));
    }

    // Helper: write a little-endian uint16 to a byte array
    private static void WORD_SET(byte[] data, int offset, ushort value)
    {
        data[offset] = (byte)value;
        data[offset + 1] = (byte)(value >> 8);
    }

    // ========== Core Functions ==========

    public static void EnableForceBlank()
    {
        INIDISP_copy = 0x80;
        HDMAEN_copy = 0;
    }

    public static void EraseTileMaps_normal() { EraseTileMaps(0x7f, 0x1ec); }
    public static void EraseTileMaps_triforce() { EraseTileMaps((ushort)(Messaging.JapaneseText.On ? 0x188 : 0xa9), 0x7f); }   // Japan 1.0: its blank (00:8335)
    public static void EraseTileMaps_dungeonmap() { EraseTileMaps(0x7f, 0x300); }

    public static void EraseTileMaps(ushort r2, ushort r0)
    {
        var vram = Env.vram;
        for (int i = 0; i < 0x2000; i++) vram[i] = r0;
        for (int i = 0x6000; i < 0x6800; i++) vram[i] = r2;
    }

    /// <summary>
    /// Ensure BG3 fill tile 0x7F is opaque black so it masks BG2 in non-HUD areas.
    /// Must be called AFTER all BG3 character data has been loaded to VRAM.
    /// BG3 charset at VRAM 0x7000 (BG34NBA=7), 2bpp tile 0x7F = 8 words at 0x73F8.
    /// </summary>
    public static void EnsureBg3FillTileOpaque()
    {
        var vram = Env.vram;
        int fillTileAddr = 0x7000 + 0x7F * 8;
        for (int i = 0; i < 8 && fillTileAddr + i < vram.Length; i++)
            vram[fillTileAddr + i] = 0xFFFF; // all pixels = palette color 3 (black in HUD palette)
    }

    // ========== Decompression ==========

    public static int Decompress(byte[] dst, int dstOfs, byte[] src, int srcOfs)
    {
        int dstStart = dstOfs;
        for (;;)
        {
            byte cmd = src[srcOfs++];
            if (cmd == 0xff) return dstOfs - dstStart;

            int len;
            if ((cmd & 0xe0) != 0xe0)
            {
                len = (cmd & 0x1f) + 1;
                cmd &= 0xe0;
            }
            else
            {
                len = src[srcOfs++];
                len += ((cmd & 3) << 8) + 1;
                cmd = (byte)((cmd << 3) & 0xe0);
            }

            if (cmd == 0)
            {
                Array.Copy(src, srcOfs, dst, dstOfs, len);
                srcOfs += len; dstOfs += len;
            }
            else if ((cmd & 0x80) != 0)
            {
                int offs = src[srcOfs++] | (src[srcOfs++] << 8);
                for (int i = 0; i < len; i++)
                    dst[dstOfs++] = dst[dstStart + offs++];
            }
            else if ((cmd & 0x40) == 0)
            {
                byte v = src[srcOfs++];
                for (int i = 0; i < len; i++) dst[dstOfs++] = v;
            }
            else if ((cmd & 0x20) == 0)
            {
                byte lo = src[srcOfs++], hi = src[srcOfs++];
                for (;;)
                {
                    dst[dstOfs++] = lo;
                    if (--len == 0) break;
                    dst[dstOfs++] = hi;
                    if (--len == 0) break;
                }
            }
            else
            {
                byte v = src[srcOfs++];
                for (int i = 0; i < len; i++) dst[dstOfs++] = v++;
            }
        }
    }

    public static int Decomp_spr(byte[] dst, int dstOfs, int gfx)
    {
        if (gfx < 12) gfx = 12;
        if (GameHost.World.SpriteSheet(gfx) is { } own)
        {
            Array.Copy(own, 0, dst, dstOfs, own.Length);   // port: a mod's sheet in place of the game's
            return own.Length;
        }
        MemBlk blk = Assets.kSprGfx(gfx);
        // If the size is not 0x600 then it's compressed
        if (gfx >= 103 || blk.size != 0x600)
        {
            if (GameCode.Has(CodeDifference.DecompressorPointerKept))
                KeepDecompressorPointer(kGfxSheetCountBg + gfx);
            return Decompress(dst, dstOfs, blk.ptr, blk.offset);
        }
        Array.Copy(blk.ptr, blk.offset, dst, dstOfs, 0x600);
        return 0x600;
    }

    private const int kBgSheets = 115;   // the sprites' sheets follow the backgrounds' (00:CF80)

    public static int Decomp_bg(byte[] dst, int dstOfs, int gfx)
    {
        if (GameHost.World.BackgroundSheet(gfx) is { } own)
        {
            Array.Copy(own, 0, dst, dstOfs, own.Length);   // port: a mod's sheet in place of the game's
            return own.Length;
        }
        if (gfx >= kBgSheets)
            return Decomp_spr(dst, dstOfs, gfx - kBgSheets);   // (one list in the ROM: Parallel Worlds' title, its sheet 160)
        MemBlk blk = Assets.kBgGfx(gfx);
        if (GameCode.Has(CodeDifference.DecompressorPointerKept))
            KeepDecompressorPointer(gfx);
        return Decompress(dst, dstOfs, blk.ptr, blk.offset);
    }

    public static int Decomp_spr(byte[] dst, int gfx) { return Decomp_spr(dst, 0, gfx); }
    public static int Decomp_bg(byte[] dst, int gfx) { return Decomp_bg(dst, 0, gfx); }

    // ========== 3bpp to 4bpp Conversion ==========

    /// <summary>
    /// Get the raw pointer to a compressed sprite graphics sheet (no decompression).
    /// Equivalent to C: GetCompSpritePtr(i) which returns kSprGfx(i).ptr
    /// Returns the MemBlk for the given sprite gfx index.
    /// </summary>
    private static MemBlk GetCompSpritePtr(int i)
    {
        if (GameHost.World.SpriteSheet(i) is { } own)
            return new MemBlk(own, 0, own.Length);   // port: a mod's sheet in place of the game's
        return Assets.kSprGfx(i);
    }

    /// <summary>
    /// Convert 3bpp tile data to 4bpp and write to VRAM (high bitplane variant).
    /// C: Do3To4High(uint16 *vram_ptr, const uint8 *decomp_addr)
    /// Processes 64 tiles of 24 bytes each from decomp_addr.
    /// </summary>
    public static void Do3To4High(ushort[] vram_ptr, int vramOfs, byte[] decomp_addr, int srcOfs)
    {
        int src = srcOfs;
        int dst = vramOfs;
        for (int j = 0; j < 64; j++)
        {
            const int t = 0xbf;  // C: uint16 *t = (uint16 *)&dung_line_ptrs_row0;
            for (int i = 7; i >= 0; i--, src += 2)
            {
                ushort d = WORD(decomp_addr, src);
                WORD_SET(g_ram, t + i * 2, (ushort)((d | (d >> 8)) & 0xff));
                vram_ptr[dst++] = d;
            }
            for (int i = 7; i >= 0; i--, src += 1)
            {
                byte d = decomp_addr[src];
                vram_ptr[dst++] = (ushort)(d | ((WORD(g_ram, t + i * 2) | d) << 8));
            }
        }
    }

    /// <summary>
    /// Convert 3bpp tile data to 4bpp and write to VRAM (low bitplane variant).
    /// C: Do3To4Low(uint16 *vram_ptr, const uint8 *decomp_addr)
    /// </summary>
    public static void Do3To4Low(ushort[] vram_ptr, int vramOfs, byte[] decomp_addr, int srcOfs)
    {
        int src = srcOfs;
        int dst = vramOfs;
        for (int j = 0; j < 64; j++)
        {
            for (int i = 0; i < 8; i++, src += 2)
                vram_ptr[dst++] = WORD(decomp_addr, src);
            for (int i = 0; i < 8; i++, src += 1)
                vram_ptr[dst++] = decomp_addr[src];
        }
    }

    // Overloads using MemBlk source (for GetCompSpritePtr results)
    public static void Do3To4High(ushort[] vram_ptr, int vramOfs, MemBlk blk)
    {
        Do3To4High(vram_ptr, vramOfs, blk.ptr, blk.offset);
    }

    public static void Do3To4Low(ushort[] vram_ptr, int vramOfs, MemBlk blk)
    {
        Do3To4Low(vram_ptr, vramOfs, blk.ptr, blk.offset);
    }

    // Legacy signature compatibility
    public static void Do3To4High(ushort[] vram_ptr, byte[] decomp_addr)
    {
        Do3To4High(vram_ptr, 0, decomp_addr, 0);
    }

    /// <summary>
    /// Convert 3bpp to 4bpp High, working on g_ram byte arrays (16-bit variant).
    /// C: Do3To4High16Bit(uint8 *dst, const uint8 *src, int num)
    /// </summary>
    public static void Do3To4High16Bit(int dstRamOfs, int srcRamOfs, int num)
    {
        int src = srcRamOfs;
        int dst = dstRamOfs;
        do
        {
            int src2 = src + 0x10;
            int n = 8;
            do
            {
                ushort t = WORD(g_ram, src);
                byte u = g_ram[src2];
                WORD_SET(g_ram, dst, t);
                ushort high = (ushort)(((t | (t >> 8) | u) << 8) | u);
                WORD_SET(g_ram, dst + 0x10, high);
                src += 2; src2 += 1; dst += 2;
            } while (--n > 0);
            dst += 16; src = src2;
        } while (--num > 0);
    }

    // Do3To4High16Bit with a source outside g_ram (e.g. ROM data from GetCompSpritePtr).
    public static void Do3To4High16Bit(int dstRamOfs, byte[] srcArr, int srcOfs, int num)
    {
        int src = srcOfs;
        int dst = dstRamOfs;
        do
        {
            int src2 = src + 0x10;
            int n = 8;
            do
            {
                ushort t = (ushort)(srcArr[src] | srcArr[src + 1] << 8);
                byte u = srcArr[src2];
                WORD_SET(g_ram, dst, t);
                WORD_SET(g_ram, dst + 0x10, (ushort)(((t | (t >> 8) | u) << 8) | u));
                src += 2; src2 += 1; dst += 2;
            } while (--n > 0);
            dst += 16; src = src2;
        } while (--num > 0);
    }

    /// <summary>
    /// Convert 3bpp to 4bpp Low, working on g_ram byte arrays (16-bit variant).
    /// C: Do3To4Low16Bit(uint8 *dst, const uint8 *src, int num)
    /// </summary>
    public static void Do3To4Low16Bit(int dstRamOfs, int srcRamOfs, int num)
    {
        int src = srcRamOfs;
        int dst = dstRamOfs;
        do
        {
            int src2 = src + 0x10;
            int n = 8;
            do
            {
                WORD_SET(g_ram, dst, WORD(g_ram, src));
                WORD_SET(g_ram, dst + 0x10, g_ram[src2]);
                src += 2; src2 += 1; dst += 2;
            } while (--n > 0);
            dst += 16; src = src2;
        } while (--num > 0);
    }

    /// <summary>
    /// Expand3To4High working on g_ram byte arrays.
    /// C: Expand3To4High(uint8 *dst, const uint8 *src, const uint8 *base, int num)
    /// </summary>
    public static void Expand3To4High(int dstOfs, int srcOfs, int baseOfs, int num)
    {
        Expand3To4High(dstOfs, g_ram, srcOfs, baseOfs, num);
    }

    /// <summary>
    /// Same, reading the 3bpp source from any buffer (C passes ROM/asset pointers as well as g_ram ones).
    /// srcOfs and baseOfs are offsets into srcBuf; the destination is always g_ram.
    /// </summary>
    public static void Expand3To4High(int dstOfs, byte[] srcBuf, int srcOfs, int baseOfs, int num)
    {
        int src = srcOfs;
        int dst = dstOfs;
        do
        {
            int src2 = src + 0x10;
            int n = 8;
            do
            {
                ushort t = WORD(srcBuf, src);
                byte u = srcBuf[src2];
                WORD_SET(g_ram, dst, t);
                ushort high = (ushort)(((t | (t >> 8) | u) << 8) | u);
                WORD_SET(g_ram, dst + 0x10, high);
                src += 2; src2 += 1; dst += 2;
            } while (--n > 0);
            dst += 16; src = src2;
            if (((src - baseOfs) & 0x78) == 0)
                src += 0x180;
        } while (--num > 0);
    }

    /// <summary>
    /// Decompress and upload 2bpp graphics to VRAM.
    /// C: DecompAndUpload2bpp(uint16 *vram_ptr, uint8 pack)
    /// </summary>
    /// <summary>The editor: the HUD's 2bpp graphics put in the video memory again, as the game data has them now.</summary>
    internal static void UploadHudGraphics()
    {
        DecompAndUpload2bpp(0x7000, 0x6a);
        DecompAndUpload2bpp(0x7400, 0x6b);
        if (GameCode.Has(CodeDifference.HudTilesOverlaid))
            HudTiles_UploadOverlay();
        if (GameHost.PortAdditions)
            HudTiles_AddQuarter();
    }

    /// <summary>The HUD's tiles 0-0x1ff (2 bits, 8 words each) from the game's data, nothing of the game touched.</summary>
    internal static ushort[] HudGraphics()
    {
        var words = new ushort[0x1000];
        var bytes = new byte[0x2000];
        int at = 0;
        foreach (int pack in new[] { 0x6a, 0x6b, 0x69 })
        {
            Array.Clear(bytes);
            if (GameHost.World.SpriteSheet(pack) is { } own)
                own.CopyTo(bytes, 0);
            else if (Assets.kSprGfx(pack) is var sheet)
                Decompress(bytes, 0, sheet.ptr, sheet.offset);
            for (int i = 0; i < 0x400; i++)
                words[at++] = (ushort)(bytes[i * 2] | bytes[i * 2 + 1] << 8);
        }
        return words;
    }

    /// <summary>The HUD's eight palettes of four colors (Palette_Load_HUD), from the game's data.</summary>
    internal static ushort[] HudColors()
    {
        var colors = new ushort[32];
        for (int i = 0; i < colors.Length; i++)
            colors[i] = Assets.GetAssetU16(Assets.kHudPalData_idx, i);
        return colors;
    }

    /// <summary>
    /// A sprite of the world map (its tiles 0x60-0x7f, WorldMap_LoadSpriteGFX's) of <paramref name="tiles"/> x
    /// <paramref name="tiles"/> tiles, from the game's data, nothing of the game touched. Null: no such sprite.
    /// </summary>
    internal static Ppu.ExtImage MapSprite(int tile, int palette, int tiles, bool flipX, bool flipY, bool dark)
    {
        const int kMapSprites = 0x10, kFirst = 0x60, kCount = 32, kTileBytes = 24, kPaletteColors = 15;
        var sheet = GetCompSpritePtr(kGraphicsHalfSlotPacks[kMapSprites - 1]);
        if (sheet.ptr == null || palette is < 1 or > 4)
            return null;
        int side = tiles * 8;
        var px = new ushort[side * side];
        for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                int n = tile + (y >> 3) * 16 + (x >> 3) - kFirst;
                if (n is < 0 or >= kCount)
                    continue;
                int from = sheet.offset + (kCount + n) * kTileBytes, row = y & 7, bit = 7 - (x & 7);
                int color = sheet.ptr[from + row * 2] >> bit & 1 | (sheet.ptr[from + row * 2 + 1] >> bit & 1) << 1 | (sheet.ptr[from + 16 + row] >> bit & 1) << 2;
                if (color != 0)   // (the second half of its palette)
                    px[(flipY ? side - 1 - y : y) * side + (flipX ? side - 1 - x : x)] = (ushort)(0x8000
                        | Assets.GetAssetU16(Assets.kPalette_MainSpr_idx, (dark ? 60 : 0) + (palette - 1) * kPaletteColors + color + 7));
            }
        return new Ppu.ExtImage(side, side, px);
    }

    /// <summary>
    /// Tiles of the dungeon map (<paramref name="columns"/> a row, 0: none) as a picture, from the game's data, nothing of the game
    /// touched: the map has its rooms in the dungeon's own sprite sheets (InitializeTilesets with 0x80 | the dungeon).
    /// </summary>
    internal static Ppu.ExtImage DungeonMapPicture(ushort[] tiles, int columns, int dungeon)
    {
        const int kFirstPalette = 2, kPalettes = 6;
        var sheets = new byte[4][];
        var image = new Ppu.ExtImage(columns * 8, tiles.Length / columns * 8, new ushort[tiles.Length * 64]);
        for (int i = 0; i < tiles.Length; i++)
            if ((tiles[i] >> 10 & 7) - kFirstPalette is >= 0 and < kPalettes and var palette)
                DungeonMapTile(image, i % columns * 8, i / columns * 8, tiles[i], dungeon, sheets, Assets.kPalette_PalaceMapBg_idx, palette * 16);
        return image;
    }

    /// <summary>The boss's skull on the dungeon map, 8 x 8.</summary>
    internal static Ppu.ExtImage DungeonMapSkull(int dungeon)
    {
        const int kSkull = 0x331;   // (a sprite's tile, in the same sheets; its palette the first of the sprites', without its color 0)
        var image = new Ppu.ExtImage(8, 8, new ushort[64]);
        DungeonMapTile(image, 0, 0, kSkull, dungeon, new byte[4][], Assets.kPalette_MainSpr_idx, -1);
        return image;
    }

    private static void DungeonMapTile(Ppu.ExtImage image, int left, int top, int tile, int dungeon, byte[][] sheets, int palettes, int firstColor)
    {
        const int kFirst = 0x300, kSheetTiles = 64, kTileBytes = 24;
        int n = (tile & 0x3ff) - kFirst, slot = n / kSheetTiles;
        if (n < 0 || kSpriteTilesets[0x80 | dungeon, slot] is not (> 0 and var pack))
            return;
        if (sheets[slot] == null)
            Decomp_spr(sheets[slot] = new byte[0x2000], 0, pack);
        byte[] sheet = sheets[slot];
        int high = SheetIsHigh(pack) ? 8 : 0, from = n % kSheetTiles * kTileBytes;
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
            {
                int row = (tile & 0x8000) != 0 ? 7 - y : y, bit = (tile & 0x4000) != 0 ? x : 7 - x;
                int color = sheet[from + row * 2] >> bit & 1 | (sheet[from + row * 2 + 1] >> bit & 1) << 1 | (sheet[from + 16 + row] >> bit & 1) << 2;
                if (color != 0)
                    image.Pixels[(top + y) * image.Width + left + x] = (ushort)(Assets.GetAssetU16(palettes, firstColor + (color | high)) | 0x8000);
            }
    }

    private static void DecompAndUpload2bpp(int vramOfs, int pack)
    {
        Decomp_spr(g_ram, 0x14000, pack);
        int src = 0x14000;
        for (int i = 0; i < 1024; i++)
        {
            Env.vram[vramOfs + i] = WORD(g_ram, src + i * 2);
        }
    }

    /// <summary>
    /// Load sprite graphics, decompress and convert 3bpp to 4bpp.
    /// C: LoadSpriteGraphics(uint16 *vram_ptr, int gfx_pack, uint8 *decomp_addr)
    /// </summary>
    private static void LoadSpriteGraphics(int vramOfs, int gfx_pack, int decompRamOfs)
    {
        Decomp_spr(g_ram, decompRamOfs, gfx_pack);
        if (SheetIsHigh(gfx_pack))
            Do3To4High(Env.vram, vramOfs, g_ram, decompRamOfs);
        else
            Do3To4Low(Env.vram, vramOfs, g_ram, decompRamOfs);
    }

    // The sheets that take the second half of their palettes.
    private static bool SheetIsHigh(int gfx_pack) => gfx_pack is 0x52 or 0x53 or 0x5a or 0x5b or 0x5c or 0x5e or 0x5f;

    /// <summary>
    /// Load background graphics, decompress and convert 3bpp to 4bpp.
    /// C: LoadBackgroundGraphics(uint16 *vram_ptr, int gfx_pack, int slot, uint8 *decomp_addr)
    /// </summary>
    private static void LoadBackgroundGraphics(int vramOfs, int gfx_pack, int slot, int decompRamOfs)
    {
        Decomp_bg(g_ram, decompRamOfs, gfx_pack);
        if ((main_tile_theme_index >= 0x20) ? (slot == 7 || slot == 2 || slot == 3 || slot == 4) : (slot >= 4))
            Do3To4High(Env.vram, vramOfs, g_ram, decompRamOfs);
        else
            Do3To4Low(Env.vram, vramOfs, g_ram, decompRamOfs);
    }

    // ========== Palette Filtering ==========

    public static void ApplyPaletteFilter_bounce()
    {
        int pfcIdx = palette_filter_countdown >= 0x10 ? 1 : 0;
        int mask = Ram.kUpperBitmasks[palette_filter_countdown & 0xf];
        int dt = darkening_or_lightening_screen != 0 ? 1 : -1;
        int j = 0;
        for (;;)
        {
            ushort c = main_palette_buffer[j], a = aux_palette_buffer[j];
            if ((kPaletteFilteringBits[(a & 0x1f) * 2 + pfcIdx] & mask) == 0) c = (ushort)(c + dt);
            if ((kPaletteFilteringBits[((a & 0x3e0) >> 4) + pfcIdx] & mask) == 0) c = (ushort)(c + (dt << 5));
            if ((kPaletteFilteringBits[((a & 0x7c00) >> 9) + pfcIdx] & mask) == 0) c = (ushort)(c + (dt << 10));
            main_palette_buffer[j] = c;
            j++;
            if (j == 1) j = 0x20;
            else if (j == 0xd8) j = 0xe0;
            else if (j == 0xf0) break;
        }
        flag_update_cgram_in_nmi++;
        if (darkening_or_lightening_screen == 0)
        {
            if (++palette_filter_countdown != mosaic_target_level) return;
            if (ParallelWorlds.On && dungeon_room_index == 0x0b)   // 07:FD34: that room's own tiles, once it is dark
            {
                main_tile_theme_index = 0x0d;
                InitializeTilesets();
            }
        }
        else
        {
            if (palette_filter_countdown-- != mosaic_target_level) return;
        }
        darkening_or_lightening_screen ^= 2;
        palette_filter_countdown = 0;
        subsubmodule_index++;
    }

    public static void PaletteFilter_Range(int from, int to)
    {
        int pfcIdx = palette_filter_countdown >= 0x10 ? 1 : 0;
        int mask = Ram.kUpperBitmasks[palette_filter_countdown & 0xf];
        int dt = darkening_or_lightening_screen != 0 ? 1 : -1;
        for (int j = from; j != to; j++)
        {
            ushort c = main_palette_buffer[j], a = aux_palette_buffer[j];
            if ((kPaletteFilteringBits[(a & 0x1f) * 2 + pfcIdx] & mask) == 0) c = (ushort)(c + dt);
            if ((kPaletteFilteringBits[((a & 0x3e0) >> 4) + pfcIdx] & mask) == 0) c = (ushort)(c + (dt << 5));
            if ((kPaletteFilteringBits[((a & 0x7c00) >> 9) + pfcIdx] & mask) == 0) c = (ushort)(c + (dt << 10));
            main_palette_buffer[j] = c;
        }
    }

    public static void PaletteFilter_IncrCountdown()
    {
        if (++palette_filter_countdown == 0x1f)
        {
            palette_filter_countdown = 0;
            darkening_or_lightening_screen ^= 2;
            if (darkening_or_lightening_screen != 0)
            {
                // C: WORD(link_actual_vel_y)++ — 16-bit increment at RAM offset 0x27
                ushort w = (ushort)(g_ram[0x27] | (g_ram[0x28] << 8));
                w++;
                g_ram[0x27] = (byte)w;
                g_ram[0x28] = (byte)(w >> 8);
            }
        }
        flag_update_cgram_in_nmi++;
    }

    public static void PaletteFilter_InitializeWhiteFilter()
    {
        PaletteFade.KeepWanted();   // port: what the colors the game does not hold go to white from
        for (int i = 0; i < 256; i++) aux_palette_buffer[i] = 0x7fff;
        main_palette_buffer[32] = main_palette_buffer[0];
        palette_filter_countdown = 0;
        darkening_or_lightening_screen = 2;
        if (overworld_screen_index == 27)
        {
            aux_palette_buffer[0] = aux_palette_buffer[32] = 0;
            main_palette_buffer[0] = main_palette_buffer[32] = 0;
        }
        mirror_ctr = 8;
        mirror_ctr2 = 0;
    }

    public static void PaletteFilter_WhirlpoolBlue()
    {
        if ((frame_counter & 1) != 0)
        {
            for (int i = 0x20; i != 0x100; i++)
            {
                ushort t = main_palette_buffer[i];
                if ((t & 0x7C00) != 0x7C00) t += 0x400;
                main_palette_buffer[i] = t;
            }
            main_palette_buffer[0] = main_palette_buffer[32];
            if ((palette_filter_countdown & 1) == 0) mosaic_level += 16;
            if (++palette_filter_countdown == 31)
            {
                palette_filter_countdown = 0;
                subsubmodule_index++;
                mosaic_level = 0xf0;
            }
        }
        BGMODE_copy = 9;
        MOSAIC_copy = (byte)(mosaic_level | 3);
        flag_update_cgram_in_nmi++;
    }

    // ========== Palette Helper Functions ==========

    /// <summary>
    /// Load a single palette row from asset data into aux_palette_buffer.
    /// C: Palette_LoadSingle(const uint16 *src, int dst, int x_ents)
    /// </summary>
    private static void Palette_LoadSingle(int assetIdx, int srcWordOffset, int dst, int x_ents)
    {
        int dstIdx = (dst + overworld_palette_aux_or_main) >> 1;
        GameLog.LogOnce($"PalSingle_{assetIdx}_{dst}", $"Palette_LoadSingle asset={assetIdx} src={srcWordOffset} dst=0x{dst:X} ow_pal_aux={overworld_palette_aux_or_main:X} dstIdx={dstIdx} ents={x_ents}");
        for (int i = 0; i <= x_ents; i++)
        {
            ushort val = Assets.GetAssetU16(assetIdx, srcWordOffset + i);
            aux_palette_buffer[dstIdx + i] = val;
            if (i == 0) GameLog.LogOnce($"PalVal_{assetIdx}_{dst}", $"  first val=0x{val:X4} written to aux[{dstIdx}] (g_ram[0x{0xC300+dstIdx*2:X}])");
        }
    }

    /// <summary>
    /// Load multiple palette rows from asset data.
    /// C: Palette_LoadMultiple(const uint16 *src, int dst, int x_ents, int y_pals)
    /// </summary>
    private static void Palette_LoadMultiple(int assetIdx, int srcWordOffset, int dst, int x_ents, int y_pals)
    {
        int count = x_ents + 1;
        int srcOff = srcWordOffset;
        do
        {
            int dstIdx = (dst + overworld_palette_aux_or_main) >> 1;
            for (int i = 0; i < count; i++)
                aux_palette_buffer[dstIdx + i] = Assets.GetAssetU16(assetIdx, srcOff + i);
            srcOff += count;
            dst += 32;
        } while (--y_pals >= 0);
    }

    /// <summary>
    /// Load palette data into both aux and main palette buffers.
    /// C: Palette_LoadMultiple_Arbitrary(const uint16 *src, int dst, int x_ents)
    /// </summary>
    // port: as a map opens, Link's colours are the map's only: the ones he comes back with stay the bunny's (mods)
    private static bool ForMapOnly => main_module_index == 14 && submodule_index is 3 or 7 && GameFaults.Corrected(GameFaults.MapsTakeBunnyColors);

    private static void Palette_LoadMultiple_Arbitrary(int assetIdx, int srcWordOffset, int dst, int x_ents, bool shownOnly = false)
    {
        int dstIdx = dst >> 1;
        for (int i = 0; i <= x_ents; i++)
        {
            ushort val = Assets.GetAssetU16(assetIdx, srcWordOffset + i);
            if (!shownOnly)
                aux_palette_buffer[dstIdx + i] = val;
            main_palette_buffer[dstIdx + i] = val;
        }
    }

    // ========== Palette Loading ==========

    public static void Palette_BgAndFixedColor_Black() { Palette_SetBgAndFixedColor(0); }

    public static void Palette_SetBgAndFixedColor(ushort color)
    {
        main_palette_buffer[0] = color;
        main_palette_buffer[32] = color;
        aux_palette_buffer[0] = color;
        aux_palette_buffer[32] = color;
        SetBackdropcolorBlack();
    }

    public static void SetBackdropcolorBlack()
    {
        COLDATA_copy0 = 0x20;
        COLDATA_copy1 = 0x40;
        COLDATA_copy2 = 0x80;
    }

    public static ushort Palette_GetOwBgColor() => GameHost.World.GroundColor(OwBgColor());   // port: the host's own colour

    private static ushort OwBgColor()
    {
        // (the backdrop's colours: a version's own, VersionTables)
        if (overworld_screen_index < 0x80)
            return (Overworld.LookScreen & 0x40) != 0 ? VersionTables.Word("kGetOwBgColor_Dark", 0x2A32) : VersionTables.Word("kGetOwBgColor_Light", 0x2669);
        if (dungeon_room_index == 0x180 || dungeon_room_index == 0x182 || dungeon_room_index == 0x183)
            return VersionTables.Word("kGetOwBgColor_Special", 0x19C6);
        return VersionTables.Word("kGetOwBgColor_Default", 0x2669);
    }

    public static void Palette_SetOwBgColor() { Palette_SetBgAndFixedColor(Palette_GetOwBgColor()); }

    public static void Palette_Load_HUD()
    {
        Palette_LoadMultiple(Assets.kHudPalData_idx, hud_palette * 32, 0x0, 15, 1);
    }

    public static void Palette_Load_DungeonSet()
    {
        int srcOff = (palette_main_indoors >> 1) * 90;
        Palette_LoadMultiple(Assets.kPalette_DungBgMain_idx, srcOff, 0x42, 14, 5);
        Palette_LoadSingle(Assets.kPalette_DungBgMain_idx, srcOff, palette_swap_flag != 0 ? kPal_sp7r : kPal_sp0r, 6);
    }

    public static void Palette_Load_OWBG3()
    {
        Palette_LoadSingle(Assets.kPalette_OverworldBgAux3_idx, overworld_palette_aux3_bp7_lo * 7, 0xE2, 6);
    }

    public static void Palette_Load_OWBGMain()
    {
        Palette_LoadMultiple(Assets.kPalette_OverworldBgMain_idx, overworld_palette_mode * 35, 0x42, 6, 4);
    }

    public static void Overworld_LoadAreaPalettesEx(byte x)
    {
        overworld_palette_mode = x;
        overworld_palette_aux_or_main &= 0xff;
        Palette_Load_SpriteMain();
        Palette_Load_SpriteEnvironment();
        Palette_Load_Sp5L();
        Palette_Load_Sp6L();
        Palette_Load_Sword();
        Palette_Load_Shield();
        Palette_Load_LinkArmorAndGloves();
        palette_sp0l = (byte)((savegame_is_darkworld & 0x40) != 0 ? 3 : 1);
        Palette_Load_Sp0L();
        Palette_Load_HUD();
        Palette_Load_OWBGMain();
        GameHost.InModWorld?.Palette();   // port: a mod's world's colors
    }

    public static void Palette_Load_OWBG1()
    {
        Palette_LoadMultiple(Assets.kPalette_OverworldBgAux12_idx, overworld_palette_aux1_bp2to4_hi * 21, 0x52, 6, 2);
    }

    public static void Palette_Load_OWBG2()
    {
        Palette_LoadMultiple(Assets.kPalette_OverworldBgAux12_idx, overworld_palette_aux2_bp5to7_hi * 21, 0xB2, 6, 2);
        if (ParallelWorlds.On && main_module_index == 0x1a && submodule_index == 0x20 && overworld_palette_aux2_bp5to7_hi == 3)
        {
            // 1B:EF21, B7C0: one scene of the credits has colours of its own
            var own = VersionTables.Words("kPw_CreditsPalette", new ushort[21]);
            for (int i = 0; i < 21; i++)
                aux_palette_buffer[(0xB2 + i / 7 * 32 + overworld_palette_aux_or_main >> 1) + i % 7] = own[i];
        }
    }

    public static void Palette_Load_Sp0L()
    {
        Palette_LoadSingle(Assets.kPalette_SpriteAux3_idx, palette_sp0l * 7, palette_swap_flag != 0 ? kPal_sp7l : kPal_sp0l, 6);
    }

    public static void Palette_Load_SpriteMain()
    {
        int srcOff = (Overworld.LookScreen & 0x40) != 0 ? 60 : 0;   // port: LookScreen (a mod's world)
        Palette_LoadMultiple(Assets.kPalette_MainSpr_idx, srcOff, kPal_sp1to4, 14, 3);
    }

    // port (Api.SpritePalettes): the three changing sprite palettes loaded again (the room's: the game loads them
    // only with an entrance), shown at once (aux and main buffers)
    internal static void ReloadSpriteAuxPalettes()
    {
        LoadSpriteAuxPalettes();
        foreach (int dst in new[] { palette_swap_flag != 0 ? kPal_sp7l : kPal_sp0l, kPal_sp5l, kPal_sp6l })
        {
            int at = (dst + overworld_palette_aux_or_main) >> 1;
            for (int i = 0; i < 7; i++)
                main_palette_buffer[at + i] = aux_palette_buffer[at + i];
        }
        flag_update_cgram_in_nmi++;
    }

    /// <summary>Port: the three of them into the wanted colors alone.</summary>
    internal static void LoadSpriteAuxPalettes()
    {
        Palette_Load_Sp0L();
        Palette_Load_Sp5L();
        Palette_Load_Sp6L();
    }

    public static void Palette_Load_Sp5L()
    {
        Palette_LoadSingle(Assets.kPalette_SpriteAux1_idx, palette_sp5l * 7, kPal_sp5l, 6);
    }

    public static void Palette_Load_Sp6L()
    {
        Palette_LoadSingle(Assets.kPalette_SpriteAux1_idx, palette_sp6l * 7, kPal_sp6l, 6);
    }

    public static void Palette_Load_SpriteEnvironment()
    {
        if (player_is_indoors != 0) Palette_Load_SpriteEnvironment_Dungeon();
        else Palette_MiscSprite_Outdoors();
    }

    public static void Palette_Load_SpriteEnvironment_Dungeon()
    {
        Palette_LoadSingle(Assets.kPalette_MiscSprite_Indoors_idx, palette_sp6r_indoors * 7, kPal_sp6r, 6);
    }

    public static void Palette_MiscSprite_Outdoors()
    {
        int t = (Overworld.LookScreen & 0x40) != 0 ? 9 : 7;   // port: LookScreen (a mod's world)
        Palette_LoadSingle(Assets.kPalette_MiscSprite_Indoors_idx, t * 7, palette_swap_flag != 0 ? kPal_sp7r : kPal_sp0r, 6);
        Palette_LoadSingle(Assets.kPalette_MiscSprite_Indoors_idx, (t - 1) * 7, kPal_sp6r, 6);
    }

    public static void Palette_Load_Sword()
    {
        int idx = ((sbyte)link_sword_type > 0) ? link_sword_type - 1 : 0;
        Palette_LoadMultiple_Arbitrary(Assets.kPalette_Sword_idx, idx * 3, kPal_Sword, 2);
        flag_update_cgram_in_nmi++;
    }

    public static void Palette_Load_Shield()
    {
        int idx = link_shield_type != 0 ? link_shield_type - 1 : 0;
        Palette_LoadMultiple_Arbitrary(Assets.kPalette_Shield_idx, idx * 4, kPal_Shield, 3);
        flag_update_cgram_in_nmi++;
    }

    public static void Palette_Load_LinkArmorAndGloves()
    {
        Palette_LoadMultiple_Arbitrary(Assets.kPalette_ArmorAndGloves_idx, link_armor * 15, kPal_ArmorGloves, 14);
        LinkHair.Loaded((kPal_ArmorGloves >> 1) + LinkHair.kHairColor, link_armor);   // port: the hair color chosen
        Palette_UpdateGlovesColor();
    }

    public static void Palette_UpdateGlovesColor()
    {
        if (link_item_gloves != 0 && !ParallelWorlds.On)   // (1B:EE24)
            main_palette_buffer[0xfd] = aux_palette_buffer[0xfd] = kGlovesColor[link_item_gloves - 1];
        flag_update_cgram_in_nmi++;
    }

    public static void Palette_RevertTranslucencySwap() { Palette_SetTranslucencySwap(false); }
    public static void Palette_AssertTranslucencySwap() { Palette_SetTranslucencySwap(true); }

    public static void Palette_SetTranslucencySwap(bool v)
    {
        palette_swap_flag = (byte)(v ? 1 : 0);
        for (int i = 0; i < 8; i++)
        {
            ushort a, b;
            a = aux_palette_buffer[i + 0x80]; b = aux_palette_buffer[i + 0xf0];
            main_palette_buffer[i + 0xf0] = aux_palette_buffer[i + 0xf0] = a;
            main_palette_buffer[i + 0x80] = aux_palette_buffer[i + 0x80] = b;
            a = aux_palette_buffer[i + 0x88]; b = aux_palette_buffer[i + 0xf8];
            main_palette_buffer[i + 0xf8] = aux_palette_buffer[i + 0xf8] = a;
            main_palette_buffer[i + 0x88] = aux_palette_buffer[i + 0x88] = b;
            a = aux_palette_buffer[i + 0xb8]; b = aux_palette_buffer[i + 0xd8];
            main_palette_buffer[i + 0xd8] = aux_palette_buffer[i + 0xd8] = a;
            main_palette_buffer[i + 0xb8] = aux_palette_buffer[i + 0xb8] = b;
        }
        flag_update_cgram_in_nmi++;
    }

    public static void LoadActualGearPalettes()
    {
        LoadGearPalettes(link_sword_type, link_shield_type, link_armor);
        if ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0 || GameFaults.Corrected(GameFaults.GlovesLoseColor))
            Palette_UpdateGlovesColor();
    }

    public static void LoadGearPalettes_bunny()
    {
        LoadGearPalettes(link_sword_type, link_shield_type, 3);
    }

    public static void LoadGearPalettes(byte sword, byte shield, byte armor)
    {
        int swordIdx = (sword != 0 && sword != 255) ? sword - 1 : 0;
        Palette_LoadMultiple_Arbitrary(Assets.kPalette_Sword_idx, swordIdx * 3, kPal_Sword, 2, ForMapOnly);

        int shieldIdx = shield != 0 ? shield - 1 : 0;
        Palette_LoadMultiple_Arbitrary(Assets.kPalette_Shield_idx, shieldIdx * 4, kPal_Shield, 3, ForMapOnly);

        Palette_LoadMultiple_Arbitrary(Assets.kPalette_ArmorAndGloves_idx, armor * 15, kPal_ArmorGloves, 14, ForMapOnly);
        LinkHair.Loaded((kPal_ArmorGloves >> 1) + LinkHair.kHairColor, armor, ForMapOnly);   // port: the hair color chosen
        flag_update_cgram_in_nmi++;
    }

    public static void Palette_ElectroThemedGear()
    {
        if (GameHost.World.FlashesOff)   // port
            return;
        LoadGearPalettes(2, 2, 4);
    }

    public static void Palette_Load_DungeonMapSprite()
    {
        Palette_LoadMultiple(Assets.kPalette_PalaceMapSpr_idx, 0, kPal_PalaceMap, 6, 2);
    }

    public static void Palette_Load_DungeonMapBG()
    {
        Palette_LoadMultiple(Assets.kPalette_PalaceMapBg_idx, 0, 0x40, 15, 5);
    }

    public static void Palette_LoadAgahnim()
    {
        int srcOff = 14 * 7;
        Palette_LoadMultiple_Arbitrary(Assets.kPalette_SpriteAux1_idx, srcOff, 0x162, 6);
        Palette_LoadMultiple_Arbitrary(Assets.kPalette_SpriteAux1_idx, srcOff, 0x182, 6);
        Palette_LoadMultiple_Arbitrary(Assets.kPalette_SpriteAux1_idx, srcOff, 0x1a2, 6);
        Palette_LoadMultiple_Arbitrary(Assets.kPalette_SpriteAux1_idx, 21 * 7, 0x1c2, 6);
        flag_update_cgram_in_nmi++;
    }

    // ========== Graphics Loading ==========

    public static void LoadDefaultGraphics()
    {
        MemBlk sprBlk = GetCompSpritePtr(0);

        var vram = Env.vram;
        int vramOfs = 0x4000;
        int src = sprBlk.offset;
        byte[] sprData = sprBlk.ptr;
        const int tmp = 0xbf;  // C: uint16 *tmp = (uint16 *)&g_ram[0xbf];

        int num = 64;
        do
        {
            for (int i = 7; i >= 0; i--, src += 2)
            {
                ushort w = WORD(sprData, src);
                vram[vramOfs++] = w;
                WORD_SET(g_ram, tmp + i * 2, (ushort)(sprData[src] | sprData[src + 1]));
            }
            for (int i = 7; i >= 0; i--, src++)
            {
                vram[vramOfs++] = (ushort)(sprData[src] | ((sprData[src] | WORD(g_ram, tmp + i * 2)) << 8));
            }
        } while (--num > 0);

        // Load 2bpp graphics used for HUD
        DecompAndUpload2bpp(0x7000, 0x6a);
        DecompAndUpload2bpp(0x7400, 0x6b);
        DecompAndUpload2bpp(0x7800, 0x69);
        if (GameCode.Has(CodeDifference.HudTilesOverlaid))
            HudTiles_UploadOverlay();
        if (GameHost.PortAdditions)
            HudTiles_AddQuarter();
    }

    /// <summary>port: the first of the two tiles that end the magic meter's "1/4" (the 1 and the bar are the "1/2"'s).</summary>
    public const int HudQuarterTile = 0x260;

    // The game writes 1/2 over the meter when magic costs half, and has nothing for a quarter (a mod's: link_magic_consumption
    // 2): its two last tiles again, a 4 in the place of the 2 (3 x 5 points, rows 2 to 6), past the video memory's end and
    // the German version's own words.
    private static void HudTiles_AddQuarter()
    {
        const int white = 2, black = 3, from = (HudQuarterTile - 0x200) * 8;
        string[] four = { "#.#", "#.#", "###", "..#", "..#" };
        var ppu = Env.ppu;
        bool overlaid = GameCode.Has(CodeDifference.HudTilesOverlaid);
        var words = new ushort[from + 16];
        if (overlaid)
            ppu.pastVram.AsSpan(0, Math.Min(ppu.pastVram.Length, from)).CopyTo(words);
        for (int row = 0; row < 8; row++)
        {
            (words[from + row], words[from + 8 + row]) = (ppu.vram[0x7000 + 0x51 * 8 + row], ppu.vram[0x7000 + 0xfa * 8 + row]);
            if (row is < 2 or > 6)
                continue;
            for (int x = 0; x < 3; x++)
            {
                ref ushort word = ref words[from + row + (x == 0 ? 0 : 8)];
                int bit = x == 0 ? 0 : 8 - x, colour = four[row - 2][x] == '#' ? white : black;
                word = (ushort)(word & ~(0x101 << bit) | (colour & 1) << bit | colour >> 1 << bit + 8);
            }
        }
        (ppu.pastVram, ppu.pastVramFrom) = overlaid ? (words, 0) : (words[from..], from);
    }

    /// <summary>CodeDifference.HudTilesOverlaid: the version's own tiles after the HUD's (the German version's words:
    /// VersionTables kHudTilesOverlay, from its ROM; 0E:FA00 to VRAM 0x7000, tiles 0x200 and on of its text layer, whose
    /// tiles start at 0x6000). The port's start at 0x7000 for every version: these tiles are past the video memory.</summary>
    private static void HudTiles_UploadOverlay()
    {
        byte[] t = VersionTables.Bytes("kHudTilesOverlay", Array.Empty<byte>());
        var words = new ushort[t.Length / 2];
        for (int i = 0; i < words.Length; i++)
            words[i] = (ushort)(t[i * 2] | t[i * 2 + 1] << 8);
        (Env.ppu.pastVram, Env.ppu.pastVramFrom) = (words, 0);
    }

    // port: a number past its table, where the C reads whatever follows it: the sword left with the smiths (255), the
    // voice that calls Link after the Master Sword (follower 14). Neither has a picture: the table's first one.
    private static ushort GfxOffs(ushort[] table, int i) => i < table.Length ? table[i] : table[0];

    public static void DecompressSwordGraphics()
    {
        Decomp_spr(g_ram, 0x14600, 0x5f);
        Decomp_spr(g_ram, 0x14000, 0x5e);
        int srcOfs = 0x14000 + GfxOffs(kSwordTypeToGfxOffs, link_sword_type);
        Expand3To4High(0x9000, srcOfs, 0, 12);
        Expand3To4High(0x9000 + 0x180, srcOfs + 0x180, 0, 12);
    }

    public static void DecompressShieldGraphics()
    {
        Decomp_spr(g_ram, 0x14600, 0x5f);
        Decomp_spr(g_ram, 0x14000, 0x5e);
        int srcOfs = 0x14000 + kShieldTypeToGfxOffs[link_shield_type];
        Expand3To4High(0x9000 + 0x300, srcOfs, 0, 6);
        Expand3To4High(0x9000 + 0x3c0, srcOfs + 0x180, 0, 6);
    }

    public static void LoadFollowerGraphics()
    {
        byte yv = 0x64;
        if (follower_indicator != 1)
        {
            yv = 0x66;
            if (follower_indicator >= 9)
            {
                yv = 0x59;
                if (follower_indicator >= 12)
                    yv = 0x58;
            }
        }
        Decomp_spr(g_ram, 0x14600, yv);
        Decomp_spr(g_ram, 0x14000, 0x65);
        Do3To4Low16Bit(0x9000 + 0x2940, 0x14000 + GfxOffs(kTagalongWhich, follower_indicator), 0x20);
    }

    public static void ReloadPreviouslyLoadedSheets()
    {
        Decomp_bg(g_ram, 0x6000, aux_bg_subset_0);
        Decomp_bg(g_ram, 0x6600, aux_bg_subset_1);
        Decomp_bg(g_ram, 0x6c00, aux_bg_subset_2);
        Decomp_bg(g_ram, 0x7200, aux_bg_subset_3);
        Decomp_spr(g_ram, 0x7800, sprite_gfx_subset_0);
        Decomp_spr(g_ram, 0x7e00, sprite_gfx_subset_1);
        Decomp_spr(g_ram, 0x8400, sprite_gfx_subset_2);
        Decomp_spr(g_ram, 0x8a00, sprite_gfx_subset_3);
        incremental_counter_for_vram = 0;
    }

    /// <summary>
    /// port: before <see cref="LoadTransAuxGFX"/> for the picture of an area Link is not in: the background's tiles its
    /// theme leaves (a 0) are its world's own, as when that world is loaded (InitializeTilesets), not those in memory -
    /// while the mirror takes Link away, they are still the other world's, or a dungeon's.
    /// </summary>
    public static void LoadMainAuxGFX()
    {
        for (int i = 0; i < 4; i++)
            if (kAuxTilesets[aux_tile_theme_index, i] == 0)
                Decomp_bg(g_ram, 0x6000 + i * 0x600, kMainTilesets[main_tile_theme_index, 3 + i]);
    }

    /// <summary>port: the sheets a sprite set leaves as they are in video memory (a 0): bit n, the nth of its four.</summary>
    public static byte SpriteSheetsLeft(int set)
    {
        int left = 0;
        for (int i = 0; i < 4; i++)
            if (kSpriteTilesets[set, i] == 0)
                left |= 1 << i;
        return (byte)left;
    }

    public static void WriteTo4BPPBuffer_at_7F4000(byte a)
    {
        int srcOfs = 0x14000 + kDecodeAnimatedSpriteTile_Tab[a];
        Expand3To4High(0x9000 + 0x2d40, srcOfs, 0, 2);
        Expand3To4High(0x9000 + 0x2d40 + 0x40, srcOfs + 0x180, 0, 2);
    }

    public static void DecodeAnimatedSpriteTile_variable(byte a)
    {
        byte y = (a == 0x23 || a >= 0x37) ? (byte)0x5d :
                 (a == 0xc || a >= 0x24) ? (byte)0x5c : (byte)0x5b;
        Decomp_spr(g_ram, 0x14600, y);
        Decomp_spr(g_ram, 0x14000, 0x5a);
        WriteTo4BPPBuffer_at_7F4000(a);
    }

    public static void InitializeTilesets()
    {
        LoadCommonSprites();

        int sgi = sprite_graphics_index;
        if (kSpriteTilesets[sgi, 0] != 0) sprite_gfx_subset_0 = kSpriteTilesets[sgi, 0];
        if (kSpriteTilesets[sgi, 1] != 0) sprite_gfx_subset_1 = kSpriteTilesets[sgi, 1];
        if (kSpriteTilesets[sgi, 2] != 0) sprite_gfx_subset_2 = kSpriteTilesets[sgi, 2];
        if (kSpriteTilesets[sgi, 3] != 0) sprite_gfx_subset_3 = kSpriteTilesets[sgi, 3];

        LoadSpriteGraphics(0x5000, sprite_gfx_subset_0, 0x7800);
        LoadSpriteGraphics(0x5400, sprite_gfx_subset_1, 0x7e00);
        LoadSpriteGraphics(0x5800, sprite_gfx_subset_2, 0x8400);
        LoadSpriteGraphics(0x5c00, sprite_gfx_subset_3, 0x8a00);

        int mti = main_tile_theme_index;
        int ati = aux_tile_theme_index;

        aux_bg_subset_0 = kAuxTilesets[ati, 0] != 0 ? kAuxTilesets[ati, 0] : kMainTilesets[mti, 3];
        aux_bg_subset_1 = kAuxTilesets[ati, 1] != 0 ? kAuxTilesets[ati, 1] : kMainTilesets[mti, 4];
        aux_bg_subset_2 = kAuxTilesets[ati, 2] != 0 ? kAuxTilesets[ati, 2] : kMainTilesets[mti, 5];
        aux_bg_subset_3 = kAuxTilesets[ati, 3] != 0 ? kAuxTilesets[ati, 3] : kMainTilesets[mti, 6];

        LoadBackgroundGraphics(0x2000, kMainTilesets[mti, 0], 7, 0x14000);
        LoadBackgroundGraphics(0x2400, kMainTilesets[mti, 1], 6, 0x14000);
        LoadBackgroundGraphics(0x2800, kMainTilesets[mti, 2], 5, 0x14000);
        LoadBackgroundGraphics(0x2c00, aux_bg_subset_0, 4, 0x6000);
        LoadBackgroundGraphics(0x3000, aux_bg_subset_1, 3, 0x6600);
        LoadBackgroundGraphics(0x3400, aux_bg_subset_2, 2, 0x6c00);
        LoadBackgroundGraphics(0x3800, aux_bg_subset_3, 1, 0x7200);
        LoadBackgroundGraphics(0x3c00, kMainTilesets[mti, 7], 0, 0x14000);
    }

    public static void LoadCommonSprites()
    {
        Do3To4High(Env.vram, 0x4400, GetCompSpritePtr(misc_sprites_graphics_index));
        if (main_module_index != 1)
        {
            Do3To4Low(Env.vram, 0x4800, GetCompSpritePtr(6));
            Do3To4Low(Env.vram, 0x4c00, GetCompSpritePtr(7));
        }
        else
        {
            // select file screen
            LoadSpriteGraphics(0x4800, 94, 0x14000);
            LoadSpriteGraphics(0x4c00, 95, 0x14000);
        }
    }

    public static void LoadTransAuxGFX()
    {
        int ati = aux_tile_theme_index;
        if (kAuxTilesets[ati, 0] != 0)
        {
            aux_bg_subset_0 = kAuxTilesets[ati, 0];
            Decomp_bg(g_ram, 0x6000, aux_bg_subset_0);
        }
        if (kAuxTilesets[ati, 1] != 0)
        {
            aux_bg_subset_1 = kAuxTilesets[ati, 1];
            Decomp_bg(g_ram, 0x6600, aux_bg_subset_1);
        }
        if (kAuxTilesets[ati, 2] != 0)
        {
            aux_bg_subset_2 = kAuxTilesets[ati, 2];
            Decomp_bg(g_ram, 0x6c00, aux_bg_subset_2);
        }
        if (kAuxTilesets[ati, 3] != 0)
        {
            aux_bg_subset_3 = kAuxTilesets[ati, 3];
            Decomp_bg(g_ram, 0x7200, aux_bg_subset_3);
        }
        Gfx_LoadSpritesInner(0x7800);
    }

    /// <summary>Port: the sheets of sprite_graphics_index's set, as the video memory takes them, at 0x10000 of the memory (<see cref="RoomPictures"/>).</summary>
    internal static void LoadSpriteSheets()
    {
        Gfx_LoadSpritesInner(0x7800);
        LoadNewSpriteGFXSet();
    }

    private static void Gfx_LoadSpritesInner(int dstRamOfs)
    {
        int sgi = sprite_graphics_index;
        if (kSpriteTilesets[sgi, 0] != 0) sprite_gfx_subset_0 = kSpriteTilesets[sgi, 0];
        Decomp_spr(g_ram, dstRamOfs, sprite_gfx_subset_0);
        if (kSpriteTilesets[sgi, 1] != 0) sprite_gfx_subset_1 = kSpriteTilesets[sgi, 1];
        Decomp_spr(g_ram, dstRamOfs + 0x600, sprite_gfx_subset_1);
        if (kSpriteTilesets[sgi, 2] != 0) sprite_gfx_subset_2 = kSpriteTilesets[sgi, 2];
        Decomp_spr(g_ram, dstRamOfs + 0x600 * 2, sprite_gfx_subset_2);
        if (kSpriteTilesets[sgi, 3] != 0) sprite_gfx_subset_3 = kSpriteTilesets[sgi, 3];
        Decomp_spr(g_ram, dstRamOfs + 0x600 * 3, sprite_gfx_subset_3);
        incremental_counter_for_vram = 0;
    }

    public static void Graphics_IncrementalVRAMUpload()
    {
        if (incremental_counter_for_vram == 16) return;
        byte[] dst = { 0x50,0x51,0x52,0x53,0x54,0x55,0x56,0x57,0x58,0x59,0x5a,0x5b,0x5c,0x5d,0x5e,0x5f };
        byte[] src = { 0x0,0x2,0x4,0x6,0x8,0xa,0xc,0xe,0x10,0x12,0x14,0x16,0x18,0x1a,0x1c,0x1e };
        nmi_update_tilemap_dst = dst[incremental_counter_for_vram];
        nmi_update_tilemap_src = (ushort)(src[incremental_counter_for_vram] << 8);
        incremental_counter_for_vram++;
    }

    public static void PrepTransAuxGfx()
    {
        Do3To4High16Bit(0x10000, 0x6000, 0x40);
        if (aux_tile_theme_index >= 32)
        {
            Do3To4High16Bit(0x10800, 0x6600, 0x80);
            Do3To4Low16Bit(0x11800, 0x7200, 0x40);
        }
        else
        {
            Do3To4Low16Bit(0x10800, 0x6600, 0xC0);
        }
    }

    public static void LoadNewSpriteGFXSet()
    {
        Do3To4Low16Bit(0x10000, 0x7800, 0xC0);
        if (sprite_gfx_subset_3 == 0x52 || sprite_gfx_subset_3 == 0x53 ||
            sprite_gfx_subset_3 == 0x5a || sprite_gfx_subset_3 == 0x5b)
            Do3To4High16Bit(0x11800, 0x8a00, 0x40);
        else
            Do3To4Low16Bit(0x11800, 0x8a00, 0x40);
    }

    public static void Attract_LoadBG3GFX()
    {
        DecompAndUpload2bpp(0x7800, 0x67);
    }

    /// <summary>TransferFontToVRAM: the text's letters into the text layer's tiles. The French, German and Canadian ROMs
    /// upload twice as many (00:E512, 0x1000 words: kFont_SecondHalf, the credits' Y, Z and signs) except in the
    /// file select, whose own upload is the USA's (00:E4C9): <paramref name="secondHalf"/> false.</summary>
    public static void TransferFontToVRAM(bool secondHalf = true)
    {
        if (Messaging.JapaneseText.On) { Messaging.JapaneseText.TransferFontToVRAM(); return; }   // Japan 1.0: from its sheet (00:E596)
        // C: memcpy(&g_zenv.vram[0x7000], FindIndexInMemblk(kDialogueFont(0), 0).ptr, 0x800 * sizeof(uint16));
        // Two levels of lookup: first get dialogue font container, then get sub-element 0
        MemBlk fontContainer = Assets.kDialogueFont(0);
        MemBlk fontBlk = TypeHelpers.FindIndexInMemblk(fontContainer, 0);
        for (int i = 0; i < 0x800; i++)
        {
            Env.vram[0x7000 + i] = WORD(fontBlk.ptr, fontBlk.offset + i * 2);
        }
        if (secondHalf)
            VersionTables.Words("kFont_SecondHalf", Array.Empty<ushort>()).CopyTo(Env.vram, 0x7800);
    }

    public static void DecompressAnimatedDungeonTiles(byte a)
    {
        Decomp_bg(g_ram, 0x14000, a);
        Do3To4Low16Bit(0x9000 + 0x1680, 0x14000, 48);
        Decomp_bg(g_ram, 0x14000, 0x5c);
        Do3To4Low16Bit(0x9000 + 0x1C80, 0x14000, 48);

        for (int i = 0; i < 256; i++)
        {
            int p = 0x9000 + i * 2;
            ushort x = WORD(g_ram, p + 0x1880);
            WORD_SET(g_ram, p + 0x1880, WORD(g_ram, p + 0x1C80));
            WORD_SET(g_ram, p + 0x1C80, WORD(g_ram, p + 0x1E80));
            WORD_SET(g_ram, p + 0x1E80, WORD(g_ram, p + 0x1A80));
            WORD_SET(g_ram, p + 0x1A80, x);
        }
        animated_tile_vram_addr = 0x3b00;
    }

    public static void DecompressAnimatedOverworldTiles(byte a)
    {
        Decomp_bg(g_ram, 0x14000, a);
        Do3To4Low16Bit(0x9000 + 0x1680, 0x14000, 64);
        Decomp_bg(g_ram, 0x14000, a + 1);
        Do3To4Low16Bit(0x9000 + 0x1E80, 0x14000, 32);
        animated_tile_vram_addr = 0x3c00;
    }

    public static void Graphics_LoadChrHalfSlot()
    {
        int k = load_chr_halfslot_even_odd;
        if (k == 0) return;

        sbyte sp6 = kGraphicsLoadSp6[k - 1];
        if (sp6 >= 0)
        {
            palette_sp6r_indoors = (byte)sp6;
            if (k == 1)
            {
                palette_sp6r_indoors = 10;
                overworld_palette_aux_or_main = 0x200;
                Palette_Load_SpriteEnvironment();
                flag_update_cgram_in_nmi++;
            }
            else
            {
                overworld_palette_aux_or_main = 0x200;
                Palette_Load_SpriteEnvironment_Dungeon();
                flag_update_cgram_in_nmi++;
            }
        }

        int tilebytes = 0x44;
        int bank_offs = 0;
        load_chr_halfslot_even_odd++;

        if ((load_chr_halfslot_even_odd & 1) != 0)
        {
            load_chr_halfslot_even_odd = 0;
            if (k != 18)
            {
                bank_offs = 0x300;
                tilebytes = 0x46;
                if (k == 2) flag_custom_spell_anim_active = 0;
            }
        }
        g_ram[0x116] = (byte)tilebytes; // BYTE(nmi_load_target_addr)
        nmi_subroutine_index = 11;

        k = kGraphicsHalfSlotPacks[k - 1];
        if (k == 1) k = misc_sprites_graphics_index;

        MemBlk srcBlk = GetCompSpritePtr(k);
        int srcP = srcBlk.offset + bank_offs;
        byte[] sprdata = new byte[24];
        int num = 32;
        int dst = 0x11000;

        do
        {
            for (int i = 0; i < 24; i++)
                sprdata[i] = srcBlk.ptr[srcP++];

            int s = 0, s2 = 16;
            int n = 8;
            do
            {
                ushort t = (ushort)(sprdata[s] | (sprdata[s + 1] << 8));
                byte u = sprdata[s2];
                g_ram[dst] = (byte)t;
                g_ram[dst + 1] = (byte)(t >> 8);
                ushort high = (ushort)(((t | (t >> 8) | u) << 8) | u);
                g_ram[dst + 16] = (byte)high;
                g_ram[dst + 17] = (byte)(high >> 8);
                s += 2; s2 += 1; dst += 2;
            } while (--n > 0);
            dst += 16;
        } while (--num > 0);
    }

    // ========== Mirror Warp Animation ==========

    public static void AnimateMirrorWarp()
    {
        int st = overworld_map_state++;
        nmi_subroutine_index = nmi_disable_core_updates = kMirrorWarp_LoadNext_NmiLoad[st];
        byte xt = (byte)((Overworld.LookScreen & 0x40) != 0 ? 8 : 0);   // port: LookScreen (a mod's world)

        switch (st)
        {
            case 0:
                if (++mirror_ctr2 != 32)
                    overworld_map_state = 0;
                else
                    Overworld.SetTargetOverworldWarpToPyramid();
                break;
            case 1:
                AnimateMirrorWarp_DecompressNewTileSets();
                Decomp_bg(g_ram, 0x14000, Overworld.kVariousPacks[xt]);
                Decomp_bg(g_ram, 0x14600, Overworld.kVariousPacks[xt + 1]);
                Do3To4High16Bit(0x10000, 0x14000, 64);
                Do3To4Low16Bit(0x10800, 0x14600, 64);
                break;
            case 2:
                Decomp_bg(g_ram, 0x14000, Overworld.kVariousPacks[xt + 2]);
                Decomp_bg(g_ram, 0x14600, Overworld.kVariousPacks[xt + 3]);
                Do3To4Low16Bit(0x10000, 0x14000, 64);
                Do3To4High16Bit(0x10800, 0x14600, 64);
                break;
            case 3:
                Decomp_bg(g_ram, 0x14000, aux_bg_subset_1);
                Decomp_bg(g_ram, 0x14600, aux_bg_subset_2);
                Do3To4High16Bit(0x10000, 0x14000, 128);
                break;
            case 4:
                Decomp_bg(g_ram, 0x14000, Overworld.kVariousPacks[xt + 4]);
                Decomp_bg(g_ram, 0x14600, Overworld.kVariousPacks[xt + 5]);
                Do3To4Low16Bit(0x10000, 0x14000, 128);
                break;
            case 5:
                Overworld.PreOverworld_LoadOverlays();
                if ((byte)overworld_screen_index == 27 || (byte)overworld_screen_index == 91)
                    TS_copy = 1;
                submodule_index--;
                nmi_subroutine_index = nmi_disable_core_updates = 12;
                break;
            case 6:
            case 9:
                nmi_subroutine_index = nmi_disable_core_updates = 13;
                break;
            case 7:
                Overworld.Overworld_DrawScreenAtCurrentMirrorPosition();
                nmi_disable_core_updates++;
                break;
            case 8:
                Overworld.MirrorWarp_LoadSpritesAndColors();
                nmi_subroutine_index = nmi_disable_core_updates = 12;
                break;
            case 10:
            {
                byte t2 = (byte)(Overworld.LookScreen & 0xbf);   // port: LookScreen (a mod's world)
                DecompressAnimatedOverworldTiles((byte)(t2 == 3 || t2 == 5 || t2 == 7 ? 0x58 : 0x5a));
                break;
            }
            case 11:
            {
                byte t2 = (byte)Overworld.LookScreen;   // port: LookScreen (a mod's world)
                TS_copy = (byte)(
                    (t2 == 0 || t2 == 0x70 || t2 == 0x40 || t2 == 0x5b ||
                     t2 == 3 || t2 == 5 || t2 == 7 || t2 == 0x43 || t2 == 0x45 || t2 == 0x47)
                    ? 1 : 0);
                MemBlk blk = GetCompSpritePtr(Overworld.kVariousPacks[xt + 6]);
                Do3To4High16Bit(0x10000, blk.ptr, blk.offset, 64);
                break;
            }
            case 12:
            {
                Decomp_spr(g_ram, 0x14000, sprite_gfx_subset_0);
                Decomp_spr(g_ram, 0x14600, sprite_gfx_subset_1);
                int tt = BitConverter.ToUInt16(g_ram, 0xC2FC);  // WORD(sprite_gfx_subset_0)
                if (tt == 0x52 || tt == 0x53 || tt == 0x5a || tt == 0x5b)
                    Do3To4High16Bit(0x10000, 0x14000, 64);
                else
                    Do3To4Low16Bit(0x10000, 0x14000, 64);
                Do3To4Low16Bit(0x10800, 0x14600, 64);
                break;
            }
            case 13:
                Decomp_spr(g_ram, 0x14000, sprite_gfx_subset_2);
                Decomp_spr(g_ram, 0x14600, sprite_gfx_subset_3);
                Do3To4Low16Bit(0x10000, 0x14000, 128);
                Player.HandleFollowersAfterMirroring();
                break;
            case 14:
                overworld_map_state = 14;
                break;
        }
    }

    private static void AnimateMirrorWarp_DecompressNewTileSets()
    {
        int mti = main_tile_theme_index;
        int ati = aux_tile_theme_index;

        aux_bg_subset_0 = kAuxTilesets[ati, 0] != 0 ? kAuxTilesets[ati, 0] : kMainTilesets[mti, 3];
        aux_bg_subset_1 = kAuxTilesets[ati, 1] != 0 ? kAuxTilesets[ati, 1] : kMainTilesets[mti, 4];
        aux_bg_subset_2 = kAuxTilesets[ati, 2] != 0 ? kAuxTilesets[ati, 2] : kMainTilesets[mti, 5];
        aux_bg_subset_3 = kAuxTilesets[ati, 3] != 0 ? kAuxTilesets[ati, 3] : kMainTilesets[mti, 6];

        int sgi = sprite_graphics_index;
        if (kSpriteTilesets[sgi, 0] != 0) sprite_gfx_subset_0 = kSpriteTilesets[sgi, 0];
        if (kSpriteTilesets[sgi, 1] != 0) sprite_gfx_subset_1 = kSpriteTilesets[sgi, 1];
        if (kSpriteTilesets[sgi, 2] != 0) sprite_gfx_subset_2 = kSpriteTilesets[sgi, 2];
        if (kSpriteTilesets[sgi, 3] != 0) sprite_gfx_subset_3 = kSpriteTilesets[sgi, 3];
    }

    // ========== Spotlight / Iris Effects ==========

    public static void IrisSpotlight_close() { SpotlightInternal(0x7e, 0); }
    public static void Spotlight_open() { SpotlightInternal(0, 2); }

    public static void SpotlightInternal(byte x, byte y)
    {
        spotlight_var1 = x;
        spotlight_var2 = y;
        HdmaSetup(0xF2FB, 0xF2FB, 0x41, unchecked((byte)Snes.SnesRegs.WH0), unchecked((byte)Snes.SnesRegs.WH0), 0);
        W12SEL_copy = 0x33;
        W34SEL_copy = 3;
        WOBJSEL_copy = 0x33;
        TMW_copy = TM_copy;
        TSW_copy = TS_copy;
        if (player_is_indoors == 0)
        {
            COLDATA_copy0 = 0x20;
            COLDATA_copy1 = 0x40;
            COLDATA_copy2 = 0x80;
        }
        IrisSpotlight_ConfigureTable();
        HDMAEN_copy = 0x80;
        INIDISP_copy = 0xf;
    }

    public static void IrisSpotlight_ConfigureTable()
    {
        ushort r14 = (ushort)(link_y_coord - BG2VOFS_copy2 + 12);
        spotlight_y_lower = (ushort)(r14 - spotlight_var1);
        spotlight_y_upper = (ushort)(r14 + spotlight_var1);
        spotlight_var3 = (ushort)(link_x_coord - BG2HOFS_copy2 + 8);
        spotlight_var4 = spotlight_var1;
        DoorCircle.Note((short)spotlight_var3, (short)r14, (byte)spotlight_var1);   // port: its edges in a wide picture
        ushort r6 = (ushort)(r14 * 2);
        if (r6 < 224) r6 = 224;
        ushort r4 = (ushort)(r14 * 2 - r6);
        for (;;)
        {
            ushort r8 = 0xff;
            if (r6 < spotlight_y_upper)
            {
                byte t = (byte)spotlight_var4;
                if (spotlight_var4 != 0) spotlight_var4--;
                r8 = IrisSpotlight_CalculateCircleValue(t);
            }
            if (r4 < 240) hdma_table_dynamic[r4] = r8;
            if (r6 < 240) hdma_table_dynamic[r6] = r8;
            if (r4 == r14) break;
            r4++; r6--;
        }
        for (int i = 224; i < 240; i++) hdma_table_dynamic[i] = 0;

        // C reference: memcpy(hdma_table_unused, hdma_table_dynamic, 224 * sizeof(uint16))
        for (int i = 0; i < 224; i++) hdma_table_unused[i] = hdma_table_dynamic[i];

        // (a PAL version's own steps and goals: VersionTables, as words)
        spotlight_var1 = (byte)(spotlight_var1 + (short)VersionTables.Words("kSpotlight_delta_size", kSpotlight_delta_size_Words)[spotlight_var2 >> 1]);
        if (!(ZeldaRtl.RegionLoading && main_module_index == 16 && submodule_index == 1)   // port: a border of a project's world crossed on foot: no circle opens
            && spotlight_var1 != (byte)VersionTables.Words("kSpotlight_goal", kSpotlight_goal_Words)[spotlight_var2 >> 1]) return;

        if (spotlight_var2 == 0) INIDISP_copy = 0x80;
        else IrisSpotlight_ResetTable();
        subsubmodule_index = 0;
        submodule_index = 0;

        // C reference: music control when spotlight completes in module 7 or 16
        if (main_module_index == 7 || main_module_index == 16)
        {
            if (player_is_indoors == 0)
            {
                if (!Overworld.MusicByRules)
                    sound_effect_ambient = (byte)(Get_overworld_music((byte)overworld_screen_index) >> 4);
                else if (Overworld.IsDarkDeathMountain((byte)overworld_screen_index))
                    sound_effect_ambient = 9;
            }
            if (queued_music_control != 0xff)
                music_control = queued_music_control;
        }
        GameHost.Doors.OnIrisClosed();   // port: a door several mods share asks where to go (Api.DoorChoices)
        main_module_index = saved_module_for_menu;
        if (main_module_index == 6)
            Sprite.Sprite_ResetAll();
    }

    public static void IrisSpotlight_ResetTable()
    {
        for (int i = 0; i < 240; i++) hdma_table_dynamic[i] = 0xff00;
        DoorCircle.NoteOpen();   // port
    }

    public static ushort IrisSpotlight_CalculateCircleValue(byte a)
    {
        byte t = (byte)(snes_divide((ushort)(a << 8), (byte)spotlight_var1) >> 1);
        if (t >= kConfigureSpotlightTable_Helper_Tab.Length) return 0xff;   // port: Link far out of the screen (the C reads past its table)
        byte r10 = kConfigureSpotlightTable_Helper_Tab[t];
        ushort p = (ushort)(2 * (byte)(r10 * (byte)spotlight_var1 >> 8));
        if (r10 == 0) return 0xff;
        ushort r2 = (ushort)(spotlight_var3 + p);
        ushort r0 = (ushort)(spotlight_var3 - p);
        r0 = (short)r0 < 0 ? (ushort)0 : r0 < 255 ? r0 : (ushort)255;
        r2 = r2 < 255 ? r2 : (ushort)255;
        r0 |= (ushort)(r2 << 8);
        return r0 == 0xffff ? (ushort)0xff : r0;
    }

    public static ushort snes_divide(ushort dividend, byte divisor)
    {
        return divisor != 0 ? (ushort)(dividend / divisor) : (ushort)0xffff;
    }

    // ========== Flash / Whiten ==========

    public static ushort Filter_Majorly_Whiten_Color(ushort c)
    {
        int amt = (enhanced_features0 & Features.kFeatures0_DimFlashes) != 0 ? 3 : 14;
        int r = (c & 0x1f) + amt;
        int g = (c & 0x3e0) + (amt << 5);
        int b = (c & 0x7c00) + (amt << 10);
        if (r > 0x1f) r = 0x1f;
        if (g > 0x3e0) g = 0x3e0;
        if (b > 0x7c00) b = 0x7c00;
        return (ushort)(r | g | b);
    }

    public static void Filter_Majorly_Whiten_Bg()
    {
        if (GameHost.World.FlashesOff)
        {
            // port: nothing lights up but the floor only seen in a flash, in the four rooms that have one
            if (main_module_index == 7 && dungeon_room_index is 0x3c or 0x9c or 0x9d or 0xa5)
                for (int i = 0x7b; i <= 0x7c; i++)
                    main_palette_buffer[i] = Filter_Majorly_Whiten_Color(aux_palette_buffer[i]);
            return;
        }
        for (int i = 32; i < 128; i++)
            main_palette_buffer[i] = Filter_Majorly_Whiten_Color(aux_palette_buffer[i]);
        main_palette_buffer[0] = aux_palette_buffer[0] != 0 ? main_palette_buffer[32] : (ushort)0;
    }

    public static void Palette_Restore_BG_From_Flash()
    {
        for (int i = 32; i < 128; i++)
            main_palette_buffer[i] = aux_palette_buffer[i];
        main_palette_buffer[0] = main_palette_buffer[32];
        Palette_Restore_Coldata();
    }

    /// <summary>The fixed colour the ROM stores with STX $9C then STY $9D (X's high byte overwritten): a version's
    /// own X and Y operands (VersionTables), else the C's.</summary>
    internal static uint FixedColor(string xName, ushort x, string yName, ushort y) =>
        (uint)(VersionTables.Word(xName, x) & 0xff | VersionTables.Word(yName, y) << 8);

    public static void Palette_Restore_Coldata()
    {
        if (player_is_indoors == 0)
        {
            uint rgb;
            byte sc = (byte)overworld_screen_index;
            // (a version's own colours, VersionTables: the ROM's X then Y, $9C from X's low byte, $9D-$9E from Y)
            rgb = sc switch
            {
                3 or 5 or 7 => FixedColor("kRestoreColdata_MountainX", 0x4c26, "kRestoreColdata_MountainY", 0x8c4c),
                0x43 or 0x45 or 0x47 => FixedColor("kRestoreColdata_DarkMountainX", 0x4a26, "kRestoreColdata_DarkMountainY", 0x874a),
                0x5b => FixedColor("kRestoreColdata_PyramidX", 0x4f33, "kRestoreColdata_PyramidY", 0x894f),
                _ => 0x804020,
            };
            COLDATA_copy0 = (byte)(rgb);
            COLDATA_copy1 = (byte)(rgb >> 8);
            COLDATA_copy2 = (byte)(rgb >> 16);
        }
    }

    public static void Palette_Restore_BG_And_HUD()
    {
        // C: memcpy(main_palette_buffer, aux_palette_buffer, 256) => 256 bytes = 128 words (BG + HUD only)
        for (int i = 0; i < 128; i++) main_palette_buffer[i] = aux_palette_buffer[i];
        flag_update_cgram_in_nmi++;
        Palette_Restore_Coldata();
    }

    public static void HandleScreenFlash()
    {
        int j = intro_times_pal_flash;
        if (j == 0 || submodule_index != 0) return;
        if (--intro_times_pal_flash == 0) { Palette_Restore_BG_And_HUD(); return; }
        if ((j & 1) != 0) Filter_Majorly_Whiten_Bg();
        else Palette_Restore_BG_From_Flash();
        flag_update_cgram_in_nmi++;
    }

    public static void Palette_FadeIntroOneStep()
    {
        PaletteFilter_RestoreAdditive(0x100, 0x1a0);
        PaletteFilter_RestoreAdditive(0xc0, 0x100);
        // C: BYTE(palette_filter_countdown) -= 1 — only modifies the low byte
        g_ram[0xC007] = (byte)(g_ram[0xC007] - 1);
        flag_update_cgram_in_nmi++;
    }

    public static void MirrorWarp_RunAnimationSubmodules()
    {
        if (--mirror_ctr != 0) { AnimateMirrorWarp(); return; }
        mirror_ctr = 2;
        PaletteFilter_BlindingWhite();
    }

    public static void PaletteFilter_BlindingWhite()
    {
        if (darkening_or_lightening_screen == 0xff) return;
        if (darkening_or_lightening_screen == 2)
        {
            PaletteFilter_RestoreAdditive(0x40, 0x1b0);
            PaletteFilter_RestoreAdditive(0x1c0, 0x1e0);
        }
        else
        {
            PaletteFilter_RestoreSubtractive(0x40, 0x1b0);
            PaletteFilter_RestoreSubtractive(0x1c0, 0x1e0);
        }
        PaletteFilter_StartBlindingWhite();
    }

    public static void PaletteFilter_StartBlindingWhite()
    {
        main_palette_buffer[0] = main_palette_buffer[32];
        if (darkening_or_lightening_screen == 0)
        {
            if (++palette_filter_countdown == 66)
            {
                darkening_or_lightening_screen = 0xff;
                mirror_ctr = 32;
            }
        }
        else
        {
            if (++palette_filter_countdown == 31)
            {
                darkening_or_lightening_screen ^= 2;
                // C: if (main_module_index != 21) return; — skip flag_update_cgram_in_nmi
                if (main_module_index != 21)
                    return;
                // HDMA setup for module 21 (triforce room)
                HDMAEN_copy = 0;
                for (int i = 0; i < 240; i++)
                    hdma_table_dynamic[i] = 0x778;
                HDMAEN_copy = 0xc0;
            }
        }
        flag_update_cgram_in_nmi++;
    }

    // ========== Overworld Palettes ==========

    public static void Overworld_LoadAllPalettes()
    {
        // C: memset(aux_palette_buffer + 0x180/2, 0, 128) => 128 bytes = 64 words at index 0xC0
        for (int i = 0xc0; i < 0x100; i++) aux_palette_buffer[i] = 0;
        // C: memset(main_palette_buffer, 0, 512) => 512 bytes = 256 words
        for (int i = 0; i < 256; i++) main_palette_buffer[i] = 0;

        bool ownSets = !GameCode.Has(CodeDifference.TitleOlderPaletteSets);
        overworld_palette_mode = (byte)(ownSets ? 5 : 4);
        overworld_palette_aux1_bp2to4_hi = 3;
        overworld_palette_aux2_bp5to7_hi = 3;
        overworld_palette_aux3_bp7_lo = (byte)(ownSets ? 0 : 3);
        palette_sp6r_indoors = 5;
        if (ownSets)
        {
            palette_sp0l = 11;
            palette_swap_flag = 0;
        }
        overworld_palette_aux_or_main = 0;

        Palette_BgAndFixedColor_Black();
        if (ownSets)
            Palette_Load_Sp0L();
        Palette_Load_SpriteMain();
        Palette_Load_OWBGMain();
        Palette_Load_OWBG1();
        Palette_Load_OWBG2();
        Palette_Load_OWBG3();
        Palette_Load_SpriteEnvironment_Dungeon();
        Palette_Load_HUD();

        // C: copy 8 entries from aux[0x1d0/2] to main[0x1b0/2]
        for (int i = 0; i < 8; i++)
            main_palette_buffer[0xd8 + i] = aux_palette_buffer[0xe8 + i];
    }

    public static void Dungeon_LoadPalettes()
    {
        overworld_palette_aux_or_main = 0;
        Palette_BgAndFixedColor_Black();
        Palette_Load_Sp0L();
        Palette_Load_SpriteMain();
        Palette_Load_Sp5L();
        Palette_Load_Sp6L();
        Palette_Load_Sword();
        Palette_Load_Shield();
        Palette_Load_SpriteEnvironment();
        Palette_Load_LinkArmorAndGloves();
        Palette_Load_HUD();
        Palette_Load_DungeonSet();
        Overworld.Overworld_LoadPalettesInner();
    }

    public static void Overworld_CopyPalettesToCache()
    {
        for (int i = 0; i < 256; i++) main_palette_buffer[i] = aux_palette_buffer[i];
        flag_update_cgram_in_nmi++;
    }

    public static void LoadOverworldMapPalette()
    {
        int srcOff = (overworld_screen_index & 0x40) != 0 ? 0x80 : 0;
        for (int i = 0; i < 128; i++)
            main_palette_buffer[i] = Assets.GetAssetU16(Assets.kOverworldMapPaletteData_idx, srcOff + i);
    }

    public static void Palette_LoadForFileSelect()
    {
        byte[] sram = Env.sram;
        for (int i = 0; i < 3; i++)
        {
            int sramOfs = i * 0x500;
            Palette_LoadForFileSelect_Armor(i * 0x20, sram[sramOfs + kSrmOffs_Armor], sram[sramOfs + kSrmOffs_Gloves]);
            Palette_LoadForFileSelect_Sword(i * 0x20, sram[sramOfs + kSrmOffs_Sword]);
            Palette_LoadForFileSelect_Shield(i * 0x20, sram[sramOfs + kSrmOffs_Shield]);
        }
        for (int i = 0; i < 7; i++)
        {
            ushort v1 = Assets.GetAssetU16(Assets.kPalette_MainSpr_idx, 7 + i);
            aux_palette_buffer[0xe8 + i] = main_palette_buffer[0xe8 + i] = v1;
            ushort v2 = Assets.GetAssetU16(Assets.kPalette_MainSpr_idx, 15 + 7 + i);
            aux_palette_buffer[0xf8 + i] = main_palette_buffer[0xf8 + i] = v2;
        }
    }

    private static void Palette_LoadForFileSelect_Armor(int k, byte armor, byte gloves)
    {
        for (int i = 0; i < 15; i++)
        {
            ushort val = Assets.GetAssetU16(Assets.kPalette_ArmorAndGloves_idx, armor * 15 + i);
            aux_palette_buffer[k + 0x81 + i] = main_palette_buffer[k + 0x81 + i] = val;
        }
        if (gloves != 0)
            aux_palette_buffer[k + 0x8d] = main_palette_buffer[k + 0x8d] = kGlovesColor[gloves - 1];
        LinkHair.Loaded(k + 0x81 + LinkHair.kHairColor, armor);   // port: the hair color chosen
    }

    private static void Palette_LoadForFileSelect_Sword(int k, byte sword)
    {
        int srcOff = (sword != 0 ? sword - 1 : 0) * 3;
        for (int i = 0; i < 3; i++)
        {
            ushort val = Assets.GetAssetU16(Assets.kPalette_Sword_idx, srcOff + i);
            aux_palette_buffer[k + 0x99 + i] = main_palette_buffer[k + 0x99 + i] = val;
        }
    }

    private static void Palette_LoadForFileSelect_Shield(int k, byte shield)
    {
        int srcOff = (shield != 0 ? shield - 1 : 0) * 4;
        for (int i = 0; i < 4; i++)
        {
            ushort val = Assets.GetAssetU16(Assets.kPalette_Shield_idx, srcOff + i);
            aux_palette_buffer[k + 0x9c + i] = main_palette_buffer[k + 0x9c + i] = val;
        }
    }

    // ========== Misc Functions ==========

    public static void Dungeon_PrepExitWithSpotlight()
    {
        is_nmi_thread_active = 0;
        nmi_flag_update_polyhedral = 0;
        if (player_is_indoors == 0)
        {
            Overworld.Ancilla_TerminateWaterfallSplashes();
            link_y_coord_exit = link_y_coord;
        }
        byte m = Audio.ZeldaGetEntranceMusicTrack(RoomStore.Entrance);   // port: entrance ids past 255 (mods)
        if (m != 3 || (m = (byte)(GameHost.StoryAnswer(GameHost.kStoryRain, GameHost.Story.WorldStep() < 2) ? 0 : 2)) >= 2)   // port: the C's m = step (2-3: then 0xf1 below)
        {
            if (m != 0xf2)
                m = 0xf1;
            else if (music_unk1 == 12 && !ParallelWorlds.Of123)   // (02:9A00)
                m = 7;
            music_control = m;
        }
        hud_floor_changed_timer = 0;
        Hud.Hud_FloorIndicator();
        flag_update_hud_in_nmi++;
        IrisSpotlight_close();
        submodule_index++;
    }

    public static void ResetHUDPalettes4and5()
    {
        for (int i = 0; i < 8; i++)
            main_palette_buffer[16 + i] = 0;
        palette_filter_countdown = 0;
        darkening_or_lightening_screen = 2;
        flag_update_cgram_in_nmi++;
    }

    public static void PaletteFilterHistory()
    {
        PaletteFilter_Range(0x10, 0x18);
        PaletteFilter_IncrCountdown();
    }

    public static void PaletteFilter_WishPonds()
    {
        TS_copy = 2;
        CGADSUB_copy = 0x30;
        PaletteFilter_WishPonds_Inner();
    }

    public static void PaletteFilter_Crystal()
    {
        TS_copy = 1;
        PaletteFilter_WishPonds_Inner();
    }

    public static void PaletteFilter_WishPonds_Inner()
    {
        for (int i = 0; i < 8; i++)
            main_palette_buffer[0xd0 + i] = 0;
        palette_filter_countdown = 0;
        darkening_or_lightening_screen = 2;
        flag_update_cgram_in_nmi++;
    }

    public static void PaletteFilter_RestoreSP5F()
    {
        for (int i = 7; i >= 0; i--)
            main_palette_buffer[208 + i] = aux_palette_buffer[208 + i];
        TS_copy = 0;
        CGADSUB_copy = 32;
        flag_update_cgram_in_nmi++;
    }

    public static void Attract_DecompressStoryGFX()
    {
        Decomp_spr(g_ram, 0x14000, 0x67);
        Decomp_spr(g_ram, 0x14800, 0x68);
    }

    // C: load_gfx.c:1635
    public static void Module07_16_UpdatePegs_Step1()
    {
        if ((byte)orange_blue_barrier_state != 0) Dungeon.Dungeon_UpdatePegGFXBuffer(0x80, 0x100);
        else Dungeon.Dungeon_UpdatePegGFXBuffer(0x100, 0x80);
    }
    // C: load_gfx.c:1642
    public static void Module07_16_UpdatePegs_Step2()
    {
        if ((byte)orange_blue_barrier_state != 0) Dungeon.Dungeon_UpdatePegGFXBuffer(0x100, 0x80);
        else Dungeon.Dungeon_UpdatePegGFXBuffer(0x80, 0x100);
    }
    public static void RecoverPegGFXFromMapping()
    {
        if ((byte)orange_blue_barrier_state != 0)
            Dungeon.Dungeon_UpdatePegGFXBuffer(0x180, 0x0);
        else
            Dungeon.Dungeon_UpdatePegGFXBuffer(0x0, 0x180);
    }

    public static void LinkZap_HandleMosaic()
    {
        int level = mosaic_level;
        if (mosaic_inc_or_dec == 0)
        {
            level += 0x10;
            if (level == 0xc0) mosaic_inc_or_dec = 1;
        }
        else
        {
            level -= 0x10;
            if (level == 0) mosaic_inc_or_dec = 0;
        }
        mosaic_level = (byte)level;
        MOSAIC_copy = (byte)(mosaic_level >> 1 | 3);
        BGMODE_copy = 9;
    }

    /// <summary>
    /// Initialize the kSpriteTilesets and kAuxTilesets arrays from the C source data.
    /// Call this once during game initialization.
    /// </summary>
    public static void InitializeStaticTilesetData()
    {
        // kSpriteTilesets[144][4] - hardcoded from C source
        byte[,] sprData = {
            { 0, 73,   0,  0}, {70, 73,  12, 29}, {72, 73,  19, 29}, {70, 73,  19, 14},
            {72, 73,  12, 17}, {72, 73,  12, 16}, {79, 73,  74, 80}, {14, 73,  74, 17},
            {70, 73,  18,  0}, { 0, 73,   0, 80}, { 0, 73,   0, 17}, {72, 73,  12,  0},
            { 0,  0,  55, 54}, {72, 73,  76, 17}, {93, 44,  12, 68}, { 0,  0,  78,  0},
            {15,  0,  18, 16}, { 0,  0,   0, 76}, { 0, 13,  23,  0}, {22, 13,  23, 27},
            {22, 13,  23, 20}, {21, 13,  23, 21}, {22, 13,  24, 25}, {22, 13,  23, 25},
            {22, 13,   0,  0}, {22, 13,  24, 27}, {15, 73,  74, 17}, {75, 42,  92, 21},
            {22, 73,  23, 29}, { 0,  0,   0, 21}, {22, 13,  23, 16}, {22, 73,  18,  0},
            {22, 73,  12, 17}, { 0,  0,  18, 16}, {22, 13,   0, 17}, {22, 73,  12,  0},
            {22, 13,  76, 17}, {14, 13,  74, 17}, {22, 26,  23, 27}, {79, 52,  74, 80},
            {53, 77, 101, 54}, {74, 52,  78,  0}, {14, 52,  74, 17}, {81, 52,  93, 89},
            {75, 73,  76, 17}, {45,  0,   0,  0}, {93,  0,  18, 89}, { 0,  0,   0,  0},
            { 0,  0,   0,  0}, { 0,  0,   0,  0}, { 0,  0,   0,  0}, { 0,  0,   0,  0},
            { 0,  0,   0,  0}, { 0,  0,   0,  0}, { 0,  0,   0,  0}, { 0,  0,   0,  0},
            { 0,  0,   0,  0}, { 0,  0,   0,  0}, { 0,  0,   0,  0}, { 0,  0,   0,  0},
            { 0,  0,   0,  0}, { 0,  0,   0,  0}, { 0,  0,   0,  0}, { 0,  0,   0,  0},
            {71, 73,  43, 45}, {70, 73,  28, 82}, { 0, 73,  28, 82}, {93, 73,   0, 82},
            {70, 73,  19, 82}, {75, 77,  74, 90}, {71, 73,  28, 82}, {75, 77,  57, 54},
            {31, 44,  46, 82}, {31, 44,  46, 29}, {47, 44,  46, 82}, {47, 44,  46, 49},
            {31, 30,  48, 82}, {81, 73,  19,  0}, {79, 73,  19, 80}, {79, 77,  74, 80},
            {75, 73,  76, 43}, {31, 32,  34, 83}, {85, 61,  66, 67}, {31, 30,  35, 82},
            {31, 30,  57, 58}, {31, 30,  58, 62}, {31, 30,  60, 61}, {64, 30,  39, 63},
            {85, 26,  66, 67}, {31, 30,  42, 82}, {31, 30,  56, 82}, {31, 32,  40, 82},
            {31, 32,  38, 82}, {31, 44,  37, 82}, {31, 32,  39, 82}, {31, 30,  41, 82},
            {31, 44,  59, 82}, {70, 73,  36, 82}, {33, 65,  69, 51}, {31, 44,  40, 49},
            {31, 13,  41, 82}, {31, 30,  39, 82}, {31, 32,  39, 83}, {72, 73,  19, 82},
            {14, 30,  74, 80}, {31, 32,  38, 83}, {21,  0,   0,  0}, {31,  0,  42, 82},
            { 0,  0,   0,  0}, { 0,  0,   0,  0}, { 0,  0,   0,  0}, { 0,  0,   0,  0},
            { 0,  0,   0,  0}, { 0,  0,   0,  0}, { 0,  0,   0,  0}, { 0,  0,   0,  0},
            { 0,  0,   0,  0}, { 0,  0,   0,  0}, { 0,  0,   0,  0}, { 0,  0,   0,  0},
            { 0,  0,   0,  0}, { 0,  0,   0,  0}, { 0,  0,   0,  0}, { 0,  0,   0,  0},
            { 0,  0,   0,  0}, {50,  0,   0,  8}, {93, 73,   0, 82}, {85, 73,  66, 67},
            {97, 98,  99, 80}, {97, 98,  99, 80}, {97, 98,  99, 80}, {97, 98,  99, 80},
            {97, 98,  99, 80}, {97, 98,  99, 80}, {97, 86,  87, 80}, {97, 98,  99, 80},
            {97, 98,  99, 80}, {97, 86,  87, 80}, {97, 86,  99, 80}, {97, 86,  87, 80},
            {97, 86,  51, 80}, {97, 86,  87, 80}, {97, 98,  99, 80}, {97, 98,  99, 80},
        };
        Array.Copy(sprData, kSpriteTilesets, sprData.Length);
        Array.Copy(sprData, kSpriteTilesetsC, sprData.Length);

        // kAuxTilesets[82][4] - hardcoded from C source
        byte[,] auxData = {
            {  6,   0,  31,  24}, {  8,   0,  34,  27}, {  6,   0,  31,  24}, {  7,   0,  35,  28},
            {  7,   0,  33,  24}, {  9,   0,  32,  25}, { 11,   0,  33,  26}, { 12,   0,  36,  25},
            {  8,   0,  34,  27}, { 12,   0,  37,  27}, { 12,   0,  38,  27}, { 10,   0,  39,  29},
            { 10,   0,  40,  30}, { 11,   0,  41,  22}, { 13,   0,  42,  24}, {  7,   0,  35,  28},
            {  7,   0,   4,   5}, {  7,   0,   4,   5}, {  9,   0,  32,  27}, {  9,   0,  42,  23},
            { 11,   0,  33,  28}, {  9,   0,  32,  25}, { 11,   0,  33,  26}, {  9,   0,  36,  27},
            {  8,   0,  34,  27}, {  9,   0,  37,  27}, {  9,   0,  38,  27}, { 10,   0,  39,  29},
            {  9,   0,  40,  30}, { 12,   0,  41,  22}, { 13,   0,  42,  23}, {114,   0,  43,  93},
            {  0,   0,   0,   0}, {  0,  87,  76,   0}, {  0,  86,  79,   0}, {  0,  83,  77,   0},
            {  0,  82,  73,   0}, {  0,  85,  74,   0}, {  0,  83,  84,   0}, {  0,  81,  78,   0},
            {  0,   0,   0,   0}, {  0,  80,  75,   0}, {  0,  83,  77,   0}, {  0,  85,  84,   0},
            {  0,   0,   0,   0}, {  0,   0,   0,   0}, {  0,   0,   0,   0}, {  0,  71,  72,   0},
            {  0,   0,   0,   0}, {  0,  87,  76,   0}, {  0,  86,  79,   0}, {  0,  83,  77,   0},
            {  0,  82,  73,   0}, {  0,  85,  74,   0}, {  0,  83,  84,   0}, {  0,  81,  78,   0},
            {  0,   0,   0,   0}, {  0,  80,  75,   0}, {  0,  83,   0,   0}, {  0,  53,  54,   0},
            {  0,  96,  52,   0}, {  0,  43,  44,   0}, {  0,  45,  46,   0}, {  0,  47,  48,   0},
            {  0,  55,  56,   0}, {  0,  51,  52,   0}, {  0,  49,  50,   0}, {  0,   0,   0,   0},
            {  0,   0,   0,   0}, {  0,   0,   0,   0}, {  0,   0,   0,   0}, {  0,   0,   0,   0},
            {  0,   0,   0,   0}, {  0,   0,   0,   0}, {  0,   0,   0,   0}, {  0,   0,   0,   0},
            {  0,   0,   0,   0}, {  0,   0,   0,   0}, {  0,   0,   0,   0}, {  0,   0,   0,   0},
            {114, 113, 114, 113}, { 23,  64,  65,  57},
        };
        Array.Copy(auxData, kAuxTilesets, auxData.Length);

        // another version's own tile sets (Japan 1.0: its title and file screens' main 0x23, aux 0x51, sprites 0x7D)
        OwnTilesets("kMainTilesets", kMainTilesets);
        OwnTilesets("kAuxTilesets", kAuxTilesets);
        OwnTilesets("kSpriteTilesets", kSpriteTilesets);
    }

    private static void OwnTilesets(string name, byte[,] table)
    {
        byte[] t = VersionTables.Bytes(name, null);
        if (t != null && t.Length == table.Length)
            Buffer.BlockCopy(t, 0, table, 0, t.Length);
    }

    public static void ResetStarTileGraphics()
    {
        Ram.g_ram[0x4BC] = 0; // byte_7E04BC
        Dungeon_RestoreStarTileChr();
    }

    public static void Dungeon_RestoreStarTileChr()
    {
        // Copy star tile chr data to messaging_buf for NMI upload
        int xx = 0, yy = 32;
        if (Ram.g_ram[0x4BC] != 0) { xx = 32; yy = 0; }
        Array.Copy(Ram.g_ram, 0xbdc0 + xx, Ram.g_ram, Ram.messaging_buf_offset, 32);
        Array.Copy(Ram.g_ram, 0xbdc0 + yy, Ram.g_ram, Ram.messaging_buf_offset + 32, 32);
        Ram.nmi_subroutine_index = 0x18;
    }

    public static void LoadTransAuxGFX_sprite()
    {
        Gfx_LoadSpritesInner(0x7800);
    }

    // ========== New Ported Functions ==========

    /// <summary>
    /// Build HDMA window table for water reflections.
    /// C: AdjustWaterHDMAWindow (80f649)
    /// </summary>
    public static void AdjustWaterHDMAWindow()
    {
        ushort r10 = (ushort)(water_hdma_var1 - BG2VOFS_copy2);
        spotlight_y_lower = (ushort)(r10 - water_hdma_var2);
        spotlight_y_upper = (ushort)(r10 + water_hdma_var2);
        AdjustWaterHDMAWindow_X(r10);
    }

    /// <summary>
    /// Helper for water HDMA window calculation.
    /// C: AdjustWaterHDMAWindow_X (80f660)
    /// </summary>
    public static void AdjustWaterHDMAWindow_X(ushort r10)
    {
        spotlight_var3 = (ushort)(water_hdma_var0 - BG2HOFS_copy2);
        ushort r12 = water_hdma_var3 != 0 ? (ushort)(water_hdma_var3 - 1) : (ushort)0;
        ushort r2 = (ushort)(spotlight_var3 + r12);
        ushort r0 = (ushort)(spotlight_var3 - r12);

        r0 = (ushort)(r0 < 255 ? r0 : 255);
        r2 = (ushort)(r2 < 255 ? r2 : 255);
        r12 = (ushort)(r0 | (r2 << 8));

        ushort r6 = (ushort)(r10 * 2);
        if (r6 < 0xe0)
            r6 = 0xe0;
        ushort r4 = (ushort)(2 * r10 - r6);
        ushort a;

        do
        {
            if (!sign16(r4))
            {
                if (!sign16(spotlight_y_lower) && r4 < spotlight_y_lower)
                    a = 0xff;
                else
                    a = r12;
                if (r4 < 240)
                    hdma_table_dynamic[r4] = (ushort)(a != 0xffff ? a : 0xff);
            }
            if (r6 >= spotlight_y_upper)
            {
                a = 0xff;
            }
            else
            {
                if (r6 >= 225 && word_7E0678 != 0)
                    word_7E0678--;
                a = r12;
            }
            if (r6 < 240)
                hdma_table_dynamic[r6] = (ushort)(a != 0xffff ? a : 0xff);
            r6--;
        } while (r10 != r4++);
    }

    /// <summary>
    /// Flood dam rising water HDMA effect.
    /// C: FloodDam_PrepFloodHDMA (80f734)
    /// </summary>
    public static void FloodDam_PrepFloodHDMA()
    {
        spotlight_y_lower = (ushort)(water_hdma_var1 - BG2VOFS_copy2);
        spotlight_var3 = (ushort)(water_hdma_var0 - BG2HOFS_copy2);
        ushort r14 = (ushort)(water_hdma_var3 ^ 1);
        ushort r12 = (ushort)(((spotlight_var3 + r14) << 8) | (byte)(spotlight_var3 - r14));

        int r4 = 0;
        do
        {
            hdma_table_dynamic[r4] = 0xff00;
        } while (++r4 != spotlight_y_upper);

        r12 = (ushort)(r14 - 7 + 8);
        r12 = (ushort)(((spotlight_var3 + r12) << 8) | (byte)(spotlight_var3 - r12));
        ushort r10 = (ushort)((spotlight_y_upper + water_hdma_var2) ^ 1);

        do
        {
            if (r4 >= r10)
            {
                hdma_table_dynamic[r4] = 0xff;
            }
            else
            {
                ushort a = (ushort)r4;
                do
                {
                    a = (ushort)(a * 2);
                } while (a >= 480);
                hdma_table_dynamic[a >> 1] = (ushort)(r12 == 0xffff ? 0xff : r12);
            }
        } while (++r4 < 225);
    }

    /// <summary>
    /// Agahnim warp shadow palette filtering.
    /// C: AgahnimWarpShadowFilter (80ecca)
    /// </summary>
    public static void AgahnimWarpShadowFilter(int k)
    {
        palette_filter_countdown = Get_agahnim_pal_setting(k);
        darkening_or_lightening_screen = Get_agahnim_pal_setting(k + 3);
        int t = kPaletteFilter_Agahnim_Tab[k] >> 1;
        for (int i = 0; i < 2; i++)
        {
            PaletteFilter_Range(t, t + 8);
            if (++palette_filter_countdown == 0x1f)
            {
                palette_filter_countdown = 0;
                darkening_or_lightening_screen ^= 2;
                break;
            }
        }
        Set_agahnim_pal_setting(k, palette_filter_countdown);
        Set_agahnim_pal_setting(k + 3, darkening_or_lightening_screen);
        flag_update_cgram_in_nmi++;
    }

    /// <summary>
    /// Kholdstare ice shell palette animation.
    /// C: KholdstareShell_PaletteFiltering (80ec79)
    /// </summary>
    public static void KholdstareShell_PaletteFiltering()
    {
        int t = GameHost.Enemies.KholdstareShellRow >= 0 ? GameHost.Enemies.KholdstareShellRow * 16   // port: a mod's shell row
              : (enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0 ? 0x50 : 0x40;
        if (subsubmodule_index == 0)
        {
            for (int i = 0; i < 8; i++)
                main_palette_buffer[t + i] = aux_palette_buffer[t + i];
            palette_filter_countdown = 0;
            darkening_or_lightening_screen = 0;
            flag_update_cgram_in_nmi++;
            subsubmodule_index = 1;
            return;
        }
        for (int i = 0; i != 2; i++)
        {
            PaletteFilter_Range(t, t + 8);
            PaletteFilter_IncrCountdown();
            if (palette_filter_countdown == 0)
            {
                TS_copy = 0;
                break;
            }
        }
    }

    /// <summary>
    /// Trinexx red flash - increment red channel of shell palette.
    /// C: Trinexx_FlashShellPalette_Red (80f183)
    /// </summary>
    public static void PaletteFilter_RestoreBGSubstractiveStrict()
    {  // 80f135
        if (darkening_or_lightening_screen == 255)
            return;
        PaletteFilter_RestoreSubtractive(0x40, 0x100);
        if (++palette_filter_countdown == 0x20)
        {
            darkening_or_lightening_screen = 255;
            TS_copy = 0;  // WORD(TS_copy) = 0
            TMW_copy = 0;
        }
        flag_update_cgram_in_nmi++;
    }

    public static void PaletteFilter_RestoreBGAdditiveStrict()
    {  // 80f169
        PaletteFilter_RestoreAdditive(0x40, 0x100);
        palette_filter_countdown++;
        flag_update_cgram_in_nmi++;
    }

    public static void Trinexx_FlashShellPalette_Red()
    {
        if (byte_7E04BE == 0)
        {
            for (int i = 0; i < 7; i++)
            {
                ushort v = main_palette_buffer[GameHost.Enemies.TrinexxShellRow * 16 + 1 + i];
                main_palette_buffer[GameHost.Enemies.TrinexxShellRow * 16 + 1 + i] = (ushort)((v & 0xffe0) | ((v & 0x1f) + ((v & 0x1f) != 0x1f ? 1 : 0)));
            }
            flag_update_cgram_in_nmi++;
            if (++byte_7E04C0 >= 12)
            {
                byte_7E04C0 = byte_7E04BE = 0;
                return;
            }
            byte_7E04BE = 3;
        }
        byte_7E04BE--;
    }

    /// <summary>
    /// Trinexx red unflash - decrement red channel back toward aux values.
    /// C: Trinexx_UnflashShellPalette_Red (80f1cf)
    /// </summary>
    public static void Trinexx_UnflashShellPalette_Red()
    {
        if (byte_7E04BE == 0)
        {
            for (int i = 0; i < 7; i++)
            {
                ushort u = aux_palette_buffer[GameHost.Enemies.TrinexxShellRow * 16 + 1 + i];
                ushort v = main_palette_buffer[GameHost.Enemies.TrinexxShellRow * 16 + 1 + i];
                main_palette_buffer[GameHost.Enemies.TrinexxShellRow * 16 + 1 + i] = (ushort)((v & 0xffe0) | ((v & 0x1f) - ((v & 0x1f) != (u & 0x1f) ? 1 : 0)));
            }
            flag_update_cgram_in_nmi++;
            if (++byte_7E04C0 >= 12)
            {
                byte_7E04C0 = byte_7E04BE = 0;
                return;
            }
            byte_7E04BE = 3;
        }
        byte_7E04BE--;
    }

    /// <summary>
    /// Trinexx blue flash - increment blue channel of shell palette.
    /// C: Trinexx_FlashShellPalette_Blue (80f207)
    /// </summary>
    public static void Trinexx_FlashShellPalette_Blue()
    {
        if (byte_7E04BF == 0)
        {
            for (int i = 0; i < 7; i++)
            {
                ushort v = main_palette_buffer[GameHost.Enemies.TrinexxShellRow * 16 + 1 + i];
                int blue = v & 0x7c00;
                int inc = (blue != 0x7c00) ? 0x400 : 0;
                main_palette_buffer[GameHost.Enemies.TrinexxShellRow * 16 + 1 + i] = (ushort)((v & ~0x7c00) | (blue + inc));
            }
            flag_update_cgram_in_nmi++;
            if (++byte_7E04C1 >= 12)
            {
                byte_7E04C1 = byte_7E04BF = 0;
                return;
            }
            byte_7E04BF = 3;
        }
        byte_7E04BF--;
    }

    /// <summary>
    /// Trinexx blue unflash - decrement blue channel back toward aux values.
    /// C: Trinexx_UnflashShellPalette_Blue (80f253)
    /// </summary>
    public static void Trinexx_UnflashShellPalette_Blue()
    {
        if (byte_7E04BF == 0)
        {
            for (int i = 0; i < 7; i++)
            {
                ushort u = aux_palette_buffer[GameHost.Enemies.TrinexxShellRow * 16 + 1 + i];
                ushort v = main_palette_buffer[GameHost.Enemies.TrinexxShellRow * 16 + 1 + i];
                int blueV = v & 0x7c00;
                int blueU = u & 0x7c00;
                int dec = (blueV != blueU) ? 0x400 : 0;
                main_palette_buffer[GameHost.Enemies.TrinexxShellRow * 16 + 1 + i] = (ushort)((v & ~0x7c00) | (blueV - dec));
            }
            flag_update_cgram_in_nmi++;
            if (++byte_7E04C1 >= 12)
            {
                byte_7E04C1 = byte_7E04BF = 0;
                return;
            }
            byte_7E04BF = 3;
        }
        byte_7E04BF--;
    }

    /// <summary>
    /// Load item graphics into WRAM 4BPP buffer for ending/file select.
    /// C: LoadItemGFXIntoWRAM4BPPBuffer (80d231)
    /// </summary>
    public static void LoadItemGFXIntoWRAM4BPPBuffer()
    {
        int dst = 0x9000 + 0x480;
        dst = LoadItemAnimationGfxOne(dst, 7, 0, false);   // rod
        dst = LoadItemAnimationGfxOne(dst, 7, 1, false);   // hammer
        dst = LoadItemAnimationGfxOne(dst, 3, 2, false);   // bow

        Decomp_spr(g_ram, 0x14000, 95);
        dst = LoadItemAnimationGfxOne(dst, 4, 3, true);    // shovel
        dst = LoadItemAnimationGfxOne(dst, 3, 4, true);    // sleeping zzz
        dst = LoadItemAnimationGfxOne(dst, 1, 5, true);    // misc #2
        dst = LoadItemAnimationGfxOne(dst, 4, 6, false);   // hookshot

        Decomp_spr(g_ram, 0x14000, 96);
        dst = LoadItemAnimationGfxOne(dst, 14, 7, true);   // bugnet
        dst = LoadItemAnimationGfxOne(dst, 7, 8, true);    // cane

        Decomp_spr(g_ram, 0x14000, 95);
        dst = LoadItemAnimationGfxOne(dst, 2, 9, true);    // book of mudora
        Decomp_spr(g_ram, 0x14000, 84);

        // Expand the decompressed tile data
        dst = 0xa480;
        Expand3To4High(dst, 0x14000, 0, 8);
        Expand3To4High(dst + 8 * 0x20, 0x14180, 0, 8);

        // rupees
        Decomp_spr(g_ram, 0x14000, 96);
        dst = 0xb280;
        Expand3To4High(dst, 0x14000, 0, 3);
        Expand3To4High(dst + 3 * 0x20, 0x14180, 0, 3);

        LoadItemGFX_Auxiliary();
    }

    private static readonly byte[] kIntro_LoadGfx_Tab = { 0, 11, 8, 38, 42, 45, 34, 3, 33, 46 };

    /// <summary>
    /// Load a single item animation graphic entry.
    /// C: LoadItemAnimationGfxOne
    /// Returns updated dst offset.
    /// </summary>
    private static int LoadItemAnimationGfxOne(int dstOfs, int num, int r12, bool from_temp)
    {
        byte[] srcBuf;
        int srcBase;
        if (from_temp)
        {
            srcBuf = g_ram;
            srcBase = 0x14000;
        }
        else
        {
            MemBlk blk = GetCompSpritePtr(0);
            srcBuf = blk.ptr;
            srcBase = blk.offset;
        }
        int srcOfs = srcBase + kIntro_LoadGfx_Tab[r12] * 24;
        Expand3To4High(dstOfs, srcBuf, srcOfs, srcBase, num);
        Expand3To4High(dstOfs + 0x20 * num, srcBuf, srcOfs + 0x180, srcBase, num);
        return dstOfs + 0x40 * num;
    }

    /// <summary>
    /// Load auxiliary item GFX (tiles, items).
    /// C: LoadItemGFX_Auxiliary (80d3c6)
    /// </summary>
    public static void LoadItemGFX_Auxiliary()
    {
        Decomp_bg(g_ram, 0x14000, 0xf);
        Do3To4Low16Bit(0x9000 + 0x2340, 0x14000, 16);

        Decomp_spr(g_ram, 0x14000, 0x58);
        Do3To4Low16Bit(0x9000 + 0x2540, 0x14000, 32);

        Decomp_bg(g_ram, 0x14000, 0x5);
        Do3To4Low16Bit(0x9000 + 0x2dc0, 0x14480, 2);
    }

    /// <summary>
    /// Copy palette data to both aux and main palette buffers.
    /// C: LoadGearPalette (8ed741)
    /// </summary>
    public static void LoadGearPalette(int dst, ushort[] src, int srcOffset, int n)
    {
        int dstIdx = dst >> 1;
        for (int i = 0; i < n; i++)
        {
            aux_palette_buffer[dstIdx + i] = src[srcOffset + i];
            main_palette_buffer[dstIdx + i] = src[srcOffset + i];
        }
    }

    /// <summary>
    /// Set custom mosaic level.
    /// C: Player_SetCustomMosaicLevel (81fef0)
    /// </summary>
    public static void Player_SetCustomMosaicLevel(byte a)
    {
        mosaic_inc_or_dec = 0;
        mosaic_level = a;
        MOSAIC_copy = (byte)(mosaic_level >> 1 | 3);
        BGMODE_copy = 9;
    }

    public static void PaletteFilter_SP5F()
    {
        for (int i = 0; i != 2; i++)
        {
            LoadGfx.PaletteFilter_Range(208, 216);
            LoadGfx.PaletteFilter_IncrCountdown();
            if (palette_filter_countdown == 0) break;
        }
    }

    public static void PaletteFilter_RestoreAdditive(int from, int to)
    {
        from >>= 1; to >>= 1;
        do
        {
            ushort c = main_palette_buffer[from], cx = c;
            ushort d = aux_palette_buffer[from];
            if ((c & 0x1f) != (d & 0x1f)) cx += 1;
            if ((c & 0x3e0) != (d & 0x3e0)) cx += 0x20;
            if ((c & 0x7c00) != (d & 0x7c00)) cx += 0x400;
            main_palette_buffer[from] = cx;
        } while (++from != to);
    }

    public static void PaletteFilter_RestoreSubtractive(int from, int to)
    {
        from >>= 1; to >>= 1;
        do
        {
            ushort c = main_palette_buffer[from], cx = c;
            ushort d = aux_palette_buffer[from];
            if ((c & 0x1f) != (d & 0x1f)) cx -= 1;
            if ((c & 0x3e0) != (d & 0x3e0)) cx -= 0x20;
            if ((c & 0x7c00) != (d & 0x7c00)) cx -= 0x400;
            main_palette_buffer[from] = cx;
        } while (++from != to);
    }
}
