using System;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: the overworld's layout read from the game data. The C keeps it twice: in the data (kOverworldMapIsSmall, 0
/// for each of a large area's four cells) and in its code's tables made for it (kOverworldAreaHeads, the cells'
/// areas; kOverworld_OffsetBaseX / Y, their places; the scroll targets; kSwitchAreaTab1, where the map loading starts
/// after a transition). A game data whose layout is the game's (every version's) uses the C's tables as they are;
/// one whose areas were made larger or smaller (the map editor) has those tables made from its own layout, the way
/// the C's are made from the game's: a cell's area is the large area covering it (its top left cell, the first such
/// one from the top left of the world), or itself. The Light and the Dark World share the layout (the C reads it by
/// cell, area &amp; 0x3F).
/// </summary>
public static class OwLayout
{
    private static byte[] s_heads;     // null: the game's own layout
    private static readonly byte[] s_from = new byte[64];   // the data it was made from (its 64 cells)
    private static bool s_made;

    /// <summary>The game data's layout is not the game's: the C's layout tables are made from it.</summary>
    public static bool Custom => Heads() != null;

    private static byte[] Heads()
    {
        var ptr = Assets.GetAssetPtr(Assets.kOverworldMapIsSmall_idx);
        int off = Assets.GetAssetOffset(Assets.kOverworldMapIsSmall_idx);
        if (s_made && ptr.AsSpan(off, 64).SequenceEqual(s_from)) return s_heads;
        ptr.AsSpan(off, 64).CopyTo(s_from);
        s_made = true;
        var heads = Make(c => Assets.GetAssetU8(Assets.kOverworldMapIsSmall_idx, c));
        bool same = true;
        for (int c = 0; c < 64 && same; c++) same = heads[c] == Overworld.GameAreaHeadOfC(c);
        s_heads = same ? null : heads;
        return s_heads;
    }

    /// <summary>The cells' areas of a layout (isSmall per cell: 0 for a large area's cells).</summary>
    public static byte[] Make(System.Func<int, byte> isSmall)
    {
        var heads = new byte[64];
        var covered = new bool[64];
        for (int c = 0; c < 64; c++)
        {
            if (covered[c]) continue;
            covered[c] = true;
            heads[c] = (byte)c;
            if (isSmall(c) == 0 && (c & 7) < 7 && c < 56)
                foreach (int d in new[] { 1, 8, 9 })
                {
                    heads[c + d] = (byte)c;
                    covered[c + d] = true;
                }
        }
        return heads;
    }

    /// <summary>The area a cell belongs to (its top left cell), the data's layout.</summary>
    public static int Head(int cell) => Heads()[cell & 0x3f];

    /// <summary>kOverworld_OffsetBaseX / Y made from the layout (the area's top left, world pixels; 0 past the worlds, as the C's padding).</summary>
    public static ushort OffsetBaseX(int i) => i >= 0x40 ? (ushort)0 : (ushort)((Head(i) & 7) * 0x200);
    public static ushort OffsetBaseY(int i) => i >= 0x40 ? (ushort)0 : (ushort)((Head(i) >> 3) * 0x200);

    /// <summary>kSwitchAreaTab1 made from the layout: where the map loading starts in the cell entered (0 right, 1 left, 2 down, 3 up).</summary>
    public static int SwitchAreaOffset(int dir, int cell)
    {
        int c = cell & 0x3f, h = Head(c);
        bool large = h != c || Assets.GetAssetU8(Assets.kOverworldMapIsSmall_idx, h) == 0;
        bool lower = large && (c >> 3) != (h >> 3), right = large && (c & 7) != (h & 7);
        return dir switch
        {
            0 => 0x60 + (lower ? 0x1000 : 0),
            1 => (large ? 0x80 : 0x40) + (lower ? 0x1000 : 0),
            2 => 0x1800 + (right ? 0x40 : 0),
            _ => (large ? 0x2000 : 0x1000) + (right ? 0x40 : 0),
        };
    }
}
