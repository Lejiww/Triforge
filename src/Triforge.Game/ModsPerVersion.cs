using System;
using System.Collections.Generic;

namespace Triforge;

/// <summary>
/// What changes for a mod with a game version that is a hack (a game of its own made from the USA's ROM):
/// a mod made for the original game stays off there, and an option may start with another value.
/// A mod says the first itself (its Mod class's OriginalGameOnly, mod.json's originalGameOnly); the list here is only for packages
/// made before that could be said. The same file is built into the game and the launcher (which does not reference it).
/// </summary>
internal static class ModsPerVersion
{
    // packages that do not say it yet
    private static readonly HashSet<string> s_originalOnly = new(StringComparer.OrdinalIgnoreCase)
    {
        "Randomizer",    // it moves the original game's items, and its seeds skip the opening
        "HyruleBelow",   // its tower stands on the original game's map
        "ItemMapChecklist",   // its places are the original game's
        "ExtendedPlus",  // its tower, village and quests too
    };

    // (version, mod, option) -> the value it has while the player has not chosen one
    private static readonly Dictionary<(string Version, string Mod, string Option), object> s_defaults = new()
    {
        [("pw", "LivingWorld", "DarkWorldNight")] = false,   // its Dark World is a second full world of its own
        [("pr", "LivingWorld", "DarkWorldNight")] = false,
    };

    /// <summary>The mod is for the original game only: what it says itself, else the list.</summary>
    public static bool OriginalOnly(string id, bool? said) => said ?? s_originalOnly.Contains(id ?? "");

    /// <summary>The value a mod's option starts with in that version, or null: the mod's own.</summary>
    public static object Default(string version, string mod, string option) => s_defaults.GetValueOrDefault((version, mod, option));
}
