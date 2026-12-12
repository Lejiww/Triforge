using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.Json;
using Triforge.ZeldaGame;

namespace Triforge.Host.DevTools;

/// <summary>
/// What the program tells its dev panel (<see cref="DevPanelLink"/>) and does for it: the loading's phases, the mods
/// once loaded, the game's state a few times a second (place, Link, frame rate, pause), and the panel's commands
/// (inspector, pause, turbo, reset, state slots, screenshot, the mods' data applied again, quit, the window forward).
/// </summary>
internal sealed class DevPanelSession
{
    private readonly GameRunner _runner;
    private readonly InputRouter _input;
    private readonly Action _quit;
    private readonly Func<IntPtr> _window;
    private readonly Func<bool> _waiting;
    private readonly Action _continue;
    private bool _toldWaiting;
    private string _phase;
    private int _fraction = -1;
    private long _nextStatus, _fpsStart;
    private int _pictures, _fps;
    private bool _running;

    /// <param name="waiting">the loading screen shows the mods' problems and waits for the player</param>
    /// <param name="go">starts the game anyway (as Enter there)</param>
    public DevPanelSession(GameRunner runner, InputRouter input, Action quit, Func<IntPtr> window, Func<bool> waiting, Action go)
    {
        _runner = runner;
        _input = input;
        _quit = quit;
        _window = window;
        _waiting = waiting;
        _continue = go;
    }

    /// <summary>A screenshot asked for: where to write the next picture (null: none).</summary>
    public string ShotWanted { get; set; }

    /// <summary>The mods are loading: their phase when it changes.</summary>
    public void Loading()
    {
        bool waiting = _waiting();
        if (waiting != _toldWaiting)
        {
            _toldWaiting = waiting;
            DevPanelLink.Send(new { t = "waiting", on = waiting, errors = Modding.ModLoading.Problems.Count(p => p.IsError) });
        }
        string phase = Modding.ModLoading.Phase;
        int fraction = (int)(Modding.ModLoading.Fraction * 100);
        if (phase == _phase && fraction == _fraction)
            return;
        _phase = phase;
        _fraction = fraction;
        DevPanelLink.Send(new { t = "phase", text = phase, frac = fraction / 100.0 });
    }

    /// <summary>The mods are loaded, the game starts: the mods, as the loader found them.</summary>
    public void Started()
    {
        _running = true;
        var mods = Modding.ModLoader.Entries.Select(e => new
        {
            id = e.Mod?.Id ?? Path.GetFileName(e.Folder), name = e.Mod?.Name ?? Path.GetFileName(e.Folder),
            version = e.Mod?.Version.ToString() ?? "", ok = e.Loaded, problem = e.Problem, folder = e.Folder,
        }).ToArray();
        DevPanelLink.Send(new { t = "mods", list = mods });
        DevPanelLink.Send(new { t = "running" });
    }

    /// <summary>A picture was shown (the frame rate).</summary>
    public void Pictured() => _pictures++;

    /// <summary>Each update: the panel's commands, the state now and then.</summary>
    public void Update()
    {
        foreach (var c in DevPanelLink.Commands())
            try { Run(c); }
            catch (Exception ex) { Modding.ModLog.Write("panel", Modding.ModLogLevel.Error, $"command {c}: {ex.Message}"); }
        long now = Stopwatch.GetTimestamp();
        if (now - _fpsStart >= Stopwatch.Frequency)
        {
            _fps = (int)Math.Round(_pictures * (double)Stopwatch.Frequency / (now - _fpsStart));
            _pictures = 0;
            _fpsStart = now;
        }
        if (!_running || now < _nextStatus)
            return;
        _nextStatus = now + Stopwatch.Frequency / 4;
        var link = Api.Game.Link;
        var here = Api.Game.World.Here;
        DevPanelLink.Send(new
        {
            t = "status", fps = _fps, frame = _runner.FrameCount, place = here?.Name ?? "", dungeon = Api.Game.World.CurrentDungeon?.Name ?? "",
            x = link.X, y = link.Y, hp = link.Health, maxHp = link.MaxHealth, rupees = link.Rupees, module = (int)Ram.main_module_index,
            paused = _input.Paused, turbo = _input.TurboLatched, screen = Presentation.Ui.UiScreens.TopName,
            inspector = Presentation.Ui.UiScreens.TopName == "InspectorScreen", debugger = Debugger.IsAttached,
        });
    }

    private void Run(JsonElement c)
    {
        string cmd = c.TryGetProperty("cmd", out var v) ? v.GetString() : null;
        int slot = c.TryGetProperty("slot", out var s) && s.TryGetInt32(out int n) ? n : 0;
        switch (cmd)
        {
            case "inspector":
                if (c.TryGetProperty("tab", out var tab) && tab.GetString() is { Length: > 0 } t)
                    Api.Inspector.Instance.Open(t);
                else
                    Api.Inspector.Instance.Toggle();
                break;
            case "pause": _input.Paused = !_input.Paused; break;
            case "turbo": _input.TurboLatched = !_input.TurboLatched; break;
            case "reset": _runner.Reset(); break;
            case "save": _runner.StateSlot(ZeldaRtl.kSaveLoad_Save, Math.Clamp(slot, 0, 9)); break;
            case "load": _runner.StateSlot(ZeldaRtl.kSaveLoad_Load, Math.Clamp(slot, 0, 9)); break;
            case "reloadData": Api.Definitions.ReloadAll(); break;
            case "quit": _quit(); break;
            case "continue": _continue(); break;
            case "focus": ShowWindow(_window(), 9); SetForegroundWindow(_window()); break;
            case "shot":
                string dir = Modding.ModLoader.FolderOverride != null
                    ? Path.Combine(Path.GetDirectoryName(Modding.ModLoader.FolderOverride.TrimEnd('\\', '/')), "Screenshots")
                    : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Screenshots");
                ShotWanted = Path.Combine(dir, $"shot_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png");
                break;
            default: Modding.ModLog.Write("panel", Modding.ModLogLevel.Warning, $"unknown command {c}"); break;
        }
    }

    /// <summary>The screenshot written: the panel is told where.</summary>
    public void ShotSaved(string path) => DevPanelLink.Send(new { t = "shot", path });

    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
}
