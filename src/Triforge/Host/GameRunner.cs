using Triforge.Host.DevTools;
using Triforge.Snes;
using Triforge.ZeldaGame;
using Triforge.Diagnostics;
using Triforge.Presentation.Settings;
using Triforge.Presentation;
using Triforge.Presentation.Hd;

namespace Triforge.Host;

/// <summary>
/// Runs the game one frame at a time: the mods' hooks around the C port's frame, then what follows a frame (counters,
/// motion smoothing, the recorder). Holds the PPU's render flags and the game's features from the settings.
/// </summary>
public sealed class GameRunner
{
    private readonly AudioOutput _audio;
    private readonly AutoTest _autoTest;

    public GameRunner(AudioOutput audio, AutoTest autoTest)
    {
        _audio = audio;
        _autoTest = autoTest;
    }

    /// <summary>Game frames run since the start.</summary>
    public uint FrameCount { get; private set; }

    /// <summary>The last frame came from a replay (the replay runs in turbo).</summary>
    public bool LastWasReplay { get; private set; }

    /// <summary>Ppu.kPpuRenderFlags_*.</summary>
    public int RenderFlags { get; private set; }

    /// <summary>The render flags and gameplay features from the settings (at start, and live from the options menu).</summary>
    public void ApplySettings()
    {
        var cfg = Config.Instance;
        // Always the line renderer: the same picture as the per-pixel one, faster; only it draws the extra side and bottom space
        // and gives the HD effects what they read.
        int flags = Ppu.kPpuRenderFlags_NewRenderer;
        if (cfg.EnhancedMode7) flags |= Ppu.kPpuRenderFlags_4x4Mode7;
        if (cfg.ExtendY) flags |= Ppu.kPpuRenderFlags_Height240;
        if (cfg.NoSpriteLimits) flags |= Ppu.kPpuRenderFlags_NoSpriteLimits;
        RenderFlags = flags;
        uint features = cfg.Features0;
        if (!GameSettings.OriginalGame)
            features &= ~GameSettings.OriginalGameFeatureMask;  // original-game-only options off
        ZeldaRtl.g_wanted_zelda_features = GivenFeatures ?? features | MoreFeatures;
    }

    /// <summary>The features of the game joined (<see cref="Host.Lan.LanPlay"/>), whatever the settings here say; null: the settings'.</summary>
    internal uint? GivenFeatures;

    /// <summary>Those a player of the network needs, in the game open here.</summary>
    internal uint MoreFeatures;

    /// <summary>The game played with the other devices of the network.</summary>
    internal Lan.LanPlay Lan;

    /// <summary>One frame of the game with the given joypad buttons.</summary>
    public void RunFrame(int inputs)
    {
        lock (_audio.Lock)
        {
            inputs = Engine.Play.LocalPlayers.Follows && !Engine.Play.LocalPlayers.Apart ? Lan.Take() : OwnInputs(inputs);
            if (ZeldaGame.Partners.On || Engine.Play.Worlds.Several)
                Engine.Play.Worlds.TakeWishes();
            Engine.Play.LocalPlayers.Give(Engine.Play.Replay.Others);
            BenchmarkMaker.Before(inputs);
            long pt = Profiler.Begin();
            BugLog.Before(inputs);
            Profiler.End("bug log", pt);
            pt = Profiler.Begin();
            Modding.ModHooks.InFrame = true;
            if (Modding.ModHooks.Started)
                inputs = Modding.ModHooks.BeforeFrame(inputs);
            else
                Modding.OwnPictures.BeforeFrame();
            Profiler.End("mods before frame", pt);
            pt = Profiler.Begin();
            if (Engine.Play.Worlds.Allowed && ZeldaGame.Partners.On || Engine.Play.Worlds.Several)
                Engine.Play.Worlds.Run(Engine.Play.LocalPlayers.HeldBy(inputs), b => ZeldaRtl.RunFrame(b));
            else
                LastWasReplay = ZeldaRtl.RunFrame(inputs);
            Profiler.End("game frame (C port)", pt);
            pt = Profiler.Begin();
            if (Modding.ModHooks.Started)
                Modding.ModHooks.AfterFrame();
            else
                Modding.OwnPictures.AfterFrame();
            Modding.ModHooks.InFrame = false;
            Profiler.End("mods after frame", pt);
            Engine.Play.Replay.AfterFrame();
            Lan?.AfterFrame();
            Presentation.Ui.HudPlaces.Watch();
        }
        Engine.Settings.GameFileWatch.AfterFrame();   // the game file played: its options
        Engine.Achievements.AchievementBook.AfterFrame();   // and its achievements
        Retro.RetroPlay.AfterFrame();
        long pb = Profiler.Begin();
        BugLog.After(inputs);
        Profiler.End("bug log", pb);
        BenchmarkMaker.After();
        ReplayPlayer.Check();
        Api.ModScreens.Instance.CloseNotShown();   // (as when the game went on, before the state it had then)
        ReplayPlayer.After();
        PerfCounter.OnUpdate();
        MotionSmoothing.AfterGameFrame();   // (motion smoothing: this frame's camera and sprites kept)
        FrameCount++;
        _autoTest.Tick();
        Recorder.OnGameFrame(FrameCount);
        Recorder.Trace(FrameCount);
        Recorder.ApplySets(FrameCount);
    }

    // The frame's buttons in the game played here, with all that goes with them (another device's game gives its own: LanPlay.Take).
    private int OwnInputs(int inputs)
    {
        Engine.Play.Trial.Before();   // a mod's trial: put back to a moment, or over
        Engine.Play.Replay.Controls = Modding.ModHooks.Started ? Modding.ModControls.HeldByPlayer() : 0;
        Engine.Play.Replay.Pointer = Modding.ModHooks.Started ? Api.GameMouse.Instance.OfPlayer() : default;
        Engine.Play.Replay.Others = Engine.Play.LocalPlayers.Apart ? Lan.HeldHere(ref inputs) : Engine.Play.LocalPlayers.Scripted?.Invoke() ?? HeldByOthers();
        inputs = ReplayPlayer.Before(inputs);
        if (!Engine.Play.Replay.Playing && !ReplayPlayer.Active)
            inputs = Modding.ModHooks.PlayerButtons(inputs);   // a mod that plays: a replay keeps its buttons as the player's
        inputs = Engine.Play.Replay.Frame(inputs);   // a replay played gives the frame's input; one recorded keeps it
        inputs = Engine.Play.Rewind.Frame(inputs);   // the last seconds kept; going back, the frame is one of theirs
        Lan?.Give(inputs);
        return inputs;
    }

    private static Engine.Play.OtherPlayers HeldByOthers()
    {
        var played = Presentation.Input.Party.HeldByOthers();
        return !Modding.ModHooks.Started ? played : played == null ? Modding.PlayerControllers.HeldByPlayers()
            : Presentation.Input.Party.Several || Presentation.Input.Party.Far ? played : Modding.PlayerControllers.Beside(played);
    }

    /// <summary>
    /// A frame of the game run by itself, for nobody to see (a benchmark's starts are made, its stretches played through): the mods' hooks
    /// around it as ever, the replay played gives its buttons, and nothing of the program follows it.
    /// </summary>
    public void RunAside()
    {
        lock (_audio.Lock)
        {
            (Engine.Play.Replay.Controls, Engine.Play.Replay.Pointer) = (0, default);
            bool given = Engine.Play.Replay.Playing;
            int inputs = given ? Engine.Play.Replay.Frame(0) : 0;
            Engine.Play.LocalPlayers.Give(given ? Engine.Play.Replay.Others : null);
            if (!given)
                ZeldaRtl.MusicPlayingGiven = 1;   // (the same on every device, whatever its sound does)
            (Modding.ModHooks.InFrame, Engine.Play.Replay.Aside) = (true, true);
            try
            {
                if (Modding.ModHooks.Started)
                    inputs = Modding.ModHooks.BeforeFrame(inputs);
                else
                    Modding.OwnPictures.BeforeFrame();
                ZeldaRtl.RunFrame(inputs);
                if (Modding.ModHooks.Started)
                    Modding.ModHooks.AfterFrame();
                else
                    Modding.OwnPictures.AfterFrame();
            }
            finally { (Modding.ModHooks.InFrame, Engine.Play.Replay.Aside) = (false, false); }
            Api.ModScreens.Instance.CloseNotShown();   // (what a mod opened then: nobody is there to answer)
            ZeldaRtl.MusicPlayingGiven = -1;
        }
    }

    /// <summary>A TF_SHOT run under a screen: the frames still count (for the held buttons and the pictures), none run.</summary>
    public void CountPausedFrame() => FrameCount++;

    /// <summary>F1-F10: the state slot saved (Shift), replayed (Ctrl) or loaded.</summary>
    public void StateSlot(int kind, int slot)
    {
        lock (_audio.Lock)
            ZeldaRtl.SaveLoadSlot(kind, slot);
    }

    /// <summary>Back to the title screen (the pause menu's Reset, a mod's ending).</summary>
    public void Reset()
    {
        lock (_audio.Lock)
            ZeldaRtl.Reset(true);
        Retro.RetroPlay.Reset();
    }
}
