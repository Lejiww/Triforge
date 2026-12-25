using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;

namespace Triforge.Launcher.Model;

/// <summary>
/// The game the launcher runs: its folder (--GAME, else the launcher's own folder, else the one above it: the game's
/// Launcher\ folder; in the repository, the game's build beside the launcher's), its program, and starting it with a
/// profile (--profile) and the game's data made from its ROM (--assets).
/// </summary>
public static class GameInstall
{
    /// <summary>The game's program name on this system.</summary>
    public static string ExeName => OperatingSystem.IsWindows() ? "Triforge.exe" : "Triforge";

    /// <summary>What the player is told when the game's folder was not found.</summary>
    public const string Missing = "The game's files are missing. Install Triforge again.";

    /// <summary>The game's folder, or null when none was found.</summary>
    public static string Folder { get; } = Find();

    /// <summary>Where the profiles and the launcher's own files are (PlayerFolder: the game's folder, or the player's own when that one cannot be written to).</summary>
    public static string DataFolder { get; } = PlayerFolder.For(Folder ?? AppContext.BaseDirectory);

    private static string Find()
    {
        string given = LaunchArgs.Get("GAME");
        if (!string.IsNullOrEmpty(given))
            return Has(given) ? Path.GetFullPath(given) : null;
        string own = AppContext.BaseDirectory;
        string up = Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(own));
        // (the repository: src\Triforge.Launcher\bin\<configuration>\net9.0 beside src\Triforge\bin\<configuration>\net9.0)
        string config = up == null ? null : Path.GetFileName(Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(own)));
        string repo = config == null ? null : Path.GetFullPath(Path.Combine(own, "..", "..", "..", "..", "Triforge", "bin", config, "net9.0"));
        foreach (string f in new[] { own, up, repo })
            if (f != null && Has(f))
                return Path.GetFullPath(f);
        return null;
    }

    private static bool Has(string folder) => GameSystem.Current.HasGame(folder);

    /// <summary>The map editor's program (in the game's Editor folder), or null when it is not there.</summary>
    public static string EditorPath
    {
        get
        {
            if (Folder == null) return null;
            string p = Path.Combine(Folder, "Editor", OperatingSystem.IsWindows() ? "TriforgeEditor.exe" : "TriforgeEditor");
            return File.Exists(p) ? p : null;
        }
    }

    /// <summary>
    /// Opens the map editor on a game data (only the launcher does: --launcher, the data's file, its name and id).
    /// Null and <paramref name="problem"/> when it cannot.
    /// </summary>
    public static Process OpenEditor(GameData.Entry e, out string problem)
    {
        problem = null;
        string exe = EditorPath;
        if (exe == null) { problem = "The GD Editor is missing. Install Triforge again."; return null; }
        string data = GameData.DataOf(e);
        if (data == null) { problem = "This game data could not be read."; return null; }
        var psi = new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe), UseShellExecute = false };
        foreach (string arg in new[] { "--launcher", "--assets", data, "--name", e.Shown, "--id", e.Sha1 })
            psi.ArgumentList.Add(arg);
        try { return Process.Start(psi); }
        catch (Exception ex) { problem = "The GD Editor could not start: " + ex.Message; return null; }
    }

    /// <summary>
    /// The game's title screen filmed for a game data just added (its --TF_TITLECLIP: the game runs hidden and silent
    /// on a profile of its own, films about 12 seconds and quits): <paramref name="progress"/> from 0 to 1. Whether the
    /// clip was made (none: the profiles keep the launcher's own picture until they have clips). Not started when it
    /// is not <paramref name="wanted"/> any more; given up when the player plays (<see cref="StopFilming"/>).
    /// </summary>
    public static bool FilmTitle(GameData.Entry e, Action<double> progress, Func<bool> wanted = null)
    {
        if (Folder == null || !GameSystem.Current.FilmsTitles || File.Exists(e.TitleClipPath))
            return File.Exists(e.TitleClipPath);
        string work = Path.Combine(ProfileStore.LauncherFolder, "title-clip");
        var psi = new ProcessStartInfo(Path.Combine(Folder, ExeName))
        {
            WorkingDirectory = Folder, UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true,
        };
        foreach (string arg in new[] { "--profile", work, "--assets", e.DataPath, "--TF_NOAUDIO=1", "--TF_TITLECLIP=" + e.TitleClipPath })
            psi.ArgumentList.Add(arg);
        try
        {
            Directory.CreateDirectory(work);
            Process started;
            lock (s_film)
            {
                if (s_noFilm || wanted?.Invoke() == false)
                    return false;
                s_filming = started = Process.Start(psi);
            }
            using var p = started;
            p.OutputDataReceived += (_, line) =>
            {
                // "clip 60/240"
                var m = line.Data == null ? null : System.Text.RegularExpressions.Regex.Match(line.Data, @"^clip (\d+)/(\d+)$");
                if (m is { Success: true })
                    progress(double.Parse(m.Groups[1].Value) / double.Parse(m.Groups[2].Value));
            };
            p.BeginOutputReadLine();
            if (!p.WaitForExit(TimeSpan.FromMinutes(2)))
                p.Kill(true);
            p.WaitForExit();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException
                                   or System.ComponentModel.Win32Exception) { }
        finally { lock (s_film) s_filming = null; }
        try { Directory.Delete(work, true); }   // (the game's run there left nothing worth keeping)
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return File.Exists(e.TitleClipPath);
    }

    private static readonly object s_film = new();
    private static Process s_filming;
    private static bool s_noFilm;

    /// <summary>
    /// The title screen being filmed is given up: one game runs at a time in a folder, and the player's comes first (the
    /// film is made at the launcher's next start). <paramref name="andNoOther"/>: none is started after it either, the
    /// program's files are about to change (ProgramUpdate).
    /// </summary>
    internal static void StopFilming(bool andNoOther = false)
    {
        Process p;
        lock (s_film)
        {
            s_noFilm = andNoOther;
            p = s_filming;
        }
        try
        {
            p?.Kill(true);
            p?.WaitForExit(3000);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }   // (over already)
    }

    /// <summary>
    /// Starts the game with that profile, after a copy of its game files (Backups). The game running, or null with
    /// the reason it could not start.
    /// </summary>
    public static IGameRun Play(Profile profile, out string problem, bool launcherAfter = false)
    {
        problem = null;
        if (Folder == null)
        {
            problem = Missing;
            return null;
        }
        string data = GameData.DataFor(profile);
        if (data == null)
        {
            problem = "Choose this profile's ROM first.";
            return null;
        }
        try
        {
            if (LauncherSettings.Current.CopyBeforeGame)
                Backups.Make(profile);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }   // no copy: the game still starts
        StopFilming();
        try
        {
            var args = new List<string> { "--profile", profile.Folder, "--assets", data };
            if (launcherAfter)
            {
                args.Add("--launcher-after");
                if (LaunchArgs.Get("APPIMAGE") is { Length: > 0 } image)   // (what the AppImage told this launcher, for the next one)
                    args.Add("--APPIMAGE=" + image);
            }
            var p = GameSystem.Current.Play(args);
            profile.LastPlayed = DateTime.Now;
            profile.Save();
            return p;
        }
        catch (Exception ex)
        {
            problem = "The game could not start: " + ex.Message;
            return null;
        }
    }
}
