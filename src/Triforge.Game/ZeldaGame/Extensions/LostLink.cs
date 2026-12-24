using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding, Sprite.LoseLink): a sprite that does not know where Link is. Its own code runs as it is, with Link
/// put somewhere else for the time it runs: it goes looking for him there, sees nothing, touches nobody. The place
/// turns around it from time to time, so that it wanders instead of walking into a wall. While Link strikes, it runs
/// with him where he is (his blade must land) but still cannot hurt him.
/// </summary>
internal static class LostLink
{
    private static readonly sbyte[] kAwayX = { 96, 0, -96, 0 }, kAwayY = { 0, 96, 0, -96 };

    public static void Run(int k, Action<int> routine)
    {
        byte harmless = link_disable_sprite_damage;
        link_disable_sprite_damage = 1;
        if (IsStriking)
        {
            routine(k);
            link_disable_sprite_damage = harmless;
            return;
        }
        ushort x = link_x_coord, y = link_y_coord;
        int turn = k + (frame_counter >> 6) & 3;
        ushort awayX = (ushort)(Sprite.Sprite_GetX(k) + kAwayX[turn]), awayY = (ushort)(Sprite.Sprite_GetY(k) + kAwayY[turn]);
        link_x_coord = awayX;
        link_y_coord = awayY;
        routine(k);
        // (what the sprite's code moved him by is kept)
        link_x_coord = (ushort)(x + link_x_coord - awayX);
        link_y_coord = (ushort)(y + link_y_coord - awayY);
        link_disable_sprite_damage = harmless;
    }

    // the sword swung or spun, the hammer
    private static bool IsStriking => button_b_frames is > 0 and < 9 or >= 0x80 || (link_item_in_hand & 10) != 0;
}
