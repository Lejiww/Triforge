namespace Triforge.Api;

/// <summary>
/// The body shapes the game has for its sprites (<see cref="Sprite.HitBoxShape"/>, <see cref="ModSpriteType.HitBoxShape"/>):
/// a box by its width and height in pixels, placed from the sprite's position (each member says where).
/// </summary>
public enum HitBoxShape
{
    /// <summary>12 x 14 pixels, from (2, 0) of the sprite's position.</summary>
    Box12x14 = 0,
    /// <summary>1 x 1 pixels, from (3, 3) of the sprite's position.</summary>
    Box1x1 = 1,
    /// <summary>16 x 16 pixels, from (0, 4) of the sprite's position.</summary>
    Box16x16 = 2,
    /// <summary>20 x 21 pixels, from (-3, -4) of the sprite's position.</summary>
    Box20x21 = 3,
    /// <summary>20 x 24 pixels, from (-6, -8) of the sprite's position.</summary>
    Box20x24 = 4,
    /// <summary>8 x 4 pixels, from (0, 2) of the sprite's position.</summary>
    Box8x4 = 5,
    /// <summary>4 x 8 pixels, from (2, 0) of the sprite's position.</summary>
    Box4x8 = 6,
    /// <summary>32 x 40 pixels, from (-8, -16) of the sprite's position.</summary>
    Box32x40 = 7,
    /// <summary>48 x 20 pixels, from (0, 12) of the sprite's position.</summary>
    Box48x20 = 8,
    /// <summary>24 x 24 pixels, from (-4, -4) of the sprite's position.</summary>
    Box24x24 = 9,
    /// <summary>32 x 40 pixels, from (-8, -8) of the sprite's position.</summary>
    Box32x40B = 10,
    /// <summary>32 x 29 pixels, from (0, 0) of the sprite's position.</summary>
    Box32x29 = 11,
    /// <summary>32 x 36 pixels, from (-8, -10) of the sprite's position.</summary>
    Box32x36 = 12,
    /// <summary>48 x 48 pixels, from (-16, -16) of the sprite's position.</summary>
    Box48x48 = 13,
    /// <summary>12 x 60 pixels, from (2, 2) of the sprite's position.</summary>
    Box12x60 = 14,
    /// <summary>12 x 124 pixels, from (2, 2) of the sprite's position.</summary>
    Box12x124 = 15,
    /// <summary>60 x 12 pixels, from (2, 2) of the sprite's position.</summary>
    Box60x12 = 16,
    /// <summary>124 x 12 pixels, from (2, 2) of the sprite's position.</summary>
    Box124x12 = 17,
    /// <summary>12 x 17 pixels, from (2, -3) of the sprite's position.</summary>
    Box12x17 = 18,
    /// <summary>32 x 28 pixels, from (-8, -12) of the sprite's position.</summary>
    Box32x28 = 19,
    /// <summary>4 x 4 pixels, from (2, 2) of the sprite's position.</summary>
    Box4x4 = 20,
    /// <summary>12 x 2 pixels, from (2, 10) of the sprite's position.</summary>
    Box12x2 = 21,
    /// <summary>48 x 28 pixels, from (-16, 0) of the sprite's position.</summary>
    Box48x28 = 22,
    /// <summary>32 x 20 pixels, from (-8, -12) of the sprite's position.</summary>
    Box32x20 = 23,
    /// <summary>40 x 10 pixels, from (-12, 16) of the sprite's position.</summary>
    Box40x10 = 24,
    /// <summary>8 x 4 pixels, from (4, 4) of the sprite's position.</summary>
    Box8x4B = 25,
    /// <summary>24 x 24 pixels, from (-4, -4) of the sprite's position.</summary>
    Box24x24B = 26,
    /// <summary>24 x 16 pixels, from (-12, -12) of the sprite's position.</summary>
    Box24x16 = 27,
    /// <summary>5 x 5 pixels, from (5, 3) of the sprite's position.</summary>
    Box5x5 = 28,
    /// <summary>80 x 48 pixels, from (-32, -16) of the sprite's position.</summary>
    Box80x48 = 29,
    /// <summary>4 x 8 pixels, from (-2, -8) of the sprite's position.</summary>
    Box4x8B = 30,
    /// <summary>8 x 12 pixels, from (4, 10) of the sprite's position.</summary>
    Box8x12 = 31,
}
