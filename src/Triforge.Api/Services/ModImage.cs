using System;
using System.IO;
using Triforge.Snes;

namespace Triforge.Api;

/// <summary>
/// A picture for mods' sprites, cut into frames of the same size laid out left to right, top to bottom.
/// Any size, any colors: it does not use the Super Nintendo's video memory or palettes. Pixels more than half
/// transparent are not drawn, the others are drawn opaque (like the game's pixel art).
/// </summary>
public sealed class ModImage
{
    internal readonly Ppu.ExtImage Pixels;

    /// <summary>Its width, pixels.</summary>
    public int Width => Pixels.Width;
    /// <summary>Its height, pixels.</summary>
    public int Height => Pixels.Height;
    /// <summary>A frame's width, pixels.</summary>
    public int FrameWidth { get; }
    /// <summary>A frame's height, pixels.</summary>
    public int FrameHeight { get; }
    /// <summary>How many frames it holds.</summary>
    public int FrameCount => (Width / FrameWidth) * (Height / FrameHeight);

    /// <summary>Set by the game: decodes a PNG (or other picture) into RGBA pixels.</summary>
    internal static Func<Stream, (int w, int h, uint[] rgba)> Decoder;

    /// <summary>A picture from RGBA pixels (0xAABBGGRR, as MonoGame's Color.PackedValue).</summary>
    public ModImage(int width, int height, uint[] rgba, int frameWidth = 0, int frameHeight = 0)
    {
        if (width <= 0 || height <= 0 || rgba == null || rgba.Length < width * height)
            throw new ArgumentException("Bad picture size");
        var px = new ushort[width * height];
        for (int i = 0; i < px.Length; i++)
        {
            uint c = rgba[i];
            if ((c >> 24) < 128)
                continue;
            int r = (int)(c & 0xff) >> 3, g = (int)(c >> 8 & 0xff) >> 3, b = (int)(c >> 16 & 0xff) >> 3;
            px[i] = (ushort)(0x8000 | r | g << 5 | b << 10);
        }
        Pixels = new Ppu.ExtImage(width, height, px);
        FrameWidth = frameWidth > 0 ? Math.Min(frameWidth, width) : width;
        FrameHeight = frameHeight > 0 ? Math.Min(frameHeight, height) : height;
    }

    // ---- Making pictures from pictures: a mod's sprites built from the game's own graphics

    /// <summary>The picture's pixels, RGBA (0xAABBGGRR, alpha 0 where nothing is drawn), row by row.</summary>
    public uint[] GetPixels()
    {
        var src = Pixels.Pixels;
        var r = new uint[src.Length];
        for (int i = 0; i < src.Length; i++)
        {
            int c = src[i];
            if ((c & 0x8000) == 0)
                continue;
            uint cr = (uint)(c & 31), cg = (uint)(c >> 5 & 31), cb = (uint)(c >> 10 & 31);
            r[i] = 0xff000000u | (cb << 3 | cb >> 2) << 16 | (cg << 3 | cg >> 2) << 8 | (cr << 3 | cr >> 2);
        }
        return r;
    }

    /// <summary>A rectangle of the picture (outside it: transparent).</summary>
    public ModImage Crop(int x, int y, int width, int height, bool flipX = false)
    {
        var src = GetPixels();
        var r = new uint[width * height];
        for (int j = 0; j < height; j++)
            for (int i = 0; i < width; i++)
            {
                int sx = x + (flipX ? width - 1 - i : i), sy = y + j;
                if (sx >= 0 && sy >= 0 && sx < Width && sy < Height)
                    r[j * width + i] = src[sy * Width + sx];
            }
        return new ModImage(width, height, r);
    }

    /// <summary>
    /// A new picture of <paramref name="width"/> x <paramref name="height"/> with pieces of other pictures drawn into
    /// it in order (later over earlier): (picture, its x, y, w, h, where to put it, flipped or not).
    /// </summary>
    public static ModImage Compose(int width, int height, params (ModImage src, int sx, int sy, int w, int h, int dx, int dy, bool flipX, bool flipY)[] pieces)
    {
        var r = new uint[width * height];
        foreach (var p in pieces)
        {
            var px = p.src.GetPixels();
            for (int j = 0; j < p.h; j++)
                for (int i = 0; i < p.w; i++)
                {
                    int sx = p.sx + (p.flipX ? p.w - 1 - i : i), sy = p.sy + (p.flipY ? p.h - 1 - j : j);
                    int dx = p.dx + i, dy = p.dy + j;
                    if (sx < 0 || sy < 0 || sx >= p.src.Width || sy >= p.src.Height || dx < 0 || dy < 0 || dx >= width || dy >= height)
                        continue;
                    uint c = px[sy * p.src.Width + sx];
                    if (c >> 24 != 0)
                        r[dy * width + dx] = c;
                }
        }
        return new ModImage(width, height, r);
    }

    /// <summary>Pictures of the same size side by side, as the frames of one picture (frame 0 first).</summary>
    public static ModImage Strip(params ModImage[] frames)
    {
        int fw = frames[0].Width, fh = frames[0].Height;
        var r = new uint[fw * frames.Length * fh];
        for (int f = 0; f < frames.Length; f++)
        {
            var px = frames[f].GetPixels();
            for (int y = 0; y < fh; y++)
                for (int x = 0; x < fw; x++)
                    r[y * fw * frames.Length + f * fw + x] = px[y * frames[f].Width + x];
        }
        return new ModImage(fw * frames.Length, fh, r, fw, fh);
    }

    /// <summary>Every drawn pixel's color changed (e.g. an ice version: <c>c => Tint(c, ...)</c>), transparent kept.</summary>
    public ModImage Recolor(Func<uint, uint> color)
    {
        var px = GetPixels();
        for (int i = 0; i < px.Length; i++)
            if (px[i] >> 24 != 0)
                px[i] = color(px[i]) | 0xff000000u;
        return new ModImage(Width, Height, px, FrameWidth, FrameHeight);
    }

    /// <summary>
    /// Half the size (a small version: a boss as big as the other enemies): each 2 x 2 block becomes the color most
    /// of it has (dark outline pixels win a tie, so the outline stays), transparent when most of it is.
    /// </summary>
    public ModImage Half()
    {
        var px = GetPixels();
        int w = (Width + 1) / 2, h = (Height + 1) / 2;
        var r = new uint[w * h];
        Span<uint> c = stackalloc uint[4];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int n = 0;
                for (int j = 0; j < 2; j++)
                    for (int i = 0; i < 2; i++)
                    {
                        int sx = x * 2 + i, sy = y * 2 + j;
                        uint v = sx < Width && sy < Height ? px[sy * Width + sx] : 0;
                        c[n++] = v;
                    }
                int opaque = 0;
                for (int k = 0; k < 4; k++) if (c[k] >> 24 != 0) opaque++;
                if (opaque < 2) continue;
                uint best = 0; int bestN = -1, bestLum = int.MaxValue;
                for (int k = 0; k < 4; k++)
                {
                    if (c[k] >> 24 == 0) continue;
                    int cnt = 0;
                    for (int m = 0; m < 4; m++) if (c[m] == c[k]) cnt++;
                    int lum = (int)(c[k] & 0xff) + (int)(c[k] >> 8 & 0xff) + (int)(c[k] >> 16 & 0xff);
                    if (cnt > bestN || cnt == bestN && lum < bestLum) { best = c[k]; bestN = cnt; bestLum = lum; }
                }
                r[y * w + x] = best;
            }
        int fw = Math.Max(1, (FrameWidth + 1) / 2), fh = Math.Max(1, (FrameHeight + 1) / 2);
        return new ModImage(w, h, r, fw, fh);
    }

    /// <summary>
    /// A line of text in the game's 8x8 letters (A-Z, 0-9 and a few signs), white on a black outline unless
    /// <paramref name="rgba"/> says another color (0xAABBGGRR). Make it once and draw it each frame, e.g. with
    /// <see cref="GraphicsRegistry.DrawScreen"/> for a counter on the screen.
    /// </summary>
    public static ModImage Text(string text, uint rgba = 0xfff8f8f8)
    {
        text ??= "";
        int w = Math.Max(8, text.Length * 8);
        var px = new Microsoft.Xna.Framework.Color[w * 8];
        var pal = new[] { Microsoft.Xna.Framework.Color.Transparent, Microsoft.Xna.Framework.Color.Black,
                          new Microsoft.Xna.Framework.Color(rgba), Microsoft.Xna.Framework.Color.Black };
        Engine.GameFont.DrawText(px, w, 0, 0, text, pal);
        var rgbaPx = new uint[px.Length];
        for (int i = 0; i < px.Length; i++)
            rgbaPx[i] = px[i].PackedValue;
        return new ModImage(w, 8, rgbaPx);
    }

    /// <summary>
    /// The same letters without the black cell behind each one (<paramref name="box"/> false): only a thin dark
    /// outline around them, the picture behind showing through. 10 pixels high (the outline around the 8).
    /// </summary>
    public static ModImage Text(string text, uint rgba, bool box)
    {
        if (box)
            return Text(text, rgba);
        text ??= "";
        int w = Math.Max(8, text.Length * 8);
        var px = new Microsoft.Xna.Framework.Color[w * 8];
        var clear = Microsoft.Xna.Framework.Color.Transparent;
        var pal = new[] { clear, clear, new Microsoft.Xna.Framework.Color(rgba), clear };
        Engine.GameFont.DrawText(px, w, 0, 0, text, pal);
        int ow = w + 2, oh = 10;
        var o = new uint[ow * oh];
        const uint kOutline = 0xff181010;
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < w; x++)
            {
                if (px[y * w + x].A == 0) continue;
                for (int dy = 0; dy <= 2; dy++)
                    for (int dx = 0; dx <= 2; dx++)
                    {
                        int i = (y + dy) * ow + x + dx;
                        if (o[i] == 0) o[i] = kOutline;
                    }
            }
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < w; x++)
                if (px[y * w + x].A != 0)
                    o[(y + 1) * ow + x + 1] = px[y * w + x].PackedValue;
        return new ModImage(ow, oh, o);
    }

    /// <summary>Loads a PNG file; frameWidth / frameHeight cut it into frames (0 = the whole picture).</summary>
    public static ModImage Load(string path, int frameWidth = 0, int frameHeight = 0)
    {
        if (Decoder == null)
            throw new InvalidOperationException("Pictures can only be loaded once the game window exists");
        using var f = File.OpenRead(path);
        var (w, h, rgba) = Decoder(f);
        return new ModImage(w, h, rgba, frameWidth, frameHeight);
    }

    /// <summary>Color of a pixel as RGBA (0 where transparent).</summary>
    public uint GetPixel(int x, int y)
    {
        ushort c = Pixels.Pixels[y * Width + x];
        if ((c & 0x8000) == 0)
            return 0;
        uint r = (uint)(c & 0x1f) * 255 / 31, g = (uint)(c >> 5 & 0x1f) * 255 / 31, b = (uint)(c >> 10 & 0x1f) * 255 / 31;
        return 0xff000000 | b << 16 | g << 8 | r;
    }

    internal void FrameOrigin(int frame, out int sx, out int sy)
    {
        int perRow = Math.Max(1, Width / FrameWidth);
        frame = Math.Clamp(frame, 0, Math.Max(0, FrameCount - 1));
        sx = frame % perRow * FrameWidth;
        sy = frame / perRow * FrameHeight;
    }
}
