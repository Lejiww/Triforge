namespace Triforge.Api;

/// <summary>
/// A few of the game's overworld map16 tiles by name (the ones mods use most; the game has thousands with
/// no names: give the number for the others). With <see cref="OverworldMap.SetTile(AreaId, int, int, OverworldTile)"/>, or cast to int.
/// </summary>
public enum OverworldTile
{
    /// <summary>Plain grass.</summary>
    Grass = 0x034,
    /// <summary>A bush Link can lift or cut.</summary>
    Bush = 0x036,
    /// <summary>Kakariko's light stone path.</summary>
    Path = 0x3CA,
    /// <summary>Kakariko's wooden fence (posts and rails), a piece of a line.</summary>
    WoodenFence = 0x338,
}
