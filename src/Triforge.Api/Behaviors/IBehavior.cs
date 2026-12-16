using System;
using System.Runtime.CompilerServices;

namespace Triforge.Api;

/// <summary>
/// How an actor acts, frame by frame, instead of the game's own code: put on a type (<see cref="ActorType.Behavior"/>:
/// every Octorok) or on one actor (<see cref="Actor.Behavior"/>). Runs each frame the actor is active (not while
/// it is dying, carried, stunned, or the game paused). The game's own behavior runs only when the behavior asks
/// for it (<see cref="Actor.RunOriginal"/>): before, after, instead, or with the behavior's own moves.
/// One object may run many actors at once: what is each actor's goes in <see cref="Behavior.Data{T}"/>.
/// </summary>
public interface IBehavior
{
    /// <summary>The first frame it runs an actor (again after another behavior ran it).</summary>
    void Start(Actor actor);

    /// <summary>Every frame the actor is active.</summary>
    void Update(Actor actor);

    /// <summary>It no longer runs the actor: another behavior took its place, or the actor is gone.</summary>
    void Stop(Actor actor);

    /// <summary>The actor lost health (a creature it runs).</summary>
    void Damaged(Actor actor, int amount);

    /// <summary>The actor began to die (a creature it runs).</summary>
    void Died(Actor actor);
}

/// <summary>
/// The base of behaviors: <see cref="Update"/> to write, the rest when needed, and each actor's own data.
/// <code>
/// class Charge : Behavior
/// {
///     public override void Update(Actor a)
///     {
///         a.RunOriginal(move: false);                 // the game's look and fight, our moves
///         a.SetVelocityToward(Game.Link, 24);
///         a.Step();
///     }
/// }
/// </code>
/// and, in the mod's Load:
/// <code>
/// Game.Enemies[EnemyId.Octorok].Behavior = new Charge();
/// </code>
/// </summary>
public abstract class Behavior : IBehavior
{
    /// <inheritdoc/>
    public virtual void Start(Actor actor) { }
    /// <inheritdoc/>
    public abstract void Update(Actor actor);
    /// <inheritdoc/>
    public virtual void Stop(Actor actor) { }
    /// <inheritdoc/>
    public virtual void Damaged(Actor actor, int amount) { }
    /// <inheritdoc/>
    public virtual void Died(Actor actor) { }

    /// <summary>
    /// This behavior's data on one actor (made the first time it is asked for, kept while the actor lives): its
    /// home, its timers... Another behavior's are apart.
    /// </summary>
    protected T Data<T>(Actor actor) where T : class, new()
    {
        var key = new PropertyKey<T>($"behavior {RuntimeHelpers.GetHashCode(this)} {typeof(T).FullName}", null);
        var d = actor.Properties.Get(key);
        if (d == null)
            actor.Properties.Set(key, d = new T());
        return d;
    }

    /// <summary>A behavior from one function, run every frame.</summary>
    public static Behavior From(Action<Actor> update) => new FuncBehavior(update);

    private sealed class FuncBehavior : Behavior
    {
        private readonly Action<Actor> _update;
        public FuncBehavior(Action<Actor> update) => _update = update ?? throw new ArgumentNullException(nameof(update));
        public override void Update(Actor actor) => _update(actor);
    }
}

/// <summary>
/// A behavior for one class of actor (<c>Behavior&lt;Enemy&gt;</c>, <c>Behavior&lt;Ancilla&gt;</c>...): the
/// members take that class. Put on an actor of another class, the game's own behavior runs it.
/// </summary>
public abstract class Behavior<T> : Behavior where T : Actor
{
    /// <summary>Calls <see cref="Start(T)"/> when the actor is a <typeparamref name="T"/>; nothing otherwise.</summary>
    public sealed override void Start(Actor actor) { if (actor is T t) Start(t); }
    /// <summary>Calls <see cref="Update(T)"/> when the actor is a <typeparamref name="T"/>; any other actor runs the game's own behavior.</summary>
    public sealed override void Update(Actor actor)
    {
        if (actor is T t)
            Update(t);
        else
            actor.RunOriginal();
    }
    /// <summary>Calls <see cref="Stop(T)"/> when the actor is a <typeparamref name="T"/>; nothing otherwise.</summary>
    public sealed override void Stop(Actor actor) { if (actor is T t) Stop(t); }
    /// <summary>Calls <see cref="Damaged(T, int)"/> when the actor is a <typeparamref name="T"/>; nothing otherwise.</summary>
    public sealed override void Damaged(Actor actor, int amount) { if (actor is T t) Damaged(t, amount); }
    /// <summary>Calls <see cref="Died(T)"/> when the actor is a <typeparamref name="T"/>; nothing otherwise.</summary>
    public sealed override void Died(Actor actor) { if (actor is T t) Died(t); }

    /// <summary>Called once when it starts running an actor.</summary>
    public virtual void Start(T actor) { }
    /// <summary>One frame of an actor it runs.</summary>
    public abstract void Update(T actor);
    /// <summary>Called once when it stops running an actor (taken away, the actor gone).</summary>
    public virtual void Stop(T actor) { }
    /// <summary>Called when an actor it runs lost health (how much).</summary>
    public virtual void Damaged(T actor, int amount) { }
    /// <summary>Called when an actor it runs began to die.</summary>
    public virtual void Died(T actor) { }
}
