using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ZeldaAssetEditor.Controls;

public class PixelCanvas : FrameworkElement
{
    public static readonly DependencyProperty PixelWidthProperty =
        DependencyProperty.Register("PixelWidth", typeof(int), typeof(PixelCanvas),
            new FrameworkPropertyMetadata(128, FrameworkPropertyMetadataOptions.AffectsRender, OnPixelDataChanged));

    public static readonly DependencyProperty PixelHeightProperty =
        DependencyProperty.Register("PixelHeight", typeof(int), typeof(PixelCanvas),
            new FrameworkPropertyMetadata(128, FrameworkPropertyMetadataOptions.AffectsRender, OnPixelDataChanged));

    public static readonly DependencyProperty ZoomProperty =
        DependencyProperty.Register("Zoom", typeof(int), typeof(PixelCanvas),
            new FrameworkPropertyMetadata(4, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty ShowGridProperty =
        DependencyProperty.Register("ShowGrid", typeof(bool), typeof(PixelCanvas),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShowTileGridProperty =
        DependencyProperty.Register("ShowTileGrid", typeof(bool), typeof(PixelCanvas),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SelectedColorIndexProperty =
        DependencyProperty.Register("SelectedColorIndex", typeof(int), typeof(PixelCanvas),
            new PropertyMetadata(1));

    public int PixelWidth { get => (int)GetValue(PixelWidthProperty); set => SetValue(PixelWidthProperty, value); }
    public int PixelHeight { get => (int)GetValue(PixelHeightProperty); set => SetValue(PixelHeightProperty, value); }
    public int Zoom { get => (int)GetValue(ZoomProperty); set => SetValue(ZoomProperty, value); }
    public bool ShowGrid { get => (bool)GetValue(ShowGridProperty); set => SetValue(ShowGridProperty, value); }
    public bool ShowTileGrid { get => (bool)GetValue(ShowTileGridProperty); set => SetValue(ShowTileGridProperty, value); }
    public int SelectedColorIndex { get => (int)GetValue(SelectedColorIndexProperty); set => SetValue(SelectedColorIndexProperty, value); }

    public event EventHandler<PixelChangedEventArgs> PixelChanged;
    public event EventHandler<PixelEventArgs> PixelHovered;
    public event EventHandler<PixelEventArgs> PixelClicked;

    private byte[] _pixels;
    private Color[] _palette;
    private WriteableBitmap _bitmap;
    private bool _isDrawing;

    public PixelCanvas()
    {
        ClipToBounds = true;
        _palette = CreateDefaultPalette();
        InitPixels();
    }

    public byte[] Pixels => _pixels;

    public void SetPixels(byte[] pixels, int width, int height)
    {
        PixelWidth = width;
        PixelHeight = height;
        _pixels = new byte[width * height];
        if (pixels != null)
            Array.Copy(pixels, _pixels, Math.Min(pixels.Length, _pixels.Length));
        RebuildBitmap();
        InvalidateVisual();
    }

    public void SetPalette(Color[] palette)
    {
        _palette = palette ?? CreateDefaultPalette();
        RebuildBitmap();
        InvalidateVisual();
    }

    public void SetPixelAt(int x, int y, byte colorIndex)
    {
        if (x < 0 || x >= PixelWidth || y < 0 || y >= PixelHeight) return;
        _pixels[y * PixelWidth + x] = colorIndex;
        UpdateBitmapPixel(x, y);
        InvalidateVisual();
        PixelChanged?.Invoke(this, new PixelChangedEventArgs(x, y, colorIndex));
    }

    public byte GetPixelAt(int x, int y)
    {
        if (x < 0 || x >= PixelWidth || y < 0 || y >= PixelHeight) return 0;
        return _pixels[y * PixelWidth + x];
    }

    public void RefreshAll()
    {
        RebuildBitmap();
        InvalidateVisual();
    }

    private void InitPixels()
    {
        _pixels = new byte[PixelWidth * PixelHeight];
        RebuildBitmap();
    }

    private void RebuildBitmap()
    {
        if (PixelWidth <= 0 || PixelHeight <= 0) return;
        _bitmap = new WriteableBitmap(PixelWidth, PixelHeight, 96, 96, PixelFormats.Bgra32, null);
        var buf = new byte[PixelWidth * PixelHeight * 4];
        for (int i = 0; i < PixelWidth * PixelHeight; i++)
        {
            var c = GetColor(_pixels[i]);
            buf[i * 4 + 0] = c.B;
            buf[i * 4 + 1] = c.G;
            buf[i * 4 + 2] = c.R;
            buf[i * 4 + 3] = _pixels[i] == 0 ? (byte)0 : (byte)255;
        }
        _bitmap.WritePixels(new Int32Rect(0, 0, PixelWidth, PixelHeight), buf, PixelWidth * 4, 0);
    }

    private void UpdateBitmapPixel(int x, int y)
    {
        if (_bitmap == null) return;
        var c = GetColor(_pixels[y * PixelWidth + x]);
        byte[] px = { c.B, c.G, c.R, _pixels[y * PixelWidth + x] == 0 ? (byte)0 : (byte)255 };
        _bitmap.WritePixels(new Int32Rect(x, y, 1, 1), px, 4, 0);
    }

    private Color GetColor(byte idx)
    {
        if (idx >= _palette.Length) return Colors.Magenta;
        return _palette[idx];
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        return new Size(PixelWidth * Zoom, PixelHeight * Zoom);
    }

    protected override void OnRender(DrawingContext dc)
    {
        int z = Zoom;
        int w = PixelWidth * z;
        int h = PixelHeight * z;

        // Checkerboard background for transparency
        var checkLight = new SolidColorBrush(Color.FromRgb(60, 60, 80));
        var checkDark = new SolidColorBrush(Color.FromRgb(40, 40, 60));
        checkLight.Freeze(); checkDark.Freeze();
        int cs = Math.Max(z, 8);
        for (int cy = 0; cy < h; cy += cs)
            for (int cx = 0; cx < w; cx += cs)
                dc.DrawRectangle(((cx / cs + cy / cs) & 1) == 0 ? checkLight : checkDark,
                    null, new Rect(cx, cy, cs, cs));

        // Draw pixels
        if (_bitmap != null)
        {
            RenderOptions.SetBitmapScalingMode(_bitmap, BitmapScalingMode.NearestNeighbor);
            dc.DrawImage(_bitmap, new Rect(0, 0, w, h));
        }

        // Pixel grid
        if (ShowGrid && z >= 4)
        {
            var gridPen = new Pen(new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)), 1);
            gridPen.Freeze();
            for (int x = 0; x <= PixelWidth; x++)
                dc.DrawLine(gridPen, new Point(x * z, 0), new Point(x * z, h));
            for (int y = 0; y <= PixelHeight; y++)
                dc.DrawLine(gridPen, new Point(0, y * z), new Point(w, y * z));
        }

        // 8x8 tile grid
        if (ShowTileGrid)
        {
            var tilePen = new Pen(new SolidColorBrush(Color.FromArgb(80, 100, 180, 255)), 1);
            tilePen.Freeze();
            for (int x = 0; x <= PixelWidth; x += 8)
                dc.DrawLine(tilePen, new Point(x * z, 0), new Point(x * z, h));
            for (int y = 0; y <= PixelHeight; y += 8)
                dc.DrawLine(tilePen, new Point(0, y * z), new Point(w, y * z));
        }
    }

    private Point ScreenToPixel(Point screen)
    {
        int z = Zoom;
        return new Point(Math.Floor(screen.X / z), Math.Floor(screen.Y / z));
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        _isDrawing = true;
        CaptureMouse();
        var p = ScreenToPixel(e.GetPosition(this));
        int px = (int)p.X, py = (int)p.Y;
        SetPixelAt(px, py, (byte)SelectedColorIndex);
        PixelClicked?.Invoke(this, new PixelEventArgs(px, py, GetPixelAt(px, py)));
        e.Handled = true;
    }

    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e)
    {
        var p = ScreenToPixel(e.GetPosition(this));
        int px = (int)p.X, py = (int)p.Y;
        if (px >= 0 && px < PixelWidth && py >= 0 && py < PixelHeight)
        {
            SelectedColorIndex = GetPixelAt(px, py);
            PixelClicked?.Invoke(this, new PixelEventArgs(px, py, GetPixelAt(px, py)));
        }
        e.Handled = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var p = ScreenToPixel(e.GetPosition(this));
        int px = (int)p.X, py = (int)p.Y;
        PixelHovered?.Invoke(this, new PixelEventArgs(px, py,
            (px >= 0 && px < PixelWidth && py >= 0 && py < PixelHeight) ? GetPixelAt(px, py) : (byte)0));
        if (_isDrawing && e.LeftButton == MouseButtonState.Pressed)
            SetPixelAt(px, py, (byte)SelectedColorIndex);
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        _isDrawing = false;
        ReleaseMouseCapture();
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            int newZoom = Zoom + (e.Delta > 0 ? 1 : -1);
            Zoom = Math.Clamp(newZoom, 1, 32);
            InvalidateMeasure();
            InvalidateVisual();
            e.Handled = true;
        }
    }

    private static Color[] CreateDefaultPalette()
    {
        var pal = new Color[16];
        for (int i = 0; i < 16; i++)
        {
            byte v = (byte)(i * 17);
            pal[i] = Color.FromRgb(v, v, v);
        }
        return pal;
    }

    private static void OnPixelDataChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((PixelCanvas)d).InitPixels();
    }
}

public class PixelChangedEventArgs : EventArgs
{
    public int X { get; }
    public int Y { get; }
    public byte ColorIndex { get; }
    public PixelChangedEventArgs(int x, int y, byte colorIndex) { X = x; Y = y; ColorIndex = colorIndex; }
}

public class PixelEventArgs : EventArgs
{
    public int X { get; }
    public int Y { get; }
    public byte ColorIndex { get; }
    public PixelEventArgs(int x, int y, byte colorIndex) { X = x; Y = y; ColorIndex = colorIndex; }
}
