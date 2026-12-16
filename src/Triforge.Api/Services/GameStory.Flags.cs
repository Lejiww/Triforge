using System;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>The main story's marks in the game file (<see cref="GameStory.Flags"/>), besides its step (<see cref="GameStory.Progress"/>).</summary>
[Flags]
public enum StoryFlags
{
    /// <summary>No mark set.</summary>
    None = 0,
    /// <summary>Link took his uncle's sword and shield in the castle's passage.</summary>
    UncleGiftTaken = 0x01,
    /// <summary>The sanctuary's priest spoke his last words.</summary>
    PriestDied = 0x02,
    /// <summary>Zelda is at the sanctuary.</summary>
    ZeldaAtSanctuary = 0x04,
    /// <summary>The uncle has left Link's house.</summary>
    UncleLeftHouse = 0x10,
    /// <summary>Aginah told Link of the Book of Mudora.</summary>
    AginahSpoke = 0x20,
}

/// <summary>The side quests done in the game file (<see cref="GameStory.SideQuests"/>).</summary>
[Flags]
public enum SideQuests
{
    /// <summary>No side quest done.</summary>
    None = 0,
    /// <summary>The man under the bridge gave his bottle.</summary>
    HoboGaveBottle = 0x01,
    /// <summary>The bottle seller's bottle was bought.</summary>
    BottleBought = 0x02,
    /// <summary>The flute boy gave the shovel.</summary>
    ShovelGiven = 0x08,
    /// <summary>The purple chest was opened (its bottle given).</summary>
    PurpleChestOpened = 0x10,
    /// <summary>The smith's partner was brought home: the smiths temper swords.</summary>
    SmithRescued = 0x20,
    /// <summary>The smiths were paid to temper the sword (it is with them until it is ready).</summary>
    TemperingPaid = 0x80,
}

/// <summary>Who follows Link (<see cref="PlayerCharacter.Follower"/>), as the game numbers them.</summary>
public enum Follower
{
    /// <summary>Nobody follows Link.</summary>
    None = 0,
    /// <summary>Princess Zelda.</summary>
    Zelda = 1,
    /// <summary>The lost old man of the mountain.</summary>
    OldMan = 4,
    /// <summary>The uncle's call before the intro's walk (Zelda's telepathy, invisible).</summary>
    UncleMessage = 5,
    /// <summary>The blind maiden (the thief in her place).</summary>
    BlindMaiden = 6,
    /// <summary>The smith's partner turned into a frog.</summary>
    Frog = 7,
    /// <summary>The smith's partner, back to himself.</summary>
    Smith = 8,
    /// <summary>The locksmith's man (the purple chest's owner).</summary>
    Locksmith = 9,
    /// <summary>Kiki the monkey.</summary>
    Kiki = 10,
    /// <summary>The purple chest.</summary>
    PurpleChest = 12,
    /// <summary>The super bomb.</summary>
    SuperBomb = 13,
    /// <summary>The pedestal's call (Zelda's telepathy, invisible).</summary>
    PedestalMessage = 14,
}

// Game.Story: the story's marks and the side quests in the game file (its summary is with the class's main part).
public sealed partial class GameStory
{
    /// <summary>The main story's marks in the game file (besides its step, <see cref="Progress"/>).</summary>
    public StoryFlags Flags { get => (StoryFlags)Ram.sram_progress_flags; set => Ram.sram_progress_flags = (byte)value; }

    /// <summary>The side quests done in the game file.</summary>
    public SideQuests SideQuests { get => (SideQuests)Ram.sram_progress_indicator_3; set => Ram.sram_progress_indicator_3 = (byte)value; }

    /// <summary>
    /// What the world map marks (the game file's: 0 none, 1 the sanctuary, 3 Sahasrahla's pendants... up to 6 the
    /// crystals, as the story sets it).
    /// </summary>
    public MapMarker MapMarker { get => (MapMarker)Ram.savegame_map_icons_indicator; set => Ram.savegame_map_icons_indicator = (byte)value; }
}
