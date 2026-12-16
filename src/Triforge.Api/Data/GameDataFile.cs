using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Triforge.Api;

/// <summary>
/// A game data file (zelda3_assets.dat) to change outside the game (a tool, the GD Editor): its assets by name, read as the game reads them
/// (Assets.LoadAssets: the signature, the count, the sizes, the names, each asset's bytes 4-aligned) and written back
/// the same way (Triforge.RomData's AssetFile.Write), the assets' names and order unchanged, so the game reads the file
/// as any other. An asset may grow (a map with more pieces): the game takes each asset's size from the file.
/// </summary>
public sealed class GameDataFile : IGameTables
{
    private readonly byte[] _header;   // the signature and the hash of the names (unchanged: the same names)
    private readonly byte[] _names;
    private readonly List<string> _order = new();
    private readonly Dictionary<string, byte[]> _assets = new();

    /// <summary>The file's path, as given to the constructor.</summary>
    public string Path { get; }

    /// <summary>
    /// Reads a game data file whole into memory; the file itself is not kept open nor changed.
    /// <exception cref="InvalidDataException">The file is not a game data file.</exception>
    /// </summary>
    /// <param name="path">The file to read (a zelda3_assets.dat).</param>
    public GameDataFile(string path)
    {
        Path = path;
        byte[] d = File.ReadAllBytes(path);
        if (d.Length < 88 || Encoding.ASCII.GetString(d, 0, 9) != "Zelda3_v0")
            throw new InvalidDataException("This is not a game data file.");
        int count = (int)BitConverter.ToUInt32(d, 80);
        int keyLen = (int)BitConverter.ToUInt32(d, 84);
        _header = d[..80];
        int namesAt = 88 + count * 4;
        _names = d[namesAt..(namesAt + keyLen)];
        var names = Encoding.UTF8.GetString(_names).Split('\0');
        long offset = namesAt + keyLen;
        for (int i = 0; i < count; i++)
        {
            int size = (int)BitConverter.ToUInt32(d, 88 + i * 4);
            offset = (offset + 3) & ~3L;
            _order.Add(names[i]);
            _assets[names[i]] = d[(int)offset..(int)(offset + size)];
            offset += size;
        }
    }

    /// <inheritdoc/>
    public bool Has(string name) => _assets.ContainsKey(name);
    /// <summary>The assets' names in the file's order (the engine's order).</summary>
    public IReadOnlyList<string> Names => _order;
    /// <summary>An asset's bytes: the file's own array, not a copy (change an asset through <see cref="Set"/>). Throws when the file has no asset of that name.</summary>
    public byte[] Get(string name) => _assets[name];
    /// <summary>Replaces an asset's bytes in memory (any size); nothing is written to disk. Throws when the file has no asset of that name: none can be added.</summary>
    public void Set(string name, byte[] data)
    {
        if (!_assets.ContainsKey(name)) throw new KeyNotFoundException(name);
        _assets[name] = data;
    }

    /// <summary>The file's bytes (as AssetFile.Write makes them).</summary>
    public byte[] Bytes()
    {
        var file = new MemoryStream();
        file.Write(_header);
        file.Write(BitConverter.GetBytes((uint)_order.Count));
        file.Write(BitConverter.GetBytes((uint)_names.Length));
        foreach (var n in _order)
            file.Write(BitConverter.GetBytes((uint)_assets[n].Length));
        file.Write(_names);
        foreach (var n in _order)
        {
            while ((file.Length & 3) != 0) file.WriteByte(0);
            file.Write(_assets[n]);
        }
        return file.ToArray();
    }

    /// <summary>Writes the file to <paramref name="path"/>, whole or not at all (a new file, then moved over the old).</summary>
    public void Save(string path)
    {
        string tmp = path + ".new";
        File.WriteAllBytes(tmp, Bytes());
        File.Move(tmp, path, true);
    }

    // ---------------------------------------------------------------- packed arrays (the game's FindInAssetArray)

    /// <summary>The arrays of a packed asset: the offsets of the 2nd.. (16 or 32 bits), the arrays, the count - 1 last
    /// (+ 8192 for 32-bit offsets).</summary>
    public static List<byte[]> Unpack(byte[] a)
    {
        int last = BitConverter.ToUInt16(a, a.Length - 2);
        bool wide = last >= 8192;
        int n = (wide ? last - 8192 : last) + 1;
        int w = wide ? 4 : 2;
        int dataAt = (n - 1) * w;
        int end = a.Length - 2;
        var offs = new List<int> { 0 };
        for (int i = 0; i < n - 1; i++)
            offs.Add(wide ? (int)BitConverter.ToUInt32(a, i * 4) : BitConverter.ToUInt16(a, i * 2));
        offs.Add(end - dataAt);
        var r = new List<byte[]>(n);
        for (int i = 0; i < n; i++)
            r.Add(a[(dataAt + offs[i])..(dataAt + offs[i + 1])]);
        return r;
    }

    /// <summary>Packs arrays as Triforge.RomData's AssetFile.PackArrays does (the index size chosen by the total).</summary>
    public static byte[] Pack(IReadOnlyList<byte[]> arr)
    {
        var offs = new List<long>();
        long o = 0;
        for (int i = 0; i < arr.Count - 1; i++) { o += arr[i].Length; offs.Add(o); }
        var ms = new MemoryStream();
        var bw = new BinaryWriter(ms);
        bool narrow = o < 65536 && arr.Count <= 8192;
        foreach (long x in offs)
        {
            if (narrow) bw.Write((ushort)x); else bw.Write((uint)x);
        }
        foreach (var a in arr) bw.Write(a);
        bw.Write((ushort)((narrow ? 0 : 8192) + arr.Count - 1));
        bw.Flush();
        return ms.ToArray();
    }
}

/// <summary>A table of the game is full: what to tell the player (nothing was changed).</summary>
public sealed class TableFullException(string message) : InvalidOperationException(message);
