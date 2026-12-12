namespace Triforge.Api;

/// <summary>What happened to an actor: the actor, and for damage how much.</summary>
/// <param name="Actor">The actor.</param>
/// <param name="Amount">For damage: how much (hit points; eighths of a heart for Link).</param>
public readonly record struct ActorEventArgs(Actor Actor, int Amount = 0);
