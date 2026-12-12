using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>ancilla.c as other versions of the code have it (<see cref="CodeDifference"/>).</summary>
public static partial class Ancilla
{
    /// <summary>
    /// CodeDifference.NoBombRipples: Bomb_CheckUndersideSpriteStatus with no ripple or grass, the bomb's small (in
    /// the air) or big shadow only, none while it is lifted (Japan 1.0: 08:9F8D-08:9FD3).
    /// </summary>
    private static bool Bomb_CheckShadowStatus(int k, ref Point16U out_pt, out byte out_r10)
    {
        out_r10 = 0;
        if (ancilla_item_to_link[k] != 0)
            return true;
        byte r10 = (byte)(ancilla_z[k] >= 2 && ancilla_z[k] < 252 ? 2 : 0);
        if ((ancilla_K[k] & 2) != 0)
            return true;
        out_pt.y += (ushort)((sbyte)ancilla_z[k] + 2);
        out_pt.x += unchecked((ushort)-8);
        out_r10 = r10;
        return false;
    }
}
