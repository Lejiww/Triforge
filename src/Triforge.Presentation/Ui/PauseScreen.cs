using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The pause menu (Escape): Continue, Options, Save (while a game file is played; it says when it is saved),
/// Reset, Quit. Resetting or quitting always asks first: with progress not saved, save and go on, go on without
/// saving, or back; else yes or back. The game waits under it, dimmed.
/// </summary>
internal sealed class PauseScreen : UiScreen
{
    private readonly Func<bool> _canSave, _hasUnsaved;
    private readonly Action _save, _reset, _quit;
    private int _cursor;
    private string _confirm;   // "Reset" or "Quit" waiting for the answer, else null
    private bool _unsaved;     // the question offers to save first
    private double _savedAt = -1;
    private readonly List<Rectangle> _rects = new();

    private static string[] MenuItems => new[] { EngineTexts.PauseContinue.Text, EngineTexts.PauseOptions.Text, EngineTexts.PauseAchievements.Text, EngineTexts.PauseSave.Text, EngineTexts.PauseReset.Text, EngineTexts.PauseQuit.Text };

    /// <param name="ask">"Reset" or "Quit": open on that question (Ctrl+R, closing the window)</param>
    public PauseScreen(Func<bool> canSave, Func<bool> hasUnsaved, Action save, Action reset, Action quit, string ask = null)
    {
        _canSave = canSave;
        _hasUnsaved = hasUnsaved;
        _save = save;
        _reset = reset;
        _quit = quit;
        if (ask != null)
            Ask(ask);
    }

    private void Ask(string what)
    {
        _confirm = what;
        _unsaved = _hasUnsaved();
        _cursor = 0;
    }

    private string[] Items => _confirm == null ? MenuItems
        : _unsaved ? new[] { _confirm == "Reset" ? EngineTexts.PauseSaveAndReset.Text : EngineTexts.PauseSaveAndQuit.Text, _confirm == "Reset" ? EngineTexts.PauseResetNoSave.Text : EngineTexts.PauseQuitNoSave.Text, EngineTexts.PauseBack.Text }
        : new[] { _confirm == "Reset" ? EngineTexts.PauseYesReset.Text : EngineTexts.PauseYesQuit.Text, EngineTexts.PauseBack.Text };

    private bool Enabled(int i) => _confirm != null || i != 3 || _canSave();

    public override void Update(UiInput input)
    {
        var items = Items;
        if (input.Back)
        {
            if (_confirm != null)
                Back();
            else
                Close();
            return;
        }
        if (input.Up)
            do _cursor = (_cursor + items.Length - 1) % items.Length; while (!Enabled(_cursor));
        if (input.Down)
            do _cursor = (_cursor + 1) % items.Length; while (!Enabled(_cursor));
        for (int i = 0; i < _rects.Count; i++)
            if (_rects[i].Contains(input.Mouse) && Enabled(i))
            {
                if (input.MouseMoved) _cursor = i;
                if (input.Click) { _cursor = i; Pick(); return; }
            }
        if (input.Confirm)
            Pick();
    }

    private void Back()
    {
        _cursor = _confirm == "Reset" ? 4 : 5;
        _confirm = null;
    }

    private void Pick()
    {
        if (_confirm != null)
        {
            string what = _confirm;
            if (_cursor == Items.Length - 1) { Back(); return; }
            if (_unsaved && _cursor == 0) _save();
            Close();
            if (what == "Reset") _reset(); else _quit();
            return;
        }
        switch (_cursor)
        {
            case 0: Close(); break;
            case 1: UiScreens.Open(new OptionsScreen()); break;
            case 2: UiScreens.Open(new AchievementsScreen()); break;
            case 3: _save(); _savedAt = Age; break;
            case 4:
            case 5:
                Ask(_cursor == 4 ? "Reset" : "Quit");
                break;
        }
    }

    public override void Draw(UiPainter p)
    {
        float S = p.S;
        var items = Items;
        float rowH = 52 * S, w = 440 * S;
        float logoH = 64 * S;
        // the question: the box widens to keep it on one line (up to the window), its lines get their room
        string question = _confirm == null ? null
            : _unsaved ? EngineTexts.PauseUnsaved.Text : _confirm == "Reset" ? EngineTexts.PauseAskReset.Text : EngineTexts.PauseAskQuit.Text;
        float qh = 0;
        if (question != null)
        {
            w = Math.Min(Math.Max(w, p.Measure(question, UiTextSize.Normal).X + 72 * S + 8 * S), p.Width - 32 * S);
            qh = p.Wrap(question, w - 72 * S, UiTextSize.Normal).Count * p.LineHeight(UiTextSize.Normal) + 18 * S;
        }
        var hints = new[] { (EngineTexts.KeysUpDown.Text, EngineTexts.HintChoose.Text), (EngineTexts.KeysConfirm.Text, EngineTexts.HintSelect.Text), (EngineTexts.KeysBack.Text, EngineTexts.HintBack.Text) };
        w = Math.Min(Math.Max(w, p.HintsWidth(hints) + 68 * S), p.Width - 32 * S);   // the hints inside the box
        float h = 40 * S + logoH + 26 * S + qh + items.Length * rowH + 60 * S;
        var box = new Rectangle((int)((p.Width - w) / 2), (int)((p.Height - h) / 2), (int)w, (int)h);
        p.Panel(box);

        float y = box.Y + 30 * S;
        if (UiTheme.Logo != null)
        {
            float lw = logoH * UiTheme.Logo.Width / UiTheme.Logo.Height;
            p.Logo(box.Center.X - lw / 2, y, logoH);
        }
        y += logoH + 26 * S;
        if (question != null)
        {
            p.Paragraph(question, box.X + 36 * S, y, w - 72 * S, _unsaved ? UiTheme.Warn : UiTheme.Text, UiTextSize.Normal);
            y += qh;
        }
        _rects.Clear();
        for (int i = 0; i < items.Length; i++)
        {
            var r = new Rectangle(box.X + (int)(28 * S), (int)y, box.Width - (int)(56 * S), (int)(rowH - 6 * S));
            _rects.Add(r);
            bool sel = i == _cursor, on = Enabled(i);
            // a row; the chosen one orange, ringed white (the Triforge look)
            p.Fill(r, sel && on ? UiTheme.Gold : UiTheme.Row);
            if (sel && on) p.Ringed(r);
            float ty = r.Y + (r.Height - p.LineHeight(UiTextSize.Large)) / 2;
            p.Text(items[i], r.X + 22 * S, ty, !on ? UiTheme.Faint : sel ? UiTheme.ChosenText : UiTheme.Text, UiTextSize.Large);
            if (_confirm == null && i == 3 && _savedAt >= 0 && Age - _savedAt < 2.5)
            {
                p.Check(new Vector2(r.Right - 26 * S, r.Center.Y), 10 * S, UiTheme.Ok);
                p.TextRight(EngineTexts.PauseSaved, r.Right - 44 * S, ty + 4 * S, UiTheme.Ok, UiTextSize.Normal);
            }
            y += rowH;
        }
        p.Hints(box.X + 34 * S, box.Bottom - 40 * S, hints);
    }
}
