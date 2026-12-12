using System;
using System.Collections.Generic;
using RomDiff.Comparison;
using RomDiff.Emulation;
using Triforge.RomData;

namespace RomDiff.Versions;

/// <summary>
/// Japan 1.0 (Zelda no Densetsu - Kamigami no Triforce, Rev 0). Its places found by tools/RomDiff/find_version_places.py
/// and checked against jpdasm (external/jpdasm); the free space is jpdasm's FREE ROM (02:FFC6, an FF too, is the last
/// byte of a JMP's operand: the free space starts at 02:FFC7).
/// </summary>
public sealed class Japan10 : JapaneseVersion
{
    public override string Sha1 => "E7E852F0159CE612E3911164878A9B08B3CB9060";
    public override string Name => "Japan 1.0";
    protected override RomLayout Layout => RomLayout.Jp;

    public override void Patch(RomImage rom) => Zelda3Patches.Apply(rom, Places, HookSites);

    // ------------------------------------------------------------------------------------------------ the patches

    private static readonly Zelda3PatchPlaces Places = new()
    {
        UninitializedRead = 0x06E43A,
        Map16StripeStores = [0x02F20B, 0x02F219, 0x02F141, 0x02F153],
        Map16StripeGuard = 0x02FFC7,
        RandomNumbers = 0x0DBA71,
        RandomGenerator = 0x0DFFE1,
        MapUpdateCall = 0x1BC0F1,
        MapUpdateRoutine = 0x02AC5B,
        ScratchKeeper = 0x02FFD3,
        TalkingTreeRead = 0x1DF9B9,
        AgahnimCloneReturn = 0x1BF107,
        SmithyCall = 0x06B2BF,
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
        DoorDebrisX = [0x01CFC7, 0x01D29C, 0x08978E, 0x08979D, 0x08A0C6, 0x08EDDD, 0x099A93],
        DoorDebrisXHigh = [0x089791, 0x0897A0],
        DoorDebrisY = [0x01CFD8, 0x01D2AD, 0x08A0BE, 0x08EDD8, 0x099A8E],
        DoorDebrisDirection = [0x01CFB3, 0x01D2B9, 0x08A0DC],
        AncillaArr26 = [0x089FDE, 0x089FE5, 0x098158, 0x099C36],
        AncillaArr25 = [0x089FE8, 0x089FEB, 0x08A0D3, 0x08ABA1, 0x08ABCC, 0x08ABDB, 0x08AEB7, 0x08BB07, 0x08BB24, 0x08F43C,
                        0x098149, 0x098DF7, 0x098EA9, 0x0991F7, 0x09930B, 0x09986C, 0x099C31],
        // ancilla_arr22/23: only the USA's code uses them (its clearing at 09:816C and its routine at 0F:FDD8)
    };

    // ------------------------------------------------------------------------------------------------ the hooks

    public override IReadOnlyList<AddressMove> HookSites =>
    [
        new(0x07B269, 0x07B252, "Link_APress_LiftCarryThrow"),
        new(0x09A966, 0x09A952, "Follower_AnimateMovement"),
        new(0x08F708, 0x08F71A, "scratch_c"),
        new(0x06D0B6, 0x06D0BE, "Sprite_CommonItemPickup"),
        new(0x06D0C6, 0x06D0CE, "Sprite_CommonItemPickup"),
        new(0x06ED0B, 0x06ED11, "ADC instead of ADD"),
    ];

    public override IReadOnlyList<AddressMove> HookTargets =>
    [
        new(0x07B280, 0x07B269, "Link_APress_LiftCarryThrow's RTS"),
    ];
}
