using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding): the game's own effects started at a place for a mod (Game.Effects), set up as the game
/// sets them up. Never called without mods.
/// </summary>
public static partial class Ancilla
{
    // A free slot: the top ones first for a sparkle (as the game's), slots 0-4 for the rest as Ancilla_AddAncilla gives
    // them: their arrays (ancilla_R, ancilla_arr3, ancilla_aux_timer, ancilla_floor2...) hold 5 in the game's RAM, slot
    // 5-9 there would write over other variables (ancilla_R[9] is link_on_conveyor_belt). A mod's extra slots fit both.
    private static int ModEffect_Add(byte type, int x, int y, bool high = false)
    {
        int k = -1;
        if (high)
            k = Ancilla_AllocHigh();
        else
        {
            for (int i = 4; i >= 0 && k < 0; i--)
                if (Ram.ancilla_type[i] == 0) k = i;
            if (k < 0) k = ExtAncillaSlots.FreeAncilla();
        }
        if (k < 0)
            return -1;
        Ram.ancilla_type[k] = type;
        ancilla_floor[k] = link_is_on_lower_level;
        if (k is < 5 or >= 10) ancilla_floor2[k] = link_is_on_lower_level_mirror;
        ancilla_y_vel[k] = 0;
        ancilla_x_vel[k] = 0;
        ancilla_objprio[k] = 0;
        ancilla_U[k] = 0;
        ancilla_numspr[k] = kAncilla_Pflags[type];
        Ancilla_SetXY(k, x, y);
        return k;
    }

    /// <summary>The super bomb's blast (Ancilla3A: nine explosions around the place, the bomb's sound) for show: it
    /// opens nothing (ancilla_R 1) and hurts no one.</summary>
    public static int ModEffect_BigBlast(int x, int y)
    {
        int k = ModEffect_Add(0x3a, x, y);
        if (k >= 0)
        {
            ancilla_R[k] = 1;
            ancilla_step[k] = 0;
            ancilla_arr25[k] = 0;
            ancilla_L[k] = 0;
            ancilla_arr3[k] = kBomb_Tab0[1];
            ancilla_item_to_link[k] = 1;
        }
        return k;
    }

    /// <summary>The ice rod's shot breaking (Ancilla11_IceRodWallHit: ice shards spreading).</summary>
    public static int ModEffect_IceShatter(int x, int y)
    {
        int k = ModEffect_Add(0x11, x, y);
        if (k >= 0)
        {
            ancilla_item_to_link[k] = 0;
            ancilla_aux_timer[k] = 4;
        }
        return k;
    }

    /// <summary>An ice rod sparkle (Ancilla13) drifting at a speed.</summary>
    public static int ModEffect_IceSparkle(int x, int y, int xVel, int yVel)
    {
        int k = ModEffect_Add(0x13, x, y, high: true);
        if (k >= 0)
        {
            ancilla_timer[k] = 15;
            ancilla_x_vel[k] = (byte)xVel;
            ancilla_y_vel[k] = (byte)yVel;
        }
        return k;
    }
}
