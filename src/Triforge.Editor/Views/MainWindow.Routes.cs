using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// Move routes (the plan's phase 6.B, RPG Maker's "Set move route"): the steps of a route in a list (one a line, in
/// words), the steps to add as buttons by group - Move (a tile up, down, left, right, forward, at random, toward or away
/// from Link, a jump), Face (a way, Link, a turn), Other (a wait, the speed, through, stepping, fixed facing, hidden) -,
/// each added above the line chosen; deleted, moved up and down. Link takes the steps he can (the others greyed). Used
/// by the command "Set a move route" and by a page that follows its own route.
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>The steps of a route, edited in place (<paramref name="changed"/> after each change).</summary>
    private Control RouteSteps(EventWindow w, List<string> steps, bool link, Action changed)
    {
        var list = new ListBox { FontSize = 13.5, FontFamily = new FontFamily("Consolas, Menlo, monospace"), Background = new SolidColorBrush(Color.Parse("#150d12")), MinHeight = 260 };
        void Fill(int select)
        {
            list.Items.Clear();
            foreach (var st in steps)
            {
                var k = EventRoute.Read(st);
                string line = "◇ " + st + (k == null ? "   (not a step: skipped)" : link && !k.Value.Kind.ForLink ? "   (Link skips it)" : "");
                list.Items.Add(new ListBoxItem { Content = line, Padding = new Thickness(8, 3), MinHeight = 0, Foreground = new SolidColorBrush(Color.Parse(k == null || link && !k.Value.Kind.ForLink ? "#9b8a93" : "#f7ece2")) });
            }
            list.Items.Add(new ListBoxItem { Content = "◇", Padding = new Thickness(8, 3), MinHeight = 0, Foreground = new SolidColorBrush(Color.Parse("#d9c9d0")) });
            list.SelectedIndex = Math.Clamp(select, 0, steps.Count);
        }
        Fill(steps.Count);
        int Sel() => Math.Clamp(list.SelectedIndex < 0 ? steps.Count : list.SelectedIndex, 0, steps.Count);
        void Add(string step) { int at = Sel(); steps.Insert(at, step); Fill(at + 1); changed(); }
        void Delete() { int at = Sel(); if (at >= steps.Count) return; steps.RemoveAt(at); Fill(at); changed(); }
        void Move(int d)
        {
            int at = Sel(), to = at + d;
            if (at >= steps.Count || to < 0 || to >= steps.Count) return;
            (steps[at], steps[to]) = (steps[to], steps[at]);
            Fill(to); changed();
        }
        list.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Delete) { Delete(); e.Handled = true; } };
        var edit = EventWindow.Buttons(
            EventWindow.Action("Delete", Delete, "The step chosen (Delete)"),
            EventWindow.Action("↑", () => Move(-1), "Up"), EventWindow.Action("↓", () => Move(1), "Down"),
            EventWindow.Action("Clear", () => { steps.Clear(); Fill(0); changed(); }, "Every step taken away"));
        edit.Margin = new Thickness(0, 8, 0, 0);
        var left = new DockPanel { MinWidth = 300 };
        DockPanel.SetDock(edit, Dock.Bottom);
        left.Children.Add(edit);
        left.Children.Add(list);

        // the steps to add, by group (a step with numbers: its numbers beside it)
        var right = new StackPanel { Spacing = 6 };
        foreach (var group in new[] { "Move", "Face", "Other" })
        {
            right.Children.Add(EventWindow.Head(group));
            var row = new WrapPanel();
            foreach (var k in EventRoute.Kinds.Where(k => k.Group == group))
            {
                bool can = !link || k.ForLink;
                if (k.Numbers == 0)
                {
                    var b = EventWindow.Action(k.Words, () => Add(k.Words), k.Help + (can ? "" : " (not Link)"));
                    b.IsEnabled = can;
                    b.Margin = new Thickness(0, 0, 6, 6);
                    row.Children.Add(b);
                    continue;
                }
                // its numbers, then the button that adds it
                int a = k.Default, bb = k.Default;
                var nums = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Margin = new Thickness(0, 0, 12, 6) };
                for (int i = 0; i < k.Numbers; i++)
                {
                    int j = i;
                    var n = w.Number(k.Default, k.Min, k.Max, v => { if (j == 0) a = v; else bb = v; });
                    n.Width = 92;
                    n.IsEnabled = can;
                    nums.Children.Add(n);
                }
                string head = k.Words[..k.Words.IndexOf('{')].Trim();
                var add = EventWindow.Action(head, () => Add(EventRoute.Write(k, a, bb)), k.Help + (can ? "" : " (not Link)"));
                add.IsEnabled = can;
                nums.Children.Insert(0, add);
                row.Children.Add(nums);
            }
            right.Children.Add(row);
        }
        right.Children.Add(EventWindow.Note(link
            ? "Link walks a tile at a time the game's way (its walls stop him); he can also face, turn, wait, hide."
            : "Each step is added above the line chosen. A tile is 16 pixels; a wall (or Link) stops a step unless it goes through."));
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,14,1.2*") };
        g.Children.Add(left);
        var sv = new ScrollViewer { Content = right, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        Grid.SetColumn(sv, 2);
        g.Children.Add(sv);
        return g;
    }

    /// <summary>Who a move route moves: this event (when there is one), Link, or another event of the same map.</summary>
    private List<(int, string)> RouteTargets(ScriptEvent ev)
    {
        var l = new List<(int, string)>();
        if (ev != null) l.Add((-1, "This event"));
        l.Add((0, "Link"));
        string map = ev?.Map ?? OpenMapKey;
        foreach (var e in _book.Events.Where(e => e.Map == map && e != ev)) l.Add((e.Id, string.IsNullOrEmpty(e.Name) ? $"Event {e.Id}" : e.Name));
        return l;
    }

    /// <summary>A page's own route in its window: its steps, OK keeps them.</summary>
    private async Task EditPageRoute(Window owner, EventPage p, Action done)
    {
        var steps = (p.Route ?? new()).ToList();
        var win = new EventWindow("Its route", "The steps it follows over and over while this page is at work (a blocked step is skipped)",
            w => RouteSteps(w, steps, false, () => { })) { Width = 1000, Height = 640 };
        if (TestRouteWindow != null) TestRouteWindow(win, steps); else await win.ShowDialog(owner);
        if (!win.Ok) return;
        p.Route = steps;
        done();
    }

    /// <summary>The self test's hand on a route's window (its steps list given).</summary>
    internal Action<EventWindow, List<string>> TestRouteWindow;
}
