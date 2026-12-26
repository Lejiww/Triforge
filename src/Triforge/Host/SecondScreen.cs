using System;
using System.Collections.Concurrent;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Triforge.Host;

/// <summary>
/// The other screen of a device that has two, as the system's side gives it (the Android app's SecondDisplay): its size,
/// where a picture of it is shown, and where it is touched. The panel is drawn for it (<see cref="SidePanel"/>).
/// </summary>
public static class SecondScreen
{
    private static readonly ConcurrentQueue<Vector2> s_taps = new();
    private static long s_size;   // (written by the system's thread, read by the game's: both numbers at once)

    /// <summary>Its size in pixels; (0, 0): there is none to draw on now.</summary>
    public static Point Size
    {
        get { long s = System.Threading.Volatile.Read(ref s_size); return new Point((int)(s >> 32), (int)s); }
        set => System.Threading.Volatile.Write(ref s_size, (long)value.X << 32 | (uint)value.Y);
    }

    /// <summary>Shows a picture of its size on it, called on the game's thread. False: it could not.</summary>
    public static Func<GraphicsDevice, SpriteBatch, Texture2D, bool> Show { get; set; }

    /// <summary>It was touched there: 0 to 1 across it and down it (any thread).</summary>
    public static void Touch(float x, float y) => s_taps.Enqueue(new Vector2(x, y));

    /// <summary>The next touch not dealt with yet, in its pixels.</summary>
    internal static bool TakeTouch(out Point at)
    {
        bool any = s_taps.TryDequeue(out var t);
        at = new Point((int)(t.X * Size.X), (int)(t.Y * Size.Y));
        return any;
    }
}
