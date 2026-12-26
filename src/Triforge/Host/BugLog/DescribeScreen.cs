using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;

namespace Triforge.Host;

/// <summary>
/// What the player says of a bug before its report is made: a name if they want one, and what happened, which is needed.
/// Typed on the keyboard, or on the keys drawn under the fields with a controller or a finger. Gone back, what was typed is
/// there again the next time.
/// </summary>
internal sealed class DescribeScreen : UiScreen
{
    private const int kName = 0, kWhat = 1, kKeys = 2;   // the rows: the two fields, the keys' rows when shown, then the buttons
    private const int kMostName = 60, kMostWhat = 1000, kLines = 4;
    private const string kShift = "Shift", kSpace = "Space", kDelete = "Delete";

    private static readonly string[][] s_keys = new[] { "1234567890", "qwertyuiop", "asdfghjkl'", "zxcvbnm,.?" }
        .Select(r => r.Select(c => c.ToString()).ToArray()).Append(new[] { kShift, kSpace, kDelete }).ToArray();

    private static readonly string[] s_text = { "", "" };   // typed and not reported yet

    private readonly Action<string, string> _done;
    private readonly List<(Rectangle At, int Row, int Column)> _hit = new();
    private int _row = kName, _column, _field = kName;
    private bool _shift, _drawn, _missing;
    private KeyboardState _before = PlayerKeys.State;
    private double _nextDelete;

    /// <param name="done">the name ("" when none was given) and what happened</param>
    public DescribeScreen(Action<string, string> done) => _done = done;

    public override bool TakesKeyboard => true;
    public override bool DimsGame => false;   // (the moment stays in sight while it is described)
    internal override bool TouchSized => true;

    private int Buttons => _drawn ? kKeys + s_keys.Length : kKeys;

    private int Columns(int row) => row == Buttons ? 2 : row >= kKeys ? s_keys[row - kKeys].Length : 1;

    // ---------------------------------------------------------------- the player's

    public override void Update(UiInput input)
    {
        var kb = input.Keyboard;
        bool typing = kb.GetPressedKeyCount() != 0;   // (its letters are the game's buttons too: only what it types counts)
        bool K(Keys k) => kb.IsKeyDown(k) && !_before.IsKeyDown(k);
        bool enter = K(Keys.Enter), escape = K(Keys.Escape), tab = K(Keys.Tab), paste = K(Keys.V) && (kb.IsKeyDown(Keys.LeftControl) || kb.IsKeyDown(Keys.RightControl));
        bool delete = K(Keys.Back);
        if (delete)
            _nextDelete = Age + UiScreens.RepeatDelay;
        else if (kb.IsKeyDown(Keys.Back) && Age >= _nextDelete)
            (delete, _nextDelete) = (true, Age + 0.04);
        _before = kb;
        if (Age < 0.25)
            return;
        if (typing)
        {
            if (escape)
            {
                Close();
                return;
            }
            Type(paste ? Clipboard.Text : input.Text);
            if (delete)
                Delete();
            if (kb.IsKeyDown(Keys.Up) && input.Up || kb.IsKeyDown(Keys.Down) && input.Down || tab)
                Move(kb.IsKeyDown(Keys.Up) ? -1 : 1);
            if (kb.IsKeyDown(Keys.Left) && input.Left)
                Side(-1);
            if (kb.IsKeyDown(Keys.Right) && input.Right)
                Side(1);
            if (enter && _row == kName)
                Move(1);
            else if (enter)
                Press(_row >= kKeys ? _row : Buttons, _row >= kKeys ? _column : 0);
        }
        else
        {
            Type(input.Text);   // (a letter let go within the frame)
            if (input.Back && !input.RightClick)
            {
                Close();
                return;
            }
            if (input.PageUp) Delete();
            if (input.PageDown) Type(" ");
            if (input.Up) Move(-1);
            if (input.Down) Move(1);
            if (input.Left) Side(-1);
            if (input.Right) Side(1);
            if (input.Confirm) Press(_row, _column);
        }
        if (input.Click)
            foreach (var (at, row, column) in _hit)
                if (at.Contains(input.Mouse))
                {
                    if (row < kKeys)
                        Go(row, 0);
                    else
                        Press(row, column);
                    break;
                }
    }

    private void Move(int way)
    {
        int row = (_row + way + Buttons + 1) % (Buttons + 1);
        // (from a row of keys to a shorter or longer one: the key under it)
        Go(row, _row >= kKeys && row >= kKeys && row < Buttons ? _column * Columns(row) / Columns(_row) : 0);
    }

    private void Side(int way) => _column = (_column + way + Columns(_row)) % Columns(_row);

    private void Go(int row, int column)
    {
        (_row, _column) = (row, column);
        if (row < kKeys)
            _field = row;
    }

    private void Press(int row, int column)
    {
        if (row < kKeys)
        {
            if (_drawn)
                Go(kKeys + 1, 0);
            else
                Move(1);
            return;
        }
        if (row == Buttons)
        {
            if (column == 1)
                Close();
            else
                Done();
            return;
        }
        (_row, _column) = (row, column);
        switch (s_keys[row - kKeys][column])
        {
            case kShift: _shift = !_shift; break;
            case kSpace: Type(" "); break;
            case kDelete: Delete(); break;
            case var key:
                Type(_shift ? key.ToUpperInvariant() : key);
                _shift = false;
                break;
        }
    }

    private void Type(string typed)
    {
        if (string.IsNullOrEmpty(typed))
            return;
        if (_row == Buttons)
            Go(_field, 0);
        string text = s_text[_field] + new string(typed.Select(c => char.IsControl(c) ? ' ' : c).ToArray());
        int most = _field == kName ? kMostName : kMostWhat;
        s_text[_field] = text.Length > most ? text[..most] : text;
        _missing = false;
    }

    private void Delete()
    {
        string t = s_text[_field];
        if (t.Length != 0)
            s_text[_field] = t[..^(t.Length > 1 && char.IsLowSurrogate(t[^1]) ? 2 : 1)];
    }

    private void Done()
    {
        string name = s_text[kName].Trim(), what = s_text[kWhat].Trim();
        if (what.Length == 0)
        {
            _missing = true;
            Go(kWhat, 0);
            return;
        }
        Close();
        _done(name, what);
    }

    /// <summary>The report was kept: the next one begins empty.</summary>
    public static void Forget() => (s_text[kName], s_text[kWhat]) = ("", "");

    // ---------------------------------------------------------------- drawn

    public override void Draw(UiPainter p)
    {
        bool drawn = p.Touching || InputDevice.IsController;
        if (drawn != _drawn)
        {
            _drawn = drawn;
            Go(_field, 0);
        }
        float S = p.S, pad = 24 * S, gap = 6 * S, w = Math.Min(p.Width - 24 * S, 760 * S), inner = w - 2 * pad;
        float lh = p.LineHeight(UiTextSize.Normal), small = p.LineHeight(UiTextSize.Small), title = p.LineHeight(UiTextSize.Large);
        float bh = Math.Max(lh + 14 * S, p.FingerHeight), hints = p.Touching ? 0 : small + 14 * S;
        int lines = p.Height < 600 * S ? 2 : kLines;
        float rest = 2 * pad + title + 10 * S + 2 * (small + 4 * S) + lh + 12 * S + lines * lh + 12 * S + 2 * 10 * S + 12 * S + bh + hints;
        float kh = drawn ? Math.Min(Math.Max(lh + 10 * S, p.FingerHeight), (p.Height - 16 * S - rest) / s_keys.Length - gap) : 0;
        float h = rest + (drawn ? s_keys.Length * (kh + gap) : 0);
        var box = new Rectangle((int)((p.Width - w) / 2), (int)Math.Max(4 * S, (p.Height - h) / 2), (int)w, (int)h);
        p.Panel(box);
        _hit.Clear();
        float x = box.X + pad, y = box.Y + pad;
        p.Text(EngineTexts.DescribeTitle, x, y, UiTheme.Section, UiTextSize.Large);
        p.TextRight(ReportBug.Count, x + inner, y, UiTheme.Dim, UiTextSize.Large);
        y += title + 10 * S;
        y = Field(p, kName, EngineTexts.DescribeName, x, y, inner, 1) + 10 * S;
        y = Field(p, kWhat, _missing ? EngineTexts.DescribeMissing : EngineTexts.DescribeWhat, x, y, inner, lines) + 10 * S;
        for (int r = 0; drawn && r < s_keys.Length; r++, y += kh + gap)
        {
            float kw = (inner - gap * (s_keys[r].Length - 1)) / s_keys[r].Length;
            for (int c = 0; c < s_keys[r].Length; c++)
            {
                string key = s_keys[r][c];
                string label = key switch { kShift => EngineTexts.DescribeShift, kSpace => EngineTexts.DescribeSpace, kDelete => EngineTexts.DescribeDelete, _ => _shift ? key.ToUpperInvariant() : key };
                Button(p, new Rectangle((int)(x + c * (kw + gap)), (int)y, (int)kw, (int)kh), label, kKeys + r, c, key == kShift && _shift);
            }
        }
        y += 12 * S;
        float bw = (inner - 16 * S) / 2;
        Button(p, new Rectangle((int)x, (int)y, (int)bw, (int)bh), EngineTexts.ReportThis, Buttons, 0, false);
        Button(p, new Rectangle((int)(x + bw + 16 * S), (int)y, (int)bw, (int)bh), EngineTexts.PauseBack, Buttons, 1, false);
        y += bh + 10 * S;
        if (drawn)
            p.Hints(x, y, (EngineTexts.KeysConfirm, EngineTexts.HintSelect), ("Y", EngineTexts.DescribeDelete), ("X", EngineTexts.DescribeSpace), (EngineTexts.KeysBack, EngineTexts.HintBack));
        else
            p.Hints(x, y, ("Tab", EngineTexts.HintChoose), ("Enter", EngineTexts.HintSelect), ("Esc", EngineTexts.HintBack));
    }

    private float Field(UiPainter p, int field, string label, float x, float y, float width, int lines)
    {
        float S = p.S, lh = p.LineHeight(UiTextSize.Normal);
        p.Text(label, x, y, field == kWhat && _missing ? UiTheme.Bad : UiTheme.Dim, UiTextSize.Small);
        y += p.LineHeight(UiTextSize.Small) + 4 * S;
        var r = new Rectangle((int)x, (int)y, (int)width, (int)(lines * lh + 12 * S));
        _hit.Add((r, field, 0));
        p.Fill(r, UiTheme.Value);
        p.Frame(r, _field == field ? UiTheme.Gold : UiTheme.KeyCapLine, Math.Max(1, (int)(1.5f * S)));
        if (_row == field)
            p.Ringed(r);
        string text = s_text[field] + (_field == field && (long)(p.Time * 2) % 2 == 0 ? "|" : " ");
        // (its end, where it is typed)
        var shown = p.Wrap(text, width - 20 * S, UiTextSize.Normal).TakeLast(lines);
        float ty = y + 6 * S;
        foreach (string line in shown)
        {
            p.Text(line, x + 10 * S, ty, UiTheme.Text);
            ty += lh;
        }
        return r.Bottom;
    }

    private void Button(UiPainter p, Rectangle r, string label, int row, int column, bool on)
    {
        bool focused = row == _row && column == _column;
        _hit.Add((r, row, column));
        p.Fill(r, focused || on ? UiTheme.Gold : UiTheme.Row);
        if (focused)
            p.Ringed(r);
        p.TextCentered(label, r.Center.X, r.Y + (r.Height - p.LineHeight(UiTextSize.Normal)) / 2, focused || on ? UiTheme.ChosenText : UiTheme.Text);
    }
}
