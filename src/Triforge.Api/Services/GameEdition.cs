using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>The region a version of the game was sold in.</summary>
public enum GameRegion
{
    /// <summary>North America (the code the others are told apart from).</summary>
    Usa,
    /// <summary>Japan (versions 1.0, 1.1, 1.2).</summary>
    Japan,
    /// <summary>Europe, in English.</summary>
    Europe,
    /// <summary>France.</summary>
    France,
    /// <summary>Germany.</summary>
    Germany,
    /// <summary>Canada, in French.</summary>
    Canada,
}

/// <summary>
/// The version of the game the player's data was made from (Game.Edition): its region, its revision, the language of
/// its texts. Numbers that differ between versions (the game's message numbers, the text box's line length, the
/// credits' letters) follow it; a mod that writes such numbers checks it, or uses the API's names instead.
/// </summary>
public sealed class GameEdition
{
    internal static readonly GameEdition Instance = new();

    private GameEdition() { }

    /// <summary>Its short name, as the game's data carries it: us, jp10, jp11, jp12, eu, fr, de, fc; pw, pr: Parallel Worlds, Parallel Remodel.</summary>
    public string Code => GameCode.Revision.Name;

    /// <summary>Its name for the player: "USA", "Japan 1.0", "France"...</summary>
    public string Name => GameCode.Revision.Label;

    /// <summary>The region it was sold in.</summary>
    public GameRegion Region => GameCode.Revision.Name switch
    {
        "jp10" or "jp11" or "jp12" => GameRegion.Japan,
        "eu" => GameRegion.Europe,
        "fr" => GameRegion.France,
        "de" => GameRegion.Germany,
        "fc" => GameRegion.Canada,
        _ => GameRegion.Usa,
    };

    /// <summary>The revision within its region: 0 for 1.0, 1 for 1.1, 2 for 1.2 (only Japan has more than one).</summary>
    public int Revision => GameCode.Revision.Name switch { "jp11" => 1, "jp12" => 2, _ => 0 };

    /// <summary>The language of its texts, as its data names it (us, fr, de, jp...). "pw" for Parallel Worlds and for Parallel Remodel, its easier
    /// form (<see cref="Code"/> tells them apart: pw, pr).</summary>
    public string Language => DialogueAlphabets.Language switch { null => "us", "pr" => "pw", var language => language };

    /// <summary>Its texts are in Japanese (a narrower text box: <see cref="TextRegistry.LineLength"/>).</summary>
    public bool IsJapanese => JapaneseMessages.InUse;

    /// <summary>A PAL version (Europe, France, Germany): 50 images a second on the console, some speeds of its own.</summary>
    public bool IsPal => Region is GameRegion.Europe or GameRegion.France or GameRegion.Germany;

    /// <summary>The same as <see cref="Name"/>.</summary>
    public override string ToString() => Name;
}
