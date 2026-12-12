using System;
using System.Linq;
using Microsoft.Xna.Framework;

namespace Triforge.Presentation.Ui;

/// <summary>A question before a change: a title, what it does, the keys it brings, the answers.</summary>
internal sealed record Question(string Title, string Text, (string Key, string What)[] Keys, string Yes, string No)
{
    /// <summary>Run on yes, before the change it asks about (the window made bigger first...).</summary>
    public Action Before { get; init; }
}

/// <summary>Asks a <see cref="Question"/>: the yes runs <see cref="Question"/>'s action, the no or Back leaves things as they are.</summary>
internal sealed class ConfirmScreen : UiScreen
{
    private readonly Question _q;
    private readonly Action _yes;
    private int _cursor = 1;   // the no first: a mistake changes nothing
    private Rectangle _yesRect, _noRect;

    public ConfirmScreen(Question question, Action yes)
    {
        _q = question ?? throw new ArgumentNullException(nameof(question));
        _yes = yes ?? throw new ArgumentNullException(nameof(yes));
    }

    public override void Update(UiInput input)
    {
        if (Age < 0.25)
            return;   // a press that came with the opening (or a double press) answers nothing
        if (input.Back)
        {
            Close();
            return;
        }
        if ((input.Left || input.Right || input.Up || input.Down) && _q.Yes != null)
            _cursor = 1 - _cursor;
        if (input.MouseMoved)
        {
            if (_q.Yes != null && _yesRect.Contains(input.Mouse)) _cursor = 0;
            if (_noRect.Contains(input.Mouse)) _cursor = 1;
        }
        if (input.Confirm || input.Click && (_q.Yes != null && _yesRect.Contains(input.Mouse) || _noRect.Contains(input.Mouse)))
        {
            Close();
            if (_cursor == 0)
                _yes();
        }
    }

    public override void Draw(UiPainter p)
    {
        float S = p.S, w = Math.Min(p.Width - 40 * S, 640 * S), pad = 30 * S;
        // the normal text, or the small one when the question would not fit the window's height
        var ts = UiTextSize.Normal;
        float h = Height(p, ts, w, pad, out float lh, out float keyW, out float whatW);
        if (h > p.Height - 20 * S)
            h = Height(p, ts = UiTextSize.Small, w, pad, out lh, out keyW, out whatW);
        var box = new Rectangle((int)((p.Width - w) / 2), (int)((p.Height - h) / 2), (int)w, (int)h);
        p.Fill(new Rectangle(0, 0, p.Width, p.Height), new Color(0, 0, 0) * 0.55f);
        p.Fill(box, new Color(14, 11, 30));
        p.Frame(box, UiTheme.PanelLine, 1);
        p.Fill(new Rectangle(box.X, box.Y, box.Width, (int)(3 * S)), UiTheme.Gold);
        float x = box.X + pad, y = box.Y + pad;
        p.Text(_q.Title, x, y, UiTheme.Gold, UiTextSize.Large);
        y += p.LineHeight(UiTextSize.Large) + 14 * S;
        y += p.Paragraph(_q.Text, x, y, w - 2 * pad, UiTheme.Text, ts) + 16 * S;
        foreach (var (key, what) in _q.Keys)
        {
            var kr = new Rectangle((int)x, (int)(y - 2 * S), (int)(p.Measure(key, ts).X + 18 * S), (int)(lh + 4 * S));
            p.Fill(kr, UiTheme.BarBack);
            p.Frame(kr, UiTheme.PanelLine, 1);
            p.Text(key, x + 9 * S, y, UiTheme.Gold, ts);
            y += Math.Max(lh, p.Paragraph(what, x + keyW + 14 * S, y, whatW, UiTheme.Text, ts)) + 6 * S;
        }
        y += 24 * S;
        float bw = (w - 2 * pad - 20 * S) / 2;
        _yesRect = new Rectangle((int)x, (int)y, (int)bw, (int)(42 * S));
        _noRect = new Rectangle((int)(x + bw + 20 * S), (int)y, (int)bw, (int)(42 * S));
        if (_q.Yes == null)
        {
            // a refusal: its one button in the middle
            _yesRect = Rectangle.Empty;
            _noRect = new Rectangle((int)(x + (w - 2 * pad - bw) / 2), (int)y, (int)bw, (int)(42 * S));
        }
        else
            Button(p, _yesRect, _q.Yes, _cursor == 0);
        Button(p, _noRect, _q.No, _cursor == 1);
    }

    // the box's height with that text size
    private float Height(UiPainter p, UiTextSize ts, float w, float pad, out float lh, out float keyW, out float whatW)
    {
        float S = p.S;
        lh = p.LineHeight(ts);
        int textLines = p.Wrap(_q.Text, w - 2 * pad, ts).Count;
        keyW = _q.Keys.Length == 0 ? 0 : _q.Keys.Max(k => p.Measure(k.Key, ts).X) + 18 * S;
        float ww = w - 2 * pad - keyW - 14 * S;
        whatW = ww;
        float l = lh;
        float keysH = _q.Keys.Sum(k => Math.Max(1, p.Wrap(k.What, ww, ts).Count) * l + 6 * S);
        return pad + p.LineHeight(UiTextSize.Large) + 14 * S + textLines * lh + 16 * S + keysH + 24 * S + 50 * S + pad;
    }

    private static void Button(UiPainter p, Rectangle r, string text, bool selected)
    {
        p.Fill(r, selected ? UiTheme.Gold * 0.25f : UiTheme.BarBack);
        p.Frame(r, selected ? UiTheme.Gold : UiTheme.PanelLine, 1);
        p.TextCentered(text, r.Center.X, r.Y + (r.Height - p.LineHeight(UiTextSize.Normal)) / 2, selected ? UiTheme.Gold : UiTheme.Text);
    }
}
