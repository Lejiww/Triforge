using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Triforge.Presentation.Ui;

/// <summary>
/// A screen shown beside the game while it is played (on the panel: Host.SidePanel), and those it opens over itself. It
/// is drawn in a part of the picture and used with the fingers only: the keys and the controller stay the game's.
/// </summary>
internal static partial class UiScreens
{
    private static readonly List<UiScreen> s_beside = new();
    private static readonly List<Texture2D> s_besidePool = new();
    private static readonly List<(Rectangle At, string Action)> s_besideKeys = new();
    private static readonly Touches s_besideTouches = new();
    private static bool s_besideTurn;    // its own code runs: what it opens goes over it
    private static double s_besideTime;
    private static float s_besideScale = 1;

    // The design's units: how wide a screen made for the fingers is at least, and the height from which it is laid out as on a
    // computer; lower, it has to put its parts side by side, smaller.
    private const float kFingersWide = 1080, kRoomy = 621;

    /// <summary>A place of that size is too low for a screen's full layout.</summary>
    public static bool IsLow(Point size) => size.Y < kRoomy / kFingersWide * size.X;

    /// <summary>How many screens are beside the game, one over the other.</summary>
    public static int BesideCount => s_beside.Count;

    /// <summary>The page beside the game still scrolls by itself.</summary>
    public static bool BesideRuns => s_beside.Count != 0 && s_besideTouches.Runs;

    /// <summary>Shows a screen beside the game, in the place of the one there.</summary>
    public static void OpenBeside(UiScreen screen)
    {
        CloseBeside();
        s_beside.Add(screen);
    }

    public static void CloseBeside()
    {
        s_besideTouches.Stop();
        s_besideTouches.Back = Rectangle.Empty;
        while (s_beside.Count != 0)
        {
            var s = s_beside[^1];
            s.Close();
            PopBeside(s);
        }
    }

    // A screen opened by the one beside the game stays there, but one that wants the keys, or is not made for the fingers.
    private static bool TakesBeside(UiScreen screen)
    {
        if (!s_besideTurn || screen.TakesKeyboard || !screen.TouchSized)
            return false;
        s_beside.Add(screen);
        return true;
    }

    /// <summary>
    /// One update of the screen beside the game, with the finger on it (its own pixels). False: it is there no more, it closed
    /// itself or it threw.
    /// </summary>
    public static bool UpdateBeside(double seconds, Input.TouchPad.FingerState finger, float density)
    {
        if (s_beside.Count == 0)
            return false;
        s_besideTime += seconds;
        foreach (var s in s_beside)
            s.Age += seconds;
        var top = s_beside[^1];
        var input = new UiInput { Mouse = new Point(-1, -1) };
        float scale = Scale;
        Scale = s_besideScale;
        s_besideTurn = true;
        try
        {
            s_besideTouches.Read(input, finger, top, Rectangle.Empty, density, seconds);
            if (input.Click)
                foreach (var (r, action) in s_besideKeys)
                    if (r.Contains(input.Mouse))
                    {
                        Press(input, action);
                        break;
                    }
            top.Update(input);
        }
        catch (Exception ex)
        {
            Fail(top, "Update", ex);
            top.Close();
        }
        finally
        {
            s_besideTurn = false;
            Scale = scale;
        }
        for (int i = s_beside.Count - 1; i >= 0; i--)
            if (s_beside[i].IsClosed)
                PopBeside(s_beside[i]);
        return s_beside.Count != 0;
    }

    private static void PopBeside(UiScreen s)
    {
        s_beside.Remove(s);
        try { s.OnClose(); }
        catch (Exception ex) { Fail(s, "OnClose", ex); }
        try { s.RaiseClosed(); }
        catch (Exception ex) { Fail(s, "Closed", ex); }
    }

    /// <summary>Draws the screen beside the game in that part of the picture set as the target.</summary>
    public static void DrawBeside(SpriteBatch sb, GraphicsDevice gd, Rectangle place)
    {
        if (s_beside.Count == 0 || !UiTheme.Ready || place.Width < 16 || place.Height < 16)
            return;
        var top = s_beside[^1];
        var whole = gd.Viewport;
        gd.Viewport = new Viewport(place);
        var p = new UiPainter(sb, gd, s_besidePool, s_besideTime) { GameView = new Rectangle(0, 0, place.Width, place.Height), TextZoom = TextZoom };
        // (one made for the fingers fits 1080 x 500 times S: as big as that allows, but with its room for all when it can have it)
        if (top.TouchSized)
            p.S = Math.Clamp(Math.Min(p.Width / kFingersWide, p.Height / (p.Height < 0.5f * p.Width ? 500f : kRoomy)), p.S, 1.45f * p.S);
        s_besideScale = p.S;
        p.Touching = top.TouchSized;
        s_besideKeys.Clear();
        p.KeyAreas = s_besideKeys;
        p.Begin();
        try
        {
            top.Draw(p);
            s_besideTouches.Back = s_beside.Count > 1 ? DrawBack(p, top) : Rectangle.Empty;   // (the first has nothing to go back to)
        }
        catch (Exception ex)
        {
            Fail(top, "Draw", ex);
            top.Close();   // (taken away by the next update)
        }
        finally
        {
            p.End();
            gd.Viewport = whole;
        }
    }
}
