namespace Triforge.Api;

/// <summary>
/// The game's rules a mod may turn around (<see cref="Game.Rules"/>): the two worlds', a game without a sword, the boss
/// fights, the enemies' numbers. Everything is the game's own until a mod changes it.
/// </summary>
public sealed class GameRules
{
    /// <summary>The one GameRules (<c>Game</c> gives it).</summary>
    internal static readonly GameRules Instance = new();

    /// <summary>Rules of the two worlds a mod may turn around.</summary>
    public WorldRules World => WorldRules.Instance;

    /// <summary>A game played without a sword.</summary>
    public NoSwordRules NoSword => NoSwordRules.Instance;

    /// <summary>The game's boss fights as a mod moves the bosses.</summary>
    public BossRules Bosses => BossRules.Instance;

    /// <summary>The enemies' numbers as the game's tables (every sprite type's health and touch damage, the damage groups); one type's: its own Health and TouchDamage.</summary>
    public EnemyRules Enemies => EnemyRules.Instance;

    private GameRules() { }
}
