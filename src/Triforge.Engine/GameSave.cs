using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Engine;

/// <summary>
/// Saving the game file while playing (Escape menu SAVE). The original only saves on "save and quit" or after a
/// death, through Death_Func15 which also resets Link; here only its steps that store progress are kept (room
/// flags of the current dungeon room, the dungeon's keys), then SaveGameFile writes the slot like the original.
/// </summary>
public static class GameSave
{
    /// <summary>A game file is being played, outside of a transition.</summary>
    public static bool CanSave()
    {
        int mod = main_module_index == 14 ? saved_module_for_menu : main_module_index;
        bool idle = main_module_index == 14 || submodule_index == 0;
        return sram_progress_indicator != 0 && (mod == 7 || mod == 9) && idle && (srm_var1 >> 1) is >= 1 and <= 3;
    }

    /// <summary>The played game file has changed since it was last saved (WRAM save area vs the SRAM slot).</summary>
    public static bool HasUnsavedProgress()
    {
        if (!CanSave())
            return false;
        int offs = ((srm_var1 >> 1) - 1) * 0x500;
        for (int i = 0; i < 0x4fe; i++)
            if (g_ram[save_dung_info_offset + i] != ZeldaRtl.Env.sram[offs + i])
                return true;
        return false;
    }

    public static void Save()
    {
        if (player_is_indoors != 0)
            Dungeon.Dungeon_FlagRoomData_Quadrants();
        byte i = (byte)cur_palace_index_x2;
        if (i != 0xff)
            Set_link_keys_earned_per_dungeon((i == 2 ? 0 : i) >> 1, link_num_keys);
        Messaging.SaveGameFile();
    }
}
