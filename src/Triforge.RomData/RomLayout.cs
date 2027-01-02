using System.Collections.Generic;
using System.Linq;

namespace Triforge.RomData;

/// <summary>
/// Where each thing the asset tool reads is in a version of the game (SNES addresses). Every address of the
/// extraction is here, none in the code that reads it: another version is another instance (its own addresses), the
/// work unchanged. <see cref="Us"/>: A Link to the Past (USA), the addresses of the asset tool.
/// The sound chip's own addresses (inside its 64 KB, the same in every bank) stay in Music.
/// </summary>
public sealed partial class RomLayout
{
    /// <summary>A block copied as it is: its asset's name, its type (uint8 / uint16), where, how many.</summary>
    public sealed record Raw(string Name, bool Words, int Addr, int Count)
    {
        /// <summary>For a list of places in a text a patch moved: what its words count from, taken away.</summary>
        public int From { get; init; }
        /// <summary>A patch put other code there: it is read from the ROM the patch was put on.</summary>
        public bool Original { get; init; }
    }

    public sealed class ExitTables
    {
        public int Room, ScreenIndex, LoadOffs, ScrollY, ScrollX, PosY, PosX, CameraY, CameraX, Unk1, Unk3, NormalDoor, FancyDoor;
    }

    public sealed class SpecialExitTables
    {
        public int Dir, SprGfx, AuxGfx, PalBg, PalSpr, Top, Bottom, Left, Right, LeftEdgeOfMap, Unk4, Unk6, Unk5, Unk7;
    }

    public sealed class TravelTables
    {
        public int ScreenIndex, LoadOffs, ScrollY, ScrollX, PosY, PosX, CameraY, CameraX, Unk1, Unk3, WhirlpoolSrcArea;
    }

    /// <summary>The dungeons' entrances, or the starting points: the same tables, in two places.</summary>
    public sealed class EntranceTables
    {
        public int Room, RelativeCoords, ScrollX, ScrollY, PlayerY, PlayerX, CameraX, CameraY, Blockset, Floor, Palace,
            DoorwayOrientation, StartingBg, Quadrant1, Quadrant2, DoorSettings, Music;
    }

    // the sound chip's banks
    public int SoundBankIntro, SoundBankIndoor, SoundBankEnding;
    /// <summary>A hack whose songs lie in other places than Music reads them from, for the game's own sound driver: its
    /// banks are taken as its ROM has them.</summary>
    public bool RawSoundBanks;

    // the overworld
    public int OwAreaHeads, OwIsSmall, OwAuxTileTheme, OwBgPalettes, OwSignText, OwMusicSets, OwMusicSets2, OwSecretsOffs;
    public int OwSpritesBeginning, OwSpritesFirstPart, OwSpritesSecondPart, OwSpriteGfx, OwSpritePalettes;
    public int OwEntranceArea, OwEntrancePos, OwEntranceId, OwHolePos, OwHoleArea, OwHoleEntrance;
    public int OwHibytesPtrs, OwLobytesPtrs, Map8DataToTileAttr, SomeTileAttr;
    public ExitTables OwExits;
    public SpecialExitTables OwSpecialExits;
    public TravelTables OwTravel;

    // the dungeons
    /// <summary>Rooms whose header names sprite graphics that lack the pictures of who lives there, and the set that has them (a hack's own faults).</summary>
    public IReadOnlyDictionary<int, int> RoomSpriteSets = new Dictionary<int, int>();

    public int RoomData, RoomHeaderBank, RoomHeaderOffs, RoomHeaderNone, RoomHeaderZeros, RoomSprites, RoomTeleMsg, RoomSecrets;
    public int Chests, PitsHurtPlayer, OverlayRooms, DefaultRooms, StartingPointEntrance;
    public int DungAttrsForTileOffs, DungAttrsForTile, MovableBlockDataInit, TorchDataInit, TorchDataJunk;
    public EntranceTables Entrances, StartingPoints;
    public int DungMapFloorLayout, DungMapTiles, DungMapBank;
    public int[] DungMapSizes;

    // graphics and the rest
    /// <summary>
    /// The game's own table of its compressed graphics (bank, then high, then low bytes, 223 each: the 115 backgrounds'
    /// then the 108 sprites'), the asset tool's kCompBgPtrs and kCompSpritePtrs.
    /// </summary>
    public int GfxPtrTable;
    /// <summary>The NMI's table of the tile maps it uploads (low, high, bank bytes, 9 each): kSrcs of print_tilemaps.</summary>
    public int BgTilemapTable;
    public int[] Map32ToMap16;
    /// <summary>The 32x32 tiles' groups of four in each of the Map32ToMap16 tables.</summary>
    public int Map32Groups = 2218;
    public int EnemyDamageData, LinkGraphics;
    /// <summary>
    /// The version of its code, by the name the game knows it (the game's CodeRevision: its differences from the C's,
    /// the USA's code): written in zelda3_assets.tables for the game to play that code.
    /// </summary>
    public string CodeRevision = "us";
    /// <summary>
    /// Where the name entry screen's tables begin in its bank (the name grid: 0C:D935 in the USA's, 0C:D7DF in Japan
    /// 1.0's), and how many bytes from there its code can read (its tables, and the code after them a scroll past a
    /// table reaches): the game reads them as the ROM does (zelda3_assets.tables kNameFile_Rom). 0: not known.
    /// </summary>
    public int NameFileRom, NameFileRomLength;
    /// <summary>
    /// The USA's messages this version lacks (in the USA's numbers, ascending): its messages are numbered as the USA's
    /// with these put back (Text.MessageId), the game's code and tables using the USA's numbers. Null: none.
    /// </summary>
    public int[] MissingMessages;
    /// <summary>
    /// Where a version whose text is its own (not the asset tool's form: the Japanese one's kana and kanji) keeps its
    /// messages and its font: taken as they are for the game's code of that version to read (JapaneseText). Null: the
    /// asset tool's dialogue and font.
    /// </summary>
    public OwnTextTables OwnText;

    public sealed class OwnTextTables
    {
        /// <summary>The messages, one after the other, each ending with its end byte; up to MessagesEnd.</summary>
        public int Messages, MessagesEnd;
        /// <summary>The font's packed glyphs (FontGfx..FontGfxEnd) and each glyph's mask of its non-zero bytes.</summary>
        public int FontGfx, FontGfxEnd, FontMasks, FontMasksSize;
        /// <summary>The code that reads and writes them (jpdasm: 0E:EE10-0E:FD7D, 1C:F356-1C:F3FF): a patch that changes it keeps its text in a way of its own.</summary>
        public (int From, int To)[] Code = [(0x8EEE10, 0x8EFD7E), (0x9CF356, 0x9CF400)];
    }
    /// <summary>print_misc's blocks, in its order.</summary>
    public IReadOnlyList<Raw> Misc;
    /// <summary>
    /// The end's texts kept as tile words (the PAL versions) instead of bytes through kEnding_MapData (the USA one):
    /// made into the USA form (EndingText). Null: the USA form, read as it is (Misc).
    /// </summary>
    public EndingWords Ending;

    /// <summary>
    /// The overworld's 16x16 tiles of a version that numbers them its own way (a few moved), back to the USA's numbers
    /// (the game's code names some of them): (its first tile, the USA's, how many). Null: the USA's numbers.
    /// </summary>
    public IReadOnlyList<(int From, int To, int Count)> Map16Renumber;

    /// <summary>
    /// The tables of the game's code that this version holds its own way (its words in tiles, its colours): the C name,
    /// words or bytes, where, how many. Written beside the game's data (zelda3_assets.tables: the game's VersionTables).
    /// </summary>
    public IReadOnlyList<Raw> CodeTables;

    /// <summary>
    /// The operands and small tables of the code this version holds its own way (a PAL version's timings and speeds),
    /// found in its ROM by tools/RomData/find_code_operands.py from the list tools/RomData/code_operands.txt
    /// (RomLayout.Operands.cs, generated): written beside its data as its CodeTables are.
    /// </summary>
    public IReadOnlyList<Raw> CodeOperands;

    /// <summary>
    /// Where this version's screens keep their text layer (BG3's tile map) when not where the USA's do: its stripes
    /// (the tile maps' uploads) to (From, From + Size) go to (To...) instead, the USA's place the game's code sets.
    /// </summary>
    public (int From, int To, int Size)? TextLayerMove;

    /// <summary>
    /// Where the second half of the text layer's tiles is (0x100-0x1FF, 0x1000 bytes), for a version whose screens
    /// upload it after its font's (TransferFontToVRAM: 0x1000 words, the USA's 0x800): the credits' small Y and Z,
    /// their apostrophe, their full stop, their accents. 0: a version without. Written into the tables file as
    /// kFont_SecondHalf.
    /// </summary>
    public int FontSecondHalf;

    /// <summary>
    /// The values this version's code holds its own way where the USA's has them in its instructions (the port's own
    /// tables of them, by name): the codes of the name grid's arrows and END, the item menu's words it does not draw...
    /// </summary>
    public IReadOnlyList<(string Name, byte[] Data)> CodeConstants;

    /// <summary>
    /// Where the credits' letters are among the ending's tiles when not where the USA's are (null: as the USA's): the
    /// tile of each small letter A-Z, of each big letter's upper half A-Z (its lower half 0x10 further) and of the
    /// big apostrophe. The game's own credits name their words through kEnding_MapData; a text written anew needs
    /// the letters themselves (written into the tables file as kCredits_Letters).
    /// </summary>
    public ushort[] CreditsLetters;

    /// <summary>The HUD's letters' tiles (0x150-0x169) hold another alphabet (the Japanese versions' kana): what draws
    /// Latin letters with them draws its own (written into the tables file as kHud_NoLatinLetters).</summary>
    public bool HudNoLatinLetters;

    /// <summary>The French, German and Canadian versions' credits letters: small A-L 0xE4-0xEF, M-Z 0xF4-0x101
    /// (Y and Z in <see cref="FontSecondHalf"/>); big A-P 0x00-0x0F (I 0xE0), Q-Z 0x20-0x29.</summary>
    public static readonly ushort[] CreditsLettersEuropean = Letters(
        Enumerable.Range(0, 26).Select(i => i < 12 ? 0xe4 + i : 0xf4 + i - 12),
        Enumerable.Range(0, 26).Select(i => i == 8 ? 0xe0 : i < 16 ? i : 0x20 + i - 16), 0xa1);

    /// <summary>The Japanese versions' credits letters: small A-Z 0x19F, 0x1B0-0x1B1, 0x1B4-0x1B7, 0x1DC-0x1DF,
    /// 0x1F0-0x1FE; big A-F 0x14A-0x14F, G-V 0x160-0x16F, W-Z 0x180-0x183; the apostrophe 0x1A8.</summary>
    public static readonly ushort[] CreditsLettersJapanese = Letters(
        new[] { 0x19f, 0x1b0, 0x1b1, 0x1b4, 0x1b5, 0x1b6, 0x1b7, 0x1dc, 0x1dd, 0x1de, 0x1df }.Concat(Enumerable.Range(0x1f0, 15)),
        Enumerable.Range(0x14a, 6).Concat(Enumerable.Range(0x160, 16)).Concat(Enumerable.Range(0x180, 4)), 0x1a8);

    private static ushort[] Letters(IEnumerable<int> small, IEnumerable<int> big, int apostrophe) =>
        small.Concat(big).Append(apostrophe).Select(t => (ushort)t).ToArray();

    /// <summary>The code tables (CodeTables) made of stripes (VRAM uploads): their addresses follow TextLayerMove.</summary>
    public IReadOnlyCollection<string> CodeTableStripes;

    /// <summary>The tables of the code a version keeps only the first words of (the rest: the USA's): the C name, where, how many.</summary>
    public IReadOnlyList<Raw> CodeTablePrefixes;

    public sealed class EndingWords
    {
        public int CreditsText, CreditsOffs, Ending0Offs, Ending0Data, FillWord;
    }

    public const int BgGfxCount = 115, SpriteGfxCount = 108;

    private int GfxPtr(Rom rom, int i) =>
        rom.GetByte(GfxPtrTable + i) << 16 | rom.GetByte(GfxPtrTable + 223 + i) << 8 | rom.GetByte(GfxPtrTable + 446 + i);

    /// <summary>The backgrounds' compressed graphics (kCompBgPtrs).</summary>
    public int[] CompBgPtrs(Rom rom) => System.Linq.Enumerable.Range(0, BgGfxCount).Select(i => GfxPtr(rom, i)).ToArray();

    /// <summary>The sprites' compressed graphics (kCompSpritePtrs).</summary>
    public int[] CompSpritePtrs(Rom rom) => System.Linq.Enumerable.Range(0, SpriteGfxCount).Select(i => GfxPtr(rom, BgGfxCount + i)).ToArray();

    /// <summary>The six tile maps (kBgTilemap_0..5: the NMI's uploads 3, 5, 6, 7, 8, 9).</summary>
    public int[] BgTilemaps(Rom rom) => new[] { 3, 5, 6, 7, 8, 9 }
        .Select(k => rom.GetByte(BgTilemapTable + 18 + k - 1) << 16 | rom.GetByte(BgTilemapTable + 9 + k - 1) << 8 | rom.GetByte(BgTilemapTable + k - 1)).ToArray();

    private static byte[] Words(params int[] w) => w.SelectMany(v => new[] { (byte)v, (byte)(v >> 8) }).ToArray();

    /// <summary>A Link to the Past (USA): the asset tool's addresses.</summary>
    public static readonly RomLayout Us = new()
    {
        NameFileRom = 0x8CD935, NameFileRomLength = 0x2D6,
        SoundBankIntro = 0x998000, SoundBankIndoor = 0x9b8000, SoundBankEnding = 0x9ad380,

        OwAreaHeads = 0x82A5EC, OwIsSmall = 0x82F88D, OwAuxTileTheme = 0x80FC9C, OwBgPalettes = 0x80FD1C, OwSignText = 0x87F51D,
        OwMusicSets = 0x82C303, OwMusicSets2 = 0x82C403, OwSecretsOffs = 0x9BC2F9,
        OwSpritesBeginning = 0x89C881, OwSpritesFirstPart = 0x89C901, OwSpritesSecondPart = 0x89CA21,
        OwSpriteGfx = 0x80FA41, OwSpritePalettes = 0x80FB41,
        OwEntranceArea = 0x9BB96F, OwEntrancePos = 0x9BBA71, OwEntranceId = 0x9BBB73,
        OwHolePos = 0x9BB800, OwHoleArea = 0x9BB826, OwHoleEntrance = 0x9BB84C,
        OwHibytesPtrs = 0x82F94D, OwLobytesPtrs = 0x82FB2D, Map8DataToTileAttr = 0x8E9459, SomeTileAttr = 0x9bf110,
        OwExits = new ExitTables
        {
            Room = 0x82dd8a, ScreenIndex = 0x82DE28, LoadOffs = 0x82DE77, ScrollY = 0x82DF15, ScrollX = 0x82DFB3,
            PosY = 0x82E051, PosX = 0x82E0EF, CameraY = 0x82E18D, CameraX = 0x82E22B, Unk1 = 0x82E2C9, Unk3 = 0x82E318,
            NormalDoor = 0x82E367, FancyDoor = 0x82E405,
        },
        OwSpecialExits = new SpecialExitTables
        {
            Dir = 0x82E801, SprGfx = 0x82E811, AuxGfx = 0x82E821, PalBg = 0x82E831, PalSpr = 0x82E841,
            Top = 0x82e6e1, Bottom = 0x82e701, Left = 0x82e721, Right = 0x82e741, LeftEdgeOfMap = 0x82E7E1,
            Unk4 = 0x82e761, Unk6 = 0x82e781, Unk5 = 0x82e7a1, Unk7 = 0x82e7c1,
        },
        OwTravel = new TravelTables
        {
            ScreenIndex = 0x82EAE5, LoadOffs = 0x82EB07, ScrollY = 0x82EB29, ScrollX = 0x82EB4B, PosY = 0x82EB6D,
            PosX = 0x82EB8F, CameraY = 0x82EBB1, CameraX = 0x82EBD3, Unk1 = 0x82EBF5, Unk3 = 0x82EC17, WhirlpoolSrcArea = 0x82ECF8,
        },

        RoomData = 0x1f8000, RoomHeaderBank = 0x40000, RoomHeaderOffs = 0x4f502, RoomHeaderNone = 0x4FFEF, RoomHeaderZeros = 0x82EDC5,
        RoomSprites = 0x89D62E, RoomTeleMsg = 0x87F61D, RoomSecrets = 0x81db69,
        Chests = 0x81e96e, PitsHurtPlayer = 0x80990C, OverlayRooms = 0x84ECC0, DefaultRooms = 0x84EF2F, StartingPointEntrance = 0x82DC40,
        DungAttrsForTileOffs = 0x8e9000, DungAttrsForTile = 0x8e902a, MovableBlockDataInit = 0x84f1de, TorchDataInit = 0x84F36A, TorchDataJunk = 0x84F48a,
        Entrances = new EntranceTables
        {
            Room = 0x82C813, RelativeCoords = 0x82C91D, ScrollX = 0x82CD45, ScrollY = 0x82CE4F, PlayerY = 0x82CF59, PlayerX = 0x82D063,
            CameraX = 0x82D277, CameraY = 0x82D16D, Blockset = 0x82D381, Floor = 0x82D406, Palace = 0x82D48B, DoorwayOrientation = 0x82D510,
            StartingBg = 0x82D595, Quadrant1 = 0x82D61a, Quadrant2 = 0x82D69F, DoorSettings = 0x82D724, Music = 0x82D82E,
        },
        StartingPoints = new EntranceTables
        {
            Room = 0x82DB6E, RelativeCoords = 0x82DB7C, ScrollX = 0x82DBB4, ScrollY = 0x82DBC2, PlayerY = 0x82DBD0, PlayerX = 0x82DBDE,
            CameraX = 0x82DBFA, CameraY = 0x82DBEC, Blockset = 0x82DC08, Floor = 0x82DC0F, Palace = 0x82DC16, DoorwayOrientation = 0,
            StartingBg = 0x82DC1D, Quadrant1 = 0x82DC24, Quadrant2 = 0x82DC2B, DoorSettings = 0x82DC32, Music = 0x82DC4E,
        },
        DungMapFloorLayout = 0x8AF605, DungMapTiles = 0x8AFBE4, DungMapBank = 0xa0000,
        DungMapSizes = new[] { 75, 125, 50, 75, 175, 75, 50, 75, 50, 200, 150, 75, 100, 200 },

        GfxPtrTable = 0x80CF80,
        BgTilemapTable = 0x80937B,
        Map32ToMap16 = new[] { 0x838000, 0x83b400, 0x848000, 0x84b400 },
        EnemyDamageData = 0x83e800,
        LinkGraphics = 0x108000,
        Misc = new Raw[]
        {
            new("kOverworldMapGfx", false, 0x18c000, 0x4000),
            new("kLightOverworldTilemap", false, 0xac727, 4096),
            new("kDarkOverworldTilemap", false, 0xaD727, 1024),
            new("kPredefinedTileData", true, 0x9B52, 6438),
            new("kMap16ToMap8", true, 0x8f8000, 3752 * 4),
            new("kGeneratedWishPondItem", false, 0x888450, 256),
            new("kGeneratedBombosArr", false, 0x8890FC, 256),
            new("kGeneratedEndSequence15", false, 0x8ead25, 256),
            new("kEnding_Credits_Text", false, 0x8EB178, 1989),
            new("kEnding_Credits_Offs", true, 0x8EB93d, 394),
            new("kEnding_MapData", true, 0x8EB038, 160),
            new("kEnding0_Offs", true, 0x8EC2E1, 17),
            new("kEnding0_Data", false, 0x8EBF4C, 917),
            new("kPalette_DungBgMain", true, 0x9BD734, 1800),
            new("kPalette_MainSpr", true, 0x9BD218, 120),
            new("kPalette_ArmorAndGloves", true, 0x9BD308, 75),
            new("kPalette_Sword", true, 0x9BD630, 12),
            new("kPalette_Shield", true, 0x9BD648, 12),
            new("kPalette_SpriteAux3", true, 0x9BD39E, 84),
            new("kPalette_MiscSprite_Indoors", true, 0x9BD446, 77),
            new("kPalette_SpriteAux1", true, 0x9BD4E0, 168),
            new("kPalette_OverworldBgMain", true, 0x9BE6C8, 210),
            new("kPalette_OverworldBgAux12", true, 0x9BE86C, 420),
            new("kPalette_OverworldBgAux3", true, 0x9BE604, 98),
            new("kPalette_PalaceMapBg", true, 0x9BE544, 96),
            new("kPalette_PalaceMapSpr", true, 0x9BD70A, 21),
            new("kHudPalData", true, 0x9BD660, 64),
            new("kOverworldMapPaletteData", true, 0x8ADB27, 256),
        },
    };

    /// <summary>
    /// Parallel Worlds 1.23, a hack of the USA's ROM: its rooms, their first layouts and their sprites' list moved, the
    /// rest where the USA's is. What its code does otherwise: the game's CodeRevision "pw".
    /// </summary>
    public static readonly RomLayout ParallelWorlds = MakeParallelWorlds();

    private static RomLayout MakeParallelWorlds()
    {
        var L = (RomLayout)Us.MemberwiseClone();
        L.CodeRevision = "pw";
        L.RawSoundBanks = true;        // (the driver, samples and effects are the original's byte for byte)
        L.SoundBankEnding = 0x9ACFF3;  // (00:8932)
        L.RoomData = 0x0A8000;         // (its loader's operand, 00:874C)
        L.DefaultRooms = 0x20879C;     // (00:882D)
        L.RoomSprites = 0x89D46C;      // (09:C298)
        // each room's own three sprite palettes; its item menu's and file screens' words
        L.CodeTables = new Raw[]
        {
            new("kRoomSpritePalettes", false, 0x288023, 296 * 3),
            new("kProgressIconPendantsBg", true, 0x8DE860, 90),
            new("kProgressIconCrystalsBg", true, 0x8DE914, 90),
            new("kHudEquipmentDungeonItemText", true, 0x8DED09, 16),
            new("kHudItemText", true, 0x8DF1C9, 320),
            new("kHudBottlesItemText", true, 0x8DF449, 128),
            new("kHudMushroomItemText", true, 0x8DF549, 16),
            new("kHudFluteItemText", true, 0x8DF569, 32),
            new("kHudMirrorItemText", true, 0x8DF5A9, 16),
            new("kHudBowItemText", true, 0x8DF5C9, 48),
            new("kSelectFile_Gfx0", false, 0x8CDE6A, 0x144),
            new("kSelectFile_Func3_Data", false, 0x8CDD6D, 253),
            new("kCopyFile_SelectionAndBlinker_Tab", false, 0x8CE0AB, 173),
            new("kCopyFile_SelectionAndBlinker_Tab1", false, 0x8CD0ED, 73),
            new("kCopyFile_TargetSelectionAndBlink_Tab0", false, 0x8CE158, 133),
            new("kCopyFile_TargetSelectionAndBlink_Tab2", false, 0x8CD23A, 49),
            new("kKILLFile_ChooseTarget_Tab", false, 0x8CDFAE, 253),
            new("kKILLFile_ChooseTarget_Tab2", false, 0x8CD41E, 101),
            new("kAttract_Legendgraphics_2", false, 0x8CFC4C, 197),
            new("kAttract_Legendgraphics_3", false, 0x8CFD13, 197),
            new("kPolyhedralPalette", true, 0x8CC425, 8),
            new("kEnding_Digits_ScrollY", true, 0x8EBC51, 14),
            new("kMainTilesets", false, 0x80E073, 37 * 8),
            new("kAuxTilesets", false, 0x80DD97, 82 * 4), new("kSpriteTilesets", false, 0x80DB57, 144 * 4),
            // the USA's tables its hack changed in place
            new("kReceiveItemMsgs", true, 0x88C2DD, 76),
            new("kMoveGravestone_Y", true, 0x89993A, 8),
            new("kMoveGravestone_X", true, 0x89994A, 15),
            new("kMoveGravestone_Y1", true, 0x899968, 15),
            new("kMoveGravestone_X1", true, 0x899986, 15),
            new("kMoveGravestone_Pos", true, 0x8999A4, 15),
            new("kEntranceTrigger_BaseY", true, 0x88F824, 4),
            new("kEntranceTrigger_BaseX", true, 0x88F82C, 4),
            new("kEntranceTrigger_SizeX", true, 0x88F83C, 4),
            new("kDungeonExit_To", false, 0x80F939, 12),
            new("kWatergateLayout", false, 0x84F1CD, 17),
            new("kEnding1_TargetScrollY", true, 0x8E98D8, 16),
            new("kEnding1_TargetScrollX", true, 0x8E98F8, 16),
            new("kEnding_SceneWays", true, 0x8E9918, 32),
            new("kEnding_ScenePlaces", true, 0x8E9A76, 170),
            new("kEnding_SceneLists", true, 0x8E9BCA, 32),
            new("kEnding_Case15_Y", false, 0x8EACE1, 4),
            new("kMaxBombsForLevel", false, 0x8DDB48, 8),
            new("kMaxArrowsForLevel", false, 0x8DDB58, 8),
            new("kMaxBombsForLevelHex", false, 0x8DDB40, 8),
            new("kMaxArrowsForLevelHex", false, 0x8DDB50, 8),
            new("kBirdTravel_x_lo", false, 0x8AB763, 8),
            new("kBirdTravel_x_hi", false, 0x8AB76B, 8),
            new("kBirdTravel_y_lo", false, 0x8AB773, 8),
            new("kBirdTravel_y_hi", false, 0x8AB77B, 8),
            new("kOwMapCrystal0_x", true, 0x8ABDE4, 9),
            new("kOwMapCrystal0_y", true, 0x8ABDF6, 9),
            new("kOwMapCrystal1_x", true, 0x8ABE08, 9),
            new("kOwMapCrystal1_y", true, 0x8ABE1A, 9),
            new("kOwMapCrystal2_x", true, 0x8ABE2C, 9),
            new("kOwMapCrystal2_y", true, 0x8ABE3E, 9),
            new("kOwMapCrystal3_x", true, 0x8ABE50, 9),
            new("kOwMapCrystal3_y", true, 0x8ABE62, 9),
            new("kOwMapCrystal4_x", true, 0x8ABE74, 9),
            new("kOwMapCrystal4_y", true, 0x8ABE86, 9),
            new("kOwMapCrystal5_x", true, 0x8ABE98, 9),
            new("kOwMapCrystal5_y", true, 0x8ABEAA, 9),
            new("kOwMapCrystal6_x", true, 0x8ABEBC, 9),
            new("kOwMapCrystal6_y", true, 0x8ABECE, 9),
            new("kMemoryLocationToGiveItemTo", true, 0x8984E8, 76),
            new("kSecondaryOverlayPerOw", true, 0x82EDC5, 128),
            new("kSpecialSwitchArea_Screen", true, 0x8EDE31, 4),
            new("kSpecialSwitchArea_Direction", true, 0x8EDE39, 4),
            new("kSpecialSwitchAreaB_Direction", true, 0x8EDEDA, 3),
            new("kReceiveItemAlternates", false, 0x87B528, 76),
            new("kPoly_Models", false, 0x89FF8C, 0x74),   // (its Triforce: 4 corners, 4 sides)
            // (the backdrop's colours: the operands of LDX)
            new("kSetFixedCol_Light", true, 0x8BFEA9, 1), new("kSetFixedCol_Dark", true, 0x8BFEB3, 1), new("kSetFixedCol_Special", true, 0x8BFE75, 1),
            new("kGetOwBgColor_Light", true, 0x8ED645, 1), new("kGetOwBgColor_Dark", true, 0x8ED64F, 1),
            new("kGetOwBgColor_Special", true, 0x8ED640, 1), new("kGetOwBgColor_Default", true, 0x8ED625, 1),
            new("kSprite_Func14_Damage", false, 0x86ED33, 12),
            new("kEnemyDamages", false, 0x8DB8F1, 128), new("kPw_DamagesPast", false, 0x8DB971, 128),   // (the net's class goes past the table)
            new("kDungPalinfos", false, 0x8ED460, 164),
            new("kPolyhedralPalette", true, 0x8CC425, 8),
            new("kPw_CreditsPalette", true, 0x9BB790, 21),
            new("kDiggingGameGuy_Items", false, 0x9DFD86, 4),
            new("kSpriteInit_BumpDamage", false, 0x8DB266, 243),
            new("kSpriteInit_Flags3", false, 0x8DB359, 243),
            new("kOverworldAreaSprcollSizes", false, 0x89C635, 192),
            new("kSpawnSecretItems", false, 0x8681F4, 22),
            new("kWishPond2_OamFlags", false, 0x89849C, 76),
            new("kPikit_DrawGrabbedItem_Flags", false, 0x8DD853, 5),
            new("kWishPondMsgs", false, 0x86C9BE, 5),
            new("kVelocityToAngle_Past", false, 0x9DF614, 25), new("kPrepLanmolas_Past", false, 0x85A37A, 1),   // (read past the two tables' ends)
            // its status display and its item menu (the game's Hud.ParallelWorlds.cs)
            new("kPw_StatusTemplate", true, 0x8DFE77, 140),
            new("kPw_MagicGauge", false, 0x8DFDEF, 132),
            new("kPw_MagicWait", false, 0x87FE38, 8), new("kPw_OwMusicSets2", false, 0xA1C000, 0xC0),
            new("kPw_PlaceNames", true, 0x20A800, 168 * 20),
            new("kPw_NameOfEntrance", false, 0x20A500, 133),
            new("kPw_IconTables", true, 0x8DFA93, 33),
            new("kPw_Icons", false, 0x8DF629, 0x308),
            new("kPw_MenuPlaces", true, 0x8DE5A4, 24),
            new("kPw_ClockBox", true, 0x8DE93C, 40),
        };
        L.CodeConstants = new (string, byte[])[] { ("kEnding_Credits_Lines", Words(805)) };   // (0E:BE48)
        // its staff roll is another text (28:B806, 28:B813)
        L.Misc = Us.Misc.Select(m => m.Name switch
        {
            "kEnding_Credits_Text" => new Raw(m.Name, false, 0xA89000, 4250),
            "kEnding_Credits_Offs" => new Raw(m.Name, true, 0xA8B93D, 805),
            _ => m,
        }).ToArray();
        return L;
    }

    /// <summary>
    /// Parallel Remodel 1.1, PuzzleDude's easier Parallel Worlds, made from its version 1.1: the same places in the ROM; another
    /// staff roll; a few tables its code has otherwise. What its code does otherwise: the game's CodeRevision "pr".
    /// </summary>
    public static readonly RomLayout ParallelRemodel = MakeParallelRemodel();

    private static RomLayout MakeParallelRemodel()
    {
        var L = (RomLayout)ParallelWorlds.MemberwiseClone();
        L.CodeRevision = "pr";
        L.RoomSpriteSets = new Dictionary<int, int> { [0x4b] = 0x16 };   // (Vitreous drawn with the pieces of other sprites)
        L.CodeTables = ParallelWorlds.CodeTables.Where(t => t.Name != "kPw_OwMusicSets2")   // (rooms are there: its songs by the USA's list)
            .ToArray();
        L.Misc = ParallelWorlds.Misc.Select(m => m.Name == "kEnding_Credits_Text" ? new Raw(m.Name, false, m.Addr, 5178) : m).ToArray();
        return L;
    }

    /// <summary>
    /// Zelda no Densetsu: Kamigami no Triforce (Japan 1.0, the speedrunners' version): the same world, its data moved
    /// in its ROM (found by their contents, tools/RomData/find_layout.py, and by jpdasm's labels: external/jpdasm), its
    /// code the CodeRevision jp10 (the game's CodeDifference list), fewer 32x32 tiles (its Map32 tables end at B3C0).
    /// </summary>
    public static readonly RomLayout Jp = new()
    {
        CodeRevision = "jp10",
        CreditsLetters = CreditsLettersJapanese,
        HudNoLatinLetters = true,
        NameFileRom = 0x8CD7DF, NameFileRomLength = 0x39C,
        MissingMessages = new[] { 11, 12 },   // the Y item's choice boxes (its choice reads no message)
        // its messages in bank 1C (no dictionary), its 11x16 font in bank 0E (jpdasm: Message_Data, TextGFX, TextCharMasks)
        OwnText = new OwnTextTables
        {
            Messages = 0x9C8000, MessagesEnd = 0x9CF356, FontGfx = 0x8E8000, FontGfxEnd = 0x8EB844, FontMasks = 0x8EB844, FontMasksSize = 5 * 0x200,
        },
        SoundBankIntro = 0x998000, SoundBankIndoor = 0x9b8000, SoundBankEnding = 0x9ad380,

        OwAreaHeads = 0x82A4E3, OwIsSmall = 0x82F5F1, OwAuxTileTheme = 0x80FC9C, OwBgPalettes = 0x80FD1C, OwSignText = 0x87F4F7,
        OwMusicSets = 0, OwMusicSets2 = 0, OwSecretsOffs = 0x9BC2F9,   // (no song list: its code's rules)
        OwSpritesBeginning = 0x89C881, OwSpritesFirstPart = 0x89C901, OwSpritesSecondPart = 0x89CA21,
        OwSpriteGfx = 0x80FA41, OwSpritePalettes = 0x80FB41,
        OwEntranceArea = 0x9BB96F, OwEntrancePos = 0x9BBA71, OwEntranceId = 0x9BBB73,
        OwHolePos = 0x9BB800, OwHoleArea = 0x9BB826, OwHoleEntrance = 0x9BB84C,
        OwHibytesPtrs = 0x82F6B1, OwLobytesPtrs = 0x82F891, Map8DataToTileAttr = 0x8FFD94, SomeTileAttr = 0x9bf110,
        // the exits, the special areas' and the travel tables: 0x29C before the USA's
        OwExits = new ExitTables
        {
            Room = 0x82DAEE, ScreenIndex = 0x82DB8C, LoadOffs = 0x82DBDB, ScrollY = 0x82DC79, ScrollX = 0x82DD17,
            PosY = 0x82DDB5, PosX = 0x82DE53, CameraY = 0x82DEF1, CameraX = 0x82DF8F, Unk1 = 0x82E02D, Unk3 = 0x82E07C,
            NormalDoor = 0x82E0CB, FancyDoor = 0x82E169,
        },
        OwSpecialExits = new SpecialExitTables
        {
            Dir = 0x82E565, SprGfx = 0x82E575, AuxGfx = 0x82E585, PalBg = 0x82E595, PalSpr = 0x82E5A5,
            Top = 0x82E445, Bottom = 0x82E465, Left = 0x82E485, Right = 0x82E4A5, LeftEdgeOfMap = 0x82E545,
            Unk4 = 0x82E4C5, Unk6 = 0x82E4E5, Unk5 = 0x82E505, Unk7 = 0x82E525,
        },
        OwTravel = new TravelTables
        {
            ScreenIndex = 0x82E849, LoadOffs = 0x82E86B, ScrollY = 0x82E88D, ScrollX = 0x82E8AF, PosY = 0x82E8D1,
            PosX = 0x82E8F3, CameraY = 0x82E915, CameraX = 0x82E937, Unk1 = 0x82E959, Unk3 = 0x82E97B, WhirlpoolSrcArea = 0x82EA5C,
        },

        RoomData = 0x1f8000, RoomHeaderBank = 0x40000, RoomHeaderOffs = 0x4F1E2, RoomHeaderNone = 0x4FCCF, RoomHeaderZeros = 0x82EB29,
        RoomSprites = 0x89D62E, RoomTeleMsg = 0x87F5F7, RoomSecrets = 0x81DB67,
        Chests = 0x81E96C, PitsHurtPlayer = 0x80990C, OverlayRooms = 0x84E9A0, DefaultRooms = 0x84EC0F, StartingPointEntrance = 0x82D9A4,
        DungAttrsForTileOffs = 0x8FF780, DungAttrsForTile = 0x8FF92A, MovableBlockDataInit = 0x84EEBE, TorchDataInit = 0x84F04A, TorchDataJunk = 0x84F16A,
        Entrances = new EntranceTables
        {
            Room = 0x82C577, RelativeCoords = 0x82C681, ScrollX = 0x82CAA9, ScrollY = 0x82CBB3, PlayerY = 0x82CCBD, PlayerX = 0x82CDC7,
            CameraX = 0x82CFDB, CameraY = 0x82CED1, Blockset = 0x82D0E5, Floor = 0x82D16A, Palace = 0x82D1EF, DoorwayOrientation = 0x82D274,
            StartingBg = 0x82D2F9, Quadrant1 = 0x82D37E, Quadrant2 = 0x82D403, DoorSettings = 0x82D488, Music = 0x82D592,
        },
        StartingPoints = new EntranceTables
        {
            Room = 0x82D8D2, RelativeCoords = 0x82D8E0, ScrollX = 0x82D918, ScrollY = 0x82D926, PlayerY = 0x82D934, PlayerX = 0x82D942,
            CameraX = 0x82D95E, CameraY = 0x82D950, Blockset = 0x82D96C, Floor = 0x82D973, Palace = 0x82D97A, DoorwayOrientation = 0,
            StartingBg = 0x82D981, Quadrant1 = 0x82D988, Quadrant2 = 0x82D98F, DoorSettings = 0x82D996, Music = 0x82D9B2,
        },
        DungMapFloorLayout = 0x8AF615, DungMapTiles = 0x8AFBF4, DungMapBank = 0xa0000,
        DungMapSizes = new[] { 75, 125, 50, 75, 175, 75, 50, 75, 50, 200, 150, 75, 100, 200 },

        GfxPtrTable = 0x80CFC0,
        BgTilemapTable = 0x80937B,
        Map32ToMap16 = new[] { 0x838000, 0x83B3C0, 0x848000, 0x84B3C0 },
        Map32Groups = 2208,
        // its 16x16 tiles: the USA's has ten more (0x23F, 0x393, 0x398, 0x885, 0x893-0x894, 0xEA4-0xEA7: tools/RomData
        // aligned the two tables); its own are numbered as the USA's, its ten unused entries in the USA's new ones' places
        Map16Renumber = new (int, int, int)[]
        {
            (0x000, 0x000, 0x23f), (0x23f, 0x240, 0x153), (0x392, 0x394, 4), (0x396, 0x399, 0x4ec), (0x882, 0x886, 0x00d),
            (0x88f, 0x895, 0x60f), (0xe9e, 0x23f, 1), (0xe9f, 0x393, 1), (0xea0, 0x398, 1), (0xea1, 0x885, 1), (0xea2, 0x893, 2),
            (0xea4, 0xea4, 4),
        },
        EnemyDamageData = 0x84FCE0,
        LinkGraphics = 0x108000,
        Misc = new Raw[]
        {
            new("kOverworldMapGfx", false, 0x18c000, 0x4000),
            new("kLightOverworldTilemap", false, 0xac739, 4096),
            new("kDarkOverworldTilemap", false, 0xad739, 1024),
            new("kPredefinedTileData", true, 0x9B52, 6438),
            new("kMap16ToMap8", true, 0x8f8000, 3752 * 4),
            new("kGeneratedWishPondItem", false, 0x888450, 256),
            new("kGeneratedBombosArr", false, 0x8890FC, 256),
            new("kGeneratedEndSequence15", false, 0x8ED755, 256),
            new("kEnding_Credits_Text", false, 0x8EDBA8, 1989),
            new("kEnding_Credits_Offs", true, 0x8EE319, 392),   // (two lines fewer than the USA's: 0E:E820, 0E:E828)
            new("kEnding_MapData", true, 0x8EDA68, 160),   // the credits' letters' tiles (its Credits_CharacterToTile)
            new("kEnding0_Offs", true, 0x8EECC0, 17),
            new("kEnding0_Data", false, 0x8EE924, 924),   // (seven letters more than the USA's)
            new("kPalette_DungBgMain", true, 0x9BD734, 1800),
            new("kPalette_MainSpr", true, 0x9BD218, 120),
            new("kPalette_ArmorAndGloves", true, 0x9BD308, 75),
            new("kPalette_Sword", true, 0x9BD630, 12),
            new("kPalette_Shield", true, 0x9BD648, 12),
            new("kPalette_SpriteAux3", true, 0x9BD39E, 84),
            new("kPalette_MiscSprite_Indoors", true, 0x9BD446, 77),
            new("kPalette_SpriteAux1", true, 0x9BD4E0, 168),
            new("kPalette_OverworldBgMain", true, 0x9BE6C8, 210),
            new("kPalette_OverworldBgAux12", true, 0x9BE86C, 420),
            new("kPalette_OverworldBgAux3", true, 0x9BE604, 98),
            new("kPalette_PalaceMapBg", true, 0x9BE544, 96),
            new("kPalette_PalaceMapSpr", true, 0x9BD70A, 21),
            new("kHudPalData", true, 0x9BD660, 64),
            new("kOverworldMapPaletteData", true, 0x8ADB39, 256),
        },
        // the code's tables it holds its own way
        CodeTables = new Raw[]
        {
            new("kAttract_Var7_ThroneRoom", true, 0x8CF105, 1),   // its throne room's last sprite set (.pointer_size)
            new("kAttract_Var7_ZeldaPrison", true, 0x8CF290, 1),   // its altar scene's set (LDA #AttractAgahnimOAM.size)
            new("kAttract_Legendgraphics_3", false, 0x8CFC5E, 266),   // the legend's 4th picture (its last byte its own)
            // the item menu's words in kana (two rows: the dakuten above): its items, its actions (jpdasm bank 0D)
            new("kHudItemText", true, 0x8DF1C9, 320),
            new("kHudBottlesItemText", true, 0x8DF449, 128),
            new("kHudMushroomItemText", true, 0x8DF549, 16),
            new("kHudFluteItemText", true, 0x8DF569, 32),
            new("kHudMirrorItemText", true, 0x8DF5A9, 16),
            new("kHudBowItemText", true, 0x8DF5E9, 48),
            new("kHudGlovesText", true, 0x8DF951, 20),
            new("kHudAbilityText", true, 0x8DF979, 80),
            new("kIntroSprite0_YLimit", false, 0x8CC5A1, 3),   // where the title's triangles stop (IntroTriangle_MoveIntoPlace)
            new("kIntroSprite3_X", false, 0x8CC7EC, 4),   // the title's sparkles beside its logo
            new("kIntroSprite3_Y", false, 0x8CC7F0, 4),
            new("kEnding_Digits_ScrollY", true, 0x8EE629, 14),   // its credits' lines of the death counts
            new("kEnding_Credits_DigitChar", true, 0x8EE7DC, 2),
            // its file select's own routines (the game's SelectFile.Japanese.cs, by jpdasm's labels, bank 0C): the
            // stripes they copy and patch, its name entry's kana grid (10 rows of 32)
            new("FileSelectNamesTilemap", false, 0x8CDED1, 0x12D),
            new("CopyFile_HeaderStripe", false, 0x8CE2D7, 0xC1),
            new("CopyFile_CopyToMenuStripe", false, 0x8CCFDF, 0x47),
            new("CopyFile_TargetHeaderStripes", false, 0x8CE398, 0x7D),
            new("CopyFile_ConfirmationStripes", false, 0x8CD12A, 0x39),
            new("KILLFile_BlankNameStripes", false, 0x8CE0F7, 0x12D),
            new("KILL_OK_stripes", false, 0x8CD30C, 0x51),
            new("NameFile_CharacterLayout", false, 0x8CD7DF, 0x140),
            // its tile sets (00:E0B3, 00:DDD7, 00:DB97): its title and file screens' own (main 0x23, aux 0x51, sprites 0x7D)
            new("kMainTilesets", false, 0x80E0B3, 37 * 8),
            new("kAuxTilesets", false, 0x80DDD7, 82 * 4),
            new("kSpriteTilesets", false, 0x80DB97, 144 * 4),
        },
        CodeConstants = new (string, byte[])[]
        {
            // the title's triangles: OBJ priority 2 (its 0C:C5DD, 0C:C65D: flags 2B / 6B)
            ("kIntroSprite0_Left_Ents", TitleTriangle(false, 0x2b)),
            ("kIntroSprite0_Right_Ents", TitleTriangle(true, 0x6b)),
            // its copyright line: ten tiles at x 0x58 (0C:C76F, 0C:C757)
            ("kIntroSprite2_Ents", new byte[] { 0x40, 0x41, 0x42, 0x43, 0x44, 0x50, 0x51, 0x52, 0x53, 0x54 }
                .SelectMany((c, i) => new byte[] { (byte)(8 * i), 0, c, 0x0a, 0 }).ToArray()),
            ("kIntroCopyright_X", new byte[] { 0x58 }),
            // its attract mode's texts stay as long as they are written (0C:EDBF, 0C:EF19, 0C:EFAB)
            ("kAttract_LegendFrames", Words(0x0e9c)),
            ("kAttract_ThroneRoomTextFrames", Words(0xc0)),
            ("kAttract_PrisonTextFrames", Words(0xd0)),
            ("kEnding_Credits_Lines", Words(392)),   // its credits' lines (0E:E820)
        },
    };

    /// <summary>Japan 1.1 (Rev 1): Japan 1.0's layout moved (tools/RomData/translate_layout.py from Japan 1.0, its pointer
    /// tables by find_layout.py), its code the CodeRevision jp11.</summary>
    public static readonly RomLayout Jp11 = new()
    {
        CodeRevision = "jp11",
        CreditsLetters = CreditsLettersJapanese,
        HudNoLatinLetters = true,
        NameFileRom = 0x8CD7FF, NameFileRomLength = 0x39C,
        MissingMessages = new[] { 11, 12 },   // the Y item's choice boxes (its choice reads no message)
        // its messages in bank 1C (no dictionary), its 11x16 font in bank 0E (jpdasm: Message_Data, TextGFX, TextCharMasks)
        OwnText = new OwnTextTables
        {
            Messages = 0x9C8000, MessagesEnd = 0x9CF356, FontGfx = 0x8E8000, FontGfxEnd = 0x8EB844, FontMasks = 0x8EB844, FontMasksSize = 5 * 0x200,
        },
        SoundBankIntro = 0x998000, SoundBankIndoor = 0x9b8000, SoundBankEnding = 0x9ad380,

        OwAreaHeads = 0x82A4E9, OwIsSmall = 0x82F5F1, OwAuxTileTheme = 0x80FC9C, OwBgPalettes = 0x80FD1C, OwSignText = 0x87F51D,
        OwMusicSets = 0, OwMusicSets2 = 0, OwSecretsOffs = 0x9BC2F9,   // (no song list: its code's rules)
        OwSpritesBeginning = 0x89C881, OwSpritesFirstPart = 0x89C901, OwSpritesSecondPart = 0x89CA21,
        OwSpriteGfx = 0x80FA41, OwSpritePalettes = 0x80FB41,
        OwEntranceArea = 0x9BB96F, OwEntrancePos = 0x9BBA71, OwEntranceId = 0x9BBB73,
        OwHolePos = 0x9BB800, OwHoleArea = 0x9BB826, OwHoleEntrance = 0x9BB84C,
        OwHibytesPtrs = 0x82F6B1, OwLobytesPtrs = 0x82F891, Map8DataToTileAttr = 0x8FFD94, SomeTileAttr = 0x9bf110,
        // the exits, the special areas' and the travel tables: 0x29C before the USA's
        OwExits = new ExitTables
        {
            Room = 0x82DAEE, ScreenIndex = 0x82DB8C, LoadOffs = 0x82DBDB, ScrollY = 0x82DC79, ScrollX = 0x82DD17,
            PosY = 0x82DDB5, PosX = 0x82DE53, CameraY = 0x82DEF1, CameraX = 0x82DF8F, Unk1 = 0x82E02D, Unk3 = 0x82E07C,
            NormalDoor = 0x82E0CB, FancyDoor = 0x82E169,
        },
        OwSpecialExits = new SpecialExitTables
        {
            Dir = 0x82E565, SprGfx = 0x82E575, AuxGfx = 0x82E585, PalBg = 0x82E595, PalSpr = 0x82E5A5,
            Top = 0x82E445, Bottom = 0x82E465, Left = 0x82E485, Right = 0x82E4A5, LeftEdgeOfMap = 0x82E545,
            Unk4 = 0x82E4C5, Unk6 = 0x82E4E5, Unk5 = 0x82E505, Unk7 = 0x82E525,
        },
        OwTravel = new TravelTables
        {
            ScreenIndex = 0x82E849, LoadOffs = 0x82E86B, ScrollY = 0x82E88D, ScrollX = 0x82E8AF, PosY = 0x82E8D1,
            PosX = 0x82E8F3, CameraY = 0x82E915, CameraX = 0x82E937, Unk1 = 0x82E959, Unk3 = 0x82E97B, WhirlpoolSrcArea = 0x82EA5C,
        },

        RoomData = 0x1f8000, RoomHeaderBank = 0x40000, RoomHeaderOffs = 0x4F042, RoomHeaderNone = 0x4FB2F, RoomHeaderZeros = 0x82EB29,
        RoomSprites = 0x89D62E, RoomTeleMsg = 0x87F61D, RoomSecrets = 0x81DB67,
        Chests = 0x81E96C, PitsHurtPlayer = 0x80990C, OverlayRooms = 0x84E800, DefaultRooms = 0x84EA6F, StartingPointEntrance = 0x82D9A4,
        DungAttrsForTileOffs = 0x8FF780, DungAttrsForTile = 0x8FF92A, MovableBlockDataInit = 0x84ED1E, TorchDataInit = 0x84EEAA, TorchDataJunk = 0x84EFCA,
        Entrances = new EntranceTables
        {
            Room = 0x82C577, RelativeCoords = 0x82C681, ScrollX = 0x82CAA9, ScrollY = 0x82CBB3, PlayerY = 0x82CCBD, PlayerX = 0x82CDC7,
            CameraX = 0x82CFDB, CameraY = 0x82CED1, Blockset = 0x82D0E5, Floor = 0x82D16A, Palace = 0x82D1EF, DoorwayOrientation = 0x82D274,
            StartingBg = 0x82D2F9, Quadrant1 = 0x82D37E, Quadrant2 = 0x82D403, DoorSettings = 0x82D488, Music = 0x82D592,
        },
        StartingPoints = new EntranceTables
        {
            Room = 0x82D8D2, RelativeCoords = 0x82D8E0, ScrollX = 0x82D918, ScrollY = 0x82D926, PlayerY = 0x82D934, PlayerX = 0x82D942,
            CameraX = 0x82D95E, CameraY = 0x82D950, Blockset = 0x82D96C, Floor = 0x82D973, Palace = 0x82D97A, DoorwayOrientation = 0,
            StartingBg = 0x82D981, Quadrant1 = 0x82D988, Quadrant2 = 0x82D98F, DoorSettings = 0x82D996, Music = 0x82D9B2,
        },
        DungMapFloorLayout = 0x8AF615, DungMapTiles = 0x8AFBF4, DungMapBank = 0xa0000,
        DungMapSizes = new[] { 75, 125, 50, 75, 175, 75, 50, 75, 50, 200, 150, 75, 100, 200 },

        GfxPtrTable = 0x80CFC0,
        BgTilemapTable = 0x80937B,
        Map32ToMap16 = new[] { 0x838000, 0x83B400, 0x848000, 0x84B400 },
        // its 32x32 and 16x16 tiles are the USA's (the 16x16 ones Japan 1.0 lacked added where the USA has them)
        EnemyDamageData = 0x83E800,
        LinkGraphics = 0x108000,
        Misc = new Raw[]
        {
            new("kOverworldMapGfx", false, 0x18c000, 0x4000),
            new("kLightOverworldTilemap", false, 0xac739, 4096),
            new("kDarkOverworldTilemap", false, 0xad739, 1024),
            new("kPredefinedTileData", true, 0x9B52, 6438),
            new("kMap16ToMap8", true, 0x8f8000, 3752 * 4),
            new("kGeneratedWishPondItem", false, 0x888450, 256),
            new("kGeneratedBombosArr", false, 0x8890FC, 256),
            new("kGeneratedEndSequence15", false, 0x8ED755, 256),
            new("kEnding_Credits_Text", false, 0x8EDBA8, 1989),
            new("kEnding_Credits_Offs", true, 0x8EE319, 392),   // (two lines fewer than the USA's: 0E:E820, 0E:E828)
            new("kEnding_MapData", true, 0x8EDA68, 160),   // the credits' letters' tiles (its Credits_CharacterToTile)
            new("kEnding0_Offs", true, 0x8EECC0, 17),
            new("kEnding0_Data", false, 0x8EE924, 924),   // (seven letters more than the USA's)
            new("kPalette_DungBgMain", true, 0x9BD734, 1800),
            new("kPalette_MainSpr", true, 0x9BD218, 120),
            new("kPalette_ArmorAndGloves", true, 0x9BD308, 75),
            new("kPalette_Sword", true, 0x9BD630, 12),
            new("kPalette_Shield", true, 0x9BD648, 12),
            new("kPalette_SpriteAux3", true, 0x9BD39E, 84),
            new("kPalette_MiscSprite_Indoors", true, 0x9BD446, 77),
            new("kPalette_SpriteAux1", true, 0x9BD4E0, 168),
            new("kPalette_OverworldBgMain", true, 0x9BE6C8, 210),
            new("kPalette_OverworldBgAux12", true, 0x9BE86C, 420),
            new("kPalette_OverworldBgAux3", true, 0x9BE604, 98),
            new("kPalette_PalaceMapBg", true, 0x9BE544, 96),
            new("kPalette_PalaceMapSpr", true, 0x9BD70A, 21),
            new("kHudPalData", true, 0x9BD660, 64),
            new("kOverworldMapPaletteData", true, 0x8ADB39, 256),
        },
        // the code's tables it holds its own way
        CodeTables = new Raw[]
        {
            new("kAttract_Var7_ThroneRoom", true, 0x8CF125, 1),   // its throne room's last sprite set (.pointer_size)
            new("kAttract_Var7_ZeldaPrison", true, 0x8CF2B0, 1),   // its altar scene's set (LDA #AttractAgahnimOAM.size)
            new("kAttract_Legendgraphics_3", false, 0x8CFC7E, 266),   // the legend's 4th picture (its last byte its own)
            // the item menu's words in kana (two rows: the dakuten above): its items, its actions (jpdasm bank 0D)
            new("kHudItemText", true, 0x8DF1C9, 320),
            new("kHudBottlesItemText", true, 0x8DF449, 128),
            new("kHudMushroomItemText", true, 0x8DF549, 16),
            new("kHudFluteItemText", true, 0x8DF569, 32),
            new("kHudMirrorItemText", true, 0x8DF5A9, 16),
            new("kHudBowItemText", true, 0x8DF5E9, 48),
            new("kHudGlovesText", true, 0x8DF951, 20),
            new("kHudAbilityText", true, 0x8DF979, 80),
            new("kIntroSprite0_YLimit", false, 0x8CC5C1, 3),   // where the title's triangles stop (IntroTriangle_MoveIntoPlace)
            new("kIntroSprite3_X", false, 0x8CC80C, 4),   // the title's sparkles beside its logo
            new("kIntroSprite3_Y", false, 0x8CC810, 4),
            new("kEnding_Digits_ScrollY", true, 0x8EE629, 14),   // its credits' lines of the death counts
            new("kEnding_Credits_DigitChar", true, 0x8EE7DC, 2),
            // its file select's own routines (the game's SelectFile.Japanese.cs, by jpdasm's labels, bank 0C): the
            // stripes they copy and patch, its name entry's kana grid (10 rows of 32)
            new("FileSelectNamesTilemap", false, 0x8CDEF1, 0x12D),
            new("CopyFile_HeaderStripe", false, 0x8CE2F7, 0xC1),
            new("CopyFile_CopyToMenuStripe", false, 0x8CCFFF, 0x47),
            new("CopyFile_TargetHeaderStripes", false, 0x8CE3B8, 0x7D),
            new("CopyFile_ConfirmationStripes", false, 0x8CD14A, 0x39),
            new("KILLFile_BlankNameStripes", false, 0x8CE117, 0x12D),
            new("KILL_OK_stripes", false, 0x8CD32C, 0x51),
            new("NameFile_CharacterLayout", false, 0x8CD7FF, 0x140),
            // its tile sets (00:E0B3, 00:DDD7, 00:DB97): its title and file screens' own (main 0x23, aux 0x51, sprites 0x7D)
            new("kMainTilesets", false, 0x80E0B3, 37 * 8),
            new("kAuxTilesets", false, 0x80DDD7, 82 * 4),
            new("kSpriteTilesets", false, 0x80DB97, 144 * 4),
        },
        CodeConstants = new (string, byte[])[]
        {
            // the title's triangles: OBJ priority 2 (its 0C:C5DD, 0C:C65D: flags 2B / 6B)
            ("kIntroSprite0_Left_Ents", TitleTriangle(false, 0x2b)),
            ("kIntroSprite0_Right_Ents", TitleTriangle(true, 0x6b)),
            // its copyright line: ten tiles at x 0x58 (0C:C76F, 0C:C757)
            ("kIntroSprite2_Ents", new byte[] { 0x40, 0x41, 0x42, 0x43, 0x44, 0x50, 0x51, 0x52, 0x53, 0x54 }
                .SelectMany((c, i) => new byte[] { (byte)(8 * i), 0, c, 0x0a, 0 }).ToArray()),
            ("kIntroCopyright_X", new byte[] { 0x58 }),
            // its attract mode's texts stay as long as they are written (0C:EDBF, 0C:EF19, 0C:EFAB)
            ("kAttract_LegendFrames", Words(0x0e9c)),
            ("kAttract_ThroneRoomTextFrames", Words(0xc0)),
            ("kAttract_PrisonTextFrames", Words(0xd0)),
            ("kEnding_Credits_Lines", Words(392)),   // its credits' lines (0E:E820)
        },
    };

    /// <summary>Japan 1.2 (Rev 2): Japan 1.1's layout, its bank 01's tables two bytes further (tools/RomData/
    /// translate_layout.py from Japan 1.1), its code the CodeRevision jp12.</summary>
    public static readonly RomLayout Jp12 = new()
    {
        CodeRevision = "jp12",
        CreditsLetters = CreditsLettersJapanese,
        HudNoLatinLetters = true,
        NameFileRom = 0x8CD7FF, NameFileRomLength = 0x39C,
        MissingMessages = new[] { 11, 12 },   // the Y item's choice boxes (its choice reads no message)
        // its messages in bank 1C (no dictionary), its 11x16 font in bank 0E (jpdasm: Message_Data, TextGFX, TextCharMasks)
        OwnText = new OwnTextTables
        {
            Messages = 0x9C8000, MessagesEnd = 0x9CF356, FontGfx = 0x8E8000, FontGfxEnd = 0x8EB844, FontMasks = 0x8EB844, FontMasksSize = 5 * 0x200,
        },
        SoundBankIntro = 0x998000, SoundBankIndoor = 0x9b8000, SoundBankEnding = 0x9ad380,

        OwAreaHeads = 0x82A4F0, OwIsSmall = 0x82F5F1, OwAuxTileTheme = 0x80FC9C, OwBgPalettes = 0x80FD1C, OwSignText = 0x87F51D,
        OwMusicSets = 0, OwMusicSets2 = 0, OwSecretsOffs = 0x9BC2F9,   // (no song list: its code's rules)
        OwSpritesBeginning = 0x89C881, OwSpritesFirstPart = 0x89C901, OwSpritesSecondPart = 0x89CA21,
        OwSpriteGfx = 0x80FA41, OwSpritePalettes = 0x80FB41,
        OwEntranceArea = 0x9BB96F, OwEntrancePos = 0x9BBA71, OwEntranceId = 0x9BBB73,
        OwHolePos = 0x9BB800, OwHoleArea = 0x9BB826, OwHoleEntrance = 0x9BB84C,
        OwHibytesPtrs = 0x82F6B1, OwLobytesPtrs = 0x82F891, Map8DataToTileAttr = 0x8FFD94, SomeTileAttr = 0x9bf110,
        // the exits, the special areas' and the travel tables: 0x29C before the USA's
        OwExits = new ExitTables
        {
            Room = 0x82DAEE, ScreenIndex = 0x82DB8C, LoadOffs = 0x82DBDB, ScrollY = 0x82DC79, ScrollX = 0x82DD17,
            PosY = 0x82DDB5, PosX = 0x82DE53, CameraY = 0x82DEF1, CameraX = 0x82DF8F, Unk1 = 0x82E02D, Unk3 = 0x82E07C,
            NormalDoor = 0x82E0CB, FancyDoor = 0x82E169,
        },
        OwSpecialExits = new SpecialExitTables
        {
            Dir = 0x82E565, SprGfx = 0x82E575, AuxGfx = 0x82E585, PalBg = 0x82E595, PalSpr = 0x82E5A5,
            Top = 0x82E445, Bottom = 0x82E465, Left = 0x82E485, Right = 0x82E4A5, LeftEdgeOfMap = 0x82E545,
            Unk4 = 0x82E4C5, Unk6 = 0x82E4E5, Unk5 = 0x82E505, Unk7 = 0x82E525,
        },
        OwTravel = new TravelTables
        {
            ScreenIndex = 0x82E849, LoadOffs = 0x82E86B, ScrollY = 0x82E88D, ScrollX = 0x82E8AF, PosY = 0x82E8D1,
            PosX = 0x82E8F3, CameraY = 0x82E915, CameraX = 0x82E937, Unk1 = 0x82E959, Unk3 = 0x82E97B, WhirlpoolSrcArea = 0x82EA5C,
        },

        RoomData = 0x1f8000, RoomHeaderBank = 0x40000, RoomHeaderOffs = 0x4F042, RoomHeaderNone = 0x4FB2F, RoomHeaderZeros = 0x82EB29,
        RoomSprites = 0x89D62E, RoomTeleMsg = 0x87F61D, RoomSecrets = 0x81DB69,
        Chests = 0x81E96E, PitsHurtPlayer = 0x80990C, OverlayRooms = 0x84E800, DefaultRooms = 0x84EA6F, StartingPointEntrance = 0x82D9A4,
        DungAttrsForTileOffs = 0x8FF780, DungAttrsForTile = 0x8FF92A, MovableBlockDataInit = 0x84ED1E, TorchDataInit = 0x84EEAA, TorchDataJunk = 0x84EFCA,
        Entrances = new EntranceTables
        {
            Room = 0x82C577, RelativeCoords = 0x82C681, ScrollX = 0x82CAA9, ScrollY = 0x82CBB3, PlayerY = 0x82CCBD, PlayerX = 0x82CDC7,
            CameraX = 0x82CFDB, CameraY = 0x82CED1, Blockset = 0x82D0E5, Floor = 0x82D16A, Palace = 0x82D1EF, DoorwayOrientation = 0x82D274,
            StartingBg = 0x82D2F9, Quadrant1 = 0x82D37E, Quadrant2 = 0x82D403, DoorSettings = 0x82D488, Music = 0x82D592,
        },
        StartingPoints = new EntranceTables
        {
            Room = 0x82D8D2, RelativeCoords = 0x82D8E0, ScrollX = 0x82D918, ScrollY = 0x82D926, PlayerY = 0x82D934, PlayerX = 0x82D942,
            CameraX = 0x82D95E, CameraY = 0x82D950, Blockset = 0x82D96C, Floor = 0x82D973, Palace = 0x82D97A, DoorwayOrientation = 0,
            StartingBg = 0x82D981, Quadrant1 = 0x82D988, Quadrant2 = 0x82D98F, DoorSettings = 0x82D996, Music = 0x82D9B2,
        },
        DungMapFloorLayout = 0x8AF615, DungMapTiles = 0x8AFBF4, DungMapBank = 0xa0000,
        DungMapSizes = new[] { 75, 125, 50, 75, 175, 75, 50, 75, 50, 200, 150, 75, 100, 200 },

        GfxPtrTable = 0x80CFC0,
        BgTilemapTable = 0x80937B,
        Map32ToMap16 = new[] { 0x838000, 0x83B400, 0x848000, 0x84B400 },
        // its 32x32 and 16x16 tiles are the USA's (the 16x16 ones Japan 1.0 lacked added where the USA has them)
        EnemyDamageData = 0x83E800,
        LinkGraphics = 0x108000,
        Misc = new Raw[]
        {
            new("kOverworldMapGfx", false, 0x18c000, 0x4000),
            new("kLightOverworldTilemap", false, 0xac739, 4096),
            new("kDarkOverworldTilemap", false, 0xad739, 1024),
            new("kPredefinedTileData", true, 0x9B52, 6438),
            new("kMap16ToMap8", true, 0x8f8000, 3752 * 4),
            new("kGeneratedWishPondItem", false, 0x888450, 256),
            new("kGeneratedBombosArr", false, 0x8890FC, 256),
            new("kGeneratedEndSequence15", false, 0x8ED755, 256),
            new("kEnding_Credits_Text", false, 0x8EDBA8, 1989),
            new("kEnding_Credits_Offs", true, 0x8EE319, 392),   // (two lines fewer than the USA's: 0E:E820, 0E:E828)
            new("kEnding_MapData", true, 0x8EDA68, 160),   // the credits' letters' tiles (its Credits_CharacterToTile)
            new("kEnding0_Offs", true, 0x8EECC0, 17),
            new("kEnding0_Data", false, 0x8EE924, 924),   // (seven letters more than the USA's)
            new("kPalette_DungBgMain", true, 0x9BD734, 1800),
            new("kPalette_MainSpr", true, 0x9BD218, 120),
            new("kPalette_ArmorAndGloves", true, 0x9BD308, 75),
            new("kPalette_Sword", true, 0x9BD630, 12),
            new("kPalette_Shield", true, 0x9BD648, 12),
            new("kPalette_SpriteAux3", true, 0x9BD39E, 84),
            new("kPalette_MiscSprite_Indoors", true, 0x9BD446, 77),
            new("kPalette_SpriteAux1", true, 0x9BD4E0, 168),
            new("kPalette_OverworldBgMain", true, 0x9BE6C8, 210),
            new("kPalette_OverworldBgAux12", true, 0x9BE86C, 420),
            new("kPalette_OverworldBgAux3", true, 0x9BE604, 98),
            new("kPalette_PalaceMapBg", true, 0x9BE544, 96),
            new("kPalette_PalaceMapSpr", true, 0x9BD70A, 21),
            new("kHudPalData", true, 0x9BD660, 64),
            new("kOverworldMapPaletteData", true, 0x8ADB39, 256),
        },
        // the code's tables it holds its own way
        CodeTables = new Raw[]
        {
            new("kAttract_Var7_ThroneRoom", true, 0x8CF125, 1),   // its throne room's last sprite set (.pointer_size)
            new("kAttract_Var7_ZeldaPrison", true, 0x8CF2B0, 1),   // its altar scene's set (LDA #AttractAgahnimOAM.size)
            new("kAttract_Legendgraphics_3", false, 0x8CFC7E, 266),   // the legend's 4th picture (its last byte its own)
            // the item menu's words in kana (two rows: the dakuten above): its items, its actions (jpdasm bank 0D)
            new("kHudItemText", true, 0x8DF1C9, 320),
            new("kHudBottlesItemText", true, 0x8DF449, 128),
            new("kHudMushroomItemText", true, 0x8DF549, 16),
            new("kHudFluteItemText", true, 0x8DF569, 32),
            new("kHudMirrorItemText", true, 0x8DF5A9, 16),
            new("kHudBowItemText", true, 0x8DF5E9, 48),
            new("kHudGlovesText", true, 0x8DF951, 20),
            new("kHudAbilityText", true, 0x8DF979, 80),
            new("kIntroSprite0_YLimit", false, 0x8CC5C1, 3),   // where the title's triangles stop (IntroTriangle_MoveIntoPlace)
            new("kIntroSprite3_X", false, 0x8CC80C, 4),   // the title's sparkles beside its logo
            new("kIntroSprite3_Y", false, 0x8CC810, 4),
            new("kEnding_Digits_ScrollY", true, 0x8EE629, 14),   // its credits' lines of the death counts
            new("kEnding_Credits_DigitChar", true, 0x8EE7DC, 2),
            // its file select's own routines (the game's SelectFile.Japanese.cs, by jpdasm's labels, bank 0C): the
            // stripes they copy and patch, its name entry's kana grid (10 rows of 32)
            new("FileSelectNamesTilemap", false, 0x8CDEF1, 0x12D),
            new("CopyFile_HeaderStripe", false, 0x8CE2F7, 0xC1),
            new("CopyFile_CopyToMenuStripe", false, 0x8CCFFF, 0x47),
            new("CopyFile_TargetHeaderStripes", false, 0x8CE3B8, 0x7D),
            new("CopyFile_ConfirmationStripes", false, 0x8CD14A, 0x39),
            new("KILLFile_BlankNameStripes", false, 0x8CE117, 0x12D),
            new("KILL_OK_stripes", false, 0x8CD32C, 0x51),
            new("NameFile_CharacterLayout", false, 0x8CD7FF, 0x140),
            // its tile sets (00:E0B3, 00:DDD7, 00:DB97): its title and file screens' own (main 0x23, aux 0x51, sprites 0x7D)
            new("kMainTilesets", false, 0x80E0B3, 37 * 8),
            new("kAuxTilesets", false, 0x80DDD7, 82 * 4),
            new("kSpriteTilesets", false, 0x80DB97, 144 * 4),
        },
        CodeConstants = new (string, byte[])[]
        {
            // the title's triangles: OBJ priority 2 (its 0C:C5DD, 0C:C65D: flags 2B / 6B)
            ("kIntroSprite0_Left_Ents", TitleTriangle(false, 0x2b)),
            ("kIntroSprite0_Right_Ents", TitleTriangle(true, 0x6b)),
            // its copyright line: ten tiles at x 0x58 (0C:C76F, 0C:C757)
            ("kIntroSprite2_Ents", new byte[] { 0x40, 0x41, 0x42, 0x43, 0x44, 0x50, 0x51, 0x52, 0x53, 0x54 }
                .SelectMany((c, i) => new byte[] { (byte)(8 * i), 0, c, 0x0a, 0 }).ToArray()),
            ("kIntroCopyright_X", new byte[] { 0x58 }),
            // its attract mode's texts stay as long as they are written (0C:EDBF, 0C:EF19, 0C:EFAB)
            ("kAttract_LegendFrames", Words(0x0e9c)),
            ("kAttract_ThroneRoomTextFrames", Words(0xc0)),
            ("kAttract_PrisonTextFrames", Words(0xd0)),
            ("kEnding_Credits_Lines", Words(392)),   // its credits' lines (0E:E820)
        },
    };

    /// <summary>The title's triangle, as the code's kIntroSprite0_Left/Right_Ents (x, y, tile, flags, ext): 16x16
    /// tiles 0x80.. in four rows, the right one mirrored.</summary>
    private static byte[] TitleTriangle(bool right, byte flags)
    {
        byte[] rows = { 0x80, 0xa0, 0x88, 0xa8 };
        var d = new List<byte>();
        for (int r = 0; r < 4; r++)
            for (int c = 0; c < 4; c++)
                d.AddRange(new[] { (byte)(right ? 48 - 16 * c : 16 * c), (byte)(16 * r), (byte)(rows[r] + 2 * c), flags, (byte)2 });
        return d.ToArray();
    }

    /// <summary>
    /// A Link to the Past (France): the same game, its data moved in its ROM (found by their contents and by the
    /// game's code that reads them, tools/RomData), its colours those of the PAL versions, its end's texts as tile
    /// words, its messages one fewer before the USA's fifth (the dialogue's own fix renumbers them).
    /// </summary>
    public static readonly RomLayout Fr = new()
    {
        CodeRevision = "fr",
        CreditsLetters = CreditsLettersEuropean, FontSecondHalf = 0x8CD6E8,
        CodeOperands = FranceOperands,
        NameFileRom = 0x8E982C, NameFileRomLength = 0x2D6,
        MissingMessages = new[] { 4 },   // the numbers' box (the dialogue's own fix renumbers them)
        SoundBankIntro = 0x998000, SoundBankIndoor = 0x9b8000, SoundBankEnding = 0x9ad380,

        OwAreaHeads = 0x82A611, OwIsSmall = 0x82F90F, OwAuxTileTheme = 0x8EFD10, OwBgPalettes = 0x8EFD90, OwSignText = 0x87F513,
        OwMusicSets = 0x82C328, OwMusicSets2 = 0x82C428, OwSecretsOffs = 0x9BC2F9,
        OwSpritesBeginning = 0x89C8A6, OwSpritesFirstPart = 0x89C926, OwSpritesSecondPart = 0x89CA46,
        OwSpriteGfx = 0x8CC330, OwSpritePalettes = 0x8CC430,
        OwEntranceArea = 0x9BB96F, OwEntrancePos = 0x9BBA71, OwEntranceId = 0x9BBB73,
        OwHolePos = 0x9BB800, OwHoleArea = 0x9BB826, OwHoleEntrance = 0x9BB84C,
        OwHibytesPtrs = 0x82F9CF, OwLobytesPtrs = 0x82FBAF, Map8DataToTileAttr = 0x80FBD9, SomeTileAttr = 0x9bf110,
        OwExits = new ExitTables
        {
            Room = 0x82DE0C, ScreenIndex = 0x82DEAA, LoadOffs = 0x82DEF9, ScrollY = 0x82DF97, ScrollX = 0x82E035,
            PosY = 0x82E0D3, PosX = 0x82E171, CameraY = 0x82E20F, CameraX = 0x82E2AD, Unk1 = 0x82E34B, Unk3 = 0x82E39A,
            NormalDoor = 0x82E3E9, FancyDoor = 0x82E487,
        },
        OwSpecialExits = new SpecialExitTables
        {
            Dir = 0x82E883, SprGfx = 0x82E893, AuxGfx = 0x82E8A3, PalBg = 0x82E8B3, PalSpr = 0x82E8C3,
            Top = 0x82E763, Bottom = 0x82E783, Left = 0x82E7A3, Right = 0x82E7C3, LeftEdgeOfMap = 0x82E863,
            Unk4 = 0x82E7E3, Unk6 = 0x82E803, Unk5 = 0x82E823, Unk7 = 0x82E843,
        },
        OwTravel = new TravelTables
        {
            ScreenIndex = 0x82EB67, LoadOffs = 0x82EB89, ScrollY = 0x82EBAB, ScrollX = 0x82EBCD, PosY = 0x82EBEF,
            PosX = 0x82EC11, CameraY = 0x82EC33, CameraX = 0x82EC55, Unk1 = 0x82EC77, Unk3 = 0x82EC99, WhirlpoolSrcArea = 0x82ED7A,
        },

        RoomData = 0x1f8000, RoomHeaderBank = 0x40000, RoomHeaderOffs = 0x4F4A2, RoomHeaderNone = 0x4FF8F, RoomHeaderZeros = 0x82EE47,
        RoomSprites = 0x89D653, RoomTeleMsg = 0x87F613, RoomSecrets = 0x81DB43,
        Chests = 0x81E948, PitsHurtPlayer = 0x8098AC, OverlayRooms = 0x84EC60, DefaultRooms = 0x84EECF, StartingPointEntrance = 0x82DCC2,
        DungAttrsForTileOffs = 0x80F780, DungAttrsForTile = 0x80F7AA, MovableBlockDataInit = 0x84F17E, TorchDataInit = 0x84F30A, TorchDataJunk = 0x84F42A,
        Entrances = new EntranceTables
        {
            Room = 0x82C895, RelativeCoords = 0x82C99F, ScrollX = 0x82CDC7, ScrollY = 0x82CED1, PlayerY = 0x82CFDB, PlayerX = 0x82D0E5,
            CameraX = 0x82D2F9, CameraY = 0x82D1EF, Blockset = 0x82D403, Floor = 0x82D488, Palace = 0x82D50D, DoorwayOrientation = 0x82D592,
            StartingBg = 0x82D617, Quadrant1 = 0x82D69C, Quadrant2 = 0x82D721, DoorSettings = 0x82D7A6, Music = 0x82D8B0,
        },
        StartingPoints = new EntranceTables
        {
            Room = 0x82DBF0, RelativeCoords = 0x82DBFE, ScrollX = 0x82DC36, ScrollY = 0x82DC44, PlayerY = 0x82DC52, PlayerX = 0x82DC60,
            CameraX = 0x82DC7C, CameraY = 0x82DC6E, Blockset = 0x82DC8A, Floor = 0x82DC91, Palace = 0x82DC98, DoorwayOrientation = 0,
            StartingBg = 0x82DC9F, Quadrant1 = 0x82DCA6, Quadrant2 = 0x82DCAD, DoorSettings = 0x82DCB4, Music = 0x82DCD0,
        },
        DungMapFloorLayout = 0x8AF622, DungMapTiles = 0x8AFC01, DungMapBank = 0xa0000,
        DungMapSizes = new[] { 75, 125, 50, 75, 175, 75, 50, 75, 50, 200, 150, 75, 100, 200 },

        GfxPtrTable = 0x80CF00,
        BgTilemapTable = 0x80932B,
        Map32ToMap16 = new[] { 0x838000, 0x83b410, 0x848000, 0x84b410 },
        Map32Groups = 2221,   // (its maps use 32x32 tiles up to 8880)
        EnemyDamageData = 0x8AFCF0,
        LinkGraphics = 0x108000,
        Misc = new Raw[]
        {
            new("kOverworldMapGfx", false, 0x18c000, 0x4000),
            new("kLightOverworldTilemap", false, 0xac707, 4096),
            new("kDarkOverworldTilemap", false, 0xad707, 1024),
            new("kPredefinedTileData", true, 0x9AF2, 6438),
            new("kMap16ToMap8", true, 0x8f8000, 3752 * 4),
            new("kGeneratedWishPondItem", false, 0x888450, 256),
            new("kGeneratedBombosArr", false, 0x8890FC, 256),
            new("kGeneratedEndSequence15", false, 0x8a950b, 256),
            new("kEnding_Credits_Text", false, 0x8EB178, 1989),
            new("kEnding_Credits_Offs", true, 0x8EB93d, 394),
            new("kEnding_MapData", true, 0x8EB038, 160),
            new("kEnding0_Offs", true, 0x8EC2E1, 17),
            new("kEnding0_Data", false, 0x8EBF4C, 917),
            new("kPalette_DungBgMain", true, 0x9BD734, 1800),
            new("kPalette_MainSpr", true, 0x9BD218, 120),
            new("kPalette_ArmorAndGloves", true, 0x9BD308, 75),
            new("kPalette_Sword", true, 0x9BD630, 12),
            new("kPalette_Shield", true, 0x9BD648, 12),
            new("kPalette_SpriteAux3", true, 0x9BD39E, 84),
            new("kPalette_MiscSprite_Indoors", true, 0x9BD446, 77),
            new("kPalette_SpriteAux1", true, 0x9BD4E0, 168),
            new("kPalette_OverworldBgMain", true, 0x9BE6C8, 210),
            new("kPalette_OverworldBgAux12", true, 0x9BE86C, 420),
            new("kPalette_OverworldBgAux3", true, 0x9BE604, 98),
            new("kPalette_PalaceMapBg", true, 0x9BE544, 96),
            new("kPalette_PalaceMapSpr", true, 0x9BD70A, 21),
            new("kHudPalData", true, 0x9BD660, 64),
            new("kOverworldMapPaletteData", true, 0x8ADB07, 256),
        },
        // the end's texts: tile words, made into the USA form (EndingText)
        Ending = new EndingWords { CreditsText = 0x8A981E, CreditsOffs = 0x8AA6A9, Ending0Offs = 0x8AB40A, Ending0Data = 0x8AACDE, FillWord = 0x3CA9 },
        // its 16x16 tiles: nine moved (tools/RomData: the two tables aligned); its own ones where the USA's it lacks were
        Map16Renumber = new (int, int, int)[]
        {
            (0x000, 0x000, 0xb13), (0xb15, 0xb13, 0x00b), (0xb13, 0xb1e, 2), (0xb20, 0xb20, 2), (0xb24, 0xb22, 7),
            (0xb22, 0xb29, 2), (0xb2b, 0xb2b, 0x01b), (0xb46, 0xb46, 1), (0xcfd, 0xb47, 1), (0xb47, 0xb48, 0x1b6),
            (0xcfe, 0xcfe, 0x01f), (0xd21, 0xd1d, 0x187), (0xd1d, 0xea4, 4),
        },
        // the code's tables it holds its own way: its words in tiles (the HUD, the item menu, the file select), its colours
        CodeTables = new Raw[]
        {
            new("kHudAbilityText", true, 0x8DF881, 80),
            new("kHudGlovesText", true, 0x8DF859, 20),
            new("kProgressIconPendantsBg", true, 0x8DE788, 90),
            new("kProgressIconCrystalsBg", true, 0x8DE83C, 90),
            new("kHudItemText", true, 0x8DF0F1, 320),
            new("kHudBottlesItemText", true, 0x8DF371, 128),
            new("kHudMushroomItemText", true, 0x8DF471, 16),
            new("kHudFluteItemText", true, 0x8DF491, 32),
            new("kHudMirrorItemText", true, 0x8DF4D1, 16),
            new("kHudBowItemText", true, 0x8DF4F1, 48),
            new("kHudEquipmentDungeonItemText", true, 0x8DEC31, 16),
            new("kSelectFile_Gfx0", false, 0x8EA0C3, 248),
            new("kSelectFile_Func3_Data", false, 0x8EA298, 253),
            new("kCopyFile_SelectionAndBlinker_Tab", false, 0x8EA5FC, 173),
            new("kCopyFile_SelectionAndBlinker_Tab1", false, 0x8E8FF1, 73),
            new("kCopyFile_TargetSelectionAndBlink_Tab0", false, 0x8EA6A9, 133),
            new("kCopyFile_TargetSelectionAndBlink_Tab2", false, 0x8E913D, 61),
            new("kKILLFile_ChooseTarget_Tab", false, 0x8EA486, 253),
            new("kKILLFile_ChooseTarget_Tab2", false, 0x8E932D, 73),
            new("kAttract_Legendgraphics_0", false, 0x8EBA97, 158),
            new("kAttract_Legendgraphics_1", false, 0x8EBB34, 238),
            new("kAttract_Legendgraphics_2", false, 0x8EBC21, 200),
            new("kAttract_Legendgraphics_3", false, 0x8EBCE8, 266),
            new("kDwPaletteAnim", true, 0x81FE88, 35),
            new("kDwPaletteAnim2", true, 0x81FECE, 40),
            new("kCrystalMaiden_Pal", true, 0x9ECCD3, 8),
            new("kPolyhedralPalette", true, 0x8E825F, 8),   // the Triforce's colours (title, end), read by its 8E81F7
            new("kNamePlayer_Tab3", false, 0x8E982C, 128),   // the name grid: the letters' tiles themselves
            new("kCopyFile_SelectionAndBlinker_FaerieX", false, 0x8E8FE9, 4),   // the fairy beside its longer words
            new("kCopyFile_TargetSelectionAndBlink_FaerieX", false, 0x8E917A, 3),
            new("kEnding_Credits_DigitChar", true, 0x8AAB90, 2),   // the credits' death counts: its digits' tiles
            new("kDungMap_Tab3", false, 0x8AE146, 16),   // the dungeon map's LEVEL label: its stripes one word longer
            new("kDungMap_Tab4", false, 0x8AE156, 16),
        },
        CodeConstants = new (string, byte[])[]
        {
            ("kCreditsTextColor", new byte[] { 0x84, 0x30 }),   // the credits' text colour, set as each scene loads (02:85BB)
            ("kNameFile_BarTop", new byte[] { 0x82 }),   // the name screen's bar stopped above the grid at y 0x82 (0E:99D9)
            ("kHudItemLabel", new byte[0]),   // the item menu's ITEM and DO: it writes no such words
            ("kHudDoLabel", new byte[0]),
            ("kNamePlayer_Codes", new byte[] { 0xbf, 0x84, 0x8a, 1 }),   // the grid's <-, ->, END; a letter kept as its tile
            ("kNameFilter", new byte[] { 0x81, 0x4d, 0x71, 0x72, 0x73 }),   // a name's letters to the dialogue's (its 8CD969)
            // the floor shown in a dungeon: its letters around the number (E, S), its ground floor RC (its 8EFEAC routine)
            ("kHudFloorIndicator_Base", Words(0x24aa, 0x207f, 0xa4aa, 0x2520)),
            ("kHudFloorIndicator_Ground", Words(0x250f, 0x251e, 0x251f, 0xa51e)),
            // the dungeon map's floors the same way: its boxes' tiles -, E, R, C (8AEC1A); its list's words -, R, C, E (8AE4F9)
            ("kDungMapFloorsPal", Words(0x17, 0x18, 0x1c, 0x1d, 0x1f17, 0x1f1c, 0x1f1d, 0x1f18)),
        },
        CodeTablePrefixes = new Raw[]
        {
            new("kHudTilemapRightPart", true, 0x8DFDC7, 12),   // its first line: -VIE-
        },
        // its file select, name and title screens put their text layer at 0x7800 (the USA's: 0x6000)
        TextLayerMove = (0x7800, 0x6000, 0x800),
        CodeTableStripes = new[]
        {
            "kSelectFile_Gfx0", "kSelectFile_Func3_Data", "kCopyFile_SelectionAndBlinker_Tab", "kCopyFile_SelectionAndBlinker_Tab1",
            "kCopyFile_TargetSelectionAndBlink_Tab0", "kCopyFile_TargetSelectionAndBlink_Tab2", "kKILLFile_ChooseTarget_Tab",
            "kKILLFile_ChooseTarget_Tab2", "kAttract_Legendgraphics_0", "kAttract_Legendgraphics_1", "kAttract_Legendgraphics_2",
            "kAttract_Legendgraphics_3", "kDungMap_Tab3", "kDungMap_Tab4",
        },
    };

    /// <summary>Canada (NTSC, French): the France one's layout moved (tools/RomData/translate_layout.py from France), its
    /// code's own operands (CodeOperands), its code the CodeRevision fc.</summary>
    public static readonly RomLayout Fc = new()
    {
        CodeRevision = "fc",
        CreditsLetters = CreditsLettersEuropean, FontSecondHalf = 0x8CE078,
        CodeOperands = CanadaOperands,
        NameFileRom = 0x8E982C, NameFileRomLength = 0x2D6,
        MissingMessages = new[] { 4 },   // the numbers' box (the dialogue's own fix renumbers them)
        SoundBankIntro = 0x998000, SoundBankIndoor = 0x9b8000, SoundBankEnding = 0x9ad380,

        OwAreaHeads = 0x82A6A8, OwIsSmall = 0x82F90F, OwAuxTileTheme = 0x8CC5AC, OwBgPalettes = 0x8CC62C, OwSignText = 0x87F51D,
        OwMusicSets = 0x82C3BF, OwMusicSets2 = 0x82C4BF, OwSecretsOffs = 0x9BC2F9,
        OwSpritesBeginning = 0x89C885, OwSpritesFirstPart = 0x89C905, OwSpritesSecondPart = 0x89CA25,
        OwSpriteGfx = 0x8CC351, OwSpritePalettes = 0x8CC451,
        OwEntranceArea = 0x9BB96F, OwEntrancePos = 0x9BBA71, OwEntranceId = 0x9BBB73,
        OwHolePos = 0x9BB800, OwHoleArea = 0x9BB826, OwHoleEntrance = 0x9BB84C,
        OwHibytesPtrs = 0x82F9CF, OwLobytesPtrs = 0x82FBAF, Map8DataToTileAttr = 0x80FBC9, SomeTileAttr = 0x9bf110,
        OwExits = new ExitTables
        {
            Room = 0x82DE0C, ScreenIndex = 0x82DEAA, LoadOffs = 0x82DEF9, ScrollY = 0x82DF97, ScrollX = 0x82E035,
            PosY = 0x82E0D3, PosX = 0x82E171, CameraY = 0x82E20F, CameraX = 0x82E2AD, Unk1 = 0x82E34B, Unk3 = 0x82E39A,
            NormalDoor = 0x82E3E9, FancyDoor = 0x82E487,
        },
        OwSpecialExits = new SpecialExitTables
        {
            Dir = 0x82E883, SprGfx = 0x82E893, AuxGfx = 0x82E8A3, PalBg = 0x82E8B3, PalSpr = 0x82E8C3,
            Top = 0x82E763, Bottom = 0x82E783, Left = 0x82E7A3, Right = 0x82E7C3, LeftEdgeOfMap = 0x82E863,
            Unk4 = 0x82E7E3, Unk6 = 0x82E803, Unk5 = 0x82E823, Unk7 = 0x82E843,
        },
        OwTravel = new TravelTables
        {
            ScreenIndex = 0x82EB67, LoadOffs = 0x82EB89, ScrollY = 0x82EBAB, ScrollX = 0x82EBCD, PosY = 0x82EBEF,
            PosX = 0x82EC11, CameraY = 0x82EC33, CameraX = 0x82EC55, Unk1 = 0x82EC77, Unk3 = 0x82EC99, WhirlpoolSrcArea = 0x82ED7A,
        },

        RoomData = 0x1f8000, RoomHeaderBank = 0x40000, RoomHeaderOffs = 0x4F47C, RoomHeaderNone = 0x4FF69, RoomHeaderZeros = 0x82EE47,
        RoomSprites = 0x89D632, RoomTeleMsg = 0x87F61D, RoomSecrets = 0x81DB69,
        Chests = 0x81E96E, PitsHurtPlayer = 0x8098EC, OverlayRooms = 0x84EC3A, DefaultRooms = 0x84EEA9, StartingPointEntrance = 0x82DCC2,
        DungAttrsForTileOffs = 0x80F770, DungAttrsForTile = 0x80F79A, MovableBlockDataInit = 0x84F158, TorchDataInit = 0x84F2E4, TorchDataJunk = 0x84F404,
        Entrances = new EntranceTables
        {
            Room = 0x82C895, RelativeCoords = 0x82C99F, ScrollX = 0x82CDC7, ScrollY = 0x82CED1, PlayerY = 0x82CFDB, PlayerX = 0x82D0E5,
            CameraX = 0x82D2F9, CameraY = 0x82D1EF, Blockset = 0x82D403, Floor = 0x82D488, Palace = 0x82D50D, DoorwayOrientation = 0x82D592,
            StartingBg = 0x82D617, Quadrant1 = 0x82D69C, Quadrant2 = 0x82D721, DoorSettings = 0x82D7A6, Music = 0x82D8B0,
        },
        StartingPoints = new EntranceTables
        {
            Room = 0x82DBF0, RelativeCoords = 0x82DBFE, ScrollX = 0x82DC36, ScrollY = 0x82DC44, PlayerY = 0x82DC52, PlayerX = 0x82DC60,
            CameraX = 0x82DC7C, CameraY = 0x82DC6E, Blockset = 0x82DC8A, Floor = 0x82DC91, Palace = 0x82DC98, DoorwayOrientation = 0,
            StartingBg = 0x82DC9F, Quadrant1 = 0x82DCA6, Quadrant2 = 0x82DCAD, DoorSettings = 0x82DCB4, Music = 0x82DCD0,
        },
        DungMapFloorLayout = 0x8AF69E, DungMapTiles = 0x8AFC7D, DungMapBank = 0xa0000,
        DungMapSizes = new[] { 75, 125, 50, 75, 175, 75, 50, 75, 50, 200, 150, 75, 100, 200 },

        GfxPtrTable = 0x80CF26,
        BgTilemapTable = 0x80932B,
        Map32ToMap16 = new[] { 0x838000, 0x83b410, 0x848000, 0x84b410 },
        Map32Groups = 2221,   // (its maps use 32x32 tiles up to 8880)
        EnemyDamageData = 0x83E81E,
        LinkGraphics = 0x108000,
        Misc = new Raw[]
        {
            new("kOverworldMapGfx", false, 0x18c000, 0x4000),
            new("kLightOverworldTilemap", false, 0xAC727, 4096),
            new("kDarkOverworldTilemap", false, 0xAD727, 1024),
            new("kPredefinedTileData", true, 0x9B32, 6438),
            new("kMap16ToMap8", true, 0x8f8000, 3752 * 4),
            new("kGeneratedWishPondItem", false, 0x888450, 256),
            new("kGeneratedBombosArr", false, 0x8890FC, 256),
            new("kGeneratedEndSequence15", false, 0x8a950b, 256),
            new("kEnding_Credits_Text", false, 0x8EB173, 1989),
            new("kEnding_Credits_Offs", true, 0x8EB938, 394),
            new("kEnding_MapData", true, 0x8EB033, 160),
            new("kEnding0_Offs", true, 0x8A8321, 17),
            new("kEnding0_Data", false, 0x8EBF47, 917),
            new("kPalette_DungBgMain", true, 0x9BD734, 1800),
            new("kPalette_MainSpr", true, 0x9BD218, 120),
            new("kPalette_ArmorAndGloves", true, 0x9BD308, 75),
            new("kPalette_Sword", true, 0x9BD630, 12),
            new("kPalette_Shield", true, 0x9BD648, 12),
            new("kPalette_SpriteAux3", true, 0x9BD39E, 84),
            new("kPalette_MiscSprite_Indoors", true, 0x9BD446, 77),
            new("kPalette_SpriteAux1", true, 0x9BD4E0, 168),
            new("kPalette_OverworldBgMain", true, 0x9BE6C8, 210),
            new("kPalette_OverworldBgAux12", true, 0x9BE86C, 420),
            new("kPalette_OverworldBgAux3", true, 0x9BE604, 98),
            new("kPalette_PalaceMapBg", true, 0x9BE544, 96),
            new("kPalette_PalaceMapSpr", true, 0x9BD70A, 21),
            new("kHudPalData", true, 0x9BD660, 64),
            new("kOverworldMapPaletteData", true, 0x8ADB27, 256),
        },
        // the end's texts: tile words, made into the USA form (EndingText)
        Ending = new EndingWords { CreditsText = 0x8ED799, CreditsOffs = 0x8EE624, Ending0Offs = 0x8EF36C, Ending0Data = 0x8EEC40, FillWord = 0x3CA9 },
        // its 16x16 tiles: nine moved (tools/RomData: the two tables aligned); its own ones where the USA's it lacks were
        Map16Renumber = new (int, int, int)[]
        {
            (0x000, 0x000, 0xb13), (0xb15, 0xb13, 0x00b), (0xb13, 0xb1e, 2), (0xb20, 0xb20, 2), (0xb24, 0xb22, 7),
            (0xb22, 0xb29, 2), (0xb2b, 0xb2b, 0x01b), (0xb46, 0xb46, 1), (0xcfd, 0xb47, 1), (0xb47, 0xb48, 0x1b6),
            (0xcfe, 0xcfe, 0x01f), (0xd21, 0xd1d, 0x187), (0xd1d, 0xea4, 4),
        },
        // the code's tables it holds its own way: its words in tiles (the HUD, the item menu, the file select), its colours
        CodeTables = new Raw[]
        {
            new("kHudAbilityText", true, 0x8DF941, 80),
            new("kHudGlovesText", true, 0x8DF919, 20),
            new("kProgressIconPendantsBg", true, 0x8DE848, 90),
            new("kProgressIconCrystalsBg", true, 0x8DE8FC, 90),
            new("kHudItemText", true, 0x8DF1B1, 320),
            new("kHudBottlesItemText", true, 0x8DF431, 128),
            new("kHudMushroomItemText", true, 0x8DF531, 16),
            new("kHudFluteItemText", true, 0x8DF551, 32),
            new("kHudMirrorItemText", true, 0x8DF591, 16),
            new("kHudBowItemText", true, 0x8DF5B1, 48),
            new("kHudEquipmentDungeonItemText", true, 0x8DECF1, 16),
            new("kSelectFile_Gfx0", false, 0x8EA0BE, 248),
            new("kSelectFile_Func3_Data", false, 0x8EA293, 253),
            new("kCopyFile_SelectionAndBlinker_Tab", false, 0x8EA5F7, 173),
            new("kCopyFile_SelectionAndBlinker_Tab1", false, 0x8E8FF1, 73),
            new("kCopyFile_TargetSelectionAndBlink_Tab0", false, 0x8EA6A4, 133),
            new("kCopyFile_TargetSelectionAndBlink_Tab2", false, 0x8E913D, 61),
            new("kKILLFile_ChooseTarget_Tab", false, 0x8EA481, 253),
            new("kKILLFile_ChooseTarget_Tab2", false, 0x8E932D, 73),
            new("kAttract_Legendgraphics_0", false, 0x8EBA92, 158),
            new("kAttract_Legendgraphics_1", false, 0x8EBB2F, 238),
            new("kAttract_Legendgraphics_2", false, 0x8EBC1C, 200),
            new("kAttract_Legendgraphics_3", false, 0x8EBCE3, 266),
            new("kDwPaletteAnim", true, 0x8EF712, 35),
            new("kDwPaletteAnim2", true, 0x8EF758, 40),
            new("kCrystalMaiden_Pal", true, 0x9ECCD3, 8),
            new("kPolyhedralPalette", true, 0x8E825F, 8),   // the Triforce's colours (title, end), read by its 8E81F7
            new("kNamePlayer_Tab3", false, 0x8E982C, 128),   // the name grid: the letters' tiles themselves
            new("kCopyFile_SelectionAndBlinker_FaerieX", false, 0x8E8FE9, 4),   // the fairy beside its longer words
            new("kCopyFile_TargetSelectionAndBlink_FaerieX", false, 0x8E917A, 3),
            new("kEnding_Credits_DigitChar", true, 0x8EEAF2, 2),   // the credits' death counts: its digits' tiles
            new("kDungMap_Tab3", false, 0x8AE15D, 16),   // the dungeon map's LEVEL label: its stripes one word longer
            new("kDungMap_Tab4", false, 0x8AE16D, 16),
        },
        CodeConstants = new (string, byte[])[]
        {
            ("kHudItemLabel", new byte[0]),   // the item menu's ITEM and DO: it writes no such words
            ("kHudDoLabel", new byte[0]),
            ("kNamePlayer_Codes", new byte[] { 0xbf, 0x84, 0x8a, 1 }),   // the grid's <-, ->, END; a letter kept as its tile
            ("kNameFilter", new byte[] { 0x81, 0x4d, 0x71, 0x72, 0x73 }),   // a name's letters to the dialogue's (its 8CD969)
            // the floor shown in a dungeon: its letters around the number (E, S), its ground floor RC (its 8EFEAC routine)
            ("kHudFloorIndicator_Base", Words(0x24aa, 0x207f, 0xa4aa, 0x2520)),
            ("kHudFloorIndicator_Ground", Words(0x250f, 0x251e, 0x251f, 0xa51e)),
            // the dungeon map's floors the same way: its boxes' tiles -, E, R, C (8AEC1A); its list's words -, R, C, E (8AE4F9)
            ("kDungMapFloorsPal", Words(0x17, 0x18, 0x1c, 0x1d, 0x1f17, 0x1f1c, 0x1f1d, 0x1f18)),
        },
        CodeTablePrefixes = new Raw[]
        {
            new("kHudTilemapRightPart", true, 0x8DFE87, 12),   // its first line: -VIE-
        },
        // its file select, name and title screens put their text layer at 0x7800 (the USA's: 0x6000)
        TextLayerMove = (0x7800, 0x6000, 0x800),
        CodeTableStripes = new[]
        {
            "kSelectFile_Gfx0", "kSelectFile_Func3_Data", "kCopyFile_SelectionAndBlinker_Tab", "kCopyFile_SelectionAndBlinker_Tab1",
            "kCopyFile_TargetSelectionAndBlink_Tab0", "kCopyFile_TargetSelectionAndBlink_Tab2", "kKILLFile_ChooseTarget_Tab",
            "kKILLFile_ChooseTarget_Tab2", "kAttract_Legendgraphics_0", "kAttract_Legendgraphics_1", "kAttract_Legendgraphics_2",
            "kAttract_Legendgraphics_3", "kDungMap_Tab3", "kDungMap_Tab4",
        },
    };

    /// <summary>Europe (PAL, English): the USA's layout moved (tools/RomData/translate_layout.py from the USA, the
    /// overworld's sprite lists by their pointers: the France one's, a byte before), the France one's 16x16 tiles, its
    /// PAL code's own operands (CodeOperands), its code the CodeRevision eu.</summary>
    public static readonly RomLayout Eu = new()
    {
        CodeRevision = "eu",
        CodeOperands = EuropeOperands,
        NameFileRom = 0x8CD954, NameFileRomLength = 0x2D6,
        SoundBankIntro = 0x998000, SoundBankIndoor = 0x9b8000, SoundBankEnding = 0x9ad380,

        OwAreaHeads = 0x82A5F9, OwIsSmall = 0x82F88D, OwAuxTileTheme = 0x80FC9C, OwBgPalettes = 0x80FD1C, OwSignText = 0x87F513,
        OwMusicSets = 0x82C310, OwMusicSets2 = 0x82C410, OwSecretsOffs = 0x9BC2F9,
        OwSpritesBeginning = 0x89C8A5, OwSpritesFirstPart = 0x89C925, OwSpritesSecondPart = 0x89CA45,
        OwSpriteGfx = 0x80FA41, OwSpritePalettes = 0x80FB41,
        OwEntranceArea = 0x9BB96F, OwEntrancePos = 0x9BBA71, OwEntranceId = 0x9BBB73,
        OwHolePos = 0x9BB800, OwHoleArea = 0x9BB826, OwHoleEntrance = 0x9BB84C,
        OwHibytesPtrs = 0x82F94D, OwLobytesPtrs = 0x82FB2D, Map8DataToTileAttr = 0x8E9459, SomeTileAttr = 0x9bf110,
        OwExits = new ExitTables
        {
            Room = 0x82dd8a, ScreenIndex = 0x82DE28, LoadOffs = 0x82DE77, ScrollY = 0x82DF15, ScrollX = 0x82DFB3,
            PosY = 0x82E051, PosX = 0x82E0EF, CameraY = 0x82E18D, CameraX = 0x82E22B, Unk1 = 0x82E2C9, Unk3 = 0x82E318,
            NormalDoor = 0x82E367, FancyDoor = 0x82E405,
        },
        OwSpecialExits = new SpecialExitTables
        {
            Dir = 0x82E801, SprGfx = 0x82E811, AuxGfx = 0x82E821, PalBg = 0x82E831, PalSpr = 0x82E841,
            Top = 0x82e6e1, Bottom = 0x82e701, Left = 0x82e721, Right = 0x82e741, LeftEdgeOfMap = 0x82E7E1,
            Unk4 = 0x82e761, Unk6 = 0x82e781, Unk5 = 0x82e7a1, Unk7 = 0x82e7c1,
        },
        OwTravel = new TravelTables
        {
            ScreenIndex = 0x82EAE5, LoadOffs = 0x82EB07, ScrollY = 0x82EB29, ScrollX = 0x82EB4B, PosY = 0x82EB6D,
            PosX = 0x82EB8F, CameraY = 0x82EBB1, CameraX = 0x82EBD3, Unk1 = 0x82EBF5, Unk3 = 0x82EC17, WhirlpoolSrcArea = 0x82ECF8,
        },

        RoomData = 0x1f8000, RoomHeaderBank = 0x40000, RoomHeaderOffs = 0x4f502, RoomHeaderNone = 0x4FFEF, RoomHeaderZeros = 0x82EDC5,
        RoomSprites = 0x89D652, RoomTeleMsg = 0x87F613, RoomSecrets = 0x81DB63,
        Chests = 0x81E968, PitsHurtPlayer = 0x80990C, OverlayRooms = 0x84ECC0, DefaultRooms = 0x84EF2F, StartingPointEntrance = 0x82DC40,
        DungAttrsForTileOffs = 0x8e9000, DungAttrsForTile = 0x8e902a, MovableBlockDataInit = 0x84f1de, TorchDataInit = 0x84F36A, TorchDataJunk = 0x84F48a,
        Entrances = new EntranceTables
        {
            Room = 0x82C813, RelativeCoords = 0x82C91D, ScrollX = 0x82CD45, ScrollY = 0x82CE4F, PlayerY = 0x82CF59, PlayerX = 0x82D063,
            CameraX = 0x82D277, CameraY = 0x82D16D, Blockset = 0x82D381, Floor = 0x82D406, Palace = 0x82D48B, DoorwayOrientation = 0x82D510,
            StartingBg = 0x82D595, Quadrant1 = 0x82D61a, Quadrant2 = 0x82D69F, DoorSettings = 0x82D724, Music = 0x82D82E,
        },
        StartingPoints = new EntranceTables
        {
            Room = 0x82DB6E, RelativeCoords = 0x82DB7C, ScrollX = 0x82DBB4, ScrollY = 0x82DBC2, PlayerY = 0x82DBD0, PlayerX = 0x82DBDE,
            CameraX = 0x82DBFA, CameraY = 0x82DBEC, Blockset = 0x82DC08, Floor = 0x82DC0F, Palace = 0x82DC16, DoorwayOrientation = 0,
            StartingBg = 0x82DC1D, Quadrant1 = 0x82DC24, Quadrant2 = 0x82DC2B, DoorSettings = 0x82DC32, Music = 0x82DC4E,
        },
        DungMapFloorLayout = 0x8AF605, DungMapTiles = 0x8AFBE4, DungMapBank = 0xa0000,
        DungMapSizes = new[] { 75, 125, 50, 75, 175, 75, 50, 75, 50, 200, 150, 75, 100, 200 },

        GfxPtrTable = 0x80CF80,
        BgTilemapTable = 0x80936B,
        Map32ToMap16 = new[] { 0x838000, 0x83B420, 0x848000, 0x84B420 },
        Map32Groups = 2224,   // (its maps use 32x32 tiles up to 8896)
        EnemyDamageData = 0x83E840,
        // its 16x16 tiles: the France one's (two of them its own drawing, at the same numbers)
        Map16Renumber = new (int, int, int)[]
        {
            (0x000, 0x000, 0xb13), (0xb15, 0xb13, 0x00b), (0xb13, 0xb1e, 2), (0xb20, 0xb20, 2), (0xb24, 0xb22, 7),
            (0xb22, 0xb29, 2), (0xb2b, 0xb2b, 0x01b), (0xb46, 0xb46, 1), (0xcfd, 0xb47, 1), (0xb47, 0xb48, 0x1b6),
            (0xcfe, 0xcfe, 0x01f), (0xd21, 0xd1d, 0x187), (0xd1d, 0xea4, 4),
        },
        LinkGraphics = 0x108000,
        Misc = new Raw[]
        {
            new("kOverworldMapGfx", false, 0x18c000, 0x4000),
            new("kLightOverworldTilemap", false, 0xac727, 4096),
            new("kDarkOverworldTilemap", false, 0xaD727, 1024),
            new("kPredefinedTileData", true, 0x9B52, 6438),
            new("kMap16ToMap8", true, 0x8f8000, 3752 * 4),
            new("kGeneratedWishPondItem", false, 0x888450, 256),
            new("kGeneratedBombosArr", false, 0x8890FC, 256),
            new("kGeneratedEndSequence15", false, 0x8EAD2B, 256),   // (its ending's code read as numbers)
            new("kEnding_Credits_Text", false, 0x8EB17E, 1989),
            new("kEnding_Credits_Offs", true, 0x8EB943, 394),
            new("kEnding_MapData", true, 0x8EB03E, 160),
            new("kEnding0_Offs", true, 0x8EC300, 17),
            new("kEnding0_Data", false, 0x8EBF6B, 917),
            new("kPalette_DungBgMain", true, 0x9BD734, 1800),
            new("kPalette_MainSpr", true, 0x9BD218, 120),
            new("kPalette_ArmorAndGloves", true, 0x9BD308, 75),
            new("kPalette_Sword", true, 0x9BD630, 12),
            new("kPalette_Shield", true, 0x9BD648, 12),
            new("kPalette_SpriteAux3", true, 0x9BD39E, 84),
            new("kPalette_MiscSprite_Indoors", true, 0x9BD446, 77),
            new("kPalette_SpriteAux1", true, 0x9BD4E0, 168),
            new("kPalette_OverworldBgMain", true, 0x9BE6C8, 210),
            new("kPalette_OverworldBgAux12", true, 0x9BE86C, 420),
            new("kPalette_OverworldBgAux3", true, 0x9BE604, 98),
            new("kPalette_PalaceMapBg", true, 0x9BE544, 96),
            new("kPalette_PalaceMapSpr", true, 0x9BD70A, 21),
            new("kHudPalData", true, 0x9BD660, 64),
            new("kOverworldMapPaletteData", true, 0x8ADB27, 256),
        },
    };

    /// <summary>Germany (PAL): the French layout moved (tools/RomData/translate_layout.py from France, by contents and by
    /// the code reading each table; the rest by hand: the overworld's sprite lists 3 bytes on, the rooms' headers 0x20
    /// before, the credits in bank 0E), its code the CodeRevision de.</summary>
    public static readonly RomLayout De = new()
    {
        CodeRevision = "de",
        CreditsLetters = CreditsLettersEuropean, FontSecondHalf = 0x8CD6E8,
        CodeOperands = GermanyOperands,
        NameFileRom = 0x8E9838, NameFileRomLength = 0x2D6,
        MissingMessages = new[] { 4 },   // the numbers' box (the dialogue's own fix renumbers them)
        SoundBankIntro = 0x998000, SoundBankIndoor = 0x9b8000, SoundBankEnding = 0x9ad380,

        OwAreaHeads = 0x82A5F9, OwIsSmall = 0x82F90F, OwAuxTileTheme = 0x8DFEF0, OwBgPalettes = 0x8DFF70, OwSignText = 0x87F513,
        OwMusicSets = 0x82C310, OwMusicSets2 = 0x82C410, OwSecretsOffs = 0x9BC2F9,
        OwSpritesBeginning = 0x89C8A9, OwSpritesFirstPart = 0x89C929, OwSpritesSecondPart = 0x89CA49,
        OwSpriteGfx = 0x8CC330, OwSpritePalettes = 0x8CC430,
        OwEntranceArea = 0x9BB96F, OwEntrancePos = 0x9BBA71, OwEntranceId = 0x9BBB73,
        OwHolePos = 0x9BB800, OwHoleArea = 0x9BB826, OwHoleEntrance = 0x9BB84C,
        OwHibytesPtrs = 0x82F9CF, OwLobytesPtrs = 0x82FBAF, Map8DataToTileAttr = 0x80FBD9, SomeTileAttr = 0x9bf110,
        OwExits = new ExitTables
        {
            Room = 0x82DE0C, ScreenIndex = 0x82DEAA, LoadOffs = 0x82DEF9, ScrollY = 0x82DF97, ScrollX = 0x82E035,
            PosY = 0x82E0D3, PosX = 0x82E171, CameraY = 0x82E20F, CameraX = 0x82E2AD, Unk1 = 0x82E34B, Unk3 = 0x82E39A,
            NormalDoor = 0x82E3E9, FancyDoor = 0x82E487,
        },
        OwSpecialExits = new SpecialExitTables
        {
            Dir = 0x82E883, SprGfx = 0x82E893, AuxGfx = 0x82E8A3, PalBg = 0x82E8B3, PalSpr = 0x82E8C3,
            Top = 0x82E763, Bottom = 0x82E783, Left = 0x82E7A3, Right = 0x82E7C3, LeftEdgeOfMap = 0x82E863,
            Unk4 = 0x82E7E3, Unk6 = 0x82E803, Unk5 = 0x82E823, Unk7 = 0x82E843,
        },
        OwTravel = new TravelTables
        {
            ScreenIndex = 0x82EB67, LoadOffs = 0x82EB89, ScrollY = 0x82EBAB, ScrollX = 0x82EBCD, PosY = 0x82EBEF,
            PosX = 0x82EC11, CameraY = 0x82EC33, CameraX = 0x82EC55, Unk1 = 0x82EC77, Unk3 = 0x82EC99, WhirlpoolSrcArea = 0x82ED7A,
        },

        RoomData = 0x1f8000, RoomHeaderBank = 0x40000, RoomHeaderOffs = 0x4F482, RoomHeaderNone = 0x4FF6F, RoomHeaderZeros = 0x82EE47,
        RoomSprites = 0x89D656, RoomTeleMsg = 0x87F613, RoomSecrets = 0x81DB43,
        Chests = 0x81E948, PitsHurtPlayer = 0x8098AC, OverlayRooms = 0x84EC40, DefaultRooms = 0x84EEAF, StartingPointEntrance = 0x82DCC2,
        DungAttrsForTileOffs = 0x80F780, DungAttrsForTile = 0x80F7AA, MovableBlockDataInit = 0x84F15E, TorchDataInit = 0x84F2EA, TorchDataJunk = 0x84F40A,
        Entrances = new EntranceTables
        {
            Room = 0x82C895, RelativeCoords = 0x82C99F, ScrollX = 0x82CDC7, ScrollY = 0x82CED1, PlayerY = 0x82CFDB, PlayerX = 0x82D0E5,
            CameraX = 0x82D2F9, CameraY = 0x82D1EF, Blockset = 0x82D403, Floor = 0x82D488, Palace = 0x82D50D, DoorwayOrientation = 0x82D592,
            StartingBg = 0x82D617, Quadrant1 = 0x82D69C, Quadrant2 = 0x82D721, DoorSettings = 0x82D7A6, Music = 0x82D8B0,
        },
        StartingPoints = new EntranceTables
        {
            Room = 0x82DBF0, RelativeCoords = 0x82DBFE, ScrollX = 0x82DC36, ScrollY = 0x82DC44, PlayerY = 0x82DC52, PlayerX = 0x82DC60,
            CameraX = 0x82DC7C, CameraY = 0x82DC6E, Blockset = 0x82DC8A, Floor = 0x82DC91, Palace = 0x82DC98, DoorwayOrientation = 0,
            StartingBg = 0x82DC9F, Quadrant1 = 0x82DCA6, Quadrant2 = 0x82DCAD, DoorSettings = 0x82DCB4, Music = 0x82DCD0,
        },
        DungMapFloorLayout = 0x8AF620, DungMapTiles = 0x8AFBFF, DungMapBank = 0xa0000,
        DungMapSizes = new[] { 75, 125, 50, 75, 175, 75, 50, 75, 50, 200, 150, 75, 100, 200 },

        GfxPtrTable = 0x80CF00,
        BgTilemapTable = 0x80932F,
        Map32ToMap16 = new[] { 0x838000, 0x83b410, 0x848000, 0x84b410 },
        Map32Groups = 2221,   // (its maps use 32x32 tiles up to 8880)
        EnemyDamageData = 0x8AFCE0,
        LinkGraphics = 0x108000,
        Misc = new Raw[]
        {
            new("kOverworldMapGfx", false, 0x18c000, 0x4000),
            new("kLightOverworldTilemap", false, 0xAC727, 4096),
            new("kDarkOverworldTilemap", false, 0xAD727, 1024),
            new("kPredefinedTileData", true, 0x9AF2, 6438),
            new("kMap16ToMap8", true, 0x8f8000, 3752 * 4),
            new("kGeneratedWishPondItem", false, 0x888450, 256),
            new("kGeneratedBombosArr", false, 0x8890FC, 256),
            new("kGeneratedEndSequence15", false, 0x8ED59B, 256),   // (its ending's code read as numbers: 0E)
            new("kEnding_Credits_Text", false, 0x8EB1AC, 1989),
            new("kEnding_Credits_Offs", true, 0x8EB971, 394),
            new("kEnding_MapData", true, 0x8EB06C, 160),
            new("kEnding0_Offs", true, 0x8A8321, 17),
            new("kEnding0_Data", false, 0x8EBF80, 917),
            new("kPalette_DungBgMain", true, 0x9BD734, 1800),
            new("kPalette_MainSpr", true, 0x9BD218, 120),
            new("kPalette_ArmorAndGloves", true, 0x9BD308, 75),
            new("kPalette_Sword", true, 0x9BD630, 12),
            new("kPalette_Shield", true, 0x9BD648, 12),
            new("kPalette_SpriteAux3", true, 0x9BD39E, 84),
            new("kPalette_MiscSprite_Indoors", true, 0x9BD446, 77),
            new("kPalette_SpriteAux1", true, 0x9BD4E0, 168),
            new("kPalette_OverworldBgMain", true, 0x9BE6C8, 210),
            new("kPalette_OverworldBgAux12", true, 0x9BE86C, 420),
            new("kPalette_OverworldBgAux3", true, 0x9BE604, 98),
            new("kPalette_PalaceMapBg", true, 0x9BE544, 96),
            new("kPalette_PalaceMapSpr", true, 0x9BD70A, 21),
            new("kHudPalData", true, 0x9BD660, 64),
            new("kOverworldMapPaletteData", true, 0x8ADB27, 256),
        },
        // the end's texts: tile words, made into the USA form (EndingText)
        Ending = new EndingWords { CreditsText = 0x8ED8AE, CreditsOffs = 0x8EE6DB, Ending0Offs = 0x8EF3C9, Ending0Data = 0x8EED09, FillWord = 0x3CA9 },
        // its 16x16 tiles: nine moved (tools/RomData: the two tables aligned); its own ones where the USA's it lacks were
        Map16Renumber = new (int, int, int)[]
        {
            (0x000, 0x000, 0xb13), (0xb15, 0xb13, 0x00b), (0xb13, 0xb1e, 2), (0xb20, 0xb20, 2), (0xb24, 0xb22, 7),
            (0xb22, 0xb29, 2), (0xb2b, 0xb2b, 0x01b), (0xb46, 0xb46, 1), (0xcfd, 0xb47, 1), (0xb47, 0xb48, 0x1b6),
            (0xcfe, 0xcfe, 0x01f), (0xd21, 0xd1d, 0x187), (0xd1d, 0xea4, 4),
        },
        // the code's tables it holds its own way: its words in tiles (the HUD, the item menu, the file select), its colours
        CodeTables = new Raw[]
        {
            new("kHudTilesOverlay", false, 0x8EFA00, 0x600),   // its HUD's own words, the text layer's tiles 0x200 and on (HudTilesOverlaid)
            new("kHudAbilityText", true, 0x8DF881, 80),
            new("kHudGlovesText", true, 0x8DF859, 20),
            new("kProgressIconPendantsBg", true, 0x8DE788, 90),
            new("kProgressIconCrystalsBg", true, 0x8DE83C, 90),
            new("kHudItemText", true, 0x8DF0F1, 320),
            new("kHudBottlesItemText", true, 0x8DF371, 128),
            new("kHudMushroomItemText", true, 0x8DF471, 16),
            new("kHudFluteItemText", true, 0x8DF491, 32),
            new("kHudMirrorItemText", true, 0x8DF4D1, 16),
            new("kHudBowItemText", true, 0x8DF4F1, 48),
            new("kHudEquipmentDungeonItemText", true, 0x8DEC31, 16),
            new("kSelectFile_Gfx0", false, 0x8EA0F5, 236),
            new("kSelectFile_Func3_Data", false, 0x8EA2B6, 253),
            new("kCopyFile_SelectionAndBlinker_Tab", false, 0x8EA62E, 173),
            new("kCopyFile_SelectionAndBlinker_Tab1", false, 0x8E8FF1, 73),
            new("kCopyFile_TargetSelectionAndBlink_Tab0", false, 0x8EA6DB, 133),
            new("kCopyFile_TargetSelectionAndBlink_Tab2", false, 0x8E913D, 53),   // (its code copies 53 bytes: 0E:924C)
            new("kKILLFile_ChooseTarget_Tab", false, 0x8EA4C4, 253),
            new("kKILLFile_ChooseTarget_Tab2", false, 0x8E9325, 93),   // (its code copies 93 bytes: 0E:9460)
            new("kAttract_Legendgraphics_0", false, 0x8EBACB, 158),
            new("kAttract_Legendgraphics_1", false, 0x8EBB68, 238),
            new("kAttract_Legendgraphics_2", false, 0x8EBC55, 200),
            new("kAttract_Legendgraphics_3", false, 0x8EBD1C, 266),
            new("kDwPaletteAnim", true, 0x81FE88, 35),
            new("kDwPaletteAnim2", true, 0x81FECE, 40),
            new("kCrystalMaiden_Pal", true, 0x9ECCD3, 8),
            new("kPolyhedralPalette", true, 0x8E825F, 8),   // the Triforce's colours (title, end), read by its 8E81F7
            new("kNamePlayer_Tab3", false, 0x8E9838, 128),   // the name grid: the letters' tiles themselves
            new("kCopyFile_SelectionAndBlinker_FaerieX", false, 0x8E8FE9, 4),   // the fairy beside its longer words
            new("kCopyFile_TargetSelectionAndBlink_FaerieX", false, 0x8E9172, 3),
            new("kEnding_Credits_DigitChar", true, 0x8EEBBB, 2),   // the credits' death counts: its digits' tiles
            new("kDungMap_Tab3", false, 0x8AE166, 16),   // the dungeon map's LEVEL label: its stripes one word longer
            new("kDungMap_Tab4", false, 0x8AE176, 16),
        },
        CodeConstants = new (string, byte[])[]
        {
            ("kHudItemLabel", new byte[0]),   // the item menu's ITEM and DO: it writes no such words
            ("kHudDoLabel", new byte[0]),
            ("kHudAbilityText_Column", new byte[] { 3 }),   // the item menu's ability words from column 3 (0D:E62D)
            ("kNamePlayer_Codes", new byte[] { 0xbf, 0x84, 0x8a, 1 }),   // the grid's <-, ->, END; a letter kept as its tile
            ("kNameFilter", new byte[] { 0x81, 0x4d, 0x71, 0x72, 0x73 }),   // a name's letters to the dialogue's (its 8CD969)
        },
        CodeTablePrefixes = new Raw[]
        {
            new("kHudTilemapRightPart", true, 0x8DFDC7, 12),   // its first line: -LEBEN-
        },
        // its file select, name and title screens put their text layer at 0x7800 (the USA's: 0x6000)
        TextLayerMove = (0x7800, 0x6000, 0x800),
        CodeTableStripes = new[]
        {
            "kSelectFile_Gfx0", "kSelectFile_Func3_Data", "kCopyFile_SelectionAndBlinker_Tab", "kCopyFile_SelectionAndBlinker_Tab1",
            "kCopyFile_TargetSelectionAndBlink_Tab0", "kCopyFile_TargetSelectionAndBlink_Tab2", "kKILLFile_ChooseTarget_Tab",
            "kKILLFile_ChooseTarget_Tab2", "kAttract_Legendgraphics_0", "kAttract_Legendgraphics_1", "kAttract_Legendgraphics_2",
            "kAttract_Legendgraphics_3", "kDungMap_Tab3", "kDungMap_Tab4",
        },
    };
}
