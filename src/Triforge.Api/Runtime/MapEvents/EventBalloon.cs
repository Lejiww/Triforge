using System;
using System.Collections.Generic;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// RPG Maker's balloon icons, drawn over Link or an event's figure: a small white bubble with a sign in it (!, ?, a note,
/// a heart, anger, a drop of sweat, ..., Zz), popping up, shown a second, then gone.
/// </summary>
internal static class EventBalloon
{
    public static readonly string[] Names = { "Surprise (!)", "Question (?)", "Music note", "Heart", "Anger", "Sweat", "Silence (...)", "Sleep (Zz)" };

    // each sign: 8 x 8, '#' drawn
    private static readonly string[][] Signs =
    {
        new[] { "...##...", "...##...", "...##...", "...##...", "...##...", "........", "...##...", "...##..." },
        new[] { "..####..", ".##..##.", ".....##.", "....##..", "...##...", "........", "...##...", "...##..." },
        new[] { "...####.", "...#..#.", "...#..#.", "...#..#.", ".###.##.", "####.###", "####.###", ".##..##." },
        new[] { ".##..##.", "########", "########", "########", ".######.", "..####..", "...##...", "........" },
        new[] { ".##..##.", "##....##", "#..##..#", "..#..#..", "..#..#..", "#..##..#", "##....##", ".##..##." },
        new[] { "....#...", "...###..", "..#####.", "..#####.", ".#######", ".#######", "..#####.", "...###.." },
        new[] { "........", "........", "........", "........", "........", "##.##.##", "##.##.##", "........" },
        new[] { "#####...", "...#....", "..#.....", "#####...", "....####", ".....#..", "....#...", "....####" },
    };
    private static readonly uint[] SignColor = { 0xff2830e0, 0xffe07028, 0xff28a040, 0xff5040e8, 0xff2020c8, 0xffe0a040, 0xff303030, 0xffc07040 };

    private static readonly ModImage[] Pictures = new ModImage[8];

    /// <summary>A balloon's picture: 16 x 16, the bubble 16 x 13 with its tail below.</summary>
    public static ModImage Picture(int icon)
    {
        icon = Math.Clamp(icon, 0, 7);
        if (Pictures[icon] != null) return Pictures[icon];
        const uint White = 0xfff8f8f8, Dark = 0xff282828;
        var px = new uint[16 * 16];
        void Set(int x, int y, uint c) { if (x >= 0 && y >= 0 && x < 16 && y < 16) px[y * 16 + x] = c; }
        // the bubble: a rounded box, its outline, a tail at the bottom middle
        for (int y = 0; y < 13; y++)
            for (int x = 0; x < 16; x++)
            {
                bool corner = (x == 0 || x == 15) && (y == 0 || y == 12) || (x is 0 or 15) && (y is 1 or 11) || (y is 0 or 12) && (x is 1 or 14);
                if (corner) continue;
                bool edge = x == 0 || x == 15 || y == 0 || y == 12 || (x is 1 or 14) && (y is 1 or 11);
                Set(x, y, edge ? Dark : White);
            }
        Set(1, 1, Dark); Set(14, 1, Dark); Set(1, 11, Dark); Set(14, 11, Dark);
        for (int x = 6; x <= 9; x++) Set(x, 12, White);
        Set(6, 13, Dark); Set(7, 13, White); Set(8, 13, White); Set(9, 13, Dark);
        Set(7, 14, Dark); Set(8, 14, Dark);
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                if (Signs[icon][y][x] == '#') Set(4 + x, 2 + y, SignColor[icon]);
        return Pictures[icon] = new ModImage(16, 16, px);
    }
}
