using System;
using System.Linq;
using Android.App;
using Android.Content;
using Android.Graphics;
using Android.Hardware.Display;
using Android.OS;
using Android.Opengl;
using Android.Views;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Engine.Settings;
using Triforge.Host;
using Screen = Android.Views.Display;
using ScreenWindow = Android.App.Presentation;   // (Triforge has a Presentation and a Display of its own)

namespace Triforge.Droid;

/// <summary>
/// The other screen of a device that has two (AYN Thor, Ayaneo Pocket DS...), or one connected to it: a window of the game
/// there, given to <see cref="SecondScreen"/>. The game's thread draws in it with the context it draws the game with, which
/// is lent to that window for one picture and given back.
/// </summary>
internal sealed class SecondDisplay : Java.Lang.Object, DisplayManager.IDisplayListener, ISurfaceHolderCallback
{
    private const int kSettle = 200;   // milliseconds: a screen just connected says its size in several times

    private readonly Activity _activity;
    private readonly DisplayManager _displays;
    private readonly Handler _ui = new(Looper.MainLooper!);
    private readonly object _lock = new();
    private ScreenWindow _window;
    private bool _front;
    private int _asked;

    // the window's surface (the system's thread gives and takes it), and what the game's thread made of it
    private Surface _surface;
    private EGLSurface _target;
    private EGLDisplay _targetOf;

    public SecondDisplay(Activity activity)
    {
        _activity = activity;
        _displays = (DisplayManager)activity.GetSystemService(Context.DisplayService);
        SecondScreen.Show = Show;
        _displays!.RegisterDisplayListener(this, _ui);
    }

    /// <summary>The game is in front, or no more: its window on the other screen comes and goes with it.</summary>
    public void Front(bool front)
    {
        _front = front;
        Place();
    }

    public void Close()
    {
        _displays.UnregisterDisplayListener(this);
        Front(false);
    }

    public void OnDisplayAdded(int displayId) => PlaceSoon();
    public void OnDisplayRemoved(int displayId) => PlaceSoon();
    public void OnDisplayChanged(int displayId) => PlaceSoon();

    private void PlaceSoon()
    {
        int asked = ++_asked;
        _ui.PostDelayed(() =>
        {
            if (asked == _asked)
                Place();
        }, kSettle);
    }

    // ---------------------------------------------------------------- the window (the system's thread)

    /// <summary>The window on the screen it is wanted on now, if any: once more after the player's choice changed.</summary>
    public void Place()
    {
        var wanted = _front && !_activity.IsFinishing ? Choose() : null;
        if (_window != null && wanted != null && _window.IsShowing && _window.Display?.DisplayId == wanted.DisplayId)
            return;
        var old = _window;
        _window = null;
        try { old?.Dismiss(); }
        catch (Java.Lang.Exception ex) { TriforgeApp.Note(ex); }   // (its screen is gone)
        if (wanted == null)
            return;
        try
        {
            var window = new ScreenWindow(_activity, wanted, Android.Resource.Style.ThemeBlackNoTitleBarFullScreen);
            // never the keys' window: the controller stays the game's
            window.Window!.AddFlags(WindowManagerFlags.NotFocusable | WindowManagerFlags.KeepScreenOn);
            window.SetCancelable(false);
            var view = new SurfaceView(window.Context);
            SecondScreen.Density = window.Context.Resources?.DisplayMetrics?.Density ?? 1;
            view.Holder!.AddCallback(this);
            view.Touch += (_, e) =>
            {
                e.Handled = true;
                // (one finger: the first one down)
                TouchStep? step = e.Event?.ActionMasked switch
                {
                    MotionEventActions.Down => TouchStep.Down, MotionEventActions.Move => TouchStep.Move,
                    MotionEventActions.Up or MotionEventActions.Cancel => TouchStep.Up, _ => null,
                };
                if (step is { } what && view is { Width: > 0, Height: > 0 })
                    SecondScreen.Touch(what, e.Event.GetX() / view.Width, e.Event.GetY() / view.Height);
            };
            window.SetContentView(view);
            window.Window.DecorView.SystemUiFlags = SystemUiFlags.LayoutStable | SystemUiFlags.LayoutHideNavigation | SystemUiFlags.LayoutFullscreen
                                                    | SystemUiFlags.HideNavigation | SystemUiFlags.Fullscreen | SystemUiFlags.ImmersiveSticky;
            window.Show();
            _window = window;
        }
        catch (Java.Lang.Exception ex)   // (the screen went away meanwhile, or the system keeps it for itself)
        {
            TriforgeApp.Note(ex);
        }
    }

    // The screen to use: one the system lets an app show something on, that is on, and is not the game's own under another name.
    private Screen Choose()
    {
        var choice = SettingsStore.General.Display.SecondScreen;
        if (choice == SecondScreenMode.Never)
            return null;
        var own = _activity.WindowManager!.DefaultDisplay!;
        var (ownWide, ownHigh) = SizeOf(own);
        return _displays.GetDisplays(DisplayManager.DisplayCategoryPresentation)!
            .Where(d => d.DisplayId != own.DisplayId && d.IsValid && d.State != DisplayState.Off && (d.Flags & DisplayFlags.Private) == 0)
            .Where(d => d.Name != own.Name || SizeOf(d) != (ownWide, ownHigh))
            .Where(d => choice == SecondScreenMode.Always || BuiltIn(d))
            .OrderBy(d => SizeOf(d).Wide * (long)SizeOf(d).High).FirstOrDefault();
    }

    // Part of the device, not a television on its plug: nothing in Android says it, the consoles' names and the screen's own do.
    private static bool BuiltIn(Screen display)
    {
        string device = $"{Build.Manufacturer} {Build.Model} {Build.Device}";
        bool Has(string text, string word) => text?.Contains(word, StringComparison.OrdinalIgnoreCase) == true;
        return Has(device, "Thor") || Has(device, "Pocket DS") || Has(device, "PocketDS") || Has(display.Name, "Built-in");
    }

    private static (int Wide, int High) SizeOf(Screen display)
    {
        var size = new Point();
        display.GetRealSize(size);
        return (size.X, size.Y);
    }

    public void SurfaceCreated(ISurfaceHolder holder) { }

    public void SurfaceChanged(ISurfaceHolder holder, Format format, int width, int height)
    {
        lock (_lock)
        {
            Drop();
            _surface = holder.Surface;
            SecondScreen.Size = new Microsoft.Xna.Framework.Point(width, height);
        }
    }

    public void SurfaceDestroyed(ISurfaceHolder holder)
    {
        lock (_lock)   // (not while a picture is drawn there; a window already replaced takes nothing from the new one)
        {
            if (_surface != null && !ReferenceEquals(_surface, holder.Surface) && !_surface.Equals(holder.Surface))
                return;
            Drop();
            _surface = null;
            SecondScreen.Size = Microsoft.Xna.Framework.Point.Zero;
        }
    }

    private void Drop()
    {
        if (_target != null)
            EGL14.EglDestroySurface(_targetOf, _target);
        _target = null;
    }

    // ---------------------------------------------------------------- the picture (the game's thread)

    private bool Show(GraphicsDevice gd, SpriteBatch batch, Texture2D picture)
    {
        lock (_lock)
        {
            if (_surface is not { IsValid: true })
                return false;
            var display = EGL14.EglGetCurrentDisplay();
            var context = EGL14.EglGetCurrentContext();
            var draw = EGL14.EglGetCurrentSurface(EGL14.EglDraw);
            var read = EGL14.EglGetCurrentSurface(EGL14.EglRead);
            if (_target == null && !Make(display, context))
                return Failed("made");
            if (!EGL14.EglMakeCurrent(display, _target, _target, context))
            {
                EGL14.EglMakeCurrent(display, draw, read, context);
                return Failed("drawn on");
            }
            bool shown;
            var view = gd.Viewport;
            try
            {
                EGL14.EglSwapInterval(display, 0);   // (the game's own screen keeps the time)
                // (MonoGame counts a window's lines from its own window's foot)
                gd.Viewport = new Viewport(0, gd.PresentationParameters.BackBufferHeight - picture.Height, picture.Width, picture.Height);
                batch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp);
                batch.Draw(picture, Microsoft.Xna.Framework.Vector2.Zero, Microsoft.Xna.Framework.Color.White);
                batch.End();
                shown = EGL14.EglSwapBuffers(display, _target);
            }
            finally
            {
                EGL14.EglMakeCurrent(display, draw, read, context);
                gd.Viewport = view;
            }
            return shown || Failed("shown");
        }
    }

    // A surface as the game's context draws them.
    private bool Make(EGLDisplay display, EGLContext context)
    {
        var id = new int[1];
        var configs = new EGLConfig[1];
        var count = new int[1];
        if (!EGL14.EglQueryContext(display, context, EGL14.EglConfigId, id, 0)
            || !EGL14.EglChooseConfig(display, new[] { EGL14.EglConfigId, id[0], EGL14.EglNone }, 0, configs, 0, 1, count, 0) || count[0] == 0)
            return false;
        var made = EGL14.EglCreateWindowSurface(display, configs[0], _surface, new[] { EGL14.EglNone }, 0);
        if (made == null || made.Equals(EGL14.EglNoSurface))
            return false;
        (_target, _targetOf) = (made, display);
        return true;
    }

    // The panel is not there then: the game's own screen has the HUD again.
    private bool Failed(string what)
    {
        Diagnostics.GameLog.LogOnce("second screen", $"the second screen could not be {what} (EGL error 0x{EGL14.EglGetError():x})");
        Drop();
        _surface = null;
        SecondScreen.Size = Microsoft.Xna.Framework.Point.Zero;
        return false;
    }
}
