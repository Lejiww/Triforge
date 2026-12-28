using System;
using Microsoft.Xna.Framework;

namespace Triforge.Presentation.Input;

/// <summary>
/// A phone held upright: the game's picture along the top of the screen, the touch buttons along its foot, and between them
/// the room of the panel (Host.SidePanel: the hearts, the counters, the items, the map).
/// </summary>
internal static class Upright
{
    /// <summary>The window is a touch screen held upright (a square one, a console's second screen, is not).</summary>
    public static bool Is(int width, int height) => TouchPad.Exists && width > 0 && height >= width * 1.3f;

    /// <summary>The parts of the window: the picture's (as wide as the screen, its shape kept) and the panel's, down to the buttons.</summary>
    public static (Rectangle Picture, Rectangle Panel) Parts(int width, int height, int gameWidth, int gameHeight)
    {
        int top = Top(height), foot = height - (TouchPad.ShownInGame ? TouchPad.UprightHeight(width) : 0);
        int high = Math.Min(width * gameHeight / Math.Max(1, gameWidth), foot - top);
        return (new Rectangle(0, top, width, high), new Rectangle(0, top + high, width, foot - top - high));
    }

    /// <summary>All there is above the buttons: a mod's own screen shows there, in the place of the picture and the panel.</summary>
    public static Rectangle AbovePad(int width, int height)
    {
        int top = Top(height);
        return new Rectangle(0, top, width, height - TouchPad.UprightHeight(width) - top);
    }

    // Under a camera at the top of the screen.
    private static int Top(int height)
    {
        int top = 0;
        foreach (var hole in TouchPad.Holes)
            if (hole.Bottom < height / 8)
                top = Math.Max(top, hole.Bottom);
        return top;
    }
}
