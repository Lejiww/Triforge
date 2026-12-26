using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace Triforge.Host;

/// <summary>
/// A bug report's text: small and to be read at once, by a person or a program. The game is
/// at that moment: where it is and its values are read from it. The rest is the bug log's own lines: the setup, the errors, then
/// the seconds around it and what the code did just before and after. The Discord's bot reads it: its first line, its
/// titles and the names before the colons stay as they are (docs/wiki/Bug-Reports-and-Replays.md).
/// </summary>
internal static class ReportText
{
    private const int kSeconds = 60, kErrors = 30, kLines = 25, kCodeBefore = 4 * 60, kCodeAfter = 60, kMostCode = 40_000;

    /// <param name="name">the player's for it, "" for none</param>
    /// <param name="what">what happened, in their words</param>
    /// <param name="replay">the name of the file beside it, null: none</param>
    /// <param name="at">the frame the player reports</param>
    /// <param name="to">the last one told</param>
    public static string Of(byte[] log, string name, string what, string replay, long at, long to)
    {
        var lines = new List<JsonElement>();
        using var from = new StreamReader(new MemoryStream(log));
        for (string line; (line = from.ReadLine()) != null;)
            try { lines.Add(JsonDocument.Parse(line).RootElement); }
            catch (JsonException) { }   // (cut while it was written)
        IEnumerable<JsonElement> Kind(string kind) => lines.Where(l => Text(l, "kind") == kind && Frame(l) <= to);
        var head = lines[0];
        var setup = Kind("setup").LastOrDefault();
        string input = Kind("mark").OrderBy(l => Math.Abs(Frame(l) - at)).Select(l => Text(l, "input")).FirstOrDefault();
        using var live = JsonDocument.Parse(BugLog.Now().ToJsonString(BugLog.Json));

        var o = new StringBuilder();
        o.AppendLine("Triforge bug report");
        o.AppendLine();
        o.AppendLine($"Name:     {(name == "" ? "none" : name)}");
        o.AppendLine($"Said:     {what}");
        o.AppendLine();
        o.AppendLine($"Triforge: {Text(head, "triforge")} (modding API {Text(head, "moddingApi")})");
        o.AppendLine($"System:   {Text(head, "system")}");
        o.AppendLine($"Graphics: {Text(setup, "graphics")}");
        o.AppendLine($"Game:     {Text(setup, "gameVersion")}");
        o.AppendLine($"Input:    {input ?? "not known"}");
        if (BugLog.Seed() is { } seed)
            o.AppendLine($"Seed:     {seed}");
        if (replay != null)
            o.AppendLine($"Replay:   {replay}");
        o.AppendLine($"Session:  started {Text(head, "started")}, reported at {TimeSpan.FromSeconds(at / 60):h\\:mm\\:ss} of play (frame {at})");
        o.AppendLine();
        o.AppendLine("Mods");
        var mods = setup.ValueKind == JsonValueKind.Object && setup.TryGetProperty("mods", out var m) && m.ValueKind == JsonValueKind.Array ? m.EnumerateArray().ToList() : new();
        foreach (var mod in mods)
            o.AppendLine($"  {Text(mod, "name") ?? Text(mod, "id")} {Text(mod, "version")} [{Text(mod, "id")}]{(Text(mod, "running") == "true" ? "" : $" - not running: {Text(mod, "problem")}")}");
        if (mods.Count == 0)
            o.AppendLine("  none");
        o.AppendLine();
        o.AppendLine("Options");
        var changed = BugLog.Changed().ToList();
        foreach (var (option, value) in changed)
            o.AppendLine($"  {option}: {value}");
        if (changed.Count == 0)
            o.AppendLine("  none changed");
        o.AppendLine();
        o.AppendLine($"Where (frame {at})");
        foreach (var value in live.RootElement.EnumerateObject())
            if (value.Name is not ("sprites" or "frame" or "time" or "buttons"))
                o.AppendLine($"  {value.Name}: {value.Value}");
        if (live.RootElement.TryGetProperty("sprites", out var sprites))
            foreach (var s in sprites.EnumerateArray())
                o.AppendLine($"  sprite {s}");
        o.AppendLine();
        o.AppendLine("State");
        foreach (var (value, n) in MemoryChanges.NotZero())
            o.AppendLine($"  {value}: 0x{n:X}");
        o.AppendLine();
        var errors = Kind("log").Where(l => l.TryGetProperty("error", out _)).ToList();
        o.AppendLine($"Errors ({errors.Count}{(errors.Count > kErrors ? $", the first and the last {kErrors / 2}" : "")})");
        foreach (var e in errors.Count > kErrors ? errors.Take(kErrors / 2).Concat(errors.TakeLast(kErrors / 2)) : errors)
            o.AppendLine($"  {Line(e)}{(Text(e, "detail") is { } d ? "\n    " + d.Replace("\n", "\n    ") : "")}");
        o.AppendLine();
        o.AppendLine("The logs' last lines");
        foreach (var l in Kind("log").Where(l => !kNoise.Any(n => Text(l, "text")?.Contains(n, StringComparison.Ordinal) == true)).TakeLast(kLines))
            o.AppendLine("  " + Line(l));
        o.AppendLine();
        o.AppendLine("The minute before it, and what followed");
        foreach (var s in Kind("second").Where(s => Frame(s) > at - kSeconds * 60))
            o.AppendLine($"  {Text(s, "time")} frame {Text(s, "frame")}: {Text(s, "place")} {Text(s, "room") ?? Text(s, "area")} x {Text(s, "x")} y {Text(s, "y")}, {Text(s, "module")} {Text(s, "sub")}, {Text(s, "link")}, {Text(s, "hearts")} hearts, {Text(s, "buttons")}");
        o.AppendLine();
        o.AppendLine("What the code did, frame by frame, around it (a value: before>after)");
        var code = new Stack<string>();
        int size = 0;
        foreach (var c in Kind("code").Where(c => Frame(c) > at - kCodeBefore && Frame(c) <= at + kCodeAfter).Reverse())
        {
            string line = $"  {Text(c, "frame")}{(Text(c, "buttons") is { } b ? $" [{b}]" : "")} {Text(c, "did")}";
            if ((size += line.Length) > kMostCode)
                break;
            code.Push(line);
        }
        foreach (string line in code)
            o.AppendLine(line);
        return o.ToString();
    }

    // (the palettes loaded, said once each)
    private static readonly string[] kNoise = { "[ONCE] Palette_", "[ONCE]   first val=" };

    private static long Frame(JsonElement l) => l.TryGetProperty("frame", out var f) && f.TryGetInt64(out long n) ? n : 0;

    private static string Line(JsonElement l) => $"{Text(l, "time")} [{Text(l, "from")}] {Text(l, "text")}";

    private static string Text(JsonElement o, string name) =>
        o.ValueKind == JsonValueKind.Object && o.TryGetProperty(name, out var v) && v.ValueKind != JsonValueKind.Null ? v.ValueKind is JsonValueKind.True or JsonValueKind.False ? v.GetRawText() : v.ToString() : null;
}
