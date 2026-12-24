using System;
using System.Collections.Generic;
using System.Linq;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>The credits' letters: three colors of small letters (one line) and the big letters (two lines).</summary>
public enum CreditsStyle
{
    /// <summary>Small letters, the staff roll's first color ("DIRECTOR").</summary>
    Small1,
    /// <summary>Small letters, the scenes' captions' color ("THE RETURN OF THE KING", "PRODUCER").</summary>
    Small2,
    /// <summary>Small letters, the third color ("EXECUTIVE PRODUCER").</summary>
    Small3,
    /// <summary>Big letters on two lines (the names), digits too.</summary>
    Big,
}

/// <summary>
/// The game's ending credits, changed piece by piece (for the whole ending replaced, see <see cref="GameStory.Ending"/>):
/// the 16 scenes shown after the Triforce room (skipped or not), each scene's caption, and the staff roll that
/// scrolls at the end. Letters: A-Z, space and , ' - . ! ? : / in every style, Big also 0-9 and _ ( ) &amp; # +; {XXXX}
/// puts a tilemap word of the game data as it is (its hex: a sign of its own). The signs the game's font lacks are drawn. Each letter is the game's own (its tile in the style's colour, found
/// in the game data's kEnding_MapData, added to it when its credits never use it). Lines are 32 letters wide at most,
/// centered. For every game file, until <see cref="Reset"/>.
/// <para>SceneCount (the game's order): 0 the king's return, 1 the loyal sage, 2 Sahasrahla's homecoming, 3 vultures rule
/// the desert, 4 the bully makes a friend, 5 your uncle recovers, 6 flippers for sale (Zora), 7 the witch and
/// assistant, 8 twin lumberjacks, 9 flute boy plays again, 10 Venus, queen of faeries, 11 the dwarven swordsmiths,
/// 12 the bug-catching kid, 13 the lost old man, 14 the forest thief, 15 and the Master Sword sleeps again.</para>
/// </summary>
public sealed partial class StoryCredits
{
    /// <summary>The one StoryCredits (<c>Game</c> gives it).</summary>
    internal static readonly StoryCredits Instance = new();

    private StoryCredits() => s_skip = new bool[SceneCount];

    /// <summary>How many scenes the credits have.</summary>
    public int SceneCount => 16;
    /// <summary>How many staff lines the credits have.</summary>
    public int StaffLineCount => 394;
    /// <summary>Letters in a staff line.</summary>
    public int LineWidth => 32;

    private readonly bool[] s_skip;

    // ---------------------------------------------------------------- scenes

    /// <summary>Skips a scene of the credits (<see cref="ShowScene"/> shows it again).</summary>
    public void SkipScene(CreditsScene scene) => SetSkipped((int)scene, true);

    /// <summary>Shows a scene skipped by <see cref="SkipScene"/> again.</summary>
    public void ShowScene(CreditsScene scene) => SetSkipped((int)scene, false);

    private void SetSkipped(int scene, bool skip)
    {
        CheckScene(scene);
        s_skip[scene] = skip;
        ModHost.Story.CreditsSkip = Array.Exists(s_skip, s => s) ? sc => sc < SceneCount && s_skip[sc] : null;
    }

    /// <summary>The scene is skipped.</summary>
    public bool IsSceneSkipped(CreditsScene scene) { CheckScene((int)scene); return s_skip[(int)scene]; }

    /// <summary>
    /// Replaces a scene's caption: a line of small letters (Small2, as the game's; a second one after a line feed, in
    /// Small1, as the last scene's) and a name in big letters below (null or empty: none).
    /// </summary>
    public void SetCaption(CreditsScene scene, string title, string name = null)
    {
        CheckScene((int)scene);
        var blocks = new List<byte>();
        if (!string.IsNullOrEmpty(title))
        {
            var two = title.Split('\n', 2);
            AddBlock(blocks, 0x6260, Encode(two[0], CreditsStyle.Small2, false));
            if (two.Length > 1 && two[1].Length > 0)
                AddBlock(blocks, 0x62a0, Encode(two[1], CreditsStyle.Small1, false));
        }
        if (!string.IsNullOrEmpty(name))
        {
            AddBlock(blocks, 0x62e0, Encode(name, CreditsStyle.Big, false));
            AddBlock(blocks, 0x6300, Encode(name, CreditsStyle.Big, true));
        }
        if (blocks.Count == 0)   // the game's text needs one block: a space
            AddBlock(blocks, 0x6260, new byte[] { kSpace });
        var offs = GameData.Instance.Assets.Get("kEnding0_Offs");
        var data = GameData.Instance.Assets.Get("kEnding0_Data");
        int a = U16(offs, (int)scene), b = U16(offs, (int)scene + 1);
        var nd = new List<byte>(data.Length + blocks.Count);
        nd.AddRange(data.Take(a));
        nd.AddRange(blocks);
        nd.AddRange(data.Skip(b));
        int delta = blocks.Count - (b - a);
        for (int i = (int)scene + 1; i < offs.Length / 2; i++)
            Put16(offs, i, U16(offs, i) + delta);
        GameData.Instance.Assets.Replace("kEnding0_Data", nd.ToArray());
        GameData.Instance.Assets.Replace("kEnding0_Offs", offs);
    }

    // A tilemap upload as the game's text writes it: VRAM word address (high byte first), byte count - 1, letters.
    private void AddBlock(List<byte> b, int row, byte[] letters)
    {
        int n = Math.Min(letters.Length, LineWidth);
        int addr = row + (LineWidth - n) / 2;
        int len = n * 2 - 1;
        b.Add((byte)(addr >> 8)); b.Add((byte)addr);
        b.Add((byte)(len >> 8)); b.Add((byte)len);
        b.AddRange(letters.Take(n));
    }

    /// <summary>The credits go four times as fast while this says so (asked at each frame); null (default): never.</summary>
    public Func<bool> IsFast { get => ModHost.Story.CreditsFast; set => ModHost.Story.CreditsFast = value; }

    /// <summary>The staff roll ends with the deaths in each dungeon, as the game's (default).</summary>
    public bool TellsDeaths { get => ModHost.Story.CreditsTellDeaths; set => ModHost.Story.CreditsTellDeaths = value; }

    // ---------------------------------------------------------------- staff roll

    /// <summary>
    /// Sets line <paramref name="line"/> (0-393, 8 pixels each) of the staff roll; null or empty: an empty line. Big
    /// letters take this line and the next. At its end the roll shows the deaths per dungeon on the lines
    /// 328, 332, ... 392 (the game's last page): keep those lines for its dungeon names or leave them empty.
    /// </summary>
    public void SetStaffLine(int line, string text, CreditsStyle style = CreditsStyle.Small1)
    {
        if (line < 0 || line >= StaffLineCount || style == CreditsStyle.Big && line + 1 >= StaffLineCount)
            throw new ArgumentOutOfRangeException(nameof(line), $"0-{StaffLineCount - 1}");
        var lines = ReadStaff();
        if (string.IsNullOrEmpty(text))
            lines[line] = null;
        else if (style == CreditsStyle.Big)
        {
            lines[line] = Encode(text, style, false);
            lines[line + 1] = Encode(text, style, true);
        }
        else
            lines[line] = Encode(text, style, false);
        WriteStaff(lines);
    }

    /// <summary>Empties the whole staff roll (every line), to write a mod's own.</summary>
    public void ClearStaffRoll() => WriteStaff(new byte[StaffLineCount][]);

    private byte[][] ReadStaff()
    {
        var offs = GameData.Instance.Assets.Get("kEnding_Credits_Offs");
        var text = GameData.Instance.Assets.Get("kEnding_Credits_Text");
        var r = new byte[StaffLineCount][];
        for (int i = 0; i < StaffLineCount; i++)
        {
            int o = U16(offs, i);
            if (text[o] == 0xff)
                continue;
            int n = (text[o + 1] + 1) >> 1;
            r[i] = text.Skip(o + 2).Take(n).ToArray();
        }
        return r;
    }

    private void WriteStaff(byte[][] lines) => WriteRaw(lines.Select(l => l == null || l.Length == 0 ? null : Centred(l)).ToArray());

    // a line's letters with their position (centred) and length, as the game reads them
    private byte[] Centred(byte[] letters)
    {
        int n = Math.Min(letters.Length, LineWidth);
        if (n == 0) return null;
        return new[] { (byte)((LineWidth - n) / 2), (byte)(n * 2 - 1) }.Concat(letters.Take(n)).ToArray();
    }

    // the staff roll's lines (each: position, length, letters; null empty) into the game data
    private void WriteRaw(byte[][] lines)
    {
        var text = new List<byte> { 0xff };   // every empty line points at this
        var offs = new byte[StaffLineCount * 2];
        for (int i = 0; i < StaffLineCount; i++)
        {
            var l = lines[i];
            if (l == null || l.Length < 3)
                continue;
            Put16(offs, i, text.Count);
            text.AddRange(l);
        }
        GameData.Instance.Assets.Replace("kEnding_Credits_Text", text.ToArray());
        GameData.Instance.Assets.Replace("kEnding_Credits_Offs", offs);
    }

    // ---------------------------------------------------------------- letters
    //
    // A credits byte is an index into kEnding_MapData, a table of BG3 tilemap words each version fills its own way (the
    // USA's in the alphabet's order, the French's in the order its credits use them): a letter is found by its word -
    // the font's tile in the style's colour (priority 0x2000 | palette << 10 | tile) - and a word the table lacks is
    // added after its others. Where the letters are among the tiles depends on the version: the USA's below, another
    // version's in its tables (kCredits_Letters: 26 small letters, 26 big ones' upper halves, the apostrophe), its
    // digits where its death counts take them (kEnding_Credits_DigitChar). A big letter's lower half is 0x10 tiles
    // further. Any other word is written {XXXX} (its hex), kept as it is.

    private const byte kSpace = 0x9f;

    // The USA's (and Europe's) credits letters: small A-I 0xC7-0xCF, J-W 0xD7-0xE4, X-Z 0xF0-0xF2; big A-H 0x00-0x07,
    // I 0xAF, J-P 0x09-0x0F, Q-Z 0x20-0x29; the apostrophe 0xA1.
    private static readonly ushort[] kUsaLetters =
        Enumerable.Range(0, 26).Select(i => i < 9 ? 0xc7 + i : i < 23 ? 0xd7 + i - 9 : 0xf0 + i - 23)
        .Concat(Enumerable.Range(0, 26).Select(i => i < 8 ? i : i == 8 ? 0xaf : i < 16 ? i : 0x20 + i - 16))
        .Append(0xa1).Select(t => (ushort)t).ToArray();
    private static readonly ushort[] kUsaDigits = { 0x3ce6, 0x3cf6 };

    private static ushort[] Letters => ZeldaGame.VersionTables.Words("kCredits_Letters", kUsaLetters);
    private static int DigitTile => ZeldaGame.VersionTables.Words("kEnding_Credits_DigitChar", kUsaDigits)[0] & 0x3ff;

    private static int Palette(CreditsStyle s) => s switch { CreditsStyle.Small1 => 2, CreditsStyle.Small2 => 3, CreditsStyle.Small3 => 6, _ => 7 };

    // the tilemap word of a character in a style (-1: none)
    private static int Word(char c, CreditsStyle style, bool bottom)
    {
        var letters = Letters;
        int tile = -1;
        if (style != CreditsStyle.Big)
        {
            if (c is >= 'A' and <= 'Z') tile = letters[c - 'A'];
            else tile = CreditsMarks.Small(c);
        }
        else
        {
            if (c is >= 'A' and <= 'Z') tile = letters[26 + c - 'A'];
            else if (c is >= '0' and <= '9') tile = DigitTile + c - '0';
            else if (c == '\'') tile = letters[52];
            if (tile >= 0 && bottom) tile += 0x10;
            else if (tile < 0) tile = CreditsMarks.Big(c, bottom);
        }
        return tile < 0 ? -1 : 0x2000 | Palette(style) << 10 | tile;
    }

    // a tilemap word read back: its character, style and half (null: a word of its own)
    private static (char C, CreditsStyle Style, bool Bottom)? Read(int w)
    {
        int pal = w >> 10 & 7, tile = w & 0x3ff;
        if ((w & 0xe000) != 0x2000) return null;
        if (CreditsMarks.Of(tile) is { } mark)
            return (mark.C, pal switch { 2 => CreditsStyle.Small1, 3 => CreditsStyle.Small2, 6 => CreditsStyle.Small3, _ => CreditsStyle.Big }, mark.Bottom);
        var letters = Letters;
        if (pal == 7)
        {
            foreach (bool bottom in new[] { false, true })
            {
                int t = bottom ? tile - 0x10 : tile;
                int k = Array.IndexOf(letters, (ushort)t, 26);
                if (k >= 26) return (k == 52 ? '\'' : (char)('A' + k - 26), CreditsStyle.Big, bottom);
                if (t >= DigitTile && t < DigitTile + 10) return ((char)('0' + t - DigitTile), CreditsStyle.Big, bottom);
            }
            return null;
        }
        var style = pal switch { 2 => CreditsStyle.Small1, 3 => CreditsStyle.Small2, 6 => (CreditsStyle?)CreditsStyle.Small3, _ => null };
        if (style == null) return null;
        int s = Array.IndexOf(letters, (ushort)tile, 0, 26);
        return s >= 0 ? ((char)('A' + s), style.Value, false) : null;
    }

    private static int MapWord(byte[] map, int i) => i * 2 + 1 < map.Length ? map[i * 2] | map[i * 2 + 1] << 8 : -1;

    // a text to credits bytes in a style: each letter's word found in kEnding_MapData, else added to it; {XXXX} a word as it is
    private byte[] Encode(string s, CreditsStyle style, bool bottom)
    {
        var map = GameData.Instance.Assets.Get("kEnding_MapData").ToList();
        var r = EncodeWith(map, s, style, bottom);
        GameData.Instance.Assets.Replace("kEnding_MapData", map.ToArray());
        return r;
    }

    /// <summary>A text to credits bytes with a kEnding_MapData (the words it lacks added to it).</summary>
    internal static byte[] EncodeWith(List<byte> map, string s, CreditsStyle style, bool bottom)
    {
        var r = new List<byte>();
        s = s.ToUpperInvariant();
        for (int i = 0; i < s.Length; i++)
        {
            int w;
            if (s[i] == '{' && s.IndexOf('}', i) is int e and > 0 && int.TryParse(s.AsSpan(i + 1, e - i - 1), System.Globalization.NumberStyles.HexNumber, null, out int raw)) { w = raw & 0xffff; i = e; }
            else if (s[i] == ' ' || (w = Word(s[i], style, bottom)) < 0) { r.Add(kSpace); continue; }
            int k = -1;
            for (int j = 0; j < map.Count / 2 && k < 0; j++) if (j != kSpace && (map[j * 2] | map[j * 2 + 1] << 8) == w) k = j;
            if (k < 0)
            {
                if (map.Count / 2 >= 0xff) { r.Add(kSpace); continue; }   // (the table is full: 255 words)
                k = map.Count / 2;
                map.Add((byte)w); map.Add((byte)(w >> 8));
            }
            r.Add((byte)k);
        }
        return r.ToArray();
    }

    // ---------------------------------------------------------------- the editor's notation (the game data's credits)

    private static readonly string[] kMarks = { "", "~", "^", "#" };   // Small1, Small2, Small3, Big

    // credits bytes to a line of the notation: its style's mark, its letters, {XXXX} for a word of its own; bottom: a big line's lower half
    private static (string Text, bool Bottom) Line(byte[] letters, byte[] map)
    {
        var sb = new System.Text.StringBuilder();
        CreditsStyle? style = null;
        bool bottom = false;
        int spaceWord = MapWord(map, kSpace);
        foreach (byte b in letters)
        {
            int w = MapWord(map, b);
            if (b == kSpace || w == spaceWord) { sb.Append(' '); continue; }
            if (Read(w) is { } r && (style == null || style == r.Style))
            {
                style ??= r.Style;
                bottom |= r.Bottom;
                sb.Append(r.C);
            }
            else sb.Append($"{{{w & 0xffff:X4}}}");
        }
        string t = sb.ToString().Trim();
        return t.Length == 0 ? ("", false) : (kMarks[(int)(style ?? CreditsStyle.Small1)] + t, bottom);
    }

    /// <summary>
    /// The staff roll of a game data in the editor's notation: a line each (394), empty for none; "~" Small2, "^" Small3,
    /// "#" big letters (the line after it their lower half: empty here); {XXXX} a tilemap word of its own.
    /// </summary>
    /// <summary>The staff roll as it is now, in the notation of <see cref="SetStaffRoll"/>.</summary>
    public string[] StaffRoll => StaffNotation(GameData.Instance.Assets.Get("kEnding_Credits_Offs"),
        GameData.Instance.Assets.Get("kEnding_Credits_Text"), GameData.Instance.Assets.Get("kEnding_MapData"));

    internal static string[] StaffNotation(byte[] offs, byte[] text, byte[] map)
    {
        var r = new string[394];
        for (int i = 0; i < r.Length; i++)
        {
            int o = offs[i * 2] | offs[i * 2 + 1] << 8;
            if (o >= text.Length || text[o] == 0xff) { r[i] = ""; continue; }
            int n = (text[o + 1] + 1) >> 1;
            var (t, bottom) = Line(text.Skip(o + 2).Take(n).ToArray(), map);
            r[i] = bottom ? "" : t;
        }
        return r;
    }

    /// <summary>
    /// The scenes' captions of a game data: each its title (small letters) and name (big letters), "" none; with the
    /// title's second line after a line feed when <paramref name="second"/> asks it.
    /// </summary>
    internal static (string Title, string Name)[] CaptionsOf(byte[] offs, byte[] data, byte[] map, bool second = false)
    {
        var r = new (string, string)[16];
        for (int s = 0; s < 16; s++)
        {
            int a = offs[s * 2] | offs[s * 2 + 1] << 8, b = offs[s * 2 + 2] | offs[s * 2 + 3] << 8;
            string title = "", name = "";
            for (int i = a; i + 4 <= b;)
            {
                int len = (data[i + 2] << 8 | data[i + 3]) + 1, n = (len + 1) >> 1;
                var (t, bottom) = Line(data.Skip(i + 4).Take(n).ToArray(), map);
                if (t.StartsWith('#')) { if (!bottom && name.Length == 0) name = t[1..]; }
                else if (t.Length > 0 && title.Length == 0) title = t.TrimStart('~', '^');
                else if (second && t.Length > 0 && (data[i] << 8 | data[i + 1]) >> 5 == 0x62a0 >> 5) title += "\n" + t.TrimStart('~', '^');
                i += 4 + n;
            }
            r[s] = (title, name);
        }
        return r;
    }

    /// <summary>
    /// The whole staff roll, a line each (394, empty for none): "~" before a line its second small style, "^" its third,
    /// "#" big letters (the line after it, their lower half, left empty); {XXXX} a tilemap word of one's own. A line the
    /// same as the game's is kept as the game has it. <see cref="StaffRoll"/> reads it back.
    /// </summary>
    public void SetStaffRoll(string[] notation)
    {
        var offs = GameData.Instance.Assets.Get("kEnding_Credits_Offs");
        var text = GameData.Instance.Assets.Get("kEnding_Credits_Text");
        var game = StaffNotation(offs, text, GameData.Instance.Assets.Get("kEnding_MapData"));
        var raw = new byte[StaffLineCount][];   // each line's bytes as the game data has them (position, length, letters)
        for (int i = 0; i < StaffLineCount; i++)
        {
            int o = U16(offs, i);
            if (text[o] != 0xff) raw[i] = text.Skip(o).Take(2 + ((text[o + 1] + 1) >> 1)).ToArray();
        }
        var lines = new byte[StaffLineCount][];
        for (int i = 0; i < StaffLineCount && i < notation.Length; i++)
        {
            string t = notation[i] ?? "";
            if (t.Length == 0) continue;   // (an empty line, or a big line's lower half: written with its top)
            bool big = t.StartsWith('#');
            if (t == game[i])
            {
                lines[i] = raw[i];   // as the game data has it (its own position)
                if (big && i + 1 < StaffLineCount) lines[++i] = raw[i];
                continue;
            }
            var style = t[0] switch { '~' => CreditsStyle.Small2, '^' => CreditsStyle.Small3, '#' => CreditsStyle.Big, _ => CreditsStyle.Small1 };
            if (style != CreditsStyle.Small1) t = t[1..];
            if (!big) lines[i] = Centred(Encode(t, style, false));
            else if (i + 1 < StaffLineCount)
            {
                lines[i] = Centred(Encode(t, style, false));
                lines[++i] = Centred(Encode(t, style, true));
            }
        }
        WriteRaw(lines);
    }

    /// <summary>Every scene's caption as it is now, in the notation of <see cref="SetCaption"/>.</summary>
    public IReadOnlyList<(string Title, string Name)> Captions => CaptionsOf(GameData.Instance.Assets.Get("kEnding0_Offs"),
        GameData.Instance.Assets.Get("kEnding0_Data"), GameData.Instance.Assets.Get("kEnding_MapData"), true);

    /// <summary>Every scene shown again, the credits as the game's (the captions and the staff roll stay as set: Game.Data.Assets.Restore).</summary>
    public void Reset()
    {
        Array.Clear(s_skip);
        ModHost.Story.CreditsSkip = null;
        (IsFast, TellsDeaths) = (null, true);
    }

    private void CheckScene(int scene)
    {
        if (scene < 0 || scene >= SceneCount)
            throw new ArgumentOutOfRangeException(nameof(scene), "0-15");
    }

    private int U16(byte[] b, int i) => b[i * 2] | b[i * 2 + 1] << 8;
    private void Put16(byte[] b, int i, int v) { b[i * 2] = (byte)v; b[i * 2 + 1] = (byte)(v >> 8); }
}
