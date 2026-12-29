using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The database's window, made over (2026-11-16, the mockup validated): what the game is made of, tidied by what it is in
/// the game and not by the Super Nintendo's formats. A rail of categories at the left (Characters: Link, Enemies,
/// Bosses, People, Traps...; Advanced: the sheets, colours, graphics sets, own looks, other sprites), Simple / Advanced
/// at the top (Advanced shows the game's numbers in hexadecimal and its technical pages), a search over everything, OK
/// and Cancel. A category of characters: its cards (each sprite as the game draws it, its hit points; a dot when
/// changed), the one chosen at the right with its tabs (Look: its pictures, its own look and animations; Stats: its life
/// and its touch in plain words).
/// </summary>
public sealed partial class DatabaseWindow
{
    private sealed record Category(string Name, string Section, ActorKind[] Kinds, string Help);

    private static readonly Category[] kCategories =
    {
        new("Link", "Characters", null, "Link's pictures, his colours, his poses"),
        new("Enemies", "Characters", new[] { ActorKind.Enemy }, "The game's enemies"),
        new("Bosses", "Characters", new[] { ActorKind.Boss }, "The dungeons' guardians and their parts"),
        new("People", "Characters", new[] { ActorKind.Npc }, "People and animals of the world"),
        new("Traps", "Characters", new[] { ActorKind.Hazard }, "Sparks, rollers, laser eyes, spike blocks..."),
        new("Items", "Things", null, "Link's items: the magic they take, the swords' damage"),
        new("Drops", "Things", null, "What defeated enemies leave: the game's seven prize packs"),
        new("Shops", "Things", null, "What the shops sell, and at what price"),
        new("Dungeons", "World", null, "The dungeons: their boss, their reward, their rooms"),
        new("Places", "World", null, "The places' graphics: the overworld's scenery sheets"),
        new("Game start", "World", null, "What a new game file begins with"),
        new("Story", "World", null, "The game's story as switches and variables, and its gates"),
        new("Common events", "World", null, "Commands any event calls, or that run on their own"),
        new("Tilesets", "World", null, "Tiles of your own from a PNG, each with its type"),
        new("Music", "Sound", null, "The game's music tracks, played from your own files"),
        new("Sounds", "Sound", null, "The game's sound effects, played from your own files"),
        new("System", "Screens", null, "The project's name and its title screen"),
        new("Resources", "Screens", null, "Your own files: music, sounds, pictures, tilesets; where each is used"),
        new("HUD", "Screens", null, "The top of the screen: its parts' places"),
        new("Menus & title", "Screens", null, "The pictures of the HUD, the menus, the title, the file select"),
        new("Texts", "Screens", null, "Every message of the game, in its own text box"),
        new("Link's sheet", "Advanced", null, "Link's whole sheet, his poses, his gloves' colours, a .zspr"),
        new("Sheets", "Advanced", null, "The game's sheets of pictures (8 x 8 tiles)"),
        new("Colours", "Advanced", null, "The game's palettes"),
        new("Graphics sets", "Advanced", null, "Which sheets a map loads for its sprites"),
        new("Own looks", "Advanced", null, "Sprites and effects given pictures and animations of their own"),
        new("Other sprites", "Advanced", new[] { ActorKind.Pickup, ActorKind.Prop, ActorKind.Projectile, ActorKind.Effect, ActorKind.Weapon, ActorKind.Spell, ActorKind.Player }, "Things to pick up, things of the world, shots, effects"),
    };

    private readonly ContentControl _main = new();
    private readonly StackPanel _rail = new() { Spacing = 2 };
    private readonly Dictionary<string, Border> _railItems = new();
    private readonly List<Control> _advancedOnly = new();
    private readonly TextBox _dbSearch = new() { Classes = { "search" }, Watermark = "Search everything: octorok, soldier, Link...", Width = 360, VerticalAlignment = VerticalAlignment.Center };
    private readonly ToggleButton _simpleButton = new() { Content = "Simple", Classes = { "pill" }, IsChecked = true };
    private readonly ToggleButton _advancedButton = new() { Content = "Advanced", Classes = { "pill" } };
    private bool _advanced;
    private string _cat = "Enemies";
    private string _detailTab = "Look";
    private readonly Dictionary<int, IImage> _sprPictures = new();
    private readonly List<int> _sprPictureQueue = new();
    private bool _sprPictureWorking;
    private readonly DispatcherTimer _previewTimer = new() { Interval = TimeSpan.FromMilliseconds(8000.0 / 60) };
    private int _previewFrame;
    private PixelCanvas _cardPreview;
    private ScrollViewer _anCenterHost, _anRightHost;   // where the own look's parts live on the Own looks page

    private Control Shell(string dataName)
    {
        // the head: the name, Simple / Advanced, the search, Cancel and OK
        var title = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 10, VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                Ui.Icon(Ui.Database, 22, Ui.Gold),
                new TextBlock { Text = "Database", Classes = { "title" }, FontSize = 20, VerticalAlignment = VerticalAlignment.Center },
                new TextBlock { Text = dataName, Foreground = Ui.Muted, FontSize = 13, VerticalAlignment = VerticalAlignment.Center },
            },
        };
        _simpleButton.Click += (_, _) => SetAdvanced(false);
        _advancedButton.Click += (_, _) => SetAdvanced(true);
        ToolTip.SetTip(_simpleButton, "What the game is made of, in plain words");
        ToolTip.SetTip(_advancedButton, "The game's numbers too (hexadecimal), and its technical pages: sheets, colours, graphics sets...");
        var mode = new Border { Background = Ui.Island, CornerRadius = new CornerRadius(999), Padding = new Thickness(3), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0),
            Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, Children = { _simpleButton, _advancedButton } } };
        _dbSearch.TextChanged += (_, _) => SearchChanged();
        // (no default or cancel button: Enter and Escape belong to the text boxes; Escape out of them: Cancel, the window's keys)
        var ok = new Button { Content = "OK", Classes = { "gold" }, MinWidth = 70, HorizontalContentAlignment = HorizontalAlignment.Center };
        var cancel = new Button { Content = "Cancel", MinWidth = 80, HorizontalContentAlignment = HorizontalAlignment.Center };
        ok.Click += (_, _) => Accept();
        cancel.Click += (_, _) => Close();
        var right = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center, Children = { _dbSearch, cancel, ok } };
        var head = new DockPanel { Margin = new Thickness(18, 12, 16, 12) };
        head.Children.Add(Docked(right, Dock.Right));
        head.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { title, mode } });

        // the rail
        string section = null;
        foreach (var c in kCategories)
        {
            if (c.Section != section)
            {
                section = c.Section;
                var h = new TextBlock { Text = section.ToUpperInvariant(), FontSize = 11, Foreground = Ui.Muted, FontWeight = FontWeight.Bold, Margin = new Thickness(10, 14, 0, 4) };
                _rail.Children.Add(h);
                if (section == "Advanced") _advancedOnly.Add(h);
            }
            var item = RailItem(c);
            _rail.Children.Add(item);
            if (c.Section == "Advanced") _advancedOnly.Add(item);
        }
        var rail = new Border { Width = 186, Background = Ui.Head, Child = new ScrollViewer { Content = new Border { Padding = new Thickness(6, 0, 6, 12), Child = _rail } } };

        var body = new DockPanel();
        body.Children.Add(Docked(rail, Dock.Left));
        body.Children.Add(_main);
        var root = new DockPanel { Background = Ui.Bg };
        root.Children.Add(Docked(new Border { Background = Ui.Head, Child = head }, Dock.Top));
        root.Children.Add(body);
        _previewTimer.Tick += (_, _) => PreviewTick();
        SetAdvanced(false);
        return new Panel { Children = { root, _studioLayer } };
    }

    private static Control Docked(Control c, Dock d) { DockPanel.SetDock(c, d); return c; }

    private Border RailItem(Category c)
    {
        Control icon = c.Name switch
        {
            "Sheets" => Ui.Icon(Ui.Grid, 18),
            "Colours" => Ui.Icon(Ui.Fill, 18),
            "Graphics sets" => Ui.Icon(Ui.Database, 18),
            "Own looks" => Ui.Icon(Ui.Pencil, 18),
            "Game start" => Ui.Icon(Ui.Star, 18),
            "Story" => Ui.Icon(Ui.Lock, 18),
            "Common events" => Ui.Icon(Ui.Switch, 18),
            "Tilesets" => Ui.Icon(Ui.Grid, 18),
            "Items" => Ui.Icon(Ui.Edit, 18),
            "Shops" => Ui.Icon(Ui.Chest, 18),
            "Dungeons" => Ui.Icon(Ui.Door, 18),
            "Places" => Ui.Icon(Ui.Map, 18),
            "Music" => Ui.Icon(Ui.Star, 18),
            "Sounds" => Ui.Icon(Ui.Talk, 18),
            "System" => Ui.Icon(Ui.Star, 18),
            "Resources" => Ui.Icon(Ui.Database, 18),
            "HUD" => Ui.Icon(Ui.Grid, 18),
            "Menus & title" => Ui.Icon(Ui.Database, 18),
            "Texts" => Ui.Icon(Ui.Talk, 18),
            "Link's sheet" => Ui.Icon(Ui.Grid, 18),
            "Drops" => new Border { Width = 22, Height = 22, Child = RailPicture(c) },
            "Other sprites" => Ui.Icon(Ui.Star, 18),
            _ => new Border { Width = 22, Height = 22, Child = RailPicture(c) },
        };
        var item = new Border
        {
            CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 7), Cursor = new Cursor(StandardCursorType.Hand), Background = Brushes.Transparent,
            Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { icon, new TextBlock { Text = c.Name, FontSize = 14, VerticalAlignment = VerticalAlignment.Center } } },
        };
        ToolTip.SetTip(item, c.Help);
        item.PointerEntered += (_, _) => { if (_cat != c.Name) item.Background = Ui.Island; };
        item.PointerExited += (_, _) => { if (_cat != c.Name) item.Background = Brushes.Transparent; };
        item.PointerPressed += (_, e) => { e.Handled = true; _dbSearch.Text = ""; ShowCategory(c.Name); };
        _railItems[c.Name] = item;
        return item;
    }

    // a category's little picture: one of its sprites (Link: Link)
    private Control RailPicture(Category c)
    {
        int id = c.Name switch { "Enemies" => 0x08, "Bosses" => 0x53, "People" => 0x73, "Traps" => 0x7e, "Other sprites" => 0xd9, "Drops" => 0xda, _ => -1 };
        var holder = new Panel();
        if (c.Name == "Link") { holder.Children.Add(Ui.Icon(Ui.Star, 18)); return holder; }
        if (id >= 0) SpritePicture(id, holder, 22);
        return holder;
    }

    /// <summary>Simple (plain words) or Advanced (the game's numbers, the technical pages).</summary>
    public void SetAdvanced(bool on)
    {
        _advanced = on;
        Engine.FramePicture.Technical = on;
        _simpleButton.IsChecked = !on;
        _advancedButton.IsChecked = on;
        foreach (var c in _advancedOnly) c.IsVisible = on;
        if (!on && kCategories.FirstOrDefault(c => c.Name == _cat)?.Section == "Advanced") ShowCategory("Enemies");
        else if (_main.Content != null && _cat.Length > 0) { _textsEditor?.Reshow(); ShowCategory(_cat); }
        else if (_main.Content != null) SearchChanged();   // (the search's page: what it finds in words, or with their numbers)
    }

    private static Category CategoryOf(string name) => kCategories.FirstOrDefault(c => c.Name == name);

    /// <summary>A category shown in the window's body.</summary>
    public void ShowCategory(string name)
    {
        _cat = name;
        foreach (var (k, b) in _railItems)
        {
            b.Background = k == name ? Ui.Gold : Brushes.Transparent;
            if (b.Child is StackPanel sp && sp.Children.LastOrDefault() is TextBlock t) { t.Foreground = k == name ? Ui.GoldInk : Ui.Cream; t.FontWeight = k == name ? FontWeight.ExtraBold : FontWeight.Normal; }
        }
        _previewTimer.Stop();
        var cat = CategoryOf(name);
        switch (name)
        {
            case "Link": ShowLink(); return;
            case "Link's sheet": ShowTabPage("Link"); return;
            case "Texts": ShowTexts(); return;
            case "Drops": ShowDrops(); return;
            case "Items": ShowItems(); return;
            case "Shops": ShowShops(); return;
            case "Dungeons": ShowDungeons(); return;
            case "Places": ShowPlaces(); return;
            case "Music": ShowMusic(); return;
            case "Sounds": ShowSounds(); return;
            case "System": ShowSystem(); return;
            case "Resources": ShowResources(); return;
            case "HUD": ShowHud(); return;
            case "Menus & title": ShowMenus(); return;
            case "Game start": ShowStart(); return;
            case "Story": ShowStory(); return;
            case "Common events": ShowCommon(); return;
            case "Tilesets": ShowTilesets(); return;
            case "Sheets": ShowTabPage("Graphics"); return;
            case "Colours": ShowTabPage("Palettes"); return;
            case "Graphics sets": ShowTabPage("Graphics sets"); return;
            case "Own looks":
                Rehome(_anCenter, _anCenterHost);
                Rehome(_anRight, _anRightHost);
                if (_anRows.IndexOf(_anOwner) is int ai and >= 0) _anList.SelectedIndex = ai;
                ShowTabPage("Animations");
                return;
        }
        if (cat?.Kinds != null) ShowCharacters(cat.Name, _sprites.All.Concat(_sprites.Variants).Where(s => cat.Kinds.Contains(s.Kind)).ToList());
    }

    // an old page (a tab of the window before) shown whole in the body
    private void ShowTabPage(string tab)
    {
        _main.Content = new Border { Padding = new Thickness(0, 14, 0, 0), Child = Detach(_pages[tab]) };
        _tab = tab;
        // (the sheet as it is now: painted meanwhile from another page, its pixels are not those of an old copy)
        if (tab == "Graphics") { RefreshPaletteNames(); if (_sheet != null && !_stroke) _work = _sheet.Indexes.ToArray(); Draw(); }
        if (tab == "Palettes") DrawPalette();
        if (tab == "Animations" && _anOwner != null) AnBuild();
        if (tab == "Link") { LkBuild(); _ = LoadPoses(); }
        if (tab == "Graphics sets") SetBuild();
    }

    private static T Detach<T>(T c) where T : Control
    {
        switch (c.Parent)
        {
            case Panel p: p.Children.Remove(c); break;
            case Decorator d: d.Child = null; break;
            case ContentControl cc: cc.Content = null; break;
        }
        return c;
    }

    private static void Rehome(Control c, ContentControl home)
    {
        if (home == null || c.Parent == home) return;
        home.Content = Detach(c);
    }

    // ---------------------------------------------------------------- characters: cards and the one chosen

    private readonly WrapPanel _cards = new();
    private readonly ContentControl _detail = new();
    private string _cardsTitle;

    private void ShowCharacters(string title, List<SpriteEntry> list)
    {
        _tab = "Sprites";
        _cardsTitle = title;
        _cards.Children.Clear();
        var all = list;
        list = list.Where(x => InWorld(x, _worldFilter)).ToList();
        foreach (var s in list) _cards.Children.Add(Card(s));
        var head = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(4, 0, 0, 10),
            Children =
            {
                new TextBlock { Text = title, Classes = { "title" }, FontSize = 19 },
                new TextBlock { Text = title == "Search" ? $"{list.Count + _hits.Count} found" : list.Count == 1 ? "1 in the game" : $"{list.Count} in the game", Foreground = Ui.Muted, FontSize = 13, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 2) },
            },
        };
        // New...: one of its own, made from any of the game's of this list (its behavior; its own name, numbers, colours, look)
        var kinds = all.Where(x => x.Variant == 0 && x.Kind is Triforge.Api.ActorKind.Enemy or Triforge.Api.ActorKind.Boss or Triforge.Api.ActorKind.Npc or Triforge.Api.ActorKind.Hazard).ToList();
        if (title != "Search" && kinds.Count > 0)
        {
            var newOne = new Button { Content = "New...", VerticalAlignment = VerticalAlignment.Bottom };
            ToolTip.SetTip(newOne, "A new one of your own: choose how it behaves (one of the game's), then give it its name, numbers, colours and pictures");
            var pickList = new ListBox { Height = 380, Width = 300 };
            foreach (var k in kinds) pickList.Items.Add(new ListBoxItem { Content = k.Name, Tag = k, Padding = new Thickness(8, 3) });
            var fly = new Flyout { Content = new StackPanel { Spacing = 6, Children = { new TextBlock { Text = "It behaves like...", FontWeight = FontWeight.SemiBold }, pickList } } };
            pickList.SelectionChanged += (_, _) => { if (pickList.SelectedItem is ListBoxItem { Tag: SpriteEntry from }) { fly.Hide(); NewFrom(from); } };
            newOne.Flyout = fly;
            head.Children.Add(newOne);
        }
        var left = new DockPanel { Margin = new Thickness(12, 14, 6, 0) };
        left.Children.Add(Docked(head, Dock.Top));
        if (_where != null) left.Children.Add(Docked(WorldFilter(() => ShowCharacters(title, all)), Dock.Top));
        left.Children.Add(new ScrollViewer { Content = title == "Search" ? new StackPanel { Children = { HitsPanel(), Detach(_cards) } } : Detach(_cards), HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        var leftBox = new Border { Width = 438, BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 1, 0), Child = left };
        var body = new DockPanel();
        body.Children.Add(Docked(leftBox, Dock.Left));
        body.Children.Add(new ScrollViewer { Content = new Border { Padding = new Thickness(16, 14, 18, 18), Child = Detach(_detail) }, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        _main.Content = body;
        var chosen = _spr != null && list.Contains(_spr) ? _spr : list.FirstOrDefault();
        if (chosen != null) _ = ChooseSprite(chosen);
        else _detail.Content = null;
    }

    // its hit points in words: never hurt, one hit (0: any hit defeats it), n; a person: nothing to fight
    private string HealthWords(SpriteEntry s, bool card) =>
        s.Health >= 255 ? "never hurt"
        : s.Kind == Api.ActorKind.Npc && s.Health == 0 && !_advanced ? (card ? "person" : "not to fight")
        : s.Health == 0 && !_advanced ? (card ? "1 hit" : "any hit defeats it")
        : card ? $"{s.Health} HP" : s.Health == 1 ? "1 hit point" : $"{s.Health} hit points";

    private Control Card(SpriteEntry s)
    {
        var pic = new Panel { Width = 48, Height = 48, HorizontalAlignment = HorizontalAlignment.Center };
        SpritePicture(s.Id, pic, 48);
        var text = new StackPanel { Spacing = 1, HorizontalAlignment = HorizontalAlignment.Center };
        text.Children.Add(new TextBlock { Text = s.Name, FontWeight = FontWeight.Bold, FontSize = 12.5, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, MaxWidth = 88, MaxHeight = 36 });
        text.Children.Add(new TextBlock { Text = HealthWords(s, true) + (s.Variant > 0 ? " · own" : ""), Foreground = s.Variant > 0 ? Ui.Gold : Ui.Muted, FontSize = 11.5, HorizontalAlignment = HorizontalAlignment.Center });
        if (_advanced) text.Children.Add(new TextBlock { Text = $"0x{s.Id:X2}", Foreground = Ui.Muted, FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center });
        var dot = new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(4), Background = Ui.Gold, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 6, 6, 0), IsVisible = s.Changed };
        ToolTip.SetTip(dot, "Changed in this game data");
        bool on = s == _spr;
        var card = new Border
        {
            Width = 96, MinHeight = _advanced ? 136 : 124, Margin = new Thickness(0, 0, 8, 8), CornerRadius = new CornerRadius(12), Padding = new Thickness(4, 10, 4, 8),
            Background = on ? Ui.Sel : Ui.Island, BorderBrush = on ? Ui.Gold : Brushes.Transparent, BorderThickness = new Thickness(2), Cursor = new Cursor(StandardCursorType.Hand),
            Child = new Panel { Children = { new StackPanel { Spacing = 6, Children = { pic, text } }, dot } }, Tag = s,
        };
        card.PointerEntered += (_, _) => { if (s != _spr) card.Background = Ui.Sel; };
        card.PointerExited += (_, _) => { if (s != _spr) card.Background = Ui.Island; };
        card.PointerPressed += (_, e) => { e.Handled = true; _ = ChooseSprite(s); };
        return card;
    }

    private void DuplicateSprite(SpriteEntry s)
    {
        var v = _sprites.Duplicate(s);
        People.Names[0x1000 + v.Variant] = v.Name;
        Checkpoint();
        if (_cat.Length > 0) ShowCategory(_cat);
        _ = ChooseSprite(v);
    }

    /// <summary>A new sprite of the game data's own, behaving as the game's one given, named "New ..." (the Stats page renames it).</summary>
    private void NewFrom(SpriteEntry from)
    {
        var v = _sprites.Duplicate(from);
        v.Name = _sprites.FreeName("New " + from.Name);
        v.Health = v.OriginalHealth; v.Damage = v.OriginalDamage; v.Prize = v.OriginalPrize; v.Speed = v.Size = 100; v.Colors = null; v.Look = null;
        People.Names[0x1000 + v.Variant] = v.Name;
        Checkpoint();
        if (_cat.Length > 0) ShowCategory(_cat);
        _ = ChooseSprite(v);
    }
    internal SpriteEntry TestNewFrom(SpriteEntry from) { NewFrom(from); return _sprites.Variants.Last(); }

    private async Task RemoveVariant(SpriteEntry s)
    {
        if (!await Confirm("Remove", $"Take \"{s.Name}\" away? Where it is put on the maps, its type's own takes its place.", "Remove")) return;
        _sprites.Variants.Remove(s);
        Checkpoint();
        _spr = null;
        if (_cat.Length > 0) ShowCategory(_cat);
    }

    internal SpriteEntry TestDuplicate(SpriteEntry s) { var v = _sprites.Duplicate(s); People.Names[0x1000 + v.Variant] = v.Name; Checkpoint(); return v; }

    private void MarkCards()
    {
        foreach (var c in _cards.Children.OfType<Border>())
        {
            bool on = c.Tag == _spr;
            c.Background = on ? Ui.Sel : Ui.Island;
            c.BorderBrush = on ? Ui.Gold : Brushes.Transparent;
            if (c.Tag is SpriteEntry s && c.Child is Panel p && p.Children.OfType<Border>().FirstOrDefault() is { } dot) dot.IsVisible = s.Changed;
        }
    }

    /// <summary>A sprite chosen: its card framed, its page at the right (its pictures, its own look, its numbers).</summary>
    public async Task ChooseSprite(SpriteEntry s)
    {
        await OpenSprite(s);
        if (_spr != s || _tab != "Sprites") return;   // (another page asked for meanwhile: its parts are not taken from it)
        await OpenLook(s);
        if (_spr != s || _tab != "Sprites") return;
        MarkCards();
        BuildDetail();
    }

    private void BuildDetail()
    {
        var s = _spr;
        if (s == null) return;
        _cardPreview = new PixelCanvas { Zoom = 3, ShowGrid = false, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        _previewFrame = 0;
        // the game's animation of it (each frame's picture as the game played it), else its pictures one by one
        _previewTimeline = StoryPair || _spr.Variant > 0 ? Array.Empty<int>() : _sprites.Timeline(_spr.Id).Where(i => i < _frames.Count).ToArray();
        if (_previewTimeline.Distinct().Count(i => i >= 0) < 2) _previewTimeline = null;
        _previewTimer.Interval = TimeSpan.FromMilliseconds(_previewTimeline != null ? 2000.0 / 60 : 8000.0 / 60);
        PreviewTick();
        if (_frames.Count > 1) _previewTimer.Start(); else _previewTimer.Stop();
        var box = new Border { Width = 150, Height = 130, CornerRadius = new CornerRadius(12), Background = Ui.MapBack, ClipToBounds = true, Child = _cardPreview };
        var paint = new Button { Name = "PaintSprite", IsEnabled = _frames.Count > 0, Content = Ui.WithText(Ui.Pencil, StoryPair ? "Paint " + StoryName : "Paint it", 15), Classes = { "gold" } };
        ToolTip.SetTip(paint, "Its pictures in the Pixel Studio");
        paint.Click += (_, _) => { if (_frames.Count > 0) OpenStudio(new FramesDoc(this)); };
        var back = new Button { Content = StoryPair ? "Reset shared stats" : "Put the game's back" };
        ToolTip.SetTip(back, "Its numbers as in the game (its pictures: Undo)");
        back.Click += (_, _) => { NumbersBefore(); _spr.Health = _spr.OriginalHealth; _spr.Damage = _spr.OriginalDamage; _spr.Prize = _spr.OriginalPrize; _spr.Speed = _spr.Size = 100; SprMark(); ShowNumbers(); MarkCards(); BuildDetail(); };
        // Duplicate: a sprite of the game data's own, made from this one (its behavior and pictures; its own numbers)
        var dup = new Button { Content = "Duplicate" };
        ToolTip.SetTip(dup, "A new one made from it: its own name, hit points, strength, speed, size, drops and colours, put on the maps from the Place panel");
        dup.Click += (_, _) => DuplicateSprite(s);
        var remove = new Button { Content = "Remove" };
        ToolTip.SetTip(remove, "Take this one away (where it is put on the maps: its type's own)");
        remove.Click += async (_, _) => await RemoveVariant(s);
        if (s.Variant > 0) { paint.IsVisible = false; back.IsVisible = false; }
        else remove.IsVisible = false;
        if (s.Kind is not (Triforge.Api.ActorKind.Enemy or Triforge.Api.ActorKind.Boss or Triforge.Api.ActorKind.Npc or Triforge.Api.ActorKind.Hazard)) dup.IsVisible = false;
        var name = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { new TextBlock { Text = s.Name, Classes = { "title" }, FontSize = 26 } } };
        if (_advanced) name.Children.Add(new TextBlock { Text = $"sprite 0x{s.Id:X2}", Foreground = Ui.Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 5) });
        var head = new DockPanel();
        head.Children.Add(Docked(box, Dock.Left));
        head.Children.Add(new StackPanel
        {
            Margin = new Thickness(16, 6, 0, 0), Spacing = 4,
            Children =
            {
                name,
                StoryPair ? StoryPicker() : new TextBlock { Text = $"{KindWord(s.Kind)} · {HealthWords(s, false)}", Foreground = Ui.Muted, FontSize = 14 },
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 8, 0, 0), Children = { paint, back, dup, remove } },
            },
        });
        var tabs = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Margin = new Thickness(0, 14, 0, 10) };
        bool person = s.Variant == 0 && (People.Says.ContainsKey(s.Id) || People.Gives.ContainsKey(s.Id));
        var tabNames = s.Variant > 0 ? new[] { "Look", "Stats", "Drops" } : person ? new[] { "Look", "Says", "Stats", "Drops", "Where" } : new[] { "Look", "Stats", "Drops", "Where" };
        if (!tabNames.Contains(_detailTab)) _detailTab = "Look";
        foreach (var t in tabNames)
        {
            var b = new ToggleButton { Content = t, Classes = { "pill" }, IsChecked = t == _detailTab, FontSize = 14 };
            b.Click += (_, _) => { _detailTab = t; BuildDetail(); };
            tabs.Children.Add(b);
        }
        var page = new StackPanel { Spacing = 12 };
        if (_detailTab == "Stats") page.Children.Add(StatsPage(s));
        else if (_detailTab == "Drops") page.Children.Add(DropsPage(s));
        else if (_detailTab == "Where") page.Children.Add(WherePage(s));
        else if (_detailTab == "Says") page.Children.Add(SaysPage(s));
        else
        {
            if (s.Variant > 0)
            {
                page.Children.Add(DetailCard("Made from", null, new TextBlock { Text = $"{_sprites.All.First(x => x.Id == s.Id).Name}: its behavior, and its pictures unless it has its own look (below). To put it on a map: the Place panel, under its kind, as \"{s.Name}\".", TextWrapping = TextWrapping.Wrap }));
                page.Children.Add(DetailCard("Its colours", "colours of its own, wherever it is put (its palette's: the others keep theirs)", OwnColours(s)));
                page.Children.Add(DetailCard("Its own look", "pictures and animations of its own, in free colours (none: its type's)", new StackPanel { Spacing = 10, Children = { Detach(_anCenter), Detach(_anRight) } }));
            }
            else if (StoryPair)
            {
                page.Children.Add(DetailCard(StoryName + " pictures", "Choose a pose to paint. Shared equipment and shadows are protected.", FramesGallery()));
                page.Children.Add(new Expander {
                    Header = s.Look != null ? "Shared look active · overrides both characters" : "Shared colours and animations · affects both characters",
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    Content = new StackPanel { Spacing = 10, Children = {
                        DetailCard("Shared colours", "Changes apply to Uncle and the Priest.", OwnColours(s)),
                        DetailCard("Shared look", "Custom animations override both characters.", new StackPanel { Spacing = 10, Children = { Detach(_anCenter), Detach(_anRight) } })
                    } }
                });
            }
            else
            {
                page.Children.Add(DetailCard("Its pictures", "as the game draws them · a click paints it in the Pixel Studio", FramesGallery()));
                page.Children.Add(DetailCard("Its colours", "colours of its own, everywhere it is (its palette's: the others of that palette keep theirs)", OwnColours(s)));
                page.Children.Add(DetailCard("Its own look", "pictures and animations of its own, in free colours", new StackPanel { Spacing = 10, Children = { Detach(_anCenter), Detach(_anRight) } }));
            }
        }
        _detail.Content = new StackPanel { Children = { head, tabs, page } };
    }

    private static string KindWord(ActorKind k) => k switch
    {
        ActorKind.Enemy => "Enemy", ActorKind.Boss => "Boss", ActorKind.Npc => "Person", ActorKind.Hazard => "Trap", ActorKind.Pickup => "Thing to pick up",
        ActorKind.Prop => "Thing of the world", ActorKind.Projectile => "Shot", _ => "Sprite",
    };

    private static Control DetailCard(string title, string small, Control content) => new Border
    {
        Background = Ui.Island, CornerRadius = new CornerRadius(14), Padding = new Thickness(14, 12),
        Child = new StackPanel
        {
            Spacing = 10,
            Children =
            {
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { new TextBlock { Text = title, Classes = { "title" }, FontSize = 15 }, new TextBlock { Text = small ?? "", Foreground = Ui.Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center } } },
                content,
            },
        },
    };

    // its pictures as the game draws them: a click paints one in the Pixel Studio
    private Control FramesGallery()
    {
        var wrap = new WrapPanel();
        if (_frames.Count == 0) return new TextBlock { Text = StoryPair ? $"Could not verify {StoryName} artwork in these room graphics. Painting is disabled to protect other sprites." : "The game has no picture of it alone (another sprite draws it, or it is never placed in the world).", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap };
        for (int i = 0; i < _frames.Count; i++)
        {
            var f = _frames[i];
            int k = i;
            var c = new PixelCanvas { Zoom = Math.Max(1, 44 / Math.Max(f.Width, f.Height)), ShowGrid = false, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            c.ShowColours(f.Draw(SheetNow), f.Width, f.Height);
            var box = new Border
            {
                Width = 58, Height = 58, Margin = new Thickness(0, 0, 6, 6), CornerRadius = new CornerRadius(10), Background = Ui.Bg, Cursor = new Cursor(StandardCursorType.Hand),
                Child = new Panel { Children = { c, new TextBlock { Text = i.ToString(), FontSize = 10, Foreground = Ui.Muted, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 5, 2) } } },
            };
            ToolTip.SetTip(box, f.Label + " · a click: paint it");
            box.PointerPressed += (_, e) => { e.Handled = true; OpenStudio(new FramesDoc(this), k); };
            wrap.Children.Add(box);
        }
        return new StackPanel { Spacing = 6, Children = { wrap, new TextBlock { Text = StoryPair ? $"Only {StoryName} is selected. Poses that reuse the same tiles change together." : "A change goes into the game's sheet tiles: every sprite that shows the same tiles changes with it.", Foreground = Ui.Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap } } };
    }

    // ---- the preview: its pictures in turn

    private int[] _previewTimeline;
    internal bool PreviewPlaysTheGame => _previewTimeline != null;

    private void PreviewTick()
    {
        if (_cardPreview == null || _frames.Count == 0) return;
        FramePicture f;
        if (_previewTimeline != null)
        {
            // two game frames a tick; a frame showing nothing keeps the picture before
            int i = _previewTimeline[(_previewFrame += 2) % _previewTimeline.Length];
            if (i < 0) return;
            f = _frames[i];
        }
        else f = _frames[_previewFrame++ % _frames.Count];
        _cardPreview.Zoom = Math.Max(1, Math.Min(4, 110 / Math.Max(1, Math.Max(f.Width, f.Height))));
        _cardPreview.ShowColours(f.Draw(SheetNow), f.Width, f.Height);
    }

    // ---- the cards' pictures: each sprite's first picture, made one after the other (kept while the window is open)

    private void SpritePicture(int id, Panel into, double size)
    {
        if (id is 0xd9 or 0xda or 0xdb)
        {
            // a rupee (the game draws it only on the ground, in the area's colours): drawn here in its colour
            string c = id == 0xd9 ? "#3cb44b" : id == 0xda ? "#3f7fe0" : "#e04040";
            into.Children.Clear();
            into.Children.Add(new Viewbox
            {
                Width = size * 0.7, Height = size * 0.7, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                Child = new Avalonia.Controls.Canvas { Width = 24, Height = 24, Children = { new Avalonia.Controls.Shapes.Path { Data = Geometry.Parse("M12 2l6 6v8l-6 6-6-6V8z"), Fill = Ui.Brush(c), Stroke = Ui.Brush("#14301a"), StrokeThickness = 1.5 } } },
            });
            return;
        }
        if (_sprPictures.TryGetValue(id, out var have)) { Put(have); return; }
        into.Tag = (id, size);
        _pictureWaiting.Add((id, into, size));
        if (!_sprPictureQueue.Contains(id)) _sprPictureQueue.Add(id);
        if (!_sprPictureWorking) _ = PictureWork();
        void Put(IImage img)
        {
            into.Children.Clear();
            if (img == null)
            {
                // the game never draws it alone (a boss's part, a helper): its initial on a dark tile
                var name = _sprites.All.FirstOrDefault(x => x.Id == id)?.Name ?? "?";
                into.Children.Add(new Border
                {
                    Width = size * 0.75, Height = size * 0.75, CornerRadius = new CornerRadius(size * 0.2), Background = Ui.Bg, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                    Child = new Avalonia.Controls.Shapes.Path { Data = Geometry.Parse(Ui.Star.Data), Fill = Ui.Muted, Stretch = Stretch.Uniform, Width = size * 0.32, Height = size * 0.32, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
                });
                ToolTip.SetTip(into, name + ": the game draws it with the scenery or with another sprite, never alone");
                return;
            }
            var i = new Image { Source = img, Stretch = Stretch.Uniform, MaxWidth = size, MaxHeight = size, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            RenderOptions.SetBitmapInterpolationMode(i, Avalonia.Media.Imaging.BitmapInterpolationMode.None);
            if (img is Avalonia.Media.Imaging.Bitmap b && b.PixelSize.Width * 2 <= size && b.PixelSize.Height * 2 <= size) { i.Width = b.PixelSize.Width * 2; i.Height = b.PixelSize.Height * 2; }
            into.Children.Add(i);
        }
    }

    private readonly List<(int Id, Panel Into, double Size)> _pictureWaiting = new();
    private readonly HashSet<int> _framesFirst = new();   // sprites whose pictures were painted here: drawn from the sheets as they are now

    /// <summary>A sprite's card picture made again (its pictures painted): from the sheets as they are now.</summary>
    private void PictureChanged(int id) { _framesFirst.Add(id); _sprPictures.Remove(id); }

    // where the game draws a sprite it spawns from another (no place of its own): its parent's place (a sprite, an
    // overlord of the rooms), or a place named
    private static readonly Dictionary<int, (int Parent, int Overlord, int Room, int Area)> kDrawnWhere = new()
    {
        [0x02] = (0xA7, -1, -1, -1), [0x0C] = (0x08, -1, -1, -1), [0x10] = (0x0F, -1, -1, -1), [0x5E] = (0x5D, -1, -1, -1),
        [0x77] = (0x15, -1, -1, -1), [0x98] = (0x95, -1, -1, -1), [0xBE] = (0xBD, -1, -1, -1), [0xA3] = (0xA2, -1, -1, -1),
        [0x85] = (0xA7, 0x05, -1, -1), [0x90] = (-1, 0x09, -1, -1), [0x94] = (-1, 0x10, -1, -1), [0x9C] = (-1, 0x16, -1, -1),
        [0x76] = (-1, -1, 0x80, -1), [0xDF] = (-1, -1, 0x12, -1), [0xE6] = (-1, -1, 0x12, -1), [0xAB] = (-1, -1, 0x5A, -1), [0xEA] = (-1, -1, 0xC8, -1), [0xE5] = (-1, -1, 0xC8, -1),
        [0xC2] = (-1, -1, -1, 0x03),
        [0xD6] = (-1, -1, 0x00, -1), [0xD7] = (-1, -1, 0x00, -1), [0xCE] = (-1, -1, 0xAC, -1), [0xB6] = (-1, -1, -1, 0x5E),
    };

    /// <summary>A sprite's picture when the game's first one of it is empty: another of its pictures or parts of its
    /// behavior (a bee flies, a bat wakes), else as drawn where its parent lives; null: the game draws it with the scenery.</summary>
    // picture, part of its behavior: the first as the game sets it up, its second picture, flying (a bee, a bat), its 4th part
    private static readonly (int G, int B)[] kTries = { (0, -1), (1, -1), (0, 1), (0, 3) };

    private static Triforge.Api.SpriteFrame StandIn(int id)
    {
        static Triforge.Api.SpriteFrame Try(Triforge.Api.SpritePictures pics)
        {
            if (pics == null || !pics.Exists) return null;
            // (the few the game's sprites need: each try sets the game up again, on the engine's thread)
            foreach (var (g, b) in kTries)
            {
                Triforge.Api.SpriteFrame f = null;
                try { f = pics.Frame(g, 0, b); } catch { }
                if (f != null && f.Width > 0 && f.Image.GetPixels().Count(p => p >> 24 != 0) > 6) return f;
            }
            return null;
        }
        var own = Triforge.Api.Game.Sprites[(Triforge.Api.SpriteId)id].Pictures;
        if (Try(own) is { } o) return o;
        if (!kDrawnWhere.TryGetValue(id, out var w)) return null;
        int room = w.Room, area = w.Area;
        if (w.Parent >= 0)
        {
            var parent = Triforge.Api.Game.Sprites[(Triforge.Api.SpriteId)w.Parent].Pictures;
            if (parent.Room is RoomId r) room = (int)r; else if (parent.Area is { } a) area = (int)a;
        }
        if (w.Overlord >= 0 && Triforge.Api.SpritePictures.RoomWithOverlord(w.Overlord) is int ro and >= 0) room = ro;
        return room >= 0 ? Try(own.InRoom(room)) : area >= 0 ? Try(own.In((Triforge.Api.AreaId)area)) : null;
    }

    // the picture of a card for those whose first one does not show them (hidden in a bush, the grass, the sand or the
    // water, seen from the side behind a shield): picture, direction, part of its behavior
    private static readonly Dictionary<int, (int G, int D, int B)> kFaces = new()
    {
        [0x3F] = (0, 2, -1), [0x47] = (0x10, 2, 2), [0x49] = (4, 2, 2), [0x56] = (4, 2, -1), [0x71] = (9, 0, 2),
    };

    /// <summary>Among the pictures seen when the game plays it a moment: the one of its card.</summary>
    internal static Engine.FramePicture CardFrame(int id, List<Engine.FramePicture> frames) =>
        (kFaces.TryGetValue(id, out var face) ? frames.FirstOrDefault(x => x.Width > 0 && x.Graphics == face.G && x.Direction == face.D) : null) ?? frames.FirstOrDefault(x => x.Width > 0);

    /// <summary>A sprite's card picture from the game's own objects, on the engine's thread (the self test too); null: none.</summary>
    internal static (int Width, int Height, uint[] Pixels)? CardPixels(int id)
    {
        try
        {
            var im = id is 0xd9 or 0xda or 0xdb ? Triforge.Api.Game.Items.RupeePicture((Triforge.Api.SpriteId)id)
                : id is 0xe1 or 0xe2 ? Triforge.Api.Game.Items.ArrowIcon : null;
            if (im != null) return (im.Width, im.Height, im.GetPixels());
            var pics = Triforge.Api.Game.Sprites[(Triforge.Api.SpriteId)id].Pictures;
            var fr = kFaces.TryGetValue(id, out var face) ? pics.Frame(face.G, face.D, face.B) ?? pics.Frame(0) : pics.Frame(0);
            if (fr != null && fr.Width > 0 && fr.Image.GetPixels().Any(p => p >> 24 != 0)) return (fr.Width, fr.Height, fr.Image.GetPixels());
            return StandIn(id) is { } st ? (st.Width, st.Height, st.Image.GetPixels()) : null;
        }
        catch { return null; }
    }

    private async Task PictureWork()
    {
        _sprPictureWorking = true;
        try
        {
            while (_sprPictureQueue.Count > 0)
            {
                int id = _sprPictureQueue[0];
                _sprPictureQueue.RemoveAt(0);
                IImage img = null;
                try
                {
                    // first the picture the game's objects give of it at once (a rupee, arrows: their own), then - none, or
                    // its pictures painted here - the sprite played a moment as the game draws it
                    (int, int, uint[])? px = null;
                    if (!_framesFirst.Contains(id))
                        px = await GameEngine.Run(() => CardPixels(id));
                    if (px is var (w, h, rgba) && w > 0 && rgba.Any(p => p >> 24 != 0))
                    {
                        var bgra = new byte[w * h * 4];
                        for (int i = 0; i < rgba.Length; i++) { uint p = rgba[i]; bgra[i * 4] = (byte)(p >> 16); bgra[i * 4 + 1] = (byte)(p >> 8); bgra[i * 4 + 2] = (byte)p; bgra[i * 4 + 3] = (byte)(p >> 24); }
                        img = Bitmaps.From(bgra, w, h);
                    }
                    else
                    {
                        var frames = await _sprites.Frames(id);
                        var f = CardFrame(id, frames);
                        if (f != null)
                        {
                            var fp = f.Draw(SheetNow);
                            var bgra = new byte[f.Width * f.Height * 4];
                            for (int i = 0; i < fp.Length; i++) { uint p = fp[i]; bgra[i * 4] = (byte)(p >> 16); bgra[i * 4 + 1] = (byte)(p >> 8); bgra[i * 4 + 2] = (byte)p; bgra[i * 4 + 3] = (byte)(p >> 24); }
                            img = Bitmaps.From(bgra, f.Width, f.Height);
                        }
                    }
                }
                catch { }
                _sprPictures[id] = img;
                foreach (var w in _pictureWaiting.Where(w => w.Id == id).ToList())
                {
                    _pictureWaiting.Remove(w);
                    SpritePicture(id, w.Into, w.Size);
                }
            }
        }
        finally { _sprPictureWorking = false; }
    }

    // ---- the search: the characters whose names have the words, every kind

    private void SearchChanged()
    {
        string find = _dbSearch.Text?.Trim() ?? "";
        if (find.Length == 0) { if (_cardsTitle == "Search") ShowCategory("Enemies"); return; }
        var found = _sprites.All.Concat(_sprites.Variants).Where(s => s.Name.Contains(find, StringComparison.OrdinalIgnoreCase) || _advanced && $"0x{s.Id:X2}".Contains(find, StringComparison.OrdinalIgnoreCase)).ToList();
        _cat = "";
        foreach (var (_, b) in _railItems) { b.Background = Brushes.Transparent; if (b.Child is StackPanel sp && sp.Children.LastOrDefault() is TextBlock t) { t.Foreground = Ui.Cream; t.FontWeight = FontWeight.Normal; } }
        FindElsewhere(find);
        ShowCharacters("Search", found);
    }

    // ---- the self test's hands
    internal int CardCount => _cards.Children.Count;
    internal int PicturesWaiting => _sprPictureQueue.Count + (_sprPictureWorking ? 1 : 0);
    internal int PicturesMissing => _sprPictures.Count(p => p.Value == null);
    internal IEnumerable<int> MissingIds => _sprPictures.Where(p => p.Value == null).Select(p => p.Key);
    internal string CategoryShown => _cat;
    internal void TestSearch(string s) => _dbSearch.Text = s;
    internal void TestDetailTab(string t) { _detailTab = t; BuildDetail(); }
}
