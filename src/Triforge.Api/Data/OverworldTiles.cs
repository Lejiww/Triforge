using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

/// <summary>
/// The overworld's 16 x 16 tiles of a game data (the running game's, <see cref="GameData.Assets"/>, or a file's,
/// <see cref="GameDataFile"/>), in the game's own tables: each map16 tile is four
/// 8 x 8 squares (kMap16ToMap8: a word each - the square's graphics number, its colours, flipped across or down, in
/// front), and what Link meets on a square is its graphics' type (kMap8DataToTileAttr: one byte for each of the 512
/// squares of the graphics, as the game's Overworld_ReadTileAttribute reads it). A new tile is added
/// after the game's (a map16 number has 12 bits: 4096 at most); the game's tiles are never changed by a new one.
/// </summary>
public sealed class OverworldTiles
{
    /// <summary>The most tiles the game can number (a map16 number has 12 bits).</summary>
    public const int MaxTiles = 0x1000;
    /// <summary>The number of the first tile of a tileset of one's own (a project's: <see cref="OwnTypes"/>).</summary>
    public const int OwnTileBase = Triforge.Modding.BookMap.OwnBase;
    /// <summary>The game's own tiles (the same in every version): those after them are new ones.</summary>
    public const int GameTiles = 3752;
    private readonly ushort[] _game;
    private readonly byte[] _gameTypes;
    private List<ushort> _squares;
    private byte[] _types;

    /// <summary>Reads them from a game data.</summary>
    public OverworldTiles(IGameTables file)
    {
        var m = file.Get("kMap16ToMap8");
        _game = new ushort[m.Length / 2];
        for (int i = 0; i < _game.Length; i++) _game[i] = (ushort)(m[i * 2] | m[i * 2 + 1] << 8);
        _gameTypes = file.Get("kMap8DataToTileAttr").ToArray();
        _squares = _game.ToList();
        _types = _gameTypes.ToArray();
    }

    /// <summary>The tiles there are (the game's, then the new ones).</summary>
    public int Count => _squares.Count / 4;

    /// <summary>The game data's own tiles when it was opened.</summary>
    public int GameCount => Math.Min(_game.Length / 4, GameTiles);

    /// <summary>A square of a tile (q: 0 top left, 1 top right, 2 bottom left, 3 bottom right): its word.</summary>
    public ushort Square(int tile, int q) => tile >= 0 && tile < Count ? _squares[tile * 4 + q] : (ushort)0;

    /// <summary>What Link meets on a square's graphics (the type of the square, shared by every tile drawn with it).</summary>
    public int TypeOf(int graphics) => _types[graphics & 0x1ff];

    /// <summary>The four types of a tile (top left, top right, bottom left, bottom right).</summary>
    public int[] Types(int tile) => tile >= Triforge.Modding.BookMap.KeptBase ? Types(Triforge.Modding.BookMap.GameTile(tile))
        : tile >= OwnTileBase
        ? Enumerable.Repeat(OwnTypes is { } ot && tile - OwnTileBase < ot.Length ? ot[tile - OwnTileBase] : 0, 4).ToArray()
        : Enumerable.Range(0, 4).Select(q => TypeOf(Square(tile, q))).ToArray();

    /// <summary>The types of the open map's own tileset's tiles (null: none).</summary>
    internal static int[] OwnTypes { get; set; }

    /// <summary>Sets what Link meets on a square's graphics (every tile drawn with it changes).</summary>
    public void SetType(int graphics, int type) => _types[graphics & 0x1ff] = (byte)type;

    /// <summary>The tiles drawn with a square's graphics (all that change when its type does).</summary>
    public int TilesWith(int graphics)
    {
        int g = graphics & 0x1ff, n = 0;
        for (int t = 0; t < Count; t++)
            for (int q = 0; q < 4; q++)
                if ((_squares[t * 4 + q] & 0x1ff) == g) { n++; break; }
        return n;
    }

    /// <summary>The tile made of these four squares; -1: none.</summary>
    internal int Find(ushort[] squares)
    {
        for (int t = 0; t < Count; t++)
            if (_squares[t * 4] == squares[0] && _squares[t * 4 + 1] == squares[1] && _squares[t * 4 + 2] == squares[2] && _squares[t * 4 + 3] == squares[3])
                return t;
        return -1;
    }

    /// <summary>A tile made of four squares: the one that already is so if any, else a new one after the others.</summary>
    public int Add(ushort[] squares)
    {
        if (Find(squares) is var there and >= 0) return there;
        if (Count >= MaxTiles) throw new TableFullException($"The overworld has {MaxTiles} tiles, as many as the game can number: a tile made earlier can be changed instead.");
        _squares.AddRange(squares);
        return Count - 1;
    }

    /// <summary>The new tiles (after the game's).</summary>
    public IEnumerable<int> Made => Enumerable.Range(GameCount, Math.Max(0, Count - GameCount));

    /// <summary>Something differs from the game data as read.</summary>
    public bool Changed => _squares.Count != _game.Length || !_squares.SequenceEqual(_game) || !_types.AsSpan().SequenceEqual(_gameTypes);

    /// <summary>The tables as they are now (to put back with <see cref="Restore"/>).</summary>
    public (ushort[] Squares, byte[] Types) Snapshot() => (_squares.ToArray(), _types.ToArray());

    /// <summary>The tables put back as a <see cref="Snapshot"/> had them.</summary>
    public void Restore(object v)
    {
        var (s, t) = ((ushort[], byte[]))v;
        _squares = s.ToList();
        _types = t.ToArray();
    }

    /// <summary>The tables into the game data (the game's own bytes when nothing changed).</summary>
    public void WriteTo(IGameTables file)
    {
        var b = new byte[_squares.Count * 2];
        for (int i = 0; i < _squares.Count; i++) { b[i * 2] = (byte)_squares[i]; b[i * 2 + 1] = (byte)(_squares[i] >> 8); }
        if (!b.AsSpan().SequenceEqual(file.Get("kMap16ToMap8"))) file.Set("kMap16ToMap8", b);
        if (!_types.AsSpan().SequenceEqual(file.Get("kMap8DataToTileAttr"))) file.Set("kMap8DataToTileAttr", _types.ToArray());
    }
}

