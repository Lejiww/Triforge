using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private sealed record ParityCase(string Name, EnemyAttackPhase Phase, int X, int Y, LinkWay Way = LinkWay.Stands, int Frames = 150, bool Ground = false, int Height = 0);

    // Every kind of attack in the game and in the planner's picture: when Link is hit, what it takes from him, and where the enemy ends up.
    private static void AttackParityTest(string folder, Action<string> log)
    {
        static EnemyAttackPhase Melee(MeleePattern m, int reach = 44) => new() { Name = m.ToString(), Kind = AttackPhaseKind.Melee, Melee = m, Reach = reach, Width = 12, Arc = 120, Travel = 48, Windup = 20, Duration = 14, Recovery = 20, Damage = 8 };
        static EnemyAttackPhase Shoot(AttackFormation f, int count = 8, AttackFlight flight = AttackFlight.Ballistic) => new() { Name = f + " " + flight, Formation = f, Count = count, Arc = 60, Windup = 16, Duration = 40, Interval = 20, Recovery = 10, Speed = 28, Life = 100, Flight = flight, Damage = 4 };
        static EnemyAttackPhase With(EnemyAttackPhase p, Action<EnemyAttackPhase> set) { set(p); return p; }
        static EnemyAttackPhase Go(AttackManeuver m) => new() { Name = m.ToString(), Kind = AttackPhaseKind.Maneuver, Maneuver = m, Windup = 6, Duration = 16, Recovery = 10, Speed = 24, SpeedVariation = 8 };
        var cases = new List<ParityCase>();
        foreach (var m in Enum.GetValues<MeleePattern>()) cases.Add(new("strike " + m, Melee(m), 34, 10));
        cases.Add(new("strike out of reach", Melee(MeleePattern.Thrust, 24), 60, 0));
        foreach (var f in Enum.GetValues<AttackFormation>())
            cases.Add(new("shots " + f, With(Shoot(f), p => { if (f == AttackFormation.Spiral) p.Rotation = 15; if (f == AttackFormation.Orbit) { p.OrbitRadius = 48; p.Duration = 60; } }), 50, 6));
        foreach (var f in Enum.GetValues<AttackFlight>()) cases.Add(new("flight " + f, With(Shoot(AttackFormation.Stream, 1, f), p => { p.Aim = AttackAim.Fixed; p.Angle = 20; p.Life = 140; }), 56, 12, Frames: 190));
        foreach (var a in Enum.GetValues<AttackAim>()) cases.Add(new("aim " + a, With(Shoot(AttackFormation.Stream, 1), p => { p.Aim = a; p.Duration = 1; p.Speed = 40; }), 60, 0, LinkWay.Runs, 110));
        cases.Add(new("launch ahead, speeds up, curves", With(Shoot(AttackFormation.Fan, 3), p => { p.LaunchOffset = 16; p.Acceleration = 1; p.Curve = 1; p.Speed = 16; }), 70, -10));
        foreach (var m in Enum.GetValues<AttackManeuver>()) cases.Add(new("move " + m, Go(m), m == AttackManeuver.Retreat ? -60 : 60, m == AttackManeuver.Retreat ? -20 : 20, Frames: 34));
        cases.Add(new("high up, as before", Melee(MeleePattern.Slam), 30, 14, Height: 24));
        cases.Add(new("high up, reaches the ground", Melee(MeleePattern.Slam), 30, 14, Ground: true, Height: 24));

        var play = GameEngine.Run(() => PlayParity(cases)); Pump(play);
        var lines = new List<string> { "case | game: first hit, hits, damage, enemy moved | picture: the same" };
        int good = 0;
        foreach (var (c, game) in cases.Zip(play.Result))
        {
            var picture = ParityPicture(c, game.Start);
            bool close = Math.Abs(game.First - picture.First) <= 1 && game.Hits == picture.Hits && game.Damage == picture.Damage && Math.Abs(game.Dx - picture.Dx) <= 2 && Math.Abs(game.Dy - picture.Dy) <= 2;
            lines.Add($"{(close ? "same" : "DIFFERENT")} | {c.Name} | {game.First}, {game.Hits}, {game.Damage}, {game.Dx},{game.Dy} | {picture.First}, {picture.Hits}, {picture.Damage}, {picture.Dx},{picture.Dy}");
            if (close) good++;
        }
        File.WriteAllLines(Path.Combine(folder, "parity.txt"), lines);
        foreach (string line in lines.Where(l => l.StartsWith("DIFFERENT"))) log("FAIL " + line);
        if (good != cases.Count) throw new InvalidOperationException($"Attack parity: {cases.Count - good} of {cases.Count} differ between the picture and the game (parity.txt)");
        log($"PASS Attack parity: {good} kinds of attack are the same in the picture and in the game: first hit, hits, damage, movement");
    }

    private readonly record struct ParityResult(int First, int Hits, int Damage, int Dx, int Dy, (double X, double Y) Start);

    private static EnemyAttackPlan ParityPlan(ParityCase c) => new() { Name = "Parity", Loops = 1, Range = 0, ControlsActor = true, ReachesGround = c.Ground, Phases = new() { c.Phase } };

    private static ParityResult ParityPicture(ParityCase c, (double X, double Y) from)
    {
        var r = new AttackRehearsal(ParityPlan(c), c.X, c.Y, c.Way); int first = 0;
        bool above = c.Height > 12 && !c.Ground;
        for (int i = 1; i <= c.Frames; i++) { r.Tick(); if (r.Hits > 0 && first == 0) first = i; }
        return above ? new(0, 0, 0, 0, 0, from) : new(first, r.Hits, r.Damage, (int)Math.Round(r.EnemyX), (int)Math.Round(r.EnemyY), from);
    }

    private static List<ParityResult> PlayParity(List<ParityCase> cases)
    {
        var results = new List<ParityResult>();
        var runner = MapEventRunner.Instance; var snapshot = ZeldaRtl.CaptureState();
        void Frame(int count = 1)
        {
            for (int i = 0; i < count; i++)
            {
                GraphicsRegistry.Instance.BeginFrame(); ZeldaRtl.RunFrame((int)runner.Filter(Buttons.None, Buttons.None));
                runner.AfterFrame(); TextRegistry.Instance.AfterFrame(); GraphicsRegistry.Instance.SortForDrawing();
            }
        }
        try
        {
            runner.Use(new EventBook()); sram_progress_indicator = 2;
            Game.World.ModWorlds.Warp(null, 0x2c, 13, 24);
            for (int i = 0; i < 400 && !(main_module_index == 9 && submodule_index == 0 && i > 30); i++) Frame();
            link_player_handler_state = 0; link_armor = 0; Game.Link.MaxHealth = Game.Link.Health = 160;
            foreach (var s in Game.Actors.Sprites.ToArray()) s.Remove(); Frame(2);
            var controller = new EventPage { Trigger = EventTrigger.Call };
            foreach (var c in cases)
            {
                runner.Use(new EventBook { Events =
                {
                    new() { Id = 1, Name = "Attack controller", Map = "area:2C", Pages = new() { controller } },
                    new() { Id = 2, Name = "Plan enemy", Map = "area:2C", X = 17, Y = 24, Pages = new() { new() { Trigger = EventTrigger.Call, Sprite = (int)EnemyId.GreenSwordSoldier, GameBehavior = true } } },
                } }); Frame(12);
                var actor = runner.LookOf(2); var start = actor.Center;
                // where Link walks is asked of the planner's Link, so both fights have the same one
                var walk = new AttackRehearsal(ParityPlan(c), c.X, c.Y, c.Way);
                void Place() { Game.Link.X = start.X + (int)Math.Round(walk.LinkX) - 8; Game.Link.Y = start.Y + (int)Math.Round(walk.LinkY) - 16; }
                Place(); countdown_for_blink = 0; link_give_damage = 0; link_disable_sprite_damage = 0; Game.Link.Health = 160;
                actor.Facing = AttackRehearsal.Direction(c.X, c.Y); actor.Invincible = true;
                controller.Commands = new() { new("enemyplan", ParityPlan(c).ToJson(), 2, 0) };
                if (runner.StartEvent(1) is { } why) throw new InvalidOperationException(why);
                int frame = 0, first = 0, hits = 0, health = 160;
                for (int wait = 0; runner.TestAttackPlan(actor) == null && wait < 8; wait++) { actor.Z = c.Height; Frame(); }
                int endX = actor.Center.X, endY = actor.Center.Y + actor.Z; int over = 0;   // (what it takes is taken the frame after, and the plan may be over by then)
                while (frame < c.Frames)
                {
                    walk.Tick(); Place(); actor.Z = c.Height; Frame(); frame++;
                    if ((over == 0 || frame <= over + 1) && Game.Link.Health < health) { hits++; if (first == 0) first = frame; health = Game.Link.Health; }
                    if (over == 0) { (endX, endY) = (actor.Center.X, actor.Center.Y + actor.Z); if (runner.TestAttackPlan(actor) == null) over = frame; }
                }
                results.Add(new(first, hits, 160 - health, endX - start.X, endY - start.Y, start));
                actor.Remove(); Frame(2);
            }
        }
        finally { runner.Use(new EventBook()); ZeldaRtl.RestoreState(snapshot); }
        return results;
    }
}
