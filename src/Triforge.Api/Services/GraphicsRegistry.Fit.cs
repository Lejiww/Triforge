using Triforge.Modding;

namespace Triforge.Api;

public sealed partial class GraphicsRegistry
{
    /// <summary>
    /// From now on, every sprite that appears where its sheets or colours are not loaded is drawn with its own
    /// pictures (every graphic brings what it needs): for a game data edited from <paramref name="originalData"/> (the
    /// original zelda3_assets.dat it was made from), whose own placements the game draws as ever.
    /// </summary>
    public void FitSprites(string originalData) => SpriteFit.Start(originalData);
}
