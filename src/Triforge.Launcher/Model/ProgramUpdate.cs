using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Formats.Tar;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;

namespace Triforge.Launcher.Model;

/// <summary>
/// Triforge brought up to date by the launcher: the file of the new version this copy came from (the setup, the archive,
/// the AppImage) downloaded from the project's releases, its SHA-256 checked against the release's own list, the new
/// launcher started once to see that it runs here, then put in the place of the one before and started. The player's
/// files (profiles, saves, mods, settings) are never touched, and whatever fails, the version before is put back.
///   Windows, installed by the setup: the new setup, silent, in the same folder;
///   Windows' zip, Linux' archive, Triforge.app: the program's own files changed one for the other;
///   AppImage: its one file.
/// Not here: a Flatpak (the system's), a folder that cannot be written to, a build of the repository. The page then
/// only leads to the download page. Android's own way: GameSystem.InstallUpdate.
/// </summary>
public static class ProgramUpdate
{
    private enum Way { None, Setup, Files, AppImage }

    /// <summary>The most a version's file may weigh.</summary>
    private const long Most = 600L * 1024 * 1024;
    /// <summary>The room it takes while it is done: the file, what is in it, the version before.</summary>
    private const long Room = 900L * 1024 * 1024;

    private const string Unchanged = " Nothing was changed.";

    // the player's own, in the game's folder of a portable copy: no version's file may hold one of these names
    private static readonly string[] s_players = { "Profiles", "LauncherData", "saves", "Mods", "Assets", "settings.json" };

    private static string Work => Path.Combine(ProfileStore.LauncherFolder, "update");

    private static string Launcher => Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);

    private static string LauncherName => OperatingSystem.IsWindows() ? "TriforgeLauncher.exe" : "TriforgeLauncher";

    private static readonly Lazy<(Way Way, string File)> s_copy = new(ThisCopy);

    /// <summary>The end of the name of the release's file that updates this copy ("win-x64-setup.exe"); null: this copy cannot do it by itself.</summary>
    public static string FileForThisCopy => s_copy.Value.File;

    private static (Way, string) ThisCopy()
    {
        string folder = GameInstall.Folder;
        if (folder == null || File.Exists("/.flatpak-info"))
            return default;
        folder = Path.TrimEndingDirectorySeparator(folder);
        // a player's copy only: the launcher in the game's folder, with all it needs beside it
        if (!SamePath(Launcher, Path.Combine(folder, "Launcher")) || !new[] { "coreclr.dll", "libcoreclr.so", "libcoreclr.dylib" }.Any(f => File.Exists(Path.Combine(Launcher, f))))
            return default;
        string arch = RuntimeInformation.ProcessArchitecture switch { Architecture.X64 => "x64", Architecture.X86 => "x86", Architecture.Arm64 => "arm64", _ => null };
        if (OperatingSystem.IsWindows())
            return arch is not ("x64" or "x86") || !MayWrite(folder) ? default
                : File.Exists(Path.Combine(folder, "unins000.exe")) ? (Way.Setup, $"win-{arch}-setup.exe") : (Way.Files, $"win-{arch}.zip");
        if (OperatingSystem.IsMacOS())
            return arch is not ("x64" or "arm64") || AppContents(folder) is not { } contents || folder.Contains("/AppTranslocation/") || !MayWrite(contents) ? default
                : (Way.Files, $"osx-{arch}.tar.gz");
        if (!OperatingSystem.IsLinux() || arch != "x64")
            return default;
        if (LaunchArgs.Get("APPIMAGE") is { Length: > 0 } image)
            return File.Exists(image) && MayWrite(Path.GetDirectoryName(Path.GetFullPath(image))) ? (Way.AppImage, "linux-x64.AppImage") : default;
        // (an AppImage unpacked by hand holds libraries of its own that the archive does not)
        return Directory.Exists(Path.Combine(Launcher, "gtk")) || !MayWrite(folder) ? default : (Way.Files, "linux-x64.tar.gz");
    }

    // macOS: .../Triforge.app/Contents, the folder of everything the application is made of
    private static string AppContents(string folder)
    {
        const string inside = ".app/Contents/";
        int i = folder.IndexOf(inside, StringComparison.OrdinalIgnoreCase);
        return i < 0 ? null : folder[..(i + inside.Length - 1)];
    }

    private static bool SamePath(string a, string b) =>
        string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);

    private static bool MayWrite(string folder)
    {
        try
        {
            using (new FileStream(Path.Combine(folder, $".write-{Guid.NewGuid():N}"), FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) { }
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    /// <summary>
    /// Updates Triforge to <paramref name="version"/>; <paramref name="progress"/> goes from 0 to 1. True: the new version
    /// starts, this launcher must close at once. False: the system goes on with it (Android). Throws, in words for the
    /// player, when it cannot be done: nothing changed then.
    /// </summary>
    public static bool Run(string version, Action<double> progress)
    {
        string end = GameSystem.Current.UpdateFile ?? throw new InvalidOperationException("This copy of Triforge cannot update itself." + Unchanged);
        GameInstall.StopFilming(andNoOther: true);   // (the launcher's own hidden game)
        bool closes = false;
        try
        {
            NothingOpen();
            string file = Download(version, $"Triforge-{version}-{end}", f => progress(f * 0.9));
            NothingOpen();   // (opened while it was downloading)
            closes = GameSystem.Current.InstallUpdate(file, version);
            progress(1);
            return closes;
        }
        finally
        {
            if (!closes)
                GameInstall.StopFilming();   // (films may be made again)
        }
    }

    // A moment is left to the launcher's own short runs of the game (a profile's options read, its mods installed).
    private static void NothingOpen()
    {
        for (int i = 0; Running(); i++)
        {
            if (i == 20)
                throw new InvalidOperationException("Close the game and the GD Editor first, then update.");
            System.Threading.Thread.Sleep(200);
        }
    }

    // ---- the new version's file --------------------------------------------------------------------------------------------
    private static string Download(string version, string name, Action<double> progress)
    {
        Clean();
        Directory.CreateDirectory(Work);
        if (OperatingSystem.IsWindows() && new DriveInfo(Path.GetPathRoot(Path.GetFullPath(Work))!).AvailableFreeSpace < Room)
            throw new IOException("There is not enough room on the disk: about 1 GB is needed." + Unchanged);
        string from = (LaunchArgs.Get("RELEASES") is { Length: > 0 } given ? given : Links.Releases) + $"v{version}/", file = Path.Combine(Work, name), got;
        string expected;
        try
        {
            expected = Listed(Net.Text(from + "SHA256SUMS.txt", 20, 64 * 1024), name) ?? throw new InvalidDataException("This version has no file for your system yet." + Unchanged);
            got = Net.Download(from + name, file, Most, (n, of) => progress(of > 0 ? Math.Min(1, (double)n / of) : 0));
        }
        catch (HttpRequestException) { throw new IOException("The new version could not be downloaded: try again in a moment." + Unchanged); }
        if (got != expected)
        {
            File.Delete(file);
            throw new InvalidDataException("The file received is not the right one: try again in a moment." + Unchanged);
        }
        return file;
    }

    /// <summary>A file's SHA-256 in a release's list ("hash  name" a line), lower-case; null when it is not in it.</summary>
    public static string Listed(string sums, string name)
    {
        foreach (string line in sums.Split('\n'))
        {
            string[] parts = line.Trim().Split((char[])null, 2, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 2 && parts[1].TrimStart('*') == name && parts[0].Length == 64 && parts[0].All(Uri.IsHexDigit))
                return parts[0].ToLowerInvariant();
        }
        return null;
    }

    // ---- put in place, on a computer ---------------------------------------------------------------------------------------
    /// <summary>The new version in the place of this one, then started (GameSystem.InstallUpdate of the computers).</summary>
    public static bool Install(string file, string version)
    {
        string folder = Path.TrimEndingDirectorySeparator(GameInstall.Folder);
        switch (s_copy.Value.Way)
        {
            case Way.Setup:
                // (its window shows how far it is; it closes what is still open, and starts the launcher again)
                Start("The new version could not be started: try again in a moment." + Unchanged, file, "/SILENT", "/NORESTART", "/NOCANCEL", "/CLOSEAPPLICATIONS", "/RELAUNCH=1", "/DIR=" + folder);
                return true;

            case Way.AppImage:
            {
                string image = Path.GetFullPath(LaunchArgs.Get("APPIMAGE")), beside = image + ".part";
                Runnable(file);
                Try(file, version);
                try
                {
                    File.Copy(file, beside, true);
                    Runnable(beside);
                    File.Move(beside, image, true);   // (the version running keeps its own until it closes)
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    try { File.Delete(beside); } catch (IOException) { }
                    throw new IOException("The new version could not be put in place." + Unchanged);
                }
                Start(InPlace, image, Updated);
                return true;
            }

            default:
            {
                string made = Path.Combine(Work, "new"), from = Path.Combine(made, "Triforge"), to = folder;
                Directory.CreateDirectory(made);
                if (file.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                    ZipFile.ExtractToDirectory(file, made);
                else
                {
                    using var packed = new GZipStream(File.OpenRead(file), CompressionMode.Decompress);
                    TarFile.ExtractToDirectory(packed, made, false);
                }
                if (OperatingSystem.IsMacOS())
                    (from, to) = (Path.Combine(from, "Triforge.app", "Contents"), AppContents(folder));
                string launcher = Path.GetRelativePath(to, Path.Combine(Launcher, LauncherName));
                Try(Path.Combine(from, launcher), version);
                Swap(from, to, Path.Combine(Work, "old"));
                if (OperatingSystem.IsMacOS())
                    Start(InPlace, "open", "-n", Path.GetDirectoryName(to), "--args", Updated);
                else
                    Start(InPlace, Path.Combine(to, launcher), Updated);
                return true;
            }
        }
    }

    private static string Updated => $"--UPDATED={Environment.ProcessId}";

    private static void Runnable(string file)
    {
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(file, File.GetUnixFileMode(file) | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute);
    }

    private const string InPlace = "The new version is installed, but it did not open by itself: close Triforge, then open it again.";

    private static void Start(string failed, string program, params string[] args)
    {
        var psi = new ProcessStartInfo(program) { UseShellExecute = false, WorkingDirectory = Path.IsPathRooted(program) ? Path.GetDirectoryName(program) : "/" };
        foreach (string a in args)
            psi.ArgumentList.Add(a);
        try { using var _ = Process.Start(psi); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or FileNotFoundException) { throw new IOException(failed); }
    }

    // The new launcher started once where it was unpacked, before anything is changed: it says its version and ends.
    private static void Try(string launcher, string version)
    {
        try
        {
            var psi = new ProcessStartInfo(launcher, "--VERSION") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, WorkingDirectory = Path.GetDirectoryName(launcher) };
            using var p = Process.Start(psi);
            var said = p!.StandardOutput.ReadToEndAsync();
            if (p.WaitForExit(30000) && said.Wait(2000) && said.Result.Trim() == version)
                return;
            if (!p.HasExited)
                p.Kill(true);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or IOException or AggregateException) { }
        throw new InvalidDataException("The new version does not start on this computer." + Unchanged);
    }

    /// <summary>
    /// Every file and folder of <paramref name="from"/> (the new version) put in <paramref name="to"/> (the program's
    /// folder), what had its name there put in <paramref name="old"/>; the libraries only the version before had go too.
    /// Anything else in the folder stays. Moves only, on one disk: a moment, even for the files in use (Windows lets a
    /// file in use change its place). When one fails, all go back.
    /// </summary>
    public static void Swap(string from, string to, string old)
    {
        var moved = new List<(string From, string To)>();
        var names = Directory.GetFileSystemEntries(from).Select(Path.GetFileName).ToArray();
        if (names.Any(n => s_players.Contains(n, StringComparer.OrdinalIgnoreCase)))
            throw new InvalidDataException("The new version is not one this launcher can put in place." + Unchanged);
        Directory.CreateDirectory(old);
        try
        {
            foreach (string gone in Directory.GetFiles(to, "*.dll").Select(Path.GetFileName).Except(names, StringComparer.OrdinalIgnoreCase))
                Take(Path.Combine(to, gone), Path.Combine(old, gone), moved);
            foreach (string name in names)
            {
                Take(Path.Combine(to, name), Path.Combine(old, name), moved);
                Take(Path.Combine(from, name), Path.Combine(to, name), moved);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            for (int i = moved.Count - 1; i >= 0; i--)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(moved[i].From)!);
                if (File.Exists(moved[i].To))
                    File.Move(moved[i].To, moved[i].From);
                else
                    Directory.Move(moved[i].To, moved[i].From);
            }
            throw new IOException("The new version could not be put in place: another program may be using Triforge's files." + Unchanged);
        }
    }

    // A file or a whole folder moved; file by file when the folder cannot be at once (one of its files is in use, another disk).
    private static void Take(string from, string to, List<(string, string)> moved)
    {
        if (File.Exists(from))
        {
            File.Move(from, to);
            moved.Add((from, to));
            return;
        }
        if (!Directory.Exists(from))
            return;
        if (!Directory.Exists(to))
            try
            {
                Directory.Move(from, to);
                moved.Add((from, to));
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        Directory.CreateDirectory(to);
        foreach (string e in Directory.GetFileSystemEntries(from))
            Take(e, Path.Combine(to, Path.GetFileName(e)), moved);
        try { Directory.Delete(from); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }   // (empty, in use: the new one's files go in it)
    }

    // A game, a GD Editor or a server of this very folder is open (an AppImage's keep the file they were started from).
    private static bool Running()
    {
        if (OperatingSystem.IsAndroid() || s_copy.Value.Way == Way.AppImage)
            return false;
        string folder = Path.TrimEndingDirectorySeparator(GameInstall.Folder) + Path.DirectorySeparatorChar;
        foreach (string name in new[] { "Triforge", "TriforgeEditor", "Triforge.Server" })
            foreach (var p in Process.GetProcessesByName(name))
                using (p)
                    try
                    {
                        if (p.MainModule?.FileName is { } f && f.StartsWith(folder, OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
                            return true;
                    }
                    catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException or NotSupportedException) { }
        return false;
    }

    // ---- the first start after it ------------------------------------------------------------------------------------------
    /// <summary>This launcher was started by an update (--UPDATED).</summary>
    public static bool JustDone => LaunchArgs.Get("UPDATED") != null;

    /// <summary>
    /// At every start: the launcher before, when it was updated a moment ago, is waited for (it holds the player's files
    /// until it is closed), then what the update left goes, behind the window.
    /// </summary>
    public static void AfterStart()
    {
        if (int.TryParse(LaunchArgs.Get("UPDATED"), out int pid) && pid > 0)
            try
            {
                using var before = Process.GetProcessById(pid);
                before.WaitForExit(15000);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { }   // (closed already)
        if (Directory.Exists(Work))
            System.Threading.Tasks.Task.Run(async () =>
            {
                for (int i = 0; i < 10 && !Clean(); i++)
                    await System.Threading.Tasks.Task.Delay(3000);   // (the setup closes after it started the launcher)
            });
    }

    private static bool Clean()
    {
        try
        {
            if (Directory.Exists(Work))
                Directory.Delete(Work, true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }
}
