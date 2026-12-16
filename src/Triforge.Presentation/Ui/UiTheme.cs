using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The engine's HD look, the Triforge look (docs/dev/ui-style.md): flat warm browns, a gold tab bar, orange accents,
/// Segoe UI (Content/Fonts) and the Triforge logo (Branding). Loaded once the graphics device exists; every HD screen
/// (the mods' loading, the options, the pause menu, the mods' pages and HD screens) draws with it.
/// </summary>
public static class UiTheme
{
    /// <summary>The background's top color (the gradient's).</summary>
    public static readonly Color Top = new(0x21, 0x19, 0x0F);
    /// <summary>The background's bottom color (the gradient's).</summary>
    public static readonly Color Bottom = new(0x21, 0x19, 0x0F);
    /// <summary>The theme's gold: titles, the selection, what matters.</summary>
    public static readonly Color Gold = new(0xF2, 0xA5, 0x2B);
    /// <summary>A darker gold (shadows, borders).</summary>
    public static readonly Color GoldDark = new(0xB2, 0x8C, 0x57);
    /// <summary>The theme's teal (a second accent).</summary>
    public static readonly Color Teal = new(0xD8, 0xD0, 0xC2);
    /// <summary>The text's color.</summary>
    public static readonly Color Text = new(0xFF, 0xFB, 0xE9);
    /// <summary>Dimmed text (help, what is off).</summary>
    public static readonly Color Dim = new(0xB7, 0xB0, 0x9D);
    /// <summary>Faint text (what cannot be chosen).</summary>
    public static readonly Color Faint = new(0x7A, 0x6E, 0x5C);
    /// <summary>Good, done, on.</summary>
    public static readonly Color Ok = new(0xC9, 0xE3, 0x8A);
    /// <summary>An error, a danger.</summary>
    public static readonly Color Bad = new(0xFF, 0x8A, 0x6A);
    /// <summary>A warning.</summary>
    public static readonly Color Warn = new(0xF6, 0xAC, 0x32);
    /// <summary>A panel's see-through fill.</summary>
    public static readonly Color Panel = new(0x23, 0x1B, 0x11);
    /// <summary>A panel's border.</summary>
    public static readonly Color PanelLine = new(0x3E, 0x31, 0x21);
    /// <summary>A bar's empty part (a gauge, a slider).</summary>
    public static readonly Color BarBack = new(0x1F, 0x19, 0x13);
    /// <summary>A selected line's text.</summary>
    public static readonly Color GoldLight = new(0xFF, 0xFF, 0xFF);
    /// <summary>A switch's track when it is on.</summary>
    public static readonly Color Switch = new(0x57, 0x41, 0x26);
    /// <summary>A switch's track when it is off.</summary>
    public static readonly Color SwitchOff = new(0x1F, 0x19, 0x13);
    /// <summary>The fill of a key cap of the control hints.</summary>
    public static readonly Color KeyCap = new(0x2E, 0x20, 0x0D);
    /// <summary>The frame of a key cap of the control hints.</summary>
    public static readonly Color KeyCapLine = new(0xAB, 0x8B, 0x5F);
    /// <summary>A selected line's see-through gold (premultiplied, as every color drawn).</summary>
    public static readonly Color Selection = new(0x5C, 0x46, 0x29);

    // The Triforge look (docs/dev/ui-style.md): the gold tab bar, the rows "label | value", the chosen one's ring.
    /// <summary>The options' tab bar.</summary>
    public static readonly Color Bar = new(0xB2, 0x8C, 0x57);
    /// <summary>The name of a tab that is not the open one, on the tab bar.</summary>
    public static readonly Color BarText = new(0x30, 0x16, 0x00);
    /// <summary>The open tab's fill on the tab bar.</summary>
    public static readonly Color TabOn = new(0x58, 0x3B, 0x1D);
    /// <summary>A row's fill (the options' lines, the pause menu's, the loading screen's steps).</summary>
    public static readonly Color Row = new(0x3B, 0x2E, 0x1F);
    /// <summary>The box of a row's value, and the empty part of the loading bar.</summary>
    public static readonly Color Value = new(0x1F, 0x19, 0x13);
    /// <summary>The chosen row's fill.</summary>
    public static readonly Color RowSel = new(0x5C, 0x46, 0x29);
    /// <summary>The fill of the case that is on, in a row of cases (the chosen row's is gold).</summary>
    public static readonly Color CaseOn = new(0x57, 0x41, 0x26);
    /// <summary>The text of the case that is on, in a row that is not the chosen one.</summary>
    public static readonly Color CaseOnText = new(0xFF, 0xF6, 0xDB);
    /// <summary>A section's heading in a list, and the small badges' text.</summary>
    public static readonly Color Section = new(0xF6, 0xAC, 0x32);
    /// <summary>The thin line beside a section's heading, and the separators of the help panel.</summary>
    public static readonly Color SectionLine = new(0x3F, 0x36, 0x2D);
    /// <summary>The outer ring around the chosen thing (<see cref="UiPainter.Ringed"/>).</summary>
    public static readonly Color RingColor = new(0xFF, 0xF5, 0xED);
    /// <summary>The dark ring just inside the outer one.</summary>
    public static readonly Color RingGap = new(0x1C, 0x19, 0x1C);
    /// <summary>The small arrows beside a value, in a row that is not the chosen one.</summary>
    public static readonly Color ArrowInk = new(0xA2, 0x9D, 0x85);
    /// <summary>Text on the chosen thing's gold.</summary>
    public static readonly Color ChosenText = new(0x1A, 0x13, 0x13);
    /// <summary>A scroll bar's thumb.</summary>
    public static readonly Color Scroll = new(0xDD, 0xB2, 0x73);
    /// <summary>A scroll bar's track.</summary>
    public static readonly Color ScrollTrack = new(0x14, 0x0D, 0x06);
    /// <summary>The help panel's title.</summary>
    public static readonly Color HelpTitle = new(0xD8, 0xD0, 0xC2);
    /// <summary>The help panel's text.</summary>
    public static readonly Color HelpText = new(0xD2, 0xCA, 0xBE);
    /// <summary>The small bar beside a note in the help panel.</summary>
    public static readonly Color NoteBar = new(0xBD, 0xA3, 0x73);

    internal static SpriteFont TextFont { get; private set; }
    internal static SpriteFont TitleFont { get; private set; }
    /// <summary>1 x 1 white, a soft round dot (glows, sparkles, icons), the logo (null if missing).</summary>
    internal static Texture2D Pixel { get; private set; }
    internal static Texture2D Dot { get; private set; }
    /// <summary>A crisp white disc and a ring (its border Ring's width of 64), for rounded shapes.</summary>
    internal static Texture2D Circle { get; private set; }
    internal static Texture2D Ring { get; private set; }
    internal const float RingWidth = 4f;
    internal static Texture2D Logo { get; private set; }
    internal static bool Ready => Pixel != null;

    internal static void Load(GraphicsDevice gd, ContentManager content)
    {
        if (Ready)
            return;
        TextFont = content.Load<SpriteFont>("Fonts/LoadingText");
        TitleFont = content.Load<SpriteFont>("Fonts/LoadingTitle");
        Pixel = new Texture2D(gd, 1, 1);
        Pixel.SetData(new[] { Color.White });
        Dot = MakeDot(gd, 64);
        Circle = MakeCircle(gd, 64, 0);
        Ring = MakeCircle(gd, 64, RingWidth);
        string logo = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Branding", "triforge_logo.png");
        if (File.Exists(logo))
            Logo = Premultiplied(Texture2D.FromFile(gd, logo));
    }

    // A crisp disc (ring > 0: only its border, that wide), its edge anti-aliased over one pixel (premultiplied).
    private static Texture2D MakeCircle(GraphicsDevice gd, int size, float ring)
    {
        var px = new Color[size * size];
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = MathF.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                float a = Math.Clamp(r - d, 0, 1);
                if (ring > 0)
                    a *= Math.Clamp(d - (r - ring) + 0.5f, 0, 1);
                px[y * size + x] = Color.White * a;
            }
        var t = new Texture2D(gd, size, size);
        t.SetData(px);
        return t;
    }

    // A soft round dot (white, premultiplied alpha).
    private static Texture2D MakeDot(GraphicsDevice gd, int size)
    {
        var px = new Color[size * size];
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = MathF.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r)) / r;
                px[y * size + x] = Color.White * Math.Clamp((1 - d) * 3, 0, 1);
            }
        var t = new Texture2D(gd, size, size);
        t.SetData(px);
        return t;
    }

    // Premultiplied, with its mipmaps (box filtered): drawn small in the menus, it stays smooth.
    private static Texture2D Premultiplied(Texture2D t)
    {
        int w = t.Width, h = t.Height;
        var px = new Color[w * h];
        t.GetData(px);
        var gd = t.GraphicsDevice;
        t.Dispose();
        for (int i = 0; i < px.Length; i++)
            px[i] = Color.FromNonPremultiplied(px[i].R, px[i].G, px[i].B, px[i].A);
        var m = new Texture2D(gd, w, h, true, SurfaceFormat.Color);
        m.SetData(0, null, px, 0, px.Length);
        for (int level = 1; level < m.LevelCount; level++)
        {
            int nw = Math.Max(1, w / 2), nh = Math.Max(1, h / 2);
            var next = new Color[nw * nh];
            for (int y = 0; y < nh; y++)
                for (int x = 0; x < nw; x++)
                {
                    int x0 = Math.Min(2 * x, w - 1), x1 = Math.Min(2 * x + 1, w - 1), y0 = Math.Min(2 * y, h - 1), y1 = Math.Min(2 * y + 1, h - 1);
                    Color a = px[y0 * w + x0], b = px[y0 * w + x1], c = px[y1 * w + x0], d = px[y1 * w + x1];
                    next[y * nw + x] = new Color((a.R + b.R + c.R + d.R + 2) / 4, (a.G + b.G + c.G + d.G + 2) / 4,
                                                 (a.B + b.B + c.B + d.B + 2) / 4, (a.A + b.A + c.A + d.A + 2) / 4);
                }
            m.SetData(level, null, next, 0, next.Length);
            (px, w, h) = (next, nw, nh);
        }
        return m;
    }
}
