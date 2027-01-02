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

    /// <summary>
    /// It opens during a replay too: a screen for the one who watches it. False (by default): what opened it while the game was
    /// recorded opens it again as the replay plays, but it is not shown and closes at once (<see cref="OnClose"/>), nobody being
    /// there to answer; what was chosen on it comes with the recording.
    /// </summary>
    public virtual bool OpensInReplays => false;

    /// <summary>
    /// The system's pointer shows while this screen is open. False (by default): as in the game, where it shows only when a mod asks for it
    /// (<see cref="GameMouse.ShowsPointer"/>); a screen that draws its own leaves it so.
    /// </summary>
    public virtual bool ShowsPointer => Game.Mouse.ShowsPointer;

    /// <summary>
    /// The screen is being written on: the keys that write (letters, figures, signs, the space bar, Backspace) give only <see cref="ScreenInput.Text"/>, no buttons,
    /// whatever the player bound to them, and none of the game's own keys works. The arrows are always the directions then and Enter is Start; Escape closes
    /// the screen, as ever. Asked at each update: true only while a field is filled in.
    /// </summary>
    public virtual bool TakesKeyboard => false;
}

/// <summary>
/// What the player does on a mod's screen: the buttons (keyboard and controller, as mapped for the game), the mouse or a finger, and what is typed.
/// <code>
/// class Sign : ModScreen      // a field to write in, and a button that is clicked
/// {
///     private string _text = "";
///     private bool _over;
///     public override bool ShowsPointer =&gt; true;
///     public override bool TakesKeyboard =&gt; true;
///
///     public override void Update(ScreenInput input)
///     {
///         foreach (char c in input.Text)
///             _text = c != '\b' ? _text + c : _text.Length &gt; 0 ? _text[..^1] : _text;
///         _over = input.PointerIsOver &amp;&amp; input.PointerX is &gt;= 40 and &lt; 88 &amp;&amp; input.PointerY is &gt;= 80 and &lt; 96;
///         if (_over &amp;&amp; input.Left.IsPressed || input.IsPressed(Buttons.Start))
///             Close();
///     }
///
///     public override void Draw(Canvas canvas)
///     {
///         canvas.DrawText(40, 56, _text, Canvas.White);
///         canvas.DrawText(40, 84, "DONE", _over ? Canvas.Gold : Canvas.Grey);
///     }
/// }
/// </code>
/// </summary>
public sealed class ScreenInput
{
    internal ScreenInput() { }

    /// <summary>Where the mouse points, or the finger that is down, x: pixels of the <see cref="Canvas"/> from its left, by parts of a pixel. Off the picture
    /// it goes on past its sides.</summary>
    public float PointerX { get; internal set; }
    /// <summary>Where the mouse points, or the finger that is down, y: pixels of the <see cref="Canvas"/> from its top.</summary>
    public float PointerY { get; internal set; }
    /// <summary>It is over the picture, and the game's window is in front.</summary>
    public bool PointerIsOver { get; internal set; }
    /// <summary>It moved since the update before: the player points, and does not choose with the buttons.</summary>
    public bool PointerMoved { get; internal set; }
    /// <summary>The mouse's left button, or the finger. One that was down as the screen opened counts once it was let go.</summary>
    public GameMouseButton Left { get; } = new();
    /// <summary>The mouse's right button.</summary>
    public GameMouseButton Right { get; } = new();
    /// <summary>The mouse's middle button (the wheel pressed).</summary>
    public GameMouseButton Middle { get; } = new();
    /// <summary>The steps the wheel was turned since the update before: above 0 away from the player, below 0 toward them.</summary>
    public int Wheel { get; internal set; }
    /// <summary>The characters typed since the update before, as the system's keyboard gives them (capitals, accents); Backspace is '\b', no other key that
    /// writes nothing is in it. Usually empty. <see cref="ModScreen.TakesKeyboard"/> keeps the letters from being buttons too.</summary>
    public string Text { get; internal set; } = "";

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
