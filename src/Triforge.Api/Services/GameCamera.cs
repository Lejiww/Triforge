using System;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// The camera, led by a mod (in cutscenes or not): it travels with the game's own scrolling (its bounds, and
/// outdoors the map's tiles streaming in), so it stays inside the area or the room part Link is in.
/// </summary>
public sealed partial class GameCamera
{
    /// <summary>The one GameCamera (<c>Game</c> gives it).</summary>
    internal static readonly GameCamera Instance = new();

    private GameCamera() { }

    /// <summary>World position of the top left of the game's view.</summary>
    public int X => Ram.BG2HOFS_copy2;
    /// <summary>The view's top, world pixels.</summary>
    public int Y => Ram.BG2VOFS_copy2;

    /// <summary>
    /// Moves the view toward world point (x, y) (the view's center goes there, as far as the area or room allows),
    /// <paramref name="speed"/> pixels a frame. The camera stays there until <see cref="Follow"/>.
    /// </summary>
    public void PanTo(int x, int y, int speed = 2)
    {
        ExtCamera.Start();
        // The game's camera keeps Link's body (8, 12 below his top left) near the view's center.
        ExtCamera.TargetX = x - 8;
        ExtCamera.TargetY = y - 12;
        ExtCamera.Speed = Math.Max(1, speed);
    }

    /// <summary>Back to following Link (moving there at <paramref name="speed"/> pixels a frame).</summary>
    public void Follow(int speed = 2)
    {
        if (!ExtCamera.Active)
            return;
        ExtCamera.Returning = true;
        ExtCamera.Speed = Math.Max(1, speed);
    }

    /// <summary>A mod leads the camera (until it is back on Link after <see cref="Follow"/>).</summary>
    public bool IsLed => ExtCamera.Active;

    /// <summary>The camera reached the point of <see cref="PanTo"/>, or follows Link again.</summary>
    public bool Arrived => ExtCamera.Arrived;

    internal void Reset() => ExtCamera.Active = ExtCamera.Returning = false;
}
