using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// The database's Story page (GD Editor 2, phase 3): the game's story as named switches and variables (GameState: the
/// game file's own bytes, read and written by the events like their own) and the story's gates (the Master Sword,
/// the castle's barrier, Ganon's Tower, Link's form in the Dark World), each open when the game says or when a
/// condition of the project's holds. The gates are kept in the events' book (zelda3_events.json).
/// </summary>
public sealed partial class DatabaseWindow
{
    private EventBook _book;
    private Func<Window, bool, int, Action<int>, Control> _namePick;
    private string _gatesBefore;

    /// <summary>The events' book (its gates) and the main window's switch / variable selector.</summary>
    internal void UseBook(EventBook book, Func<Window, bool, int, Action<int>, Control> namePick) { _book = book; _namePick = namePick; }

    private void GatesBefore() => _gatesBefore ??= System.Text.Json.JsonSerializer.Serialize(_book?.Gates);

    private void PutStoryBack()
    {
        if (_gatesBefore != null && _book != null) _book.Gates = System.Text.Json.JsonSerializer.Deserialize<List<StoryGate>>(_gatesBefore);
    }

    private static readonly string[] kGateKinds = { "The game's", "Always open", "Never open", "A switch is on", "A variable is at least", "Link has an item" };

    private void ShowStory()
    {
        _tab = "Story";
        var gates = new StackPanel { Spacing = 14 };
        foreach (var (rule, name, game) in GameState.Gates)
            gates.Children.Add(GateRow(rule, name, game));
        var switches = new StackPanel { Spacing = 4 };
        for (int i = 0; i < GameState.Switches.Length; i++) switches.Children.Add(StateRow(GameState.First + i, GameState.Switches[i]));
        var variables = new StackPanel { Spacing = 4 };
        for (int i = 0; i < GameState.Variables.Length; i++) variables.Children.Add(StateRow(GameState.First + i, GameState.Variables[i]));
        var page = new StackPanel
        {
            Spacing = 12, MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left,
            Children =
            {
                new TextBlock { Text = "Story", Classes = { "title" }, FontSize = 24 },
                new TextBlock { Text = "The game's story as switches and variables of its own, and the gates of the story. Your events read and change them like your own switches (Control switches, Conditional branch, a page's condition): they are the game file's own marks, and the game answers them as its story.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                DetailCard("The story's gates", "when each opens: the game's, or a condition of yours", gates),
                DetailCard("The game's switches", "in the switch selector: The game's story", switches),
                DetailCard("The game's variables", "in the variable selector: The game's story", variables),
            },
        };
        _main.Content = new ScrollViewer { Content = new Border { Padding = new Thickness(18, 14, 18, 18), Child = page } };
    }

    private static Control StateRow(int n, GameState.Entry e)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("56,230,*"), ColumnSpacing = 8 };
        g.Children.Add(new TextBlock { Text = n.ToString(), Foreground = Ui.Gold, FontSize = 13 });
        var name = new TextBlock { Text = e.Name + (e.ReadOnly ? "  (read only)" : ""), FontSize = 13, FontWeight = FontWeight.SemiBold };
        Grid.SetColumn(name, 1);
        g.Children.Add(name);
        var words = new TextBlock { Text = e.Words, FontSize = 12.5, Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap };
        Grid.SetColumn(words, 2);
        g.Children.Add(words);
        return g;
    }

    private StoryGate GateOf(StoryRule rule) => _book?.Gates?.FirstOrDefault(x => x.Rule == rule.ToString());

    private void SetGate(StoryRule rule, Action<StoryGate> change)
    {
        if (_book == null) return;
        GatesBefore();
        _book.Gates ??= new List<StoryGate>();
        var g = GateOf(rule);
        if (g == null) { g = new StoryGate { Rule = rule.ToString() }; _book.Gates.Add(g); }
        change(g);
        if (g.Kind == GateKind.Game) _book.Gates.Remove(g);
        if (_book.Gates.Count == 0) _book.Gates = null;
    }

    private Control GateRow(StoryRule rule, string name, string game)
    {
        var g = GateOf(rule);
        var kind = new ComboBox { ItemsSource = kGateKinds, SelectedIndex = (int)(g?.Kind ?? GateKind.Game), Width = 230 };
        var what = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        void FillWhat()
        {
            what.Children.Clear();
            var now = GateOf(rule);
            switch (now?.Kind ?? GateKind.Game)
            {
                case GateKind.Switch:
                    if (_namePick != null) what.Children.Add(Sized(_namePick(this, false, Math.Max(1, now.A), v => SetGate(rule, x => x.A = v)), 260));
                    break;
                case GateKind.Variable:
                    if (_namePick != null) what.Children.Add(Sized(_namePick(this, true, Math.Max(1, now.A), v => SetGate(rule, x => x.A = v)), 260));
                    var at = new NumericUpDown { Minimum = -99999, Maximum = 99999, Value = now.B, FormatString = "0", Width = 130 };
                    at.ValueChanged += (_, _) => SetGate(rule, x => x.B = (int)(at.Value ?? 0));
                    what.Children.Add(at);
                    break;
                case GateKind.Item:
                    var items = Enum.GetValues<ItemId>().Distinct().ToList();
                    var box = new ComboBox { ItemsSource = items.Select(i => Events.Words(i.ToString())).ToList(), SelectedIndex = Math.Max(0, items.IndexOf((ItemId)now.A)), Width = 260 };
                    if (items.IndexOf((ItemId)now.A) < 0) SetGate(rule, x => x.A = (int)items[0]);
                    box.SelectionChanged += (_, _) => { if (box.SelectedIndex >= 0) SetGate(rule, x => x.A = (int)items[box.SelectedIndex]); };
                    what.Children.Add(box);
                    break;
            }
        }
        kind.SelectionChanged += (_, _) =>
        {
            if (kind.SelectedIndex < 0) return;
            SetGate(rule, x => { x.Kind = (GateKind)kind.SelectedIndex; if (x.Kind is GateKind.Switch or GateKind.Variable && x.A < 1) x.A = 1; });
            FillWhat();
        };
        FillWhat();
        _gateBoxes[rule] = kind;
        return new StackPanel
        {
            Spacing = 6,
            Children =
            {
                new TextBlock { Text = name, FontWeight = FontWeight.SemiBold, FontSize = 14 },
                new TextBlock { Text = "The game's: opens when " + game + ".", Foreground = Ui.Muted, FontSize = 12.5 },
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { kind, what } },
            },
        };
    }

    private static Control Sized(Control c, double w) { c.Width = w; return c; }

    // ---------------------------------------------------------------- the common events (RPG Maker's database tab)

    /// <summary>The main window's common events' editor (its window over this one).</summary>
    internal Func<Task> EditCommon;

    private string SwitchWord(int n) => _book.SwitchName(n) is { Length: > 0 } s ? $"{n:D4}: {s}" : n.ToString("D4");

    private void ShowCommon()
    {
        _tab = "Common events";
        var list = new StackPanel { Spacing = 4 };
        if (_book == null || _book.Common.Count == 0) list.Children.Add(new TextBlock { Text = "None yet.", Foreground = Ui.Muted });
        else
            foreach (var c in _book.Common)
            {
                string runs = c.Trigger switch
                {
                    EventTrigger.Autorun => $"autorun while switch {SwitchWord(c.Switch)} is on",
                    EventTrigger.Parallel => $"parallel while switch {SwitchWord(c.Switch)} is on",
                    EventTrigger.Scene => "when the game's scene " + (GameScenes.Of(c.Scene)?.Name ?? c.Scene) + " happens",
                    _ => "when a command calls it",
                };
                var g = new Grid { ColumnDefinitions = new ColumnDefinitions("56,260,*"), ColumnSpacing = 8 };
                g.Children.Add(new TextBlock { Text = c.Id.ToString("D3"), Foreground = Ui.Gold });
                var nm = new TextBlock { Text = c.Name, FontWeight = FontWeight.SemiBold };
                Grid.SetColumn(nm, 1); g.Children.Add(nm);
                var w = new TextBlock { Text = $"{runs} · {c.Commands.Count} command(s)", Foreground = Ui.Muted, FontSize = 12.5, TextWrapping = TextWrapping.Wrap };
                Grid.SetColumn(w, 2); g.Children.Add(w);
                list.Children.Add(g);
            }
        var edit = new Button { Content = "Edit the common events...", Classes = { "gold" }, IsEnabled = EditCommon != null };
        edit.Click += async (_, _) => { if (EditCommon != null) { await EditCommon(); ShowCommon(); } };
        var page = new StackPanel
        {
            Spacing = 12, MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left,
            Children =
            {
                new TextBlock { Text = "Common events", Classes = { "title" }, FontSize = 24 },
                new TextBlock { Text = "Commands kept once for the whole game: any event calls them (Call common event), some run on their own while a switch is on, some when a scene of the game's story happens.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                edit,
                DetailCard("The common events", $"{_book?.Common.Count ?? 0}", list),
            },
        };
        _main.Content = new ScrollViewer { Content = new Border { Padding = new Thickness(18, 14, 18, 18), Child = page } };
    }

    private readonly Dictionary<StoryRule, ComboBox> _gateBoxes = new();

    // ---- the self test's hands
    internal string TestPage => $"{_tab}/{_spr?.Id}/{_detailTab}";
    internal void TestGate(StoryRule rule, GateKind kind) { if (_gateBoxes.TryGetValue(rule, out var b)) b.SelectedIndex = (int)kind; }
    internal void TestGateValue(StoryRule rule, int a, int b) => SetGate(rule, x => { x.A = a; x.B = b; });
}
