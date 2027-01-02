using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.Sprite;
using static Triforge.ZeldaGame.TypeHelpers;

namespace Triforge.ZeldaGame;

/// <summary>sprite_main.c: tables and helpers the sprites share.</summary>
public static partial class SpriteMain
{
    // =========================================================================
    // RAM macros (from #define in C source)
    // =========================================================================
    private static byte byte_7FFE01 { get => Ram.g_ram[0x1FE01]; set => Ram.g_ram[0x1FE01] = value; }
    private static ushort word_7FFE00 { get => BitConverter.ToUInt16(Ram.g_ram, 0x1FE00); set => BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(0x1FE00), value); }
    private static ushort word_7FFE02 { get => BitConverter.ToUInt16(Ram.g_ram, 0x1FE02); set => BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(0x1FE02), value); }
    private static ushort word_7FFE04 { get => BitConverter.ToUInt16(Ram.g_ram, 0x1FE04); set => BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(0x1FE04), value); }
    private static ushort word_7FFE06 { get => BitConverter.ToUInt16(Ram.g_ram, 0x1FE06); set => BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(0x1FE06), value); }

    // moldorm coordinate history buffers
    private static readonly RamByteArray moldorm_x_lo_buf = new RamByteArray(Ram.g_ram, 0x1FC00);
    private static readonly RamByteArray moldorm_x_hi_buf = new RamByteArray(Ram.g_ram, 0x1FC80);
    private static readonly RamByteArray moldorm_y_lo_buf = new RamByteArray(Ram.g_ram, 0x1FD00);
    private static readonly RamByteArray moldorm_y_hi_buf = new RamByteArray(Ram.g_ram, 0x1FD80);

    // chainchomp coordinate history buffers
    // chainchomp_x_hist and chainchomp_y_hist use same area as moldorm buffers
    // accessed as uint16, but we use the same ram offsets

    // =========================================================================
    // Lookup tables from lines 12-464
    // =========================================================================
    private static readonly sbyte[] kSpriteKeese_Tab2 = { 0, 8, 11, 14, 16, 14, 11, 8, 0, -8, -11, -14, -16, -14, -11, -8 };
    private static readonly sbyte[] kSpriteKeese_Tab3 = { -16, -14, -11, -8, 0, 8, 11, 14, 16, 14, 11, 8, 0, -9, -11, -14 };
    private static readonly sbyte[] kZazak_Yvel = { 0, 0, 16, -16 };
    private static readonly sbyte[] kFluteBoyAnimal_Xvel = { 16, -16, 0, 0 };
    private static readonly sbyte[] kDesertBarrier_Xv = { 16, -16, 0, 0 };
    private static readonly sbyte[] kDesertBarrier_Yv = { 0, 0, 16, -16 };
    private static readonly byte[] kCrystalSwitchPal = { 2, 4 };
    private static readonly byte[] kZazak_Dir2 = { 2, 3, 2, 3, 0, 1, 0, 1 };
    private static readonly sbyte[] kBadPullDownSwitch_X = { -4, 12, 0, -4, 4 };
    private static readonly sbyte[] kBadPullDownSwitch_Y = { -3, -3, 0, 5, 5 };
    private static readonly byte[] kBadPullDownSwitch_Char = { 0xd2, 0xd2, 0xc4, 0xe4, 0xe4 };
    private static readonly byte[] kBadPullDownSwitch_Flags = { 0x40, 0, 0, 0x40, 0 };
    private static readonly byte[] kBadPullDownSwitch_Big = { 0, 0, 2, 2, 2 };
    private static readonly byte[] kBadPullSwitch_Tab5 = { 0, 1, 2, 3, 4, 5 };
    private static readonly byte[] kBadPullSwitch_Tab4 = { 0, 0, 1, 1, 2, 2, 3, 3, 4, 5, 5, 5 };
    private static readonly byte[] kThief_Gfx = { 11, 8, 2, 5, 9, 6, 0, 3, 10, 7, 1, 4 };

    private static readonly short[] kTutorialSoldier_X = {
        4, 0, -6, -6, 2, 0, 0, -7, -7, -7, 0, 0, 0xf, 0xf, 0xf, 6,
        0xe, -4, 4, 0,
    };
    private static readonly short[] kTutorialSoldier_Y = {
        0, -10, -4, 12, 12, 0, -9, -11, -3, 5, 0, -9, -11, -3, 5, -11,
        5, 0, 0, -9,
    };
    private static readonly byte[] kTutorialSoldier_Char = {
        0x46, 0x40, 0, 0x28, 0x29, 0x4e, 0x42, 0x39, 0x2a, 0x3a, 0x4e, 0x42, 0x39, 0x2a, 0x3a, 0x26,
        0x38, 0x64, 0x64, 0x44,
    };
    private static readonly byte[] kTutorialSoldier_Flags = {
        0x40, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x40, 0x40, 0x40, 0x40, 0x40, 0,
        0x40, 0, 0x40, 0,
    };
    private static readonly byte[] kTutorialSoldier_Big = {
        2, 2, 2, 0, 0, 2, 2, 0, 0, 0, 2, 2, 0, 0, 0, 2,
        0, 2, 2, 2,
    };
    private static readonly byte[] kSprite_TutorialEntities_Tab = { 2, 1, 0, 3 };
    private static readonly byte[] kSoldier_DirectionLockSettings = { 3, 2, 0, 1 };
    private static readonly byte[] kWishPond_X = { 0, 4, 8, 12, 16, 20, 24, 0 };
    private static readonly byte[] kWishPond_Y = { 0, 8, 16, 24, 32, 40, 4, 36 };

    public static byte[] kWishPond2_OamFlags => VersionTables.Bytes("kWishPond2_OamFlags", kWishPond2_OamFlags_Own);
    private static readonly byte[] kWishPond2_OamFlags_Own = {
        5, 0xff, 5, 5, 5, 5, 5, 1, 2, 1, 1, 1, 2, 2, 2, 4,
        4,    4, 1, 1, 2, 1, 1, 1, 2, 1, 2, 1, 4, 4, 2, 1,
        6,    1, 2, 1, 2, 2, 1, 2, 2, 4, 1, 1, 4, 2, 1, 4,
        2,    2, 4, 4, 4, 2, 1, 4, 1, 2, 2, 1, 2, 2, 1, 1,
        4,    4, 1, 2, 2, 4, 4, 4, 2, 5, 2, 1,
    };
    private static readonly byte[] kWishPondItemOffs = {
        0, 4, 6, 7, 8, 10, 11, 12, 13, 14, 15, 16, 17, 20, 21, 22, 22, 23, 24, 25, 28, 30, 31, 32, 33, 33, 37, 40, 42, 42, 42, 42
    };
    private static readonly byte[] kWishPondItemData = {
        0x3a, 0x3a, 0x3b, 0x3b, 0x0c, 0x2a, 0x0a, 0x27, 0x29, 0x0d, 0x07, 0x08, 0x0f, 0x10, 0x11, 0x12,
        0x09, 0x13, 0x14, 0x4a, 0x21, 0x1d, 0x15, 0x18, 0x19, 0x31, 0x1a, 0x1a, 0x1b, 0x1c, 0x4b, 0x1e,
        0x1f, 0x49, 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x22, 0x23, 0x29, 0x16, 0x2b, 0x2c, 0x2d, 0x3d, 0x3c, 0x48
    };
    private static readonly byte[] kUncle_LeaveHouse_Delay = { 64, 224 };
    private static readonly byte[] kUncle_LeaveHouse_Dir = { 2, 1 };
    private static readonly sbyte[] kUncle_LeaveHouse_Xvel = { 0, 0, -12, 12 };
    private static readonly sbyte[] kUncle_LeaveHouse_Yvel = { -12, 12, 0, 0 };

    internal static readonly DrawMultipleData[] kPriest_Dmd = {
        new(-0,  -8, 0x0e20, 2), new( 0,   0, 0x0e26, 2),
        new( 0,  -8, 0x0e20, 2), new( 0,   0, 0x4e26, 2),
        new( 0,  -8, 0x0e0e, 2), new( 0,   0, 0x0e24, 2),
        new( 0,  -8, 0x0e0e, 2), new( 0,   0, 0x0e24, 2),
        new( 0,  -8, 0x0e22, 2), new( 0,   0, 0x0e28, 2),
        new( 0,  -8, 0x0e22, 2), new( 0,   0, 0x0e2a, 2),
        new( 0,  -8, 0x4e22, 2), new( 0,   0, 0x4e28, 2),
        new( 0,  -8, 0x4e22, 2), new( 0,   0, 0x4e2a, 2),
        new(-7,   1, 0x0e0a, 2), new( 3,   3, 0x0e0c, 2),
        new(-7,   1, 0x0e0a, 2), new( 3,   3, 0x0e0c, 2),
    };
    private static readonly DrawMultipleData[] kSageMantle_Dmd = {
        new(0, 0, 0x162c, 2), new(16, 0, 0x562c, 2),
        new(0, 16, 0x062e, 2), new(16, 16, 0x462e, 2),
    };
    private static readonly byte[] kCrystalMaiden_Dma = { 0x20, 0xc0, 0x20, 0xc0, 0, 0xa0, 0, 0xa0, 0x40, 0x80, 0x40, 0x60, 0x40, 0x80, 0x40, 0x60 };
    private static readonly DrawMultipleData[] kCrystalMaiden_SpriteData = {
        new(1, -7, 0x0120, 2), new(1,  3, 0x0122, 2),
        new(1, -7, 0x0120, 2), new(1,  3, 0x4122, 2),
        new(1, -7, 0x0120, 2), new(1,  3, 0x0122, 2),
        new(1, -7, 0x0120, 2), new(1,  3, 0x4122, 2),
        new(1, -7, 0x0120, 2), new(1,  3, 0x0122, 2),
        new(1, -7, 0x0120, 2), new(1,  3, 0x0122, 2),
        new(1, -7, 0x4120, 2), new(1,  3, 0x4122, 2),
        new(1, -7, 0x4120, 2), new(1,  3, 0x4122, 2),
    };
    private static readonly sbyte[] kZelda_Xvel = { 0, 0, -9, 9 };
    private static readonly sbyte[] kZelda_Yvel = { -9, 9, 0, 0 };
    private static readonly sbyte[] kHeartRefill_AccelX = { 1, -1 };
    private static readonly sbyte[] kHeartRefill_VelTarget = { 10, -10 };
    private static readonly DrawMultipleData[] kFakeSword_Dmd = {
        new(4, 0, 0x00f4, 0), new(4, 8, 0x00f5, 0),
    };
    private static readonly byte[] kThrowableScenery_Char = { 0x42, 0x44, 0x46, 0, 0x46, 0x44, 0x42, 0x44, 0x44, 0, 0x46, 0x44 };
    public static readonly byte[] kThrowableScenery_Flags = { 0xc, 0xc, 0xc, 0, 0, 0, 0xb0, 0x08, 0xb4 };
    private static readonly short[] kThrowableScenery_DrawLarge_X = { -8, 8, -8, 8 };
    private static readonly short[] kThrowableScenery_DrawLarge_Y = { -14, -14, 2, 2 };
    private static readonly byte[] kThrowableScenery_DrawLarge_Flags = { 0, 0x40, 0x80, 0xc0 };
    private static readonly short[] kThrowableScenery_DrawLarge_X2 = { -6, 0, 6 };
    private static readonly byte[] kThrowableScenery_DrawLarge_OamFlags = { 0xc, 0 };
    private static readonly sbyte[] kScatterDebris_X = { -8, 8, -8, 8 };
    private static readonly sbyte[] kScatterDebris_Y = { -8, -8, 8, 8 };
    private static readonly byte[] kMovableMantle_X = { 0, 0x10, 0x20, 0, 0x10, 0x20 };
    private static readonly byte[] kMovableMantle_Y = { 0, 0, 0, 0x10, 0x10, 0x10 };
    private static readonly byte[] kMovableMantle_Char = { 0xc, 0xe, 0xc, 0x2c, 0x2e, 0x2c };
    private static readonly byte[] kMovableMantle_Flags = { 0x31, 0x31, 0x71, 0x31, 0x31, 0x71 };

    private static readonly byte[] kSprite_SimplifiedTileAttr = {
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

    private static readonly byte[] kSoldier_Gfx = { 8, 0, 12, 5 };
    private static readonly byte[] kSoldier_Delay = { 0x60, 0xc0, 0xff, 0x40 };
    private static readonly byte[] kSoldier_Draw1_Char = { 0x42, 0x42, 0x40, 0x44 };
    private static readonly byte[] kSoldier_Draw1_Flags = { 0x40, 0, 0, 0 };
    private static readonly sbyte[] kSoldier_Draw1_Yd = {
        7, 8, 7, 8, 8, 7, 8, 7, 8, 7, 8, 8, 7, 8, 8, 8,
        8, 8, 8, 8, 8, 8, 8, 8, 8, 8,
    };
    private static readonly sbyte[] kSoldier_Draw2_Xd = {
        -4, 4, 10, 10, -4, 4, 10, 10, -4, 4, 10, 10, -4, 4, 10, 10,
        -4, -4, 0, 0, -4, -4, 0, 0, -3, -3, 0, 0, -3, -3, -4, 4,
        -3, -3, -4, 4, -3, -3, -4, 4, -3, -3, -4, 4, 12, 12, 0, 0,
        12, 12, 0, 0, 11, 11, 0, 0, -4, 4, 0, 0, -4, 4, 0, 0,
        -4, 4, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        -4, 4, 0, 0, -4, 4, 0, 0, -4, 4, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0,
    };
    private static readonly sbyte[] kSoldier_Draw2_Yd = {
        0, 0, 2, 10, 0, 0, 2, 10, 0, 0, 1, 9, 0, 0, 2, 10,
        -2, 6, 1, 1, -2, 6, 2, 2, -2, 6, 1, 1, -5, 3, 0, 0,
        -4, 4, 0, 0, -4, 4, 0, 0, -5, 3, 0, 0, -2, 6, 1, 1,
        -2, 6, 2, 2, -2, 6, 1, 1, 0, 0, 8, 8, 0, 0, 8, 8,
        0, 0, 8, 8, 0, 0, 8, 8, 0, 0, 8, 8, 0, 0, 8, 8,
        0, 0, 8, 8, 0, 0, 8, 8, 0, 0, 8, 8, 0, 0, 8, 8,
        0, 0, 8, 8, 0, 0, 8, 8,
    };
    private static readonly byte[] kSoldier_Draw2_Char = {
        0x48, 0x49, 0x6d, 0x7d, 0x49, 0x48, 0x6d, 0x7d, 0x46, 0x46, 0x6d, 0x7d, 0x4b, 0x46, 0x6d, 0x7d,
        0x4d, 0x5d, 0x4e, 0x4e, 0x4d, 0x5d, 0x60, 0x60, 0x4d, 0x5d, 0x62, 0x62, 0x6d, 0x7d, 0x64, 0x64,
        0x6d, 0x7d, 0x66, 0x67, 0x6d, 0x7d, 0x67, 0x66, 0x6d, 0x7d, 0x64, 0x69, 0x4d, 0x5d, 0x4e, 0x4e,
        0x4d, 0x5d, 0x60, 0x60, 0x4d, 0x5d, 0x62, 0x62, 2, 3, 0x20, 0x20, 2, 0xc, 0x20, 0x20,
        2, 0xc, 0x20, 0x20, 8, 8, 0x20, 0x20, 0xe, 0xe, 0x20, 0x20, 0xe, 0xe, 0x20, 0x20,
        5, 6, 0x20, 0x20, 0x22, 6, 0x20, 0x20, 0x22, 6, 0x20, 0x20, 8, 8, 0x20, 0x20,
        0xe, 0xe, 0x20, 0x20, 0xe, 0xe, 0x20, 0x20,
    };
    private static readonly byte[] kSoldier_Draw2_Flags = {
        0, 0, 0, 0, 0x40, 0x40, 0, 0, 0, 0x40, 0, 0, 0, 0x40, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x40,
        0, 0, 0, 0, 0, 0, 0x40, 0x40, 0, 0, 0, 0x40, 0x40, 0x40, 0x40, 0x40,
        0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x40, 0x40, 0x40, 0x40,
        0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40,
    };
    private static readonly byte[] kSoldier_Draw2_Big = {
        2, 2, 0, 0, 2, 2, 0, 0, 2, 2, 0, 0, 2, 2, 0, 0,
        0, 0, 2, 2, 0, 0, 2, 2, 0, 0, 2, 2, 0, 0, 2, 2,
        0, 0, 2, 2, 0, 0, 2, 2, 0, 0, 2, 2, 0, 0, 2, 2,
        0, 0, 2, 2, 0, 0, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2,
        2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2,
        2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2,
        2, 2, 2, 2, 2, 2, 2, 2,
    };
    private static readonly byte[] kSoldier_Draw2_OamIdx = { 12, 12, 12, 4 };
    private static readonly sbyte[] kSoldier_Draw3_Xd = {
        -3, -3, -4, -4, -4, -4, -4, -4, -11, -3, -11, -3, -16, -8, 12, 12,
        12, 12, 12, 12, 12, 12, 21, 13, 21, 13, 24, 16,
    };
    private static readonly sbyte[] kSoldier_Draw3_Yd = {
        11, 19, 11, 19, 10, 18, 14, 22, 8, 8, 8, 8, 6, 6, -10, -2,
        -9, -1, -9, -1, -16, -8, 8, 8, 8, 8, 6, 6,
    };
    private static readonly byte[] kSoldier_Draw3_Char = {
        0x7b, 0x6b, 0x7b, 0x6b, 0x7b, 0x6b, 0x7b, 0x6b, 0x6c, 0x7c, 0x6c, 0x7c, 0x6c, 0x7c, 0x6b, 0x7b,
        0x6b, 0x7b, 0x6b, 0x7b, 0x6b, 0x7b, 0x6c, 0x7c, 0x6c, 0x7c, 0x6c, 0x7c,
    };
    private static readonly byte[] kSoldier_Draw3_Flags = {
        0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40,
    };
    private static readonly byte[] kSoldier_Draw3_OamIdx = { 4, 4, 4, 20 };
    private static readonly sbyte[] kSoldier_Xvel = { 8, -8, 0, 0 };
    private static readonly sbyte[] kSoldier_Yvel = { 0, 0, 8, -8 };
    private static readonly byte[] kSoldier_Gfx2 = {
        11, 12, 13, 12, 4, 5, 6, 5, 0, 1, 2, 3, 7, 8, 9, 10,
        17, 18, 17, 18, 7, 8, 7, 8, 3, 4, 3, 4, 13, 14, 13, 14,
    };
    private static readonly sbyte[] kSoldierB_Xvel = { 1, 1, -1, -1, -1, -1, 1, 1 };
    private static readonly sbyte[] kSoldierB_Yvel = { -1, 1, 1, -1, -1, 1, 1, -1 };
    private static readonly sbyte[] kSoldierB_Xvel2 = { 8, 0, -8, 0, -8, 0, 8, 0 };
    private static readonly sbyte[] kSoldierB_Yvel2 = { 0, 8, 0, -8, 0, 8, 0, -8 };
    private static readonly byte[] kSoldierB_Dir = { 0, 2, 1, 3, 1, 2, 0, 3 };
    private static readonly byte[] kSoldierB_Mask2 = { 1, 4, 2, 8, 2, 4, 1, 8 };
    private static readonly byte[] kSoldierB_Mask = { 8, 1, 4, 2, 8, 2, 4, 1 };
    private static readonly byte[] kSoldierB_NextB2 = { 1, 2, 3, 0, 5, 6, 7, 4 };
    private static readonly byte[] kSoldierB_NextB = { 3, 0, 1, 2, 7, 4, 5, 6 };
    private static readonly byte[] kSoldier_HeadDirs = {
        0, 2, 2, 2, 0, 3, 3, 3, 1, 3, 3, 3, 1, 2, 2, 2,
        2, 0, 0, 0, 2, 1, 1, 1, 3, 1, 1, 1, 3, 0, 0, 0,
    };
    private static readonly byte[] kSoldier_Tab1 = { 13, 13, 12, 12 };
    private static readonly byte[] kSoldier_DrawShadow = { 0xc, 0xc, 0xa, 0xa };
    private static readonly sbyte[] kSoldier_SetTowardsVel = { 14, -14, 0, 0, 14, -14 };
    private static readonly byte[] kSprite_SpawnProbeStaggered_Tab = { 0x10, 0x30, 0, 0x20 };

    private static readonly sbyte[] kSpawnProbe_Xvel = {
        -16, -16, -16, -16, -16, -16, -16, -16, -16, -14, -12, -10, -8, -6, -4, -2,
        0, 2, 4, 6, 8, 10, 12, 14, 16, 16, 16, 16, 16, 16, 16, 16,
        16, 16, 16, 16, 16, 16, 16, 16, 14, 12, 10, 8, 6, 4, 2, 0,
        -2, -4, -6, -8, -10, -12, -14, -16, -16, -16, -16, -16, -16, -16, -16, -16,
    };
    private static readonly sbyte[] kSpawnProbe_Yvel = {
        0, 2, 4, 6, 8, 10, 12, 14, 16, 16, 16, 16, 16, 16, 16, 16,
        16, 16, 16, 16, 16, 16, 16, 16, 14, 12, 10, 8, 6, 4, 2, 0,
        -2, -4, -6, -8, -10, -12, -14, -16, -16, -16, -16, -16, -16, -16, -16, -16,
        -16, -16, -16, -16, -16, -16, -16, -16, -14, -12, -10, -8, -6, -4, -2, 0,
    };

    private static readonly byte[] kChainBallTrooper_Tab1 = { 0x0d, 0x60, 0x22, 0x10 };
    private static readonly byte[] kFlailTrooperGfx = {
        0x10, 0x11, 0x12, 0x13, 0x10, 0x11, 0x12, 0x13, 6, 7, 8, 9, 6, 7, 8, 9,
        0, 1, 2, 3, 0, 1, 4, 5, 0xa, 0xb, 0xc, 0xd, 0xa, 0xb, 0xe, 0xf,
    };
    private static readonly byte[] kJavelinTrooper_Tab2 = {
        25, 25, 24, 24, 23, 23, 23, 23, 19, 19, 18, 18, 17, 17, 17, 17,
        16, 16, 15, 15, 14, 14, 14, 14, 22, 22, 21, 21, 20, 20, 20, 20,
        20, 20, 18, 18, 18, 16, 16, 16, 21, 21,  8,  8,  8,  6,  6,  6,
        22, 22,  4,  4,  4,  3,  3,  3, 23, 23, 15, 15, 15, 11, 11, 11,
    };
    private static readonly sbyte[] kSprite_Recruit_Xvel = { 12, -12, 0, 0, 18, -18, 0, 0 };
    private static readonly sbyte[] kSprite_Recruit_Yvel = { 0, 0, 12, -12, 0, 0, 18, -18 };
    private static readonly sbyte[] kSprite_Recruit_Gfx = { 0, 2, 4, 6, 1, 3, 5, 7 };
    private static readonly byte[] kRecruit_Moving_HeadDir = { 2, 3, 2, 3, 0, 1, 0, 1 };
    private static readonly short[] kRecruit_Draw_X = { 2, 2, -2, -2, 0, 0, 0, 0 };
    private static readonly byte[] kRecruit_Draw_Char = { 0x8a, 0x8c, 0x8a, 0x8c, 0x86, 0x88, 0x8e, 0xa0 };
    private static readonly byte[] kRecruit_Draw_Flags = { 0x40, 0x40, 0, 0, 0, 0, 0, 0 };
    private static readonly byte[] kSprite_Zora_SurfacingGfx = { 4, 3, 2, 1, 2, 1, 2, 1, 2, 1, 2, 1, 2, 1, 0, 0 };
    private static readonly byte[] kChainBallTrooperHead_Char = { 2, 2, 0, 4 };
    private static readonly byte[] kChainBallTrooperHead_Flags = { 0x40, 0, 0, 0 };

    private static readonly sbyte[] kFlailTrooperBody_X = {
        -4, 4, 12, -4, 4, 13, -4, 4, 13, -4, 4, 13, -4, 4, 13, -4,
        4, 13, 0, 0, 4, 0, 0, 5, 0, 0, 6, 0, 0, 4, -4, 4,
        -6, -4, 4, -5, -4, 4, -5, -4, 4, -6, -4, 4, -5, -4, 4, -6,
        0, 0, 4, 0, 0, 3, 0, 0, 2, 0, 0, 4, 0, 0, 0, 0,
        0, 0, -4, 4, 4, -4, 4, 4,
    };
    private static readonly sbyte[] kFlailTrooperBody_Y = {
        0, 0, -4, 0, 0, -4, 0, 0, -3, 0, 0, -2, 0, 0, -3, 0,
        0, -2, 0, 0, 1, 0, 0, 1, 0, 0, 2, 0, 0, 2, 0, 0,
        -2, 0, 0, -2, 0, 0, -1, 0, 0, -1, 0, 0, -1, 0, 0, -1,
        0, 0, 1, 0, 0, 1, 0, 0, 2, 0, 0, 2, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0,
    };
    private static readonly byte[] kFlailTrooperBody_Char = {
        0x46, 6, 0x2f, 0x46, 6, 0x2f, 0x48, 0xd, 0x2f, 0x48, 0xd, 0x2f, 0x49, 0xc, 0x2f, 0x49,
        0xc, 0x2f, 8, 8, 0x2f, 8, 8, 0x2f, 0x22, 0x22, 0x2f, 0x22, 0x22, 0x2f, 0xa, 0x64,
        0x2f, 0xa, 0x64, 0x2f, 0x2c, 0x67, 0x2f, 0x2c, 0x67, 0x2f, 0x2d, 0x66, 0x2f, 0x2d, 0x66, 0x2f,
        8, 8, 0x2f, 8, 8, 0x2f, 0x22, 0x22, 0x2f, 0x22, 0x22, 0x2f, 0x62, 0x62, 0x62, 0x62,
        0x62, 0x62, 0x46, 0x4b, 0x4b, 0x69, 0x64, 0x64,
    };
    private static readonly byte[] kFlailTrooperBody_Flags = {
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x40, 0x40, 0, 0x40,
        0x40, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0x40,
        0x40, 0, 0x40, 0x40, 0, 0, 0x40, 0, 0, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40,
        0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0,
        0, 0, 0, 0x40, 0x40, 0, 0x40, 0x40,
    };
    private static readonly byte[] kFlailTrooperBody_Big = {
        2, 2, 0, 2, 2, 0, 2, 2, 0, 2, 2, 0, 2, 2, 0, 2,
        2, 0, 2, 2, 0, 2, 2, 0, 2, 2, 0, 2, 2, 0, 2, 2,
        0, 2, 2, 0, 2, 2, 0, 2, 2, 0, 2, 2, 0, 2, 2, 0,
        2, 2, 0, 2, 2, 0, 2, 2, 0, 2, 2, 0, 2, 2, 2, 2,
        2, 2, 2, 2, 2, 2, 2, 2,
    };
    private static readonly byte[] kFlailTrooperBody_Num = {
        2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2,
        2, 2, 2, 2, 1, 1, 1, 1,
    };
    private static readonly byte[] kFlailTrooperBody_SprOffs = {
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 8, 8, 8, 8,
    };

    public static readonly ushort[] kSinusLookupTable = { 0, 3, 6, 9, 12, 15, 18, 21, 25, 28, 31, 34, 37, 40, 40, 46, 49, 53, 56, 59, 62, 65, 68, 71, 74, 77, 80, 83, 86, 89, 92, 95, 97, 100, 103, 106, 109, 112, 115, 117, 120, 123, 126, 128, 131, 134, 136, 139, 142, 144, 147, 149, 152, 155, 157, 159, 162, 164, 167, 169, 171, 174, 176, 178, 181, 183, 185, 187, 189, 191, 193, 195, 197, 199, 201, 203, 205, 207, 209, 211, 212, 214, 216, 217, 219, 221, 222, 224, 225, 227, 228, 230, 231, 232, 234, 235, 236, 237, 238, 239, 241, 242, 243, 244, 244, 245, 246, 247, 248, 249, 249, 250, 251, 251, 252, 252, 253, 253, 254, 254, 254, 255, 255, 255, 255, 255, 255, 255, 256, 255, 255, 255, 255, 255, 255, 255, 254, 254, 254, 253, 253, 252, 252, 251, 251, 250, 249, 249, 248, 247, 246, 245, 244, 244, 243, 242, 241, 239, 238, 237, 236, 235, 234, 232, 231, 230, 228, 227, 225, 224, 222, 221, 219, 217, 216, 214, 212, 211, 209, 207, 205, 203, 201, 199, 197, 195, 193, 191, 189, 187, 185, 183, 181, 178, 176, 174, 171, 169, 167, 164, 162, 159, 157, 155, 152, 149, 147, 144, 142, 139, 136, 134, 131, 128, 126, 123, 120, 117, 115, 112, 109, 106, 103, 100, 97, 95, 92, 89, 86, 83, 80, 77, 74, 71, 68, 65, 62, 59, 56, 53, 49, 46, 43, 40, 37, 34, 31, 28, 25, 21, 18, 15, 12, 9, 6, 3 };
    private static readonly byte[] kFlailTrooperWeapon_Tab4 = { 0x33, 0x66, 0x99, 0xcc };
    private static readonly byte[] kFlailTrooperWeapon_Tab0 = {
        0x10, 0x12, 0x14, 0x16, 0x18, 0x1a, 0x1c, 0x1e, 0x20, 0x22, 0x24, 0x26, 0x28, 0x2a, 0x2c, 0x2e,
        0x30, 0x2e, 0x2c, 0x2a, 0x28, 0x26, 0x24, 0x22, 0x20, 0x1e, 0x1c, 0x1a, 0x18, 0x16, 0x14, 0x12,
    };
    private static readonly sbyte[] kFlailTrooperWeapon_Tab1 = { 4, 4, 12, -5 };
    private static readonly sbyte[] kFlailTrooperWeapon_Tab2 = { -2, -2, -6, -4 };
    private static readonly byte[] kFlailTrooperAttackDir = { 3, 1, 2, 0 };
    private static readonly byte[] kSprite_WarpVortex_Flags = { 0, 0x40, 0xc0, 0x80 };
    private static readonly sbyte[] kSpriteRope_Gfx = { 0, 0, 2, 3, 2, 3, 1, 1 };
    private static readonly sbyte[] kSpriteRope_Flags = { 0, 0x40, 0, 0, 0x40, 0x40, 0, 0x40 };
    private static readonly sbyte[] kSpriteRope_Tab1 = { 4, 5, 2, 3, 0, 1, 6, 7 };
    private static readonly sbyte[] kSpriteRope_Xvel = { 8, -8, 0, 0, 16, -16, 0, 0 };
    private static readonly sbyte[] kSpriteRope_Yvel = { 0, 0, 8, -8, 0, 0, 16, -16 };
    private static readonly sbyte[] kSpriteRope_Tab0 = { 2, 3, 1, 0 };
    private static readonly byte[] kSpawnBee_InitDelay = { 64, 64, 255, 255 };
    private static readonly sbyte[] kSpawnBee_InitVel_C = { 15, 5, -5, -15, 20, 10, -10, -20 };

    private static sbyte[] kSpawnBee_InitVel => VersionTables.SBytes("kSpawnBee_InitVel", kSpawnBee_InitVel_C);   // (a version's own: tools/RomData/code_operands.txt)

    // kLargeShadow_Dmd is defined in Part3 (Ganon draw section)
    private static readonly byte[] kHelmasaur_Tab0 = {
        0, 1, 2, 3, 4, 5, 6, 7, 8, 8, 8, 8, 8, 8, 8, 8,
        8, 8, 8, 8, 8, 8, 8, 8, 8, 7, 6, 5, 4, 3, 2, 1,
    };
    private static readonly byte[] kFluteBoyAnimal_OamFlags = { 0x40, 0 };
    private static readonly byte[] kFluteBoyAnimal_Gfx = { 0, 1, 2 };
    private static readonly byte[] kGibo_OamFlags = { 0, 0x40, 0xc0, 0x80 };
    private static readonly byte[] kGibo_OamFlags2 = { 11, 7 };

    // Ganon draw tables (kGanon_Draw_X, Y, Char, Flags, etc.) are defined in Part3

    // =========================================================================
    // Handler Registration
    // =========================================================================
    static partial void RegisterHandlers_Part1()
    {
        // Sprite types that map to functions in this file (lines 1-5200)
        kSpriteActiveRoutines[0x04] = Sprite_PullSwitch_bounce;
        kSpriteActiveRoutines[0x05] = Sprite_PullSwitch_bounce;
        kSpriteActiveRoutines[0x06] = Sprite_PullSwitch_bounce;
        kSpriteActiveRoutines[0x07] = Sprite_PullSwitch_bounce;
        kSpriteActiveRoutines[0x41] = Sprite_41_BlueGuard;
        kSpriteActiveRoutines[0x42] = Sprite_41_BlueGuard;
        kSpriteActiveRoutines[0x43] = Sprite_41_BlueGuard;
        kSpriteActiveRoutines[0x44] = Sprite_44_BluesainBolt;
        kSpriteActiveRoutines[0x45] = Sprite_45_HogSpearMan;
        kSpriteActiveRoutines[0x46] = Sprite_46_BlueArcher;
        kSpriteActiveRoutines[0x47] = Sprite_47_GreenBushGuard;
        kSpriteActiveRoutines[0x48] = Sprite_48_RedJavelinGuard;
        kSpriteActiveRoutines[0x49] = Sprite_49_RedBushGuard;
        kSpriteActiveRoutines[0x4A] = Sprite_4A_BombGuard;
        kSpriteActiveRoutines[0x4B] = Sprite_4B_GreenKnifeGuard;
        kSpriteActiveRoutines[0x4C] = Sprite_4C_Geldman;
        kSpriteActiveRoutines[0x4D] = Sprite_4D_Toppo;
        kSpriteActiveRoutines[0x4E] = Sprite_4E_Popo;
        kSpriteActiveRoutines[0x4F] = Sprite_4E_Popo;
        kSpriteActiveRoutines[0x50] = Sprite_50_Cannonball;
        kSpriteActiveRoutines[0x51] = Sprite_51_ArmosStatue;
        kSpriteActiveRoutines[0x52] = Sprite_52_KingZora;
        kSpriteActiveRoutines[0x53] = Sprite_53_ArmosKnight;
        kSpriteActiveRoutines[0x54] = Sprite_54_Lanmolas;
        kSpriteActiveRoutines[0x55] = Sprite_55_Zora;
        kSpriteActiveRoutines[0x56] = Sprite_56_WalkingZora;
        kSpriteActiveRoutines[0x57] = Sprite_57_DesertStatue;
        kSpriteActiveRoutines[0x58] = Sprite_58_Crab;
        kSpriteActiveRoutines[0x59] = Sprite_59_LostWoodsBird;
        kSpriteActiveRoutines[0x5A] = Sprite_5A_LostWoodsSquirrel;
        kSpriteActiveRoutines[0x5B] = Sprite_5B_Spark_Clockwise;
        kSpriteActiveRoutines[0x5C] = Sprite_5B_Spark_Clockwise;
        kSpriteActiveRoutines[0x5D] = Sprite_5D_Roller_VerticalDownFirst;
        kSpriteActiveRoutines[0x5E] = Sprite_5D_Roller_VerticalDownFirst;
        kSpriteActiveRoutines[0x5F] = Sprite_5D_Roller_VerticalDownFirst;
        kSpriteActiveRoutines[0x60] = Sprite_5D_Roller_VerticalDownFirst;
        kSpriteActiveRoutines[0x61] = Sprite_61_Beamos;
        kSpriteActiveRoutines[0x62] = Sprite_62_MasterSword;
        kSpriteActiveRoutines[0x63] = Sprite_63_DebirandoPit;
        kSpriteActiveRoutines[0x64] = Sprite_64_Debirando;
        kSpriteActiveRoutines[0x65] = Sprite_65_ArcheryGame;
        kSpriteActiveRoutines[0x66] = Sprite_66_WallCannonVerticalLeft;
        kSpriteActiveRoutines[0x67] = Sprite_66_WallCannonVerticalLeft;
        kSpriteActiveRoutines[0x68] = Sprite_66_WallCannonVerticalLeft;
        kSpriteActiveRoutines[0x69] = Sprite_66_WallCannonVerticalLeft;
        kSpriteActiveRoutines[0x6A] = Sprite_6A_BallNChain;
        kSpriteActiveRoutines[0x6B] = Sprite_6B_CannonTrooper;
        kSpriteActiveRoutines[0x6C] = Sprite_6C_MirrorPortal;
        kSpriteActiveRoutines[0x6D] = Sprite_6D_Rat;
        kSpriteActiveRoutines[0x6E] = Sprite_6E_Rope;
        kSpriteActiveRoutines[0x6F] = Sprite_6F_Keese;
        kSpriteActiveRoutines[0x70] = Sprite_70_KingHelmasaurFireball;
        kSpriteActiveRoutines[0xEE] = Sprite_EE_MovableMantle;
        // Additional sprite types from C reference dispatch table
        kSpriteActiveRoutines[0x00] = Sprite_Raven;
        kSpriteActiveRoutines[0x29] = Sprite_HumanMulti_1;
        kSpriteActiveRoutines[0x2A] = Sprite_SweepingLady;
        kSpriteActiveRoutines[0x2C] = Sprite_Lumberjacks;
        kSpriteActiveRoutines[0x2D] = Sprite_2D_TelepathicTile;
        kSpriteActiveRoutines[0x30] = Sprite_MazeGameGuy;
        kSpriteActiveRoutines[0x31] = Sprite_FortuneTeller;
    }

    // =========================================================================
    // Utility functions (inline helpers from C)
    // =========================================================================
    private static byte ChainBallMult(ushort a, byte b)
    {
        if (a >= 256) return b;
        int p = a * b;
        return (byte)((p >> 8) + (p >> 7 & 1));
    }

    private static byte GuruguruBarMult(ushort a, byte b)
    {
        if (a >= 256) return b;
        int p = a * b;
        return (byte)((p >> 8) + (p >> 7 & 1));
    }

    private static sbyte GuruguruBarSin(ushort a, byte b)
    {
        byte t = GuruguruBarMult(kSinusLookupTable[a & 0xff], b);
        return (sbyte)((a & 0x100) != 0 ? -t : t);
    }

    private static byte HelmasaurMult(ushort a, byte b)
    {
        if (a >= 256) return b;
        int p = a * b;
        return (byte)((p >> 8) + (p >> 7 & 1));
    }

    private static sbyte HelmasaurSin(ushort a, byte b)
    {
        byte t = HelmasaurMult(kSinusLookupTable[a & 0xff], b);
        return (sbyte)((a & 0x100) != 0 ? -t : t);
    }

    // =========================================================================
    // Local helpers
    // =========================================================================
    private static byte GetRandomNumber() => Misc.GetRandomNumber();
    static partial void RegisterHandlers_Part2()
    {
        kSpriteActiveRoutines[0x09] = Sprite_09_GiantMoldorm;
        kSpriteActiveRoutines[0x01] = Sprite_01_Vulture_bounce;
        kSpriteActiveRoutines[0x27] = Sprite_27_Deadrock;
        kSpriteActiveRoutines[0x20] = Sprite_20_Sluggula;
        kSpriteActiveRoutines[0x19] = Sprite_19_Poe;
        kSpriteActiveRoutines[0x18] = Sprite_18_MiniMoldorm;
        kSpriteActiveRoutines[0x12] = Sprite_12_Moblin;
        kSpriteActiveRoutines[0x0E] = Sprite_0E_Snapdragon;
        kSpriteActiveRoutines[0x22] = Sprite_22_Ropa;
        kSpriteActiveRoutines[0x11] = Sprite_11_Hinox;
        kSpriteActiveRoutines[0x23] = Sprite_23_RedBari;
        kSpriteActiveRoutines[0x13] = Sprite_13_MiniHelmasaur;
        kSpriteActiveRoutines[0x26] = Sprite_26_HardhatBeetle;
        kSpriteActiveRoutines[0x15] = Sprite_15_Antifairy;
        kSpriteActiveRoutines[0x0B] = Sprite_0B_Cucco;
        kSpriteActiveRoutines[0x17] = Sprite_17_Hoarder;
        kSpriteActiveRoutines[0x28] = Sprite_28_DarkWorldHintNPC;
        kSpriteActiveRoutines[0x2E] = Sprite_2E_FluteKid;
        kSpriteActiveRoutines[0x1A] = Sprite_1A_Smithy;
        kSpriteActiveRoutines[0x1B] = Sprite_1B_Arrow;
        kSpriteActiveRoutines[0x1E] = Sprite_1E_CrystalSwitch;
        kSpriteActiveRoutines[0x76] = Sprite_76_Zelda;
        kSpriteActiveRoutines[0xE7] = Sprite_E7_Mushroom;
        kSpriteActiveRoutines[0xE8] = Sprite_E8_FakeSword;
        kSpriteActiveRoutines[0xE9] = Sprite_E9_PotionShop;
        kSpriteActiveRoutines[0xEC] = Sprite_EC_ThrownItem;
        kSpriteActiveRoutines[0x34] = Sprite_YoungSnitchLady;
        kSpriteActiveRoutines[0x35] = Sprite_InnKeeper;
        kSpriteActiveRoutines[0x36] = Sprite_Witch;
        kSpriteActiveRoutines[0x2F] = Sprite_MazeGameLady;
        // 0x37-0x3A are registered in Part3 (Waterfall, EyeStatue, Locksmith, MagicBat)
        kSpriteActiveRoutines[0xF2] = Sprite_DustCloud;
        kSpriteActiveRoutines[0xEA] = Sprite_HeartContainer;
        kSpriteActiveRoutines[0xEB] = Sprite_HeartPiece;
        kSpriteActiveRoutines[0x3B] = Sprite_DashItem;
        kSpriteActiveRoutines[0x05] = Sprite_05_PullSwitchDown;
        kSpriteActiveRoutines[0x06] = Sprite_06_PullSwitchDown;
        kSpriteActiveRoutines[0x07] = Sprite_07_PullSwitchUp;
        kSpriteActiveRoutines[0x08] = Sprite_08_PullSwitchUp;
        // Duplicate type IDs sharing existing handlers (from C reference dispatch table)
        kSpriteActiveRoutines[0x24] = Sprite_23_RedBari;
        kSpriteActiveRoutines[0x3E] = Sprite_17_Hoarder;
        kSpriteActiveRoutines[0x77] = Sprite_15_Antifairy;
        kSpriteActiveRoutines[0x32] = Sprite_QuarrelBros;
        kSpriteActiveRoutines[0x3C] = Sprite_TroughBoy;
        kSpriteActiveRoutines[0x3D] = Sprite_OldSnitchLady;
        kSpriteActiveRoutines[0x74] = Sprite_RunningMan;
        kSpriteActiveRoutines[0x75] = Sprite_BottleVendor;
    }

    // =========================================================================
    // Draw routines and helper functions ported from sprite_main.c
    // =========================================================================

    // --- Priest_Draw (8dcf31) ---
    // kPriest_Dmd is defined in SpriteMain_Part1.cs

    private static void Priest_Draw(int k)
    {
        int j = sprite_D[k] * 2 + sprite_graphics[k];
        PrepOamCoordsRet info = default;
        Sprite.Oam_AllocateDeferToPlayer(k);
        Sprite.Sprite_DrawMultiple(k, kPriest_Dmd, j * 2, 2, ref info);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // --- Uncle_Draw (8dd391) ---
    private static readonly DrawMultipleData[] kUncleDraw_Table = {
        new(  0, -10, 0x0e00, 2), new(  0,   0, 0x0c06, 2),
        new(  0, -10, 0x0e00, 2), new(  0,   0, 0x0c06, 2),
        new(  0, -10, 0x0e00, 2), new(  0,   0, 0x0c06, 2),
        new(  0, -10, 0x0e02, 2), new(  0,   0, 0x0c06, 2),
        new(  0, -10, 0x0e02, 2), new(  0,   0, 0x0c06, 2),
        new(  0, -10, 0x0e02, 2), new(  0,   0, 0x0c06, 2),
        new( -7,   2, 0x0d07, 2), new( -7,   2, 0x0d07, 2),
        new( 10,  12, 0x8d05, 0), new( 10,   4, 0x8d15, 0),
        new(  0, -10, 0x0e00, 2), new(  0,   0, 0x0c04, 2),
        new( -7,   1, 0x0d07, 2), new( -7,   1, 0x0d07, 2),
        new( 10,  13, 0x8d05, 0), new( 10,   5, 0x8d15, 0),
        new(  0,  -9, 0x0e00, 2), new(  0,   1, 0x4c04, 2),
        new( -7,   8, 0x8d05, 0), new(  1,   8, 0x8d06, 0),
        new(  0, -10, 0x0e02, 2), new( -6,  -1, 0x4d07, 2),
        new(  0,   0, 0x0c23, 2), new(  0,   0, 0x0c23, 2),
        new( -9,   7, 0x8d05, 0), new( -1,   7, 0x8d06, 0),
        new(  0,  -9, 0x0e02, 2), new( -6,   0, 0x4d07, 2),
        new(  0,   1, 0x0c25, 2), new(  0,   1, 0x0c25, 2),
        new(-10, -17, 0x0d07, 2), new( 15, -12, 0x8d15, 0),
        new( 15,  -4, 0x8d05, 0), new(  0, -28, 0x0e08, 2),
        new( -8, -19, 0x0c20, 2), new(  8, -19, 0x4c20, 2),
        new(  0, -28, 0x0e08, 2), new(  0, -28, 0x0e08, 2),
        new( -8, -19, 0x0c20, 2), new(  8, -19, 0x4c20, 2),
        new( -8, -19, 0x0c20, 2), new(  8, -19, 0x4c20, 2),
    };
    private static readonly byte[] kUncleDraw_Dma3 = { 8, 8, 0, 0, 6, 6, 0, 0 };
    private static readonly byte[] kUncleDraw_Dma4 = { 0, 0, 0, 0, 4, 4, 0, 0x8b };

    // port: Game.Rules.World.UncleHolds: his sword or his shield left out (the row's first tile, his head, drawn again)
    private static DrawMultipleData[] Uncle_Table()
    {
        int holds = GameHost.World.UncleHolds & 3;
        if (holds == 3)
            return kUncleDraw_Table;
        if (s_uncleHolds == holds)
            return s_uncleTable;
        s_uncleTable = (DrawMultipleData[])kUncleDraw_Table.Clone();
        for (int i = 0; i < s_uncleTable.Length; i++)
        {
            int tile = s_uncleTable[i].char_flags & 0xfff & ~0x0f00;
            bool sword = (s_uncleTable[i].char_flags >> 8) == 0x8d, shield = tile == 0x07;
            if (sword && (holds & 1) == 0 || shield && (holds & 2) == 0)
                s_uncleTable[i] = System.Array.Find(kUncleDraw_Table[(i / 6 * 6)..(i / 6 * 6 + 6)], t => (t.char_flags >> 8) == 0x0e);
        }
        s_uncleHolds = holds;
        return s_uncleTable;
    }
    private static DrawMultipleData[] s_uncleTable;
    private static int s_uncleHolds = -1;

    private static void Uncle_Draw(int k)
    {
        Sprite.Oam_AllocateFromRegionB(0x18);
        int srcIdx = sprite_D[k] * 12 + sprite_graphics[k] * 6;
        int j = sprite_D[k] * 2 + sprite_graphics[k];
        link_dma_var3 = kUncleDraw_Dma3[j];
        link_dma_var4 = kUncleDraw_Dma4[j];
        PrepOamCoordsRet info = default;
        Sprite.Sprite_DrawMultiple(k, Uncle_Table(), srcIdx, 6, ref info);
        if (sprite_D[k] != 0 && sprite_D[k] != 3)
            Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // --- Lady_Draw (9af92c) ---
    private static readonly DrawMultipleData[] kLadyDmd = {
        new(0, -8, 0x00e0, 2), new(0,  0, 0x00e8, 2),
        new(0, -7, 0x00e0, 2), new(0,  1, 0x40e8, 2),
        new(0, -8, 0x00c0, 2), new(0,  0, 0x00c2, 2),
        new(0, -7, 0x00c0, 2), new(0,  1, 0x40c2, 2),
        new(0, -8, 0x00e2, 2), new(0,  0, 0x00e4, 2),
        new(0, -7, 0x00e2, 2), new(0,  1, 0x00e6, 2),
        new(0, -8, 0x40e2, 2), new(0,  0, 0x40e4, 2),
        new(0, -7, 0x40e2, 2), new(0,  1, 0x40e6, 2),
    };

    private static void Lady_Draw(int k)
    {
        PrepOamCoordsRet info = default;
        int idx = sprite_graphics[k] * 2 + sprite_D[k] * 4;
        Sprite.Oam_AllocateDeferToPlayer(k);
        Sprite.Sprite_DrawMultiple(k, kLadyDmd, idx, 2, ref info);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // --- Sprite_ChickenLady (9afed3) ---
    private static void Sprite_ChickenLady(int k)
    {
        sprite_D[k] = 1;
        Lady_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (sprite_delay_main[k] == 1)
        {
            dialogue_message_index = 0x17d;
            Sprite.Sprite_ShowMessageMinimal();
        }
        sprite_graphics[k] = (byte)(frame_counter >> 4 & 1);
    }

    // --- Snitch_SpawnGuard (89c02f) ---
    private static readonly ushort[] kCrazyVillageSoldier_X = { 0x120, 0x340, 0x2e0 };
    private static readonly ushort[] kCrazyVillageSoldier_Y = { 0x100, 0x3b0, 0x160 };

    private static void Snitch_SpawnGuard(int k)
    {
        SpriteSpawnInfo info;
        int j = Sprite.Sprite_SpawnDynamicallyEx(k, 0x45, out info, 0);
        if (j < 0)
            return;
        int i = sprite_type[k] == 0x3d ? 0 :
                sprite_type[k] == 0x35 ? 1 : 2;
        Sprite.Sprite_SetX(j, kCrazyVillageSoldier_X[i] + (sprcoll_x_base & 0xff00));
        Sprite.Sprite_SetY(j, kCrazyVillageSoldier_Y[i] + (sprcoll_y_base & 0xff00));
        sprite_floor[j] = 0;
        sprite_health[j] = 4;
        sprite_defl_bits[j] = 0x80;
        sprite_flags5[j] = 0x90;
        sprite_oam_flags[j] = 0xb;
    }

    // --- Overworld_DrawWoodenDoor (9bc952) ---
    private static void Overworld_DrawWoodenDoor(ushort pos, bool unlocked)
    {
        Overworld.Overworld_DrawMap16_Persist(pos, (ushort)(unlocked ? 0xda5 : 0xda4));
        Overworld.Overworld_DrawMap16_Persist((ushort)(pos + 2), (ushort)(unlocked ? 0xda7 : 0xda6));
        nmi_load_bg_from_vram = 1;
    }

    // --- RunningBoy_SpawnDustGarnish (9afb2c) ---
    private static void RunningBoy_SpawnDustGarnish(int k)  // 9afb2c
    {
        if ((++sprite_die_action[k] & 0xf) != 0)
            return;
        int j = Sprite.GarnishAllocForce();
        garnish_type[j] = 20;
        garnish_active = 20;
        Sprite.Garnish_SetX(j, Sprite.Sprite_GetX(k) + 4);
        Sprite.Garnish_SetY(j, Sprite.Sprite_GetY(k) + 28);
        garnish_countdown[j] = 10;
    }

    // --- Vulture_Draw (9ddd5e) ---
    private static readonly DrawMultipleData[] kVulture_Dmd = {
        new(-8, 0, 0x0086, 2), new( 8, 0, 0x4086, 2),
        new(-8, 0, 0x0080, 2), new( 8, 0, 0x4080, 2),
        new(-8, 0, 0x0082, 2), new( 8, 0, 0x4082, 2),
        new(-8, 0, 0x0084, 2), new( 8, 0, 0x4084, 2),
    };

    private static void Vulture_Draw(int k)
    {
        PrepOamCoordsRet info = default;
        Sprite.Sprite_DrawMultiple(k, kVulture_Dmd, sprite_graphics[k] * 2, 2, ref info);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // --- CrystalMaiden_Draw (8dce5f) ---
    // kCrystalMaiden_Dma and kCrystalMaiden_SpriteData are defined in SpriteMain_Part1.cs

    private static void CrystalMaiden_Draw(int k)
    {
        int j = sprite_D[k] * 2 + sprite_graphics[k];
        g_ram[0xAE8] = kCrystalMaiden_Dma[j * 2 + 0]; // BYTE(dma_var6)
        g_ram[0xAEA] = kCrystalMaiden_Dma[j * 2 + 1]; // BYTE(dma_var7)
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kCrystalMaiden_SpriteData, j * 2, 2);
    }

    // --- MedallionTablet_Draw (8dd1e2) ---
    private static readonly DrawMultipleData[] kMedallionTablet_Dmd = {
        new(-8, -16, 0x008c, 2), new( 8, -16, 0x408c, 2),
        new(-8,   0, 0x00ac, 2), new( 8,   0, 0x40ac, 2),
        new(-8, -13, 0x008a, 2), new( 8, -13, 0x408a, 2),
        new(-8,   0, 0x00ac, 2), new( 8,   0, 0x40ac, 2),
        new(-8,  -8, 0x008a, 2), new( 8,  -8, 0x408a, 2),
        new(-8,   0, 0x00ac, 2), new( 8,   0, 0x40ac, 2),
        new(-8,  -4, 0x008a, 2), new( 8,  -4, 0x408a, 2),
        new(-8,   0, 0x00aa, 2), new( 8,   0, 0x40aa, 2),
        new(-8,   0, 0x00aa, 2), new( 8,   0, 0x40aa, 2),
        new(-8,   0, 0x00aa, 2), new( 8,   0, 0x40aa, 2),
    };

    private static void MedallionTablet_Draw(int k)
    {
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kMedallionTablet_Dmd, sprite_graphics[k] * 4, 4);
    }

    // --- DustCloud_Draw (8dd120) ---
    private static readonly DrawMultipleData[] kDustCloud_Dmd = {
        new( 0, -3, 0x008b, 0), new( 3,  0, 0x009b, 0),
        new(-3,  0, 0xc08b, 0), new( 0,  3, 0xc09b, 0),
        new( 0, -5, 0x008a, 2), new( 5,  0, 0x008a, 2),
        new(-5,  0, 0x008a, 2), new( 0,  5, 0x008a, 2),
        new( 0, -7, 0x0086, 2), new( 7,  0, 0x0086, 2),
        new(-7,  0, 0x0086, 2), new( 0,  7, 0x0086, 2),
        new( 0, -9, 0x8086, 2), new( 9,  0, 0x8086, 2),
        new(-9,  0, 0x8086, 2), new( 0,  9, 0x8086, 2),
        new( 0, -9, 0xc086, 2), new( 9,  0, 0xc086, 2),
        new(-9,  0, 0xc086, 2), new( 0,  9, 0xc086, 2),
        new( 0, -7, 0x4086, 2), new( 7,  0, 0x4086, 2),
        new(-7,  0, 0x4086, 2), new( 0,  7, 0x4086, 2),
    };

    private static void DustCloud_Draw(int k)
    {
        sprite_oam_flags[k] = 0x14;
        Sprite.Sprite_DrawMultiple(k, kDustCloud_Dmd, sprite_graphics[k] * 4, 4);
    }

    // --- FakeSword_Draw (85eee6) ---
    // kFakeSword_Dmd is defined in SpriteMain_Part1.cs

    private static void FakeSword_Draw(int k)
    {
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kFakeSword_Dmd, 0, 2);
    }

    // --- BombosTablet_StartCutscene / EtherTablet_StartCutscene ---
    // These delegate to Player where they are already implemented.
    private static void BombosTablet_StartCutscene() { Player.BombosTablet_StartCutscene(); }
    private static void EtherTablet_StartCutscene() { Player.EtherTablet_StartCutscene(); }

    // --- FluteBoy_Draw (8dcfd9) ---
    private static readonly DrawMultipleData[] kFluteBoy_Dmd = {
        new(-1,  -1, 0x0abe, 0), new( 0,   0, 0x0aaa, 2),
        new( 0, -10, 0x0aa8, 2), new( 0,   0, 0x0aaa, 2),
        new(-1,  -1, 0x0abe, 0), new( 0,   8, 0x0abf, 0),
        new( 0, -10, 0x0aa8, 2), new( 0,   0, 0x0aaa, 2),
        new(-1,  -1, 0x0abe, 0), new( 0,   0, 0x0aaa, 2),
        new( 0, -10, 0x0aa8, 2), new( 0,   0, 0x0aaa, 2),
        new(-1,  -1, 0x0abe, 0), new( 0,   8, 0x0abf, 0),
        new( 0, -10, 0x0aa8, 2), new( 0,   0, 0x0aaa, 2),
    };

    private static void FluteBoy_Draw(int k)
    {
        FluteBoy_Draw_ret(k);
    }

    private static byte FluteBoy_Draw_ret(int k)
    {
        Sprite.Oam_AllocateFromRegionB(0x10);
        PrepOamCoordsRet info = default;
        int idx = sprite_D[k] * 8 + sprite_graphics[k] * 4;
        Sprite.Sprite_DrawMultiple(k, kFluteBoy_Dmd, idx, 4, ref info);
        return (byte)((info.x | info.y) >> 8);
    }

    private static bool FluteBoy_CheckIfPlayerClose(int k)
    {
        int xx = Sprite.Sprite_GetX(k);
        int yy = Sprite.Sprite_GetY(k) - 16;
        int x = link_x_coord - xx - (yy < 0 ? 1 : 0); // zelda bug: carry
        int y = link_y_coord - yy - (x < 0 ? 1 : 0);
        if ((x & 0x8000) != 0) x = ~x;
        if ((y & 0x8000) != 0) y = ~y;
        return (ushort)x < 48 && (ushort)y < 48;
    }

    // --- FluteAardvark_Draw (8dd040) ---
    private static readonly DrawMultipleData[] kFluteAardvark_Dmd = {
        new(0, -16, 0x06e6, 2), new(0,  -8, 0x06c8, 2),
        new(0, -16, 0x06e6, 2), new(0,  -8, 0x06ca, 2),
        new(0, -16, 0x06e8, 2), new(0,  -8, 0x06ca, 2),
        new(0, -16, 0x00cc, 2), new(0,  -8, 0x00dc, 2),
    };

    private static void FluteAardvark_Draw(int k)
    {
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kFluteAardvark_Dmd, sprite_graphics[k] * 2, 2);
    }

    // --- ReturningSmithy_Draw (86b308) ---
    private static readonly DrawMultipleData[] kReturningSmithy_Dmd = {
        new(0, 0, 0x4122, 2), new(0, 0, 0x0122, 2),
        new(0, 0, 0x4122, 2), new(0, 0, 0x0122, 2),
        new(0, 0, 0x0122, 2), new(0, 0, 0x0122, 2),
        new(0, 0, 0x4122, 2), new(0, 0, 0x4122, 2),
    };
    private static readonly byte[] kReturningSmithy_Dma = { 0xc0, 0xc0, 0xa0, 0xa0, 0x80, 0x60, 0x80, 0x60 };

    private static void ReturningSmithy_Draw(int k)
    {
        int j = sprite_D[k] * 2 + sprite_graphics[k];
        PrepOamCoordsRet info = default;
        g_ram[0xAEA] = kReturningSmithy_Dma[j]; // BYTE(dma_var7)
        Sprite.Oam_AllocateDeferToPlayer(k);
        Sprite.Sprite_DrawMultiple(k, kReturningSmithy_Dmd, j, 1, ref info);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // --- SmithyFrog_Draw (86b339) ---
    private static readonly DrawMultipleData[] kSmithyFrog_Dmd = {
        new(0, 0, 0x00c8, 2),
    };

    private static void SmithyFrog_Draw(int k)
    {
        PrepOamCoordsRet info = default;
        Sprite.Oam_AllocateDeferToPlayer(k);
        Sprite.Sprite_DrawMultiple(k, kSmithyFrog_Dmd, 0, 1, ref info);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // --- Smithy_Draw (86b673) ---
    private static readonly DrawMultipleData[] kSmithy_Dmd = {
        new(  1,   0, 0x4040, 2), new(-11, -10, 0x4060, 2),
        new( -1,   0, 0x0040, 2), new( 11, -10, 0x0060, 2),
        new(  1,   0, 0x4040, 2), new( -3, -14, 0x4044, 2),
        new( -1,   0, 0x0040, 2), new(  3, -14, 0x0044, 2),
        new(  1,   0, 0x4042, 2), new( 11, -10, 0x0060, 2),
        new( -1,   0, 0x0042, 2), new(-11, -10, 0x4060, 2),
        new(  1,   0, 0x4042, 2), new( 13,   2, 0x4062, 2),
        new( -1,   0, 0x0042, 2), new(-13,   2, 0x0062, 2),
        new(  0,   0, 0x4064, 2), new(  0,   0, 0x4062, 2),
        new(  0,   0, 0x0064, 2), new(  0,   0, 0x0064, 2),
    };

    private static void Smithy_Draw(int k)
    {
        PrepOamCoordsRet info = default;
        int idx = sprite_graphics[k] * 4 + sprite_D[k] * 2;
        Sprite.Oam_AllocateDeferToPlayer(k);
        Sprite.Sprite_DrawMultiple(k, kSmithy_Dmd, idx, 2, ref info);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // --- SmithySpark_Draw (86b72c) ---
    private static readonly DrawMultipleData[] kSmithySpark_Dmd = {
        new( 0,  3, 0x41aa, 2), new( 0, -1, 0x41aa, 2),
        new(-4,  0, 0x0190, 0), new(12,  0, 0x4190, 0),
        new(-5, -2, 0x0191, 0), new(13, -2, 0x0191, 0),
    };

    private static void SmithySpark_Draw(int k)
    {
        Sprite.Oam_AllocateFromRegionB(8);
        Sprite.Sprite_DrawMultiple(k, kSmithySpark_Dmd, sprite_graphics[k] * 2, 2);
    }

    // --- Smithy_SpawnDumbBarrierSprite (8dcb2a) ---
    private static void Smithy_SpawnDumbBarrierSprite(int k)
    {
        SpriteSpawnInfo info;
        int j = Sprite.Sprite_SpawnDynamically(k, 0x31, out info);
        if (j < 0)
            return;
        Sprite.Sprite_SetX(j, info.r0_x);
        Sprite.Sprite_SetY(j, info.r2_y);
        sprite_subtype2[j] = 1;
        sprite_flags4[j] = 0;
        sprite_ignore_projectile[j] = 1;
    }

    // --- Poe_Draw (869786) ---
    private static readonly sbyte[] kPoe_Draw_X = { 9, -1 };
    private static readonly byte[] kPoe_Draw_Char = { 0x7c, 0x80, 0xb7, 0x80 };

    private static void Poe_Draw(int k)  // 869786
    {
        PrepOamCoordsRet info = default;
        if (Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        Oam.SetOamHelper0(oam, (ushort)(info.x + kPoe_Draw_X[sprite_D[k]]), (ushort)(info.y + 9),
                          kPoe_Draw_Char[sprite_subtype2[k] >> 3 & 3], (byte)(info.flags & 0xf0 | 2), 0);
    }

    // --- Moblin_Draw (869bc4) ---
    private static readonly DrawMultipleData[] kMoblin_Dmd = {
        new(-2,   3, 0x8091, 0), new(-2,  11, 0x8090, 0),
        new( 0, -10, 0x0086, 2), new( 0,   0, 0x008a, 2),
        new(-2,   7, 0x8091, 0), new(-2,  15, 0x8090, 0),
        new( 0, -10, 0x0086, 2), new( 0,   0, 0x408a, 2),
        new( 0,  -9, 0x0084, 2), new( 0,   0, 0x00a0, 2),
        new(11,  -5, 0x0090, 0), new(11,   3, 0x0091, 0),
        new( 0,  -9, 0x0084, 2), new( 0,   0, 0x40a0, 2),
        new(11,  -8, 0x0090, 0), new(11,   0, 0x0091, 0),
        new(-4,   8, 0x0080, 0), new( 4,   8, 0x0081, 0),
        new( 0,  -9, 0x0088, 2), new( 0,   0, 0x00a6, 2),
        new(-9,   6, 0x0080, 0), new(-1,   6, 0x0081, 0),
        new( 0,  -8, 0x0088, 2), new( 0,   0, 0x00a4, 2),
        new(12,   8, 0x4080, 0), new( 4,   8, 0x4081, 0),
        new( 0,  -9, 0x4088, 2), new( 0,   0, 0x40a6, 2),
        new(17,   6, 0x4080, 0), new( 9,   6, 0x4081, 0),
        new( 0,  -8, 0x4088, 2), new( 0,   0, 0x40a4, 2),
        new(-3,  -5, 0x8091, 0), new(-3,   3, 0x8090, 0),
        new( 0, -10, 0x0086, 2), new( 0,   0, 0x00a8, 2),
        new(11, -11, 0x0090, 0), new(11,  -3, 0x0091, 0),
        new( 0,  -9, 0x0084, 2), new( 0,   0, 0x4082, 2),
        new(-2,  -3, 0x0080, 0), new( 6,  -3, 0x0081, 0),
        new( 0,  -9, 0x0088, 2), new( 0,   0, 0x00a2, 2),
        new(10,  -3, 0x4080, 0), new( 2,  -3, 0x4081, 0),
        new( 0,  -9, 0x4088, 2), new( 0,   0, 0x40a2, 2),
    };
    private static readonly byte[] kMoblin_ObjOffs = { 2, 2, 0, 0, 2, 2, 2, 2, 2, 2, 2, 2 };
    private static readonly byte[] kMoblin_HeadChar = { 0x88, 0x88, 0x86, 0x84 };
    private static readonly byte[] kMoblin_HeadFlags = { 0x40, 0, 0, 0 };

    private static void Moblin_Draw(int k)
    {
        PrepOamCoordsRet info = default;
        Sprite.Sprite_DrawMultiple(k, kMoblin_Dmd, sprite_graphics[k] * 4, 4, ref info);
        if (sprite_pause[k] != 0)
            return;
        int oamBase = Oam.GetOamCurPtr();
        if (sprite_delay_aux1[k] != 0) {
            int oam = oamBase;
            for (int i = 0; i < 4; i++, oam += 4) {
                if ((g_ram[0xA20 + ((oam - 0x800) >> 2)] & 2) == 0)  // bytewise_extended_oam[oam - oam_buf]
                    g_ram[oam + 1] = 0xf0;
            }
        }
        // Patch head tile
        int headOam = oamBase + kMoblin_ObjOffs[sprite_graphics[k]] * 4;
        int hd = sprite_head_dir[k];
        g_ram[headOam + 2] = kMoblin_HeadChar[hd];
        g_ram[headOam + 3] = (byte)((g_ram[headOam + 3] & ~0x40) | kMoblin_HeadFlags[hd]);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }
    static partial void RegisterHandlers_Part3()
    {
        kSpriteActiveRoutines[0x02] = Sprite_02_StalfosHead;
        kSpriteActiveRoutines[0x08] = Sprite_08_Octorok;
        kSpriteActiveRoutines[0x0C] = Sprite_0C_OctorokStone;
        kSpriteActiveRoutines[0x0D] = Sprite_0D_Buzzblob;
        kSpriteActiveRoutines[0x0F] = Sprite_0F_Octoballoon;
        kSpriteActiveRoutines[0x10] = Sprite_10_OctoballoonBaby;
        kSpriteActiveRoutines[0x14] = Sprite_14_ThievesTownGrate;
        kSpriteActiveRoutines[0x16] = Sprite_16_Elder_bounce;
        kSpriteActiveRoutines[0x1C] = Sprite_1C_Statue;
        kSpriteActiveRoutines[0x1D] = Sprite_1D_FluteQuest;
        kSpriteActiveRoutines[0x1F] = Sprite_1F_SickKid;
        kSpriteActiveRoutines[0x21] = Sprite_21_WaterSwitch;
        kSpriteActiveRoutines[0x25] = Sprite_25_TalkingTree;
        kSpriteActiveRoutines[0x2B] = Sprite_2B_Hobo;
        kSpriteActiveRoutines[0x33] = Sprite_33_RupeePull;
        kSpriteActiveRoutines[0x37] = Sprite_37_Waterfall;
        kSpriteActiveRoutines[0x38] = Sprite_38_EyeStatue;
        kSpriteActiveRoutines[0x39] = Sprite_39_Locksmith;
        kSpriteActiveRoutines[0x3A] = Sprite_3A_MagicBat;
        kSpriteActiveRoutines[0x71] = Sprite_71_Leever;
        kSpriteActiveRoutines[0x72] = Sprite_72_FairyPond;
        kSpriteActiveRoutines[0x73] = Sprite_73_UncleAndPriest;
        kSpriteActiveRoutines[0x78] = Sprite_78_MrsSahasrahla;
        kSpriteActiveRoutines[0xCE] = Sprite_CE_Blind;
        kSpriteActiveRoutines[0xCF] = Sprite_CF_Swamola;
        kSpriteActiveRoutines[0xD0] = Sprite_D0_Lynel;
        kSpriteActiveRoutines[0xD1] = Sprite_D1_BunnyBeam;
        kSpriteActiveRoutines[0xD2] = Sprite_D2_FloppingFish;
        kSpriteActiveRoutines[0xD3] = Sprite_D3_Stal;
        kSpriteActiveRoutines[0xD4] = Sprite_D4_Landmine;
        kSpriteActiveRoutines[0xD6] = Sprite_D6_Ganon;
        kSpriteActiveRoutines[0xD8] = Sprite_D8_Heart;
        kSpriteActiveRoutines[0xD9] = Sprite_D9_GreenRupee;
        kSpriteActiveRoutines[0xE3] = Sprite_E3_Fairy;
        kSpriteActiveRoutines[0xE4] = Sprite_E4_SmallKey;
        kSpriteActiveRoutines[0xF2] = Sprite_F2_MedallionTablet;
        // Duplicate type IDs sharing existing handlers (from C reference dispatch table)
        kSpriteActiveRoutines[0x0A] = Sprite_08_Octorok;
        kSpriteActiveRoutines[0x3F] = Sprite_TutorialGuardOrBarrier;
        kSpriteActiveRoutines[0x40] = Sprite_TutorialGuardOrBarrier;
        kSpriteActiveRoutines[0xD7] = Sprite_D6_Ganon;
        kSpriteActiveRoutines[0xDA] = Sprite_D9_GreenRupee;
        kSpriteActiveRoutines[0xDB] = Sprite_D9_GreenRupee;
        kSpriteActiveRoutines[0xDC] = Sprite_D9_GreenRupee;
        kSpriteActiveRoutines[0xDD] = Sprite_D9_GreenRupee;
        kSpriteActiveRoutines[0xDE] = Sprite_D9_GreenRupee;
        kSpriteActiveRoutines[0xDF] = Sprite_D9_GreenRupee;
        kSpriteActiveRoutines[0xE0] = Sprite_D9_GreenRupee;
        kSpriteActiveRoutines[0xE1] = Sprite_D9_GreenRupee;
        kSpriteActiveRoutines[0xE2] = Sprite_D9_GreenRupee;
        kSpriteActiveRoutines[0xE5] = Sprite_E4_SmallKey;
        kSpriteActiveRoutines[0xE6] = Sprite_D9_GreenRupee;
    }

    // -----------------------------------------------------------------------
    // Sprite_1F_SickKid (line 10403)
    // -----------------------------------------------------------------------
    private static readonly sbyte[] kBugNetKid_Gfx = { 0, 1, 0, 1, 0, 1, 2, -1 };
    private static readonly byte[] kBugNetKid_Delay = { 8, 12, 8, 12, 8, 96, 16 };
    // --- File-scope lookup tables (most defined in Part1; only Part4-specific ones here) ---

    static readonly sbyte[] kZazak_Yvel_Part4 = { 0, 0, 16, -16 };
    // RTegkBlindHead_Draw_Char and kBlindHead_Draw_Flags are defined in Part3

    static partial void RegisterHandlers_Part4()
    {
        // Sprite 0x92 - Helmasaur King
        kSpriteActiveRoutines[0x92] = Sprite_92_HelmasaurKing;
        // Sprite 0x9C - Zoro / Babasu
        kSpriteActiveRoutines[0x9C] = Sprite_9C_Zoro;
        // Sprite 0x9E - Haunted Grove Ostrich
        kSpriteActiveRoutines[0x9E] = Sprite_9E_HauntedGroveOstritch;
        // Sprite 0x9F - Haunted Grove Rabbit
        kSpriteActiveRoutines[0x9F] = Sprite_9F_HauntedGroveRabbit;
        // Sprite 0xA0 - Haunted Grove Bird
        kSpriteActiveRoutines[0xA0] = Sprite_A0_HauntedGroveBird;
        // Sprite 0xA1 - Freezor
        kSpriteActiveRoutines[0xA1] = Sprite_A1_Freezor;
        // Sprite 0xA2 - Kholdstare
        kSpriteActiveRoutines[0xA2] = Sprite_A2_Kholdstare;
        // Sprite 0xA3 - Kholdstare Shell
        kSpriteActiveRoutines[0xA3] = Sprite_A3_KholdstareShell;
        // Sprite 0xA4 - Falling Ice
        kSpriteActiveRoutines[0xA4] = Sprite_A4_FallingIce;
        // Sprite 0xA7 - Stalfos
        kSpriteActiveRoutines[0xA7] = Sprite_A7_Stalfos;
        // Sprite 0xA8 - Green Zirro / Bomber
        kSpriteActiveRoutines[0xA8] = Sprite_A8_GreenZirro;
        // Sprite 0xAA - Pikit
        kSpriteActiveRoutines[0xAA] = Sprite_AA_Pikit;
        // Sprite 0xBD - Vitreous
        kSpriteActiveRoutines[0xBD] = Sprite_BD_Vitreous;
        // Sprite 0xBE - Vitreous Eye
        kSpriteActiveRoutines[0xBE] = Sprite_BE_VitreousEye;
        // Sprite 0xBF - Lightning
        kSpriteActiveRoutines[0xBF] = Sprite_BF_Lightning;
        // Sprite 0xC0 - Catfish
        kSpriteActiveRoutines[0xC0] = Sprite_C0_Catfish;
        // Sprite 0xC1 - Cutscene Agahnim
        kSpriteActiveRoutines[0xC1] = Sprite_C1_CutsceneAgahnim;
        // Sprite 0xC2 - Boulder
        kSpriteActiveRoutines[0xC2] = Sprite_C2_Boulder;
        // Sprite 0xC3 - Gibo
        kSpriteActiveRoutines[0xC3] = Sprite_C3_Gibo;
        // Sprite 0xC4 - Thief
        kSpriteActiveRoutines[0xC4] = Sprite_C4_Thief;
        // Sprite 0xC5 - Medusa
        kSpriteActiveRoutines[0xC5] = Sprite_C5_Medusa;
        // Sprite 0xC6 - 4-Way Shooter
        kSpriteActiveRoutines[0xC6] = Sprite_C6_4WayShooter;
        // Sprite 0xC7 - Pokey / Hokbok
        kSpriteActiveRoutines[0xC7] = Sprite_C7_Pokey;
        // Sprite 0xC8 - Big Fairy
        kSpriteActiveRoutines[0xC8] = Sprite_C8_BigFairy;
        // Sprite 0xC9 - Tektite (and Phantom Ganon sub-handlers)
        kSpriteActiveRoutines[0xC9] = Sprite_C9_Tektite;
        // Sprite 0xCA - Chain Chomp
        kSpriteActiveRoutines[0xCA] = Sprite_CA_ChainChomp;
        // Sprite 0xCB - Trinexx Rock Head
        kSpriteActiveRoutines[0xCB] = Sprite_CB_TrinexxRockHead;
        // Sprite 0xD5 - Digging Game Guy
        kSpriteActiveRoutines[0xD5] = Sprite_D5_DigGameGuy;
        // Duplicate type IDs sharing existing handlers (from C reference dispatch table)
        kSpriteActiveRoutines[0x9D] = Sprite_9C_Zoro;
        kSpriteActiveRoutines[0xA5] = Sprite_Zazak_Main;
        kSpriteActiveRoutines[0xA6] = Sprite_Zazak_Main;
        kSpriteActiveRoutines[0xA9] = Sprite_A8_GreenZirro;
        kSpriteActiveRoutines[0xCC] = Sprite_CC;
        kSpriteActiveRoutines[0xCD] = Sprite_CD;
    }

    // Blind helper functions are defined in Part3 -- not duplicated here.

    // -----------------------------------------------------------------------
    //  Trinexx functions
    // -----------------------------------------------------------------------

    public static void TrinexxComponents_Initialize(int k) {
        switch (sprite_type[k]) {
        case 0xcb:
            sprite_x_lo[k] = (byte)(sprite_x_lo[k] + 8);
            sprite_y_lo[k] = (byte)(sprite_y_lo[k] + 16);
            Trinexx_CachePosition(k);
            overlord_x_lo[2] = 0; overlord_x_lo[3] = 0;
            overlord_x_lo[5] = 0; overlord_x_lo[7] = 0;
            overlord_x_hi[0] = 0; overlord_x_lo[6] = 255;
            Trinexx_RestoreXY(k);
            break;
        case 0xcc:
            sprite_graphics[k] = 3;
            sprite_delay_main[k] = 128;
            goto common;
        case 0xcd:
            sprite_delay_main[k] = 255;
            goto common;
        }
        return;
    common:
        for (int j = 0x1a; j >= 0; j--) {
            alt_sprite_type[j] = 0x40;
            alt_sprite_x_hi[j] = 0;
            alt_sprite_y_hi[j] = 0;
        }
        sprite_subtype2[k] = 1;
        Trinexx_CachePosition(k);
    }

    static void Trinexx_RestoreXY(int k) {
        sprite_x_lo[k] = sprite_A[k];
        Sprite_SetY(k, (ushort)((sprite_G[k] << 8) + sprite_C[k] + 12));
    }

    static void Trinexx_CachePosition(int k) {
        sprite_A[k] = sprite_x_lo[k];
        sprite_B[k] = sprite_x_hi[k];
        sprite_C[k] = sprite_y_lo[k];
        sprite_G[k] = sprite_y_hi[k];
    }

    static void Sprite_Trinexx_FinalPhase(int k) {
        ReadOnlySpan<byte> kGfx3 = [6, 7, 0, 1, 2, 3, 4, 5];
        ReadOnlySpan<byte> kGfx = [7, 7, 1, 1, 3, 3, 5, 5];
        ReadOnlySpan<sbyte> kXvel = [0, -31, 0, 31];
        ReadOnlySpan<sbyte> kYvel = [31, 0, -31, 0];

        int j = Sprite_ConvertVelocityToAngle(sprite_x_vel[k], sprite_y_vel[k]) >> 1;
        byte gfx = kGfx3[j];
        sprite_graphics[k] = sprite_delay_aux1[k] != 0 ? kGfx[gfx] : gfx;
        Sprite_TrinexxD_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        if (sign8(sprite_ai_state[k])) {
            byte t = sprite_delay_main[k];
            sprite_hit_timer[k] = (byte)(t | 0xe0);
            if (t == 0) {
                sprite_delay_main[k] = 12;
                if (sprite_anim_clock[k] == 0) {
                    sprite_hit_timer[k] = 255;
                    Sprite_ScheduleBossForDeath(k);
                } else {
                    sprite_anim_clock[k]--;
                    Sprite_MakeBossExplosion(k);
                }
            }
            return;
        }
        if ((frame_counter & 7) == 0)
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x31);
        j = ++sprite_subtype2[k] & 0x7f;
        moldorm_x_lo[j] = sprite_x_lo[k];
        moldorm_y_lo[j] = sprite_y_lo[k];
        moldorm_x_hi[j] = sprite_x_hi[k];
        moldorm_y_hi[j] = sprite_y_hi[k];
        if (sprite_F[k] == 14) {
            sprite_F[k] = 8;
            if (sprite_ai_state[k] == 0) sprite_ai_state[k] = 2;
        }
        Sprite_MoveXY(k);
        Sprite_CheckDamageToAndFromLink(k);
        switch (sprite_ai_state[k]) {
        case 0:
            if (--sprite_A[k] == 0) {
                sprite_ai_state[k] = 1;
                sprite_delay_main[k] = 192;
            }
            Sprite_Get16BitCoords(k);
            if (Sprite_CheckTileCollision(k) != 0) {
                sprite_D[k] = (byte)((sprite_D[k] + 1) & 3);
                sprite_delay_aux1[k] = 8;
            }
            j = sprite_D[k];
            sprite_x_vel[k] = (byte)kXvel[j];
            sprite_y_vel[k] = (byte)kYvel[j];
            break;
        case 1:
            if ((frame_counter & 1) == 0) {
                var pt = Sprite_ProjectSpeedTowardsLink(k, 31);
                Sprite_ApproachTargetSpeed(k, pt.x, pt.y);
            }
            break;
        }
    }

    static readonly sbyte[] kTrinexxD_HistPos = {
        8,  0xc, 0x10, 0x18, 0x20, 0x28, 0x30, 0x34, 0x38, 0x3c, 0x40, 0x44, 0x48, 0x4c, 0x50, 0x54,
        0x58, 0x5c, 0x60, 0x64, 0x68, 0x6c, 0x70, 0x74,
    };
    static readonly sbyte[] kSprite_TrinexxD_Gfx2 = {
        2, 2, 2, 3, 3, 3, 2, 2, 1, 1, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0,
    };
    static readonly short[] kTrinexxD_OamOffs = {
        0x10, 4, 4, 4, 0x10, 0x10, 0x10, 4, 4, 4, 4, 4, 4, 4, 4, 4,
        4, 4, 4, 4,    4,    4,    4, 4,
    };
    static void Sprite_TrinexxD_Draw(int k) {  // 9daf84
        sprite_obj_prio[k] |= 0x30;
        PrepOamCoordsRet info = default;
        SpriteDraw_TrinexxRockHead(k, ref info);
        for (int i = 0; i != sprite_anim_clock[k]; i++) {
            int j = sprite_subtype2[k] - kTrinexxD_HistPos[i] & 0x7f;
            cur_sprite_x = (ushort)(moldorm_x_hi[j] << 8 | moldorm_x_lo[j]);
            cur_sprite_y = (ushort)(moldorm_y_hi[j] << 8 | moldorm_y_lo[j]);

            if ((ushort)(SpriteAim.LinkX - cur_sprite_x + 8) < 16 &&
                (ushort)(SpriteAim.LinkY - cur_sprite_y + 16) < 16 &&
                !sign8(sprite_ai_state[k]) &&
                (countdown_for_blink | link_disable_sprite_damage | submodule_index | flag_unk1) == 0) {
                link_auxiliary_state = 1;
                link_give_damage = 8;
                link_incapacitated_timer = 16;
                link_actual_vel_x ^= 255;
                link_actual_vel_y ^= 255;
            }
            oam_cur_ptr = (ushort)(oam_cur_ptr + kTrinexxD_OamOffs[i]);
            oam_ext_cur_ptr = (ushort)(oam_ext_cur_ptr + (kTrinexxD_OamOffs[i] >> 2));
            sprite_oam_flags[k] = 1;
            if (i == 4 && sprite_ai_state[k] != 0) {
                Sprite_Trinexx_CheckDamageToFlashingSegment(k);
                sprite_oam_flags[k] = (byte)((sprite_subtype2[k] & 6) ^ sprite_oam_flags[k]);
            }
            sprite_graphics[k] = (byte)kSprite_TrinexxD_Gfx2[i];
            if (sprite_graphics[k] != 3) {
                SpriteDraw_SingleLarge(k);
            } else {
                sprite_graphics[k] = 8;
                SpriteDraw_TrinexxRockHead(k, ref info);
            }
        }
        byte_7E0FB6 = sprite_anim_clock[k];
    }

    static void Sprite_Trinexx_CheckDamageToFlashingSegment(int k) {
        ushort old_x = Sprite_GetX(k);
        ushort old_y = Sprite_GetY(k);
        Sprite_SetX(k, cur_sprite_x);
        Sprite_SetY(k, cur_sprite_y);
        sprite_defl_bits[k] = 0x80;
        sprite_flags3[k] = 0;
        Sprite_CheckDamageFromLink(k);
        sprite_defl_bits[k] = 0x84;
        sprite_flags3[k] = 0x40;
        Sprite_SetX(k, old_x);
        Sprite_SetY(k, old_y);
    }
    static partial void RegisterHandlers_Part5()
    {
        kSpriteActiveRoutines[0x7A] = Sprite_7A_Agahnim;
        kSpriteActiveRoutines[0x7B] = Sprite_7B_AgahnimBalls;
        kSpriteActiveRoutines[0x7C] = Sprite_7C_GreenStalfos;
        kSpriteActiveRoutines[0x7D] = Sprite_7D_BigSpike;
        kSpriteActiveRoutines[0x7E] = Sprite_7E_Firebar_Clockwise;
        kSpriteActiveRoutines[0x7F] = Sprite_7E_Firebar_Clockwise; // 0x7F same handler
        kSpriteActiveRoutines[0x80] = Sprite_80_Firesnake;
        kSpriteActiveRoutines[0x81] = Sprite_81_Hover;
        kSpriteActiveRoutines[0x82] = Sprite_82_AntifairyCircle;
        kSpriteActiveRoutines[0x83] = Sprite_83_GreenEyegore;
        kSpriteActiveRoutines[0x84] = Sprite_83_GreenEyegore; // RedEyegore uses same
        kSpriteActiveRoutines[0x85] = Sprite_85_YellowStalfos;
        kSpriteActiveRoutines[0x86] = Sprite_86_Kodongo;
        kSpriteActiveRoutines[0x87] = Sprite_87_KodongoFire;
        kSpriteActiveRoutines[0x88] = Sprite_88_Mothula;
        kSpriteActiveRoutines[0x89] = Sprite_89_MothulaBeam;
        kSpriteActiveRoutines[0x8A] = Sprite_8A_SpikeBlock;
        kSpriteActiveRoutines[0x8B] = Sprite_8B_Gibdo;
        kSpriteActiveRoutines[0x8C] = Sprite_8C_Arrghus;
        kSpriteActiveRoutines[0x8D] = Sprite_8D_Arrghi;
        kSpriteActiveRoutines[0x8E] = Sprite_8E_Terrorpin;
        kSpriteActiveRoutines[0x8F] = Sprite_8F_Blob;
        kSpriteActiveRoutines[0x90] = Sprite_90_Wallmaster;
        kSpriteActiveRoutines[0x91] = Sprite_91_StalfosKnight;
        kSpriteActiveRoutines[0x93] = Sprite_93_Bumper;
        kSpriteActiveRoutines[0x94] = Sprite_94_Pirogusu;
        kSpriteActiveRoutines[0x95] = Sprite_95_LaserEyeLeft;
        kSpriteActiveRoutines[0x96] = Sprite_95_LaserEyeLeft; // LaserEyeRight uses same
        kSpriteActiveRoutines[0x97] = Sprite_95_LaserEyeLeft; // LaserEyeUp
        kSpriteActiveRoutines[0x98] = Sprite_95_LaserEyeLeft; // LaserEyeDown
        kSpriteActiveRoutines[0x99] = Sprite_99_Pengator;
        kSpriteActiveRoutines[0x9A] = Sprite_9A_Kyameron;
        kSpriteActiveRoutines[0x9B] = Sprite_9B_Wizzrobe;
        kSpriteActiveRoutines[0xAB] = Sprite_AB_CrystalMaiden;
        kSpriteActiveRoutines[0xAC] = Sprite_AC_Apple;
        kSpriteActiveRoutines[0xAD] = Sprite_AD_OldMan;
        kSpriteActiveRoutines[0xAE] = Sprite_AE_Pipe_Down;
        kSpriteActiveRoutines[0xAF] = Sprite_AE_Pipe_Down; // Pipe_Up
        kSpriteActiveRoutines[0xB0] = Sprite_AE_Pipe_Down; // Pipe_Left
        kSpriteActiveRoutines[0xB1] = Sprite_AE_Pipe_Down; // Pipe_Right
        kSpriteActiveRoutines[0xB2] = Sprite_B2_PlayerBee;
        kSpriteActiveRoutines[0xB3] = Sprite_B3_PedestalPlaque;
        kSpriteActiveRoutines[0xB4] = Sprite_B4_PurpleChest;
        kSpriteActiveRoutines[0xB5] = Sprite_B5_BombShop;
        kSpriteActiveRoutines[0xB6] = Sprite_B6_Kiki;
        kSpriteActiveRoutines[0xB7] = Sprite_B7_BlindMaiden;
        kSpriteActiveRoutines[0xB8] = Sprite_B8_DialogueTester;
        kSpriteActiveRoutines[0xB9] = Sprite_B9_BullyAndPinkBall;
        kSpriteActiveRoutines[0xBA] = Sprite_BA_Whirlpool;
        kSpriteActiveRoutines[0xBB] = Sprite_BB_Shopkeeper;
        kSpriteActiveRoutines[0xBC] = Sprite_BC_Drunkard;
        kSpriteActiveRoutines[0xED] = Sprite_ED_SomariaPlatform;
        kSpriteActiveRoutines[0x79] = Sprite_79_Bee;
        // Duplicate type IDs sharing existing handlers (from C reference dispatch table)
        kSpriteActiveRoutines[0xEF] = Sprite_ED_SomariaPlatform;
        kSpriteActiveRoutines[0xF0] = Sprite_ED_SomariaPlatform;
        kSpriteActiveRoutines[0xF1] = Sprite_ED_SomariaPlatform;
    }
    // C: sprite_main.c:966
    private static readonly DrawMultipleData[] kGiantMoldorm_SegA_Dmd = {
        new(-8, -8, 0x0084, 2),
        new( 8, -8, 0x0086, 2),
        new(-8,  8, 0x00a4, 2),
        new( 8,  8, 0x00a6, 2),
        new(-8, -8, 0x4086, 2),
        new( 8, -8, 0x4084, 2),
        new(-8,  8, 0x40a6, 2),
        new( 8,  8, 0x40a4, 2),
    };
    public static void GiantMoldorm_DrawSegment_AB(int k, int lookback)
    {
        int j = sprite_subtype2[k] - lookback & 0x7f;
        cur_sprite_x = (ushort)(moldorm_x_lo[j] | moldorm_x_hi[j] << 8);
        cur_sprite_y = (ushort)(moldorm_y_lo[j] | moldorm_y_hi[j] << 8);
        oam_cur_ptr += 0x10;
        oam_ext_cur_ptr += 4;
        Sprite_DrawMultiple(k, kGiantMoldorm_SegA_Dmd, (sprite_subtype2[k] >> 1 & 1) * 4, 4);
    }

    // C: sprite_main.c:985
    private static readonly byte[] kGiantMoldorm_OamFlags = { 0, 0x40, 0xc0, 0x80 };
    public static void GiantMoldorm_DrawSegment_C_OrTail(int k, int lookback)
    {
        int j = sprite_subtype2[k] - lookback & 0x7f;
        cur_sprite_x = (ushort)(moldorm_x_lo[j] | moldorm_x_hi[j] << 8);
        cur_sprite_y = (ushort)(moldorm_y_lo[j] | moldorm_y_hi[j] << 8);
        byte bak = sprite_oam_flags[k];
        sprite_oam_flags[k] = (byte)((bak & 0x3f) | kGiantMoldorm_OamFlags[sprite_subtype2[k] >> 1 & 3]);
        SpriteDraw_SingleLarge(k);
        sprite_oam_flags[k] = bak;
    }

    // C: sprite_main.c:996
    public static void Chicken_IncrSubtype2(int k, int j)
    {
        sprite_subtype2[k] += (byte)j;
        sprite_graphics[k] = (byte)((sprite_subtype2[k] >> 4) & 1);
        Sprite_ReturnIfLifted(k);
    }

    // C: sprite_main.c:1456
    public static byte ArrgiMult(ushort a, byte b)
    {
        if (a >= 256)
            return b;
        int p = a * b;
        return (byte)((p >> 8) + (p >> 7 & 1));
    }

    // C: sprite_main.c:1463
    public static sbyte ArrgiSin(ushort a, byte b)
    {
        byte t = ArrgiMult(kSinusLookupTable[a & 0xff], b);
        return (sbyte)((a & 0x100) != 0 ? -t : t);
    }

    // C: sprite_main.c:1514
    public static int ChainChomp_OneMult(byte a, byte b)
    {
        byte at = (byte)((a & 0x80) != 0 ? -a : a);
        byte prod = (byte)(at * b >> 8);
        return (a & 0x80) != 0 ? ~prod : prod;
    }

    // C: sprite_main.c:1520
    public static byte TrinexxMult(byte a, byte b)
    {
        byte at = (byte)((a & 0x80) != 0 ? -a : a);
        int p = at * b;
        byte res = (byte)((p >> 8) + (p >> 7 & 1));
        return (byte)((a & 0x80) != 0 ? -res : res);
    }

    // C: sprite_main.c:1527
    public static byte TrinexxHeadMult(ushort a, byte b)
    {
        if (a >= 256)
            return b;
        int p = a * b;
        return (byte)((p >> 8) + (p >> 7 & 1));
    }

    // C: sprite_main.c:1534
    public static sbyte TrinexxHeadSin(ushort a, byte b)
    {
        byte t = TrinexxHeadMult(kSinusLookupTable[a & 0xff], b);
        return (sbyte)((a & 0x100) != 0 ? -t : t);
    }

    // C: sprite_main.c:1582
    public static void SpritePrep_IncrXYLow8(int k)
    {
        sprite_x_lo[k] += 8;
        sprite_y_lo[k] += 8;
    }

    // C: sprite_main.c:1404
    public static void ChainBallTrooper_Draw(int k)
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        SpriteDraw_GuardHead(k, ref info, 0x18 / 4);
        SpriteDraw_BNCBody(k, ref info, 0x14 / 4);
        SpriteDraw_BNCFlail(k, ref info);

        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        if ((sprite_flags3[k] & 0x10) != 0)
            SpriteDraw_Shadow_custom(k, ref info, kSoldier_DrawShadow[sprite_D[k]]);
    }

    /// <summary>port: Where the trooper's ball is, from his place (its top left corner, 16 x 16), as <see cref="SpriteDraw_BNCFlail"/> draws it.</summary>
    public static (int X, int Y) ChainBallTrooper_Ball(int k)
    {
        int at = sprite_A[k] | sprite_B[k] << 8, across = at + 0x80 & 0x1ff;
        byte far = sprite_ai_state[k] < 2 ? (byte)0 : kFlailTrooperWeapon_Tab0[sprite_delay_aux2[k] & 31];
        int x = ChainBallMult(kSinusLookupTable[at & 0xff], far), y = ChainBallMult(kSinusLookupTable[across & 0xff], far);
        return (((at & 0x100) != 0 ? -x : x) - 4 + kFlailTrooperWeapon_Tab1[sprite_D[k]], ((across & 0x100) != 0 ? -y : y) - 4 + kFlailTrooperWeapon_Tab2[sprite_D[k]]);
    }

    // C: sprite_main.c:3962
    public static void SpriteDraw_BNCFlail(int k, ref PrepOamCoordsRet info)  // 85b468
    {
        int oam = Oam.GetOamCurPtr();

        dungmap_var7 = (ushort)((dungmap_var7 & 0xff00) | (byte)info.x);
        dungmap_var7 = (ushort)((dungmap_var7 & 0x00ff) | (byte)info.y << 8);

        byte t;
        ushort r0 = (ushort)(sprite_A[k] | sprite_B[k] << 8);
        byte qq = sprite_ai_state[k] < 2 ? (byte)0 : kFlailTrooperWeapon_Tab0[sprite_delay_aux2[k]];
        byte r12 = (byte)kFlailTrooperWeapon_Tab1[sprite_D[k]];
        byte r13 = (byte)kFlailTrooperWeapon_Tab2[sprite_D[k]];

        ushort r2 = (ushort)((r0 + 0x80) & 0x1ff);

        byte r14 = ChainBallMult(kSinusLookupTable[r0 & 0xff], qq);
        byte r4 = (byte)((r0 & 0x100) != 0 ? -r14 : r14);

        byte r15 = ChainBallMult(kSinusLookupTable[r2 & 0xff], qq);
        byte r6 = (byte)((r2 & 0x100) != 0 ? -r15 : r15);

        dungmap_var8 = (ushort)((dungmap_var8 & 0x00ff) | (byte)(r4 - 4 + r12) << 8);
        dungmap_var8 = (ushort)((dungmap_var8 & 0xff00) | (byte)(r6 - 4 + r13));

        Oam.SetOamPlain(oam, (byte)((dungmap_var8 >> 8) + (byte)dungmap_var7), (byte)((byte)dungmap_var8 + (dungmap_var7 >> 8)), 0x2a, 0x2d, 2);
        oam += 4;

        for (int i = 3; i >= 0; i--, oam += 4) {
            t = (byte)((kFlailTrooperWeapon_Tab4[i] * r14) >> 8);
            t = (r4 & 0x80) != 0 ? (byte)-t : t;
            byte x = (byte)(t + (byte)dungmap_var7 + r12);
            byte ty = (byte)((kFlailTrooperWeapon_Tab4[i] * r15) >> 8);
            ty = (r6 & 0x80) != 0 ? (byte)-ty : ty;
            byte y = (byte)(ty + (dungmap_var7 >> 8) + r13);
            Oam.SetOamPlain(oam, x, y, 0x3f, 0x2d, 0);
        }
        Sprite_CorrectOamEntries(k, 4, 0xff);
    }

    // C: sprite_main.c:1828
    public static void ArcheryGameGuy_ShowMsg(int k, int msg)  // 8582bf
    {
        dialogue_message_index = (ushort)msg;
        Sprite_ShowMessageMinimal();
        sprite_delay_main[k] = 0;
    }

    // C: sprite_main.c:1834
    private static readonly byte[] kArcheryGame_NumSpr = { 5, 4, 3, 2, 1, 0 };
    private static readonly sbyte[] kArcheryGame_X = { 0, 0, 0, 0, 48, 48, 48, 48, 8, 8, 16, 16, 24, 24, 32, 32, 40, 40, };
    private static readonly sbyte[] kArcheryGame_Y = { -8, 0, 8, 16, -8, 0, 8, 16, 0, 8, 0, 8, 0, 8, 0, 8, 0, 8 };
    private static readonly byte[] kArcheryGame_Char = { 0x2b, 0x3b, 0x3b, 0x2b, 0x2b, 0x3b, 0x3b, 0x2b, 0x63, 0x73, 0x63, 0x73, 0x63, 0x73, 0x63, 0x73, 0x63, 0x73 };
    private static readonly byte[] kArcheryGame_Flags = { 0x33, 0x33, 0xb3, 0xb3, 0x73, 0x73, 0xf3, 0xf3, 0x32, 0x32, 0x32, 0x32, 0x32, 0x32, 0x32, 0x32, 0x32, 0x32 };
    public static void ArcheryGame_Host_ProctorGame(int k)  // 8582d4
    {
        if (sprite_head_dir[k] == 0) {
            archery_game_arrows_left = 5;
            Sprite_InitializeSecondaryItemMinigame(2);
            sprite_delay_aux1[k] = 39;
            link_rupees_goal -= 20;
            sprite_head_dir[k]++;
        }
        Oam_AllocateFromRegionA(0x34);
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int i = sprite_delay_aux1[k] != 0 ? kArcheryGame_NumSpr[sprite_delay_aux1[k] >> 3] : archery_game_arrows_left;
        i = i * 2 + 7;
        do {
            Oam.SetOamPlain(oam, (byte)(info.x - 20 + kArcheryGame_X[i] + 1), (byte)(info.y - 48 + kArcheryGame_Y[i] + 1),
                         kArcheryGame_Char[i], kArcheryGame_Flags[i], 0);
            oam += 4;
        } while (--i >= 0);

        if ((archery_game_arrows_left | sprite_delay_aux4[k] |
            ancilla_type[0] | ancilla_type[1] | ancilla_type[2] | ancilla_type[3] | ancilla_type[4]) != 0)
            return;
        sprite_flags4[k] = 0xA;
        if (Sprite_CheckDamageToLink_same_layer(k) && Sprite_PressedA(k)) {
            ArcheryGameGuy_ShowMsg(k, 0x88);
            sprite_ai_state[k] = 3;
        }
    }

    // C: sprite_main.c:1870
    private static readonly sbyte[] kGoodArcheryTarget_X = { -8, -8, 0, 8, 16 };
    private static readonly sbyte[] kGoodArcheryTarget_Y = { -24, -16, -20, -20, -20 };
    private static readonly byte[] kGoodArcheryTarget_Draw_Char = { 0xb, 0x1b, 0xb6 };
    private static readonly sbyte[] kGoodArcheryTarget_Draw_Flags = { 0x38, 0x38, 0x34, 0x35, 0x35 };
    private static readonly byte[] kGoodArcheryTarget_Draw_Char3 = { 0x12, 0x32, 0x31, 3, 0x22, 0x33 };
    private static readonly byte[] kGoodArcheryTarget_Draw_Char4 = { 0x7c, 0x7c, 0x22, 2, 0x12, 0x33 };
    public static void ArcheryGame_DrawPrize(int k)  // 8584cf
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr() + 4;
        int b = sprite_B[k];
        for (int i = 4; i >= 0; i--, oam += 4) {
            byte charnum = (i == 4) ? kGoodArcheryTarget_Draw_Char4[b - 1] :
                            (i == 3) ? kGoodArcheryTarget_Draw_Char3[b - 1] : kGoodArcheryTarget_Draw_Char[i];
            bool mirrored = MirrorWorld.World;   // port: the number to be read in the mirrored world
            int x = mirrored ? 8 - kGoodArcheryTarget_X[i] : kGoodArcheryTarget_X[i], turn = mirrored ? 0x40 : 0;
            Oam.SetOamPlain(oam, (byte)(info.x + x), (byte)(info.y + kGoodArcheryTarget_Y[i]), charnum,
                         (byte)(kGoodArcheryTarget_Draw_Flags[i] & (charnum < 0x7c ? 0xff : 0xfe) ^ turn), 0);
        }
        Sprite_DrawDistress_custom(info.x, info.y, frame_counter);
    }

    // C: sprite_main.c:2169
    private static readonly DrawMultipleData[] kMasterSword_LightBall_Dmd = {
        new(-6, 4, 0x0082, 2),
        new(-6, 4, 0x4082, 2),
        new(-6, 4, 0xc082, 2),
        new(-6, 4, 0x8082, 2),
        new(-6, 4, 0x00a0, 2),
        new(-6, 4, 0x40a0, 2),
        new(-6, 4, 0xc0a0, 2),
        new(-6, 4, 0x80a0, 2),
        new(-6, 4, 0x0080, 2),
        new(-6, 4, 0x4080, 2),
        new(-6, 4, 0xc080, 2),
        new(-6, 4, 0x8080, 2),
    };
    public static void SpriteDraw_LightFountain(int k)  // 858a94
    {
        Oam_AllocateFromRegionC(4);
        Sprite_DrawMultiple(k, kMasterSword_LightBall_Dmd, sprite_graphics[k] * 4 + sprite_D[k], 1);
    }

    // C: sprite_main.c:2188
    public static void MasterSword_SpawnLightWell(int k)  // 858ab6
    {
        int j = Sprite_SpawnDynamically(k, 0x62, out SpriteSpawnInfo info);
        Sprite_SetSpawnedCoordinates(j, ref info);
        sprite_subtype2[j] = 4;
        sprite_oam_flags[j] = 5;
        sprite_flags2[j] = 0;
    }

    // C: sprite_main.c:2197
    public static void MasterSword_SpawnLightFountain(int k)  // 858ad0
    {
        int j = Sprite_SpawnDynamically(k, 0x62, out SpriteSpawnInfo info);
        Sprite_SetSpawnedCoordinates(j, ref info);
        sprite_subtype2[j] = 1;
        sprite_oam_flags[j] = 5;
        sprite_flags2[j] = 0;
    }

    // C: sprite_main.c:2218
    public static void MasterSword_SpawnReplacementLightBeam(int k)  // 858b20
    {
        int j;
        if ((j = Sprite_SpawnDynamically(k, 0x62, out SpriteSpawnInfo info)) < 0)
            return;
        Sprite_SetX(j, info.r0_x);
        Sprite_SetY(j, info.r2_y);
        sprite_subtype2[j] = 2;
        sprite_B[j] = 3;
        sprite_graphics[j] = sprite_graphics[k];
        sprite_oam_flags[j] = sprite_oam_flags[k];
        sprite_flags2[j] = 0;
    }

    // C: sprite_main.c:2232
    private static readonly sbyte[] kMasterSword_LightBeam_Xv0 = { 0, -48 };
    private static readonly sbyte[] kMasterSword_LightBeam_Xv1 = { 0, 48 };
    private static readonly sbyte[] kMasterSword_LightBeam_Xv2 = { -96, -48 };
    private static readonly sbyte[] kMasterSword_LightBeam_Xv3 = { 96, 48 };
    private static readonly sbyte[] kMasterSword_LightBeam_Yv0 = { -96, -48 };
    private static readonly sbyte[] kMasterSword_LightBeam_Yv1 = { 96, 48 };
    private static readonly sbyte[] kMasterSword_LightBeam_Yv2 = { 0, 48 };
    private static readonly sbyte[] kMasterSword_LightBeam_Yv3 = { 0, -48 };
    private static readonly byte[] kMasterSword_LightBeam_Gfx0 = { 1, 0 };
    private static readonly byte[] kMasterSword_LightBeam_Gfx2 = { 3, 2 };
    private static readonly byte[] kMasterSword_LightBeam_Flags0 = { 5, 0x45 };
    private static readonly byte[] kMasterSword_LightBeam_Flags2 = { 5, 5 };
    public static void MasterSword_SpawnLightBeam(int k, byte ain, byte yin)  // 858b62
    {
        SpriteSpawnInfo info;
        int j;
        if ((j = Sprite_SpawnDynamically(k, 0x62, out info)) < 0)
            return;
        Sprite_SetX(j, (ushort)(info.r0_x - 4));
        Sprite_SetY(j, (ushort)(info.r2_y + 4));
        sprite_subtype2[j] = 2;
        sprite_A[j] = 2;
        sprite_flags2[j] = 0;
        sprite_x_vel[j] = (byte)kMasterSword_LightBeam_Xv0[ain];
        sprite_y_vel[j] = (byte)kMasterSword_LightBeam_Yv0[ain];
        sprite_graphics[j] = kMasterSword_LightBeam_Gfx0[ain];
        sprite_oam_flags[j] = kMasterSword_LightBeam_Flags0[ain];
        sprite_B[j] = yin;

        if ((j = Sprite_SpawnDynamically(k, 0x62, out info)) < 0)
            return;
        Sprite_SetX(j, (ushort)(info.r0_x - 4));
        Sprite_SetY(j, (ushort)(info.r2_y + 4));
        sprite_subtype2[j] = 2;
        sprite_A[j] = 2;
        sprite_flags2[j] = 0;
        sprite_x_vel[j] = (byte)kMasterSword_LightBeam_Xv1[ain];
        sprite_y_vel[j] = (byte)kMasterSword_LightBeam_Yv1[ain];
        sprite_graphics[j] = kMasterSword_LightBeam_Gfx0[ain];
        sprite_oam_flags[j] = kMasterSword_LightBeam_Flags0[ain];
        sprite_B[j] = yin;

        if ((j = Sprite_SpawnDynamically(k, 0x62, out info)) < 0)
            return;
        Sprite_SetX(j, (ushort)(info.r0_x - 4));
        Sprite_SetY(j, (ushort)(info.r2_y + 4));
        sprite_subtype2[j] = 2;
        sprite_A[j] = 2;
        sprite_flags2[j] = 0;
        sprite_x_vel[j] = (byte)kMasterSword_LightBeam_Xv2[ain];
        sprite_y_vel[j] = (byte)kMasterSword_LightBeam_Yv2[ain];
        sprite_graphics[j] = kMasterSword_LightBeam_Gfx2[ain];
        sprite_oam_flags[j] = kMasterSword_LightBeam_Flags2[ain];
        sprite_B[j] = yin;

        if ((j = Sprite_SpawnDynamically(k, 0x62, out info)) < 0)
            return;
        Sprite_SetX(j, (ushort)(info.r0_x - 4));
        Sprite_SetY(j, (ushort)(info.r2_y + 4));
        sprite_subtype2[j] = 2;
        sprite_A[j] = 2;
        sprite_flags2[j] = 0;
        sprite_x_vel[j] = (byte)kMasterSword_LightBeam_Xv3[ain];
        sprite_y_vel[j] = (byte)kMasterSword_LightBeam_Yv3[ain];
        sprite_graphics[j] = kMasterSword_LightBeam_Gfx2[ain];
        sprite_oam_flags[j] = kMasterSword_LightBeam_Flags2[ain];
        sprite_B[j] = yin;
    }

    // C: sprite_main.c:2301
    private static readonly sbyte[] kMasterSword_Pendant_Xv = { -4, 4, 0, 0 };
    private static readonly sbyte[] kMasterSword_Pendant_Yv = { -2, -2, -4, -4 };
    public static void MasterSword_SpawnPendantProp(int k, byte ain)  // 858cd3
    {
        int j;
        if ((j = Sprite_SpawnDynamically(k, 0x62, out SpriteSpawnInfo info)) < 0)
            return;
        sprite_oam_flags[j] = ain;
        Sprite_SetX(j, link_x_coord);
        Sprite_SetY(j, (ushort)(link_y_coord + 8));
        sprite_graphics[j] = 4;
        sprite_subtype2[j] = 3;
        sprite_flags2[j] = 64;
        sprite_delay_main[j] = 228;
        int i = ain >> 1 & 3;
        sprite_x_vel[j] = (byte)kMasterSword_Pendant_Xv[i];
        sprite_y_vel[j] = (byte)kMasterSword_Pendant_Yv[i];
    }

    // C: sprite_main.c:12323
    public static void Fireball_SpawnTrailGarnish(int k)  // 89b020
    {
        if (((k ^ frame_counter) & 3) != 0)
            return;
        int j = GarnishAlloc();
        if (j < 0 && ParallelWorlds.On)
            return;   // (09b033: no trail)
        garnish_type[j] = 8;
        garnish_active = 8;
        garnish_countdown[j] = 11;
        garnish_x_lo[j] = (byte)cur_sprite_x;
        garnish_x_hi[j] = (byte)(cur_sprite_x >> 8);
        garnish_y_lo[j] = (byte)(cur_sprite_y + 16);
        garnish_y_hi[j] = (byte)((cur_sprite_y + 16) >> 8);
        garnish_sprite[j] = (byte)k;
    }

    // C: sprite_main.c:3251
    public static void WalkingZora_AdjustShadow(int k)  // 859edb
    {
        sprite_anim_clock[k] = (byte)((sprite_z[k] == 0 && sprite_tiletype == 9) ? 1 : 0);
    }

    // C: sprite_main.c:3255
    private static readonly byte[] kWalkingZora_Draw_Char = { 0xce, 0xce, 0xa4, 0xee };
    private static readonly byte[] kWalkingZora_Draw_Flags = { 0x40, 0, 0, 0 };
    private static readonly byte[] kWalkingZora_Draw_Char2 = { 0xcc, 0xec, 0xcc, 0xec, 0xe8, 0xe8, 0xca, 0xca };
    private static readonly byte[] kWalkingZora_Draw_Flags2 = { 0x40, 0x40, 0, 0, 0, 0x40, 0, 0x40 };
    public static void WalkingZora_Draw(int k)  // 859f08
    {
        PrepOamCoordsRet info = new();
        WalkingZora_DrawWaterRipples(k);
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int g = sprite_graphics[k];
        if (g == 0 || g == 2)
            info.y--;

        int i = sprite_head_dir[k];
        Oam.SetOamHelper0(oam + 0, info.x, (ushort)(info.y - 6), kWalkingZora_Draw_Char[i], (byte)(info.flags | kWalkingZora_Draw_Flags[i]), 2);
        Oam.SetOamHelper0(oam + 4, info.x, (ushort)(info.y + 2), kWalkingZora_Draw_Char2[g], (byte)(info.flags | kWalkingZora_Draw_Flags2[g]), 2);

        if (sprite_anim_clock[k] == 0)
            SpriteDraw_Shadow(k, ref info);
    }

    // C: sprite_main.c:3278
    public static void WalkingZora_DrawWaterRipples(int k)  // 859fe0
    {
        if (sprite_anim_clock[k] != 0)
            SpriteDraw_WaterRipple_WithOamAdjust(k);
    }

    // C: sprite_main.c:3283
    public static void SpriteDraw_WaterRipple_WithOamAdjust(int k)  // 859fe5
    {
        SpriteDraw_WaterRipple(k);
        oam_cur_ptr += 8;
        oam_ext_cur_ptr += 2;
    }

    // C: sprite_main.c:3557
    private static readonly byte[] kLanmola_SprOffs = { 76, 60, 44, 28 };
    private static readonly byte[] kLanmola_Draw_Char1 = { 0xc4, 0xe2, 0xc2, 0xe0, 0xc0, 0xe0, 0xc2, 0xe2, 0xc4, 0xe2, 0xc2, 0xe0, 0xc0, 0xe0, 0xc2, 0xe2 };
    private static readonly byte[] kLanmola_Draw_Char0 = { 0xcc, 0xe4, 0xca, 0xe6, 0xc8, 0xe6, 0xca, 0xe4, 0xcc, 0xe4, 0xca, 0xe6, 0xc8, 0xe6, 0xca, 0xe4 };
    private static readonly byte[] kLanmola_Draw_Flags = { 0xc0, 0xc0, 0xc0, 0xc0, 0x80, 0x80, 0x80, 0x80, 0, 0, 0, 0, 0x40, 0x40, 0x40, 0x40 };
    private static readonly byte[] kLanmola_Draw_Idx2 = { 4, 5, 4, 5, 4, 5, 4, 5, 4, 3, 2, 2, 1, 1, 0, 0 };
    private static readonly byte[] kLanmola_Draw_Char2 = { 0xee, 0xee, 0xec, 0xec, 0xce, 0xce };
    private static readonly byte[] kLanmola_Draw_Flags2 = { 0, 0x40, 0, 0x40, 0, 0x40 };
    private static readonly sbyte[] kLanmola_Draw_X4 = { -8, 8, -10, 10, -16, 16, -24, 32 };
    private static readonly sbyte[] kLanmola_Draw_Y4 = { 0, 0, -1, -1, -1, -1, 3, 3 };
    private static readonly byte[] kLanmola_Draw_Char4 = { 0xe8, 0xe8, 0xe8, 0xe8, 0xea, 0xea, 0xea, 0xea };
    private static readonly byte[] kLanmola_Draw_Flags4 = { 0, 0x40, 0, 0x40, 0, 0x40, 0, 0x40 };
    private static readonly byte[] kLanmola_Draw_Big4 = { 2, 2, 2, 2, 2, 2, 0, 0 };
    public static void Lanmola_Draw(int k)  // 85a64a
    {
        int spr_offs = kLanmola_SprOffs[k];
        oam_cur_ptr = (ushort)(0x800 + spr_offs * 4);
        oam_ext_cur_ptr = (ushort)(0xA20 + spr_offs);
        sprite_graphics[k] = Sprite_ConvertVelocityToAngle(sprite_x_vel[k], (byte)(sprite_y_vel[k] - sprite_z_vel[k]));
        byte r2 = sprite_subtype2[k], r5 = r2;
        int j = k * 64 + r2;
        moldorm_x_lo[j] = sprite_x_lo[k];
        moldorm_y_lo[j] = sprite_y_lo[k];
        beamos_x_hi[j] = sprite_z[k];
        beamos_y_hi[j] = sprite_graphics[k];
        if (sprite_state[k] == 9 && (submodule_index | flag_unk1) == 0)
            sprite_subtype2[k] = (byte)(sprite_subtype2[k] + 1 & 63);
        byte r3 = (byte)(sprite_oam_flags[k] | sprite_obj_prio[k]);
        byte n = garnish_y_lo[k];
        if (sign8(n))
            return;
        j = sign8(sprite_y_vel[k]) ? 1 : 0;
        int oam_step = (j != 0 ? -4 : 4);
        int oam = Oam.GetOamCurPtr() + (j != 0 ? 7 * 4 : 0);
        byte i = n;
        do {
            int jj = r2 + k * 64;
            r2 = (byte)(r2 - 8 & 63);
            g_ram[oam + 0] = (byte)(moldorm_x_lo[jj] - BG2HOFS_copy2);
            if (!sign8(beamos_x_hi[jj]))
                g_ram[oam + 1] = (byte)(moldorm_y_lo[jj] - beamos_x_hi[jj] - BG2VOFS_copy2);
            jj = beamos_y_hi[jj];
            if (n != 7 || i != 0) {
                g_ram[oam + 2] = (n == i) ? kLanmola_Draw_Char1[jj] : (byte)0xc6;
            } else {
                g_ram[oam + 2] = kLanmola_Draw_Char0[jj];
            }
            g_ram[oam + 3] = (byte)(kLanmola_Draw_Flags[jj] | r3);
            g_ram[0xA20 + ((oam - 0x800) >> 2)] = 2;
            oam += oam_step;
        } while (!sign8(--i));
        oam = Oam.GetOamCurPtr() + 8 * 4;
        i = n;
        do {
            int jj = r5 + k * 64;
            r5 = (byte)(r5 - 8 & 63);
            g_ram[oam + 0] = (byte)(moldorm_x_lo[jj] - BG2HOFS_copy2);
            if (!sign8(beamos_x_hi[jj]))
                g_ram[oam + 1] = (byte)(moldorm_y_lo[jj] + 10 - BG2VOFS_copy2);
            g_ram[oam + 2] = 0x6c;
            g_ram[oam + 3] = 0x34;
            g_ram[0xA20 + ((oam - 0x800) >> 2)] = 2;
            oam += 4;
        } while (!sign8(--i));

        if (sprite_ai_state[k] == 1) {
            Oam_AllocateFromRegionB(4);
            int oam2 = Oam.GetOamCurPtr();
            j = kLanmola_Draw_Idx2[sprite_delay_main[k] >> 3];
            Oam.SetOamPlain(oam2, (byte)(sprite_x_lo[k] - BG2HOFS_copy2), (byte)(sprite_y_lo[k] - BG2VOFS_copy2),
                         kLanmola_Draw_Char2[j], (byte)(kLanmola_Draw_Flags2[j] | 0x31), 2);
        } else if (sprite_ai_state[k] != 5 && sprite_delay_aux1[k] != 0) {
            if ((((sprite_y_vel[k] >> 6) ^ sprite_ai_state[k]) & 2) != 0)
                Oam_AllocateFromRegionB(8);
            else
                Oam_AllocateFromRegionC(8);
            int oam2 = Oam.GetOamCurPtr();
            byte r6 = (byte)((((sprite_delay_aux1[k] >> 2) & 3) ^ 3) * 2);
            byte x = (byte)(sprite_D[k] - BG2HOFS_copy2);
            byte y = (byte)(sprite_wallcoll[k] - BG2VOFS_copy2);
            for (int i2 = 1; i2 >= 0; i2--, oam2 += 4) {
                int j2 = i2 + r6;
                Oam.SetOamPlain(oam2, (byte)(x + kLanmola_Draw_X4[j2]), (byte)(y + kLanmola_Draw_Y4[j2]), kLanmola_Draw_Char4[j2], (byte)(kLanmola_Draw_Flags4[j2] | 0x31), kLanmola_Draw_Big4[j2]);
            }
        }
    }

    // C: sprite_main.c:4720
    public static void Guard_SetGlanceTo12(int k)  // 85c32b
    {
        sprite_delay_aux1[k] = 12;
    }

    // C: sprite_main.c:5345
    public static void PullSwitch_HandleUpPulling(int k)  // 85d743
    {
        if (!Sprite_CheckDamageToLink_same_layer(k))
            return;
        link_actual_vel_y = 0;
        link_actual_vel_x = 0;
        Player.Sprite_RepelDash();
        bitmask_of_dragstate = 0;
        byte y = (byte)(link_y_coord - sprite_y_lo[k]);
        if (!sign8((byte)(y - 2))) {
            link_y_coord = (ushort)(Sprite_GetY(k) + 9);
        } else if (sign8((byte)(y - 244))) {
            byte_7E0379++;
            if ((joypad1L_last & 0x80) != 0 && (joypad1H_last & 3) == 0 && sprite_graphics[k] == 0) {
                sprite_graphics[k] = 1;
                sprite_delay_main[k] = 8;
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x22);
            }
            link_y_coord = (ushort)(Sprite_GetY(k) - 21);
        } else {
            if (sign8((byte)(link_x_coord - sprite_x_lo[k])))
                link_x_coord = (ushort)(Sprite_GetX(k) - 16);
            else
                link_x_coord = (ushort)(Sprite_GetX(k) + 14);
        }
    }

    // C: sprite_main.c:5371
    public static void BadPullDownSwitch_Draw(int k)  // 85d7f9
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        Oam_AllocateDeferToPlayer(k);
        int oam = Oam.GetOamCurPtr();
        byte yoff = kBadPullSwitch_Tab5[kBadPullSwitch_Tab4[sprite_graphics[k]]];
        for (int i = 4; i >= 0; i--, oam += 4) {
            Oam.SetOamPlain(oam, (byte)(info.x + kBadPullDownSwitch_X[i]), (byte)(info.y + kBadPullDownSwitch_Y[i] - (i == 2 ? yoff : 0)),
                         kBadPullDownSwitch_Char[i], (byte)(kBadPullDownSwitch_Flags[i] | 0x21), kBadPullDownSwitch_Big[i]);
        }
        Sprite_CorrectOamEntries(k, 4, 0xff);
    }

    // C: sprite_main.c:5385
    private static readonly byte[] kBadPullUpSwitch_Tab2 = { 0xa2, 0xa4 };
    public static void BadPullUpSwitch_Draw(int k)  // 85d858
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        Oam_AllocateDeferToPlayer(k);
        int oam = Oam.GetOamCurPtr();
        byte yoff = kBadPullSwitch_Tab5[kBadPullSwitch_Tab4[sprite_graphics[k]]];
        for (int i = 1; i >= 0; i--, oam += 4) {
            Oam.SetOamHelper0(oam, info.x, (ushort)(info.y - ((i == 0) ? yoff : 0)), kBadPullUpSwitch_Tab2[i], info.flags, 2);
        }
    }

    // C: sprite_main.c:5427
    private static readonly byte[] kGoodPullSwitch_Tab2 = { 1, 1, 2, 3, 2, 3, 4, 5, 6, 7, 6, 7, 7, 7 };
    public static void GoodPullSwitch_Draw(int k)  // 85d953
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        Oam_AllocateDeferToPlayer(k);
        int oam = Oam.GetOamCurPtr();
        byte t = kGoodPullSwitch_Tab2[sprite_graphics[k]];
        g_ram[oam + 0] = g_ram[oam + 4 + 0] = (byte)info.x;
        g_ram[oam + 1] = (byte)(info.y - 1);
        g_ram[oam + 4 + 1] = (byte)(info.y - 1 + t);
        g_ram[oam + 2] = 0xee;
        g_ram[oam + 4 + 2] = 0xce;
        g_ram[oam + 3] = g_ram[oam + 4 + 3] = info.flags;
        Sprite_CorrectOamEntries(k, 1, 2);
    }

    // C: sprite_main.c:5444
    public static void PullSwitch_HandleDownPulling(int k)  // 85d999
    {
        if (!Sprite_CheckDamageToLink_same_layer(k))
            return;
        link_actual_vel_y = 0;
        link_actual_vel_x = 0;
        Player.Sprite_RepelDash();
        bitmask_of_dragstate = 0;
        byte y = (byte)(link_y_coord - sprite_y_lo[k]);
        if (!sign8((byte)(y - 2))) {
            byte_7E0379++;
            if ((joypad1L_last & 0x80) != 0 && (joypad1H_last & 3) == 0) {
                link_unk_master_sword++;
                if ((joypad1H_last & 4) != 0 && sprite_graphics[k] == 0) {
                    sprite_graphics[k] = 1;
                    sprite_delay_main[k] = 12;
                    Misc.SpriteSfx_QueueSfx2WithPan(k, 0x22);
                }
            }
            link_y_coord = (ushort)(Sprite_GetY(k) + 9);
        } else if (sign8((byte)(y - 244))) {
            link_y_coord = (ushort)(Sprite_GetY(k) - 21);
        } else {
            if (sign8((byte)(link_x_coord - sprite_x_lo[k])))
                link_x_coord = (ushort)(Sprite_GetX(k) - 16);
            else
                link_x_coord = (ushort)(Sprite_GetX(k) + 14);
        }
    }

    // C: sprite_main.c:6730
    public static void MagicShopAssistant_SpawnPowder(int k)  // 85f539
    {
        if ((flag_overworld_area_did_change == 0 && !GameHost.World.PowderAnyTime) || (ParallelWorlds.Of123 ? (sbyte)(link_item_mushroom - 1) >= 0 : GearStory.Mushroom == 2))   // port: PowderAnyTime
            return;
        if ((Get_save_dung_info(0x109) & 0x80) != 0) {
            int j = Sprite_SpawnDynamically(k, 0xe9, out SpriteSpawnInfo info);
            sprite_subtype2[j] = 1;
            Sprite_SetX(j, (ushort)(info.r0_x - 16));
            Sprite_SetY(j, info.r2_y);
            sprite_flags4[j] = 3;
            sprite_defl_bits[j] |= 0x20;
        }
    }

    // C: sprite_main.c:6744
    public static void MagicShopAssistant_SpawnGreenCauldron(int k)  // 85f58e
    {
        int j = Sprite_SpawnDynamically(k, 0xe9, out SpriteSpawnInfo info);
        sprite_subtype2[j] = 2;
        Sprite_SetX(j, (ushort)(info.r0_x - 40));
        Sprite_SetY(j, (ushort)(info.r2_y - 72));
        sprite_flags4[j] = 3;
        sprite_defl_bits[j] |= 0x20;
    }

    // C: sprite_main.c:6754
    public static void MagicShopAssistant_SpawnBlueCauldron(int k)  // 85f5bf
    {
        int j = Sprite_SpawnDynamically(k, 0xe9, out SpriteSpawnInfo info);
        sprite_subtype2[j] = 3;
        Sprite_SetX(j, (ushort)(info.r0_x + 8));
        Sprite_SetY(j, (ushort)(info.r2_y - 72));
        sprite_flags4[j] = 3;
        sprite_defl_bits[j] |= 0x20;
    }

    // C: sprite_main.c:6764
    public static void MagicShopAssistant_SpawnRedCauldron(int k)  // 85f5f0
    {
        int j = Sprite_SpawnDynamically(k, 0xe9, out SpriteSpawnInfo info);
        sprite_subtype2[j] = 4;
        Sprite_SetX(j, (ushort)(info.r0_x - 88));
        Sprite_SetY(j, (ushort)(info.r2_y - 72));
        sprite_flags4[j] = 3;
        sprite_defl_bits[j] |= 0x20;
    }

    // Access bridges for SpritePrep (functions defined private in other parts)
    internal static void Arrghus_HandlePuffs_ext(int k) => Arrghus_HandlePuffs(k);
    internal static void HelmasaurKing_Initialize_ext(int k) => HelmasaurKing_Initialize(k);

    // C: sprite_main.c:10752
    public static void SpritePrep_Hobo_SpawnSmoke(int k)  // 86be9d
    {
        int j = Sprite_SpawnDynamically(k, 0x2b, out SpriteSpawnInfo info);
        if (j >= 0) {
            Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_subtype2[j] = 0;
            sprite_ignore_projectile[j] = 0;
        }
    }

    // C: sprite_main.c:10805
    public static void SpritePrep_Hobo_SpawnFire(int k)  // 86bf4b
    {
        int j = Sprite_SpawnDynamically(k, 0x2b, out SpriteSpawnInfo info);
        if (j >= 0) {
            Sprite_SetX(j, 0x194);
            Sprite_SetY(j, 0x03f);
            sprite_subtype2[j] = 2;
            sprite_ignore_projectile[j] = 2;
            sprite_flags2[j] = 0;
            sprite_oam_flags[j] = (byte)(sprite_oam_flags[j] & ~0xE | 2);
        }
    }

    // C: sprite_main.c:9781
    private static void DarkWorldHintNPC_Idle(int k)  // 86ada7
    {
        if ((Sprite_ShowSolicitedMessage(k, 0xfe) & 0x100) != 0)
            sprite_ai_state[k] = 1;
    }

    // C: sprite_main.c:9786
    private static void DarkWorldHintNPC_RestoreHealth(int k)  // 86adb5
    {
        link_hearts_filler = 0xa0;
        sprite_ai_state[k] = 0;
    }

    // C: sprite_main.c:9791
    private static bool DarkWorldHintNPC_HandlePayment()  // 86aeab
    {
        if (link_rupees_goal < 20)
            return false;
        link_rupees_goal -= 20;
        return true;
    }

    // C: sprite_main.c:9798
    private static readonly DrawMultipleData[] kStoryTeller_Dmd = {
        new(0, 0, 0x0a4a, 2),
        new(0, 0, 0x4a6e, 2),
        new(0, 0, 0x0a24, 2),
        new(0, 0, 0x4a24, 2),
        new(0, 0, 0x0804, 2),
        new(0, 0, 0x4804, 2),
        new(0, 0, 0x0a6a, 2),
        new(0, 0, 0x0a6c, 2),
        new(0, 0, 0x0a0e, 2),
        new(0, 0, 0x0a2e, 2),
    };
    private static void StoryTeller_1_Draw(int k)  // 86af1a
    {
        PrepOamCoordsRet info = new();
        Sprite_DrawMultiplePlayerDeferred(k, kStoryTeller_Dmd, 1, ref info, sprite_subtype2[k] * 2 + sprite_graphics[k]);
        SpriteDraw_Shadow(k, ref info);
    }

    // C: sprite_main.c:9828
    private static void FluteKid_Human(int k)  // 86af51
    {
        if (sprite_ai_state[k] != 3)
            sprite_C[k] = FluteBoy_Draw_ret(k); // C: FluteBoy_Draw(k) returns uint8
        if (Sprite_ReturnIfInactive(k))
            return;
        if (sprite_C[k] == 0 && sprite_B[k] == 0) {
            sound_effect_ambient = 11;
            sprite_B[k] = 11;
        }
        sprite_graphics[k] = (byte)(frame_counter >> 5 & 1);
        switch (sprite_ai_state[k]) {
        case 0:  // wait
            if (GearStory.Flute >= 2 || FluteBoy_CheckIfPlayerClose(k)) {
                sprite_ai_state[k] = 1;
                sprite_D[k]++;
                byte_7E0FDD++;
                sprite_delay_main[k] = 176;
                flag_is_link_immobilized = 1;
            }
            if (sprite_delay_main[k] == 0) {
                sprite_delay_main[k] = 25;
                FluteKid_SpawnQuaver(k);
            }
            break;
        case 1:  // prep phase out
            flag_is_link_immobilized = 1;
            if (sprite_delay_main[k] == 0) {
                TS_copy = 2;
                CGADSUB_copy = 48;
                palette_filter_countdown = (ushort)(palette_filter_countdown & 0xff00);
                darkening_or_lightening_screen = (ushort)(darkening_or_lightening_screen & 0xff00);
                LoadGfx.Palette_AssertTranslucencySwap();
                sprite_ai_state[k] = 2;
                sound_effect_ambient = 128;
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x33);
            }
            break;
        case 2:  // phase out
            if ((frame_counter & 15) == 0) {
                LoadGfx.PaletteFilter_SP5F();
                if ((byte)palette_filter_countdown == 0)
                    sprite_ai_state[k] = 3;
            }
            break;
        case 3:  // phased out
            LoadGfx.PaletteFilter_RestoreSP5F();
            LoadGfx.Palette_RevertTranslucencySwap();
            sprite_state[k] = 0;
            flag_is_link_immobilized = 0;
            break;
        }
    }

    // C: sprite_main.c:9881
    private static readonly sbyte[] kFluteAardvark_Gfx = {
        1, 1, 1, 1, 2, 1, 2, 1, 2, 1, 2, 3, 2, 3, 2, 3, 2, 3, 2, -1,
    };
    private static readonly sbyte[] kFluteAardvark_Delay_C = {
        -1, -1, -1, 16, 2, 12, 6, 8, 10, 4, 14, 2, 10, 6, 6, 10, 2, 14,  2,
    };

    private static sbyte[] kFluteAardvark_Delay => VersionTables.SBytes("kFluteAardvark_Delay", kFluteAardvark_Delay_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static void Sprite_FluteKid_Stumpy(int k)  // 86b040
    {
        FluteAardvark_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        switch (sprite_ai_state[k]) {
        case 0:  //
            switch (GearStory.Flute & 3) {
            case 0:  // supplicate
                if ((Sprite_ShowSolicitedMessage(k, 0xe5) & 0x100) != 0)
                    sprite_ai_state[k] = 1;
                break;
            case 1:  // give me flute
                Sprite_ShowSolicitedMessage(k, 0xe8);
                break;
            case 2:  // thanks
                sprite_graphics[k] = 1;
                if ((Sprite_ShowSolicitedMessage(k, 0xe9) & 0x100) != 0)
                    sprite_ai_state[k] = 3;
                break;
            case 3:  // already did
                sprite_graphics[k] = 3;
                break;
            }
            break;
        case 1:  //
            if (choice_in_multiselect_box == 0) {
                Sprite_ShowMessageUnconditional(0xe6);
                sprite_ai_state[k] = 2;
            } else {
                Sprite_ShowMessageUnconditional(0xe7);
                sprite_ai_state[k] = 0;
            }
            break;
        case 2:  // grant shovel
            item_receipt_method = 0;
            Player.Link_ReceiveItem(0x13, 0);
            sprite_ai_state[k] = 0;
            break;
        case 3:  // wait for music
            if (hud_cur_item == 13 /* kHudItem_Flute */ && (joypad1H_last & 0x40) != 0) {
                sprite_ai_state[k] = 4;
                music_control = 0xf2;
                sound_effect_1 = 0;
                sound_effect_ambient = 23;
                flag_is_link_immobilized++;
            }
            break;
        case 4:  //
            if (sprite_delay_main[k] == 0) {
                if (sprite_A[k] >= 3)
                    Misc.SpriteSfx_QueueSfx2WithPan(k, 0x33);
                int j = sprite_A[k]++;
                if (kFluteAardvark_Gfx[j] >= 0) {
                    sprite_graphics[k] = (byte)kFluteAardvark_Gfx[j];
                    sprite_delay_main[k] = (byte)kFluteAardvark_Delay[j];
                } else {
                    music_control = 0xf3;
                    sprite_ai_state[k] = 5;
                    flag_is_link_immobilized = 0;
                }
            }
            break;
        case 5:  // done
            sprite_graphics[k] = 3;
            if (GameHost.Story.GameWritesEvent(GameHost.kEvFluteKidDone))   // port: story event (mods)
                sram_progress_indicator_3 |= 8;
            break;
        }
    }

    // C: sprite_main.c:9956
    private static void Sprite_FluteKid_Quaver(int k)  // 86b173
    {
        SpriteDraw_SingleSmall(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        Sprite_MoveXY(k);
        Sprite_MoveZ(k);
        if (sprite_delay_main[k] == 0)
            sprite_state[k] = 0;
        if ((frame_counter & 1) == 0)
            sprite_x_vel[k] += (byte)((((frame_counter >> 5) ^ cur_object_index) & 1) != 0 ? -1 : 1);
    }

    // C: sprite_main.c:9968
    private static void FluteKid_SpawnQuaver(int k)  // 86b1a5
    {
        int j = Sprite_SpawnDynamically(k, 0x2e, out SpriteSpawnInfo info);
        if (j >= 0) {
            Sprite_SetX(j, (ushort)(info.r0_x + 4));
            Sprite_SetY(j, (ushort)(info.r2_y - 4));
            sprite_head_dir[j] = 1;
            sprite_z_vel[j] = 8;
            sprite_delay_main[j] = 96;
            sprite_ignore_projectile[j] = 96;
        }
    }

    // C: sprite_main.c:9990
    private static readonly sbyte[] kReturningSmithy_Delay = { 104, 12, 0 };
    private static readonly sbyte[] kReturningSmithy_Dir = { 0, 2, -1 };
    private static readonly sbyte[] kReturningSmithy_Xvel = { 0, 0, -13, 13 };
    private static readonly sbyte[] kReturningSmithy_Yvel = { -13, 13, 0, 0 };
    private static void Smithy_Homecoming(int k)  // 86b1fd
    {
        ReturningSmithy_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        switch (sprite_ai_state[k]) {
        case 0: { // ApproachTheBench
            Sprite_MoveXY(k);
            sprite_graphics[k] = (byte)(frame_counter >> 3 & 1);
            if (sprite_delay_main[k] != 0)
                return;
            int j = sprite_A[k]++;
            sprite_delay_main[k] = (byte)kReturningSmithy_Delay[j];
            if ((j = kReturningSmithy_Dir[j]) >= 0) {
                sprite_D[k] = (byte)j;
                sprite_x_vel[k] = (byte)kReturningSmithy_Xvel[j];
                sprite_y_vel[k] = (byte)kReturningSmithy_Yvel[j];
            } else {
                sprite_ai_state[k] = 1;
            }
            break;
        }
        case 1: // Thankful
            Sprite_BehaveAsBarrier(k);
            Sprite_ShowSolicitedMessage(k, 0xe3);
            flag_is_link_immobilized = 0;
            sprite_D[k] = 1;
            if (GameHost.Story.GameWritesEvent(GameHost.kEvSmithyPartnerHome))   // port: story event (mods)
                sram_progress_indicator_3 |= 32;
            break;
        }
    }

    // C: sprite_main.c:10025
    private static void Smithy_Frog(int k)  // 86b274
    {
        SmithyFrog_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        Sprite_BehaveAsBarrier(k);
        sprite_z_vel[k] -= 2;
        Sprite_MoveZ(k);
        if (sign8(sprite_z[k])) {
            sprite_z[k] = 0;
            sprite_z_vel[k] = 16;
        }
        if (sprite_ai_state[k] == 0) {
            sprite_D[k] = 1;
            if (((GameHost.World.Inverted ? Sprite_ShowMessageOnContact(k, 0xe1) : Sprite_ShowSolicitedMessage(k, 0xe1)) & 0x100) != 0)   // port: inverted, on contact
                sprite_ai_state[k] = 1;
        } else {
            follower_indicator = 7;
            LoadGfx.LoadFollowerGraphics();
            Tagalong.Sprite_BecomeFollower(k);  // zelda bug: doesn't save X
            sprite_state[k] = 0;
        }
    }

    // C: sprite_main.c:10076
    private static readonly byte[] kSmithy_Gfx = { 0, 1, 2, 3, 3, 2, 1, 0 };
    private static readonly byte[] kSmithy_B = { 24, 4, 1, 16, 16, 5, 10, 16 };
    // port: Game.Rules.World.SmithsGive: ten rupees, and what they made is Link's (gives), or it is already
    private static void Smithy_GivesAtOnce(int k, bool gives)
    {
        if (gives && link_rupees_goal < 10)
        {
            Sprite_ShowMessageUnconditional(0x17c);
            sound_effect_1 = 0x3c;
        }
        else
        {
            if (gives)
            {
                item_receipt_method = 0;
                Player.Link_ReceiveItem((byte)(ParallelWorlds.On ? 1 : 2), 0);   // (06:B554)
                link_rupees_goal -= 10;
            }
            Sprite_ShowMessageUnconditional(0xdb);
        }
        sprite_ai_state[k] = 0;
    }

    private static void Smithy_Main(int k)  // 86b34e
    {
        Smithy_Draw(k);
        sprite_z_vel[k] -= 2;
        Sprite_MoveZ(k);
        if (sign8(sprite_z[k])) {
            sprite_z[k] = 0;
            sprite_z_vel[k] = 0;
        }
        if (Sprite_ReturnIfInactive(k))
            return;

        int j = sprite_ai_state[sprite_E[k]];
        int i = sprite_ai_state[k];
        if ((j == 5 || j == 7 || j == 9 || i == 5 || i == 7 || i == 9 || (i | j) == 0) && sprite_B[k]-- == 0) {
            j = sprite_A[k];
            sprite_A[k] = (byte)(j + 1 & 7);
            sprite_graphics[k] = kSmithy_Gfx[j];
            sprite_B[k] = kSmithy_B[j];
            if (j == 1)
                sprite_z_vel[k] = 16;
            if (j == 3) {
                Smithy_SpawnSpark(k);
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x5);
            }
        }
        switch (sprite_ai_state[k]) {
        case 0:  // ConversationStart
            sprite_C[k] = 0;
            if (follower_indicator != 8) {
                if (Smithy_ListenForHammer(k)) {
                    Sprite_ShowMessageUnconditional(0xe4);
                    sprite_delay_aux1[k] = 96;
                    sprite_C[k]++;
                } else if ((sram_progress_indicator_3 & 0x20) != 0) {
                    if ((Sprite_ShowSolicitedMessage(k, 0xd8) & 0x100) != 0) {
                        sprite_ai_state[k]++;
                        sprite_C[k]++;
                    }
                } else {
                    Sprite_ShowSolicitedMessage(k, 0xdf);
                }
            } else {
                if ((byte)link_y_coord < 0xc2) {
                    Sprite_ShowMessageUnconditional(0xe0);
                    sprite_ai_state[k] = 10;
                    flag_is_link_immobilized++;
                }
            }
            break;
        case 1:  // ProvideTemperingChoice
            if (choice_in_multiselect_box == 0) {
                Sprite_ShowMessageUnconditional(0xd9);
                sprite_ai_state[k] = 2;
            } else {
                Sprite_ShowMessageUnconditional(0xdc);
                sprite_ai_state[k] = 0;
            }
            break;
        case 2:  // HandleTemperingChoice
            if (choice_in_multiselect_box == 0) {
                if (GameHost.World.SmithsGive() is { } gives)   // port: Game.Rules.World
                    Smithy_GivesAtOnce(k, gives);
                else if (GearStory.Sword < 3) {
                    Sprite_ShowMessageUnconditional(0xda);
                    sprite_ai_state[k] = 3;
                } else {
                    Sprite_ShowMessageUnconditional(0xdb);
                    sprite_ai_state[k] = 0;
                }
            } else {
                Sprite_ShowMessageUnconditional(0xdc);
                sprite_ai_state[k] = 0;
            }
            break;
        case 3:  // HandleTemperingCost
            if (choice_in_multiselect_box != 0 || link_rupees_goal < 10) {
                Sprite_ShowMessageUnconditional(0xdc);
                sprite_ai_state[k] = 0;
            } else {
                link_rupees_goal -= 10;
                Sprite_ShowMessageUnconditional(0xdd);
                sprite_ai_state[sprite_E[k]] = 5;
                sprite_ai_state[k] = 5;
                flag_overworld_area_did_change = 0;
                link_sword_type = 255;
                if (GameHost.Story.GameWritesEvent(GameHost.kEvSmithyTookSword))   // port: story event (mods)
                    sram_progress_indicator_3 |= 128;
            }
            break;
        case 4:  // TemperingSword
        case 5:  //
            sprite_C[k] = 0;
            if (Smithy_ListenForHammer(k)) {
                Sprite_ShowMessageUnconditional(0xe4);
                sprite_delay_aux1[k] = 96;
                sprite_C[k]++;
            } else if (flag_overworld_area_did_change != 0) {
                if ((Sprite_ShowSolicitedMessage(k, 0xde) & 0x100) != 0) {
                    sprite_ai_state[k]++;
                    sprite_graphics[k] = 4;
                }
            } else {
                Sprite_ShowSolicitedMessage(k, 0xe2);
            }
            break;
        case 6:  // Smithy_GiveTemperedSword
            sprite_ai_state[k] = 0;
            sprite_ai_state[sprite_E[k]] = 0;
            item_receipt_method = 0;
            Player.Link_ReceiveItem((byte)(ParallelWorlds.On ? 1 : 2), 0);
            if (GameHost.Story.GameWritesEvent(GameHost.kEvSmithyGaveSword))   // port: story event (mods)
                sram_progress_indicator_3 &= unchecked((byte)~0x80);
            break;
        case 7:  //
        case 8:  //
        case 9:  //
            break;
        case 10: { // Smithy_SpawnFriend
            int j2 = Sprite_SpawnDynamically(k, 0x1a, out SpriteSpawnInfo info);
            if (j2 >= 0) {
                Sprite_SetX(j2, link_x_coord);
                Sprite_SetY(j2, link_y_coord);
                sprite_subtype2[j2] = 3;
                sprite_ignore_projectile[j2] = 3;
            }
            sprite_ai_state[k] = 11;
            follower_indicator = 0;
            sprite_graphics[k] = 4;
            break;
        }
        case 11:  // Smithy_CopiouslyThankful
            Sprite_ShowSolicitedMessage(k, 0xe3);
            break;
        }
    }

    // C: sprite_main.c:10212
    private static bool Smithy_ListenForHammer(int k)  // 86b43d
    {
        return sprite_delay_aux1[k] == 0 && hud_cur_item == kHudItem_Hammer && (link_item_in_hand & 2) != 0 && player_handler_timer == 2 && Sprite_CheckDamageToLink_same_layer(k);
    }

    // C: sprite_main.c:10216
    internal static int Smithy_SpawnDwarfPal(int k)  // 86b5a6
    {
        int j = Sprite_SpawnDynamically(k, 0x1a, out SpriteSpawnInfo info);
        if (j < 0)
            return j;
        Sprite_SetX(j, info.r0_x);
        Sprite_SetY(j, info.r2_y);
        sprite_x_lo[j] += 0x2C;
        sprite_D[j] = 1;
        sprite_A[j] = 4;
        sprite_ignore_projectile[j] = 4;
        return j;
    }

    // Access bridge for SpritePrep (Smithy_SpawnDumbBarrierSprite is private in Part2)
    internal static void Smithy_SpawnDumbBarrierSprite_ext(int k) => Smithy_SpawnDumbBarrierSprite(k);

    // C: sprite_main.c:10258
    private static readonly sbyte[] kSmithySpark_Gfx = { 0, 1, 2, 1, 2, 1, -1 };
    private static readonly sbyte[] kSmithySpark_Delay = { 4, 1, 3, 2, 1, 1 };
    private static void Smithy_Spark(int k)  // 86b6a3
    {
        SmithySpark_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        if (sprite_delay_main[k] == 0) {
            int j = sprite_A[k];
            sprite_A[k] = (byte)(j + 1 & 7);
            if (kSmithySpark_Gfx[j] < 0) {
                sprite_state[k] = 0;
                return;
            }
            sprite_graphics[k] = (byte)kSmithySpark_Gfx[j];
            sprite_delay_main[k] = (byte)kSmithySpark_Delay[j];
        }
    }

    // C: sprite_main.c:10276
    private static void Smithy_SpawnSpark(int k)  // 86b6cd
    {
        int j = Sprite_SpawnDynamically(k, 0x1a, out SpriteSpawnInfo info);
        if (j >= 0) {
            Sprite_SetX(j, info.r0_x);
            Sprite_SetY(j, info.r2_y);
            sprite_x_lo[j] += (byte)(sprite_D[k] != 0 ? -15 : 15);
            sprite_y_lo[j] += 2;
            sprite_subtype2[j] = 1;
        }
    }

    // C: sprite_main.c:10354
    // The C tables have 8 / 8 / 32 / 32 entries; sprite_D and sprite_A are not bounded there, so the C reads up to
    // index 511 (X, Y) and 767 (Char, Flags). Entries past the C ones are the bytes that follow each table in the
    // reference build (tools/scripts/ref_oob_bytes.py).
    private static readonly short[] kEnemyArrow_Draw_X = {
        -8, 0, 0, 8, 0, 0, 0, 0, 0, 0, 0, 0, -8, 0, 0, 8,
        15674, 14909, 11050, 10795, 27772, 31852, 27515, 31595, 15162, 14907, 15402, 10812, -32639, -32384, -28527, -28272,
        2056, 18504, 2056, -30584, 18697, 18697, -30455, -30455, -30712, 18632, 2056, -30584, 18761, 2313, -30327, 2313,
        -2032, 1028, -258, -5112, -12240, 0, 0, -12240, 256, 256, 256, -254, 3080, 3080, 24584, 16,
        0, 0, 0, 0, 0, 195, 0, 248, 194, 0, 0, -32573, 0, 248, -32574, 0,
        0, 16579, 0, 8, 16578, 0, 0, -16189, 0, 8, -16190, 0, 0, 212, 0, -2048,
        211, 0, 0, 16596, 0, -2048, 16595, 0, 0, -32556, 0, 2048, -32557, 0, 0, -16172,
        0, 2048, -16173, 0, 1576, 771, 1283, 257, 3075, 0, 0, 0, 256, 770, 1284, 1541,
        1543, 0, -28529, -28270, 147, 0, 0, 0, 0, 0, 0, 0, 5124, 8412, 3076, 8413,
        3076, 8413, 3076, 8413, 0, 8394, 3075, 8413, 5123, 8412, 5123, 8412, 5123, 8412, 0, 8394,
        2296, 8426, 2048, 8427, 4344, 8442, 4096, 8443, 0, 8394, 1268, 8396, 1276, 8397, 1276, 8397,
        1276, 8397, 0, 8394, 1270, 8396, 1276, 8397, 1276, 8397, 1276, 8397, 0, 8394, 1272, 8396,
        1276, 8397, 1276, 8397, 1276, 8397, 0, 8394, 772, 8418, 1274, 8396, 1276, 8397, 1276, 8397,
        0, 8394, 772, 8433, 1274, 8396, 1276, 8397, 1276, 8397, 0, 8394, 1544, 4112, 2064, 2064,
        2064, 2064, 784, 2064, 4112, -3856, 4336, -4080, -8160, 0, -7968, 48, 2052, 8208, 25408, 25443,
        25443, 0, 0, 0, -2048, 234, 2, 0, 236, 2, 0, 0, -1288, -260, 512, 1540,
        256, 256, 256, 2, 518, 1542, 25602, 30, 8192, -8192, 6168, -5912, 224, 32, 6376, 6376,
        -2040, 0, 0, -4590, 513, 769, 0, 0, -260, 512, 1540, 2568, 16384, -16256, 1286, 1796,
        256, 512, 0, -9, 0, 0, 0, 0, 0, 0, 0, 0, -1796, 128, 2, -2044,
        129, 2, 2300, 163, 2, 2052, 164, 2, -1796, 128, 2, -2044, 129, 2, 2300, 160,
        2, 2052, 161, 2, -1796, 128, 2, -2044, 129, 2, 2300, 131, 2, 2052, 132, 2,
        -1540, 128, 2, -1788, 129, 2, 2556, 163, 2, 2308, 164, 2, 1019, 166, 2, 771,
        167, 2, 1019, 166, 2, 771, 167, 2, 1019, 171, 0, 771, 167, 2, 1019, 166,
        2, 771, 167, 2, -2811, 138, 2, 1019, 171, 0, 771, 136, 2, 1019, 166, 2,
        3830, 192, 2, 4347, 16576, 2, 4862, 192, 2, 4610, 16576, 2, 4101, 192, 2, 3594,
        16576, 2, 252, 2052, -13108, 202, 514, 1, 0, 0, 0, 0, 0, 3, 6, 9,
        12, 15, 18, 21, 25, 28, 31, 34, 37, 40, 40, 46, 49, 53, 56, 59,
        62, 65, 68, 71, 74, 77, 80, 83, 86, 89, 92, 95, 97, 100, 103, 106,
        109, 112, 115, 117, 120, 123, 126, 128, 131, 134, 136, 139, 142, 144, 147, 149,
        152, 155, 157, 159, 162, 164, 167, 169, 171, 174, 176, 178, 181, 183, 185, 187,
        189, 191, 193, 195, 197, 199, 201, 203, 205, 207, 209, 211, 212, 214, 216, 217,
        219, 221, 222, 224, 225, 227, 228, 230, 231, 232, 234, 235, 236, 237, 238, 239,
    };
    private static readonly short[] kEnemyArrow_Draw_Y = {
        0, 0, 0, 0, -8, 0, 0, 8, 15674, 14909, 11050, 10795, 27772, 31852, 27515, 31595,
        15162, 14907, 15402, 10812, -32639, -32384, -28527, -28272, 2056, 18504, 2056, -30584, 18697, 18697, -30455, -30455,
        -30712, 18632, 2056, -30584, 18761, 2313, -30327, 2313, -2032, 1028, -258, -5112, -12240, 0, 0, -12240,
        256, 256, 256, -254, 3080, 3080, 24584, 16, 0, 0, 0, 0, 0, 195, 0, 248,
        194, 0, 0, -32573, 0, 248, -32574, 0, 0, 16579, 0, 8, 16578, 0, 0, -16189,
        0, 8, -16190, 0, 0, 212, 0, -2048, 211, 0, 0, 16596, 0, -2048, 16595, 0,
        0, -32556, 0, 2048, -32557, 0, 0, -16172, 0, 2048, -16173, 0, 1576, 771, 1283, 257,
        3075, 0, 0, 0, 256, 770, 1284, 1541, 1543, 0, -28529, -28270, 147, 0, 0, 0,
        0, 0, 0, 0, 5124, 8412, 3076, 8413, 3076, 8413, 3076, 8413, 0, 8394, 3075, 8413,
        5123, 8412, 5123, 8412, 5123, 8412, 0, 8394, 2296, 8426, 2048, 8427, 4344, 8442, 4096, 8443,
        0, 8394, 1268, 8396, 1276, 8397, 1276, 8397, 1276, 8397, 0, 8394, 1270, 8396, 1276, 8397,
        1276, 8397, 1276, 8397, 0, 8394, 1272, 8396, 1276, 8397, 1276, 8397, 1276, 8397, 0, 8394,
        772, 8418, 1274, 8396, 1276, 8397, 1276, 8397, 0, 8394, 772, 8433, 1274, 8396, 1276, 8397,
        1276, 8397, 0, 8394, 1544, 4112, 2064, 2064, 2064, 2064, 784, 2064, 4112, -3856, 4336, -4080,
        -8160, 0, -7968, 48, 2052, 8208, 25408, 25443, 25443, 0, 0, 0, -2048, 234, 2, 0,
        236, 2, 0, 0, -1288, -260, 512, 1540, 256, 256, 256, 2, 518, 1542, 25602, 30,
        8192, -8192, 6168, -5912, 224, 32, 6376, 6376, -2040, 0, 0, -4590, 513, 769, 0, 0,
        -260, 512, 1540, 2568, 16384, -16256, 1286, 1796, 256, 512, 0, -9, 0, 0, 0, 0,
        0, 0, 0, 0, -1796, 128, 2, -2044, 129, 2, 2300, 163, 2, 2052, 164, 2,
        -1796, 128, 2, -2044, 129, 2, 2300, 160, 2, 2052, 161, 2, -1796, 128, 2, -2044,
        129, 2, 2300, 131, 2, 2052, 132, 2, -1540, 128, 2, -1788, 129, 2, 2556, 163,
        2, 2308, 164, 2, 1019, 166, 2, 771, 167, 2, 1019, 166, 2, 771, 167, 2,
        1019, 171, 0, 771, 167, 2, 1019, 166, 2, 771, 167, 2, -2811, 138, 2, 1019,
        171, 0, 771, 136, 2, 1019, 166, 2, 3830, 192, 2, 4347, 16576, 2, 4862, 192,
        2, 4610, 16576, 2, 4101, 192, 2, 3594, 16576, 2, 252, 2052, -13108, 202, 514, 1,
        0, 0, 0, 0, 0, 3, 6, 9, 12, 15, 18, 21, 25, 28, 31, 34,
        37, 40, 40, 46, 49, 53, 56, 59, 62, 65, 68, 71, 74, 77, 80, 83,
        86, 89, 92, 95, 97, 100, 103, 106, 109, 112, 115, 117, 120, 123, 126, 128,
        131, 134, 136, 139, 142, 144, 147, 149, 152, 155, 157, 159, 162, 164, 167, 169,
        171, 174, 176, 178, 181, 183, 185, 187, 189, 191, 193, 195, 197, 199, 201, 203,
        205, 207, 209, 211, 212, 214, 216, 217, 219, 221, 222, 224, 225, 227, 228, 230,
        231, 232, 234, 235, 236, 237, 238, 239, 241, 242, 243, 244, 244, 245, 246, 247,
    };
    private static readonly byte[] kEnemyArrow_Draw_Char = {
        0x3a, 0x3d, 0x3d, 0x3a, 0x2a, 0x2b, 0x2b, 0x2a, 0x7c, 0x6c, 0x6c, 0x7c, 0x7b, 0x6b, 0x6b, 0x7b,
        0x3a, 0x3b, 0x3b, 0x3a, 0x2a, 0x3c, 0x3c, 0x2a, 0x81, 0x80, 0x80, 0x81, 0x91, 0x90, 0x90, 0x91,
        0x08, 0x08, 0x48, 0x48, 0x08, 0x08, 0x88, 0x88, 0x09, 0x49, 0x09, 0x49, 0x09, 0x89, 0x09, 0x89,
        0x08, 0x88, 0xc8, 0x48, 0x08, 0x08, 0x88, 0x88, 0x49, 0x49, 0x09, 0x09, 0x89, 0x89, 0x09, 0x09,
        0x10, 0xf8, 0x04, 0x04, 0xfe, 0xfe, 0x08, 0xec, 0x30, 0xd0, 0x00, 0x00, 0x00, 0x00, 0x30, 0xd0,
        0x00, 0x01, 0x00, 0x01, 0x00, 0x01, 0x02, 0xff, 0x08, 0x0c, 0x08, 0x0c, 0x08, 0x60, 0x10, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xc3, 0x00, 0x00, 0x00, 0xf8, 0x00,
        0xc2, 0x00, 0x00, 0x00, 0x00, 0x00, 0xc3, 0x80, 0x00, 0x00, 0xf8, 0x00, 0xc2, 0x80, 0x00, 0x00,
        0x00, 0x00, 0xc3, 0x40, 0x00, 0x00, 0x08, 0x00, 0xc2, 0x40, 0x00, 0x00, 0x00, 0x00, 0xc3, 0xc0,
        0x00, 0x00, 0x08, 0x00, 0xc2, 0xc0, 0x00, 0x00, 0x00, 0x00, 0xd4, 0x00, 0x00, 0x00, 0x00, 0xf8,
        0xd3, 0x00, 0x00, 0x00, 0x00, 0x00, 0xd4, 0x40, 0x00, 0x00, 0x00, 0xf8, 0xd3, 0x40, 0x00, 0x00,
        0x00, 0x00, 0xd4, 0x80, 0x00, 0x00, 0x00, 0x08, 0xd3, 0x80, 0x00, 0x00, 0x00, 0x00, 0xd4, 0xc0,
        0x00, 0x00, 0x00, 0x08, 0xd3, 0xc0, 0x00, 0x00, 0x28, 0x06, 0x03, 0x03, 0x03, 0x05, 0x01, 0x01,
        0x03, 0x0c, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x05, 0x06,
        0x07, 0x06, 0x00, 0x00, 0x8f, 0x90, 0x92, 0x91, 0x93, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x04, 0x14, 0xdc, 0x20, 0x04, 0x0c, 0xdd, 0x20,
        0x04, 0x0c, 0xdd, 0x20, 0x04, 0x0c, 0xdd, 0x20, 0x00, 0x00, 0xca, 0x20, 0x03, 0x0c, 0xdd, 0x20,
        0x03, 0x14, 0xdc, 0x20, 0x03, 0x14, 0xdc, 0x20, 0x03, 0x14, 0xdc, 0x20, 0x00, 0x00, 0xca, 0x20,
        0xf8, 0x08, 0xea, 0x20, 0x00, 0x08, 0xeb, 0x20, 0xf8, 0x10, 0xfa, 0x20, 0x00, 0x10, 0xfb, 0x20,
        0x00, 0x00, 0xca, 0x20, 0xf4, 0x04, 0xcc, 0x20, 0xfc, 0x04, 0xcd, 0x20, 0xfc, 0x04, 0xcd, 0x20,
        0xfc, 0x04, 0xcd, 0x20, 0x00, 0x00, 0xca, 0x20, 0xf6, 0x04, 0xcc, 0x20, 0xfc, 0x04, 0xcd, 0x20,
        0xfc, 0x04, 0xcd, 0x20, 0xfc, 0x04, 0xcd, 0x20, 0x00, 0x00, 0xca, 0x20, 0xf8, 0x04, 0xcc, 0x20,
        0xfc, 0x04, 0xcd, 0x20, 0xfc, 0x04, 0xcd, 0x20, 0xfc, 0x04, 0xcd, 0x20, 0x00, 0x00, 0xca, 0x20,
        0x04, 0x03, 0xe2, 0x20, 0xfa, 0x04, 0xcc, 0x20, 0xfc, 0x04, 0xcd, 0x20, 0xfc, 0x04, 0xcd, 0x20,
        0x00, 0x00, 0xca, 0x20, 0x04, 0x03, 0xf1, 0x20, 0xfa, 0x04, 0xcc, 0x20, 0xfc, 0x04, 0xcd, 0x20,
        0xfc, 0x04, 0xcd, 0x20, 0x00, 0x00, 0xca, 0x20, 0x08, 0x06, 0x10, 0x10, 0x10, 0x08, 0x10, 0x08,
        0x10, 0x08, 0x10, 0x08, 0x10, 0x03, 0x10, 0x08, 0x10, 0x10, 0xf0, 0xf0, 0xf0, 0x10, 0x10, 0xf0,
        0x20, 0xe0, 0x00, 0x00, 0xe0, 0xe0, 0x30, 0x00, 0x04, 0x08, 0x10, 0x20, 0x40, 0x63, 0x63, 0x63,
        0x63, 0x63, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xf8, 0xea, 0x00, 0x02, 0x00, 0x00, 0x00,
        0xec, 0x00, 0x02, 0x00, 0x00, 0x00, 0x00, 0x00, 0xf8, 0xfa, 0xfc, 0xfe, 0x00, 0x02, 0x04, 0x06,
        0x00, 0x01, 0x00, 0x01, 0x00, 0x01, 0x02, 0x00, 0x06, 0x02, 0x06, 0x06, 0x02, 0x64, 0x1e, 0x00,
        0x00, 0x20, 0x00, 0xe0, 0x18, 0x18, 0xe8, 0xe8, 0xe0, 0x00, 0x20, 0x00, 0xe8, 0x18, 0xe8, 0x18,
        0x08, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x12, 0xee, 0x01, 0x02, 0x01, 0x03, 0x00, 0x00, 0x00, 0x00,
        0xfc, 0xfe, 0x00, 0x02, 0x04, 0x06, 0x08, 0x0a, 0x00, 0x40, 0x80, 0xc0, 0x06, 0x05, 0x04, 0x07,
        0x00, 0x01, 0x00, 0x02, 0x00, 0x00, 0xf7, 0xff, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xfc, 0xf8, 0x80, 0x00, 0x02, 0x00, 0x04, 0xf8,
        0x81, 0x00, 0x02, 0x00, 0xfc, 0x08, 0xa3, 0x00, 0x02, 0x00, 0x04, 0x08, 0xa4, 0x00, 0x02, 0x00,
        0xfc, 0xf8, 0x80, 0x00, 0x02, 0x00, 0x04, 0xf8, 0x81, 0x00, 0x02, 0x00, 0xfc, 0x08, 0xa0, 0x00,
        0x02, 0x00, 0x04, 0x08, 0xa1, 0x00, 0x02, 0x00, 0xfc, 0xf8, 0x80, 0x00, 0x02, 0x00, 0x04, 0xf8,
        0x81, 0x00, 0x02, 0x00, 0xfc, 0x08, 0x83, 0x00, 0x02, 0x00, 0x04, 0x08, 0x84, 0x00, 0x02, 0x00,
        0xfc, 0xf9, 0x80, 0x00, 0x02, 0x00, 0x04, 0xf9, 0x81, 0x00, 0x02, 0x00, 0xfc, 0x09, 0xa3, 0x00,
        0x02, 0x00, 0x04, 0x09, 0xa4, 0x00, 0x02, 0x00, 0xfb, 0x03, 0xa6, 0x00, 0x02, 0x00, 0x03, 0x03,
        0xa7, 0x00, 0x02, 0x00, 0xfb, 0x03, 0xa6, 0x00, 0x02, 0x00, 0x03, 0x03, 0xa7, 0x00, 0x02, 0x00,
        0xfb, 0x03, 0xab, 0x00, 0x00, 0x00, 0x03, 0x03, 0xa7, 0x00, 0x02, 0x00, 0xfb, 0x03, 0xa6, 0x00,
        0x02, 0x00, 0x03, 0x03, 0xa7, 0x00, 0x02, 0x00, 0x05, 0xf5, 0x8a, 0x00, 0x02, 0x00, 0xfb, 0x03,
        0xab, 0x00, 0x00, 0x00, 0x03, 0x03, 0x88, 0x00, 0x02, 0x00, 0xfb, 0x03, 0xa6, 0x00, 0x02, 0x00,
        0xf6, 0x0e, 0xc0, 0x00, 0x02, 0x00, 0xfb, 0x10, 0xc0, 0x40, 0x02, 0x00, 0xfe, 0x12, 0xc0, 0x00,
        0x02, 0x00, 0x02, 0x12, 0xc0, 0x40, 0x02, 0x00, 0x05, 0x10, 0xc0, 0x00, 0x02, 0x00, 0x0a, 0x0e,
    };
    private static readonly byte[] kEnemyArrow_Draw_Flags = {
        0x08, 0x08, 0x48, 0x48, 0x08, 0x08, 0x88, 0x88, 0x09, 0x49, 0x09, 0x49, 0x09, 0x89, 0x09, 0x89,
        0x08, 0x88, 0xc8, 0x48, 0x08, 0x08, 0x88, 0x88, 0x49, 0x49, 0x09, 0x09, 0x89, 0x89, 0x09, 0x09,
        0x10, 0xf8, 0x04, 0x04, 0xfe, 0xfe, 0x08, 0xec, 0x30, 0xd0, 0x00, 0x00, 0x00, 0x00, 0x30, 0xd0,
        0x00, 0x01, 0x00, 0x01, 0x00, 0x01, 0x02, 0xff, 0x08, 0x0c, 0x08, 0x0c, 0x08, 0x60, 0x10, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xc3, 0x00, 0x00, 0x00, 0xf8, 0x00,
        0xc2, 0x00, 0x00, 0x00, 0x00, 0x00, 0xc3, 0x80, 0x00, 0x00, 0xf8, 0x00, 0xc2, 0x80, 0x00, 0x00,
        0x00, 0x00, 0xc3, 0x40, 0x00, 0x00, 0x08, 0x00, 0xc2, 0x40, 0x00, 0x00, 0x00, 0x00, 0xc3, 0xc0,
        0x00, 0x00, 0x08, 0x00, 0xc2, 0xc0, 0x00, 0x00, 0x00, 0x00, 0xd4, 0x00, 0x00, 0x00, 0x00, 0xf8,
        0xd3, 0x00, 0x00, 0x00, 0x00, 0x00, 0xd4, 0x40, 0x00, 0x00, 0x00, 0xf8, 0xd3, 0x40, 0x00, 0x00,
        0x00, 0x00, 0xd4, 0x80, 0x00, 0x00, 0x00, 0x08, 0xd3, 0x80, 0x00, 0x00, 0x00, 0x00, 0xd4, 0xc0,
        0x00, 0x00, 0x00, 0x08, 0xd3, 0xc0, 0x00, 0x00, 0x28, 0x06, 0x03, 0x03, 0x03, 0x05, 0x01, 0x01,
        0x03, 0x0c, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x01, 0x02, 0x03, 0x04, 0x05, 0x05, 0x06,
        0x07, 0x06, 0x00, 0x00, 0x8f, 0x90, 0x92, 0x91, 0x93, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x04, 0x14, 0xdc, 0x20, 0x04, 0x0c, 0xdd, 0x20,
        0x04, 0x0c, 0xdd, 0x20, 0x04, 0x0c, 0xdd, 0x20, 0x00, 0x00, 0xca, 0x20, 0x03, 0x0c, 0xdd, 0x20,
        0x03, 0x14, 0xdc, 0x20, 0x03, 0x14, 0xdc, 0x20, 0x03, 0x14, 0xdc, 0x20, 0x00, 0x00, 0xca, 0x20,
        0xf8, 0x08, 0xea, 0x20, 0x00, 0x08, 0xeb, 0x20, 0xf8, 0x10, 0xfa, 0x20, 0x00, 0x10, 0xfb, 0x20,
        0x00, 0x00, 0xca, 0x20, 0xf4, 0x04, 0xcc, 0x20, 0xfc, 0x04, 0xcd, 0x20, 0xfc, 0x04, 0xcd, 0x20,
        0xfc, 0x04, 0xcd, 0x20, 0x00, 0x00, 0xca, 0x20, 0xf6, 0x04, 0xcc, 0x20, 0xfc, 0x04, 0xcd, 0x20,
        0xfc, 0x04, 0xcd, 0x20, 0xfc, 0x04, 0xcd, 0x20, 0x00, 0x00, 0xca, 0x20, 0xf8, 0x04, 0xcc, 0x20,
        0xfc, 0x04, 0xcd, 0x20, 0xfc, 0x04, 0xcd, 0x20, 0xfc, 0x04, 0xcd, 0x20, 0x00, 0x00, 0xca, 0x20,
        0x04, 0x03, 0xe2, 0x20, 0xfa, 0x04, 0xcc, 0x20, 0xfc, 0x04, 0xcd, 0x20, 0xfc, 0x04, 0xcd, 0x20,
        0x00, 0x00, 0xca, 0x20, 0x04, 0x03, 0xf1, 0x20, 0xfa, 0x04, 0xcc, 0x20, 0xfc, 0x04, 0xcd, 0x20,
        0xfc, 0x04, 0xcd, 0x20, 0x00, 0x00, 0xca, 0x20, 0x08, 0x06, 0x10, 0x10, 0x10, 0x08, 0x10, 0x08,
        0x10, 0x08, 0x10, 0x08, 0x10, 0x03, 0x10, 0x08, 0x10, 0x10, 0xf0, 0xf0, 0xf0, 0x10, 0x10, 0xf0,
        0x20, 0xe0, 0x00, 0x00, 0xe0, 0xe0, 0x30, 0x00, 0x04, 0x08, 0x10, 0x20, 0x40, 0x63, 0x63, 0x63,
        0x63, 0x63, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xf8, 0xea, 0x00, 0x02, 0x00, 0x00, 0x00,
        0xec, 0x00, 0x02, 0x00, 0x00, 0x00, 0x00, 0x00, 0xf8, 0xfa, 0xfc, 0xfe, 0x00, 0x02, 0x04, 0x06,
        0x00, 0x01, 0x00, 0x01, 0x00, 0x01, 0x02, 0x00, 0x06, 0x02, 0x06, 0x06, 0x02, 0x64, 0x1e, 0x00,
        0x00, 0x20, 0x00, 0xe0, 0x18, 0x18, 0xe8, 0xe8, 0xe0, 0x00, 0x20, 0x00, 0xe8, 0x18, 0xe8, 0x18,
        0x08, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x12, 0xee, 0x01, 0x02, 0x01, 0x03, 0x00, 0x00, 0x00, 0x00,
        0xfc, 0xfe, 0x00, 0x02, 0x04, 0x06, 0x08, 0x0a, 0x00, 0x40, 0x80, 0xc0, 0x06, 0x05, 0x04, 0x07,
        0x00, 0x01, 0x00, 0x02, 0x00, 0x00, 0xf7, 0xff, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0xfc, 0xf8, 0x80, 0x00, 0x02, 0x00, 0x04, 0xf8,
        0x81, 0x00, 0x02, 0x00, 0xfc, 0x08, 0xa3, 0x00, 0x02, 0x00, 0x04, 0x08, 0xa4, 0x00, 0x02, 0x00,
        0xfc, 0xf8, 0x80, 0x00, 0x02, 0x00, 0x04, 0xf8, 0x81, 0x00, 0x02, 0x00, 0xfc, 0x08, 0xa0, 0x00,
        0x02, 0x00, 0x04, 0x08, 0xa1, 0x00, 0x02, 0x00, 0xfc, 0xf8, 0x80, 0x00, 0x02, 0x00, 0x04, 0xf8,
        0x81, 0x00, 0x02, 0x00, 0xfc, 0x08, 0x83, 0x00, 0x02, 0x00, 0x04, 0x08, 0x84, 0x00, 0x02, 0x00,
        0xfc, 0xf9, 0x80, 0x00, 0x02, 0x00, 0x04, 0xf9, 0x81, 0x00, 0x02, 0x00, 0xfc, 0x09, 0xa3, 0x00,
        0x02, 0x00, 0x04, 0x09, 0xa4, 0x00, 0x02, 0x00, 0xfb, 0x03, 0xa6, 0x00, 0x02, 0x00, 0x03, 0x03,
        0xa7, 0x00, 0x02, 0x00, 0xfb, 0x03, 0xa6, 0x00, 0x02, 0x00, 0x03, 0x03, 0xa7, 0x00, 0x02, 0x00,
        0xfb, 0x03, 0xab, 0x00, 0x00, 0x00, 0x03, 0x03, 0xa7, 0x00, 0x02, 0x00, 0xfb, 0x03, 0xa6, 0x00,
        0x02, 0x00, 0x03, 0x03, 0xa7, 0x00, 0x02, 0x00, 0x05, 0xf5, 0x8a, 0x00, 0x02, 0x00, 0xfb, 0x03,
        0xab, 0x00, 0x00, 0x00, 0x03, 0x03, 0x88, 0x00, 0x02, 0x00, 0xfb, 0x03, 0xa6, 0x00, 0x02, 0x00,
        0xf6, 0x0e, 0xc0, 0x00, 0x02, 0x00, 0xfb, 0x10, 0xc0, 0x40, 0x02, 0x00, 0xfe, 0x12, 0xc0, 0x00,
        0x02, 0x00, 0x02, 0x12, 0xc0, 0x40, 0x02, 0x00, 0x05, 0x10, 0xc0, 0x00, 0x02, 0x00, 0x0a, 0x0e,
        0xc0, 0x40, 0x02, 0x00, 0xfc, 0x00, 0x04, 0x08, 0xcc, 0xcc, 0xca, 0x00, 0x02, 0x02, 0x01, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x03, 0x00, 0x06, 0x00, 0x09, 0x00,
    };
    private static void EnemyArrow_Draw(int k)  // 86b867
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        byte r6 = (byte)(sprite_D[k] * 2), r7 = (byte)(sprite_A[k] * 8);
        for (int i = 1; i >= 0; i--, oam += 4) {
            int j = r6 + i;
            Oam.SetOamHelper0(oam, (ushort)(info.x + kEnemyArrow_Draw_X[j]), (ushort)(info.y + kEnemyArrow_Draw_Y[j]),
                          kEnemyArrow_Draw_Char[j + r7], (byte)(kEnemyArrow_Draw_Flags[j + r7] | info.flags), 0);
        }
    }

    // C: sprite_main.c:12451
    private static readonly DrawMultipleData[] kWizzbeam_Dmd = {
        new( 0, -4, 0x00c5, 0),
        new( 0,  4, 0x80c5, 0),
        new( 0, -4, 0x40c5, 0),
        new( 0,  4, 0xc0c5, 0),
        new(-4,  0, 0x40d2, 0),
        new( 4,  0, 0x00d2, 0),
        new(-4,  0, 0xc0d2, 0),
        new( 4,  0, 0x80d2, 0),
    };
    private static void Wizzbeam_Draw(int k)  // 8dbe68
    {
        Sprite_DrawMultiple(k, kWizzbeam_Dmd, sprite_D[k] * 2, 2);
    }

    // C: sprite_main.c:12610
    private static bool Probe_CheckTileSolidity(int k)  // 8dc26e
    {
        byte tiletype;
        if (player_is_indoors != 0) {
            int t = (sprite_floor[k] >= 1) ? 0x1000 : 0;
            t += (cur_sprite_x & 0x1f8) >> 3;
            t += (cur_sprite_y & 0x1f8) << 3;
            tiletype = dung_bg2_attr_table[t];
            if (DungBigRoom.TryAttr(cur_sprite_x, cur_sprite_y, t & 0x1000, out byte bigAttr))
                tiletype = bigAttr;   // port: a mod's big room: another part
        } else {
            tiletype = Overworld.Overworld_ReadTileAttribute((ushort)(cur_sprite_x >> 3), cur_sprite_y);
        }
        sprite_tiletype = tiletype;
        return kSprite_SimplifiedTileAttr[tiletype] >= 1;
    }
    static void SpriteDraw_Pikit_Tongue(int k, ref PrepOamCoordsRet info) {  // 8dd74a
        if (sprite_ai_state[k] != 2 || sprite_pause[k] != 0)
            return;
        int oam = Oam.GetOamCurPtr();
        int x = info.x + 4, y = info.y + 3;
        g_ram[oam + 5 * 4 + 0] = (byte)x;
        g_ram[oam + 5 * 4 + 1] = (byte)y;
        g_ram[oam + 0] = (byte)(x + sprite_A[k]);
        g_ram[oam + 1] = (byte)(y + sprite_B[k]);
        g_ram[oam + 2] = g_ram[oam + 5 * 4 + 2] = 0xfe;
        g_ram[oam + 3] = g_ram[oam + 5 * 4 + 3] = info.flags;
        oam += 4;
        int g = sprite_D[k];
        for (int i = 3; i >= 0; i--, oam += 4) {
            g_ram[oam + 0] = (byte)(x + (sbyte)sprite_A[k] * kPikit_TongueMult[i] / 256);
            g_ram[oam + 1] = (byte)(y + (sbyte)sprite_B[k] * kPikit_TongueMult[i] / 256);
            g_ram[oam + 2] = kPikit_Draw_Char[g];
            g_ram[oam + 3] = (byte)(kPikit_Draw_Flags[g] | info.flags);
        }
        Sprite_CorrectOamEntries(k, 5, 0);
    }
    static readonly byte[] kPikit_TongueMult = {0x33, 0x66, 0x99, 0xcc};
    static readonly byte[] kPikit_Draw_Char = {0xee, 0xfd, 0xed, 0xfd, 0xee, 0xfd, 0xed, 0xfd};
    static readonly byte[] kPikit_Draw_Flags = {0, 0, 0, 0x40, 0x40, 0xc0, 0x80, 0x80};

    static void SpriteDraw_Pikit_Loot(int k, ref PrepOamCoordsRet info) {  // 8dd858
        if (sprite_G[k] == 0)
            return;
        int g = sprite_G[k] - 1;
        if (g == 3)
            g = sprite_subtype[k] + 2;
        Oam_AllocateFromRegionC(0x10);
        int oam = Oam.GetOamCurPtr();
        for (int i = 3; i >= 0; i--, oam += 4) {
            int j = g * 4 + i;
            g_ram[oam + 0] = (byte)(tmp_counter + kPikit_DrawGrabbedItem_X[j]);
            g_ram[oam + 1] = (byte)(byte_7E0FB6 + kPikit_DrawGrabbedItem_Y[j]);
            g_ram[oam + 2] = kPikit_DrawGrabbedItem_Char[j];
            g_ram[oam + 3] = kPikit_DrawGrabbedItem_Flags[g];
        }
        Sprite_CorrectOamEntries(k, 3, 0);
    }
    static readonly sbyte[] kPikit_DrawGrabbedItem_X = {
        -4, 4, -4, 4, 0, 8, 0, 8, 0, 8, 0, 8, 0, 8, 0, 8, -4, 4, -4, 4,
    };
    static readonly sbyte[] kPikit_DrawGrabbedItem_Y = {
        -4, -4, 4, 4, -4, -4, 4, 4, -4, -4, 4, 4, -4, -4, 4, 4, -4, -4, 4, 4,
    };
    static readonly byte[] kPikit_DrawGrabbedItem_Char = {
        0x6e, 0x6f, 0x7e, 0x7f, 0x63, 0x7c, 0x73, 0x7c, 0xb, 0x7c, 0x1b, 0x7c, 0xec, 0xf9, 0xfc, 0xf9,
        0xea, 0xeb, 0xfa, 0xfb,
    };
    static byte[] kPikit_DrawGrabbedItem_Flags => VersionTables.Bytes("kPikit_DrawGrabbedItem_Flags", kPikit_DrawGrabbedItem_Flags_Own);
    private static readonly byte[] kPikit_DrawGrabbedItem_Flags_Own = {0x24, 0x24, 0x28, 0x29, 0x2f};

    static void PlayerBee_HoneInOnTarget(int j, int k) {  // 8dd631
        if (sprite_type[j] != 0x88 && (sprite_flags[j] & 2) != 0)
            return;
        ushort x = Sprite_GetX(j);
        ushort y = Sprite_GetY(j);
        if ((ushort)(cur_sprite_x - x + 16) >= 24 ||
            (ushort)(cur_sprite_y - y - 8) >= 24)
            return;
        if (sprite_type[j] == 0x75) {
            sprite_E[j] = (byte)(k + 1);
            return;
        }
        Ancilla_CheckDamageToSprite_preset(j, 1);
        sprite_F[j] = 15;
        sprite_x_recoil[j] = (byte)(sprite_x_vel[k] << 1);
        sprite_y_recoil[j] = (byte)(sprite_y_vel[k] << 1);
        sprite_B[k]++;
    }

    static void ArcheryGameGuy_Draw(int k) {  // 8ddac4
        Oam_AllocateDeferToPlayer(k);
        PrepOamCoordsRet info = default;
        Sprite_PrepOamCoord(k, ref info);
        int oam = Oam.GetOamCurPtr();
        int g = sprite_graphics[k];
        for (int i = 2; i >= 0; i--, oam += 4) {
            int j = g * 3 + i;
            Oam.SetOamPlain(oam, (byte)(info.x + kArcheryGameGuy_Draw_X[j]), (byte)(info.y + kArcheryGameGuy_Draw_Y[j]),
                         kArcheryGameGuy_Draw_Char[j], (byte)(kArcheryGameGuy_Draw_Flags[j] | info.flags), kArcheryGameGuy_Draw_Big[j]);
        }
        SpriteDraw_Shadow(k, ref info);
    }
    static readonly sbyte[] kArcheryGameGuy_Draw_X = {0, 0, 0, 0, 0, -5, 0, -1, -1, 0, 0, 0, 0, 1, 1};
    static readonly sbyte[] kArcheryGameGuy_Draw_Y = {0, -10, -10, 0, -10, -3, 0, -10, -10, 0, -10, -10, 0, -10, -10};
    static readonly byte[] kArcheryGameGuy_Draw_Char = {0x26, 6, 6, 8, 6, 0x3a, 0x26, 6, 6, 0x26, 6, 6, 0x26, 6, 6};
    static readonly byte[] kArcheryGameGuy_Draw_Flags = {8, 6, 6, 8, 6, 8, 8, 6, 6, 8, 6, 6, 8, 6, 6};
    static readonly byte[] kArcheryGameGuy_Draw_Big = {2, 2, 2, 2, 2, 0, 2, 2, 2, 2, 2, 2, 2, 2, 2};

    static void Lanmola_SpawnShrapnel(int k) {  // 9af981
        tmp_counter = (byte)((sprite_state[0] + sprite_state[1] + sprite_state[2]) < 10 ? 7 : 3);
        do {
            int j = Sprite_SpawnDynamically(k, 0xC2, out SpriteSpawnInfo info);
            if (j >= 0) {
                Sprite_SetSpawnedCoordinates(j, ref info);
                sprite_x_lo[j] = (byte)(info.r0_x + 4);
                sprite_y_lo[j] = (byte)(info.r2_y + 4);
                sprite_ignore_projectile[j] = 1;
                sprite_bump_damage[j] = 1;
                sprite_flags4[j] = 1;
                sprite_z[j] = 0;
                sprite_flags2[j] = 0x20;
                sprite_x_vel[j] = (byte)kLanmolaShrapnel_Xvel[tmp_counter];
                sprite_y_vel[j] = (byte)kLanmolaShrapnel_Yvel[tmp_counter];
                sprite_graphics[j] = (byte)(GetRandomNumber() & 1);
            }
        } while (!sign8(--tmp_counter));
    }
    static readonly sbyte[] kLanmolaShrapnel_Yvel = {28, -28, 28, -28, 0, 36, 0, -36};
    static readonly sbyte[] kLanmolaShrapnel_Xvel = {-28, -28, 28, 28, -36, 0, 36, 0};

    static void BottleMerchant_BuyBee(int k) {  // 9afe88
        SpriteSpawnInfo info;
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x13);
        tmp_counter = 4;
        do {
            int j = Sprite_SpawnDynamically(k, 0xdb, out info);
            if (j >= 0) {
                Sprite_SetSpawnedCoordinates(j, ref info);
                sprite_x_lo[j] = (byte)(info.r0_x + 4);
                sprite_stunned[j] = 0xff;
                sprite_x_vel[j] = (byte)kBottleVendor_GoodBeeX[tmp_counter];
                sprite_y_vel[j] = (byte)kBottleVendor_GoodBeeY[tmp_counter];
                sprite_z_vel[j] = 32;
                sprite_delay_aux4[j] = 32;
            }
        } while (!sign8(--tmp_counter));
    }
    static readonly sbyte[] kBottleVendor_GoodBeeX = {-6, -3, 0, 4, 7};
    static readonly sbyte[] kBottleVendor_GoodBeeY = {11, 14, 16, 14, 11};

    static readonly sbyte[] kTalkingTree_SpawnX = {-4, 14};
    internal static void SpritePrep_TalkingTree_SpawnEyeball(int k, int dir) {  // 9dfb8a
        int j = Sprite_SpawnDynamically(k, 0x25, out SpriteSpawnInfo info);
        if (j >= 0) {
            sprite_head_dir[j] = (byte)dir;
            int x = info.r0_x + kTalkingTree_SpawnX[dir];
            int y = info.r2_y - 11;
            Sprite_SetX(j, x);
            Sprite_SetY(j, y);
            sprite_A[j] = (byte)x;
            sprite_B[j] = (byte)(x >> 8);
            sprite_C[j] = (byte)y;
            sprite_E[j] = (byte)(y >> 8);
            sprite_subtype2[j] = 1;
        }
    }
}
