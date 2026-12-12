using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static Triforge.Host.JoypadButtons;
using Triforge.Diagnostics;

namespace Triforge.Host.DevTools;

/// <summary>
/// Scripted joypad input on a frame schedule: drives the game from boot through the file select into play
/// without anyone at the controls. On with --autotest, toggled in game with F12.
/// </summary>
public sealed class AutoTest
{
    public bool Enabled { get; set; }
    public uint FrameCount { get; private set; }

    // The boot sequence: (first frame, last frame, buttons); a single-frame press has first == last.
    private readonly List<(uint start, uint end, int buttons)> _bootScript;

    // Repeated once the boot sequence is over: (period, offset in the period, buttons).
    private static readonly (int period, int offset, int buttons)[] GameplayPattern =
    {
        // a direction held 15 frames every 60, turning round in 240
        (240, 0,   Up),
        (240, 60,  Right),
        (240, 120, Down),
        (240, 180, Left),

        // sword / talk every 120 frames
        (120, 0, A),

        // the item menu every 300 frames
        (300, 0, Start),
    };

    private readonly uint _gameplayStartFrame;

    public AutoTest(bool enabledByDefault)
    {
        Enabled = enabledByDefault;
        _bootScript = BuildBootScript();
        _gameplayStartFrame = 0;
        foreach (var entry in _bootScript)
        {
            if (entry.end >= _gameplayStartFrame)
                _gameplayStartFrame = entry.end + 1;
        }
    }

    /// <summary>--autotest on the command line.</summary>
    public static AutoTest FromCommandLine()
    {
        bool requested = false;
        foreach (var arg in Environment.GetCommandLineArgs())
            if (string.Equals(arg, "--autotest", StringComparison.OrdinalIgnoreCase))
            {
                requested = true;
                break;
            }
        if (requested)
            Debug.WriteLine("[AutoTest] Activated via --autotest command line argument");
        return new AutoTest(requested);
    }

    // The attract screen skipped (181), file 1 chosen (300), the game started (330, 360 for a second prompt).
    private static List<(uint start, uint end, int buttons)> BuildBootScript() => new()
    {
        (181, 181, Start),
        (300, 300, Start),
        (330, 330, A),
        (360, 360, A),
    };

    /// <summary>The buttons to add to this frame's input, 0 for none.</summary>
    public int GetFrameInput()
    {
        if (!Enabled)
            return 0;

        uint frame = FrameCount;
        int buttons = 0;

        if (frame < _gameplayStartFrame)
        {
            foreach (var entry in _bootScript)
            {
                if (frame >= entry.start && frame <= entry.end)
                    buttons |= entry.buttons;
            }
        }
        else
        {
            uint gf = frame - _gameplayStartFrame;

            foreach (var pattern in GameplayPattern)
            {
                uint posInCycle = gf % (uint)pattern.period;

                // a direction is held 15 frames, a button pressed for one
                bool isDirection = (pattern.buttons & Directions) != 0;
                uint holdDuration = isDirection ? 15u : 1u;

                if (posInCycle >= (uint)pattern.offset && posInCycle < (uint)pattern.offset + holdDuration)
                    buttons |= pattern.buttons;
            }
        }

        if (buttons != 0)
            LogInput(frame, buttons);

        return buttons;
    }

    /// <summary>Once per game frame.</summary>
    public void Tick()
    {
        if (Enabled)
            FrameCount++;
    }

    /// <summary>On / off; turned on again, the boot sequence starts over.</summary>
    public void Toggle()
    {
        Enabled = !Enabled;
        if (Enabled)
            FrameCount = 0;

        Debug.WriteLine($"[AutoTest] {(Enabled ? "ENABLED" : "DISABLED")} at game frame {FrameCount}");
        GameLog.Log($"[AutoTest] {(Enabled ? "ENABLED" : "DISABLED")}");
    }

    private static void LogInput(uint frame, int buttons)
    {
        string msg = $"[AutoTest] F{frame}: inject {JoypadButtons.Names(buttons)} (0x{buttons:X3})";
        Debug.WriteLine(msg);
        GameLog.Log(msg);
    }

    /// <summary>While on: a magenta frame round the picture and an "AT" badge in its top left corner.</summary>
    public void DrawIndicator(SpriteBatch sb, Texture2D pixel, Rectangle picture, int scale)
    {
        if (!Enabled || pixel == null)
            return;
        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);

        var borderColor = new Color(255, 0, 255, 180);
        int border = Math.Max(2, scale);
        sb.Draw(pixel, new Rectangle(picture.X, picture.Y, picture.Width, border), borderColor);
        sb.Draw(pixel, new Rectangle(picture.X, picture.Y + picture.Height - border, picture.Width, border), borderColor);
        sb.Draw(pixel, new Rectangle(picture.X, picture.Y, border, picture.Height), borderColor);
        sb.Draw(pixel, new Rectangle(picture.X + picture.Width - border, picture.Y, border, picture.Height), borderColor);

        int badgeW = 8 * scale, badgeH = 4 * scale;
        var badgeFg = new Color(0, 255, 0, 255);
        sb.Draw(pixel, new Rectangle(picture.X + border, picture.Y + border, badgeW, badgeH), new Color(0, 0, 0, 200));

        // "A" and "T" in 3 x 3 blocks of `scale` pixels
        int px = scale;
        int bx = picture.X + border + px;
        int by = picture.Y + border + (badgeH - 3 * px) / 2;
        DrawGlyph(sb, pixel, bx, by, px, badgeFg, new bool[,] {
            { false, true, false },
            { true, true, true },
            { true, false, true }
        });
        DrawGlyph(sb, pixel, bx + 4 * px, by, px, badgeFg, new bool[,] {
            { true, true, true },
            { false, true, false },
            { false, true, false }
        });

        sb.End();
    }

    private static void DrawGlyph(SpriteBatch sb, Texture2D pixel, int x, int y, int pixelSize, Color color, bool[,] grid)
    {
        for (int r = 0; r < grid.GetLength(0); r++)
            for (int c = 0; c < grid.GetLength(1); c++)
                if (grid[r, c])
                    sb.Draw(pixel, new Rectangle(x + c * pixelSize, y + r * pixelSize, pixelSize, pixelSize), color);
    }
}
