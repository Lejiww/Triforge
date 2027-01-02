using Triforge.Api;

namespace Triforge.Editor.Engine;

/// <summary>A thing of the game's maps, whole (a tree, a house, a rock): its tiles, -1 where it leaves the ground as it is.</summary>
public sealed record MapObject(int[,] Stamp, string Kind, int Count);

/// <summary>A heading of the tile palette and its tiles, in the game's order of its tiles.</summary>
public sealed record TileSection(string Name, List<int> Tiles)
{
    /// <summary>The project's tileset it shows (0: the game's tiles).</summary>
    public int Set { get; init; }
}

/// <summary>
/// The palette of an overworld area, sorted for a person: the objects of the game's maps drawn with the same graphics
/// (each group of tiles that are not plain ground, joined by their sides - a tree, a house, a rock -, found in every area
/// of that look, kept once, by kind, the most common first) and its single tiles under headings by what the game does
/// with them (ground, tall grass, water, ledges, bushes and rocks, doors and stairs, holes, walls and the rest).
/// Read from the game's own data (its maps, its tiles' behaviors); call on the engine's thread.
/// </summary>
public static class Palette
{
    public static readonly string[] ObjectKinds = { "Trees & big things", "Buildings & doors", "Bushes & rocks", "Water", "Ledges & cliffs", "Small things" };
    private static readonly string[] kSections = { "Ground", "Tall grass & soft ground", "Water", "Ledges", "Bushes & rocks", "Doors & stairs", "Holes", "Walls, trees & buildings", "Special" };

    private static readonly Dictionary<int, List<MapObject>> s_objects = new();
    private static readonly Dictionary<int, int[]> s_behaviors = new();

    /// <summary>The tiles' behaviors read again (their types changed in the editor).</summary>
    public static void Forget() => s_behaviors.Clear();

    private static int[] Behaviors(int tile)
    {
        if (!s_behaviors.TryGetValue(tile, out var b)) s_behaviors[tile] = b = Game.World.Overworld.Map16Behaviors(tile);
        return b;
    }

    // walkable ground: plain, tall grass, the soft ground to dig
    private static bool Floor(int tile) => Behaviors(tile).All(b => b is 0x00 or 0x40 or 0x48 or 0x4a or 0x4b);

    private static bool Door(int b) => b is >= 0x80 and <= 0x8f or >= 0x1d and <= 0x1f or 0x22;
    private static bool Water(int b) => b is 0x08 or 0x09;
    private static bool Ledge(int b) => b is >= 0x28 and <= 0x2f;
    private static bool Lifted(int b) => b is >= 0x50 and <= 0x57;

    /// <summary>The single tiles of a look under their headings (empty headings left out).</summary>
    public static List<TileSection> Sections(IEnumerable<int> tiles)
    {
        var lists = kSections.Select(_ => new List<int>()).ToArray();
        foreach (int t in tiles)
        {
            var b = Behaviors(t);
            int k = b.Any(Door) ? 5
                : b.Any(Water) ? 2
                : b.Any(Ledge) ? 3
                : b.Any(Lifted) ? 4
                : b.Any(x => x == 0x20) ? 6
                : b.All(x => x == 0x00) ? 0
                : b.All(x => x is 0x00 or 0x40 or 0x04 or 0x48 or 0x4a or 0x4b) ? 1
                : b.Any(x => x is 0x01 or 0x02 or 0x03 or 0x26 or 0x43) ? 7
                : 8;
            lists[k].Add(t);
        }
        return kSections.Select((n, i) => new TileSection(n, lists[i])).Where(s => s.Tiles.Count > 0).ToList();
    }

    /// <summary>The objects of the game's areas drawn with <paramref name="look"/>'s graphics (kept once made).</summary>
    public static List<MapObject> Objects(int look, IEnumerable<int> areas)
    {
        if (s_objects.TryGetValue(look, out var known)) return known;
        var found = new Dictionary<string, (int[,] Stamp, int Count, bool Whole)>();
        var covered = new HashSet<int>();
        foreach (int a in areas)
        {
            // a large area is read whole, from its first screen (from another one it would run on into its neighbours)
            if (covered.Contains(a)) continue;
            if (MapCatalog.IsLarge(a)) covered.UnionWith(new[] { a + 1, a + 8, a + 9 });
            if (Game.World.Overworld.GameAreaLook((AreaId)a) != look) continue;
            var map = GameEngine.AreaMap(a);
            int h = map.GetLength(0), w = map.GetLength(1);
            var seen = new bool[h, w];
            for (int y0 = 0; y0 < h; y0++)
                for (int x0 = 0; x0 < w; x0++)
                {
                    if (seen[y0, x0] || Floor(map[y0, x0])) continue;
                    var cells = new List<(int X, int Y)>();
                    var q = new Queue<(int, int)>();
                    q.Enqueue((x0, y0));
                    seen[y0, x0] = true;
                    bool edge = false;
                    while (q.Count > 0)
                    {
                        var (cx, cy) = q.Dequeue();
                        cells.Add((cx, cy));
                        if (cx == 0 || cy == 0 || cx == w - 1 || cy == h - 1) edge = true;
                        foreach (var (nx, ny) in new[] { (cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1) })
                            if ((uint)nx < w && (uint)ny < h && !seen[ny, nx] && !Floor(map[ny, nx])) { seen[ny, nx] = true; q.Enqueue((nx, ny)); }
                    }
                    if (cells.Count > 160) continue;   // a cliff, a shore, a wood that runs on: not an object
                    int bx = cells.Min(c => c.X), by = cells.Min(c => c.Y);
                    int bw = cells.Max(c => c.X) - bx + 1, bh = cells.Max(c => c.Y) - by + 1;
                    if (bw > 16 || bh > 16 || edge && (bw > 6 || bh > 6)) continue;
                    var s = new int[bh, bw];
                    for (int yy = 0; yy < bh; yy++) for (int xx = 0; xx < bw; xx++) s[yy, xx] = -1;
                    foreach (var (cx, cy) in cells) s[cy - by, cx - bx] = map[cy, cx];
                    string key = string.Join(",", s.Cast<int>()) + "/" + bw;
                    // what touches the map's edge may be cut off there: only what stands whole somewhere is an object
                    found[key] = found.TryGetValue(key, out var o) ? (o.Stamp, o.Count + 1, o.Whole || !edge) : (s, 1, !edge);
                }
        }
        var list = found.Values.Where(o => o.Whole)
            .Select(o => new MapObject(o.Stamp, KindOf(o.Stamp), o.Count))
            .OrderBy(o => Array.IndexOf(ObjectKinds, o.Kind)).ThenByDescending(o => o.Count).ThenByDescending(o => o.Stamp.Length)
            .ToList();
        return s_objects[look] = list;
    }

    private static string KindOf(int[,] s)
    {
        var b = s.Cast<int>().Where(t => t >= 0).SelectMany(Behaviors).ToList();
        if (b.Any(Door)) return "Buildings & doors";
        if (b.Any(Water)) return "Water";
        if (b.Where(x => x != 0).All(Lifted)) return "Bushes & rocks";
        if (b.Any(Ledge)) return "Ledges & cliffs";
        return s.GetLength(0) >= 2 && s.GetLength(1) >= 2 ? "Trees & big things" : "Small things";
    }
}
