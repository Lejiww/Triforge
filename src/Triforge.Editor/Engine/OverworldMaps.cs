using Triforge.Api;
namespace Triforge.Editor.Engine;

/// <summary>
/// The overworld's maps of a game data, as the editor changes them, in the game's own way of holding them: each of the
/// 160 screens is 16 x 16 pieces of 32 x 32 pixels (kOverworld_Hibytes_Comp / Lobytes_Comp: each piece's number, its
/// high and low bytes, compressed), each piece four map16 tiles (kMap32ToMap16_0..3: 6 bytes for 4 pieces, as the
/// game's Overworld_ParseMap32Definition reads them). The editor works on map16 tiles: a changed piece takes the number
/// of a piece that already has those four tiles, else a new piece is added after the game's (the game's pieces never
/// change: every screen that uses them stays as it was). A screen changed is written uncompressed (the game's
/// compression's "copy" command), which the game reads as any other.
/// </summary>
public sealed class OverworldMaps
{
    private const int Screens = 160;
    private readonly GameDataFile _file;
    private readonly List<(int, int, int, int)> _pieces = new();
    private readonly Dictionary<(int, int, int, int), int> _pieceOf = new();
    private readonly int _gamePieces;
    private readonly List<byte[]> _hi, _lo;
    private readonly ushort[][] _screens = new ushort[Screens][];
    private readonly HashSet<int> _changedScreens = new();

    public OverworldMaps(GameDataFile file)
    {
        _file = file;
        var t = Enumerable.Range(0, 4).Select(j => file.Get("kMap32ToMap16_" + j)).ToArray();
        int groups = t[0].Length / 6;
        for (int g = 0; g < groups; g++)
            for (int s = 0; s < 4; s++)
            {
                var p = (Part(t[0], g, s), Part(t[1], g, s), Part(t[2], g, s), Part(t[3], g, s));
                _pieceOf.TryAdd(p, _pieces.Count);
                _pieces.Add(p);
            }
        _gamePieces = _pieces.Count;
        _hi = GameDataFile.Unpack(file.Get("kOverworld_Hibytes_Comp"));
        _lo = GameDataFile.Unpack(file.Get("kOverworld_Lobytes_Comp"));
        _origHi = _hi.ToList(); _origLo = _lo.ToList();
        _origTables = t;
        _origAssets = (file.Get("kOverworld_Hibytes_Comp"), file.Get("kOverworld_Lobytes_Comp"));
    }

    // as read: a screen back to its tiles is written with the file's own bytes, the pieces' tables too
    private readonly List<byte[]> _origHi, _origLo;
    private readonly byte[][] _origTables;
    private readonly (byte[] Hi, byte[] Lo) _origAssets;
    private readonly ushort[][] _origScreens = new ushort[Screens][];

    private ushort[] OriginalScreen(int s)
    {
        if (_origScreens[s] != null) return _origScreens[s];
        var hi = Decompress(_origHi[s]);
        var lo = Decompress(_origLo[s]);
        var r = new ushort[256];
        for (int i = 0; i < 256; i++) r[i] = (ushort)(lo[i] | hi[i] << 8);
        return _origScreens[s] = r;
    }

    // a piece's tile: slot s of group g (6 bytes: 4 low bytes, then the high nibbles two by two)
    private static int Part(byte[] d, int g, int s)
    {
        int o = g * 6;
        return s switch
        {
            0 => d[o] | (d[o + 4] >> 4) << 8,
            1 => d[o + 1] | (d[o + 4] & 0xf) << 8,
            2 => d[o + 2] | (d[o + 5] >> 4) << 8,
            _ => d[o + 3] | (d[o + 5] & 0xf) << 8,
        };
    }

    /// <summary>The overworld's pieces of 2 x 2 tiles in use, and how many the game's table can hold.</summary>
    public int PieceCount => _pieces.Count;
    public const int MaxPieces = 0x10000;

    /// <summary>Whether a map was changed since the game data was read or last saved.</summary>
    public bool Changed => _changedScreens.Count > 0;

    /// <summary>A screen's 256 piece numbers.</summary>
    private ushort[] Screen(int s)
    {
        if (_screens[s] != null) return _screens[s];
        var hi = Decompress(_hi[s]);
        var lo = Decompress(_lo[s]);
        var r = new ushort[256];
        for (int i = 0; i < 256; i++) r[i] = (ushort)(lo[i] | hi[i] << 8);
        return _screens[s] = r;
    }

    /// <summary>The screens of an area, top left first (a large one: four, Zora's Domain's own four).</summary>
    public static int[] ScreensOf(int area, bool large) =>
        area == 0x81 ? new[] { 0x81, 0x82, 0x89, 0x8a } : large ? new[] { area, area + 1, area + 8, area + 9 } : new[] { area };

    /// <summary>An area's map16 tiles (32 x 32 a screen; a large area 64 x 64).</summary>
    public int[,] Tiles(int area, bool large)
    {
        var screens = ScreensOf(area, large);
        int n = screens.Length == 4 ? 64 : 32;
        var r = new int[n, n];
        for (int q = 0; q < screens.Length; q++)
        {
            var sc = Screen(screens[q]);
            int ox = (q & 1) * 32, oy = (q >> 1) * 32;
            for (int j = 0; j < 16; j++)
                for (int i = 0; i < 16; i++)
                {
                    var (t0, t1, t2, t3) = _pieces[sc[j * 16 + i]];
                    r[oy + j * 2, ox + i * 2] = t0;
                    r[oy + j * 2, ox + i * 2 + 1] = t1;
                    r[oy + j * 2 + 1, ox + i * 2] = t2;
                    r[oy + j * 2 + 1, ox + i * 2 + 1] = t3;
                }
        }
        return r;
    }

    /// <summary>Puts an area's map16 tiles back (each 2 x 2 group as a piece: one the game has, or a new one).</summary>
    public void SetTiles(int area, bool large, int[,] tiles)
    {
        var screens = ScreensOf(area, large);
        for (int q = 0; q < screens.Length; q++)
        {
            var sc = Screen(screens[q]);
            int ox = (q & 1) * 32, oy = (q >> 1) * 32;
            bool changed = false;
            for (int j = 0; j < 16; j++)
                for (int i = 0; i < 16; i++)
                {
                    var p = (tiles[oy + j * 2, ox + i * 2], tiles[oy + j * 2, ox + i * 2 + 1], tiles[oy + j * 2 + 1, ox + i * 2], tiles[oy + j * 2 + 1, ox + i * 2 + 1]);
                    if (_pieces[sc[j * 16 + i]] == p) continue;
                    if (!_pieceOf.TryGetValue(p, out int id))
                    {
                        id = _pieces.Count;
                        if (id >= MaxPieces) Compact();
                        id = _pieces.Count;
                        if (id >= MaxPieces) throw new TableFullException("The overworld has no room for more different groups of 2 x 2 tiles (the game's table holds 65 536): paint with groups the maps already use.");
                        _pieces.Add(p);
                        _pieceOf[p] = id;
                    }
                    sc[j * 16 + i] = (ushort)id;
                    changed = true;
                }
            if (changed) _changedScreens.Add(screens[q]);
        }
    }

    /// <summary>Writes the changed screens and the pieces into the game data's assets (the file itself: GameDataFile.Save).</summary>
    public void WriteTo(GameDataFile file)
    {
        if (_changedScreens.Count == 0 && _pieces.Count <= _gamePieces) return;
        // a screen with the same tiles as read takes back its pieces as read (then the pieces no screen uses go)
        foreach (int s in _changedScreens)
        {
            var sc = Screen(s);
            var was = OriginalScreen(s);
            bool asRead = true;
            for (int k = 0; k < 256 && asRead; k++) asRead = sc[k] == was[k] || _pieces[sc[k]] == _pieces[was[k]];
            if (asRead) Array.Copy(was, sc, 256);
        }
        Compact();
        foreach (int s in _changedScreens)
        {
            var sc = Screen(s);
            if (sc.AsSpan().SequenceEqual(OriginalScreen(s))) { _hi[s] = _origHi[s]; _lo[s] = _origLo[s]; continue; }
            _hi[s] = Copy(sc.Select(v => (byte)(v >> 8)).ToArray());
            _lo[s] = Copy(sc.Select(v => (byte)v).ToArray());
        }
        bool allRead = Enumerable.Range(0, _hi.Count).All(s => ReferenceEquals(_hi[s], _origHi[s]) && ReferenceEquals(_lo[s], _origLo[s]));
        file.Set("kOverworld_Hibytes_Comp", allRead ? _origAssets.Hi : GameDataFile.Pack(_hi));
        file.Set("kOverworld_Lobytes_Comp", allRead ? _origAssets.Lo : GameDataFile.Pack(_lo));
        if (_pieces.Count <= _gamePieces)
            for (int j = 0; j < 4; j++) file.Set("kMap32ToMap16_" + j, _origTables[j]);
        else
        {
            int groups = (_pieces.Count + 3) / 4;
            for (int j = 0; j < 4; j++)
            {
                var d = new byte[groups * 6];
                for (int g = 0; g < groups; g++)
                {
                    int Tile(int s) { int k = g * 4 + s; if (k >= _pieces.Count) return 0; var p = _pieces[k]; return j switch { 0 => p.Item1, 1 => p.Item2, 2 => p.Item3, _ => p.Item4 }; }
                    int a0 = Tile(0), a1 = Tile(1), a2 = Tile(2), a3 = Tile(3);
                    d[g * 6] = (byte)a0; d[g * 6 + 1] = (byte)a1; d[g * 6 + 2] = (byte)a2; d[g * 6 + 3] = (byte)a3;
                    d[g * 6 + 4] = (byte)((a0 >> 8) << 4 | (a1 >> 8));
                    d[g * 6 + 5] = (byte)((a2 >> 8) << 4 | (a3 >> 8));
                }
                file.Set("kMap32ToMap16_" + j, d);
            }
        }
        _changedScreens.Clear();
    }

    /// <summary>
    /// The pieces made by painting that no screen uses any more taken away, the others numbered after the game's (the
    /// game's own never change).
    /// </summary>
    private void Compact()
    {
        if (_pieces.Count <= _gamePieces) return;
        var used = new bool[_pieces.Count];
        for (int s = 0; s < Math.Min(Screens, _hi.Count); s++) foreach (var v in Screen(s)) used[v] = true;
        var map = new int[_pieces.Count];
        int next = _gamePieces;
        for (int i = 0; i < _pieces.Count; i++)
        {
            if (i < _gamePieces) { map[i] = i; continue; }
            if (!used[i]) { map[i] = -1; continue; }
            map[i] = next;
            _pieces[next++] = _pieces[i];
        }
        if (next == _pieces.Count) return;
        _pieces.RemoveRange(next, _pieces.Count - next);
        for (int s = 0; s < Math.Min(Screens, _hi.Count); s++)
        {
            var sc = Screen(s);
            bool moved = false;
            for (int k = 0; k < sc.Length; k++) if (sc[k] >= _gamePieces && map[sc[k]] != sc[k]) { sc[k] = (ushort)map[sc[k]]; moved = true; }
            if (moved) _changedScreens.Add(s);
        }
        foreach (var key in _pieceOf.Where(p => p.Value >= _gamePieces).Select(p => p.Key).ToList()) _pieceOf.Remove(key);
        for (int i = _gamePieces; i < _pieces.Count; i++) _pieceOf.TryAdd(_pieces[i], i);
    }

    // the game's compression with its "copy" command only (256 bytes: one long command), then its end
    private static byte[] Copy(byte[] raw)
    {
        var r = new byte[raw.Length + 3];
        int len = raw.Length - 1;
        r[0] = (byte)(0xe0 | (len >> 8) & 3);
        r[1] = (byte)len;
        Array.Copy(raw, 0, r, 2, raw.Length);
        r[^1] = 0xff;
        return r;
    }

    // the game's Decompress_bank02, into a buffer of its own
    public static byte[] Decompress(byte[] src)
    {
        var dst = new byte[0x1000];
        int s = 0, d = 0;
        for (; ; )
        {
            byte cmd = src[s++];
            if (cmd == 0xff) return dst;
            int len;
            if ((cmd & 0xe0) != 0xe0) { len = (cmd & 0x1f) + 1; cmd &= 0xe0; }
            else { len = src[s++] + ((cmd & 3) << 8) + 1; cmd = (byte)((cmd << 3) & 0xe0); }
            if (cmd == 0)
                for (int i = 0; i < len; i++) dst[d++] = src[s++];
            else if ((cmd & 0x80) != 0)
            {
                int offs = src[s++] << 8;
                offs |= src[s++];
                for (int i = 0; i < len; i++) dst[d++] = dst[offs++];
            }
            else if ((cmd & 0x40) == 0)
            {
                byte v = src[s++];
                for (int i = 0; i < len; i++) dst[d++] = v;
            }
            else if ((cmd & 0x20) == 0)
            {
                byte lo = src[s++], hi = src[s++];
                while (len > 0)
                {
                    dst[d++] = lo;
                    if (--len == 0) break;
                    dst[d++] = hi;
                    --len;
                }
            }
            else
            {
                byte v = src[s++];
                for (int i = 0; i < len; i++) dst[d++] = v++;
            }
        }
    }
}
