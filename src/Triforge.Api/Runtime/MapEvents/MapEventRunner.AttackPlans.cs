using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;

namespace Triforge.Modding;

internal sealed partial class MapEventRunner
{
    private readonly Dictionary<Api.Sprite, EnemyPlanSession> _enemyPlans = new();
    private static readonly Dictionary<uint[],ModImage> PlanArt = new();

    private sealed class EnemyPlanSession : Behavior
    {
        public readonly MapEventRunner Runner;
        public readonly Api.Sprite Actor;
        public readonly EnemyAttackSimulation Simulation;
        public readonly string Map;
        public readonly int Floor;
        public readonly IBehavior Previous, PreviousActive;
        public readonly ILook PreviousLook, OwnLook;
        public readonly Dictionary<EnemyAttackSimulation.Bullet, Api.Sprite> Native = new();
        public bool CanStep;
        public int LastCue = -100;
        public readonly EnemyWalkPresentation ManeuverWalk;
        public bool ManeuverWalking;
        private bool _shield, _previousShield;
        public void Shield(bool enabled)
        {
            if (enabled == _shield || !Actor.Exists) return;
            if (enabled) { _previousShield = Actor.Invincible; Actor.Invincible = true; }
            else Actor.Invincible = _previousShield;
            _shield = enabled;
        }
        public double PartX, PartY;
        public EnemyPlanSession(MapEventRunner runner, Api.Sprite actor, EnemyAttackPlan plan)
        {
            Runner = runner; Actor = actor; Simulation = new(plan); Map = runner._map; Floor = actor.Floor;
            Previous = actor.Behavior; PreviousActive = actor.ActiveBehavior ?? Behaviors.Original;
            PreviousLook = actor.Look;
            if(plan.Phases.Any(p=>p.Kind==AttackPhaseKind.Maneuver || p.Kind==AttackPhaseKind.Melee && p.Melee==MeleePattern.Lunge))
                ManeuverWalk=new EnemyWalkPresentation(actor);
            if (plan.ControlsActor && actor.ActiveLook == null) actor.Look = OwnLook = new EnemySkinLook(actor.GameType);
        }
        public override void Start(Actor actor) { if (!Simulation.Plan.ControlsActor) PreviousActive.Start(actor); }
        public override void Update(Actor actor)
        {
            bool inRange = PlanInRange(this, PlanTarget(Actor));
            Shield(inRange && Simulation.Shielded);
            if (Simulation.Plan.ControlsActor)
            {
                Actor.VelocityX = Actor.VelocityY = 0;
                Actor.CheckHitByLink();
            }
            else PreviousActive.Update(actor);
            CanStep = Actor.IsAlive;
        }
        public override void Stop(Actor actor)
        {
            Shield(false);
            if (!Simulation.Plan.ControlsActor) PreviousActive.Stop(actor);
            Runner.StopEnemyPlan(Actor, false);
        }
        public override void Damaged(Actor actor, int amount) { if (!Simulation.Plan.ControlsActor) PreviousActive.Damaged(actor, amount); }
        public override void Died(Actor actor) => Runner.StopEnemyPlan(Actor);
    }

    private void StartEnemyPlan(Api.Sprite actor, EnemyAttackPlan plan)
    {
        StopEnemyPlan(actor);
        // The latest scripted attack replaces the previous one; keep its movement to return to afterwards.
        var control = ControlEnemy(actor);
        control.Shooting = null;
        ApplyControl(actor, control);
        StopEnemyAnimation(actor);
        var session = new EnemyPlanSession(this, actor, plan);
        _enemyPlans[actor] = session;
        actor.Behavior = session;
    }

    private void StopEnemyPlan(Api.Sprite actor, bool restore = true)
    {
        if (!_enemyPlans.Remove(actor, out var session)) return;
        session.Shield(false);
        session.Simulation.Bullets.Clear();
        foreach (var shot in session.Native.Values) if (shot.Exists) shot.Remove();
        session.Native.Clear();
        if (!actor.Exists) return;
        if (restore && actor.Behavior == session) actor.Behavior = session.Previous;
        if (session.OwnLook != null)
        {
            if (_enemyAnimations.Any(a => a.Actor == actor && a.Previous == session.OwnLook)) StopEnemyAnimation(actor);
            if (actor.Look == session.OwnLook) actor.Look = session.PreviousLook;
        }
    }

    private bool PlanOwns(Api.Sprite actor) => _enemyPlans.TryGetValue(actor, out var plan) && actor.Behavior == plan;
    private void ResetEnemyPlans() { foreach (var actor in _enemyPlans.Keys.ToArray()) StopEnemyPlan(actor); }

    private void AttackPlanFrame()
    {
        foreach (var session in _enemyPlans.Values.ToArray())
        {
            var actor = session.Actor;
            if (!actor.IsAlive || session.Map != _map || actor.Floor != session.Floor || actor.Behavior != session)
            { StopEnemyPlan(actor); continue; }
            var sim = session.Simulation;
            if (Game.World.IsPlaying && !Game.Actors.AreHeld)
            {
                var (x, y) = actor.Center; var target = PlanTarget(actor);
                int px = target.X + 8, py = target.Y + 16;
                bool inRange = PlanInRange(session, target);
                bool runPhase = session.CanStep && inRange;
                session.CanStep = false;
                double facing = actor.Facing switch { Facing.Up => -90, Facing.Down => 90, Facing.Left => 180, _ => 0 };
                sim.Advance(x, y, px, py, facing, runPhase, sim.AsksHealth ? HealthPercent(actor) : 100);
                session.Shield(runPhase && sim.Shielded);
                if(runPhase && !sim.SequenceDone && sim.Current.Cue!=AttackCue.Silent && sim.Frame-session.LastCue>=6
                    && (sim.Current.Kind==AttackPhaseKind.Melee && sim.JustActivated || sim.Emitted.Any(b=>!b.Native)))
                {
                    var p=sim.Current;
                    SoundEffect effect=p.Cue switch {
                        AttackCue.Slash=>SoundEffect.SwordSwing1, AttackCue.Impact=>SoundEffect.HammerPound,
                        AttackCue.Arrow=>SoundEffect.ArrowShoot, AttackCue.Flame=>SoundEffect.FireRod, AttackCue.Ice=>SoundEffect.IceRod,
                        _=>p.Kind==AttackPhaseKind.Melee ? p.Melee==MeleePattern.Slam?SoundEffect.HammerPound:p.Melee==MeleePattern.Bite?SoundEffect.Thud:SoundEffect.SwordSwing1
                            : p.Art==AttackArt.Fire?SoundEffect.FireRod:p.Art==AttackArt.Ice?SoundEffect.IceRod:SoundEffect.ArrowShoot,
                    };
                    Game.Sound.PlayEffect(effect);
                    session.LastCue=sim.Frame;
                }
                session.ManeuverWalking = runPhase && (sim.MoveX!=0 || sim.MoveY!=0) && session.ManeuverWalk!=null;
                if (runPhase && (sim.Plan.ControlsActor || sim.MoveX != 0 || sim.MoveY != 0))
                {
                    // Projectile aim belongs to the shot; do not spin the enemy through four poses
                    // every time tracking or a spiral crosses a cardinal boundary.
                    if (sim.Plan.ControlsActor && !sim.SequenceDone && !sim.Waiting && sim.Current.Kind == AttackPhaseKind.Melee)
                        actor.Facing = Math.Abs(Math.Cos(sim.Angle * Math.PI / 180)) >= Math.Abs(Math.Sin(sim.Angle * Math.PI / 180))
                            ? Math.Cos(sim.Angle * Math.PI / 180) >= 0 ? Facing.Right : Facing.Left
                            : Math.Sin(sim.Angle * Math.PI / 180) >= 0 ? Facing.Down : Facing.Up;
                    session.PartX += sim.MoveX; session.PartY += sim.MoveY;
                    int dx = (int)session.PartX, dy = (int)session.PartY;
                    session.PartX -= dx; session.PartY -= dy;
                    int bx=actor.X,by=actor.Y;var parts=EnemyWalkPresentation.PartsOf(actor);
                    if (dx != 0 || dy != 0) actor.Push(dx, dy, intoPits: false);
                    if(session.ManeuverWalking)session.ManeuverWalk.Observe(actor,bx,by,parts);
                    var center = actor.Center; sim.AlignOrigin(center.X, center.Y);
                }
                int room = Math.Max(0, 2048 - _enemyPlans.Values.Sum(p => p.Simulation.Bullets.Count) + sim.Emitted.Count);
                foreach (var bullet in sim.Emitted)
                {
                    if (room-- <= 0) { sim.Bullets.Remove(bullet); continue; }
                    if (!bullet.Native) continue;
                    // Native shots retain the original projectile's behavior; only its launch vector is authored.
                    var shot = CombatShot(bullet.Source.Shot);
                    var made = shot.Type.Spawn((int)bullet.X - 8, (int)bullet.Y - 8, s =>
                    {
                        s.Floor = session.Floor;
                        if (actor.Exists) ZeldaGame.SpriteMakers.Set(s.Slot, actor.Slot);
                        shot.MakeReady(s);
                        double a = bullet.Angle * Math.PI / 180;
                        s.VelocityX = (int)Math.Round(Math.Cos(a) * bullet.Source.Speed);
                        s.VelocityY = (int)Math.Round(Math.Sin(a) * bullet.Source.Speed);
                        s.FaceMovement();
                    });
                    if (made == null) sim.Bullets.Remove(bullet); else session.Native[bullet] = made;
                }
                foreach (var (bullet, shot) in session.Native.ToArray())
                    if (!shot.Exists || !sim.Bullets.Contains(bullet))
                    { if (shot.Exists) shot.Remove(); sim.Bullets.Remove(bullet); session.Native.Remove(bullet); }
                if (Game.Players.Links.Count < 2) PlanHits(session, runPhase, 0);
                else
                    for (int i = 0; i < Game.Players.Links.Count; i++)
                        if (Game.Players.Links[i] is { IsDown: false } player) { int who = i; player.Do(_ => PlanHits(session, runPhase, who)); }
                if (sim.SequenceDone && sim.Bullets.Count == 0) { StopEnemyPlan(actor); continue; }
            }
            if (session.Floor == Game.Link.Floor) DrawAttackPlan(session);
        }
    }

    // What an enemy has left of its full health, in percent (the most it has had).
    private static double HealthPercent(Api.Sprite actor) => actor.MaxHealth is > 0 and var most ? actor.Health * 100.0 / most : 100;

    // The one it fights: Link; with several players the nearest who stands, as the game's own enemies choose.
    private static LinkPlayer PlanTarget(Api.Sprite actor) => Game.Players.Nearest(actor.X + 8, actor.Y + 8);
    private static bool PlanInRange(EnemyPlanSession session, LinkPlayer target) => session.Floor == target.Floor
        && (session.Simulation.Plan.Range == 0 || session.Actor.DistanceTo(target.X, target.Y) <= session.Simulation.Plan.Range);

    // Who is in the way of its shots or its strike: Game.Link, one of the players.
    private static void PlanHits(EnemyPlanSession session, bool strikes, int player)
    {
        var sim = session.Simulation;
        if (session.Floor != Game.Link.Floor || !sim.Plan.ReachesGround && Math.Abs(Game.Link.Z - session.Actor.Z) > 12) return;
        foreach (var b in sim.Bullets.Where(b => !b.Native).ToArray())
        {
            if (!EnemyAttackSimulation.SegmentTouches(b.PreviousX, b.PreviousY, b.X, b.Y, b.Source.Radius, Game.Link.HitBox)) continue;
            PlanHurt(b.Source); sim.Bullets.Remove(b);
        }
        if (strikes && sim.MeleeTouches(Game.Link.HitBox, player) && PlanHurt(sim.Current)) sim.MeleeHit(player);
    }

    private static bool PlanHurt(EnemyAttackPhase attack)
    {
        int damage = attack.DamageIn(Game.Memory.link_armor);
        if (damage <= 0 || !Game.Link.IsAlive || Game.Link.Blinking > 0 || Game.Memory.link_disable_sprite_damage != 0 || Game.Memory.link_give_damage != 0) return false;
        Game.Link.Damage(damage);
        return true;
    }

    private static void DrawAttackPlan(EnemyPlanSession session)
    {
        // (its places are on the picture already: an actor's middle is raised by its height)
        foreach (var stamp in AttackPixelArt.Sprites(session.Simulation))
        {
            var pixels = AttackPixelArt.Pixels(stamp);
            if (!PlanArt.TryGetValue(pixels, out var image))
                PlanArt[pixels] = image = new ModImage(AttackPixelArt.Size, AttackPixelArt.Size, pixels);
            Game.Graphics.DrawWorld(image, 0, Math.Round(stamp.X)-8, Math.Round(stamp.Y)-8,
                new PictureStyle { Scale = stamp.Scale, Priority = 2, InFront = true, Blended = true });
        }
    }

    internal (int Plans, int Bullets, int Emitted, int Phase)? TestAttackPlan(Api.Sprite actor) => _enemyPlans.TryGetValue(actor, out var p)
        ? (_enemyPlans.Count, p.Simulation.Bullets.Count, p.Simulation.TotalEmitted, p.Simulation.PhaseIndex) : null;
}
