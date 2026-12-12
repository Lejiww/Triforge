using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--mockrm</c>: the real pictures a mockup of the map editor made like RPG Maker 2003's needs: a few areas as the
/// game draws them, their tiles as a chipset (the area's tiles in the game's order, 8 to a row: chipset_XX.png and its
/// ids), a room and its two layers apart.
/// </summary>
internal static partial class SelfTest
{
    private static void MockRm(MainWindow w, string folder, Action<string> Log)
    {
        string dir = Path.Combine(folder, "mockrm");
        Directory.CreateDirectory(dir);
        foreach (int area in new[] { 0x2c, 0x18, 0x00 })
        {
            var pic = Pump2(GameEngine.Area(area));
            if (pic?.Picture == null) continue;
            SavePng(Bitmaps.From(pic.Picture), Path.Combine(dir, $"area_{area:X2}.png"));
            var ids = pic.PaletteIds;
            int cols = 8, rows = (ids.Count + cols - 1) / cols;
            var chip = new Picture(cols * 16, rows * 16);
            for (int i = 0; i < ids.Count; i++)
                if (pic.TilePictures.TryGetValue(ids[i], out var t) || (i < pic.PaletteTiles.Count && (t = pic.PaletteTiles[i]) != null))
                    GameEngine.Blit(chip, t, (i % cols) * 16, (i / cols) * 16);
            SavePng(Bitmaps.From(chip), Path.Combine(dir, $"chipset_{area:X2}.png"));
            File.WriteAllText(Path.Combine(dir, $"chipset_{area:X2}.txt"), string.Join(",", ids));
            var tiles = pic.Tiles;
            using (var sw = new StreamWriter(Path.Combine(dir, $"tiles_{area:X2}.txt")))
                for (int y = 0; y < tiles.GetLength(0); y++)
                    sw.WriteLine(string.Join(",", Enumerable.Range(0, tiles.GetLength(1)).Select(x => tiles[y, x])));
            // a chipset laid out like RPG Maker's: the game's objects whole (packed in rows), then the single tiles by family
            {
                const int W = 8;
                var objs = Pump2(GameEngine.Run(() => Palette.Objects(pic.Look, Enumerable.Range(0, 0x80))));
                int ground = tiles.Cast<int>().GroupBy(t => t).OrderByDescending(g => g.Count()).First().Key;
                var place = new List<(int X, int Y, int[,] S)>();
                var heads = new List<string>();
                int row = 0;
                foreach (var kind in Palette.ObjectKinds)
                {
                    var ks = objs.Where(o => o.Kind == kind && o.Stamp.GetLength(1) <= W && o.Stamp.GetLength(0) <= 6).Take(24).ToList();
                    if (ks.Count == 0) continue;
                    heads.Add($"{row}:{kind}");
                    // shelf packing: tallest first
                    int x = 0, shelf = 0;
                    foreach (var o in ks.OrderByDescending(o => o.Stamp.GetLength(0)))
                    {
                        int ow = o.Stamp.GetLength(1), oh = o.Stamp.GetLength(0);
                        if (x + ow > W) { row += shelf; x = 0; shelf = 0; }
                        place.Add((x, row, o.Stamp));
                        x += ow; shelf = Math.Max(shelf, oh);
                    }
                    row += shelf;
                }
                foreach (var s in pic.Sections)
                {
                    heads.Add($"{row}:Tiles · {s.Name}");
                    var st = new int[(s.Tiles.Count + W - 1) / W, W];
                    for (int i = 0; i < st.Length; i++) st[i / W, i % W] = i < s.Tiles.Count ? s.Tiles[i] : -2;
                    place.Add((0, row, st));
                    row += st.GetLength(0);
                }
                var packed = new Picture(W * 16, row * 16);
                foreach (var (px, py, s) in place)
                    for (int yy = 0; yy < s.GetLength(0); yy++)
                        for (int xx = 0; xx < s.GetLength(1); xx++)
                        {
                            int t = s[yy, xx] == -1 ? ground : s[yy, xx];
                            if (t >= 0 && pic.TilePictures.TryGetValue(t, out var tp)) GameEngine.Blit(packed, tp, (px + xx) * 16, (py + yy) * 16);
                        }
                SavePng(Bitmaps.From(packed), Path.Combine(dir, $"chiprm_{area:X2}.png"));
                File.WriteAllText(Path.Combine(dir, $"chiprm_{area:X2}.txt"), string.Join("\n", heads));
                Log($"mockrm: area {area:X2} packed chipset {row} rows, {objs.Count} objects");
            }
            foreach (var s in pic.Sections) Log($"mockrm: area {area:X2} section {s.Name}: {s.Tiles.Count}");
            Log($"mockrm: area {area:X2} {pic.Picture.Width}x{pic.Picture.Height}, chipset {ids.Count} tiles");
        }
        foreach (int room in new[] { 0x12, 0x104 })
        {
            var pic = Pump2(GameEngine.Room(room));
            if (pic?.Picture == null) continue;
            SavePng(Bitmaps.From(pic.Picture), Path.Combine(dir, $"room_{room:X3}.png"));
            if (pic.Main != null) SavePng(Bitmaps.From(pic.Main), Path.Combine(dir, $"room_{room:X3}_main.png"));
            if (pic.Other != null) SavePng(Bitmaps.From(pic.Other), Path.Combine(dir, $"room_{room:X3}_other.png"));
            Log($"mockrm: room {room:X3} {pic.Picture.Width}x{pic.Picture.Height} other={pic.OtherLayer}");
        }
    }
}
