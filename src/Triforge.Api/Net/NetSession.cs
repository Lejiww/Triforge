using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using Triforge.Modding;
using Triforge.Engine.Play;

namespace Triforge.Api;

/// <summary>A player of a session: its number (1 the host), its name.</summary>
public sealed class Peer
{
    internal Peer(int id, string name) => (Id, Name) = (id, name);

    /// <summary>Its number in the session (1: the host).</summary>
    public int Id { get; }

    /// <summary>A dedicated server (the host with no player of its own): not one of the players.</summary>
    public bool IsDedicatedServer { get; internal set; }
    /// <summary>The player's name.</summary>
    public string Name { get; internal set; }

    /// <summary>The time a message takes to it and back, in milliseconds (measured each second; -1 not yet).</summary>
    public int Ping { get; internal set; } = -1;

    /// <summary>
    /// What differs between this player's game and the host's (version, game data, options, mods), in words; empty when
    /// it is the same game. Known by the host (a player's own list is empty).
    /// </summary>
    public IReadOnlyList<string> Differences { get; internal set; } = System.Array.Empty<string>();

    /// <summary>The mods' own data on this player.</summary>
    public PropertyBag Properties { get; } = new();

    /// <summary>It hosts the session.</summary>
    public bool IsHost => Id == 1;
    /// <summary>The player's name and number in the session, for logs.</summary>
    public override string ToString() => $"{Name} #{Id}";
}

/// <summary>A player who left a session, and why.</summary>
/// <param name="Peer">The player.</param>
/// <param name="Reason">Why.</param>
public readonly record struct PeerLeftArgs(Peer Peer, string Reason);

/// <summary>
/// A network session (<see cref="GameNet.Session"/>, or one of a mod's own): a host and the players who joined it, the
/// messages they send each other, the actors they share. Over any transport (<see cref="INetTransport"/>; TCP by
/// default: the local network, the Internet by address). Everything arrives on the game's thread, at the end of a
/// frame.
/// <code>
/// sealed class Chat { public string Text { get; set; } }   // a message: a class of the mod's
/// </code>
/// <code>
/// var s = Game.Net.Session;
/// s.Host("Ann");                             // or s.Join("192.168.1.20", name: "Zelda")
/// s.On&lt;Chat&gt;((from, m) => Game.Texts.Show($"{from.Name}: {m.Text}"));
/// s.Send(new Chat { Text = "Hello!" });
/// s.Share(Game.Link, "link", "MyMod.Ghost");   // the others see a "MyMod.Ghost" look where Link is
/// </code>
/// A message is any class System.Text.Json can write (public properties); its name on the network is
/// <see cref="Register{T}"/>'s, or its full type name. Only the types this side registered or listens to are read.
/// </summary>
public sealed class NetSession : IDisposable
{
    /// <summary>The port a host listens on by default.</summary>
    public const int DefaultPort = 47631;

    /// <summary>The port the hosts announce themselves on, on the local network.</summary>
    public const int DiscoveryPort = 47630;

    private enum Kind : byte { Hello = 1, Welcome, Refused, Joined, Left, Data, Ping, Pong, Challenge, StatusAsk, Status }

    private sealed record HelloMsg(string Name, string Api, string Game = null, string Proof = null);
    private sealed record ChallengeMsg(string Nonce);
    private sealed record WelcomeMsg(int You, List<PeerInfo> Peers);
    private sealed record PeerInfo(int Id, string Name, bool Dedicated = false);
    private sealed record ByeMsg(int Id, string Reason);
    private sealed record DataMsg(int From, int To, string Type, string Json);
    private sealed record PingMsg(int From, long Ticks);
    internal sealed class Announce { public string Game { get; set; } public string Name { get; set; } public int Port { get; set; } public int Players { get; set; } public string Api { get; set; } public string Info { get; set; } }

    private INetTransport _transport;
    private readonly Dictionary<int, Peer> _peers = new();          // by player number
    private readonly Dictionary<int, int> _connOf = new();          // host: player number -> connection
    private readonly Dictionary<int, int> _peerOf = new();          // host: connection -> player number
    private int _hostConn = -1, _nextId = 2;
    private readonly Dictionary<string, Type> _types = new(StringComparer.Ordinal);
    private readonly Dictionary<Type, string> _names = new();
    private readonly Dictionary<string, List<Action<Peer, object>>> _handlers = new(StringComparer.Ordinal);
    private readonly List<(long Due, int Conn, byte[] Frame, bool Unreliable)> _delayed = new();
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private long _lastPing, _lastAnnounce;
    private UdpClient _announcer;

    /// <summary>A session of its own (give it to <see cref="GameNet.Add"/> to have it pumped).</summary>
    public NetSession()
    {
        Register<SyncState>("triforge.sync");
        Register<SyncGone>("triforge.sync.gone");
        On<SyncState>(RemoteUpdated);
        On<SyncGone>((p, g) => RemoteGone(p, g.Key));
    }

    // ---- state ----

    /// <summary>Hosting or joined, and welcomed.</summary>
    public bool IsConnected => Me != null;

    /// <summary>This side hosts the session.</summary>
    public bool IsHost { get; private set; }

    /// <summary>This side's player (null while not in a session).</summary>
    public Peer Me { get; private set; }

    /// <summary>Every player, this side's included, by number.</summary>
    public IReadOnlyList<Peer> Peers => _peers.Values.OrderBy(p => p.Id).ToList();

    /// <summary>The others.</summary>
    public IEnumerable<Peer> Others => Peers.Where(p => p != Me);

    /// <summary>The port hosted on.</summary>
    public int Port => _transport?.LocalPort ?? 0;

    /// <summary>A line about the game for the local network's browsers (a mode, a map...).</summary>
    public string Info { get; set; } = "";

    /// <summary>Most players a host takes (0: any).</summary>
    public int MaxPlayers { get; set; }

    /// <summary>
    /// The host takes only players whose game is the same as its own (version, game data, options, mods and their
    /// versions: what playing the same frames needs); the others are refused with what differs. Off by default (a chat,
    /// players seen in their own games need no such thing); see <see cref="Peer.Differences"/>.
    /// </summary>
    public bool RequireSameGame { get; set; }

    /// <summary>
    /// The host takes only players with its version of the game and exactly its mods at their versions (as a
    /// Minecraft server); the others are refused with each difference (a line each, after "not the same mods: ").
    /// </summary>
    public bool RequireSameMods { get; set; }

    /// <summary>
    /// The server's rules while hosting (its password, whitelist, bans: <see cref="ServerConfig"/>); null: anyone may
    /// join. A wrong password from an address counts toward its ban for a while.
    /// </summary>
    public ServerConfig Config { get; set; }

    /// <summary>What the server does and refuses, a line each (a dedicated server's console shows them).</summary>
    public GameEvent<string> Logged { get; } = new("Net.Logged");

    private readonly Dictionary<int, string> _nonces = new();   // host: connection -> its password's challenge
    private string _joinPassword;

    private void Log(string line)
    {
        Triforge.Modding.ModLog.Write("server", line);
        Logged.Raise(line);
    }

    /// <summary>Sends a player away (the host): they are told why.</summary>
    public void Kick(Peer peer, string reason = "kicked")
    {
        if (!IsHost || peer == null || peer == Me || !_connOf.TryGetValue(peer.Id, out int conn))
            return;
        Write(conn, Kind.Refused, new ByeMsg(0, reason));
        CloseSoon(conn);
        PlayerGone(peer.Id, reason);
        Log($"{peer.Name} sent away: {reason}");
    }

    /// <summary>Bytes sent and received since the session started.</summary>
    public long BytesSent { get; private set; }
    /// <summary>Bytes received so far.</summary>
    public long BytesReceived { get; private set; }

    /// <summary>For tests: every frame sent waits this long first (milliseconds: a far player's delay on one PC).</summary>
    public int SimulatedLatency { get; set; }

    // ---- events ----

    /// <summary>This side is in: hosting, or welcomed by the host.</summary>
    public GameEvent Connected { get; } = new("Net.Connected");

    /// <summary>This side is out, or could not join (left, refused, unreachable, the host gone): why.</summary>
    public GameEvent<string> Disconnected { get; } = new("Net.Disconnected");

    /// <summary>A player came in (on every side).</summary>
    public GameEvent<Peer> PeerJoined { get; } = new("Net.PeerJoined");

    /// <summary>A player went (on every side): who, why.</summary>
    public GameEvent<PeerLeftArgs> PeerLeft { get; } = new("Net.PeerLeft");

    // ---- starting and leaving ----

    /// <summary>Hosts a session: players join this side's address and port; it is announced on the local network.</summary>
    public void Host(string name, int port = DefaultPort, INetTransport transport = null, bool announce = true)
        => Host(name, port, transport, announce, dedicated: false);

    /// <summary>Hosts a session; <paramref name="dedicated"/>: a dedicated server (no player of its own, not counted).</summary>
    public void Host(string name, int port, INetTransport transport, bool announce, bool dedicated)
    {
        Leave();
        Pump();
        _transport = transport ?? new UdpTransport();
        _transport.Listen(port);
        IsHost = true;
        Me = new Peer(1, name) { IsDedicatedServer = dedicated };
        _peers[1] = Me;
        _nextId = 2;
        if (announce)
        {
            _announcer = new UdpClient { EnableBroadcast = true };
            _lastAnnounce = -1000;
        }
        Connected.Raise();
    }

    /// <summary>Joins a host by address (an IP or a name: the local network's, or the Internet's).</summary>
    public void Join(string address, int port = DefaultPort, string name = "Player", INetTransport transport = null)
        => Join(address, port, name, null, transport);

    /// <summary>Joins a host that asks a password (proved by a challenge: never sent).</summary>
    public void Join(string address, int port, string name, string password, INetTransport transport = null)
    {
        _joinPassword = password;
        Leave();
        Pump();
        _transport = transport ?? new UdpTransport();
        IsHost = false;
        _joinName = name;
        _joining = true;
        _transport.Connect(address, port);
    }

    /// <summary>Joins a game found on the local network.</summary>
    public void Join(LanGame game, string name = "Player", INetTransport transport = null) => Join(game.Address, game.Port, name, transport);

    private string _joinName;
    private bool _joining;   // asked to join, not welcomed yet: told why when it fails

    /// <summary>Leaves the session (a host's ends it for everyone).</summary>
    public void Leave(string reason = "left")
    {
        if (_transport == null)
            return;
        bool was = Me != null || _joining;
        _joining = false;
        foreach (var r in _remotes.Values.ToList())
            DropRemote(r);
        _transport.Dispose();
        _transport = null;
        try { _announcer?.Close(); } catch { }
        _announcer = null;
        _peers.Clear();
        _connOf.Clear();
        _peerOf.Clear();
        _hostConn = -1;
        _delayed.Clear();
        _shared.Clear();
        Me = null;
        IsHost = false;
        if (was)
            Disconnected.Raise(reason);
    }

    /// <summary>Leaves the session (the same as <see cref="Leave"/>).</summary>
    public void Dispose() => Leave();

    // ---- messages ----

    /// <summary>Names a message type on the network (both sides give the same name; by default its full type name).</summary>
    public void Register<T>(string name = null)
    {
        name ??= typeof(T).FullName;
        _types[name] = typeof(T);
        _names[typeof(T)] = name;
    }

    /// <summary>Calls <paramref name="handler"/> for each message of this type received (who sent it, the message).</summary>
    public void On<T>(Action<Peer, T> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (!_names.ContainsKey(typeof(T)))
            Register<T>();
        string name = _names[typeof(T)];
        if (!_handlers.TryGetValue(name, out var l))
            _handlers[name] = l = new();
        l.Add((p, o) => handler(p, (T)o));
    }

    /// <summary>Sends a message to every other player.</summary>
    public void Send<T>(T message) => SendTo(0, message);

    /// <summary>Sends a message to one player.</summary>
    public void Send<T>(Peer to, T message) => SendTo(to?.Id ?? throw new ArgumentNullException(nameof(to)), message);

    /// <summary>
    /// Sends a message to every other player that may be lost or come out of order: a state sent again and again
    /// (where something is), cheaper on a bad network. Over a transport without such a way, sent as <see cref="Send{T}(T)"/>.
    /// </summary>
    public void SendUnreliable<T>(T message) => SendTo(0, message, unreliable: true);

    private void SendTo<T>(int to, T message, bool unreliable = false)
    {
        if (Me == null)
            return;
        if (!_names.TryGetValue(typeof(T), out var name))
            Register<T>(name = typeof(T).FullName);
        var d = new DataMsg(Me.Id, to, name, JsonSerializer.Serialize(message));
        if (IsHost)
            Route(d, fromConn: -1, unreliable);
        else
            Write(_hostConn, Kind.Data, d, unreliable);
    }

    // ---- each frame ----

    // the connections refused, closed a moment after (their refusal sent first)
    private readonly List<(int Conn, long Due)> _closing = new();

    private void CloseSoon(int conn) => _closing.Add((conn, _clock.ElapsedMilliseconds + 500));

    /// <summary>
    /// Reads what arrived, sends what waits (the shared actors, the pings, the announces). <see cref="GameNet"/> does it
    /// for its sessions at the end of each frame; a session made by a mod and not given to <see cref="GameNet.Add"/> calls it itself.
    /// </summary>
    public void Pump()
    {
        if (_transport == null)
            return;
        long now = _clock.ElapsedMilliseconds;
        for (int i = 0; i < _closing.Count; i++)
            if (_closing[i].Due <= now)
            {
                _transport?.Close(_closing[i].Conn);
                _closing.RemoveAt(i--);
            }
        for (int i = 0; i < _delayed.Count; i++)
            if (_delayed[i].Due <= now)
            {
                RawSend(_delayed[i].Conn, _delayed[i].Frame, _delayed[i].Unreliable);
                _delayed.RemoveAt(i--);
            }
        while (_transport != null && _transport.Poll(out var e))
            Handle(e);
        if (_transport == null || Me == null)
            return;
        if (now - _lastPing >= 1000)
        {
            _lastPing = now;
            foreach (var p in Others.ToList())
                SendControl(p.Id, Kind.Ping, new PingMsg(Me.Id, now));
        }
        if (_announcer != null && now - _lastAnnounce >= 1000)
        {
            _lastAnnounce = now;
            try
            {
                var a = JsonSerializer.SerializeToUtf8Bytes(new Announce
                { Game = "Triforge", Name = Me.Name, Port = Port, Players = _peers.Values.Count(x => !x.IsDedicatedServer), Api = ModApi.Version.ToString(), Info = Info });
                _announcer.Send(a, a.Length, new IPEndPoint(IPAddress.Broadcast, DiscoveryPort));
            }
            catch { }
        }
        ShareStates(now);
        AgeRemotes(now);
    }

    private void Handle(TransportEvent e)
    {
        switch (e.Kind)
        {
            case TransportEventKind.Connected:
                if (!IsHost)
                {
                    _hostConn = e.Connection;
                    Write(_hostConn, Kind.Hello, new HelloMsg(_joinName, ModApi.Version.ToString(), SessionFingerprint.Current().ToJson()));
                }
                break;
            case TransportEventKind.Disconnected:
                if (IsHost)
                {
                    if (_peerOf.TryGetValue(e.Connection, out int id))
                        PlayerGone(id, e.Reason);
                }
                else
                    Leave(Me == null ? $"could not join: {e.Reason}" : $"the host is gone: {e.Reason}");
                break;
            case TransportEventKind.Data:
                BytesReceived += e.Data.Length + 4;
                try { Received(e.Connection, (Kind)e.Data[0], e.Data.AsSpan(1)); }
                catch (Exception ex) { ModLog.Error(null, "api: a network message", ex); }
                break;
        }
    }

    private void Received(int conn, Kind kind, ReadOnlySpan<byte> json)
    {
        switch (kind)
        {
            case Kind.Challenge when !IsHost:
            {
                // the host asks the password: its proof for this challenge (empty when this side has none)
                var c = JsonSerializer.Deserialize<ChallengeMsg>(json);
                if (_joinPassword == null)
                {
                    Leave("refused: password needed");   // (no try spent: the player is asked it, then joins again)
                    return;
                }
                Write(_hostConn, Kind.Hello, new HelloMsg(_joinName, ModApi.Version.ToString(), SessionFingerprint.Current().ToJson(),
                    ServerConfig.Proof(_joinPassword ?? "", c.Nonce)));
                break;
            }
            case Kind.StatusAsk when IsHost:
            {
                // a server list asks how the server is (no password needed, as Minecraft's)
                Write(conn, Kind.Status, new ServerStatus
                {
                    Motd = Config?.Motd ?? Info, Players = _peers.Values.Count(p => !p.IsDedicatedServer), MaxPlayers = MaxPlayers,
                    Names = _peers.Values.Where(p => !p.IsDedicatedServer).Select(p => p.Name).ToList(), Api = ModApi.Version.ToString(),
                    Game = SessionFingerprint.Current().ToJson(), Password = !string.IsNullOrEmpty(Config?.Password),
                });
                CloseSoon(conn);
                break;
            }
            case Kind.Hello when IsHost:
            {
                var h = JsonSerializer.Deserialize<HelloMsg>(json);
                string address = _transport.AddressOf(conn);
                // the server's rules: bans, whitelist, then its password (a challenge, the proof checked)
                if (Config?.Refuses(h.Name ?? "", address) is { } refused)
                {
                    Write(conn, Kind.Refused, new ByeMsg(0, refused));
                    CloseSoon(conn);
                    Log($"{h.Name} ({address}) refused: {refused}");
                    return;
                }
                if (!string.IsNullOrEmpty(Config?.Password))
                {
                    if (h.Proof == null || !_nonces.TryGetValue(conn, out string nonce))
                    {
                        string fresh = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(18));
                        _nonces[conn] = fresh;
                        Write(conn, Kind.Challenge, new ChallengeMsg(fresh));
                        return;
                    }
                    _nonces.Remove(conn);
                    var expected = Convert.FromBase64String(ServerConfig.Proof(Config.Password, nonce));
                    byte[] given;
                    try { given = Convert.FromBase64String(h.Proof); }
                    catch (FormatException) { given = Array.Empty<byte>(); }
                    if (!System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(expected, given))
                    {
                        int left = Config.Missed(address);
                        string why = left > 0 ? $"wrong password ({left} more tries)" : $"wrong password: banned for {Config.PasswordBanMinutes} minutes";
                        Write(conn, Kind.Refused, new ByeMsg(0, why));
                        CloseSoon(conn);
                        Log($"{h.Name} ({address}) refused: {why}");
                        return;
                    }
                    Config.Passed(address);
                }
                if (Version.TryParse(h.Api, out var v) && v.Major != ModApi.Version.Major)
                {
                    Write(conn, Kind.Refused, new ByeMsg(0, $"the host runs modding API {ModApi.Version}, this side {h.Api}"));
                    CloseSoon(conn);   // (the refusal first: closed at once, it would be lost)
                    return;
                }
                var theirs = h.Game == null ? null : SessionFingerprint.FromJson(h.Game);
                var differences = theirs == null ? new List<string> { "The other side's game is too old to tell." }
                                                 : theirs.Differences(SessionFingerprint.Current(), "the host");
                var modDifferences = theirs == null ? new List<string> { "Another version of the game" }
                                                    : theirs.ModDifferences(SessionFingerprint.Current());
                if (RequireSameMods && modDifferences.Count != 0)
                {
                    Write(conn, Kind.Refused, new ByeMsg(0, "not the same mods: " + string.Join("\n", modDifferences)));
                    CloseSoon(conn);   // (the refusal first: closed at once, it would be lost)
                    return;
                }
                if (RequireSameGame && differences.Count != 0)
                {
                    Write(conn, Kind.Refused, new ByeMsg(0, "not the same game as the host's: " + string.Join(" ", differences)));
                    CloseSoon(conn);   // (the refusal first: closed at once, it would be lost)
                    return;
                }
                if (MaxPlayers > 0 && _peers.Values.Count(x => !x.IsDedicatedServer) >= MaxPlayers)
                {
                    Write(conn, Kind.Refused, new ByeMsg(0, "the game is full"));
                    CloseSoon(conn);   // (the refusal first: closed at once, it would be lost)
                    return;
                }
                int id = _nextId++;
                var p = new Peer(id, string.IsNullOrWhiteSpace(h.Name) ? $"Player {id}" : h.Name) { Differences = differences };
                _peers[id] = p;
                _connOf[id] = conn;
                _peerOf[conn] = id;
                Write(conn, Kind.Welcome, new WelcomeMsg(id, _peers.Values.Select(x => new PeerInfo(x.Id, x.Name, x.IsDedicatedServer)).ToList()));
                foreach (var (other, c) in _connOf)
                    if (other != id)
                        Write(c, Kind.Joined, new PeerInfo(id, p.Name));
                Log($"{p.Name} joined ({address ?? "?"})");
                PeerJoined.Raise(p);
                break;
            }
            case Kind.Welcome when !IsHost:
            {
                var w = JsonSerializer.Deserialize<WelcomeMsg>(json);
                _peers.Clear();
                foreach (var x in w.Peers)
                    _peers[x.Id] = new Peer(x.Id, x.Name) { IsDedicatedServer = x.Dedicated };
                Me = _peers[w.You];
                _joining = false;
                Connected.Raise();
                foreach (var p in Others.ToList())
                    PeerJoined.Raise(p);
                break;
            }
            case Kind.Refused when !IsHost:
                Leave($"refused: {JsonSerializer.Deserialize<ByeMsg>(json).Reason}");
                break;
            case Kind.Joined when !IsHost:
            {
                var j = JsonSerializer.Deserialize<PeerInfo>(json);
                var p = _peers[j.Id] = new Peer(j.Id, j.Name);
                PeerJoined.Raise(p);
                break;
            }
            case Kind.Left when !IsHost:
            {
                var l = JsonSerializer.Deserialize<ByeMsg>(json);
                PlayerGone(l.Id, l.Reason);
                break;
            }
            case Kind.Data:
            {
                var d = JsonSerializer.Deserialize<DataMsg>(json);
                if (IsHost)
                {
                    if (!_peerOf.TryGetValue(conn, out int from) || d.From != from)
                        return;   // a player speaks for itself only
                    Route(d, conn);
                }
                else
                    Deliver(d);
                break;
            }
            case Kind.Ping:
            {
                var pg = JsonSerializer.Deserialize<PingMsg>(json);
                SendControl(pg.From, Kind.Pong, new PingMsg(Me.Id, pg.Ticks), via: conn);
                break;
            }
            case Kind.Pong:
            {
                var pg = JsonSerializer.Deserialize<PingMsg>(json);
                if (_peers.TryGetValue(pg.From, out var p))
                    p.Ping = (int)(_clock.ElapsedMilliseconds - pg.Ticks);
                break;
            }
        }
    }

    // The host passes a message on to whom it is for, and reads it when it is for it too.
    private void Route(DataMsg d, int fromConn, bool unreliable = false)
    {
        foreach (var (id, conn) in _connOf)
            if (conn != fromConn && (d.To == 0 || d.To == id))
                Write(conn, Kind.Data, d, unreliable);
        if (d.From != Me.Id && (d.To == 0 || d.To == Me.Id))
            Deliver(d);
    }

    private void Deliver(DataMsg d)
    {
        if (!_types.TryGetValue(d.Type, out var type) || !_handlers.TryGetValue(d.Type, out var list))
            return;   // a message this side does not know: not read
        if (!_peers.TryGetValue(d.From, out var from))
            return;
        object o;
        try { o = JsonSerializer.Deserialize(d.Json, type); }
        catch (Exception ex)
        {
            ModLog.Error(null, $"api: a network message \"{d.Type}\" from {from}", ex);
            return;
        }
        foreach (var h in list.ToArray())
        {
            try { h(from, o); }
            catch (Exception ex) { ModLog.Error(null, $"api: a handler of \"{d.Type}\"", ex); }
        }
    }

    private void PlayerGone(int id, string reason)
    {
        if (!_peers.Remove(id, out var p))
            return;
        if (IsHost && _connOf.Remove(id, out int conn))
        {
            _peerOf.Remove(conn);
            foreach (var c in _connOf.Values)
                Write(c, Kind.Left, new ByeMsg(id, reason));
        }
        foreach (var r in _remotes.Values.Where(r => r.Peer == p).ToList())
            DropRemote(r);
        PeerLeft.Raise(new PeerLeftArgs(p, reason));
    }

    // A control message to a player: straight to it (the host), through the host (a player), or back on the connection it came on.
    private void SendControl<T>(int to, Kind kind, T msg, int via = -1)
    {
        if (via >= 0)
            Write(via, kind, msg);
        else if (IsHost)
        {
            if (_connOf.TryGetValue(to, out int c))
                Write(c, kind, msg);
        }
        else if (to == 1)
            Write(_hostConn, kind, msg);
    }

    private void Write<T>(int conn, Kind kind, T msg, bool unreliable = false)
    {
        if (_transport == null || conn < 0)
            return;
        var json = JsonSerializer.SerializeToUtf8Bytes(msg);
        var frame = new byte[json.Length + 1];
        frame[0] = (byte)kind;
        json.CopyTo(frame, 1);
        if (SimulatedLatency > 0)
            _delayed.Add((_clock.ElapsedMilliseconds + SimulatedLatency, conn, frame, unreliable));
        else
            RawSend(conn, frame, unreliable);
    }

    private void RawSend(int conn, byte[] frame, bool unreliable = false)
    {
        if (_transport == null)
            return;
        BytesSent += frame.Length + 4;
        if (unreliable)
            _transport.SendUnreliable(conn, frame);
        else
            _transport.Send(conn, frame);
    }

    // ---- shared actors ----

    /// <summary>An actor's state as sent: where it is, which way, its picture's frame, the look the others draw it with.</summary>
    public sealed class SyncState
    {
        /// <summary>A state to send: its place, facing, frame (Key, the place and Look are filled by the session).</summary>
        public SyncState() { }

        /// <summary>The shared actor's key (set by the session).</summary>
        public string Key { get; set; }
        /// <summary>The kind of place it is in (set by the session: Link's place), null: none.</summary>
        public PlaceKind? PlaceKind { get; set; }
        /// <summary>The number of the place it is in (set by the session: Link's place).</summary>
        public int PlaceId { get; set; }
        /// <summary>Its place along x, world pixels.</summary>
        public int X { get; set; }
        /// <summary>Its place along y, world pixels.</summary>
        public int Y { get; set; }
        /// <summary>Its height over the ground, pixels.</summary>
        public int Z { get; set; }
        /// <summary>The way it faces.</summary>
        public Facing Facing { get; set; }
        /// <summary>Its picture's frame (as the look draws it).</summary>
        public int Frame { get; set; }
        /// <summary>The look the others draw it with (null: the one given to Share).</summary>
        public string Look { get; set; }
        /// <summary>The mod's own values sent with the state (null: none).</summary>
        public Dictionary<string, string> Extra { get; set; }
    }

    internal sealed class SyncGone { public string Key { get; set; } }

    private sealed class Shared
    {
        public string Key, Look;
        public Func<SyncState> State;
        public int Every;
        public long Last;
    }

    private readonly Dictionary<string, Shared> _shared = new(StringComparer.Ordinal);
    private readonly Dictionary<(int, string), RemoteActor> _remotes = new();

    /// <summary>
    /// Sends an actor's state to the others <paramref name="perSecond"/> times a second while the session lasts:
    /// they get a <see cref="RemoteActor"/> for it, drawn with the look registered there under
    /// <paramref name="look"/> (<see cref="GameNet.Looks"/>; null: drawn by the mod itself).
    /// </summary>
    public void Share(Actor actor, string key, string look = null, int perSecond = 20)
    {
        ArgumentNullException.ThrowIfNull(actor);
        Share(key, () => actor.Exists ? new SyncState
        {
            X = actor.X, Y = actor.Y, Z = actor.Z, Facing = actor.Facing,
            Frame = actor is Sprite s ? s.Frame : PlayerCharacter.Instance.AnimationStep,
        } : null, look, perSecond);
    }

    /// <summary>Sends a state made by the mod (any actor, or none): null pauses it.</summary>
    public void Share(string key, Func<SyncState> state, string look = null, int perSecond = 20)
    {
        ArgumentNullException.ThrowIfNull(key);
        _shared[key] = new Shared { Key = key, Look = look, State = state ?? throw new ArgumentNullException(nameof(state)), Every = 1000 / Math.Clamp(perSecond, 1, 60) };
    }

    /// <summary>Stops sharing (the others' remote actor goes).</summary>
    public void Unshare(string key)
    {
        if (_shared.Remove(key))
            Send(new SyncGone { Key = key });
    }

    /// <summary>The others' shared actors.</summary>
    public IEnumerable<RemoteActor> Remotes => _remotes.Values;

    /// <summary>A remote actor came (on its first state).</summary>
    public GameEvent<RemoteActor> RemoteAdded { get; } = new("Net.RemoteAdded");

    /// <summary>A remote actor went (its player left, it was unshared, or no state for 3 s).</summary>
    public GameEvent<RemoteActor> RemoteRemoved { get; } = new("Net.RemoteRemoved");

    private void ShareStates(long now)
    {
        if (_shared.Count == 0 || !_peers.Values.Any(p => p != Me))
            return;
        var here = Game.World.Here;
        foreach (var s in _shared.Values)
        {
            if (now - s.Last < s.Every)
                continue;
            s.Last = now;
            SyncState st;
            try { st = s.State(); }
            catch (Exception ex)
            {
                ModLog.Error(null, $"api: shared actor \"{s.Key}\"", ex);
                continue;
            }
            if (st == null)
                continue;
            st.Key = s.Key;
            st.Look ??= s.Look;
            if (here != null)
            {
                st.PlaceKind = here.Kind;
                st.PlaceId = here.Id;
            }
            else
                st.PlaceKind = null;
            Send(st);
        }
    }

    private void RemoteUpdated(Peer from, SyncState s)
    {
        var key = (from.Id, s.Key);
        bool added = !_remotes.TryGetValue(key, out var r);
        if (added)
            _remotes[key] = r = new RemoteActor(this, from, s.Key);
        r.Update(s, _clock.ElapsedMilliseconds);
        if (added)
        {
            RemoteActors.Track(r);
            RemoteAdded.Raise(r);
        }
    }

    private void RemoteGone(Peer from, string key)
    {
        if (_remotes.TryGetValue((from.Id, key), out var r))
            DropRemote(r);
    }

    private void AgeRemotes(long now)
    {
        foreach (var r in _remotes.Values.ToList())
            if (now - r.LastUpdate > 3000)
                DropRemote(r);
    }

    private void DropRemote(RemoteActor r)
    {
        if (!_remotes.Remove((r.Peer.Id, r.Key)))
            return;
        r.Gone = true;
        RemoteActors.Untrack(r);
        RemoteRemoved.Raise(r);
    }

    internal long Now => _clock.ElapsedMilliseconds;
}
