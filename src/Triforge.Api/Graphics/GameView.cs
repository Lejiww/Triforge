using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// The picture's shape as it changes the game: the wide view's extra columns each side, the taller screen, the wide
/// camera. The port keeps the enemies in the picture's extra space awake, so two games of other shapes do not play
/// the same frames: a game played together imposes the host's on everyone.
/// </summary>
/// <param name="Sides">The wide view's extra columns on each side (0: 4:3; up to 96).</param>
/// <param name="Taller">The taller screen (240 lines instead of 224).</param>
/// <param name="WideCamera">The wide camera (it looks ahead of Link).</param>
public readonly record struct ViewShape(int Sides, bool Taller, bool WideCamera);

/// <summary>The picture's shape (<c>Game.Graphics.View</c>): the one played now, imposing one, giving it back.</summary>
public sealed class GameView
{
    /// <summary>The one GameView (<c>Game.Graphics</c> gives it).</summary>
    internal static readonly GameView Instance = new();

    private GameView() { }

    /// <summary>The shape the game plays with now.</summary>
    public ViewShape Current => new(ZeldaRtl.Env.ppu?.extraLeftRight ?? 0, (ZeldaRtl.Env.ppu?.extraBottomMax ?? 0) != 0,
                                    Config.Instance.WideCamera);

    /// <summary>A shape is imposed (<see cref="Impose"/>).</summary>
    public bool IsImposed { get; private set; }

    /// <summary>
    /// Plays with this shape whatever the player's settings and window say, until <see cref="Release"/> (the window
    /// shows it with black bars where its shape differs). From outside a game frame (a mod's screen, an event).
    /// </summary>
    public void Impose(ViewShape shape)
    {
        IsImposed = true;
        GameHost.Services.ImposeViewShape((shape.Sides, shape.Taller, shape.WideCamera));
    }

    /// <summary>The player's own shape again.</summary>
    public void Release()
    {
        if (!IsImposed)
            return;
        IsImposed = false;
        GameHost.Services.ImposeViewShape(null);
    }
}
