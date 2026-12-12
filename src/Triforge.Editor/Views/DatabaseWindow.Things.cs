using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// The database's Drops and Game start: the game's seven prize packs (each eight things the game takes in turn when an
/// enemy of that pack is defeated: a click on a place, then on a thing to pick up), the enemies using each; what a new
/// game file begins with (hearts, magic, rupees, bombs, arrows, Link's items and equipment; the game's own: three
/// hearts, nothing else). Kept in the game data's database file, given to the game as it opens the game data.
/// </summary>
public sealed partial class DatabaseWindow
{
    private int _pack, _packPlace;
    private int[] _packsBefore;
    private string _startBefore;

    private void ThingsBefore()
    {
        _packsBefore ??= _sprites.PrizePacks.ToArray();
        _startBefore ??= System.Text.Json.JsonSerializer.Serialize(_sprites.Start);
    }

    private void PutThingsBack()
    {
        if (_packsBefore != null) _sprites.PrizePacks = _packsBefore;
        if (_startBefore != null) _sprites.Start = System.Text.Json.JsonSerializer.Deserialize<GameDatabase.StartData>(_startBefore);
    }

    private static readonly string[] kPackNames = { "Hearts", "Rupees", "Magic", "Bombs", "Arrows", "Mixed", "Hearts & magic" };

    // ---------------------------------------------------------------- Drops

    private void ShowDrops()
    {
        _tab = "Drops";
        var list = new StackPanel { Spacing = 6 };
        for (int p = 0; p < 7; p++)
        {
            int k = p;
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
            for (int i = 0; i < 8; i++)
            {
                var pic = new Panel { Width = 26, Height = 26 };
                SpritePicture(_sprites.PrizePacks[p * 8 + i], pic, 22);
                row.Children.Add(new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(7), Background = Ui.Bg, Child = pic });
            }
            bool changed = !Enumerable.Range(0, 8).All(i => _sprites.PrizePacks[p * 8 + i] == _sprites.OriginalPrizePacks[p * 8 + i]) || _sprites.More.DropChances[p] >= 0;
            var card = new Border
            {
                CornerRadius = new CornerRadius(12), Padding = new Thickness(12, 8), Cursor = new Cursor(StandardCursorType.Hand),
                Background = k == _pack ? Ui.Sel : Ui.Island, BorderBrush = k == _pack ? Ui.Gold : Brushes.Transparent, BorderThickness = new Thickness(2),
                Child = new StackPanel
                {
                    Spacing = 6,
                    Children =
                    {
                        new TextBlock { Text = $"Pack {p + 1} · {kPackNames[p]}" + (changed ? "  ●" : ""), FontWeight = FontWeight.Bold },
                        new TextBlock { Text = ChanceWords(PackChance(p)) + " an enemy of it is defeated", Foreground = Ui.Muted, FontSize = 12 },
                        row,
                    },
                },
            };
            card.PointerPressed += (_, e) => { e.Handled = true; _pack = k; _packPlace = 0; ShowDrops(); };
            list.Children.Add(card);
        }
        list.Children.Add(OtherDropsCard(7, "Bushes, pots and rocks", "what a secret under them gives", Enumerable.Range(18, 4).Select(SecretOf),
            _sprites.More.Secrets.Any(v => v >= 0) || _sprites.More.SecretsOutdoor != null));
        list.Children.Add(OtherDropsCard(8, "The digging game", "what the shovel turns up there", Enumerable.Range(0, 4).Select(DigOf), _sprites.More.DigPrizes.Any(v => v >= 0)));
        var left = new DockPanel { Margin = new Thickness(12, 14, 6, 0) };
        left.Children.Add(Docked(new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 10, Margin = new Thickness(4, 0, 0, 10),
            Children = { new TextBlock { Text = "Drops", Classes = { "title" }, FontSize = 19 }, new TextBlock { Text = "7 packs shared by the enemies, bushes, digging", Foreground = Ui.Muted, FontSize = 13, VerticalAlignment = VerticalAlignment.Bottom } },
        }, Dock.Top));
        left.Children.Add(new ScrollViewer { Content = list, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled });
        var body = new DockPanel();
        body.Children.Add(Docked(new Border { Width = 438, BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 0, 1, 0), Child = left }, Dock.Left));
        body.Children.Add(new ScrollViewer { Content = new Border { Padding = new Thickness(16, 14, 18, 18), Child = _pack == 7 ? SecretsDetail() : _pack == 8 ? DigDetail() : PackDetail() } });
        _main.Content = body;
    }

    private Control PackDetail()
    {
        int p = _pack;
        // the eight places
        var places = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        for (int i = 0; i < 8; i++)
        {
            int k = i;
            var pic = new Panel { Width = 40, Height = 40 };
            SpritePicture(_sprites.PrizePacks[p * 8 + i], pic, 32);
            var b = new Border
            {
                Width = 52, Height = 52, CornerRadius = new CornerRadius(10), Background = Ui.Bg, Cursor = new Cursor(StandardCursorType.Hand),
                BorderThickness = new Thickness(2), BorderBrush = k == _packPlace ? Ui.Gold : Brushes.Transparent, Child = pic,
            };
            ToolTip.SetTip(b, $"Place {i + 1}: {SpriteName(_sprites.PrizePacks[p * 8 + i])}");
            b.PointerPressed += (_, e) => { e.Handled = true; _packPlace = k; ShowDrops(); };
            places.Children.Add(b);
        }
        // the things to pick up
        var things = new WrapPanel();
        foreach (var s in _sprites.All.Where(x => x.Kind == ActorKind.Pickup))
        {
            var pic = new Panel { Width = 30, Height = 30 };
            SpritePicture(s.Id, pic, 26);
            bool on = _sprites.PrizePacks[p * 8 + _packPlace] == s.Id;
            var b = new Border { Width = 40, Height = 40, Margin = new Thickness(0, 0, 4, 4), CornerRadius = new CornerRadius(8), Background = on ? Ui.Sel : Ui.Bg, Cursor = new Cursor(StandardCursorType.Hand), Child = pic,
                BorderThickness = new Thickness(2), BorderBrush = on ? Ui.Gold : Brushes.Transparent };
            ToolTip.SetTip(b, s.Name);
            var id = s.Id;
            b.PointerPressed += (_, e) => { e.Handled = true; ThingsBefore(); _sprites.PrizePacks[p * 8 + _packPlace] = id; _packPlace = (_packPlace + 1) % 8; ShowDrops(); };
            things.Children.Add(b);
        }
        // the enemies using it
        var users = new WrapPanel();
        foreach (var s in _sprites.All.Where(x => x.Prize == p + 1))
        {
            var pic = new Panel { Width = 30, Height = 30 };
            SpritePicture(s.Id, pic, 28);
            var b = new Border { Width = 40, Height = 40, Margin = new Thickness(0, 0, 4, 4), CornerRadius = new CornerRadius(8), Background = Ui.Bg, Child = pic };
            ToolTip.SetTip(b, s.Name);
            users.Children.Add(b);
        }
        var back = new Button { Content = "Put the game's back" };
        back.Click += (_, _) => { ThingsBefore(); for (int i = 0; i < 8; i++) _sprites.PrizePacks[p * 8 + i] = _sprites.OriginalPrizePacks[p * 8 + i]; _sprites.More.DropChances[p] = -1; ShowDrops(); };
        var chance = ChanceBox(kPackChances, PackChance(p), Triforge.ZeldaGame.Sprite.GamePrizeMask(p), (v, isGame) => _sprites.More.DropChances[p] = isGame ? -1 : v);
        ToolTip.SetTip(chance, "How often an enemy of this pack leaves something");
        return new StackPanel
        {
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = $"Pack {p + 1} · {kPackNames[p]}", Classes = { "title" }, FontSize = 24 },
                new TextBlock { Text = "Each time an enemy of this pack leaves something, the game takes the next of these eight (in turn, for every enemy of the pack).", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                back,
                DetailCard("Chance", "how often an enemy of it leaves something", chance),
                DetailCard("Inside", "click a place, then a thing to pick up", new StackPanel { Spacing = 10, Children = { places, things } }),
                DetailCard("Used by", users.Children.Count == 0 ? "no enemy" : $"{users.Children.Count} kinds of enemies (their Drops tab changes it)", users),
            },
        };
    }

    // ---- the chances, the bushes' secrets, the digging game

    private static readonly (int Mask, string Words)[] kPackChances = { (0, "each time"), (1, "half the time"), (3, "a quarter of the time"), (7, "an eighth of the time"), (15, "a sixteenth of the time"), (255, "never") };
    private static readonly (int Mask, string Words)[] kOutdoorChances = { (0, "each time"), (8, "half the time"), (12, "a quarter of the time"), (14, "an eighth of the time"), (-1, "never") };

    private int PackChance(int p) => _sprites.More.DropChances[p] >= 0 ? _sprites.More.DropChances[p] : Triforge.ZeldaGame.Sprite.GamePrizeMask(p);
    private static string ChanceWords(int mask) => kPackChances.FirstOrDefault(c => c.Mask == mask).Words ?? $"1 time in {mask + 1}";
    private int SecretOf(int n) => _sprites.More.Secrets[n] >= 0 ? _sprites.More.Secrets[n] : Triforge.ZeldaGame.Sprite.GameSecretItem(n);
    private int DigOf(int n) => _sprites.More.DigPrizes[n] >= 0 ? _sprites.More.DigPrizes[n] : Triforge.ZeldaGame.Player.kDiggingGameGuy_Items[n];

    // a choice of chance (the game's marked), set with the mask and whether it is the game's
    private ComboBox ChanceBox((int Mask, string Words)[] choices, int now, int game, Action<int, bool> set)
    {
        var box = new ComboBox { Width = 260, ItemsSource = choices.Select(c => c.Words + (c.Mask == game ? " (the game's)" : "")).ToList(), SelectedIndex = Math.Max(0, Array.FindIndex(choices, c => c.Mask == now)) };
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedIndex < 0) return;
            ThingsBefore();
            int m = choices[box.SelectedIndex].Mask;
            set(m, m == game);
            Checkpoint();
        };
        return box;
    }

    private Border OtherDropsCard(int k, string title, string what, IEnumerable<int> shown, bool changed)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4 };
        foreach (int id in shown)
        {
            var pic = new Panel { Width = 26, Height = 26 };
            if (id > 0) SpritePicture(id, pic, 22);
            row.Children.Add(new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(7), Background = Ui.Bg, Child = pic });
        }
        var card = new Border
        {
            CornerRadius = new CornerRadius(12), Padding = new Thickness(12, 8), Cursor = new Cursor(StandardCursorType.Hand),
            Background = k == _pack ? Ui.Sel : Ui.Island, BorderBrush = k == _pack ? Ui.Gold : Brushes.Transparent, BorderThickness = new Thickness(2),
            Child = new StackPanel
            {
                Spacing = 6,
                Children =
                {
                    new TextBlock { Text = title + (changed ? "  ●" : ""), FontWeight = FontWeight.Bold },
                    new TextBlock { Text = what, Foreground = Ui.Muted, FontSize = 12 },
                    row,
                },
            },
        };
        card.PointerPressed += (_, e) => { e.Handled = true; _pack = k; _packPlace = 0; ShowDrops(); };
        return card;
    }

    // the things a drop can be: the things to pick up, and what the game's own secrets give (a bee, a cucco, soldiers...)
    private WrapPanel DropChoices(int current, Action<int> pick)
    {
        var things = new WrapPanel();
        var ids = new List<int> { 0 };
        ids.AddRange(_sprites.All.Where(x => x.Kind == ActorKind.Pickup).Select(x => x.Id));
        foreach (int extra in new[] { 0x79, 0x0b, 0x3e, 0x41, 0x42 }) if (!ids.Contains(extra)) ids.Add(extra);
        foreach (int id0 in ids)
        {
            int id = id0;
            var pic = new Panel { Width = 30, Height = 30 };
            if (id == 0) pic.Children.Add(new TextBlock { Text = "–", FontSize = 18, Foreground = Ui.Muted, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
            else SpritePicture(id, pic, 26);
            bool on = current == id;
            var b = new Border { Width = 40, Height = 40, Margin = new Thickness(0, 0, 4, 4), CornerRadius = new CornerRadius(8), Background = on ? Ui.Sel : Ui.Bg, Cursor = new Cursor(StandardCursorType.Hand), Child = pic,
                BorderThickness = new Thickness(2), BorderBrush = on ? Ui.Gold : Brushes.Transparent };
            ToolTip.SetTip(b, id == 0 ? "Nothing" : SpriteName(id));
            b.PointerPressed += (_, e) => { e.Handled = true; ThingsBefore(); pick(id); Checkpoint(); ShowDrops(); };
            things.Children.Add(b);
        }
        return things;
    }

    // a row of places (the one chosen framed): the things in them
    private StackPanel DropPlaces(IReadOnlyList<(string Tip, int Id)> places)
    {
        var row = new WrapPanel();
        for (int i = 0; i < places.Count; i++)
        {
            int k = i;
            var pic = new Panel { Width = 40, Height = 40 };
            if (places[i].Id > 0) SpritePicture(places[i].Id, pic, 32);
            var b = new Border
            {
                Width = 52, Height = 52, Margin = new Thickness(0, 0, 6, 6), CornerRadius = new CornerRadius(10), Background = Ui.Bg, Cursor = new Cursor(StandardCursorType.Hand),
                BorderThickness = new Thickness(2), BorderBrush = k == _packPlace ? Ui.Gold : Brushes.Transparent, Child = pic,
            };
            ToolTip.SetTip(b, places[i].Tip + ": " + (places[i].Id > 0 ? SpriteName(places[i].Id) : "nothing"));
            b.PointerPressed += (_, e) => { e.Handled = true; _packPlace = k; ShowDrops(); };
            row.Children.Add(b);
        }
        return new StackPanel { Children = { row } };
    }

    // the secrets' codes shown (code 4, the random item, takes one of the last four)
    private static readonly int[] kSecretCodes = { 1, 2, 3, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22 };

    private Control SecretsDetail()
    {
        _packPlace = Math.Min(_packPlace, kSecretCodes.Length - 1);
        string Tip(int code) => code >= 19 ? $"Random item, choice {code - 18}" : $"Secret {code}";
        var places = kSecretCodes.Select(c => (Tip(c), SecretOf(c - 1))).ToList();
        int n = kSecretCodes[_packPlace] - 1;
        var outdoor = ChanceBox(kOutdoorChances, _sprites.More.SecretsOutdoor ?? 8, 8, (v, isGame) => _sprites.More.SecretsOutdoor = isGame ? null : v);
        ToolTip.SetTip(outdoor, "Outdoors, how often a bush or a rock with a secret gives it (in the dungeons each time)");
        var back = new Button { Content = "Put the game's back" };
        back.Click += (_, _) => { ThingsBefore(); Array.Fill(_sprites.More.Secrets, -1); _sprites.More.SecretsOutdoor = null; Checkpoint(); ShowDrops(); };
        return new StackPanel
        {
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = "Bushes, pots and rocks", Classes = { "title" }, FontSize = 24 },
                new TextBlock { Text = "A bush, a pot or a rock lifted or cut gives the secret its place has (the maps' secrets: Events). Each secret gives a thing; the random item takes one of its four choices.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                back,
                DetailCard("Outdoors", "in the dungeons, each time", outdoor),
                DetailCard(Tip(n + 1), "click a secret, then what it gives", new StackPanel { Spacing = 10, Children = { DropPlaces(places), DropChoices(SecretOf(n), id => _sprites.More.Secrets[n] = id == Triforge.ZeldaGame.Sprite.GameSecretItem(n) ? -1 : id) } }),
            },
        };
    }

    private Control DigDetail()
    {
        _packPlace = Math.Min(_packPlace, 3);
        int n = _packPlace;
        var back = new Button { Content = "Put the game's back" };
        back.Click += (_, _) => { ThingsBefore(); Array.Fill(_sprites.More.DigPrizes, -1); Checkpoint(); ShowDrops(); };
        return new StackPanel
        {
            Spacing = 12,
            Children =
            {
                new TextBlock { Text = "The digging game", Classes = { "title" }, FontSize = 24 },
                new TextBlock { Text = "In the digging game, each stroke of the shovel turns up one of these four half the time (and, once, the piece of heart).", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                back,
                DetailCard($"Prize {n + 1}", "click a prize, then what it is", new StackPanel { Spacing = 10, Children = { DropPlaces(Enumerable.Range(0, 4).Select(i => ($"Prize {i + 1}", DigOf(i))).ToList()), DropChoices(DigOf(n), id => _sprites.More.DigPrizes[n] = id == Triforge.ZeldaGame.Player.kDiggingGameGuy_Items[n] ? -1 : id) } }),
            },
        };
    }

    internal void TestDrops(int chance, int secret, int outdoor, int dig)
    {
        ThingsBefore();
        _sprites.More.DropChances[0] = chance; _sprites.More.Secrets[0] = secret; _sprites.More.SecretsOutdoor = outdoor; _sprites.More.DigPrizes[0] = dig;
        Checkpoint();
        _pack = 7; _packPlace = 0;   // (the bushes' page shown)
        ShowDrops();
    }

    private string SpriteName(int id) => _sprites.All.FirstOrDefault(x => x.Id == id)?.Name ?? $"0x{id:X2}";

    // ---------------------------------------------------------------- Game start

    private static readonly (ItemId Item, string Name)[] kStartItems =
    {
        (ItemId.Hookshot, "Hookshot"), (ItemId.FireRod, "Fire rod"),
        (ItemId.IceRod, "Ice rod"), (ItemId.Bombos, "Bombos"), (ItemId.Ether, "Ether"), (ItemId.Quake, "Quake"), (ItemId.Lamp, "Lamp"), (ItemId.Hammer, "Hammer"),
        (ItemId.BugNet, "Bug net"), (ItemId.Book, "Book of Mudora"), (ItemId.CaneOfSomaria, "Cane of Somaria"), (ItemId.CaneOfByrna, "Cane of Byrna"),
        (ItemId.Cape, "Magic cape"),
    };

    // the items whose level the game keeps (its byte: 0 none, then each level)
    private static readonly (ItemId Item, string Name, string[] Levels)[] kStartLevels =
    {
        (ItemId.Bow, "Bow", new[] { "None", "Bow", "Bow and arrows", "Silver bow", "Silver bow and arrows" }),
        (ItemId.Boomerang, "Boomerang", new[] { "None", "Blue boomerang", "Magic boomerang" }),
        (ItemId.Mushroom, "Mushroom place", new[] { "None", "Mushroom", "Magic powder" }),
        (ItemId.Flute, "Shovel place", new[] { "None", "Shovel", "Flute", "Flute, the bird called" }),
        (ItemId.Mirror, "Mirror", new[] { "None", "Magic mirror" }),
    };

    private static readonly string[] kBottleContents = { "No bottle", "Mushroom", "Empty", "Red potion", "Green potion", "Blue potion", "Fairy", "Bee", "Good bee" };
    private static readonly string[] kProgress = { "The start (the rainy night)", "The uncle's sword taken", "Zelda rescued (at the sanctuary)", "Agahnim beaten (the Dark World)" };

    private static readonly (Equipment E, string Name, string[] Levels)[] kStartGear =
    {
        (Equipment.Sword, "Sword", new[] { "None", "Fighter's", "Master", "Tempered", "Golden" }),
        (Equipment.Shield, "Shield", new[] { "None", "Fighter's", "Fire", "Mirror" }),
        (Equipment.Armor, "Mail", new[] { "Green", "Blue", "Red" }),
        (Equipment.Gloves, "Gloves", new[] { "None", "Power glove", "Titan's mitt" }),
        (Equipment.Boots, "Pegasus boots", new[] { "No", "Yes" }),
        (Equipment.Flippers, "Zora's flippers", new[] { "No", "Yes" }),
        (Equipment.MoonPearl, "Moon pearl", new[] { "No", "Yes" }),
    };

    private void ShowStart()
    {
        _tab = "Game start";
        var st = _sprites.Start;
        Control Number(int? v, int min, int max, string game, Action<int?> set)
        {
            var box = new NumericUpDown { Minimum = min, Maximum = max, Value = v, FormatString = "0", Watermark = game, Width = 200, HorizontalAlignment = HorizontalAlignment.Left };
            box.ValueChanged += (_, _) => { ThingsBefore(); set(box.Value is decimal d ? (int)d : null); };
            return box;
        }
        var magic = new ComboBox { ItemsSource = new[] { "None (the game's)", "A quarter", "Half", "Full" }, SelectedIndex = st.Magic switch { null or 0 => 0, <= 32 => 1, <= 64 => 2, _ => 3 } };
        magic.SelectionChanged += (_, _) => { ThingsBefore(); st.Magic = magic.SelectedIndex switch { 1 => 32, 2 => 64, 3 => 128, _ => null }; };
        var life = new StackPanel
        {
            Spacing = 8,
            Children =
            {
                RowOf("Hearts", Number(st.Hearts, 1, 20, "3 (the game's)", v => st.Hearts = v)),
                RowOf("Magic", magic),
                RowOf("Rupees", Number(st.Rupees, 0, 999, "0", v => st.Rupees = v)),
                RowOf("Bombs", Number(st.Bombs, 0, 50, "0", v => st.Bombs = v)),
                RowOf("Arrows", Number(st.Arrows, 0, 70, "0", v => st.Arrows = v)),
            },
        };
        var items = new WrapPanel();
        foreach (var (item, name) in kStartItems)
        {
            string key = item.ToString();
            bool on = st.Items?.TryGetValue(key, out int lv) == true && lv > 0;
            var b = new ToggleButton { Content = name, Classes = { "pill" }, IsChecked = on, Background = Ui.Bg, Margin = new Thickness(0, 0, 6, 6) };
            ToolTip.SetTip(b, on ? "Owned at the start: a click takes it away" : "Not owned: a click gives it at the start");
            b.Click += (_, _) =>
            {
                ThingsBefore();
                st.Items ??= new SortedDictionary<string, int>();
                if (b.IsChecked == true) st.Items[key] = 1; else st.Items.Remove(key);
            };
            items.Children.Add(b);
        }
        var leveled = new StackPanel { Spacing = 8 };
        foreach (var (item, name, names) in kStartLevels)
        {
            string key = item.ToString();
            int now = st.Items?.TryGetValue(key, out int lv) == true ? lv : 0;
            // (the mirror's byte: 2 is the mirror)
            int shown = item == ItemId.Mirror ? (now >= 2 ? 1 : 0) : Math.Clamp(now, 0, names.Length - 1);
            var box = new ComboBox { ItemsSource = names, SelectedIndex = shown, HorizontalAlignment = HorizontalAlignment.Stretch };
            box.SelectionChanged += (_, _) =>
            {
                ThingsBefore();
                st.Items ??= new SortedDictionary<string, int>();
                int v = item == ItemId.Mirror && box.SelectedIndex == 1 ? 2 : box.SelectedIndex;
                if (v <= 0) st.Items.Remove(key); else st.Items[key] = v;
            };
            leveled.Children.Add(RowOf(name, box));
        }
        var bottles = new StackPanel { Spacing = 8 };
        for (int i = 0; i < 4; i++)
        {
            int k = i;
            var box = new ComboBox { ItemsSource = kBottleContents, SelectedIndex = Math.Clamp(st.Bottles?.ElementAtOrDefault(k) ?? 0, 0, 8), HorizontalAlignment = HorizontalAlignment.Stretch };
            box.SelectionChanged += (_, _) =>
            {
                ThingsBefore();
                var b = st.Bottles?.ToArray() ?? new int[4];
                b[k] = box.SelectedIndex;
                st.Bottles = b.All(x => x == 0) ? null : b;
            };
            bottles.Children.Add(RowOf($"Bottle {k + 1}", box));
        }
        var step = new ComboBox { ItemsSource = kProgress, SelectedIndex = Math.Clamp(st.Progress ?? 0, 0, 3), HorizontalAlignment = HorizontalAlignment.Stretch };
        step.SelectionChanged += (_, _) => { ThingsBefore(); st.Progress = step.SelectedIndex <= 0 ? null : step.SelectedIndex; };
        var places = Enumerable.Range(0, 7).Select(StartPlaceName).ToList();
        var where = new ComboBox { ItemsSource = places, SelectedIndex = Math.Clamp(st.StartingPoint ?? 0, 0, places.Count - 1), HorizontalAlignment = HorizontalAlignment.Stretch };
        where.SelectionChanged += (_, _) => { ThingsBefore(); st.StartingPoint = where.SelectedIndex <= 0 ? null : where.SelectedIndex; };
        var story = new StackPanel
        {
            Spacing = 8,
            Children =
            {
                RowOf("Story", step),
                RowOf("Starts at", where),
                new TextBlock { Text = "At the story's start, Link's bed and the game's intro (another place: no intro). Past it, the game's marks of that step are made (the uncle gone, Zelda at the sanctuary...); give the items it needs above (the sword, the Master Sword...). The rooms' \"Game start\" events show each place.", Foreground = Ui.Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap },
            },
        };
        var gear = new StackPanel { Spacing = 8 };
        foreach (var (e, name, levels) in kStartGear)
        {
            string key = e.ToString();
            int now = st.Equipment?.TryGetValue(key, out int lv) == true ? lv : e == Equipment.Armor ? 0 : 0;
            var box = new ComboBox { ItemsSource = levels, SelectedIndex = Math.Clamp(now, 0, levels.Length - 1), HorizontalAlignment = HorizontalAlignment.Stretch };
            box.SelectionChanged += (_, _) =>
            {
                ThingsBefore();
                st.Equipment ??= new SortedDictionary<string, int>();
                if (box.SelectedIndex <= 0) st.Equipment.Remove(key); else st.Equipment[key] = box.SelectedIndex;
            };
            gear.Children.Add(RowOf(name, box));
        }
        var back = new Button { Content = "Put the game's back" };
        back.Click += (_, _) => { ThingsBefore(); _sprites.Start = new GameDatabase.StartData(); ShowStart(); };
        var page = new StackPanel
        {
            Spacing = 12, MaxWidth = 900, HorizontalAlignment = HorizontalAlignment.Left,
            Children =
            {
                new TextBlock { Text = "Game start", Classes = { "title" }, FontSize = 24 },
                new TextBlock { Text = "What a new game file begins with (the game's own: three hearts, nothing else). Played with this game data, a file made from the name screen gets it; Test play (F9) too.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap },
                back,
                DetailCard("Life & money", null, life),
                DetailCard("Items owned", "click to give or take", items),
                DetailCard("Items with levels", null, leveled),
                DetailCard("Bottles", "what each holds", bottles),
                DetailCard("Equipment", null, gear),
                DetailCard("Where it starts", "the story's step and the place", story),
            },
        };
        _main.Content = new ScrollViewer { Content = new Border { Padding = new Thickness(18, 14, 18, 18), Child = page } };
    }

    // a starting point's name: its room's (kStartingPoint_rooms)
    private static string StartPlaceName(int i)
    {
        int room = Triforge.ZeldaGame.Assets.GetAssetU16(Triforge.ZeldaGame.Assets.kStartingPoint_rooms_idx, i);
        return i == 0 ? "Link's house (the game's)" : MapCatalog.Title(room);
    }

    // ---- the self test's hands
    internal void TestPackPlace(int pack, int place, int sprite) { ThingsBefore(); _sprites.PrizePacks[pack * 8 + place] = sprite; }
}
