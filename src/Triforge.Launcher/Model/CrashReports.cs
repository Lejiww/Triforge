using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Triforge.Launcher.Model;

/// <summary>
/// The game ended on an error: its report, in the profile's folder (crash-report.txt, written by the game), told to
/// the player once - when the game ends, or at the launcher's next start when it was closed. A game stopped by the
/// system before it could write one gets a shorter report, made here.
/// </summary>
public static class CrashReports
{
    /// <summary>The report's name in the profile's folder (the game's: src/Triforge/Host/CrashReport.cs).</summary>
    public const string FileName = "crash-report.txt";

    /// <summary>A report not told yet: the profile, its text.</summary>
    public sealed record Report(Profile Profile, string File, string Text);

    /// <summary>The last report the player was not told of (told from then on), or null.</summary>
    public static Report Next()
    {
        try
        {
            var last = ProfileStore.All.Select(p => (Profile: p, File: new FileInfo(Path.Combine(p.Folder, FileName))))
                .Where(r => r.File.Exists && r.File.LastWriteTimeUtc > LauncherSettings.Current.CrashTold)
                .OrderByDescending(r => r.File.LastWriteTimeUtc).FirstOrDefault();
            if (last.File == null)
                return null;
            LauncherSettings.Current.CrashTold = last.File.LastWriteTimeUtc;
            LauncherSettings.Current.Save();
            return new Report(last.Profile, last.File.FullName, File.ReadAllText(last.File.FullName));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>
    /// The game of that profile, started at <paramref name="started"/>, ended with that exit code: when the system
    /// stopped it on an error and it left no report, one is written.
    /// </summary>
    public static void GameOver(Profile p, DateTime started, int? exitCode)
    {
        if (exitCode is not { } code || !Crashed(code, OperatingSystem.IsWindows()))
            return;
        try
        {
            string file = Path.Combine(p.Folder, FileName);
            if (File.Exists(file) && File.GetLastWriteTimeUtc(file) >= started)
                return;
            var t = new StringBuilder();
            t.AppendLine("Triforge was stopped by the system").AppendLine();
            t.AppendLine($"Date:      {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            t.AppendLine($"Triforge:  {News.OwnVersion}");
            t.AppendLine($"System:    {RuntimeInformation.OSDescription.Trim()}, {RuntimeInformation.ProcessArchitecture}");
            t.AppendLine($"Exit code: {code} (0x{code:X8})").AppendLine();
            string log = Path.Combine(PlayerFolder.For(GameInstall.Folder), "zelda_debug.log");
            if (File.Exists(log) && File.GetLastWriteTimeUtc(log) >= started)
            {
                t.AppendLine("The last lines of the game's log:");
                using var open = new StreamReader(new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
                foreach (string line in open.ReadToEnd().Split('\n').TakeLast(60))
                    t.AppendLine(line.TrimEnd());
            }
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            File.WriteAllText(file, home.Length < 4 ? t.ToString() : t.ToString().Replace(home, "~", StringComparison.OrdinalIgnoreCase));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>
    /// An exit code of a program stopped on an error: Windows' error codes (0xC0000005...), but not a closed console
    /// (0xC000013A); elsewhere 128 and the signal (illegal instruction, abort, bus error, arithmetic, bad memory), but
    /// not a program told to stop.
    /// </summary>
    public static bool Crashed(int code, bool windows) =>
        windows ? code < 0 && code != unchecked((int)0xC000013A) : code is 128 + 4 or 128 + 6 or 128 + 7 or 128 + 8 or 128 + 10 or 128 + 11;
}
