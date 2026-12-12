using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace Triforge.RomData;

/// <summary>A language of the dialogue (text_compression.py's Lang* classes).</summary>
internal sealed class TextLanguage
{
    public string[] Alphabet { get; init; }
    public string[] Dictionary { get; init; }
    public int[] CommandLengths { get; init; }
    public string[] CommandNames { get; init; }
    public int[] RomAddrs { get; init; }
    public int CommandStart { get; init; }
    public int SwitchBank { get; init; }
    public int Finish { get; init; }
    public int DictBaseEnc { get; init; }
    public int DictBaseDec { get; init; }
    /// <summary>-1: none.</summary>
    public int EscapeCharacter { get; init; }
    /// <summary>The 'new' encoder (more bytes left for characters), else the original one.</summary>
    public bool NewEncoder { get; init; }
}

/// <summary>The dialogue: read from a ROM, written compressed (text_compression.py).</summary>
internal static class Text
{
    /// <summary>
    /// The dialogue of a ROM in that language, one string a message (decode_strings_generic, print_strings), numbered
    /// as the USA's: the messages its version lacks (RomLayout.MissingMessages) put in their place - the game's code
    /// and its tables use the USA's numbers (MessageId).
    /// </summary>
    public static List<string> ReadStrings(Rom rom, string lang)
    {
        var info = TextLanguages.All[lang];
        int p = info.RomAddrs[0], romIdx = 1;
        var result = new List<string>();
        while (true)
        {
            var s = new StringBuilder();
            bool finished = false;
            while (true)
            {
                int c = rom.GetByte(p);
                int l = c >= info.CommandStart && c < info.SwitchBank ? info.CommandLengths[c - info.CommandStart] : 1;
                p += l;
                if (c == 0x7f)   // EndMessage
                    break;
                if (c < info.CommandStart)
                {
                    if (c == info.EscapeCharacter)
                    {
                        c = rom.GetByte(p);
                        p += 1;
                    }
                    s.Append(info.Alphabet[c]);
                }
                else if (c < info.SwitchBank)
                {
                    if (l == 2)
                        s.Append('[').Append(info.CommandNames[c - info.CommandStart]).Append(' ').Append(rom.GetByte(p - 1).ToString("00", CultureInfo.InvariantCulture)).Append(']');
                    else
                        s.Append('[').Append(info.CommandNames[c - info.CommandStart]).Append(']');
                }
                else if (c == info.Finish)
                {
                    finished = true;
                    break;
                }
                else if (c == info.SwitchBank)
                {
                    p = info.RomAddrs[romIdx++];
                    s.Clear();
                }
                else if (c < info.SwitchBank + 8)
                {
                    if (lang != "pt")
                        throw new InvalidDataException($"Unknown text byte 0x{c:x}.");
                }
                else
                    s.Append(info.Dictionary[c - info.DictBaseDec]);
            }
            if (finished)
                break;
            result.Add(s.ToString());
            if (result.Count >= 397 && lang == "pt")
                break;
        }
        // (print_strings) Pal seems to have one string too little: the USA's numbers' message in its place
        var missing = rom.Version?.Layout?.MissingMessages ?? (result.Count == 396 ? new[] { 4 } : Array.Empty<int>());
        foreach (int id in missing)
            result.Insert(id, id == 4 ? "[Speed 00]0- [Number 00]. 1- [Number 01][2]2- [Number 02]. 3- [Number 03]" : "");
        return result;
    }

    /// <summary>
    /// The European versions' own codes (France, Germany, the Canadian French one): commands from 0x70 (their
    /// CommandNames' order), the text's bank switch 0x88, its end 0x8F, the dictionary's words from 0x90. Their
    /// messages are kept in them, as the ROM has them (ReadRawMessages): their code reads them so.
    /// </summary>
    public static bool UsesRomEuropeanCodes(string lang) => TextLanguages.All[lang].CommandStart == 0x70;

    /// <summary>
    /// The messages of a ROM in its own codes (UsesRomEuropeanCodes), each as the ROM holds it up to its end (0x7F,
    /// left out: the game puts it back), numbered as ReadStrings numbers them (a message the version lacks put in its
    /// place, written in its codes).
    /// </summary>
    public static List<byte[]> ReadRawMessages(Rom rom, string lang)
    {
        var info = TextLanguages.All[lang];
        int p = info.RomAddrs[0], romIdx = 1;
        var result = new List<byte[]>();
        var m = new List<byte>();
        while (true)
        {
            int c = rom.GetByte(p);
            if (c == info.Finish)
                break;
            if (c == info.SwitchBank)
            {
                p = info.RomAddrs[romIdx++];
                m.Clear();
                continue;
            }
            int l = c >= info.CommandStart && c < info.SwitchBank ? info.CommandLengths[c - info.CommandStart] : 1;
            if (c == 0x7f)
            {
                result.Add(m.ToArray());
                m.Clear();
            }
            else
                for (int k = 0; k < l; k++)
                    m.Add(rom.GetByte(p + k));
            p += l;
        }
        var missing = rom.Version?.Layout?.MissingMessages ?? (result.Count == 396 ? new[] { 4 } : Array.Empty<int>());
        foreach (int id in missing)
            result.Insert(id, id == 4 ? EncodeRomCodes("[Speed 00]0- [Number 00]. 1- [Number 01][2]2- [Number 02]. 3- [Number 03]", lang) : Array.Empty<byte>());
        return result;
    }

    /// <summary>A text in a European version's own codes (its letters and commands, no dictionary word).</summary>
    public static byte[] EncodeRomCodes(string s, string lang)
    {
        var info = TextLanguages.All[lang];
        var r = new List<byte>();
        for (int i = 0; i < s.Length;)
        {
            if (s[i] == '[')
            {
                int close = s.IndexOf(']', i);
                string[] parts = s.Substring(i + 1, close - i - 1).Split(' ');
                int k = Array.IndexOf(info.CommandNames, parts[0]);
                if (k < 0)
                    throw new InvalidDataException($"Invalid cmd {parts[0]}");
                r.Add((byte)(info.CommandStart + k));
                if (info.CommandLengths[k] == 2)
                    r.Add(byte.Parse(parts[1], CultureInfo.InvariantCulture));
                i = close + 1;
                continue;
            }
            string ch = FirstChar(s.Substring(i));
            r.Add((byte)Array.IndexOf(info.Alphabet, ch));
            i += ch.Length;
        }
        return r.ToArray();
    }

    /// <summary>
    /// The messages' pointers the version's code makes in RAM at the intro ($7F71C0: Text_GenerateMessagePointers,
    /// 0E:D3EB), as its code makes them: each message's place, read on to its end (0x7F) by the commands' lengths,
    /// the text's second bank from its switch (0x80) on, to the text's end (0xFF); 398 pointers of 3 bytes. The game
    /// copies them where the C makes its own from its re-encoded text (VersionTables kTextMessagePointers).
    /// </summary>
    public static byte[] MessagePointers(Rom rom, string lang)
    {
        var info = TextLanguages.All[lang];
        var result = new byte[398 * 3];
        int p = info.RomAddrs[0], n = 0;
        void Put(int at)
        {
            if (n < 398)
            {
                result[n * 3] = (byte)at;
                result[n * 3 + 1] = (byte)(at >> 8);
                result[n * 3 + 2] = (byte)((at >> 16) & 0x7f);
            }
        }
        Put(p);
        n++;
        while (true)
        {
            int c = rom.GetByte(p);
            p += c >= info.CommandStart && c < info.SwitchBank ? info.CommandLengths[c - info.CommandStart] : 1;
            if (c == 0x7f)
            {
                Put(p);
                n++;
            }
            else if (c == info.SwitchBank)
            {
                p = info.RomAddrs[1];
                n--;
                Put(p);
                n++;
            }
            else if (c == info.Finish)
                return result;
        }
    }

    /// <summary>
    /// A message's number in a ROM, as the USA version numbers it: one more after each USA message that version lacks
    /// (RomLayout.MissingMessages, in the USA's numbers).
    /// </summary>
    public static int MessageId(int id, RomLayout L)
    {
        if (id >= 0xffff || L.MissingMessages == null)
            return id;
        foreach (int m in L.MissingMessages)
            if (id >= m)
                id++;
        return id;
    }

    // ------------------------------------------------------------------ compression

    private static readonly Dictionary<string, (int Code, object Param)> kCmdInfo = new()
    {
        ["Scroll"] = (0x80, null),
        ["Waitkey"] = (0x81, null),
        ["1"] = (0x82, null),
        ["2"] = (0x83, null),
        ["3"] = (0x84, null),
        ["Name"] = (0x85, null),
        ["Wait"] = (0x87, Enumerable.Range(0, 16).ToDictionary(i => i, i => (int?)(i + 0x00))),
        ["Color"] = (0x87, Enumerable.Range(0, 16).ToDictionary(i => i, i => (int?)(i + 0x10))),
        ["Number"] = (0x87, Enumerable.Range(0, 16).ToDictionary(i => i, i => (int?)(i + 0x20))),
        ["Speed"] = (0x87, Enumerable.Range(0, 16).ToDictionary(i => i, i => (int?)(i + 0x30))),
        ["Sound"] = (0x87, new Dictionary<int, int?> { [45] = 0x40, [64] = null }),   // (the Portuguese translation also writes 64)
        ["Choose"] = (0x87, 0x80),
        ["Choose2"] = (0x87, 0x81),
        ["Choose3"] = (0x87, 0x82),
        ["Selchg"] = (0x87, 0x83),
        ["Item"] = (0x87, 0x84),
        ["NextPic"] = (0x87, 0x85),
        ["Window"] = (0x87, new Dictionary<int, int?> { [0] = null, [2] = 0x86 }),
        ["Position"] = (0x87, new Dictionary<int, int?> { [0] = 0x87, [1] = 0x88 }),
        ["ScrollSpd"] = (0, new Dictionary<int, int?> { [0] = null }),
    };

    // Uses the original format
    private static int[] OrgEncoder(TextLanguage us, string cmd, int? param)
    {
        int cmdIndex = Array.IndexOf(us.CommandNames, cmd);
        if (cmdIndex < 0)
            throw new InvalidDataException($"Invalid cmd {cmd}");
        if (us.CommandLengths[cmdIndex] != (param == null ? 1 : 2))
            throw new InvalidDataException($"Invalid cmd params {cmd} {param}");
        return param == null ? new[] { cmdIndex + 0x67 } : new[] { cmdIndex + 0x67, param.Value };
    }

    // Uses another format where there's more bytes left for characters
    private static int[] NewEncoder(string cmd, int? param)
    {
        if (!kCmdInfo.TryGetValue(cmd, out var info))
            throw new InvalidDataException($"Invalid cmd {cmd}");
        if (info.Param is not Dictionary<int, int?> map)
        {
            if (param != null)
                throw new InvalidDataException($"Invalid cmd params {cmd} {param}");
            return info.Param is int second ? new[] { info.Code, second } : new[] { info.Code };
        }
        if (param == null || !map.TryGetValue(param.Value, out int? r))
            throw new InvalidDataException($"Invalid cmd params {cmd} {param}");
        return r != null ? new[] { info.Code, r.Value } : Array.Empty<int>();
    }

    /// <summary>The messages compressed (compress_strings): the dictionary's words first, then commands and letters.</summary>
    public static List<byte[]> Compress(IReadOnlyList<string> xs, string lang)
    {
        var info = TextLanguages.All[lang];
        // rev: by first letter, the dictionary's words in its order
        var rev = new Dictionary<string, List<(string Word, int Index)>>();
        for (int a = 0; a < info.Dictionary.Length; a++)
        {
            string b = info.Dictionary[a];
            string first = FirstChar(b);
            if (!rev.TryGetValue(first, out var l))
                rev[first] = l = new List<(string, int)>();
            int at = l.FindIndex(e => e.Word == b);
            if (at >= 0)
                l[at] = (b, a);   // (a dict: the same key keeps its place, its last value)
            else
                l.Add((b, a));
        }
        var a2i = new Dictionary<string, int>();
        for (int i = 0; i < info.Alphabet.Length; i++)
            a2i[info.Alphabet[i]] = i;
        var us = TextLanguages.All["us"];

        var result = new List<byte[]>();
        foreach (string s in xs)
        {
            var r = new List<byte>();
            int i = 0;
            while (i < s.Length)
            {
                string a = s.Substring(i);
                int[] what = null;
                int num = 0;
                if (rev.TryGetValue(FirstChar(a), out var words) && words.Count > 0)
                    foreach (var (k, v) in words)
                        if (a.StartsWith(k, StringComparison.Ordinal))
                        {
                            what = new[] { v + info.DictBaseEnc };
                            num = k.Length;
                            break;
                        }
                if (what == null)
                {
                    if (a[0] == '[')
                    {
                        int close = a.IndexOf(']');
                        if (close < 0)
                            throw new InvalidDataException("substring not found");
                        string cmd = a.Substring(1, close - 1);
                        int cmdlen = cmd.Length;
                        if (a2i.TryGetValue(a.Substring(0, cmdlen + 2), out int ai) && ai != 0)
                            what = new[] { ai };
                        else
                        {
                            int? param = null;
                            int sp = cmd.IndexOf(' ');
                            if (sp >= 0)
                            {
                                param = int.Parse(cmd.Substring(sp + 1).Trim(), CultureInfo.InvariantCulture);
                                cmd = cmd.Substring(0, sp);
                            }
                            what = info.NewEncoder ? NewEncoder(cmd, param) : OrgEncoder(us, cmd, param);
                        }
                        num = cmdlen + 2;
                    }
                    else
                    {
                        string ch = FirstChar(a);
                        if (!a2i.TryGetValue(ch, out int ci))
                            throw new InvalidDataException($"Letter '{ch}' is not in the alphabet.");
                        what = new[] { ci };
                        num = ch.Length;
                    }
                }
                foreach (int v in what)
                    r.Add(v is >= 0 and <= 255 ? (byte)v : throw new InvalidDataException($"Text byte {v} does not fit."));
                i += num;
            }
            result.Add(r.ToArray());
        }
        return result;
    }

    /// <summary>The dictionary's words in the alphabet's codes (encode_dictionary).</summary>
    public static List<byte[]> EncodeDictionary(string lang)
    {
        var info = TextLanguages.All[lang];
        var rev = new Dictionary<string, int>();
        for (int i = 0; i < info.Alphabet.Length; i++)
            rev[info.Alphabet[i]] = i;
        return info.Dictionary.Select(line => Chars(line).Select(c => (byte)rev[c]).ToArray()).ToList();
    }

    public static bool UsesNewFormat(string lang) => TextLanguages.All[lang].NewEncoder;

    // (Python strings are code points: a letter outside the BMP would be two chars here)
    private static string FirstChar(string s) => char.IsHighSurrogate(s[0]) && s.Length > 1 ? s.Substring(0, 2) : s.Substring(0, 1);

    private static IEnumerable<string> Chars(string s)
    {
        for (int i = 0; i < s.Length; i += char.IsHighSurrogate(s[i]) ? 2 : 1)
            yield return FirstChar(s.Substring(i));
    }
}
