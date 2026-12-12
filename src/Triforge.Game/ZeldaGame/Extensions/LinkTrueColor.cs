namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding): Link's sheet in true colors. The game copies 32-byte tiles of its Link sheet (kLinkGraphics,
/// 4 bits a pixel) into VRAM every frame (NMI_DoUpdates); with a mod's true color sheet, the PPU draws those VRAM
/// tiles with the sheet's own colors (any of 32768, per pixel) instead of Link's palette. Same poses and animations
/// as the game's. Null: the palette, as the original.
/// </summary>
public static class LinkTrueColor
{
    /// <summary>By sheet tile (32 bytes of kLinkGraphics each): 64 pixels BGR555 | 0x8000 where opaque.</summary>
    public static ushort[][] Tiles;

    /// <summary>A copy of <paramref name="bytes"/> sheet bytes from <paramref name="srcOffset"/> to VRAM word <paramref name="dstWord"/>.</summary>
    public static void Map(int dstWord, int srcOffset, int bytes)
    {
        var ppu = ZeldaRtl.Env.ppu;
        if (ppu == null)
            return;
        ppu.trueColorTiles ??= new ushort[0x800][];
        for (int i = 0; i < bytes / 32; i++)
        {
            int src = srcOffset / 32 + i, dst = (dstWord >> 4) + i;
            ppu.trueColorTiles[dst & 0x7ff] = (uint)src < (uint)Tiles.Length ? Tiles[src] : null;
        }
    }

    /// <summary>
    /// Link's sword, shield and held items in true colors: by 32-byte tile of the WRAM graphics they are copied from
    /// (RamBase to RamBase + 0x3000: the sword at 0x9000, the shield at 0x9300, the items after), same format.
    /// </summary>
    public static ushort[][] RamTiles;
    public const int RamBase = 0x9000, RamSize = 0x3000;

    /// <summary>A copy of <paramref name="bytes"/> WRAM bytes from <paramref name="src"/> to VRAM word <paramref name="dstWord"/>.</summary>
    public static void MapRam(int dstWord, int src, int bytes)
    {
        var ppu = ZeldaRtl.Env.ppu;
        if (ppu == null)
            return;
        ppu.trueColorTiles ??= new ushort[0x800][];
        for (int i = 0; i < bytes / 32; i++)
        {
            int t = (src - RamBase) / 32 + i, dst = (dstWord >> 4) + i;
            ppu.trueColorTiles[dst & 0x7ff] = src >= RamBase && (uint)t < (uint)RamTiles.Length ? RamTiles[t] : null;
        }
    }

    /// <summary>No more true colors for Link's body: his palette again.</summary>
    public static void Clear()
    {
        Tiles = null;
        Reset();
    }

    /// <summary>No more true colors for his sword, shield and items.</summary>
    public static void ClearRam()
    {
        RamTiles = null;
        Reset();
    }

    // The PPU's map is made again by the next frame's copies (NMI_DoUpdates) for what still has true colors.
    private static void Reset()
    {
        if (ZeldaRtl.Env.ppu is { } ppu)
            ppu.trueColorTiles = null;
    }
}
