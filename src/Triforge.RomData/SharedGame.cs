using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Triforge.RomData;

/// <summary>
/// A game made with the GD Editor, shared (a .tfgame file, a zip): only what its author made. The game's data is not in
/// it - the player's own ROM gives it - only how the author's data differs from the data their ROM makes (each asset
/// changed: the bytes kept from the ROM's data as places to copy from, the author's own bytes as they are), and the
/// project's own files beside the data (its maps, events, database, pictures, music, sounds, tilesets). The player's
/// launcher makes the ROM's data, applies the differences and gets the author's game data back, byte for byte.
/// <para>In the zip: game.json (<see cref="Info"/>), data.patch (the data file's assets), tables.patch (the code
/// tables of a version other than the USA's, when changed), files/... (the project's files).</para>
/// </summary>
public static class SharedGame
{
    /// <summary>The file's extension.</summary>
    public const string Extension = ".tfgame";

    /// <summary>What a shared game says of itself.</summary>
    public sealed class Info
    {
        public int Format { get; set; } = 1;
        /// <summary>The game's name (its project's).</summary>
        public string Name { get; set; } = "";
        /// <summary>What the project began as (Empty, Game), null: a game data changed without a project.</summary>
        public string Kind { get; set; }
        /// <summary>The ROM it needs (its SHA-1) and that ROM's version, for the player.</summary>
        public string Rom { get; set; } = "";
        public string RomLabel { get; set; } = "";
        public string Language { get; set; } = "";
        /// <summary>The way the ROM's data was made (GameDataBuilder.Version) when it was shared.</summary>
        public int Builder { get; set; }
        public DateTime Made { get; set; }
        /// <summary>How many assets of the data it changes; its own files.</summary>
        public int Assets { get; set; }
        public int Files { get; set; }
        /// <summary>The author's own bytes in it (what is not the ROM's).</summary>
        public long OwnBytes { get; set; }
    }

    private static readonly JsonSerializerOptions kJson = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    // ------------------------------------------------------------------------------------------------ making it

    /// <summary>
    /// Writes <paramref name="outPath"/>: the differences of <paramref name="data"/> (the author's data file) from
    /// <paramref name="baseData"/> (the one their ROM makes), the same for the tables files when there are, and the
    /// files named (paths relative to <paramref name="folder"/>, folders taken whole). <paramref name="info"/>'s counts are
    /// filled in.
    /// </summary>
    public static void Make(string outPath, Info info, string data, string baseData, string tables, string baseTables, string folder, IEnumerable<string> files)
    {
        var mine = ReadAssets(File.ReadAllBytes(data));
        var theirs = ReadAssets(File.ReadAllBytes(baseData));
        if (!mine.Select(a => a.Name).SequenceEqual(theirs.Select(a => a.Name)))
            throw new InvalidDataException("This game data was not made from that ROM's data (its parts differ).");
        long own = 0;
        var patch = new MemoryStream();
        var w = new BinaryWriter(patch);
        w.Write(Encoding.ASCII.GetBytes("TFPATCH1"));
        var changed = new List<int>();
        for (int i = 0; i < mine.Count; i++)
            if (!mine[i].Data.AsSpan().SequenceEqual(theirs[i].Data))
                changed.Add(i);
        w.Write(changed.Count);
        foreach (int i in changed)
            own += WriteEntry(w, mine[i].Name, theirs[i].Data, mine[i].Data);
        w.Flush();

        byte[] tablesPatch = null;
        if (tables != null && File.Exists(tables))
        {
            byte[] t = File.ReadAllBytes(tables), b = baseTables != null && File.Exists(baseTables) ? File.ReadAllBytes(baseTables) : Array.Empty<byte>();
            if (!t.AsSpan().SequenceEqual(b))
            {
                var tp = new MemoryStream();
                var tw = new BinaryWriter(tp);
                tw.Write(Encoding.ASCII.GetBytes("TFPATCH1"));
                tw.Write(1);
                own += WriteEntry(tw, "", b, t);
                tw.Flush();
                tablesPatch = tp.ToArray();
            }
        }

        // the project's files (each folder whole)
        var list = new List<(string Rel, string Full)>();
        foreach (var rel in files)
        {
            string full = Path.Combine(folder, rel);
            if (File.Exists(full)) list.Add((rel.Replace('\\', '/'), full));
            else if (Directory.Exists(full))
                foreach (var f in Directory.EnumerateFiles(full, "*", SearchOption.AllDirectories).OrderBy(f => f, StringComparer.Ordinal))
                    list.Add((Path.GetRelativePath(folder, f).Replace('\\', '/'), f));
        }

        info.Assets = changed.Count;
        info.Files = list.Count;
        info.OwnBytes = own + list.Sum(f => new FileInfo(f.Full).Length);
        info.Made = DateTime.Now;
        string tmp = outPath + ".making";
        if (File.Exists(tmp)) File.Delete(tmp);
        using (var zip = ZipFile.Open(tmp, ZipArchiveMode.Create))
        {
            Put(zip, "game.json", JsonSerializer.SerializeToUtf8Bytes(info, kJson));
            Put(zip, "data.patch", patch.ToArray());
            if (tablesPatch != null) Put(zip, "tables.patch", tablesPatch);
            foreach (var (rel, full) in list)
                zip.CreateEntryFromFile(full, "files/" + rel, CompressionLevel.Optimal);
        }
        if (File.Exists(outPath)) File.Delete(outPath);
        File.Move(tmp, outPath);
    }

    private static void Put(ZipArchive zip, string name, byte[] bytes)
    {
        using var s = zip.CreateEntry(name, CompressionLevel.Optimal).Open();
        s.Write(bytes);
    }

    // one asset: its name, the hashes of the base and of the result, its operations; the author's own bytes returned
    private static long WriteEntry(BinaryWriter w, string name, byte[] from, byte[] to)
    {
        byte[] n = Encoding.UTF8.GetBytes(name);
        w.Write(n.Length);
        w.Write(n);
        w.Write(SHA256.HashData(from));
        w.Write(SHA256.HashData(to));
        var ops = Diff(from, to, out long own);
        w.Write(ops.Length);
        w.Write(ops);
        return own;
    }

    // ------------------------------------------------------------------------------------------------ reading it

    /// <summary>What a shared game says of itself; InvalidDataException when it is not one.</summary>
    public static Info Read(string path)
    {
        try
        {
            using var zip = ZipFile.OpenRead(path);
            var e = zip.GetEntry("game.json") ?? throw new InvalidDataException("This file is not a shared game.");
            using var s = e.Open();
            var info = JsonSerializer.Deserialize<Info>(s, kJson) ?? throw new InvalidDataException("This file is not a shared game.");
            if (info.Format > 1) throw new InvalidDataException("This game was shared by a newer Triforge: update Triforge to play it.");
            return info;
        }
        catch (InvalidDataException) { throw; }
        catch (Exception) { throw new InvalidDataException("This file is not a shared game."); }
    }

    /// <summary>
    /// The author's game back into <paramref name="folder"/> (made if need be): its data file
    /// (<paramref name="dataName"/>) made from <paramref name="baseData"/> (the data the player's ROM makes) and the
    /// differences, its tables, its files. InvalidDataException when the player's data is not the one it was made from.
    /// </summary>
    public static Info Install(string path, string baseData, string baseTables, string folder, string dataName, string tablesName)
    {
        var info = Read(path);
        using var zip = ZipFile.OpenRead(path);
        byte[] baseBytes = File.ReadAllBytes(baseData);
        var assets = ReadAssets(baseBytes);
        var byName = assets.Select((a, i) => (a.Name, i)).ToDictionary(p => p.Name, p => p.i);
        foreach (var (name, from, to, ops) in Entries(Bytes(zip, "data.patch")))
        {
            if (!byName.TryGetValue(name, out int i)) throw Other();
            if (!SHA256.HashData(assets[i].Data).AsSpan().SequenceEqual(from)) throw Other();
            byte[] made = Apply(assets[i].Data, ops);
            if (!SHA256.HashData(made).AsSpan().SequenceEqual(to)) throw Other();
            assets[i] = (name, made);
        }
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, dataName), WriteAssets(baseBytes, assets));

        byte[] tables = baseTables != null && File.Exists(baseTables) ? File.ReadAllBytes(baseTables) : null;
        if (zip.GetEntry("tables.patch") != null)
            foreach (var (_, from, to, ops) in Entries(Bytes(zip, "tables.patch")))
            {
                byte[] b = tables ?? Array.Empty<byte>();
                if (!SHA256.HashData(b).AsSpan().SequenceEqual(from)) throw Other();
                tables = Apply(b, ops);
                if (!SHA256.HashData(tables).AsSpan().SequenceEqual(to)) throw Other();
            }
        if (tables != null && tables.Length > 0) File.WriteAllBytes(Path.Combine(folder, tablesName), tables);

        string root = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
        foreach (var e in zip.Entries.Where(e => e.FullName.StartsWith("files/", StringComparison.Ordinal) && e.Name.Length > 0))
        {
            string to = Path.GetFullPath(Path.Combine(folder, e.FullName["files/".Length..]));
            if (!to.StartsWith(root, StringComparison.OrdinalIgnoreCase)) continue;   // (never outside its folder)
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            e.ExtractToFile(to, true);
        }
        return info;
    }

    private static Exception Other() => new InvalidDataException("This game was made from game data made another way (another version of Triforge or of the ROM): it cannot be rebuilt here.");

    private static byte[] Bytes(ZipArchive zip, string name)
    {
        var e = zip.GetEntry(name) ?? throw new InvalidDataException("This shared game is not whole.");
        using var s = e.Open();
        var m = new MemoryStream();
        s.CopyTo(m);
        return m.ToArray();
    }

    private static IEnumerable<(string Name, byte[] From, byte[] To, byte[] Ops)> Entries(byte[] patch)
    {
        var r = new BinaryReader(new MemoryStream(patch));
        if (Encoding.ASCII.GetString(r.ReadBytes(8)) != "TFPATCH1") throw new InvalidDataException("This shared game is not whole.");
        int n = r.ReadInt32();
        for (int k = 0; k < n; k++)
        {
            string name = Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32()));
            byte[] from = r.ReadBytes(32), to = r.ReadBytes(32);
            byte[] ops = r.ReadBytes(r.ReadInt32());
            yield return (name, from, to, ops);
        }
    }

    // ------------------------------------------------------------------------------------------------ the data file

    /// <summary>A data file's assets (names and bytes, in order), as the game reads them.</summary>
    internal static List<(string Name, byte[] Data)> ReadAssets(byte[] d)
    {
        if (d.Length < 88 || Encoding.ASCII.GetString(d, 0, 9) != "Zelda3_v0")
            throw new InvalidDataException("This is not a game data file.");
        int count = (int)BitConverter.ToUInt32(d, 80), keyLen = (int)BitConverter.ToUInt32(d, 84);
        int namesAt = 88 + count * 4;
        var names = Encoding.UTF8.GetString(d, namesAt, keyLen).Split('\0');
        var list = new List<(string, byte[])>(count);
        long offset = namesAt + keyLen;
        for (int i = 0; i < count; i++)
        {
            int size = (int)BitConverter.ToUInt32(d, 88 + i * 4);
            offset = (offset + 3) & ~3L;
            list.Add((names[i], d[(int)offset..(int)(offset + size)]));
            offset += size;
        }
        return list;
    }

    // the file again: the base's header and names, the assets' sizes and bytes (as AssetFile.Write lays them)
    private static byte[] WriteAssets(byte[] baseFile, List<(string Name, byte[] Data)> assets)
    {
        int count = (int)BitConverter.ToUInt32(baseFile, 80), keyLen = (int)BitConverter.ToUInt32(baseFile, 84);
        var file = new MemoryStream();
        file.Write(baseFile, 0, 88);
        foreach (var (_, data) in assets) file.Write(BitConverter.GetBytes((uint)data.Length));
        file.Write(baseFile, 88 + count * 4, keyLen);
        foreach (var (_, data) in assets)
        {
            while ((file.Length & 3) != 0) file.WriteByte(0);
            file.Write(data);
        }
        return file.ToArray();
    }

    // ------------------------------------------------------------------------------------------------ the differences

    private const int Block = 8;

    /// <summary>
    /// <paramref name="to"/> as operations on <paramref name="from"/>: copy (0, place, length) the bytes it keeps, add
    /// (1, length, bytes) its own. <paramref name="own"/>: the bytes added.
    /// </summary>
    internal static byte[] Diff(byte[] from, byte[] to, out long own)
    {
        var index = new Dictionary<ulong, int>();
        for (int i = 0; i + Block <= from.Length; i++)
            index.TryAdd(BitConverter.ToUInt64(from, i), i);
        var ops = new MemoryStream();
        var adds = new MemoryStream();
        own = 0;
        void Flush(MemoryStream o, ref long counted)
        {
            if (adds.Length == 0) return;
            o.WriteByte(1);
            Var(o, (ulong)adds.Length);
            adds.WriteTo(o);
            counted += adds.Length;
            adds.SetLength(0);
        }
        int p = 0, next = 0;   // next: where a copy would go on in from
        while (p < to.Length)
        {
            int at = -1, len = 0;
            // first the place just after the last copy (most of an asset changed in place), then any place alike
            if (next < from.Length && from[next] == to[p])
            {
                int l = 0;
                while (p + l < to.Length && next + l < from.Length && from[next + l] == to[p + l]) l++;
                if (l >= Block || (l > 0 && p + l == to.Length)) { at = next; len = l; }
            }
            if (at < 0 && p + Block <= to.Length && index.TryGetValue(BitConverter.ToUInt64(to, p), out int f))
            {
                int l = 0;
                while (p + l < to.Length && f + l < from.Length && from[f + l] == to[p + l]) l++;
                at = f; len = l;
            }
            if (at < 0 || len < Block && !(len > 0 && p + len == to.Length && at == next))
            {
                adds.WriteByte(to[p]);
                p++;
                next++;
                continue;
            }
            Flush(ops, ref own);
            ops.WriteByte(0);
            Var(ops, (ulong)at);
            Var(ops, (ulong)len);
            p += len;
            next = at + len;
        }
        Flush(ops, ref own);
        return ops.ToArray();
    }

    internal static byte[] Apply(byte[] from, byte[] ops)
    {
        var o = new MemoryStream();
        int i = 0;
        while (i < ops.Length)
        {
            byte op = ops[i++];
            if (op == 0)
            {
                int at = (int)ReadVar(ops, ref i), len = (int)ReadVar(ops, ref i);
                if (at < 0 || at + len > from.Length) throw Other();
                o.Write(from, at, len);
            }
            else if (op == 1)
            {
                int len = (int)ReadVar(ops, ref i);
                if (i + len > ops.Length) throw Other();
                o.Write(ops, i, len);
                i += len;
            }
            else throw Other();
        }
        return o.ToArray();
    }

    private static void Var(Stream s, ulong v)
    {
        while (v >= 0x80) { s.WriteByte((byte)(v | 0x80)); v >>= 7; }
        s.WriteByte((byte)v);
    }

    private static ulong ReadVar(byte[] b, ref int i)
    {
        ulong v = 0;
        for (int shift = 0; ; shift += 7)
        {
            if (i >= b.Length) throw Other();
            byte x = b[i++];
            v |= (ulong)(x & 0x7f) << shift;
            if (x < 0x80) return v;
        }
    }
}
