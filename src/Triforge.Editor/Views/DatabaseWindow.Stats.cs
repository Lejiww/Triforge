using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>A place where a sprite appears (the overworld's lists, each moment of the story; the rooms' lists).</summary>
public sealed record SpritePlace(string Map, string World, int Count, string Steps);

/// <summary>
/// A character's numbers in plain words (the Stats, Drops and Where tabs): its life as the hits each sword needs (the
/// game's own damage table), the hearts its touch takes by mail, what each weapon does to it (damage, stun, freeze, a
/// fairy...), what it drops (its prize pack: the eight things the game takes in turn, half the time or each time),
/// where it appears (each area and room, at which moments of the story). Read from the game the editor runs; the
/// prize pack kept in the database file as its health and damage.
/// </summary>
public sealed partial class DatabaseWindow
{
    private readonly Dictionary<int, byte[]> _damageRows = new();   // each sprite type's row of each weapon class (kEnemyDamageData), as the game data was opened
    private MapProperties _props;                                    // the editor's tables: kEnemyDamageData as it is now (Weak to)

    /// <summary>The editor's tables of the game data (the weaknesses changed here are kept there).</summary>
    internal void UseProps(MapProperties props) => _props = props;
    private Func<int, List<SpritePlace>> _where;
    private static readonly (string Name, int Damage)[] kSwords = { ("Fighter", 2), ("Master", 4), ("Tempered", 8), ("Golden", 16) };

    /// <summary>Where each sprite type appears, given by the editor's window (its maps' lists).</summary>
    internal void UseWhere(Func<int, List<SpritePlace>> where) => _where = where;

    // the weapons shown and their damage class (the game's damage_type_determiner)
    private static readonly (string Name, int Class)[] kWeapons =
    {
        ("Sword", 1), ("Arrows", 6), ("Silver arrows", 9), ("Bombs", 8), ("Hookshot", 7), ("Boomerang", 0), ("Fire rod", 11), ("Ice rod", 12),
        ("Hammer", 3), ("Powder", 10), ("Bombos", 13), ("Ether", 14), ("Quake", 15),
    };

    // what a damage value does, in words
    private static string Effect(int dmg) => dmg switch
    {
        0 => "nothing",
        249 => "a fairy",
        250 => "a slime",
        251 or 252 or 255 => "stun",
        253 => "burn",
        254 => "freeze",
        _ => $"×{dmg}",
    };

    private async Task<byte[]> DamageRow(int type)
    {
        if (_damageRows.TryGetValue(type, out var r)) return r;
        // the game data's table (kEnemyDamageData: two classes a byte, as the game unpacks it when a game starts)
        r = await GameEngine.RunFirst(() =>
        {
            int idx = Triforge.ZeldaGame.Assets.kEnemyDamageData_idx;
            byte[] data = Triforge.ZeldaGame.Assets.GetAssetPtr(idx);
            int off = Triforge.ZeldaGame.Assets.GetAssetOffset(idx);
            return Enumerable.Range(0, 16).Select(c => { int i = type * 16 + c; byte t = data[off + i / 2]; return (byte)(i % 2 == 0 ? t >> 4 : t & 0xf); }).ToArray();
        });
        _damageRows[type] = r;
        return r;
    }

    // what a weapon class does to a row now (the game data's damages: Items)
    private int Damage(byte[] row, int cls) => row == null ? 0 : _sprites.WeaponDamages[cls * 8 + (row[cls] & 7)];

    // ---------------------------------------------------------------- Stats

    private Control StatsPage(SpriteEntry s)
    {
        byte[] game = _damageRows.TryGetValue(s.Id, out var have) ? have : null;
        if (game == null) _ = DamageRow(s.Id).ContinueWith(_ => Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (_spr == s && _detailTab == "Stats") BuildDetail(); }));
        // the rows as they are now (the editor's tables), else as the game data was opened
        byte[] row = _props != null ? Enumerable.Range(0, 16).Select(c => (byte)_props.Weakness(s.Id, c)).ToArray() : game;
        var hits = new UniformGrid { Columns = 4 };
        void Hits()
        {
            hits.Children.Clear();
            int c = 0;
            foreach (var (n, d0) in kSwords)
            {
                int dmg = row != null ? Damage(row, ++c) : d0;
                string v = s.Health >= 255 ? "—" : dmg == 0 ? "never" : dmg >= 249 ? Effect(dmg) : Math.Max(1, (s.Health + dmg - 1) / dmg).ToString();
                hits.Children.Add(Tile(v, n));
            }
        }
        Hits();
        var slider = new Slider { Minimum = 0, Maximum = 254, Value = Math.Min(254, s.Health), VerticalAlignment = VerticalAlignment.Center };
        var never = new CheckBox { Content = "nothing can defeat it", IsChecked = s.Health >= 255 };
        bool filling = false;
        Detach(_health);
        _health.Width = 130;
        slider.ValueChanged += (_, _) => { if (filling) return; filling = true; _health.Value = (int)slider.Value; filling = false; Hits(); };
        _health.ValueChanged += (_, _) => { if (filling) return; filling = true; slider.Value = Math.Min(254, (double)(_health.Value ?? 0)); never.IsChecked = _health.Value >= 255; filling = false; Hits(); MarkCards(); };
        never.IsCheckedChanged += (_, _) => { if (filling) return; _health.Value = never.IsChecked == true ? 255 : Math.Max(1, s.OriginalHealth >= 255 ? 4 : s.OriginalHealth); };
        var life = new StackPanel
        {
            Spacing = 10,
            Children =
            {
                RowOf("Hit points", new DockPanel { Children = { Docked(_health, Dock.Right), slider } }),
                new TextBlock { Text = "Hits to defeat it, by sword:", Foreground = Ui.Muted, FontSize = 13 },
                hits,
                RowOf("Never hurt", never),
            },
        };

        // its touch: the hearts it takes by mail
        Detach(_damage);
        _damage.ItemsSource = Enumerable.Range(0, 10).Select(g => $"Strength {g}: {Hearts(Triforge.ZeldaGame.Sprite.GamePlayerDamage(g, 0))} (green mail)").ToList();
        _damage.SelectedIndex = Math.Clamp(s.Damage, 0, 9);
        var mails = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        void Mails()
        {
            mails.Children.Clear();
            int g = Math.Clamp(s.Damage, 0, 9);
            foreach (var (m, name) in new[] { (0, "Green mail"), (1, "Blue mail"), (2, "Red mail") })
                mails.Children.Add(Tile(Hearts(Triforge.ZeldaGame.Sprite.GamePlayerDamage(g, m)), name, 100));
        }
        Mails();
        _damage.SelectionChanged += (_, _) => Avalonia.Threading.Dispatcher.UIThread.Post(Mails);
        var touch = new StackPanel { Spacing = 8, Children = { RowOf("Strength", _damage), mails } };

        // what each weapon does to it
        var weak = new WrapPanel();
        if (row == null) weak.Children.Add(new TextBlock { Text = "Reading the game's table...", Foreground = Ui.Muted });
        else foreach (var (n, c) in kWeapons) weak.Children.Add(_props == null || s.Variant > 0 ? Tile(Effect(Damage(row, c)), n, 82) : WeaknessBox(s, n, c, row, game));
        var page = new StackPanel
        {
            Spacing = 12,
            Children =
            {
                DetailCard("Its name", "in the editor's lists and the mods' (the game shows none)", NameCard(s)),
                DetailCard("Life", null, life),
                DetailCard("Damage when it touches Link", "the hearts Link loses, by mail", touch),
                DetailCard("Weak to", s.Variant > 0 ? "as its type's (changed on its type's card)" : "what hurts it, and how much (× n: hit points a hit) · each weapon chooses among the game's effects for it", weak),
                new TextBlock { Text = "Its hit points, its strength, its speed, its size and what it drops are kept in the game data's database file; what the weapons do in the game data's own table (kEnemyDamageData): played with this game data, the game takes them.", Foreground = Ui.Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap },
            },
        };
        if (s.Kind != Triforge.Api.ActorKind.Pickup && s.Kind != Triforge.Api.ActorKind.Prop)
        {
            page.Children.Insert(2, DetailCard("Size", "how big it is, from its feet up: its picture and its body for touching (it goes through the places the game's goes through)",
                PercentCard("Its size", 400, s.Size, v => s.Size = v)));
            page.Children.Insert(2, DetailCard("Speed", "how fast it moves, all its moves on the ground (not its jumps), as a part of the game's", PercentCard("Its speed", 250, s.Speed, v => s.Speed = v)));
        }
        var family = s.Variant > 0 ? null : kBosses.FirstOrDefault(b => b.Family.Contains(s.Id)).Family;
        if (family is { Length: > 1 })
            page.Children.Insert(2, DetailCard("Its parts", "a boss of several sprites: each part's hit points (the fight goes on to the next when one is defeated)", PartsCard(family)));
        return page;
    }

    // a part of the game's, in percent: from a quarter to the most
    private Control PercentCard(string tip, int most, int now, Action<int> set)
    {
        var slider = new Slider { Minimum = 25, Maximum = most, Value = now, TickFrequency = 5, IsSnapToTickEnabled = true, VerticalAlignment = VerticalAlignment.Center };
        var word = new TextBlock { Width = 160, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
        void Word() => word.Text = now == 100 ? "the game's" : $"{now} % of the game's";
        Word();
        ToolTip.SetTip(slider, tip);
        slider.ValueChanged += (_, _) => { set(now = (int)slider.Value); Word(); SprMark(); MarkCards(); };
        var back = new Button { Content = "The game's", Classes = { "pill" }, FontSize = 12, Margin = new Thickness(8, 0, 0, 0) };
        back.Click += (_, _) => { slider.Value = 100; Checkpoint(); };
        return new DockPanel { Children = { Docked(back, Dock.Right), Docked(word, Dock.Right), slider } };
    }

    // a boss's parts: each sprite type of it, its hit points
    private Control PartsCard(int[] family)
    {
        var list = new StackPanel { Spacing = 6 };
        foreach (int id in family)
        {
            var part = _sprites.All.FirstOrDefault(x => x.Id == id);
            if (part == null) continue;
            var hp = new NumericUpDown { Minimum = 0, Maximum = 255, Value = part.Health, Increment = 1, FormatString = "0", Width = 130 };
            ToolTip.SetTip(hp, "The hit points of " + part.Name);
            hp.ValueChanged += (_, _) => { part.Health = (int)(hp.Value ?? part.Health); MarkCards(); };
            list.Children.Add(new DockPanel
            {
                Children =
                {
                    Docked(hp, Dock.Right),
                    Docked(new TextBlock { Text = part.Health != part.OriginalHealth ? $"the game's: {part.OriginalHealth}" : "", Foreground = Ui.Gold, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) }, Dock.Right),
                    new TextBlock { Text = part.Name, VerticalAlignment = VerticalAlignment.Center },
                },
            });
        }
        return list;
    }

    // a weapon's effect on the sprite, chosen among the eight its damage class has in the game (the swords: their four
    // classes together); the game's own marked when it differs
    private Control WeaknessBox(SpriteEntry s, string name, int cls, byte[] row, byte[] game)
    {
        var options = new List<(int Row, string Text)>();
        for (int r = 0; r < 8; r++)
        {
            string t = Effect(_sprites.WeaponDamages[cls * 8 + r]);
            if (!options.Any(o => o.Text == t)) options.Add((r, t));
        }
        string shown = Effect(Damage(row, cls));
        var box = new ComboBox { ItemsSource = options.Select(o => o.Text).ToList(), SelectedIndex = options.FindIndex(o => o.Text == shown), FontSize = 13, HorizontalAlignment = HorizontalAlignment.Stretch, MaxDropDownHeight = 300 };
        ToolTip.SetTip(box, $"What the {name.ToLowerInvariant()} does to it");
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedIndex < 0 || options[box.SelectedIndex].Text == shown) return;
            int r = options[box.SelectedIndex].Row;
            // (the four swords: one row, as the game's types have it - each sword's class doubles the one before)
            foreach (int c in cls == 1 ? new[] { 1, 2, 3, 4 } : new[] { cls }) _props.SetWeakness(s.Id, c, r);
            Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (_spr == s && _detailTab == "Stats") { BuildDetail(); MarkCards(); } });
        };
        string was = game == null ? shown : Effect(_sprites.OriginalWeaponDamages[cls * 8 + (game[cls] & 7)]);
        bool changed = was != shown;
        var small = new TextBlock { Text = changed ? $"{name} · the game's: {was}" : name, Foreground = changed ? Ui.Gold : Ui.Muted, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center };
        return new Border
        {
            Background = Ui.Bg, CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(8, 6), Width = 118,
            Child = new StackPanel { Spacing = 4, Children = { box, small } },
        };
    }

    private static Control Tile(string big, string small, double width = double.NaN) => new Border
    {
        Background = Ui.Bg, CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(10, 6), Width = width,
        Child = new StackPanel
        {
            Children =
            {
                new TextBlock { Text = big, FontWeight = FontWeight.ExtraBold, FontSize = 15, HorizontalAlignment = HorizontalAlignment.Center },
                new TextBlock { Text = small, Foreground = Ui.Muted, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center },
            },
        },
    };

    // eighths of a heart in words: 8 is "1 ♥", 4 "½ ♥", 2 "¼ ♥"
    private static string Hearts(int eighths)
    {
        if (eighths <= 0) return "none";
        int whole = eighths / 8, rest = eighths % 8;
        string frac = rest switch { 0 => "", 2 => "¼", 4 => "½", 6 => "¾", _ => $"{rest}/8" };
        return (whole > 0 ? whole.ToString() + (frac.Length > 0 ? " " : "") : "") + frac + " ♥";
    }

    // ---------------------------------------------------------------- Drops

    private Control DropsPage(SpriteEntry s)
    {
        var packs = new List<string> { "Nothing" };
        for (int p = 1; p <= 7; p++) packs.Add($"Pack {p}" + (Triforge.ZeldaGame.Sprite.GamePrizeMask(p - 1) == 0 ? " (each time)" : " (half the time)"));
        var box = new ComboBox { ItemsSource = packs, SelectedIndex = Math.Clamp(s.Prize, 0, 7), HorizontalAlignment = HorizontalAlignment.Stretch };
        var items = new WrapPanel();
        void Fill()
        {
            items.Children.Clear();
            int p = Math.Clamp(s.Prize, 0, 7);
            if (p == 0) { items.Children.Add(new TextBlock { Text = "It drops nothing.", Foreground = Ui.Muted }); return; }
            for (int i = 0; i < 8; i++)
            {
                int item = _sprites.PrizePacks[(p - 1) * 8 + i];   // (the packs as this game data has them: Drops)
                var pic = new Panel { Width = 40, Height = 40 };
                SpritePicture(item, pic, 32);
                var name = _sprites.All.FirstOrDefault(x => x.Id == item)?.Name ?? $"0x{item:X2}";
                var t = new Border { Width = 82, Background = Ui.Bg, CornerRadius = new CornerRadius(10), Margin = new Thickness(0, 0, 6, 6), Padding = new Thickness(4, 8),
                    Child = new StackPanel { Spacing = 4, Children = { pic, new TextBlock { Text = name, FontSize = 11.5, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center } } } };
                items.Children.Add(t);
            }
        }
        Fill();
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedIndex < 0 || box.SelectedIndex == s.Prize) return;
            NumbersBefore();
            s.Prize = box.SelectedIndex;
            SprMark();
            MarkCards();
            Fill();
        };
        return new StackPanel
        {
            Spacing = 12,
            Children =
            {
                DetailCard("What it drops", "when it is defeated", new StackPanel
                {
                    Spacing = 10,
                    Children =
                    {
                        RowOf("Prize pack", box),
                        new TextBlock { Text = "The game takes a pack's eight things in turn (each defeated enemy of that pack: the next one), half the time - pack 4 each time. Changing what a pack holds: Things › Drops.", Foreground = Ui.Muted, FontSize = 12.5, TextWrapping = TextWrapping.Wrap },
                        items,
                    },
                }),
            },
        };
    }

    // ---------------------------------------------------------------- Where

    private Control WherePage(SpriteEntry s)
    {
        var places = _where?.Invoke(s.Id) ?? new List<SpritePlace>();
        if (places.Count == 0)
            return DetailCard("Where it appears", null, new TextBlock { Text = "It is in no map's list: the game makes it (another sprite, an event), or never uses it.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap });
        var list = new StackPanel { Spacing = 2 };
        foreach (var g in places.GroupBy(p => p.World))
        {
            list.Children.Add(new TextBlock { Text = g.Key, Foreground = Ui.Gold, FontWeight = FontWeight.Bold, Margin = new Thickness(2, 8, 0, 2) });
            foreach (var p in g)
                list.Children.Add(new Border
                {
                    Background = Ui.Bg, CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 6),
                    Child = new DockPanel
                    {
                        Children =
                        {
                            Docked(new TextBlock { Text = p.Count == 1 ? "1" : $"{p.Count}", Foreground = Ui.Muted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) }, Dock.Right),
                            Docked(new TextBlock { Text = p.Steps, Foreground = Ui.Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) }, Dock.Right),
                            new TextBlock { Text = p.Map, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis },
                        },
                    },
                });
        }
        int total = places.Sum(p => p.Count);
        return DetailCard("Where it appears", $"{total} in {places.Count} map{(places.Count == 1 ? "" : "s")} · to move one: the map, in the editor", list);
    }

    // ---------------------------------------------------------------- a person: what it says, what it gives

    private Control SaysPage(SpriteEntry s)
    {
        var page = new StackPanel { Spacing = 12 };
        if (People.Gives.TryGetValue(s.Id, out var gives))
        {
            var list = new StackPanel { Spacing = 6 };
            var choices = Enumerable.Range(0, 0x4c).Select(People.ItemName).ToList();
            foreach (var (by, item) in gives)
            {
                string key = People.GiftKey(by, item);
                int now = _sprites.More.Gifts.TryGetValue(key, out int g) ? g : item;
                var box = new ComboBox { ItemsSource = choices, SelectedIndex = now, MinWidth = 260, MaxDropDownHeight = 420 };
                ToolTip.SetTip(box, "What it gives instead of " + People.ItemName(item));
                box.SelectionChanged += (_, _) =>
                {
                    if (box.SelectedIndex < 0) return;
                    if (box.SelectedIndex == item) _sprites.More.Gifts.Remove(key); else _sprites.More.Gifts[key] = box.SelectedIndex;
                    MarkCards();
                };
                list.Children.Add(new DockPanel
                {
                    Children =
                    {
                        Docked(box, Dock.Right),
                        new TextBlock { Text = "The game: " + People.ItemName(item), VerticalAlignment = VerticalAlignment.Center },
                    },
                });
            }
            page.Children.Add(DetailCard("What it gives", "the item it hands to Link, everywhere it is (the item's own way: its text, its effect)", list));
        }
        if (People.Says.TryGetValue(s.Id, out var says))
        {
            var list = new StackPanel { Spacing = 4 };
            foreach (int m in says)
            {
                string text = _texts == null ? "" : _texts.Short(m);
                var edit = new Button { Content = "Edit", Classes = { "pill" }, FontSize = 12 };
                ToolTip.SetTip(edit, "This message on the Texts page");
                edit.Click += (_, _) => ShowCategory("Texts", m);
                list.Children.Add(new Border
                {
                    Background = Ui.Bg, CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 6),
                    Child = new DockPanel
                    {
                        Children =
                        {
                            Docked(edit, Dock.Right),
                            Docked(new TextBlock { Text = _advanced ? $"#{m}" : "", Foreground = Ui.Muted, FontSize = 12, Width = _advanced ? 44 : 0, VerticalAlignment = VerticalAlignment.Center }, Dock.Left),
                            new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 8, 0) },
                        },
                    },
                });
            }
            page.Children.Add(DetailCard("What it says", $"{says.Length} message{(says.Length == 1 ? "" : "s")} of the game's, as its story goes · Edit: the message on the Texts page", list));
        }
        return page;
    }

    internal string TestCategory => _cat;
    internal void TestGift(int type, int item, int to) { if (to == item) _sprites.More.Gifts.Remove(People.GiftKey(type, item)); else _sprites.More.Gifts[People.GiftKey(type, item)] = to; }

    // ---------------------------------------------------------------- the cards' filter by world

    private string _worldFilter = "All";

    private bool InWorld(SpriteEntry s, string world)
    {
        if (world == "All" || _where == null) return true;
        var p = _where(s.Id);
        return world == "Rooms" ? p.Any(x => x.World == "Rooms") : p.Any(x => x.World == world);
    }

    private Control WorldFilter(Action changed)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, Margin = new Thickness(2, 0, 0, 10) };
        foreach (var w in new[] { "All", "Light World", "Dark World", "Rooms" })
        {
            var b = new ToggleButton { Content = w, Classes = { "pill" }, IsChecked = w == _worldFilter, Background = Ui.Island };
            ToolTip.SetTip(b, w == "All" ? "Every one" : w == "Rooms" ? "Those that stand in a room" : $"Those that stand on a map of the {w}");
            b.Click += (_, _) => { _worldFilter = w; changed(); };
            row.Children.Add(b);
        }
        return row;
    }

    // ---------------------------------------------------------------- its name, its colours

    // its name: the game's, or the game data's own (the editor's lists, the mods'; the game shows none)
    private Control NameCard(SpriteEntry s)
    {
        var box = new TextBox { Text = s.Name, Width = 260, FontSize = 14, HorizontalAlignment = HorizontalAlignment.Left };
        void Apply()
        {
            string n = string.IsNullOrWhiteSpace(box.Text) ? s.OriginalName : box.Text.Trim();
            if (n == s.Name) return;
            s.Name = n;
            box.Text = n;
            if (s.Variant > 0) People.Names[0x1000 + s.Variant] = n;
            SprMark();
            Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (_spr == s) { BuildDetail(); if (_cardsTitle != null) ShowCategory(_cat); } });
        }
        box.LostFocus += (_, _) => Apply();
        box.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) { Apply(); e.Handled = true; } };
        var row = new StackPanel { Spacing = 6, Children = { box } };
        if (s.Name != s.OriginalName) row.Children.Add(new TextBlock { Text = $"The game's: {s.OriginalName} (empty: back to it)", Foreground = Ui.Muted, FontSize = 12 });
        return row;
    }

    private int _ownColour = 1;

    // colours of its own: its palette's 15, each chosen by a click, changed by its #RRGGBB; a picture of it in them
    private Control OwnColours(SpriteEntry s)
    {
        var f = _frames.FirstOrDefault(x => x.Width > 0);
        if (f == null) return new TextBlock { Text = "The game has no picture of it alone: its colours are those of the sprite that draws it.", Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap };
        int pal = f.MainPalette;
        uint Game(int i) => GameSheets.FromSnes(f.Colours[pal * 16 + i]);
        uint Now(int i) => s.Colors is { } c && c[i - 1] >= 0 ? GameSheets.FromSnes(c[i - 1]) : Game(i);
        var sw = new WrapPanel { MaxWidth = 420, HorizontalAlignment = HorizontalAlignment.Left };
        for (int i = 1; i < 16; i++)
        {
            int k = i;
            bool own = s.Colors is { } c && c[k - 1] >= 0;
            var b = new Border
            {
                Width = 24, Height = 24, Margin = new Thickness(0, 0, 3, 3), CornerRadius = new CornerRadius(4), Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand),
                Background = new SolidColorBrush(ToColor(Now(k))), BorderThickness = new Thickness(k == _ownColour ? 3 : own ? 2 : 1), BorderBrush = k == _ownColour ? Ui.Gold : own ? Ui.Cream : Ui.Line,
            };
            ToolTip.SetTip(b, $"Colour {k}: {Hex(Now(k))}" + (own ? $" (the game's: {Hex(Game(k))})" : ""));
            b.PointerPressed += (_, e) => { e.Handled = true; _ownColour = k; BuildDetail(); };
            sw.Children.Add(b);
        }
        var hex = new TextBox { Text = Hex(Now(_ownColour)), Width = 100, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Left, FontFamily = new FontFamily("Consolas, Menlo, monospace") };
        void Set()
        {
            if (ParseHex(hex.Text) is not uint c) return;
            SetOwnColour(s, pal, f, _ownColour, GameSheets.Snes(c));
        }
        hex.LostFocus += (_, _) => Set();
        hex.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) { Set(); e.Handled = true; } };
        var back = new Button { Content = "The game's colours", IsEnabled = s.Colors != null };
        back.Click += (_, _) => { s.Colors = null; SprMark(); BuildDetail(); };
        var pic = new PixelCanvas { Zoom = Math.Max(1, 96 / Math.Max(f.Width, f.Height)), ShowGrid = false, IsHitTestVisible = false };
        pic.ShowColours(f.WithColours(pal, s.Colors).Draw(SheetNow), f.Width, f.Height);
        var adjust = new Button { Name = "AdjustSpritePalette", Content = "Adjust palette...", Classes = { "gold" }, Margin = new Thickness(0, 0, 8, 0) };
        adjust.Click += async (_, _) => await AdjustSpritePalette(s, f);
        var left = new StackPanel { Spacing = 8, Children = { sw, new WrapPanel { Children = { adjust, back } }, RowOf($"Colour {_ownColour}", hex) } };
        return new DockPanel
        {
            Children =
            {
                Docked(new Border { Background = Ui.MapBack, CornerRadius = new CornerRadius(10), Padding = new Thickness(10), Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Top, Child = pic }, Dock.Right),
                left,
            },
        };
    }

    private void SetOwnColour(SpriteEntry s, int pal, FramePicture f, int k, int snes)
    {
        var c = s.Colors?.ToArray() ?? Enumerable.Repeat(-1, 15).ToArray();
        c[k - 1] = snes == f.Colours[pal * 16 + k] ? -1 : snes;
        s.Colors = c.All(x => x < 0) ? null : c;
        SprMark();
        Avalonia.Threading.Dispatcher.UIThread.Post(() => { if (_spr == s) BuildDetail(); });
    }

    // ---- the self test's hands
    internal void TestName(string n) { _spr.Name = n; SprMark(); }
    internal void TestOwnColour(int k, int snes) { var f = _frames.First(x => x.Width > 0); SetOwnColour(_spr, f.MainPalette, f, k, snes); }
    internal void TestPrize(int p) { NumbersBefore(); _spr.Prize = p; SprMark(); BuildDetail(); }
    internal void TestWorld(string w) { _worldFilter = w; ShowCategory(_cat); }
}
