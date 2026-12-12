using System;
using Microsoft.Xna.Framework;

namespace Triforge.Host.Rendering;

/// <summary>
/// The Real world map's little events, now and then while it shows, for the eye only (nothing in the game changes): in
/// the Light World a flock of birds crossing the whole view (from beyond one edge to beyond another, on a path that
/// bends a little) and a ship sailing far out at sea; in the Dark World, instead, the sea serpent rising out of its
/// green waters; in both a fish leaping. Each is a start point in the mode 7 plane's pixels (the world is its pixels
/// 128-383), what it looks like and the time it began; Content/Shaders/WorldMap.fx draws them (the ships and the serpent
/// from Content/Map/props.png, tools/map_art.py).
/// </summary>
public static class WorldMapEvents
{
    private static readonly Random s_rng = new();
    private static double s_now;
    private static bool s_tested;

    /// <summary>The map's clock, in seconds of game time.</summary>
    public static float Now => (float)s_now;

    /// <summary>A flock: start x, y, heading (radians), start time.</summary>
    public static Vector4 Birds = new(0, 0, 0, -1000);
    /// <summary>The flock's look: how many birds (3-11), their order (0 a V, 1 a line, 2 a loose band), a seed (each
    /// bird's place, wingbeat, the kind of bird), their size.</summary>
    public static Vector4 BirdsLook = new(7, 0, 0, 1);
    /// <summary>The flock's flight: speed (the plane's pixels a second), how long it lasts, how much its path bends
    /// (radians a second), how often the birds glide (0 .. 1).</summary>
    public static Vector4 BirdsMove = new(25, 10, 0, 0);
    /// <summary>A ship: x, y, its way (1 east, -1 west), start time.</summary>
    public static Vector4 Boat = new(0, 0, 1, -1000);
    /// <summary>The ship's look: its kind (0 a sailboat, 1 a fishing boat, 2 a merchant ship), speed, how long it
    /// sails in view, size.</summary>
    public static Vector4 BoatLook = new(0, 4, 60, 1);
    /// <summary>A fish leaping: x, y, -, start time.</summary>
    public static Vector4 Fish = new(0, 0, 0, -1000);
    /// <summary>The Dark World's sea serpent: x, y (on the waterline), the way it faces, start time.</summary>
    public static Vector4 Monster = new(0, 0, 1, -1000);
    /// <summary>The serpent's look: how long it stays risen (seconds), its size.</summary>
    public static Vector4 MonsterLook = new(3, 1, 0, 0);

    private const float FishTime = 1.6f;

    /// <summary>Each picture while the Real world map shows (<paramref name="now"/>: game seconds): around the plane's
    /// point in the middle of the view, <paramref name="halfW"/> and <paramref name="halfH"/> the plane's pixels from it
    /// to the view's sides and to its top and bottom.</summary>
    public static void Update(double now, float eyeX, float eyeY, float halfW, float halfH, bool darkWorld)
    {
        float radius = halfW;
        double dt = Math.Clamp(now - s_now, 0, 0.5);
        s_now = now;
        if (dt <= 0)
            return;
        // each world its own: none of the other's left under way (a ship seen in the Dark World's sea...)
        if (darkWorld)
            Birds.W = Boat.W = -1000;
        else
            Monster.W = -1000;
        // Test switch: every event at once in the view.
        if (!s_tested && Triforge.LaunchArgs.Get("TF_MAPEVENTS") == "1")
        {
            s_tested = true;
            if (darkWorld)
                StartMonster(eyeX, eyeY, true);
            else
            {
                StartBirds(eyeX, eyeY, halfW, halfH);
                StartShip(eyeX, eyeY, radius, true);
            }
            Fish = new Vector4(eyeX + 10, eyeY + 10, 0, Now);
        }
        if (!darkWorld)
        {
            if (now - Birds.W > BirdsMove.Y && Chance(dt, 1 / 14.0))
                StartBirds(eyeX, eyeY, halfW, halfH);
            if (now - Boat.W > BoatLook.Z && Chance(dt, 1 / 25.0))
                StartShip(eyeX, eyeY, radius, false);
        }
        else if (now - Monster.W > MonsterLook.X + 4 && Chance(dt, 1 / 20.0))
            StartMonster(eyeX, eyeY, false);
        if (now - Fish.W > FishTime + 2 && Chance(dt, 1 / 5.0))
            Fish = new Vector4(eyeX + (float)(s_rng.NextDouble() - 0.5) * radius, eyeY + (float)(s_rng.NextDouble() - 0.5) * radius * 0.6f, 0, Now);
    }

    // A flock coming in just past one edge of the view, crossing it, gone just past another.
    private static void StartBirds(float eyeX, float eyeY, float halfW, float halfH)
    {
        float a = (float)(s_rng.NextDouble() * Math.PI * 2);
        float speed = 16 + (float)s_rng.NextDouble() * 26;
        float size = 0.6f + (float)s_rng.NextDouble() * 0.9f;
        float c = MathF.Abs(MathF.Cos(a)), sn = MathF.Abs(MathF.Sin(a));
        float edge = MathF.Min(c > 1e-3f ? halfW / c : float.MaxValue, sn > 1e-3f ? halfH / sn : float.MaxValue);
        float far = edge + 30 * size;   // the whole flock just out of sight
        float side = (float)(s_rng.NextDouble() - 0.5) * 0.6f;   // not always through the very middle
        float turn = (float)(s_rng.NextDouble() - 0.5) * 0.10f;
        Birds = new Vector4(eyeX - MathF.Cos(a) * far - MathF.Sin(a) * side * halfH, eyeY - MathF.Sin(a) * far + MathF.Cos(a) * side * halfH, a, Now);
        BirdsLook = new Vector4(3 + s_rng.Next(9), s_rng.Next(3), s_rng.Next(1000), size);
        BirdsMove = new Vector4(speed, 2 * far / speed * 1.1f, turn, (float)s_rng.NextDouble());
    }

    // A ship sailing along the world's top or bottom shore, out at sea, across the view (the test's: already in it).
    private static void StartShip(float eyeX, float eyeY, float radius, bool test)
    {
        bool top = !test && s_rng.Next(2) == 0;
        float off = test ? 16 : 18 + (float)s_rng.NextDouble() * 26;
        float y = top ? 128 - off : 384 + off;
        float way = s_rng.Next(2) == 0 ? 1 : -1;
        float speed = 2.5f + (float)s_rng.NextDouble() * 4;
        float far = test ? radius * 0.3f : radius + 16;
        Boat = new Vector4(eyeX - way * far, y, way, Now);
        BoatLook = new Vector4(s_rng.Next(3), speed, 2 * (radius + 16) / speed, 0.8f + (float)s_rng.NextDouble() * 0.6f);
    }

    // The serpent rising out of the sea past the world's top or bottom shore, near the view's middle.
    private static void StartMonster(float eyeX, float eyeY, bool test)
    {
        bool top = !test && s_rng.Next(2) == 0;
        float off = 12 + (float)s_rng.NextDouble() * 22;
        Monster = new Vector4(eyeX + (float)(s_rng.NextDouble() - 0.5) * 80, top ? 128 - off : 384 + off, s_rng.Next(2) == 0 ? 1 : -1, Now);
        MonsterLook = new Vector4(2 + (float)s_rng.NextDouble() * 3, 0.9f + (float)s_rng.NextDouble() * 0.6f, 0, 0);
    }

    private static bool Chance(double dt, double perSecond) => s_rng.NextDouble() < dt * perSecond;
}
