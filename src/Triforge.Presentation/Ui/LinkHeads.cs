using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// Link's heads as the game draws them (his graphics in use, the colors of a mail) with the hair in a chosen color:
/// the hair color picker's preview.
/// </summary>
internal static class LinkHeads
{
    /// <summary>The heads shown: facing down, to the side (the sheet's first row: 8 heads of 2 x 2 tiles).</summary>
    public static readonly int[] Shown = { 3, 0 };

    /// <summary>The mail whose colors the preview takes: Link's in the game being played, else the green one.</summary>
    public static int Mail => Ram.link_armor < 3 ? Ram.link_armor : 0;

    /// <summary>
    /// One head (16 x 16 pixels, RGBA as <see cref="UiPainter.Pixels"/> takes them), its hair in <paramref name="hair"/>
    /// (BGR555; -1: the mail's own).
    /// </summary>
    public static uint[] Head(int head, int mail, int hair)
    {
        var px = new uint[16 * 16];
        byte[] gfx = Assets.kLinkGraphics;
        if (gfx == null)
            return px;
        var colors = new uint[16];
        for (int i = 1; i < 16; i++)
        {
            int c = Assets.GetAssetU16(Assets.kPalette_ArmorAndGloves_idx, mail * 15 + i - 1) & 0x7fff;
            if (i - 1 == LinkHair.kHairColor && hair >= 0)
                c = hair & 0x7fff;
            colors[i] = Rgba(c);
        }
        for (int t = 0; t < 4; t++)
        {
            int tile = head * 2 + (t & 1) + (t >> 1) * 16;   // top left, top right, bottom left, bottom right
            int b = tile * 32;
            if (b + 32 > gfx.Length)
                continue;
            for (int y = 0; y < 8; y++)
            {
                int p0 = gfx[b + y * 2], p1 = gfx[b + y * 2 + 1], p2 = gfx[b + 16 + y * 2], p3 = gfx[b + 16 + y * 2 + 1];
                for (int x = 0; x < 8; x++)
                {
                    int s = 7 - x;
                    int v = (p0 >> s & 1) | (p1 >> s & 1) << 1 | (p2 >> s & 1) << 2 | (p3 >> s & 1) << 3;
                    px[((t >> 1) * 8 + y) * 16 + (t & 1) * 8 + x] = colors[v];
                }
            }
        }
        return px;
    }

    /// <summary>A BGR555 color as RGBA (0xAABBGGRR, opaque), each 5-bit channel spread over 8 bits as the screen shows it.</summary>
    public static uint Rgba(int c)
    {
        uint r = (uint)(c & 31), g = (uint)(c >> 5 & 31), b = (uint)(c >> 10 & 31);
        r = r << 3 | r >> 2; g = g << 3 | g >> 2; b = b << 3 | b >> 2;
        return 0xff000000u | b << 16 | g << 8 | r;
    }
}
