using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--rooms3b</c> (the plan's phase 3.B): the rooms' pieces put and set without numbers, with the real mouse, on a
/// copy of the game data: plain names and a search in simple words, this room's style first, the pieces' real sizes
/// (16 steps along a wall, 4 x 4 for a floor), the handles that stretch them (drawn at once by the editor, then by the
/// game; one step to undo), the size's slider, the Door brush (the wall's places lit, the door at the nearest, where it
/// leads, its type in pictures), a door dragged to another wall, a sprite's floor and key, a chest's and a pot's
/// content in pictures. Each step checked (OK / FAILED), pictures.
/// </summary>
internal static partial class SelfTest
{
    private static void Rooms3B(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"rooms3b {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle() { for (int i = 0; i < 800 && (i < 6 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        var g = w.MapGrid;
        void Click(PixelPoint c, MouseButton b = MouseButton.Left, KeyModifiers k = KeyModifiers.None) { g.TestMove(c, k); g.TestButton(b, c, k); g.TestUp(c); Settle(); }
        string P(string name) => Path.Combine(folder, "rooms3b_" + name + ".png");
        // (what is seen: the Inspector's panel first, a window of its own that a test never shows, then the window's own)
        IEnumerable<T> Seen<T>() where T : Control => Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(w.InspectorPanel).OfType<T>().Concat(w.GetVisualDescendants().OfType<T>().Where(c => c.IsEffectivelyVisible));
        T Tip<T>(string start) where T : Control => Seen<T>().FirstOrDefault(c => ToolTip.GetTip(c) is string s && s.StartsWith(start));
        void Press(Button b) { b?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
        var shapeOf = () => w.RoomModel.Get(w.OpenId);

        // ---------------------------------------------------------------- names, search, styles
        var room = Find(w.Maps, MapKind.Room, 0xc9);
        w.Select(room); Pump(w.Open(room)); Settle();
        for (int i = 0; i < 600 && (w.RoomItems.Count == 0 || w.RoomPieces.Count == 0); i++) Pump(Task.Delay(10));
        w.ShowTab(SideTab.Place); w.SetTool(PaintTool.Select); w.FitMap(); Settle();
        var pieces = w.RoomPieces;
        int coded = pieces.Count(p => p.Name.StartsWith("Object ") || p.Name.Contains("NW") || p.Name.Contains(" bot "));
        Check("the palette's pieces in plain words", coded == 0 && pieces.Any(p => p.Name == "Top wall") && pieces.Any(p => p.Name.StartsWith("Wall corner")), $"{pieces.Count} pieces, {coded} code names");
        Check("this room's style first, the others apart", pieces.Any(p => p.Here) && pieces.Any(p => !p.Here));
        Check("search in simple words: \"wall corner\"", w.TestPieceSearch("wall corner") >= 4, $"{w.TestPieceSearch("wall corner")} pieces");
        Check("search: \"stairs\" finds the stairs", w.TestPieceSearch("stairs") >= 3, $"{w.TestPieceSearch("stairs")} pieces");
        Check("search: \"pots\" (plural) finds the pot", w.TestPieceSearch("pots") >= 1);
        w.TestSearch("chest"); Settle();
        Snap(w, P("search"));
        w.TestSearch(""); Settle();

        // ---------------------------------------------------------------- the real sizes
        RoomItem Named(string name) => w.RoomItems.FirstOrDefault(i => i.Kind == RoomItemKind.Object && i.Name == name);
        var wall = Named("Top wall") ?? Named("Bottom wall");
        Click(new PixelPoint(wall.X / 8, (wall.Y + wall.H / 2) / 8));
        for (int i = 0; i < 300 && w.TestSizeWords(w.ChosenRoomItem) == null; i++) Pump(Task.Delay(10));
        Check("a wall grows across in 16 steps", w.TestSizeWords(w.ChosenRoomItem) == "Across 16", w.TestSizeWords(w.ChosenRoomItem) ?? "unknown");
        // every piece measured: a floor or a ceiling grows both ways apart
        var objs = w.RoomItems.Where(i => i.Kind == RoomItemKind.Object).ToList();
        for (int i = 0; i < 1500 && objs.Any(o => w.TestSizeWords(o) == null); i++) Pump(Task.Delay(10));
        var floorPiece = objs.FirstOrDefault(o => w.TestSizeWords(o)?.StartsWith("TwoWays") == true);
        Check("a floor or a ceiling grows across and down (4 x 4)", floorPiece != null, floorPiece?.Name ?? string.Join(", ", objs.Select(o => o.Name + " " + w.TestSizeWords(o)).Distinct().Take(12)));
        int coded2 = objs.Count(o => o.Name.StartsWith("Object "));
        Check("the room's pieces named in plain words too", coded2 == 0, $"{coded2} by number");
        Settle();
        var handles = w.HandlesShown;
        Check("the wall chosen: one handle (it grows across)", handles?.Count == 1, $"{handles?.Count} handles");
        Check("its card: a slider of its steps, no 0-3 lists", Seen<Slider>().Any(s => s.Maximum == 16));
        Snap(w, P("wall_chosen"));

        // ---------------------------------------------------------------- dragging the handle
        var wallNow = w.ChosenRoomItem;
        var o0 = shapeOf().Objects[wallNow.Layer][wallNow.Index];
        int journal = w.JournalCount;
        var h = handles[0];
        var hc = new PixelPoint((int)h.X / 8, (int)h.Y / 8);
        g.TestMove(hc); Settle();
        g.TestButton(MouseButton.Left, hc);
        var to = new PixelPoint(Math.Max(0, hc.X - 8), hc.Y);
        g.TestMove(to); Pump(Task.Delay(30));
        Check("dragging the handle: the piece drawn at once at its new size", w.FloatingShown);
        Snap(w, P("stretching"));
        g.TestUp(to); Settle();
        var o1 = shapeOf().Objects[wallNow.Layer][wallNow.Index];
        Check("released: the game's piece at the new size", RoomObjectBytes.SizeX(o1) != RoomObjectBytes.SizeX(o0) || RoomObjectBytes.SizeY(o1) != RoomObjectBytes.SizeY(o0), $"size {RoomObjectBytes.SizeX(o0)},{RoomObjectBytes.SizeY(o0)} -> {RoomObjectBytes.SizeX(o1)},{RoomObjectBytes.SizeY(o1)}");
        Check("one step to undo, the editor's picture gone", w.JournalCount == journal + 1 && !w.FloatingShown);
        Pump(w.UndoStep(true)); Settle();
        var o2 = shapeOf().Objects[wallNow.Layer][wallNow.Index];
        Check("undone: its size again", o2 == o0);

        // the slider (the wall chosen again)
        Click(new PixelPoint(wall.X / 8, (wall.Y + wall.H / 2) / 8));
        for (int i = 0; i < 200 && !Seen<Slider>().Any(s => s.Maximum == 16); i++) Pump(Task.Delay(10));
        var slider = Seen<Slider>().FirstOrDefault(s => s.Maximum == 16);
        if (slider != null)
        {
            var before = shapeOf().Objects[wallNow.Layer][wallNow.Index];
            string undo = w.UndoLabel(true);
            slider.Value = Math.Max(1, slider.Value - 3);
            Pump(Task.Delay(30));
            Check("the slider: the piece drawn at once", w.FloatingShown);
            for (int i = 0; i < 100 && shapeOf().Objects[wallNow.Layer][wallNow.Index] == before; i++) Pump(Task.Delay(10));
            Settle();
            var after = shapeOf().Objects[wallNow.Layer][wallNow.Index];
            Check("the slider at rest: the piece at that size, one step to undo", after != before && w.UndoLabel(true) != undo && !w.FloatingShown, $"{RoomObjectBytes.SizeX(before)},{RoomObjectBytes.SizeY(before)} -> {RoomObjectBytes.SizeX(after)},{RoomObjectBytes.SizeY(after)}");
            Pump(w.UndoStep(true)); Settle();
        }
        else Check("the slider", false, "none");
        w.TestKey(Avalonia.Input.Key.Escape); Settle();

        // ---------------------------------------------------------------- the Door brush
        int doors = shapeOf().Doors.Sum(l => l.Count);
        w.TestDoorBrush(); Settle();
        Check("the Door brush on", w.DoorBrushOn);
        var top = new PixelPoint(30, 3);
        g.TestMove(top); Settle();
        for (int i = 0; i < 200 && !w.FloatingShown; i++) { Pump(Task.Delay(10)); g.TestMove(top); }
        Check("over the top wall: its 12 places lit", w.BoxesShown?.Count == 12, $"{w.BoxesShown?.Count} frames");
        Check("the door drawn where it would go", w.FloatingShown);
        Check("where it leads said", w.StateText.Contains("leads to:"), w.StateText);
        Snap(w, P("door_brush"));
        Click(top);
        Check("a click: a door at the nearest place", shapeOf().Doors.Sum(l => l.Count) == doors + 1 && w.ChosenRoomItem?.Kind == RoomItemKind.Door);
        var dl = w.ChosenRoomItem;
        var door = shapeOf().Doors[dl.Layer][dl.Index];
        Check("in the top wall, outer half", (int)door.Side == 0 && door.Position < 6, $"side {(int)door.Side}, place {door.Position}");
        Check("the arrow back after putting it", !w.DoorBrushOn);
        for (int i = 0; i < 400 && w.DoorPicturesKnown < 10; i++) Pump(Task.Delay(10));
        Settle();
        Check("its types in pictures", w.DoorPicturesKnown >= 10, $"{w.DoorPicturesKnown} drawn");
        Check("where it leads, by name", w.TestLeadsTo(0, door.Position) == MapCatalog.Title(0xc9 - 16), w.TestLeadsTo(0, door.Position));
        Snap(w, P("door_card"));
        Press(Tip<Button>("Locked door"));
        door = shapeOf().Doors[dl.Layer][dl.Index];
        Check("a type's picture clicked: the door's type", door.Type == (byte)RoomDoorType.SmallKey, $"type {door.Type:X2}");
        // dragged to the right wall
        var dc = new PixelPoint((dl.X + 16) / 8, (dl.Y + 12) / 8);
        var right = new PixelPoint(59, 15);
        g.TestMove(dc); Settle();
        g.TestButton(MouseButton.Left, dc);
        g.TestMove(right); Pump(Task.Delay(30));
        Check("a door dragged: the wall's places lit", w.BoxesShown?.Count == 12);
        g.TestUp(right); Settle();
        door = shapeOf().Doors[dl.Layer][dl.Index];
        Check("dropped near the right wall: in it", (int)door.Side == 3, $"side {(int)door.Side}, place {door.Position}");
        w.TestKey(Avalonia.Input.Key.Escape); Settle();

        // ---------------------------------------------------------------- a sprite, a chest, a pot (the Events layer's)
        w.SetLayer(EditLayer.Events); Settle();
        var sprite = w.OpenEvents.FirstOrDefault(e => e.Source is RmSprite { IsOverlord: false, IsKeyDrop: false });
        if (sprite != null)
        {
            Click(new PixelPoint(sprite.X * 2, sprite.Y * 2));
            var s0 = (RmSprite)sprite.Source;
            var up = Seen<Avalonia.Controls.Primitives.ToggleButton>().FirstOrDefault(b => b.Content as string == ((s0.B0 & 0x80) != 0 ? "▼ Lower" : "▲ Upper"));
            up?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
            var s1 = w.OpenEvents.Select(e => e.Source).OfType<RmSprite>().FirstOrDefault(s => s.X == s0.X && s.Y == s0.Y && s.Type == s0.Type);
            Check("a sprite's floor changed in Edit", s1 != null && (s1.B0 & 0x80) != (s0.B0 & 0x80));
            Click(new PixelPoint(sprite.X * 2, sprite.Y * 2));
            Press(Tip<Button>("The room's small key"));
            var list = w.RoomEventsModel.Sprites(w.OpenId).ToList();
            int k = list.FindIndex(s => s.X == s0.X && s.Y == s0.Y && s.Type == s0.Type);
            Check("a sprite drops the room's key (chosen in pictures)", k >= 0 && k + 1 < list.Count && list[k + 1].IsKeyDrop && list[k + 1].B0 == 0xfe);
            Snap(w, P("sprite_card"));
            w.TestKey(Avalonia.Input.Key.Escape); Settle();
        }
        else Check("a sprite in the room", false);
        var chestRoom = Find(w.Maps, MapKind.Room, 0xa9);
        w.Select(chestRoom); Pump(w.Open(chestRoom)); Settle();
        for (int i = 0; i < 600 && w.RoomItems.Count == 0; i++) Pump(Task.Delay(10));
        var chest = w.OpenEvents.FirstOrDefault(e => e.Source is RmChest);
        if (chest != null)
        {
            var chestItem = w.RoomItems.Where(i => i.Kind == RoomItemKind.Object && i.Contains(chest.X * 16 + 8, chest.Y * 16 + 8)).OrderBy(i => i.W * i.H).First();   // (the chest itself, not the floor under it)
            w.SetLayer(EditLayer.Lower); w.SetRoomLayer(chestItem.Layer); Settle();   // (a chest and a pot are pieces of the room: the lower layer's, on the room's layer they are in)
            Click(new PixelPoint((chestItem.X + chestItem.W / 2) / 8, (chestItem.Y + chestItem.H / 2) / 8));
            w.ShowTab(SideTab.Edit); Settle();   // (its card: the Inspector's Edit panel)
            for (int i = 0; i < 300 && Tip<Button>("Map") == null; i++) Pump(Task.Delay(10));
            Press(Tip<Button>("Map"));
            var ch = w.RoomEventsModel.ChestsOf(0xa9).FirstOrDefault();
            Check("a chest's content chosen in pictures", ch?.Item == (int)ReceiptId.Map, $"item {ch?.Item:X2}");
            Snap(w, P("chest_card"));
            w.TestKey(Avalonia.Input.Key.Escape); Settle();
        }
        else Check("a chest in the big chest room", false);
        var pot = w.OpenEvents.FirstOrDefault(e => e.Source is RmSecret);
        if (pot != null)
        {
            var potItem = w.RoomItems.Where(i => i.Kind == RoomItemKind.Object && i.Contains(pot.X * 16 + 8, pot.Y * 16 + 8)).OrderBy(i => i.W * i.H).FirstOrDefault();
            w.SetLayer(EditLayer.Lower); if (potItem != null) w.SetRoomLayer(potItem.Layer); Settle();
            Click(new PixelPoint(pot.X * 2, pot.Y * 2));
            w.ShowTab(SideTab.Edit); Settle();
            var before = (RmSecret)pot.Source;
            int want = RoomEvents.PotCodes.First(c => c != before.Data && c != 0);
            Press(Tip<Button>(RoomEvents.PotName(want)));
            var after = w.RoomEventsModel.Secrets(0xa9).FirstOrDefault(s => s.Position == before.Position);
            Check("a pot's secret chosen in pictures", after?.Data == want, $"{before.Data:X2} -> {after?.Data:X2}");
            Snap(w, P("pot_card"));
        }
        else Check("a pot in the big chest room", false);

        Log($"rooms3b: {ok} OK, {failed} FAILED of {n}");
    }
}
