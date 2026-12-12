using System;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace Triforge.Launcher.Model;

/// <summary>
/// The news on the home page: the project's news.json (src/Triforge.Launcher/news.json), the copy inside the program,
/// and the one of the repository online when it can be read (a few seconds at most, kept in LauncherData\news.json
/// for the next start without the internet). The newest of them is shown.
/// </summary>
public static class News
{
    private const string kOnline = "https://raw.githubusercontent.com/Lejiww/Triforge/master/src/Triforge.Launcher/news.json";

    private static string CachePath => Path.Combine(ProfileStore.LauncherFolder, "news.json");

    /// <summary>The items (date, kind, title, text, link), newest first.</summary>
    public static async Task<JsonNode> Read()
    {
        JsonNode best = Parse(Inside());
        var cached = File.Exists(CachePath) ? Parse(SafeRead(CachePath)) : null;
        best = Newer(best, cached);
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(4) };
            string text = await http.GetStringAsync(kOnline);
            var online = Parse(text);
            if (online != null)
            {
                Directory.CreateDirectory(ProfileStore.LauncherFolder);
                File.WriteAllText(CachePath, text);
                best = Newer(best, online);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException) { }
        return best?["items"] ?? new JsonArray();
    }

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

    private static JsonNode Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        try { return JsonNode.Parse(text) is JsonObject o && o["items"] is JsonArray ? o : null; }
        catch (System.Text.Json.JsonException) { return null; }
    }

    // The one whose newest item is the most recent (the same date: the one with more items).
    private static JsonNode Newer(JsonNode a, JsonNode b)
    {
        if (a == null)
            return b;
        if (b == null)
            return a;
        string da = Latest(a), db = Latest(b);
        int c = string.CompareOrdinal(da, db);
        return c > 0 ? a : c < 0 ? b : (a["items"]!.AsArray().Count >= b["items"]!.AsArray().Count ? a : b);
    }

    private static string Latest(JsonNode n)
    {
        string best = "";
        foreach (var it in n["items"]!.AsArray())
            if (it?["date"]?.GetValue<string>() is { } d && string.CompareOrdinal(d, best) > 0)
                best = d;
        return best;
    }
}
