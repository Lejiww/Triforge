using System;
using System.Collections.Generic;
using System.Text;
using Triforge.ZeldaGame;

namespace Triforge.Api;

// Letters for the mods' texts beyond the game's alphabet. The accented Latin letters (à â ä é è ê ë î ï ô ö ù û ü
// ÿ ç ñ á í ó ú ã õ ì ò ý and their capitals) are made from the game's own letters with the accent drawn over them;
// a mod adds any other letter (another script, a symbol) with AddLetter. Up to 128 letters in all.
// A few letters with no drawing fall back to the game's (œ to oe, ß to ss, « » to quotes).
public sealed partial class TextRegistry
{
    private readonly Dictionary<char, int> s_letters = new();
    private ExtFont s_font;

    private readonly Dictionary<char, string> kFallbacks = new()
    {
        ['œ'] = "oe", ['Œ'] = "OE", ['æ'] = "ae", ['Æ'] = "AE", ['ß'] = "ss", ['«'] = "\"", ['»'] = "\"", ['’'] = "'",
        ['‘'] = "'", ['“'] = "\"", ['”'] = "\"", ['…'] = "...", ['–'] = "-", ['—'] = "-", 
    };

    /// <summary>
    /// Adds a letter for <paramref name="c"/>: 8 x 16 pixels (row by row, values 0 empty, 1-3 the text's colors as
    /// the game's letters use them: 1 is the letter's color), <paramref name="width"/> 1-8 pixels of advance.
    /// </summary>
    public void AddLetter(char c, byte[] pixels8x16, int width)
    {
        if (pixels8x16 == null || pixels8x16.Length != 8 * 16)
            throw new ArgumentException("A letter is 8 x 16 pixels");
        var f = Font();
        int i = s_letters.TryGetValue(c, out int old) ? old : s_letters.Count;
        if (i >= ExtFont.Count)
            throw new InvalidOperationException("No room for another letter (128 at most)");
        for (int y = 0; y < 16; y++)
        {
            int lo = 0, hi = 0;
            for (int x = 0; x < 8; x++)
            {
                int v = pixels8x16[y * 8 + x] & 3;
                lo |= (v & 1) << (7 - x);
                hi |= (v >> 1) << (7 - x);
            }
            f.Tiles[i * 32 + y * 2] = (byte)lo;
            f.Tiles[i * 32 + y * 2 + 1] = (byte)hi;
        }
        f.Widths[i] = (byte)Math.Clamp(width, 1, 8);
        s_letters[c] = i;
    }

    /// <summary>The text with what the game cannot show replaced (fallbacks), for the encoder.</summary>
    internal string Prepare(string text)
    {
        if (text == null)
            return "";
        StringBuilder sb = null;
        for (int i = 0; i < text.Length; i++)
            if (kFallbacks.TryGetValue(text[i], out string r))
            {
                sb ??= new StringBuilder(text[..i]);
                sb.Append(r);
            }
            else
                sb?.Append(text[i]);
        return InThisFont(sb?.ToString() ?? text);
    }

    // The pictures of the font ([Up], [Ankh], [LinkL]...) are written alike whatever version of the game is played, but
    // each version has its own: the European ones draw an arrow in two halves, the Japanese ones have them by their numbers.
    private static readonly Dictionary<string, string> kHalves = new()
    {
        ["Up"] = "[UpL][UpR]", ["Down"] = "[DownL][DownR]", ["Left"] = "[LeftL][LeftR]", ["Right"] = "[RightL][RightR]",
        ["UpL"] = "[Up]", ["DownL"] = "[Down]", ["LeftL"] = "[Left]", ["RightL"] = "[Right]", ["..."] = "...", ["A"] = "A", ["B"] = "B", ["X"] = "X", ["Y"] = "Y",
    };
    private static readonly Dictionary<string, string> kJapanese = new()
    {
        ["LinkL"] = "[#D2]", ["LinkR"] = "[#D3]", ["Snake"] = "[#DD]", ["Ankh"] = "[#DE]", ["Waves"] = "[#DF]",
        ["Up"] = "[#E0]", ["Down"] = "[#E1]", ["Right"] = "[#E2]", ["Left"] = "[#E3]", ["UpL"] = "[#E0]", ["DownL"] = "[#E1]", ["RightL"] = "[#E2]", ["LeftL"] = "[#E3]",
        ["1HeartL"] = "[#E5]", ["2HeartL"] = "[#E6]", ["1HeartR"] = "[#E7]", ["3HeartL"] = "[#E8]", ["3HeartR"] = "[#E9]", ["4HeartL"] = "[#EA]", ["4HeartR"] = "[#EB]",
        ["..."] = "\u22ef", ["A"] = "A", ["B"] = "B", ["X"] = "X", ["Y"] = "Y",
    };

    // The text with the pictures of another version's font as this one has them (left out when it has none of the kind).
    private static string InThisFont(string text) => !text.Contains('[') ? text
        : System.Text.RegularExpressions.Regex.Replace(text, @"\[([^\[\]]+)\]", picture =>
        {
            string name = picture.Groups[1].Value;
            if (!DialogueAlphabets.IsPicture(name) || !JapaneseMessages.InUse && Array.IndexOf(kAlphabet, picture.Value) >= 0)
                return picture.Value;   // (a command, a name nobody knows, or one of its own)
            return (JapaneseMessages.InUse ? kJapanese : kHalves).GetValueOrDefault(name) is { } its
                && (JapaneseMessages.InUse || its[0] != '[' || Array.IndexOf(kAlphabet, its[..(its.IndexOf(']') + 1)]) >= 0) ? its : "";
        });

    /// <summary>The extra letter number of c (accented letters made on first use), or -1.</summary>
    internal int Letter(char c)
    {
        if (s_letters.TryGetValue(c, out int i))
            return i;
        return MakeAccented(c) || MakePunctuation(c) ? s_letters[c] : -1;
    }

    // ':' and ';' from the game's '.' and ',' (the dot copied higher up).
    private bool MakePunctuation(char c)
    {
        if (c != ':' && c != ';')
            return false;
        var (tiles, widths) = ExtFont.GameFont();
        int dot = 0x41, comma = 0x42;   // '.' and ',' in the game's alphabet
        var px = ReadGlyph(c == ':' ? dot : comma, tiles);
        var dotPx = ReadGlyph(dot, tiles);
        int top = 16;
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 8; x++)
                if (dotPx[y * 8 + x] != 0) top = Math.Min(top, y);
        for (int y = top; y < 16; y++)
            for (int x = 0; x < 8; x++)
                if (dotPx[y * 8 + x] != 0 && y - 5 >= 0 && px[(y - 5) * 8 + x] == 0)
                    px[(y - 5) * 8 + x] = dotPx[y * 8 + x];
        AddLetter(c, px, widths.ptr[widths.offset + (c == ':' ? dot : comma)]);
        return true;
    }

    internal byte[] GlyphOf(int code, MemBlk tiles) => ReadGlyph(code, tiles);

    // an extra letter's pixels (2-bit values, 8 x 16), from the extra font's two tiles
    internal byte[] ExtGlyph(int letter)
    {
        var t = ExtFont.Current.Tiles;
        var px = new byte[8 * 16];
        for (int y = 0; y < 16; y++)
        {
            int at = letter * 32 + (y < 8 ? 0 : 16) + (y & 7) * 2;
            byte lo = t[at], hi = t[at + 1];
            for (int x = 0; x < 8; x++)
                px[y * 8 + x] = (byte)((lo >> (7 - x) & 1) | (hi >> (7 - x) & 1) << 1);
        }
        return px;
    }

    private byte[] ReadGlyph(int code, MemBlk tiles)
    {
        int glyph = (code & 0x70) * 2 + (code & 0xf);
        var px = new byte[8 * 16];
        for (int y = 0; y < 16; y++)
        {
            int at = tiles.offset + (glyph + (y < 8 ? 0 : 16)) * 16 + (y & 7) * 2;
            byte lo = tiles.ptr[at], hi = tiles.ptr[at + 1];
            for (int x = 0; x < 8; x++)
                px[y * 8 + x] = (byte)((lo >> (7 - x) & 1) | (hi >> (7 - x) & 1) << 1);
        }
        return px;
    }

    private ExtFont Font()
    {
        if (s_font == null)
        {
            s_font = new ExtFont();
            ExtFont.Current = s_font;
        }
        return s_font;
    }

    // ---- Accented letters from the game's own ----

    private enum Mark { Grave, Acute, Circumflex, Diaeresis, Tilde, Cedilla }

    private bool MakeAccented(char c)
    {
        string d = c.ToString().Normalize(NormalizationForm.FormD);
        if (d.Length != 2 || d[0] > 'z' || !char.IsLetter(d[0]))
            return false;
        Mark? mark = d[1] switch
        {
            '̀' => Mark.Grave, '́' => Mark.Acute, '̂' => Mark.Circumflex, '̈' => Mark.Diaeresis,
            '̃' => Mark.Tilde, '̧' => Mark.Cedilla, _ => null,
        };
        if (mark == null)
            return false;
        int baseCode = d[0] >= 'a' ? 26 + d[0] - 'a' : d[0] - 'A';
        var (tiles, widths) = ExtFont.GameFont();
        var px = ReadGlyph(baseCode, tiles);
        int width = widths.ptr[widths.offset + baseCode];

        // The letter's two colors: the outline (around everything) and the fill (inside).
        int[] count = new int[4];
        foreach (byte v in px) count[v]++;
        int outline = count[1] >= count[2] && count[1] >= count[3] ? 1 : count[2] >= count[3] ? 2 : 3;
        int fill = 1;
        for (int v = 1, best = -1; v < 4; v++)
            if (v != outline && count[v] > best) { best = count[v]; fill = v; }

        int Top() { for (int y = 0; y < 16; y++) for (int x = 0; x < 8; x++) if (px[y * 8 + x] != 0) return y; return 16; }
        int Bottom() { for (int y = 15; y >= 0; y--) for (int x = 0; x < 8; x++) if (px[y * 8 + x] != 0) return y; return -1; }
        int top = Top(), bottom = Bottom();
        if (bottom < 0)
            return false;
        if (d[0] == 'i' || d[0] == 'j')
        {
            // Dotless first: the dot is the part above the letter's body (the x-height of 'n').
            int xTop = TopOf(26 + 'n' - 'a', tiles);
            for (int y = 0; y < xTop; y++)
                for (int x = 0; x < 8; x++)
                    px[y * 8 + x] = 0;
            top = xTop;
        }
        if (mark != Mark.Cedilla && top < 4 && bottom + (4 - top) < 16)
        {
            // A capital: down a little, to make room for the accent above it.
            int shift = Math.Min(4 - top, 15 - bottom);
            for (int y = 15; y >= 0; y--)
                for (int x = 0; x < 8; x++)
                    px[y * 8 + x] = y - shift >= 0 ? px[(y - shift) * 8 + x] : (byte)0;
            top += shift;
        }
        int left = 8, right = -1;
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 8; x++)
                if (px[y * 8 + x] == fill) { left = Math.Min(left, x); right = Math.Max(right, x); }
        int cx = right >= 0 ? (left + right) / 2 : 3;
        var mk = new List<(int x, int y)>();
        int r = top - 2;   // the accent's lowest row, an outline row above the letter
        switch (mark)
        {
            case Mark.Acute: mk.Add((cx, r)); mk.Add((cx + 1, r - 1)); break;
            case Mark.Grave: mk.Add((cx, r)); mk.Add((cx - 1, r - 1)); break;
            case Mark.Circumflex: mk.Add((cx - 1, r)); mk.Add((cx, r - 1)); mk.Add((cx + 1, r)); break;
            case Mark.Diaeresis: mk.Add((cx - 1, r)); mk.Add((cx + 1, r)); break;
            case Mark.Tilde: mk.Add((cx - 1, r)); mk.Add((cx, r - 1)); mk.Add((cx + 1, r)); mk.Add((cx + 2, r - 1)); break;
            case Mark.Cedilla: mk.Add((cx, bottom + 2)); mk.Add((cx + 1, bottom + 3)); break;
        }
        // The mark in the fill color with the outline around it, as the letters are drawn.
        foreach (var (x, y) in mk)
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if (x + dx >= 0 && x + dx < 8 && y + dy >= 0 && y + dy < 16 && px[(y + dy) * 8 + x + dx] == 0)
                        px[(y + dy) * 8 + x + dx] = (byte)outline;
        foreach (var (x, y) in mk)
            if (x >= 0 && x < 8 && y >= 0 && y < 16)
                px[y * 8 + x] = (byte)fill;
        AddLetter(c, px, width);
        return true;
    }

    private int TopOf(int code, MemBlk tiles)
    {
        int glyph = (code & 0x70) * 2 + (code & 0xf);
        for (int y = 0; y < 16; y++)
        {
            int at = tiles.offset + (glyph + (y < 8 ? 0 : 16)) * 16 + (y & 7) * 2;
            if ((tiles.ptr[at] | tiles.ptr[at + 1]) != 0)
                return y;
        }
        return 16;
    }
}
