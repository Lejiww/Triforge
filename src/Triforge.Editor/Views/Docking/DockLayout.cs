using System.Text.Json;
using System.Text.Json.Serialization;

namespace Triforge.Editor.Views.Docking;

/// <summary>A side of the map a panel can be on.</summary>
internal enum DockSide { Left, Right, Bottom }

/// <summary>Where a panel goes, seen from another one: above it (left of it under the map), below it, as a tab beside it.</summary>
internal enum DockWhere { Before, After, Tab }

/// <summary>A place for a panel: beside the panel named, or (null) at the end of the side.</summary>
internal readonly record struct DockSpot(DockSide Side, string Beside = null, DockWhere Where = DockWhere.After);

/// <summary>The panels that share one place: one alone, or several as tabs.</summary>
internal sealed class DockGroup
{
    public List<string> Panels { get; set; } = new();
    /// <summary>The tab in front.</summary>
    public string Active { get; set; }
    /// <summary>Its part of the side, against the others there.</summary>
    public double Share { get; set; } = 1;
    /// <summary>False: only its name at the edge; it slides out when pointed at or clicked.</summary>
    public bool Pinned { get; set; } = true;
    /// <summary>Under the map only where the window has the room; else above the maps at the side.</summary>
    public bool BesideWhenSmall { get; set; }

    internal DockGroup Copy() => new() { Panels = new(Panels), Active = Active, Share = Share, Pinned = Pinned, BesideWhenSmall = BesideWhenSmall };
}

/// <summary>
/// How the panels round the map are arranged: plain data, and what can be done to it. Nothing here knows a window, so all of it
/// is tested without one. What is on the screen at a size is <see cref="DockPlan"/>, the layouts kept are <see cref="DockStore"/>.
/// </summary>
internal sealed class DockLayout
{
    public List<DockGroup> Left { get; set; } = new();
    public List<DockGroup> Right { get; set; } = new();
    public List<DockGroup> Bottom { get; set; } = new();
    /// <summary>The sides' widths and the bottom's height; 0: the usual size of what is there.</summary>
    public double LeftSize { get; set; }
    public double RightSize { get; set; }
    public double BottomSize { get; set; }
    /// <summary>The panels closed. They keep their place for when they are opened again.</summary>
    public List<string> Closed { get; set; } = new();
    /// <summary>Paint and Generate: "Bar below", the brushes in a bar under the map.</summary>
    public bool BrushBar { get; set; }

    internal const double LeastSize = 120, MostSize = 1600;
    internal static readonly DockSide[] Sides = { DockSide.Left, DockSide.Right, DockSide.Bottom };

    internal List<DockGroup> Groups(DockSide side) => side switch { DockSide.Left => Left, DockSide.Right => Right, _ => Bottom };
    internal double SizeOf(DockSide side) => side switch { DockSide.Left => LeftSize, DockSide.Right => RightSize, _ => BottomSize };
    internal void SetSize(DockSide side, double size)
    {
        size = size <= 0 ? 0 : Math.Clamp(size, LeastSize, MostSize);
        if (side == DockSide.Left) LeftSize = size; else if (side == DockSide.Right) RightSize = size; else BottomSize = size;
    }

    internal DockGroup GroupOf(string panel) => Sides.SelectMany(Groups).FirstOrDefault(g => g.Panels.Contains(panel));
    internal DockSide SideOf(string panel) => Sides.FirstOrDefault(s => Groups(s).Any(g => g.Panels.Contains(panel)));
    internal bool Together(string a, string b) => GroupOf(a) is { } g && g.Panels.Contains(b);
    internal bool IsClosed(string panel) => Closed.Contains(panel);

    /// <summary>The panel put somewhere else. False: it is there already.</summary>
    /// <param name="besideWhenSmall">Under the map: to the side again where the window is small.</param>
    internal bool Move(string panel, DockSpot spot, bool besideWhenSmall = true)
    {
        var from = GroupOf(panel);
        if (from == null || spot.Beside == panel) return false;
        var beside = spot.Beside == null ? null : GroupOf(spot.Beside);
        if (beside != null && !Groups(spot.Side).Contains(beside)) beside = null;   // (gone to another side meanwhile: the end of the side asked for)
        string before = Text();
        if (beside != null && spot.Where == DockWhere.Tab)
        {
            if (beside == from) return false;
            Take(panel);
            beside.Panels.Add(panel);
            beside.Active = panel;
        }
        else
        {
            if (beside == from && from.Panels.Count == 1) return false;
            bool pinned = from.Pinned;
            Take(panel);
            var groups = Groups(spot.Side);
            int at = beside == null ? groups.Count : groups.IndexOf(beside) + (spot.Where == DockWhere.Before ? 0 : 1);
            groups.Insert(at, new DockGroup { Panels = { panel }, Active = panel, Share = DockPanels.Find(panel)?.Share ?? 1, Pinned = pinned,
                BesideWhenSmall = besideWhenSmall && spot.Side == DockSide.Bottom });
        }
        return Text() != before;
    }

    /// <summary>A place that is at this side only because the window is small: from now on it lives there.</summary>
    internal void Settle(string panel, DockSide side)
    {
        var g = GroupOf(panel);
        if (g == null || SideOf(panel) == side) return;
        Groups(SideOf(panel)).Remove(g);
        g.BesideWhenSmall = false;
        Groups(side).Insert(0, g);
    }

    // out of its group; a group left empty goes too
    private void Take(string panel)
    {
        foreach (var side in Sides)
            foreach (var g in Groups(side).Where(g => g.Panels.Remove(panel)).ToArray())
            {
                if (g.Active == panel) g.Active = g.Panels.FirstOrDefault();
                if (g.Panels.Count == 0) Groups(side).Remove(g);
            }
    }

    /// <summary>One place up or down in its side (left or right under the map). False: it is at the end.</summary>
    internal bool Step(string panel, int by)
    {
        var g = GroupOf(panel);
        if (g == null) return false;
        var groups = Groups(SideOf(panel));
        int from = groups.IndexOf(g), to = from + Math.Sign(by);
        if (g.Panels.Count > 1) return Move(panel, new DockSpot(SideOf(panel), g.Panels.First(p => p != panel), by < 0 ? DockWhere.Before : DockWhere.After));   // (out of the tabs)
        if (to < 0 || to >= groups.Count) return false;
        groups.RemoveAt(from);
        groups.Insert(to, g);
        return true;
    }

    internal void Close(string panel) { if (!Closed.Contains(panel)) Closed.Add(panel); }
    internal bool Open(string panel) => Closed.Remove(panel);

    /// <summary>What is on the left goes right, and back.</summary>
    internal void SwapSides() => (Left, Right, LeftSize, RightSize) = (Right, Left, RightSize, LeftSize);

    /// <summary>
    /// Whatever a file held made usable: panels not known are left out, one named twice is kept once, one that is missing gets
    /// the place the usual layout gives it, sizes that make no sense become the usual ones.
    /// </summary>
    internal DockLayout Repair()
    {
        var seen = new HashSet<string>();
        List<DockGroup> Mend(List<DockGroup> groups)
        {
            var kept = new List<DockGroup>();
            foreach (var g in groups ?? new())
            {
                if (g?.Panels == null) continue;
                g.Panels = g.Panels.Where(p => p != null && DockPanels.Find(p) != null && seen.Add(p)).ToList();
                if (g.Panels.Count == 0) continue;
                if (!g.Panels.Contains(g.Active)) g.Active = g.Panels[0];
                g.Share = double.IsFinite(g.Share) && g.Share > 0 ? Math.Clamp(g.Share, 0.05, 50) : 1;
                kept.Add(g);
            }
            return kept;
        }
        (Left, Right, Bottom) = (Mend(Left), Mend(Right), Mend(Bottom));
        double Size(double v) => double.IsFinite(v) && v > 0 ? Math.Clamp(v, LeastSize, MostSize) : 0;
        (LeftSize, RightSize, BottomSize) = (Size(LeftSize), Size(RightSize), Size(BottomSize));
        Closed = (Closed ?? new()).Where(p => p != null && DockPanels.Find(p) != null).Distinct().ToList();
        if (seen.Count < DockPanels.All.Count)
        {
            var usual = DockPanels.Usual();
            foreach (var p in DockPanels.All.Where(p => !seen.Contains(p.Id)))
            {
                var side = usual.SideOf(p.Id);
                var home = usual.GroupOf(p.Id);
                // beside the panels it shares its place with in the usual layout, if they are still together somewhere
                if (home.Panels.Where(o => o != p.Id).Select(GroupOf).FirstOrDefault(g => g != null) is { } friends) { friends.Panels.Add(p.Id); continue; }
                var copy = home.Copy();
                copy.Panels = new() { p.Id };
                copy.Active = p.Id;
                Groups(side).Insert(Math.Min(usual.Groups(side).IndexOf(home), Groups(side).Count), copy);
            }
        }
        return this;
    }

    private static readonly JsonSerializerOptions kText = new() { WriteIndented = false, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault };
    internal string Text() => JsonSerializer.Serialize(this, kText);
    internal DockLayout Copy() => new()
    {
        Left = Left.ConvertAll(g => g.Copy()), Right = Right.ConvertAll(g => g.Copy()), Bottom = Bottom.ConvertAll(g => g.Copy()),
        LeftSize = LeftSize, RightSize = RightSize, BottomSize = BottomSize, Closed = new(Closed), BrushBar = BrushBar,
    };
}
