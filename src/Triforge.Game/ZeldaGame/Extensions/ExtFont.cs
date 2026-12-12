namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding): 128 more letters for the text box, past the game's (text buffer bytes 0x80-0xFF, which the game
/// itself never writes: it shows them as 'a'). Each is drawn like the game's own letters (VWF_RenderSingle): two 8x8
/// 2-bit tiles (16 rows of a ushort: bit 7 of each byte, one per plane, is the leftmost pixel) and a width (1-8).
/// A mod's text reaches them with the escape byte 0x80 followed by the letter number (Text_LoadCharacterBuffer).
/// Null until a mod's text needs them: the text box is then exactly the original.
/// </summary>
public sealed class ExtFont
{
    public const int Count = 128;
    /// <summary>32 bytes a letter: its top tile then its bottom tile, as the game's font stores a letter.</summary>
    public readonly byte[] Tiles = new byte[Count * 32];
    public readonly byte[] Widths = new byte[Count];

    public static ExtFont Current;

    /// <summary>The game's own font: its tiles and widths blocks (the letter c's top tile is (c &amp; 0x70) * 2 + (c &amp; 15)).</summary>
    public static (MemBlk tiles, MemBlk widths) GameFont() =>
        (TypeHelpers.FindIndexInMemblk(ZeldaRtl.Env.dialogue_font_blk, 0), TypeHelpers.FindIndexInMemblk(ZeldaRtl.Env.dialogue_font_blk, 1));
}
