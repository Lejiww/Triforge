using System;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Presentation.Hd;

/// <summary>
/// What a room's tiles are (water, a chest...) at a place of the picture, also while it slides to the next room (C:
/// Module07_02). The game's table holds one room: from the slide's first steps it is filled with the next one's, a few
/// rows a frame, with the room left still in sight. That one is read from a copy, the next one from its tiles.
/// </summary>
internal static class RoomTiles
{
    private const int kTable = 0x12000, kTableSize = 0x2000, kLoaded = 5;   // (overworld_map_state once the table is filled)

    private static readonly byte[] s_kept = new byte[kTableSize];
    private static int s_keptX, s_keptY, s_lastH, s_lastV;
    private static bool s_have, s_slides;

    /// <summary>The picture slides from a room to the next one.</summary>
    public static bool Slides => main_module_index == 7 && submodule_index == 2;

    /// <summary>Before a room's picture is made (after <see cref="WaterLevel.Update"/>); true when it begins to slide.</summary>
    public static bool Update()
    {
        if (Slides)
        {
            if (s_slides || !s_have)
                return false;
            s_slides = true;
            // (a door to a room far away: the camera is put by it, the room left goes with it)
            int dx = (short)(BG2HOFS_copy2 - s_lastH), dy = (short)(BG2VOFS_copy2 - s_lastV);
            if (Math.Abs(dx) >= 0x100) s_keptX += (dx + 0x80) & ~0xff;
            if (Math.Abs(dy) >= 0x100) s_keptY += (dy + 0x80) & ~0xff;
            return true;
        }
        s_slides = false;
        s_have = main_module_index == 7;
        if (!s_have)
            return false;
        g_ram.AsSpan(kTable, kTableSize).CopyTo(s_kept);
        if (WaterLevel.DamOpened)
            for (int t = 0; t < 0x1000; t++)
                if (WaterLevel.DamTile(t))
                    s_kept[0x1000 + t] = 0x08;
        (s_lastH, s_lastV) = (BG2HOFS_copy2, BG2VOFS_copy2);
        (s_keptX, s_keptY) = (s_lastH + 128 & ~0x1ff, s_lastV + 112 & ~0x1ff);   // (the view's middle is always in the room)
        return false;
    }

    /// <summary>A place of the room being left, while the picture slides.</summary>
    public static bool InRoomLeft(int wx, int wy) => s_slides && (uint)(wx - s_keptX) < 0x200 && (uint)(wy - s_keptY) < 0x200;

    /// <summary>The tile's nature at a world place, on the lower background (<paramref name="table"/> 0) or the upper one (0x1000).</summary>
    public static int Attr(int wx, int wy, int table)
    {
        int t = (wy & 0x1f8) << 3 | (wx & 0x1f8) >> 3;
        if (InRoomLeft(wx, wy))
            return s_kept[table + t];
        if (s_slides && overworld_map_state < kLoaded)
            return Get_attributes_for_tile((table == 0 ? Get_dung_bg2(t) : Get_dung_bg1(t)) & 0x3ff);
        if (DungBigRoom.TryAttr(wx, wy, table, out byte big))
            return big;
        return table != 0 && WaterLevel.DamTile(t) ? 0x08 : g_ram[kTable + table + t];
    }
}
