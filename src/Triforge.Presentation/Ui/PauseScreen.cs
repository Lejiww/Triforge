using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Triforge.Engine.Achievements;
using Triforge.Engine.Settings;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The pause menu (Escape): the logo, "Paused", the game file played and its time, then Continue, Options,
/// Achievements, Save (while a game file can be saved), and apart Return to title screen and Quit to desktop; under
/// them a line that says when the game was just saved, or that progress is not saved yet. Leaving always asks first,
/// the cursor on Back: with progress not saved, save and go on, go on without saving, or back; else yes or back. The
/// game waits under it, dimmed.
/// </summary>
internal sealed class PauseScreen : UiScreen
{
    private const int Save = 3, ToTitle = 4, Quit = 5;
    private readonly Func<bool> _canSave, _hasUnsaved;
    private readonly Action _save, _reset, _quit;
    private int _cursor;
    private string _confirm;   // "Reset" or "Quit" waiting for the answer, else null
    private bool _unsaved;     // the question offers to save first
    private double _savedAt = -1, _askedAt;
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

    // The question: Back chosen first, and a press that comes too soon (a double press) answers nothing.
    private void Ask(string what)
    {
        _confirm = what;
        _unsaved = _hasUnsaved();
        _cursor = Items.Length - 1;
        _askedAt = Age;
    }

    private string[] Items => _confirm == null ? MenuItems
        : _unsaved ? new[] { _confirm == "Reset" ? EngineTexts.PauseSaveAndReset.Text : EngineTexts.PauseSaveAndQuit.Text, _confirm == "Reset" ? EngineTexts.PauseResetNoSave.Text : EngineTexts.PauseQuitNoSave.Text, EngineTexts.PauseBack.Text }
        : new[] { _confirm == "Reset" ? EngineTexts.PauseYesReset.Text : EngineTexts.PauseYesQuit.Text, EngineTexts.PauseBack.Text };

    private bool Enabled(int i) => _confirm != null || i != Save || _canSave();

    private bool Settled => _confirm == null || Age - _askedAt >= 0.3;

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
        if (!Enabled(_cursor))
            _cursor = 0;
        if (input.Up)
            do _cursor = (_cursor + items.Length - 1) % items.Length; while (!Enabled(_cursor));
        if (input.Down)
            do _cursor = (_cursor + 1) % items.Length; while (!Enabled(_cursor));
        for (int i = 0; i < _rects.Count && i < items.Length; i++)
            if (_rects[i].Contains(input.Mouse) && Enabled(i))
            {
                if (input.MouseMoved) _cursor = i;
                if (input.Click && Settled) { _cursor = i; Pick(); return; }
            }
        if (input.Confirm && Settled)
            Pick();
    }

    private void Back()
    {
        _cursor = _confirm == "Reset" ? ToTitle : Quit;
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
            case Save: _save(); _savedAt = Age; break;
            case ToTitle:
            case Quit:
                Ask(_cursor == ToTitle ? "Reset" : "Quit");
                break;
        }
    }

    // The game file played and its time, or that none is.
    private static string FileLine()
    {
        int file = SettingsStore.CurrentFile;
        if (file == 0)
            return EngineTexts.PauseNoFile.Text;
        var (frames, fromStart) = AchievementBook.PlayTimeOf(file);
        string head = EngineTexts.PauseFile.Format(file);
        return frames < 0 ? head : head + "   ·   " + AchievementBook.FormatTime(frames) + (fromStart ? "" : "+");
    }

    public override void Draw(UiPainter p)
    {
        float S = p.S;
        var items = Items;
        float pad = 30 * S;
        float rowH = Math.Max(46 * S, p.LineHeight(UiTextSize.Normal) + 20 * S), rowGap = 6 * S;
        float logoH = 40 * S, titleH = p.LineHeight(UiTextSize.Title), lineH = p.LineHeight(UiTextSize.Normal);
        float groupGap = _confirm == null ? 24 * S : 0;   // the two ways out, apart
        float statusH = _confirm == null ? lineH + 14 * S : 0;

        string title = _confirm == null ? EngineTexts.PauseTitle.Text : _confirm == "Reset" ? EngineTexts.PauseAskReset.Text : EngineTexts.PauseAskQuit.Text;
        string sub = _confirm == null ? FileLine() : _unsaved ? EngineTexts.PauseUnsaved.Text : null;
        var hints = new[] { (EngineTexts.KeysUpDown.Text, EngineTexts.HintChoose.Text), (EngineTexts.KeysConfirm.Text, EngineTexts.HintSelect.Text), (EngineTexts.KeysBack.Text, EngineTexts.HintBack.Text) };

        // the width: the design's, wider for the hints, the title or a long row (up to the window)
        float w = 480 * S;
        w = Math.Max(w, p.HintsWidth(hints) + 2 * pad);
        w = Math.Max(w, p.Measure(title, UiTextSize.Title).X + 2 * pad);
        foreach (var it in items)
            w = Math.Max(w, p.Measure(it, UiTextSize.Normal).X + 2 * pad + 60 * S);
        w = Math.Min(w, p.Width - 32 * S);
        float subH = sub == null ? 0 : p.Wrap(sub, w - 2 * pad, UiTextSize.Normal).Count * lineH + 8 * S;

        float h = pad + logoH + 14 * S + titleH + 4 * S + subH + 18 * S + 2 * S + 18 * S
                + items.Length * rowH + (items.Length - 1) * rowGap + groupGap + statusH + 16 * S + lineH + pad;
        if (h > p.Height - 16 * S)
        {
            // a small window: the logo goes first
            h -= logoH + 14 * S;
            logoH = 0;
        }
        var box = new Rectangle((int)((p.Width - w) / 2), (int)Math.Max(8 * S, (p.Height - h) / 2), (int)w, (int)h);
        p.Panel(box);

        float y = box.Y + pad;
        if (logoH > 0 && UiTheme.Logo != null)
        {
            float lw = logoH * UiTheme.Logo.Width / UiTheme.Logo.Height;
            p.Logo(box.Center.X - lw / 2, y, logoH);
            y += logoH + 14 * S;
        }
        p.TextCentered(p.Ellipsis(title, w - 2 * pad, UiTextSize.Title), box.Center.X, y, _confirm == null ? UiTheme.Text : UiTheme.Section, UiTextSize.Title);
        y += titleH + 4 * S;
        if (sub != null)
        {
            var lines = p.Wrap(sub, w - 2 * pad, UiTextSize.Normal);
            foreach (var l in lines)
            {
                p.TextCentered(l, box.Center.X, y, _confirm != null ? UiTheme.Warn : UiTheme.Dim, UiTextSize.Normal);
                y += lineH;
            }
            y += 8 * S;
        }
        y += 18 * S;
        p.Fill(new Rectangle(box.X + (int)pad, (int)y, box.Width - (int)(2 * pad), Math.Max(1, (int)(2 * S))), UiTheme.SectionLine);
        y += 2 * S + 18 * S;

        _rects.Clear();
        for (int i = 0; i < items.Length; i++)
        {
            if (_confirm == null && i == ToTitle)
            {
                // the ways out, apart from the rest
                float ly = y - rowGap / 2 + groupGap / 2 - S;
                p.Fill(new Rectangle(box.X + (int)(pad + 40 * S), (int)ly, box.Width - (int)(2 * pad + 80 * S), Math.Max(1, (int)(2 * S))), UiTheme.SectionLine);
                y += groupGap;
            }
            var r = new Rectangle(box.X + (int)pad, (int)y, box.Width - (int)(2 * pad), (int)rowH);
            _rects.Add(r);
            bool on = Enabled(i), sel = i == _cursor && on;
            p.Fill(r, sel ? UiTheme.Gold : UiTheme.Row);
            if (sel) p.Ringed(r);
            float ty = r.Y + (r.Height - lineH) / 2;
            p.Text(p.Ellipsis(items[i], r.Width - 44 * S, UiTextSize.Normal), r.X + 22 * S, ty,
                !on ? UiTheme.Faint : sel ? UiTheme.ChosenText : UiTheme.Text, UiTextSize.Normal);
            y += rowH + rowGap;
        }
        y -= rowGap;

        if (_confirm == null)
        {
            // the status line: just saved, or progress not saved yet (the same colors wherever the cursor is)
            float sy = y + 14 * S;
            if (_savedAt >= 0 && Age - _savedAt < 2.5)
            {
                float tw = p.Measure(EngineTexts.PauseSaved, UiTextSize.Normal).X, cr = 9 * S * p.TextZoom;
                float sx = box.Center.X - (tw + 2 * cr + 10 * S) / 2;
                p.Check(new Vector2(sx + cr, sy + lineH / 2), cr, UiTheme.Ok);
                p.Text(EngineTexts.PauseSaved, sx + 2 * cr + 10 * S, sy, UiTheme.Ok, UiTextSize.Normal);
            }
            else if (_canSave() && _hasUnsaved())
                p.TextCentered(EngineTexts.PauseNotSaved, box.Center.X, sy, UiTheme.Dim, UiTextSize.Normal);
        }
        float hw = p.HintsWidth(hints);
        p.Hints(box.Center.X - hw / 2, box.Bottom - pad - lineH + 4 * S, hints);
    }
}
