using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// A room's stretchable pieces sized without numbers: each piece's real sizes (the game draws it at its 16 sizes - the
/// two bytes' 0-3 each way -, and the different pictures are its steps: 16 along one way for most walls and rails, 4 x 4
/// for floors), handles on the piece chosen (right, bottom, corner: only those that change it), the piece drawn at once
/// by the editor while the mouse or the slider moves, then by the game. And the pictures carried while pieces move.
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>A size of a piece: its bytes' size and its picture (tiles from its place).</summary>
    private sealed record SizeStep(int Sx, int Sy, int X0, int Y0, int W, int H, uint[] Rgba);

    /// <summary>How a piece grows: not at all, along one line of steps (across, down or both together), or across and down apart.</summary>
    private enum Growth { None, Across, Down, Both, TwoWays }

    private sealed class PieceSizes
    {
        public List<SizeStep> All;     // the 16 sizes
        public List<SizeStep> Steps;   // the different ones, smallest first (one line of steps)
        public Growth Growth;
        public int Across, Down;       // TwoWays: the different sizes each way
    }

    private readonly Dictionary<(int Room, int Fam, int Id, int Look), PieceSizes> _sizes = new();
    private readonly HashSet<(int, int, int, int)> _sizesLoading = new();
    private string _handle;            // the handle the mouse drags: "r", "b", "rb"
    private SizeStep _stretchTo;
    private int _sizeTicket;

    private static (int, int, int, int) SizeKey(int room, RoomObject o, int layer) => (room, RoomObjectBytes.Family(o), RoomObjectBytes.Id(o), Math.Min(layer, 1));

    /// <summary>The chosen object's sizes, once the game drew them (null till then: asked for, the frames shown again when known).</summary>
    private PieceSizes SizesOf(RoomItem it)
    {
        if (it is not { Kind: RoomItemKind.Object } || !InRoomObjects) return null;
        var shape = _ro.Get(_open.Id);
        if (it.Index >= shape.Objects[it.Layer].Count) return null;
        var o = shape.Objects[it.Layer][it.Index];
        var key = SizeKey(_open.Id, o, it.Layer);
        if (_sizes.TryGetValue(key, out var known)) return known;
        if (_sizesLoading.Add(key)) _ = LoadSizes(key);
        return null;
    }

    private async Task LoadSizes((int Room, int Fam, int Id, int Look) key)
    {
        var all = await GameEngine.Run(() =>
        {
            var list = new List<SizeStep>();
            int n = key.Fam == 1 ? 4 : 1;
            for (int sx = 0; sx < n; sx++)
                for (int sy = 0; sy < n; sy++)
                {
                    var p = Game.Graphics.Object(key.Room, key.Fam, key.Id, sx, sy, key.Look);
                    list.Add(p.IsEmpty ? new SizeStep(sx, sy, 0, 0, 1, 1, new uint[64]) : new SizeStep(sx, sy, p.X0, p.Y0, p.W, p.H, p.Rgba));
                }
            return list;
        });
        _sizesLoading.Remove(key);
        _sizes[key] = Grow(all);
        if (InRoomObjects && _open.Id == key.Room) ShowRoomBoxes();
        if (_tab == SideTab.Edit && _chosenItem != null) BuildEditPanel();
    }

    // the different sizes and the way they grow
    private static PieceSizes Grow(List<SizeStep> all)
    {
        var s = new PieceSizes { All = all };
        s.Steps = all.GroupBy(z => (z.X0, z.Y0, z.W, z.H)).Select(g => g.First()).OrderBy(z => z.W * z.H).ThenBy(z => z.W).ThenBy(z => z.H).ToList();
        int ws = all.Select(z => z.W).Distinct().Count(), hs = all.Select(z => z.H).Distinct().Count();
        // a way the piece keeps (but for a size or two: the game's size 0 is often its longest, 32 steps, wrapping round the room)
        bool wSame = all.GroupBy(z => z.W).Max(g => g.Count()) >= all.Count - 3, hSame = all.GroupBy(z => z.H).Max(g => g.Count()) >= all.Count - 3;
        if (s.Steps.Count <= 1) s.Growth = Growth.None;
        else if (ws > 1 && hs > 1 && all.GroupBy(z => z.Sx).All(g => g.Select(z => z.W).Distinct().Count() == 1)
                 && all.GroupBy(z => z.Sy).All(g => g.Select(z => z.H).Distinct().Count() == 1))
        {
            s.Growth = Growth.TwoWays;
            s.Across = ws;
            s.Down = hs;
        }
        else s.Growth = ws > 1 && !wSame && (hs == 1 || hSame) ? Growth.Across : hs > 1 && !hSame && (ws == 1 || wSame) ? Growth.Down : Growth.Both;
        return s;
    }

    private SizeStep CurrentSize(PieceSizes s, RoomObject o) => s.All.First(z => z.Sx == RoomObjectBytes.SizeX(o) && z.Sy == RoomObjectBytes.SizeY(o));

    /// <summary>The handles of the one piece chosen that stretches (map pixels), the ways it grows only.</summary>
    private List<(string Name, Point At)> HandlesOf(RoomItem it)
    {
        var list = new List<(string, Point)>();
        if (it == null || _selItems.Count > 1 || _selEvents.Count > 0 || !Choosable(it) || SizesOf(it) is not { } s || s.Growth == Growth.None) return list;
        bool r = s.Growth is Growth.Across or Growth.TwoWays, b = s.Growth is Growth.Down or Growth.TwoWays;
        if (r) list.Add(("r", new Point(it.X + it.W, it.Y + it.H / 2.0)));
        if (b) list.Add(("b", new Point(it.X + it.W / 2.0, it.Y + it.H)));
        if (s.Growth is Growth.Both or Growth.TwoWays) list.Add(("rb", new Point(it.X + it.W, it.Y + it.H)));
        return list;
    }

    /// <summary>The handle under a cell of the map (8 pixels), if any.</summary>
    private string HandleAt(PixelPoint c)
    {
        if (!InRoomObjects || _tool != PaintTool.Select) return null;
        double px = c.X * 8 + 4, py = c.Y * 8 + 4, near = Math.Max(6, 9 / Math.Max(_map.Scale, 0.25));
        foreach (var (name, at) in HandlesOf(_chosenItem))
            if (Math.Abs(px - at.X) <= near && Math.Abs(py - at.Y) <= near) return name;
        return null;
    }

    private void ShowHandles() => _map.Handles = InRoomObjects && _stretchTo == null ? HandlesOf(_chosenItem).Select(h => h.At).ToList() : null;

    private static StandardCursorType HandleCursor(string h) => h switch { "r" => StandardCursorType.SizeWestEast, "b" => StandardCursorType.SizeNorthSouth, _ => StandardCursorType.BottomRightCorner };

    // ---------------------------------------------------------------- dragging a handle

    private void StretchPressed(string handle)
    {
        _handle = handle;
        _routed = 'h';
        _stretchTo = null;
    }

    private void StretchDragged(PixelPoint c)
    {
        if (_chosenItem is not { } it || SizesOf(it) is not { } s) return;
        var o = _ro.Get(_open.Id).Objects[it.Layer][it.Index];
        var now = CurrentSize(s, o);
        double tx = c.X * 8 + 8, ty = c.Y * 8 + 8;
        // the size whose frame ends nearest the mouse (along the handle's ways), the other way kept if it can be
        var pick = s.All.OrderBy(z =>
        {
            double right = (o.X + z.X0 + z.W) * 8, bottom = (o.Y + z.Y0 + z.H) * 8;
            double d = 0;
            if (_handle.Contains('r')) d += Math.Abs(right - tx); else d += Math.Abs(z.W - now.W) * 64;
            if (_handle.Contains('b')) d += Math.Abs(bottom - ty); else d += Math.Abs(z.H - now.H) * 64;
            return d;
        }).ThenBy(z => Math.Abs(z.Sx - now.Sx) + Math.Abs(z.Sy - now.Sy)).First();
        PreviewSize(it, o, s, pick);
    }

    private void StretchReleased()
    {
        var to = _stretchTo;
        _handle = null;
        if (_chosenItem is not { } it || to == null) { EndPreview(); return; }
        var o = _ro.Get(_open.Id).Objects[it.Layer][it.Index];
        if (to.Sx == RoomObjectBytes.SizeX(o) && to.Sy == RoomObjectBytes.SizeY(o)) { EndPreview(); return; }
        Resize(it, to.Sx, to.Sy);   // the game draws it (the picture shown till then)
    }

    // the piece at a size drawn at once over the room (the editor's own picture of it), its frame and the steps said
    private void PreviewSize(RoomItem it, RoomObject o, PieceSizes s, SizeStep z)
    {
        _stretchTo = z;
        var pic = Pic(z.Rgba, z.W * 8, z.H * 8);
        _map.Floating = Bitmaps.From(pic);
        _map.FloatingRect = new Rect((o.X + z.X0) * 8, (o.Y + z.Y0) * 8, z.W * 8, z.H * 8);
        _map.LiftOffset = default;
        _map.Handles = null;
        _map.Boxes = new List<PixelGrid.Box> { new((o.X + z.X0) * 8, (o.Y + z.Y0) * 8, z.W * 8, z.H * 8, kChosenColor, true) };
        _state.Text = $"{it.Name}: {SizeWords(s, z)}";
    }

    private void EndPreview()
    {
        _stretchTo = null;
        _map.Floating = null;
        ShowRoomBoxes();
    }

    /// <summary>A piece's size in words: "5 / 16", "across 2 / 4, down 3 / 4".</summary>
    private static string SizeWords(PieceSizes s, SizeStep z) => s.Growth == Growth.TwoWays
        ? $"across {AcrossStep(s, z)} / {s.Across}, down {DownStep(s, z)} / {s.Down}"
        : $"size {s.Steps.FindIndex(t => (t.X0, t.Y0, t.W, t.H) == (z.X0, z.Y0, z.W, z.H)) + 1} / {s.Steps.Count}";

    private static int AcrossStep(PieceSizes s, SizeStep z) => s.All.Select(t => t.W).Distinct().OrderBy(w => w).ToList().IndexOf(z.W) + 1;
    private static int DownStep(PieceSizes s, SizeStep z) => s.All.Select(t => t.H).Distinct().OrderBy(h => h).ToList().IndexOf(z.H) + 1;

    private static Picture Pic(uint[] rgba, int w, int h)
    {
        var pic = new Picture(w, h);
        for (int i = 0; i < rgba.Length && i < w * h; i++)
        {
            uint c = rgba[i];
            pic.Bgra[i * 4] = (byte)(c >> 16); pic.Bgra[i * 4 + 1] = (byte)(c >> 8); pic.Bgra[i * 4 + 2] = (byte)c; pic.Bgra[i * 4 + 3] = (byte)(c >> 24);
        }
        return pic;
    }

    // ---------------------------------------------------------------- the Edit card's size

    /// <summary>The size of a stretchable piece in the Edit card: a slider of its real steps (two for floors, across and down).</summary>
    private Control SizeControls(RoomItem item, RoomObject o)
    {
        var stack = new StackPanel { Spacing = 4 };
        if (SizesOf(item) is not { } s)
        {
            stack.Children.Add(new TextBlock { Text = "Size: measuring this piece...", Classes = { "muted" }, FontSize = 12 });
            return stack;
        }
        if (s.Growth == Growth.None)
        {
            stack.Children.Add(new TextBlock { Text = "This piece has one size.", Classes = { "muted" }, FontSize = 12 });
            return stack;
        }
        var now = CurrentSize(s, o);
        if (s.Growth == Growth.TwoWays)
        {
            var widths = s.All.Select(t => t.W).Distinct().OrderBy(w => w).ToList();
            var heights = s.All.Select(t => t.H).Distinct().OrderBy(h => h).ToList();
            int a = widths.IndexOf(now.W), d = heights.IndexOf(now.H);
            SizeStep Of(int ai, int di) => s.All.First(t => t.W == widths[ai] && t.H == heights[di]);
            Slider across = null, down = null;
            across = SizeSlider(stack, "Across", widths.Count, a, v => Of(v, (int)down.Value - 1), item, o, s);
            down = SizeSlider(stack, "Down", heights.Count, d, v => Of((int)across.Value - 1, v), item, o, s);
        }
        else
        {
            string label = s.Growth switch { Growth.Across => "Length", Growth.Down => "Height", _ => "Size" };
            int k = s.Steps.FindIndex(t => (t.X0, t.Y0, t.W, t.H) == (now.X0, now.Y0, now.W, now.H));
            SizeSlider(stack, label, s.Steps.Count, k, v => s.Steps[v], item, o, s);
        }
        stack.Children.Add(new TextBlock { Text = "Or drag its handle on the map.", Classes = { "muted" }, FontSize = 12 });
        return stack;
    }

    private Slider SizeSlider(StackPanel into, string label, int steps, int now, Func<int, SizeStep> size, RoomItem item, RoomObject o, PieceSizes s)
    {
        var value = new TextBlock { Text = $"{now + 1} / {steps}", Width = 52, VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeight.Bold };
        var slider = new Slider { Minimum = 1, Maximum = steps, Value = now + 1, TickFrequency = 1, IsSnapToTickEnabled = true, Width = 130, VerticalAlignment = VerticalAlignment.Center };
        slider.ValueChanged += (_, e) =>
        {
            int v = (int)Math.Round(e.NewValue) - 1;
            value.Text = $"{v + 1} / {steps}";
            var z = size(v);
            PreviewSize(item, o, s, z);
            // kept once the slider rests (one change, not one a step)
            KeepSizeSoon(++_sizeTicket, item, o, z);
        };
        into.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8,
            Children = { new TextBlock { Text = label, Width = 52, VerticalAlignment = VerticalAlignment.Center, Classes = { "muted" }, FontSize = 12.5 }, slider, value },
        });
        return slider;
    }

    private async void KeepSizeSoon(int ticket, RoomItem item, RoomObject o, SizeStep z)
    {
        await Task.Delay(350);
        if (ticket != _sizeTicket) return;   // (the slider moved again)
        if (z.Sx == RoomObjectBytes.SizeX(o) && z.Sy == RoomObjectBytes.SizeY(o)) { EndPreview(); return; }
        Resize(item, z.Sx, z.Sy);
    }

    /// <summary>A thing's picture for its card: an object at its size, a door as its type draws in its wall.</summary>
    private Picture CardPicture(RoomItem it)
    {
        var shape = _ro.Get(_open.Id);
        if (it.Kind == RoomItemKind.Object && it.Index < shape.Objects[it.Layer].Count && SizesOf(it) is { } s)
        {
            var z = CurrentSize(s, shape.Objects[it.Layer][it.Index]);
            return z.W * z.H > 1 && z.W <= 64 ? Pic(z.Rgba, z.W * 8, z.H * 8) : null;
        }
        if (it.Kind == RoomItemKind.Door && it.Index < shape.Doors[it.Layer].Count)
        {
            var d = shape.Doors[it.Layer][it.Index];
            return DoorPicture(d.Type, (int)d.Side & 3, 1)?.Pic;
        }
        return null;
    }

    // ---------------------------------------------------------------- pictures carried

    /// <summary>The room's pieces chosen as one picture cut from the room (each in its frame), carried while they move.</summary>
    private void FloatChosenPieces()
    {
        if (!InRoomObjects || _selItems.Count == 0 || _openPicture?.Picture is not { } src) return;
        int x0 = _selItems.Min(i => i.X), y0 = _selItems.Min(i => i.Y), x1 = _selItems.Max(i => i.X + i.W), y1 = _selItems.Max(i => i.Y + i.H);
        x0 = Math.Max(0, x0); y0 = Math.Max(0, y0); x1 = Math.Min(src.Width, x1); y1 = Math.Min(src.Height, y1);
        if (x1 <= x0 || y1 <= y0) return;
        var pic = new Picture(x1 - x0, y1 - y0);
        foreach (var i in _selItems)
            for (int y = Math.Max(i.Y, y0); y < Math.Min(i.Y + i.H, y1); y++)
                Array.Copy(src.Bgra, (y * src.Width + Math.Max(i.X, x0)) * 4, pic.Bgra, ((y - y0) * pic.Width + Math.Max(i.X, x0) - x0) * 4, (Math.Min(i.X + i.W, x1) - Math.Max(i.X, x0)) * 4);
        _map.Floating = Bitmaps.From(pic);
        _map.FloatingRect = new Rect(x0, y0, pic.Width, pic.Height);
    }

    /// <summary>A piece put: its picture at once where it goes, till the game has drawn the room again.</summary>
    private void FloatPut(RoomPiece p, int x, int y)
    {
        _map.Floating = Bitmaps.From(Pic(p.Rgba, p.W * 8, p.H * 8));
        _map.FloatingRect = new Rect((x + p.X0) * 8, (y + p.Y0) * 8, p.W * 8, p.H * 8);
        _map.LiftOffset = default;
    }

    // ---- the self test's hands
    internal IReadOnlyList<Point> HandlesShown => _map.Handles;
    internal string TestSizeWords(RoomItem it) => SizesOf(it) is { } s ? $"{s.Growth} {s.Steps.Count}" : null;
    internal bool FloatingShown => _map.Floating != null;
    internal string TestSizes(RoomItem it) => SizesOf(it) is { } s ? string.Join(" ", s.All.Select(z => $"{z.Sx}{z.Sy}:{z.X0},{z.Y0},{z.W}x{z.H}")) : null;
}
