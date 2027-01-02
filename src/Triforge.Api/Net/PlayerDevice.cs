namespace Triforge.Api;

/// <summary>What a player of the file plays with (<see cref="LinkPlayer.Device"/>).</summary>
public enum PlayerDevice
{
    /// <summary>They play alone on this computer: the keyboard and every controller are theirs.</summary>
    Any,
    /// <summary>A controller of their own.</summary>
    Controller,
    /// <summary>The keyboard.</summary>
    Keyboard,
    /// <summary>The left half of the keyboard, another player has the right one.</summary>
    KeyboardLeftHalf,
    /// <summary>The right half of the keyboard.</summary>
    KeyboardRightHalf,
    /// <summary>The buttons on a touch screen.</summary>
    TouchScreen,
    /// <summary>They play on another device of the network.</summary>
    Elsewhere,
    /// <summary>None: the computer plays them (<see cref="GamePlayers.AddComputer"/>).</summary>
    Computer,
}
