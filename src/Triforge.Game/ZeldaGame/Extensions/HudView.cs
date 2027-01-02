using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Triforge.Snes;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: the HUD's pieces shown elsewhere in the picture (spread over a wide one, where the player put them) or at another
/// size (<see cref="IHostServices.HudPlace"/>), and the counters with larger numbers (<see cref="HudDigits"/>), the hearts in
/// another color (<see cref="HeartColors"/>). Only the picture: the game lays its HUD out as always, its tiles are there in
/// the video memory; while a picture is drawn those of a moved piece are left out of BG3, and the PPU draws the piece at
/// its place over the finished lines (<see cref="Ppu.hudPieces"/>), past the 256 pixels BG3 stops at too. At another size
/// all of them are, for the program to draw over the picture (<see cref="HudSheet"/>). With no piece moved, at the game's
/// size, nothing here runs.
/// </summary>
public static class HudView
{
    /// <summary>The HUD's tiles: 165, 32 a row (hud_tile_indices_buffer); a version's own display has more.</summary>
    internal static int Size => Hud.StatusDisplayTiles;
    private const int kTopRows = 5 * kColumns;
    private const int kColumns = 32, kMap = 0x6040, kTopRow = 2;   // (its place in the video memory: BG3's third row)
    private const ushort kBlank = 0x207f;
    private const int kPieces = 9;

    /// <summary>The player moves the pieces: each is drawn, those the game shows only at times too.</summary>
    public static bool Editing { get; set; }

    private static readonly ushort[] s_shown = new ushort[Hud.kStatusTilesMost];   // the HUD's tiles last sent to the video memory
    private static bool s_sent;
    private static readonly List<(int At, ushort Tile)> s_left = new();
    private static readonly Ppu.ExtImage[] s_images = new Ppu.ExtImage[kPieces * Partners.Most];
    private static readonly HudSheet s_sheet = new();
    private static Ppu.ExtImage s_rest;   // the tiles that are in no piece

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
        if (piece == HudPiece.Magic && BarLies)
            (w, h) = (h + (HasLessMagicSign ? kSign : 0), w);
        return hidden || w == 0 ? default : ((x + dx) * 8, (y + dy + kTopRow) * 8 - 1, w * 8, h * 8);
    }

    // ---------------------------------------------------------------- the magic's bar on its side

    private const int kSign = 2;   // the sign of the magic used by half or by a quarter, that the game puts at the bar's top: beside it
    private static readonly Ppu.ExtImage[] s_lying = new Ppu.ExtImage[Partners.Most];

    /// <summary>The bar of the magic lies under the hearts (<see cref="IHostServices.HudBarLies"/>).</summary>
    internal static bool BarLies => GameHost.PortAdditions && !Hud.StatusIsHigh && GameHost.Services.HudBarLies;

    private static bool HasLessMagicSign => !Sample && link_magic_consumption >= 1;

    // The bar as it stands, turned: its foot at the left, what is left of the magic from there.
    private static Ppu.ExtImage Lying(Ppu.ExtImage standing, int sign, int player)
    {
        int wide = standing.Height + sign, high = standing.Width;
        ref var lying = ref s_lying[player];
        if (lying == null || lying.Width != wide)
            lying = new Ppu.ExtImage(wide, high, new ushort[wide * high]);
        Array.Clear(lying.Pixels);
        for (int y = 0; y < standing.Height; y++)
            for (int x = 0; x < standing.Width; x++)
                lying.Pixels[x * wide + standing.Height - 1 - y] = standing.Pixels[y * standing.Width + x];
        return lying;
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
        if (s_sent && now.SequenceEqual(s_shown.AsSpan(0, Size)))
            return true;
        if (main_module_index < 6)
            return false;
        // a state loaded brought its own: as the game's buffer says
        var tiles = new ushort[Size];
        for (int i = 0; i < Size; i++)
            tiles[i] = Get_hud_tile_indices_buffer(i);
        if (GameHost.Menus.LaysOutHud)
            GameHost.Menus.LayoutHud(tiles);
        if (!now.SequenceEqual(tiles))
        {
            // (a display as high as the picture: a message's box may be on its lower rows, those above are as they were)
            if (Size <= kTopRows + kColumns)
                return false;
            if (s_sent && now[..kTopRows].SequenceEqual(s_shown.AsSpan(0, kTopRows)))
                return true;
            if (!now[..kTopRows].SequenceEqual(tiles.AsSpan(0, kTopRows)))
                return false;
        }
        Sent(tiles);
        return true;
    }

    /// <summary>A picture begins: the moved pieces out of BG3, given to the PPU for their places.</summary>
    internal static void BeginDrawing(Ppu ppu)
    {
        ppu.hudPieces.Clear();
        GearPicture.OnMenu(ppu);
        ppu.hudKept = null;
        ppu.hudSheet = null;
        ppu.hudAlways = Sample = false;
        int whose = Partners.OfHud;
        if (whose != Partners.Here && HudIsThere(ppu))
        {
            // (several players: his own hearts and item in his view)
            s_firsts = (ppu.vram.AsSpan(kMap, Size).ToArray(), s_shown.AsSpan(0, Size).ToArray());
            var his = Partners.Bar(whose);
            for (int i = 0; i < Size; i++)
                if (ppu.vram[kMap + i] == s_shown[i])
                    ppu.vram[kMap + i] = his[i];
            Sent(his);
        }
        HeartColors.BeginDrawing(ppu);
        bool away = !Editing && GameHost.Services.HudAway, colored = HeartColors.Chosen >= 0;
        if (!GameHost.PortAdditions || !Editing && !away && !colored && !GameHost.Services.HudMoved)
        {
            if (GameHost.PortAdditions && ExtStats.On && HudIsThere(ppu))
                MoreHearts(ppu, whose, HudSpot.Usual);
            return;
        }
        bool there = HudIsThere(ppu);
        if (!there && !Editing)
            return;
        Sample = !there;               // (a screen of the game that shows no HUD)
        ppu.hudAlways = Editing;       // (whatever the picture does as the player moves them: fading, black, closing on Link)

        var spot = new HudSpot[kPieces];
        for (int i = 0; i < kPieces; i++)
            spot[i] = GameHost.Services.HudPlace((HudPiece)i);
        if (Partners.Together && !Editing && !Partners.HasCorner(0))
            foreach (var piece in s_ofEach)
                spot[(int)piece] = HudSpot.None;   // (taken from the game's places all the same: the corner is empty)
        // The box of Y has no left side of its own: it is the magic meter's right one. Apart, each gets the whole.
        var magic = Moved(HudPiece.Magic);
        bool joined = !Hud.StatusIsHigh && magic == Moved(HudPiece.ItemBox) && !magic.Hidden;
        bool apart = joined && spot[0] != spot[1];

        if (there)
            LeavePicturesToPieces(ppu);
        if (away)
        {
            for (int at = kMap; at < kMap + Size; at++)
                if ((ppu.vram[at] & 0x3ff) != 0x7f && !WrittenOver(ppu, at - kMap))
                {
                    s_left.Add((at, ppu.vram[at]));
                    ppu.vram[at] = kBlank;
                }
            FinishSheet(ppu);
            return;
        }
        var tiles = there ? (Hud.StatusIsHigh ? s_shown : ppu.vram.AsSpan(kMap, Size)).ToArray() : s_ownTiles ??= Hud.SampleTiles();
        if (!there)
            LoadOwn();
        bool lies = BarLies;
        if (Partners.Together)
            Fade();
        for (int i = 0; i < kPieces; i++)
            if (Editing || lies || spot[i] != HudSpot.Usual || apart && i < 2 || Large((HudPiece)i) || colored && i == (int)HudPiece.Life)
                Piece(ppu, tiles, (HudPiece)i, spot[i], apart, there);
        if (there)
            MoreHearts(ppu, whose, spot[(int)HudPiece.Life]);
        for (int p = 1; there && Partners.Together && p < Partners.Count; p++)
        {
            if (!Partners.HasCorner(p))
                continue;
            if (GameHost.Services.HudPlaceOf(p, HudPiece.Life) is var life && life != HudSpot.None)
                MoreHearts(ppu, p, life);
            var his = Partners.Bar(p);   // (several players in one picture: each one's own, in his corner)
            foreach (var piece in s_ofEach)
                if (GameHost.Services.HudPlaceOf(p, piece) is var at && at != HudSpot.None)
                    Piece(ppu, his, piece, at, true, true, p);
        }
        if (there && GameHost.Services.HudSize != 1)
            Rest(ppu, tiles);
        if (there)   // (once they are all read: two pieces may share a tile)
            foreach (var (at, _) in s_left)
                ppu.vram[at] = kBlank;
        FinishSheet(ppu);
    }

    // The HUD at another size: its cells put together, unless the layer does not show now.
    private static void FinishSheet(Ppu ppu)
    {
        if (ppu.hudSheet is not { } sheet)
            return;
        if (!ppu.HudLayer(out sheet.SlidX, out sheet.SlidY, out int squares))
        {
            ppu.hudSheet = null;
            return;
        }
        sheet.Light = ppu.hudAlways ? 1 : ppu.brightness / 15f;
        sheet.Compose(squares);
        foreach (var cell in sheet.Cells)
            ppu.hudPieces.Add(HudSheet.Coarse(cell));
    }

    /// <summary>The picture is drawn: the video memory as the game has it.</summary>
    internal static void EndDrawing(Ppu ppu)
    {
        HeartColors.EndDrawing(ppu);
        foreach (var (at, tile) in s_left)
            ppu.vram[at] = tile;
        s_left.Clear();
        if (s_firsts is { } firsts)
        {
            firsts.Map.CopyTo(ppu.vram.AsSpan(kMap));
            Sent(firsts.Shown);
            s_firsts = null;
        }
    }
    private static (ushort[] Map, ushort[] Shown)? s_firsts;

    // (Parallel Worlds: its rupees and keys are that high already; the bombs and arrows are counted at the foot of the item's box)
    private static bool Large(HudPiece piece) => (piece is HudPiece.Rupees or HudPiece.Bombs or HudPiece.Arrows or HudPiece.Keys
        || piece == HudPiece.ItemBox && Hud.StatusIsHigh) && GameHost.Services.HudLargeNumbers;

    private static readonly HudPiece[] s_ofEach = { HudPiece.Magic, HudPiece.ItemBox, HudPiece.Life };

    // (player: whose of several in one picture; the first one's tiles are those in the video memory)
    private static void Piece(Ppu ppu, ushort[] tiles, HudPiece piece, HudSpot spot, bool apart, bool there, int player = 0)
    {
        var (x0, y0, w, h) = Hud.PieceTiles(piece);
        var (dx, dy, hidden) = Moved(piece);
        if (hidden || w == 0)
            return;
        (x0, y0) = (x0 + dx, y0 + dy);
        bool lies = BarLies;
        if (lies && there && player == 0 && piece == HudPiece.Life && y0 > 0)
            for (int at = (y0 - 1) * kColumns + x0; at < (y0 - 1) * kColumns + x0 + w; at++)   // (the word over them)
                if ((uint)at < Size && (tiles[at] & 0x3ff) != 0x7f)
                    s_left.Add((kMap + at, tiles[at]));
        bool sign = lies && piece == HudPiece.Magic && HasLessMagicSign;
        int side = apart && piece == HudPiece.ItemBox && !Hud.StatusIsHigh ? 1 : 0;   // (a column more on its left)
        int wide = (w + side) * 8, high = h * 8;
        ref var image = ref s_images[player * kPieces + (int)piece];
        if (image == null || image.Width != wide || image.Height != high)
            image = new Ppu.ExtImage(wide, high, new ushort[wide * high]);
        Array.Clear(image.Pixels);
        ushort At(int x, int y) => (uint)(x0 + x) < kColumns && y0 + y >= 0 && (y0 + y) * kColumns + x0 + x is >= 0 and var at && at < Size ? tiles[at] : kBlank;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                ushort tile = At(x, y);
                if (there && player == 0 && (tile & 0x3ff) != 0x7f && (uint)(x0 + x) < kColumns && !WrittenOver(ppu, (y0 + y) * kColumns + x0 + x))
                    s_left.Add((kMap + (y0 + y) * kColumns + x0 + x, tile));
                if (Editing)
                    tile = Hud.SampleTile(piece, x, y, tile);
                if (sign && y == 0)
                    tile = x switch { 0 => 0x2850, 1 => 0xa856, _ => 0x6850 };   // (the bar's top without the sign)
                else if (apart && piece == HudPiece.Magic && x == w - 1 && !Hud.StatusIsHigh)
                    tile = (ushort)(At(0, y) ^ 0x4000);
                if (HudDigits.Is(tile) && Large(piece))
                    HudDigits.Draw(image, (x + side) * 8, Hud.StatusIsHigh ? (y + 1) * 8 - HudDigits.Height : y * 8, tile, (there ? ppu.cgram : s_ownColors).AsSpan((tile >> 10 & 7) * 4 + 1, 3), Hud.StatusIsHigh);
                else
                    Tile(ppu, image, (x + side) * 8, y * 8, tile, there);
            }
            if (side != 0)
                Tile(ppu, image, 0, y * 8, (ushort)(At(w - 1, y) ^ 0x4000), there);
        }
        if (piece == HudPiece.ItemBox && there && GameHost.Services.HudColorOf(player) is var color and >= 0)
            PutFrame(image, color);
        var shown = image;
        if (lies && piece == HudPiece.Magic)
        {
            shown = Lying(image, sign ? kSign * 8 : 0, player);
            if (sign)
                HudDigits.DrawFraction(shown, high + 1, 7, link_magic_consumption >= 2, (there ? ppu.cgram : s_ownColors).AsSpan((At(0, 0) >> 10 & 7) * 4 + 1, 3));
        }
        Show(ppu, new Ppu.ExtObj { Image = shown, Width = shown.Width, Height = shown.Height, X = (x0 - side) * 8, Y = (y0 + kTopRow) * 8 - 1 }, spot, there ? CornerOf(player, piece) : -1);
    }

    // The hearts past the rows the game's tiles have room for (a mod lifted the limit), under the first ones; several players: each one's own.
    private static readonly Ppu.ExtImage[] s_more = new Ppu.ExtImage[Partners.Most];
    private static void MoreHearts(Ppu ppu, int player, HudSpot spot)
    {
        var (dx, dy, hidden) = Moved(HudPiece.Life);
        if (!ExtStats.On || hidden || Editing || !ExtZoom.ShowsWorld)
            return;
        int row = Hud.ExtHeartsPerRow, first = Hud.ExtHeartsShown, all = (ExtStats.MaxHealth + 7) / 8, rows = (all - first + row - 1) / row;
        if (all <= first)
            return;
        ref var image = ref s_more[player];
        if (image == null || image.Width != row * 8 || image.Height != rows * 8)
            image = new Ppu.ExtImage(row * 8, rows * 8, new ushort[row * 8 * rows * 8]);
        Array.Clear(image.Pixels);
        int filled = Partners.Health(player) + 3 & ~3;
        for (int i = first; i < all; i++)
            Tile(ppu, image, i % row * 8, (i - first) / row * 8, (ushort)(filled - i * 8 >= 5 ? 0x24A0 : filled - i * 8 > 0 ? 0x24A1 : 0x24A2), true);
        Show(ppu, new Ppu.ExtObj { Image = image, Width = image.Width, Height = image.Height, X = (Hud.ExtHeartsX + dx) * 8, Y = (Hud.ExtHeartsY + first / row + dy + kTopRow) * 8 - 1 },
             spot, CornerOf(player, HudPiece.Life));
    }

    // Several players in one picture: a player's part of the HUD lets those behind it be seen, all of it together, little by little.
    private static readonly byte[] s_faint = new byte[Partners.Most + 1];   // of 16; the last one: what belongs to all
    private static readonly bool[] s_behind = new bool[Partners.Most + 1];
    private const byte kFaintest = 10;

    private static int CornerOf(int player, HudPiece piece) => !Partners.Together || Editing ? -1 : Array.IndexOf(s_ofEach, piece) >= 0 ? player : Partners.Most;

    private static void Fade()
    {
        for (int i = 0; i < s_faint.Length; i++)
        {
            s_faint[i] = (byte)Math.Clamp(s_faint[i] + (s_behind[i] ? 2 : -1), 0, kFaintest);
            s_behind[i] = false;
        }
    }

    private static bool AnyoneAt(int x, int y, int w, int h)
    {
        if (!Partners.ShowsAll)
            return false;
        for (int i = 0; i < Partners.Count; i++)
            if (!Partners.IsDown(i) && Partners.InPicture(Partners.X(i), Partners.Y(i)) is var (left, top) && left < x + w && left + 16 > x && top < y + h && top + 24 > y)
                return true;
        return false;
    }

    // Several players in one picture: the item's box in its player's color, its gold as dark or as light as it was. (The frame is in the outer tiles.)
    private static void PutFrame(Ppu.ExtImage image, int color)
    {
        for (int y = 0; y < image.Height; y++)
            for (int x = 0; x < image.Width; x++)
            {
                ref ushort at = ref image.Pixels[y * image.Width + x];
                int r = at & 31, g = at >> 5 & 31, b = at >> 10 & 31;
                if (at == 0 || r <= b + 8 || y >= 8 && y < image.Height - 8 && x >= 8 && x < image.Width - 8)
                    continue;
                int Of(int part) => Math.Min(31, (color >> part & 31) * Math.Max(r, g) / 24);
                at = (ushort)(0x8000 | Of(0) | Of(5) << 5 | Of(10) << 10);
            }
    }

    // What a mod writes of its own among the HUD's tiles, in none of its pieces: at another size it goes with what is there.
    private static void Rest(Ppu ppu, ushort[] tiles)
    {
        bool begun = false;
        for (int at = 0; at < Size; at++)
        {
            if ((tiles[at] & 0x3ff) == 0x7f || Hud.StatusIsHigh && ((tiles[at] & 0x3ff) == 0 || WrittenOver(ppu, at)) || s_left.Exists(l => l.At == kMap + at))
                continue;
            s_rest ??= new Ppu.ExtImage(kColumns * 8, (Size + kColumns - 1) / kColumns * 8, new ushort[kColumns * 8 * ((Size + kColumns - 1) / kColumns * 8)]);
            if (!begun)
                Array.Clear(s_rest.Pixels);
            begun = true;
            int x = at % kColumns * 8, y = at / kColumns * 8;
            Tile(ppu, s_rest, x, y, tiles[at], there: true);
            s_left.Add((kMap + at, tiles[at]));
            int top = y + kTopRow * 8 - 1;
            Show(ppu, new Ppu.ExtObj { Image = s_rest, SrcX = x, SrcY = y, Width = 8, Height = 8, X = x, Y = top }, GameHost.Services.HudPicturePlace(x, top, 8, 8, null));
        }
    }

    // A piece or a mods' picture (its place the game's) at its spot: by the PPU, or at another size in the sheet.
    private static void Show(Ppu ppu, Ppu.ExtObj part, HudSpot spot, int corner = -1)
    {
        if (spot == HudSpot.None)
            return;
        var (x, y, w, h) = spot.Of(part.X, part.Y, part.Width, part.Height);
        if (!Editing && Covered(ppu, x, y, w, h))
            return;
        if (corner >= 0)
        {
            part.Faint = s_faint[corner];
            s_behind[corner] |= AnyoneAt(x, y, w, h);
        }
        if (spot.Size == 1)
        {
            (part.X, part.Y) = (x, y);
            ppu.hudPieces.Add(part);
            return;
        }
        if (ppu.hudSheet == null)
            (ppu.hudSheet = s_sheet).Clear();
        s_sheet.Add(part, spot);
    }

    // A message's box is on that tile of the HUD now (a display as high as the picture only).
    private static bool WrittenOver(Ppu ppu, int at) => Hud.StatusIsHigh && (uint)at < Size && ppu.vram[kMap + at] != s_shown[at];

    // The game writes there on the same layer now (a message's box): the piece waits until it is gone.
    private static bool Covered(Ppu ppu, int x, int y, int w, int h)
    {
        for (int r = Math.Max(0, y + 1 >> 3); r <= y + h >> 3 && r < 32; r++)
            for (int c = Math.Max(0, x >> 3); c <= x + w - 1 >> 3 && c < kColumns; c++)
            {
                int at = r * kColumns + c, own = at - kTopRow * kColumns;
                if (own >= 0 && own < Size && !WrittenOver(ppu, own))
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
            if (!Ppu.Shows(o))
                continue;
            var spot = GameHost.Services.HudPicturePlace(o.X, o.Y, o.Width, o.Height, o.Of);
            if (spot == HudSpot.None)
                continue;
            if (spot == HudSpot.Usual && !Editing)
                kept.Add(o);
            else if (o.Image != null)
                Show(ppu, o, spot);
        }
        ppu.hudKept = kept;
    }

    private static void Tile(Ppu ppu, Ppu.ExtImage image, int x, int y, ushort tile, bool there)
    {
        int number = tile & 0x3ff, palette = tile >> 10 & 7;
        if (number == 0x7f)
            return;
        int inside = HeartColors.Is(tile) ? HeartColors.Chosen : -1;   // (a heart's, in the color the player chose)
        for (int r = 0; r < 8; r++)
        {
            int row = (tile & 0x8000) != 0 ? 7 - r : r;
            int bits = there ? (int)ppu.Row2bpp(ppu.bgLayer[2].tileAdr + number * 8 + row) : s_ownGraphics[number * 8 + row & s_ownGraphics.Length - 1];
            if (bits == 0)
                continue;
            for (int c = 0; c < 8; c++)
            {
                int b = (tile & 0x4000) != 0 ? c : 7 - c;
                int v = bits >> b & 1 | (bits >> 8 + b & 1) << 1;
                if (v != 0)
                    image.Pixels[(y + r) * image.Width + x + c] = (ushort)((inside >= 0 && v == HeartColors.Inside % 4 ? inside : there ? ppu.cgram[palette * 4 + v] : s_ownColors[palette * 4 + v]) | 0x8000);
            }
        }
    }

    /// <summary>The HUD's own graphics and colors are in the video memory (the maps put theirs in their place).</summary>
    internal static bool HasOwnGraphics(Ppu ppu)
    {
        const int kMessaging = 0x0e, kDungeonMap = 3, kWorldMap = 7, kFluteMap = 0x0a;
        return !(main_module_index == kMessaging && submodule_index is (kDungeonMap or kWorldMap or kFluteMap)) && HudIsThere(ppu);
    }

    // The two sheets of the HUD's tiles and its palettes, from the game's data.
    private static void LoadOwn()
    {
        if (s_ownGraphics != null)
            return;
        s_ownGraphics = LoadGfx.HudGraphics();
        s_ownColors = LoadGfx.HudColors();
    }
}
