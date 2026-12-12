using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Triforge.Api;

/// <summary>How a server is, as a server list shows it (Minecraft's: its message, its players, its ping).</summary>
public sealed class ServerStatus
{
    public string Motd { get; set; } = "";
    public int Players { get; set; }
    public int MaxPlayers { get; set; }
    public List<string> Names { get; set; } = new();
    public string Api { get; set; } = "";
    /// <summary>The server's game (version, game data, mods), to tell what differs from this one before joining.</summary>
    public string Game { get; set; } = "";
    /// <summary>It asks a password.</summary>
    public bool Password { get; set; }
    /// <summary>The round trip measured, milliseconds.</summary>
    public int Ping { get; set; }

    /// <summary>What keeps this game from joining it (another version of the game, mods differing), a line each.</summary>
    public IReadOnlyList<string> Differences =>
        Game.Length == 0 ? new[] { "Another version of the game" }
            : Triforge.Engine.Play.SessionFingerprint.Current().ModDifferences(Triforge.Engine.Play.SessionFingerprint.FromJson(Game));
}

/// <summary>
/// Asks a server how it is, without joining (no password: as Minecraft's server list): connects, asks, measures the
/// round trip, closes. Call <see cref="Pump"/> each frame until <see cref="Done"/>.
/// <code>
/// var q = new ServerQuery("192.168.1.20");
/// ... each frame: q.Pump(); if (q.Done) show(q.Status ?? "offline") ...
/// </code>
/// </summary>
public sealed class ServerQuery : IDisposable
{
    private const byte kStatusAsk = 10, kStatus = 11;   // NetSession's own kinds of frames
    private readonly INetTransport _transport;
    private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
    private readonly int _timeoutMs;

    /// <summary>Asks the server at that address and port (it answers within <paramref name="timeoutMs"/> or is offline).</summary>
    public ServerQuery(string address, int port = NetSession.DefaultPort, int timeoutMs = 4000, INetTransport transport = null)
    {
        _timeoutMs = timeoutMs;
        _transport = transport ?? new UdpTransport();
        try { _transport.Connect(address, port); }
        catch (Exception ex) when (ex is System.Net.Sockets.SocketException or ArgumentException) { Done = true; }
    }

    /// <summary>The server answered, or not in time.</summary>
    public bool Done { get; private set; }

    /// <summary>How the server is (null: offline, or not a Triforge server).</summary>
    public ServerStatus Status { get; private set; }

    /// <summary>Reads what came (on the game's thread).</summary>
    public void Pump()
    {
        if (Done)
            return;
        while (_transport.Poll(out var e))
        {
            if (e.Kind == TransportEventKind.Connected)
                _transport.Send(e.Connection, new byte[] { kStatusAsk, (byte)'{', (byte)'}' });
            else if (e.Kind == TransportEventKind.Data && e.Data is { Length: > 1 } d && d[0] == kStatus)
            {
                try
                {
                    Status = JsonSerializer.Deserialize<ServerStatus>(d.AsSpan(1));
                    if (Status != null)
                        Status.Ping = (int)_clock.ElapsedMilliseconds;
                }
                catch (JsonException) { }
                Finish();
                return;
            }
            else if (e.Kind == TransportEventKind.Disconnected)
            {
                Finish();
                return;
            }
        }
        if (_clock.ElapsedMilliseconds > _timeoutMs)
            Finish();
    }

    private void Finish()
    {
        Done = true;
        Dispose();
    }

    public void Dispose() => (_transport as IDisposable)?.Dispose();
}
