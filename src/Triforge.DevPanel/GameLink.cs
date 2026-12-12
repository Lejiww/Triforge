using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Triforge.DevPanel;

/// <summary>
/// The panel's side of the link (the game's: Host/DevTools/DevPanelLink): it listens on its pipe, one game at a time,
/// reads what the game sends (one JSON object a line) and sends it commands. It also starts the game again (with
/// --panel-pipe: the new game links to this panel) and stops it.
/// </summary>
public sealed class GameLink
{
    private readonly string _pipe;
    private readonly object _lock = new();
    private StreamWriter _writer;
    private Process _game;

    public GameLink(string pipe) => _pipe = pipe;

    /// <summary>A message from the game (on the link's thread).</summary>
    public event Action<JsonElement> Received;

    /// <summary>A game linked (true) or gone (false) (on the link's thread).</summary>
    public event Action<bool> Linked;

    /// <summary>The game's process ended: its exit code (on a thread of the system's).</summary>
    public event Action<int> Exited;

    public bool IsLinked { get { lock (_lock) return _writer != null; } }

    /// <summary>The game's program, its folder and its arguments (from its hello): enough to start it again.</summary>
    public string Exe { get; set; }
    public string Dir { get; set; }
    public string[] Args { get; set; } = Array.Empty<string>();

    public void Start() => new Thread(Listen) { IsBackground = true, Name = "GameLink" }.Start();

    private void Listen()
    {
        while (true)
        {
            try
            {
                using var server = new NamedPipeServerStream(_pipe, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                server.WaitForConnection();
                var writer = new StreamWriter(server, new UTF8Encoding(false)) { AutoFlush = true };
                lock (_lock)
                    _writer = writer;
                Linked?.Invoke(true);
                using (var reader = new StreamReader(server, Encoding.UTF8, false, 1 << 16, leaveOpen: true))
                {
                    string line;
                    while ((line = reader.ReadLine()) != null)
                    {
                        JsonElement msg;
                        try { msg = JsonDocument.Parse(line).RootElement.Clone(); }
                        catch (JsonException) { continue; }
                        Received?.Invoke(msg);
                    }
                }
            }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
            lock (_lock)
                _writer = null;
            Linked?.Invoke(false);
        }
    }

    /// <summary>Sends the game a command ({"cmd": name, ...}); nothing when no game is linked.</summary>
    public void Send(string cmd, object extra = null)
    {
        var d = new Dictionary<string, object> { ["cmd"] = cmd };
        if (extra != null)
            foreach (var p in extra.GetType().GetProperties())
                d[p.Name] = p.GetValue(extra);
        string line = JsonSerializer.Serialize(d);
        lock (_lock)
            try { _writer?.WriteLine(line); }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
    }

    /// <summary>Watches the game's process (its id from its hello), for its end.</summary>
    public void Watch(int pid)
    {
        try
        {
            var p = Process.GetProcessById(pid);
            p.EnableRaisingEvents = true;
            p.Exited += (_, _) =>
            {
                int code;
                try { code = p.ExitCode; } catch { code = int.MinValue; }
                Exited?.Invoke(code);
            };
            _game = p;
            if (p.HasExited)
                Exited?.Invoke(SafeExitCode(p));
        }
        catch (ArgumentException) { Exited?.Invoke(int.MinValue); }   // already gone
    }

    private static int SafeExitCode(Process p)
    {
        try { return p.ExitCode; } catch { return int.MinValue; }
    }

    public bool GameRunning
    {
        get
        {
            try { return _game != null && !_game.HasExited; }
            catch { return false; }
        }
    }

    /// <summary>Asks the game to quit, then ends it if it has not after a few seconds.</summary>
    public async Task StopAsync()
    {
        var g = _game;
        if (g == null)
            return;
        try
        {
            if (g.HasExited)
                return;
            Send("quit");
            for (int i = 0; i < 40 && !g.HasExited; i++)
                await Task.Delay(100);
            if (!g.HasExited)
                g.Kill();
            await g.WaitForExitAsync();
        }
        catch (InvalidOperationException) { }
    }

    /// <summary>
    /// Starts the game again, linked to this panel; <paramref name="build"/> false: without its --build (the mods as
    /// they are). False when there is nothing to start (no hello yet).
    /// </summary>
    public bool StartGame(bool build)
    {
        if (string.IsNullOrEmpty(Exe) || !File.Exists(Exe))
            return false;
        var psi = new ProcessStartInfo(Exe) { UseShellExecute = false, WorkingDirectory = Dir ?? Path.GetDirectoryName(Exe) };
        for (int i = 0; i < Args.Length; i++)
        {
            string a = Args[i];
            if (a == "--panel")
                continue;
            if (a == "--panel-pipe" || !build && (a == "--build" || a == "--build-config"))
            {
                i++;
                continue;
            }
            psi.ArgumentList.Add(a);
        }
        psi.ArgumentList.Add("--panel-pipe");
        psi.ArgumentList.Add(_pipe);
        _game = Process.Start(psi);
        return _game != null;
    }

    /// <summary>The arguments mention a build (--build): Rebuild means something.</summary>
    public bool Builds => Args.Contains("--build");
}
