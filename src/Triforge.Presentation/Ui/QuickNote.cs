using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;

namespace Triforge.Presentation.Ui;

/// <summary>
/// One short line at the bottom of the game's picture for two seconds: what a shortcut just did (a state saved or loaded, a
/// picture taken), that nothing else shows. A new one takes the place of the last.
/// </summary>
internal static class QuickNote
{
    private const double Life = 2.0, Fade = 0.2;
    private static string s_text;
    private static readonly Stopwatch s_clock = new();
    private static bool s_installed;

    /// <summary>At start: the line is drawn over the game.</summary>
    public static void Install()
    {
        if (s_installed)
            return;
        s_installed = true;
        UiScreens.AddHud(Draw);
    }

    public static void Show(string text)
    {
        s_text = text;
        s_clock.Restart();
    }

    /// <summary>Gone at once: a picture is taken now, of the game and not of this line.</summary>
    public static void Hide() => s_text = null;

    private static void Draw(UiPainter p)
    {
        if (s_text == null)
            return;
        double age = s_clock.Elapsed.TotalSeconds;
        if (age >= Life)
        {
            s_text = null;
            return;
        }
        float S = p.S, keep = p.Alpha;
        var view = p.GameView.Width > 0 ? p.GameView : new Rectangle(0, 0, p.Width, p.Height);
        string text = p.Ellipsis(s_text, view.Width - 60 * S, UiTextSize.Normal);
        float w = p.Measure(text, UiTextSize.Normal).X + 32 * S, h = p.LineHeight(UiTextSize.Normal) + 14 * S;
        var box = new Rectangle((int)(view.X + (view.Width - w) / 2), (int)(view.Bottom - h - 18 * S), (int)w, (int)h);
        p.Alpha = keep * (float)Math.Clamp(Math.Min(age / Fade, (Life - age) / Fade), 0, 1);
        p.Fill(box, new Color(14, 11, 30) * 0.9f);
        p.Frame(box, UiTheme.Gold, Math.Max(1, (int)(2 * S)));
        p.TextCentered(text, box.Center.X, box.Y + 7 * S, UiTheme.Text);
        p.Alpha = keep;
    }
}
