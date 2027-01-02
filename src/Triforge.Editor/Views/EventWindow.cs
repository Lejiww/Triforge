using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The editor's big window (RPG Maker's way: everything in sight), in the launcher's look: a title, the settings in
/// boxes side by side (two or three columns), OK and Cancel (and Apply when given). Each setting changes the editor's
/// model at once (the map shows it when the window closes); Cancel puts everything back as it was, OK keeps it as one
/// step to undo. Made by a builder that fills the boxes, made again when a choice changes what the others offer.
/// </summary>
public sealed class EventWindow : Window
{
    private readonly Action<EventWindow> _build;
    private readonly List<(string Name, StackPanel Body, Border Box)> _pages = new();
    private readonly Grid _sheet = new() { Margin = new Thickness(18, 4, 18, 8) };
    private readonly ScrollViewer _scroll;
    private readonly ContentControl _center = new();
    private readonly Func<EventWindow, Control> _body;   // a window laid out its own way (an event with commands)
    private readonly TextBlock _title = new() { Classes = { "title" }, FontSize = 18, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _subtitle = new() { Classes = { "muted" }, FontSize = 13, TextWrapping = TextWrapping.Wrap };
    private bool _building;
    private Button _acceptButton;
    private StackPanel _head;
    private DockPanel _foot;

    public string AcceptLabel { get => _acceptButton.Content as string; set => _acceptButton.Content = value; }

    public bool Ok { get; private set; }

    /// <summary>All the room for its middle: no heading (the bar above says the title), a narrow foot with a word at its left.</summary>
    internal void AllForTheMiddle(string word)
    {
        _head.IsVisible = false; _foot.Margin = new Thickness(16, 8, 16, 10);
        if (!string.IsNullOrEmpty(word)) { var t = new TextBlock { Text = word, FontSize = 12.5, Foreground = Ui.Muted, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 12, 0) }; DockPanel.SetDock(t, Dock.Left); _foot.Children.Insert(1, t); }
    }

    /// <summary>Asked before the window closes with OK: a reason not to (shown), or null.</summary>
    public Func<string> OkCheck { get; set; }

    /// <summary>How many columns the boxes take (1 when there is one box).</summary>
    public int Columns { get; set; } = 2;

    /// <summary>Apply (RPG Maker's): the changes kept as they are now, the window left open.</summary>
    public Action Apply { get; set; }

    /// <summary>A window whose middle is made by <paramref name="body"/> (made again by <see cref="Rebuild"/>).</summary>
    public EventWindow(string title, string subtitle, Func<EventWindow, Control> body) : this(title, subtitle, (Action<EventWindow>)null, 1, body) { }

    public EventWindow(string title, string subtitle, Action<EventWindow> build, int columns = 2) : this(title, subtitle, build, columns, null) { }

    private EventWindow(string title, string subtitle, Action<EventWindow> build, int columns, Func<EventWindow, Control> body)
    {
        _build = build;
        _body = body;
        Columns = columns;
        Title = title;
        Width = 1180;
        Height = 800;
        _scroll = new ScrollViewer { Content = _sheet, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        MinWidth = 480;
        MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        _title.Text = title;
        _subtitle.Text = subtitle;
        var head = _head = new StackPanel { Spacing = 2, Margin = new Thickness(22, 18, 22, 6), Children = { _title, _subtitle } };
        var error = new TextBlock { Foreground = new SolidColorBrush(Color.Parse("#ff8a6a")), VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, MaxWidth = 340 };
        var ok = new Button { Content = "OK", Classes = { "gold" }, MinWidth = 96, HorizontalContentAlignment = HorizontalAlignment.Center, IsDefault = true };
        _acceptButton = ok;
        var cancel = new Button { Content = "Cancel", MinWidth = 96, HorizontalContentAlignment = HorizontalAlignment.Center, IsCancel = true };
        ok.Click += (_, _) =>
        {
            if (OkCheck?.Invoke() is { } why) { error.Text = why; return; }
            Ok = true;
            Close();
        };
        cancel.Click += (_, _) => Close();
        var apply = new Button { Content = "Apply", MinWidth = 96, HorizontalContentAlignment = HorizontalAlignment.Center };
        apply.Click += (_, _) => { if (OkCheck?.Invoke() is { } why) { error.Text = why; return; } error.Text = ""; Apply?.Invoke(); };
        var buttons = _foot = new DockPanel { Margin = new Thickness(22, 10, 22, 16) };
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { cancel, apply, ok } };
        Opened += (_, _) => apply.IsVisible = Apply != null;
        DockPanel.SetDock(right, Dock.Right);
        buttons.Children.Add(right);
        buttons.Children.Add(error);
        var root = new DockPanel();
        DockPanel.SetDock(head, Dock.Top);
        DockPanel.SetDock(buttons, Dock.Bottom);
        root.Children.Add(head);
        root.Children.Add(buttons);
        root.Children.Add(_center);
        Content = root;
        TitleChrome.Dialog(this);
        Rebuild();

        // closed without OK while something changed: asked first (keep the changes, throw them away, go back)
        Closing += async (_, e) =>
        {
            if (Ok || _closeAsked || Changed?.Invoke() != true) return;
            e.Cancel = true;
            int a = await (AskClose?.Invoke() ?? Dialogs.Ask(this, "Close", "Some things were changed in this window.", "Keep the changes", "Throw them away", "Go back"));
            if (a == 0)
            {
                if (OkCheck?.Invoke() is { } why) { error.Text = why; return; }
                Ok = true;
                CloseNow();
            }
            else if (a == 1) CloseNow();
        };
    }

    private bool _closeAsked;

    /// <summary>Whether something was changed since it opened (closed without OK: asked first; null: never asked).</summary>
    public Func<bool> Changed { get; set; }

    /// <summary>The question at closing with changes (0 keep them, 1 throw them away, else go back); null: the usual dialog.</summary>
    public Func<Task<int>> AskClose { get; set; }

    /// <summary>Closed at once, nothing asked (the event deleted, a choice made).</summary>
    public void CloseNow() { _closeAsked = true; Close(); }

    /// <summary>The self test's hand: Cancel pressed (or the window closed).</summary>
    internal void TestCancel() => Close();

    /// <summary>The boxes made again (a choice changed what the others offer), the view kept where it is.</summary>
    public void Rebuild()
    {
        if (_building) return;
        _building = true;
        if (_body != null)
        {
            try { Show(_body(this)); }
            finally { _building = false; }
            return;
        }
        var scroll = _scroll.Offset;
        _pages.Clear();
        try { _build(this); }
        finally { _building = false; }
        Lay();
        Show(_scroll);
        _scroll.Offset = scroll;
    }

    private Control _side;
    private Grid _sideGrid;
    private readonly ContentControl _sideMain = new();

    /// <summary>A part at the left kept as the rest is built again (a list to choose from); set before it opens.</summary>
    public Control Side
    {
        get => _side;
        set
        {
            _side = value;
            _sideGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("320,14,*"), Margin = new Thickness(22, 0, 0, 0) };
            _sideGrid.Children.Add(value);
            Grid.SetColumn(_sideMain, 2);
            _sideGrid.Children.Add(_sideMain);
            Show(_sideMain.Content as Control ?? (_center.Content as Control));
        }
    }

    // the built part in the window (beside the side part when there is one)
    private void Show(Control c)
    {
        if (_side == null) { _center.Content = c; return; }
        if (c == _sideGrid) return;
        if (_center.Content == c) _center.Content = null;
        _sideMain.Content = c;
        _center.Content = _sideGrid;
    }

    // the boxes in columns, each into the shortest (by its settings), in their order
    private void Lay()
    {
        int cols = _pages.Count <= 1 ? 1 : Math.Max(1, Columns);
        if (cols == 1 && Width > 760 && _side == null) Width = 760;
        _sheet.Children.Clear();
        _sheet.ColumnDefinitions = new ColumnDefinitions(string.Join(",", Enumerable.Repeat("*", cols)));
        _sheet.ColumnSpacing = 14;
        var stacks = Enumerable.Range(0, cols).Select(i => new StackPanel { Spacing = 14 }).ToArray();
        var weight = new int[cols];
        foreach (var (_, body, box) in _pages)
        {
            int c = Array.IndexOf(weight, weight.Min());
            stacks[c].Children.Add(box);
            weight[c] += body.Children.Count + 3;
        }
        for (int i = 0; i < cols; i++) { Grid.SetColumn(stacks[i], i); _sheet.Children.Add(stacks[i]); }
    }

    /// <summary>Closed as OK (a choice made in it is the answer).</summary>
    public void Accept() { Ok = true; Close(); }

    /// <summary>The self test's hand: OK pressed (its check asked first).</summary>
    internal string TestOk() { if (OkCheck?.Invoke() is { } why) return why; Ok = true; Close(); return null; }

    public void SetTitle(string title, string subtitle) { Title = _title.Text = title; _subtitle.Text = subtitle; }

    /// <summary>A box of settings (its name over it), its settings one under the other.</summary>
    public StackPanel Page(string name)
    {
        var body = new StackPanel { Spacing = 8 };
        var box = new Border
        {
            Background = Ui.Island, CornerRadius = new CornerRadius(0), Padding = new Thickness(16, 12, 16, 14),
            Child = new StackPanel { Spacing = 8, Children = { new TextBlock { Text = name, Classes = { "title" }, FontSize = 14.5 }, body } },
        };
        _pages.Add((name, body, box));
        return body;
    }

    public int TabCount => _pages.Count;
    /// <summary>A box brought into view.</summary>
    public void ShowTab(int i) { if (i >= 0 && i < _pages.Count) _pages[i].Box.BringIntoView(); }

    // ---------------------------------------------------------------- the settings

    public static TextBlock Head(string t) => new() { Text = t.ToUpperInvariant(), Classes = { "head" }, Margin = new Thickness(0, 10, 0, 0) };

    public static TextBlock Note(string t) => new() { Text = t, Classes = { "muted" }, FontSize = 12.5, TextWrapping = TextWrapping.Wrap };

    /// <summary>A setting: its name at the left (a tooltip: what it does), its control.</summary>
    public static Control Row(string label, Control c, string tip = null, Control more = null)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions(more == null ? "190,*" : "190,*,Auto"), ColumnSpacing = 8 };
        var l = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        if (tip != null) { ToolTip.SetTip(l, tip); ToolTip.SetTip(c, tip); }
        g.Children.Add(l);
        Grid.SetColumn(c, 1);
        g.Children.Add(c);
        if (more != null) { Grid.SetColumn(more, 2); g.Children.Add(more); }
        return g;
    }

    /// <summary>
    /// A list of values (each in words), the one now chosen (a value not in the list: shown as its own); a choice calls
    /// <paramref name="set"/>, then makes the window again when <paramref name="rebuild"/>.
    /// </summary>
    // Keep test selection independent of localized display labels.
    internal readonly System.Runtime.CompilerServices.ConditionalWeakTable<ComboBox,int[]> TestChoiceIds=new();
    public ComboBox Choice(IEnumerable<(int Value, string Name)> values, int now, Action<int> set, bool rebuild = false)
    {
        var list = values.ToList();
        int i = list.FindIndex(v => v.Value == now);
        if (i < 0) { list.Insert(0, (now, $"{now} (0x{now:X2})")); i = 0; }
        var box = new ComboBox { ItemsSource = list.Select(v => v.Name).ToList(), SelectedIndex = i, HorizontalAlignment = HorizontalAlignment.Stretch, MaxDropDownHeight = 440, FontSize = 13 };
        if(MainWindow.SelfTesting)TestChoiceIds.Add(box,list.Select(v=>v.Value).ToArray());
        box.SelectionChanged += (_, _) =>
        {
            if (_building || box.SelectedIndex < 0 || list[box.SelectedIndex].Value == now) return;
            now = list[box.SelectedIndex].Value;
            set(now);
            if (rebuild) Avalonia.Threading.Dispatcher.UIThread.Post(Rebuild);
        };
        return box;
    }

    /// <summary>A number (<paramref name="hex"/>: written in hexadecimal), from <paramref name="min"/> to <paramref name="max"/>.</summary>
    public Control Number(int now, int min, int max, Action<int> set, bool hex = false, bool rebuild = false)
    {
        if (hex)
        {
            // a hexadecimal value: its digits typed (a value out of its range, or not one, shown red and not kept)
            var t = new TextBox { Text = now.ToString("X"), FontSize = 13, FontFamily = new FontFamily("Consolas, Menlo, monospace"), HorizontalAlignment = HorizontalAlignment.Stretch };
            ToolTip.SetTip(t, $"Hexadecimal, {min:X} to {max:X}");
            t.TextChanged += (_, _) =>
            {
                if (_building) return;
                string x = (t.Text ?? "").Trim();
                if (x.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) x = x[2..];
                bool ok = int.TryParse(x, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int v) && v >= min && v <= max;
                t.Foreground = ok ? null : new SolidColorBrush(Color.Parse("#ff8a6a"));
                if (!ok || v == now) return;
                now = v;
                set(v);
                if (rebuild) Avalonia.Threading.Dispatcher.UIThread.Post(Rebuild);
            };
            return t;
        }
        var n = new NumericUpDown
        {
            Minimum = min, Maximum = max, Value = now, Increment = 1, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Stretch,
            FormatString = "0", ParsingNumberStyle = NumberStyles.Integer,
        };
        n.ValueChanged += (_, e) =>
        {
            if (_building || e.NewValue is not { } v) return;
            int x = (int)v;
            if (x == now) return;
            now = x;
            set(x);
            if (rebuild) Avalonia.Threading.Dispatcher.UIThread.Post(Rebuild);
        };
        return n;
    }

    public CheckBox Check(string text, bool now, Action<bool> set, bool rebuild = false)
    {
        var c = new CheckBox { Content = text, IsChecked = now };
        c.IsCheckedChanged += (_, _) =>
        {
            if (_building) return;
            set(c.IsChecked == true);
            if (rebuild) Avalonia.Threading.Dispatcher.UIThread.Post(Rebuild);
        };
        return c;
    }

    public TextBox Text(string now, Action<string> set, int lines = 1)
    {
        var t = new TextBox { Text = now, AcceptsReturn = lines > 1, TextWrapping = TextWrapping.Wrap, MinHeight = lines > 1 ? lines * 20 : 0, FontSize = 13 };
        t.TextChanged += (_, _) => { if (!_building) set(t.Text ?? ""); };
        return t;
    }

    public static Button Action(string text, Action a, string tip = null)
    {
        var b = new Button { Content = text, FontSize = 13 };
        if (tip != null) ToolTip.SetTip(b, tip);
        b.Click += (_, _) => a();
        return b;
    }

    public static WrapPanel Buttons(params Control[] cs)
    {
        var w = new WrapPanel();
        foreach (var c in cs) { c.Margin = new Thickness(0, 0, 6, 6); w.Children.Add(c); }
        return w;
    }
}

/// <summary>
/// A place chosen on a map's picture (a room: where Link stands; an area: a tile): the picture at zoom 1, the place
/// now marked, a click chooses (its 8- or 16-pixel cell), OK keeps it.
/// </summary>
public sealed class PlacePickWindow : Window
{
    public PixelPoint? Chosen { get; private set; }

    /// <summary>The self test's hand: a tile clicked, then OK.</summary>
    internal void TestChoose(PixelPoint p) => Chosen = p;

    public PlacePickWindow(string title, Picture picture, int cell, PixelPoint now)
    {
        Title = title;
        Width = Math.Min(picture.Width + 80, 1100);
        Height = Math.Min(picture.Height + 170, 900);
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        var grid = new PixelGrid { Zoom = picture.Width > 600 ? 1 : 1, Bitmap = Bitmaps.From(picture), CellSize = cell, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };
        grid.MarkedCell = now;
        grid.Markers = new[] { new PixelGrid.Marker(now.X, now.Y, Color.Parse("#f7ece2"), "L", now.X * cell + cell / 2, now.Y * cell + cell / 2) };
        var info = new TextBlock { Text = "Click where Link stands.", Classes = { "muted" }, Margin = new Thickness(22, 4, 22, 4) };
        PixelPoint pick = now;
        grid.CellPressed += (c, _) =>
        {
            pick = c;
            grid.Markers = new[] { new PixelGrid.Marker(c.X, c.Y, Color.Parse("#f2c17d"), "L", c.X * cell + cell / 2, c.Y * cell + cell / 2) };
            info.Text = $"X {c.X * cell}   Y {c.Y * cell}";
        };
        var ok = new Button { Content = "OK", Classes = { "gold" }, MinWidth = 96, HorizontalContentAlignment = HorizontalAlignment.Center, IsDefault = true };
        var cancel = new Button { Content = "Cancel", MinWidth = 96, HorizontalContentAlignment = HorizontalAlignment.Center, IsCancel = true };
        ok.Click += (_, _) => { Chosen = pick; Close(); };
        cancel.Click += (_, _) => Close();
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(22, 8, 22, 16), Children = { cancel, ok } };
        var root = new DockPanel();
        DockPanel.SetDock(buttons, Dock.Bottom);
        DockPanel.SetDock(info, Dock.Top);
        root.Children.Add(buttons);
        root.Children.Add(info);
        root.Children.Add(new ScrollViewer { HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, Content = new Border { Padding = new Thickness(18), Child = grid } });
        Content = root;
        TitleChrome.Dialog(this);
    }
}
