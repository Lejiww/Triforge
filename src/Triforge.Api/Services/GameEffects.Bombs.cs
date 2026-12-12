using System.Collections.Generic;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

// Game.Effects, the bombs: The game's own bombs (ancilla 0x07), for a mod's bomb that should behave as
// the game's do: its fuse, explosion and sound, its damage to monsters (and to Link close by), the cracked walls and
// bushes it opens; Link can pick it up and throw it. A bomb is known by its slot while BombExists. SetBombLook gives it the
// mod's own picture (and may hide the game's blast, for the mod's own effects there).
public sealed partial class GameEffects
{
    private sealed record Look(ModImage Image, int Frame, bool HideBlast);
    private readonly Dictionary<int, Look> s_looks = new();

    /// <summary>
    /// Sets one down in front of Link as the bomb item does, without taking one of his bombs: the bomb (its Exists
    /// while the fuse burns or it explodes; X, Y the middle of its blast, Z its height), or null (no room for one
    /// more, or Link busy).
    /// </summary>
    public Ancilla PlaceBomb()
    {
        if (!WorldRegistry.Instance.IsPlaying || link_player_handler_state != 0)
            return null;
        int n = ExtAncillaSlots.MaxAncillae;
        var before = new byte[n];
        for (int k = 0; k < n; k++) before[k] = ancilla_type[k];
        link_item_bombs++;   // the game's bomb takes one: given back first
        Triforge.ZeldaGame.Ancilla.AncillaAdd_Bomb(7, (Features.enhanced_features0 & Features.kFeatures0_MoreActiveBombs) != 0 ? (byte)3 : (byte)1);
        for (int k = 0; k < n; k++)
            if (ancilla_type[k] == 7 && before[k] != 7)
            {
                s_looks.Remove(k);
                return AncillaTable.At(k);
            }
        link_item_bombs--;   // none set down: not taken
        return null;
    }

    /// <summary>
    /// The bomb drawn as this picture (16 x 16, flashing as the game's does before it goes off, with a shadow) instead
    /// of the game's; <paramref name="hideBlast"/>: its explosion not drawn either (it still hurts and opens walls).
    /// </summary>
    public void SetBombLook(Ancilla bomb, ModImage image, int frame = 0, bool hideBlast = false)
    {
        ModHost.Menus.DrawBomb ??= Draw;
        if (bomb is { Exists: true } && IsBomb(bomb.Slot) && image != null) s_looks[bomb.Slot] = new Look(image, frame, hideBlast);
    }

    /// <summary>The bomb is exploding now (the frames its blast hurts).</summary>
    public bool IsExploding(Ancilla bomb) => bomb is { Exists: true } && IsBomb(bomb.Slot) && ancilla_item_to_link[bomb.Slot] is >= 1 and <= 8;

    private static bool IsBomb(int k) => (uint)k < (uint)ExtAncillaSlots.MaxAncillae && ancilla_type[k] == 7;

    // Bomb_Draw: the mod's look (at the game's bomb's place, the 16 x 16 picture's top left) and its shadow.
    private bool Draw(int k, int x, int y, int z, bool flash)
    {
        if (!s_looks.TryGetValue(k, out var look))
            return false;
        if (ancilla_item_to_link[k] != 0)
            return look.HideBlast;
        GraphicsRegistry.Instance.DrawShadow(x + 8 + BG2HOFS_copy2, y + z + 14 + BG2VOFS_copy2);
        GraphicsRegistry.Instance.DrawScreen(look.Image, look.Frame, x, y, z > 0 ? 3 : 2, false, false, flash);
        return true;
    }

    // After each frame: the looks of bombs gone (exploded, in water, in a pit) forgotten.
    internal void AfterFrame()
    {
        if (s_looks.Count == 0)
            return;
        foreach (int k in new List<int>(s_looks.Keys))
            if (!IsBomb(k))
                s_looks.Remove(k);
    }
}
