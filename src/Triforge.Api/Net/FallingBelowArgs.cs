using System;

namespace Triforge.Api;

/// <summary>
/// With several players in one file, one of them fell into a hole with a room below while another one stands: <see cref="EventHub.PlayerEvents.FallingBelow"/>.
/// </summary>
public sealed class FallingBelowArgs
{
    internal FallingBelowArgs(LinkPlayer player, Room room, int health) => (Player, Room, Health) = (player, room, health);

    /// <summary>The one who falls: <c>Game.Link</c> is them meanwhile.</summary>
    public LinkPlayer Player { get; }

    /// <summary>The room below.</summary>
    public Room Room { get; }

    /// <summary>
    /// True: they alone are gone for <see cref="Frames"/>, out of sight, and nothing can touch them (<see cref="LinkPlayer.FellBelow"/>); then they stand beside the
    /// nearest of the others. The others play on where they are. False, as it is without a mod: everybody goes to the room below.
    /// </summary>
    public bool StaysHere { get; set; }

    /// <summary>With <see cref="StaysHere"/>: for how many frames (60 a second) they are gone; five seconds.</summary>
    public int Frames { get; set; } = 300;

    /// <summary>With <see cref="StaysHere"/>: the health they come back with, in eighths of a heart, 1 at least; what they have now.</summary>
    public int Health { get; set; }
}
