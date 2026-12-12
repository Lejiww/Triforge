using System.IO;

using Triforge.ZeldaGame;

namespace Triforge.Api;

public sealed partial class GameData
{
    /// <summary>The game data played: its zelda3_assets.dat (full path).</summary>
    public string AssetsFile => Path.GetFullPath(GameFolders.AssetsFile);

    /// <summary>The folder of the game data played (where its project's files lie beside it).</summary>
    public string Folder => Path.GetDirectoryName(AssetsFile) ?? "";
}
