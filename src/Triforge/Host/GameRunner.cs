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
        int flags = 0;
        // Only the line renderer draws the extra side / bottom space (the per-pixel one blanks it, like the C).
        // Enhancements read data the line renderer captures, so they need it too.
        if (cfg.NewRenderer || cfg.ExtendedAspectRatio != 0 || cfg.ExtendY || ((cfg.EnhWater || cfg.EnhLights || cfg.EnhAtmosphere || cfg.EnhShadows || cfg.EnhCloudShadows || cfg.EnhDarkMiasma) && GameHost.PortAdditions)) flags |= Ppu.kPpuRenderFlags_NewRenderer;
        if (cfg.EnhancedMode7) flags |= Ppu.kPpuRenderFlags_4x4Mode7;
        if (cfg.ExtendY) flags |= Ppu.kPpuRenderFlags_Height240;
        if (cfg.NoSpriteLimits) flags |= Ppu.kPpuRenderFlags_NoSpriteLimits;
        RenderFlags = flags;
        uint features = cfg.Features0;
        if (!GameSettings.OriginalGame)
            features &= ~GameSettings.OriginalGameFeatureMask;  // original-game-only options off
        ZeldaRtl.g_wanted_zelda_features = features;
    }

    /// <summary>One frame of the game with the given joypad buttons.</summary>
    public void RunFrame(int inputs)
    {
        lock (_audio.Lock)
        {
            inputs = ReplayPlayer.Before(inputs);
            inputs = Engine.Play.Replay.Frame(inputs);   // a replay played gives the frame's input; one recorded keeps it
            long pt = Profiler.Begin();
            BugLog.Before(inputs);
            Profiler.End("bug log", pt);
            pt = Profiler.Begin();
            if (Modding.ModHooks.Started)
                inputs = Modding.ModHooks.BeforeFrame(inputs);
            Profiler.End("mods before frame", pt);
            pt = Profiler.Begin();
            LastWasReplay = ZeldaRtl.RunFrame(inputs);
            Profiler.End("game frame (C port)", pt);
            pt = Profiler.Begin();
            if (Modding.ModHooks.Started)
                Modding.ModHooks.AfterFrame();
            Profiler.End("mods after frame", pt);
            Engine.Play.Replay.AfterFrame();
        }
        Engine.Settings.GameFileWatch.AfterFrame();   // the game file played: its options
        Engine.Achievements.AchievementBook.AfterFrame();   // and its achievements
        long pb = Profiler.Begin();
        BugLog.After(inputs);
        Profiler.End("bug log", pb);
        ReplayPlayer.After();
        PerfCounter.OnUpdate();
        MotionSmoothing.AfterGameFrame();   // (motion smoothing: this frame's camera and sprites kept)
        FrameCount++;
        _autoTest.Tick();
        Recorder.OnGameFrame(FrameCount);
        Recorder.Trace(FrameCount);
        Recorder.ApplySets(FrameCount);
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
    }
}
