using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using Triforge.Diagnostics;

namespace Triforge.Host.DevTools;

/// <summary>
/// The link to the dev panel (src/Triforge.DevPanel: DevPanel\Triforge.DevPanel.exe next to the game), the window a
/// mod maker watches the game from. --panel: the game opens a panel, then talks to it; --panel-pipe NAME: the panel
/// is there already (it started this game again) and listens on NAME. One JSON object a line, both ways:
/// the game sends what it does (hello, phase, log, mods, running, status, shot, crash, bye), the panel sends
/// commands ({"cmd": ...}), run on the game's thread by <see cref="Commands"/>. Nothing of it without the arguments.
/// </summary>
public static class DevPanelLink
{
    private static readonly BlockingCollection<string> s_out = new(new ConcurrentQueue<string>(), 50000);
    private static readonly ConcurrentQueue<JsonElement> s_in = new();
    private static string s_pipe;

    /// <summary>A panel is (or will be) linked.</summary>
    public static bool Active => s_pipe != null;

    /// <summary>Opens the link from the program's arguments (--panel, --panel-pipe NAME); false when there is none.</summary>
    public static bool Start(string[] args)
    {
        int i = Array.IndexOf(args, "--panel-pipe");
        if (i >= 0 && i + 1 < args.Length)
            s_pipe = args[i + 1];
        else if (args.Contains("--panel") && !OpenPanel(args))
            return false;
        if (s_pipe == null)
            return false;

        Modding.ModLog.Written += (src, lvl, msg, detail) => Log(src, (int)lvl, msg, detail);
        GameLog.Written += msg => Log("engine", 0, msg, null);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            var ex = e.ExceptionObject as Exception;
            Send(new { t = "crash", msg = ex?.Message ?? "unknown error", detail = ex?.ToString() });
            Thread.Sleep(300);   // the writer sends it before the process goes
        };
        var me = Process.GetCurrentProcess();
        Send(new
        {
            t = "hello", pid = me.Id, exe = me.MainModule?.FileName, dir = AppDomain.CurrentDomain.BaseDirectory,
            args = args.Where(a => a != "--panel").ToArray(), mods = Modding.ModLoader.ModsFolder,
            api = Api.ModApi.Version.ToString(), debugger = Debugger.IsAttached,
        });
        new Thread(Run) { IsBackground = true, Name = "DevPanelLink" }.Start();
        return true;
    }

    // The game opens its panel: a pipe name of its own, the panel told to listen on it.
    private static bool OpenPanel(string[] args)
    {
        string exe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DevPanel", "Triforge.DevPanel.exe");
        if (!File.Exists(exe))
            return false;
        string pipe = $"triforge-panel-{Environment.ProcessId}-{Environment.TickCount64 & 0xFFFFFF:x}";
        try
        {
            var psi = new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe) };
            psi.ArgumentList.Add("--pipe");
            psi.ArgumentList.Add(pipe);
            foreach (var a in LaunchArgs.ArgumentsStartingWith("TF_PANEL_"))
                psi.ArgumentList.Add(a);   // the panel's test settings, passed on (no environment variable)
            Process.Start(psi);
            s_pipe = pipe;
            return true;
        }
        catch (Exception ex)
        {
            GameLog.Log($"dev panel: cannot start {exe}: {ex.Message}");
            return false;
        }
    }

    // Linked once: a panel closed stays closed (the game goes on without it).
    private static void Run()
    {
        using var pipe = new NamedPipeClientStream(".", s_pipe, PipeDirection.InOut, PipeOptions.Asynchronous);
        try { pipe.Connect(15000); }
        catch (Exception) { s_out.CompleteAdding(); return; }   // no panel: nothing more is queued
        new Thread(() => Read(pipe)) { IsBackground = true, Name = "DevPanelLink.read" }.Start();
        var w = new StreamWriter(pipe, new UTF8Encoding(false)) { AutoFlush = false };
        try
        {
            foreach (string line in s_out.GetConsumingEnumerable())
            {
                w.WriteLine(line);
                if (s_out.Count == 0)
                    w.Flush();
            }
            w.Flush();
        }
        catch (IOException) { }   // the panel closed
        catch (ObjectDisposedException) { }
        s_out.CompleteAdding();
    }

    private static void Read(Stream pipe)
    {
        try
        {
            using var r = new StreamReader(pipe, Encoding.UTF8, false, 4096, leaveOpen: true);
            string line;
            while ((line = r.ReadLine()) != null)
                try { s_in.Enqueue(JsonDocument.Parse(line).RootElement.Clone()); }
                catch (JsonException) { }
        }
        catch (IOException) { }
        catch (ObjectDisposedException) { }
    }

    /// <summary>Sends a message (a JSON object), queued while the panel is not linked yet.</summary>
    public static void Send(object message)
    {
        if (s_pipe != null && !s_out.IsAddingCompleted)
            s_out.TryAdd(JsonSerializer.Serialize(message));
    }

    private static void Log(string src, int level, string msg, string detail) =>
        Send(new { t = "log", time = DateTime.Now.ToString("HH:mm:ss.fff"), src, lvl = level, msg, detail });

    /// <summary>The panel's commands since the last call (run on the game's thread).</summary>
    public static IEnumerable<JsonElement> Commands()
    {
        while (s_in.TryDequeue(out var c))
            yield return c;
    }

    /// <summary>The game is closing: the panel is told, what is queued sent.</summary>
    public static void Stop()
    {
        if (s_pipe == null)
            return;
        Send(new { t = "bye" });
        s_out.CompleteAdding();
        for (int i = 0; i < 50 && s_out.Count != 0; i++)
            Thread.Sleep(10);
    }
}
