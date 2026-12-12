using Avalonia;
using Avalonia.Input;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--bosses</c>: each boss put by the editor's pencil away from its room - in an area (Link's House's, 2C) and in an
/// ordinary room (the Sanctuary, 12) - and each such game data written apart (bosses/XX_a, bosses/XX_r: a copy of the
/// game data's folder with the change), for the real game to play them hidden (bosses.txt: the folders and where Link
/// starts).
/// </summary>
internal static partial class SelfTest
{
    internal static readonly int[] kBossTypes = { 0x09, 0x53, 0x54, 0x7A, 0x88, 0x8C, 0x92, 0xA2, 0xBD, 0xCB, 0xCE, 0xD6 };

    private static void Bosses(MainWindow w, string folder, Action<string> Log)
    {
        void Settle() { for (int i = 0; i < 800 && (i < 6 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        var g = w.MapGrid;
        void Click(PixelPoint c) { g.TestMove(c); g.TestButton(MouseButton.Left, c); g.TestUp(c); Settle(); }
        string src = Path.GetDirectoryName(w.DataPath);
        var lines = new List<string>();
        foreach (var (kind, id, cell, start) in new[] { (MapKind.Area, 0x2c, new PixelPoint(22, 18), "a:2C:22:26"), (MapKind.Room, 0x12, new PixelPoint(30, 34), "r:12:15:24") })
        {
            var node = Find(w.Maps, kind, id);
            foreach (int t in kBossTypes)
            {
                Pump(w.Open(node)); Settle();
                int before = w.OpenEvents.Count;
                w.TestBrush(new MainWindow.PlaceBrush(MainWindow.PlaceKind.Sprite, t, $"boss {t:X2}"));
                Click(cell);
                bool put = w.OpenEvents.Count > before;
                if (t == 0xCB) { Log($"bosses: {(put ? "FAILED Trinexx put" : "OK Trinexx refused")} in {node.Name} - {w.TestBossOnlyHome(t)}"); if (put) w.TestKey(Avalonia.Input.Key.Z, KeyModifiers.Control); continue; }
                string dir = Path.Combine(folder, "bosses", $"{t:X2}_{(kind == MapKind.Area ? "a" : "r")}");
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
                Directory.CreateDirectory(dir);
                foreach (var f in Directory.GetFiles(src)) File.Copy(f, Path.Combine(dir, Path.GetFileName(f)));
                w.TestWriteInto(Path.Combine(dir, Path.GetFileName(w.DataPath)));
                lines.Add($"{t:X2} {(kind == MapKind.Area ? "a" : "r")} {dir} {start} {(put ? "put" : "NOT PUT")}");
                Log($"bosses: {t:X2} in {node.Name}: {(put ? "put" : "NOT PUT")}");
                w.TestKey(Avalonia.Input.Key.Z, KeyModifiers.Control); Settle();
            }
        }
        File.WriteAllLines(Path.Combine(folder, "bosses.txt"), lines);
    }
}
