using Triforge.ZeldaGame;

using Triforge.Modding;

namespace Triforge.Api;

// Game.World.Dungeons: the small keys (its summary is with the class's main part).
public sealed partial class DungeonRegistry
{
    /// <summary>
    /// Universal keys (the randomizers' "retro"): one count for every dungeon of the game (a key opens any door), shown
    /// and kept outside the dungeons too; a key found or bought anywhere adds to it. Off in the original game; a mod's
    /// own dungeons keep their keys.
    /// </summary>
    public bool UseUniversalKeys
    {
        get => ModHost.Items.UniversalKeys;
        set
        {
            ModHost.Items.UniversalKeys = value;
            if (Ram.cur_palace_index_x2 == 0xff)
                Ram.link_num_keys = GameHost.KeysOutsideDungeons;   // the HUD's count where Link is now
        }
    }

    /// <summary>The universal count (with <see cref="UseUniversalKeys"/>).</summary>
    public int UniversalKeyCount
    {
        get => Ram.cur_palace_index_x2 == 0xff || !UseUniversalKeys ? Ram.Get_link_keys_earned_per_dungeon(0) : Ram.link_num_keys;
        set
        {
            byte v = (byte)System.Math.Clamp(value, 0, 99);
            Ram.Set_link_keys_earned_per_dungeon(0, v);
            if (UseUniversalKeys)
                Ram.link_num_keys = v;
        }
    }
}
