using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>A part of the game's HUD (<see cref="HudDrawings.SetPart"/>).</summary>
public enum HudPart { MagicMeter, ItemBox, Rupees, Bombs, Arrows, Keys, Life }

/// <summary>What fills the magic meter: the game's green, or another of the HUD's colors (<see cref="HudDrawings.MagicColor"/>).</summary>
public enum MagicMeterColor { Green, Blue, Red, Yellow, Orange }

/// <summary>The color of Link's hearts (<see cref="HudDrawings.HeartColor"/>): the game's red, or another of the HUD's.</summary>
public enum HeartColor { Red, Blue, Green, Yellow }

/// <summary>The arrows' picture over their number (<see cref="HudDrawings.ArrowsPicture"/>): the game's by Link's bow, or another.</summary>
public enum HudArrows { ByBow, None, Wooden, Silver }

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
        LayOut();
    }

    /// <summary>Where a part of the game's HUD was put: moved by (Dx, Dy) tiles, or hidden.</summary>
    internal (int Dx, int Dy, bool Hidden) PartMoved(HudPart part) => _parts.GetValueOrDefault(part);

    /// <summary>
    /// The HUD's size the player chose (1: the game's; the options' HUD size), held to what the picture's shape has room for.
    /// Pictures drawn on the HUD with a <see cref="UiAnchor"/> are drawn at it by themselves
    /// (<see cref="GraphicsRegistry.DrawHud(ModImage, int, int, int, UiAnchor)"/>); an HD drawing sizes itself with
    /// <see cref="Presentation.Ui.UiPainter.HudZoom"/> or <see cref="Presentation.Ui.UiPainter.HudArea"/>.
    /// </summary>
    public float Size => HudPlacement.Scale;

    /// <summary>The HUD is at the edges of a wide picture now (the options' HUD position), not in its middle.</summary>
    public bool IsAtEdges => HudPlacement.AtEdges;

    /// <summary>
    /// Where a point of the game's 256 x 224 screen is on the picture when it goes with <paramref name="anchor"/>, at the
    /// HUD's size and place (game pixels as <c>Game.Link.ScreenX</c>: the wide sides are negative / past 256).
    /// </summary>
    public (float X, float Y) Place(UiAnchor anchor, float x, float y) => HudPlacement.Place((int)anchor, x, y);

    /// <summary>What a part of the game's HUD goes with now (where a mod moved it counts): for what a mod draws beside it.</summary>
    public UiAnchor AnchorOf(HudPart part)
    {
        var (x, _, w, _) = PartArea(part);
        int dx = _parts.GetValueOrDefault(part).Dx;
        return dx == 0 ? part == HudPart.Life ? UiAnchor.TopRight : UiAnchor.TopLeft : (UiAnchor)HudPlacement.SideOf(x + dx, w);
    }

    private void LayOut()
    {
        HudPlacement.SetMoved(_parts.Where(p => !p.Value.Hidden && (p.Value.Dx != 0 || p.Value.Dy != 0))
            .Select(p => { var a = PartArea(p.Key); return (a.X + p.Value.Dx, a.Y + p.Value.Dy, a.Width, a.Height); }));
        ModHost.Menus.HudLayout = _parts.Count == 0 && _blank.Count == 0 && _magic == MagicMeterColor.Green && _hearts == HeartColor.Red && _arrows == HudArrows.ByBow ? null : Layout;
    }

    private readonly HashSet<HudPart> _blank = new();
    private MagicMeterColor _magic;

    /// <summary>
    /// The number of a counter (rupees, bombs, arrows, keys) or the word over the hearts (<see cref="HudPart.Life"/>) left
    /// blank while its picture stays: a mod draws its own there (<see cref="NumberAt"/>, <see cref="GraphicsRegistry.DrawHud(ModImage, int, int, int)"/>).
    /// </summary>
    public void HideNumber(HudPart part, bool hidden)
    {
        if (hidden ? _blank.Add(part) : _blank.Remove(part))
            LayOut();
    }

    /// <summary>The color of what fills the magic meter (the game's: green).</summary>
    public MagicMeterColor MagicColor
    {
        get => _magic;
        set
        {
            if (_magic == value)
                return;
            _magic = value;
            LayOut();
        }
    }

    private HeartColor _hearts;

    /// <summary>The color of Link's hearts at the top of the screen (the game's: red); on the file select: <see cref="FileHeartColor"/>.</summary>
    public HeartColor HeartColor
    {
        get => _hearts;
        set
        {
            if (_hearts == value)
                return;
            _hearts = value;
            LayOut();
        }
    }

    private Func<int, HeartColor> _fileHearts;

    /// <summary>The color of the hearts of game file 1-3 on the file select. Null: the game's red for all.</summary>
    public Func<int, HeartColor> FileHeartColor
    {
        get => _fileHearts;
        set
        {
            _fileHearts = value;
            ModHost.Menus.FileHeartPalette = value == null ? null : file => value(file) switch { HeartColor.Blue => 3, HeartColor.Green => 6, HeartColor.Yellow => 2, _ => -1 };
        }
    }

    private HudArrows _arrows;

    /// <summary>The arrows' picture over their number (the game's: silver with the silver bow, else wooden).</summary>
    public HudArrows ArrowsPicture
    {
        get => _arrows;
        set
        {
            if (_arrows == value)
                return;
            _arrows = value;
            LayOut();
        }
    }

    /// <summary>
    /// Where the number of a counter begins now (rupees, bombs, arrows, keys), or the word over the hearts, for
    /// <see cref="GraphicsRegistry.DrawHud(ModImage, int, int, int)"/>: 8 pixels a digit; it moves right when Link carries a thousand rupees.
    /// </summary>
    public (int X, int Y) NumberAt(HudPart part)
    {
        var (x, y, _, _) = Number(part);
        var (dx, dy, _) = _parts.GetValueOrDefault(part);
        return ((x + dx) * 8, (y + dy + 2) * 8);
    }

    // the tiles of a counter's number, or of the word over the hearts
    private static (int X, int Y, int Width, int Height) Number(HudPart part) => part switch
    {
        HudPart.Rupees => (Hud.NumberColumn(0), 1, Hud.NumberColumn(1) - Hud.NumberColumn(0) - 1, 1),
        HudPart.Bombs => (Hud.NumberColumn(1), 1, 2, 1),
        HudPart.Arrows => (Hud.NumberColumn(2), 1, 2, 1),
        HudPart.Keys => (Hud.NumberColumn(3), 1, 1, 1),
        HudPart.Life => (Hud.NumberColumn(3) + 1, 0, 32 - Hud.NumberColumn(3) - 1, 1),
        _ => (0, 0, 0, 0),
    };

    /// <summary>The game's HUD as the game lays it out again.</summary>
    public void ResetParts() { _parts.Clear(); LayOut(); }

    private void Layout(ushort[] t)
    {
        static bool In(int x, int y) => x >= 0 && x < 32 && y >= 0 && (y < 5 || y == 5 && x < 5);
        foreach (var part in _blank)
        {
            var (x0, y0, w, h) = Number(part);
            for (int x = x0; x < x0 + w; x++)
                if (h > 0) t[y0 * 32 + x] = 0x207f;
        }
        if (_magic != MagicMeterColor.Green)   // (the palette of the meter's four tiles)
            for (int y = 1; y <= 4; y++)
                t[y * 32 + 3] = (ushort)(t[y * 32 + 3] & (_magic switch { MagicMeterColor.Blue => 0xefff, MagicMeterColor.Red => 0xe7ff, MagicMeterColor.Yellow => 0xebff, _ => 0xe3ff }));
        if (_hearts != HeartColor.Red)   // (the hearts' tiles, whole, half and empty)
            for (int i = 32; i < 4 * 32; i++)
                if (i % 32 >= 18 && (t[i] & 0x3ff) is >= 0xa0 and <= 0xa4)
                    t[i] = (ushort)(t[i] & ~0x1c00 | (_hearts switch { HeartColor.Blue => 3, HeartColor.Green => 7, _ => 2 }) << 10);
        if (_arrows != HudArrows.ByBow)
            (t[Hud.ArrowsPictureColumn], t[Hud.ArrowsPictureColumn + 1]) = _arrows switch
            {
                HudArrows.Silver => ((ushort)0x2486, (ushort)0x2487), HudArrows.Wooden => ((ushort)0x20a7, (ushort)0x20a9), _ => ((ushort)0x207f, (ushort)0x207f),
            };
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
