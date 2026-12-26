using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using Triforge.Api;
using Triforge.Diagnostics;
using Triforge.Engine.Settings;
using Triforge.Modding;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// The whole session, kept (unless the option is off) in the profile (bug-log.jsonl) for a bug report: nothing to turn on or to press. The
/// file grows as the game is played, and is read by a person or a program: a JSON object a line, its "kind" first.
/// <list type="bullet">
/// <item>"log": a line of the two logs, "error" when it is one;</item>
/// <item>"setup": the graphics card, the mods and their settings, the options (again when they change);</item>
/// <item>"gameFile": what a mod keeps with the game file (a randomizer's seed);</item>
/// <item>"second": the place, Link and the buttons, a line a second;</item>
/// <item>"code": what each frame's code changed (<see cref="MemoryChanges"/>) and the buttons, when they changed;</item>
/// <item>"mark": the player saw a bug and marked the moment;</item>
/// <item>"now": all of what Link has and the sprites around, when the game is paused or ends ("why");</item>
/// </list>
/// Beside it, bug-log.tfreplay is the game itself (<see cref="SessionReplay"/>), that <see cref="BugReport"/> plays again
/// from any moment. The next session is written over it; one that stopped without being closed (a crash) is kept as
/// bug-log-previous until a later one is closed. It only reads the game.
/// </summary>
internal static partial class BugLog
{
    public const string FileName = "bug-log.jsonl", PreviousName = "bug-log-previous.jsonl";
    public const string ReplayName = "bug-log.tfreplay", PreviousReplayName = "bug-log-previous.tfreplay";

    /// <summary>Raised when what a reader knows changes its meaning or goes away.</summary>
    public const int Format = 3;
    /// <summary>What a bug log begins with.</summary>
    public const string Mark = "{\"kind\":\"Triforge bug log\"";

    private const int kSecond = 60;                // game frames
    private const int kWriteEvery = 5 * kSecond;
    private const int kSetupEvery = 60 * kSecond;
    private const long kLargest = 32L << 20;       // bytes: a new file is begun (hours of play)
    private const int kLongest = 600, kLongestError = 4000, kLongestSettings = 8000;
    private const int kMostLines = 100;            // of the logs, in a second
    private const int kNoAnswer = 5000;            // milliseconds

    private static readonly object s_lock = new();       // the file changed for another, the logs' lines (from any thread)
    private static readonly MemoryChanges s_changes = new();
    private static SessionFile s_file;
    private static SessionReplay s_game;
    private static string s_started;                     // the session
    private static bool s_ownPrevious;                   // the previous files are its own too
    private static string s_setup;                       // the last one told
    private static long s_frame, s_alive, s_lineSecond;
    private static int s_lines, s_linesLeftOut;
    private static int s_lastButtons, s_buttons;         // the last frame's; those held since the last second's line
    private static bool s_asked;                         // the setup may have changed (the game was paused, a game file was opened)
    private static volatile bool s_on;

    /// <summary>How it is written.</summary>
    public static readonly JsonSerializerOptions Json = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,   // (a file, never put in a page: its letters as they are)
        Converters = { new JsonStringEnumConverter() },
    };

    /// <summary>From now on (before the mods load: their errors are in it). Not in a run nobody sees, made beside the player's game.</summary>
    public static void Start()
    {
        if (s_on || HiddenRun.Active)
            return;
        s_on = true;
        if (Wanted)
            NewFile();
        GameLog.Written += line =>
        {
            if (!line.Contains("[RENDER]", StringComparison.Ordinal))   // (a test of the picture, again and again)
                Line("game", line, null, error: line.StartsWith("[ERROR]", StringComparison.Ordinal) || line.Contains(" CRASH: ", StringComparison.Ordinal));
        };
        SettingsStore.Applied += () => s_asked = true;   // (a game file opened has its own options, not the title's)
        ModLog.Written += (source, level, message, detail) => Line(source, message, detail, level == ModLogLevel.Error);
        Alive();
        new Thread(Watch) { IsBackground = true, Name = "BugLog" }.Start();
    }

    private static bool Wanted => SettingsStore.General.System.BugLog;

    private static void CloseFiles()
    {
        s_file?.Flush(2000);
        s_file?.Close();
        s_game?.Close();
        lock (s_lock)
            (s_file, s_game) = (null, null);
    }

    // The last line of a session closed by the player.
    private const string kClosed = "{\"kind\":\"closed\"}";

    /// <summary>The game was closed as it should: what was marked was asked about, and the next session is written over this one.</summary>
    public static void Closed()
    {
        s_file?.AddLine(kClosed);
        CloseFiles();
    }

    // The files begun, over those of a session that was closed. A session that stopped by itself, or the first part of a long
    // one, is kept beside them.
    private static void NewFile()
    {
        CloseFiles();
        s_ownPrevious = false;
        string file = PathOf(FileName), replay = PathOf(ReplayName);
        try
        {
            if (File.Exists(file) && File.ReadLines(file).Any(l => l.StartsWith("{\"kind\":\"second\"", StringComparison.Ordinal) && l.Contains("\"place\":", StringComparison.Ordinal)))   // (not a start with no game played)
            {
                if (s_started == null && File.ReadLines(file).Last() == kClosed)
                {
                    File.Delete(PathOf(PreviousName));
                    File.Delete(PathOf(PreviousReplayName));
                }
                else
                {
                    File.Move(file, PathOf(PreviousName), overwrite: true);
                    if (File.Exists(replay))
                    {
                        File.Move(replay, PathOf(PreviousReplayName), overwrite: true);
                        s_ownPrevious = s_started != null;
                    }
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        s_started ??= DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        lock (s_lock)
        {
            s_file = new SessionFile(file);
            s_game = new SessionReplay(replay, new(CrashReport.Version, s_started, CrashReport.System));
        }
        s_file.AddLine($"{Mark},\"format\":{Format},\"started\":{Quoted(s_started)},\"triforge\":{Quoted(CrashReport.Version)},\"moddingApi\":{Quoted(ModApi.Version.ToString())},\"system\":{Quoted(CrashReport.System)}}}");
        s_setup = null;
        s_told.Clear();
    }

    /// <summary>The program goes round.</summary>
    public static void Alive() => Volatile.Write(ref s_alive, Environment.TickCount64);

    // The game that no longer answers: said from here, once (closed by the player, it would not say so itself).
    private static void Watch()
    {
        for (long told = 0; ;)
        {
            Thread.Sleep(1000);
            long alive = Volatile.Read(ref s_alive);
            if (Environment.TickCount64 - alive < kNoAnswer || alive == told || s_frame == 0)   // (0: it still loads)
                continue;
            told = alive;
            try { WriteNow("the game did not answer"); }
            catch (Exception) { }   // (read while the game's thread may still change it)
        }
    }

    // A replay or a bug report is played: not the player's game, the log waits.
    private static bool Waits => !s_on || !Wanted || s_file == null || ZeldaRtl.ForeignGame || Engine.Play.Replay.Playing;

    /// <summary>A game frame is about to be played with those buttons.</summary>
    public static void Before(int buttons)
    {
        // (the option turned on or off)
        if (s_on && Wanted != (s_file != null))
        {
            if (Wanted)
                NewFile();
            else
                CloseFiles();
        }
        if (Waits)
            return;
        try
        {
            if (Math.Max(s_file.Size, s_game.Size) > kLargest)
                NewFile();
            // (the first time, on the title: all that takes long then is done there)
            if (s_setup == null || s_asked)
                Setup();
            s_game.Before(s_frame, buttons);
        }
        catch (Exception ex) { Stop(ex); }
    }

    // Its own error is never the game's: it is logged, and the log stops there.
    private static void Stop(Exception ex)
    {
        s_on = false;
        GameLog.LogError($"[BUGLOG] stopped: {ex}");
    }

    /// <summary>It was played.</summary>
    public static void After(int buttons)
    {
        if (Waits)
        {
            if (s_on)
                s_game?.Stop();
            s_changes.Restart();
            return;
        }
        try { Played(buttons); }
        catch (Exception ex) { Stop(ex); }
    }

    private static void Played(int buttons)
    {
        s_game.After();
        s_frame++;
        s_buttons |= buttons;
        string did = s_changes.Take();
        if (did != null || buttons != s_lastButtons)
            Tell(new Lazy<string>($"{{\"kind\":\"code\",\"frame\":{s_frame}{(buttons == s_lastButtons ? "" : $",\"buttons\":\"{JoypadButtons.Names(buttons)}\"")}{(did == null ? "" : $",\"did\":\"{did}\"")}}}"));
        s_lastButtons = buttons;
        if (s_frame % kSecond == 0)
        {
            var second = Play();
            Tell("second", o => Into(o, second));
            s_buttons = 0;
        }
        if (s_frame % kWriteEvery == 0)
            s_game.Write();
        if (s_frame % kSetupEvery == kSecond / 2)   // (not in a frame that has more to do)
            ModsGameFiles();
    }

    // What the game is played with, when it is not as last told; the frames after it have a state of their own.
    private static void Setup()
    {
        s_asked = false;
        var setup = new JsonObject();
        Put(setup, "graphics", () => CrashReport.Graphics);
        Put(setup, "gameVersion", () => GameCode.Revision.Label);
        Put(setup, "mods", Mods);
        Put(setup, "options", Options);
        Put(setup, "gameFileOptions", () => JsonSerializer.SerializeToNode(SettingsStore.Current, Json));
        var same = Engine.Play.SessionFingerprint.Current();   // (what a game must share to play it again exactly)
        Put(setup, "same", () => JsonSerializer.SerializeToNode(same));
        string text = setup.ToJsonString(Json);
        if (text == s_setup)
            return;
        s_setup = text;
        s_game.Setup(new(same, SettingsStore.Current, Modding.ModLoader.Entries.Where(e => e.Loaded).Select(e => $"{e.Mod.Name} {e.Mod.Version}").ToArray(), GameCode.Revision.Label));
        Tell("setup", o => Into(o, setup));
    }

    /// <summary>The game is paused, or goes on under a screen: what it is doing now is told (it does not wait).</summary>
    public static void Paused()
    {
        if (Waits || s_frame == 0)
            return;
        s_asked = true;
        Now("paused", null);
    }

    /// <summary>All is in the file before this returns: the game ends, <paramref name="crash"/> the error that ends it (null: none).</summary>
    public static void WriteNow(string why, Exception crash = null)
    {
        if (Waits)
            return;
        Now(why, crash);
        s_file.Flush(5000);
        s_game.Flush(5000);
    }

    private static readonly List<long> s_marks = new();

    /// <summary>The moments the player marked and did not report yet, as frames of the session.</summary>
    public static IReadOnlyList<long> Marks => s_marks;

    /// <summary>The player saw a bug now. False: the session is not kept, and why.</summary>
    public static bool MarkNow(out string why)
    {
        why = !Wanted ? EngineTexts.ReportOff : s_on ? EngineTexts.ReportForeign : EngineTexts.ReportStopped;
        if (Waits)
            return false;
        if (s_marks.Count != 0 && s_frame - s_marks[^1] < 2 * kSecond)   // (pressed twice)
            return true;
        s_marks.Add(s_frame);
        Tell("mark", o => { o["frame"] = s_frame; o["time"] = Time(); o["input"] = Device(); });
        Now("the player marked this moment", null);
        return true;
    }

    /// <summary>It was reported.</summary>
    public static void Unmark(long frame) => s_marks.Remove(frame);

    /// <summary>The session up to this very frame: the log, and the game (null: none was played). A null log: it could not be written.</summary>
    public static (byte[] Log, Engine.Play.ReplayRecording Game) Session()
    {
        try
        {
            if (s_file == null || !s_file.Flush(5000))
                return default;
            s_game.Write();
            // (a long session's files: the one before is its own too)
            byte[] log = SessionFile.Read(PathOf(FileName));
            var games = new List<byte[]>();
            if (s_ownPrevious)
            {
                log = SessionFile.Read(PathOf(PreviousName)).Concat(log).ToArray();
                games.Add(SessionFile.Read(PathOf(PreviousReplayName)));
            }
            if (s_game.Flush(5000))
                games.Add(SessionFile.Read(PathOf(ReplayName)));
            try { return (log, Engine.Play.ReplayFile.Read(Engine.Play.ReplayFile.Join(games))); }
            catch (InvalidDataException ex)   // (still on the title)
            {
                GameLog.Log($"[BUGLOG] no game to play again: {ex.Message}");
                return (log, null);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GameLog.Log($"[BUGLOG] {ex.Message}");
            return default;
        }
    }

    private static void Now(string why, Exception crash)
    {
        try { ModsGameFiles(); }
        catch (Exception) when (crash != null) { }   // (the game stopping halfway)
        Tell("now", o =>
        {
            o["why"] = why;
            o["frame"] = s_frame;
            if (crash != null)
                o["crash"] = crash.ToString();
            Put(o, "game", Now);
        });
        s_game.Write();
    }

    // One value: what cannot be read (the game stopping halfway) is said, the rest is there.
    private static void Put(JsonObject o, string name, Func<JsonNode> value)
    {
        try { o[name] = value(); }
        catch (Exception ex) { o[name] = $"not known ({ex.GetType().Name})"; }
    }

    // A line of the file.
    private static void Tell(string kind, Action<JsonObject> what)
    {
        var o = new JsonObject { ["kind"] = kind };
        what(o);
        Tell(new Lazy<string>(() => Nameless(o).ToJsonString(Json)));
    }

    private static void Tell(Lazy<string> line)
    {
        lock (s_lock)
        {
            s_file?.AddLine(line);
            s_game?.Tell(line);
        }
    }

    private static void Into(JsonObject o, JsonObject values)
    {
        foreach (var (name, value) in values)
            o[name] = value?.DeepClone();
    }

    private static string Quoted(string s) => JsonSerializer.Serialize(s, Json);

    // A folder of a player's own ("C:\Users\name", "/home/name"), wherever it is and however the system shortens it; the
    // player's user name as a folder elsewhere ("D:\name").
    private static readonly Regex s_homes = new(@"(?:[a-z]:)?[\\/]+(?:users|home)[\\/]+[^\\/""'<>|:*?\r\n]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex s_name = Environment.UserName is { Length: > 2 } name
        ? new(@"(?<=[\\/])" + Regex.Escape(name) + @"(?=[\\/""'\s]|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) : null;

    /// <summary>That text without the player's name: a folder that has it is "~".</summary>
    private static string Nameless(string text)
    {
        if (text == null || text.AsSpan().IndexOfAny('/', '\\') < 0)
            return text;
        text = s_homes.Replace(HomeFolder.Hidden(text), "~");
        return s_name?.Replace(text, "~") ?? text;
    }

    // What may be an address on a network, with its port: the other players' are in the logs of a game played together. (Not an
    // assembly's version, written the same.)
    private static readonly Regex s_address = new(@"(?<![\w.:=])(?:\[?[0-9a-f]*(?::[0-9a-f]*){2,}(?:\.\d+){0,3}\]?|(?:\d{1,3}\.){3}\d{1,3})(?![\w.])(?::\d{1,5})?", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>A line of the logs without anybody's name on the computer, nor address on the network.</summary>
    private static string Private(string text) => text == null ? null
        : s_address.Replace(Nameless(text), m => IPEndPoint.TryParse(m.Value, out _) && m.Value != "::" ? "address hidden" : m.Value);

    // The same in all the texts of a line.
    private static JsonNode Nameless(JsonNode n)
    {
        if (n is JsonObject o)
            foreach (string key in o.Select(kv => kv.Key).ToArray())
            {
                if (Nameless(o[key]) is { } other && other != o[key])
                    o[key] = other;
            }
        else if (n is JsonArray list)
            for (int i = 0; i < list.Count; i++)
            {
                if (Nameless(list[i]) is { } other && other != list[i])
                    list[i] = other;
            }
        else if (n is JsonValue v && v.TryGetValue(out string text) && Nameless(text) is var clean && clean != text)
            return JsonValue.Create(clean);
        return n;
    }

    private static string PathOf(string name) => Path.Combine(GameFolders.Profile, name);

    // A line of the game's log or of the mods' (from any thread). Too many in a second are only counted: an error at every frame.
    private static void Line(string from, string text, string detail, bool error)
    {
        if (ReplayPlayer.Active && !ReplayPlayer.Live)
            return;   // (a session looked at again: its errors are there already, and are not this game's)
        long second = s_frame / kSecond;
        int leftOut = 0;
        lock (s_lock)
        {
            if (second != s_lineSecond || s_frame == 0)
                (s_lineSecond, s_lines, leftOut, s_linesLeftOut) = (second, 0, s_linesLeftOut, 0);
            if (++s_lines > kMostLines)
            {
                s_linesLeftOut++;
                return;
            }
        }
        Tell("log", o =>
        {
            o["frame"] = s_frame;
            o["time"] = Time();
            if (error)
                o["error"] = true;
            if (leftOut != 0)
                o["leftOutBefore"] = leftOut;
            o["from"] = from;
            o["text"] = Short(Private(text), kLongest);
            if (error && detail != null)
                o["detail"] = Short(Private(detail), kLongestError);
        });
    }

    private static string Short(string s, int most) => s == null || s.Length <= most ? s : s[..most] + "...";

    private static string Time() => DateTime.Now.ToString("HH:mm:ss");
}
