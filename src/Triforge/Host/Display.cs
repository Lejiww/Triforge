using System;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Host.DevTools;
using Triforge.Snes;
using Triforge.ZeldaGame;
using Triforge.Presentation;
using Triforge.Diagnostics;

namespace Triforge.Host;

/// <summary>
/// The window: its size and fullscreen mode from the settings, VSync, its title (with the FPS counters when ShowFps =
/// Title), and the size of the game's picture (the SNES's 256 x 224 plus the widescreen columns and the taller screen).
/// </summary>
public sealed class Display
{
    // The window is never smaller than this (the HD screens are made to fit it); not for the tests' pictures (TF_SHOT),
    // whose window size is fixed.
    private const int kMinWindowWidth = 960, kMinWindowHeight = 540;   // (16:9: a 1280 x 720 window keeps its height)

    private readonly GraphicsDeviceManager _graphics;
    private readonly GameWindow _window;
    private (int, int, int, int, int, Engine.Settings.ScreenTurn) _appliedDisplay;
    private bool _titlePerf;

    public Display(GraphicsDeviceManager graphics, GameWindow window)
    {
        _graphics = graphics;
        _window = window;
    }

    /// <summary>The game's picture: 256 + the extra columns on both sides.</summary>
    public int SnesWidth { get; private set; } = 256;

    /// <summary>The game's picture: 224, or 240 with the taller screen.</summary>
    public int SnesHeight { get; private set; } = 224;

    private static bool MinWindow => !TestRun.Requested;

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_SetWindowMinimumSize(IntPtr window, int minW, int minH);

    [StructLayout(LayoutKind.Sequential)]
    private struct SdlDisplayMode
    {
        public uint Format;
        public int Width, Height, RefreshRate;
        public IntPtr DriverData;
    }

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_GetWindowDisplayIndex(IntPtr window);

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_GetCurrentDisplayMode(int display, out SdlDisplayMode mode);

    private int _screenRate = -1, _screenRateAge;

    /// <summary>The refreshes a second of the screen the window is on (0: not known). Asked again now and then: the
    /// window may be moved to another screen, the screen's rate changed.</summary>
    private int ScreenRate
    {
        get
        {
            if (_screenRate >= 0 && ++_screenRateAge < 120)
                return _screenRate;
            _screenRateAge = 0;
            _screenRate = 0;
            if (OperatingSystem.IsAndroid())
                return 0;
            try
            {
                int display = SDL_GetWindowDisplayIndex(_window.Handle);
                if (display >= 0 && SDL_GetCurrentDisplayMode(display, out var mode) == 0)
                    _screenRate = Math.Max(0, mode.RefreshRate);
            }
            catch (Exception ex) { GameLog.LogOnce("screenrate", "the screen's refresh rate: " + ex.Message); }
            return _screenRate;
        }
    }

    // The pictures wait for the screen's refresh: with VSync, and with an FPS limit the screen does not go beyond (more
    // pictures than it shows would only make it skip some of them, unevenly). Max without VSync never waits.
    private bool Waits(Config cfg) => cfg.VSync || cfg.FpsLimit > 0 && !_byClock && ScreenRate > 0 && cfg.FpsLimit >= ScreenRate;
    private bool _byClock = TestRun.Requested;   // (a test's pictures follow no screen)

    /// <summary>The refreshes a second the pictures follow, one picture each (0: the FPS limit paces them).</summary>
    public int FollowedRate
    {
        get
        {
            var cfg = Config.Instance;
            return !_byClock && _graphics.SynchronizeWithVerticalRetrace && ScreenRate > 0 && (cfg.FpsLimit == 0 || cfg.FpsLimit >= ScreenRate) ? ScreenRate : 0;
        }
    }

    /// <summary>
    /// ExtendedAspectRatio = auto: extra columns on each side so the picture has the shape of the screen
    /// (the chosen Resolution, or the desktop), within the PPU's 160 extra columns. Same features as the
    /// config parser adds for a fixed widescreen ratio.
    /// 21:9 is a family's name more than a shape (3440 x 1440 is 21.5:9, 3840 x 1600 is 21.6:9): on such a screen it takes
    /// the screen's own shape too, no thin bars left on the sides.
    /// </summary>
    public static void ResolveAutoAspect(Config cfg)
    {
        int h = cfg.ExtendY ? 240 : 224;
        bool ultraWide = !cfg.AutoAspect && cfg.ExtendedAspectRatio == (h * 21 / 9 - 256) / 2;
        if (!cfg.AutoAspect && !ultraWide)
            return;
        double aspect;
        if (cfg.WindowWidth > 0 && cfg.WindowHeight > 0)
            aspect = (double)cfg.WindowWidth / cfg.WindowHeight;
        else
        {
            var mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            aspect = (double)mode.Width / mode.Height;
            if (OperatingSystem.IsAndroid() && aspect < 1)
                aspect = 1 / aspect;   // (a phone's screen as it is held upright; the game is played lying down)
        }
        if (s_upright)
            aspect = 0;   // (played upright: the game's own shape, as wide as the screen)
        if (ultraWide && aspect is (< 2.3 or > 2.45))
            return;   // (another kind of screen: the shape asked for, with its bars)
        int extra = (int)Math.Round((aspect * h - 256) / 2);
        cfg.ExtendedAspectRatio = (byte)Math.Clamp(extra, 0, (int)Ppu.kPpuExtraLeftRight);
        if (ultraWide)
            return;   // (its features: already set as the option says)
        if (cfg.ExtendedAspectRatio != 0)
            cfg.Features0 |= (cfg.UnchangedSprites ? 0 : Features.kFeatures0_ExtendScreen64) | Features.kFeatures0_WidescreenVisualFixes;
    }

    private static bool s_upright;

    /// <summary>The window is upright, as a phone held so: the picture has the game's own shape, never a wide one.</summary>
    public bool IsUpright => s_upright;

    /// <summary>The options may have changed: the way the screen is held, the second screen (the Android app asks the system for them).</summary>
    public static Action ScreensChosen { get; set; }

    /// <summary>The window became upright, or is no more (a phone turned): the picture's shape is to be made again.</summary>
    public bool Turned(Viewport view)
    {
        bool now = Presentation.Input.Upright.Is(view.Width, view.Height);
        if (now == s_upright)
            return false;
        s_upright = now;
        return true;
    }

    /// <summary>The picture's size, as the C's main.c: g_snes_width = extended_aspect_ratio * 2 + 256.</summary>
    public void SetPictureSize(Config cfg)
    {
        SnesWidth = cfg.ExtendedAspectRatio * 2 + 256;
        SnesHeight = cfg.ExtendY ? 240 : 224;
    }

    private (int Width, int Height)? _keptShape, _keptWindow;

    /// <summary>From now on another shape of the picture does not make the window again, and a window left for the full screen
    /// comes back with the size it has now (the speed test's); or all as ever.</summary>
    public void KeepWindow(bool keep)
    {
        var now = _graphics.GraphicsDevice.PresentationParameters;
        _keptShape = keep ? (SnesWidth, SnesHeight) : null;
        _keptWindow = keep ? (now.BackBufferWidth, now.BackBufferHeight) : null;
    }

    private (int, int, int, int, int, Engine.Settings.ScreenTurn) DisplayKey()
    {
        var cfg = Config.Instance;
        // (a phone's window is the whole screen whatever the picture's shape: the screen is not to be set up again, and
        // perhaps lost, for a new aspect ratio)
        if (OperatingSystem.IsAndroid())
            return (0, 0, 0, 0, 0, Engine.Settings.SettingsStore.General.Display.Orientation);
        return (cfg.WindowWidth, cfg.WindowHeight, cfg.Fullscreen, _keptShape?.Width ?? SnesWidth, _keptShape?.Height ?? SnesHeight, Engine.Settings.SettingsStore.General.Display.Orientation);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SdlRect
    {
        public int X, Y, Width, Height;
    }

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_GetDisplayUsableBounds(int display, out SdlRect rect);

    // The window the game takes by itself: the largest whole multiple of its picture that leaves some of the desktop to be seen.
    private (int, int) WindowOfItsOwn()
    {
        var mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
        var (w, h) = (mode.Width, mode.Height - 48);   // (a task bar, where the system does not say)
        try
        {
            if (SDL_GetDisplayUsableBounds(Math.Max(0, SDL_GetWindowDisplayIndex(_window.Handle)), out var free) == 0 && free is { Width: > 0, Height: > 0 })
                (w, h) = (free.Width, free.Height);
        }
        catch (Exception ex) { GameLog.LogOnce("usable", "the desktop's free part: " + ex.Message); }
        const int Bar = 32;   // the window's title
        int scale = (int)Math.Clamp(Math.Min(w * 0.97 / SnesWidth, (h - Bar) * 0.97 / SnesHeight), 1, 10);
        GameLog.LogOnce("window", $"the window: {SnesWidth * scale} x {SnesHeight * scale}, in {w} x {h} free on a screen of {mode.Width} x {mode.Height}");
        return (SnesWidth * scale, SnesHeight * scale);
    }

    // The window's size of before 1.0.6, x1 to x6: the size it gave, once and for all (x3, the usual one: as the screen has the room).
    private void TakeOldScale(Config cfg)
    {
        var d = Engine.Settings.SettingsStore.General.Display;
        if (d.WindowScale is not { } scale)
            return;
        d.WindowScale = null;
        if (scale is < 1 or 3 or > 10 || d.Fullscreen || cfg.WindowWidth > 0 || OperatingSystem.IsAndroid())
            return;
        (cfg.WindowWidth, cfg.WindowHeight) = (Math.Max(SnesWidth * scale, kMinWindowWidth), Math.Max(SnesHeight * scale, kMinWindowHeight));
        d.Resolution = $"{cfg.WindowWidth}x{cfg.WindowHeight}";
    }

    /// <summary>
    /// Window / fullscreen size from WindowSize ("Auto" or WxH) and Fullscreen: windowed = WxH, or as large as the screen has the
    /// room for; fullscreen = WxH as a real video mode switch, or the desktop resolution (borderless) when WindowSize is Auto.
    /// </summary>
    public void ApplyMode()
    {
        var cfg = Config.Instance;
        TakeOldScale(cfg);
        bool fixedSize = cfg.WindowWidth > 0 && cfg.WindowHeight > 0;
        bool fullscreen = cfg.Fullscreen != 0;
        if (fullscreen && fixedSize && !IsMode(cfg.WindowWidth, cfg.WindowHeight))
            fixedSize = false;   // (a window's size the screen has no mode for)
        int w, h;
        if (fixedSize)
            (w, h) = (cfg.WindowWidth, cfg.WindowHeight);
        else if (fullscreen)
            (w, h) = (GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width, GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height);
        else
            (w, h) = WindowOfItsOwn();
        if (OperatingSystem.IsAndroid())   // (the whole screen: no window, no video mode)
        {
            var mode = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
            (w, h) = (Math.Max(mode.Width, mode.Height), Math.Min(mode.Width, mode.Height));
            const DisplayOrientation Lying = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight, Upright = DisplayOrientation.Portrait | DisplayOrientation.PortraitDown;
            _graphics.SupportedOrientations = Engine.Settings.SettingsStore.General.Display.Orientation switch
            {
                Engine.Settings.ScreenTurn.Portrait => Upright, Engine.Settings.ScreenTurn.Auto => Lying | Upright, _ => Lying,
            };
            fullscreen = true;
            fixedSize = false;
        }
        if (!fullscreen && _keptWindow is { } kept)
            (w, h) = kept;
        if (!fullscreen && MinWindow)
            (w, h) = (Math.Max(w, kMinWindowWidth), Math.Max(h, kMinWindowHeight));
        _graphics.HardwareModeSwitch = fullscreen && fixedSize;
        _graphics.PreferredBackBufferWidth = w;
        _graphics.PreferredBackBufferHeight = h;
        _graphics.IsFullScreen = fullscreen;
        // Waiting for the screen's refresh (no tearing) the picture rate can't pass the refresh rate the driver really
        // uses; without, the FPS limit paces drawing by itself.
        _graphics.SynchronizeWithVerticalRetrace = Waits(cfg);
        _appliedDisplay = DisplayKey();
        _graphics.ApplyChanges();
        ScreensChosen?.Invoke();   // (the window takes its new shape by itself, once the system has turned)
        if (MinWindow && !OperatingSystem.IsAndroid())
            try { SDL_SetWindowMinimumSize(_window.Handle, kMinWindowWidth, kMinWindowHeight); }
            catch (Exception ex) { GameLog.LogOnce("minsize", "window minimum size: " + ex.Message); }
    }

    private static bool IsMode(int width, int height)
    {
        foreach (var m in GraphicsAdapter.DefaultAdapter.SupportedDisplayModes)
            if (m.Width == width && m.Height == height)
                return true;
        return false;
    }

    /// <summary>
    /// The options menu changed a setting: only a change of the window / screen settings resizes the window (a size
    /// set with the mouse stays); VSync alone keeps the size.
    /// </summary>
    public void ApplyLiveChanges(GraphicsDevice gd)
    {
        var cfg = Config.Instance;
        bool vsync = Waits(cfg);
        if (DisplayKey() != _appliedDisplay)
            ApplyMode();
        else if (OperatingSystem.IsAndroid())
            _graphics.SynchronizeWithVerticalRetrace = vsync;   // (the system always waits for its screen: nothing to apply)
        else if (_graphics.SynchronizeWithVerticalRetrace != vsync)
        {
            _graphics.PreferredBackBufferWidth = gd.PresentationParameters.BackBufferWidth;
            _graphics.PreferredBackBufferHeight = gd.PresentationParameters.BackBufferHeight;
            _graphics.SynchronizeWithVerticalRetrace = vsync;
            if (!SetWaiting(vsync))
                _graphics.ApplyChanges();
        }
        ScreensChosen?.Invoke();
    }

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern int SDL_GL_SetSwapInterval(int interval);

    // The pictures wait for the screen from now on, or not: that alone (the whole mode applied again resets the window
    // and the screen, seen as a blink when it comes in the middle of the game).
    private static bool SetWaiting(bool vsync)
    {
        if (OperatingSystem.IsAndroid())
            return false;
        try { return SDL_GL_SetSwapInterval(vsync ? 1 : 0) == 0; }
        catch (Exception ex)
        {
            GameLog.LogOnce("swapinterval", "waiting for the screen: " + ex.Message);
            return false;
        }
    }

    /// <summary>Each picture: whether they wait for the screen, set again when it changed (the window came to a screen of
    /// another rate; <paramref name="byClock"/>: the screen is not to be followed now).</summary>
    public void FollowScreen(GraphicsDevice gd, bool byClock)
    {
        _byClock = byClock;
        if (_graphics.SynchronizeWithVerticalRetrace != Waits(Config.Instance))
            ApplyLiveChanges(gd);
    }

    /// <summary>The FPS counters' place changed (ShowFps), or they ticked while in the title.</summary>
    public bool TitleOutOfDate(bool perfTick) => perfTick || PerfCounter.InTitle != _titlePerf;

    /// <summary>The window's title, with the FPS / UPS counters when ShowFps = Title.</summary>
    public void UpdateTitle(bool autoTest)
    {
        _titlePerf = PerfCounter.InTitle;
        string title = "The Legend of Zelda: A Link to the Past" + (autoTest ? " [AUTOTEST]" : "");
        if (_titlePerf)
            title += " - " + PerfCounter.Text(PerfCounter.TitleMode);
        if (_window.Title != title)
            _window.Title = title;
    }

    /// <summary>
    /// Where the picture goes in the window, centred: the largest whole multiple of its size, or with FillScreen the
    /// largest size that keeps its shape. <paramref name="scale"/>: the whole multiple.
    /// </summary>
    public Rectangle PictureRect(Viewport view, out int scale)
    {
        int viewW = view.Width, viewH = view.Height, top = 0;
        if (Presentation.Input.Upright.Is(viewW, viewH))
        {
            var part = Presentation.Input.Upright.Parts(viewW, viewH, SnesWidth, SnesHeight).Picture;
            (top, viewH) = (part.Y, part.Height);
        }
        int scaledW, scaledH;
        scale = Math.Max(1, Math.Min(viewW / SnesWidth, viewH / SnesHeight));
        if (Config.Instance.FillScreen)
        {
            float f = Math.Min((float)viewW / SnesWidth, (float)viewH / SnesHeight);
            scaledW = (int)Math.Round(SnesWidth * f);
            scaledH = (int)Math.Round(SnesHeight * f);
        }
        else
        {
            scaledW = SnesWidth * scale;
            scaledH = SnesHeight * scale;
        }
        return new Rectangle((viewW - scaledW) / 2, top + (viewH - scaledH) / 2, scaledW, scaledH);
    }
}
