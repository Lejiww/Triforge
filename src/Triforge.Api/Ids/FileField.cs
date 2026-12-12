namespace Triforge.Api;

/// <summary>
/// The fields of the game file that have a name (<see cref="GameFile"/>: <c>Game.File[FileField.Bombs]</c>,
/// <c>Game.File.Words[FileField.Rupees]</c>). The API's objects cover them (<c>Game.Link</c>, <c>Game.Items</c>,
/// <c>Game.Story</c>): these are for reading or writing the file itself.
/// </summary>
public enum FileField
{
    /// <summary>The bow and arrows Link has (none, bow, bow and arrows, silver bow, silver bow and arrows).</summary>
    Bow = 0x340,
    /// <summary>The boomerang (none, blue, red).</summary>
    Boomerang = 0x341,
    /// <summary>The hookshot.</summary>
    Hookshot = 0x342,
    /// <summary>How many bombs.</summary>
    Bombs = 0x343,
    /// <summary>The mushroom or the magic powder.</summary>
    MushroomOrPowder = 0x344,
    /// <summary>The fire rod.</summary>
    FireRod = 0x345,
    /// <summary>The ice rod.</summary>
    IceRod = 0x346,
    /// <summary>The Bombos medallion.</summary>
    Bombos = 0x347,
    /// <summary>The Ether medallion.</summary>
    Ether = 0x348,
    /// <summary>The Quake medallion.</summary>
    Quake = 0x349,
    /// <summary>The lamp.</summary>
    Lamp = 0x34A,
    /// <summary>The hammer.</summary>
    Hammer = 0x34B,
    /// <summary>The shovel or the flute.</summary>
    ShovelOrFlute = 0x34C,
    /// <summary>The bug net.</summary>
    BugNet = 0x34D,
    /// <summary>The Book of Mudora.</summary>
    Book = 0x34E,
    /// <summary>The bottle chosen in the menu.</summary>
    SelectedBottle = 0x34F,
    /// <summary>The Cane of Somaria.</summary>
    Somaria = 0x350,
    /// <summary>The Cane of Byrna.</summary>
    Byrna = 0x351,
    /// <summary>The magic cape.</summary>
    Cape = 0x352,
    /// <summary>The magic mirror.</summary>
    Mirror = 0x353,
    /// <summary>The gloves (none, power glove, titan's mitt).</summary>
    Gloves = 0x354,
    /// <summary>The Pegasus boots.</summary>
    Boots = 0x355,
    /// <summary>The flippers.</summary>
    Flippers = 0x356,
    /// <summary>The Moon Pearl.</summary>
    MoonPearl = 0x357,
    /// <summary>The sword (none, fighter's, master, tempered, golden).</summary>
    Sword = 0x359,
    /// <summary>The shield (none, fighter's, fire, mirror).</summary>
    Shield = 0x35A,
    /// <summary>The mail (green, blue, red).</summary>
    Armor = 0x35B,
    /// <summary>The first bottle and what it holds.</summary>
    Bottle1 = 0x35C,
    /// <summary>The second bottle and what it holds.</summary>
    Bottle2 = 0x35D,
    /// <summary>The third bottle and what it holds.</summary>
    Bottle3 = 0x35E,
    /// <summary>The fourth bottle and what it holds.</summary>
    Bottle4 = 0x35F,
    /// <summary>The rupees (a word: <see cref="GameFile.Words"/>).</summary>
    Rupees = 0x360,
    /// <summary>The compasses, a bit for each dungeon (a word).</summary>
    Compasses = 0x364,
    /// <summary>The big keys, a bit for each dungeon (a word).</summary>
    BigKeys = 0x366,
    /// <summary>The dungeon maps, a bit for each dungeon (a word).</summary>
    Maps = 0x368,
    /// <summary>The pieces of heart of the next heart (0-3).</summary>
    HeartPieces = 0x36B,
    /// <summary>The health Link can have (8 for a heart).</summary>
    HealthCapacity = 0x36C,
    /// <summary>The health Link has (8 for a heart).</summary>
    Health = 0x36D,
    /// <summary>The magic Link has.</summary>
    Magic = 0x36E,
    /// <summary>The small keys of the dungeon Link is in.</summary>
    Keys = 0x36F,
    /// <summary>How many times the bombs Link can carry were raised.</summary>
    BombCapacityUpgrades = 0x370,
    /// <summary>How many times the arrows Link can carry were raised.</summary>
    ArrowCapacityUpgrades = 0x371,
    /// <summary>The pendants won, a bit for each.</summary>
    Pendants = 0x374,
    /// <summary>How many arrows.</summary>
    Arrows = 0x377,
    /// <summary>The crystals won, a bit for each.</summary>
    Crystals = 0x37A,
    /// <summary>What magic costs (0 the whole price, 1 half, 2 a quarter).</summary>
    MagicUse = 0x37B,
    /// <summary>How far the story is (<see cref="StoryProgress"/>).</summary>
    StoryProgress = 0x3C5,
    /// <summary>The story's flags (the uncle met, the priest visited...).</summary>
    ProgressFlags = 0x3C6,
    /// <summary>What the world map marks (<see cref="MapMarker"/>).</summary>
    MapMarker = 0x3C7,
    /// <summary>Where a game goes on from.</summary>
    StartPlaces = 0x3C8,
    /// <summary>Who follows Link.</summary>
    Follower = 0x3CC,
}
