using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// A room's doors without numbers: the Door brush puts one where the mouse is, snapped to the nearest of the game's 12
/// places of the nearest wall (all of them lit while the mouse moves, the door drawn there at once); a door dragged
/// snaps the same way; "leads to" the room beyond the wall; its type chosen in pictures (each drawn by the game in
/// this room's look and wall).
/// </summary>
public sealed partial class MainWindow
{
    private bool _doorBrush;
    private readonly Dictionary<(int Room, int Type, int Side, int Pos), (Picture Pic, int X0, int Y0)> _doorPics = new();
    private readonly HashSet<(int, int, int, int)> _doorPicsLoading = new();

    /// <summary>The Door brush chosen: a click on a wall puts a door there.</summary>
    private void ChooseDoorBrush()
    {
        _doorBrush = true;
        _brushPiece = null;
        _templateBrush = null;
        _placing = null;
        SetTool(PaintTool.Pencil);
        _state.Text = "Door: click near a wall - it goes to the nearest of the game's places there.";
    }

    /// <summary>A door's picture as the game draws it (null till drawn: asked for, the map shown again when known).</summary>
    private (Picture Pic, int X0, int Y0)? DoorPicture(int type, int side, int pos)
    {
        if (!InRoomObjects) return null;
        var key = (_open.Id, type, side, pos);
        if (_doorPics.TryGetValue(key, out var known)) return known.Pic == null ? null : known;
        if (_doorPicsLoading.Add(key)) _ = LoadDoorPictures(new[] { key });
        return null;
    }

    private async Task LoadDoorPictures(IEnumerable<(int Room, int Type, int Side, int Pos)> keys)
    {
        var list = keys.ToList();
        var pics = await GameEngine.Run(() => list.Select(k =>
        {
            var p = Game.Graphics.Door(k.Room, k.Type, k.Side, k.Pos);
            return p.IsEmpty ? ((Picture)null, 0, 0) : (Pic(p.Rgba, p.W * 8, p.H * 8), p.X0, p.Y0);
        }).ToList());
        for (int i = 0; i < list.Count; i++) { _doorPics[list[i]] = pics[i]; _doorPicsLoading.Remove(list[i]); }
        // the Door brush over the map: its door drawn now
        if (InRoomObjects && _doorBrush && _tool == PaintTool.Pencil && _routed == '\0' && _hoverCell is { } hc) ShowDoorPlaces(hc, (int)RoomDoorType.Normal);
        if (_tab == SideTab.Edit && _chosenItem is { Kind: RoomItemKind.Door }) BuildEditPanel();
    }

    /// <summary>
    /// The nearest wall's places lit, the one the mouse is nearest chosen, the door drawn there at once, where it
    /// leads said (the Door brush over the map, or a door dragged).
    /// </summary>
    private (int Side, int Pos) ShowDoorPlaces(PixelPoint c, int type)
    {
        var (side, pos) = NearestDoorPlace(c.X * 8 + 4, c.Y * 8 + 4);
        var boxes = new List<PixelGrid.Box>();
        for (int p = 0; p < 12; p++)
        {
            var (x, y, w, h) = RoomLook.DoorFrame(side, p);
            if (p != pos) boxes.Add(new PixelGrid.Box(x, y, w, h, kDoorColor));
        }
        var (fx, fy, fw, fh) = RoomLook.DoorFrame(side, pos);
        boxes.Add(new PixelGrid.Box(fx, fy, fw, fh, kChosenColor, true));
        _map.Boxes = boxes;
        _map.Handles = null;
        if (DoorPicture(type, side, pos) is { } dp)
        {
            int t = RoomLook.DoorPlaces[side][pos] / 2;
            _map.Floating = Bitmaps.From(dp.Pic);
            _map.FloatingRect = new Rect((t % 64 + dp.X0) * 8, (t / 64 + dp.Y0) * 8, dp.Pic.Width, dp.Pic.Height);
            _map.LiftOffset = default;
        }
        else _map.Floating = null;
        _state.Text = $"{RoomLook.Sides[side]}, place {pos + 1} of 12 · leads to: {LeadsTo(side, pos).Text}";
        return (side, pos);
    }

    /// <summary>Where a door at a place leads: the room beyond the room's outer wall (the game's grid), or the room's other half.</summary>
    private (string Text, int Room) LeadsTo(int side, int pos) => LeadsTo(_open.Id, side, pos);

    private (string Text, int Room) LeadsTo(int id, int side, int pos)
    {
        if (!IsOuterPlace(side, pos)) return ("the other half of this room", -1);
        int to = GridStep(id, side);
        if (to < 0 || !_ro.Has(to))
            return (id >= MapCatalog.RoomCount ? "nothing yet (no room there: make one on the floor plan)" : "nothing (the edge of the game's map)", -1);
        return (MapCatalog.Title(to), to);
    }

    /// <summary>A door's place on the room's outer wall (it leads to the room beyond), not between its halves.</summary>
    private static bool IsOuterPlace(int side, int pos)
    {
        var (x, y, w, h) = RoomLook.DoorFrame(side, pos);
        return side switch { 0 => y < 256, 1 => y >= 256, 2 => x < 256, _ => x >= 256 };
    }

    /// <summary>The door types that lead out to the world (an entrance's way out), not to the room beyond.</summary>
    private static bool IsExitType(int type) => type is 0x06 or 0x08 or 0x0a or 0x0c or 0x0e or 0x10 or 0x12;

    /// <summary>The Door brush's click: a door put at the nearest place, chosen, the arrow back.</summary>
    private void PutDoor(PixelPoint c)
    {
        var (side, pos) = NearestDoorPlace(c.X * 8 + 4, c.Y * 8 + 4);
        _doorBrush = false;
        SetTool(PaintTool.Select);
        ShowTab(SideTab.Edit);
        RoomChange(w =>
        {
            // into the layer that has the room's door list (the game's rooms: the last one)
            int l = w.Shape.Doors[0].Count > 0 ? 0 : w.Shape.Doors[1].Count > 0 ? 1 : 2;
            w.Shape.Doors[l].Add(new RoomDoor((byte)(side | pos << 4), (byte)RoomDoorType.Normal));
            _chosenItem = new RoomItem(RoomItemKind.Door, l, w.Shape.Doors[l].Count - 1, 0, 0, 0, 0, "Door");
            _selItems.Clear();
            return true;
        });
    }

    /// <summary>A door's card: its wall and place in words, where it leads (and a way there), its type in pictures.</summary>
    private void DoorCard(StackPanel stack, RoomItem item, RoomDoor d)
    {
        int side = (int)d.Side & 3, pos = Math.Min(d.Position, 11);
        stack.Children.Add(new TextBlock { Text = $"{RoomLook.Sides[side]}, place {pos + 1} of 12 · drag it along the walls", Classes = { "muted" }, FontSize = 12.5, TextWrapping = TextWrapping.Wrap });
        var (text, to) = IsExitType(d.Type) ? ("the world outside (the way out)", -1) : LeadsTo(side, pos);
        var leads = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        leads.Children.Add(new TextBlock { Text = "Leads to", Classes = { "muted" }, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center });
        leads.Children.Add(new TextBlock { Text = text, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap, MaxWidth = 160, VerticalAlignment = VerticalAlignment.Center });
        stack.Children.Add(leads);
        if (to >= 0)
        {
            var go = new Button { Content = "Go there →", FontSize = 12.5 };
            go.Click += (_, _) => { if (Find(Maps, MapKind.Room, to) is { } node) Select(node); };
            stack.Children.Add(go);
        }
        stack.Children.Add(new TextBlock { Text = "Type", Classes = { "muted" }, FontSize = 12 });
        var grid = new WrapPanel();
        var missing = new List<(int, int, int, int)>();
        foreach (var (type, name) in RoomLook.DoorTypes)
        {
            var key = (_open.Id, type, side, 1);
            Control pic;
            if (_doorPics.TryGetValue(key, out var dp) && dp.Pic != null)
                pic = new Image { Source = Bitmaps.From(dp.Pic), Width = Math.Min(48, dp.Pic.Width * 1.5), Height = Math.Min(48, dp.Pic.Height * 1.5), Stretch = Stretch.Uniform };
            else
            {
                if (!_doorPics.ContainsKey(key) && _doorPicsLoading.Add(key)) missing.Add(key);
                // (drawn nothing in a wall: an invisible way, a shutter open... its sign)
                pic = _doorPics.ContainsKey(key) ? Ui.Badge(Ui.Door, Ui.KindEntrance, 30)
                    : new TextBlock { Text = "…", Foreground = Ui.Muted, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            }
            bool on = type == d.Type;
            var b = new Button
            {
                Width = 56, Height = 56, Padding = new Thickness(2), Margin = new Thickness(0, 0, 4, 4), Content = pic,
                Background = new SolidColorBrush(Color.Parse(on ? "#4a3340" : "#2a1d25")),
                BorderBrush = new SolidColorBrush(on ? kChosenColor : Color.Parse("#00000000")), BorderThickness = new Thickness(2),
            };
            ToolTip.SetTip(b, name);
            int t = type;
            b.Click += (_, _) => SetDoor(item, side, d.Position, (byte)t);
            grid.Children.Add(b);
        }
        stack.Children.Add(new TextBlock { Text = RoomLook.DoorTypeName(d.Type), FontSize = 12.5 });
        stack.Children.Add(grid);
        if (missing.Count > 0) _ = LoadDoorPictures(missing);
    }

    // ---- the self test's hands
    internal void TestDoorBrush() => ChooseDoorBrush();
    internal string StateText => _state.Text ?? "";
    internal int OpenId => _open?.Id ?? -1;
    internal int TestPieceSearch(string find) => _pieces.Count(p => PieceMatches(p, find));
    internal bool DoorBrushOn => _doorBrush;
    internal string TestLeadsTo(int side, int pos) => LeadsTo(side, pos).Text;
    internal int DoorPicturesKnown => _doorPics.Count(p => p.Value.Pic != null);
}
