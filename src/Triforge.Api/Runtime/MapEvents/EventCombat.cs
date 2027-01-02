using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

/// <summary>Enemy Studio's actors and the combat API, as event commands. Targets are individual live actors.</summary>
internal static partial class EventCombat
{
    public const int Selected = -2;
    public const int ThisEvent = -1;
    public const int VariantOffset = 0x1000;
    private const string Group = "Enemy actions";
    private static CommandParam Target() => new("Enemy", ParamKind.EnemyTarget, -2, 99999, Selected);
    private static CommandParam Speed(int value = 16) => new("Speed (16 = 1 pixel/frame)", ParamKind.Number, 1, 127, value);
    private static CommandParam Shot() => new("Projectile", ParamKind.EnemyShot, -2, 0xF2, -1);
    private static CommandParam Aim() => new("Aim", ParamKind.EnemyAim, 0, 5);

    public static readonly string[] Behaviors = { "Restore previous movement", "Stand still", "Watch the player", "Wander", "Chase the player", "Hunt around obstacles", "Flee from the player", "Keep distance from the player" };
    public static readonly string[] Aims = { "At the player", "In the enemy's facing direction", "Up", "Down", "Left", "Right" };
    // Keep these ids stable: commands save the index. Keys are the existing Enemy Studio trait ids.
    public static readonly string[] Traits = { "flying", "charging", "shielded", "huge", "tiny", "elite", "fire", "ice", "magic", "draining", "thieving", "summoning", "splitting", "bursting" };
    public static readonly string[] TraitChanges = { "Add", "Remove", "Clear all traits" };
    public static readonly (int Id, string Name)[] Shots = new[] { (-1, "Fireball (Zora)"), (-2, "Bone (Stalfos)") }
        .Concat(Enum.GetValues<ProjectileId>().Select(p => ((int)p, EventCommands.Spaced(p.ToString())))).ToArray();

    public static readonly CommandKind[] Commands = new CommandKind[]
    {
        new("enemyselect", "Select an enemy on the map", Group,
            "Selects the nearest living enemy of this type within the radius, on the player's floor. Later actions use Selected enemy. Selection belongs to this running event; a miss clears it. Coordinates are map tiles; -1 uses this event's tile.",
            new[] { new CommandParam("Enemy type", ParamKind.EnemyType, -1, 0xF2, -1), new CommandParam("Tile X (-1: this event)", ParamKind.Number, -1, 999, -1), new CommandParam("Tile Y (-1: this event)", ParamKind.Number, -1, 999, -1), new CommandParam("Search radius (tiles)", ParamKind.Number, 0, 64, 3) }),
        new("enemyspawn", "Spawn an enemy or variant", Group,
            "Spawns a base enemy or a saved Enemy Studio variant, including its stats, colors, traits and animations. Selects that individual for later actions. Coordinates are map tiles; -1 uses this event's tile.",
            new[] { new CommandParam("Enemy or Enemy Studio variant", ParamKind.EnemyTemplate, 0, 99999, (int)EnemyId.Octorok), new CommandParam("Tile X (-1: this event)", ParamKind.Number, -1, 999, -1), new CommandParam("Tile Y (-1: this event)", ParamKind.Number, -1, 999, -1) }),
        new("enemybehavior", "Change enemy movement", Group,
            "Gives this enemy a movement pattern while keeping its normal appearance and attacks. Radius controls wandering, hunting reach or desired distance. Repeating projectile attacks are kept. Restore returns to its previous behavior.",
            new[] { Target(), new CommandParam("Behavior", ParamKind.EnemyBehavior, 0, 7, 4), Speed(), new CommandParam("Radius / desired distance (pixels)", ParamKind.Number, 16, 2048, 96) }),
        new("enemyattack", "Fire a projectile", Group,
            "Fires once from this enemy. Fireball and Bone behave like the game's original attacks. Other projectile types continue their own behavior after launch. This is in addition to the enemy's normal attacks.",
            new[] { Target(), Shot(), Speed(32), Aim() }),
        new("enemyshoot", "Set repeating projectile attack", Group,
            "Adds a repeating attack to this enemy's movement. Interval 0 stops the scripted attack. Range 0 means unlimited. Native attacks are unchanged; another use replaces the scripted attack.",
            new[] { Target(), Shot(), new CommandParam("Interval (frames; 0: stop)", ParamKind.Frames, 0, 6000, 60), Speed(32), new CommandParam("Range from player (pixels; 0: any)", ParamKind.Number, 0, 4096, 0), Aim() }),
        new("enemytrait", "Change an enemy trait", Group,
            "Adds or removes an Enemy Studio trait on this individual. Huge and Tiny replace one another. Clear all removes all its traits, including traits supplied by its variant.",
            new[] { Target(), new CommandParam("Change", ParamKind.TraitChange, 0, 2), new CommandParam("Trait", ParamKind.EnemyTrait, 0, Traits.Length - 1, 6) }),
        EventCues.Animation(),
        new("enemyreset", "Restore enemy control", Group,
            "Stops this enemy's scripted repeating attack and animation and restores its previous behavior, appearance and palette. Changes to traits remain until changed by Change an enemy trait.", new[] { Target() }),
    }.Concat(SetupCommands()).Concat(PlanCommands()).ToArray();

    public static bool IsCommand(string op) => Commands.Any(k => k.Op == op);

    public static string Problem(EventCommand c)
    {
        if (!IsCommand(c.Op)) return null;
        var kind = Commands.First(k => k.Op == c.Op);
        for (int i = 0; i < kind.Params.Length; i++)
        {
            var p = kind.Params[i];
            int n = c.Arg(i, p.Default);
            if (n < p.Min || n > p.Max || (p.Kind is ParamKind.EnemyTarget or ParamKind.CueTarget) && n == 0)
                return $"{p.Label} is outside the supported range";
        }
        if (c.Op is "enemyattack" or "enemyshoot" or "enemypattern" && !Shots.Any(s => s.Id == c.Arg(1, -1))) return "Choose an existing projectile";
        if (c.Op == "enemyanimation" && c.Arg(1) != 0 && c.Arg(2, 1) != 0 && !EventCues.StopsAnimation(c)) return "Turn off Wait until finished for a looping animation";
        if (c.Op == "enemyplan")
        {
            if (!EnemyAttackPlan.Read(c.T, out var plan, out var error)) return error;
            if (c.Arg(1) != 0 && plan.Loops == 0) return "To wait for the plan, say how many times it is played: one that goes on for ever never ends";
            if (c.Arg(1) != 0 && plan.Phases.All(p => p.Off)) return "To wait for the plan, switch one of its attacks on";
        }
        return null;
    }

    public static string Describe(EventCommand c, EventBook book, Func<int, string> words = null)
    {
        if (!IsCommand(c.Op)) return null;
        string W(ParamKind k, int n) => words?.Invoke(((int)k << 16) | (n & 0xffff)) ?? n.ToString();
        string At() => $"({(c.Arg(1, -1) < 0 ? "event X" : c.Arg(1).ToString())}, {(c.Arg(2, -1) < 0 ? "event Y" : c.Arg(2).ToString())})";
        string Who() => c.Arg(0, Selected) switch { Selected => "selected enemy", ThisEvent => "this event's enemy", var id => book.Events.FirstOrDefault(e => e.Id == id)?.Name ?? $"event {id}" };
        string ShotName() => Shots.FirstOrDefault(s => s.Id == c.Arg(1, -1)).Name ?? $"projectile {c.Arg(1)}";
        return c.Op switch
        {
            "enemyplan" => EnemyAttackPlan.Read(c.T, out var plan, out _) ? $"{Who()}: {plan.Name}, {plan.Phases.Count} attack{(plan.Phases.Count == 1 ? "" : "s")}" + (plan.Loops == 0 ? ", over and over" : plan.Loops == 1 ? ", once" : $", {plan.Loops} times") : $"{Who()}: an attack plan that cannot be read",
            "enemyplanstop" => $"{Who()}: stop attack plan and clear its projectiles",
            "enemyselect" => $"Select {(c.Arg(0, -1) == -1 ? "any enemy" : W(ParamKind.EnemyType, c.Arg(0)))} near {At()}, radius {c.Arg(3, 3)} tiles",
            "enemyspawn" => $"Spawn {W(ParamKind.EnemyTemplate, c.Arg(0))} at {At()} → selected enemy",
            "enemybehavior" => $"{Who()}: {Behaviors[Math.Clamp(c.Arg(1, 4), 0, 7)]}, speed {c.Arg(2, 16)}, radius {c.Arg(3, 96)}",
            "enemyattack" => $"{Who()}: fire {ShotName()}, {Aims[Math.Clamp(c.Arg(3), 0, 5)].ToLowerInvariant()}, speed {c.Arg(2, 32)}",
            "enemyshoot" => c.Arg(2, 60) == 0 ? $"{Who()}: stop scripted shooting" : $"{Who()}: {ShotName()} every {c.Arg(2, 60)} frames, {Aims[Math.Clamp(c.Arg(5), 0, 5)].ToLowerInvariant()}, speed {c.Arg(3, 32)}, range {c.Arg(4)}",
            "enemytrait" => $"{Who()}: {TraitChanges[Math.Clamp(c.Arg(1), 0, 2)]}" + (c.Arg(1) == 2 ? "" : $" {Traits[Math.Clamp(c.Arg(2, 6), 0, Traits.Length - 1)]}"),
            "enemyanimation" => EventCues.DescribeAnimation(c, book),
            "enemyai" => $"{Who()}: {Tactics[Math.Clamp(c.Arg(1, 4), 0, Tactics.Length - 1)]}, speed {c.Arg(2, 16)}, distance {c.Arg(3, 96)}",
            "enemyappearance" => c.Arg(1) == -1 ? $"{Who()}: restore appearance" : $"{Who()}: look {W(ParamKind.EnemyTemplate, c.Arg(1))}, size {c.Arg(2, 100)}%",
            "enemymaterial" => c.Arg(1,100)<0 ? $"{Who()}: restore material" : $"{Who()}: opacity {c.Arg(1,100)}%, hue {c.Arg(2)}°, {(EntityPixelEffect)c.Arg(6)}",
            "enemygrade" => $"{Who()}: hue {c.Arg(1)}°, saturation {c.Arg(2)}%, contrast {c.Arg(3)}%, brightness {c.Arg(4)}%",
            "enemypalette" => $"{Who()}: " + (c.Arg(1) == 1 ? "restore palette" : $"change {Enumerable.Range(4, 15).Count(i => c.Arg(i, -1) >= 0)} palette colors"),
            "enemypattern" => c.Arg(2, 90) == 0 ? $"{Who()}: stop scripted attacks" : $"{Who()}: {Patterns[Math.Clamp(c.Arg(6, 1), 0, 3)]}, {ShotName()}, {c.Arg(7, 3)} shots, rest {c.Arg(2, 90)} frames" + (c.Arg(10) > 0 ? $", {c.Arg(10)} volleys" : " (repeat)"),
            _ => $"{Who()}: restore behavior, appearance, palette and animation",
        };
    }
}
