using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The database's Items, Shops, Dungeons and Places: the magic each kind of item takes, each weapon's damage by kind of
/// enemy, what Link carries at most; the shops' prices (each ware everywhere, then each shop its own wares and prices);
/// the dungeons (their name, reward - the pendants and crystals given to other dungeons -, boss, music, chests, rooms);
/// the places (each area's name, music by the story's moment, colours, graphics and its sheets: a click paints one in
/// the Pixel Studio). Kept in the game data's database file and its tables and rooms, given to the game as it opens
/// the game data.
/// </summary>
public sealed partial class DatabaseWindow
{
    private Func<string, List<(string Floor, string Room)>> _dungeonRooms;
    private int[] _pricesBefore, _costsBefore;
    private Dictionary<int, string> _prizesBefore;

    /// <summary>The editor's maps, for the dungeons' rooms.</summary>
    internal void UseWorld(Func<string, List<(string, string)>> rooms) { _dungeonRooms = rooms; }

    // ---------------------------------------------------------------- own items (GD Editor 2, phase 6)

    private static readonly (string Does, string Words)[] kOwnDoes =
    {
        ("arrow", "shoots an arrow (no bow needed)"), ("bomb", "places a bomb"), ("firerod", "shoots the fire rod's flame"),
        ("icerod", "shoots the ice rod's shot"), ("somaria", "makes a Somaria block"), ("blast", "a blast in front of Link"),
        ("common", "runs a common event"),
    };

    private string OwnDoesWords(GameSprites.OwnItem o) => o.Does == "common"
        ? "runs " + (_book?.Common.FirstOrDefault(c => c.Id == o.Common) is { } c ? $"{c.Id:D3}: {c.Name}" : "a common event (none chosen)")
        : kOwnDoes.FirstOrDefault(d => d.Does == o.Does).Words ?? "does nothing";

    private Control OwnIcon(GameSprites.OwnItem o)
    {
        if (o.Icon != null && File.Exists(o.Icon))
            try { var img = new Image { Source = new Avalonia.Media.Imaging.Bitmap(o.Icon), Width = 32, Height = 32, Stretch = Stretch.Uniform }; RenderOptions.SetBitmapInterpolationMode(img, Avalonia.Media.Imaging.BitmapInterpolationMode.None); return img; }
            catch (Exception) { }
        return IconPic(Ui.Star);
    }

    private int _ownItem = -1;

    private void NewOwnItem()
    {
        int id = _sprites.More.OwnItems.Count == 0 ? 1 : _sprites.More.OwnItems.Max(o => o.Id) + 1;
        _sprites.More.OwnItems.Add(new GameSprites.OwnItem { Id = id, Name = $"Item {id}", Does = "arrow" });
        _ownItem = _sprites.More.OwnItems.Count - 1;
        _sprites.NameOwnItems();
        Checkpoint();
    }

    /// <summary>The self test's: a picture taken instead of the file dialog.</summary>
    internal string TestOwnIcon;

    private Control OwnItemDetail(GameSprites.OwnItem o)
    {
        var name = new TextBox { Text = o.Name, Width = 300, MaxLength = 16, HorizontalAlignment = HorizontalAlignment.Left };
        name.LostFocus += (_, _) => { if (name.Text != o.Name) { o.Name = name.Text ?? ""; _sprites.NameOwnItems(); Checkpoint(); ShowItems(); } };
        var does = new ComboBox { Width = 300, ItemsSource = kOwnDoes.Select(d => d.Words).ToList(), SelectedIndex = Math.Max(0, Array.FindIndex(kOwnDoes, d => d.Does == o.Does)) };
        var commons = (_book?.Common ?? new()).ToList();
        var common = new ComboBox { Width = 300, ItemsSource = commons.Select(c => $"{c.Id:D3}: {c.Name}").ToList(), SelectedIndex = commons.FindIndex(c => c.Id == o.Common), IsVisible = o.Does == "common" };
        does.SelectionChanged += (_, _) => { if (does.SelectedIndex >= 0 && kOwnDoes[does.SelectedIndex].Does != o.Does) { o.Does = kOwnDoes[does.SelectedIndex].Does; Checkpoint(); ShowItems(); } };
        common.SelectionChanged += (_, _) => { if (common.SelectedIndex >= 0 && commons[common.SelectedIndex].Id != o.Common) { o.Common = commons[common.SelectedIndex].Id; Checkpoint(); ShowItems(); } };
        var magic = new NumericUpDown { Minimum = 0, Maximum = 128, Value = o.Magic, FormatString = "0", Width = 160, HorizontalAlignment = HorizontalAlignment.Left };
        magic.ValueChanged += (_, _) => { if (magic.Value is decimal d && (int)d != o.Magic) { o.Magic = (int)d; Checkpoint(); } };
        var icon = new Button { Content = "Choose its icon..." };
        ToolTip.SetTip(icon, "A PNG of 16 x 16 pixels (a bigger one: its top left 16 x 16)");
        icon.Click += async (_, _) => await ChooseOwnIcon(o);
        var remove = new Button { Content = "Remove" };
        ToolTip.SetTip(remove, "Take this item away (Undo brings it back); the events that give it then give nothing");
        remove.Click += (_, _) => { _sprites.More.OwnItems.Remove(o); _sprites.NameOwnItems(); Checkpoint(); _ownItem = -1; _item = 0; ShowItems(); };
        return new StackPanel
        {
            Spacing = 12,
            Children =
            {
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Children = { OwnIcon(o), new TextBlock { Text = string.IsNullOrWhiteSpace(o.Name) ? $"Item {o.Id}" : o.Name, Classes = { "title" }, FontSize = 24, VerticalAlignment = VerticalAlignment.Center } } },
                new TextBlock { Text = "An item of your own. Events give it to Link (Give an own item); it is then on the item menu's pages after the game's, used with Y.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { icon, remove } },
                DetailCard("Its name", "in the item menu: letters A-Z and spaces, up to 16", name),
                DetailCard("What it does", "when Link uses it", new StackPanel { Spacing = 8, Children = { does, common } }),
                DetailCard("Magic used", "each time (the full meter holds 128; 0: none)", magic),
            },
        };
    }

    private async Task ChooseOwnIcon(GameSprites.OwnItem o)
    {
        string path = TestOwnIcon;
        if (path == null)
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "An icon for " + o.Name, AllowMultiple = false, FileTypeFilter = new[] { new FilePickerFileType("PNG picture") { Patterns = new[] { "*.png" } } } });
            if (files.Count == 0) return;
            path = files[0].TryGetLocalPath();
        }
        if (path == null || !File.Exists(path)) return;
        o.Icon = path;
        Checkpoint();
        ShowItems();
    }

    // ---- the self test's hands
    internal GameSprites.OwnItem TestNewOwnItem(string name, string does, int common = 0, string icon = null)
    {
        NewOwnItem();
        var o = _sprites.More.OwnItems.Last();
        o.Name = name; o.Does = does; o.Common = common; o.Icon = icon;
        _sprites.NameOwnItems();
        Checkpoint();
        ShowItems();
        return o;
    }

    private void WorldBefore()
    {
        _pricesBefore ??= _sprites.ShopPrices.ToArray();
        _costsBefore ??= _sprites.MagicCosts.ToArray();
        _prizesBefore ??= new Dictionary<int, string>(_sprites.Prizes);
    }

    private void PutWorldBack()
    {
        if (_pricesBefore != null) _sprites.ShopPrices = _pricesBefore;
        if (_costsBefore != null) _sprites.MagicCosts = _costsBefore;
        if (_prizesBefore != null) _sprites.Prizes = _prizesBefore;
    }

    // a list at the left, the one chosen at the right
    private void ListAndDetail(string title, string count, List<(string Name, string Sub, Control Picture, bool Changed)> rows, int chosen, Action<int> choose, Control detail)
    {
        var list = new StackPanel { Spacing = 6 };
        for (int i = 0; i < rows.Count; i++)
        {
            int k = i;
            var (name, sub, pic, changed) = rows[i];
            var card = new Border
            {
                CornerRadius = new CornerRadius(12), Padding = new Thickness(10, 8), Cursor = new Cursor(StandardCursorType.Hand),
                Background = k == chosen ? Ui.Sel : Ui.Island, BorderBrush = k == chosen ? Ui.Gold : Brushes.Transparent, BorderThickness = new Thickness(2),
                Child = new StackPanel
                {
                    Orientation = Orientation.Horizontal, Spacing = 10,
                    Children =
                    {
                        new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(8), Background = Ui.Bg, Child = pic },
                        new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { new TextBlock { Text = name + (changed ? "  ●" : ""), FontWeight = FontWeight.Bold }, new TextBlock { Text = sub, Foreground = Ui.Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap, MaxWidth = 330 } } },
                    },
                },
            };
            card.PointerPressed += (_, e) => { e.Handled = true; choose(k); };
            list.Children.Add(card);
        }
        var left = new DockPanel { Margin = new Thickness(12, 14, 6, 0) };
        left.Children.Add(Docked(new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(4, 0, 0, 10),
            Children = { new TextBlock { Text = title, Classes = { "title" }, FontSize = 19 }, new TextBlock { Text = count, Foreground = Ui.Muted, FontSize = 13, VerticalAlignment = VerticalAlignment.Bottom } },
        }, Dock.Top));
        left.Children.Add(new ScrollViewer { Content = list, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        var body = new DockPanel();
        body.Children.Add(Docked(new Border { Width = 438, BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 1, 0), Child = left }, Dock.Left));
        body.Children.Add(new ScrollViewer { Content = new Border { Padding = new Thickness(16, 14, 18, 18), Child = detail }, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        _main.Content = body;
    }

    private Control SpritePic(int id, double size = 32)
    {
        var p = new Panel { Width = size, Height = size, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        SpritePicture(id, p, size);
        return p;
    }

    private static Control IconPic((string, bool) icon) => new Border { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Child = Ui.Icon(icon, 22, Ui.Gold) };

    // ---------------------------------------------------------------- Items

    private static readonly (string Name, int Row, string What, int Sprite)[] kMagicItems =
    {
        ("Fire rod & Ice rod", 0, "a shot of fire or of ice", 0x6c), ("Bombos, Ether, Quake", 1, "a medallion cast", -1), ("Magic powder", 2, "a sprinkle", -1),
        ("Cane of Somaria", 4, "a block made", -1), ("Lamp", 6, "a torch lit", -1), ("Cane of Byrna", 8, "its shield, at its start", -1),
    };
    private int _item;

    // the weapons' damage classes (the game's damage_type_determiner)
    private static readonly string[] kWeaponClasses =
    {
        "Boomerang", "Fighter's sword", "Master Sword", "Tempered sword & hammer", "Golden sword", "Thrown things (pots, bushes)", "Arrows", "Hookshot",
        "Bombs", "Silver arrows", "Magic powder", "Fire rod", "Ice rod", "Bombos", "Ether", "Quake",
    };

    private void ShowItems()
    {
        _tab = "Items";
        var rows = new List<(string, string, Control, bool)>();
        foreach (var (name, row, what, _) in kMagicItems)
            rows.Add((name, $"{_sprites.MagicCosts[row]} magic ({MagicWords(_sprites.MagicCosts[row])}) · {what}", IconPic(Ui.Star), _sprites.MagicCosts[row] != _sprites.OriginalMagicCosts[row]));
        for (int c = 0; c < 16; c++)
        {
            bool changed = Enumerable.Range(0, 8).Any(r => _sprites.WeaponDamages[c * 8 + r] != _sprites.OriginalWeaponDamages[c * 8 + r]);
            rows.Add((kWeaponClasses[c], $"{Effect(_sprites.WeaponDamages[c * 8 + 1])} on most enemies · its damage by kind of enemy", IconPic(Ui.Edit), changed));
        }
        rows.Add(("What Link carries", "the most hearts, magic, rupees, bombs and arrows", IconPic(Ui.Chest), !_sprites.Limits.Empty));
        rows.Add(("Items Link gets", "each item's name, its text as Link gets it, its picture held up", IconPic(Ui.Star), _sprites.More.ItemNames.Count > 0 || _sprites.More.ItemPictures.Count > 0));
        // your own items first (then New item...), the game's after them
        var own = _sprites.More.OwnItems.Select(o => (string.IsNullOrWhiteSpace(o.Name) ? $"Item {o.Id}" : o.Name, "your own item · " + OwnDoesWords(o), OwnIcon(o), true)).ToList();
        own.Add(("New item...", "an item of your own: its icon, its name, what it does on Y", IconPic(Ui.Plus), false));
        int gameRows = rows.Count;
        rows.InsertRange(0, own);
        void Choose(int k) { if (k < own.Count) _ownItem = k; else { _ownItem = -1; _item = k - own.Count; } ShowItems(); }
        Control detail;
        if (_ownItem >= _sprites.More.OwnItems.Count) { NewOwnItem(); ShowItems(); return; }   // (New item...: made, then shown)
        if (_ownItem >= 0)
        {
            ListAndDetail("Items", $"{gameRows} in the game", rows, _ownItem, Choose, OwnItemDetail(_sprites.More.OwnItems[_ownItem]));
            return;
        }
        if (_item < kMagicItems.Length)
        {
            var (name, row, what, _) = kMagicItems[_item];
            var box = new NumericUpDown { Minimum = 1, Maximum = 128, Value = _sprites.MagicCosts[row], FormatString = "0", Width = 160, HorizontalAlignment = HorizontalAlignment.Left };
            var words = new TextBlock { Foreground = Ui.Muted, FontSize = 12.5 };
            void Words() => words.Text = $"{MagicWords(_sprites.MagicCosts[row])} of the meter · with half magic {Math.Max(1, _sprites.MagicCosts[row] >> 1)}, with a quarter {Math.Max(1, _sprites.MagicCosts[row] >> 2)}";
            Words();
            box.ValueChanged += (_, _) => { if (box.Value is decimal d) { WorldBefore(); _sprites.MagicCosts[row] = (int)d; Words(); } };
            var back = new Button { Content = "Put the game's back" };
            back.Click += (_, _) => { WorldBefore(); _sprites.MagicCosts[row] = _sprites.OriginalMagicCosts[row]; ShowItems(); };
            detail = new StackPanel
            {
                Spacing = 12,
                Children =
                {
                    new TextBlock { Text = name, Classes = { "title" }, FontSize = 24 },
                    new TextBlock { Text = $"The magic {what} takes.", Foreground = Ui.Muted },
                    back,
                    DetailCard("Magic used", "the full meter holds 128", new StackPanel { Spacing = 8, Children = { RowOf("Magic", box), words } }),
                },
            };
        }
        else if (_item < kMagicItems.Length + 16) detail = WeaponDetail(_item - kMagicItems.Length);
        else if (_item == kMagicItems.Length + 16) detail = LimitsDetail();
        else detail = ReceiptsDetail();
        ListAndDetail("Items", $"{gameRows} in the game", rows, own.Count + _item, Choose, detail);
    }

    /// <summary>The items' pictures as Link holds them up (the editor's: the game's picture of a receipt id).</summary>
    internal Func<int, Task<Avalonia.Media.IImage>> ReceiptPictures;

    // every item Link gets: its name, its text (on the Texts page), its picture held up (the game's or a PNG of one's own)
    private Control ReceiptsDetail()
    {
        var list = new StackPanel { Spacing = 6 };
        for (int r = 0; r < 0x4c; r++)
        {
            int item = r;
            var pic = new Panel { Width = 40, Height = 40, VerticalAlignment = VerticalAlignment.Center };
            if (_sprites.More.ItemPictures.TryGetValue(item, out var file) && File.Exists(file))
            {
                try { pic.Children.Add(new Image { Source = new Avalonia.Media.Imaging.Bitmap(file), Width = 32, Height = 32, Stretch = Avalonia.Media.Stretch.Uniform }); } catch { }
            }
            else if (ReceiptPictures != null)
                _ = ReceiptPictures(item).ContinueWith(t => Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (t.Result is { } img) pic.Children.Add(new Image { Source = img, Width = 32, Height = 32, Stretch = Avalonia.Media.Stretch.Uniform }); }));
            var name = new TextBox { Text = People.ItemName(item), Width = 220, FontSize = 13 };
            ToolTip.SetTip(name, "Its name (the editor's lists, the mods'; empty: the game's " + People.GameItemName(item) + ")");
            void Named()
            {
                string n = string.IsNullOrWhiteSpace(name.Text) ? People.GameItemName(item) : name.Text.Trim();
                if (n == People.GameItemName(item)) _sprites.More.ItemNames.Remove(item); else _sprites.More.ItemNames[item] = n;
                name.Text = n;
            }
            name.LostFocus += (_, _) => Named();
            name.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) { Named(); e.Handled = true; } };
            int msg = People.ReceiptMessages[item];
            var text = new TextBlock { Text = msg < 0 ? "no text" : _texts?.Short(msg) ?? "", Foreground = Ui.Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            var edit = new Button { Content = "Text", Classes = { "pill" }, FontSize = 12, IsEnabled = msg >= 0 };
            ToolTip.SetTip(edit, "What the game says as Link gets it, on the Texts page");
            edit.Click += (_, _) => ShowCategory("Texts", msg);
            var own = new Button { Content = "Picture...", Classes = { "pill" }, FontSize = 12 };
            ToolTip.SetTip(own, "A picture of one's own (PNG) held up as Link gets it, in its true colours");
            own.Click += async (_, _) =>
            {
                var files = await StorageProvider.OpenFilePickerAsync(new Avalonia.Platform.Storage.FilePickerOpenOptions { Title = "A picture for " + People.ItemName(item), AllowMultiple = false, FileTypeFilter = new[] { new Avalonia.Platform.Storage.FilePickerFileType("PNG picture") { Patterns = new[] { "*.png" } } } });
                if (files.Count == 0 || Avalonia.Platform.Storage.StorageProviderExtensions.TryGetLocalPath(files[0]) is not { } path) return;
                SetItemPicture(item, path);
            };
            var back = new Button { Content = "The game's", Classes = { "pill" }, FontSize = 12, IsVisible = _sprites.More.ItemPictures.ContainsKey(item) };
            back.Click += (_, _) => SetItemPicture(item, null);
            list.Children.Add(new Border
            {
                Background = Ui.Bg, CornerRadius = new CornerRadius(8), Padding = new Thickness(8, 4),
                Child = new DockPanel
                {
                    Children =
                    {
                        Docked(pic, Dock.Left),
                        Docked(name, Dock.Left),
                        Docked(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Center, Children = { edit, own, back } }, Dock.Right),
                        new Border { Margin = new Thickness(10, 0), Child = text },
                    },
                },
            });
        }
        return new StackPanel
        {
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = "Items Link gets", Classes = { "title" }, FontSize = 24 },
                new TextBlock { Text = "Each item: its name in the editor's and the mods' lists, what the game says as Link gets it (the Texts page), the picture he holds up (one's own: a PNG, kept beside the game data).", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                list,
            },
        };
    }

    private void SetItemPicture(int item, string path)
    {
        if (path == null) _sprites.More.ItemPictures.Remove(item); else _sprites.More.ItemPictures[item] = path;
        Checkpoint();
        ShowItems();
    }

    internal void TestItemName(int item, string name) { if (name == null) _sprites.More.ItemNames.Remove(item); else _sprites.More.ItemNames[item] = name; Checkpoint(); }
    internal void TestItemPicture(int item, string path) => SetItemPicture(item, path);

    // a weapon's damage on each of the eight kinds of enemy its class has (each enemy type's kind: its Stats, Weak to)
    private Control WeaponDetail(int cls)
    {
        var grid = new StackPanel { Spacing = 6 };
        for (int r = 0; r < 8; r++)
        {
            int k = cls * 8 + r;
            // the enemies of that kind for this weapon, as the game data has them now
            var like = _props == null ? new List<string>() : _sprites.All.Where(x => x.Kind is Triforge.Api.ActorKind.Enemy or Triforge.Api.ActorKind.Boss && (_props.Weakness(x.Id, cls) & 7) == r).Select(x => x.Name).ToList();
            var box = new NumericUpDown { Minimum = 0, Maximum = 255, Value = _sprites.WeaponDamages[k], FormatString = "0", Width = 130 };
            var said = new TextBlock { Foreground = Ui.Muted, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
            void Said() => said.Text = Effect(_sprites.WeaponDamages[k]) + (_sprites.WeaponDamages[k] != _sprites.OriginalWeaponDamages[k] ? $" · the game's: {Effect(_sprites.OriginalWeaponDamages[k])}" : "");
            Said();
            box.ValueChanged += (_, _) => { if (box.Value is decimal d) { _sprites.WeaponDamages[k] = (int)d; Said(); } };
            string who = like.Count == 0 ? "no enemy of the game data" : string.Join(", ", like.Take(4)) + (like.Count > 4 ? $" and {like.Count - 4} more" : "");
            var line = new Grid { ColumnDefinitions = new ColumnDefinitions("*,140,200") };
            line.Children.Add(new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { new TextBlock { Text = $"Kind {r + 1}", FontWeight = FontWeight.Bold }, new TextBlock { Text = who, Foreground = Ui.Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap } } });
            Grid.SetColumn(box, 1); box.VerticalAlignment = VerticalAlignment.Center; line.Children.Add(box);
            said.Margin = new Thickness(10, 0, 0, 0);
            Grid.SetColumn(said, 2); line.Children.Add(said);
            grid.Children.Add(new Border { Background = Ui.Bg, CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 6), Child = line });
        }
        var back = new Button { Content = "Put the game's back" };
        back.Click += (_, _) => { for (int r = 0; r < 8; r++) _sprites.WeaponDamages[cls * 8 + r] = _sprites.OriginalWeaponDamages[cls * 8 + r]; ShowItems(); };
        return new StackPanel
        {
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = kWeaponClasses[cls], Classes = { "title" }, FontSize = 24 },
                new TextBlock { Text = "What a hit does to each kind of enemy: hit points, or 249 a fairy, 250 a slime, 251, 252 or 255 a stun, 253 a burn, 254 a freeze. Which kind each enemy is: its Stats tab (Weak to).", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                back,
                DetailCard("Damage", "by kind of enemy", grid),
            },
        };
    }

    // what Link carries at most (null each: the game's)
    private Control LimitsDetail()
    {
        var l = _sprites.Limits;
        Control Row(string name, int? now, int game, int max, Action<int?> set, string note)
        {
            var box = new NumericUpDown { Minimum = 1, Maximum = max, Value = now ?? game, FormatString = "0", Width = 150 };
            var own = new CheckBox { Content = "the game's", IsChecked = now == null };
            box.IsEnabled = now != null;
            own.IsCheckedChanged += (_, _) => { bool g = own.IsChecked == true; box.IsEnabled = !g; set(g ? null : (int)(box.Value ?? game)); };
            box.ValueChanged += (_, _) => { if (own.IsChecked != true && box.Value is decimal d) set((int)d); };
            return new StackPanel
            {
                Spacing = 4,
                Children =
                {
                    RowOf(name, new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { box, own } }),
                    new TextBlock { Text = note, Foreground = Ui.Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap },
                },
            };
        }
        var page = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                Row("Hearts", l.Hearts, 20, 99, v => l.Hearts = v, "Heart containers and pieces give up to this many (the game: 20). The HUD makes room for more rows."),
                Row("Magic", l.Magic, 128, 999, v => l.Magic = v, "Units in a full meter (the game: 128): the items cost what they cost, so a bigger meter lasts longer."),
                Row("Rupees", l.Rupees, 999, 99999, v => l.Rupees = v, "The most rupees (the game: 999); the HUD shows as many digits."),
                Row("Bombs", l.Bombs, 10, 999, v => l.Bombs = v, "The most bombs whatever the upgrades (the game's: 10, up to 50 with the fairy's upgrades)."),
                Row("Arrows", l.Arrows, 30, 999, v => l.Arrows = v, "The most arrows whatever the upgrades (the game's: 30, up to 70 with the fairy's upgrades)."),
            },
        };
        return new StackPanel
        {
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = "What Link carries", Classes = { "title" }, FontSize = 24 },
                new TextBlock { Text = "The most of each Link can have, for every game file of this game data.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                DetailCard("At most", null, page),
            },
        };
    }

    // ---- the self test's hands
    internal void TestWeaponDamage(int cls, int row, int v) => _sprites.WeaponDamages[cls * 8 + row] = v;
    internal void TestItem(int i) { _ownItem = -1; _item = i; ShowItems(); }

    private static string MagicWords(int m) => m switch { >= 128 => "all", 64 => "half", 32 => "a quarter", 16 => "an eighth", 8 => "a sixteenth", _ => $"{m}/128" };

    // ---------------------------------------------------------------- Shops

    private static readonly (string Name, int Sprite)[] kWares =
    {
        ("Red potion", -1), ("Fighter's shield", -1), ("Fire shield", -1), ("Heart", 0xd8), ("Arrows (10)", 0xe2), ("Bombs (10)", 0xde), ("Bee", 0x79),
    };

    private int _shopChosen;

    // the shops: every shop's prices first (each ware wherever it is sold), then each shop its own wares and prices
    private void ShowShops()
    {
        _tab = "Shops";
        var shops = GameSprites.GameShops();
        var rows = new List<(string, string, Control, bool)>
        {
            ("Every shop", "each ware's price wherever it is sold", IconPic(Ui.Chest), !_sprites.ShopPrices.SequenceEqual(GameSprites.OriginalShopPrices)),
        };
        foreach (var (room, area, wares) in shops)
        {
            var own = _sprites.Shops.FirstOrDefault(x => x.Room == room && x.Area == area);
            var now = Enumerable.Range(0, 3).Select(i => own?.Wares[i] is int w && w != 0 ? w : wares[i]).ToArray();
            string sub = string.Join(", ", now.Select(w => w < 0 ? "(empty)" : kWares[w - 7].Name));
            rows.Add((ShopName(room, area), sub, IconPic(Ui.Chest), own != null && !own.Empty));
        }
        _shopChosen = Math.Clamp(_shopChosen, 0, rows.Count - 1);
        Control detail = _shopChosen == 0 ? EveryShop() : ShopDetail(shops[_shopChosen - 1]);
        ListAndDetail("Shops", $"{shops.Count} shops", rows, _shopChosen, k => { _shopChosen = k; ShowShops(); }, detail);
    }

    private static string ShopName(int room, int area) => $"Shop of {MapCatalog.AreaName(area)}";

    private Control EveryShop()
    {
        var rows = new StackPanel { Spacing = 0 };
        for (int i = 0; i < 7; i++)
        {
            int k = i;
            var box = new NumericUpDown { Minimum = 0, Maximum = 999, Value = _sprites.ShopPrices[i], FormatString = "0", Width = 160 };
            string Mark(int p) => (p == 0 ? "free · " : "") + (p != GameSprites.OriginalShopPrices[k] ? $"the game's: {GameSprites.OriginalShopPrices[k]}" : "");
            var mark = new TextBlock { Text = Mark(_sprites.ShopPrices[i]), Foreground = Ui.Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            box.ValueChanged += (_, _) => { if (box.Value is decimal d) { WorldBefore(); _sprites.ShopPrices[k] = (int)d; mark.Text = Mark((int)d); } };
            rows.Children.Add(WareLine(i, new StackPanel { Orientation = Orientation.Horizontal, Children = { box, mark } }, i == 0));
        }
        var back = new Button { Content = "Put the game's back" };
        back.Click += (_, _) => { WorldBefore(); _sprites.ShopPrices = GameSprites.OriginalShopPrices.ToArray(); ShowShops(); };
        return new StackPanel
        {
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = "Every shop", Classes = { "title" }, FontSize = 24 },
                new TextBlock { Text = "Each ware's price in every shop that sells it (a shop's own price, on its page, comes first). A price changed is drawn under the ware in the HUD's digits.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                back,
                DetailCard("On sale", "the price in rupees", rows),
            },
        };
    }

    private Control WareLine(int ware, Control right, bool first)
    {
        var pic = kWares[ware].Sprite >= 0 ? SpritePic(kWares[ware].Sprite, 28) : IconPic(Ui.Chest);
        var line = new Grid { ColumnDefinitions = new ColumnDefinitions("40,170,*"), Margin = new Thickness(10, 6) };
        line.Children.Add(new Border { Width = 34, Height = 34, CornerRadius = new CornerRadius(8), Background = Ui.Bg, Child = pic });
        var n = new TextBlock { Text = kWares[ware].Name, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
        Grid.SetColumn(n, 1); line.Children.Add(n);
        Grid.SetColumn(right, 2); line.Children.Add(right);
        return first ? line : new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 1, 0, 0), Child = line };
    }

    // a shop's three places: what is there (or nothing), its price there
    private Control ShopDetail((int Room, int Area, int[] Wares) shop)
    {
        var own = _sprites.Shops.FirstOrDefault(x => x.Room == shop.Room && x.Area == shop.Area);
        var places = new StackPanel { Spacing = 8 };
        string[] where = { "Left", "Middle", "Right" };
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            int ware = own?.Wares[k] is int w && w != 0 ? w : shop.Wares[k];
            var pick = new ComboBox { Width = 190 };
            pick.Items.Add("(empty)");
            foreach (var (n, _) in kWares) pick.Items.Add(n);
            pick.SelectedIndex = ware < 0 ? 0 : ware - 6;
            int everywhere = ware < 0 ? 0 : _sprites.ShopPrices[ware - 7];
            int price = own?.Prices[k] is int p && p != 0 ? Math.Max(0, p) : everywhere;
            var box = new NumericUpDown { Minimum = 0, Maximum = 999, Value = price, FormatString = "0", Width = 130, IsEnabled = ware > 0 };
            var mark = new TextBlock { Foreground = Ui.Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
            string game = $"the game's: {kWares[shop.Wares[k] - 7].Name}, {GameSprites.OriginalShopPrices[shop.Wares[k] - 7]} rupees";
            void Mark(int pr) => mark.Text = ware < 0 ? $"nothing there · {game}" : (pr == 0 ? "free · " : "") + (ware != shop.Wares[k] || pr != GameSprites.OriginalShopPrices[ware - 7] ? game : "as the game");
            Mark(price);
            pick.SelectionChanged += (_, _) =>
            {
                var d = _sprites.Shop(shop.Room, shop.Area);
                int v = pick.SelectedIndex == 0 ? -1 : pick.SelectedIndex + 6;
                d.Wares[k] = v == shop.Wares[k] ? 0 : v;
                d.Prices[k] = 0;   // (its price: the ware's, wherever it is sold, until changed here)
                Avalonia.Threading.Dispatcher.UIThread.Post(ShowShops);
            };
            box.ValueChanged += (_, _) =>
            {
                if (box.Value is not decimal dv) return;
                var d = _sprites.Shop(shop.Room, shop.Area);
                int v = (int)dv;
                d.Prices[k] = v == everywhere ? 0 : v == 0 ? -1 : v;
                Mark(v);
            };
            places.Children.Add(new Border
            {
                Background = Ui.Bg, CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 8),
                Child = new StackPanel
                {
                    Spacing = 6,
                    Children =
                    {
                        new TextBlock { Text = where[k], FontWeight = FontWeight.Bold },
                        new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = { pick, Ui.Icon(Ui.Star, 14, Ui.Brush("#3f7fe0")), box } },
                        mark,
                    },
                },
            });
        }
        var back = new Button { Content = "Put the game's back" };
        back.Click += (_, _) => { _sprites.Shops.RemoveAll(x => x.Room == shop.Room && x.Area == shop.Area); ShowShops(); };
        return new StackPanel
        {
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = ShopName(shop.Room, shop.Area), Classes = { "title" }, FontSize = 22, TextWrapping = TextWrapping.Wrap },
                new TextBlock { Text = $"What this shopkeeper puts out, left to right, and its price here (an empty place: the others are centered). Its room: {MapCatalog.Title(shop.Room)}; the same room reached from another area is another shop.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                back,
                DetailCard("On sale here", "the ware, its price in rupees", places),
            },
        };
    }

    // ---- the self test's hands
    internal void TestShop(int i) { _shopChosen = i; ShowShops(); }
    internal List<(int Room, int Area, int[] Wares)> TestShops => GameSprites.GameShops();

    // ---------------------------------------------------------------- Dungeons

    private static readonly (int Id, string Name, int Boss)[] kDungeons =
    {
        (0, "Hyrule Castle Sewers", -1), (1, "Hyrule Castle", -1), (2, "Eastern Palace", 0x53), (3, "Desert Palace", 0x54), (10, "Tower of Hera", 0x09),
        (4, "Agahnim's Tower", 0x7a), (6, "Palace of Darkness", 0x92), (5, "Swamp Palace", 0x8c), (8, "Skull Woods", 0x88), (11, "Thieves' Town", 0xce),
        (9, "Ice Palace", 0xa2), (7, "Misery Mire", 0xbd), (12, "Turtle Rock", 0xcb), (13, "Ganon's Tower", 0x7a),
    };
    private int _dungeon = 2;

    private static readonly string[] kRewards = { "pendant 1", "pendant 2", "pendant 3", "crystal 1", "crystal 2", "crystal 3", "crystal 4", "crystal 5", "crystal 6", "crystal 7" };
    private static string RewardName(string r) => r switch
    {
        "pendant 1" => "Pendant of Courage", "pendant 2" => "Pendant of Power", "pendant 3" => "Pendant of Wisdom",
        null => "none", _ => "Crystal " + r[8..],
    };

    private RoomEvents _rm;
    private EventTables _evTables;
    private Func<string, List<int>> _dungeonRoomIds;

    /// <summary>The editor's rooms (sprites, chests) and entrances, for the dungeons' boss, chests and music.</summary>
    internal void UseRooms(RoomEvents rm, EventTables tables, Func<string, List<int>> rooms) { _rm = rm; _evTables = tables; _dungeonRoomIds = rooms; }

    // each boss: its room in the game, the sprite types it is made of (as its room has them), its room's overlords
    // (the Armos Knights' coordinator goes with them; Mothula's moving floor is its room's and stays out of others)
    private static readonly (int Boss, int Room, int[] Family, int[] Overlords, bool TakeOverlords)[] kBosses =
    {
        (0x53, 0xc8, new[] { 0x53 }, new[] { 0x19 }, true), (0x54, 0x33, new[] { 0x54 }, new int[0], false), (0x09, 0x07, new[] { 0x09 }, new int[0], false),
        (0x7a, 0x20, new[] { 0x7a }, new int[0], false), (0x92, 0x5a, new[] { 0x92 }, new int[0], false), (0x8c, 0x06, new[] { 0x8c, 0x8d }, new int[0], false),
        (0x88, 0x29, new[] { 0x88 }, new[] { 0x07 }, false), (0xce, 0xac, new[] { 0xce }, new int[0], false), (0xa2, 0xde, new[] { 0xa2, 0xa3, 0xa4 }, new int[0], false),
        (0xbd, 0x90, new[] { 0xbd, 0xbe }, new int[0], false), (0xcb, 0xa4, new[] { 0xcb, 0xcc, 0xcd }, new int[0], false),
    };

    private static bool Of((int Boss, int Room, int[] Family, int[] Overlords, bool TakeOverlords) b, RmSprite s, bool taking) =>
        s.IsOverlord ? (!taking || b.TakeOverlords) && b.Overlords.Contains(s.Type) : !s.IsKeyDrop && b.Family.Contains(s.Type);
    // each dungeon's boss room in the game
    private static int BossRoom(int dungeon) => dungeon switch
    {
        2 => 0xc8, 3 => 0x33, 10 => 0x07, 4 => 0x20, 6 => 0x5a, 5 => 0x06, 8 => 0x29, 11 => 0xac, 9 => 0xde, 7 => 0x90, 12 => 0xa4, 13 => 0x0d, _ => -1,
    };

    // the boss in a room now (the first boss sprite of its list)
    private int BossIn(int room) => room < 0 || _rm == null ? -1 : _rm.Sprites(room).Where(s => !s.IsOverlord && !s.IsKeyDrop).Select(s => (int)s.Type).FirstOrDefault(t => kBosses.Any(b => b.Boss == t), -1);

    // another boss in a dungeon's boss room: the old one's sprites out, the new one's as its own room has them, moved
    // to where the old one stood (its middle: the rooms' arenas are not in the same quarter); the room's sprite
    // graphics those of the new one's room
    private void SetBoss(int room, int boss)
    {
        var to = kBosses.First(b => b.Boss == boss);
        var from = kBosses.First(b => b.Boss == BossIn(room));
        var old = _rm.Sprites(room).Where(s => Of(from, s, false)).ToList();
        var mine = _rm.Sprites(room).Where(s => !Of(from, s, false)).ToList();
        var add = _rm.Sprites(to.Room).Where(s => Of(to, s, true)).ToList();
        static (double X, double Y) Middle(List<RmSprite> l) { var b = l.Where(s => !s.IsOverlord).ToList(); return b.Count == 0 ? (16, 16) : (b.Average(s => s.X), b.Average(s => s.Y)); }
        var (ox, oy) = Middle(old);
        var (nx, ny) = Middle(add);
        int dx = (int)Math.Round(ox - nx), dy = (int)Math.Round(oy - ny);
        mine.AddRange(add.Select(s => s.At(Math.Clamp(s.X + dx, 0, 31), Math.Clamp(s.Y + dy, 0, 31))));
        _rm.SetSprites(room, mine);
        var h = _props.Header(room);
        h[3] = _props.Header(to.Room)[3];
        _props.SetHeader(room, h);
    }

    // a dungeon's entrances (kEntranceData_palace: the dungeon * 2)
    private List<int> DungeonEntrances(int dungeon) => _evTables == null ? new() :
        Enumerable.Range(0, _evTables.Entrances.Count).Where(e => _evTables.Entrances.Get(EventTables.E + "palace", e) == dungeon * 2).ToList();

    private static readonly (int Item, string Name)[] kDungeonThings =
    {
        (0x32, "Big key"), (0x33, "Compass"), (0x25, "Map"), (0x24, "Small key"),
    };

    private void ShowDungeons()
    {
        _tab = "Dungeons";
        int chosen = Array.FindIndex(kDungeons, d => d.Id == _dungeon);
        string NameOf((int Id, string Name, int Boss) d) => _sprites.More.DungeonNames.TryGetValue(d.Id, out var n) ? n : d.Name;
        int BossNow((int Id, string Name, int Boss) d) => BossRoom(d.Id) is int r && r >= 0 && BossIn(r) is int b && b >= 0 ? b : d.Boss;
        var rows = kDungeons.Select(d =>
        {
            _sprites.Prizes.TryGetValue(d.Id, out var r);
            int bn = BossNow(d);
            string boss = bn >= 0 ? SpriteName(bn) : "none";
            bool changed = r != null && _sprites.OriginalPrizes.TryGetValue(d.Id, out var o) && o != r || _sprites.More.DungeonNames.ContainsKey(d.Id) || bn != d.Boss;
            return (NameOf(d), $"Boss: {boss} · Reward: {RewardName(r)}", bn >= 0 ? SpritePic(bn, 34) : IconPic(Ui.Door), changed);
        }).ToList();
        var dn = kDungeons[Math.Max(0, chosen)];
        int bossNow = BossNow(dn);
        var page = new StackPanel { Spacing = 12 };
        page.Children.Add(new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 14,
            Children =
            {
                new Border { Width = 96, Height = 96, CornerRadius = new CornerRadius(12), Background = Ui.MapBack, Child = bossNow >= 0 ? SpritePic(bossNow, 80) : IconPic(Ui.Door) },
                new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { new TextBlock { Text = NameOf(dn), Classes = { "title" }, FontSize = 24 }, new TextBlock { Text = bossNow >= 0 ? "Boss: " + SpriteName(bossNow) + " (its numbers: Characters › Bosses)" : "No boss", Foreground = Ui.Muted } } },
            },
        });
        var settings = new List<(string, Control)>();

        // its name
        var name = new TextBox { Text = NameOf(dn), Width = 280, HorizontalAlignment = HorizontalAlignment.Left };
        void SetName()
        {
            string t = name.Text?.Trim() ?? "";
            if (t.Length == 0 || t == dn.Name) _sprites.More.DungeonNames.Remove(dn.Id); else _sprites.More.DungeonNames[dn.Id] = t;
            Avalonia.Threading.Dispatcher.UIThread.Post(ShowDungeons);
        }
        name.LostFocus += (_, _) => { if ((name.Text?.Trim() ?? "") != NameOf(dn)) SetName(); };
        name.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; SetName(); } };
        settings.Add(("Name", name));

        // its reward
        if (_sprites.Prizes.TryGetValue(dn.Id, out var reward))
        {
            var box = new ComboBox { ItemsSource = kRewards.Select(RewardName).ToList(), SelectedIndex = Array.IndexOf(kRewards, reward), HorizontalAlignment = HorizontalAlignment.Stretch };
            box.SelectionChanged += (_, _) => { if (box.SelectedIndex >= 0) { WorldBefore(); _sprites.Prizes[dn.Id] = kRewards[box.SelectedIndex]; ShowDungeons(); } };
            settings.Add(("Reward", box));
        }
        else settings.Add(("Reward", new TextBlock { Text = "none (the story's)", Foreground = Ui.Muted }));

        // its boss
        int bossRoom = BossRoom(dn.Id);
        if (bossRoom >= 0 && _rm != null && _props != null && bossNow >= 0)
        {
            var box = new ComboBox { ItemsSource = kBosses.Select(b => SpriteName(b.Boss)).ToList(), SelectedIndex = Array.FindIndex(kBosses, b => b.Boss == bossNow), HorizontalAlignment = HorizontalAlignment.Stretch };
            box.SelectionChanged += (_, _) =>
            {
                if (box.SelectedIndex < 0 || kBosses[box.SelectedIndex].Boss == BossIn(bossRoom)) return;
                SetBoss(bossRoom, kBosses[box.SelectedIndex].Boss);
                Avalonia.Threading.Dispatcher.UIThread.Post(ShowDungeons);
            };
            settings.Add(("Boss", box));
        }

        // its music
        var doors = DungeonEntrances(dn.Id);
        if (doors.Count > 0)
        {
            var tracks = Tracks;
            int now = _evTables.Entrances.Get(EventTables.E + "musicTrack", doors[0]);
            int game = _evTables.Entrances.Get(EventTables.E + "musicTrack", doors[0]);
            var box = new ComboBox { ItemsSource = tracks.Select(t => t.Name).ToList(), SelectedIndex = tracks.FindIndex(t => t.Id == now), HorizontalAlignment = HorizontalAlignment.Stretch };
            box.SelectionChanged += (_, _) =>
            {
                if (box.SelectedIndex < 0) return;
                foreach (int e in doors) _evTables.Entrances.Set(EventTables.E + "musicTrack", e, tracks[box.SelectedIndex].Id);
            };
            settings.Add(("Music", box));
        }
        page.Children.Add(DetailCard("The dungeon", "its name (the editor's lists, the mods'), its reward (what its boss leaves: the story counts the pendants and crystals), its boss (as it is in its own room), its music (from each of its doors)", Stack(settings.Select(s => RowOf(s.Item1, s.Item2)))));

        // its chests: the big key, the compass, the map, the small keys, where they are
        var ids = _dungeonRoomIds?.Invoke(dn.Name) ?? new();
        if (_rm != null && ids.Count > 0)
        {
            var list = new StackPanel { Spacing = 6 };
            var things = kDungeonThings.Select(t => t.Name).Concat(new[] { "Something else" }).ToList();
            int count = 0;
            foreach (int room in ids)
            {
                var chests = _rm.ChestsOf(room);
                for (int i = 0; i < chests.Count; i++)
                {
                    int k = i, r = room;
                    var c = chests[i];
                    int at = Array.FindIndex(kDungeonThings, t => t.Item == c.Item);
                    count++;
                    var box = new ComboBox { ItemsSource = at >= 0 ? things.Take(4).ToList() : things, SelectedIndex = at >= 0 ? at : 4, Width = 170 };
                    box.SelectionChanged += (_, _) =>
                    {
                        if (box.SelectedIndex is < 0 or > 3) return;
                        var now = _rm.ChestsOf(r);
                        now[k] = now[k] with { Item = kDungeonThings[box.SelectedIndex].Item };
                        _rm.SetChests(r, now);
                        Avalonia.Threading.Dispatcher.UIThread.Post(ShowDungeons);
                    };
                    string what = at >= 0 ? "" : Events.ItemName((Triforge.Api.ReceiptId)c.Item);
                    var line = new Grid { ColumnDefinitions = new ColumnDefinitions("*,180") };
                    line.Children.Add(new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { new TextBlock { Text = MapCatalog.Title(room) + (c.Big ? " · the big chest" : "") }, new TextBlock { Text = at >= 0 ? "" : what, Foreground = Ui.Muted, FontSize = 12 } } });
                    Grid.SetColumn(box, 1); line.Children.Add(box);
                    list.Children.Add(new Border { Background = Ui.Bg, CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 5), Child = line });
                }
            }
            var all = ids.SelectMany(r => _rm.ChestsOf(r)).ToList();
            string sum = $"{all.Count(c => c.Item == 0x24)} small keys · big key {(all.Any(c => c.Item == 0x32) ? "yes" : "none")} · compass {(all.Any(c => c.Item == 0x33) ? "yes" : "none")} · map {(all.Any(c => c.Item == 0x25) ? "yes" : "none")}";
            page.Children.Add(DetailCard("Its chests", count == 0 ? "none" : sum + " (the keys enemies drop and the pots' are the rooms' own: Events in the editor)", list));
        }

        var rooms = _dungeonRooms?.Invoke(dn.Name) ?? new();
        var roomList = new StackPanel { Spacing = 2 };
        foreach (var g in rooms.GroupBy(r => r.Floor))
        {
            roomList.Children.Add(new TextBlock { Text = g.Key, Foreground = Ui.Gold, FontWeight = FontWeight.Bold, Margin = new Thickness(2, 6, 0, 2) });
            foreach (var r in g) roomList.Children.Add(new Border { Background = Ui.Bg, CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 5), Child = new TextBlock { Text = r.Room } });
        }
        page.Children.Add(DetailCard("Its rooms", rooms.Count == 0 ? "none found" : $"{rooms.Count} · to change one: Go to a map, in the editor", roomList));
        ListAndDetail("Dungeons", $"{kDungeons.Length} in the game", rows, chosen, k => { _dungeon = kDungeons[k].Id; ShowDungeons(); }, page);
    }

    // ---- the self test's hands
    internal void TestDungeon(int id) { _dungeon = id; ShowDungeons(); }
    internal int TestBossIn(int dungeon) => BossIn(BossRoom(dungeon));
    internal void TestSetBoss(int dungeon, int boss) => SetBoss(BossRoom(dungeon), boss);

    // ---------------------------------------------------------------- Places

    private int _place;

    // the overworld's areas (a large one once): its name, its music at each moment of the story, its colours, its graphics
    private static List<int> PlaceAreas()
    {
        var list = new List<int>();
        var covered = new HashSet<int>();
        for (int a = 0; a < 0x80; a++)
        {
            if (covered.Contains(a)) continue;
            if (MapCatalog.IsLarge(a)) foreach (int q in new[] { a + 1, a + 8, a + 9 }) covered.Add(q);
            list.Add(a);
        }
        return list;
    }

    private void ShowPlaces()
    {
        _tab = "Places";
        if (_props == null) { _main.Content = new TextBlock { Text = "The places come from the editor's maps.", Margin = new Thickness(20) }; return; }
        var areas = PlaceAreas();
        _place = Math.Clamp(_place, 0, areas.Count - 1);
        string Music(int a) => MapProperties.MusicPlaces(a) is { Length: > 0 } m ? TrackName(_props.Get(m[^1].Table, m[^1].Index) & 0xf) : "none";
        var rows = areas.Select(a => (MapCatalog.AreaName(a), $"{(a < 0x40 ? "Light World" : "Dark World")} · music: {Music(a)}" + (_advanced ? $" · colours {_props.Get("kOverworldBgPalettes", a)}" : ""),
            IconPic(Ui.Map), _sprites.More.AreaNames.ContainsKey(a))).ToList();
        int area = areas[_place];
        var page = new StackPanel { Spacing = 12 };
        page.Children.Add(new TextBlock { Text = MapCatalog.AreaName(area), Classes = { "title" }, FontSize = 24 });
        page.Children.Add(new TextBlock { Text = $"{(area < 0x40 ? "Light World" : "Dark World")} {(_advanced ? $" · area {area:X2}" : "")}{(MapCatalog.IsLarge(area) ? " (2 × 2 screens)" : "")}. Its tiles, doors and people: Go to the map, in the editor.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap });

        // its name
        var name = new TextBox { Text = MapCatalog.AreaName(area), Width = 280, HorizontalAlignment = HorizontalAlignment.Left };
        void SetName()
        {
            string t = name.Text?.Trim() ?? "";
            if (t.Length == 0 || t == MapCatalog.GameAreaName(area)) _sprites.More.AreaNames.Remove(area); else _sprites.More.AreaNames[area] = t;
            Avalonia.Threading.Dispatcher.UIThread.Post(ShowPlaces);
        }
        name.LostFocus += (_, _) => { if ((name.Text?.Trim() ?? "") != MapCatalog.AreaName(area)) SetName(); };
        name.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; SetName(); } };
        var nameRow = new StackPanel { Spacing = 4, Children = { name } };
        if (_sprites.More.AreaNames.ContainsKey(area)) nameRow.Children.Add(new TextBlock { Text = $"The game's: {MapCatalog.GameAreaName(area)} (empty: back to it)", Foreground = Ui.Muted, FontSize = 12 });
        page.Children.Add(DetailCard("Its name", "in the editor's lists", nameRow));

        // its music at each moment of the story (kOwMusicSets: the low half of each byte)
        var music = MapProperties.MusicPlaces(area);
        if (music.Length > 0)
        {
            var tracks = Enumerable.Range(0, 16).Select(TrackName).ToList();
            var list = new StackPanel { Spacing = 8 };
            foreach (var (table, index, step) in music)
            {
                var box = new ComboBox { ItemsSource = tracks, SelectedIndex = _props.Get(table, index) & 0xf, HorizontalAlignment = HorizontalAlignment.Stretch };
                box.SelectionChanged += (_, _) => { if (box.SelectedIndex >= 0) _props.Set(table, index, (byte)(_props.Get(table, index) & 0xf0 | box.SelectedIndex)); };
                list.Children.Add(RowOf(step, box));
            }
            page.Children.Add(DetailCard("Its music", "at each moment of the story (Music: a track of one's own)", list));
        }

        // its colours (kOverworldBgPalettes) and graphics (kOverworldAuxTileThemeIndexes): the areas sharing each
        Control Choice(string table, string what)
        {
            var values = areas.GroupBy(x => (int)_props.Get(table, x)).OrderBy(g => g.Key)
                .Select(g => (g.Key, (_advanced ? $"{what} {g.Key} - like " : "Like ") + string.Join(", ", g.Select(MapCatalog.AreaName).Distinct().Take(3)))).ToList();
            var box = new ComboBox { ItemsSource = values.Select(v => v.Item2).ToList(), SelectedIndex = values.FindIndex(v => v.Key == _props.Get(table, area)), HorizontalAlignment = HorizontalAlignment.Stretch };
            box.SelectionChanged += (_, _) =>
            {
                if (box.SelectedIndex < 0) return;
                // (a large area: its four cells alike)
                foreach (int c in MapCatalog.IsLarge(area) ? new[] { area, area + 1, area + 8, area + 9 } : new[] { area }) _props.Set(table, c, (byte)values[box.SelectedIndex].Key);
                Avalonia.Threading.Dispatcher.UIThread.Post(ShowPlaces);
            };
            return box;
        }
        page.Children.Add(DetailCard("Its look", "the colours and graphics of the areas named", new StackPanel { Spacing = 8, Children = { RowOf("Colours", Choice("kOverworldBgPalettes", "Colours")), RowOf("Graphics", Choice("kOverworldAuxTileThemeIndexes", "Graphics")) } }));

        int theme = _props.Get("kOverworldAuxTileThemeIndexes", area);
        var wrap = new WrapPanel();
        int sheetNo = 0;
        foreach (int pack in PlaceSheets(theme, area >= 0x40).Distinct())
        {
            var s = _sheets.Scenery.FirstOrDefault(x => x.Index == pack);
            if (s == null) continue;
            var pic = new Controls.PixelCanvas { Zoom = 1, ShowGrid = false, IsHitTestVisible = false, HorizontalAlignment = HorizontalAlignment.Center };
            pic.Show(s.Indexes, 128, s.Height, Greys(8));
            var b = new Button { Content = new StackPanel { Spacing = 4, Children = { pic, new TextBlock { Text = _advanced ? s.Name : $"Sheet {++sheetNo}", FontSize = 12.5, HorizontalAlignment = HorizontalAlignment.Center } } }, Margin = new Thickness(0, 0, 6, 6) };
            ToolTip.SetTip(b, "Paint it in the Pixel Studio");
            b.Click += (_, _) => { _sheet = s; _work = s.Indexes.ToArray(); _part = PartAt(0, 0); OpenStudio(new SheetDoc(this)); };
            wrap.Children.Add(b);
        }
        page.Children.Add(DetailCard("Its sheets", "the scenery's graphics its tiles are drawn from: a click paints one in the Pixel Studio (a change shows in every area that loads it)", wrap));
        ListAndDetail("Places", $"{areas.Count} areas", rows, _place, k => { _place = k; ShowPlaces(); }, page);
    }

    private static string TrackName(int t) => t == 0 ? "None (silence)" : Enum.IsDefined((Triforge.Api.MusicTrack)t) ? Events.Words(((Triforge.Api.MusicTrack)t).ToString()) : $"Track {t}";

    // ---- the self test's hands
    internal void TestPlaceArea(int area) { _place = PlaceAreas().IndexOf(area); ShowPlaces(); }

    private static List<int> PlaceSheets(int theme, bool dark)
    {
        int mti = dark ? 0x21 : 0x20;
        int Aux(int i) => Triforge.ZeldaGame.LoadGfx.kAuxTilesets[theme, i] != 0 ? Triforge.ZeldaGame.LoadGfx.kAuxTilesets[theme, i] : Triforge.ZeldaGame.LoadGfx.kMainTilesets[mti, 3 + i];
        return new List<int>
        {
            Triforge.ZeldaGame.LoadGfx.kMainTilesets[mti, 0], Triforge.ZeldaGame.LoadGfx.kMainTilesets[mti, 1], Triforge.ZeldaGame.LoadGfx.kMainTilesets[mti, 2],
            Aux(0), Aux(1), Aux(2), Aux(3), Triforge.ZeldaGame.LoadGfx.kMainTilesets[mti, 7],
        };
    }

    private static StackPanel Stack(IEnumerable<Control> items)
    {
        var p = new StackPanel { Spacing = 8 };
        foreach (var c in items) p.Children.Add(c);
        return p;
    }

    // ---- the self test's hands
    internal void TestShopPrice(int ware, int price) { WorldBefore(); _sprites.ShopPrices[ware] = price; }
}
