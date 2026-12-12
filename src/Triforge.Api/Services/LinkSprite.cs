using System;
using System.IO;
using System.Text;

namespace Triforge.Api;

/// <summary>
/// A look for Link: his sprite sheet (0x7000 bytes of 4-bit tiles, the game's layout), his four mail palettes
/// (green, blue, red, bunny: 4 x 15 colors) and the two glove colors. Read from a .zspr file (the format of the
/// randomizer community's Link sprites) or made by a mod.
/// </summary>
public sealed class LinkSprite
{
    /// <summary>A sheet's size, in bytes.</summary>
    public const int SheetSize = 0x7000;
    /// <summary>A palette's size, in bytes (BGR555 colors).</summary>
    public const int PaletteSize = 120;

    /// <summary>Its name.</summary>
    public string Name { get; set; } = "";
    /// <summary>Who made it.</summary>
    public string Author { get; set; } = "";
    /// <summary>Free text (a .zspr has none: a mod may read it from elsewhere).</summary>
    public string Description { get; set; } = "";
    /// <summary>Its sheet (4 bits a pixel, as the game's).</summary>
    public byte[] Sheet { get; }
    /// <summary>4 palettes of 15 BGR555 colors (index 1-15 of each), little endian.</summary>
    public byte[] Palette { get; }
    /// <summary>Glove colors (power glove, titan's mitt), BGR555; null keeps the game's.</summary>
    public ushort[] Gloves { get; set; }

    /// <summary>A look from its sheet (<see cref="SheetSize"/> bytes, 4 bits a pixel) and palette (<see cref="PaletteSize"/> colors, BGR555), the gloves' colors optional.</summary>
    public LinkSprite(byte[] sheet, byte[] palette, ushort[] gloves = null)
    {
        if (sheet == null || sheet.Length != SheetSize) throw new ArgumentException($"A Link sheet is {SheetSize} bytes");
        if (palette == null || palette.Length != PaletteSize) throw new ArgumentException($"Link's palettes are {PaletteSize} bytes");
        Sheet = sheet;
        Palette = palette;
        Gloves = gloves;
    }

    /// <summary>Reads a .zspr file (name and author from its header).</summary>
    public static LinkSprite LoadZspr(string path)
    {
        byte[] f = File.ReadAllBytes(path);
        if (f.Length < 29 || Encoding.ASCII.GetString(f, 0, 4) != "ZSPR")
            throw new InvalidDataException($"{Path.GetFileName(path)} is not a .zspr file");
        uint pixOffs = BitConverter.ToUInt32(f, 9), pixLen = BitConverter.ToUInt16(f, 13);
        uint palOffs = BitConverter.ToUInt32(f, 15), palLen = BitConverter.ToUInt16(f, 19);
        if (pixLen != SheetSize || (ulong)pixOffs + pixLen > (ulong)f.Length || (ulong)palOffs + palLen > (ulong)f.Length || palLen < PaletteSize)
            throw new InvalidDataException($"{Path.GetFileName(path)}: not a Link sprite");
        var sheet = new byte[SheetSize];
        Array.Copy(f, pixOffs, sheet, 0, SheetSize);
        var pal = new byte[PaletteSize];
        Array.Copy(f, palOffs, pal, 0, PaletteSize);
        ushort[] gloves = palLen >= 124 ? new[] { BitConverter.ToUInt16(f, (int)palOffs + 120), BitConverter.ToUInt16(f, (int)palOffs + 122) } : null;
        int p = 29;
        string name = ReadUtf16(f, ref p), author = ReadUtf16(f, ref p);
        return new LinkSprite(sheet, pal, gloves)
        {
            Name = name.Length != 0 ? name : Path.GetFileNameWithoutExtension(path),
            Author = author,
        };
    }

    private static string ReadUtf16(byte[] f, ref int p)
    {
        int start = p;
        while (p + 1 < f.Length && (f[p] | f[p + 1]) != 0)
            p += 2;
        string s = Encoding.Unicode.GetString(f, start, p - start);
        p += 2;
        return s;
    }

    /// <summary>Writes the sprite as a .zspr file.</summary>
    public void SaveZspr(string path)
    {
        var name = Encoding.Unicode.GetBytes(Name + "\0");
        var author = Encoding.Unicode.GetBytes(Author + "\0");
        int header = 29 + name.Length + author.Length + 1;
        int palLen = Gloves != null ? 124 : PaletteSize;
        var f = new byte[header + SheetSize + palLen];
        Encoding.ASCII.GetBytes("ZSPR").CopyTo(f, 0);
        f[4] = 1;
        BitConverter.GetBytes((uint)header).CopyTo(f, 9);
        BitConverter.GetBytes((ushort)SheetSize).CopyTo(f, 13);
        BitConverter.GetBytes((uint)(header + SheetSize)).CopyTo(f, 15);
        BitConverter.GetBytes((ushort)palLen).CopyTo(f, 19);
        BitConverter.GetBytes((ushort)1).CopyTo(f, 21);
        name.CopyTo(f, 29);
        author.CopyTo(f, 29 + name.Length);
        Sheet.CopyTo(f, header);
        Palette.CopyTo(f, header + SheetSize);
        if (Gloves != null)
        {
            BitConverter.GetBytes(Gloves[0]).CopyTo(f, header + SheetSize + 120);
            BitConverter.GetBytes(Gloves[1]).CopyTo(f, header + SheetSize + 122);
        }
        File.WriteAllBytes(path, f);
    }

    /// <summary>Color index (0 = transparent, 1-15) of pixel x, y (0-7) of the 8x8 tile at a sheet offset.</summary>
    public int PixelIndex(int tileOffset, int x, int y)
    {
        int o = tileOffset + y * 2;
        if ((uint)(o + 17) >= (uint)Sheet.Length)
            return 0;
        int b = 7 - x;
        return (Sheet[o] >> b & 1) | (Sheet[o + 1] >> b & 1) << 1 | (Sheet[o + 16] >> b & 1) << 2 | (Sheet[o + 17] >> b & 1) << 3;
    }

    /// <summary>RGBA (0xAABBGGRR) of color <paramref name="index"/> (1-15) of a mail's palette; 0 for index 0.</summary>
    public uint Color(MailColor mail, int index) => Color((int)mail, index);

    /// <summary>RGBA of color <paramref name="index"/> of palette 0-3 (the three mails', then the bunny's).</summary>
    internal uint Color(int mail, int index)
    {
        if (index <= 0 || index > 15)
            return 0;
        ushort c = BitConverter.ToUInt16(Palette, (Math.Clamp(mail, 0, 3) * 15 + index - 1) * 2);
        uint r = (uint)(c & 0x1f) * 255 / 31, g = (uint)(c >> 5 & 0x1f) * 255 / 31, b = (uint)(c >> 10 & 0x1f) * 255 / 31;
        return 0xff000000 | b << 16 | g << 8 | r;
    }

    /// <summary>A copy with other palettes (for recolors).</summary>
    public LinkSprite WithPalette(byte[] palette, string name) =>
        new((byte[])Sheet.Clone(), palette, Gloves) { Name = name, Author = Author, Description = Description };
}
