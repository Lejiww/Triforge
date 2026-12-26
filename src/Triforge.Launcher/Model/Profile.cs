using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Triforge.Launcher.Model;

/// <summary>
/// A profile: a set of mods and its own game files and settings, in a folder of its own, Profiles\&lt;id&gt;\ of the game:
/// its Mods\ (the mods the game loads; Mods.off\ holds those turned off), saves\, settings.json, backups\, and what
/// the launcher keeps of it, profile.json (name, notes, last played). The game plays it with --profile.
/// </summary>
public sealed class Profile
{
    public const string FileName = "profile.json";

    [JsonIgnore] public string Id { get; init; }
    [JsonIgnore] public string Folder { get; init; }
    [JsonIgnore] public string InfoPath => Path.Combine(Folder, FileName);
    [JsonIgnore] public string ModsFolder => Path.Combine(Folder, "Mods");
    [JsonIgnore] public string OffFolder => Path.Combine(Folder, "Mods.off");
    [JsonIgnore] public string SavesFolder => Path.Combine(Folder, "saves");

    public string Name { get; set; }
    /// <summary>The player's own notes about it.</summary>
    public string Notes { get; set; } = "";
    public DateTime? LastPlayed { get; set; }
    /// <summary>The scene of its clips shown as its picture (null: the newest).</summary>
    public string Cover { get; set; }
    /// <summary>The ROM it plays (its SHA-1, GameData); null: the player chooses it before playing.</summary>
    public string Rom { get; set; }
    /// <summary>
    /// The mods kept at a version the player asked for by its number (mod id, version): no update is offered for
    /// them, "Update all" leaves them (the version a multiplayer server plays).
    /// </summary>
    public Dictionary<string, string> Kept { get; set; }

    /// <summary>The version a mod is kept at in this profile, or null.</summary>
    public string KeptAt(string modId) =>
        Kept?.FirstOrDefault(k => string.Equals(k.Key, modId, StringComparison.OrdinalIgnoreCase)).Value;

    /// <summary>Keeps a mod at a version (null: no longer kept), and saves.</summary>
    public void Keep(string modId, string version)
    {
        var kept = new Dictionary<string, string>(Kept ?? new(), StringComparer.OrdinalIgnoreCase);
        if (version == null) kept.Remove(modId); else kept[modId] = version;
        Kept = kept.Count == 0 ? null : kept;
        Save();
    }

    /// <summary>
    /// The controller's button that confirms in its game's menus, by its name in settings.json ("A", "B"...), where the player
    /// chose another than the game's; null: the game's. The launcher's pages follow it.
    /// </summary>
    [JsonIgnore]
    public string Confirms
    {
        get
        {
            try
            {
                using var s = JsonDocument.Parse(File.ReadAllText(Path.Combine(Folder, "settings.json")));
                return s.RootElement.TryGetProperty("controls", out var c) && c.TryGetProperty("gamepadInMenus", out var line) && line.ValueKind == JsonValueKind.String
                    && line.GetString().Split(',')[0].Trim() is { Length: > 0 } name ? name : null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException) { return null; }
        }
    }

    /// <summary>Its mods: those the game loads, then those turned off.</summary>
    [JsonIgnore]
    public IReadOnlyList<InstalledMod> Mods =>
        InstalledMod.In(ModsFolder, false).Concat(InstalledMod.In(OffFolder, true)).OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>Its three game file slots (null: empty).</summary>
    [JsonIgnore]
    public SaveFile[] Files => SaveFile.Read(SavesFolder);

    /// <summary>Game frames played on all its game files.</summary>
    [JsonIgnore]
    public long Frames => Files.Where(f => f != null && f.Frames > 0).Sum(f => f.Frames);

    public void Save()
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(InfoPath, JsonSerializer.Serialize(this, Json));
    }

    internal static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNameCaseInsensitive = true,
    };

    internal static Profile Load(string folder)
    {
        Profile p = null;
        try
        {
            string info = Path.Combine(folder, FileName);
            if (File.Exists(info))
                p = JsonSerializer.Deserialize<Profile>(File.ReadAllText(info), Json);
        }
        catch (JsonException) { }
        catch (IOException) { }
        p ??= new Profile();
        return new Profile
        {
            Id = Path.GetFileName(folder), Folder = folder,
            Name = string.IsNullOrWhiteSpace(p.Name) ? Path.GetFileName(folder) : p.Name, Notes = p.Notes ?? "",
            LastPlayed = p.LastPlayed, Cover = p.Cover, Rom = p.Rom, Kept = p.Kept,
        };
    }

    // ------------------------------------------------------------------ its mods

    /// <summary>Turns a mod off (the game no longer loads it, it stays in the profile) or on again.</summary>
    public void SetOn(InstalledMod mod, bool on)
    {
        if (mod.Off == !on)   // already so
            return;
        string to = Path.Combine(on ? ModsFolder : OffFolder, Path.GetFileName(mod.Folder));
        Directory.CreateDirectory(Path.GetDirectoryName(to));
        if (Directory.Exists(to))
            throw new IOException($"{Path.GetFileName(to)} is there already");
        // its .tfmod goes with it: left in Mods\, the game would install it again at its start
        foreach (string pkg in PackagesOf(mod.Id, on ? OffFolder : ModsFolder))
            File.Move(pkg, Path.Combine(Path.GetDirectoryName(to), Path.GetFileName(pkg)), true);
        Directory.Move(mod.Folder, to);
    }

    /// <summary>
    /// Takes a mod out of the profile: its folder and its .tfmod go to the launcher's deleted things (they can be
    /// brought back by hand).
    /// </summary>
    public void Remove(InstalledMod mod)
    {
        foreach (string pkg in PackagesOf(mod.Id, ModsFolder).Concat(PackagesOf(mod.Id, OffFolder)))
            ProfileStore.PutAway(pkg, $"{Id}-{Path.GetFileName(pkg)}");
        ProfileStore.PutAway(mod.Folder, $"{Id}-{Path.GetFileName(mod.Folder)}");
    }

    /// <summary>The .tfmod files of a mod in the profile's Mods\ (or another of its folders).</summary>
    public IEnumerable<string> PackagesOf(string modId, string folder = null)
    {
        folder ??= ModsFolder;
        if (!Directory.Exists(folder))
            yield break;
        foreach (string f in Directory.GetFiles(folder, "*.tfmod"))
        {
            string id = null;
            try { id = ModInfo.OfPackage(f).Id; }
            catch (Exception ex) when (ex is IOException or InvalidDataException or JsonException) { }
            if (string.Equals(id, modId, StringComparison.OrdinalIgnoreCase))
                yield return f;
        }
    }

    /// <summary>The lines of the profile's mods.log about that mod (its last run).</summary>
    public IReadOnlyList<string> LogOf(InstalledMod mod)
    {
        string log = Path.Combine(ModsFolder, "mods.log");
        try
        {
            if (!File.Exists(log))
                return Array.Empty<string>();
            using var s = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var r = new StreamReader(s);
            var lines = new List<string>();
            string line;
            while ((line = r.ReadLine()) != null)
                if (line.Contains($"[{mod.Id}]", StringComparison.Ordinal) || line.Contains($"'{mod.Id}'", StringComparison.Ordinal))
                    lines.Add(line);
            return lines;
        }
        catch (IOException) { return Array.Empty<string>(); }
    }
}

/// <summary>A mod installed in a profile: what its mod.json says (a mod built here and never packed: its folder's name only).</summary>
public sealed class InstalledMod
{
    public string Id { get; init; }
    public string Name { get; init; }
    public string Version { get; init; }
    public string Author { get; init; }
    /// <summary>Its short text (mod.json's description), or null.</summary>
    public string Description { get; init; }
    /// <summary>The modding API it was built for (mod.json's api), or null.</summary>
    public string Api { get; init; }
    /// <summary>The kinds of files it opens (mod.json's opens).</summary>
    public string[] Opens { get; init; } = Array.Empty<string>();
    public string Folder { get; init; }
    /// <summary>Turned off: in the profile's Mods.off\, not loaded.</summary>
    public bool Off { get; init; }
    public long Bytes { get; init; }

    /// <summary>Its icon (package\icon.png), or null.</summary>
    public string Icon => File.Exists(Path.Combine(Folder, "package", "icon.png")) ? Path.Combine(Folder, "package", "icon.png") : null;

    private sealed class Manifest
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Version { get; set; }
        public string Author { get; set; }
        public string Description { get; set; }
        public string Api { get; set; }
        public string[] Opens { get; set; }
    }

    public static IReadOnlyList<InstalledMod> In(string modsFolder, bool off)
    {
        var list = new List<InstalledMod>();
        if (!Directory.Exists(modsFolder))
            return list;
        foreach (string dir in Directory.GetDirectories(modsFolder))
        {
            string name = Path.GetFileName(dir);
            if (name.StartsWith('.'))
                continue;
            Manifest m = null;
            string json = Path.Combine(dir, "mod.json");
            try
            {
                if (File.Exists(json) && new FileInfo(json).Length <= ModInfo.MaxManifest)
                    m = JsonSerializer.Deserialize<Manifest>(File.ReadAllText(json), Profile.Json);
            }
            catch (JsonException) { }
            catch (IOException) { }
            if (m == null && !Directory.EnumerateFiles(dir, "*.dll").Any())
                continue;
            long bytes = 0;
            try { bytes = Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length); }
            catch (IOException) { }
            list.Add(new InstalledMod
            {
                Id = m?.Id ?? name, Name = m?.Name ?? name, Version = m?.Version, Author = m?.Author, Description = m?.Description, Api = m?.Api, Opens = m?.Opens ?? Array.Empty<string>(), Folder = dir, Off = off, Bytes = bytes,
            });
        }
        return list;
    }
}
