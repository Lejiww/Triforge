using System.Collections.Generic;
using RomDiff.Comparison;
using RomDiff.Emulation;
using Triforge.RomData;

namespace RomDiff.Versions;

/// <summary>
/// Europe (PAL, English). Its places found by tools/RomDiff/find_version_places.py: most of them the USA's, its
/// frame's parts too (unlike the France one); its bank 02's end the USA's free space.
/// </summary>
public sealed class Europe : ReferenceVersion
{
    public override string Sha1 => "7C073A222569B9B8E8CA5FCB5DFEC3B5E31DA895";
    public override string Name => "Europe";

    public override void Patch(RomImage rom) => Zelda3Patches.Apply(rom, Places, HookSites);

    // ------------------------------------------------------------------------------------------------ the patches

    private static readonly Zelda3PatchPlaces Places = new()
    {
        UninitializedRead = 0x06E42F,
        Map16StripeStores = [0x02F4A7, 0x02F4B5, 0x02F3DD, 0x02F3EF],
        Map16StripeGuard = 0x02FF6E,
        RandomNumbers = 0x0DBA71,
        RandomGenerator = 0x0DFFC1,
        MapUpdateCall = 0x1BC0F1,
        MapUpdateRoutine = 0x02AD69,
        ScratchKeeper = 0x0DFFD8,
        TalkingTreeRead = 0x1DF9B5,
        AgahnimCloneReturn = 0x1BF107,
        SmithyCall = 0x06B2B7,
        AncillaScratch = 0x099D0C,
        SoundChipReads = [0x08C3FE, 0x08C607],
        SongBankUpload = 0x00885F,
        DesertPrayerClear = 0x02C7E6,
        HudCall = 0x0DDFAD,
        HudUpdateOnly = 0x0DFA85,
        HudRebuild = 0x0DFA70,
        DecompressCall = 0x00E589,
        DecompressRoutine = 0x00E772,
        DecompressCheck = 0x00E852,
        DoorDebrisX = [0x01CFC1, 0x01D298, 0x089795, 0x0897A4, 0x08A0A2, 0x08EDCB, 0x099AA7],
        DoorDebrisXHigh = [0x089798, 0x0897A7],
        DoorDebrisY = [0x01CFD2, 0x01D2A9, 0x08A09A, 0x08EDC6, 0x099AA2],
        DoorDebrisDirection = [0x01CFAD, 0x01D2B5, 0x08A0B8],
        AncillaArr26 = [0x089FBA, 0x089FC1, 0x098158, 0x099C4A],
        AncillaArr25 = [0x089FC4, 0x089FC7, 0x08A0AF, 0x08AB7D, 0x08ABA8, 0x08ABB7, 0x08AE93, 0x08BAE3, 0x08BB00, 0x08F42A,
                        0x098149, 0x098E0B, 0x098EBD, 0x09920B, 0x09931F, 0x099880, 0x099C45],
        AncillaArr22 = [0x09816F, 0x0FFDE1, 0x0FFDE8],
        AncillaArr23 = [0x09816C, 0x0FFDEB, 0x0FFDEE, 0x0FFDF7, 0x0FFDFA],
    };

    // ------------------------------------------------------------------------------------------------ the hooks

    public override IReadOnlyList<AddressMove> HookSites =>
    [
        new(0x05DEC7, 0x05DEC1, "Uncle_AtHome"),
        new(0x09BE5E, 0x09BE82, "Overlord05_FallingStalfos"),
        new(0x09A966, 0x09A96C, "Follower_AnimateMovement"),
        new(0x1DE0E5, 0x1DE0E1, "GreatCatfish"),
        new(0x06D0B6, 0x06D0B1, "Sprite_CommonItemPickup"),
        new(0x06D0C6, 0x06D0C1, "Sprite_CommonItemPickup"),
        new(0x1DF856, 0x1DF852, "ADC instead of ADD"),
        new(0x06ED0B, 0x06ED06, "ADC instead of ADD"),
        new(0x09B46C, 0x09B490, "ADC instead of ADD"),
        new(0x09B478, 0x09B49C, "ADC instead of ADD"),
        new(0x09B468, 0x09B48C, "SBC instead of SUB"),
        new(0x09B46A, 0x09B48E, "SBC instead of SUB"),
        new(0x09B474, 0x09B498, "SBC instead of SUB"),
        new(0x09B476, 0x09B49A, "SBC instead of SUB"),
        new(0x09B60C, 0x09B630, "SBC instead of SUB"),
    ];

    public override IReadOnlyList<AddressMove> HookTargets =>
    [
        new(0x05DEB0, 0x05DEAA, "Uncle_AtHome reads its table"),
        new(0x05DEEA, 0x05DEE4, "Uncle_AtHome jumps"),
        new(0x1DE164, 0x1DE160, "GreatCatfish jumps"),
    ];

    // ------------------------------------------------------------------------------------------------ the memory

    public override IReadOnlyList<MemoryRule> RamRules =>
    [
        new IgnoredBytes(0x1cdd, 3, "the message's place in the text: the C reads its messages from its own data"),
        .. VersionNumbering.MessageNumber(RomLayout.Eu),
        .. VersionNumbering.OverworldTiles(RomLayout.Eu),
        .. VersionNumbering.TextLayer(RomLayout.Eu),
    ];
}
