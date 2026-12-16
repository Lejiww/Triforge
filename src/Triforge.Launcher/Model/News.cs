using System;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json.Nodes;

namespace Triforge.Launcher.Model;

/// <summary>
/// The news on the home page and the last version of Triforge announced: news.json of the news' own repository
/// (<see cref="Links.News"/>; --NEWS=&lt;address or file&gt; for the tests), read in a few seconds at most and kept in
/// LauncherData\news.json for the next start without the internet; the copy inside the program
/// (src/Triforge.Launcher/news.json) when neither can be read. The one with the newest item is shown; on the same
/// date the one read last wins (the online copy over the kept one, the kept one over the program's: a correction shows).
/// </summary>
public static class News
{
    /// <summary>What the page is given: the items, newest first, and the newer version when there is one.</summary>
    public sealed record Result(JsonNode Items, Update Update);

    /// <summary>A version of Triforge newer than this launcher's, as the news announce it.</summary>
    public sealed record Update(string Version, string Url, string Notes, string Date);

    private static string CachePath => Path.Combine(ProfileStore.LauncherFolder, "news.json");

    /// <summary>This launcher's own version ("1.0.0").</summary>
    public static string OwnVersion => typeof(News).Assembly.GetName().Version?.ToString(3) ?? "0.0.0";

    public static Result Read()
    {
        JsonNode best = Parse(Inside());
        best = Prefer(best, File.Exists(CachePath) ? Parse(SafeRead(CachePath)) : null);
        string given = LaunchArgs.Get("NEWS");
        try
        {
            string text = Net.Text(string.IsNullOrEmpty(given) ? Links.News : given, 4, 1024 * 1024);
            var online = Parse(text);
            if (online != null)
            {
                if (string.IsNullOrEmpty(given))
                {
                    Directory.CreateDirectory(ProfileStore.LauncherFolder);
                    File.WriteAllText(CachePath, text);
                }
                best = Prefer(best, online);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or UnauthorizedAccessException or InvalidDataException) { }
        return new Result(best?["items"]?.DeepClone() ?? new JsonArray(), UpdateOf(best, OwnVersion));
    }

    /// <summary>The version a news file announces, when it is newer than <paramref name="own"/> and has a web address; else null.</summary>
    public static Update UpdateOf(JsonNode news, string own)
    {
        if (news?["latest"] is not JsonObject l)
            return null;
        string version = Text(l, "version"), url = Text(l, "url");
        if (Versions.Parse(version) is not { } v || Versions.Parse(own) is not { } mine || v <= mine)
            return null;
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme is not ("http" or "https"))
            return null;
        return new Update(v.ToString(3), u.AbsoluteUri, Text(l, "notes"), Text(l, "date"));
    }

    private static string Text(JsonObject o, string key) => o[key] is JsonValue v && v.TryGetValue(out string s) ? s : null;

    private static string Inside()
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("news.json");
        if (s == null)
            return null;
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }

    private static string SafeRead(string path)
    {
        try { return File.ReadAllText(path); }
        catch (IOException) { return null; }
    }

    /// <summary>A news file's text read; null when it is not one.</summary>
    public static JsonNode Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        try { return JsonNode.Parse(text) is JsonObject o && o["items"] is JsonArray ? o : null; }
        catch (System.Text.Json.JsonException) { return null; }
    }

    /// <summary>
    /// Of two news files, the one to show: <paramref name="fresh"/> (read after <paramref name="old"/>, from a source
    /// closer to the repository) unless its newest item is older.
    /// </summary>
    public static JsonNode Prefer(JsonNode old, JsonNode fresh)
    {
        if (old == null)
            return fresh;
        if (fresh == null)
            return old;
        return string.CompareOrdinal(Latest(fresh), Latest(old)) >= 0 ? fresh : old;
    }

    private static string Latest(JsonNode n)
    {
        string best = "";
        foreach (var it in n["items"]!.AsArray())
            if (it is JsonObject o && Text(o, "date") is { } d && string.CompareOrdinal(d, best) > 0)
                best = d;
        if (n["latest"] is JsonObject l && Text(l, "date") is { } ld && string.CompareOrdinal(ld, best) > 0)
            best = ld;
        return best;
    }
}
