using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Triforge.Editor.Controls;

/// <summary>PNG files read and written as RGBA pixels (0xAABBGGRR, the game's and the API's order).</summary>
public static class Png
{
    public static (uint[] Px, int W, int H) Read(string path)
    {
        using var s = File.OpenRead(path);
        return Read(s);
    }

    public static (uint[] Px, int W, int H) Read(Stream s)
    {
        using var b = new Bitmap(s);
        int w = b.PixelSize.Width, h = b.PixelSize.Height;
        var buf = new byte[w * h * 4];
        var handle = System.Runtime.InteropServices.GCHandle.Alloc(buf, System.Runtime.InteropServices.GCHandleType.Pinned);
        try { b.CopyPixels(new PixelRect(0, 0, w, h), handle.AddrOfPinnedObject(), buf.Length, w * 4); }
        finally { handle.Free(); }
        bool rgba = b.Format == PixelFormat.Rgba8888;
        var px = new uint[w * h];
        for (int i = 0; i < px.Length; i++)
        {
            int r = buf[i * 4 + (rgba ? 0 : 2)], g = buf[i * 4 + 1], bl = buf[i * 4 + (rgba ? 2 : 0)], a = buf[i * 4 + 3];
            px[i] = (uint)(r | (g << 8) | (bl << 16) | (a << 24));
        }
        return (px, w, h);
    }

    public static void Write(string path, uint[] px, int w, int h)
    {
        using var bmp = new WriteableBitmap(new PixelSize(Math.Max(1, w), Math.Max(1, h)), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Unpremul);
        using (var fb = bmp.Lock())
        {
            var line = new byte[fb.RowBytes];
            for (int y = 0; y < h; y++)
            {
                Array.Clear(line);
                for (int x = 0; x < w; x++)
                {
                    uint c = px[y * w + x];
                    line[x * 4] = (byte)(c >> 16); line[x * 4 + 1] = (byte)(c >> 8); line[x * 4 + 2] = (byte)c; line[x * 4 + 3] = (byte)(c >> 24);
                }
                System.Runtime.InteropServices.Marshal.Copy(line, 0, fb.Address + y * fb.RowBytes, fb.RowBytes);
            }
        }
        bmp.Save(path);
    }
}
