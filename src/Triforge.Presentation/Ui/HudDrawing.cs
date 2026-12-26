using System;
using Microsoft.Xna.Framework;

namespace Triforge.Presentation.Ui;

/// <summary>
/// An HD drawing over the game's picture (<see cref="UiScreens.AddHud"/>). A mod's is a piece of the HUD by itself: the player
/// moves it, all it draws then shows there, without the mod knowing. The engine's own and those said fixed are not.
/// </summary>
internal sealed class HudDrawing
{
    public Action<UiPainter> Draw { get; }

    /// <summary>Its piece of the HUD; null: it cannot be moved, or it was not drawn yet.</summary>
    public HudPlaces.Found Piece { get; private set; }

    /// <summary>Not drawn while set.</summary>
    public bool Hidden { get; set; }

    private bool _known;

    public HudDrawing(Action<UiPainter> draw, bool isFixed) => (Draw, _known) = (draw, isFixed);

    /// <summary>One with a name of its own in the player's settings.</summary>
    public HudDrawing(Action<UiPainter> draw, string id, Func<string> name) : this(draw, true) => Piece = HudPlaces.Drawing(null, id, name);

    /// <summary>Drawn, where the player has it.</summary>
    public void Paint(UiPainter p)
    {
        if (!_known)
        {
            _known = true;   // (at its first picture: the mods are all loaded)
            if (UiScreens.Host.OwnerOf(Draw) is { } mod)
                Piece = HudPlaces.Drawing(mod, What(Draw), null);
        }
        if (Hidden)
        {
            Piece?.See(Rectangle.Empty);
            return;
        }
        bool movable = Piece != null && HudPlaces.InPlay;
        p.Moved = movable && HudPlaces.IsMoved(Piece) && !Piece.Covers;
        float foot = p.Foot;
        if (p.Moved)
        {
            var (dx, dy) = HudPlaces.Shift(Piece);
            p.Foot = p.Height;
            p.MoveBy(new Point((int)MathF.Round(dx * p.GameView.Width / (float)p.GameWidth), (int)MathF.Round(dy * p.GameView.Height / (float)p.GameHeight)));
        }
        p.Seen = Rectangle.Empty;
        try
        {
            Draw(p);
            if (movable)
            {
                Piece.See(HudPlaces.InGame(p.Seen));
                if (p.Moved && Piece.JustMoved && Piece.Now)
                    HudPlaces.TakenFrom(Piece);   // (it makes way for nothing any more: its usual place may be another)
            }
        }
        finally
        {
            if (p.Moved)
            {
                p.MoveBy(Point.Zero);
                p.Foot = foot;   // (it is not in that corner)
                p.Moved = false;
            }
        }
    }

    // What draws, by its name in the mod's code: the same from one start to the next.
    private static string What(Delegate draw)
    {
        var type = draw.Method.DeclaringType;
        while (type?.DeclaringType != null && type.Name.StartsWith('<'))
            type = type.DeclaringType;
        return type?.Name + (draw.Method.Name.StartsWith('<') ? "" : "." + draw.Method.Name);
    }
}
