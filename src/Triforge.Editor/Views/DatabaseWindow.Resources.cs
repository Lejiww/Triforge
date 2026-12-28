using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// The database's Resources page (GD Editor 2, phase 7; RPG Maker's Resource Manager): every file of the author's in
/// the game data - the music and the sounds played instead of the game's, the items' pictures and own items' icons, the
/// title picture, the tilesets, the looks' pictures, the game's sheets changed - in one list, each with where it is used,
/// to listen to or see, export (a copy saved), replace with another file, or take away (the game's back). New ones are
/// added on their own page (Add: Music, Sounds, Items, Tilesets, System), where they are given what they play.
/// </summary>
public sealed partial class DatabaseWindow
{
    /// <summary>One of the author's resources.</summary>
    internal sealed record Resource(string Kind, string Name, string Used, string File, Func<Control> Preview, Action Open, Action<string> Replace, Action Remove, string Filter);

    private Func<int, List<string>> _mapsOfTileset, _mapsOfTrack;
    private string _resFilter = "All";
    private int _resAt;

    /// <summary>The project's maps that use a tileset, that play a track (for "where it is used").</summary>
    internal void UseResources(Func<int, List<string>> mapsOfTileset, Func<int, List<string>> mapsOfTrack) { _mapsOfTileset = mapsOfTileset; _mapsOfTrack = mapsOfTrack; }

    /// <summary>The self test's: a folder exports go to, a file replacing.</summary>
    internal string TestResourceFolder, TestResourceFile;

    private static readonly string[] kResFilters = { "All", "Music", "Sounds", "Pictures", "Tilesets", "Sheets" };

    /// <summary>Every resource of the author's, as the database holds them now.</summary>
    internal List<Resource> Resources()
    {
        var l = new List<Resource>();
        if (_sprites == null) return l;
        var tracks = Tracks.ToDictionary(t => t.Id, t => t.Name);
        foreach (var (id, (file, _)) in _sprites.Music.OrderBy(p => p.Key))
        {
            int k = id;
            string name = tracks.TryGetValue(id, out var n) ? n : $"Track 0x{id:X2}";
            var maps = _mapsOfTrack?.Invoke(id) ?? new();
            l.Add(new("Music", Path.GetFileName(file), $"plays as the game's \"{name}\"" + (maps.Count > 0 ? " · on " + string.Join(", ", maps.Take(4)) + (maps.Count > 4 ? "..." : "") : ""), file,
                () => ListenRow(true, k, _sprites.Music.TryGetValue(k, out var m) ? m.File : null, () => _sprites.More.MusicVolumes.GetValueOrDefault(k, 100)),
                () => { _track = k; ShowCategory("Music"); },
                f => { SoundBefore(); _sprites.Music[k] = (f, _sprites.Music.TryGetValue(k, out var was) ? was.Loop : null); },
                () => { SoundBefore(); _sprites.Music.Remove(k); _sprites.More.MusicVolumes.Remove(k); }, "Music"));
        }
        var effects = Effects.ToDictionary(e => e.Id, e => e.Name);
        foreach (var (id, file) in _sprites.Sounds.OrderBy(p => p.Key))
        {
            int k = id;
            l.Add(new("Sound", Path.GetFileName(file), $"plays as the game's \"{(effects.TryGetValue(id, out var n) ? n : $"0x{id:X3}")}\"", file,
                () => ListenRow(false, k, _sprites.Sounds.TryGetValue(k, out var s) ? s : null, () => _sprites.More.SoundVolumes.GetValueOrDefault(k, 100)),
                () => { _effect = k; ShowCategory("Sounds"); },
                f => { SoundBefore(); _sprites.Sounds[k] = f; },
                () => { SoundBefore(); _sprites.Sounds.Remove(k); _sprites.More.SoundVolumes.Remove(k); }, "Sounds"));
        }
        foreach (var (id, file) in _sprites.More.ItemPictures.OrderBy(p => p.Key))
        {
            int k = id;
            l.Add(new("Picture", Path.GetFileName(file), $"held up by Link: {People.ItemName(id)}", file, () => FilePicture(_sprites.More.ItemPictures.GetValueOrDefault(k), 4),
                () => { _ownItem = -1; _item = kMagicItems.Length + kWeaponClasses.Length + 1; ShowCategory("Items"); },
                f => _sprites.More.ItemPictures[k] = f, () => _sprites.More.ItemPictures.Remove(k), "Pictures"));
        }
        for (int i = 0; i < _sprites.More.OwnItems.Count; i++)
        {
            var o = _sprites.More.OwnItems[i];
            if (o.Icon == null) continue;
            int at = i;
            l.Add(new("Picture", Path.GetFileName(o.Icon), $"the icon of your item \"{o.Name}\"", o.Icon, () => FilePicture(o.Icon, 6),
                () => { _ownItem = at; ShowCategory("Items"); }, f => o.Icon = f, () => o.Icon = null, "Pictures"));
        }
        if (_sprites.More.TitlePicture is { } title)
            l.Add(new("Picture", Path.GetFileName(title), _sprites.More.TitleMode == "picture" ? "the title screen" : "the title screen (not shown: another title chosen)", title,
                () => FilePicture(_sprites.More.TitlePicture, 1), () => ShowCategory("System"), f => { _sprites.More.TitlePicture = f; _sprites.More.TitleMode = "picture"; },
                () => { _sprites.More.TitlePicture = null; if (_sprites.More.TitleMode == "picture") _sprites.More.TitleMode = null; }, "Pictures"));
        foreach (var s in _sprites.All.Concat(_sprites.Variants).Where(s => s.Look != null))
        {
            var spr = s;
            l.Add(new("Picture", $"{s.Name} ({s.Look.Pictures.Count} pictures)", s.Variant > 0 ? "the look of your own character" : "the look drawn instead of the game's", null,
                () => LookPicture(spr.Look), () => { _spr = spr; _detailTab = "Look"; ShowCategory(kCategories.FirstOrDefault(c => c.Kinds?.Contains(spr.Kind) == true)?.Name ?? "Enemies"); },
                null, spr.Variant > 0 ? null : () => spr.Look = null, "Pictures"));
        }
        foreach (var e in _sprites.Effects.Where(e => e.Look != null))
        {
            var ef = e;
            l.Add(new("Picture", $"{e.Name} ({e.Look.Pictures.Count} pictures)", "the look of an effect, drawn instead of the game's", null, () => LookPicture(ef.Look), null, null, () => ef.Look = null, "Pictures"));
        }
        foreach (var t in _tilesets?.Invoke() ?? new())
        {
            if (t.Surfaces != null) continue; // local recipes, not exportable project artwork
            var ts = t;
            var maps = _mapsOfTileset?.Invoke(t.Id) ?? new();
            string file = _tilesetFile?.Invoke(t);
            l.Add(new("Tileset", t.Name, $"{t.Types?.Length ?? 0} tiles · " + (maps.Count > 0 ? "on " + string.Join(", ", maps.Take(4)) + (maps.Count > 4 ? "..." : "") : "on no map yet"), file,
                () => FilePicture(_tilesetFile?.Invoke(ts), 4), () => { _tilesetAt = (_tilesets?.Invoke() ?? new()).IndexOf(ts); ShowCategory("Tilesets"); },
                null, () => _removeTileset?.Invoke(ts.Id), "Tilesets"));
        }
        if (_sheets != null)
            foreach (var sh in _sheets.Sprites.Concat(_sheets.Scenery).Where(s => s.Changed))
            {
                var s = sh;
                l.Add(new("Sheet", s.Name, "a sheet of the game's pictures, painted over", null, () => SheetPicture(s),
                    () => { ShowCategory("Sheets"); _list.SelectedIndex = _rows.IndexOf(s); }, null, null, "Sheets"));
            }
        return l;
    }

    private void ShowResources()
    {
        _tab = "Resources";
        var all = Resources();
        var shown = all.Where(r => _resFilter == "All" || r.Filter == _resFilter).ToList();
        if (_resAt >= shown.Count) _resAt = 0;

        var page = new DockPanel();
        // the head: what it is, the filters, Add and Export all
        var head = new StackPanel { Spacing = 8 };
        if (shown.Count == 0) head.Children.Add(new TextBlock { Text = "Resources", Classes = { "title" }, FontSize = 24 });
        head.Children.Add(new TextBlock { Text = "Your own files in this game, each with where it is used. The game's own pictures and sounds are not listed: they come from the player's ROM.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap });
        var bar = new WrapPanel();
        foreach (var f in kResFilters)
        {
            int n = f == "All" ? all.Count : all.Count(r => r.Filter == f);
            var b = new Avalonia.Controls.Primitives.ToggleButton { Content = $"{f} {n}", Classes = { "pill" }, IsChecked = f == _resFilter, Margin = new Thickness(0, 0, 6, 6) };
            string k = f;
            b.Click += (_, _) => { _resFilter = k; _resAt = 0; ShowResources(); };
            bar.Children.Add(b);
        }
        var add = new Button { Content = "Add...", Classes = { "gold" }, Margin = new Thickness(12, 0, 6, 6) };
        var flyout = new MenuFlyout();
        void AddItem(string what, Action a) { var i = new MenuItem { Header = what }; i.Click += (_, _) => a(); flyout.Items.Add(i); }
        AddItem("A music for one of the game's tracks (Music)", () => ShowCategory("Music"));
        AddItem("A sound for one of the game's sounds (Sounds)", () => ShowCategory("Sounds"));
        AddItem("An item of your own and its icon (Items)", () => { _ownItem = _sprites.More.OwnItems.Count; ShowCategory("Items"); });
        AddItem("A tileset from a PNG (Tilesets)", () => { _tilesetAt = (_tilesets?.Invoke() ?? new()).Count; ShowCategory("Tilesets"); });
        AddItem("A title picture (System)", () => ShowCategory("System"));
        AddItem("A character of your own and its look (Enemies › New...)", () => ShowCategory("Enemies"));
        add.Flyout = flyout;
        ToolTip.SetTip(add, "Each resource is added where it is given its use");
        var exportAll = new Button { Content = "Export all...", Margin = new Thickness(0, 0, 6, 6), IsEnabled = all.Any(r => r.File != null) };
        ToolTip.SetTip(exportAll, "A copy of every file of yours, in a folder");
        exportAll.Click += async (_, _) => await ExportAllResources();
        bar.Children.Add(add);
        bar.Children.Add(exportAll);
        head.Children.Add(bar);

        if (shown.Count == 0)
        {
            head.Margin = new Thickness(18, 14, 18, 10);
            page.Children.Add(new TextBlock
            {
                Margin = new Thickness(18, 10), Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap,
                Text = all.Count == 0 ? "No file of your own yet. Add music, sounds, pictures or tilesets with Add: they are kept with the game and shared with it." : "None of this kind.",
            });
            DockPanel.SetDock(head, Dock.Top);
            page.Children.Insert(0, head);
            _main.Content = page;
            return;
        }

        // the list (left: ListAndDetail's cards) and the one chosen (right, under the head)
        var rows = shown.Select(r => (r.Name, r.Kind + " · " + r.Used + (r.File != null && File.Exists(r.File) ? " · " + Size(new FileInfo(r.File).Length) : ""), RowPicture(r), false)).ToList();
        head.Margin = new Thickness(0, 0, 0, 14);
        ListAndDetail("Resources", $"{all.Count} of yours", rows, _resAt, k => { _resAt = k; ShowResources(); }, new StackPanel { Children = { head, ResourceDetail(shown[_resAt]) } });
    }

    private Control RowPicture(Resource r)
    {
        if (r.Filter is "Pictures" or "Tilesets" && r.File != null && File.Exists(r.File))
            try
            {
                var img = new Image { Source = new Bitmap(r.File), Stretch = Stretch.Uniform, Width = 32, Height = 32, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                RenderOptions.SetBitmapInterpolationMode(img, BitmapInterpolationMode.None);
                return img;
            }
            catch (Exception) { }
        return IconPic(r.Filter switch { "Music" => Ui.Star, "Sounds" => Ui.Talk, "Tilesets" or "Sheets" => Ui.Grid, _ => Ui.Pencil });
    }

    private static string Size(long n) => n >= 1 << 20 ? $"{n / (1024.0 * 1024):0.0} MB" : $"{Math.Max(1, n / 1024)} KB";

    private Control ResourceDetail(Resource r)
    {
        var d = new StackPanel { Spacing = 12 };
        d.Children.Add(new TextBlock { Text = r.Name, Classes = { "title" }, FontSize = 22, TextWrapping = TextWrapping.Wrap });
        d.Children.Add(new TextBlock { Text = $"{r.Kind} · {r.Used}", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap });
        var buttons = new WrapPanel();
        Button B(string what, string tip, Func<Task> a, bool gold = false)
        {
            var b = new Button { Content = what, Margin = new Thickness(0, 0, 8, 8) };
            if (gold) b.Classes.Add("gold");
            ToolTip.SetTip(b, tip);
            b.Click += async (_, _) => await a();
            buttons.Children.Add(b);
            return b;
        }
        if (r.Open != null) B("Go to its page", "Where it is given its use", () => { r.Open(); return Task.CompletedTask; }, true);
        if (r.File != null) B("Export a copy...", "Save a copy of the file", () => ExportResource(r));
        if (r.Replace != null) B("Replace with a file...", "Another file of yours in its place", () => ReplaceResource(r));
        if (r.Remove != null) B(r.Filter == "Tilesets" ? "Remove" : "Put the game's back", r.Filter == "Tilesets" ? "The tileset taken away (its tiles on the maps become the map's ground)" : "The game's own again", () => { r.Remove(); Checkpoint(); ShowResources(); return Task.CompletedTask; });
        d.Children.Add(buttons);
        if (r.Preview?.Invoke() is { } p) d.Children.Add(DetailCard(r.Filter is "Music" or "Sounds" ? "Listen" : "Picture", r.File != null && File.Exists(r.File) ? Size(new FileInfo(r.File).Length) + (r.File.Contains("zelda3_") ? " · kept with the game" : " · kept with the game on Save") : "kept in the database", p));
        return d;
    }

    private async Task<string> SavePath(string title, string name)
    {
        if (TestResourceFolder != null) { Directory.CreateDirectory(TestResourceFolder); return Path.Combine(TestResourceFolder, name); }
        var ext = Path.GetExtension(name).TrimStart('.');
        var f = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = title, SuggestedFileName = name, DefaultExtension = ext, FileTypeChoices = new[] { new FilePickerFileType(ext.ToUpperInvariant() + " file") { Patterns = new[] { "*." + ext } } } });
        return f?.TryGetLocalPath();
    }

    private async Task ExportResource(Resource r)
    {
        if (r.File == null || !File.Exists(r.File)) { _status.Text = "Its file is not there."; return; }
        string to = await SavePath("Export " + r.Name, Path.GetFileName(r.File));
        if (to == null) return;
        File.Copy(r.File, to, true);
        _status.Text = "Exported: " + Path.GetFileName(to);
    }

    private async Task ExportAllResources()
    {
        string folder = TestResourceFolder;
        if (folder == null)
        {
            var f = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = "A folder for a copy of your files", AllowMultiple = false });
            folder = f.Count > 0 ? f[0].TryGetLocalPath() : null;
        }
        if (folder == null) return;
        int n = 0;
        foreach (var r in Resources().Where(r => r.File != null && File.Exists(r.File)))
        {
            string sub = Path.Combine(folder, r.Filter);
            Directory.CreateDirectory(sub);
            string to = Path.Combine(sub, Path.GetFileName(r.File));
            for (int i = 2; File.Exists(to) && !SameFile(to, r.File); i++) to = Path.Combine(sub, $"{Path.GetFileNameWithoutExtension(r.File)} ({i}){Path.GetExtension(r.File)}");
            File.Copy(r.File, to, true);
            n++;
        }
        _status.Text = $"Exported: {n} files into {folder}";
    }

    private static bool SameFile(string a, string b) => new FileInfo(a).Length == new FileInfo(b).Length && File.ReadAllBytes(a).AsSpan().SequenceEqual(File.ReadAllBytes(b));

    private async Task ReplaceResource(Resource r)
    {
        string file = TestResourceFile;
        if (file == null)
        {
            if (r.Filter is "Music" or "Sounds") file = await PickAudio("In place of " + r.Name);
            else
            {
                var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "In place of " + r.Name, AllowMultiple = false, FileTypeFilter = new[] { new FilePickerFileType("PNG picture") { Patterns = new[] { "*.png" } } } });
                file = files.Count > 0 ? files[0].TryGetLocalPath() : null;
            }
        }
        if (file == null || !File.Exists(file)) return;
        r.Replace(file);
        Checkpoint();
        ShowResources();
    }

    // ---- previews

    private static Control FilePicture(string file, int zoom)
    {
        if (file == null || !File.Exists(file)) return new TextBlock { Text = "(its file is not there)", Foreground = Ui.Muted };
        try
        {
            var bmp = new Bitmap(file);
            var img = new Image { Source = bmp, Stretch = Stretch.Uniform, Width = Math.Min(640, bmp.PixelSize.Width * zoom), Height = Math.Min(480, bmp.PixelSize.Height * zoom), HorizontalAlignment = HorizontalAlignment.Left };
            RenderOptions.SetBitmapInterpolationMode(img, BitmapInterpolationMode.None);
            return new StackPanel { Spacing = 6, Children = { img, new TextBlock { Text = $"{bmp.PixelSize.Width} x {bmp.PixelSize.Height}", Foreground = Ui.Muted, FontSize = 12 } } };
        }
        catch (Exception) { return new TextBlock { Text = "(not a picture that can be read)", Foreground = Ui.Muted }; }
    }

    private static Control LookPicture(LookModel look)
    {
        var wrap = new WrapPanel();
        foreach (var px in look.Pictures.Take(48))
        {
            var img = new Image { Source = Rgba(px, look.FrameWidth, look.FrameHeight), Width = look.FrameWidth * 3, Height = look.FrameHeight * 3, Margin = new Thickness(0, 0, 6, 6) };
            RenderOptions.SetBitmapInterpolationMode(img, BitmapInterpolationMode.None);
            wrap.Children.Add(img);
        }
        return wrap;
    }

    private Control SheetPicture(SheetPicture s)
    {
        var colours = s.Bits == 2 ? new uint[] { 0, 0xff606060, 0xffb0b0b0, 0xffffffff } : Enumerable.Range(0, 8).Select(i => i == 0 ? 0u : 0xff000000u | (uint)(i * 32 + 31) * 0x010101u).ToArray();
        var px = s.Indexes.Select(i => colours[Math.Min(i, colours.Length - 1)]).ToArray();
        var img = new Image { Source = Rgba(px, s.Width, s.Height), Width = s.Width * 3, Height = s.Height * 3, HorizontalAlignment = HorizontalAlignment.Left };
        RenderOptions.SetBitmapInterpolationMode(img, BitmapInterpolationMode.None);
        return img;
    }

    // RGBA (0xAABBGGRR) pixels as a picture
    private static WriteableBitmap Rgba(uint[] px, int w, int h)
    {
        var bmp = new WriteableBitmap(new PixelSize(w, h), new Vector(96, 96), Avalonia.Platform.PixelFormat.Rgba8888, Avalonia.Platform.AlphaFormat.Unpremul);
        using var fb = bmp.Lock();
        var bytes = new byte[w * 4];
        for (int y = 0; y < h; y++)
        {
            Buffer.BlockCopy(px, y * w * 4, bytes, 0, w * 4);
            System.Runtime.InteropServices.Marshal.Copy(bytes, 0, fb.Address + y * fb.RowBytes, w * 4);
        }
        return bmp;
    }

    // ---- the self test's hands
    internal int TestResourceCount(string filter) => Resources().Count(r => filter == "All" || r.Filter == filter);
    internal void TestResourceChoose(string filter, int i) { _resFilter = filter; _resAt = i; ShowCategory("Resources"); }
    internal Task TestResourceExport() => ExportResource(Resources().Where(r => _resFilter == "All" || r.Filter == _resFilter).ElementAt(_resAt));
    internal Task TestResourceExportAll() => ExportAllResources();
    internal Task TestResourceReplace() => ReplaceResource(Resources().Where(r => _resFilter == "All" || r.Filter == _resFilter).ElementAt(_resAt));
    internal void TestResourceRemove() { var r = Resources().Where(r => _resFilter == "All" || r.Filter == _resFilter).ElementAt(_resAt); r.Remove(); Checkpoint(); ShowResources(); }
}

public sealed partial class DatabaseWindow
{
    internal GameSheets SheetsModel => _sheets;
}
