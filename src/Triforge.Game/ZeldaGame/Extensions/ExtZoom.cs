using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding, Game.Camera.ZoomTo): how near a mod has the camera and what it looks at, a step each game frame. Nearer than the
/// game's own (above 1) is the presentation's alone (Hd.Lens): it shows a part of the finished picture. Farther (below 1), the
/// PPU draws a picture larger than the player's own (<see cref="Snes.Ppu.Grow"/>), which is shown smaller: the game then sees it as it
/// sees any wide picture, so what is in it is awake. Kept with the saved states: which objects run depends on it.
/// </summary>
public static class ExtZoom
{
    public const double Nearest = 8, Farthest = 0.5;

    // What is looked at: a place in the world, less the part of Link's own place it goes with (1: it follows him; 0: a fixed place).
    // Kept apart from Link's, a picture between two frames has it exactly where that picture shows him.
    public record struct Aim(double X, double Y, double OfLink)
    {
        public static Aim Between(Aim a, Aim b, double t) => new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.OfLink + (b.OfLink - a.OfLink) * t);
    }

    private static double s_zoom = 1, s_zoomFrom = 1, s_zoomTo = 1, s_least = 1;
    private static int s_zoomStep, s_zoomSteps, s_aimStep, s_aimSteps;
    private static Aim s_aimFrom;
    private static bool s_hasPlace;
    private static int s_placeX, s_placeY;
    private static bool s_atOnce;   // (until the next frame: put there without a way, whatever the place is doing)
    private static int s_size;   // how much larger the picture is, in kSteps (0: the player's own)

    // The larger pictures there are: no more drawn than the zoom needs, and not made anew each frame as it moves.
    private static readonly double[] kSteps = { 1, 1.25, 1.5, 1.75, 2 };
    private const double kRoom = 1.03;   // (a little more than what shows: an object is awake before it comes in)

    /// <summary>How near the camera is now (1: the game's picture as it is), this frame and the last; where it goes.</summary>
    public static double Zoom { get; private set; } = 1;
    public static double Before { get; private set; } = 1;
    public static double Goal => s_zoomTo;
    /// <summary>A mod turned the camera to a place of its own (<see cref="LookAt"/>).</summary>
    public static bool HasPlace => s_hasPlace || s_aimStep < s_aimSteps || ExtCamera.Active;
    public static Aim LooksAt { get; private set; } = new(0, 0, 1);
    public static Aim LookedAt { get; private set; } = new(0, 0, 1);
    public static bool Moving => s_zoomStep < s_zoomSteps || s_aimStep < s_aimSteps;
    internal static bool Zooms => s_zoomStep < s_zoomSteps;
    internal static bool AtOnce => s_atOnce;

    public static void ZoomTo(double zoom, int frames)
    {
        s_atOnce = frames <= 0;
        s_zoomFrom = s_zoom;
        s_zoomTo = Math.Clamp(zoom, Farthest, Nearest);
        (s_zoomStep, s_zoomSteps) = (0, Math.Max(1, frames));
    }

    /// <summary>The zoom of a way the camera goes (<see cref="CameraPath"/>), this frame.</summary>
    public static void Put(double zoom)
    {
        s_zoom = s_zoomFrom = s_zoomTo = Math.Clamp(zoom, Farthest, Nearest);
        s_zoomStep = s_zoomSteps = 0;
    }

    /// <summary>What is kept in the middle: a place of the world, or (null) what the camera follows.</summary>
    public static void LookAt((int X, int Y)? place, int frames)
    {
        s_aimFrom = LooksAt;
        s_hasPlace = place != null;
        (s_placeX, s_placeY) = place ?? default;
        (s_aimStep, s_aimSteps) = (0, Math.Max(1, frames));
    }

    public static void Reset()
    {
        Forget();
        ZeldaRtl.Env.ppu?.Shrink();
    }

    /// <summary>As without a zoom, the picture's size not yet (<see cref="SetPicture"/>): a saved state is about to say its own.</summary>
    internal static void Forget()
    {
        s_zoom = s_zoomFrom = s_zoomTo = s_least = Zoom = Before = 1;
        LooksAt = LookedAt = s_aimFrom = new(0, 0, 1);
        s_hasPlace = false;
        s_zoomStep = s_zoomSteps = s_aimStep = s_aimSteps = 0;
        s_atOnce = false;
        s_size = 0;
    }

    /// <summary>A game frame ran.</summary>
    public static void Advance()
    {
        (Before, LookedAt) = (Zoom, LooksAt);
        if (s_zoomStep < s_zoomSteps)
        {
            // (by the same part each frame, to the eye)
            double t = Ease(++s_zoomStep / (double)s_zoomSteps);
            s_zoom = s_zoomStep == s_zoomSteps ? s_zoomTo : s_zoomFrom * Math.Pow(s_zoomTo / s_zoomFrom, t);
        }
        if (!s_atOnce && (s_zoom < 1 || Zoom < 1))
        {
            // (another place, with more or less to see: there little by little)
            double least = FarthestHere;
            s_least = Math.Abs(least - s_least) < 0.002 ? least : s_least + (least - s_least) * 0.12;
        }
        else
            s_least = FarthestHere;
        Zoom = s_zoom < 1 ? Math.Max(s_zoom, s_least) : s_zoom;
        Partners.StandBack();
        Partners.ZoomViews();
        if (Zoom <= 1)
            Zoom = Math.Min(Zoom, Partners.Far);   // several players in one picture: far enough for all
        else if (Partners.SharesPicture)
            Zoom *= Partners.Far;                  // (a mod's picture for all, on its way from there to nearer than usual)
        if (s_atOnce)
            Before = Zoom;
        var to = s_hasPlace ? new Aim(s_placeX, s_placeY, 0) : Followed();
        if (s_aimStep < s_aimSteps)
            to = Aim.Between(s_aimFrom, to, Ease(++s_aimStep / (double)s_aimSteps));
        LooksAt = to;
        FitPicture();
        s_atOnce = false;
    }

    // Where the game's camera looks: Link's middle, a mod's own way of following him, or the point it is led to.
    private static Aim Followed()
    {
        if (ExtCamera.Active)
            return new Aim(ExtCamera.X + ExtCamera.PartX + 8, ExtCamera.Y + ExtCamera.PartY + 12, 0);
        double x = 100 / Zoom, y = 84 / Zoom;   // (he stays in what shows)
        return new Aim(8 + Math.Clamp(ExtCamera.OffX, -x, x), 12 + Math.Clamp(ExtCamera.OffY, -y, y), 1);
    }

    private static double Ease(double t) => t * t * (3 - 2 * t);

    /// <summary>The world is on the screen (in play, under a text or the item menu, while a door closes on it), not a map or another
    /// screen; nor Link's end (0x12), whose red screen, texts and hand belong together.</summary>
    public static bool ShowsWorld => GameHost.PortAdditions
        && main_module_index is >= 0x07 and <= 0x0c or >= 0x0e and <= 0x11 or 0x13 or 0x15 or 0x16 or 0x18
        && !ZeldaRtl.DungeonMapShown && !ZeldaRtl.XMapShown && !ZeldaRtl.FluteMapShown;

    /// <summary>
    /// How far away the camera can go where it is. Outdoors nothing past the land the camera may show can be seen (the area; the
    /// world, in the open world): it stops where that fills the picture. In a room, once the whole of it shows.
    /// </summary>
    public static double FarthestHere
    {
        get
        {
            var ppu = ZeldaRtl.Env.ppu;
            if (!GameHost.PortAdditions || ppu == null)
                return 1;
            if (Partners.Together && Partners.Apart)
                return Partners.FarthestForAll;
            double across, down;
            if (player_is_indoors != 0)
            {
                int qx = quadrant_fullsize_x >> 1, qy = quadrant_fullsize_y >> 1;
                (across, down) = (room_bounds_x[qx + 2] - room_bounds_x[qx] + 256, room_bounds_y[qy + 2] - room_bounds_y[qy] + 224);
            }
            else
            {
                var (left, right, top, bottom) = OpenWorld.CameraRange;
                (across, down) = (right - left + 256, bottom - top + 224);
            }
            double x = (256 + 2 * ppu.ownLeftRight) / Math.Max(across, 1), y = (224 + ppu.ownBottomMax) / Math.Max(down, 1);
            return Math.Clamp(player_is_indoors != 0 ? Math.Min(x, y) : Math.Max(x, y), Farthest, 1);
        }
    }

    // The picture as large as what shows needs, the player's own when that is enough.
    private static void FitPicture()
    {
        int size = 0;
        if (ShowsWorld)
        {
            double need = 1 / Partners.FarthestSeen;
            if (need > 1.0005)
            {
                need *= kRoom;
                while (size < kSteps.Length - 1 && kSteps[size] < need)
                    size++;
                if (size < s_size && kSteps[size] < need * 1.04)
                    size = s_size;   // (not back and forth between two sizes)
            }
            if (!s_atOnce && s_size != 0 && main_module_index is 7 or 9 or 0x0b && submodule_index != 0)
                size = s_size;   // the place slides into the next one: with the picture it began with
        }
        if (size == s_size && ZeldaRtl.Env.ppu?.Grown == (size != 0))
            return;
        s_size = size;
        SetPicture();
    }

    /// <summary>The picture's size again: after a saved state, or once the player's own picture is another.</summary>
    public static void SetPicture()
    {
        if (ZeldaRtl.Env.ppu is not { } ppu)
            return;
        if (s_size == 0)
        {
            ppu.Shrink();
            return;
        }
        double much = kSteps[s_size];
        int width = 256 + 2 * ppu.ownLeftRight, height = 224 + ppu.ownBottomMax;
        ppu.Grow((int)Math.Ceiling((width * much - 256) / 2), (int)Math.Ceiling(height * (much - 1)));
    }
}
