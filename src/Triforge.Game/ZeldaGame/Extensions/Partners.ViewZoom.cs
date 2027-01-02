using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding, Api.LinkPlayer.ViewZoom): how far a player's own picture stands back, on a split screen or where the screen is theirs alone.
/// The mod's camera for all (<see cref="ExtZoom"/>) is on top of it; in a picture for everybody it counts for nothing. The PPU draws every view that
/// stands back as large as the farthest one needs (<see cref="ExtZoom"/>), each shows its own part of that (Hd.Lens); one that does not is of its own size (Ppu.ShowOwn). Kept with the saved states, as ExtZoom is:
/// what shows is awake.
/// </summary>
public static partial class Partners
{
    private static readonly double[] s_zoomTo = Ones(), s_zoomNow = Ones(), s_zoomWas = Ones();   // what is asked; this frame's and the last one's
    private static double[] Ones()
    {
        var all = new double[Most];
        Array.Fill(all, 1);
        return all;
    }

    /// <summary>How far that player's own picture is to stand back (1: as near as ever; 0.5, the farthest: twice as far).</summary>
    public static double ViewZoom(int player) => s_zoomTo[player];
    public static void ViewZoom(int player, double zoom) => s_zoomTo[player] = Math.Clamp(zoom, ExtZoom.Farthest, 1);

    private static void ForgetViewZooms()
    {
        foreach (var zooms in new[] { s_zoomTo, s_zoomNow, s_zoomWas })
            Array.Fill(zooms, 1);
    }

    /// <summary>Whose own picture the one being drawn is: a view's, or the whole window's where one person plays; -1: everybody's.</summary>
    public static int ViewOf => Together || SharesPicture ? -1 : Viewing >= 0 ? Viewing : Persons == 1 && !Split ? FirstPerson : -1;

    private static double With(double zoom, double own) => zoom <= 1 ? Math.Min(zoom, own) : zoom * own;
    private static double NowOf(int player) => With(ExtZoom.Zoom, s_zoomNow[player]);
    private static double BeforeOf(int player) => With(ExtZoom.Before, s_zoomWas[player]);

    /// <summary>How near the picture being drawn is, the last frame and this one; whether it is by its player's own zoom that it stands back.</summary>
    public static (double Before, double Now, bool IsOwn) ZoomSeen =>
        ViewOf is >= 0 and var player ? (BeforeOf(player), NowOf(player), ExtZoom.Zoom <= 1 && Math.Min(s_zoomNow[player], s_zoomWas[player]) < Math.Min(ExtZoom.Zoom, ExtZoom.Before))
            : (ExtZoom.Before, ExtZoom.Zoom, false);

    /// <summary>The farthest of the pictures drawn of this frame (all that stand back are drawn as large).</summary>
    internal static double FarthestSeen
    {
        get
        {
            if (!Split)
                return ZoomSeen is var (before, now, _) ? Math.Min(before, now) : 1;
            double least = Math.Min(ExtZoom.Before, ExtZoom.Zoom);
            for (int i = 0; i < s_count; i++)
                if (!IsComputer(i))
                    least = Math.Min(least, Math.Min(BeforeOf(i), NowOf(i)));
            return least;
        }
    }

    /// <summary>That one's view is as near as ever, though a larger picture is drawn for another's.</summary>
    public static bool IsNear(int player) => Math.Min(BeforeOf(player), NowOf(player)) > 0.9995;

    /// <summary>A frame ran: each one's picture goes where it is to stand.</summary>
    internal static void ZoomViews()
    {
        for (int i = 0; i < s_count; i++)
        {
            double to = s_zoomTo[i], now = s_zoomWas[i] = s_zoomNow[i];
            if (to >= 1 && now >= 1 || Together || SharesPicture || !ExtZoom.ShowsWorld)
                continue;
            if (to < 1)
                to = Math.Max(to, FarthestOf(i));
            s_zoomNow[i] = Math.Abs(to - now) < 0.002 ? to : Math.Clamp(now + (to - now) * 0.12, now * 0.96, now * 1.04);
        }
    }

    // How far it can stand back where he is: as ExtZoom.FarthestHere, for his part of the place; for one who watches, the whole room.
    private static double FarthestOf(int player)
    {
        int home = Turn(player);
        var whole = WholeRoom(player);
        int qx = quadrant_fullsize_x >> 1, qy = quadrant_fullsize_y >> 1;
        var range = player_is_indoors != 0 ? (room_bounds_x[qx], room_bounds_x[qx + 2], room_bounds_y[qy], room_bounds_y[qy + 2])
            : OpenWorld.Active ? OpenWorld.RangeFor(link_x_coord - 0x7c, link_y_coord - 0x60, link_x_coord, link_x_coord, link_y_coord, link_y_coord) : OpenWorld.CameraRange;
        PartAgain(whole);
        Turn(home);
        return Farthest(range, ExtZoom.Farthest);
    }

    // One who watches from farther away sees the whole room, not only the part of it the one he watches may walk in. (His turn; a mod's big room: as it is.)
    private static (byte X, byte Y)? WholeRoom(int player)
    {
        if (!IsSpectator(player) || Math.Min(s_zoomTo[player], s_zoomNow[player]) >= 1 || player_is_indoors == 0 || DungBigRoom.Active)
            return null;
        var was = (quadrant_fullsize_x, quadrant_fullsize_y);
        quadrant_fullsize_x = quadrant_fullsize_y = 2;
        return was;
    }
    private static void PartAgain((byte X, byte Y)? was)
    {
        if (was is { } part)
            (quadrant_fullsize_x, quadrant_fullsize_y) = part;
    }
}
