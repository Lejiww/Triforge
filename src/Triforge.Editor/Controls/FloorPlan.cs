using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Triforge.Editor.Controls;

/// <summary>
/// A dungeon's floor seen whole: its rooms at their places on the game's grid (each a 512 x 512 picture drawn by the
/// game), the doors between rooms that touch, the stairs and holes to other floors, the empty places beside the rooms
/// where a new room can go. The whole floor fitted in the control; a click opens a room (or an empty place).
/// </summary>
public sealed class FloorPlan : Control
{
    /// <summary>A room on the plan: its place on the grid, its picture (null till drawn), its name, its ways out.</summary>
    public sealed class Room
    {
        public int Id, X, Y;
        public string Name;
        public IImage Picture;
        public List<(string Text, bool Up, int ToFloor)> Ways = new();
        /// <summary>Doors on its walls that lead to a room of the plan: (side, the door's middle along the wall, 0-512).</summary>
        public List<(int Side, int At)> Doors = new();
    }

    private List<Room> _rooms = new();
    private List<(int X, int Y)> _empty = new();
    private int _current = -1;
    private object _hover;   // a Room, or an empty place (int X, int Y)
    private double _scale = 1, _ox, _oy;
    private int _x0, _y0;
    private const int Cell = 512;

    public IReadOnlyList<Room> Rooms => _rooms;
    public IReadOnlyList<(int X, int Y)> EmptyPlaces => _empty;

    /// <summary>A room clicked (its id).</summary>
    public event Action<int> RoomClicked;
    /// <summary>An empty place clicked (its place on the grid).</summary>
    public event Action<int, int> EmptyClicked;
    /// <summary>A way (stairs, hole) clicked: the floor it goes to.</summary>
    public event Action<int> FloorClicked;
    /// <summary>What is under the mouse, in words (null: nothing).</summary>
    public event Action<string> HoverText;

    /// <summary>The plan shown: the floor's rooms, the empty places offered, the room open now.</summary>
    public void Show(List<Room> rooms, List<(int X, int Y)> empty, int current)
    {
        _rooms = rooms;
        _empty = empty;
        _current = current;
        _hover = null;
        InvalidateVisual();
    }

    /// <summary>A room's picture known (drawn by the game).</summary>
    public void SetPicture(int id, IImage picture)
    {
        foreach (var r in _rooms.Where(r => r.Id == id)) r.Picture = picture;
        InvalidateVisual();
    }

    // the whole floor (its empty places too) fitted in the control
    private void Fit()
    {
        var all = _rooms.Select(r => (r.X, r.Y)).Concat(_empty).ToList();
        if (all.Count == 0) { _scale = 1; return; }
        _x0 = all.Min(p => p.X); _y0 = all.Min(p => p.Y);
        int w = all.Max(p => p.X) - _x0 + 1, h = all.Max(p => p.Y) - _y0 + 1;
        double pad = 24, top = 64;
        _scale = Math.Min((Bounds.Width - pad * 2) / (w * Cell), (Bounds.Height - pad - top) / (h * Cell));
        _scale = Math.Clamp(_scale, 0.05, 1.0);
        _ox = (Bounds.Width - w * Cell * _scale) / 2;
        _oy = top + (Bounds.Height - top - pad - h * Cell * _scale) / 2;
    }

    private Rect CellRect(int x, int y) => new(_ox + (x - _x0) * Cell * _scale, _oy + (y - _y0) * Cell * _scale, Cell * _scale, Cell * _scale);

    public override void Render(DrawingContext ctx)
    {
        ctx.FillRectangle(new SolidColorBrush(Color.Parse("#171018")), new Rect(Bounds.Size));
        Fit();
        var typeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.SemiBold);
        var bold = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold);
        double fs = Math.Clamp(Cell * _scale * 0.065, 10, 16);
        // the empty places beside the rooms
        foreach (var (x, y) in _empty)
        {
            var r = CellRect(x, y).Deflate(Cell * _scale * 0.03);
            bool on = _hover is ValueTuple<int, int> h && h == (x, y);
            var ink = new SolidColorBrush(Color.Parse(on ? "#f2c27b" : "#5a4a5d"));
            ctx.DrawRectangle(on ? new SolidColorBrush(Color.Parse("#f2c27b"), 0.08) : null, new Pen(ink, 2, new DashStyle(new double[] { 5, 4 }, 0)), r, 8, 8);
            var t = new FormattedText("+ New room", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, bold, fs, ink);
            ctx.DrawText(t, new Point(r.Center.X - t.Width / 2, r.Center.Y - t.Height / 2));
        }
        // the rooms
        foreach (var room in _rooms)
        {
            var r = CellRect(room.X, room.Y);
            var inner = r.Deflate(2);
            if (room.Picture != null)
                using (ctx.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.MediumQuality }))
                    ctx.DrawImage(room.Picture, new Rect(room.Picture.Size), inner);
            else
            {
                ctx.FillRectangle(new SolidColorBrush(Color.Parse("#2a1d25")), inner);
                var t = new FormattedText("…", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, bold, fs * 2, new SolidColorBrush(Color.Parse("#8a7a8d")));
                ctx.DrawText(t, new Point(inner.Center.X - t.Width / 2, inner.Center.Y - t.Height / 2));
            }
            bool cur = room.Id == _current, hov = _hover == room;
            ctx.DrawRectangle(null, new Pen(new SolidColorBrush(cur ? Color.Parse("#f2c27b") : hov ? Colors.White : Colors.Black), cur || hov ? 4 : 2), inner);
            // its name
            var name = new FormattedText(room.Name, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, fs, new SolidColorBrush(Color.Parse("#f3e9ef")))
            { MaxTextWidth = Math.Max(10, inner.Width - 16), MaxLineCount = 1, Trimming = TextTrimming.CharacterEllipsis };
            var strip = new Rect(inner.X + 4, inner.Bottom - name.Height - 10, inner.Width - 8, name.Height + 6);
            ctx.FillRectangle(new SolidColorBrush(Color.Parse("#d9140e16")), strip);
            ctx.DrawText(name, new Point(strip.X + 6, strip.Y + 3));
            // its stairs and holes
            double bx = inner.Right - 6;
            foreach (var (text, up, _) in room.Ways)
            {
                var t = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, bold, fs * 0.9, new SolidColorBrush(Color.Parse("#1a1015")));
                var b = new Rect(bx - t.Width - 14, inner.Y + 6, t.Width + 14, t.Height + 6);
                ctx.DrawRectangle(new SolidColorBrush(Color.Parse(up ? "#f2c27b" : "#7fa8f2")), null, b, 7, 7);
                ctx.DrawText(t, new Point(b.X + 7, b.Y + 3));
                bx = b.X - 4;
            }
        }
        // the doors between rooms (over the walls they cross)
        var door = new SolidColorBrush(Color.Parse("#7fa8f2"));
        foreach (var room in _rooms)
        {
            var r = CellRect(room.X, room.Y);
            double s = Math.Max(5, 26 * _scale), l = Math.Max(10, 40 * _scale);
            foreach (var (side, at) in room.Doors)
            {
                double a = at * _scale;
                var d = side switch
                {
                    0 => new Rect(r.X + a - l / 2, r.Y - s / 2, l, s),
                    1 => new Rect(r.X + a - l / 2, r.Bottom - s / 2, l, s),
                    2 => new Rect(r.X - s / 2, r.Y + a - l / 2, s, l),
                    _ => new Rect(r.Right - s / 2, r.Y + a - l / 2, s, l),
                };
                ctx.DrawRectangle(door, new Pen(Brushes.Black, 1.5), d, 3, 3);
            }
        }
    }

    private object HitAt(Point p, out int floor)
    {
        floor = int.MinValue;
        foreach (var room in _rooms)
        {
            var r = CellRect(room.X, room.Y);
            if (!r.Contains(p)) continue;
            // a way's badge (its floor)
            var inner = r.Deflate(2);
            double fs = Math.Clamp(Cell * _scale * 0.065, 10, 16), bx = inner.Right - 6;
            var bold = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold);
            foreach (var (text, _, to) in room.Ways)
            {
                var t = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, bold, fs * 0.9, Brushes.Black);
                var b = new Rect(bx - t.Width - 14, inner.Y + 6, t.Width + 14, t.Height + 6);
                if (b.Contains(p)) floor = to;
                bx = b.X - 4;
            }
            return room;
        }
        foreach (var (x, y) in _empty)
            if (CellRect(x, y).Contains(p)) return (x, y);
        return null;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var h = HitAt(e.GetPosition(this), out int floor);
        Cursor = h != null ? new Cursor(StandardCursorType.Hand) : Cursor.Default;
        if (Equals(h, _hover)) return;
        _hover = h;
        HoverText?.Invoke(h switch
        {
            Room r => floor != int.MinValue ? "Its stairs or hole: click to see that floor" : $"{r.Name}: click to open it",
            ValueTuple<int, int> => "An empty place: a new room here",
            _ => null,
        });
        InvalidateVisual();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _hover = null;
        HoverText?.Invoke(null);
        InvalidateVisual();
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        Press(e.GetPosition(this));
        e.Handled = true;
    }

    /// <summary>A click at a point of the control (the self test's hand too).</summary>
    public void Press(Point p)
    {
        switch (HitAt(p, out int floor))
        {
            case Room r when floor != int.MinValue: FloorClicked?.Invoke(floor); break;
            case Room r: RoomClicked?.Invoke(r.Id); break;
            case ValueTuple<int, int> c: EmptyClicked?.Invoke(c.Item1, c.Item2); break;
        }
    }

    /// <summary>Where a room (or a place) of the grid is drawn now (the self test's eye).</summary>
    public Rect PlaceRect(int x, int y) { Fit(); return CellRect(x, y); }
}
