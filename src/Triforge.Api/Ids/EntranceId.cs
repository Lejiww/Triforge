namespace Triforge.Api;

/// <summary>
/// The game's entrances (0x00-0x84): the doors, caves and holes of the overworld that lead into rooms, and where Link
/// arrives. <see cref="EntranceRegistry"/> holds them; a mod's entrances come after them, by number
/// (<see cref="EntranceRegistry.AddLike"/> gives it). Several entrances of a cave or a dungeon lead to its different
/// rooms (West, East...); a "drop" is a hole Link falls through.
/// </summary>
public enum EntranceId
{
    /// <summary>Link's house at the very start (the rainy night).</summary>
    LinksHouseIntro = 0x00,
    LinksHouse = 0x01,
    Sanctuary = 0x02,
    HyruleCastleWest = 0x03, HyruleCastleMain = 0x04, HyruleCastleEast = 0x05,
    /// <summary>The cave to Death Mountain's east, its lower door.</summary>
    DeathMountainExpressLower = 0x06,
    DeathMountainExpressUpper = 0x07,
    EasternPalace = 0x08,
    DesertPalaceMain = 0x09, DesertPalaceEast = 0x0A, DesertPalaceWest = 0x0B,
    /// <summary>The Desert Palace's door to its boss.</summary>
    DesertPalaceBoss = 0x0C,
    KakarikoElderHouseWest = 0x0D, KakarikoElderHouseEast = 0x0E,
    /// <summary>The two brothers' house, west door.</summary>
    BrothersHouseWest = 0x0F,
    BrothersHouseEast = 0x10,
    /// <summary>The mad batter's lair.</summary>
    MadBatter = 0x11,
    /// <summary>Under the lumberjacks' tree.</summary>
    LumberjackTree = 0x12,
    /// <summary>A cave of Dark Death Mountain's east (one of four).</summary>
    DarkDeathMountainCave1 = 0x13, DarkDeathMountainCave2 = 0x14,
    /// <summary>Turtle Rock's mountainside door 1.</summary>
    TurtleRockLedge1 = 0x15,
    /// <summary>The Dark World's cape heart piece cave (the bumper cave), lower door.</summary>
    BumperCaveLower = 0x16,
    BumperCaveUpper = 0x17,
    TurtleRockLedge2 = 0x18, TurtleRockLedge3 = 0x19,
    /// <summary>A cave of Death Mountain's east (the paradox and spiral caves..., one of eight).</summary>
    DeathMountainEastCave1 = 0x1A, DeathMountainEastCave2 = 0x1B, DeathMountainEastCave3 = 0x1C,
    DeathMountainEastCave4 = 0x1D, DeathMountainEastCave5 = 0x1E, DeathMountainEastCave6 = 0x1F,
    DeathMountainEastCave7 = 0x20,
    /// <summary>Spectacle Rock's cave, door 1.</summary>
    SpectacleRockCave1 = 0x21,
    SpectacleRockCave2 = 0x22, SpectacleRockCave3 = 0x23,
    /// <summary>Hyrule Castle's tower (Agahnim).</summary>
    CastleTower = 0x24,
    SwampPalace = 0x25,
    PalaceOfDarkness = 0x26,
    MiseryMire = 0x27,
    SkullWoods1 = 0x28, SkullWoods2 = 0x29,
    /// <summary>The Skull Woods' door to its big chest.</summary>
    SkullWoodsBigChest = 0x2A,
    /// <summary>The Skull Woods' door to its boss.</summary>
    SkullWoodsBoss = 0x2B,
    /// <summary>The thieves' hideout in the Lost Woods.</summary>
    LostWoodsHideout = 0x2C,
    IcePalace = 0x2D,
    /// <summary>The old man's way back from Death Mountain, west door.</summary>
    DeathMountainEscapeWest = 0x2E,
    DeathMountainEscapeEast = 0x2F,
    /// <summary>The old man's cave, lower door.</summary>
    OldMansCaveLower = 0x30,
    OldMansCaveUpper = 0x31,
    /// <summary>Hyrule Castle's secret way (the uncle's).</summary>
    CastleSecretWay = 0x32,
    TowerOfHera = 0x33,
    ThievesTown = 0x34,
    TurtleRock = 0x35,
    /// <summary>The pyramid's room of Ganon, lower door.</summary>
    PyramidLower = 0x36,
    GanonsTower = 0x37,
    FairyCave1 = 0x38,
    /// <summary>Kakariko's well.</summary>
    KakarikoWell = 0x39,
    DarkDeathMountainCave3 = 0x3A, DarkDeathMountainCave4 = 0x3B,
    /// <summary>The Lost Woods' chest game.</summary>
    ChestGame1 = 0x3C,
    /// <summary>A cave with a storyteller.</summary>
    StorytellerCave1 = 0x3D,
    /// <summary>A Kakariko house of one who tells the guards.</summary>
    SnitchHouse1 = 0x3E,
    SnitchHouse2 = 0x3F,
    /// <summary>The sick kid's house.</summary>
    SickKidsHouse = 0x40,
    /// <summary>The cave of the cane of Byrna (spikes).</summary>
    ByrnaCave = 0x41,
    KakarikoTavernSouth = 0x42, KakarikoTavernNorth = 0x43,
    KakarikoInn = 0x44,
    /// <summary>Sahasrahla's house.</summary>
    SahasrahlasHouse = 0x45,
    KakarikoShop = 0x46,
    /// <summary>The Village of Outcasts' chest game.</summary>
    OutcastsChestGame = 0x47,
    OutcastsHouse = 0x48,
    KakarikoLibrary = 0x49,
    KakarikoShed = 0x4A,
    /// <summary>The house of the lady who sweeps.</summary>
    SweepingLadysHouse = 0x4B,
    /// <summary>The witch's potion shop.</summary>
    PotionShop = 0x4C,
    /// <summary>Aginah's cave near the desert.</summary>
    AginahsCave = 0x4D,
    /// <summary>The dam (the watergate).</summary>
    Dam = 0x4E,
    DeathMountainEastCave8 = 0x4F,
    FairyCave2 = 0x50,
    /// <summary>A cave refilling magic or hearts.</summary>
    RefillCave1 = 0x51,
    RefillCave2 = 0x52,
    BombShop = 0x53,
    /// <summary>The Village of Outcasts' old people's house.</summary>
    OutcastsOldHouse = 0x54,
    FairyCave3 = 0x55,
    GoodBeeCave = 0x56,
    Shop1 = 0x57, Shop2 = 0x58,
    ArcheryGame = 0x59,
    StorytellerCave2 = 0x5A,
    /// <summary>The cape's cave in the graveyard.</summary>
    CapeCave = 0x5B,
    /// <summary>The waterfall of wishing.</summary>
    WaterfallOfWishing = 0x5C,
    /// <summary>The pond of happiness at the lake.</summary>
    PondOfHappiness = 0x5D,
    FairyCave4 = 0x5E,
    /// <summary>The swamp's heart piece hall.</summary>
    SwampHeartPieceCave = 0x5F,
    Shop3 = 0x60,
    /// <summary>Blind's old hideout in Kakariko.</summary>
    BlindsHideout = 0x61,
    StorytellerCave3 = 0x62,
    /// <summary>The Dark World's pond, where the pyramid's fairy lives.</summary>
    PyramidFairy = 0x63,
    Smithy = 0x64,
    FortuneTeller1 = 0x65, FortuneTeller2 = 0x66,
    ChestGame2 = 0x67,
    StorytellerCave4 = 0x68, StorytellerCave5 = 0x69, StorytellerCave6 = 0x6A,
    /// <summary>The lumberjacks' house.</summary>
    LumberjacksHouse = 0x6B,
    ThiefHideout1 = 0x6C, ThiefHideout2 = 0x6D,
    HeartPieceCave1 = 0x6E,
    ThiefHideout3 = 0x6F,
    RefillCave3 = 0x70,
    FairyCave5 = 0x71,
    HeartPieceCave2 = 0x72,
    /// <summary>Hyrule Castle's prison (Zelda's cell).</summary>
    CastlePrison = 0x73,
    CastleThroneRoom = 0x74,
    /// <summary>Agahnim's room at the top of the castle's tower.</summary>
    AgahnimsRoom = 0x75,
    SkullWoodsDrop3 = 0x76, SkullWoodsDrop4 = 0x77, SkullWoodsDrop5 = 0x78, SkullWoodsDrop6 = 0x79,
    /// <summary>The hole into the Lost Woods' thieves' hideout.</summary>
    LostWoodsHideoutDrop = 0x7A,
    /// <summary>The pyramid's hole, down to Ganon.</summary>
    PyramidDrop = 0x7B,
    FairyCaveDrop = 0x7C,
    /// <summary>The hole into the castle's secret way (the uncle's).</summary>
    CastleSecretWayDrop = 0x7D,
    MadBatterDrop = 0x7E,
    LumberjackTreeDrop = 0x7F,
    KakarikoWellDrop = 0x80,
    /// <summary>The hole into the sewers' treasure room.</summary>
    SewersDrop = 0x81,
    /// <summary>The hole into Chris Houlihan's room.</summary>
    ChrisHoulihanRoom = 0x82,
    HeartPieceCaveDrop = 0x83,
    IceRodCave = 0x84,
}
