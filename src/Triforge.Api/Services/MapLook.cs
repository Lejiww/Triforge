namespace Triforge.Api;

/// <summary>
/// How the world map looks now (<see cref="GameMap.Look"/>): its light and its sky, set by a mod while the map shows
/// (Living World: the hour, the season, the weather), drawn by the engine on the Real world map (the Parchment, a drawn
/// map, never changes). As it
/// is set, it stays; the engine's own look is a clear day.
/// <code>
/// Game.World.Map.Look.Night = 0.8f;   // a deep night
/// Game.World.Map.Look.Snow = 1f;      // the land under the snow
/// </code>
/// </summary>
public sealed class MapLook
{
    /// <summary>The one MapLook (<c>Game.World.Map</c> gives it).</summary>
    internal static readonly MapLook Instance = new();

    private MapLook() { }

    /// <summary>The night over the map: 0 day .. 1 deep night.</summary>
    public float Night { get; set; }

    /// <summary>How much of the sky the clouds over the map cover, 0 none .. 1 all.</summary>
    public float Clouds { get; set; } = 0.3f;

    /// <summary>A grey, heavy sky: the clouds darker, the land dimmer, 0 .. 1.</summary>
    public float Overcast { get; set; }

    /// <summary>Rain falling over the map (a grey veil under the clouds), 0 .. 1.</summary>
    public float Rain { get; set; }

    /// <summary>The land white under the snow, 0 .. 1.</summary>
    public float Snow { get; set; }

    /// <summary>The greens turned to autumn's yellows and reds, 0 .. 1.</summary>
    public float Autumn { get; set; }

    /// <summary>The map's colors multiplied (the dusk's gold, a season's cold): 1, 1, 1 as they are.</summary>
    public float Red { get; set; } = 1f;
    /// <summary>The map's green multiplied (1: as it is).</summary>
    public float Green { get; set; } = 1f;
    /// <summary>The map's blue multiplied (1: as it is).</summary>
    public float Blue { get; set; } = 1f;

    /// <summary>The map's color saturation (1 as it is, 0 gray).</summary>
    public float Saturation { get; set; } = 1f;

    /// <summary>Back to the engine's own look: a clear day.</summary>
    public void Reset()
    {
        Night = Overcast = Rain = Snow = Autumn = 0f;
        Red = Green = Blue = Saturation = 1f;
        Clouds = 0.3f;
    }
}
