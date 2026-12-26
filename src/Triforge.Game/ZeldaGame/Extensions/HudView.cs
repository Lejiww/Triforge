using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Triforge.Snes;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: the HUD's pieces shown elsewhere in the picture (spread over a wide one, where the player put them:
/// <see cref="IHostServices.HudShift"/>). Only the picture: the game lays its HUD out as always, its tiles are there in
/// the video memory; while a picture is drawn those of a moved piece are left out of BG3, and the PPU draws the piece at
/// its place over the finished lines (<see cref="Ppu.hudPieces"/>), past the 256 pixels BG3 stops at too. With no piece
/// moved nothing here runs.
/// </summary>
public static class HudView
{
    /// <summary>The HUD's tiles: 165, 32 a row (hud_tile_indices_buffer).</summary>
    internal const int Size = 165;
    private const int kColumns = 32, kMap = 0x6040, kTopRow = 2;   // (its place in the video memory: BG3's third row)
    private const ushort kBlank = 0x207f;
    private const int kPieces = 8;

    /// <summary>The player moves the pieces: each is drawn, those the game shows only at times too.</summary>
    public static bool Editing { get; set; }

    private static readonly ushort[] s_shown = new ushort[Size];   // the HUD's tiles last sent to the video memory
    private static bool s_sent;
    private static readonly List<(int At, ushort Tile)> s_left = new();
    private static readonly Ppu.ExtImage[] s_images = new Ppu.ExtImage[kPieces];

    // the HUD's own graphics and colors, for a screen where the game has none loaded
    private static ushort[] s_ownTiles, s_ownGraphics, s_ownColors;

    /// <summary>The HUD of <see cref="Hud.SampleTiles"/> is shown: the game has none on this screen.</summary>
    internal static bool Sample { get; private set; }

    private static (int Dx, int Dy, bool Hidden) Moved(HudPiece piece) => Sample ? default : GameHost.Menus.HudPieceMoved(piece);

    /// <summary>A piece's box in the picture where the game puts it, in pixels of the HUD layer (as <see cref="Ppu.hudObjs"/>).</summary>
    public static (int X, int Y, int W, int H) Box(HudPiece piece)
    {
        var (x, y, w, h) = Hud.PieceTiles(piece);
        var (dx, dy, hidden) = Moved(piece);
        return hidden ? default : ((x + dx) * 8, (y + dy + kTopRow) * 8 - 1, w * 8, h * 8);
    }

    /// <summary>The HUD's tiles went to the video memory (NMI).</summary>
    internal static void Sent(ReadOnlySpan<ushort> tiles)
    {
        tiles[..Size].CopyTo(s_shown);
        s_sent = true;
    }

    // The video memory holds the HUD there (a map, the title and the file select have something else in its place).
    private static bool HudIsThere(Ppu ppu)
    {
        var now = ppu.vram.AsSpan(kMap, Size);
        if (s_sent && now.SequenceEqual(s_shown))
            return true;
        // a state loaded brought its own: as the game's buffer says
        var tiles = new ushort[Size];
        for (int i = 0; i < Size; i++)
            tiles[i] = Get_hud_tile_indices_buffer(i);
        if (GameHost.Menus.LaysOutHud)
            GameHost.Menus.LayoutHud(tiles);
        if (main_module_index < 6 || !now.SequenceEqual(tiles))
            return false;
        Sent(tiles);
        return true;
    }

    /// <summary>A picture begins: the moved pieces out of BG3, given to the PPU for their places.</summary>
    internal static void BeginDrawing(Ppu ppu)
    {
        ppu.hudPieces.Clear();
        ppu.hudKept = null;
        ppu.hudAlways = Sample = false;
        bool away = !Editing && GameHost.Services.HudAway;
        if (!GameHost.PortAdditions || !Editing && !away && !GameHost.Services.HudMoved)
            return;
        bool there = HudIsThere(ppu);
        if (!there && !Editing)
            return;
        Sample = !there;               // (a screen of the game that shows no HUD)
        ppu.hudAlways = Editing;       // (whatever the picture does as the player moves them: fading, black, closing on Link)

        var shift = new (int X, int Y)[kPieces];
        for (int i = 0; i < kPieces; i++)
            shift[i] = GameHost.Services.HudShift((HudPiece)i);
        // The box of Y has no left side of its own: it is the magic meter's right one. Apart, each gets the whole.
        var magic = Moved(HudPiece.Magic);
        bool joined = magic == Moved(HudPiece.ItemBox) && !magic.Hidden;
        bool apart = joined && shift[0] != shift[1];

        if (there)
            LeavePicturesToPieces(ppu);
        if (away)
        {
            for (int at = kMap; at < kMap + Size; at++)
                if ((ppu.vram[at] & 0x3ff) != 0x7f)
                {
                    s_left.Add((at, ppu.vram[at]));
                    ppu.vram[at] = kBlank;
                }
            return;
        }
        var tiles = there ? ppu.vram.AsSpan(kMap, Size).ToArray() : s_ownTiles ??= Hud.SampleTiles();
        if (!there)
            LoadOwn();
        for (int i = 0; i < kPieces; i++)
            if (Editing || shift[i] != (0, 0) || apart && i < 2)
                Piece(ppu, tiles, (HudPiece)i, shift[i], apart, there);
        if (there)   // (once they are all read: two pieces may share a tile)
            foreach (var (at, _) in s_left)
                ppu.vram[at] = kBlank;
    }

    /// <summary>The picture is drawn: the video memory as the game has it.</summary>
    internal static void EndDrawing(Ppu ppu)
    {
        foreach (var (at, tile) in s_left)
            ppu.vram[at] = tile;
        s_left.Clear();
    }

    private static void Piece(Ppu ppu, ushort[] tiles, HudPiece piece, (int X, int Y) shift, bool apart, bool there)
    {
        var (x0, y0, w, h) = Hud.PieceTiles(piece);
        var (dx, dy, hidden) = Moved(piece);
        if (hidden)
            return;
        (x0, y0) = (x0 + dx, y0 + dy);
        int side = apart && piece == HudPiece.ItemBox ? 1 : 0;   // (a column more on its left)
        int wide = (w + side) * 8, high = h * 8;
        ref var image = ref s_images[(int)piece];
        if (image == null || image.Width != wide || image.Height != high)
            image = new Ppu.ExtImage(wide, high, new ushort[wide * high]);
        Array.Clear(image.Pixels);
        ushort At(int x, int y) => (uint)(x0 + x) < kColumns && y0 + y >= 0 && (y0 + y) * kColumns + x0 + x is >= 0 and < Size and var at ? tiles[at] : kBlank;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                ushort tile = At(x, y);
                if (there && (tile & 0x3ff) != 0x7f && (uint)(x0 + x) < kColumns)
                    s_left.Add((kMap + (y0 + y) * kColumns + x0 + x, tile));
                if (Editing)
                    tile = Hud.SampleTile(piece, x, y, tile);
                if (apart && piece == HudPiece.Magic && x == w - 1)
                    tile = (ushort)(At(0, y) ^ 0x4000);
                Tile(ppu, image, (x + side) * 8, y * 8, tile, there);
            }
            if (side != 0)
                Tile(ppu, image, 0, y * 8, (ushort)(At(w - 1, y) ^ 0x4000), there);
        }
        int px = (x0 - side) * 8 + shift.X, py = (y0 + kTopRow) * 8 - 1 + shift.Y;
        if (!Editing && Covered(ppu, px, py, wide, high))
            return;
        ppu.hudPieces.Add(new Ppu.ExtObj { Image = image, Width = wide, Height = high, X = px, Y = py });
    }

    // The game writes there on the same layer now (a message's box): the piece waits until it is gone.
    private static bool Covered(Ppu ppu, int x, int y, int w, int h)
    {
        for (int r = Math.Max(0, y + 1 >> 3); r <= y + h >> 3 && r < 32; r++)
            for (int c = Math.Max(0, x >> 3); c <= x + w - 1 >> 3 && c < kColumns; c++)
            {
                int at = r * kColumns + c, own = at - kTopRow * kColumns;
                if (own is >= 0 and < Size)
                    continue;
                if (Drawn(ppu, ppu.vram[0x6000 + at]))
                    return true;
            }
        return false;
    }

    private static bool Drawn(Ppu ppu, ushort tile)
    {
        if ((tile & 0x3ff) is 0x7f or 0x17f)
            return false;
        int adr = ppu.bgLayer[2].tileAdr + (tile & 0x3ff) * 8;
        for (int i = 0; i < 8; i++)
            if (ppu.vram[adr + i & 0x7fff] != 0)
                return true;
        return false;
    }

    // A mods' picture on the HUD (Ppu.hudObjs) goes with the piece it is on, or with what it is a part of.
    private static void LeavePicturesToPieces(Ppu ppu)
    {
        if (ppu.hudObjs.Count == 0)
            return;
        var kept = new List<Ppu.ExtObj>(ppu.hudObjs.Count);
        foreach (var o in CollectionsMarshal.AsSpan(ppu.hudObjs))
        {
            var (dx, dy) = GameHost.Services.HudPictureShift(o.X, o.Y, o.Width, o.Height, o.Of);
            if (dx == 0 && dy == 0 && !Editing)
            {
                kept.Add(o);
                continue;
            }
            var moved = o;
            (moved.X, moved.Y) = (o.X + dx, o.Y + dy);
            if (Editing || !Covered(ppu, moved.X, moved.Y, moved.Width, moved.Height))
                ppu.hudPieces.Add(moved);
        }
        ppu.hudKept = kept;
    }

    private static void Tile(Ppu ppu, Ppu.ExtImage image, int x, int y, ushort tile, bool there) =>
        Tile(there ? ppu : null, image, x, y, tile, s_ownGraphics, s_ownColors);

    // With the video memory of `now`, or (null) those graphics and colors.
    private static void Tile(Ppu now, Ppu.ExtImage image, int x, int y, ushort tile, ushort[] graphics, ushort[] colors)
    {
        int number = tile & 0x3ff, palette = tile >> 10 & 7;
        if (number == 0x7f)
            return;
        for (int r = 0; r < 8; r++)
        {
            int row = (tile & 0x8000) != 0 ? 7 - r : r;
            int bits = now != null ? (int)now.Row2bpp(now.bgLayer[2].tileAdr + number * 8 + row) : graphics[number * 8 + row & graphics.Length - 1];
            if (bits == 0)
                continue;
            for (int c = 0; c < 8; c++)
            {
                int b = (tile & 0x4000) != 0 ? c : 7 - c;
                int v = bits >> b & 1 | (bits >> 8 + b & 1) << 1;
                if (v != 0)
                    image.Pixels[(y + r) * image.Width + x + c] = (ushort)((now?.cgram ?? colors)[palette * 4 + v] | 0x8000);
            }
        }
    }

    private static readonly ushort[] s_seenGraphics = new ushort[0x1000], s_seenColors = new ushort[32];
    private static bool s_seen;

    /// <summary>
    /// A picture of tiles of the HUD's layer (the panel's item menu), in <paramref name="image"/>: with the graphics
    /// and the colors the HUD had when it was last on the screen (a map, the title put others in their place), before that the
    /// game data's.
    /// </summary>
    internal static void Paint(Ppu.ExtImage image, ushort[] tiles, int columns, int left, int top)
    {
        Array.Clear(image.Pixels);
        for (int y = 0; y < image.Height / 8; y++)
            for (int x = 0; x < image.Width / 8; x++)
                Tile(null, image, x * 8, y * 8, tiles[(top + y) * columns + left + x], s_seen ? s_seenGraphics : s_ownGraphics, s_seen ? s_seenColors : s_ownColors);
    }

    /// <summary>The HUD's own graphics and colors are in the video memory (the maps put theirs in their place).</summary>
    internal static bool HasOwnGraphics(Ppu ppu)
    {
        const int kMessaging = 0x0e, kDungeonMap = 3, kWorldMap = 7, kFluteMap = 0x0a;
        return !(main_module_index == kMessaging && submodule_index is (kDungeonMap or kWorldMap or kFluteMap)) && HudIsThere(ppu);
    }

    /// <summary>What <see cref="Paint"/> draws with, up to date; a number that changes when it does.</summary>
    internal static int Graphics(Ppu ppu)
    {
        int from = ppu.bgLayer[2].tileAdr;
        if (HasOwnGraphics(ppu) && from + s_seenGraphics.Length <= ppu.vram.Length)
        {
            Span<ushort> graphics = ppu.vram.AsSpan(from, s_seenGraphics.Length), colors = ppu.cgram.AsSpan(0, s_seenColors.Length);
            if (!s_seen || !graphics.SequenceEqual(s_seenGraphics) || !colors.SequenceEqual(s_seenColors))
            {
                graphics.CopyTo(s_seenGraphics);
                colors.CopyTo(s_seenColors);
                s_seen = true;
                s_version++;
            }
        }
        if (!s_seen)
            LoadOwn();
        return s_version;
    }
    private static int s_version;

    // The two sheets of the HUD's tiles and its palettes, from the game's data.
    private static void LoadOwn()
    {
        if (s_ownGraphics != null)
            return;
        s_ownGraphics = LoadGfx.HudGraphics();
        s_ownColors = LoadGfx.HudColors();
    }
}
