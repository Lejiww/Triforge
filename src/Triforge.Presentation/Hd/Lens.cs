using System;
using Microsoft.Xna.Framework;
using Triforge.Diagnostics;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Hd;

/// <summary>
/// The camera brought nearer or taken farther away by a mod (Game.Camera.ZoomTo; how much: <see cref="ExtZoom"/>): of the finished
/// world's picture only a part shows, as large as the player's own picture, before the HUD and the texts go over it at their own size.
/// Nearer, it is a part of the picture the game always draws; farther away, of a larger one. A picture between two frames has it
/// part of the way.
/// </summary>
internal static class Lens
{
    // How much more than the player's own picture showed on its left and above it, and in all, while several played apart.
    private static (double Left, double Above, double More) s_wide;
    private static double s_stoodBack;   // how much more the common picture of several players showed, before a mod's picture for all (Partners.SharesPicture)

    private static readonly bool s_log = LaunchArgs.Get("TF_SMOOTHLOG") == "1";

    /// <summary>
    /// The part of the picture that shows, 0 to 1 across and down; null: all of it. Seen in a mirror (<see cref="MirrorWorld"/>), it
    /// goes from its right side to its left one: its width is negative.
    /// </summary>
    public static Vector4? View { get; private set; }

    /// <summary>The same part from its left side, mirrored or not.</summary>
    public static Vector4 Part => View is not { } v ? new Vector4(0, 0, 1, 1) : v.Z < 0 ? new Vector4(v.X + v.Z, v.Y, -v.Z, v.W) : v;

    /// <summary>It is seen in a mirror.</summary>
    public static bool IsMirrored => View is { Z: < 0 };

    /// <summary>How near the picture being shown is.</summary>
    public static float ShownZoom { get; private set; } = 1;

    /// <summary>The next picture is to be drawn so (its HUD and texts apart): the world is shown, and not as near as usual.</summary>
    public static bool Wanted => IsZoomed && OfWorld
        || MirrorWorld.World;

    /// <summary>The picture shows the world, no map and no screen of the game's.</summary>
    internal static bool OfWorld => ZeldaRtl.Env.ppu.mode == 1 && ExtZoom.ShowsWorld;

    /// <summary>The picture is farther away or nearer than the game's own.</summary>
    internal static bool IsZoomed => ZeldaRtl.Env.ppu.Grown || Partners.ZoomSeen is var (before, now, _) && (Changed(now) || Changed(before));

    private static bool Changed(double zoom) => Math.Abs(zoom - 1) > 0.0005;

    /// <summary>
    /// The picture was drawn, <paramref name="part"/> of the way to this frame: what shows of it. The size: the player's own picture's.
    /// </summary>
    public static void Take(bool on, int width, int height, double part)
    {
        TakeNear(on, width, height, part);
        if (on && MirrorWorld.World && Part is var v)
            View = new Vector4(v.X + v.Z, v.Y, -v.Z, v.W);
    }

    private static void TakeNear(bool on, int width, int height, double part)
    {
        View = null;
        ShownZoom = 1;
        var ppu = ZeldaRtl.Env.ppu;
        var (zoomBefore, zoomNow, isOwn) = Partners.ZoomSeen;
        double zoom = zoomBefore + (zoomNow - zoomBefore) * part;
        if (!on || !ppu.Grown && !Changed(zoom))
            return;
        var (now, before) = (ExtZoom.LooksAt, ExtZoom.LookedAt);
        bool jumped = Math.Abs(now.X - before.X) > 64 || Math.Abs(now.Y - before.Y) > 64;
        var aim = jumped ? now : ExtZoom.Aim.Between(before, now, part);
        int left = Ram.BG2HOFS_copy2 + MotionSmoothing.CamDX + ppu.viewShiftX - ppu.extraLeftRight, top = Ram.BG2VOFS_copy2 + MotionSmoothing.CamDY - ppu.viewShiftY;
        int z = Ram.link_z_coord < 0x8000 && Ram.allow_scroll_z != 0 ? Ram.link_z_coord : 0;
        double x = aim.X + aim.OfLink * (Ram.link_x_coord + MotionSmoothing.LinkDX) - left;
        double y = aim.Y + aim.OfLink * (Ram.link_y_coord - z + MotionSmoothing.LinkDY) - top;
        if (Partners.Viewing >= 0 && Partners.Viewing != Partners.Here && Partners.Apart)   // (another one's view: about his Link)
            (x, y) = (aim.X + aim.OfLink * Partners.X(Partners.Viewing) - left, aim.Y + aim.OfLink * Partners.Y(Partners.Viewing) - top);
        // where the player's own picture is in the one drawn (the same, but farther away)
        double ownX = 0, ownY = 0;
        int drawnWidth = width, drawnHeight = height, from = 0, to = width, first = 0, last = height;
        if (ppu.Grown)
        {
            (drawnWidth, drawnHeight) = (256 + 2 * ppu.extraLeftRight, 224 + ppu.extraBottomMax);
            ownX = ppu.ownShiftWasX + (ppu.ownShiftX - ppu.ownShiftWasX) * part - ppu.viewShiftX + ppu.extraLeftRight - ppu.ownLeftRight;
            ownY = ppu.viewShiftY - (ppu.ownShiftWasY + (ppu.ownShiftY - ppu.ownShiftWasY) * part);
            (from, to) = (ppu.extraLeftRight - ppu.extraLeftCur, ppu.extraLeftRight + 256 + ppu.extraRightCur);
            (first, last) = (ppu.blankTop, 224 + ppu.extraBottomCur);
        }
        if (isOwn)   // (a player's own picture that stands back: about its middle)
            (x, y) = (ownX + width / 2.0, ownY + height / 2.0);
        if (Partners.ShowsAll && zoom <= 1 && !ExtZoom.HasPlace)   // several players in one picture: about their common camera's middle
            (x, y) = (ownX + width / 2.0, ownY + height / 2.0 + Partners.LooksDown(zoom));
        double far = Partners.FarBefore + (Partners.Far - Partners.FarBefore) * part;
        if (!Partners.SharesPicture)
            s_stoodBack = 1 / far - 1;
        else if (Partners.ShowsAll && zoom <= 1 && ExtZoom.HasPlace && s_stoodBack > 0)
        {
            // (a mod's picture for all: from their middle to where the mod looks, as the picture comes nearer)
            double still = Math.Min(1, (1 / far - 1) / s_stoodBack);
            (x, y) = (x + (ownX + width / 2.0 - x) * still, y + (ownY + height / 2.0 + Partners.LooksDown(far) - y) * still);
        }
        double across = Math.Min(width / zoom, drawnWidth), down = Math.Min(height / zoom, drawnHeight);
        if (Partners.ShowsAll && !Partners.Apart && !Partners.SharesPicture && zoom < 1)
        {
            // They all go through a door: what shows past the player's own picture goes away, as much on each side as there is of it.
            double less = s_wide.More > 0 ? Math.Min(1, (1 / zoom - 1) / s_wide.More) : 0;
            (x, y) = (Math.Clamp(ownX - s_wide.Left * less, 0, drawnWidth - across), Math.Clamp(ownY - s_wide.Above * less, 0, drawnHeight - down));
        }
        else
        {
            x = Place(x - across / 2, across, ownX, width, from, to, drawnWidth);
            y = Place(y - down / 2, down, ownY, height, first, last, drawnHeight);
            s_wide = (ownX - x, ownY - y, 1 / zoom - 1);
        }
        View = new Vector4((float)(x / drawnWidth), (float)(y / drawnHeight), (float)(across / drawnWidth), (float)(down / drawnHeight));
        ShownZoom = (float)(width / across);
        if (s_log)
            GameLog.Log(FormattableString.Invariant($"lens {left + x + across / 2:F2} {top + y + down / 2:F2} {ShownZoom:F4} {drawnWidth}x{drawnHeight}"));
    }

    // Where what shows begins, of that size: nearer, inside the player's own picture (`own`); farther, all of it shows, and where
    // there is a choice nothing black does (what is drawn: `from`, `to`). The same place from both sides of a zoom of 1.
    private static double Place(double at, double size, double own, double ownSize, double from, double to, double drawn)
    {
        if (size <= ownSize)
            at = Math.Clamp(at, own, own + ownSize - size);
        else
        {
            at = to - from >= size ? Math.Clamp(at, from, to - size) : (from + to - size) / 2;
            at = Math.Clamp(at, own + ownSize - size, own);
        }
        return Math.Clamp(at, 0, Math.Max(drawn - size, 0));
    }

    /// <summary>What shows of the picture drawn last, to be put back where something is drawn over another view of a split screen.</summary>
    internal static (Vector4? View, float Zoom) Now
    {
        get => (View, ShownZoom);
        set => (View, ShownZoom) = value;
    }

    /// <summary>What is seen at a place (0 to 1) of what shows, as a point of the whole picture: <see cref="Through"/> the other way.</summary>
    internal static Vector2 Behind(Vector2 at) => View is { } v ? new Vector2(v.X + at.X * v.Z, v.Y + at.Y * v.W) : at;

    /// <summary>Where a point of the whole picture (0 to 1) shows.</summary>
    public static Vector2 Through(Vector2 part) => View is { } v ? new Vector2((part.X - v.X) / v.Z, (part.Y - v.Y) / v.W) : part;
}
