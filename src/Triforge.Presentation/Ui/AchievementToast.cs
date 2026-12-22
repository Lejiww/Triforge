using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Triforge.Engine.Achievements;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The card of an achievement unlocked, in HD at the top of the game's picture, under its HUD: its icon, "Achievement unlocked" and
/// its name. One at a time, each 4 seconds; they wait while a text box or the game's menu is open. With or without
/// mods (the game's own set). A game file opened with achievements already done shows one card with their count.
/// </summary>
internal static class AchievementToast
{
    private const double Life = 4.0, Slide = 0.35;

    private sealed record Card(Achievement A, int Count);
    private static readonly Queue<Card> s_queue = new();
    private static Card s_card;
    private static double s_age;
    private static readonly Stopwatch s_clock = new();
    private static bool s_installed;
    private static UnlockSound s_sound;   // the card's sound, until it could play (its channel free)
    private static int s_soundTries;

    /// <summary>Where the card stands in this picture (its place once down), empty when none is shown: the mods' cards make room for it.</summary>
    internal static Rectangle Place { get; private set; }

    /// <summary>How much of the card is there, 0 to 1: it comes, then goes.</summary>
    internal static float Presence { get; private set; }

    /// <summary>At start: the cards follow the achievements unlocked.</summary>
    public static void Install()
    {
        if (s_installed)
            return;
        s_installed = true;
        if (Triforge.LaunchArgs.Has("TF_NOTOASTS"))
            return;   // (a trailer's recording: the picture without the cards)
        AchievementBook.Unlocked += (a, quiet) => { if (!quiet) lock (s_queue) s_queue.Enqueue(new Card(a, 0)); };
        AchievementBook.FoundDone += n => { lock (s_queue) s_queue.Enqueue(new Card(null, n)); };
        UiScreens.AddHud(Draw);
    }

    private static void Draw(UiPainter p)
    {
        double dt = Math.Min(s_clock.Elapsed.TotalSeconds, 0.1);   // (no time passes while the picture is not drawn: a screen open)
        s_clock.Restart();
        Place = Rectangle.Empty;
        Presence = 0;
        if (s_card == null)
        {
            lock (s_queue)
                if (s_queue.Count == 0)
                    return;
                else
                    s_card = s_queue.Dequeue();
            s_age = 0;
            s_sound = AchievementBook.SoundOf(s_card.A);
            s_soundTries = 0;
        }
        // its sound as it shows (not while it waits behind a text box or the menu); a game's effect waits for its
        // channel to be free, a few frames at most
        if (s_sound != null && Ram.main_module_index != 0x0e)
        {
            if (s_sound.Play() || ++s_soundTries > 30)
                s_sound = null;
        }
        if (Ram.main_module_index != 0x0e)   // a text box or the game's menu: the card waits
            s_age += dt;
        if (s_age >= Life)
        {
            s_card = null;
            return;
        }

        float S = p.S;
        var view = p.GameView.Width > 0 ? p.GameView : new Rectangle(0, 0, p.Width, p.Height);
        string head = s_card.A != null ? EngineTexts.AchUnlocked : EngineTexts.AchFoundTitle;
        string name = s_card.A != null ? s_card.A.Name : EngineTexts.AchFoundText.Format(s_card.Count);
        float iconS = 46 * S, pad = 14 * S;
        float textW = Math.Max(p.Measure(head, UiTextSize.Small).X, p.Measure(name, UiTextSize.Normal).X);
        float w = Math.Min(pad * 3 + iconS + textW + 8 * S, view.Width - 20 * S), h = iconS + pad * 2;
        // slides down a little and fades in, then back
        double t = Math.Min(s_age / Slide, (Life - s_age) / Slide);
        float k = (float)Math.Clamp(t, 0, 1);
        k = 1 - (1 - k) * (1 - k);
        float top = view.Y + view.Height * 0.2f;   // under the game's HUD (its hearts, rupees and items: the top fifth)
        var box = new Rectangle((int)(view.X + (view.Width - w) / 2), (int)(top - (1 - k) * 24 * S), (int)w, (int)h);
        Place = new Rectangle(box.X, (int)top, box.Width, box.Height);
        Presence = k;
        float keep = p.Alpha;
        p.Alpha = keep * k;
        p.Glow(box.Center.ToVector2(), w * 0.7f, h * 1.1f, UiTheme.Gold * 0.18f);
        p.Fill(box, new Color(14, 11, 30) * 0.94f);
        p.Frame(box, UiTheme.Gold, Math.Max(1, (int)(2 * S)));
        var icon = new Rectangle((int)(box.X + pad), (int)(box.Y + pad), (int)iconS, (int)iconS);
        if (s_card.A != null)
            AchievementArt.Icon(p, icon, s_card.A);
        else
            AchievementArt.Triforce(p, icon, UiTheme.Gold);
        float tx = icon.Right + pad;
        p.Text(head, tx, box.Y + pad - 2 * S, UiTheme.Gold, UiTextSize.Small);
        p.Text(p.Ellipsis(name, box.Right - pad - tx, UiTextSize.Normal), tx, box.Y + pad + p.LineHeight(UiTextSize.Small), UiTheme.Text);
        p.Alpha = keep;
    }
}
