using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Android.App;
using Android.Content;
using Triforge.Host;
using Triforge.Launcher.Model;

namespace Triforge.Droid;

/// <summary>
/// The system as the launcher uses it, on Android: the game is a screen of this very app (<see cref="GameActivity"/>),
/// and its work with no window (--settings-export, --install-mods...) is done here, in the launcher's process, by the
/// program's own code (<see cref="ProgramRun"/>), one piece at a time.
/// </summary>
internal sealed class AndroidGameSystem(LauncherActivity launcher) : GameSystem
{
    private static readonly object s_work = new();
    private GameRun _run;

    private sealed class GameRun : IGameRun
    {
        private readonly object _lock = new();
        private Action _then;
        public bool HasExited { get; private set; }

        public void WhenOver(Action then)
        {
            lock (_lock)
                if (!HasExited)
                {
                    _then += then;
                    return;
                }
            then();
        }

        public void Over()
        {
            Action then;
            lock (_lock)
            {
                HasExited = true;
                then = _then;
                _then = null;
            }
            then?.Invoke();
        }
    }

    public override string Name => "android";
    public override bool HasGame(string folder) => string.Equals(Path.TrimEndingDirectorySeparator(folder), Path.TrimEndingDirectorySeparator(TriforgeApp.Folder), StringComparison.Ordinal);
    public override Version ApiVersion(string folder) => typeof(Api.Mod).Assembly.GetName().Version;
    public override bool FilmsTitles => false;   // (a second game, hidden: none here; the profiles keep the launcher's picture until they have clips)

    public override IGameRun Play(IReadOnlyList<string> args)
    {
        _run = new GameRun();
        launcher.StartGame(args.ToArray());
        return _run;
    }

    /// <summary>The game's screen closed.</summary>
    public void GameOver() => System.Threading.Tasks.Task.Run(() => _run?.Over());

    public override (int Exit, string Output, string Errors)? Run(IReadOnlyList<string> args, int milliseconds)
    {
        lock (s_work)
        {
            var output = new StringWriter();
            var errors = new StringWriter();
            TextWriter outBefore = Console.Out, errorsBefore = Console.Error;
            int exit;
            try
            {
                Console.SetOut(output);
                Console.SetError(errors);
                string[] a = args.ToArray();
                ProgramRun.Read(a);
                exit = ProgramRun.Work(a) ?? 2;
            }
            catch (Exception ex)
            {
                errors.WriteLine(ex);
                exit = -1;
            }
            finally
            {
                Console.SetOut(outBefore);
                Console.SetError(errorsBefore);
            }
            return (exit, output.ToString(), errors.ToString());
        }
    }

    public override string UpdateFile => "android.apk";

    // The system's own installer, which asks the player and offers to open the new version.
    public override bool InstallUpdate(string file, string version)
    {
        launcher.RunOnUiThread(() =>
        {
            try
            {
                launcher.StartActivity(new Intent(Intent.ActionView).SetDataAndType(UpdateProvider.Address, UpdateProvider.Kind)!
                    .AddFlags(ActivityFlags.GrantReadUriPermission | ActivityFlags.NewTask));
            }
            catch (ActivityNotFoundException) { OpenWeb(Links.GitHub + "/releases/latest"); }
        });
        return false;
    }

    public override void OpenWeb(string address) =>
        launcher.RunOnUiThread(() =>
        {
            try { launcher.StartActivity(new Intent(Intent.ActionView, Android.Net.Uri.Parse(address))); }
            catch (ActivityNotFoundException) { }
        });

    // The phone's Files app, on that folder (FilesProvider).
    public override void OpenFolder(string folder)
    {
        var uri = FilesProvider.Of(Path.Combine(TriforgeApp.Folder, "Profiles"), folder);
        if (uri == null)
            throw new InvalidOperationException("This folder is inside the app: the Files app cannot show it.");
        launcher.RunOnUiThread(() =>
        {
            try
            {
                launcher.StartActivity(new Intent(Intent.ActionView).SetDataAndType(uri, Android.Provider.DocumentsContract.Document.MimeTypeDir)!
                    .AddFlags(ActivityFlags.GrantReadUriPermission | ActivityFlags.GrantWriteUriPermission
                              | ActivityFlags.NewTask | ActivityFlags.ClearTask));   // (opened already, it would show its last page again)
            }
            catch (Exception ex) when (ex is ActivityNotFoundException or Java.Lang.SecurityException)
            {
                Android.Widget.Toast.MakeText(launcher, "Open the Files app: Triforge is in its menu.", Android.Widget.ToastLength.Long)!.Show();
            }
        });
    }
}
