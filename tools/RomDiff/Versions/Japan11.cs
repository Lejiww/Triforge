using System.Collections.Generic;
using RomDiff.Emulation;
using Triforge.RomData;

namespace RomDiff.Versions;

/// <summary>
/// Japan 1.1 (Zelda no Densetsu - Kamigami no Triforce, Rev 1). Its places: Japan 1.0's moved where Japan 1.0's bytes
/// are in it, checked with tools/RomDiff/find_version_places.py. Its bank 02's end is Japan 1.0's (free from 02:FFC7);
/// most of its hooks are where the USA's are (the code Japan 1.0 lacked, fixed in it as in the USA).
/// </summary>
public sealed class Japan11 : JapaneseVersion
{
    public override string Sha1 => "52F470C80157F6843839C39E3BF52AFBB42FB957";
    public override string Name => "Japan 1.1";
    protected override RomLayout Layout => RomLayout.Jp11;

    public override void Patch(RomImage rom) => Zelda3Patches.Apply(rom, Places, HookSites);

    // ------------------------------------------------------------------------------------------------ the patches

    private static readonly Zelda3PatchPlaces Places = new()
    {
        UninitializedRead = 0x06E434,
        Map16StripeStores = [0x02F20B, 0x02F219, 0x02F141, 0x02F153],
        Map16StripeGuard = 0x02FFC7,
        RandomNumbers = 0x0DBA71,
        RandomGenerator = 0x0DFFE1,
        MapUpdateCall = 0x1BC0F1,
        MapUpdateRoutine = 0x02AC63,
        ScratchKeeper = 0x02FFD3,
        TalkingTreeRead = 0x1DF9B9,
        AgahnimCloneReturn = 0x1BF107,
        SmithyCall = 0x06B2B7,
        AncillaScratch = 0x099CF8,
        SoundChipReads = [0x08C422, 0x08C62B],
        SongBankUpload = 0x008888,
        DesertPrayerClear = 0x02C54A,
        HudCall = 0x0DDFAD,
        HudUpdateOnly = 0x0DFAA5,
        HudRebuild = 0x0DFA90,
        DecompressCall = 0x00E5C9,
        DecompressRoutine = 0x00E7B2,
        DecompressCheck = 0x00E892,
        DoorDebrisX = [0x01CFC7, 0x01D29C, 0x08978E, 0x08979D, 0x08A0C6, 0x08EDEF, 0x099A93],
        DoorDebrisXHigh = [0x089791, 0x0897A0],
        DoorDebrisY = [0x01CFD8, 0x01D2AD, 0x08A0BE, 0x08EDEA, 0x099A8E],
        DoorDebrisDirection = [0x01CFB3, 0x01D2B9, 0x08A0DC],
        AncillaArr26 = [0x089FDE, 0x089FE5, 0x098158, 0x099C36],
        AncillaArr25 = [0x089FE8, 0x089FEB, 0x08A0D3, 0x08ABA1, 0x08ABCC, 0x08ABDB, 0x08AEB7, 0x08BB07, 0x08BB24, 0x08F44E,
                        0x098149, 0x098DF7, 0x098EA9, 0x0991F7, 0x09930B, 0x09986C, 0x099C31],
        // ancilla_arr22/23: only the USA's code uses them (as in Japan 1.0)
    };

    // ------------------------------------------------------------------------------------------------ the hooks

    public override IReadOnlyList<AddressMove> HookSites =>
    [
        new(0x09A966, 0x09A952, "Follower_AnimateMovement"),
        new(0x08F708, 0x08F72C, "scratch_c"),
    ];
}
