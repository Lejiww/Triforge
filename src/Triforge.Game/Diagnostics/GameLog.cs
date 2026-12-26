using System;
using System.IO;
using Triforge.ZeldaGame;

namespace Triforge.Diagnostics;

/// <summary>
/// Logging system that writes to a file for debugging.
/// </summary>
public static class GameLog
{
    private static TextWriter _writer;   // (synchronized: files are written beside the game, and say so here)
    private static int _frameCount;
    public static int _frameCountPublic => _frameCount;
    private static string _logPath;
    private static bool _enabled = true;
    private static int _maxLines = 50000; // Limit to avoid huge files
    private static int _lineCount;

    public static void Initialize(string path = null)
    {
        _logPath = path ?? Path.Combine(GameFolders.Data, "zelda_debug.log");
        try
        {
            _writer = TextWriter.Synchronized(new StreamWriter(_logPath, false) { AutoFlush = true });
            _writer.WriteLine($"=== Triforge Debug Log - {DateTime.Now} ===");
            _writer.WriteLine();
        }
        catch { _enabled = false; }
    }

    private static byte _lastModule = 255;

    /// <summary>The game frames counted so far (the profiler's lines).</summary>
    public static long CurrentFrame => _frameCount;

    /// <summary>A game frame begins: counted, and a change of module logged (the context of a later crash).</summary>
    public static void NewFrame()
    {
        _frameCount++;
        if (Ram.main_module_index != _lastModule)
        {
            Log($"*** MODULE CHANGE: {_lastModule} -> {Ram.main_module_index} at frame {_frameCount} ***");
            _lastModule = Ram.main_module_index;
        }
    }

    /// <summary>Every line as it is logged (the program's dev panel shows them), written to the file or not.</summary>
    public static Action<string> Written;

    // the last lines, for a report (CrashReport)
    private static readonly string[] _last = new string[128];
    private static int _lastAt;

    /// <summary>The last lines logged, oldest first, <paramref name="most"/> at most (128).</summary>
    public static string[] LastLines(int most)
    {
        lock (_last)
        {
            int n = Math.Min(Math.Min(most, _last.Length), _lastAt);
            var lines = new string[n];
            for (int i = 0; i < n; i++)
                lines[i] = _last[(_lastAt - n + i) % _last.Length];
            return lines;
        }
    }

    public static void Log(string message)
    {
        Written?.Invoke(message);
        string line = $"[F{_frameCount:D4}] {HomeFolder.Hidden(message)}";
        lock (_last)
            _last[_lastAt++ % _last.Length] = line;
        if (!_enabled || _writer == null || _lineCount >= _maxLines) return;
        _writer.WriteLine(line);
        _lineCount++;
        if (_lineCount == _maxLines)
            _writer.WriteLine("--- LOG LIMIT REACHED ---");
    }

    public static void LogOnce(string key, string message)
    {
        if (!_enabled || _writer == null) return;
        lock (_loggedOnce)
            if (!_loggedOnce.Add(key))
                return;
        Log($"[ONCE] {message}");
    }
    private static readonly System.Collections.Generic.HashSet<string> _loggedOnce = new();

    public static void LogInit(string message)
    {
        Log($"[INIT] {message}");
    }

    public static void LogError(string message)
    {
        Log($"[ERROR] {message}");
    }

    public static void DumpState()
    {
        Log($"=== STATE DUMP ===");
        Log($"main_module={Ram.main_module_index} sub={Ram.submodule_index} subsub={Ram.subsubmodule_index}");
        Log($"INIDISP={Ram.INIDISP_copy:X2} TM={Ram.TM_copy:X2} TS={Ram.TS_copy:X2}");
        Log($"BGMODE={Ram.BGMODE_copy:X2} brightness={Ram.INIDISP_copy & 0xF}");
        Log($"link_pos=({Ram.link_x_coord},{Ram.link_y_coord}) dir={Ram.link_direction_facing}");
        Log($"player_indoors={Ram.player_is_indoors} handler={Ram.link_player_handler_state}");
        Log($"frame_counter={Ram.frame_counter} animated_tile_data_src={Ram.animated_tile_data_src}");
    }

    public static void Close()
    {
        if (_writer != null)
        {
            DumpState();
            _writer.WriteLine($"\n=== Log closed at frame {_frameCount} ===");
            _writer.Flush();
            _writer.Close();
            _writer = null;
        }
    }
}
