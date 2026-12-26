using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: the areas of a mod's world of any size in 512-pixel cells (1 x 2, 2 x 1, 3 x 3 ... 8 x 8), past the game's
/// small (1 x 1) and large (2 x 2) ones. The game keeps an area's map16 grid in dung_bg2 (64 x 64 words at WRAM
/// 0x2000, which cannot grow: dung_bg1 follows). Such an area's whole grid is kept here, outside WRAM, and dung_bg2
/// holds a window of 2 x 2 cells of it, always on cell boundaries so that the VRAM tilemap stays where the game puts
/// it: the game's code runs on the window exactly as in a large area (overworld_offset_base_x / _y are the window's
/// top left, map16_load_src_off is window-relative), and the window moves by one cell when the view nears its edge
/// (<see cref="Recenter"/>). An axis one cell long is handled as a small area's (its 512 pixels all in VRAM, the
/// map loading wrapping on it). Only in a mod's world: the game's own overworld (and the 1 x 1 / 2 x 2 areas of mods'
/// worlds) never come here, every hook is a no-op for them.
/// </summary>
public static class OwBigArea
{
    private struct Geometry
    {
        public bool Ext;
        public int Head, W, H;      // the area's top left cell, its size in cells
        public int ORow, OCol;      // the window's top left in 16-pixel tiles from the area's top left (multiples of 32)
        public int X => (Head & 7) * 0x200;
        public int Y => (Head >> 3 & 7) * 0x200;
        public int Stride => W * 32;
    }

    private static Geometry s_game;        // the area the game is in (set with its screen size)
    private static Geometry s_buf;         // the area whose map is decoded (s_full and the window)
    private static (int row, int col)? s_pending;   // the window a transition chose for the area entered
    private static ushort[] s_full = Array.Empty<ushort>();

    /// <summary>An area shape the game has no layout for (anything but 1 x 1 and 2 x 2).</summary>
    public static bool IsExtShape(int w, int h) => !(w == h && w <= 2);

    private static bool InModWorld => GameHost.InModWorld != null;

    /// <summary>The area the game is in is one of these (its screen size, scrolling, transitions).</summary>
    public static bool GameExt => s_game.Ext && InModWorld;

    /// <summary>The map decoded (dung_bg2 and the whole grid here) is one of these.</summary>
    public static bool BufExt => s_buf.Ext && InModWorld;

    /// <summary>The window's left column (16-pixel tiles from the area's left; 0 outside these areas).</summary>
    internal static int WindowCol => BufExt ? s_buf.OCol : 0;
    internal static int WindowRow => BufExt ? s_buf.ORow : 0;

    // ---- Per axis: an axis one cell long is a small area's ----

    /// <summary>The area entered by a transition along these direction bits (1/2 horizontal, 4/8 vertical) is small that way.</summary>
    public static bool TransSmall(int dirBits, bool vanillaSmall) =>
        GameExt ? ((dirBits & 3) != 0 ? s_game.W == 1 : s_game.H == 1) : vanillaSmall;

    public static bool SmallX(bool vanillaSmall) => GameExt ? s_game.W == 1 : vanillaSmall;
    public static bool SmallY(bool vanillaSmall) => GameExt ? s_game.H == 1 : vanillaSmall;

    /// <summary>The map loading wraps on columns (an area one cell wide) / rows (one cell high).</summary>
    public static bool WrapX => GameExt && s_game.W == 1;
    public static bool WrapY => GameExt && s_game.H == 1;

    /// <summary>overworld_right_bottom_bound_for_scroll for X: the game has one bound for both axes (square areas).</summary>
    public static ushort BoundX(ushort bound) => GameExt ? (ushort)((s_game.W * 2 - 1) << 8 | (bound & 0xff)) : bound;

    /// <summary>map16_load_src_off's row (signed: the game lets it go just above the window) and column.</summary>
    public static int SrcRow(ushort src) => (short)src >> 7;
    public static int SrcCol(ushort src) => (src & 0x7f) >> 1;

    /// <summary>
    /// The window's top left (tiles, along one axis) for a view whose top left is at tile <paramref name="camTile"/> of
    /// an area <paramref name="cells"/> long: the view 8 to 39 tiles into it, as <see cref="Recenter"/> keeps it.
    /// </summary>
    public static int WindowOrigin(int camTile, int cells) =>
        cells <= 2 ? 0 : Math.Clamp((camTile - 8) >> 5 << 5, 0, cells * 32 - 64);

    // ---- Transitions and screen size ----

    /// <summary>
    /// kSwitchAreaTab1 for a transition into a cell of such an area (null for the other areas): the window is put on
    /// the cell entered as in a large area (its lower or right half when the cell is the area's last row / column),
    /// and the offset is the large area's (or the small area's along an axis one cell long).
    /// </summary>
    public static int? SwitchAreaOffset(IModWorldHost mw, int dir, int cell)
    {
        int head = mw.AreaHead(cell & 0x3f), w = mw.AreaWidth(head), h = mw.AreaHeight(head);
        if (!IsExtShape(w, h))
            return null;
        int cx = (cell & 7) - (head & 7), cy = (cell >> 3 & 7) - (head >> 3);
        bool bigX = w > 1, bigY = h > 1;
        int oRow, oCol;
        if (dir < 2)
        {
            oCol = dir == 0 || !bigX ? 0 : (w - 2) * 32;
            oRow = bigX ? Math.Min(cy, Math.Max(h - 2, 0)) * 32 : cy * 32;
        }
        else
        {
            oRow = dir == 2 || !bigY ? 0 : (h - 2) * 32;
            oCol = bigY ? Math.Min(cx, Math.Max(w - 2, 0)) * 32 : cx * 32;
        }
        s_pending = (oRow, oCol);
        bool lower = cy * 32 - oRow == 32, right = cx * 32 - oCol == 32;
        return dir switch
        {
            0 => 0x60 + (lower ? 0x1000 : 0),
            1 => (bigX ? 0x80 : 0x40) + (lower ? 0x1000 : 0),
            2 => 0x1800 + (right ? 0x40 : 0),
            _ => (bigY ? 0x2000 : 0x1000) + (right ? 0x40 : 0),
        };
    }

    /// <summary>
    /// A transition leaves such an area: map16_load_src_off as the game would have it with the window on the cell
    /// boundaries of the view (what kSwitchAreaTab0 keeps of it: the row and column inside a cell).
    /// </summary>
    public static ushort CanonicalSrc(ushort src)
    {
        if (!GameExt)
            return src;
        int row = SrcRow(src) + s_game.ORow, col = SrcCol(src) + s_game.OCol;
        return (ushort)((row & 31) << 7 | (col & 31) << 1);
    }

    /// <summary>
    /// End of Overworld_LoadGFXAndScreenSize: in such an area, the bound's high byte from its height, and the map's
    /// base and masks for its window (the one the transition chose, else the one the view and map16_load_src_off give).
    /// </summary>
    public static void OnScreenSize()
    {
        var pending = s_pending;
        s_pending = null;
        var mw = GameHost.InModWorld;
        if (mw == null)
        {
            s_game.Ext = false;
            return;
        }
        int head = mw.AreaHead(overworld_screen_index & 0x3f), w = mw.AreaWidth(head), h = mw.AreaHeight(head);
        if (!IsExtShape(w, h))
        {
            s_game.Ext = false;
            return;
        }
        var g = new Geometry { Ext = true, Head = head, W = w, H = h };
        if (pending is var (r, c))
        {
            g.ORow = r;
            g.OCol = c;
        }
        else
        {
            // A load (exit, door, warp): the view's top left tile minus map16_load_src_off's, to the cell.
            ushort src = map16_load_src_off;
            int camRow = (BG2VOFS_copy2 - g.Y) >> 4, camCol = (BG2HOFS_copy2 - g.X) >> 4;
            g.ORow = h == 1 ? 0 : Math.Max(0, (camRow - SrcRow(src) + 16) >> 5 << 5);
            g.OCol = w == 1 ? 0 : Math.Max(0, (camCol - SrcCol(src) + 16) >> 5 << 5);
        }
        s_game = g;
        g_ram[0x717] = (byte)(h * 2 - 1);   // BYTE(overworld_right_bottom_bound_for_scroll + 1): the bottom edge
        overworld_offset_base_y = (ushort)(g.Y + g.ORow * 16);
        overworld_offset_base_x = (ushort)((g.X + g.OCol * 16) >> 3);
        overworld_offset_mask_y = (ushort)(h == 1 ? 0x1f0 : 0x3f0);
        overworld_offset_mask_x = (ushort)((w == 1 ? 0x1f0 : 0x3f0) >> 3);
    }

    // ---- The map ----

    /// <summary>
    /// Overworld_DecompressAndDrawAllQuadrants for such an area: every cell decoded into the whole grid, the mods'
    /// tiles over it (IWorldRules.OnOverworldDecoded), then the window copied into dung_bg2. False for the other areas.
    /// </summary>
    public static bool Decode(IModWorldHost mw, int si)
    {
        if (!GameExt)
        {
            s_buf.Ext = false;
            return false;
        }
        var g = s_game;
        int stride = g.Stride, n = stride * g.H * 32;
        if (s_full.Length != n)
            s_full = new ushort[n];
        for (int dy = 0; dy < g.H; dy++)
            for (int dx = 0; dx < g.W; dx++)
            {
                // The game's decoder writes a cell's 32 x 32 map16 into dung_bg2's top left.
                Overworld.Overworld_DecompressAndDrawOneQuadrant(0x2000, mw.MapArea((g.Head + dy * 8 + dx) & 0x3f));
                for (int r = 0; r < 32; r++)
                    for (int c = 0; c < 32; c++)
                        s_full[(dy * 32 + r) * stride + dx * 32 + c] = Get_dung_bg2(r * 64 + c);
            }
        s_buf = g;
        GameHost.World.OnOverworldDecoded(si);
        CopyWindow();
        return true;
    }

    private static void CopyWindow()
    {
        var g = s_buf;
        for (int r = 0; r < 64; r++)
            for (int c = 0; c < 64; c++)
            {
                int ar = g.ORow + r, ac = g.OCol + c;
                ushort v = ar < g.H * 32 && ac < g.W * 32 ? s_full[ar * g.Stride + ac] : (ushort)0;
                int o = 0x2000 + (r * 64 + c) * 2;
                g_ram[o] = (byte)v;
                g_ram[o + 1] = (byte)(v >> 8);
            }
    }

    private static void WriteBack()
    {
        var g = s_buf;
        for (int r = 0; r < 64; r++)
            for (int c = 0; c < 64; c++)
            {
                int ar = g.ORow + r, ac = g.OCol + c;
                if (ar < g.H * 32 && ac < g.W * 32)
                    s_full[ar * g.Stride + ac] = Get_dung_bg2(r * 64 + c);
            }
    }

    /// <summary>
    /// Start of OverworldHandleMapScroll: keeps map16_load_src_off 8-39 tiles into the window (the map loading reads 8
    /// tiles before it and 24 after) by moving the window a cell, while the area goes on that way (an area two cells
    /// long entered along its other, one-cell axis has the window on the cell entered: it moves back as the view does).
    /// </summary>
    public static void Recenter()
    {
        if (!GameExt || !s_buf.Ext || s_buf.Head != s_game.Head)
            return;
        ushort src = map16_load_src_off;
        int row = SrcRow(src), col = SrcCol(src), dr = 0, dc = 0;
        var g = s_buf;
        if (g.H > 1)
        {
            if (row < 8 && g.ORow > 0) dr = -32;
            else if (row >= 40 && g.ORow + 64 < g.H * 32) dr = 32;
        }
        if (g.W > 1)
        {
            if (col < 8 && g.OCol > 0) dc = -32;
            else if (col >= 40 && g.OCol + 64 < g.W * 32) dc = 32;
        }
        if (dr == 0 && dc == 0)
            return;
        WriteBack();
        s_buf.ORow += dr;
        s_buf.OCol += dc;
        s_game.ORow = s_buf.ORow;
        s_game.OCol = s_buf.OCol;
        CopyWindow();
        int d = dr * 0x80 + dc * 2;
        map16_load_src_off = (ushort)(src - d);
        overworld_offset_base_y = (ushort)(overworld_offset_base_y + dr * 16);
        overworld_offset_base_x = (ushort)(overworld_offset_base_x + dc * 2);
        for (int i = 0, end = num_memorized_tiles >> 1; i < end; i++)
            Set_memorized_tile_addr(i, (ushort)((Get_memorized_tile_addr(i) - d) & 0x1fff));
    }

    /// <summary>
    /// A tile lookup (x in 8-pixel units, y in pixels) outside the window but inside the area: its map16 from the whole
    /// grid (the window would wrap). False elsewhere: the game reads dung_bg2 as always.
    /// </summary>
    public static bool TryReadOutside(int x8, int y, out ushort m16)
    {
        m16 = 0;
        if (!BufExt)
            return false;
        var g = s_buf;
        int col = (x8 * 8 - g.X) >> 4, row = (y - g.Y) >> 4;
        if ((uint)col >= (uint)(g.W * 32) || (uint)row >= (uint)(g.H * 32))
            return false;
        int wr = row - g.ORow, wc = col - g.OCol;
        if ((uint)wr < (uint)(g.H == 1 ? 32 : 64) && (uint)wc < (uint)(g.W == 1 ? 32 : 64))
            return false;
        m16 = s_full[row * g.Stride + col];
        return true;
    }

    // ---- Tile changes past the window ----

    private static int s_farWin = -1, s_farW, s_farH, s_farRow, s_farCol, s_farVram, s_farMem;
    private static readonly ushort[] s_farSaved = new ushort[16];

    /// <summary>
    /// A tile change of the game's code (a bomb, a sprite's door) at world place (<paramref name="x8"/> in 8-pixel units,
    /// <paramref name="y"/> in pixels) outside the window but inside the area: the window position <paramref name="pos"/>
    /// the game computed wraps onto another tile. The <paramref name="w"/> x <paramref name="h"/> tiles from there (as
    /// the game's code addresses them: pos, pos + 2, pos + 0x80...) are put into dung_bg2 at those positions from the
    /// whole grid; <see cref="FarEnd"/> takes the changes back to the whole grid and drops what the code queued for the
    /// VRAM (the tilemap there shows other tiles). False when the place is in the window: the game's code as always.
    /// </summary>
    public static bool FarBegin(int x8, int y, int pos, int w, int h)
    {
        if (!BufExt || s_farWin >= 0 || w * h > s_farSaved.Length)
            return false;
        var g = s_buf;
        int col = (x8 * 8 - g.X) >> 4, row = (y - g.Y) >> 4;
        if (x8 * 8 < g.X || y < g.Y || col >= g.W * 32 || row >= g.H * 32 || InWindow(row, col))
            return false;
        s_farWin = (pos >> 1) & 0xfff;
        s_farW = w;
        s_farH = h;
        s_farRow = row;
        s_farCol = col;
        s_farVram = vram_upload_offset;
        s_farMem = num_memorized_tiles;
        for (int i = 0; i < h; i++)
            for (int j = 0; j < w; j++)
            {
                int wi = (s_farWin + i * 64 + j) & 0xfff;
                s_farSaved[i * w + j] = Get_dung_bg2(wi);
                int r = row + i, c = col + j;
                if (r < g.H * 32 && c < g.W * 32)
                    Set_dung_bg2(wi, GetTile(c, r));
            }
        return true;
    }

    /// <summary>End of a <see cref="FarBegin"/>: the tiles changed go to the whole grid (or to the window, with their VRAM update, for those inside it).</summary>
    public static void FarEnd()
    {
        if (s_farWin < 0)
            return;
        var g = s_buf;
        int n = s_farW * s_farH;
        Span<ushort> now = stackalloc ushort[n];
        for (int i = 0; i < s_farH; i++)
            for (int j = 0; j < s_farW; j++)
                now[i * s_farW + j] = Get_dung_bg2((s_farWin + i * 64 + j) & 0xfff);
        for (int i = 0; i < s_farH; i++)
            for (int j = 0; j < s_farW; j++)
                Set_dung_bg2((s_farWin + i * 64 + j) & 0xfff, s_farSaved[i * s_farW + j]);
        // What the code queued for the VRAM was for the wrapped positions: dropped.
        vram_upload_offset = (ushort)s_farVram;
        Set_vram_upload_data(s_farVram >> 1, 0xffff);
        num_memorized_tiles = (ushort)s_farMem;
        for (int i = 0; i < s_farH; i++)
            for (int j = 0; j < s_farW; j++)
            {
                int r = s_farRow + i, c = s_farCol + j;
                if (r >= g.H * 32 || c >= g.W * 32)
                    continue;
                ushort v = now[i * s_farW + j];
                if (!InWindow(r, c))
                {
                    s_full[r * g.Stride + c] = v;
                    continue;
                }
                // A tile of the block that is inside the window (the block straddles its edge): changed there as the
                // game changes a tile (dung_bg2, memorized, drawn).
                ushort wp = (ushort)(((r - g.ORow) * 64 + (c - g.OCol)) * 2);
                if (Get_dung_bg2(wp >> 1) == v)
                    continue;
                Set_dung_bg2(wp >> 1, v);
                Overworld.Overworld_Memorize_Map16_Change(wp, v);
                Overworld.Overworld_DrawMap16(wp, v);
            }
        s_farWin = -1;
    }

    private static bool InWindow(int row, int col)
    {
        var g = s_buf;
        int wr = row - g.ORow, wc = col - g.OCol;
        return (uint)wr < (uint)(g.H == 1 ? 32 : 64) && (uint)wc < (uint)(g.W == 1 ? 32 : 64);
    }

    /// <summary>The map16 at world pixel (wx, wy) when it is in such an area's decoded map (window or whole grid).</summary>
    public static bool TryReadWorld(int wx, int wy, out ushort m16)
    {
        m16 = 0;
        if (!BufExt)
            return false;
        var g = s_buf;
        int col = (wx - g.X) >> 4, row = (wy - g.Y) >> 4;
        if (wx < g.X || wy < g.Y || col >= g.W * 32 || row >= g.H * 32)
            return false;
        m16 = GetTile(col, row);
        return true;
    }

    /// <summary>Size of the decoded area in 16-pixel tiles (0 when it is not one of these).</summary>
    public static int TilesWide => BufExt ? s_buf.W * 32 : 0;
    public static int TilesHigh => BufExt ? s_buf.H * 32 : 0;

    /// <summary>The map16 at tile (x, y) of the decoded area as the game sees it (the window, else the whole grid).</summary>
    public static ushort GetTile(int x, int y)
    {
        var g = s_buf;
        int wr = y - g.ORow, wc = x - g.OCol;
        if ((uint)wr < 64 && (uint)wc < 64)
            return Get_dung_bg2(wr * 64 + wc);
        return s_full[y * g.Stride + x];
    }

    /// <summary>A mod's tile put into the whole grid while it is decoded (before the window is copied).</summary>
    public static void SetDecodedTile(int x, int y, ushort tile)
    {
        var g = s_buf;
        if ((uint)x < (uint)(g.W * 32) && (uint)y < (uint)(g.H * 32))
            s_full[y * g.Stride + x] = tile;
    }

    /// <summary>
    /// Doors and holes of such an area are kept per cell (key = cell + world * 0x100, place inside the cell): the
    /// key of the cell under window position <paramref name="pos"/>, and that position made cell-relative.
    /// </summary>
    public static int DoorKey(int areaKey, ref ushort pos)
    {
        if (!BufExt)
            return areaKey;
        var g = s_buf;
        int row = (pos >> 7 & 63) + g.ORow, col = ((pos & 0x7f) >> 1) + g.OCol;
        pos = (ushort)((row & 31) << 7 | (col & 31) << 1);
        return areaKey + (row >> 5) * 8 + (col >> 5);   // areaKey = head + world * 0x100
    }

    /// <summary>The 16-pixel tile of the area (from its top left) at a map16 position of the game's grid (its window's
    /// in an area larger than 2 x 2 cells).</summary>
    public static (int X, int Y) AreaTile(ushort pos)
    {
        int row = pos >> 7 & 63, col = (pos & 0x7f) >> 1;
        return BufExt ? (col + s_buf.OCol, row + s_buf.ORow) : (col, row);
    }

    // ---- Sprites placed in a mod's area ----
    // The game keeps where an area's sprites stand in sprite_where_in_overworld (a byte per 16-pixel tile of 1024 x
    // 1024 pixels at most) and which are loaded in overworld_sprite_was_loaded (a bit per tile), both in WRAM, with
    // a sprite's place in its sprite_N_word. An area of a mod's world can be 4096 pixels across: its placed sprites
    // are kept here (by tile: s_sprAt, the first one's index + 1, s_sprNext the others on that tile), with a loaded
    // flag each, and sprite_N_word / overlord_offset_sprite_pos hold the index. The sprites a mod spawns in its world
    // (any area size) are added here too (Register): the game then removes them far out of the view and loads them
    // again at their place when Link comes near, as its own areas' sprites. In an area of 2 x 2 cells at most the
    // placed ones are the game's (sprite_where_in_overworld) and the index of the registered ones has bit 15 set.

    public const int RegisteredBit = 0x8000;

    private static bool s_sprOn;                     // a mod's world area: the table is the area's
    private static bool s_sprExt;                    // and the placed sprites are here too (larger than 2 x 2)
    private static int s_sprW, s_sprH;               // the area's size in 16-pixel tiles
    private static int s_sprN;
    private static byte[] s_sprType = new byte[16];  // types + 1 (the game's sprite_where_in_overworld values; 0: none)
    private static int[] s_sprX = new int[16], s_sprY = new int[16];   // place in pixels from the area's top left
    private static string[] s_sprMod = new string[16];   // a mod's sprite type (its full id), null: the game's type
    private static bool[] s_sprLoaded = new bool[16];
    private static int[] s_sprNext = new int[16];
    private static int[] s_sprAt = Array.Empty<int>();

    /// <summary>The area the game is in is larger than 2 x 2 cells: its placed sprites are kept here (not in sprite_where_in_overworld).</summary>
    public static bool SpritesExt => s_sprExt && s_sprOn && InModWorld;

    /// <summary>The area the game is in is a mod's world's: this table is its (registered sprites, and the placed ones when SpritesExt).</summary>
    public static bool SpritesOn => s_sprOn && InModWorld;

    /// <summary>Sprite_ResetAll_noDisable's clearing of the tables: none kept.</summary>
    public static void ResetSprites()
    {
        s_sprOn = s_sprExt = false;
        s_sprN = 0;
    }

    /// <summary>
    /// Overworld_LoadSprites for a mod's world's area of <paramref name="w"/> x <paramref name="h"/> cells: none loaded;
    /// <paramref name="list"/> (tiles from its top left, the game's type values) kept here when the area is larger than
    /// 2 x 2 (else the game's table has them and null is passed).
    /// </summary>
    public static void LoadSprites(System.Collections.Generic.IReadOnlyList<(int X, int Y, byte Type)> list, int w, int h)
    {
        s_sprOn = true;
        s_sprExt = list != null;
        s_sprW = w * 32;
        s_sprH = h * 32;
        s_sprN = 0;
        if (s_sprAt.Length != s_sprW * s_sprH)
            s_sprAt = new int[s_sprW * s_sprH];
        else
            Array.Clear(s_sprAt);
        if (list == null)
            return;
        foreach (var (x, y, t) in list)
        {
            if (t == 0xf4)
                continue;   // the game's 0xF4 is no sprite (Overworld_LoadSprites counts it in byte_7E0FFD)
            Add(x * 16, y * 16, (byte)(t + 1), null);
        }
    }

    private static int Add(int px, int py, byte type, string modType)
    {
        int tx = px >> 4, ty = py >> 4;
        if ((uint)tx >= (uint)s_sprW || (uint)ty >= (uint)s_sprH || s_sprN >= RegisteredBit - 1)
            return -1;
        if (s_sprN == s_sprType.Length)
        {
            int n = s_sprN * 2;
            Array.Resize(ref s_sprType, n); Array.Resize(ref s_sprX, n); Array.Resize(ref s_sprY, n);
            Array.Resize(ref s_sprMod, n); Array.Resize(ref s_sprLoaded, n); Array.Resize(ref s_sprNext, n);
        }
        int i = s_sprN++;
        s_sprType[i] = type;
        s_sprX[i] = px;
        s_sprY[i] = py;
        s_sprMod[i] = modType;
        s_sprLoaded[i] = false;
        // Kept in the order they were added on a tile (the first one loads first).
        int k = ty * s_sprW + tx;
        s_sprNext[i] = -1;
        if (s_sprAt[k] == 0)
            s_sprAt[k] = i + 1;
        else
        {
            int j = s_sprAt[k] - 1;
            while (s_sprNext[j] >= 0)
                j = s_sprNext[j];
            s_sprNext[j] = i;
        }
        return i;
    }

    /// <summary>
    /// A sprite a mod spawned at world pixel (x, y) in its world's area (a game type, or a mod's type
    /// <paramref name="modType"/>): kept at that place, loaded now. The value for its sprite_N_word, or 0xFFFF
    /// (outside the area: a sprite of nowhere, as before).
    /// </summary>
    public static ushort Register(int x, int y, int gameType, string modType)
    {
        if (!SpritesOn)
            return 0xffff;
        int i = Add(x - Ram.sprcoll_x_base, y - Ram.sprcoll_y_base, (byte)(gameType + 1), modType);
        if (i < 0)
            return 0xffff;
        s_sprLoaded[i] = true;
        return (ushort)(s_sprExt ? i : i | RegisteredBit);
    }

    /// <summary>The first sprite kept at tile (tx, ty) of the area (from sprcoll_x_base / _y_base): its index, or -1.</summary>
    public static int SpriteAt(int tx, int ty)
    {
        if ((uint)tx >= (uint)s_sprW || (uint)ty >= (uint)s_sprH)
            return -1;
        return s_sprAt[ty * s_sprW + tx] - 1;
    }

    /// <summary>The next sprite kept on the same tile, or -1.</summary>
    public static int NextSprite(int i) => s_sprNext[i];

    public static byte SpriteType(int i) => s_sprType[i];
    public static string SpriteModType(int i) => s_sprMod[i];
    public static int SpriteX(int i) => s_sprX[i];
    public static int SpriteY(int i) => s_sprY[i];
    public static bool SpriteLoaded(int i) => s_sprLoaded[i];
    public static void SetSpriteLoaded(int i) => s_sprLoaded[i] = true;

    /// <summary>The value of sprite_N_word for the sprite kept at index i.</summary>
    public static ushort SpriteBlk(int i) => (ushort)(s_sprExt ? i : i | RegisteredBit);

    /// <summary>sprite_N_word / overlord_offset_sprite_pos <paramref name="blk"/> is one of this table's (not the game's table).</summary>
    public static bool IsKept(ushort blk) => blk != 0xffff && SpritesOn && (s_sprExt || (blk & RegisteredBit) != 0);

    /// <summary>A sprite (or overlord) kept here left (removed out of range): it loads again when Link comes back.</summary>
    public static void UnloadSprite(ushort blk)
    {
        int i = s_sprExt ? blk : blk & ~RegisteredBit;
        if (i < s_sprN)
            s_sprLoaded[i] = false;
    }

    /// <summary>Where the sprite of list index <paramref name="blk"/> (sprite_N_word) starts from, in the world's pixels: kept here or in the game's own list.</summary>
    public static (int X, int Y) StartOf(ushort blk)
    {
        int x = Ram.sprcoll_x_base, y = Ram.sprcoll_y_base;
        if (!IsKept(blk))
            return (x + ((blk >> 8 & 3) << 8 | (blk & 15) << 4), y + (blk >> 10 << 8 | blk & 0xf0));
        int i = s_sprExt ? blk : blk & ~RegisteredBit;
        return i < s_sprN ? (x + s_sprX[i], y + s_sprY[i]) : (x, y);
    }

    // ---- Save states (Modding/ModStates.cs) ----
    // Layout: 12 ints (the game's and the decoded area's geometry; the first one's bit 1 marks a layout with the
    // sprites, its bit 2 this one), the whole grid (its length, then its words), then the sprites: kept, here too,
    // width and height in tiles, count, then each one's type, place, mod type, loaded flag. States of the first
    // layout end with the grid; the second had another sprites' block (it loads without its sprites' table).

    /// <summary>The state kept outside WRAM (null when Link is not in a mod's world's area of these).</summary>
    public static byte[] SaveState()
    {
        if (!s_buf.Ext && !s_game.Ext && !s_sprOn)
            return null;
        var ms = new System.IO.MemoryStream();
        var bw = new System.IO.BinaryWriter(ms);
        bool first = true;
        foreach (var g in new[] { s_game, s_buf })
        {
            bw.Write((g.Ext ? 1 : 0) | (first ? 6 : 0));
            bw.Write(g.Head); bw.Write(g.W); bw.Write(g.H); bw.Write(g.ORow); bw.Write(g.OCol);
            first = false;
        }
        bw.Write(s_full.Length);
        foreach (var v in s_full)
            bw.Write(v);
        bw.Write(s_sprOn);
        bw.Write(s_sprExt);
        bw.Write(s_sprW);
        bw.Write(s_sprH);
        bw.Write(s_sprN);
        for (int i = 0; i < s_sprN; i++)
        {
            bw.Write(s_sprType[i]);
            bw.Write(s_sprX[i]);
            bw.Write(s_sprY[i]);
            bw.Write(s_sprMod[i] ?? "");
            bw.Write(s_sprLoaded[i]);
        }
        bw.Flush();
        return ms.ToArray();
    }

    public static void LoadState(byte[] a)
    {
        s_pending = null;
        s_farWin = -1;
        ResetSprites();
        if (a == null || a.Length < 48)
        {
            s_game.Ext = s_buf.Ext = false;
            return;
        }
        var br = new System.IO.BinaryReader(new System.IO.MemoryStream(a));
        int layout = 1;
        Geometry Read()
        {
            int e = br.ReadInt32();
            if ((e & 4) != 0) layout = 3;
            else if ((e & 2) != 0 && layout < 2) layout = 2;
            return new Geometry { Ext = (e & 1) != 0, Head = br.ReadInt32(), W = br.ReadInt32(), H = br.ReadInt32(), ORow = br.ReadInt32(), OCol = br.ReadInt32() };
        }
        s_game = Read();
        s_buf = Read();
        int n = layout >= 2 ? br.ReadInt32() : (a.Length - 48) / 2;
        s_full = new ushort[n];
        for (int i = 0; i < n; i++)
            s_full[i] = br.ReadUInt16();
        if (layout < 3)
            return;
        bool on = br.ReadBoolean(), ext = br.ReadBoolean();
        int w = br.ReadInt32(), h = br.ReadInt32(), ns = br.ReadInt32();
        if (!on)
            return;
        LoadSprites(null, w / 32, h / 32);
        for (int i = 0; i < ns; i++)
        {
            byte t = br.ReadByte();
            int x = br.ReadInt32(), y = br.ReadInt32();
            string m = br.ReadString();
            bool loaded = br.ReadBoolean();
            int j = Add(x, y, t, m.Length == 0 ? null : m);
            if (j >= 0)
                s_sprLoaded[j] = loaded;
        }
        s_sprExt = ext;
    }
}
