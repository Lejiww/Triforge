using Triforge.Api;

namespace Triforge.Editor.Engine;

/// <summary>What Link does while an attack plan is tried in the editor.</summary>
internal enum LinkWay { Stands, Circles, Runs, Zigzags, Dodges }

/// <summary>What a shot of the game's own does when it meets Link: its size and its damage are the game's (<see cref="AttackArtBook.Load"/> asks it).</summary>
internal sealed record NativeShot(int Radius, int Green, int Blue, int Red)
{
    internal int Damage(int mail) => mail switch { 1 => Blue, 2 => Red, _ => Green };
}

/// <summary>
/// A fight against an attack plan without the game: the plan's own clock and shapes (<see cref="EnemyAttackSimulation"/>, which the game runs
/// too), the enemy where the plan moves it, a Link who stands or moves by himself, and what hits him, by the game's rules (his body 16 x 16,
/// safe for 58 frames once hurt). Places are the middle of a body, in pixels. The picture of the planner, its small pictures, its counts and
/// its warnings all come from here. Walls and the enemy's own way of walking are not in it.
/// </summary>
internal sealed class AttackRehearsal
{
    /// <summary>Frames Link cannot be hurt again after a hit, the frame the game takes it from him counted.</summary>
    internal const int SafeFrames = 59;
    private const double Walk = 1.5;   // (his walk, in pixels a frame)

    internal EnemyAttackSimulation Sim { get; }
    internal double EnemyX { get; private set; }
    internal double EnemyY { get; private set; }
    internal double LinkX { get; private set; }
    internal double LinkY { get; private set; }
    internal Facing EnemyFacing { get; private set; } = Facing.Down;
    /// <summary>The way its picture looks: the way it walks, else <see cref="EnemyFacing"/>.</summary>
    internal Facing EnemyShown { get; private set; } = Facing.Down;
    internal Facing LinkFacing { get; private set; } = Facing.Left;
    internal bool LinkWalks { get; private set; }
    internal bool EnemyWalks { get; private set; }
    internal LinkWay Way { get; set; }
    /// <summary>0 the green mail, 1 the blue, 2 the red.</summary>
    internal int Mail { get; set; }
    /// <summary>What the enemy has left of its full health, in percent.</summary>
    internal double Health { get; set; } = 100;
    internal int Hits { get; private set; }
    /// <summary>What was taken from Link, in eighths of a heart.</summary>
    internal int Damage { get; private set; }
    internal int Safe { get; private set; }
    /// <summary>The attack of the plan that hit him last; -1: none yet.</summary>
    internal int LastHitBy { get; private set; } = -1;
    internal bool InRange { get; private set; }
    internal bool Done => Sim.SequenceDone && Sim.Bullets.Count == 0;
    /// <summary>What the game's own shots do (none known: they are not counted).</summary>
    internal IReadOnlyDictionary<int, NativeShot> Shots { get; set; } = Known;
    internal static IReadOnlyDictionary<int, NativeShot> Known { get; set; } = new Dictionary<int, NativeShot>();

    private readonly double _homeX, _homeY;
    private double _dodgeX, _dodgeY;
    private int _keep;

    internal AttackRehearsal(EnemyAttackPlan plan, double linkX, double linkY, LinkWay way = LinkWay.Stands, double enemyX = 0, double enemyY = 0)
    {
        Sim = new(plan);
        (_homeX, _homeY) = (LinkX, LinkY) = (linkX, linkY);
        (EnemyX, EnemyY) = (enemyX, enemyY);
        Way = way;
        Turn();
    }

    internal static Facing Direction(double x, double y) => Math.Abs(x) >= Math.Abs(y) ? (x >= 0 ? Facing.Right : Facing.Left) : (y >= 0 ? Facing.Down : Facing.Up);
    internal static double Degrees(Facing f) => f switch { Facing.Up => -90, Facing.Down => 90, Facing.Left => 180, _ => 0 };

    /// <summary>Link put somewhere by hand: where he stands, or runs about, from now on.</summary>
    internal void PutLink(double x, double y) { (LinkX, LinkY) = (x, y); Turn(); }

    // an enemy that keeps its own ways looks at Link most of the time; one the plan moves looks where its last strike went
    private void Turn() { if (!Sim.Plan.ControlsActor || Sim.Frame == 0) EnemyFacing = Direction(LinkX - EnemyX, LinkY - EnemyY); EnemyShown = EnemyFacing; }

    internal void Tick()
    {
        MoveLink();
        if (!Sim.Plan.ControlsActor) EnemyFacing = Direction(LinkX - EnemyX, LinkY - EnemyY);
        // the game measures from the top left of both bodies: Link's is 8 pixels higher than his feet's box
        double rx = LinkX - EnemyX, ry = LinkY - 8 - EnemyY;
        InRange = Sim.Plan.Range == 0 || Math.Round(Math.Sqrt(rx * rx + ry * ry)) <= Sim.Plan.Range;
        Sim.Advance(EnemyX, EnemyY, LinkX, LinkY, Degrees(EnemyFacing), InRange, Health);
        EnemyWalks = InRange && (Sim.MoveX != 0 || Sim.MoveY != 0);
        if (InRange && !Sim.SequenceDone && !Sim.Waiting && Sim.Current.Kind == AttackPhaseKind.Melee)
            EnemyFacing = Direction(Math.Cos(Sim.Angle * Math.PI / 180), Math.Sin(Sim.Angle * Math.PI / 180));
        EnemyShown = EnemyWalks ? Direction(Sim.MoveX, Sim.MoveY) : EnemyFacing;
        if (InRange) { EnemyX += Sim.MoveX; EnemyY += Sim.MoveY; Sim.AlignOrigin(EnemyX, EnemyY); }
        if (Safe > 0) Safe--;
        var body = Body(LinkX, LinkY);
        var small = new Box((int)Math.Round(LinkX) - 4, (int)Math.Round(LinkY) - 8, 8, 8);   // (what the game's own shots have to touch)
        for (int i = Sim.Bullets.Count - 1; i >= 0; i--)
        {
            var b = Sim.Bullets[i];
            var native = b.Native ? Shots.GetValueOrDefault(b.Source.Shot) : null;
            if (b.Native && native == null) continue;
            if (!EnemyAttackSimulation.SegmentTouches(b.PreviousX, b.PreviousY, b.X, b.Y, native?.Radius ?? b.Source.Radius, native != null ? small : body)) continue;
            Hurt(native?.Damage(Mail) ?? b.Source.DamageIn(Mail), b.Source);
            Sim.Bullets.RemoveAt(i);
        }
        if (InRange && Sim.MeleeTouches(body) && Hurt(Sim.Current.DamageIn(Mail), Sim.Current)) Sim.MeleeHit();
    }

    /// <summary>Link's body, 16 x 16, its middle there.</summary>
    internal static Box Body(double x, double y) => new((int)Math.Round(x) - 8, (int)Math.Round(y) - 8, 16, 16);

    private bool Hurt(int damage, EnemyAttackPhase by)
    {
        if (damage <= 0 || Safe > 0) return false;
        Hits++; Damage += damage; Safe = SafeFrames; LastHitBy = Sim.Plan.Phases.IndexOf(by);
        return true;
    }

    private void MoveLink()
    {
        double x = LinkX, y = LinkY, t = Sim.Frame;
        // (each at his walk, about 1.5 pixels a frame, around the place where he was put or around the enemy)
        switch (Way)
        {
            case LinkWay.Circles:
            {
                double r = Math.Clamp(Math.Sqrt(_homeX * _homeX + _homeY * _homeY), 40, 128), from = Math.Atan2(_homeY, _homeX);
                (x, y) = (Math.Cos(from + t * Walk / r) * r, Math.Sin(from + t * Walk / r) * r);
                break;
            }
            case LinkWay.Runs: (x, y) = Across(t, 0); break;
            case LinkWay.Zigzags: (x, y) = Across(t, 28); break;
            case LinkWay.Dodges: (x, y) = Dodge(); break;
        }
        double dx = x - LinkX, dy = y - LinkY;
        LinkWalks = Math.Abs(dx) + Math.Abs(dy) > .1;
        LinkFacing = Way is LinkWay.Dodges or LinkWay.Stands || !LinkWalks ? Direction(EnemyX - x, EnemyY - y) : Direction(dx, dy);
        (LinkX, LinkY) = (x, y);
    }

    // to and fro across the enemy's sight, 6 tiles each way, at the distance he was put
    private (double, double) Across(double t, double swing)
    {
        double from = Math.Atan2(_homeY, _homeX), r = Math.Sqrt(_homeX * _homeX + _homeY * _homeY), turn = 192 / (swing == 0 ? Walk : Walk * .8);
        double p = (t / turn + .5) % 2, side = (p < 1 ? p : 2 - p) * 192 - 96, away = swing == 0 ? 0 : Math.Sin(t / 9) * swing;
        return ((r + away) * Math.Cos(from) - side * Math.Sin(from), (r + away) * Math.Sin(from) + side * Math.Cos(from));
    }

    private static readonly (double X, double Y)[] Steps = Enumerable.Range(0, 9).Select(i => i == 8 ? (0.0, 0.0) : (Math.Cos(i * Math.PI / 4) * Walk, Math.Sin(i * Math.PI / 4) * Walk)).ToArray();

    // A player who sees what comes: of the eight ways and standing still, the one with the least in it for the next half second,
    // then the one that keeps him near enough to fight. He thinks again every 4 frames (nobody does in one).
    private (double, double) Dodge()
    {
        if (_keep-- <= 0)
        {
            _keep = 3;
            double best = double.MaxValue;
            foreach (var (sx, sy) in Steps)
            {
                double danger = 0;
                for (int ahead = 4; ahead <= 32; ahead += 4)
                {
                    double x = LinkX + sx * Math.Min(ahead, 24), y = LinkY + sy * Math.Min(ahead, 24);
                    if (Threatens(x, y, ahead)) danger += 40 - ahead;
                }
                double d = Math.Sqrt(Math.Pow(LinkX + sx * 24 - EnemyX, 2) + Math.Pow(LinkY + sy * 24 - EnemyY, 2));
                danger += Math.Abs(d - 56) / 40 + (d < 24 ? 6 : 0) + (sx == 0 && sy == 0 ? 0 : .15);
                if (danger < best) (best, _dodgeX, _dodgeY) = (danger, sx, sy);
            }
        }
        return (LinkX + _dodgeX, LinkY + _dodgeY);
    }

    private bool Threatens(double x, double y, int ahead)
    {
        foreach (var b in Sim.Bullets)
        {
            double bx = b.X, by = b.Y;
            if (b.Orbit) { double a = (b.Angle + b.Source.OrbitSpeed * ahead) * Math.PI / 180; (bx, by) = (EnemyX + Math.Cos(a) * b.Source.OrbitRadius, EnemyY + Math.Sin(a) * b.Source.OrbitRadius); }
            else { double a = b.Angle * Math.PI / 180; bx += Math.Cos(a) * b.Speed * ahead; by += Math.Sin(a) * b.Speed * ahead; }
            double r = b.Source.Radius + 13 + b.Speed * 2;
            if ((bx - x) * (bx - x) + (by - y) * (by - y) < r * r) return true;
        }
        var p = Sim.Current;
        if (Sim.SequenceDone || Sim.Waiting || p.Kind != AttackPhaseKind.Melee || !Sim.Telegraph && !Sim.Active) return false;
        double dx = x - EnemyX, dy = y - EnemyY, dist = Math.Sqrt(dx * dx + dy * dy), reach = p.Reach + (p.Melee == MeleePattern.Lunge ? p.Travel : 0) + p.Width / 2.0 + 12;
        if (dist > reach) return false;
        if (p.Melee == MeleePattern.Slam || dist < 12) return true;
        double off = Math.Abs(Math.IEEERemainder(Math.Atan2(dy, dx) * 180 / Math.PI - Sim.Angle, 360)), wide = p.Melee is MeleePattern.Sweep or MeleePattern.Claw ? p.Arc / 2.0 : 0;
        return off <= wide + Math.Atan2(p.Width / 2.0 + 12, dist) * 180 / Math.PI;
    }
}
