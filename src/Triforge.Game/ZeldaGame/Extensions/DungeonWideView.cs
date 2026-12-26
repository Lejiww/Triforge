using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port customisation (wide camera, indoors): the widescreen picture of a dungeon room.
/// <list type="bullet">
/// <item>The view stays inside the room: where the camera stops against a side of a room wider than the SNES screen,
/// the picture is shifted inward instead of showing black past the wall (as outdoors, ZeldaRtl.WideCameraShift).</item>
/// <item>A room transition (07_01 between parts of a room, 07_02 to the next room) slides that shift and the side space
/// from the old room's to the new one's in step with the scroll, instead of switching at once.</item>
/// <item>During a transition the extra columns show the old room from a copy of its tilemaps taken when the
/// transition began (the game overwrites VRAM with the new room part by part), the new room from its tilemaps in
/// WRAM, and nothing elsewhere - never VRAM's wrapped tiles, which belong to the other room.</item>
/// <item>In a dark room lit by the lamp, only Link's own light cone shows: BG1's map holds four, one for each way he
/// faces, and the wide picture reached the next one.</item>
/// </list>
/// The picture only: the game's RAM is never written. Used only with <see cref="GameHost.PortAdditions"/> and the
/// wide camera on.
/// </summary>
public static class DungeonWideView
{
    // A room part the camera may show, in world pixels: the camera's range (room_bounds) widened by the screen.
    private struct Area
    {
        public int X0, X1, Y0, Y1;   // the scroll's range: the picture covers X0..X1+256, Y0..Y1+224
        public bool Contains(int x, int y) => x >= X0 && x < X1 + 256 && y >= Y0 && y < Y1 + 224;
        public Area Moved(int dx, int dy) => new Area { X0 = X0 + dx, X1 = X1 + dx, Y0 = Y0 + dy, Y1 = Y1 + dy };
    }

    // the last frame drawn
    private static bool s_last;
    private static Area s_lastArea;
    private static int s_lastH, s_lastV, s_lastShiftX, s_lastShiftY;

    // the transition being drawn
    private static bool s_trans;
    private static int s_kind;                    // 1: inside the room (07_01), 2: to another room (07_02)
    private static Area s_old, s_new;
    private static int s_oldDX, s_oldDY;          // the old room moved by the transition (teleport doors), its copy not
    private static int s_dir, s_start, s_end;     // overworld_screen_transition, the scroll's start and end (-1: not known yet)
    private static int s_shiftX0, s_shiftY0;
    private static bool s_newReady;               // the next room is in WRAM's tilemaps (07_02 past loading it)
    private static readonly ushort[][] s_copy = { new ushort[0x1000], new ushort[0x1000] };   // the old room's BG1 / BG2

    private const int ExtNone = 0xffff;   // Ppu's entry with nothing: drawn as the backdrop
    private static readonly int[] s_coreX = new int[2], s_coreY = new int[2];
    private static bool s_source;
    private static bool s_cone;                   // BG1 is the light cone (a dark room lit by the lamp), not the room
    private static int s_coneX, s_coneY;          // Link's place in the cones' map: in the quarter of his own cone
    private static int s_coneDark;                // the cones' map's entry with no light
    private static readonly Snes.Ppu.RoomTileSource s_tileSource = TileAt;

    private static Area CurrentArea()
    {
        int qm = quadrant_fullsize_x >> 1, qy = quadrant_fullsize_y >> 1;
        var rbx = room_bounds_x;
        var rby = room_bounds_y;
        return new Area { X0 = rbx[qm], X1 = rbx[qm + 2], Y0 = rby[qy], Y1 = rby[qy + 2] };
    }

    /// <summary>World pixel (x, y) is in the part of the room the camera can show from where Link is.</summary>
    public static bool InLinksPart(int x, int y) => CurrentArea().Contains(x, y);

    /// <summary>
    /// The side space and shift of the room's picture this frame (ZeldaRtl.ComputeSideSpace indoors, wide camera on).
    /// <paramref name="commit"/>: the frame being drawn (the transition's state advances); false: a query.
    /// </summary>
    public static void Compute(bool commit, int e, int bottomSpace, out int extraLeft, out int extraRight,
                               out int extraBottom, out int shiftX, out int shiftY)
    {
        Area cur = CurrentArea();
        int h = BG2HOFS_copy2, v = BG2VOFS_copy2;
        bool trans = main_module_index == 7 && submodule_index is 1 or 2 && s_last;
        if (trans && !s_trans && commit)
        {
            // the transition's first frame: the game has already set the new bounds (and moved the camera to the next
            // room's place for teleport doors); the old room is the last frame's
            s_trans = true;
            s_kind = submodule_index;
            int dx = (short)(h - s_lastH), dy = (short)(v - s_lastV);
            s_oldDX = Math.Abs(dx) >= 0x100 ? (dx + 0x80) & ~0xff : 0;
            s_oldDY = Math.Abs(dy) >= 0x100 ? (dy + 0x80) & ~0xff : 0;
            s_old = s_lastArea.Moved(s_oldDX, s_oldDY);
            s_dir = overworld_screen_transition;
            s_start = s_dir < 2 ? v : h;
            s_end = -1;
            s_shiftX0 = s_lastShiftX;
            s_shiftY0 = s_lastShiftY;
            if (s_kind == 2)
                CopyOldRoom();
        }
        else if (!trans && commit)
            s_trans = false;

        if (trans && s_trans)
        {
            s_new = cur;
            int pos = s_dir < 2 ? v : h;
            int end = s_end;
            if (end < 0 && pos != s_start)
            {
                // the scroll has begun: it ends where the game's target is ((&up_down_scroll_target)[dir], 9 bits;
                // kStaircaseTab3: down and right forward)
                int target = BitConverter.ToUInt16(g_ram, 0x610 + s_dir * 2) & 0x1ff;
                int sign = (s_dir & 1) == 0 ? 1 : -1;
                int dist = (sign > 0 ? target - (s_start & 0x1fc) : (s_start & 0x1fc) - target) & 0x1ff;
                end = s_start + sign * dist;
                if (commit) s_end = end;
            }
            if (end < 0)
            {
                // not scrolling yet: the old room as it was
                shiftX = s_shiftX0;
                shiftY = s_shiftY0;
                Extra(s_old, h, v, e, bottomSpace, shiftX, shiftY, out extraLeft, out extraRight, out extraBottom);
            }
            else
            {
                int span = end - s_start;
                double p = span == 0 ? 1 : Math.Clamp((double)(pos - s_start) / span, 0, 1);
                Shift(cur, s_dir >= 2 ? end : h, s_dir < 2 ? end : v, e, bottomSpace, out int sx1, out int sy1);
                shiftX = (int)Math.Round(s_shiftX0 + (sx1 - s_shiftX0) * p);
                shiftY = (int)Math.Round(s_shiftY0 + (sy1 - s_shiftY0) * p);
                Extra(Between(s_old, cur, p), h, v, e, bottomSpace, shiftX, shiftY, out extraLeft, out extraRight, out extraBottom);
            }
            if (commit)
            {
                s_newReady = s_kind == 2 && subsubmodule_index >= 3;
                s_source = true;
            }
        }
        else
        {
            Shift(cur, h, v, e, bottomSpace, out shiftX, out shiftY);
            Extra(cur, h, v, e, bottomSpace, shiftX, shiftY, out extraLeft, out extraRight, out extraBottom);
            if (commit)
                s_source = false;
        }

        if (commit)
        {
            if (!s_trans)
                s_lastArea = cur;
            s_lastH = h;
            s_lastV = v;
            s_lastShiftX = shiftX;
            s_lastShiftY = shiftY;
            s_last = true;
        }
    }

    /// <summary>No room picture this frame (another module): the next transition starts afresh.</summary>
    public static void Reset(bool commit)
    {
        if (!commit) return;
        s_last = false;
        s_trans = false;
        s_source = false;
    }

    // The shift keeping the picture inside the area with the camera at (h, v): toward the inside where one side has
    // less room than the extra columns, centred when the area is narrower than the picture; rows from above rather
    // than black ones at the bottom, without going above the area.
    private static void Shift(Area a, int h, int v, int e, int bottomSpace, out int shiftX, out int shiftY)
    {
        int l = Math.Max(h - a.X0, 0), r = Math.Max(a.X1 - h, 0);
        shiftX = 0;
        if (l + r < 2 * e)
            shiftX = (r - l) / 2;
        else if (l < e)
            shiftX = Math.Min(e - l, Math.Max(0, r - e));
        else if (r < e)
            shiftX = -Math.Min(e - r, Math.Max(0, l - e));
        int b = Math.Max(a.Y1 - v, 0);
        shiftY = b < bottomSpace ? Math.Clamp(bottomSpace - b, 0, Math.Max(v - a.Y0, 0)) : 0;
    }

    // The side space showing the area and nothing past it, with the camera at (h, v) and that shift.
    private static void Extra(Area a, int h, int v, int e, int bottomSpace, int shiftX, int shiftY,
                              out int extraLeft, out int extraRight, out int extraBottom)
    {
        extraLeft = Math.Clamp(h + shiftX - a.X0, 0, e);
        extraRight = Math.Clamp(a.X1 - h - shiftX, 0, e);
        extraBottom = Math.Clamp(a.Y1 - v + shiftY, 0, bottomSpace);
    }

    // What is shown at that point of the scroll (0..1): each side goes from the end of the room left to the end of the next
    // one, so the next room opens and the one left closes as they go by (both were shown whole while they scrolled: a
    // side lit up at once when the scroll began, and went black at once when it ended).
    private static Area Between(Area left, Area next, double p)
    {
        int At(int from, int to) => (int)Math.Round(from + (to - from) * p);
        return new Area { X0 = At(left.X0, next.X0), X1 = At(left.X1, next.X1), Y0 = At(left.Y0, next.Y0), Y1 = At(left.Y1, next.Y1) };
    }

    // The old room's BG1 / BG2 tilemaps as VRAM holds them now (64 x 64, in VRAM's four 32 x 32 screens).
    private static void CopyOldRoom()
    {
        var ppu = ZeldaRtl.Env.ppu;
        for (int l = 0; l < 2; l++)
        {
            int adr = ppu.bgLayer[l].tilemapAdr;
            for (int i = 0; i < 0x1000; i++)
                s_copy[l][i] = ppu.vram[(adr + i) & 0x7fff];
        }
    }

    /// <summary>
    /// Before the PPU draws: during a transition, the extra columns' tiles come from <see cref="TileAt"/>; the light
    /// cone's always.
    /// </summary>
    public static void BeginDrawing(Snes.Ppu ppu)
    {
        // (leaving the room, the game clears hdr_dungeon_dark_with_lantern at once: the cone still shows while the picture
        // fades out)
        bool leaving = s_cone && submodule_index != 0 && darkening_or_lightening_screen == 0;
        s_cone = s_last && !ZeldaRtl.DungeonMapShown && TS_copy != 0 && (hdr_dungeon_dark_with_lantern != 0 || leaving) &&
                 (ppu.extraLeftRight != 0 || ppu.extraBottomMax != 0);
        if (!s_source && !s_cone || ppu.roomTileSource != null)
            return;   // (a mod's big room draws its own)
        ppu.roomTileSource = s_tileSource;
        if (s_cone)
        {
            s_coneX = link_x_coord + 8 - BG2HOFS_copy2 + BG1HOFS_copy2;
            s_coneY = link_y_coord + 12 - BG2VOFS_copy2 + BG1VOFS_copy2;
            s_coneDark = ppu.vram[ppu.bgLayer[0].tilemapAdr & 0x7fff];
        }
        ppu.roomWorldX[0] = s_coreX[0] = BG1HOFS_copy2;
        ppu.roomWorldY[0] = s_coreY[0] = BG1VOFS_copy2;
        ppu.roomWorldX[1] = s_coreX[1] = BG2HOFS_copy2;
        ppu.roomWorldY[1] = s_coreY[1] = BG2VOFS_copy2;
    }

    /// <summary>
    /// The tilemap entry of BG1 (layer 0) / BG2 (1) at a world pixel during a transition: VRAM's on the SNES screen
    /// (the game's), the old room's copy in the old room, WRAM's in the next room, nothing elsewhere. The light cone's
    /// map (its own scroll, not the room's), in a transition or not: VRAM's in Link's quarter, no light in the others.
    /// </summary>
    private static int TileAt(int layer, int wx, int wy)
    {
        if (layer == 0 && s_cone)
            return ((wx ^ s_coneX) & 0x100) == 0 && ((wy ^ s_coneY) & 0x100) == 0 ? -1 : s_coneDark;
        if (!s_source)
            return -1;
        if (wx >= s_coreX[layer] && wx < s_coreX[layer] + 256 && wy >= s_coreY[layer] && wy < s_coreY[layer] + 224)
            return -1;
        if (s_old.Contains(wx, wy))
        {
            if (s_kind != 2) return -1;
            int x = (wx - s_oldDX) >> 3 & 63, y = (wy - s_oldDY) >> 3 & 63;
            return s_copy[layer][((y & 31) << 5 | x & 31) + ((x & 32) != 0 ? 0x400 : 0) + ((y & 32) != 0 ? 0x800 : 0)];
        }
        if (s_new.Contains(wx, wy))
        {
            if (s_kind != 2) return -1;
            if (!s_newReady) return ExtNone;
            int i = (wy >> 3 & 63) * 64 + (wx >> 3 & 63);
            return layer == 0 ? Get_dung_bg1(i) : Get_dung_bg2(i);
        }
        return ExtNone;
    }
}
