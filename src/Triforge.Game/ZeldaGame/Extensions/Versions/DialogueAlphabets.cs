using System.Collections.Generic;
using System.Linq;

namespace Triforge.ZeldaGame;

/// <summary>
/// The letters of the game's dialogue in each language its data may hold (the zelda3 asset tool's alphabets,
/// DialogueAlphabets.Generated.cs) and which one is played: the mods' texts are written and read in it. The USA's
/// messages use the original codes; the European versions' the "new" ones (Env.dialogue_flags bit 0: commands from
/// 0x7f, a command byte 0x87 then its value).
/// </summary>
public static partial class DialogueAlphabets
{
    /// <summary>The language played (its code in the game's data: us, fr, de...), set as the game starts.</summary>
    public static string Language { get; set; } = "us";

    /// <summary>The letters of the language played, by their code.</summary>
    public static string[] Current => s_all.TryGetValue(Language ?? "us", out var a) ? a.Alphabet : s_all["us"].Alphabet;

    /// <summary>The letters of a language (the USA's when unknown).</summary>
    public static string[] Of(string language) => s_all.TryGetValue(language ?? "us", out var a) ? a.Alphabet : s_all["us"].Alphabet;

    /// <summary>One of the languages' fonts has a picture of this name ("Up" for [Up]).</summary>
    public static bool IsPicture(string name) => (s_pictures ??= s_all.Values.SelectMany(a => a.Alphabet).Where(l => l.Length > 2 && l[0] == '[').Select(l => l[1..^1]).ToHashSet()).Contains(name);
    private static HashSet<string> s_pictures;

    /// <summary>The language played writes its messages in the new codes.</summary>
    public static bool NewFormat => (ZeldaRtl.Env.dialogue_flags & 1) != 0;

    /// <summary>
    /// The language played writes its messages in a European version's own codes, as its ROM has them (France,
    /// Germany, the Canadian French one; dialogue flags 8): letters below 0x70, commands from 0x70 (<see
    /// cref="RomEuropeanCommands"/>, a command of two bytes then its value), the dictionary's words from 0x90.
    /// </summary>
    public static bool RomEuropeanCodes => (ZeldaRtl.Env.dialogue_flags & 8) != 0;

    /// <summary>The European versions' commands from 0x70, in their order, and whether each takes a value.</summary>
    public static readonly (string Name, bool HasValue)[] RomEuropeanCommands =
    {
        ("Selchg", false), ("Choose3", false), ("Choose2", false), ("Scroll", false), ("1", false), ("2", false),
        ("3", false), ("Color", true), ("Wait", true), ("Sound", true), ("Speed", true), ("Mark", false),
        ("Mark2", false), ("Clear", false), ("Waitkey", false), ("EndMessage", false), ("NextPic", false),
        ("Choose", false), ("Item", false), ("Name", false), ("Window", true), ("Number", true), ("Position", true),
        ("ScrollSpd", true),
    };

    /// <summary>The first command of <see cref="RomEuropeanCodes"/>, and its dictionary's first word.</summary>
    public const int RomEuropeanCommandStart = 0x70, RomEuropeanDictionaryStart = 0x90;

    /// <summary>
    /// The byte before one of the mods' letters (ExtFont) in a mod's text: 0x80 in the original codes (a letter past
    /// the commands), 0xff in the new ones (0x80 is a command there; a mod's text holds no dictionary word), 0x88 in a
    /// European version's own (its text's bank switch, never in a message).
    /// </summary>
    public static byte ModLetterMark => NewFormat ? (byte)0xff : RomEuropeanCodes ? (byte)0x88 : (byte)0x80;
}
