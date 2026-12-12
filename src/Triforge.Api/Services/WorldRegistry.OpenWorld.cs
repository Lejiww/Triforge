namespace Triforge.Api;

public sealed partial class WorldRegistry
{
    /// <summary>The open world is on: Link walks from area to area with no screen change.</summary>
    public bool IsOpenWorld => Triforge.ZeldaGame.OpenWorld.Enabled;
}
