using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using Triforge.Launcher.Model;

namespace Triforge.Launcher.Shell;

/// <summary>
/// The page's requests about mods: the mods of this computer (the library and the profiles'), a mod's page, adding a
/// .tfmod to the library (the system's file picker, or files dropped on the window, sent in pieces), installing a mod
/// into profiles (with the mods it needs, when the library has them), updating, removing.
/// </summary>
internal static class ModsBridge
{
    private static readonly Dictionary<string, string> s_drops = new();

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
            return new
            {
                id,
                name = info?.Name ?? first?.Name ?? id,
                version = info?.Version ?? first?.Version,
                author = info?.Author ?? first?.Author,
                description = info?.Description,
                tags = info?.Tags ?? Array.Empty<string>(),
                inLibrary = pkg != null,
                bytes = pkg?.Bytes ?? first?.Bytes ?? 0,
                icon = pkg != null ? pkg.Picture(pkg.Icon ?? "icon.png") : first?.Icon is { } ic ? DataOf(ic) : null,
                profiles = inProfiles.Select(x => new
                {
                    id = x.p.Id, name = x.p.Name, version = x.m.Version, off = x.m.Off,
                    update = pkg != null && Versions.Compare(pkg.Version, x.m.Version) > 0 ? pkg.Version : null,
                }).ToArray(),
            };
        }).OrderBy(m => m.name, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    /// <summary>A mod's page: all its mod.json says, its pictures, what it needs.</summary>
    public static object Details(string id)
    {
        var pkg = Library.Find(id);
        var info = pkg ?? ProfileStore.All.SelectMany(p => p.Mods).Where(m => Same(m.Id, id)).Select(m => ModInfo.OfFolder(m.Folder)).FirstOrDefault(i => i != null);
        if (info == null)
        {
            var built = ProfileStore.All.SelectMany(p => p.Mods).FirstOrDefault(m => Same(m.Id, id)) ?? throw new InvalidOperationException("This mod is no longer there.");
            return new { id, name = built.Name, version = built.Version, author = built.Author, builtHere = true, inLibrary = false, tags = Array.Empty<string>(), screenshots = Array.Empty<string>(), needs = Array.Empty<object>() };
        }
        string icon = info.IsPackage ? info.Picture(info.Icon ?? "icon.png") : info.Picture(info.Icon != null ? "package/" + Path.GetFileName(info.Icon) : "package/icon.png") ?? info.Picture(info.Icon);
        string banner = info.IsPackage ? info.Picture(info.Banner) : info.Picture(info.Banner != null ? "package/" + Path.GetFileName(info.Banner) : null) ?? info.Picture(info.Banner);
        var shots = (info.Screenshots ?? Array.Empty<string>()).Select(s => info.IsPackage ? info.Picture(s) : info.Picture("package/" + s) ?? info.Picture(s)).Where(x => x != null).ToArray();
        var lib = Library.All();
        return new
        {
            id = info.Id, name = info.Name, version = info.Version, author = info.Author, description = info.Description, website = info.Website,
            api = info.Api, license = info.License, changes = info.Changes, tags = info.Tags ?? Array.Empty<string>(),
            bytes = info.IsPackage ? info.Bytes : ProfileStore.All.SelectMany(p => p.Mods).FirstOrDefault(m => Same(m.Id, id))?.Bytes ?? 0,
            files = info.Files?.Count ?? 0, inLibrary = pkg != null, builtHere = false,
            icon, banner, screenshots = shots,
            needs = info.Needs().Select(n => new
            {
                id = n.Id, min = n.Min?.ToString(3),
                name = lib.FirstOrDefault(m => Same(m.Id, n.Id))?.Name ?? n.Id,
                inLibrary = lib.Any(m => Same(m.Id, n.Id) && (n.Min == null || Versions.Parse(m.Version) is { } v && v >= n.Min)),
            }).ToArray(),
        };
    }

    /// <summary>.tfmod files added to the library; what was added and the problems.</summary>
    public static object Add(IEnumerable<string> files)
    {
        var added = new List<object>();
        var problems = new List<string>();
        foreach (string f in files)
        {
            try
            {
                var (m, before) = Library.Add(f);
                added.Add(new { id = m.Id, name = m.Name, version = m.Version, before });
            }
            catch (Exception ex) when (ex is IOException or InvalidDataException or System.Text.Json.JsonException or UnauthorizedAccessException)
            {
                problems.Add($"{Path.GetFileName(f)}: {ex.Message}");
            }
        }
        return new { added, problems };
    }

    /// <summary>A piece of a file dropped on the window (base64); with the last one, the file goes to the library.</summary>
    public static object Drop(JsonObject a)
    {
        string token = a["token"]!.GetValue<string>(), name = Path.GetFileName(a["name"]!.GetValue<string>());
        if (!name.EndsWith(".tfmod", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"{name} is not a .tfmod.");
        if (!s_drops.TryGetValue(token, out string tmp))
        {
            tmp = Path.Combine(Path.GetTempPath(), $"triforge-drop-{Guid.NewGuid():N}.tfmod");
            s_drops[token] = tmp;
        }
        byte[] bytes = Convert.FromBase64String(a["data"]!.GetValue<string>());
        using (var fs = new FileStream(tmp, FileMode.Append, FileAccess.Write))
            fs.Write(bytes);
        if (!a["last"]!.GetValue<bool>())
            return null;
        s_drops.Remove(token);
        string named = Path.Combine(Path.GetDirectoryName(tmp)!, $"triforge-drop-{Guid.NewGuid():N}-{name}");
        File.Move(tmp, named);
        try { return Add(new[] { named }); }
        finally { try { File.Delete(named); } catch (IOException) { } }
    }

    /// <summary>
    /// The library's mod into those profiles (and a new one, named after it, with newProfile); first the mods it needs
    /// that the library has. What was done and the problems.
    /// </summary>
    public static object Install(string id, IEnumerable<string> profileIds, bool newProfile)
    {
        var m = Library.Find(id) ?? throw new InvalidOperationException("This mod is not in the library: add its .tfmod first.");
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
                var need = Library.Find(needId);
                if (need == null || min != null && (Versions.Parse(need.Version) is not { } v || v < min))
                {
                    problems.Add($"{p.Name}: {m.Name} needs {needId}{(min != null ? " " + min.ToString(3) + " or newer" : "")}, which the library does not have.");
                    continue;
                }
                string pb = Library.InstallInto(p, need);
                if (pb != null)
                    problems.Add($"{p.Name}: {need.Name}: {pb}");
            }
            string problem = Library.InstallInto(p, m);
            if (problem != null)
                problems.Add($"{p.Name}: {problem}");
            else
                done.Add(p.Name);
        }
        ProfileStore.Reload();
        return new { done, problems, newProfile = newProfile ? targets.Last().Id : null };
    }

    /// <summary>A profile's mod brought to the library's version.</summary>
    public static string Update(Profile p, string modFolder)
    {
        var installed = p.Mods.FirstOrDefault(x => Path.GetFileName(x.Folder) == modFolder) ?? throw new InvalidOperationException("This mod is no longer there.");
        var m = Library.Find(installed.Id) ?? throw new InvalidOperationException("The library has no other version of this mod.");
        return Library.InstallInto(p, m);
    }

    /// <summary>An address of the internet opened in the system's browser (http and https only).</summary>
    public static void OpenUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https"))
            throw new InvalidOperationException("Not a web address.");
        Process.Start(new ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true });
    }

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private static string DataOf(string png)
    {
        try { return "data:image/png;base64," + Convert.ToBase64String(File.ReadAllBytes(png)); }
        catch (IOException) { return null; }
    }
}
