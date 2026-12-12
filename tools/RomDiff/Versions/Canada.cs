using System.Collections.Generic;
using RomDiff.Comparison;
using RomDiff.Emulation;
using Triforge.RomData;

namespace RomDiff.Versions;

/// <summary>
/// Canada (NTSC, French). Its places found by tools/RomDiff/find_version_places.py (most of them the USA's: its sprite
/// and ancilla banks are), the four it could not place by the USA's and the France one's code around them; bank 02's
/// end holds code here: the stripes' guard goes in the free space at 02:FFF2.
/// </summary>
public sealed class Canada : ReferenceVersion
{
    public override string Sha1 => "C1C6C7F76FFF936C534FF11F87A54162FC0AA100";
    public override string Name => "Canada";

    public override FramePlaces Frame => FramePlaces.Usa with { NmiReturn = 0x00822A, IrqThreadReturn = 0x0082D7 };

    public override void Patch(RomImage rom) => Zelda3Patches.Apply(rom, Places, HookSites);

    // ------------------------------------------------------------------------------------------------ the patches

    private static readonly Zelda3PatchPlaces Places = new()
    {
        UninitializedRead = 0x06E434,
        Map16StripeStores = [0x02F529, 0x02F537, 0x02F45F, 0x02F471],
        Map16StripeGuard = 0x02FFF2,
        RandomNumbers = 0x0DBA71,
        RandomGenerator = 0x0DFFC1,
        MapUpdateCall = 0x1BC0F1,
        MapUpdateRoutine = 0x02AE18,
        ScratchKeeper = 0x0DFFD8,
        TalkingTreeRead = 0x1DF9B9,
        AgahnimCloneReturn = 0x1BF107,
        SmithyCall = 0x06B2B7,
        AncillaScratch = 0x099D0F,
        SoundChipReads = [0x08C3FE, 0x08C607],
        SongBankUpload = 0x008864,
        DesertPrayerClear = 0x02C868,
        HudCall = 0x0DDFAD,
        HudUpdateOnly = 0x0DFA6D,
        HudRebuild = 0x0DFA58,
        DecompressCall = 0x00E52F,
        DecompressRoutine = 0x00E718,
        DecompressCheck = 0x00FF86,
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

    // ------------------------------------------------------------------------------------------------ the hooks

    public override IReadOnlyList<AddressMove> HookSites =>
    [
        new(0x09BE5E, 0x09BE62, "Overlord05_FallingStalfos"),
        new(0x09A966, 0x09A969, "Follower_AnimateMovement"),
        new(0x09B46C, 0x09B470, "ADC instead of ADD"),
        new(0x09B478, 0x09B47C, "ADC instead of ADD"),
        new(0x09B468, 0x09B46C, "SBC instead of SUB"),
        new(0x09B46A, 0x09B46E, "SBC instead of SUB"),
        new(0x09B474, 0x09B478, "SBC instead of SUB"),
        new(0x09B476, 0x09B47A, "SBC instead of SUB"),
        new(0x09B60C, 0x09B610, "SBC instead of SUB"),
    ];

    // ------------------------------------------------------------------------------------------------ the memory

    public override IReadOnlyList<MemoryRule> RamRules =>
    [
        new IgnoredBytes(0x009F, 1, "BG3's screen address its NMI writes from RAM (its text layer at $7800; the port keeps " +
                                    "the USA's at $6000: RomLayout.TextLayerMove)"),
        new IgnoredBytes(0x1cdd, 3, "the message's place in the text: the C reads its messages from its own data"),
        .. VersionNumbering.MessageNumber(RomLayout.Fc),
        .. VersionNumbering.OverworldTiles(RomLayout.Fc),
        .. VersionNumbering.TextLayer(RomLayout.Fc),
    ];
}
