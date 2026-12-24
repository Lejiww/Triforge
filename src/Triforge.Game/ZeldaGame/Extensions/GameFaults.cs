namespace Triforge.ZeldaGame;

/// <summary>
/// The original game's faults and oddities a mod may put right (<see cref="IWorldRules.Corrected"/>), one bit each: all
/// there while none does. Named after what the game does.
/// </summary>
public static class GameFaults
{
    public const long
        BigBombNeedsSmiths = 1L << 0, MasterSwordEndsEscape = 1L << 1, UncleLeavesZeldasCall = 1L << 2, KikiKeepsBomb = 1L << 3,
        WallmasterMovesCamera = 1L << 4, GlovesLoseColor = 1L << 5, MapsTakeBunnyColors = 1L << 6, CeremonyFollowsSword = 1L << 7,
        ThreeHeartsAtLeast = 1L << 8, RaceSharesItsFlag = 1L << 9, BunnyCannotRead = 1L << 10, AgahnimLeavesFollower = 1L << 11,
        FollowerHidesOthers = 1L << 12, TrapsHoldRooms = 1L << 13, FirebarsReachBothFloors = 1L << 14, DarkBatsInTowers = 1L << 15,
        OneHeartBeeps = 1L << 16, SlowPondFairies = 1L << 17, MasterSwordTelepathy = 1L << 18, DrownedElsewhere = 1L << 19,
        DoorsBreakIn = 1L << 20, PitAfterDeath = 1L << 21, LedgeJumpKept = 1L << 22, CellMirrorsToSanctuary = 1L << 23,
        MothulaFearsGoldenSword = 1L << 24, FollowersTalkIndoors = 1L << 25;

    /// <summary>A mod puts this fault right.</summary>
    internal static bool Corrected(long fault) => (GameHost.World.Corrected & fault) != 0;
}
