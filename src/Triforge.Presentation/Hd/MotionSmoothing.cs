using System;
using Triforge.ZeldaGame;
using Triforge.Presentation;
using Triforge.Diagnostics;

namespace Triforge.Presentation.Hd;

/// <summary>
/// Port enhancement ([Graphics] MotionSmoothing): with an FPS limit above 60 the
/// pictures drawn between two of the game's frames show the scrolling and the sprites part of the way from the last
/// frame to this one (the picture is then about half a frame late), so the motion looks as smooth as the screen allows.
/// The game itself still runs at 60 frames per second, its RAM untouched: only the picture's scroll registers (Ppu's
/// interpH / interpV, added to every scroll written while it is drawn) and a copy of the OAM are moved, and put back
/// after. The view sliding into the next room or area and the item menu coming down are smoothed as the walk is (they are
/// the steadiest motions of the game: uneven steps show there first). Nothing is smoothed across a jump (the frame a room
/// or area changes, mode 7, the camera moving more than 16 pixels in a frame): those pictures are the game's frame as it is.
/// Sprites: each piece of this frame's OAM moves with its object (the one that wrote it this frame - OamOwners: Link, a
/// sprite, an ancilla, the follower -, else the nearest in the world) between that object's two places; a piece of no
/// object stays where the world has it. The extra slots' sprites (the open world's, the mods') the same way.
/// </summary>
internal static class MotionSmoothing
{
    private sealed class Snap
    {
        public readonly ushort[] Oam = new ushort[0x110];
        // each OAM entry's object + 1 (OamOwners), 0 not known
        public readonly byte[] Owner = new byte[128];
        public int Bg1X, Bg1Y, Bg1PartX, Bg1PartY, Bg2X, Bg2Y, Bg3Y, Module, Sub, Place, LinkX, LinkY;
        // the game's objects in the world: 0 Link, 1-16 the sprites, 17-26 the ancillae, 27 the follower, then the
        // sprites of the extra slots (x, y; active)
        public readonly int[] ObjX = new int[Objects], ObjY = new int[Objects];
        public readonly bool[] ObjOn = new bool[Objects];
        public bool Mode7;
        // the mods' pictures (Ppu.extObjs but the HUD's and the menus'): picture, world x, y, screen x, y
        public readonly System.Collections.Generic.List<(Snes.Ppu.ExtImage Image, int X, int Y, int SX, int SY)> Ext = new();
    }

    private const int ExtObjects = 28, Objects = ExtObjects + OamOwners.SpriteSlots - ExtSpriteSlots.First;
    // a sprite's slot as its object
    private static int SpriteObject(int k) => k < ExtSpriteSlots.First ? 1 + k : ExtObjects + k - ExtSpriteSlots.First;
    private static Snap s_prev = new(), s_cur = new();
    private static bool s_havePrev, s_haveCur;
    private static readonly ushort[] s_saveOam = new ushort[0x110];
    private static readonly short[] s_saveTrueX = new short[128];
    private static readonly int[] s_saveTrueXStamp = new int[128];
    private static readonly System.Collections.Generic.List<(uint Entry, byte High)> s_saveExtOam = new();
    private static readonly System.Collections.Generic.List<short> s_saveExtTrueX = new();
    private static readonly ushort[] s_saveH = new ushort[4], s_saveV = new ushort[4];
    private static bool s_applied;
    private static int s_ownerStamp;
    private static (int X, int Y)[] s_saveExt = new (int, int)[64];

    /// <summary>The picture being drawn's camera less the game's (BG2, pixels), and Link's place less his (the HD
    /// passes, which place their lights, water and shadows in the world, use them: 0 but while a picture between
    /// frames is drawn).</summary>
    public static int CamDX, CamDY, LinkDX, LinkDY;

    /// <summary>
    /// Each game object's place in the picture being drawn less its place in the world (0 Link, 1-16 the sprites'
    /// slots, 17-26 the ancillas', 27 the follower, then the extra slots' sprites): 0 but while a picture between frames
    /// is drawn. What is drawn at an object (its shadow and reflection, the debug overlay's hitboxes) moves with it.
    /// </summary>
    public static readonly int[] ObjDX = new int[Objects], ObjDY = new int[Objects];

    /// <summary>The wide camera's shift of the picture less this frame's (ZeldaRtl.ConfigurePpuSideSpace adds it).</summary>
    public static int ShiftDX, ShiftDY;
    private static int s_shiftX, s_shiftY, s_prevShiftX, s_prevShiftY;
    private static double s_back;
    private static bool s_shiftOk;

    /// <summary>A game frame's first picture: its wide-camera shift (the last frame's kept), and the picture's own
    /// between them when it is a picture part of the way.</summary>
    public static void NoteShift(int x, int y)
    {
        (s_prevShiftX, s_prevShiftY) = (s_shiftX, s_shiftY);
        (s_shiftX, s_shiftY) = (x, y);
        ShiftFor();
    }

    private static void ShiftFor()
    {
        ShiftDX = ShiftDY = 0;
        if (!s_applied || !s_shiftOk) return;
        int dx = s_prevShiftX - s_shiftX, dy = s_prevShiftY - s_shiftY;
        if (Math.Abs(dx) > 16 || Math.Abs(dy) > 16) return;
        ShiftDX = (int)Math.Round(dx * s_back);
        ShiftDY = (int)Math.Round(dy * s_back);
        if (s_log) GameLog.Log($"[SMOOTH] shift {s_prevShiftX},{s_prevShiftY} -> {s_shiftX},{s_shiftY} back {s_back:F2}: {ShiftDX},{ShiftDY} cam {CamDX},{CamDY}");
    }
    private static readonly bool s_log = Triforge.LaunchArgs.Get("TF_SMOOTHLOG") == "1";

    /// <summary>BG1's own part of that shift (ZeldaRtl.ShiftBg1), in quarters of a pixel, and the parts of a pixel of the
    /// place its scroll was moved to.</summary>
    public static (int X, int Y) Bg1Shift(int quarters, ref int partX, ref int partY)
    {
        if (!s_applied) return (0, 0);
        if (quarters is 1 or 2) (partX, partY) = (s_bg1PartX, s_bg1PartY);
        int dx = s_prevShiftX - s_shiftX, dy = s_prevShiftY - s_shiftY;
        if (quarters == 4) return (ShiftDX * 4, ShiftDY * 4);
        return Math.Abs(dx) > 16 || Math.Abs(dy) > 16 ? (0, 0) : ((int)Math.Round(dx * quarters * s_back), (int)Math.Round(dy * quarters * s_back));
    }
    private static int s_bg1PartX, s_bg1PartY;

    /// <summary>The screen shows one picture for each of the game's frames, in step with them (a screen of 60 refreshes a
    /// second): there is nothing between two frames to show.</summary>
    public static bool FrameByFrame { get; set; }

    /// <summary>Whether pictures between the frames are made (the option on and more pictures than frames).</summary>
    public static bool Enabled
    {
        get
        {
            var c = Config.Instance;
            return c.MotionSmoothing && (c.FpsLimit == 0 || c.FpsLimit > 60) && !FrameByFrame && !Recorder.Active
                   && (Triforge.LaunchArgs.Get("TF_SHOT") == null || Triforge.LaunchArgs.Get("TF_SMOOTHDUMP") != null || Triforge.LaunchArgs.Get("TF_SMOOTHSHOT") != null);
        }
    }

    /// <summary>Whether a picture between the frames would be other than the frame's (the option on, nothing jumped).
    /// Only then is the frame drawn again: a frame's drawing has its own effects in some screens (the file select's
    /// split, done once).</summary>
    public static bool Active => Enabled && Smoothable(out _, out _, out _, out _, out _);

    /// <summary>After each game frame: this frame's camera and OAM kept (and the last one's).</summary>
    public static void AfterGameFrame()
    {
        (s_prev, s_cur) = (s_cur, s_prev);
        s_havePrev = s_haveCur;
        var ppu = ZeldaRtl.Env.ppu;
        Array.Copy(ppu.oam, s_cur.Oam, 0x110);
        // which object wrote each piece (asked from the game while smoothing; an old frame's owners are no guide);
        // the soft shadows ask it too (HdScene.FindShadows)
        OamOwners.Track = Enabled || Config.Instance.EnhShadows;
        bool ran = OamOwners.Stamp != s_ownerStamp;   // (the objects run this frame)
        if (ran)
        {
            Array.Copy(OamOwners.Of, s_cur.Owner, 128);
            OamOverflow.ShownOwners(s_cur.Owner);   // (the picture's, where it is not the RAM's)
        }
        else Array.Clear(s_cur.Owner);
        s_ownerStamp = OamOwners.Stamp;
        s_cur.Bg1X = Ram.BG1HOFS_copy2; s_cur.Bg1Y = Ram.BG1VOFS_copy2;
        (s_cur.Bg1PartX, s_cur.Bg1PartY) = ZeldaRtl.Bg1Part();
        s_cur.Bg2X = Ram.BG2HOFS_copy2; s_cur.Bg2Y = Ram.BG2VOFS_copy2;
        s_cur.Bg3Y = Ram.BG3VOFS_copy2;
        s_cur.LinkX = Ram.link_x_coord; s_cur.LinkY = Ram.link_y_coord;
        s_cur.ObjX[0] = Ram.link_x_coord; s_cur.ObjY[0] = Ram.link_y_coord - (sbyte)Ram.link_z_coord; s_cur.ObjOn[0] = true;
        Array.Clear(s_cur.ObjOn, ExtObjects, Objects - ExtObjects);
        for (int k = 0; k < OamOwners.SpriteSlots && k <= ExtSpriteSlots.Last; k++)
        {
            int o = SpriteObject(k);
            s_cur.ObjOn[o] = Ram.sprite_state[k] != 0;
            // (where this frame's OAM shows it, not where it went after: a slow walker, its steps a pixel now and then,
            // would be moved on the frames before its picture steps, back and forth)
            bool drawn = ran && OamOwners.SpriteDrawn[k];
            s_cur.ObjX[o] = drawn ? OamOwners.SpriteX[k] : Sprite.Sprite_GetX(k);
            s_cur.ObjY[o] = drawn ? OamOwners.SpriteY[k] : Sprite.Sprite_GetY(k);
        }
        for (int k = 0; k < 10; k++)
        {
            s_cur.ObjOn[17 + k] = Ram.Get_ancilla_type(k) != 0;
            s_cur.ObjX[17 + k] = Ram.Get_ancilla_x_lo(k) | Ram.Get_ancilla_x_hi(k) << 8;
            s_cur.ObjY[17 + k] = Ram.Get_ancilla_y_lo(k) | Ram.Get_ancilla_y_hi(k) << 8;
        }
        // the follower (Zelda, the old man...): where the game drew it this frame
        s_cur.ObjOn[OamOwners.Follower] = OamOwners.FollowerDrawn;
        s_cur.ObjX[OamOwners.Follower] = OamOwners.FollowerX;
        s_cur.ObjY[OamOwners.Follower] = OamOwners.FollowerY;
        s_cur.Module = Ram.main_module_index;
        s_cur.Sub = Ram.submodule_index;
        s_cur.Place = Ram.player_is_indoors != 0 ? Ram.dungeon_room_index : 0x10000 + Ram.overworld_screen_index;
        s_cur.Mode7 = ppu.mode == 7;
        s_cur.Ext.Clear();
        foreach (var o in ppu.extObjs)
            if (!o.Screen && !o.Top)
                s_cur.Ext.Add((o.Image, o.X + s_cur.Bg2X, o.Y + s_cur.Bg2Y, o.X, o.Y));
        s_haveCur = true;
    }

    /// <summary>Forgets the frames (a state loaded, the game reset): the next pictures are the game's own.</summary>
    public static void Reset() => s_havePrev = s_haveCur = false;

    // The open world: Link walked on from an area into the next one, the view going on with him.
    private static bool WalkedOn(int from, int to) =>
        OpenWorld.Active && from >= 0x10000 && to >= 0x10000 && ((from ^ to) & 0x40) == 0;

    // Where the item menu (and the messages, the maps) runs: the world stands still, the menu's layer slides over it.
    private const int InterfaceModule = 0x0e, InterfaceMenu = 1;

    // The modules Link plays in: a dungeon or a house, the overworld, its special places.
    private static bool Playing(int module) => module is 7 or 9 or 0x0b;

    private static bool Smoothable(out int dx1, out int dy1, out int dx2, out int dy2, out int dy3)
    {
        dx1 = dy1 = dx2 = dy2 = dy3 = 0;
        if (!s_havePrev || !s_haveCur) return false;
        var p = s_prev; var c = s_cur;
        if (s_log) GameLog.Log($"[SMOOTH] mod {p.Module}/{c.Module} sub {p.Sub}/{c.Sub} place {p.Place:x}/{c.Place:x} m7 {p.Mode7}/{c.Mode7} bg2 {p.Bg2X - c.Bg2X},{p.Bg2Y - c.Bg2Y}");
        if (p.Module != c.Module || p.Mode7 || c.Mode7)
            return false;
        if (c.Module == InterfaceModule)
        {
            if (p.Sub != InterfaceMenu || c.Sub != InterfaceMenu) return false;
            dy3 = (short)(p.Bg3Y - c.Bg3Y);
            return dy3 != 0 && Math.Abs(dy3) <= 32;   // (still: each picture is the frame's)
        }
        if (!Playing(c.Module) || p.Place != c.Place && !WalkedOn(p.Place, c.Place))
            return false;
        dx1 = (short)(p.Bg1X - c.Bg1X); dy1 = (short)(p.Bg1Y - c.Bg1Y);
        dx2 = (short)(p.Bg2X - c.Bg2X); dy2 = (short)(p.Bg2Y - c.Bg2Y);
        return Math.Abs(dx1) <= 16 && Math.Abs(dy1) <= 16 && Math.Abs(dx2) <= 16 && Math.Abs(dy2) <= 16;
    }

    /// <summary>
    /// Before a picture at <paramref name="t"/> (0: the last frame's moment, 1: this frame's) is drawn: the scroll and the
    /// sprites moved back toward the last frame by 1 - t. Returns whether anything was moved (Restore after drawing).
    /// </summary>
    public static bool Apply(double t)
    {
        s_applied = false;
        CamDX = CamDY = LinkDX = LinkDY = ShiftDX = ShiftDY = 0;
        Array.Clear(ObjDX);
        Array.Clear(ObjDY);
        if (t >= 0.999 || !Smoothable(out int dx1, out int dy1, out int dx2, out int dy2, out int dy3)) return false;
        double back = 1 - Math.Clamp(t, 0, 1);
        var ppu = ZeldaRtl.Env.ppu;
        // the backgrounds: BG1 and BG2 by their own cameras (BG3, the HUD, stays, but as the item menu it carries slides)
        // (BG1 to the quarter of a pixel: it may move slower than the ground)
        s_bg1PartX = s_cur.Bg1PartX + (int)Math.Round((dx1 * 4 + s_prev.Bg1PartX - s_cur.Bg1PartX) * back);
        s_bg1PartY = s_cur.Bg1PartY + (int)Math.Round((dy1 * 4 + s_prev.Bg1PartY - s_cur.Bg1PartY) * back);
        ppu.interpH[0] = s_bg1PartX >> 2; ppu.interpV[0] = s_bg1PartY >> 2;
        s_bg1PartX &= 3; s_bg1PartY &= 3;
        ppu.interpH[1] = (int)Math.Round(dx2 * back); ppu.interpV[1] = (int)Math.Round(dy2 * back);
        ppu.interpV[2] = (int)Math.Round(dy3 * back);
        ppu.interpH[2] = ppu.interpH[3] = ppu.interpV[3] = 0;
        for (int i = 0; i < 4; i++)
        {
            s_saveH[i] = ppu.bgLayer[i].hScroll; s_saveV[i] = ppu.bgLayer[i].vScroll;
            ppu.bgLayer[i].hScroll = (ushort)((ppu.bgLayer[i].hScroll + ppu.interpH[i]) & 0x3ff);
            ppu.bgLayer[i].vScroll = (ushort)((ppu.bgLayer[i].vScroll + ppu.interpV[i]) & 0x3ff);
        }
        ppu.interpOn = true;
        CamDX = ppu.interpH[1]; CamDY = ppu.interpV[1];
        int ldx = (short)(s_prev.LinkX - s_cur.LinkX), ldy = (short)(s_prev.LinkY - s_cur.LinkY);
        if (Math.Abs(ldx) <= 16 && Math.Abs(ldy) <= 16) { LinkDX = (int)Math.Round(ldx * back); LinkDY = (int)Math.Round(ldy * back); }
        // the sprites: each piece of the OAM moves as the game's object it belongs to (the one that wrote it this frame,
        // else the nearest one to it in the world: Link, a sprite, an ancilla) between its two frames' places; one far
        // from every object stays where the world has it (a piece's own slot or tile is no guide: the game hands them
        // out anew each frame)
        Array.Copy(ppu.oam, s_saveOam, 0x110);
        Array.Copy(ppu.oamTrueX, s_saveTrueX, 128);
        Array.Copy(ppu.oamTrueXStamp, s_saveTrueXStamp, 128);
        int camX = s_cur.Bg2X, camY = s_cur.Bg2Y;
        int vcamX = camX + (int)Math.Round(dx2 * back), vcamY = camY + (int)Math.Round(dy2 * back);   // the picture's
        Span<int> odx = stackalloc int[Objects], ody = stackalloc int[Objects];
        for (int k = 0; k < Objects; k++)
        {
            odx[k] = ody[k] = int.MinValue;
            if (!s_cur.ObjOn[k] || !s_prev.ObjOn[k]) continue;
            int mx = (short)(s_prev.ObjX[k] - s_cur.ObjX[k]), my = (short)(s_prev.ObjY[k] - s_cur.ObjY[k]);
            if (Math.Abs(mx) > 16 || Math.Abs(my) > 16) continue;
            odx[k] = (int)Math.Round(mx * back); ody[k] = (int)Math.Round(my * back);
            ObjDX[k] = odx[k];
            ObjDY[k] = ody[k];
            int slot = k is >= 1 and <= 16 ? k - 1 : k >= ExtObjects ? k - ExtObjects + ExtSpriteSlots.First : -1;
            if (slot >= 0)   // (from the sprite's place now, a step after the one it was drawn at)
            {
                ObjDX[k] += (short)(s_cur.ObjX[k] - Sprite.Sprite_GetX(slot));
                ObjDY[k] += (short)(s_cur.ObjY[k] - Sprite.Sprite_GetY(slot));
            }
        }
        for (int i = 0; i < 128; i++)
        {
            var (x, y, _, size) = Read(ppu.oam, i);
            if (y >= 0xe0 && y < 0xf8) continue;   // hidden
            x = Triforge.ZeldaGame.Oam.ShownX(i, x & 0x1ff);   // its whole x (a wide picture: past 256 on either side)
            int wx = x + camX, wy = y + camY;
            int cx = wx + (size != 0 ? 8 : 4), cy = wy + (size != 0 ? 8 : 4);   // the piece's middle
            int best = -1, bestD = 40, owner = s_cur.Owner[i] - 1;
            if (owner >= 0)
                best = odx[owner] != int.MinValue ? owner : -1;   // its own object (one that jumped: the piece stays)
            else
                for (int k = 0; k < Objects; k++)
                {
                    if (odx[k] == int.MinValue) continue;
                    int d = Math.Abs(cx - (s_cur.ObjX[k] + 8)) + Math.Abs(cy - (s_cur.ObjY[k] + (k == 0 ? 16 : 8)));
                    if (d < bestD) { bestD = d; best = k; }
                }
            int nwx = wx + (best >= 0 ? odx[best] : 0), nwy = wy + (best >= 0 ? ody[best] : 0);
            Write(ppu.oam, i, nwx - vcamX, nwy - vcamY);
            if (ppu.spriteWrapCentered)
            {
                // the place it is moved to, whole, for the PPU (else it would wrap the 9 bits: on a picture wider than
                // 512 pixels a piece near one edge would show at the other one in the pictures between two frames)
                ppu.oamTrueX[i] = (short)(nwx - vcamX);
                ppu.oamTrueXStamp[i] = ppu.oamStamp;
            }
        }
        // the extra slots' entries, drawn after the 128: each with its sprite
        s_saveExtOam.Clear();
        s_saveExtOam.AddRange(ppu.extOam);
        s_saveExtTrueX.Clear();
        s_saveExtTrueX.AddRange(ppu.extOamTrueX);
        bool slots = ExtSpriteSlots.OamSlot.Count == ppu.extOam.Count, wide = ppu.extOamTrueX.Count == ppu.extOam.Count;
        for (int i = 0; i < ppu.extOam.Count; i++)
        {
            var (entry, high) = ppu.extOam[i];
            int y = (int)(entry >> 8 & 0xff);
            if (y >= 0xe0 && y < 0xf8) continue;   // hidden
            int x = wide && ppu.extOamTrueX[i] != short.MinValue ? ppu.extOamTrueX[i] : Triforge.ZeldaGame.Oam.ShownX(-1, (int)(entry & 0xff) | (high & 1) << 8);
            int slot = slots ? ExtSpriteSlots.OamSlot[i] : -1;
            int obj = slot >= 0 ? SpriteObject(slot) : slot < -1 ? -2 - slot : -1;
            bool moves = obj >= 0 && odx[obj] != int.MinValue;
            x += camX - vcamX + (moves ? odx[obj] : 0);
            y += camY - vcamY + (moves ? ody[obj] : 0);
            ppu.extOam[i] = (entry & 0xffff0000 | (uint)(y & 0xff) << 8 | (uint)(x & 0xff), (byte)(high & ~1 | x >> 8 & 1));
            if (wide) ppu.extOamTrueX[i] = (short)x;
        }
        // the mods' pictures (a lamppost, a mod's monster, a bomb...): on the picture's camera, each moved as itself
        // between its two frames' places (the same picture nearest in the last frame's world, within 16 pixels; a still
        // one only follows the camera). One that stayed at its place on the screen while the world moved under it is
        // fixed on the screen (a mod's mark drawn with DrawScreen) and stays.
        var ext = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(ppu.extObjs);
        if (s_saveExt.Length < ext.Length) s_saveExt = new (int, int)[ext.Length * 2];
        for (int n = 0; n < ext.Length; n++)
        {
            ref var o = ref ext[n];
            s_saveExt[n] = (o.X, o.Y);
            if (o.Screen || o.Top) continue;
            int wx = o.X + camX, wy = o.Y + camY, mx = 0, my = 0, bestD = 33;
            bool onScreen = false;
            foreach (var p in s_prev.Ext)
            {
                if (p.Image != o.Image) continue;
                if (p.SX == o.X && p.SY == o.Y && (p.X != wx || p.Y != wy)) onScreen = true;
                int d = Math.Abs(p.X - wx) + Math.Abs(p.Y - wy);
                if (d < bestD) { bestD = d; mx = p.X - wx; my = p.Y - wy; }
            }
            if (Math.Abs(mx) > 16 || Math.Abs(my) > 16) mx = my = 0;
            if (onScreen && (mx != 0 || my != 0)) continue;
            o.X = wx + (int)Math.Round(mx * back) - vcamX;
            o.Y = wy + (int)Math.Round(my * back) - vcamY;
        }
        s_applied = true;
        s_back = back;
        s_shiftOk = true;
        ShiftFor();   // (a later picture of the frame: the shifts noted at its first)
        return true;
    }

    /// <summary>After the picture: the PPU as the game left it.</summary>
    public static void Restore()
    {
        if (!s_applied) return;
        var ppu = ZeldaRtl.Env.ppu;
        ppu.interpOn = false;   // (CamDX... stay: the picture's HD passes, after, are drawn on its camera)
        for (int i = 0; i < 4; i++) { ppu.bgLayer[i].hScroll = s_saveH[i]; ppu.bgLayer[i].vScroll = s_saveV[i]; }
        Array.Copy(s_saveOam, ppu.oam, 0x110);
        Array.Copy(s_saveTrueX, ppu.oamTrueX, 128);
        Array.Copy(s_saveTrueXStamp, ppu.oamTrueXStamp, 128);
        ppu.extOam.Clear();
        ppu.extOam.AddRange(s_saveExtOam);
        ppu.extOamTrueX.Clear();
        ppu.extOamTrueX.AddRange(s_saveExtTrueX);
        var ext = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(ppu.extObjs);
        for (int n = 0; n < ext.Length; n++)
            (ext[n].X, ext[n].Y) = s_saveExt[n];
        s_applied = false;
    }

    // a sprite of the OAM: x (9 bits, signed: -256..255), y, its tile and attributes, its size bit
    private static (int X, int Y, int Tile, int Size) Read(ushort[] oam, int i)
    {
        int hi = oam[0x100 + (i >> 3)] >> ((i & 7) * 2);
        int x = (oam[i * 2] & 0xff) | (hi & 1) << 8;
        if (x >= 256) x -= 512;
        return (x, oam[i * 2] >> 8, oam[i * 2 + 1], (hi >> 1) & 1);
    }

    private static void Write(ushort[] oam, int i, int x, int y)
    {
        int sh = (i & 7) * 2;
        oam[i * 2] = (ushort)((x & 0xff) | (y & 0xff) << 8);
        int h = oam[0x100 + (i >> 3)];
        h = h & ~(1 << sh) | ((x >> 8) & 1) << sh;
        oam[0x100 + (i >> 3)] = (ushort)h;
    }
}
