using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // The visual Story experiment remains available for deliberate development
    // work. Ordinary authoring uses map events and this small project index.
    internal static bool LegacyStoryEnabled => Environment.GetCommandLineArgs().Contains("--legacy-story-overview");
    private Control _campaignView;
    private int _campaignSection, _campaignSelection;
    private string _campaignSearch = "";
    internal bool CampaignShown => _campaignView != null;
    internal Task CampaignAction { get; private set; } = Task.CompletedTask;
    private static readonly string[] CampaignSections = ["Switches", "Variables", "Common events", "All events"];

    private void CloseCampaign()
    {
        if (_campaignView == null) return;
        _pages.Children.Remove(_campaignView);
        _campaignView = null;
        _storyTab.IsChecked = false;
        _tourTargets["menu"].IsEnabled = true;
    }

    private const string EventsHint = "Double-click an event to edit it, or an empty place to make a new one.";

    internal async Task EnterMapEvents()
    {
        ShowEditor();
        await ChangeWorkspace(0);
        if (_openPicture == null || Shapes != null || _painting || _picking || _committingPaint) return;
        SetLayer(EditLayer.Events);
        OpenInspector(SideTab.Edit);
        _state.Text = EventsHint;
    }

    internal async Task EditCampaignEvent(int id)
    {
        await LocateStory(id);
        if (_chosenEvent?.Source is ScriptRef r && r.Id == id) await EditEvent(_chosenEvent);
    }

    private async Task CampaignHistory(bool back)
    {
        await UndoStep(back);
        if (CampaignShown) ShowCampaign();
    }

    internal int AddCampaignGlobal(bool variable, string name)
    {
        name = name?.Trim();
        if (string.IsNullOrEmpty(name) || _bookBroken) return 0;
        var names = variable ? _book.Variables : _book.Switches;
        int number = names.Count + 1;
        while (number <= 5000 && (UsesOf(variable, number).Count != 0 ||
            _book.Gates?.Any(g => g.Kind == (variable ? GateKind.Variable : GateKind.Switch) && g.A == number) == true)) number++;
        if (number > 5000) return 0;
        var before = Begin(variable ? "Add a variable" : "Add a switch", ["book"], MapNode.None);
        while (names.Count < number - 1) names.Add("");
        names.Add(name);
        End(before);
        return number;
    }

    private string CampaignConditions(EventPage page)
    {
        var conditions = new List<string>();
        string Flag(int id) => $"{id:D4}: {(string.IsNullOrWhiteSpace(_book.SwitchName(id)) ? "Unnamed switch" : _book.SwitchName(id))}";
        if (page.Switch1 > 0) conditions.Add(Flag(page.Switch1) + " is on");
        if (page.Switch2 > 0) conditions.Add(Flag(page.Switch2) + " is on");
        if (page.Variable > 0) conditions.Add($"{page.Variable:D4}: {_book.VariableName(page.Variable)} ≥ {page.VariableAtLeast}");
        if (!string.IsNullOrWhiteSpace(page.SelfSwitch)) conditions.Add($"This event's switch {page.SelfSwitch} is on");
        if (page.Item >= 0) conditions.Add("Has " + Events.ItemName((ReceiptId)page.Item));
        return conditions.Count == 0 ? "No conditions" : string.Join(" · ", conditions);
    }

    internal void ShowCampaign(int? section = null, int selected = 0)
    {
        if (_openPicture == null || _painting || _picking || _committingPaint || PaintingOnMap || Shapes != null)
        {
            _storyTab.IsChecked = _campaignView != null;
            _state.Text = "Apply or cancel the current map preview before you open Story.";
            return;
        }
        if (section is { } next && next != _campaignSection)
        {
            _campaignSection = Math.Clamp(next, 0, 3);
            _campaignSelection = 0;
            _campaignSearch = "";
        }
        if (selected > 0) _campaignSelection = selected;
        ShowEditor();
        _npcStudio = false;
        _inspector?.Close();
        _pages.Children[0].IsVisible = _mapTools.IsVisible = false;
        _editorTab.IsChecked = false;
        _storyTab.IsChecked = true;
        _tourTargets["menu"].IsEnabled = false;

        TextBlock Text(string value, double size = 14) => new() { Text = value, FontSize = size, TextWrapping = TextWrapping.Wrap };
        Button Act(string label, string name, Action action)
        {
            var button = new Button { Content = label, Name = name };
            button.Click += (_, _) => action();
            return button;
        }
        void Run(Func<Task> action) => CampaignAction = RefreshAfter(action);
        async Task RefreshAfter(Func<Task> action)
        {
            await action();
            if (CampaignShown) ShowCampaign();
        }
        var header = new StackPanel { Spacing = 10, Margin = new Thickness(20, 16) };
        var title = Text("Story", 24); title.FontWeight = FontWeight.Bold;
        var actions = new WrapPanel { ItemSpacing = 6, Children = {
            Act("Undo", "CampaignUndo", () => Run(() => UndoStep(true))),
            Act("Redo", "CampaignRedo", () => Run(() => UndoStep(false))),
            Act("Save", "CampaignSave", () => { if (Save()) _state.Text = "Saved."; }),
            Act("Map events", "CampaignMapEvents", () => CampaignAction = EnterMapEvents()) } };
        header.Children.Add(new DockPanel { Children = { Docked(actions, Dock.Right), title } });
        header.Children.Add(Text("What happens in your game is made of events on your maps. Switches (on or off) and variables (numbers) let one event know what another one did."));
        var tabs = new WrapPanel { ItemSpacing = 6, LineSpacing = 6 };
        for (int i = 0; i < CampaignSections.Length; i++)
        {
            int index = i;
            var tab = new ToggleButton { Content = CampaignSections[i], Name = "CampaignSection" + i, IsChecked = i == _campaignSection };
            tab.Click += (_, _) => ShowCampaign(index);
            tabs.Children.Add(tab);
        }
        header.Children.Add(tabs);
        var list = new ListBox { Name = "CampaignList", Background = Ui.Bg };
        var detail = new StackPanel { Name = "CampaignDetails", Spacing = 12, Margin = new Thickness(20, 14) };
        var tools = new StackPanel { Spacing = 8, Margin = new Thickness(0, 0, 0, 10) };
        var search = new TextBox { Name = "CampaignSearch", Text = _campaignSearch, PlaceholderText = "Find by name, number or map…" };
        tools.Children.Add(search);
        bool variable = _campaignSection == 1;
        if (_campaignSection < 2)
        {
            var name = new TextBox { Name = "CampaignNewName", PlaceholderText = variable ? "Name of the new variable…" : "Name of the new switch…" };
            var add = Act("Add", "CampaignAddGlobal", () => {
                int id = AddCampaignGlobal(variable, name.Text);
                if (id > 0) { _campaignSearch = ""; ShowCampaign(selected: id); }
            });
            add.IsEnabled = !_bookBroken && !string.IsNullOrWhiteSpace(name.Text);
            name.TextChanged += (_, _) => add.IsEnabled = !_bookBroken && !string.IsNullOrWhiteSpace(name.Text);
            tools.Children.Add(new DockPanel { LastChildFill = true, Children = { Docked(add, Dock.Right), name } });
            tools.Children.Add(Act("Edit all names…", "CampaignManageGlobals", () => Run(() => EditNames(variable))));
        }
        else if (_campaignSection == 2)
            tools.Children.Add(Act("Edit common events…", "CampaignManageShared", () => Run(() => EditCommonEvents(this, _campaignSelection))));

        IEnumerable<(int Id, string Title, string Note)> Entries() => _campaignSection switch {
            0 => _book.Switches.Select((name, i) => (i + 1, string.IsNullOrWhiteSpace(name) ? "Unnamed switch" : name, "On or off")),
            1 => _book.Variables.Select((name, i) => (i + 1, string.IsNullOrWhiteSpace(name) ? "Unnamed variable" : name, "A number")),
            2 => _book.Common.Select(c => (c.Id, c.Name, $"{c.Trigger} · {c.Commands.Count} commands")),
            _ => _book.Events.OrderBy(e => StoryMap(e.Map)?.Path ?? e.Map).ThenBy(e => e.Id)
                .Select(e => (e.Id, EventTitle(e), $"{StoryMap(e.Map)?.Path ?? e.Map} · {e.Pages.Count} {(e.Pages.Count == 1 ? "page" : "pages")}"))
        };
        void Read()
        {
            detail.Children.Clear();
            if (list.SelectedItem is not ListBoxItem { Tag: int id })
            {
                detail.Children.Add(Text(_campaignSection switch {
                    0 => "Make a switch for each thing that can be done or not done, such as Met the guide. An event turns it on; the pages of other events can wait for it.",
                    1 => "Use variables for numbers that change during play, such as reputation or collected relics.",
                    2 => "A common event holds commands that any event of any map can call.",
                    _ => "No event yet. Choose Map events and double-click an empty tile to make the first one."
                }));
                return;
            }
            _campaignSelection = id;
            if (_campaignSection < 2)
            {
                detail.Children.Add(Text($"{id:D4}: {(variable ? _book.VariableName(id) : _book.SwitchName(id))}", 20));
                detail.Children.Add(Text(variable ? "Set or change this number with a Control variables command. Pages can require a minimum value."
                    : "Turn it on with the command Control switches, then use it as a condition of a page on any map."));
                var uses = UsesOf(variable, id);
                detail.Children.Add(Text($"Where used ({uses.Count})", 16));
                if (uses.Count == 0) detail.Children.Add(Text("No event uses this yet."));
                foreach (var use in uses) detail.Children.Add(Text(use, 13));
            }
            else if (_campaignSection == 2 && _book.Common.FirstOrDefault(c => c.Id == id) is { } common)
            {
                detail.Children.Add(Text(common.Name, 20));
                detail.Children.Add(Text($"Common event {id:D3} · {common.Trigger} · {common.Commands.Count} commands"));
                if (common.Trigger is EventTrigger.Autorun or EventTrigger.Parallel)
                    detail.Children.Add(Text($"Runs while switch {common.Switch:D4}: {_book.SwitchName(common.Switch)} is on."));
                detail.Children.Add(Act("Edit common event", "CampaignEditShared", () => Run(() => EditCommonEvents(this, id))));
            }
            else if (_book.Events.FirstOrDefault(e => e.Id == id) is { } ev)
            {
                detail.Children.Add(Text(EventTitle(ev), 20));
                detail.Children.Add(Text($"{StoryMap(ev.Map)?.Path ?? ev.Map} · tile {ev.X}, {ev.Y}"));
                var edit = Act("Edit event", "CampaignEditEvent", () => CampaignAction = EditCampaignEvent(id));
                var find = Act("Find on map", "CampaignFindEvent", () => CampaignAction = LocateStory(id));
                edit.IsEnabled = find.IsEnabled = StoryMap(ev.Map) != null;
                detail.Children.Add(new WrapPanel { ItemSpacing = 8, Children = { edit, find } });
                if (!find.IsEnabled) detail.Children.Add(Text("This event's map is not available in this project."));
                detail.Children.Add(Text("The last page whose conditions are met is active. Self switches belong only to this event."));
                for (int i = 0; i < ev.Pages.Count; i++)
                {
                    var page = ev.Pages[i];
                    detail.Children.Add(Text($"Page {i + 1} · {page.Trigger} · {page.Commands.Count} commands", 16));
                    detail.Children.Add(Text(CampaignConditions(page)));
                }
            }
        }
        void Fill()
        {
            string query = search.Text?.Trim() ?? "";
            _campaignSearch = query;
            list.Items.Clear();
            foreach (var row in Entries().Where(e => $"{e.Id:D4} {e.Title} {e.Note}".Contains(query, StringComparison.OrdinalIgnoreCase)))
            {
                var labels = new StackPanel { Spacing = 4, Children = { Text($"{row.Id:D4}  {row.Title}"), Text(row.Note, 12) } };
                list.Items.Add(new ListBoxItem { Tag = row.Id, Content = labels, Padding = new Thickness(10, 8) });
            }
            list.SelectedItem = list.Items.OfType<ListBoxItem>().FirstOrDefault(row => (int)row.Tag == _campaignSelection)
                ?? list.Items.OfType<ListBoxItem>().FirstOrDefault();
            Read();
        }
        list.SelectionChanged += (_, _) => Read();
        search.TextChanged += (_, _) => Fill();
        var rail = new DockPanel { Margin = new Thickness(20, 0, 0, 18), Children = { Docked(tools, Dock.Top), list } };
        var split = new Grid { ColumnDefinitions = new ColumnDefinitions("360,12,*") };
        split.Children.Add(rail);
        var scroll = new ScrollViewer { Content = detail, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        Grid.SetColumn(scroll, 2); split.Children.Add(scroll);
        var pageView = new DockPanel { Name = "CampaignView", Background = Ui.Island, Children = { Docked(header, Dock.Top), split } };
        _campaignView = pageView;
        _pages.Children.Add(pageView);
        Fill();
    }
}
