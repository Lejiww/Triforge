using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Threading;

namespace Triforge.DevPanel;

/// <summary>
/// The automated tests' hooks (nothing without them): TF_PANEL_SHOTS="5,12,30" pictures of the panel at those
/// seconds in TF_PANEL_SHOT_DIR (panel_5.png...); TF_PANEL_DO="8:search=Alpha;9:click=PauseButton;10:cmd=inspector;
/// 11:expand" actions at those seconds; TF_PANEL_QUIT=40 closes the panel then (a test's panel never stays open).
/// </summary>
internal static class TestHooks
{
    public static void Start(MainWindow w)
    {
        string dir = Setting("TF_PANEL_SHOT_DIR");
        foreach (string s in Split("TF_PANEL_SHOTS"))
            if (double.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, out double sec) && dir != null)
                At(sec, () => w.SavePicture(Path.Combine(dir, $"panel_{s}.png")));
        foreach (string a in Split("TF_PANEL_DO"))
        {
            int colon = a.IndexOf(':');
            if (colon < 0 || !double.TryParse(a[..colon], System.Globalization.CultureInfo.InvariantCulture, out double sec))
                continue;
            string act = a[(colon + 1)..];
            string arg = act.Contains('=') ? act[(act.IndexOf('=') + 1)..] : "";
            At(sec, () =>
            {
                if (act.StartsWith("search=")) w.SetSearch(arg);
                else if (act.StartsWith("click=")) w.Click(arg);
                else if (act.StartsWith("cmd=")) w.Command(arg);
                else if (act == "expand") w.ExpandFirstError();
            });
        }
        if (double.TryParse(Setting("TF_PANEL_QUIT"), System.Globalization.CultureInfo.InvariantCulture, out double quit))
            At(quit, () => Application.Current.Shutdown());
    }

    private static string[] Split(string name) =>
        (Setting(name) ?? "").Split(';', ',').Select(x => x.Trim()).Where(x => x.Length != 0).ToArray();

    private static void At(double seconds, Action a)
    {
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(seconds) };
        t.Tick += (_, _) =>
        {
            t.Stop();
            try { a(); }
            catch (Exception ex) { File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "panel_test_errors.txt"), ex + Environment.NewLine); }
        };
        t.Start();
    }

    // A setting of this run, given as --NAME=value on its command line (the game passes its own TF_PANEL_* to the panel
    // it starts): the project reads no environment variable.
    private static string Setting(string name)
    {
        string key = "--" + name + "=";
        foreach (var a in Environment.GetCommandLineArgs())
            if (a.StartsWith(key, StringComparison.Ordinal))
                return a[key.Length..];
        return null;
    }
}
