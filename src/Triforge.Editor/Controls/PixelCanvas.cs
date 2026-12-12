using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Triforge.Editor.Controls;

/// <summary>
/// The database's pixel editor's surface: a picture of colour numbers (a sheet, a tile) drawn in its colours, enlarged,
/// with a grid (every pixel when large enough, every 8 pixels brighter), colour 0 shown as a checker (transparent), a
/// frame round the part chosen. The mouse gives the pixel pressed (left or right button), dragged over, released.
/// </summary>
public sealed class PixelCanvas : Control
{
    private byte[] _px = Array.Empty<byte>();
    private int _w, _h, _zoom = 4;
    private uint[] _colors = Array.Empty<uint>();
    private uint[] _rgba;            // a picture in its own colours (a sprite's frame: several palettes), or null
    private WriteableBitmap _bmp;
    private bool _down;
    private PixelPoint _last = new(-1, -1);

    public event Action<PixelPoint, bool> PixelPressed;
    public event Action<PixelPoint> PixelDragged;
    public event Action PixelReleased;
    public event Action<PixelPoint?> PixelHovered;

    /// <summary>A frame drawn round these pixels (the part chosen), or null.</summary>
    public PixelRect? Frame { get => _frame; set { _frame = value; InvalidateVisual(); } }
    private PixelRect? _frame;

    public bool ShowGrid { get => _grid; set { _grid = value; InvalidateVisual(); } }
    private bool _grid = true;

    public int Zoom { get => _zoom; set { _zoom = Math.Max(1, value); InvalidateMeasure(); InvalidateVisual(); } }
    public int PictureWidth => _w;
    public int PictureHeight => _h;

    public PixelCanvas() { ClipToBounds = true; Cursor = new Cursor(StandardCursorType.Cross); }

    /// <summary>The picture: colour numbers (w x h, row by row) and the colours (RGBA 0xAABBGGRR; [0] transparent).</summary>
    public void Show(byte[] px, int w, int h, uint[] colors)
    {
        _px = px; _w = w; _h = h; _colors = colors; _rgba = null;
        Resize();
    }

    /// <summary>A picture in its own colours (RGBA 0xAABBGGRR, alpha 0: transparent, shown as a checker).</summary>
    public void ShowColours(uint[] rgba, int w, int h)
    {
        _rgba = rgba; _w = w; _h = h;
        Resize();
    }

    private void Resize()
    {
        if (_bmp == null || _bmp.PixelSize.Width != _w || _bmp.PixelSize.Height != _h)
        {
            _bmp?.Dispose();
            _bmp = new WriteableBitmap(new PixelSize(Math.Max(1, _w), Math.Max(1, _h)), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
            InvalidateMeasure();
        }
        Paint();
        InvalidateVisual();
    }

    private void Paint()
    {
        using var fb = _bmp.Lock();
        var row = new byte[fb.RowBytes];
        for (int y = 0; y < _h; y++)
        {
            for (int x = 0; x < _w; x++)
            {
                uint c;
                if (_rgba != null)
                    c = (_rgba[y * _w + x] >> 24) < 0x80 ? (((x + y) & 1) == 0 ? 0xFF3A2C36u : 0xFF2C2129u) : _rgba[y * _w + x];
                else
                {
                    int v = _px[y * _w + x];
                    if (v == 0 || v >= _colors.Length) c = ((x + y) & 1) == 0 ? 0xFF3A2C36u : 0xFF2C2129u;   // a checker (ABGR)
                    else c = _colors[v] | 0xFF000000u;
                }
                int o = x * 4;
                row[o] = (byte)(c >> 16); row[o + 1] = (byte)(c >> 8); row[o + 2] = (byte)c; row[o + 3] = 0xFF;   // BGRA
            }
            System.Runtime.InteropServices.Marshal.Copy(row, 0, fb.Address + y * fb.RowBytes, fb.RowBytes);
        }
    }

    protected override Size MeasureOverride(Size available) => new(_w * _zoom, _h * _zoom);

    public override void Render(DrawingContext ctx)
    {
        if (_bmp == null) return;
        var dest = new Rect(0, 0, _w * _zoom, _h * _zoom);
        using (ctx.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.None }))
            ctx.DrawImage(_bmp, new Rect(0, 0, _w, _h), dest);
        if (_grid && _zoom >= 6)
        {
            var thin = new Pen(new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), 1);
            for (int x = 1; x < _w; x++) if (x % 8 != 0) ctx.DrawLine(thin, new Point(x * _zoom + .5, 0), new Point(x * _zoom + .5, dest.Height));
            for (int y = 1; y < _h; y++) if (y % 8 != 0) ctx.DrawLine(thin, new Point(0, y * _zoom + .5), new Point(dest.Width, y * _zoom + .5));
        }
        if (_grid)
        {
            var tile = new Pen(new SolidColorBrush(Color.FromArgb(90, 242, 193, 125)), 1);
            for (int x = 8; x < _w; x += 8) ctx.DrawLine(tile, new Point(x * _zoom + .5, 0), new Point(x * _zoom + .5, dest.Height));
            for (int y = 8; y < _h; y += 8) ctx.DrawLine(tile, new Point(0, y * _zoom + .5), new Point(dest.Width, y * _zoom + .5));
        }
        if (_frame is { } f)
            ctx.DrawRectangle(null, new Pen(new SolidColorBrush(Color.Parse("#f2c17d")), 2), new Rect(f.X * _zoom, f.Y * _zoom, f.Width * _zoom, f.Height * _zoom));
    }

    private PixelPoint? At(Point p)
    {
        int x = (int)(p.X / _zoom), y = (int)(p.Y / _zoom);
        return x >= 0 && y >= 0 && x < _w && y < _h ? new PixelPoint(x, y) : null;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        var pt = e.GetCurrentPoint(this);
        if (At(pt.Position) is not { } c) return;
        _down = true; _last = c;
        e.Pointer.Capture(this);
        PixelPressed?.Invoke(c, pt.Properties.IsRightButtonPressed);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        var c = At(e.GetPosition(this));
        PixelHovered?.Invoke(c);
        if (!_down || c is not { } p || p == _last) return;
        _last = p;
        PixelDragged?.Invoke(p);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        if (!_down) return;
        _down = false;
        e.Pointer.Capture(null);
        PixelReleased?.Invoke();
    }

    protected override void OnPointerExited(PointerEventArgs e) => PixelHovered?.Invoke(null);

    // the self test's hand
    internal void TestPress(PixelPoint p, bool right = false) { _down = true; _last = p; PixelPressed?.Invoke(p, right); }
    internal void TestDrag(PixelPoint p) { _last = p; PixelDragged?.Invoke(p); }
    internal void TestRelease() { _down = false; PixelReleased?.Invoke(); }
}
