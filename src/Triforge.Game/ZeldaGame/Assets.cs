using System;
using System.IO;

namespace Triforge.ZeldaGame;

public static class Assets
{
    public const int kNumberOfAssets = 165;
    public static byte[][] g_asset_ptrs = new byte[kNumberOfAssets][];
    public static int[] g_asset_offsets = new int[kNumberOfAssets];
    public static uint[] g_asset_sizes = new uint[kNumberOfAssets];

    private static readonly byte[] kAssetsSig = {
        90, 101, 108, 100, 97, 51, 95, 118, 48, 32, 32, 32, 32, 32, 10, 0,
        27, 174, 233, 45, 74, 174, 252, 50, 49, 27, 153, 197, 27, 43, 216, 197,
        132, 101, 173, 169, 36, 108, 15, 155, 176, 169, 57, 131, 174, 101, 51, 207
    };

    // Raw asset data kept alive for pointer references
    private static byte[] _assetData;

    public static void LoadAssets(string assetsPath = "zelda3_assets.dat", string romPath = "zelda3.sfc")
    {
        byte[] data = null;

        if (File.Exists(assetsPath))
        {
            data = File.ReadAllBytes(assetsPath);
        }
        else
        {
            string bpsPath = Path.ChangeExtension(assetsPath, ".bps");
            if (!File.Exists(bpsPath))
                TypeHelpers.Die("Failed to read zelda3_assets.dat. Please see the README for information about how you get this file.");

            byte[] bps = File.ReadAllBytes(bpsPath);
            if (!File.Exists(romPath))
                TypeHelpers.Die("Missing file: zelda3.sfc");

            byte[] bpsSrc = File.ReadAllBytes(romPath);
            data = Util.ApplyBps(bpsSrc, bps);
            if (data == null)
                TypeHelpers.Die("Unable to apply zelda3_assets.bps. Please make sure you got the right version of 'zelda3.sfc'");
        }

        _assetData = data;
        int length = data.Length;

        if (length < 16 + 32 + 32 + 8 + kNumberOfAssets * 4)
            TypeHelpers.Die("Invalid assets file");

        // Verify signature
        for (int i = 0; i < 48; i++)
        {
            if (data[i] != kAssetsSig[i])
                TypeHelpers.Die("Invalid assets file");
        }

        if (BitConverter.ToUInt32(data, 80) != kNumberOfAssets)
            TypeHelpers.Die("Invalid assets file");

        uint offset = 88 + (uint)kNumberOfAssets * 4 + BitConverter.ToUInt32(data, 84);

        for (int i = 0; i < kNumberOfAssets; i++)
        {
            uint size = BitConverter.ToUInt32(data, 88 + i * 4);
            offset = (offset + 3) & ~3u;
            if ((ulong)offset + size > (ulong)length)
                TypeHelpers.Die("Assets file corruption");
            g_asset_sizes[i] = size;
            g_asset_ptrs[i] = data;
            g_asset_offsets[i] = (int)offset;
            offset += size;
        }
        LinkHair.RememberOriginal();   // port: Link's own hair, before other graphics may replace his palettes
    }

    /// <summary>
    /// Gets a byte array span for the given asset index.
    /// </summary>
    public static byte[] GetAssetPtr(int index) => g_asset_ptrs[index];
    public static int GetAssetOffset(int index) => g_asset_offsets[index];
    public static uint GetAssetSize(int index) => g_asset_sizes[index];

    /// <summary>
    /// Gets a ushort value from an asset treated as uint16 array.
    /// </summary>
    public static ushort GetAssetU16(int assetIndex, int arrayIndex)
    {
        return BitConverter.ToUInt16(g_asset_ptrs[assetIndex], g_asset_offsets[assetIndex] + arrayIndex * 2);
    }

    /// <summary>
    /// Gets a byte value from an asset treated as uint8 array.
    /// </summary>
    public static byte GetAssetU8(int assetIndex, int arrayIndex)
    {
        return g_asset_ptrs[assetIndex][g_asset_offsets[assetIndex] + arrayIndex];
    }

    /// <summary>
    /// Gets a signed byte value from an asset.
    /// </summary>
    public static sbyte GetAssetI8(int assetIndex, int arrayIndex)
    {
        return (sbyte)g_asset_ptrs[assetIndex][g_asset_offsets[assetIndex] + arrayIndex];
    }

    /// <summary>
    /// Gets a signed short value from an asset.
    /// </summary>
    public static short GetAssetI16(int assetIndex, int arrayIndex)
    {
        return BitConverter.ToInt16(g_asset_ptrs[assetIndex], g_asset_offsets[assetIndex] + arrayIndex * 2);
    }

    public static MemBlk FindInAssetArray(int asset, int idx)
    {
        var blk = new MemBlk(g_asset_ptrs[asset], g_asset_offsets[asset], (int)g_asset_sizes[asset]);
        return TypeHelpers.FindIndexInMemblk(blk, idx);
    }

    // Asset index constants for named access
    public const int kSoundBank_intro_idx = 0;
    public const int kSoundBank_indoor_idx = 1;
    public const int kSoundBank_ending_idx = 2;
    public const int kDungeonRoom_idx = 3;
    public const int kDungeonRoomOffs_idx = 4;
    public const int kDungeonRoomDoorOffs_idx = 5;
    public const int kDungeonRoomHeaders_idx = 6;
    public const int kDungeonRoomHeadersOffs_idx = 7;
    public const int kDungeonRoomChests_idx = 8;
    public const int kDungeonRoomTeleMsg_idx = 9;
    public const int kDungeonPitsHurtPlayer_idx = 10;
    public const int kEntranceData_rooms_idx = 11;
    public const int kEntranceData_relativeCoords_idx = 12;
    public const int kEntranceData_scrollX_idx = 13;
    public const int kEntranceData_scrollY_idx = 14;
    public const int kEntranceData_playerX_idx = 15;
    public const int kEntranceData_playerY_idx = 16;
    public const int kEntranceData_cameraX_idx = 17;
    public const int kEntranceData_cameraY_idx = 18;
    public const int kEntranceData_blockset_idx = 19;
    public const int kEntranceData_floor_idx = 20;
    public const int kEntranceData_palace_idx = 21;
    public const int kEntranceData_doorwayOrientation_idx = 22;
    public const int kEntranceData_startingBg_idx = 23;
    public const int kEntranceData_quadrant1_idx = 24;
    public const int kEntranceData_quadrant2_idx = 25;
    public const int kEntranceData_doorSettings_idx = 26;
    public const int kEntranceData_musicTrack_idx = 27;
    public const int kStartingPoint_rooms_idx = 28;
    public const int kStartingPoint_relativeCoords_idx = 29;
    public const int kStartingPoint_scrollX_idx = 30;
    public const int kStartingPoint_scrollY_idx = 31;
    public const int kStartingPoint_playerX_idx = 32;
    public const int kStartingPoint_playerY_idx = 33;
    public const int kStartingPoint_cameraX_idx = 34;
    public const int kStartingPoint_cameraY_idx = 35;
    public const int kStartingPoint_blockset_idx = 36;
    public const int kStartingPoint_floor_idx = 37;
    public const int kStartingPoint_palace_idx = 38;
    public const int kStartingPoint_doorwayOrientation_idx = 39;
    public const int kStartingPoint_startingBg_idx = 40;
    public const int kStartingPoint_quadrant1_idx = 41;
    public const int kStartingPoint_quadrant2_idx = 42;
    public const int kStartingPoint_doorSettings_idx = 43;
    public const int kStartingPoint_entrance_idx = 44;
    public const int kStartingPoint_musicTrack_idx = 45;
    public const int kDungeonRoomDefault_idx = 46;
    public const int kDungeonRoomDefaultOffs_idx = 47;
    public const int kDungeonRoomOverlay_idx = 48;
    public const int kDungeonRoomOverlayOffs_idx = 49;
    public const int kDungeonSecrets_idx = 50;
    public const int kDungAttrsForTile_Offs_idx = 51;
    public const int kDungAttrsForTile_idx = 52;
    public const int kMovableBlockDataInit_idx = 53;
    public const int kTorchDataInit_idx = 54;
    public const int kTorchDataJunk_idx = 55;
    public const int kEnemyDamageData_idx = 56;
    public const int kLinkGraphics_idx = 57;
    public const int kDungeonSprites_idx = 58;
    public const int kDungeonSpriteOffs_idx = 59;
    public const int kMap32ToMap16_0_idx = 60;
    public const int kMap32ToMap16_1_idx = 61;
    public const int kMap32ToMap16_2_idx = 62;
    public const int kMap32ToMap16_3_idx = 63;
    public const int kSprGfx_idx = 64;
    public const int kBgGfx_idx = 65;
    public const int kOverworldMapGfx_idx = 66;
    public const int kLightOverworldTilemap_idx = 67;
    public const int kDarkOverworldTilemap_idx = 68;
    public const int kPredefinedTileData_idx = 69;
    public const int kMap16ToMap8_idx = 70;
    public const int kGeneratedWishPondItem_idx = 71;
    public const int kGeneratedBombosArr_idx = 72;
    public const int kGeneratedEndSequence15_idx = 73;
    public const int kEnding_Credits_Text_idx = 74;
    public const int kEnding_Credits_Offs_idx = 75;
    public const int kEnding_MapData_idx = 76;
    public const int kEnding0_Offs_idx = 77;
    public const int kEnding0_Data_idx = 78;
    public const int kPalette_DungBgMain_idx = 79;
    public const int kPalette_MainSpr_idx = 80;
    public const int kPalette_ArmorAndGloves_idx = 81;
    public const int kPalette_Sword_idx = 82;
    public const int kPalette_Shield_idx = 83;
    public const int kPalette_SpriteAux3_idx = 84;
    public const int kPalette_MiscSprite_Indoors_idx = 85;
    public const int kPalette_SpriteAux1_idx = 86;
    public const int kPalette_OverworldBgMain_idx = 87;
    public const int kPalette_OverworldBgAux12_idx = 88;
    public const int kPalette_OverworldBgAux3_idx = 89;
    public const int kPalette_PalaceMapBg_idx = 90;
    public const int kPalette_PalaceMapSpr_idx = 91;
    public const int kHudPalData_idx = 92;
    public const int kOverworldMapPaletteData_idx = 93;
    public const int kDialogue_idx = 94;
    public const int kDialogueFont_idx = 95;
    public const int kDialogueMap_idx = 96;
    public const int kDungMap_FloorLayout_idx = 97;
    public const int kDungMap_Tiles_idx = 98;
    public const int kBgTilemap_0_idx = 99;
    public const int kBgTilemap_1_idx = 100;
    public const int kBgTilemap_2_idx = 101;
    public const int kBgTilemap_3_idx = 102;
    public const int kBgTilemap_4_idx = 103;
    public const int kBgTilemap_5_idx = 104;
    public const int kOverworld_Hibytes_Comp_idx = 105;
    public const int kOverworld_Lobytes_Comp_idx = 106;
    public const int kOverworldMapIsSmall_idx = 107;
    public const int kOverworldAuxTileThemeIndexes_idx = 108;
    public const int kOverworldBgPalettes_idx = 109;
    public const int kOverworld_SignText_idx = 110;
    public const int kOwMusicSets_idx = 111;
    public const int kOwMusicSets2_idx = 112;
    public const int kBirdTravel_ScreenIndex_idx = 113;
    public const int kBirdTravel_Map16LoadSrcOff_idx = 114;
    public const int kBirdTravel_ScrollX_idx = 115;
    public const int kBirdTravel_ScrollY_idx = 116;
    public const int kBirdTravel_LinkXCoord_idx = 117;
    public const int kBirdTravel_LinkYCoord_idx = 118;
    public const int kBirdTravel_CameraXScroll_idx = 119;
    public const int kBirdTravel_CameraYScroll_idx = 120;
    public const int kBirdTravel_Unk1_idx = 121;
    public const int kBirdTravel_Unk3_idx = 122;
    public const int kWhirlpoolAreas_idx = 123;
    public const int kOverworld_Entrance_Area_idx = 124;
    public const int kOverworld_Entrance_Pos_idx = 125;
    public const int kOverworld_Entrance_Id_idx = 126;
    public const int kFallHole_Area_idx = 127;
    public const int kFallHole_Pos_idx = 128;
    public const int kFallHole_Entrances_idx = 129;
    public const int kExitData_ScreenIndex_idx = 130;
    public const int kExitDataRooms_idx = 131;
    public const int kExitData_Map16LoadSrcOff_idx = 132;
    public const int kExitData_ScrollX_idx = 133;
    public const int kExitData_ScrollY_idx = 134;
    public const int kExitData_XCoord_idx = 135;
    public const int kExitData_YCoord_idx = 136;
    public const int kExitData_CameraXScroll_idx = 137;
    public const int kExitData_CameraYScroll_idx = 138;
    public const int kExitData_NormalDoor_idx = 139;
    public const int kExitData_FancyDoor_idx = 140;
    public const int kExitData_Unk1_idx = 141;
    public const int kExitData_Unk3_idx = 142;
    public const int kSpExit_Top_idx = 143;
    public const int kSpExit_Bottom_idx = 144;
    public const int kSpExit_Left_idx = 145;
    public const int kSpExit_Right_idx = 146;
    public const int kSpExit_Tab4_idx = 147;
    public const int kSpExit_Tab5_idx = 148;
    public const int kSpExit_Tab6_idx = 149;
    public const int kSpExit_Tab7_idx = 150;
    public const int kSpExit_LeftEdgeOfMap_idx = 151;
    public const int kSpExit_Dir_idx = 152;
    public const int kSpExit_SprGfx_idx = 153;
    public const int kSpExit_AuxGfx_idx = 154;
    public const int kSpExit_PalBg_idx = 155;
    public const int kSpExit_PalSpr_idx = 156;
    public const int kOverworldSecrets_Offs_idx = 157;
    public const int kOverworldSecrets_idx = 158;
    public const int kOverworldSpriteOffs_idx = 159;
    public const int kOverworldSprites_idx = 160;
    public const int kOverworldSpriteGfx_idx = 161;
    public const int kOverworldSpritePalettes_idx = 162;
    public const int kMap8DataToTileAttr_idx = 163;
    public const int kSomeTileAttr_idx = 164;

    // Convenience methods for indexed assets
    public static MemBlk kSprGfx(int idx) => FindInAssetArray(kSprGfx_idx, idx);
    public static MemBlk kBgGfx(int idx) => FindInAssetArray(kBgGfx_idx, idx);
    public static MemBlk kDialogue(int idx) => FindInAssetArray(kDialogue_idx, idx);
    public static MemBlk kDialogueFont(int idx) => FindInAssetArray(kDialogueFont_idx, idx);
    public static MemBlk kDialogueMap(int idx) => FindInAssetArray(kDialogueMap_idx, idx);
    public static MemBlk kDungMap_FloorLayout(int idx) => FindInAssetArray(kDungMap_FloorLayout_idx, idx);
    public static MemBlk kDungMap_Tiles(int idx) => FindInAssetArray(kDungMap_Tiles_idx, idx);
    public static MemBlk kOverworld_Hibytes_Comp(int idx) => FindInAssetArray(kOverworld_Hibytes_Comp_idx, idx);
    public static MemBlk kOverworld_Lobytes_Comp(int idx) => FindInAssetArray(kOverworld_Lobytes_Comp_idx, idx);

    // Convenience properties for direct pointer assets
    public static int kPredefinedTileData_Offset => g_asset_offsets[kPredefinedTileData_idx];
    public static byte[] kPredefinedTileData_Ptr => g_asset_ptrs[kPredefinedTileData_idx];

    // Link graphics data
    private static byte[] _linkGraphics;
    public static byte[] kLinkGraphics => _linkGraphics;

    // C: main.c LoadLinkGraphics: the built-in sheet, or the one of a .zspr file (Die when it cannot be read).
    public static void LoadLinkGraphics(string path)
    {
        int offset = g_asset_offsets[kLinkGraphics_idx];
        int size = (int)g_asset_sizes[kLinkGraphics_idx];
        _linkGraphics = new byte[size];
        Array.Copy(g_asset_ptrs[kLinkGraphics_idx], offset, _linkGraphics, 0, size);
        if (!string.IsNullOrEmpty(path))
        {
            Console.Error.WriteLine($"Loading Link Graphics: {path}");
            byte[] file = File.Exists(path) ? File.ReadAllBytes(path) : null;
            if (file == null || !ParseLinkGraphics(file))
                TypeHelpers.Die("Unable to load file");
        }
    }

    // C: main.c ParseLinkGraphics: a .zspr file (Link sprite of the randomizer community): 0x7000 bytes of sheet,
    // then the four mail palettes (120 bytes) and the two glove colors (4 bytes) when present.
    public static bool ParseLinkGraphics(byte[] file)
    {
        if (file.Length < 27 || file[0] != 'Z' || file[1] != 'S' || file[2] != 'P' || file[3] != 'R')
            return false;
        uint pixel_offs = BitConverter.ToUInt32(file, 9);
        uint pixel_length = BitConverter.ToUInt16(file, 13);
        uint palette_offs = BitConverter.ToUInt32(file, 15);
        uint palette_length = BitConverter.ToUInt16(file, 19);
        if ((ulong)pixel_offs + pixel_length > (ulong)file.Length ||
            (ulong)palette_offs + palette_length > (ulong)file.Length ||
            pixel_length != 0x7000)
            return false;
        if (g_asset_sizes[kPalette_ArmorAndGloves_idx] != 150 || g_asset_sizes[kLinkGraphics_idx] != 0x7000)
            TypeHelpers.Die("ParseLinkGraphics: Invalid asset sizes");
        Array.Copy(file, pixel_offs, _linkGraphics, 0, 0x7000);
        if (palette_length >= 120)
            Array.Copy(file, palette_offs, g_asset_ptrs[kPalette_ArmorAndGloves_idx], g_asset_offsets[kPalette_ArmorAndGloves_idx], 120);
        if (palette_length >= 124)
        {
            LoadGfx.kGlovesColor[0] = BitConverter.ToUInt16(file, (int)palette_offs + 120);
            LoadGfx.kGlovesColor[1] = BitConverter.ToUInt16(file, (int)palette_offs + 122);
        }
        return true;
    }

    public static byte[] GetBgTilemap(int index)
    {
        int assetIdx = kBgTilemap_0_idx + index;
        if (assetIdx < 0 || assetIdx >= kNumberOfAssets || g_asset_ptrs[assetIdx] == null)
            return null;
        int offset = g_asset_offsets[assetIdx];
        int size = (int)g_asset_sizes[assetIdx];
        byte[] result = new byte[size];
        Array.Copy(g_asset_ptrs[assetIdx], offset, result, 0, size);
        return result;
    }

    public static byte[] GetLightOverworldTilemap()
    {
        if (g_asset_ptrs[kLightOverworldTilemap_idx] == null)
            return null;
        int offset = g_asset_offsets[kLightOverworldTilemap_idx];
        int size = (int)g_asset_sizes[kLightOverworldTilemap_idx];
        byte[] result = new byte[size];
        Array.Copy(g_asset_ptrs[kLightOverworldTilemap_idx], offset, result, 0, size);
        return result;
    }

    public static byte[] GetDarkOverworldTilemap()
    {
        if (g_asset_ptrs[kDarkOverworldTilemap_idx] == null)
            return null;
        int offset = g_asset_offsets[kDarkOverworldTilemap_idx];
        int size = (int)g_asset_sizes[kDarkOverworldTilemap_idx];
        byte[] result = new byte[size];
        Array.Copy(g_asset_ptrs[kDarkOverworldTilemap_idx], offset, result, 0, size);
        return result;
    }

    public static byte[] GetOverworldMapGfx()
    {
        if (g_asset_ptrs[kOverworldMapGfx_idx] == null)
            return null;
        int offset = g_asset_offsets[kOverworldMapGfx_idx];
        int size = (int)g_asset_sizes[kOverworldMapGfx_idx];
        byte[] result = new byte[size];
        Array.Copy(g_asset_ptrs[kOverworldMapGfx_idx], offset, result, 0, size);
        return result;
    }
}
