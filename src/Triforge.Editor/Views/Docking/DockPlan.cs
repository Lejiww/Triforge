using Avalonia;

namespace Triforge.Editor.Views.Docking;

/// <summary>What the window is at this moment: what a layout is laid out for.</summary>
/// <param name="Room">The room for the map and the panels round it.</param>
/// <param name="Small">A small window: what may leave the bottom does (<see cref="DockGroup.BesideWhenSmall"/>).</param>
/// <param name="There">The panel has something to show now.</param>
/// <param name="ToolsBelow">"Bar below" in Build and Generate: the tools under the map, wherever they live.</param>
/// <param name="Front">The panel last asked for: in front where panels had to become tabs.</param>
internal sealed record DockView(Size Room, bool Small, Func<string, bool> There, bool ToolsBelow = false, string Front = null, bool MapAlone = false);

/// <summary>A place for a panel being dragged: where the mouse finds it, what lights up, where the panel would be, what it is called.</summary>
internal sealed record DockDrop(DockSpot Spot, Rect Hit, Rect Mark, Rect Show, string Text);

/// <summary>
/// A layout on the screen: which panels are seen and where each part is, in the pixels of the room given. Only arithmetic. The
/// map keeps its room whatever the layout says (<see cref="LeastMap"/>), and nothing is left out because there is too little:
/// sides get narrower, and panels that would be too low to use become tabs of one another.
/// </summary>
internal sealed class DockPlan
{
    public const double Edge = 7, Split = 5, Strip = 24, Title = 28, LeastHigh = 130, LeastBelow = 220, MostWide = 640;

    /// <summary>One place with its tabs. <paramref name="Groups"/>: the layout's own groups in it (more than one where they became tabs).</summary>
    public sealed record Frame(IReadOnlyList<DockGroup> Groups, DockSide Side, Rect Place, IReadOnlyList<string> Tabs, string Active)
    {
        public DockGroup Group => Groups[0];
    }
    /// <summary>The line between two places of one side.</summary>
    public sealed record SplitLine(DockSide Side, Frame First, Frame Second, Rect Place);
    /// <summary>A name at the edge; <paramref name="Out"/> is where it slides out to.</summary>
    public sealed record StripName(DockGroup Group, DockSide Side, Rect Place, Rect Out, IReadOnlyList<string> Tabs, string Active);

    public Rect Map { get; private set; }
    public List<Frame> Frames { get; } = new();
    public List<(DockSide Side, Rect Place)> Edges { get; } = new();
    public List<SplitLine> Splits { get; } = new();
    public List<StripName> Strips { get; } = new();

    private sealed record Piece(List<DockGroup> Groups, List<string> Tabs, string Active);

    /// <summary>The side a panel is on at this size (whether it is seen or not).</summary>
    public static DockSide SideOf(DockLayout layout, DockView view, string panel)
    {
        if (panel == DockPanels.Tools && view.ToolsBelow) return DockSide.Bottom;
        var side = layout.SideOf(panel);
        return side == DockSide.Bottom && view.Small && layout.GroupOf(panel) is { BesideWhenSmall: true } ? SmallSide(layout) : side;
    }
    // where the maps are; under the map themselves: the left
    private static DockSide SmallSide(DockLayout layout) => layout.SideOf(DockPanels.Maps) is var s && s == DockSide.Bottom ? DockSide.Left : s;

    private static double LeastMap(double width) => Math.Min(340, width * 0.4);

    /// <summary>The most the bottom takes of this height.</summary>
    public static double MostBelow(double height) => Math.Max(LeastHigh, Math.Min(height * 0.45, height - 210));

    public static DockPlan Of(DockLayout layout, DockView view)
    {
        var plan = new DockPlan();
        var (w, h) = (Math.Max(0, view.Room.Width), Math.Max(0, view.Room.Height));
        if (view.MapAlone || w < 1 || h < 1) { plan.Map = new Rect(0, 0, w, h); return plan; }

        // what is there, side by side: the layout's groups less what has nothing to show
        var pieces = DockLayout.Sides.ToDictionary(s => s, _ => new List<Piece>());
        bool Seen(string p) => !layout.IsClosed(p) && view.There(p);
        foreach (var side in DockLayout.Sides)
            foreach (var g in layout.Groups(side))
            {
                var tabs = g.Panels.Where(p => Seen(p) && !(view.ToolsBelow && p == DockPanels.Tools)).ToList();
                if (tabs.Count == 0) continue;
                var piece = new Piece(new() { g }, tabs, tabs.Contains(g.Active) ? g.Active : tabs[0]);
                if (side == DockSide.Bottom && view.Small && g.BesideWhenSmall) pieces[SmallSide(layout)].Insert(0, piece);
                else pieces[side].Add(piece);
            }
        if (view.ToolsBelow && Seen(DockPanels.Tools))
            pieces[DockSide.Bottom].Add(new Piece(new() { new DockGroup { Panels = { DockPanels.Tools }, Active = DockPanels.Tools, Share = 3 } }, new() { DockPanels.Tools }, DockPanels.Tools));

        List<Piece> Stay(DockSide s) => pieces[s].Where(p => p.Groups[0].Pinned).ToList();
        List<Piece> Away(DockSide s) => pieces[s].Where(p => !p.Groups[0].Pinned).ToList();
        double StripOf(DockSide s) => Away(s).Count > 0 ? Strip : 0;

        // under the map: the whole width
        double below = Stay(DockSide.Bottom).Count == 0 ? 0 : Math.Clamp(Wish(DockSide.Bottom, Stay(DockSide.Bottom)), LeastHigh, MostBelow(h - StripOf(DockSide.Bottom)));
        double high = Math.Max(0, h - below - StripOf(DockSide.Bottom));

        // the sides: as wide as they want to be, less when the map would have too little
        double Wish(DockSide s, List<Piece> there)
        {
            double size = layout.SizeOf(s);
            if (s == DockSide.Bottom) return size > 0 ? size : there.Max(p => DockPanels.Find(p.Active).Height);
            double least = there.Max(p => p.Tabs.Max(t => DockPanels.Find(t).Least));
            return Math.Clamp(size > 0 ? size : there.Max(p => Usual(p.Active)), least, MostWide);
        }
        double Usual(string panel) => panel == DockPanels.Inspector && w < 1100 ? 320 : DockPanels.Find(panel).Width;
        double left = Stay(DockSide.Left).Count == 0 ? 0 : Wish(DockSide.Left, Stay(DockSide.Left));
        double right = Stay(DockSide.Right).Count == 0 ? 0 : Wish(DockSide.Right, Stay(DockSide.Right));
        double free = Math.Max(0, w - StripOf(DockSide.Left) - StripOf(DockSide.Right) - LeastMap(w));
        if (left + right > free) { double by = free / (left + right); left *= by; right *= by; }

        double mapLeft = StripOf(DockSide.Left) + left, mapRight = w - StripOf(DockSide.Right) - right;
        plan.Map = new Rect(mapLeft, 0, Math.Max(0, mapRight - mapLeft), high);
        void Line(DockSide s, Rect r) => plan.Edges.Add((s, r));
        if (left > 0) { Line(DockSide.Left, new Rect(mapLeft - Edge, 0, Edge, high)); plan.Stack(DockSide.Left, Stay(DockSide.Left), new Rect(StripOf(DockSide.Left), 0, Math.Max(0, left - Edge), high), view.Front); }
        if (right > 0) { Line(DockSide.Right, new Rect(mapRight, 0, Edge, high)); plan.Stack(DockSide.Right, Stay(DockSide.Right), new Rect(mapRight + Edge, 0, Math.Max(0, right - Edge), high), view.Front); }
        if (below > 0) { Line(DockSide.Bottom, new Rect(0, high, w, Edge)); plan.Stack(DockSide.Bottom, Stay(DockSide.Bottom), new Rect(0, high + Edge, w, Math.Max(0, below - Edge)), view.Front); }

        // the names at the edges: each as long as its part of the side, so that the mouse finds it easily
        foreach (var s in DockLayout.Sides)
        {
            var away = Away(s);
            if (away.Count == 0) continue;
            double length = s == DockSide.Bottom ? w : high, sum = away.Sum(p => p.Groups[0].Share), at = 0;
            double wish = s == DockSide.Bottom ? Math.Clamp(Wish(s, away), LeastHigh, Math.Max(LeastHigh, h * 0.6)) : Math.Min(Wish(s, away), Math.Max(0, w * 0.6));
            foreach (var p in away)
            {
                double part = length * p.Groups[0].Share / sum;
                var (place, slid) = s switch
                {
                    DockSide.Left => (new Rect(0, at, Strip, part), new Rect(Strip, 0, wish, high)),
                    DockSide.Right => (new Rect(w - Strip, at, Strip, part), new Rect(w - Strip - wish, 0, wish, high)),
                    _ => (new Rect(at, h - Strip, part, Strip), new Rect(0, Math.Max(0, h - Strip - wish), w, Math.Min(wish, h - Strip))),
                };
                plan.Strips.Add(new StripName(p.Groups[0], s, place, slid, p.Tabs, p.Active));
                at += part;
            }
        }
        return plan;
    }

    // one side's places, one after the other, each with its part
    private void Stack(DockSide side, List<Piece> pieces, Rect room, string front)
    {
        bool down = side != DockSide.Bottom;
        double length = down ? room.Height : room.Width, least = down ? LeastHigh : LeastBelow;
        pieces = pieces.ToList();
        while (pieces.Count > 1 && (length - Split * (pieces.Count - 1)) / pieces.Count < least)
        {
            // too little for all of them one after the other: the last two in one place, as tabs
            var (a, b) = (pieces[^2], pieces[^1]);
            pieces.RemoveRange(pieces.Count - 2, 2);
            var tabs = a.Tabs.Concat(b.Tabs).ToList();
            pieces.Add(new Piece(a.Groups.Concat(b.Groups).ToList(), tabs, tabs.Contains(front) ? front : a.Active));
        }
        double rest = length - Split * (pieces.Count - 1);
        var parts = Parts(pieces.Select(p => p.Groups.Max(g => g.Share)).ToArray(), rest, Math.Min(least, rest / pieces.Count));
        double at = down ? room.Y : room.X;
        Frame last = null;
        for (int i = 0; i < pieces.Count; i++)
        {
            Rect Cut(double from, double size) => down ? new Rect(room.X, from, room.Width, size) : new Rect(from, room.Y, size, room.Height);
            var frame = new Frame(pieces[i].Groups, side, Cut(at, parts[i]), pieces[i].Tabs, pieces[i].Active);
            Frames.Add(frame);
            if (last != null) Splits.Add(new SplitLine(side, last, frame, Cut(at - Split, Split)));
            at += parts[i] + Split;
            last = frame;
        }
    }

    /// <summary>A length shared out, nobody under the least.</summary>
    internal static double[] Parts(double[] shares, double length, double least)
    {
        var parts = new double[shares.Length];
        var open = Enumerable.Range(0, shares.Length).ToList();
        double rest = length;
        while (open.Count > 0)
        {
            double sum = open.Sum(i => shares[i]);
            var low = open.Where(i => rest * shares[i] / sum < least - 0.01).ToList();
            if (low.Count == 0) { foreach (int i in open) parts[i] = rest * shares[i] / sum; break; }
            foreach (int i in low) { parts[i] = least; open.Remove(i); }
            rest -= least * low.Count;
        }
        return parts;
    }

    // ---------------------------------------------------------------- where a panel may go

    /// <summary>The places the panel may be let go on, the first that holds the mouse counts.</summary>
    public List<DockDrop> Drops(string panel, Size room)
    {
        var drops = new List<DockDrop>();
        foreach (var f in Frames)
        {
            bool alone = f.Tabs.Count == 1 && f.Active == panel, mine = f.Tabs.Contains(panel);
            if (alone) continue;
            string other = f.Active != panel ? f.Active : f.Tabs.First(t => t != panel), name = DockPanels.NameOf(other);
            var r = f.Place;
            bool down = f.Side != DockSide.Bottom;
            double part = (down ? r.Height : r.Width) * 0.3;
            var (first, second) = down
                ? (new Rect(r.X, r.Y + Title, r.Width, Math.Max(0, part - Title / 2)), new Rect(r.X, r.Bottom - part, r.Width, part))
                : (new Rect(r.X, r.Y + Title, part, Math.Max(0, r.Height - Title)), new Rect(r.Right - part, r.Y + Title, part, Math.Max(0, r.Height - Title)));
            var (half, half2) = down
                ? (new Rect(r.X, r.Y, r.Width, r.Height / 2), new Rect(r.X, r.Y + r.Height / 2, r.Width, r.Height / 2))
                : (new Rect(r.X, r.Y, r.Width / 2, r.Height), new Rect(r.X + r.Width / 2, r.Y, r.Width / 2, r.Height));
            drops.Add(new DockDrop(new DockSpot(f.Side, other, DockWhere.Before), first, first, half, (down ? "Above " : "Left of ") + name));
            drops.Add(new DockDrop(new DockSpot(f.Side, other, DockWhere.After), second, second, half2, (down ? "Below " : "Right of ") + name));
            var middle = down ? new Rect(r.X, first.Bottom, r.Width, Math.Max(0, second.Y - first.Bottom)) : new Rect(first.Right, r.Y + Title, Math.Max(0, second.X - first.Right), first.Height);
            if (!mine) drops.Add(new DockDrop(new DockSpot(f.Side, other, DockWhere.Tab), r, middle, r, "A tab beside " + name));
        }
        // over the map: its left, its right and its lower part stand for the sides
        var m = Map;
        bool Only(DockSide s) => Frames.Count(f => f.Side == s) == 1 && Frames.First(f => f.Side == s) is { Tabs.Count: 1 } f && f.Active == panel;
        void Side(DockSide s, Rect hit, Rect show, string text) { if (!Only(s)) drops.Add(new DockDrop(new DockSpot(s), hit, hit, EndOf(s) ?? show, text)); }
        var info = DockPanels.Find(panel);
        double wide = Math.Min(info?.Width ?? 312, m.Width / 2), tall = Math.Min(info?.Height ?? 260, m.Height / 2);
        Side(DockSide.Bottom, new Rect(m.X + m.Width * 0.3, m.Y + m.Height * 0.66, m.Width * 0.4, m.Height * 0.34), new Rect(0, m.Bottom - tall, room.Width, tall), "Under the map");
        Side(DockSide.Left, new Rect(m.X, m.Y, m.Width * 0.3, m.Height), new Rect(m.X, m.Y, wide, m.Height), "At the left");
        Side(DockSide.Right, new Rect(m.Right - m.Width * 0.3, m.Y, m.Width * 0.3, m.Height), new Rect(m.Right - wide, m.Y, wide, m.Height), "At the right");
        return drops;
    }

    // after the last one of a side that has some
    private Rect? EndOf(DockSide side)
    {
        if (Frames.LastOrDefault(f => f.Side == side) is not { } last) return null;
        var r = last.Place;
        return side == DockSide.Bottom ? new Rect(r.X + r.Width / 2, r.Y, r.Width / 2, r.Height) : new Rect(r.X, r.Y + r.Height / 2, r.Width, r.Height / 2);
    }

    /// <summary>The same places with the same tabs (their sizes may differ): nothing to build anew.</summary>
    public bool SameShape(DockPlan other) => other != null && Shape() == other.Shape();
    private string Shape() => string.Join("|", Frames.Select(f => $"{f.Side}:{string.Join(",", f.Tabs)}:{f.Active}")) + "#" + string.Join("|", Strips.Select(s => $"{s.Side}:{string.Join(",", s.Tabs)}:{s.Active}"));
}
