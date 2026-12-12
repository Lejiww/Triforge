using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>dungeon.c as other versions of the code have it (<see cref="CodeDifference"/>).</summary>
public static partial class Dungeon
{
    /// <summary>
    /// CodeDifference.SlashAnyDoor: the sword on a door that cannot be cut goes on as for one that can, the tilemap's
    /// update at whatever $08 holds and the grass's sound (Japan 1.0: 01:D19F to 01:D1EF).
    /// </summary>
    private static void SlashUncuttableDoor()
    {
        int addr = g_ram[0x08] | g_ram[0x09] << 8;
        Misc.Dungeon_PrepOverlayDma_nextPrep(0, (ushort)addr);
        sound_effect_1 = (byte)(30 | Misc.CalculateSfxPan_Arbitrary((byte)((addr & 0x7f) * 2)));
        nmi_copy_packets_flag = 1;
    }
}
