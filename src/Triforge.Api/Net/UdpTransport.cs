using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using LiteNetLib;

namespace Triforge.Api;

/// <summary>
/// A transport over UDP (LiteNetLib): frames sent whole and in order (<see cref="INetTransport.Send"/>), or that may be
/// lost (<see cref="SendUnreliable"/>: states sent again and again), with the round trip and the packets lost measured.
/// A host listens on a port, players connect to its address (the local network, or the Internet when the host's
/// router lets that port in). Lag and loss can be simulated for tests (<see cref="SimulateLag"/>).
/// </summary>
public sealed class UdpTransport : INetTransport
{
    // the network library's own messages go to the mods' log (not the console: a dedicated server's is its players')
    static UdpTransport() => NetDebug.Logger = new LogToMods();

    private sealed class LogToMods : INetLogger
    {
        public void WriteNet(NetLogLevel level, string str, params object[] args)
        {
            string line;
            try { line = args is { Length: > 0 } ? string.Format(str, args) : str; }
            catch (FormatException) { line = str; }
            Modding.ModLog.Write("network", line?.Split('\n')[0] ?? "");
        }
    }

    private const string kKey = "Triforge";
    private readonly IPAddress _listenOn;
    private readonly EventBasedNetListener _listener = new();
    private readonly NetManager _net;
    private readonly ConcurrentQueue<TransportEvent> _events = new();
    private readonly ConcurrentDictionary<int, NetPeer> _peers = new();   // by connection
    private readonly ConcurrentDictionary<NetPeer, int> _conns = new();
    private int _next;

    /// <inheritdoc/>
    public string AddressOf(int connection) => _peers.TryGetValue(connection, out var p) ? p.Address.ToString() : null;

    /// <summary>A transport listening on <paramref name="listenOn"/> (null: every address; 127.0.0.1: this PC only, never asked about by the firewall).</summary>
    public UdpTransport(IPAddress listenOn = null)
    {
        _listenOn = listenOn ?? IPAddress.Any;
        _net = new NetManager(_listener)
        {
            UnsyncedEvents = true,   // the library's thread puts the events in the queue, the game's thread reads them
            AutoRecycle = true,
            EnableStatistics = true,
            DisconnectTimeout = 10000,
        };
        _listener.ConnectionRequestEvent += r => r.AcceptIfKey(kKey);
        _listener.PeerConnectedEvent += p =>
        {
            int id = _conns.GetOrAdd(p, _ => System.Threading.Interlocked.Increment(ref _next));
            _peers[id] = p;
            _events.Enqueue(new TransportEvent(TransportEventKind.Connected, id));
        };
        _listener.PeerDisconnectedEvent += (p, info) =>
        {
            if (!_conns.TryRemove(p, out int id))
                return;
            _peers.TryRemove(id, out _);
            _events.Enqueue(new TransportEvent(TransportEventKind.Disconnected, id, Reason: Reason(info)));
        };
        _listener.NetworkReceiveEvent += (p, reader, channel, method) =>
        {
            if (_conns.TryGetValue(p, out int id))
                _events.Enqueue(new TransportEvent(TransportEventKind.Data, id, reader.GetRemainingBytes()));
        };
    }

    /// <summary>
    /// Simulated lag (milliseconds, from min to max) and loss (percent) on what this side receives, for tests: 0
    /// turns them off.
    /// </summary>
    public void SimulateLag(int minMs, int maxMs, int lossPercent = 0)
    {
        _net.SimulateLatency = maxMs > 0;
        _net.SimulationMinLatency = minMs;
        _net.SimulationMaxLatency = Math.Max(minMs, maxMs);
        _net.SimulatePacketLoss = lossPercent > 0;
        _net.SimulationPacketLossChance = lossPercent;
    }

    // 127.0.0.1 given: this PC only on IPv6 too
    private IPAddress V6 => IPAddress.IsLoopback(_listenOn) ? IPAddress.IPv6Loopback : IPAddress.IPv6Any;

    /// <inheritdoc/>
    public int LocalPort { get; private set; }

    /// <summary>
    /// Starts listening on a port (0: any free one).
    /// <exception cref="SocketException">The port is taken.</exception>
    /// </summary>
    public void Listen(int port)
    {
        if (!_net.Start(_listenOn, V6, port))
            throw new SocketException((int)SocketError.AddressAlreadyInUse);
        LocalPort = _net.LocalPort;
    }

    /// <summary>Opens a connection to a host; the Connected event follows, or Disconnected with why (an address that cannot be reached, a host that does not answer).</summary>
    public void Connect(string address, int port)
    {
        if (!_net.IsRunning)
            _net.Start(_listenOn, V6, 0);
        try
        {
            var peer = _net.Connect(address, port, kKey);
            if (peer == null)
                _events.Enqueue(new TransportEvent(TransportEventKind.Disconnected, System.Threading.Interlocked.Increment(ref _next), Reason: "cannot reach " + address));
            else   // numbered now: a connection that fails is told too
                _conns.GetOrAdd(peer, _ => System.Threading.Interlocked.Increment(ref _next));
        }
        catch (Exception ex) when (ex is SocketException or ArgumentException)
        {
            _events.Enqueue(new TransportEvent(TransportEventKind.Disconnected, System.Threading.Interlocked.Increment(ref _next), Reason: ex.Message));
        }
    }

    /// <summary>Sends a frame whole and in order. An unknown connection: nothing.</summary>
    public void Send(int connection, byte[] frame)
    {
        if (_peers.TryGetValue(connection, out var p))
            p.Send(frame, DeliveryMethod.ReliableOrdered);
    }

    /// <summary>Sends a frame that may be lost or come out of order. One too big for a single packet goes whole and in order instead.</summary>
    public void SendUnreliable(int connection, byte[] frame)
    {
        if (!_peers.TryGetValue(connection, out var p))
            return;
        // too big for one packet: sent whole and in order instead
        p.Send(frame, frame.Length <= p.GetMaxSinglePacketSize(DeliveryMethod.Unreliable) ? DeliveryMethod.Unreliable : DeliveryMethod.ReliableOrdered);
    }

    /// <inheritdoc/>
    public int RoundTrip(int connection) => _peers.TryGetValue(connection, out var p) ? p.RoundTripTime : -1;

    /// <inheritdoc/>
    public float PacketLoss(int connection) => _peers.TryGetValue(connection, out var p) ? p.Statistics.PacketLossPercent : -1;

    /// <summary>Closes a connection; its Disconnected event follows.</summary>
    public void Close(int connection)
    {
        if (_peers.TryGetValue(connection, out var p))
            _net.DisconnectPeer(p);   // the Disconnected event follows
    }

    /// <inheritdoc/>
    public bool Poll(out TransportEvent e) => _events.TryDequeue(out e);

    /// <summary>Closes every connection (a Disconnected event each, reason "closed") and stops the transport.</summary>
    public void Dispose()
    {
        foreach (var (id, p) in _peers)
            if (_conns.TryRemove(p, out _))
                _events.Enqueue(new TransportEvent(TransportEventKind.Disconnected, id, Reason: "closed"));
        _peers.Clear();
        _net.Stop();
    }

    private static string Reason(DisconnectInfo info) => info.Reason switch
    {
        DisconnectReason.RemoteConnectionClose or DisconnectReason.DisconnectPeerCalled => "the other side closed",
        DisconnectReason.Timeout => "no answer (timed out)",
        DisconnectReason.ConnectionFailed => "cannot connect",
        DisconnectReason.ConnectionRejected => "refused",
        DisconnectReason.HostUnreachable or DisconnectReason.NetworkUnreachable => "unreachable",
        _ => info.Reason.ToString(),
    };
}
