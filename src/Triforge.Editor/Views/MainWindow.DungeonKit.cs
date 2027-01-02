using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private static readonly DataFormat<string> MapPlacementFormat = DataFormat.CreateStringApplicationFormat("triforge-map-placement");
    private sealed record PlacementDrag(string Token, MapNode Map, PlaceBrush Brush);
    private PlacementDrag _placementDrag;
    private PixelPoint? _dragPreviewCell;
    private string _beforeDragStatus;
    private bool _placingRewardChest;

    private int RoomTrapCount() => _rm.Sprites(_open.Id).Count(s => s.IsOverlord && !s.IsKeyDrop);

    private Control DungeonKit()
    {
        var tiles = new WrapPanel { ItemSpacing = 5, LineSpacing = 5 };
        void Add(string label, (string, bool) icon, PlaceKind kind, string help, bool enabled = true) =>
            tiles.Children.Add(DungeonKitTile(label, icon, kind, 0, help, enabled));

        var shape = _ro.Get(_open.Id);
        if (EventsOn)
        {
            var doors = Ui.IconButton(Ui.Door, "Wall doors", "Show the doors and entrances among the tiles.", ShowDoorTools);
            doors.Name = "DungeonKitDoors";
            doors.Padding = new Thickness(6, 4);
            doors.FontSize = 12;
            tiles.Children.Add(doors);
        }
        Add("Chest", Ui.Chest, PlaceKind.RewardChest, "Choose a reward, including a custom inventory item.");
        Add("Pot", Ui.Pot, PlaceKind.Pot, "Place a breakable pot. Edit it on the map to set its contents.");
        Add("Push block", Ui.Block, PlaceKind.Block, "Place a movable block.", RoomPropAvailable(shape, torch: false));
        Add("Torch", Ui.Torch, PlaceKind.Torch, "Place a lightable torch.", RoomPropAvailable(shape, torch: true));
        AddDungeonTraps(tiles, "");

        var items = new Button { Content = "Edit items…", Name = "DungeonKitOpenItems", Padding = new Thickness(7, 3) };
        items.Click += (_, _) => _ = EditDatabase("Items", 0);
        var bar = new DockPanel
        {
            Children =
            {
                Docked(items, Dock.Right),
                new TextBlock { Text = "Dungeon objects", FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center }
            }
        };
        return new Border
        {
            Name = "DungeonKit", Background = Ui.Island, CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 2, 0, 6),
            Padding = new Thickness(7), Child = new StackPanel
            {
                Spacing = 5,
                Children = { bar, Muted("Drag onto the room, or click a tool then a tile."), tiles }
            }
        };
    }

    private Button DungeonKitTile(string label, (string, bool) icon, PlaceKind kind, int value, string help, bool enabled = true)
    {
        var brush = new PlaceBrush(kind, value, label);
        var button = new Button
        {
            Name = "DungeonKit" + kind + (kind == PlaceKind.DungeonTrap ? value.ToString() : ""),
            Content = new StackPanel
            {
                Spacing = 2, HorizontalAlignment = HorizontalAlignment.Center,
                Children =
                {
                    new Border { Child = Ui.Icon(icon, 18, Ui.Gold), HorizontalAlignment = HorizontalAlignment.Center },
                    new TextBlock { Text = label, FontSize = 12, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap }
                }
            },
            MinWidth = 68, MaxWidth = 86, MinHeight = 51, Padding = new Thickness(6, 4), IsEnabled = enabled,
        };
        ToolTip.SetTip(button, help);
        button.Click += (_, _) => BeginKitPlacement(brush);
        StartPlacementDrag(button, brush);
        return button;
    }


    private void AddDungeonTraps(WrapPanel tiles, string find)
    {
        bool enabled = RoomTrapCount() < 8;
        void Add(string label, TrapKind kind, string tip)
        {
            if (Matches(label, find))
                tiles.Children.Add(DungeonKitTile(label, Ui.Star, PlaceKind.DungeonTrap, (int)kind,
                    enabled ? tip : "This room already uses all eight trap slots.", enabled));
        }
        Add("Rolling balls", TrapKind.RollingBalls, "Balls roll down from this tile. Leave space below it.");
        Add("Room cannons", TrapKind.RoomCannons, _places?.Room(_open.Id) != null
            ? "Cannons fire from the walls around this part of the room."
            : "Cannons use the room’s original firing positions.");
    }

    private void BeginKitPlacement(PlaceBrush brush)
    {
        _placing = brush;
        _brushPiece = null;
        _templateBrush = null;
        SetTool(PaintTool.Pencil);
        UpdateGhost();
        UpdateHint();
        _state.Text = $"Place {brush.Name}: click an empty tile. Escape cancels.";
    }

    private void StartPlacementDrag(Button button, PlaceBrush brush)
    {
        button.Tag = brush;
        PointerPressedEventArgs press = null;
        Point start = default;
        button.AddHandler(PointerPressedEvent, (_, args) =>
        {
            if (!button.IsEnabled || !args.GetCurrentPoint(button).Properties.IsLeftButtonPressed) return;
            press = args;
            start = args.GetPosition(button);
        }, RoutingStrategies.Tunnel);
        button.AddHandler(PointerReleasedEvent, (_, _) => press = null, RoutingStrategies.Tunnel);
        button.PointerCaptureLost += (_, _) => press = null;
        button.AddHandler(PointerMovedEvent, async (_, args) =>
        {
            if (press == null || _placementDrag != null || !CanDragPlacement(brush)) return;
            if (!args.GetCurrentPoint(button).Properties.IsLeftButtonPressed) { press = null; return; }
            Vector moved = args.GetPosition(button) - start;
            if (Math.Abs(moved.X) < 5 && Math.Abs(moved.Y) < 5) return;
            var original = press;
            press = null;
            var drag = _placementDrag = new PlacementDrag(Guid.NewGuid().ToString("N"), _open, brush);
            try { await DragDrop.DoDragDropAsync(original, PlacementTransfer(drag), DragDropEffects.Copy); }
            catch (Exception ex) { _state.Text = "Could not drag this object: " + ex.Message; }
            finally { ClearDropPreview(); _placementDrag = null; }
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    private static DataTransfer PlacementTransfer(PlacementDrag drag)
    {
        var item = new DataTransferItem();
        item.Set(MapPlacementFormat, drag.Token);
        var data = new DataTransfer();
        data.Add(item);
        return data;
    }

    private void EnablePlacementDrops()
    {
        DragDrop.SetAllowDrop(_map, true);
        DragDrop.AddDragOverHandler(_map, (_, args) =>
        {
            if (_placementDrag is not { } drag || args.DataTransfer.TryGetValue(MapPlacementFormat) != drag.Token) return;
            var cell = _map.CellAt(args.GetPosition(_map));
            bool allowed = CanDropPlacement(drag, cell);
            args.DragEffects = allowed ? DragDropEffects.Copy : DragDropEffects.None;
            if (cell is { } target) ShowDropPreview(drag.Brush, target, allowed);
            else ClearDropPreview();
            args.Handled = true;
        });
        DragDrop.AddDragLeaveHandler(_map, (_, _) => ClearDropPreview());
        DragDrop.AddDropHandler(_map, (_, args) =>
        {
            if (_placementDrag is not { } drag || args.DataTransfer.TryGetValue(MapPlacementFormat) != drag.Token) return;
            var cell = _map.CellAt(args.GetPosition(_map));
            bool canDrop = CanDropPlacement(drag, cell);
            args.DragEffects = canDrop ? DragDropEffects.Copy : DragDropEffects.None;
            args.Handled = true;
            ClearDropPreview();
            if (!canDrop || cell is not { } at) return;
            if (drag.Brush.Kind == PlaceKind.WallDoor) PutDoor(at, drag.Brush.Value);
            else if (drag.Brush.Kind == PlaceKind.RoomPiece) PutPiece(at, drag.Brush.Piece);
            else _ = Put(drag.Brush, at);
        });
    }

    private bool CanDragPlacement(PlaceBrush brush) => !_placingRewardChest && !_eventCreationPending && _openEventWindow == null
        && Shapes == null && !_painting && !_committingPaint && !GeneratorsOpen && _openPicture != null
        && brush.Kind switch
        {
            PlaceKind.WallDoor => InRoomObjects && !EventsOn && DoorLayerAvailable(),
            PlaceKind.RoomPiece => InRoomObjects && !EventsOn && brush.Piece != null && _pieces.Contains(brush.Piece)
                && !_layerLocked[Math.Max(0, _roomLayer)] && !_layerHidden[Math.Max(0, _roomLayer)],
            PlaceKind.Sprite => EventsOn && SpritePlacementProblem(brush) == null,
            PlaceKind.Prefab => CanEditEvents && EventsOn && !_bookBroken && brush.Value>=0 && brush.Value<MapPrefabs.All.Count,
            PlaceKind.Script => CanEditEvents && EventsOn && !_bookBroken && brush.Value >= 0 && brush.Value <= QuickEvents.Length,
            PlaceKind.RewardChest or PlaceKind.InventoryChest => CanEditEvents && !_bookBroken,
            PlaceKind.Secret => CanEditEvents && EventsOn,
            PlaceKind.Entrance or PlaceKind.Hole or PlaceKind.WayOut => CanEditEvents && EventsOn && _open.Kind == MapKind.Area,
            _ => CanEditEvents && InRoomObjects
        };

    private bool CanDropPlacement(PlacementDrag drag, PixelPoint? cell) => ReferenceEquals(_open, drag.Map)
        && CanDragPlacement(drag.Brush) && cell is { } at && drag.Brush.Kind switch
        {
            PlaceKind.WallDoor => DoorAtSlot(at) == null,
            PlaceKind.RoomPiece => FitsRoomPiece(drag.Brush.Piece, at),
            _ => KitTileIsFree(EventCell(at))
        };

    private bool KitTileIsFree(PixelPoint tile) => !_events.Any(e => e.X == tile.X && e.Y == tile.Y && e.Source != null);

    private string SpritePlacementProblem(PlaceBrush brush)
    {
        var (type, variant) = SpriteOfBrush(brush.Value);
        return SpritePlacementProblem(type, variant);
    }

    private string SpritePlacementProblem(int type, int variant = 0)
    {
        if (!CanEditEvents) return "Open an editable map to place this sprite.";
        if (_open.Kind == MapKind.Area && _open.Id >= 0x90) return "No enemies or people can be put on this area.";
        if (InRoomObjects && type == (int)SpriteId.Boulder) return "The rolling Boulder uses an outdoor map.";
        if (_open.Kind == MapKind.Field && !SpritePlacementArt.IsHiddenTrap((SpriteId)type)
            && _spritePreviews.TryGetValue((type, variant), out var artwork) && artwork == null)
            return "This sprite has no picture of its own for a map of your own.";
        return BossOnlyHome(type) ?? (InRoomObjects ? RoomRefuses(type, _open.Id) : RailOnly(type));
    }

    internal static PlaceBrush TrapBrush(SpriteEntry entry) =>
        new(PlaceKind.Sprite, entry.Variant > 0 ? VariantBrush + entry.Variant : entry.Id, entry.Name);

    private async Task ArmTrap(PlaceBrush trap)
    {
        await EnterMapEvents();
        string problem = SpritePlacementProblem(trap);
        if (!EventsOn || Shapes != null || problem != null)
        {
            _state.Text = problem ?? "Open the Events layer to place the trap.";
            return;
        }
        SelectEventCatalog(catalog: true, traps: true);
        BeginKitPlacement(trap);
    }

    private async Task ArmInventoryChest(int id)
    {
        await EnterMapEvents();
        if (!CanEditEvents || !EventsOn || _sprites?.More.OwnItems.FirstOrDefault(i => i.Id == id) is not { } item)
        {
            _state.Text = "Open an editable map and choose the inventory item again to place its chest.";
            return;
        }
        BeginKitPlacement(new PlaceBrush(PlaceKind.InventoryChest, id, $"Chest · {InventoryName(item)}"));
    }

    private static string InventoryName(GameSprites.OwnItem item) => string.IsNullOrWhiteSpace(item.Name) ? $"Item {item.Id}" : item.Name;

    private async Task<(int Id, bool Inventory, string Name)?> PickChestReward()
    {
        _sprites ??= await GameSprites.Load(_data.DataPath);
        var own = _sprites.More.OwnItems.OrderBy(i => InventoryName(i), StringComparer.OrdinalIgnoreCase).ThenBy(i => i.Id).ToArray();
        var recipes = ItemChoices.Select(i => (i.Item, i.Name)).ToList();
        int gameItem = recipes.Any(i => i.Item == 0x35) ? 0x35 : recipes[0].Item;
        int customItem = own.FirstOrDefault()?.Id ?? 0;
        bool inventory = own.Length > 0;
        var window = new EventWindow("Chest reward", "Choose what Link receives the first time he opens this chest.", w =>
        {
            var page = w.Page("Reward");
            var source = w.Choice([(0, "Game item"), (1, "Inventory item")], inventory ? 1 : 0, v => inventory = v != 0, true);
            source.Name = "ChestRewardSource";
            page.Children.Add(EventWindow.Row("From", source));
            if (inventory && own.Length == 0)
            {
                page.Children.Add(EventWindow.Note("Make an inventory item in Database → Items, then choose it here."));
                w.OkCheck = () => "This project has no inventory items yet.";
            }
            else if (inventory)
            {
                var select = w.Choice(own.Select(i => (i.Id, $"{InventoryName(i)} · #{i.Id}")), customItem, v => customItem = v);
                select.Name = "ChestInventoryReward";
                page.Children.Add(EventWindow.Row("Item", select));
                w.OkCheck = null;
            }
            else
            {
                var select = w.Choice(recipes, gameItem, v => gameItem = v);
                select.Name = "ChestGameReward";
                page.Children.Add(EventWindow.Row("Item", WithFind(w, select, recipes, ReceiptPicture, "item")));
                w.OkCheck = null;
            }
        }, 1) { Width = 550, Height = 290, MinHeight = 270, AcceptLabel = "Place chest" };
        if (TestChestRewardWindow != null) TestChestRewardWindow(window); else await window.ShowDialog(this);
        if (!window.Ok) return null;
        return inventory ? (customItem, true, InventoryName(own.Single(i => i.Id == customItem)))
            : (gameItem, false, recipes.First(i => i.Item == gameItem).Name);
    }

    internal Action<EventWindow> TestChestRewardWindow;

    internal void TestClickKitMap(PixelPoint tile)
    {
        var cell = InRoomObjects ? new PixelPoint(tile.X * 2, tile.Y * 2) : tile;
        _map.TestPress(cell, false);
        _map.TestRelease(cell);
    }

    internal (DragDropEffects Over, DragDropEffects Drop) TestDropPlacement(PlaceBrush brush, PixelPoint tile, Action preview = null)
    {
        var drag = _placementDrag = new PlacementDrag(Guid.NewGuid().ToString("N"), _open, brush);
        using var transfer = PlacementTransfer(drag);
        double size = _map.CellSize * _map.Scale;
        int step = InRoomObjects ? 2 : 1;
        var point = new Point((tile.X * step + .5) * size, (tile.Y * step + .5) * size);
        var over = new DragEventArgs(DragDrop.DragOverEvent, transfer, _map, point, KeyModifiers.None);
        var drop = new DragEventArgs(DragDrop.DropEvent, transfer, _map, point, KeyModifiers.None);
        try { _map.RaiseEvent(over); preview?.Invoke(); _map.RaiseEvent(drop); return (over.DragEffects, drop.DragEffects); }
        finally { _placementDrag = null; }
    }

    private async Task PlaceRewardChest(PlaceBrush brush, PixelPoint tile)
    {
        if (_placingRewardChest || _openEventWindow != null || !CanEditEvents || !KitTileIsFree(tile)) return;
        _placingRewardChest = true;
        var map = _open;
        try
        {
            (int Id, bool Inventory, string Name)? reward;
            if (brush.Kind == PlaceKind.InventoryChest)
            {
                var item = _sprites?.More.OwnItems.FirstOrDefault(i => i.Id == brush.Value);
                if (item == null) { _state.Text = "Choose an inventory item that still exists in the Database."; return; }
                reward = (item.Id, true, InventoryName(item));
            }
            else reward = await PickChestReward();
            if (reward is not { } picked || !ReferenceEquals(_open, map) || !KitTileIsFree(tile)) return;
            var before = Snapshot(map.Id, "Place treasure chest");
            var chest = new ScriptEvent { Id = _book.NewEventId(), Map = OpenMapKey, X = tile.X, Y = tile.Y };
            MakeQuick(chest, "chest", map.Kind == MapKind.Room, map.Id);
            chest.Name = $"Chest · {picked.Name}";
            chest.Pages[0].Commands[1] = picked.Inventory
                ? new EventCommand("ownitem", null, picked.Id, 1)
                : new EventCommand("item", null, picked.Id);
            if (picked.Inventory) chest.Pages[0].Commands.Insert(2, EventCommand.Say($"You found {picked.Name}!"));
            _book.Events.Add(chest);
            PushEventStep(before);
            if (_placing?.Kind is PlaceKind.InventoryChest or PlaceKind.RewardChest)
            {
                _placing = null;
                SetTool(PaintTool.Select);
            }
            SetLayer(EditLayer.Events);
            await RefreshEvents(true);
            if (_events.FirstOrDefault(e => e.Source is ScriptRef r && r.Id == chest.Id) is { } placed)
                FocusMapEvent(placed, false);
            _state.Text = $"Placed {chest.Name}. Double-click to edit it.";
        }
        catch (Exception ex) { _state.Text = "Could not place a chest: " + ex.Message; }
        finally { _placingRewardChest = false; UpdateEventPlacementHint(); }
    }
}
