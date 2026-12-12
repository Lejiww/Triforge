using System;
using System.Windows;

namespace Triforge.DevPanel;

/// <summary>
/// The dev panel: started by the game (--panel) with --pipe NAME, the pipe it listens on for the game. Started by a
/// mod's Publish with --publish BUILD --package DIR --game EXE [--project NAME]: the publish panel (no game).
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        string Arg(string name)
        {
            int i = Array.IndexOf(e.Args, name);
            return i >= 0 && i + 1 < e.Args.Length ? e.Args[i + 1] : null;
        }
        if (Arg("--publish") is { } build)
        {
            // --shot FILE: its picture saved once checked, then closed (the tests' look at it)
            var pw = new PublishWindow(build, Arg("--package"), Arg("--game"), Arg("--project"), Arg("--shot"));
            MainWindow = pw;
            pw.Show();
            return;
        }
        var w = new MainWindow(Arg("--pipe") ?? $"triforge-panel-{Environment.ProcessId}");
        MainWindow = w;
        w.Show();
        // --shot FILE: its picture after a few seconds, then closed (the tests' look at it)
        if (Arg("--shot") is { } shot)
        {
            var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            t.Tick += (_, _) =>
            {
                t.Stop();
                var root = (System.Windows.FrameworkElement)w.Content;
                var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
                bmp.Render(root);
                var png = new System.Windows.Media.Imaging.PngBitmapEncoder();
                png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
                using (var f = System.IO.File.Create(shot))
                    png.Save(f);
                Shutdown();
            };
            t.Start();
        }
    }
}
