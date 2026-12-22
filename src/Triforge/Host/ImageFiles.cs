using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using Microsoft.Xna.Framework;

namespace Triforge.Host;

/// <summary>
/// Pixels written as PNG or JPEG with no texture, on any thread: MonoGame's own writers read a texture back on the
/// game's thread, which stops it for as long as the file takes.
/// </summary>
internal static class ImageFiles
{
    // ---- PNG: the pixels as they are (24 bits), one zlib stream ----

    public static void WritePng(Stream to, Color[] pixels, int w, int h)
    {
        to.Write(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10 });
        var head = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(head, w);
        BinaryPrimitives.WriteInt32BigEndian(head.AsSpan(4), h);
        head[8] = 8;   // bits a channel
        head[9] = 2;   // RGB
        Chunk(to, "IHDR", head);
        using var data = new MemoryStream();
        using (var z = new ZLibStream(data, CompressionLevel.Optimal, leaveOpen: true))
        {
            var row = new byte[1 + w * 3];
            var above = new byte[1 + w * 3];
            var line = new byte[1 + w * 3];
            line[0] = 2;   // each row as its difference from the one above
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    var c = pixels[y * w + x];
                    row[1 + x * 3] = c.R;
                    row[2 + x * 3] = c.G;
                    row[3 + x * 3] = c.B;
                }
                for (int i = 1; i < row.Length; i++)
                    line[i] = (byte)(row[i] - above[i]);
                z.Write(line);
                (row, above) = (above, row);
            }
        }
        Chunk(to, "IDAT", data.ToArray());
        Chunk(to, "IEND", Array.Empty<byte>());
    }

    private static void Chunk(Stream to, string name, byte[] data)
    {
        var b = new byte[8 + data.Length + 4];
        BinaryPrimitives.WriteInt32BigEndian(b, data.Length);
        for (int i = 0; i < 4; i++)
            b[4 + i] = (byte)name[i];
        data.CopyTo(b, 8);
        uint crc = 0xffffffff;
        for (int i = 4; i < 8 + data.Length; i++)
        {
            crc ^= b[i];
            for (int k = 0; k < 8; k++)
                crc = (crc & 1) != 0 ? crc >> 1 ^ 0xedb88320 : crc >> 1;
        }
        BinaryPrimitives.WriteUInt32BigEndian(b.AsSpan(8 + data.Length), ~crc);
        to.Write(b);
    }

    // ---- JPEG: baseline, every pixel's color kept (4:4:4: pixel art's edges stay clean), the standard's own tables ----

    private static readonly byte[] kZigZag =
    {
        0, 1, 8, 16, 9, 2, 3, 10, 17, 24, 32, 25, 18, 11, 4, 5, 12, 19, 26, 33, 40, 48, 41, 34, 27, 20, 13, 6, 7, 14, 21, 28,
        35, 42, 49, 56, 57, 50, 43, 36, 29, 22, 15, 23, 30, 37, 44, 51, 58, 59, 52, 45, 38, 31, 39, 46, 53, 60, 61, 54, 47, 55, 62, 63,
    };

    private static readonly byte[] kLuma =
    {
        16, 11, 10, 16, 24, 40, 51, 61, 12, 12, 14, 19, 26, 58, 60, 55, 14, 13, 16, 24, 40, 57, 69, 56, 14, 17, 22, 29, 51, 87, 80, 62,
        18, 22, 37, 56, 68, 109, 103, 77, 24, 35, 55, 64, 81, 104, 113, 92, 49, 64, 78, 87, 103, 121, 120, 101, 72, 92, 95, 98, 112, 100, 103, 99,
    };

    private static readonly byte[] kChroma =
    {
        17, 18, 24, 47, 99, 99, 99, 99, 18, 21, 26, 66, 99, 99, 99, 99, 24, 26, 56, 99, 99, 99, 99, 99, 47, 66, 99, 99, 99, 99, 99, 99,
        99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99, 99,
    };

    // The standard's Huffman tables: how many codes of each length (1-16), then the symbols in order.
    private static readonly byte[] kDcLumaBits = { 0, 1, 5, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0 };
    private static readonly byte[] kDcChromaBits = { 0, 3, 1, 1, 1, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0 };
    private static readonly byte[] kDc = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };
    private static readonly byte[] kAcLumaBits = { 0, 2, 1, 3, 3, 2, 4, 3, 5, 5, 4, 4, 0, 0, 1, 0x7d };
    private static readonly byte[] kAcChromaBits = { 0, 2, 1, 2, 4, 4, 3, 4, 7, 5, 4, 4, 0, 1, 2, 0x77 };
    private static readonly byte[] kAcLuma = Convert.FromHexString(
        "01020300041105122131410613516107227114328191A1082342B1C11552D1F02433627282090A161718191A25262728292A3435363738393A" +
        "434445464748494A535455565758595A636465666768696A737475767778797A838485868788898A92939495969798999AA2A3A4A5A6A7A8A9" +
        "AAB2B3B4B5B6B7B8B9BAC2C3C4C5C6C7C8C9CAD2D3D4D5D6D7D8D9DAE1E2E3E4E5E6E7E8E9EAF1F2F3F4F5F6F7F8F9FA");
    private static readonly byte[] kAcChroma = Convert.FromHexString(
        "0001020311040521310612415107617113223281081442" + "91A1B1C109233352F0156272D10A162434E125F11718191A262728292A35363738393A" +
        "434445464748494A535455565758595A636465666768696A737475767778797A82838485868788898A92939495969798999AA2A3A4A5A6A7A8A9AA" +
        "B2B3B4B5B6B7B8B9BAC2C3C4C5C6C7C8C9CAD2D3D4D5D6D7D8D9DAE2E3E4E5E6E7E8E9EAF2F3F4F5F6F7F8F9FA");

    private static readonly (int Code, int Length)[] s_dcLuma = Codes(kDcLumaBits, kDc), s_dcChroma = Codes(kDcChromaBits, kDc),
        s_acLuma = Codes(kAcLumaBits, kAcLuma), s_acChroma = Codes(kAcChromaBits, kAcChroma);

    // cos((2x + 1) u pi / 16), with each frequency's own weight
    private static readonly float[] s_cos = Cosines();

    private static (int, int)[] Codes(byte[] bits, byte[] symbols)
    {
        var codes = new (int, int)[256];
        int code = 0, n = 0;
        for (int length = 1; length <= 16; length++, code <<= 1)
            for (int i = 0; i < bits[length - 1]; i++)
                codes[symbols[n++]] = (code++, length);
        return codes;
    }

    private static float[] Cosines()
    {
        var c = new float[64];
        for (int u = 0; u < 8; u++)
            for (int x = 0; x < 8; x++)
                c[u * 8 + x] = (float)(Math.Cos((2 * x + 1) * u * Math.PI / 16) * (u == 0 ? Math.Sqrt(0.125) : 0.5));
        return c;
    }

    /// <param name="quality">1 to 100.</param>
    public static void WriteJpeg(Stream to, Color[] pixels, int w, int h, int quality = 88)
    {
        int scale = quality < 50 ? 5000 / quality : 200 - quality * 2;
        byte[] Scaled(byte[] table)
        {
            var t = new byte[64];
            for (int i = 0; i < 64; i++)
                t[i] = (byte)Math.Clamp((table[i] * scale + 50) / 100, 1, 255);
            return t;
        }
        byte[] luma = Scaled(kLuma), chroma = Scaled(kChroma);

        var o = new MemoryStream(w * h / 4 + 1024);
        void Marker(byte id, params byte[][] parts)
        {
            int n = 2;
            foreach (var p in parts) n += p.Length;
            o.Write(new byte[] { 0xff, id, (byte)(n >> 8), (byte)n });
            foreach (var p in parts) o.Write(p);
        }
        byte[] ZigZagged(byte[] t)
        {
            var z = new byte[64];
            for (int i = 0; i < 64; i++) z[i] = t[kZigZag[i]];
            return z;
        }
        o.Write(new byte[] { 0xff, 0xd8 });
        Marker(0xe0, new byte[] { (byte)'J', (byte)'F', (byte)'I', (byte)'F', 0, 1, 1, 0, 0, 1, 0, 1, 0, 0 });
        Marker(0xdb, new byte[] { 0 }, ZigZagged(luma), new byte[] { 1 }, ZigZagged(chroma));
        Marker(0xc0, new byte[] { 8, (byte)(h >> 8), (byte)h, (byte)(w >> 8), (byte)w, 3, 1, 0x11, 0, 2, 0x11, 1, 3, 0x11, 1 });
        Marker(0xc4, new byte[] { 0x00 }, kDcLumaBits, kDc, new byte[] { 0x10 }, kAcLumaBits, kAcLuma,
            new byte[] { 0x01 }, kDcChromaBits, kDc, new byte[] { 0x11 }, kAcChromaBits, kAcChroma);
        Marker(0xda, new byte[] { 3, 1, 0x00, 2, 0x11, 3, 0x11, 0, 63, 0 });

        uint held = 0;
        int count = 0;
        void Bits(int value, int length)
        {
            held |= (uint)(value & (1 << length) - 1) << 32 - count - length;
            count += length;
            while (count >= 8)
            {
                byte b = (byte)(held >> 24);
                o.WriteByte(b);
                if (b == 0xff) o.WriteByte(0);   // (0xff alone would be a marker)
                held <<= 8;
                count -= 8;
            }
        }
        // a value: how many bits it takes, and those bits (a negative one as its complement)
        static (int Size, int Value) Sized(int v)
        {
            int size = 32 - System.Numerics.BitOperations.LeadingZeroCount((uint)Math.Abs(v));
            return (size, v < 0 ? v - 1 : v);
        }
        int Block(float[] s, byte[] table, int before, (int Code, int Length)[] dc, (int Code, int Length)[] ac)
        {
            Span<float> half = stackalloc float[64];
            Span<int> q = stackalloc int[64];
            for (int y = 0; y < 8; y++)
                for (int u = 0; u < 8; u++)
                {
                    float sum = 0;
                    for (int x = 0; x < 8; x++) sum += s[y * 8 + x] * s_cos[u * 8 + x];
                    half[y * 8 + u] = sum;
                }
            for (int v = 0; v < 8; v++)
                for (int u = 0; u < 8; u++)
                {
                    float sum = 0;
                    for (int y = 0; y < 8; y++) sum += half[y * 8 + u] * s_cos[v * 8 + y];
                    q[v * 8 + u] = (int)MathF.Round(sum / table[v * 8 + u]);
                }
            var (size, value) = Sized(q[0] - before);
            Bits(dc[size].Code, dc[size].Length);
            if (size != 0) Bits(value, size);
            int zeros = 0;
            for (int i = 1; i < 64; i++)
            {
                int c = q[kZigZag[i]];
                if (c == 0) { zeros++; continue; }
                for (; zeros >= 16; zeros -= 16) Bits(ac[0xf0].Code, ac[0xf0].Length);
                (size, value) = Sized(c);
                var sym = ac[zeros << 4 | size];
                Bits(sym.Code, sym.Length);
                Bits(value, size);
                zeros = 0;
            }
            if (zeros != 0) Bits(ac[0].Code, ac[0].Length);
            return q[0];
        }

        var Y = new float[64];
        var U = new float[64];
        var V = new float[64];
        int dy = 0, du = 0, dv = 0;
        for (int by = 0; by < h; by += 8)
            for (int bx = 0; bx < w; bx += 8)
            {
                for (int i = 0; i < 64; i++)
                {
                    var c = pixels[Math.Min(by + (i >> 3), h - 1) * w + Math.Min(bx + (i & 7), w - 1)];
                    Y[i] = 0.299f * c.R + 0.587f * c.G + 0.114f * c.B - 128;
                    U[i] = -0.168736f * c.R - 0.331264f * c.G + 0.5f * c.B;
                    V[i] = 0.5f * c.R - 0.418688f * c.G - 0.081312f * c.B;
                }
                dy = Block(Y, luma, dy, s_dcLuma, s_acLuma);
                du = Block(U, chroma, du, s_dcChroma, s_acChroma);
                dv = Block(V, chroma, dv, s_dcChroma, s_acChroma);
            }
        Bits(0x7f, 7);   // the last byte filled
        o.Write(new byte[] { 0xff, 0xd9 });
        o.WriteTo(to);
    }
}
