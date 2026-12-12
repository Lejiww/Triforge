using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Engine.Achievements;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The game file's achievements (the pause menu's Achievements): a tab per set (the game's own, then each mod's), its
/// count, and each achievement with its icon, name and what to do (a hidden one "???" until unlocked), its progress or
/// the day it was unlocked, and a small Triforce when it was unlocked clean (no state loaded, no turbo, no debug mode).
/// </summary>
internal sealed class AchievementsScreen : UiScreen
{
    private int _tab, _top, _visible = 6;
    private readonly List<string> _sources;
    private readonly List<Rectangle> _tabRects = new();

    public AchievementsScreen()
    {
        _sources = AchievementBook.All.Select(a => a.Source).Distinct().ToList();
        if (_sources.Count == 0)
            _sources.Add(Achievement.GameSource);
    }

    private List<Achievement> Items => AchievementBook.All.Where(a => a.Source == _sources[_tab]).ToList();

    public override void Update(UiInput input)
    {
        if (input.Back)
        {
            Close();
            return;
        }
        if (input.PrevTab || input.NextTab || input.Left || input.Right)
        {
            int n = _sources.Count, d = input.NextTab || input.Right ? 1 : -1;
            _tab = (_tab + d + n) % n;
            _top = 0;
        }
        int count = Items.Count;
        if (input.Up) _top = Math.Max(0, _top - 1);
        if (input.Down) _top = Math.Min(Math.Max(0, count - _visible), _top + 1);
        if (input.PageUp) _top = Math.Max(0, _top - _visible);
        if (input.PageDown) _top = Math.Min(Math.Max(0, count - _visible), _top + _visible);
        if (input.Wheel != 0)
            _top = Math.Clamp(_top - input.Wheel, 0, Math.Max(0, count - _visible));
        for (int i = 0; i < _tabRects.Count; i++)
            if (input.Click && _tabRects[i].Contains(input.Mouse))
            {
                _tab = i;
                _top = 0;
            }
    }

    public override void Draw(UiPainter p)
    {
        float S = p.S, M = 44 * S;
        int W = p.Width, H = p.Height;
        p.Background(0.93f);
        p.Glow(new Vector2(W * 0.3f, 60 * S), 520 * S, 160 * S, UiTheme.Gold * 0.08f);
        float lw = p.Logo(M, 22 * S, 46 * S);
        p.Text(EngineTexts.AchTitle, M + lw + 22 * S, 26 * S, UiTheme.Text, UiTextSize.Title);

        // the tabs: the sets, each with its count
        _tabRects.Clear();
        float tx = M, ty = 92 * S;
        for (int i = 0; i < _sources.Count; i++)
        {
            var set = AchievementBook.All.Where(a => a.Source == _sources[i]).ToList();
            string name = $"{AchievementArt.NameOf(_sources[i])}  {set.Count(a => a.IsUnlocked)}/{set.Count}";
            var m = p.Measure(name, UiTextSize.Large);
            var r = new Rectangle((int)(tx - 12 * S), (int)(ty - 6 * S), (int)(m.X + 24 * S), (int)(m.Y + 14 * S));
            _tabRects.Add(r);
            bool on = i == _tab;
            if (on)
            {
                p.Fill(r, UiTheme.Selection);
                p.Fill(new Rectangle(r.X, r.Bottom - (int)(3 * S), r.Width, (int)(3 * S)), UiTheme.Gold);
            }
            p.Text(name, tx, ty, on ? UiTheme.Gold : UiTheme.Dim, UiTextSize.Large);
            tx += m.X + 36 * S;
        }
        p.Fill(new Rectangle((int)M, (int)(ty + 34 * S), (int)(W - 2 * M), 1), UiTheme.PanelLine);

        var list = new Rectangle((int)M, (int)(ty + 52 * S), (int)(W - 2 * M), (int)(H - 64 * S - (ty + 52 * S)));
        p.Panel(list);
        var items = Items;
        float rowH = 76 * S, pad = 14 * S;
        _visible = Math.Max(1, (int)((list.Height - 2 * pad) / rowH));
        _top = Math.Clamp(_top, 0, Math.Max(0, items.Count - _visible));
        if (!AchievementBook.Active)
            p.TextCentered(AchievementBook.File == 0 ? EngineTexts.AchNoFile : EngineTexts.AchOff, list.Center.X, list.Y + pad, UiTheme.Warn, UiTextSize.Small);
        float listTop = list.Y + pad + (AchievementBook.Active ? 0 : p.LineHeight(UiTextSize.Small) + 6 * S);
        for (int i = 0; i < _visible && _top + i < items.Count; i++)
        {
            var a = items[_top + i];
            var r = new Rectangle(list.X + (int)pad, (int)(listTop + i * rowH), list.Width - (int)(2 * pad) - (int)(12 * S), (int)(rowH - 6 * S));
            if (r.Bottom > list.Bottom - pad)
                break;
            p.Fill(r, a.IsUnlocked ? UiTheme.Gold * 0.07f : UiTheme.BarBack * 0.6f);
            var icon = new Rectangle(r.X + (int)(12 * S), r.Y + (int)(10 * S), r.Height - (int)(20 * S), r.Height - (int)(20 * S));
            AchievementArt.Icon(p, icon, a);
            bool secret = a.Hidden && !a.IsUnlocked;
            float x = icon.Right + 18 * S, right = r.Right - 18 * S;
            float infoW = 230 * S;
            p.Text(p.Ellipsis(secret ? EngineTexts.AchSecretName : a.Name, right - infoW - x, UiTextSize.Normal), x, r.Y + 10 * S,
                a.IsUnlocked ? UiTheme.Gold : UiTheme.Text);
            p.Text(p.Ellipsis(secret ? EngineTexts.AchSecretText : a.Description, right - infoW - x, UiTextSize.Small), x,
                r.Y + 14 * S + p.LineHeight(UiTextSize.Normal), UiTheme.Dim, UiTextSize.Small);

            // on the right: the day it was unlocked (a star: clean), or its progress
            float iy = r.Y + (r.Height - p.LineHeight(UiTextSize.Small)) / 2;
            if (a.IsUnlocked)
            {
                string day = a.UnlockedAt?.ToString("d MMM yyyy", CultureInfo.InvariantCulture) ?? "";
                p.TextRight(day, right, iy, UiTheme.Dim, UiTextSize.Small);
                if (a.Clean)
                {
                    int ts = (int)(16 * S);
                    AchievementArt.Triforce(p, new Rectangle((int)(right - p.Measure(day, UiTextSize.Small).X - 12 * S - ts),
                        (int)(r.Center.Y - ts / 2f), ts, ts), UiTheme.Gold);
                }
            }
            else if (a.Goal > 0)
            {
                float bw = infoW - 70 * S;
                var bar = new Rectangle((int)(right - bw), (int)(r.Center.Y - 4 * S), (int)bw, (int)(8 * S));
                p.Fill(bar, UiTheme.BarBack);
                p.Fill(new Rectangle(bar.X, bar.Y, (int)(bar.Width * Math.Clamp(a.Progress / (float)a.Goal, 0, 1)), bar.Height), UiTheme.Teal);
                p.TextRight($"{a.Progress}/{a.Goal}", bar.X - 10 * S, iy, UiTheme.Dim, UiTextSize.Small);
            }
            else
                p.TextRight(EngineTexts.AchLocked, right, iy, UiTheme.Faint, UiTextSize.Small);
        }
        if (items.Count > _visible)
        {
            float trackH = list.Height - 2 * pad, thumbH = Math.Max(24 * S, trackH * _visible / items.Count);
            float thumbY = list.Y + pad + (trackH - thumbH) * _top / Math.Max(1, items.Count - _visible);
            p.Fill(new Rectangle(list.Right - (int)(14 * S), (int)(list.Y + pad), (int)(4 * S), (int)trackH), UiTheme.BarBack);
            p.Fill(new Rectangle(list.Right - (int)(14 * S), (int)thumbY, (int)(4 * S), (int)thumbH), UiTheme.Gold * 0.8f);
        }

        p.Hints(M, H - 42 * S, (EngineTexts.KeysUpDown, EngineTexts.HintScroll), (EngineTexts.KeysTab, EngineTexts.HintTab),
            (EngineTexts.KeysBack, EngineTexts.HintBack));
        // what the small Triforce means
        float nw = p.Measure(EngineTexts.AchCleanNote, UiTextSize.Small).X;
        int ns = (int)(16 * S);
        AchievementArt.Triforce(p, new Rectangle((int)(W - M - nw - 10 * S - ns), (int)(H - 40 * S + 2 * S), ns, ns), UiTheme.Gold);
        p.TextRight(EngineTexts.AchCleanNote, W - M, H - 40 * S, UiTheme.Faint, UiTextSize.Small);
    }
}
