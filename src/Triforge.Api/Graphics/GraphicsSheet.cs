using System;

namespace Triforge.Api;

/// <summary>
/// A graphic of the game a mod can change and give back: a sheet, a palette, Link's look, the font, a button's
/// picture. Each also has its own ways to read and to change it.
/// </summary>
public interface IGraphic
{
    /// <summary>A name to show or to log ("sprite sheet 0x5E", "kPalette_MainSpr", "Link").</summary>
    string Name { get; }

    /// <summary>A mod changed it.</summary>
    bool IsChanged { get; }

    /// <summary>The game's own back.</summary>
    void Reset();
}

/// <summary>What a graphics sheet holds.</summary>
public enum SheetKind
{
    /// <summary>Sprites' tiles: enemies, people, items, effects, the HUD's and menus' pieces.</summary>
    Sprite,
    /// <summary>Scenery tiles: the rooms' and the world's.</summary>
    Background,
}

/// <summary>
/// One of the game's graphics sheets, shown here as a picture 128 pixels wide (16 tiles of 8 x 8 a row): most are 64
/// tiles in 3 bits (8 colors, 0 transparent: 128 x 32); the HUD's and menus' (sprite sheets 0x67-0x6B, the words
/// drawn there among them) are 128 tiles in 2 bits (4 colors: 128 x 64). The game loads the sheets of a place into
/// the screen's memory when it comes in: a change shows from the next place, room or area loaded.
/// <code>
/// var sheet = Game.Graphics.SpriteSheets[SpriteSheetId.LinkSwords];
/// var colors = new uint[8];                          // 8 colors, [0] unused (transparent)
/// ModImage picture = sheet.Picture(colors);
/// sheet.Replace(picture, colors);                    // each pixel to the nearest of the colors
/// sheet.Reset();
/// </code>
/// </summary>
public sealed class GraphicsSheet : IGraphic
{
    private bool _changed;

    internal GraphicsSheet(SheetKind kind, int index)
    {
        Kind = kind;
        Index = index;
    }

    /// <summary>A sprites' sheet or a scenery's sheet.</summary>
    public SheetKind Kind { get; }

    /// <summary>Its number among the game's sheets of its kind.</summary>
    public int Index { get; }

    /// <summary>Its kind and its name among the game's sheets ("sprite sheet ..." or "background sheet ...").</summary>
    public string Name => Kind == SheetKind.Sprite ? $"sprite sheet {(SpriteSheetId)Index}" : $"background sheet {(BackgroundSheetId)Index}";

    /// <summary>A mod replaced its pixels and it was not reset since.</summary>
    public bool IsChanged => _changed;

    /// <summary>Bits a pixel: 3 (8 colors), or 2 for the HUD's and menus' sheets (4 colors).</summary>
    public int Bits => OriginalRaw.Length == 0x800 ? 2 : 3;

    /// <summary>The picture's height: 32, or 64 for a sheet of 2 bits a pixel.</summary>
    public int Height => Bits == 2 ? 64 : 32;

    /// <summary>Its bytes as the game has them decompressed (3 bits a pixel: 24 bytes a tile), a change included.</summary>
    public byte[] Raw => Kind == SheetKind.Sprite ? GraphicsRegistry.Instance.SpriteSheetRaw(Index) : GraphicsRegistry.Instance.BgSheetRaw(Index);

    /// <summary>The game's own bytes.</summary>
    public byte[] OriginalRaw => Kind == SheetKind.Sprite ? GraphicsRegistry.Instance.OriginalSpriteSheetRaw(Index) : GraphicsRegistry.Instance.OriginalBgSheetRaw(Index);

    /// <summary>Its pixels' color numbers (0-7, or 0-3 in 2 bits; 0 transparent), 128 x <see cref="Height"/>, row by row.</summary>
    public byte[] Indexes => Decode(Raw);

    /// <summary>The game's own pixels' color numbers.</summary>
    public byte[] OriginalIndexes => Decode(OriginalRaw);

    /// <summary>
    /// The sheet as a picture in <paramref name="colors"/> (8 RGBA colors, 4 in 2 bits; [0] unused: transparent; null: greys),
    /// cut in frames of <paramref name="frameWidth"/> x <paramref name="frameHeight"/> (0: the whole sheet).
    /// </summary>
    public ModImage Picture(uint[] colors = null, int frameWidth = 0, int frameHeight = 0) =>
        Paint(Indexes, colors, frameWidth, frameHeight);

    /// <summary>The game's own sheet as a picture.</summary>
    public ModImage OriginalPicture(uint[] colors = null, int frameWidth = 0, int frameHeight = 0) =>
        Paint(OriginalIndexes, colors, frameWidth, frameHeight);

    /// <summary>New pixels: color numbers (0-7, or 0-3 in 2 bits), 128 x <see cref="Height"/>, row by row.</summary>
    public void Replace(byte[] indexes)
    {
        if (indexes == null || indexes.Length != 128 * Height)
            throw new ArgumentException($"this sheet is 128 x {Height} color numbers", nameof(indexes));
        var raw = OriginalRaw;
        Encode(indexes, raw);
        ReplaceRaw(raw);
    }

    /// <summary>
    /// New pixels from a picture of 128 x <see cref="Height"/>: each pixel to the nearest of <paramref name="colors"/>
    /// (8, or 4 in 2 bits; [0] unused), a transparent one (alpha under half) to 0.
    /// </summary>
    public void Replace(ModImage picture, uint[] colors)
    {
        ArgumentNullException.ThrowIfNull(picture);
        if (picture.Width != 128 || picture.Height != Height)
            throw new ArgumentException($"this sheet's picture is 128 x {Height}", nameof(picture));
        int n = 1 << Bits;
        if (colors == null || colors.Length < n)
            throw new ArgumentException($"{n} colors, [0] unused", nameof(colors));
        var px = picture.GetPixels();
        var idx = new byte[px.Length];
        for (int i = 0; i < px.Length; i++)
            idx[i] = (px[i] >> 24) < 0x80 ? (byte)0 : Nearest(px[i], colors, n);
        Replace(idx);
    }

    /// <summary>New bytes as the game has them (the same size as <see cref="Raw"/>).</summary>
    public void ReplaceRaw(byte[] raw)
    {
        ArgumentNullException.ThrowIfNull(raw);
        if (Kind == SheetKind.Sprite)
            GraphicsRegistry.Instance.ReplaceSpriteSheet(Index, raw);
        else
            GraphicsRegistry.Instance.ReplaceBgSheet(Index, raw);
        _changed = true;
    }

    /// <summary>The game's own pixels back.</summary>
    public void Reset()
    {
        if (Kind == SheetKind.Sprite)
            GraphicsRegistry.Instance.ReplaceSpriteSheet(Index, null);
        else
            GraphicsRegistry.Instance.ReplaceBgSheet(Index, null);
        _changed = false;
    }

    /// <summary>Its <see cref="Name"/>.</summary>
    public override string ToString() => Name;

    // ---- 3 bits a pixel: a tile is 16 bytes of two planes (two a row), then 8 of the third; 2 bits: the 16 bytes alone ----

    internal static byte[] Decode(byte[] raw)
    {
        if (raw.Length == 0x800)
        {
            var two = new byte[128 * 64];
            for (int t = 0; t < 128; t++)
            {
                int o = t * 16, tx = (t & 15) * 8, ty = (t >> 4) * 8;
                for (int y = 0; y < 8; y++)
                {
                    byte p0 = raw[o + y * 2], p1 = raw[o + y * 2 + 1];
                    for (int x = 0; x < 8; x++)
                    {
                        int bit = 7 - x;
                        two[(ty + y) * 128 + tx + x] = (byte)((p0 >> bit & 1) | (p1 >> bit & 1) << 1);
                    }
                }
            }
            return two;
        }
        var idx = new byte[128 * 32];
        for (int t = 0; t < 64 && t * 24 + 24 <= raw.Length; t++)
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
        return idx;
    }

    private static void Encode(byte[] idx, byte[] raw)
    {
        if (raw.Length == 0x800)
        {
            for (int t = 0; t < 128; t++)
            {
                int o = t * 16, tx = (t & 15) * 8, ty = (t >> 4) * 8;
                for (int y = 0; y < 8; y++)
                {
                    int p0 = 0, p1 = 0;
                    for (int x = 0; x < 8; x++)
                    {
                        int v = idx[(ty + y) * 128 + tx + x] & 3, bit = 7 - x;
                        p0 |= (v & 1) << bit;
                        p1 |= (v >> 1 & 1) << bit;
                    }
                    raw[o + y * 2] = (byte)p0;
                    raw[o + y * 2 + 1] = (byte)p1;
                }
            }
            return;
        }
        for (int t = 0; t < 64 && t * 24 + 24 <= raw.Length; t++)
        {
            int o = t * 24, tx = (t & 15) * 8, ty = (t >> 4) * 8;
            for (int y = 0; y < 8; y++)
            {
                int p0 = 0, p1 = 0, p2 = 0;
                for (int x = 0; x < 8; x++)
                {
                    int v = idx[(ty + y) * 128 + tx + x] & 7, bit = 7 - x;
                    p0 |= (v & 1) << bit;
                    p1 |= (v >> 1 & 1) << bit;
                    p2 |= (v >> 2 & 1) << bit;
                }
                raw[o + y * 2] = (byte)p0;
                raw[o + y * 2 + 1] = (byte)p1;
                raw[o + 16 + y] = (byte)p2;
            }
        }
    }

    private static readonly uint[] kGreys =
        { 0, 0xff202020, 0xff484848, 0xff707070, 0xff989898, 0xffc0c0c0, 0xffe0e0e0, 0xfff8f8f8 };

    private static readonly uint[] kGreys2 = { 0, 0xff303030, 0xff909090, 0xfff8f8f8 };

    private static ModImage Paint(byte[] idx, uint[] colors, int fw, int fh)
    {
        int h = idx.Length / 128, n = h == 64 ? 4 : 8;
        colors ??= n == 4 ? kGreys2 : kGreys;
        if (colors.Length < n)
            throw new ArgumentException($"{n} colors, [0] unused", nameof(colors));
        var px = new uint[idx.Length];
        for (int i = 0; i < idx.Length; i++)
            px[i] = idx[i] == 0 ? 0u : colors[idx[i]] | 0xff000000u;
        return new ModImage(128, h, px, fw, fh);
    }

    private static byte Nearest(uint c, uint[] colors, int n)
    {
        int best = 1, bestD = int.MaxValue;
        for (int i = 1; i < n; i++)
        {
            int dr = (int)(c & 0xff) - (int)(colors[i] & 0xff), dg = (int)(c >> 8 & 0xff) - (int)(colors[i] >> 8 & 0xff),
                db = (int)(c >> 16 & 0xff) - (int)(colors[i] >> 16 & 0xff), d = dr * dr + dg * dg + db * db;
            if (d < bestD) { bestD = d; best = i; }
        }
        return (byte)best;
    }
}

/// <summary>The game's sheets of one kind, each by its name (<see cref="GraphicsRegistry.SpriteSheets"/>,
/// <see cref="GraphicsRegistry.BackgroundSheets"/>).</summary>
public sealed class SheetList<TId> : System.Collections.Generic.IReadOnlyList<GraphicsSheet> where TId : struct, System.Enum
{
    private readonly System.Collections.Generic.IReadOnlyList<GraphicsSheet> _all;

    internal SheetList(System.Collections.Generic.IReadOnlyList<GraphicsSheet> all) => _all = all;

    /// <summary>A sheet of the game's.</summary>
    public GraphicsSheet this[TId id] => At(System.Convert.ToInt32(id));

    /// <summary>A sheet by the name a data file writes (<typeparamref name="TId"/>'s), or null.</summary>
    public GraphicsSheet Find(string name) => System.Enum.TryParse<TId>(name, true, out var id) && !char.IsDigit(name.Trim()[0]) ? this[id] : null;

    internal GraphicsSheet At(int index) => _all[index];
    GraphicsSheet System.Collections.Generic.IReadOnlyList<GraphicsSheet>.this[int index] => _all[index];

    /// <summary>How many sheets.</summary>
    public int Count => _all.Count;

    /// <summary>Walks the sheets in the game's order.</summary>
    public System.Collections.Generic.IEnumerator<GraphicsSheet> GetEnumerator() => _all.GetEnumerator();
    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
}
