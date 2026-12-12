using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Triforge.Launcher.Model;

/// <summary>
/// A profile's achievements: every one the game knows (its saves\achievements.json, written by the game as it runs:
/// the game's own set and its mods'), each with what its game files did (saves\fileN.achievements.json: when, the
/// progress, earned clean). Unlocked when one of its game files unlocked it (the earliest), the progress the best.
/// </summary>
public static class Achievements
{
    public sealed class Entry
    {
        public string Id { get; init; }
        public string Source { get; init; }
        public string Name { get; init; }
        public string Description { get; init; }
        public bool Hidden { get; init; }
        public int Goal { get; init; }
        public DateTime? At { get; set; }
        public int Progress { get; set; }
        public bool Clean { get; set; }
        public List<int> Files { get; } = new();
    }

    private sealed record Def(string id, string source, string name, string description, bool hidden, int goal);

    public static List<Entry> Of(Profile p)
    {
        var list = new List<Entry>();
        var byId = new Dictionary<string, Entry>(StringComparer.Ordinal);
        try
        {
            string cat = Path.Combine(p.SavesFolder, "achievements.json");
            if (File.Exists(cat))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(cat));
                foreach (var a in doc.RootElement.GetProperty("achievements").EnumerateArray())
                {
                    var e = new Entry
                    {
                        Id = a.GetProperty("id").GetString(), Source = a.GetProperty("source").GetString(), Name = a.GetProperty("name").GetString(),
                        Description = a.GetProperty("description").GetString(), Hidden = a.GetProperty("hidden").GetBoolean(), Goal = a.GetProperty("goal").GetInt32(),
                    };
                    list.Add(e);
                    byId[e.Id] = e;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or KeyNotFoundException or InvalidOperationException) { }
        for (int file = 1; file <= 3; file++)
        {
            string path = Path.Combine(p.SavesFolder, $"file{file}.achievements.json");
            try
            {
                if (!File.Exists(path))
                    continue;
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                var root = doc.RootElement.TryGetProperty("Achievements", out var a) ? a : doc.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                    continue;
                foreach (var kv in root.EnumerateObject())
                {
                    if (!byId.TryGetValue(kv.Name, out var e))
                    {
                        // known by a game file only (a mod not played since): its id stands for its name
                        int dot = kv.Name.IndexOf('.');
                        e = new Entry { Id = kv.Name, Source = dot > 0 ? kv.Name[..dot] : "game", Name = dot > 0 ? kv.Name[(dot + 1)..] : kv.Name, Description = "" };
                        list.Add(e);
                        byId[e.Id] = e;
                    }
                    DateTime? at = kv.Value.TryGetProperty("At", out var t) && t.ValueKind == JsonValueKind.String && t.TryGetDateTime(out var d) ? d : null;
                    int progress = kv.Value.TryGetProperty("Progress", out var pr) && pr.ValueKind == JsonValueKind.Number ? pr.GetInt32() : 0;
                    bool clean = kv.Value.TryGetProperty("Clean", out var c) && c.ValueKind == JsonValueKind.True;
                    if (at != null)
                    {
                        if (e.At == null || at < e.At)
                        {
                            e.At = at;
                            e.Clean = clean;
                        }
                        e.Files.Add(file);
                    }
                    e.Progress = Math.Max(e.Progress, progress);
                }
            }
            catch (Exception ex) when (ex is IOException or JsonException or InvalidOperationException) { }
        }
        return list;
    }

    /// <summary>The name of a source: the original game, or a mod's (from the profile's mods, the library, its id).</summary>
    public static string SourceName(Profile p, string source)
    {
        if (source == "game")
            return "A Link to the Past";
        return p.Mods.FirstOrDefault(m => string.Equals(m.Id, source, StringComparison.OrdinalIgnoreCase))?.Name
               ?? Library.Find(source)?.Name ?? source;
    }
}
