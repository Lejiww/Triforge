using System;
using System.Collections.Generic;
using System.Threading;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Host;
using Triforge.Host.DevTools;
using Triforge.Host.Rendering;
using Triforge.ZeldaGame;
using Triforge.Diagnostics;
using Triforge.Engine;
using Triforge.Presentation.Settings;
using Triforge.Presentation;
using Triforge.Presentation.Hd;

namespace Triforge;

/// <summary>
/// The engine: puts the host's parts together and runs them in order each update and each picture. The game itself
/// is the C port (ZeldaGame, ZeldaRtl); around it the window (<see cref="Display"/>), the pace (<see cref="FrameClock"/>),
/// the game frames (<see cref="GameRunner"/>), the input (<see cref="InputRouter"/>), the sound
/// (<see cref="AudioOutput"/>), the picture (<see cref="FrameRenderer"/>, <see cref="ShaderPipeline"/>,
/// <see cref="Overlays"/>), the mods' loading (<see cref="ModStartup"/>), the saves (<see cref="SessionSaves"/>)
/// and the test aids (<see cref="AutoTest"/>, <see cref="TestRun"/>).
/// </summary>
public sealed class TriforgeEngine : Game
{
    /// <summary>A replay runs at 8 times the speed.</summary>
    private const bool ReplayTurbo = true;

    private readonly GraphicsDeviceManager _graphics;
    private readonly Display _display;
    private readonly FrameClock _clock = new();
    private readonly AudioOutput _audio = new();
    private readonly Host.TestCover _testCover = new();   // the GD Editor's test getting ready: a loading screen over the game
    private readonly AutoTest _autoTest = AutoTest.FromCommandLine();
    private readonly TestRun _testRun = new();
    private readonly OptionsTour _optionsTour = OptionsTour.Asked();
    private readonly DeterminismTest _determinism = new();   // --TF_DETERMINISM
    private uint _pictures;   // pictures drawn (the tests' --TF_SHOTPICTURES)
    private readonly SceneMaker _sceneMaker = SceneMaker.Requested();   // --TF_PREVIEWSCENE: this run makes a preview's scene
    private readonly PreviewScenes _scenes = SceneMaker.Active || OperatingSystem.IsAndroid() ? null : new();   // the options' live previews (made by a second game: none on Android)
    private readonly PreviewShots _previews = new();   // the HD effects' pictures of the options, from the player's game
    private readonly Moments _moments = new();
    private bool _mapShown;
    private readonly PictureGrab _grab = new();   // the small pictures both take while the game is played
    private readonly TitleClip _titleClip = TitleClip.Requested();   // --TF_TITLECLIP: the launcher's picture of a new game data         // the launcher's clips of a profile, from the player's game
    private readonly SessionSaves _saves = new();
    private readonly SidePanel _sidePanel = new();   // on a second screen, or under the picture on a phone held upright
    private readonly GameRunner _runner;
    private readonly InputRouter _input;
    private readonly Queue<Api.ModMenuEntry> _startupScreens = new();
    private bool _pausedSeen;   // the game paused under a menu, as last told to the mods

    private SpriteBatch _spriteBatch;
    private Texture2D _pixel;
    private HdLayers _hd;
    private FrameRenderer _renderer;
    private ShaderPipeline _shaders;
    private SplitScreen _split;   // (several players on this computer)
    private Overlays _overlays;
    private StageHost _stage;   // a mod's scene around the game's picture
    private ModStartup _mods;
    private bool _exitConfirmed;
    private readonly DevPanelSession _panel;   // the dev panel's (--panel), or null

    /// <summary>
    /// Set where a game does not end by closing its window (the Android app: its screen closes): called once everything
    /// is saved and stopped, instead of the platform's own exit.
    /// </summary>
    public static Action Ended;

    public TriforgeEngine()
    {
        _graphics = new GraphicsDeviceManager(this);
        WindowPicture.Prepare(_graphics);
#if ANDROID
        Content.RootDirectory = "Content";   // (in the apk)
#else
        // by its whole path: on macOS MonoGame looks for it in the application's Resources, one folder above the game's
        Content.RootDirectory = System.IO.Path.Combine(AppContext.BaseDirectory, "Content");
#endif
        IsMouseVisible = false;
        // Game speed and picture rate are paced by hand in Update (60 game frames per second, FpsLimit pictures).
        IsFixedTimeStep = false;

        _display = new Display(_graphics, Window);
        _runner = new GameRunner(_audio, _autoTest);
        _input = new InputRouter(OpenPauseMenu, SaveAndQuit, ToggleAutoTest, ReportBug.Mark, _runner.StateSlot);
        if (DevPanelLink.Active)
            _panel = new DevPanelSession(_runner, _input, () => { _exitConfirmed = true; Quit(); }, () => Window.Handle,
                () => _mods?.WaitingForPlayer == true, () => _mods?.Continue());
    }

    protected override void Initialize()
    {
        HiddenRun.BeforeShown(Window);   // a run nobody sees: never a window on the player's screen
        ConnectGameHost();
        GameStartup.FineTimer();
        var cfg = GameStartup.LoadSettings();
        GameStartup.LoadGame(cfg);
        // Render flags and gameplay features (also applied again live from the options menu)
        _runner.ApplySettings();
        GameSettings.Changed += ApplyLiveSettings;
        GameStartup.ConfigureGame(cfg);
        _display.SetPictureSize(cfg);
        _display.ApplyMode();
        _display.UpdateTitle(_autoTest.Enabled);
        Window.AllowUserResizing = true;
#if !ANDROID   // (a phone has no typed text for the game)
        Window.TextInput += (_, e) => Typed(e.Character);   // typed text for the HD screens (the inspector's search), and for a mod's
        Window.FileDrop += (_, e) =>
        {
            if (!Presentation.Ui.ShieldPaintScreen.Dropped(e.Files))
                Presentation.Input.GivenFiles.Drop(e.Files);
        };
#endif

        base.Initialize();
    }

    // What the original game asks of the program (its screens, its pictures) and of the mods.
    private void ConnectGameHost()
    {
        GameHost.Services = new EngineServices(_runner, () => { _exitConfirmed = true; Quit(); }, ApplyLiveSettings);
        Modding.ModHost.Connect();
        GameHost.Events = new Engine.Settings.GameFileEvents(GameHost.Events);   // a game file's options follow it
        Engine.Settings.SettingsStore.Applied += _runner.ApplySettings;
        Presentation.Ui.UiScreens.Host = new Modding.ModUiHost();
        Presentation.Ui.AchievementToast.Install();   // the card of an achievement unlocked (with or without mods)
        Presentation.Ui.SpectatorSigns.Install();     // whom a player who is out watches, and their buttons
        Presentation.Ui.QuickNote.Install();
        Presentation.Ui.FileSelectTimes.Install();    // the time played on each game file, on the file select
    }

    protected override void LoadContent()
    {
        BugLog.Start();   // the whole session, in the profile
        _testScreen = TestScreen.Of(_clock);
        CrashReport.WindowMade(GraphicsDevice);
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        _pixel = new Texture2D(GraphicsDevice, 1, 1, false, SurfaceFormat.Color);
        _pixel.SetData(new[] { Color.White });

        WorldView.Current = WorldView.Make?.Invoke(GraphicsDevice, Content);
        _hd = new HdLayers(GraphicsDevice, Content);
        _renderer = new FrameRenderer(GraphicsDevice, _hd);
        _renderer.Create(_display.SnesWidth, _display.SnesHeight, _runner.RenderFlags);
        _shaders = new ShaderPipeline(GraphicsDevice, Content, _spriteBatch, _hd);
        _split = new SplitScreen(GraphicsDevice, Content, _spriteBatch);
        _overlays = new Overlays(GraphicsDevice, _spriteBatch, _pixel);
        _stage = new StageHost(ApplyLiveSettings);
        SideWindows.Install(Window.Handle);
        Presentation.Ui.HdPicture.Send = TextureUpload.Send;

        _audio.Start(Config.Instance);

        Presentation.Ui.UiTheme.Load(GraphicsDevice, Content);
        Triforge.Api.DebugOverlay.Start(() => (_runner.FrameCount, _clock.Speed, _input.Paused));   // F3 in the debug mode
        _mods = new ModStartup(GraphicsDevice);
        _mods.Start();
    }

    /// <summary>The options menu changed a setting: picture shape, render flags, features, window size, fullscreen.</summary>
    private void ApplyLiveSettings()
    {
        Presentation.Ui.UiStyle.Apply();
        GameStartup.ApplyPictureShape(Config.Instance);
        _display.SetPictureSize(Config.Instance);
        _runner.ApplySettings();
        _display.ApplyLiveChanges(GraphicsDevice);
        _renderer.Invalidate();
        _split.Invalidate();
    }

    // Once the mods are loaded (they may change the game's data): their startup screens, the saves, the test aids.
    private void FinishStartup()
    {
        _shaders.Warm();
        CodeWarmup.Start(Modding.ModLoader.Assemblies);
        if (Modding.ModHooks.Started)
            Modding.ModHooks.Launched();   // Game.Events.Program.Launched: before the startup screens
        foreach (var s in Modding.ModLoader.StartupScreens)
            _startupScreens.Enqueue(s);
        switch (_testRun.TakeOpenAtStart())
        {
            case "pause": OpenPauseMenu(null); break;
            case "quit": OpenPauseMenu("Quit"); break;
            case "hud": Presentation.Ui.UiScreens.Open(new Presentation.Ui.HudLayoutScreen()); break;
            case "options": Presentation.Ui.UiScreens.Open(new Presentation.Ui.OptionsScreen()); break;
            case "buttons": Presentation.Ui.UiScreens.Open(new Presentation.Ui.ButtonsScreen()); break;
            case "layout": Presentation.Ui.PadLayoutScreen.Show(); break;
        }
        _saves.Load();
        Retro.RetroPlay.Start(System.Linq.Enumerable.Any(Modding.ModLoader.Loaded));
        _panel?.Started();
        Presentation.Ui.PlayersScreen.Map = () => new Host.Panel.PlayersMapScreen();
        Recorder.Init();   // TF_REC (the trailer's rushes): every picture of the TF_SHOT run, in lockstep
        _testRun.Start(() => _runner.FrameCount);
        Presentation.Settings.GameSettings.OpenReplay = BugReport.Choose;
        TrialStamp.Begin();
        Presentation.Ui.PauseScreen.MarkBug = ReportBug.MarkFromMenu;
        Presentation.Settings.GameSettings.OpenSpeedTest = () => SpeedTestScreen.Ask(NewSpeedTest());
        Modding.GameStarts.Remember();
        (BenchmarkStretches.Frame, BenchmarkStretches.Sound) = (_runner.RunAside, _audio.Lock);
        BenchmarkMenu.Start(NewBenchmark, Leave);
        BenchmarkMaker.FromCommandLine(Leave);
        BugReport.FromCommandLine();
        _runner.Lan = _lan = new Host.Lan.LanPlay(_runner, _audio.Lock, ApplyLiveSettings, WhyNotShared);
    }

    private Host.Lan.LanPlay _lan;   // (the game played with the other devices of the network)

    // Why the game cannot be shared, nor another joined, in words for the player; null: it can.
    private static string WhyNotShared() => BenchmarkRun.Refusal() ?? (ReplayPlayer.Active ? Language.Say("End the replay first.") : null);

    private SpeedTest NewSpeedTest() => new(GraphicsDevice, _display, _audio.Lock, ApplyLiveSettings, () => _scenes?.Making != true)
        { TestSlow = LaunchArgs.Get("TF_SPEEDTEST")?.Split(',') is [_, var slow] ? slow : null };
    private BenchmarkRun NewBenchmark(Api.Benchmark benchmark, Api.BenchmarkOptions options, Api.BenchmarkTarget tried) =>
        new(benchmark, options, GraphicsDevice, _display, _audio.Lock, ApplyLiveSettings, () => _scenes?.Making != true, tried);
    private long _drawing;   // when the picture was begun (the speed test's, a benchmark's)
    private uint? _speedAt = uint.TryParse(LaunchArgs.Get("TF_SPEEDTEST")?.Split(',')[0], out uint frame) ? frame : null;

    private bool _remoteTold;

    // A TV and its remote alone: the game's first steps say what is missing, once.
    private void TellRemote()
    {
        if (_remoteTold || !Presentation.Input.TvRemote.InHand || Ram.main_module_index is not (7 or 9) || Ram.submodule_index != 0 || Ram.INIDISP_copy != 15 || Presentation.Ui.UiScreens.IsOpen || Api.ModScreens.Instance.IsOpen || ReplayPlayer.Active)
            return;
        _remoteTold = true;
        Presentation.Ui.UiScreens.Open(new Presentation.Ui.ConfirmScreen(new(Presentation.Ui.EngineTexts.RemoteOnly, Presentation.Ui.EngineTexts.RemoteOnlyText, Array.Empty<(string, string)>(), null, "OK"), () => { }));
    }

    // Escape: the pause menu (HD), saving, resetting and quitting through the game's own paths.
    // ask: "Reset" / "Quit" opens it on that question (Ctrl+R, closing the window).
    private void OpenPauseMenu(string ask) => Presentation.Ui.UiScreens.Open(new Presentation.Ui.PauseScreen(
        GameSave.CanSave, GameSave.HasUnsavedProgress,
        save: () => { lock (_audio.Lock) { GameSave.Save(); } },
        reset: _runner.Reset,
        quit: () => { if (!ReportBug.AskFirst(SaveAll, Leave)) Leave(); }, ask));

    private void Leave()
    {
        _exitConfirmed = true;
        Quit();
    }

    // The inputs that save and quit (L + R + Start + Select): the game saved, then the choice of the game file, the title's
    // pictures passed at once. False: it cannot be saved at this moment; the last time it is asked instead, as in the pause menu.
    private bool SaveAndQuit(bool lastTime)
    {
        var screens = Api.ModScreens.Instance;
        if (Presentation.Input.NetParty.IsGuest)
        {
            if (!Presentation.Ui.UiScreens.IsOpen)
                OpenPauseMenu("Reset");
            return true;   // (out of the others' game: asked first)
        }
        // (a mod's screen opened just now: Start, pressed a little before the others, opened its item menu)
        bool leaves = Presentation.Ui.UiScreens.OnlyMenus || Presentation.Ui.UiScreens.Count == 1 && Presentation.Ui.UiScreens.Top is Api.ModHdScreen { Age: < 1 };
        if (Engine.Settings.SettingsStore.CurrentFile == 0 || Presentation.Ui.UiScreens.IsOpen && !leaves || screens.IsOpen)
            return true;   // no game file played, or a screen that waits for something else
        if (!GameSave.CanSave())
        {
            if (lastTime && !Presentation.Ui.UiScreens.IsOpen)
                OpenPauseMenu("Reset");
            return lastTime;
        }
        Presentation.Ui.UiScreens.CloseAll();
        lock (_audio.Lock) { GameSave.Save(); }
        _runner.Reset();
        if (Presentation.Input.NetParty.Running)
            return true;   // (others see the title's pictures pass: at their pace)
        const int kFiles = 1, kMost = 3000;
        int frames = 0;
        for (long began = Environment.TickCount64; frames < kMost && ZeldaGame.Ram.main_module_index != kFiles && Environment.TickCount64 - began < 4000; frames++)
            RunGameFrame(frames % 8 < 2 ? JoypadButtons.Start : 0, speed: 1, silent: true);
        GameLog.Log($"Saved, and back at the game files ({frames} frames)");
        _input.ScreenOpen();   // (what is still held is not for the game files)
        _clock.Hold();
        return true;
    }

    /// <summary>A character was typed: for the screen that is open.</summary>
    internal static void Typed(char c)
    {
        Presentation.Ui.UiScreens.Typed(c);
        Api.ModScreens.Instance.Typed(c);
    }

    private void ToggleAutoTest()
    {
        _autoTest.Toggle();
        _display.UpdateTitle(_autoTest.Enabled);
    }

    protected override void Update(GameTime gameTime)
    {
        if (_titleClip != null || _sceneMaker != null)
            TitleClip.Hide(Window);
        if (_over)
            return;
        BugLog.Alive();
        bool scriptedKeys = _testRun.HoldKeys(_runner.FrameCount);
        Presentation.Input.SteamPads.Update();
        Presentation.Input.GameSirPads.Update();
        Presentation.Input.PlayerKeys.Update();
        Presentation.Input.TouchPad.Update(GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height, needed: _mods.Loading);
        _panel?.Update();
        if (_display.Turned(GraphicsDevice.Viewport))
            ApplyLiveSettings();
        SideWindows.Update();
        _stage.Update(GraphicsDevice.Viewport, _display.SnesHeight);
        _sidePanel.Update(GraphicsDevice.Viewport, _display.SnesWidth, _display.SnesHeight);
        if (_mods.Loading)
        {
            _panel?.Loading();
            if (_mods.Update(gameTime, IsActive))
            {
                FinishStartup();
                _clock.Hold();
            }
            else if (_mods.QuitRequested)
                Quit();
            base.Update(gameTime);
            return;
        }
        // The mods' startup screens, one after the other, before the game's first frame.
        while (_startupScreens.Count != 0 && !Presentation.Ui.UiScreens.IsOpen && !Api.ModScreens.Instance.IsOpen)
            Api.ModScreens.Instance.Open(_startupScreens.Dequeue());
        // --TF_DETERMINISM: frames run as fast as the PC can, none drawn, then the game quits
        if (_determinism.Active && !Presentation.Ui.UiScreens.IsOpen && !Api.ModScreens.Instance.IsOpen)
        {
            if (_determinism.Run(_runner, 600))
            {
                _exitConfirmed = true;
                Exit();
            }
            SuppressDraw();
            base.Update(gameTime);
            return;
        }
        if (_testRun.OpenDue(_runner.FrameCount, Presentation.Ui.UiScreens.IsOpen, out string ask))
        {
            if (ask == "Hud") Presentation.Ui.UiScreens.Open(new Presentation.Ui.HudLayoutScreen());
            else if (ask == "Touch") Presentation.Ui.UiScreens.Open(new Presentation.Ui.TouchLayoutScreen());
            else if (ask == "Buttons") Presentation.Ui.ButtonsScreen.Show();
            else if (ask == "Describe") DescribeScreen.Try();
            else if (ask == "Clothes") Presentation.Settings.GameSettings.All.Find(x => x.Key == "LinkClothes").Run();
            else if (ask?.StartsWith("Shield") == true) Presentation.Settings.GameSettings.PaintShield(ask[^1] - '0');
            else OpenPauseMenu(ask);
        }
        _input.Update(IsActive || scriptedKeys, _testRun.Active ? _testRun.HeldButtons(_runner.FrameCount) : 0);
        _lan.Update();
        ReplayPlayer.Update(IsActive || scriptedKeys);
        if (!_testRun.Active && !HiddenRun.Active || LaunchArgs.Has("TF_BUGTELL"))   // (a run nobody sees would wait for its answer for ever)
        {
            ReportBug.TellOnce();
            TellRemote();
        }
        if (!_testRun.Active && !HiddenRun.Active && !ReplayPlayer.Active || LaunchArgs.Has("TF_PADASK"))
            Presentation.Ui.PadLayoutScreen.AskOnce();
        if (Presentation.Input.Party.Missing >= 0 && !Presentation.Ui.UiScreens.IsOpen && !Api.ModScreens.Instance.IsOpen && !ReplayPlayer.Active)
            Presentation.Ui.UiScreens.Open(new Presentation.Ui.LostControllerScreen());   // (several players, one's controller unplugged)
        Host.Panel.PlayersMapScreen.OpenAsked();
        if (_speedAt <= _runner.FrameCount)   // (--TF_SPEEDTEST=FRAME: the speed test from that frame of the game)
        {
            _speedAt = null;
            SpeedTestScreen.Run(NewSpeedTest());
        }
        IsMouseVisible = Presentation.Ui.UiScreens.IsOpen || (Api.ModScreens.Instance.Current?.ShowsPointer ?? Api.GameMouse.Instance.ShowsPointer);

        bool paused = Presentation.Ui.UiScreens.IsOpen && !Presentation.Ui.UiScreens.RunsGame
                      || Api.ModScreens.Instance.IsOpen && !Api.ModScreens.Instance.RunsGame && !Presentation.Input.NetParty.Running || _input.Paused;
        if (paused != _pausedSeen)
        {
            _pausedSeen = paused;
            if (paused)
                BugLog.Paused();   // (a player who saw a bug stops there)
            if (Modding.ModHooks.Started)
                Modding.ModHooks.Paused(paused);   // Game.Events.Program.Paused / Resumed
        }
        while (Presentation.Input.SystemFiles.Answers.TryDequeue(out var answer))   // (the system's answers about files: Triforge's own screens ask for some too, with no mod at all)
            answer();
        if (Modding.ModHooks.Started)
        {
            Modding.ModHooks.Around(ZeldaGame.GameFolders.Profile);
            if (paused)
                Modding.ModHooks.WhilePaused();
        }
        if (Api.ModScreens.Instance.IsOpen)
            UpdateModScreen(gameTime);
        else if (Presentation.Ui.UiScreens.IsOpen)
            UpdateHdScreens(gameTime);
        else
            UpdateGame();
        Presentation.Input.Rumble.Update(Presentation.Input.InputBindings.ControllersActive && !paused);
        Presentation.Input.PadsAwake.Update();
        base.Update(gameTime);
    }

    // A mod's screen: the game is paused until it closes, or runs under it without the player's buttons
    // (ModScreen.RunsGame). (TF_SHOT: the frames still count, for the held buttons and the pictures.)
    private void UpdateModScreen(GameTime gameTime)
    {
        int buttons = _input.ScreenButtons;
        bool runs = Api.ModScreens.Instance.RunsGame || Presentation.Input.NetParty.Running;
        if (_testRun.Active)
        {
            buttons |= Presentation.Input.InputBindings.ScriptedInMenus(_testRun.HeldButtons(_runner.FrameCount));
            if (!runs)
                _runner.CountPausedFrame();
        }
        Api.ModScreens.Instance.Update(buttons, gameTime.ElapsedGameTime.TotalSeconds);
        if (runs)
        {
            _input.ScreenOpen();
            UpdateGame(underScreen: true);
            return;
        }
        PausedByScreen();
        Thread.Sleep(10);
    }

    // The HD screens (pause menu, options, mods' pages and HD screens): the game is paused under them.
    // (TF_SHOT: the frames still count, the held buttons drive the screens.)
    private void UpdateHdScreens(GameTime gameTime)
    {
        int scripted = 0;
        if (_testRun.Active)
        {
            scripted = _testRun.HeldButtons(_runner.FrameCount);
            _testRun.InjectPresses(_runner.FrameCount);
            _runner.CountPausedFrame();
        }
        if (SpeedTest.Running == null && BenchmarkRun.Running == null)
            _scenes?.MakeMissing();   // (the previews' scenes made in the background the first time a menu opens)
        Presentation.Ui.UiScreens.Update(gameTime.ElapsedGameTime.TotalSeconds, IsActive || Presentation.Input.PlayerKeys.Scripted != null, scripted);
        // the inspector's Run: the game goes on under it (no button of the player's); its Step: one frame
        if (Presentation.Ui.UiScreens.RunsGame)
        {
            _input.ScreenOpen();
            UpdateGame(underScreen: true);
            return;
        }
        if (Presentation.Ui.UiScreens.TakeStep())
        {
            RunGameFrame(0, 1);
            _renderer.Invalidate();
        }
        if (Presentation.Ui.UiScreens.KeepsSound || Audio.PreviewPlaying)
            _audio.RenderWhilePaused(Presentation.Ui.UiScreens.KeepsSound);   // the game paused, its music (or a preview) going on
        PausedByScreen();
    }

    private void PausedByScreen()
    {
        Retro.RetroPlay.WhilePaused();
        _input.ScreenOpen();
        _clock.Hold();
        _clock.Speed = 1;
    }

    // The game's frames due by the clock, then whether a picture is due.
    // underScreen: a screen lets the game run under it (the inspector's Run): no button of the player's then
    private TestScreen _testScreen;   // (null: none)
    private readonly CrookedPicture _crooked = new();
    private bool _rushed;   // the frames of the last time ran at once, not at their pace

    private void UpdateGame(bool underScreen = false)
    {
        if (_display.TitleOutOfDate(PerfCounter.Tick()))
            _display.UpdateTitle(_autoTest.Enabled);

        if (_input.Paused)
        {
            Retro.RetroPlay.WhilePaused();
            _clock.Hold();
            Thread.Sleep(10);
            return;
        }

        if (!_rushed && !Recorder.Active && _clock.FixedStep == 0)
            _clock.WaitToBegin(Config.Instance.FpsLimit);
        if (_testRun.Active && !underScreen)
            _testRun.InjectPresses(_runner.FrameCount);
        // the autotest's and TF_HOLD's buttons on top of the player's
        bool guest = Presentation.Input.NetParty.IsGuest;
        int scripted = _autoTest.GetFrameInput() | _testRun.HeldButtons(_runner.FrameCount) | (_sceneMaker?.Buttons(_runner.FrameCount) ?? 0);
        int inputs = underScreen ? 0 : Host.Rendering.WorldMapCamera.Filter(ZeldaGame.MirrorWorld.Buttons(_input.GameButtons(scripted)));   // (the HD map's view takes its buttons)

        var cfg = Config.Instance;
        inputs |= Host.Panel.PlayersMapScreen.Holds();
        double now = _clock.Now;
        if (guest)
            _lan.Holds(inputs);
        int baseSpeed = cfg.GameSpeed >= 2 && !Presentation.Input.NetParty.Running ? 2 : 1;
        int speed = _input.Turbo ? Math.Max(baseSpeed, (int)cfg.TurboSpeed) : _runner.LastWasReplay && ReplayTurbo ? 8 : baseSpeed;
        if (ReplayPlayer.Active)
            speed = Math.Max(1, (int)ReplayPlayer.Speed);
        _clock.Rate = Math.Min(1, ReplayPlayer.Speed);
        if (speed > 1 && !underScreen && !ReplayPlayer.Active)
            Engine.Achievements.AchievementBook.MarkUnclean(_input.Turbo ? "turbo" : "game speed");   // the game run faster than the console
        if (_mapShown && !WorldMapArt.Drawn)
            _clock.TryAgain();   // (the map is the heaviest picture: a card too slow for it is not for the game)
        _mapShown = WorldMapArt.Drawn;
        _clock.Behind(!IsActive);
        _display.FollowScreen(GraphicsDevice, byClock: _testRun.Active || _clock.GaveUp || _testScreen != null);
        _clock.FollowScreen(_testScreen?.Rate ?? _display.FollowedRate, now);
        MotionSmoothing.FrameByFrame = _clock.FrameByFrame;
        _clock.FixedStep = _testRun.Active ? _testRun.SmoothStep(_runner.FrameCount) : 0;
        _clock.Advance(now, speed, Recorder.Active);
        int maxFrames = 4 * speed, ran = 0;
        bool hurries = false;
        if (guest)
        {
            _clock.GameFrames = _lan.Pace(_clock.GameFrames, out hurries);
            maxFrames = Math.Max(maxFrames, (int)_clock.GameFrames);
        }
        // Recording (TF_REC) or TF_FAST: the frames before the next picture wanted run at once, none drawn.
        uint skipTo = Recorder.SkipTo(_runner.FrameCount, _testRun.NextShotFrame);
        if (skipTo > _runner.FrameCount)
            _clock.GameFrames = maxFrames = (int)Math.Min(skipTo - _runner.FrameCount, 2000);
        bool toTitle = _titleClip != null && !_titleClip.AtTitle(_runner.FrameCount);   // (the launcher's picture: the intro run at once)
        if (toTitle)
            _clock.GameFrames = maxFrames = 600;
        // the editor's test getting ready (a loading screen over it): the game's start and the way there run at once
        bool covered = Host.TestCover.Hiding && !_testRun.Active;
        if (covered || _sceneMaker != null)
            _clock.GameFrames = maxFrames = _sceneMaker?.Frames ?? 120;
        _testCover.Update();
        bool readying = SpeedTest.Running?.Readying == true;   // (the way to a place of the speed test, unseen)
        if (readying)
            _clock.GameFrames = maxFrames = 120;
        bool skipped = ReplayPlayer.Skipping(out int skip);   // (the way to the moment asked of a replay)
        if (skipped)
            _clock.GameFrames = maxFrames = Math.Min(skip, 600);
        _rushed = maxFrames > 4 * speed;
        while (_clock.GameFrames >= 1 && ran < maxFrames && (underScreen || !Presentation.Ui.UiScreens.IsOpen && !Api.ModScreens.Instance.IsOpen)   // a screen opened: paused at once
               && !(toTitle && _titleClip.AtTitle(_runner.FrameCount)) && !ReplayPlayer.Waits && BenchmarkRun.Running?.Waits != true)
        {
            _clock.GameFrames -= 1;
            ran++;
            // frames run at once (TF_REC, TF_FAST): TF_HOLD's buttons read at each of them, not once for the whole run
            if (ran > 1 && _testRun.Active && !underScreen)
                inputs = Host.Rendering.WorldMapCamera.Filter(ZeldaGame.MirrorWorld.Buttons(_input.GameButtons(_testRun.HeldButtons(_runner.FrameCount))));
            if (SpeedTest.Running is { } played && underScreen)
                inputs = played.Buttons;   // (each frame's own: the same game however many run at once)
            if (_sceneMaker != null)
                inputs = _input.GameButtons(_sceneMaker.Buttons(_runner.FrameCount));
            RunGameFrame(inputs, speed, hurries || covered || skipped || readying || _sceneMaker != null || _clock.Rate < 1);
            if (_sceneMaker != null)
            {
                _sceneMaker.AfterFrame(_runner.FrameCount, _display.SnesWidth, _display.SnesHeight);
                if (_sceneMaker.Done)
                    break;
            }
        }
        if (ran != 0)
            _sidePanel.AfterFrames();
        if (_sceneMaker is { Done: true })
        {
            _exitConfirmed = true;
            Exit();
        }
        if (ran == maxFrames && _clock.GameFrames > 1)
            _clock.GameFrames = 1;   // too slow to keep up: drop the backlog instead of running in bursts
        // a picture after a frame; with motion smoothing every picture is drawn anew (part of the way)
        if (ran != 0 || MotionSmoothing.Active || BenchmarkRun.Running?.Weighing == true)
            _renderer.Invalidate();

        if (!_clock.PictureDue(now, cfg.FpsLimit, Recorder.Active || _clock.FixedStep > 0))
            SuppressDraw();
    }

    // One frame of the game, with its sound (no sound in turbo, it runs too fast to be heard).
    private void RunGameFrame(int inputs, int speed, bool silent = false)
    {
        CrashReport.Frame(_runner.FrameCount);
        _split.SetSides(_display.PictureRect(GraphicsDevice.Viewport, out _), Config.Instance.ExtendedAspectRatio, _display.SnesHeight);
        long began = System.Diagnostics.Stopwatch.GetTimestamp();
        _runner.RunFrame(inputs);
        SpeedTest.Running?.FrameRun(began);
        BenchmarkRun.Running?.FrameRun(began);
        _renderer.NewGameFrame();
        _split.NewGameFrame();
        if (silent) _audio.SilentFrame();
        else _audio.AfterGameFrame(speed);
    }

    protected override void Draw(GameTime gameTime)
    {
        if (_over)
            return;
        WindowPicture.Begin(GraphicsDevice);
        TextureUpload.PictureBegins();
        if (_mods.Loading)
        {
            _mods.Draw(_spriteBatch);
            _overlays.DrawTouchPad();
            base.Draw(gameTime);
            return;
        }
        MotionSmoothing.Drawing = true;
        _drawing = System.Diagnostics.Stopwatch.GetTimestamp();
        try
        {
            int w = _display.SnesWidth, h = _display.SnesHeight;
            // an effect's scene the options show, drawn first (the game's picture after it: the HD state is shared)
            if (_scenes != null && Presentation.Ui.UiScreens.IsOpen && _scenes.Draw(GraphicsDevice, Content, _spriteBatch, _runner.RenderFlags))
                _renderer.Invalidate();
            if (Presentation.Ui.HudPlaces.TakeRedraw())
            {
                _renderer.Invalidate();   // (the player moves the HUD's pieces, the game waiting)
                _split.Invalidate();
            }
            _sidePanel.Prepare(GraphicsDevice, _spriteBatch, _shaders);
            GpuTimes.Mark(null);
            bool split = SplitScreen.Shown;
            _split.SetSides(_display.PictureRect(GraphicsDevice.Viewport, out _), Config.Instance.ExtendedAspectRatio, h);   // (a menu opened since the frame began)
            if (!split)
                _renderer.Render(w, h, WorldMapArt.RenderFlags(_runner.RenderFlags), _runner.FrameCount, _clock.GameFrames);

            // a side panel (the inspector) keeps the window's right: the picture fits in the rest
            var view = GraphicsDevice.Viewport;
            int reserved = Presentation.Ui.UiScreens.ReservedRight(view.Width, view.Height);
            var picture = _display.PictureRect(reserved > 0 ? new Viewport(0, 0, view.Width - reserved, view.Height) : view, out int scale);
            float turn = StageHost.Turn(view);   // (a mod's scene hangs it crooked)
            Presentation.Ui.HudPlaces.Shown(picture, w, h, turn);
            if (!split)
                _shaders.PaintUnder(picture.Size, w, h);
            // (the mods begin to draw under the HUD: the picture made again, with where its HUD is)
            if (!split)
                _renderer.Render(w, h, WorldMapArt.RenderFlags(_runner.RenderFlags), _runner.FrameCount, _clock.GameFrames);
            // (the game's picture alone, before anything over it; none in the tests, the rushes, a menu or turbo)
            bool noPicture = _testRun.Active && !LaunchArgs.Has("TF_PREVIEWS") || Presentation.Ui.UiScreens.IsOpen || Api.ModScreens.Instance.IsOpen || _input.Paused || _clock.Speed != 1 || reserved > 0
                             || _titleClip != null || turn != 0;
            _previews.Look(_grab, noPicture);
            _moments.Look(_grab, _runner.FrameCount, noPicture);
            Presentation.Ui.UiScreens.Views = null;
            var kept = _shaders.Output = turn != 0 ? null : _grab.Target(GraphicsDevice);
            var at = picture;
            if (turn != 0)
                (_shaders.Output, at) = _crooked.Begin(GraphicsDevice, picture.Size);
            try
            {
                if (split)
                    _split.Draw(at, WorldMapArt.RenderFlags(_runner.RenderFlags), _runner.FrameCount, _clock.GameFrames, h);
                else
                    _shaders.Draw(_renderer.Picture, at, _runner.FrameCount, w, h, _renderer.Hud);
            }
            finally { _shaders.Output = null; }
            if (turn != 0)
            {
                _crooked.Show(GraphicsDevice, _spriteBatch, picture, turn);
                Presentation.Ui.UiScreens.MoveViews(picture.Location - at.Location);
            }
            long pg = Profiler.Begin();   // (each step of it told on its own)
            if (kept != null)
                _grab.Shown(GraphicsDevice, _spriteBatch, picture);
            _grab.Read();
            Profiler.End("to the window", pg);
            if (_titleClip != null)
            {
                _titleClip.AfterGamePicture(GraphicsDevice, _shaders, _renderer, _display, _runner.FrameCount, w, h);
                if (_titleClip.Done)
                {
                    _exitConfirmed = true;
                    Exit();
                }
            }

            StageHost.Draw(GraphicsDevice, _spriteBatch, picture, w, h);
            _sidePanel.Show(GraphicsDevice, _spriteBatch);
            TrialStamp.Draw(_spriteBatch, GraphicsDevice, SidePanel.Playing);

            long po = Profiler.Begin();
            // no turbo badge on the tests' pictures and the trailer's rushes
            _overlays.Draw(picture, w, h, _testRun.Active ? 1 : _clock.Speed, _input.Paused);
            _autoTest.DrawIndicator(_spriteBatch, _pixel, picture, scale);
            if (_testCover.Shown) _testCover.Draw(_spriteBatch, view);
            _overlays.DrawTouchPad();
            GpuTimes.Mark("over the picture");
            Profiler.End("over the picture", po);
        }
        catch (Exception ex)
        {
            GameLog.LogOnce("draw_crash", $"Draw CRASH: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            // the next pictures start clean: a batch left open would refuse them all, the screen black from then on
            try { _spriteBatch.End(); }
            catch (Exception) { }
            WindowPicture.Set(GraphicsDevice);
        }
        finally { MotionSmoothing.Drawing = false; }

        if (_input.PictureWanted)
        {
            _input.PictureWanted = false;
            ScreenPicture.Take(GraphicsDevice);
        }
        Recorder.OnDraw(GraphicsDevice, _runner.FrameCount);
        if (_panel != null)
        {
            _panel.Pictured();
            if (_panel.ShotWanted is { } shot)
            {
                _panel.ShotWanted = null;
                TestRun.SavePicture(GraphicsDevice, shot);
                _panel.ShotSaved(shot);
            }
        }
        if (_optionsTour?.Drawn(GraphicsDevice) == true)
        {
            _exitConfirmed = true;
            Exit();
        }
        // (--TF_SHOTPICTURES=1: the shots' numbers count the pictures drawn, the game's paused frames too: a screen over it)
        _pictures++;
        if (_testRun.Active)
            _testRun.SaveSmooth(GraphicsDevice, _runner.FrameCount, _clock.GameFrames);
        if (_testRun.SaveShot(GraphicsDevice, LaunchArgs.Has("TF_SHOTPICTURES") ? _pictures : _runner.FrameCount))
        {
            Recorder.Finish();
            Exit();
        }
        base.Draw(gameTime);
    }

    protected override void EndDraw()
    {
        WindowPicture.End(GraphicsDevice, _spriteBatch);
        GpuTimes.Mark("to the window");
        SpeedTest.Running?.Drawn(_drawing);
        BenchmarkRun.Running?.Drawn(_drawing);
        _clock.WaitToShow(Config.Instance.FpsLimit);
        _testScreen?.Show();
        long p = Profiler.Begin();
        base.EndDraw();   // the picture shown (waits for the screen with VSync)
        _clock.Shown(_mods.Loading || _rushed || Presentation.Ui.UiScreens.IsOpen || Api.ModScreens.Instance.IsOpen || _input.Paused ? -1 : Config.Instance.FpsLimit);
        Profiler.End("present (GPU + VSync wait)", p);
        GpuTimes.Shown();
        Profiler.FrameShown();
        SpeedTest.Running?.Shown();
        BenchmarkRun.Running?.Shown();
    }

    protected override void OnExiting(object sender, ExitingEventArgs args)
    {
        // Closing the window (its button, Alt+F4) while playing asks first, as Quit game in the pause menu does
        // (closing again while it asks quits).
        if (!_exitConfirmed && _saves.Read && !_testRun.Active && Presentation.Ui.UiScreens.TopName != nameof(Presentation.Ui.PauseScreen))
        {
            args.Cancel = true;
            OpenPauseMenu("Quit");
            return;
        }
        // (closed again while it asks, or from the pause menu: the bugs marked are still asked about, once)
        if (!_exitConfirmed && _saves.Read && ReportBug.AskFirst(SaveAll, Leave))
        {
            args.Cancel = true;
            return;
        }
        End();
        LeftPictures.Release();
        base.OnExiting(sender, args);
    }

    private bool _over;

    // The game left for good: by the platform, or where it has no window to close (Ended).
    private void Quit()
    {
        if (Ended == null)
        {
            Exit();
            return;
        }
        if (_over)
            return;
        End();
        Ended();
    }

    /// <summary>
    /// The player left the game for another app (Android, which may stop it there without a word): what quitting saves
    /// is saved now. Call it from the game's own thread.
    /// </summary>
    public void SaveNow()
    {
        if (_over || _mods == null || _mods.Loading)
            return;
        SaveAll();
        BugLog.WriteNow("the player left for another app");
    }

    private void SaveAll()
    {
        lock (_audio.Lock)
            _saves.SaveOnExit();
        GameSettings.SaveIfChanged();
        Engine.Achievements.AchievementBook.Flush();
    }

    // What is saved and stopped when the game ends, once.
    private void End()
    {
        if (_over)
            return;
        _over = true;
        _lan?.Quit();   // (another's game left first: what is saved is the player's own)
        BugLog.WriteNow("the game was closed");
        if (Modding.ModHooks.Started)
            Modding.ModHooks.Quitting();
        _saves.SaveOnExit();
        GameSettings.SaveIfChanged();   // (the window closed with the options open)
        Engine.Achievements.AchievementBook.Flush();   // the game file's time played and achievements written
        Retro.RetroPlay.Stop();
        Modding.ModLoader.UnloadAll();
        Api.LocalPages.Instance.CloseAll();   // (what a mod left open)
        SideWindows.CloseAll();
        BugLog.Closed();
        GameLog.Close();
        DevPanelLink.Stop();

        _audio.Dispose();
        _pixel?.Dispose();
    }
}
