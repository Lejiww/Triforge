using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Triforge.ZeldaGame;

/// <summary>
/// What the game's data says of the version it was made from, in a file beside it (zelda3_assets.tables, written by
/// Triforge.RomData from the ROM's RomLayout): its language, the version of its code (<see cref="GameCode"/>), and the
/// tables of the code that version holds differently (its CodeTables): the words its screens draw in tiles (the HUD,
/// the item menu, the file select, the dungeon map...), its colours. The code's tables (the USA's, as the C) are asked
/// here first by their C name. With no such file (the asset tool's USA data), every table is the code's own: nothing changes.
/// <para>File: "TFVT", version (2), the language of the data and the name of its code's version (each a byte's
/// length, then UTF-8), the count, then each table: its name (a byte's length, UTF-8), its byte count (int32), its
/// bytes (words little endian).</para>
/// </summary>
public static class VersionTables
{
    private static readonly Dictionary<string, byte[]> s_tables = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, object> s_made = new(StringComparer.Ordinal);   // each table as the code asks it, made once

    /// <summary>The version's own tables are in use (another version than the USA's).</summary>
    public static bool Any => s_tables.Count > 0;

    /// <summary>The language of the data's version (us when no file).</summary>
    public static string Language { get; private set; } = "us";

    /// <summary>The name of the version of its code (us when no file).</summary>
    public static string CodeRevision { get; private set; } = "us";

    /// <summary>Reads the tables beside the game's data, if any (zelda3_assets.tables beside zelda3_assets.dat).</summary>
    public static void LoadBeside(string assetsFile)
    {
        s_tables.Clear();
        s_made.Clear();
        Language = CodeRevision = "us";
        Read(Path.ChangeExtension(assetsFile, ".tables"));
        GameCode.Use(CodeRevision);
    }

    private static void Read(string path)
    {
        if (!File.Exists(path))
            return;
        byte[] d = File.ReadAllBytes(path);
        if (d.Length < 6 || Encoding.ASCII.GetString(d, 0, 4) != "TFVT" || d[4] != 2)
            return;
        int p = 5;
        Language = Encoding.UTF8.GetString(d, p + 1, d[p]);
        p += 1 + d[p];
        CodeRevision = Encoding.UTF8.GetString(d, p + 1, d[p]);
        p += 1 + d[p];
        int count = BitConverter.ToInt32(d, p);
        p += 4;
        for (int i = 0; i < count; i++)
        {
            string name = Encoding.UTF8.GetString(d, p + 1, d[p]);
            p += 1 + d[p];
            int n = BitConverter.ToInt32(d, p);
            p += 4;
            s_tables[name] = d.AsSpan(p, n).ToArray();
            p += n;
        }
    }

    /// <summary>The data holds that table of its version.</summary>
    public static bool Has(string name) => s_tables.ContainsKey(name);

    /// <summary>The version's own bytes of that table, else the code's.</summary>
    public static byte[] Bytes(string name, byte[] own) => s_tables.TryGetValue(name, out var t) ? t : own;

    /// <summary>The version's own value of one of the code's operands (a timing, a speed, a count: a version retimed
    /// for PAL holds its own), else the C's. The data reads it from the version's instruction
    /// (tools/RomData/code_operands.txt lists them, find_code_operands.py finds them in a ROM).</summary>
    public static byte Byte(string name, byte own) => s_tables.TryGetValue(name, out var t) ? t[0] : own;

    /// <summary>The version's own 16-bit operand, else the C's (as <see cref="Byte"/>).</summary>
    public static ushort Word(string name, ushort own) =>
        s_tables.TryGetValue(name, out var t) ? (ushort)(t[0] | t[1] << 8) : own;

    /// <summary>The code's bytes of that table, its first ones the version's own (the version keeps only them).</summary>
    public static byte[] BytesPrefix(string name, byte[] own)
    {
        if (!s_tables.TryGetValue(name, out var t))
            return own;
        return Made(name + "/prefix", () =>
        {
            var b = (byte[])own.Clone();
            Array.Copy(t, b, Math.Min(t.Length, b.Length));
            return b;
        });
    }

    /// <summary>The version's own words of that table as signed numbers (a C table of small signed values the ROM
    /// holds as words), else the code's.</summary>
    public static short[] Shorts(string name, short[] own) =>
        s_tables.TryGetValue(name, out var t)
            ? Made(name + "/shorts", () => { var w = new short[t.Length / 2]; Buffer.BlockCopy(t, 0, w, 0, w.Length * 2); return w; })
            : own;

    /// <summary>The version's own bytes of that table, else the code's.</summary>
    public static sbyte[] SBytes(string name, sbyte[] own) =>
        s_tables.TryGetValue(name, out var t) ? Made(name, () => Array.ConvertAll(t, b => (sbyte)b)) : own;

    private static T Made<T>(string key, Func<T> make)
    {
        if (!s_made.TryGetValue(key, out var v))
            s_made[key] = v = make();
        return (T)v;
    }

    /// <summary>The version's own words of that table, else the code's.</summary>
    public static ushort[] Words(string name, ushort[] own)
    {
        if (!s_tables.TryGetValue(name, out var t))
            return own;
        return Made(name, () =>
        {
            var w = new ushort[t.Length / 2];
            Buffer.BlockCopy(t, 0, w, 0, w.Length * 2);
            return w;
        });
    }

    /// <summary>The code's words of that table, its first ones the version's own (the version keeps only them).</summary>
    public static ushort[] WordsPrefix(string name, ushort[] own)
    {
        if (!s_tables.TryGetValue(name, out var t))
            return own;
        return Made(name + "/prefix", () =>
        {
            var w = (ushort[])own.Clone();
            Buffer.BlockCopy(t, 0, w, 0, Math.Min(t.Length, w.Length * 2));
            return w;
        });
    }
}
