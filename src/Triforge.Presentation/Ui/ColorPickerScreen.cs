using System;
using Microsoft.Xna.Framework;

namespace Triforge.Presentation.Ui;

/// <summary>
/// Picks a color the Super Nintendo can show (5 bits per channel, BGR555): a square of shades (saturation across,
/// brightness up), a bar of hues, ready colors, and a preview drawn by the one who asks. Arrows move in the square,
/// L / R (Q / E) turn the hue, X / Y the ready colors, Select the original color; Enter / A keeps the color, Esc / B
/// leaves it as it was. The mouse points and drags.
/// </summary>
internal sealed class ColorPickerScreen : UiScreen
{
    private const int Steps = 32;     // the square's shades per side: the console's 32 levels
    private const int Hues = 96;      // the bar's hues

    private readonly string _title, _help;
    private readonly int _original;                       // BGR555
    private readonly int[] _ready;                        // BGR555, the first the original
    private readonly Action<int> _done;                   // the color kept (BGR555), -1 for the original
    private readonly Action<UiPainter, Rectangle, int> _preview;

    private int _hue, _sat, _val;                         // 0..Hues-1, 0..Steps-1, 0..Steps-1
    private int _exact = -1;                              // a color given exactly (the original, a ready one) until the cursor moves
    private int _readyAt = -1;                            // the ready color last picked with X / Y
    private int _cursor;                                  // the buttons: 0 OK, 1 Original, 2 Cancel (-1: none)
    private bool _dragSquare, _dragHue;
    private Rectangle _square, _bar, _okRect, _origRect, _cancelRect;
    private readonly Rectangle[] _readyRects;

    /// <param name="current">The color now (BGR555), -1 for the original.</param>
    /// <param name="ready">Ready colors offered after the original (BGR555).</param>
    /// <param name="done">Run with the color kept (BGR555), -1 when it is the original.</param>
    /// <param name="preview">Draws the preview of a color (BGR555) in a box.</param>
    public ColorPickerScreen(string title, string help, int current, int original, int[] ready, Action<int> done,
                             Action<UiPainter, Rectangle, int> preview)
    {
        _title = title;
        _help = help;
        _original = original & 0x7fff;
        _ready = new int[ready.Length + 1];
        _ready[0] = _original;
        Array.Copy(ready, 0, _ready, 1, ready.Length);
        _readyRects = new Rectangle[_ready.Length];
        _done = done ?? throw new ArgumentNullException(nameof(done));
        _preview = preview;
        SetFrom(current >= 0 ? current & 0x7fff : _original);
        _cursor = -1;
    }

    /// <summary>The color chosen now (BGR555).</summary>
    public int Color555 => _exact >= 0 ? _exact : Snes(_hue, _sat, _val);

    internal override bool TouchSized => true;
    internal override bool TakesDrag => true;

    public override void Update(UiInput input)
    {
        if (Age < 0.25)
            return;   // the press that opened the screen picks nothing
        if (input.Back)
        {
            Close();
            return;
        }
        if (input.Left || input.Right || input.Up || input.Down || input.PrevTab || input.NextTab)
        {
            if (input.Left) _sat = Math.Max(0, _sat - 1);
            if (input.Right) _sat = Math.Min(Steps - 1, _sat + 1);
            if (input.Up) _val = Math.Min(Steps - 1, _val + 1);
            if (input.Down) _val = Math.Max(0, _val - 1);
            if (input.PrevTab) _hue = (_hue + Hues - 1) % Hues;
            if (input.NextTab) _hue = (_hue + 1) % Hues;
            _exact = -1;
            _cursor = -1;
        }
        if (input.PageUp || input.PageDown)
        {
            int n = _ready.Length;
            _readyAt = ((_readyAt < 0 ? (input.PageDown ? -1 : 0) : _readyAt) + (input.PageDown ? 1 : -1) + n) % n;
            SetFrom(_ready[_readyAt]);
            _cursor = -1;
        }
        if (input.Select)
            SetFrom(_original);

        // the mouse: drag in the square or the bar, click a ready color or a button
        if (input.Click)
        {
            _dragSquare = _square.Contains(input.Mouse);
            _dragHue = _bar.Contains(input.Mouse);
            for (int i = 0; i < _readyRects.Length; i++)
                if (_readyRects[i].Contains(input.Mouse))
                {
                    _readyAt = i;
                    SetFrom(_ready[i]);
                }
            if (_okRect.Contains(input.Mouse)) { Keep(); return; }
            if (_origRect.Contains(input.Mouse)) { SetFrom(_original); Keep(); return; }
            if (_cancelRect.Contains(input.Mouse)) { Close(); return; }
        }
        if (!input.MouseDown)
            _dragSquare = _dragHue = false;
        if (_dragSquare && _square.Width > 0)
        {
            _exact = -1;
            _sat = Math.Clamp((input.Mouse.X - _square.X) * Steps / _square.Width, 0, Steps - 1);
            _val = Math.Clamp(Steps - 1 - (input.Mouse.Y - _square.Y) * Steps / _square.Height, 0, Steps - 1);
        }
        if (_dragHue && _bar.Height > 0)
            (_exact, _hue) = (-1, Math.Clamp((input.Mouse.Y - _bar.Y) * Hues / _bar.Height, 0, Hues - 1));
        if (input.MouseMoved)
            _cursor = _okRect.Contains(input.Mouse) ? 0 : _origRect.Contains(input.Mouse) ? 1 : _cancelRect.Contains(input.Mouse) ? 2 : _cursor;

        if (input.Confirm)
        {
            if (_cursor == 1) SetFrom(_original);
            if (_cursor == 2) { Close(); return; }
            Keep();
        }
    }

    private void Keep()
    {
        Close();
        int c = Color555;
        _done(c == _original ? -1 : c);
    }

    public override void Draw(UiPainter p)
    {
        float S = p.S, pad = 28 * S;
        float w = Math.Min(p.Width - 40 * S, 760 * S), h = Math.Min(p.Height - 40 * S, 540 * S);
        var box = new Rectangle((int)((p.Width - w) / 2), (int)((p.Height - h) / 2), (int)w, (int)h);
        p.Fill(new Rectangle(0, 0, p.Width, p.Height), new Color(0, 0, 0) * 0.55f);
        p.Fill(box, new Color(14, 11, 30));
        p.Frame(box, UiTheme.PanelLine, 1);
        p.Fill(new Rectangle(box.X, box.Y, box.Width, (int)(3 * S)), UiTheme.Gold);

        float x = box.X + pad, y = box.Y + pad;
        p.Text(_title, x, y, UiTheme.Gold, UiTextSize.Large);
        y += p.LineHeight(UiTextSize.Large) + 14 * S;

        // the square and the bar, the preview and the ready colors on their right
        float bottomBar = 42 * S + 16 * S + p.LineHeight(UiTextSize.Small) + 12 * S;
        float side = Math.Min(box.Bottom - pad - bottomBar - y, w * 0.42f);
        _square = new Rectangle((int)x, (int)y, (int)side, (int)side);
        for (int v = 0; v < Steps; v++)
            for (int s = 0; s < Steps; s++)
                p.Fill(Cell(_square, s, Steps - 1 - v, Steps, Steps), new Color(LinkHeads.Rgba(Snes(_hue, s, v))));
        p.Frame(_square, UiTheme.PanelLine, 1);
        var at = new Vector2(_square.X + (_sat + 0.5f) * side / Steps, _square.Y + (Steps - 1 - _val + 0.5f) * side / Steps);
        float cell = side / Steps;
        p.Frame(new Rectangle((int)(at.X - cell), (int)(at.Y - cell), (int)(cell * 2), (int)(cell * 2)), Color.White, Math.Max(1, (int)(2 * S)));

        _bar = new Rectangle((int)(_square.Right + 16 * S), _square.Y, (int)(26 * S), _square.Height);
        for (int i = 0; i < Hues; i++)
            p.Fill(Cell(_bar, 0, i, 1, Hues), new Color(LinkHeads.Rgba(Snes(i, Steps - 1, Steps - 1))));
        p.Frame(_bar, UiTheme.PanelLine, 1);
        float hy = _bar.Y + (_hue + 0.5f) * _bar.Height / Hues;
        p.Fill(new Rectangle(_bar.X - (int)(4 * S), (int)(hy - 2 * S), _bar.Width + (int)(8 * S), (int)(4 * S)), Color.White);

        float rx = _bar.Right + 28 * S, rw = box.Right - pad - rx;
        var pv = new Rectangle((int)rx, _square.Y, (int)rw, (int)(side * 0.42f));
        p.Fill(pv, UiTheme.BarBack);
        p.Frame(pv, UiTheme.PanelLine, 1);
        _preview?.Invoke(p, pv, Color555);

        // the color chosen, as the console has it
        float ry = pv.Bottom + 12 * S;
        int c = Color555;
        var sw = new Rectangle((int)rx, (int)ry, (int)(40 * S), (int)(28 * S));
        p.Fill(sw, new Color(LinkHeads.Rgba(c)));
        p.Frame(sw, UiTheme.PanelLine, 1);
        uint rgb = LinkHeads.Rgba(c);
        p.Text($"#{rgb & 0xff:X2}{rgb >> 8 & 0xff:X2}{rgb >> 16 & 0xff:X2}" + (c == _original ? "  " + EngineTexts.ColorOriginal.Text : ""),
               sw.Right + 12 * S, ry + 2 * S, UiTheme.Text);
        ry += 28 * S + 14 * S;

        // ready colors
        int perRow = Math.Max(1, (int)((rw + 8 * S) / (34 * S)));
        float rs = 26 * S;
        for (int i = 0; i < _ready.Length; i++)
        {
            var r = new Rectangle((int)(rx + i % perRow * 34 * S), (int)(ry + i / perRow * 34 * S), (int)rs, (int)rs);
            _readyRects[i] = r;
            p.Fill(r, new Color(LinkHeads.Rgba(_ready[i])));
            p.Frame(r, _ready[i] == c ? UiTheme.Gold : UiTheme.PanelLine, _ready[i] == c ? Math.Max(1, (int)(2 * S)) : 1);
        }
        ry += ((_ready.Length + perRow - 1) / perRow) * 34 * S + 8 * S;
        if (!string.IsNullOrEmpty(_help) && ry < _square.Bottom)
            p.Paragraph(_help, rx, ry, rw, UiTheme.Dim, UiTextSize.Small, Math.Max(1, (int)((_square.Bottom - ry) / p.LineHeight(UiTextSize.Small))));

        // the buttons and the keys
        float by = _square.Bottom + 16 * S;
        float bw = (w - 2 * pad - 2 * 16 * S) / 3;
        _okRect = new Rectangle((int)x, (int)by, (int)bw, (int)(42 * S));
        _origRect = new Rectangle((int)(x + bw + 16 * S), (int)by, (int)bw, (int)(42 * S));
        _cancelRect = new Rectangle((int)(x + 2 * (bw + 16 * S)), (int)by, (int)bw, (int)(42 * S));
        Button(p, _okRect, EngineTexts.ColorKeep, _cursor is 0 or -1);
        Button(p, _origRect, EngineTexts.ColorOriginal, _cursor == 1);
        Button(p, _cancelRect, EngineTexts.ColorCancel, _cursor == 2);
        p.Hints(x, by + 42 * S + 12 * S, (EngineTexts.KeysArrows, EngineTexts.HintShade), (EngineTexts.KeysTab, EngineTexts.HintHue),
            (EngineTexts.KeysPages, EngineTexts.HintReady));
    }

    // Cell (x, y) of a box cut in nx by ny cells, the cells meeting exactly.
    private static Rectangle Cell(Rectangle box, int x, int y, int nx, int ny)
    {
        int x0 = box.X + x * box.Width / nx, x1 = box.X + (x + 1) * box.Width / nx;
        int y0 = box.Y + y * box.Height / ny, y1 = box.Y + (y + 1) * box.Height / ny;
        return new Rectangle(x0, y0, x1 - x0, y1 - y0);
    }

    private static void Button(UiPainter p, Rectangle r, string text, bool selected)
    {
        p.Fill(r, selected ? UiTheme.Gold * 0.25f : UiTheme.BarBack);
        p.Frame(r, selected ? UiTheme.Gold : UiTheme.PanelLine, 1);
        p.TextCentered(text, r.Center.X, r.Y + (r.Height - p.LineHeight(UiTextSize.Normal)) / 2, selected ? UiTheme.Gold : UiTheme.Text);
    }

    // The square and the bar's place nearest a color (its hue kept when it has none: a grey).
    private void SetFrom(int c)
    {
        _exact = c & 0x7fff;
        float r = (c & 31) / 31f, g = (c >> 5 & 31) / 31f, b = (c >> 10 & 31) / 31f;
        float max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b)), d = max - min;
        if (d > 0)
        {
            float hh = max == r ? (g - b) / d : max == g ? 2 + (b - r) / d : 4 + (r - g) / d;
            _hue = ((int)Math.Round((hh < 0 ? hh + 6 : hh) / 6 * Hues)) % Hues;
        }
        _sat = max > 0 ? (int)Math.Round(d / max * (Steps - 1)) : 0;
        _val = (int)Math.Round(max * (Steps - 1));
    }

    // A hue, saturation and brightness place as the console's color (BGR555).
    private static int Snes(int hue, int sat, int val)
    {
        float h = hue * 6f / Hues, s = sat / (float)(Steps - 1), v = val / (float)(Steps - 1);
        int i = (int)h % 6;
        float f = h - (int)h, pp = v * (1 - s), q = v * (1 - s * f), t = v * (1 - s * (1 - f));
        (float r, float g, float b) = i switch
        {
            0 => (v, t, pp), 1 => (q, v, pp), 2 => (pp, v, t), 3 => (pp, q, v), 4 => (t, pp, v), _ => (v, pp, q),
        };
        int R = (int)Math.Round(r * 31), G = (int)Math.Round(g * 31), B = (int)Math.Round(b * 31);
        return R | G << 5 | B << 10;
    }
}
