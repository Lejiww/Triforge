using System;

namespace RomDiff.Versions;

/// <summary>
/// Where zelda3's PatchRom patches are in one version's ROM (SNES addresses; the USA's in the comments, as
/// tools/RomDiff/find_version_places.py lists them). <see cref="Zelda3Patches"/> applies them; the free places are
/// unused space (FF) in the bank the routine must be in, checked as such when written.
/// </summary>
public sealed record Zelda3PatchPlaces
{
    /// <summary>The branch after an uninitialized load (USA 06:E434).</summary>
    public int UninitializedRead { get; init; }

    /// <summary>BufferAndBuildMap16Stripes_Y's four STA $0500,X (USA 02:F4A7, F4B5, F3DD, F3EF).</summary>
    public int[] Map16StripeStores { get; init; } = [];
    /// <summary>Free space in bank 02 for their guard, 12 bytes (USA 02:FF6E).</summary>
    public int Map16StripeGuard { get; init; }

    /// <summary>The random number routine's start, jumped from (USA 0D:BA71).</summary>
    public int RandomNumbers { get; init; }
    /// <summary>Free space in that bank for zelda3's generator, 16 bytes (USA 0D:FFC1).</summary>
    public int RandomGenerator { get; init; }

    /// <summary>SmashRockPile_fromLift's JSL Overworld_DoMapUpdate32x32_B (USA 1B:C0F1), and that routine.</summary>
    public int MapUpdateCall { get; init; }
    public int MapUpdateRoutine { get; init; }
    /// <summary>Free space anywhere for the routine keeping R0/R2 around it, 19 bytes (USA 0D:FFD8).</summary>
    public int ScratchKeeper { get; init; }

    /// <summary>TalkingTree_SpitBomb's LDA abs,X (USA 1D:F9B9); Palette_AgahnimClone's RTL (USA 1B:F107).</summary>
    public int TalkingTreeRead { get; init; }
    public int AgahnimCloneReturn { get; init; }

    /// <summary>Smithy_Frog's JSL followed by its PLX (USA 06:B2B7).</summary>
    public int SmithyCall { get; init; }
    /// <summary>AncillaAdd_AddAncilla_Bank09's STA $0E : PLX : LDA $0E (USA 09:9D0C).</summary>
    public int AncillaScratch { get; init; }
    /// <summary>The ancilla code's two reads of the sound chip's port 0, $2140 (USA 08:C3FE, 08:C607).</summary>
    public int[] SoundChipReads { get; init; } = [];
    /// <summary>LoadSongBank's first byte (USA 00:8888).</summary>
    public int SongBankUpload { get; init; }
    /// <summary>CleanUpAndPrepDesertPrayerHDMA's count 0x1DF (USA 02:C7E6).</summary>
    public int DesertPrayerClear { get; init; }

    /// <summary>The call of Hud_UpdateOnly's operand (USA 0D:DFAD), Hud_UpdateOnly and Hud_Rebuild.</summary>
    public int HudCall { get; init; }
    public int HudUpdateOnly { get; init; }
    public int HudRebuild { get; init; }

    /// <summary>The call of Decomp_spr_low's operand (USA 00:E589), Decomp_spr_low, and free space in bank 00 for
    /// the check before it, 9 bytes (USA 00:E852).</summary>
    public int DecompressCall { get; init; }
    public int DecompressRoutine { get; init; }
    public int DecompressCheck { get; init; }

    /// <summary>The operands of the variables zelda3 moved: the door debris (5 entries each instead of 2),
    /// ancilla_arr25/26, ancilla_arr22 (words) and ancilla_arr23 (its low bytes). A version without the code that
    /// uses some of them leaves those lists empty.</summary>
    public int[] DoorDebrisX { get; init; } = [];
    public int[] DoorDebrisXHigh { get; init; } = [];
    public int[] DoorDebrisY { get; init; } = [];
    public int[] DoorDebrisDirection { get; init; } = [];
    public int[] AncillaArr26 { get; init; } = [];
    public int[] AncillaArr25 { get; init; } = [];
    public int[] AncillaArr22 { get; init; } = [];
    public int[] AncillaArr23 { get; init; } = [];

    /// <summary>A 16-bit operand: an address inside its bank (JSR, JMP, the low word of a JSL).</summary>
    public static ushort Operand16(int address) => (ushort)(address & 0xffff);

    public static byte Bank(int address) => (byte)(address >> 16);

    internal static void Require(bool ok, string what)
    {
        if (!ok)
            throw new InvalidOperationException($"Zelda3PatchPlaces: {what} is not given.");
    }
}
