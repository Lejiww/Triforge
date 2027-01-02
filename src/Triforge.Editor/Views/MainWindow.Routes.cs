using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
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
    private sealed record RouteSubject(string Name, PixelPoint? Start, EventPage Page, bool Link, string Origin, string Problem);

    // A saved route may omit flags or have additional data from another editor.
    // Missing flags use the runtime defaults. Only explicit edits change the record.
    private static int SavedRouteArgument(EventCommand c, int index) => c.N != null && index < c.N.Length ? c.N[index] : index == 0 ? -1 : 0;

    private static void KeepRouteSettings(EventCommand c, List<int> values, string text)
    {
        int lastChange = -1;
        for (int i = 0; i < 4; i++) if (values[i] != SavedRouteArgument(c, i)) lastChange = i;
        if (lastChange >= 0)
        {
            var saved = c.N?.ToList() ?? new List<int>();
            while (saved.Count <= lastChange) saved.Add(SavedRouteArgument(c, saved.Count));
            for (int i = 0; i <= lastChange; i++) saved[i] = values[i];
            c.N = saved.ToArray();
        }
        if (text != (c.T ?? "")) c.T = text;
    }

    private RouteSubject RouteSubjectFor(ScriptEvent owner, EventPage page, int who)
    {
        string map = owner?.Map ?? OpenMapKey;
        if (who == 0)
        {
            if (owner != null && _openEventWindow != null && _eventTestStart is { } test && map == OpenMapKey)
                return new("Link", test, null, true, "draft test start", null);
            if (_project.Start is { } start && map == (start.Room is int room ? EventBook.MapKey(true, room) : EventBook.FieldKey(start.Map)))
                return new("Link", new(start.X, start.Y), null, true, "project start", null);
            return new("Link", null, null, true, null, null);
        }
        var actor = who < 0 || owner?.Id == who ? owner : Script(who);
        if (actor == null || actor.Map != map)
            return new(who < 0 ? "Calling event" : $"Event {who}", null, null, false, null,
                who < 0 ? "The calling event determines the starting tile at runtime." : "This actor is unavailable on this map. OK keeps the saved actor. Choose a replacement in Move to redirect this route.");
        var actorPage = actor == owner ? page ?? owner.Pages.FirstOrDefault() : actor.Pages.FirstOrDefault(p => p.Sprite >= 0) ?? actor.Pages.FirstOrDefault();
        string origin = actor.Pages.Count > 1 && actorPage != null ? $"event placement · page {actor.Pages.IndexOf(actorPage) + 1}" : "event placement";
        string problem = actorPage?.GameBehavior == true ? "Here the game itself moves the character. A move route needs a character moved by the event."
            : actorPage == null || actorPage.Sprite < 0 ? "This page needs an actor appearance before it can follow a move route." : null;
        return new(EventTitle(actor), new(actor.X, actor.Y), actorPage, false, origin, problem);
    }

    /// <summary>The route list and its planned path use the same step strings as the game.</summary>
    private Control RouteSteps(EventWindow w, List<string> steps, RouteSubject subject, string mapKey, Action changed)
    {
        bool link = subject.Link;
        var start = subject.Start;
        string origin = subject.Origin;
        bool pickingStart = link && start == null;
        bool showMap = mapKey != null && mapKey == OpenMapKey && _map.Bitmap != null;
        var map = new RouteMapPreview { Name = "RouteMap", Ground = showMap ? _map.Bitmap : null, Upper = showMap ? _map.Upper : null };
        var heading = new TextBlock { Name = "RouteActor", FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
        var status = EventWindow.Note(""); status.Name = "RoutePosition"; status.FontSize = 13.5;
        status.Foreground = subject.Problem == null ? Ui.Cream : Ui.Gold;
        var list = new ListBox { Name = "RouteStepsList", FontSize = 13, Height = 172 };
        var history = new List<(string[] Steps, int Row)>();
        int playbackGeneration = 0;
        bool playing = false, advancing = false;
        Button play = null, undo = null;
        int Sel() => Math.Clamp(list.SelectedIndex < 0 ? steps.Count : list.SelectedIndex, 0, steps.Count);
        void Stop()
        {
            playbackGeneration++; playing = false; map.PlaybackProgress = 0;
            if (play != null) play.Content = "Replay steps";
        }
        void Position()
        {
            int row = Sel();
            map.Step = row;
            map.CanDraw = !pickingStart && !playing && map.Path?.Before[row] is { } cursor && map.ContainsTile(cursor.Tile) && subject.Problem == null;
            heading.Text = start is { } s ? $"{subject.Name} · {origin} ({s.X}, {s.Y})" : subject.Name;
            if (subject.Problem != null) status.Text = subject.Problem;
            else if (!showMap) status.Text = "Open the event’s map to draw its route.";
            else if (pickingStart) status.Text = "Choose Link’s starting tile for this preview.";
            else if (map.Path?.FirstUnknown is int stop && stop >= 0 && row >= stop)
                status.Text = $"Step {stop + 1} ({steps[stop]}) depends on gameplay. " + (row == stop ? "You can draw up to this step." : "Select an earlier step to draw from a known tile.");
            else if (map.Path?.Before[row] is { } outside && !map.ContainsTile(outside.Tile))
                status.Text = $"Tile {outside.Tile.X}, {outside.Tile.Y} is outside this map. Select an earlier step to continue drawing.";
            else if (map.Path?.Before[row] is { } at)
                status.Text = row < steps.Count ? $"Before step {row + 1} · tile {at.Tile.X}, {at.Tile.Y}"
                    : $"End of route · tile {at.Tile.X}, {at.Tile.Y}";
            else status.Text = "";
            if (play != null) play.IsEnabled = showMap && subject.Problem == null && !pickingStart && steps.Count > 0 && map.Path?.Before[0] != null && map.Path.FirstUnknown != 0;
            if (undo != null) undo.IsEnabled = history.Count > 0;
            map.InvalidateVisual();
        }
        void Fill(int select)
        {
            Stop();
            map.Anchor = start;
            map.Path = new EventRoutePath(steps, subject.Problem == null ? start : null, link, subject.Page?.FixedFacing == true);
            list.Items.Clear();
            for (int i = 0; i < steps.Count; i++)
            {
                string st = steps[i];
                var k = EventRoute.Read(st);
                string line = $"{i + 1}.  {st}" + (k == null ? "   (unknown step, skipped)" : link && !k.Value.Kind.ForLink ? "   (Link skips this)" : "");
                list.Items.Add(new ListBoxItem { Content = line, Padding = new Thickness(8, 3), MinHeight = 0 });
            }
            list.Items.Add(new ListBoxItem { Content = "＋  Add at end", Padding = new Thickness(8, 3), MinHeight = 0 });
            list.SelectedIndex = Math.Clamp(select, 0, steps.Count);
            list.ScrollIntoView(list.SelectedItem);
            Position();
        }
        void Remember()
        {
            history.Add((steps.ToArray(), Sel()));
            if (history.Count > 32) history.RemoveAt(0);
        }
        void Add(IEnumerable<string> additions)
        {
            var walk = additions.ToList();
            if (walk.Count == 0) return;
            Remember();
            int at = Sel(); steps.InsertRange(at, walk); Fill(at + walk.Count); changed();
        }
        void Delete() { int at = Sel(); if (at >= steps.Count) return; Remember(); steps.RemoveAt(at); Fill(at); changed(); }
        void Move(int d)
        {
            int at = Sel(), to = at + d;
            if (at >= steps.Count || to < 0 || to >= steps.Count) return;
            Remember(); (steps[at], steps[to]) = (steps[to], steps[at]);
            Fill(to); changed();
        }
        list.KeyDown += (_, e) => { if (e.Key == Key.Delete) { Delete(); e.Handled = true; } };
        list.SelectionChanged += (_, _) =>
        {
            if (list.SelectedIndex < 0) return;
            if (playing && !advancing) Stop();
            Position();
        };
        undo = EventWindow.Action("Undo", () =>
        {
            if (history.Count == 0) return;
            var previous = history[^1]; history.RemoveAt(history.Count - 1);
            steps.Clear(); steps.AddRange(previous.Steps); Fill(previous.Row); changed();
        }, "Undo the last step edit or map click in this route");
        undo.Name = "RouteUndo";
        var edit = EventWindow.Buttons(
            EventWindow.Action("Delete", Delete, "The step chosen (Delete)"),
            EventWindow.Action("↑", () => Move(-1), "Move the selected step up"), EventWindow.Action("↓", () => Move(1), "Move the selected step down"),
            undo, EventWindow.Action("Clear", () => { if (steps.Count > 0) { Remember(); steps.Clear(); Fill(0); changed(); } }, "Remove every step"));
        edit.Margin = new Thickness(0, 8, 0, 0);
        var sequence = new StackPanel { Spacing = 3, Children = { EventWindow.Head("Route steps"), list, edit } };
        map.Picked += tile =>
        {
            if (!map.ContainsTile(tile)) return;
            Stop();
            if (pickingStart) { start = tile; origin = "preview start"; pickingStart = false; Fill(Sel()); return; }
            Position();
            if (subject.Problem == null && map.Path?.Before[Sel()] is { } from && map.ContainsTile(from.Tile)) Add(EventRoutePath.Walk(from.Tile, tile));
        };
        async Task Replay()
        {
            if (playing) { Stop(); Position(); return; }
            list.SelectedIndex = 0;
            int generation = ++playbackGeneration;
            playing = true; play.Content = "Stop replay"; Position();
            for (int next = 1; next <= steps.Count; next++)
            {
                if (map.Path.Before[next] == null) break;
                long began = Stopwatch.GetTimestamp();
                do
                {
                    await Task.Delay(16);
                    if (playbackGeneration != generation) return;
                    map.PlaybackProgress = Math.Min(1, Stopwatch.GetElapsedTime(began).TotalMilliseconds / 360);
                    map.InvalidateVisual();
                } while (map.PlaybackProgress < 1);
                map.PlaybackProgress = 0;
                advancing = true; list.SelectedIndex = next; advancing = false;
                list.ScrollIntoView(list.SelectedItem);
                if (next == map.Path.FirstUnknown) break;
            }
            Stop(); Position();
        }
        play = EventWindow.Action("Replay steps", () => _ = Replay(), "Step through one pass of the planned route. Test draft runs game timing and collision.");
        play.Name = "RouteReplay";
        var zoom = new ToggleButton { Name = "RouteWholeMap", Content = "Whole map" };
        zoom.IsCheckedChanged += (_, _) => { map.WholeMap = zoom.IsChecked == true; map.InvalidateVisual(); };
        var viewTools = EventWindow.Buttons(play, zoom);
        if (link) viewTools.Children.Add(EventWindow.Action("Set preview start", () => { Stop(); pickingStart = true; Position(); }, "Choose a rehearsal tile for Link. The project and test starts stay as authored."));
        var drawing = new StackPanel { Spacing = 3, Children = { heading, map, viewTools } };
        var composer = new Grid { Name = "RouteComposer", ColumnDefinitions = new ColumnDefinitions("1.4*,12,*") };
        if (showMap) { composer.Children.Add(drawing); Grid.SetColumn(sequence, 2); }
        else { Grid.SetColumnSpan(sequence, 3); }
        composer.Children.Add(sequence);
        if (showMap)
        {
            bool stacked = false;
            composer.SizeChanged += (_, e) =>
            {
                bool narrow = e.NewSize.Width < 510;
                if (stacked == narrow) return;
                stacked = narrow;
                composer.ColumnDefinitions = new ColumnDefinitions(narrow ? "*" : "1.4*,12,*");
                composer.RowDefinitions = new RowDefinitions(narrow ? "Auto,Auto" : "Auto");
                Grid.SetRow(sequence, narrow ? 1 : 0); Grid.SetColumn(sequence, narrow ? 0 : 2);
                map.Height = narrow ? 175 : 212; list.Height = narrow ? 133 : 172;
            };
        }
        async Task LoadArt()
        {
            if (subject.Page is not { Sprite: >= 0 } page) return;
            map.Actor = await SpritePreview(page.Sprite, page.EnemyVariant);
            map.InvalidateVisual();
        }
        _ = LoadArt();
        map.DetachedFromVisualTree += (_, _) => Stop();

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
                    var b = EventWindow.Action(k.Words, () => Add([k.Words]), k.Help + (can ? "" : " (not Link)"));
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
                    if (k.Numbers == 2)
                    {
                        string axis = j == 0 ? "Across (tiles)" : "Down (tiles)";
                        var label = EventWindow.Note(axis);
                        Avalonia.Automation.AutomationProperties.SetName(n, axis);
                        ToolTip.SetTip(n, j == 0 ? "Positive jumps right. Negative jumps left." : "Positive jumps down. Negative jumps up.");
                        nums.Children.Add(new StackPanel { Spacing = 2, Children = { label, n } });
                    }
                    else nums.Children.Add(n);
                }
                string head = k.Words[..k.Words.IndexOf('{')].Trim();
                var add = EventWindow.Action(head, () => Add([EventRoute.Write(k, a, bb)]), k.Help + (can ? "" : " (not Link)"));
                add.IsEnabled = can;
                add.VerticalAlignment = VerticalAlignment.Bottom;
                nums.Children.Insert(0, add);
                if (k.Numbers == 2)
                    row.Children.Add(new StackPanel { Children = { nums, EventWindow.Note("Negative tiles jump left or up.") } });
                else row.Children.Add(nums);
            }
            right.Children.Add(row);
        }
        var layout = new StackPanel { Spacing = 6, Children = { composer, status } };
        if (showMap && subject.Problem == null) layout.Children.Add(EventWindow.Note("Click tiles to add walks, across first. Select a step to insert before it. Replay starts facing down. Test draft uses in-game facing, timing and collision."));
        layout.Children.Add(right);
        Fill(steps.Count);
        return layout;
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
    private async Task EditPageRoute(Window owner, ScriptEvent actor, EventPage p, Action done)
    {
        var steps = (p.Route ?? new()).ToList();
        var win = new EventWindow("Edit movement route", "This event repeats these steps while the page is active. It skips blocked steps.",
            w => new ScrollViewer { Content = RouteSteps(w, steps, RouteSubjectFor(actor, p, -1), actor.Map, () => { }), Margin = new Thickness(18, 0, 18, 8) })
            { Width = 950, Height = 720 };
        if (TestRouteWindow != null) TestRouteWindow(win, steps); else await win.ShowDialog(owner);
        if (!win.Ok || steps.SequenceEqual(p.Route ?? [])) return;
        p.Route = steps;
        done();
    }

    /// <summary>The self test's hand on a route's window (its steps list given).</summary>
    internal Action<EventWindow, List<string>> TestRouteWindow;
}
