using System;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Triforge.Launcher.Model;

/// <summary>
/// The launcher's own settings (not the game's, which are each profile's): what it does while the game runs, the game
/// files' copies, the page it opens on, its animations, and its window's place. Kept in the game's
/// LauncherData\settings.json.
/// </summary>
public sealed class LauncherSettings
{
    /// <summary>While the game runs: "minimize" (and back when it closes), "stay", "close" (the launcher closes).</summary>
    public string WhilePlaying { get; set; } = "minimize";
    /// <summary>A copy of the profile's game files before each game.</summary>
    public bool CopyBeforeGame { get; set; } = true;
    /// <summary>How many copies a profile keeps (the oldest go).</summary>
    public int CopiesKept { get; set; } = 20;
    /// <summary>The page the launcher opens on: "home", "profile" (the profile chosen last), "profiles".</summary>
    public string StartPage { get; set; } = "home";
    /// <summary>No animation, no transition (comfort).</summary>
    public bool ReduceMotion { get; set; }
    /// <summary>The time of the last crash report the player was told of (CrashReports).</summary>
    public DateTime CrashTold { get; set; }
    /// <summary>The last new version of Triforge the player was asked about at a start (then only the quiet line on Home).</summary>
    public string UpdateTold { get; set; }
    /// <summary>The window's place and size when it last closed (null: centered, 1280 x 800).</summary>
    public WindowPlace Window { get; set; }

    public sealed class WindowPlace
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public bool Maximized { get; set; }
    }

    public static readonly string[] WhilePlayingChoices = { "minimize", "stay", "close" };
    public static readonly string[] StartPages = { "home", "profile", "profiles" };
    public static readonly int[] CopiesChoices = { 5, 10, 20, 50 };

    private static string PathOf => Path.Combine(ProfileStore.LauncherFolder, "settings.json");

    public static LauncherSettings Current { get; private set; } = Load();

    private static LauncherSettings Load()
    {
        try
        {
            if (File.Exists(PathOf))
                return Checked(JsonSerializer.Deserialize<LauncherSettings>(File.ReadAllText(PathOf), Profile.Json) ?? new LauncherSettings());
        }
        catch (JsonException) { }
        catch (IOException) { }
        return new LauncherSettings();
    }

    private static LauncherSettings Checked(LauncherSettings s)
    {
        if (!WhilePlayingChoices.Contains(s.WhilePlaying))
            s.WhilePlaying = "minimize";
        if (!StartPages.Contains(s.StartPage))
            s.StartPage = "home";
        if (!CopiesChoices.Contains(s.CopiesKept))
            s.CopiesKept = 20;
        return s;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(ProfileStore.LauncherFolder);
            File.WriteAllText(PathOf, JsonSerializer.Serialize(Checked(this), Profile.Json));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
