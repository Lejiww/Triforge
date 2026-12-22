using System;
using System.IO;
using System.Threading.Tasks;
using Photino.NET;

namespace Triforge.Launcher.Shell;

/// <summary>The launcher's window on a computer: Photino's (the system's web view).</summary>
internal sealed class PhotinoLauncherWindow(PhotinoWindow window) : ILauncherWindow
{
    public void Send(string json) => window.Invoke(() => window.SendWebMessage(json));
    public void Move(int dx, int dy) => window.Invoke(() => window.Offset(dx, dy));
    public void Grow(int dw, int dh) => window.Invoke(() => window.SetSize(Math.Max(1024, window.Width + dw), Math.Max(700, window.Height + dh)));
    public void Minimize() => window.Invoke(() => window.SetMinimized(true));
    public void Restore() => window.Invoke(() => window.SetMinimized(false));
    public void ToggleMaximized() => window.Invoke(() => window.SetMaximized(!window.Maximized));
    public void Close() => window.Invoke(() => window.Close());

    public string[] OpenFiles(string title, bool several, params (string Name, string[] Patterns)[] kinds) =>
        Ui(() => window.ShowOpenFile(title, Documents, several, kinds));

    public string SaveFile(string title, string name, params (string Name, string[] Patterns)[] kinds) =>
        Ui(() => window.ShowSaveFile(title, Path.Combine(Documents, name), kinds));

    public void Saved(string file) { }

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
