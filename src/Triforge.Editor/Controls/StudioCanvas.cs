using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Triforge.Editor.Controls;

/// <summary>
/// The Pixel Studio's drawing: a picture (0xAABBGGRR pixels, as the editor's pictures) as big as the place allows at a whole zoom, on a
/// checkerboard (transparent pixels), the picture before faint under it (onion skin) when given, a grid when asked.
/// The mouse by pixel: pressed (left or right), dragged, released, hovered.
/// </summary>
public sealed class StudioCanvas : Control
{
    private uint[] _px = Array.Empty<uint>(), _onion;
    private int _w = 1, _h = 1;
    private WriteableBitmap _bmp;
    private bool _pressed;
    private PixelPoint? _hover;

    public bool ShowGrid { get; set; } = true;
    public int Zoom { get; private set; } = 1;

    public event Action<PixelPoint, bool> PixelPressed;
    public event Action<PixelPoint> PixelDragged;
    public event Action PixelReleased;
    public event Action<PixelPoint?> PixelHovered;

    public StudioCanvas()
    {
        ClipToBounds = true;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
    }

    /// <summary>The picture shown (and the one before, faint, or null).</summary>
    public void Show(uint[] px, int w, int h, uint[] onion = null)
    {
        _px = px; _w = Math.Max(1, w); _h = Math.Max(1, h); _onion = onion != null && onion.Length == px.Length ? onion : null;
        var bgra = new byte[_w * _h * 4];
        for (int i = 0; i < _w * _h && i < px.Length; i++)
        {
            uint p = px[i];
            if (p >> 24 == 0 && _onion != null && _onion[i] >> 24 != 0) p = _onion[i] & 0x00FFFFFF | 0x50000000;
            bgra[i * 4] = (byte)(p >> 16); bgra[i * 4 + 1] = (byte)(p >> 8); bgra[i * 4 + 2] = (byte)p; bgra[i * 4 + 3] = (byte)(p >> 24);
        }
        _bmp = Bitmaps.From(bgra, _w, _h);
        InvalidateVisual();
    }

    private Rect Area()
    {
        Zoom = Math.Max(1, (int)Math.Min((Bounds.Width - 20) / _w, (Bounds.Height - 20) / _h));
        double w = _w * Zoom, h = _h * Zoom;
        return new Rect(Math.Floor((Bounds.Width - w) / 2), Math.Floor((Bounds.Height - h) / 2), w, h);
    }

    public override void Render(DrawingContext ctx)
    {
        if (_bmp == null) return;
        var r = Area();
        // the checkerboard: what is transparent
        var dark = new SolidColorBrush(Color.Parse("#241a21")); var light = new SolidColorBrush(Color.Parse("#2f2430"));
        double cs = Math.Max(4, Zoom / 2.0);
        ctx.DrawRectangle(dark, null, r);
        for (double y = r.Y, j = 0; y < r.Bottom; y += cs, j++)
            for (double x = r.X + (j % 2) * cs; x < r.Right; x += cs * 2)
                ctx.DrawRectangle(light, null, new Rect(x, y, Math.Min(cs, r.Right - x), Math.Min(cs, r.Bottom - y)));
        ctx.DrawImage(_bmp, new Rect(0, 0, _w, _h), r);
        if (ShowGrid && Zoom >= 6)
        {
            var pen = new Pen(new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), 1);
            for (int x = 0; x <= _w; x++) ctx.DrawLine(pen, new Point(r.X + x * Zoom + 0.5, r.Y), new Point(r.X + x * Zoom + 0.5, r.Bottom));
            for (int y = 0; y <= _h; y++) ctx.DrawLine(pen, new Point(r.X, r.Y + y * Zoom + 0.5), new Point(r.Right, r.Y + y * Zoom + 0.5));
        }
        ctx.DrawRectangle(null, new Pen(new SolidColorBrush(Color.Parse("#4a3442")), 1), r.Inflate(1));
        if (_hover is { } h && !_pressed)
            ctx.DrawRectangle(null, new Pen(new SolidColorBrush(Color.FromArgb(200, 255, 230, 120)), 1.5), new Rect(r.X + h.X * Zoom, r.Y + h.Y * Zoom, Zoom, Zoom));
    }

    private PixelPoint? At(Point p, bool clamp = false)
    {
        var r = Area();
        int x = (int)Math.Floor((p.X - r.X) / Zoom), y = (int)Math.Floor((p.Y - r.Y) / Zoom);
        if (clamp) { x = Math.Clamp(x, 0, _w - 1); y = Math.Clamp(y, 0, _h - 1); }
        return x >= 0 && y >= 0 && x < _w && y < _h ? new PixelPoint(x, y) : null;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (At(e.GetPosition(this)) is not { } c) return;
        _pressed = true;
        e.Pointer.Capture(this);
        PixelPressed?.Invoke(c, e.GetCurrentPoint(this).Properties.IsRightButtonPressed);
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var c = At(e.GetPosition(this), _pressed);
        if (c == _hover) return;
        _hover = c;
        PixelHovered?.Invoke(c);
        if (_pressed && c is { } d) PixelDragged?.Invoke(d);
        InvalidateVisual();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (!_pressed) return;
        _pressed = false;
        e.Pointer.Capture(null);
        PixelReleased?.Invoke();
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        _hover = null;
        PixelHovered?.Invoke(null);
        InvalidateVisual();
    }

    // ---- the test's hand
    public void TestPress(PixelPoint c, bool right = false) { _pressed = true; PixelPressed?.Invoke(c, right); }
    public void TestDrag(PixelPoint c) => PixelDragged?.Invoke(c);
    public void TestRelease() { _pressed = false; PixelReleased?.Invoke(); }
}
