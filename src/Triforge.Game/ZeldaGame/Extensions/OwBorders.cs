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
    // Map16 tiles from (x, y) to the right, in tiles of the whole world (32 to a cell). The same in both worlds:
    private static readonly (int X, int Y, ushort[] Tiles)[] s_both =
    {
        // the palaces' north and west: the cliff joins their wall
        (221, 86, new ushort[] { 0xc8, 0x176 }),
        (208, 87, new ushort[] { 0x34 }),
        (221, 87, new ushort[] { 0x303, 0xd3, 0xc4 }),
        (221, 88, new ushort[] { 0xc5, 0xd5, 0xc4 }),
        (211, 89, new ushort[] { 0xc4, 0x106, 0x165, 0x166 }),
        (221, 89, new ushort[] { 0xc5, 0xd5, 0xc4 }),
        (210, 90, new ushort[] { 0x105, 0x106, 0xc6, 0xc6, 0x171, 0x166 }),
        (220, 90, new ushort[] { 0x106, 0xc6, 0xd5, 0xc4 }),
        (186, 91, new ushort[] { 0x34 }),
        (190, 91, new ushort[] { 0xc4, 0x106, 0x165, 0x165, 0x165, 0x166 }),
        (209, 91, new ushort[] { 0x105, 0x106, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0x165, 0x165, 0x165, 0x165, 0x107, 0xc6, 0xd5, 0xc4 }),
        (186, 92, new ushort[] { 0x34 }),
        (189, 92, new ushort[] { 0xc4, 0xc4, 0xc5, 0xc6, 0xc6, 0xc6, 0x171, 0x166 }),
        (208, 92, new ushort[] { 0xc4, 0x106, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xd5, 0xc4 }),
        (189, 93, new ushort[] { 0xc4, 0x106, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0x171, 0x166 }),
        (207, 93, new ushort[] { 0x105, 0x106, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xd5, 0xc4 }),
        (189, 94, new ushort[] { 0xcf, 0xd0, 0xd1, 0xd1, 0xd1, 0xd2, 0xc6, 0xc6, 0xc6, 0x165, 0x165, 0x165, 0x165, 0x165, 0x165, 0x165, 0x165, 0x165, 0x165, 0x107, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xd5, 0xc4 }),
        (189, 95, new ushort[] { 0x303, 0xc8, 0xc8, 0xc8, 0xd0, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd2, 0xd5, 0xc4 }),
        (189, 96, new ushort[] { 0xc5, 0xc7, 0xcc, 0xcc, 0xc8 }),
        (189, 97, new ushort[] { 0xc5, 0xc6, 0x17e }),
        (189, 98, new ushort[] { 0xc5, 0xab, 0x21c }),
        (189, 99, new ushort[] { 0xc5, 0x385, 0x21c }),
        (189, 100, new ushort[] { 0xc5, 0x385, 0x21c }),
        (189, 101, new ushort[] { 0xc5, 0xab, 0x21c }),
        (189, 102, new ushort[] { 0xc5, 0x385, 0x21c }),
        (189, 103, new ushort[] { 0xc5, 0xab, 0x21c }),
        (188, 104, new ushort[] { 0x1e9, 0xc5, 0xc6, 0x21c }),
        (186, 105, new ushort[] { 0x34 }),
        (189, 105, new ushort[] { 0xc6, 0xab, 0x21c }),
        (189, 106, new ushort[] { 0xd0, 0xd2, 0x21c }),
        (190, 107, new ushort[] { 0xc5, 0x21c }),
        (190, 108, new ushort[] { 0xc5, 0x21c }),
        (190, 109, new ushort[] { 0xc5, 0x21c }),
        (190, 110, new ushort[] { 0xc5, 0x21c }),
        (190, 111, new ushort[] { 0xc5, 0x21c }),
        (190, 112, new ushort[] { 0xc5, 0x21c }),
        (190, 113, new ushort[] { 0xc5, 0x21c }),
        (190, 114, new ushort[] { 0xc5, 0x21c }),
        (190, 115, new ushort[] { 0xc5, 0x21c }),
        (190, 116, new ushort[] { 0xc5, 0x21c }),
        // south of the palaces: the plateau's two slopes meet above the ravine
        (215, 160, new ushort[] { 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6 }),
        (225, 160, new ushort[] { 0xc6 }),
        (229, 160, new ushort[] { 0x17e, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1 }),
        (213, 161, new ushort[] { 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd2, 0xc6, 0xab, 0xc6, 0xc6, 0x385, 0xc6, 0xc6, 0x17e, 0x183 }),
        (220, 162, new ushort[] { 0xd0, 0xd2, 0xc6, 0x640, 0xc6, 0xc6, 0xc6, 0x17e, 0x183 }),
        (221, 163, new ushort[] { 0xd0, 0xd2, 0xc6, 0xc6, 0xc6, 0x17e, 0x183 }),
        (222, 164, new ushort[] { 0xd0, 0xd1, 0xd1, 0x17e, 0x183 }),
        (224, 165, new ushort[] { 0x15b, 0x183 }),
        // the ravine's foot: the cave's cliff leans on it
        (243, 188, new ushort[] { 0xc6 }),
        (242, 189, new ushort[] { 0xc6, 0xc6 }),
        (227, 190, new ushort[] { 0xc6 }),
        (241, 190, new ushort[] { 0xc6, 0xc6, 0x17e }),
        (224, 191, new ushort[] { 0x15b, 0x15b, 0x15b, 0xc6, 0xc6 }),
        (240, 191, new ushort[] { 0xc6, 0xc6, 0xc6, 0x183 }),
        (224, 192, new ushort[] { 0x175, 0x15b, 0x15b, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0x17e, 0xd1, 0xd1, 0xd1, 0x183 }),
        (225, 193, new ushort[] { 0x175, 0x220, 0x17e, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0x183 }),
        (226, 194, new ushort[] { 0x17f, 0x183 }),
        // the ice lake's and the lake's west: the cliff tops and the ring between
        (160, 195, new ushort[] { 0x17e }),
        (159, 196, new ushort[] { 0x17e, 0x183 }),
        (158, 197, new ushort[] { 0xd1, 0x183, 0x153 }),
        (158, 198, new ushort[] { 0x520, 0x153, 0x257 }),
        (158, 199, new ushort[] { 0xcc, 0x257 }),
        (158, 200, new ushort[] { 0x385, 0x385 }),
        (159, 201, new ushort[] { 0xc6 }),
        (159, 202, new ushort[] { 0x109 }),
        (159, 203, new ushort[] { 0x10c }),
        (160, 211, new ushort[] { 0x166 }),
        (160, 212, new ushort[] { 0x21c }),
        (160, 213, new ushort[] { 0x21c }),
        (159, 214, new ushort[] { 0xd1, 0x183 }),
        (158, 215, new ushort[] { 0xc8, 0x520, 0x153 }),
        (158, 216, new ushort[] { 0xc7, 0xcc, 0x257 }),
        (158, 217, new ushort[] { 0x385, 0x17e, 0xd1, 0xd1 }),
        (158, 218, new ushort[] { 0x385, 0x21c, 0x15b, 0x15b }),
        (158, 219, new ushort[] { 0x385, 0x21c, 0x15b, 0x15b }),
        (158, 220, new ushort[] { 0x385, 0x21c }),
        (159, 221, new ushort[] { 0x21c }),
        (161, 221, new ushort[] { 0x166 }),
        (159, 222, new ushort[] { 0x21c }),
        (159, 223, new ushort[] { 0x21c }),
        (159, 224, new ushort[] { 0x21c }),
        (159, 225, new ushort[] { 0x21c }),
        (159, 226, new ushort[] { 0x21c }),
        // the lake's east: the plateau's end
        (224, 214, new ushort[] { 0x166 }),
        (224, 215, new ushort[] { 0x21c }),
        (222, 216, new ushort[] { 0xc5 }),
        (224, 216, new ushort[] { 0x21c }),
        (223, 217, new ushort[] { 0x385, 0x21c }),
        (224, 218, new ushort[] { 0x171 }),
        (222, 220, new ushort[] { 0xd1, 0xd1, 0xd2 }),
        (222, 221, new ushort[] { 0xc4, 0xc4, 0xc5 }),
        (222, 222, new ushort[] { 0x106 }),
        (224, 222, new ushort[] { 0xc5 }),
        (224, 223, new ushort[] { 0xc5 }),
        (224, 224, new ushort[] { 0xc5 }),
        (224, 225, new ushort[] { 0xc5 }),
        (224, 226, new ushort[] { 0xc5 }),
        (224, 227, new ushort[] { 0xc5 }),
        // the mountain: the tower's cliff and its terrace
        (160, 28, new ushort[] { 0x153 }),
        (156, 31, new ushort[] { 0xcc }),
        (156, 32, new ushort[] { 0xd0 }),
        (158, 32, new ushort[] { 0xc6 }),
        (157, 33, new ushort[] { 0xd0, 0xd1 }),
        (158, 37, new ushort[] { 0xc8, 0xd0 }),
    };

    // The Light World's own.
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
        // the palaces' west, further south, and the plateau below
        (190, 148, new ushort[] { 0xcf, 0xc9 }),
        (190, 149, new ushort[] { 0x303, 0xcc }),
        (190, 150, new ushort[] { 0xc5, 0xc6, 0xc6, 0x21c, 0x15b }),
        (189, 151, new ushort[] { 0xc4, 0xc5, 0xc6, 0xc6, 0x183, 0x175 }),
        (189, 152, new ushort[] { 0x1e9, 0xd0, 0xd1, 0x183, 0x153, 0x34c }),
        (189, 153, new ushort[] { 0x303, 0xc8, 0x520, 0x153, 0x186, 0x355 }),
        (188, 154, new ushort[] { 0xd5, 0x32a, 0xdb, 0xe3, 0x186 }),
        (191, 155, new ushort[] { 0x34 }),
        (191, 156, new ushort[] { 0x34 }),
        (191, 157, new ushort[] { 0x34, 0x34 }),
        (191, 158, new ushort[] { 0x34, 0x34, 0x34 }),
        (191, 159, new ushort[] { 0x34, 0x34, 0x34 }),
        // south of the palaces: the plateau's two slopes meet above the ravine
        (214, 154, new ushort[] { 0x34 }),
        (212, 160, new ushort[] { 0xc6, 0xc6, 0xc6 }),
        (224, 160, new ushort[] { 0x640 }),
        (226, 160, new ushort[] { 0x385, 0xc6, 0x640 }),
        (213, 166, new ushort[] { 0xe1 }),
        // the ice lake's and the lake's west: the cliff tops and the ring between
        (160, 202, new ushort[] { 0x77d }),
        (160, 203, new ushort[] { 0x77e }),
        (161, 210, new ushort[] { 0x21e }),
        (161, 211, new ushort[] { 0x77f }),
        (160, 220, new ushort[] { 0x15b, 0x15b }),
        // the lake's east: the plateau's end
        (222, 214, new ushort[] { 0x106, 0x165 }),
        (222, 215, new ushort[] { 0xc5, 0x385 }),
        (223, 216, new ushort[] { 0x385 }),
        (223, 218, new ushort[] { 0x385 }),
        (223, 219, new ushort[] { 0x385, 0xc6 }),
        // the mountain: the tower's cliff and its terrace
        (160, 26, new ushort[] { 0x183, 0x17f, 0x183, 0x17f, 0x166 }),
        (159, 27, new ushort[] { 0x183, 0x178, 0x178, 0x153, 0x257 }),
        (159, 28, new ushort[] { 0x153 }),
        (161, 28, new ushort[] { 0x153, 0x257 }),
        (156, 29, new ushort[] { 0xca }),
        (159, 29, new ushort[] { 0x178, 0x153, 0x257 }),
        (156, 30, new ushort[] { 0xc8 }),
        (159, 30, new ushort[] { 0x153, 0x257 }),
        (157, 31, new ushort[] { 0xcc, 0xcc, 0x257 }),
        (157, 32, new ushort[] { 0xd2 }),
        (159, 32, new ushort[] { 0xc6, 0x21c, 0x220 }),
        (159, 33, new ushort[] { 0xd1, 0x183, 0x17f }),
        (160, 34, new ushort[] { 0x153, 0x257 }),
        (159, 35, new ushort[] { 0xcc, 0x257 }),
        (158, 36, new ushort[] { 0x1ec, 0xd2 }),
    };

    // The Dark World's own.
    private static readonly (int X, int Y, ushort[] Tiles)[] s_dark =
    {
        // the palaces' west, further south, and the plateau below
        (191, 151, new ushort[] { 0x34 }),
        (197, 151, new ushort[] { 0xaa3 }),
        (191, 152, new ushort[] { 0x71 }),
        (191, 153, new ushort[] { 0x35 }),
        (191, 154, new ushort[] { 0x35 }),
        (191, 155, new ushort[] { 0x71 }),
        (191, 156, new ushort[] { 0x71 }),
        (191, 157, new ushort[] { 0x71, 0x71 }),
        (191, 158, new ushort[] { 0x71, 0x71, 0x71 }),
        (191, 159, new ushort[] { 0x71, 0x71, 0x71 }),
        (191, 160, new ushort[] { 0x334, 0x34, 0x71 }),
        (191, 161, new ushort[] { 0x35, 0x71 }),
        // south of the palaces: the plateau's two slopes meet above the ravine
        (212, 160, new ushort[] { 0xab, 0xab, 0xab }),
        (224, 160, new ushort[] { 0x385 }),
        (226, 160, new ushort[] { 0x640, 0x17e, 0x17e }),
        (213, 166, new ushort[] { 0x34 }),
        // the ice lake's and the lake's west: the cliff tops and the ring between
        (161, 220, new ushort[] { 0x220, 0x220 }),
        (167, 223, new ushort[] { 0x34 }),
        // the lake's east: the plateau's end
        (222, 214, new ushort[] { 0xc4, 0x106 }),
        (222, 215, new ushort[] { 0x106, 0xc6 }),
        (223, 216, new ushort[] { 0xc6 }),
        (223, 218, new ushort[] { 0xc6 }),
        (223, 219, new ushort[] { 0xc6, 0x385 }),
        // the mountain: the tower's cliff and its terrace
        (162, 22, new ushort[] { 0x171, 0x166, 0x158, 0x158, 0x128, 0x86b }),
        (162, 23, new ushort[] { 0xc6, 0x21c }),
        (165, 23, new ushort[] { 0x15b, 0x131, 0x871 }),
        (162, 24, new ushort[] { 0xc6, 0x171, 0x166, 0x158, 0x158, 0x128, 0x86b }),
        (162, 25, new ushort[] { 0xc6, 0xc6, 0x171, 0x166, 0x158, 0x158, 0x128, 0x86b }),
        (162, 26, new ushort[] { 0xc6, 0xc6, 0xc6, 0x171, 0x166, 0x15b, 0x131, 0x871 }),
        (156, 27, new ushort[] { 0x106, 0xc6, 0x17e }),
        (160, 27, new ushort[] { 0x183, 0x17f }),
        (166, 27, new ushort[] { 0x171, 0x166, 0x15b }),
        (155, 28, new ushort[] { 0x106, 0x107, 0xc6, 0x183 }),
        (161, 28, new ushort[] { 0x257, 0xd1, 0xd1, 0xd1, 0xd1, 0xd1, 0x183, 0x17f }),
        (155, 29, new ushort[] { 0xd0, 0xd1, 0x183, 0x153, 0xcc, 0x257, 0x183, 0xc9, 0xc9, 0xc9, 0xc9, 0xc9, 0x153, 0x257 }),
        (156, 30, new ushort[] { 0xc9, 0x153, 0x257, 0xd1, 0x183, 0x153, 0xcc, 0xcc, 0xcc, 0xcc, 0xcc, 0x257 }),
        (157, 31, new ushort[] { 0x257, 0x1a5, 0x21c, 0x1ee, 0x257 }),
        (157, 32, new ushort[] { 0xc6 }),
        (159, 32, new ushort[] { 0x21c, 0x220 }),
        (163, 32, new ushort[] { 0x15b, 0x15b, 0x15b, 0x15b, 0x15b }),
        (159, 33, new ushort[] { 0x183, 0x17f }),
        (159, 34, new ushort[] { 0x153, 0x257 }),
        (158, 35, new ushort[] { 0xcc, 0x257 }),
        (158, 36, new ushort[] { 0xd0, 0xc6 }),
        // south of the bridge: a cut arch taken away
        (79, 219, new ushort[] { 0xc6, 0xc6, 0xc6, 0xc6, 0xc6 }),
        (78, 220, new ushort[] { 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6 }),
        (78, 221, new ushort[] { 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6, 0xc6 }),
        (78, 222, new ushort[] { 0xc6, 0xc6, 0xc6 }),
        (82, 222, new ushort[] { 0xc6, 0xc6, 0xc6, 0xc6 }),
        (78, 223, new ushort[] { 0xc6, 0xc6 }),
        (83, 223, new ushort[] { 0xc6, 0xc6, 0xc6 }),
    };

    // The game's own tiles under an area's mended ones, as Check adds them up.
    private static readonly Dictionary<int, uint> s_game = new()
    {
        [0x03] = 0x40361fb8, [0x05] = 0xf8e9e02a, [0x15] = 0x944ec476, [0x16] = 0xfbcf938f, [0x1d] = 0xe6e13e0c,
        [0x1e] = 0xa0f6c2d6, [0x25] = 0x3e0111f4, [0x2e] = 0xc8ced651, [0x2f] = 0x182e8931, [0x30] = 0xf3f9c64b,
        [0x32] = 0x92bdf3f2, [0x34] = 0x91387382, [0x35] = 0xbeb5e9f8, [0x37] = 0xb4db4f3a, [0x3c] = 0x000a54fa,
        [0x3f] = 0x014c9111, [0x43] = 0x95305572, [0x45] = 0x17123782, [0x55] = 0x944ec476, [0x56] = 0xfbcf938f,
        [0x5d] = 0xe6e13e0c, [0x5e] = 0x5642a907, [0x65] = 0xfa82c219, [0x6d] = 0x00005a58, [0x6e] = 0x7a4f6e74,
        [0x6f] = 0x182e8931, [0x72] = 0x2573a82a, [0x74] = 0x91387382, [0x75] = 0x1e49f50c, [0x77] = 0xb4db4f3a,
        [0x7c] = 0x000a54fa, [0x7f] = 0x014c9111,
    };

    private static readonly Dictionary<int, List<(int X, int Y, ushort Tile)>> s_cells = ByArea();

    private static Dictionary<int, List<(int, int, ushort)>> ByArea()
    {
        var cells = new Dictionary<int, List<(int, int, ushort)>>();
        Add(0x00, s_both);
        Add(0x00, s_light);
        Add(0x40, s_both);
        Add(0x40, s_dark);
        return cells;

        void Add(int world, (int X, int Y, ushort[] Tiles)[] lines)
        {
            foreach (var (x, y, tiles) in lines)
                for (int i = 0; i < tiles.Length; i++)
                {
                    int head = Overworld.GameAreaHeadOfC((y >> 5) * 8 + (x + i >> 5));
                    if (!cells.TryGetValue(head | world, out var list))
                        cells[head | world] = list = new();
                    list.Add((x + i - (head & 7) * 32, y - (head >> 3) * 32, tiles[i]));
                }
        }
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
