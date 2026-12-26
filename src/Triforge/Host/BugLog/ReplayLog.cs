using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Triforge.Api;
using Triforge.Diagnostics;
using Triforge.Modding;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// A replay played with nobody watching, for a program or a test: --bug-log FILE --TF_BUGLOG=9999,fast --TF_REPLAYLOG=FOLDER
/// writes two files of JSON lines there, then the game quits.
/// <list type="bullet">
/// <item>recorded.jsonl: what the player's game told (<see cref="BugLog"/>'s lines);</item>
/// <item>replayed.jsonl: what this one does with the same buttons, with the same frame numbers: "code" (each frame's changes),
/// "second" (all of what Link has and the sprites around, each second), "log" (the two logs) and "end".</item>
/// </list>
/// Nothing in it changes from one run to the next: two builds are compared by comparing their files.
/// </summary>
internal static class ReplayLog
{
    private static StreamWriter s_file;
    private static readonly MemoryChanges s_changes = new();
    private static long s_frame;
    private static int s_buttons, s_last;

    public static bool On => s_file != null;

    /// <summary>The replay is about to be opened.</summary>
    public static void Begin(List<string> recorded)
    {
        if (LaunchArgs.Get("TF_REPLAYLOG") is not { Length: > 0 } folder || On)
            return;
        Directory.CreateDirectory(folder);
        File.WriteAllLines(Path.Combine(folder, "recorded.jsonl"), recorded);
        s_file = new StreamWriter(Path.Combine(folder, "replayed.jsonl"), append: false, new UTF8Encoding(false)) { NewLine = "\n" };
        GameLog.Written += line => Line("game", line, null, line.StartsWith("[ERROR]", StringComparison.Ordinal));
        ModLog.Written += (source, level, message, detail) => Line(source, message, detail, level == ModLogLevel.Error);
    }

    /// <summary>A frame of it was played.</summary>
    /// <param name="frame">its number in the player's session</param>
    /// <param name="last">the replay ends with it</param>
    /// <param name="same">null: no second could be checked; else every one was as recorded</param>
    public static void Played(long frame, int buttons, bool last, bool? same)
    {
        if (!On)
            return;
        s_frame = frame;
        s_buttons |= buttons;
        string did = s_changes.Take();
        if (did != null || buttons != s_last)
        {
            var o = new JsonObject { ["kind"] = "code", ["frame"] = frame };
            if (buttons != s_last)
                o["buttons"] = JoypadButtons.Names(buttons);
            if (did != null)
                o["did"] = did;
            Tell(o);
        }
        s_last = buttons;
        if (frame % 60 == 0 || last)
        {
            var o = new JsonObject { ["kind"] = "second", ["frame"] = frame };
            foreach (var (name, value) in BugLog.Now().AsObject())
                if (name is not ("frame" or "time"))
                    o[name] = value?.DeepClone();
            o["buttons"] = JoypadButtons.Names(s_buttons);
            Tell(o);
            s_buttons = 0;
        }
        if (!last)
            return;
        Tell(new JsonObject { ["kind"] = "end", ["frame"] = frame, ["same"] = same });
        s_file.Dispose();
        s_file = null;
        GameHost.Services.Quit();
    }

    private static void Line(string from, string text, string detail, bool error)
    {
        if (text.Contains("[RENDER]", StringComparison.Ordinal))   // (a test of the picture, at a time of its own)
            return;
        var o = new JsonObject { ["kind"] = "log", ["frame"] = s_frame };
        if (error)
            o["error"] = true;
        o["from"] = from;
        o["text"] = text;
        if (error && detail != null)
            o["detail"] = detail;
        Tell(o);
    }

    private static void Tell(JsonObject o)
    {
        lock (s_changes)
            s_file?.WriteLine(o.ToJsonString(BugLog.Json));
    }
}
