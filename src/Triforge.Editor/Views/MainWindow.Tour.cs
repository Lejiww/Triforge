using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Triforge.Editor.Views;

/// <summary>
/// First-run reference tour, replayable from Help. The optional practice guide works on the current map.
/// </summary>
public sealed partial class MainWindow
{
    private readonly Dictionary<string, Control> _tourTargets = new();
    private Panel _tourLayer;
    private int _tourStep = -1;

    private static readonly (string Target, string Title, string Text)[] kTour =
    {
        ("map", "Your first playable map", "Tiles is the tileset: you draw with it, tile by tile. Terrain draws paths, water and trees with their edges. Buildings places houses. Events holds people, enemies, chests and doors. Generate makes a whole map. Looking for something? Press Ctrl+K and type it. Choose Next to see the screen, or open a walkthrough below."),
        ("layers", "Ground, overhead and interactions", "Ground layer (F5) is what Link walks on. Upper layer (F6) is above Link: roofs and tree tops. Select (S) shows actions for a tile or object. Events (F7) shows people, doors and chests. F4 hides the inspector."),
        ("tabs", "Tiles and objects", "Choose a tile, or drag over several, and draw on the map. A right-click on the map picks the tile there. + Add tileset gives the map one more set of tiles. For a house with rooms inside, use Buildings."),
        ("tools", "Drawing and undo", "Use the pencil, shapes or fill. Try Ctrl+Z to undo and Ctrl+Y to redo. Ctrl+S saves the project."),
        ("tree", "Find a map", "Find map (Ctrl+O) shows thumbnails. Right-click a map for properties and copies. Story holds the switches, variables and common events of your game."),
        ("database", "Shared definitions (F8)", "The database holds enemies, items, shops, pictures and sounds. Changes here can affect many maps. To edit one event, select it on the Events layer instead."),
        ("test", "Test play (F9)", "F9 starts a new game with your applied edits, even before saving. On your maps, look for the gold star. On Events (F7), right-click a tile and choose Set Link's start here. Your player saves stay separate."),
        ("menu", "Check, save and share", "Tools > Check my game for problems shows what would go wrong. Tools > What I changed shows edits. File saves, restores and shares your project. View > Interface size changes text and controls (70-300%). The Guide button explains everything with pictures. F1 shows the keys."),
    };

    private static string SettingsFile => Path.Combine(PlayerFiles, "LauncherData", "editor-settings.json");

    private sealed class EditorSettings { public bool TourSeen { get; set; } public int InterfaceSize { get; set; } = 100; public string Look { get; set; } public bool? Moving { get; set; } }

    private static EditorSettings ReadSettings()
    {
        try { return JsonSerializer.Deserialize<EditorSettings>(File.ReadAllText(SettingsFile)) ?? new(); }
        catch (Exception) { return new(); }
    }

    private static void WriteSettings(EditorSettings s)
    {
        try { Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile)); File.WriteAllText(SettingsFile, JsonSerializer.Serialize(s)); }
        catch (Exception) { }
    }

    /// <summary>The interface's size as it was left (View > Interface size), before the first window opens.</summary>
    internal static void UseInterfaceSize() => UiSize.Choose(ReadSettings().InterfaceSize);

    /// <summary>The look chosen in the editor (View > Look); null: the launcher's.</summary>
    private static string ChosenLook => ReadSettings().Look;

    /// <summary>The look as it was left, else the launcher's; its backgrounds moving as they were left, else as the launcher's do.</summary>
    internal static void UseLook()
    {
        var s = ReadSettings();
        EditorLook.Choose(s.Look ?? EditorLook.Launcher, s.Moving ?? EditorLook.LauncherMoves);
    }

    // shown while the mouse is over its line; nothing kept
    private static void TryLook(string look) => EditorLook.Choose(look ?? EditorLook.Launcher, ReadSettings().Moving ?? EditorLook.LauncherMoves);

    internal void ChooseLook(string look)
    {
        var s = ReadSettings();
        s.Look = look;
        WriteSettings(s);
        UseLook();
        _state.Text = $"Look: {EditorLook.All.First(a => a.Id == EditorLook.Now).Name}.";
    }

    internal void ChooseMoving(bool on)
    {
        var s = ReadSettings();
        s.Moving = on;
        WriteSettings(s);
        UseLook();
        _state.Text = EditorLook.Classic ? "Classic has no moving backgrounds." : on ? "The backgrounds move." : "The backgrounds stand still.";
    }

    /// <summary>The interface's size chosen: every window at once, the map's zoom as it was.</summary>
    internal void SetInterfaceSize(int percent)
    {
        double zoom = MapZoom;
        UiSize.Choose(percent);
        UpdateLayout();
        SetScale(zoom);
        Avalonia.Threading.Dispatcher.UIThread.Post(SyncDocks);
        var s = ReadSettings();
        s.InterfaceSize = UiSize.Percent;
        WriteSettings(s);
        _state.Text = $"Interface size: {UiSize.Percent} %.";
    }

    /// <summary>The tour on the first start (never in the self test unless asked).</summary>
    private void TourOnFirstStart()
    {
        if (SelfTesting || ReadSettings().TourSeen) return;
        StartTour();
    }

    private Control TourLayer()
    {
        _tourLayer = new Panel { IsVisible = false, Background = Brushes.Transparent };
        return _tourLayer;
    }

    /// <summary>The guided tour from its first bubble.</summary>
    internal void StartTour() { _tourStep = 0; ShowTourStep(); }

    internal bool TourShown => _tourLayer?.IsVisible == true;
    internal int TourStep => _tourStep;

    internal void EndTour()
    {
        _tourStep = -1;
        if (_tourLayer != null) { _tourLayer.IsVisible = false; _tourLayer.Children.Clear(); }
        var s = ReadSettings();
        if (!s.TourSeen) { s.TourSeen = true; WriteSettings(s); }
        Focus();
    }

    internal void NextTourStep() { if (_tourStep < 0) return; if (++_tourStep >= kTour.Length) EndTour(); else ShowTourStep(); }

    private void ShowTourStep()
    {
        if (_tourLayer == null || _tourStep < 0) return;
        var (target, title, text) = kTour[_tourStep];
        _tourLayer.Children.Clear();
        _tourLayer.IsVisible = true;
        var layer = new Canvas();
        _tourLayer.Children.Add(layer);
        double W = Bounds.Width / UiSize.Scale, H = Bounds.Height / UiSize.Scale;
        Rect r = new(W / 2 - 1, H / 2 - 1, 2, 2);
        if (_tourTargets.TryGetValue(target, out var c) && c.IsVisible && c.TranslatePoint(new Point(0, 0), _tourLayer) is { } at)
            r = new Rect(at, c.Bounds.Size);
        // the rest dimmed, what it tells of framed
        var dim = new SolidColorBrush(Color.FromArgb(0x99, 0, 0, 0));
        void Shade(double x, double y, double w, double h) { if (w > 0 && h > 0) { var b = new Border { Background = dim, Width = w, Height = h }; Canvas.SetLeft(b, x); Canvas.SetTop(b, y); layer.Children.Add(b); } }
        var hole = r.Inflate(4);
        Shade(0, 0, W, hole.Top);
        Shade(0, hole.Bottom, W, H - hole.Bottom);
        Shade(0, hole.Top, hole.Left, hole.Height);
        Shade(hole.Right, hole.Top, W - hole.Right, hole.Height);
        var frame = new Border { Width = hole.Width, Height = hole.Height, BorderBrush = Ui.Gold, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(10), IsHitTestVisible = false };
        Canvas.SetLeft(frame, hole.Left); Canvas.SetTop(frame, hole.Top);
        layer.Children.Add(frame);

        var next = new Button { Content = _tourStep == kTour.Length - 1 ? "Start" : "Next", Classes = { "gold" }, Padding = new Thickness(16, 6), IsDefault = true };
        next.Click += (_, _) => NextTourStep();
        var skip = new Button { Content = "Skip the tour", Classes = { "flat" }, Padding = new Thickness(10, 6) };
        skip.Click += (_, _) => EndTour();
        var practice = new Button { Content = "Start a real editor walkthrough", IsVisible = _tourStep == 0, HorizontalAlignment = HorizontalAlignment.Stretch };
        practice.Click += (_, _) => { EndTour(); OpenLearningLab("Start"); };
        const double bw = 340;
        var bubble = new Border
        {
            Width = bw, Background = Ui.Island, CornerRadius = new CornerRadius(14), Padding = new Thickness(18, 14), BorderBrush = Ui.Gold, BorderThickness = new Thickness(1),
            BoxShadow = BoxShadows.Parse("0 8 24 0 #80000000"),
            Child = new StackPanel
            {
                Spacing = 8,
                Children =
                {
                    new TextBlock { Text = $"{_tourStep + 1} / {kTour.Length}", Foreground = Ui.Muted, FontSize = 12 },
                    new TextBlock { Text = title, Classes = { "title" }, FontSize = 18 },
                    new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = 13.5, LineHeight = 20 },
                    practice,
                    new DockPanel { Margin = new Thickness(0, 6, 0, 0), Children = { Docked(next, Dock.Right), skip } },
                },
            },
        };
        bubble.Measure(new Size(bw, double.PositiveInfinity));
        double bh = bubble.DesiredSize.Height;
        // beside it: below, else above, else at its left, else in its middle; always inside the window
        double x = Math.Clamp(r.Center.X - bw / 2, 12, Math.Max(12, W - bw - 12)), y;
        if (r.Bottom + 16 + bh < H - 12) y = r.Bottom + 16;
        else if (r.Top - 16 - bh > 12) y = r.Top - 16 - bh;
        else if (r.Left - 16 - bw > 12) { x = r.Left - 16 - bw; y = Math.Clamp(r.Center.Y - bh / 2, 12, Math.Max(12, H - bh - 12)); }
        else y = Math.Clamp(r.Center.Y - bh / 2, 12, Math.Max(12, H - bh - 12));
        Canvas.SetLeft(bubble, x); Canvas.SetTop(bubble, y);
        layer.Children.Add(bubble);
        _tourBubble = bubble;
        next.Focus();
    }

    // ---------------------------------------------------------------- F1: the keys

    private static readonly (string Group, (string Keys, string What)[] Rows)[] kKeys =
    {
        ("The layers", new[]
        {
            ("F5 / 1", "The ground layer, drawn with the chosen tiles"), ("F6 / 2", "The upper layer: tiles drawn over Link (a room: its layer 3)"),
            ("F7 / 3", "The events: people, doors, chests, events with commands"),
        }),
        ("Drawing (the lower and upper layers)", new[]
        {
            ("B / P", "The pencil"), ("R / O / G / E", "Rectangle, ellipse, fill, eraser"), ("S / V / A", "Select: click shows what is there, drag takes an area"),
            ("I", "Pick a tile from the map, or drag over several (a right-click or right-drag does the same)"), ("Shift + click", "Pencil: a straight line. Fill: all equal tiles of the map"),
            ("X / Y", "Mirror the chosen tiles left and right / top and bottom"), ("J", "Make a stamp"),
            ("Right-click", "The menu: what can be done on this tile"), ("Alt + click", "Draw with the room piece under the mouse"),
        }),
        ("The events (F7)", new[]
        {
            ("Click / drag", "Choose an event, move it"), ("Double click", "Open the event, or a new event on an empty tile"), ("Right click", "The menu: new, quick event, cut, copy, paste, Link's start, test play"),
            ("Enter", "Open the event chosen"), ("Ctrl + click / Ctrl+Enter", "Go where it leads (an entrance, a door...)"), ("Arrows (Shift: 4 times)", "Move what is chosen"),
            ("Delete", "Take away what is chosen"), ("Escape", "Choose nothing"), ("Ctrl+C / X / V / D", "Copy, cut, paste, duplicate"), ("Ctrl+A", "Choose everything"),
        }),
        ("Seeing", new[]
        {
            ("F / Ctrl+0", "The whole map in the window"), ("+ / - / Ctrl+1...4", "Zoom"), ("Ctrl+G", "The grid"), ("Middle drag / Space + drag", "Move the view"), ("H", "Hide or show the marks"), ("K", "Where the doors lead (the links)"),
            ("C", "An area's tile types / a room's walls and floors"), ("L", "A room's layers"), ("N", "The maps around, whole: click one to paint on it"), ("Ctrl + arrows", "The map beside, in that way"), ("Alt + Left", "Back to the map before"),
        }),
        ("Windows", new[] { ("F4", "Show or hide the inspector"), ("M", "The map's details"), ("Ctrl+O", "Go to a map"), ("Tab", "Only the map, the panels hidden / in a dungeon's room: the Dungeon Overview") }),
        ("Everything", new[]
        {
            ("Ctrl+Z / Ctrl+Y", "Undo, redo (Ctrl+Shift+Z too)"), ("Ctrl+S / Ctrl+Shift+S", "Save, save as a new game data"), ("F9", "Test play: a new game, Link on his start tile"), ("F8", "The database"),
            ("Ctrl+P", "The map's properties"), ("Ctrl+M", "The game's texts"), ("Ctrl+F", "Find on the maps"), ("Ctrl+K", "Find a tool, a setting or a map by any word"), ("F1", "These keys"),
        }),
    };

    private Window _keysWindow;

    internal void ShowKeys()
    {
        if (_keysWindow is { IsVisible: true }) { _keysWindow.Activate(); return; }
        var list = new StackPanel { Spacing = 4, Margin = new Thickness(20, 8, 20, 20) };
        foreach (var (group, rows) in kKeys)
        {
            list.Children.Add(new TextBlock { Text = group, Classes = { "title" }, FontSize = 14, Margin = new Thickness(0, 10, 0, 2) });
            foreach (var (keys, what) in rows)
            {
                var g = new Grid { ColumnDefinitions = new ColumnDefinitions("190,*"), ColumnSpacing = 12 };
                g.Children.Add(new Border { Background = Ui.Island, CornerRadius = new CornerRadius(6), Padding = new Thickness(8, 3), HorizontalAlignment = HorizontalAlignment.Left, Child = new TextBlock { Text = keys, FontSize = 12.5 } });
                var t = new TextBlock { Text = what, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
                Grid.SetColumn(t, 1);
                g.Children.Add(t);
                list.Children.Add(g);
            }
        }
        var tour = new Button { Content = "Show the guided tour again", Margin = new Thickness(20, 10, 20, 16), HorizontalAlignment = HorizontalAlignment.Left };
        var d = new DockPanel();
        d.Children.Add(Docked(tour, Dock.Bottom));
        d.Children.Add(new ScrollViewer { Content = list });
        _keysWindow = new Window { Title = "Keys", Width = 600, Height = 680, MinWidth = 420, MinHeight = 360, WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false, Content = d };
        tour.IsVisible = Shapes == null && !GeneratorsOpen && _overview == null && _storyView == null;
        tour.Click += (_, _) => { _keysWindow.Close(); StartTour(); };
        TitleChrome.Dialog(_keysWindow);
        _keysWindow.KeyDown += (_, e) => { if (e.Key is Key.Escape or Key.F1) { _keysWindow.Close(); e.Handled = true; } };
        _keysWindow.Show(this);
    }

    internal Window KeysWindow => _keysWindow;

    // ---- the self test's hands (--finish10)
    private Border _tourBubble;
    internal Rect TestTourBubble() => _tourBubble == null ? default : new Rect(Canvas.GetLeft(_tourBubble), Canvas.GetTop(_tourBubble), _tourBubble.Bounds.Width, _tourBubble.Bounds.Height);
    internal bool TestTourSeen => ReadSettings().TourSeen;
    internal void TestShowTab(int k) => ShowTab((SideTab)k);
}
