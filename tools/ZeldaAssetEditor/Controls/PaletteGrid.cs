using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace ZeldaAssetEditor.Controls;

public class PaletteGrid : FrameworkElement
{
    public static readonly DependencyProperty CellSizeProperty =
        DependencyProperty.Register("CellSize", typeof(int), typeof(PaletteGrid),
            new FrameworkPropertyMetadata(24, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty ColumnsProperty =
        DependencyProperty.Register("Columns", typeof(int), typeof(PaletteGrid),
            new FrameworkPropertyMetadata(16, FrameworkPropertyMetadataOptions.AffectsRender | FrameworkPropertyMetadataOptions.AffectsMeasure));

    public static readonly DependencyProperty SelectedIndexProperty =
        DependencyProperty.Register("SelectedIndex", typeof(int), typeof(PaletteGrid),
            new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

    public int CellSize { get => (int)GetValue(CellSizeProperty); set => SetValue(CellSizeProperty, value); }
    public int Columns { get => (int)GetValue(ColumnsProperty); set => SetValue(ColumnsProperty, value); }
    public int SelectedIndex { get => (int)GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }

    public event EventHandler<PaletteColorEventArgs> ColorSelected;
    public event EventHandler<PaletteColorEventArgs> ColorDoubleClicked;

    private Color[] _colors;

    public PaletteGrid()
    {
        _colors = new Color[16];
        for (int i = 0; i < 16; i++)
            _colors[i] = Color.FromRgb((byte)(i * 17), (byte)(i * 17), (byte)(i * 17));
    }

    public Color[] Colors => _colors;

    public void SetColors(Color[] colors)
    {
        _colors = colors ?? new Color[16];
        InvalidateMeasure();
        InvalidateVisual();
    }

    public void SetColor(int index, Color color)
    {
        if (index >= 0 && index < _colors.Length)
        {
            _colors[index] = color;
            InvalidateVisual();
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        int cols = Columns;
        int rows = (_colors.Length + cols - 1) / cols;
        return new Size(cols * CellSize, rows * CellSize);
    }

    protected override void OnRender(DrawingContext dc)
    {
        int cs = CellSize;
        int cols = Columns;
        var borderPen = new Pen(new SolidColorBrush(Color.FromRgb(70, 70, 100)), 1);
        borderPen.Freeze();
        var selectedPen = new Pen(Brushes.White, 2);
        selectedPen.Freeze();

        for (int i = 0; i < _colors.Length; i++)
        {
            int col = i % cols;
            int row = i / cols;
            var rect = new Rect(col * cs, row * cs, cs, cs);

            // Checkerboard for transparency indication on color 0
            if (i == 0)
            {
                int hs = cs / 4;
                for (int cy = 0; cy < cs; cy += hs)
                    for (int cx = 0; cx < cs; cx += hs)
                        dc.DrawRectangle(((cx / hs + cy / hs) & 1) == 0 ?
                            Brushes.Gray : Brushes.DarkGray, null,
                            new Rect(col * cs + cx, row * cs + cy, hs, hs));
            }

            var brush = new SolidColorBrush(_colors[i]);
            brush.Freeze();
            dc.DrawRectangle(brush, borderPen, rect);

            if (i == SelectedIndex)
            {
                dc.DrawRectangle(null, selectedPen,
                    new Rect(rect.X + 2, rect.Y + 2, rect.Width - 4, rect.Height - 4));
            }

            // Draw index number
            if (cs >= 20)
            {
                var text = new FormattedText(i.ToString("X"),
                    System.Globalization.CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Consolas"), 9, GetContrastBrush(_colors[i]),
                    VisualTreeHelper.GetDpi(this).PixelsPerDip);
                dc.DrawText(text, new Point(col * cs + 2, row * cs + 1));
            }
        }
    }

    private static Brush GetContrastBrush(Color c)
    {
        double luminance = 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;
        return luminance > 128 ? Brushes.Black : Brushes.White;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        int idx = HitTest(e.GetPosition(this));
        if (idx >= 0 && idx < _colors.Length)
        {
            SelectedIndex = idx;
            ColorSelected?.Invoke(this, new PaletteColorEventArgs(idx, _colors[idx]));
            InvalidateVisual();
        }
        e.Handled = true;
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            int idx = HitTest(e.GetPosition(this));
            if (idx >= 0 && idx < _colors.Length)
                ColorDoubleClicked?.Invoke(this, new PaletteColorEventArgs(idx, _colors[idx]));
        }
    }

    private int HitTest(Point pt)
    {
        int col = (int)(pt.X / CellSize);
        int row = (int)(pt.Y / CellSize);
        int idx = row * Columns + col;
        return idx;
    }
}

public class PaletteColorEventArgs : EventArgs
{
    public int Index { get; }
    public Color Color { get; }
    public PaletteColorEventArgs(int index, Color color) { Index = index; Color = color; }
}
