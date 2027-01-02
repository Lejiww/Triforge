using System;
using System.Collections.Generic;
using System.Numerics;

namespace Triforge.Snes;

/// <summary>
/// Port (modding, Game.Camera.ZoomTo): the picture's room. Usually what the player's own picture needs (<see cref="kPpuExtraLeftRight"/>
/// columns beside the console's, 240 lines); more while a mod has the camera farther away (ZeldaGame.ExtZoom), when the whole
/// world's picture is drawn wider and taller and shown smaller. The lines' buffers are made again when it changes.
/// </summary>
public partial class Ppu
{
    /// <summary>The columns there is always room for, whatever the player's own picture.</summary>
    public const int kPpuXPixels = 256 + 2 * kPpuExtraLeftRight;

    /// <summary>The most columns the player's own picture has on each side: a 32:9 screen's, with the taller picture.</summary>
    public const int kPpuMostLeftRight = 299;

    /// <summary>The columns there is room for on each side of the console's 256, all of them, and the lines.</summary>
    public int roomSide, roomWidth, roomLines;

    /// <summary>The picture is larger than the player's own: how many lines more it has (<see cref="extraLeftRight"/> has its columns).</summary>
    public int moreRows;
    public bool Grown => _isGrown;

    /// <summary>The picture shows more than the OAM can tell places apart in: a grown one, or a 32:9 screen's.</summary>
    public bool ReachesFar => _isGrown || ManyViews || extraLeftRight > kPpuExtraLeftRight;
    /// <summary>Several players, each with a view of his own (ZeldaGame.Partners): they may be far apart.</summary>
    public bool ManyViews;
    private bool _isGrown;
    private int _ownLeftRight;

    /// <summary>The player's own picture: the extra columns on each side, the lines below the console's 224.</summary>
    public int ownLeftRight => _isGrown ? _ownLeftRight : extraLeftRight;
    public int ownBottomMax => (renderFlags & kPpuRenderFlags_Height240) != 0 ? 16 : 0;

    /// <summary>The view's shift the player's own picture would have (of a picture that is not grown: <see cref="viewShiftX"/>'s), this frame and the last.</summary>
    public int ownShiftX, ownShiftY, ownShiftWasX, ownShiftWasY;

    /// <summary>The first lines that stay black: above everything there is (a grown picture in a small place).</summary>
    public int blankTop;

    public void Grow(int side, int rows)
    {
        ShowOwn(false);
        if (!_isGrown)
            _ownLeftRight = extraLeftRight;
        _isGrown = true;
        extraLeftRight = side;
        moreRows = rows;
        MakeRoom(Math.Max(side, kPpuExtraLeftRight), 240 + rows);
    }

    /// <summary>The player's own picture again.</summary>
    public void Shrink()
    {
        ShowOwn(false);
        _otherRoom = null;
        if (!_isGrown)
            return;
        _isGrown = false;
        extraLeftRight = _ownLeftRight;
        moreRows = blankTop = 0;
        MakeRoom(Math.Max(extraLeftRight, kPpuExtraLeftRight), 240);
    }

    // ---- One picture of the player's own size among larger ones ----

    private (int Side, int Rows)? _larger;   // how large the others are, while that one is drawn
    private Room _otherRoom;                 // the buffers of the size not in use

    /// <summary>
    /// The next picture is of the player's own size, as if none were larger: of several views, one that stands as near as ever while another
    /// one's stands back. False: as large as the others again.
    /// </summary>
    public void ShowOwn(bool own)
    {
        if (own == _larger.HasValue || own && !_isGrown)
            return;
        if (own)
        {
            _larger = (extraLeftRight, moreRows);
            (_isGrown, extraLeftRight, moreRows, blankTop) = (false, _ownLeftRight, 0, 0);
        }
        else
        {
            (_isGrown, extraLeftRight, moreRows) = (true, _larger.Value.Side, _larger.Value.Rows);
            _larger = null;
        }
        var (now, side, lines) = (new Room(this), Math.Max(extraLeftRight, kPpuExtraLeftRight), 240 + moreRows);
        if (_otherRoom is { } other && other.Side == side && other.Lines == lines)
            other.PutInto(this);
        else
            MakeRoom(side, lines);
        _otherRoom = now;
    }

    // Everything MakeRoom makes.
    private sealed class Room
    {
        public readonly int Side, Lines;
        private readonly byte[] _mosaic;
        private readonly byte _mosaicOf;
        private readonly ushort[] _bg0, _bg1, _color0, _color1, _hud0, _hud1, _obj, _objColor, _top, _back, _line, _bg2H, _bg2V, _apart;
        private readonly bool[] _fire, _over;
        private readonly AreaBank[] _bank;
        private readonly int[] _blend;
        private readonly uint[] _info, _seen, _laid, _hudApart;
        private readonly bool _mixed;
        private readonly Vector4[][] _mixes;
        private readonly (int, int, int) _mixAt;

        public Room(Ppu p)
        {
            (Side, Lines, _mosaic, _mosaicOf) = (p.roomSide, p.roomLines, p.mosaicModulo, p.lastMosaicModulo);
            (_bg0, _bg1, _color0, _color1, _hud0, _hud1) = (p.bgBuffers[0], p.bgBuffers[1], p.extBgColor[0], p.extBgColor[1], p.hudColor[0], p.hudColor[1]);
            (_obj, _fire, _over, _objColor, _top, _back) = (p.objBuffer, p.objFire, p.objOver, p.extObjColor, p.extTopColor, p.extBackColor);
            (_line, _bank, _blend) = (p.extLine, p.extBankLine, p.extBankBlendLine);
            (_info, _seen, _bg2H, _bg2V) = (p.enhInfo, p.enhObj, p.enhBg2H, p.enhBg2V);
            (_laid, _mixed, _mixes, _mixAt) = (p.extMix, p.extMixed, (Vector4[][])p._mix.Clone(), (p._mixUsed, p._mixFrom, p._mixTo));
            (_hudApart, _apart) = (p.hudApartPixels, p._apartLine);
        }

        public void PutInto(Ppu p)
        {
            (p.roomSide, p.roomWidth, p.roomLines, p.mosaicModulo, p.lastMosaicModulo) = (Side, 256 + 2 * Side, Lines, _mosaic, _mosaicOf);
            (p.bgBuffers[0], p.bgBuffers[1], p.extBgColor[0], p.extBgColor[1], p.hudColor[0], p.hudColor[1]) = (_bg0, _bg1, _color0, _color1, _hud0, _hud1);
            (p.objBuffer, p.objFire, p.objOver, p.extObjColor, p.extTopColor, p.extBackColor) = (_obj, _fire, _over, _objColor, _top, _back);
            (p.extLineLen, p.extLine, p.extBankLine, p.extBankBlendLine) = (_line.Length, _line, _bank, _blend);
            (p.enhInfo, p.enhObj, p.enhBg2H, p.enhBg2V) = (_info, _seen, _bg2H, _bg2V);
            (p.extMix, p.extMixed) = (_laid, _mixed);
            _mixes.CopyTo(p._mix, 0);
            (p._mixUsed, p._mixFrom, p._mixTo) = _mixAt;
            (p.hudApartPixels, p._apartLine) = (_hudApart, _apart);
        }
    }

    /// <summary>The columns the player's own picture has on each side of the console's 256.</summary>
    public void SetOwnSides(int side)
    {
        Shrink();
        extraLeftRight = Math.Clamp(side, 0, kPpuMostLeftRight);
        MakeRoom(Math.Max(extraLeftRight, kPpuExtraLeftRight), 240);
    }

    /// <summary>The first window's edges on the line drawn where its registers cannot tell them (they have 8 bits: the
    /// console's 256 columns), null: the registers' own (ZeldaGame.DoorCircle).</summary>
    public (int Left, int Right)? wholeWindow;

    private void MakeRoom(int side, int lines)
    {
        if (side == roomSide && lines == roomLines)
            return;
        (roomSide, roomWidth, roomLines) = (side, 256 + 2 * side, lines);
        mosaicModulo = new byte[roomWidth];
        lastMosaicModulo = 0xff;
        for (int i = 0; i < 2; i++)
        {
            bgBuffers[i] = new ushort[roomWidth];
            extBgColor[i] = new ushort[roomWidth];
            hudColor[i] = new ushort[roomWidth];
        }
        objBuffer = new ushort[roomWidth];
        objFire = new bool[roomWidth];
        objOver = new bool[roomWidth];
        extObjColor = new ushort[roomWidth];
        extTopColor = new ushort[roomWidth];
        extBackColor = new ushort[roomWidth];
        extLineLen = roomWidth / 8 + 2;
        extLine = new ushort[extLineLen];
        extBankLine = new AreaBank[extLineLen];
        extBankBlendLine = new int[extLineLen];
        enhInfo = new uint[roomWidth * roomLines];
        enhObj = new uint[roomWidth * roomLines];
        enhBg2H = new ushort[roomLines];
        enhBg2V = new ushort[roomLines];
        extMix = new uint[roomWidth * roomLines];
        extMixed = false;
        Array.Clear(_mix);
        (_mixUsed, _mixFrom, _mixTo) = (0, roomWidth, 0);
        hudApartPixels = null;
        _apartLine = null;
    }

    // ---- Sprites in a grown picture ----
    // The OAM has 8 bits for a sprite's line and 9 for its column: enough for the console's picture and a band around it. An
    // object farther away runs as if the view stood by it (ZeldaGame.FarObjects), and its entries say how far that was.

    /// <summary>How far from the view each entry's own is, when its stamp is the frame's (<see cref="oamStamp"/>).</summary>
    public readonly (short X, short Y)[] oamOff = new (short, short)[128];
    public readonly int[] oamOffStamp = new int[128];
    /// <summary>The same of each <see cref="extOam"/> entry.</summary>
    public readonly List<(short X, short Y)> extOamOff = new();

    // The line of a sprite the picture's line shows, or one past any sprite's; y as the OAM has it, its last 16 lines above the screen.
    private static int RowOf(int line, int yy, int off)
    {
        int row = line - (yy >= 0xf0 ? yy - 256 : yy) - off;
        return row < 0 ? 255 : row;
    }

    /// <summary>An entry's 9-bit x where nothing else is known of it: near the console's screen.</summary>
    public static int NearX(int x9) => x9 >= 384 ? x9 - 512 : x9;
}
