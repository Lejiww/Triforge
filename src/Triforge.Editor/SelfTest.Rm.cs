using Avalonia;
using Avalonia.Input;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--rm</c>: the map editor made like RPG Maker 2003's (docs/dev/editor-plan3.md), each gesture checked and a
/// picture of each state (rm_*.png): the window (menus, tool bar, chipset over the tree, the map, the status bar), the
/// lower layer (the chipset's objects whole, a rectangle of the chipset painted, the right button taking a block of the
/// map, Select choosing tiles but never the events), the event layer (only the events chosen, its palette of things to
/// put, its right-button menu, the drawing tools off), a room's layers (lower = layer 1 or 2, upper = layer 3, events),
/// Shift map, the keys F5 / F6 / F7. On a copy of the game data (nothing saved).
/// </summary>
internal static partial class SelfTest
{
    private static void Rm(MainWindow w, string folder, Action<string> Log)
    {
        string P(string n) => Path.Combine(folder, $"rm_{n}.png");
        int ok = 0, bad = 0;
        void Check(bool good, string what) { if (good) ok++; else bad++; Log($"rm: {(good ? "OK  " : "FAIL")} {what}"); }
        void Settle() { for (int i = 0; i < 400 && (i < 20 || w.RoomBusy); i++) Pump(Task.Delay(25)); }
        var grid = w.MapGrid;

        // ---- the lower layer of an area: the chipset
        var area = Find(w.Maps, MapKind.Area, 0x2c);
        w.Select(area); Pump(w.Open(area)); Settle();
        w.SetLayer(EditLayer.Lower); Settle();
        Snap(w, P("lower"));
        Check(w.Layer == EditLayer.Lower && w.Tool == PaintTool.Pencil, "an area opens in the lower layer with the pencil");
        Check(w.ObjectCount > 5 && w.SectionCount > 5, $"the chipset: {w.ObjectCount} objects whole, {w.SectionCount} parts");
        w.ChooseObject(0); Settle();
        var brush = (int[,])w.Brush.Clone();
        Check(brush.Length > 1, $"a rectangle of the chipset is the brush ({brush.GetLength(1)} x {brush.GetLength(0)})");
        var before = (int[,])w.OpenTiles.Clone();
        var at = new PixelPoint(4, 4);
        grid.TestPress(at, false); grid.TestRelease(at); Settle();
        bool painted = false;
        for (int y = 0; y < brush.GetLength(0); y++)
            for (int x = 0; x < brush.GetLength(1); x++)
                if (brush[y, x] >= 0 && w.OpenTiles[at.Y + y, at.X + x] == brush[y, x] && before[at.Y + y, at.X + x] != brush[y, x]) painted = true;
        Check(painted, "the pencil puts the chipset's rectangle on the map");
        w.Undo(); Settle();
        Check(Same(before, w.OpenTiles), "Undo takes the stroke back");

        // the right button: a block of the map taken as the brush
        grid.TestPress(new PixelPoint(10, 10), true); grid.TestDrag(new PixelPoint(12, 11)); grid.TestRelease(new PixelPoint(12, 11)); Settle();
        Check(w.Brush.GetLength(1) == 3 && w.Brush.GetLength(0) == 2 && w.Brush[0, 0] == w.OpenTiles[10, 10], "the right button dragged takes a 3 x 2 block of the map");
        Check(w.MapGrid.RightPicks, "right-drag samples in a layer of tiles");

        // Select in the lower layer: tiles, never the events
        var sprite = w.OpenEvents.FirstOrDefault(e => e.Kind == EventKind.Sprite);
        w.SetTool(PaintTool.Select); Settle();
        if (sprite != null)
        {
            var c = new PixelPoint(sprite.X, sprite.Y);
            grid.TestPress(c, false); grid.TestRelease(c); Settle();
            Check(w.SelectionText == "nothing", "Select in the lower layer does not choose an event");
        }
        grid.TestPress(new PixelPoint(2, 2), false); grid.TestDrag(new PixelPoint(5, 4)); grid.TestRelease(new PixelPoint(5, 4)); Settle();
        Check(w.SelectionText.Contains("4 × 3 tiles"), $"Select drags a rectangle of tiles ({w.SelectionText})");
        w.TestKey(Avalonia.Input.Key.Escape); Settle();

        // ---- the upper layer: tiles over Link, the lower layer dimmed, kept in the book
        w.TestKey(Avalonia.Input.Key.F6); Settle();
        Check(w.Layer == EditLayer.Upper && w.LowerDim > 0 && w.UpperShown, "F6: the upper layer, the lower one dimmed under it");
        w.SetTool(PaintTool.Pencil);
        w.ChooseObject(0); Settle();
        var lowerBefore = (int[,])w.OpenTiles.Clone();
        var up = new PixelPoint(6, 17);
        grid.TestPress(up, false); grid.TestRelease(up); Settle();
        int upCount = w.OpenUpper.Cast<int>().Count(t => t >= 0);
        Check(upCount > 0 && Same(lowerBefore, w.OpenTiles), $"the pencil paints the upper layer ({upCount} tiles), the lower one untouched");
        Snap(w, P("upper"));
        File.WriteAllText(Path.Combine(folder, "rm_upper_world.json"), w.TestWorldJson());   // (the book with it: for a run of the game)
        w.SetTool(PaintTool.Eraser);
        var cellUp = Enumerable.Range(0, 64).Select(i => new PixelPoint(up.X + i % 8, up.Y + i / 8)).First(c => w.OpenUpper[c.Y, c.X] >= 0);
        grid.TestPress(cellUp, false); grid.TestRelease(cellUp); Settle();
        Check(w.OpenUpper[cellUp.Y, cellUp.X] == -1 && Same(lowerBefore, w.OpenTiles), "the eraser takes the upper tile away, the ground stays");
        w.Undo(); Settle();
        Check(w.OpenUpper[cellUp.Y, cellUp.X] >= 0, "Undo puts the upper tile back");
        w.SetTool(PaintTool.Pencil);
        w.ToggleUpperSolid(); Settle();
        Check(w.SolidMarkCount > 0, $"the tiles made to stop Link are marked ({w.SolidMarkCount})");
        var book = Triforge.Modding.WorldBook.FromJson(w.TestWorldJson());
        var kept = book.AreaUpper(0x2c);
        Check(kept != null && Triforge.Modding.WorldBook.UpperCells(kept.Tiles, kept.Size, kept.Size).Count() == upCount && book.UpperSolid?.Count > 0,
            "the upper layer and its passage kept in the book (zelda3_world.json), as the game reads them");
        w.Undo(); Settle(); w.Undo(); Settle();
        Check(w.OpenUpper.Cast<int>().All(t => t < 0) && Triforge.Modding.WorldBook.FromJson(w.TestWorldJson()).AreaUpper(0x2c) == null, "Undo takes it all back: no upper layer left in the book");
        w.TestKey(Avalonia.Input.Key.F5); Settle();
        Check(w.LowerDim == 0 && w.Layer == EditLayer.Lower, "F5: the lower layer drawn again, not dimmed");

        // ---- the event layer
        w.TestKey(Avalonia.Input.Key.F7); Settle();
        Snap(w, P("events"));
        Check(w.Layer == EditLayer.Events && w.Tool == PaintTool.Select, "F7: the event layer, the mouse chooses");
        Check(!w.MapGrid.RightPicks, "the right button is the menu in the event layer");
        Check(w.PaletteHas("Enemies") && w.PaletteHas("People") && !w.PaletteHas("Trees & big things"), "the event layer's palette: the things to put, no tiles");
        Check(!w.ToolEnabled(PaintTool.Pencil) && !w.ToolEnabled(PaintTool.Fill), "the drawing tools are off in the event layer");
        if (sprite != null)
        {
            var c = new PixelPoint(sprite.X, sprite.Y);
            grid.TestPress(c, false); grid.TestRelease(c); Settle();
            Check(w.ChosenEventTitle == sprite.Title, $"a click chooses the event ({w.ChosenEventTitle})");
            grid.TestButton(MouseButton.Right, c); grid.TestUp(c); Settle();
            Check(w.LastMenu.Any(m => m.StartsWith("Open: ")) && w.LastMenu.Contains("Cut") && w.LastMenu.Contains("Delete"), "its right-button menu: open it, cut, copy, delete...");
            Check(w.LastMenu.Contains("Quick event") && w.LastMenu.Contains("Test play") && w.LastMenu.Any(m => m.StartsWith("Set Link's start")), "the menu as RPG Maker's: quick event, Link's start, test play");
            Snap(w, P("events_chosen"));
            // dragged: the event moves (one step of the journal)
            var to = new PixelPoint(c.X + 2, c.Y + 1);
            grid.TestPress(c, false); grid.TestDrag(new PixelPoint(c.X + 1, c.Y)); grid.TestDrag(to); grid.TestRelease(to); Settle();
            var moved = w.OpenEvents.FirstOrDefault(e => e.Title == sprite.Title && e.X == to.X && e.Y == to.Y);
            Check(moved != null, "a drag moves the event");
            w.Undo(); Settle();
            Check(w.OpenEvents.Any(e => e.Title == sprite.Title && e.X == sprite.X && e.Y == sprite.Y), "Undo puts it back");
        }
        var empty = FreeCell(w, 24, 8);
        grid.TestButton(MouseButton.Right, empty); grid.TestUp(empty); Settle();
        Check(w.LastMenu.Contains("New event…") && !w.LastMenu.Any(m => m.StartsWith("Open: ")), "on an empty tile the menu offers a new event");
        Check(w.MapGrid.ShowGrid, "the event layer shows the grid");
        // a thing of the palette put by a click
        int count = w.OpenEvents.Count;
        w.TestBrush(new MainWindow.PlaceBrush(MainWindow.PlaceKind.Sprite, 0x41, "Blue Sword Soldier")); Settle();
        var free = FreeCell(w, 20, 12);
        grid.TestPress(free, false); grid.TestRelease(free); Settle();
        Check(w.OpenEvents.Count == count + 1, "a soldier of the palette put on the map in the event layer");
        w.Undo(); Settle();
        Check(w.OpenEvents.Count == count, "Undo takes it back");
        w.TestKey(Avalonia.Input.Key.Escape); Settle();

        // ---- a room: its layers
        var room = Find(w.Maps, MapKind.Room, 0x12);
        w.Select(room); Pump(w.Open(room)); Settle();
        w.TestKey(Avalonia.Input.Key.F5); Settle();
        Snap(w, P("room_lower"));
        Check(w.RoomLayerShown == 0, "a room's lower layer: its layer 1");
        w.SetRoomLowerLayer(1); Settle();
        Check(w.RoomLayerShown == 1, "a room's lower layer: its layer 2 when asked");
        w.SetRoomLowerLayer(0); Settle();
        w.TestKey(Avalonia.Input.Key.F6); Settle();
        Snap(w, P("room_upper"));
        Check(w.Layer == EditLayer.Upper && w.RoomLayerShown == 2, "a room's upper layer: its layer 3 (on top)");
        {
            // a piece put by a click in the upper layer goes to the room's layer 3
            var piece = w.RoomPieces.First(p => p.Here && p.W <= 32 && p.H <= 32);
            int on3 = w.RoomItems.Count(i => i.Layer == 2), on1 = w.RoomItems.Count(i => i.Layer == 0);
            w.TestPiece(piece);
            var at3 = new PixelPoint(24, 40);
            grid.TestPress(at3, false); grid.TestRelease(at3); Settle();
            Check(w.RoomItems.Count(i => i.Layer == 2) == on3 + 1 && w.RoomItems.Count(i => i.Layer == 0) == on1, $"a click in the upper layer puts {piece.Name} on the room's layer 3");
            Pump(w.UndoStep(true)); Settle();
            Check(w.RoomItems.Count(i => i.Layer == 2) == on3, $"Undo takes it back ({w.RoomItems.Count(i => i.Layer == 2)} on layer 3, {on3} before; undone: {w.StateText})");
            w.TestKey(Avalonia.Input.Key.Escape); Settle();
        }
        w.TestKey(Avalonia.Input.Key.F7); Settle();
        Snap(w, P("room_events"));
        Check(w.RoomLayerShown == -1 && w.PaletteHas("Enemies"), "a room's event layer: all its layers seen, the characters to put");

        // ---- back to the area: Shift map
        w.Select(area); Pump(w.Open(area)); Settle();
        Check(w.Layer == EditLayer.Events, "the layer chosen is kept from map to map");
        w.TestKey(Avalonia.Input.Key.F5); Settle();
        before = (int[,])w.OpenTiles.Clone();
        w.ShiftMap(1, 0); Settle();
        Check(w.OpenTiles[5, 1] == before[5, 0] && w.OpenTiles[5, 0] == before[5, before.GetLength(1) - 1], "Shift map moves every tile one right (the last column comes back on the left)");
        w.Undo(); Settle();
        Check(Same(before, w.OpenTiles), "Undo takes Shift map back");
        // the map tree's right-button menu (RPG Maker's): properties, Shift map, a copy into my maps
        w.TestTreeMenu(area.Name); Settle();
        Check(w.LastMenu.Contains("Map properties…") && w.LastMenu.Contains("Move everything on the map…") && w.LastMenu.Contains("Copy into my maps") && w.LastMenu.Contains("New map…"),
            "the map tree's menu: properties, Shift map, copy into my maps, new map");
        w.TestKey(Avalonia.Input.Key.D2, KeyModifiers.Control); Settle();
        Check(Math.Abs(w.MapScale - 2) < 0.01, "Ctrl+2: zoom 2x");
        Snap(w, P("final"));
        Log($"rm: {ok} OK, {bad} FAIL");
    }

    private static bool Same(int[,] a, int[,] b)
    {
        if (a.Length != b.Length) return false;
        for (int y = 0; y < a.GetLength(0); y++)
            for (int x = 0; x < a.GetLength(1); x++)
                if (a[y, x] != b[y, x]) return false;
        return true;
    }

    // a cell with no event near (a sprite can be put there)
    private static PixelPoint FreeCell(MainWindow w, int x0, int y0)
    {
        for (int r = 0; r < 20; r++)
            for (int y = y0 - r; y <= y0 + r; y++)
                for (int x = x0 - r; x <= x0 + r; x++)
                    if (x >= 0 && y >= 0 && !w.OpenEvents.Any(e => Math.Abs(e.X - x) < 2 && Math.Abs(e.Y - y) < 2)) return new PixelPoint(x, y);
        return new PixelPoint(x0, y0);
    }
}
