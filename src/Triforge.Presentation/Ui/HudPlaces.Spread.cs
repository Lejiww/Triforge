using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Input;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The HUD's three parts: the magic and the item at the left, the counters in the middle, the hearts at the right. Spread over a
/// wide picture (the options' Spread the HUD), the ends are as far from their side of the picture one as the other, with the
/// same space on both sides of the counters; beside a touch screen's buttons, never under them. At another size than the
/// game's, each part grows or shrinks from its side.
/// </summary>
internal static partial class HudPlaces
{
    private enum Part { Left, Middle, Right }

    private const int kMargin = 20, kTop = 15;                             // from the picture's side to what is seen of the HUD, from its top
    private const int kUnderHud = 64, kUnderItems = 112, kWidest = 128;    // what is as high and as narrow as that is of the HUD's
    private const int kCounters = 64, kHearts = 160, kCountersMiddle = 112;   // where the counters begin, and the hearts

    // Where a piece left at its place shows: with its part of the HUD; a mod's elsewhere in the picture, from its nearest side.
    private static HudSpot Spread(Piece p, Rectangle usual, float size) => p switch
    {
        { OfGame: { } piece } when IsStyled => Styled(piece),
        { OfGame: { } piece } when Hud.StatusIsHigh => SpreadHigh(piece, usual, size),
        { OfGame: HudPiece.Magic or HudPiece.ItemBox } => Spread(Part.Left),
        { OfGame: HudPiece.Life or HudPiece.Floor } => Spread(Part.Right),
        { OfGame: not null } => Spread(Part.Middle),
        Found { InHd: true } => HudSpot.Usual,   // (drawn from the picture's sides already)
        _ when IsStyled && usual.Center.Y >= 0 && usual.Center.Y < kUnderItems && usual.Width <= kWidest => Styled(usual, size),
        Found when Hud.StatusIsHigh && usual.Center.Y is > 32 and < kUnderHud && usual.Width <= kWidest => UnderHigh(PartAt(usual.Center.X, usual.Center.Y), size),
        { OfGame: null } when OnHighMagic(usual) => UnderHigh(PartAt(usual.Center.X, usual.Center.Y), size),
        _ => usual.Center.Y >= 0 && usual.Center.Y < (p is Found ? kUnderHud : kUnderItems) && usual.Width <= kWidest ? Spread(PartAt(usual.Center.X, usual.Center.Y)) : FromSide(usual, size),
    };

    // A display with parts at the picture's foot too (Parallel Worlds): the item and the place's name, that ends under it, at the
    // right, the rest at the left; what is at the foot grows and shrinks from there.
    private static HudSpot SpreadHigh(HudPiece piece, Rectangle usual, float size)
    {
        var spot = Spread(piece is HudPiece.ItemBox or HudPiece.Floor or HudPiece.PlaceName ? Part.Right : Part.Left);
        return usual.Y > 112 ? spot with { Y = Picture.Bottom * (1 - size) } : spot;
    }

    // What a mod draws under the game's counters or hearts: under the high display's magic, that is lower than they are.
    private static HudSpot UnderHigh(Part part, float size) => Spread(part) is var spot ? spot with { Y = spot.Y + 9 * size } : spot;

    // Whether a mod's line made for under the game's counters is on the high display's magic.
    private static bool OnHighMagic(Rectangle usual) =>
        Hud.StatusIsHigh && !usual.IsEmpty && usual.Y > 24 && usual.Width <= kWidest && usual.Intersects(BoxOf(HudPiece.Magic));

    private static HudSpot FromSide(Rectangle box, float size)
    {
        var pic = Picture;
        var place = Place.Of(box, pic);
        int x = place.SideX switch { 'L' => pic.X, 'R' => pic.Right, _ => 128 };
        return new(size, x * (1 - size), place.SideY == 'B' ? pic.Bottom * (1 - size) : 0);
    }

    // (under the hearts and the magic nothing of the high display is at the left: a mod's line there stays one)
    private static Part PartAt(int x, int y) => Hud.StatusIsHigh ? x < (y > 32 ? kCounters - 4 : 104) ? Part.Left : x < 200 ? Part.Middle : Part.Right : x < kCounters ? Part.Left : x < Math.Max(kHearts, BoxOf(HudPiece.Life).X) ? Part.Middle : Part.Right;

    // The box of what is seen of a piece in its tiles.
    private static Rectangle SeenOf(HudPiece piece)
    {
        var box = BoxOf(piece);
        if (box.IsEmpty || Hud.StatusIsHigh)
            return box;
        var (left, right) = piece switch { HudPiece.Magic => (5, 4), HudPiece.ItemBox => (-3, 5), HudPiece.Life => (1, box.Width - HeartsWide(box.Width)), _ => (0, 1) };
        return new Rectangle(box.X + left, box.Y, box.Width - left - right, box.Height);
    }

    // The hearts Link has, ten a row, or the word over them when it goes further.
    private static int HeartsWide(int all) =>
        ExtStats.On ? all - 1 : Math.Clamp(Math.Max(Ram.link_health_capacity / 8 * 8, (all - 48) / 2 + 48 - 1) - 1, 0, all - 1);

    private static Rectangle SeenOf(params HudPiece[] pieces) =>
        pieces.Select(SeenOf).Where(b => !b.IsEmpty).Aggregate(Rectangle.Empty, (a, b) => a.IsEmpty ? b : Rectangle.Union(a, b));

    private static (float Size, int Side, (Rectangle, int, int) View, bool Touch, Rectangle Left, Rectangle Middle, Rectangle Right) s_spreadFor;
    private static readonly HudSpot[] s_spread = new HudSpot[3];
    private static bool s_buttonsMoved = true;

    static HudPlaces() => TouchPad.Placed += () => s_buttonsMoved = true;

    private static HudSpot Spread(Part part)
    {
        int side = Side;
        float size = Size, down = size > 1 ? kTop * (1 - size) : 0;   // (bigger: not lower)
        if (!Set.HudAtEdges || side == 0)
            // where the game has it: bigger, as one from the middle, that nothing covers another; smaller, each part at its own end
            return size > 1 ? new(size, 128 * (1 - size), down)
                : new(size, (part switch { Part.Left => 0, Part.Middle => kCountersMiddle, _ => 256 }) * (1 - size), 0);
        bool high = Hud.StatusIsHigh;
        var left = high ? SeenOf(HudPiece.Life, HudPiece.Magic, HudPiece.Rupees, HudPiece.Keys) : SeenOf(HudPiece.Magic, HudPiece.ItemBox);
        var right = high ? SeenOf(HudPiece.ItemBox, HudPiece.PlaceName) : SeenOf(HudPiece.Life);
        // (the keys are counted in the dungeons only)
        var middle = high ? Rectangle.Empty : Ram.link_num_keys != 0xff ? SeenOf(HudPiece.Rupees, HudPiece.Bombs, HudPiece.Arrows, HudPiece.Keys) : SeenOf(HudPiece.Rupees, HudPiece.Bombs, HudPiece.Arrows);
        bool touch = TouchPad.Shown && TouchPad.Column == 0;
        var now = (size, side, View, touch, left, middle, right);
        if (s_buttonsMoved || s_spreadFor != now)
        {
            s_buttonsMoved = false;
            s_spreadFor = now;
            var pic = Picture;
            var buttons = touch ? TouchPad.Parts().Select(p => p.Box).ToList() : new List<Rectangle>();
            // where they show as one from the middle: from there to the picture's sides, no further than the buttons
            float usual = 128 * (1 - size);
            HudSpot atLeft = new(size, usual, down), atRight = atLeft, inMiddle = atLeft;
            // (bigger, they may be as wide as the picture: the free space at its sides is what is left)
            float margin = Math.Min(kMargin * Math.Min(1, size), size > 1 ? (pic.Width - (left.Width + middle.Width + right.Width + 8) * size) / 2 : kMargin);
            float toLeft = left.IsEmpty ? 0 : Math.Max(0, left.X * size + usual - pic.X - margin), toRight = right.IsEmpty ? 0 : Math.Max(0, pic.Right - right.Right * size - usual - margin);
            for (; toLeft > 0 && OnButton(buttons, left, atLeft with { X = usual - toLeft }); toLeft--) { }
            for (; toRight > 0 && OnButton(buttons, right, atRight with { X = usual + toRight }); toRight--) { }
            atLeft = atLeft with { X = usual - Math.Max(0, toLeft) };
            atRight = atRight with { X = usual + Math.Max(0, toRight) };
            float from = left.Right * size + atLeft.X, to = right.X * size + atRight.X, wide = middle.Width * size;
            static float Half(float v, float size) => size == 1 ? MathF.Truncate(v / 2) : v / 2;
            if (!middle.IsEmpty && (left.IsEmpty || right.IsEmpty))
                inMiddle = inMiddle with { X = 128 - Half(wide, size) - middle.X * size };   // (a mod hides one: the counters in the picture's middle)
            else if (!middle.IsEmpty && to - from >= wide)
                inMiddle = inMiddle with { X = Half(from + to - wide, size) - middle.X * size };
            (s_spread[(int)Part.Left], s_spread[(int)Part.Middle], s_spread[(int)Part.Right]) = (atLeft, inMiddle, atRight);
        }
        return s_spread[(int)part];
    }

    private static bool OnButton(List<Rectangle> buttons, Rectangle box, HudSpot spot)
    {
        if (buttons.Count == 0)
            return false;
        var shown = InWindow(On(spot, box));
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
                var spot = SpotOf(p);
                if (p.OfGame is HudPiece.Life && Ram.link_health_capacity <= 80)
                    at.Height -= 8;   // (one row of hearts)
                at = On(spot, at);
                if (!at.Intersects(box with { Y = box.Y + down }))
                    continue;
                down = at.Bottom + 2 - box.Y;
                again = true;
            }
            for (int i = 1; OneScreen && i < Partners.Count; i++)   // (several players in one picture: the others' too)
                foreach (var piece in Partners.IsComputer(i) ? Array.Empty<HudPiece>() : new[] { HudPiece.ItemBox, HudPiece.Magic, HudPiece.Life })
                    if (On(SpotOf(i, piece), BoxOf(piece)) is var at && at.Intersects(box with { Y = box.Y + down }))
                        (down, again) = (at.Bottom + 2 - box.Y, true);
        }
        return down;
    }
}
