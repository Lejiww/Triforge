using System;

namespace Triforge.ZeldaGame;

/// <summary>
/// Special RAM locations that are unused but used for compatibility.
/// </summary>
public static class FeatureRam
{
    public const int kRam_APUI00 = 0x648;
    public const int kRam_CrystalRotateCounter = 0x649;
    public const int kRam_BugsFixed = 0x64a;
    public const int kRam_Features0 = 0x64c;
}

/// <summary>
/// Bug fix flags.
/// </summary>
public static class BugFix
{
    public const int PolyRenderer = 1;
    public const int AncillaOverwrites = 1;
    public const int Latest = 1;
}

/// <summary>
/// Enum values for kRam_Features0.
/// </summary>
[Flags]
public enum Features0 : uint
{
    ExtendScreen64 = 1,
    SwitchLR = 2,
    TurnWhileDashing = 4,
    MirrorToDarkworld = 8,
    CollectItemsWithSword = 16,
    BreakPotsWithSword = 32,
    DisableLowHealthBeep = 64,
    SkipIntroOnKeypress = 128,
    ShowMaxItemsInYellow = 256,
    MoreActiveBombs = 512,
    WidescreenVisualFixes = 1024,
    CarryMoreRupees = 2048,
    MiscBugFixes = 4096,
    CancelBirdTravel = 8192,
    GameChangingBugFixes = 16384,
    SwitchLRLimit = 32768,
    DimFlashes = 65536,
    CarriedObjectsOnTop = 131072,  // port-only enhancement (not in zelda3)
    MushroomOnce = 262144,         // port-only fix (not in zelda3)
    OpenWorld = 524288,            // port-only (not in zelda3): docs/dev/open-world.md
    PondBigGifts = 1048576,        // port-only (not in zelda3)
}

/// <summary>
/// Feature-related RAM variables and global state.
/// </summary>
public static class Features
{
    // Constants matching C code enum values
    public const uint kFeatures0_ExtendScreen64 = 1;
    public const uint kFeatures0_SwitchLR = 2;
    public const uint kFeatures0_TurnWhileDashing = 4;
    public const uint kFeatures0_MirrorToDarkworld = 8;
    public const uint kFeatures0_CollectItemsWithSword = 16;
    public const uint kFeatures0_BreakPotsWithSword = 32;
    public const uint kFeatures0_DisableLowHealthBeep = 64;
    public const uint kFeatures0_SkipIntroOnKeypress = 128;
    public const uint kFeatures0_ShowMaxItemsInYellow = 256;
    public const uint kFeatures0_MoreActiveBombs = 512;
    public const uint kFeatures0_WidescreenVisualFixes = 1024;
    public const uint kFeatures0_CarryMoreRupees = 2048;
    public const uint kFeatures0_MiscBugFixes = 4096;
    public const uint kFeatures0_CancelBirdTravel = 8192;
    public const uint kFeatures0_GameChangingBugFixes = 16384;
    public const uint kFeatures0_SwitchLRLimit = 32768;
    public const uint kFeatures0_DimFlashes = 65536;
    // Port-only enhancement, not in zelda3: a carried object (pot, bush, rock...) is drawn with OAM priority 3,
    // so it is no longer hidden by high-priority background tiles (cell bars, wall tops) while held over Link's head.
    public const uint kFeatures0_CarriedObjectsOnTop = 131072;
    // Port-only fix, not in zelda3: the Lost Woods' mushroom does not come back once Link took it (the game puts it
    // back until the witch's powder, so it could be taken again after giving it to her or between visits).
    public const uint kFeatures0_MushroomOnce = 262144;
    // Port-only, not in zelda3: the open world (docs/dev/open-world.md) - no screen transition between the Light and
    // Dark World's areas where both sides look the same, a short fade where they do not; enemies live in Link's view.
    public const uint kFeatures0_OpenWorld = 524288;
    // Port-only, not in zelda3: the fairy of the pond of happiness takes 100 rupees at once, or as many as all the
    // upgrades left cost (Extensions/PondGifts.cs).
    public const uint kFeatures0_PondBigGifts = 1048576;

    public static uint g_wanted_zelda_features;

    // enhanced_features0 is at g_ram+0x64c, uint32
    public static uint enhanced_features0
    {
        get => BitConverter.ToUInt32(Ram.g_ram, 0x64c);
        set => BitConverter.GetBytes(value).CopyTo(Ram.g_ram, 0x64c);
    }

    // msu_curr_sample at g_ram+0x650, uint32
    public static uint msu_curr_sample
    {
        get => BitConverter.ToUInt32(Ram.g_ram, 0x650);
        set => BitConverter.GetBytes(value).CopyTo(Ram.g_ram, 0x650);
    }

    // msu_volume at g_ram+0x654, uint8
    public static byte msu_volume
    {
        get => Ram.g_ram[0x654];
        set => Ram.g_ram[0x654] = value;
    }

    // msu_track at g_ram+0x655, uint8
    public static byte msu_track
    {
        get => Ram.g_ram[0x655];
        set => Ram.g_ram[0x655] = value;
    }

    // hud_inventory_order at g_ram+0x225, 4x6 bytes (pointer to array)
    public static int hud_inventory_order_offset => 0x225;

    // hud_cur_item_x at g_ram+0x656, uint8
    public static byte hud_cur_item_x
    {
        get => Ram.g_ram[0x656];
        set => Ram.g_ram[0x656] = value;
    }

    // hud_cur_item_l at g_ram+0x657, uint8
    public static byte hud_cur_item_l
    {
        get => Ram.g_ram[0x657];
        set => Ram.g_ram[0x657] = value;
    }

    // hud_cur_item_r at g_ram+0x658, uint8
    public static byte hud_cur_item_r
    {
        get => Ram.g_ram[0x658];
        set => Ram.g_ram[0x658] = value;
    }
}
