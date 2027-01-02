using System.Text.Json;
using Triforge.Api;

namespace Triforge.Editor.Engine;

/// <summary>A ready-made attack of the gallery: its name, what it is for, and the attack itself.</summary>
internal sealed record AttackChoice(string Name, string Tip, EnemyAttackPhase Phase);

/// <summary>The attacks to begin with, each already fair: a warning one can see, a way to get out of it.</summary>
internal static class AttackGallery
{
    private static EnemyAttackPhase Strike(MeleePattern m, int windup, int duration, int recovery, int reach, int width, int damage = 4) =>
        new() { Kind = AttackPhaseKind.Melee, Melee = m, Windup = windup, Duration = duration, Recovery = recovery, Reach = reach, Width = width, Damage = damage };
    private static EnemyAttackPhase Shots(AttackFormation f, int count, AttackArt art, int color) =>
        new() { Kind = AttackPhaseKind.Projectiles, Formation = f, Count = count, Art = art, Color = color, Windup = 30, Duration = 1, Recovery = 40, Speed = 28, Life = 150 };
    private static EnemyAttackPhase Move(AttackManeuver m, int speed, int windup, int duration, int recovery) =>
        new() { Kind = AttackPhaseKind.Maneuver, Maneuver = m, Speed = speed, SpeedVariation = 6, Windup = windup, Duration = duration, Recovery = recovery };
    private static AttackChoice Made(string name, string tip, EnemyAttackPhase p, Action<EnemyAttackPhase> set = null) { p.Name = name; set?.Invoke(p); return new(name, tip, p); }

    internal static readonly (string Group, AttackChoice[] Choices)[] Groups =
    {
        ("Strikes", new[]
        {
            Made("Sword slash", "A wide stroke in front of it.", Strike(MeleePattern.Sweep, 28, 14, 26, 40, 10), p => p.Arc = 120),
            Made("Thrust", "Straight ahead: far, but narrow.", Strike(MeleePattern.Thrust, 26, 10, 26, 52, 10)),
            Made("Lunge", "It jumps forward with its weapon.", Strike(MeleePattern.Lunge, 34, 18, 36, 24, 14, 8), p => p.Travel = 64),
            Made("Ground slam", "Hurts all around it.", Strike(MeleePattern.Slam, 44, 8, 46, 46, 12, 8)),
            Made("Bite", "Short and quick, right in front of it.", Strike(MeleePattern.Bite, 18, 12, 24, 28, 18)),
            Made("Claws", "Short, and a little to the sides.", Strike(MeleePattern.Claw, 20, 14, 22, 32, 10), p => p.Arc = 95),
        }),
        ("Shots", new[]
        {
            Made("Single shots", "One after the other, at Link.", Shots(AttackFormation.Stream, 1, AttackArt.Orb, 0), p => { p.Duration = 61; p.Interval = 20; p.Speed = 32; }),
            Made("Fan of fire", "Several at once, spread before it.", Shots(AttackFormation.Fan, 5, AttackArt.Fire, 2), p => p.Arc = 70),
            Made("Ring", "All around. Link slips between two shots.", Shots(AttackFormation.Ring, 12, AttackArt.Orb, 1)),
            Made("Spiral", "All around, turning as it goes on.", Shots(AttackFormation.Spiral, 4, AttackArt.Orb, 0), p => { p.Duration = 120; p.Interval = 8; p.Rotation = 15; p.Speed = 24; }),
            Made("Cross", "Four ways, turning with each round.", Shots(AttackFormation.Cross, 4, AttackArt.Ice, 0), p => { p.Duration = 73; p.Interval = 18; p.Rotation = 22; }),
            Made("Two fans", "The second one fills the gaps of the first.", Shots(AttackFormation.AlternatingFan, 4, AttackArt.Seed, 3), p => { p.Duration = 49; p.Interval = 24; p.Arc = 70; }),
            Made("Ring with a gap", "A ring that turns; the way through turns with it.", Shots(AttackFormation.GapRing, 16, AttackArt.Orb, 1), p => { p.Duration = 73; p.Interval = 24; p.Arc = 70; p.Rotation = 25; p.Angle = 30; }),
            Made("Circling shield", "Shots that turn around it and keep Link off.", Shots(AttackFormation.Orbit, 5, AttackArt.Ice, 0), p => { p.OrbitRadius = 32; p.OrbitSpeed = 4; p.Duration = 90; p.Life = 100; }),
            Made("Homing flame", "It turns toward Link as it flies.", Shots(AttackFormation.Fan, 2, AttackArt.Fire, 2), p => { p.Flight = AttackFlight.Homing; p.Arc = 50; p.Speed = 20; p.TurnRate = 2; p.Life = 130; }),
            Made("Late homing", "First straight on, then after Link.", Shots(AttackFormation.Cross, 4, AttackArt.Spark, 4), p => { p.Flight = AttackFlight.DelayedHoming; p.SeekDelay = 30; p.TurnRate = 3; p.Speed = 24; }),
            Made("Boomerang", "It comes back to who threw it.", Shots(AttackFormation.Stream, 1, AttackArt.Boomerang, 2), p => { p.Flight = AttackFlight.Returning; p.TurnRate = 12; p.Speed = 36; p.Life = 90; p.Radius = 5; }),
            Made("Zigzag", "From side to side as it comes.", Shots(AttackFormation.Stream, 1, AttackArt.Beam, 1), p => { p.Flight = AttackFlight.Zigzag; p.Duration = 41; p.Interval = 20; }),
            Made("Game's fireball", "A Zora's fireball: a good shield stops it.", Shots(AttackFormation.Stream, 1, AttackArt.Auto, 0), p => { p.Shot = -1; p.Speed = 32; }),
        }),
        ("Moves", new[]
        {
            Made("Rush at Link", "Straight at him, for a moment.", Move(AttackManeuver.Rush, 30, 18, 22, 20)),
            Made("Go to his side", "It comes at him from the side.", Move(AttackManeuver.Flank, 24, 12, 26, 14)),
            Made("Circle him", "Around him, at the same distance.", Move(AttackManeuver.Circle, 22, 8, 50, 10)),
            Made("Back off", "Away from him.", Move(AttackManeuver.Retreat, 26, 6, 22, 12)),
            Made("Sidestep", "A quick step to the side.", Move(AttackManeuver.Dodge, 36, 4, 13, 6)),
            Made("Fake step", "It draws back, then comes on.", Move(AttackManeuver.Feint, 28, 6, 22, 8)),
            Made("Dash ahead", "Fast, the way it looks.", Move(AttackManeuver.SpeedBurst, 44, 14, 16, 18)),
        }),
        ("Pause", new[] { Made("Rest", "It waits: the time for Link to strike.", new EnemyAttackPhase { Kind = AttackPhaseKind.Rest, Windup = 0, Duration = 50, Recovery = 0 }) }),
    };

    /// <summary>What an enemy without a plan begins with: one strike, from ten tiles on.</summary>
    internal static EnemyAttackPlan Beginning(string enemy, int type = -1)
    {
        var p = Groups[0].Choices[0].Phase.Copy();
        return new EnemyAttackPlan { Name = string.IsNullOrWhiteSpace(enemy) ? "New plan" : enemy.Length > 80 ? enemy[..80] : enemy + "'s attacks", Loops = 0, Range = 160, ControlsActor = false, ReachesGround = AttackPlanCheck.Flyers.Contains((SpriteId)type), Phases = new() { p } };
    }

    /// <summary>What each ready-made plan is, in the order of <see cref="EnemyAttackPlan.PresetNames"/>.</summary>
    internal static readonly string[] PlanTips =
    {
        "Shots all around, turning. Keeps its own moves.", "A fan at Link, then a ring.", "Slash, lunge and slam, one after the other.", "A bit of everything, for a boss.",
        "Behind a shield to his side, a rush, a slash.", "Claws, a bite, a leap.", "Shots around itself, then flames that follow.", "A fake step, a slash, a thrust back.",
        "Arrows where Link is going, a step aside.", "Rings with a gap, then a cross.", "Close in, slash, shoot, get away.",
    };
    internal static readonly string[] PlanNames =
    {
        "Spiral of shots", "Fan and ring", "Sword combo", "Boss mix", "Guard with a shield", "Beast", "Sorcerer", "Duelist", "Archer", "Mage", "Hit and run",
    };
}

/// <summary>The maker's own attacks and plans, kept beside the editor's settings: there for every enemy of every project.</summary>
internal sealed class OwnAttacks
{
    public List<EnemyAttackPlan> Attacks { get; set; } = new();   // (one attack each)
    public List<EnemyAttackPlan> Plans { get; set; } = new();

    /// <summary>Where they are kept; null: nowhere (a test).</summary>
    internal static string File { get; set; }
    private static readonly JsonSerializerOptions Json = new() { Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };

    internal static OwnAttacks Read()
    {
        try
        {
            if (File != null && System.IO.File.Exists(File) && JsonSerializer.Deserialize<OwnAttacks>(System.IO.File.ReadAllText(File), Json) is { } own)
            {
                own.Attacks = (own.Attacks ?? new()).Where(p => p?.Problem() == null).ToList();
                own.Plans = (own.Plans ?? new()).Where(p => p?.Problem() == null).ToList();
                return own;
            }
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { }
        return new();
    }

    /// <summary>Kept. Null: done, else why not.</summary>
    internal string Write()
    {
        if (File == null) return null;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(File));
            string next = File + ".new";
            System.IO.File.WriteAllText(next, JsonSerializer.Serialize(this, Json));
            System.IO.File.Move(next, File, overwrite: true);
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { return "It could not be kept: " + e.Message; }
    }
}
