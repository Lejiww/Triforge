using System;
using System.Collections.Generic;

namespace Triforge.Api;

/// <summary>
/// A behavior in states: each actor is in one at a time, runs its code every frame, and goes to another by name.
/// States are functions or <see cref="IState"/> objects; each actor has its own state, time in it and data.
/// <code>
/// Game.Enemies[EnemyId.Octorok].Behavior = new StateBehavior("watch")
///     .On("watch", s => { s.Actor.RunOriginal(); if (s.Actor.DistanceTo(Game.Link) &lt; 64) s.Go("charge"); })
///     .On("charge", s =>
///     {
///         s.Actor.RunOriginal(move: false);
///         s.Actor.SetVelocityToward(Game.Link, 32);
///         if (s.Actor.Step() || s.Time > 90) s.Go("watch");
///     })
///     .WhenDamaged((s, amount) => s.Go("charge"));
/// </code>
/// </summary>
public class StateBehavior : Behavior
{
    private readonly Dictionary<string, IState> _states = new(StringComparer.OrdinalIgnoreCase);
    private Action<StateContext, int> _damaged;
    private Action<StateContext> _died;

    /// <summary>A behavior whose actors start in state <paramref name="first"/>.</summary>
    public StateBehavior(string first) => First = first ?? throw new ArgumentNullException(nameof(first));

    /// <summary>The state each actor starts in.</summary>
    public string First { get; }

    /// <summary>The states' names.</summary>
    public IEnumerable<string> States => _states.Keys;

    /// <summary>A state as functions: run each frame, on coming in, on leaving.</summary>
    public StateBehavior On(string name, Action<StateContext> update, Action<StateContext> enter = null,
        Action<StateContext> exit = null) => On(name, new FuncState(update, enter, exit));

    /// <summary>A state as an object.</summary>
    public StateBehavior On(string name, IState state)
    {
        ArgumentNullException.ThrowIfNull(name);
        _states[name] = state ?? throw new ArgumentNullException(nameof(state));
        return this;
    }

    /// <summary>What an actor in any state does when hurt (its context, the amount).</summary>
    public StateBehavior WhenDamaged(Action<StateContext, int> damaged)
    {
        _damaged = damaged;
        return this;
    }

    /// <summary>What an actor in any state does when it begins to die.</summary>
    public StateBehavior WhenDied(Action<StateContext> died)
    {
        _died = died;
        return this;
    }

    /// <summary>An actor's state now (null when this behavior does not run it, alone or within another).</summary>
    public string StateOf(Actor actor) => Data<StateContext>(actor).State;

    /// <summary>Sends an actor to a state (from outside: an event, another actor...).</summary>
    public void Go(Actor actor, string state)
    {
        var c = Context(actor);
        c.Go(state);
        c.Flush();
    }

    /// <summary>Forgets what it kept on the actor and sends it to the first state (its Enter runs at once).</summary>
    public override void Start(Actor actor)
    {
        var c = Context(actor);
        c.Reset();
        c.Go(First);
        c.Flush();
    }

    /// <summary>One frame of the actor's state, then its time in the state goes up by one. With no state, or one that was never declared, the game's own behavior runs.</summary>
    public override void Update(Actor actor)
    {
        var c = Context(actor);
        c.Flush();
        if (c.State != null && _states.TryGetValue(c.State, out var s))
            s.Update(c);
        else
            actor.RunOriginal();
        c.Time++;
        c.Flush();
    }

    /// <summary>Runs the Exit of the actor's state and forgets what it kept on the actor.</summary>
    public override void Stop(Actor actor)
    {
        var c = Context(actor);
        if (c.State != null && _states.TryGetValue(c.State, out var s))
            s.Exit(c);
        c.Reset();
    }

    /// <summary>Calls what <see cref="WhenDamaged"/> was given, whatever the state; a state change it asks for is done at once.</summary>
    public override void Damaged(Actor actor, int amount)
    {
        if (_damaged == null)
            return;
        var c = Context(actor);
        _damaged(c, amount);
        c.Flush();
    }

    /// <summary>Calls what <see cref="WhenDied"/> was given, whatever the state.</summary>
    public override void Died(Actor actor)
    {
        if (_died == null)
            return;
        var c = Context(actor);
        _died(c);
        c.Flush();
    }

    private StateContext Context(Actor actor)
    {
        var c = Data<StateContext>(actor);
        c.Bind(this, actor);
        return c;
    }

    // Leaves the state for the one asked, now.
    internal void Change(StateContext c, string to)
    {
        if (!_states.TryGetValue(to, out var next))
            throw new ArgumentException($"no state \"{to}\" (states: {string.Join(", ", _states.Keys)})");
        if (c.State != null && _states.TryGetValue(c.State, out var old))
            old.Exit(c);
        c.Previous = c.State;
        c.State = to;
        c.Time = 0;
        next.Enter(c);
    }

    private sealed class FuncState : IState
    {
        private readonly Action<StateContext> _update, _enter, _exit;

        public FuncState(Action<StateContext> update, Action<StateContext> enter, Action<StateContext> exit)
        {
            _update = update ?? throw new ArgumentNullException(nameof(update));
            _enter = enter;
            _exit = exit;
        }

        public void Enter(StateContext c) => _enter?.Invoke(c);
        public void Update(StateContext c) => _update(c);
        public void Exit(StateContext c) => _exit?.Invoke(c);
    }
}

/// <summary>A state of a <see cref="StateBehavior"/> as an object.</summary>
public interface IState
{
    /// <summary>The actor comes into this state.</summary>
    void Enter(StateContext c);

    /// <summary>Every frame the actor is in this state.</summary>
    void Update(StateContext c);

    /// <summary>The actor leaves this state.</summary>
    void Exit(StateContext c);
}

/// <summary>The base of states as objects: <see cref="Update"/> to write.</summary>
public abstract class State : IState
{
    /// <summary>Called when an actor enters the state.</summary>
    public virtual void Enter(StateContext c) { }
    /// <summary>One frame of an actor in the state.</summary>
    public abstract void Update(StateContext c);
    /// <summary>Called when an actor leaves the state.</summary>
    public virtual void Exit(StateContext c) { }
}

/// <summary>One actor in a <see cref="StateBehavior"/>: its state, the time in it, its way to another.</summary>
public sealed class StateContext
{
    /// <summary>(Made by the behavior for each actor it runs.)</summary>
    public StateContext() { }


    private StateBehavior _owner;
    private string _next;
    private readonly PropertyBag _data = new();

    /// <summary>The actor.</summary>
    public Actor Actor { get; private set; }

    /// <summary>The actor as a sprite (null for an ancilla).</summary>
    public Sprite Sprite => Actor as Sprite;

    /// <summary>The state it is in.</summary>
    public string State { get; internal set; }

    /// <summary>The state it was in before, null at first.</summary>
    public string Previous { get; internal set; }

    /// <summary>Frames in this state (0 the first frame).</summary>
    public int Time { get; internal set; }

    /// <summary>Its data in this behavior, kept from state to state.</summary>
    public PropertyBag Data => _data;

    /// <summary>
    /// Goes to another state: at once from outside a frame's code; from within it, once that code is done (its
    /// Exit, then the other's Enter). Going to the state it is in starts it again.
    /// </summary>
    public void Go(string state) => _next = state ?? throw new ArgumentNullException(nameof(state));

    internal void Bind(StateBehavior owner, Actor actor)
    {
        _owner = owner;
        Actor = actor;
    }

    internal void Flush()
    {
        // a state's Enter may go on to another at once
        for (int guard = 0; _next != null && guard < 16; guard++)
        {
            var to = _next;
            _next = null;
            _owner.Change(this, to);
        }
    }

    internal void Reset()
    {
        State = Previous = _next = null;
        Time = 0;
        _data.Clear();
    }

    /// <summary>The actor, its state and the frames spent in it, for logs.</summary>
    public override string ToString() => $"{Actor} in {State} ({Time} frames)";
}
