namespace Triforge.Api;

/// <summary>
/// What a mod shows over the game (<see cref="Game.Ui"/>): its screens, its HD drawings over the picture, the
/// notification cards, and in the debug mode the debug overlay.
/// </summary>
public sealed partial class UiLayer
{
    /// <summary>The one UiLayer (<c>Game</c> gives it).</summary>
    internal static readonly UiLayer Instance = new();

    /// <summary>The mods' screens: the one shown, opening one.</summary>
    public ModScreens Screens => ModScreens.Instance;

    /// <summary>Drawings in HD over the game's picture while it runs.</summary>
    public HudDrawings Hud => HudDrawings.Instance;

    /// <summary>Notification cards in HD under the hearts.</summary>
    public Notifications Notifications => Notifications.Instance;

    /// <summary>The debug overlay (F3 in the debug mode): shown or not, the hitboxes, the mods' own lines.</summary>
    public DebugOverlay Debug { get; } = new();

    /// <summary>The inspector (Ctrl+I in the debug mode): the actors, Link, the place, the texts, the graphics, the data.</summary>
    public Inspector Inspector => Inspector.Instance;

    /// <summary>The game's title screen: shown, waiting for the player, kept up, left for the file select.</summary>
    public TitleScreen Title => TitleScreen.Instance;

    /// <summary>The file select: its files, its cursor, a screen of one's own over it.</summary>
    public FileSelectScreen FileSelect => FileSelectScreen.Instance;

    /// <summary>The game over: its choice, a screen of one's own over it.</summary>
    public GameOverScreen GameOver => GameOverScreen.Instance;

    /// <summary>The text the player copied elsewhere (the system's clipboard), "" when there is none: for a screen where it can
    /// be pasted. Only read when the player asks for it; set only when they ask for a copy (they may paste it elsewhere).</summary>
    public string ClipboardText
    {
        get => Presentation.Input.Clipboard.Text;
        set => Presentation.Input.Clipboard.Text = value;
    }

    /// <summary>The files of the player's device: one they choose, one they keep where they want.</summary>
    public PlayerFiles Files => PlayerFiles.Instance;

    /// <summary>Opens the engine's options (over the paused game), as the file select's OPTIONS does.</summary>
    public void OpenOptions() => Triforge.ZeldaGame.GameHost.Services.OpenOptions();

    /// <summary>Closes the engine's menus open over the game (the pause menu, the options, the mods' pages): the game goes on.</summary>
    public void CloseMenus() => Presentation.Ui.UiScreens.CloseAll();

    /// <summary>Closes the game at once, as the pause menu's Quit once confirmed (the game file is not saved: ask first).</summary>
    public void QuitGame() => Triforge.ZeldaGame.GameHost.Services.Quit();

    private UiLayer() { }
}
