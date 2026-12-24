using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding): the camera led by a mod (cutscenes). The game's camera follows Link: each frame
/// Overworld_OperateCameraScroll / Dungeon_HandleCamera scroll the view when his position, moved by his velocity, is
/// past the scroll thresholds (outdoors that also streams the map's tiles in). While <see cref="Active"/>, those two
/// run on a point of their own instead of Link: it starts where Link is and moves toward the target a few pixels a
/// frame, so the view travels with the game's own scrolling, bounds and tile streaming; Link's own values are put
/// back right after. Inactive without mods: the original game is untouched.
/// </summary>
public static class ExtCamera
{
    public static bool Active;
    /// <summary>The point the camera follows now, and where it goes (Link's coordinates: top left of his body).</summary>
    public static int X, Y, TargetX, TargetY;
    /// <summary>Pixels a frame.</summary>
    public static int Speed = 2;
    /// <summary>Going back to Link: the game's camera again once the point is on him.</summary>
    public static bool Returning;
    private static bool s_running;

    /// <summary>Starts leading the camera from where Link is.</summary>
    public static void Start()
    {
        if (!Active)
        {
            X = link_x_coord;
            Y = link_y_coord;
        }
        Active = true;
        Returning = false;
    }

    /// <summary>Link is out of the view the camera shows (not drawn: his sprites' 8-bit OAM y would wrap onto it).</summary>
    public static bool LinkOffView
    {
        get
        {
            int x = link_x_coord - BG2HOFS_copy2, y = link_y_coord - BG2VOFS_copy2;
            return x < -32 - Snes.Ppu.kPpuExtraLeftRight || x > 256 + Snes.Ppu.kPpuExtraLeftRight || y < -20 || y > 232;   // (his body is 24 high)
        }
    }

    /// <summary>The point is at its target (or back on Link).</summary>
    public static bool Arrived => !Active || X == TargetX && Y == TargetY;

    /// <summary>
    /// Called at the top of the game's camera functions: true when it ran <paramref name="cameraFunction"/> on the
    /// camera's point (the caller returns), false to run the game's own way. In rooms the camera's bounds are the
    /// room part (quadrant) the point is in, as the game's are the one Link is in (its pages of 256 pixels).
    /// </summary>
    public static bool Run(Action cameraFunction, bool room = false)
    {
        if (!Active || s_running)
            return false;
        if (Returning)
        {
            TargetX = link_x_coord;
            TargetY = link_y_coord;
        }
        int dx = Math.Clamp(TargetX - X, -Speed, Speed), dy = Math.Clamp(TargetY - Y, -Speed, Speed);
        X += dx;
        Y += dy;
        ushort lx = link_x_coord, ly = link_y_coord;
        byte vx = link_x_vel, vy = link_y_vel;
        link_x_coord = (ushort)X;
        link_y_coord = (ushort)Y;
        link_x_vel = (byte)dx;
        link_y_vel = (byte)dy;
        RoomBounds bx = room_bounds_x, by = room_bounds_y;
        if (room)
        {
            int px = (X >> 8) - (lx >> 8), py = (Y >> 8) - (ly >> 8);
            room_bounds_x = new RoomBounds { a0 = (ushort)(bx.a0 + px * 0x100), b0 = bx.b0, a1 = (ushort)(bx.a1 + px * 0x100), b1 = bx.b1 };
            room_bounds_y = new RoomBounds { a0 = (ushort)(by.a0 + py * 0x100), b0 = by.b0, a1 = (ushort)(by.a1 + py * 0x100), b1 = by.b1 };
        }
        s_running = true;
        try { cameraFunction(); }
        finally
        {
            s_running = false;
            if (room)
            {
                room_bounds_x = bx;
                room_bounds_y = by;
            }
            link_x_coord = lx;
            link_y_coord = ly;
            link_x_vel = vx;
            link_y_vel = vy;
        }
        if (Returning && X == link_x_coord && Y == link_y_coord)
            Active = Returning = false;
        return true;
    }
}
