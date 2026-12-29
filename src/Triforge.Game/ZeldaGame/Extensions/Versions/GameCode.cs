namespace Triforge.ZeldaGame;

/// <summary>
/// The version of the code the game plays: the one its data was made from (VersionTables.CodeRevision), the USA's
/// (the C's) without it. The game's code asks it for a behaviour: <c>if (GameCode.Has(CodeDifference.FakeFlippers))</c>.
/// --TF_CODEVERSION=name plays another one on any data (the tests).
/// </summary>
public static class GameCode
{
    private static CodeRevision s_revision = CodeRevision.Usa;

    /// <summary>The version of the code played.</summary>
    public static CodeRevision Revision => s_revision;

    /// <summary>The code played has that difference from the C's.</summary>
    public static bool Has(CodeDifference d) => s_revision.Has(d);

    /// <summary>Where in RAM the number of the bottle in use is (link_item_bottle_index): 7E:F34F, or 7F:5020 (CodeDifference.ShovelHasItsPlace).</summary>
    internal static int BottleIndexAt { get; private set; } = 0xF34F;

    /// <summary>Plays the code of that version (its name as the data carries it; the USA's when unknown or none).</summary>
    public static void Use(string name)
    {
        if (Triforge.LaunchArgs.Get("TF_CODEVERSION") is { } forced)
            name = forced;
        s_revision = CodeRevision.Find(name) ?? CodeRevision.Usa;
        BottleIndexAt = Has(CodeDifference.ShovelHasItsPlace) ? 0x15020 : 0xF34F;
    }
}
