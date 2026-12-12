namespace Triforge.Editor.Engine;

/// <summary>
/// RPG Maker's chipset for a look of the overworld: the game's objects whole (a tree, a house, a hedge, as the game's
/// maps have them) packed in rows of <see cref="Columns"/> tiles, the most used first, so a rectangle chosen in the
/// chipset is the object; then the single tiles. A cell that is not an object's own is -1: the brush keeps what is
/// under it there (the object's ground left as it is).
/// </summary>
public static class Chipset
{
    public const int Columns = 8;

    /// <summary>A part of the chipset: its name, its cells (Columns to a row, -1 for none) and the objects in it.</summary>
    public sealed record Part(string Name, int[] Cells, List<(MapObject Object, int X, int Y)> Objects);

    /// <summary>The objects of each kind packed into a part of their own (shelves, the tallest first).</summary>
    public static List<Part> Objects(IEnumerable<MapObject> objects, IEnumerable<string> kinds, int perKind = 40)
    {
        var parts = new List<Part>();
        var all = objects.ToList();
        foreach (var kind in kinds)
        {
            var list = all.Where(o => o.Kind == kind && o.Stamp.GetLength(1) <= Columns && o.Stamp.GetLength(0) <= 10).Take(perKind)
                .OrderByDescending(o => o.Stamp.GetLength(0)).ThenByDescending(o => o.Stamp.GetLength(1)).ToList();
            if (list.Count == 0) continue;
            var placed = new List<(MapObject, int, int)>();
            int x = 0, y = 0, shelf = 0;
            foreach (var o in list)
            {
                int w = o.Stamp.GetLength(1), h = o.Stamp.GetLength(0);
                if (x + w > Columns) { y += shelf; x = 0; shelf = 0; }
                placed.Add((o, x, y));
                x += w;
                shelf = Math.Max(shelf, h);
            }
            int rows = y + shelf;
            var cells = Enumerable.Repeat(-1, rows * Columns).ToArray();
            foreach (var (o, ox, oy) in placed)
                for (int yy = 0; yy < o.Stamp.GetLength(0); yy++)
                    for (int xx = 0; xx < o.Stamp.GetLength(1); xx++)
                        cells[(oy + yy) * Columns + ox + xx] = o.Stamp[yy, xx];
            parts.Add(new Part(kind, cells, placed));
        }
        return parts;
    }
}
