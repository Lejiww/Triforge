using System;
using System.Collections.Concurrent;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Presentation.Input;

namespace Triforge.Host;

/// <summary>
/// The other screen of a device that has two, as the system's side gives it (the Android app's SecondDisplay): its size,
/// where a picture of it is shown, and where it is touched. The panel is drawn for it (<see cref="SidePanel"/>).
/// </summary>
public static class SecondScreen
{
    private static readonly ConcurrentQueue<(TouchStep Step, Vector2 At)> s_touches = new();
    private static TouchPad.FingerState s_finger;   // (the game's thread only)
    private static long s_size;   // (written by the system's thread, read by the game's: both numbers at once)

    /// <summary>Its size in pixels; (0, 0): there is none to draw on now.</summary>
    public static Point Size
    {
        get { long s = System.Threading.Volatile.Read(ref s_size); return new Point((int)(s >> 32), (int)s); }
        set => System.Threading.Volatile.Write(ref s_size, (long)value.X << 32 | (uint)value.Y);
    }

    /// <summary>Shows a picture of its size on it, called on the game's thread. False: it could not.</summary>
    public static Func<GraphicsDevice, SpriteBatch, Texture2D, bool> Show { get; set; }

    /// <summary>Its pixels per point (<see cref="TouchPad.Density"/>).</summary>
    public static float Density { get; set; } = 1;

    /// <summary>A finger came down there, moved or was lifted: 0 to 1 across it and down it (any thread).</summary>
    public static void Touch(TouchStep step, float x, float y) => s_touches.Enqueue((step, new Vector2(x, y)));

    /// <summary>What its finger did next, not dealt with yet, in its pixels.</summary>
    internal static bool TakeTouch(out TouchPad.FingerState finger)
    {
        finger = s_finger with { Pressed = false, Released = false };
        if (!s_touches.TryDequeue(out var t))
            return false;
        var at = t.At * Size.ToVector2();
        finger = t.Step switch
        {
            TouchStep.Down => new(true, true, false, at, at, false),
            TouchStep.Move => finger with { At = at, Moved = finger.Moved || Vector2.Distance(at, finger.Start) > 10 * Density },
            _ => finger with { At = at, Down = false, Released = finger.Down },
        };
        s_finger = finger;
        return true;
    }
}

/// <summary>What a finger did on the second screen.</summary>
public enum TouchStep { Down, Move, Up }
