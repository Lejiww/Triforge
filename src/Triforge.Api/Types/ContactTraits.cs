using System;

namespace Triforge.Api;

/// <summary>What the game keeps for a sprite type beside its touch's damage group (<see cref="SpriteType.ContactTraits"/>).</summary>
[Flags]
public enum ContactTraits
{
    /// <summary>None of them.</summary>
    None = 0,
    /// <summary>It stays in the room of a boss already beaten, where the others are taken away.</summary>
    StaysAfterBoss = 0x10,
    /// <summary>Magic powder does nothing to it.</summary>
    IgnoresPowder = 0x20,
    /// <summary>Link's bee goes for it although it hurts nobody.</summary>
    DrawsBees = 0x40,
    /// <summary>A blow throws it back through the walls.</summary>
    ThrownThroughWalls = 0x80,
}
