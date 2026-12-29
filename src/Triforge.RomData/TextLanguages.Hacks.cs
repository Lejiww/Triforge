namespace Triforge.RomData;

/// <summary>The dialogue of the hacks of the game (the asset tool's list, generated, has the game's versions and its translations).</summary>
internal static partial class TextLanguages
{
    static TextLanguages()
    {
        // Parallel Worlds: the USA's text, one word of its dictionary another; three of its messages (57, 373,
        // 386) use a code past the USA's alphabet, its font's own picture there
        var words = (string[])LangUS.Dictionary.Clone();
        words[8] = "ide";
        All["pw"] = OfHack(words);
        All["pr"] = OfHack(LangUS.Dictionary);   // (Parallel Remodel: the USA's word again)
    }

    private static TextLanguage OfHack(string[] words) => new()
    {
        Alphabet = [.. LangUS.Alphabet, "[5F]", "[60]", "[61]", "[62]"], Dictionary = words, CommandLengths = LangUS.CommandLengths, CommandNames = LangUS.CommandNames,
        RomAddrs = LangUS.RomAddrs, CommandStart = LangUS.CommandStart, SwitchBank = LangUS.SwitchBank, Finish = LangUS.Finish,
        DictBaseEnc = LangUS.DictBaseEnc, DictBaseDec = LangUS.DictBaseDec, EscapeCharacter = LangUS.EscapeCharacter, NewEncoder = LangUS.NewEncoder,
    };
}
