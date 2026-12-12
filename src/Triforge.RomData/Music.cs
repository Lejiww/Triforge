using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Triforge.RomData;

/// <summary>
/// The sound chip's banks (intro, indoor, ending): what the asset tool extracts of each (extract_music.py: the songs,
/// phrases and patterns as text, sound_*.txt; the samples, music_info.yaml; the sound effects, sfx.txt - here kept in
/// memory), then the bank it compiles back from that text (compile_music.py), checked against the bank it came from.
/// </summary>
internal static class Music
{
    private static readonly int[] kEffectByteLength = { 1, 1, 2, 3, 0, 1, 2, 1, 2, 1, 1, 3, 0, 1, 2, 3, 1, 3, 3, 0, 1, 3, 0, 3, 3, 3, 1 };
    private static readonly string[] kEffectNames =
    {
        "Instrument", "Pan", "PanFade", "Vibrato", "VibratoOff",
        "SongVolume", "SongVolumeFade", "Tempo", "TempoFade",
        "Transpose", "ChannelTranpose", "Tremolo", "TremoloOff",
        "Volume", "VolumeFade", "Call", "VibratoFade",
        "PitchEnvelopeTo", "PitchEnvelopeFrom", "PitchEnvelopeOff",
        "FineTune", "EchoEnable", "EchoOff", "EchoSetup", "EchoVolumeFade",
        "PitchSlide", "PercussionDefine",
    };
    private static readonly string[] kKeys = { "C-", "C#", "D-", "D#", "E-", "F-", "F#", "G-", "G#", "A-", "A#", "B-" };

    private static string NoteToStr(int note)
    {
        if (note >= 72)
        {
            if (note == 72) return "-+-";   // don't write kof
            if (note == 73) return "---";   // want kof
            throw new InvalidDataException($"note {note}");
        }
        return kKeys[note % 12] + (note / 12 + 1).ToString(CultureInfo.InvariantCulture);
    }

    private static int FloorDiv(int a, int b) => (int)Math.Floor((double)a / b);

    /// <summary>A bank's three texts and its memory, as the extraction leaves them.</summary>
    internal sealed class Extracted
    {
        public int?[] Memory;
        public string SongText;
        // intro only
        public string SfxText;
        public MusicInfo Info;
        public Dictionary<int, byte[]> Brr;
    }

    internal sealed class Instrument { public int Sample, Decay, Attack, SustainLevel, SustainRate, Vxgain, PitchBase, Voll, Volr, Pitch; }

    internal sealed class MusicInfo
    {
        public List<(int File, int? Repeat)> Samples = new();
        public List<Instrument> Instruments = new(), SfxInstruments = new();
        public int[] NoteGateOff, NoteVolume;
    }

    // ------------------------------------------------------------------ extraction

    private sealed class Item
    {
        public string Kind;   // Song, SongList, Phrase, Pattern
        public int Ea;
        public string Name;
        public bool IsImported;
        public int Index;
        public List<object> Phrases;          // Item or string ("PhraseLoop a b")
        public List<Item> Songs, Patterns;
        public List<string> Lines;            // a pattern's lines, as written
    }

    private sealed class Extractor
    {
        public int?[] Memory = new int?[65536];
        private readonly Dictionary<int, Item> _types = new();
        private readonly PriorityQueue<Item, int> _queue = new();

        public int Byte(int ea) => Memory[ea] ?? throw new InvalidDataException($"sound memory 0x{ea:x} not loaded");
        public int Word(int ea) => Byte(ea) | Byte(ea + 1) * 256;

        public void LoadBank(Rom rom, int ea)
        {
            for (int j = 0; ; j++)
            {
                if (j > 256)
                    throw new InvalidDataException("sound bank");
                int numbytes = rom.GetWord(ea);
                int target = rom.GetWord(ea + 2);
                if (numbytes == 0)
                    return;
                ea += 4;
                for (int i = 0; i < numbytes; i++)
                {
                    Memory[target + i] = rom.GetByte(ea);
                    ea += 1;
                    if ((ea & 0xffff) < 0x8000)
                        ea += 0x8000;
                }
            }
        }

        public Item Get(int ea, string kind)
        {
            if (ea == 0)
                return null;
            if (ea < 256)
                throw new InvalidDataException($"sound address 0x{ea:x}");
            if (_types.TryGetValue(ea, out var a))
            {
                if (a.Kind != kind)
                    throw new InvalidDataException($"{a.Kind} / {kind} at 0x{ea:x}");
                return a;
            }
            a = new Item { Kind = kind, Ea = ea, Name = $"{kind}_0x{ea:x}" };
            _types[ea] = a;
            if (Memory[ea] != null)
            {
                _queue.Enqueue(a, ea);
                a.IsImported = false;
            }
            else
                a.IsImported = true;
            return a;
        }

        private void DecodePattern(Item pattern, int? nextEa)
        {
            int ea = pattern.Ea, startEa = ea;
            pattern.Lines = new List<string>();
            while (true)
            {
                if (ea != startEa && ea == nextEa)
                {
                    pattern.Lines.Add("Fallthrough ");
                    return;
                }
                int? noteLength = null, volstuff = null;
                int cmd = Byte(ea++);
                if (cmd == 0)
                    break;
                if ((cmd & 0x80) == 0)
                {
                    noteLength = cmd;
                    cmd = Byte(ea++);
                    if ((cmd & 0x80) == 0)
                    {
                        volstuff = cmd;
                        cmd = Byte(ea++);
                    }
                }
                if (cmd == 0xef)
                {
                    int addr = Word(ea), loops = Byte(ea + 2);
                    ea += 3;
                    var p = Get(addr, "Pattern");
                    pattern.Lines.Add("Call " + (p?.Name ?? throw new InvalidDataException("call to 0")) + " " + loops);
                }
                else if (cmd >= 0xe0)
                {
                    if (noteLength != null || volstuff != null)
                        throw new InvalidDataException("effect with a length");
                    int x = kEffectByteLength[cmd - 0xe0];
                    var args = Enumerable.Range(0, x).Select(i => Byte(ea + i).ToString(CultureInfo.InvariantCulture)).ToArray();
                    ea += x;
                    pattern.Lines.Add(kEffectNames[cmd - 0xe0] + " " + string.Join(" ", args));
                }
                else
                {
                    var s = new StringBuilder(NoteToStr(cmd & 0x7f));
                    s.Append(noteLength != null ? " " + noteLength.Value.ToString(CultureInfo.InvariantCulture).PadLeft(2) : " --");
                    s.Append(volstuff != null ? " " + volstuff.Value.ToString("x", CultureInfo.InvariantCulture).PadLeft(2) : " --");
                    pattern.Lines.Add(s.ToString());
                }
            }
        }

        private void DecodeSong(Item song)
        {
            int ea = song.Ea;
            song.Phrases = new List<object>();
            var easInPhrase = new List<int>();
            while (true)
            {
                easInPhrase.Add(ea);
                int phrase = Word(ea);
                if (phrase == 0)
                    break;
                if (phrase < 0x100)
                {
                    if (phrase == 0x80 || phrase == 0x81)
                        throw new InvalidDataException("phrase loop");
                    int tgt = Word(ea + 2);
                    if (!easInPhrase.Contains(tgt))
                        throw new InvalidDataException("phrase loop target");
                    song.Phrases.Add($"PhraseLoop {phrase} {FloorDiv(tgt - ea, 2)}");
                    ea += 4;
                }
                else
                {
                    song.Phrases.Add(Get(phrase, "Phrase"));
                    ea += 2;
                }
            }
        }

        public string PrintSong(string song, int songsInBank)
        {
            var list = Get(0xd000, "SongList");
            list.Songs = new List<Item>();
            for (int i = 0; i < songsInBank; i++)
            {
                var s = Get(Word(0xd000 + i * 2), "Song");
                if (s != null)
                    s.Index = i;
                list.Songs.Add(s);
            }
            if (song is "intro" or "lightworld")
                foreach (int ea in new[] { 0xD878, 0xD8A8, 0xD8B8, 0xDf11, 0xe37c })
                    Get(ea, "Phrase");
            if (song == "indoor")
            {
                Get(0xDc5e, "Phrase");
                Get(0xDc6e, "Phrase");
                Get(0xe905, "Pattern");
                Get(0xe94a, "Phrase");
            }
            if (song == "ending")
                Get(0x2a10, "Phrase");
            while (_queue.TryDequeue(out var item, out _))
            {
                int? next = _queue.TryPeek(out _, out int nextEa) ? nextEa : null;
                switch (item.Kind)
                {
                    case "Song": DecodeSong(item); break;
                    case "SongList": break;   // no need
                    case "Phrase": item.Patterns = Enumerable.Range(0, 8).Select(i => Get(Word(item.Ea + i * 2), "Pattern")).ToList(); break;
                    case "Pattern": DecodePattern(item, next); break;
                }
            }
            var f = new StringBuilder();
            foreach (var b in _types.OrderBy(kv => kv.Key).Select(kv => kv.Value))
            {
                if (b.IsImported)
                    continue;
                switch (b.Kind)
                {
                    case "Song":
                        f.Append($"# Song index {b.Index}\n[Song_0x{b.Ea:x}]\n");
                        foreach (var x in b.Phrases)
                            f.Append(x is Item it ? it.Name : (string)x).Append('\n');
                        break;
                    case "SongList":
                        f.Append($"[SongList_0x{b.Ea:x}]\n");
                        foreach (var x in b.Songs)
                            f.Append(x == null ? "None" : x.Name).Append('\n');
                        break;
                    case "Phrase":
                        f.Append($"[Phrase_0x{b.Ea:x}]\n");
                        foreach (var x in b.Patterns)
                            f.Append(x == null ? "None" : x.Name).Append('\n');
                        break;
                    case "Pattern":
                        f.Append($"[Pattern_0x{b.Ea:x}]\n");
                        foreach (var l in b.Lines)
                            f.Append(l).Append('\n');
                        break;
                }
                f.Append('\n');
            }
            return f.ToString();
        }

        /// <summary>The samples' BRR data (dump_brr_audio: each one up to its block with the end flag).</summary>
        public Dictionary<int, byte[]> Brr()
        {
            var r = new Dictionary<int, byte[]>();
            for (int idx = 0; idx < 25; idx++)
            {
                int start = Word(0x3c00 + idx * 4);
                int ea = 0;
                while (true)
                {
                    int cmd = Byte(start + ea);
                    ea += 9;
                    if ((cmd & 1) != 0)
                        break;
                }
                r[idx] = Enumerable.Range(0, ea).Select(x => (byte)Byte(start + x)).ToArray();
            }
            return r;
        }

        public MusicInfo Info()
        {
            var info = new MusicInfo();
            var kDupSamples = new Dictionary<int, int> { [10] = 9, [20] = 19 };
            for (int i = 0; i < 25; i++)
            {
                int start = Word(0x3c00 + i * 4), rep = Word(0x3c00 + i * 4 + 2);
                int? repeat = (Byte(start) & 2) != 0 ? FloorDiv(rep - start, 9) * 16 : null;
                info.Samples.Add((kDupSamples.GetValueOrDefault(i, i), repeat));
            }
            void Adsr(int ea, Instrument x)
            {
                int adsr1 = Byte(ea), adsr2 = Byte(ea + 1), gain = Byte(ea + 2);
                x.Decay = (adsr1 >> 4) & 7;
                x.Attack = adsr1 & 0xf;
                x.SustainLevel = adsr2 >> 5;
                x.SustainRate = adsr2 & 0x1f;
                x.Vxgain = gain;
            }
            for (int i = 0; i < 25; i++)
            {
                int ea = 0x3d00 + i * 6;
                var x = new Instrument { Sample = Byte(ea) };
                Adsr(ea + 1, x);
                x.PitchBase = Byte(ea + 4) << 8 | Byte(ea + 5);
                info.Instruments.Add(x);
            }
            info.NoteGateOff = Enumerable.Range(0x3D96, 8).Select(Byte).ToArray();
            info.NoteVolume = Enumerable.Range(0x3D9E, 16).Select(Byte).ToArray();
            for (int i = 0; i < 25; i++)
            {
                int ea = 0x3e00 + i * 9;
                var x = new Instrument { Voll = Byte(ea), Volr = Byte(ea + 1), Pitch = Word(ea + 2), Sample = Byte(ea + 4) };
                Adsr(ea + 5, x);
                x.PitchBase = Byte(ea + 8);
                info.SfxInstruments.Add(x);
            }
            return info;
        }

        private List<(string Cmd, string Note, int? Nl, int? Vl, int? Vr)> DecodeSfx(int ea, int nextAddr)
        {
            var r = new List<(string, string, int?, int?, int?)>();
            while (true)
            {
                if (ea == nextAddr)
                {
                    r.Add(("Fallthrough", "\0", null, null, null));
                    return r;
                }
                int b = Byte(ea++);
                if (b == 0)
                    return r;
                int? nl = null, vl = null, vr = null;
                if ((b & 0x80) == 0)
                {
                    nl = b;
                    b = Byte(ea++);
                    if ((b & 0x80) == 0)
                    {
                        vl = b;
                        b = Byte(ea++);
                        if ((b & 0x80) == 0)
                        {
                            vr = b;
                            b = Byte(ea++);
                        }
                    }
                }
                if (b == 0xe0)
                {
                    if (nl != null || vl != null || vr != null)
                        throw new InvalidDataException("sfx instrument");
                    b = Byte(ea++);
                    r.Add(($"SetInstrument {b}", "\0", null, null, null));
                }
                else if (b == 0xf9)
                {
                    b = Byte(ea++);
                    int b0 = Byte(ea), b1 = Byte(ea + 1), b2 = Byte(ea + 2);
                    ea += 3;
                    r.Add(($"PitchSlide {b0} {b1} {b2}", NoteToStr(b & 0x7f), nl, vl, vr));
                }
                else if (b == 0xf1)
                {
                    int b0 = Byte(ea), b1 = Byte(ea + 1), b2 = Byte(ea + 2);
                    ea += 3;
                    r.Add(($"PitchSlide {b0} {b1} {b2}", null, nl, vl, vr));
                }
                else if (b == 0xff)
                {
                    if (nl != null || vl != null || vr != null)
                        throw new InvalidDataException("sfx restart");
                    r.Add(("Restart", "\0", null, null, null));
                    return r;
                }
                else
                    r.Add((null, NoteToStr(b & 0x7f), nl, vl, vr));
            }
        }

        public string PrintAllSfx()
        {
            var f = new StringBuilder();
            var items = new SortedSet<int>();
            void Top(int baseAddr, int num, string name)
            {
                f.Append($"[{name}_0x{baseAddr:x}]\n");
                int nextEa = baseAddr + num * 2, echoEa = nextEa + num;
                for (int i = 0; i < num; i++)
                {
                    int ea = Word(baseAddr + i * 2);
                    string t;
                    if (ea == 0)
                        t = "None";
                    else
                    {
                        items.Add(ea);
                        t = $"Sfx_0x{ea:x}";
                    }
                    if (name == "SfxPort1")
                        f.Append($"{t},{Byte(nextEa + i)}\n");
                    else
                        f.Append($"{t},{Byte(nextEa + i)},{Byte(echoEa + i)}\n");
                }
                f.Append('\n');
            }
            Top(0x17c0, 32, "SfxPort1");
            Top(0x1820, 63, "SfxPort2");
            Top(0x191c, 63, "SfxPort3");
            foreach (int a in new[] { 0x1a5b, 0x1d1c, 0x1ee2, 0x1f13, 0x1f1c, 0x252d, 0x2533, 0x26a2, 0x277e, 0x279d, 0x27c9, 0x27f6, 0x2807, 0x2818, 0x2829, 0x2831, 0x284a })
                items.Add(a);
            var list = items.ToList();
            for (int i = 0; i < list.Count; i++)
            {
                f.Append($"[Sfx_0x{list[i]:x}]\n");
                int nextAddr = i + 1 < list.Count ? list[i + 1] : 0;
                foreach (var r in DecodeSfx(list[i], nextAddr))
                {
                    if (r.Note != "\0")
                    {
                        string aa = r.Note ?? ".  ";
                        string bb = r.Nl == null ? "--" : r.Nl.Value.ToString(CultureInfo.InvariantCulture).PadLeft(2);
                        string cc = r.Vl == null ? "---" : r.Vl.Value.ToString(CultureInfo.InvariantCulture).PadLeft(3);
                        string dd = r.Vr == null ? "---" : r.Vr.Value.ToString(CultureInfo.InvariantCulture).PadLeft(3);
                        string r0 = r.Cmd == null ? "" : " " + r.Cmd;
                        f.Append($"{aa} {bb} {cc} {dd}{r0}\n");
                    }
                    else
                        f.Append(r.Cmd).Append('\n');
                }
                f.Append('\n');
            }
            return f.ToString();
        }
    }

    /// <summary>The banks the asset tool extracts and compiles, in its order.</summary>
    public static readonly string[] Songs = { "intro", "indoor", "ending" };

    public static Extracted Extract(Rom rom, RomLayout L, string song)
    {
        var x = new Extractor();
        int songsInBank;
        switch (song)
        {
            case "intro":
                x.LoadBank(rom, L.SoundBankIntro);
                songsInBank = (x.Word(0xd000) - 0xd000) / 2;
                break;
            case "indoor":
                x.LoadBank(rom, L.SoundBankIndoor);
                songsInBank = (0xd046 - 0xd000) / 2;
                break;
            case "ending":
                x.LoadBank(rom, L.SoundBankEnding);
                songsInBank = (0xd046 - 0xd000) / 2;
                break;
            default:
                throw new ArgumentException(song);
        }
        var e = new Extracted { Memory = (int?[])x.Memory.Clone(), SongText = x.PrintSong(song, songsInBank) };
        if (song == "intro")
        {
            e.Brr = x.Brr();
            e.Info = x.Info();
            e.SfxText = x.PrintAllSfx();
        }
        return e;
    }

    // ------------------------------------------------------------------ compilation

    private sealed class Ent
    {
        public string Kind;   // Song, SongList, Phrase, Pattern, SfxPattern, SfxList
        public string Name;
        public bool Defined;
        public int? Ea;
        public int WriteAddr;
        public List<object> Phrases;            // Ent or (loops, jmp)
        public List<Ent> Songs, Patterns;
        public List<(string Cmd, object Args, int? Nl, int? Vs)> Lines;
        public bool Fallthrough;
        public List<string> SfxLines;
        public List<int> Next, Echo;
    }

    private static readonly Dictionary<string, int> kEffectNamesDict = kEffectNames.Select((a, i) => (a, i)).ToDictionary(t => t.a, t => t.i);
    private static readonly Dictionary<string, int> kKeysDict = BuildKeys();

    private static Dictionary<string, int> BuildKeys()
    {
        var d = new Dictionary<string, int>();
        for (int i = 0; i < kKeys.Length; i++)
            for (int j = 0; j < 6; j++)
                d[kKeys[i] + (j + 1)] = i + j * 12;
        d["-+-"] = 72;
        d["---"] = 73;
        return d;
    }

    private sealed class Compiler
    {
        public readonly Dictionary<string, Ent> Types = new();
        public readonly int?[] Memory = new int?[65536];
        private readonly List<(int Pos, Ent Target)> _relocs = new();
        public int? Addr;

        public Ent Get(string nam, string kind, bool isCreate)
        {
            if (nam == "None")
            {
                if (isCreate)
                    throw new InvalidDataException("None defined");
                return null;
            }
            if (Types.TryGetValue(nam, out var a))
            {
                if (isCreate)
                {
                    if (a.Defined)
                        throw new InvalidDataException($"{nam} already defined");
                    a.Defined = true;
                }
                if (a.Kind != kind)
                    throw new InvalidDataException($"{nam}: {a.Kind} / {kind}");
                return a;
            }
            a = new Ent { Kind = kind, Name = nam, Defined = isCreate };
            Types[nam] = a;
            int at = nam.IndexOf("_0x", StringComparison.Ordinal);
            if (at >= 0)
                a.Ea = int.Parse(nam.Substring(at + 3), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return a;
        }

        public List<Ent> ProcessFile(string file)
        {
            var sorted = new List<Ent>();
            void AddCollect(string heading, List<string> collect)
            {
                string caption = heading.Trim('[', ']').Split(' ', 2)[0];
                Ent r;
                if (caption.StartsWith("Song_", StringComparison.Ordinal))
                {
                    r = Get(caption, "Song", true);
                    r.Phrases = new List<object>();
                    foreach (string line in collect)
                    {
                        var parts = line.Split(' ');
                        if (parts[0] == "PhraseLoop")
                            r.Phrases.Add((int.Parse(parts[1], CultureInfo.InvariantCulture), int.Parse(parts[2], CultureInfo.InvariantCulture)));
                        else
                            r.Phrases.Add(Get(parts[0], "Phrase", false));
                    }
                }
                else if (caption.StartsWith("Phrase_", StringComparison.Ordinal))
                {
                    r = Get(caption, "Phrase", true);
                    if (collect.Count != 8)
                        throw new InvalidDataException("phrase");
                    r.Patterns = collect.Select(l => Get(l, "Pattern", false)).ToList();
                }
                else if (caption.StartsWith("Pattern_", StringComparison.Ordinal))
                {
                    r = Get(caption, "Pattern", true);
                    r.Lines = new List<(string, object, int?, int?)>();
                    r.Fallthrough = false;
                    foreach (string line in collect)
                    {
                        if (r.Fallthrough)
                            throw new InvalidDataException("after a fallthrough");
                        var parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
                        string cmd = parts[0];
                        var args = parts.Skip(1).ToArray();
                        if (cmd == "Call")
                        {
                            if (args.Length != 2)
                                throw new InvalidDataException("call");
                            r.Lines.Add(("Call", (Get(args[0], "Pattern", false), int.Parse(args[1], CultureInfo.InvariantCulture)), null, null));
                        }
                        else if (cmd == "Fallthrough")
                            r.Fallthrough = true;
                        else if (kEffectNamesDict.ContainsKey(cmd))
                            r.Lines.Add((cmd, args.Select(a => int.Parse(a, CultureInfo.InvariantCulture)).ToArray(), null, null));
                        else if (kKeysDict.ContainsKey(cmd))
                        {
                            if (args.Length != 2)
                                throw new InvalidDataException("note");
                            int? nl = args[0] == "--" ? null : int.Parse(args[0], CultureInfo.InvariantCulture);
                            int? vs = args[1] == "--" ? null : int.Parse(args[1], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                            r.Lines.Add((cmd, args, nl, vs));
                        }
                        else
                            throw new InvalidDataException($"pattern line {cmd}");
                    }
                }
                else if (caption.StartsWith("SongList_", StringComparison.Ordinal))
                {
                    r = Get(caption, "SongList", true);
                    r.Songs = collect.Select(l => Get(l, "Song", false)).ToList();
                }
                else if (caption.StartsWith("Sfx_", StringComparison.Ordinal))
                {
                    r = Get(caption, "SfxPattern", true);
                    r.SfxLines = collect;
                }
                else if (caption.StartsWith("SfxPort", StringComparison.Ordinal))
                {
                    r = Get(caption, "SfxList", true);
                    r.Patterns = new List<Ent>();
                    r.Next = new List<int>();
                    r.Echo = new List<int>();
                    foreach (string line in collect)
                    {
                        var p = line.Split(',');
                        r.Patterns.Add(Get(p[0], "SfxPattern", false));
                        r.Next.Add(int.Parse(p[1], CultureInfo.InvariantCulture));
                        if (p.Length >= 3)
                            r.Echo.Add(int.Parse(p[2], CultureInfo.InvariantCulture));
                    }
                    if (r.Echo.Count != 0 && r.Echo.Count != collect.Count)
                        throw new InvalidDataException("sfx echo");
                }
                else
                    throw new InvalidDataException($"heading {heading}");
                sorted.Add(r);
            }
            List<string> collectLines = null;
            string head = null;
            foreach (string raw in file.Split('\n'))
            {
                string line = raw.Trim();
                if (line == "" || line.StartsWith('#'))
                    continue;
                if (line.StartsWith('['))
                {
                    if (head != null)
                        AddCollect(head, collectLines);
                    head = line;
                    collectLines = new List<string>();
                }
                else
                    collectLines.Add(line);
            }
            if (head != null)
                AddCollect(head, collectLines);
            return sorted;
        }

        public void Write(IEnumerable<int> data)
        {
            foreach (int d in data)
            {
                if (Memory[Addr.Value] != null)
                    throw new InvalidDataException($"0x{Addr.Value:x} written twice");
                Memory[Addr.Value] = d;
                Addr++;
            }
        }

        public void WriteAt(int a, IEnumerable<int> data)
        {
            foreach (int d in data)
                Memory[a++] = d;
        }

        public void WriteWord(int a, int v)
        {
            Memory[a] = v & 0xff;
            Memory[a + 1] = v >> 8 & 0xff;
        }

        private void WriteReloc(Ent r)
        {
            Write(new[] { 0, 0 });
            if (r != null)
                _relocs.Add((Addr.Value - 2, r));
        }

        private static readonly int[] kGapStartAddrs = { 0x2b00, 0x2880, 0xd000 };

        public void WriteObj(Ent what)
        {
            if (what.Ea != null)
            {
                if (Addr == null || kGapStartAddrs.Contains(what.Ea.Value))
                    Addr = what.Ea;
                else if (what.Ea != Addr)
                    throw new InvalidDataException($"{what.Name}: 0x{what.Ea:x} != 0x{Addr:x}");
            }
            if (Addr == null)
                throw new InvalidDataException("no address");
            what.WriteAddr = Addr.Value;
            switch (what.Kind)
            {
                case "Phrase":
                    for (int i = 0; i < 8; i++)
                        WriteReloc(what.Patterns[i]);
                    break;
                case "Pattern":
                    foreach (var (cmd, args, nl, vs) in what.Lines)
                    {
                        if (nl != null) Write(new[] { nl.Value });
                        if (vs != null) Write(new[] { vs.Value });
                        if (kKeysDict.TryGetValue(cmd, out int key))
                            Write(new[] { 0x80 | key });
                        else if (cmd == "Call")
                        {
                            var (target, loops) = ((Ent, int))args;
                            Write(new[] { 0xef, 0, 0, loops });
                            _relocs.Add((Addr.Value - 3, target));
                        }
                        else if (kEffectNamesDict.TryGetValue(cmd, out int i))
                        {
                            var a = (int[])args;
                            if (a.Length != kEffectByteLength[i])
                                throw new InvalidDataException("effect arguments");
                            Write(new[] { 0xe0 + i });
                            Write(a);
                        }
                    }
                    if (!what.Fallthrough)
                        Write(new[] { 0 });
                    break;
                case "Song":
                    foreach (var phrase in what.Phrases)
                    {
                        if (phrase is ValueTuple<int, int> loop)
                        {
                            int i = Addr.Value + loop.Item2 * 2;
                            Write(new[] { loop.Item1, 0 });
                            Write(new[] { i & 0xff, i >> 8 });
                        }
                        else
                            WriteReloc((Ent)phrase);
                    }
                    Write(new[] { 0, 0 });
                    break;
                case "SongList":
                    foreach (var s in what.Songs)
                        WriteReloc(s);
                    break;
                case "SfxPattern":
                    WriteSfxPattern(what);
                    break;
                case "SfxList":
                    foreach (var p in what.Patterns)
                        WriteReloc(p);
                    Write(what.Next);
                    Write(what.Echo);
                    break;
                default:
                    throw new InvalidDataException(what.Kind);
            }
        }

        private void WriteSfxPattern(Ent o)
        {
            for (int i = 0; i < o.SfxLines.Count; i++)
            {
                var parts = Regex.Split(o.SfxLines[i], " +");
                string cmd = parts[0];
                var args = parts.Skip(1).ToArray();
                if (cmd == "SetInstrument")
                {
                    if (args.Length != 1)
                        throw new InvalidDataException("SetInstrument");
                    Write(new[] { 0xe0, int.Parse(args[0], CultureInfo.InvariantCulture) });
                }
                else if (cmd == "Restart")
                {
                    Write(new[] { 0xff });
                    if (i != o.SfxLines.Count - 1)
                        throw new InvalidDataException("Restart");
                    return;
                }
                else if (cmd == "Fallthrough")
                {
                    if (i != o.SfxLines.Count - 1)
                        throw new InvalidDataException("Fallthrough");
                    return;
                }
                else if (kKeysDict.ContainsKey(cmd) || cmd == ".")
                {
                    if (args[0] != "--")
                    {
                        Write(new[] { int.Parse(args[0], CultureInfo.InvariantCulture) });
                        if (args[1] != "---")
                        {
                            Write(new[] { int.Parse(args[1], CultureInfo.InvariantCulture) });
                            if (args[2] != "---")
                                Write(new[] { int.Parse(args[2], CultureInfo.InvariantCulture) });
                        }
                    }
                    if (args.Length >= 4)
                    {
                        if (args[3] != "PitchSlide")
                            throw new InvalidDataException("PitchSlide");
                        int a4 = int.Parse(args[4], CultureInfo.InvariantCulture), a5 = int.Parse(args[5], CultureInfo.InvariantCulture), a6 = int.Parse(args[6], CultureInfo.InvariantCulture);
                        if (cmd == ".")
                            Write(new[] { 0xf1, a4, a5, a6 });
                        else
                            Write(new[] { 0xf9, kKeysDict[cmd] | 0x80, a4, a5, a6 });
                    }
                    else
                        Write(new[] { kKeysDict[cmd] | 0x80 });
                }
                else
                    throw new InvalidDataException($"sfx line {cmd}");
            }
            Write(new[] { 0 });
        }

        public void ProcessRelocs()
        {
            foreach (var (p, r) in _relocs)
            {
                Memory[p + 0] = r.WriteAddr & 0xff;
                Memory[p + 1] = r.WriteAddr >> 8;
            }
        }
    }

    /// <summary>A bank compiled from its extraction (print_song), as the sound chip loads it.</summary>
    public static byte[] Compile(string song, Extracted e)
    {
        var s = new Compiler();
        var ents = s.ProcessFile(e.SongText);
        if (song == "intro")
            ents.AddRange(s.ProcessFile(e.SfxText));
        var sorted = ents.OrderBy(x => x.Ea ?? int.MinValue).ToList();   // (stable, as Python's sorted)

        if (song == "intro")
        {
            s.Addr = 0x4000;
            var sampleToAddr = new Dictionary<int, int>();
            var info = e.Info;
            for (int i = 0; i < info.Samples.Count; i++)
            {
                var (file, repeat) = info.Samples[i];
                if (!sampleToAddr.ContainsKey(file))
                {
                    sampleToAddr[file] = s.Addr.Value;
                    s.Write(e.Brr[file].Select(b => (int)b));
                }
                int addr = sampleToAddr[file];
                s.WriteWord(0x3c00 + i * 4, addr);
                s.WriteWord(0x3c00 + i * 4 + 2, repeat != null ? addr + FloorDiv(repeat.Value, 16) * 9 : s.Addr.Value);
            }
            for (int i = 0; i < 6; i++)
                s.WriteWord(0x3c64 + i * 2, 0xffff);
            for (int i = 0; i < info.Instruments.Count; i++)
            {
                var x = info.Instruments[i];
                int ea = 0x3d00 + i * 6;
                s.Memory[ea + 0] = x.Sample;
                s.Memory[ea + 1] = 0x80 | x.Decay << 4 | x.Attack;
                s.Memory[ea + 2] = x.SustainLevel << 5 | x.SustainRate;
                s.Memory[ea + 3] = x.Vxgain;
                s.Memory[ea + 4] = x.PitchBase >> 8;
                s.Memory[ea + 5] = x.PitchBase & 0xff;
            }
            s.WriteAt(0x3D96, info.NoteGateOff);
            s.WriteAt(0x3D9e, info.NoteVolume);
            for (int i = 0; i < info.SfxInstruments.Count; i++)
            {
                var x = info.SfxInstruments[i];
                int ea = 0x3e00 + i * 9;
                s.Memory[ea + 0] = x.Voll;
                s.Memory[ea + 1] = x.Volr;
                s.WriteWord(ea + 2, x.Pitch);
                s.Memory[ea + 4] = x.Sample;
                s.Memory[ea + 5] = 0x80 | x.Decay << 4 | x.Attack;
                s.Memory[ea + 6] = x.SustainLevel << 5 | x.SustainRate;
                s.Memory[ea + 7] = x.Vxgain;
                s.Memory[ea + 8] = x.PitchBase;
            }
        }
        s.Addr = null;
        foreach (var ent in sorted)
            s.WriteObj(ent);
        if (song == "indoor")
        {
            var t = s.Types["Song_0x2880"];
            t.Defined = true;
            t.WriteAddr = 0x2880;
        }
        foreach (var ent in s.Types.Values)
            if (!ent.Defined)
                throw new InvalidDataException($"Symbol {ent.Name} not defined");
        s.ProcessRelocs();

        // compare_with_orig: every byte written is the bank's own
        for (int i = 0; i < 65536; i++)
            if (s.Memory[i] != null && s.Memory[i] != (e.Memory[i] ?? 0))
                throw new InvalidDataException($"The sound bank {song} does not compile back to itself (0x{i:x}).");

        // produce_loadable_seq
        var r = new List<byte>();
        int start = 0, p = 0;
        while (start < 0x10000)
        {
            while (p < 0x10000 && s.Memory[p] != null)
                p++;
            int j = p;
            while (p < 0x10000 && s.Memory[p] == null)
                p++;
            if (j == start)
            {
                start = p;
                continue;
            }
            int n = j - start;
            if (n >> 8 > 255)
                throw new InvalidDataException("sound block too long");
            r.AddRange(new[] { (byte)(n & 0xff), (byte)(n >> 8), (byte)(start & 0xff), (byte)(start >> 8) });
            for (int k = start; k < j; k++)
                r.Add(checked((byte)s.Memory[k].Value));
            start = p;
        }
        r.Add(0);
        r.Add(0);
        return r.ToArray();
    }
}
