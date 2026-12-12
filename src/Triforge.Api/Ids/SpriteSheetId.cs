namespace Triforge.Api;

/// <summary>
/// The game's sprite sheets (<c>Game.Graphics.SpriteSheets[SpriteSheetId.Moldorm]</c>), named after the sprites that draw
/// from them. <c>SheetNNN</c>: a sheet with no name yet (its number in the game's data).
/// </summary>
public enum SpriteSheetId
{
    Sheet000 = 0,
    /// <summary>The things every light world area shows: bushes, rocks, signs, the common items.</summary>
    OverworldCommon = 1,
    Sheet002 = 2,
    Sheet003 = 3,
    Sheet004 = 4,
    /// <summary>The game over screen's letters and fairy.</summary>
    GameOver = 5,
    /// <summary>Effects every place shows.</summary>
    CommonEffects1 = 6,
    /// <summary>Effects and items every place shows (hearts, fairies, magic).</summary>
    CommonEffects2 = 7,
    /// <summary>The title screen's own pictures.</summary>
    TitleScreen = 8,
    Sheet009 = 9,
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
    Sheet025 = 25,
    Sheet026 = 26,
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
    Sheet032 = 32,
    /// <summary>Ganon, first part.</summary>
    Ganon1 = 33,
    /// <summary>Firesnakes and Hovers.</summary>
    FiresnakeAndHover = 34,
    /// <summary>Gibdos.</summary>
    Gibdo = 35,
    Sheet036 = 36,
    /// <summary>Sluggulas.</summary>
    Sluggula = 37,
    /// <summary>Pengators and Freezors.</summary>
    PengatorAndFreezor = 38,
    /// <summary>Rollers, Pokeys, Chain Chomps, the crystal switch.</summary>
    RollersAndChainChomp = 39,
    /// <summary>Zazaks and Gibos.</summary>
    ZazakAndGibo = 40,
    Sheet041 = 41,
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
    Sheet050 = 50,
    Sheet051 = 51,
    Sheet052 = 52,
    Sheet053 = 53,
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
    Sheet067 = 67,
    Sheet068 = 68,
    Sheet069 = 69,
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
    Sheet084 = 84,
    Sheet085 = 85,
    Sheet086 = 86,
    Sheet087 = 87,
    Sheet088 = 88,
    Sheet089 = 89,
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
    Sheet097 = 97,
    Sheet098 = 98,
    Sheet099 = 99,
    /// <summary>Who follows Link.</summary>
    Followers1 = 100,
    /// <summary>Who follows Link.</summary>
    Followers2 = 101,
    /// <summary>Who follows Link.</summary>
    Followers3 = 102,
    Sheet103 = 103,
    Sheet104 = 104,
    /// <summary>The menus' own pictures and letters.</summary>
    Menu1 = 105,
    /// <summary>The menus' own pictures and letters.</summary>
    Menu2 = 106,
    /// <summary>The HUD's and menus' item pictures.</summary>
    Menu3 = 107,
}
