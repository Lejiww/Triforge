using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: the game files' names across versions of the game. A name is kept as the font's tiles of the version that
/// wrote it (the USA's and the France one's differ: an i in one is an o-circumflex in the other; the Japanese one
/// writes 4 kana). The profile's saves\names.lang notes, for each file, that version's language and the name's
/// letters as text; when the file select opens with another version, each name is written again in its tiles (a
/// letter it lacks: the same without its accent, or as a capital; else a blank). Files never noted: the USA's.
/// <para>Each version's way of writing a name (<see cref="NameScript"/>): its letters' count, its tiles, the letters
/// its name screen offers.</para>
/// </summary>
public static class NameLanguages
{
    private const int kNameOffs = 0x3d9, kSlotSize = 0x500, kBackup = 0xf00;

    private static string FilePath => Path.Combine(GameFolders.Saves, "names.lang");

    private sealed class Entry
    {
        public string Language = "us";
        public string[] Letters;   // null: to be read from the name (in the USA's tiles)
    }

    // ---- names.lang: "slot language letters", the letters as their Unicode values in hex, comma-separated (an
    // older line's two-digit values: the dialogue's codes of that language) ----

    private static Entry[] Read()
    {
        var e = new[] { new Entry(), new Entry(), new Entry() };
        try
        {
            if (!File.Exists(FilePath))
                return e;
            foreach (string line in File.ReadAllLines(FilePath))
            {
                var p = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (p.Length >= 2 && int.TryParse(p[0], out int slot) && slot is >= 1 and <= 3)
                    e[slot - 1] = new Entry { Language = p[1], Letters = p.Length >= 3 ? ParseLetters(p[2], p[1]) : null };
            }
        }
        catch (Exception ex) when (ex is IOException or FormatException or UnauthorizedAccessException) { }
        return e;
    }

    private static string[] ParseLetters(string s, string language)
    {
        string[] v = s.Split(',');
        if (v.All(x => x.Length <= 2))
        {
            string[] alphabet = DialogueAlphabets.Of(language);
            return v.Select(x => byte.Parse(x, NumberStyles.HexNumber)).Select(c => c < alphabet.Length ? alphabet[c] : " ").ToArray();
        }
        return v.Select(x => char.ConvertFromUtf32(int.Parse(x, NumberStyles.HexNumber))).ToArray();
    }

    private static void Write(Entry[] e)
    {
        try
        {
            var sb = new StringBuilder();
            for (int i = 0; i < 3; i++)
                if (e[i].Letters != null || e[i].Language != "us")
                    sb.Append(i + 1).Append(' ').Append(e[i].Language).Append(' ')
                      .Append(string.Join(",", (e[i].Letters ?? Array.Empty<string>()).Select(l => char.ConvertToUtf32(l, 0).ToString("x4")))).Append('\n');
            Directory.CreateDirectory(GameFolders.Saves);
            File.WriteAllText(FilePath, sb.ToString());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private static string Current => DialogueAlphabets.Language ?? "us";

    /// <summary>A name was written in this version (the name screen's END).</summary>
    public static void Written(int slot)
    {
        var e = Read();
        e[slot] = new Entry { Language = Current, Letters = NameScript.Current.ReadName(ZeldaRtl.Env.sram, slot * kSlotSize + kNameOffs) };
        Write(e);
    }

    public static void Copy(int from, int to)
    {
        var e = Read();
        e[to] = new Entry { Language = e[from].Language, Letters = e[from].Letters };
        Write(e);
    }

    public static void Forget(int slot)
    {
        var e = Read();
        e[slot] = new Entry();
        Write(e);
    }

    /// <summary>The names written with another version: in this one's tiles (both copies of each file kept right).</summary>
    public static void ToCurrent()
    {
        var e = Read();
        byte[] sram = ZeldaRtl.Env.sram;
        var script = NameScript.Current;
        bool changed = false;
        for (int slot = 0; slot < 3; slot++)
        {
            if (e[slot].Language == Current)
                continue;
            int at = slot * kSlotSize;
            if (BitConverter.ToUInt16(sram, at + 0x3e5) != 0x55aa)
                continue;
            // its letters: as noted, else read in the USA's tiles (a file never noted)
            string[] letters = e[slot].Letters ?? NameScript.Usa.ReadName(sram, at + kNameOffs);
            ushort[] tiles = script.TilesFor(letters);
            foreach (int copy in new[] { at, at + kBackup })
            {
                if (!SelectFile.Intro_CheckCksum(sram, copy))
                    continue;
                for (int i = 0; i < tiles.Length; i++)
                    BitConverter.GetBytes(tiles[i]).CopyTo(sram, copy + kNameOffs + i * 2);
                SelectFile.Intro_FixCksum(sram, copy);
            }
            e[slot] = new Entry { Language = Current, Letters = letters };
            changed = true;
        }
        if (changed)
        {
            ZeldaRtl.ZeldaWriteSram();
            Write(e);
        }
    }

    /// <summary>The player's name of a file (slot 0-2) as the version played writes it, blanks trimmed.</summary>
    public static string NameOf(int slot) =>
        string.Concat(NameScript.Current.ReadName(ZeldaRtl.Env.sram, slot * kSlotSize + kNameOffs)).Trim();

    /// <summary>A letter as plain as can be: without its accent.</summary>
    private static string Plain(string s)
    {
        string d = s.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (char ch in d)
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>
    /// How a version writes a name: its letters' count, the tile of each letter its name screen offers and back.
    /// </summary>
    private abstract class NameScript
    {
        /// <summary>The script of the version played (the Japanese file select: its kana; else the dialogue's alphabet).</summary>
        public static NameScript Current => SelectFile.JapaneseNames ? new KanaNames() : new AlphabetNames(VersionTables.Bytes("kNameFilter", Messaging.kNameFilter_Own), DialogueAlphabets.Current);

        /// <summary>The USA's (a file never noted was written with it).</summary>
        public static NameScript Usa => new AlphabetNames(Messaging.kNameFilter_Own, DialogueAlphabets.Of("us"));

        protected abstract int Count { get; }
        protected abstract ushort Blank { get; }
        protected abstract string LetterOf(ushort tile);
        protected abstract Dictionary<string, ushort> TileOfLetter();

        /// <summary>The name's letters (a blank: " ").</summary>
        public string[] ReadName(byte[] sram, int at) =>
            Enumerable.Range(0, Count).Select(i => LetterOf(BitConverter.ToUInt16(sram, at + i * 2))).ToArray();

        /// <summary>Letters in this script's tiles: as many as it writes.</summary>
        public ushort[] TilesFor(string[] letters)
        {
            var tileOf = TileOfLetter();
            var r = new ushort[Count];
            for (int i = 0; i < Count; i++)
            {
                string c = i < letters.Length ? letters[i] : " ";
                r[i] = tileOf.TryGetValue(c, out ushort t) || tileOf.TryGetValue(Plain(c), out t)
                    || tileOf.TryGetValue(Plain(c).ToUpperInvariant(), out t) ? t : Blank;
            }
            return r;
        }
    }

    /// <summary>The USA's and the PAL versions': 6 letters of the dialogue's alphabet, their tiles from the name grid
    /// (kNamePlayer_Tab3), read back through the version's filter (Text_WritePlayerName's way).</summary>
    private sealed class AlphabetNames : NameScript
    {
        private const ushort kBlankTile = 0xa9;
        private readonly byte[] _filter;
        private readonly string[] _alphabet;

        public AlphabetNames(byte[] filter, string[] alphabet)
        {
            _filter = filter;
            _alphabet = alphabet;
        }

        protected override int Count => 6;
        protected override ushort Blank => kBlankTile;

        private byte Code(ushort t)
        {
            byte a = (byte)(t & 0xf | (t >> 1) & 0xf0);
            byte[] f = _filter;
            if (a >= 0x5f)
            {
                if (a >= f[0]) a -= f[1];
                else if (a == f[2]) a = 8;
                else if (a == f[3]) a = 0x22;
                else if (a == f[4]) a = 0x3e;
            }
            return a;
        }

        protected override string LetterOf(ushort tile) => tile == kBlankTile ? " " : Code(tile) is var c && c < _alphabet.Length ? _alphabet[c] : " ";

        protected override Dictionary<string, ushort> TileOfLetter()
        {
            byte[] codes = VersionTables.Bytes("kNamePlayer_Codes", new byte[] { 0x5a, 0x44, 0x6f, 0 });
            sbyte[] grid = VersionTables.SBytes("kNamePlayer_Tab3", SelectFile.kNamePlayer_Tab3_Own);
            var d = new Dictionary<string, ushort>(StringComparer.Ordinal) { [" "] = kBlankTile };
            foreach (sbyte g in grid)
            {
                byte v = (byte)g;
                if (v == codes[0] || v == codes[1] || v == codes[2])
                    continue;
                ushort tile = codes[3] != 0 ? v : (ushort)((v & 0xf0) * 2 + (v & 0xf));
                byte code = Code(tile);
                if (code < _alphabet.Length)
                    d.TryAdd(_alphabet[code], tile);
            }
            return d;
        }
    }

    /// <summary>The Japanese one: 4 letters, the font's characters (tile (c &amp; 0xF0) * 2 + (c &amp; 0x0F), the
    /// blank 0x18C), those its kana grid offers (NameFile_CharacterLayout).</summary>
    private sealed class KanaNames : NameScript
    {
        private const ushort kBlankTile = 0x18c;
        protected override int Count => 4;
        protected override ushort Blank => kBlankTile;

        protected override string LetterOf(ushort tile)
        {
            int c = tile & 0x0f | (tile >> 1) & 0xf0;
            return tile == kBlankTile || JapaneseMessages.CharacterOf(c) is not { Length: > 0 } s ? " " : s;
        }

        protected override Dictionary<string, ushort> TileOfLetter()
        {
            var d = new Dictionary<string, ushort>(StringComparer.Ordinal) { [" "] = kBlankTile };
            foreach (byte c in VersionTables.Bytes("NameFile_CharacterLayout", Array.Empty<byte>()))
                if (c is not (0xca or 0xcb or 0xcc or 0xcd) && JapaneseMessages.CharacterOf(c) is { Length: > 0 } s)
                    d.TryAdd(s, (ushort)((c & 0xf0) * 2 | (c & 0x0f)));
            return d;
        }
    }
}
