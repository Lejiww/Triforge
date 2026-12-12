using Avalonia;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--layersgame</c>: the layers of the real game's maps (a copy of the game data, no project): two big areas, one of
/// each world (Kakariko 0x18, the Village of Outcasts 0x58), every heading of single tiles and every object of their
/// chipset stamped in the lower layer, then again in the upper one (one cell right and down: over the lower ones);
/// rooms of the game: their style's pieces put in the room's layer 1, layer 2 and layer 3 (the upper layer), each
/// layer a room of its own; a character put in an area and in a room. Saved, opened again (the same), each map drawn by
/// the editor (layers_*.png). layers_cases.txt: Test here's a:AA:X:Y:1 / r:RRR:X:Y:1 for each screen.
/// </summary>
internal static partial class SelfTest
{
    private static void LayersGame(MainWindow w, string folder, string assets, Action<string> Log)
    {
        int ok = 0, bad = 0;
        void Check(bool good, string what) { if (good) ok++; else bad++; Log($"layersgame: {(good ? "OK  " : "FAIL")} {what}"); }
        void Settle() { for (int i = 0; i < 800 && (i < 6 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        var grid = w.MapGrid;
        var cases = new List<string>();
        var areas = new List<(int Id, int[,] Lower, int[,] Upper)>();
        void Press(PixelPoint c) { grid.TestPress(c, false); grid.TestRelease(c); Settle(); }

        // ---- the areas: lower, then upper over it
        foreach (int a in new[] { 0x18, 0x58 })
        {
            var node = Find(w.Maps, MapKind.Area, a);
            w.Select(node); Pump(w.Open(node)); Settle();
            int W = w.OpenTiles.GetLength(1), H = w.OpenTiles.GetLength(0);
            foreach (bool upper in new[] { false, true })
            {
                w.SetLayer(upper ? EditLayer.Upper : EditLayer.Lower); Settle();
                w.SetTool(PaintTool.Pencil);
                var lowerBefore = (int[,])w.OpenTiles.Clone();
                int px = upper ? 2 : 1, py = upper ? 2 : 1, rowH = 0, stamps = 0, skipped = 0, wrong = 0;
                var expect = new Dictionary<(int, int), int>();
                void Stamp()
                {
                    var b = (int[,])w.Brush.Clone();
                    int bw = b.GetLength(1), bh = b.GetLength(0);
                    if (px + bw + 1 > W) { px = upper ? 2 : 1; py += rowH + 1; rowH = 0; }
                    if (py + bh + 1 > H) { skipped++; return; }
                    Press(new PixelPoint(px, py));
                    for (int y = 0; y < bh; y++) for (int x = 0; x < bw; x++) if (b[y, x] >= 0) expect[(px + x, py + y)] = b[y, x];
                    px += bw + 1; rowH = Math.Max(rowH, bh); stamps++;
                }
                w.ShowPalette(false); Settle();
                for (int s = 0; s < w.SectionCount; s++)
                {
                    var ids = w.SectionIds(s);
                    w.ChooseTiles(s, new PixelRect(0, 0, MainWindow.PaletteColumns, (ids.Count + MainWindow.PaletteColumns - 1) / MainWindow.PaletteColumns)); Settle();
                    if (w.Brush != null) Stamp();
                }
                for (int o = 0; o < w.ObjectCount; o++) { w.ChooseObject(o); Settle(); Stamp(); }
                var got = upper ? w.OpenUpper : w.OpenTiles;
                foreach (var ((x, y), t) in expect) if (got[y, x] != t) wrong++;
                Check(wrong == 0, $"area {a:X2}: {w.SectionCount} headings and {w.ObjectCount} objects in the {(upper ? "upper" : "lower")} layer ({stamps} stamps, {expect.Count} cells, {wrong} wrong, {skipped} without room)");
                if (upper) Check(Same(lowerBefore, w.OpenTiles), $"area {a:X2}: the lower layer untouched by the upper one's painting");
            }
            // a character put in the area (the event layer)
            w.SetLayer(EditLayer.Events); Settle();
            int evBefore = w.OpenEvents.Count;
            Pump(w.TestPlace(MainWindow.PlaceKind.Sprite, 0x41, new PixelPoint(W / 2, H - 4))); Settle();   // (a soldier)
            Check(w.OpenEvents.Count == evBefore + 1, $"area {a:X2}: a soldier put in the event layer");
            areas.Add((a, (int[,])w.OpenTiles.Clone(), (int[,])w.OpenUpper.Clone()));
            Snap(w, Path.Combine(folder, $"layersgame_area_{a:X2}.png"));
            for (int sy = 0; sy * 14 < H; sy++)
                for (int sx = 0; sx * 16 < W; sx++)
                    cases.Add($"{a}|area {a:X2}|a:{a:X2}:{Math.Min(W - 2, sx * 16 + 8)}:{Math.Min(H - 2, sy * 14 + 7)}:1||" + (sy * 14 + 14 >= H - 4 && sx == W / 32 ? "sprites=41@0,0;names=soldier" : ""));
        }

        // ---- the game's own rooms all within its tables of special pieces (stairs, star switches)
        var over = new List<string>();
        for (int r = 0; r < MapCatalog.RoomCount; r++)
            if (Pumped(w.TestRoomOverflow(r)) is { } why) over.Add($"{r:X3} ({why})");
        Check(over.Count == 0, $"the game's {MapCatalog.RoomCount} rooms all within its tables of stairs and switches" + (over.Count > 0 ? ": not " + string.Join(", ", over) : ""));

        // ---- rooms: their style's pieces in layer 1, in layer 2, in layer 3
        var rooms = new[] { (Room: 0x60, Layer: 0), (Room: 0x61, Layer: 1), (Room: 0x62, Layer: 2), (Room: 0x4A, Layer: 0), (Room: 0x2A, Layer: 1) };   // (Hyrule Castle's first floor; the Palace of Darkness: the dark world, its pots skulls; 0x2A: no entrance of its own, entered as from its door)
        var roomItems = new Dictionary<int, List<RoomItem>>();
        foreach (var (r, layer) in rooms)
        {
            var node = Find(w.Maps, MapKind.Room, r);
            w.Select(node); Pump(w.Open(node)); Settle();
            if (layer == 2) { w.SetLayer(EditLayer.Upper); Settle(); }
            else { w.SetLayer(EditLayer.Lower); Settle(); w.SetRoomLowerLayer(layer); Settle(); }
            var pieces = w.RoomPieces.Where(p => p.Here && p.W <= 64 && p.H <= 64).ToList();
            int before = w.RoomItems.Count(i => i.Layer == layer), put = 0, refused = 0, wrongWhy = 0, cx = 4, cy = 4, rowH = 0;
            foreach (var p in pieces)
            {
                int pw = (p.W + 7) / 8, ph = (p.H + 7) / 8;
                if (cx + pw > 60) { cx = 4; cy += rowH + 1; rowH = 0; }
                if (cy + ph > 60) break;
                w.TestPiece(p);
                int had = w.RoomItems.Count(i => i.Layer == layer);
                Press(new PixelPoint(cx, cy));
                if (w.RoomItems.Count(i => i.Layer == layer) == had + 1) put++;
                else { refused++; if (!w.StateText.Contains("at most") && !w.StateText.Contains("cannot load the room")) wrongWhy++; Log($"layersgame: room {r:X3}: {p.Name} refused: {w.StateText}"); }
                cx += pw + 1; rowH = Math.Max(rowH, ph);
            }
            int now = w.RoomItems.Count(i => i.Layer == layer);
            Check(now == before + put && put > 0 && wrongWhy == 0, $"room {r:X3}: {put} of its style's {w.RoomPieces.Count(p => p.Here)} pieces put in its layer {layer + 1} ({before} there before, {now} now), {refused} refused: the room's tables of stairs full");
            Check(Pumped(w.TestRoomOverflow(r)) == null, $"room {r:X3}: within the game's tables");
            w.TestKey(Avalonia.Input.Key.Escape); Settle();
            if (layer == 0)
            {
                w.SetLayer(EditLayer.Events); Settle();
                int evBefore = w.OpenEvents.Count;
                Pump(w.TestPlace(MainWindow.PlaceKind.Sprite, 0x41, new PixelPoint(16, 24))); Settle();
                Check(w.OpenEvents.Count == evBefore + 1, $"room {r:X3}: a soldier put in the event layer");
            }
            roomItems[r] = w.RoomItems.ToList();
            Snap(w, Path.Combine(folder, $"layersgame_room_{r:X3}.png"));
            foreach (var (x, y) in new[] { (8, 7), (24, 7), (8, 21), (24, 21) })
                cases.Add($"{0x1000 + r}|room {r:X3}|r:{r:X3}:{x}:{y}:1{(MapCatalog.IsDarkWorldRoom(r) ? ":d" : "")}||" + (layer == 0 && x == 8 && y == 21 ? "sprites=41@0,0;names=soldier" : ""));
        }
        Check(w.Save(), "saved");

        // what is expected, read by a second start of the editor on the saved data (--layersgamecheck: the editor runs
        // the game's engine once a start, as the player opens it again)
        var wanted = new System.Text.Json.Nodes.JsonObject
        {
            ["areas"] = new System.Text.Json.Nodes.JsonArray(areas.Select(a => (System.Text.Json.Nodes.JsonNode)new System.Text.Json.Nodes.JsonObject
            {
                ["id"] = a.Id, ["lower"] = Flat(a.Lower), ["upper"] = Flat(a.Upper),
            }).ToArray()),
            ["rooms"] = new System.Text.Json.Nodes.JsonArray(rooms.Select(r => (System.Text.Json.Nodes.JsonNode)new System.Text.Json.Nodes.JsonObject
            {
                ["id"] = r.Room, ["items"] = string.Join(";", roomItems[r.Room].Select(i => (i.Kind, i.Layer, i.X, i.Y, i.W, i.H).ToString()).OrderBy(x => x)),
            }).ToArray()),
        };
        File.WriteAllText(Path.Combine(folder, "layersgame_expect.json"), wanted.ToJsonString());
        File.WriteAllText(Path.Combine(folder, "layers_cases.txt"), "data=" + Path.GetDirectoryName(assets) + "\n" + string.Join("\n", cases) + "\n");
        Log($"layersgame: {ok} OK, {bad} FAILED, {cases.Count} screens to play (then --layersgamecheck on the saved data)");
    }

    private static string Flat(int[,] t) => string.Join(",", t.Cast<int>());

    /// <summary>--layersgamecheck: the data --layersgame saved, opened by a new start of the editor: each map the same, drawn.</summary>
    private static void LayersGameCheck(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, bad = 0;
        void Check(bool good, string what) { if (good) ok++; else bad++; Log($"layersgamecheck: {(good ? "OK  " : "FAIL")} {what}"); }
        void Settle() { for (int i = 0; i < 800 && (i < 6 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        var expect = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "layersgame_expect.json")))!;
        foreach (var a in expect["areas"]!.AsArray())
        {
            int id = (int)a!["id"]!;
            var node = Find(w.Maps, MapKind.Area, id);
            w.Select(node); Pump(w.Open(node)); Settle();
            w.SetLayer(EditLayer.Upper); Settle(); Pump(Task.Delay(300)); Settle();
            Check(Flat(w.OpenTiles) == (string)a["lower"] && Flat(w.OpenUpper) == (string)a["upper"], $"area {id:X2}: read back the same, both layers");
            w.SetLayer(EditLayer.Lower); Settle(); Pump(Task.Delay(300)); Settle();
            w.TestMapPng(Path.Combine(folder, $"layers_area_{id:X2}_lower.png"), Path.Combine(folder, $"layers_area_{id:X2}_upper.png"));
        }
        foreach (var r in expect["rooms"]!.AsArray())
        {
            int id = (int)r!["id"]!;
            var node = Find(w.Maps, MapKind.Room, id);
            w.Select(node); Pump(w.Open(node)); Settle();
            w.SetLayer(EditLayer.Events); Settle(); Pump(Task.Delay(300)); Settle();
            string items = string.Join(";", w.RoomItems.Select(i => (i.Kind, i.Layer, i.X, i.Y, i.W, i.H).ToString()).OrderBy(x => x));
            Check(items == (string)r["items"], $"room {id:X3}: read back the same ({w.RoomItems.Count} pieces)");
            w.TestMapPng(Path.Combine(folder, $"layers_room_{id:X3}_lower.png"), Path.Combine(folder, $"layers_room_{id:X3}_upper.png"));
        }
        Log($"layersgamecheck: {ok} OK, {bad} FAILED");
    }
}
