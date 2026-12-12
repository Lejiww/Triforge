using System;

namespace Triforge.Presentation.Hd;

/// <summary>
/// Enhancements: one tileable noise texture shared by the Water and Atmosphere passes, made once at start.
///   R, G = slope of the waves (x, y; 0.5 = flat), B = height of the waves, A = cloud density.
/// The 256x256 tile is stored with a one-texel border copied from the opposite side (258x258), so a shader that
/// wraps the coordinates itself keeps bilinear filtering seamless with clamped sampling.
/// Value noise with quintic interpolation: its slope has no creases, so lighting the waves shows no lines.
/// </summary>
internal static class EnhNoise
{
    public const int Tile = 256, Size = Tile + 2;

    public static uint[] Build()
    {
        var waves = new float[Tile * Tile];
        Add(waves, Periodic(8, 11), 0.50f);
        Add(waves, Periodic(16, 23), 0.30f);
        Add(waves, Periodic(32, 37), 0.20f);

        // Clouds: fractal noise, its coordinates bent by two other noises so the shapes billow instead of
        // showing the grid of the noise.
        var c0 = Periodic(4, 101); var c1 = Periodic(8, 103); var c2 = Periodic(16, 107); var c3 = Periodic(32, 109);
        var wx = Periodic(4, 211); var wy = Periodic(4, 223);
        var clouds = new float[Tile * Tile];
        for (int y = 0; y < Tile; y++)
            for (int x = 0; x < Tile; x++)
            {
                int i = y * Tile + x;
                float px = x + (wx[i] - 0.5f) * 48f, py = y + (wy[i] - 0.5f) * 48f;
                // Mostly the large scales: round soft clouds, a little detail on their edges.
                clouds[i] = Sample(c0, px, py) * 0.60f + Sample(c1, px, py) * 0.28f
                          + Sample(c2, px, py) * 0.09f + Sample(c3, px, py) * 0.03f;
            }
        Normalize(clouds);

        // Slopes of the waves, scaled so 2.5 standard deviations reach the full range (the rare steeper ones are
        // clamped): the 8 bits are spent where the slopes are, so lit waves show no steps.
        var sx = new float[Tile * Tile];
        var sy = new float[Tile * Tile];
        double sq = 0;
        for (int y = 0; y < Tile; y++)
            for (int x = 0; x < Tile; x++)
            {
                int i = y * Tile + x;
                sx[i] = waves[y * Tile + ((x + 1) & 255)] - waves[y * Tile + ((x - 1) & 255)];
                sy[i] = waves[((y + 1) & 255) * Tile + x] - waves[((y - 1) & 255) * Tile + x];
                sq += sx[i] * sx[i] + sy[i] * sy[i];
            }
        float max = 2.5f * (float)Math.Sqrt(sq / (2.0 * Tile * Tile));
        Normalize(waves);

        var pixels = new uint[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                int i = ((y - 1) & 255) * Tile + ((x - 1) & 255);
                uint r = Byte(0.5f + 0.5f * sx[i] / max), g = Byte(0.5f + 0.5f * sy[i] / max);
                uint b = Byte(waves[i]), a = Byte(clouds[i]);
                pixels[y * Size + x] = r | g << 8 | b << 16 | a << 24;
            }
        return pixels;
    }

    private static uint Byte(float v) => (uint)Math.Clamp((int)MathF.Round(v * 255f), 0, 255);

    private static void Add(float[] dst, float[] src, float k)
    {
        for (int i = 0; i < dst.Length; i++)
            dst[i] += src[i] * k;
    }

    private static void Normalize(float[] a)
    {
        float lo = float.MaxValue, hi = float.MinValue;
        foreach (var v in a) { lo = Math.Min(lo, v); hi = Math.Max(hi, v); }
        for (int i = 0; i < a.Length; i++)
            a[i] = (a[i] - lo) / (hi - lo);
    }

    // Value noise over the tile with `period` lattice cells per side (wraps around).
    private static float[] Periodic(int period, int seed)
    {
        var rnd = new Random(seed);
        var lattice = new float[period * period];
        for (int i = 0; i < lattice.Length; i++)
            lattice[i] = (float)rnd.NextDouble();
        var r = new float[Tile * Tile];
        float cell = (float)Tile / period;
        for (int y = 0; y < Tile; y++)
            for (int x = 0; x < Tile; x++)
            {
                float fx = x / cell, fy = y / cell;
                int ix = (int)fx, iy = (int)fy;
                float u = Quintic(fx - ix), v = Quintic(fy - iy);
                int x1 = (ix + 1) % period, y1 = (iy + 1) % period;
                float a = lattice[iy * period + ix], b = lattice[iy * period + x1];
                float c = lattice[y1 * period + ix], d = lattice[y1 * period + x1];
                r[y * Tile + x] = a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
            }
        return r;
    }

    private static float Quintic(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);

    // Bilinear read of a tile at a fractional, wrapping position.
    private static float Sample(float[] a, float x, float y)
    {
        x = ((x % Tile) + Tile) % Tile;
        y = ((y % Tile) + Tile) % Tile;
        int ix = (int)x, iy = (int)y;
        float u = x - ix, v = y - iy;
        int x1 = (ix + 1) & 255, y1 = (iy + 1) & 255;
        ix &= 255; iy &= 255;
        float p = a[iy * Tile + ix] + (a[iy * Tile + x1] - a[iy * Tile + ix]) * u;
        float q = a[y1 * Tile + ix] + (a[y1 * Tile + x1] - a[y1 * Tile + ix]) * u;
        return p + (q - p) * v;
    }
}
