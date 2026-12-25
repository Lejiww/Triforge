using System;
using System.Collections.Generic;
using Triforge.Snes;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Presentation.Hd;

/// <summary>
/// The flames just off the picture (a wall's torch past its edge): the light map finds the flames on the picture's own
/// pixels (HdPrep.fx's FireCells), and a flame's light reaches some 80 pixels around it. Those past the edges are read
/// here from the background's tiles, in the same cells of 4 x 4 pixels, so that their light is there before they are:
/// without them it came at once with the torch's first pixels. Only where the camera can go from where Link is (the
/// torches of the room behind the wall give nothing). Read from the game's RAM and the PPU, never written.
/// </summary>
internal static class FiresBeyond
{
    /// <summary>The cells kept past each edge of the picture: how far a flame's light goes (HdPrep.fx's REACH).</summary>
    public const int kReach = 22;
    /// <summary>The cells, <see cref="Columns"/> x <see cref="Rows"/>, the picture's first one at (kReach, kReach): how much
    /// fire is there past the edges (0 to 1); 0 on the picture itself.</summary>
    public static float[] Cells = new float[0];
    public static int Columns, Rows;
    /// <summary>At least one flame there.</summary>
    public static bool Any;

    private const int kCell = 4;
    // a tile with no flame is read again after so many frames (a torch just lit), one with a flame at each
    private const int kReadAgain = 16;
    // each tile read: its pixels' fire (the warm colors around a flame below 0), null: none
    private static readonly Dictionary<long, (int Frame, float[] Fire)> s_tiles = new();
    private static int s_place = -1;
    private static readonly ushort[] s_low = new ushort[64], s_high = new ushort[64];
    private static float[] s_warm = new float[0];
    private static bool s_anyWarm;

    /// <summary>The flames around the picture <see cref="HdScene.Update"/> has just placed.</summary>
    public static void Find(Ppu ppu)
    {
        Columns = (HdScene.Width + kCell - 1) / kCell + 2 * kReach;
        Rows = (HdScene.Height + kCell - 1) / kCell + 2 * kReach;
        int n = Columns * Rows;
        if (Cells.Length != n)
        {
            Cells = new float[n];
            s_warm = new float[n];
        }
        else if (Any)
            Array.Clear(Cells);
        Any = false;
        if (!HdScene.Indoors && !(HdScene.Outdoors && OwExtTilemap.Active))
            return;
        if (HdScene.Place != s_place || s_tiles.Count > 20_000)
        {
            s_tiles.Clear();
            s_place = HdScene.Place;
        }
        int left = (int)HdScene.WorldLeft, top = (int)HdScene.WorldTop, right = left + HdScene.Width, bottom = top + HdScene.Height;
        const int reach = kReach * kCell;
        for (int ty = (top - reach) >> 3; ty <= (bottom + reach - 1) >> 3; ty++)
            for (int tx = (left - reach) >> 3; tx <= (right + reach - 1) >> 3; tx++)
            {
                int wx = tx * 8, wy = ty * 8;
                if (wx >= left && wx + 8 <= right && wy >= top && wy + 8 <= bottom)
                {
                    tx = (right >> 3) - 1;   // (the picture's own: on to its other edge)
                    continue;
                }
                if (wx < 0 || wy < 0 || !InSight(wx + 4, wy + 4))
                    continue;
                if (FireOf(ppu, wx, wy) is { } fire)
                    Add(fire, wx - left, wy - top);
            }
        if (!s_anyWarm && !Any)
            return;
        s_anyWarm = false;
        // (as FireCells: the warm colors count with a flame of the same cell only)
        for (int i = 0; i < n; i++)
        {
            if (Cells[i] > 0)
                Cells[i] = Math.Min((Cells[i] + s_warm[i]) / (kCell * kCell) * 3f, 1f);
            s_warm[i] = 0;
        }
    }

    // The camera can show that place from where Link is.
    private static bool InSight(int wx, int wy)
    {
        if (HdScene.Indoors)
            return DungeonWideView.InLinksPart(wx, wy);
        // outdoors: inside the area's own scroll (ow_scroll_vars0: ystart, yend, xstart, xend); the open world has no edge
        return OpenWorld.Active
               || wx >= BitConverter.ToUInt16(g_ram, 0x604) && wx < BitConverter.ToUInt16(g_ram, 0x606) + 256
               && wy >= BitConverter.ToUInt16(g_ram, 0x600) && wy < BitConverter.ToUInt16(g_ram, 0x602) + 224;
    }

    // A tile's fire in the cells its pixels past the picture's edges are in; x, y: its place on the picture.
    private static void Add(float[] fire, int x, int y)
    {
        for (int i = 0; i < 64; i++)
        {
            float f = fire[i];
            int px = x + (i & 7), py = y + (i >> 3);
            if (f == 0 || (uint)px < (uint)HdScene.Width && (uint)py < (uint)HdScene.Height)
                continue;
            int cx = (px + kReach * kCell) / kCell, cy = (py + kReach * kCell) / kCell;
            if (px < -kReach * kCell || py < -kReach * kCell || cx >= Columns || cy >= Rows)
                continue;
            if (f > 0)
            {
                Cells[cy * Columns + cx] += f;
                Any = true;
            }
            else
            {
                s_warm[cy * Columns + cx] -= f;
                s_anyWarm = true;
            }
        }
    }

    private static float[] FireOf(Ppu ppu, int wx, int wy)
    {
        long key = (long)wy << 32 | (uint)wx;
        if (s_tiles.TryGetValue(key, out var known) && known.Fire == null
            && (uint)(HdScene.Frame - known.Frame) < kReadAgain + (((wx ^ wy) >> 3) & 7))   // (not all of them at the same frame)
            return null;
        var fire = Read(ppu, wx, wy, known.Fire);
        s_tiles[key] = (HdScene.Frame, fire);
        return fire;
    }

    // The tile's pixels as HdPrep.fx's FireCells reads the picture's: the upper background's where it is opaque, else
    // the ground's.
    private static float[] Read(Ppu ppu, int wx, int wy, float[] into)
    {
        if (HdScene.Chests && HdScene.IsChest(wx, wy) || !ppu.TileColorsAt(1, wx, wy, s_low))
            return null;
        // (BG1 where it goes with the ground: not the lamp's cone, a floor that moves, the clouds)
        bool high = HdScene.Indoors && (ppu.screenEnabled[0] & 1) != 0
                    && BG1HOFS_copy2 == BG2HOFS_copy2 && BG1VOFS_copy2 == BG2VOFS_copy2 && ppu.TileColorsAt(0, wx, wy, s_high);
        bool any = false;
        var light = ppu.brightnessMult;
        for (int i = 0; i < 64; i++)
        {
            int c = high && s_high[i] != 0 ? s_high[i] : s_low[i];
            float f = 0;
            if (c != 0)
            {
                int r = light[c & 31], g = light[c >> 5 & 31], b = light[c >> 10 & 31];
                float strength = (r * 0.6f + g * 0.4f) / 255f;
                if (r >= 166 && g * 10 >= r * 3 && g * 100 <= r * 92 && b * 10 <= r * 4)
                    f = strength;
                else if (r >= 150 && g * 100 >= r * 45 && g * 100 <= r * 85 && b * 100 <= r * 55)
                    f = strength * -0.35f;
            }
            if (f != 0 && into == null)
                into = new float[64];
            if (into != null)
                into[i] = f;
            any |= f != 0;
        }
        return any ? into : null;
    }
}
