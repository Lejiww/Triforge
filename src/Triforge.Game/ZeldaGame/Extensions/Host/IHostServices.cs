namespace Triforge.ZeldaGame;

/// <summary>What the game asks of the program running it: its additions to the C, its screens, its pictures.</summary>
public interface IHostServices
{
    /// <summary>
    /// The port's additions on top of the C (options menu entries, widescreen, HD captures...); off, the engine stays
    /// byte-identical to the C reference (ZeldaDiff).
    /// </summary>
    bool PortAdditions { get; }

    /// <summary>The HD options screen opened over the paused game (Select in the item menu, the file select's OPTIONS).</summary>
    void OpenOptions();

    /// <summary>Back to the title screen, as the pause menu's reset does (from outside a game frame).</summary>
    void ResetToTitle();

    /// <summary>The program closes, as the pause menu's quit once confirmed (from outside a game frame).</summary>
    void Quit();

    /// <summary>
    /// The picture's shape imposed (a game played together: the host's), whatever the settings and the window say:
    /// the wide view's extra columns each side (0-96), the taller screen (240 lines), the wide camera. Null: the
    /// settings' own again.
    /// </summary>
    void ImposeViewShape((int Sides, bool Taller, bool WideCamera)? shape);

    /// <summary>Motion smoothing: a game frame's first picture notes its wide-camera shift.</summary>
    void NoteViewShift(int x, int y);

    /// <summary>Motion smoothing: the offset every picture adds to the wide-camera shift ((0, 0) without).</summary>
    (int X, int Y) ViewShiftOffset();
}

/// <summary>
/// A program with no screens of its own (the tools, ZeldaDiff): nothing to open, no smoothing. With
/// <c>portAdditions: false</c> the game is exactly the C.
/// </summary>
public sealed class HeadlessServices : IHostServices
{
    public HeadlessServices(bool portAdditions = true) => PortAdditions = portAdditions;

    public bool PortAdditions { get; }
    public void OpenOptions() { }
    public void ResetToTitle() { }
    public void Quit() { }
    public void ImposeViewShape((int Sides, bool Taller, bool WideCamera)? shape) { }
    public void NoteViewShift(int x, int y) { }
    public (int X, int Y) ViewShiftOffset() => (0, 0);
}
