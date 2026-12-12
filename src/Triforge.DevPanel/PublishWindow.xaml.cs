using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Triforge.DevPanel;

/// <summary>
/// The publish panel (the mod's Publish in Visual Studio opens it, with the mod just built in Release): what the mod's
/// code says of it (read only), everything else of its package set here (icon, banner, screenshots, website, license,
/// tags, what changed: kept in the project's Package folder, package.json and the pictures beside it), the game's checks
/// of it, and Compile: where to save the .tfmod asked, then made by the game (Triforge.exe --pack).
/// </summary>
public partial class PublishWindow : Window
{
    private readonly string _build, _package, _game, _shot;
    private readonly DispatcherTimer _later;
    private bool _filling;
    private string _id, _version, _codeWebsite, _made;
    private int _checking;

    public sealed record Line(string Glyph, Brush Color, Brush Back, string Text);
    public sealed record Fact(string Key, string Value);
    public sealed record Shot(string File, BitmapImage Picture);

    private static readonly string[] kTagIdeas =
        { "gameplay", "graphics", "quest", "story", "music", "sound", "items", "enemies", "bosses", "dungeon", "world",
          "time", "weather", "comfort", "difficulty", "randomizer", "multiplayer" };

    private static readonly string[] kLicenses = { "MIT", "CC BY 4.0", "CC BY-NC 4.0", "GPL-3.0", "All rights reserved" };

    /// <param name="build">the mod built for publishing (its library and files)</param>
    /// <param name="package">the project's Package folder (made when missing)</param>
    /// <param name="game">the Triforge.exe that checks and makes the package</param>
    /// <param name="project">the project's name, for the title</param>
    /// <param name="shot">tests: the window's picture saved there once checked, then closed</param>
    public PublishWindow(string build, string package, string game, string project, string shot = null)
    {
        InitializeComponent();
        _build = build;
        _package = package;
        _game = game;
        _shot = shot;
        ProjectText.Text = project ?? "";
        _later = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) };
        _later.Tick += (_, _) => { _later.Stop(); SaveInfo(); _ = Check(); };
        foreach (var t in kTagIdeas)
        {
            var b = new Button { Content = t, Style = (Style)FindResource("FlatButton"), Margin = new Thickness(0, 0, 4, 4), Padding = new Thickness(8, 2, 8, 2) };
            b.Click += (_, _) => AddTag(t);
            TagChips.Children.Add(b);
        }
        foreach (var l in kLicenses)
        {
            var b = new Button { Content = l, Style = (Style)FindResource("FlatButton"), Margin = new Thickness(0, 0, 4, 4), Padding = new Thickness(8, 2, 8, 2) };
            b.Click += (_, _) => LicenseBox.Text = l;
            LicenseChips.Children.Add(b);
        }
        Directory.CreateDirectory(_package);
        LoadInfo();
        ShowPictures();
        SetStatus(null, "Checking the mod...", null);
        Loaded += async (_, _) => await Check();
    }

    // ------------------------------------------------------------------ package.json

    private string InfoFile => Path.Combine(_package, "package.json");

    private void LoadInfo()
    {
        _filling = true;
        try
        {
            var j = File.Exists(InfoFile) ? JsonNode.Parse(File.ReadAllText(InfoFile)) as JsonObject : null;
            WebsiteBox.Text = j?["website"]?.GetValue<string>() ?? "";
            LicenseBox.Text = j?["license"]?.GetValue<string>() ?? "";
            TagsBox.Text = j?["tags"] is JsonArray tags ? string.Join("; ", tags.Select(t => t?.GetValue<string>()).Where(t => !string.IsNullOrWhiteSpace(t))) : "";
            ChangesBox.Text = j?["changes"]?.GetValue<string>() ?? "";
        }
        catch (Exception) { }
        _filling = false;
    }

    private string[] Tags => TagsBox.Text.Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries)
        .Select(t => t.Trim().ToLowerInvariant()).Where(t => t.Length > 0).Distinct().ToArray();

    private void SaveInfo()
    {
        var j = new JsonObject();
        if (!string.IsNullOrWhiteSpace(WebsiteBox.Text)) j["website"] = WebsiteBox.Text.Trim();
        if (!string.IsNullOrWhiteSpace(LicenseBox.Text)) j["license"] = LicenseBox.Text.Trim();
        var tags = Tags;
        if (tags.Length > 0) j["tags"] = new JsonArray(tags.Select(t => (JsonNode)t).ToArray());
        if (!string.IsNullOrWhiteSpace(ChangesBox.Text)) j["changes"] = ChangesBox.Text.Trim();
        try { File.WriteAllText(InfoFile, j.ToJsonString(new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping })); }
        catch (Exception ex) { SetStatus(false, "package.json not saved", ex.Message); }
    }

    private void FieldChanged(object sender, TextChangedEventArgs e)
    {
        if (_filling) return;
        _later.Stop();
        _later.Start();
    }

    private void AddTag(string tag)
    {
        var tags = Tags.ToList();
        if (!tags.Contains(tag))
            tags.Add(tag);
        TagsBox.Text = string.Join("; ", tags);
    }

    // ------------------------------------------------------------------ pictures

    private static BitmapImage Picture(string file)
    {
        if (!File.Exists(file)) return null;
        try
        {
            var b = new BitmapImage();
            b.BeginInit();
            b.CacheOption = BitmapCacheOption.OnLoad;   // (the file stays free: it may be replaced)
            b.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            b.UriSource = new Uri(file);
            b.EndInit();
            b.Freeze();
            return b;
        }
        catch (Exception) { return null; }
    }

    private string ShotsDir => Path.Combine(_package, "screenshots");

    private void ShowPictures()
    {
        var icon = Picture(Path.Combine(_package, "icon.png"));
        IconImage.Source = icon;
        IconEmpty.Visibility = icon == null ? Visibility.Visible : Visibility.Collapsed;
        RemoveIcon.IsEnabled = icon != null;
        var banner = Picture(Path.Combine(_package, "banner.png"));
        BannerImage.Source = banner;
        BannerEmpty.Visibility = banner == null ? Visibility.Visible : Visibility.Collapsed;
        RemoveBanner.IsEnabled = banner != null;
        Shots.ItemsSource = Directory.Exists(ShotsDir)
            ? Directory.GetFiles(ShotsDir).Where(f => f.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase))
                .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).Select(f => new Shot(f, Picture(f))).Where(s => s.Picture != null).ToList()
            : new List<Shot>();
    }

    private static string[] AskPictures(bool many)
    {
        var d = new OpenFileDialog { Filter = "Pictures (*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.png;*.jpg;*.jpeg;*.bmp;*.gif", Multiselect = many };
        return d.ShowDialog() == true ? d.FileNames : Array.Empty<string>();
    }

    // A picture saved as PNG (the package keeps PNG; a JPG screenshot stays a JPG).
    private static void SavePicture(string from, string to)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(to));
        if (Path.GetExtension(from).Equals(Path.GetExtension(to), StringComparison.OrdinalIgnoreCase))
        {
            File.Copy(from, to, overwrite: true);
            return;
        }
        var frame = BitmapDecoder.Create(new Uri(from), BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames[0];
        var png = new PngBitmapEncoder();
        png.Frames.Add(frame);
        using var f = File.Create(to);
        png.Save(f);
    }

    private async void ChooseIconClick(object sender, RoutedEventArgs e) => await Replace("icon.png");
    private async void ChooseBannerClick(object sender, RoutedEventArgs e) => await Replace("banner.png");

    private async Task Replace(string name)
    {
        var f = AskPictures(false).FirstOrDefault();
        if (f == null) return;
        try { SavePicture(f, Path.Combine(_package, name)); }
        catch (Exception ex) { SetStatus(false, $"{name} not saved", ex.Message); return; }
        ShowPictures();
        await Check();
    }

    private async void RemoveIconClick(object sender, RoutedEventArgs e) => await Remove(Path.Combine(_package, "icon.png"));
    private async void RemoveBannerClick(object sender, RoutedEventArgs e) => await Remove(Path.Combine(_package, "banner.png"));
    private async void RemoveShotClick(object sender, RoutedEventArgs e) => await Remove((string)((Button)sender).Tag);

    private async Task Remove(string file)
    {
        try { if (File.Exists(file)) File.Delete(file); }
        catch (Exception ex) { SetStatus(false, "not removed", ex.Message); return; }
        ShowPictures();
        await Check();
    }

    private async void AddShotsClick(object sender, RoutedEventArgs e)
    {
        var files = AskPictures(true);
        if (files.Length == 0) return;
        Directory.CreateDirectory(ShotsDir);
        int n = Directory.GetFiles(ShotsDir).Length;
        try
        {
            foreach (var f in files)
            {
                string ext = Path.GetExtension(f).ToLowerInvariant() is ".jpg" or ".jpeg" ? ".jpg" : ".png";
                string to;
                do to = Path.Combine(ShotsDir, $"{++n:00}{ext}"); while (File.Exists(to));
                SavePicture(f, to);
            }
        }
        catch (Exception ex) { SetStatus(false, "screenshot not added", ex.Message); }
        ShowPictures();
        await Check();
    }

    // ------------------------------------------------------------------ the game's checks and the package

    private async Task<JsonElement?> RunPack(string outFile)
    {
        string report = Path.Combine(Path.GetTempPath(), $"triforge-publish-{Environment.ProcessId}.json");
        try { File.Delete(report); } catch (Exception) { }
        var args = new List<string> { "--pack", _build, "--pack-assets", _package, "--pack-report", report };
        if (outFile == null) args.Add("--pack-dry");
        else { args.Add("--pack-out"); args.Add(outFile); }
        var psi = new ProcessStartInfo(_game) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Path.GetDirectoryName(_game) };
        foreach (var a in args) psi.ArgumentList.Add(a);
        try
        {
            using var p = Process.Start(psi);
            await p.WaitForExitAsync();
            return JsonDocument.Parse(await File.ReadAllTextAsync(report)).RootElement.Clone();
        }
        catch (Exception ex)
        {
            SetStatus(false, "The game could not check the mod", $"{_game}: {ex.Message}");
            return null;
        }
    }

    private static string S(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static IEnumerable<string> L(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array
            ? v.EnumerateArray().Select(x => x.GetString()) : Enumerable.Empty<string>();

    private async Task Check()
    {
        int me = ++_checking;
        var r = await RunPack(null);
        if (me != _checking || r is not { } report) return;   // (a newer check is on its way)
        Show(report);
        bool ok = report.TryGetProperty("ok", out var okv) && okv.ValueKind == JsonValueKind.True;
        int warnings = L(report, "warnings").Count();
        if (_made == null)
            SetStatus(ok ? true : false, ok ? (warnings == 0 ? "Ready to publish" : $"Ready to publish ({warnings} thing(s) the players would miss)")
                                           : "Something stops it: see the checks", null);
        if (_shot != null)
            TakeShot();
    }

    private void Show(JsonElement r)
    {
        var m = r.TryGetProperty("manifest", out var mv) ? mv : default;
        _id = S(m, "id");
        _version = S(m, "version");
        _codeWebsite = S(r, "codeWebsite");
        NameText.Text = S(m, "name") ?? "(no name)";
        SubText.Text = string.Join("   ·   ", new[] { _id, _version != null ? "version " + _version : null, S(m, "author") is { } a ? "by " + a : null }.Where(x => x != null));
        DescText.Text = S(m, "description") ?? "";
        WebsiteHint.Text = _codeWebsite != null
            ? $"empty: the mod's own ({_codeWebsite}, its Website in the code)"
            : "where the players find the mod and report problems (its page, its Discord...)";
        var facts = new List<Fact>();
        void F(string k, string v) { if (!string.IsNullOrWhiteSpace(v)) facts.Add(new Fact(k, v)); }
        F("Id", _id);
        F("Version", _version);
        F("Author", S(m, "author"));
        F("Modding API", S(m, "api"));
        F("Needs", string.Join(", ", L(m, "dependencies")) is { Length: > 0 } d ? d : "no other mod");
        F("Library", S(m, "entry"));
        CodeFacts.ItemsSource = facts;

        var bad = (Brush)FindResource("Bad");
        var badSoft = (Brush)FindResource("BadSoft");
        var warn = (Brush)FindResource("Warn");
        var warnSoft = (Brush)FindResource("WarnSoft");
        var dim = (Brush)FindResource("Dim");
        var lines = L(r, "errors").Select(e => new Line("", bad, badSoft, e))
            .Concat(L(r, "warnings").Select(w => new Line("", warn, warnSoft, w)))
            .Concat(L(r, "notes").Select(n => new Line("", dim, Brushes.Transparent, n))).ToList();
        if (!lines.Any(l => l.Glyph != ""))
            lines.Insert(0, new Line("", (Brush)FindResource("Ok"), new SolidColorBrush(Color.FromArgb(0x1E, 0x6E, 0xDC, 0x78)), "Everything a player looks for is there."));
        Problems.ItemsSource = lines;
    }

    private void SetStatus(bool? ok, string text, string file)
    {
        var color = ok switch { true => (Brush)FindResource("Ok"), false => (Brush)FindResource("Bad"), _ => (Brush)FindResource("Dim") };
        StatusIcon.Text = ok switch { true => "", false => "", _ => "" };
        StatusIcon.Foreground = color;
        StatusText.Text = text;
        StatusText.Foreground = color;
        StatusFile.Text = file ?? "";
    }

    private static string LastFolderFile => Path.Combine(AppContext.BaseDirectory, "publish.json");

    private async void CompileClick(object sender, RoutedEventArgs e)
    {
        _later.Stop();
        SaveInfo();
        string last = null;
        try { last = JsonNode.Parse(File.ReadAllText(LastFolderFile))?["folder"]?.GetValue<string>(); } catch (Exception) { }
        var d = new SaveFileDialog
        {
            Title = "Where to save the mod's .tfmod",
            Filter = "Triforge mod (*.tfmod)|*.tfmod",
            DefaultExt = ".tfmod",
            FileName = $"{_id ?? "mod"}-{_version ?? "1.0.0"}.tfmod",
            InitialDirectory = last != null && Directory.Exists(last) ? last : Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        };
        if (d.ShowDialog(this) != true) return;
        try { File.WriteAllText(LastFolderFile, new JsonObject { ["folder"] = Path.GetDirectoryName(d.FileName) }.ToJsonString()); } catch (Exception) { }

        CompileButton.IsEnabled = false;
        SetStatus(null, "Compiling the .tfmod...", d.FileName);
        var r = await RunPack(d.FileName);
        CompileButton.IsEnabled = true;
        if (r is not { } report) return;
        Show(report);
        bool ok = report.TryGetProperty("ok", out var okv) && okv.ValueKind == JsonValueKind.True;
        _made = ok ? S(report, "package") : null;
        SetStatus(ok, ok ? "The .tfmod is made: ready to share" : "Not made: see the checks", _made);
        OpenFolder.Visibility = _made != null ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OpenFolderClick(object sender, RoutedEventArgs e)
    {
        if (_made != null && File.Exists(_made))
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{_made}\"") { UseShellExecute = true });
    }

    private void CloseClick(object sender, RoutedEventArgs e)
    {
        if (_later.IsEnabled)
        {
            _later.Stop();
            SaveInfo();
        }
        Close();
    }

    // tests: the window's picture, then closed
    private void TakeShot()
    {
        Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () =>
        {
            var root = (FrameworkElement)Content;
            var bmp = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(root);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using (var f = File.Create(_shot))
                png.Save(f);
            // and the whole of what scrolls, beside it (-all.png)
            var all = (FrameworkElement)Scroller.Content;
            var full = new RenderTargetBitmap((int)all.ActualWidth, (int)all.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            var v = new DrawingVisual();
            using (var dc = v.RenderOpen())
            {
                dc.DrawRectangle((Brush)FindResource("PanelSolid"), null, new Rect(0, 0, all.ActualWidth, all.ActualHeight));
                dc.DrawRectangle(new VisualBrush(all), null, new Rect(0, 0, all.ActualWidth, all.ActualHeight));
            }
            full.Render(v);
            var png2 = new PngBitmapEncoder();
            png2.Frames.Add(BitmapFrame.Create(full));
            using (var f = File.Create(Path.ChangeExtension(_shot, null) + "-all.png"))
                png2.Save(f);
            Close();
        });
    }
}
