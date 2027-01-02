using Triforge.Api;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// The overworld's tiles themselves (the plan's phase 4): what Link meets on each one, seen and changed (the view "Tile
/// types": each 8 x 8 square coloured by its type; a click chooses a tile, the Edit tab sets its squares' types - the
/// game keeps a type for each square of graphics, so every tile drawn with it changes, said there), new tiles made of
/// four squares (the palette's "Made here"), and the game's animated tiles (water) moving on the map as in the game.
/// </summary>
public sealed partial class MainWindow
{
    private OverworldTiles _tiles;
    private bool _typesView;
    private PixelPoint? _typeCell;
    private IImage _areaOverlay;   // the area's view over the map (the mirror's places, the tiles' types)

    /// <summary>The picture over an area's map now (its view's), else none.</summary>
    private IImage AreaOverlay => _mirrorView || _typesView ? _areaOverlay : null;

    // ---------------------------------------------------------------- the view "Tile types"

    private void SetTypesView(bool on)
    {
        if (!on)
        {
            _typesView = false; _typeCell = null; _areaOverlay = null; _map.Overlay = null; _map.Boxes = _areaBoxes = null;
            ShowLayers();
            if (_tab == SideTab.Edit) BuildEditPanel();
            _state.Text = "";
            return;
        }
        if (!OpenPaints || _openPicture == null) return;
        if (_mirrorView) { _mirrorView = false; _mirrorBonks = null; }
        _typesView = true;
        ShowTypes();
        ShowLayers();
        _state.Text = "What Link meets on each square of the map; a click chooses a tile: its squares' types in Edit (C to hide).";
    }

    /// <summary>The types' colours over the map (the tiles painted now).</summary>
    private void ShowTypes()
    {
        if (!_typesView || !OpenPaints) return;
        var t = Painted;
        int h = t.GetLength(0), w = t.GetLength(1);
        var p = new Picture(w * 16, h * 16);
        for (int ty = 0; ty < h; ty++)
            for (int tx = 0; tx < w; tx++)
            {
                var types = _tiles.Types(t[ty, tx]);
                for (int q = 0; q < 4; q++)
                {
                    uint c = TileTypes.Of(types[q]).Color;
                    if (c == 0) continue;
                    int x0 = tx * 16 + (q & 1) * 8, y0 = ty * 16 + (q >> 1) * 8;
                    for (int y = 0; y < 8; y++)
                        for (int x = 0; x < 8; x++)
                        {
                            int i = ((y0 + y) * p.Width + x0 + x) * 4;
                            double edge = x == 0 || y == 0 ? 0.75 : 1;
                            p.Bgra[i] = (byte)((c & 0xff) * edge); p.Bgra[i + 1] = (byte)((c >> 8 & 0xff) * edge); p.Bgra[i + 2] = (byte)((c >> 16 & 0xff) * edge); p.Bgra[i + 3] = (byte)(c >> 24);
                        }
                }
            }
        _map.Overlay = _areaOverlay = Bitmaps.From(p);
        _map.Boxes = _areaBoxes = _typeCell is { } cell ? new List<PixelGrid.Box> { new(cell.X * 16, cell.Y * 16, 16, 16, Color.Parse("#f2c17d"), true) } : null;
    }

    /// <summary>The kinds the area's squares are, for the view's legend.</summary>
    private List<TileTypes.Kind> KindsHere()
    {
        var t = Painted;
        var seen = new HashSet<string>();
        var r = new List<TileTypes.Kind>();
        foreach (int tile in t.Cast<int>().Distinct())
            foreach (int ty in _tiles.Types(tile))
            {
                var k = TileTypes.Of(ty);
                if (k.Color != 0 && seen.Add(k.Name)) r.Add(k);
            }
        return r;
    }

    private Control TypesLegend()
    {
        var legend = new StackPanel { Spacing = 2, Margin = new Thickness(6, 6, 6, 2) };
        legend.Children.Add(new TextBlock { Text = "What Link meets", FontWeight = FontWeight.Bold, FontSize = 12 });
        foreach (var k in KindsHere())
            legend.Children.Add(new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 6,
                Children =
                {
                    new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(3), Background = new SolidColorBrush(Color.FromUInt32(0xff000000 | k.Color & 0xffffff)), VerticalAlignment = VerticalAlignment.Center },
                    new TextBlock { Text = k.Name, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, MaxWidth = kLayersWidth - 40 },
                },
            });
        return legend;
    }

    /// <summary>A tile chosen in the view (its card in Edit).</summary>
    private void ChooseTypeCell(PixelPoint c)
    {
        var t = Painted;
        if (c.X < 0 || c.Y < 0 || c.X >= t.GetLength(1) || c.Y >= t.GetLength(0)) return;
        _typeCell = c;
        ShowTypes();
        RevealChoice(c);
    }

    /// <summary>The Edit tab in the view: the tile chosen, its four squares and their types.</summary>
    private void TileCard()
    {
        _editHost.Children.Clear();
        _editHost.Children.Add(Head("Tile"));
        if (_typeCell is not { } c) { _editHost.Children.Add(Empty("Nothing chosen.\nClick a tile of the map: what Link meets on its four squares, here.")); return; }
        int shown = Painted[c.Y, c.X], tile = BookMap.GameTile(shown);   // (one taken from another area: the game's tile)
        var pic = new Image { Width = 96, Height = 96, Stretch = Stretch.Fill };
        RenderOptions.SetBitmapInterpolationMode(pic, BitmapInterpolationMode.None);
        if (_openPicture.TilePictures.TryGetValue(shown, out var px)) { var p = new Picture(16, 16); GameEngine.Blit(p, px, 0, 0); pic.Source = Bitmaps.From(p); }
        _editHost.Children.Add(new Border
        {
            Classes = { "card" },
            Child = new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 12,
                Children =
                {
                    new Border { CornerRadius = new CornerRadius(8), ClipToBounds = true, Child = pic },
                    new StackPanel
                    {
                        VerticalAlignment = VerticalAlignment.Center, Spacing = 2,
                        Children =
                        {
                            new TextBlock { Text = tile >= BookMap.OwnBase ? "A tile of your tileset" : tile >= _tiles.GameCount ? "A tile made here" : "A tile of the game", Classes = { "title" }, FontSize = 15 },
                            new TextBlock { Text = $"At {c.X}, {c.Y}" + (shown != tile ? $", as in {MapCatalog.AreaName(BookMap.KeptLook(shown))}" : ""), Foreground = Ui.Muted, FontSize = 12.5, TextWrapping = TextWrapping.Wrap },
                        },
                    },
                },
            },
        });
        if (tile >= BookMap.OwnBase) { OwnTileCard(tile - BookMap.OwnBase); return; }
        string[] where = { "Top left", "Top right", "Bottom left", "Bottom right" };
        for (int q = 0; q < 4; q++)
        {
            int g = _tiles.Square(tile, q) & 0x1ff, now = _tiles.TypeOf(g);
            var choices = TileTypes.Offered.ToList();
            if (!choices.Contains(now)) choices.Insert(0, now);
            var box = Combo(choices.Select(TileTypes.Name), choices.IndexOf(now));
            box.SelectionChanged += (_, _) =>
            {
                if (box.SelectedIndex < 0 || choices[box.SelectedIndex] == _tiles.TypeOf(g)) return;
                SetSquareType(g, choices[box.SelectedIndex]);
            };
            int users = _tiles.TilesWith(g);
            ToolTip.SetTip(box, users > 1 ? $"The game keeps one type for this square's graphics: the {users} tiles drawn with it change too." : "Only this tile is drawn with this square.");
            _editHost.Children.Add(Rows((where[q], box)));
        }
        _editHost.Children.Add(Muted("A square's type is its graphics' own: every tile drawn with the same square changes with it (its tooltip says how many)."));
        var paint = new Button { Content = "Paint with it", Margin = new Thickness(0, 6, 6, 0) };
        paint.Click += (_, _) => { SetBrush(new[,] { { shown } }); SetTool(PaintTool.Pencil); _state.Text = "The pencil paints this tile."; };
        var make = new Button { Content = "New tile from 4 squares...", Margin = new Thickness(0, 6, 0, 0) };
        make.Click += async (_, _) => await NewTile(Enumerable.Range(0, 4).Select(q => _tiles.Square(tile, q)).ToArray());
        _editHost.Children.Add(new WrapPanel { Children = { paint, make } });
    }

    // a tile of the map's own tileset: one type for the whole tile, as in Database, Tilesets (a brush's own surface: made by it)
    private void OwnTileCard(int n)
    {
        int all = n;   // (its number on the map; n from here on: its place in its tileset)
        var (set, first) = _project.TilesetsOf(_project.Map(_open.Id)).FirstOrDefault(s => n >= s.First && n - s.First < (s.Set.Types?.Length ?? 0));
        int id = set?.Id ?? 0;
        n -= first;
        if (set is not { Surfaces: null, Types: { } types })
        {
            n = all;
            _editHost.Children.Add(Muted($"{string.Join(", ", _tiles.Types(BookMap.OwnBase + n).Distinct().Select(TileTypes.Name))}. The brush that painted this tile chose it."));
            return;
        }
        var choices = TileTypes.Offered.ToList();
        if (!choices.Contains(types[n])) choices.Insert(0, types[n]);
        var box = Combo(choices.Select(TileTypes.Name), choices.IndexOf(types[n]));
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedIndex < 0 || choices[box.SelectedIndex] == types[n]) return;
            var step = Begin("A tile's type", new[] { "world" });
            SetTilesetType(id, n, choices[box.SelectedIndex]);
            End(step);
            Changed();
            ShowTypes();
            ShowLayers();
            _state.Text = $"Now: {TileTypes.Of(types[n]).Name}. Undo: Ctrl+Z.";
        };
        _editHost.Children.Add(Rows(("Link meets", box)));
        _editHost.Children.Add(Muted("Every map with this tileset has it so."));
    }

    /// <summary>A square's graphics given another type: one step (every tile drawn with it changes).</summary>
    private void SetSquareType(int graphics, int type)
    {
        var step = Begin("A tile's type", new[] { "tileset" });
        _tiles.SetType(graphics, type);
        End(step);
        Changed();
        ShowTypes();
        ShowLayers();
        _state.Text = $"Now: {TileTypes.Of(type).Name}. Undo: Ctrl+Z.";
    }

    // ---------------------------------------------------------------- new tiles

    /// <summary>The window to make a tile of four squares (from <paramref name="start"/>); made: in the palette, the pencil's.</summary>
    private async Task NewTile(ushort[] start)
    {
        if (VanillaOnly) { _state.Text = "New tiles can be made with Allowed set to All tiles (at the top)."; return; }
        if (!OpenPaints || !CanPaint) return;
        var (squares, colors) = await GameEngine.Squares(LookArea);
        var w = new NewTileWindow(squares, colors, start);
        _newTileWindow = w;
        await w.ShowDialog(this);
        _newTileWindow = null;
        if (w.Result != null) await MakeTile(w.Result);
    }

    private NewTileWindow _newTileWindow;

    /// <summary>A tile of four squares made (the same as one there: that one), the palette drawn again with it, the pencil's.</summary>
    private async Task<int> MakeTile(ushort[] words)
    {
        if (VanillaOnly) { _state.Text = "New tiles can be made with Allowed set to All tiles (at the top)."; return -1; }
        int before = _tiles.Count;
        var step = Begin("A new tile", new[] { "tileset" });
        int id;
        try { id = _tiles.Add(words); }
        catch (TableFullException e) { _state.Text = e.Message; return -1; }
        End(step);
        if (_tiles.Count != before) await Redraw();   // (End gave the engine the tiles)
        SetBrush(new[,] { { id } });
        SetTool(PaintTool.Pencil);
        _state.Text = _tiles.Count != before ? "New tile made: in the palette (Made here), the pencil paints it. Undo: Ctrl+Z." : "That tile is there already: the pencil paints it.";
        return id;
    }

    // the open area drawn again (its palette with the tiles made)
    private async Task Redraw()
    {
        if (_open == null) return;
        var offset = _mapScroll.Offset;
        _drawn.Remove((_open.Kind, _open.Id));
        await Open(_open);
        _mapScroll.Offset = offset;
    }

    // ---------------------------------------------------------------- animated tiles

    private readonly DispatcherTimer _animTimer = new() { Interval = TimeSpan.FromMilliseconds(150) };   // (the game: every 9 frames)
    private IImage[] _animFrames;
    private bool _animDirty;
    private int _animAt;

    private void StartAnim()
    {
        _animTimer.Tick -= AnimTick;
        _animTimer.Tick += AnimTick;
        _animTimer.Start();
    }

    private void AnimTick(object sender, EventArgs e)
    {
        TickShores();
        if (_animDirty) BuildAnim();
        _animAt = (_animAt + 1) % 3;
        var f = _animFrames;
        _map.Anim = f == null || _animAt == 0 ? null : f[_animAt - 1];
    }

    /// <summary>The animated tiles of the open area at the game's 2nd and 3rd frames (none: no animation).</summary>
    private void BuildAnim()
    {
        _animDirty = false;
        _animFrames = null;
        if (!OpenPaints || _openPicture == null || _openPicture.AnimTiles.Count == 0) { _map.Anim = null; return; }
        var t = Painted;
        int h = t.GetLength(0), w = t.GetLength(1);
        Picture f1 = null, f2 = null;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (!_openPicture.AnimTiles.TryGetValue(t[y, x], out var fr)) continue;
                f1 ??= new Picture(w * 16, h * 16); f2 ??= new Picture(w * 16, h * 16);
                GameEngine.Blit(f1, fr[0], x * 16, y * 16);
                GameEngine.Blit(f2, fr[1], x * 16, y * 16);
            }
        _animFrames = f1 == null ? null : new IImage[] { Bitmaps.From(f1), Bitmaps.From(f2) };
        if (_animFrames == null) _map.Anim = null;
    }

    // ---- the self test's hands
    internal OverworldTiles TilesModel => _tiles;
    internal Avalonia.Media.Imaging.Bitmap TypesOverlay => _areaOverlay as Avalonia.Media.Imaging.Bitmap;
    internal void TestTypesView(bool on) => SetTypesView(on);
    internal int TestTypesAt(int x, int y) => _tiles.Types(Painted[y, x])[0];
    internal bool TypesOn => _typesView;
    internal void TestChooseTypeCell(PixelPoint c) => ChooseTypeCell(c);
    internal void TestSetSquareType(int graphics, int type) => SetSquareType(graphics, type);
    internal Task<int> TestMakeTile(ushort[] words) => MakeTile(words);
    internal int AnimatedCells() { var t = Painted; return _openPicture == null ? 0 : t.Cast<int>().Count(x => _openPicture.AnimTiles.ContainsKey(x)); }
    internal bool AnimDiffers() { BuildAnim(); return _animFrames != null; }
    internal IReadOnlyList<int> PaletteMade => _openPicture?.Sections.FirstOrDefault(s => s.Name == "Made here")?.Tiles ?? new List<int>();
    internal Task TestOpenNewTile(ushort[] start) => NewTile(start);
    internal NewTileWindow TileWindow => _newTileWindow;
    internal int BrushTile => _brush[0, 0];
}
