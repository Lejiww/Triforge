using System.Collections.Generic;
using RomDiff.Comparison;
using RomDiff.Emulation;
using Triforge.RomData;

namespace RomDiff.Versions;

/// <summary>
/// France (Legend of Zelda, The - A Link to the Past (France)). Its places found by tools/RomDiff/find_version_places.py
/// (no disassembly of it: the four it could not place found by their surrounding code, the free space at the ends of
/// banks and where the USA's own is, shifted).
/// </summary>
public sealed class France : ReferenceVersion
{
    public override string Sha1 => "229364A1B92A05167CD38609B1AA98F7041987CC";
    public override string Name => "France";

    public override FramePlaces Frame => FramePlaces.Usa with { NmiReturn = 0x00822A, IrqThreadReturn = 0x0082D7 };

    public override void Patch(RomImage rom) => Zelda3Patches.Apply(rom, Places, HookSites);

    // ------------------------------------------------------------------------------------------------ the patches

    private static readonly Zelda3PatchPlaces Places = new()
    {
        UninitializedRead = 0x06E42F,
        Map16StripeStores = [0x02F529, 0x02F537, 0x02F45F, 0x02F471],
        Map16StripeGuard = 0x02FFF2,
        RandomNumbers = 0x0DB9D1,
        RandomGenerator = 0x0DFFC1,
        MapUpdateCall = 0x1BC0F1,
        MapUpdateRoutine = 0x02AD81,
        ScratchKeeper = 0x0DFFD8,
        TalkingTreeRead = 0x1DF9B5,
        AgahnimCloneReturn = 0x1BF107,
        SmithyCall = 0x06B2B7,
        AncillaScratch = 0x099D0F,
        SoundChipReads = [0x08C3FE, 0x08C607],
        SongBankUpload = 0x008864,
        DesertPrayerClear = 0x02C868,
        HudCall = 0x0DDEED,
        HudUpdateOnly = 0x0DF9AD,
        HudRebuild = 0x0DF998,
        DecompressCall = 0x00E509,
        DecompressRoutine = 0x00E6F2,
        DecompressCheck = 0x00E7D4,
        DoorDebrisX = [0x01CFA1, 0x01D278, 0x089795, 0x0897A4, 0x08A0A2, 0x08EDCB, 0x099AA7],
        DoorDebrisXHigh = [0x089798, 0x0897A7],
        DoorDebrisY = [0x01CFB2, 0x01D289, 0x08A09A, 0x08EDC6, 0x099AA2],
        DoorDebrisDirection = [0x01CF8D, 0x01D295, 0x08A0B8],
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
        new(0x09BE5E, 0x09BE83, "Overlord05_FallingStalfos"),
        new(0x09A966, 0x09A96F, "Follower_AnimateMovement"),
        new(0x1DE0E5, 0x1DE0E1, "GreatCatfish"),
        new(0x06D0B6, 0x06D0B1, "Sprite_CommonItemPickup"),
        new(0x06D0C6, 0x06D0C1, "Sprite_CommonItemPickup"),
        new(0x1DF856, 0x1DF852, "ADC instead of ADD"),
        new(0x06ED0B, 0x06ED06, "ADC instead of ADD"),
        new(0x09B46C, 0x09B491, "ADC instead of ADD"),
        new(0x09B478, 0x09B49D, "ADC instead of ADD"),
        new(0x09B468, 0x09B48D, "SBC instead of SUB"),
        new(0x09B46A, 0x09B48F, "SBC instead of SUB"),
        new(0x09B474, 0x09B499, "SBC instead of SUB"),
        new(0x09B476, 0x09B49B, "SBC instead of SUB"),
        new(0x09B60C, 0x09B631, "SBC instead of SUB"),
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
        new IgnoredBytes(0x009F, 1, "BG3's screen address the France one's NMI writes from RAM (its text layer at $7800; " +
                                    "the port keeps the USA's at $6000: RomLayout.TextLayerMove)"),
        new IgnoredBytes(0x171C0, 398 * 3, "the messages' pointers: the ROM's text engine reads them, the C keeps them " +
                                           "for its RAM only, from its own encoding of the text (zelda3's)"),
        new IgnoredBytes(0x1cdd, 3, "the message's place in the text: the C reads its messages from its own data"),
        .. VersionNumbering.MessageNumber(RomLayout.Fr),
        .. VersionNumbering.OverworldTiles(RomLayout.Fr),
        .. VersionNumbering.TextLayer(RomLayout.Fr),
    ];
}
