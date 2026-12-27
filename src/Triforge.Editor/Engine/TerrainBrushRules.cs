namespace Triforge.Editor.Engine;

/// <summary>Nine sampled tiles supply corners, edges and centre; four optional tiles supply inward corners. No UI dependency.</summary>
public static class TerrainBrushRules
{
    // 3 x 3: existing outer corners, edges and centre. 5 x 3: the same block,
    // plus an optional 2 x 2 block of inward corners (TL, TR / BL, BR) at its right.
    // The two unused bottom-right tiles are ignored.
    public static bool IsSample(int[,] sample)
    {
        if (sample.GetLength(0) != 3 || sample.GetLength(1) is not (3 or 5)) return false;
        for (int y=0;y<3;y++)
            for (int x=0;x<3;x++)
                if (sample[y,x]<0) return false;
        if (HasInner(sample))
            for (int y=0;y<2;y++)
                for (int x=3;x<5;x++)
                    if (sample[y,x]<0) return false;
        return true;
    }

    public static bool HasInner(int[,] sample) => sample.GetLength(0)==3 && sample.GetLength(1)==5;

    public static int[,] OuterSample(int[,] sample)
    {
        var outer=new int[3,3];
        for(int y=0;y<3;y++)for(int x=0;x<3;x++)outer[y,x]=sample[y,x];
        return outer;
    }

    public static string OuterId(int[,] sample) => string.Join(",",OuterSample(sample).Cast<int>());

    // Preserve the old nine-number signature, and omit the unused two cells from an extended sample.
    public static string SampleId(int[,] sample) => !HasInner(sample) ? OuterId(sample) :
        OuterId(sample)+","+string.Join(",",new[]{ sample[0,3],sample[0,4],sample[1,3],sample[1,4] });

    public static int TileAt(int[,] sample, IReadOnlySet<(int X, int Y)> occupied, int x, int y)
    {
        int col = !occupied.Contains((x - 1, y)) ? 0 : !occupied.Contains((x + 1, y)) ? 2 : 1;
        int row = !occupied.Contains((x, y - 1)) ? 0 : !occupied.Contains((x, y + 1)) ? 2 : 1;
        if(HasInner(sample) && row==1 && col==1)
        {
            int missing=0, ix=0, iy=0;
            for(int dy=-1;dy<=1;dy+=2)for(int dx=-1;dx<=1;dx+=2)
                if(!occupied.Contains((x+dx,y+dy))){missing++;ix=dx;iy=dy;}
            // A single absent diagonal is a concave corner. Multiple absent diagonals need
            // compound artwork not supplied by this sample; use the plain centre instead.
            if(missing==1)return sample[iy<0?0:1,ix<0?3:4];
        }
        return sample[row, col];
    }

    /// <summary>Grow a clipped 3 x 3 patch and recompute only new cells and their occupied neighbors.</summary>
    public static List<(int X, int Y, int Tile)> Grow(int[,] sample, HashSet<(int X, int Y)> occupied,
        int x, int y, int width, int height)
    {
        if (!IsSample(sample)) throw new ArgumentException("Terrain needs a 3 x 3 or extended 5 x 3 sample.", nameof(sample));
        var dirty = new HashSet<(int X, int Y)>();
        for (int ty = Math.Max(0, y); ty < Math.Min(height, y + 3); ty++)
            for (int tx = Math.Max(0, x); tx < Math.Min(width, x + 3); tx++)
            {
                bool added=occupied.Add((tx,ty));
                if(!added && !HasInner(sample)) continue;
                dirty.Add((tx, ty));
                dirty.Add((tx - 1, ty)); dirty.Add((tx + 1, ty));
                dirty.Add((tx, ty - 1)); dirty.Add((tx, ty + 1));
                if(HasInner(sample))
                {
                    // A corner depends on the diagonals, too. Re-evaluate old
                    // corners when a diagonal is painted or an older 3 x 3 patch refined.
                    dirty.Add((tx-1,ty-1)); dirty.Add((tx+1,ty-1));
                    dirty.Add((tx-1,ty+1)); dirty.Add((tx+1,ty+1));
                }
            }
        return dirty.Where(p => (uint)p.X < (uint)width && (uint)p.Y < (uint)height && occupied.Contains(p))
            .OrderBy(p => p.Y).ThenBy(p => p.X)
            .Select(p => (p.X, p.Y, TileAt(sample, occupied, p.X, p.Y))).ToList();
    }
}
