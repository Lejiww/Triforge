namespace Triforge.Api;

/// <summary>
/// The blocks of a game data (zelda3_assets.dat) by name: the game's running data (<see cref="GameData.Assets"/>) or a
/// file being changed (<see cref="GameDataFile"/>). The game data's own tables over it (<see cref="OverworldPlaces"/>...)
/// work on either.
/// </summary>
public interface IGameTables
{
    /// <summary>It has a block of that name.</summary>
    bool Has(string name);
    /// <summary>A block's bytes (a copy, or the file's own array: change it through <see cref="Set"/>).</summary>
    byte[] Get(string name);
    /// <summary>Replaces a block.</summary>
    void Set(string name, byte[] data);
}
