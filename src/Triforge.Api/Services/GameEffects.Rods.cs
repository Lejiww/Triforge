using System;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

// Game.Effects, the rods and the cane: the game's own shots started from Link as the item does, without the item and
// without its magic (a mod's or a game data's own item).
public sealed partial class GameEffects
{
    /// <summary>The fire rod's shot the way Link faces (it burns, lights torches): the shot, or null (no room, Link busy).</summary>
    public Ancilla ShootFireRod() => Started(2, () => Triforge.ZeldaGame.Ancilla.AncillaAdd_FireRodShot(2, 1));

    /// <summary>The ice rod's shot the way Link faces (it freezes): the shot, or null (no room, Link busy).</summary>
    public Ancilla ShootIceRod() => Started(11, () => Triforge.ZeldaGame.Ancilla.AncillaAdd_IceRodShot(11, 1));

    /// <summary>A Cane of Somaria block in front of Link: the block, or null (no room, Link busy).</summary>
    public Ancilla MakeSomariaBlock() => Started(0x2c, () => Triforge.ZeldaGame.Ancilla.AncillaAdd_SomariaBlock(0x2c, 1));

    /// <summary>
    /// An arrow shot the way Link faces, as the bow shoots, whether he has the bow or not and without taking one of
    /// his arrows: the arrow, or null (no room, Link busy).
    /// </summary>
    public Ancilla ShootArrowWithoutBow()
    {
        if (!WorldRegistry.Instance.IsPlaying || link_player_handler_state != 0) return null;
        return AncillaTable.At(Triforge.ZeldaGame.Ancilla.AncillaAdd_Arrow(9, link_direction_facing, 2, link_x_coord, link_y_coord));
    }

    // the game's adder run, then the new slot of that type found
    private static Ancilla Started(int type, Action add)
    {
        if (!WorldRegistry.Instance.IsPlaying || link_player_handler_state != 0) return null;
        int n = ExtAncillaSlots.MaxAncillae;
        var before = new byte[n];
        for (int k = 0; k < n; k++) before[k] = ancilla_type[k];
        add();
        for (int k = 0; k < n; k++)
            if (ancilla_type[k] == type && before[k] != type) return AncillaTable.At(k);
        return null;
    }
}
