using System.Text.Json;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.ZeldaGame;

namespace Triforge.Editor;

/// <summary>
/// <c>--mockow</c>: the real pictures and data a mockup of the overworld's editor needs (the plan's phase 4): Kakariko
/// and the areas around it as the game draws them, what each 8-pixel cell of Kakariko is (the game's tile attributes),
/// the flute's places and the whirlpools' (kBirdTravel, kWhirlpoolAreas), the editor's window on Kakariko.
/// </summary>
internal static partial class SelfTest
{
    private static void MockOw(MainWindow w, string folder, Action<string> Log)
    {
        string dir = Path.Combine(folder, "mockow");
        Directory.CreateDirectory(dir);
        void Settle() { for (int i = 0; i < 600 && w.RoomBusy; i++) Pump(Task.Delay(10)); Pump(Task.Delay(200)); }
        foreach (int area in new[] { 0x18, 0x10, 0x11, 0x1a, 0x22, 0x28, 0x29, 0x2a, 0x08, 0x0a, 0x2c, 0x5b, 0x3f, 0x75, 0x0f })
        {
            var pic = Pump2(GameEngine.Area(area));
            if (pic?.Picture != null) SavePng(Bitmaps.From(pic.Picture), Path.Combine(dir, $"area_{area:X2}.png"));
        }
        // Kakariko's cells: the attribute of each 8-pixel cell as the game reads it (map16 -> map8 -> attribute)
        var k = Pump2(GameEngine.Area(0x18));
        var attrs = Pump2(GameEngine.Run(() =>
        {
            int h = k.Tiles.GetLength(0), wd = k.Tiles.GetLength(1);
            var a = new int[h * 2][];
            for (int y = 0; y < h * 2; y++)
            {
                a[y] = new int[wd * 2];
                for (int x = 0; x < wd * 2; x++)
                {
                    int t = k.Tiles[y / 2, x / 2];
                    int m8 = Assets.GetAssetU16(Assets.kMap16ToMap8_idx, t * 4 + (y & 1) * 2 + (x & 1));
                    a[y][x] = Assets.GetAssetU8(Assets.kMap8DataToTileAttr_idx, m8 & 0x1ff);
                }
            }
            return a;
        }));
        File.WriteAllText(Path.Combine(dir, "attrs_18.json"), JsonSerializer.Serialize(attrs));
        var travel = Pump2(GameEngine.Run(() =>
        {
            int n = (int)(Assets.GetAssetSize(Assets.kBirdTravel_ScreenIndex_idx) / 2);
            var rows = Enumerable.Range(0, n).Select(i => new
            {
                Row = i, Screen = Assets.GetAssetU16(Assets.kBirdTravel_ScreenIndex_idx, i),
                X = Assets.GetAssetU16(Assets.kBirdTravel_LinkXCoord_idx, i), Y = Assets.GetAssetU16(Assets.kBirdTravel_LinkYCoord_idx, i),
            }).ToList();
            int m = (int)(Assets.GetAssetSize(Assets.kWhirlpoolAreas_idx) / 2);
            var whirl = Enumerable.Range(0, m).Select(i => Assets.GetAssetU16(Assets.kWhirlpoolAreas_idx, i)).ToList();
            return new { Travel = rows, Whirlpools = whirl };
        }));
        File.WriteAllText(Path.Combine(dir, "travel.json"), JsonSerializer.Serialize(travel, new JsonSerializerOptions { WriteIndented = true }));
        Log($"mockow: {travel.Travel.Count} bird travel rows, {travel.Whirlpools.Count} whirlpools");
        var node = Find(w.Maps, MapKind.Area, 0x18);
        w.Select(node); Pump(w.Open(node)); Settle();
        w.FitMap(); Settle();
        Snap(w, Path.Combine(dir, "win_area_18.png"));
    }
}
