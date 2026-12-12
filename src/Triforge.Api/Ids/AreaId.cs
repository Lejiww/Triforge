namespace Triforge.Api;

/// <summary>
/// The game's overworld areas (overworld_area_index): the Light World 0x00-0x3F, the Dark World 0x40-0x7F (the same
/// places, 0x40 further), the special areas from 0x80. Each is a screen of an 8 x 8 grid (0x00 at the top left, 0x07
/// the top right, 0x08 the next row...). A large area (2 x 2 screens) is its top left screen: the game's area number
/// for all of it; its other screens are named after it with NE, SW, SE (they matter for a screen's own map, not as an
/// area). Mods' worlds number their own areas (<see cref="ModWorld"/>): those are plain numbers.
/// </summary>
public enum AreaId
{
    // ---- the Light World ----
    /// <summary>The Lost Woods (large).</summary>
    LostWoods = 0x00, LostWoodsNE = 0x01,
    /// <summary>The lumberjacks' house and their tree.</summary>
    Lumberjacks = 0x02,
    /// <summary>Death Mountain's west (large): the old man's cave, Spectacle Rock, the Tower of Hera.</summary>
    DeathMountainWest = 0x03, DeathMountainWestNE = 0x04,
    /// <summary>Death Mountain's east (large): its caves, the paradox cave, the fairy cave.</summary>
    DeathMountainEast = 0x05, DeathMountainEastNE = 0x06,
    /// <summary>The peak east of Death Mountain where the Dark World's Turtle Rock stands.</summary>
    TurtleRockPeak = 0x07,
    LostWoodsSW = 0x08, LostWoodsSE = 0x09,
    /// <summary>Death Mountain's foot: the way up (the old man's cave, the rocks).</summary>
    DeathMountainFoot = 0x0A,
    DeathMountainWestSW = 0x0B, DeathMountainWestSE = 0x0C,
    DeathMountainEastSW = 0x0D, DeathMountainEastSE = 0x0E,
    /// <summary>The waterfall of wishing and the way to Zora's domain.</summary>
    ZoraWaterfall = 0x0F,
    /// <summary>South of the Lost Woods.</summary>
    LostWoodsSouth = 0x10,
    /// <summary>Kakariko's fortune teller.</summary>
    KakarikoFortuneTeller = 0x11,
    /// <summary>The pond north of Kakariko.</summary>
    KakarikoPond = 0x12,
    Sanctuary = 0x13,
    Graveyard = 0x14,
    /// <summary>The river's bend north of the castle (a fairy cave).</summary>
    RiverBend = 0x15,
    /// <summary>The witch's hut (the potion shop).</summary>
    WitchsHut = 0x16,
    /// <summary>Along Zora's river, east of the witch.</summary>
    ZoraRiver = 0x17,
    /// <summary>Kakariko village (large).</summary>
    Kakariko = 0x18, KakarikoNE = 0x19,
    /// <summary>The woods between Kakariko and the castle.</summary>
    WestWoods = 0x1A,
    /// <summary>Hyrule Castle and its grounds (large).</summary>
    HyruleCastle = 0x1B, HyruleCastleNE = 0x1C,
    /// <summary>The bridge east of the castle.</summary>
    CastleEastBridge = 0x1D,
    /// <summary>The Eastern Palace and Sahasrahla's house (large).</summary>
    EasternPalace = 0x1E, EasternPalaceNE = 0x1F,
    KakarikoSW = 0x20, KakarikoSE = 0x21,
    /// <summary>The smiths' house and the mad batter's lair.</summary>
    Smithy = 0x22,
    HyruleCastleSW = 0x23, HyruleCastleSE = 0x24,
    /// <summary>The field south of the castle.</summary>
    CastleSouthField = 0x25,
    EasternPalaceSW = 0x26, EasternPalaceSE = 0x27,
    /// <summary>The race game's maze south of Kakariko.</summary>
    KakarikoRace = 0x28,
    /// <summary>South of Kakariko: the library, the bros' house.</summary>
    KakarikoSouth = 0x29,
    /// <summary>The flute boy's grove.</summary>
    HauntedGrove = 0x2A,
    /// <summary>West of Link's house.</summary>
    LinksHouseWest = 0x2B,
    LinksHouse = 0x2C,
    /// <summary>The bridge east of Link's house.</summary>
    HyruleBridge = 0x2D,
    /// <summary>The ridge south of the Eastern Palace (a fairy cave).</summary>
    EasternRidge = 0x2E,
    /// <summary>The dead end east of the ridge (a fairy cave).</summary>
    EasternDeadEnd = 0x2F,
    /// <summary>The Desert of Mystery and its palace (large).</summary>
    Desert = 0x30, DesertNE = 0x31,
    /// <summary>South of the flute boy's grove.</summary>
    HauntedGroveSouth = 0x32,
    /// <summary>The wetlands south of Link's house, west part.</summary>
    WetlandsWest = 0x33,
    /// <summary>The wetlands south of Link's house, east part (a fairy cave).</summary>
    WetlandsEast = 0x34,
    /// <summary>Lake Hylia (large).</summary>
    LakeHylia = 0x35, LakeHyliaNE = 0x36,
    /// <summary>East of the lake: the ice rod's cave, the good bee's cave.</summary>
    IceCaves = 0x37,
    DesertSW = 0x38, DesertSE = 0x39,
    /// <summary>The way from the desert to the lake.</summary>
    DesertPath = 0x3A,
    /// <summary>The dam (the watergate).</summary>
    Dam = 0x3B,
    /// <summary>South of the wetlands.</summary>
    WetlandsSouth = 0x3C,
    LakeHyliaSW = 0x3D, LakeHyliaSE = 0x3E,
    /// <summary>The octoroks' field south-east of the lake.</summary>
    OctorokField = 0x3F,

    // ---- the Dark World ----
    /// <summary>The Skull Woods (large).</summary>
    SkullWoods = 0x40, SkullWoodsNE = 0x41,
    /// <summary>The clearing east of the Skull Woods (a shop).</summary>
    SkullWoodsClearing = 0x42,
    /// <summary>Dark Death Mountain's west (large): Ganon's Tower.</summary>
    DarkDeathMountainWest = 0x43, DarkDeathMountainWestNE = 0x44,
    /// <summary>Dark Death Mountain's east (large): the Turtle Rock's mountainside.</summary>
    DarkDeathMountainEast = 0x45, DarkDeathMountainEastNE = 0x46,
    TurtleRock = 0x47,
    SkullWoodsSW = 0x48, SkullWoodsSE = 0x49,
    /// <summary>The bumper cave's cliff.</summary>
    BumperCave = 0x4A,
    DarkDeathMountainWestSW = 0x4B, DarkDeathMountainWestSE = 0x4C,
    DarkDeathMountainEastSW = 0x4D, DarkDeathMountainEastSE = 0x4E,
    /// <summary>The catfish's pond (the Dark World's waterfall).</summary>
    CatfishPond = 0x4F,
    SkullWoodsSouth = 0x50,
    /// <summary>The Village of Outcasts' fortune teller.</summary>
    DarkFortuneTeller = 0x51,
    DarkKakarikoPond = 0x52,
    /// <summary>The Dark World's chapel (the sanctuary's place).</summary>
    DarkChapel = 0x53,
    DarkGraveyard = 0x54,
    DarkRiverBend = 0x55,
    /// <summary>The Dark World's witch's hut (a shop).</summary>
    DarkWitchsHut = 0x56,
    DarkZoraRiver = 0x57,
    /// <summary>The Village of Outcasts (large): the Thieves' Town.</summary>
    VillageOfOutcasts = 0x58, VillageOfOutcastsNE = 0x59,
    DarkWestWoods = 0x5A,
    /// <summary>The Pyramid of Power (large).</summary>
    Pyramid = 0x5B, PyramidNE = 0x5C,
    DarkCastleEastBridge = 0x5D,
    /// <summary>The Palace of Darkness (large).</summary>
    PalaceOfDarkness = 0x5E, PalaceOfDarknessNE = 0x5F,
    VillageOfOutcastsSW = 0x60, VillageOfOutcastsSE = 0x61,
    /// <summary>The Dark World's smithy place (the hammer pegs, a heart piece cave).</summary>
    DarkSmithy = 0x62,
    PyramidSW = 0x63, PyramidSE = 0x64,
    DarkCastleSouthField = 0x65,
    PalaceOfDarknessSW = 0x66, PalaceOfDarknessSE = 0x67,
    /// <summary>The digging game.</summary>
    DiggingGame = 0x68,
    /// <summary>The archery game.</summary>
    ArcheryGame = 0x69,
    /// <summary>The Dark World's grove (the stumpy tree).</summary>
    DarkHauntedGrove = 0x6A,
    BombShopWest = 0x6B,
    /// <summary>The bomb shop (Link's house's place).</summary>
    BombShop = 0x6C,
    /// <summary>The hammer's bridge.</summary>
    HammerBridge = 0x6D,
    DarkEasternRidge = 0x6E,
    DarkEasternDeadEnd = 0x6F,
    /// <summary>The swamp and Misery Mire (large).</summary>
    MiseryMire = 0x70, MiseryMireNE = 0x71,
    DarkHauntedGroveSouth = 0x72,
    DarkWetlandsWest = 0x73,
    DarkWetlandsEast = 0x74,
    /// <summary>The Dark World's lake and the Ice Palace (large).</summary>
    IcePalace = 0x75, IcePalaceNE = 0x76,
    DarkIceCaves = 0x77,
    MiseryMireSW = 0x78, MiseryMireSE = 0x79,
    DarkDesertPath = 0x7A,
    /// <summary>The Swamp Palace (the dam's place).</summary>
    SwampPalace = 0x7B,
    DarkWetlandsSouth = 0x7C,
    IcePalaceSW = 0x7D, IcePalaceSE = 0x7E,
    DarkOctorokField = 0x7F,

    // ---- the special areas ----
    /// <summary>The Master Sword's grove (also under the bridge).</summary>
    MasterSwordGrove = 0x80,
    /// <summary>Zora's domain (large).</summary>
    ZorasDomain = 0x81, ZorasDomainNE = 0x82,
    /// <summary>The Triforce's room (and the curtain's overlay).</summary>
    TriforceRoom = 0x88,
    ZorasDomainSW = 0x89, ZorasDomainSE = 0x8A,
    /// <summary>The forest seen under the bird's flight.</summary>
    ForestBackdrop = 0x95,
    /// <summary>Death Mountain's panorama, behind the mountain.</summary>
    DeathMountainBackdrop = 0x96,
    /// <summary>The Lost Woods' mist, over the woods.</summary>
    LostWoodsMist = 0x97,
    /// <summary>The lava under Dark Death Mountain.</summary>
    LavaBackdrop = 0x9C,
    /// <summary>The Lost Woods' tree cover, over the woods.</summary>
    LostWoodsCanopy = 0x9E,
    /// <summary>The rain over the overworld.</summary>
    RainOverlay = 0x9F,
}
