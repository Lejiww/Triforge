using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.ZeldaGame;
using Triforge.Engine;

namespace Triforge.Presentation;

/// <summary>
/// FPS (pictures drawn per second) and UPS (game frames run per second) counters, and the time played on the game file,
/// shown in the window title or in the top-right corner of the picture (Config.ShowFps / ShowUps / ShowPlayTime = 1 / 2,
/// each on its own), the corner text in a small outlined pixel font.
/// </summary>
internal static class PerfCounter
{
    public const int TitleMode = 1, ScreenMode = 2;

    private static readonly Stopwatch s_clock = Stopwatch.StartNew();
    private static int s_draws, s_updates;
    private static double s_lastTick;
    public static int Fps { get; private set; }
    public static int Ups { get; private set; }
    /// <summary>The counters shown in a place (TitleMode / ScreenMode), e.g. "60 FPS 60 UPS"; empty if none.</summary>
    public static string Text(int where)
    {
        string t = "";
        if (FpsMode == where) t = $"{Fps} FPS";
        if (UpsMode == where) t += (t.Length != 0 ? " " : "") + $"{Ups} UPS";
        if (PlayTimeMode == where && PlayTime() is { } time) t += (t.Length != 0 ? " " : "") + time;
        return t;
    }

    private static Texture2D s_texture;
    private static string s_textureText;

    public static int FpsMode => GameHost.PortAdditions ? Config.Instance.ShowFps : 0;
    public static int UpsMode => GameHost.PortAdditions ? Config.Instance.ShowUps : 0;
    public static int PlayTimeMode => GameHost.PortAdditions ? Config.Instance.ShowPlayTime : 0;
    public static bool InTitle => FpsMode == TitleMode || UpsMode == TitleMode || PlayTimeMode == TitleMode;
    public static bool OnScreen => FpsMode == ScreenMode || UpsMode == ScreenMode || PlayTimeMode == ScreenMode && PlayTime() != null;

    // The game file's time played ("1:23:45", "+" when counted since after its start), null when none is played.
    private static string PlayTime()
    {
        var (frames, fromStart) = Engine.Achievements.AchievementBook.PlayTimeOf(Engine.Settings.SettingsStore.CurrentFile);
        return frames < 0 ? null : Engine.Achievements.AchievementBook.FormatTime(frames) + (fromStart ? "" : "+");
    }

    public static void OnUpdate() => s_updates++;
    public static void OnDraw() => s_draws++;

    /// <summary>Updates the per-second values; true once per second when they changed.</summary>
    public static bool Tick()
    {
        double now = s_clock.Elapsed.TotalSeconds;
        if (now - s_lastTick < 1)
            return false;
        double span = now - s_lastTick;
        Fps = (int)System.Math.Round(s_draws / span);
        Ups = (int)System.Math.Round(s_updates / span);
        s_draws = s_updates = 0;
        s_lastTick = now;
        return true;
    }

    /// <summary>Height of the corner text in game pixels (0 when not shown), so other overlays go below it.</summary>
    public static int ScreenHeight => OnScreen ? GlyphH + 2 : 0;

    public static void Draw(SpriteBatch batch, GraphicsDevice device, Rectangle picture, int snesWidth, int margin)
    {
        if (!OnScreen)
            return;
        string text = Text(ScreenMode);
        if (s_texture == null || s_textureText != text)
        {
            s_texture?.Dispose();
            s_texture = Build(device, text);
            s_textureText = text;
        }
        float px = (float)picture.Width / snesWidth;
        int x = picture.Right - (int)((margin + s_texture.Width) * px);
        int y = picture.Y + (int)(margin * px);
        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, null);
        batch.Draw(s_texture, new Rectangle(x, y, (int)(s_texture.Width * px), (int)(s_texture.Height * px)), Color.White);
        batch.End();
    }

    // 3x5 glyphs, one string of 15 bits (rows top to bottom).
    private const int GlyphW = 3, GlyphH = 5;
    private static string Glyph(char c) => c switch
    {
        '0' => "111101101101111", '1' => "010110010010111", '2' => "111001111100111", '3' => "111001111001111",
        '4' => "101101111001001", '5' => "111100111001111", '6' => "111100111101111", '7' => "111001001010010",
        '8' => "111101111101111", '9' => "111101111001111", 'F' => "111100110100100", 'P' => "111101111100100",
        'S' => "011100010001110", 'U' => "101101101101111", ':' => "000010000010000", '+' => "000010111010000",
        _ => "000000000000000",
    };

    // White text with a 1-pixel black outline, like the HUD numbers.
    private static Texture2D Build(GraphicsDevice device, string text)
    {
        int w = text.Length * (GlyphW + 1) - 1 + 2, h = GlyphH + 2;
        var fill = new bool[w * h];
        for (int i = 0; i < text.Length; i++)
        {
            string g = Glyph(text[i]);
            for (int gy = 0; gy < GlyphH; gy++)
                for (int gx = 0; gx < GlyphW; gx++)
                    if (g[gy * GlyphW + gx] == '1')
                        fill[(gy + 1) * w + 1 + i * (GlyphW + 1) + gx] = true;
        }
        var px = new Color[w * h];
        var white = new Color(248, 248, 248);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (fill[y * w + x]) { px[y * w + x] = white; continue; }
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx >= 0 && ny >= 0 && nx < w && ny < h && fill[ny * w + nx])
                            px[y * w + x] = Color.Black;
                    }
            }
        var tex = new Texture2D(device, w, h, false, SurfaceFormat.Color);
        tex.SetData(px);
        return tex;
    }
}
