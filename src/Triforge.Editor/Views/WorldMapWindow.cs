using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The world map (X) as the player sees it (the plan's phase 4): each world's map as the game draws it, the marks of
/// each step of the story where the game puts them (the X to go to, the pendants, the crystals, the towers), dragged
/// to another place, their icon changed, taken away or put back; the places' names (Effects: Place names) dragged,
/// renamed, added, deleted. Nothing changes until OK.
/// </summary>
public sealed class WorldMapWindow : Window
{
    private const double kScale = 1.2;   // the map's 512 pixels shown
    private readonly WorldMapPictures _pictures;
    private readonly int[][][] _marks;    // [step][mark] = { x, y, icon } (x -1: none)
    private readonly List<(int World, int X, int Y, string Name)> _names;
    private readonly int[][][] _gameMarks;
    private readonly (int World, int X, int Y, string Name)[] _gameNames;
    private int _step, _world, _chosenMark = -1, _chosenName = -1;
    private readonly Image _map = new() { Width = 512 * kScale, Height = 512 * kScale, Stretch = Stretch.Fill };
    private readonly Canvas _canvas = new() { Width = 512 * kScale, Height = 512 * kScale, ClipToBounds = true };
    private readonly StackPanel _side = new() { Spacing = 8, Width = 360, Margin = new Thickness(0, 0, 14, 0) };
    private readonly StackPanel _steps = new() { Orientation = Orientation.Horizontal, Spacing = 4 };
    private readonly StackPanel _worlds = new() { Orientation = Orientation.Horizontal, Spacing = 4 };
    private Action<double, double> _drag;

    /// <summary>The steps of the story the map's marks follow (savegame_map_icons_indicator): 0-5 on the Light World, 6-8 on the Dark World.</summary>
    public static readonly string[] kSteps = { "To the castle", "To Kakariko", "To Sahasrahla", "The pendants", "The Master Sword", "Agahnim", "The first crystal", "The crystals", "Ganon's Tower" };

    private static string IconName(int w) => w switch
    {
        0 => "The X (blinks)", 0x6038 => "Pendant (green)", 0x6032 => "Pendant (red)", 0x6034 => "Pendant (blue)",
        0x6434 => "Crystal", 0x6234 => "Sword", 0x6632 => "Tower", _ => $"Icon {w:X4}",
    };

    public bool Ok { get; private set; }
    public int[][][] Marks => _marks;
    public List<(int World, int X, int Y, string Name)> Names => _names;

    public WorldMapWindow(WorldMapPictures pictures, int[][][] marks, IEnumerable<(int, int, int, string)> names, int[][][] gameMarks, IEnumerable<(int, int, int, string)> gameNames)
    {
        _pictures = pictures;
        _marks = marks.Select(s => s.Select(m => m.ToArray()).ToArray()).ToArray();
        _names = names.ToList();
        _gameMarks = gameMarks;
        _gameNames = gameNames.ToArray();
        Title = "The world map (X)";
        SizeToContent = SizeToContent.WidthAndHeight; CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; ShowInTaskbar = false;
        RenderOptions.SetBitmapInterpolationMode(_map, BitmapInterpolationMode.None);
        _canvas.Children.Add(_map);
        _canvas.PointerMoved += (_, e) => { if (_drag != null) { var p = e.GetPosition(_canvas); _drag(p.X, p.Y); } };
        _canvas.PointerReleased += (_, _) => { if (_drag != null) { _drag = null; Show(); } };
        for (int w = 0; w < 2; w++)
        {
            int k = w;
            var b = new ToggleButton { Content = w == 0 ? "Light World" : "Dark World", Classes = { "flat" } };
            b.Click += (_, _) => { _world = k; if (_step >= 6 != (k == 1)) _step = k == 1 ? 6 : 0; Show(); };
            _worlds.Children.Add(b);
        }
        for (int s = 0; s < 9; s++)
        {
            int k = s;
            var b = new ToggleButton { Content = (s + 1).ToString(), MinWidth = 34, Padding = new Thickness(8, 4), Classes = { "flat" }, HorizontalContentAlignment = HorizontalAlignment.Center };
            ToolTip.SetTip(b, $"Step {s + 1} of the story: {kSteps[s]} ({(s >= 6 ? "Dark" : "Light")} World)");
            b.Click += (_, _) => { _step = k; _world = k >= 6 ? 1 : 0; _chosenMark = -1; Show(); };
            _steps.Children.Add(b);
        }
        var ok = new Button { Content = "OK", MinWidth = 96, IsDefault = true, HorizontalContentAlignment = HorizontalAlignment.Center, Classes = { "gold" } };
        var cancel = new Button { Content = "Cancel", MinWidth = 96, IsCancel = true, HorizontalContentAlignment = HorizontalAlignment.Center };
        var reset = new Button { Content = "The game's map back", HorizontalContentAlignment = HorizontalAlignment.Center };
        ToolTip.SetTip(reset, "Every mark and name as the game has them");
        ok.Click += (_, _) => { Ok = true; Close(); };
        cancel.Click += (_, _) => Close();
        reset.Click += (_, _) => TheGames();
        var top = new DockPanel { LastChildFill = false };
        top.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { _worlds, new TextBlock { Text = "Story step:", VerticalAlignment = VerticalAlignment.Center, Foreground = Ui.Muted }, _steps } });
        Content = new StackPanel
        {
            Margin = new Thickness(18), Spacing = 12,
            Children =
            {
                new TextBlock { Text = "The world map (X)", FontSize = 17, FontWeight = FontWeight.SemiBold },
                top,
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Children = { new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(1), Child = _canvas }, new ScrollViewer { Height = 512 * kScale, Content = _side } } },
                new DockPanel { Children = { Docked(reset, Dock.Left), new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Children = { cancel, ok } } } },
            },
        };
        Show();
    }

    private static Control Docked(Control c, Dock d) { DockPanel.SetDock(c, d); return c; }

    // the world (4096 pixels) in the map's middle 256 pixels
    private static double ToMap(int world) => (128 + world / 16.0) * kScale;
    private static int ToWorld(double map) => (int)Math.Round((map / kScale - 128) * 16);

    // ---------------------------------------------------------------- shown

    private void Show()
    {
        for (int w = 0; w < 2; w++) ((ToggleButton)_worlds.Children[w]).IsChecked = w == _world;
        for (int s = 0; s < 9; s++) ((ToggleButton)_steps.Children[s]).IsChecked = s == _step;
        _map.Source = _pictures.Maps[_world] is { } p ? Bitmaps.From(p) : null;
        while (_canvas.Children.Count > 1) _canvas.Children.RemoveAt(1);
        // the names of this world
        for (int i = 0; i < _names.Count; i++)
        {
            if (_names[i].World != _world) continue;
            int k = i;
            var n = _names[i];
            var label = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(k == _chosenName ? (byte)230 : (byte)170, 20, 12, 18)), CornerRadius = new CornerRadius(3), Padding = new Thickness(4, 1),
                BorderBrush = k == _chosenName ? Ui.Gold : null, BorderThickness = new Thickness(1), Cursor = new Cursor(StandardCursorType.SizeAll),
                Child = new TextBlock { Text = n.Name, FontSize = 11.5, Foreground = Ui.Cream },
                Tag = "name",
            };
            ToolTip.SetTip(label, "A place's name (drawn by Effects: Place names): drag it, click it to rename it");
            label.Measure(Size.Infinity);
            double lw = label.DesiredSize.Width, lh = label.DesiredSize.Height;
            Canvas.SetLeft(label, ToMap(n.X) - lw / 2); Canvas.SetTop(label, ToMap(n.Y) - lh / 2);
            label.PointerPressed += (_, e) =>
            {
                _chosenName = k; _chosenMark = -1;
                _drag = (x, y) => { MoveName(k, ToWorld(x), ToWorld(y)); Canvas.SetLeft(label, x - lw / 2); Canvas.SetTop(label, y - lh / 2); };
                Highlight(label);
                e.Pointer.Capture(_canvas);
                e.Handled = true;
            };
            _canvas.Children.Add(label);
        }
        // the marks of this step
        var marks = _marks[_step];
        for (int c = 0; c < marks.Length; c++)
        {
            if (marks[c][0] < 0) continue;
            int k = c;
            var icon = new Image { Width = 28, Height = 28, Stretch = Stretch.Fill, Source = _pictures.Icons.TryGetValue(marks[c][2], out var ip) ? Bitmaps.From(ip) : null };
            RenderOptions.SetBitmapInterpolationMode(icon, BitmapInterpolationMode.None);
            var box = new Border { Child = icon, BorderBrush = k == _chosenMark ? Ui.Gold : null, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(4), Cursor = new Cursor(StandardCursorType.SizeAll), Tag = "mark" };
            ToolTip.SetTip(box, $"{IconName(marks[c][2])}: drag it where it shows");
            Canvas.SetLeft(box, ToMap(marks[c][0]) - 16); Canvas.SetTop(box, ToMap(marks[c][1]) - 16);
            box.PointerPressed += (_, e) =>
            {
                _chosenMark = k; _chosenName = -1;
                _drag = (x, y) => { _marks[_step][k][0] = Math.Clamp(ToWorld(x), 0, 0xfff); _marks[_step][k][1] = Math.Clamp(ToWorld(y), 0, 0xfff); Canvas.SetLeft(box, x - 16); Canvas.SetTop(box, y - 16); };
                Highlight(box);
                e.Pointer.Capture(_canvas);
                e.Handled = true;
            };
            _canvas.Children.Add(box);
        }
        ShowSide();
    }

    // the one pressed outlined (the map kept as it is: it is being dragged)
    private void Highlight(Border chosen)
    {
        foreach (var c in _canvas.Children.OfType<Border>()) c.BorderBrush = c == chosen ? Ui.Gold : null;
        ShowSide();
    }

    private void MoveName(int i, int x, int y) { var n = _names[i]; _names[i] = (n.World, Math.Clamp(x, 0, 0xfff), Math.Clamp(y, 0, 0xfff), n.Name); }

    // the side: the step's marks (their icon, taken away, put back), the world's names
    private void ShowSide()
    {
        _side.Children.Clear();
        _side.Children.Add(new TextBlock { Text = $"Step {_step + 1}: {kSteps[_step]}", FontWeight = FontWeight.SemiBold });
        _side.Children.Add(new TextBlock { Text = "Its marks, shown on the map from that moment of the story (a pendant or a crystal goes once Link has it).", TextWrapping = TextWrapping.Wrap, FontSize = 12, Foreground = Ui.Muted });
        var marks = _marks[_step];
        for (int c = 0; c < marks.Length; c++)
        {
            int k = c;
            bool on = marks[c][0] >= 0;
            var row = new DockPanel { Margin = new Thickness(0, 1) };
            var combo = new ComboBox { IsEnabled = on, HorizontalAlignment = HorizontalAlignment.Stretch };
            foreach (int ic in GameEngine.MapIcons)
            {
                var pic = new Image { Width = 20, Height = 20, Source = _pictures.Icons.TryGetValue(ic, out var ip) ? Bitmaps.From(ip) : null };
                RenderOptions.SetBitmapInterpolationMode(pic, BitmapInterpolationMode.None);
                combo.Items.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { pic, new TextBlock { Text = IconName(ic), VerticalAlignment = VerticalAlignment.Center } } });
            }
            combo.SelectedIndex = Array.IndexOf(GameEngine.MapIcons, marks[c][2]);
            combo.SelectionChanged += (_, _) => { if (combo.SelectedIndex >= 0) { _marks[_step][k][2] = GameEngine.MapIcons[combo.SelectedIndex]; Show(); } };
            var act = new Button { Content = on ? "Take away" : "Put on the map", Width = 128, Margin = new Thickness(6, 0, 0, 0), HorizontalContentAlignment = HorizontalAlignment.Center };
            act.Click += (_, _) =>
            {
                if (on) { _marks[_step][k][0] = -1; _marks[_step][k][1] = -1; }
                else { _marks[_step][k][0] = 0x800; _marks[_step][k][1] = 0x800; if (_marks[_step][k][2] == 0 && k > 0) _marks[_step][k][2] = _step >= 6 ? 0x6434 : 0x6038; _chosenMark = k; }
                Show();
            };
            var label = new TextBlock { Text = $"{c + 1}", Width = 18, VerticalAlignment = VerticalAlignment.Center, Foreground = k == _chosenMark ? Ui.Gold : Ui.Muted };
            row.Children.Add(Docked(label, Dock.Left));
            row.Children.Add(Docked(act, Dock.Right));
            row.Children.Add(combo);
            _side.Children.Add(row);
        }
        _side.Children.Add(new TextBlock { Text = (_world == 0 ? "Light World" : "Dark World") + ": the places' names", FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 10, 0, 0) });
        _side.Children.Add(new TextBlock { Text = "Drawn on the map by the effect Place names (Real world map, Parchment).", TextWrapping = TextWrapping.Wrap, FontSize = 12, Foreground = Ui.Muted });
        for (int i = 0; i < _names.Count; i++)
        {
            if (_names[i].World != _world) continue;
            int k = i;
            var text = new TextBox { Text = _names[i].Name, BorderBrush = k == _chosenName ? Ui.Gold : null };
            text.TextChanged += (_, _) => { var n = _names[k]; _names[k] = (n.World, n.X, n.Y, text.Text ?? ""); };
            text.LostFocus += (_, _) => RefreshNames();
            var del = new Button { Content = "Delete", Margin = new Thickness(6, 0, 0, 0), HorizontalContentAlignment = HorizontalAlignment.Center };
            ToolTip.SetTip(del, "Delete this name");
            del.Click += (_, _) => { _names.RemoveAt(k); _chosenName = -1; Show(); };
            var row = new DockPanel { Margin = new Thickness(0, 1) };
            row.Children.Add(Docked(del, Dock.Right));
            row.Children.Add(text);
            _side.Children.Add(row);
        }
        var add = new Button { Content = "Add a name", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
        add.Click += (_, _) => { _names.Add((_world, 0x800, 0x800, "A new place")); _chosenName = _names.Count - 1; Show(); };
        _side.Children.Add(add);
    }

    // the names on the map redrawn (a name typed)
    private void RefreshNames() => Show();

    private void TheGames()
    {
        for (int s = 0; s < 9; s++) for (int c = 0; c < 7; c++) _marks[s][c] = _gameMarks[s][c].ToArray();
        _names.Clear();
        _names.AddRange(_gameNames);
        _chosenMark = _chosenName = -1;
        Show();
    }

    // ---- the self test's hands
    internal void TestStep(int s) { _step = s; _world = s >= 6 ? 1 : 0; Show(); }
    internal void TestMoveMark(int c, int x, int y) { _marks[_step][c][0] = x; _marks[_step][c][1] = y; Show(); }
    internal void TestIcon(int c, int icon) { _marks[_step][c][2] = icon; Show(); }
    internal void TestTakeAway(int c) { _marks[_step][c][0] = _marks[_step][c][1] = -1; Show(); }
    internal void TestMoveName(int i, int x, int y) { MoveName(i, x, y); Show(); }
    internal void TestRename(int i, string name) { var n = _names[i]; _names[i] = (n.World, n.X, n.Y, name); Show(); }
    internal void TestAddName(string name) { _names.Add((_world, 0x800, 0x800, name)); Show(); }
    internal void TestGames() => TheGames();
    internal void TestOk() { Ok = true; Close(); }
    internal int MarksShown => _canvas.Children.OfType<Border>().Count(b => (string)b.Tag == "mark");
    internal int NamesShown => _canvas.Children.OfType<Border>().Count(b => (string)b.Tag == "name");
}
