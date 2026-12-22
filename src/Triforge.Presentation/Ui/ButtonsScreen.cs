using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Input;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The buttons (the options' Controls, Change buttons): a line per Super Nintendo button and one for the pause menu,
/// each with what it does, its keyboard key and its controller input. Choose a cell, confirm, then press the new key
/// (the keyboard column) or the new controller input (the controller column): taken at once and saved. An input
/// another button had moves there (the two swap); the engine's own keys are refused. Clear unbinds a cell; the last
/// line puts every button back (asked first). Beside the lines, when there is room, the Super Nintendo controller
/// (SnesPad): the chosen button glows on it, and a button held lights up.
/// </summary>
internal sealed class ButtonsScreen : UiScreen
{
    // The lines, top to bottom: the directions, the face buttons, the shoulders, Start and Select; then the pause menu.
    private static readonly SnesButton[] kOrder =
    {
        SnesButton.Up, SnesButton.Down, SnesButton.Left, SnesButton.Right, SnesButton.A, SnesButton.B, SnesButton.X,
        SnesButton.Y, SnesButton.L, SnesButton.R, SnesButton.Start, SnesButton.Select,
    };
    private const int MenuRow = 12, RestoreRow = 13, Rows = 14;
    private const double ListenFor = 6;

    private int _row, _col, _top, _visible = Rows;
    private bool _listening;
    private double _listenSince, _quietUntil;
    private string _status;
    private Color _statusInk;
    private readonly List<(Rectangle Rect, int Row, int Col)> _cells = new();

    public override bool TakesKeyboard => _listening;
    internal override bool TouchSized => true;
    internal override bool TouchBack => true;
    internal override float DragStep => _rowStep;
    private float _rowStep = 44;

    private void Status(string text, Color ink)
    {
        _status = text;
        _statusInk = ink;
    }

    public override void Update(UiInput input)
    {
        if (_listening)
        {
            if (input.Touch && input.Click)   // (a finger is no key and no controller's button: it gives up)
            {
                Stop();
                Status(EngineTexts.ButtonsCancelled, UiTheme.Dim);
                return;
            }
            Listen();
            return;
        }
        if (Age < _quietUntil)
            return;   // the key just bound is still down: not a press for the menu
        if (input.Back)
        {
            Close();
            return;
        }
        if (input.Wheel != 0) (_top, _scrolled) = (Math.Clamp(_top - input.Wheel, 0, Math.Max(0, Rows - _visible)), true);
        if (input.Up || input.Down) _scrolled = false;
        if (input.Up) _row = (_row + Rows - 1) % Rows;
        if (input.Down) _row = (_row + 1) % Rows;
        if ((input.Left || input.Right) && _row != RestoreRow) _col = 1 - _col;
        if (input.PageUp || input.Keyboard.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Delete) && !_deleteHeld)
            Clear();
        _deleteHeld = input.Keyboard.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Delete);
        foreach (var (rect, row, col) in _cells)
            if (rect.Contains(input.Mouse))
            {
                if (input.MouseMoved) (_row, _col) = (row, row == RestoreRow ? _col : col);
                if (input.Click) { (_row, _col) = (row, row == RestoreRow ? _col : col); Pick(); return; }
            }
        if (input.Confirm)
            Pick();
    }

    private bool _deleteHeld;
    private bool _scrolled;   // the wheel or a finger moved the list: the chosen line may be out of it

    private void Pick()
    {
        if (_row == RestoreRow)
        {
            UiScreens.Open(new ConfirmScreen(new Question(EngineTexts.ButtonsRestoreTitle, EngineTexts.ButtonsRestoreText,
                Array.Empty<(string, string)>(), EngineTexts.ButtonsRestoreYes, EngineTexts.ButtonsRestoreNo), () =>
            {
                InputBindings.Reset();
                InputBindings.ResetMenu();
                Status(EngineTexts.ButtonsRestored, UiTheme.Ok);
            }));
            return;
        }
        _listening = true;
        _listenSince = Age;
        InputBindings.ResetDetection();
        Status(_col == 0 ? EngineTexts.ButtonsPressKey.Text : EngineTexts.ButtonsPressPad.Text, UiTheme.Section);
    }

    private void Clear()
    {
        if (_row == RestoreRow)
            return;
        bool keyboard = _col == 0;
        if (_row == MenuRow)
            InputBindings.SetMenu(keyboard, InputBinding.None, InputBinding.None);
        else
            InputBindings.Clear(kOrder[_row], keyboard);
        Status(EngineTexts.ButtonsCleared.Format(RowName(_row)), UiTheme.Dim);
    }

    // Listening: the first new input of the column's device; Escape (or the time running out) gives up.
    private void Listen()
    {
        var got = InputBindings.DetectPress();
        bool keyboard = _col == 0;
        if (Age - _listenSince > ListenFor
            || got.Kind == BindingKind.Key && (Microsoft.Xna.Framework.Input.Keys)got.Code == Microsoft.Xna.Framework.Input.Keys.Escape && !(keyboard && _row == MenuRow))
        {
            Stop();
            Status(EngineTexts.ButtonsCancelled, UiTheme.Dim);
            return;
        }
        if (got.IsNone || got.IsKeyboard != keyboard)
            return;   // nothing yet, or the other device's
        if (_row == MenuRow)
        {
            int taken = Array.IndexOf(keyboard ? InputBindings.Keyboard : InputBindings.Controller, got);
            if (taken >= 0)
            {
                Stop();
                Status(EngineTexts.ButtonsTaken.Format(got.DisplayName, ButtonName((SnesButton)taken)), UiTheme.Bad);
                return;
            }
            string kept = InputBindings.ReservedBy(got);
            if (kept != null && kept != "the pause menu")
            {
                Stop();
                Status(EngineTexts.ButtonsReserved.Format(got.DisplayName, kept), UiTheme.Bad);
                return;
            }
            InputBindings.SetMenu(keyboard, got, InputBinding.None);
            Stop();
            Status(EngineTexts.ButtonsSet.Format(RowName(_row), got.DisplayName), UiTheme.Ok);
            return;
        }
        string reserved = InputBindings.ReservedBy(got);
        if (reserved != null)
        {
            Stop();
            Status(EngineTexts.ButtonsReserved.Format(got.DisplayName, reserved), UiTheme.Bad);
            return;
        }
        var button = kOrder[_row];
        var old = (keyboard ? InputBindings.Keyboard : InputBindings.Controller)[(int)button];
        var swapped = InputBindings.Set(button, got);
        Stop();
        if (swapped is SnesButton other && !old.IsNone)
            Status(EngineTexts.ButtonsSwapped.Format(RowName(_row), got.DisplayName, ButtonName(other), old.DisplayName), UiTheme.Ok);
        else
            Status(EngineTexts.ButtonsSet.Format(RowName(_row), got.DisplayName), UiTheme.Ok);
    }

    private void Stop()
    {
        _listening = false;
        _quietUntil = Age + 0.3;
    }

    private static string ButtonName(SnesButton b) => b switch
    {
        SnesButton.Up => EngineTexts.ButtonsUp, SnesButton.Down => EngineTexts.ButtonsDown, SnesButton.Left => EngineTexts.ButtonsLeft,
        SnesButton.Right => EngineTexts.ButtonsRight, _ => b.ToString(),
    };

    private static string RowName(int row) => row == MenuRow ? EngineTexts.ButtonsMenu.Text : ButtonName(kOrder[row]);

    private static string RowWhat(int row) => row switch
    {
        MenuRow => EngineTexts.ButtonsMenuWhat,
        _ => kOrder[row] switch
        {
            SnesButton.Up or SnesButton.Down or SnesButton.Left or SnesButton.Right => EngineTexts.ButtonsMoveWhat,
            SnesButton.A => EngineTexts.ButtonsAWhat, SnesButton.B => EngineTexts.ButtonsBWhat, SnesButton.X => EngineTexts.ButtonsXWhat,
            SnesButton.Y => EngineTexts.ButtonsYWhat, SnesButton.L or SnesButton.R => EngineTexts.ButtonsLRWhat,
            SnesButton.Start => EngineTexts.ButtonsStartWhat, _ => EngineTexts.ButtonsSelectWhat,
        },
    };

    // The controller's style for the column: the controller used last, else the one connected, else Xbox.
    private static GlyphStyle PadStyle => InputDevice.IsController ? InputDevice.Style
        : InputBindings.ConnectedControllers() is { Count: > 0 } c ? InputDevice.StyleOf(c[0]) : GlyphStyle.Xbox;

    public override void Draw(UiPainter p)
    {
        float S = p.S, M = 44 * S;
        int W = p.Width, H = p.Height;
        p.Background();
        float lw = p.Logo(M, 22 * S, 46 * S);
        // where it is: the options, then this screen
        float bx = M + lw + 22 * S;
        bx += p.Text(EngineTexts.OptionsTitle + "  ›  ", bx, 26 * S, UiTheme.Faint, UiTextSize.Title);
        p.Text(EngineTexts.ButtonsTitle, bx, 26 * S, UiTheme.Text, UiTextSize.Title);
        var pads = InputBindings.ConnectedControllers();
        string connected = pads.Count == 0 ? EngineTexts.ButtonsNoPad.Text : EngineTexts.ButtonsPads.Format(string.Join(", ", pads));
        p.TextRight(p.Ellipsis(connected, W * 0.45f, UiTextSize.Small), W - M, 36 * S, UiTheme.Dim, UiTextSize.Small);

        float top = 96 * S, statusH = p.LineHeight(UiTextSize.Normal) + 14 * S;
        var panel = new Rectangle((int)M, (int)top, (int)(W - 2 * M), (int)(H - 64 * S - statusH - top));
        p.Panel(panel);
        float pad = 18 * S, inner = panel.Width - 2 * pad;
        // the controller on the right when the lines keep room enough beside it (not on a small screen or a big text)
        float picW = Math.Min(inner * 0.38f, 620 * S);
        bool picture = picW >= 330 * S && inner - picW - 24 * S >= 700 * S * p.TextZoom;
        float listW = picture ? inner - picW - 24 * S : inner;
        float nameW = listW * 0.44f, colW = (listW - nameW - 16 * S) / 2;
        float x0 = panel.X + pad, kx = x0 + nameW + 8 * S, cx = kx + colW + 8 * S;

        // the columns' heads
        float hy = panel.Y + 14 * S;
        p.Text(EngineTexts.ButtonsKeyboard, kx + 14 * S, hy, UiTheme.Section, UiTextSize.Large);
        p.Text(EngineTexts.ButtonsController, cx + 14 * S, hy, UiTheme.Section, UiTextSize.Large);
        float listTop = hy + p.LineHeight(UiTextSize.Large) + 10 * S;
        float rowH = Math.Max(40 * S, p.LineHeight(UiTextSize.Normal) + 14 * S), gap = 4 * S;
        _visible = Math.Max(1, (int)((panel.Bottom - pad - listTop) / (rowH + gap)));
        _rowStep = rowH + gap;
        if (!_scrolled && _row < _top) _top = _row;
        if (!_scrolled && _row >= _top + _visible) _top = _row - _visible + 1;
        _top = Math.Clamp(_top, 0, Math.Max(0, Rows - _visible));

        _cells.Clear();
        var style = PadStyle;
        float y = listTop;
        for (int row = _top; row < Rows && row < _top + _visible; row++, y += rowH + gap)
        {
            bool selRow = row == _row;
            float ty = y + (rowH - p.LineHeight(UiTextSize.Normal)) / 2;
            if (row == RestoreRow)
            {
                // the last line: every button back as it came
                var rr = new Rectangle((int)x0, (int)(y + 6 * S), (int)listW, (int)(rowH - 6 * S));
                p.Fill(rr, selRow ? UiTheme.Gold : UiTheme.Row);
                if (selRow) p.Ringed(rr);
                p.TextCentered(EngineTexts.ButtonsRestore, rr.Center.X, rr.Y + (rr.Height - p.LineHeight(UiTextSize.Normal)) / 2,
                    selRow ? UiTheme.ChosenText : UiTheme.Text);
                _cells.Add((rr, row, 0));
                continue;
            }
            var nr = new Rectangle((int)x0, (int)y, (int)nameW, (int)rowH);
            p.Fill(nr, selRow ? UiTheme.RowSel : UiTheme.Row);
            if (selRow) p.Fill(new Rectangle(nr.X, nr.Y, Math.Max(2, (int)(4 * S)), nr.Height), UiTheme.Gold);
            // the button's own picture (the Super Nintendo's), its name, what it does
            float gx = nr.X + 18 * S, gcy = y + rowH / 2;
            float gw = row == MenuRow ? 0
                : kOrder[row] is SnesButton.Up or SnesButton.Down ? p.PadButton("UpDown", gx, gcy)
                : kOrder[row] is SnesButton.Left or SnesButton.Right ? p.PadButton("LeftRight", gx, gcy)
                : p.PadButton(kOrder[row].ToString(), gx, gcy);
            float nx = gx + (gw > 0 ? gw + 12 * S : 0);
            float nw = p.Text(RowName(row), nx, ty, selRow ? Color.White : UiTheme.Text);
            p.Text(p.Ellipsis(RowWhat(row), nr.Right - (nx + nw + 14 * S) - 10 * S, UiTextSize.Small), nx + nw + 14 * S,
                ty + (p.LineHeight(UiTextSize.Normal) - p.LineHeight(UiTextSize.Small)) / 2, UiTheme.Dim, UiTextSize.Small);

            for (int col = 0; col < 2; col++)
            {
                var c = new Rectangle((int)(col == 0 ? kx : cx), (int)y, (int)colW, (int)rowH);
                _cells.Add((c, row, col));
                bool sel = selRow && col == _col;
                p.Fill(c, sel ? UiTheme.Gold : UiTheme.Value);
                if (sel) p.Ringed(c);
                if (sel && _listening)
                {
                    int left = Math.Max(1, (int)Math.Ceiling(ListenFor - (Age - _listenSince)));
                    p.TextCentered((col == 0 ? EngineTexts.ButtonsWaitKey : EngineTexts.ButtonsWaitPad).Format(left), c.Center.X, ty, UiTheme.ChosenText);
                    continue;
                }
                var inputs = Inputs(row, col == 0);
                if (inputs.Count == 0)
                {
                    p.TextCentered(EngineTexts.ButtonsNone, c.Center.X, ty, sel ? UiTheme.ChosenText : UiTheme.Faint);
                    continue;
                }
                // the inputs (two for a pause menu held together), centred: key names, or the controller's buttons
                float total = 0;
                for (int i = 0; i < inputs.Count; i++)
                    total += (i > 0 ? p.Measure(" + ", UiTextSize.Normal).X : 0) + InputWidth(p, inputs[i], col == 0, style);
                float ix = c.Center.X - total / 2;
                for (int i = 0; i < inputs.Count; i++)
                {
                    if (i > 0) ix += p.Text(" + ", ix, ty, sel ? UiTheme.ChosenText : UiTheme.Dim);
                    if (col == 0)
                        ix += p.Text(inputs[i].DisplayName, ix, ty, sel ? UiTheme.ChosenText : UiTheme.Text);
                    else
                        ix += p.ControllerGlyph(inputs[i], style, ix, y + rowH / 2);
                }
            }
        }
        if (Rows > _visible)
        {
            float trackH = panel.Bottom - pad - listTop, thumbH = Math.Max(24 * S, trackH * _visible / Rows);
            float thumbY = listTop + (trackH - thumbH) * _top / Math.Max(1, Rows - _visible);
            int sx = (int)(x0 + listW + (picture ? 8 * S : pad - 10 * S));
            p.Fill(new Rectangle(sx, (int)listTop, (int)(4 * S), (int)trackH), UiTheme.ScrollTrack);
            p.Fill(new Rectangle(sx, (int)thumbY, (int)(4 * S), (int)thumbH), UiTheme.Scroll);
        }
        if (picture)
            DrawPad(p, new Rectangle((int)(x0 + listW + 24 * S), (int)listTop, (int)picW, (int)(panel.Bottom - pad - listTop)));

        // the status: what just happened, else what the chosen line does
        float sy = panel.Bottom + 12 * S;
        string status = _status ?? (_row == RestoreRow ? EngineTexts.ButtonsRestoreHelp.Text : _row == MenuRow ? EngineTexts.ButtonsMenuHelp.Text : EngineTexts.ButtonsHelp.Text);
        p.Text(p.Ellipsis(status, W - 2 * M, UiTextSize.Normal), M, sy, _status != null ? _statusInk : UiTheme.Dim);

        p.Hints(M, H - 42 * S, (EngineTexts.KeysUpDown, EngineTexts.HintChoose), (EngineTexts.KeysLeftRight, EngineTexts.HintColumn),
            (EngineTexts.KeysConfirm, EngineTexts.HintRebind), (EngineTexts.KeysClear, EngineTexts.HintClear), (EngineTexts.KeysBack, EngineTexts.HintBack));
    }

    // The controller: the chosen line's button glowing gold (faster while waiting for the new input), the buttons
    // held now white, so a press shows which button it is.
    private void DrawPad(UiPainter p, Rectangle area)
    {
        float S = p.S;
        int w = area.Width;
        var px = SnesPad.Picture(w, out int h);
        int x0 = area.X, y0 = area.Y + Math.Max(0, (area.Height - h) / 2);
        p.Pixels(w, h, px, new Rectangle(x0, y0, w, h));
        float k = w / SnesPad.UnitsW;
        Vector2 At(Vector2 u) => new(x0 + u.X * k, y0 + u.Y * k);

        var ink = new Color(70, 70, 80);
        foreach (var b in new[] { SnesButton.X, SnesButton.A, SnesButton.B, SnesButton.Y })
        {
            var u = SnesPad.Center(b) - SnesPad.Face;
            var at = At(SnesPad.Center(b) + Vector2.Normalize(u + new Vector2(0.6f * Math.Sign(u.Y + 0.01f) * 40, 0)) * (SnesPad.ButtonR + 16));
            p.TextCentered(b.ToString(), at.X, at.Y - p.LineHeight(UiTextSize.Small) / 2, ink, UiTextSize.Small);
        }
        if (110 * k > p.Measure("SELECT", UiTextSize.Small).X + 8 * S)   // only when there is room between them
        {
            p.TextCentered("SELECT", At(new Vector2(445, 318)).X, At(new Vector2(445, 318)).Y, ink, UiTextSize.Small);
            p.TextCentered("START", At(new Vector2(555, 318)).X, At(new Vector2(555, 318)).Y, ink, UiTextSize.Small);
        }
        p.TextCentered("L", At(new Vector2(150, 28)).X, At(new Vector2(150, 28)).Y, ink, UiTextSize.Small);
        p.TextCentered("R", At(new Vector2(850, 28)).X, At(new Vector2(850, 28)).Y, ink, UiTextSize.Small);

        var kb = Microsoft.Xna.Framework.Input.Keyboard.GetState();
        float pulse = 0.5f + 0.5f * MathF.Sin((float)p.Time * (_listening ? 9 : 4));
        foreach (var b in kOrder)
        {
            var spot = At(SnesPad.Center(b));
            float r = SnesPad.Radius(b) * k * 1.5f;
            if (InputBindings.IsHeld(b, kb))
                p.Glow(spot, r, r, Color.White * 0.55f);
            if (_row < MenuRow && kOrder[_row] == b)
            {
                float g = r * (1 + 0.23f * pulse);
                p.Glow(spot, g, g, UiTheme.Gold * (_listening ? 0.45f + 0.4f * pulse : 0.35f + 0.15f * pulse));
            }
        }
    }

    private static float InputWidth(UiPainter p, InputBinding b, bool keyboard, GlyphStyle style) =>
        keyboard ? p.Measure(b.DisplayName, UiTextSize.Normal).X : p.ControllerGlyph(b, style, 0, 0, false);

    // A line's inputs on one side: a button's one, or the pause menu's (one, or two held together).
    private static List<InputBinding> Inputs(int row, bool keyboard)
    {
        var r = new List<InputBinding>();
        if (row == MenuRow)
        {
            foreach (var b in keyboard ? InputBindings.MenuKeyboard : InputBindings.MenuController)
                if (!b.IsNone)
                    r.Add(b);
        }
        else if ((keyboard ? InputBindings.Keyboard : InputBindings.Controller)[(int)kOrder[row]] is { IsNone: false } one)
            r.Add(one);
        return r;
    }
}
