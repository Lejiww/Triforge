using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;

using Triforge.Modding;

namespace Triforge.Api;

// The game's own sprite graphics as pictures, read from the game's data at run time (nothing of the game is
// shipped with a mod): any enemy's or boss's tiles with any of the game's palettes, wherever the mod draws them
// (the game itself only has the graphics of the sprites of the place loaded). Recolor, cut, shrink them with
// ModImage's helpers and draw them from a mod's sprite (ModSpriteType).
// <para>A sheet: 64 tiles of 8 x 8 pixels in 3 bits (8 colors, 0 transparent), laid out 16 tiles per row: a
// 128 x 32 picture. The game loads 4 of them for the sprites of a place (its sprite set).</para>
public sealed partial class GraphicsRegistry
{
    private readonly Dictionary<int, byte[]> s_sheets = new();
    private readonly Dictionary<int, byte[]> s_bgSheets = new();
    private readonly Dictionary<int, byte[]> s_sprSheets = new();

    /// <summary>
    /// A sprite graphics sheet as the game has it (decompressed: 0x600 bytes for 64 tiles in 3 bits, 24 bytes each),
    /// a mod's replacement included.
    /// </summary>
    internal byte[] SpriteSheetRaw(int sheet) =>
        s_sprSheets.TryGetValue(sheet, out var own) ? (byte[])own.Clone() : OriginalSpriteSheetRaw(sheet);

    /// <summary>The game's own sprite sheet (the mods' replacements left out).</summary>
    internal byte[] OriginalSpriteSheetRaw(int sheet)
    {
        if (sheet < 0 || sheet > 255)
            throw new ArgumentOutOfRangeException(nameof(sheet));
        if (sheet < 12)
        {
            // the first sheets are kept as they are (the common sprites: 6, 7, the misc ones), not compressed
            var blk = Assets.kSprGfx(sheet);
            return blk.ptr == null ? Array.Empty<byte>() : blk.ptr[blk.offset..(blk.offset + blk.size)];
        }
        var hook = ModHost.World.SprSheet;
        ModHost.World.SprSheet = null;
        try
        {
            var raw = new byte[0x2000];
            int n = LoadGfx.Decomp_spr(raw, 0, sheet);
            return raw[..n];
        }
        finally { ModHost.World.SprSheet = hook; }
    }

    /// <summary>
    /// Replaces a sprite sheet (as <see cref="SpriteSheetRaw"/> gives it, the same size) wherever the game loads it,
    /// from the next time it does (a new place, room or area); null gives the game's back.
    /// </summary>
    internal void ReplaceSpriteSheet(int sheet, byte[] raw)
    {
        if (raw != null && raw.Length != OriginalSpriteSheetRaw(sheet).Length)
            throw new ArgumentException($"sprite sheet {sheet} is {OriginalSpriteSheetRaw(sheet).Length} bytes", nameof(raw));
        if (raw == null)
            s_sprSheets.Remove(sheet);
        else
            s_sprSheets[sheet] = (byte[])raw.Clone();
        s_sheets.Remove(sheet);
        ModHost.World.SprSheet = s_sprSheets.Count == 0 ? null : s => s_sprSheets.TryGetValue(s, out var r) ? r : null;
    }

    /// <summary>A background (scenery) graphics sheet of the game as it stores it decompressed: 64 tiles
    /// of 8 x 8 pixels in 3 bits, 24 bytes each (SNES 3bpp: 16 bytes of two planes, 8 of the third), 0x600 bytes.</summary>
    internal byte[] BgSheetRaw(int sheet)
    {
        var raw = new byte[0x2000];
        int n = LoadGfx.Decomp_bg(raw, 0, sheet);
        return raw[..Math.Min(n, 0x600)];
    }

    /// <summary>The game's own background sheet (the mods' replacements left out).</summary>
    internal byte[] OriginalBgSheetRaw(int sheet)
    {
        var hook = ModHost.World.BgSheet;
        ModHost.World.BgSheet = null;
        try { return BgSheetRaw(sheet); }
        finally { ModHost.World.BgSheet = hook; }
    }

    /// <summary>Replaces a background sheet (0x600 bytes, as <see cref="BgSheetRaw"/> gives it) wherever
    /// the game loads it, from the next time it does; null gives the game's back.</summary>
    internal void ReplaceBgSheet(int sheet, byte[] raw3bpp)
    {
        if (raw3bpp != null && raw3bpp.Length != 0x600)
            throw new ArgumentException("a sheet is 0x600 bytes", nameof(raw3bpp));
        if (raw3bpp == null)
            s_bgSheets.Remove(sheet);
        else
            s_bgSheets[sheet] = (byte[])raw3bpp.Clone();
        ModHost.World.BgSheet = s_bgSheets.Count == 0 ? null : s => s_bgSheets.TryGetValue(s, out var r) ? r : null;
    }

    /// <summary>The color indexes (0-7, 0 transparent) of a sprite sheet, 128 x 32, row by row (a mod's replacement included).</summary>
    internal byte[] SpriteSheetIndexes(int sheet)
    {
        if (sheet < 0 || sheet > 255)
            throw new ArgumentOutOfRangeException(nameof(sheet));
        if (s_sheets.TryGetValue(sheet, out var known))
            return (byte[])known.Clone();
        var raw = new byte[0x1000];
        var own = SpriteSheetRaw(sheet);
        Array.Copy(own, raw, Math.Min(0x600, own.Length));
        var idx = new byte[128 * 32];
        for (int t = 0; t < 64; t++)
        {
            int o = t * 24, tx = (t & 15) * 8, ty = (t >> 4) * 8;
            for (int y = 0; y < 8; y++)
            {
                byte p0 = raw[o + y * 2], p1 = raw[o + y * 2 + 1], p2 = raw[o + 16 + y];
                for (int x = 0; x < 8; x++)
                {
                    int bit = 7 - x;
                    idx[(ty + y) * 128 + tx + x] = (byte)((p0 >> bit & 1) | (p1 >> bit & 1) << 1 | (p2 >> bit & 1) << 2);
                }
            }
        }
        s_sheets[sheet] = idx;
        return (byte[])idx.Clone();
    }

    /// <summary>A sprite sheet in colors: <paramref name="colors"/>[1..7] for the indexes 1-7 (index 0 is transparent).</summary>
    internal ModImage SpriteSheet(int sheet, uint[] colors, int frameWidth = 0, int frameHeight = 0)
    {
        if (colors == null || colors.Length < 8)
            throw new ArgumentException("8 colors (the first one unused)", nameof(colors));
        var idx = SpriteSheetIndexes(sheet);
        var px = new uint[idx.Length];
        for (int i = 0; i < idx.Length; i++)
            px[i] = idx[i] == 0 ? 0u : colors[idx[i]] | 0xff000000u;
        return new ModImage(128, 32, px, frameWidth, frameHeight);
    }

    /// <summary>
    /// Colors of one of the game's palettes (an asset of <see cref="GameData.Assets"/>, e.g. "kPalette_SpriteAux1",
    /// "kPalette_MainSpr", "kPalette_SpriteAux3"): <paramref name="count"/> colors from color <paramref name="first"/>
    /// (the game's 15-bit colors), as opaque RGBA (0xAABBGGRR).
    /// </summary>
    internal uint[] Palette(string asset, int first, int count)
    {
        var b = GameData.Instance.Assets.Get(asset);
        if (first < 0 || count < 0 || (first + count) * 2 > b.Length)
            throw new ArgumentOutOfRangeException(nameof(first), $"{asset} holds {b.Length / 2} colors");
        var r = new uint[count];
        for (int i = 0; i < count; i++)
            r[i] = FromSnes(b[(first + i) * 2] | b[(first + i) * 2 + 1] << 8);
        return r;
    }

    /// <summary>
    /// The 8 colors a sprite palette row uses, as <see cref="SpriteSheet"/> takes them: [0] transparent, then the 7
    /// colors of <paramref name="asset"/> from color <paramref name="first"/> (the game stores the sprites' rows as 7).
    /// </summary>
    internal uint[] SpriteColors(string asset, int first)
    {
        var c = new uint[8];
        Array.Copy(Palette(asset, first, 7), 0, c, 1, 7);
        return c;
    }

    /// <summary>A game color (15 bits, 0bbbbbgggggrrrrr) as opaque RGBA.</summary>
    internal uint FromSnes(int c)
    {
        uint r = (uint)(c & 31), g = (uint)(c >> 5 & 31), b = (uint)(c >> 10 & 31);
        r = r << 3 | r >> 2; g = g << 3 | g >> 2; b = b << 3 | b >> 2;
        return 0xff000000u | b << 16 | g << 8 | r;
    }
}
