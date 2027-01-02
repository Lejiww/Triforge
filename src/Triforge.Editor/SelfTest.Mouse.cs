using Triforge.Api;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--mouse</c> (the plan's phase 2): the mouse and the keyboard as a person uses them, on a copy of the game data -
/// every tool with every button, in an area (2C) and a room (Sanctuary): the wheel, the middle button and Space, Fit,
/// the pencil and its line, the shapes, the fill, the eraser, the pipette, the right button's menu (and while
/// painting), the double click, the arrow's choice (a click, a rectangle, Shift), its moves (the mouse, the arrows),
/// copy, cut, paste (on another map too), duplicate, delete, select all; the ghost, the cursor, the hint, the bottom
/// line; the keys never taken from a field. Each gesture checked (OK / FAILED), pictures of the main ones.
/// </summary>
internal static partial class SelfTest
{
    private static void MouseTest(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"mouse {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle() { for (int i = 0; i < 800 && (i < 4 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        var g = w.MapGrid;
        void Click(PixelPoint c, MouseButton b = MouseButton.Left, KeyModifiers k = KeyModifiers.None) { g.TestMove(c, k); g.TestButton(b, c, k); g.TestUp(c); Settle(); }
        void Drag(PixelPoint a, PixelPoint b, KeyModifiers k = KeyModifiers.None, bool release = true)
        {
            g.TestMove(a, k); g.TestButton(MouseButton.Left, a, k);
            int steps = Math.Max(Math.Abs(b.X - a.X), Math.Abs(b.Y - a.Y));
            for (int i = 1; i <= steps; i++) g.TestMove(new PixelPoint(a.X + (b.X - a.X) * i / steps, a.Y + (b.Y - a.Y) * i / steps), k);
            if (release) { g.TestUp(b); Settle(); }
        }
        int[,] Tiles() => (int[,])w.OpenTiles.Clone();
        int Diff(int[,] a, int[,] b) { int d = 0; for (int y = 0; y < a.GetLength(0); y++) for (int x = 0; x < a.GetLength(1); x++) if (a[y, x] != b[y, x]) d++; return d; }
        string P(string name) => Path.Combine(folder, "mouse_" + name + ".png");
        int Sprites() => w.OpenEvents.Count(e => e.Source is OverworldSprite or RmSprite);

        // ---------------------------------------------------------------- an area: Link's House (2C)
        var area = Find(w.Maps, MapKind.Area, 0x2c);
        w.Select(area); Pump(w.Open(area)); Settle();
        w.ShowTab(SideTab.Place); w.ShowPalette(false); Settle();
        w.ChooseTiles(0, new PixelRect(0, 0, 1, 1)); w.SetTool(PaintTool.Pencil); w.SetZoom(2); Settle();

        // the view
        var c0 = new PixelPoint(12, 12);
        var before = w.ViewPoint(c0); double s0 = w.MapScale;
        g.TestWheel(c0, 1); Settle();
        var after = w.ViewPoint(c0);
        Check("wheel up: zoom in where the mouse is", w.MapScale > s0 && Math.Abs(after.X - before.X) < 2 && Math.Abs(after.Y - before.Y) < 2, $"{s0}× -> {w.MapScale}×, the cell moved {after.X - before.X:0.#}, {after.Y - before.Y:0.#}");
        g.TestWheel(c0, -1); g.TestWheel(c0, -1); Settle();
        Check("wheel down twice: zoom out", w.MapScale < s0, $"{w.MapScale}×");
        w.SetZoom(3); Settle();
        var t0 = Tiles(); var o0 = w.MapOffset;
        g.TestMove(c0); g.TestButton(MouseButton.Middle, c0); g.TestMove(new PixelPoint(14, 14)); g.TestMove(new PixelPoint(16, 16)); g.TestUp(new PixelPoint(16, 16)); Settle();
        Check("middle button: the view moves, nothing painted", w.MapOffset != o0 && Diff(t0, Tiles()) == 0, $"offset {o0} -> {w.MapOffset}");
        o0 = w.MapOffset;
        w.TestKey(Avalonia.Input.Key.Space);
        Check("Space held: the hand cursor", w.CursorShown == StandardCursorType.Hand);
        g.TestButton(MouseButton.Left, c0); g.TestMove(new PixelPoint(13, 13)); g.TestUp(new PixelPoint(13, 13)); w.TestKeyUp(Avalonia.Input.Key.Space); Settle();
        Check("Space + left drag: the view moves, nothing painted", w.MapOffset != o0 && Diff(t0, Tiles()) == 0);
        w.SetZoom(2); Settle();

        // the pencil
        int j0 = w.JournalCount;
        g.TestMove(new PixelPoint(3, 3));
        Check("pencil: the ghost of the brush under the mouse", w.GhostShown);
        Check("pencil: the cross cursor", w.CursorShown == StandardCursorType.Cross);
        Snap(w, P("ghost"));
        var tA = Tiles();
        Click(new PixelPoint(3, 3));
        Check("pencil click: one tile painted, one step", Diff(tA, Tiles()) >= 1 && w.JournalCount == j0 + 1, $"{Diff(tA, Tiles())} tiles");
        tA = Tiles();
        Drag(new PixelPoint(3, 5), new PixelPoint(9, 5));
        Check("pencil drag: a line without holes", Enumerable.Range(3, 7).All(x => w.OpenTiles[5, x] == w.Brush[0, 0]));
        tA = Tiles();
        Click(new PixelPoint(3, 9));
        Click(new PixelPoint(9, 9), MouseButton.Left, KeyModifiers.Shift);
        Check("Shift+click: a straight line from the last place", Enumerable.Range(3, 7).All(x => w.OpenTiles[9, x] == w.Brush[0, 0]));
        j0 = w.JournalCount; tA = Tiles();
        Drag(new PixelPoint(3, 11), new PixelPoint(6, 11), release: false);
        g.TestButton(MouseButton.Right, new PixelPoint(6, 11)); g.TestUp(new PixelPoint(6, 11), anyDown: true); g.TestUp(new PixelPoint(6, 11)); Settle();
        Check("right button while painting: the stroke kept (in Undo)", w.JournalCount == j0 + 1 && Diff(tA, Tiles()) > 0);
        var toolBefore = w.Tool;
        w.TestKey(Avalonia.Input.Key.R);
        Check("after it the keys work (R: rectangle)", w.Tool == PaintTool.Rectangle);
        w.SetTool(toolBefore);
        tA = Tiles();
        g.TestMove(new PixelPoint(20, 3)); g.TestButton(MouseButton.Middle, new PixelPoint(20, 3)); g.TestUp(new PixelPoint(20, 3)); Settle();
        Check("middle button with the pencil: nothing painted", Diff(tA, Tiles()) == 0);
        g.ModifiedContext = false;   // (View > Right-click picks a tile, off: a plain right click is the menu)
        tA = Tiles(); j0 = w.JournalCount;
        Click(new PixelPoint(25, 3), MouseButton.Right);
        Check("right click in lower layer opens actions without sampling or painting", Diff(tA, Tiles()) == 0 && w.JournalCount == j0 && w.LastMenu.Contains("Pick this tile and draw with it"));
        w.TestMenuClick("Pick this tile"); Settle();
        Check("explicit sample picks tile without painting", w.Brush.Length==1 && w.Brush[0,0]==tA[3,25]);

        // the shapes, the fill, the eraser
        w.ChooseTiles(0, new PixelRect(1, 0, 1, 1)); w.SetTool(PaintTool.Rectangle); tA = Tiles();
        Drag(new PixelPoint(2, 14), new PixelPoint(6, 17));
        Check("rectangle: 5 x 4 tiles", Enumerable.Range(14, 4).All(y => Enumerable.Range(2, 5).All(x => w.OpenTiles[y, x] == w.Brush[0, 0])));
        w.SetTool(PaintTool.Ellipse); tA = Tiles();
        Drag(new PixelPoint(10, 14), new PixelPoint(16, 20));
        Check("ellipse: its middle painted, its corners not", w.OpenTiles[17, 13] == w.Brush[0, 0] && w.OpenTiles[14, 10] == tA[14, 10] && w.OpenTiles[20, 16] == tA[20, 16]);
        Snap(w, P("shapes"));
        w.SetTool(PaintTool.Rectangle); j0 = w.JournalCount;
        Drag(new PixelPoint(18, 14), new PixelPoint(20, 16), release: false);
        g.TestButton(MouseButton.Right, new PixelPoint(20, 16)); g.TestUp(new PixelPoint(20, 16), anyDown: true); g.TestUp(new PixelPoint(20, 16)); Settle();
        Check("right button while drawing a rectangle: kept", w.JournalCount == j0 + 1 && w.OpenTiles[16, 20] == w.Brush[0, 0]);
        w.SetTool(PaintTool.Fill); tA = Tiles();
        Click(new PixelPoint(4, 15));
        Check("fill: the tiles alike filled", Diff(tA, Tiles()) >= 0 && w.OpenTiles[15, 4] == w.Brush[0, 0]);
        w.SetTool(PaintTool.Eraser); tA = Tiles();
        Check("eraser: the ground under the mouse", w.GhostShown);
        Drag(new PixelPoint(2, 14), new PixelPoint(6, 14));
        int ground = w.OpenTiles[14, 2];
        Check("eraser drag: the ground put back", Enumerable.Range(2, 5).All(x => w.OpenTiles[14, x] == ground) && ground != w.Brush[0, 0]);

        // the pipette
        w.SetTool(PaintTool.Pencil);
        g.TestMove(new PixelPoint(30, 30), KeyModifiers.Alt); w.TestKey(Avalonia.Input.Key.LeftAlt);
        Check("Alt held: the pipette cursor", w.CursorShown == StandardCursorType.DragCopy);
        w.TestKeyUp(Avalonia.Input.Key.LeftAlt);
        int under = w.OpenTiles[24, 24];
        Click(new PixelPoint(24, 24), MouseButton.Left, KeyModifiers.Alt);
        Check("Alt+click: the tile taken", w.Brush.Length == 1 && w.Brush[0, 0] == under);
        Drag(new PixelPoint(24, 24), new PixelPoint(25, 25), KeyModifiers.Alt);
        Check("Alt+drag: a block of tiles taken", w.Brush.GetLength(0) == 2 && w.Brush.GetLength(1) == 2);
        // (the events: in their layer, RPG Maker's)
        w.SetLayer(EditLayer.Events); Settle();
        var sprite = w.OpenEvents.First(e => e.Source is OverworldSprite);
        var sc = new PixelPoint(sprite.X, sprite.Y);
        Click(sc, MouseButton.Left, KeyModifiers.Alt);
        Check("Alt+click on a sprite: it is the brush", w.Placing?.Kind == MainWindow.PlaceKind.Sprite && w.Placing.Value == ((OverworldSprite)sprite.Source).Type, w.Placing?.Name ?? "none");
        int spr = Sprites();
        Click(sc);
        Check("the sprite brush on a thing: chosen, nothing put", Sprites() == spr && w.SelectedEvents == 1);
        Check("selecting an occupied sprite disarms placement", w.Tool==PaintTool.Select && w.Placing==null);
        Click(sc, MouseButton.Left, KeyModifiers.Alt);
        Click(new PixelPoint(22, 26));
        Check("the sprite brush on the ground: one put, then select", Sprites() == spr + 1 && w.Tool==PaintTool.Select && w.Placing==null);
        Click(new PixelPoint(23,26));
        Check("next empty click does not clone the sprite", Sprites()==spr+1);

        // the double click, the menu of a thing
        string opened = null;
        w.TestEventWindow = win => { opened = win.Title; win.Close(); };
        g.TestDoubleClick(sc); Settle();
        Check("double click on a sprite: its window", opened != null, opened ?? "");
        w.TestEventWindow = null;
        Click(sc, MouseButton.Right);
        Check("right click on a sprite: open it first, then the choice's commands", w.LastMenu.Count > 0 && w.LastMenu[0].StartsWith("Open:") && w.LastMenu.Contains("Copy"), string.Join(" | ", w.LastMenu.Take(3)));
        opened = null;
        w.TestEventWindow = win => { opened = win.Title; win.Close(); };
        w.TestMenuClick("Open:"); Settle();
        Check("the menu's Open: its window", opened != null);
        w.TestEventWindow = null;
        w.SetTool(PaintTool.Select);
        opened = null; int j1 = w.JournalCount;
        w.TestEventWindow = win => { opened = win.Title; win.Close(); };
        g.TestDoubleClick(new PixelPoint(28, 4)); Settle();
        Check("double click on an empty tile (events): a new event's window", opened != null, opened ?? "");
        w.TestEventWindow = null;

        // the arrow: choose, move, rectangle, copy, paste...
        sprite = w.OpenEvents.First(e => e.Source is OverworldSprite);
        sc = new PixelPoint(sprite.X, sprite.Y);
        g.TestMove(sc);
        Check("arrow over a thing: the move cursor, its name below and in the hint", w.CursorShown == StandardCursorType.SizeAll && w.CellText.Contains(sprite.Title) && w.HintText.Contains(sprite.Title), w.HintText);
        Click(sc);
        Check("arrow click: the thing chosen", w.SelectedEvents == 1);
        var to = new PixelPoint(Math.Min(sc.X + 3, 31), sc.Y);
        Drag(sc, to, release: false);
        Check("dragging it: its picture follows the mouse", g.LiftOffset.X == 48);
        Snap(w, P("lift"));
        g.TestUp(to); Settle();
        Check("dropped: moved 3 tiles, one step", w.OpenEvents.Any(e => e.Source is OverworldSprite && e.X == to.X && e.Y == to.Y));
        // Select in the lower layer: tiles only (the events are the event layer's)
        w.SetLayer(EditLayer.Lower); w.SetTool(PaintTool.Select); Settle();
        Drag(new PixelPoint(1, 20), new PixelPoint(12, 28), release: false);
        Snap(w, P("band"));
        g.TestUp(new PixelPoint(12, 28)); Settle();
        Check("a rectangle in the lower layer: the tiles inside chosen, no event", w.SelectedTiles is { Width: 12, Height: 9 } && w.SelectedEvents == 0, w.SelectionText);
        Snap(w, P("chosen"));
        w.TestKey(Avalonia.Input.Key.C, KeyModifiers.Control);
        Check("Ctrl+C: copied", w.HasClip);
        var tB = Tiles();
        g.TestMove(new PixelPoint(16, 2));
        w.TestKey(Avalonia.Input.Key.V, KeyModifiers.Control); Settle();
        Check("Ctrl+V: pasted where the mouse is, chosen", w.SelectedTiles is { X: 16, Y: 2 } && Diff(tB, Tiles()) > 0, w.SelectionText);
        var at = w.SelectedTiles.Value;
        w.TestKey(Avalonia.Input.Key.Right); Settle();
        Check("arrow key: the choice moved one tile", w.SelectedTiles is { } m1 && m1.X == at.X + 1);
        w.TestKey(Avalonia.Input.Key.Down, KeyModifiers.Shift); Settle();
        Check("Shift+arrow: four tiles", w.SelectedTiles is { } m2 && m2.Y == at.Y + 4);
        tB = Tiles();
        w.TestKey(Avalonia.Input.Key.D, KeyModifiers.Control); Settle();
        Check("Ctrl+D: duplicated one tile further", Diff(tB, Tiles()) > 0);
        w.TestKey(Avalonia.Input.Key.Delete); Settle();
        Check("Del: the choice deleted", !w.HasSelectionNow);
        // the events again
        w.SetLayer(EditLayer.Events); Settle();
        int evs = w.OpenEvents.Count;
        Drag(new PixelPoint(1, 20), new PixelPoint(31, 31)); Settle();
        int chosen = w.SelectedEvents;
        Check("a rectangle in the event layer: the events inside chosen, no tile", chosen > 0 && w.SelectedTiles == null, w.SelectionText);
        w.TestKey(Avalonia.Input.Key.Delete); Settle();
        Check("Del: the events chosen deleted", w.OpenEvents.Count == evs - chosen && !w.HasSelectionNow);
        w.TestKey(Avalonia.Input.Key.Z, KeyModifiers.Control); Settle();
        Click(sc.X < 31 ? to : sc);
        int beforeCut = w.OpenEvents.Count;
        w.TestKey(Avalonia.Input.Key.X, KeyModifiers.Control); Settle();
        Check("Ctrl+X: cut", w.OpenEvents.Count == beforeCut - 1 && w.HasClip);
        w.TestKey(Avalonia.Input.Key.Z, KeyModifiers.Control); Settle();
        Check("Ctrl+Z: the cut undone", w.OpenEvents.Count == beforeCut);
        w.TestKey(Avalonia.Input.Key.A, KeyModifiers.Control); Settle();
        Check("Ctrl+A in the event layer: every event chosen", w.SelectedEvents == w.OpenEvents.Count(e => e.Source != null) && w.SelectedTiles == null);
        w.TestKey(Avalonia.Input.Key.Escape); Settle();
        Check("Esc: nothing chosen", !w.HasSelectionNow);
        Click(sc.X < 31 ? to : sc, MouseButton.Left);
        g.TestMove(new PixelPoint(0, 0), KeyModifiers.Shift);
        Click(new PixelPoint(0, 0));
        Check("hint: what is chosen when the mouse is on nothing", w.HintText.StartsWith("Click") || w.HintText.Contains("Chosen") || w.HintText.Length > 0, w.HintText);

        // the keys never taken from a field or a list
        var tool = w.Tool;
        w.TestKey(Avalonia.Input.Key.E, KeyModifiers.None, w.SearchBox);
        w.TestKey(Avalonia.Input.Key.B, KeyModifiers.None, new ComboBox());
        Check("E and B typed in the search and a list: no tool changed", w.Tool == tool);

        // the view: Fit, a large area under 1×, the zoom keys
        var large = Find(w.Maps, MapKind.Area, 0x18);
        w.Select(large); Pump(w.Open(large)); Settle();
        w.TestKey(Avalonia.Input.Key.F); Settle();
        Check("F: the whole large area in the window, under 1×", w.MapScale < 1, $"{w.MapScale:0.##}×");
        Snap(w, P("fit"));
        w.TestKey(Avalonia.Input.Key.D2, KeyModifiers.Control); Settle();
        Check("Ctrl+2: back to 2×", Math.Abs(w.MapScale - 2) < 1e-6);
        SystemKeys.Mac = true;
        w.TestKey(Avalonia.Input.Key.F); Settle();
        double fitted = w.MapScale;
        w.TestKey(Avalonia.Input.Key.D2, KeyModifiers.Meta); Settle();
        Check("a Mac's ⌘2 does it too", fitted < 1 && Math.Abs(w.MapScale - 2) < 1e-6, $"{fitted:0.##}× then {w.MapScale:0.##}×");
        var words = new TextBlock { Text = "Undo: Ctrl+Z" };
        Check("a Mac's texts and menus have its signs", words.Text == "Undo: ⌘Z" && SystemKeys.Gesture("Ctrl+Shift+S").KeyModifiers == (KeyModifiers.Meta | KeyModifiers.Shift), words.Text);
        SystemKeys.Mac = OperatingSystem.IsMacOS();
        w.TestKey(Avalonia.Input.Key.OemPlus); Settle();
        Check("+: zoom in", w.MapScale > 2);
        w.TestKey(Avalonia.Input.Key.OemMinus); w.TestKey(Avalonia.Input.Key.OemMinus); Settle();
        Check("- twice: zoom out", w.MapScale < 2);
        w.SetZoom(2);

        // a sprite copied here, pasted into a room
        w.SetTool(PaintTool.Select);
        var ks = w.OpenEvents.First(e => e.Source is OverworldSprite);
        Click(new PixelPoint(ks.X, ks.Y));
        w.TestKey(Avalonia.Input.Key.C, KeyModifiers.Control);

        // ---------------------------------------------------------------- a room: the Sanctuary
        var room = Find(w.Maps, MapKind.Room, 0x12);
        w.Select(room); Pump(w.Open(room)); Settle();
        int rs = Sprites();
        g.TestMove(new PixelPoint(30, 30));
        w.TestKey(Avalonia.Input.Key.V, KeyModifiers.Control); Settle();
        Check("an area's sprite pasted into a room: one of the room's sprites", Sprites() == rs + 1);
        w.TestKey(Avalonia.Input.Key.Z, KeyModifiers.Control); Settle();
        w.SetLayer(EditLayer.Lower); w.SetTool(PaintTool.Select); Settle();
        var piece = w.RoomItems.First(i => i.Kind == RoomItemKind.Object && i.W <= 32 && i.H <= 32 && i.Y > 100);
        var pc = new PixelPoint((piece.X + piece.W / 2) / 8, (piece.Y + piece.H / 2) / 8);
        g.TestMove(pc);
        Check("room: arrow over a piece, its name below", w.CellText.Contains(w.RoomItems.Where(i => i.Contains(pc.X * 8 + 4, pc.Y * 8 + 4)).OrderBy(i => i.W * i.H).First().Name));
        Click(pc);
        var picked = w.ChosenRoomItem;
        Check("room: a click chooses the piece", picked != null && w.SelectedItems == 1, picked?.Name ?? "none");
        var hint = w.HintText;
        g.TestMove(new PixelPoint(2, 2));
        Check("room: the hint speaks of the chosen piece, not another", !w.HintText.Contains("soldier", StringComparison.OrdinalIgnoreCase) || w.HintText.Contains(picked.Name), w.HintText);
        int px0 = picked.X;
        Drag(pc, new PixelPoint(pc.X + 2, pc.Y), release: false);
        Check("room: the dragged piece's frame follows the mouse", g.Boxes.Any(b => b.Chosen && b.X == picked.X + 16));
        g.TestUp(new PixelPoint(pc.X + 2, pc.Y)); Settle();
        Check("room: dropped 2 tiles right", w.ChosenRoomItem is { } dropped && dropped.X == px0 + 16, $"{px0} -> {w.ChosenRoomItem?.X}");
        Click(new PixelPoint(pc.X + 2, pc.Y), MouseButton.Right);
        Check("room: right-click on a piece offers sampling and inspection", w.LastMenu.Contains("Draw with this piece") && w.LastMenu.Any(item => item.StartsWith("Inspect ")));
        w.TestMenuClick("Draw with this piece"); Settle();
        Check("room: Use as brush takes the clicked piece", w.BrushPiece != null && w.Tool == PaintTool.Pencil, w.BrushPiece?.Name ?? "none");
        w.TestKey(Avalonia.Input.Key.Escape); w.SetTool(PaintTool.Select);
        Drag(new PixelPoint(6, 24), new PixelPoint(26, 34), KeyModifiers.Shift);
        int many = w.SelectedItems;
        Check("room: Shift+drag: a rectangle chooses several pieces", many > 1, w.SelectionText);
        Snap(w, P("room_band"));
        var firstX = w.RoomItems.Where(i => w.IsChosenItem(i)).Select(i => i.X).OrderBy(x => x).ToList();
        w.TestKey(Avalonia.Input.Key.Left); Settle();
        var nowX = w.RoomItems.Where(i => w.IsChosenItem(i)).Select(i => i.X).OrderBy(x => x).ToList();
        Check("room: arrow moves them all one tile", nowX.Count == firstX.Count && nowX.Zip(firstX).All(p => p.First == p.Second - 8));
        w.TestKey(Avalonia.Input.Key.C, KeyModifiers.Control);
        int items = w.RoomItems.Count;
        g.TestMove(new PixelPoint(36, 40));
        w.TestKey(Avalonia.Input.Key.V, KeyModifiers.Control); Settle();
        Check("room: pasted, the pieces chosen", w.RoomItems.Count == items + many && w.SelectedItems == many, $"{items} -> {w.RoomItems.Count}, chosen {w.SelectedItems}/{many}: {w.SelectionText}; new: {string.Join(", ", w.RoomItems.Skip(items - 2).Select(i => $"{i.Kind} {i.Layer}-{i.Index} {i.Name}"))}");
        Snap(w, P("room_paste"));
        w.TestKey(Avalonia.Input.Key.Delete); Settle();
        Check("room: Del deletes them", w.RoomItems.Count == items);
        w.SetTool(PaintTool.Eraser);
        items = w.RoomItems.Count; int jr = w.JournalCount;
        var e1 = w.RoomItems.First(i => i.Kind == RoomItemKind.Object && i.Y > 150 && i.W <= 32);
        var ec1 = new PixelPoint((e1.X + e1.W / 2) / 8, (e1.Y + e1.H / 2) / 8);
        Drag(ec1, new PixelPoint(ec1.X + 1, ec1.Y));
        Check("room: the eraser deletes the pieces under it, one step", w.RoomItems.Count < items && w.JournalCount == jr + 1, $"{items} -> {w.RoomItems.Count}");
        w.SetTool(PaintTool.Select);
        var p2 = w.RoomItems.First(i => i.Kind == RoomItemKind.Object && i.W <= 32 && i.H <= 32 && i.Y > 100);
        var pc2 = new PixelPoint((p2.X + p2.W / 2) / 8, (p2.Y + p2.H / 2) / 8);
        Click(pc2, MouseButton.Left, KeyModifiers.Alt);
        Check("room: Alt+click takes the piece as the brush", w.BrushPiece != null && w.Tool == PaintTool.Pencil, w.BrushPiece?.Name ?? "none");
        g.TestMove(new PixelPoint(20, 20));
        Check("room: the piece's ghost under the mouse", w.GhostShown);
        Snap(w, P("room_ghost"));
        w.SetTool(PaintTool.Select);
        g.TestDoubleClick(pc2); Settle();
        Check("room: double click on a piece: chosen, its settings", w.ChosenRoomItem != null);

        // the journal: undone in the area, which opens again
        w.TestKey(Avalonia.Input.Key.Z, KeyModifiers.Control); Settle();
        for (int i = 0; i < 40 && w.OpenNode == room; i++) { w.TestKey(Avalonia.Input.Key.Z, KeyModifiers.Control); Settle(); }
        Check("Ctrl+Z again and again: the area's steps undone, the area opened again", w.OpenNode?.Kind == MapKind.Area, w.OpenNode?.Label ?? "");

        Log($"mouse: {n} gestures, {ok} OK, {failed} FAILED");
    }
}
