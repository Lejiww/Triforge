using System;
using System.IO;
using System.Linq;
using Photino.NET;
using Triforge.Launcher.Model;
using Triforge.Launcher.Shell;

namespace Triforge.Launcher;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Crash(e.ExceptionObject as Exception);
        try { return Run(args); }
        catch (Exception ex)
        {
            Crash(ex);
            return 1;
        }
    }

    // A crash written to LauncherData\launcher-error.log (the game's folder), to know why it closed.
    private static void Crash(Exception ex)
    {
        try
        {
            Directory.CreateDirectory(ProfileStore.LauncherFolder);
            File.AppendAllText(Path.Combine(ProfileStore.LauncherFolder, "launcher-error.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {ex}{Environment.NewLine}");
        }
        catch (Exception) { }
    }

    // Once the window exists: back to the middle of the main screen when the place kept is on no screen any more
    // (a screen unplugged since).
    private static void KeepOnAScreen(PhotinoWindow w)
    {
        try
        {
            var r = new System.Drawing.Rectangle(w.Left, w.Top, w.Width, w.Height);
            if (!w.Monitors.Any(m => m.WorkArea.IntersectsWith(r)))
                w.Center();
        }
        catch (Exception) { }
    }

    private static int Run(string[] args)
    {
        LaunchArgs.Read(args);
        if (LaunchArgs.Get("VERSION") != null)   // (a new version tried by the one it is going to replace)
        {
            Console.Out.Write(News.OwnVersion);
            return 0;
        }
        ProgramUpdate.AfterStart();
        ProfileStore.Load();
        Library.FirstTime();
        Library.AddIncluded();
        if (LaunchArgs.Get("TF_SELFTEST") is { Length: > 0 } test)
            return SelfTest.Run(test);
        if (LaunchArgs.Get("TF_STATE") is { Length: > 0 } dump)
        {
            State.Dump(dump);
            return 0;
        }

        if (OpenedFiles.LeftToTheOther(LaunchArgs.Files))
            return 0;
        LinuxDesktop.Prepare();
        var window = new PhotinoWindow()
            .SetLogVerbosity(0)                  // (it would write each message in the terminal the launcher was started from)
            .SetTitle("Triforge")
            .SetChromeless(true)                 // its own title bar, in the page
            .SetUseOsDefaultSize(false)
            .SetUseOsDefaultLocation(false)
            .SetSize(1280, 800)
            .SetMinSize(1024, 700)
            .SetResizable(true)
            .SetContextMenuEnabled(false)
            .SetDevToolsEnabled(LaunchArgs.Get("DEVTOOLS") != null)
            .SetZoom(100)
            .SetMediaAutoplayEnabled(true)
            .SetJavascriptClipboardAccessEnabled(true)
            .SetTemporaryFilesPath(Path.Combine(ProfileStore.LauncherFolder, "webview"));
        if (LaunchArgs.Get("DEVPORT") is { Length: > 0 } port)   // the tests: the web view's page looked at from outside (CDP)
            window.SetBrowserControlInitParameters($"--remote-debugging-port={port}");
        string icon = Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsLinux() ? "Icon.png" : "Icon.ico");   // (GTK reads no compressed .ico)
        if (File.Exists(icon))
            window.SetIconFile(icon);
        var bridge = new Bridge(new PhotinoLauncherWindow(window));
        // the tests: the page's first message written, then the window closes
        if (LaunchArgs.Get("TF_BRIDGETEST") is { Length: > 0 } log)
            bridge.OnReady = text =>
            {
                File.WriteAllText(log, text);
                window.Invoke(() => window.Close());
            };
        // the window where it was left (when that place is still on a screen), and kept when it closes
        if (LauncherSettings.Current.Window is { Width: >= 1024, Height: >= 700 } place)
        {
            window.SetSize(place.Width, place.Height).SetLeft(place.X).SetTop(place.Y);
            if (place.Maximized)
                window.SetMaximized(true);
            window.RegisterWindowCreatedHandler((s, e) => KeepOnAScreen((PhotinoWindow)s));
        }
        else
            window.Center();
        window.RegisterWindowClosingHandler((s, e) =>
        {
            var w = (PhotinoWindow)s;
            var set = LauncherSettings.Current;
            bool max = w.Maximized;
            set.Window = max && set.Window != null
                ? new LauncherSettings.WindowPlace { X = set.Window.X, Y = set.Window.Y, Width = set.Window.Width, Height = set.Window.Height, Maximized = true }
                : new LauncherSettings.WindowPlace { X = w.Left, Y = w.Top, Width = w.Width, Height = w.Height, Maximized = max };
            set.Save();
            return false;   // (true would keep it open)
        });
        window.RegisterWebMessageReceivedHandler((s, m) => bridge.Receive(s, m));
        using var looking = new System.Threading.Timer(_ => bridge.LookForFiles(), null, 1000, 1000);
        // the page, from inside the program, straight into the web view (no file, no address of its own); its pictures
        // and font come through the bridge
        window.LoadRawString(Assets.Page());
        window.WaitForClose();
        return 0;
    }
}
