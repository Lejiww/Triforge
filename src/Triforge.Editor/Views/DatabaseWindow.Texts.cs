using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The database's Texts and Link. Texts: every message of the game (searched by words or number), changed with the
/// game's notation, shown in the game's own text box (the editor's text window, moved here; Ctrl+M opens it at a
/// message). Link: his pictures playing, the tunic shown and its colours, his .zspr, his moves - each of the game's
/// animations of him as a card, its pictures painted in the Pixel Studio (his sheet's tiles: every move using them
/// follows); his whole sheet. His moves' timing and their number are the game's own.
/// </summary>
public sealed partial class DatabaseWindow
{
    private GameTexts _texts;
    private Func<int, string> _textUsedBy;
    private readonly Dictionary<GameTexts, Dictionary<int, string>> _textsBefore = new();
    private Func<string, Task<GameTexts>> _textsIn;
    private TextsWindow _textsEditor;
    private int _textMessage;

    /// <summary>The game's texts, given by the editor's window.</summary>
    internal void UseTexts(GameTexts texts, Func<int, string> usedBy, Func<string, Task<GameTexts>> textsIn = null)
    {
        _texts = texts;
        _textUsedBy = usedBy;
        _textsIn = textsIn;
        _textsBefore[texts] = texts.Snapshot();
    }

    // (every language changed in the window put back as it was)
    private void PutTextsBack() { foreach (var (t, before) in _textsBefore) t.Restore(before); }

    private static string LanguageName(string code) => code switch
    {
        "us" => "English (USA)", "en" => "English (Europe)", "uk" => "English (Europe)", "fr" => "French", "fr-c" => "French (Canada)",
        "de" => "German", "es" => "Spanish", "it" => "Italian", "nl" => "Dutch", "sv" => "Swedish", "ru" => "Russian", "pl" => "Polish", "pt" => "Portuguese",
        "jp" or "ja" => "Japanese", "redux" => "English (Redux)", _ => code,
    };

    /// <summary>The texts edited in another language of the game data (the Texts page shown again in it).</summary>
    internal async Task TextsLanguage(string lang)
    {
        if (_textsIn == null || _texts?.Language == lang) return;
        _textsEditor?.Flush();
        var t = await _textsIn(lang);
        _texts = t;
        if (!_textsBefore.ContainsKey(t)) _textsBefore[t] = t.Snapshot();
        _textsEditor?.StopEditing();
        _textsEditor = null;
        if (_cat == "Texts") ShowTexts();
    }

    /// <summary>A category shown at a message (Texts) or a thing.</summary>
    /// <summary>A sprite's page at its words and gifts (a scene's "The game's gift" line: its person).</summary>
    public void ShowPerson(int sprite)
    {
        if (_sprites?.All.FirstOrDefault(x => x.Id == sprite) is not { } s) { ShowCategory("People"); return; }
        _spr = s;
        _detailTab = "Says";
        ShowCategory(kCategories.FirstOrDefault(c => c.Kinds?.Contains(s.Kind) == true)?.Name ?? "People");
    }

    public void ShowCategory(string name, int message)
    {
        _textMessage = message;
        if (name == "Person") { ShowPerson(message); return; }
        if (name == "Attacks") { _detailTab = "Attacks"; name = "Enemies"; }   // (the enemies at their tab Attacks)
        if (name == "Texts" && _textsEditor != null) _textsEditor.Show(message);
        ShowCategory(name);
    }

    private void ShowTexts()
    {
        _tab = "Texts";
        if (_texts == null) { _main.Content = new TextBlock { Text = "The game's texts could not be read.", Margin = new Thickness(20) }; return; }
        _textsEditor ??= new TextsWindow(_texts, _textMessage, _textUsedBy);
        var head = new StackPanel
        {
            Spacing = 4, Margin = new Thickness(18, 14, 18, 10),
            Children =
            {
                new TextBlock { Text = "Texts", Classes = { "title" }, FontSize = 24 },
                new TextBlock { Text = $"{_texts.Count} messages: what people say, the signs, the menus' words. Shown in the game's own text box.", Foreground = Ui.Muted },
            },
        };
        // the game data's languages (each its own messages, written on Save)
        if (Engine.GameEngine.Languages.Count > 1 && _textsIn != null)
        {
            var langs = Engine.GameEngine.Languages.ToList();
            var pick = new ComboBox { ItemsSource = langs.Select(LanguageName).ToList(), SelectedIndex = Math.Max(0, langs.IndexOf(_texts.Language)), MinWidth = 200, FontSize = 13 };
            pick.SelectionChanged += (_, _) => { if (pick.SelectedIndex >= 0) _ = TextsLanguage(langs[pick.SelectedIndex]); };
            ToolTip.SetTip(pick, "The game data holds its texts in several languages: each is changed here, the game plays the one its player chose.");
            head.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 6, 0, 0), Children = { new TextBlock { Text = "Language", VerticalAlignment = VerticalAlignment.Center }, pick } });
        }
        var d = new DockPanel();
        d.Children.Add(Docked(head, Dock.Top));
        d.Children.Add(Detach(_textsEditor.Body));
        _main.Content = d;
    }

    // ---------------------------------------------------------------- Link

    private DispatcherTimer _lkTimer;
    private int _lkTick;

    private async void ShowLink()
    {
        _tab = "Link";
        _lkTimer?.Stop();
        if (_link.Poses == null)
        {
            _main.Content = new TextBlock { Text = "Getting his moves: the game plays him a moment...", Foreground = Ui.Muted, Margin = new Thickness(20) };
            await LoadPoses();
            if (_cat != "Link") return;
        }
        var poses = _link.Poses ?? new List<LinkPose>();
        var cols = LkColours();
        // his preview: the first move playing
        var play = new PixelCanvas { Zoom = 3, ShowGrid = false, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var first = poses.FirstOrDefault(p => p.Frames.Count > 1) ?? poses.FirstOrDefault();
        void Frame()
        {
            if (first == null || first.Frames.Count == 0) return;
            var f = first.Frames[_lkTick++ % first.Frames.Count];
            play.ShowColours(f.Draw(_link.Indexes, _ => LkColours()), f.Width, f.Height);
        }
        Frame();
        _lkTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(8000.0 / 60) };
        _lkTimer.Tick += (_, _) => { if (_cat == "Link") Frame(); else _lkTimer.Stop(); };
        _lkTimer.Start();
        var paint = StudioButton("Paint his sheet", () => { _lkPose = null; OpenStudio(new LinkDoc(this)); });
        var zin = new Button { Content = "Import .zspr..." };
        zin.Click += async (_, _) => { await LkImportZspr(); ShowLink(); };
        var zout = new Button { Content = "Save as .zspr..." };
        zout.Click += async (_, _) => await LkSaveZspr();
        int hearts = _sprites.Start.Hearts ?? 3;
        var head = new DockPanel();
        head.Children.Add(Docked(new Border { Width = 150, Height = 130, CornerRadius = new CornerRadius(12), Background = Ui.MapBack, Child = play }, Dock.Left));
        head.Children.Add(new StackPanel
        {
            Margin = new Thickness(16, 6, 0, 0), Spacing = 4,
            Children =
            {
                new TextBlock { Text = "Link", Classes = { "title" }, FontSize = 26 },
                new TextBlock { Text = $"The hero · {hearts} hearts at the start (Game start)", Foreground = Ui.Muted, FontSize = 14 },
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 8, 0, 0), Children = { paint, zin, zout } },
            },
        });
        // his tunic: the colours shown
        var mails = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        string[] names = { "Green mail", "Blue mail", "Red mail", "Bunny" };
        for (int m = 0; m < 4; m++)
        {
            int k = m;
            var b = new Avalonia.Controls.Primitives.ToggleButton { Content = names[m], Classes = { "pill" }, IsChecked = _lkMail == m, Background = Ui.Bg };
            b.Click += (_, _) => { _lkMail = k; ShowLink(); };
            mails.Children.Add(b);
        }
        var tunic = new StackPanel { Spacing = 8, Children = { mails, MailColours(ShowLink), new TextBlock { Text = "A click on a colour chooses it, its #RRGGBB changes it in the game. The gloves' colours: Advanced › Link's sheet.", Foreground = Ui.Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap } } };
        // his moves
        var moves = new WrapPanel();
        foreach (var p in poses)
        {
            var pose = p;
            var c = new PixelCanvas { ShowGrid = false, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Center };
            if (p.Frames.FirstOrDefault() is { } f0) { c.Zoom = Math.Max(1, 40 / Math.Max(f0.Width, f0.Height)); c.ShowColours(f0.Draw(_link.Indexes, _ => cols), f0.Width, f0.Height); }
            var card = new Border
            {
                Width = 120, Margin = new Thickness(0, 0, 8, 8), CornerRadius = new CornerRadius(12), Background = Ui.Bg, Padding = new Thickness(6, 10), Cursor = new Cursor(StandardCursorType.Hand),
                Child = new StackPanel
                {
                    Spacing = 4,
                    Children =
                    {
                        new Border { Height = 48, Child = c },
                        new TextBlock { Text = p.Name, FontWeight = FontWeight.Bold, FontSize = 12.5, HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap },
                        new TextBlock { Text = p.Frames.Count == 1 ? "1 picture" : $"{p.Frames.Count} pictures", Foreground = Ui.Muted, FontSize = 11.5, HorizontalAlignment = HorizontalAlignment.Center },
                    },
                },
            };
            ToolTip.SetTip(card, "A click: paint its pictures in the Pixel Studio");
            card.PointerPressed += (_, e) => { e.Handled = true; _lkPose = pose; _lkFrame = pose.Frames.FirstOrDefault(); OpenStudio(new LinkDoc(this)); };
            moves.Children.Add(card);
        }
        var page = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                head,
                DetailCard("His tunic in", "the colours shown", tunic),
                DetailCard("His moves", "each is the game's animation of him: a click paints its pictures (his sheet's tiles: the moves sharing them follow)", moves),
                DetailCard("How fast", "pixels a frame (60 frames a second)", LinkSpeeds()),
                DetailCard("His sword's beam", "the beam a swing sends", SwordBeam()),
                new TextBlock { Text = "His moves' timing and how many pictures they have are the game's own.", Foreground = Ui.Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap },
            },
        };
        ShowPage(page);
    }

    // Link's speeds: the game's speed settings (kSpeedMod), straight and diagonal; the diagonal follows the straight one
    private static readonly (string Name, int Index, string What)[] kSpeeds =
    {
        ("Walking", 0, "on the ground"), ("Dashing", 16, "with the Pegasus boots"),
        ("Slowed", 12, "lifting, the sword charged, in grass or shallow water"), ("Dashing slowed", 22, "with the boots in grass or shallow water"),
    };

    private Control LinkSpeeds()
    {
        var more = _sprites.More;
        var game = _sprites.OriginalSpeeds;
        more.Speeds ??= game.ToArray();
        var rows = new StackPanel { Spacing = 8 };
        foreach (var (name, i, what) in kSpeeds)
        {
            var box = new NumericUpDown { Minimum = 0.0625m, Maximum = 15m, Increment = 0.0625m, Value = more.Speeds[i] / 16m, FormatString = "0.####", Width = 150 };
            var note = new TextBlock { Foreground = Ui.Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            void Note() => note.Text = what + (more.Speeds[i] != game[i] ? $" · the game's: {game[i] / 16.0:0.####}" : "");
            Note();
            box.ValueChanged += (_, _) =>
            {
                if (box.Value is not decimal d) return;
                int v = Math.Clamp((int)Math.Round(d * 16), 1, 255);
                more.Speeds[i] = v;
                // the diagonal: as the game's to its straight one
                more.Speeds[i + 1] = Math.Clamp((int)Math.Round(v * (double)game[i + 1] / Math.Max(1, game[i])), 1, 255);
                Note();
            };
            rows.Children.Add(RowOf(name, new StackPanel { Orientation = Orientation.Horizontal, Children = { box, note } }));
        }
        var back = new Button { Content = "The game's speeds" };
        back.Click += (_, _) => { more.Speeds = game.ToArray(); ShowLink(); };
        rows.Children.Add(back);
        return rows;
    }

    private Control SwordBeam()
    {
        var more = _sprites.More;
        string[] from = { "The game's (from the Master Sword)", "No sword", "From the fighter's sword", "From the Master Sword", "From the tempered sword", "Only the golden sword" };
        var box = new ComboBox { ItemsSource = from, SelectedIndex = more.BeamFrom + 1, HorizontalAlignment = HorizontalAlignment.Stretch };
        box.SelectionChanged += (_, _) => more.BeamFrom = box.SelectedIndex - 1;
        var any = new CheckBox { Content = "Whatever his hearts (the game's: only with his hearts full, but half a heart)", IsChecked = more.BeamAnyHealth };
        any.IsCheckedChanged += (_, _) => more.BeamAnyHealth = any.IsChecked == true;
        return new StackPanel { Spacing = 8, Children = { RowOf("Sent", box), any } };
    }

    // ---- the self test's hands
    internal void TestTypeText(string t) => _textsEditor?.TestEdit(t);
    internal void TestForgetPictures() { _sprPictures.Clear(); }
}
