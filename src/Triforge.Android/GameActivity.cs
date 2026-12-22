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
            SetContentView((View)_engine.Services.GetService(typeof(View)));
            WholeScreen();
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
        LauncherActivity.WholeScreen(this);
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
