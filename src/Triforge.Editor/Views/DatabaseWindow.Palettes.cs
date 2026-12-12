using Triforge.Api;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The database's Palettes tab: every palette of the game by name, its colours in rows, the one chosen changed (red,
/// green, blue in the Super Nintendo's 32 steps each, or typed as #RRGGBB), put back as the game data had it; a sheet
/// shown in the colours of the chosen colour's row (a preview); the palette saved as a picture (a square a colour, in
/// its rows) or brought in from one of the same layout.
/// </summary>
public sealed partial class DatabaseWindow
{
    private readonly ListBox _palList = new() { FontSize = 13.5, Background = new SolidColorBrush(Color.Parse("#150d12")) };
    private readonly WrapPanel _palGrid = new();
    private readonly TextBlock _palTitle = new() { Classes = { "title" }, FontSize = 15 };
    private readonly TextBlock _palNote = new() { Classes = { "muted" }, FontSize = 12.5, TextWrapping = TextWrapping.Wrap };
    private readonly Border _colourBig = new() { Width = 120, Height = 80, CornerRadius = new CornerRadius(0) };
    private readonly TextBlock _colourName = new() { Classes = { "title" }, FontSize = 14 };
    private readonly Slider _r = Channel(), _g = Channel(), _b = Channel();
    private readonly TextBlock _rv = new(), _gv = new(), _bv = new();
    private readonly TextBox _hex = new() { FontSize = 13, FontFamily = new FontFamily("Consolas, Menlo, monospace"), Width = 110 };
    private readonly ComboBox _previewSheet = new() { FontSize = 13, HorizontalAlignment = HorizontalAlignment.Stretch, MaxDropDownHeight = 400 };
    private readonly PixelCanvas _preview = new() { Zoom = 2, ShowGrid = false };
    private PaletteColours _pal;
    private int _palColour;
    private bool _palFilling;
    private readonly Dictionary<PaletteColours, uint[]> _palBefore = new();

    /// <summary>The self test's hands: a picture file in place of the file pickers.</summary>
    internal string TestPaletteImportPath, TestPaletteExportPath;

    private static Slider Channel() => new() { Minimum = 0, Maximum = 31, SmallChange = 1, LargeChange = 4, IsSnapToTickEnabled = true, TickFrequency = 1, HorizontalAlignment = HorizontalAlignment.Stretch };

    private Control PalettesPage()
    {
        foreach (var p in _sheets.Palettes) { var it = new ListBoxItem { Content = PalLine(p), Padding = new Thickness(10, 4) }; ToolTip.SetTip(it, p.Name); _palList.Items.Add(it); }
        _palList.SelectionChanged += (_, _) =>
        {
            if (_palList.SelectedIndex < 0) return;
            _pal = _sheets.Palettes[_palList.SelectedIndex];
            _palColour = Math.Min(_palColour, _pal.Colors.Length - 1);
            DrawPalette();
        };
        var left = Island("Palettes", new Border { CornerRadius = new CornerRadius(0), ClipToBounds = true, Child = _palList }, fill: true);
        left.Width = 250;

        foreach (var (s, name) in new[] { (_r, "Red"), (_g, "Green"), (_b, "Blue") })
            s.ValueChanged += (_, _) => { if (!_palFilling) SliderColour(); };
        _hex.LostFocus += (_, _) => TypedHex();
        _hex.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) { TypedHex(); e.Handled = true; } };

        foreach (var s in _sheets.Sprites.Concat(_sheets.Scenery)) _previewSheet.Items.Add(s.Name);
        _previewSheet.SelectedIndex = _sheets.Sprites.FindIndex(s => s.Index == 0x5E) is int k and >= 0 ? k : 0;
        _previewSheet.SelectionChanged += (_, _) => DrawPreview();

        var middle = new StackPanel { Spacing = 10 };
        middle.Children.Add(_palTitle);
        middle.Children.Add(_palNote);
        middle.Children.Add(_palGrid);
        var files = new WrapPanel();
        files.Children.Add(Act("Put the colour back", () => _ = SetColour(GameSheets.Snes(_pal.Saved[_palColour])), "The colour as the game data has it"));
        files.Children.Add(Act("Put the palette back", () => _ = PutPaletteBack(), "Every colour of the palette as the game data has it"));
        files.Children.Add(Act("As in the original game", () => _ = PaletteToOriginal(), "Every colour of the palette as the game data this one was made from has it (Undo takes it back)"));
        files.Children.Add(Act("Import picture...", () => _ = ImportPalette(), "A PNG laid out as Save as picture makes it: a square of 16 x 16 pixels a colour, in the palette's rows"));
        files.Children.Add(Act("Save as picture...", () => _ = ExportPalette(), "The palette as a PNG: a square of 16 x 16 pixels a colour, in its rows"));
        middle.Children.Add(files);
        var center = Island(null, new ScrollViewer { Content = middle }, fill: true);

        Control Row(string name, Slider s, TextBlock v)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("54,*,40"), ColumnSpacing = 10 };
            g.Children.Add(new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center });
            Grid.SetColumn(s, 1); g.Children.Add(s);
            v.VerticalAlignment = VerticalAlignment.Center; Grid.SetColumn(v, 2); g.Children.Add(v);
            return g;
        }
        var right = Island("Colour", new StackPanel
        {
            Spacing = 10,
            Children =
            {
                _colourName,
                _colourBig,
                Row("Red", _r, _rv), Row("Green", _g, _gv), Row("Blue", _b, _bv),
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { new TextBlock { Text = "Typed", VerticalAlignment = VerticalAlignment.Center }, _hex } },
                new TextBlock { Classes = { "muted" }, FontSize = 12, TextWrapping = TextWrapping.Wrap, Text = "The Super Nintendo shows 32 steps of red, green and blue: 32768 colours. A colour typed is taken to the nearest." },
                new TextBlock { Text = "Preview", Classes = { "title" }, FontSize = 14, Margin = new Thickness(0, 8, 0, 0) },
                _previewSheet,
                new Border { Background = new SolidColorBrush(Color.Parse("#150d12")), CornerRadius = new CornerRadius(0), Padding = new Thickness(8), Child = _preview },
                new TextBlock { Classes = { "muted" }, FontSize = 12, TextWrapping = TextWrapping.Wrap, Text = "The sheet in the colours of the chosen colour's row (the colour before it transparent)." },
            },
        });
        right.Width = 310;

        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 12, Margin = new Thickness(22, 0, 22, 0) };
        Grid.SetColumn(center, 1);
        Grid.SetColumn(right, 2);
        body.Children.Add(left);
        body.Children.Add(center);
        body.Children.Add(right);
        _palList.SelectedIndex = Math.Max(0, _sheets.Palettes.FindIndex(p => p.Name == "kPalette_MainSpr"));
        return body;
    }

    private static string PalLine(PaletteColours p) => (p.Changed ? "● " : "") + PaletteWords(p.Name);

    /// <summary>A palette's name for the player (the game's own after it in the tooltips).</summary>
    internal static string PaletteWords(string name) => name switch
    {
        "kHudPalData" => "HUD",
        "kOverworldMapPaletteData" => "World map",
        "kPalette_ArmorAndGloves" => "Link's mails and gloves",
        "kPalette_DungBgMain" => "Dungeons' scenery",
        "kPalette_MainSpr" => "Main sprites",
        "kPalette_MiscSprite_Indoors" => "Sprites indoors (extra)",
        "kPalette_OverworldBgAux12" => "Overworld scenery (extra 1, 2)",
        "kPalette_OverworldBgAux3" => "Overworld scenery (extra 3)",
        "kPalette_OverworldBgMain" => "Overworld scenery",
        "kPalette_PalaceMapBg" => "Dungeon map",
        "kPalette_PalaceMapSpr" => "Dungeon map's sprites",
        "kPalette_Shield" => "Shields",
        "kPalette_SpriteAux1" => "Sprites (extra 1)",
        "kPalette_SpriteAux3" => "Sprites (extra 3)",
        "kPalette_Sword" => "Swords",
        _ => Words(name),
    };

    /// <summary>How many colours a row shows: the palette's own rows (15 or 7 a row in the game's data), else 16.</summary>
    internal static int RowLength(int count) => count % 15 == 0 && count >= 30 ? 15 : count % 7 == 0 ? 7 : count % 15 == 0 ? 15 : 16;

    private void DrawPalette()
    {
        if (_pal == null) return;
        int n = _pal.Colors.Length, row = RowLength(n);
        _palTitle.Text = PaletteWords(_pal.Name);
        _palNote.Text = $"{n} colours, {row} a row. A click chooses a colour.";
        _palGrid.Children.Clear();
        for (int i = 0; i < n; i++)
        {
            int k = i;
            if (i > 0 && i % row == 0) _palGrid.Children.Add(new Border { Width = 2000, Height = 0 });   // a new row
            var sq = new Border
            {
                Width = 30, Height = 30, Margin = new Thickness(0, 0, 4, 4), CornerRadius = new CornerRadius(0),
                BorderThickness = new Thickness(k == _palColour ? 3 : 1),
                BorderBrush = new SolidColorBrush(k == _palColour ? Color.Parse("#f7ece2") : _pal.Colors[k] != _pal.Saved[k] ? Color.Parse("#f2c17d") : Color.Parse("#4a3442")),
                Background = new SolidColorBrush(ToColor(_pal.Colors[k])),
            };
            ToolTip.SetTip(sq, $"Colour {k}{(_pal.Colors[k] != _pal.Saved[k] ? " (changed)" : "")}");
            sq.PointerPressed += (_, _) => { _palColour = k; DrawPalette(); };
            _palGrid.Children.Add(sq);
        }
        if (_palList.Items[_palList.SelectedIndex] is ListBoxItem li) li.Content = PalLine(_pal);
        uint c = _pal.Colors[_palColour];
        int w = GameSheets.Snes(c);
        _palFilling = true;
        _colourName.Text = $"Colour {_palColour}";
        if (!_colourBusy)   // (a slider moving: it shows its own value)
        {
            _colourBig.Background = new SolidColorBrush(ToColor(c));
            _r.Value = w & 31; _g.Value = (w >> 5) & 31; _b.Value = (w >> 10) & 31;
            _rv.Text = $"{w & 31}"; _gv.Text = $"{(w >> 5) & 31}"; _bv.Text = $"{(w >> 10) & 31}";
        }
        _hex.Text = $"#{c & 0xFF:X2}{(c >> 8) & 0xFF:X2}{(c >> 16) & 0xFF:X2}";
        _palFilling = false;
        DrawPreview();
    }

    private void DrawPreview()
    {
        if (_pal == null || _previewSheet.SelectedIndex < 0) return;
        var all = _sheets.Sprites.Concat(_sheets.Scenery).ToList();
        var s = all[_previewSheet.SelectedIndex];
        int row = RowLength(_pal.Colors.Length), start = _palColour / row * row, n = s.Bits == 3 ? 8 : 4;
        var colours = new uint[n];
        for (int i = 1; i < n; i++) colours[i] = _pal.Colors[Math.Min(_pal.Colors.Length - 1, start + i - 1)] | 0xFF000000u;
        _preview.Show(s.Indexes, s.Width, s.Height, colours);
    }

    private static Color ToColor(uint rgba) => Color.FromRgb((byte)rgba, (byte)(rgba >> 8), (byte)(rgba >> 16));

    private static int SnesOf(int r, int g, int b) => r | g << 5 | b << 10;

    private void TypedHex()
    {
        string t = (_hex.Text ?? "").Trim().TrimStart('#');
        if (t.Length != 6 || !int.TryParse(t, System.Globalization.NumberStyles.HexNumber, null, out int v)) return;
        _ = SetColour(SnesOf((v >> 16 & 0xFF) >> 3, (v >> 8 & 0xFF) >> 3, (v & 0xFF) >> 3));
    }

    /// <summary>The chosen colour set to a Super Nintendo word (5 bits of red, green, blue).</summary>
    // a slider moved: its colour shown at once, given to the game one at a time (the last one wanted: no backlog, the
    // slider never put back to a value it has left)
    private int? _colourWanted;
    private bool _colourBusy;

    private async void SliderColour()
    {
        int w = SnesOf((int)_r.Value, (int)_g.Value, (int)_b.Value);
        _rv.Text = $"{w & 31}"; _gv.Text = $"{(w >> 5) & 31}"; _bv.Text = $"{(w >> 10) & 31}";
        _colourBig.Background = new SolidColorBrush(ToColor(GameSheets.FromSnes(w)));
        _colourWanted = w;
        if (_colourBusy) return;
        _colourBusy = true;
        try
        {
            while (_colourWanted is int want)
            {
                _colourWanted = null;
                await SetColour(want);
            }
        }
        finally { _colourBusy = false; }
    }

    public async Task SetColour(int snes)
    {
        if (_pal == null) return;
        uint c = GameSheets.FromSnes(snes);
        if (GameSheets.Snes(_pal.Colors[_palColour]) == snes) return;
        if (!_palBefore.ContainsKey(_pal)) _palBefore[_pal] = _pal.Colors.ToArray();
        await _sheets.SetColours(_pal, new[] { (_palColour, c) });
        ColoursChanged();
        DrawPalette();
    }

    private async Task PutPaletteBack()
    {
        if (_pal == null) return;
        if (!_palBefore.ContainsKey(_pal)) _palBefore[_pal] = _pal.Colors.ToArray();
        await _sheets.SetColours(_pal, _pal.Saved.Select((c, i) => (i, c)));
        ColoursChanged();
        DrawPalette();
    }

    internal async Task PaletteToOriginal()
    {
        if (_pal == null || OriginalData == null) return;
        uint[] colours;
        try { colours = Engine.OriginalData.Palette(new GameDataFile(OriginalData), _pal.Name, _pal.Colors.Length); }
        catch (Exception) { return; }
        if (!_palBefore.ContainsKey(_pal)) _palBefore[_pal] = _pal.Colors.ToArray();
        await _sheets.SetColours(_pal, colours.Select((c, i) => (i, c)));
        ColoursChanged();
        DrawPalette();
        Checkpoint();
    }

    // Cancel: the palettes changed in the window as they were when it opened
    private async Task PutPalettesBack()
    {
        foreach (var (p, colours) in _palBefore) await _sheets.SetColours(p, colours.Select((c, i) => (i, c)));
    }

    // the Graphics tab's list of palettes, the changed ones marked
    private void RefreshPaletteNames()
    {
        _filling = true;
        int keep = _palette.SelectedIndex;
        for (int i = 0; i < _sheets.Palettes.Count; i++)
        {
            var p = _sheets.Palettes[i];
            string line = (p.Changed ? "● " : "") + $"{PaletteWords(p.Name)} ({p.Colors.Length} colours)";
            if (!Equals(_palette.Items[i + 1], line)) _palette.Items[i + 1] = line;
        }
        _palette.SelectedIndex = keep;
        _filling = false;
    }

    /// <summary>The palette as a PNG: a square of 16 x 16 pixels a colour, in its rows.</summary>
    public async Task<string> ExportPalette()
    {
        if (_pal == null) return null;
        string path = TestPaletteExportPath;
        if (path == null)
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = "Save " + PaletteWords(_pal.Name), SuggestedFileName = _pal.Name + ".png", DefaultExtension = "png", FileTypeChoices = new[] { new FilePickerFileType("PNG picture") { Patterns = new[] { "*.png" } } } });
            path = file?.TryGetLocalPath();
        }
        if (path == null) return null;
        int n = _pal.Colors.Length, row = RowLength(n), rows = (n + row - 1) / row;
        var bmp = new WriteableBitmap(new PixelSize(row * 16, rows * 16), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Unpremul);
        using (var fb = bmp.Lock())
        {
            var line = new byte[fb.RowBytes];
            for (int y = 0; y < rows * 16; y++)
            {
                Array.Clear(line);
                for (int x = 0; x < row * 16; x++)
                {
                    int i = y / 16 * row + x / 16;
                    if (i >= n) continue;
                    uint c = _pal.Colors[i];
                    line[x * 4] = (byte)(c >> 16); line[x * 4 + 1] = (byte)(c >> 8); line[x * 4 + 2] = (byte)c; line[x * 4 + 3] = 0xFF;
                }
                System.Runtime.InteropServices.Marshal.Copy(line, 0, fb.Address + y * fb.RowBytes, fb.RowBytes);
            }
        }
        bmp.Save(path);
        return _palNote.Text = "Saved as " + Path.GetFileName(path) + ".";
    }

    /// <summary>A PNG laid out as <see cref="ExportPalette"/> makes it: each square's middle pixel its colour.</summary>
    public async Task<string> ImportPalette()
    {
        if (_pal == null) return null;
        string path = TestPaletteImportPath;
        if (path == null)
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "A picture for " + PaletteWords(_pal.Name), AllowMultiple = false, FileTypeFilter = new[] { new FilePickerFileType("PNG picture") { Patterns = new[] { "*.png" } } } });
            if (files.Count == 0) return null;
            path = files[0].TryGetLocalPath();
        }
        if (path == null) return null;
        uint[] px; int w, h;
        try { (px, w, h) = ReadPng(path); }
        catch (Exception e) { return _palNote.Text = "Not read: " + e.Message; }
        int n = _pal.Colors.Length, row = RowLength(n), rows = (n + row - 1) / row;
        if (w != row * 16 || h != rows * 16) return _palNote.Text = $"The picture is {w} x {h}: it must be {row * 16} x {rows * 16} (a square of 16 x 16 a colour, {row} a row).";
        if (!_palBefore.ContainsKey(_pal)) _palBefore[_pal] = _pal.Colors.ToArray();
        var colours = Enumerable.Range(0, n).Select(i => (i, GameSheets.FromSnes(GameSheets.Snes(px[(i / row * 16 + 8) * w + i % row * 16 + 8])))).ToList();
        await _sheets.SetColours(_pal, colours);
        ColoursChanged();
        DrawPalette();
        return _palNote.Text = $"Brought in: {Path.GetFileName(path)}.";
    }

    // the self test's hands
    internal PaletteColours Palette => _pal;
    internal void TestPalette(string name) { _palList.SelectedIndex = _sheets.Palettes.FindIndex(p => p.Name == name); }
    internal void TestColourIndex(int i) { _palColour = i; DrawPalette(); }
    internal void TestTypeHex(string hex) { _hex.Text = hex; TypedHex(); }

    // a palette changed: the cards' pictures made again in its colours (its Undo step: when the slider or the box is let go)
    private void ColoursChanged() => _sprPictures.Clear();

    // ---- the self test's hands: the red slider dragged through values, without waiting; then what it and the game hold
    internal void TestDragRed(IEnumerable<int> values) { foreach (int v in values) _r.Value = v; }
    internal (int Slider, int Game) TestRed => ((int)_r.Value, _pal == null ? -1 : GameSheets.Snes(_pal.Colors[_palColour]) & 31);
}
