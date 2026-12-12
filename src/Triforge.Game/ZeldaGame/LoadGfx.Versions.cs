using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>load_gfx.c as other versions of the code have it (<see cref="CodeDifference"/>).</summary>
public static partial class LoadGfx
{
    /// <summary>The backgrounds' sheets before the sprites' in VersionTables kGfxSheetEnds.</summary>
    private const int kGfxSheetCountBg = 115;

    /// <summary>
    /// CodeDifference.DecompressorPointerKept: $C8-$CA as the ROM's decompressor leaves them after that sheet (the
    /// byte after its end, in that version's ROM: VersionTables kGfxSheetEnds; the backgrounds' then the sprites').
    /// </summary>
    private static void KeepDecompressorPointer(int sheet)
    {
        byte[] ends = VersionTables.Bytes("kGfxSheetEnds", System.Array.Empty<byte>());
        if (sheet * 3 + 3 > ends.Length)
            return;
        g_ram[0xC8] = ends[sheet * 3];
        g_ram[0xC9] = ends[sheet * 3 + 1];
        g_ram[0xCA] = ends[sheet * 3 + 2];
    }
}
