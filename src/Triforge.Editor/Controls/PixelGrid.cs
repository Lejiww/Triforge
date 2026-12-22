using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Triforge.Editor.Controls;

/// <summary>
/// A picture made of 16 x 16 cells, drawn sharp at any zoom (the map, the tile palette): a grid over it when asked,
/// a frame under the mouse the size of the brush (or the brush itself, see-through: the ghost), a chosen block of cells
/// framed brighter (the palette's brush, a rectangle being drawn), a dashed band (the arrow's choice), things lifted
/// and carried by the mouse. The mouse: pressed (left or right), moved while pressed, released, by cell. Its size is
/// the picture's zoomed, so a ScrollViewer around it scrolls.
/// As the map (<see cref="MapMode"/>), one rule for every tool: the left button acts; the right one asks for the menu
/// of what is under it (pressed while the left one is held: the stroke ends there, kept); the middle one, or the left
/// one with Space held, moves the view; the wheel zooms at the mouse; a double click opens what is under it.
/// </summary>
public class PixelGrid : Control
{
    private WriteableBitmap _bitmap;
    private double _zoom = 2;
    private bool _grid;
    private PixelPoint? _hover;
    private PixelRect? _chosen;
    private PixelSize _hoverSize = new(1, 1);
    private bool _pressed, _panning, _swallow;
    private Point _panFrom;
    private double _panMoved;          // how far the view moved since the button went down
    private PixelPoint? _middleCell;   // the middle button down there (not moved: a click, it takes what is under)

    public const int Cell = 16;
    private int _cell = Cell;

    /// <summary>The size of a cell, in pixels of the picture (16; a room's objects: 8).</summary>
    public int CellSize
    {
        get => _cell;
        set { _cell = value; _hover = null; InvalidateVisual(); }
    }

    /// <summary>A frame over the picture (pixels of the picture): an object of a room, chosen ones brighter.</summary>
    public readonly record struct Box(int X, int Y, int W, int H, Color Color, bool Chosen = false);
    private IReadOnlyList<Box> _boxes = Array.Empty<Box>();

    /// <summary>The frames drawn over the picture (none: an empty list).</summary>
    public IReadOnlyList<Box> Boxes
    {
        get => _boxes;
        set { _boxes = value ?? Array.Empty<Box>(); InvalidateVisual(); }
    }

    /// <summary>A room's parts (picture pixels), their colours: a faint tint and a dashed edge under everything drawn over the map.</summary>
    public readonly record struct Guide(int X, int Y, int W, int H, Color Color);
    private IReadOnlyList<Guide> _guides;
    public IReadOnlyList<Guide> Guides { get => _guides; set { _guides = value; InvalidateVisual(); } }

    /// <summary>Where the frame under the mouse starts from the cell under it (an object drawn left of or above its place).</summary>
    public PixelPoint HoverOffset { get; set; }

    /// <summary>The cell under the mouse changed (null: the mouse left).</summary>
    public event Action<PixelPoint?> HoverChanged;
    /// <summary>A button pressed on a cell (right: true).</summary>
    public event Action<PixelPoint, bool> CellPressed;
    /// <summary>The map: the view moved by the middle button (or Space and the left one), by this much (screen pixels).</summary>
    public event Action<Vector> Panned;
    /// <summary>The map: the right button on a cell (its menu), where on the control.</summary>
    public event Action<PixelPoint, Point> ContextAt;
    /// <summary>The map: the wheel turned at a point of the control (up: positive).</summary>
    public event Action<Point, double> Wheeled;
    /// <summary>The map: the right button pressed while the left one painted (the stroke ended, kept).</summary>
    public event Action StrokeKept;

    /// <summary>The map's way with the mouse (pan, menu, wheel; see the class).</summary>
    public bool MapMode { get; set; }
    /// <summary>Space held: the left button moves the view.</summary>
    public bool PanKey { get; set; }

    /// <summary>The right button pressed is a press of its own (RPG Maker's: it takes what is under it), not a menu.</summary>
    public bool RightPicks { get; set; }
    /// <summary>The keys held at the mouse's last press or move (Alt: the pipette, Shift: a straight line...).</summary>
    public KeyModifiers Modifiers { get; private set; }
    /// <summary>The cell under the mouse (null: outside the picture).</summary>
    public PixelPoint? Hover => _hover;

    /// <summary>The brush shown see-through under the mouse: its picture and its place from the cell's top left (picture pixels).</summary>
    public IImage Ghost { get; set; }
    public Rect GhostRect { get; set; }
    /// <summary>The arrow's choice being drawn or made (cells): dashed.</summary>
    public PixelRect? Band { get => _band; set { _band = value; InvalidateVisual(); } }
    private PixelRect? _band;
    /// <summary>Things carried by the mouse: drawn moved by this (picture pixels); the marks lifted, a picture lifted.</summary>
    public Vector LiftOffset { get => _lift; set { _lift = value; InvalidateVisual(); } }
    private Vector _lift;
    public IImage Floating { get; set; }
    public Rect FloatingRect { get; set; }

    /// <summary>The mouse moved to another cell, a button held.</summary>
    public event Action<PixelPoint> CellDragged;
    /// <summary>The button released (on the last cell the mouse was over).</summary>
    public event Action<PixelPoint> CellReleased;
    /// <summary>A cell double-clicked.</summary>
    public event Action<PixelPoint> CellDoubleClicked;
    /// <summary>The middle button clicked without moving the view (the pipette: what is under taken as the brush).</summary>
    public event Action<PixelPoint> MiddleClicked;

    /// <summary>A mark on a cell (an event of the map): its colour, its letter, framed brighter when chosen; a small badge at its corner (a room's floor: ▲ ▼).</summary>
    public readonly record struct Marker(int X, int Y, Color Color, string Letter, int Px = -1, int Py = -1, IImage Picture = null, Geometry Glyph = null, bool GlyphStroked = false, bool Chosen = false, bool Lifted = false, string Badge = null, Color BadgeColor = default);

    /// <summary>Handles to drag (map pixels): small squares over everything.</summary>
    public IReadOnlyList<Point> Handles { get => _handles; set { _handles = value; InvalidateVisual(); } }
    private IReadOnlyList<Point> _handles;

    /// <summary>A picture drawn over the map's (the same size: a room's collisions), see-through.</summary>
    public IImage Overlay { get => _overlay; set { _overlay = value; InvalidateVisual(); } }
    private IImage _overlay;

    /// <summary>The map's upper layer (RPG Maker's: drawn over the lower one, see-through), the same size as its picture.</summary>
    public IImage Upper { get => _upper; set { _upper = value; InvalidateVisual(); } }
    private IImage _upper;

    /// <summary>How dark the lower layer is drawn under the upper one (0 to 1: the upper layer being drawn).</summary>
    public double Dim { get => _dim; set { _dim = value; InvalidateVisual(); } }
    private double _dim;

    /// <summary>How opaque the events' marks are drawn (faint on the layers of tiles, where they cannot be chosen).</summary>
    public double MarkerOpacity { get => _markerOpacity; set { _markerOpacity = value; InvalidateVisual(); } }
    private double _markerOpacity = 1;

    /// <summary>The upper layer's cells that hold a tile (a thin frame on each while it is drawn: a tile like the ground stays seen).</summary>
    public IReadOnlyList<PixelPoint> UpperCells { get => _upperCells; set { _upperCells = value; InvalidateVisual(); } }
    private IReadOnlyList<PixelPoint> _upperCells;

    /// <summary>The upper layer's cells that stop Link (a small red mark at their corner, while it is being drawn).</summary>
    public IReadOnlyList<PixelPoint> SolidMarks { get => _solidMarks; set { _solidMarks = value; InvalidateVisual(); } }
    private IReadOnlyList<PixelPoint> _solidMarks;

    /// <summary>The animated tiles at another frame (the same size as the map's picture, see-through elsewhere): drawn on it.</summary>
    public IImage Anim { get => _anim; set { _anim = value; InvalidateVisual(); } }
    private IImage _anim;
    private IReadOnlyList<Marker> _markers = Array.Empty<Marker>();
    private PixelPoint? _markedCell;

    /// <summary>The marks drawn over the picture (none: an empty list).</summary>
    public IReadOnlyList<Marker> Markers
    {
        get => _markers;
        set { _markers = value ?? Array.Empty<Marker>(); InvalidateVisual(); }
    }

    /// <summary>The cell whose marks are chosen (framed white), or null.</summary>
    public PixelPoint? MarkedCell
    {
        get => _markedCell;
        set { _markedCell = value; InvalidateVisual(); }
    }

    public PixelGrid()
    {
        ClipToBounds = true;
        Focusable = true;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
        DoubleTapped += (_, e) => { if (!_panning && CellAt(e.GetPosition(this)) is { } c) CellDoubleClicked?.Invoke(c); };
    }

    public WriteableBitmap Bitmap
    {
        get => _bitmap;
        set { _bitmap = value; InvalidateMeasure(); InvalidateVisual(); }
    }

    /// <summary>Pixels of the screen per pixel of the game (1-8).</summary>
    public int Zoom
    {
        get => Math.Max(1, (int)Math.Round(_zoom));
        set => Scale = Math.Clamp(value, 1, 8);
    }

    /// <summary>Pixels of the screen per pixel of the game, any (0.25-8: the map; under 1 a whole large area is seen).</summary>
    public double Scale
    {
        get => _zoom;
        set { _zoom = Math.Clamp(value, 0.25, 8); InvalidateMeasure(); InvalidateVisual(); }
    }

    public bool ShowGrid
    {
        get => _grid;
        set { _grid = value; InvalidateVisual(); }
    }

    /// <summary>The chosen cells (framed), or null.</summary>
    public PixelRect? Chosen
    {
        get => _chosen;
        set { _chosen = value; InvalidateVisual(); }
    }

    /// <summary>The size of the frame under the mouse (the brush's), in cells.</summary>
    public PixelSize HoverSize
    {
        get => _hoverSize;
        set { _hoverSize = value; InvalidateVisual(); }
    }

    public int Columns => _bitmap == null ? 0 : _bitmap.PixelSize.Width / _cell;
    public int Rows => _bitmap == null ? 0 : _bitmap.PixelSize.Height / _cell;

    protected override Size MeasureOverride(Size availableSize) =>
        _bitmap == null ? new Size(0, 0) : new Size(_bitmap.PixelSize.Width * _zoom, _bitmap.PixelSize.Height * _zoom);

    public override void Render(DrawingContext ctx)
    {
        if (_bitmap == null) return;
        var size = new Size(_bitmap.PixelSize.Width * _zoom, _bitmap.PixelSize.Height * _zoom);
        ctx.DrawImage(_bitmap, new Rect(0, 0, _bitmap.PixelSize.Width, _bitmap.PixelSize.Height), new Rect(size));
        if (_anim != null) ctx.DrawImage(_anim, new Rect(_anim.Size), new Rect(size));
        if (_dim > 0) ctx.FillRectangle(new SolidColorBrush(Color.FromRgb(18, 10, 16), _dim), new Rect(size));
        if (_upper != null) ctx.DrawImage(_upper, new Rect(_upper.Size), new Rect(size));
        if (_upperCells != null && _dim > 0)
        {
            var frame = new Pen(new SolidColorBrush(Color.Parse("#f2c17d"), 0.75), 1);
            double q = 16 * _zoom;
            foreach (var p in _upperCells) ctx.DrawRectangle(null, frame, new Rect(p.X * q + 0.5, p.Y * q + 0.5, q - 1, q - 1));
        }
        if (_solidMarks != null && _dim > 0)
        {
            var red = new SolidColorBrush(Color.Parse("#e7766f"));
            var edge = new Pen(new SolidColorBrush(Color.FromArgb(200, 20, 10, 16)), 1);
            double q = 16 * _zoom, m = Math.Max(4, q * 0.28);
            foreach (var p in _solidMarks) ctx.DrawRectangle(red, edge, new Rect(p.X * q + q - m - 1, p.Y * q + 1, m, m), 1, 1);
        }
        if (_overlay != null) ctx.DrawImage(_overlay, new Rect(_overlay.Size), new Rect(size));
        double c = _cell * _zoom;
        if (_grid)
        {
            var pen = new Pen(new SolidColorBrush(Color.FromArgb(70, 0, 0, 0)), 1);
            if (c >= 6)
            for (int x = 1; x < Columns; x++) ctx.DrawLine(pen, new Point(x * c + 0.5, 0), new Point(x * c + 0.5, size.Height));
            if (c >= 6)
            for (int y = 1; y < Rows; y++) ctx.DrawLine(pen, new Point(0, y * c + 0.5), new Point(size.Width, y * c + 0.5));
        }
        // a picture carried by the mouse (tiles lifted): where it was emptied, where it goes drawn
        if (Floating != null)
        {
            var fr = FloatingRect;
            var at = new Rect((fr.X + _lift.X) * _zoom, (fr.Y + _lift.Y) * _zoom, fr.Width * _zoom, fr.Height * _zoom);
            using (ctx.PushOpacity(0.9)) ctx.DrawImage(Floating, new Rect(Floating.Size), at);
        }
        if (_markers.Count > 0)
        {
            using var markersFaint = _markerOpacity < 1 ? ctx.PushOpacity(_markerOpacity) : (DrawingContext.PushedState?)null;   // (this block only)
            // each cell's marks side by side in it (several events on one cell: smaller)
            var typeface = new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold);
            double ec = 16 * _zoom;   // (the events' cells: 16 pixels, a room's pieces' 8)
            foreach (var group in _markers.GroupBy(m => (m.X, m.Y)))
            {
                var list = group.ToList();
                int n = Math.Min(list.Count, 4);
                double w = Math.Max(ec, 22) / (n > 1 ? 2 : 1);
                for (int i = 0; i < n; i++)
                {
                    var m = list[i];
                    // at the middle of what it marks (pixels), several on one cell side by side around it
                    double cx = (m.Px >= 0 ? m.Px : m.X * 16 + 8) * _zoom, cy = (m.Py >= 0 ? m.Py : m.Y * 16 + 8) * _zoom;
                    // carried by the mouse: faint where it was, whole where it goes
                    using DrawingContext.PushedState? faint = m.Lifted && (_lift.X != 0 || _lift.Y != 0) ? ctx.PushOpacity(0.3) : null;
                    double ox = n > 1 ? (i % 2 - 0.5) * w : 0, oy = n > 2 ? (i / 2 - 0.5) * w : 0;
                    var r = new Rect(cx - w / 2 + ox, cy - w / 2 + oy, w, w).Deflate(Math.Max(1, w * 0.08));
                    bool on = m.Chosen || _markedCell is { } mc && mc.X == m.X && mc.Y == m.Y;
                    if (m.Picture != null)
                    {
                        // a picture (an event's sprite, RPG Maker's way): standing on the cell's middle, a small mark at its corner
                        var sz = m.Picture.Size;
                        var pr = new Rect(cx - sz.Width * _zoom / 2, cy + 8 * _zoom - sz.Height * _zoom, sz.Width * _zoom, sz.Height * _zoom);
                        if (on) ctx.DrawRectangle(new SolidColorBrush(Colors.White, 0.25), new Pen(Brushes.White, 2), pr.Inflate(2), 4, 4);
                        ctx.DrawImage(m.Picture, new Rect(sz), pr);
                        var badge = new Rect(pr.Right - 7 * _zoom, pr.Top - 3 * _zoom, 10 * _zoom, 10 * _zoom);
                        ctx.DrawEllipse(new SolidColorBrush(m.Color), new Pen(new SolidColorBrush(Color.FromArgb(220, 20, 10, 16)), 1), badge.Center, badge.Width / 2, badge.Height / 2);
                        DrawBadge(ctx, m, new Point(pr.Left, pr.Top), typeface);
                        continue;
                    }
                    if (on) ctx.DrawRectangle(null, new Pen(Brushes.White, 2, new DashStyle(new double[] { 2, 2 }, 0)), r.Inflate(4), r.Width * 0.36, r.Width * 0.36);
                    ctx.DrawRectangle(new SolidColorBrush(m.Color), new Pen(new SolidColorBrush(Color.FromArgb(150, 0, 0, 0)), 1.5), r, r.Width * 0.3, r.Width * 0.3);
                    DrawBadge(ctx, m, new Point(r.Right - r.Width * 0.2, r.Top - r.Height * 0.35), typeface);
                    if (m.Glyph != null)
                    {
                        // the family's icon (24 x 24) in the mark, dark
                        double g = r.Width * 0.64, sc = g / 24;
                        var ink = new SolidColorBrush(Color.Parse("#2a1820"));
                        using (ctx.PushTransform(Matrix.CreateScale(sc, sc) * Matrix.CreateTranslation(r.X + (r.Width - g) / 2, r.Y + (r.Height - g) / 2)))
                            ctx.DrawGeometry(m.GlyphStroked ? null : ink, m.GlyphStroked ? new Pen(ink, 2.6 , lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round) : null, m.Glyph);
                        continue;
                    }
                    var text = new FormattedText(m.Letter, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, r.Height * 0.62, new SolidColorBrush(Color.Parse("#1d1219")));
                    ctx.DrawText(text, new Point(r.X + (r.Width - text.Width) / 2, r.Y + (r.Height - text.Height) / 2));
                }
            }
        }
        if (_lift.X != 0 || _lift.Y != 0)
            foreach (var m in _markers.Where(m => m.Lifted))
            {
                double w = Math.Max(16 * _zoom, 22);
                double cx = ((m.Px >= 0 ? m.Px : m.X * 16 + 8) + _lift.X) * _zoom, cy = ((m.Py >= 0 ? m.Py : m.Y * 16 + 8) + _lift.Y) * _zoom;
                var r = new Rect(cx - w / 2, cy - w / 2, w, w).Deflate(Math.Max(1, w * 0.08));
                ctx.DrawRectangle(new SolidColorBrush(Colors.Black, 0.3), null, r.Translate(new Vector(3, 4)), r.Width * 0.3, r.Width * 0.3);
                if (m.Picture != null)
                {
                    var sz = m.Picture.Size;
                    ctx.DrawImage(m.Picture, new Rect(sz), new Rect(cx - sz.Width * _zoom / 2, cy + 8 * _zoom - sz.Height * _zoom, sz.Width * _zoom, sz.Height * _zoom));
                }
                else
                {
                    ctx.DrawRectangle(new SolidColorBrush(m.Color), new Pen(Brushes.White, 2), r, r.Width * 0.3, r.Width * 0.3);
                    if (m.Glyph != null)
                    {
                        double g = r.Width * 0.64, sc = g / 24;
                        var ink = new SolidColorBrush(Color.Parse("#2a1820"));
                        using (ctx.PushTransform(Matrix.CreateScale(sc, sc) * Matrix.CreateTranslation(r.X + (r.Width - g) / 2, r.Y + (r.Height - g) / 2)))
                            ctx.DrawGeometry(m.GlyphStroked ? null : ink, m.GlyphStroked ? new Pen(ink, 2.6, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round) : null, m.Glyph);
                    }
                }
            }
        if (_guides != null)
            foreach (var g in _guides)
            {
                var r = new Rect(g.X * _zoom, g.Y * _zoom, g.W * _zoom, g.H * _zoom).Deflate(3);
                ctx.DrawRectangle(new SolidColorBrush(g.Color, 0.10), new Pen(new SolidColorBrush(Colors.Black, 0.5), 3), r);
                ctx.DrawRectangle(null, new Pen(new SolidColorBrush(g.Color, 0.9), 1.5, new DashStyle(new double[] { 6, 4 }, 0)), r);
            }
        foreach (var b in _boxes.OrderBy(b => b.Chosen))
        {
            var r = new Rect(b.X * _zoom, b.Y * _zoom, b.W * _zoom, b.H * _zoom).Deflate(0.5);
            if (b.Chosen)
            {
                ctx.DrawRectangle(new SolidColorBrush(b.Color, 0.18), new Pen(Brushes.Black, 3), r);
                ctx.DrawRectangle(null, new Pen(new SolidColorBrush(b.Color), 2), r);
            }
            else
            {
                // the thing under the mouse: dashed, dark under light, readable on any floor
                ctx.DrawRectangle(null, new Pen(new SolidColorBrush(Colors.Black, 0.7), 2.5), r);
                ctx.DrawRectangle(null, new Pen(new SolidColorBrush(b.Color), 1.5, new DashStyle(new double[] { 3, 2 }, 0)), r);
            }
        }
        if (_handles != null)
            foreach (var hp in _handles)
            {
                var r = new Rect(hp.X * _zoom - 5, hp.Y * _zoom - 5, 10, 10);
                ctx.DrawRectangle(new SolidColorBrush(Color.Parse("#f2c17d")), new Pen(Brushes.Black, 1.5), r, 2, 2);
            }
        if (_chosen is { } k)
        {
            var r = new Rect(k.X * c, k.Y * c, k.Width * c, k.Height * c).Deflate(1);
            ctx.DrawRectangle(null, new Pen(Brushes.Black, 3), r);
            ctx.DrawRectangle(null, new Pen(Brushes.White, 1.5), r);
        }
        if (_band is { } bd)
        {
            var r = new Rect(bd.X * c, bd.Y * c, bd.Width * c, bd.Height * c).Deflate(0.5);
            ctx.DrawRectangle(new SolidColorBrush(Color.FromArgb(38, 242, 194, 123)), new Pen(Brushes.Black, 1.5), r);
            ctx.DrawRectangle(null, new Pen(Brushes.White, 1.5, new DashStyle(new double[] { 3, 3 }, 0)), r);
        }
        if (_hover is { } h && !_pressed && !_panning)
        {
            if (Ghost != null)
            {
                // the brush itself, see-through, where it will go
                var g = GhostRect;
                var at = new Rect(h.X * c + g.X * _zoom, h.Y * c + g.Y * _zoom, g.Width * _zoom, g.Height * _zoom);
                using (ctx.PushOpacity(0.6)) ctx.DrawImage(Ghost, new Rect(Ghost.Size), at);
                ctx.DrawRectangle(null, new Pen(new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)), 1), at.Deflate(0.5));
                return;
            }
            var r = new Rect((h.X + HoverOffset.X) * c, (h.Y + HoverOffset.Y) * c, _hoverSize.Width * c, _hoverSize.Height * c).Deflate(0.5);
            ctx.DrawRectangle(new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), new Pen(new SolidColorBrush(Color.FromArgb(220, 255, 230, 80)), 1), r);
        }
    }

    // a mark's badge (a room's floor: ▲ upper, ▼ lower), a small rounded label at its top right
    private void DrawBadge(DrawingContext ctx, Marker m, Point at, Typeface typeface)
    {
        if (m.Badge == null) return;
        double h = Math.Max(11, 7 * _zoom);
        var text = new FormattedText(m.Badge, System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, typeface, h * 0.72, new SolidColorBrush(Color.Parse("#1d1219")));
        var r = new Rect(at.X, at.Y, Math.Max(h, text.Width + h * 0.5), h);
        ctx.DrawRectangle(new SolidColorBrush(m.BadgeColor), new Pen(new SolidColorBrush(Color.FromArgb(200, 0, 0, 0)), 1), r, h * 0.3, h * 0.3);
        ctx.DrawText(text, new Point(r.X + (r.Width - text.Width) / 2, r.Y + (r.Height - text.Height) / 2));
    }

    /// <summary>The cell at a point of the control (clamped inside the picture when <paramref name="clamp"/>).</summary>
    private PixelPoint? CellAt(Point p, bool clamp = false)
    {
        if (_bitmap == null) return null;
        int x = (int)Math.Floor(p.X / (_cell * _zoom)), y = (int)Math.Floor(p.Y / (_cell * _zoom));
        if (clamp) { x = Math.Clamp(x, 0, Columns - 1); y = Math.Clamp(y, 0, Rows - 1); }
        return x >= 0 && y >= 0 && x < Columns && y < Rows ? new PixelPoint(x, y) : null;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        Modifiers = e.KeyModifiers.AsCtrl();
        var p = e.GetPosition(this);
        if (_panning)
        {
            // the view follows the hand (screen pixels: the control itself moves under the mouse)
            var screen = e.GetPosition(TopLevel.GetTopLevel(this));
            var d = _panFrom - screen;
            _panMoved += Math.Abs(d.X) + Math.Abs(d.Y);
            Panned?.Invoke(d);
            _panFrom = screen;
            return;
        }
        Moved(CellAt(p, _pressed));
    }

    private void Moved(PixelPoint? c)
    {
        if (c == _hover) { InvalidateVisual(); return; }
        _hover = c;
        HoverChanged?.Invoke(c);
        if (_pressed && c is { } d) CellDragged?.Invoke(d);
        InvalidateVisual();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        if (_pressed || _panning) return;
        _hover = null;
        HoverChanged?.Invoke(null);
        InvalidateVisual();
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        if (!MapMode) { base.OnPointerWheelChanged(e); return; }
        Wheeled?.Invoke(e.GetPosition(this), e.Delta.Y);
        e.Handled = true;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var props = e.GetCurrentPoint(this).Properties;
        Modifiers = e.KeyModifiers.AsCtrl();
        Focus();
        var button = props.PointerUpdateKind switch
        {
            PointerUpdateKind.MiddleButtonPressed => MouseButton.Middle,
            PointerUpdateKind.RightButtonPressed => MouseButton.Right,
            PointerUpdateKind.LeftButtonPressed => MouseButton.Left,
            _ => MouseButton.None,
        };
        if (Press(button, e.GetPosition(this), e.GetPosition(TopLevel.GetTopLevel(this)))) { e.Pointer.Capture(this); e.Handled = true; }
    }

    // a button pressed (the real mouse and the test's): true when the control keeps the mouse till it is released
    private bool Press(MouseButton button, Point p, Point screen)
    {
        if (MapMode)
        {
            if (button == MouseButton.Middle || button == MouseButton.Left && PanKey && !_pressed)
            {
                _panning = true;
                _panFrom = screen;
                _panMoved = 0;
                _middleCell = button == MouseButton.Middle ? CellAt(p) : null;
                InvalidateVisual();
                return true;
            }
            if (button == MouseButton.Right && _pressed)
            {
                // the right button while the left one paints: the stroke ends where it is, kept; nothing else till released
                _pressed = false;
                _swallow = true;
                CellReleased?.Invoke(_hover ?? new PixelPoint(0, 0));
                StrokeKept?.Invoke();
                InvalidateVisual();
                return true;
            }
            if (_pressed || _swallow || _panning) return true;
            if (button == MouseButton.Right && !RightPicks)
            {
                if (CellAt(p) is { } rc) { _hover = rc; ContextAt?.Invoke(rc, p); }
                return false;
            }
            if (button != MouseButton.Left && !(button == MouseButton.Right && RightPicks)) return false;
        }
        else if (button is not (MouseButton.Left or MouseButton.Right)) return false;
        if (CellAt(p) is not { } c) return false;
        _pressed = true;
        _hover = c;
        CellPressed?.Invoke(c, button == MouseButton.Right);
        InvalidateVisual();
        return true;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        Modifiers = e.KeyModifiers.AsCtrl();
        var props = e.GetCurrentPoint(this).Properties;
        bool anyDown = props.IsLeftButtonPressed || props.IsRightButtonPressed || props.IsMiddleButtonPressed;
        Release(CellAt(e.GetPosition(this), true), anyDown);
        if (!anyDown) e.Pointer.Capture(null);
    }

    private void Release(PixelPoint? c, bool anyDown)
    {
        if (_panning)
        {
            if (!anyDown)
            {
                _panning = false;
                // the middle button clicked, the view not moved (a few pixels of a hand's shake): take what is under
                if (_middleCell is { } mc && _panMoved < 6) MiddleClicked?.Invoke(mc);
                _middleCell = null;
            }
            InvalidateVisual();
            return;
        }
        if (_swallow) { if (!anyDown) _swallow = false; return; }
        if (!_pressed) return;
        _pressed = false;
        CellReleased?.Invoke(c ?? _hover ?? new PixelPoint(0, 0));
        InvalidateVisual();
    }

    /// <summary>The control's point of a cell's middle (the test's hand, a menu's place).</summary>
    public Point PointOf(PixelPoint c) => new((c.X + 0.5) * _cell * _zoom, (c.Y + 0.5) * _cell * _zoom);

    // ---- the test's hand: the same as the mouse
    public void TestPress(PixelPoint c, bool right) { Modifiers = KeyModifiers.None; _pressed = true; _hover = c; CellPressed?.Invoke(c, right); }
    public void TestDrag(PixelPoint c) { _hover = c; CellDragged?.Invoke(c); }
    public void TestRelease(PixelPoint c) { _pressed = false; CellReleased?.Invoke(c); }

    // the test's whole mouse: a button (pressed and released apart), the keys held, a move, the wheel, a double click
    public void TestButton(MouseButton b, PixelPoint c, KeyModifiers keys = KeyModifiers.None)
    {
        Modifiers = keys;
        var p = PointOf(c);
        Press(b, p, p);
    }
    public void TestUp(PixelPoint c, bool anyDown = false) => Release(c, anyDown);
    public void TestMove(PixelPoint c, KeyModifiers keys = KeyModifiers.None)
    {
        Modifiers = keys;
        if (_panning) { _panMoved += 32; Panned?.Invoke(new Vector(16, 16)); return; }
        Moved(c);
    }
    public void TestWheel(PixelPoint c, double delta) => Wheeled?.Invoke(PointOf(c), delta);
    public void TestDoubleClick(PixelPoint c) => CellDoubleClicked?.Invoke(c);
    public bool Panning => _panning;
}
