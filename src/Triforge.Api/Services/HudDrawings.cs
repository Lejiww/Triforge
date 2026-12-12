using System.Collections.Generic;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>A part of the game's HUD (<see cref="HudDrawings.SetPart"/>).</summary>
public enum HudPart { MagicMeter, ItemBox, Rupees, Bombs, Arrows, Keys, Life }

/// <summary>
/// Drawings in HD over the game's picture while the game runs (notifications, trackers, a compass...):
/// the function is called at every picture drawn, with a <see cref="Presentation.Ui.UiPainter"/> at the window's size
/// (<see cref="Presentation.Ui.UiPainter.GameView"/>, <see cref="Presentation.Ui.UiPainter.GamePoint"/> to place things by the game's view). Not
/// called while a screen is open. Keep the state in the mod's frame updates; the drawing only shows it (it may run
/// several times per game frame, or less). A drawing that throws is logged and taken away.
/// </summary>
public sealed partial class HudDrawings
{
    /// <summary>The one HudDrawings (<c>Game</c> gives it).</summary>
    internal static readonly HudDrawings Instance = new();

    private HudDrawings() { }

    /// <summary>Draws over the game's HUD in HD each picture (the game paused or not), as the mod draws it.</summary>
    public void Add(System.Action<Presentation.Ui.UiPainter> draw) => Presentation.Ui.UiScreens.AddHud(draw ?? throw new System.ArgumentNullException(nameof(draw)));

    /// <summary>Where a part of the game's HUD is, in its 8-pixel tiles (32 a row, 5 rows; the magic meter a sixth).</summary>
    public static (int X, int Y, int Width, int Height) PartArea(HudPart part) => part switch
    {
        HudPart.MagicMeter => (2, 0, 3, 6),
        HudPart.ItemBox => (5, 0, 3, 4),
        HudPart.Rupees => (8, 0, 3, 2),
        HudPart.Bombs => (12, 0, 2, 2),
        HudPart.Arrows => (15, 0, 2, 2),
        HudPart.Keys => (18, 0, 1, 2),
        _ => (20, 0, 10, 3),
    };

    private readonly Dictionary<HudPart, (int Dx, int Dy, bool Hidden)> _parts = new();

    /// <summary>A part of the game's HUD moved by (dx, dy) tiles (8 pixels), or hidden; (0, 0, false): where the game has it.</summary>
    public void SetPart(HudPart part, int dx, int dy, bool hidden)
    {
        if (dx == 0 && dy == 0 && !hidden) _parts.Remove(part); else _parts[part] = (dx, dy, hidden);
        ModHost.Menus.HudLayout = _parts.Count == 0 ? null : Layout;
    }

    /// <summary>The game's HUD as the game lays it out again.</summary>
    public void ResetParts() { _parts.Clear(); ModHost.Menus.HudLayout = null; }

    private void Layout(ushort[] t)
    {
        static bool In(int x, int y) => x >= 0 && x < 32 && y >= 0 && (y < 5 || y == 5 && x < 5);
        var old = (ushort[])t.Clone();
        foreach (var (part, _) in _parts)
        {
            var (x0, y0, w, h) = PartArea(part);
            for (int y = y0; y < y0 + h; y++)
                for (int x = x0; x < x0 + w; x++)
                    if (In(x, y)) t[y * 32 + x] = 0x207f;
        }
        foreach (var (part, (dx, dy, hidden)) in _parts)
        {
            if (hidden) continue;
            var (x0, y0, w, h) = PartArea(part);
            for (int y = y0; y < y0 + h; y++)
                for (int x = x0; x < x0 + w; x++)
                    if (In(x, y) && In(x + dx, y + dy)) t[(y + dy) * 32 + x + dx] = old[y * 32 + x];
        }
    }

    /// <summary>The HUD's small key icon left blank (as the game leaves it with no key), the count kept: a
    /// mod draws its own key there (Extended+'s celestial keys in the tower). Set it again each frame it is wanted.</summary>
    public bool HideGameKeyIcon { get => ModHost.Menus.HideHudKeyIcon; set => ModHost.Menus.HideHudKeyIcon = value; }

    /// <summary>The item menu's big key (the dungeon items' box, its tile (28, 27)) not drawn while set, the
    /// mod drawing its own there; it is drawn as the menu opens (set it before Start is pressed).</summary>
    public bool HideGameMenuBigKey { get => ModHost.Menus.HideMenuBigKey; set => ModHost.Menus.HideMenuBigKey = value; }
}
