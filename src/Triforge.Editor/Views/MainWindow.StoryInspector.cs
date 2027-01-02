using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // A global switch write may enable or disable a page, or affect a conditional branch.
    // Common events use a separate ID space. Self switches only belong to one event.
    internal List<(int From, int To, string Label)> StoryEdges()
    {
        var nodes = StoryNodes();
        var byId = nodes.ToLookup(e => e.Id);
        var readers = new Dictionary<int, HashSet<int>>();
        void Read(int number, int id)
        {
            if (number <= 0) return;
            if (!readers.TryGetValue(number, out var ids)) readers[number] = ids = new();
            ids.Add(id);
        }
        foreach (var e in nodes)
        foreach (var page in e.Pages)
        {
            Read(page.Switch1, e.Id);
            Read(page.Switch2, e.Id);
            foreach (var c in page.Commands)
            {
                if (c.Op == "if" && c.Arg(0) == 0) Read(c.Arg(1), e.Id);
            }
        }
        var switches = new SortedSet<int>(readers.Keys);
        var edges = new List<(int From, int To, string Label)>();
        var seen = new HashSet<(int, int, string)>();
        void Link(int from, int to, string label)
        {
            if (from != to && seen.Add((from, to, label))) edges.Add((from, to, label));
        }
        foreach (var e in nodes)
        foreach (var page in e.Pages)
        foreach (var c in page.Commands)
        {
            if (c.Op == "common" && c.Arg(0) > 0 && byId.Contains(-c.Arg(0)))
                Link(e.Id, -c.Arg(0), "Call common event");
            if (c.Op == "callevent" && c.Arg(0) > 0)
            {
                var target = byId[c.Arg(0)].FirstOrDefault();
                int n = c.Arg(1);
                if (target != null && n <= target.Pages.Count)
                    Link(e.Id, target.Id, n <= 0 ? "Call · active page" : $"Call · page {n}");
            }
            if (c.Op != "switch") continue;
            int first = c.Arg(0), last = Math.Max(first, c.Arg(1));
            string mode = c.Arg(2) switch { 0 => "off", 2 => "toggle", _ => "on" };
            foreach (int n in switches.GetViewBetween(first, last))
            {
                string label = $"Switch {n} · {mode}";
                if (_book.SwitchName(n) is { Length: > 0 } name) label += $" · {name}";
                foreach (int id in readers[n]) Link(e.Id, id, label);
            }
        }
        RelatedStoryEvents(nodes, Link);
        return edges;
    }

    private Control StoryInspector(ScriptEvent s, List<(int From, int To, string Label)> edges,
        Action<int> select, Action edit, Action locate)
    {
        static TextBlock Line(string value, IBrush color, double size = 13) => new()
        {
            Text = value, Foreground = color, FontSize = size, TextWrapping = TextWrapping.Wrap
        };
        var body = new StackPanel { Name = "StoryInspector", Spacing = 8 };
        if (s == null)
        {
            body.Children.Add(Line("Select an event to see its pages and connections.", Ui.Muted));
            return body;
        }
        body.Children.Add(Line(EventTitle(s), Ui.Gold, 18));
        if (VoiceOf(s) is { } voice) body.Children.Add(Line($"{voice.Name}  /  {voice.Habit}", Ui.Ok));
        body.Children.Add(Line(StoryPlace(s), Ui.Muted, 12));
        var open = new Button { Name = "StoryEdit", Content = Ui.WithText(Ui.Edit, "Advanced", 15), Margin = new Thickness(0, 0, 6, 4) };
        var find = new Button { Name = "StoryLocate", Content = Ui.WithText(Ui.Map, "Locate", 15) };
        find.IsVisible = s.Id > 0;
        open.Click += (_, _) => edit();
        find.Click += (_, _) => locate();
        var buttons = new WrapPanel();
        var quick = new Button { Name = "StoryQuick", Content = _npcStudio ? "Edit" : "Edit & play this scene", Classes = { "gold" }, Margin = new Thickness(0, 0, 4, 4) };
        quick.Click += (_, _) => { if (_storyView == null) ShowStory(s.Id); StoryForm(s); };
        ToolTip.SetTip(quick, "Open the map, actors and action sequence. Edit, preview, then apply your changes.");
        ToolTip.SetTip(open, "Open the full command editor for branches, movement routes and complex actions.");
        ToolTip.SetTip(find, "Show this event on its map.");
        buttons.Children.Add(quick);
        buttons.Children.Add(open);
        buttons.Children.Add(find);
        body.Children.Add(buttons);
        if (!_npcStudio) body.Children.Add(Line("Start here: Edit & play this scene opens its visual editor. Select an actor or action there to change it.", Ui.Cream));
        if (s.Pages.Any(p => p.Trigger == EventTrigger.Scene))
            body.Children.Add(Line("Original scene · The game controls timing and movement. Edit the story updates here. Original dialogue and gifts may be shared.", Ui.Gold));
        else if (s.Id < 0)
            body.Children.Add(Line("Common event · A change counts wherever this event is called.", Ui.Gold));
        else if (NpcRole(s) is string role)
            body.Children.Add(Line(role == "Shopkeeper" ? "Edit this shop’s greeting, stock and prices. Locate shows its map." : "Edit this person’s dialogue and actions. Locate shows their map.", Ui.Cream));

        var byId = StoryNodes().ToLookup(e => e.Id);
        if (!_npcStudio && StoryStatePreview(s,edges,select) is {} preview) body.Children.Add(preview);
        var connected = edges.Where(x => x.From == s.Id || x.To == s.Id).ToList();
        if (connected.Count == 0) body.Children.Add(Line("No calls, state dependencies or mapped routes found.", Ui.Muted, 12));
        foreach (bool outgoing in new[] { false, true })
        {
            var groups = connected.Where(x => outgoing ? x.From == s.Id : x.To == s.Id)
                .GroupBy(x => outgoing ? x.To : x.From).ToList();
            if (groups.Count == 0) continue;
            body.Children.Add(Line(outgoing ? "Outgoing" : "Incoming", Ui.Gold, 14));
            foreach (var group in groups)
            {
                int id = group.Key;
                if (byId[id].FirstOrDefault() is not { } other) continue;
                var text = new StackPanel { Spacing = 3 };
                text.Children.Add(Line($"{EventTitle(other)} · {StoryKey(id)}", Ui.Cream));
                text.Children.Add(Line(StoryPlace(other),Ui.Muted,12));
                foreach (var edge in group) text.Children.Add(Line(edge.Label, LinkInk(edge.Label), 12));
                var link = new Button
                {
                    Content = text, HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Stretch
                };
                ToolTip.SetTip(link, $"{other.Map} · ({other.X}, {other.Y})");
                link.Click += (_, _) => select(id);
                body.Children.Add(link);
            }
        }

        if (s.Pages.Count > 1) body.Children.Add(Line("The last page whose conditions all match runs.", Ui.Muted, 12));
        for (int i = 0; i < s.Pages.Count; i++)
        {
            var page = s.Pages[i];
            var lines = new StackPanel { Spacing = 5 };
            string trigger = page.Trigger == EventTrigger.Scene ? $"Scene · {page.Scene}" : TriggerLabel(page.Trigger);
            lines.Children.Add(EventRow(s,$"Page {i + 1} · {trigger}",page,true));
            if (page.Trigger == EventTrigger.Scene && GameScenes.Of(page.Scene) is { } scene)
            {
                lines.Children.Add(Line(scene.Words, Ui.Cream));
                lines.Children.Add(Line("The game controls the actors and timing. Calling commands alone won't replay the scene.", Ui.Muted, 12));
                if (!GameScenes.AtOnce(page.Commands))
                    lines.Children.Add(Line("Timing risk. This list may delay all story changes.", Ui.Bad));
                var original = scene.Commands();
                bool same = original.Count == page.Commands.Count && original.Zip(page.Commands)
                    .All(pair => pair.First.Op == pair.Second.Op && pair.First.N.SequenceEqual(pair.Second.N) &&
                        (pair.First.T ?? "") == (pair.Second.T ?? ""));
                lines.Children.Add(Line(same ? "Original commands" : "Modified commands", same ? Ui.Ok : Ui.Gold));
                if (!same)
                {
                    var previous = new StackPanel { Spacing = 4 };
                    foreach (var command in original)
                        previous.Children.Add(Line(EventCommands.Describe(command, _book, Word), Ui.Muted, 12));
                    previous.Children.Add(Line("To restore this list, open Advanced and choose Back to the game's.", Ui.Cream, 12));
                    lines.Children.Add(new Expander { Header = "Compare original", Content = previous });
                }
            }
            var conditions = new List<string>();
            foreach (int n in new[] { page.Switch1, page.Switch2 }.Distinct().Where(n => n > 0))
                conditions.Add($"Switch {n} {_book.SwitchName(n)}".TrimEnd() + " is on");
            if (page.Variable > 0)
                conditions.Add($"Variable {page.Variable} {_book.VariableName(page.Variable)}".TrimEnd() + $" ≥ {page.VariableAtLeast}");
            if (page.SelfSwitch is { Length: 1 }) conditions.Add($"Self switch {page.SelfSwitch} is on");
            if (page.Item >= 0)
                conditions.Add("Has " + (GameItemChoices(false).FirstOrDefault(x => x.Item1 == page.Item).Item2 ?? $"item {page.Item}"));
            lines.Children.Add(Line(conditions.Count == 0 ? "No conditions" : string.Join("\n", conditions), Ui.Muted, 12));
            if (page.Commands.Count == 0) lines.Children.Add(Line("No commands", Ui.Muted, 12));
            int depth = 0;
            for (int j = 0; j < page.Commands.Count; j++)
            {
                var c = page.Commands[j];
                if (ReadVoice(c) != null) continue;
                int indent = depth - (c.Op is "else" or "when" or "end" ? 1 : 0);
                var cmd = Line($"{j + 1}.  {EventCommands.Describe(c, _book, Word)}", Ui.Cream);
                cmd.Margin = new Thickness(Math.Clamp(indent, 0, 5) * 9, 0, 0, 0);
                lines.Children.Add(cmd);
                if (EventCommands.Kind(c.Op)?.OpensBlock == true) depth++;
                if (c.Op == "end") depth = Math.Max(0, depth - 1);
                if (c.Op == "common" && (c.Arg(0) <= 0 || !byId.Contains(-c.Arg(0))))
                    lines.Children.Add(Line($"Missing common event C{c.Arg(0)}", Ui.Bad, 12));
                if (c.Op == "callevent")
                {
                    var target = c.Arg(0) == 0 ? s : byId[c.Arg(0)].FirstOrDefault();
                    if (target == null) lines.Children.Add(Line($"Missing event #{c.Arg(0)}", Ui.Bad, 12));
                    else if (c.Arg(1) > target.Pages.Count) lines.Children.Add(Line($"Missing page {c.Arg(1)} on #{target.Id}", Ui.Bad, 12));
                }
            }
            body.Children.Add(new Border { Padding = new Thickness(10), CornerRadius = new CornerRadius(9), Background = Ui.Island, Child = lines });
        }
        return body;
    }
}
