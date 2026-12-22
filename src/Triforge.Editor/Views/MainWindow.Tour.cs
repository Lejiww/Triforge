using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Triforge.Editor.Views;

/// <summary>
/// The first start's guided tour (six bubbles, each beside what it tells of: the map, Go to a map, the column's tabs, the
/// database, Test here, Save and More) and the keys' help (F1). The tour is shown once (the game's
/// LauncherData\editor-settings.json keeps it seen); More › Guided tour shows it again.
/// </summary>
public sealed partial class MainWindow
{
    private readonly Dictionary<string, Control> _tourTargets = new();
    private Panel _tourLayer;
    private int _tourStep = -1;

    private static readonly (string Target, string Title, string Text)[] kTour =
    {
        ("map", "Your map", "The map open, drawn by the game itself. Click and drag to paint with the tiles chosen at the left; a right click takes the tiles under the mouse as the brush. Ctrl+Z takes anything back."),
        ("layers", "Three layers, as in RPG Maker", "Lower layer (F5): the ground. Upper layer (F6): tiles drawn over Link - tree tops, roofs, arches; Link passes under them. Events (F7): people, doors, chests and events with commands; double click a tile for a new event, right click for the menu."),
        ("tabs", "The chipset", "The tiles of the map's look: the game's objects whole (trees, houses, rocks), then every tile by kind. Click or drag a rectangle to paint with it. In the event layer: the things to put on the map."),
        ("tools", "The drawing tools", "Select (a rectangle to copy, cut or move), pencil, rectangle, ellipse, fill, eraser, and the grid. Zoom 1x to 4x beside them."),
        ("tree", "Your maps", "Every map of the game and your own, in folders. Right click a map: properties, new map, copy it into your maps. Map > Go to a map (Ctrl+O) shows them all as pictures."),
        ("database", "The database (F8)", "The game itself: enemies and bosses, items, shops, music and sounds, the HUD, the menus, the texts, Link, every picture and colour."),
        ("test", "Test play (F9)", "Play at once with your changes, saved or not: a new game, Link begins on his start tile (the gold S: right click a tile of a map, Set Link's start here). Your own saves are never touched."),
        ("menu", "The menus", "Everything else is in the menus: File (save, check my game, share it), Edit, View (the grid, the marks, the areas beside), Mode (layers, tools), Map, Tools, Game. Help > Keys (F1): every key."),
    };

    private string SettingsFile => Path.Combine(PlayerFiles, "LauncherData", "editor-settings.json");

    private sealed class EditorSettings { public bool TourSeen { get; set; } }

    private EditorSettings ReadSettings()
    {
        try { return JsonSerializer.Deserialize<EditorSettings>(File.ReadAllText(SettingsFile)) ?? new(); }
        catch (Exception) { return new(); }
    }

    private void WriteSettings(EditorSettings s)
    {
        try { Directory.CreateDirectory(Path.GetDirectoryName(SettingsFile)); File.WriteAllText(SettingsFile, JsonSerializer.Serialize(s)); }
        catch (Exception) { }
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
        double W = Bounds.Width, H = Bounds.Height;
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
        ("The layers (RPG Maker's)", new[]
        {
            ("F5 / 1", "The lower layer: the ground, painted with the chipset"), ("F6 / 2", "The upper layer: tiles drawn over Link (a room: its layer 3)"),
            ("F7 / 3", "The events: people, doors, chests, events with commands"),
        }),
        ("Drawing (the lower and upper layers)", new[]
        {
            ("B / P", "The pencil"), ("R / O / G / E", "Rectangle, ellipse, fill, eraser"), ("S / V / A", "Select: a rectangle of tiles to copy, cut, move"),
            ("Right click (drag)", "Take the tiles under the mouse as the brush"), ("Shift + click", "A straight line"),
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
            ("C", "An area's tile types / a room's walls and floors"), ("L", "A room's layers"), ("N", "The areas beside"), ("Ctrl + arrows", "The map beside, in that way"), ("Alt + Left", "Back to the map before"),
        }),
        ("Windows", new[] { ("Enter / F4", "The Inspector: the settings of what is chosen"), ("M", "The map's details"), ("Ctrl+O", "Go to a map"), ("Tab", "A dungeon's floor plan (a room open)") }),
        ("Everything", new[]
        {
            ("Ctrl+Z / Ctrl+Y", "Undo, redo (Ctrl+Shift+Z too)"), ("Ctrl+S / Ctrl+Shift+S", "Save, save as a new game data"), ("F9", "Test play: a new game, Link on his start tile"), ("F8", "The database"),
            ("Ctrl+P", "The map's properties"), ("Ctrl+M", "The game's texts"), ("Ctrl+F", "Find on the maps"), ("F1", "These keys"),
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
