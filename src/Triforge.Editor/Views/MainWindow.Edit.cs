using Triforge.Api;
using Canvas = Avalonia.Controls.Canvas;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;
using ReceiptId = Triforge.Api.ReceiptId;
using Game = Triforge.Api.Game;

namespace Triforge.Editor.Views;

/// <summary>
/// The Edit tab, changes in place (I Wanna Maker's way, RPG Maker's windows kept for every detail): the thing chosen on
/// the map - its picture, name and place, Delete, its window (a double click on it: the same) -, its usual settings in
/// plain words (where a door leads, a sprite's kind and the moments of the story it is in, what a secret or a chest
/// holds), an event's pages and commands shown and changed right there (a click edits a command, + adds one, x deletes
/// it). On the map: each event an icon of its family (a sprite: its picture), the door chosen joined by a dotted line to
/// a picture of where it leads (a click: go there).
/// </summary>
public sealed partial class MainWindow
{
    private static readonly Dictionary<EventKind, (string Data, bool Stroked)> kEventIcon = new()
    {
        [EventKind.Entrance] = Ui.Door,
        [EventKind.Hole] = Ui.Hole,
        [EventKind.Exit] = Ui.WayOut,
        [EventKind.Door] = Ui.Door,
        [EventKind.Start] = Ui.Star,
        [EventKind.Sprite] = Ui.Talk,
        [EventKind.Chest] = Ui.Chest,
        [EventKind.Secret] = Ui.Secret,
        [EventKind.GameStart] = Ui.Star,
        [EventKind.Script] = Ui.Talk,
        [EventKind.Travel] = Ui.Bird,
        [EventKind.Grave] = Ui.Grave,
        [EventKind.Gate] = Ui.Lock,
    };

    private static string KindName(EventKind k) => k switch
    {
        EventKind.Entrance => "Entrance",
        EventKind.Hole => "Hole",
        EventKind.Exit => "Way out",
        EventKind.Door => "Door",
        EventKind.Start => "Link comes in",
        EventKind.Sprite => "Sprite",
        EventKind.Chest => "Chest",
        EventKind.Secret => "Secret",
        EventKind.GameStart => "Game start",
        EventKind.Travel => "Bird's place",
        EventKind.Grave => "Gravestone",
        EventKind.Gate => "Story gate",
        _ => "Event",
    };

    private int _editPage;   // the page of the event with commands shown in Edit
    private readonly Canvas _overlay = new() { HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top };

    // ---------------------------------------------------------------- the panel

    private void BuildEventPanel()
    {
        BuildEventCards();
        ShowLink();
    }

    private void BuildEventCards()
    {
        _editHost.Children.Clear();
        var here = _evCell is { } c ? _events.Where(e => e.X == c.X && e.Y == c.Y).ToList() : new List<MapEvent>();
        if (_chosenEvent == null || !here.Contains(_chosenEvent)) _chosenEvent = here.FirstOrDefault(e => e.Source != null) ?? here.FirstOrDefault();
        if (_chosenEvent == null)
        {
            if (_tool == PaintTool.Select && CanEditEvents && _openPicture != null)
            {
                _editHost.Children.Add(Head(EventsOn ? "Events" : "Nothing selected"));
                _editHost.Children.Add(Muted(EventsOn
                    ? "Drag a person, an enemy, a chest or a door from the list onto the map. Double-click an event to edit it."
                    : "Click a tile or an object to see what it is. Drag to select an area. Right-click for everything you can do there."));
                if (InRoomObjects)
                {
                    if (TerrainTools)
                        _editHost.Children.Add(ContextAction(Ui.Pencil, "Walls & floors  (T)", "Draw walls, floors, passages, pits and furniture.", () => SwitchWorkspace(1)));
                    _editHost.Children.Add(ContextAction(Ui.Door, "Doors & entrances", "Show the doors and entrances among the tiles.", ShowDoorTools));
                    _editHost.Children.Add(ContextAction(Ui.Block, "Dungeon objects", "Place pots, blocks, torches and traps.", () =>
                    {
                        ShowDoorTools();
                        JumpToRoomSection("DungeonKit");
                    }));
                }
                if (!EventsOn)
                    _editHost.Children.Add(ContextAction(Ui.LayerEvents, "Events  (F7)", "People, enemies, chests, doors and everything that happens.", () => _ = EnterMapEvents()));
                if (!_bookBroken)
                {
                    _editHost.Children.Add(ContextAction(Ui.Warp, "Door to another map", "Click where the door is, then choose where it leads.", BeginTravelPlacement));
                    _editHost.Children.Add(ContextAction(Ui.Chest, "Chest", "Click where it stands, then choose what is inside.", BeginRewardPlacement));
                }
                _editHost.Children.Add(Muted("To try a place at once: right-click it and choose Play from here."));
                return;
            }
            _editHost.Children.Add(Empty(_tool != PaintTool.Select ? "Press S to select things on the map instead of drawing." :
                EventsOn ? "Double-click an event to edit its pages and commands. Use + New event or double-click an empty tile to create one." :
                InRoomObjects ? "Click a room piece to see its settings. People and enemies are in Events (F7)." :
                "Click a tile to see what it is, or drag to select an area. People and doors are in Events (F7)."));
            return;
        }
        var ev = _chosenEvent;
        _editHost.Children.Add(EditHead(ev));
        // several things on this tile: the others, to choose
        if (here.Count > 1)
        {
            var others = new WrapPanel();
            foreach (var o in here)
            {
                var b = new ToggleButton { Content = o.Title, Classes = { "pill" }, IsChecked = o == ev, Margin = new Thickness(0, 0, 4, 4), Background = Ui.Bg };
                b.Click += (_, _) => { ChooseOnly(o); BuildEditPanel(); ShowLink(); };
                others.Children.Add(b);
            }
            _editHost.Children.Add(others);
        }
        bool editable = CanEditEvents && ev.Source != null && ev.Source is not FieldStartRef;
        EventActions(ev);
        if (ev.Source is FieldStartRef)
        {
            _editHost.Children.Add(Wrap("Drag the star to move the start of a new game. To move it to another map, inspect open ground there and choose Set game start here."));
            _editHost.Children.Add(ContextAction(Ui.Play, "Play from start", "Test this project from its current start (F9)", () => _ = TestPlay()));
            return;
        }
        switch (ev.Source)
        {
            case OverworldDoor d when editable: DoorEdit(ev, d); break;
            case OverworldSprite s when editable: SpriteEdit(s); if (s.Type == kWhirlpoolSprite) WhirlpoolSpriteEdit(); break;
            case BirdRef b when editable: BirdEdit(ev, b); break;
            case GraveRef g when editable: GraveEdit(g); break;
            case GateRef g: GateEdit(ev, g); break;
            case OverworldSecret s when editable: SecretEdit(s); break;
            case RmSprite s when editable && !s.IsOverlord: RoomSpriteEdit(s); break;
            case RmChest ch when editable: ChestEdit(ch); break;
            case RmSecret sec when editable: PotEdit(sec); break;
            case ScriptRef r when editable && Script(r.Id) is { } script: ScriptEdit(ev, script); return;
            case StartRef st when editable:
            {
                _editHost.Children.Add(Rows(("What", Wrap(ev.Detail))));
                var move = new Button { Content = "Start in another room…", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
                ToolTip.SetTip(move, "Choose the room, then click where Link is: the view, the floor, the music deduced");
                move.Click += (_, _) => StartGameStart(st.Index);
                _editHost.Children.Add(move);
                break;
            }
            default:
                _editHost.Children.Add(Rows(("What", Wrap(ev.Detail))));
                break;
        }
        if (ev.Leads && Find(Maps, ev.ToKind, ev.To) is { } node)
        {
            var go = new Button { Content = $"Go to {node.Label} →", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
            go.Click += (_, _) => GoToEvent(ev);
            _editHost.Children.Add(go);
        }
        if (editable && HasEventWindow(ev)) _editHost.Children.Add(FullWindowButton(ev));
    }

    private static Control Empty(string text) => new StackPanel
    {
        Margin = new Thickness(12, 40, 12, 0), Spacing = 10,
        Children =
        {
            new Border { Opacity = 0.5, HorizontalAlignment = HorizontalAlignment.Center, Child = Ui.Icon(Ui.Select, 44, Ui.Muted) },
            new TextBlock { Text = text, Foreground = Ui.Muted, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, LineHeight = 21 },
        },
    };

    private static TextBlock Wrap(string text) => new() { Text = text, TextWrapping = TextWrapping.Wrap, FontSize = 13 };

    // the head: its picture (a sprite as the game draws it), its name, what and where it is; its window, Delete
    private bool HasEventWindow(MapEvent ev) => CanEditEvents &&
        ev.Source is OverworldDoor or ExitRef or EntranceRef or StartRef or OverworldSprite or OverworldSecret
            or RmSprite or RmChest or RmSecret or DoorRef or ScriptRef;

    private Control EditHead(MapEvent ev)
    {
        var look = kEventLook[ev.Kind];
        Control picture = Ui.Badge(kEventIcon[ev.Kind], look.Color, 52);
        var (sprite, variant) = EventSprite(ev, CanEditEvents ? _editPage : 0);
        if (sprite >= 0)
        {
            var holder = new Border { Name = "EventInspectorPortrait", Width = 52, Height = 52, CornerRadius = new CornerRadius(12), Background = Ui.Island, Child = SpritePictureControl(sprite, variant) };
            picture = holder;
        }
        var acts = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 4, VerticalAlignment = VerticalAlignment.Top };
        bool editable = CanEditEvents && ev.Source != null && ev.Source is not FieldStartRef;
        if (HasEventWindow(ev))
        {
            var win = new Button { Content = Ui.Icon(Ui.Edit, 15), Padding = new Thickness(7), Classes = { "flat" } };
            ToolTip.SetTip(win, "Every setting, in its window (a double click on it: the same)");
            win.Click += (_, _) => _ = EditEvent(ev);
            acts.Children.Add(win);
        }
        if (editable && ev.Source is OverworldSprite or OverworldSecret or OverworldDoor or RmSprite or ExitRef or GraveRef or ScriptRef)
        {
            var del = new Button { Content = new TextBlock { Text = "Delete", Foreground = Ui.Bad, FontWeight = FontWeight.Bold }, Padding = new Thickness(9, 6), Classes = { "flat" } };
            ToolTip.SetTip(del, "Delete it (Del)");
            del.Click += (_, _) => DeleteChosen();
            acts.Children.Add(del);
        }
        var text = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new TextBlock { Text = ShortTitle(ev), Classes = { "title" }, FontSize = 17, TextWrapping = TextWrapping.Wrap },
                new TextBlock { Text = $"{KindName(ev.Kind)} · x {ev.X}, y {ev.Y}", Foreground = Ui.Muted, FontSize = 12.5 },
            },
        };
        var d = new DockPanel();
        d.Children.Add(Docked(picture, Dock.Left));
        d.Children.Add(Docked(acts, Dock.Right));
        text.Margin = new Thickness(10, 0, 6, 0);
        d.Children.Add(text);
        var card = new Border { Classes = { "card" }, Child = d };
        card.DoubleTapped += (_, _) => { if (HasEventWindow(ev)) _ = EditEvent(ev); };
        return card;
    }

    private static string ShortTitle(MapEvent ev)
    {
        string t = ev.Title;
        int i = t.IndexOf(": ", StringComparison.Ordinal);
        return i > 0 && i < 16 ? t[(i + 2)..] : t;
    }

    // a card of settings: a label at the left, its control at the right, a thin line between rows
    private static Control Rows(params (string Label, Control Value)[] rows)
    {
        var stack = new StackPanel();
        for (int i = 0; i < rows.Length; i++)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("104,*"), ColumnSpacing = 8, Margin = new Thickness(10, 6) };
            g.Children.Add(new TextBlock { Text = rows[i].Label, Foreground = Ui.Muted, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap });
            Grid.SetColumn(rows[i].Value, 1);
            rows[i].Value.VerticalAlignment = VerticalAlignment.Center;
            g.Children.Add(rows[i].Value);
            stack.Children.Add(i == 0 ? g : new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(0, 1, 0, 0), Child = g });
        }
        return new Border { Background = Ui.Bg, CornerRadius = new CornerRadius(12), Child = stack, Margin = new Thickness(0, 2, 0, 0) };
    }

    private Control FullWindowButton(MapEvent ev)
    {
        var b = new Button { Content = "All event settings…", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
        ToolTip.SetTip(b, "Double-click the event on the map for the same settings.");
        b.Click += (_, _) => _ = EditEvent(ev);
        return b;
    }

    // ---- each kind's settings

    private void DoorEdit(MapEvent ev, OverworldDoor d)
    {
        bool hole = ev.Kind == EventKind.Hole;
        var choices = EntranceChoices;
        var box = Combo(choices.Select(x => x.Name), d.Entrance);
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedIndex < 0 || box.SelectedIndex == d.Entrance) return;
            int e = box.SelectedIndex;
            Change(() => SetDoorsOf(hole, l => Replace(l, d, d with { Entrance = e })));
        };
        int others = (hole ? _ow.Holes : _ow.Entrances).Count(x => x.Entrance == d.Entrance) - 1;
        _editHost.Children.Add(Rows(
            ("Leads to", box),
            ("Other doors", Wrap(others <= 0 ? "This one alone takes this entrance" : $"{others} other door(s) take the same entrance"))));
        var lead = new Button { Content = hole ? "Where it leads… (3 clicks)" : "Where it leads, and back… (3 clicks)", HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center, Classes = { "accent" } };
        ToolTip.SetTip(lead, "Choose the room (or a new house), click where Link arrives: the way back is made");
        lead.Click += (_, _) => StartLink(d, hole);
        _editHost.Children.Add(lead);
        _editHost.Children.Add(Muted("Where Link arrives, the music, the dungeon: in its window (Link comes in, in the room)."));
        if (!hole && _open?.Kind == MapKind.Area) WayInRows(d);
    }

    private void SpriteEdit(OverworldSprite s)
    {
        int area = _open.Id;
        var box = Combo(SpriteChoices.Select(x => x.Name), SpriteChoices.FindIndex(x => x.Type == s.Type));
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedIndex < 0 || SpriteChoices[box.SelectedIndex].Type == s.Type) return;
            int t = SpriteChoices[box.SelectedIndex].Type;
            _lastSpriteType = t;
            // the same sprite changed in every moment of the story it is in
            Change(() =>
            {
                var now = s with { Type = t };
                for (int st = 0; st < 3; st++)
                {
                    var l = _ow.Sprites(area, st).ToList();
                    int i = l.IndexOf(s);
                    if (i >= 0) { l[i] = now; _ow.SetSprites(area, st, l); }
                }
            });
        };
        // the moments of the story it is in (the game keeps an area's sprites three times)
        var steps = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
        for (int st = 0; st < 3; st++)
        {
            int k = st;
            bool on = _ow.Sprites(area, st).Contains(s);
            var b = new ToggleButton { Content = kSteps[st], Classes = { "pill" }, IsChecked = on, Background = Ui.Island, Padding = new Thickness(9, 4) };
            ToolTip.SetTip(b, on ? $"In the story's {kSteps[st].ToLowerInvariant()}: a click takes it away from it" : $"Not in the story's {kSteps[st].ToLowerInvariant()}: a click puts it there too");
            b.Click += (_, _) =>
            {
                bool want = b.IsChecked == true;
                int count = Enumerable.Range(0, 3).Count(x => _ow.Sprites(area, x).Contains(s));
                if (!want && count <= 1) { b.IsChecked = true; _state.Text = "A sprite is in one moment of the story at least (or delete it)."; return; }
                Change(() =>
                {
                    var l = _ow.Sprites(area, k).ToList();
                    if (want && !l.Contains(s)) l.Add(s);
                    if (!want) l.Remove(s);
                    _ow.SetSprites(area, k, l);
                });
            };
            steps.Children.Add(b);
        }
        var behavior = BehaviorRow(s.Type, s.X, s.Y, () =>
        {
            for (int st = 0; st < 3; st++) { var l = _ow.Sprites(area, st).ToList(); if (l.Remove(s)) _ow.SetSprites(area, st, l); }
        });
        _editHost.Children.Add(MaterialQuickAction("Edit this placed sprite's opacity, colors and shader",()=>CampaignAction=EditNativeMaterial(s)));
        _editHost.Children.Add(Rows(("What", box), ("In the story", steps), ("Behaviour", behavior)));
        if (BossAway(s.Type) is { } away) _editHost.Children.Add(Muted(away));
        _editHost.Children.Add(Muted("Its life, its damage, its look: the Database (F8), Characters."));
    }

    private void SecretEdit(OverworldSecret s)
    {
        var codes = Once(SecretCodesHere, Events.SecretName, (int)s.What);
        var pics = PictureChoice(codes.Select(c => ((Func<Control>)(() => SecretPicture(c)), Events.SecretName(c), c == (int)s.What)).ToArray(),
            k => { int w = codes[k]; Change(() => SetSecretsOf(l => Replace(l, s, s with { What = (SecretKind)w }))); });
        _editHost.Children.Add(Rows(("What it hides", pics), ("Now", Wrap(Events.SecretName((int)s.What))), ("Hidden under", Wrap("What is on this tile: a bush, a rock, a mound to dig (Link lifts, cuts or bombs it)"))));
    }

    private void RoomSpriteEdit(RmSprite s)
    {
        var box = Combo(SpriteChoices.Select(x => x.Name), SpriteChoices.FindIndex(x => x.Type == s.Type));
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedIndex < 0 || SpriteChoices[box.SelectedIndex].Type == s.Type) return;
            int t = SpriteChoices[box.SelectedIndex].Type;
            _lastSpriteType = t;
            Change(() => SetRoomSpritesOf(l => Replace(l, s, s with { Type = (byte)t })));
        };
        // its floor (a room with two: the bridges), the key it drops, its own setting
        bool upper = (s.B0 & 0x80) != 0;
        var floor = Pills(new[] { ("▼ Lower", !upper), ("▲ Upper", upper) }, k =>
        {
            if (k == 1 == upper) return;
            Change(() => SetRoomSpritesOf(l => Replace(l, s, s with { B0 = (byte)(s.B0 & 0x7f | (k == 1 ? 0x80 : 0)) })));
        });
        ToolTip.SetTip(floor, "The floor it is on (a room with two floors: Upper / lower over the map shows them)");
        var list = _rm.Sprites(_open.Id).ToList();
        int i = list.FindIndex(x => ReferenceEquals(x, s));
        int drop = i >= 0 && i + 1 < list.Count && list[i + 1].IsKeyDrop ? (list[i + 1].B0 == 0xfd ? 2 : 1) : 0;
        var drops = PictureChoice(new (Func<Control>, string, bool)[]
        {
            (() => Ui.Badge(Ui.Secret, Ui.KindThing, 30), "Nothing", drop == 0),
            (() => ItemPictureControl((int)ReceiptId.SmallKey), "The room's small key", drop == 1),
            (() => ItemPictureControl((int)ReceiptId.BigKey), "The dungeon's big key", drop == 2),
        }, v => Change(() => SetRoomSpritesOf(l =>
        {
            int k = l.FindIndex(x => ReferenceEquals(x, s));
            if (k < 0) return;
            if (k + 1 < l.Count && l[k + 1].IsKeyDrop) l.RemoveAt(k + 1);
            if (v > 0) l.Insert(k + 1, new RmSprite(v == 2 ? (byte)0xfd : (byte)0xfe, 0, 0xe4));
        })));
        int sub = (s.B0 >> 5 & 3) << 3 | s.B1 >> 5;
        var subtype = new NumericUpDown { Minimum = 0, Maximum = 30, Value = sub, Increment = 1, FormatString = "0", Width = 110, HorizontalAlignment = HorizontalAlignment.Left };
        subtype.ValueChanged += (_, e) =>
        {
            int v = (int)(e.NewValue ?? 0);
            if (v == sub) return;
            Change(() => SetRoomSpritesOf(l => Replace(l, s, s with { B0 = (byte)(s.B0 & 0x9f | (v >> 3 & 3) << 5), B1 = (byte)(s.B1 & 0x1f | (v & 7) << 5) })));
        };
        ToolTip.SetTip(subtype, "The sprite's own setting (a soldier's walk, a switch's kind...): what it means is the sprite's");
        var behavior = BehaviorRow(s.Type, s.X, s.Y, () => SetRoomSpritesOf(l =>
        {
            int k = l.FindIndex(x => ReferenceEquals(x, s));
            if (k < 0) return;
            if (k + 1 < l.Count && l[k + 1].IsKeyDrop) l.RemoveAt(k + 1);   // (its key with it)
            l.RemoveAt(k);
        }));
        if(!s.IsOverlord&&!s.IsKeyDrop)_editHost.Children.Add(MaterialQuickAction("Edit this placed sprite's opacity, colors and shader",()=>CampaignAction=EditNativeMaterial(s)));
        _editHost.Children.Add(Rows(("What", box), ("Floor", floor), ("Drops when beaten", drops), ("Its setting", subtype), ("Behaviour", behavior)));
        if (BossAway(s.Type) is { } away) _editHost.Children.Add(Muted(away));
        _editHost.Children.Add(Muted("Its life, its damage, its look: the Database (F8), Characters."));
    }

    // pills, one on (a click on another calls back with its index)
    private static Control Pills((string Text, bool On)[] pills, Action<int> pick)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
        for (int k = 0; k < pills.Length; k++)
        {
            int n = k;
            var b = new ToggleButton { Content = pills[k].Text, Classes = { "pill" }, IsChecked = pills[k].On, Background = Ui.Island, Padding = new Thickness(9, 4) };
            b.Click += (_, _) => { b.IsChecked = pills[n].On; pick(n); };
            row.Children.Add(b);
        }
        return row;
    }

    // a choice in pictures: square buttons, the one chosen framed in honey, each named under the mouse
    private static Control PictureChoice((Func<Control> Picture, string Name, bool On)[] choices, Action<int> pick)
    {
        var wrap = new WrapPanel();
        for (int k = 0; k < choices.Length; k++)
        {
            int n = k;
            var b = new Button
            {
                Width = 44, Height = 44, Padding = new Thickness(2), Margin = new Thickness(0, 0, 4, 4), Content = choices[k].Picture(),
                Background = new SolidColorBrush(Color.Parse(choices[k].On ? "#4a3340" : "#2a1d25")),
                BorderBrush = new SolidColorBrush(choices[k].On ? Color.Parse("#f2c17d") : Color.Parse("#00000000")), BorderThickness = new Thickness(2),
            };
            ToolTip.SetTip(b, choices[k].Name);
            b.Click += (_, _) => { if (!choices[n].On) pick(n); };
            wrap.Children.Add(b);
        }
        return wrap;
    }

    // the items a chest most often holds, first in its pictures
    private static readonly ReceiptId[] kChestFirst =
    {
        ReceiptId.SmallKey, ReceiptId.BigKey, ReceiptId.Map, ReceiptId.Compass, ReceiptId.TwentyRupees, ReceiptId.FiftyRupees,
        ReceiptId.OneHundredRupees, ReceiptId.ThreeHundredRupees, ReceiptId.FiveRupees, ReceiptId.ThreeBombs, ReceiptId.TenBombs, ReceiptId.TenArrows,
        ReceiptId.PieceOfHeart, ReceiptId.HeartContainer, ReceiptId.Bottle,
    };

    private readonly Dictionary<int, Picture> _itemPics = new();

    /// <summary>An item as Link holds it up (the game's own picture), drawn when known.</summary>
    private Control ItemPictureControl(int item)
    {
        var holder = new Panel { Width = 34, Height = 34 };
        if (_itemPics.TryGetValue(item, out var known))
        {
            if (known != null) holder.Children.Add(new Image { Source = Bitmaps.From(known), Stretch = Stretch.Uniform, Width = 32, Height = 32 });
            else holder.Children.Add(new TextBlock { Text = "?", Foreground = Ui.Muted, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
            return holder;
        }
        _ = FillItemPicture(item, holder);
        return holder;
    }

    private async Task FillItemPicture(int item, Panel holder)
    {
        var pic = await GameEngine.Run(() =>
        {
            var img = Game.Items.ReceiptIcon((ReceiptId)item);
            if (img == null) return null;
            var px = img.GetPixels();
            var p = new Picture(img.Width, img.Height);
            for (int i = 0; i < px.Length; i++) { uint c = px[i]; p.Bgra[i * 4] = (byte)(c >> 16); p.Bgra[i * 4 + 1] = (byte)(c >> 8); p.Bgra[i * 4 + 2] = (byte)c; p.Bgra[i * 4 + 3] = (byte)(c >> 24); }
            return p;
        });
        _itemPics[item] = pic;
        holder.Children.Clear();
        if (pic != null) holder.Children.Add(new Image { Source = Bitmaps.From(pic), Stretch = Stretch.Uniform, Width = 32, Height = 32 });
        else holder.Children.Add(new TextBlock { Text = "?", Foreground = Ui.Muted, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
    }

    private void ChestEdit(RmChest ch)
    {
        var box = Combo(ItemChoices.Select(x => x.Name), ItemChoices.FindIndex(x => x.Item == ch.Item));
        box.SelectionChanged += (_, _) =>
        {
            if (box.SelectedIndex < 0 || ItemChoices[box.SelectedIndex].Item == ch.Item) return;
            int it = ItemChoices[box.SelectedIndex].Item;
            Change(() => SetRoomChestsOf(l => Replace(l, ch, ch with { Item = it })));
        };
        var first = kChestFirst.Select(r => (int)r).ToList();
        if (!first.Contains(ch.Item)) first.Insert(0, ch.Item);
        var pics = PictureChoice(first.Select(it => ((Func<Control>)(() => ItemPictureControl(it)), Events.ItemName((ReceiptId)it), it == ch.Item)).ToArray(),
            k => { int it = first[k]; Change(() => SetRoomChestsOf(l => Replace(l, ch, ch with { Item = it }))); });
        _editHost.Children.Add(Rows(("Holds", pics), ("Now", Wrap(Events.ItemName((ReceiptId)ch.Item))), ("Or any item", box)));
        _editHost.Children.Add(Muted(ch.Big ? "A big chest: the dungeon's big key opens it." : "A small chest: Link opens it from below."));
    }

    // (a pot that hides nothing is not in the room's list yet)
    private void PotEdit(RmSecret sec)
    {
        var codes = Once(RoomEvents.PotCodes, RoomEvents.PotName, sec.Data);
        var pics = PictureChoice(codes.Select(c => ((Func<Control>)(() => SecretPicture(c)), RoomEvents.PotName(c), c == sec.Data)).ToArray(),
            k => { int v = codes[k]; Change(() => HideInPot(sec.Position, v)); });
        _editHost.Children.Add(Rows(("Hides", pics), ("Now", Wrap(RoomEvents.PotName(sec.Data)))));
    }

    // ---- an event with commands: its pages and commands, right here

    private void ScriptEdit(MapEvent ev, ScriptEvent e)
    {
        if (e.Pages.Count == 0) e.Pages.Add(new EventPage());   // (an event always has a page)
        var quick = ContextAction(Ui.Edit, "Edit event…", "Edit this event's pages, conditions and commands", () => CampaignAction = EditEvent(ev));
        quick.Name = "MapEventCommands";
        _editHost.Children.Add(quick);
        if (LegacyStoryEnabled)
        {
            var story = ContextAction(Ui.Map, "Story Overview (deferred)", "Open the preserved Story experiment", () => { OpenStoryEvent(e.Id); StoryForm(e); });
            _editHost.Children.Add(story);
        }
        _editPage = Math.Clamp(_editPage, 0, e.Pages.Count - 1);
        _editHost.Children.Add(new StackPanel
        {
            Spacing = 3, Margin = new Thickness(2, 8, 0, 0),
            Children =
            {
                new TextBlock { Text = "What happens", Classes = { "title" }, FontSize = 14 },
                new TextBlock { Text = "The last matching state page runs in game.", Foreground = Ui.Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap },
            },
        });
        var pages = new WrapPanel();
        for (int i = 0; i < e.Pages.Count; i++)
        {
            int k = i;
            var p = e.Pages[i];
            string cond = p.SelfSwitch is { Length: > 0 } ss ? $" · self switch {ss}" : p.Switch1 > 0 ? $" · switch {p.Switch1}" : p.Item >= 0 ? " · an item" : p.Variable > 0 ? $" · variable {p.Variable}" : "";
            var b = new ToggleButton { Content = EventPageCaption(p, i), Classes = { "pill" }, IsChecked = i == _editPage, Background = Ui.Bg, Margin = new Thickness(0, 0, 4, 4) };
            ToolTip.SetTip(b, CampaignConditions(p));
            b.Click += (_, _) => { _editPage = k; BuildEditPanel(); };
            pages.Children.Add(b);
        }
        var add = new Button { Content = "+", Padding = new Thickness(11, 4), CornerRadius = new CornerRadius(999), Background = Ui.Bg, Margin = new Thickness(0, 0, 4, 4) };
        ToolTip.SetTip(add, "A new page (its conditions in the full window)");
        add.Click += (_, _) => { _editPage = e.Pages.Count; Change(() => Script(e.Id)?.Pages.Add(new EventPage())); };
        pages.Children.Add(add);
        _editHost.Children.Add(pages);

        var page = e.Pages[_editPage];
        int materialPage=_editPage;
        _editHost.Children.Add(MaterialQuickAction("Material and shader for this state page only",()=>CampaignAction=EditScriptMaterial(e.Id,materialPage)));
        string starts = kTriggers.FirstOrDefault(t => t.Item1 == (int)page.Trigger).Item2 ?? page.Trigger.ToString();
        var summary = new TextBlock { Name = "EventInspectorAppearance", TextWrapping = TextWrapping.Wrap, FontSize = 12.5, Foreground = Ui.Muted };
        var appearance = new Avalonia.Controls.Documents.Run(page.Sprite >= 0 ? SpritePreviewCaption(page) : "nothing") { Foreground = Ui.Cream, FontWeight = FontWeight.Bold };
        if (page.Sprite >= 0 && _sprites == null) _ = LoadAppearance();
        async Task LoadAppearance()
        {
            await SpritePreview(page.Sprite, page.EnemyVariant);
            appearance.Text = SpritePreviewCaption(page);
        }
        summary.Inlines!.Add(new Avalonia.Controls.Documents.Run("Looks like "));
        summary.Inlines.Add(appearance);
        summary.Inlines.Add(new Avalonia.Controls.Documents.Run(" · Starts: "));
        summary.Inlines.Add(new Avalonia.Controls.Documents.Run(starts) { Foreground = Ui.Cream, FontWeight = FontWeight.Bold });
        _editHost.Children.Add(new Border { Background = Ui.Bg, CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 7), Child = summary });
        _editHost.Children.Add(Wrap("Only if: " + CampaignConditions(page)));
        if (page.Commands.Any(c => c.Op == "text")) _editHost.Children.Add(EventWindow.Note("Edit dialogue below. Changes stay in the event; Save keeps the project on disk."));

        // the commands: a card each, blocks indented, their parts (an answer, Else) as headings
        var cmds = new StackPanel { Spacing = 0 };
        var stack = new Stack<StackPanel>();
        StackPanel into = cmds;
        int pageIndex = _editPage;
        for (int i = 0; i < page.Commands.Count; i++)
        {
            var c = page.Commands[i];
            int at = i;
            if (c.Op is "when" or "else")
            {
                if (into != (stack.Count > 0 ? stack.Peek() : cmds)) into.Children.Add(AddCommandLine(e.Id, pageIndex, at));   // (the end of the part before)
                string label = c.Op == "else" ? "Else" : AnswerOf(page.Commands, i);
                var head = new TextBlock { Text = "◆ " + label, Foreground = Ui.Gold, FontWeight = FontWeight.ExtraBold, FontSize = 13, Margin = new Thickness(4, 6, 0, 2) };
                var parent = stack.Count > 0 ? stack.Peek() : cmds;
                parent.Children.Add(head);
                var inner = new StackPanel { Margin = new Thickness(22, 0, 0, 0) };
                parent.Children.Add(new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(2, 0, 0, 0), Padding = new Thickness(8, 0, 0, 0), Margin = new Thickness(8, 0, 0, 0), Child = inner });
                into = inner;
                continue;
            }
            if (c.Op == "end")
            {
                if (into != (stack.Count > 0 ? stack.Peek() : cmds)) into.Children.Add(AddCommandLine(e.Id, pageIndex, at));
                into = stack.Count > 0 ? stack.Pop() : cmds;
                continue;
            }
            into.Children.Add(CommandCard(e.Id, pageIndex, at, c, page.Commands));
            if (EventCommands.Kind(c.Op)?.OpensBlock == true)
            {
                stack.Push(into);
                if (c.Op is "if" or "loop")
                {
                    var inner = new StackPanel();
                    into.Children.Add(new Border { BorderBrush = Ui.Line, BorderThickness = new Thickness(2, 0, 0, 0), Padding = new Thickness(8, 0, 0, 0), Margin = new Thickness(12, 0, 0, 0), Child = inner });
                    into = inner;
                }
            }
        }
        cmds.Children.Add(AddCommandLine(e.Id, pageIndex, page.Commands.Count));
        _editHost.Children.Add(new Border { Background = Ui.Bg, CornerRadius = new CornerRadius(12), Padding = new Thickness(6), Child = cmds });
    }

    // a choices block's answer for a "when" part
    private static string AnswerOf(List<EventCommand> cmds, int when)
    {
        int depth = 0;
        for (int j = when - 1; j >= 0; j--)
        {
            if (cmds[j].Op == "end") depth++;
            else if (EventCommands.Kind(cmds[j].Op)?.OpensBlock == true)
            {
                if (depth == 0)
                {
                    var ans = (cmds[j].T ?? "").Replace("\r", "").Split('\n').Skip(1).ToList();
                    int a = cmds[when].Arg(0);
                    return a < ans.Count ? ans[a] : $"Answer {a + 1}";
                }
                depth--;
            }
        }
        return "When";
    }

    private static ((string, bool) Icon, Color Color) CommandLook(string op) => op switch
    {
        "text" or "message" or "gamewords" => (Ui.Talk, Color.Parse("#4fa3a0")),
        "choices" => (Ui.Switch, Color.Parse("#5a7fd0")),
        "if" or "loop" or "break" or "label" or "jump" or "exit" or "common" or "wait" => (Ui.Stairs, Color.Parse("#5a7fd0")),
        "item" or "gamegift" or "rupees" or "hearts" or "fullheal" or "maxhearts" or "magic" or "bombs" or "arrows" or "keys" => (Ui.Star, Color.Parse("#d0a03a")),
        "switch" or "variable" or "selfswitch" => (Ui.Switch, Color.Parse("#a46ad0")),
        "transfer" or "sprite" or "erase" => (Ui.Door, Color.Parse("#e8786a")),
        "comment" => (Ui.Secret, Color.Parse("#7fd18b")),
        _ => (Ui.WayOut, Color.Parse("#b9a7b0")),
    };

    private Control CommandCard(int id, int pageIndex, int at, EventCommand c, List<EventCommand> cmds)
    {
        string all = EventCommands.Describe(c, _book, Word);
        int colon = all.IndexOf(": ", StringComparison.Ordinal);
        string name = EventCommands.Kind(c.Op)?.Name ?? c.Op, detail = colon > 0 ? all[(colon + 2)..] : all == name ? "" : all;
        if (c.Op is "text" or "choices") detail = "“" + detail.Replace(" ...", "...") + "”";
        var (icon, color) = CommandLook(c.Op);
        var del = new Button { Content = new TextBlock { Text = "✕", Foreground = Ui.Muted, FontSize = 12 }, Padding = new Thickness(6, 2), Background = Brushes.Transparent, Opacity = 0 };
        ToolTip.SetTip(del, "Delete this command" + (EventCommands.Kind(c.Op)?.OpensBlock == true ? " (with everything in it)" : ""));
        del.Click += (_, _) => Change(() =>
        {
            var list = Script(id)?.Pages[pageIndex].Commands;
            if (list == null || at >= list.Count) return;
            list.RemoveRange(at, EventCommands.BlockLength(list, at));
        });
        var text = new StackPanel { Children = { new TextBlock { Text = name, FontSize = 13 } } };
        if (c.Op == "text") text.Children.Add(InlineDialogue(id, pageIndex, c));
        else if (detail.Length > 0) text.Children.Add(new TextBlock { Text = detail, Foreground = Ui.Muted, FontSize = 11.5, TextWrapping = TextWrapping.Wrap });
        var d = new DockPanel { LastChildFill = true };
        d.Children.Add(Docked(Ui.Badge(icon, color, 24), Dock.Left));
        d.Children.Add(Docked(del, Dock.Right));
        text.Margin = new Thickness(8, 0, 4, 0);
        d.Children.Add(text);
        var card = new Border { Background = Ui.Island, CornerRadius = new CornerRadius(9), Padding = new Thickness(7, 6), Margin = new Thickness(0, 3), Child = d, Cursor = new Cursor(StandardCursorType.Hand) };
        ToolTip.SetTip(card, "A click: change it");
        card.PointerEntered += (_, _) => del.Opacity = 1;
        card.PointerExited += (_, _) => del.Opacity = 0;
        card.PointerReleased += async (_, ev) =>
        {
            if (ev.Source is Visual v && (v is TextBox || v.FindAncestorOfType<TextBox>() != null || v.FindAncestorOfType<Button>() != null)) return;
            if (c.Op == "text") return;
            if (EventCommands.Kind(c.Op) is { } k && k.Params.Length == 0 && k.TextLabel == null) return;   // (nothing to set)
            var copy = c.Copy();
            var before = Snapshot(_open.Id, "Change a command");
            var actorEvent = Script(id);
            if (!await EditCommand(this, copy, actorEvent, activePage: actorEvent?.Pages.ElementAtOrDefault(pageIndex))) { await Revert(before); return; }
            var list = Script(id)?.Pages[pageIndex].Commands;
            if (list == null || at >= list.Count) { await Revert(before); return; }
            if (copy.Op == "choices") FitAnswers(list, at, copy);
            list[at] = copy;
            PushEventStep(before);
            await RefreshEvents(true);
        };
        return card;
    }

    // "+ Add a command" at a place of a page's commands (RPG Maker's command list, then its window)
    private Control AddCommandLine(int id, int pageIndex, int at)
    {
        var line = new Border
        {
            CornerRadius = new CornerRadius(8), Padding = new Thickness(8, 5), Background = Brushes.Transparent, Cursor = new Cursor(StandardCursorType.Hand),
            Child = new TextBlock { Text = "＋ Add a command", Foreground = Ui.Ok, FontSize = 13 },
        };
        line.PointerEntered += (_, _) => line.Background = Ui.Island;
        line.PointerExited += (_, _) => line.Background = Brushes.Transparent;
        line.PointerReleased += async (_, _) =>
        {
            var before = Snapshot(_open.Id, "Add a command");
            var actorEvent = Script(id);
            var made = await PickCommand(this, actorEvent, actorEvent?.Pages.ElementAtOrDefault(pageIndex));
            if (made == null) { await Revert(before); return; }
            var list = Script(id)?.Pages[pageIndex].Commands;
            if (list == null) { await Revert(before); return; }
            list.InsertRange(Math.Min(at, list.Count), made);
            PushEventStep(before);
            await RefreshEvents(true);
        };
        return line;
    }

    // ---------------------------------------------------------------- on the map: the line to where a door leads

    /// <summary>The thing chosen, when it leads somewhere: a dotted line from it to a picture of where (a click: go there).</summary>
    private void ShowLink()
    {
        _overlay.Children.Clear();
        if (_chosenEvent is not { Leads: true } ev || _open == null || Find(Maps, ev.ToKind, ev.To) is not { } node || _map.Bitmap == null) return;
        double z = _map.Scale;
        double x = (ev.Px >= 0 ? ev.Px : ev.X * 16 + 8) * z, y = (ev.Py >= 0 ? ev.Py : ev.Y * 16 + 8) * z;
        double w = _map.Bitmap.PixelSize.Width * z;
        double cardW = 150, dx = x + 150 + cardW > w ? x - 150 - cardW : x + 150, dy = Math.Max(10, y - 230);
        double ex = dx > x ? dx : dx + cardW, ey = dy + 60;
        var path = new Avalonia.Controls.Shapes.Path
        {
            Data = Geometry.Parse(FormattableString.Invariant($"M{x},{y - 16} C{x},{ey} {(ex + x) / 2},{ey} {ex},{ey}")),
            Stroke = Brushes.White, StrokeThickness = 2.5, StrokeDashArray = new Avalonia.Collections.AvaloniaList<double> { 3, 2 }, IsHitTestVisible = false,
        };
        _overlay.Children.Add(path);
        var dot = new Ellipse { Width = 10, Height = 10, Fill = Brushes.White, IsHitTestVisible = false };
        Canvas.SetLeft(dot, ex - 5); Canvas.SetTop(dot, ey - 5);
        _overlay.Children.Add(dot);
        var img = new Image { Width = cardW - 12, Stretch = Stretch.Uniform };
        RenderOptions.SetBitmapInterpolationMode(img, BitmapInterpolationMode.None);
        var card = new Border
        {
            Width = cardW, Background = Ui.Island, CornerRadius = new CornerRadius(12), Padding = new Thickness(6), Cursor = new Cursor(StandardCursorType.Hand),
            BoxShadow = BoxShadows.Parse("0 8 24 0 #aa000000"),
            Child = new StackPanel
            {
                Children =
                {
                    new Border { CornerRadius = new CornerRadius(8), ClipToBounds = true, Child = img, MinHeight = 60, Background = Ui.MapBack },
                    new TextBlock { Text = "→ " + node.Label, FontWeight = FontWeight.Bold, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(2, 4, 2, 0) },
                    new TextBlock { Text = "click: go there", Foreground = Ui.Muted, FontSize = 11.5, Margin = new Thickness(2, 0) },
                },
            },
        };
        ToolTip.SetTip(card, "Go there");
        card.PointerPressed += (_, e) => { e.Handled = true; GoToEvent(ev); };
        Canvas.SetLeft(card, dx); Canvas.SetTop(card, dy);
        _overlay.Children.Add(card);
        _ = ShowDestination(img, node);
    }

    // a picture of a map (drawn by the game once, kept)
    private async Task ShowDestination(Image img, MapNode n)
    {
        if (!_drawn.TryGetValue((n.Kind, n.Id), out var mp))
        {
            try
            {
                mp = n.Kind == MapKind.Field
                    ? await GameEngine.Area(_project.Map(n.Id)?.Look ?? 0x2c, (int[,])FieldTilesNow(n.Id).Clone(), OwnOf(n.Id))
                    : n.Kind == MapKind.Area
                    ? await GameEngine.Area(n.Id, _work.TryGetValue(n.Id, out var t) ? (int[,])t.Clone() : LoadTiles(n.Id))
                    : await GameEngine.Room(n.Id, _props.Header(n.Id), _ro.Has(n.Id) ? _ro.Get(n.Id) : null);
            }
            catch { return; }
            _drawn[(n.Kind, n.Id)] = mp;
        }
        img.Source = Bitmaps.From(mp.Picture);
    }

    // ---- the self test's hands
    internal int EditCards => _editHost.Children.Count;
    internal bool LinkShown => _overlay.Children.Count > 0;
}
