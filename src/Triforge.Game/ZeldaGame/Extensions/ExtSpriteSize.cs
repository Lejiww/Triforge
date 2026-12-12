using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// A sprite drawn at another size by a mod (in thousandths: 2000 twice as big): its body for touching grows or shrinks
/// with it around its feet (the bottom middle of its 16 x 16 place), as its picture does. Never used without mods.
/// </summary>
public static class ExtSpriteSize
{
    // the box's sides stay under 128 pixels: the overlap test (CheckIfHitBoxesOverlap) adds two sizes in a byte
    private const int kMaxSide = 127;

    /// <summary>Sprite_SetupHitBox's box of sprite k (its place on the world, its size) scaled around its feet.</summary>
    public static void ScaleHitBox(int k, ref Sprite.SpriteHitBox hb, int scale)
    {
        if (hb.r10_spr_xhi == 0x80)
            return;   // no box (below the ground)
        int x = (short)(hb.r4_spr_xlo | hb.r10_spr_xhi << 8), y = (short)(hb.r5_spr_ylo | hb.r11_spr_yhi << 8);
        int footX = Sprite.Sprite_GetX(k) + 8, footY = Sprite.Sprite_GetY(k) + 16 - sprite_z[k];
        int w = System.Math.Clamp(hb.r6_spr_xsize * scale / 1000, 1, kMaxSide);
        int h = System.Math.Clamp(hb.r7_spr_ysize * scale / 1000, 1, kMaxSide);
        x = footX + (x - footX) * scale / 1000;
        y = footY + (y - footY) * scale / 1000;
        hb.r4_spr_xlo = (byte)x;
        hb.r10_spr_xhi = (byte)(x >> 8);
        hb.r5_spr_ylo = (byte)y;
        hb.r11_spr_yhi = (byte)(y >> 8);
        hb.r6_spr_xsize = (byte)w;
        hb.r7_spr_ysize = (byte)h;
    }

    /// <summary>Sprite_SetupHitBox00's touch of Link (a 23 x 24 box by the sprite) for sprite k at its size.</summary>
    public static bool TouchesLink(int k, int scale)
    {
        int dx = link_x_coord - cur_sprite_x, dy = link_y_coord - cur_sprite_y + sprite_z[k];
        // the game's box: dx in [-11, 12), dy in [-16, 8) from the sprite's place to Link's; scaled around the point
        // where both stand on the same spot (their feet together)
        int left = -11 * scale / 1000, right = 12 * scale / 1000;
        int top = -16 * scale / 1000, bottom = 8 * scale / 1000;
        return dx >= left && dx < right && dy >= top && dy < bottom;
    }
}
