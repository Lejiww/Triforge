using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

// Game.Effects, the arrows: The game's own arrows (ancilla 0x09), shot from Link's bow without one of his
// arrows, for a mod's arrows (they fly, stick, hurt as the bow's do). An arrow is known by its slot while ArrowExists.
public sealed partial class GameEffects
{
    /// <summary>One shot the way Link faces (he needs the bow): the arrow (its Exists while it flies), or null (no bow, no room, Link busy).</summary>
    public Ancilla ShootArrow()
    {
        if (!WorldRegistry.Instance.IsPlaying || link_player_handler_state != 0 || link_item_bow == 0)
            return null;
        return AncillaTable.At(Triforge.ZeldaGame.Ancilla.AncillaAdd_Arrow(9, link_direction_facing, 2, link_x_coord, link_y_coord));
    }
}
