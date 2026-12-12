using Triforge.Api;
using System.Diagnostics;
using Avalonia;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--journal</c> (the plan's phase 1, one journal): on a copy of the game data, 300 changes at random on five maps
/// (three areas, two rooms: tiles painted, sprites and secrets put, a setting changed, a room's pieces put, moved,
/// deleted, its sprites; the switches' names, a text) - then 300 Ctrl+Z, each going back to its map: the game data the
/// same to the byte as read, no map marked changed; 300 Ctrl+Y: the same bytes as after the changes; undone again and
/// saved: the file on the disk the same bytes as the one read.
/// </summary>
internal static partial class SelfTest
{
    private static void JournalTest(MainWindow w, string folder, Action<string> Log)
    {
        void Check(string what, bool ok) => Log($"journal: {(ok ? "OK" : "FAILED")} {what}");
        // the assets two game datas differ in
        string Diff(byte[] a, byte[] b)
        {
            string pa = Path.Combine(folder, "a.dat"), pb = Path.Combine(folder, "b.dat");
            File.WriteAllBytes(pa, a); File.WriteAllBytes(pb, b);
            var fa = new GameDataFile(pa); var fb = new GameDataFile(pb);
            return string.Join(", ", fa.Names.Where(n => !fa.Get(n).AsSpan().SequenceEqual(fb.Get(n))).Select(n => $"{n} ({fa.Get(n).Length}/{fb.Get(n).Length})"));
        }
        void Settle() { for (int i = 0; i < 600 && (i < 3 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        string data = w.DataPath;
        byte[] read = File.ReadAllBytes(data);
        var rnd = new Random(1234);
        var maps = new[] { Find(w.Maps, MapKind.Area, 0x2c), Find(w.Maps, MapKind.Area, 0x18), Find(w.Maps, MapKind.Area, 0x40), Find(w.Maps, MapKind.Room, 0x104), Find(w.Maps, MapKind.Room, 0x12) };
        var kinds = new Dictionary<string, int>();
        var sw = Stopwatch.StartNew();
        int tries = 0;
        while (w.JournalCount < 300 && tries++ < 3000)
        {
            var m = maps[rnd.Next(maps.Length)];
            if (w.OpenMap != m) { w.Select(m); Pump(w.Open(m)); Settle(); }
            int before = w.JournalCount;
            string kind;
            int r = rnd.Next(10);
            if (r == 9) { kind = "names"; int n = rnd.Next(1, 30); w.TestBook(b => { while (b.Switches.Count < n) b.Switches.Add(""); b.Switches[n - 1] = "Switch " + rnd.Next(1000); }); }
            else if (r == 8) { kind = "text"; int i = rnd.Next(1, 40); w.TestText(i, w.TextsModel.Get(i) == "Hello" ? "Hello there" : "Hello"); }
            else if (m.Kind == MapKind.Area)
            {
                int size = MapCatalog.IsLarge(m.Id) ? 64 : 32;
                var c = new PixelPoint(rnd.Next(2, size - 2), rnd.Next(2, size - 2));
                switch (r % 4)
                {
                    case 0: case 1:
                        kind = "paint";
                        w.SetTool(PaintTool.Pencil);
                        w.TestBrush(w.TileAt(rnd.Next(size), rnd.Next(size)));
                        w.MapGrid.TestPress(c, false);
                        w.MapGrid.TestDrag(new PixelPoint(c.X + 1, c.Y));
                        w.MapGrid.TestRelease(new PixelPoint(c.X + 1, c.Y));
                        break;
                    case 2: kind = "sprite"; w.ShowTab(SideTab.Edit); w.TestAdd(EventKind.Sprite, c); break;
                    default: kind = "setting"; w.TestSetting("kOverworldBgPalettes", m.Id & 0x7f, (byte)rnd.Next(0, 20)); break;
                }
            }
            else
            {
                w.SetEventMode(false);
                Settle();
                var c = new PixelPoint(rnd.Next(4, 28), rnd.Next(4, 28));
                var objects = w.RoomItems.Where(i => i.Kind == RoomItemKind.Object).ToList();
                switch (r % 4)
                {
                    case 0: kind = "piece put"; w.TestPut(w.RoomPieces.First(p => p.Family == 3 && p.Id == 0x2f), c, 0); break;
                    case 1: kind = "piece moved"; if (objects.Count > 0) w.TestMove(objects[rnd.Next(objects.Count)], rnd.Next(-2, 3), rnd.Next(-2, 3)); break;
                    case 2: kind = "piece deleted"; if (objects.Count > 3) w.TestDelete(objects[rnd.Next(objects.Count)]); break;
                    default: kind = "room sprite"; w.SetEventMode(true); Settle(); w.TestAddRoomSprite(c); break;
                }
            }
            Settle();
            if (w.JournalCount > before) kinds[kind] = kinds.GetValueOrDefault(kind) + 1;
        }
        Log($"journal: {w.JournalCount} steps in {sw.ElapsedMilliseconds} ms ({string.Join(", ", kinds.Select(k => $"{k.Value} {k.Key}"))}), {w.MarkedMaps} maps marked changed, unsaved {w.Unsaved}");
        byte[] done = w.TestBytes();
        Check("the changes changed the game data", !done.AsSpan().SequenceEqual(read));

        sw.Restart();
        int undone = 0;
        while (w.JournalAt > 0) { Pump(w.UndoStep(true)); Settle(); undone++; }
        Log($"journal: {undone} undone in {sw.ElapsedMilliseconds} ms");
        var back = w.TestBytes();
        Check($"all undone: the game data the same to the byte as read {Diff(read, back)}", back.AsSpan().SequenceEqual(read));
        Check($"all undone: no map marked changed ({w.MarkedMaps}), nothing to save", w.MarkedMaps == 0 && !w.Unsaved);
        Snap(w, Path.Combine(folder, "journal_undone.png"));

        int redone = 0;
        while (w.JournalAt < w.JournalCount) { Pump(w.UndoStep(false)); Settle(); redone++; }
        var again = w.TestBytes();
        Check($"all done again ({redone}): the same bytes as after the changes {Diff(done, again)}", again.AsSpan().SequenceEqual(done));
        Check("done again: changes to save", w.Unsaved && w.MarkedMaps > 0);

        while (w.JournalAt > 0) { Pump(w.UndoStep(true)); Settle(); }
        w.Save();
        Check("undone again and saved: the file on the disk the same bytes as read", File.ReadAllBytes(data).AsSpan().SequenceEqual(read));
        Log("journal: done");
    }
}
