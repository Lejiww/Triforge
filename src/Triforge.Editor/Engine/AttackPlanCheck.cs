using Triforge.Api;

namespace Triforge.Editor.Engine;

/// <summary>Something in a plan worth knowing, in plain words: what it is about, and how to put it right.</summary>
internal sealed record AttackNote(string Text, int Phase = -1, bool Serious = true, string FixLabel = null, Action<EnemyAttackPlan> Fix = null);

/// <summary>What is known about the enemy a plan is for (unknown: 0, null).</summary>
internal sealed record AttackOwner(int Health = 0, int Type = -1, string Name = null, bool Waits = false);

/// <summary>A fight of a minute against a plan, counted.</summary>
internal sealed record AttackMinute(LinkWay Way, int Mail, int Hits, int Damage, double LastsSeconds, int MissingShots);

/// <summary>
/// Tries a plan without the game and says what a player would meet: an attack nobody can dodge, one that touches nobody, a stage that never
/// begins. Only what is sure, or what came out of trying it (<see cref="AttackRehearsal"/>).
/// </summary>
internal static class AttackPlanCheck
{
    internal static string Seconds(double frames) { double s = frames / 60; return s < 9.95 ? $"{s:0.##} s" : $"{s:0} s"; }
    internal static string Tiles(double pixels) { double t = pixels / 16; return $"{t:0.##} {(Math.Abs(t - 1) < .001 ? "tile" : "tiles")}"; }
    internal static string Hearts(double eighths)
    {
        double h = eighths / 8; int whole = (int)h; double part = h - whole;
        string small = part switch { 0 => "", .125 => "⅛", .25 => "¼", .375 => "⅜", .5 => "½", .625 => "⅝", .75 => "¾", .875 => "⅞", _ => "" };
        string n = whole == 0 && small != "" ? small : whole + small;
        return $"{n} {(h is > 0 and <= 1 ? "heart" : "hearts")}";
    }

    /// <summary>Enemies of the game that are high up while they move: what they do passes over Link, unless the plan reaches the ground.</summary>
    internal static readonly HashSet<SpriteId> Flyers = new() { SpriteId.Raven, SpriteId.Vulture, SpriteId.Octoballoon, SpriteId.Poe, SpriteId.Mothula, SpriteId.Gibo, SpriteId.Arrghus, SpriteId.BlueZirro, SpriteId.GreenZirro };

    /// <summary>How far a shot of it gets before it is gone, in pixels, flying straight.</summary>
    internal static double Flies(EnemyAttackPhase p)
    {
        if (p.Formation == AttackFormation.Orbit) return p.OrbitRadius;
        if (p.Shot != -3) return double.PositiveInfinity;
        double speed = p.Speed / 16.0, far = p.LaunchOffset;
        for (int i = 0; i < p.Life; i++) { speed = Math.Clamp(speed + p.Acceleration / 16.0, 0, 8); far += speed; }
        return p.Flight == AttackFlight.Returning ? far / 2 : far;
    }

    /// <summary>How far it can hurt, from the enemy's middle to Link's body.</summary>
    internal static double Hurts(EnemyAttackPhase p) => p.Kind switch
    {
        AttackPhaseKind.Melee => p.Reach + (p.Melee == MeleePattern.Slam ? 0 : p.Width / 2.0) + (p.Melee == MeleePattern.Lunge ? p.Travel : 0) + 8,
        AttackPhaseKind.Projectiles => Flies(p) + p.Radius + 8,
        _ => 0,
    };

    private static bool Strikes(EnemyAttackPhase p) => p.Kind is AttackPhaseKind.Melee or AttackPhaseKind.Projectiles;

    internal static EnemyAttackPlan Alone(EnemyAttackPlan plan, EnemyAttackPhase p)
    {
        var one = p.Copy(); one.HealthAtMost = one.HealthAbove = 0; one.Off = false;
        return new EnemyAttackPlan { Name = "One", Loops = 1, ControlsActor = plan.ControlsActor, Range = 0, Phases = new() { one } };
    }

    // one attack once, Link there; the frames it takes are its own and the time its shots are in the air
    private static AttackRehearsal Once(EnemyAttackPlan plan, EnemyAttackPhase p, double x, double y, LinkWay way)
    {
        var r = new AttackRehearsal(Alone(plan, p), x, y, way);
        for (int i = 0; i < p.Frames + Math.Min(p.Life, 300) && !r.Done; i++) { r.Tick(); if (r.Hits > 0) break; }
        return r;
    }

    internal static List<AttackNote> Notes(EnemyAttackPlan plan, AttackOwner owner = null, Func<bool> stop = null)
    {
        owner ??= new AttackOwner();
        var notes = new List<AttackNote>();
        if (plan.Problem() is { } wrong) { notes.Add(new(wrong)); return notes; }
        var on = plan.Phases.Where(p => !p.Off).ToList();
        string Name(EnemyAttackPhase p) => "“" + p.Name + "”";
        if (on.Count == 0) { notes.Add(new("Every attack is switched off: this enemy does nothing.")); return notes; }
        if (!on.Any(Strikes)) notes.Add(new("No attack in this plan can hurt Link: it only moves and rests.", Serious: false));
        if (owner.Waits && plan.Loops == 0)
            notes.Add(new("The event waits for a plan that never ends. Say how often it is played.", FixLabel: "Play it once", Fix: p => p.Loops = 1));
        if (plan.Range is > 0 and < 24) notes.Add(new($"It begins only when Link is within {Tiles(plan.Range)}: he would have to stand in the enemy.", FixLabel: "20 tiles", Fix: p => p.Range = 320));
        if (!plan.ReachesGround && owner.Type >= 0 && Flyers.Contains((SpriteId)owner.Type) && on.Any(Strikes))
            notes.Add(new("This enemy flies. While it is up there, its strikes and shots pass over Link.", FixLabel: "Reach the ground", Fix: p => p.ReachesGround = true));

        // the stages
        var stages = AttackStages.Of(plan);
        for (int i = 0; i < stages.Count; i++)
        {
            var stage = stages[i];
            string which = stages.Count == 1 ? "The plan" : $"Stage {i + 1}";
            var played = AttackStages.In(plan, stage).Where(n => !plan.Phases[n].Off).ToList();
            if (played.Count == 0)
                notes.Add(new($"{which} has no attack: {stage.Words} the enemy {(plan.ControlsActor ? "stands still" : "only moves as the game made it")}."));
            if (stages.Count > 1 && owner.Health is > 0 and < 255 && !Enumerable.Range(1, owner.Health).Any(h => h * 100.0 / owner.Health <= stage.To && h * 100.0 / owner.Health > stage.Above))
                notes.Add(new($"{which} never begins: {(owner.Name == null ? "this enemy" : owner.Name)} has only {owner.Health} health, and no blow leaves it between {stage.To} and {stage.Above} %.", played.Count > 0 ? played[0] : -1));
        }

        int longest = on.Where(p => p.Kind == AttackPhaseKind.Melee).Select(p => (int)Hurts(p)).DefaultIfEmpty(0).Max();
        if (longest > 0 && on.Where(Strikes).All(p => p.Kind == AttackPhaseKind.Melee) && !on.Any(p => p.Kind == AttackPhaseKind.Maneuver) && plan.ControlsActor && (plan.Range == 0 || plan.Range > longest * 2))
            notes.Add(new($"It strikes at the air while Link is far away: its longest reach is {Tiles(longest - 8)}, and it begins {(plan.Range == 0 ? "at any distance" : $"from {Tiles(plan.Range)}")}.", Serious: false,
                FixLabel: $"Begin within {Tiles(Math.Ceiling((longest + 24) / 16.0) * 16)}", Fix: p => p.Range = (int)Math.Ceiling((longest + 24) / 16.0) * 16));

        // each attack by itself
        for (int i = 0; i < plan.Phases.Count; i++)
        {
            if (stop?.Invoke() == true) return null;
            var p = plan.Phases[i]; int at = i;
            if (p.Off || !Strikes(p)) continue;
            bool own = p.Shot == -3 || p.Kind == AttackPhaseKind.Melee;
            void Set(EnemyAttackPlan q, Action<EnemyAttackPhase> set) => set(q.Phases[at]);
            if (own && p.Damage == 0) { notes.Add(new($"{Name(p)} touches Link but takes nothing from him: its damage is 0.", i, FixLabel: "Half a heart", Fix: q => Set(q, a => a.Damage = 4))); continue; }
            if (!own && !AttackRehearsal.Known.ContainsKey(p.Shot))
            {
                if (p.Count * ((p.Duration - 1) / p.Interval + 1) > 8) notes.Add(ManyShots(p, i));
                continue;
            }
            // the time from the first sign of it to the first moment it can hurt, Link two tiles away
            double start = p.Kind == AttackPhaseKind.Melee || p.Formation == AttackFormation.Orbit ? 0 : Math.Max(0, 32 - p.LaunchOffset - p.Radius - 8) / Math.Max(1, p.Speed / 16.0);
            if (p.Windup + start < 10)
                notes.Add(new($"{Name(p)} gives {Seconds(p.Windup + start)} of warning: nobody is that quick.", i, FixLabel: "Warn for 0.4 s", Fix: q => Set(q, a => a.Windup = 24)));
            if (!own && p.Count * ((p.Duration - 1) / p.Interval + 1) > 8) notes.Add(ManyShots(p, i));

            double reach = Hurts(p), near = p.Kind == AttackPhaseKind.Melee ? Math.Clamp(p.Reach * .7, 20, 64) : Math.Clamp(reach * .7, 24, 64);
            int standing = 0, close = 0, dodged = 0;
            for (int a = 0; a < 16; a++)
            {
                double t = a * Math.PI / 8 + .07;
                if (Once(plan, p, Math.Cos(t) * near, Math.Sin(t) * near, LinkWay.Stands).Hits > 0) standing++;
                if (standing == 0 && a % 2 == 0 && Once(plan, p, Math.Cos(t) * 24, Math.Sin(t) * 24, LinkWay.Stands).Hits > 0) close++;
            }
            if (standing == 0)
            {
                if (p.Kind == AttackPhaseKind.Projectiles && p.Formation == AttackFormation.GapRing && p.Aim is not (AttackAim.Fixed or AttackAim.Facing))
                    notes.Add(new($"{Name(p)} never hits Link while he stands still: the gap is always where he is.", i, Serious: false, FixLabel: "Turn the gap away", Fix: q => Set(q, a => a.Angle = 90)));
                else if (reach < 32) notes.Add(new($"{Name(p)} is gone after {Tiles(reach - 8)}: it does not get to Link.", i));
                else if (close == 0) notes.Add(new($"{Name(p)} touches nobody, wherever Link stands{(Math.Abs(p.Angle) > 45 ? $": it is turned {Math.Abs(p.Angle)}° away from him" : "")}.", i,
                    FixLabel: Math.Abs(p.Angle) > 45 ? "Aim straight" : null, Fix: Math.Abs(p.Angle) > 45 ? q => Set(q, a => a.Angle = 0) : null));
                continue;
            }
            if (p.Kind == AttackPhaseKind.Projectiles && p.Formation != AttackFormation.Orbit && reach < 72 && (plan.Range == 0 || plan.Range > reach * 1.5))
                notes.Add(new($"{Name(p)} is gone after {Tiles(reach - 8)}, and the enemy begins it {(plan.Range == 0 ? "at any distance" : $"from {Tiles(plan.Range)}")}.", i, Serious: false,
                    FixLabel: "Fly farther", Fix: q => Set(q, a => a.Life = Math.Clamp(a.Life * 2, 60, 900))));
            if (standing == 16)
            {
                for (int a = 0; a < 8; a++)
                {
                    double t = a * Math.PI / 4 + .07;
                    if (Once(plan, p, Math.Cos(t) * near, Math.Sin(t) * near, LinkWay.Dodges).Hits == 0) { dodged++; break; }
                }
                if (dodged == 0)
                    notes.Add(new($"{Name(p)} hits Link every time, even when he walks out of its way.", i, FixLabel: p.Windup < 40 ? "Warn longer" : null, Fix: p.Windup < 40 ? q => Set(q, a => a.Windup = Math.Min(600, a.Windup + 20)) : null));
            }
            if (p.Windup == 0 && p.Cue == AttackCue.Silent) notes.Add(new($"{Name(p)} comes without a sign and without a sound.", i, Serious: false, FixLabel: "Give it a sound", Fix: q => Set(q, a => a.Cue = AttackCue.Auto)));
        }
        return notes;
    }

    private static AttackNote ManyShots(EnemyAttackPhase p, int i) => new($"“{p.Name}” shoots {p.Count * ((p.Duration - 1) / p.Interval + 1)} of the game's own shots. The game holds 16 creatures and shots at a time: some will be missing. Triforge's shots have no such limit.", i, Serious: false);

    /// <summary>A minute of it: the enemy's health goes down evenly, Link does as he is told.</summary>
    internal static AttackMinute Minute(EnemyAttackPlan plan, LinkWay way, int mail, double x, double y, Func<bool> stop = null)
    {
        var r = new AttackRehearsal(plan, x, y, way) { Mail = mail };
        double lasts = 0; int gone = 0;
        for (int i = 0; i < 3600; i++)
        {
            if ((i & 63) == 0 && stop?.Invoke() == true) return null;
            r.Health = 100 - i / 36.0;
            r.Tick();
            if (lasts == 0 && r.Damage >= 24) lasts = (i + 1) / 60.0;
            gone = r.Sim.Dropped;
        }
        return new AttackMinute(way, mail, r.Hits, r.Damage, lasts, gone);
    }
}
