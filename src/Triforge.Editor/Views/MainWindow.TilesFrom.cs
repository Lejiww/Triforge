using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// Tiles of another game area on a map of the project's own: each keeps the picture that area gives it
/// (<see cref="BookMap.Keep"/>, a number of its own in the work; the book's <see cref="BookMap.Looks"/>; the game draws them
/// so, <c>Game.World.Tiles.SetLook</c>), whatever becomes of the map's look. They come from the palette, which has a tab for
/// each area added, and from a paste out of a map of another look (<see cref="GameEngine.TakeFrom"/>).
/// </summary>
public sealed partial class MainWindow
{
    private (int Area, int Look) _sourceOf = (-1, -1);
    private MapPicture _source;
    private int _sourceAsked;

    /// <summary>The game area whose tiles the palette shows.</summary>
    private int TilesFrom => _open != null && PaletteTab is var tab && tab.StartsWith("area:") ? int.Parse(tab[5..]) : LookArea;

    /// <summary>What the palette shows: the map's own look, or the area chosen (null: being drawn, the palette comes back with it).</summary>
    private MapPicture PaletteSource()
    {
        int area = TilesFrom & 0x7f, look = LookArea & 0x7f;
        if (!CanBorrowTiles || area == look) return _openPicture;
        if (_sourceOf != (area, look)) { _ = LoadSource(area, look); return null; }
        // (the map drawn again: it has its own pictures only)
        foreach (var (t, px) in _source.TilePictures) _openPicture.TilePictures.TryAdd(t, px);
        foreach (var (t, px) in _source.AnimTiles) _openPicture.AnimTiles.TryAdd(t, px);
        return _source;
    }

    private async Task LoadSource(int area, int look)
    {
        int asked = ++_sourceAsked;
        try
        {
            var drawn = await GameEngine.PaletteFrom(area, look);
            if (asked != _sourceAsked) return;
            (_source, _sourceOf) = (drawn, (area, look));
        }
        catch (Exception e) { _state.Text = "These tiles could not be drawn: " + e.Message; return; }
        if (_open == null || _openPicture == null) return;
        BuildPalette();
        if (UpperPainting) ShowUpperView();
    }

    /// <summary>The palette shows another area's tiles; the map stays as it is.</summary>
    internal void ShowTilesFrom(int area)
    {
        if (!CanBorrowTiles) return;
        PaletteTab = (area & 0x7f) == (LookArea & 0x7f) ? LookTab : "area:" + (area & 0x7f);
        BuildPalette();
    }

    /// <summary>The head of another area's tiles on a project map: what becomes of them, and the map's look changed to theirs.</summary>
    private void AddTilesFrom(BookMap m)
    {
        int from = TilesFrom & 0x7f, look = m.Look & 0x7f;
        if (from == look) return;
        var whole = new Button { Content = "Give the whole map this look", HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(8, 2, 8, 6) };
        whole.Click += (_, _) => ChangeField(m.Id, m.Name, m.Folder, m.Width, m.Height, from, m.Music, m.Weather);
        ToolTip.SetTip(whole, $"The map's own tiles, colours and water become those of {MapCatalog.AreaName(from)} (now: {MapCatalog.AreaName(look)}). What was taken from other areas stays as it is.");
        _paletteHost.Children.Add(new TextBlock { Text = $"These keep their own look on this map, whose look is {MapCatalog.AreaName(look)}.", TextWrapping = TextWrapping.Wrap, Foreground = Ui.Muted, FontSize = 12, Margin = new Thickness(8, 0, 8, 2) });
        StampOption(whole);
    }

    /// <summary>Tiles copied on a map (its look, its own tileset) as the map open takes them; -1: one it cannot show.</summary>
    private async Task<int[,]> Taken(int[,] tiles, int from, int tileset)
    {
        bool mine = _open.Kind == MapKind.Field;
        var to = mine ? _project.Map(_open.Id) : null;
        int look = LookArea & 0x7f;
        var distinct = tiles.Cast<int>().Distinct().ToList();
        var taken = distinct.ToDictionary(t => t, t => t is >= BookMap.OwnBase and < BookMap.KeptBase ? OwnOn(to, t, tileset) : BookMap.GameTile(t));
        if (mine || _open.Kind == MapKind.Area && _open.Id < 128)
        {
            var (numbers, drawn) = await GameEngine.Run(() =>
            {
                var n = distinct.Where(t => t is >= 0 and (< BookMap.OwnBase or >= BookMap.KeptBase))
                    .ToDictionary(t => t, t => GameEngine.TakeFrom(t >= BookMap.KeptBase ? BookMap.KeptLook(t) : from, look, BookMap.GameTile(t)));
                return (n, GameEngine.PicturesOf(n.Values, look));
            });
            foreach (var (t, n) in numbers) taken[t] = n;
            AddPictures(drawn);
        }
        var r = new int[tiles.GetLength(0), tiles.GetLength(1)];
        for (int y = 0; y < r.GetLength(0); y++) for (int x = 0; x < r.GetLength(1); x++) r[y, x] = taken[tiles[y, x]];
        return r;
    }

    private void AddPictures(MapPicture drawn)
    {
        foreach (var (t, px) in drawn.TilePictures) _openPicture.TilePictures.TryAdd(t, px);
        foreach (var (t, px) in drawn.AnimTiles) _openPicture.AnimTiles.TryAdd(t, px);
    }

    /// <summary>A tile's picture on the map open (one from another map, not used here yet: drawn now).</summary>
    private uint[] PictureOf(int tile)
    {
        if (!_openPicture.TilePictures.TryGetValue(tile, out var px) && tile is >= 0 and (< BookMap.OwnBase or >= BookMap.KeptBase))
        {
            int look = LookArea;
            AddPictures(GameEngine.RunFirst(() => GameEngine.PicturesOf(new[] { tile }, look)).GetAwaiter().GetResult());
            _openPicture.TilePictures.TryGetValue(tile, out px);
        }
        return px;
    }

    // ---- the self test's hands
    internal void TestChooseTiles(PixelRect r) { _selEvents.Clear(); _selItems.Clear(); _selTiles = r; }
    internal int TestTilesFrom => TilesFrom;
    internal bool SourceReady => _open != null && ((TilesFrom ^ LookArea) & 0x7f) == 0 || _sourceOf == (TilesFrom & 0x7f, LookArea & 0x7f);
}
