using System;
using System.IO;

namespace Triforge.ZeldaGame;

/// <summary>
/// Where the game keeps the player's files: everything is the profile's - its saves\, its Mods\, its settings.json.
/// The launcher plays a profile with the program's --profile &lt;folder&gt;; the debug profile (--debug-profile, or a mod
/// being made: --mods) is the game's Profiles\Debug, its mods the game's own Mods\ (where the mods are built) unless
/// --mods names others. The reference saves (saves\ref) stay the game's. The tools with no profile use the game's folder.
/// </summary>
public static class GameFolders
{
    /// <summary>The name of the debug profile's folder in Profiles\.</summary>
    public const string DebugProfileName = "Debug";

    /// <summary>The game's own folder.</summary>
    public static string Game => AppDomain.CurrentDomain.BaseDirectory;

    private static string s_data;

    /// <summary>Where the program may write (its log, the dedicated server's folder): the game's folder, or the player's own when that one cannot be written to.</summary>
    public static string Data => s_data ??= DataOf(Game);

    /// <summary>The same for the game in that folder (the editor, whose program is in the game's Editor\).</summary>
    public static string DataOf(string game) => PlayerFolder.For(game);

    /// <summary>The profile played: its folder (the game's own until one is chosen).</summary>
    public static string Profile { get; private set; } = AppDomain.CurrentDomain.BaseDirectory;

    /// <summary>A profile was chosen (--profile or the debug profile): the game may start.</summary>
    public static bool Chosen { get; private set; }

    /// <summary>The debug profile is played (a mod maker's run, not the launcher's).</summary>
    public static bool IsDebugProfile { get; private set; }

    /// <summary>The profile's saves: sram.dat, the save states, the game files' options and achievements, the mods' data.</summary>
    public static string Saves => Path.Combine(Profile, "saves");

    /// <summary>The profile's mods (the debug profile's: the game's own Mods\).</summary>
    public static string Mods => Path.Combine(IsDebugProfile ? Game : Profile, "Mods");

    /// <summary>
    /// The game's data it reads: the file the launcher gives (--assets: made from the profile's ROM), else the game's own
    /// Assets\zelda3_assets.dat (the debug profile, the tests).
    /// </summary>
    public static string AssetsFile { get; private set; } = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "zelda3_assets.dat");

    /// <summary>Reads the game's data from that file.</summary>
    public static void UseAssets(string file) => AssetsFile = Path.GetFullPath(file);

    /// <summary>Plays the profile in that folder.</summary>
    public static void PlayProfile(string folder)
    {
        Profile = Path.GetFullPath(folder);
        IsDebugProfile = false;
        Chosen = true;
    }

    /// <summary>Plays the debug profile (Profiles\Debug of the game's folder), made when missing.</summary>
    public static void PlayDebugProfile()
    {
        Profile = Path.Combine(Game, "Profiles", DebugProfileName);
        Directory.CreateDirectory(Profile);
        IsDebugProfile = true;
        Chosen = true;
    }
}
