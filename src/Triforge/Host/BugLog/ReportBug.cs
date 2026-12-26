using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using Triforge.Diagnostics;
using Triforge.Engine.Play;
using Triforge.Engine.Settings;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// A bug reported by the player: the moment is marked while they play (a button, or the pause menu) and they play on. When
/// the game closes, and only if something was marked, the session opens at that moment (<see cref="ReplayPlayer"/>): they
/// move to where the bug is and report it. From the pause menu it can be done at once. Each moment has a report of its own: described
/// by the player (<see cref="DescribeScreen"/>), it is two files kept where they
/// choose, a text to read and a replay of the minutes around the moment; then how to post them.
/// </summary>
internal static class ReportBug
{
    private const string kInvite = "https://discord.gg/Xtc8v82gmz", kChannel = "#bug-reports";
    private const int kBefore = 2 * 60 * 60, kAfter = 30 * 60;   // frames of the game around the moment

    private static Action s_quit;            // the game closes: the marks are shown, then this
    private static bool s_asked;
    private static ReplayRecording s_game;   // the session shown
    private static long[] s_all = Array.Empty<long>();   // the moments marked, reported or not
    private static int s_mark;               // the one shown
    private static readonly List<string> s_kept = new();   // the reports kept since: their files, told together at the end
    private static string s_said;            // over the game
    private static long s_saidUntil;
    private static bool s_hud;
    private static bool s_beginning;   // a game is about to be played: its first frame is still to come

    // ---------------------------------------------------------------- while playing

    /// <summary>The button: one press, a line that says it, and the game goes on.</summary>
    public static void Mark()
    {
        bool marked = BugLog.MarkNow(out string why);
        (s_said, s_saidUntil) = (marked ? EngineTexts.ReportMarked.Text : why, Environment.TickCount64 + (marked ? 2000 : 5000));
        if (s_hud)
            return;
        s_hud = true;
        UiScreens.AddHud(p =>
        {
            if (Environment.TickCount64 < s_saidUntil && !UiScreens.IsOpen)
                ReplayPlayer.Say(p, s_said);
        });
    }

    /// <summary>The pause menu's line.</summary>
    public static void MarkFromMenu()
    {
        if (!BugLog.MarkNow(out string why))
        {
            Refuse(why);
            return;
        }
        long at = BugLog.Marks[^1];
        UiScreens.Open(new ConfirmScreen(new Question(EngineTexts.ReportMarked, EngineTexts.ReportMarkedText, Array.Empty<(string, string)>(), EngineTexts.ReportNow, EngineTexts.ReportPlayOn)
        {
            OnNo = UiScreens.CloseAll,
        }, () => Send(at, () => BugLog.Unmark(at))));
    }

    /// <summary>
    /// The first time a game is played, once: how to mark a moment. On the first frame the player has Link, before anything can happen
    /// to him; never later in a game (the log turned on in the options), it waits for the next one begun.
    /// </summary>
    public static void TellOnce()
    {
        var system = SettingsStore.General.System;
        if (system.BugReportsTold)
            return;
        if (Ram.main_module_index <= 5)   // (the title, the game files, one being loaded)
            s_beginning = true;
        if (!s_beginning || Ram.main_module_index is not (7 or 9) || Ram.submodule_index != 0)
            return;
        s_beginning = false;
        if (!system.BugLog || ZeldaRtl.ForeignGame || UiScreens.IsOpen || Api.ModScreens.Instance.IsOpen)
            return;
        system.BugReportsTold = true;
        SettingsStore.Save();
        static string Names(InputBinding[] inputs) => string.Join(" + ", inputs.Where(b => !b.IsNone).Select(b => b.DisplayName));
        string key = Names(InputBindings.MarkInputs(keyboard: true)), pad = Names(InputBindings.MarkInputs(keyboard: false)), line = EngineTexts.PauseReport.Text;
        string how = TouchPad.Touching ? EngineTexts.ReportFirstTouch.Format(line)
            : key != "" && pad != "" ? EngineTexts.ReportFirstBoth.Format(key, pad, Names(InputBindings.MenuInputs(keyboard: false)), line)
            : key + pad != "" ? EngineTexts.ReportFirstOne.Format(key + pad, line) : EngineTexts.ReportFirstMenu.Format(line);
        UiScreens.Open(new ConfirmScreen(new Question(EngineTexts.ReportFirst, $"{EngineTexts.ReportFirstText}\n\n{EngineTexts.ReportFirstHow}\n{how}", Array.Empty<(string, string)>(), null, "OK")
        {
            ReadFor = 1,   // (the buttons that chose the game file may still be pressed)
        }, () => { }));
    }

    // ---------------------------------------------------------------- the game closes

    /// <summary>The marked moments are being shown: the game closes after them.</summary>
    public static bool Closing => s_quit != null && ReplayPlayer.Active;

    /// <summary>
    /// The player closes the game: true, it asks first (once), as moments were marked. <paramref name="save"/> writes what
    /// closing the game writes, before another game is in its place; <paramref name="quit"/> closes it.
    /// </summary>
    public static bool AskFirst(Action save, Action quit)
    {
        int n = BugLog.Marks.Count;
        if (n == 0 || s_asked)
            return false;
        s_asked = true;
        UiScreens.Open(new ConfirmScreen(new Question(n == 1 ? EngineTexts.ReportAskOne : EngineTexts.ReportAskMany.Format(n), EngineTexts.ReportAskText.Format(EngineTexts.ReportThis), Array.Empty<(string, string)>(), EngineTexts.ReportShow, EngineTexts.ReportQuit)
        {
            YesFirst = true, OnNo = quit, OnBack = () => s_asked = false,   // (back to the game: asked again when it closes)
        }, () =>
        {
            save();
            Show(quit);
        }));
        return true;
    }

    private static void Show(Action quit)
    {
        (_, s_game) = BugLog.Session();
        s_game?.Parts.RemoveAll(p => p.Frames.Count == 0);
        if (s_game == null || s_game.Parts.Count == 0)   // (marked on the title: nothing to show)
        {
            Send(BugLog.Marks[^1], quit);
            return;
        }
        s_quit = quit;
        s_mark = 0;
        s_all = BugLog.Marks.ToArray();
        s_kept.Clear();
        ReplayPlayer.Open(BugLog.ReplayName, s_game, BugReport.Told(s_game.Lines), s_game.IndexOf(BugLog.Marks[0]), paused: true);
        Move();
    }

    private static void Move(bool kept = false)
    {
        ReplayPlayer.Paused = true;
        ReplayPlayer.Seek(s_game.IndexOf(BugLog.Marks[s_mark]));
        ReplayControls.Say((kept ? EngineTexts.ReportMoveNext : EngineTexts.ReportMove).Format(EngineTexts.ReportThis), 10);
    }

    /// <summary>"Report 1/2": which of the marked moments is shown; "" when none is.</summary>
    public static string Count => Closing && s_mark < BugLog.Marks.Count ? EngineTexts.ReportCount.Format(Array.IndexOf(s_all, BugLog.Marks[s_mark]) + 1, s_all.Length) : "";

    public static void Next()
    {
        s_mark = (s_mark + 1) % BugLog.Marks.Count;
        Move();
    }

    /// <summary>The marks left are not reported. Those that were still have to be posted.</summary>
    public static void Quit()
    {
        if (s_kept.Count == 0)
            s_quit();
        else
            Post(s_kept, s_quit);
    }

    /// <summary>The moment shown is reported, then the next one marked is shown by itself. After the last: how to post them, and the game closes.</summary>
    public static void SendThis()
    {
        ReplayPlayer.Paused = true;
        if (ReplayPlayer.Done != ReplayPlayer.Target || ReplayPlayer.SessionFrame(ReplayPlayer.Target) is not { } at)   // (still on the way there: the text tells the game as it is)
            return;
        Send(at, () =>
        {
            BugLog.Unmark(BugLog.Marks[s_mark]);
            if (BugLog.Marks.Count == 0)
            {
                s_quit();
                return;
            }
            s_mark %= BugLog.Marks.Count;
            Move(kept: true);
        });
    }

    // ---------------------------------------------------------------- the files

    private static void Refuse(string why)
    {
        GameLog.Log($"[BUGLOG] no report: {why}");
        UiScreens.Open(new ConfirmScreen(new Question(EngineTexts.ReportNone, why, Array.Empty<(string, string)>(), null, EngineTexts.PauseBack), () => { }));
    }

    // The session around that frame of it, described then kept by the player; then what they do with it.
    private static void Send(long at, Action then) => UiScreens.Open(new DescribeScreen((name, what) => Make(at, name, what, then)));

    private static void Make(long at, string title, string what, Action then)
    {
        var (log, game) = BugLog.Session();
        if (log == null)
        {
            Refuse(EngineTexts.ReportStopped);
            return;
        }
        byte[] replay = null;
        if (game?.Cut(at - kBefore, at + kAfter) is { } cut)
        {
            cut.Lines.AddRange(Around(game.Lines, cut.Parts[0].From, at + kAfter));
            cut.Lines.Add(new JsonObject { ["kind"] = "mark", ["frame"] = at, ["reported"] = true, ["name"] = title, ["description"] = what }.ToJsonString(BugLog.Json));   // (the last mark: it opens there)
            replay = cut.ToBytes();
        }
        string name = $"bug-report-{ForFile(title)}{DateTime.Now:yyyy-MM-dd-HH-mm-ss}";
        byte[] read = Encoding.UTF8.GetBytes(ReportText.Of(log, title, what, replay == null ? null : name + ".tfreplay", at, at + kAfter));
        if (SystemFiles.Keep != null)   // (a phone: the system's own screen, once a file)
        {
            Api.PlayerFiles.Instance.Keep(name + ".txt", read, first =>
            {
                if (replay == null)
                    Kept(first, then);
                else
                    Api.PlayerFiles.Instance.Keep(name + ".tfreplay", replay, second => Kept($"{first}, {second}", then));
            });
            return;
        }
        Modding.FilesScreen files = null;
        files = new Modding.FilesScreen(name + ".txt", read, kept =>
        {
            string file = Path.Combine(files.Folder, kept), beside = Path.ChangeExtension(file, ".tfreplay");
            try
            {
                if (replay != null)
                    File.WriteAllBytes(beside, replay);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                GameLog.Log($"[BUGLOG] the replay was not kept: {ex.Message}");
                replay = null;
            }
            Kept(replay == null ? file : $"{file}, {Path.GetFileName(beside)}", then);
        });
        UiScreens.Open(files);
    }

    // A report's name in its files': "crystal-switch-".
    private static string ForFile(string title)
    {
        string s = string.Join('-', new string(title.Select(c => char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : ' ').ToArray()).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return s == "" ? "" : (s.Length > 40 ? s[..40].TrimEnd('-') : s) + "-";
    }

    // The log's lines of those frames, and the setup and the errors before them.
    private static IEnumerable<string> Around(List<string> lines, long from, long to)
    {
        const string kFrame = "\"frame\":";
        long frame = 0;
        foreach (string line in lines)
        {
            int i = line.IndexOf(kFrame, StringComparison.Ordinal);
            if (i >= 0)
            {
                int end = i += kFrame.Length;
                while (end < line.Length && char.IsAsciiDigit(line[end]))
                    end++;
                if (long.TryParse(line.AsSpan(i, end - i), out long n))
                    frame = n;
            }
            if (frame > to)
                yield break;
            if (frame >= from || line.StartsWith("{\"kind\":\"setup\"", StringComparison.Ordinal) || line.Contains("\"error\":true", StringComparison.Ordinal))
                yield return line;
        }
    }

    private static void Kept(string file, Action then)
    {
        GameLog.Log("[BUGLOG] a report was kept");
        DescribeScreen.Forget();
        if (!Closing)
        {
            Post(new[] { file }, then);
            return;
        }
        s_kept.Add(file);
        if (BugLog.Marks.Count > 1)
            then();
        else
            Post(s_kept, then);
    }

    // What is left to the player: it stays there while they go to Discord.
    private static void Post(IReadOnlyList<string> kept, Action then, bool opened = false)
    {
        bool many = kept.Count > 1;
        var steps = new[]
        {
            ("1", EngineTexts.ReportJoin.Format(kInvite)),
            ("2", (many ? EngineTexts.ReportWriteMany : EngineTexts.ReportWrite).Format(kChannel)),
            ("3", many ? EngineTexts.ReportAttachMany.Format(string.Join(", ", kept.Select(Where).Distinct())) : EngineTexts.ReportAttach.Format(kept[0])),
        };
        var question = new Question(many ? EngineTexts.ReportTitleMany.Format(kept.Count) : EngineTexts.ReportTitle,
            opened ? EngineTexts.ReportOpened : many ? EngineTexts.ReportTextMany : EngineTexts.ReportText, steps, EngineTexts.ReportOpen, EngineTexts.ReportDone) { YesFirst = !opened, OnNo = then };
        UiScreens.Open(new ConfirmScreen(question, () =>
        {
            Clipboard.Text = kInvite;
            try { Process.Start(new ProcessStartInfo(kInvite) { UseShellExecute = true })?.Dispose(); }
            catch (Exception ex) { GameLog.Log($"[BUGLOG] the invite was not opened: {ex.Message}"); }   // (no browser: the link is copied)
            Post(kept, then, opened: true);
        }));
    }

    // The folder of a report's files, or the files where the system tells no folder (a phone).
    private static string Where(string files) => Path.GetDirectoryName(files.Split(".txt, ")[0]) is { Length: > 0 } folder ? folder : files;
}
