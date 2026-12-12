using Triforge.Api;
using Canvas = Avalonia.Controls.Canvas;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The areas beside the one open (the plan's phase 4): a strip of each, faded, along the map's edges, as the game draws
/// them (with their changes); a click on one goes there; the pencil paints on it (the tiles go into that area: one step
/// to undo), so a path or a river is drawn across the edge. Shown or hidden with the view's "Areas beside" (N).
/// </summary>
public sealed partial class MainWindow
{
    private const int kBeside = 64;   // the strip's depth, map pixels (4 tiles)
    private readonly Canvas _besideLayer = new() { IsHitTestVisible = true };
    private bool _showBeside;
    private int _besideRequest;

    private sealed record Strip(int Area, PixelRect At, PixelRect From, Image Img);
    private readonly List<Strip> _strips = new();

    // the neighbour's strokes: the area painted, its tiles before, the last cell
    private int _besideArea = -1;
    private int[,] _besideBefore;
    private PixelPoint _besideLast;

    /// <summary>Each side's areas beside the open one: their part along its edge (the area, where it is on our map, where in its own).</summary>
    private List<(int Area, PixelRect At, PixelRect From)> BesideParts()
    {
        var l = new List<(int, PixelRect, PixelRect)>();
        if (_open?.Kind != MapKind.Area || _open.Id >= 0x80) return l;
        int a = _open.Id, world = a & 0x40, head = a & 0x3f;
        int s = MapCatalog.IsLarge(a) ? 2 : 1, col = head & 7, row = head >> 3;
        var heads = Triforge.ZeldaGame.OwLayout.Make(x => (byte)_tables.Layout.Get("kOverworldMapIsSmall", x | world));
        int E = kBeside;
        for (int side = 0; side < 4; side++)
            for (int i = 0; i < s; i++)
            {
                int c = side switch { 0 or 1 => col + i, 2 => col - 1, _ => col + s };
                int r = side switch { 0 => row - 1, 1 => row + s, _ => row + i };
                if (c < 0 || c > 7 || r < 0 || r > 7) continue;
                int h = heads[r * 8 + c];
                int hc = h & 7, hr = h >> 3;
                int fx = (c - hc) * 512, fy = (r - hr) * 512;   // that screen in the neighbour's picture
                var (at, from) = side switch
                {
                    0 => (new PixelRect(i * 512, -E, 512, E), new PixelRect(fx, fy + 512 - E, 512, E)),
                    1 => (new PixelRect(i * 512, s * 512, 512, E), new PixelRect(fx, fy, 512, E)),
                    2 => (new PixelRect(-E, i * 512, E, 512), new PixelRect(fx + 512 - E, fy, E, 512)),
                    _ => (new PixelRect(s * 512, i * 512, E, 512), new PixelRect(fx, fy, E, 512)),
                };
                l.Add((h | world, at, from));
            }
        return l;
    }

    /// <summary>The strips drawn again (an area opened, the zoom, a neighbour painted or put back).</summary>
    private async void ShowBeside()
    {
        int request = ++_besideRequest;
        _besideLayer.Children.Clear();
        _strips.Clear();
        var parts = _showBeside ? BesideParts() : new();
        PadForBeside(parts.Count > 0);
        if (parts.Count == 0) return;
        double z = _map.Scale;
        foreach (var (area, at, from) in parts)
        {
            var img = new Image { Width = at.Width * z, Height = at.Height * z, Opacity = 0.42, Stretch = Stretch.Fill, Cursor = new Cursor(StandardCursorType.Hand) };
            RenderOptions.SetBitmapInterpolationMode(img, BitmapInterpolationMode.None);
            Canvas.SetLeft(img, at.X * z); Canvas.SetTop(img, at.Y * z);
            var strip = new Strip(area, at, from, img);
            ToolTip.SetTip(img, $"{MapCatalog.AreaName(area)}: a click goes there; the pencil paints on it");
            img.PointerEntered += (_, _) => img.Opacity = 0.7;
            img.PointerExited += (_, _) => img.Opacity = 0.42;
            img.PointerPressed += (_, e) => { e.Handled = true; BesidePressed(strip, e.GetPosition(img)); e.Pointer.Capture(img); };
            img.PointerMoved += (_, e) => { if (_besideArea == strip.Area) BesidePaint(strip, e.GetPosition(img)); };
            img.PointerReleased += (_, e) => { e.Pointer.Capture(null); BesideEnd(); };
            _besideLayer.Children.Add(img);
            _strips.Add(strip);
        }
        // the area's own edge marked, each neighbour named on its strip
        if (_map.Bitmap != null)
        {
            var edge = new Avalonia.Controls.Shapes.Rectangle { Width = _map.Bitmap.PixelSize.Width * z + 2, Height = _map.Bitmap.PixelSize.Height * z + 2, Stroke = new SolidColorBrush(Color.FromArgb(150, 242, 193, 125)), StrokeThickness = 1, StrokeDashArray = new Avalonia.Collections.AvaloniaList<double> { 4, 3 }, IsHitTestVisible = false };
            Canvas.SetLeft(edge, -1); Canvas.SetTop(edge, -1);
            _besideLayer.Children.Add(edge);
        }
        foreach (var g in _strips.GroupBy(x => (x.Area, Side: x.At.Y < 0 ? 0 : x.At.X < 0 ? 2 : x.At.X >= 512 && x.At.Width == kBeside ? 3 : 1)))
        {
            var first = g.First().At;
            int len = g.Sum(x => Math.Max(x.At.Width, x.At.Height));
            var name = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(210, 29, 18, 25)), CornerRadius = new CornerRadius(8), Padding = new Thickness(7, 2), IsHitTestVisible = false,
                Child = new TextBlock { Text = (g.Key.Side switch { 0 => "↑ ", 1 => "↓ ", 2 => "← ", _ => "→ " }) + MapCatalog.AreaName(g.Key.Area), FontSize = 11.5, Foreground = Brushes.White },
            };
            bool across = g.Key.Side < 2;
            double cx = (first.X + (across ? len / 2.0 : kBeside / 2.0)) * z, cy = (first.Y + (across ? kBeside / 2.0 : len / 2.0)) * z;
            name.Measure(Size.Infinity);
            Canvas.SetLeft(name, cx - name.DesiredSize.Width / 2); Canvas.SetTop(name, cy - name.DesiredSize.Height / 2);
            if (across || kBeside * z >= name.DesiredSize.Width + 8) _besideLayer.Children.Add(name);   // (a side strip too narrow: its tooltip names it)
        }
        foreach (var area in parts.Select(p => p.Area).Distinct())
        {
            MapPicture mp;
            try { mp = await BesidePicture(area); }
            catch { continue; }
            if (request != _besideRequest) return;
            foreach (var st in _strips.Where(x => x.Area == area))
                st.Img.Source = Bitmaps.Crop(mp.Picture, st.From.X, st.From.Y, st.From.Width, st.From.Height);
        }
    }

    // an area's picture as it is now (its changes)
    private async Task<MapPicture> BesidePicture(int area)
    {
        if (_drawn.TryGetValue((MapKind.Area, area), out var mp)) return mp;
        if (!_work.TryGetValue(area, out var tiles)) _work[area] = tiles = _maps.Tiles(area, MapCatalog.IsLarge(area));
        mp = await GameEngine.Area(area, (int[,])tiles.Clone());
        _drawn[(MapKind.Area, area)] = mp;
        return mp;
    }

    // room around the map for the strips (the room's layers panel keeps its own)
    private void PadForBeside(bool on)
    {
        if (_mapPad == null || InRoomObjects) return;
        double e = on ? kBeside * _map.Scale : 0;
        _mapPad.Padding = new Thickness(24 + e, 24 + e, 24 + e, 24 + e);
    }

    // a press: the pencil paints on the neighbour, else it is opened
    private void BesidePressed(Strip st, Point p)
    {
        if (_tool == PaintTool.Pencil && _brush != null && _placing == null && CanPaint)
        {
            _besideArea = st.Area;
            _besideBefore = (int[,])_work[st.Area].Clone();
            _besideLast = new PixelPoint(-1, -1);
            BesidePaint(st, p);
            return;
        }
        if (Find(Maps, MapKind.Area, st.Area) is { } n) { _travelBack.Push((_open, _mapScroll.Offset)); Select(n); }
    }

    /// <summary>The area beside the one open on a side (its strip's: the middle one of a long side), else null.</summary>
    private MapNode AreaBeside(int side)
    {
        var on = BesideParts().Where(x => SideOf(x.At) == side).ToList();
        if (on.Count == 0) return null;
        return Find(Maps, MapKind.Area, on[on.Count / 2].Area);
    }

    // which side of the map a strip is on: 0 top, 1 bottom, 2 left, 3 right
    private static int SideOf(PixelRect at) => at.Y < 0 ? 0 : at.X < 0 ? 2 : at.X >= 512 && at.Width == kBeside ? 3 : 1;

    // the brush put on the neighbour's tile under the pointer
    private void BesidePaint(Strip st, Point p)
    {
        if (_besideArea != st.Area || !_work.TryGetValue(st.Area, out var t)) return;
        double z = _map.Scale;
        int x = (st.From.X + (int)(p.X / z)) / 16, y = (st.From.Y + (int)(p.Y / z)) / 16;
        if (x < 0 || y < 0 || x >= t.GetLength(1) || y >= t.GetLength(0) || new PixelPoint(x, y) == _besideLast) return;
        _besideLast = new PixelPoint(x, y);
        bool changed = false;
        for (int by = 0; by < _brush.GetLength(0); by++)
            for (int bx = 0; bx < _brush.GetLength(1); bx++)
            {
                int tx = x + bx, ty = y + by, v = _brush[by, bx];
                if (v < 0 || tx >= t.GetLength(1) || ty >= t.GetLength(0) || t[ty, tx] == v) continue;
                t[ty, tx] = v;
                changed = true;
            }
        if (!changed) return;
        _drawn.Remove((MapKind.Area, st.Area));
        ShowBeside();
    }

    // the neighbour's stroke kept: its tiles into the game data's maps, one step to undo
    private void BesideEnd()
    {
        int area = _besideArea;
        _besideArea = -1;
        if (area < 0 || !_work.TryGetValue(area, out var after) || Same(_besideBefore, after)) return;
        try { _maps.SetTiles(area, MapCatalog.IsLarge(area), after); }
        catch (TableFullException e)
        {
            _work[area] = _besideBefore;
            _maps.SetTiles(area, MapCatalog.IsLarge(area), _besideBefore);
            _drawn.Remove((MapKind.Area, area));
            ShowBeside();
            _state.Text = e.Message;
            return;
        }
        // (the step's place: the area open, where the strip shows it; the area painted marked changed)
        var step = Begin("Paint " + MapCatalog.AreaName(area) + " (beside)", Array.Empty<string>(), session: false);
        step.Maps.Add((MapKind.Area, area));
        step.Before[$"tiles:{area}"] = _besideBefore;
        step.After[$"tiles:{area}"] = (int[,])after.Clone();
        Push(step);
        Changed();
        _state.Text = $"Painted on {MapCatalog.AreaName(area)} (beside). Undo: Ctrl+Z.";
    }

    private void SetBesideView(bool on)
    {
        _showBeside = on;
        ShowBeside();
        ShowLayers();
        ShowEdges();
        _state.Text = on ? "The areas beside: faded along the edges; a click goes there, the pencil paints on them (N to hide)." : "The areas beside: the pills on the edges (Ctrl+arrows) go there.";
    }

    // ---- the self test's hands
    internal int BesideStrips => _strips.Count(s => s.Img.Source != null);
    internal List<(int Area, PixelRect At)> BesideList => _strips.Select(s => (s.Area, s.At)).ToList();
    internal void TestBesidePaint(int area, int mapX, int mapY)
    {
        var st = _strips.First(s => s.Area == area && s.At.Contains(new PixelPoint(mapX, mapY)));
        var p = new Point((mapX - st.At.X) * _map.Scale, (mapY - st.At.Y) * _map.Scale);
        BesidePressed(st, p);
        BesideEnd();
    }
    internal void TestBesideClick(int area) { var st = _strips.First(s => s.Area == area); var t = _tool; SetTool(PaintTool.Select); BesidePressed(st, new Point(4, 4)); SetTool(t); }
    internal void TestBesideView(bool on) => SetBesideView(on);
    internal int[,] TestTiles(int area) => _work.TryGetValue(area, out var t) ? t : _maps.Tiles(area, MapCatalog.IsLarge(area));
}
