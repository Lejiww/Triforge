using System;
using System.Diagnostics;
using System.Threading;
using Triforge.Diagnostics;

namespace Triforge.Host;

/// <summary>
/// The pace of the game and of the pictures, apart: the game runs 60 frames a second (times the speed), whatever the
/// number of pictures drawn; the FPS limit only paces drawing.
/// <para>
/// When the pictures come at the screen's own rate (<see cref="FollowScreen"/>: each one waits for its refresh), the
/// screen gives the beat: the time between two pictures is taken as whole refreshes, not as the moment the program
/// happened to wake up, and on a screen of 60 pictures a second each picture is one game frame. A limit above what the
/// screen shows would let it skip pictures unevenly: the scrolling would go in long and short steps.
/// </para>
/// </summary>
public sealed class FrameClock
{
    public const double GameHz = 60.0;

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private double _lastTick, _lastDraw;
    private double _period;      // a refresh of the screen, seconds, as measured (0: the pictures do not follow it)
    private double _over;        // a screen of 60: what is left of the time once its whole frames are run, frames
    private int _tooSoon, _late, _seen;
    private bool _told;
    private double _retryAt, _retryIn = FirstRetry;
    private const double FirstRetry = 15;   // seconds

    /// <summary>Game frames due (whole ones to run now, the fraction: how far the clock is toward the next one).</summary>
    public double GameFrames;

    /// <summary>A test's pace (TF_SMOOTHSHOT): so many game frames a picture, whatever the time that went by (0: the clock's).</summary>
    public double FixedStep;

    /// <summary>The speed of the last frames run (1, or the turbo's).</summary>
    public int Speed { get; set; } = 1;

    /// <summary>The time the game is given for a second of the clock's, 1 or less: slow motion.</summary>
    public double Rate { get; set; } = 1;

    public double Now => _clock.Elapsed.TotalSeconds;

    /// <summary>The pictures wait for the screen's refresh, each of them.</summary>
    public bool InStep => _period > 0;

    /// <summary>A screen of 60 pictures a second in step with the game: each picture is a game frame.</summary>
    public bool FrameByFrame => InStep && IsGameRate(1 / _period);

    private static bool IsGameRate(double hz) => Math.Abs(hz - GameHz) <= 1.3;   // (59: how a system names 59.94)

    /// <summary>The screen was followed and gave no good beat here (the pictures did not wait for it, or came at half its
    /// rate: a slow PC, a window it does not show): by the clock for a while, before trying again.</summary>
    public bool GaveUp => Now < _retryAt;

    /// <summary>The pictures follow a screen of <paramref name="hz"/> refreshes a second (0: they do not).</summary>
    public void FollowScreen(double hz, double now)
    {
        if (hz <= 0 || now < _retryAt)
        {
            _period = 0;
            return;
        }
        if (_period > 0 && Math.Abs(_period * hz - 1) < 0.05)
            return;   // (the same one: its period as measured)
        _period = 1 / hz;
        _over = 0;
        _tooSoon = _late = _seen = 0;
    }

    private void GiveUp(double now, string why)
    {
        GameLog.Log($"[PACE] {1 / _period:F2} refreshes a second not followed ({why}): by the clock for {_retryIn:F0} s");
        _period = 0;
        _retryAt = now + _retryIn;
        _retryIn = Math.Min(_retryIn * 2, 3600);
    }

    /// <summary>What was slow to draw is gone (the world map closed): the screen followed again at once, not after the
    /// while it was given up for.</summary>
    public void TryAgain()
    {
        _retryAt = 0;
        _retryIn = FirstRetry;
    }

    /// <summary>The game was paused (a screen, the pause key): no catch-up afterwards.</summary>
    public void Hold()
    {
        _lastTick = Now;
        _over = 0;
    }

    /// <summary>Adds the game frames due since the last call at this speed (one a picture while recording).</summary>
    public void Advance(double now, int speed, bool recording)
    {
        double dt = Math.Min(now - _lastTick, 0.25);
        _lastTick = now;
        Speed = speed;
        if (recording)
        {
            GameFrames = 1;
            return;
        }
        if (FixedStep > 0)
        {
            GameFrames += FixedStep * speed;
            return;
        }
        if (InStep)
            dt = Refreshes(dt, now);
        dt *= Rate;
        if (!FrameByFrame)
        {
            GameFrames += dt * GameHz * speed;
            return;
        }
        // whole frames, and what is left brought back to none: a picture a little early or late is still its frame's
        _over += dt * GameHz;
        double whole = Math.Floor(_over + 0.5);
        _over -= whole;
        if (whole == 1)
            _over *= 0.9;
        GameFrames = whole * speed;
    }

    // The time since the last picture as whole refreshes of the screen, when it is about that.
    private double Refreshes(double dt, double now)
    {
        double n = Math.Round(dt / _period);
        _tooSoon = n < 1 ? _tooSoon + 1 : 0;
        if (n > 1) _late++;
        if (_tooSoon > 30)
        {
            GiveUp(now, "the pictures do not wait for it");
            return dt;
        }
        if (++_seen == 60)
        {
            if (_late > 40)
            {
                GiveUp(now, $"{_late} of 60 pictures late");
                return dt;
            }
            if (_late == 0)
                _retryIn = FirstRetry;   // (a good second: what was too slow is over)
            if (_late == 0 && !_told)
            {
                _told = true;
                GameLog.Log($"[PACE] the pictures follow the screen, {1 / _period:F2} a second");
            }
            _seen = _late = 0;
        }
        if (n < 1 || Math.Abs(dt / _period - n) > 0.3)
            return dt;
        if (n == 1)
            _period += (dt - _period) * 0.01;
        return n * _period;
    }

    /// <summary>
    /// Whether a picture is due under the FPS limit <paramref name="cap"/> (0: none). When not, waits a little if
    /// nothing else is due before the next game frame or picture.
    /// </summary>
    public bool PictureDue(double now, int cap, bool always)
    {
        // A little early is fine: with vsync the picture waits for the screen anyway, and a strict test would
        // make it miss a refresh now and then.
        bool due = cap <= 0 || always || InStep || now - _lastDraw >= 1.0 / cap - Math.Min(0.002, 0.2 / cap);
        if (due)
        {
            _lastDraw = cap > 0 && !InStep && now - _lastDraw < 2.0 / cap ? _lastDraw + 1.0 / cap : now;
            return true;
        }
        // Nothing else to do until the next game frame or picture: give the CPU back.
        double wait = Math.Min((1 - GameFrames) / (GameHz * Speed), _lastDraw + 1.0 / cap - now);
        if (wait > 0.002)
            Thread.Sleep(1);
        return false;
    }
}
