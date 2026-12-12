using System.Text.Json;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--mockrooms</c>: the real pictures a mockup of the rooms' editor needs (the plan's phase 3): a dungeon's floors
/// (each room as the game draws it, at its place on the game's grid, its stairs and holes), and rooms layer by layer
/// (both, the main one, the other), what each tile is to Link, their pieces with their names and frames.
/// </summary>
internal static partial class SelfTest
{
    private static void MockRooms(MainWindow w, string folder, Action<string> Log)
    {
        string dir = Path.Combine(folder, "mock");
        Directory.CreateDirectory(dir);
        // Eastern Palace: the dungeon of its entrance's room
        int dungeon = MapCatalog.FloorOf[0xc9].Dungeon;
        var floors = MapCatalog.FloorOf.Where(p => p.Value.Dungeon == dungeon).GroupBy(p => p.Value.Floor).OrderBy(g => g.Key)
            .Select(g => new
            {
                Floor = g.Key,
                Rooms = g.Select(p => p.Key).OrderBy(r => r).Select(r => new
                {
                    Id = r, X = r & 15, Y = r >> 4, Name = MapCatalog.Title(r),
                    Ways = MapCatalog.RealWays(r).Select(x => new { x.Way, To = x.Room }).ToList(),
                }).ToList(),
            }).ToList();
        foreach (var f in floors)
            foreach (var r in f.Rooms)
            {
                var pic = Pump2(GameEngine.Room(r.Id));
                if (pic?.Picture != null) SavePng(Bitmaps.From(pic.Picture), Path.Combine(dir, $"room_{r.Id:X3}.png"));
            }
        File.WriteAllText(Path.Combine(dir, "floors.json"), JsonSerializer.Serialize(floors, new JsonSerializerOptions { WriteIndented = true }));
        Log($"mockrooms: {floors.Count} floors, {floors.Sum(f => f.Rooms.Count)} rooms");

        // rooms layer by layer, their tiles to Link, their pieces
        foreach (int room in new[] { 0xc9, 0xa9, 0xd8 })
        {
            var drawn = Pump2(GameEngine.Room(room));
            if (drawn?.Picture != null)
            {
                SavePng(Bitmaps.From(drawn.Picture), Path.Combine(dir, $"layer_{room:X3}_all.png"));
                SavePng(Bitmaps.From(drawn.Main), Path.Combine(dir, $"layer_{room:X3}_main.png"));
                SavePng(Bitmaps.From(drawn.Other), Path.Combine(dir, $"layer_{room:X3}_other.png"));
                File.WriteAllBytes(Path.Combine(dir, $"attr_{room:X3}.bin"), drawn.Attributes);
            }
            var node = Find(w.Maps, MapKind.Room, room);
            w.Select(node); Pump(w.Open(node));
            for (int i = 0; i < 400 && w.RoomBusy; i++) Pump(Task.Delay(10));
            var items = w.RoomItems.Select(i => new { Kind = i.Kind.ToString(), i.Layer, i.Index, i.X, i.Y, i.W, i.H, i.Name }).ToList();
            var evs = w.OpenEvents.Select(e => new { Kind = e.Kind.ToString(), e.Px, e.Py, e.Title, e.Detail }).ToList();
            File.WriteAllText(Path.Combine(dir, $"items_{room:X3}.json"), JsonSerializer.Serialize(new { Room = room, Name = MapCatalog.Title(room), Items = items, Events = evs }, new JsonSerializerOptions { WriteIndented = true }));
            Snap(w, Path.Combine(dir, $"win_{room:X3}.png"));
            Log($"mockrooms: room {room:X3} {MapCatalog.Title(room)}: {items.Count} pieces, {evs.Count} events");
        }
        // every piece of the game in the look that uses it most (to name them)
        string pd = Path.Combine(dir, "pieces");
        Directory.CreateDirectory(pd);
        var all = Pump2(RoomLook.AllPieces());
        var rows = new List<object>();
        foreach (var p in all)
        {
            var pic = Pump2(GameEngine.Run(() => Triforge.Api.Game.Graphics.Object(p.Room, p.Family, p.Id, p.Sx, p.Sy, 0)));
            string file = $"{p.Family}_{p.Id:X2}.png";
            if (!pic.IsEmpty)
            {
                var b = new Picture(pic.W * 8, pic.H * 8);
                for (int i = 0; i < pic.Rgba.Length; i++) { uint c = pic.Rgba[i]; b.Bgra[i * 4] = (byte)(c >> 16); b.Bgra[i * 4 + 1] = (byte)(c >> 8); b.Bgra[i * 4 + 2] = (byte)c; b.Bgra[i * 4 + 3] = (byte)(c >> 24); }
                SavePng(Bitmaps.From(b), Path.Combine(pd, file));
            }
            rows.Add(new { p.Family, Id = p.Id, p.Sx, p.Sy, p.Room, p.Count, p.Name, File = pic.IsEmpty ? null : file, W = pic.W, H = pic.H });
        }
        File.WriteAllText(Path.Combine(dir, "pieces.json"), JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true }));
        Log($"mockrooms: {all.Count} pieces of the game");
        int free = Enumerable.Range(0, MapCatalog.RoomCount).Count(r => MapCatalog.Title(r).StartsWith("Room "));
        Log($"mockrooms: rooms the game does not use (named by number): {free}");
    }

    private static T Pump2<T>(Task<T> t) { Pump(t); return t.Result; }
}
