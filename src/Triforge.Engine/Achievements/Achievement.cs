using System;

namespace Triforge.Engine.Achievements;

/// <summary>
/// One achievement: what it is (the game's own set or a mod's), and where the game file being played stands with it.
/// The game's own ones read the game's memory each frame (<see cref="Condition"/>, <see cref="Measure"/>); a mod's are
/// unlocked by the mod (<see cref="AchievementBook.Unlock"/>, <see cref="AchievementBook.SetProgress"/>).
/// </summary>
public sealed class Achievement
{
    /// <summary>The game's own set's source.</summary>
    public const string GameSource = "game";

    /// <summary>"game.sword", "&lt;mod id&gt;.&lt;its id&gt;": unique among all.</summary>
    public string Id { get; }
    /// <summary><see cref="GameSource"/>, or the mod's id.</summary>
    public string Source { get; }
    public string Name { get; set; }
    public string Description { get; set; }
    /// <summary>Shown as "???" until unlocked.</summary>
    public bool Hidden { get; set; }
    /// <summary>0: unlocked at once; else unlocked when <see cref="Progress"/> reaches it (a progress bar).</summary>
    public int Goal { get; set; }
    /// <summary>The picture the layers above draw it with (a mod's), null for the engine's trophy.</summary>
    public object Icon { get; set; }
    public int IconFrame { get; set; }
    /// <summary>What plays when its card shows; null: its mod's (<see cref="AchievementBook.SourceSounds"/>), else the
    /// engine's (<see cref="AchievementBook.DefaultSound"/>).</summary>
    public UnlockSound Sound { get; set; }

    /// <summary>The game's own: true once it is done, read from the game's memory.</summary>
    internal Func<bool> Condition { get; init; }
    /// <summary>The game's own with a <see cref="Goal"/>: how far the game file is, read from the game's memory.</summary>
    internal Func<int> Measure { get; init; }
    /// <summary>The game's own with a <see cref="Goal"/> counted over time: how much to add this frame (rupees thrown...).</summary>
    internal Func<int> Tally { get; init; }

    // ---- the game file played

    /// <summary>Where the game file stands (0 to <see cref="Goal"/>).</summary>
    public int Progress { get; internal set; }
    public bool IsUnlocked => UnlockedAt != null;
    /// <summary>When it was unlocked (local time), null while it is not.</summary>
    public DateTime? UnlockedAt { get; internal set; }
    /// <summary>Unlocked with no state loaded, no turbo and no debug mode since the game file was opened.</summary>
    public bool Clean { get; internal set; }

    public Achievement(string source, string id, string name, string description)
    {
        Source = source ?? throw new ArgumentNullException(nameof(source));
        Id = $"{source}.{id ?? throw new ArgumentNullException(nameof(id))}";
        Name = name ?? id;
        Description = description ?? "";
    }

    internal void Forget()
    {
        Progress = 0;
        UnlockedAt = null;
        Clean = false;
    }

    public override string ToString() => $"{Id} ({(IsUnlocked ? "unlocked" : Goal > 0 ? $"{Progress}/{Goal}" : "locked")})";
}
