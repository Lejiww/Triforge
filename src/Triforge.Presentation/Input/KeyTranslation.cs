using Microsoft.Xna.Framework.Input;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Input;

/// <summary>
/// The keyboard's keys between MonoGame and the game: the game names keys by <see cref="KeyCode"/> (its config's
/// keys, zelda3.ini's names), MonoGame by <see cref="Keys"/>. Both number a key by the PC's virtual-key code.
/// </summary>
internal static class KeyTranslation
{
    public static KeyCode ToGame(Keys key) => (KeyCode)(int)key;

    public static Keys FromGame(KeyCode key) => (Keys)(int)key;
}
