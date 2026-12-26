using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Diagnostics;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// The game ending on an error nobody caught: written whole in the profile played (crash-report.txt), for the player to
/// send - what happened, the system, the graphics card, the mods that were on, the last lines of the game's log. The
/// launcher tells the player (its CrashReports). The player's own folder is written "~": a report is read by others.
/// Tests: --TF_CRASH=start (before the window's content is loaded) or --TF_CRASH=N (at game frame N).
/// </summary>
internal static class CrashReport
{
    public const string FileName = "crash-report.txt";
    private const int kLogLines = 60;

    private static string s_graphics = "not known yet (no window)";
    private static bool s_watching;

    internal static string Graphics => s_graphics;

    /// <summary>The device's name, where the system gives one (a phone's).</summary>
    public static string Device { get; set; }

    /// <summary>From now on an error that ends the game leaves its report.</summary>
    public static void Watch()
    {
        if (s_watching)
            return;
        s_watching = true;
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            Write(e.ExceptionObject as Exception);
            LauncherGate.After();   // (it tells the player of the report)
        };
    }

    /// <summary>The window is there: its graphics card, for a report; and what the run is, in the game's log.</summary>
    public static void WindowMade(GraphicsDevice gd)
    {
        try { s_graphics = string.Join(", ", new[] { gd.Adapter.Description, $"{gd.Adapter.CurrentDisplayMode.Width} x {gd.Adapter.CurrentDisplayMode.Height}" }.Where(s => !string.IsNullOrWhiteSpace(s))); }
        catch (Exception ex) { s_graphics = "not known: " + ex.Message; }
        GameLog.Log($"[START] Triforge {Version}, {System}; graphics: {s_graphics}");
        if (LaunchArgs.Get("TF_CRASH") == "start")
            throw new InvalidOperationException("--TF_CRASH: a test of the crash report");
    }

    /// <summary>Each game frame: the tests' error, when it is due.</summary>
    public static void Frame(uint frame)
    {
        if (s_at is { } at && frame >= at)
            throw new InvalidOperationException("--TF_CRASH: a test of the crash report");
    }

    private static readonly uint? s_at = uint.TryParse(LaunchArgs.Get("TF_CRASH"), out uint n) ? n : null;

    internal static string Version => typeof(CrashReport).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "?";

    internal static string System => $"{RuntimeInformation.OSDescription.Trim()}, {RuntimeInformation.ProcessArchitecture}{(Device == null ? "" : ", " + Device)}";

    /// <summary>That error's report.</summary>
    public static void Write(Exception ex)
    {
        BugLog.WriteNow("the game stopped on an error", ex);
        try
        {
            var t = new StringBuilder();
            t.AppendLine("Triforge stopped on an error").AppendLine();
            t.AppendLine($"Date:      {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            t.AppendLine($"Triforge:  {Version}");
            t.AppendLine($"System:    {System}");
            t.AppendLine($"Graphics:  {s_graphics}");
            t.AppendLine($"Mods:      {Mods()}");
            t.AppendLine($"Game:      frame {GameLog.CurrentFrame}, module {Ram.main_module_index}").AppendLine();
            t.AppendLine(ex?.ToString() ?? "(an error with no description)").AppendLine();
            t.AppendLine("The last lines of the game's log:");
            foreach (string line in GameLog.LastLines(kLogLines))
                t.AppendLine(line);
            GameLog.Log("[CRASH] " + ex);
            Directory.CreateDirectory(GameFolders.Profile);
            File.WriteAllText(Path.Combine(GameFolders.Profile, FileName), WithoutHome(t.ToString()));
        }
        catch (Exception) { }   // (the game ends anyway)
    }

    private static string Mods()
    {
        try
        {
            var on = Modding.ModLoader.Loaded.Select(m => $"{m.Name} {m.Version}").ToArray();
            return on.Length == 0 ? "none" : string.Join(", ", on);
        }
        catch (Exception) { return "not known"; }
    }

    /// <summary>The player's own folder.</summary>
    internal static string Home => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).TrimEnd('/', '\\');

    internal static string WithoutHome(string text)
    {
        string home = Home;
        return home.Length < 4 ? text : text.Replace(home, "~", StringComparison.OrdinalIgnoreCase).Replace(home.Replace('\\', '/'), "~", StringComparison.OrdinalIgnoreCase);
    }
}
