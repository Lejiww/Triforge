using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using Triforge.Api;
using INetTransport = Triforge.Api.INetTransport;
using UdpTransport = Triforge.Api.UdpTransport;
using Triforge.Host.DevTools;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// A dedicated server (as Minecraft's): no window, no sound, no player of its own. It plays its folder as a profile
/// (its server.json, its Mods folder, its saves), runs the game sixty frames a second so that the mods' server parts
/// live, and takes the players who have the same game and the same mods. Its console reads commands (help, list, kick,
/// ban, pardon, ban-ip, pardon-ip, whitelist, password, say, reload, stop, and the mods' own); what it does and refuses
/// is printed and written to the mods' log.
/// </summary>
public static class DedicatedServer
{
    private static readonly ConcurrentQueue<string> s_commands = new();
    private static volatile bool s_stop;
    private static ServerConfig s_config;

    /// <summary>Runs the server in <paramref name="folder"/> until "stop" (or the console closes). The exit code.</summary>
    public static int Run(string folder)
    {
        folder = Path.GetFullPath(folder);
        Directory.CreateDirectory(folder);
        GameFolders.PlayProfile(folder);
        Say($"Triforge {Api.Game.Version} dedicated server, in {folder}");
        // (a program in a folder that cannot be written to, a Mac application's: the player's own folder has the data)
        if (!File.Exists(GameFolders.AssetsFile))
            GameFolders.UseAssets(Path.Combine(GameFolders.Data, "Assets", "zelda3_assets.dat"));
        if (!File.Exists(GameFolders.AssetsFile))
        {
            Say($"The game data is missing ({GameFolders.AssetsFile}): put your zelda3_assets.dat there.");
            return 1;
        }
        // the game as the program starts it, without a window or sound
        var runner = new GameRunner(new AudioOutput(), new AutoTest(false));
        GameHost.Services = new ServerServices(() => s_stop = true);
        Modding.ModHost.Connect();
        GameHost.Events = new Engine.Settings.GameFileEvents(GameHost.Events);
        Engine.Settings.SettingsStore.Applied += runner.ApplySettings;
        var cfg = GameStartup.LoadSettings();
        GameStartup.LoadGame(cfg);
        runner.ApplySettings();
        GameStartup.ConfigureGame(cfg);
        // the mods of its folder: no picture is drawn here (each one a see-through pixel)
        Api.ModImage.Decoder = _ => (1, 1, new uint[1]);
        Api.ServerHub.Dedicated = true;
        Api.ServerHub.Printed = Say;   // the mods' lines (the chat) in the console
        Modding.ModLoader.LoadAll();
        if (!Modding.ModLoading.Finished)
            Modding.ModLoading.Finish();
        ModStartup.FinishMods();
        if (!Modding.ModHooks.Started)
            Modding.ModHooks.Start();   // (the network and the servers' parts go by the hooks' frames)
        foreach (var m in Modding.ModLoader.Loaded)
            Say($"mod {m.Name} {m.Version}");

        // the network, by the folder's server.json
        s_config = ServerConfig.Load(Path.Combine(folder, "server.json"));
        var session = Api.Game.Net.Session;
        session.Config = s_config;
        session.Info = s_config.Motd;
        session.MaxPlayers = s_config.MaxPlayers;
        session.RequireSameMods = true;
        session.Logged.Subscribe(Say);
        INetTransport transport = System.Net.IPAddress.TryParse(s_config.ListenAddress, out var listen) ? new UdpTransport(listen) : null;
        try { session.Host("Server", s_config.Port, transport, s_config.Announce, dedicated: true); }
        catch (System.Net.Sockets.SocketException ex)
        {
            Say($"Port {s_config.Port} cannot be listened on: {ex.Message}");
            return 1;
        }
        Say($"Listening on port {s_config.Port} (the router must let it in from the Internet). Type help for the commands.");

        new Thread(ReadConsole) { IsBackground = true, Name = "Triforge server console" }.Start();
        var clock = Stopwatch.StartNew();
        long frames = 0;
        while (!s_stop)
        {
            while (s_commands.TryDequeue(out var line))
                Command(line, session);
            // sixty game frames a second, as the console's: the mods' server parts and the network go with them
            long due = clock.ElapsedMilliseconds * 60 / 1000;
            if (frames < due)
            {
                runner.RunFrame(0);
                frames = Math.Max(frames + 1, due - 5);   // (too slow: the backlog dropped)
            }
            else
                Thread.Sleep(2);
        }
        Say("Stopping");
        session.Leave("the server stopped");
        s_config.Save();
        Modding.ModLoader.UnloadAll();
        return 0;
    }

    private static void Say(string line)
    {
        Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {line}");
    }

    private static void ReadConsole()
    {
        while (!s_stop)
        {
            string line = Console.ReadLine();
            if (line == null)
            {
                s_commands.Enqueue("stop");   // the console closed
                return;
            }
            if (line.Trim().Length != 0)
                s_commands.Enqueue(line.Trim());
        }
    }

    // ---------------------------------------------------------------- the commands

    private static readonly (string Name, string Help)[] kCommands =
    {
        ("help", "the commands"),
        ("list", "the players there"),
        ("kick <name> [why]", "sends a player away"),
        ("ban <name>", "bans a player (and sends them away)"),
        ("pardon <name>", "lifts a player's ban"),
        ("ban-ip <address>", "bans an address"),
        ("pardon-ip <address>", "lifts an address's ban (and its wrong passwords' ban)"),
        ("banlist", "the bans"),
        ("whitelist on|off|add <name>|remove <name>|list", "who may join"),
        ("op <name>", "makes a player an operator (races, what is shared)"),
        ("deop <name>", "a player an operator no more"),
        ("password <password>|off", "the password to join"),
        ("say <text>", "a message to every player"),
        ("reload", "reads server.json again"),
        ("stop", "stops the server"),
    };

    private static void Command(string line, NetSession session)
    {
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string cmd = words[0].ToLowerInvariant(), arg = words.Length > 1 ? words[1] : null;
        string rest = words.Length > 1 ? line[(line.IndexOf(' ') + 1)..].Trim() : "";
        var players = session.Peers.Where(p => !p.IsDedicatedServer).ToList();
        Api.Peer Named(string name) => players.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        switch (cmd)
        {
            case "help":
                foreach (var (name, help) in kCommands)
                    Say($"  {name} - {help}");
                foreach (var (name, c) in Api.ServerHub.Commands.OrderBy(kv => kv.Key))
                    Say($"  {name} - {c.Help} ({c.Mod.Name})");
                break;
            case "list":
                Say($"{players.Count}/{s_config.MaxPlayers} players: {string.Join(", ", players.Select(p => $"{p.Name} ({p.Ping} ms)"))}");
                break;
            case "kick" when arg != null:
                if (Named(arg) is { } kicked)
                    session.Kick(kicked, words.Length > 2 ? string.Join(' ', words.Skip(2)) : "kicked");
                else
                    Say($"No player named {arg}");
                break;
            case "ban" when arg != null:
                if (!s_config.BannedPlayers.Contains(arg, StringComparer.OrdinalIgnoreCase))
                    s_config.BannedPlayers.Add(arg);
                s_config.Save();
                if (Named(arg) is { } banned)
                    session.Kick(banned, "banned from this server");
                Say($"{arg} banned");
                break;
            case "pardon" when arg != null:
                s_config.BannedPlayers.RemoveAll(n => string.Equals(n, arg, StringComparison.OrdinalIgnoreCase));
                s_config.Save();
                Say($"{arg} may come again");
                break;
            case "ban-ip" when arg != null:
                if (!s_config.BannedIps.Contains(arg))
                    s_config.BannedIps.Add(arg);
                s_config.Save();
                Say($"{arg} banned");
                break;
            case "pardon-ip" when arg != null:
                s_config.BannedIps.Remove(arg);
                s_config.TempBans.Remove(arg);
                s_config.Save();
                Say($"{arg} may come again");
                break;
            case "banlist":
                Say($"players: {string.Join(", ", s_config.BannedPlayers)}");
                Say($"addresses: {string.Join(", ", s_config.BannedIps)}");
                Say($"for a while: {string.Join(", ", s_config.TempBans.Select(kv => $"{kv.Key} until {kv.Value.ToLocalTime():HH:mm}"))}");
                break;
            case "whitelist" when arg != null:
                switch (arg.ToLowerInvariant())
                {
                    case "on": s_config.Whitelist = true; break;
                    case "off": s_config.Whitelist = false; break;
                    case "add" when words.Length > 2:
                        if (!s_config.WhitelistNames.Contains(words[2], StringComparer.OrdinalIgnoreCase))
                            s_config.WhitelistNames.Add(words[2]);
                        break;
                    case "remove" when words.Length > 2:
                        s_config.WhitelistNames.RemoveAll(n => string.Equals(n, words[2], StringComparison.OrdinalIgnoreCase));
                        break;
                }
                s_config.Save();
                Say($"whitelist {(s_config.Whitelist ? "on" : "off")}: {string.Join(", ", s_config.WhitelistNames)}");
                break;
            case "op" when arg != null:
                if (!s_config.Operators.Contains(arg, StringComparer.OrdinalIgnoreCase))
                    s_config.Operators.Add(arg);
                s_config.Save();
                Say($"{arg} is an operator");
                break;
            case "deop" when arg != null:
                s_config.Operators.RemoveAll(n => string.Equals(n, arg, StringComparison.OrdinalIgnoreCase));
                s_config.Save();
                Say($"{arg} is an operator no more");
                break;
            case "password" when arg != null:
                s_config.Password = arg.Equals("off", StringComparison.OrdinalIgnoreCase) ? "" : rest;
                s_config.Save();
                Say(s_config.Password.Length == 0 ? "No password now" : "Password set");
                break;
            case "say" when rest.Length > 0:
                Api.ServerHub.Say(rest);
                if (!Api.ServerHub.HasChat)
                    Say($"[Server] {rest}");
                break;
            case "reload":
                s_config = ServerConfig.Load(s_config.Path);
                session.Config = s_config;
                session.Info = s_config.Motd;
                session.MaxPlayers = s_config.MaxPlayers;
                Say("server.json read again (the port changes at the next start)");
                break;
            case "stop":
                s_stop = true;
                break;
            default:
                if (Api.ServerHub.Commands.TryGetValue(cmd, out var mod))
                {
                    try { Say(mod.Run(words.Skip(1).ToArray()) ?? "done"); }
                    catch (Exception ex) { Say($"{mod.Mod.Name}: {ex.Message}"); }
                }
                else
                    Say($"Unknown command {cmd}: type help");
                break;
        }
    }

    /// <summary>What the game asks of the program, a server's answers: no screen, the reset as the program's, stop.</summary>
    private sealed class ServerServices : IHostServices
    {
        private readonly Action _stop;
        public ServerServices(Action stop) => _stop = stop;
        public bool PortAdditions => true;
        public void OpenOptions() { }
        public void ResetToTitle() => ZeldaRtl.Reset(true);
        public void Quit() => _stop();
        public void ImposeViewShape((int Sides, bool Taller, bool WideCamera)? shape) { }
        public void NoteViewShift(int x, int y) { }
        public (int X, int Y) ViewShiftOffset() => (0, 0);
        public (int X, int Y) Bg1ShiftOffset(int quarters, ref int partX, ref int partY) => (0, 0);
        public bool HudMoved => false;
        public (int X, int Y) HudShift(HudPiece piece) => (0, 0);
        public (int X, int Y) HudPictureShift(int x, int y, int width, int height, string of) => (0, 0);
    }
}
