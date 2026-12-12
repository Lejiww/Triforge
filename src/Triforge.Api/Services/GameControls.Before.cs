using Triforge.Modding;

namespace Triforge.Api;

public sealed partial class GameControls
{
    /// <summary>The buttons the player held on the frame before (before the mods changed them): a button still held is
    /// not pressed again.</summary>
    public Buttons HeldBefore => ModHooks.RawPrevious;
}
