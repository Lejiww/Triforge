using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Ui;

namespace Triforge.Api;

/// <summary>A notification card shown by <see cref="UiLayer.Notifications"/>: change its text or bump it while it is shown.</summary>
public sealed class Notification
{
    internal Notification() { }

    internal ModImage Image;
    internal int Frame, Time, Age, BumpTime;
    internal Color Color;
    internal bool Big;
    /// <summary>What it is about (a card shown again with the same key is found by <see cref="Notifications.Find"/>).</summary>
    public string Key { get; internal set; }
    /// <summary>Its first line.</summary>
    public string Title { get; set; }
    /// <summary>A smaller second line (null: none).</summary>
    public string Subtitle { get; set; }
    /// <summary>How many times it was bumped (1 when shown): for "+N" lines.</summary>
    public int Count { get; internal set; } = 1;

    /// <summary>Shown again: its time starts over, its icon swells a little, <see cref="Count"/> goes up.</summary>
    public void Bump()
    {
        Count++;
        Time = Notifications.Life;
        BumpTime = 10;
    }
}

/// <summary>
/// Notifications, in HD at the right edge of the game's picture under the hearts: an icon, a title in
/// its color and an optional second line. Each card slides in, stays 3 seconds, fades; 4 at most, the newest on top;
/// they wait under a text box or a menu. (Extended+'s pick-ups, the Randomizer's keys...)
/// </summary>
public sealed partial class Notifications
{
    /// <summary>The one Notifications (<c>Game</c> gives it).</summary>
    internal static readonly Notifications Instance = new();

    private Notifications() { }

    internal const int Life = 180, Max = 4;
    private readonly List<Notification> s_cards = new();
    private bool s_hooked;

    /// <summary>Where the cards shown end, down the screen (HD pixels; 0: none shown, or the player has them elsewhere): what a mod draws at the right edge can go under them.</summary>
    public float Bottom { get; private set; }

    /// <summary>
    /// Shows a card: <paramref name="image"/>'s frame <paramref name="frame"/> as its icon (null: none), the title in
    /// <paramref name="rgba"/> (0xAABBGGRR), <paramref name="big"/> a glow around it (great news).
    /// </summary>
    public Notification Show(ModImage image, int frame, string title, string sub = null, uint rgba = 0xff4ec8f0, bool big = false, string key = null)
    {
        Hook();
        var c = new Notification
        {
            Image = image, Frame = frame, Title = title, Subtitle = sub, Key = key, Big = big, Time = Life,
            Color = new Color((int)(rgba & 0xff), (int)(rgba >> 8 & 0xff), (int)(rgba >> 16 & 0xff)),
        };
        s_cards.Insert(0, c);
        if (s_cards.Count > Max)
            s_cards.RemoveAt(Max);
        return c;
    }

    /// <summary>The card with that key still shown, else null.</summary>
    public Notification Find(string key) => key == null ? null : s_cards.FirstOrDefault(c => c.Key == key);

    /// <summary>Every card taken away (a game file left).</summary>
    public void Clear() => s_cards.Clear();

    private void Hook()
    {
        if (s_hooked)
            return;
        s_hooked = true;
        HudDrawings.Instance.Add("Notifications", EngineTexts.HudNotifications.Text, Draw);
        EventHub.Instance.Frame.Ended.Subscribe(_ => Update());
    }

    // each game frame: the cards' time runs, not under a text box or a menu
    private void Update()
    {
        if (WorldRegistry.Instance.Module == GameModule.Interface)
            return;
        for (int i = s_cards.Count - 1; i >= 0; i--)
        {
            var c = s_cards[i];
            c.Age++;
            if (c.BumpTime > 0)
                c.BumpTime--;
            if (--c.Time <= 0)
                s_cards.RemoveAt(i);
        }
    }

    // the game's modules that show its HUD (the cards go with it)
    private bool HudShown => WorldRegistry.Instance.Module is GameModule.PreDungeon or GameModule.Dungeon or GameModule.PreOverworld
        or GameModule.Overworld or GameModule.PreOverworldSpecial or GameModule.OverworldSpecial
        or GameModule.SpotlightClose or GameModule.SpotlightOpen or GameModule.HoleToDungeon or GameModule.GameOver
        or GameModule.BossVictoryPendant or GameModule.MirrorWarp or GameModule.BossVictoryCrystal;

    private void Draw(UiPainter p)
    {
        Bottom = 0;
        if (s_cards.Count == 0 || !HudShown)
            return;
        float s = p.S, right = p.GameView.Right - 10 * s, y = p.GamePoint(0, 46).Y;
        // a narrow picture (4:3, a phone's): the card of an achievement reaches these; they go down under it as it comes, and back
        var ach = AchievementToast.Place;
        if (!ach.IsEmpty && right - 310 * s < ach.Right + 8 * s)
            y = p.UnderAchievement(y);
        foreach (var c in s_cards.ToArray())
        {
            float two = 18 * s + p.LineHeight(UiTextSize.Normal) + p.LineHeight(UiTextSize.Small);
            float w = 310 * s, h = c.Subtitle != null ? two : Math.Max(44 * s, 16 * s + p.LineHeight(UiTextSize.Normal)) + (c.Big ? 10 * s : 0);
            // a title alone too long for its card: on two lines, smaller
            bool folded = c.Subtitle == null && p.Measure(c.Title, UiTextSize.Normal).X > w - 16 * s - h;
            if (folded) h = Math.Max(h, 16 * s + 2 * p.LineHeight(UiTextSize.Small));
            // its second line too long: on two lines as well, three at most, the picture beside it no larger
            float art = h - 14 * s;
            int lines = c.Subtitle == null ? 1 : Math.Max(1, p.Wrap(c.Subtitle, w - 30 * s - (c.Image != null ? art : -8 * s), UiTextSize.Small, 3).Count);
            h += (lines - 1) * p.LineHeight(UiTextSize.Small);
            float slide = 1 - MathF.Pow(1 - Math.Min(1f, c.Age / 12f), 3);   // eased in from the right
            p.Alpha = Math.Min(1f, c.Time / 24f);
            var r = new Rectangle((int)(right - w + (1 - slide) * (w + 20 * s)), (int)y, (int)w, (int)h);
            if (c.Big)
                p.Glow(r.Center.ToVector2(), w * 0.6f, h * 0.9f, c.Color * 0.25f);
            p.Panel(r, c.Color);
            float tx = r.X + 12 * s;
            if (c.Image != null)
            {
                float icon = art * (1 + c.BumpTime * 0.02f), iy = r.Y + (h - icon) / 2;
                p.Image(c.Image, c.Frame, new Rectangle((int)tx, (int)iy, (int)icon, (int)icon));
                tx = r.X + 20 * s + art;
            }
            float tw = r.Right - tx - 10 * s;
            if (folded)
                p.Paragraph(c.Title, tx, r.Y + (h - p.Wrap(c.Title, tw, UiTextSize.Small, 2).Count * p.LineHeight(UiTextSize.Small)) / 2, tw, c.Color, UiTextSize.Small, 2);
            else if (c.Subtitle == null)
                p.Text(p.Ellipsis(c.Title, tw, UiTextSize.Normal), tx, r.Y + (h - p.LineHeight(UiTextSize.Normal)) / 2, c.Color, UiTextSize.Normal);
            else
            {
                var size = p.Measure(c.Title, UiTextSize.Normal).X > tw ? UiTextSize.Small : UiTextSize.Normal;   // too long: smaller, not cut
                p.Text(p.Ellipsis(c.Title, tw, size), tx, r.Y + 8 * s + (p.LineHeight(UiTextSize.Normal) - p.LineHeight(size)) / 2, c.Color, size);
                float sy = r.Y + 10 * s + p.LineHeight(UiTextSize.Normal);
                if (lines > 1) p.Paragraph(c.Subtitle, tx, sy, tw, UiTheme.Dim, UiTextSize.Small, 3);
                else p.Text(p.Ellipsis(c.Subtitle, tw, UiTextSize.Small), tx, sy, UiTheme.Dim, UiTextSize.Small);
            }
            y += (h + 6 * s) * Math.Min(1f, 0.3f + slide);
        }
        Bottom = p.Moved ? 0 : y;
        p.Alpha = 1f;
    }
}
