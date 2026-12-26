using System.Linq;
using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Triforge.Engine.Settings;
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

    // A change of the window or the screen: what it was before (asked to keep a little after the last change).
    private (string Resolution, int Scale, bool Fullscreen)? _displayBefore;
    private double _displayChangedAt, _changedAt;
    private static readonly HashSet<string> kDisplayKeys = new() { "WindowSize", "WindowScale", "Fullscreen" };

    public OptionsScreen(int tab = 0) => _tab = Math.Clamp(tab, 0, GameSettings.Tabs.Length - 1);

    internal override bool TouchSized => true;
    internal override bool TouchBack => true;
    internal override float DragStep => _rowStep;
    private float _rowStep = 60;

    // A help longer than its panel, read by a finger drawn along it: where the panel is, how far it is read (pixels), of which line.
    private Rectangle _help;
    private float _helpRead;
    private Setting _helpOf;

    private List<Setting> Items => GameSettings.Grouped(_tab).Select(g => g.Setting).ToList();

    public override void OnClose() => GameSettings.Save();

    public override void Update(UiInput input)
    {
        var items = Items;
        if (GameSettings.Unsaved && Age - _changedAt > 1)
            GameSettings.Save();   // a moment after the last change: the game stopped from outside keeps it
        if (_displayBefore != null && (Age - _displayChangedAt > 0.8 || input.Back) && UiScreens.Top == this)
        {
            AskKeepDisplay();
            return;
        }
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
        if (input.Drag != 0 && _help.Contains(Input.TouchPad.Finger.Start))
            _helpRead -= input.Drag;
        else if (input.Wheel != 0)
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
                if (input.Click && input.Touch)
                {
                    _row = k;
                    Tap(items[k], _rowRects[i], input.Mouse.X);
                }
                else if (input.Click)
                {
                    _row = k;
                    Change(items[k], _leftArrow.Contains(input.Mouse) ? -1 : 1);
                }
            }

        if (input.Up || input.Down || input.PageUp || input.PageDown || input.PrevTab || input.NextTab)
            _showRow = true;
    }

    // A finger on a line: its name only shows its help; its value goes back (its left half) or on, a switch goes where it is touched.
    private void Tap(Setting s, Rectangle row, int x)
    {
        float at = (x - (row.X + row.Width * kNamePart)) / (row.Width * (1 - kNamePart));
        if (at < 0 && s.Run == null)
            return;
        if (IsSwitch(s) && s.Available)
        {
            if (s.Current != (at < 0.5f ? 0 : 1))
                Change(s, 1);
        }
        else
            Change(s, at < 0.5f && s.Run == null ? -1 : 1);
    }

    private const float kNamePart = 0.55f;   // a line's width up to its value

    private void SetTab(int tab)
    {
        int n = GameSettings.Tabs.Length;
        _tab = (tab % n + n) % n;
        _row = _top = 0;
    }

    // Left / right / A / a click: the next or previous value, or the line's action. A line that does not apply now
    // (another it works with is off) does not change: its help says why.
    private void Change(Setting s, int dir)
    {
        if (s.Value != null || !s.Available)
            return;   // only shown, or not working now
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
                Choose(s, v);
            }));
        else
            Choose(s, v);
    }

    private void Choose(Setting s, int v)
    {
        if (kDisplayKeys.Contains(s.Key))
        {
            var d = SettingsStore.General.Display;
            _displayBefore ??= (d.Resolution, d.WindowScale, d.Fullscreen);
            _displayChangedAt = Age;
        }
        GameSettings.DisplayBefore = _displayBefore;
        _changedAt = Age;
        GameSettings.Choose(s, v);
        var now = SettingsStore.General.Display;
        if (_displayBefore is { } was && now.Resolution == was.Resolution && now.WindowScale == was.Scale && now.Fullscreen == was.Fullscreen)
            GameSettings.DisplayBefore = _displayBefore = null;   // back as it was: nothing to keep
    }

    // The window or the screen changed: kept only when the player says so, else it comes back by itself.
    private void AskKeepDisplay()
    {
        var (res, scale, full) = _displayBefore.Value;
        _displayBefore = null;
        var q = new Question(EngineTexts.DisplayKeepTitle, EngineTexts.DisplayKeepText, Array.Empty<(string, string)>(),
            EngineTexts.DisplayKeepYes, EngineTexts.DisplayKeepNo)
        {
            Timeout = 15,
            OnNo = () =>
            {
                GameSettings.DisplayBefore = null;
                var d = SettingsStore.General.Display;
                (d.Resolution, d.WindowScale, d.Fullscreen) = (res, scale, full);
                GameSettings.ApplyChanged();
            },
        };
        UiScreens.Open(new ConfirmScreen(q, () =>
        {
            GameSettings.DisplayBefore = null;
            GameSettings.Save();
        }));
    }

    private static bool IsSwitch(Setting s) => s.Choices.Length == 2 && s.Choices[0] == "Off" && s.Choices[1] == "On";

    private static bool IsReset(Setting s) => s.Key == "Reset" && s.Run != null;

    // "GAME FILE" -> "Game file"; a short word stays as it is ("HD effects")
    private static string TabName(string t) => string.Join(" ", t.Split(' ').Select((w, i) =>
        w.Length <= 2 ? w : i == 0 ? w[..1] + w[1..].ToLowerInvariant() : w.ToLowerInvariant()));

    public override void Draw(UiPainter p)
    {
        float S = p.S, M = 44 * S;
        int W = p.Width, H = p.Height;
        p.Background();

        // The gold tab bar along the top: the logo, the previous tab's button, the tabs (the one chosen dark brown, its
        // name white), the next tab's button. Too wide for the window: less room around the names, then no logo,
        // then smaller names.
        var tabs = GameSettings.Tabs;
        var names = tabs.Select(t => TabName(EngineTexts.Tab(t))).ToArray();
        var tabSize = UiTextSize.Large;
        float tabPad = 26 * S, glyphGap = 14 * S;
        float logoH = 34 * S, logoW = UiTheme.Logo == null ? 0 : logoH * UiTheme.Logo.Width / UiTheme.Logo.Height;
        if (p.Touching) glyphGap = 0;
        float glyphs = p.Glyph("PrevTab", 0, 0, false) + p.Glyph("NextTab", 0, 0, false) + 4 * glyphGap;
        float TabsW() => names.Sum(n => p.Measure(n, tabSize).X + 2 * tabPad);
        float avail = W - 36 * S - glyphs;
        bool logo = logoW > 0;
        if (TabsW() + (logo ? logoW + 24 * S : 0) > avail) tabPad = 14 * S;
        if (TabsW() + (logo ? logoW + 24 * S : 0) > avail) logo = false;
        if (TabsW() > avail) tabSize = UiTextSize.Normal;
        if (TabsW() > avail) tabPad = Math.Max(4 * S, tabPad - (TabsW() - avail) / (2 * names.Length));
        int barH = (int)Math.Max(64 * S, p.LineHeight(tabSize) + 26 * S);
        p.Fill(new Rectangle(0, 0, W, barH), UiTheme.Bar);
        p.Fill(new Rectangle(0, barH, W, Math.Max(1, (int)(2 * S))), UiTheme.Top * 0.6f);
        float tx = 18 * S;
        if (logo)
            tx += p.Logo(tx, (barH - logoH) / 2, logoH) + 24 * S;
        float gy = (barH - p.LineHeight(UiTextSize.Small)) / 2;
        tx += glyphGap + p.Glyph("PrevTab", tx + glyphGap, gy) + glyphGap;
        _tabRects.Clear();
        for (int i = 0; i < tabs.Length; i++)
        {
            var m = p.Measure(names[i], tabSize);
            var r = new Rectangle((int)tx, 0, (int)(m.X + 2 * tabPad), barH);
            _tabRects.Add(r);
            bool on = i == _tab;
            if (on) p.Fill(r, UiTheme.TabOn);
            p.Text(names[i], r.X + tabPad, (barH - m.Y) / 2, on ? Color.White : UiTheme.BarText, tabSize);
            tx = r.Right;
        }
        p.Glyph("NextTab", tx + glyphGap, gy);

        // The list and the help, side by side (about 60 / 40), the scroll bar between them; one above the other upright.
        float top = barH + 34 * S, bottom = H - 64 * S;
        float listW = (W - 2 * M) * 0.60f;
        var list = new Rectangle((int)M, (int)top, (int)listW, (int)(bottom - top));
        var help = new Rectangle((int)(M + listW + 44 * S), (int)top, (int)(W - 2 * M - listW - 44 * S), (int)(bottom - top));
        if (Input.Upright.Is(W, H))
        {
            int helpH = (int)((bottom - top) * 0.24f), gap = (int)(24 * S);
            help = new Rectangle(list.X, (int)bottom - helpH, (int)(W - 2 * M), helpH);
            list = new Rectangle(list.X, list.Y, help.Width, help.Y - gap - list.Y);
        }
        p.Panel(help);

        var grouped = GameSettings.Grouped(_tab);
        var items = grouped.Select(g => g.Setting).ToList();
        _row = Math.Clamp(_row, 0, Math.Max(0, items.Count - 1));
        float rowH = Math.Max(50 * S, p.LineHeight(UiTextSize.Normal) + 22 * S), gapH = 4 * S;
        float headH = Math.Max(52 * S, p.LineHeight(UiTextSize.Large) + 26 * S);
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
        _rowStep = rowH + gapH;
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
            DrawRow(p, items[k], k == _row, new Rectangle(list.X, (int)ly, list.Width, (int)rowH), inset);
            _rowRects.Add(new Rectangle(list.X, (int)ly, list.Width, (int)rowH));
            _rowItems.Add(k);
            ly += rowH + gapH;
        }
        // the scroll bar, at the list's right, when the tab does not fit
        if (lines.Count > shown)
        {
            float trackH = list.Height, thumbH = Math.Max(24 * S, trackH * shown / lines.Count);
            float thumbY = list.Y + (trackH - thumbH) * _top / Math.Max(1, lines.Count - shown);
            int sx = list.Right + (int)(18 * S), sw = Math.Max(2, (int)(6 * S));
            p.Fill(new Rectangle(sx, list.Y, sw, (int)trackH), UiTheme.ScrollTrack);
            p.Fill(new Rectangle(sx, (int)thumbY, sw, (int)thumbH), UiTheme.Scroll);
        }

        if (items.Count != 0)
            DrawHelp(p, items[_row], help);

        // Controls; at the right, the changes waiting for the next start.
        p.Hints(M, H - 42 * S, (EngineTexts.KeysUpDown, EngineTexts.HintChoose), (EngineTexts.KeysLeftRight, EngineTexts.HintChange),
            (EngineTexts.KeysConfirm, EngineTexts.HintSelect), (EngineTexts.KeysTab, EngineTexts.HintTab), (EngineTexts.KeysBack, EngineTexts.HintBack));
        int pending = GameSettings.All.Count(x => x.WaitsForRestart);
        if (pending > 0)
            p.TextRight("◆  " + (pending == 1 ? EngineTexts.OptionsPendingOne.Text : EngineTexts.OptionsPendingMany.Format(pending)),
                W - M, H - 42 * S, UiTheme.Warn, UiTextSize.Small);
    }

    // One setting's row: its label part, its value part (the right part, darker, inside the row).
    private void DrawRow(UiPainter p, Setting s, bool sel, Rectangle r, int inset)
    {
        float S = p.S;
        bool live = s.Available;
        p.Fill(r, sel ? UiTheme.RowSel : UiTheme.Row);
        if (sel) p.Fill(new Rectangle(r.X, r.Y, Math.Max(2, (int)(4 * S)), r.Height), UiTheme.Gold);
        var v = new Rectangle(r.X + (int)(r.Width * kNamePart), r.Y + inset, (int)(r.Width * (1 - kNamePart)) - inset, r.Height - 2 * inset);
        float cy = r.Y + r.Height / 2f;
        float textY = cy - p.LineHeight(UiTextSize.Normal) / 2;
        float labelX = r.X + 26 * S + (s.IsDependent ? 22 * S : 0);
        if (s.IsDependent)
        {
            // under the line it works with: a small corner before its name
            float cx = labelX - 14 * S;
            p.Fill(new Rectangle((int)cx, (int)(cy - 8 * S), Math.Max(1, (int)(2 * S)), (int)(8 * S)), UiTheme.SectionLine * 2f);
            p.Fill(new Rectangle((int)cx, (int)cy, (int)(8 * S), Math.Max(1, (int)(2 * S))), UiTheme.SectionLine * 2f);
        }
        if (s.Changed)
        {
            // not as in the original game: a small gold square at the row's left
            int d = Math.Max(4, (int)(7 * S));
            p.Fill(new Rectangle(r.X + (int)(11 * S), (int)(cy - d / 2f), d, d), UiTheme.Gold);
        }
        if (s.IconFile != null)
        {
            int isz = (int)(r.Height - 12 * S);
            ModIcon(p, s.IconFile, new Rectangle((int)labelX, (int)(cy - isz / 2f), isz, isz));
            labelX += isz + 12 * S;
        }
        var labelInk = !live ? UiTheme.Faint : sel ? Color.White : UiTheme.Text;
        p.Text(p.Ellipsis(EngineTexts.Label(s), v.X - labelX - 30 * S, UiTextSize.Normal), labelX, textY, labelInk);
        if (s.WaitsForRestart)
            p.Text("◆", v.X - 24 * S, textY, UiTheme.Warn, UiTextSize.Small);

        if (s.Value != null)
        {
            // a value only shown: plain text, nothing to press
            p.Fill(v, UiTheme.Value);
            p.TextCentered(p.Ellipsis(s.Value() ?? "", v.Width - 20 * S, UiTextSize.Normal), v.Center.X, textY, UiTheme.Dim);
        }
        else if (IsReset(s))
        {
            // the reset line: how many settings it puts back, or nothing to put back
            int n = GameSettings.ChangedIn(_tab).Count;
            string label = n == 0 ? EngineTexts.OptionsResetNone.Text : EngineTexts.OptionsResetCount.Format(n);
            bool lit = sel && n > 0;
            p.Fill(v, lit ? UiTheme.Gold : UiTheme.Value);
            if (lit) p.Ringed(v);
            p.TextCentered(p.Ellipsis(label, v.Width - 20 * S, UiTextSize.Normal), v.Center.X, textY,
                n == 0 ? UiTheme.Faint : lit ? UiTheme.ChosenText : UiTheme.Text);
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
            // two cases side by side, the one in use lit and underlined in gold (chosen row: it orange, ringed)
            p.Fill(v, UiTheme.Value);
            int pad = Math.Max(2, (int)(3 * S));
            for (int c = 0; c < 2; c++)
            {
                var cr = new Rectangle(v.X + pad + c * ((v.Width - 2 * pad) / 2), v.Y + pad, (v.Width - 2 * pad) / 2, v.Height - 2 * pad);
                bool onCase = (s.Current != 0) == (c == 1);
                if (sel && c == 0) _leftArrow = cr;
                if (sel && c == 1) _rightArrow = cr;
                bool gold = onCase && sel && live;
                if (onCase) p.Fill(cr, gold ? UiTheme.Gold : UiTheme.CaseOn);
                if (gold) p.Ringed(cr);
                else if (onCase)
                    p.Fill(new Rectangle(cr.X, cr.Bottom - Math.Max(2, (int)(3 * S)), cr.Width, Math.Max(2, (int)(3 * S))), live ? UiTheme.Gold : UiTheme.Faint);
                p.TextCentered(EngineTexts.Choice(s, c), cr.Center.X, textY,
                    !live ? UiTheme.Faint : onCase ? (gold ? UiTheme.ChosenText : UiTheme.CaseOnText) : UiTheme.Dim);
            }
        }
        else
        {
            // a choice: ◂ value ▸ across the value part (chosen row: orange, ringed)
            bool gold = sel && live;
            p.Fill(v, gold ? UiTheme.Gold : UiTheme.Value);
            if (gold) p.Ringed(v);
            float aw = 48 * S;
            var la = new Rectangle(v.X, v.Y, (int)aw, v.Height);
            var ra = new Rectangle(v.Right - (int)aw, v.Y, (int)aw, v.Height);
            if (sel) { _leftArrow = la; _rightArrow = ra; }
            var arrowCol = !live ? UiTheme.Faint : gold ? UiTheme.ChosenText : UiTheme.ArrowInk;
            p.Triangle(new Vector2(la.Center.X, cy), -1, 15 * S, arrowCol);
            p.Triangle(new Vector2(ra.Center.X, cy), 1, 15 * S, arrowCol);
            // a long one in smaller letters, up to the arrows, rather than cut
            string val = EngineTexts.Choice(s, s.Current);
            var size = p.Measure(val, UiTextSize.Normal).X <= v.Width - 2 * aw - 8 * S ? UiTextSize.Normal : UiTextSize.Small;
            float room = v.Width - 2 * aw + (size == UiTextSize.Small ? 22 * S : -8 * S);
            float valY = textY + (p.LineHeight(UiTextSize.Normal) - p.LineHeight(size)) / 2;
            p.TextCentered(p.Ellipsis(val, room, size), v.Center.X, valY, !live ? UiTheme.Faint : gold ? UiTheme.ChosenText : UiTheme.Text, size);
        }
    }

    // The help of the chosen setting: its name, its picture (an HD effect), what it does, then together under it what
    // it works with, the original game's choice and when a change applies. A long text first makes the picture
    // smaller, then its letters; on a touch screen, past that, a finger reads on.
    private void DrawHelp(UiPainter p, Setting s, Rectangle help)
    {
        _help = help;
        if (_helpOf != s)
            (_helpOf, _helpRead) = (s, 0);
        float S = p.S;
        float hx = help.X + 28 * S, hy = help.Y + 26 * S, hw = help.Width - 56 * S, bottom = help.Bottom - 22 * S;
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

        // the notes under the text, measured first: they always show
        bool choice = s.Run == null && s.Value == null && !IsReset(s);
        string needs = !s.Available && s.Needs != null ? s.Needs() : null;
        bool original = choice && s.Original >= 0 && s.Original < s.Choices.Length;
        float small = p.LineHeight(UiTextSize.Small), normal = p.LineHeight(UiTextSize.Normal);
        bool changed = s.Changed;
        var note = original
            ? p.Wrap(changed ? EngineTexts.OptionsChangedNote.Format(EngineTexts.Choice(s, s.Original))
                             : EngineTexts.OptionsOriginal.Format(EngineTexts.Choice(s, s.Original)), hw - 18 * S, UiTextSize.Small)
            : new List<string>();
        float notesH = (needs != null ? p.Wrap(needs, hw, UiTextSize.Normal).Count * normal + 8 * S : 0)
                     + (original ? note.Count * small + 8 * S : 0) + (choice ? 14 * S + (s.NeedsRestart ? normal : small) : 0);

        // the text whole: the picture smaller (down to about a quarter), then the text smaller, then no picture
        string text = EngineTexts.Help(s);
        var kind = Hd.EffectPreviews.Of(s.Key);
        float room = bottom - hy - notesH - 12 * S;
        float ph = 0;
        var size = UiTextSize.Normal;
        float Need(UiTextSize z) => p.Wrap(text, hw, z).Count * p.LineHeight(z);
        if (kind != null)
        {
            float full = Math.Min(hw * 9 / 16f, room * 0.5f), least = Math.Min(full, room * 0.28f);
            ph = -1;
            foreach (var z in new[] { UiTextSize.Normal, UiTextSize.Small })
            {
                float fit = room - 14 * S - Need(z);
                if (fit >= least) { size = z; ph = Math.Min(full, fit); break; }
            }
            if (ph < 0) { size = UiTextSize.Small; ph = 0; kind = null; }
        }
        bool sample = s.Key is "TouchOpacity" or "TouchSize";
        float least2 = sample ? hw * 0.25f + 14 * S : 0;
        if (kind == null && Need(size) + least2 > room)
            size = UiTextSize.Small;
        if (kind != null)
        {
            var pr = new Rectangle((int)hx, (int)hy, (int)hw, (int)ph);
            p.Fill(pr, UiTheme.Value);
            // the scene drawn live with the settings as they are; while it is made, a word; without one, the picture
            // the game took while playing, else where to play for it
            Hd.EffectPreviews.Ask(kind, pr.Width, pr.Height);
            var state = Hd.EffectPreviews.StateOf(kind);
            var live = state == Hd.EffectPreviews.SceneState.Ready ? Hd.EffectPreviews.PictureOf(kind) : null;
            if (live != null)
            {
                p.Picture(live, pr, kind == Hd.EffectPreviews.Map ? 0f : 0.15f);   // (the hearts and items left out above)
                string badge = EngineTexts.OptionsPreviewLive;
                var bm = p.Measure(badge, UiTextSize.Small);
                var br = new Rectangle(pr.X + (int)(10 * S), pr.Y + (int)(10 * S), (int)(bm.X + 16 * S), (int)(bm.Y + 6 * S));
                p.Fill(br, UiTheme.Panel);
                p.Text(badge, br.X + 8 * S, br.Y + 3 * S, UiTheme.Section, UiTextSize.Small);
            }
            else if (state != Hd.EffectPreviews.SceneState.None)
                p.TextCentered(EngineTexts.OptionsPreviewMaking, pr.Center.X, pr.Center.Y - small / 2, UiTheme.Dim, UiTextSize.Small);
            else if (p.FreshPhoto(Hd.EffectPreviews.File(kind), pr))
            {
                string badge = EngineTexts.OptionsPreview;
                var bm = p.Measure(badge, UiTextSize.Small);
                var br = new Rectangle(pr.X + (int)(10 * S), pr.Y + (int)(10 * S), (int)(bm.X + 16 * S), (int)(bm.Y + 6 * S));
                p.Fill(br, UiTheme.Panel);
                p.Text(badge, br.X + 8 * S, br.Y + 3 * S, UiTheme.Section, UiTextSize.Small);
            }
            else
            {
                // no picture yet: where to play for one, in the middle of the frame
                var where = p.Wrap(kind.Where, pr.Width - 48 * S, UiTextSize.Small, 3);
                float wy = pr.Center.Y - where.Count * small / 2;
                foreach (var l in where)
                {
                    p.TextCentered(l, pr.Center.X, wy, UiTheme.Dim, UiTextSize.Small);
                    wy += small;
                }
            }
            p.Frame(pr, UiTheme.PanelLine, Math.Max(1, (int)(2 * S)));
            hy += ph + 14 * S;
        }
        if (sample)
            hy += TouchSample(p, new Rectangle((int)hx, (int)hy, (int)hw, (int)Math.Clamp(room - Need(size) - 14 * S, hw * 0.25f, hw * 0.42f))) + 14 * S;
        float line = p.LineHeight(size);
        int maxLines = Math.Max(1, (int)((bottom - notesH - hy) / line));
        var all = p.Touching ? p.Wrap(text, hw, size) : null;
        if (all != null && all.Count > maxLines)
        {
            _helpRead = Math.Clamp(_helpRead, 0, (all.Count - maxLines) * line);
            int first = (int)MathF.Round(_helpRead / line);
            for (int i = 0; i < maxLines; i++)
                p.Text(all[first + i], hx, hy + i * line, UiTheme.HelpText, size);
            float track = maxLines * line, thumb = track * maxLines / all.Count;
            int bx = help.Right - (int)(14 * S), bw = Math.Max(2, (int)(5 * S));
            p.Fill(new Rectangle(bx, (int)hy, bw, (int)track), UiTheme.ScrollTrack);
            p.Fill(new Rectangle(bx, (int)(hy + (track - thumb) * first / (all.Count - maxLines)), bw, (int)thumb), UiTheme.Scroll);
            hy += track + 12 * S;
        }
        else
            hy += p.Paragraph(text, hx, hy, hw, UiTheme.HelpText, size, maxLines) + 12 * S;

        if (needs != null)
        {
            hy += p.Paragraph(needs, hx, hy, hw, UiTheme.Warn, UiTextSize.Normal) + 8 * S;
        }
        if (original)
        {
            // a note: a bar at its left; gold when the setting is not as in the original game
            p.Fill(new Rectangle((int)hx, (int)(hy + 3 * S), Math.Max(2, (int)(3 * S)), (int)(note.Count * small - 4 * S)), changed ? UiTheme.Gold : UiTheme.NoteBar);
            foreach (var l in note)
            {
                p.Text(l, hx + 18 * S, hy, changed ? UiTheme.Gold : UiTheme.Dim, UiTextSize.Small);
                hy += small;
            }
            hy += 8 * S;
        }
        if (choice)
        {
            // when a change applies: at once, or at the next start (orange, a diamond)
            p.Fill(new Rectangle((int)hx, (int)(hy), (int)hw, Math.Max(1, (int)(1 * S))), UiTheme.SectionLine);
            hy += 12 * S;
            if (s.NeedsRestart)
                p.Text(p.Ellipsis("◆  " + EngineTexts.OptionsNextStart, hw, p.Measure("◆  " + EngineTexts.OptionsNextStart, UiTextSize.Normal).X > hw ? UiTextSize.Small : UiTextSize.Normal), hx, hy, UiTheme.Warn,
                    p.Measure("◆  " + EngineTexts.OptionsNextStart, UiTextSize.Normal).X > hw ? UiTextSize.Small : UiTextSize.Normal);
            else
                p.Text(EngineTexts.OptionsAtOnce, hx, hy, UiTheme.Dim, UiTextSize.Small);
        }
    }

    // The touch screen's buttons as they are set now, over a bit of grass: how clear and how big they are.
    private static float TouchSample(UiPainter p, Rectangle r)
    {
        var t = SettingsStore.General.Touch;
        float o = t.Opacity / 100f, u = r.Height / 34f * t.Size / 100f;
        p.Fill(r, new Color(72, 152, 56));
        for (int i = 0; i < 24; i++)   // (tufts, a darker green)
            p.Fill(new Rectangle(r.X + (i * 61 + 13) % 97 * (r.Width - 8) / 97, r.Y + (i * 37 + 11) % 89 * (r.Height - 6) / 89, Math.Max(3, r.Width / 60), Math.Max(2, r.Height / 40)), new Color(48, 112, 40));
        float cy = r.Center.Y;
        var cross = new Vector2(r.X + r.Width * 0.3f, cy);
        var arm = Color.White * (o * 0.78f);
        float half = 3.6f * u, reach = 11 * u;
        p.Fill(new Rectangle((int)(cross.X - half), (int)(cy - reach), (int)(2 * half), (int)(2 * reach)), arm);
        p.Fill(new Rectangle((int)(cross.X - reach), (int)(cy - half), (int)(reach - half), (int)(2 * half)), arm);
        p.Fill(new Rectangle((int)(cross.X + half), (int)(cy - half), (int)(reach - half), (int)(2 * half)), arm);
        foreach (var (b, dx, dy) in new[] { (Input.SnesButton.Y, -6.5f, 0f), (Input.SnesButton.A, 6.5f, 0f), (Input.SnesButton.X, 0f, -6.5f), (Input.SnesButton.B, 0f, 6.5f) })
        {
            var at = new Vector2(r.X + r.Width * 0.7f + dx * u, cy + dy * u);
            p.Disc(at, 4.2f * u, Input.TouchPad.ColorOf(b)!.Value * o);
            var m = p.Measure(b.ToString(), UiTextSize.Small);
            p.Text(b.ToString(), at.X - m.X / 2, at.Y - m.Y / 2, Color.White * Input.TouchPad.LetterAlpha, UiTextSize.Small);
        }
        return r.Height;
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
