using Triforge.Api;
using Triforge.ZeldaGame;

namespace Triforge.Editor.Engine;

/// <summary>
/// The database's "as in the original game": a sheet, a palette, a graphics set read from the game data the open one was
/// made from (rom.json's base, back to one never edited; else the open one as it is on the disk).
/// </summary>
internal static class OriginalData
{
    /// <summary>A sheet's bytes as the game decompresses them from that game data (null: none).</summary>
    public static byte[] SheetRaw(GameDataFile f, SheetKind kind, int index)
    {
        var all = GameDataFile.Unpack(f.Get(kind == SheetKind.Sprite ? "kSprGfx" : "kBgGfx"));
        if (index < 0 || index >= all.Count) return null;
        var e = all[index];
        // (LoadGfx.Decomp_spr: the first sheets, and those of 0x600 bytes below 103, are kept as they are)
        if (kind == SheetKind.Sprite && (index < 12 || index < 103 && e.Length == 0x600)) return e.ToArray();
        var dst = new byte[0x2000];
        int n = LoadGfx.Decompress(dst, 0, e, 0);
        return kind == SheetKind.Sprite ? dst[..n] : dst[..Math.Min(n, 0x600)];
    }

    /// <summary>A palette's colours (RGBA) from that game data.</summary>
    public static uint[] Palette(GameDataFile f, string name, int count)
    {
        var b = f.Get(name);
        return Enumerable.Range(0, count).Select(i => i * 2 + 1 < b.Length ? GameSheets.FromSnes(b[i * 2] | b[i * 2 + 1] << 8) : 0u).ToArray();
    }

    /// <summary>A sprite graphics set's four sheets: that game data's own table (its version tables), else the C's.</summary>
    public static int[] SpriteSet(string assetsFile, int set)
    {
        var t = TablesFile.Read(Path.ChangeExtension(assetsFile, ".tables"));
        if (t.Tables.TryGetValue("kSpriteTilesets", out var own) && own.Length == SpriteSetsModel.Count * 4)
            return Enumerable.Range(0, 4).Select(k => (int)own[set * 4 + k]).ToArray();
        return Enumerable.Range(0, 4).Select(k => (int)LoadGfx.kSpriteTilesetsC[set, k]).ToArray();
    }
}
