using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;
using BookKind = Triforge.Modding.PlaceKind;

namespace Triforge.Editor.Views;

/// <summary>
/// "Go to a map" (the map open's button in the top bar): a big screen over the window. The Light World and the Dark
/// World as the real world map, made of every area as the game draws it (a click on an area opens it, its name under the
/// mouse, the map open framed); the special areas, each dungeon with its floors and their rooms, the houses and caves,
/// the other rooms as pictures with their names. A search box finds a map by its name anywhere. The pictures are drawn
/// by the game one after the other in the background (small, kept while the editor is open). Esc closes it.
/// </summary>
public sealed partial class MainWindow
{
    private Panel _browser;
    private readonly ContentControl _browserBody = new();
    private readonly TextBox _browserSearch = new() { Classes = { "search" }, Watermark = "Search a map, a room, a dungeon...", Width = 280 };
    private readonly Dictionary<string, ToggleButton> _browserTabs = new();
    private string _browserTab = "Light World";
    private readonly Dictionary<(MapKind, int), WriteableBitmap> _thumbs = new();
    private readonly Dictionary<(MapKind, int), List<Image>> _thumbWaiting = new();
    private readonly List<MapNode> _thumbQueue = new();
    private bool _thumbWorking;
    private WriteableBitmap _world;
    private Picture _worldPicture;
    private bool _worldDark;

    private const int ThumbScreen = 128;   // a screen (512 pixels) in the pictures: a quarter

    private const string kMine = "My maps";   // (the tab of the project's own maps: its name shown)
    private static readonly string[] kBrowserTabs = { kMine, "Light World", "Dark World", "Special Areas", "Dungeons", "Houses & Caves", "Other Rooms" };

    private Control BrowserLayer()
    {
        var head = new DockPanel { Background = Ui.Head, Height = 58 };
        var close = new Button { Content = "✕", Classes = { "flat" }, Padding = new Thickness(12, 6), Margin = new Thickness(10, 0, 14, 0), VerticalAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(close, "Close (Esc)");
        close.Click += (_, _) => CloseBrowser();
        head.Children.Add(Docked(close, Dock.Right));
        _browserSearch.VerticalAlignment = VerticalAlignment.Center;
        _browserSearch.TextChanged += (_, _) => ShowBrowserTab();
        head.Children.Add(Docked(_browserSearch, Dock.Right));
        var tabs = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) };
        tabs.Children.Add(new TextBlock { Text = "Go to a map", Classes = { "title" }, FontSize = 20, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) });
        foreach (var t in kBrowserTabs)
        {
            var b = new ToggleButton { Content = t, Classes = { "pill" }, Background = Ui.Island };
            b.Click += (_, _) => { _browserTab = t; _browserSearch.Text = ""; ShowBrowserTab(); };
            _browserTabs[t] = b;
            tabs.Children.Add(b);
        }
        head.Children.Add(tabs);
        var win = new Border
        {
            Background = Ui.Bg, CornerRadius = new CornerRadius(18), ClipToBounds = true, Margin = new Thickness(40, 30),
            BoxShadow = BoxShadows.Parse("0 20 60 0 #cc000000"),
            Child = new DockPanel { Children = { Docked(new Border { Child = head }, Dock.Top), _browserBody } },
        };
        _browser = new Panel { Background = new SolidColorBrush(Color.FromArgb(0xaa, 0, 0, 0)), IsVisible = false, Children = { win } };
        _browser.PointerPressed += (_, e) => { if (e.Source == _browser) CloseBrowser(); };
        return _browser;
    }

    /// <summary>Opens "Go to a map" at the tab of the map open.</summary>
    public void OpenBrowser()
    {
        if (Maps.Count == 0) return;
        foreach (var m in _thumbStale) { _thumbs.Remove(m); if (m.Item1 == MapKind.Area) _world = null; }
        _thumbStale.Clear();
        _browserTab = _open?.Kind == MapKind.Field || _open is { Place: not 0 } ? kMine : _open == null ? "Light World" : TopFolder(_open)?.Name is { } f && kBrowserTabs.Contains(f) ? f : "Light World";
        if (_browserTab != kMine && Folder(_browserTab) == null) _browserTab = OwnRoot != null ? kMine : kBrowserTabs.FirstOrDefault(t => Folder(t) != null) ?? kMine;
        _browserSearch.Text = "";
        _browser.IsVisible = true;
        ShowBrowserTab();
    }

    public void CloseBrowser()
    {
        _browser.IsVisible = false;
        _thumbQueue.Clear();
    }

    internal bool BrowserOpen => _browser.IsVisible;

    private static MapNode TopFolder(MapNode n)
    {
        while (n.Parent != null && n.Parent.Parent != null) n = n.Parent;
        return n;
    }

    private MapNode Folder(string name) => Maps[0].Children.FirstOrDefault(c => c.Name == name);

    private void ShowBrowserTab()
    {
        _thumbQueue.Clear();
        string find = _browserSearch.Text?.Trim() ?? "";
        foreach (var (t, b) in _browserTabs)
        {
            b.IsChecked = find.Length == 0 && t == _browserTab;
            b.IsVisible = t == kMine ? OwnRoot != null : Folder(t) != null;   // (an empty project: its own maps and the places made)
            if (t == kMine && OwnRoot != null) b.Content = OwnRoot.Name;
        }
        var scroll = new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Padding = new Thickness(16) };
        _browserBody.Content = scroll;
        if (find.Length > 0)
        {
            var found = Maps.SelectMany(All).Where(n => n.Kind != MapKind.Folder && (n.Name.Contains(find, StringComparison.OrdinalIgnoreCase) || n.Parent?.Name.Contains(find, StringComparison.OrdinalIgnoreCase) == true)).Take(120).ToList();
            var grid = Cards(found, true);
            scroll.Content = found.Count > 0 ? grid : new TextBlock { Text = $"No map called \"{find}\".", Foreground = Ui.Muted, Margin = new Thickness(8) };
            return;
        }
        if (_browserTab == kMine)
        {
            if (OwnRoot is { } own) scroll.Content = Cards(All(own).Where(n => n.Kind != MapKind.Folder).ToList(), true);
            return;
        }
        var folder = Folder(_browserTab);
        if (folder == null) return;
        if (_browserTab is "Light World" or "Dark World")
        {
            scroll.Content = WorldView(folder, _browserTab == "Dark World");
            return;
        }
        if (_browserTab == "Dungeons")
        {
            var stack = new StackPanel { Spacing = 6 };
            stack.Children.Add(NewPlaceCard("+ New dungeon", "As many floors and rooms as you want: its own keys, map and compass", BookKind.Dungeon));
            foreach (var dungeon in OwnPlaces(true).Concat(folder.Children))
            {
                stack.Children.Add(new TextBlock { Text = dungeon.Name, Classes = { "title" }, FontSize = 18, Margin = new Thickness(4, 14, 0, 2) });
                foreach (var floor in dungeon.Children)
                {
                    if (floor.Kind != MapKind.Folder) { stack.Children.Add(Cards(new List<MapNode> { floor }, false)); continue; }
                    stack.Children.Add(new TextBlock { Text = floor.Name, Foreground = Ui.Gold, FontWeight = FontWeight.Bold, Margin = new Thickness(6, 6, 0, 0) });
                    stack.Children.Add(Cards(floor.Children.Where(c => c.Kind != MapKind.Folder).ToList(), false));
                }
            }
            scroll.Content = stack;
            return;
        }
        var cards = Cards((_browserTab == "Houses & Caves" ? OwnPlaces(false).SelectMany(All) : Enumerable.Empty<MapNode>()).Concat(All(folder)).Where(n => n.Kind != MapKind.Folder).ToList(), false);
        if (_browserTab == "Houses & Caves")
        {
            ((WrapPanel)cards).Children.Insert(0, NewPlaceCard("+ New house or cave", "Rooms of your own, on as many floors as you want", BookKind.House));
        }
        scroll.Content = cards;
    }

    // the card that makes a new place
    private Control NewPlaceCard(string text, string words, BookKind kind)
    {
        var card = new Button
        {
            Width = 190, Height = 170, Margin = new Thickness(0, 0, 12, 12), CornerRadius = new CornerRadius(14), Classes = { "newplace" },
            HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left,
            BorderThickness = new Thickness(2), BorderBrush = Ui.Gold, Background = Brushes.Transparent,
            Content = new StackPanel
            {
                Spacing = 6, Margin = new Thickness(8),
                Children =
                {
                    new TextBlock { Text = text, FontWeight = FontWeight.Bold, Foreground = Ui.Gold, HorizontalAlignment = HorizontalAlignment.Center, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center },
                    new TextBlock { Text = words, Foreground = Ui.Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center },
                },
            },
        };
        ToolTip.SetTip(card, words);
        card.Click += (_, _) => _ = NewPlaceWindow(kind);
        return card;
    }

    private static IEnumerable<MapNode> All(MapNode n)
    {
        foreach (var c in n.Children)
        {
            yield return c;
            foreach (var d in All(c)) yield return d;
        }
    }

    // the maps as cards: a picture, the name, where it is
    private Control Cards(List<MapNode> nodes, bool where)
    {
        var wrap = new WrapPanel();
        foreach (var n in nodes)
        {
            var img = new Image { Stretch = Stretch.UniformToFill, Width = 174, Height = 130 };
            RenderOptions.SetBitmapInterpolationMode(img, BitmapInterpolationMode.None);
            Thumb(n, img);
            var text = new StackPanel { Margin = new Thickness(2, 6, 2, 0), Children = { new TextBlock { Text = n.Name, FontWeight = FontWeight.Bold, TextTrimming = TextTrimming.CharacterEllipsis } } };
            if (where) text.Children.Add(new TextBlock { Text = MapPlace(n), Foreground = Ui.Muted, FontSize = 12, TextTrimming = TextTrimming.CharacterEllipsis });
            var card = new Border
            {
                Width = 190, Background = Ui.Island, CornerRadius = new CornerRadius(14), Padding = new Thickness(8), Margin = new Thickness(0, 0, 12, 12),
                BorderThickness = new Thickness(2), BorderBrush = n == _open ? Ui.Gold : Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand),
                Child = new StackPanel { Children = { new Border { CornerRadius = new CornerRadius(10), ClipToBounds = true, Background = Ui.MapBack, Child = img }, text } },
            };
            ToolTip.SetTip(card, n.Path);
            card.PointerEntered += (_, _) => { if (n != _open) card.BorderBrush = Ui.Gold; };
            card.PointerExited += (_, _) => { if (n != _open) card.BorderBrush = Brushes.Transparent; };
            card.PointerPressed += (_, e) => { e.Handled = true; GoToMap(n); };
            wrap.Children.Add(card);
        }
        return wrap;
    }

    private void GoToMap(MapNode n)
    {
        CloseBrowser();
        Select(n);
    }

    // ---- the world map: every area in its place, a click opens it

    private Control WorldView(MapNode folder, bool dark)
    {
        if (_world == null || _worldDark != dark)
        {
            _worldDark = dark;
            _worldPicture = new Picture(8 * ThumbScreen, 8 * ThumbScreen);
            _world = Bitmaps.From(_worldPicture);
        }
        var img = new Image { Source = _world, Stretch = Stretch.Fill };
        RenderOptions.SetBitmapInterpolationMode(img, BitmapInterpolationMode.None);
        var canvas = new Canvas { Width = 8 * ThumbScreen, Height = 8 * ThumbScreen };
        foreach (var n in folder.Children.Where(c => c.Kind == MapKind.Area))
        {
            int i = n.Id & 63, size = MapCatalog.IsLarge(n.Id) ? 2 : 1;
            var name = new Border { Background = new SolidColorBrush(Color.FromArgb(0xbb, 0, 0, 0)), CornerRadius = new CornerRadius(5), Padding = new Thickness(6, 2), IsVisible = false, VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(4),
                Child = new TextBlock { Text = n.Name, Foreground = Brushes.White, FontSize = 13 } };
            bool open = n == _open;
            var box = new Border
            {
                Width = size * ThumbScreen, Height = size * ThumbScreen, Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand),
                BorderBrush = open ? Ui.Gold : new SolidColorBrush(Color.FromArgb(0x30, 255, 255, 255)), BorderThickness = new Thickness(open ? 3 : 1), Child = name,
            };
            box.PointerEntered += (_, _) => { box.Background = new SolidColorBrush(Color.FromArgb(0x40, 0xf2, 0xc1, 0x7d)); box.BorderBrush = Ui.Gold; box.BorderThickness = new Thickness(3); name.IsVisible = true; };
            box.PointerExited += (_, _) => { box.Background = Brushes.Transparent; box.BorderBrush = open ? Ui.Gold : new SolidColorBrush(Color.FromArgb(0x30, 255, 255, 255)); box.BorderThickness = new Thickness(open ? 3 : 1); name.IsVisible = false; };
            box.PointerPressed += (_, e) => { e.Handled = true; GoToMap(n); };
            Canvas.SetLeft(box, i % 8 * ThumbScreen);
            Canvas.SetTop(box, i / 8 * ThumbScreen);
            canvas.Children.Add(box);
            Thumb(n, null);
        }
        var both = new Panel { Children = { img, canvas } };
        var view = new Viewbox { Child = both, Stretch = Stretch.Uniform, MaxWidth = 640, MaxHeight = 640, HorizontalAlignment = HorizontalAlignment.Center };
        return new StackPanel
        {
            Spacing = 10,
            Children =
            {
                new Border { CornerRadius = new CornerRadius(14), ClipToBounds = true, HorizontalAlignment = HorizontalAlignment.Center, Child = view },
                new TextBlock { Text = "A click on an area opens it.", Foreground = Ui.Muted, HorizontalAlignment = HorizontalAlignment.Center },
            },
        };
    }

    // ---- the small pictures, drawn by the game one after the other

    /// <summary>A map's small picture into an image (null: the world map only), drawn by the game when its turn comes.</summary>
    private void Thumb(MapNode n, Image img)
    {
        var key = (n.Kind, n.Id);
        if (_thumbs.TryGetValue(key, out var have))
        {
            if (img != null) img.Source = have;
            else PutInWorld(n, have);
            return;
        }
        if (!_thumbWaiting.TryGetValue(key, out var l)) _thumbWaiting[key] = l = new();
        if (img != null) l.Add(img);
        if (!_thumbQueue.Contains(n)) _thumbQueue.Add(n);
        if (!_thumbWorking) _ = ThumbWork();
    }

    private async Task ThumbWork()
    {
        _thumbWorking = true;
        try
        {
            while (_thumbQueue.Count > 0)
            {
                var n = _thumbQueue[0];
                _thumbQueue.RemoveAt(0);
                var key = (n.Kind, n.Id);
                if (_thumbs.ContainsKey(key)) continue;
                MapPicture mp;
                if (!_drawn.TryGetValue(key, out mp))
                {
                    try
                    {
                        mp = n.Kind == MapKind.Field
                            ? await GameEngine.Area(_project.Map(n.Id)?.Look ?? 0x2c, (int[,])FieldTilesNow(n.Id).Clone(), OwnOf(n.Id))
                            : n.Kind == MapKind.Area
                            ? await GameEngine.Area(n.Id, _work.TryGetValue(n.Id, out var t) ? (int[,])t.Clone() : _maps.Tiles(n.Id, MapCatalog.IsLarge(n.Id)))
                            : await GameEngine.Room(n.Id, _props.Header(n.Id), _ro.Has(n.Id) ? _ro.Get(n.Id) : null);
                    }
                    catch { continue; }
                }
                var small = Shrink(mp.Picture, 4);
                var bmp = Bitmaps.From(small);
                _thumbs[key] = bmp;
                if (_thumbWaiting.Remove(key, out var imgs)) foreach (var i in imgs) i.Source = bmp;
                if (n.Kind == MapKind.Area && _browser.IsVisible && _browserTab is "Light World" or "Dark World") PutInWorld(n, bmp, small);
            }
        }
        finally { _thumbWorking = false; }
    }

    // an area's picture into the world map at its place
    private void PutInWorld(MapNode n, WriteableBitmap bmp, Picture small = null)
    {
        if (_world == null || n.Kind != MapKind.Area || n.Id >= 0x80 || (n.Id >= 0x40) != _worldDark) return;
        small ??= PictureOf(bmp);
        int x0 = (n.Id & 7) * ThumbScreen, y0 = ((n.Id & 63) >> 3) * ThumbScreen;
        for (int y = 0; y < small.Height && y0 + y < _worldPicture.Height; y++)
            Array.Copy(small.Bgra, y * small.Width * 4, _worldPicture.Bgra, ((y0 + y) * _worldPicture.Width + x0) * 4, Math.Min(small.Width, _worldPicture.Width - x0) * 4);
        Bitmaps.Update(_world, _worldPicture, new PixelRect(x0, y0, small.Width, small.Height));
        if (_browserBody.Content is Control c) c.InvalidateVisual();
        foreach (var i in _browserBody.GetVisualDescendantsOf<Image>()) i.InvalidateVisual();
    }

    private static Picture PictureOf(WriteableBitmap bmp)
    {
        var p = new Picture(bmp.PixelSize.Width, bmp.PixelSize.Height);
        using var fb = bmp.Lock();
        for (int y = 0; y < p.Height; y++)
            System.Runtime.InteropServices.Marshal.Copy(fb.Address + y * fb.RowBytes, p.Bgra, y * p.Width * 4, p.Width * 4);
        return p;
    }

    // a picture made smaller (each block of f x f pixels: their average)
    private static Picture Shrink(Picture p, int f)
    {
        var s = new Picture(Math.Max(1, p.Width / f), Math.Max(1, p.Height / f));
        for (int y = 0; y < s.Height; y++)
            for (int x = 0; x < s.Width; x++)
            {
                int b = 0, g = 0, r = 0;
                for (int dy = 0; dy < f; dy++)
                    for (int dx = 0; dx < f; dx++)
                    {
                        int i = ((y * f + dy) * p.Width + x * f + dx) * 4;
                        b += p.Bgra[i]; g += p.Bgra[i + 1]; r += p.Bgra[i + 2];
                    }
                int k = f * f, o = (y * s.Width + x) * 4;
                s.Bgra[o] = (byte)(b / k); s.Bgra[o + 1] = (byte)(g / k); s.Bgra[o + 2] = (byte)(r / k); s.Bgra[o + 3] = 255;
            }
        return s;
    }

    // ---- the self test's hands
    internal async Task TestBrowser(string tab, string search = "")
    {
        OpenBrowser();
        _browserTab = tab;
        _browserSearch.Text = search;
        ShowBrowserTab();
        while (_thumbQueue.Count > 0 || _thumbWorking) await Task.Delay(50);
    }
    internal int ThumbCount => _thumbs.Count;
}
