using System;
using static Triforge.ZeldaGame.Ram;
// Note: Do NOT use 'using static ZeldaRtl' to avoid g_ram ambiguity
using static Triforge.ZeldaGame.TypeHelpers;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port of sprite.c - Sprite system managing 16 sprite slots (indices 0-15).
/// </summary>
public static partial class Sprite
{
    // --- Structs ---

    public struct PrepOamCoordsRet
    {
        public ushort x, y;
        public byte r4;
        public byte flags;
    }

    public struct SpriteHitBox
    {
        public byte r0_xlo, r8_xhi;
        public byte r1_ylo, r9_yhi;
        public byte r2, r3;
        public byte r4_spr_xlo, r10_spr_xhi;
        public byte r5_spr_ylo, r11_spr_yhi;
        public byte r6_spr_xsize, r7_spr_ysize;
        public Own? own;   // port: a mod's body for the sprite, of any size (the bytes hold 127 at most)
        public readonly record struct Own(int X, int Y, int Width, int Height);
    }

    public struct SpriteSpawnInfo
    {
        public ushort r0_x, r2_y;
        public byte r4_z;
        public ushort r5_overlord_x, r7_overlord_y;
    }

    public struct DrawMultipleData
    {
        public sbyte x, y;
        public ushort char_flags;
        public byte ext;

        public DrawMultipleData(sbyte x, sbyte y, ushort char_flags, byte ext)
        {
            this.x = x; this.y = y; this.char_flags = char_flags; this.ext = ext;
        }
    }

    public const int kCheckDamageFromPlayer_Carry = 1;
    public const int kCheckDamageFromPlayer_Ne = 2;

    // kPlayerState constants
    public const byte kPlayerState_Ground = 0;
    public const byte kPlayerState_RecoilWall = 2;

    // --- Static Lookup Tables ---

    private static readonly ushort[] kOamGetBufferPos_Tab0 = { 0x171, 0x201, 0x31, 0xc1, 0x141, 0x1d1 };
    private static readonly ushort[] kOamGetBufferPos_Tab1 = {
        0x30, 0x50, 0x80, 0xb0, 0xe0, 0x110, 0x140, 0x170, 0x1d0, 0x1d4, 0x1dc, 0x1e0, 0x1e4, 0x1ec, 0x1f0, 0x1f8,
        0, 4, 8, 0xc, 0x10, 0x14, 0x18, 0x1c, 0x30, 0x38, 0x50, 0x68, 0x80, 0x98, 0xb0, 0xc8,
        0x120, 0x124, 0x128, 0x12c, 0x130, 0x134, 0x138, 0x13c, 0x140, 0x150, 0x160, 0x170, 0x180, 0x190, 0x1a0, 0x1b8,
    };
    private static readonly byte[] kSprite2_ReturnIfRecoiling_Masks = { 3, 1, 0, 0, 0xc, 3 };
    private static readonly sbyte[] kSpriteHitbox_XLo = {
        2, 3, 0, -3, -6, 0, 2, -8, 0, -4, -8, 0, -8, -16, 2, 2,
        2, 2, 2, -8, 2, 2, -16, -8, -12, 4, -4, -12, 5, -32, -2, 4,
    };
    private static readonly sbyte[] kSpriteHitbox_XHi = {
        0, 0, 0, -1, -1, 0, 0, -1, 0, -1, -1, 0, -1, -1, 0, 0,
        0, 0, 0, -1, 0, 0, -1, -1, -1, 0, -1, -1, 0, -1, -1, 0,
    };
    private static readonly byte[] kSpriteHitbox_XSize = {
        12, 1, 16, 20, 20, 8, 4, 32, 48, 24, 32, 32, 32, 48, 12, 12,
        60, 124, 12, 32, 4, 12, 48, 32, 40, 8, 24, 24, 5, 80, 4, 8,
    };
    private static readonly sbyte[] kSpriteHitbox_YLo = {
        0, 3, 4, -4, -8, 2, 0, -16, 12, -4, -8, 0, -10, -16, 2, 2,
        2, 2, -3, -12, 2, 10, 0, -12, 16, 4, -4, -12, 3, -16, -8, 10,
    };
    private static readonly sbyte[] kSpriteHitbox_YHi = {
        0, 0, 0, -1, -1, 0, 0, -1, 0, -1, -1, 0, -1, -1, 0, 0,
        0, 0, -1, -1, 0, 0, 0, -1, 0, 0, -1, -1, 0, -1, -1, 0,
    };
    private static readonly byte[] kSpriteHitbox_YSize = {
        14, 1, 16, 21, 24, 4, 8, 40, 20, 24, 40, 29, 36, 48, 60, 124,
        12, 12, 17, 28, 4, 2, 28, 20, 10, 4, 24, 16, 5, 48, 8, 12,
    };
    private static readonly byte[] kSpriteDamage_Tab2 = { 6, 4, 0, 0 };
    private static readonly byte[] kSpriteDamage_Tab3 = { 4, 6, 0, 2 };
    private static readonly byte[] kSprite_Func21_Sfx = { 0x1f, 0x1f, 0x1e, 0x1e, 0x1e, 0x1f, 0x1f, 0x1f, 0x1f };
    private static readonly sbyte[] kSparkleGarnish_XY = { -4, 12, 3, 8 };
    private static readonly byte[] kSpriteStunned_Main_Func1_Masks = { 0x7f, 0xf, 3, 1, 0, 0, 0 };
    private static readonly byte[] kSprite_Func7_Tab = { 8, 4, 2, 1 };
    internal static readonly sbyte[] kSprite_Func5_X = {
        8, 8, 2, 14, 8, 8, -2, 10, 8, 8, 1, 14, 4, 4, 4, 4,
        4, 4, -2, 10, 8, 8, -25, 40, 8, 8, 2, 14, 8, 8, -8, 23,
        8, 8, -20, 36, 8, 8, -1, 16, 8, 8, -1, 16, 8, 8, -8, 24,
        8, 8, -8, 24, 8, 3,
    };
    internal static readonly sbyte[] kSprite_Func5_Y = {
        6, 20, 13, 13, 0, 8, 4, 4, 1, 14, 8, 8, 4, 4, 4, 4,
        -2, 10, 4, 4, -25, 40, 8, 8, 3, 16, 10, 10, -8, 25, 8, 8,
        -20, 36, 8, 8, -1, 16, 8, 8, 14, 3, 8, 8, -8, 24, 8, 8,
        -8, 32, 8, 8, 12, 4,
    };
    internal static readonly byte[] kSprite_SimplifiedTileAttr = {
        0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 3, 0, 0, 0, 0, 0,
        1, 1, 1, 1, 0, 0, 0, 0, 1, 1, 1, 1, 0, 3, 3, 3,
        0, 0, 0, 0, 0, 0, 1, 1, 4, 4, 4, 4, 4, 4, 4, 4,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 0, 0, 1, 1, 1, 1,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 4, 4, 4, 4,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
    };
    internal static readonly sbyte[] kSprite_Func5_Tab3 = {
        0, 1, 2, 3, 2, 0, 0, 0, 0, 1, 0, 1, 0, 0, 0, 0,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 0, 1, 1, 1,
        1, 1, 1, 0, 0, 0, 1, 2, -1, -1, -1, -1, -1, -1, -1, -1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 0, 0, 1, 1, 1, 1,
        0, 1, 1, 1, 1, 1, 0, 1, 0, 1, 0, 0, -1, -1, -1, -1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        0, 0, 0, 0, 0, 1, 0, 2, 0, 0, 0, 0, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
    };
    // The C table has 32 entries; Ancilla_CheckTileCollision_targeted calls Entity_CheckSlopedTileCollision with the
    // stale sprite_tiletype of the last sprite, so the C reads up to index 255 * 8 + 7 past it. Entries 32+ are the bytes
    // that follow the table in the reference build (zelda3ref.dll .rdata, no relocations there).
    private static readonly sbyte[] kSlopedTile = {
        7, 6, 5, 4, 3, 2, 1, 0, 0, 1, 2, 3, 4, 5, 6, 7,
        0, 1, 2, 3, 4, 5, 6, 7, 7, 6, 5, 4, 3, 2, 1, 0,
        15, 15, 24, 15, 15, 19, 15, 15, 6, 6, 6, 12, 6, 6, 6, 15,
        1, 2, 3, 4, 2, 3, 4, 5, 1, 1, 2, 3, -46, -13, 0, 0,
        0, 1, 32, -1, -4, -5, 0, 0, 0, 2, 64, 4, 0, 0, 0, 0,
        0, 4, 64, 2, 3, 0, 0, 0, 0, 8, 64, 4, 0, 0, 0, 0,
        0, 16, 64, 8, 0, 0, 0, 0, 0, 16, 64, 8, 0, 0, 0, 0,
        0, 4, 64, 16, 0, 0, 0, 0, 0, -1, 64, -1, -4, -5, 0, 0,
        0, 4, 64, -1, -4, -5, 32, 0, 0, 100, 24, 100, 0, 0, 0, 0,
        0, -7, -6, -1, 100, 0, 0, 0, 0, 8, 64, -3, 4, 16, 0, 0,
        0, 8, 64, -2, 4, 0, 0, 0, 0, 16, 64, -3, 0, 0, 0, 0,
        0, -2, 64, 16, 0, 0, 0, 0, 0, 32, 64, -1, 0, 0, 0, -6,
        1, 2, 1, -126, -127, -124, -124, -124, 2, 15, 2, 1, 32, 3, 4, -124,
        1, 5, 4, 1, -128, 4, -94, -125, 4, 2, -126, 98, -126, -128, -128, -123,
        1, -91, 3, 4, 4, -125, 2, 1, -126, -94, -94, -93, -86, -93, -92, -126,
        -126, -125, -126, -128, -126, -126, -91, -128, -92, -126, -127, -126, -126, -126, -127, 6,
        8, 8, 8, 8, 6, 8, 8, 8, 6, 7, 7, 2, 2, 34, 1, 1,
        32, -126, 7, -123, 15, 33, 5, -125, 2, 1, 1, 1, 1, 7, 7, 7,
        7, 0, -123, -125, 3, -92, 0, 0, 0, 0, 9, 4, -96, 0, 1, 0,
        0, 3, -117, -122, -62, -126, -127, 4, -126, 33, 6, 3, 1, 3, 3, 3,
        0, 0, 4, 5, 5, 3, 1, 2, 0, 0, 0, 2, 7, 0, 1, 1,
        -121, 6, 0, -125, 2, 34, 34, 34, 34, 4, 3, 5, 1, 1, 4, 1,
        2, 8, 8, -128, 33, 3, 3, 3, 2, 2, 8, -113, -95, -127, -128, -128,
        -128, -128, -95, -128, -127, -127, -122, -127, -126, -126, -128, -128, -125, 6, 0, 0,
        5, 4, 6, 5, 2, 0, 0, 5, 4, 4, 7, 11, 12, 12, 6, 6,
        3, -92, 4, -126, -127, -125, 16, 16, -127, -126, -126, -126, -125, -125, -125, -127,
        -126, -125, -125, -127, -126, -127, -126, -96, -95, -93, -95, -95, -95, -125, -123, -125,
        -125, -125, -125, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        12, 6, -1, 3, 3, 3, 3, 3, 2, 12, 4, -1, 0, 3, 12, 2,
        0, 20, 4, 4, 0, -1, 0, 2, 3, 8, 0, 0, 0, 0, 0, 0,
        8, 3, 8, 2, 2, 0, 3, -1, 0, 3, 3, 3, 3, 3, 3, 3,
        3, 0, 3, 0, 3, 3, 3, 0, 3, 0, 0, 0, 0, 3, 2, -1,
        2, 6, 4, 8, 6, 8, 6, 4, 8, 8, 8, 4, 4, 2, 2, 2,
        -1, 8, -1, 48, 16, 8, 8, -1, 2, 0, 0, -1, -1, -1, -1, -1,
        -1, -1, -1, -1, 4, 4, -1, -1, -1, -1, 16, 3, 0, 2, 4, 1,
        -1, 4, -1, 0, 0, 0, 0, -1, 0, 0, 96, -1, 24, -1, -1, -1,
        3, 4, -1, 16, 8, 8, 0, -1, 32, 32, 32, 32, 32, 8, 8, 4,
        8, 64, 48, -1, 2, -1, -1, -1, -1, 16, 4, 2, 4, 4, 8, 8,
        8, 16, 64, 64, 8, 4, 8, 4, 4, 8, 12, 16, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, -128, 48, -1,
        -1, -1, -1, 8, 0, 0, 0, 32, 0, 8, 5, 40, 40, 40, 90, 16,
        24, 64, 0, 4, 0, 0, -1, -1, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        25, 11, 27, 75, 65, 65, 65, 77, 29, 1, 29, 25, -115, 27, 9, -99,
        61, 1, 9, 17, 64, 1, 77, 25, 7, 29, 89, -128, 77, 64, 1, 73,
        27, 65, 3, 19, 21, 65, 24, 27, 65, 71, 15, 73, 75, 77, 65, 71,
        73, 77, 73, 64, 77, 71, 73, 65, 116, 71, 91, 88, 81, 73, 29, 93,
        3, 25, 27, 23, 25, 23, 25, 27, 23, 23, 23, 27, 13, 9, 25, 25,
        73, 93, 91, 73, 13, 3, 19, 65, 27, 91, 93, 67, 67, 77, 77, 77,
        77, 77, 73, 1, 0, 65, 77, 77, 77, 77, 29, 9, -60, 13, 13, 9,
        3, 3, 75, 71, 71, 73, 73, 65, 71, 54, -117, 73, 29, 73, 67, 67,
        67, 11, 65, 13, 7, 11, 29, 67, 13, 67, 13, 29, 77, 77, 27, 27,
        10, 11, 0, 5, 13, 1, 1, 1, 1, 11, 5, 1, 1, 1, 7, 23,
        25, 13, 13, -128, 77, 25, 23, 25, 11, 9, 13, 74, 18, 73, -61, -61,
        -61, -61, 118, 64, 89, 65, 88, 79, 115, 91, 68, 65, 81, 10, 11, 11,
        75, 0, 64, 91, 13, 0, 0, 13, 75, 11, 89, 65, 11, 13, 1, 13,
        13, 0, 80, 76, 68, 81, 1, 1, -14, -8, -12, -14, -44, -44, -44, -8,
        -8, -12, -12, -40, -8, -40, -33, -56, 105, -63, -46, -46, -36, -57, -63, -57,
        -57, -57, -63, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 67, 67, 67, 67, 67, 0, 0, 0, 0, 28, 0, 0, 2,
        1, 3, 0, 0, 3, -64, 7, 0, 0, 0, 7, 69, 67, 0, 64, 13,
        0, 0, 0, 0, 0, 0, 0, 0, 7, 7, 7, 7, 7, 7, 13, 7,
        7, 7, 7, 3, 7, 7, 7, 64, 3, 7, 13, 0, 7, 7, 0, 0,
        9, 18, 18, 18, 18, 18, 18, 18, 18, 18, 18, 18, 0, 0, 0, 0,
        -128, 18, 9, 9, 0, 64, 0, 12, 0, 0, 0, 64, 64, 16, 16, 46,
        46, 64, 30, 83, 0, 10, 0, 0, 0, 0, 18, 18, 64, 0, 0, 64,
        25, 0, 0, 10, 13, 10, 10, -128, 10, 65, 0, 64, 0, 73, 0, 0,
        -64, 0, 64, 0, 0, 64, 0, 0, 9, -128, -64, 0, 64, 0, 0, -128,
        0, 0, 24, 90, 0, -44, -44, -44, -44, 0, 64, 0, -128, -128, 64, 64,
        64, 0, 9, 29, 0, 0, 0, 0, 0, 0, 0, 0, 0, 10, 27, 27,
        27, 27, 65, 0, 3, 7, 7, 3, 10, 0, 1, 10, 10, 9, 0, 0,
        0, 0, 9, 0, 0, 64, 64, 0, 0, 0, 0, -119, -128, -128, 0, 28,
        0, 64, 0, 0, 28, 7, 3, 3, 68, 68, 68, 68, 68, 68, 68, 68,
        68, 68, 68, 67, 68, 67, 64, -64, -64, -57, -61, -61, -64, 27, 8, 27,
        27, 27, 3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 10, 0, 1, 48, 0, 0, 32,
        16, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 8, 32, 0, 4, 0,
        0, 0, 0, 0, 0, 0, 1, 4, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 104,
        96, 97, 97, 97, 97, 97, 97, 97, 97, 97, 97, 97, 0, 0, 0, 0,
        0, 0, 2, 2, 2, 0, 0, 112, 0, 0, 0, -112, -112, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 96, 96, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, -128, 0, 0, 2, 0, 0, 112, 0, 0,
        0, 0, 0, 0, 0, 0, -80, 0, -62, 0, 32, 0, 2, 0, 0, 0,
        0, 0, 2, 0, -80, 0, 0, 0, 0, 0, 0, 0, -96, -96, 0, 0,
        0, 4, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, -62, 0, 0,
        0, 0, 0, 0, 4, 0, 0, 0, 0, 0, 0, 2, 2, 2, 2, 0,
        0, 0, 0, 0, 0, 0, 10, 10, 16, 16, 16, 16, 0, 0, 0, 16,
        16, 16, 16, 0, 16, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        -125, -106, -124, -128, -128, -128, -128, -128, 2, 0, 2, -128, -96, -125, -105, -128,
        -128, -108, -111, 7, 0, -128, 0, -128, -110, -106, -128, -96, 0, 0, 0, -128,
        4, -128, -126, 6, 6, 0, 0, -128, -128, -128, -128, -128, -128, -128, -128, -128,
        -128, -128, -128, -128, -128, -128, -128, -128, -128, -128, -128, 0, 0, -128, -128, -112,
        -128, -111, -111, -111, -105, -111, -107, -107, -109, -105, 20, -111, -110, -127, -126, -126,
        -128, -123, -128, -128, -128, 4, 4, -128, -111, -128, -128, -128, -128, -128, -128, -128,
        -128, 0, -128, -128, -126, -118, -128, -128, -128, -128, -110, -111, -128, -126, -127, -127,
        -128, -127, -128, -128, -128, -128, -128, -128, -128, -128, -128, -128, -105, -128, -128, -128,
        -128, -62, -128, 21, 21, 23, 6, 0, -128, 0, -64, 19, 64, 0, 2, 6,
        16, 20, 0, 0, 64, 0, 0, 0, 0, 19, 70, 17, -128, -128, 0, 0,
        0, 16, 0, 0, 0, 22, 22, 22, -127, -121, -126, 0, -128, -128, 0, 0,
        0, 0, -128, -128, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, -128, 0, 0, 0, 23, 0, 18, 0, 0, 0, 0, 0, 16,
        23, 0, 64, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 64, 0, 0, 0, 0, 0, 0, 0, 0, -128, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 68, 32, 32, 32, 32, 32, 0, -127, 0, 0, 72, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 4, 0, 0, 0, 0, 72, 36, -128, 0, 0,
        0, 32, 0, 0, 0, -128, 0, 0, 0, 0, 0, 0, 0, 0, 0, -128,
        -128, 0, 0, 0, 0, 0, 0, -128, 0, -128, 0, 2, 0, 0, 0, 4,
        -128, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        -124, 0, -127, 5, 1, 64, 8, -96, 0, 0, 0, 0, 0, -124, -124, -124,
        -124, 8, -128, -128, -128, 0, -128, -128, -128, -128, 0, 8, -128, 0, 0, 0,
        64, 0, 0, 0, 0, 0, 0, 0, 0, 2, 1, 0, 0, 4, 0, 0,
        0, 0, -128, 4, 4, 0, 0, 72, 0, 0, 4, 0, 1, 1, 0, 0,
        -128, 0, 0, 0, 64, 8, 8, 8, 8, 0, 0, 0, -128, -128, 0, 0,
        0, 4, 1, 5, 0, 0, 0, 0, 0, 0, 0, 4, 2, 0, -128, -128,
        -128, -128, -126, -128, 0, 0, -128, 0, 0, -128, -128, 0, 0, 1, 1, 64,
        0, 0, 4, 0, 0, 0, 0, 0, 0, 0, 4, 5, 5, 5, -128, -128,
        0, 0, 0, 0, 0, 0, 0, 0, 2, 2, 2, 2, 2, 2, 2, 2,
        2, 2, 2, 2, 2, 2, 2, 2, 2, 0, -126, -126, 8, -128, 32, -128,
        -128, -128, 32, 0, 0, 0, 0, 0, 2, 1, 1, 4, 4, 4, 0, 0,
        0, 8, 4, 2, 8, 8, 8, 16, 8, 4, 32, 16, 8, 32, 24, 16,
        24, 16, 8, 64, 48, 24, 0, 0, -1, 0, 0, 0, -8, 16, 8, 8,
        0, 0, -1, 0, 0, 0, -8, 8, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 2, 0, 0, -8, 0, 2, 0, 2, 2, 1, 1, 0, 0, 0, 0,
    };
    private static readonly byte[] kSprite_Func1_Tab = { 15, 15, 24, 15, 15, 19, 15, 15 };
    private static readonly byte[] kSprite_Func1_Tab2 = { 6, 6, 6, 12, 6, 6, 6, 15 };
    private static byte[] kSprite_Func14_Damage => VersionTables.Bytes("kSprite_Func14_Damage", kSprite_Func14_Damage_Own);
    private static readonly byte[] kSprite_Func14_Damage_Own = { 1, 2, 3, 4, 2, 3, 4, 5, 1, 1, 2, 3 };
    private static byte[] kEnemyDamages => VersionTables.Bytes("kEnemyDamages", kEnemyDamages_Own);
    private static readonly byte[] kEnemyDamages_Own = {
        0, 1, 32, 255, 252, 251, 0, 0, 0, 2, 64, 4, 0, 0, 0, 0,
        0, 4, 64, 2, 3, 0, 0, 0, 0, 8, 64, 4, 0, 0, 0, 0,
        0, 16, 64, 8, 0, 0, 0, 0, 0, 16, 64, 8, 0, 0, 0, 0,
        0, 4, 64, 16, 0, 0, 0, 0, 0, 255, 64, 255, 252, 251, 0, 0,
        0, 4, 64, 255, 252, 251, 32, 0, 0, 100, 24, 100, 0, 0, 0, 0,
        0, 249, 250, 255, 100, 0, 0, 0, 0, 8, 64, 253, 4, 16, 0, 0,
        0, 8, 64, 254, 4, 0, 0, 0, 0, 16, 64, 253, 0, 0, 0, 0,
        0, 254, 64, 16, 0, 0, 0, 0, 0, 32, 64, 255, 0, 0, 0, 250,
    };
    public static readonly byte[] kSpriteInit_Flags2 = {
        1, 2, 1, 0x82, 0x81, 0x84, 0x84, 0x84, 2, 0xf, 2, 1, 0x20, 3, 4, 0x84,
        1, 5, 4, 1, 0x80, 4, 0xa2, 0x83, 4, 2, 0x82, 0x62, 0x82, 0x80, 0x80, 0x85,
        1, 0xa5, 3, 4, 4, 0x83, 2, 1, 0x82, 0xa2, 0xa2, 0xa3, 0xaa, 0xa3, 0xa4, 0x82,
        0x82, 0x83, 0x82, 0x80, 0x82, 0x82, 0xa5, 0x80, 0xa4, 0x82, 0x81, 0x82, 0x82, 0x82, 0x81, 6,
        8, 8, 8, 8, 6, 8, 8, 8, 6, 7, 7, 2, 2, 0x22, 1, 1,
        0x20, 0x82, 7, 0x85, 0xf, 0x21, 5, 0x83, 2, 1, 1, 1, 1, 7, 7, 7,
        7, 0, 0x85, 0x83, 3, 0xa4, 0, 0, 0, 0, 9, 4, 0xa0, 0, 1, 0,
        0, 3, 0x8b, 0x86, 0xc2, 0x82, 0x81, 4, 0x82, 0x21, 6, 3, 1, 3, 3, 3,
        0, 0, 4, 5, 5, 3, 1, 2, 0, 0, 0, 2, 7, 0, 1, 1,
        0x87, 6, 0, 0x83, 2, 0x22, 0x22, 0x22, 0x22, 4, 3, 5, 1, 1, 4, 1,
        2, 8, 8, 0x80, 0x21, 3, 3, 3, 2, 2, 8, 0x8f, 0xa1, 0x81, 0x80, 0x80,
        0x80, 0x80, 0xa1, 0x80, 0x81, 0x81, 0x86, 0x81, 0x82, 0x82, 0x80, 0x80, 0x83, 6, 0, 0,
        5, 4, 6, 5, 2, 0, 0, 5, 4, 4, 7, 0xb, 0xc, 0xc, 6, 6,
        3, 0xa4, 4, 0x82, 0x81, 0x83, 0x10, 0x10, 0x81, 0x82, 0x82, 0x82, 0x83, 0x83, 0x83, 0x81,
        0x82, 0x83, 0x83, 0x81, 0x82, 0x81, 0x82, 0xa0, 0xa1, 0xa3, 0xa1, 0xa1, 0xa1, 0x83, 0x85, 0x83,
        0x83, 0x83, 0x83,
    };
    public static readonly byte[] kSpriteInit_Health = {
        12, 6, 255, 3, 3, 3, 3, 3, 2, 12, 4, 255, 0, 3, 12, 2,
        0, 20, 4, 4, 0, 255, 0, 2, 3, 8, 0, 0, 0, 0, 0, 0,
        8, 3, 8, 2, 2, 0, 3, 255, 0, 3, 3, 3, 3, 3, 3, 3,
        3, 0, 3, 0, 3, 3, 3, 0, 3, 0, 0, 0, 0, 3, 2, 255,
        2, 6, 4, 8, 6, 8, 6, 4, 8, 8, 8, 4, 4, 2, 2, 2,
        255, 8, 255, 48, 16, 8, 8, 255, 2, 0, 0, 255, 255, 255, 255, 255,
        255, 255, 255, 255, 4, 4, 255, 255, 255, 255, 16, 3, 0, 2, 4, 1,
        255, 4, 255, 0, 0, 0, 0, 255, 0, 0, 96, 255, 24, 255, 255, 255,
        3, 4, 255, 16, 8, 8, 0, 255, 32, 32, 32, 32, 32, 8, 8, 4,
        8, 64, 48, 255, 2, 255, 255, 255, 255, 16, 4, 2, 4, 4, 8, 8,
        8, 16, 64, 64, 8, 4, 8, 4, 4, 8, 12, 16, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 128, 48, 255,
        255, 255, 255, 8, 0, 0, 0, 32, 0, 8, 5, 40, 40, 40, 90, 16,
        24, 64, 0, 4, 0, 0, 255, 255, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0,
    };
    public static byte[] kSpriteInit_BumpDamage => VersionTables.Bytes("kSpriteInit_BumpDamage", kSpriteInit_BumpDamage_Own);
    private static readonly byte[] kSpriteInit_BumpDamage_Own = {
        0x83, 0x83, 0x81, 2, 2, 2, 2, 2, 1, 0x13, 1, 1, 1, 1, 8, 1,
        1, 8, 5, 3, 0x40, 4, 0, 2, 3, 0x85, 0, 1, 0, 0x40, 0, 0,
        6, 0, 5, 3, 1, 0, 0, 3, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0x40, 0, 0, 0, 0, 0, 0, 2, 2,
        0, 1, 1, 3, 1, 3, 1, 1, 3, 3, 3, 1, 3, 1, 1, 1,
        1, 1, 1, 0x11, 0x14, 1, 1, 2, 5, 0, 0, 4, 4, 8, 8, 8,
        8, 4, 0, 4, 3, 2, 2, 2, 2, 2, 3, 1, 0, 0, 1, 0x80,
        5, 1, 0, 0, 0, 0x40, 0, 4, 0, 0, 0x14, 4, 6, 4, 4, 4,
        4, 3, 4, 4, 4, 1, 4, 4, 0x15, 5, 4, 5, 0x15, 0x15, 3, 5,
        0, 5, 0x15, 5, 5, 6, 6, 6, 6, 5, 3, 6, 5, 5, 3, 3,
        3, 6, 0x17, 0x15, 0x15, 5, 5, 1, 0x85, 0x83, 5, 4, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x17, 0x17, 5,
        5, 5, 4, 3, 2, 0x10, 0, 6, 0, 5, 7, 0x17, 0x17, 0x17, 0x15, 7,
        6, 0x10, 0, 3, 3, 0, 0x19, 0x19, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0x10, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0,
    };
    public static byte[] kSpriteInit_Flags3 => VersionTables.Bytes("kSpriteInit_Flags3", kSpriteInit_Flags3_Own);
    private static readonly byte[] kSpriteInit_Flags3_Own = {
        0x19, 0xb, 0x1b, 0x4b, 0x41, 0x41, 0x41, 0x4d, 0x1d, 1, 0x1d, 0x19, 0x8d, 0x1b, 9, 0x9d,
        0x3d, 1, 9, 0x11, 0x40, 1, 0x4d, 0x19, 7, 0x1d, 0x59, 0x80, 0x4d, 0x40, 1, 0x49,
        0x1b, 0x41, 3, 0x13, 0x15, 0x41, 0x18, 0x1b, 0x41, 0x47, 0xf, 0x49, 0x4b, 0x4d, 0x41, 0x47,
        0x49, 0x4d, 0x49, 0x40, 0x4d, 0x47, 0x49, 0x41, 0x74, 0x47, 0x5b, 0x58, 0x51, 0x49, 0x1d, 0x5d,
        3, 0x19, 0x1b, 0x17, 0x19, 0x17, 0x19, 0x1b, 0x17, 0x17, 0x17, 0x1b, 0xd, 9, 0x19, 0x19,
        0x49, 0x5d, 0x5b, 0x49, 0xd, 3, 0x13, 0x41, 0x1b, 0x5b, 0x5d, 0x43, 0x43, 0x4d, 0x4d, 0x4d,
        0x4d, 0x4d, 0x49, 1, 0, 0x41, 0x4d, 0x4d, 0x4d, 0x4d, 0x1d, 9, 0xc4, 0xd, 0xd, 9,
        3, 3, 0x4b, 0x47, 0x47, 0x49, 0x49, 0x41, 0x47, 0x36, 0x8b, 0x49, 0x1d, 0x49, 0x43, 0x43,
        0x43, 0xb, 0x41, 0xd, 7, 0xb, 0x1d, 0x43, 0xd, 0x43, 0xd, 0x1d, 0x4d, 0x4d, 0x1b, 0x1b,
        0xa, 0xb, 0, 5, 0xd, 1, 1, 1, 1, 0xb, 5, 1, 1, 1, 7, 0x17,
        0x19, 0xd, 0xd, 0x80, 0x4d, 0x19, 0x17, 0x19, 0xb, 9, 0xd, 0x4a, 0x12, 0x49, 0xc3, 0xc3,
        0xc3, 0xc3, 0x76, 0x40, 0x59, 0x41, 0x58, 0x4f, 0x73, 0x5b, 0x44, 0x41, 0x51, 0xa, 0xb, 0xb,
        0x4b, 0, 0x40, 0x5b, 0xd, 0, 0, 0xd, 0x4b, 0xb, 0x59, 0x41, 0xb, 0xd, 1, 0xd,
        0xd, 0, 0x50, 0x4c, 0x44, 0x51, 1, 1, 0xf2, 0xf8, 0xf4, 0xf2, 0xd4, 0xd4, 0xd4, 0xf8,
        0xf8, 0xf4, 0xf4, 0xd8, 0xf8, 0xd8, 0xdf, 0xc8, 0x69, 0xc1, 0xd2, 0xd2, 0xdc, 0xc7, 0xc1, 0xc7,
        0xc7, 0xc7, 0xc1,
    };
    public static readonly byte[] kSpriteInit_Flags4 = {
        0, 0, 0, 0x43, 0x43, 0x43, 0x43, 0x43, 0, 0, 0, 0, 0x1c, 0, 0, 2,
        1, 3, 0, 0, 3, 0xc0, 7, 0, 0, 0, 7, 0x45, 0x43, 0, 0x40, 0xd,
        0, 0, 0, 0, 0, 0, 0, 0, 7, 7, 7, 7, 7, 7, 0xd, 7,
        7, 7, 7, 3, 7, 7, 7, 0x40, 3, 7, 0xd, 0, 7, 7, 0, 0,
        9, 0x12, 0x12, 0x12, 0x12, 0x12, 0x12, 0x12, 0x12, 0x12, 0x12, 0x12, 0, 0, 0, 0,
        0x80, 0x12, 9, 9, 0, 0x40, 0, 0xc, 0, 0, 0, 0x40, 0x40, 0x10, 0x10, 0x2e,
        0x2e, 0x40, 0x1e, 0x53, 0, 0xa, 0, 0, 0, 0, 0x12, 0x12, 0x40, 0, 0, 0x40,
        0x19, 0, 0, 0xa, 0xd, 0xa, 0xa, 0x80, 0xa, 0x41, 0, 0x40, 0, 0x49, 0, 0,
        0xc0, 0, 0x40, 0, 0, 0x40, 0, 0, 9, 0x80, 0xc0, 0, 0x40, 0, 0, 0x80,
        0, 0, 0x18, 0x5a, 0, 0xd4, 0xd4, 0xd4, 0xd4, 0, 0x40, 0, 0x80, 0x80, 0x40, 0x40,
        0x40, 0, 9, 0x1d, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0xa, 0x1b, 0x1b,
        0x1b, 0x1b, 0x41, 0, 3, 7, 7, 3, 0xa, 0, 1, 0xa, 0xa, 9, 0, 0,
        0, 0, 9, 0, 0, 0x40, 0x40, 0, 0, 0, 0, 0x89, 0x80, 0x80, 0, 0x1c,
        0, 0x40, 0, 0, 0x1c, 7, 3, 3, 0x44, 0x44, 0x44, 0x44, 0x44, 0x44, 0x44, 0x44,
        0x44, 0x44, 0x44, 0x43, 0x44, 0x43, 0x40, 0xc0, 0xc0, 0xc7, 0xc3, 0xc3, 0xc0, 0x1b, 8, 0x1b,
        0x1b, 0x1b, 3,
    };
    public static readonly byte[] kSpriteInit_Flags = {
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0xa, 0, 1, 0x30, 0, 0, 0x20,
        0x10, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 8, 0x20, 0, 4, 0,
        0, 0, 0, 0, 0, 0, 1, 4, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x68,
        0x60, 0x61, 0x61, 0x61, 0x61, 0x61, 0x61, 0x61, 0x61, 0x61, 0x61, 0x61, 0, 0, 0, 0,
        0, 0, 2, 2, 2, 0, 0, 0x70, 0, 0, 0, 0x90, 0x90, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x60, 0x60, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0x80, 0, 0, 2, 0, 0, 0x70, 0, 0,
        0, 0, 0, 0, 0, 0, 0xb0, 0, 0xc2, 0, 0x20, 0, 2, 0, 0, 0,
        0, 0, 2, 0, 0xb0, 0, 0, 0, 0, 0, 0, 0, 0xa0, 0xa0, 0, 0,
        0, 4, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0xc2, 0, 0,
        0, 0, 0, 0, 4, 0, 0, 0, 0, 0, 0, 2, 2, 2, 2, 0,
        0, 0, 0, 0, 0, 0, 0xa, 0xa, 0x10, 0x10, 0x10, 0x10, 0, 0, 0, 0x10,
        0x10, 0x10, 0x10, 0, 0x10, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0,
    };
    public static readonly byte[] kSpriteInit_Flags5 = {
        0x83, 0x96, 0x84, 0x80, 0x80, 0x80, 0x80, 0x80, 2, 0, 2, 0x80, 0xa0, 0x83, 0x97, 0x80,
        0x80, 0x94, 0x91, 7, 0, 0x80, 0, 0x80, 0x92, 0x96, 0x80, 0xa0, 0, 0, 0, 0x80,
        4, 0x80, 0x82, 6, 6, 0, 0, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80,
        0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0, 0, 0x80, 0x80, 0x90,
        0x80, 0x91, 0x91, 0x91, 0x97, 0x91, 0x95, 0x95, 0x93, 0x97, 0x14, 0x91, 0x92, 0x81, 0x82, 0x82,
        0x80, 0x85, 0x80, 0x80, 0x80, 4, 4, 0x80, 0x91, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80,
        0x80, 0, 0x80, 0x80, 0x82, 0x8a, 0x80, 0x80, 0x80, 0x80, 0x92, 0x91, 0x80, 0x82, 0x81, 0x81,
        0x80, 0x81, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x97, 0x80, 0x80, 0x80,
        0x80, 0xc2, 0x80, 0x15, 0x15, 0x17, 6, 0, 0x80, 0, 0xc0, 0x13, 0x40, 0, 2, 6,
        0x10, 0x14, 0, 0, 0x40, 0, 0, 0, 0, 0x13, 0x46, 0x11, 0x80, 0x80, 0, 0,
        0, 0x10, 0, 0, 0, 0x16, 0x16, 0x16, 0x81, 0x87, 0x82, 0, 0x80, 0x80, 0, 0,
        0, 0, 0x80, 0x80, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0x80, 0, 0, 0, 0x17, 0, 0x12, 0, 0, 0, 0, 0, 0x10,
        0x17, 0, 0x40, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0x40, 0, 0, 0, 0, 0, 0, 0, 0, 0x80, 0, 0, 0,
        0, 0, 0,
    };
    public static readonly byte[] kSpriteInit_DeflBits = {
        0, 0, 0x44, 0x20, 0x20, 0x20, 0x20, 0x20, 0, 0x81, 0, 0, 0x48, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 4, 0, 0, 0, 0, 0x48, 0x24, 0x80, 0, 0,
        0, 0x20, 0, 0, 0, 0x80, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x80,
        0x80, 0, 0, 0, 0, 0, 0, 0x80, 0, 0x80, 0, 2, 0, 0, 0, 4,
        0x80, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0x84, 0, 0x81, 5, 1, 0x40, 8, 0xa0, 0, 0, 0, 0, 0, 0x84, 0x84, 0x84,
        0x84, 8, 0x80, 0x80, 0x80, 0, 0x80, 0x80, 0x80, 0x80, 0, 8, 0x80, 0, 0, 0,
        0x40, 0, 0, 0, 0, 0, 0, 0, 0, 2, 1, 0, 0, 4, 0, 0,
        0, 0, 0x80, 4, 4, 0, 0, 0x48, 0, 0, 4, 0, 1, 1, 0, 0,
        0x80, 0, 0, 0, 0x40, 8, 8, 8, 8, 0, 0, 0, 0x80, 0x80, 0, 0,
        0, 4, 1, 5, 0, 0, 0, 0, 0, 0, 0, 4, 2, 0, 0x80, 0x80,
        0x80, 0x80, 0x82, 0x80, 0, 0, 0x80, 0, 0, 0x80, 0x80, 0, 0, 1, 1, 0x40,
        0, 0, 4, 0, 0, 0, 0, 0, 0, 0, 4, 5, 5, 5, 0x80, 0x80,
        0, 0, 0, 0, 0, 0, 0, 0, 2, 2, 2, 2, 2, 2, 2, 2,
        2, 2, 2, 2, 2, 2, 2, 2, 2, 0, 0x82, 0x82, 8, 0x80, 0x20, 0x80,
        0x80, 0x80, 0x20,
    };
    // port: a damage group's damage for a mail (Api.Enemies may change them)
    internal static int PlayerDamage(int group, int mail) =>
        GameHost.Enemies.PlayerDamages is { } d ? d[3 * group + mail] : kPlayerDamages[3 * group + mail];
    internal static int GamePlayerDamage(int group, int mail) => kPlayerDamages[3 * group + mail];
    /// <summary>The editor's attack planner: a sprite's body from its place, by the number in its flags (sprite_flags4, its low 5 bits).</summary>
    internal static (int X, int Y, int Width, int Height) GameHitBox(int shape) =>
        (kSpriteHitbox_XLo[shape & 31], kSpriteHitbox_YLo[shape & 31], kSpriteHitbox_XSize[shape & 31], kSpriteHitbox_YSize[shape & 31]);
    /// <summary>The editor's database: what a weapon's damage class does to an enemy of the row given (kEnemyDamages).</summary>
    internal static byte GameEnemyDamage(int cls, int row) => kEnemyDamages[cls * 8 | row & 7];
    /// <summary>The editor's database: the n-th item of the prize packs (kPrizeItems: 7 packs of 8).</summary>
    internal static byte GamePrizeItem(int n) => kPrizeItems[n];
    internal static byte GamePrizeMask(int pack) => kPrizeMasks[pack];
    /// <summary>The editor's database: what secret code n + 1 gives (kSpawnSecretItems).</summary>
    internal static byte GameSecretItem(int n) => kSpawnSecretItems[n];
    private static readonly sbyte[] kPlayerDamages = {
        2, 1, 1, 4, 4, 4, 0, 0, 0, 8, 4, 2, 8, 8, 8, 16,
        8, 4, 32, 16, 8, 32, 24, 16, 24, 16, 8, 64, 48, 24,
    };
    private static readonly byte[] kPlayerActionBoxRun_YHi = { 0xff, 0, 0, 0 };
    private static readonly byte[] kPlayerActionBoxRun_YLo = { 0xf8, 16, 8, 8 };
    private static readonly byte[] kPlayerActionBoxRun_XHi = { 0, 0, 0xff, 0 };
    private static readonly byte[] kPlayerActionBoxRun_XLo = { 0, 0, 0xf8, 8 };
    private static readonly sbyte[] kPlayer_SetupActionHitBox_X = {
        0, 2, 0, 0, -8, 0, 2, 0, 2, 2, 1, 1, 0, 0, 0, 0,
        0, 2, 4, 4, 0, 0, -4, -4, -6, 2, 1, 1, 0, 0, 0, 0,
        0, 0, 0, 0, 2, 2, 4, 4, 2, 2, 2, 2, 0, 0, 0, 0,
        0, 0, 0, 0, -4, -4, -10, 0, 2, 2, 0, 0, 0, 0, 0, 0,
        0,
    };
    private static readonly sbyte[] kPlayer_SetupActionHitBox_W = {
        15, 4, 8, 8, 8, 8, 12, 8, 4, 4, 6, 6, 0, 0, 0, 0,
        0, 4, 16, 12, 8, 8, 12, 11, 12, 4, 6, 6, 0, 0, 0, 0,
        0, 8, 8, 8, 10, 14, 15, 4, 4, 4, 6, 6, 0, 0, 0, 0,
        0, 8, 8, 8, 10, 14, 15, 4, 4, 4, 6, 6, 0, 0, 0, 0,
        0,
    };
    private static readonly sbyte[] kPlayer_SetupActionHitBox_Y = {
        0, 2, 0, 2, 4, 4, 4, 7, 2, 2, 1, 1, 0, 0, 0, 0,
        0, 2, 0, 2, -4, -3, -8, 0, 0, 2, 1, 1, 0, 0, 0, 0,
        0, 0, 0, 0, -2, 0, -4, 1, 2, 2, 1, 1, 0, 0, 0, 0,
        0, 0, 0, 0, -2, 0, -4, 1, 2, 2, 1, 1, 0, 0, 0, 0,
        0,
    };
    private static readonly sbyte[] kPlayer_SetupActionHitBox_H = {
        15, 4, 8, 2, 12, 8, 12, 8, 4, 4, 6, 6, 0, 0, 0, 0,
        0, 4, 8, 4, 12, 12, 12, 4, 8, 4, 6, 4, 0, 0, 0, 0,
        0, 8, 8, 8, 8, 8, 12, 4, 4, 4, 6, 6, 0, 0, 0, 0,
        0, 8, 8, 8, 8, 8, 12, 4, 4, 4, 6, 6, 0, 0, 0, 0,
        0,
    };
    private static readonly sbyte[] kPlayer_SetupActionHitBox_Tab4 = {
        1, 1, 1, 0, 0, 0, 0, 1, 1, 0, 0, 1, 1
    };
    private static readonly ushort[] kOam_ResetRegionBases = { 0x30, 0x1d0, 0, 0x30, 0x120, 0x140 };
    private static readonly byte[] kPrizeMasks = { 1, 1, 1, 0, 1, 1, 1 };
    private static readonly byte[] kPrizeItems = {
        0xd8, 0xd8, 0xd8, 0xd8, 0xd9, 0xd8, 0xd8, 0xd9, 0xda, 0xd9, 0xda, 0xdb, 0xda, 0xd9, 0xda, 0xda,
        0xe0, 0xdf, 0xdf, 0xda, 0xe0, 0xdf, 0xd8, 0xdf, 0xdc, 0xdc, 0xdc, 0xdd, 0xdc, 0xdc, 0xde, 0xdc,
        0xe1, 0xd8, 0xe1, 0xe2, 0xe1, 0xd8, 0xe1, 0xe2, 0xdf, 0xd9, 0xd8, 0xe1, 0xdf, 0xdc, 0xd9, 0xd8,
        0xd8, 0xe3, 0xe0, 0xdb, 0xde, 0xd8, 0xdb, 0xe2,
    };
    private static readonly byte[] kPrizeZ = { 0, 0x24, 0x24, 0x24, 0x20, 0x20, 0x20, 0x24, 0x24, 0x24, 0x24, 0, 0x24, 0x20, 0x20 };
    private static readonly byte[] kSprite_ReturnIfLifted_Dirs = { 4, 6, 0, 2 };
    private static readonly byte[] kRupeesAbsorption = { 1, 5, 20 };
    public static readonly byte[] kAbsorptionSfx = { 0xb, 0xa, 0xa, 0xa, 0xb, 0xb, 0xb, 0xb, 0xb, 0xb, 0xb, 0xb, 0x2f, 0x2f, 0xb };
    private static readonly byte[] kBombsAbsorption = { 1, 4, 8 };
    public static readonly byte[] kAbsorbBigKey = { 0x40, 0x20 };
    private static byte[] kOverworldAreaSprcollSizes => VersionTables.Bytes("kOverworldAreaSprcollSizes", kOverworldAreaSprcollSizes_Own);
    private static readonly byte[] kOverworldAreaSprcollSizes_Own = {
        4, 4, 2, 4, 4, 4, 4, 2, 4, 4, 4, 4, 4, 4, 4, 4,
        2, 2, 2, 2, 2, 2, 2, 2, 4, 4, 2, 4, 4, 2, 4, 4,
        4, 4, 2, 4, 4, 2, 4, 4, 2, 2, 2, 2, 2, 2, 2, 2,
        4, 4, 2, 2, 2, 4, 4, 2, 4, 4, 2, 2, 2, 4, 4, 2,
        4, 4, 2, 4, 4, 4, 4, 2, 4, 4, 4, 4, 4, 4, 4, 4,
        2, 2, 2, 2, 2, 2, 2, 2, 4, 4, 2, 4, 4, 2, 4, 4,
        4, 4, 2, 4, 4, 2, 4, 4, 2, 2, 2, 2, 2, 2, 2, 2,
        4, 4, 2, 2, 2, 4, 4, 2, 4, 4, 2, 2, 2, 4, 4, 2,
        4, 4, 2, 4, 4, 4, 4, 2, 4, 4, 4, 4, 4, 4, 4, 4,
        2, 2, 2, 2, 2, 2, 2, 2, 4, 4, 2, 4, 4, 2, 4, 4,
        4, 4, 2, 4, 4, 2, 4, 4, 2, 2, 2, 2, 2, 2, 2, 2,
        4, 4, 2, 2, 2, 4, 4, 2, 4, 4, 2, 2, 2, 4, 4, 2,
    };

    // --- Core Sprite Coordinate Functions ---

    public static ushort Sprite_GetX(int k) => (ushort)(sprite_x_lo[k] | (sprite_x_hi[k] << 8));
    public static ushort Sprite_GetY(int k) => (ushort)(sprite_y_lo[k] | (sprite_y_hi[k] << 8));

    public static void Sprite_SetX(int k, int x)
    {
        sprite_x_lo[k] = (byte)x;
        sprite_x_hi[k] = (byte)(x >> 8);
    }

    public static void Sprite_SetY(int k, int y)
    {
        sprite_y_lo[k] = (byte)y;
        sprite_y_hi[k] = (byte)(y >> 8);
    }

    public static void SpriteAddXY(int k, int xv, int yv)
    {
        Sprite_SetX(k, Sprite_GetX(k) + xv);
        Sprite_SetY(k, Sprite_GetY(k) + yv);
    }

    public static void Sprite_Get16BitCoords(int k)
    {
        cur_sprite_x = (ushort)(sprite_x_lo[k] | (sprite_x_hi[k] << 8));
        cur_sprite_y = (ushort)(sprite_y_lo[k] | (sprite_y_hi[k] << 8));
    }

    // --- Movement Functions ---

    public static void Sprite_MoveXY(int k) { Sprite_MoveX(k); Sprite_MoveY(k); }
    public static void Sprite_MoveXYZ(int k) { Sprite_MoveZ(k); Sprite_MoveX(k); Sprite_MoveY(k); }

    public static void Sprite_MoveX(int k)
    {
        if (sprite_x_vel[k] != 0)
        {
            uint t = (uint)(sprite_x_subpixel[k] + (sprite_x_lo[k] << 8) + (sprite_x_hi[k] << 16) + Speeded(k, (sbyte)sprite_x_vel[k] << 4));
            sprite_x_subpixel[k] = (byte)t;
            sprite_x_lo[k] = (byte)(t >> 8);
            sprite_x_hi[k] = (byte)(t >> 16);
        }
    }

    public static void Sprite_MoveY(int k)
    {
        if (sprite_y_vel[k] != 0)
        {
            uint t = (uint)(sprite_y_subpixel[k] + (sprite_y_lo[k] << 8) + (sprite_y_hi[k] << 16) + Speeded(k, (sbyte)sprite_y_vel[k] << 4));
            sprite_y_subpixel[k] = (byte)t;
            sprite_y_lo[k] = (byte)(t >> 8);
            sprite_y_hi[k] = (byte)(t >> 16);
        }
    }

    // port: the game data's own speed of the sprite (a variant's) or of its type (percent; 0 and 100 the game's)
    private static int Speeded(int k, int v)
    {
        var slot = GameHost.Enemies.SpriteSlotSpeeds;
        int p = slot != null && k < slot.Length ? slot[k] : 0;
        if (p == 0)
        {
            var sp = GameHost.Enemies.SpriteSpeeds;
            if (sp == null) return v;
            p = sp[sprite_type[k]];
        }
        return p == 0 || p == 100 ? v : v * p / 100;
    }

    public static void Sprite_MoveZ(int k)
    {
        ushort z = (ushort)((sprite_z[k] << 8 | sprite_z_subpos[k]) + ((sbyte)sprite_z_vel[k] << 4));
        sprite_z_subpos[k] = (byte)z;
        sprite_z[k] = (byte)(z >> 8);
    }

    public static void Sprite_ZeroVelocity_XY(int k) { sprite_x_vel[k] = sprite_y_vel[k] = 0; }
    public static void Sprite_Invert_XY_Speeds(int k) { sprite_x_vel[k] = (byte)(-(sbyte)sprite_x_vel[k]); sprite_y_vel[k] = (byte)(-(sbyte)sprite_y_vel[k]); }
    public static void Sprite_InvertSpeed_XY(int k) { Sprite_Invert_XY_Speeds(k); }
    public static void Sprite_HalveSpeed_XY(int k)
    {
        sprite_x_vel[k] = (byte)((sbyte)sprite_x_vel[k] >> 1);
        sprite_y_vel[k] = (byte)((sbyte)sprite_y_vel[k] >> 1);
    }

    public static void Sprite_ApproachTargetSpeed(int k, byte x, byte y)
    {
        if ((byte)(sprite_x_vel[k] - x) != 0)
            sprite_x_vel[k] = (byte)(sprite_x_vel[k] + (Sign8(sprite_x_vel[k] - x) ? 1 : -1));
        if ((byte)(sprite_y_vel[k] - y) != 0)
            sprite_y_vel[k] = (byte)(sprite_y_vel[k] + (Sign8(sprite_y_vel[k] - y) ? 1 : -1));
    }

    public static void Sprite_BounceOffWall(int k)
    {
        if ((sprite_wallcoll[k] & 3) != 0)
            sprite_x_vel[k] = (byte)(-(sbyte)sprite_x_vel[k]);
        if ((sprite_wallcoll[k] & 12) != 0)
            sprite_y_vel[k] = (byte)(-(sbyte)sprite_y_vel[k]);
    }

    // --- Direction / Distance Functions ---

    public static PairU8 Sprite_IsRightOfLink(int k)
    {
        ushort x = (ushort)(link_x_coord - Sprite_GetX(k));
        return new PairU8((byte)(Sign16(x) ? 1 : 0), FarByte(k, (short)x, (byte)x));
    }

    // port (wide view): a sprite farther than the C lets one live is not near Link again once the distance, told in a
    // byte, has gone around (the healing fairy stopped him from the other half of the room).
    private static byte FarByte(int k, int distance, byte told) =>
        distance is >= -128 and < 128 || !ViewReach.IsPastTheC(Sprite_GetX(k), Sprite_GetY(k)) ? told : (byte)(distance < 0 ? 0x80 : 0x7f);

    public static PairU8 Sprite_IsBelowLink(int k)
    {
        int t = (byte)link_y_coord + 8;
        int u = (t & 0xff) + sprite_z[k];
        int v = (u & 0xff) - sprite_y_lo[k];
        int w = (byte)(link_y_coord >> 8) - sprite_y_hi[k] - (v < 0 ? 1 : 0);
        byte y = (byte)((w & 0xff) + (t >> 8) + (u >> 8));
        return new PairU8((byte)(Sign8(y) ? 1 : 0), FarByte(k, (short)(link_y_coord + 8 + sprite_z[k] - Sprite_GetY(k)), (byte)v));
    }

    public static PairU8 Sprite_IsRightOfLocation(int k, ushort x)
    {
        ushort xv = (ushort)(x - Sprite_GetX(k));
        return new PairU8((byte)(Sign16(xv) ? 1 : 0), (byte)xv);
    }

    public static PairU8 Sprite_IsBelowLocation(int k, ushort y)
    {
        ushort yv = (ushort)(y - Sprite_GetY(k));
        return new PairU8((byte)(Sign16(yv) ? 1 : 0), (byte)yv);
    }

    public static byte Sprite_DirectionToFaceLink(int k, out PointU8 coords_out)
    {
        PairU8 below = Sprite_IsBelowLink(k);
        PairU8 right = Sprite_IsRightOfLink(k);
        byte ym = Sign8(below.b) ? (byte)(-(sbyte)below.b) : below.b;
        tmp_counter = ym;
        byte xm = Sign8(right.b) ? (byte)(-(sbyte)right.b) : right.b;
        coords_out = new PointU8(right.b, below.b);
        return (xm >= ym) ? right.a : (byte)(below.a + 2);
    }

    public static byte Sprite_DirectionToFaceLink(int k)
    {
        return Sprite_DirectionToFaceLink(k, out _);
    }

    public static byte Sprite_DirectionToFaceLocation(int k, ushort x, ushort y)
    {
        PairU8 below = Sprite_IsBelowLocation(k, y);
        PairU8 right = Sprite_IsRightOfLocation(k, x);
        byte ym = Sign8(below.b) ? (byte)(-(sbyte)below.b) : below.b;
        tmp_counter = ym;
        byte xm = Sign8(right.b) ? (byte)(-(sbyte)right.b) : right.b;
        return (xm >= ym) ? right.a : (byte)(below.a + 2);
    }

    public static ProjectSpeedRet Sprite_ProjectSpeedTowardsLink(int k, byte vel)
    {
        if (vel == 0) return default;
        PairU8 below = Sprite_IsBelowLink(k);
        byte r12 = Sign8(below.b) ? (byte)(-(sbyte)below.b) : below.b;
        PairU8 right = Sprite_IsRightOfLink(k);
        byte r13 = Sign8(right.b) ? (byte)(-(sbyte)right.b) : right.b;
        bool swapped = false;
        if (r13 < r12) { swapped = true; byte tmp = r12; r12 = r13; r13 = tmp; }
        byte xvel = vel, yvel = 0, t = 0;
        byte v = vel;
        do { t += r12; if (t >= r13) { t -= r13; yvel++; } } while (--v != 0);
        if (swapped) { byte tmp = xvel; xvel = yvel; yvel = tmp; }
        ProjectSpeedRet rv;
        rv.x = (byte)(right.a != 0 ? -xvel : xvel);
        rv.y = (byte)(below.a != 0 ? -yvel : yvel);
        rv.xdiff = right.b;
        rv.ydiff = below.b;
        return rv;
    }

    public static void Sprite_ApplySpeedTowardsLink(int k, byte vel)
    {
        ProjectSpeedRet pt = Sprite_ProjectSpeedTowardsLink(k, vel);
        sprite_x_vel[k] = pt.x;
        sprite_y_vel[k] = pt.y;
    }

    public static ProjectSpeedRet Sprite_ProjectSpeedTowardsLocation(int k, ushort x, ushort y, byte vel)
    {
        if (vel == 0) return default;
        PairU8 below = Sprite_IsBelowLocation(k, y);
        byte r12 = Sign8(below.b) ? (byte)(-(sbyte)below.b) : below.b;
        PairU8 right = Sprite_IsRightOfLocation(k, x);
        byte r13 = Sign8(right.b) ? (byte)(-(sbyte)right.b) : right.b;
        bool swapped = false;
        if (r13 < r12) { swapped = true; byte tmp = r12; r12 = r13; r13 = tmp; }
        byte xvel = vel, yvel = 0, t = 0;
        byte v = vel;
        do { t += r12; if (t >= r13) { t -= r13; yvel++; } } while (--v != 0);
        if (swapped) { byte tmp = xvel; xvel = yvel; yvel = tmp; }
        ProjectSpeedRet rv;
        rv.x = (byte)(right.a != 0 ? -xvel : xvel);
        rv.y = (byte)(below.a != 0 ? -yvel : yvel);
        rv.xdiff = right.b;
        rv.ydiff = below.b;
        return rv;
    }

    // --- State Check Functions ---

    // (port, both: a boss that waits for Link in another part of a mod's big room)
    public static bool Sprite_ReturnIfInactive(int k) =>
        sprite_state[k] != 9 || flag_unk1 != 0 || submodule_index != 0 ||
        ((sprite_defl_bits[k] & 0x80) == 0 && sprite_pause[k] != 0) || DungBigRoom.Asleep(k) || GameHost.Enemies.IsHeld(k);

    public static bool Sprite_ReturnIfPaused(int k) =>
        flag_unk1 != 0 || submodule_index != 0 ||
        ((sprite_defl_bits[k] & 0x80) == 0 && sprite_pause[k] != 0) || DungBigRoom.Asleep(k) || GameHost.Enemies.IsHeld(k);

    /// <summary>Port (mods): nobody moves: a menu or a text is open, its room is not entered yet, or something holds it. Out of the picture it goes on.</summary>
    public static bool StandsStill(int k) => flag_unk1 != 0 || submodule_index != 0 || DungBigRoom.Asleep(k) || GameHost.Enemies.IsHeld(k);

    // C: sprite_main.c:7904 Sprite_ReturnIfBossFinished
    public static bool Sprite_ReturnIfBossFinished(int k)
    {
        if ((dung_savegame_state_bits & 0x8000) != 0) {
            sprite_state[k] = 0;
            return true;
        }
        for (int j = DungBigRoom.Active ? ExtSpriteSlots.Last : 15; j >= 0; j--) {   // port: a mod's big room: the boss's part, whose
            if (((GameHost.Enemies.SpriteBumpDamage ?? kSpriteInit_BumpDamage)[sprite_type[j]] & 0x10) == 0
                && DungBigRoom.OfBossRoom(k, j))                                     // sprites may be in the extra slots
                sprite_state[j] = 0;
        }
        return false;
    }

    public static bool Sprite_TrackBodyToHead(int k)
    {
        if (sprite_head_dir[k] != sprite_D[k])
        {
            if ((frame_counter & 0x1f) != 0) return false;
            if (((sprite_head_dir[k] ^ sprite_D[k]) & 2) == 0)
            {
                sprite_D[k] = (byte)((((k ^ frame_counter) >> 5 | 2) & 3) ^ (sprite_head_dir[k] & 2));
                return false;
            }
        }
        sprite_D[k] = sprite_head_dir[k];
        return true;
    }

    // --- Main Entry Points ---

    public static void Sprite_Main()
    {  // 868328
        if (player_is_indoors == 0)
        {
            ancilla_floor[0] = 0; ancilla_floor[1] = 0; ancilla_floor[2] = 0;
            ancilla_floor[3] = 0; ancilla_floor[4] = 0;
            Sprite_ProximityActivation();
        }
        InTurn = false;   // port
        is_in_dark_world = (byte)(savegame_is_darkworld != 0 ? 1 : 0);
        if (submodule_index == 0)
            drag_player_x = drag_player_y = 0;
        Oam_ResetRegionBases();
        OamOwners.Clear();   // port: which object writes each OAM entry (motion smoothing; nothing when not asked)
        if (ParallelWorlds.On) ParallelWorlds.EachFrame();   // 24:8000
        Garnish_ExecuteUpperSlots();
        Follower_Main_stub();
        byte_7E0FB2 = flag_is_sprite_to_pick_up;
        flag_is_sprite_to_pick_up = 0;
        Ram.g_ram[0xFAA + 1] = 0x80; // HIBYTE(dungmap_var8) = 0x80

        if ((set_when_damaging_enemies & 0x7f) != 0)
            set_when_damaging_enemies--;
        else
            set_when_damaging_enemies = 0;
        byte_7E0379 = 0;
        link_unk_master_sword = 0;
        link_prevent_from_moving = 0;
        if (sprite_alert_flag != 0)
            sprite_alert_flag--;
        if (Partners.On) Partners.EachForgets();   // port
        Ancilla_Main_stub();
        byte flagBefore = flag_unk1;
        bool allHeld = GameHost.Enemies.AllHeld;   // port (modding, Game.Actors.AreHeld)
        if (allHeld) flag_unk1 = 1;
        Overlord_Main_stub();
        archery_game_out_of_arrows = 0;
        InTurn = true;   // port
        for (int i = 15; i >= 0; i--)
        {
            cur_object_index = (byte)i;
            OamOwners.Begin();   // port
            ExecuteWithBank(i);
            OamOwners.End(1 + i);   // port
        }
        // Port: the extra slots of the mods' sprites (none in the original game), after the game's own.
        for (int i = ExtSpriteSlots.First; i < ExtSpriteSlots.First + ExtSpriteSlots.Count; i++)
        {
            cur_object_index = (byte)i;
            ExecuteWithBank(i);
        }
        InTurn = false;   // port
        if (allHeld) flag_unk1 = flagBefore;
        Garnish_ExecuteLowerSlots();
        byte_7E069E[0] = byte_7E069E[1] = 0;
        ExecuteCachedSprites();
        if (load_chr_halfslot_even_odd != 0)
            byte_7E0FC6 = load_chr_halfslot_even_odd;
    }

    /// <summary>Port: the sprites are in their turn of the frame (a frame that failed there: until the next one's): none is moved to another slot.</summary>
    internal static bool InTurn { get; private set; }

    // Port (modding, Game.SpritePalettes): a sprite with colors of its own: the OAM entries it writes in a palette it has
    // its own colors for carry them to the PPU (only while some sprite has any).
    private static readonly byte[] s_oamBefore = new byte[0x200];

    // Port (the open world): a sprite of an area whose sprite set is not the one in video memory: the OAM entries it
    // writes draw with its area's (the PPU's AreaBank). The extra slots' entries go to the extended OAM, drawn apart.
    private static readonly byte[] s_oamBeforeBank = new byte[0x200];
    private static void ExecuteWithBank(int k)
    {
        bool part = DungBigRoom.BeginSprite(k);   // port: a mod's big room: a sprite of one of its parts, with its part's flags
        if (OpenWorld.HeldForeign(k) && Partners.On && Partners.AnyIn(k) && OpenWorld.BeginVisit(Sprite_GetX(k), Sprite_GetY(k)))
        {
            // port: ... where another player is: theirs to take
            ExecuteWithBankInner(k);
            OpenWorld.EndVisit();
        }
        else if (OpenWorld.HeldForeign(k))
        {
            // port: the open world: another area's own thing (to take, to pull), drawn but held (as during the game's transitions)
            byte held = flag_unk1;
            flag_unk1 = 1;
            ExecuteWithBankInner(k);
            flag_unk1 = held;
        }
        else
            ExecuteWithBankInner(k);
        if (part) DungBigRoom.EndRun();
        OpenWorld.ForgetIfGone(k);   // port: what takes the slot next is of Link's area
    }

    /// <summary>Port: the graphics a sprite draws with: its own, else its room's or its area's (null: the video memory's).</summary>
    internal static Triforge.Snes.Ppu.AreaBank BankOf(int k) => GameHost.Enemies.OwnBank(k) ?? RoomPictures.BankOf(k) ?? OpenWorld.SpriteBank(k);

    private static void ExecuteWithBankInner(int k)
    {
        var bank = BankOf(k);
        var ppu = ZeldaRtl.Env.ppu;
        ExtSpriteSlots.CurrentBank = bank;   // its entries go to the extended OAM with it (a game slot's: OamOverflow)
        if (k >= 16 || bank == null || ppu == null)
        {
            ExecuteWithColors(k);
            ExtSpriteSlots.CurrentBank = null;
            return;
        }
        System.Array.Copy(Ram.g_ram, 0x800, s_oamBeforeBank, 0, 0x200);
        ExecuteWithColors(k);
        ExtSpriteSlots.CurrentBank = null;
        for (int e = 0; e < 128; e++)
        {
            int o = e * 4;
            if (Ram.g_ram[0x800 + o] == s_oamBeforeBank[o] && Ram.g_ram[0x801 + o] == s_oamBeforeBank[o + 1]
                && Ram.g_ram[0x802 + o] == s_oamBeforeBank[o + 2] && Ram.g_ram[0x803 + o] == s_oamBeforeBank[o + 3])
                continue;
            OamBank[e] = bank;
            OamBankEntry[e] = System.BitConverter.ToUInt32(Ram.g_ram, 0x800 + o);
        }
    }

    /// <summary>
    /// Port: each OAM entry's graphics bank this frame (the open world's neighbouring areas, a sprite's own graphics),
    /// set as its sprite writes it, cleared with the OAM buffer, and handed to the PPU with the OAM itself
    /// (<see cref="UploadOamBanks"/>): the bank travels with its entry, whatever the picture does after (motion
    /// smoothing moves the entries between two frames).
    /// </summary>
    public static readonly Triforge.Snes.Ppu.AreaBank[] OamBank = new Triforge.Snes.Ppu.AreaBank[128];
    private static readonly uint[] OamBankEntry = new uint[128];

    /// <summary>Port: the OAM buffer cleared (a new frame): no entry has a bank.</summary>
    public static void ClearOamBanks() => System.Array.Clear(OamBank);

    /// <summary>Port: with the OAM's upload to the PPU (the NMI): each entry's bank, if the entry is still the one its
    /// sprite wrote (nothing drew over it since).</summary>
    public static void UploadOamBanks(Triforge.Snes.Ppu ppu)
    {
        for (int e = 0; e < 128; e++)
            ppu.oamBank[e] = BankAt(e);
    }

    /// <summary>Port: the bank an OAM entry has now (null: none, or drawn over since).</summary>
    internal static Triforge.Snes.Ppu.AreaBank BankAt(int e) =>
        OamBank[e] is { } b && OamBankEntry[e] == System.BitConverter.ToUInt32(Ram.g_ram, 0x800 + e * 4) ? b : null;

    private static void ExecuteWithColors(int k)
    {
        if (!GameHost.Enemies.HasSpriteColors)
        {
            Sprite_ExecuteSingle(k);
            return;
        }
        ushort[][] own = GameHost.Enemies.ColorsOf(k);
        if (k >= ExtSpriteSlots.First)
        {
            ExtSpriteSlots.CurrentColors = own;   // (its entries go to the extended OAM with them)
            Sprite_ExecuteSingle(k);
            ExtSpriteSlots.CurrentColors = null;
            return;
        }
        System.Array.Copy(Ram.g_ram, 0x800, s_oamBefore, 0, 0x200);
        Sprite_ExecuteSingle(k);
        var ppu = ZeldaRtl.Env.ppu;
        if (ppu == null)
            return;
        for (int e = 0; e < 128; e++)
        {
            int o = e * 4;
            if (Ram.g_ram[0x800 + o] == s_oamBefore[o] && Ram.g_ram[0x801 + o] == s_oamBefore[o + 1]
                && Ram.g_ram[0x802 + o] == s_oamBefore[o + 2] && Ram.g_ram[0x803 + o] == s_oamBefore[o + 3])
                continue;
            // (an entry written over by a sprite without: the palette's colors again)
            ushort[] c = own?[Ram.g_ram[0x803 + o] >> 1 & 7];
            ppu.oamColors[e] = c;
            ppu.oamColorsStamp[e] = c != null ? ppu.oamStamp : 0;
        }
    }

    public static void ResetAll()
    {
        Sprite_DisableAll();
        Sprite_ResetAll_noDisable();
    }

    public static void LoadGraphicsProperties() { Overworld.Sprite_LoadGraphicsProperties(); }

    // --- Sprite Properties Loading ---

    // The rollers, the beamos' and cannons' fire, the anti-fairy, the fire bars, the chain chomp: nothing kills them.
    private static readonly byte[] kTraps = { 0x5d, 0x5e, 0x5f, 0x60, 0x66, 0x67, 0x68, 0x69, 0x77, 0x7e, 0x7f, 0xca };

    public static void SpritePrep_LoadProperties(int k)
    {
        SpritePrep_ResetProperties(k);
        int j = sprite_type[k];
        sprite_flags2[k] = kSpriteInit_Flags2[j];
        sprite_health[k] = ParallelWorlds.Health(j, (GameHost.Enemies.SpriteHealth ?? kSpriteInit_Health)[j]);   // port: Api.Enemies
        sprite_flags4[k] = kSpriteInit_Flags4[j];
        if (Array.IndexOf(kTraps, (byte)j) >= 0 && GameFaults.Corrected(GameFaults.TrapsHoldRooms))
            sprite_flags4[k] |= 0x40;   // port: not counted among the enemies a room waits for (mods)
        sprite_flags5[k] = j == 0x8c && GameHost.Enemies.ArrghusOnGround ? (byte)0 : kSpriteInit_Flags5[j];   // port: Api.BossFights
        sprite_defl_bits[k] = kSpriteInit_DeflBits[j];
        sprite_bump_damage[k] = (GameHost.Enemies.SpriteBumpDamage ?? kSpriteInit_BumpDamage)[j];
        sprite_flags[k] = kSpriteInit_Flags[j];
        sprite_room[k] = (byte)(player_is_indoors != 0 ? (byte)dungeon_room_index2 : (byte)overworld_area_index);
        sprite_flags3[k] = kSpriteInit_Flags3[j];
        sprite_oam_flags[k] = (byte)(kSpriteInit_Flags3[j] & 0xf);
    }

    public static void SpritePrep_ResetProperties(int k)
    {
        sprite_pause[k] = 0; sprite_E[k] = 0;
        sprite_x_vel[k] = 0; sprite_y_vel[k] = 0; sprite_z_vel[k] = 0;
        sprite_x_subpixel[k] = 0; sprite_y_subpixel[k] = 0; sprite_z_subpos[k] = 0;
        sprite_ai_state[k] = 0; sprite_graphics[k] = 0; sprite_D[k] = 0;
        sprite_delay_main[k] = 0; sprite_delay_aux1[k] = 0; sprite_delay_aux2[k] = 0;
        sprite_delay_aux4[k] = 0; sprite_head_dir[k] = 0; sprite_anim_clock[k] = 0;
        sprite_G[k] = 0; sprite_hit_timer[k] = 0; sprite_wallcoll[k] = 0;
        sprite_z[k] = 0; sprite_health[k] = 0; sprite_F[k] = 0;
        sprite_x_recoil[k] = 0; sprite_y_recoil[k] = 0;
        sprite_A[k] = 0; sprite_B[k] = 0; sprite_C[k] = 0;
        sprite_unk2[k] = 0; sprite_subtype2[k] = 0;
        sprite_ignore_projectile[k] = 0; sprite_obj_prio[k] = 0;
        sprite_oam_flags[k] = 0; sprite_stunned[k] = 0;
        sprite_give_damage[k] = 0; sprite_unk3[k] = 0;
        sprite_unk4[k] = 0; sprite_unk5[k] = 0;
        sprite_unk1[k] = 0; sprite_I[k] = 0;
    }

    // --- OAM Allocation ---

    public static void Oam_ResetRegionBases()
    {
        for (int i = 0; i < 6; i++)
            oam_region_base[i] = kOam_ResetRegionBases[i];
    }

    public static byte Oam_AllocateFromRegionA(byte num) => Oam_GetBufferPosition(num, 0);
    public static byte Oam_AllocateFromRegionB(byte num) => Oam_GetBufferPosition(num, 2);
    public static byte Oam_AllocateFromRegionC(byte num) => Oam_GetBufferPosition(num, 4);
    public static byte Oam_AllocateFromRegionD(byte num) => Oam_GetBufferPosition(num, 6);
    public static byte Oam_AllocateFromRegionE(byte num) => Oam_GetBufferPosition(num, 8);
    public static byte Oam_AllocateFromRegionF(byte num) => Oam_GetBufferPosition(num, 10);

    // port: the game's entry a region ends before (0-5: A-F)
    private static byte OamRegionEnd(int region) => (byte)(kOamGetBufferPos_Tab0[region] >> 2);

    public static byte Oam_GetBufferPosition(byte num, byte y)
    {
        if (ExtSpriteSlots.OamScratch)
        {
            // port: an extra slot's object draws into the extended OAM (see ExtSpriteSlots.ExtOamBegin)
            int ps = ExtSpriteSlots.ScratchTake(num, OamRegionEnd(y >> 1));
            oam_ext_cur_ptr = (ushort)(0xa20 + (ps >> 2));
            oam_cur_ptr = (ushort)(0x800 + ps);
            return (byte)oam_cur_ptr;
        }
        y >>= 1;
        ushort p = oam_region_base[y], pstart = p;
        p += num;
        if (p >= kOamGetBufferPos_Tab0[y])
        {
            int j = oam_alloc_arr1[y]++ & 7;
            pstart = kOamGetBufferPos_Tab1[y * 8 + j];
            OamOverflow.Take(pstart, num, OamRegionEnd(y));   // port: a place others drew in (the option: No sprite limit)
        }
        else
        {
            oam_region_base[y] = p;
        }
        oam_ext_cur_ptr = (ushort)(0xa20 + (pstart >> 2));
        oam_cur_ptr = (ushort)(0x800 + pstart);
        return (byte)oam_cur_ptr;
    }

    // --- Sprite Execution ---

    private static readonly System.Collections.Generic.HashSet<byte> s_failedTypes = new();
    private static readonly byte[] s_oamBeforeDraw = new byte[0x200];

    public static void Sprite_ExecuteSingle(int k)
    {
        ItemOrigin.RunningSprite = k;   // port: where mods' items come from
        FarObjects.Begin(Sprite_GetX(k), Sprite_GetY(k));   // port: far from the console's screen, in a picture a mod's camera made larger
        int home = Partners.On ? Partners.BeginSprite(k) : 0;   // port: several players, with the nearest one
        SpriteAim.Begin(k);   // port: mods, an enemy after a companion of Link's
        try { RunSingle(k); }
        finally
        {
            SpriteAim.End();
            if (Partners.On) Partners.End(home);
            FarObjects.End();
        }
        ItemOrigin.RunningSprite = -1;
    }

    private static void RunSingle(int k)
    {
        if (k >= ExtSpriteSlots.First)
        {
            // Port: an extra slot's sprite draws into the extended OAM (see ExtSpriteSlots).
            if (sprite_state[k] != 0)
                ExtSpriteSlots.ExtOamBegin();
            Sprite_ExecuteSingleBody(k);
            ExtSpriteSlots.ExtOamEnd(k);
        }
        else
        {
            OamOverflow.Begin(1 + k);   // port
            Sprite_ExecuteSingleBody(k);
            OamOverflow.End();   // port
        }
    }

    private static void Sprite_ExecuteSingleBody(int k)
    {
        byte st = sprite_state[k];
        if (st != 0)
            Sprite_TimersAndOam(k);
        int oamStart = Oam.GetOamCurPtr(), oamBytes = ((sprite_flags2[k] & 0x1f) + 1) * 4;
        // Port customisation (wide view): a sprite far outside the visible picture would wrap around the 9-bit
        // OAM x and show up on the opposite side; its OAM entries are hidden (the C range never gets that far). Where it is as
        // it begins: most are drawn, then moved. Not a Swamola: its head is sent far away as it dives, its body, each piece tested
        // where it is, still has to follow it.
        bool far = st != 0 && k < ExtSpriteSlots.First && sprite_type[k] != 0xcf && (Oam.SpriteOffView((ushort)(Sprite_GetX(k) - BG2HOFS_copy2))
                || ViewReach.WholeScreen && ViewReach.PastCRange((short)(Sprite_GetX(k) - BG2HOFS_copy2), (short)(Sprite_GetY(k) - BG2VOFS_copy2)));
        bool watched = st != 0 && GameHost.Enemies.WatchesDrawing(k);   // port: a mod's look for this sprite
        if (watched)
            Array.Copy(Ram.g_ram, Oam.oam_buf, s_oamBeforeDraw, 0, s_oamBeforeDraw.Length);
        // Dispatch based on state
        // port: a sprite whose code reads past its tables where the original game never puts it (a game data's or a
        // mod's: a room's people outside their rooms) goes, instead of stopping the whole frame - and with it the
        // picture - every frame; the original game's sprites never get here
        try {
        switch (st)
        {
            case 0: Sprite_inactiveSprite(k); break;
            case 1: SpriteModule_Fall1(k); break;
            case 2: SpriteModule_Poof(k); break;
            case 3: SpriteModule_Drown(k); break;
            case 4: SpriteModule_Explode(k); break;
            case 5: SpriteModule_Fall2(k); break;
            case 6: SpriteModule_Die(k); break;
            case 7: SpriteModule_Burn(k); break;
            case 8: SpriteModule_Initialize(k); break;
            case 9: SpriteActive_Main(k); break;
            case 10: SpriteModule_Carried(k); break;
            case 11: SpriteModule_Stunned(k); break;
        }
        }
        catch (Exception e) when (e is IndexOutOfRangeException or ArgumentOutOfRangeException)
        {
            byte type = sprite_type[k];
            sprite_state[k] = 0;
            if (s_failedTypes.Add(type))
                Triforge.Diagnostics.GameLog.LogError($"sprite {type:X2} (slot {k}) taken away: its code fails here ({e.Message}) | room {dungeon_room_index:X}, area {overworld_screen_index:X}");
            return;
        }
        if (far)
            for (int a = oamStart; a < oamStart + oamBytes && a < Oam.oam_buf + 0x200; a += 4)
                Ram.g_ram[a + 1] = 0xf0;
        if (watched)
            GameHost.Enemies.SpriteDrawn(k, s_oamBeforeDraw);
    }

    public static void Sprite_inactiveSprite(int k)
    {
        if (player_is_indoors == 0)
            sprite_N_word[k] = 0xffff;
        else
            sprite_N[k] = 0xff;
    }

    public static void Sprite_TimersAndOam(int k)
    {
        Sprite_Get16BitCoords(k);
        byte num = (byte)(((sprite_flags2[k] & 0x1f) + 1) * 4);
        if (sort_sprites_setting != 0)
        {
            if (sprite_floor[k] != 0) Oam_AllocateFromRegionF(num);
            else Oam_AllocateFromRegionD(num);
        }
        else
        {
            Oam_AllocateFromRegionA(num);
        }
        if ((submodule_index | flag_unk1) == 0 && !DungBigRoom.Asleep(k))   // port: a boss that waits for Link (a mod's big room)
        {
            if (!GameHost.Enemies.IsHeld(k))   // port: held by a mod, only its hurting goes on
            {
                if (sprite_delay_main[k] != 0) sprite_delay_main[k]--;
                if (sprite_delay_aux1[k] != 0) sprite_delay_aux1[k]--;
                if (sprite_delay_aux2[k] != 0) sprite_delay_aux2[k]--;
                if (sprite_delay_aux3[k] != 0) sprite_delay_aux3[k]--;
            }

            byte timer = (byte)(sprite_hit_timer[k] & 0x7f);
            if (timer != 0)
            {
                if (sprite_state[k] >= 9)
                {
                    if (timer == 31) Sprite_HitTimer31(k);
                    else if (timer == 24) Sprite_MiniMoldorm_Recoil(k);
                }
                if (sprite_give_damage[k] < 251)
                    sprite_obj_prio[k] = (byte)(sprite_hit_timer[k] * 2 & 0xe);
                sprite_hit_timer[k]--;
            }
            else
            {
                sprite_hit_timer[k] = 0;
                sprite_obj_prio[k] = 0;
            }
            if (sprite_delay_aux4[k] != 0) sprite_delay_aux4[k]--;
        }
        ReadOnlySpan<byte> kSpritePrios = [0x20, 0x10, 0x30, 0x30];
        int floor = link_is_on_lower_level;
        if (floor != 3) floor = sprite_floor[k];
        sprite_obj_prio[k] = (byte)((sprite_obj_prio[k] & 0xcf) | kSpritePrios[floor]);
    }

    // --- Sprite Module Stubs ---
    // These will be fully implemented as the rest of the sprite system is ported.
    // For now they provide compilable entry points.

    // --- Additional lookup tables needed for ported functions ---
    private static readonly byte[] kSpriteFall_Tab1 = {
        13, 13, 13, 13, 13, 13, 13, 12, 12, 12, 12, 12, 3, 3, 3, 3,
        3, 2, 2, 2, 2, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0,
    };
    private static readonly byte[] kSpriteFall_Tab2 = {
        5, 5, 5, 5, 5, 5, 5, 4, 4, 4, 4, 4, 3, 3, 3, 3,
        3, 2, 2, 2, 2, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0,
    };
    private static readonly byte[] kSpriteFall_Tab3 = { 0xff, 0x3f, 0x1f, 0xf, 0xf, 7, 3, 1, 0xff, 0x3f, 0x1f, 0xf, 7, 3, 1, 0 };
    private static readonly sbyte[] kSpriteFall_Tab4 = { 0, 4, 8, 0 };
    private static readonly DrawMultipleData[] kSpriteDrawFall0Data = {
        new(0, 0, 0x0146, 2), new(0, 0, 0x0148, 2), new(0, 0, 0x014a, 2),
        new(4, 4, 0x014c, 0), new(4, 4, 0x00b7, 0), new(4, 4, 0x0080, 0),
        new(0, 0, 0x016c, 2), new(0, 0, 0x016e, 2), new(0, 0, 0x014e, 2),
        new(4, 4, 0x015c, 0), new(4, 4, 0x00b7, 0), new(4, 4, 0x0080, 0),
    };
    private static readonly sbyte[] kSpriteDrawFall1_X = {
        -4, 4, -4, 12, 0, 0, 0, 0, 0, 0, 0, 0, 4, 0, 0, 0,
        -4, 12, -4, 4, 0, 0, 0, 0, 0, 0, 0, 0, 4, 0, 0, 0,
        -4, 12, -4, 4, 0, 0, 0, 0, 0, 0, 0, 0, 4, 0, 0, 0,
        4, 0, 0, 0, 4, 0, 0, 0,
    };
    private static readonly sbyte[] kSpriteDrawFall1_Y = {
        -4, -4, 4, 12, 0, 0, 0, 0, 0, 0, 0, 0, 4, 0, 0, 0,
        -4, -4, 12, 4, 0, 0, 0, 0, 0, 0, 0, 0, 4, 0, 0, 0,
        -4, -4, 12, 4, 0, 0, 0, 0, 0, 0, 0, 0, 4, 0, 0, 0,
        4, 0, 0, 0, 4, 0, 0, 0,
    };
    private static readonly byte[] kSpriteDrawFall1_Char = {
        0xae, 0xa8, 0xa6, 0xaf, 0xaa, 0, 0, 0, 0xac, 0, 0, 0, 0xbe, 0, 0, 0,
        0xa8, 0xae, 0xaf, 0xa6, 0xaa, 0, 0, 0, 0xac, 0, 0, 0, 0xbe, 0, 0, 0,
        0xa6, 0xaf, 0xae, 0xa8, 0xaa, 0, 0, 0, 0xac, 0, 0, 0, 0xbe, 0, 0, 0,
        0xb6, 0, 0, 0, 0x80, 0, 0, 0,
    };
    private static readonly byte[] kSpriteDrawFall1_Flags = {
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0x40, 0x40, 0x40, 0x40, 0x40, 0, 0, 0, 0x40, 0, 0, 0, 0x40, 0, 0, 0,
        0x80, 0x80, 0x80, 0x80, 0x80, 0, 0, 0, 0x80, 0, 0, 0, 0x80, 0, 0, 0,
        1, 0, 0, 0, 1, 0, 0, 0,
    };
    private static readonly byte[] kSpriteDrawFall1_Ext = {
        0, 2, 2, 0, 2, 0, 0, 0, 2, 0, 0, 0, 0, 0, 0, 0,
        2, 0, 0, 2, 2, 0, 0, 0, 2, 0, 0, 0, 0, 0, 0, 0,
        2, 0, 0, 2, 2, 0, 0, 0, 2, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0,
    };
    private static readonly byte[] kSpriteFall_Char = { 0x83, 0x83, 0x83, 0x80, 0x80, 0x80, 0xb7, 0xb7 };
    private static readonly sbyte[] kSpriteDistress_X = { -3, 2, 7, 11 };
    private static readonly sbyte[] kSpriteDistress_Y = { -5, -7, -7, -5 };
    private static readonly sbyte[] kPerishOverlay_X = {
        0, 0, 0, 8, 0, 8, 0, 8, 8, 8, 0, 8, 0, 8, 0, 8,
        0, 8, 0, 8, 0, 8, 0, 8, -3, 11, -3, 11, -6, 14, -6, 14,
    };
    private static readonly sbyte[] kPerishOverlay_Y = {
        0, 0, 8, 8, 0, 0, 8, 8, 0, 0, 8, 8, 0, 0, 8, 8,
        0, 0, 8, 8, 0, 0, 8, 8, -3, -3, 11, 11, -6, -6, 14, 14,
    };
    private static readonly byte[] kPerishOverlay_Char = {
        0, 0xb9, 0, 0, 0xb4, 0xb5, 0xb5, 0xb4, 0xb9, 0, 0, 0, 0xb5, 0xb4, 0xb4, 0xb5,
        0xa8, 0xa8, 0xb8, 0xb8, 0xa8, 0xa8, 0xb8, 0xb8, 0xa9, 0xa9, 0xa9, 0xa9, 0x9b, 0x9b, 0x9b, 0x9b,
    };
    private static readonly byte[] kPerishOverlay_Flags = {
        4, 4, 4, 4, 4, 4, 0xc4, 0xc4, 0x44, 4, 4, 4, 0x44, 0x44, 0x84, 0x84,
        4, 0x44, 4, 0x44, 4, 0x44, 4, 0x44, 0x44, 4, 0xc4, 0x84, 4, 0x44, 0x84, 0xc4,
    };
    private static byte[] kSpawnSecretItems => VersionTables.Bytes("kSpawnSecretItems", kSpawnSecretItems_Own);
    private static readonly byte[] kSpawnSecretItems_Own = {
        0xd9, 0x3e, 0x79, 0xd9, 0xdc, 0xd8, 0xda, 0xe4, 0xe1, 0xdc, 0xd8, 0xdf, 0xe0, 0xb, 0x42, 0xd3,
        0x41, 0xd4, 0xd9, 0xe3, 0xd8, 0,
    };
    private static readonly byte[] kSpawnSecretItem_SpawnFlag = {
        0, 1, 1, 0, 0, 0, 0, 0, 0, 0, 3, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0,
    };
    private static readonly byte[] kSpawnSecretItem_XLo = {
        4, 0, 4, 4, 0, 4, 4, 4, 4, 0, 4, 4, 4, 0, 0, 0, 0, 0, 4, 0, 4, 4,
    };
    private static readonly byte[] kSpawnSecretItem_IgnoreProj = {
        1, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0, 1, 1, 1, 1,
    };
    private static readonly byte[] kSpawnSecretItem_ZVel = {
        16, 0, 0, 16, 0, 0, 16, 16, 16, 16, 0, 16, 10, 16, 0, 0, 0, 0, 16, 0, 0, 0,
    };
    private static readonly byte[] kHitTimer24StunValues = { 0x20, 0x80, 0, 0, 0xff };
    private static readonly byte[] kPikitDropItems = { 0xdc, 0xe1, 0xd9, 0xe6 };
    // port: the mirror's portal (sprite 0x6C) in the inverted world: its palette (Rom.py 0x0DB3C5, "vortex": 0xC4 ->
    // 0xC6) and its tile (0x06DB78, "residual portal": 0x24 -> 0x8B)
    public static void SetInvertedPortal(bool on)
    {
        kSpriteInit_Flags3[0x6c] = (byte)(on ? 0xc6 : 0xc4);
        kSprite_PrepAndDrawSingleLarge_Tab1[0x6c] = (byte)(on ? 0x8b : 0x24);
    }

    private static readonly byte[] kSprite_PrepAndDrawSingleLarge_Tab1 = {
        200, 0, 107, 0, 0, 0, 0, 0, 0, 203, 0, 8, 10, 11, 0, 0,
        13, 0, 0, 86, 0, 0, 15, 17, 0, 19, 0, 0, 0, 0, 20, 0,
        21, 27, 0, 42, 42, 248, 0, 182, 0, 0, 0, 170, 0, 0, 28, 0,
        0, 0, 0, 0, 0, 0, 0, 243, 243, 0, 187, 39, 0, 0, 66, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 15, 63, 0, 0, 0, 64, 64,
        68, 0, 0, 0, 0, 71, 70, 0, 0, 72, 74, 101, 101, 0, 0, 0,
        0, 0, 143, 0, 0, 76, 78, 78, 78, 78, 0, 48, 36, 50, 56, 60,
        129, 0, 82, 0, 0, 0, 0, 0, 0, 92, 0, 98, 94, 0, 0, 0,
        101, 102, 0, 0, 0, 0, 110, 14, 0, 59, 66, 0, 0, 117, 120, 123,
        0, 0, 207, 0, 132, 141, 141, 141, 141, 0, 148, 117, 160, 0, 0, 162,
        166, 0, 0, 0, 177, 0, 181, 0, 189, 0, 0, 0, 105, 0, 0, 0,
        0, 0, 92, 0, 214, 230, 0, 0, 0, 219, 218, 233, 0, 0, 190, 192,
        106, 0, 249, 215, 0, 0, 0, 216, 0, 0, 222, 227, 0, 0, 0, 235,
        0, 0, 0, 0, 0, 0, 244, 244, 29, 31, 31, 31, 32, 32, 32, 33,
        34, 35, 35, 37, 40, 106, 246, 41, 0, 0, 205, 206,
    };
    // Tab1 has 236 entries but is indexed by sprite_type up to 0xF2: the C reads past its end.
    // In the reference build (MSVC) Tab1 is padded with 4 zero bytes to 240 before Tab2.
    private static byte SingleLargeTab1(int i) =>
        i < 236 ? kSprite_PrepAndDrawSingleLarge_Tab1[i] : i < 240 ? (byte)0 : kSprite_PrepAndDrawSingleLarge_Tab2[i - 240];

    /// <summary>Port (modding): the first OAM char (with the name table bit as 0x100) and the palette a thin and tall
    /// pickup (a rupee) of that sprite type is drawn with, as Sprite_DrawThinAndTall draws it.</summary>
    internal static (int ch, int palette) ThinAndTallLook(int type)
    {
        int flags = kSpriteInit_Flags3[type] & 0xf;
        return (kSprite_PrepAndDrawSingleLarge_Tab2[SingleLargeTab1(type)] | (flags & 1) << 8, flags >> 1 & 7);
    }

    private static readonly byte[] kSprite_PrepAndDrawSingleLarge_Tab2 = {
        0xa0, 0xa2, 0xa0, 0xa2, 0x80, 0x82, 0x80, 0x82, 0xea, 0xec, 0x84, 0x4e, 0x61, 0xbd, 0x8c, 0x20,
        0x22, 0xc0, 0xc2, 0xe6, 0xe4, 0x82, 0xaa, 0x84, 0xac, 0x80, 0xa0, 0xca, 0xaf, 0x29, 0x39, 0xb,
        0x6e, 0x60, 0x62, 0x63, 0x4c, 0xea, 0xec, 0x24, 0x6b, 0x24, 0x22, 0x24, 0x26, 0x20, 0x30, 0x21,
        0x2a, 0x24, 0x86, 0x88, 0x8a, 0x8c, 0x8e, 0xa2, 0xa4, 0xa6, 0xa8, 0xaa, 0x84, 0x80, 0x82, 0x6e,
        0x40, 0x42, 0xe6, 0xe8, 0x80, 0x82, 0xc8, 0x8d, 0xe3, 0xe5, 0xc5, 0xe1, 4, 0x24, 0xe, 0x2e,
        0xc, 0xa, 0x9c, 0xc7, 0xb6, 0xb7, 0x60, 0x62, 0x64, 0x66, 0x68, 0x6a, 0xe4, 0xf4, 2, 2,
        0, 4, 0xc6, 0xcc, 0xce, 0x28, 0x84, 0x82, 0x80, 0xe5, 0x24, 0, 2, 4, 0xa0, 0xaa,
        0xa4, 0xa6, 0xac, 0xa2, 0xa8, 0xa6, 0x88, 0x86, 0x8e, 0xae, 0x8a, 0x42, 0x44, 0x42, 0x44, 0x64,
        0x66, 0xcc, 0xcc, 0xca, 0x87, 0x97, 0x8e, 0xae, 0xac, 0x8c, 0x8e, 0xaa, 0xac, 0xd2, 0xf3, 0x84,
        0xa2, 0x84, 0xa4, 0xe7, 0x8a, 0xa8, 0x8a, 0xa8, 0x88, 0xa0, 0xa4, 0xa2, 0xa6, 0xa6, 0xa6, 0xa6,
        0x7e, 0x7f, 0x8a, 0x88, 0x8c, 0xa6, 0x86, 0x8e, 0xac, 0x86, 0xbb, 0xac, 0xa9, 0xb9, 0xaa, 0xba,
        0xbc, 0x8a, 0x8e, 0x8a, 0x86, 0xa, 0xc2, 0xc4, 0xe2, 0xe4, 0xc6, 0xea, 0xec, 0xff, 0xe6, 0xc6,
        0xcc, 0xec, 0xce, 0xee, 0x4c, 0x6c, 0x4e, 0x6e, 0xc8, 0xc4, 0xc6, 0x88, 0x8c, 0x24, 0xe0, 0xae,
        0xc0, 0xc8, 0xc4, 0xc6, 0xe2, 0xe0, 0xee, 0xae, 0xa0, 0x80, 0xee, 0xc0, 0xc2, 0xbf, 0x8c, 0xaa,
        0x86, 0xa8, 0xa6, 0x2c, 0x28, 6, 0xdf, 0xcf, 0xa9, 0x46, 0x46, 0xea, 0xc0, 0xc2, 0xe0, 0xe8,
        0xe2, 0xe6, 0xe4, 0xb, 0x8e, 0xa0, 0xec, 0xea, 0xe9, 0x48, 0x58,
    };
    private static readonly byte[] kFlame_Gfx = {
        5, 4, 3, 1, 2, 0, 3, 0, 1, 2, 3, 0, 1, 2, 3, 0,
        1, 2, 3, 0, 1, 2, 3, 0, 1, 2, 3, 0, 1, 2, 3, 0,
    };

    private static readonly sbyte[] kSpriteHeld_Throw_Xvel_C = { 0, 0, -62, 63 };

    private static sbyte[] kSpriteHeld_Throw_Xvel => VersionTables.SBytes("kSpriteHeld_Throw_Xvel", kSpriteHeld_Throw_Xvel_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly sbyte[] kSpriteHeld_Throw_Yvel_C = { -62, 63, 0, 0 };
    private static sbyte[] kSpriteHeld_Throw_Yvel => VersionTables.SBytes("kSpriteHeld_Throw_Yvel", kSpriteHeld_Throw_Yvel_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly byte[] kSpriteHeld_Throw_Zvel = { 4, 4, 4, 4 };
    private static readonly byte[] kSpriteHeld_ZForFrame = { 3, 2, 1, 3, 2, 1 };
    private static readonly sbyte[] kSpriteHeld_X = { 0, 0, 0, 0, 0, 0, 0, 0, -13, -10, -5, 0, 13, 10, 5, 0 };
    private static readonly byte[] kSpriteHeld_Z = { 13, 14, 15, 16, 0, 10, 22, 16, 8, 11, 14, 16, 8, 11, 14, 16 };

    public static void SpriteModule_Fall1(int k)
    {
        if (sprite_delay_main[k] == 0)
        {
            sprite_state[k] = 0;
            Sprite_ManuallySetDeathFlagUW(k);
        }
        else
        {
            PrepOamCoordsRet info = default;
            if (Sprite_PrepOamCoordOrDoubleRet(k, ref info)) return;
            SpriteFall_Draw(k, ref info);
        }
    }

    private static readonly sbyte[] kSpritePoof_X = { -6, 10, 1, 13, -6, 10, 1, 13, -7, 4, -5, 6, -1, 1, -2, 0 };
    private static readonly sbyte[] kSpritePoof_Y = { -6, -4, 10, 9, -6, -4, 10, 9, -8, -10, 4, 3, -1, -2, 0, 1 };
    private static readonly byte[] kSpritePoof_Char = { 0x9b, 0x9b, 0x9b, 0x9b, 0xb3, 0xb3, 0xb3, 0xb3, 0x8a, 0x8a, 0x8a, 0x8a, 0x8a, 0x8a, 0x8a, 0x8a };
    private static readonly byte[] kSpritePoof_Flags = { 0x24, 0xa4, 0x24, 0xa4, 0xe4, 0x64, 0xa4, 0x24, 0x24, 0xe4, 0xe4, 0xe4, 0x24, 0xe4, 0xe4, 0xe4 };
    private static readonly byte[] kSpritePoof_Ext = { 0, 0, 0, 0, 0, 0, 0, 0, 2, 2, 2, 2, 2, 2, 2, 2 };
    public static void SpriteModule_Poof(int k)  // 86e393
    {
        // Frozen sprite pulverized by hammer
        if (sprite_delay_main[k] == 0)
        {
            if (sprite_type[k] == 0xd && sprite_head_dir[k] != 0)
            {
                // buzz blob?
                int bakx = Sprite_GetX(k);
                PrepareEnemyDrop(k, 0xd);
                Sprite_SetX(k, bakx);
                sprite_z_vel[k] = 0;
                sprite_ignore_projectile[k] = 0;
            }
            else
            {
                if (sprite_die_action[k] == 0)
                {
                    ForcePrizeDrop(k, 2, 2);
                }
                else
                {
                    Sprite_DoTheDeath(k);
                }
            }
        }
        else
        {
            PrepOamCoordsRet info = default;
            if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
                return;
            int oam = Oam.GetOamCurPtr();
            int j = ((sprite_delay_main[k] >> 1) & ~3) + 3;
            for (int i = 3; i >= 0; i--, j--, oam += 4)
            {
                Oam.SetOamPlain(oam, (byte)(kSpritePoof_X[j] + (byte)dungmap_var7), (byte)(kSpritePoof_Y[j] + (byte)(dungmap_var7 >> 8)),
                                kSpritePoof_Char[j], kSpritePoof_Flags[j], kSpritePoof_Ext[j]);
            }
            Sprite_CorrectOamEntries(k, 3, 0xff);
        }
    }

    public static void SpriteModule_Drown(int k)
    {
        DrawMultipleData[] kSpriteDrown_Dmd = {
            new(-7, -7, 0x0480, 0), new(14, -6, 0x0483, 0),
            new(-6, -6, 0x04cf, 0), new(13, -5, 0x04df, 0),
            new(-4, -4, 0x04ae, 0), new(12, -4, 0x44af, 0),
            new(0, 0, 0x04e7, 2), new(0, 0, 0x04e7, 2),
        };
        ReadOnlySpan<byte> kSpriteDrown_Oam_Flags = [0, 0x40, 0xc0, 0x80];
        ReadOnlySpan<byte> kSpriteDrown_Oam_Char = [0xc0, 0xc0, 0xc0, 0xc0, 0xcd, 0xcd, 0xcd, 0xcb, 0xcb, 0xcb, 0xcb];

        if (sprite_ai_state[k] != 0)
        {
            if (sprite_A[k] == 6) Oam_AllocateFromRegionC(8);
            sprite_flags3[k] ^= 16;
            SpriteDraw_SingleLarge(k);
            int j = sprite_delay_main[k];
            if (j == 1) sprite_state[k] = 0;
            if (j != 0)
            {
                int idx = j >> 1;
                Ram.g_ram[oam_cur_ptr + 2] = kSpriteDrown_Oam_Char[idx];
                Ram.g_ram[oam_cur_ptr + 3] = 0x24;
                return;
            }
            Ram.g_ram[oam_cur_ptr + 2] = 0x8a;
            Ram.g_ram[oam_cur_ptr + 3] = (byte)(kSpriteDrown_Oam_Flags[sprite_subtype2[k] >> 2 & 3] | 0x24);
            if (Sprite_ReturnIfPaused(k)) return;
            sprite_subtype2[k]++;
            Sprite_MoveXY(k);
            Sprite_MoveZ(k);
            sprite_z_vel[k] -= 2;
            if (Sign8(sprite_z[k]))
            {
                sprite_z[k] = 0;
                sprite_delay_main[k] = 18;
                sprite_flags3[k] &= unchecked((byte)~0x10);
            }
        }
        else
        {
            if (Sprite_ReturnIfPaused(k)) return;
            if ((frame_counter & 1) == 0) sprite_delay_main[k]++;
            sprite_oam_flags[k] = 0;
            sprite_hit_timer[k] = 0;
            if (sprite_delay_main[k] == 0) sprite_state[k] = 0;
            int srcOff = (sprite_delay_main[k] << 1 & 0xf8) >> 2;
            Sprite_DrawMultiple(k, kSpriteDrown_Dmd, srcOff, 2);
        }
    }

    public static void SpriteModule_Explode(int k)
    {
        DrawMultipleData[] kSpriteExplode_Dmd = {
            new(0, 0, 0x0060, 2), new(0, 0, 0x0060, 2), new(0, 0, 0x0060, 2), new(0, 0, 0x0060, 2),
            new(-5, -5, 0x0062, 2), new(5, -5, 0x4062, 2), new(-5, 5, 0x8062, 2), new(5, 5, 0xc062, 2),
            new(-8, -8, 0x0062, 2), new(8, -8, 0x4062, 2), new(-8, 8, 0x8062, 2), new(8, 8, 0xc062, 2),
            new(-8, -8, 0x0064, 2), new(8, -8, 0x4064, 2), new(-8, 8, 0x8064, 2), new(8, 8, 0xc064, 2),
            new(-8, -8, 0x0066, 2), new(8, -8, 0x4066, 2), new(-8, 8, 0x8066, 2), new(8, 8, 0xc066, 2),
            new(-8, -8, 0x0068, 2), new(8, -8, 0x0068, 2), new(-8, 8, 0x0068, 2), new(8, 8, 0x0068, 2),
            new(-8, -8, 0x006a, 2), new(8, -8, 0x406a, 2), new(-8, 8, 0x806a, 2), new(8, 8, 0xc06a, 2),
            new(-8, -8, 0x004e, 2), new(8, -8, 0x404e, 2), new(-8, 8, 0x804e, 2), new(8, 8, 0xc04e, 2),
        };

        if (sprite_A[k] != 0)
        {
            if (sprite_delay_main[k] == 0)
            {
                sprite_state[k] = 0;
                for (int j = ExtSpriteSlots.Last; j >= 0; j--)   // port: the sprites of the extra slots too (15 with none)
                    if (sprite_state[j] == 4) return;
                load_chr_halfslot_even_odd = 1;
                if (!Sprite_CheckIfBossScreenIsClear(k)) flag_block_link_menu = 0;
            }
            else
            {
                int srcOff = ((sprite_delay_main[k] >> 2) ^ 7) * 4;
                Sprite_DrawMultiple(k, kSpriteExplode_Dmd, srcOff, 4);
            }
            return;
        }
        sprite_floor[k] = 2;
        if (sprite_delay_main[k] == 32)
        {
            sprite_state[k] = 0;
            flag_is_link_immobilized = 0;
            if (player_near_pit_state != 2 && (Sprite_CheckIfBossScreenIsClear(k) || ParallelWorlds.Of123 && (byte)dungeon_room_index == 0xa4))   // (09:EE2B)
            {
                if (sprite_type[k] >= 0xd6) music_control = 0x13;
                else if (sprite_type[k] == 0x7a) PrepareDungeonExitFromBossFight();
                else { SpriteExplode_SpawnEA(k); return; }
            }
        }
        if (sprite_delay_main[k] >= 64 && (sprite_delay_main[k] >= 0x70 || (sprite_delay_main[k] & 1) == 0))
            SpriteActive_Main(k);
        byte type = sprite_type[k];
        if (sprite_delay_main[k] >= 0xc0) return;
        if ((sprite_delay_main[k] & 3) == 0) Misc.SpriteSfx_QueueSfx2WithPan(k, 0xc);
        if ((sprite_delay_main[k] & ((type == 0x92) ? 3 : 7)) != 0) return;
        ReadOnlySpan<sbyte> kSpriteExplode_RandomXY = [0, 4, 8, 12, -4, -8, -12, 0, 0, 8, 16, 24, -24, -16, -8, 0];
        int jj = Sprite_SpawnDynamically(k, 0x1c, out SpriteSpawnInfo info);
        if (jj >= 0)
        {
            load_chr_halfslot_even_odd = 11;
            sprite_state[jj] = 4;
            sprite_flags2[jj] = 3;
            sprite_oam_flags[jj] = 0xc;
            int xoff = kSpriteExplode_RandomXY[(Misc.GetRandomNumber() & 7) | ((type == 0x92) ? 8 : 0)];
            int yoff = kSpriteExplode_RandomXY[(Misc.GetRandomNumber() & 7) | ((type == 0x92) ? 8 : 0)];
            Sprite_SetX(jj, info.r0_x + xoff);
            Sprite_SetY(jj, info.r2_y + yoff - info.r4_z);
            sprite_delay_main[jj] = 31;
            sprite_A[jj] = 31;
        }
    }

    public static void SpriteModule_Fall2(int k)
    {
        byte delay = sprite_delay_main[k];
        if (delay == 0) { sprite_state[k] = 0; Sprite_ManuallySetDeathFlagUW(k); return; }
        if (delay >= 0x40)
        {
            if (sprite_oam_flags[k] != 5)
            {
                if ((delay & 7 | submodule_index | flag_unk1) == 0) Misc.SpriteSfx_QueueSfx3WithPan(k, 0x31);
                SpriteActive_Main(k);
                PrepOamCoordsRet info = default;
                if (Sprite_PrepOamCoordOrDoubleRet(k, ref info)) return;
                Sprite_DrawDistress_custom(info.x, (ushort)(info.y - 8), (byte)(delay + 20));
                return;
            }
            sprite_delay_main[k] = delay = 63;
        }
        if (delay == 61) Misc.SpriteSfx_QueueSfx2WithPan(k, 0x20);
        int j = delay >> 1;
        if (sprite_type[k] == 0x26 || sprite_type[k] == 0x13)
        {
            sprite_graphics[k] = kSpriteFall_Tab2[j];
            SpriteDraw_FallingHelmaBeetle(k);
        }
        else
        {
            byte t = kSpriteFall_Tab1[j];
            if (t < 12) t = (byte)(t + kSpriteFall_Tab4[sprite_D[k]]);
            sprite_graphics[k] = t;
            SpriteDraw_FallingHumanoid(k);
        }
        if ((frame_counter & kSpriteFall_Tab3[sprite_delay_main[k] >> 3] | submodule_index) != 0) return;
        Sprite_CheckTileProperty(k, 0x68);
        if (sprite_tiletype != 0x20) { sprite_y_recoil[k] = 0; sprite_x_recoil[k] = 0; }
        sprite_y_vel[k] = (byte)((sbyte)sprite_y_recoil[k] >> 2);
        sprite_x_vel[k] = (byte)((sbyte)sprite_x_recoil[k] >> 2);
        Sprite_MoveXY(k);
    }

    public static void SpriteModule_Die(int k) { SpriteDeath_MainEx(k, false); }

    public static void SpriteModule_Burn(int k)
    {
        sprite_hit_timer[k] = 0;
        int j = sprite_delay_main[k] - 1;
        if (j == 0) { Sprite_DoTheDeath(k); return; }
        byte bak = sprite_graphics[k];
        byte bak1 = sprite_oam_flags[k];
        sprite_graphics[k] = kFlame_Gfx[j >> 3];
        sprite_oam_flags[k] = 3;
        Flame_Draw(k);
        sprite_oam_flags[k] = bak1;
        sprite_graphics[k] = bak;
        oam_cur_ptr += 8;
        oam_ext_cur_ptr += 2;
        if (sprite_delay_main[k] >= 0x10)
        {
            byte bak2 = sprite_flags2[k];
            sprite_flags2[k] -= 2;
            SpriteActive_Main(k);
            sprite_flags2[k] = bak2;
        }
    }

    public static void SpriteModule_Initialize(int k)
    {
        // C reference (sprite_main.c line 7236):
        //   SpritePrep_LoadProperties(k);
        //   sprite_state[k]++;            // 8 -> 9 (active)
        //   kSpritePrep_Main[sprite_type[k]](k);
        SpriteMakers.Starts(k);   // port: put there by the game or a mod
        GameHost.Enemies.SpriteStarts(k, false);   // port: a game data's variant, by where it was put
        if (GameHost.Enemies.IsRemoved(k)) { if (sprite_state[k] == 8) sprite_state[k] = 0; return; }   // port: mods take a game sprite away (Game.Story.RemoveNpc); one already started in another slot (a boss moved) kept
        SpritePrep_LoadProperties(k);
        sprite_state[k]++;  // transition from state 8 (init) to state 9 (active)
        SpritePrep.DispatchPrep(k);
        GameHost.Enemies.SpriteStarts(k, true);
    }
    public static void SpriteActive_Main(int k) { SpriteMain.SpriteActive_Main(k); }

    public static void SpriteModule_Carried(int k)
    {
        sprite_room[k] = (byte)overworld_area_index;
        if (sprite_unk3[k] != 3)
        {
            if (sprite_delay_main[k] == 0)
            {
                sprite_delay_main[k] = (byte)((sprite_C[k] == 6) ? 8 : 4);
                sprite_unk3[k]++;
            }
        }
        else
        {
            sprite_flags3[k] &= unchecked((byte)~0x10);
        }
        byte t = (byte)(sprite_delay_aux4[k] - 1);
        byte r0 = (byte)(t < 63 && (t & 2) != 0 ? 1 : 0);
        int jj = link_direction_facing * 2 + sprite_unk3[k];
        int t0 = (byte)link_x_coord + (byte)kSpriteHeld_X[jj];
        int t1 = (byte)t0 + ((t0 >> 8) & 1) + r0;
        int t2 = (byte)(link_x_coord >> 8) + ((t1 >> 8) & 1) + ((t0 >> 8) & 1) + (byte)(((sbyte)kSpriteHeld_X[jj]) >> 8);
        sprite_x_lo[k] = (byte)t1;
        sprite_x_hi[k] = (byte)t2;
        sprite_z[k] = kSpriteHeld_Z[jj];
        int an = link_animation_steps < 6 ? link_animation_steps : 0;
        ushort z = (ushort)(link_z_coord + 1 + kSpriteHeld_ZForFrame[an]);
        Sprite_SetY(k, link_y_coord + 8 - z);
        sprite_floor[k] = GameCode.Has(CodeDifference.CarriedSpriteWholeLayer) ? link_is_on_lower_level : (byte)(link_is_on_lower_level & 1);
        // Port-only enhancement (off by default, not in zelda3): draw the held object above high-priority BG tiles.
        if ((Features.enhanced_features0 & Features.kFeatures0_CarriedObjectsOnTop) != 0)
            sprite_obj_prio[k] |= 0x30;
        CarriedSprite_CheckForThrow(k);
        Sprite_Get16BitCoords(k);
        if (sprite_unk4[k] != 11)
        {
            SpriteActive_Main(k);
            if (sprite_delay_aux4[k] == 1)
            {
                sprite_state[k] = 9;
                sprite_B[k] = 0;
                sprite_delay_aux4[k] = 96;
                sprite_z_vel[k] = 32;
                sprite_flags3[k] |= 0x10;
                link_picking_throw_state = 2;
            }
        }
        else
        {
            SpriteStunned_Main_Func1(k);
        }
    }

    public static void SpriteModule_Stunned(int k) { SpriteStunned_MainEx(k, false); }

    public static void Sprite_HitTimer31(int k)
    {
        if (sprite_type[k] != 0x7a || is_in_dark_world != 0) return;
        if (sprite_health[k] <= sprite_give_damage[k])
        {
            dialogue_message_index = 0x140;
            Sprite_ShowMessageMinimal();
        }
    }

    public static void Sprite_MiniMoldorm_Recoil(int k)
    {
        if (sprite_state[k] < 9) return;
        tmp_counter = sprite_state[k];
        byte dmg = sprite_give_damage[k];
        if (dmg == 253)
        {
            sprite_give_damage[k] = 0;
            Misc.SpriteSfx_QueueSfx3WithPan(k, 9);
            sprite_state[k] = 7;
            sprite_delay_main[k] = 0x70;
            sprite_flags2[k] += 2;
            sprite_give_damage[k] = 0;
            return;
        }
        if (dmg >= 251)
        {
            sprite_give_damage[k] = 0;
            if (sprite_state[k] == 11) return;
            sprite_unk5[k] = (byte)((dmg == 254) ? 1 : 0);
            if (sprite_unk5[k] != 0)
            {
                sprite_defl_bits[k] |= 8;
                sprite_flags5[k] &= 0x7f;
                Misc.SpriteSfx_QueueSfx2WithPan(k, 15);
                sprite_z_vel[k] = 24;
                sprite_bump_damage[k] &= 0x7f;
                Sprite_ZeroVelocity_XY(k);
            }
            sprite_state[k] = 11;
            sprite_delay_main[k] = 64;
            sprite_stunned[k] = kHitTimer24StunValues[(byte)(dmg + 5)];
            if (sprite_type[k] == 0x23) sprite_type[k] = 0x24;
            return;
        }
        SpriteAim.End();   // port: what a mod does with a blow goes by where Link is
        sprite_give_damage[k] = GameHost.Enemies.DamageTo(k, sprite_give_damage[k]);   // port: a mod may change it
        int tt = sprite_health[k] - sprite_give_damage[k];
        sprite_health[k] = (byte)tt;
        sprite_give_damage[k] = 0;
        if (tt > 0) return;
        Sprite_OutOfHealth(k);
    }

    // C: the rest of Sprite_MiniMoldorm_Recoil (apart for Sprite_EndBoss)
    private static void Sprite_OutOfHealth(int k)
    {
        if (sprite_die_action[k] == 0)
        {
            if (sprite_state[k] == 11) sprite_die_action[k] = 3;
            if (sprite_unk1[k] != 0) { sprite_unk1[k] = 0; sprite_flags5[k] = 0; }
        }
        byte type = sprite_type[k];
        if (type != 0x1b) Misc.SpriteSfx_QueueSfx3WithPan(k, 9);
        if (type == 0x40) Set_save_ow_event_info(OpenWorld.AreaOf(k), (byte)(Get_save_ow_event_info(OpenWorld.AreaOf(k)) | 0x40));
        else if (type == 0xec) { if (sprite_C[k] == 2) ThrowableScenery_TransmuteToDebris(k); return; }
        GameHost.Events.OnSpriteKilled(k);   // port: the layers above told
        if (sprite_state[k] == 10) { link_state_bits = 0; link_picking_throw_state = 0; }
        sprite_state[k] = 6;
        if (type == 0xc) { Sprite_Func3(k); }
        else if (type == 0x92) { Sprite_KillFriends(); sprite_delay_main[k] = 255; goto out_common; }
        else if (type == 0xcb) { sprite_ai_state[k] = 128; sprite_delay_main[k] = 128; sprite_state[k] = 9; goto out_common; }
        else if (type == 0xcc || type == 0xcd) { sprite_ai_state[k] = 128; sprite_delay_main[k] = 96; sprite_state[k] = 9; goto out_common; }
        else if (type == 0x53) { sprite_delay_main[k] = 35; sprite_hit_timer[k] = 0; goto out_common2; }
        else if (type == 0x54) { sprite_ai_state[k] = 5; sprite_delay_main[k] = 0xc0; sprite_hit_timer[k] = 0xc0; goto out_common; }
        else if (type == 0x9) { sprite_ai_state[k] = 3; sprite_delay_aux4[k] = 160; sprite_state[k] = 9; goto out_common; }
        else if (type == 0x7a)
        {
            Sprite_KillFriends(); sprite_state[k] = 9; sprite_ignore_projectile[k] = 9;
            if (is_in_dark_world == 0) { sprite_ai_state[k] = 10; sprite_delay_main[k] = 255; sprite_z_vel[k] = 32; }
            else { sprite_delay_main[k] = 255; sprite_ai_state[k] = 8; sprite_ai_state[1] = 9; sprite_ai_state[2] = 9; sprite_graphics[1] = 0; sprite_graphics[2] = 0; }
            goto out_common;
        }
        else if (type == 0x23 && sprite_C[k] == 0) { sprite_ai_state[k] = 2; sprite_delay_main[k] = 32; sprite_state[k] = 9; sprite_hit_timer[k] = 0; }
        else if (type == 0xf) { sprite_hit_timer[k] = 0; sprite_delay_main[k] = 15; }
        else if ((sprite_flags[k] & 2) == 0)
        {
            sprite_delay_main[k] = (byte)((sprite_hit_timer[k] & 0x80) != 0 ? 31 : 15);
            sprite_flags2[k] += 4;
            if (tmp_counter == 11) sprite_flags5[k] = 1;
        }
        else
        {
            if (type != 0xa2) Sprite_KillFriends();
            sprite_state[k] = 4; sprite_A[k] = 0; sprite_delay_main[k] = 255; sprite_hit_timer[k] = 255;
            goto out_common;
        }
        return;
    out_common:
        flag_block_link_menu++;
    out_common2:
        sound_effect_2 = 0;
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x22);
    }

    // --- Spawn Functions ---

    public static int Sprite_SpawnDynamically(int k, byte what, out SpriteSpawnInfo info) =>
        Sprite_SpawnDynamicallyEx(k, what, out info, 15);

    public static int Sprite_SpawnDynamicallyEx(int k, byte what, out SpriteSpawnInfo info, int j)
    {
        info = default;
        int last = j;
        do
        {
            if (sprite_state[j] == 0)
            {
                DungBigRoom.Spawned(j);   // port: a mod's big room: of the part of the sprite that makes it
                SetUpSpawned(j, k, what, ref info);
                break;
            }
        } while (--j >= 0);
        if (j < 0 && last >= 10 && (j = DungBigRoom.AllocBeyond16()) >= 0)
            SetUpSpawned(j, k, what, ref info);   // port: a big room's sixteen places taken (what asks for the first few, a boss, needs those)
        return j;
    }

    private static void SetUpSpawned(int j, int k, byte what, ref SpriteSpawnInfo info)
    {
        sprite_type[j] = what;
        sprite_state[j] = 9;
        info.r0_x = Sprite_GetX(k);
        info.r2_y = Sprite_GetY(k);
        info.r4_z = sprite_z[k];
        info.r5_overlord_x = (ushort)(overlord_x_lo[k] | (overlord_x_hi[k] << 8));
        info.r7_overlord_y = (ushort)(overlord_y_lo[k] | (overlord_y_hi[k] << 8));
        SpritePrep_LoadProperties(j);
        if (player_is_indoors == 0)
            sprite_N_word[j] = 0xffff;
        else
            sprite_N[j] = 0xff;
        sprite_floor[j] = sprite_floor[k];
        sprite_D[j] = sprite_D[k];
        sprite_die_action[j] = 0;
        sprite_subtype[j] = 0;
        SpriteMakers.Set(j, k);   // port: who made it (mods)
        RoomPictures.Spawned(j, k);
    }

    public static void Sprite_SetSpawnedCoordinates(int k, ref SpriteSpawnInfo info)
    {
        sprite_x_lo[k] = (byte)info.r0_x;
        sprite_x_hi[k] = (byte)(info.r0_x >> 8);
        sprite_y_lo[k] = (byte)info.r2_y;
        sprite_y_hi[k] = (byte)(info.r2_y >> 8);
        sprite_z[k] = info.r4_z;
    }

    // --- Disable / Reset ---

    public static void Sprite_ResetAll()
    {
        Sprite_DisableAll();
        Sprite_ResetAll_noDisable();
    }

    public static void Sprite_DisableAll()
    {
        for (int k = 15; k >= 0; k--)
        {
            if (sprite_state[k] != 0 && (player_is_indoors != 0 || sprite_type[k] != 0x6c))
                sprite_state[k] = 0;
        }
        for (int k = ExtSpriteSlots.First; k < ExtSpriteSlots.First + ExtSpriteSlots.Count; k++)
            sprite_state[k] = 0;   // port: the mods' sprites go with the game's
        for (int k = 9; k >= 0; k--)
            ancilla_type[k] = 0;
        RoomPictures.Clear();
        ExtAncillaSlots.Clear();   // port: the extra ancilla and garnish slots go with the game's
        flag_is_ancilla_to_pick_up = 0;
        sprite_limit_instance = 0;
        byte_7E0B9B = 0;
        byte_7E0B88 = 0;
        archery_game_arrows_left = 0;
        garnish_active = 0;
        byte_7E0B9E = 0;
        activate_bomb_trap_overlord = 0;
        intro_times_pal_flash = 0;
        byte_7E0FF8 = 0;
        byte_7E0FFB = 0;
        flag_block_link_menu = 0;
        byte_7E0FFD = 0;
        byte_7E0FC6 = 0;
        is_archer_or_shovel_game = 0;
        for (int k = 7; k >= 0; k--)
            overlord_type[k] = 0;
        for (int k = 29; k >= 0; k--)
            garnish_type[k] = 0;
    }

    private static void Sprite_ResetAll_noDisable()
    {
        byte_7E0FDD = 0;
        sprite_alert_flag = 0;
        byte_7E0FFD = 0;
        byte_7E02F0 = 0;
        byte_7E0FC6 = 0;
        sprite_limit_instance = 0;
        sort_sprites_setting = 0;
        if (follower_indicator != 13)
            super_bomb_indicator_unk2 = 0xfe;
        // memset sprite_where_in_room (0x1000 bytes)
        Array.Clear(Ram.g_ram, 0x1DF80, 0x1000);
        sprite_where_in_room.Ext.Clear();   // port: the mods' rooms past the table
        OwBigArea.ResetSprites();   // port: the sprites of a mod's area of any size (kept outside WRAM)
        // memset overworld_sprite_was_loaded (0x200 bytes)
        Array.Clear(Ram.g_ram, 0x1EF80, 0x200);
        // memset dungeon_room_history to 0xff (8 bytes)
        for (int i = 0; i < 8; i++)
            Ram.g_ram[0xB80 + i] = 0xff;
    }

    // --- Screen Clear Checks ---

    public static bool Sprite_CheckIfScreenIsClear()
    {
        if (DungBigRoom.OwnEnemiesOnly) return DungBigRoom.IsCleared(DungBigRoom.PartAsking, true);   // port: by a mod's big room's rules
        for (int i = 15; i >= 0; i--)
        {
            if (sprite_state[i] != 0 && (sprite_flags4[i] & 0x40) == 0)
            {
                ushort x = (ushort)(Sprite_GetX(i) - FarObjects.ViewX);   // port: where the view stands, also while a sprite far from it asks
                ushort y = (ushort)(Sprite_GetY(i) - FarObjects.ViewY);
                if (x < 256 && y < 256) return false;
            }
        }
        if (DungBigRoom.Active && !DungBigRoom.ExtSlotsClear(true)) return false;   // port: a big room's other parts
        return Sprite_CheckIfOverlordsClear();
    }

    public static bool Sprite_CheckIfRoomIsClear()
    {
        if (DungBigRoom.OwnEnemiesOnly) return DungBigRoom.IsCleared(DungBigRoom.PartAsking);   // port: by a mod's big room's rules
        for (int i = 15; i >= 0; i--)
        {
            if (sprite_state[i] != 0 && (sprite_flags4[i] & 0x40) == 0)
                return false;
        }
        if (DungBigRoom.Active && !DungBigRoom.ExtSlotsClear(false)) return false;   // port: a big room's other parts
        return Sprite_CheckIfOverlordsClear();
    }

    public static bool Sprite_CheckIfOverlordsClear()
    {
        for (int i = 7; i >= 0; i--)
        {
            if (overlord_type[i] == 0x14 || overlord_type[i] == 0x18)
                return false;
        }
        return !DungBigRoom.Active || DungBigRoom.WaitingClear();   // port: a big room's that wait for a place
    }

    // --- Hitbox Functions ---

    public static void Sprite_SetupHitBox(int k, ref SpriteHitBox hb)
    {
        hb.own = null;
        if (Sign8(sprite_z[k])) { hb.r10_spr_xhi = 0x80; return; }
        int i = sprite_flags4[k] & 0x1f;
        int t = sprite_x_lo[k] + (byte)kSpriteHitbox_XLo[i];
        hb.r4_spr_xlo = (byte)t;
        t = sprite_x_hi[k] + (byte)kSpriteHitbox_XHi[i] + (t >> 8);
        hb.r10_spr_xhi = (byte)t;
        t = sprite_y_lo[k] + (byte)kSpriteHitbox_YLo[i];
        int u = t >> 8;
        t = (t & 0xff) - sprite_z[k];
        hb.r5_spr_ylo = (byte)t;
        int tt = sprite_y_hi[k] - (t < 0 ? 1 : 0);
        hb.r11_spr_yhi = (byte)(tt + u + (byte)kSpriteHitbox_YHi[i]);
        hb.r6_spr_xsize = kSpriteHitbox_XSize[i];
        hb.r7_spr_ysize = kSpriteHitbox_YSize[i];
        if (GameHost.Enemies.BodyOf(k) is { } body)
            ExtSpriteSize.OwnHitBox(k, ref hb, body);   // port: a mod's body for this sprite
        else if (GameHost.Enemies.HitBoxScale(k) is var s && s != 1000)
            ExtSpriteSize.ScaleHitBox(k, ref hb, s);   // port: a mod's size for this sprite
    }

    public static bool CheckIfHitBoxesOverlap(ref SpriteHitBox hb)
    {
        if (hb.r8_xhi == 0x80 || hb.r10_spr_xhi == 0x80) return false;
        if (hb.own != null) return ExtSpriteSize.Overlaps(hb);   // port
        int t = hb.r5_spr_ylo - hb.r1_ylo;
        byte r15 = (byte)(t + hb.r7_spr_ysize);
        byte r12 = (byte)(hb.r11_spr_yhi - hb.r9_yhi - (t < 0 ? 1 : 0));
        t = r12 + (((t & 0xff) + 0x80) >> 8);
        if ((t & 0xff) != 0) return t >= 0x100;
        if ((byte)(hb.r3 + hb.r7_spr_ysize) < r15) return false;
        t = hb.r4_spr_xlo - hb.r0_xlo;
        r15 = (byte)(t + hb.r6_spr_xsize);
        r12 = (byte)(hb.r10_spr_xhi - hb.r8_xhi - (t < 0 ? 1 : 0));
        t = r12 + (((t & 0xff) + 0x80) >> 8);
        if ((t & 0xff) != 0) return t >= 0x100;
        if ((byte)(hb.r2 + hb.r6_spr_xsize) < r15) return false;
        return true;
    }

    public static void Link_SetupHitBox(ref SpriteHitBox hb)
    {
        hb.r3 = hb.r2 = 8;
        ushort x = (ushort)(SpriteAim.LinkX + 4);
        hb.r0_xlo = (byte)x; hb.r8_xhi = (byte)(x >> 8);
        ushort y = (ushort)(SpriteAim.LinkY + 8);
        hb.r1_ylo = (byte)y; hb.r9_yhi = (byte)(y >> 8);
    }

    // --- Garnish Functions ---

    public static ushort Garnish_GetX(int k) => (ushort)(garnish_x_lo[k] | (garnish_x_hi[k] << 8));
    public static ushort Garnish_GetY(int k) => (ushort)(garnish_y_lo[k] | (garnish_y_hi[k] << 8));

    public static void Garnish_SetX(int k, int x) { garnish_x_lo[k] = (byte)x; garnish_x_hi[k] = (byte)(x >> 8); }
    public static void Garnish_SetY(int k, int y) { garnish_y_lo[k] = (byte)y; garnish_y_hi[k] = (byte)(y >> 8); }

    public static void Garnish_ExecuteUpperSlots()
    {
        HandleScreenFlash_stub();
        if (garnish_active != 0)
        {
            for (int i = 29; i >= 15; i--)
                Garnish_ExecuteSingle(i);
            // port: the extra garnish slots a mod allowed (Game.Limits.MaxGarnish), drawn into the extended OAM
            for (int i = ExtAncillaSlots.Garnish.First; i < ExtAncillaSlots.Garnish.End; i++)
            {
                if (garnish_type[i] == 0)
                    continue;
                ExtSpriteSlots.ExtOamBegin();
                Garnish_ExecuteSingle(i);
                ExtSpriteSlots.ExtOamEnd();
            }
        }
    }

    public static void Garnish_ExecuteLowerSlots()
    {
        if (garnish_active != 0)
        {
            for (int i = 14; i >= 0; i--)
                Garnish_ExecuteSingle(i);
        }
    }


    // --- Proximity Activation ---

    public static void Sprite_ProximityActivation()
    {
        if (submodule_index != 0)
        {
            Sprite_ActivateWhenProximal();
            Sprite_ActivateWhenProximalBig();
        }
        else
        {
            if ((spr_ranged_based_toggler & 1) == 0)
                Sprite_ActivateWhenProximal();
            if ((spr_ranged_based_toggler & 1) != 0)
                Sprite_ActivateWhenProximalBig();
            spr_ranged_based_toggler++;
        }
    }

    public static void Sprite_ActivateWhenProximal()
    {
        if (byte_7E069E[1] != 0)
        {
            int xt = (enhanced_features0 & Features.kFeatures0_ExtendScreen64) != 0 ? 0x40 : 0;
            ViewReach.Widen(xt, out int xl, out int xr);  // port: activate just outside the visible view
            ushort x = (ushort)(BG2HOFS_copy2 + (Sign8(byte_7E069E[1]) ? -0x10 - xl : 0x110 + xr));
            ushort y = (ushort)(BG2VOFS_copy2 - 0x30 - ViewReach.Top);
            for (int i = 21; i >= 0; i--, y += 16)
                Sprite_Overworld_ProximityMotivatedLoad(x, y);
        }
    }

    public static void Sprite_ActivateWhenProximalBig()
    {
        if (byte_7E069E[0] != 0)
        {
            int xt = (enhanced_features0 & Features.kFeatures0_ExtendScreen64) != 0 ? 0x40 : 0;
            ViewReach.Widen(xt, out int xl, out int xr);  // port: activate just outside the visible view
            ushort x = (ushort)(BG2HOFS_copy2 - 0x30 - xl);
            ushort y = (ushort)(BG2VOFS_copy2 + (Sign8(byte_7E069E[0]) ? -0x10 - ViewReach.Top : 0x110 + ViewReach.Bottom));
            for (int i = 21 + ((xl + xr) >> 4); i >= 0; i--, x += 16)
                Sprite_Overworld_ProximityMotivatedLoad(x, y);
        }
    }

    // --- Cached Sprites ---

    public static void ExecuteCachedSprites()
    {
        if (player_is_indoors == 0 || submodule_index == 0 || submodule_index == 14 || Ram.g_ram[0xFFA] == 0)
        {
            Ram.g_ram[0xFFA] = 0; // alt_sprites_flag
            return;
        }
        for (int i = 15; i >= 0; i--)
        {
            cur_object_index = (byte)i;
            if (alt_sprite_state[i] != 0)
                UncacheAndExecuteSprite(i);
        }
    }

    public static void UncacheAndExecuteSprite(int k)
    {
        byte bak0 = sprite_state[k], bak1 = sprite_type[k], bak2 = sprite_x_lo[k], bak3 = sprite_x_hi[k];
        byte bak4 = sprite_y_lo[k], bak5 = sprite_y_hi[k], bak6 = sprite_graphics[k], bak7 = sprite_A[k];
        byte bak8 = sprite_head_dir[k], bak9 = sprite_oam_flags[k], bak10 = sprite_obj_prio[k];
        byte bak11 = sprite_D[k], bak12 = sprite_flags2[k], bak13 = sprite_floor[k];
        byte bak14 = sprite_ai_state[k], bak15 = sprite_flags3[k], bak16 = sprite_B[k];
        byte bak17 = sprite_C[k], bak18 = sprite_E[k], bak19 = sprite_subtype2[k];
        byte bak20 = sprite_z[k], bak21 = sprite_delay_main[k], bak22 = sprite_I[k];
        byte bak23 = sprite_ignore_projectile[k], bak24 = sprite_pause[k];
        sprite_state[k] = Get_alt_sprite_state(k);
        sprite_type[k] = Get_alt_sprite_type(k);
        sprite_x_lo[k] = Get_alt_sprite_x_lo(k);
        sprite_x_hi[k] = Get_alt_sprite_x_hi(k);
        sprite_y_lo[k] = Get_alt_sprite_y_lo(k);
        sprite_y_hi[k] = Get_alt_sprite_y_hi(k);
        sprite_graphics[k] = Get_alt_sprite_graphics(k);
        sprite_A[k] = Get_alt_sprite_A(k);
        sprite_head_dir[k] = Get_alt_sprite_head_dir(k);
        sprite_oam_flags[k] = Get_alt_sprite_oam_flags(k);
        sprite_obj_prio[k] = Get_alt_sprite_obj_prio(k);
        sprite_D[k] = Get_alt_sprite_D(k);
        sprite_flags2[k] = Get_alt_sprite_flags2(k);
        sprite_floor[k] = Get_alt_sprite_floor(k);
        sprite_ai_state[k] = Get_alt_sprite_spawned_flag(k);
        sprite_flags3[k] = Get_alt_sprite_flags3(k);
        sprite_B[k] = Get_alt_sprite_B(k);
        sprite_C[k] = Get_alt_sprite_C(k);
        sprite_E[k] = Get_alt_sprite_E(k);
        sprite_subtype2[k] = Get_alt_sprite_subtype2(k);
        sprite_z[k] = Get_alt_sprite_height_above_shadow(k);
        sprite_delay_main[k] = Get_alt_sprite_delay_main(k);
        sprite_I[k] = Get_alt_sprite_I(k);
        sprite_ignore_projectile[k] = Get_alt_sprite_maybe_ignore_projectile(k);
        Sprite_ExecuteSingle(k);
        if (sprite_pause[k] != 0)
        {
            Set_alt_sprite_state(k, 0);
            // port: the last room's sprite is out of the picture, not the new one in its slot. The C leaves it the mark, gone once it is
            // drawn: Kholdstare's shell never is, and nothing could hurt it where a mod has Link come to it by a door
            if (GameHost.PortAdditions) sprite_pause[k] = bak24;
        }
        sprite_ignore_projectile[k] = bak23; sprite_I[k] = bak22; sprite_delay_main[k] = bak21;
        sprite_z[k] = bak20; sprite_subtype2[k] = bak19; sprite_E[k] = bak18;
        sprite_C[k] = bak17; sprite_B[k] = bak16; sprite_flags3[k] = bak15;
        sprite_ai_state[k] = bak14; sprite_floor[k] = bak13; sprite_flags2[k] = bak12;
        sprite_D[k] = bak11; sprite_obj_prio[k] = bak10; sprite_oam_flags[k] = bak9;
        sprite_head_dir[k] = bak8; sprite_A[k] = bak7; sprite_graphics[k] = bak6;
        sprite_y_hi[k] = bak5; sprite_y_lo[k] = bak4; sprite_x_hi[k] = bak3;
        sprite_x_lo[k] = bak2; sprite_type[k] = bak1; sprite_state[k] = bak0;
    }

    // --- Damage Check Functions ---

    public static bool Sprite_CheckDamageToAndFromLink(int k)
    {
        Sprite_CheckDamageFromLink(k);
        return Sprite_CheckDamageToLink(k);
    }

    public static bool Sprite_CheckDamageToLink(int k)
    {
        if (link_disable_sprite_damage != 0) return false;
        return Sprite_CheckDamageToPlayer_1(k);
    }

    public static bool Sprite_CheckDamageToPlayer_1(int k)
    {
        if (((k ^ frame_counter) & 3 | sprite_hit_timer[k]) != 0) return false;
        return Sprite_CheckDamageToLink_same_layer(k);
    }

    public static bool Sprite_CheckDamageToLink_same_layer(int k)
    {
        if (DifferentRoute?.Invoke(k) == true) return false;
        if (link_is_on_lower_level != sprite_floor[k]) return false;
        return Sprite_CheckDamageToLink_ignore_layer(k);
    }

    /// <summary>
    /// The side Link's shield covers (0 above, 2 below, 4 left, 6 right) when he faces <paramref name="facing"/>, with his
    /// sword out or not. Port: facing right with it out, below instead of above for a left-handed Link (LeftHanded).
    /// </summary>
    public static byte ShieldSide(int facing, bool swordOut) =>
        !swordOut ? (byte)facing : facing == 6 && LeftHanded.On ? (byte)2 : kSpriteDamage_Tab2[facing >> 1];

    public static bool Sprite_CheckDamageToLink_ignore_layer(int k)
    {
        bool carry;
        byte t;
        if (sprite_flags4[k] != 0)
        {
            SpriteHitBox hitbox = default;
            Link_SetupHitBox(ref hitbox);
            if (sprite_type[k] >= 0xd8 && sprite_type[k] <= 0xe6 && ((Features.enhanced_features0 & Features.kFeatures0_CollectItemsWithSword) != 0 || ParallelWorlds.Of123))   // (21:FD20)
                Link_UpdateHitBoxWithSword(ref hitbox);
            Sprite_SetupHitBox(k, ref hitbox);
            carry = CheckIfHitBoxesOverlap(ref hitbox);
        }
        else
        {
            carry = Sprite_SetupHitBox00(k);
        }
        if (Sign8(sprite_flags2[k])) return carry;
        if (!carry || link_auxiliary_state != 0) return false;
        bool do_damage = false;
        if (link_is_bunny_mirror != 0 || Sign8(link_state_bits) || (sprite_flags5[k] & 0x20) == 0 || link_shield_type == 0)
            do_damage = true;
        if (!do_damage)
        {
            sprite_state[k] = 0;
            t = ShieldSide(link_direction_facing, button_b_frames != 0);
            if (t != kSpriteDamage_Tab3[sprite_D[k]])
                do_damage = true;
        }
        if (do_damage)
        {
            Sprite_AttemptDamageToLinkPlusRecoil(k);
            if (sprite_type[k] == 0xc) Sprite_Func3(k);
            return true;
        }
        Misc.SpriteSfx_QueueSfx2WithPan(k, 6);
        Sprite_PlaceRupulseSpark_2(k);
        GameHost.Player.OnShieldStopped(k);   // port: mods
        if (sprite_type[k] == 0x95) { Misc.SpriteSfx_QueueSfx3WithPan(k, 0x26); return false; }
        else if (sprite_type[k] == 0x9B) { Sprite_Invert_XY_Speeds(k); sprite_D[k] ^= 1; sprite_ai_state[k]++; sprite_state[k] = 9; return false; }
        else if (sprite_type[k] == 0x1B) { Sprite_ScheduleForBreakage(k); return false; }
        else if (sprite_type[k] == 0xc) { Sprite_Func3(k); return true; }
        else return false;
    }

    public static Func<int,bool> DifferentRoute;
    public static byte Sprite_CheckDamageFromLink(int k)
    {
        byte struck = CheckDamageFromLink(k);
        return struck == 0 && Partners.On ? Partners.OthersStrike(k, CheckDamageFromLink) : struck;   // port: several players
    }

    private static byte CheckDamageFromLink(int k)
    {
        if (DifferentRoute?.Invoke(k) == true) return 0;
        if ((sprite_hit_timer[k] & 0x80) != 0 || sprite_floor[k] != link_is_on_lower_level || player_oam_y_offset == 0x80 || GameHost.Enemies.IsUntouchable(k))   // port: IsUntouchable
            return 0;
        SpriteHitBox hb = default;
        Player_SetupActionHitBox(ref hb);
        Sprite_SetupHitBox(k, ref hb);
        if (!CheckIfHitBoxesOverlap(ref hb)) return 0;
        set_when_damaging_enemies = 0;
        if ((link_position_mode & 0x10) != 0)
            return kCheckDamageFromPlayer_Carry | kCheckDamageFromPlayer_Ne;
        if ((link_item_in_hand & 10) != 0)
        {
            if (sprite_type[k] >= 0xd6 && !(GameHost.Items.HammerHurtsGanon && sprite_type[k] == 0xd6)) return 0;   // port: Game.NoSword
            if (sprite_state[k] == 11 && sprite_unk5[k] != 0)
            {
                sprite_state[k] = 2; sprite_delay_main[k] = 32;
                sprite_flags2[k] = (byte)((sprite_flags2[k] & 0xe0) | 3);
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x1f);
                return kCheckDamageFromPlayer_Carry | kCheckDamageFromPlayer_Ne;
            }
        }
        byte type = sprite_type[k];
        if (type == 0x7b) { if (!Sign8((byte)(button_b_frames - 9))) return 0; }
        else if (type == 9) {
            if (sprite_A[k] == 0) {
                Sprite_ApplyRecoilToLink(k, 48); set_when_damaging_enemies = 144; link_incapacitated_timer = 16;
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x21); sprite_delay_aux1[k] = 48;
                sound_effect_2 = (byte)(Misc.Sprite_CalculateSfxPan(k) | ((Features.enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0 ? 0x32 : 0));
                Link_PlaceWeaponTink(); return kCheckDamageFromPlayer_Carry;
            }
        }
        else if (type == 0x92) {
            if (sprite_C[k] >= 3) { Sprite_ApplyRecoilToLink(k, 32); set_when_damaging_enemies = 144; link_incapacitated_timer = 16; }
            else { if (set_when_damaging_enemies == 0) { Sprite_ApplyRecoilToLink(k, 4); link_incapacitated_timer = 16; set_when_damaging_enemies = 16; } Link_PlaceWeaponTink(); return kCheckDamageFromPlayer_Carry; }
        }
        else if (type == 0x26 || type == 0x13 || type == 2) {
            bool cond = (type == 0x13 && kSpriteDamage_Tab3[sprite_D[k]] == link_direction_facing && !GameHost.Enemies.IsUnguarded(k)) || (type == 2);   // port: IsUnguarded, his mask torn away
            Sprite_AttemptZapDamage(k); Sprite_ApplyRecoilToLink(k, 32);
            set_when_damaging_enemies = 16; link_incapacitated_timer = 16;
            if (cond) { sprite_hit_timer[k] = 0; Link_PlaceWeaponTink(); }
            return 0;
        }
        else if (type == 0xcb || type == 0xcd || type == 0xcc || type == 0xd6 || type == 0xd7 || type == 0xce || type == 0x54) {
            Sprite_ApplyRecoilToLink(k, 32); set_when_damaging_enemies = 144; link_incapacitated_timer = 16;
        }
        if ((sprite_defl_bits[k] & 4) == 0) { Sprite_AttemptZapDamage(k); return kCheckDamageFromPlayer_Carry; }
        if (set_when_damaging_enemies == 0) { Sprite_ApplyRecoilToLink(k, 4); link_incapacitated_timer = 16; set_when_damaging_enemies = 16; }
        Link_PlaceWeaponTink(); return kCheckDamageFromPlayer_Carry;
    }

    public static byte Sprite_CheckTileCollision(int k)
    {
        Sprite_CheckTileCollision2(k);
        return sprite_wallcoll[k];
    }

    internal static void Sprite_CheckTileCollision2(int k)
    {
        sprite_wallcoll[k] = 0;
        if (Sign8(sprite_flags4[k]) || dung_hdr_collision == 0) { Sprite_CheckTileCollisionSingleLayer(k); return; }
        byte_7E0FB6 = sprite_floor[k];
        sprite_floor[k] = 1;
        Sprite_CheckTileCollisionSingleLayer(k);
        if (dung_hdr_collision == 4) { sprite_floor[k] = byte_7E0FB6; return; }
        sprite_floor[k] = 0;
        Sprite_CheckTileCollisionSingleLayer(k);
        SpriteTrails.SetFloor(k, sprite_tiletype);
    }

    private static void Sprite_CheckTileCollisionSingleLayer(int k)
    {
        if ((sprite_flags2[k] & 0x20) != 0) { if (Sprite_CheckTileProperty(k, 0x6a)) sprite_wallcoll[k]++; return; }
        if (Sign8(sprite_flags4[k]) || dung_hdr_collision == 0)
        {
            if (sprite_y_vel[k] != 0) Sprite_CheckForTileInDirection_vertical(k, Sign8(sprite_y_vel[k]) ? 0 : 1);
            if (sprite_x_vel[k] != 0) Sprite_CheckForTileInDirection_horizontal(k, Sign8(sprite_x_vel[k]) ? 2 : 3);
        }
        else
        {
            Sprite_CheckForTileInDirection_vertical(k, 1);
            Sprite_CheckForTileInDirection_vertical(k, 0);
            Sprite_CheckForTileInDirection_horizontal(k, 3);
            Sprite_CheckForTileInDirection_horizontal(k, 2);
        }
        if (Sign8(sprite_flags5[k]) || sprite_z[k] != 0) return;
        Sprite_CheckTileProperty(k, 0x68);
        sprite_I[k] = sprite_tiletype;
        if (sprite_tiletype == 0x1c)
        {
            if (sort_sprites_setting != 0 && sprite_state[k] == 11) sprite_floor[k] = 1;
        }
        else if (sprite_tiletype == 0x20)
        {
            if ((sprite_flags[k] & 1) != 0)
            {
                if (player_is_indoors == 0) Sprite_Func8(k);
                else
                {
                    sprite_state[k] = 5;
                    if (sprite_type[k] == 0x13 || sprite_type[k] == 0x26) { sprite_oam_flags[k] &= unchecked((byte)~1); sprite_delay_main[k] = 63; }
                    else sprite_delay_main[k] = 95;
                }
            }
        }
        else if (sprite_tiletype == 0xc)
        {
            if (SpriteTrails.GetFloor(k) == 0x1c) { SpriteFall_AdjustPosition(k); sprite_wallcoll[k] |= 0x20; }
        }
        else if (sprite_tiletype >= 0x68 && sprite_tiletype < 0x6c) Sprite_ApplyConveyor(k, sprite_tiletype);
        else if (sprite_tiletype == 8) { if (dung_hdr_collision == 4) Sprite_ApplyConveyor(k, 0x6a); }
    }

    private static void Sprite_CheckForTileInDirection_horizontal(int k, int yy)
    {
        if (!Sprite_CheckTileInDirection(k, yy)) return;
        sprite_wallcoll[k] |= kSprite_Func7_Tab[yy];
        if ((sprite_subtype[k] & 7) < 5) { sbyte n = (sbyte)(sprite_F[k] != 0 ? 3 : 1); SpriteAddXY(k, (yy & 1) != 0 ? -n : n, 0); }
    }

    private static void Sprite_CheckForTileInDirection_vertical(int k, int yy)
    {
        if (!Sprite_CheckTileInDirection(k, yy)) return;
        sprite_wallcoll[k] |= kSprite_Func7_Tab[yy];
        if ((sprite_subtype[k] & 7) < 5) { sbyte n = (sbyte)(sprite_F[k] != 0 ? 3 : 1); SpriteAddXY(k, 0, (yy & 1) != 0 ? -n : n); }
    }

    private static void SpriteFall_AdjustPosition(int k) { SpriteAddXY(k, (short)dung_floor_x_vel, (short)dung_floor_y_vel); }

    private static bool Sprite_CheckTileInDirection(int k, int yy)
    {
        byte t = (byte)(sprite_flags[k] & 0xf0);
        yy = 2 * ((t >> 2) + yy);
        return Sprite_CheckTileProperty(k, yy);
    }

    // --- Message Functions ---

    public static void Sprite_ShowMessageMinimal()
    {
        byte_7E0223 = 0;
        messaging_module = 0;
        submodule_index = 2;
        saved_module_for_menu = main_module_index;
        main_module_index = 14;
    }

    public static void Sprite_ShowMessageUnconditional(ushort msg)
    {
        dialogue_message_index = msg;
        byte_7E0223 = 0;
        messaging_module = 0;
        submodule_index = 2;
        saved_module_for_menu = main_module_index;
        main_module_index = 14;
        Sprite_NullifyHookshotDrag();
        link_speed_setting = 0;
        Player.Link_CancelDash();
        link_auxiliary_state = 0;
        link_incapacitated_timer = 0;
        if (link_player_handler_state == kPlayerState_RecoilWall)
            link_player_handler_state = kPlayerState_Ground;
    }

    public static void Sprite_NullifyHookshotDrag()
    {
        for (int i = 4; i >= 0; i--)
        {
            if ((ancilla_type[i] & 0x1f) == 0 && related_to_hookshot != 0)
            {
                related_to_hookshot = 0;
                break;
            }
        }
        Ram.g_ram[0x41] = (byte)(link_x_coord >> 8); // link_x_coord_safe_return_hi
        Ram.g_ram[0x40] = (byte)(link_y_coord >> 8); // link_y_coord_safe_return_hi
        link_x_coord = link_x_coord_prev;
        link_y_coord = link_y_coord_prev;
        HandleIndoorCameraAndDoors_stub();
    }

    // --- Velocity Conversion ---

    public static byte Sprite_ConvertVelocityToAngle(byte x, byte y)
    {
        ReadOnlySpan<byte> kTab0 = [
            0, 0, 1, 1, 1, 2, 2, 2, 0, 0, 15, 15, 15, 14, 14, 14,
            8, 8, 7, 7, 7, 6, 6, 6, 8, 8, 9, 9, 9, 10, 10, 10,
        ];
        ReadOnlySpan<byte> kTab1 = [
            4, 4, 3, 3, 3, 2, 2, 2, 12, 12, 13, 13, 13, 14, 14, 14,
            4, 4, 5, 5, 5, 6, 6, 6, 12, 12, 11, 11, 11, 10, 10, 10,
        ];
        int s = ((y >> 7) + (x >> 7) * 2) * 8;
        if (Sign8(x)) x = (byte)(-(sbyte)x);
        if (Sign8(y)) y = (byte)(-(sbyte)y);
        if (x >= y) return (y >> 2) + s is var i && i < kTab0.Length ? kTab0[i] : kTab1[i - kTab0.Length];   // (the tables lie one after the other)
        int at = (x >> 2) + s;
        if (at < kTab1.Length) return kTab1[at];
        // port: past the table (up and left, both speeds 32 or more: a Chain Chomp's jump at Link), what the version's ROM has
        // after it (1D:F614), else the table's last
        byte[] past = VersionTables.Bytes("kVelocityToAngle_Past", []);
        return at - kTab1.Length < past.Length ? past[at - kTab1.Length] : kTab1[^1];
    }

    // --- Kill Self ---

    public static void Sprite_KillSelf(int k)
    {
        if ((sprite_defl_bits[k] & 0x40) == 0 && player_is_indoors != 0) return;
        sprite_state[k] = 0;
        ushort blk = sprite_N_word[k];
        Ram.g_ram[0] = (byte)blk;  // Sprite_PrepOamCoordOrDoubleRet reads this!
        ushort w = (ushort)((blk >> 3) + 0xef80);  // WORD(g_ram[1]), Sprite_PrepOamCoordOrDoubleRet reads this!
        Ram.g_ram[1] = (byte)w; Ram.g_ram[2] = (byte)(w >> 8);
        byte loadedmask = (byte)(0x80 >> (blk & 7));
        ushort addr = (ushort)(0xEF80 + (blk >> 3));  // warning: blk may be bad, seen with cannon balls in 2nd dungeon
        if (player_is_indoors == 0 && OwBigArea.IsKept(blk))
            OwBigArea.UnloadSprite(blk);   // port: a sprite kept by OwBigArea (a mod's world)
        else if (player_is_indoors == 0 && OpenWorld.Active && OpenWorld.UnloadElsewhere(k, blk))
        {
            // port: the open world: a sprite of an area Link left, its flag in that area's kept table
        }
        else if (blk < 0xffff)
            Ram.g_ram[addr + 0x10000] &= (byte)~loadedmask;
        if (player_is_indoors == 0)
            sprite_N_word[k] = 0xffff;
        else
            sprite_N[k] = 0xff;
    }

    // --- Death Flag ---

    public static void Sprite_ManuallySetDeathFlagUW(int k)
    {
        if (player_is_indoors == 0 || (sprite_defl_bits[k] & 1) != 0 || Sign8(sprite_N[k]))
            return;
        sprite_where_in_room[DungBigRoom.SlotRoom(k, dungeon_room_index2)] |= (ushort)(1 << sprite_N[k]);   // port: a big room's part
    }

    // --- Sprite Scheduling ---

    public static void Sprite_ScheduleForBreakage(int k)
    {
        sprite_delay_main[k] = 31;
        sprite_state[k] = 6;
        sprite_flags2[k] = (byte)(sprite_flags2[k] + 4);
    }

    // --- Sfx helpers (stubs calling into Audio) ---

    // --- Misc utility ---

    public static bool Sprite_CheckIfLinkIsBusy()
    {
        if (link_auxiliary_state != 0 || link_pose_for_item != 0 || (link_state_bits & 0x80) != 0)
            return true;
        for (int i = 4; i >= 0; i--)
        {
            if (ancilla_type[i] == 0x27)
                return true;
        }
        return false;
    }

    public static void Sprite_ApplyRecoilToLink(int k, byte vel)
    {
        SpriteAim.End();   // port: mods, away from where Link is, whoever it was after
        ProjectSpeedRet pt = Sprite_ProjectSpeedTowardsLink(k, vel);
        link_actual_vel_x = pt.x;
        link_actual_vel_y = pt.y;
        Ram.g_ram[0xc7] = link_actual_vel_z = (byte)(vel >> 1);
        link_z_coord = 0;
        GameHost.Player.OnLinkRecoil(k);   // port: a mod changes the push (none: the C's)
    }

    public static void Sprite_KillFriends()
    {
        for (int j = ExtSpriteSlots.Last; j >= 0; j--)   // port: the game's sprites of the extra slots too (15 with none), not a mod's own
        {
            if (j != cur_object_index && sprite_state[j] != 0 && (sprite_defl_bits[j] & 2) == 0 && sprite_type[j] != 0x7a && !ExtSpriteSlots.IsMods(j)
                && DungBigRoom.SamePart(cur_object_index, j))   // port: a mod's big room: those of the boss's part
            {
                sprite_state[j] = 6;
                sprite_delay_main[j] = 15;
                sprite_flags3[j] = 0;
                sprite_flags5[j] = 0;
                sprite_flags2[j] = 3;
            }
        }
    }

    public static void Sprite_HaltAllMovement()
    {
        Sprite_NullifyHookshotDrag();
        link_speed_setting = 0;
        Player.Link_CancelDash();
    }

    public static void Sprite_BehaveAsBarrier(int k)
    {
        byte bak = sprite_flags4[k];
        sprite_flags4[k] = 0;
        if (Sprite_CheckDamageToLink_same_layer(k))
            Sprite_HaltAllMovement();
        sprite_flags4[k] = bak;
    }

    public static int ReleaseFairy()
    {
        int j = Sprite_SpawnDynamically(0, 0xe3, out SpriteSpawnInfo info);
        if (j >= 0)
        {
            sprite_floor[j] = link_is_on_lower_level;
            Sprite_SetX(j, link_x_coord + 8);
            Sprite_SetY(j, link_y_coord + 16);
            sprite_D[j] = 0;
            sprite_delay_aux4[j] = 96;
        }
        return j;
    }

    // --- Garnish Spawn ---

    public static int Sprite_SpawnSimpleSparkleGarnishEx(int k, ushort x, ushort y, int limit)
    {
        int j = GarnishAllocLimit(limit);
        if (j >= 0)
        {
            garnish_type[j] = 5;
            garnish_active = 5;
            Garnish_SetX(j, Sprite_GetX(k) + x);
            Garnish_SetY(j, Sprite_GetY(k) + y - sprite_z[k] + 16);
            garnish_countdown[j] = 31;
            garnish_sprite[j] = (byte)k;
            garnish_floor[j] = sprite_floor[k];
        }
        Ram.g_ram[15] = (byte)j;
        return j;
    }

    public static int GarnishAllocLimit(int limit)
    {
        for (int i = limit; i >= 0; i--)
        {
            if (garnish_type[i] == 0)
                return GarnishGraphics.Clear(i);
        }
        return GarnishGraphics.Clear(ExtAncillaSlots.FreeGarnish());   // port: -1 unless a mod allowed more garnish
    }

    public static int GarnishAllocForce()
    {
        // C: while (garnish_type[k--] && k >= 0) {} return k + 1;
        int k = 29;
        while (k >= 0)
        {
            if (garnish_type[k] == 0)
                return GarnishGraphics.Clear(k);
            k--;
        }
        int ext = ExtAncillaSlots.FreeGarnish();   // port: a slot a mod allowed before taking slot 0
        return GarnishGraphics.Clear(ext >= 0 ? ext : 0);
    }

    // C: sprite_main.c:9686
    public static void Sprite_TransmuteToBomb(int k)  // 86ad50
    {
        sprite_type[k] = 0x4a;
        sprite_C[k] = 1;
        sprite_delay_aux1[k] = 255;
        sprite_flags3[k] = 0x18;
        sprite_oam_flags[k] = 8;
        sprite_health[k] = 0;
    }

    public static void Sprite_GarnishSpawn_Sparkle_limited(int k, ushort x, ushort y) =>
        Sprite_SpawnSimpleSparkleGarnishEx(k, x, y, 14);

    public static int Sprite_GarnishSpawn_Sparkle(int k, ushort x, ushort y) =>
        Sprite_SpawnSimpleSparkleGarnishEx(k, x, y, 29);

    // C: sprite_main.c:3817
    public static void Sprite_SpawnPoofGarnish(int j)  // 85ab9c
    {
        int k = GarnishAllocForce();
        garnish_type[k] = 10;
        garnish_active = 10;
        garnish_x_lo[k] = sprite_x_lo[j];
        garnish_x_hi[k] = sprite_x_hi[j];
        int y = Sprite_GetY(j) + 16;
        garnish_y_lo[k] = (byte)y;
        garnish_y_hi[k] = (byte)(y >> 8);
        garnish_sprite[k] = sprite_floor[j];
        garnish_countdown[k] = 15;
    }

    // --- Drawing functions ---

    public static void Sprite_DrawMultiple(int k, DrawMultipleData[] src, int n, ref PrepOamCoordsRet info)
    {
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info)) return;
        Sprite_DrawMultiple_inner(k, src, 0, n, ref info);
    }

    public static void Sprite_DrawMultiple(int k, DrawMultipleData[] src, int srcOffset, int n)
    {
        PrepOamCoordsRet info = default;
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info)) return;
        Sprite_DrawMultiple_inner(k, src, srcOffset, n, ref info);
    }

    private static void Sprite_DrawMultiple_inner(int k, DrawMultipleData[] src, int srcOffset, int n, ref PrepOamCoordsRet info)
    {
        word_7E0CFE = 0;
        byte a = sprite_state[k];
        if (a == 10) a = sprite_unk4[k];
        if (a == 11) word_7E0CFE = (ushort)(word_7E0CFE & 0xff00 | sprite_unk5[k]);
        int oam = Oam.GetOamCurPtr();
        int si = srcOffset;
        do
        {
            var s = src[si];
            ushort d = (ushort)(s.char_flags ^ (ushort)(info.r4 | (info.flags << 8)));  // WORD(info->r4)
            if (word_7E0CFE >= 1)
                d = (ushort)((d & ~0xE00) | 0x400);
            Oam.SetOamHelper0(oam, (ushort)(s.x + info.x), (ushort)(s.y + info.y), (byte)d, (byte)(d >> 8), s.ext);
            si++;     // src++
            oam += 4; // oam++
        } while (--n != 0);
    }

    public static void SpriteDraw_SingleLarge(int k)
    {
        PrepOamCoordsRet info = default;
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info)) return;
        Sprite_PrepAndDrawSingleLargeNoPrep(k, ref info);
    }

    public static void Sprite_PrepAndDrawSingleLargeNoPrep(int k, ref PrepOamCoordsRet info)
    {
        int oamAddr = oam_cur_ptr;
        Ram.g_ram[oamAddr] = (byte)info.x;
        if ((ushort)(info.y + 0x10) < 0x100)
        {
            Ram.g_ram[oamAddr + 1] = (byte)info.y;
            Ram.g_ram[oamAddr + 2] = ParallelWorlds.PictureInArea80(k) ?? kSprite_PrepAndDrawSingleLarge_Tab2[SingleLargeTab1(sprite_type[k]) + sprite_graphics[k]];
            Ram.g_ram[oamAddr + 3] = info.flags;
        }
        if (Oam.OffView(info.x)) Ram.g_ram[oamAddr + 1] = 0xf0;   // port: wide view, see Oam.OffView
        Oam.RecordTrueX(oamAddr, info.x);
        int oamIdx = (oamAddr - 0x800) >> 2;
        Ram.g_ram[0xA20 + oamIdx] = (byte)(2 | (info.x >= 256 ? 1 : 0));
        if ((sprite_flags3[k] & 0x10) != 0) SpriteDraw_Shadow(k, ref info);
    }

    public static void SpriteDraw_SingleSmall(int k)
    {
        PrepOamCoordsRet info = default;
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info)) return;
        int oamAddr = oam_cur_ptr;
        Ram.g_ram[oamAddr] = (byte)info.x;
        if ((ushort)(info.y + 0x10) < 0x100)
        {
            Ram.g_ram[oamAddr + 1] = (byte)info.y;
            Ram.g_ram[oamAddr + 2] = kSprite_PrepAndDrawSingleLarge_Tab2[SingleLargeTab1(sprite_type[k]) + sprite_graphics[k]];
            Ram.g_ram[oamAddr + 3] = info.flags;
        }
        if (Oam.OffView(info.x)) Ram.g_ram[oamAddr + 1] = 0xf0;   // port: wide view, see Oam.OffView
        Oam.RecordTrueX(oamAddr, info.x);
        int oamIdx = (oamAddr - 0x800) >> 2;
        Ram.g_ram[0xA20 + oamIdx] = (byte)(0 | (info.x >= 256 ? 1 : 0));
        if ((sprite_flags3[k] & 0x10) != 0) SpriteDraw_Shadow_custom(k, ref info, 2);
    }

    public static void Sprite_DrawThinAndTall(int k)  // 86dd40
    {
        PrepOamCoordsRet info = default;
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        byte a = kSprite_PrepAndDrawSingleLarge_Tab2[SingleLargeTab1(sprite_type[k]) + sprite_graphics[k]];
        Oam.SetOamHelper0(oam + 0 * 4, info.x, (ushort)(info.y + 0), (byte)(a + 0x00), info.flags, 0);
        Oam.SetOamHelper0(oam + 1 * 4, info.x, (ushort)(info.y + 8), (byte)(a + 0x10), info.flags, 0);
        if ((sprite_flags3[k] & 0x10) != 0)
            SpriteDraw_Shadow(k, ref info);
    }

    public static void Sprite_DrawRippleIfInWater(int k)
    {
        if (sprite_I[k] != 8 && sprite_I[k] != 9) return;
        if ((sprite_flags3[k] & 0x20) != 0)
        {
            cur_sprite_x -= 4;
            if (sprite_type[k] == 0xdf) cur_sprite_y -= 7;
        }
        SpriteDraw_WaterRipple(k);
        Sprite_Get16BitCoords(k);
        Oam_AllocateFromRegionA((byte)(((sprite_flags2[k] & 0x1f) + 1) * 4));
    }

    public static void SpriteDraw_WaterRipple(int k)  // 859ffa
    {
        Sprite_DrawMultiple(k, kWaterRipple_Dmd, kWaterRipple_Idx[frame_counter >> 2 & 3] * 2, 2);
        int oam = Oam.GetOamCurPtr();
        byte t = (byte)((Ram.g_ram[oam + 3] & 0x30) | 0x4);
        Ram.g_ram[oam + 3] = t;
        Ram.g_ram[oam + 4 + 3] = (byte)(t | 0x40);
    }

    public static void Sprite_PrepOamCoord(int k, ref PrepOamCoordsRet ret)
    {
        Sprite_PrepOamCoordOrDoubleRet(k, ref ret);
    }

    public static bool Sprite_PrepOamCoordOrDoubleRet(int k, ref PrepOamCoordsRet ret)
    {
        OamOwners.SpriteAt(k);   // port: where it is drawn (motion smoothing)
        sprite_pause[k] = 0;
        ushort x = (ushort)(cur_sprite_x - BG2HOFS_copy2);
        ushort y = (ushort)(cur_sprite_y - BG2VOFS_copy2);
        Ram.g_ram[0] = (byte)x; Ram.g_ram[1] = (byte)(x >> 8);
        ushort r2val = (ushort)(y - sprite_z[k]);
        Ram.g_ram[2] = (byte)r2val; Ram.g_ram[3] = (byte)(r2val >> 8);
        ret.flags = (byte)(sprite_oam_flags[k] ^ sprite_obj_prio[k]);
        ret.r4 = 0;
        bool out_of_bounds = false;
        int xt = (enhanced_features0 & Features.kFeatures0_ExtendScreen64) != 0 ? 0x40 : 0;
        ViewReach.Widen(xt, out int xl, out int xr);  // port: keep sprites alive in the whole visible view
        int yt = ViewReach.Top, yb = ViewReach.Bottom;
        int ml = 0x40, mr = 0x30;
        if (xl != xt || xr != xt)
            ViewReach.DespawnMargins(xl, xr, out ml, out mr);
        if (OpenWorld.Active && (sprite_N_word[k] != 0xffff || OpenWorld.IsLoot(sprite_type[k])) && !SpriteMain.RunsOff(k))
        {
            // (a sprite placed on the map, or loot; one another sprite spawned - a soldier called in - goes off the
            // screen as in the C, below)
            // port: the open world: an enemy Link cannot see is frozen and not drawn, kept as it is (loot keeps its time,
            // and the man of the digging game his game's)
            if (OpenWorld.OffView((short)x, (short)y, xl, xr, yt, yb))
            {
                if (!OpenWorld.IsLoot(sprite_type[k]) && !OpenWorld.KeepsTheTime(k))
                    sprite_pause[k]++;
                out_of_bounds = true;
            }
        }
        else if (((ushort)(x + ml + xl) >= (0x100 + ml + mr + xl + xr) || ((ushort)(y + 0x40 + yt) >= 0x170 + yt + yb && (sprite_flags4[k] & 0x20) == 0))
            && (!ViewReach.KeepsAlive(cur_sprite_x, cur_sprite_y) || SpriteMain.RunsOff(k))  // port: alive and active in Link's whole screen
            || ViewReach.FrozenBeside(cur_sprite_x, cur_sprite_y, (sprite_flags4[k] & 0x20) != 0))   // port: the room beside, as the C
        {
            sprite_pause[k]++;
            if ((sprite_defl_bits[k] & 0x80) == 0) Sprite_KillSelf(k);
            out_of_bounds = true;
        }
        ret.x = (ushort)(Ram.g_ram[0] | Ram.g_ram[1] << 8);  // R0 (Sprite_KillSelf may have overwritten it)
        ret.y = (ushort)(Ram.g_ram[2] | Ram.g_ram[3] << 8);  // R2
        dungmap_var7 = (ushort)((byte)ret.y << 8 | (byte)ret.x);
        return out_of_bounds;
    }

    public static void Sprite_CorrectOamEntries(int k, int n, byte islarge)
    {
        int oamAddr = oam_cur_ptr;
        int extAddr = oam_ext_cur_ptr;
        ushort spr_x = Sprite_GetX(k);
        ushort spr_y = Sprite_GetY(k);
        byte scrollx = (byte)(spr_x - BG2HOFS_copy2);
        byte scrolly = (byte)(spr_y - BG2VOFS_copy2);
        for (int i = 0; i <= n; i++)
        {
            int addr = oamAddr + i * 4;
            ushort xf = (ushort)(spr_x + (sbyte)(Ram.g_ram[addr] - scrollx));
            ushort yf = (ushort)(spr_y + (sbyte)(Ram.g_ram[addr + 1] - scrolly));
            byte ext = Sign8(islarge) ? (byte)(Ram.g_ram[extAddr + i] & 2) : islarge;
            Ram.g_ram[extAddr + i] = (byte)(ext + ((ushort)(xf - BG2HOFS_copy2) >= 0x100 ? 1 : 0));
            if ((ushort)(yf + 0x10 - BG2VOFS_copy2) >= 0x100) Ram.g_ram[addr + 1] = 0xf0;
            // port: wide view, as SetOamHelper0: a piece written by its low byte (a Beamos' eye, its statue in the room
            // beside) showed alone at the other side of the picture
            ushort sx = (ushort)(xf - BG2HOFS_copy2);
            if (Oam.OffView(sx)) Ram.g_ram[addr + 1] = 0xf0;
            Oam.RecordTrueX(addr, sx);
        }
    }

    // --- OAM helpers ---

    public static void Oam_AllocateDeferToPlayer(int k)
    {
        if (sprite_floor[k] != link_is_on_lower_level) return;
        PairU8 right = Sprite_IsRightOfLink(k);
        if ((byte)(right.b + 0x10) >= 0x20) return;
        PairU8 below = Sprite_IsBelowLink(k);
        if ((byte)(below.b + 0x20) >= 0x48) return;
        byte nslots = (byte)(((sprite_flags2[k] & 0x1f) + 1) << 2);
        if (below.a != 0) Oam_AllocateFromRegionC(nslots);
        else Oam_AllocateFromRegionB(nslots);
    }

    // --- Dungeon sprite loading ---

    public static void Dungeon_CacheTransSprites()
    {
        if (player_is_indoors == 0) return;
        alt_sprites_flag = player_is_indoors;
        for (int kk = 15; kk >= 0; kk--)
        {
            Set_alt_sprite_state(kk, 0);
            Set_alt_sprite_type(kk, sprite_type[kk]);
            Set_alt_sprite_x_lo(kk, sprite_x_lo[kk]);
            Set_alt_sprite_graphics(kk, sprite_graphics[kk]);
            Set_alt_sprite_x_hi(kk, sprite_x_hi[kk]);
            Set_alt_sprite_y_lo(kk, sprite_y_lo[kk]);
            Set_alt_sprite_y_hi(kk, sprite_y_hi[kk]);
            if (sprite_pause[kk] != 0 || sprite_state[kk] == 4 || sprite_state[kk] == 10) continue;
            Set_alt_sprite_state(kk, sprite_state[kk]);
            Set_alt_sprite_A(kk, sprite_A[kk]);
            Set_alt_sprite_head_dir(kk, sprite_head_dir[kk]);
            Set_alt_sprite_oam_flags(kk, sprite_oam_flags[kk]);
            Set_alt_sprite_obj_prio(kk, sprite_obj_prio[kk]);
            Set_alt_sprite_D(kk, sprite_D[kk]);
            Set_alt_sprite_flags2(kk, sprite_flags2[kk]);
            Set_alt_sprite_floor(kk, sprite_floor[kk]);
            Set_alt_sprite_spawned_flag(kk, sprite_ai_state[kk]);
            Set_alt_sprite_flags3(kk, sprite_flags3[kk]);
            Set_alt_sprite_B(kk, sprite_B[kk]);
            Set_alt_sprite_C(kk, sprite_C[kk]);
            Set_alt_sprite_E(kk, sprite_E[kk]);
            Set_alt_sprite_subtype2(kk, sprite_subtype2[kk]);
            Set_alt_sprite_height_above_shadow(kk, sprite_z[kk]);
            Set_alt_sprite_delay_main(kk, sprite_delay_main[kk]);
            Set_alt_sprite_I(kk, sprite_I[kk]);
            Set_alt_sprite_maybe_ignore_projectile(kk, sprite_ignore_projectile[kk]);
        }
    }

    public static void Dungeon_LoadSprites()
    {
        var assets = Assets.GetAssetPtr(Assets.kDungeonSprites_idx);
        int assetsBase = Assets.GetAssetOffset(Assets.kDungeonSprites_idx);
        int off = assetsBase + RoomStore.Sprites(dungeon_room_index2);   // port: kDungeonSpriteOffs, or a mod's room
        byte_7E0FB1 = (byte)((RoomStore.Grid(dungeon_room_index2) >> 3) & 0xfe);   // port: Grid (a mod's room)
        byte_7E0FB0 = (byte)(((byte)dungeon_room_index2 & 0xf) << 1);
        sort_sprites_setting = assets[off++];
        int kk = 0;
        while (assets[off] != 0xff)
        {
            kk = Dungeon_LoadSingleSprite(kk, assets, off) + 1;
            off += 3;
        }
    }

    private static int Dungeon_LoadSingleSprite(int k, byte[] src, int off)
    {
        byte y = src[off], x = src[off + 1], type = src[off + 2];
        if (type == 0xe4)
        {
            if (y == 0xfe || y == 0xfd) { sprite_die_action[k - 1] = (byte)((y == 0xfe) ? 1 : 2); return k - 1; }
        }
        else if (x >= 0xe0) { Dungeon_LoadSingleOverlord(src, off); return k - 1; }
        if ((kSpriteInit_DeflBits[type] & 1) == 0 && (sprite_where_in_room[(int)dungeon_room_index2] & (1 << k)) != 0)
            return k;
        sprite_state[k] = 8;
        tmp_counter = y;
        sprite_floor[k] = (byte)(y >> 7);
        Sprite_SetY(k, ((y << 4) & 0x1ff) + (byte_7E0FB1 << 8));
        byte_7E0FB6 = x;
        Sprite_SetX(k, ((x << 4) & 0x1ff) + (byte_7E0FB0 << 8));
        sprite_type[k] = type;
        tmp_counter = (byte)((tmp_counter & 0x60) >> 2);
        sprite_subtype[k] = (byte)(tmp_counter | (byte_7E0FB6 >> 5));
        sprite_N[k] = (byte)k;
        sprite_die_action[k] = 0;
        return k;
    }

    private static void Dungeon_LoadSingleOverlord(byte[] src, int off)
    {
        int kk = AllocOverlord();
        if (kk < 0) return;
        byte y = src[off], x = src[off + 1], type = src[off + 2];
        overlord_type[kk] = type;
        Set_overlord_floor(kk, (byte)(y >> 7));
        int t = ((y << 4) & 0x1ff) + (byte_7E0FB1 << 8);
        overlord_y_lo[kk] = (byte)t; overlord_y_hi[kk] = (byte)(t >> 8);
        t = ((x << 4) & 0x1ff) + (byte_7E0FB0 << 8);
        overlord_x_lo[kk] = (byte)t; overlord_x_hi[kk] = (byte)(t >> 8);
        Ram.g_ram[Ram.overlord_spawned_in_area_offset + kk] = (byte)overworld_area_index;
        Set_overlord_gen2(kk, 0); Set_overlord_gen1(kk, 0); Set_overlord_gen3(kk, 0);
        if (overlord_type[kk] == 10 || overlord_type[kk] == 11) Set_overlord_gen2(kk, 160);
        else if (overlord_type[kk] == 3) { Set_overlord_gen2(kk, 255); overlord_x_lo[kk] -= 8; }
    }

    private static int AllocOverlord()
    {
        int i = 7;
        while (i >= 0 && overlord_type[i] != 0) i--;
        return i;
    }

    private static int Overworld_AllocSprite(byte type)
    {
        int i = (type == 0x58) ? 4 : (type == 0xd0) ? 5 : (type == 0xeb || type == 0x53 || type == 0xf3) ? 14 : 13;
        if (ViewReach.WholeScreen && !ViewReach.IsScanningArea)
            LeaveRoomFarFromLink(i);   // port: the wide view keeps the area's sprites alive: the farthest one leaves its slot
        for (; i >= 0; i--)
        {
            if (sprite_state[i] == 0 || (sprite_type[i] == 0x41 && sprite_C[i] != 0)) break;
        }
        if (i < 0)
            i = OpenWorld.AllocBeyond16();   // port: the open world has no 16-sprite limit
        return i;
    }

    // Port customisation (wide view, ViewReach.WholeScreen): the C removes an area's sprite as it goes off the view, which
    // leaves its slot to the next one Link comes near. The wide view keeps them all alive, and some areas hold more of them
    // than there are slots (the Desert of Mystery and Lake Hylia, 23): when one comes near and few slots are left, the
    // farthest from the view goes, as the C would have removed it, and comes back as Link nears its place again (one that
    // starts from a place in the view stays: it would not come back there).
    // Two slots stay free for what enemies, bushes and pots drop, as ActivateWholeArea leaves them.
    private static void LeaveRoomFarFromLink(int last)
    {
        int free = 0, farthest = -1, distance = 0;
        for (int j = last; j >= 0; j--)
        {
            if (sprite_state[j] == 0)
            {
                free++;
                continue;
            }
            int rx = (short)(Sprite_GetX(j) - BG2HOFS_copy2), ry = (short)(Sprite_GetY(j) - BG2VOFS_copy2);
            if (sprite_state[j] != 9 || sprite_N_word[j] == 0xffff || (sprite_defl_bits[j] & 0x80) != 0 || !ViewReach.PastCRange(rx, ry))
                continue;
            var (startX, startY) = OwBigArea.StartOf(sprite_N_word[j]);
            if (!ViewReach.PastCRange((short)(startX - BG2HOFS_copy2), (short)(startY - BG2VOFS_copy2)))
                continue;
            int d = System.Math.Max(System.Math.Abs(rx - 128), System.Math.Abs(ry - 112));
            if (d > distance)
                (farthest, distance) = (j, d);
        }
        if (farthest >= 0 && free <= (last >= 13 ? 2 : 0))
            Sprite_KillSelf(farthest);
    }

    /// <summary>Port (the open world): a slot for an area sprite of value <paramref name="typePlus1"/> (the game's list value).</summary>
    public static int AllocAreaSprite(byte typePlus1) => Overworld_AllocSprite(typePlus1);

    public static void Sprite_InitializeMirrorPortal()
    {
        for (int kk = 15; kk >= 0; kk--) { if (sprite_state[kk] != 0 && sprite_type[kk] == 0x6c) sprite_state[kk] = 0; }
        int j = Sprite_SpawnDynamically(0xff, 0x6c, out _);
        if (j < 0) j = 0;
        Sprite_SetX(j, Ram.g_ram[Ram.bird_travel_x_hi_offset + 15] << 8 | Ram.g_ram[Ram.bird_travel_x_lo_offset + 15]);
        Sprite_SetY(j, (Ram.g_ram[Ram.bird_travel_y_hi_offset + 15] << 8 | Ram.g_ram[Ram.bird_travel_y_lo_offset + 15]) + 8);
        sprite_floor[j] = 0; sprite_ignore_projectile[j] = 1;
    }

    public static void Sprite_InitializeSlots()
    {
        for (int kk = 15; kk >= 0; kk--)
        {
            byte st = sprite_state[kk], ty = sprite_type[kk];
            if (st != 0)
            {
                if (st == 10) { if (ty != 0xec && ty != 0xd2) { link_picking_throw_state = 0; link_state_bits = 0; sprite_state[kk] = 0; } }
                else { if (ty != 0x6c && sprite_room[kk] != (byte)overworld_area_index) sprite_state[kk] = 0; }
            }
        }
        for (int kk = 7; kk >= 0; kk--)
        {
            if (overlord_type[kk] != 0 && Ram.g_ram[Ram.overlord_spawned_in_area_offset + kk] != (byte)overworld_area_index) overlord_type[kk] = 0;
        }
    }

    public static void Sprite_ReloadAll_Overworld() { Sprite_DisableAll(); Sprite_OverworldReloadAll_justLoad(); }

    // C: sprite.c:3721 + overworld.c:301 (GetOverworldSpritePtr)
    public static void Overworld_LoadSprites()  // 89c4ac
    {
        if (GameHost.InModWorld is { } mw)
        {
            // port: a mod's world has no game sprites of its own (mods spawn theirs); sprites' tiles stop at its area's edges
            int head = mw.AreaHead(overworld_area_index & 0x3f);
            sprcoll_x_base = Overworld.OffsetBaseX(head);
            sprcoll_y_base = Overworld.OffsetBaseY(head);
            sprcoll_x_size = (ushort)(mw.AreaWidth(head) << 9);
            sprcoll_y_size = (ushort)(mw.AreaHeight(head) << 9);
            // port: the sprites the mod placed in the area, loaded by the game's proximity loading as Link comes near:
            // in sprite_where_in_overworld as the game's own when the area fits it (2 x 2 cells at most), else kept by
            // OwBigArea for the whole area.
            var placed = mw.AreaSprites(head);
            if (mw.AreaWidth(head) > 2 || mw.AreaHeight(head) > 2)
            {
                OwBigArea.LoadSprites(placed, mw.AreaWidth(head), mw.AreaHeight(head));
                foreach (var sp in placed)
                    if (sp.Type == 0xf4)
                        byte_7E0FFD++;
                return;
            }
            OwBigArea.LoadSprites(null, mw.AreaWidth(head), mw.AreaHeight(head));   // the sprites mods spawn there
            foreach (var (px, py, pt) in placed) {
                if (pt == 0xf4) {
                    byte_7E0FFD++;
                    continue;
                }
                byte q2 = (byte)((py >> 4) << 2);
                byte q6 = (byte)((px >> 4) + q2);
                byte q5 = (byte)(px & 0xf | py << 4);
                Set_sprite_where_in_overworld(q5 | q6 << 8, (byte)(pt + 1));
            }
            return;
        }
        sprcoll_x_base = (ushort)((overworld_area_index & 7) << 9);
        sprcoll_y_base = (ushort)(((overworld_area_index & 0x3f) >> 2 & 0xe) << 8);
        sprcoll_x_size = sprcoll_y_size = (ushort)(kOverworldAreaSprcollSizes[(byte)overworld_area_index] << 8);
        byte[] srcData = Assets.GetAssetPtr(Assets.kOverworldSprites_idx);
        int src = Overworld.GetOverworldSpritePtr(overworld_area_index);
        byte b;

        for (; (b = srcData[src + 0]) != 0xff; src += 3) {
            if (GameHost.World.HidesGameSprite(overworld_area_index, srcData[src + 1], srcData[src + 0]))
                continue;   // port: a game sprite a mod took away
            if (srcData[src + 2] == 0xf4) {
                byte_7E0FFD++;
                continue;
            }
            byte r2 = (byte)((srcData[src + 0] >> 4) << 2);
            byte r6 = (byte)((srcData[src + 1] >> 4) + r2);
            byte r5 = (byte)(srcData[src + 1] & 0xf | srcData[src + 0] << 4);
            Set_sprite_where_in_overworld(r5 | r6 << 8, (byte)(srcData[src + 2] + 1));
        }
        if (GameHost.World.ExtraSpritesIn(overworld_area_index) is { } extra)   // port: the sprites mods placed in the game's area
            foreach (var (px, py, pt) in extra)
            {
                byte q2 = (byte)((py >> 4) << 2);
                byte q6 = (byte)((px >> 4) + q2);
                byte q5 = (byte)(px & 0xf | py << 4);
                Set_sprite_where_in_overworld(q5 | q6 << 8, (byte)(pt + 1));
            }
    }

    // --- Tile collision ---

    public static bool Sprite_CheckTileProperty(int k, int j)
    {
        ushort x, y;
        bool in_bounds;
        j >>= 1;
        if (player_is_indoors != 0 && DungBigRoom.Active)
        {
            // port: a mod's big room: world places, inside the whole rectangle (GetTileAttribute reads the part's)
            x = (ushort)(cur_sprite_x + kSprite_Func5_X[j]);
            y = (ushort)(cur_sprite_y + kSprite_Func5_Y[j]);
            in_bounds = DungBigRoom.Inside(x, y);
        }
        else if (player_is_indoors != 0)
        {
            x = (ushort)((cur_sprite_x + 8 & 0x1ff) + kSprite_Func5_X[j] - 8);
            y = (ushort)((cur_sprite_y + 8 & 0x1ff) + kSprite_Func5_Y[j] - 8);
            in_bounds = (x < 0x200) && (y < 0x200);
        }
        else
        {
            x = (ushort)(cur_sprite_x + kSprite_Func5_X[j]);
            y = (ushort)(cur_sprite_y + kSprite_Func5_Y[j]);
            in_bounds = OpenWorld.Active ? x < 0x1000 && y < 0x1000   // port: the open world: the whole world's ground
                : (ushort)(x - sprcoll_x_base) < sprcoll_x_size && (ushort)(y - sprcoll_y_base) < sprcoll_y_size;
        }
        if (!in_bounds)
        {
            if ((sprite_flags2[k] & 0x40) != 0) { sprite_state[k] = 0; return false; }
            else return true;
        }
        int b = Sprite_GetTileAttribute(k, ref x, y);
        if ((sprite_defl_bits[k] & 8) != 0)
        {
            byte a = kSprite_SimplifiedTileAttr[b];
            if (a == 4) { if (player_is_indoors == 0) sprite_E[k] = 4; }
            else if (a >= 1)
                return (sprite_tiletype >= 0x10 && sprite_tiletype < 0x14) ? Entity_CheckSlopedTileCollision(x, y) : true;
            return false;
        }
        if ((sprite_flags5[k] & 0x40) != 0)
        {
            byte tp = sprite_type[k];
            if ((tp == 0xd2 || tp == 0x8a) && b == 9) return false;
            if ((tp == 0x94 && sprite_E[k] == 0) || tp == 0xe3 || tp == 0x8c || tp == 0x9a || tp == 0x81)
                return (b != 8) && (b != 9);
        }
        if ((b == 8 || b == 9) && GameHost.Enemies.Wades(k)) return false;   // port: a mod's boss in water
        if ((b == 8 || b == 9 || b == 0x20) && GameHost.Enemies.Flies(k)) return false;   // port: a mod's flier
        if (kSprite_Func5_Tab3[b] == 0) return false;
        if (sprite_tiletype >= 0x10 && sprite_tiletype < 0x14) return Entity_CheckSlopedTileCollision(x, y);
        if (sprite_tiletype == 0x44)
        {
            if (sprite_F[k] != 0 && !Sign8(sprite_give_damage[k]))
            {
                // Some mothula bug fix because we changed damage class 4.
                if (sprite_type[k] == 0x88 && (enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0) {
                    if (sprite_hit_timer[k] == 0)
                        Ancilla_CheckDamageToSprite_preset(k, 6);
                } else {
                    if (!ParallelWorlds.Of123 || sprite_type[k] != 0x88) Ancilla_CheckDamageToSprite_preset(k, 4);
                    else if (sprite_hit_timer[k] == 0) Ancilla_CheckDamageToSprite_preset(k, 6);   // 21:FC20
                }
                if (sprite_hit_timer[k] != 0) { sprite_hit_timer[k] = 153; sprite_F[k] = 0; }
            }
        }
        else if (sprite_tiletype == 0x20)
            return (sprite_flags[k] & 1) == 0 || sprite_F[k] == 0;
        return true;
    }

    public static byte GetTileAttribute(int floor, ref ushort x, ushort y)
    {
        byte tiletype;
        if (player_is_indoors != 0)
        {
            int t = (floor >= 1) ? 0x1000 : 0;
            t += (x & 0x1f8) >> 3;
            t += (y & 0x1f8) << 3;
            tiletype = Get_dung_bg2_attr_table(t);
            if (DungBigRoom.TryAttr(x, y, t & 0x1000, out byte bigAttr))
                tiletype = bigAttr;   // port: a mod's big room: (x, y) in another part
        }
        else
        {
            x >>= 3;
            tiletype = TileDetect.Overworld_GetTileAttributeAtLocation(x, y);
        }
        sprite_tiletype = tiletype;
        return tiletype;
    }

    private static byte Sprite_GetTileAttribute(int k, ref ushort x, ushort y) => GetTileAttribute(sprite_floor[k], ref x, y);

    public static bool Entity_CheckSlopedTileCollision(ushort x, ushort y)
    {
        byte a = (byte)(y & 7);
        byte r6 = (byte)(sprite_tiletype - 0x10);
        byte b = (byte)kSlopedTile[r6 * 8 + (x & 7)];
        return (r6 < 2) ? (b >= a) : (a >= b);
    }

    public static void Sprite_ApplyConveyor(int k, int j)
    {
        if ((frame_counter & 1) == 0) return;
        ReadOnlySpan<sbyte> kConveyorAdjustment_X = [0, 0, -1, 1];
        ReadOnlySpan<sbyte> kConveyorAdjustment_Y = [-1, 1, 0, 0];
        Sprite_SetX(k, Sprite_GetX(k) + kConveyorAdjustment_X[j - 0x68]);
        Sprite_SetY(k, Sprite_GetY(k) + kConveyorAdjustment_Y[j - 0x68]);
    }

    public static byte Sprite_BounceFromTileCollision(int k)
    {
        int j = Sprite_CheckTileCollision(k);
        if ((j & 3) != 0) { sprite_x_vel[k] = (byte)(-(sbyte)sprite_x_vel[k]); sprite_G[k]++; }
        if ((j & 12) != 0) { sprite_y_vel[k] = (byte)(-(sbyte)sprite_y_vel[k]); sprite_G[k]++; return sprite_G[k]; }
        return 0;
    }

    // --- Additional stubs for functions called from other modules ---

    public static void Sprite_SpawnThrowableTerrain(byte what, ushort x, ushort y)
    {
        sound_effect_1 = (byte)(Misc.Link_CalculateSfxPan() | 29);
        Sprite_SpawnThrowableTerrain_silently(what, x, y);
    }

    public static void Sprite_SpawnImmediatelySmashedTerrain(byte what, ushort x, ushort y)
    {
        byte bak1 = flag_is_sprite_to_pick_up, bak2 = byte_7E0FB2;
        int kk = Sprite_SpawnThrowableTerrain_silently(what, x, y);
        if (kk >= 0) ThrowableScenery_TransmuteToDebris(kk);
        byte_7E0FB2 = bak2; flag_is_sprite_to_pick_up = bak1;
    }
    public static void Prepare_ApplyRumbleToSprites()
    {
        ReadOnlySpan<sbyte> kApplyRumble_X = [-32, -32, -32, 16];
        ReadOnlySpan<sbyte> kApplyRumble_Y = [-32, 32, -24, -24];
        ReadOnlySpan<byte> kApplyRumble_WH = [0x50, 0x50, 0x20, 0x20, 0x50, 0x50];
        int j = link_direction_facing >> 1;
        SpriteHitBox hb = default;
        ushort hx = (ushort)(link_x_coord + kApplyRumble_X[j]);
        ushort hy = (ushort)(link_y_coord + kApplyRumble_Y[j]);
        hb.r0_xlo = (byte)hx; hb.r8_xhi = (byte)(hx >> 8);
        hb.r1_ylo = (byte)hy; hb.r9_yhi = (byte)(hy >> 8);
        hb.r2 = kApplyRumble_WH[j]; hb.r3 = kApplyRumble_WH[j + 2];
        Entity_ApplyRumbleToSprites(ref hb);
    }
    public static void Sprite_CheckIfLifted_permissive(int k) { Sprite_ReturnIfLiftedPermissive(k); }
    public static bool Sprite_ReturnIfLifted(int k)
    {
        if ((submodule_index | button_b_frames | flag_unk1) != 0 || sprite_floor[k] != link_is_on_lower_level) return false;
        for (int j = ExtSpriteSlots.Last; j >= 0; j--) if (sprite_state[j] == 10) return false;   // port: the sprites of the extra slots too (15 with none)
        if (sprite_type[k] != 0xb && sprite_type[k] != 0x4a && (sprite_x_vel[k] | sprite_y_vel[k]) != 0) return false;
        if (link_is_running != 0) return false;
        return Sprite_ReturnIfLiftedPermissive(k);
    }
    private static bool Sprite_ReturnIfLiftedPermissive(int k)
    {
        if (link_is_running != 0) return false;
        if ((byte)(flag_is_sprite_to_pick_up_cached - 1) != cur_object_index)
        {
            SpriteHitBox hb = default;
            Link_SetupHitBox_conditional(ref hb);
            Sprite_SetupHitBox(k, ref hb);
            if (CheckIfHitBoxesOverlap(ref hb))
                byte_7E0FB2 = flag_is_sprite_to_pick_up = (byte)(k + 1);
            return false;
        }
        else
        {
            filtered_joypad_L = 0;
            sprite_E[k] = 0;
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x1d);
            sprite_unk4[k] = sprite_state[k];
            sprite_state[k] = 10;
            sprite_delay_main[k] = 16;
            sprite_unk3[k] = 0;
            sprite_I[k] = 0;
            link_direction_facing = kSprite_ReturnIfLifted_Dirs[Sprite_DirectionToFaceLink(k)];
            return true;
        }
    }
    public static bool Sprite_HandleDraggingByAncilla(int k)
    {
        int j = sprite_B[k];
        if (j-- == 0) return false;
        if (ancilla_type[j] == 0) { Sprite_HandleAbsorptionByPlayer(k); }
        else { sprite_x_lo[k] = ancilla_x_lo[j]; sprite_x_hi[k] = ancilla_x_hi[j]; sprite_y_lo[k] = ancilla_y_lo[j]; sprite_y_hi[k] = ancilla_y_hi[j]; sprite_z[k] = 0; }
        return true;
    }
    public static bool Sprite_ReturnIfPhasingOut(int k)
    {
        if (sprite_stunned[k] == 0 || (submodule_index | flag_unk1) != 0) return false;
        if ((frame_counter & 1) == 0) sprite_stunned[k]--;
        byte a = sprite_stunned[k];
        if (a == 0) sprite_state[k] = 0;
        else if (a >= 0x28 || (a & 1) != 0) return false;
        PrepOamCoordsRet info = default;
        Sprite_PrepOamCoordOrDoubleRet(k, ref info);
        return true;
    }
    public static void Sprite_CheckAbsorptionByPlayer(int k) { if (sprite_delay_aux4[k] == 0 && Sprite_CheckDamageToPlayer_1(k)) Sprite_HandleAbsorptionByPlayer(k); }
    static readonly byte[] kAbsorbable_Tab1 = { 0, 1, 1, 1, 2, 2, 2, 0, 1, 1, 2, 2, 1, 2, 2 };
    static readonly byte[] kAbsorbable_Tab2 = { 0, 0, 0, 0, 1, 2, 3, 0, 0, 4, 5, 0, 0, 0, 0, 2, 4, 6, 2 };
    static readonly short[] kNumberedAbsorbable_X = { 0, 0, 8, 0, 0, 8, 0, 0, 8, 0, 0, 2, 0, 0, 2, 0, 0, 0, };
    static readonly short[] kNumberedAbsorbable_Y = { 0, 0, 8, 0, 0, 8, 0, 0, 8, 0, 8, 8, 0, 8, 8, 0, 8, 8, };
    static readonly byte[] kNumberedAbsorbable_Char = { 0x6e, 0x6e, 0x68, 0x6e, 0x6e, 0x78, 0x6e, 0x6e, 0x79, 0x63, 0x73, 0x69, 0x63, 0x73, 0x6a, 0x63, 0x73, 0x73, };
    static readonly byte[] kNumberedAbsorbable_Ext = { 2, 2, 0, 2, 2, 0, 2, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, };

    public static bool SpriteDraw_AbsorbableTransient(int k, bool transient)  // 86d22f
    {
        if (transient && Sprite_ReturnIfPhasingOut(k))
            return false;
        if (sort_sprites_setting == 0 && player_is_indoors != 0)
            sprite_obj_prio[k] = 0x30;
        if (byte_7E0FC6 >= 3)
            return false;
        if (sprite_delay_aux2[k] != 0)
            Oam_AllocateFromRegionC(12);
        if (sprite_E[k] != 0) {
            if ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0)
                sprite_B[k] = 0;
            return true;
        }
        byte j = sprite_type[k];
        byte a = kAbsorbable_Tab2[j - 0xd8];
        if (a != 0) {
            Sprite_DrawNumberedAbsorbable(k, a);
            return false;
        }
        byte t = kAbsorbable_Tab1[j - 0xd8];
        if (t == 0) {
            SpriteDraw_SingleSmall(k);
            return false;
        }
        if (t == 2) {
            if (sprite_type[k] == 0xe6) {
                if (sprite_subtype[k] == 1)
                    goto draw_key;
                sprite_graphics[k] = 1;
            }
            SpriteDraw_SingleLarge(k);
            return false;
        }
    draw_key:
        Sprite_DrawThinAndTall(k);
        return false;
    }

    public static void Sprite_DrawNumberedAbsorbable(int k, int a)  // 86d2fa
    {
        a = (a - 1) * 3;
        PrepOamCoordsRet info = default;
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int n = (sprite_head_dir[k] < 1) ? 2 : 1;
        do {
            int j = n + a;
            Oam.SetOamHelper0(oam,
                          (ushort)(info.x + kNumberedAbsorbable_X[j]), (ushort)(info.y + kNumberedAbsorbable_Y[j]),
                          kNumberedAbsorbable_Char[j], info.flags,
                          kNumberedAbsorbable_Ext[j]);
        } while ((oam += 4) != 0 && --n >= 0);
        SpriteDraw_Shadow(k, ref info);
    }
    public static bool Sprite_ReturnIfRecoiling(int k)
    {
        if (sprite_F[k] == 0) return false;
        if ((sprite_F[k] & 0x7f) == 0) { sprite_F[k] = 0; return false; }
        byte yvbak = sprite_y_vel[k], xvbak = sprite_x_vel[k];
        if (--sprite_F[k] == 0 && ((byte)(sprite_x_recoil[k] + 0x20) >= 0x40 || (byte)(sprite_y_recoil[k] + 0x20) >= 0x40))
            sprite_F[k] = 144;
        int i = sprite_F[k];
        if (!Sign8((byte)i) && (frame_counter & kSprite2_ReturnIfRecoiling_Masks[i >> 2]) == 0)
        {
            sprite_y_vel[k] = sprite_y_recoil[k]; sprite_x_vel[k] = sprite_x_recoil[k];
            byte t;
            if (!Sign8(sprite_bump_damage[k]) && (t = (byte)(Sprite_CheckTileCollision(k) & 0xf)) != 0)
            {
                if (t < 4) sprite_x_recoil[k] = sprite_x_vel[k] = 0;
                else sprite_y_recoil[k] = sprite_y_vel[k] = 0;
            }
            else Sprite_MoveXY(k);
        }
        sprite_y_vel[k] = yvbak; sprite_x_vel[k] = xvbak;
        return sprite_type[k] != 0x7a;
    }
    public static void Guard_ParrySwordAttacks(int k)
    {
        if (link_is_on_lower_level != sprite_floor[k] || (link_incapacitated_timer | link_auxiliary_state) != 0 || Sign8(sprite_hit_timer[k])) return;
        SpriteHitBox hb = default;
        Sprite_DoHitBoxesFast(k, ref hb);
        if ((link_position_mode & 0x10) != 0 && !ParallelWorlds.Of123 || player_oam_y_offset == 0x80) { Sprite_AttemptDamageToLinkWithCollisionCheck(k); return; }
        Player_SetupActionHitBox(ref hb);
        if (Sign8(button_b_frames) || GameHost.Enemies.IsUnguarded(k) || !CheckIfHitBoxesOverlap(ref hb))   // port: IsUnguarded, no shield to parry with
        {
            Sprite_SetupHitBox(k, ref hb);
            if (!CheckIfHitBoxesOverlap(ref hb)) Sprite_AttemptDamageToLinkWithCollisionCheck(k);
            else Sprite_AttemptZapDamage(k);
            return;
        }
        if (sprite_type[k] != 0x6a) sprite_F[k] = kSprite_Func1_Tab[Misc.GetRandomNumber() & 7];
        link_incapacitated_timer = kSprite_Func1_Tab2[Misc.GetRandomNumber() & 7];
        SpriteAim.End();   // port: mods, away from Link
        ProjectSpeedRet pt = Sprite_ProjectSpeedTowardsLink(k, (byte)(Sign8((byte)(button_b_frames - 9)) ? 32 : 24));
        sprite_x_recoil[k] = (byte)(-(sbyte)pt.x); sprite_y_recoil[k] = (byte)(-(sbyte)pt.y);
        Sprite_ApplyRecoilToLink(k, (byte)(Sign8((byte)(button_b_frames - 9)) ? 8 : 16));
        Link_PlaceWeaponTink(); set_when_damaging_enemies = 0x90;
    }
    // port: the sprite A was asked for in the last frame, close enough to Link to do something with it (-1: none). Only for what
    // shows it (Game.Link.ActionOfA): the game never reads it.
    public static int AskedForA = -1;

    // port: the ware of a shop Link touches (-1: none), bought with A too; the C looks at A first, then asks if he touches it.
    public static int WareTouched = -1;

    /// <summary>A was just pressed, for a sprite close enough to Link to do something with it (the C's filtered_joypad_L &amp; 0x80).</summary>
    public static bool Sprite_PressedA(int k)
    {
        AskedForA = k;
        return (filtered_joypad_L & 0x80) != 0;
    }

    // The same for who answers only the Link that faces him (told as Sprite_DirectionToFaceLink tells it, that writes tmp_counter).
    private static bool Sprite_PressedAFacing(int k)
    {
        PairU8 below = Sprite_IsBelowLink(k), right = Sprite_IsRightOfLink(k);
        byte ym = Sign8(below.b) ? (byte)(-(sbyte)below.b) : below.b, xm = Sign8(right.b) ? (byte)(-(sbyte)right.b) : right.b;
        if (link_direction_facing == (xm >= ym ? right.a == 0 ? 4 : 6 : below.a == 0 ? 0 : 2))
            AskedForA = k;
        return (filtered_joypad_L & 0x80) != 0;
    }

    public static int Sprite_ShowSolicitedMessage(int k, ushort msg)
    {
        ReadOnlySpan<byte> kShowMessageFacing_Tab0 = [4, 6, 0, 2];
        dialogue_message_index = msg;
        if (!Sprite_CheckDamageToLink_same_layer(k) || Sprite_CheckIfLinkIsBusy() || !Sprite_PressedAFacing(k) || sprite_delay_aux4[k] != 0 || link_auxiliary_state == 2) return sprite_D[k];
        byte dir = Sprite_DirectionToFaceLink(k);
        if (link_direction_facing != kShowMessageFacing_Tab0[dir]) return sprite_D[k];
        Sprite_ShowMessageUnconditional(dialogue_message_index);
        sprite_delay_aux4[k] = 64;
        return dir ^ 0x103;
    }
    public static int Sprite_ShowMessageOnContact(int k, ushort msg)
    {
        dialogue_message_index = msg;
        if (!Sprite_CheckDamageToLink_same_layer(k) || link_auxiliary_state == 2) return sprite_D[k];
        Sprite_ShowMessageUnconditional(dialogue_message_index);
        return Sprite_DirectionToFaceLink(k) ^ 0x103;
    }
    public static bool Sprite_TutorialGuard_ShowMessageOnContact(int k, ushort msg)
    {
        dialogue_message_index = msg;
        byte bak2 = sprite_flags2[k], bak4 = sprite_flags4[k];
        sprite_flags2[k] = 0x80; sprite_flags4[k] = 0x07;
        bool rv = Sprite_CheckDamageToLink_same_layer(k);
        sprite_flags2[k] = bak2; sprite_flags4[k] = bak4;
        if (!rv) return rv;
        Sprite_NullifyHookshotDrag();
        link_is_running = 0; link_speed_setting = 0;
        if (link_auxiliary_state == 0) Sprite_ShowMessageMinimal();
        return rv;
    }
    public static void Sprite_HandleAbsorptionByPlayer(int k)
    {
        sprite_state[k] = 0;
        int t = sprite_type[k] - 0xd8;
        bool find = PotFinds.At(k) >= 0;   // port: what a mod put in a pot: it sounds as a key does
        Misc.SpriteSfx_QueueSfx3WithPan(k, kAbsorptionSfx[find ? 12 : t]);
        int give = GameHost.ItemFlow.PickUpItem(k);   // port: a mod may make the pick-up an item shown over Link
        if (give >= 0)
        {
            item_receipt_method = 0;
            Player.Link_ReceiveItem((byte)give, 0);
            if (t != 12 && t != 13)
                return;
        }
        if (find)
            return;   // port: (given by the mod, or by none)
        switch (t) {
            case 0: link_hearts_filler += 8; break;
            case 1: case 2: case 3: link_rupees_goal += kRupeesAbsorption[t - 1]; break;
            case 4: case 5: case 6: link_bomb_filler += kBombsAbsorption[t - 4]; break;
            case 7: link_magic_filler += 0x10; break;
            case 8: link_magic_filler = 0x80; break;
            case 9: link_arrow_filler += (byte)((sprite_head_dir[k] == 0) ? 5 : sprite_head_dir[k]); break;
            case 10: link_arrow_filler += 10; break;
            case 11: Misc.SpriteSfx_QueueSfx2WithPan(k, 0x31); link_hearts_filler += 56; break;
            case 12: if (give < 0) link_num_keys += 1; goto after_getkey;
            case 13: if (give < 0) { item_receipt_method = 0; Player.Link_ReceiveItem(0x32, 0); }
                after_getkey: sprite_N[k] = sprite_subtype[k];
                dung_savegame_state_bits |= (ushort)(kAbsorbBigKey[sprite_die_action[k]] << 8);
                Sprite_ManuallySetDeathFlagUW(k); break;
            case 14: link_shield_type = sprite_subtype[k];
                if ((Features.enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0) Palette_Load_Shield(); break;
        }
    }
    public static void ThrowableScenery_InteractWithSpritesAndTiles(int k) { Sprite_MoveXY(k); if (sprite_E[k] == 0) Sprite_CheckTileCollision(k); ThrownSprite_TileAndSpriteInteraction(k); }
    public static void ThrownSprite_TileAndSpriteInteraction(int k) { SpriteStunned_MainEx(k, true); }
    public static void ThrownSprite_CheckDamageToSprites(int k)
    {
        if (sprite_delay_aux4[k] != 0 || (sprite_x_vel[k] | sprite_y_vel[k]) == 0) return;
        for (int i = ExtSpriteSlots.Last; i >= 0; i--)   // port: the mods' sprites in the extra slots too (15 with none)
        {
            if (i != cur_object_index && sprite_type[k] != 0xd2 && sprite_state[i] >= 9 &&
                ((i ^ frame_counter) & 3 | sprite_ignore_projectile[i] | sprite_hit_timer[i]) == 0 && sprite_floor[k] == sprite_floor[i])
                ThrownSprite_CheckDamageToSingleSprite(k, i);
        }
        if (Partners.Strikes) Partners.Thrown(k);   // port: several players, who chose to hurt each other
    }
    private static bool s_byThrown;   // port: told with the blow (OnSpriteHit): a thrown thing and the sword share their classes, 1 and 3
    private static void ThrownSprite_CheckDamageToSingleSprite(int k, int j)
    {
        SpriteHitBox hb = default;
        hb.r0_xlo = sprite_x_lo[k]; hb.r8_xhi = sprite_x_hi[k]; hb.r2 = 15;
        int t = sprite_y_lo[k] - sprite_z[k];
        int u = (t & 0xff) + 8;
        hb.r1_ylo = (byte)u; hb.r9_yhi = (byte)(sprite_y_hi[k] + (u >> 8) - (t < 0 ? 1 : 0)); hb.r3 = 8;
        Sprite_SetupHitBox(j, ref hb);
        if (!CheckIfHitBoxesOverlap(ref hb)) return;
        if (sprite_type[j] == 0x3f) Sprite_PlaceWeaponTink(k);
        else { byte a = (byte)((sprite_type[k] == 0xec && sprite_C[k] == 2 && player_is_indoors == 0) ? 1 : 3); s_byThrown = true; Ancilla_CheckDamageToSprite_preset(j, a); s_byThrown = false; sprite_x_recoil[j] = (byte)(sprite_x_vel[k] * 2); sprite_y_recoil[j] = (byte)(sprite_y_vel[k] * 2); sprite_delay_aux4[k] = 16; }
        Sprite_ApplyRicochet(k);
    }
    public static void Sprite_ApplyRicochet(int k) { Sprite_InvertSpeed_XY(k); Sprite_HalveSpeed_XY(k); ThrowableScenery_TransmuteIfValid(k); }
    public static void ThrowableScenery_TransmuteIfValid(int k) { if (sprite_type[k] != 0xec) return; repulsespark_timer = 0; ThrowableScenery_TransmuteToDebris(k); }
    public static void ThrowableScenery_TransmuteToDebris(int k)
    {
        byte a = sprite_graphics[k];
        if (a != 0) { Ram.g_ram[0xB9C] = a; Sprite_SpawnSecret(k); Ram.g_ram[0xB9C] = 0; }
        a = (byte)(LooseThings.IsIndoors(k) ? 0 : sprite_C[k]);   // port: a thing brought from elsewhere sounds as it does there
        sound_effect_1 = 0; Misc.SpriteSfx_QueueSfx2WithPan(k, kSprite_Func21_Sfx[a]); Sprite_ScheduleForBreakage(k);
    }
    public static void Sprite_SpawnLeapingFish(int k)
    {
        int j = Sprite_SpawnDynamically(k, 0xd2, out SpriteSpawnInfo info);
        if (j < 0) return;
        Sprite_SetSpawnedCoordinates(j, ref info);
        sprite_ai_state[j] = 2; sprite_delay_main[j] = 48;
        if (sprite_type[k] == 0xd2) sprite_A[j] = 0xd2;
    }
    public static void Sprite_AttemptDamageToLinkPlusRecoil(int k)
    {
        if ((countdown_for_blink | link_disable_sprite_damage) != 0) return;
        link_incapacitated_timer = 19; Sprite_ApplyRecoilToLink(k, 24); link_auxiliary_state = 1;
        link_give_damage = (byte)PlayerDamage(sprite_bump_damage[k] & 0xf, link_armor);
        if (sprite_type[k] == 0x61 && sprite_C[k] != 0) { link_actual_vel_x = (byte)(sprite_x_vel[k] * 2); link_actual_vel_y = (byte)(sprite_y_vel[k] * 2); }
    }
    public static void Sprite_AttemptDamageToLinkWithCollisionCheck(int k)
    {
        if (((k ^ frame_counter) & 1) != 0) return;
        SpriteHitBox hb = default; Sprite_DoHitBoxesFast(k, ref hb); Link_SetupHitBox_conditional(ref hb);
        if (CheckIfHitBoxesOverlap(ref hb)) Sprite_AttemptDamageToLinkPlusRecoil(k);
    }
    public static void Sprite_PlaceWeaponTink(int k) { if (repulsespark_timer != 0) return; Misc.SpriteSfx_QueueSfx2WithPan(k, 5); Sprite_PlaceRupulseSpark_2(k); }
    public static void Sprite_PlaceRupulseSpark_2(int k)
    {
        ushort x = (ushort)(Sprite_GetX(k) - BG2HOFS_copy2);
        ushort y = (ushort)(Sprite_GetY(k) - BG2VOFS_copy2);
        if ((x & ~0xff) != 0 || (y & ~0xff) != 0) return;
        repulsespark_x_lo = sprite_x_lo[k]; repulsespark_y_lo = sprite_y_lo[k];
        repulsespark_timer = 5; repulsespark_floor_status = sprite_floor[k];
    }
    public static void Link_PlaceWeaponTink()
    {
        if (repulsespark_timer != 0) return;
        repulsespark_timer = 5;
        int t = (byte)SpriteAim.LinkX + player_oam_x_offset;
        repulsespark_x_lo = (byte)t;
        t = (byte)SpriteAim.LinkY + player_oam_y_offset + (t >> 8);
        repulsespark_y_lo = (byte)t;
        repulsespark_floor_status = link_is_on_lower_level;
        sound_effect_1 = (byte)(Misc.Link_CalculateSfxPan() | 5);
    }
    public static void Player_SetupActionHitBox(ref SpriteHitBox hb)
    {
        if (link_is_running != 0)
        {
            int j = link_direction_facing >> 1;
            int x = SpriteAim.LinkX + (kPlayerActionBoxRun_XLo[j] | kPlayerActionBoxRun_XHi[j] << 8);
            int y = SpriteAim.LinkY + (kPlayerActionBoxRun_YLo[j] | kPlayerActionBoxRun_YHi[j] << 8);
            hb.r0_xlo = (byte)x; hb.r8_xhi = (byte)(x >> 8); hb.r1_ylo = (byte)y; hb.r9_yhi = (byte)(y >> 8); hb.r2 = hb.r3 = 16;
        }
        else
        {
            int t = 0;
            if ((link_item_in_hand & 10) == 0 && (link_position_mode & 0x10) == 0)
            {
                if (Sign8(button_b_frames))
                {
                    int x = SpriteAim.LinkX - 14, y = SpriteAim.LinkY - 10;
                    hb.r0_xlo = (byte)x; hb.r8_xhi = (byte)(x >> 8); hb.r1_ylo = (byte)y; hb.r9_yhi = (byte)(y >> 8); hb.r2 = 44; hb.r3 = 45; return;
                }
                else if (kPlayer_SetupActionHitBox_Tab4[button_b_frames] != 0) { hb.r8_xhi = 0x80; return; }
                t = link_direction_facing * 8 + button_b_frames + 1;
            }
            int xx = SpriteAim.LinkX + (sbyte)(kPlayer_SetupActionHitBox_X[t] + player_oam_x_offset);
            int yy = SpriteAim.LinkY + (sbyte)(kPlayer_SetupActionHitBox_Y[t] + player_oam_y_offset);
            hb.r0_xlo = (byte)xx; hb.r8_xhi = (byte)(xx >> 8); hb.r1_ylo = (byte)yy; hb.r9_yhi = (byte)(yy >> 8);
            hb.r2 = (byte)kPlayer_SetupActionHitBox_W[t]; hb.r3 = (byte)kPlayer_SetupActionHitBox_H[t];
        }
    }
    public static void Link_SetupHitBox_conditional(ref SpriteHitBox hb) { if (link_disable_sprite_damage != 0) hb.r9_yhi = 0x80; else Link_SetupHitBox(ref hb); }
    public static void Link_UpdateHitBoxWithSword(ref SpriteHitBox hb)
    {
        if (link_spin_attack_step_counter != 0 || Sign8(button_b_frames) || kPlayer_SetupActionHitBox_Tab4[button_b_frames] != 0) return;
        int t = link_direction_facing * 8 + button_b_frames + 1;
        int x = SpriteAim.LinkX + (sbyte)(kPlayer_SetupActionHitBox_X[t] + player_oam_x_offset);
        int y = SpriteAim.LinkY + (sbyte)(kPlayer_SetupActionHitBox_Y[t] + player_oam_y_offset);
        int r;
        hb.r2 = (byte)kPlayer_SetupActionHitBox_W[t];
        if (hb.r2 - 2 >= 0) { r = Math.Min(6, hb.r2 - 2); hb.r2 -= (byte)r; x += r >> 1; }
        hb.r3 = (byte)kPlayer_SetupActionHitBox_H[t];
        if (hb.r3 - 2 >= 0) { r = Math.Min(6, hb.r3 - 2); hb.r3 -= (byte)r; y += r >> 1; }
        hb.r0_xlo = (byte)x; hb.r8_xhi = (byte)(x >> 8); hb.r1_ylo = (byte)y; hb.r9_yhi = (byte)(y >> 8);
    }
    public static void Sprite_DoHitBoxesFast(int k, ref SpriteHitBox hb)
    {
        if ((dungmap_var8 >> 8) == 0x80) { hb.r10_spr_xhi = 0x80; return; }
        int t = Sprite_GetX(k) + (sbyte)(byte)(dungmap_var8 >> 8);
        hb.r4_spr_xlo = (byte)t; hb.r10_spr_xhi = (byte)(t >> 8);
        t = Sprite_GetY(k) + (sbyte)(byte)dungmap_var8;
        hb.r5_spr_ylo = (byte)t; hb.r11_spr_yhi = (byte)(t >> 8);
        hb.r6_spr_xsize = hb.r7_spr_ysize = (byte)((sprite_type[k] == 0x6a) ? 16 : 3);
    }
    public static void Entity_ApplyRumbleToSprites(ref SpriteHitBox hb)
    {
        for (int j = ExtSpriteSlots.Last; j >= 0; j--)   // port: the game's sprites of the extra slots too (15 with none), not a mod's own
        {
            if ((sprite_defl_bits[j] & 2) == 0 || sprite_E[j] == 0 || ExtSpriteSlots.IsMods(j)) continue;
            if (byte_7E0FC6 != 0xe) { Sprite_SetupHitBox(j, ref hb); if (!CheckIfHitBoxesOverlap(ref hb)) continue; }
            sprite_E[j] = 0; sound_effect_2 = 0x30; sprite_z_vel[j] = 0x30; sprite_x_vel[j] = 0x10;
            sprite_delay_aux3[j] = 0x30; sprite_stunned[j] = 255;
            if (sprite_type[j] == 0xd8) Sprite_TransmuteToBomb(j);
        }
    }
    public static int Ancilla_SpawnFallingPrize(byte item) { return Ancilla.AncillaAdd_FallingPrize(0x29, item, 4); }
    public static void Sprite_DrawDistress_custom(ushort xin, ushort yin, byte time)  // 86a733
    {
        Oam_AllocateFromRegionA(0x10);
        if ((time & 0x18) == 0)
            return;
        int i = 3;
        int oam = Oam.GetOamCurPtr();
        do
        {
            Oam.SetOamHelper0(oam, (ushort)(xin + kSpriteDistress_X[i]), (ushort)(yin + kSpriteDistress_Y[i]),
                              0x83, 0x22, 0);
            oam += 4;
        } while (--i >= 0);
    }
    public static void Flame_Draw(int k)
    {
        DrawMultipleData[] kFlame_Dmd = {
            new(0,  0, 0x018e, 2),
            new(0,  0, 0x018e, 2),
            new(0,  0, 0x01a0, 2),
            new(0,  0, 0x01a0, 2),
            new(0,  0, 0x418e, 2),
            new(0,  0, 0x418e, 2),
            new(0,  0, 0x41a0, 2),
            new(0,  0, 0x41a0, 2),
            new(0,  0, 0x01a2, 2),
            new(0,  0, 0x01a2, 2),
            new(0, -6, 0x01a4, 0),
            new(8, -6, 0x01a5, 0),
        };
        Sprite_DrawMultiple(k, kFlame_Dmd, sprite_graphics[k] * 2, 2);
    }
    public static void Sprite_Func8(int k) { sprite_state[k] = 1; sprite_delay_main[k] = 0x1f; sound_effect_1 = 0; Misc.SpriteSfx_QueueSfx2WithPan(k, 0x20); }
    public static void Sprite_Func22(int k)
    {
        sound_effect_1 = (byte)(Misc.Sprite_CalculateSfxPan(k) | 0x28);
        sprite_state[k] = 3; sprite_delay_main[k] = 15; sprite_ai_state[k] = 0;
        Misc.GetRandomNumber(); sprite_flags2[k] = 3;
    }
    public static void ThrowableScenery_ScatterIntoDebris(int k)
    {
        ReadOnlySpan<sbyte> kScatterDebris_X = [-8, 8, -8, 8];
        ReadOnlySpan<sbyte> kScatterDebris_Y = [-8, -8, 8, 8];
        if (!Sign8(sprite_C[k]) && sprite_C[k] >= 6)
        {
            for (int i = 3; i >= 0; i--)
            {
                int j = Sprite_SpawnDynamically(k, 0xec, out SpriteSpawnInfo info);
                if (j >= 0)
                {
                    sprite_z[j] = sprite_z[k];
                    Sprite_SetX(j, info.r0_x + kScatterDebris_X[i]);
                    Sprite_SetY(j, info.r2_y + kScatterDebris_Y[i]);
                    sprite_C[j] = 1;
                    Sprite_ScheduleForBreakage(j);
                    sprite_oam_flags[j] = (byte)(sprite_C[k] < 7 ? 12 : 0);
                }
            }
            sprite_state[k] = 0;
        }
        else
        {
            sprite_state[k] = 0;
            PrepOamCoordsRet info2 = default;
            if (Sprite_PrepOamCoordOrDoubleRet(k, ref info2))
                return;
            int j = 29;
            while (garnish_type[j] != 0 && j > 0) j--;
            garnish_type[j] = 22;
            garnish_active = 22;
            garnish_x_lo[j] = sprite_x_lo[k];
            garnish_x_hi[j] = sprite_x_hi[k];
            ushort y = (ushort)(Sprite_GetY(k) - sprite_z[k] + 0x10);
            garnish_y_lo[j] = (byte)y;
            garnish_y_hi[j] = (byte)(y >> 8);
            garnish_oam_flags[j] = (byte)info2.flags;
            garnish_floor[j] = sprite_floor[k];
            garnish_countdown[j] = 31;
            garnish_sprite[j] = sprite_C[k];
            if (sprite_C[k] is 2 or 4 && LooseThings.IsIndoors(k) != (player_is_indoors != 0))
                garnish_sprite[j] = (byte)(player_is_indoors != 0 ? 3 : 1);   // port: a bush in a room is leaves (rooms have those of cut grass), a pot outdoors shards
        }
    }
    public static void Sprite_DoTheDeath(int k)
    {
        byte type = sprite_type[k];
        if (type == 0xBE) sprite_G[0]--;
        if (type == 0xaa && sprite_E[k] != 0)
        {
            byte bak = sprite_subtype[k]; PrepareEnemyDrop(k, kPikitDropItems[sprite_E[k] - 1]); sprite_subtype[k] = bak;
            if (bak == 1) { sprite_oam_flags[k] = 9; sprite_flags3[k] = 0xf0; }
            sprite_head_dir[k]++; return;
        }
        if (type == 0x45 && GameHost.Story.WorldStep() == 2 && (byte)overworld_area_index == 0x18) music_control = 7;
        byte drop_item = sprite_die_action[k];
        if (drop_item != 0 && !(drop_item == 3 && GameHost.Items.NoPrize(k)))   // port: mods (a loot table in place of a stunned one's rupee)
        {
            sprite_subtype[k] = sprite_N[k]; sprite_N[k] = 255;
            byte arg = (byte)((drop_item == 1) ? 0xe4 : (drop_item == 3) ? GameHost.PrizeOr(0xd9, GameHost.Items.StunPrize) : 0xe5);   // port: Game.ItemFunctions
            PrepareEnemyDrop(k, arg); return;
        }
        byte prize = (byte)(sprite_flags5[k] & 0xf);
        if (prize-- != 0 && !GameHost.Items.NoPrize(k))   // port: mods (a loot table in its place)
        {
            byte luck = item_drop_luck;
            if (luck != 0) { if (++luck_kill_counter >= 10) item_drop_luck = 0; if (luck == 1) { ForcePrizeDrop(k, prize, 1); return; } }
            else { byte mask = (GameHost.Items.PrizeMasks ?? kPrizeMasks)[prize]; if (mask != 255 && ((sram_progress_indicator == 1 ? FightDraws.Draw(FightDraws.EnemyDrops) : Misc.GetRandomNumber()) & mask) == 0) { ForcePrizeDrop(k, prize, prize); return; } }   // port: the game data's chances
        }
        sprite_state[k] = 0; SpriteDeath_Func4(k);
    }
    private static void SpriteDeath_Func4(int k)
    {
        if (sprite_type[k] == 0xa2 && Sprite_CheckIfBossScreenIsClear(k)) Ancilla_SpawnFallingPrize(4);
        Sprite_ManuallySetDeathFlagUW(k); num_sprites_killed++;
        if (sprite_type[k] == 0x40) { sprite_state[k] = 9; sprite_graphics[k] = 4; SpriteDeath_MainEx(k, true); }
    }
    public static void SpriteDeath_DrawPoof(int k)
    {
        if (dung_hdr_collision == 4) sprite_obj_prio[k] = 0x30;
        PrepOamCoordsRet info = default;
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info)) return;
        byte r12 = (byte)((sprite_flags3[k] & 0x20) >> 3);
        int oam = Oam.GetOamCurPtr();
        int i = ((sprite_delay_main[k] & 0x1c) ^ 0x1c) + 3, n = 3;
        for (; ; )
        {
            if (kPerishOverlay_Char[i] != 0)
            {
                int addr = oam;
                Ram.g_ram[addr + 2] = kPerishOverlay_Char[i];
                Ram.g_ram[addr + 1] = (byte)((byte)(dungmap_var7 >> 8) - r12 + kPerishOverlay_Y[i]);
                Ram.g_ram[addr] = (byte)((byte)dungmap_var7 - r12 + kPerishOverlay_X[i]);
                Ram.g_ram[addr + 3] = (byte)((info.flags & 0x30) | kPerishOverlay_Flags[i]);
            }
            oam += 4; i--;
            if (--n < 0) break;
        }
        Sprite_CorrectOamEntries(k, 3, 0);
    }
    public static void Sprite_CalculateSwordDamage(int k, byte netClass)
    {
        if ((sprite_flags3[k] & 0x40) != 0) return;
        sprite_unk1[k] = link_is_running;
        byte a = (byte)(link_sword_type - 1);
        if (a == 3 && sprite_type[k] == 0x88 && GameFaults.Corrected(GameFaults.MothulaFearsGoldenSword)) a = 2;   // port: as the tempered sword (mods)
        if (ParallelWorlds.Of123 && link_sword_type is 0 or 0xff) a = 0x20;   // 21:FDA0: nothing, past the table
        else if (link_is_running == 0) a |= (byte)(Sign8(button_b_frames) ? 4 : Sign8((byte)(button_b_frames - 9)) ? 0 : 8);
        // port: with no sword (0, or 0xFF given to the smiths) a is past the table: the C reads the bytes after it;
        // only reached with no sword (the hammer, which sets its own class just below, a dash): 0 there, no crash
        damage_type_determiner = a < kSprite_Func14_Damage.Length ? kSprite_Func14_Damage[a] : (byte)0;
        if (ParallelWorlds.Of123 && link_position_mode == 0x10) damage_type_determiner = netClass;   // 21:FD90: the net's hit, by how far up or down Link stands
        if ((link_item_in_hand & 10) != 0) damage_type_determiner = 3;
        link_sword_delay_timer = 4; set_when_damaging_enemies = 16;
        ByHand = true;
        Sprite_ApplyCalculatedDamage(k, 0x9d);
        ByHand = false;
    }
    /// <summary>Port: the blow being dealt is of the sword (or the hammer) in his hand, not of a beam (told with it, OnSpriteHit).</summary>
    public static bool ByHand { get; private set; }
    /// <summary>Port: what a weapon's damage class does to a kind of enemy (251 and up: it stuns, freezes and so on), for the AIs of mods.</summary>
    internal static int DamageTo(int type, int cls)
    {
        if (type >= 0xD8) return 0;
        int hurt = GameHost.Enemies.HurtLike((byte)type);
        int di = cls * 8 | GameHost.Enemies.WeaponRow(hurt, cls, Get_enemy_damage_data(hurt * 16 | cls));
        return GameHost.Items.WeaponDamage(di, kEnemyDamages[di]);
    }
    /// <summary>Port: the class a plain cut of a sword has.</summary>
    internal static int SwordClass(int sword) => sword is >= 1 and <= 4 ? kSprite_Func14_Damage[sword - 1] : 0;
    public static void Sprite_ApplyCalculatedDamage(int k, int a)
    {
        if ((sprite_flags3[k] & 0x40) != 0 || sprite_type[k] >= 0xD8) return;
        // port: a mod's sprite type may be hurt as another (Game.Sprites[..].HurtLike), or its own way (.WeaponRows)
        int hurt = GameHost.Enemies.HurtLike(sprite_type[k]);
        int di = damage_type_determiner * 8 | GameHost.Enemies.WeaponRow(hurt, damage_type_determiner, ParallelWorlds.DamageColumn(sprite_type[k]) ?? Get_enemy_damage_data(hurt * 16 | damage_type_determiner));
        byte dmg = GameHost.Items.WeaponDamage(di, ParallelWorlds.Of123 && di == 0x4a ? ParallelWorlds.SilverArrowDamage() : di < kEnemyDamages.Length ? kEnemyDamages[di] : ParallelWorlds.On ? VersionTables.Bytes("kPw_DamagesPast", kEnemyDamages)[di & 0x7f] : (byte)0);   // port: the game data's own damages (the editor's database)
        // port: Game.ItemFunctions: a stun (251 and up) by the boomerang (class 0) or the hookshot (7) taken away does nothing
        if (dmg >= 251 && (damage_type_determiner == 0 && (GameHost.Items.Stuns & 1) == 0 || damage_type_determiner == 7 && (GameHost.Items.Stuns & 2) == 0))
            dmg = 0;
        Sprite_GiveDamage(k, dmg, (byte)a);
    }
    public static void Sprite_GiveDamage(int k, byte dmg, byte r0_hit_timer)
    {
        dmg = GameHost.Enemies.Resisted(k, damage_type_determiner, (link_item_in_hand & 10) != 0, s_byThrown, dmg);   // port: a mod's strengths and weaknesses
        if (dmg == 249) { Sprite_Func18(k, GameHost.Items.PowderFairy); return; }   // port: Game.ItemFunctions
        if (dmg == 250) { Sprite_Func18(k, 0x8f); sprite_ai_state[k] = 2; sprite_z_vel[k] = 32; sprite_oam_flags[k] = 8; sprite_F[k] = 0; sprite_hit_timer[k] = 0; sprite_health[k] = 0; sprite_bump_damage[k] = 1; sprite_flags5[k] = 1; return; }
        if (dmg >= sprite_give_damage[k]) sprite_give_damage[k] = dmg;
        GameHost.Enemies.OnSpriteHit(k, damage_type_determiner, (link_item_in_hand & 10) != 0, s_byThrown);   // port: what hit it (mods)
        if (dmg == 0) { if (damage_type_determiner != 10) { if ((sprite_flags[k] & 4) != 0) goto flag4; link_sword_delay_timer = 0; } sprite_hit_timer[k] = 0; sprite_give_damage[k] = 0; return; }
        if (dmg >= 254 && sprite_state[k] == 11) { sprite_hit_timer[k] = 0; sprite_give_damage[k] = 0; return; }
        if (sprite_type[k] == 0x9a && sprite_give_damage[k] < 0xf0) { sprite_state[k] = 9; sprite_ai_state[k] = 4; sprite_delay_main[k] = 15; Misc.SpriteSfx_QueueSfx2WithPan(k, 0x28); return; }
        if (sprite_type[k] == 0x1b) { Misc.SpriteSfx_QueueSfx2WithPan(k, 5); Sprite_ScheduleForBreakage(k); Sprite_PlaceWeaponTink(k); return; }
        sprite_hit_timer[k] = r0_hit_timer;
        if (sprite_type[k] != 0x92 || sprite_C[k] >= 3)
        {
            byte sfx = (byte)((sprite_flags[k] & 2) != 0 ? 0x21 : (sprite_flags5[k] & 0x10) != 0 ? 0x1c : 8);
            sound_effect_2 = (byte)(sfx | Misc.Sprite_CalculateSfxPan(k));
        }
    flag4:
        byte tp = sprite_type[k];
        sprite_F[k] = (byte)((damage_type_determiner >= 13) ? 0 : (tp == 9) ? 20 : (tp == 0x53 || tp == 0x18) ? 11 : 15);
    }
    public static void Sprite_Func15(int k, int a) { damage_type_determiner = (byte)a; Sprite_ApplyCalculatedDamage(k, a == 8 ? 0x35 : 0x20); }
    public static void Ancilla_CheckDamageToSprite_preset(int k, int a)
    {
        if (a == 15 && sprite_z[k] != 0) return;
        if (a != 0 && a != 7) { Sprite_Func15(k, a); return; }
        Sprite_Func15(k, a);
        if (sprite_give_damage[k] != 0 || repulsespark_timer != 0) return;
        repulsespark_timer = 5;
        int j = byte_7E0FB6;
        repulsespark_x_lo = (byte)(ancilla_x_lo[j] + 4); repulsespark_y_lo = ancilla_y_lo[j];
        repulsespark_floor_status = link_is_on_lower_level; sound_effect_1 = 0; Misc.SpriteSfx_QueueSfx2WithPan(k, 5);
    }
    public static void Sprite_Func18(int k, byte new_type) { sprite_type[k] = new_type; SpritePrep_LoadProperties(k); Sprite_SpawnPoofGarnish(k); sound_effect_2 = 0; Misc.SpriteSfx_QueueSfx3WithPan(k, 0x32); sprite_hit_timer[k] = 0; sprite_give_damage[k] = 0; }
    public static void Sprite_Func3(int k) { sprite_state[k] = 6; sprite_delay_main[k] = 31; sprite_flags2[k] = 3; }
    public static void ForcePrizeDrop(int k, byte prize, byte slot)
    {
        prize = (byte)(prize * 8 | Get_prizes_arr1(slot));
        Set_prizes_arr1(slot, (byte)((Get_prizes_arr1(slot) + 1) & 7));
        PrepareEnemyDrop(k, GameHost.Items.Prize(GameHost.Items.PrizePacks?[prize] ?? kPrizeItems[prize]));   // port: Game.ItemFunctions
    }
    public static void PrepareEnemyDrop(int k, byte item)
    {
        sprite_type[k] = item;
        if (item == 0xe5) SpritePrep_BigKey_load_graphics(k);
        else if (item == 0xe4) SpritePrep_KeySetItemDrop(k);
        sprite_state[k] = 9; byte zbak = sprite_z[k]; SpritePrep_LoadProperties(k); sprite_ignore_projectile[k]++;
        byte pz = kPrizeZ[sprite_type[k] - 0xd8];
        sprite_z_vel[k] = (byte)(pz & 0xf0);
        Sprite_SetX(k, Sprite_GetX(k) + (pz & 0xf));
        sprite_z[k] = zbak; sprite_delay_aux4[k] = 21; sprite_stunned[k] = 255;
        SpriteDeath_Func4(k);
    }
    public static void Sprite_SpawnSecret(int k)
    {
        int outdoorMask = GameHost.Items.SecretOutdoorMask;   // port: the game data's chance outdoors (the game's 8)
        if (player_is_indoors == 0 && (outdoorMask < 0 || (Misc.GetRandomNumber() & outdoorMask) != 0)) return;
        int b = Ram.g_ram[0xB9C]; // BYTE(dung_secrets_unk1)
        if (b == 0) return;
        if (PotFinds.Spawn(k, b)) return;   // port: a mod's
        if (b != 8 && GameHost.Items.NoSecret(player_is_indoors != 0 ? 5 : sprite_C[k] switch { 3 => 1, 2 => 2, 4 => 3, >= 6 => 6, _ => 4 })) return;   // port: mods (a loot table in its place)
        int own = GameHost.Items.SecretSprite(b);   // port: a mod's (Game.Items.Functions.SecretGives)
        if (own < 0 && b == 4) b = 19 + (Misc.GetRandomNumber() & 3);
        byte secretItem = own >= 0 ? (byte)own : (GameHost.Items.SecretItems ?? kSpawnSecretItems)[b - 1];   // port: the game data's own
        if (secretItem == 0) return;
        int j = Sprite_SpawnDynamically(k, GameHost.Items.HiddenPrize(secretItem), out SpriteSpawnInfo info);   // port: Game.ItemFunctions
        if (j < 0) return;
        sprite_ai_state[j] = kSpawnSecretItem_SpawnFlag[b - 1]; sprite_ignore_projectile[j] = kSpawnSecretItem_IgnoreProj[b - 1];
        sprite_z_vel[j] = kSpawnSecretItem_ZVel[b - 1]; Sprite_SetX(j, (ushort)(info.r0_x + kSpawnSecretItem_XLo[b - 1]));
        Sprite_SetY(j, info.r2_y); sprite_z[j] = info.r4_z; sprite_graphics[j] = 0;
        sprite_delay_aux4[j] = 32; sprite_delay_aux2[j] = 48;
        byte type = sprite_type[j];
        if (type == 0xe4) { SpritePrep_SmallKey(j); sprite_stunned[j] = 255; }
        else if (type == 0xb) { sound_effect_1 = 0x30; if (RoomStore.RoomByte(dungeon_room_index2, 1)) sprite_subtype[j] = 1; sprite_stunned[j] = 255; }
        else if (type == 0x41 || type == 0x42) { sound_effect_2 = 4; sprite_give_damage[j] = 0; sprite_hit_timer[j] = 160; }
        else if (type == 0x3e) sprite_oam_flags[j] = 9;
        else { sprite_stunned[j] = 255; if (type == 0x79) sprite_A[j] = 32; }
    }
    public static void SpritePrep_LoadPalette(int k)
    {
        int f = kSpriteInit_Flags3[sprite_type[k]]; sprite_flags3[k] = (byte)f; sprite_oam_flags[k] = (byte)(f & 15);
    }
    public static bool Sprite_SetupHitBox00(int k)
    {
        if (GameHost.Enemies.BodyOf(k) != null)
        {
            SpriteHitBox hb = default;   // port: a mod's body for this sprite
            Link_SetupHitBox(ref hb);
            Sprite_SetupHitBox(k, ref hb);
            return CheckIfHitBoxesOverlap(ref hb);
        }
        if (GameHost.Enemies.HitBoxScale(k) is var s && s != 1000)
            return ExtSpriteSize.TouchesLink(k, s);   // port: a mod's size for this sprite
        return (ushort)(SpriteAim.LinkX - cur_sprite_x + 11) < 23 && (ushort)(SpriteAim.LinkY - cur_sprite_y + sprite_z[k] + 16) < 24;
    }
    public static void SpriteExplode_SpawnEA(int k)
    {
        tmp_counter = sprite_type[k];
        if (ParallelWorlds.On)
            dung_savegame_state_bits |= 0x8000;   // (09:EE50: a blue rupee instead, and the dungeon is done)
        int j = Sprite_SpawnDynamicallyEx(k, (byte)(ParallelWorlds.On ? 0xda : 0xea), out SpriteSpawnInfo info, 14);
        if (j < 0) return;
        Sprite_SetSpawnedCoordinates(j, ref info); sprite_z_vel[j] = 32; sprite_floor[j] = link_is_on_lower_level;
        sprite_A[j] = (byte)((j == 9) ? 2 : 6); Sprite_SetY(j, info.r2_y + 3);
        if (tmp_counter == 0xce) { Sprite_SetY(j, info.r2_y + 16); return; }
        if (tmp_counter == 0xcb) { sprite_y_lo[j] = sprite_x_lo[j] = 0x78; sprite_x_hi[j] = DungBigRoom.ScreenX(k); sprite_y_hi[j] = DungBigRoom.ScreenY(k); }   // (Link's screen; port: a mod's big room: in the boss's part)
    }
    public static void PrepareDungeonExitFromBossFight() { Dungeon.PrepareDungeonExitFromBossFight(); }
    public static void Sprite_ActivateAllProxima()
    {
        ushort bak0 = BG2HOFS_copy2;
        byte bak1 = byte_7E069E[1];
        byte_7E069E[1] = 0xff;

        int xt = (enhanced_features0 & Features.kFeatures0_ExtendScreen64) != 0 ? 0x40 : 0;
        ViewReach.BeginMaxScope();  // port: the area-entry scan covers the widest view the area can show
        ViewReach.Widen(xt, out int xl, out int xr);
        BG2HOFS_copy2 -= (ushort)xt;
        int n = 21 + (xt >> 3);
        if (xl != xt || xr != xt)
        {
            // Sprite_ActivateWhenProximal starts at BG2HOFS_copy2 - 0x10 - xl: cover up to the right edge + 0x10.
            BG2HOFS_copy2 = bak0;
            n = 21 + ((xl + xr + 15) >> 4);
        }
        for (int i = n; i >= 0; i--) {
            Sprite_ActivateWhenProximal();
            BG2HOFS_copy2 += 16;
        }
        byte_7E069E[1] = bak1;
        BG2HOFS_copy2 = bak0;
        ViewReach.EndMaxScope();
        if (ViewReach.WholeScreen)
            ActivateWholeArea();
    }

    // Port customisation (wide view, ViewReach.WholeScreen): after the C's scan around the view, the rest of the area,
    // nearest to Link first, so every enemy of the area is there and active from the start. Two of the area's sprite
    // slots stay free for what enemies, bushes and pots drop. The C's edge loading goes on as before (a sprite that
    // went away comes back as Link comes near its place).
    private static void ActivateWholeArea()
    {
        int w = sprcoll_x_size >> 4, h = sprcoll_y_size >> 4;
        int lx = System.Math.Clamp((link_x_coord + 8 - sprcoll_x_base) >> 4, 0, w - 1);
        int ly = System.Math.Clamp((link_y_coord + 12 - sprcoll_y_base) >> 4, 0, h - 1);
        int rmax = System.Math.Max(System.Math.Max(lx, w - 1 - lx), System.Math.Max(ly, h - 1 - ly));
        for (int r = 0; r <= rmax; r++)
        {
            for (int ty = ly - r; ty <= ly + r; ty++)
            {
                if ((uint)ty >= (uint)h)
                    continue;
                bool edgeRow = ty == ly - r || ty == ly + r;
                for (int tx = lx - r; tx <= lx + r; tx += edgeRow || r == 0 ? 1 : 2 * r)
                {
                    if ((uint)tx >= (uint)w)
                        continue;
                    int free = 0;
                    for (int i = 13; i >= 0; i--)
                        if (sprite_state[i] == 0)
                            free++;
                    if (free <= 2)
                        return;
                    Sprite_Overworld_ProximityMotivatedLoad((ushort)(sprcoll_x_base + (tx << 4)), (ushort)(sprcoll_y_base + (ty << 4)));
                }
            }
        }
    }
    public static void Sprite_OverworldReloadAll_justLoad() { Sprite_ResetAll_noDisable(); Overworld_LoadSprites(); Sprite_ActivateAllProxima(); }
    public static void SpritePrep_SmallKey(int k)
    {
        sprite_subtype[k] = 255;
        sprite_die_action[k] = byte_7E0B9B++;
    }
    public static void SpritePrep_BigKey_load_graphics(int k)
    {
        LoadGfx.DecodeAnimatedSpriteTile_variable(0x22);
        SpritePrep_KeySetItemDrop(k);
    }
    public static void SpritePrep_KeySetItemDrop(int k)
    {
        sprite_die_action[k] = byte_7E0B9B;
        byte_7E0B9B++;
    }
    public static void Palette_Load_Shield() { LoadGfx.Palette_Load_Shield(); }
    public static void Overworld_SubstituteAlternateSecret()
    {
        ReadOnlySpan<byte> kSecretSubst_Tab0 = [0, 0, 0, 0, 0, 0, 0, 4, 0, 0, 0, 0, 0, 0, 0, 0, 4, 4, 6, 4, 4, 6, 0, 0, 15, 15, 4, 5, 5, 4, 6, 6, 15, 15, 4, 5, 5, 7, 6, 6, 31, 31, 4, 7, 7, 4, 6, 6, 6, 7, 2, 0, 0, 0, 0, 0, 6, 6, 2, 0, 0, 0, 0, 0];
        ReadOnlySpan<byte> kSecretSubst_Tab2 = [1, 1, 1, 1, 15, 1, 1, 18, 16, 1, 1, 1, 17, 1, 1, 3];
        ReadOnlySpan<byte> kSecretSubst_Tab1 = [0, 0, 0, 0, 2, 0, 0, 8, 16, 0, 0, 0, 1, 0, 0, 0];
        if ((Misc.GetRandomNumber() & 1) != 0) return;
        int n = 0;
        for (int j = 15; j >= 0; j--) { if (sprite_state[j] != 0 && sprite_type[j] != 0x6c) n++; }
        if (n >= 4 || GameHost.Story.WorldStep() < 2) return;
        int jj = (overworld_secret_subst_ctr++ & 7) + (is_in_dark_world != 0 ? 8 : 0);
        if ((kSecretSubst_Tab0[(byte)overworld_area_index & 0x3f] & kSecretSubst_Tab1[jj]) == 0)
            Ram.g_ram[0xB9C] = (GameHost.Items.BushSecrets ?? kSecretSubst_Tab2)[jj];   // port: Game.ItemFunctions
    }
    public static void Sprite_Overworld_ProximityMotivatedLoad(ushort x, ushort y)
    {
        ushort xt = (ushort)(x - sprcoll_x_base), yt = (ushort)(y - sprcoll_y_base);
        if (xt >= sprcoll_x_size || yt >= sprcoll_y_size) return;
        if (OwBigArea.SpritesOn)
        {
            // port: a mod's world: the sprites kept by OwBigArea on that tile (those mods spawned there, and the
            // placed ones of an area larger than 2 x 2 cells, over the whole area)
            for (int idx = OwBigArea.SpriteAt(xt >> 4, yt >> 4); idx >= 0; idx = OwBigArea.NextSprite(idx))
                Overworld_LoadProximaSpriteIfAliveBig(idx);
            if (OwBigArea.SpritesExt)
                return;
        }
        byte r1 = (byte)((yt >> 8) * 4 | (xt >> 8));
        byte r0 = (byte)(y & 0xf0 | x >> 4 & 0xf);
        Overworld_LoadProximaSpriteIfAlive((ushort)(r1 << 8 | r0));
    }
    public static void Overworld_LoadProximaSpriteIfAlive(ushort blk)
    {
        byte sprite_to_spawn = Get_sprite_where_in_overworld(blk);
        if (sprite_to_spawn == 0) return;
        byte loadedmask = (byte)(0x80 >> (blk & 7));
        int loadIdx = blk >> 3;
        if ((Get_overworld_sprite_was_loaded(loadIdx) & loadedmask) != 0) return;
        if (sprite_to_spawn >= 0xf4)
        {
            int kk = AllocOverlord(); if (kk < 0) return;
            Set_overworld_sprite_was_loaded(loadIdx, (byte)(Get_overworld_sprite_was_loaded(loadIdx) | loadedmask));
            Ram.g_ram[Ram.overlord_offset_sprite_pos_offset + kk * 2] = (byte)blk; Ram.g_ram[Ram.overlord_offset_sprite_pos_offset + kk * 2 + 1] = (byte)(blk >> 8);
            overlord_type[kk] = (byte)(sprite_to_spawn - 0xf3);
            overlord_x_lo[kk] = (byte)((blk << 4 & 0xf0) + (overlord_type[kk] == 1 ? 8 : 0));
            overlord_y_lo[kk] = (byte)(blk & 0xf0);
            overlord_x_hi[kk] = (byte)((blk >> 8 & 3) + (byte)(sprcoll_x_base >> 8));
            overlord_y_hi[kk] = (byte)((blk >> 10) + (byte)(sprcoll_y_base >> 8));
            Set_overlord_floor(kk, 0); Ram.g_ram[Ram.overlord_spawned_in_area_offset + kk] = (byte)overworld_area_index;
            Set_overlord_gen2(kk, 0); Set_overlord_gen1(kk, 0); Set_overlord_gen3(kk, 0);
        }
        else
        {
            if (!GameHost.World.SpriteLoadsNow(sprite_to_spawn - 1,
                    (byte)((blk >> 8 & 3) + (byte)(sprcoll_x_base >> 8)) << 8 | (blk << 4 & 0xf0),
                    (byte)((blk >> 10) + (byte)(sprcoll_y_base >> 8)) << 8 | (blk & 0xf0)))
                return;   // port: a mod keeps it away for now (none: the C's)
            int kk = Overworld_AllocSprite(sprite_to_spawn); if (kk < 0) return;
            Set_overworld_sprite_was_loaded(loadIdx, (byte)(Get_overworld_sprite_was_loaded(loadIdx) | loadedmask));
            OpenWorld.OnSpriteLoaded(kk);   // port: the open world: an area sprite of Link's area
            sprite_N_word[kk] = blk;
            sprite_type[kk] = (byte)(sprite_to_spawn - 1);
            sprite_state[kk] = 8;
            sprite_x_lo[kk] = (byte)(blk << 4 & 0xf0);
            sprite_y_lo[kk] = (byte)(blk & 0xf0);
            sprite_x_hi[kk] = (byte)((blk >> 8 & 3) + (byte)(sprcoll_x_base >> 8));
            sprite_y_hi[kk] = (byte)((blk >> 10) + (byte)(sprcoll_y_base >> 8));
            sprite_floor[kk] = 0; sprite_subtype[kk] = 0; sprite_die_action[kk] = 0;
        }
    }
    // Port: Overworld_LoadProximaSpriteIfAlive for a sprite kept by OwBigArea (placed in a mod's area larger than 2 x 2
    // cells, or spawned by a mod in its world): its place and loaded flag from there, sprite_N_word /
    // overlord_offset_sprite_pos its index there; a mod's sprite type is spawned by the mods' layer.
    private static void Overworld_LoadProximaSpriteIfAliveBig(int idx)
    {
        byte sprite_to_spawn = OwBigArea.SpriteType(idx);
        if (sprite_to_spawn == 0) return;
        if (OwBigArea.SpriteLoaded(idx)) return;
        ushort px = (ushort)(sprcoll_x_base + OwBigArea.SpriteX(idx));
        ushort py = (ushort)(sprcoll_y_base + OwBigArea.SpriteY(idx));
        ushort blk = OwBigArea.SpriteBlk(idx);
        if (OwBigArea.SpriteModType(idx) is { } modType)
        {
            int ks = GameHost.Enemies.RespawnSprite(modType, px, py);
            if (ks < 0) return;
            OwBigArea.SetSpriteLoaded(idx);
            sprite_N_word[ks] = blk;
            return;
        }
        if (sprite_to_spawn >= 0xf4)
        {
            int kk = AllocOverlord(); if (kk < 0) return;
            OwBigArea.SetSpriteLoaded(idx);
            Ram.g_ram[Ram.overlord_offset_sprite_pos_offset + kk * 2] = (byte)blk; Ram.g_ram[Ram.overlord_offset_sprite_pos_offset + kk * 2 + 1] = (byte)(blk >> 8);
            overlord_type[kk] = (byte)(sprite_to_spawn - 0xf3);
            overlord_x_lo[kk] = (byte)(px + (overlord_type[kk] == 1 ? 8 : 0));
            overlord_y_lo[kk] = (byte)py;
            overlord_x_hi[kk] = (byte)(px >> 8);
            overlord_y_hi[kk] = (byte)(py >> 8);
            Set_overlord_floor(kk, 0); Ram.g_ram[Ram.overlord_spawned_in_area_offset + kk] = (byte)overworld_area_index;
            Set_overlord_gen2(kk, 0); Set_overlord_gen1(kk, 0); Set_overlord_gen3(kk, 0);
        }
        else
        {
            int kk = Overworld_AllocSprite(sprite_to_spawn); if (kk < 0) return;
            OwBigArea.SetSpriteLoaded(idx);
            sprite_N_word[kk] = blk;
            sprite_type[kk] = (byte)(sprite_to_spawn - 1);
            sprite_state[kk] = 8;
            sprite_x_lo[kk] = (byte)px;
            sprite_y_lo[kk] = (byte)py;
            sprite_x_hi[kk] = (byte)(px >> 8);
            sprite_y_hi[kk] = (byte)(py >> 8);
            sprite_floor[kk] = 0; sprite_subtype[kk] = 0; sprite_die_action[kk] = 0;
        }
    }

    public static int Sprite_SpawnThrowableTerrain_silently(byte what, ushort x, ushort y)
    {
        int kk = 15;
        for (; kk >= 0 && sprite_state[kk] != 0; kk--) ;
        if (kk < 0) return kk;
        sprite_state[kk] = 10; sprite_type[kk] = 0xEC; Sprite_SetX(kk, x); Sprite_SetY(kk, y);
        SpritePrep_LoadProperties(kk); sprite_floor[kk] = link_is_on_lower_level; sprite_C[kk] = what;
        if (what >= 6) sprite_flags2[kk] = 0xa6;
        byte flags = SpriteMain.kThrowableScenery_Flags[what];
        if (what == 2 && player_is_indoors != 0) { sprite_oam_flags[kk] = 0x80; flags = 0x50; }
        sprite_oam_flags[kk] = flags;
        sprite_unk4[kk] = 9; flag_is_sprite_to_pick_up = 2; byte_7E0FB2 = 2;
        sprite_delay_main[kk] = 16; sprite_floor[kk] = link_is_on_lower_level; sprite_graphics[kk] = 0;
        byte secretByte = Ram.g_ram[0xB9C];
        if (secretByte != 255)
        {
            if ((secretByte | player_is_indoors) == 0 && (byte)(sprite_C[kk] - 2) < 2) Overworld_SubstituteAlternateSecret();
            if ((Ram.g_ram[0xB9C] & 0x80) != 0) { sprite_graphics[kk] = (byte)(Ram.g_ram[0xB9C] & 0x7f); Ram.g_ram[0xB9C] = 0; }
            Sprite_SpawnSecret(kk);
        }
        LooseThings.Here?.Lifted(kk);   // port: with the look it had
        return kk;
    }
    public static void Sprite_Func18_stub(int k, byte new_type) { Sprite_Func18(k, new_type); }
    public static void Sprite_AttemptZapDamage(int k)
    {
        if (sprite_type[k] == 0xb8 && GameHost.Enemies.CopyingEyegores) sprite_type[k] = 0x83;   // port: the green eyegore it is
        byte a = sprite_type[k];
        if ((a == 0x7a || (a == 0xd && (a = link_sword_type) < 4) || ((a == 0x24 || a == 0x23) && sprite_delay_main[k] != 0)) && sprite_state[k] == 9)
        {
            if (countdown_for_blink == 0) { sprite_delay_aux1[k] = 64; link_electrocute_on_touch = 64; Sprite_AttemptDamageToLinkPlusRecoil(k); }
        }
        else
        {
            SpriteAim.End();   // port: mods, away from Link
            ProjectSpeedRet pt = Sprite_ProjectSpeedTowardsLink(k, (byte)(Sign8((byte)(button_b_frames - 9)) ? 0x50 : 0x40));
            sprite_x_recoil[k] = (byte)(-(sbyte)pt.x); sprite_y_recoil[k] = (byte)(-(sbyte)pt.y);
            Sprite_CalculateSwordDamage(k, (byte)pt.y);
        }
    }
    // --- Shadow / Drawing / Garnish helpers ---
    public static void SpriteDraw_Shadow(int k, ref PrepOamCoordsRet info) { SpriteDraw_Shadow_custom(k, ref info, 10); }
    public static void SpriteDraw_Shadow_custom(int k, ref PrepOamCoordsRet info, int size)
    {
        ushort y = (ushort)(Sprite_GetY(k) + size);
        info.y = y;
        if (sprite_pause[k] != 0 || (sprite_state[k] == 10 && sprite_unk3[k] == 3)) return;
        y = (ushort)(y - BG2VOFS_copy2);
        info.y = y;
        if ((ushort)(y + 0x10) >= 0x100) return;
        int oam = Oam.GetOamCurPtr() + (sprite_flags2[k] & 0x1f) * 4;
        if ((sprite_flags3[k] & 0x20) != 0)
            Oam.SetOamHelper1(oam, info.x, (byte)(y + 1), 0x38, (byte)((info.flags & 0x30) | 8), 0);
        else
            Oam.SetOamHelper1(oam, info.x, (byte)y, 0x6c, (byte)((info.flags & 0x30) | 8), 2);
    }
    private static readonly DrawMultipleData[] kLargeShadow_Dmd_Sprite = {
        new(-6, 19, 0x086c, 2), new( 0, 19, 0x086c, 2), new( 6, 19, 0x086c, 2),
        new(-5, 19, 0x086c, 2), new( 0, 19, 0x086c, 2), new( 5, 19, 0x086c, 2),
        new(-4, 19, 0x086c, 2), new( 0, 19, 0x086c, 2), new( 4, 19, 0x086c, 2),
        new(-3, 19, 0x086c, 2), new( 0, 19, 0x086c, 2), new( 3, 19, 0x086c, 2),
        new(-2, 19, 0x086c, 2), new( 0, 19, 0x086c, 2), new( 2, 19, 0x086c, 2),
    };
    public static void SpriteDraw_BigShadow(int k, int anim)
    {
        cur_sprite_y += sprite_z[k];
        oam_cur_ptr += 16;
        oam_ext_cur_ptr += 4;
        Sprite_DrawMultiple(k, kLargeShadow_Dmd_Sprite, anim * 3, 3);
        Sprite_Get16BitCoords(k);
    }
    public static void Sprite_DrawLargeWaterTurbulence(int k)
    {
        DrawMultipleData[] kWaterTurbulence_Dmd = {
            new(-10, 14, 0x00c0, 2),
            new( -5, 16, 0x40c0, 2),
            new( -2, 18, 0x00c0, 2),
            new(  2, 18, 0x40c0, 2),
            new(  5, 16, 0x00c0, 2),
            new( 10, 14, 0x40c0, 2),
        };
        byte bak = sprite_oam_flags[k];
        sprite_oam_flags[k] = (byte)((sprite_subtype2[k] >> 1 & 1) != 0 ? 0x44 : 4);
        sprite_obj_prio[k] = (byte)(sprite_obj_prio[k] & 0xf0);
        Oam_AllocateFromRegionC(sprite_obj_prio[k]);
        Sprite_DrawMultiple(k, kWaterTurbulence_Dmd, 0, 6);
        sprite_oam_flags[k] = bak;
    }
    public static void Sprite_SpawnBigSplash(int k)
    {
        ReadOnlySpan<sbyte> kSpawnSplashRing_X = [-8, -5, 4, 13, 16, 13, 4, -5];
        ReadOnlySpan<sbyte> kSpawnSplashRing_Y = [4, -5, -8, -5, 4, 13, 16, 13];
        ReadOnlySpan<sbyte> kSpawnSplashRing_Xvel = [-8, -6, 0, 6, 8, 6, 0, -6];
        ReadOnlySpan<sbyte> kSpawnSplashRing_Yvel = [0, -6, -8, -6, 0, 6, 8, 6];
        Misc.SpriteSfx_QueueSfx2WithPan(k, 0x24);
        for (int i = 7; i >= 0; i--)
        {
            SpriteSpawnInfo info;
            int j = Sprite_SpawnDynamically(k, 8, out info);
            if (j >= 0)
            {
                sprite_state[j] = 3;
                Sprite_SetX(j, (ushort)(info.r0_x + kSpawnSplashRing_X[i] - 4));
                Sprite_SetY(j, (ushort)(info.r2_y + kSpawnSplashRing_Y[i] - 4));
                sprite_x_vel[j] = (byte)kSpawnSplashRing_Xvel[i];
                sprite_y_vel[j] = (byte)kSpawnSplashRing_Yvel[i];
                sprite_A[j] = (byte)i;
                sprite_z_vel[j] = (byte)((Misc.GetRandomNumber() & 15) + 24);
                sprite_ai_state[j] = 1;
                sprite_z[j] = 0;
                sprite_flags3[j] |= 0x40;
                sprite_ignore_projectile[j] = sprite_flags3[j];
            }
        }
    }
    public static int Sprite_SpawnSmallSplash(int k)
    {
        SpriteSpawnInfo info;
        int j = Sprite_SpawnDynamicallyEx(k, 0xec, out info, 14);
        if (j >= 0)
        {
            Sprite_SetSpawnedCoordinates(j, ref info);
            sound_effect_1 = 0;
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x28);
            sprite_state[j] = 3;
            sprite_delay_main[j] = 15;
            sprite_ai_state[j] = 0;
            sprite_flags2[j] = 3;
        }
        return j;
    }
    // C: sprite_main.c:1111
    public static int GarnishAllocOverwriteOld()
    {
        int k = 29;
        while (k >= 0 && garnish_type[k] != 0) k--;  // C reads garnish_type[-1] at k==-1; result is -1 either way
        if (k < 0 && (k = ExtAncillaSlots.FreeGarnish()) < 0) {   // port: a slot a mod allowed before overwriting
            if ((sbyte)(--byte_7E0FF8) < 0)
                byte_7E0FF8 = 29;
            k = byte_7E0FF8;
        }
        return GarnishGraphics.Clear(k);
    }
    public static int GarnishAllocLow() { return GarnishAllocLimit(14) /* GarnishAllocLow */; }
    public static int GarnishAlloc() { return GarnishAllocLimit(29) /* GarnishAlloc */; }
    public static void Sprite_SpawnSparkleGarnish(int k)
    {
        ReadOnlySpan<sbyte> kSparkleGarnish_Coord = [-4, 0, 4, 8];
        if ((frame_counter & 3) != 0)
            return;
        int j = GarnishAllocForce();
        garnish_type[j] = 0x12;
        garnish_active = 0x12;
        int x = Sprite_GetX(k) + kSparkleGarnish_Coord[Misc.GetRandomNumber() & 3];
        int y = Sprite_GetY(k) + kSparkleGarnish_Coord[Misc.GetRandomNumber() & 3];
        garnish_x_lo[j] = (byte)x;
        garnish_x_hi[j] = (byte)(x >> 8);
        garnish_y_lo[j] = (byte)y;
        garnish_y_hi[j] = (byte)(y >> 8);
        garnish_sprite[j] = (byte)k;
        garnish_countdown[j] = 15;
    }
    public static void Sprite_DrawMultiplePlayerDeferred(int k, DrawMultipleData[] src, int srcOffset, int n) { Oam_AllocateDeferToPlayer(k); Sprite_DrawMultiple(k, src, srcOffset, n); }
    public static void Sprite_DrawMultiplePlayerDeferred(int k, DrawMultipleData[] src, int n, ref PrepOamCoordsRet info, int srcOffset) { Oam_AllocateDeferToPlayer(k); Sprite_DrawMultiple(k, src, srcOffset, n, ref info); }
    public static void Sprite_DrawMultiple(int k, DrawMultipleData[] src, int srcOffset, int n, ref PrepOamCoordsRet info) {
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info)) return;
        Sprite_DrawMultiple_inner(k, src, srcOffset, n, ref info);
    }
    public static int Sprite_SpawnFireball(int k)
    {
        SpriteSpawnInfo info;
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x19);
        int j = Sprite_SpawnDynamicallyEx(k, 0x55, out info, 13);
        if (j < 0) return j;
        Sprite_SetX(j, info.r0_x + 4);
        Sprite_SetY(j, info.r2_y + 4 - info.r4_z);
        sprite_flags3[j] = (byte)((sprite_flags3[j] & 0xfe) | 0x40);
        sprite_oam_flags[j] = 6;
        sprite_flags4[j] = 0x54;
        sprite_E[j] = 0x54;
        sprite_flags2[j] = 0x20;
        Sprite_ApplySpeedTowardsLink(j, VersionTables.Byte("kSpawnFireball_Speed", 0x20));
        sprite_delay_main[j] = 20;
        sprite_delay_aux1[j] = 16;
        sprite_flags5[j] = 0;
        sprite_defl_bits[j] = 0x48;
        return j;
    }

    // C: sprite_main.c:1100
    public static int GarnishAllocOverwriteOldLow()
    {
        int k = 14;
        while (k >= 0 && garnish_type[k] != 0) k--;  // C reads garnish_type[-1] at k==-1; result is -1 either way
        if (k < 0 && (k = ExtAncillaSlots.FreeGarnish()) < 0) {   // port: a slot a mod allowed before overwriting
            if ((sbyte)(--byte_7E0FF8) < 0)
                byte_7E0FF8 = 14;
            k = byte_7E0FF8;
        }
        return GarnishGraphics.Clear(k);
    }

    public static void Sprite_InitializeSecondaryItemMinigame(int what)
    {
        is_archer_or_shovel_game = (byte)what;
        Player.Link_ResetProperties_C();
        for (int k = 4; k >= 0; k--)
        {
            if (ancilla_type[k] == 0x30 || ancilla_type[k] == 0x31)
            {
                ancilla_type[k] = 0;
            }
            else if (ancilla_type[k] == 5)
            {
                flag_for_boomerang_in_place = 0;
                ancilla_type[k] = 0;
            }
        }
    }

    // --- Cross-module delegates ---
    private static void Follower_Main_stub() { Tagalong.Follower_Main(); }
    private static void Ancilla_Main_stub() { Ancilla.Ancilla_Main(); }
    private static void Overlord_Main_stub() { Overlord.Overlord_Main(); }
    private static void HandleScreenFlash_stub() { LoadGfx.HandleScreenFlash(); }
    private static void HandleIndoorCameraAndDoors_stub() { Player.HandleIndoorCameraAndDoors(); }

    // --- Sprite_main.c helper stubs (will be fully ported via SpriteMain) ---
    // C: sprite_main.c:3817


    // C: sprite_main.c:3289
    private static readonly DrawMultipleData[] kWaterRipple_Dmd = {
        new(0, 10, 0x01d8, 0),
        new(8, 10, 0x41d8, 0),
        new(0, 10, 0x01d9, 0),
        new(8, 10, 0x41d9, 0),
        new(0, 10, 0x01da, 0),
        new(8, 10, 0x41da, 0),
    };
    private static readonly byte[] kWaterRipple_Idx = { 0, 1, 2, 1 };

    // --- Internal sprite module helpers ---

    private static void SpriteDeath_MainEx(int k, bool second_entry)
    {
        if (!second_entry)
        {
            byte type = sprite_type[k];
            if (type == 0xec) { ThrowableScenery_ScatterIntoDebris(k); return; }
            if (type == 0x53 || type == 0x54 || type == 0x92 || (type == 0x4a && sprite_C[k] >= 2)) { SpriteActive_Main(k); return; }
            if (sprite_delay_main[k] == 0) { Sprite_DoTheDeath(k); return; }
        }
        if (Sign8(sprite_flags3[k])) { SpriteActive_Main(k); return; }
        if (((frame_counter & 3) | submodule_index | flag_unk1) == 0) sprite_delay_main[k]++;
        SpriteDeath_DrawPoof(k);
        if (sprite_type[k] != 0x40 && sprite_delay_main[k] < 10) return;
        oam_cur_ptr += 16; oam_ext_cur_ptr += 4;
        byte bak = sprite_flags2[k]; sprite_flags2[k] -= 4; SpriteActive_Main(k); sprite_flags2[k] = bak;
    }

    private static void SpriteStunned_MainEx(int k, bool second_entry)
    {
        if (!second_entry)
        {
            Sprite_DrawRippleIfInWater(k);
            SpriteStunned_Main_Func1(k);
            if (Sprite_ReturnIfPaused(k)) return;
            if (sprite_F[k] != 0) { if (Sign8(sprite_F[k])) sprite_F[k] = 0; sprite_x_vel[k] = sprite_y_vel[k] = 0; }
            if (sprite_delay_main[k] < 0x20) Sprite_CheckDamageFromLink(k);
            if (Sprite_ReturnIfRecoiling(k)) return;
            Sprite_MoveXY(k);
            if (sprite_E[k] == 0)
            {
                Sprite_CheckTileCollision(k);
                if (sprite_state[k] == 0) return;
            }
        }
        // ThrownSprite_TileAndSpriteInteraction label
        if (sprite_E[k] == 0 || second_entry)
        {
            if ((sprite_wallcoll[k] & 0xf) != 0)
            {
                Sprite_ApplyRicochet(k);
                if (sprite_state[k] == 11) Misc.SpriteSfx_QueueSfx2WithPan(k, 5);
            }
        }
        Sprite_CheckTileProperty(k, 0x68);
        if ((kSpriteInit_Flags3[sprite_type[k]] & 0x10) != 0)
        {
            sprite_flags3[k] |= 0x10;
            if (sprite_tiletype == 32) sprite_flags3[k] &= unchecked((byte)~0x10);
        }
        Sprite_MoveZ(k); sprite_z_vel[k] -= 2;
        byte z = (byte)(sprite_z[k] - 1);
        if (z >= 0xf0)
        {
            sprite_z[k] = 0;
            if (sprite_type[k] == 0xe8 && Sign8((byte)(sprite_z_vel[k] - 0xe8)))
            {
                sprite_state[k] = 6; sprite_delay_main[k] = 8; sprite_flags2[k] = 3; return;
            }
            ThrowableScenery_TransmuteIfValid(k);
            byte a = sprite_tiletype;
            if (sprite_tiletype == 32 && !((sprite_flags[k] & 1) != 0))
            {
                a = (byte)(sprite_flags[k] >> 1);
                Sprite_Func8(k); return;
            }
            if (a == 9)
            {
                z = sprite_z_vel[k]; sprite_z_vel[k] = 0;
                if (Sign8((byte)(z - 0xf0)))
                {
                    int j = Sprite_SpawnDynamically(k, 0xec, out SpriteSpawnInfo info);
                    if (j >= 0) { Sprite_SetSpawnedCoordinates(j, ref info); Sprite_Func22(j); }
                }
            }
            else if (a == 8)
            {
                if (sprite_type[k] == 0xd2 || (Misc.GetRandomNumber() & 1) != 0) Sprite_SpawnLeapingFish(k);
                Sprite_Func22(k); return;
            }
            z = sprite_z_vel[k];
            if (Sign8(z))
            {
                z = (byte)((byte)(-(sbyte)z) >> 1);
                sprite_z_vel[k] = (byte)(z < 9 ? 0 : z);
            }
            sprite_x_vel[k] = (byte)((sbyte)sprite_x_vel[k] >> 1);
            if (sprite_x_vel[k] == 255) sprite_x_vel[k] = 0;
            sprite_y_vel[k] = (byte)((sbyte)sprite_y_vel[k] >> 1);
            if (sprite_y_vel[k] == 255) sprite_y_vel[k] = 0;
        }
        if (sprite_state[k] != 11 || sprite_unk5[k] != 0)
        {
            if (Sprite_ReturnIfLifted(k)) return;
            if (sprite_type[k] != 0x4a) ThrownSprite_CheckDamageToSprites(k);
        }
    }

    private static void SpriteStunned_Main_Func1(int k)
    {
        SpriteActive_Main(k);
        if (sprite_unk5[k] != 0)
        {
            if (sprite_delay_main[k] < 32)
                sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & 0xf1) | 4);
            byte t = (byte)(((k << 4) ^ frame_counter) | submodule_index);
            if ((t & kSpriteStunned_Main_Func1_Masks[sprite_delay_main[k] >> 4]) != 0) return;
            ushort sx = (ushort)kSparkleGarnish_XY[Misc.GetRandomNumber() & 3];
            ushort sy = (ushort)kSparkleGarnish_XY[Misc.GetRandomNumber() & 3];
            Sprite_GarnishSpawn_Sparkle(k, sx, sy);
        }
        else
        {
            if (((frame_counter & 1) | submodule_index | flag_unk1) != 0) return;
            byte t = sprite_stunned[k];
            if (t != 0)
            {
                sprite_stunned[k]--;
                if (t < 0x38) { sprite_x_vel[k] = (byte)((t & 1) != 0 ? -8 : 8); Sprite_MoveX(k); }
                return;
            }
            sprite_state[k] = 9; sprite_x_recoil[k] = 0; sprite_y_recoil[k] = 0;
        }
    }

    private static void CarriedSprite_CheckForThrow(int k)
    {
        if (main_module_index == 14) return;
        if (player_near_pit_state != 2)
        {
            byte t = (byte)((link_auxiliary_state & 1) | link_is_in_deep_water | link_is_bunny_mirror |
                link_pose_for_item | (link_disable_sprite_damage != 0 ? 0 : link_incapacitated_timer));
            if (t == 0)
            {
                if (sprite_unk3[k] != 3 || ((filtered_joypad_H | filtered_joypad_L) & 0x80) == 0) return;
                filtered_joypad_L &= 0x7f;
            }
        }
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x13);
        link_picking_throw_state = 2;
        sprite_state[k] = sprite_unk4[k]; sprite_z_vel[k] = 0; sprite_unk3[k] = 0;
        sprite_flags3[k] = (byte)((sprite_flags3[k] & ~0x10) | (kSpriteInit_Flags3[sprite_type[k]] & 0x10));
        int j = link_direction_facing >> 1;
        sprite_x_vel[k] = (byte)kSpriteHeld_Throw_Xvel[j];
        sprite_y_vel[k] = (byte)kSpriteHeld_Throw_Yvel[j];
        sprite_z_vel[k] = kSpriteHeld_Throw_Zvel[j];
        sprite_delay_aux4[k] = 0;
    }

    private static void SpriteFall_Draw(int k, ref PrepOamCoordsRet info)
    {
        int addr = oam_cur_ptr;
        Ram.g_ram[addr] = (byte)(info.x + 4);
        Ram.g_ram[addr + 1] = (byte)(info.y + 4);
        Ram.g_ram[addr + 2] = kSpriteFall_Char[sprite_delay_main[k] >> 2];
        Ram.g_ram[addr + 3] = (byte)((info.flags & 0x30) | 0x04);
        Sprite_CorrectOamEntries(k, 0, 0);
    }

    private static void SpriteDraw_FallingHelmaBeetle(int k)
    {
        PrepOamCoordsRet info = default;
        int srcOff = sprite_graphics[k];
        if (sprite_type[k] == 0x13) srcOff += 6;
        Sprite_DrawMultiple(k, kSpriteDrawFall0Data, srcOff, 1, ref info);
    }

    private static void SpriteDraw_FallingHumanoid(int k)  // 86fe5b
    {
        PrepOamCoordsRet info = default;
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;

        int q = sprite_graphics[k];
        int oam = Oam.GetOamCurPtr();
        int n = (q < 12 && (q & 3) == 0) ? 3 : 0, nn = n;
        do
        {
            int i = q * 4 + n;
            Oam.SetOamPlain(oam, (byte)(info.x + kSpriteDrawFall1_X[i]), (byte)(info.y + kSpriteDrawFall1_Y[i]),
                            kSpriteDrawFall1_Char[i], (byte)(info.flags ^ kSpriteDrawFall1_Flags[i]), kSpriteDrawFall1_Ext[i]);
            oam += 4;
        } while (--n >= 0);
        Sprite_CorrectOamEntries(k, nn, 0xff);
    }

    public static void Sprite_LoadAll()
    {
        if (player_is_indoors != 0) Dungeon_LoadSprites();
        else Overworld_LoadSprites();
    }

    public static void Dungeon_ResetSprites()
    {
        Dungeon_CacheTransSprites();
        link_picking_throw_state = 0;
        link_state_bits = 0;
        Sprite_DisableAll();
        sprcoll_x_size = sprcoll_y_size = 0xffff;
        int j = Util.FindInWordArray(Ram.g_ram, 0xB80, dungeon_room_index2, 4);
        if (j < 0)
        {
            ushort blk = (ushort)(Ram.g_ram[0xB86] | (Ram.g_ram[0xB87] << 8));
            Ram.g_ram[0xB86] = Ram.g_ram[0xB84]; Ram.g_ram[0xB87] = Ram.g_ram[0xB85];
            Ram.g_ram[0xB84] = Ram.g_ram[0xB82]; Ram.g_ram[0xB85] = Ram.g_ram[0xB83];
            Ram.g_ram[0xB82] = Ram.g_ram[0xB80]; Ram.g_ram[0xB83] = Ram.g_ram[0xB81];
            Ram.g_ram[0xB80] = (byte)dungeon_room_index2; Ram.g_ram[0xB81] = (byte)(dungeon_room_index2 >> 8);
            if (blk != 0xffff) sprite_where_in_room[blk] = 0;
        }
        Dungeon_LoadSprites();
    }
}
