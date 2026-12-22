namespace Triforge.Launcher.Shell;

/// <summary>
/// The launcher's window as the bridge uses it: the messages to the page, the window's own buttons, the system's file
/// dialogs. The computers' is <see cref="PhotinoLauncherWindow"/>. Every method may be called from any thread; a dialog
/// answers once the player has chosen (never call one from the window's thread).
/// </summary>
internal interface ILauncherWindow
{
    /// <summary>A message to the page.</summary>
    void Send(string json);

    void Move(int dx, int dy);
    void Grow(int dw, int dh);
    void Minimize();
    void Restore();
    void ToggleMaximized();
    void Close();

    /// <summary>The files the player chose (null or none: cancelled). Filters: a kind's name and its patterns ("*.zip").</summary>
    string[] OpenFiles(string title, bool several, params (string Name, string[] Patterns)[] kinds);

    /// <summary>Where the player wants a new file (null: cancelled). Once it is written: <see cref="Saved"/>.</summary>
    string SaveFile(string title, string name, params (string Name, string[] Patterns)[] kinds);

    /// <summary>The file <see cref="SaveFile"/> named is written.</summary>
    void Saved(string file);
}
