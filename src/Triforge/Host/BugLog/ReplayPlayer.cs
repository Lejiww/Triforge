using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Triforge.Diagnostics;
using Triforge.Engine.Play;
using Triforge.Engine.Settings;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// Plays a recording: to any frame of it, at any speed, a frame at a time, and on from any frame with other buttons, the
/// player's (<see cref="PlayFromHere"/>) or chosen ones (<see cref="Step"/>). What is played so takes the place of what
/// followed, is played again like the rest and can be kept; the recording as it was is one press away.
/// The same version, game data, options and mods play the same frames; with others (a mod corrected since) it goes as near
/// as it can, and says from where it differs. <see cref="ReplayControls"/> is its screen.
/// </summary>
internal static class ReplayPlayer
{
    private const int kState = 30 * 60;                   // frames between two states of what is played here
    private const int kKeepEvery = 5 * 60, kKept = 60;    // the states kept in memory, to go back at once
    private const int kFar = 60 * 60;

    public static readonly double[] Speeds = { 0.1, 0.25, 0.5, 1, 2, 4, 8 };

    private static ReplayRecording s_original;
    private static List<ReplayPart> s_parts;              // played now, null: none
    private static BugReport.Story s_story;
    private static int s_part, s_at;                      // the part, and the frames of it played
    private static int s_goal = -1, s_next = -1;          // the frame to run to, unseen; the one asked meanwhile
    private static bool s_live;                           // the player has the game
    private static int s_chosen = -1;                     // the buttons of the next frame, -1: the recording's
    private static int s_parted = -1;                     // the frame where this game was seen to differ, -1: none
    private static int s_editedFrom;                      // the first frame that is not the recording's
    private static bool s_checked;
    private static readonly SortedList<int, (ZeldaRtl.GameSnapshot State, int Parted)> s_kept = new();
    private static double s_hintUntil;
    private static bool s_hud, s_toggle;

    public static string Name { get; private set; }
    public static bool Active => s_parts != null;
    public static bool Live => s_live;
    public static bool Paused { get; set; }
    public static bool Edited { get; private set; }
    public static bool Parted => s_parted >= 0;
    public static int SpeedAt { get; set; } = 3;
    public static double Speed => Active && !s_live ? Speeds[SpeedAt] : 1;
    public static int Total { get; private set; }
    /// <summary>The frames played before now.</summary>
    public static int Done => First(s_part) + s_at;
    /// <summary>The frame it is at, or goes to.</summary>
    public static int Target => s_next >= 0 ? s_next : s_goal >= 0 ? s_goal : Done;

    private static int First(int part)
    {
        int n = 0;
        for (int i = 0; i < part; i++)
            n += s_parts[i].Frames.Count;
        return n;
    }

    // ---------------------------------------------------------------- asked by the screen

    public static void Open(string name, ReplayRecording recording, BugReport.Story story, int at, bool paused)
    {
        End();
        UiScreens.CloseAll();   // (the options it was opened from)
        (Name, s_original, s_story) = (name, recording, story);
        (Paused, SpeedAt) = (paused, 3);
        if (!s_hud)
        {
            s_hud = true;
            UiScreens.AddHud(Draw);
        }
        AsRecorded(at);
        if (Active && paused)
            UiScreens.Open(new ReplayControls());
    }

    /// <summary>The recording as it was, without what was played here.</summary>
    public static void AsRecorded(int at)
    {
        (s_parts, Edited) = (s_original.Parts.ToList(), false);
        (s_part, s_at, s_goal, s_next, s_live, s_checked) = (0, 0, -1, -1, false, false);
        s_kept.Clear();
        Count();
        Go(at, afresh: true);
    }

    private static void Count() => Total = s_parts.Sum(p => p.Frames.Count);

    /// <summary>To the game as it is once that many frames were played.</summary>
    public static void Seek(int at)
    {
        if (s_goal >= 0)
            s_next = Math.Clamp(at, 1, Total);   // (the way there is run first: a bar dragged shows where it goes)
        else
            Go(at, afresh: false);
    }

    private static void Go(int at, bool afresh)
    {
        at = Math.Clamp(at, 1, Total);   // (one frame is played at least: it draws the picture)
        int done = afresh ? int.MaxValue : Done;
        if (at == done && !s_live)
            return;
        // the nearest state before it: kept here, or the recording's (once this game went another way, not its own any more,
        // unless its own is too far)
        int kept = -1, part = 0;
        foreach (int k in s_kept.Keys)
            if (k < at)
                kept = k;
        for (int i = 0, first = 0; i < s_parts.Count; first += s_parts[i++].Frames.Count)
            if (first < at && (s_parted < 0 || first <= s_parted || Edited && first >= s_editedFrom || !s_parts[i].GoesOn || first - Math.Max(kept, First(part)) > kFar))
                part = i;
        int from = Math.Max(kept, First(part));
        if (done > at || done < from || s_live)
        {
            s_live = false;
            if (kept >= First(part))
            {
                for (part = 0; kept - First(part) >= s_parts[part].Frames.Count; part++) { }
                if (!Restore(part, kept - First(part), s_kept[kept].State))
                    return;
                s_parted = s_kept[kept].Parted;
            }
            else if (!Restore(part, 0, null))
                return;
            else if (s_parted >= First(part))
                s_parted = -1;
        }
        s_goal = at;
    }

    /// <summary>A frame back or forward. Forward with the buttons chosen: others than the recording's take the place of what followed.</summary>
    public static void Step(int way, int buttons = -1)
    {
        Paused = true;
        if (s_goal >= 0)
            return;
        if (way < 0)
        {
            Go(Done - 1, afresh: false);
            return;
        }
        if (buttons < 0 && Done >= Total)
            return;
        s_chosen = buttons >= 0 && (Done >= Total || buttons != Buttons) ? buttons : -1;
        s_goal = Done + 1;
    }

    /// <summary>The buttons of the frame to come, or of the last one at the end.</summary>
    public static int Buttons => s_at < s_parts[s_part].Frames.Count ? s_parts[s_part].Frames[s_at].Buttons
        : s_part + 1 < s_parts.Count ? s_parts[s_part + 1].Frames[0].Buttons : s_parts[s_part].Frames[^1].Buttons;

    /// <summary>The player has the game from this very frame.</summary>
    public static void PlayFromHere() => (s_live, Paused, s_hintUntil) = (true, false, Now + 5);

    /// <summary>The screen opened: a game the player had is part of the recording, stopped there.</summary>
    public static void Hold()
    {
        if (!s_live)
            return;
        (s_live, Paused) = (false, true);
    }

    /// <summary>What is played now, with what was played here, as a file.</summary>
    public static byte[] ToBytes()
    {
        var r = new ReplayRecording { About = s_original.About };
        r.Parts.AddRange(s_parts);
        r.Lines.AddRange(s_original.Lines);
        return r.ToBytes();
    }

    // ---------------------------------------------------------------- the game's frames

    /// <summary>The game waits (but for the frames of <see cref="Skipping"/>): paused, or at the end.</summary>
    public static bool Waits => Active && !s_live && s_goal < 0 && (Paused || Done >= Total);

    /// <summary>The frames to run at once, unseen, to the moment asked.</summary>
    public static bool Skipping(out int frames)
    {
        frames = !Active || s_goal < 0 ? 0 : s_goal - Done;
        return frames > 0;
    }

    private static bool Restore(int part, int at, ZeldaRtl.GameSnapshot state)
    {
        var p = s_parts[part];
        // (how he sees the game changes which enemies are awake; his game file's options, how it plays)
        var same = p.Setup.Same;
        ZeldaRtl.BeginForeignGame();
        if (p.Setup.Options != null)
            SettingsStore.Impose(p.Setup.Options);
        GameHost.Services.ImposeViewShape((same.ViewSides, same.ViewBottom != 0, same.WideCamera));
        List<string> problems;
        try
        {
            var replay = new ReplayData { Fingerprint = same, Start = state ?? p.Start() };
            replay.Frames.AddRange(p.Frames.Skip(at));
            for (int i = part + 1; i < s_parts.Count && s_parts[i].GoesOn; i++)
                replay.Frames.AddRange(s_parts[i].Frames);
            problems = Replay.Play(replay, anyway: true);
        }
        catch (Exception ex) when (ex is InvalidDataException or EndOfStreamException or InvalidOperationException) { problems = new() { ex.Message }; }
        (s_part, s_at) = (part, at);
        if (Replay.Playing)
        {
            foreach (string d in problems)
                GameLog.LogOnce("replay " + d, $"[REPLAY] not the same: {d}");
            return true;
        }
        End();
        UiScreens.CloseAll();
        UiScreens.Open(new ConfirmScreen(new Question("This replay cannot be played", string.Join(" ", problems), Array.Empty<(string, string)>(), null, "OK"), () => { }));
        return false;
    }

    /// <summary>A frame is about to be played, the player holding those buttons: the ones it gets when the recording does not give them.</summary>
    public static int Before(int buttons)
    {
        if (!Active)
            return buttons;
        int done = Done;
        if (done % kKeepEvery == 0 && done != 0 && !s_kept.ContainsKey(done))
        {
            if (s_kept.Count >= kKept)   // (the farthest one)
                s_kept.RemoveAt(done - s_kept.Keys[0] > s_kept.Keys[^1] - done ? 0 : s_kept.Count - 1);
            s_kept[done] = (ZeldaRtl.CaptureState(), s_parted);
        }
        if ((!s_live || s_goal >= 0) && s_chosen < 0)   // (his once he is there)
            return buttons;
        if (s_chosen >= 0)
            buttons = s_chosen;
        s_chosen = -1;
        if (done < Total || !Edited)
            Cut();
        else if (s_at >= kState)
            Add(goesOn: true, s_parts[s_part].Setup, s_parts[s_part].From + s_at);
        bool music = ZeldaRtl.MusicPlayingHeard;
        ZeldaRtl.MusicPlayingGiven = music ? 1 : 0;   // the frame takes what is kept
        s_parts[s_part].Frames.Add(new FrameInput((ushort)buttons, music));
        Total++;
        return buttons;
    }

    // What followed is no longer: another game begins here.
    private static void Cut()
    {
        Replay.StopPlaying();
        int done = Done, at = s_at;
        var here = s_parts[s_part];
        s_parts.RemoveRange(s_part, s_parts.Count - s_part);
        if (at > 0)
            s_parts.Add(here.UpTo(at));
        for (int i = s_kept.Count - 1; i >= 0 && s_kept.Keys[i] > done; i--)
            s_kept.RemoveAt(i);
        s_editedFrom = Edited ? Math.Min(s_editedFrom, done) : done;
        Edited = true;
        Total = done;
        Add(at > 0 || here.GoesOn, here.Setup, here.From + at);
        GameLog.Log($"[REPLAY] another game from {Clock(done)}");
    }

    // A part from now on, the last one: played by this game, whatever recorded the rest.
    private static void Add(bool goesOn, ReplaySetup setup, long from)
    {
        s_parts.Add(new ReplayPart(ZeldaRtl.CaptureState().ToBytes()) { From = from, GoesOn = goesOn, Setup = setup with { Same = SessionFingerprint.Current() } });
        (s_part, s_at) = (s_parts.Count - 1, 0);
    }

    /// <summary>A frame was played.</summary>
    public static void After()
    {
        if (!Active)
            return;
        s_at++;
        bool live = s_live && s_goal < 0;
        var p = s_parts[s_part];
        bool title = !ZeldaRtl.ForeignGame;
        if (!title && s_at % ReplayFile.HashEvery == 0)
        {
            int check = s_at / ReplayFile.HashEvery - 1;
            if (check < p.Hashes.Count)
            {
                s_checked = true;
                if (s_parted < 0 && SessionReplay.Hash() != p.Hashes[check])
                {
                    s_parted = Done;
                    GameLog.Log($"[REPLAY] this game differs from the recording's from about {Clock(Total - s_parted)} before its end");
                }
            }
            else if (Edited && check == p.Hashes.Count && s_part == s_parts.Count - 1)
                p.Hashes.Add(SessionReplay.Hash());
        }
        if (ReplayLog.On)
            ReplayLog.Played(p.From + s_at, p.Frames[s_at - 1].Buttons, Done >= Total || title, s_checked ? s_parted < 0 : null);
        if (s_goal >= 0 && Done >= s_goal)
            s_goal = -1;
        if (live)
        {
            if (title)
                End();   // back on the title: the player's own game
            return;
        }
        if (s_at < p.Frames.Count)
        {
            if (title)
                End();
            return;
        }
        if (s_part + 1 < s_parts.Count)
        {
            // where a state loaded, or an option, changed the game; else this game goes on there by itself
            if (s_parts[s_part + 1].GoesOn)
                (s_part, s_at) = (s_part + 1, 0);
            else if (Restore(s_part + 1, 0, null))
                s_parted = -1;
            return;
        }
        if (!Edited)
            GameLog.Log($"[REPLAY] played to its end{(s_parted < 0 && s_checked ? ", every second checked the same" : "")}");
        if (title)
            End();
    }

    /// <summary>Once a picture, before the screens: what was asked meanwhile, and the inputs that open or close the controls.</summary>
    public static void Update(bool windowActive)
    {
        if (!Active)
        {
            s_toggle = true;
            return;
        }
        if (s_next >= 0 && s_goal < 0)
        {
            int next = s_next;
            s_next = -1;
            Go(next, afresh: false);
        }
        bool toggle = windowActive && (Presentation.Input.PlayerKeys.State.IsKeyDown(Keys.Tab) || Enumerable.Range(0, 4).Any(i => GamePad.GetState(i).Buttons.LeftStick == ButtonState.Pressed));
        bool pressed = toggle && !s_toggle;
        s_toggle = toggle;
        if (UiScreens.Top is ReplayControls c)
        {
            if (pressed)
                c.Close();
        }
        else if (!UiScreens.IsOpen && !Api.ModScreens.Instance.IsOpen && Active && (pressed || Waits))   // (at its end too: nothing plays on)
            UiScreens.Open(new ReplayControls());
    }

    private static void End()
    {
        if (!Active)
            return;
        s_parts = null;
        s_original = null;
        (s_live, s_goal, s_next, s_chosen, s_parted) = (false, -1, -1, -1, -1);
        s_kept.Clear();
        Replay.StopPlaying();
        SettingsStore.Impose(null);
        GameHost.Services.ImposeViewShape(null);
        ZeldaRtl.EndForeignGame();
    }

    // ---------------------------------------------------------------- what is told of it

    /// <summary>What the log told of the second that frame is in, null when nothing: it was played here.</summary>
    public static BugReport.Second Told(int at)
    {
        if (SessionFrame(at) is not { } frame || s_story.Seconds.Count == 0)
            return null;
        var seconds = s_story.Seconds;
        int i = seconds.BinarySearch(new(frame, null, null, 0), Comparer<BugReport.Second>.Create((x, y) => x.Frame.CompareTo(y.Frame)));
        return seconds[Math.Min(i < 0 ? ~i : i, seconds.Count - 1)];
    }

    /// <summary>The frame of the session that one is, null: it was played here.</summary>
    public static long? SessionFrame(int at)
    {
        if (Edited && at > s_editedFrom)
            return null;
        foreach (var p in s_original.Parts)
            if (at < p.Frames.Count || p == s_original.Parts[^1])
                return p.From + Math.Min(at, p.Frames.Count);
            else
                at -= p.Frames.Count;
        return null;
    }

    /// <summary>The frames of the recording that had an error.</summary>
    public static IEnumerable<int> Errors() => Places(s_story.Errors);

    /// <summary>Those the player marked.</summary>
    public static IEnumerable<int> Marks() => Places(s_story.Marks);

    private static IEnumerable<int> Places(List<long> frames)
    {
        int first = 0;
        foreach (var p in s_parts)
        {
            foreach (long e in Edited && first >= s_editedFrom ? new() : frames)
                if (e >= p.From && e < p.From + p.Frames.Count)
                    yield return first + (int)(e - p.From);
            first += p.Frames.Count;
        }
    }

    /// <summary>"1:02:03", "2:03".</summary>
    public static string Clock(int frames) => frames / 60 is var s && s < 3600 ? $"{s / 60}:{s % 60:00}" : $"{s / 3600}:{s / 60 % 60:00}:{s % 60:00}";

    private static double Now => Environment.TickCount64 / 1000.0;

    public static void Hint() => s_hintUntil = Now + 5;

    // Over the game while the controls are closed.
    private static void Draw(UiPainter p)
    {
        if (!Active || UiScreens.IsOpen || s_goal < 0 && Now > s_hintUntil)
            return;
        string text = s_goal >= 0 ? "Going to that moment..." : s_live ? "The game is yours. L3 or Tab: back to the replay" : "L3 or Tab: controls";
        Say(p, text);
    }

    /// <summary>A line over the foot of the game.</summary>
    public static void Say(UiPainter p, string text)
    {
        var view = p.GameView.Width > 0 ? p.GameView : new Rectangle(0, 0, p.Width, p.Height);
        float pad = 10 * p.S, lh = p.LineHeight(UiTextSize.Small), w = p.Measure(text, UiTextSize.Small).X + 2 * pad;
        var box = new Rectangle((int)(view.Center.X - w / 2), (int)(view.Bottom - lh - 3 * pad), (int)w, (int)(lh + 1.4f * pad));
        p.Fill(box, UiTheme.Panel * 0.85f);
        p.Text(text, box.X + pad, box.Y + 0.7f * pad, UiTheme.Text, UiTextSize.Small);
    }
}
