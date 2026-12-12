using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Triforge.Launcher.Model;

namespace Triforge.Launcher.Shell;

/// <summary>
/// Everything the page shows, as one object: the game found or not, the profile chosen, each profile with its mods,
/// game files and copies. Pictures inline (data: addresses): the page has no address of its own to load files from.
/// </summary>
internal static class State
{
    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public static object Of(Profile playing, bool inline)
    {
        var lib = Library.All();
        return new
        {
        game = GameInstall.Folder != null,
            roms = GameData.All().Select(e => new
            {
                sha1 = e.Sha1, name = e.Shown, label = e.Label, language = e.Language, added = e.Added, bytes = e.Bytes,
                edited = e.Edited, baseName = e.Edited ? GameData.Find(e.Base)?.Shown : null, project = e.Edited ? GameData.ProjectKind(e) : null,
                usedBy = ProfileStore.All.Where(p => string.Equals(p.Rom, e.Sha1, StringComparison.OrdinalIgnoreCase)).Select(p => p.Name).ToArray(),
            }).ToArray(),
        playable = GameData.Playable,
        selected = ProfileStore.Selected?.Id,
        playing = playing?.Id,
        profiles = ProfileStore.All.Select(p => Profile(p, inline, lib)).ToArray(),
        launcher = Launcher(),
        };
    }

    /// <summary>The launcher's own settings and what its Settings page shows about it.</summary>
    public static object Launcher()
    {
        var s = LauncherSettings.Current;
        string deleted = Path.Combine(ProfileStore.LauncherFolder, "deleted");
        long bytes = 0;
        int count = 0;
        try
        {
            if (Directory.Exists(deleted))
            {
                count = Directory.GetDirectories(deleted).Length;
                bytes = Directory.EnumerateFiles(deleted, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
            }
        }
        catch (IOException) { }
        return new
        {
            whilePlaying = s.WhilePlaying, copyBeforeGame = s.CopyBeforeGame, copiesKept = s.CopiesKept, startPage = s.StartPage, reduceMotion = s.ReduceMotion,
            copiesChoices = LauncherSettings.CopiesChoices,
            version = typeof(State).Assembly.GetName().Version?.ToString(3),
            gameFolder = GameInstall.Folder, profilesFolder = ProfileStore.ProfilesFolder,
            deletedCount = count, deletedBytes = bytes,
        };
    }

    private static object Profile(Profile p, bool inline) => Profile(p, inline, Library.All());

    private static object Profile(Profile p, bool inline, System.Collections.Generic.IReadOnlyList<ModInfo> lib) => new
    {
        id = p.Id,
        name = p.Name,
        notes = p.Notes,
        rom = GameData.Of(p) is { } r ? new { sha1 = r.Sha1, name = r.Shown, label = r.Label } : null,
        lastPlayed = p.LastPlayed,
        frames = p.Frames,
        mods = p.Mods.Select(m => new
        {
            folder = Path.GetFileName(m.Folder), id = m.Id, name = m.Name, version = m.Version, author = m.Author, description = m.Description, off = m.Off, bytes = m.Bytes,
            icon = Picture(m.Icon, inline),
            update = lib.FirstOrDefault(l => string.Equals(l.Id, m.Id, StringComparison.OrdinalIgnoreCase)) is { } l2 && Versions.Compare(l2.Version, m.Version) > 0 ? l2.Version : null,
            inLibrary = lib.Any(l => string.Equals(l.Id, m.Id, StringComparison.OrdinalIgnoreCase)),
        }).ToArray(),
        files = p.Files.Select(f => f == null ? null : new
        {
            slot = f.Slot, name = f.Name, hearts = f.Hearts, max = f.MaxHearts, frames = f.Frames, pendants = f.Pendants,
            crystals = f.Crystals, place = f.Place, lastPlayed = f.LastPlayed,
        }).ToArray(),
        moments = Moments.Of(p).Select(c => new { scene = c.Scene, at = c.At, still = Moments.Still(c) }).ToArray(),
        cover = Moments.Cover(p)?.Scene,
        achievement = Achievements.Of(p) is var ach && ach.Where(e => e.At != null).OrderByDescending(e => e.At).FirstOrDefault() is { } last
            ? new { name = last.Name, description = last.Description, at = last.At, source = Achievements.SourceName(p, last.Source), done = ach.Count(e => e.At != null), total = ach.Count }
            : null,
        achievements = new
        {
            done = ach.Count(e => e.At != null), total = ach.Count,
            recent = ach.Where(e => e.At != null).OrderByDescending(e => e.At).Take(3).Select(e => new { name = e.Name, at = e.At }).ToArray(),
        },
        copies = Backups.Of(p).Select(c => new { name = Path.GetFileName(c.Path), at = c.At, bytes = c.Bytes }).ToArray(),
    };

    private static string Picture(string path, bool inline)
    {
        if (path == null)
            return null;
        try { return "data:image/png;base64," + Convert.ToBase64String(File.ReadAllBytes(path)); }
        catch (IOException) { return null; }
    }

    /// <summary>The tests' pages: the state as a script (window.TF_MOCK_STATE = ...), pictures inline.</summary>
    public static void Dump(string path)
    {
        string options = "null";
        try
        {
            if (ProfileStore.Selected != null)
                options = GameOptions.Read(ProfileStore.Selected).ToJsonString();
        }
        catch (Exception) { }
        File.WriteAllText(path, "window.TF_MOCK_STATE = " + JsonSerializer.Serialize(Of(null, true), Json) + ";\nwindow.TF_MOCK_OPTIONS = " + options + ";\n");
    }
}
