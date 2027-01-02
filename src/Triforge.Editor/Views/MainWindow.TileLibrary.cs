using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Editor.Controls;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal TileLibraryWindow TileLibrary;
    internal async Task OpenTileLibrary()
    {
        if (!OpenPaints || _openPicture == null || Shapes != null || TileLibrary != null) return;
        var dialog = TileLibrary = new TileLibraryWindow(this);
        try { await dialog.ShowDialog(this); }
        finally { TileLibrary = null; }
    }

    internal sealed class TileLibraryWindow : Window
    {
        private readonly MainWindow _owner;
        private readonly Action<Entry> _picking;
        internal readonly TextBox Search = new() { Watermark = "Search source area, category, or tile ID (e.g. 00C6)", Margin = new Thickness(0, 4) };
        internal readonly ComboBox Source = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
        internal readonly ComboBox Category = new() { HorizontalAlignment = HorizontalAlignment.Stretch };
        private readonly WrapPanel _results = new();
        private readonly TextBlock _status = Muted("Indexing local game tiles…");
        private List<(int Look, List<MapObject> Stamps)> _sources;
        private List<TileSection> _families;
        private int _version, _page;
        private readonly Button _previous, _next;
        internal Task Pending = Task.CompletedTask;
        internal sealed record Entry(int Look, string Label, int[,] Tiles, bool Expanded = false);
        internal List<Entry> Shown = new();

        internal TileLibraryWindow(MainWindow owner,Action<Entry> picking=null)
        {
            _owner = owner; _picking=picking; Title = "All-game tile library"; Width = 920; Height = 700; MinWidth = 560; MinHeight = 420;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Source.ItemsSource = new[] { "All source areas" }.Concat(Enumerable.Range(0, 128).Select(MapCatalog.AreaName)).ToArray(); Source.SelectedIndex = 0;
            Category.ItemsSource = owner.VanillaOnly || picking!=null ? new[] { "Tiles and objects", "Whole objects", "Single tiles" } :
                new[] { "Tiles and objects", "Whole objects", "Single tiles", "This map's own tiles" };
            Category.SelectedIndex = 0;
            var previous = _previous = new Button { Content = "Previous", IsEnabled = false }; var next = _next = new Button { Content = "Next", IsEnabled = false };
            previous.Click += (_, _) => { _page = Math.Max(0, _page - 1); Refresh(); };
            next.Click += (_, _) => { _page++; Refresh(); };
            var close = new Button { Content = "Close", IsCancel = true }; close.Click += (_, _) => Close();
            var top = new StackPanel { Spacing = 5, Children = { Head("Tiles of the whole game"),
                Muted("Every tile and object of every area. What you choose keeps the look of its own area on your map."),
                Search, Source, Category } };
            var bottom = new StackPanel { Spacing = 4, Children = { _status,
                new WrapPanel { Children = { previous, next, close } } } };
            Content = new DockPanel { Margin = new Thickness(16), Children = { Docked(top, Dock.Top), Docked(bottom, Dock.Bottom),
                new ScrollViewer { Content = _results, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled } } };
            Search.TextChanged += (_, _) => { _page = 0; Refresh(); };
            Source.SelectionChanged += (_, _) => { _page = 0; Refresh(); };
            Category.SelectionChanged += (_, _) => { _page = 0; Refresh(); };
            Opened += (_, _) => Pending = Load();
            Closed += (_, _) => ++_version;
        }

        private async Task Load()
        {
            try
            {
                (_sources, _families) = await GameEngine.Run(() =>
                {
                    var sources = Enumerable.Range(0, 128).Select(a => (a, Palette.Objects(Game.World.Overworld.GameAreaLook((AreaId)a), GameEngine.AllAreas())
                        .Where(o => o.Stamp.Cast<int>().All(t => t < _owner._tiles.GameCount)).ToList())).ToList();
                    return (sources, Palette.Sections(Enumerable.Range(0, _owner._tiles.GameCount)));
                });
                await Render();
            }
            catch (Exception e) { _status.Text = "Could not read the tile library: " + e.Message; }
        }

        private IEnumerable<Entry> Find()
        {
            var terms = (Search.Text ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            bool Match(string label) => terms.All(t => label.Contains(t, StringComparison.OrdinalIgnoreCase));
            if (Category.SelectedIndex == 3)
            {
                foreach (int t in _owner._openPicture.TilePictures.Keys.Where(t => !_owner.NativeAuthoringTile(t)))
                {
                    string label = $"Your tile · {_owner._open.Name} · {t:X4}";
                    if (Match(label)) yield return new(_owner.LookArea & 127, label, new[,] { { t } }, true);
                }
                yield break;
            }
            foreach (var source in _sources.Where(s => Source.SelectedIndex == 0 || s.Look == Source.SelectedIndex - 1))
            {
                string area = MapCatalog.AreaName(source.Look);
                if (Category.SelectedIndex != 2)
                    foreach (var o in source.Stamps)
                    {
                        string label = $"Object · {area} · {o.Kind} · {o.Stamp.GetLength(1)}×{o.Stamp.GetLength(0)}";
                        if (Match(label)) yield return new(source.Look, label, o.Stamp);
                    }
                if (Category.SelectedIndex == 1) continue;
                foreach (var family in _families) foreach (int tile in family.Tiles)
                {
                    string label = $"Vanilla · {area} · {family.Name} · {tile:X4}";
                    if (Match(label)) yield return new(source.Look, label, new[,] { { tile } });
                }
            }
        }

        private void Refresh() { if (_sources != null) Pending = Render(); }
        private async Task Render()
        {
            int version = ++_version; await Task.Delay(90); if (version != _version) return;
            var entries = Find().Skip(_page * 48).Take(49).ToList();
            bool more = entries.Count > 48; (_previous.IsEnabled, _next.IsEnabled) = (_page > 0, more); Shown = entries.Take(48).ToList(); _results.Children.Clear();
            foreach (var entry in Shown)
            {
                var pixels = entry.Expanded ? entry.Tiles.Cast<int>().ToDictionary(t => t, t => _owner.PictureOf(t)) :
                    await GameEngine.Run(() => entry.Tiles.Cast<int>().Where(t => t >= 0).Distinct().ToDictionary(t => t, t => SurfaceRecipe.LocalTile(entry.Look, t)));
                if (version != _version) return;
                var picture = new Picture(entry.Tiles.GetLength(1) * 16, entry.Tiles.GetLength(0) * 16);
                for (int y = 0; y < entry.Tiles.GetLength(0); y++) for (int x = 0; x < entry.Tiles.GetLength(1); x++)
                    if (pixels.TryGetValue(entry.Tiles[y, x], out var px)) GameEngine.Blit(picture, px, x * 16, y * 16);
                var image = new Image { Source = Bitmaps.From(picture), Height = 62, Width = 110, Stretch = Stretch.Uniform };
                RenderOptions.SetBitmapInterpolationMode(image, BitmapInterpolationMode.None);
                var button = new Button { Width = 138, Margin = new Thickness(3), Content = new StackPanel { Children = { image,
                    new TextBlock { Text = entry.Label, FontSize = 10, TextWrapping = TextWrapping.Wrap, MaxWidth = 118 } } } };
                button.Click += async (_, _) => await Choose(entry); _results.Children.Add(button);
            }
            _status.Text = $"Page {_page + 1} · {Shown.Count} shown" + (more ? " · more on Next" : "") + " · Click one to draw with it.";
        }

        internal async Task Choose(Entry entry)
        {
            if(_picking!=null){_picking(entry);Close();return;}
            var brush = (int[,])entry.Tiles.Clone();
            if (!entry.Expanded)
            {
                for (int y = 0; y < brush.GetLength(0); y++) for (int x = 0; x < brush.GetLength(1); x++)
                    if (brush[y, x] >= 0) brush[y, x] = BookMap.Keep(entry.Look, brush[y, x]);
                _owner.AddPictures(await GameEngine.Run(() => GameEngine.PicturesOf(brush.Cast<int>().Where(t => t >= 0), _owner.LookArea)));
            }
            var previous = _owner._brush;
            _owner.SetBrush(brush);
            try
            {
                if (!_owner.UpperPainting) _owner.SetBrush(_owner.BrushForMap(_owner.OpenKey));
                _owner.SetTool(PaintTool.Pencil); _owner._state.Text = "Paint with " + entry.Label; Close();
            }
            catch (InvalidOperationException e) { _owner.SetBrush(previous); _status.Text = e.Message; }
        }
    }
}
