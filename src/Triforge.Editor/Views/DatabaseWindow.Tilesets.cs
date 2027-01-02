using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// The database's Tilesets page (GD Editor 2, phase 6): the project's own tilesets - a PNG of 16 x 16 tiles in free
/// colours, each tile given its type (ground, wall, deep water, a hole...: what Link meets there). A project map
/// chooses one in its properties and paints its tiles from the palette.
/// </summary>
public sealed partial class DatabaseWindow
{
    private Func<List<BookTileset>> _tilesets;
    private Func<BookTileset, string> _tilesetFile;
    private Func<string, string, int> _newTileset;
    private Func<int, string, string> _tilesetAgain;
    private Action<int, int, int> _setTileType;
    private Action<int, string> _renameTileset;
    private Action<int> _removeTileset;
    private bool _tilesetsOn;
    private int _tilesetAt, _typeToGive = 0x01;

    internal void UseTilesets(Func<List<BookTileset>> list, Func<BookTileset, string> file, Func<string, string, int> make, Func<int, string, string> again, Action<int, int, int> setType,
        Action<int, string> rename, Action<int> remove, bool on)
    { _tilesets = list; _tilesetFile = file; _newTileset = make; _tilesetAgain = again; _setTileType = setType; _renameTileset = rename; _removeTileset = remove; _tilesetsOn = on; }

    /// <summary>The self test's: a picture taken instead of the file dialog.</summary>
    internal string TestTilesetPicture;

    private void ShowTilesets()
    {
        _tab = "Tilesets";
        var sets = _tilesets?.Invoke() ?? new();
        var rows = sets.Select(t => (t.Name, PictureGone(t) ? "its picture is missing" : $"{t.Types?.Length ?? 0} tiles of your own", (Control)TilesetThumb(t), true)).ToList();
        rows.Add(("New tileset from a PNG...", "a picture of 16 x 16 tiles, in any colours", IconPic(Ui.Plus), false));
        if (_tilesetAt > sets.Count) _tilesetAt = 0;
        Control detail;
        if (!_tilesetsOn)
            detail = new TextBlock { Text = "Tilesets belong to a project (made in the launcher: New project). This game data has no project's maps.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap };
        else if (_tilesetAt >= sets.Count)
        {
            var make = new Button { Content = "Choose a PNG...", Classes = { "gold" } };
            make.Click += async (_, _) => await ImportTileset();
            detail = new StackPanel
            {
                Spacing = 12,
                Children =
                {
                    new TextBlock { Text = "New tileset", Classes = { "title" }, FontSize = 24 },
                    new TextBlock { Text = "A picture of your own tiles, 16 x 16 pixels each, side by side (its width and height multiples of 16), in any colours. Each tile then gets its type here; a project map takes the tileset in its properties and paints its tiles from the palette. A transparent pixel shows the area's backdrop colour.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                    make,
                },
            };
        }
        else detail = TilesetDetail(sets[_tilesetAt]);
        ListAndDetail("Tilesets", sets.Count == 1 ? "1 of your own" : $"{sets.Count} of your own", rows, _tilesetAt, k => { _tilesetAt = k; ShowTilesets(); }, detail);
    }

    private bool PictureGone(BookTileset t) => t.Surfaces == null && !File.Exists(_tilesetFile?.Invoke(t));

    private Control TilesetThumb(BookTileset t)
    {
        var tiles = MainWindow.CutTiles(_tilesetFile?.Invoke(t));
        if (tiles.Count == 0) return IconPic(Ui.Grid);
        var p = new Picture(16, 16);
        GameEngine.Blit(p, tiles[0], 0, 0);
        var img = new Image { Source = Bitmaps.From(p), Width = 32, Height = 32 };
        RenderOptions.SetBitmapInterpolationMode(img, Avalonia.Media.Imaging.BitmapInterpolationMode.None);
        return img;
    }

    private Control TilesetDetail(BookTileset t)
    {
        if (t.Surfaces != null) return new TextBlock { Text = $"{t.Name}: {t.Surfaces.Count} surface variants. Generated from local game data when the map opens, not stored as images.", TextWrapping = TextWrapping.Wrap };
        var tiles = MainWindow.CutTiles(_tilesetFile?.Invoke(t));
        int columns = 8;
        try { if (_tilesetFile?.Invoke(t) is { } f && File.Exists(f)) columns = Math.Max(1, Png.Read(f).W / 16); } catch (Exception) { }
        var name = new TextBox { Text = t.Name, Width = 300, MaxLength = 40, HorizontalAlignment = HorizontalAlignment.Left };
        name.LostFocus += (_, _) => { if (name.Text != t.Name && !string.IsNullOrWhiteSpace(name.Text)) { _renameTileset(t.Id, name.Text); Checkpoint(); ShowTilesets(); } };
        var offered = TileTypes.Offered.Select(v => (v, TileTypes.Of(v).Name)).GroupBy(x => x.Name).Select(g => g.First()).ToList();
        var give = new ComboBox { Width = 380, ItemsSource = offered.Select(o => o.Name).ToList(), SelectedIndex = Math.Max(0, offered.FindIndex(o => o.v == _typeToGive)) };
        give.SelectionChanged += (_, _) => { if (give.SelectedIndex >= 0) _typeToGive = offered[give.SelectedIndex].v; };
        var grid = new WrapPanel { Width = columns * 38, HorizontalAlignment = HorizontalAlignment.Left };
        for (int i = 0; i < tiles.Count; i++)
        {
            var p = new Picture(16, 16);
            GameEngine.Blit(p, tiles[i], 0, 0);
            var img = new Image { Source = Bitmaps.From(p), Width = 32, Height = 32 };
            RenderOptions.SetBitmapInterpolationMode(img, Avalonia.Media.Imaging.BitmapInterpolationMode.None);
            int type = t.Types != null && i < t.Types.Length ? t.Types[i] : 0;
            uint c = TileTypes.Of(type).Color;
            var b = new Button
            {
                Padding = new Thickness(0), Margin = new Thickness(1), Width = 36, Height = 36, Background = Brushes.Transparent,
                BorderThickness = new Thickness(2), BorderBrush = c == 0 ? Ui.Line : new SolidColorBrush(Color.FromArgb(255, (byte)(c >> 16), (byte)(c >> 8), (byte)c)),
                Content = img,
            };
            ToolTip.SetTip(b, $"Tile {i + 1}: {TileTypes.Of(type).Name} (a click gives it the type chosen above)");
            int k = i;
            b.Click += (_, _) => { _setTileType(t.Id, k, _typeToGive); Checkpoint(); ShowTilesets(); };
            grid.Children.Add(b);
        }
        var remove = new Button { Content = "Remove" };
        ToolTip.SetTip(remove, "Take this tileset away (the maps that have it keep their ground there; Undo brings it back)");
        remove.Click += (_, _) => { _removeTileset(t.Id); Checkpoint(); _tilesetAt = 0; ShowTilesets(); };
        var again = new Button { Content = "Re-import..." };
        ToolTip.SetTip(again, "Its picture taken again, from the PNG you have drawn further: its number, its tiles' types and the maps that have it stay");
        again.Click += async (_, _) => await ImportAgain(t);
        bool gone = PictureGone(t);
        if (gone) again.Classes.Add("gold");
        return new StackPanel
        {
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = t.Name, Classes = { "title" }, FontSize = 24 },
                new TextBlock { Text = gone ? "Its picture is missing: the maps show their ground in place of its tiles, in the game too. Re-import it from its PNG; its tiles' types are kept."
                    : $"{tiles.Count} tiles of 16 × 16. To draw with it on a map: open the map, tab Tiles, + Add tileset. It gets a tab of its own above the tiles.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { again, remove } },
                DetailCard("Its name", null, name),
                DetailCard("Its tiles and their types", "the border's colour: the type (as the map's Types view shows it); none: ground", new StackPanel { Spacing = 10, Children = { RowOf("Type to give", give), grid } }),
            },
        };
    }

    private async Task<string> ChoosePng()
    {
        if (TestTilesetPicture != null) return TestTilesetPicture;
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "A tileset (PNG of 16 x 16 tiles)", AllowMultiple = false, FileTypeFilter = new[] { new FilePickerFileType("PNG picture") { Patterns = new[] { "*.png" } } } });
        return files.Count == 0 ? null : files[0].TryGetLocalPath();
    }

    private async Task ImportTileset()
    {
        string path = await ChoosePng();
        if (path == null || _newTileset == null) return;
        string name = Path.GetFileNameWithoutExtension(path);
        // the same picture a second time: most often one drawn further, which its maps are to follow
        if ((_tilesets?.Invoke() ?? new()).LastOrDefault(t => t.Surfaces == null && string.Equals(t.Name, name, StringComparison.OrdinalIgnoreCase)) is { } same)
        {
            string text = $"There is a tileset named \"{name}\" already. Re-import it: its tiles' types and the maps that have it stay. Or make another one: no map has it yet.";
            int a = TestConfirm != null ? TestConfirm(text) ? 0 : 1 : await Dialogs.Ask(this, "The same tileset?", text, "Re-import it", "Make another one", "Cancel");
            if (a is < 0 or > 1) return;
            if (a == 0) { await TakeAgain(same, path); return; }
        }
        int id = _newTileset(path, name);
        if (id < 0) { await Confirm("Not a tileset", "This picture has no 16 x 16 tile: its width and height must be 16 pixels or more (multiples of 16).", "OK"); return; }
        Checkpoint();
        _tilesetAt = (_tilesets?.Invoke() ?? new()).FindIndex(x => x.Id == id);
        ShowTilesets();
    }

    private async Task ImportAgain(BookTileset t)
    {
        if (await ChoosePng() is { } path) await TakeAgain(t, path);
    }

    private async Task TakeAgain(BookTileset t, string path)
    {
        // Its tiles are counted row by row: another width gives other numbers to those already painted.
        var (was, rows) = TilesAcross(_tilesetFile?.Invoke(t));
        var (now, _) = TilesAcross(path);
        if (was > 0 && now > 0 && now != was && !(rows == 1 && now > was)
            && !await Confirm("Another width", $"This picture is {now} tile{(now > 1 ? "s" : "")} wide, the one before was {was}. Tiles are counted row by row: those already painted would show other tiles. Keep the same width, and draw the new ones below.", "Import it anyway")) return;
        if (_tilesetAgain?.Invoke(t.Id, path) is { } why) { await Confirm("Not imported", why, "OK"); return; }
        Checkpoint();
        _tilesetAt = (_tilesets?.Invoke() ?? new()).FindIndex(x => x.Id == t.Id);
        ShowTilesets();
    }

    private static (int Across, int Rows) TilesAcross(string png)
    {
        try { if (png != null && File.Exists(png)) { var (_, w, h) = Png.Read(png); return (w / 16, h / 16); } } catch (Exception) { }
        return (0, 0);
    }

    internal Task TestImportAgain(int id, string path) { TestTilesetPicture = path; return ImportAgain((_tilesets?.Invoke() ?? new()).First(t => t.Id == id)); }
    internal Task TestImportTileset(string path) { TestTilesetPicture = path; return ImportTileset(); }
}
