using Triforge.Modding;

namespace Triforge.Api;

public sealed partial class EnemyRules
{
    /// <summary>
    /// Every game sprite works wherever it is put, from now on (for a mod that puts enemies and bosses where the game
    /// never does): a sprite whose pictures or colours the place does not load is drawn with its own; a boss away from
    /// its room starts as it does there (its slots, its room's state), its code untouched. Where the game puts a sprite
    /// nothing changes. Cannot be turned off.
    /// </summary>
    public void LetSpritesWorkAnywhere() => SpriteFit.Start(null, loadedIsOriginal: true);

    /// <summary>True once <see cref="LetSpritesWorkAnywhere"/> runs.</summary>
    public bool SpritesWorkAnywhere => SpriteFit.IsOn;
}
