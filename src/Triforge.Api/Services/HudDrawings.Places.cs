using System;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Ui;

namespace Triforge.Api;

// Where the HUD's parts show: the player moves them in the options (Video: Spread the HUD, Move the HUD).
public sealed partial class HudDrawings
{
    /// <summary>
    /// Where a part of the game's HUD shows now, in the game's pixels (<see cref="UiPainter.GamePoint"/>; the wide sides are below
    /// 0 and past 256): where the game has it, where the HUD spread over a wide screen has it, or where the player put it. Empty while it is hidden.
    /// What a mod draws with <see cref="GraphicsRegistry.DrawHud"/> on a part goes with it by itself; what it draws in HD
    /// beside one starts from here.
    /// </summary>
    public Box PlaceOf(HudPart part)
    {
        var of = (ZeldaGame.HudPiece)part;
        var (x, y, w, h) = ZeldaGame.HudView.Box(of);
        var (dx, dy) = HudPlaces.Shift(of);
        return new Box(x + dx, y + dy, w, h);
    }

    /// <summary>
    /// A part the mod adds to the HUD, that the player can move as the game's own (the options' Move the HUD): what the mod
    /// draws in that box with <see cref="GraphicsRegistry.DrawHud"/>, at the same place as ever, shows where the player put
    /// it. Made once, as the mod loads; <see cref="ModHudPart.Shown"/> says when it is there.
    /// </summary>
    /// <param name="id">Its name in the player's settings, never another one after: letters, digits, dots ("MyMod.Clock").</param>
    /// <param name="name">Its name as the player reads it.</param>
    /// <param name="x">Its left as the mod draws it, the game's pixels.</param>
    /// <param name="y">Its top.</param>
    /// <param name="width">Its width.</param>
    /// <param name="height">Its height.</param>
    public ModHudPart AddPart(string id, string name, int x, int y, int width, int height) => new(id, name, x, y, width, height);
}

/// <summary>
/// A part a mod adds to the HUD, that the player can move: the pictures of a box (<see cref="HudDrawings.AddPart"/>) or a drawing
/// in HD (<see cref="HudDrawings.Add(string, string, Action{UiPainter})"/>).
/// </summary>
public sealed class ModHudPart
{
    private readonly HudPlaces.Piece _piece;
    private readonly HudDrawing _drawing;
    private Box _area;
    private bool _shown = true;

    internal ModHudPart(string id, string name, int x, int y, int width, int height)
    {
        (Name, _area) = (name ?? id, new Box(x, y, width, height));
        _piece = HudPlaces.Declare(id, () => Name, () => _shown && _area is { Width: > 0, Height: > 0 } a ? new Rectangle(a.X, a.Y, a.Width, a.Height) : Rectangle.Empty);
    }

    internal ModHudPart(string id, string name, Action<UiPainter> draw)
    {
        Name = name ?? id;
        _drawing = UiScreens.AddHud(new HudDrawing(draw, id, () => Name));
        _piece = _drawing.Piece;
    }

    /// <summary>Its name as the player reads it.</summary>
    public string Name { get; set; }

    /// <summary>
    /// The box the mod draws it in, the game's pixels: it may change (more to show). A drawing in HD: the box of what it last drew,
    /// always known by itself.
    /// </summary>
    public Box Area
    {
        get => _drawing == null ? _area : _drawing.Piece.Box is var b ? new Box(b.X, b.Y, b.Width, b.Height) : default;
        set => _area = value;
    }

    /// <summary>
    /// It is on the HUD now: false, the player does not see it among the parts to move. A drawing in HD: whether it drew
    /// something last; set to false, it is not drawn any more.
    /// </summary>
    public bool Shown
    {
        get => _drawing == null ? _shown : _drawing.Piece.Now;
        set
        {
            _shown = value;
            if (_drawing != null)
                _drawing.Hidden = !value;
        }
    }

    /// <summary>Where it shows now, the game's pixels: <see cref="Area"/>, moved as the player did.</summary>
    public Box Place => HudPlaces.PlaceOf(_piece) is var at && Area is var area ? new Box(at.X, at.Y, area.Width, area.Height) : default;

    /// <summary>Takes it away: what the mod draws in that box is no part with a name any more; a drawing in HD is not drawn any more.</summary>
    public void Remove()
    {
        if (_drawing != null) UiScreens.RemoveHud(_drawing); else HudPlaces.Remove(_piece);
    }
}
