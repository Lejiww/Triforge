using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Triforge.Launcher.Model;

/// <summary>One published version of a catalogue's mod: where its .tfmod is and what it must be.</summary>
public sealed class CatalogVersion
{
    public string Version { get; set; }
    /// <summary>The modding API it was built for ("14.0").</summary>
    public string Api { get; set; }
    public string[] Dependencies { get; set; } = Array.Empty<string>();
    public string Url { get; set; }
    /// <summary>The SHA-256 of its .tfmod, lower-case hex: a file that has another one is refused.</summary>
    public string Sha256 { get; set; }
    public long Size { get; set; }
    public string Date { get; set; }
    public string Changes { get; set; }

    /// <summary>The ids it needs and the least version of each.</summary>
    public IEnumerable<(string Id, Version Min)> Needs() => new ModInfo { Dependencies = Dependencies }.Needs();
}

/// <summary>A mod of the catalogue: what its author says of it and every version published (none is ever replaced).</summary>
public sealed class CatalogMod
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Author { get; set; }
    public string Description { get; set; }
    public string Website { get; set; }
    public string Repository { get; set; }
    public string License { get; set; }
    public string[] Tags { get; set; } = Array.Empty<string>();
    public string Icon { get; set; }
    public string Banner { get; set; }
    public string[] Screenshots { get; set; } = Array.Empty<string>();
    public List<CatalogVersion> Versions { get; set; } = new();

    public CatalogVersion Find(string version) => Versions.FirstOrDefault(v => Model.Versions.Same(v.Version, version));

    /// <summary>Its newest version; with <paramref name="loadable"/>, the newest this game loads (or may load: its API not known).</summary>
    public CatalogVersion Latest(bool loadable = false) =>
        Versions.Where(v => !loadable || GameApi.Loads(v.Api) != false)
            .OrderByDescending(v => v.Version, Comparer<string>.Create(Model.Versions.Compare)).FirstOrDefault();
}

public sealed class CatalogIndex
{
    public int Format { get; set; }
    public string Updated { get; set; }
    public List<CatalogMod> Mods { get; set; } = new();
}

/// <summary>
/// The mod catalogue: one index (index.json of its own repository, <see cref="Links.Catalog"/>; --CATALOG=&lt;address
/// or file&gt; for the tests) listing every mod and every version published, each with the address of its .tfmod (a release of
/// the catalogue's repository) and its SHA-256. Read in a few seconds at most and kept in LauncherData\catalog.json for
/// the next time without the internet. A package downloaded is checked against the index (size, SHA-256, the id and
/// version its mod.json says) before it goes into the library. Being listed says where a file comes from, nothing
/// about what its code does.
/// </summary>
public static class Catalog
{
    /// <summary>The index format this launcher reads.</summary>
    public const int Format = 1;

    private static readonly Regex s_id = new("^[A-Za-z][A-Za-z0-9_]{0,63}$", RegexOptions.CultureInvariant);
    private static readonly Regex s_sha = new("^[0-9a-f]{64}$", RegexOptions.CultureInvariant);
    private static readonly object s_lock = new();
    private static CatalogIndex s_current;
    private static bool s_loaded;
    private static DateTime s_tried = DateTime.MinValue;

    private static string CachePath => Path.Combine(ProfileStore.LauncherFolder, "catalog.json");
    private static string PicturesFolder => Path.Combine(ProfileStore.LauncherFolder, "catalog-pictures");

    /// <summary>The last read did not reach the catalogue (what is shown is the copy kept, or nothing).</summary>
    public static bool Offline { get; private set; }

    /// <summary>What to tell the player when the catalogue cannot be used at all (made for a newer launcher), or null.</summary>
    public static string Problem { get; private set; }

    /// <summary>The catalogue as last read (the copy kept on this computer until then); never reads the internet. Null: none yet.</summary>
    public static CatalogIndex Current
    {
        get
        {
            lock (s_lock)
            {
                if (!s_loaded)
                {
                    s_loaded = true;
                    try
                    {
                        if (File.Exists(CachePath))
                            s_current = Parse(File.ReadAllText(CachePath));
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException) { }
                }
                return s_current;
            }
        }
    }

    /// <summary>
    /// Reads the catalogue again from the internet (not more often than every few minutes unless <paramref name="now"/>);
    /// whether what <see cref="Current"/> gives changed.
    /// </summary>
    public static bool Refresh(bool now = false)
    {
        var before = Current;
        lock (s_lock)
        {
            if (!now && DateTime.UtcNow - s_tried < TimeSpan.FromMinutes(5))
                return false;
            s_tried = DateTime.UtcNow;
        }
        string given = LaunchArgs.Get("CATALOG");
        try
        {
            string text = Net.Text(string.IsNullOrEmpty(given) ? Links.Catalog : given, 6);
            var index = Parse(text);
            lock (s_lock)
            {
                s_current = index;
                s_loaded = true;
                Offline = false;
                Problem = null;
            }
            try
            {
                Directory.CreateDirectory(ProfileStore.LauncherFolder);
                File.WriteAllText(CachePath, text);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            return true;
        }
        catch (InvalidDataException ex)
        {
            Offline = true;
            Problem = ex.Message;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or UnauthorizedAccessException)
        {
            Offline = true;
        }
        return !ReferenceEquals(before, Current);
    }

    /// <summary>Forgets what was read (the tests: another catalogue given).</summary>
    internal static void Forget()
    {
        lock (s_lock)
        {
            s_current = null;
            s_loaded = false;
            s_tried = DateTime.MinValue;
            Offline = false;
            Problem = null;
        }
    }

    /// <summary>
    /// An index's text read: only what is well formed is kept (a mod with a wrong id, a version with no https address
    /// or no SHA-256 is left out). Throws InvalidDataException when the text is no index this launcher reads.
    /// </summary>
    public static CatalogIndex Parse(string text)
    {
        CatalogIndex index;
        try { index = JsonSerializer.Deserialize<CatalogIndex>(text, Profile.Json); }
        catch (JsonException) { throw new InvalidDataException("The catalogue could not be read."); }
        if (index == null || index.Mods == null)
            throw new InvalidDataException("The catalogue could not be read.");
        if (index.Format > Format)
            throw new InvalidDataException("The catalogue is made for a newer Triforge: update Triforge to browse it.");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        index.Mods = index.Mods.Where(m => m != null && m.Id != null && s_id.IsMatch(m.Id) && seen.Add(m.Id)).ToList();
        foreach (var m in index.Mods)
        {
            m.Name = string.IsNullOrWhiteSpace(m.Name) ? m.Id : m.Name.Trim();
            m.Tags = (m.Tags ?? Array.Empty<string>()).Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim()).ToArray();
            m.Screenshots = (m.Screenshots ?? Array.Empty<string>()).Where(Net.Allowed).Take(12).ToArray();
            m.Icon = Net.Allowed(m.Icon ?? "") ? m.Icon : null;
            m.Banner = Net.Allowed(m.Banner ?? "") ? m.Banner : null;
            m.Website = WebAddress(m.Website);
            m.Repository = WebAddress(m.Repository);
            var versions = new HashSet<string>();
            m.Versions = (m.Versions ?? new()).Where(v => v != null && Versions.Parse(v.Version) is { } parsed && versions.Add(parsed.ToString(3))
                && Net.Allowed(v.Url ?? "") && v.Sha256 != null && s_sha.IsMatch(v.Sha256) && v.Size >= 0 && v.Size <= Net.MaxPackage).ToList();
            foreach (var v in m.Versions)
                v.Dependencies ??= Array.Empty<string>();
        }
        index.Mods = index.Mods.Where(m => m.Versions.Count > 0).OrderBy(m => m.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        return index;
    }

    private static string WebAddress(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme is "http" or "https" ? u.AbsoluteUri : null;

    public static CatalogMod Find(string id) =>
        Current?.Mods.FirstOrDefault(m => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase));

    /// <summary>The catalogue's version that is this very file (by its SHA-256), or null.</summary>
    public static (CatalogMod Mod, CatalogVersion Version)? BySha(string sha256)
    {
        if (Current is not { } index || string.IsNullOrEmpty(sha256))
            return null;
        foreach (var m in index.Mods)
            foreach (var v in m.Versions)
                if (string.Equals(v.Sha256, sha256, StringComparison.OrdinalIgnoreCase))
                    return (m, v);
        return null;
    }

    /// <summary>Whether a .tfmod is, byte for byte, a version the catalogue lists.</summary>
    public static bool Lists(string file)
    {
        try { return BySha(Library.Sha256Of(file)) != null; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return false; }
    }

    // ------------------------------------------------------------------ what a version needs

    /// <summary>
    /// The versions to download before <paramref name="version"/> can be installed: itself when the library does not
    /// have it, and the mods it needs (and those they need) that the library does not have in a version good enough,
    /// each the newest this game loads. <paramref name="missing"/>: the mods needed that the catalogue does not list.
    /// </summary>
    public static List<(CatalogMod Mod, CatalogVersion Version)> Plan(CatalogMod mod, CatalogVersion version, out List<string> missing)
    {
        var plan = new List<(CatalogMod, CatalogVersion)>();
        missing = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { mod.Id };
        var todo = new Queue<CatalogVersion>();
        if (Library.Find(mod.Id, version.Version) == null)
            plan.Add((mod, version));
        todo.Enqueue(version);
        while (todo.Count > 0)
        {
            foreach (var (id, min) in todo.Dequeue().Needs())
            {
                if (!seen.Add(id))
                    continue;
                if (Library.VersionsOf(id).Any(l => min == null || Versions.Parse(l.Version) is { } lv && lv >= min))
                    continue;
                var need = Find(id);
                var best = need?.Versions.Where(v => GameApi.Loads(v.Api) != false && (min == null || Versions.Parse(v.Version) >= min))
                    .OrderByDescending(v => v.Version, Comparer<string>.Create(Versions.Compare)).FirstOrDefault();
                if (best == null)
                {
                    missing.Add(min == null ? id : $"{id} {min.ToString(3)} or newer");
                    continue;
                }
                plan.Add((need, best));
                todo.Enqueue(best);
            }
        }
        return plan;
    }

    // ------------------------------------------------------------------ downloading

    /// <summary>
    /// A version downloaded into the library: to a temporary file (never more than the index says, nor than
    /// <see cref="Net.MaxPackage"/>), its size and SHA-256 compared with the index, then its mod.json read: the id
    /// and the version it says must be the entry's. Throws InvalidDataException with what to tell the player; nothing
    /// reaches the library then. <paramref name="progress"/>: from 0 to 1.
    /// </summary>
    public static ModInfo Fetch(CatalogMod mod, CatalogVersion version, Action<double> progress = null)
    {
        if (Library.Find(mod.Id, version.Version) is { } have && string.Equals(Library.Sha256Of(have.Source), version.Sha256, StringComparison.OrdinalIgnoreCase))
            return have;
        string folder = Path.Combine(ProfileStore.LauncherFolder, "downloads");
        Directory.CreateDirectory(folder);
        string tmp = Path.Combine(folder, $"{Guid.NewGuid():N}.tfmod");
        try
        {
            long max = version.Size > 0 ? Math.Min(version.Size, Net.MaxPackage) : Net.MaxPackage;
            string sha;
            try
            {
                sha = Net.Download(version.Url, tmp, max, (got, announced) =>
                {
                    long total = version.Size > 0 ? version.Size : announced;
                    progress?.Invoke(total > 0 ? Math.Min(1.0, (double)got / total) : 0);
                });
            }
            catch (HttpRequestException ex) { throw new InvalidDataException($"{mod.Name} {version.Version} could not be downloaded. {ex.Message}"); }
            catch (InvalidDataException) { throw new InvalidDataException($"{mod.Name} {version.Version} was refused: the file is bigger than the catalogue says."); }
            if (version.Size > 0 && new FileInfo(tmp).Length != version.Size
                || !string.Equals(sha, version.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"{mod.Name} {version.Version} was refused: the file downloaded is not the one the catalogue lists.");
            ModInfo info;
            try { info = ModInfo.OfPackage(tmp); }
            catch (Exception ex) when (ex is InvalidDataException or JsonException or IOException)
            {
                throw new InvalidDataException($"{mod.Name} {version.Version} was refused: {ex.Message}.");
            }
            if (!string.Equals(info.Id, mod.Id, StringComparison.Ordinal) || !Versions.Same(info.Version, version.Version))
                throw new InvalidDataException($"{mod.Name} {version.Version} was refused: the file says it is {info.Id} {info.Version}.");
            // the version asked is kept beside the others: an older one may be wanted (the one a multiplayer server plays)
            return Library.Add(tmp, keepOthers: true).Added;
        }
        finally
        {
            try { File.Delete(tmp); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    // ------------------------------------------------------------------ pictures

    /// <summary>
    /// A picture of the catalogue as a data: address (read by the program: the page loads nothing from the internet),
    /// kept in LauncherData\catalog-pictures once read. With <paramref name="keptOnly"/>, only when it was read
    /// before. Null: none.
    /// </summary>
    public static string Picture(string url, bool keptOnly = false)
    {
        if (string.IsNullOrEmpty(url) || !Net.Allowed(url))
            return null;
        string kept = Path.Combine(PicturesFolder, Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(url))).ToLowerInvariant());
        try
        {
            if (File.Exists(kept) && new FileInfo(kept).Length <= Net.MaxPicture)
                return Net.PictureData(File.ReadAllBytes(kept));
            if (keptOnly)
                return null;
            string data = Net.Picture(url);
            if (data == null)
                return null;
            Directory.CreateDirectory(PicturesFolder);
            File.WriteAllBytes(kept, Convert.FromBase64String(data[(data.IndexOf(',') + 1)..]));
            return data;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }
}
