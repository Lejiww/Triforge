using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// Another player's shared actor (<see cref="NetSession.Share(Actor, string, string, int)"/>), as this side sees it:
/// where it is (smoothed between two states), which way it faces, its frame, the place it is in, its player. Drawn
/// with the look registered under its look's name (<see cref="GameNet.Looks"/>) while it is in the place Link is in.
/// </summary>
public sealed class RemoteActor : Actor
{
    private readonly NetSession _session;
    private NetSession.SyncState _prev, _now;
    private long _prevAt;

    internal RemoteActor(NetSession session, Peer peer, string key)
    {
        _session = session;
        Peer = peer;
        Key = key;
    }

    /// <summary>The player it belongs to.</summary>
    public Peer Peer { get; }

    /// <summary>The name its player shares it under ("link"...).</summary>
    public string Key { get; }

    /// <summary>The look it asks to be drawn with (a name of <see cref="GameNet.Looks"/>).</summary>
    public string LookName => _now?.Look;

    /// <summary>The frame its player sent (a sprite's picture, Link's animation step).</summary>
    public int Frame => _now?.Frame ?? 0;

    /// <summary>The place it is in (null: none, its player is on the title, a menu...).</summary>
    public IPlace Place => _now?.PlaceKind is not { } kind ? null
        : kind == PlaceKind.Room ? Game.World.Rooms[_now.PlaceId] : Game.World.Areas[(AreaId)_now.PlaceId];

    /// <summary>In the place Link is in now.</summary>
    public bool IsHere => Place is { } p && p == Game.World.Here;

    /// <summary>The mod's extra values sent with its state (<see cref="NetSession.SyncState.Extra"/>).</summary>
    public IReadOnlyDictionary<string, string> Extra => _now?.Extra ?? new Dictionary<string, string>();

    internal long LastUpdate;
    internal bool Gone;

    internal void Update(NetSession.SyncState s, long now)
    {
        _prev = _now ?? s;
        _prevAt = LastUpdate == 0 ? now : LastUpdate;
        _now = s;
        LastUpdate = now;
    }

    // between the last two states, as far as the time between them has gone (one state late: smooth)
    private int Smooth(Func<NetSession.SyncState, int> v)
    {
        if (_now == null)
            return 0;
        long span = Math.Max(1, LastUpdate - _prevAt);
        double t = Math.Clamp((_session.Now - LastUpdate) / (double)span, 0, 1);
        int a = v(_prev), b = v(_now);
        if (Math.Abs(b - a) > 128)
            return b;   // a jump (a door, a warp): no slide
        return (int)Math.Round(a + (b - a) * t);
    }

    /// <summary>Its player's name and its key ("Anna's link").</summary>
    public override string Name => $"{Peer.Name}'s {Key}";
    /// <summary>False once its player stopped sharing it or left.</summary>
    public override bool Exists => !Gone;
    /// <summary>Always <see cref="ActorKind.Player"/>, whatever its player shares.</summary>
    public override ActorKind Kind => ActorKind.Player;
    /// <summary>Always null: a remote actor has no type on this side.</summary>
    public override ActorType Type => null;

    /// <summary>Its place along x in world pixels, slid between the last two states received (a jump of more than 128 pixels is not slid). Read only: setting it throws.</summary>
    public override int X { get => Smooth(s => s.X); set => throw ReadOnly(); }
    /// <summary>Its place along y in world pixels, slid between the last two states received (a jump of more than 128 pixels is not slid). Read only: setting it throws.</summary>
    public override int Y { get => Smooth(s => s.Y); set => throw ReadOnly(); }
    /// <summary>Its height above the ground in pixels, slid between the last two states received. Read only: setting it throws.</summary>
    public override int Z { get => Smooth(s => s.Z); set => throw ReadOnly(); }
    /// <summary>Always 0: the floor is not sent. Setting it throws.</summary>
    public override int Floor { get => 0; set => throw ReadOnly(); }
    /// <summary>Always 0: speeds are not sent, its moves come from its player's states. Setting it throws.</summary>
    public override int VelocityX { get => 0; set => throw ReadOnly(); }
    /// <summary>Always 0: speeds are not sent. Setting it throws.</summary>
    public override int VelocityY { get => 0; set => throw ReadOnly(); }
    /// <summary>Always 0: speeds are not sent. Setting it throws.</summary>
    public override int VelocityZ { get => 0; set => throw ReadOnly(); }
    /// <summary>The way it faces in the last state received (down before the first). Read only: setting it throws.</summary>
    public override Facing Facing { get => _now?.Facing ?? Facing.Down; set => throw ReadOnly(); }
    /// <summary>The same as <see cref="Exists"/>.</summary>
    public override bool IsAlive => !Gone;
    /// <summary>A 16 x 16 box, 8 pixels below its place (where Link's body is under his head).</summary>
    public override Box HitBox => new(X, Y + 8, 16, 16);
    /// <summary>Does nothing: it moves on its player's side.</summary>
    public override void Move() { }

    private static InvalidOperationException ReadOnly() => new("a remote actor is its player's: it moves on its side");

    /// <summary>Its name, place in pixels and the room or area it is in, for logs.</summary>
    public override string ToString() => $"{Name} at {X},{Y} in {Place?.Name ?? "-"}";
}

/// <summary>Draws the remote actors that are here with their looks, at the end of each frame.</summary>
internal static class RemoteActors
{
    private static readonly List<RemoteActor> s_all = new();

    public static void Track(RemoteActor r) => s_all.Add(r);
    public static void Untrack(RemoteActor r) => s_all.Remove(r);

    public static void Draw()
    {
        foreach (var r in s_all.ToList())
        {
            if (!r.IsHere || r.LookName == null || !GameNet.Instance.Looks.TryGetValue(r.LookName, out var look))
                continue;
            try { look.Draw(r, 2); }
            catch (Exception ex)
            {
                ModLog.Error(null, $"api: look \"{r.LookName}\" of {r.Name}: taken away", ex);
                GameNet.Instance.AddLook(r.LookName, null);
            }
        }
    }
}

/// <summary>
/// The network (<see cref="Game.Net"/>): the session most mods use (<see cref="Session"/>), the other sessions a mod
/// made, the looks remote actors are drawn with by name, the games found on the local network. Its sessions are read
/// and sent at the end of every frame.
/// </summary>
public sealed class GameNet
{
    /// <summary>The one GameNet (<c>Game</c> gives it).</summary>
    internal static readonly GameNet Instance = new();

    private GameNet() { }

    private readonly List<NetSession> s_sessions = new();
    private bool s_started;
    private NetSession s_default;
    private readonly Dictionary<string, ILook> s_looks = new(StringComparer.Ordinal);

    /// <summary>The session shared by the mods (one host or join per game).</summary>
    public NetSession Session => s_default ??= Add(new NetSession());

    /// <summary>The looks remote actors are drawn with, by the name their players share them under (<see cref="AddLook"/>).</summary>
    public IReadOnlyDictionary<string, ILook> Looks => s_looks;

    /// <summary>Remote actors shared under <paramref name="name"/> are drawn with this look (null: the name's look taken away).</summary>
    public void AddLook(string name, ILook look)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (look == null) s_looks.Remove(name);
        else s_looks[name] = look;
    }

    /// <summary>Every session pumped at the end of each frame.</summary>
    public IReadOnlyList<NetSession> Sessions => s_sessions;

    /// <summary>A session of a mod's own (a second connection, a test of two sides in one game), pumped each frame.</summary>
    public NetSession Add(NetSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        if (!s_sessions.Contains(session))
            s_sessions.Add(session);
        Start();
        return session;
    }

    /// <summary>A session no longer pumped (left first).</summary>
    public void Remove(NetSession session)
    {
        session.Leave();
        s_sessions.Remove(session);
    }

    /// <summary>Looks for games on the local network: read <see cref="LanBrowser.Games"/>, stop it when done.</summary>
    public LanBrowser Browse()
    {
        var b = new LanBrowser();
        b.Start();
        return b;
    }

    private void Start()
    {
        if (s_started)
            return;
        s_started = true;
        EventHub.Instance.Frame.Ended.Subscribe(_ =>
        {
            Pump();
            RemoteActors.Draw();
        });
        EventHub.Instance.Program.WhilePaused.Subscribe(_ => Pump());   // (a player in a menu still hears the others)
    }

    private void Pump()
    {
        foreach (var s in s_sessions.ToList())
        {
            try { s.Pump(); }
            catch (Exception ex) { ModLog.Error(null, "api: a network session", ex); }
        }
    }
}
