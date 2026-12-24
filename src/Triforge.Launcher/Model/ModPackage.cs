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
    /// <summary>The kinds of files it opens (".aplttp"): a file opened with Triforge goes to a profile that has it.</summary>
    public string[] Opens { get; set; } = Array.Empty<string>();
    public string License { get; set; }
    public string Changes { get; set; }
    public Dictionary<string, string> Files { get; set; } = new();

    /// <summary>Where it was read: a .tfmod file, or an installed mod's folder.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public string Source { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public bool IsPackage { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public long Bytes { get; set; }

    /// <summary>The most a package's mod.json may weigh, and one of its pictures.</summary>
    public const long MaxManifest = 1024 * 1024, MaxPicture = 8L * 1024 * 1024;

    /// <summary>A .tfmod's mod.json; throws when it is no Triforge mod.</summary>
    public static ModInfo OfPackage(string file)
    {
        using var zip = ZipFile.OpenRead(file);
        var e = zip.GetEntry("mod.json") ?? throw new InvalidDataException("this is not a Triforge mod (no mod.json in it)");
        ModInfo m;
        try { m = JsonSerializer.Deserialize<ModInfo>(ReadEntry(e, MaxManifest), Profile.Json) ?? throw new InvalidDataException("its mod.json is empty"); }
        catch (JsonException) { throw new InvalidDataException("its mod.json cannot be read"); }
        if (string.IsNullOrWhiteSpace(m.Id) || string.IsNullOrWhiteSpace(m.Version))
            throw new InvalidDataException("its mod.json gives no id or no version");
        m.Name ??= m.Id;
        m.Source = file;
        m.IsPackage = true;
        m.Bytes = new FileInfo(file).Length;
        return m;
    }

    /// <summary>
    /// A zip entry's bytes, never more than <paramref name="max"/> (what the zip says of its size is not trusted: the
    /// bytes are counted as they come).
    /// </summary>
    public static byte[] ReadEntry(ZipArchiveEntry e, long max)
    {
        if (e.Length > max)
            throw new InvalidDataException($"{e.FullName} is too big");
        using var s = e.Open();
        using var mem = new MemoryStream();
        byte[] buffer = new byte[81920];
        int n;
        while ((n = s.Read(buffer, 0, buffer.Length)) > 0)
        {
            if (mem.Length + n > max)
                throw new InvalidDataException($"{e.FullName} is too big");
            mem.Write(buffer, 0, n);
        }
        return mem.ToArray();
    }

    /// <summary>An installed mod's mod.json (null: a mod built here, no mod.json).</summary>
    public static ModInfo OfFolder(string folder)
    {
        string json = Path.Combine(folder, "mod.json");
        try
        {
            if (!File.Exists(json) || new FileInfo(json).Length > MaxManifest)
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

    private static readonly string[] s_pictureExtensions = { ".png", ".jpg", ".jpeg", ".webp", ".gif" };

    /// <summary>
    /// One of its pictures (its path in mod.json) as a data: address, or null. Only a picture (by its name and by its
    /// first bytes) inside the package or the mod's own folder, never more than <see cref="MaxPicture"/>: mod.json is
    /// written by the mod's author, and must not make the launcher read another file of this computer.
    /// </summary>
    public string Picture(string path)
    {
        if (string.IsNullOrEmpty(path) || path.Contains("..") || path.Contains(':') || Path.IsPathRooted(path) || path.StartsWith('/') || path.StartsWith('\\')
            || Array.IndexOf(s_pictureExtensions, Path.GetExtension(path).ToLowerInvariant()) < 0)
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
                bytes = ReadEntry(e, MaxPicture);
            }
            else
            {
                string root = Path.GetFullPath(Source) + Path.DirectorySeparatorChar;
                string f = Path.GetFullPath(Path.Combine(Source, path.Replace('/', Path.DirectorySeparatorChar)));
                if (!f.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(f) || new FileInfo(f).Length > MaxPicture)
                    return null;
                bytes = File.ReadAllBytes(f);
            }
            return Net.PictureData(bytes);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return null; }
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

    public static bool Same(string a, string b) => Compare(a, b) == 0;
}

/// <summary>
/// The game's modding API ("14.2") and whether a mod made for an API loads in it. Read from the version of
/// Triforge.Api.dll beside the game (its file, never loaded: the launcher does not reference the engine).
/// </summary>
public static class GameApi
{
    private static string s_for;
    private static Version s_version;

    /// <summary>The game's modding API version, or null when it is not known (no game, a library that does not say it).</summary>
    public static Version Version
    {
        get
        {
            string folder = GameInstall.Folder;
            if (s_for == folder)
                return s_version;
            s_for = folder;
            s_version = null;
            try
            {
                if (folder != null && GameSystem.Current.ApiVersion(folder) is { } v)
                    s_version = Known(v);
            }
            catch (Exception ex) when (ex is IOException or BadImageFormatException or UnauthorizedAccessException or System.Security.SecurityException) { }
            return s_version;
        }
    }

    /// <summary>A library's version as an API version; null for 0.x and 1.x (a library that was never given the API's version).</summary>
    public static Version Known(Version v) => v == null || v.Major <= 1 ? null : new Version(v.Major, Math.Max(v.Minor, 0));

    /// <summary>
    /// Whether a mod made for the API <paramref name="mod"/> loads in a game of the API <paramref name="game"/>: the
    /// same major version, and a minor version the game has. Null: not known (one of them is not said).
    /// </summary>
    public static bool? Loads(string mod, Version game)
    {
        if (game == null || Versions.Parse(mod) is not { } m)
            return null;
        return m.Major == game.Major && m.Minor <= game.Minor;
    }

    /// <summary>The same, for the game beside the launcher.</summary>
    public static bool? Loads(string mod) => Loads(mod, Version);
}
