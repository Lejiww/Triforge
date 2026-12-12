using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Triforge.Launcher.Model;

/// <summary>
/// The mods of this computer: the .tfmod kept by the launcher (LauncherData\library\, one per mod: its last version
/// added) and what the profiles have. A mod goes into a profile as its .tfmod in the profile's Mods\, installed at once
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

    /// <summary>The library's mods, each its last version.</summary>
    public static IReadOnlyList<ModInfo> All()
    {
        var list = new List<ModInfo>();
        if (!Directory.Exists(Folder))
            return list;
        foreach (string f in Directory.GetFiles(Folder, "*.tfmod"))
        {
            try { list.Add(ModInfo.OfPackage(f)); }
            catch (Exception ex) when (ex is IOException or InvalidDataException or System.Text.Json.JsonException) { }
        }
        return list.GroupBy(m => m.Id, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderByDescending(m => m.Version, Comparer<string>.Create(Versions.Compare)).First())
            .OrderBy(m => m.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    public static ModInfo Find(string id) => All().FirstOrDefault(m => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// A .tfmod added to the library (its mod.json checked); the version it had before, if any (another version of
    /// the same mod goes to the deleted things).
    /// </summary>
    public static (ModInfo Added, string Before) Add(string file)
    {
        var m = ModInfo.OfPackage(file);
        Directory.CreateDirectory(Folder);
        var old = Find(m.Id);
        string to = Path.Combine(Folder, $"{Safe(m.Id)}-{Safe(m.Version)}.tfmod");
        if (!string.Equals(Path.GetFullPath(file), Path.GetFullPath(to), StringComparison.OrdinalIgnoreCase))
            File.Copy(file, to, true);
        if (old != null && !string.Equals(Path.GetFullPath(old.Source), Path.GetFullPath(to), StringComparison.OrdinalIgnoreCase))
            PutAway(old.Source, $"library-{Path.GetFileName(old.Source)}");
        return (ModInfo.OfPackage(to), old?.Version);
    }

    /// <summary>A mod out of the library (to the deleted things); the profiles keep theirs.</summary>
    public static void Remove(string id)
    {
        var m = Find(id) ?? throw new InvalidOperationException("This mod is not in the library.");
        PutAway(m.Source, $"library-{Path.GetFileName(m.Source)}");
    }

    private static void PutAway(string file, string name)
    {
        string to = Path.Combine(ProfileStore.LauncherFolder, "deleted", $"{DateTime.Now:yyyyMMdd-HHmmss}-{name}");
        Directory.CreateDirectory(Path.GetDirectoryName(to));
        File.Move(file, to);
    }

    private static string Safe(string s) => string.Concat(s.Select(c => char.IsLetterOrDigit(c) || c is '.' or '-' or '_' ? c : '_'));

    // ------------------------------------------------------------------ into a profile

    /// <summary>
    /// The library's mod put into a profile (its .tfmod in the profile's Mods\, the one there before taken away,
    /// the game installing it now; turned on when it was off). The problems, if any.
    /// </summary>
    public static string InstallInto(Profile p, ModInfo m)
    {
        Directory.CreateDirectory(p.ModsFolder);
        // the mod turned off there: on again, the new version going over it
        var off = p.Mods.FirstOrDefault(x => x.Off && string.Equals(x.Id, m.Id, StringComparison.OrdinalIgnoreCase));
        if (off != null)
            p.SetOn(off, true);
        foreach (string old in p.PackagesOf(m.Id))
            File.Delete(old);
        File.Copy(m.Source, Path.Combine(p.ModsFolder, Path.GetFileName(m.Source)), true);
        return InstallNow(p);
    }

    /// <summary>The game installs the profile's .tfmod now (no window); its problems, or null.</summary>
    public static string InstallNow(Profile p)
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
        string output = game.StandardOutput.ReadToEnd();
        game.StandardError.ReadToEnd();
        if (!game.WaitForExit(60000))
        {
            try { game.Kill(); } catch (InvalidOperationException) { }
            throw new InvalidOperationException("The game did not finish installing.");
        }
        var errors = output.Split('\n').Select(l => l.Trim()).Where(l => l.StartsWith("ERROR ", StringComparison.Ordinal)).Select(l => l[6..]).ToList();
        return errors.Count == 0 ? null : string.Join("\n", errors);
    }

    /// <summary>The mods the given one needs that a profile does not have (on) in a version good enough: id, least version.</summary>
    public static List<(string Id, Version Min)> Missing(Profile p, ModInfo m)
    {
        var have = p.Mods.Where(x => !x.Off).ToList();
        return m.Needs().Where(n => !have.Any(h => string.Equals(h.Id, n.Id, StringComparison.OrdinalIgnoreCase)
                                                  && (n.Min == null || Versions.Parse(h.Version) is { } v && v >= n.Min))).ToList();
    }
}
