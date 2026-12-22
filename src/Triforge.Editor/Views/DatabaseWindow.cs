using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The game's database (RPG Maker's, Edit > Database..., F9): its tabs over the game data open. The Graphics tab: every
/// sheet of the sprites and of the scenery, shown in the colours of a game palette, changed whole or a tile (8 x 8,
/// 16 x 16) at a time with a very simple pixel editor (pencil, fill, pick; undo, redo), or replaced by a picture (PNG:
/// a whole sheet, or the part chosen), saved as a picture; which sprite graphics sets load it. A change is given to the
/// game at once (the maps drawn show it); OK keeps the changes (written on Save), Cancel puts every sheet back.
/// </summary>
public sealed partial class DatabaseWindow : Window
{
    private enum Tool { Pencil, Fill, Pick }

    private readonly GameSheets _sheets;
    private readonly Dictionary<SheetPicture, (byte[] Raw, bool Changed)> _before = new();
    private readonly ListBox _list = new() { FontSize = 13.5, Background = new SolidColorBrush(Color.Parse("#150d12")) };
    private readonly List<SheetPicture> _rows = new();
    private readonly PixelCanvas _overview = new() { Zoom = 3 };
    private readonly PixelCanvas _edit = new();
    private readonly TextBlock _sheetTitle = new() { Classes = { "title" }, FontSize = 15 };
    private readonly TextBlock _status = new() { Classes = { "muted" }, FontSize = 12.5, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _usedBy = new() { TextWrapping = TextWrapping.Wrap, FontSize = 13 };
    private readonly StackPanel _swatches = new() { Orientation = Orientation.Horizontal, Spacing = 5 };
    private readonly ComboBox _palette = new() { FontSize = 13, HorizontalAlignment = HorizontalAlignment.Stretch, MaxDropDownHeight = 420 };
    private readonly NumericUpDown _first = new() { Minimum = 0, Maximum = 255, Value = 0, FormatString = "0", Width = 120, FontSize = 13 };
    private readonly ComboBox _mode = new() { FontSize = 13, ItemsSource = new[] { "The whole sheet", "A tile (8 x 8)", "A block (16 x 16)" }, SelectedIndex = 0, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly Dictionary<Tool, Button> _toolButtons = new();
    private SheetPicture _sheet;
    private byte[] _work;            // the sheet's colour numbers being changed
    private PixelRect _part;         // the part edited (the whole sheet, or a tile or a block of it)
    private int _colour = 1;
    private Tool _tool = Tool.Pencil;
    private bool _stroke, _filling;

    private readonly Dictionary<string, Control> _pages = new();
    private string _tab = "Graphics";

    public bool Ok { get; private set; }

    /// <summary>An old tab's page shown (the self test's names): Graphics, Palettes, Sprites, Animations, Link, Graphics sets.</summary>
    public void ShowTab(string name)
    {
        if (name is "Graphics" or "Palettes" or "Graphics sets" or "Animations") SetAdvanced(true);
        ShowCategory(name switch
        {
            "Graphics" => "Sheets",
            "Palettes" => "Colours",
            "Animations" => "Own looks",
            "Link" => "Link's sheet",
            "Sprites" => _spr != null ? kCategories.FirstOrDefault(c => c.Kinds?.Contains(_spr.Kind) == true)?.Name ?? "Enemies" : "Enemies",
            _ => name,
        });
    }

    /// <summary>The self test's hands: a picture file given in place of the file pickers.</summary>
    internal string TestImportPath, TestExportPath;

    public DatabaseWindow(GameSheets sheets, GameSprites sprites, LinkModel link, SpriteSetsModel sets, string dataName)
    {
        _sheets = sheets;
        _sprites = sprites;
        Title = "Database";
        Width = 1480;
        Height = 900;
        MinWidth = 900;
        MinHeight = 600;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;

        // the sheets' list
        _list.Items.Add(Group($"Sprite sheets ({_sheets.Sprites.Count})"));
        _rows.Add(null);
        foreach (var s in _sheets.Sprites) { _list.Items.Add(Row(s)); _rows.Add(s); }
        _list.Items.Add(Group($"Scenery sheets ({_sheets.Scenery.Count})"));
        _rows.Add(null);
        foreach (var s in _sheets.Scenery) { _list.Items.Add(Row(s)); _rows.Add(s); }
        _list.SelectionChanged += (_, _) =>
        {
            if (_list.SelectedIndex < 0 || _rows[_list.SelectedIndex] is not { } s) return;
            Open(s);
        };
        var left = Island("Sheets", new Border { CornerRadius = new CornerRadius(0), ClipToBounds = true, Child = _list }, fill: true);
        left.Width = 250;

        // the colours shown
        _palette.Items.Add("Greys");
        foreach (var p in _sheets.Palettes) _palette.Items.Add($"{PaletteWords(p.Name)} ({p.Colors.Length} colours)");
        _palette.SelectionChanged += (_, _) => { if (!_filling) Draw(); };
        _first.ValueChanged += (_, _) => { if (!_filling) Draw(); };
        _mode.SelectionChanged += (_, _) => { if (!_filling) { _part = PartAt(_part.X, _part.Y); Draw(); } };

        // the tools
        var tools = new WrapPanel();
        foreach (var (t, name, tip) in new[] { (Tool.Pencil, "Pencil", "Draw with the colour chosen (right button: take a colour)"), (Tool.Fill, "Fill", "The pixels of the same colour that touch, in the colour chosen"), (Tool.Pick, "Pick", "Take the colour of a pixel") })
        {
            var b = new Button { Content = name, FontSize = 13, Margin = new Thickness(0, 0, 6, 6) };
            ToolTip.SetTip(b, tip);
            b.Click += (_, _) => SetTool(t);
            _toolButtons[t] = b;
            tools.Children.Add(b);
        }
        tools.Children.Add(Act("Undo", () => _ = Undo(), "Ctrl+Z: the last change of the database, whatever page made it"));
        tools.Children.Add(Act("Redo", () => _ = Redo(), "Ctrl+Y"));
        var grid = new CheckBox { Content = "Grid", IsChecked = true, Margin = new Thickness(6, 0, 0, 6) };
        grid.IsCheckedChanged += (_, _) => _edit.ShowGrid = _overview.ShowGrid = grid.IsChecked == true;
        tools.Children.Add(grid);
        var files = new WrapPanel();
        files.Children.Add(Act("As in the original game", () => _ = SheetToOriginal(), "The sheet's pixels as the game data this one was made from has them (Undo takes it back)"));
        files.Children.Add(Act("Import picture...", () => _ = Import(), "A PNG: the whole sheet (its size), or the part chosen (its size); each pixel to the nearest of the colours shown, a transparent one to colour 0"));
        files.Children.Add(Act("Save as picture...", () => _ = Export(), "The sheet as a PNG, in the colours shown (colour 0 transparent)"));

        _overview.PixelPressed += (p, _) => { _part = PartAt(p.X, p.Y); Draw(); };
        _edit.PixelPressed += (p, right) => Press(p, right);
        _edit.PixelDragged += p => { if (_stroke && _tool == Tool.Pencil) Plot(p); };
        _edit.PixelReleased += () => _ = EndStroke();
        _edit.PixelHovered += p => _status.Text = p is { } c ? $"x {_part.X + c.X}   y {_part.Y + c.Y}   tile {((_part.Y + c.Y) / 8) * 16 + (_part.X + c.X) / 8}" : "";

        var settings = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto,Auto"), RowDefinitions = new RowDefinitions("Auto,Auto"), ColumnSpacing = 8, RowSpacing = 8 };
        void Cell(Control c, int col, int row) { Grid.SetColumn(c, col); Grid.SetRow(c, row); settings.Children.Add(c); }
        Cell(new TextBlock { Text = "Colours", VerticalAlignment = VerticalAlignment.Center }, 0, 0);
        Cell(_palette, 1, 0);
        Cell(new TextBlock { Text = "from colour", VerticalAlignment = VerticalAlignment.Center }, 2, 0);
        Cell(_first, 3, 0);
        Cell(new TextBlock { Text = "Edit", VerticalAlignment = VerticalAlignment.Center }, 0, 1);
        Cell(_mode, 1, 1);

        var middle = new StackPanel { Spacing = 10 };
        middle.Children.Add(_sheetTitle);
        middle.Children.Add(settings);
        middle.Children.Add(new ScrollViewer { HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled, Content = _overview });
        middle.Children.Add(new TextBlock { Text = "A click on the sheet chooses the part to edit.", Classes = { "muted" }, FontSize = 12 });
        middle.Children.Add(StudioButton("Paint it in the Pixel Studio", () => { if (_sheet != null) OpenStudio(new SheetDoc(this)); }));
        middle.Children.Add(_status);
        middle.Children.Add(files);
        var center = Island(null, new ScrollViewer { Content = middle }, fill: true);

        var right = Island("Used by", new StackPanel
        {
            Spacing = 10,
            Children =
            {
                _usedBy,
                new TextBlock { Classes = { "muted" }, FontSize = 12.5, TextWrapping = TextWrapping.Wrap,
                    Text = "A sheet is 128 pixels wide: 64 tiles of 8 x 8 in 8 colours (colour 0 transparent), or 128 tiles in 4 colours for the HUD's and menus' sheets. That is the Super Nintendo's rule for the game's own sheets: a picture brought in is turned into those colours. The colours themselves are the palettes'." },
            },
        });
        right.Width = 290;

        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 12, Margin = new Thickness(22, 0, 22, 0) };
        Grid.SetColumn(center, 1);
        Grid.SetColumn(right, 2);
        body.Children.Add(left);
        body.Children.Add(center);
        body.Children.Add(right);

        _pages["Graphics"] = body;
        _pages["Palettes"] = PalettesPage();
        SpriteNumbers();
        _pages["Animations"] = AnimationsPage();
        _pages["Link"] = LinkPage(link);
        _pages["Graphics sets"] = SetsPage(sets);
        Content = Shell(dataName);
        TitleChrome.Dialog(this);

        KeyDown += (_, e) =>
        {
            // (the Pixel Studio over the window has its own keys; a text box keeps its own Ctrl+Z, Enter and Escape)
            if (e.Handled || _studio != null) return;
            bool inText = FocusManager?.GetFocusedElement() is TextBox;
            var ctrl = Avalonia.Input.KeyModifiers.Control;
            if (!inText && e.KeyModifiers.AsCtrl() == ctrl && e.Key == Avalonia.Input.Key.Z) { _ = Undo(); e.Handled = true; }
            else if (!inText && (e.KeyModifiers.AsCtrl() == ctrl && e.Key == Avalonia.Input.Key.Y || e.KeyModifiers.AsCtrl() == (ctrl | Avalonia.Input.KeyModifiers.Shift) && e.Key == Avalonia.Input.Key.Z)) { _ = Redo(); e.Handled = true; }
            else if (!inText && e.KeyModifiers.AsCtrl() == Avalonia.Input.KeyModifiers.None && e.Key == Avalonia.Input.Key.Escape) { Close(); e.Handled = true; }
        };
        Closing += (_, _) => { if (!Ok && PutBackDone == null) PutBackDone = PutBack(); };
        Closed += (_, _) => Stopped();
        SetTool(Tool.Pencil);
        ShowCategory("Enemies");
        _list.SelectedIndex = _rows.FindIndex(s => s is { Kind: SheetKind.Sprite, Index: 0x5E }) is int i and >= 0 ? i : 1;
    }

    // ---------------------------------------------------------------- the sheet open

    /// <summary>A sheet opened: its colours (the palette kept), the part at its top left.</summary>
    public void Open(SheetPicture s)
    {
        _sheet = s;
        _work = s.Indexes.ToArray();
        _part = new PixelRect(0, 0, 0, 0);
        _part = PartAt(0, 0);
        _filling = true;
        if (_palette.SelectedIndex < 0) _palette.SelectedIndex = DefaultPalette(s.Kind);
        _filling = false;
        _sheetTitle.Text = s.Name + (s.Bits == 2 ? "  ·  4 colours (HUD, menus)" : "");
        var sets = s.Kind == SheetKind.Sprite ? _sheets.SetsUsing(s.Index).ToList() : new List<int>();
        _usedBy.Text = s.Kind == SheetKind.Background
            ? "The rooms and areas whose graphics take this sheet (their tile graphics in Properties)."
            : sets.Count == 0 ? "No sprite graphics set loads it (it is loaded by the game's code: Link, items, the HUD, effects...)."
            : "Sprite graphics sets: " + string.Join(", ", sets.Select(x => x < 64 ? $"0x{x:X2} (overworld)" : $"0x{x:X2} (rooms)")) + ".";
        Draw();
    }

    private int DefaultPalette(SheetKind kind)
    {
        string want = kind == SheetKind.Sprite ? "kPalette_SpriteAux1" : "kPalette_OverworldBgMain";
        int i = _sheets.Palettes.FindIndex(p => p.Name == want);
        return i < 0 ? 0 : i + 1;
    }

    /// <summary>The colours shown: colour 0 transparent, then the palette's from the colour chosen (greys without one).</summary>
    public uint[] Colours()
    {
        int n = _sheet == null || _sheet.Bits == 3 ? 8 : 4;
        var c = new uint[n];
        int pi = _palette.SelectedIndex - 1;
        if (pi < 0 || pi >= _sheets.Palettes.Count)
        {
            for (int i = 1; i < n; i++) { uint v = (uint)(255 * i / (n - 1)); c[i] = 0xFF000000u | (v << 16) | (v << 8) | v; }
            return c;
        }
        var pal = _sheets.Palettes[pi].Colors;
        int first = (int)(_first.Value ?? 0);
        for (int i = 1; i < n; i++) c[i] = pal.Length == 0 ? 0xFF808080u : pal[Math.Min(pal.Length - 1, first + i - 1)] | 0xFF000000u;
        return c;
    }

    private PixelRect PartAt(int x, int y)
    {
        if (_sheet == null) return default;
        int size = _mode.SelectedIndex switch { 1 => 8, 2 => 16, _ => 0 };
        if (size == 0) return new PixelRect(0, 0, _sheet.Width, _sheet.Height);
        x = Math.Min(x / size * size, _sheet.Width - size);
        y = Math.Min(y / size * size, _sheet.Height - size);
        return new PixelRect(x, y, size, size);
    }

    private void Draw()
    {
        if (_sheet == null) return;
        var colours = Colours();
        _overview.Show(_work, _sheet.Width, _sheet.Height, colours);
        bool whole = _part.Width == _sheet.Width;
        _overview.Frame = whole ? null : _part;
        _overview.Zoom = 3;
        var px = new byte[_part.Width * _part.Height];
        for (int y = 0; y < _part.Height; y++)
            for (int x = 0; x < _part.Width; x++)
                px[y * _part.Width + x] = _work[(_part.Y + y) * _sheet.Width + _part.X + x];
        _edit.Zoom = whole ? 6 : _part.Width == 8 ? 40 : 22;
        _edit.Show(px, _part.Width, _part.Height, colours);
        if (_colour >= colours.Length) _colour = 1;
        _swatches.Children.Clear();
        for (int i = 0; i < colours.Length; i++)
        {
            int k = i;
            var b = new Border
            {
                Width = 30, Height = 30, CornerRadius = new CornerRadius(0), BorderThickness = new Thickness(k == _colour ? 3 : 1),
                BorderBrush = new SolidColorBrush(k == _colour ? Color.Parse("#f7ece2") : Color.Parse("#4a3442")),
                Background = k == 0 ? new SolidColorBrush(Color.Parse("#150d12")) : new SolidColorBrush(Color.FromUInt32(0xFF000000u | ((colours[k] & 0xFF) << 16) | (colours[k] & 0xFF00) | ((colours[k] >> 16) & 0xFF))),
                Child = k == 0 ? new TextBlock { Text = "0", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, FontSize = 11, Foreground = Brushes.Gray } : null,
            };
            ToolTip.SetTip(b, k == 0 ? "Colour 0: transparent" : $"Colour {k}");
            b.PointerPressed += (_, _) => { _colour = k; Draw(); };
            _swatches.Children.Add(b);
        }
    }

    // ---------------------------------------------------------------- drawing

    private void SetTool(Tool t)
    {
        _tool = t;
        foreach (var (k, b) in _toolButtons) b.Classes.Set("gold", k == t);
    }

    private void Press(PixelPoint p, bool right)
    {
        if (_sheet == null) return;
        int x = _part.X + p.X, y = _part.Y + p.Y;
        if (right || _tool == Tool.Pick) { _colour = _work[y * _sheet.Width + x]; Draw(); return; }
        Remember();
        if (_tool == Tool.Fill) { Fill(x, y); _ = EndStroke(); return; }
        _stroke = true;
        Plot(p);
    }

    private void Plot(PixelPoint p)
    {
        int x = _part.X + p.X, y = _part.Y + p.Y;
        if (x < 0 || y < 0 || x >= _sheet.Width || y >= _sheet.Height) return;
        _work[y * _sheet.Width + x] = (byte)_colour;
        Draw();
    }

    private void Fill(int x, int y)
    {
        int w = _sheet.Width, from = _work[y * w + x];
        if (from == _colour) return;
        var todo = new Stack<(int, int)>();
        todo.Push((x, y));
        while (todo.Count > 0)
        {
            var (cx, cy) = todo.Pop();
            if (cx < _part.X || cy < _part.Y || cx >= _part.Right || cy >= _part.Bottom || _work[cy * w + cx] != from) continue;
            _work[cy * w + cx] = (byte)_colour;
            todo.Push((cx + 1, cy)); todo.Push((cx - 1, cy)); todo.Push((cx, cy + 1)); todo.Push((cx, cy - 1));
        }
        Draw();
    }

    /// <summary>The game data the open one was made from (its "original game"), set by the editor.</summary>
    internal string OriginalData;

    /// <summary>The sheet open as in the original game: its bytes read from that game data, given to the game.</summary>
    internal async Task SheetToOriginal()
    {
        if (_sheet == null || OriginalData == null) return;
        var sheet = _sheet;
        byte[] raw;
        try { raw = Engine.OriginalData.SheetRaw(new GameDataFile(OriginalData), sheet.Kind, sheet.Index); }
        catch (Exception e) { _status.Text = "The original game data could not be read: " + e.Message; return; }
        if (raw == null || raw.Length != sheet.Raw.Length) { _status.Text = "The original game data has no such sheet."; return; }
        Remember();
        await _sheets.Restore(sheet, raw, !raw.AsSpan().SequenceEqual(sheet.SavedRaw));
        _work = sheet.Indexes.ToArray();
        if (_list.Items[_rows.IndexOf(sheet)] is ListBoxItem li) li.Content = (sheet.Changed ? "● " : "") + sheet.Name;
        Draw();
        Checkpoint();
    }

    // the sheet as it is before its first change (for Cancel)
    private void Remember()
    {
        if (!_before.ContainsKey(_sheet)) _before[_sheet] = (_sheet.Raw.ToArray(), _sheet.Changed);
    }

    /// <summary>The change given to the game (its bytes made again by the game).</summary>
    private async Task EndStroke()
    {
        _stroke = false;
        if (_sheet == null || _work.AsSpan().SequenceEqual(_sheet.Indexes)) return;
        var sheet = _sheet;
        await _sheets.Set(sheet, _work.ToArray());
        if (_list.Items[_rows.IndexOf(sheet)] is ListBoxItem li) li.Content = "● " + sheet.Name;
        if (!_stroke) Checkpoint();
    }

    // ---------------------------------------------------------------- pictures

    /// <summary>A PNG brought in: the whole sheet when it is the sheet's size, else the part chosen when it is its size.</summary>
    public async Task<string> Import()
    {
        if (_sheet == null) return "No sheet open.";
        string path = TestImportPath;
        if (path == null)
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "A picture for " + _sheet.Name, AllowMultiple = false, FileTypeFilter = new[] { new FilePickerFileType("PNG picture") { Patterns = new[] { "*.png" } } } });
            if (files.Count == 0) return null;
            path = files[0].TryGetLocalPath();
        }
        if (path == null) return null;
        int w, h; uint[] px;
        try { (px, w, h) = ReadPng(path); }
        catch (Exception e) { return _status.Text = "Not read: " + e.Message; }
        PixelRect into;
        if (w == _sheet.Width && h == _sheet.Height) into = new PixelRect(0, 0, w, h);
        else if (w == _part.Width && h == _part.Height) into = _part;
        else return _status.Text = $"The picture is {w} x {h}: it must be the sheet's size ({_sheet.Width} x {_sheet.Height}) or the part's ({_part.Width} x {_part.Height}).";
        var colours = Colours();
        if (!_stroke) _work = _sheet.Indexes.ToArray();   // (the sheet as it is now, whatever page painted it last)
        Remember();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int at = (into.Y + y) * _sheet.Width + into.X + x;
                byte n = Nearest(px[y * w + x], colours);
                if (n != _work[at] && (n == 0 || _work[at] == 0 || colours[n] != colours[_work[at]])) _work[at] = n;   // (the same colour keeps its number)
            }
        Draw();
        await EndStroke();
        return _status.Text = $"Brought in: {Path.GetFileName(path)} ({w} x {h}).";
    }

    /// <summary>The sheet saved as a PNG in the colours shown (colour 0 transparent).</summary>
    public async Task<string> Export()
    {
        if (_sheet == null) return null;
        string path = TestExportPath;
        if (path == null)
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = "Save " + _sheet.Name, SuggestedFileName = _sheet.Name.Replace(' ', '_') + ".png", DefaultExtension = "png", FileTypeChoices = new[] { new FilePickerFileType("PNG picture") { Patterns = new[] { "*.png" } } } });
            path = file?.TryGetLocalPath();
        }
        if (path == null) return null;
        var colours = Colours();
        var bmp = new WriteableBitmap(new PixelSize(_sheet.Width, _sheet.Height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Unpremul);
        using (var fb = bmp.Lock())
        {
            var row = new byte[fb.RowBytes];
            for (int y = 0; y < _sheet.Height; y++)
            {
                Array.Clear(row);
                for (int x = 0; x < _sheet.Width; x++)
                {
                    int v = _work[y * _sheet.Width + x];
                    if (v == 0) continue;
                    uint c = colours[v];
                    row[x * 4] = (byte)(c >> 16); row[x * 4 + 1] = (byte)(c >> 8); row[x * 4 + 2] = (byte)c; row[x * 4 + 3] = 0xFF;
                }
                System.Runtime.InteropServices.Marshal.Copy(row, 0, fb.Address + y * fb.RowBytes, fb.RowBytes);
            }
        }
        bmp.Save(path);
        return _status.Text = "Saved as " + Path.GetFileName(path) + ".";
    }

    /// <summary>A PNG's pixels as RGBA (0xAABBGGRR).</summary>
    internal static (uint[] Px, int W, int H) ReadPng(string path)
    {
        using var s = File.OpenRead(path);
        using var b = new Bitmap(s);
        int w = b.PixelSize.Width, h = b.PixelSize.Height;
        var buf = new byte[w * h * 4];
        var handle = System.Runtime.InteropServices.GCHandle.Alloc(buf, System.Runtime.InteropServices.GCHandleType.Pinned);
        try { b.CopyPixels(new PixelRect(0, 0, w, h), handle.AddrOfPinnedObject(), buf.Length, w * 4); }
        finally { handle.Free(); }
        bool rgba = b.Format == PixelFormat.Rgba8888;
        var px = new uint[w * h];
        for (int i = 0; i < px.Length; i++)
        {
            int r = buf[i * 4 + (rgba ? 0 : 2)], g = buf[i * 4 + 1], bl = buf[i * 4 + (rgba ? 2 : 0)], a = buf[i * 4 + 3];
            px[i] = (uint)(r | (g << 8) | (bl << 16) | (a << 24));   // to 0xAABBGGRR
        }
        return (px, w, h);
    }

    /// <summary>The colour number nearest to a pixel (RGBA); transparent (alpha under half): 0.</summary>
    internal static byte Nearest(uint c, uint[] colours)
    {
        if ((c >> 24) < 0x80) return 0;
        int r = (int)(c & 0xFF), g = (int)((c >> 8) & 0xFF), b = (int)((c >> 16) & 0xFF);
        int best = 1, dist = int.MaxValue;
        for (int i = 1; i < colours.Length; i++)
        {
            int dr = r - (int)(colours[i] & 0xFF), dg = g - (int)((colours[i] >> 8) & 0xFF), db = b - (int)((colours[i] >> 16) & 0xFF);
            int d = dr * dr * 3 + dg * dg * 4 + db * db * 2;
            if (d < dist) { dist = d; best = i; }
        }
        return (byte)best;
    }

    // ---------------------------------------------------------------- OK / Cancel

    public void Accept() { _textsEditor?.Flush(); Ok = true; Close(); }

    /// <summary>Cancel's putting back (awaited by the editor before it goes on).</summary>
    internal Task PutBackDone { get; private set; }

    // Cancel: every sheet changed here back as it was when the window opened, each part on its own (one that fails does
    // not keep the others from going back; the editor's journal then puts back whatever is still changed)
    private async Task PutBack()
    {
        async Task Part(Func<Task> put) { try { await put(); } catch (Exception e) { Triforge.Modding.ModLog.Write("editor", Triforge.Modding.ModLogLevel.Warning, "database: not put back: " + e.Message); } }
        foreach (var (s, b) in _before) await Part(() => _sheets.Restore(s, b.Raw, b.Changed));
        await Part(PutPalettesBack);
        foreach (var put in new Action[] { PutNumbersBack, PutThingsBack, PutWorldBack, PutSoundBack, PutScreensBack, PutTextsBack, PutLooksBack, PutLinkBack, PutStoryBack })
            await Part(() => { put(); return Task.CompletedTask; });
        await Part(PutSetsBack);
    }

    // the window closed: its timers stopped, its pictures no longer made
    private void Stopped()
    {
        _previewTimer.Stop();
        _lkTimer?.Stop();
        _anTimer.Stop();
        _sprPictureQueue.Clear();
        _pictureWaiting.Clear();
        _studio = null;
    }

    /// <summary>The self test's access.</summary>
    internal PixelCanvas EditCanvas => _edit;
    internal void TestMode(int i) => _mode.SelectedIndex = i;
    internal void TestTool(int t) => SetTool((Tool)t);
    internal void TestColour(int c) { _colour = c; Draw(); }
    internal SheetPicture Sheet => _sheet;
    internal GameSheets Sheets => _sheets;
    internal void TestPart(int x, int y) { _part = PartAt(x, y); Draw(); }

    // ---------------------------------------------------------------- looks

    private static ListBoxItem Group(string t) => new() { Content = t.ToUpperInvariant(), IsEnabled = false, FontSize = 11.5, Foreground = new SolidColorBrush(Color.Parse("#f2c17d")), Padding = new Thickness(10, 10, 8, 3) };
    private static ListBoxItem Row(SheetPicture s) => new() { Content = (s.Changed ? "● " : "") + s.Name, Padding = new Thickness(10, 4) };

    private static Button Act(string text, Action a, string tip)
    {
        var b = new Button { Content = text, FontSize = 13, Margin = new Thickness(0, 0, 6, 6) };
        ToolTip.SetTip(b, tip);
        b.Click += (_, _) => a();
        return b;
    }

    private static Border Island(string name, Control content, bool fill = false)
    {
        Control inner = content;
        if (name != null)
        {
            var head = new TextBlock { Text = name, Classes = { "title" }, FontSize = 14.5, Margin = new Thickness(0, 0, 0, 8) };
            if (fill) { var d = new DockPanel(); DockPanel.SetDock(head, Dock.Top); d.Children.Add(head); d.Children.Add(content); inner = d; }
            else inner = new StackPanel { Children = { head, content } };
        }
        return new Border { Background = new SolidColorBrush(Color.Parse("#2c1c27")), CornerRadius = new CornerRadius(0), Padding = new Thickness(14, 12, 14, 14), Child = inner };
    }

    // "kPalette_SpriteAux1" -> "Sprite aux 1"
    private static string Words(string name)
    {
        string n = name.StartsWith("kPalette_") ? name[9..] : name.StartsWith("k") ? name[1..] : name;
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < n.Length; i++)
        {
            char c = n[i];
            if (c == '_') { sb.Append(' '); continue; }
            if (i > 0 && (char.IsUpper(c) && !char.IsUpper(n[i - 1]) || char.IsDigit(c) && !char.IsDigit(n[i - 1])) && n[i - 1] != '_') sb.Append(' ');
            sb.Append(sb.Length == 0 ? c : char.ToLowerInvariant(c));
        }
        return sb.ToString();
    }
}
