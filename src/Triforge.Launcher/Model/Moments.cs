using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;

namespace Triforge.Launcher.Model;

/// <summary>
/// A profile's clips of its own game (the game takes them while it is played: saves\moments\&lt;scene&gt;.tfclip, a zip
/// with clip.json and its pictures as JPEG), and the title screen of its game data (filmed when the ROM was added).
/// The profile's picture is one of them (its cover): the newest of its own by default, its game data's title while it
/// has none.
/// </summary>
public static class Moments
{
    public sealed record Clip(string Scene, DateTime At, string File);

    public static string FolderOf(Profile p) => Path.Combine(p.SavesFolder, "moments");

    /// <summary>The scene name of a game data's title screen.</summary>
    public const string TitleScene = "title";

    /// <summary>The profile's clips, newest first, then its game data's title screen.</summary>
    public static IReadOnlyList<Clip> Of(Profile p)
    {
        string dir = FolderOf(p);
        var own = Directory.Exists(dir)
            ? Directory.GetFiles(dir, "*.tfclip").Select(f => new Clip(Path.GetFileNameWithoutExtension(f), File.GetLastWriteTime(f), f))
                .Where(c => c.Scene != TitleScene).OrderByDescending(c => c.At).ToList()
            : new List<Clip>();
        if (Title(GameData.Of(p) ?? GameData.All().FirstOrDefault()) is { } title)
            own.Add(title);
        return own;
    }

    /// <summary>A game data's title screen, or null when it was not filmed.</summary>
    public static Clip Title(GameData.Entry e) =>
        e != null && File.Exists(e.TitleClipPath) ? new Clip(TitleScene, File.GetLastWriteTime(e.TitleClipPath), e.TitleClipPath) : null;

    /// <summary>The profile's picture: its chosen clip, else its newest, else its game data's title, or null.</summary>
    public static Clip Cover(Profile p)
    {
        var all = Of(p);
        return all.FirstOrDefault(c => c.Scene == p.Cover) ?? all.FirstOrDefault();
    }

    /// <summary>One picture of a clip (its middle one) as a data: address, or null.</summary>
    public static string Still(Clip c)
    {
        try
        {
            using var zip = ZipFile.OpenRead(c.File);
            var pics = zip.Entries.Where(e => e.Name.EndsWith(".jpg", StringComparison.Ordinal)).OrderBy(e => e.Name, StringComparer.Ordinal).ToList();
            if (pics.Count == 0)
                return null;
            return Data(pics[pics.Count / 2]);
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException) { return null; }
    }

    /// <summary>A whole clip: its pictures a second, its size, its pictures as data: addresses.</summary>
    public static object Read(Clip c)
    {
        using var zip = ZipFile.OpenRead(c.File);
        int fps = 20, w = 480, h = 270;
        if (zip.GetEntry("clip.json") is { } info)
        {
            using var s = info.Open();
            using var doc = JsonDocument.Parse(s);
            if (doc.RootElement.TryGetProperty("fps", out var f)) fps = f.GetInt32();
            if (doc.RootElement.TryGetProperty("width", out var ww)) w = ww.GetInt32();
            if (doc.RootElement.TryGetProperty("height", out var hh)) h = hh.GetInt32();
        }
        var frames = zip.Entries.Where(e => e.Name.EndsWith(".jpg", StringComparison.Ordinal)).OrderBy(e => e.Name, StringComparer.Ordinal).Select(Data).ToArray();
        return new { scene = c.Scene, fps, width = w, height = h, frames };
    }

    private static string Data(ZipArchiveEntry e)
    {
        using var s = e.Open();
        using var m = new MemoryStream();
        s.CopyTo(m);
        return "data:image/jpeg;base64," + Convert.ToBase64String(m.ToArray());
    }
}
