using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Input;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The buttons (the options' Controls, Change buttons): a line per Super Nintendo button, one for the pause menu, one to save
/// and quit, Triforge's shortcuts (the turbo, a state saved, a state loaded, a picture), one to mark a moment for a bug report, and the two of the menus (what confirms, what goes back), each with what it does, its keyboard key and its
/// controller input. Choose a cell, confirm, then press the new key (the keyboard column) or the new controller input (the
/// controller column): taken at once and saved. The pause menu, saving and quitting, the shortcuts take several inputs held together: they
/// are taken when one of them is let go. An input another button had moves there (the two swap); the engine's own keys are
/// refused. Clear unbinds a cell (the menus' two: as in the game again); the last
/// line puts every button back (asked first). Beside the lines, when there is room, the Super Nintendo controller
/// (SnesPad): the chosen button glows on it, and a button held lights up.
/// </summary>
internal sealed class ButtonsScreen : UiScreen
{
    // The lines, top to bottom: the directions, the face buttons, the shoulders, Start and Select; then what is not a button
    // of the Super Nintendo's.
    private static readonly SnesButton[] kOrder =
    {
        SnesButton.Up, SnesButton.Down, SnesButton.Left, SnesButton.Right, SnesButton.A, SnesButton.B, SnesButton.X,
        SnesButton.Y, SnesButton.L, SnesButton.R, SnesButton.Start, SnesButton.Select,
    };
    private const int MenuRow = 12, QuitRow = 13, TurboRow = 14, SaveStateRow = 15, LoadStateRow = 16, PictureRow = 17,
        MarkRow = 18, ConfirmRow = 19, BackRow = 20, RestoreRow = 21, Rows = 22;

    private static bool IsShortcut(int row) => row is >= TurboRow and <= PictureRow;
    private static bool TakesSeveral(int row) => row is MenuRow or QuitRow or MarkRow || IsShortcut(row);
    private static Shortcut ShortcutOf(int row) => (Shortcut)(row - TurboRow);
    private const double ListenFor = 6;

    private int _row, _col, _top, _visible = Rows;
    private bool _listening;
    private double _listenSince, _quietUntil;
    private readonly List<InputBinding> _together = new();   // the inputs held for a line that takes several
    private readonly HashSet<InputBinding> _before = new();   // those already down when it began: not for it until let go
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
        if (input.Up || input.Down) (_scrolled, _status) = (false, null);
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
                InputBindings.ResetOthers();
                Status(EngineTexts.ButtonsRestored, UiTheme.Ok);
            }));
            return;
        }
        _listening = true;
        _listenSince = Age;
        InputBindings.ResetDetection();
        _together.Clear();
        _before.Clear();
        _before.UnionWith(InputBindings.HeldNow(_col == 0));
        Status(_row is MenuRow or MarkRow || IsShortcut(_row) ? EngineTexts.ButtonsPressTogether : _row == QuitRow ? EngineTexts.ButtonsPressSeveral
            : _col == 0 ? EngineTexts.ButtonsPressKey : EngineTexts.ButtonsPressPad, UiTheme.Section);
    }

    private void Clear()
    {
        if (_row == RestoreRow)
            return;
        bool keyboard = _col == 0;
        if (_row is ConfirmRow or BackRow)
        {
            InputBindings.SetInMenus(keyboard, _row == ConfirmRow, InputBinding.None);
            Status(EngineTexts.ButtonsAsInGame, UiTheme.Dim);
            return;
        }
        if (_row == MenuRow)
            InputBindings.SetMenu(keyboard);
        else if (_row == QuitRow)
            InputBindings.SetQuit(keyboard, Array.Empty<InputBinding>());
        else if (IsShortcut(_row))
            InputBindings.SetShortcut(ShortcutOf(_row), keyboard, Array.Empty<InputBinding>());
        else if (_row == MarkRow)
            InputBindings.SetMark(keyboard);
        else
            InputBindings.Clear(kOrder[_row], keyboard);
        Status(EngineTexts.ButtonsCleared.Format(RowName(_row)), UiTheme.Dim);
    }

    // Several inputs held together: each joins while the others are down, all are taken when one is let go.
    private void ListenTogether()
    {
        bool keyboard = _col == 0;
        var held = InputBindings.HeldNow(keyboard);
        _before.IntersectWith(held);
        if (Age - _listenSince > ListenFor || Escaped(keyboard, held))
        {
            Stop();
            Status(EngineTexts.ButtonsCancelled, UiTheme.Dim);
            return;
        }
        if (_together.Count > 0 && _together.Exists(b => !held.Contains(b)))
        {
            Take(keyboard, _together.ToArray());
            return;
        }
        foreach (var b in held)
            if (!_before.Contains(b) && !_together.Contains(b) && _together.Count < InputBindings.Together)
                _together.Add(b);
    }

    // Escape gives up, but where it can be the answer: the pause menu's key.
    private bool Escaped(bool keyboard, List<InputBinding> held)
    {
        var escape = InputBinding.Key(Microsoft.Xna.Framework.Input.Keys.Escape);
        return keyboard ? _row != MenuRow && held.Contains(escape) && !_before.Contains(escape)
            : PlayerKeys.State.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Escape);
    }

    // What was held together for the pause menu, for saving and quitting or for a shortcut: kept, or refused with the reason.
    private void Take(bool keyboard, InputBinding[] inputs)
    {
        Stop();
        var one = inputs[0];
        int game = Array.IndexOf(keyboard ? InputBindings.Keyboard : InputBindings.Controller, one);
        if (inputs.Length == 1 && game >= 0)
        {
            Status(EngineTexts.ButtonsAloneIs.Format(one.DisplayName, ButtonName((SnesButton)game)), UiTheme.Bad);
            return;
        }
        if (inputs.Length == 1 && _row == QuitRow)
        {
            Status(EngineTexts.ButtonsNeedsMore.Format(one.DisplayName), UiTheme.Bad);
            return;
        }
        foreach (var b in inputs)
            if (InputBindings.ReservedBy(b) is { } kept && kept != (_row == MarkRow ? "marking a bug" : "the pause menu") && !(IsShortcut(_row) && kept == InputBindings.ShortcutName(ShortcutOf(_row))))
            {
                Status(EngineTexts.ButtonsReserved.Format(b.DisplayName, kept), UiTheme.Bad);
                return;
            }
        // the same ones cannot do two things
        for (int row = MenuRow; row <= MarkRow; row++)
            if (row != _row && Inputs(row, keyboard) is { Count: > 0 } other && other.ToHashSet().SetEquals(inputs))
            {
                Status(EngineTexts.ButtonsReserved.Format(Names(inputs), RowName(row)), UiTheme.Bad);
                return;
            }
        if (_row == QuitRow) InputBindings.SetQuit(keyboard, inputs);
        else if (IsShortcut(_row)) InputBindings.SetShortcut(ShortcutOf(_row), keyboard, inputs);
        else if (_row == MarkRow) InputBindings.SetMark(keyboard, inputs);
        else InputBindings.SetMenu(keyboard, inputs);
        Status(EngineTexts.ButtonsSet.Format(RowName(_row), Names(inputs)), UiTheme.Ok);
    }

    private static string Names(InputBinding[] inputs) => string.Join(" + ", inputs.Select(b => b.DisplayName));

    // The keys that always do their own work in the menus: none of them can confirm or go back instead.
    private static bool OfTheMenus(InputBinding b) => b.IsKeyboard && (Microsoft.Xna.Framework.Input.Keys)b.Code is
        Microsoft.Xna.Framework.Input.Keys.Enter or Microsoft.Xna.Framework.Input.Keys.Space or Microsoft.Xna.Framework.Input.Keys.Back
        or Microsoft.Xna.Framework.Input.Keys.Q or Microsoft.Xna.Framework.Input.Keys.E or Microsoft.Xna.Framework.Input.Keys.Delete
        or Microsoft.Xna.Framework.Input.Keys.PageUp or Microsoft.Xna.Framework.Input.Keys.PageDown
        or Microsoft.Xna.Framework.Input.Keys.Up or Microsoft.Xna.Framework.Input.Keys.Down
        or Microsoft.Xna.Framework.Input.Keys.Left or Microsoft.Xna.Framework.Input.Keys.Right;

    // Listening: the first new input of the column's device; Escape (or the time running out) gives up.
    private void Listen()
    {
        if (TakesSeveral(_row))
        {
            ListenTogether();
            return;
        }
        var got = InputBindings.DetectPress();
        bool keyboard = _col == 0;
        if (Age - _listenSince > ListenFor
            || got.Kind == BindingKind.Key && (Microsoft.Xna.Framework.Input.Keys)got.Code == Microsoft.Xna.Framework.Input.Keys.Escape)
        {
            Stop();
            Status(EngineTexts.ButtonsCancelled, UiTheme.Dim);
            return;
        }
        if (got.IsNone || got.IsKeyboard != keyboard)
            return;   // nothing yet, or the other device's
        string reserved = InputBindings.ReservedBy(got);
        if (reserved != null)
        {
            Stop();
            Status(EngineTexts.ButtonsReserved.Format(got.DisplayName, reserved), UiTheme.Bad);
            return;
        }
        if (_row is ConfirmRow or BackRow)
        {
            Stop();
            int way = Array.IndexOf(keyboard ? InputBindings.Keyboard : InputBindings.Controller, got);
            if (way is >= (int)SnesButton.Up and <= (int)SnesButton.Right)
                Status(EngineTexts.ButtonsTaken.Format(got.DisplayName, ButtonName((SnesButton)way)), UiTheme.Bad);
            else if (OfTheMenus(got))
                Status(EngineTexts.ButtonsOfMenus.Format(got.DisplayName), UiTheme.Bad);
            else
            {
                InputBindings.SetInMenus(keyboard, _row == ConfirmRow, got);
                Status(EngineTexts.ButtonsSet.Format(RowName(_row), got.DisplayName), UiTheme.Ok);
            }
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

    private static string RowName(int row) => row switch
    {
        MenuRow => EngineTexts.ButtonsMenu, QuitRow => EngineTexts.ButtonsQuit, TurboRow => EngineTexts.ButtonsTurbo,
        SaveStateRow => EngineTexts.ButtonsSaveState, LoadStateRow => EngineTexts.ButtonsLoadState, PictureRow => EngineTexts.ButtonsPicture, MarkRow => EngineTexts.ButtonsMark, ConfirmRow => EngineTexts.ButtonsConfirm,
        BackRow => EngineTexts.ButtonsBack, _ => ButtonName(kOrder[row]),
    };

    private static string RowHelp(int row) => row switch
    {
        MenuRow => EngineTexts.ButtonsMenuHelp, QuitRow => EngineTexts.ButtonsQuitHelp, TurboRow => EngineTexts.ButtonsTurboHelp,
        SaveStateRow => EngineTexts.ButtonsSaveStateHelp, LoadStateRow => EngineTexts.ButtonsLoadStateHelp,
        PictureRow => EngineTexts.ButtonsPictureHelp, MarkRow => EngineTexts.ButtonsMarkHelp, ConfirmRow => EngineTexts.ButtonsConfirmHelp,
        BackRow => EngineTexts.ButtonsBackHelp, RestoreRow => EngineTexts.ButtonsRestoreHelp, _ => EngineTexts.ButtonsHelp,
    };

    private static string RowWhat(int row) => row switch
    {
        MenuRow or MarkRow => EngineTexts.ButtonsMenuWhat, QuitRow => EngineTexts.ButtonsQuitWhat, TurboRow => EngineTexts.ButtonsTurboWhat,
        SaveStateRow => EngineTexts.ButtonsSaveStateWhat, LoadStateRow => EngineTexts.ButtonsLoadStateWhat, PictureRow => EngineTexts.ButtonsPictureWhat,
        ConfirmRow or BackRow => EngineTexts.ButtonsInMenusWhat,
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
            float gw = row >= MenuRow ? 0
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
                var inputs = sel && _listening && _together.Count > 0 ? _together : Inputs(row, col == 0);
                if (sel && _listening && _together.Count == 0)
                {
                    int left = Math.Max(1, (int)Math.Ceiling(ListenFor - (Age - _listenSince)));
                    p.TextCentered((TakesSeveral(row) ? EngineTexts.ButtonsWaitTogether : col == 0 ? EngineTexts.ButtonsWaitKey : EngineTexts.ButtonsWaitPad).Format(left), c.Center.X, ty, UiTheme.ChosenText);
                    continue;
                }
                if (inputs.Count == 0)
                {
                    // (the turbo's first key has no name of its own: the one left of 1, whatever the keyboard writes there)
                    bool left = row == TurboRow && col == 0 && InputBindings.TurboHasItsKey;
                    p.TextCentered(left ? EngineTexts.ButtonsLeftOfOne : EngineTexts.ButtonsNone, c.Center.X, ty, sel ? UiTheme.ChosenText : left ? UiTheme.Text : UiTheme.Faint);
                    continue;
                }
                // the inputs (several when they are held together), centred: key names, or the controller's buttons
                float Total(string between) => inputs.Sum(b => InputWidth(p, b, col == 0, style)) + (inputs.Count - 1) * p.Measure(between, UiTextSize.Normal).X;
                string plus = col == 0 || Total(" + ") <= c.Width - 12 * S ? " + " : " ";
                float total = Total(plus);
                if (col == 0 && total > c.Width - 12 * S)   // (keys with long names: smaller)
                {
                    p.TextCentered(p.Ellipsis(string.Join(plus, inputs.Select(b => b.DisplayName)), c.Width - 12 * S, UiTextSize.Small), c.Center.X,
                        ty + (p.LineHeight(UiTextSize.Normal) - p.LineHeight(UiTextSize.Small)) / 2, sel ? UiTheme.ChosenText : UiTheme.Text, UiTextSize.Small);
                    continue;
                }
                float ix = c.Center.X - total / 2;
                for (int i = 0; i < inputs.Count; i++)
                {
                    if (i > 0) ix += p.Text(plus, ix, ty, sel ? UiTheme.ChosenText : UiTheme.Dim);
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
        string status = _status ?? RowHelp(_row);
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

        var kb = PlayerKeys.State;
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

    // A line's inputs on one side: a button's one, or those held together.
    private static List<InputBinding> Inputs(int row, bool keyboard)
    {
        var r = new List<InputBinding>();
        r.AddRange(row switch
        {
            MenuRow => InputBindings.MenuInputs(keyboard),
            QuitRow => InputBindings.QuitInputs(keyboard),
            >= TurboRow and <= PictureRow => InputBindings.ShortcutInputs(ShortcutOf(row), keyboard),
            MarkRow => InputBindings.MarkInputs(keyboard),
            ConfirmRow => new[] { InputBindings.InMenus(keyboard)[(int)SnesButton.A] },
            BackRow => new[] { InputBindings.InMenus(keyboard)[(int)SnesButton.B] },
            _ => new[] { (keyboard ? InputBindings.Keyboard : InputBindings.Controller)[(int)kOrder[row]] },
        });
        r.RemoveAll(b => b.IsNone);
        return r;
    }
}
