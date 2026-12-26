using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Triforge.Diagnostics;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;

namespace Triforge.Host;

/// <summary>
/// The controls of a replay (<see cref="ReplayPlayer"/>), at the foot of the game: the bar to go to any moment, and the
/// buttons under it, by controller, keyboard or mouse. The game under them never takes the player's buttons:
/// "Play from here" gives it to them.
/// </summary>
internal sealed class ReplayControls : UiScreen
{
    private sealed record Action(Func<string> Label, System.Action Do, Func<bool> Shown = null, Func<bool> On = null);

    // the bar, the buttons, the game's buttons to choose
    private const int kBar = 0, kActions = 1, kPad = 2;

    private static readonly (string Name, int Bit)[] kButtons =
    {
        ("Up", JoypadButtons.Up), ("Down", JoypadButtons.Down), ("Left", JoypadButtons.Left), ("Right", JoypadButtons.Right),
        ("A", JoypadButtons.A), ("B", JoypadButtons.B), ("X", JoypadButtons.X), ("Y", JoypadButtons.Y),
        ("L", JoypadButtons.L), ("R", JoypadButtons.R), ("Start", JoypadButtons.Start), ("Select", JoypadButtons.Select),
    };

    private static bool s_choosing;       // the buttons are chosen (kept from one opening to the next)
    private readonly Action[] _all;
    private readonly List<(Rectangle At, Action Do)> _drawn = new();
    private readonly Rectangle[] _pads = new Rectangle[kButtons.Length];
    private Rectangle _bar, _box;
    private int _row = kActions, _action = 3, _button;
    private int _chosen = -1;             // the buttons chosen, -1: the recording's
    private bool _dragging;
    private KeyboardState _before = PlayerKeys.State;
    private static string s_said;
    private static long s_saidUntil;
    private double _nextStep;

    public ReplayControls()
    {
        ReplayPlayer.Hold();
        if (ReportBug.Closing)
            (_action, s_choosing) = (6, false);   // (report this moment)
        _all = new Action[]
        {
            new(() => "-10 s", () => Move(-600)),
            new(() => "+10 s", () => Move(600)),
            new(() => "-1 frame", () => Step(-1)),
            new(() => ReplayPlayer.Paused || ReplayPlayer.Target >= ReplayPlayer.Total ? "Play" : "Pause", PlayOrPause),
            new(() => "+1 frame", () => Step(1)),
            new(() => $"Speed {ReplayPlayer.Speeds[ReplayPlayer.SpeedAt].ToString(System.Globalization.CultureInfo.InvariantCulture)}x", () => Speed((ReplayPlayer.SpeedAt + 1) % ReplayPlayer.Speeds.Length)),
            new(() => "Buttons", Choose, () => !ReportBug.Closing, () => s_choosing),
            new(() => "Play from here", PlayFromHere, () => !ReportBug.Closing),
            new(() => EngineTexts.ReportThis, ReportBug.SendThis, () => ReportBug.Closing),
            new(() => EngineTexts.ReportNext, ReportBug.Next, () => ReportBug.Closing && BugLog.Marks.Count > 1),
            new(() => EngineTexts.ReportQuit, ReportBug.Quit, () => ReportBug.Closing),
            new(() => "Undo", () => { ReplayPlayer.AsRecorded(ReplayPlayer.Done); ReplayPlayer.Paused = true; _chosen = -1; }, () => ReplayPlayer.Edited),
            new(() => "Save", Save, () => ReplayPlayer.Edited),
        };
    }

    /// <summary>A line in place of the moment's, for some seconds.</summary>
    public static void Say(string what, double seconds) => (s_said, s_saidUntil) = (what, Environment.TickCount64 + (long)(seconds * 1000));

    public override bool DimsGame => false;
    internal override bool KeepsHud => true;   // (the picture as the player had it, with what mods draw over it)
    public override bool RunsGame => !ReplayPlayer.Waits;
    public override bool TakesKeyboard => true;
    internal override bool TouchSized => true;
    internal override bool TakesDrag => true;

    public override void OnClose()
    {
        // (hidden, it plays on: nothing would tell that it waits)
        if (ReplayPlayer.Active && !ReplayPlayer.Live)
        {
            if (ReplayPlayer.Paused && ReplayPlayer.Done < ReplayPlayer.Total)
                ReplayPlayer.Paused = false;
            ReplayPlayer.Hint();
        }
    }

    // ---------------------------------------------------------------- done

    private void Move(int frames) => ReplayPlayer.Seek(ReplayPlayer.Target + frames);

    private static void Speed(int at) => ReplayPlayer.SpeedAt = Math.Clamp(at, 0, ReplayPlayer.Speeds.Length - 1);

    private void PlayOrPause()
    {
        if (ReplayPlayer.Target >= ReplayPlayer.Total)
        {
            ReplayPlayer.Seek(1);   // (at the end: again from the start)
            ReplayPlayer.Paused = false;
        }
        else
            ReplayPlayer.Paused = !ReplayPlayer.Paused;
        _chosen = -1;
    }

    private void Step(int way)
    {
        ReplayPlayer.Step(way, s_choosing && way > 0 ? _chosen >= 0 ? _chosen : ReplayPlayer.Buttons : -1);
        if (way < 0)
            _chosen = -1;
    }

    private void Choose()
    {
        s_choosing = !s_choosing;
        ReplayPlayer.Paused = true;
        _chosen = -1;
        _row = s_choosing ? kPad : kActions;
    }

    private void Press(int button)
    {
        (_row, _button) = (kPad, button);
        _chosen = (_chosen >= 0 ? _chosen : ReplayPlayer.Buttons) ^ kButtons[button].Bit;
        ReplayPlayer.Paused = true;
    }

    private void PlayFromHere()
    {
        ReplayPlayer.PlayFromHere();
        Close();
    }

    private void Save()
    {
        string name = $"replay-{DateTime.Now:yyyy-MM-dd-HH-mm-ss}.tfreplay";
        byte[] bytes = ReplayPlayer.ToBytes();
        ReplayPlayer.Paused = true;
        void Kept(string file)
        {
            GameLog.Log("[REPLAY] kept as a file");
            Say($"Saved: {file}", 5);
        }
        if (SystemFiles.Keep != null)   // (a phone: the system's own screen)
            Api.PlayerFiles.Instance.Keep(name, bytes, Kept);
        else
            UiScreens.Open(new Modding.FilesScreen(name, bytes, Kept));
    }

    // ---------------------------------------------------------------- the player's

    public override void Update(UiInput input)
    {
        if (!ReplayPlayer.Active)
        {
            Close();
            return;
        }
        bool K(Keys k) => input.Keyboard.IsKeyDown(k) && !_before.IsKeyDown(k);
        bool space = K(Keys.Space), back = K(Keys.OemComma), on = K(Keys.OemPeriod);
        // (held: frame after frame)
        if (back || on || !input.Keyboard.IsKeyDown(Keys.OemComma) && !input.Keyboard.IsKeyDown(Keys.OemPeriod))
            _nextStep = Age + UiScreens.RepeatDelay;
        else if (Age >= _nextStep)
        {
            _nextStep = Age + 0.05;
            back = input.Keyboard.IsKeyDown(Keys.OemComma);
            on = !back;
        }
        _before = input.Keyboard;
        if (Age < 0.15)
            return;
        if (input.Back)
        {
            Close();
            return;
        }
        if (space) PlayOrPause();
        if (back) Step(-1);
        if (on) Step(1);
        if (input.PrevTab) Move(-600);
        if (input.NextTab) Move(600);
        if (input.PageUp) Speed(ReplayPlayer.SpeedAt - 1);
        if (input.PageDown) Speed(ReplayPlayer.SpeedAt + 1);
        if (input.Wheel != 0) Move(Math.Sign(input.Wheel) * 60);
        Pointer(input);

        int rows = s_choosing ? 3 : 2;
        _row = Math.Min(_row, rows - 1);
        if (input.Up) _row = (_row + rows - 1) % rows;
        if (input.Down) _row = (_row + 1) % rows;
        var shown = Shown();
        _action = Math.Min(_action, shown.Length - 1);
        int way = (input.Right ? 1 : 0) - (input.Left ? 1 : 0);
        if (way != 0)
            switch (_row)
            {
                case kBar: Move(way * 60); break;
                case kActions: _action = (_action + way + shown.Length) % shown.Length; break;
                default: _button = (_button + way + kButtons.Length) % kButtons.Length; break;
            }
        if (!input.Confirm || space)
            return;
        switch (_row)
        {
            case kBar: PlayOrPause(); break;
            case kActions: shown[_action].Do(); break;
            default: Press(_button); break;
        }
    }

    private Action[] Shown() => _all.Where(a => a.Shown?.Invoke() != false).ToArray();

    private void Pointer(UiInput input)
    {
        if (!input.MouseDown)
            _dragging = false;
        if (input.Click)
        {
            var bar = _bar;
            bar.Inflate(0, bar.Height);
            _dragging = bar.Contains(input.Mouse);
            foreach (var (at, action) in _drawn)
                if (at.Contains(input.Mouse))
                {
                    (_row, _action) = (kActions, Array.IndexOf(Shown(), action));
                    action.Do();
                    return;
                }
            for (int i = 0; s_choosing && i < _pads.Length; i++)
                if (_pads[i].Contains(input.Mouse))
                    Press(i);
        }
        if (_dragging && (input.Click || input.MouseMoved) && _bar.Width > 0)
        {
            _row = kBar;
            ReplayPlayer.Seek((int)Math.Clamp((long)(input.Mouse.X - _bar.X) * ReplayPlayer.Total / _bar.Width, 0, ReplayPlayer.Total));
        }
    }

    // ---------------------------------------------------------------- drawn

    private static (string, string)[] Hints => new[]
    {
        (EngineTexts.KeysTab.Text, "10 seconds"), ("Page Up Down / Y X", "Speed"), ("Space", "Play"), (", .", "1 frame"), ("L3 / Tab", "Hide"),
    };

    public override void Draw(UiPainter p)
    {
        if (!ReplayPlayer.Active || UiScreens.Top is DescribeScreen)   // (described: the moment alone behind it)
            return;
        float S = p.S, w = Math.Min(p.Width - 24 * S, 1100 * S), pad = 14 * S, gap = 6 * S, inner = w - 2 * pad;
        float small = p.LineHeight(UiTextSize.Small), bh = Math.Max(small + 12 * S, p.FingerHeight), barH = 12 * S;
        var rows = Rows(p, Shown(), inner, gap);
        float h = 2 * pad + small + 6 * S + barH + 12 * S + rows.Length * (bh + gap) - gap + (s_choosing ? bh + gap : 0) + (p.Touching ? 0 : small + 14 * S);
        _box = new Rectangle((int)((p.Width - w) / 2), (int)(p.Height - h - 10 * S), (int)w, (int)h);
        p.Fill(_box, UiTheme.Panel * 0.9f);
        float x = _box.X + pad, y = _box.Y + pad;

        // the moment: how far, the player's own clock and place, the buttons of the frame to come
        int at = ReplayPlayer.Target, total = Math.Max(1, ReplayPlayer.Total);
        string text = $"{ReplayPlayer.Clock(at)} / {ReplayPlayer.Clock(total)}   frame {at}";
        if (ReplayPlayer.Told(at) is { } told)
            text += $"   {told.Time}   {told.Place}   {told.Hearts:0.#} hearts";
        else if (ReplayPlayer.Edited)
            text += "   played here";
        if (Environment.TickCount64 < s_saidUntil)
            text = s_said;
        float left = 0;
        string right = ReplayPlayer.Parted ? "Differs from the recording" : ReplayPlayer.Skipping(out _) ? "Going there..." : JoypadButtons.Names(ReplayPlayer.Buttons);
        if (ReportBug.Count is { Length: > 0 } count)
        {
            p.Text(count, x, y, UiTheme.Gold, UiTextSize.Small);
            left = p.Measure(count, UiTextSize.Small).X + 16 * S;
        }
        float rw = p.Measure(right, UiTextSize.Small).X;
        p.Text(p.Ellipsis(text, inner - left - rw - 20 * S, UiTextSize.Small), x + left, y, UiTheme.Text, UiTextSize.Small);
        p.TextRight(right, x + inner, y, ReplayPlayer.Parted ? UiTheme.Warn : UiTheme.Dim, UiTextSize.Small);
        y += small + 6 * S;

        // the bar, its errors in red, the marks white
        _bar = new Rectangle((int)x, (int)y, (int)inner, (int)barH);
        p.Fill(_bar, UiTheme.Row);
        int done = (int)((long)_bar.Width * at / total);
        p.Fill(new Rectangle(_bar.X, _bar.Y, done, _bar.Height), UiTheme.Gold * 0.6f);
        foreach (int e in ReplayPlayer.Errors())
            p.Fill(new Rectangle(_bar.X + (int)((long)e * _bar.Width / total), _bar.Y, (int)Math.Max(2, 2 * S), _bar.Height), UiTheme.Bad);
        foreach (int m in ReplayPlayer.Marks())
            p.Fill(new Rectangle(_bar.X + (int)((long)m * _bar.Width / total), _bar.Y - (int)(3 * S), (int)Math.Max(3, 3 * S), _bar.Height + (int)(6 * S)), UiTheme.Text);
        var knob = new Rectangle(_bar.X + done - (int)(4 * S), _bar.Y - (int)(4 * S), (int)(8 * S), _bar.Height + (int)(8 * S));
        p.Fill(knob, UiTheme.Gold);
        if (_row == kBar)
            p.Ringed(knob);
        y += barH + 12 * S;

        // the buttons, as wide as their words
        _drawn.Clear();
        foreach (var row in rows)
        {
            float side = Math.Max(4 * S, (inner - Words(p, row) - gap * (row.Length - 1)) / row.Length / 2), bx = x;
            foreach (var action in row)
            {
                float bw = p.Measure(action.Label(), UiTextSize.Small).X + 2 * side;
                var r = new Rectangle((int)bx, (int)y, (int)bw, (int)bh);
                Button(p, r, action.Label(), _row == kActions && _drawn.Count == _action, action.On?.Invoke() == true);
                _drawn.Add((r, action));
                bx += bw + gap;
            }
            y += bh + gap;
        }
        if (s_choosing)
        {
            int buttons = _chosen >= 0 ? _chosen : ReplayPlayer.Buttons;
            float bw = (inner - gap * (kButtons.Length - 1)) / kButtons.Length;
            for (int i = 0; i < kButtons.Length; i++)
            {
                _pads[i] = new Rectangle((int)(x + i * (bw + gap)), (int)y, (int)bw, (int)bh);
                Button(p, _pads[i], kButtons[i].Name, _row == kPad && i == _button, (buttons & kButtons[i].Bit) != 0);
            }
            y += bh + gap;
        }
        p.Hints(x, y + 6 * S, Hints);
    }

    // in one row, or the report's own buttons in a second one when they are too wide for it
    private static Action[][] Rows(UiPainter p, Action[] shown, float inner, float gap)
    {
        int report = ReportBug.Closing ? Array.FindIndex(shown, a => a.Label() == EngineTexts.ReportThis) : -1;
        return report <= 0 || Words(p, shown) + shown.Length * (16 * p.S + gap) <= inner
            ? new[] { shown }
            : new[] { shown[..report], shown[report..] };
    }

    private static float Words(UiPainter p, Action[] row) => row.Sum(a => p.Measure(a.Label(), UiTextSize.Small).X);

    private static void Button(UiPainter p, Rectangle r, string label, bool focused, bool on)
    {
        p.Fill(r, on ? UiTheme.Gold : UiTheme.Row);
        if (focused)
            p.Ringed(r);
        p.TextCentered(label, r.Center.X, r.Y + (r.Height - p.LineHeight(UiTextSize.Small)) / 2, on ? UiTheme.ChosenText : UiTheme.Text, UiTextSize.Small);
    }
}
