using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>An <see cref="AttackPainter"/>'s picture on the screen, its pixels kept sharp.</summary>
internal static class AttackBitmap
{
    internal static void Show(ref WriteableBitmap bitmap, AttackPainter from)
    {
        if (from.Width == 0 || from.Height == 0) return;
        if (bitmap == null || bitmap.PixelSize.Width != from.Width || bitmap.PixelSize.Height != from.Height)
        {
            bitmap?.Dispose();
            bitmap = new WriteableBitmap(new PixelSize(from.Width, from.Height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);
        }
        using var to = bitmap.Lock();
        for (int y = 0; y < from.Height; y++) Marshal.Copy((int[])(object)from.Bgra, y * from.Width, to.Address + y * to.RowBytes, from.Width);
    }
}

/// <summary>
/// The fight of the attack planner: the enemy, Link and everything that flies, at the game's pace. Link is dragged where he shall stand. While it
/// is paused, the chosen attack shows its shape with points to pull: how far, which way, how wide, where its shots start.
/// </summary>
internal sealed class AttackPlanPreview : Control
{
    internal AttackRehearsal Fight { get; private set; }
    internal EnemyAttackSimulation Simulation => Fight?.Sim;
    internal int Hits => Fight?.Hits ?? 0;
    internal bool ActorPictureAvailable => _art?.Enemy?.Values.Any(f => f.Length > 0) == true;
    internal int NativePicturesAvailable => AttackArtBook.Shots.Count;
    internal bool Playing { get; set; }
    internal LinkWay Way { get => _way; set { _way = value; Restart(); } }
    internal int Mail { get => _mail; set { _mail = value; if (Fight != null) Fight.Mail = value; } }
    /// <summary>What the enemy has left of its full health, in percent.</summary>
    internal double Health { get => _health; set { _health = value; if (Fight != null) Fight.Health = value; } }
    /// <summary>How much larger than usual it is drawn.</summary>
    internal double Zoom { get => _zoom; set { _zoom = value; InvalidateVisual(); } }
    internal bool ShowArea { get => _showArea; set { _showArea = value; InvalidateVisual(); } }
    /// <summary>The distance at which the plan begins is drawn, with a point to pull.</summary>
    internal bool ShowRange { get => _showRange; set { _showRange = value; InvalidateVisual(); } }
    /// <summary>After each frame, and when something was moved.</summary>
    internal Action Updated;
    /// <summary>A point was pulled: what it changes, and the change.</summary>
    internal Action<string, Action<EnemyAttackPlan, EnemyAttackPhase>> Shaped;
    internal (double X, double Y) LinkHome => (_px, _py);

    private LinkWay _way; private int _mail; private double _health = 100, _zoom = 1; private bool _showArea, _showRange;
    private EnemyAttackPlan _plan; private EnemyAttackPhase _shown;
    private double _px = 72, _py = 24;
    private AttackArea _area;
    private readonly AttackArtBook _art;
    private readonly AttackPainter _painter = new();
    private WriteableBitmap _bitmap;
    private readonly DispatcherTimer _timer;
    private int _after;
    private string _drag, _over;
    private sealed record Pull(string Key, double X, double Y, bool Round, string Tip, Action<EnemyAttackPlan, EnemyAttackPhase, double, double> Set);

    internal AttackPlanPreview(AttackArtBook art)
    {
        _art = art; ClipToBounds = true; Focusable = false;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1000.0 / 60) };
        _timer.Tick += (_, _) => { if (Playing) Step(); };
        void Redraw() => Dispatcher.UIThread.Post(InvalidateVisual);
        AttachedToVisualTree += (_, _) => { _timer.Start(); AttackArtBook.Loaded += Redraw; _ = _art.Load(); };
        DetachedFromVisualTree += (_, _) => { _timer.Stop(); AttackArtBook.Loaded -= Redraw; };
    }

    /// <summary>The plan to try from its beginning, and the attack whose shape is shown (null: none).</summary>
    internal void SetPlan(EnemyAttackPlan plan, EnemyAttackPhase shown, bool restart = true)
    {
        _plan = plan.Copy(); _shown = shown;
        foreach (var p in plan.Phases.Where(p => p.Kind == AttackPhaseKind.Projectiles && p.Shot != -3)) AttackArtBook.AskShot(p.Shot);
        if (restart || Fight == null) Restart(); else Seek(Fight.Sim.Frame);
    }
    /// <summary>The chosen attack's shape is drawn.</summary>
    internal bool ShowShape { get => _showShape; set { _showShape = value; InvalidateVisual(); } }
    private bool _showShape = true;
    internal void Show(EnemyAttackPhase shown) { _shown = shown; AreaAgain(); InvalidateVisual(); }

    internal void Restart()
    {
        if (_plan == null) return;
        Fight = new AttackRehearsal(_plan, _px, _py, _way) { Mail = _mail, Health = _health }; _after = 0;
        AreaAgain(); InvalidateVisual(); Updated?.Invoke();
    }
    private void AreaAgain() => _area = _shown == null || _plan == null || _plan.Problem() != null || _shown.Problem() != null ? null : AttackArea.Of(_plan, _shown, _px, _py);

    /// <summary>The fight as it stands after so many frames.</summary>
    internal void Seek(int frame)
    {
        Restart();
        for (int i = 0; i < Math.Clamp(frame, 0, 7200); i++) Fight.Tick();
        InvalidateVisual(); Updated?.Invoke();
    }
    internal void Step()
    {
        if (Fight == null) return;
        if (Fight.Done) { if (++_after > 40) Restart(); return; }
        Fight.Tick(); InvalidateVisual(); Updated?.Invoke();
    }

    // ---- the places on the screen
    internal double Scale => Math.Clamp(Math.Round(Bounds.Height / 190) * _zoom, 1, 8);
    private Point Screen(double x, double y) => new((x - Left) * Scale, (y - Top) * Scale);
    private int Left => (int)Math.Floor(_painter.CenterX) - _painter.Width / 2;
    private int Top => (int)Math.Floor(_painter.CenterY) - _painter.Height / 2;
    private (double X, double Y) World(Point p) => (p.X / Scale + Left, p.Y / Scale + Top);

    private void Frame()
    {
        double s = Scale;
        _painter.Size(Math.Max(16, (int)Math.Ceiling(Bounds.Width / s)), Math.Max(16, (int)Math.Ceiling(Bounds.Height / s)));
        if (Fight == null) return;
        // the enemy stays in sight, wherever its moves take it
        double roomX = Math.Max(0, _painter.Width / 2.0 - 56), roomY = Math.Max(0, _painter.Height / 2.0 - 48);
        _painter.CenterX = Math.Abs(Fight.EnemyX) > roomX ? Fight.EnemyX - Math.Sign(Fight.EnemyX) * roomX : 0;
        _painter.CenterY = Math.Abs(Fight.EnemyY) > roomY ? Fight.EnemyY - Math.Sign(Fight.EnemyY) * roomY : 0;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Bounds.Width < 4 || Bounds.Height < 4) return;
        Frame();
        context.FillRectangle(Ui.MapBack, new Rect(Bounds.Size));
        if (Fight == null) return;
        _painter.Ground();
        if (_showArea && _area != null) _painter.Tint(_area, 0xffe7564fu, .34);
        _painter.Fight(Fight, _art);
        AttackBitmap.Show(ref _bitmap, _painter);
        context.DrawImage(_bitmap, new Rect(0, 0, _painter.Width, _painter.Height), new Rect(0, 0, _painter.Width * Scale, _painter.Height * Scale));
        if (!Playing) Shape(context);
    }

    // ---- the chosen attack's shape, and the points to pull
    private double Base(EnemyAttackPhase p) => p.Aim switch
    {
        AttackAim.Fixed => 0, AttackAim.Facing => AttackRehearsal.Degrees(Fight.EnemyFacing),
        _ => Math.Atan2(Fight.LinkY - Fight.EnemyY, Fight.LinkX - Fight.EnemyX) * 180 / Math.PI,
    };
    private static double Apart(double a, double b) => Math.IEEERemainder(a - b, 360);
    private static int Snap(double degrees) => (int)(Math.Round(degrees / 5) * 5);

    private List<Pull> Pulls()
    {
        var pulls = new List<Pull>();
        if (Fight == null) return pulls;
        double ex = Fight.EnemyX, ey = Fight.EnemyY;
        void Add(string key, double degrees, double far, bool round, string tip, Action<EnemyAttackPlan, EnemyAttackPhase, double, double> set)
        {
            double a = degrees * Math.PI / 180;
            pulls.Add(new(key, ex + Math.Cos(a) * far, ey + Math.Sin(a) * far, round, tip, (plan, p, x, y) =>
                set(plan, p, Math.Sqrt((x - ex) * (x - ex) + (y - ey) * (y - ey)), Math.Atan2(y - ey, x - ex) * 180 / Math.PI)));
        }
        if (_showRange)
            Add("range", -40, _plan.Range, true, $"Begins when Link is within {AttackPlanCheck.Tiles(_plan.Range)}", (plan, _, far, _) => plan.Range = Math.Clamp((int)Math.Round(far / 8) * 8, 16, 4096));
        if (!_showShape || _shown is not { } s || s.Kind is AttackPhaseKind.Rest or AttackPhaseKind.Maneuver) return pulls;
        double from = Base(s), aim = from + s.Angle;
        void Angle(double far) => Add("angle", aim, far, true, s.Angle == 0 ? "Turn it" : $"Turned by {s.Angle}°", (_, p, _, d) => p.Angle = Snap(Apart(d, from)));
        void Arc(double far, string words) => Add("arc", aim + s.Arc / 2.0, far, true, $"{words}: {s.Arc}°", (_, p, _, d) => p.Arc = Math.Clamp(Snap(Math.Abs(Apart(d, aim)) * 2), 0, 360));
        if (s.Kind == AttackPhaseKind.Melee)
        {
            Add("reach", s.Melee == MeleePattern.Slam ? 0 : aim, s.Reach, false, $"Reach: {AttackPlanCheck.Tiles(s.Reach)}", (_, p, far, _) => p.Reach = Math.Clamp((int)Math.Round(far), 8, 160));
            if (s.Melee == MeleePattern.Slam) return pulls;
            double turn = s.Reach + 20;
            if (s.Melee == MeleePattern.Lunge)
            {
                Add("travel", aim, s.Reach + s.Travel, false, $"Jumps {AttackPlanCheck.Tiles(s.Travel)}", (_, p, far, _) => p.Travel = Math.Clamp((int)Math.Round(far - p.Reach), 0, 192));
                turn += s.Travel;
            }
            Angle(turn);
            if (s.Melee is MeleePattern.Sweep or MeleePattern.Claw) Arc(s.Reach, "Swing");
            else
            {
                double w = Math.Atan2(s.Width / 2.0 + 4, s.Reach * .6), far = Math.Sqrt(Math.Pow(s.Reach * .6, 2) + Math.Pow(s.Width / 2.0 + 4, 2));
                Add("width", aim + w * 180 / Math.PI, far, false, $"Width: {AttackPlanCheck.Tiles(s.Width)}", (_, p, r, d) => p.Width = Math.Clamp((int)Math.Round((Math.Abs(Math.Sin(Apart(d, aim) * Math.PI / 180)) * r - 4) * 2), 2, 64));
            }
            return pulls;
        }
        if (s.Formation == AttackFormation.Orbit)
        {
            Add("orbit", aim, s.OrbitRadius, false, $"Turns {AttackPlanCheck.Tiles(s.OrbitRadius)} from the enemy", (_, p, far, _) => p.OrbitRadius = Math.Clamp((int)Math.Round(far), 8, 160));
            return pulls;
        }
        Angle(44);
        if (s.Formation is AttackFormation.Fan or AttackFormation.AlternatingFan) Arc(64, "Spread");
        if (s.Formation == AttackFormation.GapRing) Arc(64, "Gap");
        Add("launch", aim, s.LaunchOffset, false, s.LaunchOffset == 0 ? "Where its shots start" : $"Shots start {AttackPlanCheck.Tiles(s.LaunchOffset)} ahead", (_, p, far, _) => p.LaunchOffset = far < 4 ? 0 : Math.Clamp((int)Math.Round(far), 0, 48));
        double flies = AttackPlanCheck.Flies(s);
        if (s.Shot == -3 && s.Flight == AttackFlight.Ballistic && s.Curve == 0 && flies < Math.Max(_painter.Width, _painter.Height))
            Add("life", aim, flies, false, $"Gone after {AttackPlanCheck.Tiles(flies)}", (_, p, far, _) =>
            {
                double speed = p.Speed / 16.0, at = p.LaunchOffset; int life = 0;
                while (life < 900 && at < far) { speed = Math.Clamp(speed + p.Acceleration / 16.0, 0, 8); at += speed; life++; if (speed == 0) break; }
                p.Life = Math.Max(1, life);
            });
        return pulls;
    }

    private void Shape(DrawingContext context)
    {
        var line = new Pen(Ui.Gold, 1.6); var thin = new Pen(Ui.Gold, 1.2, new DashStyle(new double[] { 4, 4 }, 0));
        double ex = Fight.EnemyX, ey = Fight.EnemyY;
        Point At(double degrees, double far) { double a = degrees * Math.PI / 180; return Screen(ex + Math.Cos(a) * far, ey + Math.Sin(a) * far); }
        void Ring(Pen pen, double from, double wide, double far)
        {
            if (wide >= 359) { context.DrawEllipse(null, pen, Screen(ex, ey), far * Scale, far * Scale); return; }
            int steps = Math.Max(2, (int)(wide / 4));
            for (int i = 0; i < steps; i++) context.DrawLine(pen, At(from + wide * i / steps, far), At(from + wide * (i + 1) / steps, far));
        }
        if (_showRange && _plan.Range > 0) Ring(thin, 0, 360, _plan.Range);
        if (_showShape && _shown is { Kind: AttackPhaseKind.Melee or AttackPhaseKind.Projectiles } s)
        {
            double aim = Base(s) + s.Angle;
            if (s.Kind == AttackPhaseKind.Melee)
            {
                if (s.Melee == MeleePattern.Slam) Ring(line, 0, 360, s.Reach);
                else if (s.Melee is MeleePattern.Sweep or MeleePattern.Claw) { Ring(line, aim - s.Arc / 2.0, s.Arc, s.Reach); context.DrawLine(thin, At(aim - s.Arc / 2.0, 8), At(aim - s.Arc / 2.0, s.Reach)); context.DrawLine(thin, At(aim + s.Arc / 2.0, 8), At(aim + s.Arc / 2.0, s.Reach)); }
                else
                {
                    context.DrawLine(line, At(aim, 8), At(aim, s.Reach));
                    if (s.Melee == MeleePattern.Lunge) context.DrawLine(thin, At(aim, s.Reach), At(aim, s.Reach + s.Travel));
                }
                if (s.Melee != MeleePattern.Slam) context.DrawLine(thin, At(aim, s.Reach + (s.Melee == MeleePattern.Lunge ? s.Travel : 0)), At(aim, s.Reach + 20 + (s.Melee == MeleePattern.Lunge ? s.Travel : 0)));
            }
            else if (s.Formation == AttackFormation.Orbit) Ring(line, 0, 360, s.OrbitRadius);
            else
            {
                context.DrawLine(line, At(aim, Math.Max(4, s.LaunchOffset)), At(aim, 44));
                if (s.Formation is AttackFormation.Fan or AttackFormation.AlternatingFan or AttackFormation.GapRing)
                {
                    Ring(line, aim - s.Arc / 2.0, s.Arc, 64);
                    context.DrawLine(thin, At(aim - s.Arc / 2.0, 12), At(aim - s.Arc / 2.0, 64)); context.DrawLine(thin, At(aim + s.Arc / 2.0, 12), At(aim + s.Arc / 2.0, 64));
                }
                if (AttackPlanCheck.Flies(s) is var flies && flies < Math.Max(_painter.Width, _painter.Height) && s.Flight == AttackFlight.Ballistic && s.Curve == 0) Ring(thin, aim - 14, 28, flies);
            }
        }
        string words = null; Point where = default;
        foreach (var p in Pulls())
        {
            var c = Screen(p.X, p.Y); bool hot = p.Key == (_drag ?? _over); double r = hot ? 7 : 5.5;
            var edge = new Pen(Ui.Ink, 1.5);
            if (p.Round) context.DrawEllipse(hot ? Ui.Cream : Ui.Gold, edge, c, r, r); else context.DrawRectangle(hot ? Ui.Cream : Ui.Gold, edge, new Rect(c.X - r, c.Y - r, r * 2, r * 2));
            if (hot) (words, where) = (p.Tip, c);
        }
        if (_over == "link" && _drag == null) (words, where) = ("Drag Link where he shall stand", Screen(Fight.LinkX, Fight.LinkY));
        if (words == null) return;
        var text = new FormattedText(words, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, 12.5, Ui.Cream);
        double tx = Math.Clamp(where.X + 12, 4, Math.Max(4, Bounds.Width - text.Width - 12)), ty = Math.Clamp(where.Y - 26, 4, Math.Max(4, Bounds.Height - 22));
        context.DrawRectangle(Ui.Deep, null, new RoundedRect(new Rect(tx - 6, ty - 3, text.Width + 12, text.Height + 6), 5));
        context.DrawText(text, new Point(tx, ty));
    }

    // ---- the mouse
    private string Under(Point at)
    {
        if (Fight == null) return null;
        if (!Playing)
            foreach (var p in Pulls().OrderBy(p => p.Key == "launch" ? 1 : 0)) { var c = Screen(p.X, p.Y); if (Math.Abs(c.X - at.X) <= 9 && Math.Abs(c.Y - at.Y) <= 9) return p.Key; }
        var link = Screen(Fight.LinkX, Fight.LinkY - 4);
        return Math.Abs(link.X - at.X) <= 11 * Scale && Math.Abs(link.Y - at.Y) <= 14 * Scale ? "link" : null;
    }
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        _drag = Under(e.GetPosition(this)) ?? "link";   // (elsewhere: Link comes there)
        e.Pointer.Capture(this); e.Handled = true; DragTo(e.GetPosition(this));
    }
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_drag != null) { DragTo(e.GetPosition(this)); return; }
        string over = Under(e.GetPosition(this));
        if (over == _over) return;
        _over = over; Cursor = over == null ? Cursor.Default : new Cursor(StandardCursorType.Hand); InvalidateVisual();
    }
    protected override void OnPointerReleased(PointerReleasedEventArgs e) { base.OnPointerReleased(e); _drag = null; e.Pointer.Capture(null); InvalidateVisual(); }
    /// <summary>The wheel: nearer or farther.</summary>
    internal Action<double> Zoomed;
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e) { base.OnPointerWheelChanged(e); Zoomed?.Invoke(Math.Sign(e.Delta.Y) * .25); e.Handled = true; }
    protected override void OnPointerExited(PointerEventArgs e) { base.OnPointerExited(e); if (_drag == null && _over != null) { _over = null; InvalidateVisual(); } }
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) { base.OnPointerCaptureLost(e); _drag = null; }

    private void DragTo(Point at)
    {
        var (x, y) = World(at);
        if (_drag == "link") { PutLink(x, y); return; }
        if (Pulls().FirstOrDefault(p => p.Key == _drag) is { } pull) Shaped?.Invoke(pull.Key, (plan, p) => pull.Set(plan, p, x, y));
    }

    internal void PutLink(double x, double y)
    {
        // (not inside the enemy: he would be hit by everything and seen by nobody)
        (_px, _py) = (Math.Clamp(x, -320, 320), Math.Clamp(y, -240, 240));
        if (Math.Sqrt(_px * _px + _py * _py) is var far && far < 18) { double a = far < .5 ? 0 : Math.Atan2(_py, _px); (_px, _py) = (Math.Cos(a) * 18, Math.Sin(a) * 18); }
        if (_way == LinkWay.Stands) { Fight?.PutLink(_px, _py); AreaAgain(); } else Restart();
        InvalidateVisual(); Updated?.Invoke();
    }

    /// <summary>The self test's hand: a point of the shape pulled to a place of the world.</summary>
    internal bool TestPull(string key, double x, double y)
    {
        if (Pulls().FirstOrDefault(p => p.Key == key) is not { } pull) return false;
        Shaped?.Invoke(key, (plan, p) => pull.Set(plan, p, x, y)); return true;
    }
    internal Point TestPlace(string key) => key == "link" ? Screen(Fight.LinkX, Fight.LinkY) : Pulls().First(p => p.Key == key) is var p ? Screen(p.X, p.Y) : default;
}

/// <summary>A small moving picture of an attack or a plan, for the gallery: always the same little fight, over and over.</summary>
internal sealed class AttackThumb : Control
{
    private const int W = 112, H = 80;
    private readonly EnemyAttackPlan _plan; private readonly AttackArtBook _art; private readonly AttackPainter _painter = new();
    private AttackRehearsal _fight; private WriteableBitmap _bitmap; private int _after;
    private static readonly List<AttackThumb> s_shown = new();
    private static DispatcherTimer s_timer;

    internal AttackThumb(EnemyAttackPlan plan, AttackArtBook art)
    {
        _plan = plan; _art = art; Width = 98; Height = 70; IsHitTestVisible = false; ClipToBounds = true;
        foreach (var p in plan.Phases.Where(p => p.Shot != -3)) AttackArtBook.AskShot(p.Shot);
        AttachedToVisualTree += (_, _) =>
        {
            s_shown.Add(this); _ = _art.Load();
            s_timer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(50), DispatcherPriority.Background, (_, _) => { foreach (var t in s_shown.ToArray()) t.Next(3); });
            s_timer.Start();
        };
        DetachedFromVisualTree += (_, _) => { s_shown.Remove(this); if (s_shown.Count == 0) s_timer?.Stop(); };
        Begin();
        // the first picture says something too: the middle of its first attack
        Next(Math.Max(1, plan.Phases[0].Windup + Math.Min(18, plan.Phases[0].Duration / 2 + 1)), false);
    }
    private void Begin() { _fight = new AttackRehearsal(_plan, 34, 10, LinkWay.Stands, -22, -4); _after = 0; }
    private void Next(int frames, bool draw = true)
    {
        if (draw && !IsEffectivelyVisible) return;
        for (int i = 0; i < frames; i++)
        {
            bool gone = Math.Abs(_fight.EnemyX) > W / 2 + 8 || Math.Abs(_fight.EnemyY) > H / 2 + 8;
            if (_fight.Done || gone || _fight.Sim.SequenceDone && _fight.Sim.Bullets.All(b => Math.Abs(b.X) > W / 2 + 4 || Math.Abs(b.Y) > H / 2 + 4)) { if (++_after > 24) Begin(); }
            else _fight.Tick();
        }
        if (draw) InvalidateVisual();
    }
    public override void Render(DrawingContext context)
    {
        _painter.Size(W, H); _painter.Ground(); _painter.Fight(_fight, _art);
        AttackBitmap.Show(ref _bitmap, _painter);
        using (context.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.MediumQuality }))
            context.DrawImage(_bitmap, new Rect(0, 0, W, H), new Rect(Bounds.Size));
    }
}
