using System;
using Microsoft.Xna.Framework;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// The map screen of a mod's world, opened with X in it as the game's overworld opens its own: the world's
/// picture (ModWorld.MapPicture), else a plan of its areas (the ones Link has seen lighter), with Link's place.
/// </summary>
internal sealed class WorldMapScreen : ModScreen
{
    private readonly ModWorld _w;
    private int _time;   // the game is paused under the screen: its own clock for blinking

    private static readonly Color Seen = new(120, 168, 88), Unseen = new(56, 72, 56), Edge = new(24, 32, 24);

    internal WorldMapScreen(ModWorld w) => _w = w;

    public override void Update(ScreenInput input)
    {
        _time = input.Frame;
        if (input.IsPressed(Buttons.X | Buttons.B | Buttons.A | Buttons.Start))
            Close();
    }

    public override void Draw(Canvas c)
    {
        int x0 = (c.Width - 256) / 2;
        c.FillRect(0, 0, c.Width, c.Height, Canvas.Black);
        c.DrawBox(x0 + 8, 8, 30, (c.Height - 16) / 8, Canvas.Gold);
        c.DrawText(x0 + 24, 20, (_w.Name ?? _w.Id).ToUpperInvariant(), Canvas.Gold);

        // The world's Width x Height cells fitted in the box, square cells.
        int areaW = 256 - 48, areaH = c.Height - 40 - 24;
        int cell = Math.Max(4, Math.Min(areaW / _w.Width, areaH / _w.Height));
        int ox = x0 + (256 - cell * _w.Width) / 2, oy = 36 + (areaH - cell * _w.Height) / 2;
        if (_w.MapPicture is { } pic)
        {
            int pw = cell * _w.Width, ph = cell * _w.Height;
            c.DrawPixels(pw, ph, (x, y) => pic.GetPixel(x * pic.FrameWidth / pw, y * pic.FrameHeight / ph), ox, oy);
        }
        else
        {
            for (int a = 0; a < 64; a++)
            {
                if (!_w.IsArea(a))
                    continue;
                var (nw, nh) = _w.AreaSize(a);
                int ax = ox + (a & 7) * cell, ay = oy + (a >> 3) * cell;
                c.FillRect(ax, ay, cell * nw, cell * nh, Edge);
                c.FillRect(ax + 1, ay + 1, cell * nw - 2, cell * nh - 2, _w.Visited.Contains(a) ? Seen : Unseen);
            }
        }
        if ((_time / 16 & 1) == 0)
        {
            // Link (world pixels: 512 a cell).
            int lx = ox + (link_x_coord + 8) * cell / 512, ly = oy + (link_y_coord + 12) * cell / 512;
            c.FillRect(lx - 2, ly - 2, 5, 5, Canvas.Red);
            c.FillRect(lx - 1, ly - 1, 3, 3, Canvas.White);
        }
    }
}
