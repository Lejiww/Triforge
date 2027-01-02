using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Presentation.Hd;
using Triforge.Snes;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.View3D;

/// <summary>
/// The 3D view: who and what moves in the world (Link, the creatures, what they throw), each put together from the game's
/// sprite pieces into one picture that stands in the world where its feet are (Cards3D.fx).
/// </summary>
internal sealed class Cast : Part
{
    public const int SheetW = 1024, SheetH = 512;
    private const int Gap = 5;   // empty pixels between two pictures (Cards3D.fx looks that far for a picture's outline)
    /// <summary>The pictures, RGBA.</summary>
    public readonly uint[] Sheet = new uint[SheetW * SheetH];

    /// <summary>One of them: its part of the sheet, its place in the window (left side, feet), how high its feet are over the
    /// floor, how many of its rows are above them, whether it burns.</summary>
    public record struct Card(int U, int V, int W, int H, float Left, float Foot, float Lift, int Above, bool Fire);
    public readonly List<Card> Cards = new();

    private record struct Piece(int X, int Y, int Size, uint Entry, ushort[] Own, Ppu.AreaBank Bank, Ppu.ExtObj? Picture, bool Fire);
    private readonly Dictionary<int, List<Piece>> _groups = new();
    private readonly byte[] _owners = new byte[128];
    private int _u, _v, _row;

    /// <summary>The sheet as a texture, for whatever draws them again (their shadows, their picture in the water).</summary>
    public Texture2D Picture { get; private set; }
    private Effect _fx;
    private Corner[] _corners = new Corner[256];
    private int[] _indices = new int[384];
    private int _count;

    public override void Prepare(Stage s)
    {
        _fx ??= s.Load("Cards3D");
        Picture ??= new Texture2D(s.Gd, SheetW, SheetH);
        Picture.SetData(Sheet);
        if (_corners.Length < Cards.Count * 4)
            (_corners, _indices) = (new Corner[Cards.Count * 8], new int[Cards.Count * 12]);
        _count = 0;
        foreach (var c in Cards)
        {
            // Position: its feet. Normal: how far this corner is from them (right, up), Z which side it turns to.
            var at = s.Shape.Place(c.Left + c.W / 2f, c.Foot, c.Lift);
            int n = _count * 4, i = _count * 6;
            for (int k = 0; k < 4; k++)
            {
                int right = k & 1, low = k >> 1;
                _corners[n + k] = new Corner
                {
                    Position = at, Normal = new((right - 0.5f) * c.W, c.Above - low * c.H, right * 2 - 1),
                    Texture = new(c.U + right * c.W, c.V + low * c.H), Look = new(c.Fire ? 1 : 0, 0, 0, 0),
                };
            }
            (_indices[i], _indices[i + 1], _indices[i + 2], _indices[i + 3], _indices[i + 4], _indices[i + 5]) = (n, n + 1, n + 2, n + 2, n + 1, n + 3);
            _count++;
        }
    }

    public override void Draw(Stage s, Layer layer)
    {
        if (layer != Layer.Cards || _count == 0) return;
        s.Fill(_fx, Picture);
        DrawWith(s, "Cards");
    }

    private void DrawWith(Stage s, string technique)
    {
        _fx.CurrentTechnique = _fx.Techniques[technique];
        _fx.CurrentTechnique.Passes[0].Apply();
        s.Gd.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, _corners, 0, _count * 4, _indices, 0, _count * 2, Solid.Layout);
    }

    public override void Read(Stage s)
    {
        var g = s.Ground;
        var ppu = ZeldaRtl.Env.ppu;
        Cards.Clear();
        foreach (var list in _groups.Values) list.Clear();
        Array.Clear(Sheet);
        (_u, _v, _row) = (Gap, Gap, 0);
        Array.Copy(OamOwners.Of, _owners, 128);
        OamOverflow.ShownOwners(_owners);
        int camX = BG2HOFS_copy2 - g.Left, camY = BG2VOFS_copy2 - g.Top, loose = 1000;
        for (int e = 0; e < 128; e++)
        {
            int y = ppu.oam[e * 2] >> 8;
            if (y >= 0xe0 && y < 0xf1) continue;
            int high = ppu.oam[0x100 + (e >> 3)] >> ((e & 7) * 2) & 3;
            int x = Oam.ShownX(e, ppu.oam[e * 2] & 0xff | (high & 1) << 8);
            uint entry = ppu.oam[e * 2 + 1];
            if (IsShadow(entry) || e == OamOwners.LinkShadow || OamOwners.LinkShadow >= 0 && e == OamOwners.LinkShadow + 1) continue;
            int who = _owners[e] == 0 ? loose++ : _owners[e] - 1;
            Add(who, new Piece(x + camX, (y >= 0xf0 ? y - 256 : y) + camY, Size(ppu, high >> 1), entry,
                ppu.oamColorsStamp[e] == ppu.oamStamp ? ppu.oamColors[e] : null, ppu.oamBank[e], null, ppu.oamFire[e]));
        }
        bool slots = ExtSpriteSlots.OamSlot.Count == ppu.extOam.Count, wide = ppu.extOamTrueX.Count == ppu.extOam.Count,
             banks = ppu.extOamBank.Count == ppu.extOam.Count, own = ppu.extOamColors.Count == ppu.extOam.Count;
        for (int i = 0; i < ppu.extOam.Count; i++)
        {
            var (entry, high) = ppu.extOam[i];
            int y = (int)(entry >> 8 & 0xff);
            if (y >= 0xe0 && y < 0xf1 || IsShadow(entry >> 16)) continue;
            int x = wide && ppu.extOamTrueX[i] != short.MinValue ? ppu.extOamTrueX[i] : Oam.ShownX(-1, (int)(entry & 0xff) | (high & 1) << 8);
            int slot = slots ? ExtSpriteSlots.OamSlot[i] : -1;
            int who = slot >= 0 ? MotionSmoothing.SpriteObject(slot) : slot < -1 ? -2 - slot : loose++;
            Add(who, new Piece(x + camX, (y >= 0xf0 ? y - 256 : y) + camY, Size(ppu, high >> 1 & 1), entry >> 16, own ? ppu.extOamColors[i] : null, banks ? ppu.extOamBank[i] : null, null, false));
        }
        foreach (var o in ppu.extObjs)
            if (Ppu.Shows(o) && !o.Screen && !o.Top && !o.Shadow && !o.Window && o.Style == null && o.Width <= 128 && o.Height <= 128)
                Add(loose++, new Piece(o.X + camX, o.Y + camY, 0, 0, null, null, o, false));
        foreach (var (who, pieces) in _groups)
            if (pieces.Count != 0)
                Compose(ppu, who, pieces, g);
    }

    private void Add(int who, Piece p)
    {
        // (the pieces are where the game's frame has them: in a picture between two frames they go on with whose they are)
        if (who < MotionSmoothing.ObjDX.Length)
            p = p with { X = p.X + (who == 0 ? MotionSmoothing.LinkDX : MotionSmoothing.ObjDX[who]), Y = p.Y + (who == 0 ? MotionSmoothing.LinkDY : MotionSmoothing.ObjDY[who]) };
        if (!_groups.TryGetValue(who, out var list)) _groups[who] = list = new();
        list.Add(p);
    }

    private static bool IsShadow(uint entry) => (entry & 0x1ff) is 0x6c or 0x38 && (entry >> 8 & 0x0e) == 0x08;
    private static int Size(Ppu ppu, int large) => large != 0 ? 16 : 8;   // (the game's: 8 and 16)

    private void Compose(Ppu ppu, int who, List<Piece> pieces, Ground g)
    {
        int x0 = int.MaxValue, y0 = int.MaxValue, x1 = int.MinValue, y1 = int.MinValue;
        bool fire = false;
        foreach (var p in pieces)
        {
            int w = p.Picture?.Width ?? p.Size, h = p.Picture?.Height ?? p.Size;
            (x0, y0, x1, y1) = (Math.Min(x0, p.X), Math.Min(y0, p.Y), Math.Max(x1, p.X + w), Math.Max(y1, p.Y + h));
            fire |= p.Fire;
        }
        int width = x1 - x0, height = y1 - y0;
        if (width > 250 || height > 250 || x1 < 0 || y1 < 0 || x0 > Ground.Width || y0 > Ground.Height) return;
        if (_u + width + Gap > SheetW) (_u, _v, _row) = (Gap, _v + _row + Gap, 0);
        if (_v + height + Gap > SheetH) return;
        int u = _u, v = _v;
        for (int i = pieces.Count - 1; i >= 0; i--)
            Paint(ppu, pieces[i], u + pieces[i].X - x0, v + pieces[i].Y - y0);
        // the picture's own last row
        int last = -1;
        for (int y = height - 1; y >= 0 && last < 0; y--)
            for (int x = 0; x < width; x++)
                if (Sheet[(v + y) * SheetW + u + x] != 0) { last = y; break; }
        if (last < 0) return;
        _u += width + Gap;
        _row = Math.Max(_row, height);
        float foot = y0 + last + 1, lift = 0;
        if (who == 0)
        {
            lift = link_z_coord < 0x8000 ? (sbyte)(byte)link_z_coord : 0;
            if (lift < 0) lift = 0;
            foot = link_y_coord + MotionSmoothing.LinkDY - g.Top + 24;
        }
        else if (who is >= 1 and <= 16)
        {
            lift = sprite_z[who - 1] < 0xe0 ? sprite_z[who - 1] : 0;
            foot += lift;
        }
        Cards.Add(new Card(u, v, width, height, x0, foot, lift, (int)(foot - lift) - y0, fire));
    }

    private void Paint(Ppu ppu, in Piece p, int u, int v)
    {
        if (p.Picture is { } o)
        {
            for (int y = 0; y < o.Height; y++)
                for (int x = 0; x < o.Width; x++)
                {
                    int sx = o.SrcX + (o.HFlip ? o.Width - 1 - x : x), sy = o.SrcY + (o.VFlip ? o.Height - 1 - y : y);
                    if ((uint)sx >= o.Image.Width || (uint)sy >= o.Image.Height) continue;
                    ushort c = o.Image.Pixels[sy * o.Image.Width + sx];
                    if ((c & 0x8000) != 0) Sheet[(v + y) * SheetW + u + x] = Rgba(c);
                }
            return;
        }
        int adr = (p.Entry & 0x100) != 0 ? ppu.objTileAdr2 : ppu.objTileAdr1, row9 = (int)(p.Entry >> 9 & 7), pal = 0x80 + 16 * row9;
        var own = p.Own ?? p.Bank?.ObjRows[row9];
        for (int y = 0; y < p.Size; y++)
        {
            int sy = (p.Entry & 0x8000) != 0 ? p.Size - 1 - y : y;
            for (int x = 0; x < p.Size; x++)
            {
                int sx = (p.Entry & 0x4000) != 0 ? p.Size - 1 - x : x;
                int tile = (int)((((p.Entry & 0xff) >> 4) + (uint)(sy >> 3)) << 4 | ((p.Entry & 0xf) + (uint)(sx >> 3)) & 0xf);
                int at = adr + tile * 16 + (sy & 7) & 0x7fff;
                if (ppu.trueColorTiles?[at >> 4] is { } tc)
                {
                    ushort t = tc[(sy & 7) * 8 + (sx & 7)];
                    if ((t & 0x8000) != 0) Sheet[(v + y) * SheetW + u + x] = Rgba(t);
                    continue;
                }
                uint plane = ppu.vram[at] | (uint)ppu.vram[at + 8 & 0x7fff] << 16;
                if (p.Bank is { } b)
                {
                    if (b.HasObj(at)) plane = b.ObjChars[at - Ppu.AreaBank.ObjFirst] | (uint)b.ObjChars[at - Ppu.AreaBank.ObjFirst + 8] << 16;
                    else if (b.LowChars != null && (uint)(at - Ppu.AreaBank.LowFirst) < Ppu.AreaBank.LowWords - 8)
                        plane = b.LowChars[at - Ppu.AreaBank.LowFirst] | (uint)b.LowChars[at - Ppu.AreaBank.LowFirst + 8] << 16;
                }
                uint bits = plane >> 7 - (sx & 7);
                int pixel = (int)(bits & 1 | bits >> 7 & 2 | bits >> 14 & 4 | bits >> 21 & 8);
                if (pixel == 0) continue;
                Sheet[(v + y) * SheetW + u + x] = Rgba(own != null && (own[pixel] & 0x8000) != 0 ? own[pixel] : ppu.cgram[pal + pixel]);
            }
        }
    }

    private static uint Rgba(ushort c)
    {
        uint r = (uint)c & 31, g = (uint)c >> 5 & 31, b = (uint)c >> 10 & 31;
        return 0xff000000 | (b << 3 | b >> 2) << 16 | (g << 3 | g >> 2) << 8 | (r << 3 | r >> 2);
    }
}
