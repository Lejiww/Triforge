using System;
using System.IO;
using System.Threading.Tasks;
using Photino.NET;

namespace Triforge.Launcher.Shell;

/// <summary>The launcher's window on a computer: Photino's (the system's web view), Linux's file dialogs aside (<see cref="GtkFiles"/>).</summary>
internal sealed class PhotinoLauncherWindow(PhotinoWindow window) : ILauncherWindow
{
    public void Send(string json) => window.Invoke(() => window.SendWebMessage(json));
    // (its place given straight: Photino's own Offset and MoveTo keep a window inside the first screen, so it could go to
    // no other one, and hardly moved on a screen not much larger than itself)
    public void Move(int dx, int dy) => window.Invoke(() =>
    {
        var at = window.Location;
        window.Location = new System.Drawing.Point(at.X + dx, at.Y + dy);
    });
    public void Grow(int dw, int dh) => window.Invoke(() => window.SetSize(Math.Max(1024, window.Width + dw), Math.Max(700, window.Height + dh)));
    public void Minimize() => window.Invoke(() => window.SetMinimized(true));
    public void Restore() => window.Invoke(() => window.SetMinimized(false));
    public void ToggleMaximized() => window.Invoke(() => window.SetMaximized(!window.Maximized));
    public void Close() => window.Invoke(() => window.Close());

    public string[] OpenFiles(string title, bool several, params (string Name, string[] Patterns)[] kinds) =>
        Ui(() => OperatingSystem.IsLinux() ? GtkFiles.Open(title, several, kinds) : window.ShowOpenFile(title, Documents, several, kinds));

    public string SaveFile(string title, string name, params (string Name, string[] Patterns)[] kinds) =>
        Ui(() => OperatingSystem.IsLinux() ? GtkFiles.Save(title, FileName(name), kinds) : window.ShowSaveFile(title, Path.Combine(Documents, FileName(name)), kinds));

    public void Saved(string file) { }

    // (a profile's name may hold what no file's name can)
    private static string FileName(string name)
    {
        foreach (char c in "\\/:*?\"<>|")
            name = name.Replace(c, '_');
        return name;
    }

    private static string Documents => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

    // A dialog of the system, shown from the window's thread; its answer.
    private T Ui<T>(Func<T> show)
    {
        T result = default;
        var done = new TaskCompletionSource();
        window.Invoke(() =>
        {
            try { result = show(); }
            finally { done.SetResult(); }
        });
        done.Task.Wait();
        return result;
    }
}
