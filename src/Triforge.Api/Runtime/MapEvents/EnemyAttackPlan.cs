using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Triforge.Api;

/// <summary>What a phase of an attack is.</summary>
public enum AttackPhaseKind
{
    /// <summary>It shoots.</summary>
    Projectiles,
    /// <summary>It strikes near itself.</summary>
    Melee,
    /// <summary>It waits.</summary>
    Rest,
    /// <summary>Temporary movement while the normal AI is retained.</summary>
    Maneuver,
}

/// <summary>How the shots of a phase leave.</summary>
public enum AttackFormation
{
    /// <summary>One after the other, the same way.</summary>
    Stream,
    /// <summary>Spread over an arc.</summary>
    Fan,
    /// <summary>All around.</summary>
    Ring,
    /// <summary>All around, turning a little each time.</summary>
    Spiral,
    /// <summary>Projectiles circle their owner.</summary>
    Orbit,
    /// <summary>Four rotating spokes.</summary>
    Cross,
    /// <summary>Alternating fan with staggered gaps.</summary>
    AlternatingFan,
    /// <summary>A ring with a dodge lane aimed at the target.</summary>
    GapRing,
}

/// <summary>Where a phase is aimed.</summary>
public enum AttackAim
{
    /// <summary>At Link, where he stands as the phase gets ready.</summary>
    LockAtWindup,
    /// <summary>At Link, wherever he goes.</summary>
    TrackPlayer,
    /// <summary>Where the enemy looks.</summary>
    Facing,
    /// <summary>Always the same angle.</summary>
    Fixed,
    /// <summary>Where Link is going.</summary>
    LeadPlayer,
    /// <summary>Show a locked aim, then reacquire Link as the attack begins.</summary>
    Feint,
}

/// <summary>How a melee phase strikes.</summary>
public enum MeleePattern
{
    /// <summary>A wide stroke.</summary>
    Sweep,
    /// <summary>Straight ahead.</summary>
    Thrust,
    /// <summary>The enemy jumps forward with it.</summary>
    Lunge,
    /// <summary>All around, on the ground.</summary>
    Slam,
    /// <summary>Two jaws close just in front of it.</summary>
    Bite,
    /// <summary>Claws, in front of it and a little to the sides.</summary>
    Claw,
}

/// <summary>What an attack looks like: pictures drawn by Triforge itself.</summary>
public enum AttackArt
{
    /// <summary>The one that goes with the phase.</summary>
    Auto,
    /// <summary>A blade's stroke.</summary>
    Slash,
    /// <summary>Two jaws that close.</summary>
    Bite,
    /// <summary>Three claw marks.</summary>
    Claw,
    /// <summary>A blow that lands.</summary>
    Impact,
    /// <summary>Sparks.</summary>
    Spark,
    /// <summary>A flame.</summary>
    Fire,
    /// <summary>A piece of ice.</summary>
    Ice,
    /// <summary>A ball of light.</summary>
    Orb,
    /// <summary>A blade that turns.</summary>
    Blade,
    /// <summary>A rock.</summary>
    Rock,
    /// <summary>A seed.</summary>
    Seed,
    Arrow, Bone, Beam, Boomerang, Dust,
}

/// <summary>How an enemy moves while a phase plays (<see cref="AttackPhaseKind.Maneuver"/>).</summary>
public enum AttackManeuver
{
    /// <summary>Straight at Link.</summary>
    Rush,
    /// <summary>To his side.</summary>
    Flank,
    /// <summary>Away from him.</summary>
    Retreat,
    /// <summary>Around him.</summary>
    Circle,
    /// <summary>At him, faster and faster.</summary>
    SpeedBurst,
    Dodge, Feint,
}

/// <summary>How a shot flies.</summary>
public enum AttackFlight
{
    /// <summary>Straight ahead.</summary>
    Ballistic,
    /// <summary>It turns toward Link.</summary>
    Homing,
    /// <summary>It comes back to who threw it.</summary>
    Returning,
    /// <summary>From one side to the other.</summary>
    Zigzag,
    DelayedHoming,
}

public enum AttackCue { Auto, Silent, Slash, Impact, Arrow, Flame, Ice }

/// <summary>
/// An attack made of phases played one after the other: shots, strikes, rests. Given to an enemy by its type, its variant or its place
/// (<see cref="EnemyCombatSettings"/>), the same the GD Editor makes.
/// <code>
/// Game.Sprites[SpriteId.GreenSwordSoldier].Combat = new EnemyCombatSettings { Plan = EnemyAttackPlan.Preset(1), Tactic = 4 };
/// </code>
/// </summary>
public sealed class EnemyAttackPlan
{
    /// <summary>The format's version (1).</summary>
    public int Version { get; set; } = 1;
    /// <summary>Its name.</summary>
    public string Name { get; set; } = "Enemy attack plan";
    /// <summary>How many times it is played; 0: again and again.</summary>
    public int Loops { get; set; } = 0;
    /// <summary>The enemy stops its own moves while it is played.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)] public bool ControlsActor { get; set; } = true;
    /// <summary>How near Link must be, in pixels; 0: anywhere.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)] public int Range { get; set; } = 320;
    /// <summary>
    /// Its attacks reach Link on the ground however high the enemy is: one that flies or jumps. False, as before: while it is more than 12 pixels
    /// up, its strikes and its own shots do not touch him.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool ReachesGround { get; set; }
    /// <summary>Its phases, in order (1 to 32).</summary>
    public List<EnemyAttackPhase> Phases { get; set; } = new();
    /// <summary>The plans several enemies share, by their name (<see cref="EnemyCombatSettings.PatternId"/>).</summary>
    public static IDictionary<string, EnemyAttackPlan> Shared => Modding.EnemyCombatLibrary.Patterns;

    private static readonly JsonSerializerOptions Json = new() { Converters = { new JsonStringEnumConverter() } };
    /// <summary>As text, as the editor keeps it.</summary>
    public string ToJson() => JsonSerializer.Serialize(this, Json);
    /// <summary>Another one, the same.</summary>
    public EnemyAttackPlan Copy() => JsonSerializer.Deserialize<EnemyAttackPlan>(ToJson(), Json);

    /// <summary>Reads one from its text; false, and why, when it cannot be used.</summary>
    public static bool Read(string text, out EnemyAttackPlan plan, out string problem)
    {
        plan = null; problem = null;
        try
        {
            if ((text?.Length ?? 0) > 131072) { problem = "Attack plan is too large"; return false; }
            plan = string.IsNullOrWhiteSpace(text) ? Preset(0) : JsonSerializer.Deserialize<EnemyAttackPlan>(text, Json);
            problem = plan?.Problem() ?? (plan == null ? "Attack plan is missing" : null);
        }
        catch (JsonException) { problem = "Attack plan data could not be read"; }
        return problem == null;
    }

    /// <summary>Why it cannot be used; null: it can.</summary>
    public string Problem()
    {
        if (Version != 1) return "This attack plan version is not supported";
        if (string.IsNullOrWhiteSpace(Name) || Name.Length > 100) return "Give the plan a name of 1–100 characters";
        if (Loops < 0 || Loops > 99 || Range < 0 || Range > 4096) return "Plan repeats or activation range is outside its supported range";
        if (Phases == null || Phases.Count is < 1 or > 32) return "An attack plan needs 1–32 phases";
        for (int i = 0; i < Phases.Count; i++) if (Phases[i]?.Problem() is { } why) return $"Phase {i + 1}: {why}"; else if (Phases[i] == null) return $"Phase {i + 1} is missing";

        return null;
    }

    /// <summary>The names of the ready-made ones (<see cref="Preset"/>).</summary>
    public static readonly string[] PresetNames = { "Spiral barrage", "Aimed fan & ring", "Melee combo", "Mixed boss sequence", "Guard: shield, flank, rush", "Beast: claw, bite, pounce", "Sorcerer: orbit and homing", "Duelist: feint, slash, counter", "Archer: lead and evade", "Mage: rotating gaps", "Skirmisher: dash and shoot" };
    /// <summary>A ready-made one, to start from.</summary>
    public static EnemyAttackPlan Preset(int preset)
    {
        var spiral = new EnemyAttackPhase { Name = "Spiral barrage", Formation = AttackFormation.Spiral, Count = 4, Interval = 6, Rotation = 17, Duration = 150, Speed = 26, Life = 180 };
        var fan = new EnemyAttackPhase { Name = "Aimed fan", Formation = AttackFormation.Fan, Count = 5, Arc = 70, Interval = 24, Duration = 73, Aim = AttackAim.LockAtWindup, Speed = 40 };
        var ring = new EnemyAttackPhase { Name = "Expanding ring", Formation = AttackFormation.Ring, Count = 20, Duration = 1, Speed = 24, Acceleration = 1, Color = 1, Recovery = 60 };
        var sweep = new EnemyAttackPhase { Kind = AttackPhaseKind.Melee, Name = "Sword sweep", Melee = MeleePattern.Sweep, Windup = 40, Duration = 18, Recovery = 30, Reach = 56, Arc = 130, Width = 10, Damage = 4 };
        var lunge = new EnemyAttackPhase { Kind = AttackPhaseKind.Melee, Name = "Lunge", Melee = MeleePattern.Lunge, Windup = 36, Duration = 20, Recovery = 42, Reach = 24, Travel = 72, Width = 14, Damage = 8 };
        var slam = new EnemyAttackPhase { Kind = AttackPhaseKind.Melee, Name = "Ground slam", Melee = MeleePattern.Slam, Windup = 48, Duration = 8, Recovery = 54, Reach = 52, Damage = 8 };
        var rest = new EnemyAttackPhase { Kind = AttackPhaseKind.Rest, Name = "Recovery", Windup = 0, Duration = 48, Recovery = 0 };
        var flank = new EnemyAttackPhase { Name = "Shielded flank", Kind = AttackPhaseKind.Maneuver, Maneuver = AttackManeuver.Flank, Speed = 20, SpeedVariation = 12, Shielded = true, Windup = 15, Duration = 26, Recovery = 20 };
        var rush = new EnemyAttackPhase { Name = "Rush", Kind = AttackPhaseKind.Maneuver, Maneuver = AttackManeuver.Rush, Speed = 28, SpeedVariation = 16, Windup = 18, Duration = 20, Recovery = 24 };
        var bite = new EnemyAttackPhase { Name = "Bite", Kind = AttackPhaseKind.Melee, Melee = MeleePattern.Bite, Reach = 28, Width = 18, Windup = 16, Duration = 12, Recovery = 24 };
        var claw = new EnemyAttackPhase { Name = "Claw swipe", Kind = AttackPhaseKind.Melee, Melee = MeleePattern.Claw, Reach = 32, Arc = 95, Width = 10, Windup = 18, Duration = 14, Recovery = 20 };
        var orbit = new EnemyAttackPhase { Name = "Orbiting crystals", Formation = AttackFormation.Orbit, OrbitRadius = 32, OrbitSpeed = 4, Count = 5, Art = AttackArt.Ice, Shielded = true, Windup = 24, Duration = 80, Recovery = 30, Life = 110 };
        var seeker = new EnemyAttackPhase { Name = "Seeking flame", Formation = AttackFormation.Fan, Flight = AttackFlight.Homing, Art = AttackArt.Fire, Color = 2, Speed = 22, Count = 3, Arc = 70, Windup = 25, Duration = 30, Interval = 24, Recovery = 36, Life = 110 };
        var feint = new EnemyAttackPhase { Name = "Feint step", Kind = AttackPhaseKind.Maneuver, Maneuver = AttackManeuver.Feint, Speed = 30, Windup = 6, Duration = 12, Recovery = 3 };
        var dodge = new EnemyAttackPhase { Name = "Evade", Kind = AttackPhaseKind.Maneuver, Maneuver = AttackManeuver.Dodge, Speed = 38, Windup = 3, Duration = 13, Recovery = 4 };
        var quickSlash = new EnemyAttackPhase { Name = "Quick slash", Kind = AttackPhaseKind.Melee, Melee = MeleePattern.Sweep, Reach = 28, Width = 10, Arc = 110, Aim = AttackAim.Feint, Windup = 12, Duration = 8, Recovery = 5, Damage = 4 };
        var counter = new EnemyAttackPhase { Name = "Counter thrust", Kind = AttackPhaseKind.Melee, Melee = MeleePattern.Thrust, Reach = 36, Width = 8, Aim = AttackAim.TrackPlayer, Windup = 10, Duration = 7, Recovery = 13, Damage = 4 };
        var aimedArrow = new EnemyAttackPhase { Name = "Leading arrow burst", Formation = AttackFormation.AlternatingFan, Count = 3, Arc = 32, Interval = 8, Duration = 17, Windup = 14, Recovery = 8, Aim = AttackAim.LeadPlayer, Art = AttackArt.Arrow, Speed = 52, Radius = 3 };
        var gaps = new EnemyAttackPhase { Name = "Rotating escape lanes", Formation = AttackFormation.GapRing, Count = 16, Arc = 70, Rotation = 21, Windup = 16, Duration = 48, Interval = 12, Recovery = 10, Speed = 31, Art = AttackArt.Orb };
        var cross = new EnemyAttackPhase { Name = "Crystal cross", Formation = AttackFormation.Cross, Count = 4, Rotation = 22, Windup = 12, Duration = 37, Interval = 12, Recovery = 8, Art = AttackArt.Ice, Flight = AttackFlight.DelayedHoming, TurnRate = 2 };
        var close = new EnemyAttackPhase { Name = "Close the distance", Kind = AttackPhaseKind.Maneuver, Maneuver = AttackManeuver.Rush, Speed = 42, Windup = 5, Duration = 12, Recovery = 3 };
        var shortRest = new EnemyAttackPhase { Name = "Catch breath", Kind = AttackPhaseKind.Rest, Duration = 25 };
        preset = Math.Clamp(preset, 0, PresetNames.Length-1);
        return new EnemyAttackPlan { Name = PresetNames[preset], ControlsActor = preset is 2 or 3, Phases = preset switch
        {
            1 => new() { fan, ring, rest }, 2 => new() { sweep, lunge, slam, rest }, 3 => new() { fan, sweep, spiral, lunge, rest }, 4 => new() { flank, rush, sweep, rest }, 5 => new() { claw, bite, lunge, rest }, 6 => new() { orbit, seeker, rest }, 7 => new() { feint, quickSlash, dodge, counter, shortRest }, 8 => new() { aimedArrow, dodge, aimedArrow.Copy(), shortRest }, 9 => new() { gaps, cross, shortRest }, 10 => new() { close, quickSlash, aimedArrow, dodge, shortRest }, _ => new() { spiral, rest },
        } };
    }
}

/// <summary>A phase of an <see cref="EnemyAttackPlan"/>. Times are frames, angles degrees, distances pixels.</summary>
public sealed class EnemyAttackPhase
{
    /// <summary>Its name.</summary>
    public string Name { get; set; } = "Projectile phase";
    /// <summary>What it does.</summary>
    public AttackPhaseKind Kind { get; set; }
    // Event books omit CLR defaults; explicit zero values must survive their round-trip too.
    /// <summary>The time it warns before.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)] public int Windup { get; set; } = 30;
    /// <summary>The time it lasts.</summary>
    public int Duration { get; set; } = 90;
    /// <summary>The time the enemy rests after.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)] public int Recovery { get; set; } = 30;
    /// <summary>Where it is aimed.</summary>
    public AttackAim Aim { get; set; }
    /// <summary>Its angle, or what is added to its aim.</summary>
    public int Angle { get; set; }
    /// <summary>How its shots leave.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)] public AttackFormation Formation { get; set; } = AttackFormation.Ring;
    /// <summary>The shots that leave together.</summary>
    public int Count { get; set; } = 12;
    /// <summary>The arc of a fan or of a stroke.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)] public int Arc { get; set; } = 90;
    /// <summary>What each volley turns by.</summary>
    public int Rotation { get; set; }
    /// <summary>The time between two volleys.</summary>
    public int Interval { get; set; } = 30;
    /// <summary>The shots' speed (16: a pixel a frame).</summary>
    public int Speed { get; set; } = 32;
    /// <summary>What their speed gains.</summary>
    public int Acceleration { get; set; }
    /// <summary>What they turn by.</summary>
    public int Curve { get; set; }
    /// <summary>The time they live.</summary>
    public int Life { get; set; } = 180;
    /// <summary>Their size.</summary>
    public int Radius { get; set; } = 3;
    /// <summary>The damage done (8: a heart).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)] public int Damage { get; set; } = 4;
    /// <summary>Their color (0 to 4).</summary>
    public int Color { get; set; }
    /// <summary>What is shot: -3 plain bullets, -1 a fireball, -2 a bone, else one of the game's (<see cref="ProjectileId"/>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)] public int Shot { get; set; } = -3; // -3: planned bullets, otherwise EventCombat's native projectile ids
    /// <summary>How it strikes.</summary>
    public MeleePattern Melee { get; set; }
    /// <summary>How far a strike reaches.</summary>
    public int Reach { get; set; } = 48;
    /// <summary>How wide a strike is.</summary>
    public int Width { get; set; } = 12;
    /// <summary>How far a lunge goes.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)] public int Travel { get; set; } = 64;
    /// <summary>What its shots or its strike look like.</summary>
    public AttackArt Art { get; set; }
    /// <summary>Native game sound cue on a strike or volley; Auto picks a fitting effect.</summary>
    public AttackCue Cue { get; set; }
    /// <summary>How its shots fly.</summary>
    public AttackFlight Flight { get; set; }
    /// <summary>How the enemy moves meanwhile, for a phase that is a maneuver.</summary>
    public AttackManeuver Maneuver { get; set; }
    /// <summary>A maneuver is up to this much faster than its speed, another amount each time.</summary>
    public int SpeedVariation { get; set; }
    /// <summary>Nothing hurts the enemy while this phase plays.</summary>
    public bool Shielded { get; set; }
    /// <summary>How far from the enemy its shots turn (<see cref="AttackFormation.Orbit"/>).</summary>
    public int OrbitRadius { get; set; } = 32;
    /// <summary>How fast they turn; the other way below 0.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)] public int OrbitSpeed { get; set; } = 4;
    /// <summary>
    /// It begins only once the enemy has this much of its full health left, or less (percent: 50, half of it). 0: whatever it has.
    /// Until then the plan goes on without it.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int HealthAtMost { get; set; }
    /// <summary>It begins only while the enemy has more than this much of its full health left (percent). 0: whatever it has. What a boss no longer does once hurt.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int HealthAbove { get; set; }
    /// <summary>It is switched off: kept in the plan and passed over.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool Off { get; set; }
    /// <summary>
    /// Link's mail lessens its <see cref="Damage"/>: half with the blue mail, a quarter with the red one, never under 1. False, as before: the same whatever he wears.
    /// For shots of the game's own (<see cref="Shot"/>) the game decides.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool MailHelps { get; set; }
    /// <summary>Maximum steering degrees per frame for seeking or returning shots.</summary>
    public int TurnRate { get; set; } = 6;
    /// <summary>Delay before delayed-homing starts, in frames.</summary>
    public int SeekDelay { get; set; } = 24;
    /// <summary>Amount of predicted target motion used for LeadPlayer, percent.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)] public int LeadStrength { get; set; } = 100;
    /// <summary>Launch distance ahead of the actor, in pixels (0 keeps the old center launch).</summary>
    public int LaunchOffset { get; set; }
    /// <summary>All of its time.</summary>
    [JsonIgnore] public int Frames => Kind == AttackPhaseKind.Rest ? Duration : Windup + Duration + Recovery;
    /// <summary>It may begin while the enemy has that much of its full health left (percent): <see cref="HealthAtMost"/>, <see cref="HealthAbove"/>. Never when it is <see cref="Off"/>.</summary>
    public bool CanStartAt(double health) => !Off && (HealthAtMost == 0 || health <= HealthAtMost) && (HealthAbove == 0 || health > HealthAbove);
    /// <summary>The damage it does to Link in that mail (0 green, 1 blue, 2 red).</summary>
    public int DamageIn(int mail) => !MailHelps || Damage <= 0 ? Damage : Math.Max(1, Damage >> Math.Clamp(mail, 0, 2));
    /// <summary>Another one, the same.</summary>
    public EnemyAttackPhase Copy() => (EnemyAttackPhase)MemberwiseClone();
    /// <summary>Why it cannot be used; null: it can.</summary>
    public string Problem()
    {
        if (string.IsNullOrWhiteSpace(Name) || Name.Length > 80) return "give the phase a name of 1–80 characters";
        if (!Enum.IsDefined(Kind) || !Enum.IsDefined(Aim) || !Enum.IsDefined(Formation) || !Enum.IsDefined(Melee)) return "unknown phase type, aim or formation";
        if (Windup is < 0 or > 600 || Duration is < 1 or > 1800 || Recovery is < 0 or > 600) return "timing is outside its supported range";
        if (Angle is < -360 or > 360 || Count is < 1 or > 64 || Arc is < 0 or > 360 || Rotation is < -360 or > 360 || Interval is < 1 or > 600) return "formation settings are outside their supported range";
        if (Speed is < 1 or > 127 || Acceleration is < -8 or > 8 || Curve is < -12 or > 12 || Life is < 1 or > 900 || Radius is < 1 or > 12 || Damage is < 0 or > 64 || Color is < 0 or > 4) return "bullet settings are outside their supported range";
        if (Reach is < 8 or > 160 || Width is < 2 or > 64 || Travel is < 0 or > 192) return "melee reach, width or travel is outside its supported range";
        if (Kind == AttackPhaseKind.Projectiles && Shot != -3 && !EventCombat.Shots.Any(s => s.Id == Shot)) return "choose an available projectile";
        if (!Enum.IsDefined(Cue) || !Enum.IsDefined(Art) || !Enum.IsDefined(Maneuver) || !Enum.IsDefined(Flight) || SpeedVariation is < 0 or > 126 || OrbitRadius is < 8 or > 160 || OrbitSpeed is < -20 or > 20) return "attack art, maneuver or orbit settings are outside their supported range";
        if (TurnRate is < 1 or > 24 || SeekDelay is < 0 or > 600 || LeadStrength is < 0 or > 150 || LaunchOffset is < 0 or > 48) return "steering, prediction or launch distance is outside its supported range";
        if (Kind == AttackPhaseKind.Projectiles && Formation == AttackFormation.Orbit && Shot != -3) return "Orbit uses planned pixel projectiles";
        if (Kind == AttackPhaseKind.Projectiles && Shot != -3 && Count > 16) return "native projectiles support at most 16 shots per volley; use planned bullets for dense patterns";
        if (HealthAtMost is < 0 or > 100 || HealthAbove is < 0 or > 99) return "the health it begins at is a percentage of the enemy's full health";
        if (HealthAtMost != 0 && HealthAtMost <= HealthAbove) return "it could never begin: its health \"at most\" has to be more than its health \"above\"";
        return null;
    }
}
