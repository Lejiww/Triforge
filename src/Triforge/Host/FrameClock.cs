using System;
using System.Diagnostics;
using System.Threading;

namespace Triforge.Host;

/// <summary>
/// The pace of the game and of the pictures, apart: the game runs 60 frames a second (times the speed), whatever the
/// number of pictures drawn; the FPS limit only paces drawing.
/// </summary>
public sealed class FrameClock
{
    public const double GameHz = 60.0;

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _lastTick, _lastDraw;

    /// <summary>Game frames due (whole ones to run now, the fraction: how far the clock is toward the next one).</summary>
    public double GameFrames;

    /// <summary>The speed of the last frames run (1, or the turbo's).</summary>
    public int Speed { get; set; } = 1;

    public double Now => _clock.Elapsed.TotalSeconds;

    /// <summary>The game was paused (a screen, the pause key): no catch-up afterwards.</summary>
    public void Hold()
    {
        _lastTick = Now;
    }

    /// <summary>Adds the game frames due since the last call at this speed (one a picture while recording).</summary>
    public void Advance(double now, int speed, bool recording)
    {
        double dt = Math.Min(now - _lastTick, 0.25);
        _lastTick = now;
        Speed = speed;
        GameFrames = recording ? 1 : GameFrames + dt * GameHz * speed;
    }

    /// <summary>
    /// Whether a picture is due under the FPS limit <paramref name="cap"/> (0: none). When not, waits a little if
    /// nothing else is due before the next game frame or picture.
    /// </summary>
    public bool PictureDue(double now, int cap, bool always)
    {
        // A little early is fine: with vsync the picture waits for the screen anyway, and a strict test would
        // make it miss a refresh now and then.
        bool due = cap <= 0 || always || now - _lastDraw >= 1.0 / cap - Math.Min(0.002, 0.2 / cap);
        if (due)
        {
            _lastDraw = cap > 0 && now - _lastDraw < 2.0 / cap ? _lastDraw + 1.0 / cap : now;
            return true;
        }
        // Nothing else to do until the next game frame or picture: give the CPU back.
        double wait = Math.Min((1 - GameFrames) / (GameHz * Speed), _lastDraw + 1.0 / cap - now);
        if (wait > 0.002)
            Thread.Sleep(1);
        return false;
    }
}
