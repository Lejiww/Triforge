using System;

namespace Triforge.ZeldaGame;

using static Ram;
using static Misc;

/// <summary>
/// Dungeon module - handles all indoor/dungeon gameplay including room loading,
/// drawing, transitions, doors, tags, push blocks, torches, water, and more.
/// Ported from zelda3 dungeon.c / dungeon.h.
/// </summary>
public static partial class Dungeon
{
    // ========== Constants ==========
    public const int kDoorType_Regular = 0;
    public const int kDoorType_Regular2 = 2;
    public const int kDoorType_4 = 4;
    public const int kDoorType_EntranceDoor = 6;
    public const int kDoorType_WaterfallTunnel = 8;
    public const int kDoorType_EntranceLarge = 10;
    public const int kDoorType_EntranceLarge2 = 12;
    public const int kDoorType_EntranceCave = 14;
    public const int kDoorType_EntranceCave2 = 16;
    public const int kDoorType_ExitToOw = 18;
    public const int kDoorType_ThroneRoom = 20;
    public const int kDoorType_PlayerBgChange = 22;
    public const int kDoorType_ShuttersTwoWay = 24;
    public const int kDoorType_InvisibleDoor = 26;
    public const int kDoorType_SmallKeyDoor = 0x1c;
    public const int kDoorType_1E = 0x1e;
    public const int kDoorType_StairMaskLocked0 = 32;
    public const int kDoorType_StairMaskLocked1 = 34;
    public const int kDoorType_StairMaskLocked2 = 36;
    public const int kDoorType_StairMaskLocked3 = 38;
    public const int kDoorType_BreakableWall = 0x28;
    public const int kDoorType_LgExplosion = 48;
    public const int kDoorType_Slashable = 50;
    public const int kDoorType_36 = 0x36;
    public const int kDoorType_38 = 0x38;
    public const int kDoorType_RegularDoor33 = 64;
    public const int kDoorType_Shutter = 68;
    public const int kDoorType_WarpRoomDoor = 70;
    public const int kDoorType_ShutterTrapUR = 72;
    public const int kDoorType_ShutterTrapDL = 74;

    // ========== Static Data Tables ==========
    private static readonly ushort[] kBossRooms = { 200, 51, 7, 32, 6, 90, 41, 144, 222, 164, 172, 13 };
    private static readonly byte[] kDungeonExit_From = { 200, 51, 7, 32, 6, 90, 41, 144, 222, 164, 172, 13 };
    private static byte[] kDungeonExit_To => VersionTables.Bytes("kDungeonExit_To", kDungeonExit_To_Own);
    private static readonly byte[] kDungeonExit_To_Own = { 201, 99, 119, 32, 40, 74, 89, 152, 14, 214, 219, 13 };

    private static readonly ushort[] kObjectSubtype1Params = {
        0x3d8, 0x2e8, 0x2f8, 0x328, 0x338, 0x400, 0x410, 0x388, 0x390, 0x420, 0x42a, 0x434, 0x43e, 0x448, 0x452, 0x45c,
        0x466, 0x470, 0x47a, 0x484, 0x48e, 0x498, 0x4a2, 0x4ac, 0x4b6, 0x4c0, 0x4ca, 0x4d4, 0x4de, 0x4e8, 0x4f2, 0x4fc,
        0x506, 0x598, 0x600, 0x63c, 0x63c, 0x63c, 0x63c, 0x63c, 0x642, 0x64c, 0x652, 0x658, 0x65e, 0x664, 0x66a, 0x688,
        0x694, 0x6a8, 0x6a8, 0x6a8, 0x6c8, 0x0, 0x78a, 0x7aa, 0xe26, 0x84a, 0x86a, 0x882, 0x8ca, 0x85a, 0x8fa, 0x91a,
        0x920, 0x92a, 0x930, 0x936, 0x93c, 0x942, 0x948, 0x94e, 0x96c, 0x97e, 0x98e, 0x902, 0x99e, 0x9d8, 0x9d8, 0x9d8,
        0x9fa, 0x156c, 0x1590, 0x1d86, 0x0, 0xa14, 0xa24, 0xa54, 0xa54, 0xa84, 0xa84, 0x14dc, 0x1500, 0x61e, 0xe52, 0x600,
        0x3d8, 0x2c8, 0x2d8, 0x308, 0x318, 0x3e0, 0x3f0, 0x378, 0x380, 0x5fa, 0x648, 0x64a, 0x670, 0x67c, 0x6a8, 0x6a8,
        0x6a8, 0x6c8, 0x0, 0x7aa, 0x7ca, 0x84a, 0x89a, 0x8b2, 0x90a, 0x926, 0x928, 0x912, 0x9f8, 0x1d7e, 0x0, 0xa34,
        0xa44, 0xa54, 0xa6c, 0xa84, 0xa9c, 0x1524, 0x1548, 0x85a, 0x606, 0xe52, 0x5fa, 0x6a0, 0x6a2, 0xb12, 0xb14, 0x9b0,
        0xb46, 0xb56, 0x1f52, 0x1f5a, 0x288, 0xe82, 0x1df2, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0,
        0x3d8, 0x3d8, 0x3d8, 0x3d8, 0x5aa, 0x5b2, 0x5b2, 0x5b2, 0x5b2, 0xe0, 0xe0, 0xe0, 0xe0, 0x110, 0x0, 0x0,
        0x6a4, 0x6a6, 0xae6, 0xb06, 0xb0c, 0xb16, 0xb26, 0xb36, 0x1f52, 0x1f5a, 0x288, 0xeba, 0xe82, 0x1df2, 0x0, 0x0,
        0x3d8, 0x510, 0x5aa, 0x5aa, 0x0, 0x168, 0xe0, 0x158, 0x100, 0x110, 0x178, 0x72a, 0x72a, 0x72a, 0x75a, 0x670,
        0x670, 0x130, 0x148, 0x72a, 0x72a, 0x72a, 0x75a, 0xe0, 0x110, 0xf0, 0x110, 0x0, 0xab4, 0x8da, 0xade, 0x188,
        0x1a0, 0x1b0, 0x1c0, 0x1d0, 0x1e0, 0x1f0, 0x200, 0x120, 0x2a8, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0,
        0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0, 0x0,
    };

    private static readonly ushort[] kObjectSubtype2Params = {
        0xb66, 0xb86, 0xba6, 0xbc6, 0xc66, 0xc86, 0xca6, 0xcc6, 0xbe6, 0xc06, 0xc26, 0xc46, 0xce6, 0xd06, 0xd26, 0xd46,
        0xd66, 0xd7e, 0xd96, 0xdae, 0xdc6, 0xdde, 0xdf6, 0xe0e, 0x398, 0x3a0, 0x3a8, 0x3b0, 0xe32, 0xe26, 0xea2, 0xe9a,
        0xeca, 0xed2, 0xede, 0xede, 0xf1e, 0xf3e, 0xf5e, 0xf6a, 0xef6, 0xf72, 0xf92, 0xfa2, 0xfa2, 0x1088, 0x10a8, 0x10a8,
        0x10c8, 0x10c8, 0x10c8, 0x10c8, 0xe52, 0x1108, 0x1108, 0x12a8, 0x1148, 0x1160, 0x1178, 0x1190, 0x1458, 0x1488, 0x2062, 0x2086,
    };

    private static readonly ushort[] kObjectSubtype3Params = {
        0x1614, 0x162c, 0x1654, 0xa0e, 0xa0c, 0x9fc, 0x9fe, 0xa00, 0xa02, 0xa04, 0xa06, 0xa08, 0xa0a, 0x0, 0xa10, 0xa12,
        0x1dda, 0x1de2, 0x1dd6, 0x1dea, 0x15fc, 0x1dfa, 0x1df2, 0x1488, 0x1494, 0x149c, 0x14a4, 0x10e8, 0x10e8, 0x10e8, 0x11a8, 0x11c8,
        0x11e8, 0x1208, 0x3b8, 0x3c0, 0x3c8, 0x3d0, 0x1228, 0x1248, 0x1268, 0x1288, 0x0, 0xe5a, 0xe62, 0x0, 0x0, 0xe82,
        0xe8a, 0x14ac, 0x14c4, 0x10e8, 0x1614, 0x1614, 0x1614, 0x1614, 0x1614, 0x1614, 0x1cbe, 0x1cee, 0x1d1e, 0x1d4e, 0x1d8e, 0x1d96,
        0x1d9e, 0x1da6, 0x1dae, 0x1db6, 0x1dbe, 0x1dc6, 0x1dce, 0x220, 0x260, 0x280, 0x1f3a, 0x1f62, 0x1f92, 0x1ff2, 0x2016, 0x1f42,
        0xeaa, 0x1f4a, 0x1f52, 0x1f5a, 0x202e, 0x2062, 0x9b8, 0x9c0, 0x9c8, 0x9d0, 0xfa2, 0xfb2, 0xfc4, 0xff4, 0x1018, 0x1020,
        0x15b4, 0x15d8, 0x20f6, 0xeba, 0x22e6, 0x22ee, 0x5da, 0x281e, 0x2ae0, 0x2d2a, 0x2f2a, 0x22f6, 0x2316, 0x232e, 0x2346, 0x235e,
        0x2376, 0x23b6, 0x1e9a, 0x0, 0x2436, 0x149c, 0x24b6, 0x24e6, 0x2516, 0x1028, 0x1040, 0x1060, 0x1070, 0x1078, 0x1080, 0x0,
    };

    private static readonly ushort[] kDoorTypeSrcData = {
        0x2716, 0x272e, 0x272e, 0x2746, 0x2746, 0x2746, 0x2746, 0x2746, 0x2746, 0x275e, 0x275e, 0x275e, 0x275e, 0x2776, 0x278e, 0x27a6,
        0x27be, 0x27be, 0x27d6, 0x27d6, 0x27ee, 0x2806, 0x2806, 0x281e, 0x2836, 0x2836, 0x2836, 0x2836, 0x284e, 0x2866, 0x2866, 0x2866,
        0x2866, 0x287e, 0x2896, 0x28ae, 0x28c6, 0x28de, 0x28f6, 0x28f6, 0x28f6, 0x290e, 0x2926, 0x2958, 0x2978, 0x2990, 0x2990, 0x2990,
        0x2990, 0x29a8, 0x29c0, 0x29d8,
    };

    private static readonly ushort[] kDoorTypeSrcData2 = {
        0x29f0, 0x2a08, 0x2a08, 0x2a20, 0x2a20, 0x2a20, 0x2a20, 0x2a20, 0x2a20, 0x2a38, 0x2a38, 0x2a38, 0x2a38, 0x2a50, 0x2a68, 0x2a80,
        0x2a98, 0x2a98, 0x2a98, 0x2a98, 0x2a98, 0x2ab0, 0x2ac8, 0x2ae0, 0x2af8, 0x2af8, 0x2af8, 0x2af8, 0x2b10, 0x2b28, 0x2b28, 0x2b28,
        0x2b28, 0x2b40, 0x2b58, 0x2b70, 0x2b88, 0x2ba0, 0x2bb8, 0x2bb8, 0x2bb8, 0x2bd0, 0x2be8, 0x2c1a, 0x2c3a, 0x2c52, 0x2c6a, 0x2c6a,
    };

    private static readonly ushort[] kDoorTypeSrcData3 = {
        0x2c6a, 0x2c82, 0x2c82, 0x2c9a, 0x2c9a, 0x2c9a, 0x2c9a, 0x2c9a, 0x2c9a, 0x2cb2, 0x2cb2, 0x2cb2, 0x2cb2, 0x2cca, 0x2ce2, 0x2cfa,
        0x2cfa, 0x2cfa, 0x2cfa, 0x2cfa, 0x2cfa, 0x2d12, 0x2d12, 0x2d2a, 0x2d42, 0x2d42, 0x2d42, 0x2d42, 0x2d5a, 0x2d72, 0x2d72, 0x2d72,
        0x2d72, 0x2d8a, 0x2da2, 0x2dba, 0x2dd2, 0x2dea, 0x2e02, 0x2e02, 0x2e02, 0x2e1a, 0x2e32, 0x2e32, 0x2e52, 0x2e6a, 0x2e6a, 0x2e6a,
    };

    private static readonly ushort[] kDoorTypeSrcData4 = {
        0x2e6a, 0x2e82, 0x2e82, 0x2e9a, 0x2e9a, 0x2e9a, 0x2e9a, 0x2e9a, 0x2e9a, 0x2eb2, 0x2eb2, 0x2eb2, 0x2eb2, 0x2eca, 0x2ee2, 0x2efa,
        0x2efa, 0x2efa, 0x2efa, 0x2efa, 0x2efa, 0x2f12, 0x2f12, 0x2f2a, 0x2f42, 0x2f42, 0x2f42, 0x2f42, 0x2f5a, 0x2f72, 0x2f72, 0x2f72,
        0x2f72, 0x2f8a, 0x2fa2, 0x2fba, 0x2fd2, 0x2fea, 0x3002, 0x3002, 0x3002, 0x301a, 0x3032, 0x3032, 0x3052, 0x306a, 0x306a,
    };

    private static readonly ushort[] kDoorPositionToTilemapOffs_Up = { 0x21c, 0x23c, 0x25c, 0x39c, 0x3bc, 0x3dc, 0x121c, 0x123c, 0x125c, 0x139c, 0x13bc, 0x13dc };
    private static readonly ushort[] kDoorPositionToTilemapOffs_Down = { 0xd1c, 0xd3c, 0xd5c, 0xb9c, 0xbbc, 0xbdc, 0x1d1c, 0x1d3c, 0x1d5c, 0x1b9c, 0x1bbc, 0x1bdc };
    private static readonly ushort[] kDoorPositionToTilemapOffs_Left = { 0x784, 0xf84, 0x1784, 0x78a, 0xf8a, 0x178a, 0x7c4, 0xfc4, 0x17c4, 0x7ca, 0xfca, 0x17ca };
    private static readonly ushort[] kDoorPositionToTilemapOffs_Right = { 0x7b4, 0xfb4, 0x17b4, 0x7ae, 0xfae, 0x17ae, 0x7f4, 0xff4, 0x17f4, 0x7ee, 0xfee, 0x17ee };

    internal static readonly sbyte[] kSpiralTab1 = { 0, 1, 1, -1, 1, 1, 1, 1 };
    private static readonly sbyte[] kTeleportPitLevel1 = { 0, 1, 1 };
    private static readonly sbyte[] kTeleportPitLevel2 = { 0, 0, 1 };

    private static readonly byte[] kDoorTypeRemap = {
        0, 2, 0, 0, 0, 0, 0, 0, 0, 18, 0, 0, 80, 0, 80, 80,
        96, 98, 100, 102, 82, 90, 80, 82, 84, 86, 0, 80, 80, 0, 0, 0,
        64, 88, 88, 0, 88, 88, 0, 0,
    };

    private static readonly sbyte[] kStaircaseTab2 = {
        12, 32, 48, 56, 72, -44, -40, -64, -64, -88, 12, 24, 40, 48, 64, -28,
        -40, -56, -64, -80,
    };
    private static readonly sbyte[] kStaircaseTab3 = { 4, -4, 4, -4 };
    private static readonly sbyte[] kStaircaseTab4 = { 52, 52, 59, 58 };
    private static readonly sbyte[] kStaircaseTab5 = { 32, -64, 32, -32 };

    private static readonly byte[] kMovingWall_Sizes0 = { 5, 7, 11, 15 };
    private static readonly byte[] kMovingWall_Sizes1 = { 8, 16, 24, 32 };

    private static byte[] kWatergateLayout => VersionTables.Bytes("kWatergateLayout", kWatergateLayout_Own);
    private static readonly byte[] kWatergateLayout_Own = {
        0x1b, 0xa1, 0xc9,
        0x51, 0xa1, 0xc9,
        0x92, 0xa1, 0xc9,
        0xa1, 0x33, 0xc9,
        0xa1, 0x72, 0xc9,
        0xff, 0xff,
    };

    private static readonly ushort[] kChestOpenMasks = { 0x100, 0x200, 0x400, 0x800, 0x1000, 0x2000 };

    // Port: the opened bit of chest i; past the game's 6 (a mod's room), kept by RoomStore.
    private static bool ChestOpened(int i) => i < 6 ? (dung_savegame_state_bits & kChestOpenMasks[i]) != 0 : RoomStore.ExtChestOpen(dungeon_room_index, i);
    private static void SetChestOpened(int i) { if (i < 6) dung_savegame_state_bits |= kChestOpenMasks[i]; else RoomStore.SetExtChestOpen(dungeon_room_index, i); }
    // Port: the tile behavior of chest i (2 bytes): 0x58 + i, and 0x5D for all past the 6th.
    private static ushort ChestAttr(int i) => (ushort)(0x5858 + Math.Min(i, 5) * 0x101);

    public static readonly byte[] kLayoutQuadrantFlags = {
        0xF, 0xF, 0xF, 0xF, 0xB, 0xB, 7, 7, 0xF, 0xB, 0xF, 7, 0xB, 0xF, 7, 0xF,
        0xE, 0xD, 0xE, 0xD, 0xF, 0xF, 0xE, 0xD, 0xE, 0xD, 0xF, 0xF, 0xA, 9, 6, 5
    };

    private static readonly byte[] kQuadrantVisitingFlags = { 8, 4, 2, 1, 0xC, 0xC, 3, 3, 0xA, 5, 0xA, 5, 0xF, 0xF, 0xF, 0xF };

    private static readonly byte[] kDungeon_MinigameChestPrizes1 = { 0x40, 0x41, 0x34, 0x42, 0x43, 0x44, 0x27, 0x17 };
    private static readonly byte[] kDungeon_RupeeChestMinigamePrizes = {
        0x47, 0x34, 0x46, 0x34, 0x46, 0x46, 0x34, 0x47, 0x46, 0x47, 0x34, 0x46, 0x47, 0x34, 0x46, 0x47,
        0x34, 0x47, 0x41, 0x47, 0x41, 0x41, 0x47, 0x34, 0x41, 0x34, 0x47, 0x41, 0x34, 0x47, 0x41, 0x34,
    };

    private static readonly sbyte[] kDungeon_QueryIfTileLiftable_x = { 7, 7, -3, 16 };
    private static readonly sbyte[] kDungeon_QueryIfTileLiftable_y = { 3, 24, 14, 14 };
    private static readonly ushort[] kDungeon_QueryIfTileLiftable_rv = { 0x5252, 0x5050, 0x5454, 0x0, 0x2323, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };

    private static readonly ushort[] kDoor_BlastWallUp_Dsts = { 0xd8a, 0xdaa, 0xdca, 0x2b6, 0xab6, 0x12b6 };

    public static readonly byte[] kLitTorchesColorPlus = { 31, 8, 4, 0 };
    // port: what a dark room takes from every color with these many torches lit; never more than leaves the light a mod
    // gives such rooms (taking away as much as half leaves next to nothing of a dungeon's dim colors: hence the cube)
    public static byte RoomDarkness(int torches)
    {
        float light = GameHost.World.DarkRoomLight, dark = 1 - light;
        return light <= 0 ? kLitTorchesColorPlus[torches] : (byte)Math.Min(kLitTorchesColorPlus[torches], 31 * dark * dark * dark);
    }

    public static readonly byte[] kDungAnimatedTiles = {
        0x5d, 0x5d, 0x5d, 0x5d, 0x5d, 0x5d, 0x5d, 0x5f, 0x5d, 0x5f, 0x5f, 0x5e,
        0x5f, 0x5e, 0x5e, 0x5d, 0x5d, 0x5e, 0x5d, 0x5d, 0x5d, 0x5d, 0x5d, 0x5d,
    };

    private static readonly ushort[] kTileAttrsByDoor = {
        0x8080, 0x8484, 0x0, 0x101, 0x8484, 0x8e8e, 0x0, 0x0, 0x8888, 0x8e8e, 0x8080, 0x8080, 0x8282, 0x8080, 0x8080, 0x8080,
        0x8080, 0x8080, 0x8080, 0x8080, 0x8282, 0x8e8e, 0x8080, 0x8282, 0x8080, 0x8080, 0x8080, 0x8282, 0x8282, 0x8080, 0x8080, 0x8080,
        0x8484, 0x8484, 0x8686, 0x8888, 0x8686, 0x8686, 0x8080, 0x8080,
    };

    private static readonly short[] kPushBlockMoveDistances = { -0x100, 0x100, -0x4, 0x4 };

    private static readonly ushort[] kDoorAnimUpSrc = { 0x306a, 0x306a, 0x3082, 0x309a, 0x30b2 };
    private static readonly ushort[] kDoorAnimDownSrc = { 0x30b2, 0x30ca, 0x30e2, 0x30fa, 0x3112 };
    private static readonly ushort[] kDoorAnimLeftSrc = { 0x3112, 0x312a, 0x3142, 0x315a, 0x3172 };
    private static readonly ushort[] kDoorAnimRightSrc = { 0x3172, 0x318a, 0x31a2, 0x31ba, 0x31D2 };

    private static readonly ushort[] kUploadBgSrcs = { 0x0, 0x1000, 0x0, 0x40, 0x40, 0x1040, 0x1000, 0x1040, 0x1000, 0x0, 0x40, 0x0, 0x1040, 0x40, 0x1040, 0x1000 };
    private static readonly byte[] kUploadBgDsts = { 1, 5, 9, 13, 2, 6, 10, 14, 3, 7, 11, 15, 4, 8, 12, 16 };

    internal static readonly byte[] kDungeon_DrawObjectOffsets_BG1 = {
        0, 0x20, 0x7e, 2, 0x20, 0x7e, 4, 0x20, 0x7e, 6, 0x20, 0x7e, 0x80, 0x20, 0x7e, 0x82,
        0x20, 0x7e, 0x84, 0x20, 0x7e, 0x86, 0x20, 0x7e, 0, 0x21, 0x7e, 0x80, 0x21, 0x7e, 0, 0x22,
        0x7e,
    };
    internal static readonly byte[] kDungeon_DrawObjectOffsets_BG2 = {
        0, 0x40, 0x7e, 2, 0x40, 0x7e, 4, 0x40, 0x7e, 6, 0x40, 0x7e, 0x80, 0x40, 0x7e, 0x82,
        0x40, 0x7e, 0x84, 0x40, 0x7e, 0x86, 0x40, 0x7e, 0, 0x41, 0x7e, 0x80, 0x41, 0x7e, 0, 0x42,
        0x7e,
    };

    private static readonly sbyte[] kSpiralStaircaseX = { -28, -28, 24, 24 };
    private static readonly sbyte[] kSpiralStaircaseY = { 16, -10, -10, -32 };

    private static readonly ushort[] kDungeon_QuadrantOffsets = { 0x0, 0x40, 0x1000, 0x1040 };

    // DungPalInfo - pal0,pal1,pal2,pal3
    public struct DungPalInfo { public byte pal0, pal1, pal2, pal3; }
    // port (Api.SpritePalettes): a room palette's three sprite palettes (sp0l, sp5l, sp6l)
    internal static (int Sp0, int Sp5, int Sp6) SpritePalettesOf(int palette) =>
        palette >= 0 && palette < kDungPalinfos.Length ? (kDungPalinfos[palette].pal1, kDungPalinfos[palette].pal2, kDungPalinfos[palette].pal3) : (0, 0, 0);

    // a version's own (0E:D460): four bytes each
    private static DungPalInfo[] kDungPalinfos
    {
        get
        {
            var own = VersionTables.Bytes("kDungPalinfos", []);
            if (own.Length == 0)
                return kDungPalinfos_Own;
            var infos = new DungPalInfo[own.Length / 4];
            for (int i = 0; i < infos.Length; i++)
                infos[i] = new DungPalInfo { pal0 = own[i * 4], pal1 = own[i * 4 + 1], pal2 = own[i * 4 + 2], pal3 = own[i * 4 + 3] };
            return infos;
        }
    }

    private static readonly DungPalInfo[] kDungPalinfos_Own = {
        new DungPalInfo{ pal0=0, pal1=0, pal2=3, pal3=1 },
        new DungPalInfo{ pal0=2, pal1=0, pal2=3, pal3=1 },
        new DungPalInfo{ pal0=4, pal1=0, pal2=10, pal3=1 },
        new DungPalInfo{ pal0=6, pal1=0, pal2=1, pal3=7 },
        new DungPalInfo{ pal0=10, pal1=2, pal2=2, pal3=7 },
        new DungPalInfo{ pal0=4, pal1=4, pal2=3, pal3=10 },
        new DungPalInfo{ pal0=12, pal1=5, pal2=8, pal3=20 },
        new DungPalInfo{ pal0=14, pal1=0, pal2=3, pal3=10 },
        new DungPalInfo{ pal0=2, pal1=0, pal2=15, pal3=20 },
        new DungPalInfo{ pal0=10, pal1=2, pal2=0, pal3=7 },
        new DungPalInfo{ pal0=2, pal1=0, pal2=15, pal3=12 },
        new DungPalInfo{ pal0=6, pal1=0, pal2=6, pal3=7 },
        new DungPalInfo{ pal0=0, pal1=0, pal2=14, pal3=18 },
        new DungPalInfo{ pal0=18, pal1=5, pal2=5, pal3=11 },
        new DungPalInfo{ pal0=18, pal1=0, pal2=2, pal3=12 },
        new DungPalInfo{ pal0=16, pal1=5, pal2=10, pal3=7 },
        new DungPalInfo{ pal0=16, pal1=0, pal2=16, pal3=12 },
        new DungPalInfo{ pal0=22, pal1=7, pal2=2, pal3=7 },
        new DungPalInfo{ pal0=22, pal1=0, pal2=7, pal3=15 },
        new DungPalInfo{ pal0=8, pal1=0, pal2=4, pal3=12 },
        new DungPalInfo{ pal0=8, pal1=0, pal2=4, pal3=9 },
        new DungPalInfo{ pal0=4, pal1=0, pal2=3, pal3=1 },
        new DungPalInfo{ pal0=20, pal1=0, pal2=4, pal3=4 },
        new DungPalInfo{ pal0=20, pal1=0, pal2=20, pal3=12 },
        new DungPalInfo{ pal0=24, pal1=5, pal2=7, pal3=11 },
        new DungPalInfo{ pal0=24, pal1=6, pal2=16, pal3=12 },
        new DungPalInfo{ pal0=26, pal1=5, pal2=8, pal3=20 },
        new DungPalInfo{ pal0=26, pal1=2, pal2=0, pal3=7 },
        new DungPalInfo{ pal0=6, pal1=0, pal2=3, pal3=10 },
        new DungPalInfo{ pal0=28, pal1=0, pal2=3, pal3=1 },
        new DungPalInfo{ pal0=30, pal1=0, pal2=11, pal3=17 },
        new DungPalInfo{ pal0=4, pal1=0, pal2=11, pal3=17 },
        new DungPalInfo{ pal0=14, pal1=0, pal2=0, pal3=2 },
        new DungPalInfo{ pal0=32, pal1=8, pal2=19, pal3=13 },
        new DungPalInfo{ pal0=10, pal1=0, pal2=3, pal3=10 },
        new DungPalInfo{ pal0=20, pal1=0, pal2=4, pal3=4 },
        new DungPalInfo{ pal0=26, pal1=2, pal2=2, pal3=7 },
        new DungPalInfo{ pal0=26, pal1=10, pal2=0, pal3=0 },
        new DungPalInfo{ pal0=0, pal1=0, pal2=3, pal3=2 },
        new DungPalInfo{ pal0=14, pal1=0, pal2=3, pal3=7 },
        new DungPalInfo{ pal0=26, pal1=5, pal2=5, pal3=11 },
    };

    private static readonly ushort[] kUpperBitmasks_local = ZeldaRtl.kUpperBitmasks;

    // Port: a mod's room (RoomStore.AllDoors) keeps the state of all its 16 door slots, each its own bit of
    // dung_door_opened, where the game folds them on 8 (k & 7) and starts the 5th to 8th open. A door through a wall
    // inside a room has two faces: the game draws the other one itself in slot k | 8 (RoomDraw_NormalRangedDoors_*,
    // RoomDraw_HighRangeDoor_*) and opens both together (DoorDoorStep1_*: k ^ 8); in a mod's room the other face takes
    // the next free slot after the room's doors (DoorSlots.Twin), the two sharing the bit of the door's own slot. The
    // game's rooms stay as the C. A mod's room holds DoorSlots.Max door objects (the game's 16: slots 16+ are
    // DoorSlots'): its doors and the other faces of its inner ones.

    // A door bit's state (kUpperBitmasks index; 16+: DoorSlots' high bits, a mod's room only).
    private static bool DoorInclOpen(int b) => b < 16 ? (dung_door_opened_incl_adjacent & kUpperBitmasks_local[b]) != 0 : (DoorSlots.HiIncl >> b & 1) != 0;
    private static void SetDoorIncl(int b) { if (b < 16) dung_door_opened_incl_adjacent |= kUpperBitmasks_local[b]; else DoorSlots.HiIncl |= 1UL << b; }
    private static void ClearDoorIncl(int b) { if (b < 16) dung_door_opened_incl_adjacent &= (ushort)~kUpperBitmasks_local[b]; else DoorSlots.HiIncl &= ~(1UL << b); }
    private static void SetDoorOpened(int b) { if (b < 16) dung_door_opened |= kUpperBitmasks_local[b]; else DoorSlots.HiOpened |= 1UL << b; }
    private static bool AdjacentOpen(int b) => b < 16 ? (adjacent_doors_flags & kUpperBitmasks_local[b]) != 0 : (DoorSlots.HiAdjacent >> b & 1) != 0;
    private static void SetAdjacentOpen(int b) { if (b < 16) adjacent_doors_flags |= kUpperBitmasks_local[b]; else DoorSlots.HiAdjacent |= 1UL << b; }
    private static ushort GetAdjacentDoor(int i) => i < 16 ? adjacent_doors[i] : DoorSlots.GetAdjacent(i);
    private static void SetAdjacentDoor(int i, ushort v) { if (i < 16) adjacent_doors[i] = v; else DoorSlots.SetAdjacent(i, v); }

    /// <summary>The door slot whose locked tile attribute (0xF0 + slot) is at a tile: a mod's room's 16+ too.</summary>
    private static int DoorSlotAt(int pos, int attr) => DoorSlots.SlotAt(pos, attr);

    // A locked door's two rows of attributes (0xF0 + slot, a slot 16+ remembered at its tiles).
    private static void WriteLockedDoorAttr(int j, int k)
    {
        ushort attr = (ushort)((0xf0 + (k & 15)) * 0x101);
        WriteAttr2(j + XY(1, 1), attr);
        WriteAttr2(j + XY(1, 2), attr);
        if (RoomStore.AllDoors(dungeon_room_index))
            foreach (int p in new[] { j + XY(1, 1), j + XY(1, 1) + 1, j + XY(1, 2), j + XY(1, 2) + 1 })
                DoorSlots.AttrWritten(p, k);
    }

    /// <summary>The bit (kUpperBitmasks index) of a door slot: <paramref name="gameBit"/> in the game's rooms.</summary>
    private static int DoorBit(int slot, int gameBit)
    {
        if (!RoomStore.AllDoors(dungeon_room_index)) return gameBit;
        int t = DoorSlots.Twin[slot];
        return t >= 0 && t < slot ? t : slot;
    }

    /// <summary>The other face of a door through an inner wall: slot ^ 8 in the game's rooms; -1 when none.</summary>
    private static int DoorTwin(int slot) => !RoomStore.AllDoors(dungeon_room_index) ? slot ^ 8 : DoorSlots.Twin[slot];

    /// <summary>The door index (x2) the other face of the door being drawn takes: the game's k | 8, a mod's room's
    /// next free slot (kept for the room: drawn again, the same).</summary>
    private static ushort TwinDoorIdx(ushort idx)
    {
        if (!RoomStore.AllDoors(dungeon_room_index)) return (ushort)(idx | 0x10);
        int k = idx >> 1;
        if (DoorSlots.Twin[k] < 0)
        {
            if (DoorSlots.NextTwin >= DoorSlots.Max) return (ushort)(idx | 0x10);   // no slot left: the game's
            DoorSlots.Twin[k] = DoorSlots.NextTwin;
            DoorSlots.Twin[DoorSlots.NextTwin++] = k;
        }
        return (ushort)(DoorSlots.Twin[k] * 2);
    }

    // ========== Utility ==========
    private static int XY(int x, int y) => y * 64 + x;

    // ========== Module Entry Points ==========

    public static void Module_PreDungeon()
    {
        if (!GameCode.Has(CodeDifference.DungeonLoadKeepsSounds))
        {
            sound_effect_ambient = 5;
            sound_effect_1 = 0;
        }
        dungeon_room_index = 0;
        dungeon_room_index_prev = 0;
        dung_savegame_state_bits = 0;

        for (int i = 0; i < 6; i++)
            Set_agahnim_pal_setting(i, 0);

        Dungeon_LoadEntrance();
        RoomFrame.AfterEntrance();   // port: in by a mod's portal: Link at its arrival point, the view for him
        byte d = (byte)cur_palace_index_x2;
        link_num_keys = DungeonStore.IsMod(d) ? DungeonStore.GetKeys(d)   // port: a mod's dungeon
                      : (d != 0xff) ? Get_link_keys_earned_per_dungeon(d == 2 ? 0 : (d >> 1)) : GameHost.KeysOutsideDungeons;
        Hud.Rebuild();
        dung_num_lit_torches = 0;
        hdr_dungeon_dark_with_lantern = 0;
        Dungeon_LoadAndDrawRoom();
        Dungeon_LoadCustomTileAttr();

        LoadGfx.DecompressAnimatedDungeonTiles(kDungAnimatedTiles[main_tile_theme_index]);
        Dungeon_LoadAttributeTable();
        misc_sprites_graphics_index = 10;
        LoadGfx.InitializeTilesets();
        palette_sp6r_indoors = 10;
        LoadGfx.Dungeon_LoadPalettes();
        if ((link_is_bunny_mirror | link_is_bunny) != 0)
            LoadGfx.LoadGearPalettes_bunny();

        dung_loade_bgoffs_h_copy = (ushort)((dungeon_room_index & 0xf) << 9);
        dung_loade_bgoffs_v_copy = swap16((ushort)((RoomStore.Grid(dungeon_room_index) & 0xff0) >> 3));   // port: Grid

        if (RoomStore.Here == 0x104 && ((sram_progress_flags & 0x10) != 0 || !GameHost.StoryAnswer(GameHost.kStoryIntro, true)))   // port: no intro (mods): the house lit
            { g_ram[0xC005] = 0; g_ram[0xC006] = 0; }  // WORD(dung_want_lights_out) = 0

        SetAndSaveVisitedQuadrantFlags();
        CGWSEL_copy = 2;
        CGADSUB_copy = 0xb3;

        byte x = dung_num_lit_torches;
        if (dung_want_lights_out == 0)
        {
            x = 3;
            CGADSUB_copy = dung_hdr_bg2_properties == 7 ? (byte)0x32 :
                dung_hdr_bg2_properties == 4 ? (byte)0x62 : (byte)0x20;
        }
        overworld_fixed_color_plusminus = RoomDarkness(x);
        Dungeon_ApproachFixedColor_variable(overworld_fixed_color_plusminus);
        g_ram[0xC007] = 0x1f; // BYTE(palette_filter_countdown)
        mosaic_target_level = 0;
        g_ram[0xC009] = 2; // BYTE(darkening_or_lightening_screen)
        overworld_palette_aux_or_main = 0;
        link_speed_modifier = 0;
        button_mask_b_y = 0;
        button_b_frames = 0;
        Dungeon_ResetTorchBackgroundAndPlayer();
        Link_CheckBunnyStatus();
        ResetThenCacheRoomEntryProperties();
        if (follower_indicator == 13)
        {
            follower_indicator = 0;
            super_bomb_indicator_unk2 = 0;
            Hud.Hud_RemoveSuperBombIndicator();
        }
        BGMODE_copy = 9;
        Tagalong.Follower_Initialize();
        Sprite.Sprite_ResetAll();
        Sprite.Dungeon_ResetSprites();
        byte_7E02F0 = 0;
        flag_skip_call_tag_routines++;
        if (GameHost.StoryAnswer(GameHost.kStoryIntro, sram_progress_indicator == 0 && (sram_progress_flags & 0x10) == 0))
        {
            COLDATA_copy0 = VersionTables.Byte("kIntroNightTint_Red", 0x30);   // (a PAL version's own)
            COLDATA_copy1 = VersionTables.Byte("kIntroNightTint_Green", 0x50);
            COLDATA_copy2 = 0x80;
            dung_want_lights_out = 0;
            dung_want_lights_out_copy = 0;
            Player.Link_TuckIntoBed();
        }
        saved_module_for_menu = 7;
        main_module_index = 7;
        submodule_index = 15;
        Dungeon_LoadSongBankIfNeeded();
        Module_PreDungeon_setAmbientSfx();
    }

    public static void Module_PreDungeon_setAmbientSfx()
    {
        if (GameHost.StoryAnswer(GameHost.kStoryRain, GameHost.Story.WorldStep() < 2))
        {
            sound_effect_ambient = 5;
            if (dung_cur_floor < 0x80 && RoomStore.Here != 2 && RoomStore.Here != 18)
                sound_effect_ambient = 3;
        }
    }

    private static ushort swap16(ushort v) => (ushort)((v >> 8) | (v << 8));

    public static void Module07_Dungeon()
    {
        if (RoomFrame.Run()) return;   // port: a mod's room: a portal walked through (the screen fades, the next room)
        Dungeon_HandleLayerEffect();
        DungBigRoom.Update();   // port: a mod's big room: its parts come in, the current room follows Link

        int sub = submodule_index;
        switch (sub)
        {
            case 0: Module07_00_PlayerControl(); break;
            case 1: Module07_01_SubtileTransition(); break;
            case 2: Module07_02_SupertileTransition(); break;
            case 3: Module07_03_OverlayChange(); break;
            case 4: Module07_04_UnlockDoor(); break;
            case 5: Module07_05_ControlShutters(); break;
            case 6: Module07_06_FatInterRoomStairs(); break;
            case 7: Module07_07_FallingTransition(); break;
            case 8: Module07_08_NorthIntraRoomStairs(); break;
            case 9: Module07_09_OpenCrackedDoor(); break;
            case 10: Module07_0A_ChangeBrightness(); break;
            case 11: Module07_0B_DrainSwampPool(); break;
            case 12: Module07_0C_FloodSwampWater(); break;
            case 13: Module07_0D_FloodDam(); break;
            case 14: Module07_0E_SpiralStairs(); break;
            case 15: Module07_0F_LandingWipe(); break;
            case 16: Module07_10_SouthIntraRoomStairs(); break;
            case 17: case 18: case 19: Module07_11_StraightInterroomStairs(); break;
            case 20: Module07_14_RecoverFromFall(); break;
            case 21: Module07_15_WarpPad(); break;
            case 22: Module07_16_UpdatePegs(); break;
            case 23: Module07_17_PressurePlate(); break;
            case 24: Module07_18_RescuedMaiden(); break;
            case 25: Module07_19_MirrorFade(); break;
            case 26: Module07_1A_RoomDraw_OpenTriforceDoor_bounce(); break;
        }

        if ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0 && main_module_index != 7)
            goto skip;

        dung_misc_objs_index = 0;
        Dungeon_PushBlock_Handler();
        if (submodule_index != 0) goto skip;
        LoadGfx.Graphics_LoadChrHalfSlot();
        Dungeon_HandleCamera();
        if (submodule_index != 0) goto skip;
        Dungeon_HandleRoomTags();
        if (submodule_index != 0) goto skip;
        Dungeon_ProcessTorchesAndDoors();
        DungBigRoom.RunOtherParts();   // port: a mod's big room: its other parts' torch timers and room tags
        if (dung_unk_blast_walls_2 != 0)
            Dungeon_ClearAwayExplodingWall();
        if (is_standing_in_doorway == 0)
            Dungeon_TryScreenEdgeTransition();
    skip:
        OrientLampLightCone();

        int bg2x = BG2HOFS_copy2;
        int bg2y = BG2VOFS_copy2;
        int bg1x = BG1HOFS_copy2;
        int bg1y = BG1VOFS_copy2;

        BG2HOFS_copy2 = BG2HOFS_copy = (ushort)(bg2x + bg1_x_offset);
        BG2VOFS_copy2 = BG2VOFS_copy = (ushort)(bg2y + bg1_y_offset);
        BG1HOFS_copy2 = BG1HOFS_copy = (ushort)(bg1x + bg1_x_offset);
        BG1VOFS_copy2 = BG1VOFS_copy = (ushort)(bg1y + bg1_y_offset);

        if (dung_hdr_collision_2_mirror != 0)
        {
            BG1HOFS_copy2 = BG1HOFS_copy = (ushort)(BG2HOFS_copy2 + dung_floor_x_offs);
            BG1VOFS_copy2 = BG1VOFS_copy = (ushort)(BG2VOFS_copy2 + dung_floor_y_offs);
            bg1x = BG1HOFS_copy2;
            bg1y = BG1VOFS_copy2;
        }

        Sprite_Dungeon_DrawAllPushBlocks();
        Sprite.Sprite_Main();

        BG2HOFS_copy2 = (ushort)bg2x;
        BG2VOFS_copy2 = (ushort)bg2y;
        BG1HOFS_copy2 = (ushort)bg1x;
        BG1VOFS_copy2 = (ushort)bg1y;

        PlayerOam.LinkOam_Main();
        if (Partners.EachPlays) Partners.DrawOthers(PlayerOam.DrawPartner);   // port
        Hud.RefillLogic();
        Hud.Hud_FloorIndicator();
    }

    // C: overworld.c:576-599
    // C: overworld.c:576-599
    // C: dungeon.c:7794 - Full falling entrance state machine
    public static void Module11_DungeonFallingEntrance()
    {
        switch (subsubmodule_index)
        {
            case 0:
                if (Assets.GetAssetU8(Assets.kEntranceData_musicTrack_idx, RoomStore.Entrance) != 3 || !GameHost.StoryAnswer(GameHost.kStoryRain, GameHost.Story.WorldStep() < 2))
                    music_control = 0xf1;
                ResetTransitionPropsAndAdvance_ResetInterface();
                break;
            case 1:
                if ((frame_counter & 1) == 0)
                    LoadGfx.ApplyPaletteFilter_bounce();
                break;
            case 2:
                Module11_02_LoadEntrance();
                break;
            case 3:
                DungeonTransition_LoadSpriteGFX();
                break;
            case 4:
                INIDISP_copy = (byte)((INIDISP_copy + 1) & 0xf);
                if (INIDISP_copy == 15)
                    subsubmodule_index++;
                goto case 5;
            case 5:
                Player.HandleDungeonLandingFromPit();
                if (submodule_index != 0)
                    return;
                main_module_index = 7;
                flag_skip_call_tag_routines++;
                Dungeon_PlayBlipAndCacheQuadrantVisits();
                ResetThenCacheRoomEntryProperties();
                music_control = queued_music_control;
                last_music_control = music_unk1;
                break;
        }
    }

    // C: dungeon.c:7829 - Load entrance during pit fall
    private static void Module11_02_LoadEntrance()
    {
        LoadGfx.EnableForceBlank();
        CGWSEL_copy = 2;
        Dungeon_LoadEntrance();

        byte dung = (byte)cur_palace_index_x2;
        link_num_keys = DungeonStore.IsMod(dung) ? DungeonStore.GetKeys(dung)   // port: a mod's dungeon
                      : (byte)(dung != 255 ? Get_link_keys_earned_per_dungeon((dung == 2 ? 0 : dung) >> 1) : GameHost.KeysOutsideDungeons);
        Hud.Hud_Rebuild();
        link_this_controls_sprite_oam = 4;
        player_near_pit_state = 3;
        link_visibility_status = 12;
        link_speed_modifier = 16;

        byte yOff = (byte)(link_y_coord - BG2VOFS_copy2);
        link_state_bits = 0;
        link_picking_throw_state = 0;
        some_animation_timer = 0;
        dungeon_room_index_prev = dungeon_room_index;
        Ram.Set_tiledetect_which_y_pos(0, link_y_coord);
        link_y_coord = (ushort)(link_y_coord - (yOff + 16));

        byte bak = (byte)subsubmodule_index;
        dung_num_lit_torches = 0;
        hdr_dungeon_dark_with_lantern = 0;
        Dungeon_LoadAndDrawRoom();
        Dungeon_LoadCustomTileAttr();
        LoadGfx.DecompressAnimatedDungeonTiles(kDungAnimatedTiles[main_tile_theme_index]);
        Dungeon_LoadAttributeTable();
        subsubmodule_index = (byte)(bak + 1);
        misc_sprites_graphics_index = 10;
        LoadGfx.InitializeTilesets();
        palette_sp6r_indoors = 10;
        LoadGfx.Dungeon_LoadPalettes();
        Hud.Hud_RestoreTorchBackground();
        button_mask_b_y = 0;
        button_b_frames = 0;
        Dungeon_ResetTorchBackgroundAndPlayer();
        if (link_is_bunny_mirror != 0)
            LoadGfx.LoadGearPalettes_bunny();
        HDMAEN_copy = 0x80;
        Hud.RefillLogic();
        Module_PreDungeon_setAmbientSfx();
        submodule_index = 7;
        Dungeon_LoadSongBankIfNeeded();
    }

    // C: messaging.c:598 - Full game over sequence
    public static void Module12_GameOver()
    {
        Messaging.Module12_GameOver();
    }

    // C: ending.c:262 - Full Ganon emerges cutscene
    public static void Module18_GanonEmerges()
    {
        Ending.Module18_GanonEmerges();
    }
    // ========== Save/Misc ==========
    public static void PrepareDungeonExitFromBossFight()
    {
        SavePalaceDeaths();
        SaveDungeonKeys();
        dung_savegame_state_bits |= 0x8000;
        Dungeon_FlagRoomData_Quadrants();

        int j = -1;
        for (int ii = 0; ii < kDungeonExit_From.Length; ii++)
        {
            if (RoomStore.RoomByte(dungeon_room_index, kDungeonExit_From[ii])) { j = ii; break; }
        }
        if (j < 0) return;
        g_ram[0xA0] = kDungeonExit_To[j]; // BYTE(dungeon_room_index)
        if (RoomStore.RoomByte(dungeon_room_index, 0x20))
        {
            if (GameHost.Story.GameWritesEvent(GameHost.kEvAgahnimBeaten))   // port: story event (mods)
            {
                sram_progress_indicator = 3;
                if (ParallelWorlds.On) link_item_moon_pearl = 1;   // 00:F974, in the place of the area's mark
                else Set_save_ow_event_info(2, (byte)(Get_save_ow_event_info(2) | 0x20));
            }
            savegame_is_darkworld ^= 0x40;
            Overworld.Sprite_LoadGraphicsProperties_light_world_only();
            Ancilla.Ancilla_TerminateSelectInteractives(0);
            link_disable_sprite_damage = 0;
            button_b_frames = 0;
            button_mask_b_y = 0;
            link_force_hold_sword_up = 0;
            flag_is_link_immobilized = 1;
            saved_module_for_menu = 8;
            main_module_index = 21;
            submodule_index = 0;
            subsubmodule_index = 0;
        }
        else if (RoomStore.RoomByte(dungeon_room_index, 0xd))
        {
            main_module_index = 24;
            submodule_index = 0;
            overworld_map_state = 0;
            CGADSUB_copy = 0x20;
        }
        else
        {
            if (j >= 3)
            {
                music_control = 0xf1;
                music_unk1 = 0xf1;
                main_module_index = 22;
            }
            else
            {
                main_module_index = 19;
            }
            saved_module_for_menu = 8;
            submodule_index = 0;
            subsubmodule_index = 0;
        }
    }

    public static void SavePalaceDeaths()
    {
        int j = (byte)cur_palace_index_x2;
        Set_deaths_per_palace(j >> 1, death_save_counter);
        if (j != 8)
            death_save_counter = 0;
    }

    // Port: the current dungeon's big key, a mod's dungeon's from DungeonStore.
    private static bool HasBigKey() => DungeonStore.IsMod(cur_palace_index_x2) ? DungeonStore.Has(cur_palace_index_x2, DungeonStore.BigKey)
                                     : (link_bigkey & kUpperBitmasks_local[cur_palace_index_x2 >> 1]) != 0;

    public static void SaveDungeonKeys()
    {
        byte idx = (byte)cur_palace_index_x2;
        if (idx == 0xff) return;
        if (DungeonStore.IsMod(idx)) { DungeonStore.SetKeys(idx, link_num_keys); return; }   // port: a mod's dungeon
        if (idx == 2) idx = 0;
        Set_link_keys_earned_per_dungeon(idx >> 1, link_num_keys);
    }

    public static void Mirror_SaveRoomData()
    {
        if (cur_palace_index_x2 == 0xff)
        {
            sound_effect_1 = 60;
            return;
        }
        submodule_index = 25;
        subsubmodule_index = 0;
        sound_effect_1 = 51;
        Dungeon_FlagRoomData_Quadrants();
        SaveDungeonKeys();
    }

    // C: dungeon.c:8007-8015
    public static void Dung_HandleExitToOverworld()
    {
        SaveDungeonKeys();
        SaveQuadrantsToSram();
        saved_module_for_menu = 8;
        main_module_index = 15;
        submodule_index = 0;
        subsubmodule_index = 0;
        Dungeon_ResetTorchBackgroundAndPlayerInner();
    }

    // ========== Adjustment functions ==========
    public static void Dungeon_AdjustAfterSpiralStairs()
    {
        int xd = ((dungeon_room_index & 0xf) - (dungeon_room_index_prev & 0xf)) * 0x200;
        link_x_coord = (ushort)(link_x_coord + xd);
        BG2HOFS_copy2 = (ushort)(BG2HOFS_copy2 + xd);
        var rbx = room_bounds_x;
        rbx.a1 = (ushort)(rbx.a1 + xd);
        rbx.b1 = (ushort)(rbx.b1 + xd);
        rbx.a0 = (ushort)(rbx.a0 + xd);
        rbx.b0 = (ushort)(rbx.b0 + xd);
        room_bounds_x = rbx;

        int yd = (((dungeon_room_index & 0xf0) >> 4) - ((dungeon_room_index_prev & 0xf0) >> 4)) * 0x200;
        if (!RoomStore.IsGameRoom(dungeon_room_index))
        {
            // port: a mod's room: from the 512-pixel page Link is on to the room's place (RoomStore.Grid); the game sets
            // only BYTE(dungeon_room_index_prev), so its high byte (the bank of a mod's id) may be an older room's
            yd = (RoomStore.Grid(dungeon_room_index) >> 4) * 0x200 - ((link_y_coord + 8) & ~0x1ff);
        }
        else if (!RoomStore.IsGameRoom(dungeon_room_index_prev))
            yd = ((RoomStore.Grid(dungeon_room_index) >> 4) - (RoomStore.Grid(dungeon_room_index_prev) >> 4)) * 0x200;   // port: a mod's stairs to another bank
        link_y_coord = (ushort)(link_y_coord + yd);
        BG2VOFS_copy2 = (ushort)(BG2VOFS_copy2 + yd);
        var rby = room_bounds_y;
        rby.a1 = (ushort)(rby.a1 + yd);
        rby.b1 = (ushort)(rby.b1 + yd);
        rby.a0 = (ushort)(rby.a0 + yd);
        rby.b0 = (ushort)(rby.b0 + yd);
        room_bounds_y = rby;
    }

    public static void Dungeon_AdjustForTeleportDoors(byte room, byte flag)
    {
        dungeon_room_index2 = room;
        dungeon_room_index_prev = room;
        // Port: a mod's room is somewhere in its own bank of the grid (row = room >> 4).
        int row2 = (room & 0xf0) >> 3;
        if (!RoomStore.IsGameRoom(dungeon_room_index))
        {
            dungeon_room_index2 = dungeon_room_index_prev = (ushort)(dungeon_room_index & 0xff00 | room);
            row2 = (RoomStore.Grid(dungeon_room_index2) & 0xff0) >> 3;
        }

        int xx = (room & 0xf) * 2 - (link_x_coord >> 8) + flag;
        link_x_coord = (ushort)(link_x_coord + (xx << 8));
        BG2HOFS_copy2 = (ushort)(BG2HOFS_copy2 + (xx << 8));
        var rbx = room_bounds_x;
        rbx.a1 = (ushort)(rbx.a1 + (xx << 8));
        rbx.b1 = (ushort)(rbx.b1 + (xx << 8));
        rbx.a0 = (ushort)(rbx.a0 + (xx << 8));
        rbx.b0 = (ushort)(rbx.b0 + (xx << 8));
        room_bounds_x = rbx;

        int yy = row2 - (link_y_coord >> 8);
        link_y_coord = (ushort)(link_y_coord + (yy << 8));
        BG2VOFS_copy2 = (ushort)(BG2VOFS_copy2 + (yy << 8));
        var rby = room_bounds_y;
        rby.a1 = (ushort)(rby.a1 + (yy << 8));
        rby.b1 = (ushort)(rby.b1 + (yy << 8));
        rby.a0 = (ushort)(rby.a0 + (yy << 8));
        rby.b0 = (ushort)(rby.b0 + (yy << 8));
        room_bounds_y = rby;

        for (int i = 0; i < 20; i++)
            Set_tagalong_y_hi(i, (byte)(link_y_coord >> 8));
    }

    public static void Dungeon_AdjustForRoomLayout()
    {
        Dungeon_AdjustQuadrant();
        quadrant_fullsize_x = (byte)((dung_blastwall_flag_x != 0 || (kLayoutQuadrantFlags[composite_of_layout_and_quadrant] & (link_quadrant_x != 0 ? 2 : 1)) == 0) ? 2 : 0);
        quadrant_fullsize_y = (byte)((dung_blastwall_flag_y != 0 || (kLayoutQuadrantFlags[composite_of_layout_and_quadrant] & (link_quadrant_y != 0 ? 8 : 4)) == 0) ? 2 : 0);
        if ((byte)dung_unk2 != 0)
            quadrant_fullsize_x = (byte)dung_unk2;
        if ((byte)(dung_unk2 >> 8) != 0)
            quadrant_fullsize_y = (byte)(dung_unk2 >> 8);
    }

    // ========== Query functions ==========
    public static ushort Dungeon_GetTeleMsg(int room)
    {
        return RoomStore.Telepathy(room);   // port: kDungeonRoomTeleMsg, or a mod's room
    }

    public static bool Dungeon_IsPitThatHurtsPlayer()
    {
        for (int i = (int)Assets.GetAssetSize(Assets.kDungeonPitsHurtPlayer_idx) / 2 - 1; i >= 0; i--)
        {
            if (Assets.GetAssetU16(Assets.kDungeonPitsHurtPlayer_idx, i) == dungeon_room_index)
                return true;
        }
        return false;
    }

    public static DungPalInfo GetDungPalInfo(int idx)
    {
        return kDungPalinfos[idx];
    }
}
