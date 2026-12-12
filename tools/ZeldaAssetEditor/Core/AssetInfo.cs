using System.Collections.Generic;
using System.Linq;

namespace ZeldaAssetEditor.Core
{
    public enum AssetType
    {
        SoundBank,
        DungeonData,
        EntranceData,
        StartingPoint,
        SpriteGfx,
        BgGfx,
        Palette,
        Tilemap,
        OverworldData,
        DialogueData,
        MapData,
        EndingData,
        ExitData,
        BirdTravel,
        WhirlpoolData,
        MiscData,
        LinkGraphics,
        EnemyData,
        OverworldSprites,
        OverworldSecrets
    }

    public enum AssetCategory
    {
        Audio,
        Dungeons,
        Entrances,
        Graphics,
        Palettes,
        Tilemaps,
        Overworld,
        Dialogue,
        Maps,
        Endings,
        Exits,
        Sprites,
        Misc
    }

    public class AssetInfo
    {
        public int Index { get; set; }
        public string Name { get; set; }
        public AssetType Type { get; set; }
        public AssetCategory Category { get; set; }
        public string Description { get; set; }
        public int Bpp { get; set; }
        public bool IsIndexed { get; set; }

        public AssetInfo(int index, string name, AssetType type, AssetCategory category,
            string description, int bpp = 0, bool isIndexed = false)
        {
            Index = index;
            Name = name;
            Type = type;
            Category = category;
            Description = description;
            Bpp = bpp;
            IsIndexed = isIndexed;
        }
    }

    public static class AssetDatabase
    {
        public static readonly AssetInfo[] AllAssets = new AssetInfo[]
        {
            // 0-2: Sound Banks
            new AssetInfo(0, "kSoundBank_intro", AssetType.SoundBank, AssetCategory.Audio,
                "Intro sequence sound bank"),
            new AssetInfo(1, "kSoundBank_indoor", AssetType.SoundBank, AssetCategory.Audio,
                "Indoor/dungeon sound bank"),
            new AssetInfo(2, "kSoundBank_ending", AssetType.SoundBank, AssetCategory.Audio,
                "Ending sequence sound bank"),

            // 3-10: Dungeon Room Data
            new AssetInfo(3, "kDungeonRoom", AssetType.DungeonData, AssetCategory.Dungeons,
                "Dungeon room tile data", isIndexed: true),
            new AssetInfo(4, "kDungeonRoomOffs", AssetType.DungeonData, AssetCategory.Dungeons,
                "Dungeon room data offsets"),
            new AssetInfo(5, "kDungeonRoomDoorOffs", AssetType.DungeonData, AssetCategory.Dungeons,
                "Dungeon room door offsets"),
            new AssetInfo(6, "kDungeonRoomHeaders", AssetType.DungeonData, AssetCategory.Dungeons,
                "Dungeon room header data", isIndexed: true),
            new AssetInfo(7, "kDungeonRoomHeadersOffs", AssetType.DungeonData, AssetCategory.Dungeons,
                "Dungeon room headers offsets"),
            new AssetInfo(8, "kDungeonRoomChests", AssetType.DungeonData, AssetCategory.Dungeons,
                "Dungeon room chest placement data"),
            new AssetInfo(9, "kDungeonRoomTeleMsg", AssetType.DungeonData, AssetCategory.Dungeons,
                "Dungeon room telepathy message data"),
            new AssetInfo(10, "kDungeonPitsHurtPlayer", AssetType.DungeonData, AssetCategory.Dungeons,
                "Dungeon pits that damage the player"),

            // 11-27: Entrance Data
            new AssetInfo(11, "kEntranceData_rooms", AssetType.EntranceData, AssetCategory.Entrances,
                "Entrance room IDs"),
            new AssetInfo(12, "kEntranceData_relativeCoords", AssetType.EntranceData, AssetCategory.Entrances,
                "Entrance relative coordinates"),
            new AssetInfo(13, "kEntranceData_scrollX", AssetType.EntranceData, AssetCategory.Entrances,
                "Entrance scroll X positions"),
            new AssetInfo(14, "kEntranceData_scrollY", AssetType.EntranceData, AssetCategory.Entrances,
                "Entrance scroll Y positions"),
            new AssetInfo(15, "kEntranceData_playerX", AssetType.EntranceData, AssetCategory.Entrances,
                "Entrance player X positions"),
            new AssetInfo(16, "kEntranceData_playerY", AssetType.EntranceData, AssetCategory.Entrances,
                "Entrance player Y positions"),
            new AssetInfo(17, "kEntranceData_cameraX", AssetType.EntranceData, AssetCategory.Entrances,
                "Entrance camera X positions"),
            new AssetInfo(18, "kEntranceData_cameraY", AssetType.EntranceData, AssetCategory.Entrances,
                "Entrance camera Y positions"),
            new AssetInfo(19, "kEntranceData_blockset", AssetType.EntranceData, AssetCategory.Entrances,
                "Entrance blockset indices"),
            new AssetInfo(20, "kEntranceData_floor", AssetType.EntranceData, AssetCategory.Entrances,
                "Entrance floor values"),
            new AssetInfo(21, "kEntranceData_palace", AssetType.EntranceData, AssetCategory.Entrances,
                "Entrance palace/dungeon IDs"),
            new AssetInfo(22, "kEntranceData_doorwayOrientation", AssetType.EntranceData, AssetCategory.Entrances,
                "Entrance doorway orientation flags"),
            new AssetInfo(23, "kEntranceData_startingBg", AssetType.EntranceData, AssetCategory.Entrances,
                "Entrance starting background values"),
            new AssetInfo(24, "kEntranceData_quadrant1", AssetType.EntranceData, AssetCategory.Entrances,
                "Entrance quadrant 1 data"),
            new AssetInfo(25, "kEntranceData_quadrant2", AssetType.EntranceData, AssetCategory.Entrances,
                "Entrance quadrant 2 data"),
            new AssetInfo(26, "kEntranceData_doorSettings", AssetType.EntranceData, AssetCategory.Entrances,
                "Entrance door settings"),
            new AssetInfo(27, "kEntranceData_musicTrack", AssetType.EntranceData, AssetCategory.Entrances,
                "Entrance music track indices"),

            // 28-45: Starting Point Data
            new AssetInfo(28, "kStartingPoint_rooms", AssetType.StartingPoint, AssetCategory.Entrances,
                "Starting point room IDs"),
            new AssetInfo(29, "kStartingPoint_relativeCoords", AssetType.StartingPoint, AssetCategory.Entrances,
                "Starting point relative coordinates"),
            new AssetInfo(30, "kStartingPoint_scrollX", AssetType.StartingPoint, AssetCategory.Entrances,
                "Starting point scroll X positions"),
            new AssetInfo(31, "kStartingPoint_scrollY", AssetType.StartingPoint, AssetCategory.Entrances,
                "Starting point scroll Y positions"),
            new AssetInfo(32, "kStartingPoint_playerX", AssetType.StartingPoint, AssetCategory.Entrances,
                "Starting point player X positions"),
            new AssetInfo(33, "kStartingPoint_playerY", AssetType.StartingPoint, AssetCategory.Entrances,
                "Starting point player Y positions"),
            new AssetInfo(34, "kStartingPoint_cameraX", AssetType.StartingPoint, AssetCategory.Entrances,
                "Starting point camera X positions"),
            new AssetInfo(35, "kStartingPoint_cameraY", AssetType.StartingPoint, AssetCategory.Entrances,
                "Starting point camera Y positions"),
            new AssetInfo(36, "kStartingPoint_blockset", AssetType.StartingPoint, AssetCategory.Entrances,
                "Starting point blockset indices"),
            new AssetInfo(37, "kStartingPoint_floor", AssetType.StartingPoint, AssetCategory.Entrances,
                "Starting point floor values"),
            new AssetInfo(38, "kStartingPoint_palace", AssetType.StartingPoint, AssetCategory.Entrances,
                "Starting point palace/dungeon IDs"),
            new AssetInfo(39, "kStartingPoint_doorwayOrientation", AssetType.StartingPoint, AssetCategory.Entrances,
                "Starting point doorway orientation flags"),
            new AssetInfo(40, "kStartingPoint_startingBg", AssetType.StartingPoint, AssetCategory.Entrances,
                "Starting point starting background values"),
            new AssetInfo(41, "kStartingPoint_quadrant1", AssetType.StartingPoint, AssetCategory.Entrances,
                "Starting point quadrant 1 data"),
            new AssetInfo(42, "kStartingPoint_quadrant2", AssetType.StartingPoint, AssetCategory.Entrances,
                "Starting point quadrant 2 data"),
            new AssetInfo(43, "kStartingPoint_doorSettings", AssetType.StartingPoint, AssetCategory.Entrances,
                "Starting point door settings"),
            new AssetInfo(44, "kStartingPoint_entrance", AssetType.StartingPoint, AssetCategory.Entrances,
                "Starting point entrance ID"),
            new AssetInfo(45, "kStartingPoint_musicTrack", AssetType.StartingPoint, AssetCategory.Entrances,
                "Starting point music track indices"),

            // 46-55: More Dungeon Data
            new AssetInfo(46, "kDungeonRoomDefault", AssetType.DungeonData, AssetCategory.Dungeons,
                "Default dungeon room data"),
            new AssetInfo(47, "kDungeonRoomDefaultOffs", AssetType.DungeonData, AssetCategory.Dungeons,
                "Default dungeon room data offsets"),
            new AssetInfo(48, "kDungeonRoomOverlay", AssetType.DungeonData, AssetCategory.Dungeons,
                "Dungeon room overlay data"),
            new AssetInfo(49, "kDungeonRoomOverlayOffs", AssetType.DungeonData, AssetCategory.Dungeons,
                "Dungeon room overlay offsets"),
            new AssetInfo(50, "kDungeonSecrets", AssetType.DungeonData, AssetCategory.Dungeons,
                "Dungeon secret locations and types"),
            new AssetInfo(51, "kDungAttrsForTile_Offs", AssetType.DungeonData, AssetCategory.Dungeons,
                "Dungeon tile attribute offsets"),
            new AssetInfo(52, "kDungAttrsForTile", AssetType.DungeonData, AssetCategory.Dungeons,
                "Dungeon tile attribute data"),
            new AssetInfo(53, "kMovableBlockDataInit", AssetType.DungeonData, AssetCategory.Dungeons,
                "Movable block initial position data"),
            new AssetInfo(54, "kTorchDataInit", AssetType.DungeonData, AssetCategory.Dungeons,
                "Torch initial state data"),
            new AssetInfo(55, "kTorchDataJunk", AssetType.DungeonData, AssetCategory.Dungeons,
                "Torch supplementary data"),

            // 56: Enemy Damage Data
            new AssetInfo(56, "kEnemyDamageData", AssetType.EnemyData, AssetCategory.Sprites,
                "Enemy damage class and resistance data"),

            // 57: Link Graphics
            new AssetInfo(57, "kLinkGraphics", AssetType.LinkGraphics, AssetCategory.Graphics,
                "Link sprite graphics data", bpp: 4),

            // 58-59: Dungeon Sprites
            new AssetInfo(58, "kDungeonSprites", AssetType.OverworldSprites, AssetCategory.Sprites,
                "Dungeon sprite placement data", isIndexed: true),
            new AssetInfo(59, "kDungeonSpriteOffs", AssetType.OverworldSprites, AssetCategory.Sprites,
                "Dungeon sprite data offsets"),

            // 60-63: Map32 to Map16
            new AssetInfo(60, "kMap32ToMap16_0", AssetType.MapData, AssetCategory.Maps,
                "Map32 to Map16 conversion table (part 0)"),
            new AssetInfo(61, "kMap32ToMap16_1", AssetType.MapData, AssetCategory.Maps,
                "Map32 to Map16 conversion table (part 1)"),
            new AssetInfo(62, "kMap32ToMap16_2", AssetType.MapData, AssetCategory.Maps,
                "Map32 to Map16 conversion table (part 2)"),
            new AssetInfo(63, "kMap32ToMap16_3", AssetType.MapData, AssetCategory.Maps,
                "Map32 to Map16 conversion table (part 3)"),

            // 64-66: Graphics
            new AssetInfo(64, "kSprGfx", AssetType.SpriteGfx, AssetCategory.Graphics,
                "Sprite graphics data (3bpp compressed)", bpp: 3, isIndexed: true),
            new AssetInfo(65, "kBgGfx", AssetType.BgGfx, AssetCategory.Graphics,
                "Background graphics data (2bpp compressed)", bpp: 2, isIndexed: true),
            new AssetInfo(66, "kOverworldMapGfx", AssetType.BgGfx, AssetCategory.Graphics,
                "Overworld map screen graphics"),

            // 67-69: Tilemaps
            new AssetInfo(67, "kLightOverworldTilemap", AssetType.Tilemap, AssetCategory.Tilemaps,
                "Light world overworld tilemap"),
            new AssetInfo(68, "kDarkOverworldTilemap", AssetType.Tilemap, AssetCategory.Tilemaps,
                "Dark world overworld tilemap"),
            new AssetInfo(69, "kPredefinedTileData", AssetType.Tilemap, AssetCategory.Tilemaps,
                "Predefined tile arrangement data"),

            // 70: Map16 to Map8
            new AssetInfo(70, "kMap16ToMap8", AssetType.MapData, AssetCategory.Maps,
                "Map16 to Map8 conversion table"),

            // 71-72: Misc Generated Data
            new AssetInfo(71, "kGeneratedWishPondItem", AssetType.MiscData, AssetCategory.Misc,
                "Wish pond item transformation data"),
            new AssetInfo(72, "kGeneratedBombosArr", AssetType.MiscData, AssetCategory.Misc,
                "Bombos medallion effect data"),

            // 73-78: Ending Data
            new AssetInfo(73, "kGeneratedEndSequence15", AssetType.EndingData, AssetCategory.Endings,
                "Generated ending sequence part 15"),
            new AssetInfo(74, "kEnding_Credits_Text", AssetType.EndingData, AssetCategory.Endings,
                "Ending credits text data"),
            new AssetInfo(75, "kEnding_Credits_Offs", AssetType.EndingData, AssetCategory.Endings,
                "Ending credits text offsets"),
            new AssetInfo(76, "kEnding_MapData", AssetType.EndingData, AssetCategory.Endings,
                "Ending sequence map data"),
            new AssetInfo(77, "kEnding0_Offs", AssetType.EndingData, AssetCategory.Endings,
                "Ending sequence 0 offsets"),
            new AssetInfo(78, "kEnding0_Data", AssetType.EndingData, AssetCategory.Endings,
                "Ending sequence 0 data"),

            // 79-93: Palettes
            new AssetInfo(79, "kPalette_DungBgMain", AssetType.Palette, AssetCategory.Palettes,
                "Dungeon background main palette"),
            new AssetInfo(80, "kPalette_MainSpr", AssetType.Palette, AssetCategory.Palettes,
                "Main sprite palette"),
            new AssetInfo(81, "kPalette_ArmorAndGloves", AssetType.Palette, AssetCategory.Palettes,
                "Link armor and gloves palette"),
            new AssetInfo(82, "kPalette_Sword", AssetType.Palette, AssetCategory.Palettes,
                "Sword palette"),
            new AssetInfo(83, "kPalette_Shield", AssetType.Palette, AssetCategory.Palettes,
                "Shield palette"),
            new AssetInfo(84, "kPalette_SpriteAux3", AssetType.Palette, AssetCategory.Palettes,
                "Sprite auxiliary palette 3"),
            new AssetInfo(85, "kPalette_MiscSprite_Indoors", AssetType.Palette, AssetCategory.Palettes,
                "Miscellaneous indoor sprite palette"),
            new AssetInfo(86, "kPalette_SpriteAux1", AssetType.Palette, AssetCategory.Palettes,
                "Sprite auxiliary palette 1"),
            new AssetInfo(87, "kPalette_OverworldBgMain", AssetType.Palette, AssetCategory.Palettes,
                "Overworld background main palette"),
            new AssetInfo(88, "kPalette_OverworldBgAux12", AssetType.Palette, AssetCategory.Palettes,
                "Overworld background auxiliary palettes 1 and 2"),
            new AssetInfo(89, "kPalette_OverworldBgAux3", AssetType.Palette, AssetCategory.Palettes,
                "Overworld background auxiliary palette 3"),
            new AssetInfo(90, "kPalette_PalaceMapBg", AssetType.Palette, AssetCategory.Palettes,
                "Palace map background palette"),
            new AssetInfo(91, "kPalette_PalaceMapSpr", AssetType.Palette, AssetCategory.Palettes,
                "Palace map sprite palette"),
            new AssetInfo(92, "kHudPalData", AssetType.Palette, AssetCategory.Palettes,
                "HUD palette data"),
            new AssetInfo(93, "kOverworldMapPaletteData", AssetType.Palette, AssetCategory.Palettes,
                "Overworld map screen palette data"),

            // 94-96: Dialogue
            new AssetInfo(94, "kDialogue", AssetType.DialogueData, AssetCategory.Dialogue,
                "Dialogue text data", isIndexed: true),
            new AssetInfo(95, "kDialogueFont", AssetType.DialogueData, AssetCategory.Dialogue,
                "Dialogue font graphics"),
            new AssetInfo(96, "kDialogueMap", AssetType.DialogueData, AssetCategory.Dialogue,
                "Dialogue tilemap data"),

            // 97-98: Dungeon Map
            new AssetInfo(97, "kDungMap_FloorLayout", AssetType.MapData, AssetCategory.Maps,
                "Dungeon map floor layout data", isIndexed: true),
            new AssetInfo(98, "kDungMap_Tiles", AssetType.MapData, AssetCategory.Maps,
                "Dungeon map tile data", isIndexed: true),

            // 99-104: BG Tilemaps
            new AssetInfo(99, "kBgTilemap_0", AssetType.Tilemap, AssetCategory.Tilemaps,
                "Background tilemap 0"),
            new AssetInfo(100, "kBgTilemap_1", AssetType.Tilemap, AssetCategory.Tilemaps,
                "Background tilemap 1"),
            new AssetInfo(101, "kBgTilemap_2", AssetType.Tilemap, AssetCategory.Tilemaps,
                "Background tilemap 2"),
            new AssetInfo(102, "kBgTilemap_3", AssetType.Tilemap, AssetCategory.Tilemaps,
                "Background tilemap 3"),
            new AssetInfo(103, "kBgTilemap_4", AssetType.Tilemap, AssetCategory.Tilemaps,
                "Background tilemap 4"),
            new AssetInfo(104, "kBgTilemap_5", AssetType.Tilemap, AssetCategory.Tilemaps,
                "Background tilemap 5"),

            // 105-110: Overworld Data
            new AssetInfo(105, "kOverworld_Hibytes_Comp", AssetType.OverworldData, AssetCategory.Overworld,
                "Overworld compressed high bytes", isIndexed: true),
            new AssetInfo(106, "kOverworld_Lobytes_Comp", AssetType.OverworldData, AssetCategory.Overworld,
                "Overworld compressed low bytes", isIndexed: true),
            new AssetInfo(107, "kOverworldMapIsSmall", AssetType.OverworldData, AssetCategory.Overworld,
                "Overworld map size flags (small/large)"),
            new AssetInfo(108, "kOverworldAuxTileThemeIndexes", AssetType.OverworldData, AssetCategory.Overworld,
                "Overworld auxiliary tile theme indices"),
            new AssetInfo(109, "kOverworldBgPalettes", AssetType.OverworldData, AssetCategory.Overworld,
                "Overworld background palette assignments"),
            new AssetInfo(110, "kOverworld_SignText", AssetType.OverworldData, AssetCategory.Overworld,
                "Overworld sign text indices"),

            // 111-112: Overworld Music
            new AssetInfo(111, "kOwMusicSets", AssetType.SoundBank, AssetCategory.Audio,
                "Overworld music set assignments"),
            new AssetInfo(112, "kOwMusicSets2", AssetType.SoundBank, AssetCategory.Audio,
                "Overworld music set assignments (secondary)"),

            // 113-122: Bird Travel
            new AssetInfo(113, "kBirdTravel_ScreenIndex", AssetType.BirdTravel, AssetCategory.Overworld,
                "Bird travel destination screen indices"),
            new AssetInfo(114, "kBirdTravel_Map16LoadSrcOff", AssetType.BirdTravel, AssetCategory.Overworld,
                "Bird travel Map16 load source offsets"),
            new AssetInfo(115, "kBirdTravel_ScrollX", AssetType.BirdTravel, AssetCategory.Overworld,
                "Bird travel scroll X positions"),
            new AssetInfo(116, "kBirdTravel_ScrollY", AssetType.BirdTravel, AssetCategory.Overworld,
                "Bird travel scroll Y positions"),
            new AssetInfo(117, "kBirdTravel_LinkXCoord", AssetType.BirdTravel, AssetCategory.Overworld,
                "Bird travel Link X coordinates"),
            new AssetInfo(118, "kBirdTravel_LinkYCoord", AssetType.BirdTravel, AssetCategory.Overworld,
                "Bird travel Link Y coordinates"),
            new AssetInfo(119, "kBirdTravel_CameraXScroll", AssetType.BirdTravel, AssetCategory.Overworld,
                "Bird travel camera X scroll positions"),
            new AssetInfo(120, "kBirdTravel_CameraYScroll", AssetType.BirdTravel, AssetCategory.Overworld,
                "Bird travel camera Y scroll positions"),
            new AssetInfo(121, "kBirdTravel_Unk1", AssetType.BirdTravel, AssetCategory.Overworld,
                "Bird travel unknown parameter 1"),
            new AssetInfo(122, "kBirdTravel_Unk3", AssetType.BirdTravel, AssetCategory.Overworld,
                "Bird travel unknown parameter 3"),

            // 123: Whirlpool
            new AssetInfo(123, "kWhirlpoolAreas", AssetType.WhirlpoolData, AssetCategory.Overworld,
                "Whirlpool warp area definitions"),

            // 124-126: Overworld Entrances
            new AssetInfo(124, "kOverworld_Entrance_Area", AssetType.ExitData, AssetCategory.Exits,
                "Overworld entrance area IDs"),
            new AssetInfo(125, "kOverworld_Entrance_Pos", AssetType.ExitData, AssetCategory.Exits,
                "Overworld entrance positions"),
            new AssetInfo(126, "kOverworld_Entrance_Id", AssetType.ExitData, AssetCategory.Exits,
                "Overworld entrance IDs"),

            // 127-129: Fall Holes
            new AssetInfo(127, "kFallHole_Area", AssetType.ExitData, AssetCategory.Exits,
                "Fall hole area IDs"),
            new AssetInfo(128, "kFallHole_Pos", AssetType.ExitData, AssetCategory.Exits,
                "Fall hole positions"),
            new AssetInfo(129, "kFallHole_Entrances", AssetType.ExitData, AssetCategory.Exits,
                "Fall hole entrance destinations"),

            // 130-142: Exit Data
            new AssetInfo(130, "kExitData_ScreenIndex", AssetType.ExitData, AssetCategory.Exits,
                "Exit screen indices"),
            new AssetInfo(131, "kExitDataRooms", AssetType.ExitData, AssetCategory.Exits,
                "Exit destination room IDs"),
            new AssetInfo(132, "kExitData_Map16LoadSrcOff", AssetType.ExitData, AssetCategory.Exits,
                "Exit Map16 load source offsets"),
            new AssetInfo(133, "kExitData_ScrollX", AssetType.ExitData, AssetCategory.Exits,
                "Exit scroll X positions"),
            new AssetInfo(134, "kExitData_ScrollY", AssetType.ExitData, AssetCategory.Exits,
                "Exit scroll Y positions"),
            new AssetInfo(135, "kExitData_XCoord", AssetType.ExitData, AssetCategory.Exits,
                "Exit X coordinates"),
            new AssetInfo(136, "kExitData_YCoord", AssetType.ExitData, AssetCategory.Exits,
                "Exit Y coordinates"),
            new AssetInfo(137, "kExitData_CameraXScroll", AssetType.ExitData, AssetCategory.Exits,
                "Exit camera X scroll positions"),
            new AssetInfo(138, "kExitData_CameraYScroll", AssetType.ExitData, AssetCategory.Exits,
                "Exit camera Y scroll positions"),
            new AssetInfo(139, "kExitData_NormalDoor", AssetType.ExitData, AssetCategory.Exits,
                "Exit normal door type"),
            new AssetInfo(140, "kExitData_FancyDoor", AssetType.ExitData, AssetCategory.Exits,
                "Exit fancy door type"),
            new AssetInfo(141, "kExitData_Unk1", AssetType.ExitData, AssetCategory.Exits,
                "Exit unknown parameter 1"),
            new AssetInfo(142, "kExitData_Unk3", AssetType.ExitData, AssetCategory.Exits,
                "Exit unknown parameter 3"),

            // 143-156: Special Exit Data
            new AssetInfo(143, "kSpExit_Top", AssetType.ExitData, AssetCategory.Exits,
                "Special exit top edge data"),
            new AssetInfo(144, "kSpExit_Bottom", AssetType.ExitData, AssetCategory.Exits,
                "Special exit bottom edge data"),
            new AssetInfo(145, "kSpExit_Left", AssetType.ExitData, AssetCategory.Exits,
                "Special exit left edge data"),
            new AssetInfo(146, "kSpExit_Right", AssetType.ExitData, AssetCategory.Exits,
                "Special exit right edge data"),
            new AssetInfo(147, "kSpExit_Tab4", AssetType.ExitData, AssetCategory.Exits,
                "Special exit table 4"),
            new AssetInfo(148, "kSpExit_Tab5", AssetType.ExitData, AssetCategory.Exits,
                "Special exit table 5"),
            new AssetInfo(149, "kSpExit_Tab6", AssetType.ExitData, AssetCategory.Exits,
                "Special exit table 6"),
            new AssetInfo(150, "kSpExit_Tab7", AssetType.ExitData, AssetCategory.Exits,
                "Special exit table 7"),
            new AssetInfo(151, "kSpExit_LeftEdgeOfMap", AssetType.ExitData, AssetCategory.Exits,
                "Special exit left edge of map"),
            new AssetInfo(152, "kSpExit_Dir", AssetType.ExitData, AssetCategory.Exits,
                "Special exit direction"),
            new AssetInfo(153, "kSpExit_SprGfx", AssetType.ExitData, AssetCategory.Exits,
                "Special exit sprite graphics set"),
            new AssetInfo(154, "kSpExit_AuxGfx", AssetType.ExitData, AssetCategory.Exits,
                "Special exit auxiliary graphics set"),
            new AssetInfo(155, "kSpExit_PalBg", AssetType.ExitData, AssetCategory.Exits,
                "Special exit background palette"),
            new AssetInfo(156, "kSpExit_PalSpr", AssetType.ExitData, AssetCategory.Exits,
                "Special exit sprite palette"),

            // 157-158: Overworld Secrets
            new AssetInfo(157, "kOverworldSecrets_Offs", AssetType.OverworldSecrets, AssetCategory.Overworld,
                "Overworld secrets data offsets"),
            new AssetInfo(158, "kOverworldSecrets", AssetType.OverworldSecrets, AssetCategory.Overworld,
                "Overworld secrets data"),

            // 159-162: Overworld Sprites
            new AssetInfo(159, "kOverworldSpriteOffs", AssetType.OverworldSprites, AssetCategory.Sprites,
                "Overworld sprite data offsets", isIndexed: true),
            new AssetInfo(160, "kOverworldSprites", AssetType.OverworldSprites, AssetCategory.Sprites,
                "Overworld sprite placement data"),
            new AssetInfo(161, "kOverworldSpriteGfx", AssetType.OverworldSprites, AssetCategory.Sprites,
                "Overworld sprite graphics set assignments"),
            new AssetInfo(162, "kOverworldSpritePalettes", AssetType.OverworldSprites, AssetCategory.Sprites,
                "Overworld sprite palette assignments"),

            // 163-164: Tile Attributes
            new AssetInfo(163, "kMap8DataToTileAttr", AssetType.MapData, AssetCategory.Maps,
                "Map8 data to tile attribute mapping"),
            new AssetInfo(164, "kSomeTileAttr", AssetType.MapData, AssetCategory.Maps,
                "Supplementary tile attribute data"),
        };

        private static Dictionary<AssetCategory, List<AssetInfo>> _byCategory;

        /// <summary>
        /// All assets grouped by their category.
        /// </summary>
        public static Dictionary<AssetCategory, List<AssetInfo>> ByCategory
        {
            get
            {
                if (_byCategory == null)
                {
                    _byCategory = AllAssets
                        .GroupBy(a => a.Category)
                        .ToDictionary(g => g.Key, g => g.ToList());
                }
                return _byCategory;
            }
        }
    }
}
