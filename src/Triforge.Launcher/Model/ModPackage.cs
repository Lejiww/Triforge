using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;

namespace Triforge.Launcher.Model;

/// <summary>
/// What a mod says of itself, its mod.json: in a .tfmod (a zip, its pictures beside) or in an installed mod's folder
/// (its pictures in package\). Only read here: installing is the game's (its --install-mods checks every file).
/// </summary>
public sealed class ModInfo
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Version { get; set; }
    public string Author { get; set; }
    public string Description { get; set; }
    public string Website { get; set; }
    public string Api { get; set; }
    public string[] Dependencies { get; set; } = Array.Empty<string>();
    public string Icon { get; set; }
    public string Banner { get; set; }
    public string[] Screenshots { get; set; } = Array.Empty<string>();
    public string[] Tags { get; set; } = Array.Empty<string>();
    public string License { get; set; }
    public string Changes { get; set; }
    public Dictionary<string, string> Files { get; set; } = new();

    /// <summary>Where it was read: a .tfmod file, or an installed mod's folder.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public string Source { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public bool IsPackage { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public long Bytes { get; set; }

    /// <summary>A .tfmod's mod.json; throws when it is no Triforge mod.</summary>
    public static ModInfo OfPackage(string file)
    {
        using var zip = ZipFile.OpenRead(file);
        var e = zip.GetEntry("mod.json") ?? throw new InvalidDataException("this is not a Triforge mod (no mod.json in it)");
        ModInfo m;
        using (var s = e.Open())
            m = JsonSerializer.Deserialize<ModInfo>(s, Profile.Json) ?? throw new InvalidDataException("its mod.json is empty");
        if (string.IsNullOrWhiteSpace(m.Id) || string.IsNullOrWhiteSpace(m.Version))
            throw new InvalidDataException("its mod.json gives no id or no version");
        m.Name ??= m.Id;
        m.Source = file;
        m.IsPackage = true;
        m.Bytes = new FileInfo(file).Length;
        return m;
    }

    /// <summary>An installed mod's mod.json (null: a mod built here, no mod.json).</summary>
    public static ModInfo OfFolder(string folder)
    {
        string json = Path.Combine(folder, "mod.json");
        try
        {
            if (!File.Exists(json))
                return null;
            var m = JsonSerializer.Deserialize<ModInfo>(File.ReadAllText(json), Profile.Json);
            if (m == null)
                return null;
            m.Name ??= m.Id;
            m.Source = folder;
            return m;
        }
        catch (JsonException) { return null; }
        catch (IOException) { return null; }
    }

    /// <summary>One of its pictures (its path in mod.json) as a data: address, or null.</summary>
    public string Picture(string path)
    {
        if (string.IsNullOrEmpty(path) || path.Contains(".."))
            return null;
        try
        {
            byte[] bytes;
            if (IsPackage)
            {
                using var zip = ZipFile.OpenRead(Source);
                var e = zip.GetEntry(path);
                if (e == null)
                    return null;
                using var s = e.Open();
                using var mem = new MemoryStream();
                s.CopyTo(mem);
                bytes = mem.ToArray();
            }
            else
            {
                string f = Path.Combine(Source, path.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(f))
                    return null;
                bytes = File.ReadAllBytes(f);
            }
            string type = Path.GetExtension(path).ToLowerInvariant() switch { ".jpg" or ".jpeg" => "image/jpeg", ".webp" => "image/webp", ".gif" => "image/gif", _ => "image/png" };
            return $"data:{type};base64,{Convert.ToBase64String(bytes)}";
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>The ids it needs and the least version of each ("ExtendedPlus>=1.2", or "ExtendedPlus").</summary>
    public IEnumerable<(string Id, Version Min)> Needs() =>
        (Dependencies ?? Array.Empty<string>()).Where(d => !string.IsNullOrWhiteSpace(d)).Select(d =>
        {
            int at = d.IndexOf(">=", StringComparison.Ordinal);
            return at < 0 ? (d.Trim(), (Version)null) : (d[..at].Trim(), Versions.Parse(d[(at + 2)..]));
        });
}

/// <summary>Versions as the game compares them: numbers ("1.2" is "1.2.0"); text that is no version, as it is.</summary>
public static class Versions
{
    public static Version Parse(string v) =>
        Version.TryParse(v?.Trim(), out var x) ? new Version(x.Major, Math.Max(x.Minor, 0), Math.Max(x.Build, 0)) : null;

    /// <summary>Less than 0: a is older; 0: the same; more: newer.</summary>
    public static int Compare(string a, string b)
    {
        var va = Parse(a);
        var vb = Parse(b);
        if (va != null && vb != null)
            return va.CompareTo(vb);
        return string.Compare(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
