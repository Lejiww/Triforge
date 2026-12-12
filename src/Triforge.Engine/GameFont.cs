using Microsoft.Xna.Framework;
using Triforge.ZeldaGame;

namespace Triforge.Engine;

/// <summary>
/// The item menu's 8x8 HUD tiles (letters, box frame), decompressed from the game's own 2bpp graphics packs
/// (0x6B = BG3 tiles 0x80-0xFF, 0x69 = tiles 0x100-0x17F, as LoadDefaultGraphics uploads them), so screens drawn
/// outside the PPU, like the Escape menu, look like the game whatever is in VRAM. Digits are the options
/// screen's own (the HUD's are see-through).
/// </summary>
public static class GameFont
{
    private static byte[] s_tiles;   // 2bpp tiles 0x80-0x17F, 16 bytes each

    public const int FrameCorner = 0xfb, FrameEdge = 0xf9, FrameSide = 0xfc, Blank = 0xf5;

    private static void Load()
    {
        s_tiles = new byte[0x2000];
        var tmp = new byte[0x4000];
        LoadGfx.Decomp_spr(tmp, 0, 0x6b);
        System.Array.Copy(tmp, 0, s_tiles, 0, 0x800);
        System.Array.Clear(tmp);
        LoadGfx.Decomp_spr(tmp, 0, 0x69);
        System.Array.Copy(tmp, 0, s_tiles, 0x800, 0x800);
    }

    /// <summary>Color index (0-3) of pixel (x, y) of a HUD tile 0x80-0x17F.</summary>
    public static int Pixel(int tile, int x, int y)
    {
        if (s_tiles == null)
            Load();
        int o = (tile - 0x80) * 16 + y * 2;
        return (s_tiles[o] >> (7 - x) & 1) | (s_tiles[o + 1] >> (7 - x) & 1) << 1;
    }

    /// <summary>Draws a tile into an RGBA buffer; pal = colors of indexes 1-3 (0 stays transparent).</summary>
    public static void DrawTile(Color[] dst, int dstW, int px, int py, int tile, Color[] pal, bool hflip = false, bool vflip = false)
    {
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
            {
                int c = Pixel(tile, hflip ? 7 - x : x, vflip ? 7 - y : y);
                if (c != 0)
                    dst[(py + y) * dstW + px + x] = pal[c];
            }
    }

    // Digits and scroll arrows in the HUD letters' style (6x6 strokes, '2'): the HUD's own digits have a see-through
    // background.
    private static readonly string[][] kDigits =
    {
        new[] { " 2222 ", "2    2", "2   22", "2 22 2", "22   2", " 2222 " },   // 0
        new[] { "  22  ", " 2 2  ", "   2  ", "   2  ", "   2  ", " 22222" },
        new[] { " 2222 ", "2    2", "    2 ", "  22  ", " 2    ", "222222" },
        new[] { "22222 ", "     2", "  222 ", "     2", "     2", "22222 " },
        new[] { "   22 ", "  2 2 ", " 2  2 ", "222222", "    2 ", "    2 " },
        new[] { "222222", "2     ", "22222 ", "     2", "     2", "22222 " },
        new[] { " 2222 ", "2     ", "22222 ", "2    2", "2    2", " 2222 " },
        new[] { "222222", "     2", "    2 ", "   2  ", "  2   ", "  2   " },
        new[] { " 2222 ", "2    2", " 2222 ", "2    2", "2    2", " 2222 " },
        new[] { " 2222 ", "2    2", "2    2", " 22222", "     2", " 2222 " },   // 9
        new[] { "  22  ", " 2222 ", "222222", "  22  ", "  22  ", "  22  " },   // up arrow
        new[] { "  22  ", "  22  ", "  22  ", "222222", " 2222 ", "  22  " },   // down arrow
    };

    /// <summary>One character: HUD letters, digits in the HUD letters' style, '.' as the HUD dot, a few signs, else blank.</summary>
    public static void DrawChar(Color[] dst, int dstW, int px, int py, char ch, Color[] pal)
    {
        ch = char.ToUpperInvariant(ch);
        if (ch >= '0' && ch <= '9')
        {
            var g = kDigits[ch - '0'];
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    bool on = y >= 1 && y <= 6 && x >= 1 && x <= 6 && g[y - 1][x - 1] == '2';
                    dst[(py + y) * dstW + px + x] = pal[on ? 2 : 3];
                }
            return;
        }
        if (kPunctuation.TryGetValue(ch, out var p) || NoLatinLetters && kLetters.TryGetValue(ch, out p))
        {
            // Signs the HUD has no tile for, drawn in the same style as the digits (6x6, black around).
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    bool on = y >= 1 && y <= 6 && x >= 1 && x <= 6 && p[y - 1][x - 1] == '#';
                    dst[(py + y) * dstW + px + x] = pal[on ? 2 : 3];
                }
            return;
        }
        int tile = ch >= 'A' && ch <= 'Z' ? 0x150 + (ch - 'A') : ch == '.' ? 0x16a : Blank;
        DrawTile(dst, dstW, px, py, tile, pal);
    }

    /// <summary>The HUD's letters' tiles hold another alphabet (the Japanese versions' kana): the letters are drawn in
    /// the digits' style instead (the tables file's kHud_NoLatinLetters).</summary>
    private static bool NoLatinLetters => Triforge.ZeldaGame.VersionTables.Has("kHud_NoLatinLetters");

    // The letters in the digits' style (6x6), for a version whose HUD has none (X, Y, Z: kPunctuation).
    private static readonly System.Collections.Generic.Dictionary<char, string[]> kLetters = new()
    {
        ['A'] = new[] { "..##..", ".#..#.", "##..##", "######", "##..##", "##..##" },
        ['B'] = new[] { "#####.", "##..##", "#####.", "##..##", "##..##", "#####." },
        ['C'] = new[] { ".####.", "##..##", "##....", "##....", "##..##", ".####." },
        ['D'] = new[] { "####..", "##.##.", "##..##", "##..##", "##.##.", "####.." },
        ['E'] = new[] { "######", "##....", "#####.", "##....", "##....", "######" },
        ['F'] = new[] { "######", "##....", "#####.", "##....", "##....", "##...." },
        ['G'] = new[] { ".####.", "##....", "##.###", "##..##", "##..##", ".#####" },
        ['H'] = new[] { "##..##", "##..##", "######", "##..##", "##..##", "##..##" },
        ['I'] = new[] { "######", "..##..", "..##..", "..##..", "..##..", "######" },
        ['J'] = new[] { "...###", "....##", "....##", "....##", "##..##", ".####." },
        ['K'] = new[] { "##..##", "##.##.", "####..", "####..", "##.##.", "##..##" },
        ['L'] = new[] { "##....", "##....", "##....", "##....", "##....", "######" },
        ['M'] = new[] { "##..##", "######", "######", "##..##", "##..##", "##..##" },
        ['N'] = new[] { "##..##", "###.##", "######", "##.###", "##..##", "##..##" },
        ['O'] = new[] { ".####.", "##..##", "##..##", "##..##", "##..##", ".####." },
        ['P'] = new[] { "#####.", "##..##", "##..##", "#####.", "##....", "##...." },
        ['Q'] = new[] { ".####.", "##..##", "##..##", "##.###", "##..##", ".###.#" },
        ['R'] = new[] { "#####.", "##..##", "##..##", "#####.", "##.##.", "##..##" },
        ['S'] = new[] { ".#####", "##....", ".####.", "....##", "....##", "#####." },
        ['T'] = new[] { "######", "..##..", "..##..", "..##..", "..##..", "..##.." },
        ['U'] = new[] { "##..##", "##..##", "##..##", "##..##", "##..##", ".####." },
        ['V'] = new[] { "##..##", "##..##", "##..##", "##..##", ".####.", "..##.." },
        ['W'] = new[] { "##..##", "##..##", "##..##", "######", "######", "##..##" },
    };

    private static readonly System.Collections.Generic.Dictionary<char, string[]> kPunctuation = new()
    {
        ['>'] = new[] { "#.....", "###...", "#####.", "#####.", "###...", "#....." },
        // (the last letters: some versions of the game put other signs in their HUD tiles - the French one: Y, CH...)
        ['X'] = new[] { "##..##", ".####.", "..##..", "..##..", ".####.", "##..##" },
        ['Y'] = new[] { "##..##", "##..##", ".####.", "..##..", "..##..", "..##.." },
        ['Z'] = new[] { "######", "...##.", "..##..", ".##...", "##....", "######" },
        ['<'] = new[] { ".....#", "...###", ".#####", ".#####", "...###", ".....#" },
        ['^'] = new[] { "..##..", ".####.", "######", "......", "......", "......" },
        [':'] = new[] { "......", "..##..", "......", "......", "..##..", "......" },
        ['-'] = new[] { "......", "......", "######", "######", "......", "......" },
        ['!'] = new[] { "..##..", "..##..", "..##..", "..##..", "......", "..##.." },
        ['?'] = new[] { ".####.", "##..##", "...##.", "..##..", "......", "..##.." },
        [','] = new[] { "......", "......", "......", "..##..", "..##..", ".##..." },
        ['\''] = new[] { "..##..", "..##..", ".##...", "......", "......", "......" },
        ['/'] = new[] { "....##", "...##.", "..##..", ".##...", "##....", "#....." },
        ['('] = new[] { "...##.", "..##..", "..##..", "..##..", "..##..", "...##." },
        [')'] = new[] { ".##...", "..##..", "..##..", "..##..", "..##..", ".##..." },
        ['+'] = new[] { "......", "..##..", "######", "######", "..##..", "......" },
    };

    public static void DrawText(Color[] dst, int dstW, int px, int py, string s, Color[] pal)
    {
        foreach (char ch in s)
        {
            DrawChar(dst, dstW, px, py, ch, pal);
            px += 8;
        }
    }

    /// <summary>An item menu box (frame + black inside), w x h tiles.</summary>
    public static void DrawBox(Color[] dst, int dstW, int px, int py, int w, int h, Color[] pal)
    {
        for (int ty = 0; ty < h; ty++)
            for (int tx = 0; tx < w; tx++)
            {
                int x = px + tx * 8, y = py + ty * 8;
                bool l = tx == 0, r = tx == w - 1, t = ty == 0, b = ty == h - 1;
                if ((l || r) && (t || b))
                    DrawTile(dst, dstW, x, y, FrameCorner, pal, r, b);
                else if (t || b)
                    DrawTile(dst, dstW, x, y, FrameEdge, pal, false, b);
                else if (l || r)
                    DrawTile(dst, dstW, x, y, FrameSide, pal, r);
                else
                    DrawTile(dst, dstW, x, y, Blank, pal);
            }
    }
}
