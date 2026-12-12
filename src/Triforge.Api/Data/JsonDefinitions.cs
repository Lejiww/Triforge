using System.Collections.Generic;

namespace Triforge.Api;

/// <summary>A definitions file applied (again), and the problems found in it (empty: none).</summary>
/// <param name="Path">The file's path.</param>
/// <param name="Problems">The problems found (empty: none).</param>
public readonly record struct DefinitionsArgs(string Path, IReadOnlyList<string> Problems);

/// <summary>
/// The mods' content described in JSON (<see cref="GameData.Definitions"/>): every loaded mod's <c>Data/*.json</c>
/// files, applied once every mod is loaded and again whenever one changes while the game runs. See the modding
/// reference ("JSON definitions") for every key.
/// </summary>
public sealed class JsonDefinitions
{
    /// <summary>The one JsonDefinitions (<c>Game.Data</c> gives it).</summary>
    internal static readonly JsonDefinitions Instance = new();

    private JsonDefinitions() { }

    /// <summary>The files applied, by path.</summary>
    public IReadOnlyCollection<string> Files => Definitions.Files;

    /// <summary>The problems a file had the last time it was applied (empty: none).</summary>
    public IReadOnlyList<string> ProblemsOf(string path) => Definitions.ProblemsOf(path);

    /// <summary>Applies every file again (what each applied is undone first).</summary>
    public void ReloadAll() => Definitions.ReloadAll();

    /// <summary>A file was applied (again): its path and the problems found.</summary>
    public GameEvent<DefinitionsArgs> Applied => Definitions.Applied;
}
