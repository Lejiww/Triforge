using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    /// <summary>--tiletools: a tile picked with its own tool, all equal tiles of a map replaced, a stamp mirrored, each undone in one step.</summary>
    private static void TileToolsTest(MainWindow w, string folder, Action<string> log)
    {
        void Check(string name, bool ok, string more = "") => log($"tile tools: {(ok ? "PASS" : "FAIL")} {name}{(more.Length > 0 ? $" ({more})" : "")}");
        void Settle(int ms = 250) => Pump(Task.Delay(ms));
        string Row(int[,] b) => string.Join(" ", b.Cast<int>().Select(t => t.ToString("x")));
        void Press(PixelPoint a) { w.MapGrid.TestPress(a, false); w.MapGrid.TestRelease(a); }
        var field = FindNode(w, MapKind.Field, 1);
        w.Select(field); Pump(w.Open(field)); Settle(400);
        w.SetLayer(EditLayer.Lower); Settle();
        int At(int x, int y) => w.OpenTiles[y, x];

        // ---- some tiles on the map
        int grass = At(2, 2);
        int edge = Enumerable.Range(1, 2000).First(t =>
        {
            var q = Enumerable.Range(0, 4).Select(i => w.TilesModel.Square(t, i)).ToArray();
            return q.Distinct().Count() == 4 && w.TilesModel.Find(new[] { (ushort)(q[1] ^ 0x4000), (ushort)(q[0] ^ 0x4000), (ushort)(q[3] ^ 0x4000), (ushort)(q[2] ^ 0x4000) }) is var m and > 0 and < 2000 && m != t;
        });
        int other = edge == 0x34 ? 0x35 : 0x34;
        w.TestStampBrush(new[,] { { edge, other } });
        w.SetTool(PaintTool.Pencil);
        Press(new(4, 4)); Press(new(10, 8)); Press(new(14, 12));
        Check("the tiles are on the map", At(4, 4) == edge && At(5, 4) == other && At(10, 8) == edge && At(14, 12) == edge, $"{edge:x}");

        // ---- pick
        var pick = w.GetVisualDescendants().OfType<ToggleButton>().FirstOrDefault(b => Avalonia.Automation.AutomationProperties.GetName(b)?.StartsWith("Pick a tile") == true);
        Check("the button to pick a tile", pick is { IsEffectivelyVisible: true, IsEnabled: true });
        w.TestStampBrush(new[,] { { grass } });
        w.TestKey(Avalonia.Input.Key.I);
        Check("the key I", w.Tool == PaintTool.Pick && pick?.IsChecked == true);
        Press(new(10, 8));
        Check("one tile picked, the pencil again", w.Tool == PaintTool.Pencil && Row(w.Brush) == $"{edge:x}", Row(w.Brush));
        w.SetTool(PaintTool.Pick);
        w.MapGrid.TestPress(new(4, 4), false); w.MapGrid.TestDrag(new(5, 4)); w.MapGrid.TestRelease(new(5, 4));
        Check("two tiles picked as a stamp", Row(w.Brush) == $"{edge:x} {other:x}", Row(w.Brush));

        // ---- mirror
        w.TestKey(Avalonia.Input.Key.X); Settle(500);
        int turned = w.Brush[0, 1];
        bool Mirrors(int a, int b) => Enumerable.Range(0, 4).All(i => w.TilesModel.Square(a, i) == (w.TilesModel.Square(b, i ^ 1) ^ 0x4000));
        Check("the stamp mirrored left and right, each tile with it", Mirrors(edge, turned) && Mirrors(other, w.Brush[0, 0]) && turned != edge, Row(w.Brush));
        w.TestKey(Avalonia.Input.Key.X); Settle(500);
        Check("mirrored again: as it was", Row(w.Brush) == $"{edge:x} {other:x}", Row(w.Brush));
        w.TestStampBrush(new[,] { { edge }, { other } });
        w.TestKey(Avalonia.Input.Key.Y); Settle(500);
        bool Falls(int a, int b) => Enumerable.Range(0, 4).All(i => w.TilesModel.Square(a, i) == (w.TilesModel.Square(b, i ^ 2) ^ 0x8000));
        Check("the stamp mirrored top and bottom", Falls(edge, w.Brush[1, 0]) && Falls(other, w.Brush[0, 0]), Row(w.Brush));
        Check("the buttons above the map", w.GetVisualDescendants().OfType<Button>().Count(b => b.Name is "MirrorStamp" or "MirrorStampDown" && b.IsEffectivelyVisible) == 2);
        // a tileset of one's own: the mirrored picture is found in it, a tile without one stays
        var px = new uint[64 * 16];
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 64; x++)
                px[y * 64 + x] = (x / 16) switch { 0 => x % 16 < 5 ? 0xff2040c0 : 0xff40a040, 1 => x % 16 > 10 ? 0xff2040c0 : 0xff40a040, 2 => x % 16 < y ? 0xffc04020 : 0xffe0e0e0, _ => 0xff808080 };
        string png = Path.Combine(folder, "Mirror.png");
        Png.Write(png, px, 64, 16);
        w.AddPicture(png); Settle(500);
        w.TestStampBrush(new[,] { { BookMap.OwnBase, BookMap.OwnBase + 2, BookMap.OwnBase + 3 } });
        w.TestKey(Avalonia.Input.Key.X); Settle(300);
        Check("tiles of an own tileset", Row(w.Brush) == $"{BookMap.OwnBase + 3:x} {BookMap.OwnBase + 2:x} {BookMap.OwnBase + 1:x}", Row(w.Brush) + " / " + w.StateText);

        // ---- replace
        var before = (int[,])w.OpenTiles.Clone();
        int equal = before.Cast<int>().Count(t => t == edge);
        w.TestStampBrush(new[,] { { other } });
        w.SetTool(PaintTool.Fill);
        w.MapGrid.TestButton(MouseButton.Left, new(10, 8), KeyModifiers.Shift); w.MapGrid.TestRelease(new(10, 8)); Settle();
        Check("Shift+click with the bucket: every equal tile of the map", equal >= 3 && !w.OpenTiles.Cast<int>().Contains(edge) && At(4, 4) == other && At(14, 12) == other, $"{equal}");
        Check("nothing else", before.Cast<int>().Zip(w.OpenTiles.Cast<int>()).All(p => p.First == edge ? p.Second == other : p.First == p.Second));
        w.Undo(); Settle();
        Check("undone in one step", before.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()));
        w.TestStampBrush(new[,] { { other } });
        w.SetTool(PaintTool.Fill);
        w.MapGrid.TestButton(MouseButton.Left, new(10, 8)); w.MapGrid.TestRelease(new(10, 8)); Settle();
        Check("a plain click: only those that touch", At(10, 8) == other && At(4, 4) == edge && At(14, 12) == edge);
        w.Undo(); Settle();
        var menu = w.ContextItems(new(4, 4)).OfType<MenuItem>().FirstOrDefault(i => i.Header is string h && h.StartsWith("Replace all "));
        Check("in the tile's menu", menu is { IsEnabled: true } && menu.Header.ToString().Contains($" {equal} "), menu?.Header?.ToString() ?? "");
        w.ReplaceAlike(new(4, 4)); Settle();
        Check("the menu's line does it", !w.OpenTiles.Cast<int>().Contains(edge));
        w.Undo(); Settle();
        Snap(w, Path.Combine(folder, "tiletools.png"));
        log("tile tools: done");
    }
}
