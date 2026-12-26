using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.ZeldaGame;
using Triforge.Engine;

namespace Triforge.Presentation;

/// <summary>
/// Overlay in the top-right corner of the picture: fast-forward arrows with the speed while the game runs faster
/// (turbo key or Game speed x2), a crossed-out note when the music is off and a crossed-out speaker when the sound
/// effects are off. 16x16 pixel art drawn at the game's pixel size, with the SNES HUD
/// look (white / grey fill, red bar, black outline).
/// </summary>
internal static class AudioIcons
{
    public const int Margin = 4;
    private const int Size = 16, Gap = 2;

    private static readonly string[] kSpeaker =
    {
        "................",
        "................",
        ".......W........",
        "......WW....W...",
        ".....WWW.....W..",
        "..WWWWWW..W...W.",
        "..WWWWWW...W..W.",
        "..WWWWWW...W..W.",
        "..GGGGGG...W..W.",
        "..GGGGGG..W...W.",
        ".....GGG.....W..",
        "......GG....W...",
        ".......G........",
        "................",
        "................",
        "................",
    };

    private static readonly string[] kNote =
    {
        "................",
        "................",
        ".....WWWWWWWW...",
        ".....WWWWWWWW...",
        ".....W......W...",
        ".....W......W...",
        ".....W......W...",
        ".....W......W...",
        ".....W......W...",
        "..GWWW...GWWW...",
        ".GWWWW..GWWWW...",
        ".GGWWW..GGWWW...",
        "..GGG....GGG....",
        "................",
        "................",
        "................",
    };

    private static Texture2D s_speaker, s_note;

    /// <summary>The height taken in the corner by what was drawn last, in game pixels (0: nothing).</summary>
    public static int Height { get; private set; }

    /// <summary>The box of the window the signs drawn now would take, in that corner; empty: none.</summary>
    private static Rectangle Box(Rectangle picture, int snesWidth, int top, int speed)
    {
        int signs = (speed > 1 ? 1 : 0) + (Config.Instance.SoundEffects ? 0 : 1) + (Config.Instance.Music ? 0 : 1);
        float px = (float)picture.Width / snesWidth;
        int width = (int)((signs * (Size + Gap) - Gap) * px);
        return new Rectangle(picture.Right - (int)(Margin * px) - width, picture.Y + (int)((Margin + top) * px), width, (int)(Size * px));
    }

    /// <param name="top">game pixels taken at the top of the corner by another overlay (FPS counter)</param>
    public static void Draw(SpriteBatch batch, GraphicsDevice device, Rectangle picture, int snesWidth, int top = 0, int speed = 1)
    {
        Height = 0;
        if (!GameHost.PortAdditions)
            return;
        var cfg = Config.Instance;
        if (cfg.Music && cfg.SoundEffects && speed <= 1)
            return;
        // (under the hearts where the player has them in that corner)
        int down = Ui.HudPlaces.UnderPieces(Box(picture, snesWidth, top, speed));
        top += down;
        Height = down + Size + Gap;
        s_speaker ??= Build(device, kSpeaker);
        s_note ??= Build(device, kNote);

        float px = (float)picture.Width / snesWidth;   // size of one game pixel on screen
        int size = (int)(Size * px);
        int x = picture.Right - (int)((Margin + Size) * px);
        int y = picture.Y + (int)((Margin + top) * px);
        batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, null);
        if (speed > 1)
        {
            if (!s_speed.TryGetValue(speed, out var tex))
                s_speed[speed] = tex = BuildSpeed(device, speed);
            batch.Draw(tex, new Rectangle(x, y, size, size), Color.White);
            x -= (int)((Size + Gap) * px);
        }
        if (!cfg.SoundEffects)
        {
            batch.Draw(s_speaker, new Rectangle(x, y, size, size), Color.White);
            x -= (int)((Size + Gap) * px);
        }
        if (!cfg.Music)
            batch.Draw(s_note, new Rectangle(x, y, size, size), Color.White);
        batch.End();
    }

    private static readonly System.Collections.Generic.Dictionary<int, Texture2D> s_speed = new();

    // Fast-forward arrows in gold with the speed ("x2", "x4", "x8") under them, black outline.
    private static Texture2D BuildSpeed(GraphicsDevice device, int speed)
    {
        var gold = new Color(232, 200, 128);
        var white = new Color(248, 248, 248);
        var px = new Color[Size * Size];
        int[] width = { 1, 2, 3, 4, 5, 4, 3, 2, 1 };
        for (int r = 0; r < width.Length; r++)
            for (int i = 0; i < width[r]; i++)
            {
                px[(1 + r) * Size + 2 + i] = gold;
                px[(1 + r) * Size + 8 + i] = gold;
            }
        string[] x = { "101", "101", "010", "101", "101" };
        string[] d = speed switch
        {
            2 => new[] { "111", "001", "111", "100", "111" },
            4 => new[] { "101", "101", "111", "001", "001" },
            _ => new[] { "111", "101", "111", "101", "111" },
        };
        for (int r = 0; r < 5; r++)
            for (int c = 0; c < 3; c++)
            {
                if (x[r][c] == '1') px[(11 + r) * Size + 5 + c] = white;
                if (d[r][c] == '1') px[(11 + r) * Size + 9 + c] = white;
            }
        return Outline(device, px);
    }

    // Icon + red diagonal bar, then a 1-pixel black outline around everything.
    private static Texture2D Build(GraphicsDevice device, string[] art)
    {
        var white = new Color(248, 248, 248);
        var grey = new Color(160, 168, 192);
        var red = new Color(232, 40, 32);
        var darkRed = new Color(160, 16, 16);
        var px = new Color[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                px[y * Size + x] = art[y][x] switch { 'W' => white, 'G' => grey, _ => Color.Transparent };
        for (int i = 1; i < Size - 2; i++)
        {
            px[i * Size + i + 1] = red;           // bar from the top-left to the bottom-right corner
            px[(i + 1) * Size + i + 1] = darkRed; // lower edge, darker like the HUD's shaded tiles
        }
        return Outline(device, px);
    }

    private static Texture2D Outline(GraphicsDevice device, Color[] px)
    {
        var outlined = (Color[])px.Clone();
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                if (px[y * Size + x].A != 0)
                    continue;
                bool edge = false;
                for (int dy = -1; dy <= 1 && !edge; dy++)
                    for (int dx = -1; dx <= 1 && !edge; dx++)
                    {
                        int nx = x + dx, ny = y + dy;
                        edge = nx >= 0 && ny >= 0 && nx < Size && ny < Size && px[ny * Size + nx].A != 0;
                    }
                if (edge)
                    outlined[y * Size + x] = Color.Black;
            }
        var tex = new Texture2D(device, Size, Size, false, SurfaceFormat.Color);
        tex.SetData(outlined);
        return tex;
    }
}
