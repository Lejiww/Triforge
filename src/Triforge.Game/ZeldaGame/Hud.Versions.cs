using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>hud.c as other versions of the code have it (<see cref="CodeDifference"/>).</summary>
public static partial class Hud
{
    /// <summary>
    /// CodeDifference.PalFloorNames: the ground floor drawn as its own word (the France one's "RC"), its four tiles
    /// the version's (VersionTables kHudFloorIndicator_Ground: f2, f4, 132, 134).
    /// </summary>
    private static void Hud_DrawGroundFloorWord()
    {
        ushort[] ground = VersionTables.Words("kHudFloorIndicator_Ground", new ushort[4]);
        hud_write(0xf2 / 2, ground[0]);
        hud_write(0xf4 / 2, ground[1]);
        hud_write(0x132 / 2, ground[2]);
        hud_write(0x134 / 2, ground[3]);
        flag_update_hud_in_nmi++;
    }

    /// <summary>
    /// CodeDifference.AbilityTextInFours (Japan 1.0's DrawAbilityText, 0D:E6B6): the ability flags' word ($7EF378,
    /// its high byte) shifted out from its top, one bit a word of 5x2 tiles; 3 lines of 4 words, from column 3 of row
    /// 22, a line two rows down and one column on from the one before (its 0x5A added after the 4 words). The words
    /// past the table (the third line's) are never drawn: their bits are the word's low byte, cleared.
    /// <paramref name="aligned"/> (AbilityTextInFoursAligned, Germany): its lines one under the other (0x58 added).
    /// </summary>
    private static void Hud_DrawAbilityTextInFours(ushort[] text, bool aligned, int column)
    {
        const int kLines = 3, kWordsALine = 4, kWordWidth = 5, kWordTiles = 10;
        // 45 tiles: with the line's 4 words (20), 2 rows (64) and one column on; aligned: 44, the same column
        int kNextLine = (aligned ? 0x58 : 0x5a) / 2;
        int flags = link_ability_flags << 8;
        int at = HUDXY(column, 22), word = 0;
        for (int line = 0; line < kLines; line++, at += kNextLine)
        {
            for (int slot = 0; slot < kWordsALine; slot++, word++, at += kWordWidth)
            {
                flags <<= 1;
                if ((flags & 0x10000) != 0 && (word + 1) * kWordTiles <= text.Length)
                    Hud_DrawNxN(at, text, word * kWordTiles, kWordWidth, 2);
            }
        }
    }
}
