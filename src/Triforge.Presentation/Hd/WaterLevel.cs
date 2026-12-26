using Triforge.Snes;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Presentation.Hd;

/// <summary>
/// Where the water of a room's upper background shows. The game keeps the water's nature on the tiles of a pool it has
/// emptied, or not filled yet (the swamp palace): it only leaves the background out. While the water rises or falls it
/// shows it through a window. And the water let in by a dam's gate (C: Module07_0D_FloodDam) has that nature only when
/// Link comes back into the room: it is read on the tiles drawn until then.
/// </summary>
internal static class WaterLevel
{
    private const int kDrainSubmodule = 11, kFloodSubmodule = 13, kFloodShown = 4, kGateOpen = 64;   // (watergate_var1 once the gate is open)

    private static bool s_shown, s_moving, s_damOpened;

    public static void Update(Ppu ppu)
    {
        if (RoomTiles.Slides)
            return;   // (as the room being left had it: Shows)
        s_shown = ((ppu.screenEnabled[0] | ppu.screenEnabled[1]) & 1) != 0;
        s_moving = main_module_index == 7 && submodule_index is >= kDrainSubmodule and <= kFloodSubmodule
            && ((ppu.screenWindowed[0] | ppu.screenWindowed[1]) & 1) != 0;
        // (watergate_var1 keeps its value in the rooms after: the gate drawn open must be this room's)
        // (the flood's first steps draw the water, unseen, before its window is set)
        s_damOpened = main_module_index == 7 && submodule_index == kFloodSubmodule ? subsubmodule_index >= kFloodShown
            : watergate_var1 == kGateOpen && (dung_savegame_state_bits & 0x800) != 0 && GateDrawnOpen();
    }

    /// <summary>The dam's gate of this room is open, its water drawn and not yet of its nature (<see cref="DamTile"/>).</summary>
    public static bool DamOpened => s_damOpened;

    /// <summary>A tile of the room (its place in the tables) where a dam's water is drawn and not yet of its nature.</summary>
    public static bool DamTile(int tile) => s_damOpened && Get_attributes_for_tile(Get_dung_bg1(tile) & 0x3ff) == 0x08;

    /// <summary>The upper background shows on the tile at a world position: all of it while its water rises or falls (a
    /// tile half covered teaches no color: it is as a shore's, its water reached from the next one's).</summary>
    public static bool Shows(int wx, int wy)
    {
        // (the picture slides to the next room: its upper background shows as that room says, C: kSpiralTab1)
        if (RoomTiles.Slides && !RoomTiles.InRoomLeft(wx, wy))
            return dung_hdr_bg2_properties != 0;
        if (!s_shown || !s_moving)
            return s_shown;
        int x = (wx & ~7) - BG2HOFS_copy2, y = (wy & ~7) - BG2VOFS_copy2;
        for (int row = y; row < y + 8; row++)
        {
            // (the rows above and below the console's picture are as its first and last ones: ZeldaRtl.WindowLine)
            int window = Get_hdma_table_dynamic(System.Math.Clamp(row, 0, 223));
            if (x < (window & 0xff) || x + 7 > window >> 8)
                return false;
        }
        return true;
    }

    private static bool GateDrawnOpen()
    {
        int at = watergate_pos >> 1;
        return at < 0x1000 && Get_dung_bg2(at) == ZeldaGame.Dungeon.OpenGateTile;
    }
}
