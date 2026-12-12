using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;

namespace Triforge.Editor.Views;

/// <summary>
/// The database's HUD and Menus &amp; title. The HUD: its parts (the magic meter, the item box, rupees, bombs, arrows,
/// keys, life) where the game has them on its 32 x 5 tiles; a part dragged moves (by whole tiles), clicked shows its
/// place and whether it is shown; kept in the database file and laid out by the game as the HUD goes to the screen
/// (the game's own buffer untouched). Their pictures, and the menus', title's, map's and game over's: the game's
/// sheets of 4 colours, each painted in the Pixel Studio; their words: Texts.
/// </summary>
public sealed partial class DatabaseWindow
{
    private const double kHudCell = 22;
    private HudPart _hudPart = HudPart.Rupees;
    private Dictionary<string, (int, int, bool)> _hudBefore;

    private static string PartName(HudPart p) => p switch
    {
        HudPart.MagicMeter => "Magic meter", HudPart.ItemBox => "Item box", HudPart.Rupees => "Rupees", HudPart.Bombs => "Bombs",
        HudPart.Arrows => "Arrows", HudPart.Keys => "Keys", _ => "Life",
    };

    private static Color PartColour(HudPart p) => p switch
    {
        HudPart.MagicMeter => Color.Parse("#7fd18b"), HudPart.ItemBox => Color.Parse("#f2c17d"), HudPart.Rupees => Color.Parse("#3cb44b"),
        HudPart.Bombs => Color.Parse("#6f9fd8"), HudPart.Arrows => Color.Parse("#c98a5a"), HudPart.Keys => Color.Parse("#d0a03a"), _ => Color.Parse("#e8504a"),
    };

    private (int Dx, int Dy, bool Hidden) HudOf(HudPart p) => _sprites.Hud.TryGetValue(p.ToString(), out var v) ? v : (0, 0, false);

    private void SetHud(HudPart p, int dx, int dy, bool hidden)
    {
        _hudBefore ??= new Dictionary<string, (int, int, bool)>(_sprites.Hud);
        if (dx == 0 && dy == 0 && !hidden) _sprites.Hud.Remove(p.ToString()); else _sprites.Hud[p.ToString()] = (dx, dy, hidden);
    }

    private void PutScreensBack() { if (_hudBefore != null) _sprites.Hud = _hudBefore; }

    // the numbers the HUD is shown with, and the game's HUD drawn with them (null: being made)
    private Engine.HudSample _hudSample = new();
    private Engine.Picture _hudPicture;
    private Engine.HudSample _hudPictureOf;

    /// <summary>The self test reads it: the HUD as the game drew it last.</summary>
    internal Engine.Picture TestHudPicture => _hudPicture;

    // the HUD's picture as the game draws it, made again when the numbers changed
    private void HudPictureFor()
    {
        if (_hudPicture != null && _hudPictureOf == _hudSample) return;
        var want = _hudSample;
        _ = Engine.GameEngine.Hud(want).ContinueWith(t => Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            if (t.Status != TaskStatus.RanToCompletion || want != _hudSample) return;
            _hudPicture = t.Result; _hudPictureOf = want;
            if (_tab == "HUD") ShowHud();
        }));
    }

    // a part of the HUD's picture (tiles), or the picture without the parts
    private static Avalonia.Media.Imaging.WriteableBitmap HudCut(Engine.Picture pic, (int X, int Y, int W, int H)? only)
    {
        var copy = new Engine.Picture(pic.Width, pic.Height);
        var areas = Enum.GetValues<HudPart>().Select(HudDrawings.PartArea).ToList();
        for (int y = 0; y < pic.Height; y++)
            for (int x = 0; x < pic.Width; x++)
            {
                int tx = x / 8, ty = y / 8;
                bool inPart = areas.Any(a => tx >= a.X && tx < a.X + a.Width && ty >= a.Y && ty < a.Y + a.Height);
                bool keep = only is { } o ? tx >= o.X && tx < o.X + o.W && ty >= o.Y && ty < o.Y + o.H : !inPart;
                if (keep) Array.Copy(pic.Bgra, (y * pic.Width + x) * 4, copy.Bgra, (y * pic.Width + x) * 4, 4);
            }
        return Controls.Bitmaps.From(copy);
    }

    private Image HudImage(Avalonia.Media.IImage src, double w, double h)
    {
        var im = new Image { Source = src, Width = w, Height = h, Stretch = Stretch.Fill, IsHitTestVisible = false };
        RenderOptions.SetBitmapInterpolationMode(im, Avalonia.Media.Imaging.BitmapInterpolationMode.None);
        return im;
    }

    // ---------------------------------------------------------------- HUD

    private void ShowHud()
    {
        _tab = "HUD";
        // the HUD's tiles: the game's view's top (256 x 48 pixels), each part a box where it is now
        HudPictureFor();
        var pic = _hudPicture;
        var canvas = new Avalonia.Controls.Canvas { Width = 32 * kHudCell, Height = 6 * kHudCell, Background = Ui.Brush("#4a8a4a"), ClipToBounds = true };
        if (pic != null) canvas.Children.Add(HudImage(HudCut(pic, null), 32 * kHudCell, 6 * kHudCell));
        for (int x = 0; x <= 32; x++) canvas.Children.Add(new Border { Width = 1, Height = 6 * kHudCell, Background = Ui.Brush("#20000000"), [Avalonia.Controls.Canvas.LeftProperty] = x * kHudCell });
        for (int y = 0; y <= 6; y++) canvas.Children.Add(new Border { Height = 1, Width = 32 * kHudCell, Background = Ui.Brush("#20000000"), [Avalonia.Controls.Canvas.TopProperty] = y * kHudCell });
        foreach (var part in Enum.GetValues<HudPart>())
        {
            var (x0, y0, w, h) = HudDrawings.PartArea(part);
            var (dx, dy, hidden) = HudOf(part);
            bool on = part == _hudPart;
            var c = PartColour(part);
            // the part as the game draws it (its name until the game has drawn it)
            Control inside = pic != null
                ? HudImage(new Avalonia.Media.Imaging.CroppedBitmap(HudCut(pic, (x0, y0, w, h)), new PixelRect(x0 * 8, y0 * 8, w * 8, Math.Min(h, 6 - y0) * 8)), w * kHudCell, Math.Min(h, 6 - y0) * kHudCell)
                : new TextBlock { Text = PartName(part), FontSize = 10.5, Foreground = Brushes.White, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(3, 1) };
            var box = new Border
            {
                Width = w * kHudCell, Height = h * kHudCell, CornerRadius = new CornerRadius(4), Cursor = new Cursor(StandardCursorType.SizeAll),
                Background = pic != null ? Brushes.Transparent : new SolidColorBrush(c, hidden ? 0.15 : 0.55),
                BorderBrush = on ? Brushes.White : pic != null ? new SolidColorBrush(c, 0.5) : new SolidColorBrush(c), BorderThickness = new Thickness(on ? 2 : 1),
                Opacity = hidden ? 0.3 : 1,
                Child = inside,
            };
            ToolTip.SetTip(box, PartName(part) + (hidden ? " (hidden)" : ""));
            Avalonia.Controls.Canvas.SetLeft(box, (x0 + dx) * kHudCell);
            Avalonia.Controls.Canvas.SetTop(box, (y0 + dy) * kHudCell);
            Point? from = null;
            var p = part;
            box.PointerPressed += (_, e) => { _hudPart = p; from = e.GetPosition(canvas); e.Pointer.Capture(box); e.Handled = true; };
            box.PointerMoved += (_, e) =>
            {
                if (from is not { } f) return;
                var now = e.GetPosition(canvas);
                Avalonia.Controls.Canvas.SetLeft(box, (x0 + dx) * kHudCell + now.X - f.X);
                Avalonia.Controls.Canvas.SetTop(box, (y0 + dy) * kHudCell + now.Y - f.Y);
            };
            box.PointerReleased += (_, e) =>
            {
                if (from is not { } f) return;
                from = null;
                e.Pointer.Capture(null);
                var now = e.GetPosition(canvas);
                int ndx = Math.Clamp(dx + (int)Math.Round((now.X - f.X) / kHudCell), -x0, 32 - x0 - w);
                int ndy = Math.Clamp(dy + (int)Math.Round((now.Y - f.Y) / kHudCell), -y0, 5 - y0 - Math.Min(h, 5));
                SetHud(p, ndx, ndy, hidden);
                ShowHud();
            };
            canvas.Children.Add(box);
        }
        var (pdx, pdy, phidden) = HudOf(_hudPart);
        var (px, py, _, _) = HudDrawings.PartArea(_hudPart);
        var shown = new CheckBox { Content = "shown", IsChecked = !phidden };
        shown.IsCheckedChanged += (_, _) => { SetHud(_hudPart, pdx, pdy, shown.IsChecked != true); ShowHud(); };
        var back = new Button { Content = "Put the game's back" };
        back.Click += (_, _) => { SetHud(_hudPart, 0, 0, false); ShowHud(); };
        var all = new Button { Content = "The whole HUD as the game's" };
        all.Click += (_, _) => { foreach (var q in Enum.GetValues<HudPart>()) SetHud(q, 0, 0, false); ShowHud(); };
        // the numbers it is shown with (only here: the game shows Link's)
        NumericUpDown Num(string tip, int min, int max, int now, Func<int, Engine.HudSample> with)
        {
            var b = new NumericUpDown { Minimum = min, Maximum = max, Value = now, FormatString = "0", Width = 110 };
            ToolTip.SetTip(b, tip);
            b.ValueChanged += (_, _) => { if (b.Value is decimal d) { _hudSample = with((int)d); HudPictureFor(); } };
            return b;
        }
        var s = _hudSample;
        Control Pair(string label, NumericUpDown box) => new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 0, 18, 8),
            Children = { new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center, Foreground = Ui.Muted }, box },
        };
        var numbers = new WrapPanel
        {
            Children =
            {
                Pair("Hearts", Num("The hearts Link has", 0, 20, s.Hearts, v => _hudSample with { Hearts = v })),
                Pair("of", Num("The hearts he can have", 1, 20, s.Capacity, v => _hudSample with { Capacity = v })),
                Pair("Magic", Num("His magic (of 128)", 0, 128, s.Magic, v => _hudSample with { Magic = v })),
                Pair("Rupees", Num("His rupees", 0, 999, s.Rupees, v => _hudSample with { Rupees = v })),
                Pair("Bombs", Num("His bombs", 0, 99, s.Bombs, v => _hudSample with { Bombs = v })),
                Pair("Arrows", Num("His arrows", 0, 99, s.Arrows, v => _hudSample with { Arrows = v })),
                Pair("Keys", Num("His small keys", 0, 9, s.Keys, v => _hudSample with { Keys = v })),
            },
        };
        // its pictures: the HUD's two sheets of 4 colours, painted in the Pixel Studio
        var paint = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        foreach (var sheet in _sheets.Sprites.Where(x => x.Index is 0x6a or 0x6b))
        {
            var sh = sheet;
            var b = new Button { Content = (sh.Index == 0x6a ? "Paint its pictures (1)" : "Paint its pictures (2): digits, hearts") + (sh.Changed ? "  ●" : "") };
            ToolTip.SetTip(b, "The HUD's sheet of 4 colours, in the Pixel Studio (the digits, the hearts, the frames)");
            b.Click += (_, _) =>
            {
                _sheet = sh; _work = sh.Indexes.ToArray(); _part = PartAt(0, 0);
                if (_palette.SelectedIndex < 0) _palette.SelectedIndex = 0;
                _hudPicture = null;   // (drawn again after)
                OpenStudio(new SheetDoc(this));
            };
            paint.Children.Add(b);
        }
        var page = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = "HUD", Classes = { "title" }, FontSize = 24 },
                new TextBlock { Text = "The top of the screen as the game draws it, in its tiles (8 pixels). Drag a part to move it, click it to change it.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                new Border { CornerRadius = new CornerRadius(10), ClipToBounds = true, HorizontalAlignment = HorizontalAlignment.Left, Child = canvas },
                DetailCard("Shown with", "numbers to see it with (the game shows Link's)", numbers),
                DetailCard("Its pictures", "the digits, hearts, frames and icons", paint),
                DetailCard(PartName(_hudPart), null, new StackPanel
                {
                    Spacing = 8,
                    Children =
                    {
                        RowOf("Place", new TextBlock { Text = $"x {px + pdx}, y {py + pdy}" + (pdx != 0 || pdy != 0 ? $"  (the game's: x {px}, y {py})" : "") + "  ·  drag it", VerticalAlignment = VerticalAlignment.Center }),
                        RowOf("Shown", shown),
                        new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { back, all } },
                    },
                }),
                new TextBlock { Text = "Played with this game data, the game lays its HUD out so (in the overworld and in the rooms; the menus keep theirs).", Foreground = Ui.Muted, FontSize = 12.5, TextWrapping = TextWrapping.Wrap },
            },
        };
        _main.Content = new ScrollViewer { Content = new Border { Padding = new Thickness(18, 14, 18, 18), Child = page } };
    }

    // ---------------------------------------------------------------- Menus & title

    private Engine.GameScreen _screen = Engine.GameScreen.Title;
    private readonly Dictionary<Engine.GameScreen, Engine.Picture> _screens = new();
    private readonly HashSet<Engine.GameScreen> _screensMaking = new();

    /// <summary>The self test reads them: the screens as the game drew them.</summary>
    internal IReadOnlyDictionary<Engine.GameScreen, Engine.Picture> TestScreens => _screens;
    internal void TestScreen(Engine.GameScreen s) { _screen = s; ShowMenus(); }

    private static string ScreenName(Engine.GameScreen s) => s switch
    {
        Engine.GameScreen.Title => "Title", Engine.GameScreen.FileSelect => "File select", Engine.GameScreen.Menu => "Menu",
        Engine.GameScreen.GameOver => "Game over", _ => "The end",
    };

    private static string ScreenWords(Engine.GameScreen s) => s switch
    {
        Engine.GameScreen.Title => "The title as the game shows it after its opening (the sword, the logo, the castle).",
        Engine.GameScreen.FileSelect => "The file select (Start on the title): its frame, the files, copy and erase; its words are drawn in its sheets.",
        Engine.GameScreen.Menu => "The items' menu (Start while playing), with the items of the game file: its frames, the pendants, the equipment.",
        Engine.GameScreen.GameOver => "Game over, as Link has no more hearts: its words and its choices (save and continue, save and quit, continue).",
        _ => "The end: the first of its scenes, after the Triforce (then the other places, the staff roll).",
    };

    // a screen's picture (made by the game once, again after a sheet painted)
    private Control ScreenPicture(Engine.GameScreen s)
    {
        if (_screens.TryGetValue(s, out var pic))
        {
            var im = new Image { Source = Controls.Bitmaps.From(pic), Width = 512, Height = 448, Stretch = Stretch.Fill };
            RenderOptions.SetBitmapInterpolationMode(im, Avalonia.Media.Imaging.BitmapInterpolationMode.None);
            return new Border { CornerRadius = new CornerRadius(10), ClipToBounds = true, HorizontalAlignment = HorizontalAlignment.Left, Child = im };
        }
        if (_screensMaking.Add(s))
            _ = Engine.GameEngine.Screen(s).ContinueWith(t => Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                _screensMaking.Remove(s);
                if (t.Status == TaskStatus.RanToCompletion) _screens[s] = t.Result;
                if (_tab == "Menus" && _screen == s) ShowMenus();
            }));
        return new Border
        {
            Width = 512, Height = 448, CornerRadius = new CornerRadius(10), Background = Ui.MapBack, HorizontalAlignment = HorizontalAlignment.Left,
            Child = new TextBlock { Text = "The game draws it...", Foreground = Ui.Muted, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        };
    }

    /// <summary>The game data's own credits (its scenes' captions, its staff roll in StoryCredits' notation).</summary>
    internal ((string Title, string Name)[] Captions, string[] Staff) GameCredits;

    private static readonly string[] kSceneNames =
    {
        "The king's return", "The loyal sage", "Sahasrahla's homecoming", "Vultures rule the desert", "The bully makes a friend",
        "Your uncle recovers", "Flippers for sale", "The witch and assistant", "Twin lumberjacks", "The flute boy plays again",
        "Venus, queen of faeries", "The dwarven swordsmiths", "The bug-catching kid", "The lost old man", "The forest thief",
        "And the Master Sword sleeps again",
    };

    // the end's credits: each scene shown or not and its caption, the staff roll
    private Control CreditsCard()
    {
        var (gameCaps, gameStaff) = GameCredits;
        if (gameCaps == null || gameStaff == null) return new TextBlock { Text = "This game data has no credits the editor can read.", Foreground = Ui.Muted };
        var more = _sprites.More;
        var scenes = new StackPanel { Spacing = 4 };
        for (int s = 0; s < 16; s++)
        {
            int sc = s;
            var own = more.Captions.GetValueOrDefault(sc);
            var shown = new CheckBox { IsChecked = !more.CreditsSkip.Contains(sc), Width = 30 };
            ToolTip.SetTip(shown, "Shown in the end (else skipped)");
            shown.IsCheckedChanged += (_, _) => { if (shown.IsChecked == true) more.CreditsSkip.Remove(sc); else if (!more.CreditsSkip.Contains(sc)) more.CreditsSkip.Add(sc); Checkpoint(); };
            var title = new TextBox { Text = own?[0] ?? gameCaps[sc].Title, Width = 250, FontSize = 12.5 };
            var name = new TextBox { Text = own?[1] ?? gameCaps[sc].Name, Width = 200, FontSize = 12.5 };
            ToolTip.SetTip(title, "Its caption (small letters: A-Z, ' - ,)");
            ToolTip.SetTip(name, "The name below it (big letters: A-Z, 0-9, ')");
            void Keep()
            {
                string t = (title.Text ?? "").ToUpperInvariant().Trim(), n = (name.Text ?? "").ToUpperInvariant().Trim();
                if (t == gameCaps[sc].Title && n == gameCaps[sc].Name) more.Captions.Remove(sc); else more.Captions[sc] = new[] { t, n };
                Checkpoint();
            }
            title.LostFocus += (_, _) => Keep();
            name.LostFocus += (_, _) => Keep();
            scenes.Children.Add(new StackPanel
            {
                Orientation = Orientation.Horizontal, Spacing = 8,
                Children = { shown, new TextBlock { Text = kSceneNames[sc], Width = 230, VerticalAlignment = VerticalAlignment.Center, FontSize = 12.5 }, title, name },
            });
        }
        var staff = new TextBox
        {
            Text = string.Join("\n", more.Staff ?? gameStaff), AcceptsReturn = true, FontFamily = new FontFamily("Consolas, Menlo, monospace"), FontSize = 12.5,
            Height = 300, TextWrapping = TextWrapping.NoWrap,
        };
        ToolTip.SetTip(staff, "The staff roll, a line each (394)");
        staff.LostFocus += (_, _) =>
        {
            var lines = (staff.Text ?? "").Replace("\r", "").Split('\n').Select(l => l.ToUpperInvariant().TrimEnd()).ToList();
            while (lines.Count < 394) lines.Add("");
            var arr = lines.Take(394).ToArray();
            more.Staff = arr.SequenceEqual(gameStaff) ? null : arr;
            Checkpoint();
        };
        var back = new Button { Content = "Put the game's credits back" };
        back.Click += (_, _) => { more.CreditsSkip.Clear(); more.Captions.Clear(); more.Staff = null; Checkpoint(); ShowMenus(); };
        return new StackPanel
        {
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = "The scenes after the Triforce, each with its caption, then the staff roll.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                scenes,
                new TextBlock { Text = "The staff roll: a line each, 8 pixels, 32 letters at most (centred). A line starting with ~ or ^: other colours; with #: big letters (the line after it is their lower half: leave it empty). At its end the game writes the deaths in each dungeon on the lines 329, 333... 393.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap, FontSize = 12.5 },
                staff,
                back,
            },
        };
    }

    internal void TestCredits(int skip, int scene, string title, string name, int line, string text)
    {
        var more = _sprites.More;
        if (!more.CreditsSkip.Contains(skip)) more.CreditsSkip.Add(skip);
        more.Captions[scene] = new[] { title, name };
        var staff = (more.Staff ?? GameCredits.Staff).ToArray();
        staff[line] = text;
        more.Staff = staff;
        Checkpoint();
        ShowMenus();
    }

    private void ShowMenus()
    {
        _tab = "Menus";
        var tabs = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        foreach (var sc in Enum.GetValues<Engine.GameScreen>())
        {
            var which = sc;
            var b = new Button { Content = ScreenName(sc), Classes = { sc == _screen ? "gold" : "pill" } };
            b.Click += (_, _) => { _screen = which; ShowMenus(); };
            tabs.Children.Add(b);
        }
        var again = new Button { Content = "Draw it again" };
        ToolTip.SetTip(again, "The game draws it again (after a sheet painted)");
        again.Click += (_, _) => { _screens.Remove(_screen); ShowMenus(); };
        var texts = new Button { Content = "Its texts..." };
        ToolTip.SetTip(texts, "The game's messages, on the Texts page");
        texts.Click += (_, _) => ShowCategory("Texts");
        var screenCard = DetailCard(ScreenName(_screen), "as the game draws it", new StackPanel
        {
            Spacing = 10,
            Children =
            {
                tabs,
                new TextBlock { Text = ScreenWords(_screen), Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                ScreenPicture(_screen),
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { again, texts } },
            },
        });
        var wrap = new WrapPanel();
        foreach (var s in _sheets.Sprites.Concat(_sheets.Scenery).Where(s => s.Bits == 2))
        {
            var c = new PixelCanvas { Zoom = 1, ShowGrid = false, IsHitTestVisible = false };
            var colours = new uint[] { 0, 0xFFFFFFFF, 0xFF909090, 0xFF303030 };
            c.Show(s.Indexes, s.Width, s.Height, colours);
            var sheet = s;
            var card = new Border
            {
                Width = 150, Margin = new Thickness(0, 0, 10, 10), CornerRadius = new CornerRadius(12), Background = Ui.Island, Padding = new Thickness(8), Cursor = new Cursor(StandardCursorType.Hand),
                Child = new StackPanel { Spacing = 6, Children = { new Border { Background = Ui.MapBack, CornerRadius = new CornerRadius(8), ClipToBounds = true, Height = 100, Child = c }, new TextBlock { Text = s.Name + (s.Changed ? "  ●" : ""), FontSize = 12.5, FontWeight = FontWeight.Bold }, new TextBlock { Text = "a click: paint it", Foreground = Ui.Muted, FontSize = 11.5 } } },
            };
            card.PointerPressed += (_, e) =>
            {
                e.Handled = true;
                _sheet = sheet; _work = sheet.Indexes.ToArray(); _part = PartAt(0, 0);
                if (_palette.SelectedIndex < 0) _palette.SelectedIndex = 0;
                OpenStudio(new SheetDoc(this));
            };
            wrap.Children.Add(card);
        }
        var page = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = "Menus & title", Classes = { "title" }, FontSize = 24 },
                new TextBlock { Text = "The title, the file select, the menu, game over and the end as the game draws them. Their pictures and the words drawn in them are the game's sheets of 4 colours: a click paints one in the Pixel Studio (its colours: Advanced › Sheets, the HUD's palette), then Draw it again. The messages are the game's texts: Texts.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                screenCard,
                _screen == Engine.GameScreen.Credits ? DetailCard("Credits", "the end's scenes, captions and staff roll", CreditsCard()) : new Panel(),
                DetailCard("Their sheets", "4 colours a pixel, shown here in greys", wrap),
            },
        };
        _main.Content = new ScrollViewer { Content = new Border { Padding = new Thickness(18, 14, 18, 18), Child = page } };
    }

    // ---- the self test's hands
    internal void TestHud(HudPart p, int dx, int dy, bool hidden) => SetHud(p, dx, dy, hidden);
}
