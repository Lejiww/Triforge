using Triforge.ZeldaGame;

namespace Triforge.Api;

public sealed partial class UiLayer
{
    /// <summary>The game's Select menu (continue, save and quit), as the Select button opens it.</summary>
    public void ShowSelectMenu() => Messaging.DisplaySelectMenu();
}
