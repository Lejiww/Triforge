using System;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Ui;

namespace Triforge.Api;

/// <summary>What the mods draw on the HD screens with their own pictures and the controller's buttons.</summary>
public static class ModPainting
{
    /// <summary>A frame of a mod's picture drawn into a rectangle (sharp pixels when enlarged).</summary>
    public static void Image(this UiPainter p, ModImage image, int frame, Rectangle dest, bool flipX = false)
    {
        if (image == null)
            return;
        image.FrameOrigin(frame, out int sx, out int sy);
        p.DrawPixels(image.Pixels, new Rectangle(sx, sy, image.FrameWidth, image.FrameHeight), dest, flipX);
    }

    /// <summary>
    /// A button of the game as the player presses it: the key or the controller's button bound to it, drawn as the device used
    /// last shows it (Xbox, PlayStation, Nintendo, a key cap), or the button of a touch screen's pad. Its left at
    /// <paramref name="x"/>, centred on <paramref name="cy"/>; returns its width (<paramref name="draw"/> false: only that).
    /// </summary>
    public static float GameButton(this UiPainter p, Buttons button, float x, float cy, bool draw = true) =>
        p.GameButton(GameControls.Snes(button), x, cy, draw);

    /// <summary>
    /// Control hints with the controller's own buttons (<see cref="ButtonGraphics"/>, whole pixels), then
    /// what they do: <c>p.PadHints(x, y, (new[] { Buttons.Up, Buttons.Down }, "Move"), (new[] { Buttons.A }, "Select"))</c>.
    /// Returns the width used: 0 on a screen used with the fingers (<see cref="UiPainter.Touching"/>), where nothing is drawn.
    /// </summary>
    public static float PadHints(this UiPainter p, float x, float y, params (Buttons[] buttons, string what)[] hints)
    {
        if (p.Touching)
            return 0;
        float S = p.S;
        float x0 = x, lh = p.LineHeight(UiTextSize.Small);
        int k = Math.Max(1, (int)Math.Round((lh + 2 * S) / 11f));
        foreach (var (buttons, what) in hints)
        {
            foreach (var b in buttons)
            {
                var img = ButtonGraphics.Instance.Of(b);
                int w = img.FrameWidth * k, h = img.FrameHeight * k;
                p.Image(img, 0, new Rectangle((int)x, (int)(y + (lh - h) / 2), w, h));
                x += w + 3 * S;
            }
            x += 4 * S;
            x += p.Text(what, x, y, UiTheme.Dim, UiTextSize.Small) + 18 * S;
        }
        return x - x0;
    }
}
