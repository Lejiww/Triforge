namespace Triforge.Presentation.Hd;

/// <summary>
/// The places' names on the world map (Effects: Place names): where each name is (world pixels, the middle of the
/// name), the Light World's then the Dark World's. The game data may have its own (the GD Editor's, from its
/// database: <see cref="Own"/>); else Triforge's.
/// </summary>
public static class MapPlaceNames
{
    /// <summary>Triforge's own names.</summary>
    public static readonly (int X, int Y, string Name)[][] Game =
    {
        new[]
        {
            (512, 470, "Lost Woods"), (2600, 380, "Death Mountain"), (3830, 700, "Zora's River"), (1792, 1180, "Sanctuary"),
            (2304, 1150, "Graveyard"), (3328, 1250, "Witch's Hut"), (512, 1960, "Kakariko Village"), (2048, 1780, "Hyrule Castle"),
            (3584, 1960, "Eastern Palace"), (2304, 2640, "Link's House"), (512, 3500, "Desert of Mystery"),
            (1792, 3800, "Great Swamp"), (3072, 3460, "Lake Hylia"),
        },
        new[]
        {
            (512, 470, "Skull Woods"), (2600, 380, "Dark Death Mountain"), (3830, 380, "Turtle Rock"),
            (512, 1960, "Village of Outcasts"), (2048, 1780, "Pyramid of Power"), (3584, 1960, "Palace of Darkness"),
            (2304, 2640, "Bomb Shop"), (512, 3500, "Misery Mire"), (1792, 3800, "Swamp Palace"),
            (3072, 3460, "Lake of Ill Omen"),
        },
    };

    /// <summary>The game data's own names (null: Triforge's).</summary>
    public static (int X, int Y, string Name)[][] Own { get; set; }

    /// <summary>The names shown.</summary>
    public static (int X, int Y, string Name)[][] Now => Own ?? Game;
}
