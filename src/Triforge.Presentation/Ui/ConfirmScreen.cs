using System;
using System.Linq;
using Microsoft.Xna.Framework;

namespace Triforge.Presentation.Ui;

/// <summary>A question before a change: a title, what it does, the keys it brings, the answers.</summary>
internal sealed record Question(string Title, string Text, (string Key, string What)[] Keys, string Yes, string No)
{
    /// <summary>Run on yes, before the change it asks about (the window made bigger first...).</summary>
    public Action Before { get; init; }

    /// <summary>Seconds before the question answers no by itself (0: it waits); <see cref="Text"/>'s {0} shows the seconds left.</summary>
    public double Timeout { get; init; }

    /// <summary>Seconds before a press answers it: one that opens by itself, while the player presses buttons.</summary>
    public double ReadFor { get; init; } = 0.25;

    /// <summary>The yes is chosen first: it changes nothing of the player's.</summary>
    public bool YesFirst { get; init; }

    /// <summary>Run on no: Back, the no button, the time out.</summary>
    public Action OnNo { get; init; }

    /// <summary>Run on Back in its place, when the no does something of its own.</summary>
    public Action OnBack { get; init; }
}

/// <summary>
/// Asks a <see cref="Question"/> in the Triforge look: the yes runs its action, the no, Back or the time out leave
/// things as they are (or run <see cref="Question.OnNo"/>). The no is chosen first, and a press that comes with the
/// opening answers nothing.
/// </summary>
internal sealed class ConfirmScreen : UiScreen
{
    private readonly Question _q;
    private readonly Action _yes;
    private const int kKeyGap = 12;
    private int _cursor = 1;   // the no first: a mistake changes nothing
    private Rectangle _yesRect, _noRect;

    public ConfirmScreen(Question question, Action yes)
    {
        _q = question ?? throw new ArgumentNullException(nameof(question));
        _yes = yes ?? throw new ArgumentNullException(nameof(yes));
        if (question.YesFirst)
            _cursor = 0;
    }

    private void Answer(bool yes)
    {
        Close();
        if (yes)
            _yes();
        else
            _q.OnNo?.Invoke();
    }

    internal override bool TouchSized => true;

    public override void Update(UiInput input)
    {
        if (_q.Timeout > 0 && Age >= _q.Timeout)
        {
            Answer(false);
            return;
        }
        if (Age < _q.ReadFor)
            return;   // a press that came with the opening (or a double press) answers nothing
        if (input.Back)
        {
            if (_q.OnBack != null)
            {
                Close();
                _q.OnBack();
            }
            else
                Answer(false);
            return;
        }
        if ((input.Left || input.Right || input.Up || input.Down) && _q.Yes != null)
            _cursor = 1 - _cursor;
        if (input.MouseMoved)
        {
            if (_q.Yes != null && _yesRect.Contains(input.Mouse)) _cursor = 0;
            if (_noRect.Contains(input.Mouse)) _cursor = 1;
        }
        if (input.Click && _q.Yes != null && _yesRect.Contains(input.Mouse))
            Answer(true);
        else if (input.Click && _noRect.Contains(input.Mouse))
            Answer(false);
        else if (input.Confirm)
            Answer(_cursor == 0);
    }

    private string Text => _q.Timeout > 0 ? string.Format(System.Globalization.CultureInfo.InvariantCulture, _q.Text, Math.Max(1, (int)Math.Ceiling(_q.Timeout - Age))) : _q.Text;

    private static (string, string)[] Hints(bool stacked) => new[] { ((stacked ? EngineTexts.KeysUpDown : EngineTexts.KeysLeftRight).Text, EngineTexts.HintChoose.Text), (EngineTexts.KeysConfirm.Text, EngineTexts.HintSelect.Text), (EngineTexts.KeysBack.Text, EngineTexts.HintBack.Text) };

    public override void Draw(UiPainter p)
    {
        float S = p.S, w = Math.Min(p.Width - 40 * S, 640 * S), pad = 30 * S;
        w = Math.Min(p.Width - 40 * S, Math.Max(w, p.HintsWidth(Hints(false)) + 2 * pad));
        // the normal text, or the small one when the question would not fit the window's height
        var ts = UiTextSize.Normal;
        float h = Height(p, ts, w, pad, out float lh, out float keyW, out float whatW);
        if (h > p.Height - 20 * S)
            h = Height(p, ts = UiTextSize.Small, w, pad, out lh, out keyW, out whatW);
        var box = new Rectangle((int)((p.Width - w) / 2), (int)((p.Height - h) / 2), (int)w, (int)h);
        p.Fill(new Rectangle(0, 0, p.Width, p.Height), Color.Black * 0.55f);
        p.Panel(box);
        float x = box.X + pad, y = box.Y + pad;
        p.Text(p.Ellipsis(_q.Title, w - 2 * pad, UiTextSize.Large), x, y, UiTheme.Section, UiTextSize.Large);
        y += p.LineHeight(UiTextSize.Large) + 14 * S;
        y += p.Paragraph(Text, x, y, w - 2 * pad, UiTheme.Text, ts) + 16 * S;
        foreach (var (key, what) in _q.Keys)
        {
            var kr = new Rectangle((int)x, (int)(y - 2 * S), (int)keyW, (int)(lh + 4 * S));   // (all as wide as the widest)
            p.Fill(kr, UiTheme.KeyCap);
            p.Frame(kr, UiTheme.KeyCapLine, Math.Max(1, (int)(1.5f * S)));
            p.TextCentered(key, kr.Center.X, y, UiTheme.Gold, ts);
            y += Math.Max(lh, p.Paragraph(what, x + keyW + 14 * S, y, whatW, UiTheme.HelpText, ts)) + kKeyGap * S;
        }
        y += 18 * S;
        float bh = ButtonHeight(p);
        float bw = (w - 2 * pad - 20 * S) / 2;
        _yesRect = new Rectangle((int)x, (int)y, (int)bw, (int)bh);
        _noRect = new Rectangle((int)(x + bw + 20 * S), (int)y, (int)bw, (int)bh);
        if (Stacked(p, w - 2 * pad))
        {
            _yesRect.Width = _noRect.Width = (int)(w - 2 * pad);
            _noRect.Location = new Point((int)x, (int)(y + bh + 10 * S));
        }
        if (_q.Yes == null)
        {
            // a refusal: its one button in the middle
            _yesRect = Rectangle.Empty;
            _noRect = new Rectangle((int)(x + (w - 2 * pad - bw) / 2), (int)y, (int)bw, (int)bh);
        }
        else
            Button(p, _yesRect, _q.Yes, _cursor == 0);
        Button(p, _noRect, _q.No, _cursor == 1);
        p.Hints(x, box.Bottom - pad - p.LineHeight(UiTextSize.Small) + 2 * S, Hints(Stacked(p, w - 2 * pad)));
    }

    private static float ButtonHeight(UiPainter p) => Math.Max(44 * p.S, p.LineHeight(UiTextSize.Normal) + 18 * p.S);

    // an answer too long for half the box: one under the other
    private bool Stacked(UiPainter p, float inner) =>
        _q.Yes != null && Math.Max(p.Measure(_q.Yes, UiTextSize.Normal).X, p.Measure(_q.No, UiTextSize.Normal).X) > (inner - 20 * p.S) / 2 - 16 * p.S;

    // the box's height with that text size
    private float Height(UiPainter p, UiTextSize ts, float w, float pad, out float lh, out float keyW, out float whatW)
    {
        float S = p.S;
        lh = p.LineHeight(ts);
        int textLines = p.Wrap(Text, w - 2 * pad, ts).Count;
        keyW = _q.Keys.Length == 0 ? 0 : _q.Keys.Max(k => p.Measure(k.Key, ts).X) + 18 * S;
        float ww = w - 2 * pad - keyW - 14 * S;
        whatW = ww;
        float l = lh;
        float keysH = _q.Keys.Sum(k => Math.Max(1, p.Wrap(k.What, ww, ts).Count) * l + kKeyGap * S);
        return pad + p.LineHeight(UiTextSize.Large) + 14 * S + textLines * lh + 16 * S + keysH + 18 * S + ButtonHeight(p) * (Stacked(p, w - 2 * pad) ? 2 : 1) + (Stacked(p, w - 2 * pad) ? 10 * S : 0)
             + 22 * S + p.LineHeight(UiTextSize.Small) + pad;
    }

    // a button: the chosen one orange, ringed white (the Triforge look)
    private static void Button(UiPainter p, Rectangle r, string text, bool selected)
    {
        p.Fill(r, selected ? UiTheme.Gold : UiTheme.Row);
        if (selected) p.Ringed(r);
        p.TextCentered(p.Ellipsis(text, r.Width - 16 * p.S, UiTextSize.Normal), r.Center.X, r.Y + (r.Height - p.LineHeight(UiTextSize.Normal)) / 2,
            selected ? UiTheme.ChosenText : UiTheme.Text);
    }
}
