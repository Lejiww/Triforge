namespace Triforge.Api;

/// <summary>
/// The game's rooms (0x000-0x127): the rooms of its dungeons, houses and caves. <see cref="RoomRegistry"/> holds them
/// (<c>Game.World.Rooms[RoomId.LinksHouse]</c>). A dungeon's rooms are named by their dungeon, their floor on the game's
/// dungeon map and what they hold (its boss, its big chest, a chest's content), else their place on the floor's map; a
/// house's or a cave's room has the name of the entrance that leads to it (<see cref="EntranceId"/>; several places
/// can share one room). A mod's own rooms come after the game's (<see cref="RoomRegistry.NewId"/> gives their ids).
/// </summary>
public enum RoomId
{
    /// <summary>Ganon's room, inside the Pyramid.</summary>
    PyramidGanon = 0x000,
    /// <summary>Hyrule Castle 1F: a room in the middle of the floor's map.</summary>
    HyruleCastle1FMiddle = 0x001,
    /// <summary>The sewers' last room, its levers, before the Sanctuary.</summary>
    Sewers1FLeverRoom = 0x002,
    /// <summary>The Chris Houlihan room.</summary>
    ChrisHoulihanRoom = 0x003,
    /// <summary>Turtle Rock B1: a room with a chest (small key).</summary>
    TurtleRockB1SmallKey = 0x004,
    /// <summary>An empty room the game does not use.</summary>
    Empty005 = 0x005,
    /// <summary>Swamp Palace B1: Arrghus.</summary>
    SwampPalaceB1Arrghus = 0x006,
    /// <summary>Tower of Hera 6F: Moldorm.</summary>
    TowerOfHera6FMoldorm = 0x007,
    /// <summary>Reached by the entrance <see cref="EntranceId.FairyCave1"/>.</summary>
    FairyCave1 = 0x008,
    /// <summary>Palace of Darkness B1: a room with a chest (small key).</summary>
    PalaceOfDarknessB1SmallKeySouth1 = 0x009,
    /// <summary>Palace of Darkness B1: a room with a chest (small key).</summary>
    PalaceOfDarknessB1SmallKeySouth2 = 0x00A,
    /// <summary>Palace of Darkness B1: a room in the north-east of the floor's map.</summary>
    PalaceOfDarknessB1NorthEast = 0x00B,
    /// <summary>Ganon's Tower 2F: the entrance.</summary>
    GanonsTower2FEntrance = 0x00C,
    /// <summary>Ganon's Tower 7F: Agahnim.</summary>
    GanonsTower7FAgahnim = 0x00D,
    /// <summary>Ice Palace 1F: the entrance.</summary>
    IcePalace1FEntrance = 0x00E,
    /// <summary>An empty room the game does not use.</summary>
    Empty00F = 0x00F,
    /// <summary>Inside the Pyramid, under Ganon's room.</summary>
    PyramidLower = 0x010,
    /// <summary>The sewers' room of chests behind a wall to bomb.</summary>
    SewersB1TreasureRoom = 0x011,
    /// <summary>The Sanctuary.</summary>
    Sanctuary = 0x012,
    /// <summary>Turtle Rock B1: a room in the west of the floor's map.</summary>
    TurtleRockB1West = 0x013,
    /// <summary>Turtle Rock B1: a room with a chest (big key).</summary>
    TurtleRockB1BigKey = 0x014,
    /// <summary>Turtle Rock B1: a room in the east of the floor's map.</summary>
    TurtleRockB1East = 0x015,
    /// <summary>Swamp Palace B1: a room with chests (three bombs, compass).</summary>
    SwampPalaceB1CompassNorth = 0x016,
    /// <summary>Tower of Hera 5F: a room in the middle of the floor's map.</summary>
    TowerOfHera5FMiddle = 0x017,
    /// <summary>Reached by the entrance <see cref="EntranceId.FairyCaveDrop"/>.</summary>
    FairyCaveDrop = 0x018,
    /// <summary>Palace of Darkness 1F: a room with chests (three bombs, small key).</summary>
    PalaceOfDarkness1FSmallKey = 0x019,
    /// <summary>Palace of Darkness 1F: the big chest.</summary>
    PalaceOfDarkness1FBigChest = 0x01A,
    /// <summary>Palace of Darkness 1F: a room in the north-east of the floor's map.</summary>
    PalaceOfDarkness1FNorthEast = 0x01B,
    /// <summary>Ganon's Tower B1: the Armos Knights again.</summary>
    GanonsTowerB1ArmosKnights = 0x01C,
    /// <summary>Ganon's Tower 7F: a room in the middle of the floor's map.</summary>
    GanonsTower7FMiddle = 0x01D,
    /// <summary>Ice Palace B1: a room in the middle of the floor's map.</summary>
    IcePalaceB1Middle = 0x01E,
    /// <summary>Ice Palace B1: a room with a chest (big key).</summary>
    IcePalaceB1BigKey = 0x01F,
    /// <summary>Agahnim's Tower 7F: Agahnim.</summary>
    AgahnimsTower7FAgahnim = 0x020,
    /// <summary>The sewers' rat that carries a key.</summary>
    SewersB1KeyRat = 0x021,
    /// <summary>Hyrule Castle's sewers B1: a room in the east of the floor's map.</summary>
    SewersB1East = 0x022,
    /// <summary>Turtle Rock B1: the room of its first door on the mountain's face.</summary>
    TurtleRockB1Ledge1 = 0x023,
    /// <summary>Turtle Rock B1: the room of its third door on the mountain's face.</summary>
    TurtleRockB1Ledge3 = 0x024,
    /// <summary>An empty room the game does not use.</summary>
    Empty025 = 0x025,
    /// <summary>Swamp Palace B1: a room in the middle of the floor's map.</summary>
    SwampPalaceB1Middle = 0x026,
    /// <summary>Tower of Hera 4F: the big chest.</summary>
    TowerOfHera4FBigChest = 0x027,
    /// <summary>Swamp Palace 1F: the entrance.</summary>
    SwampPalace1FEntrance = 0x028,
    /// <summary>Skull Woods B2: Mothula.</summary>
    SkullWoodsB2Mothula = 0x029,
    /// <summary>Palace of Darkness 1F: a room with chests (small key, small key).</summary>
    PalaceOfDarkness1FSmallKeys = 0x02A,
    /// <summary>Palace of Darkness 1F: a room with a chest (map).</summary>
    PalaceOfDarkness1FMap = 0x02B,
    /// <summary>Reached by the entrance <see cref="EntranceId.DarkDeathMountainCave4"/>.</summary>
    DarkDeathMountainCave4 = 0x02C,
    /// <summary>An empty room the game does not use.</summary>
    Empty02D = 0x02D,
    /// <summary>Ice Palace B1: a room with a chest (compass).</summary>
    IcePalaceB1Compass = 0x02E,
    /// <summary>Reached by the entrances <see cref="EntranceId.KakarikoWell"/>, <see cref="EntranceId.KakarikoWellDrop"/>.</summary>
    KakarikoWell = 0x02F,
    /// <summary>Agahnim's Tower 7F: the altar room, where Agahnim takes Zelda away.</summary>
    AgahnimsTower7FAltar = 0x030,
    /// <summary>Tower of Hera 3F: a room in the middle of the floor's map.</summary>
    TowerOfHera3FMiddle = 0x031,
    /// <summary>Hyrule Castle's sewers B1: a room with a chest (small key).</summary>
    SewersB1SmallKey = 0x032,
    /// <summary>Desert Palace 2F: the Lanmolas.</summary>
    DesertPalace2FLanmolas = 0x033,
    /// <summary>Swamp Palace B1: a room with a chest (twenty rupees).</summary>
    SwampPalaceB1TwentyRupees = 0x034,
    /// <summary>Swamp Palace B1: a room with a chest (big key).</summary>
    SwampPalaceB1BigKey = 0x035,
    /// <summary>Swamp Palace B1: the big chest.</summary>
    SwampPalaceB1BigChest = 0x036,
    /// <summary>Swamp Palace B1: a room with a chest (map).</summary>
    SwampPalaceB1Map = 0x037,
    /// <summary>Swamp Palace B1: a room in the south-east of the floor's map.</summary>
    SwampPalaceB1SouthEast = 0x038,
    /// <summary>Skull Woods B1: a room in the north-west of the floor's map.</summary>
    SkullWoodsB1NorthWest1 = 0x039,
    /// <summary>Palace of Darkness 1F: a room with a chest (big key).</summary>
    PalaceOfDarkness1FBigKey = 0x03A,
    /// <summary>Palace of Darkness B1: a room in the south-east of the floor's map.</summary>
    PalaceOfDarknessB1SouthEast1 = 0x03B,
    /// <summary>Reached by the entrance <see cref="EntranceId.DarkDeathMountainCave3"/>.</summary>
    DarkDeathMountainCave3 = 0x03C,
    /// <summary>Ganon's Tower 6F: a room with chests (three bombs, three bombs, small key).</summary>
    GanonsTower6FSmallKey = 0x03D,
    /// <summary>Ice Palace B2: a room in the middle of the floor's map.</summary>
    IcePalaceB2Middle = 0x03E,
    /// <summary>Ice Palace B2: a room with a chest (map).</summary>
    IcePalaceB2Map = 0x03F,
    /// <summary>Agahnim's Tower 6F: a room in the middle of the floor's map.</summary>
    AgahnimsTower6F = 0x040,
    /// <summary>Hyrule Castle's sewers 2F: a room in the south-east of the floor's map.</summary>
    Sewers2FSouthEast = 0x041,
    /// <summary>Hyrule Castle's sewers 1F: a room in the south-east of the floor's map.</summary>
    Sewers1FSouthEast = 0x042,
    /// <summary>Desert Palace 2F: a room in the north of the floor's map.</summary>
    DesertPalace2FNorth = 0x043,
    /// <summary>Thieves' Town B2: the big chest.</summary>
    ThievesTownB2BigChest = 0x044,
    /// <summary>Thieves' Town B2: the cell of the maiden.</summary>
    ThievesTownB2MaidenCell = 0x045,
    /// <summary>Swamp Palace B1: a room with a chest (compass).</summary>
    SwampPalaceB1CompassSouth = 0x046,
    /// <summary>An empty room the game does not use.</summary>
    Empty047 = 0x047,
    /// <summary>An empty room the game does not use.</summary>
    Empty048 = 0x048,
    /// <summary>Skull Woods B1: a room in the north-west of the floor's map.</summary>
    SkullWoodsB1NorthWest2 = 0x049,
    /// <summary>Palace of Darkness 1F: the entrance.</summary>
    PalaceOfDarkness1FEntrance = 0x04A,
    /// <summary>Palace of Darkness B1: a room in the south-east of the floor's map.</summary>
    PalaceOfDarknessB1SouthEast2 = 0x04B,
    /// <summary>Ganon's Tower 6F: a room in the middle of the floor's map.</summary>
    GanonsTower6FMiddle = 0x04C,
    /// <summary>Ganon's Tower 6F: Moldorm again.</summary>
    GanonsTower6FMoldorm = 0x04D,
    /// <summary>Ice Palace B2: a room in the south of the floor's map.</summary>
    IcePalaceB2South = 0x04E,
    /// <summary>Ice Palace: its fairies' room.</summary>
    IcePalaceFairyRoom = 0x04F,
    /// <summary>Hyrule Castle 1F: a room in the west of the floor's map.</summary>
    HyruleCastle1FWest = 0x050,
    /// <summary>Hyrule Castle 2F: the entrance (CastleThroneRoom).</summary>
    HyruleCastle2FThroneRoom = 0x051,
    /// <summary>Hyrule Castle 1F: a room in the east of the floor's map.</summary>
    HyruleCastle1FEast = 0x052,
    /// <summary>Desert Palace 2F: a room in the middle of the floor's map.</summary>
    DesertPalace2FMiddle = 0x053,
    /// <summary>Swamp Palace 1F: a room in the south-west of the floor's map.</summary>
    SwampPalace1FSouthWest = 0x054,
    /// <summary>The secret way into Hyrule Castle, where Link's uncle lies.</summary>
    HyruleCastleSecretWay = 0x055,
    /// <summary>Skull Woods B1: its first door's room (a hole falls into it too).</summary>
    SkullWoodsB1Entrance1 = 0x056,
    /// <summary>Skull Woods B1: its second door's room.</summary>
    SkullWoodsB1Entrance2 = 0x057,
    /// <summary>Skull Woods B1: the big chest (a door and a hole lead there).</summary>
    SkullWoodsB1BigChest = 0x058,
    /// <summary>Skull Woods B1: the door to its last part.</summary>
    SkullWoodsB1BossEntrance = 0x059,
    /// <summary>Palace of Darkness B1: the Helmasaur King.</summary>
    PalaceOfDarknessB1HelmasaurKing = 0x05A,
    /// <summary>Ganon's Tower 3F: a room with a chest (small key).</summary>
    GanonsTower3FSmallKey = 0x05B,
    /// <summary>Ganon's Tower 3F: a room in the north-east of the floor's map.</summary>
    GanonsTower3FNorthEast = 0x05C,
    /// <summary>Ganon's Tower 4F: a room in the north-east of the floor's map.</summary>
    GanonsTower4FNorthEast = 0x05D,
    /// <summary>Ice Palace B3: a room in the middle of the floor's map.</summary>
    IcePalaceB3Middle = 0x05E,
    /// <summary>Ice Palace B3: a room with a chest (small key).</summary>
    IcePalaceB3SmallKey = 0x05F,
    /// <summary>Hyrule Castle 1F: the entrance (HyruleCastleWest).</summary>
    HyruleCastle1FWestEntrance = 0x060,
    /// <summary>Hyrule Castle 1F: the entrance (HyruleCastleMain).</summary>
    HyruleCastle1FMainEntrance = 0x061,
    /// <summary>Hyrule Castle 1F: the entrance (HyruleCastleEast).</summary>
    HyruleCastle1FEastEntrance = 0x062,
    /// <summary>Desert Palace 1F: the door to its boss.</summary>
    DesertPalace1FBossEntrance = 0x063,
    /// <summary>Thieves' Town 1F: a room in the north-west of the floor's map.</summary>
    ThievesTown1FNorthWest = 0x064,
    /// <summary>Thieves' Town 1F: a room with a chest (three bombs).</summary>
    ThievesTown1FThreeBombs = 0x065,
    /// <summary>Swamp Palace B2: a room with a chest (twenty rupees).</summary>
    SwampPalaceB2TwentyRupeesNorth = 0x066,
    /// <summary>Skull Woods B1: a hole of the woods falls there.</summary>
    SkullWoodsB1Drop4 = 0x067,
    /// <summary>Skull Woods B1: a hole of the woods falls there.</summary>
    SkullWoodsB1Drop5 = 0x068,
    /// <summary>An empty room the game does not use.</summary>
    Empty069 = 0x069,
    /// <summary>Palace of Darkness B1: a room with chests (arrow, small key).</summary>
    PalaceOfDarknessB1SmallKeyNorth = 0x06A,
    /// <summary>Ganon's Tower 3F: a room in the middle of the floor's map.</summary>
    GanonsTower3FMiddle = 0x06B,
    /// <summary>Ganon's Tower 4F: the Lanmolas again.</summary>
    GanonsTower4FLanmolas = 0x06C,
    /// <summary>Ganon's Tower 4F: a room in the east of the floor's map.</summary>
    GanonsTower4FEast = 0x06D,
    /// <summary>Ice Palace B3: a room in the south of the floor's map.</summary>
    IcePalaceB3South = 0x06E,
    /// <summary>An empty room the game does not use.</summary>
    Empty06F = 0x06F,
    /// <summary>Hyrule Castle B2: a room in the west of the floor's map.</summary>
    HyruleCastleB2West = 0x070,
    /// <summary>Hyrule Castle B1: a room with a chest (boomerang).</summary>
    HyruleCastleB1Boomerang = 0x071,
    /// <summary>Hyrule Castle B1: a room with a chest (map).</summary>
    HyruleCastleB1Map = 0x072,
    /// <summary>Desert Palace B1: the big chest.</summary>
    DesertPalaceB1BigChest = 0x073,
    /// <summary>Desert Palace B1: a room with a chest (map).</summary>
    DesertPalaceB1Map = 0x074,
    /// <summary>Desert Palace B1: a room with a chest (big key).</summary>
    DesertPalaceB1BigKey = 0x075,
    /// <summary>Swamp Palace B2: a room with chests (twenty rupees, twenty rupees).</summary>
    SwampPalaceB2TwentyRupeesMiddle = 0x076,
    /// <summary>Tower of Hera 2F: the entrance.</summary>
    TowerOfHera2FEntrance = 0x077,
    /// <summary>An empty room the game does not use.</summary>
    Empty078 = 0x078,
    /// <summary>An empty room the game does not use.</summary>
    Empty079 = 0x079,
    /// <summary>An empty room the game does not use.</summary>
    Empty07A = 0x07A,
    /// <summary>Ganon's Tower 1F: a room with chests (three bombs, ten arrows, twenty rupees, twenty rupees).</summary>
    GanonsTower1FThreeBombs = 0x07B,
    /// <summary>Ganon's Tower 1F: a room with chests (ten arrows, ten arrows, three bombs, three bombs).</summary>
    GanonsTower1FTenArrows = 0x07C,
    /// <summary>Ganon's Tower 1F: a room with a chest (small key).</summary>
    GanonsTower1FSmallKey = 0x07D,
    /// <summary>Ice Palace B4: a room with chests (three bombs, small key).</summary>
    IcePalaceB4SmallKey = 0x07E,
    /// <summary>Ice Palace B4: a room in the east of the floor's map.</summary>
    IcePalaceB4East = 0x07F,
    /// <summary>Hyrule Castle B3: Zelda's cell.</summary>
    HyruleCastleB3Prison = 0x080,
    /// <summary>Hyrule Castle B1: a room in the south-west of the floor's map.</summary>
    HyruleCastleB1SouthWest = 0x081,
    /// <summary>Hyrule Castle B1: a room in the south of the floor's map.</summary>
    HyruleCastleB1South = 0x082,
    /// <summary>Desert Palace B1: the entrance (DesertPalaceWest).</summary>
    DesertPalaceB1WestEntrance = 0x083,
    /// <summary>Desert Palace B1: the entrance (DesertPalaceMain).</summary>
    DesertPalaceB1MainEntrance = 0x084,
    /// <summary>Desert Palace B1: the entrance (DesertPalaceEast).</summary>
    DesertPalaceB1EastEntrance = 0x085,
    /// <summary>An empty room the game does not use.</summary>
    Empty086 = 0x086,
    /// <summary>Tower of Hera 1F: a room with a chest (big key).</summary>
    TowerOfHera1FBigKey = 0x087,
    /// <summary>An empty room the game does not use.</summary>
    Empty088 = 0x088,
    /// <summary>Eastern Palace: its fairies' room.</summary>
    EasternPalaceFairyRoom = 0x089,
    /// <summary>An empty room the game does not use.</summary>
    Empty08A = 0x08A,
    /// <summary>Ganon's Tower 1F: a room with a chest (map).</summary>
    GanonsTower1FMap = 0x08B,
    /// <summary>Ganon's Tower 1F: the big chest.</summary>
    GanonsTower1FBigChest = 0x08C,
    /// <summary>Ganon's Tower 1F: a room in the east of the floor's map.</summary>
    GanonsTower1FEast = 0x08D,
    /// <summary>Ice Palace B4: a room in the south of the floor's map.</summary>
    IcePalaceB4South = 0x08E,
    /// <summary>An empty room the game does not use.</summary>
    Empty08F = 0x08F,
    /// <summary>Misery Mire B1: Vitreous.</summary>
    MiseryMireB1Vitreous = 0x090,
    /// <summary>Misery Mire B2: a room in the north-west of the floor's map.</summary>
    MiseryMireB2NorthWest = 0x091,
    /// <summary>Misery Mire B2: a room in the north of the floor's map.</summary>
    MiseryMireB2North = 0x092,
    /// <summary>Misery Mire B2: a room in the north-east of the floor's map.</summary>
    MiseryMireB2NorthEast = 0x093,
    /// <summary>An empty room the game does not use.</summary>
    Empty094 = 0x094,
    /// <summary>Ganon's Tower 5F: a room in the north of the floor's map.</summary>
    GanonsTower5FNorth = 0x095,
    /// <summary>Ganon's Tower 5F: a room in the north-east of the floor's map.</summary>
    GanonsTower5FNorthEast = 0x096,
    /// <summary>Misery Mire 1F: a room in the south of the floor's map.</summary>
    MiseryMire1FSouth = 0x097,
    /// <summary>Misery Mire 1F: the entrance.</summary>
    MiseryMire1FEntrance = 0x098,
    /// <summary>Eastern Palace 1F: a room in the north of the floor's map.</summary>
    EasternPalace1FNorth = 0x099,
    /// <summary>An empty room the game does not use.</summary>
    Empty09A = 0x09A,
    /// <summary>Ganon's Tower 1F: a room in the south-west of the floor's map.</summary>
    GanonsTower1FSouthWest = 0x09B,
    /// <summary>Ganon's Tower 1F: a room in the south of the floor's map.</summary>
    GanonsTower1FSouth = 0x09C,
    /// <summary>Ganon's Tower 1F: a room with chests (compass, one rupee, twenty rupees, ten arrows).</summary>
    GanonsTower1FCompass = 0x09D,
    /// <summary>Ice Palace B5: the big chest.</summary>
    IcePalaceB5BigChest = 0x09E,
    /// <summary>Ice Palace B5: a room in the east of the floor's map.</summary>
    IcePalaceB5East = 0x09F,
    /// <summary>Misery Mire B1: a room in the north-west of the floor's map.</summary>
    MiseryMireB1NorthWest = 0x0A0,
    /// <summary>Misery Mire B1: a room in the north of the floor's map.</summary>
    MiseryMireB1North = 0x0A1,
    /// <summary>Misery Mire B1: a room with a chest (small key).</summary>
    MiseryMireB1SmallKeyNorthEast = 0x0A2,
    /// <summary>Misery Mire B1: a room in the north-east of the floor's map.</summary>
    MiseryMireB1NorthEast = 0x0A3,
    /// <summary>Turtle Rock B3: Trinexx.</summary>
    TurtleRockB3Trinexx = 0x0A4,
    /// <summary>Ganon's Tower 5F: a room in the middle of the floor's map.</summary>
    GanonsTower5FMiddle = 0x0A5,
    /// <summary>Ganon's Tower 5F: a room in the east of the floor's map.</summary>
    GanonsTower5FEast = 0x0A6,
    /// <summary>Tower of Hera: its fairies' room.</summary>
    TowerOfHeraFairyRoom = 0x0A7,
    /// <summary>Eastern Palace 1F: a room with a chest (compass).</summary>
    EasternPalace1FCompass = 0x0A8,
    /// <summary>Eastern Palace 1F: the big chest.</summary>
    EasternPalace1FBigChest = 0x0A9,
    /// <summary>Eastern Palace 1F: a room with a chest (map).</summary>
    EasternPalace1FMap = 0x0AA,
    /// <summary>Thieves' Town B1: a room in the north-west of the floor's map.</summary>
    ThievesTownB1NorthWest = 0x0AB,
    /// <summary>Thieves' Town B1: Blind.</summary>
    ThievesTownB1Blind = 0x0AC,
    /// <summary>An empty room the game does not use.</summary>
    Empty0AD = 0x0AD,
    /// <summary>Ice Palace B5: a room with a chest (small key).</summary>
    IcePalaceB5SmallKey = 0x0AE,
    /// <summary>Ice Palace B5: a room in the south-east of the floor's map.</summary>
    IcePalaceB5SouthEast = 0x0AF,
    /// <summary>Agahnim's Tower 5F: a room in the middle of the floor's map.</summary>
    AgahnimsTower5F = 0x0B0,
    /// <summary>Misery Mire B1: a room in the middle of the floor's map.</summary>
    MiseryMireB1Middle = 0x0B1,
    /// <summary>Misery Mire B1: a room in the east of the floor's map.</summary>
    MiseryMireB1East = 0x0B2,
    /// <summary>Misery Mire B1: a room with chests (small key, small key).</summary>
    MiseryMireB1SmallKeys = 0x0B3,
    /// <summary>Turtle Rock B3: a room in the north-west of the floor's map.</summary>
    TurtleRockB3NorthWest = 0x0B4,
    /// <summary>Turtle Rock B2: a room in the north of the floor's map.</summary>
    TurtleRockB2North = 0x0B5,
    /// <summary>Turtle Rock 1F: a room with a chest (small key).</summary>
    TurtleRock1FSmallKey = 0x0B6,
    /// <summary>Turtle Rock 1F: a room with chests (map, small key).</summary>
    TurtleRock1FMap = 0x0B7,
    /// <summary>Eastern Palace 1F: a room with a chest (big key).</summary>
    EasternPalace1FBigKey = 0x0B8,
    /// <summary>Eastern Palace 1F: a room with a chest (one hundred rupees).</summary>
    EasternPalace1FOneHundredRupees = 0x0B9,
    /// <summary>Eastern Palace 1F: a room in the south-east of the floor's map.</summary>
    EasternPalace1FSouthEast = 0x0BA,
    /// <summary>Thieves' Town B1: a room in the west of the floor's map.</summary>
    ThievesTownB1West = 0x0BB,
    /// <summary>Thieves' Town B1: a room in the middle of the floor's map.</summary>
    ThievesTownB1Middle = 0x0BC,
    /// <summary>An empty room the game does not use.</summary>
    Empty0BD = 0x0BD,
    /// <summary>Ice Palace B6: a room in the middle of the floor's map.</summary>
    IcePalaceB6Middle = 0x0BE,
    /// <summary>Ice Palace B6: a room in the east of the floor's map.</summary>
    IcePalaceB6East = 0x0BF,
    /// <summary>Agahnim's Tower 4F: a room in the middle of the floor's map.</summary>
    AgahnimsTower4F = 0x0C0,
    /// <summary>Misery Mire B1: a room with a chest (compass).</summary>
    MiseryMireB1Compass = 0x0C1,
    /// <summary>Misery Mire B1: a room with a chest (small key).</summary>
    MiseryMireB1SmallKeySouthEast = 0x0C2,
    /// <summary>Misery Mire B1: the big chest.</summary>
    MiseryMireB1BigChest = 0x0C3,
    /// <summary>Turtle Rock B2: a room in the west of the floor's map.</summary>
    TurtleRockB2West = 0x0C4,
    /// <summary>Turtle Rock B2: a room in the middle of the floor's map.</summary>
    TurtleRockB2Middle = 0x0C5,
    /// <summary>Turtle Rock 1F: a room in the south-east of the floor's map.</summary>
    TurtleRock1FSouthEast1 = 0x0C6,
    /// <summary>Turtle Rock 1F: a room in the south-east of the floor's map.</summary>
    TurtleRock1FSouthEast2 = 0x0C7,
    /// <summary>Eastern Palace 2F: the Armos Knights.</summary>
    EasternPalace2FArmosKnights = 0x0C8,
    /// <summary>Eastern Palace 1F: the entrance.</summary>
    EasternPalace1FEntrance = 0x0C9,
    /// <summary>An empty room the game does not use.</summary>
    Empty0CA = 0x0CA,
    /// <summary>Thieves' Town B1: a room with a chest (twenty rupees).</summary>
    ThievesTownB1TwentyRupees = 0x0CB,
    /// <summary>Thieves' Town B1: a room in the south of the floor's map.</summary>
    ThievesTownB1South = 0x0CC,
    /// <summary>An empty room the game does not use.</summary>
    Empty0CD = 0x0CD,
    /// <summary>Ice Palace B6: a room in the south of the floor's map.</summary>
    IcePalaceB6South = 0x0CE,
    /// <summary>An empty room the game does not use.</summary>
    Empty0CF = 0x0CF,
    /// <summary>Agahnim's Tower 3F: a room with a chest (small key).</summary>
    AgahnimsTower3F = 0x0D0,
    /// <summary>Misery Mire B1: a room with a chest (big key).</summary>
    MiseryMireB1BigKey = 0x0D1,
    /// <summary>Misery Mire B1: a room in the south-east of the floor's map.</summary>
    MiseryMireB1SouthEast = 0x0D2,
    /// <summary>An empty room the game does not use.</summary>
    Empty0D3 = 0x0D3,
    /// <summary>An empty room the game does not use.</summary>
    Empty0D4 = 0x0D4,
    /// <summary>Turtle Rock B2: the room of its second door on the mountain's face.</summary>
    TurtleRockB2Ledge2 = 0x0D5,
    /// <summary>Turtle Rock 1F: the entrance (TurtleRock).</summary>
    TurtleRock1FEntrance = 0x0D6,
    /// <summary>An empty room the game does not use.</summary>
    Empty0D7 = 0x0D7,
    /// <summary>Eastern Palace 2F: a room in the north-west of the floor's map.</summary>
    EasternPalace2FNorthWest1 = 0x0D8,
    /// <summary>Eastern Palace 2F: a room in the north-west of the floor's map.</summary>
    EasternPalace2FNorthWest2 = 0x0D9,
    /// <summary>Eastern Palace 2F: a room in the north of the floor's map.</summary>
    EasternPalace2FNorth = 0x0DA,
    /// <summary>Thieves' Town B1: the entrance.</summary>
    ThievesTownB1Entrance = 0x0DB,
    /// <summary>Thieves' Town B1: a room with a chest (compass).</summary>
    ThievesTownB1Compass = 0x0DC,
    /// <summary>An empty room the game does not use.</summary>
    Empty0DD = 0x0DD,
    /// <summary>Ice Palace B7: Kholdstare.</summary>
    IcePalaceB7Kholdstare = 0x0DE,
    /// <summary>Reached by the entrance <see cref="EntranceId.DeathMountainEastCave7"/>.</summary>
    DeathMountainEastCave7 = 0x0DF,
    /// <summary>Agahnim's Tower 2F: the entrance (CastleTower).</summary>
    AgahnimsTower2FEntrance = 0x0E0,
    /// <summary>Reached by the entrances <see cref="EntranceId.LostWoodsHideout"/>, <see cref="EntranceId.LostWoodsHideoutDrop"/>.</summary>
    LostWoodsHideout = 0x0E1,
    /// <summary>Reached by the entrances <see cref="EntranceId.LumberjackTree"/>, <see cref="EntranceId.LumberjackTreeDrop"/>.</summary>
    LumberjackTree = 0x0E2,
    /// <summary>Reached by the entrances <see cref="EntranceId.MadBatter"/>, <see cref="EntranceId.MadBatterDrop"/>.</summary>
    MadBatter = 0x0E3,
    /// <summary>Reached by the entrance <see cref="EntranceId.OldMansCaveLower"/>.</summary>
    OldMansCaveLower = 0x0E4,
    /// <summary>Reached by the entrance <see cref="EntranceId.OldMansCaveUpper"/>.</summary>
    OldMansCaveUpper = 0x0E5,
    /// <summary>Reached by the entrance <see cref="EntranceId.DeathMountainEscapeWest"/>.</summary>
    DeathMountainEscapeWest = 0x0E6,
    /// <summary>Reached by the entrance <see cref="EntranceId.DeathMountainEscapeEast"/>.</summary>
    DeathMountainEscapeEast = 0x0E7,
    /// <summary>Reached by the entrance <see cref="EntranceId.DarkDeathMountainCave2"/>.</summary>
    DarkDeathMountainCave2 = 0x0E8,
    /// <summary>An empty room the game does not use.</summary>
    Empty0E9 = 0x0E9,
    /// <summary>Reached by the entrance <see cref="EntranceId.SpectacleRockCave3"/>.</summary>
    SpectacleRockCave3 = 0x0EA,
    /// <summary>Reached by the entrance <see cref="EntranceId.BumperCaveUpper"/>.</summary>
    BumperCaveUpper = 0x0EB,
    /// <summary>An empty room the game does not use.</summary>
    Empty0EC = 0x0EC,
    /// <summary>Reached by the entrance <see cref="EntranceId.DeathMountainEastCave2"/>.</summary>
    DeathMountainEastCave2 = 0x0ED,
    /// <summary>Reached by the entrance <see cref="EntranceId.DeathMountainEastCave4"/>.</summary>
    DeathMountainEastCave4 = 0x0EE,
    /// <summary>Reached by the entrance <see cref="EntranceId.DeathMountainEastCave6"/>.</summary>
    DeathMountainEastCave6 = 0x0EF,
    /// <summary>Reached by the entrance <see cref="EntranceId.DeathMountainExpressLower"/>.</summary>
    DeathMountainExpressLower = 0x0F0,
    /// <summary>Reached by the entrance <see cref="EntranceId.DeathMountainExpressUpper"/>.</summary>
    DeathMountainExpressUpper = 0x0F1,
    /// <summary>Reached by the entrance <see cref="EntranceId.KakarikoElderHouseWest"/>.</summary>
    KakarikoElderHouseWest = 0x0F2,
    /// <summary>Reached by the entrance <see cref="EntranceId.KakarikoElderHouseEast"/>.</summary>
    KakarikoElderHouseEast = 0x0F3,
    /// <summary>Reached by the entrance <see cref="EntranceId.BrothersHouseWest"/>.</summary>
    BrothersHouseWest = 0x0F4,
    /// <summary>Reached by the entrance <see cref="EntranceId.BrothersHouseEast"/>.</summary>
    BrothersHouseEast = 0x0F5,
    /// <summary>An empty room the game does not use.</summary>
    Empty0F6 = 0x0F6,
    /// <summary>An empty room the game does not use.</summary>
    Empty0F7 = 0x0F7,
    /// <summary>Reached by the entrance <see cref="EntranceId.DarkDeathMountainCave1"/>.</summary>
    DarkDeathMountainCave1 = 0x0F8,
    /// <summary>Reached by the entrance <see cref="EntranceId.SpectacleRockCave1"/>.</summary>
    SpectacleRockCave1 = 0x0F9,
    /// <summary>Reached by the entrance <see cref="EntranceId.SpectacleRockCave2"/>.</summary>
    SpectacleRockCave2 = 0x0FA,
    /// <summary>Reached by the entrance <see cref="EntranceId.BumperCaveLower"/>.</summary>
    BumperCaveLower = 0x0FB,
    /// <summary>An empty room the game does not use.</summary>
    Empty0FC = 0x0FC,
    /// <summary>Reached by the entrance <see cref="EntranceId.DeathMountainEastCave1"/>.</summary>
    DeathMountainEastCave1 = 0x0FD,
    /// <summary>Reached by the entrance <see cref="EntranceId.DeathMountainEastCave3"/>.</summary>
    DeathMountainEastCave3 = 0x0FE,
    /// <summary>Reached by the entrance <see cref="EntranceId.DeathMountainEastCave5"/>.</summary>
    DeathMountainEastCave5 = 0x0FF,
    /// <summary>Reached by the entrance <see cref="EntranceId.ChestGame1"/>.</summary>
    ChestGame1 = 0x100,
    /// <summary>Reached by the entrances <see cref="EntranceId.SnitchHouse1"/>, <see cref="EntranceId.SnitchHouse2"/>.</summary>
    SnitchHouses = 0x101,
    /// <summary>Reached by the entrance <see cref="EntranceId.SickKidsHouse"/>.</summary>
    SickKidsHouse = 0x102,
    /// <summary>Reached by the entrances <see cref="EntranceId.KakarikoTavernSouth"/>, <see cref="EntranceId.KakarikoTavernNorth"/>, <see cref="EntranceId.KakarikoInn"/>.</summary>
    KakarikoTavernAndInn = 0x103,
    /// <summary>Link's house.</summary>
    LinksHouse = 0x104,
    /// <summary>Reached by the entrance <see cref="EntranceId.SahasrahlasHouse"/>.</summary>
    SahasrahlasHouse = 0x105,
    /// <summary>Reached by the entrances <see cref="EntranceId.OutcastsChestGame"/>, <see cref="EntranceId.OutcastsHouse"/>.</summary>
    OutcastsChestGameAndHouse = 0x106,
    /// <summary>Reached by the entrances <see cref="EntranceId.KakarikoLibrary"/>, <see cref="EntranceId.KakarikoShed"/>.</summary>
    KakarikoLibraryAndShed = 0x107,
    /// <summary>Reached by the entrance <see cref="EntranceId.SweepingLadysHouse"/>.</summary>
    SweepingLadysHouse = 0x108,
    /// <summary>Reached by the entrance <see cref="EntranceId.PotionShop"/>.</summary>
    PotionShop = 0x109,
    /// <summary>Reached by the entrance <see cref="EntranceId.AginahsCave"/>.</summary>
    AginahsCave = 0x10A,
    /// <summary>Reached by the entrance <see cref="EntranceId.Dam"/>.</summary>
    Dam = 0x10B,
    /// <summary>Reached by the entrances <see cref="EntranceId.DeathMountainEastCave8"/>, <see cref="EntranceId.FairyCave2"/>.</summary>
    DeathMountainEastCave8AndFairyCave2 = 0x10C,
    /// <summary>Reached by the entrance <see cref="EntranceId.SwampHeartPieceCave"/>.</summary>
    SwampHeartPieceCave = 0x10D,
    /// <summary>Reached by the entrances <see cref="EntranceId.StorytellerCave5"/>, <see cref="EntranceId.StorytellerCave6"/>.</summary>
    StorytellerCaves5And6 = 0x10E,
    /// <summary>Reached by the entrance <see cref="EntranceId.Shop3"/>.</summary>
    Shop3 = 0x10F,
    /// <summary>Reached by the entrance <see cref="EntranceId.Shop1"/>.</summary>
    Shop1 = 0x110,
    /// <summary>Reached by the entrance <see cref="EntranceId.ArcheryGame"/>.</summary>
    ArcheryGame = 0x111,
    /// <summary>Reached by the entrances <see cref="EntranceId.Shop2"/>, <see cref="EntranceId.StorytellerCave2"/>.</summary>
    Shop2AndStorytellerCave2 = 0x112,
    /// <summary>Reached by the entrance <see cref="EntranceId.CapeCave"/>.</summary>
    CapeCave = 0x113,
    /// <summary>Reached by the entrances <see cref="EntranceId.WaterfallOfWishing"/>, <see cref="EntranceId.StorytellerCave3"/>.</summary>
    WaterfallOfWishingAndStorytellerCave3 = 0x114,
    /// <summary>Reached by the entrances <see cref="EntranceId.PondOfHappiness"/>, <see cref="EntranceId.FairyCave4"/>.</summary>
    PondOfHappinessAndFairyCave4 = 0x115,
    /// <summary>Reached by the entrance <see cref="EntranceId.PyramidFairy"/>.</summary>
    PyramidFairy = 0x116,
    /// <summary>Reached by the entrance <see cref="EntranceId.ByrnaCave"/>.</summary>
    ByrnaCave = 0x117,
    /// <summary>Reached by the entrance <see cref="EntranceId.ChestGame2"/>.</summary>
    ChestGame2 = 0x118,
    /// <summary>Reached by the entrance <see cref="EntranceId.BlindsHideout"/>.</summary>
    BlindsHideout = 0x119,
    /// <summary>Reached by the entrance <see cref="EntranceId.StorytellerCave4"/>.</summary>
    StorytellerCave4 = 0x11A,
    /// <summary>Reached by the entrances <see cref="EntranceId.RefillCave1"/>, <see cref="EntranceId.RefillCave2"/>.</summary>
    RefillCaves1And2 = 0x11B,
    /// <summary>Reached by the entrances <see cref="EntranceId.BombShop"/>, <see cref="EntranceId.OutcastsOldHouse"/>.</summary>
    BombShopAndOutcastsOldHouse = 0x11C,
    /// <summary>A cave of five chests no entrance of the game leads to.</summary>
    UnusedChestCave = 0x11D,
    /// <summary>Reached by the entrances <see cref="EntranceId.StorytellerCave1"/>, <see cref="EntranceId.FairyCave3"/>.</summary>
    StorytellerCave1AndFairyCave3 = 0x11E,
    /// <summary>Reached by the entrances <see cref="EntranceId.KakarikoShop"/>, <see cref="EntranceId.LumberjacksHouse"/>.</summary>
    KakarikoShopAndLumberjacksHouse = 0x11F,
    /// <summary>Reached by the entrances <see cref="EntranceId.GoodBeeCave"/>, <see cref="EntranceId.IceRodCave"/>.</summary>
    GoodBeeCaveAndIceRodCave = 0x120,
    /// <summary>Reached by the entrance <see cref="EntranceId.Smithy"/>.</summary>
    Smithy = 0x121,
    /// <summary>Reached by the entrances <see cref="EntranceId.FortuneTeller1"/>, <see cref="EntranceId.FortuneTeller2"/>.</summary>
    FortuneTellers = 0x122,
    /// <summary>Reached by the entrance <see cref="EntranceId.ThiefHideout1"/>.</summary>
    ThiefHideout1 = 0x123,
    /// <summary>Reached by the entrances <see cref="EntranceId.ThiefHideout2"/>, <see cref="EntranceId.HeartPieceCave1"/>.</summary>
    ThiefHideout2AndHeartPieceCave1 = 0x124,
    /// <summary>Reached by the entrances <see cref="EntranceId.ThiefHideout3"/>, <see cref="EntranceId.RefillCave3"/>.</summary>
    ThiefHideout3AndRefillCave3 = 0x125,
    /// <summary>Reached by the entrances <see cref="EntranceId.FairyCave5"/>, <see cref="EntranceId.HeartPieceCave2"/>.</summary>
    FairyCave5AndHeartPieceCave2 = 0x126,
    /// <summary>Reached by the entrance <see cref="EntranceId.HeartPieceCaveDrop"/>.</summary>
    HeartPieceCaveDrop = 0x127,
}
