using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.Assets;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// The overworld's map. An area is drawn from 16 x 16 pixel tiles (the game's map16 tiles: grass, trees, rocks,
/// walls, doors... 3752 of them, each with its look and its collision). Mods change any tile of any area: the
/// game then draws it and Link collides with it as with its own (bushes cut, rocks lifted, doors entered with
/// <see cref="EntranceRegistry.AddOverworldDoor"/>). Changes show the next time the area is loaded.
/// Positions are in tiles from the area's top left: 0-31 for a small area, 0-63 for a large one (four screens);
/// the area is the top left (parent) one of a large area, plus 0x40 in the Dark World.
/// </summary>
public sealed partial class OverworldMap
{
    /// <summary>The one OverworldMap (<c>Game</c> gives it).</summary>
    internal static readonly OverworldMap Instance = new();

    private OverworldMap() { }

    private readonly Dictionary<int, Dictionary<int, ushort>> s_patches = new();

    /// <summary>Puts map16 tile <paramref name="tile"/> at (x, y) of an area.</summary>
    /// <summary>A tile by name (<see cref="OverworldTile"/>).</summary>
    public void SetTile(AreaId area, int x, int y, OverworldTile tile) => SetTile(area, x, y, (int)tile);

    /// <summary>Puts a map16 tile at (x, y) of an area (16-pixel tiles from its top left).</summary>
    public void SetTile(AreaId area, int x, int y, int tile)
    {
        Check((int)area, x, y);
        if (!s_patches.TryGetValue((int)area, out var p))
        {
            s_patches[(int)area] = p = new Dictionary<int, ushort>();
            ModHost.World.OverworldDecoded ??= OnDecoded;
        }
        p[y * 64 + x] = (ushort)tile;
        TilesVersion++;
    }

    /// <summary>Counts every change of the mods' tiles (SetTile, ResetTile): the world map's picture made again when it moves.</summary>
    internal int TilesVersion { get; private set; }

    /// <summary>Puts a block of tiles (rows of map16 tiles) with its top left at (x, y).</summary>
    public void SetTiles(AreaId area, int x, int y, int[,] tiles)
    {
        for (int r = 0; r < tiles.GetLength(0); r++)
            for (int c = 0; c < tiles.GetLength(1); c++)
                SetTile(area, x + c, y + r, tiles[r, c]);
    }

    private readonly Dictionary<int, List<(int X, int Y, byte Type)>> s_sprites = new();

    /// <summary>
    /// Puts one of the game's sprites (an overlord: (SpriteId)(0xF3 + n - 1)) at tile (x, y) of one of the game's areas
    /// (a large one's top left), loaded with the area's own as Link comes near, from the next time the area loads. Its
    /// graphics must be in the area's sprite set to look right.
    /// </summary>
    public void AddSprite(AreaId area, int x, int y, SpriteId type)
    {
        Check((int)area, x, y);
        if (!s_sprites.TryGetValue((int)area, out var l)) s_sprites[(int)area] = l = new();
        l.RemoveAll(s => s.X == x && s.Y == y);
        l.Add((x, y, (byte)type));
    }

    /// <summary>Takes away the sprite AddSprite put at tile (x, y) of an area.</summary>
    public void RemoveSprite(AreaId area, int x, int y)
    {
        if (s_sprites.TryGetValue((int)area, out var l)) l.RemoveAll(s => s.X == x && s.Y == y);
    }

    private readonly HashSet<(int Area, int X, int Y)> s_hidden = new();

    /// <summary>Takes away the game's own sprite at tile (x, y) of an area (all its story steps), from the
    /// next time the area loads; <see cref="ShowGameSprite"/> gives it back.</summary>
    public void HideGameSprite(AreaId area, int x, int y)
    {
        Check((int)area, x, y);
        s_hidden.Add(((int)area, x, y));
    }

    /// <summary>Gives back a game sprite <see cref="HideGameSprite"/> took away.</summary>
    public void ShowGameSprite(AreaId area, int x, int y) => s_hidden.Remove(((int)area, x, y));

    internal bool IsGameSpriteHidden(int area, int x, int y) => s_hidden.Count != 0 && s_hidden.Contains((area, x, y));

    // The game's overworld sprite loading (Overworld_LoadSprites): the mods' sprites of the area, null when none.
    internal List<(int X, int Y, byte Type)> ExtraSprites(int area) =>
        s_sprites.TryGetValue(area, out var l) && l.Count > 0 ? l : null;

    private readonly Dictionary<int, byte[]> s_attrs = new();

    /// <summary>
    /// Gives an area (the game's area number, + 0x40 in the Dark World) its own behavior of the 512 small
    /// 8 x 8 tiles its map16 tiles are made of (what kMap8DataToTileAttr gives: wall, floor, water, ledge...), in place of
    /// the game's for every area; null gives the game's back.
    /// </summary>
    public void SetTileAttributes(AreaId area, byte[] attributes)
    {
        if (attributes != null && attributes.Length != 512)
            throw new ArgumentException("512 attributes, one a map8 tile", nameof(attributes));
        if (attributes == null)
            s_attrs.Remove((int)area);
        else
            s_attrs[(int)area] = (byte[])attributes.Clone();
        ModHost.World.AreaTileAttr = s_attrs.Count == 0 ? null : a => s_attrs.TryGetValue(a, out var t) ? t : null;
    }

    /// <summary>Gives back the game's own tile at (x, y).</summary>
    public void ResetTile(AreaId area, int x, int y)
    {
        if (s_patches.TryGetValue((int)area, out var p) && p.Remove(y * 64 + x))
            TilesVersion++;
    }

    /// <summary>A mod's tile at (x, y) of an area (SetTile), or -1 for none.</summary>
    internal int PatchedTile(int area, int x, int y) =>
        s_patches.TryGetValue(area, out var p) && p.TryGetValue(y * 64 + x, out var t) ? t : -1;

    /// <summary>The area loaded now (its top left one if large), null indoors.</summary>
    public AreaId? CurrentArea => player_is_indoors != 0 ? null : (AreaId)overworld_screen_index;

    /// <summary>
    /// The tile at (x, y) of the area loaded now, as the game sees it (mods' tiles included); 0-63, or up to the
    /// area's size for a mod's area larger than 2 x 2 cells.
    /// </summary>
    public int GetTile(int x, int y)
    {
        int w = OwBigArea.TilesWide, h = OwBigArea.TilesHigh;
        if (w != 0)
        {
            if ((uint)x >= w || (uint)y >= h)
                throw new ArgumentOutOfRangeException(nameof(x), $"The area is {w} x {h} tiles");
            return OwBigArea.GetTile(x, y);
        }
        if ((uint)x >= 64 || (uint)y >= 64)
            throw new ArgumentOutOfRangeException(nameof(x));
        return Get_dung_bg2(y * 64 + x);
    }

    /// <summary>
    /// The tile at a place of the world Link is in (world pixels, as <c>Game.Link.X</c>): the area's own, and with the
    /// open world those of the areas around it too. -1: not known (past the area, a mod's world, indoors).
    /// </summary>
    public int TileAt(int x, int y)
    {
        if (player_is_indoors != 0 || ModWorldRegistry.Instance.Current != null || overworld_area_index >= 0x80)
            return -1;
        if (OpenWorld.TryRead(x, y, out ushort tile))
            return tile;
        int area = overworld_area_index, tx = x - (area & 7) * 512 >> 4, ty = y - (area >> 3 & 7) * 512 >> 4, size = overworld_area_is_big != 0 ? 64 : 32;
        return (uint)tx < (uint)size && (uint)ty < (uint)size ? Get_dung_bg2(ty * 64 + tx) : -1;
    }

    /// <summary>
    /// All tiles of the area loaded now (rows of tiles: 64 x 64, or the whole of a mod's area larger than 2 x 2
    /// cells): handy to copy a door, a house...
    /// </summary>
    public int[,] Snapshot()
    {
        int w = OwBigArea.TilesWide, h = OwBigArea.TilesHigh;
        if (w != 0)
        {
            var b = new int[h, w];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    b[y, x] = OwBigArea.GetTile(x, y);
            return b;
        }
        var t = new int[64, 64];
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
                t[y, x] = Get_dung_bg2(y * 64 + x);
        return t;
    }

    private void Check(int area, int x, int y)
    {
        if ((uint)area > 0xff) throw new ArgumentOutOfRangeException(nameof(area));
        if ((uint)x >= 64 || (uint)y >= 64) throw new ArgumentOutOfRangeException(nameof(x), "Tiles go from 0 to 63");
    }

    // ---------------------------------------------------------------- for map editors

    private readonly ushort[] s_base = new ushort[64 * 64];
    private bool s_hasBase;

    /// <summary>Keeps, from now on, each area's tiles as the game decoded them before the mods' tiles (BaseTile).</summary>
    public void KeepBase() => ModHost.World.OverworldDecoded ??= OnDecoded;

    /// <summary>The tile at (x, y) of the area loaded now as its map gives it, before any mod's tile (-1: unknown, KeepBase
    /// not called before it loaded, or an area larger than 2 x 2 cells).</summary>
    public int BaseTile(int x, int y) => s_hasBase && (uint)x < 64 && (uint)y < 64 ? s_base[y * 64 + x] : -1;

    /// <summary>The number of map16 tiles (the game's 3752).</summary>
    public int Map16Count => (int)(GetAssetSize(kMap16ToMap8_idx) / 8);

    /// <summary>
    /// A map16 tile drawn at once at (x, y) of the area Link is in (16-pixel tiles from its top left), as the game
    /// draws a bush lifted: on the screen and in the area's tile grid until Link leaves it (<see cref="SetTile"/>
    /// keeps a tile for good). Nothing while Link is indoors.
    /// </summary>
    public void ShowTile(int x, int y, int tile)
    {
        if (player_is_indoors != 0) return;
        int wx = (overworld_area_index & 7) * 512 + x * 16, wy = ((overworld_area_index & 0x3f) >> 3) * 512 + y * 16;
        ushort pos = (ushort)(((wy - overworld_offset_base_y) & overworld_offset_mask_y) * 8 | (((wx >> 3) - overworld_offset_base_x) & overworld_offset_mask_x));
        Overworld.Overworld_DrawMap16_Persist(pos, (ushort)tile);
    }

    /// <summary>
    /// A map16 tile as the area loaded now shows it: its four 8 x 8 parts from the background's graphics and colors
    /// in video memory (another area's tiles look wrong until that area is loaded). 16 x 16, true colors.
    /// </summary>
    public ModImage Map16Picture(int tile)
    {
        var ppu = ZeldaRtl.Env.ppu;
        int baseAdr = ppu.bgLayer[1].tileAdr;
        var px = new uint[256];
        for (int q = 0; q < 4; q++)
        {
            int w = GetAssetU16(kMap16ToMap8_idx, (tile & 0xfff) * 4 + q);
            int ch = w & 0x3ff, pal = w >> 10 & 7;
            bool h = (w & 0x4000) != 0, v = (w & 0x8000) != 0;
            int ox = (q & 1) * 8, oy = (q >> 1) * 8;
            for (int y = 0; y < 8; y++)
            {
                int row = v ? 7 - y : y;
                ushort p01 = ppu.vram[(baseAdr + ch * 16 + row) & 0x7fff], p23 = ppu.vram[(baseAdr + ch * 16 + 8 + row) & 0x7fff];
                for (int x = 0; x < 8; x++)
                {
                    int bit = h ? x : 7 - x;
                    int i = (p01 >> bit & 1) | (p01 >> (8 + bit) & 1) << 1 | (p23 >> bit & 1) << 2 | (p23 >> (8 + bit) & 1) << 3;
                    ushort c = i == 0 ? ppu.cgram[0] : ppu.cgram[pal * 16 + i];
                    px[(oy + y) * 16 + ox + x] = 0xff000000u | (uint)(c >> 10 & 31) * 255 / 31 << 16 | (uint)(c >> 5 & 31) * 255 / 31 << 8 | (uint)(c & 31) * 255 / 31;
                }
            }
        }
        return new ModImage(16, 16, px);
    }

    /// <summary>
    /// The map16 tiles of one of the game's overworld screens (0-0x3F the Light World, 0x40-0x7F the Dark
    /// World, 0x80+ the special ones) as the game's map data holds them: 32 x 32 tiles (512 x 512 pixels), without
    /// the mods' tiles, without loading it (the game's memory is not touched).
    /// </summary>
    public int[,] GameScreenMap(AreaId screen)
    {
        var hi = Decompress(kOverworld_Hibytes_Comp((int)screen));
        var lo = Decompress(kOverworld_Lobytes_Comp((int)screen));
        var r = new int[32, 32];
        for (int j = 0; j < 16; j++)
            for (int i = 0; i < 16; i++)
            {
                int input = (lo[j * 16 + i] | hi[j * 16 + i] << 8) * 2;   // as Overworld_ParseMap32Definition
                int a = input & ~7, x = (a >> 1) + (a >> 2), slot = input & 7;
                r[j * 2, i * 2] = Map32Part(kMap32ToMap16_0_idx, x, slot);
                r[j * 2, i * 2 + 1] = Map32Part(kMap32ToMap16_1_idx, x, slot);
                r[j * 2 + 1, i * 2] = Map32Part(kMap32ToMap16_2_idx, x, slot);
                r[j * 2 + 1, i * 2 + 1] = Map32Part(kMap32ToMap16_3_idx, x, slot);
            }
        return r;
    }

    // four screens (else one)
    internal static bool IsLarge(AreaId area) => (int)area < 0x80 && GetAssetU8(kOverworldMapIsSmall_idx, (int)area & 0x3f) == 0;

    // The areas' maps already made, for who asks one tile after the other (the game data they are of with them: other
    // data loaded, they are made again). Never handed out: GameAreaMap gives its own copy.
    private readonly Dictionary<AreaId, int[,]> _known = new();
    private byte[] _knownOf;

    internal int[,] KnownAreaMap(AreaId area)
    {
        var data = GetAssetPtr(kMap32ToMap16_0_idx);
        lock (_known)
        {
            if (!ReferenceEquals(data, _knownOf))
            {
                _known.Clear();
                _knownOf = data;
            }
            if (!_known.TryGetValue(area, out var map))
                _known[area] = map = GameAreaMap(area);
            return map;
        }
    }

    /// <summary>A whole game area's map (its four screens for a large one: 64 x 64), as <see cref="GameScreenMap"/>.</summary>
    public int[,] GameAreaMap(AreaId area)
    {
        if (!IsLarge(area)) return GameScreenMap(area);
        var r = new int[64, 64];
        for (int q = 0; q < 4; q++)
        {
            var m = GameScreenMap((AreaId)((int)area + (q & 1) + (q >> 1) * 8));
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                    r[(q >> 1) * 32 + y, (q & 1) * 32 + x] = m[y, x];
        }
        return r;
    }

    /// <summary>Which of the game's tile sets an area draws with (its aux tile theme; the Dark World's areas
    /// also differ by their main one): two areas with the same show the same tiles alike.</summary>
    public int GameAreaLook(AreaId area) => ((int)area & 0x40) << 2 | GetAssetU8(kOverworldAuxTileThemeIndexes_idx, (int)area);

    // map16_decode_N[slot] of a map32 entry: its 4 low bytes, then 2 bytes of 4-bit high parts.
    private int Map32Part(int asset, int x, int slot)
    {
        byte[] d = GetAssetPtr(asset);
        int o = GetAssetOffset(asset) + x;
        return slot switch
        {
            0 => d[o] | (d[o + 4] >> 4) << 8,
            2 => d[o + 1] | (d[o + 4] & 0xf) << 8,
            4 => d[o + 2] | (d[o + 5] >> 4) << 8,
            _ => d[o + 3] | (d[o + 5] & 0xf) << 8,
        };
    }

    // Decompress_bank02 into a buffer of its own.
    private byte[] Decompress(MemBlk blk)
    {
        var dst = new byte[0x800];
        byte[] src = blk.ptr;
        int s = blk.offset, d = 0;
        for (; ; )
        {
            byte cmd = src[s++];
            if (cmd == 0xff) return dst;
            int len;
            if ((cmd & 0xe0) != 0xe0) { len = (cmd & 0x1f) + 1; cmd &= 0xe0; }
            else { len = src[s++]; len += ((cmd & 3) << 8) + 1; cmd = (byte)((cmd << 3) & 0xe0); }
            if (cmd == 0) for (int i = 0; i < len; i++) dst[d++] = src[s++];
            else if ((cmd & 0x80) != 0)
            {
                int offs = src[s++] << 8;
                offs |= src[s++];
                for (int i = 0; i < len; i++) dst[d++] = dst[offs++];
            }
            else if ((cmd & 0x40) == 0) { byte v = src[s++]; for (int i = 0; i < len; i++) dst[d++] = v; }
            else if ((cmd & 0x20) == 0)
            {
                byte lo = src[s++], hi = src[s++];
                while (len > 0) { dst[d++] = lo; if (--len == 0) break; dst[d++] = hi; --len; }
            }
            else { byte v = src[s++]; for (int i = 0; i < len; i++) dst[d++] = v++; }
        }
    }

    /// <summary>What the game does with each 8 x 8 quarter of a map16 tile (its tile attribute: 0 floor, 1 wall,
    /// 8 / 9 water...), top left, top right, bottom left, bottom right.</summary>
    public int[] Map16Behaviors(int tile)
    {
        var r = new int[4];
        for (int q = 0; q < 4; q++)
            r[q] = GetAssetU8(kMap8DataToTileAttr_idx, GetAssetU16(kMap16ToMap8_idx, (tile & 0xfff) * 4 + q) & 0x1ff);
        return r;
    }

    // The game decoded an area's map16 grid (Overworld_DecompressAndDrawAllQuadrants): the tiles of the mod's
    // world Link is in, else the mods' tiles of the game's area.
    internal void OnDecoded(int area)
    {
        if (!OwBigArea.BufExt)
        {
            for (int i = 0; i < 64 * 64; i++)
                s_base[i] = (ushort)Get_dung_bg2(i);
            s_hasBase = true;
        }
        else
            s_hasBase = false;
        var world = ModWorldRegistry.Instance.Current;
        if (world != null)
        {
            // A world's tiles are kept by y * 256 + x (its areas may be larger than the 64 x 64 buffer).
            foreach (var (k, tile) in world.Tiles[area & 0x3f])
            {
                int x = k & 0xff, y = k >> 8;
                if (OwBigArea.BufExt)
                    OwBigArea.SetDecodedTile(x, y, tile);
                else if (x < 64 && y < 64)
                    Set_dung_bg2(y * 64 + x, tile);
            }
            return;
        }
        var p = s_patches.GetValueOrDefault(area);
        if (p == null)
            return;
        foreach (var (i, tile) in p)
            Set_dung_bg2(i, tile);
    }
}
