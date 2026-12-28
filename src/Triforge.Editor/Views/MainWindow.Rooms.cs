using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// The Rooms tool: a room's objects (the game's walls, floors, pits, stairs, chests, pots...), doors, pushable blocks
/// and torches, in the room's Objects layer. The palette shows the game's objects as this room draws them; the pencil
/// puts the one chosen where the mouse clicks, in the layer chosen; Select chooses a thing (the smallest under the
/// mouse; the right button the next one under it), drags it, the left panel changes it (layer, size, order, a door's
/// wall, place and type, a torch lit); arrows move it, Shift+arrows size it, Del deletes it. Each change is undone
/// per room, the room drawn again by the game. A chest keeps its content and a pot what it hides wherever they go.
/// Written into the game data on Save (RoomObjects, RoomEvents).
/// </summary>
public sealed partial class MainWindow
{
    private RoomObjects _ro;
    private List<RoomPiece> _pieces = new();
    private RoomPiece _brushPiece;
    private List<RoomItem> _items = new();
    private RoomItem _chosenItem;
    private int _roomLayer = -1;   // the layer shown and chosen from (-1: all); new objects go into it (all: the main one)
    private PixelPoint? _roomCell, _roomDragFrom;
    private bool _roomDragging;
    private int _roomDrawing;

    private const int kMaxChests = 6;   // a game room's chests the save file remembers
    private const int kMaxBlocksAndTorches = 16;   // the game's per-room slots


    private static readonly Color[] kLayerColors = { Color.Parse("#f7ece2"), Color.Parse("#86d6bb"), Color.Parse("#c39af0") };
    private static readonly Color kDoorColor = Color.Parse("#8fb4ff"), kBlockColor = Color.Parse("#ffd166"), kChosenColor = Color.Parse("#f2c17d");

    // a room of the game's (its pieces shown and changed, on 8-pixel cells)
    private bool InRoomObjects => _open?.Kind == MapKind.Room && _ro != null && _ro.Has(_open.Id);

    // ---------------------------------------------------------------- opening a room

    /// <summary>The room open's palette and frames (once drawn), the left panel made.</summary>
    private async Task LoadRoomObjects(MapNode n)
    {
        if (n.Kind != MapKind.Room || _ro == null || !_ro.Has(n.Id)) return;
        _brushPiece = null;
        _chosenItem = null;
        _pieces = new();
        _sizes.Clear();
        _stretchTo = null;
        _map.Floating = null;
        await LoadPieces(n);
        if (_open != n) return;
        _doorBrush = false;
        _templateBrush = null;
        if (_tool == PaintTool.Pencil && _brushPiece == null && _placing == null) SetTool(PaintTool.Select);
        await RefreshItems();
        if (_open != n) return;
        BuildPalette();
        BuildRoomPanel();
        ShowLayers();
    }

    // the pieces drawn in the room's look as it is now (its colours, graphics and floor), the doors' pictures with them
    private async Task LoadPieces(MapNode n)
    {
        var look = LookOf(n.Id);
        var pieces = await RoomLook.Palette(n.Id, _props.Header(n.Id), look.Floor);
        foreach (var k in _doorPics.Keys.Where(k => k.Item1 == n.Id).ToList()) if (!_piecesLook.Equals(look)) _doorPics.Remove(k);
        if (_open != n) return;
        _pieces = pieces;
        _piecesLook = look;
    }

    private (int Room, int Colours, int Graphics, int Floor) _piecesLook = (-1, 0, 0, 0);
    private (int Room, int Colours, int Graphics, int Floor) LookOf(int room) { var h = _props.Header(room); return (room, h[1], h[2], _ro.Get(room).FloorByte & 15); }

    private async Task RefreshItems()
    {
        var n = _open;
        if (_pieces.Count > 0 && !_piecesLook.Equals(LookOf(n.Id)))
        {
            _sizes.Clear();
            await LoadPieces(n);
            if (_open != n) return;
        }
        var items = await RoomLook.Items(n.Id, _ro.Get(n.Id));
        if (_open != n) return;
        _items = items;
        if (_chosenItem != null) _chosenItem = _items.FirstOrDefault(i => i.Kind == _chosenItem.Kind && i.Layer == _chosenItem.Layer && i.Index == _chosenItem.Index);
        var sel = _selItems.Select(s => _items.FirstOrDefault(i => i.Kind == s.Kind && i.Layer == s.Layer && i.Index == s.Index)).Where(i => i != null).ToList();
        _selItems.Clear();
        _selItems.AddRange(sel);
        if (_chosenItem != null && _selItems.Count == 0) _selItems.Add(_chosenItem);
        ShowRoomBoxes();
    }

    private void ShowRoomBoxes()
    {
        ShowGuides();
        if (!InRoomObjects) { _map.Boxes = AreaBoxes; _map.Handles = null; return; }
        if (_stretchTo != null) return;   // (a size shown before the game draws it)
        // only what is chosen, and the thing under the mouse
        var boxes = _items.Where(i => Visible(i) && (i == _chosenItem || _selItems.Contains(i))).Select(i => new PixelGrid.Box(i.X, i.Y, i.W, i.H, ItemColor(i), true)).ToList();
        if (_hoverItem is { } h && _items.Contains(h) && !boxes.Any(b => b.X == h.X && b.Y == h.Y && b.W == h.W && b.H == h.H))
            boxes.Insert(0, new PixelGrid.Box(h.X, h.Y, h.W, h.H, Avalonia.Media.Colors.White));
        _map.Boxes = boxes;
        ShowHandles();
    }

    // a thing of the layer shown, its layer not hidden
    private bool Visible(RoomItem i) => i.Kind switch
    {
        RoomItemKind.Object or RoomItemKind.Door => (_roomLayer < 0 || i.Layer == _roomLayer) && !_layerHidden[i.Layer],
        _ => !_layerHidden[i.Layer],
    };

    private static Color ItemColor(RoomItem i) => i.Kind switch
    {
        RoomItemKind.Object => kLayerColors[i.Layer],
        RoomItemKind.Door => kDoorColor,
        _ => kBlockColor,
    };

    /// <summary>The map's grid and frames for the layer shown: a room's objects on 8-pixel tiles, else 16.</summary>
    private void SetRoomGrid()
    {
        bool objects = InRoomObjects;
        _map.CellSize = objects ? 8 : 16;
        if (objects && _tool == PaintTool.Pencil && _placing != null) { _map.HoverSize = new PixelSize(2, 2); _map.HoverOffset = default; ShowRoomBoxes(); return; }
        if (!objects) { _map.Boxes = AreaBoxes; _map.HoverOffset = default; return; }
        if (_tool is PaintTool.Rectangle or PaintTool.Ellipse or PaintTool.Fill or PaintTool.Terrain or PaintTool.Surface || _tool == PaintTool.Pencil && _brushPiece == null && _placing == null && !_doorBrush && _templateBrush == null) { _tool = PaintTool.Select; foreach (var (k, b) in _toolButtons) b.IsChecked = k == _tool; }
        SetRoomHover();
        ShowRoomBoxes();
    }

    private void SetRoomHover()
    {
        if (_tool == PaintTool.Pencil && _brushPiece != null)
            _map.HoverSize = new PixelSize(_brushPiece.W, _brushPiece.H);
        else
            _map.HoverSize = new PixelSize(1, 1);
        _map.HoverOffset = default;
    }

    // ---------------------------------------------------------------- the left panel

    /// <summary>The Edit tab after a room's change or choice (the thing chosen and what it holds).</summary>
    private void BuildRoomPanel()
    {
        if (_tab == SideTab.Edit) BuildEditPanel();
    }

    private Control RoomCard(RoomItem item)
    {
        var shape = _ro.Get(_open.Id);
        var stack = new StackPanel { Spacing = 6 };
        // its picture (as the game draws it here), its name, what it is, delete: as every card of the column
        var picture = new Border { Width = 52, Height = 52, CornerRadius = new CornerRadius(12), Background = Ui.Island, ClipToBounds = true, VerticalAlignment = VerticalAlignment.Top };
        if (CardPicture(item) is { } cp)
        {
            var img = new Image { Source = Bitmaps.From(cp), Stretch = Stretch.Uniform, MaxWidth = 46, MaxHeight = 46, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            RenderOptions.SetBitmapInterpolationMode(img, Avalonia.Media.Imaging.BitmapInterpolationMode.None);
            picture.Child = img;
        }
        var del = new Button { Content = new TextBlock { Text = "✕", Foreground = Ui.Bad, FontWeight = FontWeight.Bold }, Padding = new Thickness(9, 6), Classes = { "flat" }, VerticalAlignment = VerticalAlignment.Top };
        ToolTip.SetTip(del, "Delete it (Del)");
        del.Click += (_, _) => DeleteRoomItem();
        var title = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 6, 0),
            Children = { new TextBlock { Text = item.Name, Classes = { "title" }, FontSize = 17, TextWrapping = TextWrapping.Wrap } },
        };
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
        head.Children.Add(Docked(picture, Dock.Left));
        head.Children.Add(Docked(del, Dock.Right));
        head.Children.Add(title);
        stack.Children.Add(head);
        void Label(string t) => stack.Children.Add(new TextBlock { Text = t, Classes = { "muted" }, FontSize = 12, TextWrapping = TextWrapping.Wrap });
        switch (item.Kind)
        {
            case RoomItemKind.Object:
            {
                var o = shape.Objects[item.Layer][item.Index];
                int fam = RoomObjectBytes.Family(o);
                stack.Children.Add(new TextBlock
                {
                    Text = $"{RoomLook.KindOf(fam, RoomObjectBytes.Id(o))} · {(fam == 1 ? "stretchable" : fam == 2 ? "a single piece" : "a special piece")}",
                    Classes = { "muted" }, FontSize = 12.5, TextWrapping = TextWrapping.Wrap,
                });
                Label("Layer");
                var layer = Combo(new[] { LayerName(0), LayerName(1), LayerName(2) }, item.Layer);
                layer.SelectionChanged += (_, _) => { if (layer.SelectedIndex >= 0 && layer.SelectedIndex != item.Layer) MoveToLayer(item, layer.SelectedIndex); };
                stack.Children.Add(layer);
                if (fam == 1) stack.Children.Add(SizeControls(item, o));
                var order = new WrapPanel();
                var back = new Button { Content = "To back", FontSize = 12.5, Margin = new Thickness(0, 0, 6, 0), IsEnabled = item.Index > 0 };
                ToolTip.SetTip(back, "Drawn first in its layer (under the others)");
                back.Click += (_, _) => Reorder(item, false);
                var front = new Button { Content = "To front", FontSize = 12.5, Margin = new Thickness(0, 0, 6, 0), IsEnabled = item.Index < shape.Objects[item.Layer].Count - 1 };
                ToolTip.SetTip(front, "Drawn last in its layer (over the others)");
                front.Click += (_, _) => Reorder(item, true);
                order.Children.Add(back);
                order.Children.Add(front);
                stack.Children.Add(order);
                break;
            }
            case RoomItemKind.Door:
                DoorCard(stack, item, shape.Doors[item.Layer][item.Index]);
                break;
            case RoomItemKind.Torch:
            {
                bool lit = (shape.Torches[item.Index] & 0x8000) != 0;
                var box = new CheckBox { Content = "Lit from the start", IsChecked = lit };
                box.IsCheckedChanged += (_, _) => RoomChange(s =>
                {
                    s.Shape.Torches[item.Index] = (ushort)(s.Shape.Torches[item.Index] & 0x7fff | (box.IsChecked == true ? 0x8000 : 0));
                    return true;
                });
                stack.Children.Add(box);
                break;
            }
            case RoomItemKind.Block:
                Label("Link pushes it (into a pit: it falls to the room under)");
                break;
        }
        return new Border { Classes = { "card" }, Child = stack };
    }

    // ---------------------------------------------------------------- the mouse

    private RoomItem ItemAt(PixelPoint c, RoomItem after = null)
    {
        int px = c.X * 8 + 4, py = c.Y * 8 + 4;
        var under = _items.Where(i => Choosable(i) && i.Contains(px, py)).OrderBy(i => i.W * i.H).ThenByDescending(i => i.Kind).ThenByDescending(i => i.Layer * 1000 + i.Index).ToList();
        if (under.Count == 0) return null;
        if (after == null) return under[0];
        int k = under.IndexOf(after);
        return under[(k + 1) % under.Count];
    }

    private void RoomPressed(PixelPoint c, bool right)
    {
        _roomCell = c;
        if (right)
        {
            // the next thing under the mouse (things on top of each other)
            _chosenItem = ItemAt(c, _chosenItem);
            ShowRoomBoxes();
            BuildRoomPanel();
            return;
        }
        if (_tool == PaintTool.Pencil && _templateBrush != null)
        {
            PutTemplate(c);
            return;
        }
        if (_tool == PaintTool.Pencil && _doorBrush)
        {
            PutDoor(c);
            return;
        }
        if (_tool == PaintTool.Pencil && _brushPiece != null)
        {
            PutPiece(c);
            return;
        }
        var hit = _chosenItem != null && Choosable(_chosenItem) && _chosenItem.Contains(c.X * 8 + 4, c.Y * 8 + 4) ? _chosenItem : ItemAt(c);
        _chosenItem = hit;
        _roomDragFrom = c;
        _roomDragging = hit != null;
        ShowRoomBoxes();
        BuildRoomPanel();
    }

    private void RoomDragged(PixelPoint c)
    {
        if (!_roomDragging || _chosenItem is not { } it || _roomDragFrom is not { } from) return;
        int dx = (c.X - from.X) * 8, dy = (c.Y - from.Y) * 8;
        if (it.Kind == RoomItemKind.Door)
        {
            ShowDoorPlaces(c, _ro.Get(_open.Id).Doors[it.Layer][it.Index].Type);
            return;
        }
        _map.Boxes = _items.Where(Visible).Select(i => i == it ? new PixelGrid.Box(i.X + dx, i.Y + dy, i.W, i.H, kChosenColor, true) : new PixelGrid.Box(i.X, i.Y, i.W, i.H, ItemColor(i))).ToList();
    }

    private void RoomReleased(PixelPoint c)
    {
        if (!_roomDragging) return;
        _roomDragging = false;
        if (_chosenItem is not { } it || _roomDragFrom is not { } from || from == c) { _map.Floating = null; ShowRoomBoxes(); return; }
        _roomCell = c;
        if (it.Kind == RoomItemKind.Door)
        {
            var (side, pos) = NearestDoorPlace(c.X * 8 + 4, c.Y * 8 + 4);
            var d = _ro.Get(_open.Id).Doors[it.Layer][it.Index];
            SetDoor(it, side, pos, d.Type);
        }
        else
            MoveBy(it, c.X - from.X, c.Y - from.Y);
    }

    private static (int Side, int Pos) NearestDoorPlace(int px, int py)
    {
        int best = int.MaxValue, bs = 0, bp = 0;
        for (int s = 0; s < 4; s++)
            for (int p = 0; p < 12; p++)
            {
                var (x, y, w, h) = RoomLook.DoorFrame(s, p);
                int dx = x + w / 2 - px, dy = y + h / 2 - py, dist = dx * dx + dy * dy;
                if (dist < best) { best = dist; bs = s; bp = p; }
            }
        return (bs, bp);
    }

    /// <summary>Arrows: the thing chosen moved by a tile (a door to the next place); with Shift, a stretchable object's size.</summary>
    private bool RoomKey(Avalonia.Input.Key key, bool shift)
    {
        if (!InRoomObjects || _chosenItem is not { } it) return false;
        int dx = key switch { Avalonia.Input.Key.Left => -1, Avalonia.Input.Key.Right => 1, _ => 0 };
        int dy = key switch { Avalonia.Input.Key.Up => -1, Avalonia.Input.Key.Down => 1, _ => 0 };
        if (dx == 0 && dy == 0) return false;
        var shape = _ro.Get(_open.Id);
        if (shift)
        {
            if (it.Kind != RoomItemKind.Object) return true;
            var o = shape.Objects[it.Layer][it.Index];
            if (RoomObjectBytes.Family(o) == 1)
                Resize(it, Math.Clamp(RoomObjectBytes.SizeX(o) + dx, 0, 3), Math.Clamp(RoomObjectBytes.SizeY(o) + dy, 0, 3));
            return true;
        }
        if (it.Kind == RoomItemKind.Door)
        {
            var d = shape.Doors[it.Layer][it.Index];
            int step = (int)d.Side < 2 ? dx : dy;
            if (step != 0) SetDoor(it, (int)d.Side & 3, Math.Clamp(d.Position + step, 0, 11), d.Type);
            return true;
        }
        MoveBy(it, dx, dy);
        return true;
    }

    // ---------------------------------------------------------------- changes

    /// <summary>
    /// The room's objects with what each chest holds and each pot hides, so a change keeps them with their object
    /// (the game gives the n-th chest object the room's n-th content, and a pot what is listed at its place).
    /// </summary>
    private sealed class Ent
    {
        public RoomObject O;
        public RmChest Chest;
        public RmSecret Pot;
    }

    private sealed class Work
    {
        public RoomShape Shape;
        public List<Ent>[] Layers;
        public List<RmChest> ExtraChests;   // contents past the room's chests (kept at the end)
        public List<RmSecret> Loose;        // secrets at no pot's place (kept as they are)
    }

    private Work ReadWork(int room)
    {
        var shape = _ro.Get(room);
        var chests = _rm.ChestsOf(room);
        var secrets = _rm.Secrets(room).ToList();
        var w = new Work { Shape = shape, Layers = new List<Ent>[3] };
        int k = 0;
        for (int l = 0; l < 3; l++)
        {
            w.Layers[l] = new();
            foreach (var o in shape.Objects[l])
            {
                var e = new Ent { O = o };
                if (RoomObjectBytes.IsChest(o)) e.Chest = k < chests.Count ? chests[k++] : null;
                else if (RoomObjectBytes.IsPot(o))
                {
                    int place = RoomObjectBytes.PotPlace(o, l);
                    e.Pot = secrets.FirstOrDefault(s => s.Position == place);
                    if (e.Pot != null) secrets.Remove(e.Pot);
                }
                w.Layers[l].Add(e);
            }
        }
        w.ExtraChests = chests.Skip(k).ToList();
        w.Loose = secrets;
        return w;
    }

    /// <summary>A change of the room open (on its objects with their contents): kept if allowed, undoable, the room drawn again.</summary>
    private async void RoomChange(Func<Work, bool> change, string what = null, int alsoRoom = -1, Action alsoDo = null)
    {
        // a click made while the room is drawn again waits its turn (never dropped)
        await _gate.WaitAsync();
        try { await RoomChangeNow(change, what, alsoRoom, alsoDo); }
        finally
        {
            _gate.Release();
            // (a change refused: the editor's picture of it goes too)
            if (_stretchTo != null || _map.Floating != null && !_lifting) EndPreview();
        }
    }

    // (alsoRoom, alsoDo: another room changed in the same step - a door's other face)
    private async Task RoomChangeNow(Func<Work, bool> change, string what = null, int alsoRoom = -1, Action alsoDo = null)
    {
        if (!InRoomObjects) return;
        int room = _open.Id;
        var w = ReadWork(room);
        var before = Begin(what ?? "Change " + _open.Name, alsoRoom >= 0 && alsoRoom != room ? new[] { $"ro:{room}", $"rm:{room}", $"ro:{alsoRoom}" } : new[] { $"ro:{room}", $"rm:{room}" }, session: false);
        if (!change(w)) return;
        // the work into the shape, the chests' contents and the pots' secrets
        var chests = new List<RmChest>();
        var secrets = new List<RmSecret>(w.Loose);
        for (int l = 0; l < 3; l++)
        {
            w.Shape.Objects[l].Clear();
            foreach (var e in w.Layers[l])
            {
                w.Shape.Objects[l].Add(e.O);
                if (RoomObjectBytes.IsChest(e.O))
                    chests.Add((e.Chest ?? new RmChest(room, false, (int)ReceiptId.FiveRupees)) with { Room = room, Big = RoomObjectBytes.IsBigChest(e.O) });
                if (RoomObjectBytes.IsPot(e.O) && e.Pot != null)
                    secrets.Add(e.Pot with { Position = RoomObjectBytes.PotPlace(e.O, l) });
            }
        }
        chests.AddRange(w.ExtraChests);
        // (more stairs, star switches or doors than the game's tables hold: it loads the room to count them)
        var had = _ro.Get(room);
        if (Enumerable.Range(0, 3).Any(l => w.Shape.Objects[l].Count > had.Objects[l].Count || w.Shape.Doors[l].Count > had.Doors[l].Count)
            && await GameEngine.RoomTablesFull(room, _props.Header(room), w.Shape) is { } full)
        {
            _state.Text = full;
            return;
        }
        if (w.Shape.Objects.Sum(l => l.Count(RoomObjectBytes.IsChest)) > kMaxChests)
        {
            _state.Text = $"A room of the game has {kMaxChests} chests at most (the save file remembers {kMaxChests}).";
            return;
        }
        if (w.Shape.Blocks.Count + w.Shape.Torches.Count > kMaxBlocksAndTorches)
        {
            _state.Text = $"A room has {kMaxBlocksAndTorches} blocks and torches at most (the game's slots).";
            return;
        }
        if (!_ro.Set(room, w.Shape))
        {
            _state.Text = "The game's table of blocks or torches is full: delete one (any room's) to free a place.";
            return;
        }
        if (!chests.SequenceEqual(_rm.ChestsOf(room))) _rm.SetChests(room, chests);
        if (!secrets.SequenceEqual(_rm.Secrets(room))) _rm.SetSecrets(room, secrets);
        alsoDo?.Invoke();
        End(before);
        await RoomChanged();
    }

    /// <summary>The room open drawn again by the game with its changes (the view kept where it is), its frames and events.</summary>
    private async Task RoomChanged()
    {
        var n = _open;
        _roomDrawing++;
        try
        {
            var offset = _mapScroll.Offset;
            var mp = await GameEngine.Room(n.Id, _props.Header(n.Id), _ro.Get(n.Id));
            _drawn[(n.Kind, n.Id)] = mp;
            if (_open != n) return;
            _openPicture = mp;
            if (_layerHidden.Any(h => h)) await RefreshRoomView(); else { _roomView = null; ShowRoomPicture(); }
            // the game's picture now: the editor's own one of the change goes
            _stretchTo = null;
            if (!_lifting) _map.Floating = null;
            _mapScroll.Offset = offset;
            await RefreshItems();
            ShowLayers();
            await LoadEvents(n);
        }
        finally { _roomDrawing--; }
        if (_open != n) return;
        BuildPalette();
        BuildRoomPanel();
        if (_tab == SideTab.Map) BuildMapPanel();
        ShowEdges();
        UpdateButtons();
    }

    private static int Clamp(int v, int max) => Math.Clamp(v, 0, max);

    private void PutPiece(PixelPoint c)
    {
        var p = _brushPiece;
        int layer = Math.Max(_roomLayer, 0);
        // the picture's top left where the mouse is: the object's place is its picture's place less its offset
        int x = c.X - p.X0, y = c.Y - p.Y0;
        FloatPut(p, Clamp(x, RoomObjectBytes.MaxX(p.Family)), Clamp(y, 63));
        RoomChange(w =>
        {
            var o = RoomObjectBytes.Make(p.Family, p.Id, Clamp(x, RoomObjectBytes.MaxX(p.Family)), Clamp(y, 63), p.Sx, p.Sy);
            w.Layers[layer].Add(new Ent { O = o });
            _chosenItem = new RoomItem(RoomItemKind.Object, layer, w.Layers[layer].Count - 1, 0, 0, 0, 0, p.Name);
            return true;
        });
    }

    private void MoveBy(RoomItem it, int dx, int dy)
    {
        if (dx == 0 && dy == 0) return;
        RoomChange(w =>
        {
            switch (it.Kind)
            {
                case RoomItemKind.Object:
                {
                    var e = w.Layers[it.Layer][it.Index];
                    e.O = RoomObjectBytes.At(e.O, Clamp(e.O.X + dx, RoomObjectBytes.MaxX(RoomObjectBytes.Family(e.O))), Clamp(e.O.Y + dy, 63));
                    return true;
                }
                case RoomItemKind.Block:
                    w.Shape.Blocks[it.Index] = MovedPlace(w.Shape.Blocks[it.Index], dx, dy);
                    return true;
                case RoomItemKind.Torch:
                    w.Shape.Torches[it.Index] = MovedPlace(w.Shape.Torches[it.Index], dx, dy);
                    return true;
            }
            return false;
        });
    }

    // a tilemap place (y * 64 + x) * 2 with its flags, moved by whole tiles (a block or torch is 2 x 2 tiles)
    private static ushort MovedPlace(ushort t, int dx, int dy)
    {
        int tile = (t & 0x3fff) / 2, x = Math.Clamp(tile % 64 + dx, 0, 62), y = Math.Clamp(tile / 64 + dy, 0, 62);
        return (ushort)(t & 0xc000 | (y * 64 + x) * 2);
    }

    private void Resize(RoomItem it, int sx, int sy) => RoomChange(w =>
    {
        var e = w.Layers[it.Layer][it.Index];
        if (RoomObjectBytes.SizeX(e.O) == sx && RoomObjectBytes.SizeY(e.O) == sy) return false;
        e.O = RoomObjectBytes.Sized(e.O, sx, sy);
        return true;
    });

    private void MoveToLayer(RoomItem it, int layer) => RoomChange(w =>
    {
        var e = w.Layers[it.Layer][it.Index];
        w.Layers[it.Layer].RemoveAt(it.Index);
        w.Layers[layer].Add(e);
        _chosenItem = it with { Layer = layer, Index = w.Layers[layer].Count - 1 };
        if (_roomLayer >= 0) _roomLayer = layer;
        return true;
    });

    private void Reorder(RoomItem it, bool front) => RoomChange(w =>
    {
        var l = w.Layers[it.Layer];
        var e = l[it.Index];
        l.RemoveAt(it.Index);
        if (front) l.Add(e); else l.Insert(0, e);
        _chosenItem = it with { Index = front ? l.Count - 1 : 0 };
        return true;
    });

    private void SetDoor(RoomItem it, int side, int pos, byte type)
    {
        // A door between two rooms has a face in each: the game counts a key's (or the big key's) door open when the
        // face beyond is an ordinary door, so its type goes to both faces (as in the game's own rooms).
        var shape = _ro.Get(_open.Id);
        var old = it.Layer < shape.Doors.Length && it.Index < shape.Doors[it.Layer].Count ? shape.Doors[it.Layer][it.Index] : default;
        int twinRoom = -1;
        Action twin = null;
        if (old.Type != type && ((old.Lo & 3) == (side & 3) && old.Position == pos) && (IsPairedDoor(type) || IsPairedDoor(old.Type)))
        {
            int to = GridStep(_open.Id, side & 3);
            if (to >= 0 && _ro.Has(to))
            {
                var ts = _ro.Get(to);
                int tside = (side & 3) ^ 1, tpos = pos < 6 ? pos + 6 : pos - 6;
                for (int l = 0; l < ts.Doors.Length && twin == null; l++)
                    for (int i = 0; i < ts.Doors[l].Count; i++)
                    {
                        var td = ts.Doors[l][i];
                        if ((td.Lo & 3) != tside || td.Position != tpos || td.Type == type || IsExitType(td.Type)) continue;
                        // (the face beyond follows: a paired door now, or ordinary again when it was the same one)
                        if (!IsPairedDoor(type) && td.Type != old.Type) break;
                        int ll = l, ii = i;
                        byte nt = IsPairedDoor(type) ? type : (byte)RoomDoorType.Normal;
                        twinRoom = to;
                        twin = () =>
                        {
                            var s2 = _ro.Get(to);
                            s2.Doors[ll][ii] = new RoomDoor(s2.Doors[ll][ii].Lo, nt);
                            _ro.Set(to, s2);
                            _drawn.Remove((MapKind.Room, to));
                            _thumbs.Remove((MapKind.Room, to));
                        };
                        break;
                    }
            }
        }
        RoomChange(w =>
        {
            var d = w.Shape.Doors[it.Layer][it.Index];
            var now = new RoomDoor((byte)(d.Lo & 0x0c | side & 3 | (pos & 15) << 4), type);
            if (now == d) return false;
            w.Shape.Doors[it.Layer][it.Index] = now;
            return true;
        }, twin != null ? $"{_open.Name}: a door and its face in {MapCatalog.Title(twinRoom)}" : null, twinRoom, twin);
    }

    /// <summary>The door types whose two faces go together (a small key's, the big key's).</summary>
    private static bool IsPairedDoor(int type) => type is (int)RoomDoorType.SmallKey or (int)RoomDoorType.BigKey;

    private void AddDoor() => RoomChange(w =>
    {
        // into the layer that has the room's door list (the game's rooms: the last one)
        int l = w.Shape.Doors[0].Count > 0 ? 0 : w.Shape.Doors[1].Count > 0 ? 1 : 2;
        w.Shape.Doors[l].Add(new RoomDoor(Facing.Up, 1, RoomDoorType.Normal));
        _chosenItem = new RoomItem(RoomItemKind.Door, l, w.Shape.Doors[l].Count - 1, 0, 0, 0, 0, "Door");
        return true;
    });

    private void AddBlockOrTorch(bool torch, PixelPoint at) => RoomChange(w =>
    {
        ushort place = (ushort)((Math.Clamp(at.Y, 0, 62) * 64 + Math.Clamp(at.X, 0, 62)) * 2);
        var list = torch ? w.Shape.Torches : w.Shape.Blocks;
        list.Add(place);
        _chosenItem = new RoomItem(torch ? RoomItemKind.Torch : RoomItemKind.Block, 0, list.Count - 1, 0, 0, 0, 0, torch ? "Torch" : "Pushable block");
        return true;
    });

    private void DeleteRoomItem()
    {
        if (_chosenItem is not { } it) return;
        _chosenItem = null;
        RoomChange(w =>
        {
            switch (it.Kind)
            {
                case RoomItemKind.Object: w.Layers[it.Layer].RemoveAt(it.Index); break;   // a chest's content and a pot's secret go with it
                case RoomItemKind.Door: w.Shape.Doors[it.Layer].RemoveAt(it.Index); break;
                case RoomItemKind.Block: w.Shape.Blocks.RemoveAt(it.Index); break;
                case RoomItemKind.Torch: w.Shape.Torches.RemoveAt(it.Index); break;
            }
            return true;
        });
    }

    // ---- the self test's hands
    internal RoomObjects RoomModel => _ro;
    internal IReadOnlyList<RoomItem> RoomItems => _items;
    internal IReadOnlyList<RoomPiece> RoomPieces => _pieces;
    internal Task<string> TestRoomOverflow(int room) => GameEngine.RoomTablesFull(room, _props.Header(room), _ro.Get(room));
    internal RoomItem ChosenRoomItem { get => _chosenItem; set => _chosenItem = value; }
    internal bool RoomBusy => _roomDrawing > 0 || _gate.CurrentCount == 0;
    internal void TestScrollPalette(double y) => _paletteScroll.Offset = new Vector(0, y);
    /// <summary>A thing of the room still in its shape (a step undone may have taken it away).</summary>
    private bool RoomItemThere(RoomItem it)
    {
        if (_open == null || !_ro.Has(_open.Id)) return false;
        var shape = _ro.Get(_open.Id);
        return it.Kind switch
        {
            RoomItemKind.Object => it.Layer < shape.Objects.Length && it.Index < shape.Objects[it.Layer].Count,
            RoomItemKind.Door => it.Layer < shape.Doors.Length && it.Index < shape.Doors[it.Layer].Count,
            RoomItemKind.Block => it.Index < shape.Blocks.Count,
            RoomItemKind.Torch => it.Index < shape.Torches.Count,
            _ => false,
        };
    }

    internal void TestPiece(RoomPiece p) { _brushPiece = p; _placing = null; SetTool(PaintTool.Pencil); }
    internal void TestPut(RoomPiece p, PixelPoint c, int layer) { _brushPiece = p; _roomLayer = layer; PutPiece(c); }
    internal void TestMove(RoomItem it, int dx, int dy) => MoveBy(it, dx, dy);
    internal void TestResize(RoomItem it, int sx, int sy) => Resize(it, sx, sy);
    internal void TestToLayer(RoomItem it, int layer) => MoveToLayer(it, layer);
    internal void TestDelete(RoomItem it) { _chosenItem = it; DeleteRoomItem(); }
    internal void TestDoor(RoomItem it, int side, int pos, byte type) => SetDoor(it, side, pos, type);
    internal void TestAddDoor() => AddDoor();
    internal void TestAddBlockOrTorch(bool torch, PixelPoint at) => AddBlockOrTorch(torch, at);
}

internal static class VisualExtensions
{
    public static IEnumerable<T> GetVisualDescendantsOf<T>(this Control c) where T : Control =>
        Avalonia.VisualTree.VisualExtensions.GetVisualDescendants(c).OfType<T>();
}
