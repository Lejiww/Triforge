using Avalonia;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--safety</c> (the plan's phase 0, nothing lost): on a copy of the game data, tiles painted then Test here (the
/// changes still said unsaved), the work kept aside (the recovery copy), saved (a backup of the files as they were, the
/// recovery dropped), saved six times (five backups kept), painted and undone then saved (the pieces painting made
/// taken away again), a save cut off half way (put back from the backup), an events file that cannot be read (kept,
/// never written over), Save as (a whole copy, its rom.json, no backups carried).
/// </summary>
internal static partial class SelfTest
{
    private static void Safety(MainWindow w, string folder, Action<string> Log)
    {
        void Check(string what, bool ok) => Log($"safety: {(ok ? "OK" : "FAILED")} {what}");
        void Settle() { for (int i = 0; i < 400 && (i < 20 || w.RoomBusy); i++) Pump(Task.Delay(25)); }
        MainWindow.RecoveryRoot = Path.Combine(folder, "recovery");
        string data = w.DataPath, dir = Path.GetDirectoryName(data)!, backups = Path.Combine(dir, "backups");
        var area = Find(w.Maps, MapKind.Area, 0x2c);
        w.Select(area); Pump(w.Open(area)); Settle();
        int pieces0 = w.PieceCount;

        // a stroke of a tile not of this area's groups: new pieces made
        void Paint(int tile, int x, int y)
        {
            w.SetTool(PaintTool.Pencil);
            w.TestBrush(tile);
            w.MapGrid.TestPress(new PixelPoint(x, y), false);
            w.MapGrid.TestRelease(new PixelPoint(x, y));
        }
        Paint(0x0a, 3, 3);
        Check("a stroke: changes to save", w.Unsaved);
        Check("a stroke: new pieces of 2 x 2 tiles", w.PieceCount > pieces0);

        w.PrepareTest(Path.Combine(folder, "testhere"));
        Check("Test here: the changes still to save", w.Unsaved);

        Check("the work kept aside", w.KeepRecovery() && File.Exists(Path.Combine(w.TestRecoveryFolder, Path.GetFileName(data))));
        byte[] before = File.ReadAllBytes(data);
        Check("saved", w.Save());
        Check("saved: nothing left to save", !w.Unsaved);
        Check("saved: the recovery dropped", !Directory.Exists(w.TestRecoveryFolder));
        Check("saved: no save under way left", !Directory.Exists(Path.Combine(dir, ".saving")));
        var kept = Directory.GetDirectories(backups);
        Check("saved: a backup of the file as it was", kept.Length == 1 && File.ReadAllBytes(Path.Combine(kept[0], Path.GetFileName(data))).AsSpan().SequenceEqual(before));
        Check("saved: the file changed", !File.ReadAllBytes(data).AsSpan().SequenceEqual(before));

        for (int i = 0; i < 6; i++) { Paint(0x0a + i % 2 * 2, 4 + i, 4); w.Save(); }
        Check($"six saves more: {Directory.GetDirectories(backups).Length} backups kept (5)", Directory.GetDirectories(backups).Length == 5);

        // painted back as it was (undo), saved: the pieces painting made are taken away
        while (w.CanUndoNow) w.Undo();
        w.Save();
        Check($"undone and saved: the pieces back to the game's ({w.PieceCount} = {pieces0})", w.PieceCount == pieces0);

        // a save cut off: the staging folder there, the game data moved to a backup, not put back
        string staging = Path.Combine(dir, ".saving"), cut = Path.Combine(backups, "9999-12-31_23-59-59");
        Directory.CreateDirectory(staging); Directory.CreateDirectory(cut);
        byte[] good = File.ReadAllBytes(data);
        File.Move(data, Path.Combine(cut, Path.GetFileName(data)));
        string said = w.TestRepair();
        Check("a save cut off: put back from the backup", said != null && File.Exists(data) && File.ReadAllBytes(data).AsSpan().SequenceEqual(good) && !Directory.Exists(staging));
        Directory.Delete(cut, true);

        // an events file that cannot be read: kept as it is, never written over
        string events = Path.Combine(dir, "zelda3_events.json");
        File.WriteAllText(events, "{ this is not json");
        string told = w.TestCheckSideFiles();
        Check("an events file that cannot be read: told", told != null && w.BookBroken);
        Check("an events file that cannot be read: a copy kept", Directory.GetFiles(dir, "zelda3_events.json.broken-*").Length == 1);
        Paint(0x0a, 6, 6); w.Save();
        Check("an events file that cannot be read: not written over by a save", File.ReadAllText(events) == "{ this is not json");
        File.Delete(events);
        foreach (var f in Directory.GetFiles(dir, "*.broken-*")) File.Delete(f);

        // Save as: a whole copy, its own rom.json, no backups
        Paint(0x0c, 7, 7);
        Check("Save as", w.SaveAs("Safety copy"));
        string dir2 = Path.GetDirectoryName(w.DataPath)!;
        Check("Save as: a new folder with the game data", dir2 != dir && File.Exists(w.DataPath));
        Check("Save as: its rom.json says changed", File.ReadAllText(Path.Combine(dir2, "rom.json")).Contains("\"edited\": true"));
        Check("Save as: no backups carried", !Directory.Exists(Path.Combine(dir2, "backups")));
        Check("Save as: nothing left to save", !w.Unsaved);
        Log("safety: done");
    }
}
