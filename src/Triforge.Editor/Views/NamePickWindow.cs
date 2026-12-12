using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace Triforge.Editor.Views;

/// <summary>
/// RPG Maker's switch (or variable) selector: the groups of 20 at the left ([0001-0020]...), the group's switches at the
/// right, the one chosen named in place under them, and how many there are (Max, Change). The names are changed in the
/// list given (the caller puts them back on Cancel); OK (or a double click) chooses the one selected.
/// </summary>
public sealed class NamePickWindow : Window
{
    private const int Group = 20;
    private readonly List<string> _names;
    private readonly ListBox _groups = new() { FontSize = 13.5, Background = new SolidColorBrush(Color.Parse("#150d12")) };
    private readonly ListBox _items = new() { FontSize = 13.5, Background = new SolidColorBrush(Color.Parse("#150d12")) };
    private readonly TextBox _name = new() { FontSize = 13.5 };
    private readonly TextBlock _which = new() { Classes = { "muted" }, VerticalAlignment = VerticalAlignment.Center };
    private int _max, _chosen;
    private bool _filling;
    private readonly Func<int, IReadOnlyList<string>> _usedBy;
    // the game's story (GameState: the game file's own bytes, named by the game): the last group, its names fixed
    private readonly IReadOnlyList<(string Name, string Words, bool ReadOnly)> _game;
    private readonly int _gameFirst;
    private readonly TextBlock _gameWords = new() { Classes = { "muted" }, FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(22, 6, 22, 0), IsVisible = false };
    private int GameGroup => _max / Group;
    private bool InGame(int n) => _game.Count > 0 && n >= _gameFirst;
    private readonly ListBox _uses = new() { FontSize = 12.5, Background = new SolidColorBrush(Color.Parse("#150d12")), Height = 130 };
    private readonly TextBlock _usesHead = new() { Classes = { "muted" }, FontSize = 12.5, Margin = new Thickness(22, 10, 22, 4) };

    /// <summary>The number chosen (1-based), or 0 (Cancel).</summary>
    public int Chosen { get; private set; }

    /// <summary>
    /// <paramref name="names"/>: the names (number n is names[n - 1]), changed in place; <paramref name="kind"/>:
    /// "Switch" or "Variable"; <paramref name="now"/>: the one chosen now.
    /// </summary>
    public NamePickWindow(string kind, List<string> names, int now, Func<int, IReadOnlyList<string>> usedBy = null, bool manage = false,
        IReadOnlyList<(string Name, string Words, bool ReadOnly)> game = null, int gameFirst = 0)
    {
        _names = names;
        _usedBy = usedBy;
        _game = game ?? Array.Empty<(string, string, bool)>();
        _gameFirst = gameFirst;
        bool inGame = _game.Count > 0 && now >= gameFirst;
        _max = Math.Max(Group, ((Math.Max(names.Count, inGame ? 1 : now) + Group - 1) / Group) * Group);
        _chosen = Math.Max(1, now);
        Title = kind + " selection";
        Width = 640;
        Height = 620;
        MinWidth = 520;
        MinHeight = 460;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        if (manage) Title = kind + "es".Substring(kind.EndsWith("h") ? 0 : 1);   // Switches, Variables
        var title = new TextBlock { Text = Title, Classes = { "title" }, FontSize = 18 };
        var sub = new TextBlock { Text = manage ? $"Each {kind.ToLowerInvariant()}: its name (shown wherever it is used), and where it is used." : $"Choose a {kind.ToLowerInvariant()}, and name it here: the name shows wherever it is used.", Classes = { "muted" }, FontSize = 13, TextWrapping = TextWrapping.Wrap };
        if (manage) Height = 720;
        var head = new StackPanel { Spacing = 2, Margin = new Thickness(22, 18, 22, 10), Children = { title, sub } };

        _groups.SelectionChanged += (_, _) =>
        {
            if (_filling || _groups.SelectedIndex < 0) return;
            if (_groups.SelectedIndex == GameGroup) FillGame(); else FillItems(_groups.SelectedIndex * Group + 1);
        };
        _items.SelectionChanged += (_, _) =>
        {
            if (_filling || _items.SelectedIndex < 0) return;
            _chosen = _groups.SelectedIndex == GameGroup ? _gameFirst + _items.SelectedIndex : _groups.SelectedIndex * Group + 1 + _items.SelectedIndex;
            ShowName();
        };
        _items.DoubleTapped += (_, _) => { if (_items.SelectedIndex >= 0) { Chosen = _chosen; Close(); } };
        _name.TextChanged += (_, _) =>
        {
            if (_filling || InGame(_chosen)) return;
            while (_names.Count < _chosen) _names.Add("");
            _names[_chosen - 1] = _name.Text ?? "";
            if (_items.SelectedItem is ListBoxItem li) li.Content = Line(_chosen);
        };

        var max = new NumericUpDown { Minimum = Group, Maximum = 5000, Increment = Group, Value = _max, FormatString = "0", Width = 130, FontSize = 13 };
        var change = new Button { Content = "Change max", FontSize = 13 };
        ToolTip.SetTip(change, $"How many there are (by twenties). Fewer: the names past the new last one are dropped.");
        change.Click += (_, _) =>
        {
            int m = ((int)(max.Value ?? Group) + Group - 1) / Group * Group;
            _max = Math.Max(Group, m);
            if (_names.Count > _max) _names.RemoveRange(_max, _names.Count - _max);
            if (_chosen > _max && !InGame(_chosen)) _chosen = _max;
            FillGroups();
        };

        var lists = new Grid { ColumnDefinitions = new ColumnDefinitions("170,*"), ColumnSpacing = 12, Margin = new Thickness(22, 0, 22, 0) };
        var gBox = new Border { CornerRadius = new CornerRadius(0), ClipToBounds = true, Child = _groups };
        var iBox = new Border { CornerRadius = new CornerRadius(0), ClipToBounds = true, Child = _items };
        Grid.SetColumn(iBox, 1);
        lists.Children.Add(gBox);
        lists.Children.Add(iBox);

        var nameRow = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 10, Margin = new Thickness(22, 12, 22, 0) };
        nameRow.Children.Add(_which);
        Grid.SetColumn(_name, 1);
        nameRow.Children.Add(_name);
        var maxRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(22, 10, 22, 0),
            Children = { new TextBlock { Text = "Max", VerticalAlignment = VerticalAlignment.Center }, max, change } };

        var ok = new Button { Content = "OK", Classes = { "gold" }, MinWidth = 96, HorizontalContentAlignment = HorizontalAlignment.Center, IsDefault = true };
        var cancel = new Button { Content = "Cancel", MinWidth = 96, HorizontalContentAlignment = HorizontalAlignment.Center, IsCancel = true };
        ok.Click += (_, _) => { Chosen = _chosen; Close(); };
        cancel.Click += (_, _) => Close();
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(22, 14, 22, 16), Children = { cancel, ok } };

        var bottom = new StackPanel { Children = { nameRow, _gameWords, maxRow } };
        if (_usedBy != null)
        {
            bottom.Children.Add(_usesHead);
            bottom.Children.Add(new Border { Margin = new Thickness(22, 0, 22, 0), Child = _uses });
        }
        bottom.Children.Add(buttons);
        var root = new DockPanel();
        DockPanel.SetDock(head, Dock.Top);
        DockPanel.SetDock(bottom, Dock.Bottom);
        root.Children.Add(head);
        root.Children.Add(bottom);
        root.Children.Add(lists);
        Content = root;
        TitleChrome.Dialog(this);
        FillGroups();
        Opened += (_, _) => { _name.Focus(); _name.SelectAll(); };
    }

    private string Name(int n) => InGame(n) ? (n - _gameFirst < _game.Count ? _game[n - _gameFirst].Name : "") : n >= 1 && n <= _names.Count ? _names[n - 1] : "";

    private string Line(int n)
    {
        int used = _usedBy?.Invoke(n).Count ?? 0;
        return $"{n:D4}: {Name(n)}" + (used > 0 ? $"   ({used} use{(used > 1 ? "s" : "")})" : "");
    }

    private void FillGroups()
    {
        _filling = true;
        _groups.Items.Clear();
        for (int s = 1; s <= _max; s += Group) _groups.Items.Add(new ListBoxItem { Content = $"[{s:D4} - {s + Group - 1:D4}]", Padding = new Thickness(8, 4) });
        if (_game.Count > 0)
            _groups.Items.Add(new ListBoxItem { Content = "The game's story", Padding = new Thickness(8, 4), Foreground = new SolidColorBrush(Color.Parse("#f2c17d")) });
        if (InGame(_chosen))
        {
            _groups.SelectedIndex = GameGroup;
            _filling = false;
            FillGame();
            return;
        }
        _groups.SelectedIndex = (_chosen - 1) / Group;
        _filling = false;
        FillItems(((_chosen - 1) / Group) * Group + 1);
    }

    // the game's story: its switches (or variables), named by the game
    private void FillGame()
    {
        _filling = true;
        _items.Items.Clear();
        for (int i = 0; i < _game.Count; i++)
            _items.Items.Add(new ListBoxItem { Content = Line(_gameFirst + i), Padding = new Thickness(8, 3) });
        if (!InGame(_chosen) || _chosen - _gameFirst >= _game.Count) _chosen = _gameFirst;
        _items.SelectedIndex = _chosen - _gameFirst;
        _filling = false;
        ShowName();
        _items.ScrollIntoView(_items.SelectedIndex);
    }

    private void FillItems(int first)
    {
        _filling = true;
        _items.Items.Clear();
        for (int n = first; n < first + Group; n++) _items.Items.Add(new ListBoxItem { Content = Line(n), Padding = new Thickness(8, 3) });
        if (_chosen < first || _chosen >= first + Group) _chosen = first;
        _items.SelectedIndex = _chosen - first;
        _filling = false;
        ShowName();
        _items.ScrollIntoView(_items.SelectedIndex);
    }

    /// <summary>The self test's hands: a number chosen, its name typed; what "Where it is used" lists.</summary>
    internal void TestName(int n, string name)
    {
        _chosen = n;
        while (_names.Count < n) _names.Add("");
        _names[n - 1] = name;
        FillGroups();
    }
    internal IEnumerable<string> TestUses => _uses.Items.OfType<ListBoxItem>().Select(i => i.Content as string);
    internal void TestOk() { Chosen = _chosen; Close(); }
    /// <summary>The self test's hands: the game's story group chosen, then its entry i.</summary>
    internal void TestGame(int i) { _groups.SelectedIndex = GameGroup; _items.SelectedIndex = i; }
    internal IEnumerable<string> TestGroups => _groups.Items.OfType<ListBoxItem>().Select(i => i.Content as string);
    internal string TestNameShown => _name.Text;
    internal bool TestNameLocked => _name.IsReadOnly;

    private void ShowName()
    {
        _filling = true;
        _which.Text = $"{_chosen:D4}  Name";
        _name.Text = Name(_chosen);
        bool game = InGame(_chosen);
        _name.IsReadOnly = game;
        _gameWords.IsVisible = game;
        if (game && _chosen - _gameFirst < _game.Count)
        {
            var g = _game[_chosen - _gameFirst];
            _gameWords.Text = g.Words + ". The game file's own: the game answers it" + (g.ReadOnly ? " (read only: the game counts it)." : ".");
        }
        if (_usedBy != null)
        {
            var uses = _usedBy(_chosen);
            _usesHead.Text = uses.Count == 0 ? $"{_chosen:D4} is used nowhere." : $"Where {_chosen:D4} is used ({uses.Count}):";
            _uses.Items.Clear();
            foreach (var u in uses) _uses.Items.Add(new ListBoxItem { Content = u, Padding = new Thickness(8, 2), MinHeight = 0 });
        }
        _filling = false;
    }
}
