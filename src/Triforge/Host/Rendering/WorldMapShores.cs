namespace Triforge.Host.Rendering;

/// <summary>
/// Where the real world map's land ends past each edge of the world (<see cref="WorldMapArt"/>): for each edge, points
/// along it (pixels from its start: x for the top and the bottom, y for the left and the right) and how far the land
/// reaches there - past the edge (the world mirrored, to finish a tree, a hill, a cliff the edge cuts) or, below 0,
/// short of it (what the edge cuts left out, the shore before it). Between two points the reach goes straight from
/// one to the other. Chosen by eye, edge by edge, so every shape ends whole at the shore.
/// </summary>
internal static class WorldMapShores
{
    /// <summary>The points of an edge (0 top, 1 bottom, 2 left, 3 right) of a world (0 Light, 1 Dark): along, reach, ...</summary>
    public static int[] Of(int world, int edge) => (world, edge) switch
    {
        (0, 0) => kLightTop, (0, 1) => kLightBottom, (0, 2) => kLightLeft, (0, 3) => kLightRight,
        (1, 0) => kDarkTop, (1, 1) => kDarkBottom, (1, 2) => kDarkLeft, _ => kDarkRight,
    };

    private static readonly int[] kLightTop = { 0, -36, 200, -36, 240, 0, 4095, 0 };
    private static readonly int[] kLightBottom = { 0, 0, 4095, 0 };
    private static readonly int[] kLightLeft = { 0, -36, 1600, -36, 1700, 0, 4095, 0 };
    private static readonly int[] kLightRight = { 0, 0, 4095, 0 };
    private static readonly int[] kDarkTop = { 0, -36, 200, -36, 240, 0, 4095, 0 };
    private static readonly int[] kDarkBottom = { 0, 0, 4095, 0 };
    private static readonly int[] kDarkLeft = { 0, -36, 1600, -36, 1700, 0, 4095, 0 };
    private static readonly int[] kDarkRight = { 0, 0, 4095, 0 };
}
