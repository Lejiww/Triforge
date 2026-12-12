using System;
using System.Collections.Generic;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// One kind of event. Mods subscribe with <see cref="Subscribe"/>; the game raises it. A handler that throws is
/// logged and skipped: one broken mod never stops the game or the other mods' handlers.
/// </summary>
public sealed class GameEvent<T>
{
    private readonly List<Action<T>> _handlers = new();
    private Action<T>[] _snapshot = Array.Empty<Action<T>>();

    /// <summary>Name shown in the log when a handler fails ("Player.Damaged").</summary>
    public string Name { get; }

    internal GameEvent(string name) { Name = name; }

    /// <summary>True when at least one handler is subscribed (the game skips the work of an unused event).</summary>
    internal bool HasHandlers => _snapshot.Length != 0;

    /// <summary>Calls <paramref name="handler"/> each time the event happens. Returns a token that unsubscribes.</summary>
    public IDisposable Subscribe(Action<T> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        _handlers.Add(handler);
        _snapshot = _handlers.ToArray();
        return new Subscription(this, handler);
    }

    /// <summary>Stops calling <paramref name="handler"/> (as disposing its token does).</summary>
    public void Unsubscribe(Action<T> handler)
    {
        if (_handlers.Remove(handler))
            _snapshot = _handlers.ToArray();
    }

    internal void Raise(T args)
    {
        foreach (var h in _snapshot)
        {
            try { h(args); }
            catch (Exception ex) { ModLog.HandlerFailed(Name, h, ex); }
        }
    }

    private sealed class Subscription : IDisposable
    {
        private GameEvent<T> _event;
        private readonly Action<T> _handler;
        public Subscription(GameEvent<T> e, Action<T> h) { _event = e; _handler = h; }
        public void Dispose() { _event?.Unsubscribe(_handler); _event = null; }
    }
}

/// <summary>
/// One kind of event that tells only that it happened (a person talked to, the controls changed). Mods subscribe with
/// <see cref="Subscribe"/>; a handler that throws is logged and skipped, as for <see cref="GameEvent{T}"/>.
/// </summary>
public sealed class GameEvent
{
    private readonly List<Action> _handlers = new();
    private Action[] _snapshot = Array.Empty<Action>();

    /// <summary>Name shown in the log when a handler fails.</summary>
    public string Name { get; }

    internal GameEvent(string name) { Name = name; }

    internal bool HasHandlers => _snapshot.Length != 0;

    /// <summary>Calls <paramref name="handler"/> each time the event happens. Returns a token that unsubscribes.</summary>
    public IDisposable Subscribe(Action handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        _handlers.Add(handler);
        _snapshot = _handlers.ToArray();
        return new Subscription(this, handler);
    }

    /// <summary>Stops calling <paramref name="handler"/> (as disposing its token does).</summary>
    public void Unsubscribe(Action handler)
    {
        if (_handlers.Remove(handler))
            _snapshot = _handlers.ToArray();
    }

    internal void Raise()
    {
        foreach (var h in _snapshot)
        {
            try { h(); }
            catch (Exception ex) { ModLog.HandlerFailed(Name, h, ex); }
        }
    }

    private sealed class Subscription : IDisposable
    {
        private GameEvent _event;
        private readonly Action _handler;
        public Subscription(GameEvent e, Action h) { _event = e; _handler = h; }
        public void Dispose() { _event?.Unsubscribe(_handler); _event = null; }
    }
}
