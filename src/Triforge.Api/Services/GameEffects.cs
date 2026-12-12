namespace Triforge.Api;

/// <summary>
/// The game's own bombs, arrows and effects started for a mod (<see cref="Game.Effects"/>): a bomb set down as the bomb
/// item does (its fuse, blast, damage, the walls it opens), an arrow shot from the bow, the super bomb's blast, the ice
/// rod's shards and sparkles. Each takes a free ancilla slot and acts as the game's own; each gives its
/// <see cref="Ancilla"/> (null when no slot was free).
/// </summary>
public sealed partial class GameEffects
{
    /// <summary>The one GameEffects (<c>Game</c> gives it).</summary>
    internal static readonly GameEffects Instance = new();

    private GameEffects() { }

    /// <summary>The super bomb's blast: nine explosions around the place, with the bomb's sound.</summary>
    public Ancilla BigBlast(int x, int y) => AncillaTable.At(Triforge.ZeldaGame.Ancilla.ModEffect_BigBlast(x, y));
    /// <summary>The ice rod's shot breaking: ice shards spreading from the place (16 x 16 around it).</summary>
    public Ancilla IceShatter(int x, int y) => AncillaTable.At(Triforge.ZeldaGame.Ancilla.ModEffect_IceShatter(x, y));
    /// <summary>An ice rod sparkle drifting at a speed (the game's: 4 a step, in 1/16 pixels a frame).</summary>
    public Ancilla IceSparkle(int x, int y, int xVel, int yVel) => AncillaTable.At(Triforge.ZeldaGame.Ancilla.ModEffect_IceSparkle(x, y, xVel, yVel));
}
