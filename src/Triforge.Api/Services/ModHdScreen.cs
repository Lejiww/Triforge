namespace Triforge.Api;

/// <summary>
/// A mod's screen in HD, in the engine's look (the options' and the loading screen's): drawn at the window's size
/// with <see cref="Presentation.Ui.UiPainter"/> (the theme's background, panels, any letter, wrapped text, the mod's pictures
/// enlarged, control hints), driven by <see cref="Presentation.Ui.UiInput"/> (keyboard, controller and mouse). Open it with
/// <see cref="ModScreens.Open(ModHdScreen)"/> or give it to <see cref="ModContext.AddMenu(string, System.Func{ModHdScreen})"/>;
/// the game pauses while it is open. The retro <see cref="ModScreen"/> (game pixels and letters) stays for the
/// screens that want the game's own look.
/// <code>
/// using Triforge.Presentation.Ui;
///
/// sealed class MyScreen : ModHdScreen
/// {
///     public override void Update(UiInput input) { if (input.Back) Close(); }
///     public override void Draw(UiPainter p)
///     {
///         p.Background();
///         p.Text("Hello", 40 * p.S, 40 * p.S, UiTheme.Gold, UiTextSize.Title);
///     }
/// }
/// </code>
/// </summary>
public abstract class ModHdScreen : Presentation.Ui.UiScreen
{
    /// <summary>Always false: the theme's background covers the game (it does not show through as under a pause menu).</summary>
    public override bool ShowsGame => false;

    /// <summary>
    /// This screen is made for the fingers too (a phone). False: on a touch screen it is drawn between two columns of the
    /// controller's buttons, at its usual size, a tap being a click and a drag the wheel. True: it has the whole screen and no
    /// button beside it, everything a little bigger (<see cref="Presentation.Ui.UiPainter.S"/>), and a Back button at the bottom
    /// left. The screen then does its part: it fits 1080 x 500 times S (a wide phone; keep 64 * S free at the bottom), what is
    /// tapped is 44 * S high or more, and it scrolls by the pixel (<see cref="Presentation.Ui.UiInput.Drag"/>).
    /// <see cref="Presentation.Ui.UiPainter.Touching"/> tells it apart while drawing. On a computer nothing changes.
    /// </summary>
    public virtual bool MadeForTouch => false;

    /// <summary>
    /// The Back button a screen made for touch gets at the bottom left (from 44 * S, 46 * S high, 9 * S above the edge): a tap on
    /// it is <see cref="Presentation.Ui.UiInput.Back"/>. False when there is no way back, or when the screen has its own.
    /// </summary>
    public virtual bool HasTouchBack => true;

    internal override bool TouchSized => MadeForTouch;
    internal override bool TouchBack => MadeForTouch && HasTouchBack;
    // made for keys and a pointer: between the buttons; a finger's drag is the wheel's turns
    internal override bool TouchColumns => !MadeForTouch;
    internal override float DragStep => MadeForTouch ? 0 : 110 * Presentation.Ui.UiScreens.Scale;
}
