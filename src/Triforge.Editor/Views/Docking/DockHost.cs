using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Triforge.Editor.Views.Docking;

/// <summary>
/// The map and the panels round it, where a <see cref="DockLayout"/> says: the lines to drag between them, the names at the
/// edges that slide out, and the dragging of a panel by its title bar. Where everything is comes from <see cref="DockPlan"/>.
/// Every frame stays a child of this one for good; moving a panel only gives it another place.
/// </summary>
internal sealed class DockHost : Panel
{
    private readonly Control _map;
    private readonly Dictionary<string, DockFrame> _frames = new();
    private readonly Dictionary<DockSide, Border> _edges = new(), _rails = new();
    private readonly List<Border> _splits = new();
    private readonly DropLayer _drops = new() { IsVisible = false, IsHitTestVisible = false, ZIndex = 90 };
    private DockPlan _plan, _built;
    private Size _room;
    private bool _refreshing;

    /// <summary>The layout shown. Changed in place by the user's hand; <see cref="Edited"/> says so.</summary>
    public DockLayout Layout { get; private set; } = DockPanels.Usual();
    /// <summary>What the window is now, its room left out (the host knows that itself).</summary>
    public DockView View { get; private set; } = new(default, false, _ => true);
    /// <summary>The name in a panel's title bar: may say more than the one on a tab (the tiles' layer).</summary>
    public Func<string, string> TitleOf { get; set; } = DockPanels.NameOf;
    public Func<string, string> NameOf { get; set; } = DockPanels.NameOf;
    public Func<string, IBrush> AccentOf { get; set; } = _ => null;
    /// <summary>Something is being dragged out of a panel: one that slid out stays.</summary>
    public Func<bool> Busy { get; set; } = () => false;

    public event Action Edited;
    public event Action<string> CloseAsked;
    public event Action<string, Control> MenuAsked;
    /// <summary>A panel let go outside the window, at that point of the screen.</summary>
    public event Action<string, PixelPoint> LeftWindow;

    public DockHost(Control map)
    {
        ClipToBounds = true;
        Children.Add(_map = map);
        foreach (var p in DockPanels.All)
        {
            var f = _frames[p.Id] = new DockFrame(p.Id) { Name = "Dock_" + p.Id, IsVisible = false };
            f.TabChosen += id => { Front(id); Done(); };
            f.PinClicked += Pin;
            f.CloseClicked += id => CloseAsked?.Invoke(id);
            f.MenuAsked += (id, at) => MenuAsked?.Invoke(id, at);
            f.Bar.AddHandler(PointerPressedEvent, (_, e) => Press(f, e), RoutingStrategies.Tunnel);
            f.Bar.AddHandler(PointerMovedEvent, (_, e) => Pull(f, e), RoutingStrategies.Tunnel);
            f.Bar.AddHandler(PointerReleasedEvent, (_, _) => _held = null, RoutingStrategies.Tunnel);
            Children.Add(f);
        }
        foreach (var side in DockLayout.Sides)
        {
            _edges[side] = Line("DockEdge" + side, side != DockSide.Bottom, 44);
            HookEdge(side, _edges[side]);
            Children.Add(_edges[side]);
            // (the names the strips had before a panel could be anywhere; the self tests find them by these)
            var rail = _rails[side] = new Border { Name = side switch { DockSide.Left => "SideAssetReveal", DockSide.Right => "SideAssetRevealRight", _ => "BottomAssetReveal" }, Background = Ui.Island2, IsVisible = false, ZIndex = 40 };
            Children.Add(rail);
        }
        Children.Add(_drops);
        AddHandler(PointerPressedEvent, (_, e) => { if (_out != null && !Within(e.Source as Visual)) SlideBack(); }, RoutingStrategies.Tunnel, true);
    }

    public DockFrame Frame(string id) => _frames[id];
    /// <summary>The panel is seen now (not only its name).</summary>
    public bool Seen(string id) => _frames[id].IsVisible;
    public DockSide SideOf(string id) => DockPlan.SideOf(Layout, View, id);
    public DockPlan Plan => _plan;

    /// <summary>Another layout, or the same one laid out anew for what the window is now.</summary>
    public void Show(DockLayout layout, DockView view)
    {
        SlideBack(false);
        Layout = layout;
        Look(view);
        Refresh();
    }
    /// <summary>What the window is now; <see cref="Refresh"/> lays it out.</summary>
    public void Look(DockView view) => View = view with { Front = _front };

    private static string First(DockGroup g) => g.Panels.FirstOrDefault();

    // ---------------------------------------------------------------- laid out

    private DockPlan PlanFor(Size room) => DockPlan.Of(Layout, View with { Room = room });

    /// <summary>The frames, their tabs, the names at the edges: as the plan says.</summary>
    public void Refresh()
    {
        if (_refreshing) return;
        _refreshing = true;
        try
        {
            var plan = _plan = _built = PlanFor(_room);
            if (_out != null && !plan.Strips.Any(s => s.Group == _out)) SlideBack(false);
            var away = plan.Strips.FirstOrDefault(s => s.Group == _out);
            foreach (var (id, f) in _frames)
            {
                var at = plan.Frames.FirstOrDefault(x => x.Active == id);
                bool slid = away?.Active == id;
                if (at != null || slid) f.Show(at?.Tabs ?? away.Tabs, at != null, NameOf, TitleOf(id), AccentOf(id));
                f.IsVisible = at != null || slid;
                f.ZIndex = slid ? 50 : 0;
            }
            foreach (var (side, edge) in _edges) edge.IsVisible = plan.Edges.Any(e => e.Side == side);
            while (_splits.Count < plan.Splits.Count)
            {
                var line = Line("DockSplit" + _splits.Count, false, 30);
                HookSplit(_splits.Count, line);
                _splits.Add(line);
                Children.Add(line);
            }
            for (int i = 0; i < _splits.Count; i++)
            {
                _splits[i].IsVisible = i < plan.Splits.Count;
                if (i < plan.Splits.Count) Turn(_splits[i], plan.Splits[i].Side == DockSide.Bottom, 30);
            }
            foreach (var (side, rail) in _rails) FillRail(side, rail, plan.Strips.Where(s => s.Side == side).ToList());
        }
        finally { _refreshing = false; }
        InvalidateMeasure();
        InvalidateArrange();
    }

    protected override Size MeasureOverride(Size room)
    {
        room = new Size(double.IsInfinity(room.Width) ? 1000 : room.Width, double.IsInfinity(room.Height) ? 700 : room.Height);
        _room = room;
        _plan = PlanFor(room);
        if (!_plan.SameShape(_built)) Dispatcher.UIThread.Post(Refresh);   // (at this size other panels are tabs, or under the map)
        foreach (var (c, r) in Places(_plan, room)) c.Measure(r.Size);
        return room;
    }

    protected override Size ArrangeOverride(Size room)
    {
        var plan = _plan == null || room != _room ? PlanFor(room) : _plan;
        foreach (var (c, r) in Places(plan, room)) c.Arrange(r);
        return room;
    }

    private IEnumerable<(Control, Rect)> Places(DockPlan plan, Size room)
    {
        yield return (_map, plan.Map);
        var away = plan.Strips.FirstOrDefault(s => s.Group == _out);
        foreach (var (id, f) in _frames)
            yield return (f, plan.Frames.FirstOrDefault(x => x.Active == id)?.Place ?? (away?.Active == id ? away.Out : default));
        foreach (var (side, edge) in _edges) yield return (edge, plan.Edges.FirstOrDefault(e => e.Side == side).Place);
        for (int i = 0; i < _splits.Count; i++) yield return (_splits[i], i < plan.Splits.Count ? plan.Splits[i].Place : default);
        foreach (var (side, rail) in _rails)
        {
            var strips = plan.Strips.Where(s => s.Side == side).ToList();
            yield return (rail, strips.Count == 0 ? default : strips.Select(s => s.Place).Aggregate((a, b) => a.Union(b)));
        }
        yield return (_drops, new Rect(room));
    }

    // ---------------------------------------------------------------- the lines: a side's size, and how two panels share it

    private static Border Line(string name, bool upright, double mark)
    {
        var line = new Border { Name = name, Background = Ui.Bg, Child = new Border { Background = Ui.Muted, CornerRadius = new CornerRadius(2), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
        Turn(line, upright, mark);
        ToolTip.SetTip(line, "Drag to resize. Double-click for the usual size.");
        return line;
    }
    private static void Turn(Border line, bool upright, double mark)
    {
        var m = (Border)line.Child;
        (m.Width, m.Height) = upright ? (3.0, mark) : (mark, 3.0);
        if (line.Tag is bool was && was == upright) return;
        line.Tag = upright;
        line.Cursor = new Cursor(upright ? StandardCursorType.SizeWestEast : StandardCursorType.SizeNorthSouth);
    }

    // a line followed with the mouse: from, and what it was there
    private void Follow(Border line, Action usual, Func<object> start, Action<object, Point> move)
    {
        Point? from = null;
        object held = null;
        bool moved = false;
        line.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(line).Properties.IsLeftButtonPressed) return;
            e.Handled = true;
            if (e.ClickCount == 2) { usual(); Done(); return; }
            (from, held, moved) = (e.GetPosition(this), start(), false);
            e.Pointer.Capture(line);
        };
        line.PointerMoved += (_, e) =>
        {
            if (from is not { } f || held == null) return;
            var by = e.GetPosition(this) - f;
            if (!moved && Math.Abs(by.X) + Math.Abs(by.Y) < 2) return;
            moved = true;
            move(held, by);
            InvalidateMeasure();
        };
        line.PointerReleased += (_, e) => { if (from != null) e.Pointer.Capture(null); };
        line.PointerCaptureLost += (_, _) => { bool kept = from != null && moved; from = null; held = null; if (kept) Done(); };
    }

    private double Thickness(DockSide side) => _plan == null ? 0 : side switch
    {
        DockSide.Left => _plan.Map.X - (_plan.Strips.Any(s => s.Side == side) ? DockPlan.Strip : 0),
        DockSide.Right => _room.Width - _plan.Map.Right - (_plan.Strips.Any(s => s.Side == side) ? DockPlan.Strip : 0),
        _ => _room.Height - _plan.Map.Bottom - (_plan.Strips.Any(s => s.Side == side) ? DockPlan.Strip : 0),
    };

    private void HookEdge(DockSide side, Border edge) => Follow(edge, () => Layout.SetSize(side, 0), () => Thickness(side), (held, by) =>
    {
        double size = (double)held + side switch { DockSide.Left => by.X, DockSide.Right => -by.X, _ => -by.Y };
        Layout.SetSize(side, Math.Max(DockLayout.LeastSize, size));
        // what can be shown is what is kept: the next drag begins where this one ended
        _plan = PlanFor(_room);
        Layout.SetSize(side, Thickness(side));
    });

    private void HookSplit(int index, Border line)
    {
        DockPlan.SplitLine At() => _plan != null && index < _plan.Splits.Count ? _plan.Splits[index] : null;
        static void Share(DockPlan.Frame f, double share) { foreach (var g in f.Groups) g.Share = share; }
        Follow(line, () =>
        {
            if (At() is not { } s) return;
            foreach (var f in new[] { s.First, s.Second }) Share(f, DockPanels.Find(f.Active).Share);
        }, At, (held, by) =>
        {
            var s = (DockPlan.SplitLine)held;
            bool down = s.Side != DockSide.Bottom;
            double a = down ? s.First.Place.Height : s.First.Place.Width, b = down ? s.Second.Place.Height : s.Second.Place.Width, least = Math.Min(down ? DockPlan.LeastHigh : DockPlan.LeastBelow, (a + b) / 2);
            double next = Math.Clamp(a + (down ? by.Y : by.X), least, a + b - least), sum = s.First.Group.Share + s.Second.Group.Share;
            Share(s.First, sum * next / (a + b));
            Share(s.Second, sum * (1 - next / (a + b)));
        });
    }

    private void Done() { Refresh(); Edited?.Invoke(); }

    // ---------------------------------------------------------------- what the title bar's buttons and the menus do

    private string _front;

    /// <summary>The panel's tab in front; one that is slid away comes out when asked for (<paramref name="slide"/>).</summary>
    public void Front(string id, bool slide = false)
    {
        _front = id;
        View = View with { Front = id };
        if (Layout.GroupOf(id) is not { } g) return;
        g.Active = id;
        if (slide && !g.Pinned && View.There(id) && !Layout.IsClosed(id)) { Slide(g, true); return; }
        Refresh();
    }

    /// <summary>The place the panel is in stays, or slides away.</summary>
    public void Pin(string id)
    {
        if (Layout.GroupOf(id) is not { } g) return;
        g.Pinned = !g.Pinned;
        SlideBack(false);
        Done();
    }

    public void MoveTo(string id, DockSpot spot)
    {
        // a place that is at a side only because the window is small lives there from the moment something is put beside it
        if (spot.Beside != null && Layout.SideOf(spot.Beside) != spot.Side) Layout.Settle(spot.Beside, spot.Side);
        if (Layout.SideOf(id) != SideOf(id) && id != DockPanels.Tools) Layout.Settle(id, SideOf(id));
        if (id == DockPanels.Tools) Layout.BrushBar = false;
        if (Layout.Move(id, spot, !View.Small)) _front = id;
        SlideBack(false);
        Done();
    }

    // ---------------------------------------------------------------- slid away: the names at the edges

    private DockGroup _out;
    private bool _keep;      // asked for by a click or a key: it waits for the mouse
    private int _gone, _watching, _pointing;
    private const int OutAfter = 120, GoneAfter = 300;

    /// <summary>The panel slid out over the map, or null.</summary>
    public string SlidOut => _plan?.Strips.FirstOrDefault(s => s.Group == _out)?.Active;

    private void FillRail(DockSide side, Border rail, List<DockPlan.StripName> strips)
    {
        rail.IsVisible = strips.Count > 0;
        string text = string.Join("|", strips.Select(s => string.Join(" · ", s.Tabs.Select(NameOf)) + "=" + s.Group.Share.ToString("0.###", CultureInfo.InvariantCulture))) + (_out == null ? "" : "!" + First(_out));
        if (rail.Tag as string == text) return;
        rail.Tag = text;
        bool down = side != DockSide.Bottom;
        var grid = new Grid();
        foreach (var s in strips)
        {
            var g = s.Group;
            int at = grid.Children.Count;
            if (down) grid.RowDefinitions.Add(new RowDefinition(g.Share, GridUnitType.Star)); else grid.ColumnDefinitions.Add(new ColumnDefinition(g.Share, GridUnitType.Star));
            string names = string.Join("  ·  ", s.Tabs.Select(NameOf));
            bool on = g == _out;
            Control label = new TextBlock { Text = names, FontSize = 12, FontWeight = FontWeight.SemiBold, Foreground = on ? Ui.Gold : Ui.Cream, TextTrimming = TextTrimming.CharacterEllipsis };
            if (down) label = new LayoutTransformControl { LayoutTransform = new RotateTransform(side == DockSide.Left ? -90 : 90), Child = label };
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.VerticalAlignment = VerticalAlignment.Center;
            var b = new Button
            {
                Name = "DockStrip_" + s.Active, Classes = { "wc" }, Content = label, Focusable = false, CornerRadius = new CornerRadius(0), Padding = new Thickness(0), MinWidth = 0, MinHeight = 0,
                HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center, Background = Ui.Island2,
                BorderBrush = Ui.Bg, BorderThickness = at == 0 ? default : down ? new Thickness(0, 2, 0, 0) : new Thickness(2, 0, 0, 0),
            };
            AutomationProperties.SetName(b, names);
            ToolTip.SetTip(b, "Point here to slide it out, click to keep it out until you click elsewhere. The pin in its title bar makes it stay.");
            ToolTip.SetShowDelay(b, 1200);
            b.Click += (_, _) => { if (_out == g && _keep) SlideBack(); else Slide(g, true); };
            b.PointerEntered += (_, e) => { var p = e.GetCurrentPoint(b).Properties; if (p.IsLeftButtonPressed || p.IsRightButtonPressed || p.IsMiddleButtonPressed) return; Point(g); };
            b.PointerExited += (_, _) => _pointing++;
            if (down) Grid.SetRow(b, at); else Grid.SetColumn(b, at);
            grid.Children.Add(b);
        }
        rail.Child = grid;
    }

    private void Slide(DockGroup g, bool keep)
    {
        if (_drag != null) return;
        bool same = _out == g;
        _keep = keep || same && _keep;
        _gone = 0;
        if (same) return;
        _out = g;
        Refresh();
        Watch();
    }

    // the mouse rests on a name for a moment (not only on its way across)
    private async void Point(DockGroup g)
    {
        int now = ++_pointing;
        await Task.Delay(OutAfter);
        if (now == _pointing) Slide(g, false);
    }

    /// <summary>What slid out goes back to the edge.</summary>
    public void SlideBack(bool refresh = true)
    {
        _watching++;
        _pointing++;
        if (_out == null) return;
        _out = null;
        if (refresh) Refresh();
    }

    private bool Within(Visual v) => v != null && (SlidOut is { } id && (_frames[id] == v || _frames[id].IsVisualAncestorOf(v)) || _rails.Values.Any(r => r == v || r.IsVisualAncestorOf(v)));

    // the mouse gone from it for a moment, and nothing in it in use: back to the edge
    private async void Watch()
    {
        for (int now = ++_watching; ;)
        {
            await Task.Delay(100);
            if (now != _watching || SlidOut is not { } id) return;
            var f = _frames[id];
            bool on = f.IsPointerOver;
            if (on) _keep = false;
            if (on || _keep || _rails.Values.Any(r => r.IsPointerOver) || Busy() || InUse(f)) _gone = 0;
            else if ((_gone += 100) >= GoneAfter) { SlideBack(); return; }
        }
    }
    private static bool InUse(Control f) => f.IsKeyboardFocusWithin && TopLevel.GetTopLevel(f)?.FocusManager?.GetFocusedElement() is TextBox
        || f.GetVisualDescendants().Any(v => v is ComboBox { IsDropDownOpen: true } or Popup { IsOpen: true } or Button { Flyout.IsOpen: true });

    // ---------------------------------------------------------------- dragged by the title bar

    private (string Panel, Point From)? _held;
    private string _drag;
    private List<DockDrop> _places;
    private TopLevel _keys;

    /// <summary>The panel being dragged, and where it would go if let go now (null: nowhere).</summary>
    public string Dragged => _drag;
    public DockDrop DropNow => _drops.Now;
    public IReadOnlyList<DockDrop> DropPlaces => _places;

    private void Press(DockFrame f, PointerPressedEventArgs e)
    {
        _held = null;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed || f.PanelAt(e.Source) is not { } panel) return;
        _held = (panel, e.GetPosition(this));
    }

    private void Pull(DockFrame f, PointerEventArgs e)
    {
        if (_held is not { } h || _drag != null) return;
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) { _held = null; return; }
        var by = e.GetPosition(this) - h.From;
        if (Math.Abs(by.X) + Math.Abs(by.Y) < 7) return;
        _held = null;
        _drag = h.Panel;
        e.Pointer.Capture(this);   // (from the tab pressed: it is no click any more)
        if (_drag == null) return;
        SlideBack();
        _places = _plan.Drops(_drag, _room);
        _drops.Begin(_places, NameOf(_drag));
        Cursor = new Cursor(StandardCursorType.DragMove);
        _keys = TopLevel.GetTopLevel(this);
        _keys?.AddHandler(KeyDownEvent, DragKey, RoutingStrategies.Tunnel, true);
        DragTo(e.GetPosition(this));
        e.Handled = true;
    }

    private void DragTo(Point p) => _drops.At(p, _places?.FirstOrDefault(d => d.Hit.Contains(p)));
    private void DragKey(object sender, KeyEventArgs e) { if (e.Key == Key.Escape) { EndDrag(); e.Handled = true; } }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_drag == null) return;
        DragTo(e.GetPosition(this));
        e.Handled = true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_drag is not { } panel) return;
        var p = e.GetPosition(this);
        DragTo(p);
        var drop = _drops.Now;
        bool outside = TopLevel.GetTopLevel(this) is { } top && !new Rect(top.ClientSize).Inflate(8).Contains(e.GetPosition(top));
        EndDrag();
        e.Pointer.Capture(null);
        e.Handled = true;
        if (outside) LeftWindow?.Invoke(panel, this.PointToScreen(p));
        else if (drop != null) MoveTo(panel, drop.Spot);
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        if (e.Source == this) EndDrag();
    }

    private void EndDrag()
    {
        if (_drag == null) return;
        _drag = null;
        _drops.End();
        Cursor = null;
        _keys?.RemoveHandler(KeyDownEvent, DragKey);
        _keys = null;
    }

    /// <summary>Over everything while a panel is dragged: the places it may go to, the one under the mouse, its name at the mouse.</summary>
    private sealed class DropLayer : Control
    {
        private IReadOnlyList<DockDrop> _all = Array.Empty<DockDrop>();
        private string _name = "";
        private Point _at;
        public DockDrop Now { get; private set; }

        public void Begin(IReadOnlyList<DockDrop> places, string name) { (_all, _name, Now) = (places, name, null); IsVisible = true; InvalidateVisual(); }
        public void At(Point p, DockDrop now) { (_at, Now) = (p, now); InvalidateVisual(); }
        public void End() { IsVisible = false; Now = null; _all = Array.Empty<DockDrop>(); }

        private static IBrush Gold(double opacity) => new SolidColorBrush(Ui.Gold is ISolidColorBrush b ? b.Color : Colors.Gold, opacity);

        public override void Render(DrawingContext ctx)
        {
            ctx.FillRectangle(new SolidColorBrush(Colors.Black, 0.35), new Rect(Bounds.Size));
            foreach (var d in _all)
            {
                var r = d.Mark.Deflate(4);
                if (r.Width > 4 && r.Height > 4) ctx.DrawRectangle(Gold(0.10), new Pen(Gold(0.45)), r, 6, 6);
            }
            if (Now is { } now)
            {
                var r = now.Show.Deflate(3);
                ctx.DrawRectangle(Gold(0.38), new Pen(Gold(1), 2), r, 6, 6);
                Chip(ctx, now.Text, r.Center, 15, Ui.Gold, Ui.GoldInk, true);
            }
            Chip(ctx, _name, _at + new Point(16, 14), 13, Ui.Head, Ui.Cream, false);
        }

        private static void Chip(DrawingContext ctx, string text, Point at, double size, IBrush back, IBrush ink, bool centred)
        {
            var t = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold), size, ink);
            var box = new Rect(at, new Size(t.Width + 20, t.Height + 10));
            if (centred) box = box.Translate(new Vector(-box.Width / 2, -box.Height / 2));
            ctx.DrawRectangle(back, new Pen(Ui.Line), box, 7, 7);
            ctx.DrawText(t, box.Position + new Point(10, 5));
        }
    }
}
