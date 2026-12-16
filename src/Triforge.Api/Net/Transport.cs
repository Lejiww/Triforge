using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace Triforge.Api;

/// <summary>What happened on a transport: a connection opened or closed, a frame of bytes arrived.</summary>
public enum TransportEventKind { Connected, Disconnected, Data }

/// <summary>An event of a transport, read on the game's thread (<see cref="INetTransport.Poll"/>).</summary>
/// <param name="Kind">Connected, disconnected or data.</param>
/// <param name="Connection">The connection.</param>
/// <param name="Data">The data (a frame).</param>
/// <param name="Reason">Why it disconnected.</param>
public readonly record struct TransportEvent(TransportEventKind Kind, int Connection, byte[] Data = null, string Reason = null);

/// <summary>
/// How a session's bytes travel: frames of bytes, whole and in order, over connections the transport numbers. The
/// session (<see cref="NetSession"/>) speaks over any: <see cref="UdpTransport"/> (the default) and
/// <see cref="TcpTransport"/> are given (the local network, the Internet by address); a mod may bring another (a relay server, a platform's network, an MMO's) by writing one.
/// A transport works on its own threads; <see cref="Poll"/> gives its events on the game's.
/// </summary>
public interface INetTransport : IDisposable
{
    /// <summary>Waits for connections on a port (0: any free one).</summary>
    void Listen(int port);

    /// <summary>Opens a connection to a host (the Connected event follows, or Disconnected with why).</summary>
    void Connect(string address, int port);

    /// <summary>The port listened on (after <see cref="Listen"/>).</summary>
    int LocalPort { get; }

    /// <summary>Sends a frame on a connection (whole, in order with the others).</summary>
    void Send(int connection, byte[] frame);

    /// <summary>Closes a connection.</summary>
    void Close(int connection);

    /// <summary>The next event, if any (called each frame on the game's thread until it gives false).</summary>
    bool Poll(out TransportEvent e);

    /// <summary>
    /// Sends a frame that may be lost or come out of order (a state sent again and again: where an actor is). A
    /// transport without such a way sends it as <see cref="Send"/> does.
    /// </summary>
    void SendUnreliable(int connection, byte[] frame) => Send(connection, frame);

    /// <summary>The round trip to the other side of a connection in milliseconds, as the transport measures it; -1: not measured.</summary>
    int RoundTrip(int connection) => -1;

    /// <summary>The share of packets lost on a connection (0-100), as the transport measures it; -1: not measured.</summary>
    float PacketLoss(int connection) => -1;

    /// <summary>The address of the other side of a connection (its IP), null when not known.</summary>
    string AddressOf(int connection) => null;
}

/// <summary>
/// A transport over TCP: a host listens on a port, players connect to its address (on the local network, or over the
/// Internet when the host's router lets that port in). Each frame is its length then its bytes; 1 MB at most. The
/// first time a game listens on every address, Windows may ask whether its firewall lets it; one listening on
/// 127.0.0.1 only (<c>new TcpTransport(IPAddress.Loopback)</c>: players on this PC, tests) is never asked about.
/// </summary>
public sealed class TcpTransport : INetTransport
{
    private readonly IPAddress _listenOn;

    /// <summary>A transport listening on <paramref name="listenOn"/> (null: every address).</summary>
    public TcpTransport(IPAddress listenOn = null) => _listenOn = listenOn ?? IPAddress.Any;

    private const int MaxFrame = 1 << 20;

    private sealed class Link
    {
        public TcpClient Client;
        public NetworkStream Stream;
        public readonly object WriteLock = new();
    }

    private readonly ConcurrentQueue<TransportEvent> _events = new();
    private readonly ConcurrentDictionary<int, Link> _links = new();
    private TcpListener _listener;
    private int _next;
    private volatile bool _closed;

    /// <inheritdoc/>
    public int LocalPort { get; private set; }

    /// <inheritdoc/>
    public string AddressOf(int connection) =>
        _links.TryGetValue(connection, out var l) && l.Client.Client.RemoteEndPoint is IPEndPoint ep ? ep.Address.ToString() : null;

    /// <inheritdoc/>
    public void Listen(int port)
    {
        _listener = new TcpListener(_listenOn, port);
        _listener.Start();
        LocalPort = ((IPEndPoint)_listener.LocalEndpoint).Port;
        new Thread(AcceptLoop) { IsBackground = true, Name = "Triforge net accept" }.Start();
    }

    /// <summary>Connects on a thread of its own; the Connected event follows, or Disconnected with the error's words.</summary>
    /// <param name="address">The host's name or IP address.</param>
    /// <param name="port">The port the host listens on.</param>
    public void Connect(string address, int port)
    {
        int id = Interlocked.Increment(ref _next);
        new Thread(() =>
        {
            try
            {
                var c = new TcpClient { NoDelay = true };
                c.Connect(address, port);
                Open(id, c);
            }
            catch (Exception ex) { _events.Enqueue(new TransportEvent(TransportEventKind.Disconnected, id, Reason: ex.Message)); }
        }) { IsBackground = true, Name = "Triforge net connect" }.Start();
    }

    /// <summary>Sends a frame whole and in order (its length, then its bytes). An unknown connection: nothing; an error closes the connection (the Disconnected event follows).</summary>
    public void Send(int connection, byte[] frame)
    {
        if (!_links.TryGetValue(connection, out var l))
            return;
        try
        {
            lock (l.WriteLock)
            {
                l.Stream.Write(BitConverter.GetBytes(frame.Length));
                l.Stream.Write(frame);
            }
        }
        catch (Exception ex) { Drop(connection, ex.Message); }
    }

    /// <summary>Closes a connection; its Disconnected event follows with the reason "closed".</summary>
    public void Close(int connection) => Drop(connection, "closed");

    /// <inheritdoc/>
    public bool Poll(out TransportEvent e) => _events.TryDequeue(out e);

    /// <summary>Stops listening and closes every connection.</summary>
    public void Dispose()
    {
        _closed = true;
        try { _listener?.Stop(); } catch { }
        foreach (var id in _links.Keys)
            Drop(id, "closed");
    }

    private void AcceptLoop()
    {
        while (!_closed)
        {
            try
            {
                var c = _listener.AcceptTcpClient();
                c.NoDelay = true;
                Open(Interlocked.Increment(ref _next), c);
            }
            catch { if (_closed) return; }
        }
    }

    private void Open(int id, TcpClient c)
    {
        var l = new Link { Client = c, Stream = c.GetStream() };
        _links[id] = l;
        _events.Enqueue(new TransportEvent(TransportEventKind.Connected, id));
        new Thread(() => ReadLoop(id, l)) { IsBackground = true, Name = "Triforge net read" }.Start();
    }

    private void ReadLoop(int id, Link l)
    {
        var len = new byte[4];
        try
        {
            while (!_closed)
            {
                ReadExactly(l.Stream, len);
                int n = BitConverter.ToInt32(len);
                if (n < 0 || n > MaxFrame)
                    throw new InvalidDataException($"a frame of {n} bytes");
                var data = new byte[n];
                ReadExactly(l.Stream, data);
                _events.Enqueue(new TransportEvent(TransportEventKind.Data, id, data));
            }
        }
        catch (Exception ex) { Drop(id, ex is EndOfStreamException ? "the other side closed" : ex.Message); }
    }

    private static void ReadExactly(Stream s, byte[] b)
    {
        int at = 0;
        while (at < b.Length)
        {
            int r = s.Read(b, at, b.Length - at);
            if (r <= 0)
                throw new EndOfStreamException();
            at += r;
        }
    }

    private void Drop(int id, string reason)
    {
        if (!_links.TryRemove(id, out var l))
            return;
        try { l.Client.Close(); } catch { }
        _events.Enqueue(new TransportEvent(TransportEventKind.Disconnected, id, Reason: reason));
    }
}

/// <summary>A game found on the local network: its host's name, address, port, players, the API it runs.</summary>
/// <param name="Name">The game's name.</param>
/// <param name="Address">Its host's address.</param>
/// <param name="Port">Its port.</param>
/// <param name="Players">How many players are in.</param>
/// <param name="Api">The host's ModApi version.</param>
/// <param name="Info">What the host tells of it.</param>
public readonly record struct LanGame(string Name, string Address, int Port, int Players, string Api, string Info);

/// <summary>
/// The games hosted on the local network, found as their hosts announce themselves (a UDP broadcast each second on
/// <see cref="NetSession.DiscoveryPort"/>): <see cref="Start"/>, read <see cref="Games"/> (the ones heard in the last
/// 3 seconds), <see cref="Stop"/>.
/// </summary>
public sealed class LanBrowser : IDisposable
{
    /// <summary>A browser of the local network's games (Start it).</summary>
    public LanBrowser() { }

    private readonly Dictionary<string, (LanGame Game, DateTime Seen)> _games = new();
    private UdpClient _udp;
    private volatile bool _stop;

    /// <summary>Starts listening for the games announced on the local network.</summary>
    public void Start(int port = NetSession.DiscoveryPort)
    {
        if (_udp != null)
            return;
        _stop = false;
        _udp = new UdpClient { EnableBroadcast = true };
        _udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        _udp.Client.Bind(new IPEndPoint(IPAddress.Any, port));
        new Thread(Listen) { IsBackground = true, Name = "Triforge lan browser" }.Start();
    }

    /// <summary>The games heard in the last 3 seconds.</summary>
    public IReadOnlyList<LanGame> Games
    {
        get
        {
            lock (_games)
            {
                var now = DateTime.UtcNow;
                var l = new List<LanGame>();
                foreach (var (_, (g, seen)) in _games)
                    if ((now - seen).TotalSeconds < 3)
                        l.Add(g);
                return l;
            }
        }
    }

    /// <summary>Stops listening.</summary>
    public void Stop()
    {
        _stop = true;
        try { _udp?.Close(); } catch { }
        _udp = null;
    }

    /// <summary>The same as <see cref="Stop"/>.</summary>
    public void Dispose() => Stop();

    private void Listen()
    {
        var udp = _udp;
        while (!_stop)
        {
            try
            {
                var from = new IPEndPoint(IPAddress.Any, 0);
                var data = udp.Receive(ref from);
                var a = System.Text.Json.JsonSerializer.Deserialize<NetSession.Announce>(data);
                if (a?.Game != "Triforge")
                    continue;
                var g = new LanGame(a.Name, from.Address.ToString(), a.Port, a.Players, a.Api, a.Info);
                lock (_games)
                    _games[$"{g.Address}:{g.Port}"] = (g, DateTime.UtcNow);
            }
            catch { if (_stop) return; }
        }
    }
}
