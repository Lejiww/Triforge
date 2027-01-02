namespace Triforge.Api;

/// <summary>
/// With several players in one file, one of them is about to stand among the others: <see cref="EventHub.PlayerEvents.GettingUp"/>.
/// </summary>
public sealed class GettingUpArgs
{
    internal GettingUpArgs(LinkPlayer player, bool isNew, int health) => (Player, IsNew, Health, FellBelow) = (player, isNew, health, player.FellBelow);

    /// <summary>The one it is about: <c>Game.Link</c> is them meanwhile.</summary>
    public LinkPlayer Player { get; }

    /// <summary>They have just come into the game; false: they lost their last heart, five seconds ago or less (or <see cref="FellBelow"/>).</summary>
    public bool IsNew { get; }

    /// <summary>They come back from a fall a mod kept to themselves (<see cref="FallingBelowArgs.StaysHere"/>), and not from their last heart.</summary>
    public bool FellBelow { get; }

    /// <summary>The health they stand with, in eighths of a heart: three hearts for one who lost their last (<see cref="FallingBelowArgs.Health"/> after a fall), those of the first player (three at least) for one who comes in.</summary>
    public int Health { get; set; }

    /// <summary>True: they do not stand, they watch the others from now on (<see cref="LinkPlayer.IsSpectator"/>).</summary>
    public bool StaysOut { get; set; }
}
