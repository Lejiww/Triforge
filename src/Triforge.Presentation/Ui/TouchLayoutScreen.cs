using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Engine.Settings;
using Triforge.Presentation.Input;
using Triforge.Presentation.Settings;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The touch screen's buttons moved with a finger (the options' Touch tab, Move the buttons): each group is framed and
/// dragged where the player wants it, over the game as it is played. Done keeps them, Reset puts them back.
/// </summary>
internal sealed class TouchLayoutScreen : UiScreen
{
    private TouchPad.Part? _held;
    private Point _last;
    private Rectangle _done, _reset;

    public TouchLayoutScreen() => TouchPad.Editing = true;

    internal override bool TouchSized => true;
    internal override bool TakesDrag => true;
    internal override bool Alone => true;

    public override void OnClose()
    {
        TouchPad.Editing = false;
        GameSettings.Save();
    }

    public override void Update(UiInput input)
    {
        if (input.Back)
        {
            Close();
            return;
        }
        if (input.Click)
        {
            if (_done.Contains(input.Mouse)) { Close(); return; }
            if (_reset.Contains(input.Mouse)) { SettingsStore.General.Touch.Layout = ""; return; }
            // the smallest group under the finger (a small one may lie over a big one)
            _held = TouchPad.Parts().Where(p => p.Box.Contains(input.Mouse)).OrderBy(p => p.Box.Width * p.Box.Height)
                .Select(p => (TouchPad.Part?)p.Part).FirstOrDefault();
            _last = input.Mouse;
        }
        if (!input.MouseDown)
            _held = null;
        if (_held is { } part && input.Mouse != _last)
        {
            TouchPad.Move(part, (input.Mouse - _last).ToVector2());
            _last = input.Mouse;
        }
    }

    public override void Draw(UiPainter p)
    {
        float S = p.S;
        foreach (var (part, box) in TouchPad.Parts())
        {
            var r = box;
            r.Inflate((int)(5 * S), (int)(5 * S));
            p.Fill(r, Color.White * (part == _held ? 0.16f : 0.06f));
            p.Frame(r, part == _held ? UiTheme.Gold : UiTheme.Gold * 0.55f, Math.Max(1, (int)(2 * S)));
        }
        float w = Math.Min(p.Width * 0.44f, 420 * S), pad = 22 * S, bh = 46 * S;
        var lines = p.Wrap(EngineTexts.TouchLayoutText, w - 2 * pad, UiTextSize.Normal);
        float h = pad + p.LineHeight(UiTextSize.Large) + 8 * S + lines.Count * p.LineHeight(UiTextSize.Normal) + 16 * S + bh + pad;
        var panel = new Rectangle((int)((p.Width - w) / 2), (int)((p.Height - h) / 2), (int)w, (int)h);
        p.Panel(panel);
        float y = panel.Y + pad;
        p.TextCentered(EngineTexts.TouchLayoutTitle, panel.Center.X, y, UiTheme.Section, UiTextSize.Large);
        y += p.LineHeight(UiTextSize.Large) + 8 * S;
        foreach (string l in lines)
        {
            p.TextCentered(l, panel.Center.X, y, UiTheme.Text, UiTextSize.Normal);
            y += p.LineHeight(UiTextSize.Normal);
        }
        y += 16 * S;
        float bw = (w - 2 * pad - 14 * S) / 2;
        _reset = new Rectangle((int)(panel.X + pad), (int)y, (int)bw, (int)bh);
        _done = new Rectangle((int)(panel.X + pad + bw + 14 * S), (int)y, (int)bw, (int)bh);
        p.Fill(_reset, UiTheme.Row);
        p.Fill(_done, UiTheme.Gold);
        float ty = y + (bh - p.LineHeight(UiTextSize.Normal)) / 2;
        p.TextCentered(EngineTexts.TouchLayoutReset, _reset.Center.X, ty, UiTheme.Text, UiTextSize.Normal);
        p.TextCentered(EngineTexts.TouchLayoutDone, _done.Center.X, ty, UiTheme.ChosenText, UiTextSize.Normal);
    }
}
