using System;
using System.Collections.Generic;
using System.Text;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

// Mods' texts in the game's own text boxes (same letters, window, sound and scrolling as the game's messages).
// int hello = Game.Texts.Add("Hello [Name]! The slimes came out of the well.").Id;
// Game.Texts.Show(hello);
// Plain text is cut into lines for the box: 3 lines, then it scrolls a line at a time, waiting for a button
// every 3 lines. The game's commands can be written in brackets like in the game's own texts (zelda3
// assets/dialogue.txt): [Name] (the player's name), [Waitkey], [Scroll], [2], [3] (line 2 / 3),
// [Clear] (the box emptied), [Speed nn], [Wait nn], [Color nn], [Window nn], [Choose] and [Choose2] / [Choose3] (answers), and the
// symbols [A] [B] [X] [Y] [Up] [Down] [Left] [Right] [...] [Ankh] [Waves] [Snake] [LinkL] [LinkR] [1HeartL]...
// When a text holds [2], [3] or [Scroll] itself, it is used as written (no automatic lines).
// Texts use the letters of the game's language (its data's: the USA's, or a European version's with its accents);
// with the Japanese data, any text works: what its font lacks becomes its nearest (capitals, its marks).
public sealed partial class TextRegistry
{
    /// <summary>First id given to mods' texts (the game's own go up to about 400).</summary>
    internal int FirstId => 0x1000;

    /// <summary>Characters on a line of the text box.</summary>
    public int LineLength => JapaneseMessages.InUse ? 13 : 28;   // the Japanese window: 19 tiles of 11-pixel glyphs

    private readonly Dictionary<int, byte[]> s_texts = new();
    private int s_next;

    // The game's alphabet in its language (DialogueAlphabets: index = letter code); in the original codes (the USA's)
    // its commands from 0x67, in the new ones (the European versions') from 0x7f (zelda3 text_compression.py).
    private static string[] kAlphabet => DialogueAlphabets.Current;
    private static bool NewCodes => DialogueAlphabets.NewFormat;
    // a European version's own codes, as its ROM has them (France, Germany): commands from 0x70, words from 0x90
    private static bool RomCodes => DialogueAlphabets.RomEuropeanCodes;
    private readonly string[] kCommands =
    {
        "NextPic", "Choose", "Item", "Name", "Window", "Number", "Position", "ScrollSpd", "Selchg", "Unused_Crash",
        "Choose3", "Choose2", "Scroll", "1", "2", "3", "Color", "Wait", "Sound", "Speed", "Unused_Mark",
        "Unused_Mark2", "Clear", "Waitkey",
    };
    private readonly bool[] kCommandHasParam =
    {
        false, false, false, false, true, true, true, true, false, false, false, false, false, false, false, false,
        true, true, true, true, false, false, false, false,
    };
    private const int kCommandStart = 0x67, kEnd = 0x7f;

    internal void StartMessages() => ModHost.Story.CustomMessage ??= Lookup;

    /// <summary>
    /// The objects' API's texts (Triforge.Api): a message's text as it is now (a translation, a mod's own, one made
    /// when shown), asked before the texts registered here; null: none.
    /// </summary>
    internal Func<int, string> TextOf;

    private readonly Dictionary<string, byte[]> s_encoded = new(StringComparer.Ordinal);

    private byte[] Lookup(int id)
    {
        if (TextOf?.Invoke(id) is { } text)
        {
            // the same text is asked several times while its box shows: encoded once
            if (!s_encoded.TryGetValue(text, out var b))
            {
                if (s_encoded.Count > 2048)
                    s_encoded.Clear();
                s_encoded[text] = b = Encode(text);
            }
            return b;
        }
        return s_texts.TryGetValue(id, out var own) ? own : null;
    }

    /// <summary>The number of the game's own messages (its files' language).</summary>
    internal int GameMessageCount
    {
        get
        {
            if (JapaneseMessages.InUse)
                return JapaneseMessages.Count;   // the Japanese text: its own format
            var all = TypeHelpers.FindIndexInMemblk(ZeldaRtl.Env.dialogue_blk, 1);
            int n = 0;
            while (TypeHelpers.FindIndexInMemblk(all, n).ptr != null)
                n++;
            return n;
        }
    }

    /// <summary>
    /// One of the game's own messages as written in its files, in the notation of the texts here (zelda3
    /// assets/dialogue.txt: letters, [commands] with their two-digit numbers, the symbols); null past the last.
    /// </summary>
    public string GameMessage(MessageId message) => GameMessage((int)message);
    internal string GameMessage(int message)
    {
        if (JapaneseMessages.InUse)
            return JapaneseMessages.Read(message);
        var dict = TypeHelpers.FindIndexInMemblk(ZeldaRtl.Env.dialogue_blk, 0);
        var m = TypeHelpers.FindIndexInMemblk(TypeHelpers.FindIndexInMemblk(ZeldaRtl.Env.dialogue_blk, 1), message);
        if (m.ptr == null)
            return null;
        var sb = new StringBuilder();
        Decode(m.ptr, m.offset, m.size, dict, sb);
        return sb.ToString();
    }

    private static int kDictBase => RomCodes ? DialogueAlphabets.RomEuropeanDictionaryStart : 0x88;

    private void Decode(byte[] p, int off, int size, MemBlk dict, StringBuilder sb)
    {
        int end = off + size;
        for (int i = off; i < end;)
        {
            byte c = p[i++];
            if (c == kEnd)
                break;
            if (RomCodes && c >= DialogueAlphabets.RomEuropeanCommandStart && c < kDictBase)
            {
                int k = c - DialogueAlphabets.RomEuropeanCommandStart;
                if (k < DialogueAlphabets.RomEuropeanCommands.Length)
                {
                    var (name, hasValue) = DialogueAlphabets.RomEuropeanCommands[k];
                    sb.Append('[').Append(name);
                    if (hasValue && i < end)
                        sb.Append(' ').Append(p[i++].ToString("D2"));
                    sb.Append(']');
                }
                continue;
            }
            if (NewCodes && c >= 0x80 && c < kDictBase)
            {
                sb.Append(NewCommand(c, i < end ? p[i] : (byte)0, ref i));
                continue;
            }
            if (c >= kDictBase)
            {
                var word = TypeHelpers.FindIndexInMemblk(dict, c - kDictBase);
                if (word.ptr != null)
                    Decode(word.ptr, word.offset, word.size, dict, sb);
            }
            else if (!NewCodes && !RomCodes && c >= kCommandStart)
            {
                int k = c - kCommandStart;
                sb.Append('[').Append(kCommands[k]);
                if (kCommandHasParam[k] && i < end)
                    sb.Append(' ').Append(p[i++].ToString("D2"));
                sb.Append(']');
            }
            else
                sb.Append(c < kAlphabet.Length ? kAlphabet[c] : "?");
        }
    }

    // A command of the new codes as written here (the game's own reading: Messaging.Text_DecodeCmd).
    private static string NewCommand(byte c, byte next, ref int i)
    {
        string[] simple = { "Scroll", "Waitkey", "1", "2", "3", "Name", "Name" };
        if (c < 0x87)
            return $"[{simple[c - 0x80]}]";
        i++;
        int v = next & 0xf;
        switch (next >> 4)
        {
            case 0: return $"[Wait {v:D2}]";
            case 1: return $"[Color {v:D2}]";
            case 2: return $"[Number {v:D2}]";
            case 3: return $"[Speed {v:D2}]";
            case 4: return "[Sound 45]";
            case 8:
                string[] ext = { "[Choose]", "[Choose2]", "[Choose3]", "[Selchg]", "[Item]", "[NextPic]", "[Window 02]", "[Position 00]", "[Position 01]" };
                return next - 0x80 < ext.Length ? ext[next - 0x80] : "";
        }
        return "";
    }

    // A command written here in the new codes (zelda3 text_compression.py's kCmdInfo); null: unknown.
    private static byte[] NewCommandBytes(string cmd, int? param)
    {
        int p = param ?? 0;
        return cmd switch
        {
            "Scroll" => new byte[] { 0x80 },
            "Waitkey" => new byte[] { 0x81 },
            "Clear" => new byte[] { 0x80, 0x80, 0x80, 0x82 },   // (no such command there: its three lines gone up)
            "1" => new byte[] { 0x82 },
            "2" => new byte[] { 0x83 },
            "3" => new byte[] { 0x84 },
            "Name" => new byte[] { 0x85 },
            "Wait" => new byte[] { 0x87, (byte)(p & 0xf) },
            "Color" => new byte[] { 0x87, (byte)(0x10 | p & 0xf) },
            "Number" => new byte[] { 0x87, (byte)(0x20 | p & 0xf) },
            "Speed" => new byte[] { 0x87, (byte)(0x30 | p & 0xf) },
            "Sound" => p == 45 ? new byte[] { 0x87, 0x40 } : System.Array.Empty<byte>(),
            "Choose" => new byte[] { 0x87, 0x80 },
            "Choose2" => new byte[] { 0x87, 0x81 },
            "Choose3" => new byte[] { 0x87, 0x82 },
            "Selchg" => new byte[] { 0x87, 0x83 },
            "Item" => new byte[] { 0x87, 0x84 },
            "NextPic" => new byte[] { 0x87, 0x85 },
            "Window" => p == 2 ? new byte[] { 0x87, 0x86 } : System.Array.Empty<byte>(),
            "Position" => new byte[] { 0x87, (byte)(p == 1 ? 0x88 : 0x87) },
            "ScrollSpd" => System.Array.Empty<byte>(),
            _ => null,
        };
    }

    /// <summary>A text in the notation here as the game's bytes (for the API's checks); throws on unknown [commands].</summary>
    internal byte[] EncodeText(string text) => Encode(text);

    /// <summary>A letter's code in the game's alphabet (its font's glyph), or -1 when the game has none for it.</summary>
    internal int AlphabetCode(char c) => JapaneseMessages.InUse ? -1 : Array.IndexOf(kAlphabet, c.ToString());   // (the Japanese font: no letters to draw over)

    /// <summary>Registers a text; returns its message id for <see cref="Show(int)"/>. Throws on unknown [commands].</summary>
    internal int Register(string text)
    {
        StartMessages();
        var bytes = Encode(text);
        int id = s_next++;
        s_texts[id] = bytes;
        return id;
    }

    /// <summary>
    /// Replaces one of the game's own texts (its message index, 0x000-0x18D: what the game shows there, a
    /// person's words, a sign, an item's text...) with this one, everywhere the game shows it.
    /// </summary>
    internal void Replace(int gameMessage, string text)
    {
        if (gameMessage < 0 || gameMessage >= FirstId)
            throw new ArgumentOutOfRangeException(nameof(gameMessage));
        StartMessages();
        s_texts[gameMessage] = Encode(text);
    }

    /// <summary>Puts the game's own text back (after <see cref="Replace"/>).</summary>
    internal void Restore(int gameMessage)
    {
        if (gameMessage >= 0 && gameMessage < FirstId)
            s_texts.Remove(gameMessage);
    }

    /// <summary>Replaces the text of an id given by <see cref="Register"/> (e.g. to put a number in it).</summary>
    internal void Update(int id, string text)
    {
        if (!s_texts.ContainsKey(id))
            throw new ArgumentException($"No mod text {id}");
        s_texts[id] = Encode(text);
    }

    /// <summary>
    /// Opens the text box with a message (a mod's id, or one of the game's own message numbers) as the game's
    /// people do; the game pauses until the player has read it. Asked while Link cannot be talked to (a
    /// transition, a menu, another text), it opens as soon as he walks around again.
    /// </summary>
    /// <summary>Shows a message by its number (one of the game's, or a mod's text's id) in the text box, after this frame.</summary>
    public void Show(MessageId id) => Show((int)id);
    internal void Show(int id)
    {
        s_pending.Enqueue(id);
        AfterFrame();
    }

    private readonly Queue<int> s_pending = new();

    // One waiting text per frame, once Link walks around.
    internal void AfterFrame()
    {
        if (s_pending.Count == 0 || !WorldRegistry.Instance.IsPlaying)
            return;
        // Not Sprite_ShowMessageUnconditional: it puts Link back at his previous coordinates (right for a game
        // sprite, run just after Link moved), which may be stale here (just out of a door: inside the house).
        dialogue_message_index = (ushort)s_pending.Dequeue();
        Misc.Main_ShowTextMessage();
        link_speed_setting = 0;
        ZeldaGame.Player.Link_CancelDash();
        link_auxiliary_state = 0;
        link_incapacitated_timer = 0;
    }

    internal void Clear() => s_pending.Clear();

    /// <summary>The answer picked in the last text with [Choose] / [Choose2] / [Choose3] (0 = first).</summary>
    public int LastChoice => choice_in_multiselect_box;

    /// <summary>
    /// A line of text drawn in the text box's own letters (the game's font, its widths; the accented and
    /// the mods' letters too), as a picture: the letters in <paramref name="rgba"/> with the game's dark outline.
    /// 16 pixels high. For a mod's own boxes that must look like the game's.
    /// </summary>
    public ModImage Picture(string text, uint rgba = 0xfff8f8f8)
    {
        text = Prepare(text ?? "");
        var (tiles, widths) = ExtFont.GameFont();
        var glyphs = new List<(byte[] px, int w)>();
        foreach (char ch in text)
        {
            int k = Array.IndexOf(kAlphabet, ch.ToString());
            if (k >= 0 && k < (NewCodes ? 0x7f : RomCodes ? DialogueAlphabets.RomEuropeanCommandStart : 0x67))
                glyphs.Add((GlyphOf(k, tiles), widths.ptr[widths.offset + k]));
            else if (Letter(ch) is int x and >= 0 && ExtFont.Current != null)
                glyphs.Add((ExtGlyph(x), ExtFont.Current.Widths[x]));
            else if (ch == ' ')
                glyphs.Add((new byte[128], 4));
        }
        int w = 0;
        foreach (var g in glyphs) w += g.w;
        w = Math.Max(1, w);
        var px = new uint[w * 16];
        uint outline = 0xff181818;
        int ox = 0;
        foreach (var (g, gw) in glyphs)
        {
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 8 && ox + x < w; x++)
                {
                    int v = g[y * 8 + x];
                    if (v == 0) continue;
                    px[y * w + ox + x] = v == 1 ? outline : rgba;   // 1: the letters' edge, 2 and 3: the letter
                }
            ox += gw;
        }
        return new ModImage(w, 16, px);
    }

    /// <summary>A text as the game's box will show it: laid out in its lines when it holds none (the editor's preview).</summary>
    internal string LaidOut(string text)
    {
        text = Prepare(text ?? "");
        if (JapaneseMessages.InUse || text.Contains("[2]") || text.Contains("[3]") || text.Contains("[Scroll]")) return text;
        return Layout(System.Text.RegularExpressions.Regex.Replace(text, " ([?!:;])", " $1"));
    }

    private byte[] Encode(string text)
    {
        text = Prepare(text);
        if (JapaneseMessages.InUse)
        {
            // the Japanese font: a text written for another version in its characters (capitals, its marks); laid
            // out in its lines unless the text holds them ([2], [3], [Scroll]: its kana and kanji as written)
            text = JapaneseMessages.ToFont(text);
            if (!text.Contains("[2]") && !text.Contains("[3]") && !text.Contains("[Scroll]"))
                text = Layout(text);
            return JapaneseMessages.Encode(text);
        }
        if (!text.Contains("[2]") && !text.Contains("[3]") && !text.Contains("[Scroll]"))
            text = Layout(System.Text.RegularExpressions.Regex.Replace(text, " ([?!:;])", " $1"));   // French spacing: the mark stays with its word
        text = text.Replace(' ', ' ');
        var o = new List<byte>();
        for (int i = 0; i < text.Length;)
        {
            if (text[i] == '[')
            {
                int end = text.IndexOf(']', i);
                if (end < 0)
                    throw new FormatException($"Unclosed [ in \"{text}\"");
                string tag = text[(i + 1)..end];
                int a = Array.IndexOf(kAlphabet, $"[{tag}]");
                if (a >= 0)
                    o.Add((byte)a);
                else
                {
                    string[] parts = tag.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (RomCodes)
                    {
                        int rc = parts.Length != 0 ? Array.FindIndex(DialogueAlphabets.RomEuropeanCommands, e => e.Name == parts[0]) : -1;
                        if (rc < 0)
                            throw new FormatException($"Unknown text command [{tag}]");
                        o.Add((byte)(DialogueAlphabets.RomEuropeanCommandStart + rc));
                        if (DialogueAlphabets.RomEuropeanCommands[rc].HasValue)
                            o.Add(parts.Length > 1 && byte.TryParse(parts[1], out byte rp) ? rp : (byte)0);
                        i = end + 1;
                        continue;
                    }
                    if (NewCodes)
                    {
                        int? param = parts.Length > 1 && int.TryParse(parts[1], out int pv) ? pv : null;
                        var bytes = parts.Length != 0 ? NewCommandBytes(parts[0], param) : null;
                        if (bytes == null)
                            throw new FormatException($"Unknown text command [{tag}]");
                        o.AddRange(bytes);
                        i = end + 1;
                        continue;
                    }
                    int c = parts.Length != 0 ? Array.IndexOf(kCommands, parts[0]) : -1;
                    if (c < 0)
                        throw new FormatException($"Unknown text command [{tag}]");
                    o.Add((byte)(kCommandStart + c));
                    if (kCommandHasParam[c])
                        o.Add(parts.Length > 1 && byte.TryParse(parts[1], out byte p) ? p : (byte)0);
                }
                i = end + 1;
                continue;
            }
            string ch = text[i].ToString();
            int k = Array.IndexOf(kAlphabet, ch);
            if (k < 0 && Letter(text[i]) is int x and >= 0)
            {
                o.Add(DialogueAlphabets.ModLetterMark);   // one of the extra letters (accented, or a mod's)
                o.Add((byte)x);
            }
            else
                o.Add((byte)(k >= 0 ? k : Array.IndexOf(kAlphabet, "?")));   // a letter nobody drew: '?'
            i++;
        }
        o.Add(kEnd);
        o.Add(0);   // read past the end by the loader (next byte of a command)
        return o.ToArray();
    }

    // Plain text into the box's lines: line 1, [2], [3], then [Scroll] for each next line and [Waitkey] before
    // every third one, like the game's long texts. "[Name]" counts as 6 letters.
    private string Layout(string text) => InBox(CutInLines(text));

    // A text's lines as Encode cuts them.
    private List<string> LinesOf(string text)
    {
        text = Prepare(text);
        return CutInLines(JapaneseMessages.InUse ? JapaneseMessages.ToFont(text) : System.Text.RegularExpressions.Regex.Replace(text, " ([?!:;])", "\u00a0$1"));
    }

    private List<string> CutInLines(string text)
    {
        var lines = new List<string>();
        foreach (string para in text.Replace("\r", "").Split('\n'))
        {
            var line = new StringBuilder();
            int len = 0;
            // (a command's own space, "[Position 01]", does not cut it in two words)
            foreach (string word in System.Text.RegularExpressions.Regex.Split(para, @" +(?![^\[\]]*\])"))
            {
                if (word.Length == 0) continue;
                int w = VisibleLength(word);
                if (len != 0 && len + 1 + w > LineLength)
                {
                    lines.Add(line.ToString());
                    line.Clear();
                    len = 0;
                }
                if (len != 0) { line.Append(' '); len++; }
                line.Append(word);
                len += w;
            }
            lines.Add(line.ToString());
        }
        return lines;
    }

    private static string InBox(List<string> lines)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < lines.Count; i++)
        {
            if (i == 1) sb.Append("[2]");
            else if (i == 2) sb.Append("[3]");
            else if (i >= 3) sb.Append(i % 3 == 0 ? "[Waitkey][Scroll]" : "[Scroll]");
            sb.Append(lines[i]);
        }
        return sb.ToString();
    }

    private int VisibleLength(string word)
    {
        int n = 0;
        for (int i = 0; i < word.Length; i++)
        {
            if (word[i] == '[' && word.IndexOf(']', i) is int e and > 0)
            {
                string tag = word[(i + 1)..e];
                n += tag == "Name" ? 6 : Array.IndexOf(kAlphabet, $"[{tag}]") >= 0 ? 1 : 0;
                i = e;
            }
            else
                n++;
        }
        return n;
    }
}
