namespace Triforge.Editor.Engine;

/// <summary>Nine sampled tiles supply corners, edges and centre; independent of the editor UI.</summary>
public static class TerrainBrushRules
{
    public static bool IsSample(int[,] sample) =>
        sample.GetLength(0) == 3 && sample.GetLength(1) == 3 && sample.Cast<int>().All(t => t >= 0);

    public static int TileAt(int[,] sample, IReadOnlySet<(int X, int Y)> occupied, int x, int y)
    {
        int col = !occupied.Contains((x - 1, y)) ? 0 : !occupied.Contains((x + 1, y)) ? 2 : 1;
        int row = !occupied.Contains((x, y - 1)) ? 0 : !occupied.Contains((x, y + 1)) ? 2 : 1;
        return sample[row, col];
    }

    /// <summary>Grow a clipped 3 x 3 patch and recompute only new cells and their occupied neighbors.</summary>
    public static List<(int X, int Y, int Tile)> Grow(int[,] sample, HashSet<(int X, int Y)> occupied,
        int x, int y, int width, int height)
    {
        if (!IsSample(sample)) throw new ArgumentException("Terrain needs a filled 3 x 3 sample.", nameof(sample));
        var dirty = new HashSet<(int X, int Y)>();
        for (int ty = Math.Max(0, y); ty < Math.Min(height, y + 3); ty++)
            for (int tx = Math.Max(0, x); tx < Math.Min(width, x + 3); tx++)
            {
                if (!occupied.Add((tx, ty))) continue;
                dirty.Add((tx, ty));
                dirty.Add((tx - 1, ty)); dirty.Add((tx + 1, ty));
                dirty.Add((tx, ty - 1)); dirty.Add((tx, ty + 1));
            }
        return dirty.Where(p => (uint)p.X < (uint)width && (uint)p.Y < (uint)height && occupied.Contains(p))
            .OrderBy(p => p.Y).ThenBy(p => p.X)
            .Select(p => (p.X, p.Y, TileAt(sample, occupied, p.X, p.Y))).ToList();
    }
}
