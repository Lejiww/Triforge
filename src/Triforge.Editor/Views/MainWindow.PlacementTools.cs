using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private readonly Border _pinnedEvents = new() { IsVisible = false, Margin = new Thickness(10, 0) };
    private bool _compactPalette;
    private readonly Grid _roomShortcuts = new() { IsVisible = false, Margin = new Thickness(9, 4, 9, 3),
        ColumnSpacing = 4, ColumnDefinitions = new ColumnDefinitions("*,*,*") };

    private Control SetupRoomShortcuts()
    {
        foreach (var (label, anchor) in new[] { ("Doors", "DoorsAndEntrances"), ("Objects", "DungeonKit"), ("Pieces", "RoomLayers") })
        {
            var jump = new Button { Name = "JumpTo" + label, Content = label, FontSize = 12, Padding = new Thickness(4, 5),
                HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
            jump.Click += (_, _) => JumpToRoomSection(anchor);
            Grid.SetColumn(jump, _roomShortcuts.Children.Count);
            _roomShortcuts.Children.Add(jump);
        }
        return _roomShortcuts;
    }

    private void JumpToRoomSection(string anchor)
    {
        if (!string.IsNullOrEmpty(_search.Text))
        {
            // TextChanged rebuilds the palette on the dispatcher. Scroll the new content, not the filtered list.
            var map = _open;
            _search.Text = "";
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                if (_open == map && !EventsOn && string.IsNullOrEmpty(_search.Text)) JumpToRoomSection(anchor);
            }, Avalonia.Threading.DispatcherPriority.Background);
            return;
        }
        _paletteScroll.UpdateLayout();
        var section = _paletteHost.Children.FirstOrDefault(child => child.Name == anchor || child is ScrollViewer sc && sc.Content is Control control && control.Name==anchor);
        if (section == null && anchor == "RoomLayers")
            section = _paletteHost.Children.FirstOrDefault(child => child.Tag is string kind && RoomLook.Kinds.Contains(kind));
        _paletteScroll.Offset = StampAssetPalette?new Vector(section?.Bounds.Left??0,0):new Vector(0, section?.Bounds.Top ?? 0);
    }

    private void BeginTravelPlacement()
    {
        if (_bookBroken || !CanEditEvents) return;
        if (!EventsOn) SetLayer(EditLayer.Events);
        SelectEventCatalog(false, false);
        BeginEventPlacement(Array.FindIndex(QuickEvents, p => p.Kind == "door") + 1);
    }

    private void BeginRewardPlacement()
    {
        if (_bookBroken || !CanEditEvents) return;
        if (!EventsOn) SetLayer(EditLayer.Events);
        BeginKitPlacement(new PlaceBrush(PlaceKind.RewardChest, 0, "Treasure chest"));
    }

    private void ShowDoorTools()
    {
        _search.Text = "";
        SetLayer(EditLayer.Lower);
        _paletteScroll.Offset = default;
        _state.Text = "Drag a door onto a wall, or put an entrance piece on the chosen layer.";
    }

    private Avalonia.Media.Imaging.WriteableBitmap _dragArt;
    private void ShowDropPreview(PlaceBrush brush, PixelPoint at, bool allowed)
    {
        if (_dragPreviewCell == at) return;
        if (_dragPreviewCell == null) _beforeDragStatus = _state.Text;
        _dragPreviewCell = at;
        if (brush.Kind == PlaceKind.WallDoor && allowed)
        {
            ShowDoorPlaces(at, brush.Value);
            return;
        }
        int unit = _map.CellSize;
        var cell = EventCell(at);
        var bounds = (X: cell.X * 16, Y: cell.Y * 16, W: 16, H: 16);
        if (brush.Piece is { } p)
            bounds = ((Clamp(at.X - p.X0, RoomObjectBytes.MaxX(p.Family)) + p.X0) * unit,
                (Clamp(at.Y - p.Y0, 63) + p.Y0) * unit, p.W * unit, p.H * unit);
        else if (brush.Kind == PlaceKind.WallDoor)
        {
            var (side, pos) = NearestDoorPlace(at.X * 8 + 4, at.Y * 8 + 4);
            bounds = RoomLook.DoorFrame(side, pos);
        }
        else if (brush.Kind is PlaceKind.Block or PlaceKind.Torch)
            bounds = (Clamp(at.X, 62) * unit, Clamp(at.Y, 62) * unit, 16, 16);
        else if (brush.Kind is PlaceKind.Chest or PlaceKind.Pot)
            bounds = (at.X * unit, at.Y * unit, 16, 16);
        _map.Floating = null;
        if (allowed && brush.Piece is { } picture)
        {
            _dragArt ??= Bitmaps.From(Pic(picture.Rgba, picture.W * 8, picture.H * 8));
            _map.Floating = _dragArt;
            _map.FloatingRect = new Rect(bounds.X, bounds.Y, bounds.W, bounds.H);
            _map.LiftOffset = default;
        }
        _map.Boxes = [new PixelGrid.Box(bounds.X, bounds.Y, bounds.W, bounds.H,
            allowed ? kChosenColor : Color.Parse("#f27570"), true)];
        _state.Text = allowed ? $"Place {brush.Name} · {bounds.X / unit}, {bounds.Y / unit}"
            : brush.Kind == PlaceKind.WallDoor ? "This slot already has a door. Right-click it to edit."
            : brush.Piece is { } piece ? $"Move {piece.Name} inside the room so the whole piece fits."
            : "Choose an empty tile.";
    }

    private void ClearDropPreview()
    {
        if (_dragPreviewCell == null) return;
        _dragPreviewCell = null;
        _map.Floating = null;
        _dragArt?.Dispose();
        _dragArt = null;
        _state.Text = _beforeDragStatus;
        ShowRoomBoxes();
    }

    private Button PlacementButton(string name, string label, Control icon, PlaceBrush brush, string help, Action click)
    {
        var button = new Button
        {
            Name = name, Tag = brush, Padding = new Thickness(2, 5), MinHeight = 46,
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center,
            Content = new StackPanel { Spacing = 3, Children =
            {
                new Border { Child = icon, HorizontalAlignment = HorizontalAlignment.Center },
                new TextBlock { Text = label, FontSize = 11.5, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap }
            } }
        };
        AutomationProperties.SetName(button, brush.Name);
        ToolTip.SetTip(button, help);
        button.Click += (_, _) => click();
        StartPlacementDrag(button, brush);
        return button;
    }

    private static readonly (RoomDoorType Type, string Label)[] WallTools =
    [
        (RoomDoorType.Normal, "Doorway"), (RoomDoorType.SmallKey, "Small key"),
        (RoomDoorType.Shutters, "Shutters"), (RoomDoorType.Bombable, "Cracked")
    ];

    // These are room objects. They use the active layer and do not add a door or a transfer.
    private static bool DoorPiece(RoomPiece piece) => (piece.Family, piece.Id) is
        (1, 0xc4) or (3, 0x14 or 0x18 or 0x60 or 0x61 or 0x74)
        || piece.Name.Contains("entrance", StringComparison.OrdinalIgnoreCase)
        || piece.Name.Contains("door", StringComparison.OrdinalIgnoreCase);

    private void AddDoorPalette(string find)
    {
        bool all = Matches("Doors & entrances", find);
        var doors = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*,*,*"), ColumnSpacing = 4 };
        var pieces = new WrapPanel { ItemSpacing = 3, LineSpacing = 3 };
        foreach (var (type, label) in WallTools)
        {
            string title = RoomLook.DoorTypeName((int)type);
            if (!all && !Matches($"{label} {title} wall door", find)) continue;
            var brush = new PlaceBrush(PlaceKind.WallDoor, (int)type, title);
            var thumbnail = new Border { Width = 38, Height = 25, Child = Ui.Icon(Ui.Door, 21, Ui.Gold) };
            var button = PlacementButton("WallDoor_" + type, label, thumbnail, brush,
                title + ". Drag to a wall or click, then place. Select the door for more types.", () => ChooseDoorBrush((int)type));
            Grid.SetColumn(button, doors.Children.Count);
            doors.Children.Add(button);
            DrawDoorTool(thumbnail, (int)type);
        }
        foreach (var p in _pieces.Where(p => DoorPiece(p) && (all || PieceMatches(p, find))))
        {
            var tile = PieceButton(p);
            tile.Name = $"EntrancePiece_{p.Family}_{p.Id:X2}";
            tile.Width = 41; tile.Height = 40; tile.Padding = new Thickness(2);
            if (tile.Content is Image image && Math.Max(image.Width, image.Height) > 34)
            {
                double scale = 34 / Math.Max(image.Width, image.Height);
                image.Width *= scale; image.Height *= scale;
            }
            AutomationProperties.SetName(tile, p.Name);
            ToolTip.SetTip(tile, p.Name + " · Drag it onto the map. It is only a picture: Door to another map makes it lead somewhere.");
            pieces.Children.Add(tile);
        }
        if (doors.Children.Count == 0 && pieces.Children.Count == 0) return;
        var travel = new Button { Name = "RoomTravel", Content = "Door to another map", Padding = new Thickness(6, 3),
            FontSize = 11.5, IsEnabled = CanEditEvents && !_bookBroken };
        ToolTip.SetTip(travel, "Place a transfer to a map and tile you choose. Opens Events.");
        travel.Click += (_, _) => BeginTravelPlacement();
        var body = new StackPanel { Spacing = 5 };
        body.Children.Add(new DockPanel { Children =
        {
            Docked(travel, Dock.Right),
            new TextBlock { Text = "Doors & entrances", FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center }
        } });
        if (doors.Children.Count > 0)
        {
            body.Children.Add(Muted("Drag onto a wall or click, then place."));
            body.Children.Add(doors);
        }
        if (pieces.Children.Count > 0)
        {
            body.Children.Add(Muted("Entrance pieces (only pictures)"));
            body.Children.Add(pieces);
        }
        _paletteHost.Children.Add(new Border { Name = "DoorsAndEntrances", Padding = new Thickness(7),
            CornerRadius = new CornerRadius(8), Background = Ui.Bg, Child = body, Margin = new Thickness(0, 0, 0, 5) });
    }

    // A filter or a layer change can rebuild the palette while pictures are loading.
    private readonly Dictionary<int, Border> _doorThumbnails = new();

    private void DrawDoorTool(Border thumbnail, int type)
    {
        if (_pieces.Count == 0) return;
        _doorThumbnails[type] = thumbnail;
        if (DoorPicture(type, 0, 1) is { } dp)
            thumbnail.Child = Fitted(Bitmaps.From(dp.Pic), dp.Pic.Width, dp.Pic.Height, 32);
    }

    private int DoorLayer()
    {
        var doors = _ro.Get(_open.Id).Doors;
        return doors[0].Count > 0 ? 0 : doors[1].Count > 0 ? 1 : 2;
    }

    private bool DoorLayerAvailable() => !_layerLocked[DoorLayer()] && !_layerHidden[DoorLayer()];

    private RoomItem DoorAtSlot(PixelPoint c)
    {
        var (side, pos) = NearestDoorPlace(c.X * 8 + 4, c.Y * 8 + 4);
        var (x, y, _, _) = RoomLook.DoorFrame(side, pos);
        return _items.FirstOrDefault(i => i.Kind == RoomItemKind.Door && i.X == x && i.Y == y);
    }

    private void ShowDoorLayer(int layer)
    {
        if (EventsOn || _roomLayer == layer || _roomLayer < 0) return;
        if (layer < 2) _roomLowerLayer = layer;
        SetLayer(layer == 2 ? EditLayer.Upper : EditLayer.Lower);
    }

    private void InspectWallDoor(RoomItem item)
    {
        if (_layerHidden[item.Layer] || _layerLocked[item.Layer]) { _state.Text = "Show and unlock the door layer first."; return; }
        _placing = null;
        _map.Floating = null;
        SetTool(PaintTool.Select);
        ShowDoorLayer(item.Layer);
        ChooseOnly(item: item);
        OpenInspector(SideTab.Edit);
    }
}
