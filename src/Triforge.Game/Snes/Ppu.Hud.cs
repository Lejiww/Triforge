using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Triforge.ZeldaGame;

namespace Triforge.Snes;

// Port: the HUD at another place or size (HudPlacement). Its rows are left out of BG3 as the lines are drawn; once the
// picture is done, each part of it (what goes with one anchor) is drawn on its own small plane, with the mods' pictures that
// go with it, and put where it belongs: into the picture itself at the game's size, else given to the host (hudPictures),
// which draws it over the picture at the window's resolution, as a pixel of the HUD is no whole pixel of the picture then.
// The layer's scroll, mosaic, windows (the spotlight at a door) and the screen's brightness act on it as on the layer. With
// the options as the game has it and no picture anchored by a mod, nothing here runs.
public partial class Ppu
{
    /// <summary>The HUD's rows on BG3 (tile rows 2 to 7), in the coordinates of <see cref="hudObjs"/>.</summary>
    public const int kHudTop = 15, kHudBottom = 63;
    private const int kHudTilemap = 0x6000, kHudFirstRow = 2, kHudRows = 6;

    // The planes: the game's screen and a margin on its sides, for a mod's picture that goes past them.
    private const int kPlaneMargin = 64, kPlaneWidth = 256 + 2 * kPlaneMargin, kPlaneHeight = 256;

    /// <summary>A part of the HUD the host draws over the picture.</summary>
    public sealed class HudPicture
    {
        /// <summary>Its pixels (RGBA in byte order, the see-through ones 0) and its size.</summary>
        public uint[] Pixels = Array.Empty<uint>();
        public int Width, Height;
        /// <summary>Its top left on the picture (picture pixels, from the picture's own corner), and its size there.</summary>
        public float X, Y, Scale;
    }

    /// <summary>What of the HUD is not in the picture itself; empty while the HUD has the game's size.</summary>
    public readonly List<HudPicture> hudPictures = new();
    private readonly List<HudPicture> _hudPool = new();

    private sealed class HudPlane
    {
        public readonly ushort[] Pixels = new ushort[kPlaneWidth * kPlaneHeight];
        public int X0, Y0, X1, Y1;   // what was drawn on it
        public bool Used;

        public void Clear()
        {
            for (int y = Y0; Used && y < Y1; y++)
                Array.Clear(Pixels, y * kPlaneWidth + X0, X1 - X0);
            (X0, Y0, X1, Y1, Used) = (kPlaneWidth, kPlaneHeight, 0, 0, false);
        }

        public void Touch(int x0, int y0, int x1, int y1)
        {
            (X0, Y0, X1, Y1) = (Math.Min(X0, x0), Math.Min(Y0, y0), Math.Max(X1, x1), Math.Max(Y1, y1));
            Used = true;
        }
    }
    private readonly HudPlane[] _hudPlanes = new HudPlane[HudPlacement.Count];

    // The layer's state at each line of the picture: the windows change along it.
    private struct HudLine
    {
        public bool Drawn, Windowed;
        public byte Flags, W1Left, W1Right, W2Left, W2Right;
    }
    private readonly HudLine[] _hudLines = new HudLine[241];

    private bool _hudOn;      // something of the HUD is put elsewhere in this picture
    private bool _hudMoved;   // the game's own HUD is
    private readonly bool[] _hudCovered = new bool[241 * kPpuXPixels];   // the texts and the mods' menus: over the HUD, wherever it is
    private int _hudScrollX, _hudScrollY, _hudMosaic;
    private bool _hudScrollKnown;

    /// <summary>Before the picture's first line.</summary>
    public void BeginHud()
    {
        hudPictures.Clear();
        _hudMoved = HudPlacement.Changed && HudPlacement.Shown && mode == 1 && bgLayer[2].tilemapAdr == kHudTilemap;
        _hudOn = _hudMoved;
        foreach (ref var o in CollectionsMarshal.AsSpan(hudObjs))
        {
            int anchor = o.Anchor != 0 ? o.Anchor - 1 : _hudMoved ? HudPlacement.PictureAnchor(o) : -1;
            o.PlacedAt = (byte)(anchor + 1);
            _hudOn |= anchor >= 0;
        }
        if (!_hudOn)
            return;
        Array.Clear(_hudLines);
        Array.Clear(_hudCovered);
        _hudScrollKnown = false;
        foreach (var p in _hudPlanes)
            p?.Clear();
    }

    // The layer as it is at this line (line 1 is the picture's first).
    private void NoteHudLine(int line)
    {
        if (line > 240)
            return;
        ref var l = ref _hudLines[line];
        l.Drawn = !forcedBlank && mode == 1 && IsScreenEnabled(0, 2);
        l.Windowed = IsScreenWindowed(0, 2);
        l.Flags = (byte)(GetWindowFlags(2) & 0xf);
        (l.W1Left, l.W1Right, l.W2Left, l.W2Right) = (window1left, window1right, window2left, window2right);
        if (_hudScrollKnown || !l.Drawn)
            return;
        _hudScrollKnown = true;
        _hudScrollX = Signed10(bgLayer[2].hScroll);
        _hudScrollY = Signed10(bgLayer[2].vScroll);
        _hudMosaic = IsMosaicEnabled(2) ? Math.Max(1, (int)mosaicSize) : 1;
    }

    private static int Signed10(int scroll) => (scroll & 0x3ff) >= 0x200 ? (scroll & 0x3ff) - 0x400 : scroll & 0x3ff;

    // A line of BG3 (its row on the tile map) that is the HUD's, drawn elsewhere.
    private bool IsMovedHudRow(int yy) => _hudMoved && ((yy >> 3) & (bgLayer[2].tilemapHigher ? 0x3f : 0x1f)) is >= kHudFirstRow and < kHudFirstRow + kHudRows;

    // What BG3 draws besides the HUD (the texts, the item menu) stays over it.
    private void NoteHudCover(int line)
    {
        if ((uint)line > 240)
            return;
        int at = line * kPpuXPixels;
        var main = bgBuffers[0];
        for (int i = 0; i < kPpuXPixels; i++)
            if ((main[i] & 0x0f00) == 0x0200)
                _hudCovered[at + i] = true;
    }

    /// <summary>After the picture's last line: the HUD put where it belongs.</summary>
    public void EndHud()
    {
        if (!_hudOn)
            return;
        _hudOn = false;
        if (!_hudScrollKnown)
            return;   // the layer is not shown (a black screen)
        if (_hudMoved)
            DrawHudTiles();
        var objs = CollectionsMarshal.AsSpan(hudObjs);
        for (int n = objs.Length - 1; n >= 0; n--)   // (front to back in the list: the first one drawn last)
            if (objs[n].PlacedAt != 0)
                DrawHudPicture(objs[n]);
        float scale = HudPlacement.Scale;
        for (int anchor = 0; anchor < _hudPlanes.Length; anchor++)
        {
            var plane = _hudPlanes[anchor];
            if (plane == null || !plane.Used)
                continue;
            var (x, y) = HudPlacement.Place(anchor, -kPlaneMargin, 0);
            x -= _hudScrollX;
            y -= _hudScrollY;
            if (_hudMosaic > 1)   // (a block shows its first pixel: it may reach past what was drawn)
                plane.Touch(plane.X0, plane.Y0, Math.Min(kPlaneWidth, plane.X1 + _hudMosaic - 1), Math.Min(kPlaneHeight, plane.Y1 + _hudMosaic - 1));
            if (scale == 1f)
                PutHud(plane, (int)MathF.Round(x), (int)MathF.Round(y));
            else
                GiveHud(plane, x, y, scale);
        }
    }

    private HudPlane Plane(int anchor)
    {
        var p = _hudPlanes[anchor];
        if (p == null)
        {
            p = _hudPlanes[anchor] = new HudPlane();
            p.Clear();
        }
        return p;
    }

    // The game's tiles, each on its anchor's plane.
    private void DrawHudTiles()
    {
        int chars = bgLayer[2].tileAdr;
        for (int row = 0; row < kHudRows; row++)
            for (int column = 0; column < 32; column++)
            {
                int tile = vram[kHudTilemap + (kHudFirstRow + row) * 32 + column];
                int x0 = kPlaneMargin + column * 8, y0 = kHudTop + row * 8, palette = (tile & 0x1c00) >> 8;
                HudPlane plane = null;
                for (int y = 0; y < 8; y++)
                {
                    uint bits = Row2bpp(chars + (tile & 0x3ff) * 8 + ((tile & 0x8000) != 0 ? 7 - y : y));
                    if (bits == 0)
                        continue;
                    plane ??= Plane(HudPlacement.TileAnchor(column, row));
                    int at = (y0 + y) * kPlaneWidth + x0;
                    for (int x = 0; x < 8; x++)
                    {
                        int b = (tile & 0x4000) != 0 ? x : 7 - x;
                        int pixel = (int)((bits >> b) & 1 | (bits >> (b + 7)) & 2);
                        if (pixel != 0)
                            plane.Pixels[at + x] = (ushort)(cgram[palette + pixel] & 0x7fff | 0x8000);
                    }
                }
                plane?.Touch(x0, y0, x0 + 8, y0 + 8);
            }
    }

    private void DrawHudPicture(in ExtObj o)
    {
        if (o.Image == null)
            return;
        int x0 = Math.Max(0, o.X + kPlaneMargin), x1 = Math.Min(kPlaneWidth, o.X + kPlaneMargin + o.Width);
        int y0 = Math.Max(0, o.Y), y1 = Math.Min(kPlaneHeight, o.Y + o.Height);
        if (x0 >= x1 || y0 >= y1)
            return;
        var plane = Plane(o.PlacedAt - 1);
        for (int y = y0; y < y1; y++)
        {
            int row = y - o.Y, from = (o.SrcY + (o.VFlip ? o.Height - 1 - row : row)) * o.Image.Width + o.SrcX;
            for (int x = x0; x < x1; x++)
            {
                int c = x - kPlaneMargin - o.X;
                ushort px = o.Image.Pixels[from + (o.HFlip ? o.Width - 1 - c : c)];
                if ((px & 0x8000) != 0)
                    plane.Pixels[y * kPlaneWidth + x] = px;
            }
        }
        plane.Touch(x0, y0, x1, y1);
    }

    private ushort PlanePixel(HudPlane p, int x, int y)
    {
        if (_hudMosaic > 1)
        {
            // (the blocks are counted from the screen's corner, as the layer's)
            int sx = x - kPlaneMargin - _hudScrollX, sy = y - _hudScrollY, m = _hudMosaic;
            x -= ((sx % m) + m) % m;
            y -= ((sy % m) + m) % m;
            if (x < 0 || y < 0)
                return 0;
        }
        return p.Pixels[y * kPlaneWidth + x];
    }

    // Nothing hides the HUD at this pixel of the picture (x from the game's own left side, y from the top).
    private bool HudSeen(int x, int y)
    {
        int i = x + kPpuExtraLeftRight;
        if ((uint)y >= 240 || (uint)i >= kPpuXPixels)
            return false;
        ref var l = ref _hudLines[y + 1];
        if (!l.Drawn || _hudCovered[(y + 1) * kPpuXPixels + i])
            return false;
        if (!l.Windowed)
            return true;
        // the wide camera moves the windows with the world: the circle of a door is where the world shows it
        int wx = x + viewShiftX;
        return !Hides(l.Flags, kWindow1Enabled, kWindow1Inversed, wx, l.W1Left, l.W1Right)
            && !Hides(l.Flags, kWindow2Enabled, kWindow2Inversed, wx, l.W2Left, l.W2Right);
    }

    private static bool Hides(int flags, int enabled, int inversed, int x, int left, int right) =>
        (flags & enabled) != 0 && (x >= left && x <= right) != ((flags & inversed) != 0);

    // At the game's size: into the picture, so the filters and everything after it take it as they take the game's.
    private void PutHud(HudPlane p, int toX, int toY)
    {
        int height = 224 + extraBottomMax;
        for (int y = p.Y0; y < p.Y1; y++)
        {
            int py = toY + y;
            if ((uint)py >= (uint)height)
                continue;
            for (int x = p.X0; x < p.X1; x++)
            {
                int px = toX + x;
                if (px < -extraLeftRight || px >= 256 + extraLeftRight)
                    continue;
                ushort c = PlanePixel(p, x, y);
                if (c == 0 || !HudSeen(px, py))
                    continue;
                int at = py * (int)renderPitch + (px + extraLeftRight) * 4;
                if (at + 4 > renderBuffer.Length)
                    continue;
                WriteUint32(renderBuffer, at, Rgb((ushort)(c & 0x7fff)));
                if (enhCapture)   // the HD effects leave it as it is
                {
                    ref uint info = ref enhInfo[py * kPpuXPixels + px + kPpuExtraLeftRight];
                    info = info & ~0xfu | 2;
                }
            }
        }
    }

    // At another size: its pixels as they are, for the host to draw as big as they must be.
    private void GiveHud(HudPlane p, float toX, float toY, float scale)
    {
        int n = hudPictures.Count, w = p.X1 - p.X0, h = p.Y1 - p.Y0;
        if (_hudPool.Count == n)
            _hudPool.Add(new HudPicture());
        var pic = _hudPool[n];
        if (pic.Pixels.Length != w * h)
            pic.Pixels = new uint[w * h];
        (pic.Width, pic.Height, pic.Scale) = (w, h, scale);
        (pic.X, pic.Y) = (toX + p.X0 * scale + extraLeftRight, toY + p.Y0 * scale);
        for (int y = 0; y < h; y++)
        {
            int py = (int)MathF.Floor(toY + (p.Y0 + y + 0.5f) * scale);
            for (int x = 0; x < w; x++)
            {
                ushort c = PlanePixel(p, p.X0 + x, p.Y0 + y);
                uint color = 0;
                if (c != 0 && HudSeen((int)MathF.Floor(toX + (p.X0 + x + 0.5f) * scale), py))
                {
                    uint v = Rgb((ushort)(c & 0x7fff));
                    color = 0xff000000 | (v & 0xff) << 16 | v & 0xff00 | v >> 16 & 0xff;
                }
                pic.Pixels[y * w + x] = color;
            }
        }
        hudPictures.Add(pic);
    }
}
