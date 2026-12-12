using System.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Settings;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The options (Select in the game, OPTIONS on the file select, Options in the pause menu): the tabs of
/// <see cref="GameSettings"/> (Game, Video, Audio, System, Mods), the settings of the tab with their value as a
/// switch, a choice between arrows or a button, and on the right the help of the selected one (what it does, when
/// it applies, the original game's value). Keyboard, controller and mouse. Settings apply as they change (the ones
/// waiting for a restart say so); the ini file is written when the screen closes.
/// </summary>
internal sealed class OptionsScreen : UiScreen
{
    private int _tab, _row, _top, _visible = 8;
    private readonly List<Rectangle> _tabRects = new(), _rowRects = new();
    private Rectangle _leftArrow, _rightArrow;
    private readonly List<int> _rowItems = new();   // the setting of each row drawn
    private bool _showRow = true;                   // the chosen row is brought into view at the next drawing

    public OptionsScreen(int tab = 0) => _tab = Math.Clamp(tab, 0, GameSettings.Tabs.Length - 1);

    private List<Setting> Items => GameSettings.Grouped(_tab).Select(g => g.Setting).ToList();

    public override void OnClose() => GameSettings.Save();

    public override void Update(UiInput input)
    {
        var items = Items;
        if (input.Back)
        {
            Close();
            return;
        }
        if (input.PrevTab || input.NextTab)
            SetTab(input.NextTab ? _tab + 1 : _tab - 1);
        else if (input.Up)
            _row = _row == 0 ? items.Count - 1 : _row - 1;
        else if (input.Down)
            _row = _row == items.Count - 1 ? 0 : _row + 1;
        else if (input.PageUp)
            _row = Math.Max(0, _row - _visible);
        else if (input.PageDown)
            _row = Math.Min(items.Count - 1, _row + _visible);
        else if (input.Left || input.Right)
            Change(items[_row], input.Right ? 1 : -1);
        else if (input.Confirm)
            Change(items[_row], 1);

        // Mouse: a tab, a row (pointing selects it), its arrows or the row itself (next value / its action), the wheel.
        if (input.Wheel != 0)
            _top = Math.Max(0, _top - input.Wheel);
        for (int i = 0; i < _tabRects.Count; i++)
            if (input.Click && _tabRects[i].Contains(input.Mouse))
                SetTab(i);
        for (int i = 0; i < _rowRects.Count; i++)
            if (_rowRects[i].Contains(input.Mouse))
            {
                int k = _rowItems[i];
                if (k >= items.Count)
                    break;
                if (input.MouseMoved)
                    _row = k;
                if (input.Click)
                {
                    _row = k;
                    Change(items[k], _leftArrow.Contains(input.Mouse) ? -1 : 1);
                }
            }

        if (input.Up || input.Down || input.PageUp || input.PageDown || input.PrevTab || input.NextTab)
            _showRow = true;
    }

    private void SetTab(int tab)
    {
        int n = GameSettings.Tabs.Length;
        _tab = (tab % n + n) % n;
        _row = _top = 0;
    }

    // Left / right / A / a click: the next or previous value, or the line's action.
    private static void Change(Setting s, int dir)
    {
        if (s.Value != null)
            return;   // only shown
        if (s.Run != null)
        {
            s.Run();
            return;
        }
        int n = s.Choices.Length, v = ((s.Current + dir) % n + n) % n;
        if (s.AskBefore?.Invoke(v) is { } q)
            UiScreens.Open(new ConfirmScreen(q, () =>
            {
                q.Before?.Invoke();
                GameSettings.Choose(s, v);
            }));
        else
            GameSettings.Choose(s, v);
    }

    private static bool IsSwitch(Setting s) => s.Choices.Length == 2 && s.Choices[0] == "Off" && s.Choices[1] == "On";

    // "GAME FILE" -> "Game file"; a short word stays as it is ("HD effects")
    private static string TabName(string t) => string.Join(" ", t.Split(' ').Select((w, i) =>
        w.Length <= 2 ? w : i == 0 ? w[..1] + w[1..].ToLowerInvariant() : w.ToLowerInvariant()));

    public override void Draw(UiPainter p)
    {
        float S = p.S, M = 44 * S;
        int W = p.Width, H = p.Height;
        p.Background();

        // The gold tab bar along the top: the logo, then the tabs (the one chosen dark brown, its name white).
        int barH = (int)(64 * S);
        p.Fill(new Rectangle(0, 0, W, barH), UiTheme.Bar);
        p.Fill(new Rectangle(0, barH, W, Math.Max(1, (int)(2 * S))), UiTheme.Top * 0.6f);
        float lw = p.Logo(18 * S, (barH - 34 * S) / 2, 34 * S);
        var tabs = GameSettings.Tabs;
        _tabRects.Clear();
        float tx = 18 * S + lw + 24 * S;
        for (int i = 0; i < tabs.Length; i++)
        {
            string name = TabName(EngineTexts.Tab(tabs[i]));
            var m = p.Measure(name, UiTextSize.Large);
            var r = new Rectangle((int)tx, 0, (int)(m.X + 52 * S), barH);
            _tabRects.Add(r);
            bool on = i == _tab;
            if (on) p.Fill(r, UiTheme.TabOn);
            p.Text(name, r.X + 26 * S, (barH - m.Y) / 2, on ? Color.White : UiTheme.BarText, UiTextSize.Large);
            tx = r.Right;
        }

        // The list and the help, side by side.
        float top = barH + 34 * S, bottom = H - 64 * S;
        float listW = (W - 2 * M) * 0.56f;
        var list = new Rectangle((int)M, (int)top, (int)listW, (int)(bottom - top));
        var help = new Rectangle((int)(M + listW + 56 * S), (int)top, (int)(W - 2 * M - listW - 56 * S), (int)(bottom - top));
        p.Panel(help);

        var grouped = GameSettings.Grouped(_tab);
        var items = grouped.Select(g => g.Setting).ToList();
        _row = Math.Clamp(_row, 0, Math.Max(0, items.Count - 1));
        float rowH = 50 * S, gapH = 4 * S, headH = 52 * S;
        var lines = new List<(string Head, int Item)>();
        string group = null;
        for (int k = 0; k < grouped.Count; k++)
        {
            string g = grouped[k].Group;
            if (!string.IsNullOrEmpty(g) && g != group)
                lines.Add((g, -1));
            else if (g == null && k > 0)
                lines.Add(("", -1));   // a gap before the reset line
            group = g ?? group;
            lines.Add((null, k));
        }
        float LineH(int l) => lines[l].Item < 0 ? (lines[l].Head.Length == 0 ? 12 * S : headH) : rowH + gapH;
        int Fits(int from)
        {
            float h = 0; int n = 0;
            for (int l = from; l < lines.Count && h + LineH(l) <= list.Height; l++) { h += LineH(l); n++; }
            return Math.Max(1, n);
        }
        int rowLine = lines.FindIndex(l => l.Item == _row);
        if (_showRow && rowLine >= 0)
        {
            if (rowLine < _top) _top = rowLine > 0 && lines[rowLine - 1].Item < 0 ? rowLine - 1 : rowLine;
            while (rowLine >= _top + Fits(_top)) _top++;
            _showRow = false;
        }
        _top = Math.Clamp(_top, 0, Math.Max(0, lines.Count - 1));
        while (_top > 0 && _top + Fits(_top) >= lines.Count && Fits(_top - 1) > lines.Count - _top) _top--;
        int shown = Fits(_top);
        _visible = Math.Max(1, shown);
        _rowItems.Clear();
        _rowRects.Clear();
        _leftArrow = _rightArrow = Rectangle.Empty;
        float ly = list.Y;
        int inset = Math.Max(1, (int)(2 * S));
        for (int l = _top; l < _top + shown && l < lines.Count; l++)
        {
            var line = lines[l];
            if (line.Item < 0)
            {
                if (line.Head.Length != 0)
                {
                    // the group's name in the serif, orange, a line after it to the list's right
                    float hy2 = ly + headH - p.LineHeight(UiTextSize.Large) - 8 * S;
                    float hw2 = p.Text(line.Head, list.X + 2 * S, hy2, UiTheme.Section, UiTextSize.Large);
                    float lx = list.X + 2 * S + hw2 + 18 * S, lyy = hy2 + p.LineHeight(UiTextSize.Large) / 2;
                    p.Fill(new Rectangle((int)lx, (int)lyy, (int)(list.Right - lx), Math.Max(1, (int)(2 * S))), UiTheme.SectionLine);
                }
                ly += LineH(l);
                continue;
            }
            int k = line.Item;
            var s = items[k];
            bool sel = k == _row;
            var r = new Rectangle(list.X, (int)ly, list.Width, (int)rowH);
            ly += rowH + gapH;
            _rowRects.Add(r);
            _rowItems.Add(k);
            // the row: its label part, its value part (the right half, darker, inside the row)
            p.Fill(r, sel ? UiTheme.RowSel : UiTheme.Row);
            if (sel) p.Fill(new Rectangle(r.X, r.Y, Math.Max(2, (int)(4 * S)), r.Height), UiTheme.Gold);
            var v = new Rectangle(r.X + (int)(r.Width * 0.55f), r.Y + inset, (int)(r.Width * 0.45f) - inset, r.Height - 2 * inset);
            float cy = r.Y + r.Height / 2f;
            float textY = cy - p.LineHeight(UiTextSize.Normal) / 2;
            string shownLabel = EngineTexts.Label(s);
            float labelX = r.X + 26 * S;
            if (s.IconFile != null)
            {
                int isz = (int)(r.Height - 12 * S);
                ModIcon(p, s.IconFile, new Rectangle((int)labelX, (int)(cy - isz / 2f), isz, isz));
                labelX += isz + 12 * S;
            }
            p.Text(p.Ellipsis(shownLabel, v.X - labelX - 12 * S, UiTextSize.Normal), labelX, textY, sel ? Color.White : UiTheme.Text);
            if (s.WaitsForRestart)
                p.Text("◆", v.X - 26 * S, textY, UiTheme.Warn, UiTextSize.Small);

            if (s.Value != null)
            {
                p.Fill(v, sel ? UiTheme.Gold : UiTheme.Value);
                if (sel) p.Ringed(v);
                p.TextCentered(p.Ellipsis(s.Value() ?? "", v.Width - 20 * S, UiTextSize.Normal), v.Center.X, textY, sel ? UiTheme.ChosenText : UiTheme.Dim);   // a value only shown
            }
            else if (s.Run != null)
            {
                // an action: the value part is its button
                string label = TabName(EngineTexts.Choice(s, s.Current));
                bool error = s.Choices[s.Current] == "Error";
                var b = v;
                if (s.Swatch?.Invoke() is int sw && sw >= 0)
                {
                    var c = new Rectangle(v.X + (int)(10 * S), (int)(cy - 13 * S), (int)(28 * S), (int)(26 * S));
                    p.Fill(c, new Color(LinkHeads.Rgba(sw)));
                    b = new Rectangle(c.Right + (int)(10 * S), v.Y, v.Right - c.Right - (int)(10 * S), v.Height);
                }
                p.Fill(b, sel ? UiTheme.Gold : UiTheme.Value);
                if (sel) p.Ringed(b);
                p.TextCentered(p.Ellipsis(label, b.Width - 20 * S, UiTextSize.Normal), b.Center.X, textY,
                    error ? UiTheme.Bad : sel ? UiTheme.ChosenText : UiTheme.Text);
            }
            else if (IsSwitch(s))
            {
                // two cases side by side, the one in use lit (chosen row: it orange, ringed)
                p.Fill(v, UiTheme.Value);
                int pad = Math.Max(2, (int)(3 * S));
                for (int c = 0; c < 2; c++)
                {
                    var cr = new Rectangle(v.X + pad + c * ((v.Width - 2 * pad) / 2), v.Y + pad, (v.Width - 2 * pad) / 2, v.Height - 2 * pad);
                    bool onCase = (s.Current != 0) == (c == 1);
                    if (sel && c == 0) _leftArrow = cr;
                    if (sel && c == 1) _rightArrow = cr;
                    if (onCase) p.Fill(cr, sel ? UiTheme.Gold : UiTheme.CaseOn);
                    if (onCase && sel) p.Ringed(cr);
                    p.TextCentered(EngineTexts.Choice(s, c), cr.Center.X, textY,
                        onCase ? (sel ? UiTheme.ChosenText : UiTheme.CaseOnText) : UiTheme.Dim);
                }
            }
            else
            {
                // a choice: ◂ value ▸ across the value part (chosen row: orange, ringed)
                p.Fill(v, sel ? UiTheme.Gold : UiTheme.Value);
                if (sel) p.Ringed(v);
                var la = new Rectangle(v.X, v.Y, (int)(40 * S), v.Height);
                var ra = new Rectangle(v.Right - (int)(40 * S), v.Y, (int)(40 * S), v.Height);
                if (sel) { _leftArrow = la; _rightArrow = ra; }
                var arrowCol = sel ? UiTheme.ChosenText : UiTheme.ArrowInk;
                p.Triangle(new Vector2(la.Center.X, cy), -1, 11 * S, arrowCol);
                p.Triangle(new Vector2(ra.Center.X, cy), 1, 11 * S, arrowCol);
                string val = p.Ellipsis(EngineTexts.Choice(s, s.Current), v.Width - 90 * S, UiTextSize.Normal);
                p.TextCentered(val, v.Center.X, textY, sel ? UiTheme.ChosenText : UiTheme.Text);
            }
        }
        // the scroll bar, at the list's left
        {
            float trackH = list.Height, thumbH = lines.Count > shown ? Math.Max(24 * S, trackH * shown / lines.Count) : trackH;
            float thumbY = list.Y + (lines.Count > shown ? (trackH - thumbH) * _top / Math.Max(1, lines.Count - shown) : 0);
            int sx = list.X - (int)(26 * S), sw = Math.Max(2, (int)(6 * S));
            p.Fill(new Rectangle(sx, list.Y, sw, (int)trackH), UiTheme.ScrollTrack);
            p.Fill(new Rectangle(sx, (int)thumbY, sw, (int)thumbH), UiTheme.Scroll);
        }

        // The help of the chosen setting.
        if (items.Count != 0)
        {
            var s = items[_row];
            float hx = help.X + 28 * S, hy = help.Y + 26 * S, hw = help.Width - 56 * S;
            if (s.IconFile != null)
            {
                int isz = (int)(64 * S);
                ModIcon(p, s.IconFile, new Rectangle((int)hx, (int)hy, isz, isz));
                p.Text(p.Ellipsis(EngineTexts.Label(s), hw - isz - 14 * S, UiTextSize.Large), hx + isz + 14 * S,
                       hy + (isz - p.LineHeight(UiTextSize.Large)) / 2, UiTheme.HelpTitle, UiTextSize.Large);
                hy += isz + 12 * S;
            }
            else
            {
                p.Text(p.Ellipsis(EngineTexts.Label(s), hw, UiTextSize.Large), hx, hy, UiTheme.HelpTitle, UiTextSize.Large);
                hy += p.LineHeight(UiTextSize.Large) + 8 * S;
            }
            if (Hd.EffectPreviews.Of(s.Key) is { } kind)
            {
                float ph = Math.Min(hw * 9 / 16f, (help.Bottom - hy) * 0.45f);
                var pr = new Rectangle((int)hx, (int)hy, (int)hw, (int)ph);
                p.Fill(pr, UiTheme.Value);
                if (p.FreshPhoto(Hd.EffectPreviews.File(kind), pr))
                {
                    string badge = EngineTexts.OptionsPreview;
                    var bm = p.Measure(badge, UiTextSize.Small);
                    var br = new Rectangle(pr.X + (int)(10 * S), pr.Y + (int)(10 * S), (int)(bm.X + 16 * S), (int)(bm.Y + 6 * S));
                    p.Fill(br, UiTheme.Panel);
                    p.Text(badge, br.X + 8 * S, br.Y + 3 * S, UiTheme.Section, UiTextSize.Small);
                }
                else
                    p.Paragraph(kind.Where, pr.X + 24 * S, pr.Center.Y - p.LineHeight(UiTextSize.Small), pr.Width - 48 * S, UiTheme.Faint, UiTextSize.Small, 3);
                p.Frame(pr, UiTheme.PanelLine, Math.Max(1, (int)(2 * S)));
                hy += ph + 14 * S;
            }
            hy += p.Paragraph(EngineTexts.Help(s), hx, hy, hw, UiTheme.HelpText, UiTextSize.Normal, (int)((help.Bottom - hy - 90 * S) / p.LineHeight(UiTextSize.Normal))) + 12 * S;
            if (s.Run == null && s.Value == null && s.Original >= 0 && s.Original < s.Choices.Length)
            {
                // a note: a bar at its left
                p.Fill(new Rectangle((int)hx, (int)(hy + 3 * S), Math.Max(2, (int)(3 * S)), (int)(p.LineHeight(UiTextSize.Small) - 4 * S)), UiTheme.NoteBar);
                p.Text(EngineTexts.OptionsOriginal.Format(EngineTexts.Choice(s, s.Original)), hx + 18 * S, hy, UiTheme.Dim, UiTextSize.Small);
            }
            // at the bottom: what changes needs a restart (orange, a diamond), or that it applies at once
            if (s.Run == null && s.Value == null)
            {
                float by = help.Bottom - 46 * S;
                p.Fill(new Rectangle((int)hx, (int)(by - 10 * S), (int)hw, Math.Max(1, (int)(1 * S))), UiTheme.SectionLine);
                if (s.NeedsRestart)
                    p.Text("◆  " + EngineTexts.OptionsNextStart, hx, by, UiTheme.Warn, UiTextSize.Normal);
                else
                    p.Text(EngineTexts.OptionsAtOnce, hx, by, UiTheme.Dim, UiTextSize.Small);
            }
        }

        // Controls.
        p.Hints(M, H - 42 * S, (EngineTexts.KeysUpDown, EngineTexts.HintChoose), (EngineTexts.KeysLeftRight, EngineTexts.HintChange),
            (EngineTexts.KeysConfirm, EngineTexts.HintSelect), (EngineTexts.KeysTab, EngineTexts.HintTab), (EngineTexts.KeysBack, EngineTexts.HintBack));
    }

    // A mod's icon (its package's picture, framed), or the engine's Triforce when it has none.
    private static void ModIcon(UiPainter p, string file, Rectangle box)
    {
        p.Round(box, UiTheme.BarBack, 6 * p.S);
        if (string.IsNullOrEmpty(file) || p.Photo(file, box) == Point.Zero)
        {
            int m = box.Width / 6;
            AchievementArt.Triforce(p, new Rectangle(box.X + m, box.Y + m, box.Width - 2 * m, box.Height - 2 * m), UiTheme.Gold * 0.7f);
        }
        p.RoundFrame(box, UiTheme.PanelLine, 6 * p.S);
    }

    // A small sign before each tab's name: a pixel picture (12 x 12), its pixels square and sharp.
    private static readonly Dictionary<string, string[]> kTabIcons = new()
    {
        ["GAME FILE"] = new[] { "............", "..##....##..", ".####..####.", "############", "############", "############",
                                ".##########.", "..########..", "...######...", "....####....", ".....##.....", "............" },
        ["VIDEO"] = new[] { "............", "############", "#..........#", "#..........#", "#..........#", "#..........#",
                            "#..........#", "############", ".....##.....", "...######...", "............", "............" },
        ["HD EFFECTS"] = new[] { ".....##.....", ".....##.....", "....####....", "....####....", "############", ".##########.",
                                 "...######...", "....####....", "....#..#....", "...##..##...", "...#....#...", "............" },
        ["AUDIO"] = new[] { "......#####.", "......#####.", "......#...#.", "......#...#.", "......#...#.", "......#...#.",
                            "......#...#.", "...###....#.", "..#####.###.", "..#########.", "...###.###..", "............" },
        ["CONTROLS"] = new[] { "............", "............", ".##########.", "#.#....#.#.#", "###....#.#.#", "#.#.......##",
                               "#..........#", "#....##....#", ".####..####.", "............", "............", "............" },
        ["SYSTEM"] = new[] { ".....##.....", "..#..##..#..", ".##########.", "..###..###..", "..##....##..", "####....####",
                             "####....####", "..##....##..", "..###..###..", ".##########.", "..#..##..#..", ".....##....." },
        ["MODS"] = new[] { "............", "...##.......", "..#..#......", "..#..#####..", "..##....#...", ".#......#...",
                           "#..#.....#..", "#..#.....#..", ".#......##..", "..########..", "............", "............" },
    };

    private static void TabIcon(UiPainter p, string tab, Vector2 c, float r, Color col)
    {
        if (!kTabIcons.TryGetValue(tab, out var rows))
            rows = kTabIcons["GAME FILE"];
        int px = Math.Max(1, (int)MathF.Round(2 * r / 12f));
        float x0 = MathF.Round(c.X - 6 * px), y0 = MathF.Round(c.Y - 6 * px);
        for (int y = 0; y < 12; y++)
            for (int x = 0; x < 12; x++)
                if (rows[y][x] == '#')
                    p.Fill(new Rectangle((int)(x0 + x * px), (int)(y0 + y * px), px, px), col);
    }
}
