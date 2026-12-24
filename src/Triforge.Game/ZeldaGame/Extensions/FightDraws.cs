namespace Triforge.ZeldaGame;

/// <summary>
/// The draws of the bosses' fights a mod may answer (<see cref="IWorldRules.Draw"/>): the game's own random number for
/// each while none does.
/// </summary>
public static class FightDraws
{
    public const int Lanmolas = 0, Moldorm = 1, CastleAgahnim = 2, Helmasaur = 3, Arrghus = 4, Mothula = 5, Kholdstare = 6, Vitreous = 7,
        Trinexx = 8, TowerAgahnim = 11, Ganon = 13, GanonWarps = 14, EnemyDrops = 15;

    /// <summary>A number between 0 and 255 for this fight.</summary>
    internal static int Draw(int who) => GameHost.World.Draw(who) is >= 0 and var told ? told & 0xff : Misc.GetRandomNumber();
}
