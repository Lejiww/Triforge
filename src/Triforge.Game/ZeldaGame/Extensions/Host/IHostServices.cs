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

    /// <summary>The same for BG1 where it follows <paramref name="quarters"/> quarters of the camera's moves, in quarters of
    /// a pixel; the parts of a pixel of its scroll become the picture's.</summary>
    (int X, int Y) Bg1ShiftOffset(int quarters, ref int partX, ref int partY);

    /// <summary>A piece of the HUD may show elsewhere than the game puts it (<see cref="HudShift"/>); false: none does.</summary>
    bool HudMoved { get; }

    /// <summary>How far from where the game puts it a piece of the HUD shows, in the game's pixels ((0, 0): there).</summary>
    (int X, int Y) HudShift(HudPiece piece);

    /// <summary>How far a mods' picture drawn on the HUD at that box shows from there: as the piece it is on, or as what it is a part of (<see cref="Snes.Ppu.ExtObj.Of"/>).</summary>
    (int X, int Y) HudPictureShift(int x, int y, int width, int height, string of);

    /// <summary>The game's HUD is left out of the picture: it is shown beside it (the panel of a second screen, of a phone held upright).</summary>
    bool HudAway => false;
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
    public (int X, int Y) Bg1ShiftOffset(int quarters, ref int partX, ref int partY) => (0, 0);
    public bool HudMoved => false;
    public (int X, int Y) HudShift(HudPiece piece) => (0, 0);
    public (int X, int Y) HudPictureShift(int x, int y, int width, int height, string of) => (0, 0);
}
