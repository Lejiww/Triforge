using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Modding;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private GameIndex _storyContext;

    private bool StoryMatches(ScriptEvent e, string query)
    {
        string text = $"{e.Name} {StoryPlace(e)} {StoryKey(e.Id)} " + string.Join(" ", e.Pages.Select(p =>
            $"{p.Scene} {TriggerLabel(p.Trigger)} " + string.Join(" ", p.Commands.Select(c => EventCommands.Describe(c, _book, Word)))));
        return query.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(t => text.Contains(t, StringComparison.OrdinalIgnoreCase));
    }

    private static TextBlock StoryWords(string text, bool heading = false) => new()
    {
        Text = text, TextWrapping = TextWrapping.Wrap, Foreground = heading ? Ui.Gold : Ui.Cream,
        FontSize = heading ? 16 : 13
    };

    // A reading surface, never a synthesized execution order. Real dependencies
    // are labeled; native references remain outside the executable event book.
    private Control StoryOutline(List<ScriptEvent> scripts, List<GameEntry> entries,
        List<(int From, int To, string Label)> edges, Action<int> pick, Action<GameEntry> select,
        Action<string> visit, Action<string> create, Action<string,int> database, GameEntry selected)
    {
        var body = new StackPanel { Name = "StoryOutline", Spacing = 12, Margin = new Thickness(14) };
        body.Children.Add(StoryWords("Story by map", true));
        body.Children.Add(StoryWords("Choose Edit & play on a scene to open its map, actors and actions. Use + Scene here to create one."));
        var keys = scripts.Select(e => e.Map).Concat(entries.Select(e => e.Key ?? "Common"))
            .Append(_storyMap).Distinct().OrderBy(k => k == _storyMap ? 0 : k == "Common" ? 2 : 1)
            .ThenBy(k => StoryMap(k)?.Path ?? k).ToList();
        foreach (string key in keys)
        {
            var here = scripts.Where(e => e.Map == key).ToList();
            var context = entries.Where(e => (e.Key ?? "Common") == key).ToList();
            var map = StoryMap(key);
            var section = new StackPanel { Spacing = 8 };
            var title = StoryWords(map?.Path ?? (key == "Common" ? "Common events" : key), true);
            var tools = new WrapPanel();
            if (map != null)
            {
                tools.Children.Add(GameAction("Show map", () => visit(key)));
                if (StoryWritable(map)) tools.Children.Add(GameAction("+ Scene here", () => create(key), "OutlineNew" + key.Replace(":", "")));
            }
            section.Children.Add(title);
            section.Children.Add(StoryWords($"{here.Count} editable events · {context.Count} game references"));
            section.Children.Add(tools);
            foreach (var s in here)
            {
                var card = new StackPanel { Spacing = 6 };
                card.Children.Add(GameAction($"{EventTitle(s)} · {StoryKey(s.Id)}", () => pick(s.Id), "OutlineEvent" + s.Id));
                var edit=GameAction("Edit & play scene",()=>StoryForm(s),"OutlineEdit"+s.Id);
                edit.Classes.Add("gold");card.Children.Add(edit);
                for (int i = 0; i < s.Pages.Count; i++)
                {
                    int pageIndex = i;
                    var p = s.Pages[i];
                    card.Children.Add(StoryWords($"Page {i + 1} · {TriggerLabel(p.Trigger)}"));
                    if (p.Trigger == EventTrigger.Scene)
                        card.Children.Add(StoryWords((GameScenes.Of(p.Scene)?.Words ?? p.Scene) + "\nNative scene: actors and timing stay in the game; these commands edit its story updates."));
                    var requirements = new List<string>();
                    foreach (int n in new[] { p.Switch1, p.Switch2 }.Distinct().Where(n => n > 0)) requirements.Add(_book.SwitchName(n) + " is on");
                    if (p.Variable > 0) requirements.Add($"{_book.VariableName(p.Variable)} ≥ {p.VariableAtLeast}");
                    if (p.Item >= 0) requirements.Add("Has " + (GameItemChoices(false).FirstOrDefault(x => x.Item1 == p.Item).Item2 ?? $"item {p.Item}"));
                    if (!string.IsNullOrEmpty(p.SelfSwitch)) requirements.Add("Self switch " + p.SelfSwitch + " is on");
                    card.Children.Add(StoryWords(requirements.Count == 0 ? "No page requirements" : "Requires: " + string.Join("; ", requirements)));
                    if (p.Commands.Count == 0) card.Children.Add(StoryWords("No actions yet. Edit this page to write its dialogue and actions."));
                    for (int j = 0; j < p.Commands.Count; j++)
                    {
                        int command = j;
                        if (ReadVoice(p.Commands[j]) != null) continue;
                        card.Children.Add(GameAction($"{j + 1}. {EventCommands.Describe(p.Commands[j], _book, Word)}",
                            () => StoryForm(s, guardPage: pageIndex, expandedCommand: command), $"OutlineAction{s.Id}_{i}_{j}"));
                    }
                    var actions = new WrapPanel();
                    actions.Children.Add(GameAction("Edit page", () => StoryForm(s, guardPage: pageIndex)));
                    actions.Children.Add(GameAction("Continue on another map…", () => NewStoryScene(s.Map, s.Id, pageIndex)));
                    card.Children.Add(actions);
                }
                foreach (var edge in edges.Where(e => e.From == s.Id))
                {
                    var target = StoryNodes().FirstOrDefault(e => e.Id == edge.To);
                    if (target != null) card.Children.Add(GameAction($"{edge.Label} → {EventTitle(target)} · {StoryMap(target.Map)?.Name ?? target.Map}", () => pick(target.Id)));
                }
                section.Children.Add(new Border { Child = card, Background = s.Id == _storyId ? Ui.Sel : Ui.Island, Padding = new Thickness(10), CornerRadius = new CornerRadius(7) });
            }
            foreach (var group in context.GroupBy(e => e.Group))
            {
                var references = new StackPanel { Spacing = 7 };
                void Populate()
                {
                if (references.Children.Count > 0) return;
                foreach (var e in group)
                {
                    var card = new StackPanel { Spacing = 5 };
                    card.Children.Add(GameAction(e.TitleLine + e.Steps, () => select(e)));
                    if (e.Quest || e == selected) card.Children.Add(StoryWords(e.Detail));
                    if (e == selected)
                    {
                        card.Children.Add(StoryWords("Game behavior · Edit shared dialogue below, or use the inspector for character, puzzle and gate controls."));
                        foreach (int line in e.Words.Where(n => n >= 0 && n < (_texts?.Count ?? 0)))
                        {
                            card.Children.Add(StoryWords(_texts.Get(line)));
                            card.Children.Add(GameAction($"Edit shared message 0x{line:X3}", () => database("Texts", line)));
                        }
                    }
                    references.Children.Add(new Border { Child = card, Padding = new Thickness(9), Background = e == selected ? Ui.Sel : Ui.Page, CornerRadius = new CornerRadius(6) });
                }
                }
                // Large object catalogs stay browsable without constructing thousands
                // of controls on entry. Story/quest references are visible immediately.
                if (key == _storyMap || group.Any(e => e.Quest || e == selected)) { Populate(); section.Children.Add(references); }
                else
                {
                    var expand = new Expander { Header = $"{GameGroups[(int)group.Key]} · {group.Count()}", Content = references };
                    expand.Expanding += (_, _) => Populate();
                    section.Children.Add(expand);
                }
            }
            if (here.Count == 0) section.Children.Add(StoryWords("This map has no story events yet. Choose + Scene here to start with dialogue, an arrival scene, or an interaction."));
            body.Children.Add(section);
        }
        return new ScrollViewer { Content = body, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
    }

    private void NewStoryScene(string map, int predecessor = 0, int sourcePage = 0)
    {
        var n = StoryMap(map) ?? StoryMap(_storyMap);
        if (!StoryWritable(n)) return;
        StoryForm(new ScriptEvent { Map = StoryAddress(n), Name = predecessor == 0 ? "New scene" : "Next scene", X = 8, Y = 8,
            Pages = new() { new EventPage { Trigger = EventTrigger.Enter, Through = true, Commands = new() { EventCommand.Say("") } } } },
            fresh: true, predecessor: predecessor, predecessorPage: sourcePage, expandedCommand: 0);
    }
}
