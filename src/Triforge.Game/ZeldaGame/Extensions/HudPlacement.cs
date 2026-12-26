using System;
using Triforge.Snes;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: where the game's HUD goes on the picture and how big it is drawn (the options' HUD size and HUD position). The
/// game lays its HUD out for a 256-pixel-wide screen; here a place of that screen is taken to its place on the picture
/// shown, by what it is anchored to (a corner, the middle of a side, the center). The mods' own pictures and HD drawings go
/// through the same places (Game.Ui.Hud, UiPainter.HudPoint). The picture only: the game's RAM never changes.
/// </summary>
public static class HudPlacement
{
    /// <summary>The anchors' numbers, by rows (Presentation.Ui.UiAnchor names all nine of them).</summary>
    internal const int TopLeft = 0, Top = 1, TopRight = 2, Count = 9;

    /// <summary>The screen the game lays its HUD out for.</summary>
    internal const int DesignWidth = 256, DesignHeight = 224;

    /// <summary>The smallest and the biggest size, in percent.</summary>
    public const int MinPercent = 50, MaxPercent = 175;

    /// <summary>
    /// How far in from the picture's sides the HUD at the edges starts (game pixels): the touch screen's buttons that stand
    /// there. 0 without them.
    /// </summary>
    public static float InsetLeft, InsetRight;

    private static int Sides => ZeldaRtl.Env?.ppu?.extraLeftRight ?? 0;
    private static float ViewWidth => DesignWidth + 2 * Sides;
    private static float ViewHeight => DesignHeight + (ZeldaRtl.Env?.ppu?.extraBottomMax ?? 0);

    /// <summary>The HUD is at the picture's edges (the option, on a picture wider than the game's own).</summary>
    public static bool AtEdges => GameHost.PortAdditions && Config.Instance.HudAtEdges && Sides != 0;

    /// <summary>The HUD's size (1: the game's): the option's, held to what the picture's shape has room for.</summary>
    public static float Scale => !GameHost.PortAdditions ? 1f
        : Math.Min(Math.Clamp((int)Config.Instance.HudSize, MinPercent, MaxPercent) / 100f, ViewWidth / DesignWidth);

    /// <summary>The HUD is not drawn as the game has it.</summary>
    public static bool Changed => Scale != 1f || AtEdges;

    /// <summary>
    /// The game shows its HUD now: playing, its menus and texts, the transitions, Link's death... (not behind the maps).
    /// </summary>
    public static bool Shown => !(main_module_index == 0x0e && submodule_index is 3 or 7 or 10 && overworld_map_state is >= 1 and <= 6)   // (behind a map)
        && main_module_index is 0x06 or 0x07 or 0x08 or 0x09 or 0x0a or 0x0b or 0x0e or 0x0f or 0x10
        or 0x11 or 0x12 or 0x13 or 0x15 or 0x16;

    /// <summary>
    /// A point of the game's 256 x 224 screen, on the picture (game pixels, the wide sides negative / past 256): as far from
    /// <paramref name="anchor"/> as there, at the HUD's size.
    /// </summary>
    public static (float X, float Y) Place(int anchor, float x, float y)
    {
        float s = Scale, half = DesignWidth / 2f, left = half - half * s, right = half + half * s;
        if (AtEdges)
        {
            // (never farther in than the HUD in the middle would be)
            left = Math.Min(-Sides + Math.Max(0, InsetLeft), left);
            right = Math.Max(DesignWidth + Sides - Math.Max(0, InsetRight), right);
            if (s == 1f)
                (left, right) = (MathF.Ceiling(left), MathF.Floor(right));   // whole pixels: drawn into the picture itself
        }
        int column = anchor % 3, row = anchor / 3;
        float toX = column == 0 ? left : column == 1 ? half : right;
        return (toX + (x - column * half) * s, row * ViewHeight / 2 + (y - row * DesignHeight / 2f) * s);
    }

    // ---- what each tile of the HUD is anchored to ----

    private const int kColumns = 32, kRows = 6;

    /// <summary>The first column of the hearts, on the right of the counters.</summary>
    private static int HeartsColumn => ExtStats.On ? Hud.ExtHeartsX : 20;

    // (what a mod moved: the anchor + 1 of each tile it covers now; null: nothing moved)
    private static byte[] s_moved;

    /// <summary>The tiles a mod's layout moved, each kept whole on the side it was moved to; null: none.</summary>
    internal static void SetMoved(System.Collections.Generic.IEnumerable<(int X, int Y, int Width, int Height)> parts)
    {
        byte[] map = null;
        if (parts != null)
            foreach (var (x0, y0, w, h) in parts)
            {
                map ??= new byte[kColumns * kRows];
                for (int y = Math.Max(0, y0); y < Math.Min(kRows, y0 + h); y++)
                    for (int x = Math.Max(0, x0); x < Math.Min(kColumns, x0 + w); x++)
                        map[y * kColumns + x] = (byte)(1 + SideOf(x0, w));
            }
        s_moved = map;
    }

    /// <summary>The side of the HUD a part of it is on: its left with the counters, its right with the hearts.</summary>
    internal static int SideOf(int column, int width) => column + width / 2f < 20 ? TopLeft : TopRight;

    /// <summary>What a tile of the HUD (column 0-31, row 0-5) is anchored to.</summary>
    internal static int TileAnchor(int column, int row) =>
        s_moved is { } m && m[row * kColumns + column] is > 0 and var a ? a - 1 : column < HeartsColumn ? TopLeft : TopRight;

    /// <summary>
    /// What a mod's picture on the HUD layer goes with when it does not say: the part of the HUD it is drawn on; -1: none, it
    /// stays where it is drawn (the menus' and the texts' pictures).
    /// </summary>
    internal static int PictureAnchor(in Ppu.ExtObj o)
    {
        if (o.Y + o.Height <= Ppu.kHudTop || o.Y >= Ppu.kHudBottom || o.X + o.Width <= 0 || o.X >= DesignWidth)
            return -1;
        int x = o.X + o.Width / 2, y = o.Y + o.Height / 2;
        int column = Math.Clamp(x / 8, 0, kColumns - 1), row = Math.Clamp((y - Ppu.kHudTop) / 8, 0, kRows - 1);
        if (s_moved != null && s_moved[row * kColumns + column] != 0)
            return TileAnchor(column, row);
        // (under the counters the HUD is empty: what is there is in the middle of the screen, a timer)
        return x >= 64 && column < HeartsColumn && row >= 2 ? Top : TileAnchor(column, row);
    }
}
