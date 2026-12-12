using System;
using System.Collections.Generic;

namespace Triforge.Host.Rendering;

/// <summary>
/// The real world map's land past the world's edges, down to its shore (<see cref="WorldMapArt"/>): the world in a
/// texture <see cref="Margin"/> pixels wider on each side, transparent where the sea is (0xAABBGGRR).
/// <list type="number">
/// <item>Past each edge the world goes on mirrored across it, as far as the edge's reach there
/// (<see cref="WorldMapShores"/>, a little ragged): enough to finish what the edge cuts (a tree, a hill, a cliff).</item>
/// <item>The sea then comes in over the flat ground (grass, sand, a path: a color alike all around) up to
/// <see cref="kInland"/> pixels inside that line, and over the black sky (Death Mountain's) wherever it reaches, but never
/// into a shape (a tree, a rock, a cliff, a wall): the shore goes round them, each one whole.</item>
/// <item>A beach on the sea's side of the shore, wet at the water; the game's own water past the edge is the sea.</item>
/// </list>
/// </summary>
internal static class WorldMapCoast
{
    public const int WorldSize = 4096, Margin = 512, TextureSize = WorldSize + 2 * Margin;
    private const int kInland = 40;   // how far inside the line the sea may come over flat ground

    // what a pixel is: land, the sea (a beach may lie on it), the sea where the game's water or sky was (no beach)
    private const byte kLand = 0, kSea = 1, kOpenSea = 2;

    public static uint[] Extend(uint[] world, int w)
    {
        const int n = TextureSize;
        bool dark = w == 1;
        var reach = Reaches(w);
        var px = new uint[n * n];
        var kind = new byte[n * n];
        var shore = new float[n * n];   // how far inside the line (reach - distance past the edge), > 0 on the land
        // 1. the world, mirrored past the edges as far as their reach
        for (int y = 0; y < n; y++)
        {
            int wy = y - Margin;
            int sy = wy < 0 ? -wy - 1 : wy >= WorldSize ? 2 * WorldSize - 1 - wy : wy;
            int cy = Math.Clamp(wy, 0, WorldSize - 1);
            for (int x = 0; x < n; x++)
            {
                int wx = x - Margin;
                int sx = wx < 0 ? -wx - 1 : wx >= WorldSize ? 2 * WorldSize - 1 - wx : wx;
                int cx = Math.Clamp(wx, 0, WorldSize - 1);
                int i = y * n + x;
                float s = Math.Min(Math.Min(reach[0][cx] + wy, reach[1][cx] - (wy - WorldSize + 1)),
                                   Math.Min(reach[2][cy] + wx, reach[3][cy] - (wx - WorldSize + 1)));
                shore[i] = s;
                uint c = world[sy * WorldSize + sx];
                px[i] = c | 0xff000000;
                if (s <= 0)
                    kind[i] = kSea;
                else if (sx != wx || sy != wy ? IsWater(c) : false)
                    kind[i] = kOpenSea;
            }
        }
        // 2. the shapes the line cuts go whole: each piece of the picture inside its outline (a tree's crown, a rock, a
        // roof...) that reaches past the line and is small enough to be one thing, then the outlines left alone
        RemoveCutShapes(px, kind, shore, n);
        // 3. the sea over the flat ground and the black sky, round every shape
        var queue = new Queue<int>();
        for (int y = 1; y < n - 1; y++)
            for (int x = 1; x < n - 1; x++)
            {
                int i = y * n + x;
                if (kind[i] != kLand && (kind[i - 1] == kLand || kind[i + 1] == kLand || kind[i - n] == kLand || kind[i + n] == kLand))
                    queue.Enqueue(i);
            }
        while (queue.Count > 0)
        {
            int i = queue.Dequeue();
            int x = i % n, y = i / n;
            if (x < 2 || y < 2 || x >= n - 2 || y >= n - 2)
                continue;
            foreach (int j in new[] { i - 1, i + 1, i - n, i + n })
            {
                if (kind[j] != kLand)
                    continue;
                uint c = px[j];
                if ((c & 0xffffff) == 0)
                    kind[j] = kOpenSea;   // the sky
                else if (shore[j] < kInland && IsFlat(px, j, n))
                    kind[j] = kSea;
                else
                    continue;
                queue.Enqueue(j);
            }
        }
        // the flat ground's specks (a tuft of grass, a pebble) left alone in the sea go too
        for (int pass = 0; pass < 2; pass++)
            for (int y = 1; y < n - 1; y++)
                for (int x = 1; x < n - 1; x++)
                {
                    int i = y * n + x;
                    if (kind[i] != kLand || shore[i] >= kInland + 4)
                        continue;
                    int sea = 0;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                            if (kind[i + dy * n + dx] != kLand) sea++;
                    if (sea >= 5)
                        kind[i] = kSea;
                }
        // 4. the beach: the sea within a few pixels of the land, wet at the water
        uint sand = dark ? 0xff5f7896u : 0xff80c0d8u, wetSand = dark ? 0xff4a5e78u : 0xff6098b0u;
        var dist = new byte[n * n];
        var front = new List<int>();
        for (int y = 1; y < n - 1; y++)
            for (int x = 1; x < n - 1; x++)
            {
                int i = y * n + x;
                if (kind[i] == kSea && (kind[i - 1] == kLand || kind[i + 1] == kLand || kind[i - n] == kLand || kind[i + n] == kLand))
                {
                    dist[i] = 1;
                    front.Add(i);
                }
            }
        for (byte d = 2; d <= 9 && front.Count > 0; d++)
        {
            var next = new List<int>();
            foreach (int i in front)
                foreach (int j in new[] { i - 1, i + 1, i - n, i + n })
                    if (j > n && j < n * (n - 1) && kind[j] == kSea && dist[j] == 0)
                    {
                        dist[j] = d;
                        next.Add(j);
                    }
            front = next;
        }
        for (int i = 0; i < px.Length; i++)
        {
            if (kind[i] == kLand)
                continue;
            if (dist[i] == 0)
            {
                px[i] = 0;
                continue;
            }
            int x = i % n, y = i / n;
            int width = 3 + (int)(5 * Fbm(x / 40.0 + 17, y / 40.0 + 17));
            px[i] = dist[i] > width ? 0 : dist[i] > width - 2 ? wetSand : sand;
        }
        return px;
    }

    private const uint kOutline = 0x292929;   // the game's outlines (41, 41, 41)
    private const int kBand = 120, kShapeMax = 6000, kGroundMin = 1500;
    private const int kGrace = 24;   // how far past the line a shape the line grazes may still reach

    // The shapes near the line (within kBand of it): the pieces of the picture parted by the outlines and the ground
    // (wide flat stretches of one color, the grass, the forest's floor). A piece mostly past the line goes to the sea
    // whole; one mostly inside it stays whole, even its part past the line (a crown the line grazes); a piece too big
    // to be one shape is cut by the line as it is. Then each outline stays only beside land.
    private static void RemoveCutShapes(uint[] px, byte[] kind, float[] shore, int n)
    {
        var label = new int[n * n];
        var ground = new bool[n * n];
        var piece = new List<int>();
        var stack = new Stack<int>();
        // the ground: the flat stretches of one color, wide or going on inland
        int next = 0;
        for (int start = 0; start < px.Length; start++)
        {
            if (label[start] != 0 || !InBand(start) || Edge(start) || !IsFlat(px, start, n))
                continue;
            uint c = px[start] & 0xffffff;
            bool wide = Flood(start, ++next, j => (px[j] & 0xffffff) == c && IsFlat(px, j, n));
            if (wide || piece.Count >= kGroundMin)
                foreach (int i in piece)
                    ground[i] = true;
        }
        Array.Clear(label);
        next = 0;
        for (int start = 0; start < px.Length; start++)
        {
            if (label[start] != 0 || !InBand(start) || Separates(start))
                continue;
            bool wide = Flood(start, ++next, j => !Separates(j));
            if (wide || piece.Count > kShapeMax)
                continue;
            int past = 0;
            foreach (int i in piece)
                if (shore[i] <= 0) past++;
            byte to = past * 5 > piece.Count * 2 ? kSea : kLand;   // more than 40 % past the line: the sea
            foreach (int i in piece)
                if (kind[i] != kOpenSea) kind[i] = to == kLand && shore[i] < -kGrace ? kSea : to;
        }
        // the outlines: land beside land (not beside the ground past the line, which the sea will take)
        var keep = new List<int>();
        for (int y = 1; y < n - 1; y++)
            for (int x = 1; x < n - 1; x++)
            {
                int i = y * n + x;
                if ((px[i] & 0xffffff) != kOutline || !InBand(i))
                    continue;
                bool held = false;
                for (int dy = -1; dy <= 1 && !held; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int j = i + dy * n + dx;
                        if (kind[j] == kLand && (px[j] & 0xffffff) != kOutline && !(ground[j] && shore[j] <= 0)) { held = true; break; }
                    }
                if (held != (kind[i] == kLand))
                    keep.Add(held ? i : -i - 1);
            }
        foreach (int k in keep)
            kind[k >= 0 ? k : -k - 1] = k >= 0 ? kLand : kSea;
        // the islands left off the shore (bits of the shapes gone): small land not joined to the land inland
        Array.Clear(label);
        next = 0;
        for (int start = 0; start < px.Length; start++)
        {
            if (label[start] != 0 || !InBand(start) || Edge(start) || kind[start] != kLand)
                continue;
            if (!Flood(start, ++next, j => kind[j] == kLand) && piece.Count < kShapeMax)
                foreach (int i in piece)
                    kind[i] = kSea;
        }

        // fills `piece` with the band's pixels joined to start that `joins` lets in; true when it reaches inland
        bool Flood(int start, int id, Func<int, bool> joins)
        {
            piece.Clear();
            bool wide = false;
            stack.Push(start);
            label[start] = id;
            while (stack.Count > 0)
            {
                int i = stack.Pop();
                piece.Add(i);
                wide |= shore[i] >= kBand - 1;
                foreach (int j in new[] { i - 1, i + 1, i - n, i + n })
                    if (label[j] == 0 && InBand(j) && !Edge(j) && joins(j))
                    {
                        label[j] = id;
                        stack.Push(j);
                    }
            }
            return wide;
        }
        bool InBand(int i) => shore[i] > -kBand && shore[i] < kBand;
        bool Edge(int i) => i % n < 2 || i % n >= n - 2 || i < 2 * n || i >= px.Length - 2 * n;
        bool Separates(int i) => Edge(i) || ground[i] || (px[i] & 0xffffff) == kOutline;
    }

    // Each edge's reach along it (pixels), with a little raggedness.
    private static float[][] Reaches(int w)
    {
        var r = new float[4][];
        for (int e = 0; e < 4; e++)
        {
            var pts = WorldMapShores.Of(w, e);
            r[e] = new float[WorldSize];
            for (int s = 0, k = 0; s < WorldSize; s++)
            {
                while (k + 2 < pts.Length - 1 && s > pts[k + 2])
                    k += 2;
                float v = s <= pts[0] ? pts[1] : s >= pts[^2] ? pts[^1]
                        : pts[k + 1] + (pts[k + 3] - pts[k + 1]) * (s - pts[k]) / (float)Math.Max(1, pts[k + 2] - pts[k]);
                r[e][s] = v + (float)((ValueNoise(s / 20.0, e * 13.0) - 0.5) * 8);
            }
        }
        return r;
    }

    // The game's water: blue above all.
    private static bool IsWater(uint c)
    {
        int r = (int)(c & 0xff), g = (int)(c >> 8 & 0xff), b = (int)(c >> 16 & 0xff);
        return b > r + 40 && b > g + 8;
    }

    // Flat ground: most of the 5 x 5 pixels around are of its very color.
    private static bool IsFlat(uint[] px, int i, int n)
    {
        uint c = px[i] & 0xffffff;
        int same = 0;
        for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
                if ((px[i + dy * n + dx] & 0xffffff) == c) same++;
        return same >= 16;
    }

    // Smooth noise 0-1 (three octaves of value noise).
    public static double Fbm(double x, double y) =>
        ValueNoise(x, y) * 0.6 + ValueNoise(x * 2.3 + 5.1, y * 2.3 + 1.7) * 0.28 + ValueNoise(x * 5.1 + 9.3, y * 5.1 + 3.9) * 0.12;

    private static double ValueNoise(double x, double y)
    {
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
        double fx = x - ix, fy = y - iy;
        fx = fx * fx * (3 - 2 * fx);
        fy = fy * fy * (3 - 2 * fy);
        double a = Hash(ix, iy), b = Hash(ix + 1, iy), c = Hash(ix, iy + 1), d = Hash(ix + 1, iy + 1);
        return (a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy;
    }

    private static double Hash(int x, int y)
    {
        uint h = (uint)(x * 374761393 + y * 668265263);
        h = (h ^ (h >> 13)) * 1274126177;
        return ((h ^ (h >> 16)) & 0xffffff) / (double)0xffffff;
    }
}
