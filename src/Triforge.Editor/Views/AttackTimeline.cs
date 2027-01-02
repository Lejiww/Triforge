using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// What comes when: the enemy's health as a bar cut into the stages of the fight, and under it a row for each stage with its attacks as blocks as
/// long as they last (the warning, the attack, the rest). Blocks are pulled to another place or another stage, and at their inner edges to another
/// length; the borders of the health bar move the stages. The line that runs is the picture's time.
/// </summary>
internal sealed class AttackTimeline : Control
{
    private const double Side = 138, BarTop = 4, BarHigh = 24, RulerTop = 32, RulerHigh = 16, RowTop = 50, RowHigh = 46, End = 14;
    private readonly AttackPlanner _planner;
    private string _drag;   // "block", "end", "border", "time", "health"
    private int _dragPhase = -1, _dragPart, _dragStage, _dragStart, _dragBorder;
    private Point _from, _at; private bool _moving;
    private double _scaleHeld;
    private (int Phase, int Part) _over = (-1, -1); private int _overBorder;

    internal AttackTimeline(AttackPlanner planner) { _planner = planner; Name = "AttackTimeline"; Focusable = true; ClipToBounds = true; FocusAdorner = null; }

    private EnemyAttackPlan Plan => _planner.Plan;
    private List<AttackStage> Stages => AttackStages.Of(Plan);
    private static IBrush Of(EnemyAttackPhase p) => p.Kind switch { AttackPhaseKind.Melee => s_strike, AttackPhaseKind.Projectiles => s_shots, AttackPhaseKind.Maneuver => s_move, _ => s_rest };
    internal static readonly IBrush s_strike = new SolidColorBrush(Ui.KindSprite), s_shots = new SolidColorBrush(Ui.KindExit), s_move = new SolidColorBrush(Ui.KindEvent), s_rest = new SolidColorBrush(Color.Parse("#8a8290"));

    protected override Size MeasureOverride(Size available) => new(double.IsInfinity(available.Width) ? 700 : available.Width, RowTop + Stages.Count * RowHigh + 4);

    // ---- where things are
    private double Wide => Math.Max(80, Bounds.Width - Side - End);
    private static int Long(EnemyAttackPlan plan, AttackStage s) => AttackStages.In(plan, s).Where(i => !plan.Phases[i].Off).Sum(i => plan.Phases[i].Frames);
    private double Scale => _scaleHeld > 0 ? _scaleHeld : Math.Min(3.2, (Wide - (Plan.Phases.Any(p => p.Off) ? 96 : 20)) / Math.Max(90, Stages.Max(s => Long(Plan, s))));
    private double RowY(int stage) => RowTop + stage * RowHigh;
    private double HealthX(double percent) => Side + (100 - percent) / 100 * Wide;
    private double HealthAt(double x) => Math.Clamp(100 - (x - Side) / Wide * 100, 0, 100);

    private readonly record struct Block(int Phase, int Stage, double X, double Warn, double Attack, double Rest, bool Off)
    {
        internal double Width => Warn + Attack + Rest;
    }
    private List<Block> Blocks()
    {
        var all = new List<Block>(); var stages = Stages; double k = Scale;
        for (int s = 0; s < stages.Count; s++)
        {
            double x = Side; var row = AttackStages.In(Plan, stages[s]);
            foreach (int i in row.Where(i => !Plan.Phases[i].Off))
            {
                var p = Plan.Phases[i]; bool rest = p.Kind == AttackPhaseKind.Rest;
                var b = new Block(i, s, x, rest ? 0 : p.Windup * k, rest ? 0 : p.Duration * k, rest ? p.Duration * k : p.Recovery * k, false);
                all.Add(b); x += b.Width;
            }
            x += 12;
            foreach (int i in row.Where(i => Plan.Phases[i].Off)) { all.Add(new Block(i, s, x, 0, 34, 0, true)); x += 37; }
        }
        return all;
    }

    // ---- drawing
    private static FormattedText Text(string t, double size, IBrush brush, double most = double.PositiveInfinity, bool bold = false)
    {
        var f = new FormattedText(t, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(FontFamily.Default, weight: bold ? FontWeight.SemiBold : FontWeight.Normal), size, brush) { MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis };
        if (!double.IsInfinity(most)) f.MaxTextWidth = Math.Max(1, most);
        return f;
    }

    public override void Render(DrawingContext c)
    {
        var stages = Stages; double k = Scale;
        c.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));   // (everywhere takes the mouse)
        // the health bar, cut into the stages
        c.DrawText(Text("Enemy's health", 12, Ui.Muted), new Point(4, BarTop + 4));
        for (int s = 0; s < stages.Count; s++)
        {
            double x0 = HealthX(stages[s].To), x1 = HealthX(stages[s].Above); bool on = s == _planner.Stage;
            c.DrawRectangle(on ? Ui.Sel : Ui.Island2, null, new Rect(x0, BarTop, Math.Max(1, x1 - x0), BarHigh));
            c.FillRectangle(new SolidColorBrush(Color.Parse("#c8453f"), on ? .95 : .5), new Rect(x0, BarTop + BarHigh - 5, Math.Max(1, x1 - x0), 5));
            double after = s == 0 ? 7 : 46;   // (the border's number stands first)
            if (x1 - x0 > after + 40) c.DrawText(Text(stages.Count == 1 ? "One stage: the same from full health to the end" : $"Stage {s + 1}", 12, on ? Ui.Cream : Ui.Muted, x1 - x0 - after - 5), new Point(x0 + after, BarTop + 1));
        }
        for (int s = 0; s < stages.Count - 1; s++)
        {
            double x = HealthX(stages[s].Above); bool hot = _overBorder == stages[s].Above || _drag == "border" && _dragBorder == stages[s].Above;
            c.DrawRectangle(hot ? Ui.Cream : Ui.Gold, null, new RoundedRect(new Rect(x - 3, BarTop - 2, 6, BarHigh + 4), 3));
            var t = Text($"{stages[s].Above} %", 11.5, Ui.Gold, bold: true);
            c.DrawText(t, new Point(Math.Min(x + 7, Bounds.Width - t.Width - 2), BarTop + 1.5));
        }
        if (stages.Count > 1 || _planner.Health < 99.5)
        {
            double x = HealthX(_planner.Health);
            var mark = new StreamGeometry(); using (var g = mark.Open()) { g.BeginFigure(new Point(x - 5, BarTop + BarHigh + 7), true); g.LineTo(new Point(x + 5, BarTop + BarHigh + 7)); g.LineTo(new Point(x, BarTop + BarHigh - 1)); g.EndFigure(true); }
            c.DrawGeometry(Ui.Cream, null, mark);
        }
        // the seconds
        double each = new[] { .25, .5, 1, 2, 5, 10, 20, 30 }.First(e => e * 60 * k >= 64 || e == 30);
        for (double t = 0; t * 60 * k <= Wide; t += each)
        {
            double x = Math.Round(Side + t * 60 * k) + .5;
            c.DrawLine(new Pen(Ui.Line, 1), new Point(x, RulerTop + 10), new Point(x, RowTop + stages.Count * RowHigh - 4));
            c.DrawText(Text($"{t:0.##} s", 10.5, Ui.Muted), new Point(x + 3, RulerTop + 2));
        }
        // the rows
        var blocks = Blocks();
        for (int s = 0; s < stages.Count; s++)
        {
            double y = RowY(s); bool on = s == _planner.Stage;
            c.DrawRectangle(on ? Ui.Sel : Ui.Island2, null, new RoundedRect(new Rect(2, y + 2, Side - 10, RowHigh - 6), 7));
            if (on) c.FillRectangle(Ui.Gold, new Rect(2, y + 8, 3, RowHigh - 18));
            c.DrawText(Text(stages.Count == 1 ? "The whole fight" : $"Stage {s + 1}", 13, Ui.Cream, Side - 26, true), new Point(12, y + 5));
            int frames = Long(Plan, stages[s]);
            c.DrawText(Text((stages.Count == 1 ? "a round: " : $"{stages[s].To}–{stages[s].Above} % · ") + AttackPlanCheck.Seconds(frames), 11, Ui.Muted, Side - 20), new Point(12, y + 22));
            if (!blocks.Any(b => b.Stage == s))
                c.DrawText(Text("No attack yet. Choose one at the left.", 12.5, Ui.Muted), new Point(Side + 10, y + 13));
        }
        foreach (var b in blocks) Draw(c, b, _drag == "block" && _moving && b.Phase == _dragPhase && b.Stage == _dragStage ? .35 : 1);
        // where a pulled block will go
        if (_drag == "block" && _moving && Drop(_at) is { } drop)
        {
            double x = PlaceX(drop.Stage, drop.Place);
            c.FillRectangle(Ui.Gold, new Rect(x - 2, RowY(drop.Stage) + 1, 4, RowHigh - 4));
            var p = Plan.Phases[_dragPhase];
            var ghost = new Block(_dragPhase, drop.Stage, _at.X - (_from.X - Blocks().First(b => b.Phase == _dragPhase && b.Stage == _dragStage).X), p.Kind == AttackPhaseKind.Rest ? 0 : p.Windup * k, p.Kind == AttackPhaseKind.Rest ? 0 : p.Duration * k, (p.Kind == AttackPhaseKind.Rest ? p.Duration : p.Recovery) * k, p.Off);
            using (c.PushTransform(Matrix.CreateTranslation(0, _at.Y - _from.Y + RowY(_dragStage) - RowY(drop.Stage)))) Draw(c, ghost, .75);
        }
        // the time of the picture
        if (_planner.PlayedAt is { } now && blocks.FirstOrDefault(b => b.Phase == now.Phase && b.Stage == now.Stage) is { Width: > 0, Off: false } played)
        {
            double x = played.X + Math.Min(now.Frame, Plan.Phases[now.Phase].Frames) * k, y = RowY(now.Stage);
            c.DrawLine(new Pen(Ui.Cream, 2), new Point(x, y - 1), new Point(x, y + RowHigh - 3));
            var head = new StreamGeometry(); using (var g = head.Open()) { g.BeginFigure(new Point(x - 5, y - 4), true); g.LineTo(new Point(x + 5, y - 4)); g.LineTo(new Point(x, y + 3)); g.EndFigure(true); }
            c.DrawGeometry(Ui.Cream, null, head);
        }
    }

    private void Draw(DrawingContext c, Block b, double strength)
    {
        var p = Plan.Phases[b.Phase]; double y = RowY(b.Stage) + 3, h = RowHigh - 9; bool chosen = b.Phase == _planner.Selected && b.Stage == _planner.Stage;
        double width = Math.Max(3, b.Width - 1.5); var box = new Rect(b.X, y, width, h); var color = Of(p);
        using (c.PushOpacity(b.Off ? strength * .45 : strength))
        using (c.PushClip(new RoundedRect(box, 6)))
        {
            c.FillRectangle(Ui.Deep, box);
            using (c.PushOpacity(.34)) c.FillRectangle(color, new Rect(b.X, y, b.Warn, h));
            for (double x = b.X - h; x < b.X + b.Warn; x += 8)   // (the warning: striped)
                using (c.PushClip(new Rect(b.X, y, b.Warn, h))) using (c.PushOpacity(.5)) c.DrawLine(new Pen(color, 2), new Point(x, y + h), new Point(x + h, y));
            c.FillRectangle(color, new Rect(b.X + b.Warn, y, Math.Max(b.Attack, b.Warn + b.Rest > 0 && p.Kind != AttackPhaseKind.Rest ? 2 : 0), h));
            using (c.PushOpacity(.3)) c.FillRectangle(p.Kind == AttackPhaseKind.Rest ? color : s_rest, new Rect(b.X + b.Warn + b.Attack, y, b.Rest, h));
            // its name on a dark plate: readable over all three
            if (width > 26)
            {
                c.FillRectangle(new SolidColorBrush(Color.Parse("#150d12"), .62), new Rect(b.X, y, width, 18));
                c.DrawText(Text(p.Name, 12, Brushes.White, width - 10, true), new Point(b.X + 6, y + 1));
                string time = b.Off ? "off" : AttackPlanCheck.Seconds(p.Frames);
                var t = Text(time, 10.5, Brushes.White); if (t.Width < width - 10) { c.FillRectangle(new SolidColorBrush(Color.Parse("#150d12"), .5), new Rect(b.X + 3, y + h - 16, t.Width + 6, 14)); c.DrawText(t, new Point(b.X + 6, y + h - 15.5)); }
            }
        }
        int shared = Stages.Count(s => s.Plays(p));
        if (shared > 1 && width > 40)
        {
            var t = Text($"in {shared} stages", 10.5, Ui.Gold); if (t.Width < width - 50) c.DrawText(t, new Point(b.X + width - t.Width - 6, y + h - 15.5));
        }
        bool over = _over.Phase == b.Phase && _over.Part >= 0;
        if (chosen) c.DrawRectangle(null, new Pen(Ui.Gold, 2.2), new RoundedRect(box.Inflate(.5), 6));
        else if (over || b.Off) c.DrawRectangle(null, new Pen(b.Off ? Ui.Muted : Ui.Cream, 1, b.Off ? new DashStyle(new double[] { 3, 3 }, 0) : null), new RoundedRect(box, 6));
        if ((chosen || over) && !b.Off && !_moving)
            foreach (var (part, x) in Edges(b)) c.FillRectangle(_drag == "end" && _dragPhase == b.Phase && _dragPart == part ? Ui.Gold : Ui.Cream, new Rect(x - 1.5, y + h * .28, 3, h * .44));
    }

    private IEnumerable<(int Part, double X)> Edges(Block b)
    {
        bool rest = Plan.Phases[b.Phase].Kind == AttackPhaseKind.Rest;
        yield return (2, b.X + b.Width - 2);
        if (rest) yield break;
        yield return (1, b.X + b.Warn + b.Attack); yield return (0, b.X + b.Warn);
    }

    // ---- what is under the mouse
    private (Block Block, int Part)? Hit(Point p)
    {
        foreach (var b in Blocks())
        {
            double y = RowY(b.Stage) + 2;
            if (p.Y < y || p.Y > y + RowHigh - 6 || p.X < b.X - 1 || p.X > b.X + Math.Max(4, b.Width) + 1) continue;
            if (!b.Off && b.Width > 14)
                foreach (var (part, x) in Edges(b)) if (Math.Abs(p.X - x) <= (b.Width > 40 ? 5 : 3)) return (b, part);
            return (b, -1);
        }
        return null;
    }
    private int BorderAt(Point p) => p.Y > BarTop + BarHigh + 6 ? 0 : Stages.SkipLast(1).Select(s => s.Above).FirstOrDefault(b => Math.Abs(HealthX(b) - p.X) <= 6);
    private int StageAt(double y) => Math.Clamp((int)Math.Floor((y - RowTop) / RowHigh), 0, Stages.Count - 1);

    private (int Stage, int Place)? Drop(Point p)
    {
        if (p.Y < RulerTop - 10 || p.Y > RowTop + Stages.Count * RowHigh + 20) return null;
        int stage = StageAt(p.Y), place = 0;
        foreach (var b in Blocks().Where(b => b.Stage == stage && !(b.Phase == _dragPhase)))
            if (!b.Off && p.X > b.X + b.Width / 2) place++;
        return (stage, place);
    }
    private double PlaceX(int stage, int place)
    {
        var row = Blocks().Where(b => b.Stage == stage && !b.Off && b.Phase != _dragPhase).ToList();
        if (row.Count == 0) return Side + 2;
        return place < row.Count ? row[place].X : row[^1].X + row[^1].Width;
    }

    // ---- the mouse
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var p = e.GetPosition(this); Focus(); e.Handled = true; _from = _at = p; _moving = false;
        bool left = e.GetCurrentPoint(this).Properties.IsLeftButtonPressed;
        if (left && BorderAt(p) is > 0 and var border) { _drag = "border"; _dragBorder = border; e.Pointer.Capture(this); InvalidateVisual(); return; }
        if (left && p.Y < BarTop + BarHigh + 7 && p.X >= Side - 4) { _drag = "health"; e.Pointer.Capture(this); _planner.TryHealth(Math.Max(1, Math.Round(HealthAt(p.X)))); return; }
        if (Hit(p) is { } hit)
        {
            _planner.Choose(hit.Block.Phase, hit.Block.Stage);
            if (!left) { _planner.BlockMenu(this); return; }
            (_dragPhase, _dragStage, _dragPart) = (hit.Block.Phase, hit.Block.Stage, hit.Part);
            _drag = hit.Part >= 0 ? "end" : "block"; e.Pointer.Capture(this);
            var a = Plan.Phases[_dragPhase];
            _dragStart = hit.Part switch { 0 => a.Windup, 1 => a.Duration, 2 => a.Kind == AttackPhaseKind.Rest ? a.Duration : a.Recovery, _ => 0 };
            return;
        }
        if (p.Y < RulerTop) return;
        _planner.ChooseStage(StageAt(p.Y));
        if (left && p.X >= Side - 4) { _drag = "time"; e.Pointer.Capture(this); _planner.SeekTo(_planner.Stage, (int)Math.Round((p.X - Side) / Scale)); }
        else if (!left) _planner.BlockMenu(this);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var p = e.GetPosition(this); _at = p;
        switch (_drag)
        {
            case "border": _dragBorder = _planner.MoveBorder(_dragBorder, (int)Math.Round(HealthAt(p.X) / 5) * 5 is var five && e.KeyModifiers.HasFlag(KeyModifiers.Alt) ? (int)Math.Round(HealthAt(p.X)) : five); return;
            case "health": _planner.TryHealth(Math.Max(1, Math.Round(HealthAt(p.X)))); return;
            case "time": _planner.SeekTo(_planner.Stage, (int)Math.Round((p.X - Side) / Scale)); return;
            case "end":
                if (_scaleHeld == 0) _scaleHeld = Scale;
                int frames = _dragStart + (int)Math.Round((p.X - _from.X) / _scaleHeld);
                if (!e.KeyModifiers.HasFlag(KeyModifiers.Alt)) frames = (int)Math.Round(frames / 3.0) * 3;
                _planner.SetLength(_dragPhase, _dragPart, frames); return;
            case "block":
                if (!_moving && Math.Abs(p.X - _from.X) + Math.Abs(p.Y - _from.Y) < 6) return;
                _moving = true; Cursor = new Cursor(StandardCursorType.DragMove); InvalidateVisual(); return;
        }
        var hit = Hit(p); var over = hit is { } h ? (h.Block.Phase, h.Part < 0 ? 9 : h.Part) : (-1, -1); int edge = BorderAt(p);
        if (over == _over && edge == _overBorder) return;
        _over = over; _overBorder = edge;
        Cursor = new Cursor(edge > 0 || hit is { Part: >= 0 } ? StandardCursorType.SizeWestEast : hit != null ? StandardCursorType.Hand : StandardCursorType.Arrow);
        ToolTip.SetTip(this, edge > 0 ? "Drag: the health at which the next stage begins" : hit is not { } on ? null : on.Part switch
        {
            0 => "Drag: how long it warns", 1 => "Drag: how long the attack lasts", 2 => Plan.Phases[on.Block.Phase].Kind == AttackPhaseKind.Rest ? "Drag: how long it rests" : "Drag: how long it rests after it",
            _ => Words(Plan.Phases[on.Block.Phase]),
        });
        InvalidateVisual();
    }
    private static string Words(EnemyAttackPhase p) => p.Name + (p.Kind == AttackPhaseKind.Rest ? $"\nRests {AttackPlanCheck.Seconds(p.Duration)}"
        : $"\nWarns {AttackPlanCheck.Seconds(p.Windup)}, lasts {AttackPlanCheck.Seconds(p.Duration)}, rests {AttackPlanCheck.Seconds(p.Recovery)}") + "\nDrag it to another place. With Ctrl: a copy.";

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_drag == "block" && _moving && Drop(e.GetPosition(this)) is { } drop) _planner.MoveBlock(_dragPhase, drop.Stage, drop.Place, e.KeyModifiers.HasFlag(KeyModifiers.Control));
        Stop(); e.Pointer.Capture(null);
    }
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) { base.OnPointerCaptureLost(e); Stop(); }
    protected override void OnPointerExited(PointerEventArgs e) { base.OnPointerExited(e); if (_drag == null) { _over = (-1, -1); _overBorder = 0; InvalidateVisual(); } }
    private void Stop() { _drag = null; _moving = false; _scaleHeld = 0; Cursor = Cursor.Default; InvalidateVisual(); }

    // ---- the keys
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled) return;
        bool ctrl = e.KeyModifiers.HasFlag(KeyModifiers.Control), shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
        e.Handled = true;
        switch (e.Key)
        {
            case Key.Left or Key.Right when shift: _planner.Lengthen(e.Key == Key.Right ? 3 : -3); break;
            case Key.Left when ctrl: _planner.MoveChosen(-1); break;
            case Key.Right when ctrl: _planner.MoveChosen(1); break;
            case Key.Left: _planner.ChooseNext(-1); break;
            case Key.Right: _planner.ChooseNext(1); break;
            case Key.Up: _planner.ChooseStage(_planner.Stage - 1); break;
            case Key.Down: _planner.ChooseStage(_planner.Stage + 1); break;
            case Key.Delete or Key.Back: _planner.RemoveChosen(); break;
            case Key.D when ctrl: _planner.DuplicateChosen(); break;
            case Key.C when ctrl: _planner.CopyChosen(); break;
            case Key.V when ctrl: _planner.PasteAttack(); break;
            case Key.O: _planner.SwitchChosen(); break;
            case Key.Space: _planner.PlayOrPause(); break;
            default: e.Handled = false; break;
        }
    }

    /// <summary>The self test's hand: the middle of a block, or one of its edges, in this control.</summary>
    internal Point TestPlace(int phase, int part = -1)
    {
        var b = Blocks().First(b => b.Phase == phase); double y = RowY(b.Stage) + RowHigh / 2;
        return new(part < 0 ? b.X + Math.Min(b.Width / 2, b.Warn > 16 ? b.Warn / 2 : b.Width / 2) : Edges(b).First(e => e.Part == part).X, y);
    }
    internal Point TestBorder(int border) => new(HealthX(border), BarTop + BarHigh / 2);
    internal Point TestHealth(int percent) => new(HealthX(percent), BarTop + 6);
    internal double TestScale => Scale;
}
