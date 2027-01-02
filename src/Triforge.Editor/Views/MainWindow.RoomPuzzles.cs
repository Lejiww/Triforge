using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal int _puzzleRoom = -1;
    internal int _puzzleSlot;
    private static readonly byte[] PuzzleRecipes = [51, 62, 22, 23, 39, 10, 50, 19, 60, 0];
    private static string PuzzleName(byte tag) => tag switch
    {
        0 => "Empty slot",
        39 => "Switch / chest",
        51 => "Light torches / shutters",
        62 => "Light torches / chest",
        22 => "Hold switch / shutters",
        23 => "Toggle switch / shutters",
        10 => "Clear room / shutters",
        50 => "Clear room / chest",
        19 => "Move block / shutters",
        60 => "Move block / chest",
        _ => System.Text.RegularExpressions.Regex.Replace(((RoomTag)tag).ToString(), "(?<=[a-z])(?=[A-Z])", " ")
    };

    internal bool SetPuzzle(MapNode room, int slot, byte expected, byte value)
    {
        if (room?.Kind != MapKind.Room || slot is < 0 or > 1 || !PuzzleRecipes.Contains(value)
            || expected == value || !_ro.Has(room.Id)) return false;
        var h = _props.Header(room.Id);
        if (h[5 + slot] != expected || value != 0 && h[6 - slot] == value) return false;
        var step = Begin($"Puzzle in {room.Name} / slot {slot + 1}", new[] { "props" }, room, session: false);
        h[5 + slot] = value;
        _props.SetHeader(room.Id, h);
        End(step);
        _drawn.Remove((MapKind.Room, room.Id));
        return true;
    }

    private void BuildRoomPuzzles()
    {
        static TextBlock Note(string text, IBrush ink, double size = 13) => new()
        { Text = text, Foreground = ink, FontSize = size, TextWrapping = TextWrapping.Wrap };
        static Button Btn(string title, Action run, string name = null)
        {
            var b = new Button { Content = title, Margin = new Thickness(2) };
            if (name != null) b.Name = name;
            b.Click += (_, _) => run();
            return b;
        }
        var rooms = Maps.SelectMany(m => All(m).Prepend(m)).Where(m => m.Kind == MapKind.Room && _ro.Has(m.Id))
            .DistinctBy(m => m.Id).ToList();
        var headers = rooms.ToDictionary(m => m.Id, m => _props.Header(m.Id));
        bool Tagged(MapNode m) => headers[m.Id][5] != 0 || headers[m.Id][6] != 0 || GroupsFor(m.Id).Count > 0;
        var rail = new StackPanel { Spacing = 7 };
        var list = new StackPanel { Spacing = 3 };
        var info = new StackPanel { Margin = new Thickness(13), Spacing = 10 };
        var graph = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch };
        var bar = new WrapPanel { Margin = new Thickness(7) };
        var heading = Note("", Ui.Gold, 17);
        heading.Margin = new Thickness(12, 5);
        var left = new DockPanel { Width = 245, Margin = new Thickness(9), Children = { Docked(rail, Dock.Top), new ScrollViewer { Content = list } } };
        var right = new ScrollViewer { Width = 335, Content = info };
        var center = new DockPanel { Background = Ui.MapBack, Children = { Docked(bar, Dock.Top), Docked(heading, Dock.Top), graph } };
        _storyView = StoryPanes(left,center,right);
        _pages.Children.Add(_storyView);
        async Task History(bool back)
        {
            await UndoStep(back);
            if (_storyView != null) ShowStory(_storyId, true);
        }
        bar.Children.Add(Btn(LegacyStoryEnabled ? "Story events" : "Story", () => { _npcStudio = false; ShowStory(_storyId); }));
        bar.Children.Add(Btn("Undo", () => _ = History(true), "PuzzleUndo"));
        bar.Children.Add(Btn("Redo", () => _ = History(false), "PuzzleRedo"));
        rail.Children.Add(Note($"Room puzzles  /  {rooms.Count(Tagged)} tagged", Ui.Gold, 16));
        var search = new TextBox { PlaceholderText = "Find room, tag or puzzle", Name = "PuzzleSearch" };
        var tagged = new CheckBox { Content = "Only rooms with rules", IsChecked = true };
        rail.Children.Add(search);
        rail.Children.Add(tagged);
        async Task Locate(MapNode room)
        {
            ShowEditor();
            if (_open != room) { HideGenerators(); Select(room); await Open(room); }
            ShowInTree(room);
        }
        void SelectRoom(MapNode room, int slot, bool autoGroups = true)
        {
            _puzzleRoom = room.Id;
            _puzzleSlot = slot;
            var h = headers[room.Id];
            var shape = _ro.Get(room.Id);
            var original = h[5 + slot];
            info.Children.Clear();
            heading.Text = $"{room.Id:X3}   {room.Name}";
            var pins = PuzzlePins(room.Id, shape);
            void Wire(PuzzlePin start) => _ = PuzzleMap(room, shape, h, pins, graph, info, () => SelectRoom(room, slot, false), start);
            info.Children.Add(Btn("Connect on map", () => Wire(null), "PuzzleConnect"));
            var groups = GroupsFor(room.Id);
            void GroupMap(Triforge.Api.DoorGroup edit) => _ = PuzzleMap(room, shape, h, pins, graph, info, () => SelectRoom(room, slot), null, true, edit);
            info.Children.Add(Btn("New independent group", () => GroupMap(null), "NewDoorGroup"));
            if (groups.Count > 0) info.Children.Add(Btn($"Group graph ({groups.Count})", () => GroupGraph(room, shape, pins, groups, graph, info, GroupMap, () => SelectRoom(room, slot, false)), "GroupGraph"));
            info.Children.Add(Note("Room rules", Ui.Gold, 17));
            for (int i = 0; i < 2; i++)
            {
                int index = i;
                var b = Btn($"{i + 1}   {PuzzleName(h[5 + i])}", () => SelectRoom(room, index, false));
                if (i == slot) b.Classes.Add("gold");
                info.Children.Add(b);
            }
            info.Children.Add(Note($"Slot {slot + 1}   /   Tag {original}   /   Preview a change", Ui.Muted));
            var options = PuzzleRecipes.Prepend(original).Distinct().ToArray();
            var picker = new ComboBox
            {
                Name = "PuzzleRecipe",
                ItemsSource = options.Select(PuzzleName).ToList(),
                SelectedIndex = 0,
                HorizontalAlignment = HorizontalAlignment.Stretch
            };
            info.Children.Add(picker);
            var detail = new StackPanel { Spacing = 9 };
            info.Children.Add(detail);
            void Preview()
            {
                if (picker.SelectedIndex < 0) return;
                var t = options[picker.SelectedIndex];
                detail.Children.Clear();
                var nodes = new List<ScriptEvent>();
                var labels = new Dictionary<int, string>();
                var edges = new List<(int From, int To, string Label)>();
                int Node(string kind, string title, string sub)
                {
                    int id = nodes.Count + 1;
                    labels[id] = kind;
                    nodes.Add(new ScriptEvent { Id = id, Name = title, Map = sub });
                    return id;
                }
                void Warn(string text) => detail.Children.Add(Note(text, Ui.Gold));
                bool torch = t is 51 or 62, block = t is >= 11 and <= 19 or 60, plate = t is 22 or 23 or 39;
                bool scoped = t is >= 1 and <= 9 or >= 11 and <= 19 or >= 41 and <= 49;
                var scope = scoped ? new[] { "Current quadrant", "NW", "NE", "SW", "SE", "West", "East", "North", "South", "Current quadrant" }[t % 10] : "Whole room";
                bool known = scoped || t == 39 || t != 0 && PuzzleRecipes.Contains(t);
                bool shutters = t is 51 or 22 or 23 or >= 1 and <= 19;
                int chests = pins.Count(p => p.Kind == "Chest");
                var doors = shape.Doors.SelectMany(d => d).Where(d => d.DoorType is RoomDoorType.Shutters or RoomDoorType.Shutter
                    or RoomDoorType.ShutterTrapUpRight or RoomDoorType.ShutterTrapDownLeft).ToList();
                string rule = t switch { 51 or 62 => "4 or more lit", 22 => "While held", 23 => "Once per press", >= 11 and <= 19 or 60 => "Block moved", 10 or 50 => "Room cleared", 39 => "Switch pressed", >= 1 and <= 9 or >= 41 and <= 49 => "Area cleared", _ => PuzzleName(t) };
                int gate = Node($"Slot {slot + 1} / Tag {t}", rule, t == original ? "Current rule" : "Preview only");
                string explain = t switch
                {
                    51 => "Any four burning torches count. Below four, the shutters close again.",
                    62 => "Four burning torches trigger the room's chest reveal.",
                    22 => "Keep the switch pressed to hold the shutters open.",
                    23 => "Each new press reverses the shutters. Release before pressing again.",
                    10 or 50 => "Defeat the enemies counted by the room. The game decides which enemies count.",
                    >= 11 and <= 19 or 60 => "Move a qualifying block. The game checks the room trigger.",
                    39 => "A floor switch triggers the room's chest reveal.",
                    >= 1 and <= 9 or >= 41 and <= 49 => "Clear the enemies counted by the game in the active area.",
                    0 => "This slot has no rule. Choose a recipe above to preview its connections.",
                    _ => "The game's own rule. What it acts on is not known here: look at the room in Test play before you replace it."
                };
                detail.Children.Add(Note(explain, Ui.Cream, 14));
                if (scoped) detail.Children.Add(Note("Player position check / " + scope, Ui.Gold));
                var focus = Note("Select a card to inspect it.", Ui.Muted);
                if (known)
                {
                    if (torch || block)
                    {
                        var points = torch ? shape.Torches : shape.Blocks;
                        for (int j = 0; j < points.Count; j++)
                        {
                            int point = points[j], cell = (point & 0x3fff) / 2;
                            int id = Node((point & 0x4000) != 0 ? "Layer 3" : "Layer 1",
                                (torch ? "Torch " : "Block ") + (j + 1), $"8px cell {cell % 64}, {cell / 64}");
                            edges.Add((id, gate, torch ? "Counts" : "Candidate"));
                        }
                        if (points.Count < (torch ? 4 : 1)) Warn($"Found {points.Count} placements. Check the room for missing inputs.");
                        if (torch && points.Count > 4) Warn($"All {points.Count} torches can count, including extras.");
                    }
                    else if (plate && pins.Any(p => p.Kind == "Switch"))
                    {
                        int number = 0;
                        foreach (var p in pins.Where(p => p.Kind == "Switch"))
                            edges.Add((Node($"Switch {++number}", p.Detail, p.Where), gate, "Checks"));
                    }
                    else edges.Add((Node("Room input", plate ? "Floor switch" : "Enemies", "Game detection"), gate, "Checks"));
                    var effects = pins.Where(p => p.Kind == (shutters ? "Shutter" : "Chest") && !groups.Any(g => Targets(shape, p, g))).ToList();
                    for (int i = 0; i < effects.Count; i++)
                        edges.Add((gate, Node($"Effect {i + 1}", effects[i].Detail, effects[i].Where), "Controls"));
                    if (effects.Count == 0) edges.Add((gate, Node("Room effect", shutters ? "Shutters" : "Reveal chest", "No placement found"), "Controls"));
                    if (!shutters && chests == 0) Warn("No small chest found. Place one before using this rule.");
                    if (!shutters && h[6 - slot] is 39 or >= 41 and <= 50 or 60 or 62) Warn("Both slots can reveal chests.");
                    if (shutters && doors.Count == 0) Warn("No shutter entries found. Check the room doors.");
                    if (shutters && doors.Count > 0) detail.Children.Add(Note("Shutter sides / " + string.Join(", ", doors.Select(d => d.Side)), Ui.Muted));
                    if (shutters && h[6 - slot] is >= 1 and <= 23 or 51) Warn("Both slots may control the shutters.");
                    if (shutters && _book.Events.Any(e => e.Map == EventBook.MapKey(true, room.Id) &&
                        e.Pages.Any(p => p.Commands.Any(c => c.Op == "doors")))) Warn("A map event also operates shutters here.");
                }
                graph.Content = StoryCanvas(nodes, edges, gate, id => focus.Text = $"{labels[id]} / {nodes[id - 1].Name} / {nodes[id - 1].Map}",
                    id => _ = Locate(room), labels);
                if (torch && shape.Torches.Count > 0)
                {
                    detail.Children.Add(Note("Test torches / simulation", Ui.Gold));
                    var toggles = new WrapPanel();
                    var lit = new HashSet<int>();
                    var status = Note("", Ui.Cream);
                    bool revealed = false;
                    void RefreshTest()
                    {
                        revealed |= lit.Count >= 4;
                        string effect = t == 51 ? (lit.Count >= 4 ? "Open signal" : "Close signal") : (revealed ? "Chest triggered" : "Chest hidden");
                        status.Text = $"{lit.Count} lit / {effect}";
                    }
                    for (int i = 0; i < shape.Torches.Count; i++)
                    {
                        int index = i;
                        var box = new CheckBox
                        {
                            Name = $"PuzzleTorch{i}",
                            Content = $"{i + 1}",
                            Margin = new Thickness(4),
                            IsChecked = (shape.Torches[i] & 0x8000) != 0
                        };
                        if (box.IsChecked == true) lit.Add(index);
                        box.IsCheckedChanged += (_, _) =>
                        {
                            if (box.IsChecked == true) lit.Add(index); else lit.Remove(index);
                            RefreshTest();
                        };
                        toggles.Children.Add(box);
                    }
                    status.Name = "PuzzleSignal";
                    RefreshTest();
                    detail.Children.Add(toggles);
                    detail.Children.Add(status);
                    detail.Children.Add(Btn("Reset test", Preview));
                }
                if (t != original)
                {
                    Warn($"Preview only. Replace {PuzzleName(original)} with {PuzzleName(t)} in slot {slot + 1}. Objects stay in place.");
                    if (t != 0 && h[6 - slot] == t) Warn("The other slot already has this rule.");
                    else
                    {
                        var apply = Btn($"Apply to slot {slot + 1}", () =>
                        {
                            if (SetPuzzle(room, slot, original, t)) ShowStory(_storyId, true);
                            else Warn("Room changed. Reopen Puzzles to refresh.");
                        }, "PuzzleApply");
                        apply.Classes.Add("gold");
                        detail.Children.Add(apply);
                    }
                    detail.Children.Add(Btn("Cancel preview", () => picker.SelectedIndex = 0, "PuzzleCancel"));
                }
                detail.Children.Add(focus);
                detail.Children.Add(Btn("Open room", () => _ = Locate(room), "PuzzleLocate"));
                foreach (var s in _book.Events.Where(e => e.Map == EventBook.MapKey(true, room.Id)))
                    detail.Children.Add(Btn($"Event {s.Id} / {s.Name}", () => { _npcStudio = false; ShowStory(s.Id); }));
            }
            picker.SelectionChanged += (_, _) => Preview();
            Preview();
            if (_wireOpening) Wire(_startPin);
            else if (autoGroups && groups.Count > 0)
                GroupGraph(room, shape, pins, groups, graph, info, GroupMap, () => SelectRoom(room, slot, false));
        }
        void Browse(MapNode room) => SelectRoom(room, headers[room.Id][5] == 0 && headers[room.Id][6] != 0 ? 1 : 0);
        void Filter()
        {
            list.Children.Clear();
            foreach (var room in rooms.Where(m => tagged.IsChecked != true || Tagged(m)))
            {
                var rules = headers[room.Id].Skip(5).Take(2).Where(v => v != 0).Select(v => $"{v} {PuzzleName(v)}").ToArray();
                string title = $"{room.Id:X3}  {room.Name}";
                string summary = string.Join(" / ", rules.Concat(GroupsFor(room.Id).Select(g => g.Name)));
                if (!(title + " " + summary).Contains(search.Text?.Trim() ?? "", StringComparison.OrdinalIgnoreCase)) continue;
                var b = Btn(title, () => Browse(room));
                b.HorizontalAlignment = HorizontalAlignment.Stretch;
                b.Content = new StackPanel { Children = { Note(title, Ui.Cream), Note(summary, Ui.Muted, 11) } };
                list.Children.Add(b);
            }
            if (list.Children.Count == 0) list.Children.Add(Note("No matches. Try showing all rooms.", Ui.Muted));
        }
        search.TextChanged += (_, _) => Filter();
        tagged.IsCheckedChanged += (_, _) => Filter();
        var current = rooms.FirstOrDefault(m => _open?.Kind == MapKind.Room && m.Id == _open.Id);
        if (current != null) rail.Children.Add(Btn("Current room", () => Browse(current)));
        Filter();
        var prior = rooms.FirstOrDefault(m => m.Id == _puzzleRoom);
        var sample = rooms.FirstOrDefault(m => headers[m.Id][5] == 51 && _ro.Get(m.Id).Doors.SelectMany(l => l).Any(d => d.DoorType.ToString().StartsWith("Shutter")));
        if (prior != null) SelectRoom(prior, _puzzleSlot);
        else if ((current ?? sample ?? rooms.FirstOrDefault(m => headers[m.Id][5] == 51 || headers[m.Id][6] == 51) ?? rooms.FirstOrDefault(Tagged) ?? rooms.FirstOrDefault()) is { } first) Browse(first);
        else heading.Text = "No rooms in this project.";
    }
}
