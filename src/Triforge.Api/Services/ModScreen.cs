using System;
using Microsoft.Xna.Framework;
using Triforge.Engine;

namespace Triforge.Api;

/// <summary>
/// A mod's own screen (settings, a choice, a shop...), opened from the MODS tab of the options menus or by
/// <see cref="ModScreens.Open(ModScreen)"/>. The game pauses while it is open. It is drawn in game pixels over the dimmed
/// game picture with the game's letters and boxes. Close it with <see cref="Close"/> (B usually).
/// </summary>
public abstract class ModScreen
{
    /// <summary>The screen asked to close (<see cref="Close"/>).</summary>
    public bool IsClosed { get; private set; }

    /// <summary>Closes the screen; the game goes on.</summary>
    public void Close() => IsClosed = true;

    /// <summary>Called 60 times per second while open: react to the buttons.</summary>
    public abstract void Update(ScreenInput input);

    /// <summary>Draws the screen (the canvas starts transparent each time: the dimmed game shows through).</summary>
    public abstract void Draw(Canvas canvas);

    /// <summary>Called once when the screen closes.</summary>
    public virtual void OnClose() { }

    /// <summary>
    /// The game goes on under the screen (its frames run, its music plays) instead of pausing; the player's buttons
    /// reach only the screen, the game reads none. For a screen over a running scene (a title, a lobby).
    /// </summary>
    public virtual bool RunsGame => false;

    /// <summary>The game's picture is dimmed under the screen (by default when the game is paused under it).</summary>
    public virtual bool DimsGame => !RunsGame;
}

/// <summary>Buttons for a mod screen (keyboard and controller, as mapped for the game).</summary>
public sealed class ScreenInput
{
    internal ScreenInput() { }

    /// <summary>The buttons held this frame.</summary>
    public Buttons Held { get; internal set; }
    /// <summary>The buttons pressed this frame (held now, not before).</summary>
    public Buttons Pressed { get; internal set; }
    /// <summary>Updates since the screen opened (one a picture: their pace follows the display).</summary>
    public int Frame { get; internal set; }
    /// <summary>Seconds since the screen opened (real time: animations at the same pace whatever the display).</summary>
    public double Seconds { get; internal set; }

    /// <summary>A button was pressed this frame, or repeats while held.</summary>
    public bool IsPressed(Buttons b) => (Pressed & b) != 0;
    /// <summary>Pressed now, or held long enough to repeat (for moving in lists).</summary>
    public bool IsRepeated(Buttons b) => (Pressed & b) != 0 || (Held & b) != 0 && RepeatTick;
    internal bool RepeatTick;
}

/// <summary>
/// What a mod screen draws on: the size of the game picture in game pixels (256 or wider x 224 or 240).
/// Text uses the game's 8x8 letters (A-Z, 0-9, '.', other characters are left blank).
/// </summary>
public sealed class Canvas
{
    /// <summary>Its width, pixels.</summary>
    public int Width { get; }
    /// <summary>Its height, pixels.</summary>
    public int Height { get; }
    internal readonly Color[] Pixels;

    /// <summary>Ready colors to draw on a canvas with.</summary>
    public static readonly Color White = new(248, 248, 248), Black = new(0, 0, 0), Gold = new(232, 200, 128),
        Grey = new(104, 104, 112), Green = new(32, 192, 40), Red = new(192, 0, 0);

    internal Canvas(int width, int height)
    {
        Width = width;
        Height = height;
        Pixels = new Color[width * height];
    }

    internal void Clear() => Array.Clear(Pixels);

    /// <summary>Sets one pixel.</summary>
    public void SetPixel(int x, int y, Color c)
    {
        if ((uint)x < (uint)Width && (uint)y < (uint)Height)
            Pixels[y * Width + x] = c;
    }

    /// <summary>Fills a rectangle with a color.</summary>
    public void FillRect(int x, int y, int w, int h, Color c)
    {
        int x0 = Math.Max(0, x), y0 = Math.Max(0, y), x1 = Math.Min(Width, x + w), y1 = Math.Min(Height, y + h);
        for (int yy = y0; yy < y1; yy++)
            Array.Fill(Pixels, c, yy * Width + x0, Math.Max(0, x1 - x0));
    }

    /// <summary>A box like the item menu's (frame and black inside), in 8x8 tiles; x, y in pixels.</summary>
    public void DrawBox(int x, int y, int tilesWide, int tilesHigh, Color frame)
    {
        if (x < 0 || y < 0 || x + tilesWide * 8 > Width || y + tilesHigh * 8 > Height)
            return;
        GameFont.DrawBox(Pixels, Width, x, y, tilesWide, tilesHigh, new[] { Color.Transparent, frame, White, Black });
    }

    /// <summary>Text in the game's letters (8 pixels per character), on a black background.</summary>
    public void DrawText(int x, int y, string text, Color color)
    {
        var pal = new[] { Color.Transparent, Black, color, Black };
        foreach (char ch in text ?? "")
        {
            if (x >= 0 && y >= 0 && x + 8 <= Width && y + 8 <= Height)
                GameFont.DrawChar(Pixels, Width, x, y, ch, pal);
            x += 8;
        }
    }

    /// <summary>
    /// Text cut into lines of at most <paramref name="maxChars"/> characters, <paramref name="lineHeight"/> pixels
    /// apart; returns the lines used.
    /// </summary>
    public int DrawWrappedText(int x, int y, string text, Color color, int maxChars, int maxLines = int.MaxValue, int lineHeight = 10)
    {
        int lines = 0;
        string line = "";
        foreach (string word in (text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Length != 0 && line.Length + 1 + word.Length > maxChars)
            {
                if (lines >= maxLines) return lines;
                DrawText(x, y + lines++ * lineHeight, line, color);
                line = "";
            }
            line = line.Length == 0 ? word : line + " " + word;
        }
        if (line.Length != 0 && lines < maxLines)
            DrawText(x, y + lines++ * lineHeight, line, color);
        return lines;
    }

    /// <summary>A frame of a picture, its top left at x, y, enlarged <paramref name="scale"/> times.</summary>
    public void DrawImage(ModImage image, int frame, int x, int y, int scale = 1, bool flipX = false)
    {
        if (image == null)
            return;
        image.FrameOrigin(frame, out int sx, out int sy);
        DrawPixels(image.FrameWidth, image.FrameHeight, (px, py) => image.GetPixel(sx + px, sy + py), x, y, scale, flipX);
    }

    /// <summary>Any RGBA pixels (0xAABBGGRR, alpha under 128 not drawn), enlarged <paramref name="scale"/> times.</summary>
    public void DrawPixels(int w, int h, Func<int, int, uint> pixel, int x, int y, int scale = 1, bool flipX = false)
    {
        for (int py = 0; py < h; py++)
            for (int px = 0; px < w; px++)
            {
                uint c = pixel(flipX ? w - 1 - px : px, py);
                if ((c >> 24) < 128)
                    continue;
                var col = new Color(c) { A = 255 };
                for (int dy = 0; dy < scale; dy++)
                    for (int dx = 0; dx < scale; dx++)
                        SetPixel(x + px * scale + dx, y + py * scale + dy, col);
            }
    }
}
