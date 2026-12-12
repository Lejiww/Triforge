using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// A new tile of the overworld made of four small squares (the plan's phase 4): the area's own squares of graphics in
/// a grid, drawn with the colour row chosen; a click on one puts it in the square of the tile chosen (top left, top
/// right, bottom left, bottom right), with its colours, flipped across or down, in front of Link or not. The tile is
/// the game's: four words as kMap16ToMap8 holds them.
/// </summary>
public sealed class NewTileWindow : Window
{
    private const int kZoom = 3, kColumns = 16;
    private readonly byte[][] _squares;
    private readonly uint[][] _colors;
    private readonly ushort[] _words;
    private int _slot;
    private readonly Image _sheet = new() { Stretch = Stretch.None, Cursor = new Cursor(StandardCursorType.Hand) };
    private readonly Border[] _slots = new Border[4];
    private readonly Image[] _slotImages = new Image[4];
    private readonly Image _preview = new() { Width = 96, Height = 96, Stretch = Stretch.Fill };
    private readonly CheckBox _across = new() { Content = "Flipped across" }, _down = new() { Content = "Flipped down" }, _front = new() { Content = "In front of Link" };
    private readonly WrapPanel _rows = new() { ItemWidth = 72 };
    private bool _setting;

    /// <summary>The tile made (four words), or null.</summary>
    public ushort[] Result { get; private set; }

    public NewTileWindow(byte[][] squares, uint[][] colors, ushort[] start)
    {
        _squares = squares;
        _colors = colors;
        _words = start.ToArray();
        Title = "A new tile";
        Width = 760; SizeToContent = SizeToContent.Height; CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; ShowInTaskbar = false;
        RenderOptions.SetBitmapInterpolationMode(_sheet, BitmapInterpolationMode.None);
        RenderOptions.SetBitmapInterpolationMode(_preview, BitmapInterpolationMode.None);
        _sheet.PointerPressed += (_, e) =>
        {
            var p = e.GetPosition(_sheet);
            int ch = (int)(p.Y / (8 * kZoom)) * kColumns + (int)(p.X / (8 * kZoom));
            if (ch is < 0 or >= 0x200) return;
            _words[_slot] = (ushort)(_words[_slot] & ~0x3ff | ch);
            ShowSlots();
            _slot = (_slot + 1) & 3;   // (the next square: four clicks make a tile)
            ShowControls();
        };
        // the four squares of the tile
        var grid = new UniformGrid { Columns = 2, Rows = 2, Width = 2 * 58, Height = 2 * 58 };
        for (int q = 0; q < 4; q++)
        {
            int k = q;
            _slotImages[q] = new Image { Width = 48, Height = 48, Stretch = Stretch.Fill };
            RenderOptions.SetBitmapInterpolationMode(_slotImages[q], BitmapInterpolationMode.None);
            _slots[q] = new Border { Margin = new Thickness(2), BorderThickness = new Thickness(3), CornerRadius = new CornerRadius(4), Child = _slotImages[q], Cursor = new Cursor(StandardCursorType.Hand) };
            ToolTip.SetTip(_slots[q], new[] { "Top left", "Top right", "Bottom left", "Bottom right" }[q] + ": a click chooses it, then a square of the grid");
            _slots[q].PointerPressed += (_, _) => { _slot = k; ShowControls(); };
            grid.Children.Add(_slots[q]);
        }
        for (int r = 0; r < 8; r++)
        {
            int k = r;
            var swatches = new StackPanel { Orientation = Orientation.Horizontal };
            for (int i = 1; i < 16; i += 2) swatches.Children.Add(new Border { Width = 5, Height = 14, Background = new SolidColorBrush(Color.FromUInt32(Argb(_colors[r][i]))) });
            var b = new ToggleButton { Content = swatches, Padding = new Thickness(3), Margin = new Thickness(0, 0, 4, 4), Classes = { "flat" } };
            ToolTip.SetTip(b, $"Colours {r + 1}");
            b.Click += (_, _) => { if (_setting) return; _words[_slot] = (ushort)(_words[_slot] & ~0x1c00 | k << 10); ShowSlots(); ShowControls(); };
            _rows.Children.Add(b);
        }
        _across.IsCheckedChanged += (_, _) => Flag(0x4000, _across.IsChecked == true);
        _down.IsCheckedChanged += (_, _) => Flag(0x8000, _down.IsChecked == true);
        _front.IsCheckedChanged += (_, _) => Flag(0x2000, _front.IsChecked == true);
        var make = new Button { Content = "Make the tile", MinWidth = 120, IsDefault = true, HorizontalContentAlignment = HorizontalAlignment.Center };
        var cancel = new Button { Content = "Cancel", MinWidth = 96, IsCancel = true, HorizontalContentAlignment = HorizontalAlignment.Center };
        make.Click += (_, _) => { Result = _words.ToArray(); Close(); };
        cancel.Click += (_, _) => Close();
        var right = new StackPanel
        {
            Spacing = 10, Width = 300,
            Children =
            {
                new TextBlock { Text = "Its four squares", FontWeight = FontWeight.SemiBold },
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 16, Children = { grid, new StackPanel { Spacing = 4, Children = { _preview, new TextBlock { Text = "The tile", Opacity = 0.7, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center } } } } },
                new TextBlock { Text = "The square chosen", FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 6, 0, 0) },
                new TextBlock { Text = "Colours", Opacity = 0.7, FontSize = 12 },
                _rows,
                _across, _down, _front,
                new TextBlock { Text = "What Link meets on it is its graphics' type: shown and changed in the view \"Tile types\".", Opacity = 0.7, FontSize = 12, TextWrapping = TextWrapping.Wrap },
            },
        };
        var left = new StackPanel
        {
            Spacing = 6,
            Children =
            {
                new TextBlock { Text = "The area's squares (a click puts one in the tile)", FontWeight = FontWeight.SemiBold },
                new ScrollViewer { Height = 430, Width = kColumns * 8 * kZoom + 18, Content = _sheet, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled },
            },
        };
        Content = new StackPanel
        {
            Margin = new Thickness(20), Spacing = 14,
            Children =
            {
                new TextBlock { Text = "A new tile from four squares", FontSize = 17, FontWeight = FontWeight.SemiBold },
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 24, Children = { left, right } },
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Children = { cancel, make } },
            },
        };
        ShowControls();
        ShowSlots();
    }

    private static uint Argb(uint rgba) => 0xff000000 | (rgba & 0xff) << 16 | (rgba & 0xff00) | (rgba >> 16 & 0xff);

    private void Flag(int bit, bool on)
    {
        if (_setting) return;
        _words[_slot] = (ushort)(on ? _words[_slot] | bit : _words[_slot] & ~bit);
        ShowSlots();
    }

    // the controls show the square chosen; the sheet drawn with its colours
    private void ShowControls()
    {
        _setting = true;
        int w = _words[_slot];
        for (int q = 0; q < 4; q++) _slots[q].BorderBrush = q == _slot ? Ui.Gold : Brushes.Transparent;
        for (int r = 0; r < 8; r++) ((ToggleButton)_rows.Children[r]).IsChecked = (w >> 10 & 7) == r;
        _across.IsChecked = (w & 0x4000) != 0;
        _down.IsChecked = (w & 0x8000) != 0;
        _front.IsChecked = (w & 0x2000) != 0;
        _setting = false;
        _sheet.Source = Bitmaps.From(Sheet(w >> 10 & 7));
    }

    private void ShowSlots()
    {
        for (int q = 0; q < 4; q++) _slotImages[q].Source = Bitmaps.From(Square(_words[q]));
        var p = new Picture(16, 16);
        for (int q = 0; q < 4; q++)
        {
            var s = Square(_words[q]);
            for (int y = 0; y < 8; y++) Array.Copy(s.Bgra, y * 32, p.Bgra, (((q >> 1) * 8 + y) * 16 + (q & 1) * 8) * 4, 32);
        }
        _preview.Source = Bitmaps.From(p);
    }

    // a square as the game draws it (its colours, flips)
    private Picture Square(int w)
    {
        var p = new Picture(8, 8);
        var px = _squares[w & 0x1ff];
        var row = _colors[w >> 10 & 7];
        bool h = (w & 0x4000) != 0, v = (w & 0x8000) != 0;
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                Put(p, x, y, row[px[(v ? 7 - y : y) * 8 + (h ? 7 - x : x)]]);
        return p;
    }

    private Picture Sheet(int colors)
    {
        int rows = 0x200 / kColumns;
        var p = new Picture(kColumns * 8 * kZoom, rows * 8 * kZoom);
        var row = _colors[colors];
        for (int ch = 0; ch < 0x200; ch++)
        {
            int ox = ch % kColumns * 8, oy = ch / kColumns * 8;
            for (int y = 0; y < 8 * kZoom; y++)
                for (int x = 0; x < 8 * kZoom; x++)
                {
                    bool edge = x == 0 || y == 0;
                    uint c = edge ? 0xff191019 : row[_squares[ch][y / kZoom * 8 + x / kZoom]];
                    Put(p, ox * kZoom + x, oy * kZoom + y, c);
                }
        }
        return p;
    }

    private static void Put(Picture p, int x, int y, uint rgba)
    {
        int i = (y * p.Width + x) * 4;
        p.Bgra[i] = (byte)(rgba >> 16); p.Bgra[i + 1] = (byte)(rgba >> 8); p.Bgra[i + 2] = (byte)rgba; p.Bgra[i + 3] = 255;
    }

    // ---- the self test's hands
    internal void TestClickSquare(int slot, int ch) { _slot = slot; _words[slot] = (ushort)(_words[slot] & ~0x3ff | ch); ShowSlots(); }
    internal void TestMake() { Result = _words.ToArray(); Close(); }
}
