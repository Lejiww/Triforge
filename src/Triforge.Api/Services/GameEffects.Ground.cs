using Triforge.ZeldaGame;

namespace Triforge.Api;

public sealed partial class GameEffects
{
    /// <summary>The screen shakes as when Link dashes into a wall (the game's tremor).</summary>
    public void Tremor() => Triforge.ZeldaGame.Ancilla.AncillaAdd_DashTremor(0x1d, 4);
}
