using System;
using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Microsoft.Xna.Framework;
using Triforge.Host;

namespace Triforge.Droid;

/// <summary>
/// The game, played: a screen of its own, in a process of its own that ends with it, so that each game starts afresh
/// as the program does on a computer. Its arguments are the program's (--profile, --assets), from the launcher.
/// </summary>
[Activity(Process = ":game", Exported = false, Theme = "@android:style/Theme.Black.NoTitleBar.Fullscreen",
    ScreenOrientation = ScreenOrientation.SensorLandscape, LaunchMode = LaunchMode.SingleTop,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.ScreenSize
                           | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.UiMode | ConfigChanges.Navigation | ConfigChanges.Density)]
public sealed class GameActivity : AndroidGameActivity
{
    public const string Arguments = "args";

    private TriforgeEngine _engine;

    protected override void OnCreate(Bundle bundle)
    {
        base.OnCreate(bundle);
        try
        {
            string[] args = Intent?.GetStringArrayExtra(Arguments) ?? Array.Empty<string>();
            LaunchArgs.Use(args);
            ProgramRun.Read(args);
            if (!ZeldaGame.GameFolders.Chosen || !System.IO.File.Exists(ZeldaGame.GameFolders.AssetsFile))
            {
                Finish();
                return;
            }
            TriforgeEngine.Ended = () => RunOnUiThread(Finish);
            _engine = new TriforgeEngine();
            _engine.Content = new EsContent(_engine.Services, _engine.Content.RootDirectory);
            var view = (View)_engine.Services.GetService(typeof(View));
            SetContentView(view);
            WholeScreen();
            Fingers(view);
            BackPress.Listen(this, Presentation.Input.TouchPad.PressMenu);
            _engine.Run();
        }
        catch (Exception ex)
        {
            TriforgeApp.Note(ex);
            Finish();
        }
    }

    private void WholeScreen()
    {
        Window!.AddFlags(WindowManagerFlags.KeepScreenOn);
        // the system's bars away (a swipe from the edge shows them), under a notch too
        if (OperatingSystem.IsAndroidVersionAtLeast(28))
        {
            var l = Window!.Attributes!;
            l.LayoutInDisplayCutoutMode = LayoutInDisplayCutoutMode.ShortEdges;
            Window.Attributes = l;
        }
        Window!.DecorView.SystemUiFlags = SystemUiFlags.LayoutStable | SystemUiFlags.LayoutHideNavigation | SystemUiFlags.LayoutFullscreen
                                          | SystemUiFlags.HideNavigation | SystemUiFlags.Fullscreen | SystemUiFlags.ImmersiveSticky;
        // (once more after the first layout: the room of the bars would stay empty)
        Window.DecorView.RequestApplyInsets();
    }

    // What the buttons on the screen need from the system: how big a finger is there, the holes in the screen, the
    // vibration, and the system's own gestures kept off them (a thumb sliding on the cross would go Back).
    private void Fingers(View view)
    {
        var pad = Resources!.DisplayMetrics!;
        Presentation.Input.TouchPad.Density = pad.Density;
        if (OperatingSystem.IsAndroidVersionAtLeast(28))
            view.SetOnApplyWindowInsetsListener(new Holes());
        Presentation.Input.TouchPad.Pressed += () =>
        {
            if (Engine.Settings.SettingsStore.General.Touch.Vibration)
                RunOnUiThread(() => view.PerformHapticFeedback(FeedbackConstants.VirtualKey));
        };
        if (OperatingSystem.IsAndroidVersionAtLeast(29))
            Presentation.Input.TouchPad.Placed += () =>
            {
                var parts = new System.Collections.Generic.List<Android.Graphics.Rect>();
                if (Presentation.Input.TouchPad.Shown)
                    foreach (var (_, box) in Presentation.Input.TouchPad.Parts())
                        parts.Add(new Android.Graphics.Rect(box.X, box.Y, box.Right, box.Bottom));
                RunOnUiThread(() => view.SystemGestureExclusionRects = parts);
            };
    }

    private sealed class Holes : Java.Lang.Object, View.IOnApplyWindowInsetsListener
    {
        public WindowInsets OnApplyWindowInsets(View v, WindowInsets insets)
        {
            var holes = new System.Collections.Generic.List<Rectangle>();
            if (insets!.DisplayCutout?.BoundingRects is { } rects)
                foreach (var r in rects)
                    holes.Add(new Rectangle(r.Left, r.Top, r.Width(), r.Height()));
            Presentation.Input.TouchPad.Holes = holes.ToArray();
            return insets;
        }
    }

    public override void OnWindowFocusChanged(bool hasFocus)
    {
        base.OnWindowFocusChanged(hasFocus);
        if (hasFocus)
            WholeScreen();
    }

    // Another app in front: Android may end this one there without a word.
    protected override void OnPause()
    {
        try { _engine?.SaveNow(); }
        catch (Exception ex) { TriforgeApp.Note(ex); }
        base.OnPause();
    }

    // A touch shorter than one of the game's updates is gone before it reads the fingers: each finger lifted is told to it.
    private readonly System.Collections.Generic.Dictionary<int, (Vector2 At, long When)> _down = new();

    public override bool DispatchTouchEvent(MotionEvent e)
    {
        long now = System.Environment.TickCount64;
        bool taken = base.DispatchTouchEvent(e);
        if (e == null || Window?.DecorView is not { Width: > 0, Height: > 0 } all)
            return taken;
        int i = e.ActionIndex, finger = e.GetPointerId(i);
        switch (e.ActionMasked)
        {
            case MotionEventActions.Down or MotionEventActions.PointerDown:
                _down[finger] = (new Vector2(e.GetX(i) / all.Width, e.GetY(i) / all.Height), now);
                break;
            case MotionEventActions.Up or MotionEventActions.PointerUp:
                if (_down.Remove(finger, out var d))
                    Presentation.Input.TouchPad.Ended(d.At, d.When);
                break;
            case MotionEventActions.Cancel:
                _down.Clear();
                break;
        }
        return taken;
    }

    // Back is the menu's button, not the way out.
    public override bool DispatchKeyEvent(KeyEvent e)
    {
        if (e?.KeyCode == Keycode.Back && (e.Source & InputSourceType.Gamepad) != InputSourceType.Gamepad)
        {
            if (e.Action == KeyEventActions.Down && e.RepeatCount == 0)
                Presentation.Input.TouchPad.PressMenu();
            return true;
        }
        return base.DispatchKeyEvent(e);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Process.KillProcess(Process.MyPid());
    }
}
