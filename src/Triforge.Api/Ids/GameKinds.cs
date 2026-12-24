namespace Triforge.Api;

/// <summary>
/// The game's dungeons, by the game's number (its palace index): <see cref="DungeonRegistry"/>. A mod's dungeon has its
/// own (<see cref="ModDungeon.DungeonId"/>, 0x20 on).
/// </summary>
public enum DungeonId
{
    /// <summary>No dungeon (a cave, a house: an entrance's).</summary>
    None = -1,
    /// <summary>Hyrule Castle's sewers (the escape with Zelda).</summary>
    Sewers = 0,
    HyruleCastle = 1,
    EasternPalace = 2,
    DesertPalace = 3,
    /// <summary>Agahnim's tower (Hyrule Castle's tower).</summary>
    AgahnimsTower = 4,
    SwampPalace = 5,
    PalaceOfDarkness = 6,
    MiseryMire = 7,
    SkullWoods = 8,
    IcePalace = 9,
    TowerOfHera = 10,
    ThievesTown = 11,
    TurtleRock = 12,
    GanonsTower = 13,
}

/// <summary>The story's step in the game file (<see cref="GameStory.Progress"/>, <see cref="GameStory.WorldStep"/>).</summary>
public enum StoryProgress
{
    /// <summary>The start: the rainy night, Zelda calling.</summary>
    Start = 0,
    /// <summary>The uncle gave Link his sword.</summary>
    UncleGaveSword = 1,
    /// <summary>Zelda rescued (she waits at the sanctuary).</summary>
    ZeldaRescued = 2,
    /// <summary>Agahnim beaten at the castle's tower (the Dark World's adventure).</summary>
    AgahnimBeaten = 3,
}

/// <summary>What the world map marks for the player (<see cref="GameStory.MapMarker"/>), as the story moves it on.</summary>
public enum MapMarker
{
    /// <summary>Hyrule Castle (Zelda's call).</summary>
    HyruleCastle = 0,
    /// <summary>Kakariko (the priest's word: find the elder).</summary>
    Kakariko = 1,
    /// <summary>The elder's hideout in the east (the boy by the trough told).</summary>
    EldersHideout = 2,
    /// <summary>The three pendants' dungeons (Sahasrahla's word).</summary>
    Pendants = 3,
    /// <summary>The Master Sword's grove (the three pendants got).</summary>
    MasterSword = 4,
    /// <summary>Agahnim's tower (the Master Sword drawn).</summary>
    AgahnimsTower = 5,
    /// <summary>The Dark World's first crystal (Agahnim beaten).</summary>
    FirstCrystal = 6,
    /// <summary>The crystals' dungeons.</summary>
    Crystals = 7,
}

/// <summary>The scenes of the credits, in the game's order (<see cref="StoryCredits"/>).</summary>
public enum CreditsScene
{
    KingsReturn = 0,
    LoyalSage = 1,
    SahasrahlasHomecoming = 2,
    VulturesRuleTheDesert = 3,
    BullyMakesAFriend = 4,
    UncleRecovers = 5,
    /// <summary>Flippers for sale (the Zora king).</summary>
    FlippersForSale = 6,
    WitchAndAssistant = 7,
    TwinLumberjacks = 8,
    FluteBoyPlaysAgain = 9,
    /// <summary>Venus, queen of faeries.</summary>
    QueenOfFaeries = 10,
    DwarvenSwordsmiths = 11,
    BugCatchingKid = 12,
    LostOldMan = 13,
    ForestThief = 14,
    /// <summary>And the Master Sword sleeps again.</summary>
    MasterSwordSleeps = 15,
}

/// <summary>The game's state of a sprite's slot (<see cref="Sprite.State"/>).</summary>
public enum SpriteState
{
    /// <summary>The slot is free.</summary>
    Inactive = 0,
    /// <summary>Falling into a pit.</summary>
    Falling = 1,
    /// <summary>Vanishing in a puff of smoke.</summary>
    Poof = 2,
    Drowning = 3,
    Exploding = 4,
    /// <summary>Falling (the second kind: into a hole to the room below).</summary>
    FallingDown = 5,
    Dying = 6,
    Burning = 7,
    /// <summary>Being set up (its first frame).</summary>
    Initializing = 8,
    Active = 9,
    /// <summary>Carried by Link.</summary>
    Carried = 10,
    Stunned = 11,
}

/// <summary>The color of Link's mail (his tunic): the game's levels 0-2.</summary>
public enum MailColor
{
    Green = 0,
    Blue = 1,
    Red = 2,
}

/// <summary>A ware of the game's shops (the shopkeeper's subtype, <see cref="ShopPlace.Ware"/>).</summary>
public enum ShopWareKind
{
    /// <summary>A red potion for 150 rupees.</summary>
    RedPotion = 7,
    FightersShield = 8,
    FireShield = 9,
    Heart = 10,
    Arrows = 11,
    Bombs = 12,
    Bee = 13,
    /// <summary>The witch's red potion (120 rupees), left of her.</summary>
    WitchRedPotion = 14,
    /// <summary>The witch's green potion (60 rupees), in the middle.</summary>
    WitchGreenPotion = 15,
    /// <summary>The witch's blue potion (160 rupees), right of her.</summary>
    WitchBluePotion = 16,
}

/// <summary>How a room's lower layer (BG2) is drawn: its header's (<see cref="RoomDefinition.Background"/>).</summary>
public enum RoomBackground
{
    Off = 0,
    Parallax = 1,
    /// <summary>Dark (needs the lamp).</summary>
    Dark = 2,
    /// <summary>The lower layer drawn on top.</summary>
    OnTop = 3,
    Translucent = 4,
    Parallax2 = 5,
    Normal = 6,
    /// <summary>Added to the upper layer (light).</summary>
    Addition = 7,
}

/// <summary>Which layers Link walks on in a room: its header's (<see cref="RoomDefinition.Collision"/>).</summary>
public enum RoomCollision
{
    /// <summary>One layer.</summary>
    One = 0,
    /// <summary>Both layers.</summary>
    Both = 1,
    /// <summary>Both layers, the lower one scrolling.</summary>
    BothScrolling = 2,
    MovingFloor = 3,
    MovingWater = 4,
}

/// <summary>A room's effect: its header's (<see cref="RoomDefinition.Effect"/>).</summary>
public enum RoomEffect
{
    /// <summary>No effect.</summary>
    None = 0,
    Effect1 = 1,
    MovingFloor = 2,
    MovingWater = 3,
    Effect4 = 4,
    RedFlashes = 5,
    /// <summary>The floor seen only by torch light.</summary>
    TorchesToSeeFloor = 6,
    /// <summary>Ganon's room.</summary>
    GanonsRoom = 7,
}

/// <summary>
/// A room's tag (its header's two routines, <see cref="RoomDefinition.Tag1"/> and <see cref="RoomDefinition.Tag2"/>):
/// what opens its shutters, gives its chest, moves its water... NW, NE, SW, SE, W, E, N, S: the room's quarter or half
/// the condition watches. Holes0 to Holes8: a floor switch pressed swaps the room's floor for another of its overlays
/// (holes open or close).
/// </summary>
public enum RoomTag
{
    /// <summary>No tag.</summary>
    None = 0,
    KillToOpenNW = 1, KillToOpenNE = 2, KillToOpenSW = 3, KillToOpenSE = 4,
    KillToOpenW = 5, KillToOpenE = 6, KillToOpenN = 7, KillToOpenS = 8,
    /// <summary>Every enemy of the quarter beaten: the shutters open.</summary>
    ClearQuadrantToOpen = 9,
    /// <summary>Every enemy of the room beaten: the shutters open.</summary>
    ClearRoomToOpen = 10,
    MoveBlockToOpenNW = 11, MoveBlockToOpenNE = 12, MoveBlockToOpenSW = 13, MoveBlockToOpenSE = 14,
    MoveBlockToOpenW = 15, MoveBlockToOpenE = 16, MoveBlockToOpenN = 17, MoveBlockToOpenS = 18,
    MoveBlockToOpen = 19,
    PullLeverToOpen = 20,
    /// <summary>The dungeon's boss beaten: the door opens.</summary>
    ClearLevelToOpen = 21,
    /// <summary>A floor switch held down opens the door.</summary>
    SwitchHoldToOpen = 22,
    /// <summary>A floor switch opens and closes the door.</summary>
    SwitchToggleToOpen = 23,
    /// <summary>The room's water drains away once its water puzzle is worked.</summary>
    TurnOffWater = 24,
    /// <summary>The room fills with water once its water puzzle is worked.</summary>
    TurnOnWater = 25,
    /// <summary>The floodgate: once worked its water flows, and the game file keeps it (indoors and on the overworld).</summary>
    WaterGate = 26,
    WaterTwin = 27,
    SecretWallRight = 28,
    SecretWallLeft = 29,
    Crash1 = 30,
    Crash2 = 31,
    SwitchBombsWall = 32,
    Holes0 = 33,
    OpenChestForHoles0 = 34,
    Holes1 = 35,
    Holes2 = 36,
    KillToClearLevel = 37,
    KillToMoveBlockSE = 38,
    /// <summary>A chest appears when something is triggered.</summary>
    TriggeredChest = 39,
    LeverBombsWall = 40,
    KillForChestNW = 41, KillForChestNE = 42, KillForChestSW = 43, KillForChestSE = 44,
    KillForChestW = 45, KillForChestE = 46, KillForChestN = 47, KillForChestS = 48,
    ClearQuadrantForChest = 49,
    ClearRoomForChest = 50,
    LightTorchesToOpen = 51,
    Holes3 = 52, Holes4 = 53, Holes5 = 54, Holes6 = 55,
    AgahnimsRoom = 56,
    Holes7 = 57, Holes8 = 58,
    OpenChestForHoles8 = 59,
    MoveBlockForChest = 60,
    KillToOpenGanonsDoor = 61,
    LightTorchesForChest = 62,
    KillBossAgain = 63,
}

/// <summary>A room door's type (the game's door types: <see cref="RoomDoor(Facing, int, RoomDoorType)"/>).</summary>
public enum RoomDoorType
{
    Normal = 0x00,
    /// <summary>A normal door (its second kind).</summary>
    Normal2 = 0x02,
    Type04 = 0x04,
    /// <summary>A building's entrance door, outdoors.</summary>
    Entrance = 0x06,
    WaterfallTunnel = 0x08,
    LargeEntrance = 0x0A,
    LargeEntrance2 = 0x0C,
    CaveEntrance = 0x0E,
    CaveEntrance2 = 0x10,
    /// <summary>The way out to the overworld.</summary>
    ExitToOverworld = 0x12,
    ThroneRoom = 0x14,
    /// <summary>A doorway that moves Link to the other layer.</summary>
    LayerChange = 0x16,
    /// <summary>Shutters, both ways.</summary>
    Shutters = 0x18,
    Invisible = 0x1A,
    /// <summary>A door a small key opens.</summary>
    SmallKey = 0x1C,
    /// <summary>A door the big key opens.</summary>
    BigKey = 0x1E,
    /// <summary>Stairs behind a door a small key opens (one of four).</summary>
    SmallKeyStairs1 = 0x20, SmallKeyStairs2 = 0x22, SmallKeyStairs3 = 0x24, SmallKeyStairs4 = 0x26,
    /// <summary>A wall a bomb breaks.</summary>
    Bombable = 0x28,
    /// <summary>A wall a bomb breaks with a large explosion.</summary>
    LargeExplosion = 0x30,
    /// <summary>A curtain the sword slashes.</summary>
    Slashable = 0x32,
    Type36 = 0x36,
    Type38 = 0x38,
    /// <summary>A normal door (the high kinds' first).</summary>
    Normal3 = 0x40,
    Shutter = 0x44,
    /// <summary>The door of a warp room.</summary>
    WarpRoom = 0x46,
    /// <summary>A shutter that closes behind Link (up or right).</summary>
    ShutterTrapUpRight = 0x48,
    /// <summary>A shutter that closes behind Link (down or left).</summary>
    ShutterTrapDownLeft = 0x4A,
}

/// <summary>How a room's 512 x 512 pixels are cut into parts, each seen alone with walls around it (<see cref="RoomDefinition.Layout"/>).</summary>
public enum RoomLayout
{
    /// <summary>Four quarters.</summary>
    FourQuarters,
    /// <summary>Two columns, left and right.</summary>
    TwoColumns,
    /// <summary>Two quarters on the left, a column on the right.</summary>
    LeftQuartersRightColumn,
    /// <summary>A column on the left, two quarters on the right.</summary>
    LeftColumnRightQuarters,
    /// <summary>Two rows, top and bottom.</summary>
    TwoRows,
    /// <summary>Two quarters at the top, a row at the bottom.</summary>
    TopQuartersBottomRow,
    /// <summary>A row at the top, two quarters at the bottom.</summary>
    TopRowBottomQuarters,
    /// <summary>One room of the whole.</summary>
    OneRoom,
}
