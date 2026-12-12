using System.Collections.Generic;
using RomDiff.Comparison;
using RomDiff.Emulation;

namespace RomDiff.Versions;

/// <summary>
/// The USA ROM itself (the one zelda3's C is made from): zelda3's PatchRom at its own addresses, as
/// src/zelda_cpu_infra.c writes them. Run beside the port it tells a version's divergence from a port's: what diverges
/// here too is the port's (or the C's), not that version's.
/// </summary>
public sealed class Usa : ReferenceVersion
{
    public override string Sha1 => "6D4F10A8B10E10DBE624CB23CF03B88BB8252973";
    public override string Name => "USA";

    public override void Patch(RomImage rom) => Zelda3Patches.Apply(rom, Places, HookSites);

    private static readonly Zelda3PatchPlaces Places = new()
    {
        UninitializedRead = 0x06E434,
        Map16StripeStores = [0x02F4A7, 0x02F4B5, 0x02F3DD, 0x02F3EF],
        Map16StripeGuard = 0x02FF6E,
        RandomNumbers = 0x0DBA71,
        RandomGenerator = 0x0DFFC1,
        MapUpdateCall = 0x1BC0F1,
        MapUpdateRoutine = 0x02AD5C,
        ScratchKeeper = 0x0DFFD8,
        TalkingTreeRead = 0x1DF9B9,
        AgahnimCloneReturn = 0x1BF107,
        SmithyCall = 0x06B2B7,
        AncillaScratch = 0x099D0C,
        SoundChipReads = [0x08C3FE, 0x08C607],
        SongBankUpload = 0x008888,
        DesertPrayerClear = 0x02C7E6,
        HudCall = 0x0DDFAD,
        HudUpdateOnly = 0x0DFA85,
        HudRebuild = 0x0DFA70,
        DecompressCall = 0x00E589,
        DecompressRoutine = 0x00E772,
        DecompressCheck = 0x00E852,
        DoorDebrisX = [0x01CFC7, 0x01D29E, 0x089795, 0x0897A4, 0x08A0A2, 0x08EDCB, 0x099AA7],
        DoorDebrisXHigh = [0x089798, 0x0897A7],
        DoorDebrisY = [0x01CFD8, 0x01D2AF, 0x08A09A, 0x08EDC6, 0x099AA2],
        DoorDebrisDirection = [0x01CFB3, 0x01D2BB, 0x08A0B8],
        AncillaArr26 = [0x089FBA, 0x089FC1, 0x098158, 0x099C4A],
        AncillaArr25 = [0x089FC4, 0x089FC7, 0x08A0AF, 0x08AB7D, 0x08ABA8, 0x08ABB7, 0x08AE93, 0x08BAE3, 0x08BB00, 0x08F42A,
                        0x098149, 0x098E0B, 0x098EBD, 0x09920B, 0x09931F, 0x099880, 0x099C45],
        AncillaArr22 = [0x09816F, 0x0FFDE1, 0x0FFDE8],
        AncillaArr23 = [0x09816C, 0x0FFDEB, 0x0FFDEE, 0x0FFDF7, 0x0FFDFA],
    };

    // ------------------------------------------------------------------------------------------------ the memory

    public override IReadOnlyList<MemoryRule> RamRules =>
    [
        new IgnoredBytes(0x1cdd, 3, "the message's place in the text: the C reads its messages from its own data"),
    ];
}
