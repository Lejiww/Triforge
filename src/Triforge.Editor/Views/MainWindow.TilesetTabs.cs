using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// The tabs above the tiles: one for each tileset of the map open (the game's tiles in its look, those of the game areas added,
/// the project's own pictures), the tiles used last, and "+ Add tileset". The own tilesets are the map's (<see cref="BookMap.Tileset"/>,
/// <see cref="BookMap.MoreTilesets"/>); the game areas added only say which tabs the palette has: their tiles on the map keep
/// their look by themselves (<see cref="BookMap.Keep"/>).
/// </summary>
public sealed partial class MainWindow
{
    private sealed record TilesetTab(string Key, string Name, string Tip, Action Remove = null, bool Mine = false);

    private const string LookTab = "look", RecentTab = "recent";
    private readonly WrapPanel _tilesetTabs = new() { Name = "TilesetTabs", ItemSpacing = 4, LineSpacing = 4, Margin = new Thickness(8, 2, 8, 5) };
    private readonly Dictionary<(MapKind, int), string> _paletteTabs = new();

    private bool CanBorrowTiles => _open?.Kind == MapKind.Field || _open?.Kind == MapKind.Area && _open.Id < 0x80;

    /// <summary>The tab shown ("look", "area:N", "set:N", "recent").</summary>
    private string PaletteTab
    {
        get
        {
            if (_open == null) return LookTab;
            var tabs = TilesetTabsNow();
            if (_paletteTabs.TryGetValue((_open.Kind, _open.Id), out string tab) && tabs.Any(t => t.Key == tab)) return tab;
            // (a map with a tileset of its own opens with it)
            return tabs.FirstOrDefault(t => t.Mine)?.Key ?? LookTab;
        }
        set { if (_open != null) _paletteTabs[(_open.Kind, _open.Id)] = value; }
    }

    // an undo took back the tab shown: the map's first one again
    private void DropLooseTab()
    {
        if (_open != null && _paletteTabs.TryGetValue((_open.Kind, _open.Id), out string tab) && tab.StartsWith("area:") && !AreasAdded().Contains(int.Parse(tab[5..])))
            _paletteTabs.Remove((_open.Kind, _open.Id));
    }

    private List<int> AreasAdded(bool create = false)
    {
        if (_open?.Kind == MapKind.Field && _project.Map(_open.Id) is { } m) return create ? m.MoreAreas ??= new() : m.MoreAreas ?? new();
        if (_open?.Kind != MapKind.Area) return new();
        if (create) (_project.AreaPalettes ??= new()).TryAdd(_open.Id, new());
        return _project.AreaPalettes?.GetValueOrDefault(_open.Id) ?? new();
    }

    private List<TilesetTab> TilesetTabsNow()
    {
        var tabs = new List<TilesetTab>();
        int look = LookArea & 0x7f;
        tabs.Add(new(LookTab, LookArea < 0x80 ? MapCatalog.AreaName(look) : "The game's tiles", "The game's tiles and objects in this map's own look"));
        if (CanBorrowTiles)
        {
            var areas = AreasAdded().ToList();
            if (_paletteTabs.TryGetValue((_open.Kind, _open.Id), out string shown) && shown.StartsWith("area:") && int.Parse(shown[5..]) is var a && !areas.Contains(a)) areas.Add(a);
            foreach (int area in areas.Where(x => x != look))
                tabs.Add(new("area:" + area, MapCatalog.AreaName(area), $"The game's tiles and objects of {MapCatalog.AreaName(area)}. On this map they look as they do there.", () => RemoveArea(area)));
        }
        if (_open.Kind == MapKind.Field && !VanillaOnly)
        {
            var sets = _project.TilesetsOf(_project.Map(_open.Id)).ToList();
            foreach (var (set, _) in sets.Where(s => OriginOf(s.Set) != null))
                tabs.Add(new("set:" + set.From, NameOf(OriginOf(set)), $"Your own tileset: {set.FromCount:n0} tiles", Mine: true));
            foreach (var (set, _) in sets.Where(s => IsPicked(s.Set)))
                tabs.Add(new("set:" + set.Id, NameOf(set), $"Your own tileset: {set.Types?.Length ?? 0:n0} tiles", () => TakeTilesetOff(set.Id), Mine: true));
            foreach (var (set, _) in sets.Where(s => !IsPicked(s.Set) && (OriginOf(s.Set) == null || s.Set.Types?.Length > s.Set.FromCount)))
                tabs.Add(new("set:" + set.Id, "Blended ground", "The tiles the brushes of Terrain made on this map, to use again"));
        }
        tabs.Add(new(RecentTab, "Recent", "The tiles and stamps you drew with last on this map"));
        return tabs;
    }

    private static string NameOf(BookTileset set) => string.IsNullOrWhiteSpace(set.Name) ? $"Tileset {set.Id}" : set.Name;

    /// <summary>The row of tabs made again (none where there are no tiles to choose: rooms, events).</summary>
    private void ShowTilesetTabs(bool shown)
    {
        _tilesetTabs.Children.Clear();
        _tilesetTabs.IsVisible = shown;
        if (_tilesetTabs.Parent == null && _paletteDim?.Parent is DockPanel panel) panel.Children.Insert(panel.Children.IndexOf(_paletteDim), Docked(_tilesetTabs, Dock.Top));
        if (!shown) return;
        string now = PaletteTab;
        foreach (var tab in TilesetTabsNow())
        {
            bool on = tab.Key == now;
            Control name = new TextBlock { Text = tab.Name, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 190, VerticalAlignment = VerticalAlignment.Center };
            if (on && tab.Remove != null)
            {
                var off = new Button { Content = "✕", Name = "RemoveTileset", Classes = { "flat" }, FontSize = 10, Padding = new Thickness(4, 0), MinHeight = 16, MinWidth = 0, Background = Brushes.Transparent, VerticalAlignment = VerticalAlignment.Center };
                ToolTip.SetTip(off, tab.Key.StartsWith("set:") ? "Take this tileset off the map. It stays in the project." : "Close this tab. What you drew with its tiles stays.");
                off.Click += (_, e) => { e.Handled = true; tab.Remove(); };
                name = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Children = { name, off } };
            }
            var b = new ToggleButton { Content = name, IsChecked = on, Tag = tab.Key, Classes = { "pill" }, FontSize = 12, MinHeight = 26, Padding = new Thickness(10, 3) };
            ToolTip.SetTip(b, tab.Tip);
            b.Click += (_, _) => { PaletteTab = tab.Key; BuildPalette(); };
            _tilesetTabs.Children.Add(b);
        }
        if (!CanBorrowTiles) return;
        var add = new Button { Name = "AddTileset", Content = "+ Add tileset", Classes = { "pill" }, FontSize = 12, MinHeight = 26, Padding = new Thickness(10, 3) };
        ToolTip.SetTip(add, "More tiles for this map: another area of the game, or a picture of your own (PNG). Each tileset gets a tab here.");
        add.Click += (_, _) => _ = AddTilesetWindow();
        _tilesetTabs.Children.Add(add);
    }

    /// <summary>An own tileset as its picture shows it, as wide as the picture.</summary>
    private void AddSetPart(int id)
    {
        if (_openPicture.Sections.FirstOrDefault(s => s.Set == id) is not { } sec) { _paletteHost.Children.Add(Muted("Drawing the tileset...")); return; }
        var set = _project.Tileset(id);
        int columns = IsPicked(set) && SheetColumns(TilesetFile(set)) is int wide and > 0 ? wide : 16;
        var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        bar.Children.Add(new TextBlock { Text = $"{sec.Tiles.Count:n0} tiles", Foreground = Ui.Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
        if (IsPicked(set))
        {
            var types = new Button { Name = "TilesetTypes", Content = "Walls and water…", FontSize = 12, MinHeight = 24, Padding = new Thickness(8, 2) };
            ToolTip.SetTip(types, "What each tile is for Link: ground, wall, deep water, grass… (Database › Tilesets). Here you also import the picture again after you drew on it.");
            types.Click += (_, _) => _ = EditDatabase("Tilesets", 0);
            bar.Children.Add(types);
        }
        AddChipPart(IsPicked(set) ? sec.Name : "Blended ground", sec.Tiles.ToArray(), columns, bar);
    }

    // how many tiles a picture is wide (0: it cannot be read); a PNG says it at its start
    private static int SheetColumns(string file)
    {
        if (file == null || !File.Exists(file)) return 0;
        using var s = File.OpenRead(file);
        var b = new byte[24];
        return s.Read(b) == 24 && b[1] == 'P' && b[2] == 'N' && b[3] == 'G' ? (b[16] << 24 | b[17] << 16 | b[18] << 8 | b[19]) / 16 : 0;
    }

    // the sections of a tileset the map has got since it was drawn (a paste brings them)
    private void PaletteTilesets()
    {
        if (_open?.Kind != MapKind.Field || OwnOf(_open.Id) is not { } own) return;
        int at = 0;
        foreach (var part in own.Parts)
        {
            if (!_openPicture.Sections.Any(s => s.Set == part.Id))
                _openPicture.Sections.Insert(Math.Min(at, _openPicture.Sections.Count), new TileSection("Tileset " + part.Name, Enumerable.Range(BookMap.OwnBase + part.First, part.Count).ToList()) { Set = part.Id });
            at++;
        }
        BuildPalette();
    }

    // ---------------------------------------------------------------- the tiles used last

    private readonly Dictionary<(MapKind, int), List<int[,]>> _recentTiles = new();
    private const int kRecentTiles = 32;

    // what a stroke draws with (a tile, a stamp), the newest first
    private void RememberTiles()
    {
        if (_open == null || !OpenPaints || _tool == PaintTool.Eraser || _brush.Length > 1024 || !_brush.Cast<int>().Any(t => t >= 0)) return;
        if (!_recentTiles.TryGetValue((_open.Kind, _open.Id), out var list)) _recentTiles[(_open.Kind, _open.Id)] = list = new();
        list.RemoveAll(b => b.GetLength(0) == _brush.GetLength(0) && b.Cast<int>().SequenceEqual(_brush.Cast<int>()));
        list.Insert(0, (int[,])_brush.Clone());
        if (list.Count > kRecentTiles) list.RemoveAt(list.Count - 1);
    }

    private void AddRecentTiles()
    {
        var list = (_recentTiles.GetValueOrDefault((_open.Kind, _open.Id)) ?? new()).Where(AllowedBrush).ToList();
        if (list.Count == 0) { _paletteHost.Children.Add(Muted("The tiles and stamps you draw with on this map are kept here.")); return; }
        var wrap = new WrapPanel { Name = "RecentTiles", Margin = new Thickness(8, 4, 2, 4) };
        foreach (var brush in list)
        {
            int h = brush.GetLength(0), w = brush.GetLength(1);
            var pic = new Picture(w * 16, h * 16);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (brush[y, x] >= 0) GameEngine.BlitClear(pic, PictureOf(brush[y, x]), x * 16, y * 16);
            bool on = _brush.GetLength(0) == h && _brush.Cast<int>().SequenceEqual(brush.Cast<int>());
            wrap.Children.Add(Tile(Fitted(Bitmaps.From(pic), w * 16, h * 16), w * h == 1 ? "1 tile" : $"Stamp of {w} × {h} tiles", () =>
            {
                ClearChoice();
                _placing = null;
                SetBrush((int[,])brush.Clone());
                if (_tool is PaintTool.Select or PaintTool.Eraser) SetTool(PaintTool.Pencil);
                UpdateBrushHint();
            }, on));
        }
        if (StampAssetPalette) { wrap.Width = 900; _paletteHost.Children.Add(new ScrollViewer { Width = 920, Content = wrap, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled }); }
        else _paletteHost.Children.Add(wrap);
    }

    // ---------------------------------------------------------------- game areas

    /// <summary>A game area's tiles given a tab on the map open: one step.</summary>
    internal void AddArea(int area)
    {
        area &= 0x7f;
        if (!CanBorrowTiles) return;
        if (area != (LookArea & 0x7f) && !AreasAdded().Contains(area))
        {
            var step = Begin($"Add the tiles of {MapCatalog.AreaName(area)}", new[] { "world" }, session: false);
            AreasAdded(create: true).Add(area);
            End(step);
        }
        ShowTilesFrom(area);
        _state.Text = $"The tiles of {MapCatalog.AreaName(area)} can be used on this map now. Choose one and draw.";
    }

    private void RemoveArea(int area)
    {
        if (AreasAdded().Contains(area))
        {
            var step = Begin($"Close the tab {MapCatalog.AreaName(area)}", new[] { "world" }, session: false);
            AreasAdded().Remove(area);
            if (_open.Kind == MapKind.Field && _project.Map(_open.Id) is { MoreAreas.Count: 0 } m) m.MoreAreas = null;
            if (_open.Kind == MapKind.Area && AreasAdded().Count == 0) { _project.AreaPalettes?.Remove(_open.Id); if (_project.AreaPalettes?.Count == 0) _project.AreaPalettes = null; }
            End(step);
        }
        PaletteTab = LookTab;
        BuildPalette();
    }

    // ---------------------------------------------------------------- the window "Add a tileset"

    internal Window TilesetWindowShown { get; private set; }
    internal string TestTilesetPath;

    internal async Task AddTilesetWindow()
    {
        if (!CanBorrowTiles || TilesetWindowShown != null) return;
        bool mine = _open.Kind == MapKind.Field;
        var node = _open;
        var w = new Window { Title = "Add a tileset", Width = 760, Height = 640, MinWidth = 520, MinHeight = 400, WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false, Background = Ui.Bg };
        TilesetWindowShown = w;
        Action chosen = null;
        void Choose(Action a) { chosen = a; w.Close(); }
        var form = new StackPanel { Spacing = 6, Margin = new Thickness(0, 0, 12, 0) };

        // a picture of one's own
        if (mine)
        {
            var message = new TextBlock { Foreground = Ui.Bad, TextWrapping = TextWrapping.Wrap, IsVisible = false };
            var file = new Button { Name = "TilesetPicture", Content = "Choose a PNG picture…", IsEnabled = !VanillaOnly };
            file.Click += async (_, _) =>
            {
                string path = TestTilesetPath;
                if (path == null)
                {
                    var files = await w.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "A tileset (PNG of 16 × 16 tiles)", AllowMultiple = false, FileTypeFilter = new[] { new FilePickerFileType("PNG picture") { Patterns = new[] { "*.png" } } } });
                    path = files.Count == 0 ? null : files[0].TryGetLocalPath();
                }
                if (path == null) return;
                if (CutTiles(path).Count == 0) { message.Text = "This picture has no 16 × 16 tile: its width and height must be 16 pixels or more (multiples of 16)."; message.IsVisible = true; return; }
                Choose(() => AddPicture(path));
            };
            form.Children.Add(Head("Your own picture"));
            form.Children.Add(Muted(VanillaOnly ? "Not with Allowed set to Vanilla or Vanilla+. Set it to All tiles at the top first."
                : "A PNG with tiles of 16 × 16 pixels side by side, in any colors, from any program."));
            form.Children.Add(file);
            form.Children.Add(message);
            var others = (_project.Tilesets ?? new()).Where(t => IsPicked(t) && !HasTileset(_project.Map(node.Id), t.Id) && !(_project.Tileset(_project.Map(node.Id).Tileset) is { } main && OriginOf(main) == t)).ToList();
            if (others.Count > 0 && !VanillaOnly)
            {
                form.Children.Add(Head("Tilesets of this project"));
                var cards = new WrapPanel { Name = "ProjectTilesets" };
                foreach (var set in others)
                {
                    var img = SmallPicture();
                    try { if (TilesetFile(set) is { } png && File.Exists(png)) img.Source = new Bitmap(png); } catch (Exception) { }
                    cards.Children.Add(Card(img, NameOf(set), $"{set.Types?.Length ?? 0:n0} tiles", "set:" + set.Id, () => GiveTileset(set.Id)));
                }
                form.Children.Add(cards);
            }
        }

        // the game's: one card for the areas that have the same tiles
        var have = AreasAdded().Append(LookArea & 0x7f).ToHashSet();
        var looks = await GameEngine.Run(() => Enumerable.Range(0, 0x80).GroupBy(a => Triforge.Api.Game.World.Overworld.GameAreaLook((Triforge.Api.AreaId)a)).Select(g => g.ToList()).ToList());
        var find = new TextBox { Name = "FindTileset", PlaceholderText = "Find a place of the game…", Classes = { "search" }, Width = 300, HorizontalAlignment = HorizontalAlignment.Left };
        var areas = new WrapPanel { Name = "GameTilesets" };
        void Fill()
        {
            areas.Children.Clear();
            string words = (find.Text ?? "").Trim();
            foreach (var group in looks)
            {
                var named = group.Where(a => Matches(MapCatalog.AreaName(a), words)).ToList();
                if (named.Count == 0) continue;
                int a = named.FirstOrDefault(x => kLookCards.Contains(x), named[0]);
                bool there = have.Contains(a);
                var img = SmallPicture();
                Thumb(Find(Maps, MapKind.Area, a) ?? new MapNode { Name = MapCatalog.AreaName(a), Kind = MapKind.Area, Id = a }, img);
                var card = Card(img, MapCatalog.AreaName(a), there ? "on this map" : group.Count > 1 ? $"+ {group.Count - 1} more" : "", "area:" + a, () => AddArea(a));
                card.IsEnabled = !there;
                if (group.Count > 1) ToolTip.SetTip(card, "These places have the same tiles: " + string.Join(", ", group.Select(MapCatalog.AreaName).Distinct().Take(24)));
                areas.Children.Add(card);
            }
            if (areas.Children.Count == 0) areas.Children.Add(Muted($"No place called \"{words}\"."));
        }
        find.TextChanged += (_, _) => Fill();
        form.Children.Add(Head("Tiles of the game"));
        form.Children.Add(Muted("The tiles of another place of the game, with its colors. Your map keeps its own look."));
        form.Children.Add(find);
        form.Children.Add(areas);
        Fill();

        var close = new Button { Content = "Cancel", IsCancel = true, MinWidth = 96, HorizontalAlignment = HorizontalAlignment.Right, HorizontalContentAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 10, 0, 0) };
        close.Click += (_, _) => w.Close();
        w.Content = new DockPanel
        {
            Margin = new Thickness(20),
            Children =
            {
                Docked(new TextBlock { Text = "Add a tileset", FontSize = 22, FontWeight = FontWeight.SemiBold }, Dock.Top),
                Docked(Muted("A map can use as many tilesets as you like. Each one gets a tab above the tiles."), Dock.Top),
                Docked(close, Dock.Bottom),
                new ScrollViewer { Content = form },
            },
        };
        void Done()
        {
            TilesetWindowShown = null;
            if (_open == node) chosen?.Invoke();
        }
        if (SelfTesting) { w.Closed += (_, _) => Done(); w.Show(this); return; }
        await w.ShowDialog(this);
        Done();

        static Image SmallPicture()
        {
            var img = new Image { Width = 112, Height = 84, Stretch = Stretch.UniformToFill };
            RenderOptions.SetBitmapInterpolationMode(img, BitmapInterpolationMode.None);
            return img;
        }
        Button Card(Image picture, string name, string small, string tag, Action choose)
        {
            var b = new Button
            {
                Tag = tag, Width = 126, Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(5), VerticalContentAlignment = VerticalAlignment.Top,
                Content = new StackPanel
                {
                    Spacing = 2,
                    Children =
                    {
                        new Border { CornerRadius = new CornerRadius(6), ClipToBounds = true, Height = 84, Background = Ui.MapBack, Child = picture },
                        new TextBlock { Text = name, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis },
                        new TextBlock { Text = small, FontSize = 11, Foreground = Ui.Muted, TextTrimming = TextTrimming.CharacterEllipsis },
                    },
                },
            };
            ToolTip.SetTip(b, name);
            b.Click += (_, _) => Choose(choose);
            return b;
        }
    }

    /// <summary>A PNG made a tileset of the project and given to the map open: one step.</summary>
    internal int AddPicture(string png)
    {
        if (_open?.Kind != MapKind.Field || _project.Map(_open.Id) is not { } m) return -1;
        SyncWorldTiles();
        string name = NewName(Path.GetFileNameWithoutExtension(png), (_project.Tilesets ?? new()).Select(t => t.Name));
        var step = Begin($"Add the tileset {name}", new[] { "world" }, session: false);
        int id = NewTileset(png, name);
        bool done = id > 0 && _project.AddTileset(m, id);
        if (id > 0 && !done) { _project.Tilesets.RemoveAll(t => t.Id == id); if (_project.Tilesets.Count == 0) _project.Tilesets = null; }
        End(step);
        if (!done) { _state.Text = NoRoom(name); return -1; }
        ShowAdded(m, id, name);
        return id;
    }

    private static string NoRoom(string name) => $"\"{name}\" does not fit on this map: all its tilesets together can have about 65,000 tiles, and its first one at most {BookTileset.FirstAdded:n0}.";

    private void ShowAdded(BookMap m, int id, string name)
    {
        _drawn.Remove((MapKind.Field, m.Id));
        PaletteTab = "set:" + id;
        _ = Redraw();
        _state.Text = $"\"{name}\" can be used on this map now. Choose a tile of it and draw. Undo: Ctrl+Z.";
    }

    // ---- the self test's hands
    internal List<string> TestTabs => TilesetTabsNow().Select(t => t.Key).ToList();
    internal string TestTab { get => PaletteTab; set { PaletteTab = value; BuildPalette(); } }
    internal IReadOnlyList<Control> TilesetTabRow => _tilesetTabs.Children.ToList();
}
