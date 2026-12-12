using System.Text.Json;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--mockdoors</c>: the real pictures a mockup of the doors' and links' editor needs (the plan's phase 5): areas as
/// the game draws them with their events (doors, holes, ways out: where each is, where it leads), the rooms those doors
/// lead to with theirs, and the editor's window as it is today (an area, "Go to a map").
/// </summary>
internal static partial class SelfTest
{
    private static void MockDoors(MainWindow w, string folder, Action<string> Log)
    {
        string dir = Path.Combine(folder, "mockdoors");
        Directory.CreateDirectory(dir);
        var opts = new JsonSerializerOptions { WriteIndented = true };
        var rooms = new SortedSet<int>();
        object Ev(MapEvent e) => new { Kind = e.Kind.ToString(), e.Px, e.Py, e.Title, e.Detail, ToKind = e.ToKind.ToString(), e.To };
        void Settle() { for (int i = 0; i < 600 && w.RoomBusy; i++) Pump(Task.Delay(10)); Pump(Task.Delay(200)); }
        foreach (int area in new[] { 0x2c, 0x18, 0x1b })
        {
            var pic = Pump2(GameEngine.Area(area));
            if (pic?.Picture != null) SavePng(Bitmaps.From(pic.Picture), Path.Combine(dir, $"area_{area:X2}.png"));
            var node = Find(w.Maps, MapKind.Area, area);
            w.Select(node); Pump(w.Open(node)); Settle();
            var evs = w.OpenEvents.Select(Ev).ToList();
            foreach (var e in w.OpenEvents.Where(e => e.ToKind == MapKind.Room && e.To >= 0)) rooms.Add(e.To);
            File.WriteAllText(Path.Combine(dir, $"area_{area:X2}.json"), JsonSerializer.Serialize(new { Area = area, Name = node?.Name, Events = evs }, opts));
            w.FitMap(); Settle();
            Snap(w, Path.Combine(dir, $"win_area_{area:X2}.png"));
            Log($"mockdoors: area {area:X2} {node?.Name}: {evs.Count} events");
        }
        foreach (int room in rooms.Take(24))
        {
            var pic = Pump2(GameEngine.Room(room));
            if (pic?.Picture != null) SavePng(Bitmaps.From(pic.Picture), Path.Combine(dir, $"room_{room:X3}.png"));
            var node = Find(w.Maps, MapKind.Room, room);
            if (node == null) continue;
            w.Select(node); Pump(w.Open(node)); Settle();
            File.WriteAllText(Path.Combine(dir, $"room_{room:X3}.json"), JsonSerializer.Serialize(new { Room = room, Name = MapCatalog.Title(room), Events = w.OpenEvents.Select(Ev).ToList() }, opts));
        }
        Log($"mockdoors: {rooms.Count} rooms the doors lead to");
        Pump(w.TestBrowser("Houses & Caves")); Settle();
        Snap(w, Path.Combine(dir, "win_goto.png"));
    }
}
