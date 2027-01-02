using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void PlacementToolsTest(MainWindow w, string folder, Action<string> log)
    {
        int count = 0;
        void Check(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException("Placement tools: " + name);
            log($"PASS Placement tools {++count:00}: {name}");
        }
        void Settle()
        {
            for (int i = 0; i < 500 && (i < 5 || w.RoomBusy); i++) Pump(Task.Delay(16));
        }
        T Named<T>(string name) where T : Control => w.GetVisualDescendants().OfType<T>()
            .Single(x => x.Name == name && x.IsEffectivelyVisible);
        Button Tool(string name) => Named<Button>(name);
        void Click(string name) { Tool(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
        void Right(PixelPoint cell) { w.MapGrid.TestButton(MouseButton.Right, cell, KeyModifiers.Control); w.MapGrid.TestUp(cell); Settle(); }
        MainWindow.PlaceBrush Brush(string name) => (MainWindow.PlaceBrush)Tool(name).Tag;
        bool Drop(string name, PixelPoint tile)
        {
            var result = w.TestDropPlacement(Brush(name), tile);
            Settle();
            return result == (DragDropEffects.Copy, DragDropEffects.Copy);
        }
        var field = Find(w.Maps, w.EmptyProject ? MapKind.Field : MapKind.Area, w.EmptyProject ? 1 : 0x2c);
        Pump(w.Open(field)); Pump(w.EnterMapEvents()); Settle();Named<Expander>("EventTemplates").IsExpanded=true;Settle();
        Check(Tool("OpenProjectFolder").IsEnabled, "the saved project folder is accessible under Maps");
        Check(new[] { "person", "enemy", "door" }.All(kind => Brush("QuickPlace_" + kind).Value ==
            Array.FindIndex(MainWindow.QuickEvents, p => p.Kind == kind) + 1) && Brush("QuickPlace_chest").Kind == MainWindow.PlaceKind.RewardChest,
            "the toolbar uses the quick-event templates and the shared chest reward picker");
        w.FitMap(); Settle();
        Snap(w, Path.Combine(folder, "events-toolbar.png"));
        var tile = Enumerable.Range(7, 12).Select(x => new PixelPoint(x, 8)).First(p => !w.OpenEvents.Any(e => e.X == p.X && e.Y == p.Y));
        string before = w.BookModel.ToJson();
        Click("QuickPlace_enemy");
        Check(w.EventPlacementActive && w.Placing.Name == "Enemy encounter", "clicking a template arms placement");
        w.TestKey(Avalonia.Input.Key.Escape);
        Check(!w.EventPlacementActive && before == w.BookModel.ToJson(), "Escape leaves the map untouched");
        bool reward = false;
        w.TestChestRewardWindow = win => { reward = true; win.Show(); Settle(); win.Close(); };
        Check(Drop("QuickPlace_chest", tile) && reward && before == w.BookModel.ToJson(), "a chest drop asks for its reward and respects Cancel");
        w.TestChestRewardWindow = null;
        bool opened = false;
        w.TestEventWindow = win => { opened = true; win.Show(); Settle(); win.Close(); };
        Check(Drop("QuickPlace_person", tile), "the map accepts a template drag");
        Pump(w.CampaignAction); Settle();
        Check(opened && before == w.BookModel.ToJson(), "cancelling the dropped person discards the entire draft");
        w.TestEventWindow = win => { win.Show(); Settle(); win.TestOk(); };
        Check(Drop("QuickPlace_door", tile), "dropping Travel opens the regular destination event");
        Pump(w.CampaignAction); Settle();
        Check(w.BookModel.Events.Any(e => e.X == tile.X && e.Y == tile.Y && e.Pages[0].Commands.Any(c => c.Op == "transfer")),
            "the transfer uses the drop tile");
        Check(!Drop("QuickPlace_enemy", tile), "a second drop cannot cover the event");
        Pump(w.UndoStep(true)); Settle();
        Check(before == w.BookModel.ToJson(), "one Undo removes the travel event");
        w.SetLayer(EditLayer.Lower); w.SetTool(PaintTool.Select); Settle();
        Right(tile);
        Check(w.LastMenu.Contains("Door to another map here…") && w.LastMenu.Any(x => x.StartsWith("Play from here")), "Inspect exposes travel and play from the clicked tile");
        w.TestMenuClick("Door to another map here"); Pump(w.CampaignAction); Settle();
        Check(w.BookModel.Events.Any(e => e.X == tile.X && e.Y == tile.Y && e.Pages[0].Commands.Any(c => c.Op == "transfer")),
            "the contextual Travel command creates the same editable event");
        w.TestEventWindow = null;
        Pump(w.UndoStep(true)); Settle();
        int room = w.EmptyProject ? w.TestMakePlace("Workshop", 0, w.TestLooks(0).First().Room) : 0xc9;
        Settle();
        var node = Find(w.Maps, MapKind.Room, room);
        Pump(w.Open(node)); w.SetLayer(EditLayer.Lower); w.FitMap(); Settle();
        Click("JumpToDoors");
        var palette = Named<Border>("DoorsAndEntrances");
        var doorPieces = palette.GetVisualDescendants().OfType<Button>().Where(b => b.Name?.StartsWith("EntrancePiece_") == true).ToList();
        Check(doorPieces.Count > 0 && doorPieces.Any(b => b.Tag is MainWindow.PlaceBrush { Piece.Here: false }),
            "entrance art from other styles is in the main Doors section");
        bool InStampDock(Control c)
        {
            var d=Named<Border>("StampBottomDock");var p=c.TranslatePoint(default,d);
            return p is { } q && q.X+c.Bounds.Width>0 && q.X<d.Bounds.Width && q.Y+c.Bounds.Height>0 && q.Y<d.Bounds.Height;
        }
        Check(InStampDock(palette), "doors are visible in the bottom dock after the shortcut");
        Snap(w, Path.Combine(folder, "room-doors.png"));
        w.TestSearch("entrance"); Settle();
        Check(Named<Border>("DoorsAndEntrances") != null && Tool("WallDoor_Normal").IsEnabled, "entrance search finds both stamps and doors");
        Click("JumpToObjects");
        Check(w.SearchBox.Text == "" && InStampDock(Named<Border>("DungeonKit")), "Objects clears search and scrolls to the kit");
        Click("JumpToPieces");
        Check(InStampDock(Named<StackPanel>("RoomLayers")) && Tool("JumpToDoors").IsEffectivelyVisible,
            "Pieces reaches the layer controls with the shortcuts still visible");
        Click("JumpToDoors");
        var stamp = doorPieces.Select(p => (MainWindow.PlaceBrush)p.Tag).First(p => !p.Piece.Here);
        int originalObjects = w.RoomModel.Get(room).Objects.Sum(l => l.Count);
        var placed = w.TestDropPlacement(stamp, new PixelPoint(8, 8)); Settle();
        Check(placed.Drop == DragDropEffects.Copy && w.RoomModel.Get(room).Objects.Sum(l => l.Count) == originalObjects + 1,
            "dragging a cross-style entrance adds a room piece");
        Pump(w.UndoStep(true)); Settle();
        Check(w.RoomModel.Get(room).Objects.Sum(l => l.Count) == originalObjects, "undo removes exactly that piece");
        int Doors() => w.RoomModel.Get(room).Doors.Sum(l => l.Count);
        int originalDoors = Doors();
        int pos = Enumerable.Range(0, 6).First(p => !w.RoomModel.Get(room).Doors.SelectMany(l => l).Any(d => (int)d.Side == 0 && d.Position == p));
        var frame = RoomLook.DoorFrame(0, pos);
        var wall = new PixelPoint((frame.X + 16) / 16, (frame.Y + 12) / 16);
        var hit = new PixelPoint(wall.X * 2, wall.Y * 2);
        Click("WallDoor_Shutters");
        w.MapGrid.TestMove(hit); Settle();
        Check(w.DoorBrushOn && w.BoxesShown?.Count == 12, "the door brush previews wall slots");
        w.TestKey(Avalonia.Input.Key.Escape); Settle();
        Check(!w.DoorBrushOn && Doors() == originalDoors && !w.FloatingShown, "Escape clears the door preview without a change");
        Check(Drop("WallDoor_SmallKey", wall) && Doors() == originalDoors + 1, "dropping a locked door adds one door");
        bool HasDoor(RoomDoorType type) => w.RoomModel.Get(room).Doors.SelectMany(l => l)
            .Any(d => d.DoorType == type && (int)d.Side == 0 && d.Position == pos);
        Snap(w, Path.Combine(folder, "placed-door.png"));
        Check(HasDoor(RoomDoorType.SmallKey) && w.ChosenRoomItem?.Kind == RoomItemKind.Door, "the snapped slot and chosen type are retained");
        Check(!Drop("WallDoor_Normal", wall) && Doors() == originalDoors + 1, "occupied wall slots reject a duplicate drop");
        Right(hit);
        Check(w.LastMenu.Contains("Edit wall door…"), "right-click finds the placed door");
        w.TestMenuClick("Edit wall door"); Settle();
        Check(w.ChosenRoomItem?.Kind == RoomItemKind.Door && Doors() == originalDoors + 1, "editing the door leaves the original placement intact");
        Pump(w.UndoStep(true)); Settle();
        Check(Doors() == originalDoors, "one Undo removes the wall door");
        Pump(w.UndoStep(false)); Settle();
        Check(HasDoor(RoomDoorType.SmallKey) && Doors() == originalDoors + 1, "Redo restores the wall slot and lock type");
        Pump(w.UndoStep(true)); Settle();
        Right(hit); w.TestMenuClick("Place wall door here"); Settle();
        Check(HasDoor(RoomDoorType.Normal) && Doors() == originalDoors + 1, "the context command uses the clicked wall slot");
        Pump(w.UndoStep(true)); Settle();
        Click("RoomTravel");
        Check(w.EventPlacementActive && w.Placing.Name == "Door or travel", "Travel beside wall tools enters event placement directly");
        w.TestKey(Avalonia.Input.Key.Escape); Settle();
        Named<ComboBox>("MapDockView").SelectedIndex=1;Settle();
        Click("DungeonKitDoors");
        Check(!w.MapGrid.RightPicks && Tool("WallDoor_Normal").IsEnabled, "Wall doors returns from Events to the room palette");
        w.Width = 1024; w.Height = 650; Settle();
        Snap(w, Path.Combine(folder, "compact-room.png"));
        Pump(w.EnterMapEvents()); Settle();
        Click("QuickPlace_enemy");
        var viewer = Tool("QuickPlace_enemy").GetVisualAncestors().OfType<ScrollViewer>().FirstOrDefault();
        Check(viewer?.Viewport.Height > 90 && viewer.Extent.Height > viewer.Viewport.Height, "a short window keeps the event palette scrollable while placing");
        w.TestKey(Avalonia.Input.Key.Escape); Settle();
        Snap(w, Path.Combine(folder, "compact-events.png"));
        log($"Placement tools: {count} passed");
    }
}
