using Triforge.Api;
using Canvas = Avalonia.Controls.Canvas;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using EntranceId = Triforge.Api.EntranceId;
using RoomDoorType = Triforge.Api.RoomDoorType;
using RoomDoor = Triforge.Api.RoomDoor;
using Avalonia.Controls.Primitives;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using BookKind = Triforge.Modding.PlaceKind;

namespace Triforge.Editor.Views;

/// <summary>
/// "Where does it lead?" in three clicks (the plan's phase 5): a door, a hole or a game start given a place with an
/// assistant over the map - ① where to (the rooms as Go to a map shows them, or a new house or cave), ② a click where
/// Link arrives in the room drawn by the game (snapped in front of a door out), ③ the way back, made by itself (a house's
/// or a made room's: the game puts Link back at the door he came in by, the room given a door out if it has none; a
/// dungeon's room: its way out moved in front of this door if asked). The entrance, its view, music, dungeon and floor:
/// deduced (copied from an entrance like it). One step to undo. The links view (K) shows every way of a map and where it
/// leads, a broken one in red.
/// </summary>
public sealed partial class MainWindow
{
    private sealed class LinkJob
    {
        public int Area;
        public OverworldDoor Door;         // a door or a hole of the area (null: a game start)
        public bool Hole;
        public int StartRow = -1;   // a game start (kStartingPoint's row)
        public int Room = -1;
        public int Ax = -1, Ay = -1;       // where Link arrives: his middle, room pixels (as the editor marks it)
        public bool AtDoor, NewDoor;       // in front of a door out; that door to be made (the room has none)
        public bool ExitHere = true;       // a dungeon's room: its way out moved in front of this door
        public string Search = "";
        public string Tab = "Houses & Caves";
        public Step Step;
        public int WayFrom = -1, WaySlot, WayX = -1, WayY = -1;   // a room's stairs or holes (its way: 0 holes, 1-4 stairs; their place, 8-pixel cells)           // one step to undo: the house made, the entrance, the way back
    }

    private LinkJob _linkJob;
    private readonly Border _linkPanel = new()
    {
        IsVisible = false, Background = Ui.Bg, BorderBrush = Ui.Gold, BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(14),
        Padding = new Thickness(18, 14), MaxWidth = 920, Margin = new Thickness(24), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        BoxShadow = BoxShadows.Parse("0 10 40 0 #cc000000"),
    };
    private Panel _linkLayer;

    private void AddLinkLayer(Panel mapArea)
    {
        _linkLayer = new Panel { IsVisible = false, Background = new SolidColorBrush(Color.FromArgb(170, 10, 6, 12)) };
        _linkLayer.Children.Add(_linkPanel);
        mapArea.Children.Add(_linkLayer);
    }

    private void CloseLink()
    {
        _linkJob = null;
        if (_linkLayer != null) _linkLayer.IsVisible = false;
        _linkPanel.IsVisible = false;
    }

    /// <summary>The assistant for a door or a hole of the open area (just put, or "Change where it leads").</summary>
    private void StartLink(OverworldDoor d, bool hole, Step begun = null)
    {
        _linkJob = new LinkJob { Area = _open.Id, Door = d, Hole = hole };
        _linkJob.Step = begun ?? Begin("Link a door", new[] { "tables", "rooms", $"ow:{_open.Id}", "doors" });
        if (!_linkJob.Step.Before.ContainsKey("rooms")) _linkJob.Step.Before["rooms"] = Capture("rooms");
        int e = d.Entrance;
        if (e < _tables.Entrances.Count && !(d.Entrance == 1 && Fresh(d))) _linkJob.Room = _tables.Entrances.Get(E + "rooms", e);
        LinkStep1();
    }

    // a door just put takes entrance 1 (the game's first): not a choice made
    private bool Fresh(OverworldDoor d) => _freshDoor == d;
    private OverworldDoor _freshDoor;

    /// <summary>A game start moved with the same gesture (② on the room chosen).</summary>
    private void StartGameStart(int row)
    {
        _linkJob = new LinkJob { StartRow = row, Room = _tables.Starts.Get(S + "rooms", row) };
        _linkJob.Step = Begin("Move a game start", new[] { "tables" }, MapNode.None);
        LinkStep1();
    }

    // ---------------------------------------------------------------- the panel's parts

    private StackPanel LinkHead(int step)
    {
        var s = new StackPanel { Spacing = 8 };
        string title = _linkJob.WayFrom >= 0 ? (_linkJob.WaySlot == 0 ? "Holes and teleporters: where Link falls" : "Stairs: where they lead") : _linkJob.StartRow >= 0 ? "A game start: where a game file begins" : _linkJob.Hole ? "A hole: where Link falls" : "A door: where it leads";
        s.Children.Add(new TextBlock { Text = title, FontSize = 18, FontWeight = FontWeight.SemiBold });
        string[] names = _linkJob.StartRow >= 0 ? new[] { "① Which room", "② Where Link is", "③ Done" }
            : new[] { "① Where to?", "② Where Link arrives", _linkJob.Hole ? "③ Done (a hole has no way back)" : "③ The way back" };
        var bar = new UniformGrid { Columns = 3 };
        for (int i = 0; i < 3; i++)
            bar.Children.Add(new Border
            {
                BorderBrush = i + 1 == step ? Ui.Gold : i + 1 < step ? Ui.Ok : Ui.Line, BorderThickness = new Thickness(0, 4, 0, 0), Margin = new Thickness(0, 0, 6, 0), Padding = new Thickness(0, 4, 0, 0),
                Child = new TextBlock { Text = names[i], FontSize = 12, Foreground = i + 1 == step ? Brushes.White : Ui.Muted },
            });
        s.Children.Add(bar);
        return s;
    }

    private void ShowLinkPanel(Control body)
    {
        _linkPanel.Child = body;
        _linkPanel.IsVisible = true;
        _linkLayer.IsVisible = true;
    }

    private Button LinkCancel()
    {
        var b = new Button { Content = "Cancel" };
        b.Click += (_, _) => CancelLink();
        return b;
    }

    // Cancel: a door just put that leads nowhere goes again
    private async void CancelLink()
    {
        var job = _linkJob;
        CloseLink();
        _freshDoor = null;
        if (job?.Step != null)
        {
            await Revert(job.Step);
            PlacesInTree();
            _chosenEvent = null;
            if (_open != null) await RefreshEvents(false);
        }
    }

    // ---------------------------------------------------------------- ① where to

    private IEnumerable<MapNode> LinkRooms(string tab) =>
        OwnPlaces(tab == "Dungeons").SelectMany(All).Concat(Folder(tab) is { } f ? All(f) : Enumerable.Empty<MapNode>()).Where(n => n.Kind == MapKind.Room).GroupBy(n => n.Id).Select(g => g.First());

    // the rooms of a made room's place (its ways lead inside it)
    private IEnumerable<MapNode> WayRooms(int room) => _places.Room(room) is { } r
        ? _places.Rooms.Where(x => x.Place == r.Place && x.Id != room).OrderByDescending(x => x.Floor).ThenBy(x => x.Id).Select(x => Find(Maps, MapKind.Room, x.Id)).Where(n => n != null)
        : Enumerable.Empty<MapNode>();

    /// <summary>The assistant for a made room's way (its holes and teleporters: 0; its stairs: 1-4, at x, y).</summary>
    private void StartWay(int room, int slot, int x, int y)
    {
        _linkJob = new LinkJob { WayFrom = room, WaySlot = slot, WayX = x, WayY = y, Room = WayOf(room, slot), Hole = slot == 0 };
        LinkStep1();
    }

    private void LinkStep1()
    {
        var job = _linkJob;
        var s = LinkHead(1);
        var tabs = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        foreach (string t in job.WayFrom >= 0 ? Array.Empty<string>() : new[] { "Houses & Caves", "Dungeons" })
        {
            var b = new ToggleButton { Content = t, IsChecked = job.Tab == t };
            b.Click += (_, _) => { job.Tab = t; LinkStep1(); };
            tabs.Children.Add(b);
        }
        var search = new TextBox { Text = job.Search, Watermark = "Search: shop, well, house, palace…", Width = 300 };
        tabs.Children.Add(search);
        s.Children.Add(tabs);
        var wrap = new WrapPanel();
        if (job.Tab == "Houses & Caves" && job.StartRow < 0 && job.WayFrom < 0)
        {
            var nb = new Button { Width = 150, Height = 150, Margin = new Thickness(0, 0, 8, 8), Content = new StackPanel { Spacing = 4, HorizontalAlignment = HorizontalAlignment.Center, Children = { new TextBlock { Text = "＋", FontSize = 30, HorizontalAlignment = HorizontalAlignment.Center, Foreground = Ui.Gold }, new TextBlock { Text = "New house or cave", FontWeight = FontWeight.SemiBold, HorizontalAlignment = HorizontalAlignment.Center }, new TextBlock { Text = "made like one of the game's", Foreground = Ui.Muted, FontSize = 11.5, HorizontalAlignment = HorizontalAlignment.Center } } } };
            ToolTip.SetTip(nb, "A room of its own, past the game's, with a door out: Link goes in and comes back out here");
            nb.Click += (_, _) => LinkNewHouse();
            wrap.Children.Add(nb);
        }
        void Fill()
        {
            while (wrap.Children.Count > (job.Tab == "Houses & Caves" && job.StartRow < 0 && job.WayFrom < 0 ? 1 : 0)) wrap.Children.RemoveAt(wrap.Children.Count - 1);
            var words = job.Search.Trim();
            foreach (var n in (job.WayFrom >= 0 ? WayRooms(job.WayFrom) : LinkRooms(job.Tab)).Where(n => words.Length == 0 || n.Label.Contains(words, StringComparison.OrdinalIgnoreCase) || n.Name.Contains(words, StringComparison.OrdinalIgnoreCase)).Take(80))
                wrap.Children.Add(LinkRoomCard(n));
        }
        Fill();
        search.TextChanged += (_, _) => { job.Search = search.Text ?? ""; Fill(); };
        s.Children.Add(new ScrollViewer { Content = wrap, MaxHeight = 470, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
        s.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8, Children = { LinkCancel() } });
        ShowLinkPanel(s);
    }

    private Button LinkRoomCard(MapNode n)
    {
        var img = new Image { Width = 130, Height = 130, Stretch = Stretch.UniformToFill };
        RenderOptions.SetBitmapInterpolationMode(img, BitmapInterpolationMode.None);
        Thumb(n, img);
        var b = new Button
        {
            Width = 150, Margin = new Thickness(0, 0, 8, 8), Padding = new Thickness(6),
            BorderBrush = _linkJob.Room == n.Id ? Ui.Gold : null, BorderThickness = new Thickness(_linkJob.Room == n.Id ? 2 : 0),
            Content = new StackPanel
            {
                Spacing = 3,
                Children =
                {
                    new Border { CornerRadius = new CornerRadius(6), ClipToBounds = true, Child = img, Background = Ui.MapBack },
                    new TextBlock { Text = n.Label, FontSize = 12, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap, MaxHeight = 34 },
                },
            },
        };
        ToolTip.SetTip(b, MapCatalog.Title(n.Id));
        b.Click += (_, _) => _ = LinkStep2(n.Id);
        return b;
    }

    // a new house: made like the game's first house look, its one room, a door out (made on Done)
    private void LinkNewHouse()
    {
        int n = _places.Places.Count(p => p.Kind != BookKind.Dungeon) + 1;
        string name = n == 1 ? "My house" : $"My house {n}";
        var look = Looks(BookKind.House).FirstOrDefault();
        if (look.Room == 0 && look.Name == null) return;
        if (_places.Places.Any(p => p.Name == name)) name += $" ({_places.Places.Count + 1})";
        int id = MakePlace(name, BookKind.House, look.Room, RoomTemplates.Template.Empty, go: false);
        if (id < 0) return;
        _state.Text = $"\"{name}\" made, like {look.Name} (its own room, past the game's).";
        _ = LinkStep2(id);
    }

    // ---------------------------------------------------------------- ② where Link arrives

    /// <summary>A room's doors out (to the world): their middles, room pixels.</summary>
    private List<(int X, int Y, int Side)> DoorsOut(int room)
    {
        var l = new List<(int, int, int)>();
        if (!_ro.Has(room)) return l;
        foreach (var d in _ro.Get(room).Doors.SelectMany(x => x))
        {
            if (!IsExitType(d.Type)) continue;
            int side = (int)d.Side & 3;
            var (x, y, _, _) = RoomLook.DoorFrame(side, d.Position);
            l.Add((x + (side < 2 ? 16 : 12), y + (side < 2 ? 12 : 16), side));
        }
        return l;
    }

    private async Task<MapPicture> RoomPicture(int room)
    {
        if (_drawn.TryGetValue((MapKind.Room, room), out var mp)) return mp;
        mp = await GameEngine.Room(room, _props.Header(room), _ro.Has(room) ? _ro.Get(room) : null);
        _drawn[(MapKind.Room, room)] = mp;
        return mp;
    }

    private async Task LinkStep2(int room)
    {
        var job = _linkJob;
        if (job == null) return;
        if (job.WayFrom >= 0)
        {
            job.Room = room;
            if (job.WayX >= 0) (job.Ax, job.Ay) = (job.WayX * 8 + 8, job.WayY * 8 + 4);
            else (job.Ax, job.Ay) = (256, 256);
            LinkStep3();
            return;
        }
        if (job.Room != room || job.Ax < 0) { job.Ax = job.Ay = -1; job.AtDoor = job.NewDoor = false; }
        job.Room = room;
        var outs = DoorsOut(room);
        // a made house or cave with no door out: one in the middle of its bottom wall, made on Done
        bool virtualDoor = outs.Count == 0 && job.StartRow < 0 && !job.Hole && room >= MapCatalog.RoomCount;
        if (virtualDoor)
        {
            var (x, y, _, _) = RoomLook.DoorFrame(1, MiddlePlace(1));
            outs.Add((x + 16, y + 12, 1));
        }
        if (job.Ax < 0 && outs.Count > 0 && !job.Hole && job.StartRow < 0)
        {
            var o = outs.OrderByDescending(o => o.Side == 1).First();
            (job.Ax, job.Ay, job.AtDoor, job.NewDoor) = (o.X, InFront(o).Y, true, virtualDoor);
        }
        var s = LinkHead(job.StartRow >= 0 ? 2 : 2);
        s.Children.Add(new TextBlock
        {
            Text = job.StartRow >= 0 ? "Click where Link is when a game file starts." : job.Hole ? $"Click where Link lands in {MapCatalog.Title(room)}."
                : $"Click where Link arrives in {MapCatalog.Title(room)}: in front of a door out (they glow), he comes in by it." + (virtualDoor ? " The room has no door out: one is put in its bottom wall." : ""),
            Foreground = Ui.Muted, TextWrapping = TextWrapping.Wrap,
        });
        MapPicture mp;
        try { mp = await RoomPicture(room); }
        catch { _state.Text = "The game could not draw that room."; return; }
        if (_linkJob != job) return;
        var canvas = new Canvas { Width = 512, Height = 512, Background = Ui.MapBack, Cursor = new Cursor(StandardCursorType.Cross) };
        var img = new Image { Width = 512, Height = 512, Source = Bitmaps.From(mp.Picture) };
        RenderOptions.SetBitmapInterpolationMode(img, BitmapInterpolationMode.None);
        canvas.Children.Add(img);
        if (job.StartRow < 0 && !job.Hole)
            foreach (var o in outs)
            {
                var glow = new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(6), Background = new SolidColorBrush(Color.FromArgb(90, 242, 193, 125)), BorderBrush = Ui.Gold, BorderThickness = new Thickness(1.5), IsHitTestVisible = false };
                Canvas.SetLeft(glow, o.X - 20); Canvas.SetTop(glow, o.Y - 20);
                canvas.Children.Add(glow);
            }
        var link = new Border { Width = 16, Height = 22, CornerRadius = new CornerRadius(4), Background = new SolidColorBrush(Color.Parse("#6fcf7f")), BorderBrush = Brushes.Black, BorderThickness = new Thickness(1.5), IsHitTestVisible = false };
        var ghost = new Border { Width = 16, Height = 22, CornerRadius = new CornerRadius(4), Background = new SolidColorBrush(Color.FromArgb(120, 111, 207, 127)), IsHitTestVisible = false, IsVisible = false };
        canvas.Children.Add(ghost);
        canvas.Children.Add(link);
        void Put(Border b, int x, int y) { Canvas.SetLeft(b, x - 8); Canvas.SetTop(b, y - 18); }
        if (job.Ax >= 0) Put(link, job.Ax, job.Ay); else link.IsVisible = false;
        (int X, int Y, bool Door) Snap(Point p)
        {
            if (job.StartRow < 0 && !job.Hole)
                foreach (var o in outs)
                    if (Math.Abs(p.X - o.X) < 40 && Math.Abs(p.Y - o.Y) < 48) { var f = InFront(o); return (f.X, f.Y, true); }
            return (Math.Clamp((int)p.X / 8 * 8, 16, 496), Math.Clamp((int)p.Y / 8 * 8, 32, 496), false);
        }
        canvas.PointerMoved += (_, e) => { var (x, y, _) = Snap(e.GetPosition(canvas)); ghost.IsVisible = true; Put(ghost, x, y); };
        canvas.PointerExited += (_, _) => ghost.IsVisible = false;
        canvas.PointerPressed += (_, e) =>
        {
            var (x, y, door) = Snap(e.GetPosition(canvas));
            LinkArrive(x, y, door && (!virtualDoor || outs.Count > 0), virtualDoor && door);
        };
        s.Children.Add(new Viewbox { Child = canvas, MaxHeight = 470, MaxWidth = 470, HorizontalAlignment = HorizontalAlignment.Center });
        var back = new Button { Content = "← Back" };
        back.Click += (_, _) => LinkStep1();
        var next = new Button { Content = "Next →", Classes = { "accent" }, IsEnabled = job.Ax >= 0 };
        next.Click += (_, _) => LinkStep3();
        s.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8, Children = { back, LinkCancel(), next } });
        ShowLinkPanel(s);
    }

    // where Link stands coming in by a door out: in its doorway, facing in (the game's houses: 16 pixels past the door's middle)
    private static (int X, int Y) InFront((int X, int Y, int Side) o) => o.Side switch
    {
        1 => (o.X, o.Y + 16),
        0 => (o.X, o.Y + 8),
        2 => (o.X + 8, o.Y + 16),
        _ => (o.X - 8, o.Y + 16),
    };

    private void LinkArrive(int x, int y, bool atDoor, bool newDoor)
    {
        if (_linkJob == null) return;
        (_linkJob.Ax, _linkJob.Ay, _linkJob.AtDoor, _linkJob.NewDoor) = (x, y, atDoor || newDoor, newDoor);
        LinkStep3();
    }

    // ---------------------------------------------------------------- ③ the way back, done

    /// <summary>A room the game puts Link back out of at the door he came in by (a house's, a made room's).</summary>
    private static bool BackByCache(int room) => room >= 0x100 && room < 0x180 && room != 0x104 || room >= MapCatalog.RoomCount;

    /// <summary>The game's way out of a room through its doors out (kExitData: the rows it looks in), -1: none.</summary>
    private int ExitRowOf(int room)
    {
        for (int k = Math.Min(79, _tables.Exits.Count) - 1; k >= 0; k--)
            if (_tables.Exits.Get("kExitDataRooms", k) == room) return k;
        return -1;
    }

    // a part of a map around a place, the place marked (a door's frame, Link where he arrives)
    private static Control Crop(MapPicture mp, int cx, int cy, bool link, int w = 192, int h = 112)
    {
        double k = 230.0 / w;
        var img = new Image { Width = 230, Height = h * k, Stretch = Stretch.Uniform };
        RenderOptions.SetBitmapInterpolationMode(img, BitmapInterpolationMode.None);
        var c = new Avalonia.Controls.Canvas { Width = 230, Height = h * k };
        c.Children.Add(img);
        if (mp?.Picture == null) return c;
        int x0 = Math.Clamp(cx - w / 2, 0, Math.Max(0, mp.Picture.Width - w)), y0 = Math.Clamp(cy - h / 2, 0, Math.Max(0, mp.Picture.Height - h));
        img.Source = Bitmaps.Crop(mp.Picture, x0, y0, w, h);
        var mark = link
            ? new Border { Width = 16 * k, Height = 22 * k, CornerRadius = new CornerRadius(4), Background = new SolidColorBrush(Color.Parse("#6fcf7f")), BorderBrush = Brushes.Black, BorderThickness = new Thickness(1.5) }
            : new Border { Width = 36 * k, Height = 36 * k, CornerRadius = new CornerRadius(5), BorderBrush = Ui.Gold, BorderThickness = new Thickness(2) };
        Avalonia.Controls.Canvas.SetLeft(mark, (cx - x0) * k - mark.Width / 2);
        Avalonia.Controls.Canvas.SetTop(mark, (cy - y0) * k - (link ? 18 * k : mark.Height / 2));
        c.Children.Add(mark);
        return c;
    }

    private async void LinkStep3()
    {
        var job = _linkJob;
        if (job == null) return;
        if (job.StartRow >= 0) { LinkDone(); return; }
        var s = LinkHead(3);
        if (job.WayFrom >= 0)
        {
            MapPicture to;
            try { to = await RoomPicture(job.Room); } catch { to = null; }
            if (_linkJob != job) return;
            _drawn.TryGetValue((MapKind.Room, job.WayFrom), out var from);
            var two = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14, HorizontalAlignment = HorizontalAlignment.Center };
            Control Fig2(Control i, string t) => new StackPanel { Spacing = 4, Children = { new Border { CornerRadius = new CornerRadius(8), ClipToBounds = true, BorderBrush = Ui.Line, BorderThickness = new Thickness(2), Child = i }, new TextBlock { Text = t, Foreground = Ui.Muted, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center } } };
            two.Children.Add(Fig2(Crop(from ?? _openPicture, job.Ax, job.Ay, false), $"{MapCatalog.Title(job.WayFrom)}: {(job.WaySlot == 0 ? "its holes" : "the stairs")}"));
            two.Children.Add(new TextBlock { Text = job.WaySlot == 0 ? "▼" : "⇅", FontSize = 30, Foreground = Ui.Gold, VerticalAlignment = VerticalAlignment.Center });
            two.Children.Add(Fig2(Crop(to, job.Ax, job.Ay, true), $"{MapCatalog.Title(job.Room)}: Link {(job.WaySlot == 0 ? "lands" : "arrives")} at the same place"));
            s.Children.Add(two);
            s.Children.Add(new TextBlock
            {
                Text = job.WaySlot == 0 ? "Link falls through a hole (or a teleporter) of the room and lands at the same place in the room below. No way back: he goes up by its stairs."
                    : "✓ The way back: stairs at the same place in that room lead back here (set by themselves when they lead nowhere yet). Put stairs there if it has none.",
                Foreground = job.WaySlot == 0 ? Ui.Muted : Ui.Ok, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = 760,
            });
            var back2 = new Button { Content = "← Back" };
            back2.Click += (_, _) => LinkStep1();
            var done2 = new Button { Content = "Done", Classes = { "accent" } };
            done2.Click += (_, _) => LinkDone();
            s.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8, Children = { back2, LinkCancel(), done2 } });
            ShowLinkPanel(s);
            return;
        }
        _drawn.TryGetValue((MapKind.Room, job.Room), out var rp);
        _drawn.TryGetValue((MapKind.Area, job.Area), out var ap);
        ap ??= _openPicture;
        var pics = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 14, HorizontalAlignment = HorizontalAlignment.Center };
        Control Fig(Control i, string t) => new StackPanel { Spacing = 4, Children = { new Border { CornerRadius = new CornerRadius(8), ClipToBounds = true, BorderBrush = Ui.Line, BorderThickness = new Thickness(2), Child = i }, new TextBlock { Text = t, Foreground = Ui.Muted, FontSize = 12, HorizontalAlignment = HorizontalAlignment.Center } } };
        int dx = job.Door.X * 16 + 16, dy = job.Door.Y * 16 + 16;
        pics.Children.Add(Fig(Crop(ap, dx, dy, false), $"{MapCatalog.AreaName(job.Area)}: the {(job.Hole ? "hole" : "door")}"));
        pics.Children.Add(new TextBlock { Text = job.Hole ? "▼" : "⇄", FontSize = 30, Foreground = Ui.Gold, VerticalAlignment = VerticalAlignment.Center });
        pics.Children.Add(Fig(Crop(rp, job.Ax, job.Ay, true), $"{MapCatalog.Title(job.Room)}: Link {(job.Hole ? "lands" : "arrives")} here"));
        s.Children.Add(pics);
        string way; IBrush wayColor = Ui.Ok;
        int row = ExitRowOf(job.Room);
        if (job.Hole) { way = "A hole has no way back: Link leaves the room by its own doors."; wayColor = Ui.Muted; }
        else if (BackByCache(job.Room))
            way = "✓ The way back: going out by the room's door, Link comes out in front of this door (the game puts him back where he came in)." + (job.NewDoor ? " The room's door out is made." : "");
        else if (row >= 0)
            way = job.ExitHere ? "✓ The way back: going out of the room, Link comes out in front of this door (its way out moved here)." : $"↪ Going out of the room, Link comes out where he did before: {MapCatalog.AreaName(_tables.Exits.Get(X + "ScreenIndex", row))}.";
        else { way = "✕ This room has no way out to the world in the game: Link could not come back out (choose a house, a cave or a room made)."; wayColor = Ui.Bad; }
        s.Children.Add(new TextBlock { Text = way, Foreground = wayColor, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = 760 });
        if (!job.Hole && !BackByCache(job.Room) && row >= 0)
        {
            var here = new ToggleButton { Content = "Here, in front of this door", IsChecked = job.ExitHere };
            var before = new ToggleButton { Content = "Where it was", IsChecked = !job.ExitHere };
            here.Click += (_, _) => { job.ExitHere = true; LinkStep3(); };
            before.Click += (_, _) => { job.ExitHere = false; LinkStep3(); };
            s.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Center, Children = { new TextBlock { Text = "Link comes out:", VerticalAlignment = VerticalAlignment.Center, Foreground = Ui.Muted }, here, before } });
        }
        int like = LikeEntrance(job.Room, job.Hole);
        s.Children.Add(new TextBlock
        {
            Text = $"Deduced: the music, the dungeon, the floor and the view like {Events.EntranceName(like)}'s (changed afterwards in Edit if you want).",
            Foreground = Ui.Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap, HorizontalAlignment = HorizontalAlignment.Center,
        });
        var back = new Button { Content = "← Back" };
        back.Click += (_, _) => _ = LinkStep2(job.Room);
        var done = new Button { Content = "Done", Classes = { "accent" } };
        done.Click += (_, _) => LinkDone();
        s.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8, Children = { back, LinkCancel(), done } });
        ShowLinkPanel(s);
    }

    /// <summary>The entrance a new one is made like: one into the same room, else into a room of its kind.</summary>
    private int LikeEntrance(int room, bool hole)
    {
        int n = _tables.Entrances.Count;
        bool IsHole(int e) => Events.EntranceName(e).Contains("hole", StringComparison.OrdinalIgnoreCase);
        int Room(int e) => _tables.Entrances.Get(E + "rooms", e);
        for (int e = 0; e < n; e++) if (Room(e) == room && IsHole(e) == hole) return e;
        for (int e = 0; e < n; e++) if (Room(e) == room) return e;
        if (MapCatalog.FloorOf.TryGetValue(room, out var at) && at.Dungeon < 0x100)
            for (int e = 0; e < n; e++) if (MapCatalog.FloorOf.TryGetValue(Room(e), out var o) && o.Dungeon == at.Dungeon) return e;
        if (_places.Room(room) is { } br && _places.Place(br.Place)?.Kind == BookKind.Dungeon) return (int)EntranceId.DesertPalaceMain;
        if (hole) for (int e = 0; e < n; e++) if (IsHole(e) && Room(e) >= 0x100 && Room(e) < 0x180) return e;
        return (int)EntranceId.LinksHouse;
    }

    private void LinkDone()
    {
        var job = _linkJob;
        if (job == null || job.Room < 0 || job.Ax < 0) return;
        if (job.WayFrom >= 0)
        {
            CloseLink();
            int from = job.WayFrom, slot = job.WaySlot, to = job.Room;
            _ = SetWay(from, slot, to);
            _state.Text = $"{MapCatalog.Title(from)}: its {(slot == 0 ? "holes lead" : "stairs lead")} to {MapCatalog.Title(to)}.";
            return;
        }
        bool area = _open?.Kind == MapKind.Area && job.StartRow < 0;
        var step = job.Step;
        step.Label = (job.StartRow >= 0 ? $"Game start {job.StartRow + 1}: {MapCatalog.Title(job.Room)}" : $"{MapCatalog.AreaName(job.Area)}: the {(job.Hole ? "hole" : "door")} leads to {MapCatalog.Title(job.Room)}");
        int px = Math.Clamp(job.Ax - 8, 0, 495), py = Math.Clamp(job.Ay - 20, 0, 487);
        if (job.StartRow >= 0)
        {
            _tables.Starts.Set(S + "doorwayOrientation", job.StartRow, 0);
            _tables.PlaceLink(_tables.Starts, S, job.StartRow, job.Room, px, py, LayoutOf(job.Room));
        }
        else
        {
            if (job.NewDoor)
            {
                // as the game's houses have it: a door drawn in the wall, and at its place the way out to the world
                var sh = _ro.Get(job.Room);
                int l = sh.Doors[0].Count > 0 ? 0 : sh.Doors[1].Count > 0 ? 1 : 2;
                byte lo = (byte)(1 | MiddlePlace(1) << 4);
                sh.Doors[l].Add(new RoomDoor(lo, (byte)RoomDoorType.Normal));
                sh.Doors[l].Add(new RoomDoor(lo, (byte)RoomDoorType.ExitToOverworld));
                _ro.Set(job.Room, sh);
                _drawn.Remove((MapKind.Room, job.Room));
                _thumbs.Remove((MapKind.Room, job.Room));
            }
            int like = LikeEntrance(job.Room, job.Hole);
            int e = job.Door.Entrance;
            // its own entrance (a new one unless this door alone takes it already and it leads there)
            bool own = e >= GameNames.Entrances.Length && e < _tables.Entrances.Count && !Fresh(job.Door) && _ow.Entrances.Count(x => x.Entrance == e) + _ow.Holes.Count(x => x.Entrance == e) == 1;
            if (!own)
            {
                if (_tables.Entrances.Count >= 255) { CancelLink(); _state.Text = "The game has room for 255 entrances: they are all used."; return; }
                e = _tables.Entrances.Add(like);
            }
            else _tables.Entrances.SetRow(e, _tables.Entrances.Row(like));
            _tables.Entrances.Set(E + "doorwayOrientation", e, job.AtDoor && !job.Hole ? _tables.Entrances.Get(E + "doorwayOrientation", (int)EntranceId.LinksHouse) : 0);
            _tables.PlaceLink(_tables.Entrances, E, e, job.Room, px, py, LayoutOf(job.Room));
            if (_places.Room(job.Room) is { } br) _tables.Entrances.Set(E + "floor", e, br.Floor & 0xff);
            else if (MapCatalog.FloorOf.TryGetValue(job.Room, out var fl) && job.Room < 0x100) _tables.Entrances.Set(E + "floor", e, fl.Floor & 0xff);
            var now = job.Door with { Entrance = e };
            if (area)
            {
                var old = job.Door;
                SetDoorsOf(job.Hole, l => { int i = l.IndexOf(old); if (i >= 0) l[i] = now; else l.Add(now); });
            }
            // a dungeon's room: its way out in front of this door
            int row = ExitRowOf(job.Room);
            if (!job.Hole && !BackByCache(job.Room) && row >= 0 && job.ExitHere)
                _tables.PlaceExit(row, ExitScreen(job.Area, job.Door.X + 1, job.Door.Y + 3), job.Door.X + 1, job.Door.Y + 3, MapCatalog.IsLarge(job.Area));
            job.Door = now;
        }
        End(step);
        _freshDoor = null;
        CloseLink();
        _state.Text = job.StartRow >= 0 ? $"A game file now starts in {MapCatalog.Title(job.Room)}." : job.Hole ? $"The hole leads to {MapCatalog.Title(job.Room)}." : $"Linked both ways: {MapCatalog.AreaName(job.Area)} ⇄ {MapCatalog.Title(job.Room)}.";
        _ = RefreshEvents(true);
        if (_tab == SideTab.Map) BuildMapPanel();
    }

    // ---------------------------------------------------------------- the links view

    private bool _linksView;
    private Button _linksButton;

    private Button LinksButton()
    {
        _linksButton = Ui.IconButton(Ui.Door, null, "Links: every door, hole and way of the map and where it leads; a broken one in red (K)", () => SetLinksView(!_linksView), "flat");
        return _linksButton;
    }

    private void SetLinksView(bool on)
    {
        _linksView = on;
        if (_linksButton != null) _linksButton.Classes.Set("gold", on);
        ShowMarkers();
        _state.Text = on ? "Links: green goes there and back, amber comes back out elsewhere, red is broken. A click on a card goes there (K to hide)." : "";
    }

    /// <summary>How a way of a map stands: its colour and words (null: not a way).</summary>
    private (Color Color, string Words)? LinkState(MapEvent ev)
    {
        Color ok = Color.Parse("#7fd18b"), warn = Color.Parse("#e8b04a"), bad = Color.Parse("#e7766f");
        switch (ev.Source)
        {
            case OverworldDoor d:
            {
                bool hole = ev.Kind == EventKind.Hole;
                if (d.Entrance >= _tables.Entrances.Count) return (bad, "leads nowhere");
                int room = _tables.Entrances.Get(E + "rooms", d.Entrance);
                if (!(room < MapCatalog.RoomCount || _ro.Has(room))) return (bad, "its room is gone");
                if (hole) return (ok, MapCatalog.Title(room));
                if (BackByCache(room)) return DoorsOut(room).Count > 0 ? (ok, MapCatalog.Title(room)) : (bad, MapCatalog.Title(room) + ": no door out");
                int row = ExitRowOf(room);
                if (row < 0) return (bad, MapCatalog.Title(room) + ": no way out");
                int a = _tables.Exits.Get(X + "ScreenIndex", row);
                return a == _open.Id || MapCatalog.IsLarge(_open.Id) && (a & ~9) == (_open.Id & ~9) ? (ok, MapCatalog.Title(room)) : (warn, $"{MapCatalog.Title(room)} (back out in {MapCatalog.AreaName(a)})");
            }
            case ExitRef x:
                return (ok, "out of " + MapCatalog.Title(_tables.Exits.Get("kExitDataRooms", x.Index)));
        }
        if (ev.Kind == EventKind.Door && ev.Detail == "Leads outside") return (ok, "out");
        if (ev.Kind is EventKind.Door && ev.Leads) return ((ev.To < MapCatalog.RoomCount || _ro.Has(ev.To)) ? ok : bad, MapCatalog.Title(ev.To));
        return null;
    }

    /// <summary>The links view's lines and cards (the map's ways and where they lead).</summary>
    private void ShowLinks()
    {
        if (!_linksView || _map.Bitmap == null) return;
        double z = _map.Scale, w = _map.Bitmap.PixelSize.Width * z;
        var ways = _events.Select(ev => (ev, st: LinkState(ev))).Where(x => x.st != null && x.ev.Kind is EventKind.Entrance or EventKind.Hole or EventKind.Door).OrderBy(x => x.ev.Py).ToList();
        double cardW = 120, gap = 6, cardH = 58, top = 8;
        double step = ways.Count == 0 ? 0 : Math.Min(cardH + gap, Math.Max(24, (_map.Bitmap.PixelSize.Height * z - 16) / ways.Count));
        for (int i = 0; i < ways.Count; i++)
        {
            var (ev, st) = ways[i];
            var col = new SolidColorBrush(st.Value.Color);
            double x = ev.Px * z, y = ev.Py * z, cx = w - cardW - 8, cy = top + i * step;
            _overlay.Children.Add(new Avalonia.Controls.Shapes.Path
            {
                Data = Geometry.Parse(FormattableString.Invariant($"M{x},{y} C{x + 80},{y} {cx - 80},{cy + 14} {cx},{cy + 14}")),
                Stroke = col, StrokeThickness = 2, IsHitTestVisible = false, Opacity = 0.9,
            });
            var card = new Border
            {
                Width = cardW, Background = Ui.Island, BorderBrush = col, BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(7), Padding = new Thickness(5, 3),
                Cursor = new Cursor(StandardCursorType.Hand),
                Child = new TextBlock { Text = (ev.Kind == EventKind.Hole ? "▼ " : "→ ") + st.Value.Words, FontSize = 11, Foreground = col, TextTrimming = TextTrimming.CharacterEllipsis },
            };
            ToolTip.SetTip(card, $"{ev.Title}: {st.Value.Words} - click: go there");
            var e2 = ev;
            card.PointerPressed += (_, e) => { e.Handled = true; if (e2.Leads && Find(Maps, e2.ToKind, e2.To) is { } n) Select(n); };
            Canvas.SetLeft(card, cx); Canvas.SetTop(card, cy);
            _overlay.Children.Add(card);
        }
    }

    // ---------------------------------------------------------------- the self test's hands
    internal bool LinkAsked => _linkPanel.IsVisible;
    internal void TestLinkStart(OverworldDoor d, bool hole) => StartLink(d, hole);
    internal void TestLinkNewHouse() => LinkNewHouse();
    internal Task TestLinkPick(int room) => LinkStep2(room);
    internal void TestLinkArrive(int x, int y, bool door) => LinkArrive(x, y, door, false);
    internal void TestLinkDone() => LinkDone();
    internal void TestLinkNext() => LinkStep3();
    internal void TestWay(int room, int slot, int x, int y) => StartWay(room, slot, x, y);
    internal void TestLinkCancel() => CancelLink();
    internal int LinkRoom => _linkJob?.Room ?? -1;
    internal (int X, int Y) LinkArrival => _linkJob == null ? (-1, -1) : (_linkJob.Ax, _linkJob.Ay);
    internal string LinkText => _linkPanel.Child is StackPanel s ? string.Join(" | ", s.Children.OfType<TextBlock>().Select(t => t.Text)) : "";
    internal void TestLinksView(bool on) => SetLinksView(on);
    internal int LinkCards => _overlay.Children.OfType<Border>().Count();
    internal List<(string Words, Color Color)> TestLinkStates() => _events.Select(LinkState).Where(s => s != null).Select(s => (s.Value.Words, s.Value.Color)).ToList();
    internal void TestGameStart(int row) => StartGameStart(row);
    internal EventTables TablesModel => _tables;
}
