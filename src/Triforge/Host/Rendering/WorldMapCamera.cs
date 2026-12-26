using System;
using Microsoft.Xna.Framework;
using Triforge.ZeldaGame;

namespace Triforge.Host.Rendering;

/// <summary>
/// The player's own view of the Real world and Parchment maps (the X map, not the flute's): R zooms in and L out as far
/// as wanted, the d-pad moves the view, all of it eased picture by picture so it glides. X works as in the game - the
/// map opens (on the whole world: WorldMapZoom's camera pulls back to it), X closes it - and brings the view back as well: on the
/// whole world with the view zoomed or moved, X only brings it back (X again closes). While the map is open the game
/// does not see L, R and the d-pad (its own zoom and scrolling), nor an X that only brings the view back. The view is a zoom and a shift of the game's flat picture
/// (before the tilt's perspective is undone), so the game's marks stay where they are on it.
/// </summary>
public static class WorldMapCamera
{
    public const float MaxZoom = 40f;

    /// <summary>The zoom now (1: the game's own view): the player's, times the whole world's fit to the view.</summary>
    public static float Zoom => s_zoom * s_fit;
    private static float s_zoom = 1f;
    private static float s_fit = 1f, s_fitTo = 1f;   // the game's whole world fitted to the view (its zoom out shows much sea)

    /// <summary>The view's shift now, in parts of the game's picture: the player's, and what keeps it over the world.</summary>
    public static Vector2 Pan => s_pan + s_keep;

    private static float s_zoomTo = 1f;
    private static Vector2 s_pan, s_panTo;   // the player's shift (eased), and where it goes
    private static Vector2 s_keep;           // the view kept over the world near its edges (not the player's: X does not undo it)
    private static int s_held;            // the player's buttons this frame (before the filter)
    private static bool s_xEaten;
    private const float BackSeconds = 0.6f;
    private static float s_backT = 1f, s_backZoom = 1f;   // the glide back to the whole world (X): its time 0 .. 1, where it began
    private static Vector2 s_backPan;         // an X that brought the view back, kept from the game until let go
    private static bool s_wholeAsked;     // the X that shows the whole world, given to the game as the map opens
    private static int s_prevButtons;

    /// <summary>The X map is open and drawn by the engine (Real world, Parchment), its view free to move.</summary>
    public static bool Active =>
        WorldMapArt.Texture != null && Ram.submodule_index == 7 && Ram.overworld_map_state is 4 or 5 && WorldMapZoom.Settled;

    // The X map shows, from its fade in to its fade out: the game never sees L, R and the d-pad then (its own zoom and
    // scrolling would fight the view's).
    private static bool Shown => WorldMapArt.Texture != null && Ram.main_module_index == 0x0e && Ram.submodule_index == 7
                                 && Ram.overworld_map_state is >= 3 and <= 5;

    /// <summary>The button that opens and closes the map (a <see cref="JoypadButtons"/> bit): X, Select while X holds an item.</summary>
    public static int MapButton => Messaging.ItemHoldsX ? JoypadButtons.Select : JoypadButtons.X;

    // The game's map shows the whole world (its zoom out): X closes it there.
    private static bool WholeWorld => (Ram.overworld_map_flags & 0x7f) == 0;

    private static bool AtHome => Math.Abs(s_zoomTo - 1) < 0.001f && s_panTo.LengthSquared() < 1e-8f;

    /// <summary>The game's buttons this frame (each frame batch, before the game runs): the camera takes its own.</summary>
    public static int Filter(int buttons)
    {
        int pressed = buttons & ~s_prevButtons, map = MapButton;
        s_prevButtons = buttons;
        if (!Shown)
        {
            s_held = 0;
            s_xEaten = false;
            s_wholeAsked = false;
            return buttons;
        }
        // the map opening (WorldMapZoom): the camera pulls back to the whole world, so the game shows it - its X, once,
        // as soon as it takes the player's buttons
        int asked = 0;
        if (WorldMapZoom.Opening && !s_wholeAsked && !WholeWorld && Ram.overworld_map_state == 5 && Ram.g_ram[0xB2] == 0
            && (buttons & map) == 0)
        {
            s_wholeAsked = true;
            asked = map;
        }
        s_held = buttons;
        if ((pressed & map) != 0 && Active)
        {
            // the game's map close on Link: X passes (the game shows the whole world); on the whole world, an X that
            // brings the view back is all it does
            s_xEaten = WholeWorld && !AtHome;
            if (s_xEaten)   // the way back to the whole world: one smooth glide, quick (the zoom out and the move together)
            {
                s_backT = 0f;
                s_backZoom = s_zoom;
                s_backPan = s_pan;
            }
            s_zoomTo = 1f;
            s_panTo = Vector2.Zero;
        }
        if ((buttons & map) == 0)
            s_xEaten = false;
        int taken = JoypadButtons.L | JoypadButtons.R | JoypadButtons.Directions | (s_xEaten ? map : 0);
        return buttons & ~taken | asked;
    }

    /// <summary>Each picture (<paramref name="dt"/>: real seconds since the last one): the view eased toward where the
    /// player takes it.</summary>
    public static void Update(float dt)
    {
        dt = Math.Clamp(dt, 0f, 0.1f);
        if (WorldMapArt.Texture == null || Ram.submodule_index != 7 || Ram.overworld_map_state < 3)
        {
            s_zoom = s_zoomTo = s_fit = s_fitTo = 1f;   // a map closed: the next opens at the game's own view
            s_pan = s_panTo = s_keep = Vector2.Zero;
            return;
        }
        int b = Shown ? s_held : 0;
        float zoomDir = ((b & JoypadButtons.R) != 0 ? 1 : 0) - ((b & JoypadButtons.L) != 0 ? 1 : 0);
        s_zoomTo = Math.Clamp(s_zoomTo * MathF.Exp(zoomDir * 1.6f * dt), 1f, MaxZoom);
        var move = new Vector2(((b & JoypadButtons.Right) != 0 ? 1 : 0) - ((b & JoypadButtons.Left) != 0 ? 1 : 0),
                               ((b & JoypadButtons.Down) != 0 ? 1 : 0) - ((b & JoypadButtons.Up) != 0 ? 1 : 0));
        if (move != Vector2.Zero || zoomDir != 0)
            s_backT = 1f;   // the player takes the view again: no more glide back
        if (move != Vector2.Zero)
            s_panTo += Vector2.Normalize(move) * (0.55f / s_zoomTo) * dt;   // half the picture a second, whatever the zoom
        s_panTo = Vector2.Clamp(s_panTo, new Vector2(-1.2f), new Vector2(1.2f));
        // eased: the zoom in its logarithm (the same glide close in and far out), the shift straight
        float k = 1 - MathF.Exp(-10f * dt);
        if (s_backT < 1f)
        {
            // the glide back: slow at both ends, the zoom in its logarithm, the middle with it
            s_backT = Math.Min(1f, s_backT + 1f / 60f / BackSeconds);   // (by pictures: the same glide however fast they come)
            float e = s_backT * s_backT * s_backT * (s_backT * (s_backT * 6 - 15) + 10);
            s_zoom = MathF.Exp(MathHelper.Lerp(MathF.Log(s_backZoom), MathF.Log(s_zoomTo), e));
            float ep = 1 - (1 - e) * (1 - e);   // the middle ahead of the zoom: never a far corner seen from high up (the sea past the world)
            s_pan = Vector2.Lerp(s_backPan, s_panTo, ep);
            s_fit = MathF.Exp(MathHelper.Lerp(MathF.Log(s_fit), MathF.Log(WholeWorld ? s_fitTo : 1f), k));
            return;
        }
        s_zoom = MathF.Exp(MathHelper.Lerp(MathF.Log(s_zoom), MathF.Log(s_zoomTo), k));
        s_fit = MathF.Exp(MathHelper.Lerp(MathF.Log(s_fit), MathF.Log(WholeWorld ? s_fitTo : 1f), k));
        s_pan = Vector2.Lerp(s_pan, s_panTo, k);
        if (Math.Abs(s_zoom - s_zoomTo) < 0.0005f) s_zoom = s_zoomTo;
        if ((s_pan - s_panTo).LengthSquared() < 1e-10f) s_pan = s_panTo;
    }

    /// <summary>How much the game's whole world must be zoomed for it to fill the view (1 or more), each picture.</summary>
    public static void Fit(float zoom) => s_fitTo = Math.Max(1f, zoom);

    /// <summary>
    /// Keeps the view over the world for the picture about to be drawn (<paramref name="m"/>: its plane, the PPU's m7Frame;
    /// the game's picture <paramref name="w"/> x <paramref name="h"/>, <paramref name="side"/> pixels of it on each side):
    /// past the shores no more than a band of the sea. First taken back from what the player moved past the edge, the rest
    /// kept apart from the player's own shift (X brings back only the latter). Worked out whole for each picture, from
    /// nothing of the one before: the view stands still at the edge.
    /// </summary>
    public static void KeepOverWorld(float[] m, int w, int h, int side)
    {
        var by = BackOverWorld(m, w, h, side, s_pan);
        Back(ref by.X, ref s_panTo.X, ref s_pan.X);
        Back(ref by.Y, ref s_panTo.Y, ref s_pan.Y);
        s_keep = by;
    }

    /// <summary>The plane's point in the middle of the view shifted by <paramref name="pan"/>, and the size there of a
    /// picture's pixel on the plane.</summary>
    public static Vector2 Eye(float[] m, int w, int h, int side, Vector2 pan, out float scale)
    {
        float row = h * (0.5f + pan.Y) - 0.125f;
        scale = m[7] > 0 ? 1f / MathHelper.Lerp(m[7], m[8], row / 223f) : m[0];
        float x = w * (0.5f + pan.X) - 0.125f - side - 0.5f + m[3], y = row + 0.5f + m[4];
        return new Vector2(scale * x + m[1] * y + m[5], m[2] * x + scale * y + m[6]);
    }

    // What to add to a shift of the view for its middle to stay between the world's limits.
    private static Vector2 BackOverWorld(float[] m, int w, int h, int side, Vector2 pan)
    {
        const float over = 136, under = 376;
        var by = Vector2.Zero;
        var eye = Eye(m, w, h, side, pan, out float scale);
        float y = scale > 0 ? Math.Clamp(eye.Y, over, under) : over;   // (past the horizon: the top)
        if (scale <= 0 || y != eye.Y)
        {
            // the row whose middle is at y: (row + from) * scale(row) = to, the scale being 1 / (m[7] + tilt * row)
            float from = 0.5f + m[4], to = y - m[6], tilt = m[7] > 0 ? (m[8] - m[7]) / 223f : 0;
            float row = m[7] > 0 ? (to * m[7] - from) / (1 - to * tilt) : to / m[0] - from;
            by.Y = (row + 0.125f) / h - 0.5f - pan.Y;
            eye = Eye(m, w, h, side, pan + by, out scale);
        }
        by.X = (Math.Clamp(eye.X, over, under) - eye.X) / (w * scale);
        return by;
    }

    // Of a shift `by` along one axis, the part that undoes the player's own, `now` (moving it toward 0), taken from `by`;
    // the player's `to` stops there too when it went further out.
    private static void Back(ref float by, ref float to, ref float now)
    {
        if (by == 0 || now == 0 || Math.Sign(by) == Math.Sign(now))
            return;
        float take = Math.Sign(by) * Math.Min(Math.Abs(by), Math.Abs(now));
        by -= take;
        now += take;
        if ((to - now) * take < 0)
            to = now;
    }

    /// <summary>The hints to show at the bottom of the map: X shows the whole world (true), or closes it (false).</summary>
    public static bool Moved => !AtHome || !WholeWorld;
}
