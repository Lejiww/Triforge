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
}
