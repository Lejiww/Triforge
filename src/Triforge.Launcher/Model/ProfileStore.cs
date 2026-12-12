using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace Triforge.Launcher.Model;

/// <summary>
/// Every profile: the game's Profiles\&lt;id&gt;\ folders (the debug profile, a mod maker's, is left out). The launcher's
/// own files are in the game's LauncherData\: launcher.json (the profile chosen last) and deleted\ (what was removed,
/// kept there, never lost by a click).
/// </summary>
public static class ProfileStore
{
    private sealed class State
    {
        public string Selected { get; set; }
    }

    private static string Root => GameInstall.Folder ?? AppContext.BaseDirectory;
    public static string LauncherFolder => Path.Combine(Root, "LauncherData");   // (never "launcher": the program's Launcher folder, on Windows)
    private static string StatePath => Path.Combine(LauncherFolder, "launcher.json");
    public static string ProfilesFolder => Path.Combine(Root, "Profiles");

    /// <summary>The debug profile's folder name (the game's GameFolders.DebugProfileName).</summary>
    public const string DebugName = "Debug";

    public static IReadOnlyList<Profile> All { get; private set; } = Array.Empty<Profile>();

    public static Profile Selected { get; private set; }

    public static Profile Find(string id) => All.FirstOrDefault(p => p.Id == id);

    public static void Load()
    {
        // the very first start only: the player who deletes every profile keeps none
        if (GameInstall.Folder != null && !Folders().Any() && !File.Exists(StatePath))
            FirstProfile(importOld: true);
        All = Folders().Select(Profile.Load).OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        string selected = null;
        try
        {
            if (File.Exists(StatePath))
                selected = JsonSerializer.Deserialize<State>(File.ReadAllText(StatePath), Profile.Json)?.Selected;
        }
        catch (JsonException) { }
        catch (IOException) { }
        Selected = Find(selected) ?? All.FirstOrDefault();
    }

    private static IEnumerable<string> Folders() =>
        Directory.Exists(ProfilesFolder)
            ? Directory.GetDirectories(ProfilesFolder).Where(d => !string.Equals(Path.GetFileName(d), DebugName, StringComparison.OrdinalIgnoreCase)
                                                                && !Path.GetFileName(d).StartsWith('.'))
            : Enumerable.Empty<string>();

    // The very first start: one profile, "My game", with what the game's folder held before profiles (its saves\, Mods\
    // and settings.json, copied: the originals stay where they were).
    private static void FirstProfile(bool importOld)
    {
        var p = Create("My game");
        Select(p);
        if (!importOld)
            return;
        string game = GameInstall.Folder;
        CopyFolder(Path.Combine(game, "saves"), p.SavesFolder, skip: d => Path.GetFileName(d) == "ref");
        CopyFolder(Path.Combine(game, "Mods"), p.ModsFolder);
        if (File.Exists(Path.Combine(game, "settings.json")))
            File.Copy(Path.Combine(game, "settings.json"), Path.Combine(p.Folder, "settings.json"), true);
    }

    public static void Select(Profile p)
    {
        Selected = p;
        try
        {
            Directory.CreateDirectory(LauncherFolder);
            File.WriteAllText(StatePath, JsonSerializer.Serialize(new State { Selected = p?.Id }, Profile.Json));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    /// <summary>Reads the profiles again (after a change of folders), keeping the one chosen.</summary>
    public static void Reload()
    {
        string id = Selected?.Id;
        Load();
        Selected = Find(id) ?? Selected;
    }

    // ------------------------------------------------------------------ making, copying, removing

    /// <summary>A new empty profile (its folder named from its name).</summary>
    public static Profile Create(string name)
    {
        string folder = Path.Combine(ProfilesFolder, FreeId(name));
        Directory.CreateDirectory(Path.Combine(folder, "Mods"));
        Directory.CreateDirectory(Path.Combine(folder, "saves"));
        var p = new Profile { Id = Path.GetFileName(folder), Folder = folder, Name = name.Trim() };
        p.Save();
        return p;
    }

    /// <summary>A copy of a profile: its mods, game files, settings and notes.</summary>
    public static Profile Duplicate(Profile from)
    {
        string name = FreeName(from.Name + " (copy)");
        string folder = Path.Combine(ProfilesFolder, FreeId(name));
        CopyFolder(from.Folder, folder, skip: d => Path.GetFileName(d) == "backups");
        var p = Profile.Load(folder);
        p.Name = name;
        p.LastPlayed = null;
        p.Save();
        return Profile.Load(folder);
    }

    /// <summary>Deletes a profile: its folder goes to the launcher's deleted things.</summary>
    public static void Delete(Profile p) => PutAway(p.Folder, "profile-" + p.Id);

    /// <summary>Moves a folder to LauncherData\deleted\ (named with the time), out of the game's way.</summary>
    public static void PutAway(string path, string name)
    {
        string to = Path.Combine(LauncherFolder, "deleted", $"{DateTime.Now:yyyyMMdd-HHmmss}-{name}");
        Directory.CreateDirectory(Path.GetDirectoryName(to));
        if (File.Exists(path))
            File.Move(path, to);
        else
            Directory.Move(path, to);
    }

    /// <summary>A profile to share: one .zip with its mods, settings and notes (no game file, no backup).</summary>
    public static void Export(Profile p, Stream to)
    {
        using var zip = new ZipArchive(to, ZipArchiveMode.Create, true);
        foreach (string f in Directory.EnumerateFiles(p.Folder, "*", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(p.Folder, f).Replace('\\', '/');
            if (rel.StartsWith("saves/", StringComparison.Ordinal) || rel.StartsWith("backups/", StringComparison.Ordinal) || rel == "Mods/mods.log")
                continue;
            zip.CreateEntryFromFile(f, rel);
        }
    }

    /// <summary>A profile shared as a .zip (Export) made a profile here; the reason it cannot, as an exception.</summary>
    public static Profile Import(Stream from)
    {
        using var zip = new ZipArchive(from, ZipArchiveMode.Read);
        var info = zip.GetEntry(Profile.FileName) ?? throw new InvalidDataException("this file is not a Triforge profile (no profile.json in it)");
        Profile shared;
        using (var s = info.Open())
            shared = JsonSerializer.Deserialize<Profile>(s, Profile.Json) ?? new Profile();
        string name = FreeName(string.IsNullOrWhiteSpace(shared.Name) ? "Shared profile" : shared.Name);
        string folder = Path.Combine(ProfilesFolder, FreeId(name));
        string root = Path.GetFullPath(folder) + Path.DirectorySeparatorChar;
        foreach (var e in zip.Entries.Where(e => !e.FullName.EndsWith('/')))
        {
            string to = Path.GetFullPath(Path.Combine(folder, e.FullName));
            if (!to.StartsWith(root, StringComparison.Ordinal))
                throw new InvalidDataException($"a file outside the profile: {e.FullName}");
            Directory.CreateDirectory(Path.GetDirectoryName(to));
            e.ExtractToFile(to, true);
        }
        Directory.CreateDirectory(Path.Combine(folder, "saves"));
        var p = Profile.Load(folder);
        p.Name = name;
        p.LastPlayed = null;
        p.Save();
        return Profile.Load(folder);
    }

    public static string FreeName(string name)
    {
        string n = name.Trim();
        for (int i = 2; All.Any(p => string.Equals(p.Name, n, StringComparison.CurrentCultureIgnoreCase)); i++)
            n = $"{name.Trim()} {i}";
        return n;
    }

    // A folder name from a profile's name: letters, digits and dashes, not taken yet, never the debug profile's.
    private static string FreeId(string name)
    {
        var sb = new StringBuilder();
        foreach (char c in name.Trim().ToLowerInvariant())
            sb.Append(char.IsLetterOrDigit(c) && c < 128 ? c : '-');
        string id = string.Join("-", sb.ToString().Split('-', StringSplitOptions.RemoveEmptyEntries));
        if (id.Length == 0)
            id = "profile";
        if (id.Length > 40)
            id = id[..40];
        string free = id;
        for (int i = 2; Directory.Exists(Path.Combine(ProfilesFolder, free)) || string.Equals(free, DebugName, StringComparison.OrdinalIgnoreCase); i++)
            free = $"{id}-{i}";
        return free;
    }

    internal static void CopyFolder(string from, string to, Func<string, bool> skip = null)
    {
        if (!Directory.Exists(from))
            return;
        Directory.CreateDirectory(to);
        foreach (string f in Directory.GetFiles(from))
            File.Copy(f, Path.Combine(to, Path.GetFileName(f)), true);
        foreach (string d in Directory.GetDirectories(from))
            if (skip == null || !skip(d))
                CopyFolder(d, Path.Combine(to, Path.GetFileName(d)), skip);
    }
}
