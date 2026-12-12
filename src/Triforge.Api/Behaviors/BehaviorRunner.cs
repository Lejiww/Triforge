using System;
using System.Collections.Generic;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// Runs the behaviors: put in the game's place for active sprites (the game's types through the modding layer's
/// hook, the mods' types instead of their Update) and for ancillas, the first time a behavior is set anywhere.
/// A behavior that throws is logged (Mods/mods.log) and no longer runs: the game's own takes over.
/// </summary>
internal static class BehaviorRunner
{
    private static bool s_installed;
    private static readonly HashSet<IBehavior> s_broken = new(ReferenceEqualityComparer.Instance);

    public static void Install()
    {
        if (s_installed)
            return;
        s_installed = true;
        ModHost.Enemies.SpriteBehavior = k => ActorTable.At(k) is { } a && Run(a);
        ModSpriteRunner.Instance.BehaviorOverride = k => ActorTable.At(k) is { } a && Run(a);
        ModHost.Items.AncillaActive = k => AncillaTable.At(k) is { } a && Run(a);
    }

    // The actor's behavior this frame: true when one ran (the game's own then runs only if it asked for it).
    private static bool Run(Actor a)
    {
        var b = a.ActiveBehavior;
        if (b == null || s_broken.Contains(b))
        {
            Stop(a);
            return false;
        }
        if (a.Started != b)
        {
            Stop(a);
            a.Started = b;
            if (!Call(a, b, "Start", () => b.Start(a)))
                return false;
        }
        return Call(a, b, "Update", () => b.Update(a));
    }

    private static void Stop(Actor a)
    {
        if (a.Started is not { } old)
            return;
        a.Started = null;
        Call(a, old, "Stop", () => old.Stop(a));
    }

    public static void Damaged(Actor a, int amount)
    {
        if (a.Started is { } b)
            Call(a, b, "Damaged", () => b.Damaged(a, amount));
    }

    public static void Died(Actor a)
    {
        if (a.Started is { } b)
            Call(a, b, "Died", () => b.Died(a));
    }

    /// <summary>A behavior was set or taken away: the actors whose behavior it no longer is stop it now.</summary>
    public static void Changed()
    {
        foreach (var a in Game.Actors)
            if (a.Started != null && a.Started != a.ActiveBehavior)
                Stop(a);
    }

    /// <summary>The actor is gone: its behavior stops.</summary>
    public static void Gone(Actor a) => Stop(a);

    private static bool Call(Actor a, IBehavior b, string what, Action call)
    {
        try
        {
            call();
            return true;
        }
        catch (Exception ex)
        {
            s_broken.Add(b);
            ModLog.Error(null, $"api: behavior {b.GetType().Name} {what} on {a}: no longer run, the game's own instead", ex);
            return false;
        }
    }

    /// <summary>A mod's code run for an actor, its error logged.</summary>
    public static void Safe(Actor a, string what, Action call)
    {
        try { call(); }
        catch (Exception ex) { ModLog.Error(null, $"api: {what} on {a}", ex); }
    }
}
