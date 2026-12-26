using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The Map tab's settings, in place (the properties window keeps every detail): an area's size (one screen or 2 x 2:
/// a click on the squares), its graphics and colours, its music at each moment of the story, what its signs say; a
/// room's colours, graphics, sprites' graphics, effect, the music each entrance into it starts, and the other rooms of
/// its floor (a click opens one). A change is kept at once (written on Save) and the map drawn again by the game.
/// </summary>
public sealed partial class MainWindow
{
    private void MapSettings(MapNode n)
    {
        if (n.Kind == MapKind.Field) FieldSettings(n);
        else if (n.Kind == MapKind.Area) AreaSettings(n);
        else RoomSettings(n);
        var more = new Button { Content = "Every property... (Ctrl+P)", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0) };
        if (n.Kind == MapKind.Field) more.Content = "Map properties... (Ctrl+P)";
        ToolTip.SetTip(more, n.Kind == MapKind.Field ? "Its name, size, tiles, music and weather" : n.Kind == MapKind.Area ? "Its ambient sounds, its sprites' graphics and colours..." : "Its layout, floors, layers, tags, stairs and hole...");
        more.Click += (_, _) => _ = EditProperties();
        _mapHost.Children.Add(more);
    }

    private static Control Section(string text, string small = null) => new StackPanel
    {
        Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(2, 10, 0, 2),
        Children =
        {
            new TextBlock { Text = text, Classes = { "title" }, FontSize = 14 },
            new TextBlock { Text = small ?? "", Foreground = Ui.Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center },
        },
    };

    // a list whose change is kept at once, the map drawn again
    private ComboBox Setting(List<(int Value, string Name)> choices, int now, Action<int> set)
    {
        int at = choices.FindIndex(c => c.Value == now);
        if (at < 0) { choices = choices.Append((now, $"{now}")).ToList(); at = choices.Count - 1; }
        var box = Combo(choices.Select(c => c.Name), at);
        var n = _open;
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedIndex < 0 || choices[box.SelectedIndex].Value == now) return;
            var step = Begin("Change the properties of " + n.Name, new[] { "props", "tables" }, n, session: false);
            set(choices[box.SelectedIndex].Value);
            now = choices[box.SelectedIndex].Value;
            End(step);
            _ = PropertiesApplied(n);
        };
        return box;
    }

    private void AreaSettings(MapNode n)
    {
        int a = n.Id;
        var rows = new List<(string, Control)>();
        if (a < 0x80)
        {
            // the size: four squares, one lit (one screen) or the four (2 x 2)
            bool large = MapCatalog.IsLarge(a);
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("40,40"), RowDefinitions = new RowDefinitions("40,40"), ColumnSpacing = 3, RowSpacing = 3, HorizontalAlignment = HorizontalAlignment.Left };
            for (int i = 0; i < 4; i++)
            {
                bool on = i == 0 || large;
                var sq = new Border { CornerRadius = new CornerRadius(6), Background = on ? Ui.Gold : Ui.Island, BorderBrush = on ? Ui.Gold : Ui.Line, BorderThickness = new Thickness(2), Cursor = new Cursor(StandardCursorType.Hand) };
                Grid.SetColumn(sq, i % 2); Grid.SetRow(sq, i / 2);
                ToolTip.SetTip(sq, i == 0 ? "One screen (512 x 512)" : "2 x 2 screens (1024 x 1024): the areas at its right and under it become part of it");
                bool want = i != 0;
                sq.PointerPressed += async (_, e) =>
                {
                    e.Handled = true;
                    if (want == large) return;
                    if (ResizeProblem(a & 0x3f, want) is { } why) { _state.Text = why; return; }
                    await ResizeArea(a & 0x3f, want);
                };
                grid.Children.Add(sq);
            }
            rows.Add(("Size", new StackPanel { Spacing = 4, Children = { grid, new TextBlock { Text = "1 screen or 2 × 2: click the squares", Foreground = Ui.Muted, FontSize = 11.5 } } }));
            var areas = Enumerable.Range(0, 0x80).Select(x => (x, x)).ToList();
            rows.Add(("Graphics", Setting(UsedByAreas("kOverworldAuxTileThemeIndexes", areas, "Graphics"), _props.Get("kOverworldAuxTileThemeIndexes", a), v => _props.Set("kOverworldAuxTileThemeIndexes", a, (byte)v))));
            rows.Add(("Colours", Setting(UsedByAreas("kOverworldBgPalettes", areas, "Colours"), _props.Get("kOverworldBgPalettes", a), v => _props.Set("kOverworldBgPalettes", a, (byte)v))));
            if (a < _tables.Signs.Count)
                rows.Add(("Signs say", Setting(MessageChoices, _tables.Signs.Get("kOverworld_SignText", a & 0x7f), v => _tables.Signs.Set("kOverworld_SignText", a & 0x7f, v))));
        }
        if (rows.Count > 0) _mapHost.Children.Add(Rows(rows.ToArray()));
        var music = MapProperties.MusicPlaces(a);
        if (music.Length > 0)
        {
            _mapHost.Children.Add(Section("Music", "at each moment of the story"));
            _mapHost.Children.Add(Rows(music.Select(m => (m.Item3, (Control)Setting(Named<MusicTrack>(16), _props.Get(m.Item1, m.Item2) & 0xf,
                v => _props.Set(m.Item1, m.Item2, (byte)(_props.Get(m.Item1, m.Item2) & 0xf0 | v))))).ToArray()));
        }
    }

    private void RoomSettings(MapNode n)
    {
        int r = n.Id;
        var h = _props.Header(r);
        void SetHeader(int b, int v) { var x = _props.Header(r); x[b] = (byte)v; _props.SetHeader(r, x); }
        List<(int, string)> UsedByRooms(int b, string what) => Enumerable.Range(0, MapCatalog.RoomCount).GroupBy(x => (int)_props.Header(x)[b]).OrderBy(gr => gr.Key)
            .Select(gr => (gr.Key, ChoiceWords.Like(gr.Select(MapCatalog.Title).Where(t => !t.StartsWith("Room ")).Take(2)))).ToList() is var l ? ChoiceWords.Apart(l) : null;
        _mapHost.Children.Add(Rows(
            ("Colours", Setting(UsedByRooms(1, "Colours"), h[1], v => SetHeader(1, v))),
            ("Graphics", Setting(UsedByRooms(2, "Graphics"), h[2], v => SetHeader(2, v))),
            ("Sprites' graphics", Setting(UsedByRooms(3, "Graphics"), h[3], v => SetHeader(3, v))),
            ("Effect", Setting(Named<RoomEffect>(256), h[4], v => SetHeader(4, v)))));
        var entrances = Enumerable.Range(0, _tables.Entrances.Count).Where(x => _tables.Entrances.Get(E + "rooms", x) == r).ToList();
        if (entrances.Count > 0)
        {
            _mapHost.Children.Add(Section("Music", "when Link comes in through..."));
            _mapHost.Children.Add(Rows(entrances.Take(8).Select(x => (Events.EntranceName(x), (Control)Setting(MusicChoices, _tables.Entrances.Get(E + "musicTrack", x), v => _tables.Entrances.Set(E + "musicTrack", x, v)))).ToArray()));
        }
        // the other rooms of its floor (or its folder)
        var rooms = n.Parent?.Children.Where(c => c.Kind == MapKind.Room).ToList() ?? new();
        if (rooms.Count > 1)
        {
            _mapHost.Children.Add(Section(n.Parent.Kind == MapKind.Folder && (n.Place != 0 || n.Parent.Parent?.Parent?.Name == "Dungeons") ? "Rooms of this floor" : "Rooms beside it", "click: open"));
            var list = new StackPanel { Spacing = 2 };
            foreach (var room in rooms.Take(40))
            {
                var img = new Image { Width = 34, Height = 24, Stretch = Stretch.UniformToFill };
                RenderOptions.SetBitmapInterpolationMode(img, BitmapInterpolationMode.None);
                Thumb(room, img);
                bool on = room == n;
                var line = new Border
                {
                    CornerRadius = new CornerRadius(8), Padding = new Thickness(6, 4), Background = on ? Ui.Sel : Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand),
                    Child = new StackPanel
                    {
                        Orientation = Orientation.Horizontal, Spacing = 8,
                        Children = { new Border { CornerRadius = new CornerRadius(4), ClipToBounds = true, Child = img }, new TextBlock { Text = room.Name, FontWeight = on ? FontWeight.ExtraBold : FontWeight.Normal, FontSize = 13, VerticalAlignment = VerticalAlignment.Center } },
                    },
                };
                line.PointerEntered += (_, _) => { if (!on) line.Background = Ui.Island; };
                line.PointerExited += (_, _) => { if (!on) line.Background = Brushes.Transparent; };
                line.PointerPressed += (_, e) => { e.Handled = true; if (!on) Select(room); };
                list.Children.Add(line);
            }
            _mapHost.Children.Add(new Border { Background = Ui.Bg, CornerRadius = new CornerRadius(12), Padding = new Thickness(4), Child = list });
        }
    }
}
