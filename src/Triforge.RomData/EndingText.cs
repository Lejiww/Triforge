using System.Collections.Generic;
using System.IO;

namespace Triforge.RomData;

/// <summary>
/// The end's texts (the staff's credits, the sequences' captions) of a version that keeps them as tile words (the PAL
/// versions), made into the USA form the game reads: each tile a byte, an index into kEnding_MapData (its 160 words,
/// the last one the blank the credits fill a line with). The same lines, in the same places, the same tiles.
/// <para>USA credits line: x, n, then (n + 1) / 2 bytes; a caption: two words, then m + 1 bytes (m: the second word's
/// bits 9-15). PAL: the same with words instead of the bytes.</para>
/// </summary>
internal static class EndingText
{
    private const int kCreditLines = 394, kCaptions = 16;

    public static void Compile(AssetFile assets, Rom rom, RomLayout.EndingWords E)
    {
        var map = new List<int>();
        int Tile(int word)
        {
            if (word == E.FillWord)
                return 159;
            int i = map.IndexOf(word);
            if (i < 0)
            {
                if (map.Count == 159)
                    throw new InvalidDataException("The end's texts use more tiles than the game's table holds.");
                map.Add(word);
                i = map.Count - 1;
            }
            return i;
        }

        // the credits, line by line (lines sharing their text keep sharing it)
        var text = new List<int>();
        var offs = new int[kCreditLines];
        var done = new Dictionary<int, int>();
        for (int i = 0; i < kCreditLines; i++)
        {
            int fo = rom.GetWord(E.CreditsOffs + i * 2);
            if (done.TryGetValue(fo, out int at))
            {
                offs[i] = at;
                continue;
            }
            offs[i] = done[fo] = text.Count;
            int p = E.CreditsText + fo;
            int x = rom.GetByte(p);
            text.Add(x);
            if (x == 0xff)
                continue;
            int n = rom.GetByte(p + 1);
            text.Add(n);
            p += 2;
            for (int k = (n + 1) >> 1; k > 0; k--, p += 2)
                text.Add(Tile(rom.GetWord(p)));
        }

        // the captions of the end's sequences
        var data = new List<int>();
        var offs0 = new int[kCaptions + 1];
        for (int s = 0; s < kCaptions; s++)
        {
            offs0[s] = data.Count;
            int p = E.Ending0Data + rom.GetWord(E.Ending0Offs + s * 2);
            int end = E.Ending0Data + rom.GetWord(E.Ending0Offs + (s + 1) * 2);
            while (p < end)
            {
                int w0 = rom.GetWord(p), w1 = rom.GetWord(p + 2);
                data.AddRange(new[] { w0 & 0xff, w0 >> 8, w1 & 0xff, w1 >> 8 });
                p += 4;
                for (int m = (w1 >> 9) & 0x7f; m >= 0; m--, p += 2)
                    data.Add(Tile(rom.GetWord(p)));
            }
            if (p != end)
                throw new InvalidDataException("The end's captions do not end where their table says.");
        }
        offs0[kCaptions] = data.Count;

        var mapData = new int[160];
        for (int i = 0; i < 160; i++)
            mapData[i] = i < map.Count ? map[i] : E.FillWord;

        assets.Uint8("kEnding_Credits_Text", text);
        assets.Uint16("kEnding_Credits_Offs", offs);
        assets.Uint16("kEnding_MapData", mapData);
        assets.Uint16("kEnding0_Offs", offs0);
        assets.Uint8("kEnding0_Data", data);
    }
}
