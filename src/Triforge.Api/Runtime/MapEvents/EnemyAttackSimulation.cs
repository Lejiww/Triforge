using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

/// <summary>Shared attack clock and geometry for game execution and the editor's interactive rehearsal.</summary>
internal sealed class EnemyAttackSimulation
{
    public const int BulletLimit = 512;
    public sealed class Bullet
    {
        public double X, Y, PreviousX, PreviousY, Angle, Speed;
        public int Age;
        public EnemyAttackPhase Source;
        public bool Native => Source.Shot != -3;
        public bool Orbit => Source.Formation == AttackFormation.Orbit;
    }
    public EnemyAttackPlan Plan { get; }
    public List<Bullet> Bullets { get; } = new();
    public List<Bullet> Emitted { get; } = new();
    public int PhaseIndex { get; private set; }
    public int PhaseFrame { get; private set; }
    public int Cycle { get; private set; }
    public int Frame { get; private set; }
    public int Dropped { get; private set; }
    public int TotalEmitted { get; private set; }
    public bool SequenceDone { get; private set; }
    /// <summary>No phase may begin at the enemy's health: it does nothing until one may.</summary>
    public bool Waiting { get; private set; }
    /// <summary>One of its phases asks for the enemy's health.</summary>
    public bool AsksHealth { get; }
    public double X { get; private set; }
    public double Y { get; private set; }
    public double Angle { get; private set; }
    public double MoveX { get; private set; }
    public double MoveY { get; private set; }
    public bool Shielded => !SequenceDone && Current.Shielded && Active;
    private int _maneuverSpeed;
    public bool Telegraph => !SequenceDone && !Waiting && Current.Kind != AttackPhaseKind.Rest && _visualFrame < Current.Windup;
    /// <summary>Its first active frame: the sound and the flash of it.</summary>
    public bool JustActivated => Active && _visualFrame == Current.Windup;
    public bool Active => !SequenceDone && !Waiting && Current.Kind != AttackPhaseKind.Rest && _visualFrame >= Current.Windup && _visualFrame < Current.Windup + Current.Duration;
    public double ActivePart => Math.Clamp((_visualFrame - Current.Windup) / (double)Math.Max(1, Current.Duration - 1), 0, 1);
    public EnemyAttackPhase Current => Plan.Phases[PhaseIndex];
    private bool _started, _played;
    private int _meleeHit;   // (the players it has hit, a bit each)
    private int _volley, _visualFrame;
    private double _locked, _feintAim;
    private int _side;
    private readonly TargetTrack _track = new();
    private readonly AimPoint _target = new(), _origin = new();
    private sealed class AimPoint : IPlaced { public int X { get; set; } public int Y { get; set; } public int Z { get; set; } public int Floor { get; set; } }
    public EnemyAttackSimulation(EnemyAttackPlan plan)
    {
        if (plan.Problem() is { } error) throw new ArgumentException(error);
        Plan = plan.Copy();
        AsksHealth = Plan.Phases.Any(p => p.HealthAtMost != 0 || p.HealthAbove != 0);
    }

    /// <param name="health">What the enemy has left of its full health, in percent: the phases it may begin.</param>
    public void Advance(double x, double y, double playerX, double playerY, double facing = 0, bool advancePhase = true, double health = 100)
    {
        Frame++; X = x; Y = y; MoveX = MoveY = 0; Emitted.Clear();
        _target.X = (int)Math.Round(playerX); _target.Y = (int)Math.Round(playerY);
        _origin.X = (int)Math.Round(x); _origin.Y = (int)Math.Round(y);
        _track.Follow(_target);
        for (int i = Bullets.Count - 1; i >= 0; i--)
        {
            var b = Bullets[i];
            if (++b.Age > b.Source.Life) { Bullets.RemoveAt(i); continue; }
            b.PreviousX = b.X; b.PreviousY = b.Y;
            if (!b.Native)
            {
                double turn = b.Source.Curve;
                if (!b.Orbit && b.Source.Flight != AttackFlight.Ballistic)
                {
                    double targetAngle = b.Source.Flight == AttackFlight.Returning && b.Age > b.Source.Life/2
                        ? Math.Atan2(y-b.Y,x-b.X)*180/Math.PI : Math.Atan2(playerY-b.Y,playerX-b.X)*180/Math.PI;
                    if (b.Source.Flight == AttackFlight.Homing || b.Source.Flight == AttackFlight.DelayedHoming && b.Age >= b.Source.SeekDelay || b.Source.Flight == AttackFlight.Returning && b.Age > b.Source.Life/2)
                        turn += Math.Clamp(Math.IEEERemainder(targetAngle-b.Angle,360),-b.Source.TurnRate,b.Source.TurnRate);
                    else if (b.Source.Flight == AttackFlight.Zigzag) turn += b.Age%24 < 12 ? 7 : -7;
                }
                b.Angle += turn;
                b.Speed = Math.Clamp(b.Speed + b.Source.Acceleration / 16.0, 0, 8);
            }
            if (b.Orbit)
            {
                b.Angle += b.Source.OrbitSpeed;
                double oa = b.Angle * Math.PI / 180;
                b.X = x + Math.Cos(oa) * b.Source.OrbitRadius; b.Y = y + Math.Sin(oa) * b.Source.OrbitRadius;
            }
            else { double a = b.Angle * Math.PI / 180; b.X += Math.Cos(a) * b.Speed; b.Y += Math.Sin(a) * b.Speed; }
        }
        if (SequenceDone || !advancePhase) return;
        if (PhaseFrame >= Current.Frames && !NextPhase()) return;
        // A phase begun goes to its end. One that may not begin at this health is passed over; none of them may: it waits.
        Waiting = false;
        for (int passed = 0; !_started && !Current.CanStartAt(health); passed++)
        {
            if (passed == Plan.Phases.Count) { Waiting = true; return; }
            if (!NextPhase()) return;
        }
        _played = true;
        var p = Current;
        double aimed = Math.Atan2(playerY - y, playerX - x) * 180 / Math.PI;
        if (!_started) { _started = true; _locked = aimed; _volley = 0; _meleeHit = 0;
            // Deterministic variation: same cycle and phase rehearse identically.
            _side = (Cycle + PhaseIndex) % 2 == 0 ? 1 : -1;
            _feintAim = aimed;
            _maneuverSpeed = Math.Clamp(p.Speed + new Random(unchecked(7919 * Cycle + 104729 * PhaseIndex + 31)).Next(0, p.SpeedVariation + 1), 1, 127); }
        // The same API predictor used by Behaviors.ShootAhead and Fighter.Shoot, in game and rehearsal.
        var ahead = p.Aim == AttackAim.LeadPlayer ? _track.Ahead(_origin, _target, p.Speed, p.LeadStrength / 100.0) : (X: 0, Y: 0);
        if (PhaseFrame == p.Windup) _feintAim = aimed;
        Angle = (p.Aim switch { AttackAim.LockAtWindup => _locked, AttackAim.TrackPlayer => aimed,
            AttackAim.LeadPlayer => Math.Atan2(ahead.Y - y, ahead.X - x) * 180 / Math.PI,
            AttackAim.Facing => facing, AttackAim.Feint => PhaseFrame < p.Windup ? _locked : _feintAim, _ => 0 }) + p.Angle;
        _visualFrame = PhaseFrame++;
        if (!Active) return;
        if (p.Kind == AttackPhaseKind.Maneuver)
        {
            double heading = aimed + (p.Maneuver switch { AttackManeuver.Flank => 55 * _side, AttackManeuver.Circle => 90 * _side, AttackManeuver.Dodge => 90 * _side, AttackManeuver.Feint => ActivePart < .4 ? 180 : 45 * _side, AttackManeuver.Retreat => 180, AttackManeuver.SpeedBurst => facing - aimed, _ => 0 });
            double a = heading * Math.PI / 180;
            MoveX = Math.Cos(a) * _maneuverSpeed / 16.0; MoveY = Math.Sin(a) * _maneuverSpeed / 16.0;
            return;
        }
        if (p.Kind == AttackPhaseKind.Melee)
        {
            if (p.Melee == MeleePattern.Lunge)
            {
                double a = Angle * Math.PI / 180;
                MoveX = Math.Cos(a) * p.Travel / p.Duration; MoveY = Math.Sin(a) * p.Travel / p.Duration;
            }
            return;
        }
        if (p.Formation == AttackFormation.Orbit && _volley != 0) return;
        if ((_visualFrame - p.Windup) % p.Interval != 0) return;
        double[] offsets = p.Formation switch
        {
            AttackFormation.Fan => Enumerable.Range(0,p.Count).Select(i => p.Count == 1 ? 0 : -p.Arc/2.0 + (double)p.Arc*i/(p.Count-1)).ToArray(),
            AttackFormation.AlternatingFan => Enumerable.Range(0,p.Count).Select(i => p.Count == 1 ? 0 : -p.Arc/2.0 + (double)p.Arc*i/(p.Count-1) + (_volley%2==0 ? 0 : p.Arc/(2.0*p.Count))).ToArray(),
            AttackFormation.Cross => Enumerable.Range(0,p.Count).Select(i => 90.0*(i%4) + (i/4)*8.0).ToArray(),
            AttackFormation.GapRing => Enumerable.Range(0,p.Count).Select(i => Math.Min(320,p.Arc)/2.0+(360-Math.Min(320,p.Arc))*(i+.5)/p.Count).ToArray(),
            AttackFormation.Ring or AttackFormation.Spiral or AttackFormation.Orbit => Enumerable.Range(0,p.Count).Select(i => 360.0*i/p.Count).ToArray(),
            _ => new[] { 0.0 },
        };
        foreach (double offset in offsets)
        {
            if (Bullets.Count >= BulletLimit) { Dropped++; continue; }
            var b = new Bullet { X = x, Y = y, PreviousX = x, PreviousY = y, Angle = Angle + offset + (double)_volley * p.Rotation, Speed = p.Speed / 16.0, Source = p };
            if (!b.Orbit && p.LaunchOffset > 0) { double a = b.Angle * Math.PI / 180; b.X = b.PreviousX = x + Math.Cos(a)*p.LaunchOffset; b.Y = b.PreviousY = y + Math.Sin(a)*p.LaunchOffset; }
            if (b.Orbit) { double a = b.Angle * Math.PI / 180; b.X = b.PreviousX = x + Math.Cos(a) * p.OrbitRadius; b.Y = b.PreviousY = y + Math.Sin(a) * p.OrbitRadius; }
            Bullets.Add(b); Emitted.Add(b); TotalEmitted++;
        }
        _volley++;
    }

    // The next phase, a cycle counted after the last; false: the plan is over. A cycle that played nothing (no phase could begin) does not count.
    private bool NextPhase()
    {
        PhaseFrame = 0; PhaseIndex++; _started = false;
        if (PhaseIndex < Plan.Phases.Count) return true;
        if (_played) Cycle++;
        if (_played && Plan.Loops > 0 && Cycle >= Plan.Loops) { PhaseIndex--; SequenceDone = true; return false; }
        PhaseIndex = 0; _played = false;
        return true;
    }

    public void AlignOrigin(double x, double y) { foreach (var b in Bullets.Where(b => b.Orbit)) { b.X += x-X; b.Y += y-Y; } X = x; Y = y; }
    public IEnumerable<(double X, double Y)> BladeTips(bool warning = false)
    {
        var p = Current;
        if (p.Melee == MeleePattern.Slam) yield break;
        double start = Angle, end = Angle, reach = p.Reach;
        if (p.Melee is MeleePattern.Sweep or MeleePattern.Claw)
        {
            start = Angle - p.Arc / 2.0 + (warning ? 0 : Math.Max(0, ActivePart - 1.0 / Math.Max(1, p.Duration - 1)) * p.Arc);
            end = Angle - p.Arc / 2.0 + (warning ? p.Arc : ActivePart * p.Arc);
        }
        else if (warning && p.Melee == MeleePattern.Lunge) reach += p.Travel;
        int steps = Math.Max(1, (int)Math.Ceiling(Math.Abs(end - start) / 4));
        for (int i = 0; i <= steps; i++)
        {
            double a = (start + (end - start) * i / steps) * Math.PI / 180;
            yield return (X + Math.Cos(a) * reach, Y + Math.Sin(a) * reach);
        }
    }

    /// <param name="player">whose body it is: a strike hits each of them once</param>
    public bool MeleeTouches(Box box, int player = 0)
    {
        if (!Active || Current.Kind != AttackPhaseKind.Melee || (_meleeHit >> player & 1) != 0) return false;
        return Current.Melee == MeleePattern.Slam ? CircleTouches(X, Y, Current.Reach, box)
            : BladeTips().Any(t => SegmentTouches(X, Y, t.X, t.Y, Current.Width / 2.0, box));
    }
    public void MeleeHit(int player = 0) => _meleeHit |= 1 << player;
    public static bool CircleTouches(double x, double y, double radius, Box b)
    {
        double dx = x - Math.Clamp(x, b.X, b.Right), dy = y - Math.Clamp(y, b.Y, b.Bottom);
        return dx * dx + dy * dy <= radius * radius;
    }
    public static bool SegmentTouches(double x, double y, double xx, double yy, double radius, Box b)
    {
        if (CircleTouches(x, y, radius, b) || CircleTouches(xx, yy, radius, b)) return true;
        // Segment versus rectangle, plus its corner distances: a swept circle, including fast bullets.
        double t0 = 0, t1 = 1, dx = xx - x, dy = yy - y;
        bool Clip(double p, double q)
        {
            if (Math.Abs(p) < 0.000001) return q >= 0;
            double t = q / p;
            if (p < 0) t0 = Math.Max(t0, t); else t1 = Math.Min(t1, t);
            return t0 <= t1;
        }
        if (Clip(-dx, x - b.X) && Clip(dx, b.Right - x) && Clip(-dy, y - b.Y) && Clip(dy, b.Bottom - y)) return true;
        foreach (var (cx, cy) in new[] { (b.X, b.Y), (b.Right, b.Y), (b.X, b.Bottom), (b.Right, b.Bottom) })
        {
            double t = dx == 0 && dy == 0 ? 0 : Math.Clamp(((cx - x) * dx + (cy - y) * dy) / (dx * dx + dy * dy), 0, 1);
            double ex = cx - x - t * dx, ey = cy - y - t * dy;
            if (ex * ex + ey * ey <= radius * radius) return true;
        }
        return false;
    }
}
