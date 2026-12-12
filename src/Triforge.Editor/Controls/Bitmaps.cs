using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Controls;

/// <summary>The editor's pictures as Avalonia bitmaps.</summary>
public static class Bitmaps
{
    public static WriteableBitmap From(Picture p) => From(p.Bgra, p.Width, p.Height);

    public static WriteableBitmap From(byte[] bgra, int w, int h)
    {
        var bmp = new WriteableBitmap(new PixelSize(w, h), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Unpremul);
        using var fb = bmp.Lock();
        for (int y = 0; y < h; y++)
            Marshal.Copy(bgra, y * w * 4, fb.Address + y * fb.RowBytes, w * 4);
        return bmp;
    }

    /// <summary>A part of a picture as a bitmap of its own (an arrival's crop).</summary>
    public static WriteableBitmap Crop(Picture p, int x, int y, int w, int h)
    {
        w = Math.Min(w, p.Width - x); h = Math.Min(h, p.Height - y);
        var b = new byte[w * h * 4];
        for (int r = 0; r < h; r++) Array.Copy(p.Bgra, ((y + r) * p.Width + x) * 4, b, r * w * 4, w * 4);
        return From(b, w, h);
    }

    /// <summary>A part of a bitmap made again from its picture (the same size: the map's, after tiles changed).</summary>
    public static void Update(WriteableBitmap bmp, Picture p, PixelRect r)
    {
        r = r.Intersect(new PixelRect(0, 0, p.Width, p.Height));
        if (r.Width <= 0 || r.Height <= 0) return;
        using var fb = bmp.Lock();
        for (int y = r.Y; y < r.Bottom; y++)
            Marshal.Copy(p.Bgra, (y * p.Width + r.X) * 4, fb.Address + y * fb.RowBytes + r.X * 4, r.Width * 4);
    }

    /// <summary>Tiles (RGBA 16 x 16 each) laid out <paramref name="columns"/> to a row, as one picture.</summary>
    public static Picture Sheet(IReadOnlyList<uint[]> tiles, int columns)
    {
        int rows = Math.Max(1, (tiles.Count + columns - 1) / columns);
        var p = new Picture(columns * 16, rows * 16);
        for (int i = 0; i < tiles.Count; i++)
        {
            int x0 = i % columns * 16, y0 = i / columns * 16;
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    uint c = tiles[i][y * 16 + x];
                    int s = ((y0 + y) * p.Width + x0 + x) * 4;
                    p.Bgra[s] = (byte)(c >> 16); p.Bgra[s + 1] = (byte)(c >> 8); p.Bgra[s + 2] = (byte)c; p.Bgra[s + 3] = 255;
                }
        }
        return p;
    }
}
