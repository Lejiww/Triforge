using System;

namespace Triforge.ZeldaGame;

/// <summary>
/// The file select's "OPTIONS" entry (customisation on): COPY / ERASE one line higher and OPTIONS under them, in the
/// file select's 8x16 font (BG3); choosing it opens the HD options (Presentation.Ui.OptionsScreen) over the paused file select.
/// </summary>
public static class OptionsMenu
{
    private const int kBg3Map = 0x6000;   // BG3 tilemap: text
    private const ushort kPalBig = 0x1800;  // 8x16: white, blue outline
    private const int kBlank = 0xa9;

    private static void PutTile(int map, int row, int col, ushort word)
    {
        if ((uint)row < 32 && (uint)col < 32)
            ZeldaRtl.Env.vram[map + row * 32 + col] = word;
    }

    /// <summary>8x16 font: top tile = code, bottom tile = code + 0x10 (space stays 0xa9).</summary>
    private static void PutBig(int row, int col, string s, ushort pal)
    {
        for (int i = 0; i < s.Length; i++)
        {
            int code = FontCode(s[i]);
            PutTile(kBg3Map, row, col + i, (ushort)(pal | code));
            PutTile(kBg3Map, row + 1, col + i, (ushort)(pal | (code == kBlank ? kBlank : code + 0x10)));
        }
    }

    /// <summary>Character -> top tile of the 8x16 font (BG3 tiles at 0x7000).</summary>
    public static int FontCode(char c)
    {
        c = c switch
        {
            'é' or 'è' or 'ê' or 'ë' => 'e', 'É' or 'È' or 'Ê' => 'E', 'à' or 'â' => 'a', 'À' or 'Â' => 'A',
            'ç' => 'c', 'Ç' => 'C', 'î' or 'ï' => 'i', 'ô' => 'o', 'ù' or 'û' => 'u', _ => c,
        };
        if (c >= 'A' && c <= 'P') return 0x00 + (c - 'A');
        if (c >= 'Q' && c <= 'Z') return 0x20 + (c - 'Q');
        if (c >= 'a' && c <= 'f') return 0x2a + (c - 'a');
        if (c >= 'g' && c <= 'v') return 0x40 + (c - 'g');
        if (c >= 'w' && c <= 'z') return 0x60 + (c - 'w');
        if (c >= '0' && c <= '9') return 0x64 + (c - '0');
        return c switch
        {
            '!' => 0x6e, '?' => 0x6f, '-' => 0x80, '.' => 0x81, ',' => 0x82, '>' => 0x84,
            '(' => 0x85, ')' => 0x86, '\'' => 0xa1,
            _ => kBlank,
        };
    }

    /// <summary>File select hook (customisation on): COPY / ERASE one line higher and the "OPTIONS" line.</summary>
    public static void DrawFileSelectEntries()
    {
        // COPY and ERASE as the game's data writes them (its language: its file select's tile map, kBgTilemap_2, rows
        // 22 and 24), one line higher; OPTIONS under them, as long as the longest so that nothing is left behind
        ushort[][] rows = { Row(22), Row(23), Row(24), Row(25) };
        if (Array.TrueForAll(rows, r => r != null))
        {
            for (int r = 0; r < 4; r++)
                for (int i = 0; i < rows[r].Length; i++)
                    PutTile(kBg3Map, 20 + r, 6 + i, rows[r][i]);
            int len = Math.Max(rows[0].Length, rows[2].Length);
            PutBig(24, 6, "OPTIONS".PadRight(len), kPalBig);
            return;
        }
        PutBig(20, 6, "COPY  PLAYER", kPalBig);
        PutBig(22, 6, "ERASE PLAYER", kPalBig);
        PutBig(24, 6, "OPTIONS     ", kPalBig);
    }

    /// <summary>File select hook of the Japanese screens (customisation on): its ERASE ("KILL") one entry higher, over
    /// the empty rows under COPY, and "OPTIONS" where it was, in its font's letters two columns apart.</summary>
    public static void DrawFileSelectEntriesJapanese()
    {
        const ushort kJpBlank = 0x188, kJpPal = 0x1c00;
        ushort[][] rows = { Row(25, 5), Row(26, 5) };
        if (!Array.TrueForAll(rows, r => r != null))
            return;
        for (int r = 0; r < 2; r++)
            for (int i = 0; i < rows[r].Length; i++)
                PutTile(kBg3Map, 23 + r, 5 + i, rows[r][i]);
        string s = "OPTIONS";
        int len = Math.Max(rows[0].Length, 2 * s.Length - 1);
        for (int i = 0; i < len; i++)
        {
            ushort top = kJpBlank, bottom = kJpBlank;
            if (i % 2 == 0 && i / 2 < s.Length)
            {
                int code = 0xaa + (s[i / 2] - 'A');   // the font's A-Z
                top = (ushort)(kJpPal | (code & 0xf0) << 1 | code & 0x0f);
                bottom = (ushort)(top + 0x10);
            }
            PutTile(kBg3Map, 25, 5 + i, top);
            PutTile(kBg3Map, 26, 5 + i, bottom);
        }
    }

    // The words of the file select's tile map (kBgTilemap_2: stripes, the address high byte first) on that row of the
    // text layer, from that column; null when it has none there.
    private static ushort[] Row(int row, int col = 6)
    {
        byte[] d = Assets.GetBgTilemap(2);
        int want = kBg3Map + row * 32 + col;
        for (int p = 0; d != null && p + 4 <= d.Length && (d[p] & 0x80) == 0;)
        {
            int addr = d[p] << 8 | d[p + 1];
            bool repeat = (d[p + 2] & 0x40) != 0;
            int len = ((d[p + 2] << 8 | d[p + 3]) & 0x3fff) + 1;
            if (addr == want && !repeat)
            {
                var w = new ushort[len / 2];
                for (int i = 0; i < w.Length; i++)
                    w[i] = (ushort)(d[p + 4 + 2 * i] | d[p + 5 + 2 * i] << 8);
                return w;
            }
            p += 4 + (repeat ? 2 : len);
        }
        return null;
    }
}
