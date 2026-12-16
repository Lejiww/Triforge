using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Triforge.Launcher.Model;

/// <summary>
/// The mods of this computer: the .tfmod kept by the launcher (LauncherData\library\: a mod's last version added, and
/// the older ones the player asked for by their number) and what the profiles have. A mod goes into a profile as its .tfmod in the profile's Mods\, installed at once
/// by the game itself (--install-mods: every file checked, a mod's settings kept on an update).
/// </summary>
public static class Library
{
    public static string Folder => Path.Combine(ProfileStore.LauncherFolder, "library");

    /// <summary>
    /// The first time (no library yet): the .tfmod the profiles already have go into it, so their mods have a page and
    /// updates at once.
    /// </summary>
    public static void FirstTime()
    {
        if (Directory.Exists(Folder) || GameInstall.Folder == null)
            return;
        Directory.CreateDirectory(Folder);
        foreach (var p in ProfileStore.All)
            foreach (string dir in new[] { p.ModsFolder, p.OffFolder })
                if (Directory.Exists(dir))
                    foreach (string f in Directory.GetFiles(dir, "*.tfmod"))
                    {
                        try
                        {
                            var m = ModInfo.OfPackage(f);
                            var have = Find(m.Id);
                            if (have == null || Versions.Compare(m.Version, have.Version) > 0)
                                Add(f);
                        }
                        catch (Exception ex) when (ex is IOException or InvalidDataException or System.Text.Json.JsonException) { }
                    }
    }

    /// <summary>
    /// The mods that come with Triforge (the game's IncludedMods\: its own .tfmod, those of a release) go into the library,
    /// each version once: one taken out of the library by the player is not put back until a newer version comes
    /// (LauncherData\library\included.txt: the versions already offered). Never into a profile: the player installs them.
    /// </summary>
    public static void AddIncluded()
    {
        if (GameInstall.Folder == null)
            return;
        string dir = Path.Combine(GameInstall.Folder, "IncludedMods");
        if (!Directory.Exists(dir))
            return;
        Directory.CreateDirectory(Folder);
        string seenFile = Path.Combine(Folder, "included.txt");
        var seen = new HashSet<string>(File.Exists(seenFile) ? File.ReadAllLines(seenFile) : Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
        bool changed = false;
        foreach (string f in Directory.GetFiles(dir, "*.tfmod"))
        {
            try
            {
                var m = ModInfo.OfPackage(f);
                if (!seen.Add($"{m.Id} {m.Version}"))
                    continue;
                changed = true;
                var have = Find(m.Id);
                if (have == null || Versions.Compare(m.Version, have.Version) > 0)
                    Add(f);
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or System.Text.Json.JsonException) { }
        }
        if (changed)
            File.WriteAllLines(seenFile, seen.OrderBy(x => x, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>Every package of the library: each mod, each version kept.</summary>
    public static IReadOnlyList<ModInfo> Every()
    {
        var list = new List<ModInfo>();
        if (!Directory.Exists(Folder))
            return list;
        foreach (string f in Directory.GetFiles(Folder, "*.tfmod"))
        {
            try { list.Add(ModInfo.OfPackage(f)); }
            catch (Exception ex) when (ex is IOException or InvalidDataException or System.Text.Json.JsonException) { }
        }
        return list;
    }

    /// <summary>The library's mods, each its last version.</summary>
    public static IReadOnlyList<ModInfo> All() =>
        Every().GroupBy(m => m.Id, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(m => m.Version, Comparer<string>.Create(Versions.Compare)).First())
            .OrderBy(m => m.Name, StringComparer.CurrentCultureIgnoreCase).ToList();

    /// <summary>A mod's last version in the library, or null.</summary>
    public static ModInfo Find(string id) => All().FirstOrDefault(m => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>The versions of a mod the library keeps, newest first.</summary>
    public static IReadOnlyList<ModInfo> VersionsOf(string id) =>
        Every().Where(m => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(m => m.Version, Comparer<string>.Create(Versions.Compare)).ToList();

    /// <summary>That very version of a mod (null or empty: its last one), or null.</summary>
    public static ModInfo Find(string id, string version) =>
        string.IsNullOrEmpty(version) ? Find(id) : VersionsOf(id).FirstOrDefault(m => Versions.Same(m.Version, version));

    /// <summary>
    /// A .tfmod added to the library (its mod.json checked); the last version it had before, if another. The older
    /// versions go to the deleted things unless <paramref name="keepOthers"/> (a version asked by its number); a
    /// newer one is never taken away by an older one.
    /// </summary>
    public static (ModInfo Added, string Before) Add(string file, bool keepOthers = false)
    {
        var m = ModInfo.OfPackage(file);
        Directory.CreateDirectory(Folder);
        var had = VersionsOf(m.Id);
        string to = Path.Combine(Folder, $"{Safe(m.Id)}-{Safe(m.Version)}.tfmod");
        if (!string.Equals(Path.GetFullPath(file), Path.GetFullPath(to), StringComparison.OrdinalIgnoreCase))
            File.Copy(file, to, true);
        foreach (var old in had)
        {
            bool same = string.Equals(Path.GetFullPath(old.Source), Path.GetFullPath(to), StringComparison.OrdinalIgnoreCase);
            bool sameVersion = Versions.Same(old.Version, m.Version);
            if (!same && (sameVersion || !keepOthers && Versions.Compare(old.Version, m.Version) < 0))
                PutAway(old.Source, $"library-{Path.GetFileName(old.Source)}");
        }
        string before = had.FirstOrDefault()?.Version;
        return (ModInfo.OfPackage(to), before != null && !Versions.Same(before, m.Version) ? before : null);
    }

    /// <summary>A mod out of the library, every version of it (to the deleted things); the profiles keep theirs.</summary>
    public static void Remove(string id)
    {
        var all = VersionsOf(id);
        if (all.Count == 0)
            throw new InvalidOperationException("This mod is not in the library.");
        foreach (var m in all)
            PutAway(m.Source, $"library-{Path.GetFileName(m.Source)}");
    }

    private static void PutAway(string file, string name)
    {
        string to = Path.Combine(ProfileStore.LauncherFolder, "deleted", $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..6]}-{name}");
        Directory.CreateDirectory(Path.GetDirectoryName(to));
        File.Move(file, to);
    }

    private static string Safe(string s) => string.Concat(s.Select(c => char.IsLetterOrDigit(c) || c is '.' or '-' or '_' ? c : '_'));

    // ------------------------------------------------------------------ where a package comes from

    private static readonly Dictionary<string, (long Length, DateTime Written, string Sha)> s_hashes = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>A file's SHA-256 (lower-case hex), computed once for a file that does not change.</summary>
    public static string Sha256Of(string file)
    {
        var info = new FileInfo(file);
        lock (s_hashes)
            if (s_hashes.TryGetValue(info.FullName, out var known) && known.Length == info.Length && known.Written == info.LastWriteTimeUtc)
                return known.Sha;
        string sha = Net.Sha256(info.FullName);
        lock (s_hashes)
            s_hashes[info.FullName] = (info.Length, info.LastWriteTimeUtc, sha);
        return sha;
    }

    private static string TrustedPath => Path.Combine(ProfileStore.LauncherFolder, "trusted.txt");

    /// <summary>Whether the player already said yes to that very file (its SHA-256), added by hand.</summary>
    public static bool Accepted(string sha256)
    {
        try { return File.Exists(TrustedPath) && File.ReadAllLines(TrustedPath).Contains(sha256, StringComparer.OrdinalIgnoreCase); }
        catch (IOException) { return false; }
    }

    /// <summary>The player said yes to that very file: not asked again for it.</summary>
    public static void Accept(string sha256)
    {
        if (Accepted(sha256))
            return;
        try
        {
            Directory.CreateDirectory(ProfileStore.LauncherFolder);
            File.AppendAllLines(TrustedPath, new[] { sha256 });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>
    /// Where a package comes from, as the launcher can tell: "catalogue" (the very file the catalogue lists),
    /// "included" (it comes with Triforge), else "hand" (added by the player).
    /// </summary>
    public static string OriginOf(string file)
    {
        try
        {
            string sha = Sha256Of(file);
            if (Catalog.BySha(sha) != null)
                return "catalogue";
            string dir = GameInstall.Folder == null ? null : Path.Combine(GameInstall.Folder, "IncludedMods");
            if (dir != null && Directory.Exists(dir) && Directory.GetFiles(dir, "*.tfmod").Any(f => Sha256Of(f) == sha))
                return "included";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return "hand";
    }

    // ------------------------------------------------------------------ into a profile

    /// <summary>
    /// The library's mod put into a profile (its .tfmod in the profile's Mods\ in place of the one there before, the
    /// game installing it now; turned on when it was off). The problems, if any. When the game refuses it, the
    /// profile gets back the .tfmod it had (none: none), so a package that does not install is not left there to be
    /// refused again at every start.
    /// </summary>
    public static string InstallInto(Profile p, ModInfo m)
    {
        Directory.CreateDirectory(p.ModsFolder);
        // the mod turned off there: on again, the new version going over it
        var off = p.Mods.FirstOrDefault(x => x.Off && string.Equals(x.Id, m.Id, StringComparison.OrdinalIgnoreCase));
        if (off != null)
            p.SetOn(off, true);
        string aside = Path.Combine(ProfileStore.LauncherFolder, "downloads", $"before-{Guid.NewGuid():N}");
        var before = new List<(string At, string Kept)>();
        string put = Path.Combine(p.ModsFolder, Path.GetFileName(m.Source));
        void Back()
        {
            try
            {
                if (File.Exists(put))
                    File.Delete(put);
                foreach (var (at, kept) in before)
                    if (File.Exists(kept))
                        File.Move(kept, at, true);
                if (Directory.Exists(aside))
                    Directory.Delete(aside, true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        try
        {
            foreach (string old in p.PackagesOf(m.Id).ToList())
            {
                Directory.CreateDirectory(aside);
                string kept = Path.Combine(aside, Path.GetFileName(old));
                File.Move(old, kept, true);
                before.Add((old, kept));
            }
            File.Copy(m.Source, put, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Back();
            return $"{m.Name} could not be copied into the profile: {ex.Message}";
        }
        InstallOutcome done;
        try { done = RunInstall(p); }
        catch (InvalidOperationException ex)
        {
            Back();
            return ex.Message;
        }
        string name = Path.GetFileName(put);
        var own = done.Errors.Where(e => string.Equals(e.File, name, StringComparison.OrdinalIgnoreCase)).ToList();
        var there = p.Mods.FirstOrDefault(x => !x.Off && string.Equals(x.Id, m.Id, StringComparison.OrdinalIgnoreCase));
        bool installed = own.Count == 0 && !done.Stopped && there != null && Versions.Same(there.Version, m.Version);
        if (!installed)
        {
            Back();
            if (own.Count > 0)
                return $"{m.Name} {m.Version} could not be installed: {string.Join("; ", own.Select(e => e.Why))}";
            return $"{m.Name} {m.Version} could not be installed: the game stopped before it was done. The profile keeps what it had.";
        }
        try
        {
            if (Directory.Exists(aside))
                Directory.Delete(aside, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        // (another package of the profile the game refuses: said, this one is in)
        var others = done.Errors.Where(e => !string.Equals(e.File, name, StringComparison.OrdinalIgnoreCase)).ToList();
        return others.Count == 0 ? null : string.Join("\n", others.Select(e => $"{e.File}: {e.Why}"));
    }

    /// <summary>What the game's --install-mods did: the packages it refused and why; stopped: it did not end as it should.</summary>
    public sealed record InstallOutcome(List<(string File, string Why)> Errors, bool Stopped);

    /// <summary>
    /// What the game's --install-mods said, read: a line "ERROR file: why" a package refused. It ends with 0 (all
    /// went in) or 1 (some refused, each said); anything else, or 1 with no package named, is the game stopping
    /// before the end (a crash).
    /// </summary>
    public static InstallOutcome Outcome(int exitCode, string output)
    {
        var errors = new List<(string, string)>();
        foreach (string line in (output ?? "").Split('\n').Select(l => l.Trim()))
        {
            if (!line.StartsWith("ERROR ", StringComparison.Ordinal))
                continue;
            string rest = line[6..];
            int at = rest.IndexOf(".tfmod: ", StringComparison.OrdinalIgnoreCase);
            errors.Add(at < 0 ? ("", rest) : (rest[..(at + 6)], rest[(at + 8)..]));
        }
        return new InstallOutcome(errors, exitCode != 0 && !(exitCode == 1 && errors.Count > 0));
    }

    /// <summary>The game installs the profile's .tfmod now (no window); its problems, or null.</summary>
    public static string InstallNow(Profile p)
    {
        var done = RunInstall(p);
        if (done.Stopped)
            return "The mods could not be installed: the game stopped before it was done.";
        return done.Errors.Count == 0 ? null : string.Join("\n", done.Errors.Select(e => e.File.Length > 0 ? $"{e.File}: {e.Why}" : e.Why));
    }

    private static InstallOutcome RunInstall(Profile p)
    {
        if (GameInstall.Folder == null)
            throw new InvalidOperationException("The game was not found beside the launcher.");
        var psi = new ProcessStartInfo(Path.Combine(GameInstall.Folder, GameInstall.ExeName))
        {
            WorkingDirectory = GameInstall.Folder, UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true,
        };
        psi.ArgumentList.Add("--profile");
        psi.ArgumentList.Add(p.Folder);
        psi.ArgumentList.Add("--install-mods");
        using var game = Process.Start(psi) ?? throw new InvalidOperationException("The game could not start.");
        // (both read at once: one left unread would fill and hold the game)
        var errorText = game.StandardError.ReadToEndAsync();
        var outputText = game.StandardOutput.ReadToEndAsync();
        if (!game.WaitForExit(60000))
        {
            try { game.Kill(true); } catch (InvalidOperationException) { }
            Log(p, -1, "", "no end after 60 seconds");
            throw new InvalidOperationException("The game did not finish installing the mods.");
        }
        game.WaitForExit();
        string output = outputText.Result, errors = errorText.Result;
        var done = Outcome(game.ExitCode, output);
        if (done.Stopped || done.Errors.Count > 0)
            Log(p, game.ExitCode, output, errors);
        return done;
    }

    // What went wrong with an install, kept in LauncherData\install.log (the player is told in plain words).
    private static void Log(Profile p, int exitCode, string output, string errors)
    {
        try
        {
            Directory.CreateDirectory(ProfileStore.LauncherFolder);
            string path = Path.Combine(ProfileStore.LauncherFolder, "install.log");
            if (File.Exists(path) && new FileInfo(path).Length > 1024 * 1024)
                File.Delete(path);
            File.AppendAllText(path, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} profile {p.Id}: the game ended with {exitCode}{Environment.NewLine}{output.Trim()}{Environment.NewLine}{errors.Trim()}{Environment.NewLine}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>The mods the given one needs that a profile does not have (on) in a version good enough: id, least version.</summary>
    public static List<(string Id, Version Min)> Missing(Profile p, ModInfo m)
    {
        var have = p.Mods.Where(x => !x.Off).ToList();
        return m.Needs().Where(n => !have.Any(h => string.Equals(h.Id, n.Id, StringComparison.OrdinalIgnoreCase)
                                                  && (n.Min == null || Versions.Parse(h.Version) is { } v && v >= n.Min))).ToList();
    }
}
