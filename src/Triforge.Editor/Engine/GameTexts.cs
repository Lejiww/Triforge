using Triforge.Api;
using Triforge.ZeldaGame;

namespace Triforge.Editor.Engine;

/// <summary>
/// The game's messages (what people say, the signs, the items' texts...) as the editor changes them, in kDialogue:
/// the game data's dialogues (one a language), the one the game reads (its kDialogueMap's) holding its dictionary
/// and its messages, each message's bytes (the USA's and the European versions' codes); the Japanese one its bank of
/// messages (each ending FB) and their numbers. A message is read and written in the notation of the game's texts
/// (zelda3's assets/dialogue.txt: letters, [commands] with their two-digit numbers, the symbols), as the API decodes
/// and encodes them (Game.Texts) for the game data's language. A changed message is written whole, in letters and
/// commands (no dictionary words: the game reads both); the others stay the bytes they are.
/// </summary>
public sealed class GameTexts
{
    private readonly List<byte[]> _dialogues;
    private int _used = -1;
    private List<byte[]> _parts;          // the dialogue the game reads: [dictionary, messages] / Japanese [bank, numbers]
    private List<byte[]> _messages;       // its messages' bytes (not Japanese)
    private readonly Dictionary<int, string> _texts = new();
    private readonly Dictionary<int, string> _changed = new();
    private bool _japanese;

    public int Count { get; private set; }

    /// <summary>The language of the game data's dialogue these messages are (GameEngine.Languages).</summary>
    public string Language { get; private set; } = "";
    // the messages the game data has (those after it: new ones, written after the game's)
    private int _loaded;

    /// <summary>A new message after the others (its number); its text empty until written.</summary>
    public int Add() { _changed[Count] = ""; return Count++; }

    /// <summary>Whether a message is a new one (after the game data's), the last of them: it can be taken away.</summary>
    public bool Removable(int i) => i >= _loaded && i == Count - 1;

    /// <summary>The last new message taken away.</summary>
    public void RemoveLast() { if (Count > _loaded) { Count--; _changed.Remove(Count); _texts.Remove(Count); } }

    /// <summary>A message the game data had before this one was made here.</summary>
    public bool IsNew(int i) => i >= _loaded;
    private readonly HashSet<int> _unreadable = new();
    public bool Changed => _changed.Count > 0;

    public GameTexts(GameDataFile f) { _asset = f.Get("kDialogue"); _dialogues = GameDataFile.Unpack(_asset); }

    // as read: the asset, the parts, the messages' texts (every write starts from them: a text back as read is the file's bytes)
    private readonly byte[] _asset;
    private List<byte[]> _origParts, _origMessages;
    private readonly Dictionary<int, string> _origTexts = new();

    /// <summary>The game's messages read (on the engine's thread: the game data it loaded is the same file).</summary>
    public Task Load() => GameEngine.Run(() =>
    {
        Language = GameEngine.Language;
        var blk = ZeldaRtl.Env.dialogue_blk;
        var bytes = blk.ptr.AsSpan(blk.offset, blk.size).ToArray();
        // (its language's dialogue as the game data maps it; else found by its bytes)
        _used = GameEngine.DialogueOf(Language) is int d && d >= 0 && d < _dialogues.Count ? d : _dialogues.FindIndex(x => x.AsSpan().SequenceEqual(bytes));
        if (_used < 0) throw new InvalidDataException("The game's dialogue is not in its data.");
        _parts = GameDataFile.Unpack(_dialogues[_used]);
        _japanese = JapaneseMessages.InUse;
        if (!_japanese) _messages = GameDataFile.Unpack(_parts[1]);
        // (the game's count is its own language's; another language: its own messages)
        Count = _loaded = GameEngine.Languages.Count > 0 && Language != GameEngine.Languages[0] && _messages != null ? _messages.Count : Game.Texts.GameCount;
        for (int i = 0; i < Count; i++)
        {
            // a message the API cannot read: kept as it is (never changed, never written again)
            try { _texts[i] = TextRegistry.Instance.GameMessage(i) ?? ""; }
            catch (Exception) { _unreadable.Add(i); _texts[i] = ""; }
        }
        _origParts = _parts.ToList();
        _origMessages = _messages?.ToList();
        foreach (var (k, v) in _texts) _origTexts[k] = v;
        return 0;
    });

    public string Get(int i) => _changed.TryGetValue(i, out var t) ? t : _texts.GetValueOrDefault(i, "");

    private static List<byte[]> Unpacked(byte[] a) => GameDataFile.Unpack(a);

    /// <summary>The first words of a message, on one line (for lists).</summary>
    public string Short(int i)
    {
        var t = System.Text.RegularExpressions.Regex.Replace(Get(i), @"\[(1|2|3|Scroll|Waitkey)\]|\s+", " ").Trim();
        return t.Length > 60 ? t[..60] + "..." : t;
    }

    /// <summary>A message's new text; null if it is fine, else what is wrong (an unknown command, a letter the font lacks).</summary>
    public string Set(int i, string text) => Keep(i, text, _unreadable.Contains(i) ? null : Check(text));

    /// <summary>A text already checked (<see cref="CheckAsync"/>: what is wrong with it, or null) kept, or refused.</summary>
    public string Keep(int i, string text, string why)
    {
        if (_unreadable.Contains(i)) return "This message could not be read: it is kept as it is.";
        if (why != null) return why;
        if (text == _texts.GetValueOrDefault(i) && i < _loaded) _changed.Remove(i); else _changed[i] = text;
        return null;
    }

    /// <summary>What is wrong with a text, asked of the game without waiting for it (the window goes on as one types).</summary>
    public async Task<string> CheckAsync(string text)
    {
        try
        {
            var b = await GameEngine.RunFirst(() => TextRegistry.Instance.EncodeText(text));
            return !_japanese && b.Contains(DialogueAlphabets.ModLetterMark) ? "A letter the game's font does not have (only the mods' letters would show it)." : null;
        }
        catch (Exception e) { return (e.InnerException ?? e).Message; }
    }

    /// <summary>What is wrong with a text for the game's font and commands, or null.</summary>
    public string Check(string text)
    {
        try
        {
            var b = GameEngine.RunFirst(() => TextRegistry.Instance.EncodeText(text)).GetAwaiter().GetResult();   // (before the pictures being made)
            if (!_japanese && b.Contains(DialogueAlphabets.ModLetterMark))
                return "A letter the game's font does not have (only the mods' letters would show it).";
            return null;
        }
        catch (Exception e) { return (e.InnerException ?? e).Message; }
    }

    /// <summary>The messages that hold these words (any case).</summary>
    public IEnumerable<int> Search(string words) => Enumerable.Range(0, Count).Where(i => string.IsNullOrEmpty(words)
        || Get(i).Contains(words, StringComparison.OrdinalIgnoreCase) || i.ToString("X3").Equals(words, StringComparison.OrdinalIgnoreCase));

    /// <summary>The changed messages into the game data (on the engine's thread: the API encodes them).</summary>
    public Task WriteTo(GameDataFile f) => !Changed ? Task.CompletedTask : GameEngine.Run(() =>
    {
        string was = GameEngine.Language;
        GameEngine.UseLanguage(Language);   // (its letters and codes)
        try { Write(f); }
        finally { GameEngine.UseLanguage(was); }
        return 0;
    });

    private void Write(GameDataFile f)
    {
        var dialogues = GameDataFile.Unpack(f.Get("kDialogue"));   // (the other languages as written already)
        // the messages that differ from the file as read (written from its bytes each time: never growing)
        foreach (var (i, text) in _changed) _texts[i] = text;
        _changed.Clear();
        var differ = _texts.Where(k => !_unreadable.Contains(k.Key) && _origTexts.TryGetValue(k.Key, out var o) && (o != k.Value || _rewriteAll && k.Key > 0)).OrderBy(k => k.Key).ToList();
        var added = Enumerable.Range(_loaded, Count - _loaded).Select(i => _texts.GetValueOrDefault(i, "")).ToList();   // (the new messages, after the game's)
        if (differ.Count == 0 && added.Count == 0)
        {
            _parts = _origParts.ToList();
            _messages = _origMessages?.ToList();
            dialogues[_used] = Unpacked(_asset)[_used];
            f.Set("kDialogue", GameDataFile.Pack(dialogues));
            return;
        }
        _parts = _origParts.ToList();
        _messages = _origMessages?.ToList();
        if (_japanese)
        {
            // each changed message added to the bank, its number pointed at it
            var bank = new List<byte>(_parts[0]);
            var numbers = (byte[])_parts[1].Clone();
            int own = CountMessages(_parts[0]);   // the bank's messages, as the game indexes them
            foreach (var (i, text) in differ)
            {
                var b = TextRegistry.Instance.EncodeText(text);
                bank.AddRange(b[^1] == 0xfb ? b : b.Append((byte)0xfb));
                numbers[i * 2] = (byte)own; numbers[i * 2 + 1] = (byte)(own >> 8);
                own++;
            }
            if (added.Count > 0)
            {
                var more = new List<byte>(numbers);
                foreach (var text in added)
                {
                    var b = TextRegistry.Instance.EncodeText(text);
                    bank.AddRange(b.Length > 0 && b[^1] == 0xfb ? b : b.Append((byte)0xfb));
                    more.Add((byte)own); more.Add((byte)(own >> 8));
                    own++;
                }
                numbers = more.ToArray();
            }
            _parts[0] = bank.ToArray();
            _parts[1] = numbers;
        }
        else
        {
            foreach (var (i, text) in differ)
            {
                var b = TextRegistry.Instance.EncodeText(text).ToList();
                // the game's messages end where their bytes end (the encoder's end mark and the byte after it left out)
                int end = b.LastIndexOf(0x7f);
                if (end >= 0) b.RemoveRange(end, b.Count - end);
                _messages[i] = b.ToArray();
            }
            foreach (var text in added)
            {
                var b = TextRegistry.Instance.EncodeText(text).ToList();
                int end = b.LastIndexOf(0x7f);
                if (end >= 0) b.RemoveRange(end, b.Count - end);
                _messages.Add(b.ToArray());
            }
            _parts[1] = GameDataFile.Pack(_messages);
        }
        dialogues[_used] = GameDataFile.Pack(_parts);
        f.Set("kDialogue", GameDataFile.Pack(dialogues));
    }

    // the Japanese bank's messages as the game counts them (JapaneseMessages.Index: FB ends one; FC, FD take a byte; FE xx [nn])
    private static int CountMessages(byte[] bank)
    {
        int n = 0;
        for (int i = 0; i < bank.Length;)
        {
            int b = bank[i++];
            if (b == 0xfb) n++;
            else if (b is 0xfc or 0xfd) i++;
            else if (b == 0xfe && i < bank.Length) i += bank[i] is >= 0x6b and <= 0x6e or >= 0x77 and <= 0x7a ? 2 : 1;
        }
        return n;
    }

    /// <summary>The self test's: every message written again (encoded from its text).</summary>
    internal void TestRewriteAll() { _rewriteAll = true; for (int i = 1; i < Count; i++) if (!_unreadable.Contains(i)) _changed[i] = Get(i); }
    private bool _rewriteAll;   // (the self test: every message encoded again, not only those changed)
    internal int UnreadableCount => _unreadable.Count;

    /// <summary>The messages as they are (to put back).</summary>
    public Dictionary<int, string> Snapshot() => new(_changed) { [-1] = Count.ToString() };
    public void Restore(Dictionary<int, string> snap)
    {
        _changed.Clear();
        foreach (var (k, v) in snap) if (k >= 0) _changed[k] = v;
        Count = snap.TryGetValue(-1, out var n) && int.TryParse(n, out int c) ? Math.Max(_loaded, c) : _loaded;
        foreach (int k in _texts.Keys.Where(k => k >= Count).ToList()) _texts.Remove(k);
    }

    /// <summary>Every message's text as it is (to undo: the values, whatever was saved since).</summary>
    public string[] Values() => Enumerable.Range(0, Count).Select(Get).ToArray();
    public void PutValues(string[] v)
    {
        while (Count > Math.Max(_loaded, v.Length)) RemoveLast();
        while (Count < v.Length) Add();
        for (int i = 0; i < v.Length && i < Count; i++) if (Get(i) != v[i]) Set(i, v[i]);
    }
}
