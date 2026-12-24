using System;
using System.Collections.Generic;
using System.Linq;

using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// The signs the credits' letters lack, drawn as they are (big letters: 8 x 16, a dark edge; small ones: 8 x 8) in the
/// layer's tiles the credits leave empty.
/// </summary>
internal static class CreditsMarks
{
    private const int FirstTile = 0x140;   // (the second half of the text's tiles: nothing of the credits is there)
    private const int LayerTiles = 0x7000;

    // the ink of a big sign, its rows from the letters' first to one below their last
    private static readonly (char C, string[] Rows)[] kBig =
    {
        (':', new[] { "", "", "", "", ".#", ".#", "", "", ".#", ".#" }),
        ('.', new[] { "", "", "", "", "", "", "", "", "", ".#", ".#" }),
        (',', new[] { "", "", "", "", "", "", "", "", "", ".#", ".#", "#" }),
        ('/', new[] { "....#", "....#", "...#", "...#", "...#", "..#", "..#", ".#", ".#", ".#", "#" , "#" }),
        ('-', new[] { "", "", "", "", "", ".###" }),
        ('_', new[] { "", "", "", "", "", "", "", "", "", "", "#####" }),
        ('!', new[] { ".#", ".#", ".#", ".#", ".#", ".#", ".#", "", "", ".#", ".#" }),
        ('?', new[] { ".##", "#..#", "...#", "...#", "..#", ".#", ".#", "", "", ".#", ".#" }),
        ('\'', new[] { ".#", ".#", ".#" }),
        ('&', new[] { ".#", "#.#", "#.#", "#.#", ".#", ".#", "#.#.#", "#..#", "#..#", "#..#", ".##.#" }),
        ('#', new[] { "", "", ".#.#", ".#.#", "#####", ".#.#", ".#.#", "#####", ".#.#", ".#.#" }),
        ('(', new[] { "..#", ".#", "#", "#", "#", "#", "#", "#", "#", ".#", "..#" }),
        (')', new[] { "#", ".#", "..#", "..#", "..#", "..#", "..#", "..#", "..#", ".#", "#" }),
        ('+', new[] { "", "", "", "..#", "..#", "#####", "..#", "..#" }),
    };

    // a small sign's, on the letters' eight rows
    private static readonly (char C, string[] Rows)[] kSmall =
    {
        (',', new[] { "", "", "", "", "", ".##", ".#" }), ('\'', new[] { "", ".##", ".#" }), ('-', new[] { "", "", "", ".####" }), ('.', new[] { "", "", "", "", "", ".##", ".##" }),
        ('!', new[] { "", ".##", ".##", ".##", "", "", ".##" }), ('?', new[] { "", ".###", "....#", "..##", "", "", "..#" }),
        (':', new[] { "", "", ".##", "", "", ".##" }), ('/', new[] { "", "....#", "...#", "...#", "..#", "..#", ".#" }),
    };

    private static readonly SortedDictionary<int, (char C, bool Bottom)> s_used = new();

    private static int Slot((char C, string[] Rows)[] of, char c) => Array.FindIndex(of, m => m.C == c);

    /// <summary>The tile of a small sign, -1: none.</summary>
    public static int Small(char c) => Slot(kSmall, c) is >= 0 and var k ? Used(FirstTile + kBig.Length * 2 + k, c, false) : -1;

    /// <summary>The tile of a big sign's upper or lower half, -1: none.</summary>
    public static int Big(char c, bool bottom) => Slot(kBig, c) is >= 0 and var k ? Used(FirstTile + k * 2 + (bottom ? 1 : 0), c, bottom) : -1;

    private static int Used(int tile, char c, bool bottom)
    {
        s_used[tile] = (c, bottom);
        return tile;
    }

    /// <summary>The sign a tile of theirs is, null for the others.</summary>
    public static (char C, bool Bottom)? Of(int tile) => s_used.TryGetValue(tile, out var mark) ? mark : null;

    /// <summary>The tiles of the signs written, during the credits.</summary>
    public static void Draw()
    {
        foreach (int tile in s_used.Keys)
            Tile(tile).CopyTo(ZeldaRtl.Env.vram.AsSpan(LayerTiles + tile * 8));
    }

    // Its eight rows of two planes: the ink (2) in a dark edge (1) for the big ones, in a light one (3) for the small ones.
    private static ushort[] Tile(int tile)
    {
        int k = tile - FirstTile;
        bool big = k < kBig.Length * 2;
        string[] rows = big ? kBig[k / 2].Rows : kSmall[k - kBig.Length * 2].Rows;
        int top = big ? 2 - (k & 1) * 8 : 0;
        bool Ink(int x, int y) => y - top is var r && r >= 0 && r < rows.Length && x > 0 && x <= rows[r].Length && rows[r][x - 1] == '#';
        var words = new ushort[8];
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
            {
                int colour = Ink(x, y) ? 2 : Enumerable.Range(0, 9).Any(n => Ink(x + n % 3 - 1, y + n / 3 - 1)) ? big ? 1 : 3 : 0;
                words[y] |= (ushort)((colour & 1) << 7 - x | (colour >> 1) << 15 - x);
            }
        return words;
    }
}
