using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Triforge.RomData;

/// <summary>
/// zelda3_assets.dat as the asset tool writes it (compile_resources.py: add_asset_*, pack_arrays,
/// write_assets_to_file): the assets in the order they were added, each one's bytes.
/// </summary>
internal sealed class AssetFile
{
    private readonly List<(string Name, byte[] Data)> _assets = new();

    public int Count => _assets.Count;

    public IReadOnlyList<(string Name, byte[] Data)> Assets => _assets;

    private void Add(string name, byte[] data)
    {
        if (_assets.Any(a => a.Name == name))
            throw new InvalidOperationException($"Asset {name} added twice.");
        _assets.Add((name, data));
    }

    public void Uint8(string name, IEnumerable<int> data) =>
        Add(name, data.Select(v => v is >= 0 and <= 255 ? (byte)v : throw Range(name, v)).ToArray());

    public void Uint8(string name, byte[] data) => Add(name, (byte[])data.Clone());

    public void Int8(string name, IEnumerable<int> data) =>
        Add(name, data.Select(v => v is >= -128 and <= 127 ? (byte)(sbyte)v : throw Range(name, v)).ToArray());

    public void Uint16(string name, IEnumerable<int> data)
    {
        var ms = new MemoryStream();
        foreach (int v in data)
        {
            if (v is < 0 or > 0xffff)
                throw Range(name, v);
            ms.WriteByte((byte)v);
            ms.WriteByte((byte)(v >> 8));
        }
        Add(name, ms.ToArray());
    }

    public void Int16(string name, IEnumerable<int> data)
    {
        var ms = new MemoryStream();
        foreach (int v in data)
        {
            if (v is < -32768 or > 32767)
                throw Range(name, v);
            ms.WriteByte((byte)v);
            ms.WriteByte((byte)(v >> 8));
        }
        Add(name, ms.ToArray());
    }

    public void Packed(string name, IReadOnlyList<byte[]> data) => Add(name, PackArrays(data));

    /// <summary>An asset's bytes.</summary>
    public byte[] Get(string name) => _assets.First(a => a.Name == name).Data;

    /// <summary>An asset's bytes made anew (its place kept).</summary>
    public void Replace(string name, byte[] data)
    {
        int i = _assets.FindIndex(a => a.Name == name);
        _assets[i] = (name, data);
    }

    private static Exception Range(string name, int v) => new InvalidDataException($"Asset {name}: {v} does not fit.");

    /// <summary>Pack arrays and determine automatically the index size.</summary>
    public static byte[] PackArrays(IReadOnlyList<byte[]> arr)
    {
        if (arr.Count == 0)
            return Array.Empty<byte>();
        var allOffs = new List<long>();
        long offs = 0;
        for (int i = 0; i < arr.Count - 1; i++)
        {
            offs += arr[i].Length;
            allOffs.Add(offs);
        }
        var ms = new MemoryStream();
        var w = new BinaryWriter(ms);
        if (offs < 65536 && arr.Count <= 8192)
        {
            foreach (long o in allOffs)
                w.Write((ushort)o);
            foreach (var a in arr)
                w.Write(a);
            w.Write((ushort)(arr.Count - 1));
        }
        else
        {
            foreach (long o in allOffs)
                w.Write((uint)o);
            foreach (var a in arr)
                w.Write(a);
            w.Write((ushort)(8192 + arr.Count - 1));
        }
        w.Flush();
        return ms.ToArray();
    }

    /// <summary>The file: its signature (made from the assets' names), their count and sizes, their names, their data.</summary>
    public byte[] Write()
    {
        var keySig = new MemoryStream();
        foreach (var (name, _) in _assets)
        {
            byte[] n = Encoding.UTF8.GetBytes(name);
            keySig.Write(n);
            keySig.WriteByte(0);
        }
        byte[] key = keySig.ToArray();
        var file = new MemoryStream();
        file.Write(Encoding.ASCII.GetBytes("Zelda3_v0     \n\0"));
        file.Write(SHA256.HashData(key));
        file.Write(new byte[32]);
        file.Write(BitConverter.GetBytes((uint)_assets.Count));
        file.Write(BitConverter.GetBytes((uint)key.Length));
        foreach (var (_, data) in _assets)
            file.Write(BitConverter.GetBytes((uint)data.Length));
        file.Write(key);
        foreach (var (_, data) in _assets)
        {
            while ((file.Length & 3) != 0)
                file.WriteByte(0);
            file.Write(data);
        }
        return file.ToArray();
    }
}
