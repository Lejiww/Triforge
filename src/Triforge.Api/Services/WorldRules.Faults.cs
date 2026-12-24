using System;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// Faults and oddities of the original game that a mod may put right (<see cref="WorldRules.Corrected"/>), named after
/// what the game does. All of them are there while no mod does.
/// </summary>
[Flags]
public enum GameFaults : long
{
    /// <summary>The game as it is.</summary>
    None = 0,
    /// <summary>
    /// The bomb shop sells the big bomb only once the two smiths are together again, besides the two red crystals.
    /// </summary>
    BigBombNeedsSmiths = Triforge.ZeldaGame.GameFaults.BigBombNeedsSmiths,
    /// <summary>
    /// With the Master Sword, or once Zelda is safe, her cell is empty and the Sanctuary's priest is dying, or gone:
    /// she can no longer be brought to him.
    /// </summary>
    MasterSwordEndsEscape = Triforge.ZeldaGame.GameFaults.MasterSwordEndsEscape,
    /// <summary>
    /// Link's uncle gone, Zelda's call follows Link (and says again where she is) as someone walking with him would.
    /// </summary>
    UncleLeavesZeldasCall = Triforge.ZeldaGame.GameFaults.UncleLeavesZeldasCall,
    /// <summary>Kiki, paid while the big bomb waits on the ground, follows Link as a bomb set down.</summary>
    KikiKeepsBomb = Triforge.ZeldaGame.GameFaults.KikiKeepsBomb,
    /// <summary>The view keeps moving with Link as a wallmaster lifts him.</summary>
    WallmasterMovesCamera = Triforge.ZeldaGame.GameFaults.WallmasterMovesCamera,
    /// <summary>
    /// Link's gloves lose their colour when his other colours are put back (after an electric shock, a bunny's spell, a
    /// map...).
    /// </summary>
    GlovesLoseColor = Triforge.ZeldaGame.GameFaults.GlovesLoseColor,
    /// <summary>A map opened as a bunny leaves him the colours of Link.</summary>
    MapsTakeBunnyColors = Triforge.ZeldaGame.GameFaults.MapsTakeBunnyColors,
    /// <summary>
    /// The light and the music of the Master Sword's pedestal come with that sword wherever it is given, and with
    /// nothing else taken there.
    /// </summary>
    CeremonyFollowsSword = Triforge.ZeldaGame.GameFaults.CeremonyFollowsSword,
    /// <summary>Link starts again with three hearts, even when he may only have one or two.</summary>
    ThreeHeartsAtLeast = Triforge.ZeldaGame.GameFaults.ThreeHeartsAtLeast,
    /// <summary>
    /// The maze race loses sight of a Link who left it once he gives the witch her mushroom, or the smiths their sword.
    /// </summary>
    RaceSharesItsFlag = Triforge.ZeldaGame.GameFaults.RaceSharesItsFlag,
    /// <summary>As a bunny Link reads no sign.</summary>
    BunnyCannotRead = Triforge.ZeldaGame.GameFaults.BunnyCannotRead,
    /// <summary>Whoever follows Link stays with him after the fight in the castle's tower.</summary>
    AgahnimLeavesFollower = Triforge.ZeldaGame.GameFaults.AgahnimLeavesFollower,
    /// <summary>
    /// The maiden of Blind's hideout and the old man of the mountain are not there when someone follows Link.
    /// </summary>
    FollowerHidesOthers = Triforge.ZeldaGame.GameFaults.FollowerHidesOthers,
    /// <summary>
    /// The rooms that open once their enemies are beaten also wait for some that nothing beats: rollers, cannons, anti-
    /// fairies, fire bars, chain chomps.
    /// </summary>
    TrapsHoldRooms = Triforge.ZeldaGame.GameFaults.TrapsHoldRooms,
    /// <summary>A fire bar burns Link on the floor above or under it.</summary>
    FirebarsReachBothFloors = Triforge.ZeldaGame.GameFaults.FirebarsReachBothFloors,
    /// <summary>
    /// The bats of the caves a shuffle may put in the Dark World (Death Mountain's, the castle's tower) take its
    /// world's strength.
    /// </summary>
    DarkBatsInTowers = Triforge.ZeldaGame.GameFaults.DarkBatsInTowers,
    /// <summary>The low health alarm rings all along when Link may only have one heart.</summary>
    OneHeartBeeps = Triforge.ZeldaGame.GameFaults.OneHeartBeeps,
    /// <summary>The fairies of the wishing ponds take their time to come and to leave.</summary>
    SlowPondFairies = Triforge.ZeldaGame.GameFaults.SlowPondFairies,
    /// <summary>The words of the Master Sword come with a strange sound.</summary>
    MasterSwordTelepathy = Triforge.ZeldaGame.GameFaults.MasterSwordTelepathy,
    /// <summary>Put back on the shore of another area than the one shown, Link may walk in it.</summary>
    DrownedElsewhere = Triforge.ZeldaGame.GameFaults.DrownedElsewhere,
    /// <summary>
    /// The doors of a room that open or shut break off what the dungeon was doing: a hole Link falls in, a passage to
    /// another room.
    /// </summary>
    DoorsBreakIn = Triforge.ZeldaGame.GameFaults.DoorsBreakIn,
    /// <summary>A pit's fall goes on once it has killed Link.</summary>
    PitAfterDeath = Triforge.ZeldaGame.GameFaults.PitAfterDeath,
    /// <summary>
    /// A jump off a ledge broken off by a way out, or by "Save and quit", is still there in the next dungeon: Link
    /// walks over its walls.
    /// </summary>
    LedgeJumpKept = Triforge.ZeldaGame.GameFaults.LedgeJumpKept,
    /// <summary>Started from Zelda's cell, the mirror takes Link out by the Sanctuary, not by the castle's door.</summary>
    CellMirrorsToSanctuary = Triforge.ZeldaGame.GameFaults.CellMirrorsToSanctuary,
    /// <summary>The golden sword hurts Mothula twice as much as the tempered one; put right, as much.</summary>
    MothulaFearsGoldenSword = Triforge.ZeldaGame.GameFaults.MothulaFearsGoldenSword,
    /// <summary>
    /// Zelda, the old man and the maiden stop Link with their words in the rooms they go through with him.
    /// </summary>
    FollowersTalkIndoors = Triforge.ZeldaGame.GameFaults.FollowersTalkIndoors,
}

// Game.Rules.World: the game's faults put right (its summary is with the class's main part).
public sealed partial class WorldRules
{
    /// <summary>
    /// The faults of the game put right while the mod runs: <c>Game.Rules.World.Corrected |=
    /// GameFaults.KikiKeepsBomb</c>.
    /// </summary>
    public GameFaults Corrected
    {
        get => (GameFaults)ModHost.World.Corrected;
        set => ModHost.World.Corrected = (long)value;
    }

    /// <summary>
    /// The bird comes for Link once Agahnim is beaten in Ganon's Tower: asked in his room, the game's answer given (as
    /// long as the pyramid's hole is not dug: a hole dug beforehand leaves Link there).
    /// </summary>
    public Func<bool, bool> BirdAfterAgahnim
    {
        get => ModHost.World.BirdAfterAgahnim;
        set => ModHost.World.BirdAfterAgahnim = value;
    }

    /// <summary>
    /// The screen never flashes: no lightning (the rain, the Dark World's mountain, the Ether medallion, Vitreous...),
    /// no blinking colors of a Link shocked nor of Agahnim's second room, Ganon's Tower opened without its glow. What is
    /// only seen in a flash (the invisible floors) still shows.
    /// </summary>
    public bool NoFlashes
    {
        get => ModHost.World.FlashesOff;
        set => ModHost.World.FlashesOff = value;
    }
}
