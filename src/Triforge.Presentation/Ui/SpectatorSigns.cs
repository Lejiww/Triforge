using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Engine.Play;
using Triforge.Presentation.Input;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// Over the view of a player who is out of the game and watches the others (<see cref="Partners.IsSpectator"/>): whom they see, in that one's color, and
/// what their buttons do, as their own controller shows them. All the players in one picture: a line at its foot for each one who watches.
/// </summary>
internal static class SpectatorSigns
{
    private static bool s_installed;

    public static void Install()
    {
        if (s_installed)
            return;
        s_installed = true;
        UiScreens.AddHud(Draw, isFixed: true);   // (it goes with a view)
    }

    private static void Draw(UiPainter p)
    {
        if (!Partners.On || !ExtZoom.ShowsWorld || Partners.SpectatorsLeftAlone)
            return;
        var view = p.GameView.Width > 0 ? p.GameView : new Rectangle(0, 0, p.Width, p.Height);
        float y = view.Bottom - 10 * p.S;
        if (Partners.Viewing >= 0)
        {
            if (!Partners.IsSpectator(Partners.Viewing))
                return;
            float foot = y;
            p.Larger(Math.Clamp(0.72f / p.S, 1, 1.4f), () => Sign(p, view, Partners.Viewing, whom: true, ref foot));   // (a part of the window: still to be read)
            return;
        }
        if (!Partners.Together || Ram.main_module_index == 0x0e)
            return;   // (somebody has the menu or the map open)
        for (int i = Partners.Count - 1; i >= 0; i--)   // (one picture for all)
            if (Partners.IsSpectator(i) && !Partners.IsComputer(i) && Seat(i) is not { IsFar: true })
                Sign(p, view, i, whom: false, ref y);
    }

    private static int PlayerOf(int link) => Worlds.PlayerOf(link);
    private static Party.Seat Seat(int link) => PlayerOf(link) is var n && n < Party.Seats.Count ? Party.Seats[n] : null;

    private static void Sign(UiPainter p, Rectangle view, int link, bool whom, ref float y)
    {
        int seen = Partners.Watched(link), device = PlayerButtons.DeviceOf(PlayerOf(link));
        bool looks = Partners.LooksAround(link), choice = Enumerable.Range(0, Partners.Count).Count(i => !Partners.IsDown(i)) > 1;
        var hints = new List<(SnesButton[] Keys, string Text)>();
        if (whom && choice)
            hints.Add((new[] { SnesButton.L, SnesButton.R }, EngineTexts.SpectatorOther.Text));
        if (looks)
            hints.Add((new[] { SnesButton.A }, whom ? EngineTexts.SpectatorBack.Format(Party.TitleOf(PlayerOf(seen))) : EngineTexts.HintBack.Text));
        hints.Add((null, EngineTexts.SpectatorLook.Text));
        hints.Add((new[] { SnesButton.Y }, EngineTexts.SpectatorPoint.Text));

        float S = p.S, small = p.LineHeight(UiTextSize.Small), line = p.LineHeight(UiTextSize.Normal), gap = 5 * S, between = 16 * S;
        float Wide((SnesButton[] Keys, string Text) h) => (h.Keys == null ? p.PadButton("Cross", 0, 0, false) : h.Keys.Sum(k => PlayerButtons.Draw(p, device, k, 0, 0, false) + gap)) + (h.Keys == null ? gap : 0) + p.Measure(h.Text, UiTextSize.Small).X;
        // as many rows as it takes: a view may be a quarter of the window
        float most = view.Width - 40 * S;
        var rows = new List<List<(SnesButton[] Keys, string Text)>> { new() };
        float now = 0;
        foreach (var h in hints)
        {
            float w = Wide(h);
            if (now > 0 && now + between + w > most)
            {
                rows.Add(new());
                now = 0;
            }
            rows[^1].Add(h);
            now += (now > 0 ? between : 0) + w;
        }
        string title = EngineTexts.SpectatorTitle.Text, says = whom ? looks ? EngineTexts.SpectatorLooks.Text : EngineTexts.SpectatorWith.Format(Party.TitleOf(PlayerOf(seen))) : Party.TitleOf(PlayerOf(link));
        float head = p.Measure(title, UiTextSize.Small).X + 10 * S + p.Measure(says, UiTextSize.Normal).X, rowHigh = small + 8 * S;
        float width = Math.Min(Math.Max(head, rows.Max(r => r.Sum(Wide) + between * (r.Count - 1))) + 28 * S, view.Width - 8 * S), height = line + rows.Count * rowHigh + 14 * S;
        var box = new Rectangle((int)(view.Center.X - width / 2), (int)(y - height), (int)width, (int)height);
        var color = PlayerColors.Of(Party.ColorOf(PlayerOf(whom && !looks ? seen : link)));
        p.Round(box, new Color(14, 11, 30) * 0.8f, 8 * S);
        p.Fill(new Rectangle(box.X + (int)(10 * S), box.Y + (int)(line + 9 * S), box.Width - (int)(20 * S), Math.Max(2, (int)(2 * S))), color);
        float at = box.Center.X - head / 2, top = box.Y + 5 * S;
        p.Text(title, at, top + (line - small) / 2, UiTheme.Gold, UiTextSize.Small);
        p.Text(says, at + p.Measure(title, UiTextSize.Small).X + 10 * S, top, UiTheme.Text);
        float cy = box.Y + line + 14 * S + rowHigh / 2;
        foreach (var row in rows)
        {
            float x = box.Center.X - (row.Sum(Wide) + between * (row.Count - 1)) / 2;
            foreach (var h in row)
            {
                if (h.Keys == null)
                    x += p.PadButton("Cross", x, cy) + gap;
                else
                    foreach (var k in h.Keys)
                        x += PlayerButtons.Draw(p, device, k, x, cy, true) + gap;
                p.Text(h.Text, x, cy - small / 2, UiTheme.HelpText, UiTextSize.Small);
                x += p.Measure(h.Text, UiTextSize.Small).X + between;
            }
            cy += rowHigh;
        }
        y = box.Y - 4 * S;
    }
}
