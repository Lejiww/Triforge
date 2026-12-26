using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Input;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The HUD spread over a wide picture (the options' Spread the HUD): its three parts, the magic and the item at the left, the
/// counters in the middle, the hearts at the right, as far from their side of the picture one as the other and with the same
/// space on both sides of the counters. Beside a touch screen's buttons, never under them.
/// </summary>
internal static partial class HudPlaces
{
    private enum Part { Left, Middle, Right }

    private const int kMargin = 20;                                        // from the picture's side to what is seen of the HUD
    private const int kUnderHud = 64, kUnderItems = 112, kWidest = 128;    // what is as high and as narrow as that is of the HUD's
    private const int kCounters = 64, kHearts = 160;                       // where the counters begin, and the hearts

    // How far a piece left at its place goes with its part (a mod's in the middle of the picture stays).
    private static (int X, int Y) Spread(Piece p, Rectangle usual) => p switch
    {
        { OfGame: HudPiece.Magic or HudPiece.ItemBox } => (Spread(Part.Left), 0),
        { OfGame: HudPiece.Life or HudPiece.Floor } => (Spread(Part.Right), 0),
        { OfGame: not null } => (Spread(Part.Middle), 0),
        Found { InHd: true } => (0, 0),   // (drawn from the picture's sides already)
        _ => usual.Center.Y >= 0 && usual.Center.Y < (p is Found ? kUnderHud : kUnderItems) && usual.Width <= kWidest ? (Spread(PartAt(usual.Center.X)), 0) : (0, 0),
    };

    private static Part PartAt(int x) => x < kCounters ? Part.Left : x < Math.Max(kHearts, BoxOf(HudPiece.Life).X) ? Part.Middle : Part.Right;

    // The box of what is seen of a piece in its tiles.
    private static Rectangle SeenOf(HudPiece piece)
    {
        var box = BoxOf(piece);
        if (box.IsEmpty)
            return box;
        var (left, right) = piece switch { HudPiece.Magic => (5, 4), HudPiece.ItemBox => (-3, 5), HudPiece.Life => (1, box.Width - HeartsWide(box.Width)), _ => (0, 1) };
        return new Rectangle(box.X + left, box.Y, box.Width - left - right, box.Height);
    }

    // The hearts Link has, ten a row, or the word over them when it goes further.
    private static int HeartsWide(int all) =>
        ExtStats.On ? all - 1 : Math.Clamp(Math.Max(Ram.link_health_capacity / 8 * 8, (all - 48) / 2 + 48 - 1) - 1, 0, all - 1);

    private static Rectangle SeenOf(params HudPiece[] pieces) =>
        pieces.Select(SeenOf).Where(b => !b.IsEmpty).Aggregate(Rectangle.Empty, (a, b) => a.IsEmpty ? b : Rectangle.Union(a, b));

    private static (int Side, (Rectangle, int, int) View, bool Touch, Rectangle Left, Rectangle Middle, Rectangle Right) s_spreadFor;
    private static readonly int[] s_spread = new int[3];
    private static bool s_buttonsMoved = true;

    static HudPlaces() => TouchPad.Placed += () => s_buttonsMoved = true;

    private static int Spread(Part part)
    {
        int side = Side;
        if (!Set.HudAtEdges || side == 0)
            return 0;
        var left = SeenOf(HudPiece.Magic, HudPiece.ItemBox);
        var right = SeenOf(HudPiece.Life);
        // (the keys are counted in the dungeons only)
        var middle = Ram.link_num_keys != 0xff ? SeenOf(HudPiece.Rupees, HudPiece.Bombs, HudPiece.Arrows, HudPiece.Keys) : SeenOf(HudPiece.Rupees, HudPiece.Bombs, HudPiece.Arrows);
        bool touch = TouchPad.Shown && TouchPad.Column == 0;
        var now = (side, View, touch, left, middle, right);
        if (s_buttonsMoved || s_spreadFor != now)
        {
            s_buttonsMoved = false;
            s_spreadFor = now;
            var pic = Picture;
            var buttons = touch ? TouchPad.Parts().Select(p => p.Box).ToList() : new List<Rectangle>();
            int toLeft = left.IsEmpty ? 0 : Math.Max(0, left.X - pic.X - kMargin), toRight = right.IsEmpty ? 0 : Math.Max(0, pic.Right - right.Right - kMargin);
            while (toLeft > 0 && OnButton(buttons, left, -toLeft))
                toLeft--;
            while (toRight > 0 && OnButton(buttons, right, toRight))
                toRight--;
            int from = left.Right - toLeft, to = right.X + toRight, wide = middle.Width;
            s_spread[(int)Part.Left] = -toLeft;
            s_spread[(int)Part.Right] = toRight;
            s_spread[(int)Part.Middle] = middle.IsEmpty ? 0
                : left.IsEmpty || right.IsEmpty ? 128 - wide / 2 - middle.X   // (a mod hides one: the counters in the picture's middle)
                : to - from < wide ? 0 : (from + to - wide) / 2 - middle.X;
        }
        return s_spread[(int)part];
    }

    private static bool OnButton(List<Rectangle> buttons, Rectangle box, int by)
    {
        box.Offset(by, 0);
        var shown = InWindow(box);
        return buttons.Any(shown.Intersects);
    }

    /// <summary>
    /// How much lower the signs of the picture's corner go (the sound off, the game sped up), a box of the window, so as not to be
    /// on the pieces of the HUD that show there: in the game's pixels, 0 where the HUD is the game's own.
    /// </summary>
    internal static int UnderPieces(Rectangle signs)
    {
        bool moving = UiScreens.Top is HudLayoutScreen;
        if (!Any || !InPlay && !moving || !moving && GameHost.Services.HudAway)
            return 0;
        var box = InGame(signs);
        int down = 0;
        for (bool again = true; again;)
        {
            again = false;
            foreach (var p in s_pieces.Concat(s_found.Where(f => f is { InHd: false, Now: true })))
            {
                // (the floor's number shows for three seconds, the keys in the dungeons; the screen that moves the HUD shows both)
                if (!moving && (p.OfGame is HudPiece.Floor && Ram.hud_floor_changed_timer == 0 || p.OfGame is HudPiece.Keys && Ram.link_num_keys == 0xff))
                    continue;
                var at = p.Area();
                if (at.IsEmpty)
                    continue;
                if (p.OfGame is HudPiece.Life && Ram.link_health_capacity <= 80)
                    at.Height -= 8;   // (one row of hearts)
                var (dx, dy) = Shift(p);
                at.Offset(dx, dy);
                if (!at.Intersects(box with { Y = box.Y + down }))
                    continue;
                down = at.Bottom + 2 - box.Y;
                again = true;
            }
        }
        return down;
    }
}
