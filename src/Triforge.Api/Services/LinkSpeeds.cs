using System;
using System.Linq;

namespace Triforge.Api;

/// <summary>
/// How fast Link moves (Game.Link.Speeds), in pixels a frame: walking, dashing with the boots, slowed (lifting, the sword
/// charged, in grass or shallow water) and dashing slowed. The diagonal follows each, as in the game. Each holds for
/// every game file; null is the version's own.
/// </summary>
public sealed class LinkSpeeds
{
    internal static readonly LinkSpeeds Instance = new();

    private LinkSpeeds() { }

    // each speed's place in the game's table (kSpeedMod: 1/16 pixel a frame, the diagonal after it)
    private const int kWalk = 0, kDash = 16, kSlow = 12, kDashSlow = 22;

    /// <summary>Walking on the ground, pixels a frame (the game's: 1.5).</summary>
    public float? Walking { get => Get(kWalk); set => Set(kWalk, value); }
    /// <summary>Dashing with the Pegasus boots, pixels a frame.</summary>
    public float? Dashing { get => Get(kDash); set => Set(kDash, value); }
    /// <summary>Slowed: lifting, the sword charged, in grass or shallow water, pixels a frame.</summary>
    public float? Slowed { get => Get(kSlow); set => Set(kSlow, value); }
    /// <summary>Dashing in grass or shallow water, pixels a frame.</summary>
    public float? DashingSlowed { get => Get(kDashSlow); set => Set(kDashSlow, value); }

    /// <summary>
    /// Swimming, in pixels a frame at the usual stroke (the game's: 15/16); the fast strokes (the button pressed) and the
    /// water's own pull on him follow in proportion. Up to 4.
    /// </summary>
    public float? Swimming
    {
        get => Triforge.ZeldaGame.Player.OwnSwimSpeed is > 0 and var s ? s * kSwim / 1000 : null;
        set => Triforge.ZeldaGame.Player.OwnSwimSpeed = value is float v ? Math.Clamp((int)Math.Round(v / kSwim * 1000), 1, 4267) : 0;
    }

    private const float kSwim = 240 / 256f;

    /// <summary>
    /// The whole table as the game reads it (kSpeedMod: 1/16 pixel a frame by the game's speed setting, each followed
    /// by its diagonal); -1 an entry's own; null: the version's. For the speeds the four properties don't name.
    /// </summary>
    public int[] Table
    {
        get => Triforge.ZeldaGame.Player.OwnSpeeds;
        set => Triforge.ZeldaGame.Player.OwnSpeeds = value?.ToArray();
    }

    /// <summary>The version's own table (kSpeedMod, 1/16 pixel a frame).</summary>
    public int[] Original => Triforge.ZeldaGame.Player.GameSpeeds.Select(b => (int)b).ToArray();

    /// <summary>Every speed back to the version's.</summary>
    public void Reset() { Table = null; Swimming = null; }

    private float? Get(int i) => Table is { } t && i < t.Length && t[i] >= 0 ? t[i] / 16f : null;

    private void Set(int i, float? pixels)
    {
        var game = Original;
        var t = Table ?? Enumerable.Repeat(-1, game.Length).ToArray();
        if (pixels is not float v) { t[i] = t[i + 1] = -1; }
        else
        {
            int s = Math.Clamp((int)Math.Round(v * 16), 1, 255);
            t[i] = s;
            t[i + 1] = Math.Clamp((int)Math.Round(s * (double)game[i + 1] / Math.Max(1, game[i])), 1, 255);
        }
        Table = t.All(x => x < 0) ? null : t;
    }
}
