using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// Where a room made in the editor leads by its stairs and its holes, in plain words: the game numbers a room's stairs
/// as it draws them (the tile under each one says which of the header's four is its), so the editor reads them from the
/// room as the game drew it and names each one by its piece; its holes are its pits. Each "leads to" is a room of its
/// place (another floor most often, its own bank given: any floor); a stairs given a room whose stairs lead nowhere yet
/// gets the way back too. One step to undo.
/// </summary>
public sealed partial class MainWindow
{
    private static readonly HashSet<byte> kStairTiles = new() { 0x26, 0x38, 0x39, 0x5e, 0x5f };

    /// <summary>A room's stairs as the game drew them: their number (1-4) and a tile of each (8 pixels).</summary>
    private static List<(int Slot, int X, int Y)> StairsIn(MapPicture mp)
    {
        var l = new List<(int Slot, int X, int Y)>();
        if (mp?.Attributes == null) return l;
        for (int i = 64; i < mp.Attributes.Length; i++)
        {
            byte v = mp.Attributes[i];
            // (the number under the stairs' tile, or over it: stairs down)
            if ((v & 0xf8) != 0x30 || !kStairTiles.Contains(mp.Attributes[i - 64]) && !(i + 64 < mp.Attributes.Length && kStairTiles.Contains(mp.Attributes[i + 64]))) continue;
            int slot = (v & 3) + 1;
            if (!l.Any(s => s.Slot == slot)) l.Add((slot, i % 64, i / 64 % 64));
        }
        return l.OrderBy(s => s.Slot).ToList();
    }

    /// <summary>A room has pits (Link falls through them to the room its hole leads to).</summary>
    private static bool HasPits(MapPicture mp) => mp?.Attributes?.Any(a => a == 0x20) == true;

    /// <summary>Where a way (0 the hole, 1-4 the stairs) of a room made leads; -1: nowhere yet.</summary>
    private int WayOf(int room, int way)
    {
        if (_places.Room(room) is not { } r || r.TravelHigh.Length <= way || r.TravelHigh[way] < 0) return -1;
        return r.TravelHigh[way] << 8 | _props.Header(room)[9 + way];
    }

    // a way set (inside a step)
    private void SetWayNow(int room, int way, int to)
    {
        if (_places.Room(room) is not { } r) return;
        var h = _props.Header(room);
        h[9 + way] = (byte)(to >= 0 ? to : 0);
        _props.PutExtra(room, h);
        r.TravelHigh[way] = to >= 0 ? to >> 8 : -1;
    }

    /// <summary>
    /// A way of a room made given a room (one step to undo); stairs: the room it leads to gets the way back when one of
    /// its stairs leads nowhere yet.
    /// </summary>
    private async Task SetWay(int room, int way, int to)
    {
        if (_places.Room(room) is not { } r || WayOf(room, way) == to) return;
        int backSlot = -1;
        if (way > 0 && to >= 0 && _places.Room(to) != null)
        {
            if (!_drawn.TryGetValue((MapKind.Room, to), out var tp))
            {
                try { tp = await GameEngine.Room(to, _props.Header(to), _ro.Get(to)); _drawn[(MapKind.Room, to)] = tp; }
                catch { tp = null; }
            }
            backSlot = StairsIn(tp).Select(s => s.Slot).FirstOrDefault(s => WayOf(to, s) < 0, -1);
        }
        string what = way == 0 ? "its holes" : $"its stairs {way}";
        var step = Begin($"{r.Name}: {what} lead to {(to >= 0 ? _places.Room(to)?.Name ?? MapCatalog.Title(to) : "nowhere")}", new[] { "rooms" }, session: false);
        SetWayNow(room, way, to);
        if (backSlot > 0) SetWayNow(to, backSlot, room);
        End(step);
        _state.Text = backSlot > 0 ? $"Its stairs lead to {_places.Room(to)?.Name}, and that room's stairs {backSlot} back here." : "Set.";
        if (_tab == SideTab.Map) BuildMapPanel();
    }

    /// <summary>The Map tab's card of a room made: its stairs and holes, each with where it leads.</summary>
    private void WaysCard()
    {
        if (_open?.Kind != MapKind.Room || _places.Room(_open.Id) is not { } r) return;
        _mapHost.Children.Add(Section("Its ways", "stairs and holes to other rooms"));
        var stairs = StairsIn(_openPicture);
        bool pits = HasPits(_openPicture);
        if (stairs.Count == 0 && !pits)
        {
            _mapHost.Children.Add(new TextBlock { Text = "Put stairs or a pit in the room (Place tab: \"stairs\", \"pit\"): where they lead is chosen here.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
            return;
        }
        var rooms = _places.Rooms.Where(x => x.Place == r.Place && x.Id != r.Id).OrderByDescending(x => x.Floor).ThenBy(x => x.Id).ToList();
        var labels = new List<string> { "Nowhere yet" };
        labels.AddRange(rooms.Select(x => $"{FloorName(x.Floor)} · {x.Name}"));
        var stairsAt = stairs.GroupBy(x => x.Slot).ToDictionary(x => x.Key, x => (x.First().X, x.First().Y));
        void Row(string text, string tip, int way)
        {
            var box = new ComboBox { ItemsSource = labels, MinWidth = 180, HorizontalAlignment = HorizontalAlignment.Stretch };
            int now = WayOf(r.Id, way);
            box.SelectedIndex = now < 0 ? 0 : rooms.FindIndex(x => x.Id == now) + 1;
            ToolTip.SetTip(box, tip);
            box.SelectionChanged += (_, _) =>
            {
                int i = box.SelectedIndex;
                int to = i <= 0 ? -1 : rooms[i - 1].Id;
                if (to != WayOf(r.Id, way)) _ = SetWay(r.Id, way, to);
            };
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Margin = new Thickness(0, 0, 0, 6) };
            var pick = new Button { Content = "…", Margin = new Thickness(6, 0, 0, 0), Padding = new Thickness(8, 4) };
            ToolTip.SetTip(pick, "Choose it in pictures: the rooms of the place, where Link arrives, the way back");
            var at = way == 0 ? (-1, -1) : stairsAt.TryGetValue(way, out var sa) ? sa : (-1, -1);
            pick.Click += (_, _) => StartWay(r.Id, way, at.Item1, at.Item2);
            Grid.SetColumn(pick, 2);
            g.Children.Add(pick);
            var label = new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0), Width = 130, TextWrapping = TextWrapping.Wrap };
            g.Children.Add(label);
            Grid.SetColumn(box, 1);
            g.Children.Add(box);
            _mapHost.Children.Add(g);
        }
        if (pits) Row("Its holes ▼", "The room Link falls to through the room's pits and teleporters (at the same place in it)", 0);
        foreach (var (slot, x, y) in stairs)
        {
            var piece = _items.FirstOrDefault(it => it.Kind == RoomItemKind.Object && it.Contains(x * 8 + 4, y * 8 - 4));
            Row(piece != null ? $"{piece.Name}" : $"Stairs {slot}", $"Where these stairs lead (stairs {slot} of the room, at {x / 2}, {y / 2}): Link arrives at the stairs at the same place there", slot);
        }
        _mapHost.Children.Add(new TextBlock { Text = "Link arrives at the same place in the room it leads to: put its stairs there too.", Foreground = Ui.Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) });
    }

    // ---- the self test's hands
    internal List<(int Slot, int X, int Y)> TestStairs => StairsIn(_openPicture);
    internal bool TestPits => HasPits(_openPicture);
    internal int TestWayOf(int room, int way) => WayOf(room, way);
    internal Task TestSetWay(int room, int way, int to) => SetWay(room, way, to);
}
