using System;
using System.Collections.Generic;
using System.IO;
using Triforge.ZeldaGame;

namespace Triforge.Host.DevTools;

/// <summary>
/// The determinism test, for games played together and replays (--TF_DETERMINISM="FRAMES[,SEED[,SNAP]]"): game file 1
/// started from the title (A pressed on frames 100-370), then FRAMES frames of play by seeded random buttons, as fast
/// as the PC runs them, nothing drawn; the game's hash (WRAM, SRAM) written every 60 frames to --TF_DETLOG (default
/// determinism.log in the profile). Two games given the same seed write the same lines when the game is deterministic
/// (tools/determinism.sh compares them). SNAP > 0: every 3 x SNAP frames, the state is captured in memory, SNAP frames
/// run, the state put back and the same SNAP frames run again: each frame's hash must be the same (else the first
/// frame that differs and its WRAM addresses are logged).
/// </summary>
public sealed class DeterminismTest
{
    private const int kPlayFrom = 400;

    private readonly int _frames, _snap;
    private ulong _rng;
    private readonly StreamWriter _log;
    private int _frame, _segLeft, _segButtons, _pressLeft;
    private readonly List<string> _summary = new();

    // the capture / restore check
    private enum Check { None, Record, Replay }
    private Check _check;
    private ZeldaRtl.GameSnapshot _snapshot;
    private ulong _upperHash;
    private byte[] _upperFirst = Array.Empty<byte>();
    private readonly List<int> _inputs = new();
    private readonly List<ulong> _hashes = new();
    private readonly List<byte[]> _rams = new();
    private int _at, _checks, _checkFailures;
    private ZeldaRtl.GameSnapshot _end;   // the state at the end of the frames recorded (a failed check goes on from it)
    private readonly List<string> _lines = new();   // the 60-frame lines of the frames recorded

    public bool Active => _log != null;
    public bool Done { get; private set; }

    public DeterminismTest()
    {
        string arg = LaunchArgs.Get("TF_DETERMINISM");
        if (string.IsNullOrEmpty(arg))
            return;
        var p = arg.Split(',');
        _frames = int.Parse(p[0]);
        _rng = p.Length > 1 ? ulong.Parse(p[1]) : 1;
        if (_rng == 0) _rng = 1;
        _snap = p.Length > 2 ? int.Parse(p[2]) : 0;
        string path = LaunchArgs.Get("TF_DETLOG") ?? Path.Combine(GameFolders.Profile, "determinism.log");
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
        _log = new StreamWriter(path, false) { AutoFlush = false };
        _log.WriteLine($"# determinism: {_frames} frames, seed {_rng}, snap {_snap}");
    }

    /// <summary>Runs up to <paramref name="batch"/> frames; true once the test is over (the log written).</summary>
    public bool Run(GameRunner runner, int batch)
    {
        for (int i = 0; i < batch && !Done; i++)
            Step(runner);
        _log.Flush();
        return Done;
    }

    private void Step(GameRunner runner)
    {
        if (_check == Check.None && _snap > 0 && _frame >= kPlayFrom && (_frame - kPlayFrom) % (3 * _snap) == 0 && _frame < kPlayFrom + _frames - _snap)
            StartCheck();
        int buttons = _check == Check.Replay ? _inputs[_at] : NextButtons();
        runner.RunFrame(buttons);
        ulong h = ZeldaRtl.StateHash();
        switch (_check)
        {
            case Check.None:
                _frame++;
                if (_frame % 60 == 0)
                    _log.WriteLine(Line(_frame, h));
                if (_frame >= kPlayFrom + _frames)
                    Finish();
                break;
            case Check.Record:
                _inputs.Add(buttons);
                _hashes.Add(h);
                _rams.Add((byte[])Ram.g_ram.Clone());
                if ((_frame + _inputs.Count) % 60 == 0)
                    _lines.Add(Line(_frame + _inputs.Count, h));
                if (_inputs.Count == _snap)
                {
                    _upperFirst = GameHost.Events.CaptureState() ?? Array.Empty<byte>();
                    _upperHash = ZeldaRtl.Fnv(_upperFirst);
                    _end = ZeldaRtl.CaptureState();
                    ZeldaRtl.RestoreState(_snapshot);
                    (_check, _at) = (Check.Replay, 0);
                }
                break;
            case Check.Replay:
                if (h != _hashes[_at])
                {
                    Failed($"frame {_frame + _at + 1} (the {_at + 1}th after the capture): the hash differs after the state was put back; WRAM differs at {Diff(_rams[_at])}");
                    ZeldaRtl.RestoreState(_end);   // on from the frames as first run
                    EndCheck();
                    return;
                }
                if (++_at == _snap)
                {
                    if (UpperHash() != _upperHash)
                    {
                        // both parts beside the log, to compare (their JSON after the engine's few bytes)
                        string dir = Path.GetDirectoryName(Path.GetFullPath(LaunchArgs.Get("TF_DETLOG") ?? Path.Combine(GameFolders.Profile, "determinism.log")));
                        File.WriteAllBytes(Path.Combine(dir, $"upper_{_frame + _snap}_first.bin"), _upperFirst);
                        File.WriteAllBytes(Path.Combine(dir, $"upper_{_frame + _snap}_again.bin"), GameHost.Events.CaptureState() ?? Array.Empty<byte>());
                        Failed($"frame {_frame + _snap}: the mods' part of the state differs after the state was put back (upper_{_frame + _snap}_*.bin)");
                    }
                    EndCheck();
                }
                break;
        }
    }

    private void StartCheck()
    {
        _snapshot = ZeldaRtl.CaptureState();
        _inputs.Clear(); _hashes.Clear(); _rams.Clear();
        _check = Check.Record;
        _checks++;
    }

    // The frames replayed: the play goes on from there, as if they had run once.
    private void EndCheck()
    {
        _frame += _snap;
        _check = Check.None;
        _snapshot = _end = null;
        _rams.Clear();
        foreach (var l in _lines)   // the 60-frame lines of those frames, as a run without the check writes them
            _log.WriteLine(l);
        _lines.Clear();
    }

    // every 600 frames the mods' part of the state too (their game file data, their sprites: not in WRAM)
    private static string Line(int frame, ulong h) =>
        $"{frame} {h:x16} module {Ram.main_module_index:x2} area {Ram.overworld_area_index:x2} room {Ram.dungeon_room_index:x3} features {Features.enhanced_features0:x8}" +
        (frame % 600 == 0 ? $" mods {UpperHash():x16}" : "");

    private static ulong UpperHash() => GameHost.Events.CaptureState() is { } part ? ZeldaRtl.Fnv(part) : 0;

    private void Failed(string what)
    {
        _checkFailures++;
        string line = $"CHECK FAILED: {what}";
        _log.WriteLine(line);
        if (_summary.Count < 20) _summary.Add(line);
    }

    private static string Diff(byte[] expected)
    {
        var list = new List<string>();
        for (int a = 0; a < expected.Length && list.Count < 24; a++)
            if (expected[a] != Ram.g_ram[a])
                list.Add($"{a:x5} ({expected[a]:x2} then {Ram.g_ram[a]:x2})");
        return list.Count == 0 ? "nowhere (SRAM)" : string.Join(", ", list);
    }

    private void Finish()
    {
        _log.WriteLine($"# done: {_frames} frames played; {(_snap > 0 ? $"{_checks} captures put back, {_checkFailures} failed" : "no capture check")}");
        Done = true;
        _log.Flush();
        _log.Dispose();
    }

    // Game file 1 started (A pulses as tools/TestProbe/play.sh), then seeded random play: a direction (or none) for
    // 6-40 frames, sometimes the sword (B), A, Y; never Start or Select (the menus would be played instead).
    private int NextButtons()
    {
        int f = _frame;
        if (f < kPlayFrom)
            return f >= 100 && f <= 373 && (f - 100) % 30 <= 3 ? JoypadButtons.A : 0;
        if (_segLeft <= 0)
        {
            _segLeft = 6 + (int)(Next() % 35);
            int[] dirs = { 0, JoypadButtons.Up, JoypadButtons.Down, JoypadButtons.Left, JoypadButtons.Right,
                           JoypadButtons.Up | JoypadButtons.Left, JoypadButtons.Up | JoypadButtons.Right,
                           JoypadButtons.Down | JoypadButtons.Left, JoypadButtons.Down | JoypadButtons.Right };
            _segButtons = dirs[Next() % (ulong)dirs.Length];
            ulong r = Next() % 100;
            int press = r < 25 ? JoypadButtons.B : r < 30 ? JoypadButtons.A : r < 34 ? JoypadButtons.Y : 0;
            _segButtons |= press << 16;   // the button pressed for the segment's first frames (kept apart)
            _pressLeft = press != 0 ? 1 + (int)(Next() % 8) : 0;
        }
        _segLeft--;
        int b = _segButtons & 0xffff;
        if (_pressLeft > 0)
        {
            _pressLeft--;
            b |= _segButtons >> 16;
        }
        return b;
    }

    private ulong Next()
    {
        _rng ^= _rng << 13;
        _rng ^= _rng >> 7;
        _rng ^= _rng << 17;
        return _rng;
    }
}
