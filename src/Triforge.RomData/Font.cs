using System.Collections.Generic;

namespace Triforge.RomData;

/// <summary>
/// The dialogue's font of a ROM (sprite_sheets.py: decode_font, then encode_font_from_png): its letters drawn into a
/// picture with each letter's width marked above it, then read back from that picture as the game's 2-bit tiles and
/// the widths. The picture stays in memory (the tool's font*.png).
/// </summary>
internal static class Font
{
    /// <summary>kFontTypes: the letters' address, their count, the widths' address and count.</summary>
    private static readonly Dictionary<string, (int Addr, int Count, int WidthAddr, int WidthCount)> kFontTypes = new()
    {
        ["us"] = (0x8e8000, 256, 0x8ECADF, 99),
        ["pw"] = (0x8e8000, 256, 0x8ECADF, 99),
        ["pr"] = (0x8e8000, 256, 0x8ECADF, 99),
        ["de"] = (0xCC6E8, 256, 0x8CDECF, 112),
        ["fr"] = (0xCC6E8, 256, 0x8CDEAF, 112),
        ["fr-c"] = (0xCD078, 256, 0x8CE83F, 112),
        ["en"] = (0x8E8000, 256, 0x8ECAFF, 102),
        ["es"] = (0x8e8000, 256, 0x8ECADF, 99),
        ["pl"] = (0x8e8000, 256, 0x8ECADF, 99),
        ["pt"] = (0x8e8000, 256, 0x8ECADF, 121),
        ["redux"] = (0x8e8000, 256, 0x8ECADF, 99),
        ["nl"] = (0x8e8000, 256, 0x8ECADF, 99),
        ["sv"] = (0x8e8000, 256, 0x8ECADF, 99),
        ["ru"] = (0x8e8000, 256, 0x8ECADF, 99),
    };

    private const int W = 128 + 15;

    /// <summary>The font's picture (decode_font), as indices.</summary>
    public static byte[] Decode(Rom rom, string lang)
    {
        var ft = kFontTypes[lang];
        byte[] widths;
        var remapper = new Dictionary<int, int>();
        if (lang == "pt")
        {
            byte[] w = rom.GetBytes(0x8EFC09, 121 * 3);
            widths = new byte[121];
            for (int i = 0; i < 121; i++)
                widths[i] = w[i * 3 + 2];
            // get_pt_remapper
            for (int i = 0; i < 121; i++)
            {
                int ch = (i & 0xf) | (i << 1) & 0xe0;
                remapper[ch] = w[i * 3 + 0];
                remapper[ch | 0x10] = w[i * 3 + 1];
            }
        }
        else
            widths = rom.GetBytes(ft.WidthAddr, ft.WidthCount);
        int hi = ft.Count / 32;
        int h = hi * 17;
        byte[] data = rom.GetBytes(ft.Addr, ft.Count * 16);
        var dst = new byte[W * h];
        for (int i = 0; i < ft.Count; i++)
        {
            int x = i % 16, y = i / 16;
            const int palBase = 6 * 16;
            int baseOffs = x * 9 + (y * 8 + (y >> 1)) * W;
            int offs = (remapper.TryGetValue(i, out int r) ? r : i) * 16;
            int toffs = baseOffs + W;
            for (int yy = 0; yy < 8; yy++)
            {
                int d0 = data[offs + yy * 2], d1 = data[offs + yy * 2 + 1];
                for (int xx = 0; xx < 8; xx++)
                {
                    int t = ((d0 >> xx) & 1) * 1 + ((d1 >> xx) & 1) * 2;
                    dst[toffs + yy * W + (7 - xx)] = (byte)(t + palBase);
                }
            }
            if ((y & 1) == 0)
            {
                int j = (y >> 1) * 16 + x;
                if (j < widths.Length)
                {
                    int at = baseOffs + widths[j] - 1;
                    dst[at < 0 ? at + dst.Length : at] = 255;   // (Python's negative index)
                }
            }
        }
        return dst;
    }

    /// <summary>The font read back from its picture (encode_font_from_png): the 2-bit tiles and the widths.</summary>
    public static (byte[] Data, byte[] Widths) Encode(byte[] fontData, string lang)
    {
        var dst = new byte[256 * 16];
        var widths = new List<byte>();
        for (int i = 0; i < 256; i++)
        {
            int x = i % 16, y = i / 16;
            int baseOffs = x * 9 + (y * 8 + (y >> 1)) * W;
            if ((y & 1) == 0)
            {
                int k = 0;
                for (; k < 8; k++)
                    if (fontData[baseOffs + k] == 255)
                        break;
                widths.Add((byte)(k == 8 ? 8 : k + 1));
            }
            int offs = baseOffs + W, toffs = i * 16;
            for (int yy = 0; yy < 8; yy++)
            {
                int d0 = 0, d1 = 0;
                for (int xx = 0; xx < 8; xx++)
                {
                    int pixel = fontData[offs + yy * W + 7 - xx];
                    d0 |= (pixel & 1) << xx;
                    d1 |= ((pixel >> 1) & 1) << xx;
                }
                dst[toffs + yy * 2 + 0] = (byte)d0;
                dst[toffs + yy * 2 + 1] = (byte)d1;
            }
        }
        int charsPerLang = kFontTypes[lang].WidthCount;
        return (dst, widths.GetRange(0, System.Math.Min(charsPerLang, widths.Count)).ToArray());
    }
}
