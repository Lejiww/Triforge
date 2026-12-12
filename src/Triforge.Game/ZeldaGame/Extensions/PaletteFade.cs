using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (presentation): what the game does to its colors this frame, for the colors it does not hold - the mods'
/// pictures, a mod's look of Link, another area's background (the open world). A fade (the palette filter: going down a
/// hole, a door, a spell) brings the colors shown (CGRAM, from main_palette_buffer) from those the game wants
/// (aux_palette_buffer, which the filter fades from) down to black or up to white, step by step; a mod may tint them.
/// Each frame, the scale of each channel between the two, as a table from a BGR555 color to the one shown: one for the
/// background's colors, one for the sprites'. Null when the colors are shown as wanted (nearly always).
/// </summary>
public static class PaletteFade
{
    private static readonly Fade s_bg = new(0x20, 0x80), s_obj = new(0x81, 0x100);

    /// <summary>Before the PPU draws (ZeldaRtl's frame): the tables of this frame given to it.</summary>
    public static void BeforeDraw(Triforge.Snes.Ppu ppu)
    {
        ppu.bankLut = s_bg.Table(ppu);
        ppu.objFadeLut = s_obj.Table(ppu);
    }

    private sealed class Fade
    {
        private readonly int _from, _to;
        private readonly ushort[] _lut = new ushort[0x8000];
        private int _r = -1, _g = -1, _b = -1;

        public Fade(int from, int to)
        {
            _from = from;
            _to = to;
        }

        public ushort[] Table(Triforge.Snes.Ppu ppu)
        {
            long r0 = 0, g0 = 0, b0 = 0, r1 = 0, g1 = 0, b1 = 0;
            for (int i = _from; i < _to; i++)
            {
                if ((i & 15) == 0)
                    continue;   // a row's transparent color
                int a = aux_palette_buffer[i] & 0x7fff, c = ppu.cgram[i] & 0x7fff;   // the colors the game wants, those it shows
                r0 += a & 31; g0 += a >> 5 & 31; b0 += a >> 10 & 31;
                r1 += c & 31; g1 += c >> 5 & 31; b1 += c >> 10 & 31;
            }
            int sr = Scale(r1, r0), sg = Scale(g1, g0), sb = Scale(b1, b0);
            if (sr == 256 && sg == 256 && sb == 256)
                return null;
            if (sr != _r || sg != _g || sb != _b)
            {
                _r = sr; _g = sg; _b = sb;
                for (int c = 0; c < 0x8000; c++)
                {
                    int r = Math.Min(31, (c & 31) * sr >> 8), g = Math.Min(31, (c >> 5 & 31) * sg >> 8), b = Math.Min(31, (c >> 10 & 31) * sb >> 8);
                    _lut[c] = (ushort)(r | g << 5 | b << 10);
                }
            }
            return _lut;
        }

        // shown / wanted, 256 for 1 (a channel black in every wanted color: no scale)
        private static int Scale(long shown, long wanted) => wanted == 0 ? 256 : (int)Math.Min(shown * 256 / wanted, 256 * 8);
    }
}
