using System.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.ZeldaGame;

namespace Triforge.Host.DevTools;

/// <summary>
/// The automated test runs, set by environment variables:
/// TF_SHOT="SLOT (-1: title screen),FRAME;FRAME...,DIR" loads a state slot, saves the final picture (after every shader
/// pass) as DIR/shot_FRAME.png at those game frames after the load, then quits;
/// TF_HOLD="FROM-TO:BUTTONS;..." holds joypad buttons (<see cref="JoypadButtons"/> bits) during those frames;
/// TF_REPLAY=FILE plays a state file's recorded play instead of loading the slot;
/// TF_OPEN=pause / quit / options opens that HD screen at start, "pause:N" / "quit:N" at the N-th frame instead
/// ("pause:N1,N2,...": at each of those frames).
/// </summary>
public sealed class TestRun
{
    private readonly List<uint> _shotFrames = new();
    private readonly List<(uint From, uint To, int Buttons)> _hold = new();
    private string _shotDir;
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
            (_openAt, _openAsk, open) = (openAt, open.StartsWith("quit") ? "Quit" : null, null);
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
    public void Start()
    {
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
        foreach (var pr in (Triforge.LaunchArgs.Get("TF_PRESS") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var q = pr.Split(':', 3);
            if (q.Length == 3 && uint.TryParse(q[0], out uint at))
                _presses.Add((at, q[1] == "key", q[2]));
        }
        foreach (var h in (Triforge.LaunchArgs.Get("TF_HOLD") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var r = h.Split(':');
            var ft = r[0].Split('-');
            _hold.Add((uint.Parse(ft[0]), uint.Parse(ft[1]), int.Parse(r[1])));
        }
    }

    /// <summary>TF_HOLD: the buttons held at this frame.</summary>
    private readonly List<(uint Frame, bool Keyboard, string Name)> _presses = new();

    /// <summary>
    /// TF_PRESS="FRAME:key:NAME;FRAME:pad:NAME...": at those frames an input is reported as just pressed to the screens
    /// that wait for one (the buttons' screen), by its settings name (a key "F", "Escape"; a controller "Lb", "L2", "A").
    /// </summary>
    public void InjectPresses(uint frame)
    {
        for (int i = _presses.Count - 1; i >= 0; i--)
            if (frame >= _presses[i].Frame)
            {
                var b = Presentation.Input.InputBinding.Parse(_presses[i].Name, _presses[i].Keyboard);
                Presentation.Input.InputBindings.InjectPress(b);
                Triforge.Diagnostics.GameLog.Log($"TF_PRESS: {_presses[i].Name} at frame {frame} ({(b.IsNone ? "unknown" : b.DisplayName)})");
                _presses.RemoveAt(i);
            }
    }

    public int HeldButtons(uint frame)
    {
        int buttons = 0;
        foreach (var h in _hold)
            if (frame >= h.From && frame <= h.To)
                buttons |= h.Buttons;
        return buttons;
    }

    /// <summary>After the picture is drawn: saves it when its frame has come. True once the last one is saved.</summary>
    public bool SaveShot(GraphicsDevice gd, uint frame)
    {
        if (_shotFrames.Count == 0 || frame < _shotFrames[0])
            return false;
        uint f = _shotFrames[0];
        _shotFrames.RemoveAt(0);
        SavePicture(gd, Path.Combine(_shotDir, $"shot_{f}.png"));
        return _shotFrames.Count == 0;
    }

    /// <summary>The picture drawn (the back buffer) as a PNG.</summary>
    public static void SavePicture(GraphicsDevice gd, string path)
    {
        int vw = gd.PresentationParameters.BackBufferWidth, vh = gd.PresentationParameters.BackBufferHeight;
        var data = new Color[vw * vh];
        gd.GetBackBufferData(data);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using var tex = new Texture2D(gd, vw, vh);
        using var fs = File.Create(path);
        tex.SetData(data);
        tex.SaveAsPng(fs, vw, vh);
    }
}
