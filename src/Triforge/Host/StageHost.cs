using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Api;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;
using Triforge.Snes;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// A mod's scene around the game's picture (<see cref="PictureStage"/>): gives that picture its place in the window and, when the scene wants it, the shape of that
/// place (as many columns of the world as it has the room for). The window itself keeps the size the player gave it.
/// </summary>
internal sealed class StageHost
{
    private readonly Action _applyShape;

    public StageHost(Action applyShape) => _applyShape = applyShape;

    /// <summary>A phone held upright has its own way to share the screen; the speed test and the benchmarks measure the game alone.</summary>
    private static bool Shows(int width, int height) =>
        PictureStage.Instance.Scene != null && !Upright.Is(width, height) && SpeedTest.Running == null && BenchmarkRun.Running == null && UiScreens.ReservedRight(width, height) == 0;

    /// <summary>The place of the game's picture in the window, null: all of it.</summary>
    public static Rectangle? Place(Viewport window) => Shows(window.Width, window.Height) ? PictureStage.Instance.Place(window.Width, window.Height) : null;

    /// <summary>By how much the game's picture is turned in the window, in radians (straight while the player moves the HUD's pieces on it).</summary>
    public static float Turn(Viewport window) =>
        Shows(window.Width, window.Height) && UiScreens.Top is not HudLayoutScreen ? PictureStage.Instance.Turn(window.Width, window.Height) : 0;

    /// <summary>Before the game's frame: the picture's shape follows its place.</summary>
    public void Update(Viewport window, int gameHeight)
    {
        int? sides = null;
        if (PictureStage.Instance.Scene is { TakesShape: true } && Place(window) is { } place)
            sides = Math.Clamp((int)Math.Round((place.Width * (double)gameHeight / place.Height - 256) / 2), 0, Ppu.kPpuMostLeftRight);
        if (sides == GameStartup.StageSides)
            return;
        GameStartup.StageSides = sides;
        _applyShape();
        BugLog.PictureChanged();   // (told to the recording, or it would not play again the same)
    }

    public static void Draw(GraphicsDevice gd, SpriteBatch batch, Rectangle picture, int gameWidth, int gameHeight)
    {
        if (Shows(gd.Viewport.Width, gd.Viewport.Height))
            UiScreens.PaintPart(batch, gd, p =>
            {
                (p.GameView, p.GameWidth, p.GameHeight) = (picture, gameWidth, gameHeight);
                PictureStage.Instance.Draw(p);
            });
    }
}
