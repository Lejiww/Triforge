using System;
using System.Collections.Generic;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port customisation, the open world (<see cref="OpenWorld"/>): the ground mended where two areas do not meet. The
/// game never shows two areas side by side, so some of its maps stop short at their border: a wood or a cliff cut in a
/// straight line where the next area begins. The few tiles that make them meet are laid over the game's map, with its
/// own tiles, before the mods' (which stay on top). Only the open world does it: off, the maps are the C's.
/// <para>
/// Only the game's own ground is mended (<see cref="s_game"/>): a map changed in the editor stays as it was made.
/// </para>
/// <para>
/// A place to add must be one Link cannot reach before or after, or keep each tile's behavior: only the look changes.
/// </para>
/// </summary>
public static class OwBorders
{
    // The Light World: map16 tiles from (x, y) to the right, in tiles of the whole world (32 to a cell).
    private static readonly (int X, int Y, ushort[] Tiles)[] s_light =
    {
        // 28 / 30: the end of the wall's upper step, and a scrap of cliff in the desert's corner
        (0, 192, new ushort[] { 0x6ae, 0x6ae }),
        (26, 192, new ushort[] { 0xd2, 0x6ae, 0x6ae }),
        (0, 193, new ushort[] { 0x6ae }),
        (26, 193, new ushort[] { 0xd0, 0xd2 }),
        (26, 194, new ushort[] { 0xdc, 0xd0 }),
        // 29 / 30 / 32: the wood and the plateau's edge go on through the desert's corner
        (49, 192, new ushort[] { 0x21c, 0x15b, 0x16a, 0x1, 0x2, 0x0, 0x1, 0x2, 0x0, 0x1, 0x2, 0x0, 0x1, 0x2, 0x0 }),
        (49, 193, new ushort[] { 0x21c, 0x15b, 0x16a, 0x83, 0x25, 0x82, 0x83, 0x44, 0xa, 0xb, 0xc, 0xa, 0xb, 0xc, 0xa }),
        (49, 194, new ushort[] { 0x171, 0x166, 0x158, 0x21a, 0x88, 0x86, 0x87, 0x53, 0x14, 0x15, 0x16, 0x14, 0x15, 0x16, 0x14 }),
        (50, 195, new ushort[] { 0x171, 0x166, 0x158, 0x21a, 0x218, 0x34, 0x89, 0x1c, 0x1d, 0x1e, 0x1c, 0x1d, 0x1e, 0x1c }),
        (51, 196, new ushort[] { 0x171, 0x166, 0x158, 0x21a, 0x218, 0xf1, 0x4e, 0x4f, 0xd6, 0xd7, 0x7, 0x8, 0x9 }),
        (52, 197, new ushort[] { 0x171, 0x166, 0x158, 0x21a, 0x9a, 0x9b, 0x9c, 0x9d, 0xde, 0x11, 0x12, 0x13 }),
        (53, 198, new ushort[] { 0x171, 0x166, 0x158, 0x21a, 0x218, 0x34, 0x34, 0xbe, 0x1, 0x2, 0x0 }),
        (54, 199, new ushort[] { 0x171, 0x166, 0x158, 0x21a, 0x218, 0x34, 0xe7, 0x83, 0x25, 0x82 }),
        (55, 200, new ushort[] { 0x171, 0x166, 0x158, 0x21a, 0x1c2, 0x1c2, 0x87, 0x88, 0x86 }),
        (56, 201, new ushort[] { 0x171, 0x166, 0x225, 0x1d5, 0x1d5, 0x1d5, 0x1d5, 0x1d5 }),
        (57, 202, new ushort[] { 0x171, 0x165, 0x165, 0x165, 0x165, 0x165, 0x165 }),
        // 30 / 32 / 3a: the desert's wall goes on down to the one in 3a, two cut cliffs taken away
        (62, 217, new ushort[] { 0xd2, 0x6ae }),
        (61, 218, new ushort[] { 0xe6, 0xc5, 0x6ae }),
        (61, 219, new ushort[] { 0xc4, 0xc5, 0x6ae, 0xc6 }),
        (79, 219, new ushort[] { 0xc6, 0xc6, 0xc6, 0xc6, 0xc6 }),
        (61, 220, new ushort[] { 0xcf, 0xd0, 0xd2, 0xc6, 0xc6 }),
        (78, 220, new ushort[] { 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6 }),
        (61, 221, new ushort[] { 0x303, 0xc8, 0xd0, 0xd2, 0xc6, 0xc6 }),
        (77, 221, new ushort[] { 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6 }),
        (62, 222, new ushort[] { 0xc7, 0xc8, 0xd0, 0xd2, 0xc6, 0xc6 }),
        (77, 222, new ushort[] { 0xc6, 0xc6, 0xc6, 0xc6 }),
        (82, 222, new ushort[] { 0xc6, 0xc6, 0xc6, 0xc6 }),
        (63, 223, new ushort[] { 0xc7, 0xc8, 0xd0, 0xd2, 0xc6, 0xc6 }),
        (77, 223, new ushort[] { 0xc6, 0xc6, 0xc6 }),
        (82, 223, new ushort[] { 0xc6, 0xc6, 0xc6, 0xc6 }),
    };

    // The game's own tiles under an area's mended ones, as Check adds them up.
    private static readonly Dictionary<int, uint> s_game = new() { [0x30] = 0xf3f9c64b, [0x32] = 0x92bdf3f2 };

    private static readonly Dictionary<int, List<(int X, int Y, ushort Tile)>> s_cells = ByArea();

    private static Dictionary<int, List<(int, int, ushort)>> ByArea()
    {
        var cells = new Dictionary<int, List<(int, int, ushort)>>();
        foreach (var (x, y, tiles) in s_light)
            for (int i = 0; i < tiles.Length; i++)
            {
                int area = Overworld.GameAreaHeadOfC((y >> 5) * 8 + (x + i >> 5));
                if (!cells.TryGetValue(area, out var list))
                    cells[area] = list = new();
                list.Add((x + i - (area & 7) * 32, y - (area >> 3) * 32, tiles[i]));
            }
        return cells;
    }

    /// <summary>The mended tiles of an area, from its top left corner.</summary>
    public static IReadOnlyList<(int X, int Y, ushort Tile)> Of(int area) =>
        s_cells.TryGetValue(area, out var list) ? list : Array.Empty<(int, int, ushort)>();

    /// <summary>The game just decoded an area's map into dung_bg2: its mended tiles over it.</summary>
    public static void Mend(int area)
    {
        if (!OpenWorld.Enabled || !s_game.TryGetValue(area, out uint game) || OwLayout.Custom || Check(area) != game)
            return;
        foreach (var (x, y, tile) in Of(area))
            Set_dung_bg2(y * 64 + x, tile);
    }

    private static uint Check(int area)
    {
        uint sum = 17;
        foreach (var (x, y, _) in Of(area))
            sum = sum * 31 + Get_dung_bg2(y * 64 + x);
        return sum;
    }
}
