namespace Triforge.ZeldaGame;

/// <summary>
/// OAM buffer helpers from sprite.h, with C pointer semantics.
/// An "OamEnt *oam" in the C code is represented by the entry's byte address in g_ram
/// (oam_buf = 0x800, 4 bytes per entry, 128 entries); "oam++" is "oam += 4" and
/// "oam - oam_buf" is "(oam - oam_buf) >> 2". bytewise_extended_oam is at 0xA20.
/// Callers keep their own local oam address exactly like the C keeps a local pointer:
/// these helpers never read or modify oam_cur_ptr / oam_ext_cur_ptr.
/// </summary>
public static class Oam
{
    public const int oam_buf = 0x800;
    private const int bytewise_extended_oam = 0xA20;

    /// <summary>C: OamEnt *GetOamCurPtr() { return (OamEnt *)&g_ram[oam_cur_ptr]; }</summary>
    public static int GetOamCurPtr() => Ram.oam_cur_ptr;

    public static void SetOamHelper0(int oam, ushort x, ushort y, byte charnum, byte flags, byte big)
    {
        RecordTrueX(oam, x);
        Ram.g_ram[oam + 0] = (byte)x;
        Ram.g_ram[oam + 1] = (ushort)(y + 0x10) < 0x100 && !OffView(x) ? (byte)y : (byte)0xf0;
        Ram.g_ram[oam + 2] = charnum;
        Ram.g_ram[oam + 3] = flags;
        Ram.g_ram[bytewise_extended_oam + ((oam - oam_buf) >> 2)] = (byte)(big | (x >> 8 & 1));
    }

    public static void SetOamHelper1(int oam, ushort x, byte y, byte charnum, byte flags, byte big)
    {
        RecordTrueX(oam, x);
        Ram.g_ram[oam + 0] = (byte)x;
        Ram.g_ram[oam + 1] = OffView(x) ? (byte)0xf0 : y;
        Ram.g_ram[oam + 2] = charnum;
        Ram.g_ram[oam + 3] = flags;
        Ram.g_ram[bytewise_extended_oam + ((oam - oam_buf) >> 2)] = (byte)(big | (x >> 8 & 1));
    }

    /// <summary>
    /// Port customisation (wide view): true when a sprite tile at screen x (16-bit, relative to BG2HOFS) is well
    /// outside the visible picture. The OAM only keeps 9 bits of x, so such a tile could otherwise wrap around
    /// and show up on the opposite side of a wide view; it is hidden instead. Always false for the C behavior.
    /// </summary>
    /// <summary>
    /// Port customisation (wide view): remembers the full x of an OAM entry for the PPU, which can then place
    /// it on a picture wider than the 512 pixels a 9-bit OAM x covers. No effect for the C behavior.
    /// </summary>
    public static void RecordTrueX(int oam, ushort x)
    {
        var ppu = ZeldaRtl.Env.ppu;
        int i = (oam - oam_buf) >> 2;
        if (ppu == null || !ppu.spriteWrapCentered || (uint)i >= 128)
            return;
        ppu.oamTrueX[i] = (short)x;
        ppu.oamTrueXStamp[i] = ppu.oamStamp;
    }

    /// <summary>
    /// The x an OAM entry (index <paramref name="i"/>, 9-bit x <paramref name="x9"/>) is shown at, as the PPU places it:
    /// its true x when recorded (wide view), else wrapped around the view's centre (wide view) or at 256 (the C).
    /// </summary>
    public static int ShownX(int i, int x9)
    {
        var ppu = ZeldaRtl.Env.ppu;
        if (ppu == null || !ppu.spriteWrapCentered)
            return x9 >= 256 + (ppu?.extraLeftRight ?? 0) ? x9 - 512 : x9;
        if ((uint)i < 128 && ppu.oamTrueXStamp[i] == ppu.oamStamp && (ppu.oamTrueX[i] & 0x1ff) == x9)
            return ppu.oamTrueX[i];
        int centre = ppu.viewShiftX + (256 + ppu.extraRightCur - ppu.extraLeftCur) / 2;
        return ((x9 - (centre - 256)) & 0x1ff) + (centre - 256);
    }

    /// <summary>Same test for a sprite's position: true when none of its tiles can be in the visible picture.</summary>
    public static bool SpriteOffView(ushort x)
    {
        var ppu = ZeldaRtl.Env.ppu;
        if (ppu == null || !ppu.spriteWrapCentered)
            return false;
        int rx = (short)x;
        return rx < ppu.viewShiftX - ppu.extraLeftCur - 48 || rx >= ppu.viewShiftX + 256 + ppu.extraRightCur + 32;
    }

    public static bool OffView(ushort x)
    {
        var ppu = ZeldaRtl.Env.ppu;
        if (ppu == null || !ppu.spriteWrapCentered)
            return false;
        int rx = (short)x;
        return rx < ppu.viewShiftX - ppu.extraLeftCur - 48 || rx >= ppu.viewShiftX + 256 + ppu.extraRightCur + 16;
    }

    public static void SetOamPlain(int oam, byte x, byte y, byte charnum, byte flags, byte big)
    {
        Ram.g_ram[oam + 0] = x;
        Ram.g_ram[oam + 1] = y;
        Ram.g_ram[oam + 2] = charnum;
        Ram.g_ram[oam + 3] = flags;
        Ram.g_ram[bytewise_extended_oam + ((oam - oam_buf) >> 2)] = big;
    }
}
