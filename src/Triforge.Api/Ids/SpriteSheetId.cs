namespace Triforge.Api;

/// <summary>
/// The game's sprite sheets (<c>Game.Graphics.SpriteSheets[SpriteSheetId.Moldorm]</c>), named after the sprites that draw
/// from them.
/// </summary>
public enum SpriteSheetId
{
    /// <summary>Link's rods, hammer and bow as he uses them, and what the game shows when it starts.</summary>
    LinkRodsHammerBow = 0,
    /// <summary>The things every light world area shows: bushes, rocks, signs, the common items.</summary>
    OverworldCommon = 1,
    /// <summary>The Ether medallion's lightning and clouds.</summary>
    EtherSpell = 2,
    /// <summary>The Bombos medallion's flames; the explosions of some enemies (Lanmolas).</summary>
    BombosSpell = 3,
    /// <summary>The Quake medallion's serpent and shock waves.</summary>
    QuakeSpell = 4,
    /// <summary>The game over screen's letters and fairy.</summary>
    GameOver = 5,
    /// <summary>Effects every place shows.</summary>
    CommonEffects1 = 6,
    /// <summary>Effects and items every place shows (hearts, fairies, magic).</summary>
    CommonEffects2 = 7,
    /// <summary>The title screen's own pictures.</summary>
    TitleScreen = 8,
    /// <summary>A spell's clouds, light beam and sparkles the game never loads.</summary>
    UnusedSpell = 9,
    /// <summary>The things every room shows: pots, keys, the common items, many people.</summary>
    DungeonCommon = 10,
    /// <summary>The things every dark world area shows.</summary>
    DarkWorldCommon = 11,
    /// <summary>Octoroks, Octoballoons, crabs.</summary>
    OctoroksAndCrabs = 12,
    /// <summary>The green spear soldier.</summary>
    SpearSoldier = 13,
    /// <summary>Kakariko's adults, the lumberjacks, the thief.</summary>
    VillagersAndThief = 14,
    /// <summary>What falls when Link dashes into something.</summary>
    DashItems = 15,
    /// <summary>Deadrocks, Tektites, Armos statues.</summary>
    DeadrockAndTektite = 16,
    /// <summary>Ravens, Buzzblobs, bush and rock hoarders, the locksmith.</summary>
    RavenAndBuzzblob = 17,
    /// <summary>Vultures, the desert's statue and tablet.</summary>
    DesertSprites = 18,
    /// <summary>The green knife soldier.</summary>
    KnifeSoldier = 19,
    /// <summary>The bully and his ball, Lynels.</summary>
    BullyAndLynel = 20,
    /// <summary>Poes, talking trees, the purple chest.</summary>
    PoeAndTalkingTree = 21,
    /// <summary>Hinoxes and Ropas.</summary>
    HinoxAndRopa = 22,
    /// <summary>Moblins, Snapdragons.</summary>
    MoblinAndSnapdragon = 23,
    /// <summary>The catfish.</summary>
    Catfish = 24,
    /// <summary>Kiki the monkey, Swamolas, the dark world's ravens.</summary>
    KikiAndSwamola = 25,
    /// <summary>Ganon as a bat, flying out of Agahnim's tower to the pyramid.</summary>
    GanonBat = 26,
    /// <summary>Zirros and Pikits.</summary>
    ZirroAndPikit = 27,
    /// <summary>Rats, Ropes, Keese, the lost old man.</summary>
    RatsAndKeese = 28,
    /// <summary>The Armos Knights.</summary>
    ArmosKnight = 29,
    /// <summary>Mini Helmasaurs, mini Moldorms, Hardhat Beetles, Terrorpins.</summary>
    MiniHelmasaurAndBeetle = 30,
    /// <summary>Stalfos, Baris, sparks, fire bars.</summary>
    StalfosAndBari = 31,
    /// <summary>Stalfos Knights, Zols and Gels, Babasus.</summary>
    StalfosKnightAndZol = 32,
    /// <summary>Ganon, first part.</summary>
    Ganon1 = 33,
    /// <summary>Firesnakes and Hovers.</summary>
    FiresnakeAndHover = 34,
    /// <summary>Gibdos.</summary>
    Gibdo = 35,
    /// <summary>The dark world's rats, Ropes and Keese.</summary>
    DarkRatsAndKeese = 36,
    /// <summary>Sluggulas.</summary>
    Sluggula = 37,
    /// <summary>Pengators and Freezors.</summary>
    PengatorAndFreezor = 38,
    /// <summary>Rollers, Pokeys, Chain Chomps, the crystal switch.</summary>
    RollersAndChainChomp = 39,
    /// <summary>Zazaks and Gibos.</summary>
    ZazakAndGibo = 40,
    /// <summary>Wizzrobes, the dark world's soldiers.</summary>
    WizzrobeAndDarkSoldier = 41,
    /// <summary>Kodongos, spike blocks, Terrorpins.</summary>
    KodongoAndSpikes = 42,
    /// <summary>Nothing.</summary>
    Empty043 = 43,
    /// <summary>Popos and Beamos.</summary>
    PopoAndBeamos = 44,
    /// <summary>The ending's last words.</summary>
    TheEnd = 45,
    /// <summary>Eyegores.</summary>
    Eyegore = 46,
    /// <summary>Debirandos and wall cannons.</summary>
    DebirandoAndWallCannons = 47,
    /// <summary>Moldorm.</summary>
    Moldorm = 48,
    /// <summary>The Lanmolas.</summary>
    Lanmolas = 49,
    /// <summary>The Triforce's room after Ganon: the Triforce, its light and sparkles.</summary>
    TriforceRoom = 50,
    /// <summary>Ganon, third part.</summary>
    Ganon3 = 51,
    /// <summary>The ending's people, first part.</summary>
    Ending1 = 52,
    /// <summary>The ending's people, second part.</summary>
    Ending2 = 53,
    /// <summary>The Master Sword and the grove's animals.</summary>
    MasterSwordGrove = 54,
    /// <summary>The hobo under the bridge.</summary>
    Hobo = 55,
    /// <summary>Mothula.</summary>
    Mothula = 56,
    /// <summary>Arrghus, the Arrghi, the big fairy.</summary>
    ArrghusAndBigFairy = 57,
    /// <summary>The Helmasaur King, first part.</summary>
    HelmasaurKing1 = 58,
    /// <summary>Blind.</summary>
    Blind = 59,
    /// <summary>Kholdstare.</summary>
    Kholdstare = 60,
    /// <summary>Vitreous.</summary>
    Vitreous = 61,
    /// <summary>The Helmasaur King, second part.</summary>
    HelmasaurKing2 = 62,
    /// <summary>Trinexx, first part.</summary>
    Trinexx1 = 63,
    /// <summary>Trinexx, second part.</summary>
    Trinexx2 = 64,
    /// <summary>Ganon, second part.</summary>
    Ganon2 = 65,
    /// <summary>Agahnim.</summary>
    Agahnim = 66,
    /// <summary>Agahnim casting, his energy balls.</summary>
    AgahnimMagic = 67,
    /// <summary>King Zora and the walking Zoras.</summary>
    ZoraKing = 68,
    /// <summary>Ganon, fourth part: his cape, his trident.</summary>
    Ganon4 = 69,
    /// <summary>The javelin, bomb, assault and ball and chain soldiers.</summary>
    JavelinAndBombSoldiers = 70,
    /// <summary>Link's uncle and the priest.</summary>
    UncleAndPriest = 71,
    /// <summary>The castle's guards and the archers.</summary>
    GuardsAndArchers = 72,
    /// <summary>What every soldier shares; cuccos.</summary>
    Soldiers = 73,
    /// <summary>Kakariko's people: the sweeping lady, the bottle vendor, the elder's wife...</summary>
    Villagers1 = 74,
    /// <summary>Shopkeepers, the fortune teller, storytellers.</summary>
    Shopkeepers = 75,
    /// <summary>The elder and the witch.</summary>
    ElderAndWitch = 76,
    /// <summary>The fortune teller and the bomb shop's keeper.</summary>
    FortuneTellerAndBombShop = 77,
    /// <summary>The flute kid and the haunted grove's animals.</summary>
    FluteKidAndGroveAnimals = 78,
    /// <summary>Kakariko's people: the quarreling brothers, the running man...</summary>
    Villagers2 = 79,
    /// <summary>Kakariko's people: the innkeeper, the snitch ladies, the maze game's lady...</summary>
    Villagers3 = 80,
    /// <summary>The sick kid.</summary>
    SickKid = 81,
    /// <summary>Pull switches, Anti-Fairies, spikes, bumpers, laser eyes.</summary>
    DungeonTraps1 = 82,
    /// <summary>Crystal and water switches, laser eyes.</summary>
    DungeonTraps2 = 83,
    /// <summary>A block shrinking as it falls into a pit, the items' sparkles.</summary>
    FallingBlocks = 84,
    /// <summary>Agahnim's lightning and Zelda sent away, in the altar's scene.</summary>
    AgahnimCutscene = 85,
    /// <summary>The dungeon map's room shapes, third part.</summary>
    DungeonMapRooms3 = 86,
    /// <summary>The dungeon map's room shapes, fourth part.</summary>
    DungeonMapRooms4 = 87,
    /// <summary>Who follows Link: the purple chest and the super bomb.</summary>
    PurpleChestAndSuperBomb = 88,
    /// <summary>Who follows Link: the locksmith's man, Kiki the monkey.</summary>
    Followers4 = 89,
    /// <summary>Pictures of the items Link receives.</summary>
    ReceivedItems1 = 90,
    /// <summary>Pictures of the items Link receives.</summary>
    ReceivedItems2 = 91,
    /// <summary>Pictures of the items Link receives.</summary>
    ReceivedItems3 = 92,
    /// <summary>Pictures of the items Link receives; the movable mantle.</summary>
    ReceivedItems4 = 93,
    /// <summary>Link's sword as he swings it.</summary>
    LinkSwords = 94,
    /// <summary>Link's swords and shields.</summary>
    LinkSwordsAndShields = 95,
    /// <summary>The items Link holds: rods, hammer, net, canes.</summary>
    LinkItems = 96,
    /// <summary>The dungeon map's floor numbers, frame and Link's head.</summary>
    DungeonMapFloors = 97,
    /// <summary>The dungeon map's room shapes, first part.</summary>
    DungeonMapRooms1 = 98,
    /// <summary>The dungeon map's room shapes, second part.</summary>
    DungeonMapRooms2 = 99,
    /// <summary>Who follows Link.</summary>
    Followers1 = 100,
    /// <summary>Who follows Link.</summary>
    Followers2 = 101,
    /// <summary>Who follows Link.</summary>
    Followers3 = 102,
    /// <summary>The pictures of the intro's legend (4 colors).</summary>
    IntroLegend = 103,
    /// <summary>The backdrop of the intro's legend (4 colors).</summary>
    IntroLegendBackdrop = 104,
    /// <summary>The menus' own pictures and letters.</summary>
    Menu1 = 105,
    /// <summary>The menus' own pictures and letters.</summary>
    Menu2 = 106,
    /// <summary>The HUD's and menus' item pictures.</summary>
    Menu3 = 107,
}
