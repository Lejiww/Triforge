using System;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Engine;

/// <summary>
/// Saving the game file while playing (Escape menu SAVE). The original only saves on "save and quit" or after a
/// death, through Death_Func15 which also resets Link; here only its steps that store progress are kept (room
/// flags of the current dungeon room, the dungeon's keys), then SaveGameFile writes the slot like the original. The
/// file starts again as after a save and quit: in the Light World until Agahnim is beaten, without the followers who
/// leave Link then, with the hearts he comes back with; the game going on keeps them all.
/// </summary>
public static class GameSave
{
    /// <summary>A game file is being played, outside of a transition (module 11: the special areas, as Zora's Domain).</summary>
    public static bool CanSave()
    {
        int mod = main_module_index == 14 ? saved_module_for_menu : main_module_index;
        bool idle = main_module_index == 14 || submodule_index == 0;
        return sram_progress_indicator != 0 && (mod == 7 || mod == 9 || mod == 11) && idle && (srm_var1 >> 1) is >= 1 and <= 3;
    }

    /// <summary>The played game file has changed since it was last saved (WRAM save area vs the SRAM slot).</summary>
    public static bool HasUnsavedProgress()
    {
        if (!CanSave())
            return false;
        int offs = ((srm_var1 >> 1) - 1) * 0x500;
        return AsWritten(() => !g_ram.AsSpan(save_dung_info_offset, 0x4fe).SequenceEqual(ZeldaRtl.Env.sram.AsSpan(offs, 0x4fe)));
    }

    public static void Save()
    {
        if (player_is_indoors != 0)
            Dungeon.Dungeon_FlagRoomData_Quadrants();
        byte i = (byte)cur_palace_index_x2;
        if (i != 0xff)
            Set_link_keys_earned_per_dungeon((i == 2 ? 0 : i) >> 1, link_num_keys);
        AsWritten(() => { Messaging.SaveGameFile(); return true; });
    }

    // The world, the follower and the health as Death_Func15 leaves them in the file, during f; then as they are in play.
    private static bool AsWritten(Func<bool> f)
    {
        var (world, follower, health) = (savegame_is_darkworld, follower_indicator, link_health_current);
        if (!GameHost.StoryAnswer(GameHost.kStoryDarkWorldRespawn, sram_progress_indicator >= 3))
            savegame_is_darkworld = 0;
        if (follower is 6 or 9 or 10 or 13)
            follower_indicator = 0;
        link_health_current = Messaging.HealthAfterDeath();
        try { return f(); }
        finally { (savegame_is_darkworld, follower_indicator, link_health_current) = (world, follower, health); }
    }
}
