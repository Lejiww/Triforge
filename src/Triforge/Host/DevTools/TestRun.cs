using System.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Triforge.Presentation;
using Triforge.ZeldaGame;

namespace Triforge.Host.DevTools;

/// <summary>
/// The automated test runs, set by launch arguments (--NAME=value):
/// TF_SHOT="SLOT (-1: title screen),FRAME;FRAME...,DIR" loads a state slot, saves the final picture (after every shader
/// pass) as DIR/shot_FRAME.png at those game frames after the load, then quits;
/// TF_HOLD="FROM-TO:BUTTONS;..." holds joypad buttons (<see cref="JoypadButtons"/> bits) during those frames;
/// TF_PAD="PAD:FROM-TO:BUTTONS[,X,Y];..." plugs in controllers of its own (0-3), each connected during its frames, with those buttons
/// held (XNA's names, "A+DPadLeft"; none) and the left stick there (Y up);
/// TF_REPLAY=FILE plays a state file's recorded play instead of loading the slot;
/// TF_FINGER="FRAME:X,Y;FROM-TO:X,Y>X2,Y2;..." touches the screen (window pixels): a tap at that frame, or a finger down
/// there, sliding to the second place (with TF_TOUCH=density, a computer's run as on a phone of that density);
/// TF_MOUSE="FRAME:X,Y;FRAME:X,Y:L;FRAME:X,Y:R;FROM-TO:X,Y:L;FRAME:X,Y:W-3;..." moves the mouse (window pixels) from that frame on, presses
/// its left or right button, turns its wheel by so many steps (+ up);
/// TF_OPEN=pause / quit / options / hud (its pieces moved) / touch (the touch screen's buttons) / describe:N (a bug's words, TF_DESCRIBE typed already) opens that HD screen at start, "pause:N" / "quit:N" at the N-th frame instead
/// ("pause:N1,N2,...": at each of those frames);
/// TF_SECONDSCREEN=WxH: as on a device with a second screen of that size (with TF_TOUCH too): what it shows is saved beside
/// each picture, as DIR/second_FRAME.png; "WxH;FRAME:X,Y;FRAME:X,Y>X2,Y2;FRAME:X,Y*D>D2,DOWN;..." taps it
/// there at those frames, or drags, or puts two fingers round that place, that far apart, and moves them that far apart and that much down;
/// TF_REACH: the arrows walk about a screen, to find what they never reach (<see cref="ReachTest"/>);
/// TF_SMOOTHSHOT="FROM-TO,HZ" (with TF_SHOT): every picture drawn during those game frames, as on a screen of HZ refreshes a second
/// (the ones between two frames too, after every shader pass), as DIR/smooth_NNNN.png, their frame, part and Link's place in DIR/smooth.csv.
/// </summary>
public sealed class TestRun
{
    private readonly List<uint> _shotFrames = new();
    private readonly List<(uint From, uint To, int Buttons)> _hold = new();
    private string _shotDir;
    private ReachTest _reach;
    private int _openAt = -1;
    private readonly System.Collections.Generic.Queue<int> _openMore = new();   // "pause:N1,N2...": the later ones
    private string _openAsk;

    /// <summary>A TF_SHOT run is going on (its pictures are fixed: no minimum window, no turbo badge, no exit question).</summary>
    public bool Active => _shotDir != null;

    /// <summary>The window's size is free (not a TF_SHOT run, whose pictures have a fixed size).</summary>
    public static bool Requested => Triforge.LaunchArgs.Get("TF_SHOT") != null;

    /// <summary>The next picture wanted, 0 when none.</summary>
    public uint NextShotFrame => _shotFrames.Count != 0 ? _shotFrames[0] : 0;

    /// <summary>TF_OPEN: the screen to open now ("pause", "quit", "options"), or null (none, or one opened later).</summary>
    public string TakeOpenAtStart()
    {
        string open = Triforge.LaunchArgs.Get("TF_OPEN");
        if (open != null && open.Contains(':') && open[(open.IndexOf(':') + 1)..].Split(',') is var ats && int.TryParse(ats[0], out int openAt))
        {
            (_openAt, _openAsk, open) = (openAt, open.StartsWith("quit") ? "Quit" : open.StartsWith("hud") ? "Hud" : open.StartsWith("touch") ? "Touch" : open.StartsWith("buttons") ? "Buttons" : open.StartsWith("describe") ? "Describe" : open.StartsWith("clothes") ? "Clothes" : open.StartsWith("shield") ? "Shield" + (open[6] is >= '1' and <= '3' ? open[6] : '3') : null, null);
            foreach (var a in ats.Skip(1)) if (int.TryParse(a, out int more)) _openMore.Enqueue(more);
        }
        return open;
    }

    /// <summary>TF_OPEN=pause:N / quit:N: true once at frame N, with the question to open the pause menu on.</summary>
    public bool OpenDue(uint frame, bool screenOpen, out string ask)
    {
        ask = _openAsk;
        if (_openAt < 0 || frame < _openAt || screenOpen)
            return false;
        _openAt = _openMore.Count > 0 ? _openMore.Dequeue() : -1;
        return true;
    }

    /// <summary>TF_SHOT: once the saves are read, the state loaded and the frames and held buttons noted.</summary>
    public void Start(Func<uint> frame)
    {
        ReadFingers(frame);
        ReadMouse(frame);
        ReadSecondScreen(frame);
        string shot = Triforge.LaunchArgs.Get("TF_SHOT");
        if (string.IsNullOrEmpty(shot))
            return;
        var parts = shot.Split(',');
        if (Triforge.LaunchArgs.Get("TF_REPLAY") is { Length: > 0 } replay)
            ZeldaRtl.SaveLoadFile(ZeldaRtl.kSaveLoad_Replay, replay);
        else if (int.Parse(parts[0]) >= 0)   // a negative slot starts the game from the title screen
            ZeldaRtl.SaveLoadSlot(ZeldaRtl.kSaveLoad_Load, int.Parse(parts[0]));
        foreach (var f in parts[1].Split(';'))
            _shotFrames.Add(uint.Parse(f));
        _shotDir = parts.Length > 2 ? parts[2] : AppDomain.CurrentDomain.BaseDirectory;
        _reach = ReachTest.Asked(_shotDir);
        foreach (var pr in (Triforge.LaunchArgs.Get("TF_PRESS") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var q = pr.Split(':', 3);
            if (q.Length == 3 && uint.TryParse(q[0], out uint at))
                _presses.Add((at, q[1] == "key", q[2]));
        }
        foreach (var k in (Triforge.LaunchArgs.Get("TF_KEYS") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var r = k.Split(':');
            var ft = r[0].Split('-');
            _keys.Add((uint.Parse(ft[0]), uint.Parse(ft[1]), Array.ConvertAll(r[1].Split(','), n => (Microsoft.Xna.Framework.Input.Keys)Presentation.Input.InputBinding.Parse(n, keyboard: true).Code)));
        }
        ReadPads(frame);
        foreach (var h in (Triforge.LaunchArgs.Get("TF_HOLD") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var r = h.Split(':');
            var ft = r[0].Split('-');
            _hold.Add((uint.Parse(ft[0]), uint.Parse(ft[1]), int.Parse(r[1])));
        }
    }

    private static void ReadPads(Func<uint> frame)
    {
        var pads = new List<(int Pad, uint From, uint To, GamePadState State)>();
        foreach (var one in (Triforge.LaunchArgs.Get("TF_PAD") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var r = one.Split(':');
            var ft = r[1].Split('-');
            var held = r[2].Split(',');
            float Number(int i) => held.Length > i ? float.Parse(held[i], System.Globalization.CultureInfo.InvariantCulture) : 0;
            Buttons buttons = 0;
            foreach (string name in held[0].Split('+', StringSplitOptions.RemoveEmptyEntries))
                buttons |= Enum.Parse<Buttons>(name);
            pads.Add((int.Parse(r[0]), uint.Parse(ft[0]), uint.Parse(ft[1]), new GamePadState(new Vector2(Number(1), Number(2)), Vector2.Zero, (buttons & Buttons.LeftTrigger) != 0 ? 1 : 0, (buttons & Buttons.RightTrigger) != 0 ? 1 : 0, buttons)));
        }
        if (pads.Count != 0)
            Presentation.Input.InputBindings.PadState = p => pads.FindLast(x => x.Pad == p && frame() >= x.From && frame() <= x.To).State;
    }

    private Texture2D _second;   // what a second screen would show

    private void ReadSecondScreen(Func<uint> frame)
    {
        var parts = (Triforge.LaunchArgs.Get("TF_SECONDSCREEN") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries);
        var size = (parts.Length == 0 ? "" : parts[0]).Split('x');
        if (size.Length != 2 || !int.TryParse(size[0], out int w) || !int.TryParse(size[1], out int h))
            return;
        var taps = new Queue<int[]>();
        foreach (string tap in parts[1..])
            taps.Enqueue(Array.ConvertAll(tap.Split(':', ',', '>', '*'), int.Parse).Append(tap.Contains('*') ? 1 : 0).ToArray());
        SecondScreen.Show = (_, _, picture) =>
        {
            if (taps.TryPeek(out var next) && frame() >= next[0])
            {
                taps.Dequeue();
                bool pinch = next[^1] == 1;
                next = next[..^1];
                if (pinch)
                {
                    float x = next[1] / (float)w, y = next[2] / (float)h;
                    for (int i = 0; i <= 8; i++)
                    {
                        float half = MathHelper.Lerp(next[3], next[4], i / 8f) / 2 / w, now = y + next[5] * i / 8f / h;
                        if (i == 0)
                            SecondScreen.Touch(TouchStep.Down, x - half, y);
                        SecondScreen.Pinch(x - half, now, x + half, now);
                    }
                    SecondScreen.Touch(TouchStep.Up, x, y);
                    _second = picture;
                    return true;
                }
                SecondScreen.Touch(TouchStep.Down, next[1] / (float)w, next[2] / (float)h);
                if (next.Length > 4)   // (a drag to another place)
                    SecondScreen.Touch(TouchStep.Move, next[3] / (float)w, next[4] / (float)h);
                SecondScreen.Touch(TouchStep.Up, next[^2] / (float)w, next[^1] / (float)h);
            }
            _second = picture;
            return true;
        };
        SecondScreen.Size = new Point(w, h);
        SecondScreen.Screens = () => new[] { $"1 \"a test's\" {w}x{h}: the panel's" };
        SecondScreen.Note("the panel goes on screen 1");
    }

    private readonly List<(uint From, uint To, Vector2 At, Vector2 End)> _touches = new();

    // TF_FINGER's touches, as the screen's own at that frame (the game's paused frames count too).
    private void ReadFingers(Func<uint> frame)
    {
        var inv = System.Globalization.CultureInfo.InvariantCulture;
        Vector2 Point(string s) { var a = s.Split(','); return new Vector2(float.Parse(a[0], inv), float.Parse(a[1], inv)); }
        foreach (var f in (Triforge.LaunchArgs.Get("TF_FINGER") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var r = f.Split(':');
            var ft = r[0].Split('-');
            var way = r[1].Split('>');
            uint from = uint.Parse(ft[0]);
            _touches.Add((from, ft.Length > 1 ? uint.Parse(ft[1]) : from + 3, Point(way[0]), Point(way[^1])));
        }
        if (_touches.Count == 0)
            return;
        var down = new HashSet<int>();
        Presentation.Input.TouchPad.Scripted = () =>
        {
            uint now = frame();
            var on = new List<Microsoft.Xna.Framework.Input.Touch.TouchLocation>();
            for (int i = 0; i < _touches.Count; i++)
            {
                var t = _touches[i];
                bool held = now >= t.From && now <= t.To, was = down.Contains(i);
                if (!held && !was)
                    continue;
                var at = Vector2.Lerp(t.At, t.End, held ? (now - t.From) / (float)Math.Max(1, t.To - t.From) : 1);
                on.Add(new(i + 1, !held ? Microsoft.Xna.Framework.Input.Touch.TouchLocationState.Released
                    : was ? Microsoft.Xna.Framework.Input.Touch.TouchLocationState.Moved : Microsoft.Xna.Framework.Input.Touch.TouchLocationState.Pressed, at));
                if (held) down.Add(i); else down.Remove(i);
            }
            return new(on.ToArray());
        };
    }

    // TF_MOUSE's moves, as the system's mouse at that frame.
    private static void ReadMouse(Func<uint> frame)
    {
        var steps = new List<(uint From, uint To, int X, int Y, char What, int Wheel)>();
        foreach (var f in (Triforge.LaunchArgs.Get("TF_MOUSE") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var r = f.Split(':');
            var ft = r[0].Split('-');
            var at = r[1].Split(',');
            uint from = uint.Parse(ft[0]);
            string what = r.Length > 2 ? r[2] : " ";
            steps.Add((from, ft.Length > 1 ? uint.Parse(ft[1]) : from + 3, int.Parse(at[0]), int.Parse(at[1]), what[0], what[0] == 'W' ? int.Parse(what[1..]) : 0));
        }
        if (steps.Count == 0)
            return;
        Presentation.Input.InputDevice.ScriptedMouse = () =>
        {
            uint now = frame();
            int x = 0, y = 0, wheel = 0;
            bool left = false, right = false;
            foreach (var s in steps)
            {
                if (now < s.From)
                    break;
                (x, y) = (s.X, s.Y);
                wheel += s.Wheel * 120;
                left = s.What == 'L' && now <= s.To;
                right = s.What == 'R' && now <= s.To;
            }
            return new(x, y, wheel, left ? Microsoft.Xna.Framework.Input.ButtonState.Pressed : default, default,
                right ? Microsoft.Xna.Framework.Input.ButtonState.Pressed : default, default, default);
        };
    }

    /// <summary>TF_HOLD: the buttons held at this frame.</summary>
    private readonly List<(uint Frame, bool Keyboard, string Name)> _presses = new();
    private uint _pressUntil;

    /// <summary>
    /// TF_PRESS="FRAME:key:NAME;FRAME:pad:NAME...": at those frames an input is reported as just pressed to the screens
    /// that wait for one (the buttons' screen), by its settings name (a key "F", "Escape"; a controller "Lb", "L2", "A"),
    /// and as held for the 4 frames after to what looks at the inputs themselves (a mod's key).
    /// </summary>
    public void InjectPresses(uint frame)
    {
        if (_pressUntil != 0 && frame >= _pressUntil)
            (_pressUntil, Presentation.Input.InputBindings.Injected) = (0, default);
        for (int i = _presses.Count - 1; i >= 0; i--)
            if (frame >= _presses[i].Frame)
            {
                var b = Presentation.Input.InputBinding.Parse(_presses[i].Name, _presses[i].Keyboard);
                Presentation.Input.InputBindings.InjectPress(b);
                (_pressUntil, Presentation.Input.InputBindings.Injected) = (frame + 4, b);
                Triforge.Diagnostics.GameLog.Log($"TF_PRESS: {_presses[i].Name} at frame {frame} ({(b.IsNone ? "unknown" : b.DisplayName)})");
                _presses.RemoveAt(i);
            }
    }

    private readonly List<(uint From, uint To, Microsoft.Xna.Framework.Input.Keys[] Keys)> _keys = new();

    /// <summary>TF_KEYS="FROM-TO:C,V,Return;...": the keyboard's keys held at those frames, the real keyboard left out. Whether the run has some.</summary>
    public bool HoldKeys(uint frame)
    {
        if (_keys.Count == 0)
            return false;
        var before = Presentation.Input.PlayerKeys.Scripted ?? Array.Empty<Microsoft.Xna.Framework.Input.Keys>();
        var held = _keys.Where(k => frame >= k.From && frame <= k.To).SelectMany(k => k.Keys).Distinct().ToArray();
        // (letters, figures and the space are typed too, as the system would say it)
        foreach (var key in held.Except(before))
            if (key is >= Microsoft.Xna.Framework.Input.Keys.A and <= Microsoft.Xna.Framework.Input.Keys.Z or >= Microsoft.Xna.Framework.Input.Keys.D0 and <= Microsoft.Xna.Framework.Input.Keys.D9 or Microsoft.Xna.Framework.Input.Keys.Space or Microsoft.Xna.Framework.Input.Keys.Back)
                TriforgeEngine.Typed(char.ToLowerInvariant((char)key));
        Presentation.Input.PlayerKeys.Scripted = held;
        return true;
    }

    public int HeldButtons(uint frame)
    {
        int buttons = 0;
        foreach (var h in _hold)
            if (frame >= h.From && frame <= h.To)
                buttons |= h.Buttons;
        return buttons | (_reach?.Buttons(frame) ?? 0);
    }

    private uint _smoothFrom = 1, _smoothTo;
    private double _smoothStep;
    private int _smoothCount;

    /// <summary>TF_SMOOTHSHOT: the game frames each picture lasts while its frames are drawn, 0 at any other moment.</summary>
    public double SmoothStep(uint frame)
    {
        if (_smoothStep == 0)
        {
            _smoothStep = -1;
            if (Triforge.LaunchArgs.Get("TF_SMOOTHSHOT") is { Length: > 0 } s)
            {
                var r = s.Split(',');
                var ft = r[0].Split('-');
                (_smoothFrom, _smoothTo) = (uint.Parse(ft[0]), uint.Parse(ft[1]));
                _smoothStep = FrameClock.GameHz / double.Parse(r[1], System.Globalization.CultureInfo.InvariantCulture);
            }
        }
        return _smoothStep > 0 && frame >= _smoothFrom && frame <= _smoothTo ? _smoothStep : 0;
    }

    /// <summary>TF_SMOOTHSHOT: the picture just drawn kept, at <paramref name="part"/> of the way to its frame.</summary>
    public void SaveSmooth(GraphicsDevice gd, uint frame, double part)
    {
        if (_shotDir == null || SmoothStep(frame) == 0)
            return;
        SavePicture(gd, Path.Combine(_shotDir, $"smooth_{_smoothCount:d4}.png"));
        File.AppendAllText(Path.Combine(_shotDir, "smooth.csv"), FormattableString.Invariant($"{_smoothCount},{frame},{part:F3},{Ram.link_x_coord},{Ram.link_y_coord},{Ram.main_module_index}.{Ram.submodule_index}\n"));
        _smoothCount++;
    }

    /// <summary>After the picture is drawn: saves it when its frame has come. True once the last one is saved.</summary>
    public bool SaveShot(GraphicsDevice gd, uint frame)
    {
        if (_reach?.Drawn(gd) == true)
            return true;
        if (_shotFrames.Count == 0 || frame < _shotFrames[0])
            return false;
        uint f = _shotFrames[0];
        _shotFrames.RemoveAt(0);
        SavePicture(gd, Path.Combine(_shotDir, $"shot_{f}.png"));
        if (_second is { IsDisposed: false })
            using (var file = File.Create(Path.Combine(_shotDir, $"second_{f}.png")))
                _second.SaveAsPng(file, _second.Width, _second.Height);
        if (WindowPicture.Elsewhere != null && WindowPicture.Instead is { IsDisposed: false } window)   // (the screens swapped: the first file has the game)
            using (var file = File.Create(Path.Combine(_shotDir, $"window_{f}.png")))
                window.SaveAsPng(file, window.Width, window.Height);
        return _shotFrames.Count == 0;
    }

    /// <summary>The picture drawn on the window, as a PNG.</summary>
    public static void SavePicture(GraphicsDevice gd, string path)
    {
        var (vw, vh) = WindowPicture.Size(gd);
        var data = new Color[vw * vh];
        WindowPicture.Read(gd, data);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using var tex = new Texture2D(gd, vw, vh);
        using var fs = File.Create(path);
        tex.SetData(data);
        tex.SaveAsPng(fs, vw, vh);
    }
}
