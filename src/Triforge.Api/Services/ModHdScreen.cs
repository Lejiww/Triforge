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

    // made for keys and a pointer: on a touch screen, between the buttons; a finger's drag is the wheel's turns
    internal override bool TouchColumns => true;
    internal override float DragStep => 110 * Presentation.Ui.UiScreens.Scale;
}
