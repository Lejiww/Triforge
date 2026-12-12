using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The database's System page (GD Editor 2, phase 6): the project's name and its title screen - the game's own, a
/// simple one with the project's name (an empty project's by default), or a picture of its own (a PNG, copied beside
/// the game data on Save). Kept in zelda3_database.json ("system") and the project's file (its name).
/// </summary>
public sealed partial class DatabaseWindow
{
    private Func<string> _projectName;
    private Action<string> _setProjectName;
    private bool _projectEmpty;

    /// <summary>The project's name (read, written) and its kind (an empty project: a simple title by default).</summary>
    internal void UseProject(Func<string> name, Action<string> setName, bool empty) { _projectName = name; _setProjectName = setName; _projectEmpty = empty; }

    private static readonly (string Mode, string Name, string Words)[] kTitles =
    {
        ("game", "The game's title", "The triforce, the logo and the sword, then the story told while it waits"),
        ("simple", "A simple title", "The project's name on a plain screen, waiting for Start"),
        ("picture", "A picture of yours", "Your own picture (a PNG, as big as the screen: 256 x 224 or more), waiting for Start"),
    };

    /// <summary>The title shown now: the database's choice, else the project's default.</summary>
    private string TitleNow => _sprites?.More.TitleMode is { Length: > 0 } m ? m : _projectEmpty ? "simple" : "game";

    private void ShowSystem()
    {
        _tab = "System";
        var page = new StackPanel { Spacing = 12, MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left };
        page.Children.Add(new TextBlock { Text = "System", Classes = { "title" }, FontSize = 24 });
        page.Children.Add(new TextBlock { Text = "The project's name and the first screen the player sees.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap });
        if (_sprites == null) { _main.Content = new ScrollViewer { Content = new Border { Padding = new Thickness(18, 14, 18, 18), Child = page } }; return; }

        var choices = new StackPanel { Spacing = 8 };
        var picRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        var picName = new TextBlock { Foreground = Ui.Muted, VerticalAlignment = VerticalAlignment.Center };

        // the name
        var name = new TextBox { Text = _projectName?.Invoke() ?? "", Width = 360, MaxLength = 40, IsEnabled = _setProjectName != null, HorizontalAlignment = HorizontalAlignment.Left };
        var preview = new Border { Width = 384, Height = 336, Background = new SolidColorBrush(Color.FromRgb(22, 13, 19)), ClipToBounds = true };
        name.TextChanged += (_, _) => { if (_setProjectName != null && name.Text != _projectName()) { _setProjectName(name.Text ?? ""); FillPreview(); } };
        _systemName = name;
        page.Children.Add(DetailCard("The project's name", "on the simple title, in the launcher's list", name));

        // the title
        var pick = new Button { Content = "Choose a picture..." };
        pick.Click += async (_, _) => await ChooseTitlePicture();
        picRow.Children.Add(pick);
        picRow.Children.Add(picName);
        void FillPreview()
        {
            string mode = TitleNow;
            picName.Text = _sprites.More.TitlePicture is { } p ? Path.GetFileName(p) : "(none yet)";
            picRow.IsVisible = mode == "picture";
            if (mode == "picture" && _sprites.More.TitlePicture is { } file && File.Exists(file))
            {
                try { preview.Child = new Image { Source = new Bitmap(file), Stretch = Stretch.Fill }; }
                catch (Exception) { preview.Child = new TextBlock { Text = "The picture could not be read.", Foreground = Ui.Muted, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; }
            }
            else if (mode == "game")
                preview.Child = new TextBlock { Text = "The game's own title", Foreground = Ui.Muted, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            else
                preview.Child = new Grid
                {
                    RowDefinitions = new RowDefinitions("34*,Auto,30*,Auto,22*"),
                    Children =
                    {
                        Row(new TextBlock { Text = _projectName?.Invoke() is { Length: > 0 } n ? n : "My game", FontSize = 30, FontWeight = FontWeight.Bold, Foreground = new SolidColorBrush(Color.FromRgb(240, 196, 120)), HorizontalAlignment = HorizontalAlignment.Center, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center }, 1),
                        Row(new TextBlock { Text = "Press Start", FontSize = 13, Foreground = new SolidColorBrush(Color.FromRgb(235, 222, 214)), HorizontalAlignment = HorizontalAlignment.Center }, 3),
                    },
                };
            _systemPreview = preview;
        }
        static Control Row(Control c, int r) { Grid.SetRow(c, r); return c; }
        foreach (var (mode, title, words) in kTitles)
        {
            var b = new RadioButton { GroupName = "title", IsChecked = TitleNow == mode, Content = new StackPanel { Children = { new TextBlock { Text = title, FontWeight = FontWeight.SemiBold }, new TextBlock { Text = words, Foreground = Ui.Muted, FontSize = 12.5 } } } };
            string m = mode;
            b.IsCheckedChanged += (_, _) => { if (b.IsChecked == true && TitleNow != m) { _sprites.More.TitleMode = m; FillPreview(); } };
            _titleButtons[m] = b;
            choices.Children.Add(b);
        }
        choices.Children.Add(picRow);
        FillPreview();
        var body = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 18, Children = { choices, preview } };
        page.Children.Add(DetailCard("The title screen", _projectEmpty ? "an empty project: a simple title unless chosen" : "the real game: the game's unless chosen", body));

        // the system's music and sounds (RPG Maker's System tab): the game's tracks and effects for those moments, each changed on its page
        var sys = new WrapPanel();
        void Link(string what, string page, int id, bool music)
        {
            bool own = music ? _sprites.Music.ContainsKey(id) : _sprites.Sounds.ContainsKey(id);
            var b = new Button { Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(12, 6), Content = new StackPanel { Children = { new TextBlock { Text = what, FontWeight = FontWeight.SemiBold }, new TextBlock { Text = own ? "your file" : "the game's", Foreground = own ? Ui.Gold : Ui.Muted, FontSize = 12 } } } };
            ToolTip.SetTip(b, $"Change it on the {page} page");
            b.Click += (_, _) => { if (music) _track = id; else _effect = id; ShowCategory(page); };
            sys.Children.Add(b);
        }
        Link("Title", "Music", (int)Triforge.Api.MusicTrack.Title, true);
        Link("File select", "Music", (int)Triforge.Api.MusicTrack.FileSelect, true);
        Link("Boss battle", "Music", (int)Triforge.Api.MusicTrack.Boss, true);
        Link("Boss beaten", "Music", (int)Triforge.Api.MusicTrack.BossBeaten, true);
        Link("Item fanfare", "Music", (int)Triforge.Api.MusicTrack.Fanfare, true);
        Link("Menu cursor", "Sounds", (int)Triforge.Api.SoundEffect.MenuCursor, false);
        Link("Menu open", "Sounds", (int)Triforge.Api.SoundEffect.MenuOpen, false);
        Link("Menu close", "Sounds", (int)Triforge.Api.SoundEffect.MenuClose, false);
        Link("Error", "Sounds", (int)Triforge.Api.SoundEffect.Error, false);
        Link("Low health", "Sounds", (int)Triforge.Api.SoundEffect.LowHealthBeep, false);
        Link("Item got", "Sounds", (int)Triforge.Api.SoundEffect.ItemGet, false);
        Link("Secret found", "Sounds", (int)Triforge.Api.SoundEffect.Secret, false);
        page.Children.Add(DetailCard("System music and sounds", "the game's for these moments; a click: its page, to play a file of yours instead", sys));
        _main.Content = new ScrollViewer { Content = new Border { Padding = new Thickness(18, 14, 18, 18), Child = page } };
    }

    private TextBox _systemName;
    private Border _systemPreview;
    private readonly Dictionary<string, RadioButton> _titleButtons = new();

    /// <summary>The self test's: a picture taken instead of the file dialog.</summary>
    internal string TestTitlePicture;

    private async Task ChooseTitlePicture()
    {
        string path = TestTitlePicture;
        if (path == null)
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "The title's picture", AllowMultiple = false, FileTypeFilter = new[] { new FilePickerFileType("PNG picture") { Patterns = new[] { "*.png" } } } });
            if (files.Count == 0) return;
            path = files[0].TryGetLocalPath();
        }
        if (path == null || !File.Exists(path)) return;
        _sprites.More.TitlePicture = path;
        _sprites.More.TitleMode = "picture";
        ShowSystem();
    }

    // ---- the self test's hands
    internal void TestTitle(string mode) { if (_titleButtons.TryGetValue(mode, out var b)) b.IsChecked = true; }
    internal void TestProjectName(string name) { if (_systemName != null) _systemName.Text = name; }
    internal Task TestChooseTitlePicture(string path) { TestTitlePicture = path; return ChooseTitlePicture(); }
    internal string TestTitleMode => _sprites?.More.TitleMode;
}
