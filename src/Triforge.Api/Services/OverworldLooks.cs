using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// The open world (docs/dev/open-world.md): how a game area's cells look when the screen draws them with another
/// area's graphics and colors. While Link is in one area the console's video memory holds that area's tiles and
/// colors only, so the neighbours the view reaches into are drawn with them: a border stays open when that looks the
/// same (<see cref="IWorldRules.AreaLookDifference"/>). Measured from the player's game data, apart from the game
/// (GraphicsRegistry's area pictures), once per pair of areas.
/// </summary>
internal static class OverworldLooks
{
    private static readonly Dictionary<(int, int), int> s_known = new();

    /// <summary>A pixel looks different when one of its channels is off by more than this.</summary>
    private const int kChannelTolerance = 24;

    /// <summary>
    /// The share (thousandths) of the pixels of <paramref name="seen"/>'s cells next to <paramref name="from"/>'s
    /// (their whole 512 x 512, sideways and diagonally) that look different drawn with <paramref name="from"/>'s
    /// graphics; 0 for the same area, -1 for areas of different worlds or past the 64 cells of a world.
    /// </summary>
    public static int Difference(int from, int seen)
    {
        from &= 0x7f;
        seen &= 0x7f;
        if (from == seen)
            return 0;
        if ((from & 0x40) != (seen & 0x40))
            return -1;
        if (s_known.TryGetValue((from, seen), out int known))
            return known;
        int result;
        try
        {
            result = Measure(from, seen);
        }
        catch (Exception)
        {
            result = -1;
        }
        s_known[(from, seen)] = result;
        return result;
    }

    private static int Measure(int from, int seen)
    {
        int world = from & 0x40;
        var gr = GraphicsRegistry.Instance;
        var map = OverworldMap.Instance;
        long diff = 0, all = 0;
        for (int cell = 0; cell < 64; cell++)
        {
            if (Overworld.GameAreaHead(cell) != (seen & 0x3f) || !NextTo(cell, from & 0x3f))
                continue;
            var tiles = map.GameScreenMap((AreaId)(cell | world));
            for (int ty = 0; ty < 32; ty++)
                for (int tx = 0; tx < 32; tx++)
                {
                    var own = gr.TilePixels((AreaId)seen, tiles[ty, tx], false);
                    var other = gr.TilePixels((AreaId)from, tiles[ty, tx], false);
                    for (int i = 0; i < 256; i++)
                    {
                        all++;
                        if (Differs(own[i], other[i]))
                            diff++;
                    }
                }
        }
        return all == 0 ? -1 : (int)(diff * 1000 / all);
    }

    // The cell touches (sideways or diagonally) a cell of the area whose head is `head`.
    private static bool NextTo(int cell, int head)
    {
        int cx = cell & 7, cy = cell >> 3;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int x = cx + dx, y = cy + dy;
                if ((dx | dy) != 0 && (uint)x < 8 && (uint)y < 8 && Overworld.GameAreaHead(y * 8 + x) == head)
                    return true;
            }
        return false;
    }

    private static bool Differs(uint a, uint b)
    {
        for (int sh = 0; sh < 24; sh += 8)
            if (Math.Abs((int)(a >> sh & 255) - (int)(b >> sh & 255)) > kChannelTolerance)
                return true;
        return false;
    }
}
