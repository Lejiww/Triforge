using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Triforge.Editor.Views;

/// <summary>
/// The editor's tools' list (Check my game, Find on the maps, What I changed): rows under their headings, each a click
/// away from its map, some with a button of their own (Fix, Put the game's back). It stays open beside the editor; with a
/// search box, the rows are made again as the words change.
/// </summary>
public sealed class ToolListWindow : Window
{
    /// <summary>A row: its words, where it is, a click on it (go there), a button of its own (its words, what it does).</summary>
    public sealed record Row(string Group, string Title, string Detail, Func<Task> Go, string Button = null, Func<Task> Act = null);

    private readonly Func<string, Task<List<Row>>> _rows;
    private readonly StackPanel _list = new() { Spacing = 4, Margin = new Thickness(18, 4, 18, 18) };
    private readonly TextBlock _count = new() { Classes = { "muted" }, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBox _search;
    private int _asked;

    /// <summary>The rows shown now (the self test reads them).</summary>
    public List<Row> Rows { get; private set; } = new();

    public ToolListWindow(string title, string sub, Func<string, Task<List<Row>>> rows, bool search = false, string hint = "")
    {
        _rows = rows;
        Title = title;
        Width = 620;
        Height = 680;
        MinWidth = 440;
        MinHeight = 360;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        var head = new StackPanel
        {
            Spacing = 4, Margin = new Thickness(18, 16, 18, 8),
            Children =
            {
                new TextBlock { Text = title, Classes = { "title" }, FontSize = 18 },
                new TextBlock { Text = sub, Classes = { "muted" }, FontSize = 13, TextWrapping = TextWrapping.Wrap },
            },
        };
        if (search)
        {
            _search = new TextBox { Watermark = hint, FontSize = 13.5 };
            _search.TextChanged += (_, _) => _ = Fill();
            head.Children.Add(_search);
        }
        var again = new Button { Content = "Look again", FontSize = 13 };
        again.Click += (_, _) => _ = Fill();
        head.Children.Add(new DockPanel { Children = { Docked(again, Dock.Right), _count } });
        var d = new DockPanel();
        d.Children.Add(Docked(head, Dock.Top));
        d.Children.Add(new ScrollViewer { Content = _list, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
        Content = d;
        TitleChrome.Dialog(this);
        KeyDown += (_, e) => { if (e.Key == Key.Escape) { Close(); e.Handled = true; } };
        Opened += (_, _) => { _ = Fill(); _search?.Focus(); };
    }

    private static Control Docked(Control c, Dock d) { DockPanel.SetDock(c, d); return c; }

    /// <summary>The rows made again (the search's words, or all).</summary>
    public async Task Fill()
    {
        int ask = ++_asked;
        _count.Text = "Looking...";
        var rows = await _rows(_search?.Text?.Trim() ?? "");
        if (ask != _asked) return;
        Rows = rows;
        _list.Children.Clear();
        _count.Text = rows.Count == 0 ? (_search != null && string.IsNullOrEmpty(_search.Text) ? "" : "Nothing found.") : rows.Count == 1 ? "1 found" : $"{rows.Count} found";
        string group = null;
        foreach (var r in rows)
        {
            if (r.Group != group)
            {
                group = r.Group;
                _list.Children.Add(new TextBlock { Text = group, Classes = { "title" }, FontSize = 14, Margin = new Thickness(2, 10, 0, 2) });
            }
            var words = new StackPanel
            {
                Spacing = 1,
                Children =
                {
                    new TextBlock { Text = r.Title, FontSize = 13, TextWrapping = TextWrapping.Wrap },
                    new TextBlock { Text = r.Detail, FontSize = 11.5, Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                },
            };
            var line = new DockPanel();
            if (r.Button != null && r.Act != null)
            {
                var b = new Button { Content = r.Button, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
                var row = r;
                b.Click += async (_, e) => { e.Handled = true; await row.Act(); await Fill(); };
                line.Children.Add(Docked(b, Dock.Right));
            }
            line.Children.Add(words);
            var box = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 6), Background = Ui.Island, Cursor = new Cursor(StandardCursorType.Hand), Child = line };
            box.PointerEntered += (_, _) => box.Background = Ui.Sel;
            box.PointerExited += (_, _) => box.Background = Ui.Island;
            var go = r;
            box.PointerPressed += async (_, e) => { if (go.Go != null) { e.Handled = true; await go.Go(); } };
            _list.Children.Add(box);
        }
    }

    // ---- the self test's hands
    internal void TestSearch(string s) { if (_search != null) _search.Text = s; }
}
