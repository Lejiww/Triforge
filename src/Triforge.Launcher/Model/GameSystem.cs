using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Triforge.Launcher.Model;

/// <summary>A game the launcher started: running or over.</summary>
public interface IGameRun
{
    bool HasExited { get; }

    /// <summary>Once it is over, what it ended with; null: not known on this system.</summary>
    int? ExitCode => null;

    /// <summary>Calls that once the game is over (at once when it is already).</summary>
    void WhenOver(Action then);

    /// <summary>Its window in front, where the system lets a program do that.</summary>
    void Show() { }
}

/// <summary>
/// What the launcher asks of the system it runs on: the game's program (started to play, or with no window for a piece
/// of work: --settings-export, --install-mods...), and the system's own programs (a folder, a web page, a text shown).
/// This one is the computers' (Windows, macOS, Linux): the game is a program beside the launcher. Another system's
/// launcher (src/Triforge.Android) gives its own at its start.
/// </summary>
public class GameSystem
{
    public static GameSystem Current { get; set; } = new();

    /// <summary>The system's name for the page, whose words follow it: windows, macos, linux, flatpak (or another launcher's: android).</summary>
    public virtual string Name => OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "macos" : File.Exists("/.flatpak-info") ? "flatpak" : "linux";

    /// <summary>
    /// A Steam Deck, or another machine on SteamOS: with the launcher's window still there, even hidden, the controller can stay the
    /// desktop's (its buttons typing Escape and Enter) while the game is played.
    /// </summary>
    public virtual bool IsSteamDeck => LaunchArgs.Get("TF_DECK") != null || OperatingSystem.IsLinux()
        && OnSteamOS(TextOf(File.Exists("/.flatpak-info") ? "/run/host/os-release" : "/etc/os-release"), TextOf("/sys/devices/virtual/dmi/id/product_name"));

    /// <summary>What a system says of itself (its os-release file) and of its machine is SteamOS's, or a Steam Deck's with another Linux.</summary>
    internal static bool OnSteamOS(string osRelease, string machine) =>
        osRelease.Split('\n').Any(l => l.Trim().Replace("\"", "") == "ID=steamos") || machine.Trim() is "Jupiter" or "Galileo";

    private static string TextOf(string file)
    {
        try { return File.ReadAllText(file); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return ""; }
    }

    /// <summary>The game is in that folder.</summary>
    public virtual bool HasGame(string folder) => File.Exists(Path.Combine(folder, GameInstall.ExeName));

    /// <summary>The game's modding API version, or null when it is not known.</summary>
    public virtual Version ApiVersion(string folder)
    {
        string dll = Path.Combine(folder, "Triforge.Api.dll");
        return File.Exists(dll) ? System.Reflection.AssemblyName.GetAssemblyName(dll).Version : null;
    }

    /// <summary>
    /// The game does a piece of work with no window: its exit code and what it wrote; null when it did not end within
    /// <paramref name="milliseconds"/> (it was stopped).
    /// </summary>
    public virtual (int Exit, string Output, string Errors)? Run(IReadOnlyList<string> args, int milliseconds)
    {
        var psi = Program(args);
        psi.CreateNoWindow = psi.RedirectStandardOutput = psi.RedirectStandardError = true;
        using var game = Process.Start(psi) ?? throw new InvalidOperationException("The game could not start.");
        // (both read at once: one left unread would fill and hold the game)
        Task<string> errors = game.StandardError.ReadToEndAsync(), output = game.StandardOutput.ReadToEndAsync();
        if (!game.WaitForExit(milliseconds))
        {
            try { game.Kill(true); } catch (InvalidOperationException) { }
            return null;
        }
        game.WaitForExit();
        return (game.ExitCode, output.Result, errors.Result);
    }

    /// <summary>The game started to play.</summary>
    public virtual IGameRun Play(IReadOnlyList<string> args) => new ProcessRun(Process.Start(Program(args)));

    /// <summary>The title screen of a new game data can be filmed (the game run hidden: GameInstall.FilmTitle).</summary>
    public virtual bool FilmsTitles => true;

    /// <summary>The end of the name of the release's file that brings this copy up to date; null: it cannot update itself (ProgramUpdate).</summary>
    public virtual string UpdateFile => ProgramUpdate.FileForThisCopy;

    /// <summary>A newer version's file, downloaded and checked, put in place. True: it starts, this launcher closes.</summary>
    public virtual bool InstallUpdate(string file, string version) => ProgramUpdate.Install(file, version);

    /// <summary>A folder shown in the system's file manager.</summary>
    public virtual void OpenFolder(string folder)
    {
        var psi = OperatingSystem.IsWindows() ? new ProcessStartInfo("explorer.exe", $"\"{folder}\"")
            : OperatingSystem.IsMacOS() ? new ProcessStartInfo("open", $"\"{folder}\"")
            : new ProcessStartInfo("xdg-open", $"\"{folder}\"");
        psi.UseShellExecute = false;
        try { Process.Start(psi); }
        catch (Exception) { }
    }

    /// <summary>A web address opened in the system's browser.</summary>
    public virtual void OpenWeb(string address) => Process.Start(new ProcessStartInfo(address) { UseShellExecute = true });

    private static ProcessStartInfo Program(IReadOnlyList<string> args)
    {
        var psi = new ProcessStartInfo(Path.Combine(GameInstall.Folder, GameInstall.ExeName)) { WorkingDirectory = GameInstall.Folder, UseShellExecute = false };
        foreach (string a in args)
            psi.ArgumentList.Add(a);
        return psi;
    }

    private sealed class ProcessRun(Process process) : IGameRun
    {
        public bool HasExited => process.HasExited;

        public int? ExitCode
        {
            get { try { return process.HasExited ? process.ExitCode : null; } catch (InvalidOperationException) { return null; } }
        }

        public void WhenOver(Action then)
        {
            process.Exited += (_, _) => then();
            process.EnableRaisingEvents = true;   // (after: a game over already is told at once)
        }

        public void Show()
        {
            if (OperatingSystem.IsWindows())
                WindowsFront.Show(process);
        }
    }
}
