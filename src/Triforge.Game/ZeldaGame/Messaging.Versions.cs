using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.TypeHelpers;

namespace Triforge.ZeldaGame;

/// <summary>messaging.c as other versions of the code have it (<see cref="CodeDifference"/>).</summary>
public static partial class Messaging
{
    /// <summary>
    /// CodeDifference.GameOverFairyFurtherRight: the choice fairy beside that version's choices, at x 0x3c and two
    /// lines lower (Japan 1.0: 09:F67C, its heights 0x81, 0x91, 0xa1).
    /// </summary>
    private static void GameOver_DrawChoiceFairyFurtherRight()
    {
        Oam.SetOamPlain(Oam.oam_buf + 0x14 * 4, 0x3c, (byte)(kDeath_SprY0[subsubmodule_index] + 2),
            kDeath_SprChar0[frame_counter >> 3 & 1], 0x78, 2);
    }

    // ---- CodeDifference.PalFloorNames / PalLevelLabel: the PAL versions' dungeon map ----

    /// <summary>The version's floor names on the map (VersionTables): the boxes' "-", "E", "R", "C" tiles, then the
    /// list's "-", "R", "C", "E" words.</summary>
    private static ushort[] kDungMapFloorsPal => VersionTables.Words("kDungMapFloorsPal", new ushort[8]);

    /// <summary>The floor list's name (the France one's 8AE4F9): "-" before a basement's number, the ground floor
    /// whole ("RC"), an upper floor's number from 1 then its letter ("1E").</summary>
    private static (ushort, ushort) DungeonMap_FloorNamePal(ushort q1, ushort q2)
    {
        ushort[] pal = kDungMapFloorsPal;
        int fl = dungmap_cur_floor & 0xf;
        if ((dungmap_cur_floor & 0x80) != 0)
            return (pal[4], q2);
        if (fl == 0)
            return (pal[5], pal[6]);
        return (kDungMap_Tab16[fl - 1], pal[7]);
    }

    /// <summary>A floor's box beside the map (the France one's 8AEC1A): "-1", "RC", "1E".</summary>
    private static (byte, byte) DungeonMap_FloorBoxPal(byte r2)
    {
        ushort[] pal = kDungMapFloorsPal;
        if (sign8(r2))
            return ((byte)pal[0], kDungMap_Tab34[r2 ^ 0xff]);
        return r2 == 0 ? ((byte)pal[2], (byte)pal[3]) : (kDungMap_Tab34[r2 - 1], (byte)pal[1]);
    }

    /// <summary>The LEVEL label (the France one's 8AE1C4): its stripes (VersionTables kDungMap_Tab3 / Tab4) one word
    /// longer, a blank after the number.</summary>
    private static void DungeonMap_DrawLevelLabelPal(int dstBase, int idx)
    {
        byte[] tab3 = kDungMap_Tab3, tab4 = kDungMap_Tab4;
        int second = tab3.Length + 4;
        g_ram[dstBase + second + tab4.Length + 4] = 0xff;
        Array.Copy(tab3, 0, g_ram, dstBase, tab3.Length);
        BitConverter.GetBytes(kDungMap_Tab1[idx]).CopyTo(g_ram, dstBase + tab3.Length);
        BitConverter.GetBytes((ushort)0x207f).CopyTo(g_ram, dstBase + tab3.Length + 2);
        Array.Copy(tab4, 0, g_ram, dstBase + second, tab4.Length);
        BitConverter.GetBytes(kDungMap_Tab2[idx]).CopyTo(g_ram, dstBase + second + tab4.Length);
        BitConverter.GetBytes((ushort)0x207f).CopyTo(g_ram, dstBase + second + tab4.Length + 2);
        nmi_load_bg_from_vram = 1;
    }
}
