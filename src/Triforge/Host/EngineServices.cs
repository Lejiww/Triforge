using Triforge.Presentation.Hd;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>The program's answers to the game: its additions on, its HD options screen, the reset, motion smoothing.</summary>
public sealed class EngineServices : IHostServices
{
    private readonly GameRunner _runner;
    private readonly System.Action _quit, _applyShape;

    public EngineServices(GameRunner runner, System.Action quit, System.Action applyShape)
    {
        _runner = runner;
        _quit = quit;
        _applyShape = applyShape;
    }

    public bool PortAdditions => true;
    public void OpenOptions() => Presentation.Ui.UiScreens.Open(new Presentation.Ui.OptionsScreen());
    public void ResetToTitle() => _runner.Reset();
    public void Quit() => _quit();

    public void ImposeViewShape((int Sides, bool Taller, bool WideCamera)? shape)
    {
        GameStartup.ImposedShape = shape;
        _applyShape();
    }
    public void NoteViewShift(int x, int y) => MotionSmoothing.NoteShift(x, y);
    public (int X, int Y) ViewShiftOffset() => (MotionSmoothing.ShiftDX, MotionSmoothing.ShiftDY);
    public (int X, int Y) Bg1ShiftOffset(int quarters, ref int partX, ref int partY) => MotionSmoothing.Bg1Shift(quarters, ref partX, ref partY);
    public bool HudMoved => Presentation.Ui.HudPlaces.Any;
    public (int X, int Y) HudShift(HudPiece piece) => Presentation.Ui.HudPlaces.Shift(piece);
    public (int X, int Y) HudPictureShift(int x, int y, int width, int height, string of) => Presentation.Ui.HudPlaces.PictureShift(x, y, width, height, of);
    public bool HudAway => SidePanel.HasHud;
}
