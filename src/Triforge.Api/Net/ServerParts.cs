using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// A mod's part on the server (<see cref="Mod.LoadServer"/>), as Minecraft's: the server decides the world and is the
/// master of every player connected to it. Playing alone or hosting, the server runs in this game (each mod's server
/// part runs here and its player's part follows it, as on everyone's PC); joined to another's game, the server is
/// there and this one's server part sleeps. A future dedicated server loads the same parts from its own Mods folder.
/// The server part shares states (<see cref="Share{T}"/>: sent while they change, and whole to each player who
/// comes), sends messages (<see cref="Send{T}(string, T)"/>) and listens to its player parts (<see cref="On{T}"/>);
/// on every PC the mod's player part (<see cref="ModContext.Server"/>) applies them.
/// </summary>
public sealed class ModServer
{
    internal ModServer(Mod mod) => Mod = mod;

    /// <summary>The mod.</summary>
    public Mod Mod { get; }

    /// <summary>This game is the server now (alone, or hosting): the server part runs.</summary>
    public bool IsRunning => ServerHub.ThisIsServer;

    /// <summary>
    /// A dedicated server (Triforge.Server: no player of its own, no game played here): the server part keeps its world
    /// going by itself (its time, its draws) instead of following a local Link.
    /// </summary>
    public bool IsDedicated => ServerHub.Dedicated;

    /// <summary>
    /// A command of the dedicated server's console (as a Minecraft server's): its name, what it does (help), what it does
    /// with its words; the answer is printed. "share items", "multiworld 3"...
    /// </summary>
    public void Command(string name, string help, Func<string[], string> run)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(run);
        ServerHub.Commands[name.ToLowerInvariant()] = (Mod, help ?? "", run);
    }

    /// <summary>The players connected (empty playing alone: <see cref="Player"/> is then null in <see cref="On{T}"/>).</summary>
    public IReadOnlyList<Player> Players => GamePlayers.Instance.All;

    /// <summary>Each game frame while the server runs here: the server part's own time.</summary>
    public GameEvent<FrameArgs> Frame { get; } = new("Server.Frame");

    /// <summary>A player came (the server's states are sent to them at once).</summary>
    public GameEvent<Player> PlayerJoined { get; } = new("Server.PlayerJoined");

    /// <summary>A player went.</summary>
    public GameEvent<Player> PlayerLeft { get; } = new("Server.PlayerLeft");

    /// <summary>The dedicated server's console said something to the players (its say): a chat shows it as the server's.</summary>
    public GameEvent<string> ConsoleSaid { get; } = new("Server.ConsoleSaid");

    /// <summary>A line in the server's console (a dedicated server's: the chat, what happens); the mods' log otherwise.</summary>
    public void Print(string line)
    {
        if (ServerHub.Printed is { } print)
            print(line ?? "");
        else
            ModLog.Write(Mod.Name, line ?? "");
    }

    internal readonly Dictionary<string, (Func<string> Read, int Every)> States = new(StringComparer.Ordinal);
    internal readonly Dictionary<string, (long Last, string Json)> Sent = new(StringComparer.Ordinal);
    internal readonly Dictionary<string, List<Action<Player, JsonElement>>> Handlers = new(StringComparer.Ordinal);

    /// <summary>
    /// A state the server decides, read <paramref name="perSecond"/> times a second and sent to every player's part
    /// when it changed (whole to each player who comes); they get it with <see cref="ServerLink.OnShared{T}"/>.
    /// </summary>
    public void Share<T>(string key, Func<T> state, int perSecond = 2)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(state);
        States[key] = (() => JsonSerializer.Serialize(state()), 1000 / Math.Clamp(perSecond, 1, 60));
    }

    /// <summary>A message to every player's part (this game's too): <see cref="ServerLink.On{T}"/>.</summary>
    public void Send<T>(string key, T message)
    {
        if (IsRunning)
            ServerHub.FromServer(this, key, JsonSerializer.Serialize(message), null);
    }

    /// <summary>A message to one player's part.</summary>
    public void Send<T>(Player to, string key, T message)
    {
        ArgumentNullException.ThrowIfNull(to);
        if (IsRunning)
            ServerHub.FromServer(this, key, JsonSerializer.Serialize(message), to);
    }

    /// <summary>What the server does with a player part's message (<see cref="ServerLink.Send{T}"/>); the player who
    /// sent it (null: this game's own, playing alone).</summary>
    public void On<T>(string key, Action<Player, T> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (!Handlers.TryGetValue(key, out var list))
            Handlers[key] = list = new();
        list.Add((p, e) => handler(p, e.Deserialize<T>()));
    }
}

/// <summary>
/// A mod's player part's line to its double on the server (<see cref="ModContext.Server"/>): what the server shares
/// and says, applied here; requests sent to it. Alone or hosting the server is in this game and every message comes
/// at once; joined, it comes from the host's game.
/// </summary>
public sealed class ServerLink
{
    internal ServerLink(Mod mod) => Mod = mod;

    /// <summary>The mod.</summary>
    public Mod Mod { get; }

    /// <summary>The server is another game's (joined to it): this game's server part sleeps.</summary>
    public bool IsRemote => !ServerHub.ThisIsServer;

    internal readonly Dictionary<string, List<Action<JsonElement>>> Shared = new(StringComparer.Ordinal);
    internal readonly Dictionary<string, List<Action<JsonElement>>> Messages = new(StringComparer.Ordinal);

    /// <summary>What to do with a state the server shares (<see cref="ModServer.Share{T}"/>), each time it comes.</summary>
    public void OnShared<T>(string key, Action<T> apply) => Add(Shared, key, e => apply(e.Deserialize<T>()));

    /// <summary>What to do with the server's messages (<see cref="ModServer.Send{T}(string, T)"/>).</summary>
    public void On<T>(string key, Action<T> handler) => Add(Messages, key, e => handler(e.Deserialize<T>()));

    /// <summary>A message to the mod's server part (<see cref="ModServer.On{T}"/>).</summary>
    public void Send<T>(string key, T message) => ServerHub.ToServer(this, key, JsonSerializer.Serialize(message));

    private static void Add(Dictionary<string, List<Action<JsonElement>>> d, string key, Action<JsonElement> a)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (!d.TryGetValue(key, out var list))
            d[key] = list = new();
        list.Add(a);
    }
}

/// <summary>
/// The servers' and players' parts of every mod, and the game's own world (the time and the weather, which the server
/// decides too): messages carried at once inside this game when it is the server, by the network otherwise.
/// </summary>
internal static class ServerHub
{
    /// <summary>A mod part's message: its mod, its key, its value as JSON; what it is.</summary>
    internal sealed class Wire
    {
        public string Mod { get; set; }
        public string Key { get; set; }
        public string Json { get; set; }
        public int Kind { get; set; }   // 0 a shared state, 1 a server's message, 2 a player's message to its server
    }

    private static readonly Dictionary<string, (ModServer Server, ServerLink Link)> s_mods = new(StringComparer.Ordinal);
    private static readonly System.Diagnostics.Stopwatch s_clock = System.Diagnostics.Stopwatch.StartNew();
    private static NetSession s_watched;
    private static bool s_started;

    private static NetSession Session => GameNet.Instance.Session;

    /// <summary>This game is the server: alone, or hosting.</summary>
    public static bool ThisIsServer => !Session.IsConnected || Session.IsHost;

    /// <summary>This program is a dedicated server: no player of its own (nothing delivered to a local player part).</summary>
    public static bool Dedicated { get; internal set; }

    /// <summary>The mods' console commands (a dedicated server's): name -> its mod, its help, what it does.</summary>
    public static readonly Dictionary<string, (Mod Mod, string Help, Func<string[], string> Run)> Commands = new(StringComparer.OrdinalIgnoreCase);

    internal static List<string> s_operators = new();

    /// <summary>A name among the server's operators (server.json's Operators: read there, shared with the players).</summary>
    public static bool IsOperator(string name)
    {
        var ops = ThisIsServer ? Session.Config?.Operators : s_operators;
        return name != null && ops != null && ops.Any(n => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The server says something to every player (the console's say).</summary>
    public static void Say(string text)
    {
        // a mod's chat shows it (the server's line), else every player sees it as a notice
        var chats = s_mods.Values.Where(m => m.Server.ConsoleSaid.HasHandlers).ToList();
        foreach (var m in chats)
            m.Server.ConsoleSaid.Raise(text);
        if (chats.Count == 0)
            FromServer(Of(GameWorld.Owner).Item1, "say", JsonSerializer.Serialize(text), null);
    }

    /// <summary>A mod shows the console's say in its chat (and prints it there).</summary>
    public static bool HasChat => s_mods.Values.Any(m => m.Server.ConsoleSaid.HasHandlers);

    /// <summary>The dedicated server's console (its lines printed there; null: none, the mods' log).</summary>
    internal static Action<string> Printed { get; set; }

    /// <summary>A mod's two parts (the loader, once).</summary>
    public static (ModServer, ServerLink) Of(Mod mod)
    {
        if (!s_mods.TryGetValue(mod.Id, out var parts))
            s_mods[mod.Id] = parts = (new ModServer(mod), new ServerLink(mod));
        Start();
        return parts;
    }

    private static void Start()
    {
        if (s_started)
            return;
        s_started = true;
        GameWorld.Load(Of(GameWorld.Owner));
        EventHub.Instance.Frame.Ended.Subscribe(f => AfterFrame(f));
    }

    private static void Watch()
    {
        if (s_watched == Session)
            return;
        s_watched = Session;
        s_watched.Register<Wire>();
        s_watched.On<Wire>(Received);
        s_watched.PeerJoined.Subscribe(peer =>
        {
            if (!Session.IsHost)
                return;
            var player = GamePlayers.Instance.All.FirstOrDefault(p => p.Peer == peer);
            foreach (var (server, _) in s_mods.Values)
            {
                foreach (var (key, s) in server.States)
                    if (Read(server, key, s.Read) is { } json)
                        Session.Send(peer, new Wire { Mod = server.Mod.Id, Key = key, Json = json });
                if (player != null)
                    server.PlayerJoined.Raise(player);
            }
        });
        s_watched.PeerLeft.Subscribe(e =>
        {
            if (!Session.IsHost)
                return;
            var player = new Player(e.Peer);
            foreach (var (server, _) in s_mods.Values)
                server.PlayerLeft.Raise(player);
        });
    }

    // Each game frame: the servers' parts run (here when this game is the server), their states that changed sent.
    private static void AfterFrame(FrameArgs f)
    {
        Watch();
        if (!ThisIsServer)
            return;
        long now = s_clock.ElapsedMilliseconds;
        foreach (var (server, _) in s_mods.Values)
        {
            server.Frame.Raise(f);
            foreach (var (key, s) in server.States)
            {
                server.Sent.TryGetValue(key, out var last);
                if (now - last.Last < s.Every)
                    continue;
                if (Read(server, key, s.Read) is not { } json || json == last.Json)
                {
                    server.Sent[key] = (now, last.Json);
                    continue;
                }
                server.Sent[key] = (now, json);
                FromServer(server, key, json, null, state: true);
            }
        }
    }

    private static string Read(ModServer server, string key, Func<string> read)
    {
        try { return read(); }
        catch (Exception ex)
        {
            ModLog.Error(server.Mod, $"server state \"{key}\"", ex);
            return null;
        }
    }

    /// <summary>A server part's state or message: to this game's player part at once, and to the others.</summary>
    public static void FromServer(ModServer server, string key, string json, Player to, bool state = false)
    {
        var wire = new Wire { Mod = server.Mod.Id, Key = key, Json = json, Kind = state ? 0 : 1 };
        if (!Dedicated && (to == null || to.IsMe))
            Deliver(wire, null);
        if (Session.IsConnected && Session.IsHost)
        {
            if (to == null)
                Session.Send(wire);
            else if (!to.IsMe)
                Session.Send(to.Peer, wire);
        }
    }

    /// <summary>A player part's message to its server: at once when the server is this game, to the host otherwise.</summary>
    public static void ToServer(ServerLink link, string key, string json)
    {
        var wire = new Wire { Mod = link.Mod.Id, Key = key, Json = json, Kind = 2 };
        if (ThisIsServer)
            Deliver(wire, GamePlayers.Instance.Me);
        else if (Session.Peers.FirstOrDefault(p => p.IsHost) is { } host)
            Session.Send(host, wire);
    }

    private static void Received(Peer from, Wire wire)
    {
        if (wire.Kind == 2)
        {
            if (Session.IsHost)
                Deliver(wire, GamePlayers.Instance.All.FirstOrDefault(p => p.Peer == from));
        }
        else if (from.IsHost)
            Deliver(wire, null);
    }

    private static void Deliver(Wire wire, Player from)
    {
        if (wire.Mod == null || wire.Key == null || !s_mods.TryGetValue(wire.Mod, out var parts))
            return;
        JsonElement value;
        try { value = JsonDocument.Parse(wire.Json ?? "null").RootElement.Clone(); }
        catch (JsonException) { return; }
        if (wire.Kind == 2)
        {
            if (parts.Server.Handlers.TryGetValue(wire.Key, out var hs))
                foreach (var h in hs)
                    Run(parts.Server.Mod, wire.Key, () => h(from, value));
            return;
        }
        var d = wire.Kind == 0 ? parts.Link.Shared : parts.Link.Messages;
        if (d.TryGetValue(wire.Key, out var list))
            foreach (var a in list)
                Run(parts.Link.Mod, wire.Key, () => a(value));
    }

    private static void Run(Mod mod, string key, Action a)
    {
        try { a(); }
        catch (Exception ex) { ModLog.Error(mod, $"\"{key}\" from the server or a player", ex); }
    }
}

/// <summary>
/// The game's own world, decided by the server as the mods' are: the time and the weather (<c>Game.Time</c>,
/// <c>Game.Weather</c>) given to every player who is not the server.
/// </summary>
internal static class GameWorld
{
    internal sealed class OwnerMod : Mod
    {
        public override string Id => "Game";
        public override string Name => "The game";
        public override System.Version Version => new(1, 0, 0);
        public override void Load(ModContext context) { }
        public override void LoadServer(ModServer server) { }
    }

    internal static readonly OwnerMod Owner = new();

    internal sealed class World
    {
        public double Minutes { get; set; }
        public int DaysPerSeason { get; set; }
        public int HeldSeason { get; set; } = -1;
        public WeatherKind Weather { get; set; }
        public WeatherKind Here { get; set; }
        public bool IsRaining { get; set; }
        public double SnowCover { get; set; }
        public double Wind { get; set; }
    }

    private static void NotificationsSay(string text) => Notifications.Instance.Show(null, 0, "SERVER", text, 0xff4ec8f0);

    public static void Load((ModServer Server, ServerLink Link) parts)
    {
        parts.Server.Share("world", () =>
        {
            var t = GameTime.Instance;
            var w = GameWeather.Instance;
            return new World
            {
                Minutes = Math.Round(t.Minutes, 1), DaysPerSeason = t.DaysPerSeason, HeldSeason = t.HeldSeason is { } s ? (int)s : -1,
                Weather = w.Kind, Here = w.Here, IsRaining = w.IsRaining, SnowCover = Math.Round(w.SnowCover, 2), Wind = Math.Round(w.Wind, 2),
            };
        });
        parts.Server.Share("operators", () => GameNet.Instance.Session.Config?.Operators ?? new List<string>());
        parts.Link.OnShared<List<string>>("operators", v => ServerHub.s_operators = v ?? new());
        parts.Link.On<string>("say", text => NotificationsSay(text));
        parts.Link.OnShared<World>("world", h =>
        {
            if (!parts.Link.IsRemote)
                return;   // the server is this game: it is its world
            var t = GameTime.Instance;
            var w = GameWeather.Instance;
            // the clock runs here too between two of the server's: only a real gap is put right (no jitter)
            if (Math.Abs(t.Minutes - h.Minutes) > 2)
                t.Minutes = h.Minutes;
            t.DaysPerSeason = h.DaysPerSeason;
            t.HeldSeason = h.HeldSeason >= 0 ? (Season)h.HeldSeason : null;
            w.Kind = h.Weather;
            w.Here = h.Here;
            w.IsRaining = h.IsRaining;
            w.SnowCover = h.SnowCover;
            w.Wind = h.Wind;
        });
    }
}
