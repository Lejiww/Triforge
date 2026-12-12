using Triforge.Api;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// An overworld entrance and its doorway (the plan's phase 4): the game takes an entrance only when Link pushes into a
/// doorway tile there (Overworld_UseEntrance: the tile's two bottom squares one of the game's pairs, or a door it
/// opens); an entrance on no such tile is marked (a red "!") and said in Edit, with the doors of the area's graphics
/// to draw there (the game's own, taken from its entrances); a new entrance draws its door too when the palette's
/// "Draw its door" is on and the place has none.
/// </summary>
public sealed partial class MainWindow
{
    private static (int Left, int Right)[] s_doorways;
    private bool _drawDoor = true;

    /// <summary>How Link goes in by an entrance: by its doorway, once its secret is found, once its area's event happened, or never.</summary>
    public enum DoorWay { Doorway, BySecret, ByEvent, Never }

    // the cells around an entrance where the game finds its doorway (its place counted from Link's feet; wide doors)
    private static IEnumerable<PixelPoint> DoorwayCells(OverworldDoor d)
    {
        for (int y = d.Y - 1; y <= d.Y + 1; y++)
            for (int x = d.X; x <= d.X + 1; x++)
                yield return new PixelPoint(x, y);
    }

    /// <summary>A tile Link goes in by (a doorway's bottom squares, or a door the game opens).</summary>
    private bool Doorway(int tile)
    {
        s_doorways ??= Triforge.ZeldaGame.Overworld.DoorwaySquares();
        int q1 = _tiles.Square(tile, 1) & 0x41ff, q0 = _tiles.Square(tile, 0) & 0x41ff;
        if (q1 is 0xe9 or 0x149 or 0x169 || q0 is 0x40e9 or 0x4149 or 0x4169) return true;
        int a = _tiles.Square(tile, 2) & 0x1ff, b = _tiles.Square(tile, 3) & 0x1ff;
        return s_doorways.Contains((a, b));
    }

    /// <summary>How Link goes in by an entrance (its area's tiles as they are now).</summary>
    private DoorWay WayIn(OverworldDoor d)
    {
        if (d.Area >= 0x80) return DoorWay.Doorway;
        if (!_work.TryGetValue(d.Area, out var t)) _work[d.Area] = t = _maps.Tiles(d.Area, MapCatalog.IsLarge(d.Area));
        int h = t.GetLength(0), w = t.GetLength(1);
        var cells = DoorwayCells(d).Where(c => c.X >= 0 && c.Y >= 0 && c.X < w && c.Y < h).ToList();
        if (cells.Any(c => Doorway(t[c.Y, c.X]))) return DoorWay.Doorway;
        // a secret that opens stairs or a door there (a bombed wall, a lifted rock)
        if (_ow.Secrets(d.Area).Any(s => (int)s.What is 0x84 or 0x86 && Math.Abs(s.X - d.X - 1) <= 2 && Math.Abs(s.Y - d.Y) <= 2)) return DoorWay.BySecret;
        // the area's tiles once its event happened (Ether, the pushed grave, the pegs...)
        var over = _sprites?.World?.EventOverlays is { } own && own.TryGetValue($"0x{d.Area:X2}", out var l) ? l
            : _gameOverlays != null && _gameOverlays.TryGetValue(d.Area, out var g) ? g : Array.Empty<int[]>();
        if (over.Any(o => o.Length == 3 && cells.Contains(new PixelPoint(o[0], o[1])) && Doorway(o[2]))) return DoorWay.ByEvent;
        return DoorWay.Never;
    }

    private static string WayInText(DoorWay w) => w switch
    {
        DoorWay.Doorway => "Yes: by its doorway",
        DoorWay.BySecret => "Once its secret is found (bombed, lifted...)",
        DoorWay.ByEvent => "Once its area's event happened",
        _ => "Never: no doorway here, the game does not take it. Draw a door below.",
    };

    // ---------------------------------------------------------------- the doors to draw

    private int[] _areaLooks;   // each area's graphics (the game's)
    private readonly Dictionary<int, List<(int[,] Stamp, int Count)>> _doorStamps = new();

    /// <summary>The doors of a look's areas (the game's entrances there: 2 x 2 tiles, the doorway at the bottom left), the most used first.</summary>
    private List<(int[,] Stamp, int Count)> DoorStamps(int look)
    {
        if (_doorStamps.TryGetValue(look, out var known)) return known;
        var found = new Dictionary<string, (int[,], int)>();
        foreach (var d in _ow.Entrances.Where(d => d.Area < 0x80 && _areaLooks != null && _areaLooks[d.Area] == look))
        {
            var t = _maps.Tiles(d.Area, MapCatalog.IsLarge(d.Area));
            int x = d.X + 1, y = d.Y;
            if (y < 1 || x + 1 >= t.GetLength(1) || y >= t.GetLength(0) || !Doorway(t[y, x])) continue;
            var s = new int[2, 2] { { t[y - 1, x], t[y - 1, x + 1] }, { t[y, x], t[y, x + 1] } };
            string key = string.Join(",", s.Cast<int>());
            found[key] = found.TryGetValue(key, out var f) ? (f.Item1, f.Item2 + 1) : (s, 1);
        }
        return _doorStamps[look] = found.Values.OrderByDescending(v => v.Item2).Select(v => (v.Item1, v.Item2)).ToList();
    }

    /// <summary>A door's tiles put at an entrance (its doorway where the game finds it), into the area's map.</summary>
    private bool DrawDoorTiles(OverworldDoor d, int[,] stamp)
    {
        if (_open?.Kind != MapKind.Area || _open.Id != d.Area) return false;
        LeaveAfter();
        var t = _work[d.Area];
        var changes = new List<(int, int, int)>();
        for (int y = 0; y < 2; y++)
            for (int x = 0; x < 2; x++)
            {
                int tx = d.X + 1 + x, ty = d.Y - 1 + y;
                if (tx >= 0 && ty >= 0 && tx < t.GetLength(1) && ty < t.GetLength(0)) changes.Add((tx, ty, stamp[y, x]));
            }
        var old = (int[,])t.Clone();
        Apply(changes);
        try { _maps.SetTiles(d.Area, MapCatalog.IsLarge(d.Area), _work[d.Area]); }
        catch (TableFullException e)
        {
            var back = new List<(int, int, int)>();
            foreach (var (x, y, _) in changes) back.Add((x, y, old[y, x]));
            Apply(back);
            _state.Text = e.Message;
            return false;
        }
        return true;
    }

    /// <summary>A door drawn at an entrance from its card: one step.</summary>
    private void DrawDoor(OverworldDoor d, int[,] stamp)
    {
        var step = Begin("Draw a door", new[] { $"tiles:{d.Area}" });
        bool ok = DrawDoorTiles(d, stamp);
        End(step);
        if (!ok) return;
        ShowMarkers();
        if (_tab == SideTab.Edit) BuildEditPanel();
        _state.Text = "Door drawn: Link goes in there. Undo: Ctrl+Z.";
    }

    /// <summary>The entrance's card: how Link goes in, and the doors to draw when he cannot.</summary>
    private void WayInRows(OverworldDoor d)
    {
        var way = WayIn(d);
        var text = Wrap(WayInText(way));
        if (way == DoorWay.Never) text.Foreground = new SolidColorBrush(Color.Parse("#e7766f"));
        _editHost.Children.Add(Rows(("Link goes in", text)));
        if (_openPicture == null) return;
        var stamps = DoorStamps(_openPicture.Look);
        if (stamps.Count > 0)
        {
            var row = new WrapPanel { Margin = new Thickness(0, 4) };
            foreach (var (stamp, count) in stamps.Take(10))
            {
                var pic = new Picture(32, 32);
                for (int y = 0; y < 2; y++)
                    for (int x = 0; x < 2; x++)
                        if (_openPicture.TilePictures.TryGetValue(stamp[y, x], out var px)) GameEngine.Blit(pic, px, x * 16, y * 16);
                var s = stamp;
                var b = Tile(Fitted(Bitmaps.From(pic), 32, 32), $"Draw this door here (the game's, {count} time(s))", () => DrawDoor(d, s), false);
                row.Children.Add(b);
            }
            _editHost.Children.Add(new TextBlock { Text = way == DoorWay.Never ? "Draw a door:" : "Draw another door:", FontSize = 12.5, Foreground = Ui.Muted, Margin = new Thickness(0, 4, 0, 0) });
            _editHost.Children.Add(row);
        }
        var auto = new CheckBox { Content = "Draw a door with each new entrance (where there is none)", IsChecked = _drawDoor, FontSize = 12.5 };
        auto.IsCheckedChanged += (_, _) => _drawDoor = auto.IsChecked == true;
        _editHost.Children.Add(auto);
    }

    // ---- the self test's hands
    internal List<(OverworldDoor Door, DoorWay Way)> GameDoorWays() => _ow.Entrances.Where(d => d.Area < 0x80).Select(d => (d, WayIn(d))).ToList();
    internal DoorWay TestWayIn(OverworldDoor d) => WayIn(d);
    internal int DoorStampCount => _openPicture == null ? 0 : DoorStamps(_openPicture.Look).Count;
    internal void TestDrawDoor(OverworldDoor d, int i) => DrawDoor(d, DoorStamps(_openPicture.Look)[i].Stamp);
    internal bool DrawDoorOn { get => _drawDoor; set => _drawDoor = value; }
    internal bool TestIsDoorway(int tile) => Doorway(tile);
    internal int[] AreaLooks => _areaLooks;
    internal void TestStampBrush(int[,] s) { _placing = null; SetBrush(s); }
    /// <summary>The open area's sprites (each moment of the story) and secrets taken away, one step (as Select all, Delete).</summary>
    internal void TestEmptyArea() => Change(() =>
    {
        for (int st = 0; st < 3; st++) _ow.SetSprites(_open.Id, st, new List<OverworldSprite>());
        _ow.SetSecrets(_open.Id, new List<OverworldSecret>());
    });
    internal void TestWhirlpoolTo(int to)
    {
        int j = WhirlpoolOf(_open.Id), n = MapCatalog.IsLarge(to) ? 64 : 32;
        Change(() => _tables.PlaceBird(9 + j, to, n / 2, n / 2, MapCatalog.IsLarge(to)));
    }
    internal int TestWhirlpoolRow => WhirlpoolOf(_open.Id);
    internal int WarningMarks => _map.Markers.Count(m => m.Badge == "!");
    internal void TestChooseEvent(object source)
    {
        _chosenEvent = _events.FirstOrDefault(e => Equals(e.Source, source));
        _evCell = _chosenEvent is { } ev ? new PixelPoint(ev.X, ev.Y) : null;
        ShowTab(SideTab.Edit);
        ShowMarkers();
    }
}
