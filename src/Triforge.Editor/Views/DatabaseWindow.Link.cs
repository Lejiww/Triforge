using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The database's Link tab: his sheet (896 tiles in 16 colours) changed a tile, a block or a big block at a time, or a
/// pose as the game draws it (standing, walking, the sword each way, the spin attack: each pixel goes into his sheet),
/// in the colours of a mail (and gloves); his mails' colours, his gloves' colours (kept in the database file: the game
/// keeps them in its code); a .zspr (the randomizers' Link sprites) brought in or saved; pictures brought in or saved.
/// </summary>
public sealed partial class DatabaseWindow
{
    private LinkModel _link;
    private readonly ListBox _lkList = new() { FontSize = 13.5, Background = new SolidColorBrush(Color.Parse("#150d12")) };
    private readonly StackPanel _lkCenter = new() { Spacing = 10 };
    private readonly StackPanel _lkRight = new() { Spacing = 10 };
    private readonly PixelCanvas _lkOverview = new() { Zoom = 2 };
    private readonly PixelCanvas _lkEdit = new() { Zoom = 20 };
    private readonly PixelCanvas _lkPreview = new() { Zoom = 4, ShowGrid = false, IsHitTestVisible = false };
    private byte[] _lkBefore;
    private int[] _glovesBefore;
    private int _lkMail, _lkGloves, _lkColour = 1, _lkSize = 16, _lkPaletteColour = 1;
    private bool _lkStroke;
    private PixelRect _lkPart = new(0, 0, 16, 16);
    private LinkPose _lkPose;
    private LinkFrame _lkFrame;
    private Tool _lkTool = Tool.Pencil;
    private string _lkNote = "";

    internal string TestLinkImportPath, TestLinkExportPath, TestZsprPath, TestZsprSavePath;

    private Control LinkPage(LinkModel link)
    {
        _link = link;
        _lkList.Items.Add(new ListBoxItem { Content = "His whole sheet", Padding = new Thickness(10, 4) });
        _lkList.SelectionChanged += (_, _) =>
        {
            if (_lkList.SelectedIndex < 0) return;
            _lkPose = _lkList.SelectedIndex == 0 || _link.Poses == null ? null : _link.Poses[_lkList.SelectedIndex - 1];
            _lkFrame = _lkPose?.Frames.FirstOrDefault();
            LkBuild();
        };
        var left = Island("Link", new Border { CornerRadius = new CornerRadius(0), ClipToBounds = true, Child = _lkList }, fill: true);
        left.Width = 240;
        _lkOverview.PixelPressed += (p, _) => { _lkPart = LkPartAt(p.X, p.Y); LkDraw(); };
        _lkEdit.PixelPressed += (p, right) => LkPress(p, right);
        _lkEdit.PixelDragged += p => { if (_lkStroke && _lkTool == Tool.Pencil) LkPlot(p.X, p.Y); };
        _lkEdit.PixelReleased += () => { _lkStroke = false; LkDraw(); };
        var center = Island(null, new ScrollViewer { Content = _lkCenter }, fill: true);
        var right = Island(null, new ScrollViewer { Content = _lkRight }, fill: true);
        right.Width = 320;
        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 12, Margin = new Thickness(22, 0, 22, 0) };
        Grid.SetColumn(center, 1);
        Grid.SetColumn(right, 2);
        body.Children.Add(left);
        body.Children.Add(center);
        body.Children.Add(right);
        _lkList.SelectedIndex = 0;
        return body;
    }

    /// <summary>His poses captured (the first time the tab is shown: the game plays him a moment).</summary>
    public async Task LoadPoses()
    {
        if (_link.Poses != null && _lkList.Items.Count > 1) return;
        _lkNote = "Getting his poses: the game plays him a moment...";
        LkBuild();
        var poses = await _link.CapturePoses();
        while (_lkList.Items.Count > 1) _lkList.Items.RemoveAt(1);
        foreach (var p in poses) _lkList.Items.Add(new ListBoxItem { Content = $"{p.Name}  ({p.Frames.Count})", Padding = new Thickness(10, 4) });
        _lkNote = poses.Count == 0 ? "The game did not show his poses here: change his sheet itself." : "";
        LkBuild();
    }

    // ---------------------------------------------------------------- colours

    private PaletteColours Mails => _sheets.Palettes.FirstOrDefault(p => p.Name == "kPalette_ArmorAndGloves");

    /// <summary>The 16 colours of the mail shown (0 transparent), the gloves' in colour 13 when worn.</summary>
    public uint[] LkColours()
    {
        var c = new uint[16];
        var pal = Mails?.Colors ?? Array.Empty<uint>();
        for (int i = 1; i < 16; i++) c[i] = (pal.Length > _lkMail * 15 + i - 1 ? pal[_lkMail * 15 + i - 1] : 0xFF808080u) | 0xFF000000u;
        if (_lkGloves > 0) c[13] = GameSheets.FromSnes(_sprites.Gloves[_lkGloves - 1]);
        return c;
    }

    // ---------------------------------------------------------------- the tab, made again on a change

    private void LkBuild()
    {
        foreach (var c in new Control[] { _lkOverview, _lkEdit, _lkPreview }) if (c.Parent is Border b) b.Child = null; else if (c.Parent is ScrollViewer sv) sv.Content = null;
        _lkCenter.Children.Clear();
        _lkRight.Children.Clear();
        _lkCenter.Children.Add(new TextBlock { Text = _lkPose == null ? "Link · his whole sheet" : "Link · " + _lkPose.Name, Classes = { "title" }, FontSize = 15 });
        if (_lkNote.Length > 0) _lkCenter.Children.Add(new TextBlock { Text = _lkNote, Classes = { "muted" }, FontSize = 12.5, TextWrapping = TextWrapping.Wrap });

        var shown = new WrapPanel();
        shown.Children.Add(Label("In the colours of"));
        shown.Children.Add(ChoiceBox(new List<(int, string)> { (0, "the green mail"), (1, "the blue mail"), (2, "the red mail"), (3, "the bunny") }, _lkMail, v => { _lkMail = v; LkBuild(); }));
        shown.Children.Add(Label("  with"));
        shown.Children.Add(ChoiceBox(new List<(int, string)> { (0, "no gloves"), (1, "the power glove"), (2, "the titan's mitt") }, _lkGloves, v => { _lkGloves = v; LkBuild(); }));
        _lkCenter.Children.Add(shown);

        if (_lkPose == null)
        {
            var mode = new WrapPanel();
            mode.Children.Add(Label("Edit"));
            mode.Children.Add(ChoiceBox(new List<(int, string)> { (8, "a tile (8 x 8)"), (16, "a block (16 x 16)"), (32, "a big block (32 x 32)") }, _lkSize, v => { _lkSize = v; _lkPart = LkPartAt(_lkPart.X, _lkPart.Y); LkBuild(); }));
            _lkCenter.Children.Add(mode);
            _lkCenter.Children.Add(new ScrollViewer { MaxHeight = 330, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto, Content = _lkOverview });
            _lkCenter.Children.Add(new TextBlock { Text = "His 896 tiles, 16 a row. A click chooses the part to edit.", Classes = { "muted" }, FontSize = 12 });
        }
        else
        {
            var g = new WrapPanel();
            foreach (var f in _lkPose.Frames)
            {
                var frame = f;
                g.Children.Add(Thumb(f.Draw(_link.Indexes, _ => LkColours()), f.Width, f.Height, "", f == _lkFrame, () => { _lkFrame = frame; LkBuild(); }));
            }
            _lkCenter.Children.Add(g);
        }
        // drawn in the Pixel Studio
        var cols = LkColours();
        _lkCenter.Children.Add(StudioButton(_lkPose == null ? "Paint his sheet in the Pixel Studio" : "Paint these pictures in the Pixel Studio", () => OpenStudio(new LinkDoc(this), _lkPose == null ? 0 : Math.Max(0, _lkPose.Frames.IndexOf(_lkFrame)))));
        var files = new WrapPanel();
        files.Children.Add(Act("Import picture...", () => _ = LkImport(), _lkPose == null ? "A PNG of the part's size, or of the whole sheet (128 x 448): each pixel to the nearest colour of the mail shown" : "A PNG of the picture's size: Link's pixels to the nearest colour of the mail shown"));
        files.Children.Add(Act("Save as picture...", () => _ = LkExport(), _lkPose == null ? "The whole sheet in the colours shown" : "The picture as drawn now"));
        _lkCenter.Children.Add(files);
        LkDraw();

        // right: his colours, his gloves, a .zspr, a preview
        _lkRight.Children.Add(new TextBlock { Text = "His colours", Classes = { "title" }, FontSize = 14.5 });
        _lkRight.Children.Add(MailColours(LkBuild));
        _lkRight.Children.Add(new TextBlock { Classes = { "muted" }, FontSize = 12, TextWrapping = TextWrapping.Wrap, Text = "A click on a colour of the mail shown chooses it; its #RRGGBB changes it (the same as Colours' \"Link's mails and gloves\")." });
        for (int g = 0; g < 2; g++)
        {
            int k = g;
            var gh = new TextBox { Text = Hex(GameSheets.FromSnes(_sprites.Gloves[k])), Width = 100, FontSize = 13, FontFamily = new FontFamily("Consolas, Menlo, monospace") };
            gh.LostFocus += (_, _) => LkSetGloves(k, gh.Text);
            _lkRight.Children.Add(RowOf(k == 0 ? "Power glove" : "Titan's mitt", gh));
        }
        _lkRight.Children.Add(new TextBlock { Text = "A .zspr", Classes = { "title" }, FontSize = 14.5, Margin = new Thickness(0, 8, 0, 0) });
        _lkRight.Children.Add(EventWindow.Buttons(Act("Import .zspr...", () => _ = LkImportZspr(), "A Link sprite file (the randomizers'): his sheet, his mails' colours, his gloves"),
            Act("Save as .zspr...", () => _ = LkSaveZspr(), "His sheet, mails and gloves as a .zspr")));
        if (_link.Poses?.FirstOrDefault()?.Frames.FirstOrDefault() is { } stand)
        {
            _lkPreview.ShowColours(stand.Draw(_link.Indexes, _ => LkColours()), stand.Width, stand.Height);
            _lkRight.Children.Add(new TextBlock { Text = "Preview", Classes = { "title" }, FontSize = 14.5, Margin = new Thickness(0, 8, 0, 0) });
            _lkRight.Children.Add(new Border { Background = new SolidColorBrush(Color.Parse("#150d12")), CornerRadius = new CornerRadius(0), Padding = new Thickness(10), HorizontalAlignment = HorizontalAlignment.Left, Child = _lkPreview });
        }
    }

    private PixelRect LkPartAt(int x, int y)
    {
        x = Math.Min(x / _lkSize * _lkSize, LinkModel.Width - _lkSize);
        y = Math.Min(y / _lkSize * _lkSize, LinkModel.Height - _lkSize);
        return new PixelRect(x, y, _lkSize, _lkSize);
    }

    private void LkDraw()
    {
        var cols = LkColours();
        if (_lkPose == null)
        {
            _lkOverview.Show(_link.Indexes, LinkModel.Width, LinkModel.Height, cols);
            _lkOverview.Frame = _lkPart;
            var px = new byte[_lkPart.Width * _lkPart.Height];
            for (int y = 0; y < _lkPart.Height; y++)
                for (int x = 0; x < _lkPart.Width; x++)
                    px[y * _lkPart.Width + x] = _link.Indexes[(_lkPart.Y + y) * LinkModel.Width + _lkPart.X + x];
            _lkEdit.Zoom = _lkPart.Width == 8 ? 40 : _lkPart.Width == 16 ? 22 : 12;
            _lkEdit.Show(px, _lkPart.Width, _lkPart.Height, cols);
        }
        else if (_lkFrame != null)
        {
            _lkEdit.Zoom = Math.Max(4, 320 / Math.Max(_lkFrame.Width, _lkFrame.Height));
            _lkEdit.ShowColours(_lkFrame.Draw(_link.Indexes, _ => cols), _lkFrame.Width, _lkFrame.Height);
        }
    }

    // the sheet pixel a press on the editor means, or null (not one of Link's own tiles)
    private (int X, int Y)? LkAt(PixelPoint p)
    {
        if (_lkPose == null) return (_lkPart.X + p.X, _lkPart.Y + p.Y);
        if (_lkFrame?.Source(p.X, p.Y) is { SheetX: >= 0 } s) return (s.SheetX, s.SheetY);
        return null;
    }

    private void LkPress(PixelPoint p, bool right)
    {
        if (LkAt(p) is not { } at) { _lkNote = "That part is his sword, shield or an item: not his sheet."; LkBuild(); return; }
        if (right || _lkTool == Tool.Pick) { _lkColour = _link.Indexes[at.Y * LinkModel.Width + at.X]; _lkPaletteColour = Math.Max(1, _lkColour); LkBuild(); return; }
        LkRemember();
        if (_lkTool == Tool.Fill) { LkFill(p); LkDraw(); return; }
        _lkStroke = true;
        LkPlot(p.X, p.Y);
    }

    private void LkPlot(int x, int y)
    {
        if (LkAt(new PixelPoint(x, y)) is not { } at) return;
        _link.Indexes[at.Y * LinkModel.Width + at.X] = (byte)_lkColour;
        LkDraw();
    }

    // the same colour that touches (in the part, or in the picture's same piece)
    private void LkFill(PixelPoint start)
    {
        if (LkAt(start) is not { } s0) return;
        int from = _link.Indexes[s0.Y * LinkModel.Width + s0.X];
        if (from == _lkColour) return;
        int w = _lkPose == null ? _lkPart.Width : _lkFrame.Width, h = _lkPose == null ? _lkPart.Height : _lkFrame.Height;
        int piece = _lkPose == null ? -1 : _lkFrame.Source(start.X, start.Y)?.Piece ?? -1;
        var seen = new HashSet<(int, int)>();
        var todo = new Stack<(int, int)>();
        todo.Push((start.X, start.Y));
        while (todo.Count > 0)
        {
            var (x, y) = todo.Pop();
            if (x < 0 || y < 0 || x >= w || y >= h || !seen.Add((x, y))) continue;
            if (_lkPose != null && _lkFrame.Source(x, y)?.Piece != piece) continue;
            if (LkAt(new PixelPoint(x, y)) is not { } a || _link.Indexes[a.Y * LinkModel.Width + a.X] != from) continue;
            _link.Indexes[a.Y * LinkModel.Width + a.X] = (byte)_lkColour;
            todo.Push((x + 1, y)); todo.Push((x - 1, y)); todo.Push((x, y + 1)); todo.Push((x, y - 1));
        }
    }

    private void LkRemember()
    {
        _lkBefore ??= _link.Indexes.ToArray();
    }

    /// <summary>The mail shown's 15 colours, each chosen by a click, the one chosen changed by its #RRGGBB.</summary>
    private Control MailColours(Action rebuild)
    {
        var cols = LkColours();
        var sw = new WrapPanel { MaxWidth = 400, HorizontalAlignment = HorizontalAlignment.Left };
        for (int i = 1; i < 16; i++)
        {
            int k = i;
            var b = new Border
            {
                Width = 22, Height = 22, Margin = new Thickness(0, 0, 3, 3), CornerRadius = new CornerRadius(4), Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
                Background = new SolidColorBrush(ToColor(cols[i])), BorderThickness = new Thickness(k == _lkPaletteColour ? 3 : 1),
                BorderBrush = k == _lkPaletteColour ? Ui.Gold : Ui.Line,
            };
            ToolTip.SetTip(b, $"Colour {k}: {Hex(cols[k])}" + (k == 13 && _lkGloves > 0 ? " (the gloves' here)" : ""));
            b.PointerPressed += (_, e) => { e.Handled = true; _lkPaletteColour = k; rebuild(); };
            sw.Children.Add(b);
        }
        var hex = new TextBox { Text = Hex(cols[_lkPaletteColour]), Width = 100, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Left, FontFamily = new FontFamily("Consolas, Menlo, monospace") };
        async Task Set() { if (await LkSetMailColour(hex.Text)) rebuild(); }
        hex.LostFocus += (_, _) => _ = Set();
        hex.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) { _ = Set(); e.Handled = true; } };
        return new StackPanel { Spacing = 6, Children = { sw, RowOf($"Colour {_lkPaletteColour}", hex) } };
    }

    private async Task<bool> LkSetMailColour(string text)
    {
        if (ParseHex(text) is not uint c || Mails is not { } pal) return false;
        int i = _lkMail * 15 + _lkPaletteColour - 1;
        if (i >= pal.Colors.Length || (pal.Colors[i] | 0xFF000000u) == GameSheets.FromSnes(GameSheets.Snes(c))) return false;
        if (!_palBefore.ContainsKey(pal)) _palBefore[pal] = pal.Colors.ToArray();
        await _sheets.SetColours(pal, new[] { (i, c) });
        ColoursChanged();
        return true;
    }

    private void LkSetGloves(int k, string text)
    {
        if (ParseHex(text) is not uint c) return;
        int w = GameSheets.Snes(c);
        if (_sprites.Gloves[k] == w) return;
        _glovesBefore ??= _sprites.Gloves.ToArray();
        _sprites.Gloves[k] = w;
        LkBuild();
    }

    // ---------------------------------------------------------------- pictures and .zspr

    public async Task<string> LkImport()
    {
        string path = TestLinkImportPath;
        if (path == null)
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "A picture for Link", AllowMultiple = false, FileTypeFilter = new[] { new FilePickerFileType("PNG picture") { Patterns = new[] { "*.png" } } } });
            if (files.Count == 0) return null;
            path = files[0].TryGetLocalPath();
        }
        if (path == null) return null;
        uint[] px; int w, h;
        try { (px, w, h) = Png.Read(path); }
        catch (Exception e) { return _lkNote = "Not read: " + e.Message; }
        var cols = LkColours();
        if (_lkPose == null)
        {
            PixelRect into;
            if (w == LinkModel.Width && h == LinkModel.Height) into = new PixelRect(0, 0, w, h);
            else if (w == _lkPart.Width && h == _lkPart.Height) into = _lkPart;
            else return _lkNote = $"The picture is {w} x {h}: it must be the sheet's size (128 x 448) or the part's ({_lkPart.Width} x {_lkPart.Height}).";
            LkRemember();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int at = (into.Y + y) * LinkModel.Width + into.X + x;
                    byte n = Nearest(px[y * w + x], cols);
                    if (n != _link.Indexes[at] && (n == 0 || _link.Indexes[at] == 0 || cols[n] != cols[_link.Indexes[at]])) _link.Indexes[at] = n;
                }
        }
        else
        {
            if (_lkFrame == null || w != _lkFrame.Width || h != _lkFrame.Height) return _lkNote = $"The picture is {w} x {h}: it must be the picture's size.";
            LkRemember();
            var now = _lkFrame.Draw(_link.Indexes, _ => cols);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    uint want = px[y * w + x], shown = now[y * w + x];
                    bool clear = (want >> 24) < 0x80;
                    if (clear ? (shown >> 24) == 0 : (shown >> 24) != 0 && (shown | 0xFF000000u) == (want | 0xFF000000u)) continue;
                    if (LkAt(new PixelPoint(x, y)) is { } a) _link.Indexes[a.Y * LinkModel.Width + a.X] = Nearest(want, cols);
                }
        }
        _lkNote = $"Brought in: {Path.GetFileName(path)}.";
        LkBuild();
        return _lkNote;
    }

    public async Task<string> LkExport()
    {
        string path = TestLinkExportPath;
        if (path == null)
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = "Save Link", SuggestedFileName = _lkPose == null ? "Link_sheet.png" : "Link_" + _lkPose.Name.Replace(' ', '_') + ".png", DefaultExtension = "png", FileTypeChoices = new[] { new FilePickerFileType("PNG picture") { Patterns = new[] { "*.png" } } } });
            path = file?.TryGetLocalPath();
        }
        if (path == null) return null;
        var cols = LkColours();
        if (_lkPose == null || _lkFrame == null)
            Png.Write(path, _link.Indexes.Select(v => v == 0 ? 0u : cols[v]).ToArray(), LinkModel.Width, LinkModel.Height);
        else
            Png.Write(path, _lkFrame.Draw(_link.Indexes, _ => cols), _lkFrame.Width, _lkFrame.Height);
        return _lkNote = "Saved as " + Path.GetFileName(path) + ".";
    }

    /// <summary>A .zspr: his sheet, his four mails' colours, his gloves.</summary>
    public async Task<string> LkImportZspr()
    {
        string path = TestZsprPath;
        if (path == null)
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "A Link sprite", AllowMultiple = false, FileTypeFilter = new[] { new FilePickerFileType("Link sprite") { Patterns = new[] { "*.zspr" } } } });
            if (files.Count == 0) return null;
            path = files[0].TryGetLocalPath();
        }
        if (path == null) return null;
        LinkSprite s;
        try { s = LinkSprite.LoadZspr(path); }
        catch (Exception e) { return _lkNote = "Not read: " + e.Message; }
        LkRemember();
        _link.Indexes = LinkModel.Decode(s.Sheet);
        if (Mails is { } pal)
        {
            if (!_palBefore.ContainsKey(pal)) _palBefore[pal] = pal.Colors.ToArray();
            var colours = new List<(int, uint)>();
            for (int i = 0; i < 60 && i * 2 + 1 < s.Palette.Length; i++) colours.Add((i, GameSheets.FromSnes(s.Palette[i * 2] | s.Palette[i * 2 + 1] << 8)));
            await _sheets.SetColours(pal, colours);
            ColoursChanged();
        }
        if (s.Gloves is { Length: 2 } g) { _glovesBefore ??= _sprites.Gloves.ToArray(); _sprites.Gloves[0] = g[0]; _sprites.Gloves[1] = g[1]; }
        _lkNote = $"Brought in: {Path.GetFileName(path)}" + (string.IsNullOrEmpty(s.Name) ? "." : $" ({s.Name}" + (string.IsNullOrEmpty(s.Author) ? ")." : $", by {s.Author}).")) ;
        LkBuild();
        return _lkNote;
    }

    public async Task<string> LkSaveZspr()
    {
        string path = TestZsprSavePath;
        if (path == null)
        {
            var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = "Save Link as a .zspr", SuggestedFileName = "Link.zspr", DefaultExtension = "zspr", FileTypeChoices = new[] { new FilePickerFileType("Link sprite") { Patterns = new[] { "*.zspr" } } } });
            path = file?.TryGetLocalPath();
        }
        if (path == null) return null;
        var pal = new byte[LinkSprite.PaletteSize];
        var mails = Mails?.Colors ?? Array.Empty<uint>();
        for (int i = 0; i < 60 && i < mails.Length; i++) { int w = GameSheets.Snes(mails[i]); pal[i * 2] = (byte)w; pal[i * 2 + 1] = (byte)(w >> 8); }
        new LinkSprite(LinkModel.Encode(_link.Indexes), pal, _sprites.Gloves.Select(x => (ushort)x).ToArray()) { Name = "Link", Author = "" }.SaveZspr(path);
        return _lkNote = "Saved as " + Path.GetFileName(path) + ".";
    }

    // Cancel: his sheet and gloves as they were
    private void PutLinkBack()
    {
        if (_lkBefore != null) _link.Indexes = _lkBefore;
        if (_glovesBefore != null) _sprites.Gloves = _glovesBefore;
    }

    // the self test's hands
    internal LinkModel LinkData => _link;
    internal void TestLinkPose(int i) { _lkList.SelectedIndex = i; }
    internal void TestLinkPart(int x, int y, int size) { _lkSize = size; _lkPart = LkPartAt(x, y); LkBuild(); }
    internal void TestLinkColour(int c) { _lkColour = c; }
    internal void TestLinkTool(int t) { _lkTool = (Tool)t; }
    internal PixelCanvas LinkCanvas => _lkEdit;
    internal LinkFrame LinkFrameShown => _lkFrame;
    internal Task TestLinkUndo() => Undo();
}
