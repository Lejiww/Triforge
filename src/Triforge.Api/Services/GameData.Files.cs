using System.IO;
using System.Linq;

using Triforge.ZeldaGame;

namespace Triforge.Api;

public sealed partial class GameData
{
    /// <summary>The game data played: its zelda3_assets.dat (full path).</summary>
    public string AssetsFile => Path.GetFullPath(GameFolders.AssetsFile);

    /// <summary>
    /// The player's own game file (a ROM) of one version, by its SHA-1 (40 letters and digits, of the file without a copier's
    /// header), as they gave it to the launcher; null when they have not. Only to be read: a mod that needs another
    /// version than the one played says so to the player, who adds it in the launcher.
    /// </summary>
    public string RomFile(string sha1)
    {
        if (string.IsNullOrEmpty(sha1) || !sha1.All(char.IsAsciiHexDigit))
            return null;
        // (the launcher's folder: the one of the data played, else the one of this copy of the game)
        return new[] { Path.GetDirectoryName(Folder), Path.Combine(GameFolders.Data, "LauncherData", "roms") }
            .Where(roms => !string.IsNullOrEmpty(roms)).Select(roms => Path.Combine(roms, sha1.ToUpperInvariant(), "rom.sfc")).FirstOrDefault(File.Exists);
    }

    /// <summary>The folder of the game data played (where its project's files lie beside it).</summary>
    public string Folder => Path.GetDirectoryName(AssetsFile) ?? "";
}
