using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Microsoft.Xna.Framework.Input.Touch;

namespace Triforge.Presentation.Input;

/// <summary>
/// The SNES controller drawn over the game on a touch screen (Android): the d-pad on the left, A B X Y on the right,
/// L and R above them, Select, Start and the menu at the top corners (nothing over the middle of the picture). Its buttons count as a controller's
/// (<see cref="InputBindings.ControllerBits"/>). It leaves the screen while a real controller is connected. On a
/// computer it does nothing.
/// </summary>
internal static class TouchPad
{
    private readonly record struct Button(string Text, int Bit, Vector2 Center, float Radius, Color Color);

    private static readonly List<Button> s_buttons = new();
    private static Vector2 s_dpad;
    private static float s_dpadRadius;
    private static Rectangle s_menu;
    private static (int W, int H) s_for;
    private static Texture2D s_disc;
    private static bool s_menuDown;

    /// <summary>This system plays by touch.</summary>
    public static bool Exists { get; } = OperatingSystem.IsAndroid();

    /// <summary>The pad is on the screen: a touch system, and no controller connected.</summary>
    public static bool Shown { get; private set; }

    /// <summary>The game's joypad bits held on it.</summary>
    public static int Bits { get; private set; }

    /// <summary>Its menu button is held, or the system's Back was pressed (<see cref="PressMenu"/>).</summary>
    public static bool MenuHeld { get; private set; }

    /// <summary>The system's Back button: the menu's, for one update.</summary>
    public static void PressMenu() => s_menuDown = true;

    /// <summary>A face button's color on the pad (the other buttons: null).</summary>
    public static Color? ColorOf(SnesButton b) => b switch
    {
        SnesButton.A => new Color(206, 60, 60), SnesButton.B => new Color(190, 146, 30),
        SnesButton.X => new Color(70, 110, 210), SnesButton.Y => new Color(60, 160, 90), _ => null,
    };

    private static int BitOf(SnesButton b) => 1 << InputBindings.Bit[(int)b];

    // The buttons' places for that window: sizes from its height, so that a thumb covers them alike on every screen.
    private static void Place(int w, int h)
    {
        if (s_for == (w, h))
            return;
        s_for = (w, h);
        float u = h / 100f, r = 8.5f * u;
        s_dpadRadius = 21 * u;
        s_dpad = new Vector2(26 * u, h - 30 * u);
        var c = new Vector2(w - 26 * u, h - 30 * u);
        float d = 13.5f * u;
        s_buttons.Clear();
        void Add(string text, SnesButton b, float x, float y, float radius, Color color) => s_buttons.Add(new Button(text, BitOf(b), new Vector2(x, y), radius, color));
        Add("A", SnesButton.A, c.X + d, c.Y, r, ColorOf(SnesButton.A)!.Value);
        Add("B", SnesButton.B, c.X, c.Y + d, r, ColorOf(SnesButton.B)!.Value);
        Add("X", SnesButton.X, c.X, c.Y - d, r, ColorOf(SnesButton.X)!.Value);
        Add("Y", SnesButton.Y, c.X - d, c.Y, r, ColorOf(SnesButton.Y)!.Value);
        Add("L", SnesButton.L, 14 * u, 27 * u, r, new Color(150, 150, 165));
        Add("R", SnesButton.R, w - 14 * u, 27 * u, r, new Color(150, 150, 165));
        Add("Select", SnesButton.Select, 11 * u, 8.5f * u, 6 * u, new Color(120, 120, 135));
        Add("Start", SnesButton.Start, w - 27 * u, 8.5f * u, 6 * u, new Color(120, 120, 135));
        s_menu = new Rectangle((int)(w - 14 * u), (int)(3 * u), (int)(10 * u), (int)(10 * u));
    }

    /// <summary>Reads the fingers (once an update); the window's size in pixels.</summary>
    public static void Update(int width, int height)
    {
        if (!Exists)
            return;
        Shown = !AnyController();
        int bits = 0;
        bool menu = s_menuDown;
        s_menuDown = false;
        if (Shown && width > 0 && height > 0)
        {
            Place(width, height);
            foreach (var t in TouchPanel.GetState())
            {
                if (t.State is not (TouchLocationState.Pressed or TouchLocationState.Moved))
                    continue;
                var p = t.Position;
                if (s_menu.Contains(p))
                    menu = true;
                // the d-pad: eight ways, from its centre; a finger may slide a little out of it
                var v = p - s_dpad;
                float far = v.Length();
                if (far < s_dpadRadius * 1.5f && far > s_dpadRadius * 0.2f)
                {
                    v /= far;
                    if (v.Y < -0.39f) bits |= BitOf(SnesButton.Up);
                    if (v.Y > 0.39f) bits |= BitOf(SnesButton.Down);
                    if (v.X < -0.39f) bits |= BitOf(SnesButton.Left);
                    if (v.X > 0.39f) bits |= BitOf(SnesButton.Right);
                }
                // the nearest button: a finger between two presses only one
                int best = 0;
                float bestFar = float.MaxValue;
                foreach (var b in s_buttons)
                {
                    float f = Vector2.Distance(p, b.Center) / b.Radius;
                    if (f < 1.35f && f < bestFar)
                        (best, bestFar) = (b.Bit, f);
                }
                bits |= best;
            }
        }
        Bits = bits;
        MenuHeld = menu;
    }

    /// <summary>What is held as a controller's state, for the loading screen.</summary>
    public static GamePadState AsController()
    {
        Buttons b = 0;
        void On(SnesButton s, Buttons x) { if ((Bits & BitOf(s)) != 0) b |= x; }
        On(SnesButton.A, Buttons.B);
        On(SnesButton.B, Buttons.A);
        On(SnesButton.X, Buttons.Y);
        On(SnesButton.Y, Buttons.X);
        On(SnesButton.Start, Buttons.Start);
        On(SnesButton.Select, Buttons.Back);
        On(SnesButton.Up, Buttons.DPadUp);
        On(SnesButton.Down, Buttons.DPadDown);
        On(SnesButton.Left, Buttons.DPadLeft);
        On(SnesButton.Right, Buttons.DPadRight);
        return new GamePadState(Vector2.Zero, Vector2.Zero, 0, 0, b);
    }

    private static bool AnyController()
    {
        for (int i = 0; i < 4; i++)
            if (GamePad.GetState(i).IsConnected)
                return true;
        return false;
    }

    /// <summary>Draws it over everything, see-through.</summary>
    public static void Draw(SpriteBatch sb, Texture2D pixel)
    {
        if (!Shown || s_for.H == 0)
            return;
        s_disc ??= Disc(sb.GraphicsDevice, 128);
        sb.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.LinearClamp);
        float u = s_for.H / 100f;
        Round(sb, s_dpad, s_dpadRadius, new Color(20, 20, 30, 70));
        int arm = (int)(s_dpadRadius * 0.62f), reach = (int)(s_dpadRadius * 0.92f);
        int up = BitOf(SnesButton.Up), down = BitOf(SnesButton.Down), left = BitOf(SnesButton.Left), right = BitOf(SnesButton.Right);
        Color Way(int bit) => (Bits & bit) != 0 ? new Color(255, 226, 140, 170) : new Color(235, 235, 245, 80);
        int x = (int)s_dpad.X, y = (int)s_dpad.Y, half = arm / 2;
        sb.Draw(pixel, new Rectangle(x - half, y - reach, arm, reach - half), Way(up));
        sb.Draw(pixel, new Rectangle(x - half, y + half, arm, reach - half), Way(down));
        sb.Draw(pixel, new Rectangle(x - reach, y - half, reach - half, arm), Way(left));
        sb.Draw(pixel, new Rectangle(x + half, y - half, reach - half, arm), Way(right));
        sb.Draw(pixel, new Rectangle(x - half, y - half, arm, arm), new Color(235, 235, 245, 80));
        foreach (var b in s_buttons)
        {
            bool held = (Bits & b.Bit) != 0;
            Round(sb, b.Center, b.Radius, new Color(b.Color.R, b.Color.G, b.Color.B, held ? 210 : 105));
        }
        for (int i = 0; i < 3; i++)
            sb.Draw(pixel, new Rectangle(s_menu.X + (int)(2 * u), s_menu.Y + (int)((2 + i * 2.6f) * u), (int)(6 * u), (int)Math.Max(2, u)), new Color(235, 235, 245, 150));
        sb.End();
    }

    /// <summary>The buttons' names and places, for whoever writes the letters (the UI's font): text, centre, height.</summary>
    public static IEnumerable<(string Text, Vector2 Center, float Height)> Labels()
    {
        if (!Shown)
            yield break;
        foreach (var b in s_buttons)
            yield return (b.Text, b.Center, b.Text.Length > 1 ? b.Radius * 0.55f : b.Radius);
    }

    private static void Round(SpriteBatch sb, Vector2 center, float radius, Color color) =>
        sb.Draw(s_disc, new Rectangle((int)(center.X - radius), (int)(center.Y - radius), (int)(radius * 2), (int)(radius * 2)), color);

    // A white disc with a soft edge.
    private static Texture2D Disc(GraphicsDevice gd, int size)
    {
        var px = new Color[size * size];
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float far = MathF.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                px[y * size + x] = new Color(255, 255, 255, (int)(255 * Math.Clamp(r - far, 0, 1)));
            }
        var t = new Texture2D(gd, size, size);
        t.SetData(px);
        return t;
    }
}
