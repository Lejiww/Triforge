using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Triforge.Launcher.Model;

namespace Triforge.Launcher.Shell;

/// <summary>
/// The page's requests about mods: the mods of this computer (the library and the profiles'), the catalogue (its
/// list, a mod's page, its pictures read by the program, downloading a version and the mods it needs), adding a
/// .tfmod by hand (the system's file picker, or files dropped on the window, sent in pieces; one not listed by the
/// catalogue is added only once the player said yes), installing a mod into profiles, updating, removing.
/// </summary>
internal static class ModsBridge
{
    // a file dropped on the window, as its pieces come: where it is written, how much came
    private static readonly Dictionary<string, (string Path, long Bytes)> s_drops = new();
    // a .tfmod the player is asked about before it is added: its file, its SHA-256, whether the file is the launcher's own copy
    private static readonly Dictionary<string, (string Path, string Sha, bool Temp)> s_asked = new();

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    // ------------------------------------------------------------------ updates

    /// <summary>
    /// The version a profile's mod can be brought to: the newest this game loads among the library's and the
    /// catalogue's, when it is newer than the one installed; none for a mod the player keeps at a version.
    /// </summary>
    public static (string Version, bool FromCatalogue)? UpdateFor(Profile p, InstalledMod m, IReadOnlyList<ModInfo> lib)
    {
        if (m.Version == null || p.KeptAt(m.Id) != null)
            return null;
        string best = null;
        bool fromCatalogue = false;
        if (lib.FirstOrDefault(l => Same(l.Id, m.Id)) is { } l && GameApi.Loads(l.Api) != false)
            best = l.Version;
        if (Catalog.Find(m.Id)?.Latest(loadable: true) is { } c && (best == null || Versions.Compare(c.Version, best) > 0))
        {
            best = c.Version;
            fromCatalogue = true;
        }
        return best != null && Versions.Compare(best, m.Version) > 0 ? (best, fromCatalogue) : null;
    }

    // ------------------------------------------------------------------ the mods of this computer

    /// <summary>Every mod of this computer: the library's, then those only some profile has (built here...).</summary>
    public static object List()
    {
        var lib = Library.All();
        var profiles = ProfileStore.All;
        var ids = lib.Select(m => m.Id)
            .Concat(profiles.SelectMany(p => p.Mods.Select(m => m.Id)))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        return ids.Select(id =>
        {
            var pkg = lib.FirstOrDefault(m => Same(m.Id, id));
            var inProfiles = profiles.SelectMany(p => p.Mods.Where(m => Same(m.Id, id)).Select(m => new { p, m })).ToList();
            var info = pkg ?? inProfiles.Select(x => ModInfo.OfFolder(x.m.Folder)).FirstOrDefault(i => i != null);
            var first = inProfiles.FirstOrDefault()?.m;
            var listed = Catalog.Find(id)?.Latest(loadable: true);
            return new
            {
                id,
                name = info?.Name ?? first?.Name ?? id,
                version = info?.Version ?? first?.Version,
                author = info?.Author ?? first?.Author,
                description = info?.Description,
                tags = info?.Tags ?? Array.Empty<string>(),
                inLibrary = pkg != null,
                origin = pkg != null ? Library.OriginOf(pkg.Source) : null,
                loads = GameApi.Loads(info?.Api ?? first?.Api),
                // a newer version in the catalogue than the library's own
                newer = pkg != null && listed != null && Versions.Compare(listed.Version, pkg.Version) > 0 ? listed.Version : null,
                bytes = pkg?.Bytes ?? first?.Bytes ?? 0,
                icon = pkg != null ? pkg.Picture(pkg.Icon ?? "icon.png") : first?.Icon is { } ic ? DataOf(ic) : null,
                profiles = inProfiles.Select(x => new
                {
                    id = x.p.Id, name = x.p.Name, version = x.m.Version, off = x.m.Off,
                    update = UpdateFor(x.p, x.m, lib)?.Version,
                    kept = x.p.KeptAt(x.m.Id) != null,
                    loads = GameApi.Loads(x.m.Api),
                }).ToArray(),
            };
        }).OrderBy(m => m.name, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    /// <summary>
    /// A mod's page: what its package says (the library's, else a profile's), and what the catalogue says of it (its
    /// versions, its repository); a mod only the catalogue has: the catalogue's words, its pictures asked one by one
    /// (<see cref="Picture"/>).
    /// </summary>
    public static object Details(string id)
    {
        var pkg = Library.Find(id);
        var info = pkg ?? ProfileStore.All.SelectMany(p => p.Mods).Where(m => Same(m.Id, id)).Select(m => ModInfo.OfFolder(m.Folder)).FirstOrDefault(i => i != null);
        var listed = Catalog.Find(id);
        var lib = Library.Every();
        if (info == null && listed == null)
        {
            var built = ProfileStore.All.SelectMany(p => p.Mods).FirstOrDefault(m => Same(m.Id, id)) ?? throw new InvalidOperationException("This mod is no longer there.");
            return new
            {
                id, name = built.Name, version = built.Version, author = built.Author, builtHere = true, inLibrary = false, inCatalogue = false,
                tags = Array.Empty<string>(), screenshots = Array.Empty<string>(), needs = Array.Empty<object>(), versions = Array.Empty<object>(),
            };
        }
        var mine = lib.Where(m => Same(m.Id, id)).ToList();
        // every version known: the catalogue's, and the library's own that it does not list
        var versions = (listed?.Versions ?? new()).Select(v => new
            {
                version = v.Version, date = v.Date, api = v.Api, size = v.Size, changes = v.Changes, loads = GameApi.Loads(v.Api),
                inLibrary = mine.Any(m => Versions.Same(m.Version, v.Version)), inCatalogue = true,
            })
            .Concat(mine.Where(m => listed?.Find(m.Version) == null).Select(m => new
            {
                version = m.Version, date = (string)null, api = m.Api, size = m.Bytes, changes = m.Changes, loads = GameApi.Loads(m.Api),
                inLibrary = true, inCatalogue = false,
            }))
            .OrderByDescending(v => v.version, Comparer<string>.Create(Versions.Compare)).ToArray();
        var best = listed?.Latest(loadable: true) ?? listed?.Latest();
        IEnumerable<(string Id, Version Min)> needs = info != null ? info.Needs() : best.Needs();
        var libLast = Library.All();
        object Needs() => needs.Select(n => new
        {
            id = n.Id, min = n.Min?.ToString(3),
            name = libLast.FirstOrDefault(m => Same(m.Id, n.Id))?.Name ?? Catalog.Find(n.Id)?.Name ?? n.Id,
            inLibrary = libLast.Any(m => Same(m.Id, n.Id) && (n.Min == null || Versions.Parse(m.Version) is { } v && v >= n.Min)),
            inCatalogue = Catalog.Find(n.Id) != null,
        }).ToArray();
        if (info == null)
            return new
            {
                id = listed.Id, name = listed.Name, version = best.Version, author = listed.Author, description = listed.Description,
                website = listed.Website, repository = listed.Repository, api = best.Api, license = listed.License, changes = best.Changes,
                tags = listed.Tags, bytes = best.Size, files = 0, inLibrary = false, builtHere = false, inCatalogue = true, origin = (string)null,
                loads = GameApi.Loads(best.Api), latest = best.Version,
                icon = Catalog.Picture(listed.Icon, keptOnly: true), banner = Catalog.Picture(listed.Banner, keptOnly: true),
                screenshots = Array.Empty<string>(),
                remote = new { icon = listed.Icon != null, banner = listed.Banner != null, screenshots = listed.Screenshots.Length },
                needs = Needs(), versions,
            };
        string icon = info.IsPackage ? info.Picture(info.Icon ?? "icon.png") : info.Picture(info.Icon != null ? "package/" + Path.GetFileName(info.Icon) : "package/icon.png") ?? info.Picture(info.Icon);
        string banner = info.IsPackage ? info.Picture(info.Banner) : info.Picture(info.Banner != null ? "package/" + Path.GetFileName(info.Banner) : null) ?? info.Picture(info.Banner);
        var shots = (info.Screenshots ?? Array.Empty<string>()).Select(s => info.IsPackage ? info.Picture(s) : info.Picture("package/" + s) ?? info.Picture(s)).Where(x => x != null).ToArray();
        return new
        {
            id = info.Id, name = info.Name, version = info.Version, author = info.Author, description = info.Description,
            website = info.Website ?? listed?.Website, repository = listed?.Repository,
            api = info.Api, license = info.License ?? listed?.License, changes = info.Changes, tags = info.Tags ?? Array.Empty<string>(),
            bytes = info.IsPackage ? info.Bytes : ProfileStore.All.SelectMany(p => p.Mods).FirstOrDefault(m => Same(m.Id, id))?.Bytes ?? 0,
            files = info.Files?.Count ?? 0, inLibrary = pkg != null, builtHere = false, inCatalogue = listed != null,
            origin = pkg != null ? Library.OriginOf(pkg.Source) : null,
            loads = GameApi.Loads(info.Api), latest = best?.Version,
            icon, banner, screenshots = shots,
            remote = (object)null,
            needs = Needs(), versions,
        };
    }

    // ------------------------------------------------------------------ the catalogue

    /// <summary>The catalogue's mods as the Browse page lists them, with what this computer has of each.</summary>
    public static object CatalogList(bool refresh)
    {
        Catalog.Refresh(refresh);
        var index = Catalog.Current;
        var lib = Library.All();
        var installed = ProfileStore.All.SelectMany(p => p.Mods).ToList();
        return new
        {
            known = index != null, offline = Catalog.Offline, problem = Catalog.Problem, updated = index?.Updated,
            mods = (index?.Mods ?? new()).Select(m =>
            {
                var best = m.Latest(loadable: true);
                var shown = best ?? m.Latest();
                string have = lib.FirstOrDefault(l => Same(l.Id, m.Id))?.Version
                    ?? installed.Where(i => Same(i.Id, m.Id) && i.Version != null).Select(i => i.Version).OrderByDescending(v => v, Comparer<string>.Create(Versions.Compare)).FirstOrDefault();
                return new
                {
                    id = m.Id, name = m.Name, author = m.Author, description = m.Description, tags = m.Tags,
                    version = shown.Version, date = shown.Date, size = shown.Size,
                    state = best == null ? "incompatible" : have == null ? null : Versions.Compare(best.Version, have) > 0 ? "update" : "installed",
                    icon = Catalog.Picture(m.Icon, keptOnly: true), hasIcon = m.Icon != null,
                };
            }).ToArray(),
        };
    }

    /// <summary>One of a catalogue mod's pictures ("icon", "banner", "shot" and its number), read by the program; null: none.</summary>
    public static string Picture(string id, string kind, int index)
    {
        var m = Catalog.Find(id);
        if (m == null)
            return null;
        string url = kind switch
        {
            "icon" => m.Icon,
            "banner" => m.Banner,
            "shot" => index >= 0 && index < m.Screenshots.Length ? m.Screenshots[index] : null,
            _ => null,
        };
        return Catalog.Picture(url);
    }

    private static (CatalogMod Mod, CatalogVersion Version) Listed(string id, string version)
    {
        var m = Catalog.Find(id) ?? throw new InvalidOperationException("This mod is not in the catalogue.");
        var v = (string.IsNullOrEmpty(version) ? m.Latest(loadable: true) ?? m.Latest() : m.Find(version))
            ?? throw new InvalidOperationException("The catalogue does not list this version.");
        return (m, v);
    }

    /// <summary>What installing a catalogue's version will download: itself and the mods it needs; those it needs that the catalogue does not list.</summary>
    public static object Plan(string id, string version)
    {
        var (m, v) = Listed(id, version);
        var plan = Catalog.Plan(m, v, out var missing);
        return new
        {
            id = m.Id, name = m.Name, version = v.Version, loads = GameApi.Loads(v.Api),
            downloads = plan.Select(x => new { id = x.Mod.Id, name = x.Mod.Name, version = x.Version.Version, size = x.Version.Size, self = Same(x.Mod.Id, m.Id) }).ToArray(),
            missing, bytes = plan.Sum(x => x.Version.Size),
        };
    }

    /// <summary>
    /// A catalogue's version and the mods it needs downloaded into the library, each checked against the index
    /// (<see cref="Catalog.Fetch"/>); <paramref name="tell"/>: the page told how far it is. Throws with what to tell
    /// the player when one is refused: nothing more is downloaded then.
    /// </summary>
    public static object Fetch(string id, string version, Action<string, object> tell)
    {
        var (m, v) = Listed(id, version);
        var plan = Catalog.Plan(m, v, out _);
        // the mods it needs first: the one asked comes last, when everything it needs is there
        plan = plan.Where(x => !Same(x.Mod.Id, m.Id)).Concat(plan.Where(x => Same(x.Mod.Id, m.Id))).ToList();
        long total = Math.Max(1, plan.Sum(x => Math.Max(1, x.Version.Size))), done = 0;
        var added = new List<object>();
        for (int i = 0; i < plan.Count; i++)
        {
            var (mod, ver) = plan[i];
            long size = Math.Max(1, ver.Size), before = done;
            double last = -1;
            void Told(double f)
            {
                if (f - last < 0.01 && f < 1)
                    return;
                last = f;
                tell?.Invoke("download", new { name = mod.Name, version = ver.Version, f = (before + f * size) / total, index = i + 1, count = plan.Count });
            }
            Told(0);
            var got = Catalog.Fetch(mod, ver, Told);
            done += size;
            added.Add(new { id = got.Id, name = got.Name, version = got.Version });
        }
        tell?.Invoke("download", new { name = m.Name, version = v.Version, f = 1.0, index = plan.Count, count = plan.Count });
        return new { id = m.Id, version = v.Version, added };
    }

    // ------------------------------------------------------------------ a .tfmod added by hand

    /// <summary>
    /// .tfmod files the player gave: those the catalogue lists (the very file), those that come with Triforge and
    /// those the player already said yes to are added at once; the others wait for the player's answer
    /// (<see cref="Confirm"/>). What was added, what is asked, the problems.
    /// </summary>
    public static object Offer(IEnumerable<string> files, bool temp) => Offer(files.Select(f => (f, temp)));

    /// <summary>The same, some of them temporary: those go once they are added or refused.</summary>
    public static object Offer(IEnumerable<(string File, bool Temporary)> files)
    {
        var added = new List<object>();
        var asked = new List<object>();
        var problems = new List<string>();
        foreach (var (f, temp) in files)
        {
            bool held = false;
            try
            {
                if (new FileInfo(f).Length > Net.MaxPackage)
                    throw new InvalidDataException("this file is too big to be a mod");
                var m = ModInfo.OfPackage(f);
                string sha = Net.Sha256(f);
                if (Catalog.BySha(sha) != null || Library.Accepted(sha) || Library.OriginOf(f) == "included")
                {
                    var (a, before) = Library.Add(f);
                    added.Add(new { id = a.Id, name = a.Name, version = a.Version, before });
                    continue;
                }
                string token = Guid.NewGuid().ToString("N");
                lock (s_asked)
                    s_asked[token] = (f, sha, temp);
                held = true;
                asked.Add(new { token, file = Shown(f), name = m.Name, version = m.Version, author = m.Author });
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or System.Text.Json.JsonException or UnauthorizedAccessException)
            {
                problems.Add($"{Shown(f)}: {ex.Message}");
            }
            finally
            {
                if (temp && !held)
                    Delete(f);
            }
        }
        return new { added, asked, problems };
    }

    /// <summary>The player's answer about a .tfmod not listed by the catalogue: added (and not asked again for that very file), or left.</summary>
    public static object Confirm(string token, bool yes)
    {
        (string Path, string Sha, bool Temp) held;
        lock (s_asked)
        {
            if (!s_asked.Remove(token ?? "", out held))
                throw new InvalidOperationException("This file is no longer waiting.");
        }
        var added = new List<object>();
        var problems = new List<string>();
        try
        {
            if (yes)
            {
                // the file is the one the player was asked about, not one put in its place meanwhile
                if (!File.Exists(held.Path) || Net.Sha256(held.Path) != held.Sha)
                    throw new InvalidDataException("this file changed since it was chosen");
                Library.Accept(held.Sha);
                var (a, before) = Library.Add(held.Path);
                added.Add(new { id = a.Id, name = a.Name, version = a.Version, before });
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or System.Text.Json.JsonException or UnauthorizedAccessException)
        {
            problems.Add($"{Shown(held.Path)}: {ex.Message}");
        }
        finally
        {
            if (held.Temp)
                Delete(held.Path);
        }
        return new { added, asked = Array.Empty<object>(), problems };
    }

    // (a dropped file is kept as "triforge-drop-<number>-<its name>")
    private static string Shown(string file)
    {
        string name = Path.GetFileName(file);
        return name.StartsWith("triforge-drop-", StringComparison.Ordinal) && name.Length > 47 ? name[47..] : name;
    }

    /// <summary>A temporary file's name, which <see cref="Shown"/> knows.</summary>
    public static string Temporary(string name) => $"triforge-drop-{Guid.NewGuid():N}-{string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c))}";

    private static void Delete(string file)
    {
        try { File.Delete(file); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>
    /// A piece of a file dropped on the window (base64); with the last one, the file is offered to the library
    /// (<see cref="Offer"/>). Never more than a package may weigh, nor many files at once.
    /// </summary>
    public static object Drop(JsonObject a)
    {
        string name = Path.GetFileName(a["name"]?.GetValue<string>() ?? "");
        if (!name.EndsWith(".tfmod", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"{name} is not a .tfmod.");
        return Received(a, Net.MaxPackage) is { } file ? Offer(new[] { file }, temp: true) : null;
    }

    /// <summary>A piece of a file dropped on the window; the file (a temporary one) once its last piece is there, null before.</summary>
    public static string Received(JsonObject a, long most)
    {
        string token = a["token"]?.GetValue<string>() ?? "", name = Path.GetFileName(a["name"]?.GetValue<string>() ?? "");
        if (token.Length == 0 || name.Length == 0)
            throw new InvalidOperationException("This file could not be read.");
        byte[] bytes;
        try { bytes = Convert.FromBase64String(a["data"]?.GetValue<string>() ?? ""); }
        catch (FormatException) { throw new InvalidDataException($"{name} could not be read."); }
        (string Path, long Bytes) drop;
        lock (s_drops)
        {
            if (!s_drops.TryGetValue(token, out drop))
            {
                if (s_drops.Count >= 16)
                    throw new InvalidOperationException("Too many files at once: add them a few at a time.");
                drop = (Path.Combine(Path.GetTempPath(), $"triforge-drop-{Guid.NewGuid():N}.part"), 0);
            }
            drop.Bytes += bytes.Length;
            s_drops[token] = drop;
        }
        bool last = a["last"]?.GetValue<bool>() == true;
        try
        {
            if (drop.Bytes > most)
                throw new InvalidDataException($"{name} is too big.");
            using (var fs = new FileStream(drop.Path, FileMode.Append, FileAccess.Write))
                fs.Write(bytes);
        }
        catch
        {
            lock (s_drops)
                s_drops.Remove(token);
            Delete(drop.Path);
            throw;
        }
        if (!last)
            return null;
        lock (s_drops)
            s_drops.Remove(token);
        string named = Path.Combine(Path.GetDirectoryName(drop.Path)!, Temporary(name));
        File.Move(drop.Path, named);
        return named;
    }

    // ------------------------------------------------------------------ into profiles

    /// <summary>
    /// The library's mod (that version; none given: its last) into those profiles (and a new one, named after it, with
    /// newProfile); first the mods it needs that the library has. With <paramref name="keep"/> the profiles keep that
    /// version (no update offered). What was done and the problems.
    /// </summary>
    public static object Install(string id, string version, IEnumerable<string> profileIds, bool newProfile, bool keep)
    {
        var m = Library.Find(id, version) ?? throw new InvalidOperationException("This mod is not in the library: add its .tfmod first.");
        var targets = profileIds.Select(ProfileStore.Find).Where(p => p != null).ToList();
        if (newProfile)
        {
            targets.Add(ProfileStore.Create(ProfileStore.FreeName(m.Name)));
            ProfileStore.Reload();
        }
        var problems = new List<string>();
        var done = new List<string>();
        foreach (var p in targets)
        {
            foreach (var (needId, min) in Library.Missing(p, m))
            {
                var need = Library.VersionsOf(needId).FirstOrDefault(n => GameApi.Loads(n.Api) != false && (min == null || Versions.Parse(n.Version) is { } v && v >= min));
                if (need == null)
                {
                    problems.Add($"{p.Name}: {m.Name} needs {needId}{(min != null ? " " + min.ToString(3) + " or newer" : "")}, which the library does not have.");
                    continue;
                }
                string pb = Library.InstallInto(p, need);
                if (pb != null)
                    problems.Add($"{p.Name}: {pb}");
            }
            string problem = Library.InstallInto(p, m);
            if (problem != null)
                problems.Add($"{p.Name}: {problem}");
            else
            {
                p.Keep(m.Id, keep ? m.Version : null);
                done.Add(p.Name);
            }
        }
        ProfileStore.Reload();
        return new { done, problems, newProfile = newProfile ? targets.Last().Id : null };
    }

    /// <summary>
    /// A profile's mod brought to the newest version this game loads: the library's, or the catalogue's (downloaded
    /// first, <paramref name="tell"/> told how far it is). The problem, or null.
    /// </summary>
    public static string Update(Profile p, string modFolder, Action<string, object> tell)
    {
        var installed = p.Mods.FirstOrDefault(x => Path.GetFileName(x.Folder) == modFolder) ?? throw new InvalidOperationException("This mod is no longer there.");
        p.Keep(installed.Id, null);   // (asked by the player: the mod is no longer kept at its version)
        var update = UpdateFor(p, installed, Library.All()) ?? throw new InvalidOperationException("There is no newer version of this mod.");
        ModInfo m;
        if (update.FromCatalogue)
        {
            try { Fetch(installed.Id, update.Version, tell); }
            catch (InvalidDataException ex) { return ex.Message; }
            m = Library.Find(installed.Id, update.Version);
        }
        else
            m = Library.Find(installed.Id, update.Version);
        if (m == null)
            return "The newer version could not be found.";
        var problems = new List<string>();
        foreach (var (needId, min) in Library.Missing(p, m))
        {
            var need = Library.VersionsOf(needId).FirstOrDefault(n => GameApi.Loads(n.Api) != false && (min == null || Versions.Parse(n.Version) is { } v && v >= min));
            if (need == null)
                problems.Add($"{m.Name} needs {needId}{(min != null ? " " + min.ToString(3) + " or newer" : "")}, which the library does not have.");
            else if (Library.InstallInto(p, need) is { } pb)
                problems.Add(pb);
        }
        if (Library.InstallInto(p, m) is { } problem)
            problems.Add(problem);
        return problems.Count == 0 ? null : string.Join("\n", problems);
    }

    /// <summary>Every mod of a profile that has an update, updated (those kept at a version are left); what was done and the problems.</summary>
    public static object UpdateAll(Profile p, Action<string, object> tell)
    {
        var lib = Library.All();
        var done = new List<string>();
        var problems = new List<string>();
        foreach (var m in p.Mods.Where(m => UpdateFor(p, m, lib) != null).ToList())
        {
            string problem;
            try { problem = Update(p, Path.GetFileName(m.Folder), tell); }
            catch (InvalidOperationException ex) { problem = ex.Message; }
            if (problem == null)
                done.Add(m.Name);
            else
                problems.Add(problem);
        }
        return new { done, problems };
    }

    /// <summary>An address of the internet opened in the system's browser (http and https only).</summary>
    public static void OpenUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https"))
            throw new InvalidOperationException("Not a web address.");
        GameSystem.Current.OpenWeb(u.AbsoluteUri);
    }

    private static string DataOf(string png)
    {
        try { return new FileInfo(png).Length <= ModInfo.MaxPicture ? Net.PictureData(File.ReadAllBytes(png)) : null; }
        catch (IOException) { return null; }
    }
}
