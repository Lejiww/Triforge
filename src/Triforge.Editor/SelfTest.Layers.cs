using Avalonia;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

/// <summary>
/// <c>--layers</c>: every tile of the palette put on a map of a project, in each layer, with the editor's own gestures.
/// The project (made by the setup) has, for each look tried, a map "L xx" for the lower layer and a map "U xx" for the
/// upper one: on each, every heading of single tiles stamped whole and every object of the chipset stamped, packed
/// row after row. Saved, opened again in a new window (the same tiles in both layers), and each map drawn by the editor
/// (layers_&lt;map&gt;_lower.png / _upper.png). layers_cases.txt lists, for each screen of each map, where Link is put
/// (Test here's m:ID:X:Y): tools/layers-play.sh runs the game there and compares what it draws with the editor's.
/// </summary>
internal static partial class SelfTest
{
    /// <summary>The looks tried (the game's areas whose graphics a map uses).</summary>
    internal static readonly int[] LayerLooks = { 0x2c, 0x6c, 0x03, 0x30, 0x00 };

    /// <summary>The maps of events of --layers (a batch of the palette's sprites on each).</summary>
    internal const int EventMaps = 90;

    /// <summary>
    /// The project of --layers, in the game data's folder: two big maps by look (lower, upper), two with the example's
    /// tileset of its own ("L OWN", "U OWN": its picture copied beside), the map of mixes ("X 2C": the layers over one
    /// another, Link under the upper one, its passage) and the maps of events ("E nn"); the start on the first.
    /// </summary>
    internal static string LayersWorld(string dir)
    {
        string example = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Triforge.Launcher", "Example");
        if (!Directory.Exists(example)) example = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(AppContext.BaseDirectory.TrimEnd('/', '\\'))) ?? "", "Example");
        Directory.CreateDirectory(Path.Combine(dir, "zelda3_tilesets"));
        File.Copy(Path.Combine(example, "zelda3_tilesets", "1.png"), Path.Combine(dir, "zelda3_tilesets", "1.png"), true);
        var maps = new List<string>();
        int id = 1;
        foreach (int look in LayerLooks)
            foreach (string layer in new[] { "L", "U" })
                maps.Add($"{{ \"Id\": {id++}, \"Name\": \"{layer} {look:X2}\", \"Folder\": 0, \"Width\": 64, \"Height\": 112, \"Look\": {look} }}");
        foreach (string layer in new[] { "L", "U" })
            maps.Add($"{{ \"Id\": {id++}, \"Name\": \"{layer} OWN\", \"Folder\": 0, \"Width\": 64, \"Height\": 112, \"Look\": 44, \"Tileset\": 1 }}");
        maps.Add($"{{ \"Id\": {id++}, \"Name\": \"X 2C\", \"Folder\": 0, \"Width\": 32, \"Height\": 28, \"Look\": 44 }}");
        for (int e = 0; e < EventMaps; e++)
            maps.Add($"{{ \"Id\": {id++}, \"Name\": \"E {e:D2}\", \"Folder\": 0, \"Width\": 32, \"Height\": 28, \"Look\": 44 }}");
        return "{ \"Version\": 1, \"Kind\": \"Empty\", \"Name\": \"Layers\", \"Maps\": [ " + string.Join(", ", maps) + $" ], \"Start\": {{ \"Map\": 1, \"X\": 8, \"Y\": 7 }}, "
            + "\"Tilesets\": [ { \"Id\": 1, \"Name\": \"Village\", \"Picture\": \"zelda3_tilesets/1.png\", \"Types\": [0, 0, 8, 9, 1, 64, 1, 0] } ], "
            + $"\"NextMapId\": {id}, \"NextFolderId\": 1 }}";
    }

    private static void Layers(MainWindow w, string folder, string assets, Action<string> Log)
    {
        s_layersLog = Log;
        int ok = 0, bad = 0;
        void Check(bool good, string what) { if (good) ok++; else bad++; Log($"layers: {(good ? "OK  " : "FAIL")} {what}"); }
        void Settle() { for (int i = 0; i < 800 && (i < 6 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        var grid = w.MapGrid;
        var cases = new List<string>();
        var placed = new Dictionary<int, (int[,] Lower, int[,] Upper)>();

        foreach (string lk in LayerLooks.Select(l => l.ToString("X2")).Append("OWN"))
            foreach (bool upper in new[] { false, true })
            {
                string name = $"{(upper ? "U" : "L")} {lk}";
                var node = FindByName(w.Maps, name);
                if (node == null) { Check(false, $"map {name} in the tree"); continue; }
                w.Select(node); Pump(w.Open(node)); Settle();
                w.SetLayer(upper ? EditLayer.Upper : EditLayer.Lower); Settle();
                w.SetTool(PaintTool.Pencil); Settle();
                var lowerBefore = (int[,])w.OpenTiles.Clone();
                int W = w.OpenTiles.GetLength(1), H = w.OpenTiles.GetLength(0);
                // shelf packing: x, y the next free place, rowH the row's height
                int px = 1, py = 1, rowH = 0, stamps = 0, skipped = 0, expectCells = 0;
                var expect = new int[H, W];
                for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) expect[y, x] = -1;
                bool Stamp(int bw, int bh)
                {
                    if (px + bw + 1 > W) { px = 1; py += rowH + 1; rowH = 0; }
                    if (py + bh + 1 > H) { skipped++; return false; }
                    var at = new PixelPoint(px, py);
                    var brush = (int[,])w.Brush.Clone();
                    grid.TestPress(at, false); grid.TestRelease(at); Settle();
                    for (int y = 0; y < brush.GetLength(0); y++)
                        for (int x = 0; x < brush.GetLength(1); x++)
                            if (brush[y, x] >= 0) { expect[py + y, px + x] = brush[y, x]; expectCells++; }
                    px += bw + 1; rowH = Math.Max(rowH, bh);
                    stamps++;
                    return true;
                }
                // every heading of single tiles, whole
                w.ShowPalette(false); Settle();
                for (int s = 0; s < w.SectionCount; s++)
                {
                    var ids = w.SectionIds(s);
                    int rows = (ids.Count + MainWindow.PaletteColumns - 1) / MainWindow.PaletteColumns;
                    w.ChooseTiles(s, new PixelRect(0, 0, MainWindow.PaletteColumns, rows)); Settle();
                    if (w.Brush == null) continue;
                    Stamp(w.Brush.GetLength(1), w.Brush.GetLength(0));
                }
                // every object of the chipset
                for (int o = 0; o < w.ObjectCount; o++)
                {
                    w.ChooseObject(o); Settle();
                    Stamp(w.Brush.GetLength(1), w.Brush.GetLength(0));
                }
                // what is on the map: the layer painted as the brushes were, the other untouched
                var got = upper ? w.OpenUpper : w.OpenTiles;
                int wrong = 0;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                        if (expect[y, x] >= 0 && got[y, x] != expect[y, x]) wrong++;
                Check(wrong == 0 && skipped == 0, $"{name}: {w.SectionCount} headings and {w.ObjectCount} objects stamped ({stamps} stamps, {expectCells} cells) in the {(upper ? "upper" : "lower")} layer, {wrong} cells wrong, {skipped} without room");
                if (upper) Check(Same(lowerBefore, w.OpenTiles), $"{name}: the lower layer untouched by the upper one's painting");
                placed[node.Id] = ((int[,])w.OpenTiles.Clone(), w.OpenUpper is { } u ? (int[,])u.Clone() : null);
                Snap(w, Path.Combine(folder, $"layers_{name.Replace(' ', '_')}.png"));
                // where Link stands for each screen of what was painted (16 x 14 tiles a screen)
                int usedH = Math.Min(H, py + rowH + 2);
                for (int sy = 0; sy * 14 < usedH; sy++)
                    for (int sx = 0; sx * 16 < W; sx++)
                        // (the look's overlay, as in its game area: the Lost Woods' fog over all, Death Mountain's background
                        // where the tiles are open - the editor shows the map without it)
                        cases.Add($"{node.Id}|{name}|m:{node.Id:X}:{Math.Min(W - 1, sx * 16 + 8)}:{Math.Min(H - 2, sy * 14 + 7)}||" + (lk == "00" ? "nocells;fog" : lk == "03" ? "openbackdrop" : ""));
            }
        Mixes(w, folder, cases, placed, Check, Settle);
        Events(w, cases, placed, Check, Settle);
        Check(w.Save(), "saved");

        // opened again in a new window: every map as it was painted, in both layers; each drawn by the editor
        var again = new MainWindow(new GameDataChoice("A Link to the Past", "", assets)) { Width = 1400, Height = 860 };
        again.Show();
        Pump(again.Ready);
        void Settle2() { for (int i = 0; i < 800 && (i < 6 || again.RoomBusy); i++) Pump(Task.Delay(10)); }
        foreach (var (id, (lower, up)) in placed)
        {
            var node = FindById(again.Maps, id);
            again.Select(node); Pump(again.Open(node)); Settle2();
            again.SetLayer(EditLayer.Upper); Settle2();
            Pump(Task.Delay(300)); Settle2();
            bool same = Same(lower, again.OpenTiles) && (up == null ? again.OpenUpper.Cast<int>().All(t => t < 0) : Same(up, again.OpenUpper));
            Check(same, $"{node.Name}: read back from the saved project the same, both layers");
            again.SetLayer(EditLayer.Lower); Settle2();
            Pump(Task.Delay(300)); Settle2();
            string n = node.Name.Replace(' ', '_');
            again.TestMapPng(Path.Combine(folder, $"layers_{n}_lower.png"), Path.Combine(folder, $"layers_{n}_upper.png"));
        }
        again.Close();
        File.WriteAllText(Path.Combine(folder, "layers_cases.txt"), "data=" + Path.GetDirectoryName(assets) + "\n" + string.Join("\n", cases) + "\n");
        Log($"layers: {ok} OK, {bad} FAILED, {cases.Count} screens to play");
    }

    // ---- "X 2C": the layers over one another (the user's two trees), an upper tile erased, Link under the upper
    // layer (it hides him), its passage (a wall of upper tiles that stops Link; another he walks under)
    private static void Mixes(MainWindow w, string folder, List<string> cases, Dictionary<int, (int[,] Lower, int[,] Upper)> placed, Action<bool, string> Check, Action Settle)
    {
        var grid = w.MapGrid;
        var node = FindByName(w.Maps, "X 2C");
        w.Select(node); Pump(w.Open(node)); Settle();
        void Press(int x, int y) { var c = new PixelPoint(x, y); grid.TestPress(c, false); grid.TestRelease(c); Settle(); }
        // the lower layer: four objects; the upper one: the same, one cell right and two down, over them
        w.SetLayer(EditLayer.Lower); Settle(); w.SetTool(PaintTool.Pencil);
        var objs = Enumerable.Range(0, w.ObjectCount).Where(o => w.ObjectRect(o).Width >= 2 && w.ObjectRect(o).Height >= 2).Take(4).ToList();
        int x0 = 1;
        foreach (int o in objs) { w.ChooseObject(o); Settle(); Press(x0, 1); x0 += w.ObjectRect(o).Width + 2; }
        w.SetLayer(EditLayer.Upper); Settle(); w.SetTool(PaintTool.Pencil);
        x0 = 1;
        foreach (int o in objs) { w.ChooseObject(o); Settle(); Press(x0 + 1, 3); x0 += w.ObjectRect(o).Width + 2; }
        int upperCount = w.OpenUpper.Cast<int>().Count(t => t >= 0);
        // one upper tile erased (the eraser), the lower one under it stays
        w.SetTool(PaintTool.Eraser);
        int ex = Enumerable.Range(0, 32).First(x => w.OpenUpper[3, x] >= 0);
        int lowerThere = w.OpenTiles[3, ex];
        Press(ex, 3);
        Check(w.OpenUpper[3, ex] < 0 && w.OpenTiles[3, ex] == lowerThere && w.OpenUpper.Cast<int>().Count(t => t >= 0) == upperCount - 1, $"X 2C: four objects in the lower layer, the same over them in the upper one ({upperCount} tiles), one erased");
        // two opaque tiles of the upper layer: one stops Link (a wall), the other he walks under (a band)
        var heads = Enumerable.Range(0, w.SectionCount).SelectMany(s => w.SectionIds(s)).Where(t => t >= 0 && t < BookMap.OwnBase).Distinct().ToList();
        var px = Pumped(GameEngine.UpperTiles(44, heads));
        int ground = w.OpenTiles[27, 31];
        var opaque = heads.Where(t => t != ground && px.TryGetValue(t, out var p) && p.All(v => v >> 24 != 0) && p.Distinct().Count() > 3).ToList();
        int wall = opaque[0], band = opaque[1];
        w.SetTool(PaintTool.Pencil);
        void Brush(int t) { w.TestSetBrush(new[,] { { t } }); Settle(); }
        Brush(wall);
        for (int x = 3; x <= 9; x++) Press(x, 17);
        w.ToggleUpperSolid(); Settle();
        Brush(band);
        for (int y = 14; y <= 19; y++) for (int x = 19; x <= 27; x++) Press(x, y);
        bool bandPasses = w.TestPassage == "★ Link passes under";
        Brush(wall);
        Check(w.TestPassage == "■ stops Link" && bandPasses, $"X 2C: a wall of tile {wall:X} stops Link (■), a band of tile {band:X} he passes under (★)");
        placed[node.Id] = ((int[,])w.OpenTiles.Clone(), (int[,])w.OpenUpper.Clone());
        Snap(w, Path.Combine(folder, "layers_X_2C.png"));
        int id = node.Id;
        // the screens (as the others), then the walks: up into the wall (he stops under it), up under the band (hidden,
        // the picture the editor's), up through the band (out on its other side)
        cases.Add($"{id}|X 2C|m:{id:X}:8:7||");
        cases.Add($"{id}|X 2C|m:{id:X}:24:7||");
        cases.Add($"{id}|X 2C|m:{id:X}:6:23|950-1130:16|linky>=18|1150");
        cases.Add($"{id}|X 2C|m:{id:X}:23:23|950-1050:16|nolink;linky<=18;linky>=14|1060");
        cases.Add($"{id}|X 2C|m:{id:X}:23:23|950-1300:16|linky<=12|1350");
    }

    // ---- "E nn": every sprite of the event layer's palette put as an event on a map of the project (a batch on
    // each map, a boss alone); the game must have each one out, on its place
    private static void Events(MainWindow w, List<string> cases, Dictionary<int, (int[,] Lower, int[,] Upper)> placed, Action<bool, string> Check, Action Settle)
    {
        var all = w.TestPaletteSprites();
        var families = all.GroupBy(s => s.Family).Select(g => $"{g.Key} {g.Count()}");
        Log2(w, $"layers: the palette's sprites: {all.Count} ({string.Join(", ", families)})");
        int map = 0, put = 0, refused = 0, wrongRefusals = 0;
        var batches = new List<List<(int Type, string Name, string Family)>>();
        foreach (var s in all.Where(s => s.Family == "Bosses")) batches.Add(new() { s });
        var rest = all.Where(s => s.Family != "Bosses").ToList();
        for (int i = 0; i < rest.Count; i += 4) batches.Add(rest.Skip(i).Take(4).ToList());
        var spots = new[] { new PixelPoint(9, 12), new PixelPoint(22, 12), new PixelPoint(9, 19), new PixelPoint(22, 19) };   // (on the screen, out of the HUD)
        foreach (var batch in batches)
        {
            if (map >= EventMaps) { Check(false, $"room for the events: {batches.Count} maps needed, {EventMaps} made"); break; }
            var node = FindByName(w.Maps, $"E {map++:D2}");
            w.Select(node); Pump(w.Open(node)); Settle();
            w.SetLayer(EditLayer.Events); Settle();
            var want = new List<string>();
            var wantNames = new List<string>();
            for (int i = 0; i < batch.Count; i++)
            {
                var c = batch.Count == 1 ? new PixelPoint(15, 11) : spots[i];
                int before = w.OpenEvents.Count;
                Pump(w.TestPlace(MainWindow.PlaceKind.Sprite, batch[i].Type, c)); Settle();
                if (w.OpenEvents.Count == before + 1) { put++; want.Add($"{batch[i].Type:X2}@{c.X},{c.Y}"); wantNames.Add(batch[i].Name); }
                else
                {
                    refused++;
                    if (MainWindow.RailOnly(batch[i].Type) == null && batch[i].Type is not (0xCB or 0xCC or 0xCD)) wrongRefusals++;
                    Log2(w, $"layers: refused on a map of the project: {batch[i].Name} ({batch[i].Type:X2}): {w.TestStatus}");
                }
            }
            Settle();
            placed[node.Id] = ((int[,])w.OpenTiles.Clone(), null);
            if (want.Count > 0) cases.Add($"{node.Id}|{node.Name}|m:{node.Id:X}:15:14||nocells;sprites={string.Join(",", want)};names={string.Join(",", wantNames.Select(n => n.Replace(",", " ").Replace(";", " ").Replace("|", " ")))}|945");
        }
        Check(put + refused == all.Count && put > 0 && wrongRefusals == 0, $"every sprite of the palette put as an event: {put} put on {map} maps, {refused} refused (only Trinexx's heads, at home only, the pipes and platforms, on a room's rails only, and the three the game never uses)");
    }

    private static Action<string> s_layersLog;
    private static void Log2(MainWindow w, string s) => s_layersLog?.Invoke(s);

    private static T Pumped<T>(Task<T> t) { Pump(t); return t.Result; }

    private static MapNode FindByName(IEnumerable<MapNode> nodes, string name)
    {
        foreach (var n in nodes)
        {
            if (n.Kind == MapKind.Field && n.Name == name) return n;
            if (FindByName(n.Children, name) is { } c) return c;
        }
        return null;
    }

    private static MapNode FindById(IEnumerable<MapNode> nodes, int id)
    {
        foreach (var n in nodes)
        {
            if (n.Kind == MapKind.Field && n.Id == id) return n;
            if (FindById(n.Children, id) is { } c) return c;
        }
        return null;
    }
}
