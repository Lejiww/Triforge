using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Ui;

using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// The engine's drawing of a menu a mod described (<see cref="ModMenu"/>): its title, its lines one under the other
/// in a scrolling panel (headers, texts, pictures, switches, choices, sliders, buttons, submenus), and on the right
/// the help of the selected line. Up / down skip to the lines the player can use; left / right change a value;
/// A / Enter / a click uses it; the wheel scrolls; B / Escape closes. What a line does is the mod's code: a throw
/// is logged under the mod's id and the line does nothing.
/// </summary>
internal sealed class ModMenuScreen : UiScreen
{
    private readonly ModMenu _menu;
    private readonly Mod _mod;
    private int _sel = -1;
    private float _scroll, _contentH;
    private readonly List<(int line, Rectangle rect)> _hit = new();
    private Rectangle _listRect;

    public override bool KeepsSound => _menu.KeepsSound;

    public ModMenuScreen(ModMenu menu, Mod mod)
    {
        _menu = menu;
        _mod = mod;
        _sel = Next(-1, 1);
    }

    public override bool ShowsGame => false;

    public override void OnClose()
    {
        if (_menu.OnClose != null)
            Safe("OnClose", _menu.OnClose);
    }

    private bool Usable(int i) => i >= 0 && i < _menu.Lines.Count && _menu.Lines[i].Selectable && Enabled(_menu.Lines[i]);

    private bool Enabled(ModMenu.Line l)
    {
        if (l.Enabled == null)
            return true;
        bool on = true;
        Safe("enabled", () => on = l.Enabled());
        return on;
    }

    // The next usable line from i in a direction (wrapping), or -1.
    private int Next(int i, int dir)
    {
        int n = _menu.Lines.Count;
        for (int k = 0; k < n; k++)
        {
            i = ((i + dir) % n + n) % n;
            if (Usable(i))
                return i;
        }
        return -1;
    }

    internal override bool TouchSized => true;
    internal override bool TouchBack => true;

    public override void Update(UiInput input)
    {
        if (input.Back)
        {
            Close();
            return;
        }
        // (texts past the lines that can be chosen, or before them: the page goes there before the choice does)
        bool turned = input.Up && Turn(-1) || input.Down && Turn(1);
        if (input.Up && _sel >= 0 && !turned) _sel = Next(_sel, -1);
        if (input.Down && _sel >= 0 && !turned) _sel = Next(_sel, 1);
        if (_sel >= 0 && !Usable(_sel)) _sel = Next(_sel, 1);
        if (_sel >= 0)
        {
            if (input.Left) Change(_menu.Lines[_sel], -1, false);
            if (input.Right) Change(_menu.Lines[_sel], 1, false);
            if (input.Confirm) Change(_menu.Lines[_sel], 1, true);
        }
        if (input.Wheel != 0)
            _scroll = Math.Clamp(_scroll - input.Wheel * 60, 0, Math.Max(0, _contentH - _listRect.Height));
        if (input.Drag != 0)
            _scroll = Math.Clamp(_scroll - input.Drag, 0, Math.Max(0, _contentH - _listRect.Height));
        foreach (var (line, rect) in _hit)
            if (rect.Contains(input.Mouse) && Usable(line))
            {
                if (input.MouseMoved) _sel = line;
                if (input.Click)
                {
                    _sel = line;
                    var l = _menu.Lines[line];
                    // A click on a slider sets it where the bar was clicked; elsewhere it uses the line.
                    if (l.Kind == ModMenu.Kind.Slider && _sliderBars.TryGetValue(line, out var bar) && bar.Contains(input.Mouse))
                    {
                        int v = l.Min + (int)Math.Round((double)(input.Mouse.X - bar.X) / bar.Width * (l.Max - l.Min) / l.Step) * l.Step;
                        Safe("slider", () => l.SetInt(Math.Clamp(v, l.Min, l.Max)));
                    }
                    // a finger: the name only shows its help, a choice's left half goes back
                    else if (input.Touch && l.Kind is ModMenu.Kind.Toggle or ModMenu.Kind.Choice && input.Mouse.X < rect.X + rect.Width * 0.5f)
                        { }
                    else if (input.Touch && l.Kind == ModMenu.Kind.Choice && input.Mouse.X < rect.X + rect.Width * 0.75f)
                        Change(l, -1, true);
                    else
                        Change(l, 1, true);
                }
            }
        _keepSelectedInView = (input.Up || input.Down) && !turned;
    }

    // Up and Down where no other line can be chosen that way, or the chosen one is out of sight: the page itself moves.
    private bool Turn(int way)
    {
        float last = Math.Max(0, _contentH - _listRect.Height);
        int next = _sel < 0 ? -1 : Next(_sel, way);
        bool away = _sel >= 0 && (way > 0 ? _selY + _selH < _scroll : _selY > _scroll + _listRect.Height);
        if (_sel >= 0 && !away && (way > 0 ? next > _sel : next >= 0 && next < _sel) && !(way < 0 && _selY < _scroll - 1))
            return false;
        float to = Math.Clamp(_scroll + way * _listRect.Height * 0.3f, 0, last);
        if (Math.Abs(to - _scroll) < 1)
            return false;
        _scroll = to;
        return true;
    }

    private float _selY, _selH;   // the chosen line in the page

    private bool _keepSelectedInView = true;
    private readonly Dictionary<int, Rectangle> _sliderBars = new();

    // What left / right / A do to a line.
    private void Change(ModMenu.Line l, int dir, bool press)
    {
        switch (l.Kind)
        {
            case ModMenu.Kind.Toggle:
                Safe(l.Label, () => l.SetBool(!l.GetBool()));
                break;
            case ModMenu.Kind.Choice:
                Safe(l.Label, () =>
                {
                    int n = l.Choices.Length;
                    l.SetInt(((l.GetInt() + dir) % n + n) % n);
                });
                break;
            case ModMenu.Kind.Slider:
                if (!press)
                    Safe(l.Label, () => l.SetInt(Math.Clamp(l.GetInt() + dir * l.Step, l.Min, l.Max)));
                break;
            case ModMenu.Kind.Button:
                if (press)
                    Safe(l.Label, l.Press);
                break;
            case ModMenu.Kind.Submenu:
                if (press)
                    Safe(l.Label, () => UiScreens.Open(new ModMenuScreen(l.Open(), _mod)));
                break;
        }
    }

    private void Safe(string what, Action a)
    {
        try { a(); }
        catch (Exception ex) { ModLog.Error(_mod, $"menu '{_menu.Title}' {what}", ex); }
    }

    private string Read(Func<string> f)
    {
        string s = "";
        Safe("text", () => s = f());
        return s ?? "";
    }

    public override void Draw(UiPainter p)
    {
        float S = p.S, M = 44 * S;
        p.Background();
        p.Glow(new Vector2(p.Width * 0.3f, 60 * S), 520 * S, 160 * S, new Color(80, 200, 230) * 0.10f);
        float lw = p.Logo(M, 22 * S, 46 * S);
        float tx = M + lw + 22 * S;
        float titleW = p.Text(p.Ellipsis(_menu.Title, p.Width - tx - M, UiTextSize.Title), tx, 26 * S, UiTheme.Text, UiTextSize.Title);
        if (_menu.Subtitle.Length != 0)
            p.Text(p.Ellipsis(_menu.Subtitle, p.Width - tx - titleW - M - 20 * S, UiTextSize.Normal), tx + titleW + 20 * S, 40 * S, UiTheme.Dim);

        float top = 96 * S, bottom = p.Height - 64 * S;
        float listW = (p.Width - 2 * M) * 0.6f;
        var list = new Rectangle((int)M, (int)top, (int)listW, (int)(bottom - top));
        var help = new Rectangle((int)(M + listW + 24 * S), (int)top, (int)(p.Width - 2 * M - listW - 24 * S), (int)(bottom - top));
        p.Panel(list);
        p.Panel(help, UiTheme.Gold);
        float pad = 16 * S, inner = list.Width - 2 * pad - 14 * S;
        _listRect = new Rectangle(list.X, (int)(list.Y + pad), list.Width, (int)(list.Height - 2 * pad));

        // Lay the lines out once to know their heights, keep the selected one in view, then draw what is visible.
        var lines = _menu.Lines;
        var heights = new float[lines.Count];
        float total = 0;
        for (int i = 0; i < lines.Count; i++)
        {
            var l = lines[i];
            heights[i] = l.Kind switch
            {
                ModMenu.Kind.Header => p.LineHeight(UiTextSize.Large) + 18 * S,
                ModMenu.Kind.Text when Read(l.Value) is null or "" => 0,
                ModMenu.Kind.Text => p.Wrap(Read(l.Value), inner - 20 * S, UiTextSize.Normal).Count * p.LineHeight(UiTextSize.Normal) + 10 * S,
                ModMenu.Kind.Image => l.Image == null ? 0 : Math.Min(l.Min * S, l.Image.FrameHeight * 8 * S) + 14 * S,
                _ => 50 * S,
            };
            total += heights[i];
        }
        _contentH = total;
        (_selY, _selH) = _sel >= 0 ? (heights.Take(_sel).Sum(), heights[_sel]) : (0, 0);
        if (_keepSelectedInView && _sel >= 0)
        {
            float y0 = _selY;
            if (y0 < _scroll) _scroll = y0;
            if (y0 + heights[_sel] > _scroll + _listRect.Height) _scroll = y0 + heights[_sel] - _listRect.Height;
        }
        _scroll = Math.Clamp(_scroll, 0, Math.Max(0, total - _listRect.Height));

        _hit.Clear();
        _sliderBars.Clear();
        float y = _listRect.Y - _scroll;
        if (p.Touching)   // (under a finger the lines slide out of the panel; else only the whole ones show)
            p.Clip(_listRect);
        for (int i = 0; i < lines.Count; i++)
        {
            float h = heights[i];
            if (p.Touching ? y + h > _listRect.Y && y < _listRect.Bottom : y >= _listRect.Y - 1 && y + h <= _listRect.Bottom + 1)
                DrawLine(p, i, lines[i], new Rectangle((int)(list.X + pad), (int)y, (int)inner, (int)h));
            y += h;
        }
        if (p.Touching)
            p.Clip(null);
        if (total > _listRect.Height)
        {
            float thumbH = Math.Max(24 * S, _listRect.Height * _listRect.Height / total);
            float thumbY = _listRect.Y + (_listRect.Height - thumbH) * _scroll / Math.Max(1, total - _listRect.Height);
            p.Fill(new Rectangle(list.Right - (int)(14 * S), _listRect.Y, (int)(4 * S), _listRect.Height), UiTheme.BarBack);
            p.Fill(new Rectangle(list.Right - (int)(14 * S), (int)thumbY, (int)(4 * S), (int)thumbH), UiTheme.Gold * 0.8f);
        }
        if (lines.Count == 0)
            p.Text(EngineTexts.ModMenuEmpty, list.X + pad, list.Y + pad, UiTheme.Faint);

        // Help of the selected line.
        if (_sel >= 0)
        {
            var l = lines[_sel];
            float hx = help.X + 24 * S, hy = help.Y + 20 * S, hw = help.Width - 44 * S;
            p.Text(p.Ellipsis(l.Label, hw, UiTextSize.Large), hx, hy, UiTheme.Gold, UiTextSize.Large);
            hy += p.LineHeight(UiTextSize.Large) + 10 * S;
            if (!string.IsNullOrEmpty(l.Help))
                p.Paragraph(l.Help, hx, hy, hw, UiTheme.Text, UiTextSize.Normal, (int)((help.Bottom - hy - 20 * S) / p.LineHeight(UiTextSize.Normal)));
        }

        p.Hints(M, p.Height - 42 * S, (EngineTexts.KeysUpDown, EngineTexts.HintChoose), (EngineTexts.KeysLeftRight, EngineTexts.HintChange),
            (EngineTexts.KeysConfirm, EngineTexts.HintSelect), (EngineTexts.KeysBack, EngineTexts.HintBack));
    }

    private void DrawLine(UiPainter p, int i, ModMenu.Line l, Rectangle r)
    {
        float S = p.S;
        bool sel = i == _sel, on = !l.Selectable || Enabled(l);
        float cy = r.Y + r.Height / 2f;
        float ty = cy - p.LineHeight(UiTextSize.Normal) / 2;
        switch (l.Kind)
        {
            case ModMenu.Kind.Header:
                p.Text(l.Label, r.X + 4 * S, r.Y + 8 * S, UiTheme.Teal, UiTextSize.Large);
                p.Fill(new Rectangle(r.X + (int)(4 * S), r.Bottom - (int)(5 * S), r.Width - (int)(8 * S), 1), UiTheme.PanelLine);
                return;
            case ModMenu.Kind.Text:
                p.Paragraph(Read(l.Value), r.X + 10 * S, r.Y + 4 * S, r.Width - 20 * S, UiTheme.Text);
                return;
            case ModMenu.Kind.Image:
                if (l.Image != null)
                {
                    float h = r.Height - 14 * S, w = h * l.Image.FrameWidth / l.Image.FrameHeight;
                    p.Image(l.Image, l.Frame, new Rectangle((int)(r.X + 10 * S), r.Y + (int)(6 * S), (int)w, (int)h));
                }
                return;
        }

        _hit.Add((i, Rectangle.Intersect(r, _listRect)));
        if (sel)
        {
            p.Fill(r, UiTheme.Selection);
            p.Fill(new Rectangle(r.X, r.Y, (int)(3 * S), r.Height), UiTheme.Gold);
        }
        var labelCol = !on ? UiTheme.Faint : sel ? UiTheme.Gold : UiTheme.Text;
        // (a long name goes as far as what the line shows on the right)
        float nameW = l.Kind is ModMenu.Kind.Toggle or ModMenu.Kind.Button or ModMenu.Kind.Submenu ? r.Width - 160 * S : r.Width * 0.5f;
        p.Text(p.Ellipsis(l.Label, nameW, UiTextSize.Normal), r.X + 18 * S, ty, labelCol);
        float right = r.Right - 16 * S;
        switch (l.Kind)
        {
            case ModMenu.Kind.Toggle:
            {
                bool v = false;
                Safe(l.Label, () => v = l.GetBool());
                p.Toggle(right, cy, v, sel);
                p.TextRight(v ? EngineTexts.OptionsOn : EngineTexts.OptionsOff, right - 54 * S, ty, v ? UiTheme.Ok : UiTheme.Dim);
                break;
            }
            case ModMenu.Kind.Choice:
            {
                int v = 0;
                Safe(l.Label, () => v = Math.Clamp(l.GetInt(), 0, l.Choices.Length - 1));
                float boxW = Math.Min(260 * S, r.Width * 0.46f), left = right - boxW;
                var arrow = sel && on ? UiTheme.Gold : UiTheme.Faint;
                p.Arrow(new Vector2(left + 13 * S, cy), -1, 12 * S, arrow);
                p.Arrow(new Vector2(right - 13 * S, cy), 1, 12 * S, arrow);
                float textW = boxW - 52 * S;
                var size = p.Measure(l.Choices[v], UiTextSize.Normal).X <= textW ? UiTextSize.Normal : UiTextSize.Small;   // (a long one smaller)
                p.TextCentered(p.Ellipsis(l.Choices[v], textW, size), left + boxW / 2, cy - p.LineHeight(size) / 2, on ? UiTheme.Text : UiTheme.Faint, size);
                break;
            }
            case ModMenu.Kind.Slider:
            {
                int v = l.Min;
                Safe(l.Label, () => v = Math.Clamp(l.GetInt(), l.Min, l.Max));
                string txt = l.Format != null ? l.Format(v) : v.ToString(System.Globalization.CultureInfo.InvariantCulture);
                string widest = l.Format != null ? l.Format(l.Max) : l.Max.ToString(System.Globalization.CultureInfo.InvariantCulture);
                float valW = Math.Max(p.Measure(widest, UiTextSize.Normal).X, p.Measure(txt, UiTextSize.Normal).X) + 18 * S;
                float barW = Math.Min(220 * S, r.Width * 0.36f);
                var bar = new Rectangle((int)(right - valW - barW), (int)(cy - 3 * S), (int)barW, (int)(6 * S));
                _sliderBars[i] = new Rectangle(bar.X, r.Y, bar.Width, r.Height);
                float f = (float)(v - l.Min) / (l.Max - l.Min);
                p.Fill(bar, UiTheme.BarBack);
                p.Fill(new Rectangle(bar.X, bar.Y, (int)(bar.Width * f), bar.Height), on ? UiTheme.Gold : UiTheme.Faint);
                p.Disc(new Vector2(bar.X + bar.Width * f, cy), 8 * S, sel && on ? UiTheme.Gold : UiTheme.Text);
                p.TextRight(txt, right, ty, on ? UiTheme.Text : UiTheme.Faint);
                break;
            }
            case ModMenu.Kind.Entry:
                if (l.Value != null)
                    p.TextRight(Read(l.Value), right, ty, on ? UiTheme.Text : UiTheme.Faint);
                break;
            case ModMenu.Kind.Button:
            case ModMenu.Kind.Submenu:
            {
                if (l.Kind == ModMenu.Kind.Submenu || l.Leads)
                    p.Arrow(new Vector2(right - 8 * S, cy), 1, 12 * S, sel && on ? UiTheme.Gold : UiTheme.Faint);
                else
                {
                    string b = EngineTexts.ModMenuOk;
                    var m = p.Measure(b, UiTextSize.Normal);
                    var br = new Rectangle((int)(right - m.X - 28 * S), (int)(cy - m.Y / 2 - 5 * S), (int)(m.X + 28 * S), (int)(m.Y + 10 * S));
                    p.Fill(br, sel ? UiTheme.Gold * 0.25f : UiTheme.BarBack);
                    p.Frame(br, sel && on ? UiTheme.Gold : UiTheme.PanelLine, 1);
                    p.Text(b, br.X + 14 * S, br.Y + 5 * S, on ? (sel ? UiTheme.Gold : UiTheme.Text) : UiTheme.Faint);
                }
                break;
            }
        }
    }
}
