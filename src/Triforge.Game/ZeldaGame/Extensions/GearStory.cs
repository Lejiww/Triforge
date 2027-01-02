using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: the sword and shield the story's checks look at (people's words, the tablets, Agahnim's barrier, the webs,
/// the smiths, the shops, the music): the best Link owns, even when a mod has him wear a lesser one
/// (GameHost.Items.RealSword / RealShield, Api.WornGear). Without that, the game's own bytes: the original is unchanged.
/// </summary>
public static class GearStory
{
    public static byte Sword => GameHost.Items.RealSword >= 0 ? (byte)GameHost.Items.RealSword : link_sword_type;
    public static byte Shield => GameHost.Items.RealShield >= 0 ? (byte)GameHost.Items.RealShield : link_shield_type;

    private const int kHauntedGrove = 0x2a, kPotionShop = 0x109;

    /// <summary>
    /// The sword that tells how far the story is: in a file that began again (<see cref="BegunAgain"/>), his uncle's until Link draws the
    /// Master Sword, or is given one as good. <see cref="Sword"/> is the one he has, for what it can do.
    /// </summary>
    public static byte StorySword => Sword is >= 2 and < 0x80 && !HasMasterSword ? (byte)1 : Sword;

    private static bool HasMasterSword => BegunAgain.Knows(1) || BegunAgain.Knows(2) || BegunAgain.Knows(3) || (Get_save_ow_event_info(0x80) & 0x40) != 0;

    /// <summary>
    /// Zelda's escape is over as his sword tells it: the Master Sword or better. Never before she is in the Sanctuary: a file that
    /// began again before such files were marked has that sword from its first day.
    /// </summary>
    public static bool IsEscapePast => StorySword >= 2 && sram_progress_indicator >= 2;

    /// <summary>Link can use a sword and a shield: once his uncle gave him some, or from the start in a file that began again with his.</summary>
    public static bool CanFight => sram_progress_indicator != 0 || BegunAgain.On;

    /// <summary>Agahnim's barrier holds, whatever strikes it: the sword Link has is not yet this story's.</summary>
    internal static bool BarrierHolds => StorySword != Sword && !(GameHost.Items.HammerBreaksBarrier && (link_item_in_hand & 10) != 0);

    // What Link has of an item, as the people who give it or speak of it know: none in a file that began again, until he is given it.
    private static byte Known(byte item, byte has) => BegunAgain.Knows(item) ? has : (byte)0;

    public static byte IceRod => Known(0x08, link_item_ice_rod);
    public static byte Bombos => Known(0x0f, link_item_bombos_medallion);
    public static byte Ether => Known(0x10, link_item_ether_medallion);
    public static byte Quake => Known(0x11, link_item_quake_medallion);
    public static byte Cape => Known(0x19, link_item_cape);
    public static byte Mirror => Known(0x1a, link_item_mirror);
    public static byte Book => Known(0x1d, link_item_book_of_mudora);
    public static byte Flippers => Known(0x1e, link_item_flippers);
    public static byte MoonPearl => Known(0x1f, link_item_moon_pearl);
    public static byte BugNet => Known(0x21, link_item_bug_net);
    public static byte Boots => Known(0x4b, link_item_boots);

    /// <summary>The mushroom (1) or the powder (2): the mushroom Link found is his until the witch has it.</summary>
    public static byte Mushroom => BegunAgain.Knows(0x0d) ? link_item_mushroom
        : BegunAgain.Knows(0x29) && (Get_save_dung_info(kPotionShop) & 0x80) == 0 ? (byte)1 : (byte)0;

    /// <summary>The shovel (1), the flute (2) or the flute and its bird (3): the boy's, lent, dug up, then played to him.</summary>
    public static byte Flute => !BegunAgain.On || (sram_progress_indicator_3 & 8) != 0 ? link_item_flute
        : BegunAgain.Knows(0x14) ? (byte)2 : BegunAgain.Knows(0x13) ? (byte)1 : (byte)0;

    /// <summary>In the boy's grove, the flute Link already had gives way to the shovel lent to him, until he has dug up the boy's.</summary>
    public static bool DigsForFlute => BegunAgain.On && link_item_flute >= 2 && Flute == 1 && player_is_indoors == 0 && (byte)overworld_screen_index == kHauntedGrove;
}
