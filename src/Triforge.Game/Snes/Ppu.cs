using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Triforge.Snes
{
    public delegate void SaveLoadFunc(byte[] data, int offset, int length);

    public class BgLayer
    {
        public ushort hScroll;
        public ushort vScroll;
        public bool tilemapWider;
        public bool tilemapHigher;
        public ushort tilemapAdr;
        public ushort tileAdr;
    }

    public class Ppu
    {
        public const int kEnableLargeScreen = 1;
        // The C allows 96 extra columns per side (2:1). The port goes to 160 (576 wide, about 2.4:1 at 240 lines)
        // for 21:9 screens; past 512 the 9-bit OAM x and the 64-tile tilemaps need the port's helpers (see
        // oamTrueX and PatchExtRow).
        public const int kPpuExtraLeftRight = kEnableLargeScreen != 0 ? 160 : 0;
        public const int kPpuXPixels = 256 + kPpuExtraLeftRight * 2;

        public const int kPpuRenderFlags_NewRenderer = 1;
        public const int kPpuRenderFlags_4x4Mode7 = 2;
        public const int kPpuRenderFlags_Height240 = 4;
        public const int kPpuRenderFlags_NoSpriteLimits = 8;

        private const int kWindow1Inversed = 1;
        private const int kWindow1Enabled = 2;
        private const int kWindow2Inversed = 4;
        private const int kWindow2Enabled = 8;

        private static readonly byte[,] kSpriteSizes = {
            {8, 16}, {8, 32}, {8, 64}, {16, 32},
            {16, 64}, {32, 64}, {16, 32}, {16, 32}
        };

        public bool lineHasSprites;
        public bool bg3Priority;
        public byte lastBrightnessMult;
        public byte lastMosaicModulo;
        public byte renderFlags;
        public uint renderPitch;
        public byte[] renderBuffer;
        public byte extraLeftCur, extraRightCur, extraLeftRight, extraBottomCur;
        public float mode7PerspectiveLow, mode7PerspectiveHigh;

        public byte[] screenEnabled = new byte[2];
        public byte[] screenWindowed = new byte[2];
        public byte mosaicEnabled;
        public byte mosaicSize;

        public ushort objTileAdr1;
        public ushort objTileAdr2;
        public byte objSize;

        public byte window1left;
        public byte window1right;
        public byte window2left;
        public byte window2right;
        public uint windowsel;

        public byte clipMode;
        public byte preventMathMode;
        public bool addSubscreen;
        public bool subtractColor;
        public bool halfColor;
        public byte mathEnabled;
        public byte fixedColorR, fixedColorG, fixedColorB;

        public bool forcedBlank;
        public byte brightness;
        public byte mode;

        public ushort vramPointer;
        public ushort vramIncrement;
        public bool vramIncrementOnHigh;

        public byte cgramPointer;
        public bool cgramSecondWrite;
        public byte cgramBuffer;

        // Diagnostic: trace one frame of pixel rendering for color math analysis

        public ushort oamAdr;
        public bool oamSecondWrite;
        public byte oamBuffer;

        public BgLayer[] bgLayer = new BgLayer[4];
        public byte scrollPrev;
        public byte scrollPrev2;

        public short[] m7matrix = new short[8]; // a, b, c, d, x, y, h, v
        public byte m7prev;
        public bool m7largeField;
        public bool m7charFill;
        public bool m7xFlip;
        public bool m7yFlip;
        public bool m7extBg_always_zero;
        public int m7startX;
        public int m7startY;

        public ushort[] oam = new ushort[0x110];
        // Port (motion smoothing, Presentation.Hd.MotionSmoothing): while a picture between two game frames is drawn, every
        // scroll written to BG1 / BG2 is moved by these (pixels, 10 bits as the registers)
        public bool interpOn;
        public readonly int[] interpH = new int[4], interpV = new int[4];

        public byte[] brightnessMult = new byte[32 + 31];
        public byte[] brightnessMultHalf = new byte[32 * 2];
        public ushort[] cgram = new ushort[0x100];
        public byte[] mosaicModulo = new byte[kPpuXPixels];
        public uint[] colorMapRgb = new uint[256];
        public ushort[][] bgBuffers = new ushort[2][];
        public ushort[] objBuffer = new ushort[kPpuXPixels];
        public ushort[] vram = new ushort[0x8000];

        /// <summary>port: words past the video memory's end, for the text layer's tiles 0x200 and on (LoadGfx: the German
        /// version's own words, whose text tiles start at 0x6000 where the port's start at 0x7000); null: none, the
        /// memory starts again as on the console. <see cref="pastVramFrom"/>: how many words past the end they start.</summary>
        public ushort[] pastVram;
        public int pastVramFrom;

        internal uint Row2bpp(int adr) =>
            pastVram != null && (uint)(adr - 0x8000 - pastVramFrom) < (uint)pastVram.Length ? pastVram[adr - 0x8000 - pastVramFrom] : vram[adr & 0x7fff];

        public Ppu()
        {
            for (int i = 0; i < 4; i++)
                bgLayer[i] = new BgLayer();
            bgBuffers[0] = new ushort[kPpuXPixels];
            bgBuffers[1] = new ushort[kPpuXPixels];
            extraLeftRight = kPpuExtraLeftRight;
        }

        public void Reset()
        {
            Array.Clear(vram, 0, vram.Length);
            lastBrightnessMult = 0xff;
            lastMosaicModulo = 0xff;
            extraLeftCur = 0;
            extraRightCur = 0;
            extraBottomCur = 0;
            vramPointer = 0;
            vramIncrementOnHigh = false;
            vramIncrement = 1;
            Array.Clear(cgram, 0, cgram.Length);
            cgramPointer = 0;
            cgramSecondWrite = false;
            cgramBuffer = 0;
            Array.Clear(oam, 0, oam.Length);
            oamAdr = 0;
            oamSecondWrite = false;
            oamBuffer = 0;
            objTileAdr1 = 0x4000;
            objTileAdr2 = 0x5000;
            objSize = 0;
            Array.Clear(objBuffer, 0, objBuffer.Length);
            for (int i = 0; i < 4; i++)
            {
                bgLayer[i].hScroll = 0;
                bgLayer[i].vScroll = 0;
                bgLayer[i].tilemapWider = false;
                bgLayer[i].tilemapHigher = false;
                bgLayer[i].tilemapAdr = 0;
                bgLayer[i].tileAdr = 0;
            }
            scrollPrev = 0;
            scrollPrev2 = 0;
            mosaicSize = 1;
            screenEnabled[0] = screenEnabled[1] = 0;
            screenWindowed[0] = screenWindowed[1] = 0;
            Array.Clear(m7matrix, 0, m7matrix.Length);
            m7prev = 0;
            m7largeField = true;
            m7charFill = false;
            m7xFlip = false;
            m7yFlip = false;
            m7extBg_always_zero = false;
            m7startX = 0;
            m7startY = 0;
            windowsel = 0;
            window1left = 0;
            window1right = 0;
            window2left = 0;
            window2right = 0;
            clipMode = 0;
            preventMathMode = 0;
            addSubscreen = false;
            subtractColor = false;
            halfColor = false;
            mathEnabled = 0;
            fixedColorR = 0;
            fixedColorG = 0;
            fixedColorB = 0;
            forcedBlank = true;
            brightness = 0;
            mode = 0;
        }

        public void Saveload(SaveLoadFunc func)
        {
            byte[] vramBytes = new byte[0x8000 * 2];
            Buffer.BlockCopy(vram, 0, vramBytes, 0, vramBytes.Length);
            func(vramBytes, 0, 0x8000 * 2);
            Buffer.BlockCopy(vramBytes, 0, vram, 0, vramBytes.Length);

            byte[] tmp = new byte[556];
            func(tmp, 0, 10);

            byte[] cgramBytes = new byte[512];
            Buffer.BlockCopy(cgram, 0, cgramBytes, 0, 512);
            func(cgramBytes, 0, 512);
            Buffer.BlockCopy(cgramBytes, 0, cgram, 0, 512);

            func(tmp, 0, 556);
            func(tmp, 0, 520);
            for (int i = 0; i < 4; i++)
            {
                func(tmp, 0, 4);
                byte[] snap = new byte[4];
                snap[0] = bgLayer[i].tilemapWider ? (byte)1 : (byte)0;
                snap[1] = bgLayer[i].tilemapHigher ? (byte)1 : (byte)0;
                snap[2] = (byte)(bgLayer[i].tilemapAdr & 0xff);
                snap[3] = (byte)(bgLayer[i].tilemapAdr >> 8);
                func(snap, 0, 4);
                bgLayer[i].tilemapWider = snap[0] != 0;
                bgLayer[i].tilemapHigher = snap[1] != 0;
                bgLayer[i].tilemapAdr = (ushort)(snap[2] | (snap[3] << 8));
                func(tmp, 0, 4);
            }
            func(tmp, 0, 123);
        }

        public int GetCurrentRenderScale(uint render_flags)
        {
            bool hq = mode == 7 && !forcedBlank &&
                ((render_flags & (kPpuRenderFlags_4x4Mode7 | kPpuRenderFlags_NewRenderer)) ==
                 (kPpuRenderFlags_4x4Mode7 | kPpuRenderFlags_NewRenderer));
            return hq ? 4 : 1;
        }

        public void BeginDrawing(byte[] pixels, int pitch, uint render_flags)
        {
            renderFlags = (byte)render_flags;
            renderPitch = (uint)pitch;
            renderBuffer = pixels;
            if (enhCapture)
                Array.Fill(enhInfo, 0xfu);   // lines not drawn by the line renderer stay "nothing"

            enhFade = forcedBlank ? 0f : System.Math.Min((int)brightness, 15) / 15f;
            if (brightness != lastBrightnessMult)
            {
                byte ppu_brightness = brightness;
                lastBrightnessMult = ppu_brightness;
                for (int i = 0; i < 32; i++)
                {
                    byte val = (byte)(((i << 3) | (i >> 2)) * ppu_brightness / 15);
                    brightnessMult[i] = val;
                    brightnessMultHalf[i * 2] = val;
                    brightnessMultHalf[i * 2 + 1] = val;
                }
                for (int i = 32; i < 32 + 31; i++)
                    brightnessMult[i] = brightnessMult[31];
            }

            if (GetCurrentRenderScale(renderFlags) == 4)
            {
                for (int i = 0; i < 256; i++)
                {
                    uint color = cgram[i];
                    colorMapRgb[i] = (uint)(brightnessMult[color & 0x1f] << 16 |
                                            brightnessMult[(color >> 5) & 0x1f] << 8 |
                                            brightnessMult[(color >> 10) & 0x1f]);
                }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool IsScreenEnabled(int sub, int layer) => (screenEnabled[sub] & ~extHiddenLayers & ~recHiddenLayers & (1 << layer)) != 0;

        // Dev aid (the trailer's rushes, TF_RECHIDE): layers and sprite tiles left out of the picture only.
        public static int recHiddenLayers;
        public static bool[] recHiddenObjs;

        /// <summary>Port (modding): layers a mod hides this frame (bit 0 BG1, 1 BG2, 2 BG3, 4 OBJ), on both screens. 0: none.</summary>
        public byte extHiddenLayers;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool IsScreenWindowed(int sub, int layer) => (screenWindowed[sub] & (1 << layer)) != 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool IsMosaicEnabled(int layer) => (mosaicEnabled & (1 << layer)) != 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private uint GetWindowFlags(int layer) => windowsel >> (layer * 4);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int IntMin(int a, int b) => a < b ? a : b;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int IntMax(int a, int b) => a > b ? a : b;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static uint UintMin(uint a, uint b) => a < b ? a : b;

        private void ClearBackdrop(ushort[] buf)
        {
            for (int i = 0; i < buf.Length; i++)
                buf[i] = 0x0500;
        }

        // Window calculation helper struct
        private struct PpuWindows
        {
            public short[] edges;
            public int nr;
            public byte bits;

            public PpuWindows(int dummy)
            {
                edges = new short[6];
                nr = 0;
                bits = 0;
            }
        }

        private PpuWindows PpuWindowsClear(int layer)
        {
            PpuWindows win = new PpuWindows(0);
            win.edges[0] = (short)(-(layer != 2 ? extraLeftCur : 0));
            win.edges[1] = (short)(256 + (layer != 2 ? extraRightCur : 0));
            win.nr = 1;
            win.bits = 0;
            return win;
        }

        private PpuWindows PpuWindowsCalc(int layer) => PpuWindowsCalc(layer, layer != 2);

        // wide: over the whole picture, as the world's layers; else the console's 256 pixels (BG3)
        private PpuWindows PpuWindowsCalc(int layer, bool wide)
        {
            PpuWindows win = new PpuWindows(0);
            uint winflags = GetWindowFlags(layer);
            int wsx = wide ? viewShiftX : 0;   // wide camera: windows move with the world layers
            int window1left = this.window1left - wsx, window1right = this.window1right - wsx;
            int window2left = this.window2left - wsx, window2right = this.window2right - wsx;
            int nr = 1;
            int window_right = 256 + (wide ? extraRightCur : 0);
            win.edges[0] = (short)(-(wide ? extraLeftCur : 0));
            win.edges[1] = (short)window_right;

            bool w1_ena = (winflags & kWindow1Enabled) != 0 && window1left <= window1right;
            if (w1_ena)
            {
                if (window1left > win.edges[0])
                {
                    win.edges[nr] = (short)window1left;
                    win.edges[++nr] = (short)window_right;
                }
                if (window1right + 1 < window_right)
                {
                    win.edges[nr] = (short)(window1right + 1);
                    win.edges[++nr] = (short)window_right;
                }
            }

            bool w2_ena = (winflags & kWindow2Enabled) != 0 && window2left <= window2right;
            if (w2_ena)
            {
                int i;
                int t;
                for (i = 0; i <= nr; i++)
                {
                    t = window2left;
                    if (t == win.edges[i])
                        break;
                    if (t < win.edges[i])
                    {
                        for (int j = nr++; j >= i; j--)
                            win.edges[j + 1] = win.edges[j];
                        win.edges[i] = (short)t;
                        break;
                    }
                }
                for (; i <= nr; i++)
                {
                    t = window2right + 1;
                    if (t == win.edges[i])
                        break;
                    if (t < win.edges[i])
                    {
                        for (int j = nr++; j >= i; j--)
                            win.edges[j + 1] = win.edges[j];
                        win.edges[i] = (short)t;
                        break;
                    }
                }
            }

            win.nr = nr;

            byte w1_bits = 0, w2_bits = 0;
            if (w1_ena)
            {
                int i;
                for (i = 0; win.edges[i] != window1left; i++) ;
                int j;
                for (j = i; win.edges[j] != window1right + 1; j++) ;
                w1_bits = (byte)(((1 << (j - i)) - 1) << i);
            }
            if ((winflags & (kWindow1Enabled | kWindow1Inversed)) == (kWindow1Enabled | kWindow1Inversed))
                w1_bits = (byte)~w1_bits;
            if (w2_ena)
            {
                int i;
                for (i = 0; win.edges[i] != window2left; i++) ;
                int j;
                for (j = i; win.edges[j] != window2right + 1; j++) ;
                w2_bits = (byte)(((1 << (j - i)) - 1) << i);
            }
            if ((winflags & (kWindow2Enabled | kWindow2Inversed)) == (kWindow2Enabled | kWindow2Inversed))
                w2_bits = (byte)~w2_bits;
            win.bits = (byte)(w1_bits | w2_bits);
            return win;
        }

        private PpuWindows GetWindows(int sub, int layer)
        {
            return IsScreenWindowed(sub, layer) ? PpuWindowsCalc(layer) : PpuWindowsClear(layer);
        }

        private static int SpritePrioToPrio(int prio, bool level6)
        {
            return (prio * 4 + 2) * 16 + 4 + (level6 ? 2 : 0);
        }

        private static int SpritePrioToPrioHi(int prio)
        {
            return prio * 4 + 2;
        }

        // ---- Background rendering (new renderer) ----

        private void DrawBackground_4bpp(int y, bool sub, int layer, ushort zhi, ushort zlo)
        {
            int subIdx = sub ? 1 : 0;
            if (!IsScreenEnabled(subIdx, layer))
            {
                if (layer == 0 && extBgTiles != null && (!sub || IsScreenEnabled(1, 1)))
                    DrawColorTilesOnly(y, sub, zhi, zlo);   // port: the mods' foreground tiles where the game has no BG1
                return;
            }
            PpuWindows win = GetWindows(subIdx, layer);
            BgLayer bglayer = bgLayer[layer];
            int shiftX = ShiftX(layer);
            int yy = y - ShiftY(layer) + bglayer.vScroll;
            int sc_offs = bglayer.tilemapAdr + (((yy >> 3) & 0x1f) << 5);
            if ((yy & 0x100) != 0 && bglayer.tilemapHigher)
                sc_offs += bglayer.tilemapWider ? 0x800 : 0x400;
            int tp0base = sc_offs & 0x7fff;
            int tp1base = (sc_offs + (bglayer.tilemapWider ? 0x400 : 0)) & 0x7fff;
            bool ext = layer == extLayer && extTileSource != null && bglayer.tilemapWider && PatchExtRow(bglayer, yy, tp0base, tp1base, shiftX)
                || layer < 2 && roomTileSource != null && bglayer.tilemapWider && PatchRoomRow(layer, bglayer, yy, tp0base, tp1base, shiftX);   // port: a mod's big room
            ExtBgTile[] cl = layer < 2 && extBgTiles != null ? ColorTileRow(layer, bglayer, yy, shiftX) : null;   // port: mods' tiles
            int crow = yy & 7;
            int tileadr = bgLayer[layer].tileAdr;
            int tileadr1 = tileadr + 7 - (yy & 0x7);
            int tileadr0 = tileadr + (yy & 0x7);

            for (int windex = 0; windex < win.nr; windex++)
            {
                if ((win.bits & (1 << windex)) != 0)
                    continue;
                int x = (int)((uint)(win.edges[windex] + shiftX + bglayer.hScroll));
                int w = win.edges[windex + 1] - win.edges[windex];
                int dstzBase = win.edges[windex] + kPpuExtraLeftRight;
                ushort[] dstz = bgBuffers[subIdx];

                int tpIdx = (x >> 8) & 1;
                int tp = (tpIdx == 0 ? tp0base : tp1base) + ((x >> 3) & 0x1f);
                int tp_last = (tpIdx == 0 ? tp0base : tp1base) + 31;
                int tp_nextBase = (tpIdx == 0 ? tp1base : tp0base);
                int tp_next = tp_nextBase;
                int li = ext ? ((extWorldLeft + shiftX + win.edges[windex]) >> 3) - extFirst : 0;   // port: extended tilemap
                int cti = cl != null ? ((colorWorldLeft + shiftX + win.edges[windex]) >> 3) - colorFirst : 0;

                // Handle clipped pixels on left side
                if ((x & 7) != 0)
                {
                    int curw = IntMin(8 - (x & 7), w);
                    w -= curw;
                    uint tile = ext && (uint)li < (uint)extLineLen ? extLine[li] : vram[tp & 0x7fff];
                    AreaBank bk = ext && (uint)li < (uint)extLineLen ? extBankLine[li] : null;   // port: the open world, another area's graphics
                    int bw = bk != null ? extBankBlendLine[li] : 0;
                    li++;
                    // NEXT_TP
                    if (tp != tp_last) tp += 1;
                    else { tp = tp_next; tp_next = tp_last - 31; tp_last = tp + 31; }
                    ExtBgTile ct0 = cl != null && (uint)cti < (uint)extLineLen ? cl[cti] : null;
                    cti++;
                    if (ct0 != null)
                    {
                        DrawColorTile(ct0, crow, x & 7, curw, ct0.High ? zhi : zlo, dstz, dstzBase, subIdx);
                        dstzBase += curw;
                        goto middle;
                    }
                    if (bk != null && tile != ExtNone)
                    {
                        DrawBankTile(bk, bw, tile, tileadr0, tileadr1, x & 7, curw, zhi, zlo, dstz, dstzBase, subIdx);
                        dstzBase += curw;
                        goto middle;
                    }

                    int ta = (tile & 0x8000) != 0 ? tileadr1 : tileadr0;
                    ushort z = (tile & 0x2000) != 0 ? zhi : zlo;
                    int vramIdx = ((ta) + (int)(tile & 0x3ff) * 16) & 0x7fff;
                    uint bits = ext && tile == ExtNone ? 0 : (uint)(vram[vramIdx] | (vram[(vramIdx + 8) & 0x7fff] << 16));   // (port: ExtNone, nothing there)
                    if (bits != 0)
                    {
                        int palOff = (int)((tile & 0x1c00) >> 6);
                        z = (ushort)(z + palOff);
                        if ((tile & 0x4000) != 0)
                        {
                            bits >>= (x & 7);
                            for (int ci = 0; ci < curw; ci++)
                            {
                                int pixel = (int)((bits >> 0) & 1 | (bits >> 7) & 2 | (bits >> 14) & 4 | (bits >> 21) & 8);
                                if ((bits & 0x01010101) != 0 && z > dstz[dstzBase])
                                    dstz[dstzBase] = (ushort)(z + pixel);
                                bits >>= 1;
                                dstzBase++;
                            }
                        }
                        else
                        {
                            bits <<= (x & 7);
                            for (int ci = 0; ci < curw; ci++)
                            {
                                int pixel = (int)((bits >> 7) & 1 | (bits >> 14) & 2 | (bits >> 21) & 4 | (bits >> 28) & 8);
                                if ((bits & 0x80808080) != 0 && z > dstz[dstzBase])
                                    dstz[dstzBase] = (ushort)(z + pixel);
                                bits <<= 1;
                                dstzBase++;
                            }
                        }
                    }
                    else
                    {
                        dstzBase += curw;
                    }
                }
                // Handle full tiles in the middle
            middle:
                while (w >= 8)
                {
                    uint tile = ext && (uint)li < (uint)extLineLen ? extLine[li] : vram[tp & 0x7fff];
                    AreaBank bk = ext && (uint)li < (uint)extLineLen ? extBankLine[li] : null;   // port: the open world, another area's graphics
                    int bw = bk != null ? extBankBlendLine[li] : 0;
                    li++;
                    // NEXT_TP
                    if (tp != tp_last) tp += 1;
                    else { tp = tp_next; tp_next = tp_last - 31; tp_last = tp + 31; }
                    ExtBgTile ct = cl != null && (uint)cti < (uint)extLineLen ? cl[cti] : null;
                    cti++;
                    if (ct != null)
                    {
                        DrawColorTile(ct, crow, 0, 8, ct.High ? zhi : zlo, dstz, dstzBase, subIdx);
                        dstzBase += 8;
                        w -= 8;
                        continue;
                    }
                    if (bk != null && tile != ExtNone)
                    {
                        DrawBankTile(bk, bw, tile, tileadr0, tileadr1, 0, 8, zhi, zlo, dstz, dstzBase, subIdx);
                        dstzBase += 8;
                        w -= 8;
                        continue;
                    }

                    int ta = (tile & 0x8000) != 0 ? tileadr1 : tileadr0;
                    ushort z = (tile & 0x2000) != 0 ? zhi : zlo;
                    int vramIdx = ((ta) + (int)(tile & 0x3ff) * 16) & 0x7fff;
                    uint bits = ext && tile == ExtNone ? 0 : (uint)(vram[vramIdx] | (vram[(vramIdx + 8) & 0x7fff] << 16));   // (port: ExtNone, nothing there)
                    if (bits != 0)
                    {
                        int palOff = (int)((tile & 0x1c00) >> 6);
                        z = (ushort)(z + palOff);
                        if ((tile & 0x4000) != 0)
                        {
                            for (int i = 0; i < 8; i++)
                            {
                                int pixel = (int)((bits >> i) & 1 | (bits >> (7 + i)) & 2 | (bits >> (14 + i)) & 4 | (bits >> (21 + i)) & 8);
                                if ((bits & (0x01010101u << i)) != 0 && z > dstz[dstzBase + i])
                                    dstz[dstzBase + i] = (ushort)(z + pixel);
                            }
                        }
                        else
                        {
                            for (int i = 0; i < 8; i++)
                            {
                                int pixel = (int)((bits >> (7 - i)) & 1 | (bits >> (14 - i)) & 2 | (bits >> (21 - i)) & 4 | (bits >> (28 - i)) & 8);
                                if ((bits & (0x80808080u >> i)) != 0 && z > dstz[dstzBase + i])
                                    dstz[dstzBase + i] = (ushort)(z + pixel);
                            }
                        }
                    }
                    dstzBase += 8;
                    w -= 8;
                }
                // Handle remaining clipped part
                if (w > 0)
                {
                    uint tile = ext && (uint)li < (uint)extLineLen ? extLine[li] : vram[tp & 0x7fff];
                    AreaBank bk = ext && (uint)li < (uint)extLineLen ? extBankLine[li] : null;   // port: the open world, another area's graphics
                    int bw = bk != null ? extBankBlendLine[li] : 0;
                    li++;
                    ExtBgTile ct1 = cl != null && (uint)cti < (uint)extLineLen ? cl[cti] : null;
                    if (ct1 != null)
                    {
                        DrawColorTile(ct1, crow, 0, w, ct1.High ? zhi : zlo, dstz, dstzBase, subIdx);
                        continue;
                    }
                    if (bk != null && tile != ExtNone)
                    {
                        DrawBankTile(bk, bw, tile, tileadr0, tileadr1, 0, w, zhi, zlo, dstz, dstzBase, subIdx);
                        continue;
                    }
                    int ta = (tile & 0x8000) != 0 ? tileadr1 : tileadr0;
                    ushort z = (tile & 0x2000) != 0 ? zhi : zlo;
                    int vramIdx = ((ta) + (int)(tile & 0x3ff) * 16) & 0x7fff;
                    uint bits = ext && tile == ExtNone ? 0 : (uint)(vram[vramIdx] | (vram[(vramIdx + 8) & 0x7fff] << 16));   // (port: ExtNone, nothing there)
                    if (bits != 0)
                    {
                        int palOff = (int)((tile & 0x1c00) >> 6);
                        z = (ushort)(z + palOff);
                        if ((tile & 0x4000) != 0)
                        {
                            for (int ci = 0; ci < w; ci++)
                            {
                                int pixel = (int)((bits >> 0) & 1 | (bits >> 7) & 2 | (bits >> 14) & 4 | (bits >> 21) & 8);
                                if ((bits & 0x01010101) != 0 && z > dstz[dstzBase])
                                    dstz[dstzBase] = (ushort)(z + pixel);
                                bits >>= 1;
                                dstzBase++;
                            }
                        }
                        else
                        {
                            for (int ci = 0; ci < w; ci++)
                            {
                                int pixel = (int)((bits >> 7) & 1 | (bits >> 14) & 2 | (bits >> 21) & 4 | (bits >> 28) & 8);
                                if ((bits & 0x80808080) != 0 && z > dstz[dstzBase])
                                    dstz[dstzBase] = (ushort)(z + pixel);
                                bits <<= 1;
                                dstzBase++;
                            }
                        }
                    }
                }
            }
        }

        private void DrawBackground_2bpp(int y, bool sub, int layer, ushort zhi, ushort zlo)
        {
            int subIdx = sub ? 1 : 0;
            if (!IsScreenEnabled(subIdx, layer))
                return;
            PpuWindows win = GetWindows(subIdx, layer);
            BgLayer bglayer = bgLayer[layer];
            int shiftX = ShiftX(layer);
            int yy = y - ShiftY(layer) + bglayer.vScroll;
            int sc_offs = bglayer.tilemapAdr + (((yy >> 3) & 0x1f) << 5);
            if ((yy & 0x100) != 0 && bglayer.tilemapHigher)
                sc_offs += bglayer.tilemapWider ? 0x800 : 0x400;
            int tp0base = sc_offs & 0x7fff;
            int tp1base = (sc_offs + (bglayer.tilemapWider ? 0x400 : 0)) & 0x7fff;
            int tileadr = bgLayer[layer].tileAdr;
            int tileadr1 = tileadr + 7 - (yy & 0x7);
            int tileadr0 = tileadr + (yy & 0x7);

            for (int windex = 0; windex < win.nr; windex++)
            {
                if ((win.bits & (1 << windex)) != 0)
                    continue;
                int x = (int)((uint)(win.edges[windex] + shiftX + bglayer.hScroll));
                int w = win.edges[windex + 1] - win.edges[windex];
                int dstzBase = win.edges[windex] + kPpuExtraLeftRight;
                ushort[] dstz = bgBuffers[subIdx];

                int tpIdx = (x >> 8) & 1;
                int tp = (tpIdx == 0 ? tp0base : tp1base) + ((x >> 3) & 0x1f);
                int tp_last = (tpIdx == 0 ? tp0base : tp1base) + 31;
                int tp_next = (tpIdx == 0 ? tp1base : tp0base);

                // Handle clipped pixels on left side
                if ((x & 7) != 0)
                {
                    int curw = IntMin(8 - (x & 7), w);
                    w -= curw;
                    uint tile = vram[tp & 0x7fff];
                    if (tp != tp_last) tp += 1;
                    else { tp = tp_next; tp_next = tp_last - 31; tp_last = tp + 31; }

                    int ta = (tile & 0x8000) != 0 ? tileadr1 : tileadr0;
                    ushort z = (tile & 0x2000) != 0 ? zhi : zlo;
                    uint bits = Row2bpp(ta + (int)(tile & 0x3ff) * 8);
                    if (bits != 0)
                    {
                        int palOff = (int)((tile & 0x1c00) >> 8);
                        z = (ushort)(z + palOff);
                        if ((tile & 0x4000) != 0)
                        {
                            bits >>= (x & 7);
                            for (int ci = 0; ci < curw; ci++)
                            {
                                int pixel = (int)((bits >> 0) & 1 | (bits >> 7) & 2);
                                if (pixel != 0 && z > dstz[dstzBase])
                                    dstz[dstzBase] = (ushort)(z + pixel);
                                bits >>= 1;
                                dstzBase++;
                            }
                        }
                        else
                        {
                            bits <<= (x & 7);
                            for (int ci = 0; ci < curw; ci++)
                            {
                                int pixel = (int)((bits >> 7) & 1 | (bits >> 14) & 2);
                                if (pixel != 0 && z > dstz[dstzBase])
                                    dstz[dstzBase] = (ushort)(z + pixel);
                                bits <<= 1;
                                dstzBase++;
                            }
                        }
                    }
                    else
                    {
                        dstzBase += curw;
                    }
                }
                // Handle full tiles in the middle
                while (w >= 8)
                {
                    uint tile = vram[tp & 0x7fff];
                    if (tp != tp_last) tp += 1;
                    else { tp = tp_next; tp_next = tp_last - 31; tp_last = tp + 31; }

                    int ta = (tile & 0x8000) != 0 ? tileadr1 : tileadr0;
                    ushort z = (tile & 0x2000) != 0 ? zhi : zlo;
                    uint bits = Row2bpp(ta + (int)(tile & 0x3ff) * 8);
                    if (bits != 0)
                    {
                        int palOff = (int)((tile & 0x1c00) >> 8);
                        z = (ushort)(z + palOff);
                        if ((tile & 0x4000) != 0)
                        {
                            for (int i = 0; i < 8; i++)
                            {
                                int pixel = (int)((bits >> i) & 1 | (bits >> (7 + i)) & 2);
                                if (pixel != 0 && z > dstz[dstzBase + i])
                                    dstz[dstzBase + i] = (ushort)(z + pixel);
                            }
                        }
                        else
                        {
                            for (int i = 0; i < 8; i++)
                            {
                                int pixel = (int)((bits >> (7 - i)) & 1 | (bits >> (14 - i)) & 2);
                                if (pixel != 0 && z > dstz[dstzBase + i])
                                    dstz[dstzBase + i] = (ushort)(z + pixel);
                            }
                        }
                    }
                    dstzBase += 8;
                    w -= 8;
                }
                // Handle remaining clipped part
                if (w > 0)
                {
                    uint tile = vram[tp & 0x7fff];
                    int ta = (tile & 0x8000) != 0 ? tileadr1 : tileadr0;
                    ushort z = (tile & 0x2000) != 0 ? zhi : zlo;
                    uint bits = Row2bpp(ta + (int)(tile & 0x3ff) * 8);
                    if (bits != 0)
                    {
                        int palOff = (int)((tile & 0x1c00) >> 8);
                        z = (ushort)(z + palOff);
                        if ((tile & 0x4000) != 0)
                        {
                            for (int ci = 0; ci < w; ci++)
                            {
                                int pixel = (int)((bits >> 0) & 1 | (bits >> 7) & 2);
                                if (pixel != 0 && z > dstz[dstzBase])
                                    dstz[dstzBase] = (ushort)(z + pixel);
                                bits >>= 1;
                                dstzBase++;
                            }
                        }
                        else
                        {
                            for (int ci = 0; ci < w; ci++)
                            {
                                int pixel = (int)((bits >> 7) & 1 | (bits >> 14) & 2);
                                if (pixel != 0 && z > dstz[dstzBase])
                                    dstz[dstzBase] = (ushort)(z + pixel);
                                bits <<= 1;
                                dstzBase++;
                            }
                        }
                    }
                }
            }
        }

        private void DrawBackground_4bpp_mosaic(int y, bool sub, int layer, ushort zhi, ushort zlo)
        {
            int subIdx = sub ? 1 : 0;
            if (!IsScreenEnabled(subIdx, layer))
                return;
            PpuWindows win = GetWindows(subIdx, layer);
            BgLayer bglayer = bgLayer[layer];
            int shiftX = ShiftX(layer);
            int yy = mosaicModulo[y] - ShiftY(layer) + bglayer.vScroll;
            int sc_offs = bglayer.tilemapAdr + (((yy >> 3) & 0x1f) << 5);
            if ((yy & 0x100) != 0 && bglayer.tilemapHigher)
                sc_offs += bglayer.tilemapWider ? 0x800 : 0x400;
            int tp0base = sc_offs & 0x7fff;
            int tp1base = (sc_offs + (bglayer.tilemapWider ? 0x400 : 0)) & 0x7fff;
            bool ext = layer == extLayer && extTileSource != null && bglayer.tilemapWider && PatchExtRow(bglayer, yy, tp0base, tp1base, shiftX)
                || layer < 2 && roomTileSource != null && bglayer.tilemapWider && PatchRoomRow(layer, bglayer, yy, tp0base, tp1base, shiftX);   // port: a mod's big room
            int tileadr = bgLayer[layer].tileAdr;
            int tileadr1 = tileadr + 7 - (yy & 0x7);
            int tileadr0 = tileadr + (yy & 0x7);

            for (int windex = 0; windex < win.nr; windex++)
            {
                if ((win.bits & (1 << windex)) != 0)
                    continue;
                int sx = win.edges[windex];
                int dstzBase = sx + kPpuExtraLeftRight;
                int dstzEnd = win.edges[windex + 1] + kPpuExtraLeftRight;
                ushort[] dstz = bgBuffers[subIdx];
                int x = (int)((uint)(sx + shiftX + bglayer.hScroll));
                int tpIdx = (x >> 8) & 1;
                int tp = (tpIdx == 0 ? tp0base : tp1base) + ((x >> 3) & 0x1f);
                int tp_last = (tpIdx == 0 ? tp0base : tp1base) + 31;
                int tp_next = (tpIdx == 0 ? tp1base : tp0base);
                int li = ext ? ((extWorldLeft + shiftX + sx) >> 3) - extFirst : 0;   // port: extended tilemap
                x &= 7;
                // (port: left of the SNES screen, sx < 0, its own place in the mosaic's block - the table starts at 0 -
                // not the first pixel's: the wide picture's left columns streaked)
                int w = sx < 0 ? mosaicSize - (((sx % mosaicSize) + mosaicSize) % mosaicSize)
                              : mosaicSize - (sx - mosaicModulo[sx >= kPpuXPixels ? kPpuXPixels - 1 : sx]);
                do
                {
                    w = IntMin(w, dstzEnd - dstzBase);
                    uint tile = ext && (uint)li < (uint)extLineLen ? extLine[li] : vram[tp & 0x7fff];
                    int ta = (tile & 0x8000) != 0 ? tileadr1 : tileadr0;
                    ushort z = (tile & 0x2000) != 0 ? zhi : zlo;
                    int vramIdx = ((ta) + (int)(tile & 0x3ff) * 16) & 0x7fff;
                    uint bits = ext && tile == ExtNone ? 0 : (uint)(vram[vramIdx] | (vram[(vramIdx + 8) & 0x7fff] << 16));   // (port: ExtNone, nothing there)
                    int pixel;
                    if ((tile & 0x4000) != 0)
                    {
                        bits >>= x;
                        pixel = (int)((bits) & 1 | (bits >> 7) & 2 | (bits >> 14) & 4 | (bits >> 21) & 8);
                    }
                    else
                    {
                        bits <<= x;
                        pixel = (int)((bits >> 7) & 1 | (bits >> 14) & 2 | (bits >> 21) & 4 | (bits >> 28) & 8);
                    }
                    if (pixel != 0)
                    {
                        pixel += (int)((tile & 0x1c00) >> 6);
                        for (int i = 0; i < w; i++)
                        {
                            if (z > dstz[dstzBase + i])
                                dstz[dstzBase + i] = (ushort)(pixel + z);
                        }
                    }
                    dstzBase += w;
                    x += w;
                    for (; x >= 8; x -= 8)
                    {
                        if (tp != tp_last) tp += 1; else tp = tp_next;
                        li++;
                    }
                    w = mosaicSize;
                } while (dstzEnd - dstzBase != 0);
            }
        }

        private void DrawBackground_2bpp_mosaic(int y, bool sub, int layer, ushort zhi, ushort zlo)
        {
            int subIdx = sub ? 1 : 0;
            if (!IsScreenEnabled(subIdx, layer))
                return;
            PpuWindows win = GetWindows(subIdx, layer);
            BgLayer bglayer = bgLayer[layer];
            int shiftX = ShiftX(layer);
            int yy = mosaicModulo[y] - ShiftY(layer) + bglayer.vScroll;
            int sc_offs = bglayer.tilemapAdr + (((yy >> 3) & 0x1f) << 5);
            if ((yy & 0x100) != 0 && bglayer.tilemapHigher)
                sc_offs += bglayer.tilemapWider ? 0x800 : 0x400;
            int tp0base = sc_offs & 0x7fff;
            int tp1base = (sc_offs + (bglayer.tilemapWider ? 0x400 : 0)) & 0x7fff;
            int tileadr = bgLayer[layer].tileAdr;
            int tileadr1 = tileadr + 7 - (yy & 0x7);
            int tileadr0 = tileadr + (yy & 0x7);

            for (int windex = 0; windex < win.nr; windex++)
            {
                if ((win.bits & (1 << windex)) != 0)
                    continue;
                int sx = win.edges[windex];
                int dstzBase = sx + kPpuExtraLeftRight;
                int dstzEnd = win.edges[windex + 1] + kPpuExtraLeftRight;
                ushort[] dstz = bgBuffers[subIdx];
                int x = (int)((uint)(sx + shiftX + bglayer.hScroll));
                int tpIdx = (x >> 8) & 1;
                int tp = (tpIdx == 0 ? tp0base : tp1base) + ((x >> 3) & 0x1f);
                int tp_last = (tpIdx == 0 ? tp0base : tp1base) + 31;
                int tp_next = (tpIdx == 0 ? tp1base : tp0base);
                x &= 7;
                // (port: left of the SNES screen, sx < 0, its own place in the mosaic's block - the table starts at 0 -
                // not the first pixel's: the wide picture's left columns streaked)
                int w = sx < 0 ? mosaicSize - (((sx % mosaicSize) + mosaicSize) % mosaicSize)
                              : mosaicSize - (sx - mosaicModulo[sx >= kPpuXPixels ? kPpuXPixels - 1 : sx]);
                do
                {
                    w = IntMin(w, dstzEnd - dstzBase);
                    uint tile = vram[tp & 0x7fff];
                    int ta = (tile & 0x8000) != 0 ? tileadr1 : tileadr0;
                    ushort z = (tile & 0x2000) != 0 ? zhi : zlo;
                    uint bits = Row2bpp(ta + (int)(tile & 0x3ff) * 8);
                    int pixel;
                    if ((tile & 0x4000) != 0)
                    {
                        bits >>= x;
                        pixel = (int)((bits) & 1 | (bits >> 7) & 2);
                    }
                    else
                    {
                        bits <<= x;
                        pixel = (int)((bits >> 7) & 1 | (bits >> 14) & 2);
                    }
                    if (pixel != 0)
                    {
                        pixel += (int)((tile & 0x1c00) >> 8);
                        for (int i = 0; i < w; i++)
                        {
                            if (z > dstz[dstzBase + i])
                                dstz[dstzBase + i] = (ushort)(pixel + z);
                        }
                    }
                    dstzBase += w;
                    x += w;
                    for (; x >= 8; x -= 8)
                    {
                        if (tp != tp_last) tp += 1; else tp = tp_next;
                    }
                    w = mosaicSize;
                } while (dstzEnd - dstzBase != 0);
            }
        }

        private void DrawSprites(int y, int sub, bool clear_backdrop)
        {
            int layer = 4;
            int subIdx = sub;
            if (!IsScreenEnabled(subIdx, layer))
                return;
            PpuWindows win = GetWindows(subIdx, layer);
            for (int windex = 0; windex < win.nr; windex++)
            {
                if ((win.bits & (1 << windex)) != 0)
                    continue;
                int left = win.edges[windex];
                int width = win.edges[windex + 1] - left;
                int srcBase = left + kPpuExtraLeftRight;
                int dstBase = left + kPpuExtraLeftRight;
                if (clear_backdrop)
                {
                    Array.Copy(objBuffer, srcBase, bgBuffers[subIdx], dstBase, width);
                }
                else
                {
                    for (int i = 0; i < width; i++)
                    {
                        if (objBuffer[srcBase + i] > bgBuffers[subIdx][dstBase + i])
                            bgBuffers[subIdx][dstBase + i] = objBuffer[srcBase + i];
                    }
                }
            }
        }

        private void DrawBackground_mode7(int y, bool sub, ushort z)
        {
            int layer = 0;
            int subIdx = sub ? 1 : 0;
            if (!IsScreenEnabled(subIdx, layer))
                return;
            PpuWindows win = GetWindows(subIdx, layer);

            int hScroll = (short)(m7matrix[6] << 3) >> 3;
            int vScroll = (short)(m7matrix[7] << 3) >> 3;
            int xCenter = (short)(m7matrix[4] << 3) >> 3;
            int yCenter = (short)(m7matrix[5] << 3) >> 3;
            int clippedH = hScroll - xCenter;
            int clippedV = vScroll - yCenter;
            clippedH = (clippedH & 0x2000) != 0 ? (clippedH | ~1023) : (clippedH & 1023);
            clippedV = (clippedV & 0x2000) != 0 ? (clippedV | ~1023) : (clippedV & 1023);
            bool mosaic_enabled = IsMosaicEnabled(0);
            if (mosaic_enabled)
                y = mosaicModulo[y];
            uint ry = m7yFlip ? (uint)(255 - y) : (uint)y;
            uint m7startXLocal = (uint)((m7matrix[0] * clippedH & ~63) + (m7matrix[1] * (int)ry & ~63) +
                (m7matrix[1] * clippedV & ~63) + (xCenter << 8));
            uint m7startYLocal = (uint)((m7matrix[2] * clippedH & ~63) + (m7matrix[3] * (int)ry & ~63) +
                (m7matrix[3] * clippedV & ~63) + (yCenter << 8));

            for (int windex = 0; windex < win.nr; windex++)
            {
                if ((win.bits & (1 << windex)) != 0)
                    continue;
                int x = win.edges[windex], x2 = win.edges[windex + 1];
                int dstzBase = x + kPpuExtraLeftRight;
                int dstzEnd = x2 + kPpuExtraLeftRight;
                ushort[] dstzBuf = bgBuffers[subIdx];
                uint rx = m7xFlip ? (uint)(255 - x) : (uint)x;
                uint xpos = m7startXLocal + (uint)(m7matrix[0] * (int)rx);
                uint ypos = m7startYLocal + (uint)(m7matrix[2] * (int)rx);
                uint dx = m7xFlip ? (uint)(-m7matrix[0]) : (uint)m7matrix[0];
                uint dy = m7xFlip ? (uint)(-m7matrix[2]) : (uint)m7matrix[2];
                uint outside_value = m7largeField ? 0x3ffffu : 0xffffffff;
                bool char_fill = m7charFill;

                if (mosaic_enabled)
                {
                    int w = mosaicSize - (x - mosaicModulo[x < 0 ? 0 : (x >= kPpuXPixels ? kPpuXPixels - 1 : x)]);
                    int curIdx = dstzBase;
                    do
                    {
                        w = IntMin(w, dstzEnd - curIdx);
                        int tileVal;
                        if ((xpos | ypos) > outside_value)
                        {
                            if (!char_fill) { xpos += dx * (uint)w; ypos += dy * (uint)w; curIdx += w; w = mosaicSize; continue; }
                            tileVal = 0;
                        }
                        else
                        {
                            tileVal = vram[(ypos >> 11 & 0x7f) * 128 + (xpos >> 11 & 0x7f)] & 0xff;
                            if (m7Tiles != null && Mode7TilePixel(xpos >> 8, ypos >> 8) is var mp && (mp & 0x8000) != 0)
                            {
                                for (int i = 0; i < w; i++) { dstzBuf[curIdx + i] = (ushort)(z & 0xff00); extBgColor[subIdx][curIdx + i] = (ushort)(mp & 0x7fff); }
                                xpos += dx * (uint)w; ypos += dy * (uint)w; curIdx += w; w = mosaicSize;
                                continue;
                            }
                        }
                        byte pixel = (byte)(vram[tileVal * 64 + (ypos >> 8 & 7) * 8 + (xpos >> 8 & 7)] >> 8);
                        if (pixel != 0)
                        {
                            for (int i = 0; i < w; i++)
                                dstzBuf[curIdx + i] = (ushort)(pixel + z);
                        }
                        xpos += dx * (uint)w;
                        ypos += dy * (uint)w;
                        curIdx += w;
                        w = mosaicSize;
                    } while (dstzEnd - curIdx != 0);
                }
                else
                {
                    for (int curIdx = dstzBase; curIdx < dstzEnd; curIdx++)
                    {
                        int tileVal;
                        if ((xpos | ypos) > outside_value)
                        {
                            if (!char_fill) { xpos += dx; ypos += dy; continue; }
                            tileVal = 0;
                        }
                        else
                        {
                            tileVal = vram[(ypos >> 11 & 0x7f) * 128 + (xpos >> 11 & 0x7f)] & 0xff;
                            if (m7Tiles != null && Mode7TilePixel(xpos >> 8, ypos >> 8) is var mp && (mp & 0x8000) != 0)
                            {
                                dstzBuf[curIdx] = (ushort)(z & 0xff00);   // index 0: a true color pixel (IsColorTilePixel)
                                extBgColor[subIdx][curIdx] = (ushort)(mp & 0x7fff);
                                xpos += dx; ypos += dy;
                                continue;
                            }
                        }
                        byte pixel = (byte)(vram[tileVal * 64 + (ypos >> 8 & 7) * 8 + (xpos >> 8 & 7)] >> 8);
                        if (pixel != 0)
                            dstzBuf[curIdx] = (ushort)(pixel + z);
                        xpos += dx;
                        ypos += dy;
                    }
                }
            }
        }

        public void SetMode7PerspectiveCorrection(int low, int high)
        {
            mode7PerspectiveLow = low != 0 ? 1.0f / low : 0.0f;
            mode7PerspectiveHigh = 1.0f / high;
        }

        /// <summary>
        /// Port customisation (extended tilemap): source of tilemap entries for the parts of the picture outside
        /// the 256x224 SNES screen, where the 512x512 VRAM tilemap only holds stale or wrapped tiles.
        /// Called with world pixel coordinates; returns the tilemap entry or -1 to keep the VRAM one.
        /// </summary>
        public delegate int TileSource(int worldX, int worldY);
        public TileSource extTileSource;
        public int extLayer = 1;              // BG2, the overworld map layer
        public int extWorldX, extWorldY;      // world position of the game's BG2 scroll this frame
        public bool extCoreToo;               // the open world (ZeldaGame/Extensions/OpenWorld.cs): extTileSource inside the SNES screen too

        /// <summary>
        /// Port (the open world): another overworld area's graphics, as the console's video memory would hold them were
        /// Link there - its own background tiles (VRAM words 0x2C00-0x3BFF), its sprite set (0x5000-0x5FFF) and its 256
        /// colors. The view draws the neighbours' ground and enemies with them.
        /// </summary>
        public sealed class AreaBank
        {
            public const int BgFirst = 0x2c00, BgWords = 0x1000, ObjFirst = 0x5000, ObjWords = 0x1000;
            public ushort[] BgChars = new ushort[BgWords];
            public ushort[] ObjChars = new ushort[ObjWords];
            /// <summary>Optional (a sprite's own graphics): VRAM words 0x4400-0x4FFF too, the misc sheet and sheets 6, 7.</summary>
            public ushort[] LowChars;
            public const int LowFirst = 0x4400, LowWords = 0x0c00;
            public ushort[] Colors = new ushort[256];               // BGR555
            public bool[] Kept = new bool[256];                     // colors the area's palettes do not load: the game's own (CGRAM) on the ground
            /// <summary>Its background tiles that Link's area has too: only they take that area's colors near its border
            /// (<see cref="extBankBlend"/>). The palette of another picture holds other things' colors there: a hedge
            /// would turn as blue as the river.</summary>
            public bool[] Shared = new bool[BgWords / 16];
            public ushort[][] ObjRows = new ushort[8][];             // the sprite palettes as true colors (| 0x8000)
            public void MakeRows()
            {
                for (int r = 0; r < 8; r++)
                {
                    var row = ObjRows[r] = new ushort[16];
                    for (int i = 1; i < 16; i++)
                        row[i] = (ushort)(Colors[0x80 + r * 16 + i] | 0x8000);
                }
            }
        }
        public delegate AreaBank BankSource(int worldX, int worldY);
        /// <summary>The bank of the area at a world place (null: the console's video memory, Link's area).</summary>
        public BankSource extBankSource;
        /// <summary>
        /// How much a bank's background takes the colors the game shows (Link's area's) at a world place, 0-256: 256 at
        /// the border with Link's area, down to 0 farther in, so two areas' colors never meet on a hard line.
        /// </summary>
        public delegate int BankBlendSource(int worldX, int worldY);
        public BankBlendSource extBankBlend;
        private readonly int[] extBankBlendLine = new int[extLineLen];
        /// <summary>The background's colors as the game shows its own this frame (a fade, a mod's tint: ZeldaGame.PaletteFade):
        /// BGR555 to BGR555, null as they are. For the colors the game does not hold: another area's background.</summary>
        public ushort[] bankLut;
        /// <summary>The same for the sprites' colors: the mods' pictures, a mod's look of Link, another area's sprites.</summary>
        public ushort[] objFadeLut;
        private readonly AreaBank[] extBankLine = new AreaBank[extLineLen];
        /// <summary>Each OAM entry's sprite set when not the video memory's (another area's, a sprite's own graphics):
        /// uploaded with the OAM at the NMI (ZeldaGame.Sprite.UploadOamBanks), null for the others.</summary>
        public readonly AreaBank[] oamBank = new AreaBank[128];

        private ushort BankColor(ushort c) => bankLut != null ? bankLut[c & 0x7fff] : (ushort)(c & 0x7fff);
        private ushort ObjColor(ushort c) => objFadeLut != null ? objFadeLut[c & 0x7fff] : (ushort)(c & 0x7fff);

        // a + (b - a) * w / 256 on each channel (BGR555)
        private static ushort BlendColor(ushort a, ushort b, int w)
        {
            int r = (a & 31) + (((b & 31) - (a & 31)) * w >> 8);
            int g = (a >> 5 & 31) + (((b >> 5 & 31) - (a >> 5 & 31)) * w >> 8);
            int bl = (a >> 10 & 31) + (((b >> 10 & 31) - (a >> 10 & 31)) * w >> 8);
            return (ushort)(r | g << 5 | bl << 10);
        }

        /// <summary>
        /// Port: the 64 colors (BGR555 | 0x8000; 0: transparent) of BG1's (layer 0) or BG2's (1) tile at a world place,
        /// on the picture or past its edges, as the lines draw it: the extended tilemaps' entries, the neighbours' own
        /// graphics, the mods' tiles. False where nothing is known of the place. (The HD water: the shore goes on past
        /// the picture.)
        /// </summary>
        public bool TileColorsAt(int layer, int wx, int wy, ushort[] colors)
        {
            ExtBgTile mods = null;
            extBgTiles?[layer]?.TryGetValue(ExtBgKey(wx >> 3, wy >> 3), out mods);
            if (mods != null)
            {
                mods.Pixels.CopyTo(colors, 0);
                return true;
            }
            var map = bgLayer[layer];
            int tile;
            AreaBank bank = null;
            if (layer == extLayer && extTileSource != null)
            {
                tile = extTileSource(wx, wy);
                if (tile < 0)
                    return false;
                bank = extBankSource?.Invoke(wx, wy);
            }
            else
            {
                tile = roomTileSource != null ? roomTileSource(layer, wx, wy) : -1;
                if (tile < 0)
                {
                    int at = map.tilemapAdr + (wy >> 3 & 31) * 32 + (wx >> 3 & 31);
                    if ((wx & 0x100) != 0 && map.tilemapWider)
                        at += 0x400;
                    if ((wy & 0x100) != 0 && map.tilemapHigher)
                        at += map.tilemapWider ? 0x800 : 0x400;
                    tile = vram[at & 0x7fff];
                }
            }
            if (tile == ExtNone)
            {
                Array.Clear(colors, 0, 64);
                return true;
            }
            int blend = bank != null && extBankBlend != null ? extBankBlend((wx & ~7) + 4, wy) : 0;
            int pal = (tile & 0x1c00) >> 6;
            for (int row = 0; row < 8; row++)
            {
                int vi = (map.tileAdr + (tile & 0x3ff) * 16 + ((tile & 0x8000) != 0 ? 7 - row : row)) & 0x7fff;
                int bi = vi - AreaBank.BgFirst;
                if (bank != null && (uint)bi < AreaBank.BgWords && !bank.Shared[bi >> 4])
                    blend = 0;
                uint bits = bank != null && (uint)bi < AreaBank.BgWords - 8
                    ? (uint)(bank.BgChars[bi] | (bank.BgChars[bi + 8] << 16))
                    : (uint)(vram[vi] | (vram[(vi + 8) & 0x7fff] << 16));
                for (int i = 0; i < 8; i++)
                {
                    uint b = bits >> ((tile & 0x4000) != 0 ? i : 7 - i);
                    int pixel = (int)((b & 1) | (b >> 7) & 2 | (b >> 14) & 4 | (b >> 21) & 8);
                    int ci = (pal + pixel) & 0xff;
                    ushort own = (ushort)(cgram[ci] & 0x7fff);
                    if (bank != null && !bank.Kept[ci])
                        own = blend == 0 ? BankColor(bank.Colors[ci]) : BlendColor(BankColor(bank.Colors[ci]), own, blend);
                    colors[row * 8 + i] = pixel == 0 ? (ushort)0 : (ushort)(own | 0x8000);
                }
            }
            return true;
        }

        // One 8-pixel row of a background tile from an area bank, drawn as true colors (as DrawColorTile).
        private void DrawBankTile(AreaBank bank, int blend, uint tile, int tileadr0, int tileadr1, int col0, int count, ushort zhi, ushort zlo,
                                  ushort[] dstz, int dst, int screen)
        {
            int ta = (tile & 0x8000) != 0 ? tileadr1 : tileadr0;
            int vi = (ta + (int)(tile & 0x3ff) * 16) & 0x7fff;
            int bi = vi - AreaBank.BgFirst;
            if ((uint)bi < AreaBank.BgWords && !bank.Shared[bi >> 4])
                blend = 0;
            uint bits = (uint)bi < AreaBank.BgWords - 8
                ? (uint)(bank.BgChars[bi] | (bank.BgChars[bi + 8] << 16))
                : (uint)(vram[vi] | (vram[(vi + 8) & 0x7fff] << 16));
            if (bits == 0)
                return;
            ushort z = (tile & 0x2000) != 0 ? zhi : zlo;
            int pal = (int)((tile & 0x1c00) >> 6);
            var colors = extBgColor[screen];
            bool flip = (tile & 0x4000) != 0;
            for (int i = 0; i < count; i++, dst++)
            {
                int c = col0 + i;
                int sh = flip ? c : 7 - c;
                uint b = bits >> sh;
                int pixel = (int)((b & 1) | (b >> 7) & 2 | (b >> 14) & 4 | (b >> 21) & 8);
                if (pixel != 0 && z > dstz[dst])
                {
                    dstz[dst] = z;
                    int ci = (pal + pixel) & 0xff;
                    ushort own = bank.Kept[ci] ? (ushort)(cgram[ci] & 0x7fff) : BankColor(bank.Colors[ci]);
                    colors[dst] = blend == 0 ? own : BlendColor(own, (ushort)(cgram[ci] & 0x7fff), blend);
                }
            }
        }

        // Port: the tilemap row seen by line yy, as a straight list of tiles from the left edge of the picture
        // (a picture wider than 512 pixels would wrap around the 64-tile VRAM row): VRAM inside the SNES
        // screen, extTileSource outside it.
        private const int extLineLen = kPpuXPixels / 8 + 2;
        private const ushort ExtNone = 0xffff;   // an extended tilemap's entry with nothing (drawn transparent: the backdrop)
        private readonly ushort[] extLine = new ushort[extLineLen];
        private int extFirst, extWorldLeft;

        private bool PatchExtRow(BgLayer bglayer, int yy, int tp0base, int tp1base, int shiftX)
        {
            int wy0 = extWorldY + (((bglayer.vScroll - extWorldY) << 22) >> 22);   // world y of the BG scroll
            int wy = wy0 + (yy - bglayer.vScroll);
            int wx0 = extWorldX + (((bglayer.hScroll - extWorldX) << 22) >> 22);
            bool rowInCore = wy >= wy0 && wy < wy0 + 224;
            extWorldLeft = wx0;
            extFirst = (wx0 + shiftX - extraLeftRight) >> 3;
            for (int n = 0; n < extLineLen; n++)
            {
                int t = extFirst + n;
                int slot = t & 63;
                int tp = (slot < 32 ? tp0base : tp1base) + (slot & 31);
                int wx = t << 3;
                int e = -1;
                if (extCoreToo || !(rowInCore && wx >= wx0 && wx < wx0 + 256))
                    e = extTileSource(wx, wy);
                // (outside the SNES screen and outside every area the map knows - beyond an area's edge while the screen
                // slides to the next one: nothing, not VRAM's tile, which wraps round to another part of the map)
                extLine[n] = e >= 0 ? (ushort)e : rowInCore && wx >= wx0 && wx < wx0 + 256 ? vram[tp & 0x7fff] : ExtNone;
                extBankLine[n] = e >= 0 && extBankSource != null ? extBankSource(wx, wy) : null;
                extBankBlendLine[n] = extBankLine[n] != null && extBankBlend != null ? extBankBlend(wx + 4, wy) : 0;
            }
            return true;
        }

        /// <summary>
        /// Port: a mod's big room (ZeldaGame/DungBigRoom.cs): tilemap entries of BG1 (layer 0) / BG2 (1) at world pixels
        /// of its other parts (the VRAM tilemap holds the part Link is in, wrapping at 512), -1 for VRAM's.
        /// </summary>
        public delegate int RoomTileSource(int layer, int worldX, int worldY);
        public RoomTileSource roomTileSource;
        public readonly int[] roomWorldX = new int[2], roomWorldY = new int[2];   // world position of BG1 / BG2's scroll

        // Port: the tilemap row seen by line yy of BG1 / BG2 in a big room, as PatchExtRow lays it out: VRAM's entries
        // where the world place is in the current part, the copies' elsewhere. False when the row is all VRAM's.
        private bool PatchRoomRow(int layer, BgLayer bglayer, int yy, int tp0base, int tp1base, int shiftX)
        {
            int wx0 = roomWorldX[layer] + (((bglayer.hScroll - roomWorldX[layer]) << 22) >> 22);
            int wy0 = roomWorldY[layer] + (((bglayer.vScroll - roomWorldY[layer]) << 22) >> 22);
            int wy = wy0 + (yy - bglayer.vScroll);
            bool any = false;
            extWorldLeft = wx0;
            extFirst = (wx0 + shiftX - extraLeftRight) >> 3;
            for (int n = 0; n < extLineLen; n++)
            {
                int t = extFirst + n;
                int slot = t & 63;
                int tp = (slot < 32 ? tp0base : tp1base) + (slot & 31);
                int e = roomTileSource(layer, t << 3, wy);
                any |= e >= 0;
                extLine[n] = e >= 0 ? (ushort)e : vram[tp & 0x7fff];
                extBankLine[n] = null;
            }
            return any;
        }

        // ---- Port: the mods' tiles in true colors on BG1 / BG2 ----
        // Pictures cut in 8 x 8 tiles placed at world positions: where one is, it replaces the game's tile of that
        // layer (any of the 32768 colors a pixel, no VRAM or palette; its transparent pixels show what is behind
        // the layer). Kept by world tile for each layer; null without mods' tiles, so the original game renders
        // exactly as before. Drawn on both screens: on the sub screen where the game puts that layer there for its
        // color math (the blend then mixes the mods' tile, not the game's tile it replaced).

        public sealed class ExtBgTile
        {
            public ushort[] Pixels;   // 64, BGR555 | 0x8000 where opaque
            public bool High;         // the layer's high priority (BG1 high: over Link)
        }

        public System.Collections.Generic.Dictionary<long, ExtBgTile>[] extBgTiles;
        /// <summary>World position of each layer's scroll this frame (BG1, BG2), as the game keeps it (BGnHOFS_copy2).</summary>
        public readonly int[] extBgWorldX = new int[2], extBgWorldY = new int[2];
        private readonly ExtBgTile[] colorLine = new ExtBgTile[extLineLen];
        private readonly ushort[][] extBgColor = { new ushort[kPpuXPixels], new ushort[kPpuXPixels] };   // main, sub
        private int colorFirst, colorWorldLeft;

        public static long ExtBgKey(int tileX, int tileY) => (uint)tileX | (long)(uint)tileY << 32;

        // ---- Port: the mods' tiles in true colors on the mode 7 plane (the world map) ----
        // 8 x 8 tiles by plane tile (0-127 each way, ExtBgKey): where one is opaque it shows instead of the plane's
        // pixel, with the plane's transform (zoom, scroll, the HD map's sub pixels). Null without them.
        public System.Collections.Generic.Dictionary<long, ExtBgTile> m7Tiles;

        // Port customisation (Host/Rendering/WorldMapArt): the real world map, drawn on the GPU. The PPU then draws, over
        // the mode 7 plane at 4x, only what lies on it - the sprites (alpha 255) and the mods' plane tiles (254) - and
        // leaves the plane itself transparent (0); m7Frame gives the shader the plane's transform of the frame.
        public bool m7Overlay;
        // a, b, c (1 = 256; d is a here, as below), clipped H, clipped V, centre X, centre Y, then the map's own perspective
        // (mode7PerspectiveLow, High: 1 / a at the first and the last line, 0 none)
        public readonly float[] m7Frame = new float[9];

        // The mods' plane pixel at plane pixel (px, py): BGR555 | 0x8000, or 0.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private ushort Mode7TilePixel(uint px, uint py)
        {
            if (!m7Tiles.TryGetValue(ExtBgKey((int)(px >> 3 & 0x7f), (int)(py >> 3 & 0x7f)), out var t))
                return 0;
            return t.Pixels[(py & 7) * 8 + (px & 7)];
        }

        // The mods' tiles of line yy of a layer, from the left edge of the picture (null: none on this row).
        private ExtBgTile[] ColorTileRow(int layer, BgLayer bglayer, int yy, int shiftX)
        {
            var map = extBgTiles[layer];
            if (map == null || map.Count == 0)
                return null;
            int wy0 = extBgWorldY[layer] + (((bglayer.vScroll - extBgWorldY[layer]) << 22) >> 22);
            int wy = wy0 + (yy - bglayer.vScroll);
            int wx0 = extBgWorldX[layer] + (((bglayer.hScroll - extBgWorldX[layer]) << 22) >> 22);
            colorWorldLeft = wx0;
            colorFirst = (wx0 + shiftX - extraLeftRight) >> 3;
            bool any = false;
            int ty = wy >> 3;
            for (int n = 0; n < extLineLen; n++)
            {
                map.TryGetValue(ExtBgKey(colorFirst + n, ty), out var t);
                colorLine[n] = t;
                any |= t != null;
            }
            return any ? colorLine : null;
        }

        private void DrawColorTile(ExtBgTile t, int row, int col0, int count, ushort z, ushort[] dstz, int dst, int screen)
        {
            var colors = extBgColor[screen];
            // z's low byte is 0: index 0 of a BG palette, which the layer never draws, marks a true color pixel.
            int src = row * 8 + col0;
            for (int i = 0; i < count; i++, dst++)
            {
                ushort px = t.Pixels[src + i];
                if ((px & 0x8000) != 0 && z > dstz[dst])
                {
                    dstz[dst] = z;
                    colors[dst] = (ushort)(px & 0x7fff);
                }
            }
        }

        private int oldExtColor = -1;

        // The mods' BG1 tiles on a line where the game does not show BG1 (most of the overworld): they follow BG2's
        // scroll (the ground they stand on), the game's BG1 tiles stay off. On the sub screen too when the game has
        // BG2 there (they stand on it).
        private void DrawColorTilesOnly(int y, bool sub, ushort zhi, ushort zlo)
        {
            var map = extBgTiles[0];
            if (map == null || map.Count == 0)
                return;
            var bg2 = bgLayer[1];
            int yy = y - viewShiftY + bg2.vScroll;
            int wy = extBgWorldY[1] + (((bg2.vScroll - extBgWorldY[1]) << 22) >> 22) + (yy - bg2.vScroll);
            int wx0 = extBgWorldX[1] + (((bg2.hScroll - extBgWorldX[1]) << 22) >> 22) + viewShiftX;
            var dstz = bgBuffers[sub ? 1 : 0];
            var colors = extBgColor[sub ? 1 : 0];
            for (int i = 0; i < kPpuXPixels; i++)
            {
                int wx = wx0 + i - kPpuExtraLeftRight;
                if (!map.TryGetValue(ExtBgKey(wx >> 3, wy >> 3), out var t))
                {
                    i += 7 - (wx & 7);   // on to the next tile
                    continue;
                }
                ushort px = t.Pixels[(wy & 7) * 8 + (wx & 7)];
                ushort z = t.High ? zhi : zlo;
                if ((px & 0x8000) != 0 && z > dstz[i])
                {
                    dstz[i] = z;
                    colors[i] = (ushort)(px & 0x7fff);
                }
            }
        }

        // The old renderer: true when a mods' tile is there (it replaces the layer's tile); color: its pixel, or -1
        // where it is transparent or of the other priority.
        private bool ColorTilePixelHit(int layer, int x, int y, bool priority, out int color)
        {
            color = -1;
            var map = extBgTiles[layer];
            if (map == null || map.Count == 0)
                return false;
            var bglayer = bgLayer[layer];
            int wx = extBgWorldX[layer] + (((bglayer.hScroll - extBgWorldX[layer]) << 22) >> 22) + x;
            int wy = extBgWorldY[layer] + (((bglayer.vScroll - extBgWorldY[layer]) << 22) >> 22) + y;
            if (!map.TryGetValue(ExtBgKey(wx >> 3, wy >> 3), out var t))
                return false;
            ushort px = t.Pixels[(wy & 7) * 8 + (wx & 7)];
            if (t.High == priority && (px & 0x8000) != 0)
                color = px & 0x7fff;
            return true;
        }

        // The old renderer: a mods' BG1 tile's pixel where the game shows no BG1, following BG2's scroll (the ground it
        // stands on), of the priority asked; color: its pixel. False where there is none or it is transparent.
        private bool ColorTileOnlyPixel(int x, int y, bool priority, out int color)
        {
            color = -1;
            var map = extBgTiles[0];
            if (map == null || map.Count == 0)
                return false;
            var bg2 = bgLayer[1];
            int wx = extBgWorldX[1] + (((bg2.hScroll - extBgWorldX[1]) << 22) >> 22) + x;
            int wy = extBgWorldY[1] + (((bg2.vScroll - extBgWorldY[1]) << 22) >> 22) + y;
            if (!map.TryGetValue(ExtBgKey(wx >> 3, wy >> 3), out var t) || t.High != priority)
                return false;
            ushort px = t.Pixels[(wy & 7) * 8 + (wx & 7)];
            if ((px & 0x8000) == 0)
                return false;
            color = px & 0x7fff;
            return true;
        }

        /// <summary>
        /// Port addition (wide camera): the world layers (BG1, BG2, sprites, windows) are drawn shifted by
        /// (viewShiftX, viewShiftY) pixels while BG3 (HUD, text) stays put. Lets a widescreen picture stay
        /// inside the current overworld area at its edges instead of showing black. 0 = like the C.
        /// </summary>
        public int viewShiftX, viewShiftY;

        // Port customisation (enhancements): per pixel of the picture being drawn, the layer that won on the main
        // screen (0-3 BG, 4 OBJ, 5 backdrop, 0xf nothing drawn) and its priority level, and the color of the sprite
        // layer alone (RGBA, 0 = none), plus BG2's scroll on each line. Indexed [row * kPpuXPixels + i], i as in the
        // line buffers; the HD passes take them as they are (textures of the line buffers' width).
        public bool enhCapture;
        public float enhFade = 1f;   // the frame's screen brightness (0 black .. 1): the HD passes fade with it
        public bool enhNoMath;   // dark room with HD lights: no color math (the game's darkness), the shader darkens
        /// <summary>
        /// The main screen pixel's layer (bits 0-3) and priority level (bits 8-11, 0-15, see DrawBackgrounds: sprites of
        /// OAM priority p are 4p+2), its color's place in CGRAM (bits 16-23): the bytes R, G and B of a texel.
        /// </summary>
        public readonly uint[] enhInfo = new uint[kPpuXPixels * 240];
        public int EnhLayer(int i) => (int)(enhInfo[i] & 0xf);
        public readonly uint[] enhObj = new uint[kPpuXPixels * 240];
        public readonly ushort[] enhBg2H = new ushort[240], enhBg2V = new ushort[240];

        private void CaptureEnhLine(int y)
        {
            int row = y - 1;
            if ((uint)row >= 240)
                return;
            int o = row * kPpuXPixels;
            var main = bgBuffers[0];
            for (int i = 0; i < kPpuXPixels; i++)
            {
                uint layer = (uint)((main[i] >> 8) & 0xf);
                if ((layer == 4 || layer == 6) && (main[i] & 0x8f) == 0x80 && extObjLine)
                    layer = 7;   // a mod's picture (GraphicsRegistry): told apart for the HD effects (no flame there)
                enhInfo[o + i] = layer | (uint)(main[i] >> 12) << 8 | (uint)(main[i] & 0xff) << 16;
                int p = objBuffer[i] & 0xff;
                if (p == 0)
                {
                    enhObj[o + i] = 0;
                    continue;
                }
                uint c = (p & 0x8f) == 0x80 && extObjLine ? extObjColor[i] : cgram[p];
                enhObj[o + i] = brightnessMult[c & 0x1f] | (uint)brightnessMult[(c >> 5) & 0x1f] << 8 |
                                (uint)brightnessMult[(c >> 10) & 0x1f] << 16 | 0xff000000;
            }
            enhBg2H[row] = bgLayer[1].hScroll;
            enhBg2V[row] = bgLayer[1].vScroll;
        }
        public bool spriteWrapCentered;   // port customisation, see EvaluateSprites
        // Port customisation: full x of the OAM entries written this frame by the game's OAM helpers (the OAM
        // only keeps 9 bits, too few once the picture is wider than 512). Valid when the stamp matches.
        public readonly short[] oamTrueX = new short[128];
        public readonly int[] oamTrueXStamp = new int[128];
        public int oamStamp = 1;
        // Port (modding, Game.SpritePalettes): the OAM entries written this frame that draw in colors of their own (a
        // sprite carrying its palette): per color index 1-15, BGR555 | 0x8000 to replace the palette's. Valid when
        // the stamp matches; none in the original game.
        public readonly ushort[][] oamColors = new ushort[128][];
        public readonly int[] oamColorsStamp = new int[128];

        /// <summary>Extra lines below the 224 the current frame can show (16 with the 240-line flag).</summary>
        public int extraBottomMax => (renderFlags & kPpuRenderFlags_Height240) != 0 ? 16 : 0;

        public void SetViewShift(int x, int y)
        {
            viewShiftX = x;
            viewShiftY = y;
        }

        /// <summary>
        /// Port (wide camera): BG1's own shift. An overworld overlay or a dungeon's far floor scrolls slower than the
        /// ground (the game moves it by a part of the camera's steps: the Lost Woods' canopy by a quarter), so the shift
        /// moves it by the same part (ZeldaRtl.ShiftBg1): with all of it, it would slide the wrong way near an area's
        /// edges. The same as the view's for the ground layers.
        /// </summary>
        public void SetBg1Shift(int x, int y) => (bg1ShiftX, bg1ShiftY) = (x, y);
        public int bg1ShiftX, bg1ShiftY;
        private int ShiftX(int layer) => layer == 2 ? 0 : layer == 0 ? bg1ShiftX : viewShiftX;
        private int ShiftY(int layer) => layer == 2 ? 0 : layer == 0 ? bg1ShiftY : viewShiftY;

        public void SetExtraSideSpace(int left, int right, int bottom)
        {
            extraLeftCur = (byte)UintMin((uint)left, extraLeftRight);
            extraRightCur = (byte)UintMin((uint)right, extraLeftRight);
            extraBottomCur = (byte)UintMin((uint)bottom, 16);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float FloatInterpolate(float x, float xmin, float xmax, float ymin, float ymax)
        {
            return ymin + (ymax - ymin) * (x - xmin) * (1.0f / (xmax - xmin));
        }

        private void DrawMode7Upsampled(int y)
        {
            int xCenter = (short)(m7matrix[4] << 3) >> 3;
            int yCenter = (short)(m7matrix[5] << 3) >> 3;
            int clippedH = ((short)(m7matrix[6] << 3) >> 3) - xCenter;
            int clippedV = ((short)(m7matrix[7] << 3) >> 3) - yCenter;
            int[] m0v = new int[4];
            if (mode7PerspectiveLow == 0.0f)
            {
                m0v[0] = m0v[1] = m0v[2] = m0v[3] = m7matrix[0] << 12;
            }
            else
            {
                float[] kInterpolateOffsets = { -1, -1 + 0.25f, -1 + 0.5f, -1 + 0.75f };
                for (int i = 0; i < 4; i++)
                    m0v[i] = (int)(4096.0f / FloatInterpolate(y + kInterpolateOffsets[i], 0, 223, mode7PerspectiveLow, mode7PerspectiveHigh));
            }
            int pitch = (int)renderPitch;
            int renderBase = (y - 1) * 4 * pitch;
            int dstStartOff = (extraLeftRight - extraLeftCur) * 16;
            int draw_width = 256 + extraLeftCur + extraRightCur;

            uint m1 = (uint)(m7matrix[1] << 12);
            uint m2 = (uint)(m7matrix[2] << 12);
            uint overlayAlpha = m7Overlay ? 0xff000000u : 0;   // port: the real world map (m7Overlay)
            if (m7Overlay)
            {
                for (int i = 0; i < 3; i++)
                    m7Frame[i] = m7matrix[i] / 256f;
                (m7Frame[3], m7Frame[4], m7Frame[5], m7Frame[6]) = (clippedH, clippedV, xCenter, yCenter);
                (m7Frame[7], m7Frame[8]) = (mode7PerspectiveLow * 256f, mode7PerspectiveHigh * 256f);
            }

            for (int j = 0; j < 4; j++)
            {
                uint m0 = (uint)m0v[j], m3 = m0;
                uint xpos = m0 * (uint)clippedH + m1 * (uint)(clippedV + y) + (uint)(xCenter << 20);
                uint ypos = m2 * (uint)clippedH + m3 * (uint)(clippedV + y) + (uint)(yCenter << 20);

                xpos -= (m0 + m1) >> 1;
                ypos -= (m2 + m3) >> 1;
                uint xcur = (uint)((xpos << 2) + j * m1);
                uint ycur = (uint)((ypos << 2) + j * m3);

                xcur -= (uint)(extraLeftCur * 4) * m0;
                ycur -= (uint)(extraLeftCur * 4) * m2;

                int dstLine = renderBase + j * pitch + dstStartOff;
                int dstEnd = dstLine + draw_width * 16;

                if (m7Overlay && m7Tiles == null)
                {
                    Array.Clear(renderBuffer, dstLine, dstEnd - dstLine);   // port: the real world map draws the plane itself
                    continue;
                }
                if (!halfColor)
                {
                    for (int dst = dstLine; dst < dstEnd; )
                    {
                        for (int rep = 0; rep < 4 && dst < dstEnd; rep++)
                        {
                            uint tile = (uint)(vram[(ycur >> 25 & 0x7f) * 128 + (xcur >> 25 & 0x7f)] & 0xff);
                            uint pixel = (uint)(vram[tile * 64 + (ycur >> 22 & 7) * 8 + (xcur >> 22 & 7)] >> 8);
                            if ((xcur & 0x80000000) != 0) pixel = 0;
                            uint color = m7Overlay ? 0 : colorMapRgb[pixel];   // port: the real world map draws the plane itself
                            if (m7Tiles != null && (xcur & 0x80000000) == 0 && Mode7TilePixel(xcur >> 22, ycur >> 22) is var mp && (mp & 0x8000) != 0)
                                color = Rgb((ushort)(mp & 0x7fff)) | (overlayAlpha & 0xfe000000u);   // port: a mods' plane tile (254: not a sprite)
                            WriteUint32(renderBuffer, dst, color);
                            xcur += m0;
                            ycur += m2;
                            dst += 4;
                        }
                    }
                }
                else
                {
                    for (int dst = dstLine; dst < dstEnd; )
                    {
                        for (int rep = 0; rep < 4 && dst < dstEnd; rep++)
                        {
                            uint tile = (uint)(vram[(ycur >> 25 & 0x7f) * 128 + (xcur >> 25 & 0x7f)] & 0xff);
                            uint pixel = (uint)(vram[tile * 64 + (ycur >> 22 & 7) * 8 + (xcur >> 22 & 7)] >> 8);
                            if ((xcur & 0x80000000) != 0) pixel = 0;
                            uint color = m7Overlay ? 0 : (colorMapRgb[pixel] & 0xfefefe) >> 1;
                            if (m7Tiles != null && (xcur & 0x80000000) == 0 && Mode7TilePixel(xcur >> 22, ycur >> 22) is var mp && (mp & 0x8000) != 0)
                                color = (Rgb((ushort)(mp & 0x7fff)) & 0xfefefe) >> 1 | (overlayAlpha & 0xfe000000u);   // port: a mods' plane tile (254)
                            WriteUint32(renderBuffer, dst, color);
                            xcur += m0;
                            ycur += m2;
                            dst += 4;
                        }
                    }
                }
            }

            if (lineHasSprites)
            {
                int dstOff = renderBase + dstStartOff;
                int pixelsBase = kPpuExtraLeftRight - extraLeftCur;
                for (int i = 0; i < draw_width; i++, dstOff += 16)
                {
                    uint pixel = (uint)(objBuffer[pixelsBase + i] & 0xff);
                    if (pixel != 0)
                    {
                        uint color = ((pixel & 0x8f) == 0x80 && extObjLine ? Rgb(extObjColor[pixelsBase + i]) : colorMapRgb[pixel]) | overlayAlpha;
                        for (int row = 0; row < 4; row++)
                        {
                            int rowOff = dstOff + row * pitch;
                            WriteUint32(renderBuffer, rowOff, color);
                            WriteUint32(renderBuffer, rowOff + 4, color);
                            WriteUint32(renderBuffer, rowOff + 8, color);
                            WriteUint32(renderBuffer, rowOff + 12, color);
                        }
                    }
                }
            }

            if (extraLeftRight - extraLeftCur != 0)
            {
                int n = 4 * 4 * (extraLeftRight - extraLeftCur);
                for (int i = 0; i < 4; i++)
                    Array.Clear(renderBuffer, renderBase + pitch * i, n);
            }
            if (extraLeftRight - extraRightCur != 0)
            {
                int n = 4 * 4 * (extraLeftRight - extraRightCur);
                int off = (256 + extraLeftRight * 2 - (extraLeftRight - extraRightCur)) * 4 * 4;
                for (int i = 0; i < 4; i++)
                    Array.Clear(renderBuffer, renderBase + pitch * i + off, n);
            }
        }

        private void DrawBackgrounds(int y, bool sub)
        {
            int subIdx = sub ? 1 : 0;
            if (mode == 1)
            {
                if (lineHasSprites)
                    DrawSprites(y, subIdx, true);

                if (IsMosaicEnabled(0))
                    DrawBackground_4bpp_mosaic(y, sub, 0, 0xc000, 0x8000);
                else
                    DrawBackground_4bpp(y, sub, 0, 0xc000, 0x8000);

                if (IsMosaicEnabled(1))
                    DrawBackground_4bpp_mosaic(y, sub, 1, 0xb100, 0x7100);
                else
                    DrawBackground_4bpp(y, sub, 1, 0xb100, 0x7100);

                if (IsMosaicEnabled(2))
                    DrawBackground_2bpp_mosaic(y, sub, 2, 0xf200, 0x1200);
                else
                    DrawBackground_2bpp(y, sub, 2, 0xf200, 0x1200);
                DrawHudObjs(y, subIdx, 0xf200);   // port: mods' HUD pictures, in the HUD's layer
            }
            else
            {
                // mode 7
                DrawBackground_mode7(y, sub, 0xc000);
                if (lineHasSprites)
                    DrawSprites(y, subIdx, false);
            }
        }

        private void DrawWholeLine(int y)
        {
            if (forcedBlank)
            {
                int dst = (y - 1) * (int)renderPitch;
                int n = 4 * (256 + extraLeftRight * 2);
                Array.Clear(renderBuffer, dst, n);
                return;
            }

            if (mode == 7 && (renderFlags & kPpuRenderFlags_4x4Mode7) != 0)
            {
                DrawMode7Upsampled(y);
                return;
            }

            ClearBackdrop(bgBuffers[0]);
            DrawBackgrounds(y, false);
            if (enhCapture)
                CaptureEnhLine(y);

            uint math_enabled = enhNoMath ? 0u : mathEnabled;   // port: HD lights draws dark rooms itself

            bool rendered_subscreen = false;
            if (preventMathMode != 3 && addSubscreen && math_enabled != 0)
            {
                ClearBackdrop(bgBuffers[1]);
                if (screenEnabled[1] != 0)
                {
                    DrawBackgrounds(y, true);
                    rendered_subscreen = true;
                }
            }

            PpuWindows cwin = PpuWindowsCalc(5);
            byte[] kCwBitsMod = { 0x00, 0xff, 0xff, 0x00, 0xff, 0x00, 0xff, 0x00 };
            uint cw_clip_math = (uint)(((cwin.bits & kCwBitsMod[clipMode]) ^ kCwBitsMod[clipMode + 4]) |
                                       ((cwin.bits & kCwBitsMod[preventMathMode]) ^ kCwBitsMod[preventMathMode + 4]) << 8);

            int dstBase = (y - 1) * (int)renderPitch;
            int dstOrg = dstBase;
            dstBase += (extraLeftRight - extraLeftCur) * 4;

            int windex = 0;
            do
            {
                int left = cwin.edges[windex] + kPpuExtraLeftRight;
                int right = cwin.edges[windex + 1] + kPpuExtraLeftRight;
                uint clip_color_mask = (cw_clip_math & 1) != 0 ? 0x1fu : 0u;
                uint math_enabled_cur = (cw_clip_math & 0x100) != 0 ? math_enabled : 0;
                uint fixed_color = (uint)(fixedColorR | fixedColorG << 5 | fixedColorB << 10);

                if (math_enabled_cur == 0 || (fixed_color == 0 && !halfColor && !rendered_subscreen))
                {
                    for (int i = left; i < right; i++)
                    {
                        uint color = Color(bgBuffers[0][i], i);
                        uint r = brightnessMult[color & clip_color_mask];
                        uint g = brightnessMult[(color >> 5) & clip_color_mask];
                        uint b = brightnessMult[(color >> 10) & clip_color_mask];
                        WriteUint32(renderBuffer, dstBase, b | (g << 8) | (r << 16));
                        dstBase += 4;
                    }
                }
                else
                {
                    byte[] half_color_map = halfColor ? brightnessMultHalf : brightnessMult;
                    uint me = math_enabled_cur | (addSubscreen ? 1u << 8 : 0u) | (subtractColor ? 1u << 9 : 0u);

                    for (int i = left; i < right; i++)
                    {
                        uint color = Color(bgBuffers[0][i], i);
                        uint mainLayer = (uint)((bgBuffers[0][i] >> 8) & 0xf);
                        int r = (int)(color & clip_color_mask);
                        int g = (int)((color >> 5) & clip_color_mask);
                        int b = (int)((color >> 10) & clip_color_mask);
                        byte[] color_map = brightnessMult;
                        if ((me & (1u << (int)mainLayer)) != 0)
                        {
                            uint color2;
                            if ((me & 0x100) != 0)
                            {
                                if ((bgBuffers[1][i] & 0xff) != 0 || IsColorTilePixel(bgBuffers[1][i]))
                                {
                                    color2 = Color(bgBuffers[1][i], i, 1);
                                    color_map = half_color_map;
                                }
                                else
                                {
                                    color2 = fixed_color;
                                }
                            }
                            else
                            {
                                color2 = fixed_color;
                                color_map = half_color_map;
                            }
                            int r2 = (int)(color2 & 0x1f);
                            int g2 = (int)((color2 >> 5) & 0x1f);
                            int b2 = (int)((color2 >> 10) & 0x1f);
                            if ((me & 0x200) != 0)
                            {
                                r = r >= r2 ? r - r2 : 0;
                                g = g >= g2 ? g - g2 : 0;
                                b = b >= b2 ? b - b2 : 0;
                            }
                            else
                            {
                                r += r2;
                                g += g2;
                                b += b2;
                            }
                        }
                        WriteUint32(renderBuffer, dstBase, (uint)(color_map[b] | color_map[g] << 8 | color_map[r] << 16));
                        dstBase += 4;
                    }
                }
                cw_clip_math >>= 1;
                windex++;
            } while (windex < cwin.nr);

            if (extraLeftRight - extraLeftCur != 0)
                Array.Clear(renderBuffer, dstOrg, 4 * (extraLeftRight - extraLeftCur));
            if (extraLeftRight - extraRightCur != 0)
                Array.Clear(renderBuffer, dstOrg + 4 * (256 + extraLeftRight * 2 - (extraLeftRight - extraRightCur)),
                    4 * (extraLeftRight - extraRightCur));
        }

        // ---- Old (per-pixel) renderer ----

        private static readonly int[,] bitDepthsPerMode = {
            {2, 2, 2, 2},
            {4, 4, 2, 5},
            {4, 4, 5, 5},
            {8, 4, 5, 5},
            {8, 2, 5, 5},
            {4, 2, 5, 5},
            {4, 5, 5, 5},
            {8, 5, 5, 5},
            {4, 4, 2, 5},
            {8, 7, 5, 5}
        };

        private static readonly int[,] layersPerMode = {
            {4, 0, 1, 4, 0, 1, 4, 2, 3, 4, 2, 3},
            {4, 0, 1, 4, 0, 1, 4, 2, 4, 2, 5, 5},
            {4, 0, 4, 1, 4, 0, 4, 1, 5, 5, 5, 5},
            {4, 0, 4, 1, 4, 0, 4, 1, 5, 5, 5, 5},
            {4, 0, 4, 1, 4, 0, 4, 1, 5, 5, 5, 5},
            {4, 0, 4, 1, 4, 0, 4, 1, 5, 5, 5, 5},
            {4, 0, 4, 4, 0, 4, 5, 5, 5, 5, 5, 5},
            {4, 4, 4, 0, 4, 5, 5, 5, 5, 5, 5, 5},
            {2, 4, 0, 1, 4, 0, 1, 4, 4, 2, 5, 5},
            {4, 4, 1, 4, 0, 4, 1, 5, 5, 5, 5, 5}
        };

        private static readonly int[,] prioritysPerMode = {
            {3, 1, 1, 2, 0, 0, 1, 1, 1, 0, 0, 0},
            {3, 1, 1, 2, 0, 0, 1, 1, 0, 0, 5, 5},
            {3, 1, 2, 1, 1, 0, 0, 0, 5, 5, 5, 5},
            {3, 1, 2, 1, 1, 0, 0, 0, 5, 5, 5, 5},
            {3, 1, 2, 1, 1, 0, 0, 0, 5, 5, 5, 5},
            {3, 1, 2, 1, 1, 0, 0, 0, 5, 5, 5, 5},
            {3, 1, 2, 1, 0, 0, 5, 5, 5, 5, 5, 5},
            {3, 2, 1, 0, 0, 5, 5, 5, 5, 5, 5, 5},
            {1, 3, 1, 1, 2, 0, 0, 1, 0, 0, 5, 5},
            {3, 2, 1, 1, 0, 0, 0, 5, 5, 5, 5, 5}
        };

        private static readonly int[] layerCountPerMode = {
            12, 10, 8, 8, 8, 8, 6, 5, 10, 7
        };

        private void HandlePixel(int x, int y)
        {
            int r = 0, r2 = 0;
            int g = 0, g2 = 0;
            int b = 0, b2 = 0;
            if (!forcedBlank)
            {
                int mainLayer = GetPixel(x, y, false, out r, out g, out b);
                bool colorWindowState = GetWindowState(5, x);
                if (clipMode == 3 ||
                    (clipMode == 2 && colorWindowState) ||
                    (clipMode == 1 && !colorWindowState))
                {
                    r = g = b = 0;
                }
                int secondLayer = 5;
                bool mathEnabledFlag = mainLayer < 6 && (mathEnabled & (1 << mainLayer)) != 0 && !(
                    preventMathMode == 3 ||
                    (preventMathMode == 2 && colorWindowState) ||
                    (preventMathMode == 1 && !colorWindowState)
                );
                if ((mathEnabledFlag && addSubscreen) || mode == 5 || mode == 6)
                {
                    secondLayer = GetPixel(x, y, true, out r2, out g2, out b2);
                }
                if (mathEnabledFlag)
                {
                    if (subtractColor)
                    {
                        r -= (addSubscreen && secondLayer != 5) ? r2 : fixedColorR;
                        g -= (addSubscreen && secondLayer != 5) ? g2 : fixedColorG;
                        b -= (addSubscreen && secondLayer != 5) ? b2 : fixedColorB;
                    }
                    else
                    {
                        r += (addSubscreen && secondLayer != 5) ? r2 : fixedColorR;
                        g += (addSubscreen && secondLayer != 5) ? g2 : fixedColorG;
                        b += (addSubscreen && secondLayer != 5) ? b2 : fixedColorB;
                    }
                    if (halfColor && (secondLayer != 5 || !addSubscreen))
                    {
                        r >>= 1;
                        g >>= 1;
                        b >>= 1;
                    }
                    if (r > 31) r = 31;
                    if (g > 31) g = 31;
                    if (b > 31) b = 31;
                    if (r < 0) r = 0;
                    if (g < 0) g = 0;
                    if (b < 0) b = 0;
                }
                if (!(mode == 5 || mode == 6))
                {
                    r2 = r; g2 = g; b2 = b;
                }
            }
            int row = y - 1;
            int pixelOffset = row * (int)renderPitch + (x + extraLeftRight) * 4;
            if (pixelOffset >= 0 && pixelOffset + 3 < renderBuffer.Length)
            {
                renderBuffer[pixelOffset + 0] = (byte)(((b << 3) | (b >> 2)) * brightness / 15);
                renderBuffer[pixelOffset + 1] = (byte)(((g << 3) | (g >> 2)) * brightness / 15);
                renderBuffer[pixelOffset + 2] = (byte)(((r << 3) | (r >> 2)) * brightness / 15);
                renderBuffer[pixelOffset + 3] = 0;
            }
        }

        private int GetPixel(int x, int y, bool sub, out int r, out int g, out int b)
        {
            int subIdx = sub ? 1 : 0;
            int actMode = mode == 1 ? 8 : mode;
            actMode = mode == 7 && m7extBg_always_zero ? 9 : actMode;
            int layer = 5;
            int pixel = 0;
            for (int i = 0; i < layerCountPerMode[actMode]; i++)
            {
                int curLayer = layersPerMode[actMode, i];
                int curPriority = prioritysPerMode[actMode, i];
                bool layerActive;
                if (!sub)
                {
                    layerActive = IsScreenEnabled(0, curLayer) &&
                        (!IsScreenWindowed(0, curLayer) || !GetWindowState(curLayer, x));
                }
                else
                {
                    layerActive = IsScreenEnabled(1, curLayer) &&
                        (!IsScreenWindowed(1, curLayer) || !GetWindowState(curLayer, x));
                }
                if (!layerActive && curLayer == 0 && mode != 7 && extBgTiles != null && !IsScreenEnabled(sub ? 1 : 0, 0)
                    && (!sub || IsScreenEnabled(1, 1)) && ColorTileOnlyPixel(x, y, curPriority != 0, out int oc))
                {
                    // port: the mods' BG1 tiles where the game shows no BG1 (most of the overworld), as DrawColorTilesOnly
                    layer = 0;
                    oldExtColor = oc;
                    break;
                }
                if (layerActive)
                {
                    if (curLayer < 4)
                    {
                        int lx = x;
                        int ly = y;
                        if (IsMosaicEnabled(curLayer))
                        {
                            lx -= lx % mosaicSize;
                            ly -= (ly - 1) % mosaicSize;
                        }
                        if (curLayer == 2 && curPriority != 0 && HudPictures.Count != 0 && HudPixel(lx, ly, out int hc))
                        {
                            // port: a mods' HUD picture's pixel, a high priority BG3 pixel like the game's HUD tiles
                            layer = 2;
                            oldExtColor = hc;
                            break;
                        }
                        if (mode == 7)
                        {
                            pixel = GetPixelForMode7(lx, curLayer, curPriority != 0);
                        }
                        else if (extBgTiles != null && curLayer < 2 && ColorTilePixelHit(curLayer, lx, ly, curPriority != 0, out int ec))
                        {
                            // port: a mods' tile replaces the layer's tile there
                            pixel = 0;
                            if (ec >= 0)
                            {
                                layer = curLayer;
                                oldExtColor = ec;
                                break;
                            }
                        }
                        else
                        {
                            lx += bgLayer[curLayer].hScroll;
                            ly += bgLayer[curLayer].vScroll;
                            int roomTile = -1;
                            if (roomTileSource != null && curLayer < 2)
                            {
                                // port: a mod's big room: its other parts' entries (ZeldaGame/DungBigRoom.cs), as PatchRoomRow
                                int wx = roomWorldX[curLayer] + (((lx - roomWorldX[curLayer]) << 22) >> 22);
                                int wy = roomWorldY[curLayer] + (((ly - roomWorldY[curLayer]) << 22) >> 22);
                                roomTile = roomTileSource(curLayer, wx, wy);
                            }
                            pixel = GetPixelForBgLayer(lx & 0x3ff, ly & 0x3ff, curLayer, curPriority != 0, roomTile);
                        }
                    }
                    else
                    {
                        pixel = 0;
                        if ((objBuffer[x + kPpuExtraLeftRight] >> 12) == SpritePrioToPrioHi(curPriority))
                            pixel = objBuffer[x + kPpuExtraLeftRight] & 0xff;
                    }
                }
                if (pixel > 0)
                {
                    layer = curLayer;
                    break;
                }
            }
            bool modPicture = layer == 4 && (pixel & 0x8f) == 0x80 && extObjLine;
            ushort color = modPicture ? extObjColor[x + kPpuExtraLeftRight] : cgram[pixel & 0xff];
            if (oldExtColor >= 0)   // port: a mods' tile's pixel
            {
                color = (ushort)oldExtColor;
                oldExtColor = -1;
            }
            if (layer == 5 && extBackLine && extBackColor[x + kPpuExtraLeftRight] != 0)   // port: the mods' backdrop layer
                color = (ushort)(extBackColor[x + kPpuExtraLeftRight] & 0x7fff);
            r = color & 0x1f;
            g = (color >> 5) & 0x1f;
            b = (color >> 10) & 0x1f;
            if (layer == 4 && pixel < 0xc0) layer = 6;
            if (modPicture) layer = 7;   // port: a mod's picture (GraphicsRegistry), told apart for the HD effects (no flame)
            return layer;
        }

        // port: roomTile >= 0 is the tilemap entry to use instead of VRAM's (a mod's big room's other part)
        private int GetPixelForBgLayer(int x, int y, int layer, bool priority, int roomTile = -1)
        {
            BgLayer layerp = bgLayer[layer];
            bool wideTiles = mode == 5 || mode == 6;
            int tileBitsX = wideTiles ? 4 : 3;
            int tileHighBitX = wideTiles ? 0x200 : 0x100;
            int tileBitsY = 3;
            int tileHighBitY = 0x100;
            int tilemapAdr = layerp.tilemapAdr + (((y >> tileBitsY) & 0x1f) << 5 | ((x >> tileBitsX) & 0x1f));
            if ((x & tileHighBitX) != 0 && layerp.tilemapWider) tilemapAdr += 0x400;
            if ((y & tileHighBitY) != 0 && layerp.tilemapHigher) tilemapAdr += layerp.tilemapWider ? 0x800 : 0x400;
            if (roomTile == ExtNone) return 0;   // (nothing there)
            ushort tile = roomTile >= 0 ? (ushort)roomTile : vram[tilemapAdr & 0x7fff];
            if (((tile & 0x2000) != 0) != priority) return 0;
            int paletteNum = (tile & 0x1c00) >> 10;
            int row = (tile & 0x8000) != 0 ? 7 - (y & 0x7) : (y & 0x7);
            int col = (tile & 0x4000) != 0 ? (x & 0x7) : 7 - (x & 0x7);
            int tileNum = tile & 0x3ff;
            if (wideTiles)
            {
                if (((x & 8) != 0) ^ ((tile & 0x4000) != 0)) tileNum += 1;
            }
            int bitDepth = bitDepthsPerMode[mode, layer];
            if (mode == 0) paletteNum += 8 * layer;
            int paletteSize = 4;
            ushort plane1 = vram[(layerp.tileAdr + ((tileNum & 0x3ff) * 4 * bitDepth) + row) & 0x7fff];
            int pixel = (plane1 >> col) & 1;
            pixel |= ((plane1 >> (8 + col)) & 1) << 1;
            if (bitDepth > 2)
            {
                paletteSize = 16;
                ushort plane2 = vram[(layerp.tileAdr + ((tileNum & 0x3ff) * 4 * bitDepth) + 8 + row) & 0x7fff];
                pixel |= ((plane2 >> col) & 1) << 2;
                pixel |= ((plane2 >> (8 + col)) & 1) << 3;
            }
            if (bitDepth > 4)
            {
                paletteSize = 256;
                ushort plane3 = vram[(layerp.tileAdr + ((tileNum & 0x3ff) * 4 * bitDepth) + 16 + row) & 0x7fff];
                pixel |= ((plane3 >> col) & 1) << 4;
                pixel |= ((plane3 >> (8 + col)) & 1) << 5;
                ushort plane4 = vram[(layerp.tileAdr + ((tileNum & 0x3ff) * 4 * bitDepth) + 24 + row) & 0x7fff];
                pixel |= ((plane4 >> col) & 1) << 6;
                pixel |= ((plane4 >> (8 + col)) & 1) << 7;
            }
            return pixel == 0 ? 0 : paletteSize * paletteNum + pixel;
        }

        private void CalculateMode7Starts(int y)
        {
            int hScroll = (short)(m7matrix[6] << 3) >> 3;
            int vScroll = (short)(m7matrix[7] << 3) >> 3;
            int xCenter = (short)(m7matrix[4] << 3) >> 3;
            int yCenter = (short)(m7matrix[5] << 3) >> 3;
            int clippedH = hScroll - xCenter;
            int clippedV = vScroll - yCenter;
            clippedH = (clippedH & 0x2000) != 0 ? (clippedH | ~1023) : (clippedH & 1023);
            clippedV = (clippedV & 0x2000) != 0 ? (clippedV | ~1023) : (clippedV & 1023);
            if (IsMosaicEnabled(0))
            {
                y -= (y - 1) % mosaicSize;
            }
            byte ry = m7yFlip ? (byte)(255 - y) : (byte)y;
            m7startX = ((m7matrix[0] * clippedH) & ~63) +
                        ((m7matrix[1] * ry) & ~63) +
                        ((m7matrix[1] * clippedV) & ~63) +
                        (xCenter << 8);
            m7startY = ((m7matrix[2] * clippedH) & ~63) +
                        ((m7matrix[3] * ry) & ~63) +
                        ((m7matrix[3] * clippedV) & ~63) +
                        (yCenter << 8);
        }

        private int GetPixelForMode7(int x, int layer, bool priority)
        {
            if (IsMosaicEnabled(layer))
                x -= x % mosaicSize;
            byte rx = m7xFlip ? (byte)(255 - x) : (byte)x;
            int xPos = (m7startX + m7matrix[0] * rx) >> 8;
            int yPos = (m7startY + m7matrix[2] * rx) >> 8;
            bool outsideMap = xPos < 0 || xPos >= 1024 || yPos < 0 || yPos >= 1024;
            xPos &= 0x3ff;
            yPos &= 0x3ff;
            if (!m7largeField) outsideMap = false;
            byte tile = outsideMap ? (byte)0 : (byte)(vram[(yPos >> 3) * 128 + (xPos >> 3)] & 0xff);
            byte pixel = (outsideMap && !m7charFill) ? (byte)0 : (byte)(vram[tile * 64 + (yPos & 7) * 8 + (xPos & 7)] >> 8);
            if (layer == 1)
            {
                if (((pixel & 0x80) != 0) != priority) return 0;
                return pixel & 0x7f;
            }
            return pixel;
        }

        private bool GetWindowState(int layer, int x)
        {
            uint winflags = GetWindowFlags(layer);
            if ((winflags & kWindow1Enabled) == 0 && (winflags & kWindow2Enabled) == 0)
                return false;
            if ((winflags & kWindow1Enabled) != 0 && (winflags & kWindow2Enabled) == 0)
            {
                bool test = x >= window1left && x <= window1right;
                return (winflags & kWindow1Inversed) != 0 ? !test : test;
            }
            if ((winflags & kWindow1Enabled) == 0 && (winflags & kWindow2Enabled) != 0)
            {
                bool test = x >= window2left && x <= window2right;
                return (winflags & kWindow2Inversed) != 0 ? !test : test;
            }
            bool test1 = x >= window1left && x <= window1right;
            bool test2 = x >= window2left && x <= window2right;
            if ((winflags & kWindow1Inversed) != 0) test1 = !test1;
            if ((winflags & kWindow2Inversed) != 0) test2 = !test2;
            return test1 || test2;
        }

        private bool EvaluateSprites(int line)
        {
            int index = 0, index_end = index;
            int spritesLeft = 32 + 1, tilesLeft = 34 + 1;
            byte spriteSize0 = kSpriteSizes[objSize, 0];
            byte spriteSize1 = kSpriteSizes[objSize, 1];
            int extra_left_right = extraLeftRight;
            if ((renderFlags & kPpuRenderFlags_NoSpriteLimits) != 0)
                spritesLeft = tilesLeft = 1024;
            int tilesLeftOrg = tilesLeft;
            int ext = 0, extAt = ExtOamAt(0);   // port: the extended entries drawn before one of the 128 (OamOverflow)

            do
            {
                if (index >= extAt)
                {
                    ext = EvaluateExtOam(line, spriteSize0, spriteSize1, ext, index >> 1);
                    extAt = ExtOamAt(ext);
                }
                int yy = oam[index] >> 8;
                if (yy == 0xf0)
                {
                    index = (index + 2) & 0xff;
                    continue;
                }
                int row = (line - yy) & 0xff;
                int highOam = oam[0x100 + (index >> 4)] >> (index & 15);
                int spriteSize = ((highOam >> 1) & 1) != 0 ? spriteSize1 : spriteSize0;
                if (row >= spriteSize)
                {
                    index = (index + 2) & 0xff;
                    continue;
                }
                int x = (oam[index] & 0xff) + (highOam & 1) * 256;
                if (spriteWrapCentered && oamTrueXStamp[index >> 1] == oamStamp && (oamTrueX[index >> 1] & 0x1ff) == x)
                {
                    x = oamTrueX[index >> 1];
                }
                else if (spriteWrapCentered)
                {
                    // Port: wrap the 9-bit x around the centre of the visible view (OAM coordinates) instead
                    // of around 256 + extra, so sprites past one edge never show up at the other one.
                    int centre = viewShiftX + (256 + extraRightCur - extraLeftCur) / 2;
                    x = ((x - (centre - 256)) & 0x1ff) + (centre - 256);
                }
                else if (x >= 256 + extra_left_right) x -= 512;
                x -= viewShiftX;
                if (x <= -(spriteSize + extra_left_right))
                {
                    index = (index + 2) & 0xff;
                    continue;
                }
                if (--spritesLeft == 0)
                    break;
                int oam1 = oam[index + 1];
                if (recHiddenObjs != null && recHiddenObjs[oam1 & 0x1ff])
                {
                    index = (index + 2) & 0xff;
                    continue;
                }
                int objAdr = (oam1 & 0x100) != 0 ? objTileAdr2 : objTileAdr1;
                if ((oam1 & 0x8000) != 0)
                    row = spriteSize - 1 - row;
                int paletteBase = 0x80 + 16 * ((oam1 & 0xe00) >> 9);
                int prio = SpritePrioToPrio((oam1 & 0x3000) >> 12, (oam1 & 0x800) == 0);
                ushort z = (ushort)(paletteBase + (prio << 8));
                ushort[] own = oamColorsStamp[index >> 1] == oamStamp ? oamColors[index >> 1] : null;
                AreaBank obank = oamBank[index >> 1];   // port: the open world, a sprite's own graphics (uploaded with the OAM)
                if (obank != null && own == null)
                    own = obank.ObjRows[(oam1 & 0xe00) >> 9];

                for (int col = 0; col < spriteSize; col += 8)
                {
                    if (col + x > -8 - extra_left_right && col + x < 256 + extra_left_right)
                    {
                        if (--tilesLeft == 0)
                            return true;
                        int usedCol = (oam1 & 0x4000) != 0 ? spriteSize - 1 - col : col;
                        int usedTile = ((((oam1 & 0xff) >> 4) + (row >> 3)) << 4) | (((oam1 & 0xf) + (usedCol >> 3)) & 0xf);
                        int addrIdx = (objAdr + usedTile * 16 + (row & 0x7)) & 0x7fff;
                        uint plane = (uint)(vram[addrIdx] | (vram[(addrIdx + 8) & 0x7fff] << 16));
                        if (obank != null && (uint)(addrIdx - AreaBank.ObjFirst) < AreaBank.ObjWords - 8)
                            plane = (uint)(obank.ObjChars[addrIdx - AreaBank.ObjFirst] | (obank.ObjChars[addrIdx - AreaBank.ObjFirst + 8] << 16));   // port: its area's sprite set
                        else if (obank?.LowChars != null && (uint)(addrIdx - AreaBank.LowFirst) < AreaBank.LowWords - 8)
                            plane = (uint)(obank.LowChars[addrIdx - AreaBank.LowFirst] | (obank.LowChars[addrIdx - AreaBank.LowFirst + 8] << 16));   // port: a sprite's own graphics
                        int px_left = IntMax(-(col + x + kPpuExtraLeftRight), 0);
                        int px_right = IntMin(256 + kPpuExtraLeftRight - (col + x), 8);
                        int dstIdx = col + x + px_left + kPpuExtraLeftRight;
                        ushort[] tc = trueColorTiles?[addrIdx >> 4];
                        if (tc != null)
                        {
                            // Port (modding): a tile with true colors (Link's look from a mod's picture).
                            ushort zt = (ushort)(0x80 + (prio << 8));
                            for (int px = px_left; px < px_right; px++, dstIdx++)
                            {
                                int tcol = (oam1 & 0x4000) != 0 ? 7 - px : px;
                                ushort cv = tc[(row & 7) * 8 + tcol];
                                if ((cv & 0x8000) != 0 && (objBuffer[dstIdx] & 0xff) == 0)
                                {
                                    objBuffer[dstIdx] = zt;
                                    extObjColor[dstIdx] = ObjColor(cv);   // (port: as the game fades its own)
                                    trueColorLine = true;
                                }
                            }
                            continue;
                        }

                        for (int px = px_left; px < px_right; px++, dstIdx++)
                        {
                            int shift = (oam1 & 0x4000) != 0 ? px : 7 - px;
                            uint bits = plane >> shift;
                            int pixel = (int)((bits >> 0) & 1 | (bits >> 7) & 2 | (bits >> 14) & 4 | (bits >> 21) & 8);
                            if (pixel != 0 && (objBuffer[dstIdx] & 0xff) == 0)
                            {
                                if (own != null && (own[pixel] & 0x8000) != 0)
                                {
                                    // port (modding): the sprite's own color, marked as its palette's color 0
                                    objBuffer[dstIdx] = z;
                                    extObjColor[dstIdx] = ObjColor(own[pixel]);
                                    trueColorLine = true;
                                }
                                else
                                    objBuffer[dstIdx] = (ushort)(z + pixel);
                            }
                        }
                    }
                }
                index = (index + 2) & 0xff;
            } while (index != index_end);
            if (extOam.Count != 0)
                EvaluateExtOam(line, spriteSize0, spriteSize1, ext, int.MaxValue);
            return tilesLeft != tilesLeftOrg || extOam.Count != 0;
        }

        /// <summary>
        /// Port (modding): VRAM tiles (by tile number, VRAM word address / 16) drawn with true colors instead of the
        /// palette: 64 pixels, BGR555 | 0x8000 where opaque. Null (all of it, or a tile): the palette, as the SNES.
        /// </summary>
        public ushort[][] trueColorTiles;
        private bool trueColorLine;

        /// <summary>Port: OAM entries of the extra sprite slots (mods), after the 128, and of the game's full regions (OamOverflow): any number, no line limit.</summary>
        public readonly System.Collections.Generic.List<(uint entry, byte high)> extOam = new();
        /// <summary>The open world: each extOam entry's area bank (null: the video memory's sprite set).</summary>
        public readonly System.Collections.Generic.List<AreaBank> extOamBank = new();
        /// <summary>Each extOam entry's whole x on the screen when the game noted it (short.MinValue: not known).</summary>
        public readonly System.Collections.Generic.List<short> extOamTrueX = new();

        /// <summary>The one of the 128 entries each extOam entry is drawn before, lowest first (none: after them all).</summary>
        public readonly System.Collections.Generic.List<byte> extOamOrder = new();
        /// <summary>Each extOam entry's own colors, as <see cref="oamColors"/> (null: its palette's).</summary>
        public readonly System.Collections.Generic.List<ushort[]> extOamColors = new();

        // The place in oam where extOam's entry i is due (past its end: after the 128, or no entry).
        private int ExtOamAt(int i) => i < extOam.Count && extOamOrder.Count == extOam.Count ? extOamOrder[i] * 2 : 0x100;

        // extOam's entries from first on, up to those drawn before the entry upTo; the next one's index.
        private int EvaluateExtOam(int line, byte spriteSize0, byte spriteSize1, int first, int upTo)
        {
            int extra_left_right = extraLeftRight;
            var banks = extOamBank.Count == extOam.Count ? extOamBank : null;
            var trueX = extOamTrueX.Count == extOam.Count ? extOamTrueX : null;
            var orders = extOamOrder.Count == extOam.Count ? extOamOrder : null;
            var colors = extOamColors.Count == extOam.Count ? extOamColors : null;
            for (int ei = first; ei < extOam.Count; ei++)
            {
                if (orders != null && orders[ei] > upTo)
                    return ei;
                var (entry, high) = extOam[ei];
                ushort[] own = colors?[ei];
                AreaBank ebank = banks?[ei];
                int yy = (int)(entry >> 8 & 0xff);
                int spriteSize = (high & 2) != 0 ? spriteSize1 : spriteSize0;
                int row = (line - yy) & 0xff;
                if (row >= spriteSize)
                    continue;
                int x = (int)(entry & 0xff) + (high & 1) * 256;
                if (spriteWrapCentered && trueX != null && trueX[ei] != short.MinValue && (trueX[ei] & 0x1ff) == x)
                    x = trueX[ei];   // its whole x: a picture wider than 512 pixels never shows it on the other side
                else if (spriteWrapCentered)
                {
                    int centre = viewShiftX + (256 + extraRightCur - extraLeftCur) / 2;
                    x = ((x - (centre - 256)) & 0x1ff) + (centre - 256);
                }
                else if (x >= 256 + extra_left_right) x -= 512;
                x -= viewShiftX;
                if (x <= -(spriteSize + extra_left_right))
                    continue;
                int oam1 = (int)(entry >> 16);
                int objAdr = (oam1 & 0x100) != 0 ? objTileAdr2 : objTileAdr1;
                if ((oam1 & 0x8000) != 0)
                    row = spriteSize - 1 - row;
                int paletteBase = 0x80 + 16 * ((oam1 & 0xe00) >> 9);
                int prio = SpritePrioToPrio((oam1 & 0x3000) >> 12, (oam1 & 0x800) == 0);
                ushort z = (ushort)(paletteBase + (prio << 8));
                for (int col = 0; col < spriteSize; col += 8)
                {
                    if (col + x <= -8 - extra_left_right || col + x >= 256 + extra_left_right)
                        continue;
                    int usedCol = (oam1 & 0x4000) != 0 ? spriteSize - 1 - col : col;
                    int usedTile = ((((oam1 & 0xff) >> 4) + (row >> 3)) << 4) | (((oam1 & 0xf) + (usedCol >> 3)) & 0xf);
                    int addrIdx = (objAdr + usedTile * 16 + (row & 0x7)) & 0x7fff;
                    uint plane = (uint)(vram[addrIdx] | (vram[(addrIdx + 8) & 0x7fff] << 16));
                    if (ebank != null && (uint)(addrIdx - AreaBank.ObjFirst) < AreaBank.ObjWords - 8)
                        plane = (uint)(ebank.ObjChars[addrIdx - AreaBank.ObjFirst] | (ebank.ObjChars[addrIdx - AreaBank.ObjFirst + 8] << 16));   // port: its area's sprite set
                    else if (ebank?.LowChars != null && (uint)(addrIdx - AreaBank.LowFirst) < AreaBank.LowWords - 8)
                        plane = (uint)(ebank.LowChars[addrIdx - AreaBank.LowFirst] | (ebank.LowChars[addrIdx - AreaBank.LowFirst + 8] << 16));   // port: a sprite's own graphics
                    int px_left = IntMax(-(col + x + kPpuExtraLeftRight), 0);
                    int px_right = IntMin(256 + kPpuExtraLeftRight - (col + x), 8);
                    int dstIdx = col + x + px_left + kPpuExtraLeftRight;
                    for (int px = px_left; px < px_right; px++, dstIdx++)
                    {
                        int shift = (oam1 & 0x4000) != 0 ? px : 7 - px;
                        uint bits = plane >> shift;
                        int pixel = (int)((bits >> 0) & 1 | (bits >> 7) & 2 | (bits >> 14) & 4 | (bits >> 21) & 8);
                        if (pixel != 0 && (objBuffer[dstIdx] & 0xff) == 0)
                        {
                            if (own != null && (own[pixel] & 0x8000) != 0)
                            {
                                objBuffer[dstIdx] = z;   // the sprite's own color, as in EvaluateSprites
                                extObjColor[dstIdx] = ObjColor(own[pixel]);
                                trueColorLine = true;
                            }
                            else if (ebank != null)
                            {
                                // port: the open world, its area's colors (as a sprite's own colors)
                                objBuffer[dstIdx] = z;
                                extObjColor[dstIdx] = ObjColor(ebank.Colors[paletteBase + pixel]);
                                trueColorLine = true;
                            }
                            else
                                objBuffer[dstIdx] = (ushort)(z + pixel);
                        }
                    }
                }
            }
            return extOam.Count;
        }

        // ---- Port: extended OBJ layer (PC limits lifted) ----
        // Pictures drawn by mods next to the game's 128 OAM sprites: any number, any size, any of the 32768 colors,
        // no VRAM or palette used. They go through the sprite line buffer like OAM sprites (same priorities against
        // the backgrounds, behind the game's own sprites where both overlap), marked by color index 0x80 (color 0
        // of a sprite palette, which an OAM sprite never draws) with their own color kept in extObjColor.
        // The list is empty unless a mod draws, so the original game renders exactly as before.

        /// <summary>A picture: BGR555 colors as the CGRAM stores them, bit 15 set where it is opaque.</summary>
        public sealed class ExtImage
        {
            public readonly int Width, Height;
            public readonly ushort[] Pixels;
            public ExtImage(int width, int height, ushort[] pixels) { Width = width; Height = height; Pixels = pixels; }
        }

        /// <summary>One picture to draw: X, Y in OAM coordinates (screen pixels before the wide view shift).</summary>
        public struct ExtObj
        {
            public ExtImage Image;
            public int SrcX, SrcY, Width, Height;   // part of the image
            public int X, Y;
            public byte Priority;                  // 0-3 like the OAM priority bits
            public bool HFlip, VFlip, Flash;       // Flash: drawn lighter (a hit sprite)
            public bool Top;                       // above everything, the HUD and text included (mods' menus)
            public bool Screen;                    // X, Y fixed on the screen (the HUD): the view shift is taken when drawn
            public bool Front;                     // in front of the game's own sprites where both overlap
            public bool Shadow;                    // the game's own shadow of a sprite, drawn as a picture (the HD shadows add none there)
            public int[] FrontRects;               // in front of them only in these rectangles (x0, y0, x1, y1 each, as X, Y)
            public string Of;                      // on the HUD: what it is a part of there (IHostServices.HudPictureShift); null: nothing told
        }

        /// <summary>Front to back. Filled by the mod layer during a game frame, emptied before the next one.</summary>
        public readonly System.Collections.Generic.List<ExtObj> extObjs = new();

        /// <summary>
        /// Mods' HUD pictures (front to back), drawn into the game's HUD layer (BG3) as its own high priority tiles:
        /// X, Y in the HUD's own coordinates, so BG3's scroll, windows, mosaic, color math and fades act on them
        /// exactly as on the game's HUD (a warp's mosaic, the spotlight, a transition...).
        /// </summary>
        public readonly System.Collections.Generic.List<ExtObj> hudObjs = new();

        /// <summary>
        /// The HUD's pieces shown elsewhere than the game puts them (ZeldaGame/HudView), front to back, X and Y as in
        /// <see cref="hudObjs"/>: drawn over the finished lines, on the whole picture (its wide sides, black or not), with
        /// BG3's scroll, mosaic and windows and the picture's brightness. Empty: nothing of it runs.
        /// </summary>
        public readonly System.Collections.Generic.List<ExtObj> hudPieces = new();
        /// <summary>The mods' HUD pictures that stay where they are (the others are on a piece moved): null, all of <see cref="hudObjs"/>.</summary>
        public System.Collections.Generic.List<ExtObj> hudKept;
        /// <summary>The pieces show whatever the layers, the windows and the brightness are (the player moves them).</summary>
        public bool hudAlways;
        private System.Collections.Generic.List<ExtObj> HudPictures => hudKept ?? hudObjs;

        private void DrawHudPieces(int line)
        {
            if (forcedBlank && !hudAlways || !hudAlways && !IsScreenEnabled(0, 2))
                return;
            int scale = GetCurrentRenderScale(renderFlags);
            if (scale != 1 && !hudAlways)
                return;
            BgLayer bg = bgLayer[2];
            int hs = hudAlways ? 0 : bg.hScroll & 0x3ff, vs = hudAlways ? 0 : bg.vScroll & 0x3ff;
            if (hs >= 0x200) hs -= 0x400;
            if (vs >= 0x200) vs -= 0x400;
            if (vs <= -224)
                return;   // the item menu is all the way down: the HUD is past the picture's foot
            bool mos = !hudAlways && IsMosaicEnabled(2);
            int m = Math.Max(1, (int)mosaicSize);
            int hy = (mos ? mosaicModulo[line] : line) - 1 + vs;
            int from = -extraLeftRight, to = 256 + extraLeftRight;
            PpuWindows win = hudAlways || !IsScreenWindowed(0, 2) ? PpuWindowsClear(0) : PpuWindowsCalc(2, true);
            // (a black side beside the room is as the picture's edge next to it)
            win.edges[0] = (short)from;
            win.edges[win.nr] = (short)to;
            int start = (line - 1) * (int)renderPitch * scale;
            if (start < 0)
                return;
            var span = CollectionsMarshal.AsSpan(hudPieces);
            for (int n = span.Length - 1; n >= 0; n--)   // (the front one last)
            {
                ref var o = ref span[n];
                int row = hy - o.Y;
                if ((uint)row >= (uint)o.Height || o.Image == null)
                    continue;
                int src = (o.SrcY + (o.VFlip ? o.Height - 1 - row : row)) * o.Image.Width + o.SrcX;
                for (int windex = 0; windex < win.nr; windex++)
                {
                    if ((win.bits & (1 << windex)) != 0)
                        continue;
                    int left = Math.Max(win.edges[windex], o.X - hs - (mos ? m : 0)), right = Math.Min(win.edges[windex + 1], o.X - hs + o.Width + (mos ? m : 0));
                    for (int x = left; x < right; x++)
                    {
                        int c = (mos ? x - (((x % m) + m) % m) : x) + hs - o.X;
                        if ((uint)c >= (uint)o.Width)
                            continue;
                        ushort px = o.Image.Pixels[src + (o.HFlip ? o.Width - 1 - c : c)];
                        if ((px & 0x8000) == 0)
                            continue;
                        uint color = hudAlways ? Bright(px) : Rgb((ushort)(px & 0x7fff));
                        if (enhCapture && line <= 240)
                        {
                            ref uint info = ref enhInfo[(line - 1) * kPpuXPixels + x + kPpuExtraLeftRight];
                            info = info & ~0xfu | 2;   // the HUD's layer: the HD effects leave it as it is
                        }
                        int dst = start + (x - from) * 4 * scale;
                        for (int sy = 0; sy < scale; sy++)
                            for (int sx = 0; sx < scale; sx++)
                                if (dst + sy * (int)renderPitch + sx * 4 + 4 <= renderBuffer.Length)
                                    WriteUint32(renderBuffer, dst + sy * (int)renderPitch + sx * 4, color);
                    }
                }
            }
        }

        private readonly ushort[][] hudColor = { new ushort[kPpuXPixels], new ushort[kPpuXPixels] };
        private readonly bool[] hudLine = new bool[2];

        // The old renderer: the mods' HUD pixel at screen (x, y) after the mosaic (BG3's scroll applied here).
        private bool HudPixel(int x, int y, out int color)
        {
            color = 0;
            int hs = bgLayer[2].hScroll & 0x3ff, vs = bgLayer[2].vScroll & 0x3ff;
            if (hs >= 0x200) hs -= 0x400;
            if (vs >= 0x200) vs -= 0x400;
            int hx = x + hs, hy = y - 1 + vs;
            foreach (ref var o in CollectionsMarshal.AsSpan(HudPictures))
            {
                int row = hy - o.Y, c = hx - o.X;
                if ((uint)row >= (uint)o.Height || (uint)c >= (uint)o.Width || o.Image == null)
                    continue;
                ushort px = o.Image.Pixels[(o.SrcY + (o.VFlip ? o.Height - 1 - row : row)) * o.Image.Width + o.SrcX + (o.HFlip ? o.Width - 1 - c : c)];
                if ((px & 0x8000) == 0)
                    continue;
                color = px & 0x7fff;
                return true;
            }
            return false;
        }

        // Index 0x80 on BG3 (its own pixels use 0x00-0x1f in mode 1): a mods' HUD pixel, color in hudColor.
        private void DrawHudObjs(int y, int subIdx, ushort zhi)
        {
            hudLine[subIdx] = false;
            if (HudPictures.Count == 0 || !IsScreenEnabled(subIdx, 2))
                return;
            PpuWindows win = GetWindows(subIdx, 2);
            BgLayer bg = bgLayer[2];
            int hs = bg.hScroll & 0x3ff, vs = bg.vScroll & 0x3ff;
            if (hs >= 0x200) hs -= 0x400;
            if (vs >= 0x200) vs -= 0x400;
            bool mos = IsMosaicEnabled(2);
            int m = Math.Max(1, (int)mosaicSize);
            int hy = (mos ? mosaicModulo[y] : y) - 1 + vs;   // the HUD row this line shows (like the layer's yy)
            var span = CollectionsMarshal.AsSpan(HudPictures);
            ushort[] dstz = bgBuffers[subIdx];
            ushort[] col = hudColor[subIdx];
            ushort z = (ushort)(zhi + 0x80);
            for (int windex = 0; windex < win.nr; windex++)
            {
                if ((win.bits & (1 << windex)) != 0)
                    continue;
                for (int sx = win.edges[windex]; sx < win.edges[windex + 1]; sx++)
                {
                    int dst = sx + kPpuExtraLeftRight;
                    if ((uint)dst >= kPpuXPixels || z <= dstz[dst])
                        continue;
                    int mx = mos ? sx - (((sx % m) + m) % m) : sx;
                    int hx = mx + hs;
                    for (int n = 0; n < span.Length; n++)
                    {
                        ref var o = ref span[n];
                        int row = hy - o.Y, c = hx - o.X;
                        if ((uint)row >= (uint)o.Height || (uint)c >= (uint)o.Width || o.Image == null)
                            continue;
                        ushort px = o.Image.Pixels[(o.SrcY + (o.VFlip ? o.Height - 1 - row : row)) * o.Image.Width + o.SrcX + (o.HFlip ? o.Width - 1 - c : c)];
                        if ((px & 0x8000) == 0)
                            continue;
                        dstz[dst] = z;
                        col[dst] = (ushort)(px & 0x7fff);
                        hudLine[subIdx] = true;
                        break;
                    }
                }
            }
        }
        private readonly ushort[] extObjColor = new ushort[kPpuXPixels];
        private bool extObjLine;   // the current line has extended OBJ pixels
        private readonly ushort[] extTopColor = new ushort[kPpuXPixels];   // Top pictures: color | 0x8000
        private bool extTopLine;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private uint Color(ushort v, int i, int screen = 0)
        {
            // OBJ pixels have layer 4 or 6 in bits 8-11; color 0 of a sprite palette there (0x80, 0x90... never drawn
            // by an OBJ) is an extended OBJ pixel or a sprite's own color.
            if ((v & 0x8f) == 0x80 && extObjLine && (v & 0x0d00) == 0x0400)
                return extObjColor[i];
            // A mods' HUD pixel on BG3 (index 0x80 there: the layer's own use 0x00-0x1f).
            if ((v & 0xff) == 0x80 && (v & 0x0f00) == 0x0200 && hudLine[screen])
                return hudColor[screen][i];
            // A mods' tile pixel on BG1 / BG2 (palette index 0, never drawn by the layer itself).
            if (IsColorTilePixel(v))
                return extBgColor[screen][i];
            // The backdrop (layer 5, nothing drawn) shows the mods' backdrop pictures where they are.
            if (v == 0x0500 && extBackLine && extBackColor[i] != 0)
                return (uint)(extBackColor[i] & 0x7fff);
            return cgram[v & 0xff];
        }

        // A mods' tile pixel on BG1 / BG2: palette index 0, never drawn by the layer itself (the backdrop is 0x0500).
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool IsColorTilePixel(ushort v) => (v & 0x0eff) == 0 && (extBgTiles != null || m7Tiles != null || extBankSource != null);   // (port: the open world's banks too)

        // ---- Port: the mods' backdrop layer ----
        // Pictures behind every layer of the game, seen wherever the game shows its backdrop color (nothing drawn
        // on the main screen there): skies, parallax, a picture under a room without floor. Empty unless a mod
        // draws, so the original game renders exactly as before.

        /// <summary>Front to back. Filled by the mod layer during a game frame, emptied before the next one.</summary>
        public readonly System.Collections.Generic.List<ExtObj> backObjs = new();
        private readonly ushort[] extBackColor = new ushort[kPpuXPixels];   // color | 0x8000, 0 = the game's backdrop
        private bool extBackLine;

        private void EvaluateBackObjs(int line)
        {
            if (extBackLine)
                Array.Clear(extBackColor);
            extBackLine = false;
            var span = CollectionsMarshal.AsSpan(backObjs);
            for (int n = 0; n < span.Length; n++)
            {
                ref var o = ref span[n];
                int row = line - o.Y;
                if ((uint)row >= (uint)o.Height || o.Image == null)
                    continue;
                int x0 = o.X - viewShiftX;
                int src = (o.SrcY + (o.VFlip ? o.Height - 1 - row : row)) * o.Image.Width + o.SrcX;
                int c0 = Math.Max(0, -(x0 + kPpuExtraLeftRight)), c1 = Math.Min(o.Width, kPpuXPixels - kPpuExtraLeftRight - x0);
                for (int c = c0; c < c1; c++)
                {
                    int dst = x0 + c + kPpuExtraLeftRight;
                    ushort px = o.Image.Pixels[src + (o.HFlip ? o.Width - 1 - c : c)];
                    if ((px & 0x8000) == 0 || extBackColor[dst] != 0)
                        continue;
                    extBackColor[dst] = px;
                    extBackLine = true;
                }
            }
        }

        private uint Rgb(ushort c) =>
            (uint)(brightnessMult[c & 0x1f] << 16 | brightnessMult[(c >> 5) & 0x1f] << 8 | brightnessMult[(c >> 10) & 0x1f]);

        // The same at the screen's full brightness, whatever it is now.
        private static uint Bright(ushort c)
        {
            static uint Eight(int v) => (uint)(v << 3 | v >> 2);
            return Eight(c & 0x1f) << 16 | Eight(c >> 5 & 0x1f) << 8 | Eight(c >> 10 & 0x1f);
        }

        private static bool InRects(int[] r, int x, int y)
        {
            if (r == null)
                return false;
            for (int i = 0; i + 3 < r.Length; i += 4)
                if (x >= r[i] && y >= r[i + 1] && x < r[i + 2] && y < r[i + 3])
                    return true;
            return false;
        }

        private bool EvaluateExtObjs(int line)
        {
            var span = CollectionsMarshal.AsSpan(extObjs);
            for (int n = 0; n < span.Length; n++)
            {
                ref var o = ref span[n];
                int row = line - (o.Screen ? o.Y - viewShiftY : o.Y);   // the HUD: placed with this picture's view shift
                if ((uint)row >= (uint)o.Height || o.Image == null)
                    continue;
                int x0 = o.Screen ? o.X : o.X - viewShiftX;
                int src = (o.SrcY + (o.VFlip ? o.Height - 1 - row : row)) * o.Image.Width + o.SrcX;
                ushort z = (ushort)(0x80 + (SpritePrioToPrio(o.Priority & 3, true) << 8));
                int c0 = Math.Max(0, -(x0 + kPpuExtraLeftRight)), c1 = Math.Min(o.Width, kPpuXPixels - kPpuExtraLeftRight - x0);
                for (int c = c0; c < c1; c++)
                {
                    int dst = x0 + c + kPpuExtraLeftRight;
                    ushort px = o.Image.Pixels[src + (o.HFlip ? o.Width - 1 - c : c)];
                    if ((px & 0x8000) == 0)
                        continue;
                    if (o.Flash)   // halfway to white
                        px = (ushort)(((px & 0x7bde) >> 1) + 0x3def);
                    if (o.Top)
                    {
                        if (extTopColor[dst] == 0)
                        {
                            extTopColor[dst] = (ushort)(px | 0x8000);
                            extTopLine = true;
                        }
                        continue;
                    }
                    if ((objBuffer[dst] & 0xff) != 0 && (!(o.Front || InRects(o.FrontRects, o.X + c, line)) || (objBuffer[dst] & 0xff) == 0x80))
                        continue;   // a game sprite's pixel there (kept unless this one is in front), or a mod's in front of it
                    objBuffer[dst] = z;
                    extObjColor[dst] = ObjColor(px);   // (as the game fades its own sprites)
                    extObjLine = true;
                }
            }
            return extObjLine;
        }

        // ---- Public API ----

        public void RunLine(int line)
        {
            if (line != 0)
            {
                if (mosaicSize != lastMosaicModulo)
                {
                    int mod = mosaicSize;
                    lastMosaicModulo = (byte)mod;
                    for (int i = 0, j = 0; i < mosaicModulo.Length; i++)
                    {
                        mosaicModulo[i] = (byte)(i - j);
                        j = (j + 1 == mod) ? 0 : j + 1;
                    }
                }

                ClearBackdrop(objBuffer);
                trueColorLine = false;
                lineHasSprites = !forcedBlank && EvaluateSprites(line - 1 - viewShiftY);  // wide camera: world line
                extObjLine = trueColorLine;
                if (extObjs.Count != 0 && !forcedBlank)
                    lineHasSprites |= EvaluateExtObjs(line - 1 - viewShiftY);
                if ((backObjs.Count != 0 || extBackLine) && !forcedBlank)
                    EvaluateBackObjs(line - 1 - viewShiftY);

                if (line >= 225 + extraBottomCur)
                {
                    int clrOfs = (line - 1) * (int)renderPitch;
                    int clrLen = 4 * (256 + extraLeftRight * 2);
                    if (clrOfs >= 0 && clrOfs + clrLen <= renderBuffer.Length)
                        Array.Clear(renderBuffer, clrOfs, clrLen);
                    if (hudPieces.Count != 0)
                        DrawHudPieces(line);   // (under a picture shorter than the screen: Link's death on a taller one)
                    return;
                }

                if ((renderFlags & kPpuRenderFlags_NewRenderer) != 0)
                {
                    DrawWholeLine(line);
                }
                else
                {
                    if (mode == 7)
                        CalculateMode7Starts(line);
                    for (int x = 0; x < 256; x++)
                        HandlePixel(x, line);

                    int dst = (line - 1) * (int)renderPitch;
                    if (extraLeftRight != 0 && dst >= 0)
                    {
                        int clr1Len = 4 * extraLeftRight;
                        int clr2Ofs = dst + 4 * (256 + extraLeftRight);
                        if (dst + clr1Len <= renderBuffer.Length)
                            Array.Clear(renderBuffer, dst, clr1Len);
                        if (clr2Ofs + clr1Len <= renderBuffer.Length)
                            Array.Clear(renderBuffer, clr2Ofs, clr1Len);
                    }
                }
                if (hudPieces.Count != 0)
                    DrawHudPieces(line);
                if (extTopLine)
                    DrawExtTop(line);
            }
        }

        // The Top pictures over the finished line (same pixel layout as both renderers write).
        private void DrawExtTop(int line)
        {
            extTopLine = false;
            int dstOrg = (line - 1) * (int)renderPitch;
            int visible = 256 + extraLeftRight * 2;
            for (int i = 0; i < kPpuXPixels; i++)
            {
                ushort c = extTopColor[i];
                if (c == 0)
                    continue;
                extTopColor[i] = 0;
                if (enhCapture && line >= 1 && line <= 240)
                    enhInfo[(line - 1) * kPpuXPixels + i] = enhInfo[(line - 1) * kPpuXPixels + i] & ~0xfu | 2;   // like the HUD: the HD effects leave it as it is
                int x = i - kPpuExtraLeftRight + extraLeftRight;
                if ((uint)x < (uint)visible && dstOrg >= 0 && dstOrg + x * 4 + 4 <= renderBuffer.Length)
                    WriteUint32(renderBuffer, dstOrg + x * 4, Rgb(c));
            }
        }

        public byte Read(byte adr)
        {
            switch (adr)
            {
                case 0x34:
                case 0x35:
                case 0x36:
                    int result = m7matrix[0] * (m7matrix[1] >> 8);
                    return (byte)((result >> (8 * (adr - 0x34))) & 0xff);
            }
            return 0xff;
        }

        public void Write(byte adr, byte val)
        {
            switch (adr)
            {
                case 0x00: // INIDISP
                    brightness = (byte)(val & 0xf);
                    forcedBlank = (val & 0x80) != 0;
                    break;
                case 0x01:
                    break;
                case 0x02:
                    oamAdr = (ushort)((oamAdr & ~0xff) | val);
                    oamSecondWrite = false;
                    break;
                case 0x03:
                    oamAdr = (ushort)((oamAdr & ~0xff00) | ((val & 1) << 8));
                    oamSecondWrite = false;
                    break;
                case 0x04:
                    if (!oamSecondWrite)
                    {
                        oamBuffer = val;
                    }
                    else
                    {
                        if (oamAdr < 0x110)
                            oam[oamAdr++] = (ushort)((val << 8) | oamBuffer);
                    }
                    oamSecondWrite = !oamSecondWrite;
                    break;
                case 0x05: // BGMODE
                    mode = (byte)(val & 0x7);
                    bg3Priority = (val & 0x08) != 0; // bit 3 = BG3 priority in mode 1
                    break;
                case 0x06: // MOSAIC
                    mosaicSize = (byte)((val >> 4) + 1);
                    mosaicEnabled = (byte)(mosaicSize > 1 ? val : 0);
                    break;
                case 0x07: // BG1SC
                case 0x08:
                case 0x09:
                case 0x0a:
                    bgLayer[adr - 7].tilemapWider = (val & 0x1) != 0;
                    bgLayer[adr - 7].tilemapHigher = (val & 0x2) != 0;
                    bgLayer[adr - 7].tilemapAdr = (ushort)((val & 0xfc) << 8);
                    break;
                case 0x0b: // BG12NBA
                    bgLayer[0].tileAdr = (ushort)((val & 0xf) << 12);
                    bgLayer[1].tileAdr = (ushort)((val & 0xf0) << 8);
                    break;
                case 0x0c: // BG34NBA
                    bgLayer[2].tileAdr = (ushort)((val & 0xf) << 12);
                    bgLayer[3].tileAdr = (ushort)((val & 0xf0) << 8);
                    break;
                case 0x0d: // BG1HOFS
                    m7matrix[6] = (short)(((val << 8) | m7prev) & 0x1fff);
                    m7prev = val;
                    goto case 0x0f;
                case 0x0f:
                case 0x11:
                case 0x13:
                    bgLayer[(adr - 0xd) / 2].hScroll = (ushort)((((val << 8) | (scrollPrev & 0xf8) | (scrollPrev2 & 0x7)) + (interpOn ? interpH[(adr - 0xd) / 2] : 0)) & 0x3ff);
                    scrollPrev = val;
                    scrollPrev2 = val;
                    break;
                case 0x0e: // BG1VOFS
                    m7matrix[7] = (short)(((val << 8) | m7prev) & 0x1fff);
                    m7prev = val;
                    goto case 0x10;
                case 0x10:
                case 0x12:
                case 0x14:
                    bgLayer[(adr - 0xe) / 2].vScroll = (ushort)((((val << 8) | scrollPrev) + (interpOn ? interpV[(adr - 0xe) / 2] : 0)) & 0x3ff);
                    scrollPrev = val;
                    break;
                case 0x15: // VMAIN
                    if ((val & 3) == 0)
                        vramIncrement = 1;
                    else if ((val & 3) == 1)
                        vramIncrement = 32;
                    else
                        vramIncrement = 128;
                    vramIncrementOnHigh = (val & 0x80) != 0;
                    break;
                case 0x16: // VMADDL
                    vramPointer = (ushort)((vramPointer & 0xff00) | val);
                    break;
                case 0x17: // VMADDH
                    vramPointer = (ushort)((vramPointer & 0x00ff) | (val << 8));
                    break;
                case 0x18: // VMDATAL
                {
                    ushort vramAdr = vramPointer;
                    vram[vramAdr & 0x7fff] = (ushort)((vram[vramAdr & 0x7fff] & 0xff00) | val);
                    if (!vramIncrementOnHigh) vramPointer += vramIncrement;
                    break;
                }
                case 0x19: // VMDATAH
                {
                    ushort vramAdr = vramPointer;
                    vram[vramAdr & 0x7fff] = (ushort)((vram[vramAdr & 0x7fff] & 0x00ff) | (val << 8));
                    if (vramIncrementOnHigh) vramPointer += vramIncrement;
                    break;
                }
                case 0x1a: // M7SEL
                    m7largeField = (val & 0x80) != 0;
                    m7charFill = (val & 0x40) != 0;
                    m7yFlip = (val & 0x2) != 0;
                    m7xFlip = (val & 0x1) != 0;
                    break;
                case 0x1b: // M7A
                case 0x1c:
                case 0x1d:
                case 0x1e:
                    m7matrix[adr - 0x1b] = (short)((val << 8) | m7prev);
                    m7prev = val;
                    break;
                case 0x1f:
                case 0x20:
                    m7matrix[adr - 0x1b] = (short)(((val << 8) | m7prev) & 0x1fff);
                    m7prev = val;
                    break;
                case 0x21:
                    cgramPointer = val;
                    cgramSecondWrite = false;
                    break;
                case 0x22:
                    if (!cgramSecondWrite)
                    {
                        cgramBuffer = val;
                    }
                    else
                    {
                        cgram[cgramPointer++] = (ushort)((val << 8) | cgramBuffer);
                    }
                    cgramSecondWrite = !cgramSecondWrite;
                    break;
                case 0x23: // W12SEL
                    windowsel = (windowsel & ~0xffu) | val;
                    break;
                case 0x24: // W34SEL
                    windowsel = (windowsel & ~0xff00u) | ((uint)val << 8);
                    break;
                case 0x25: // WOBJSEL
                    windowsel = (windowsel & ~0xff0000u) | ((uint)val << 16);
                    break;
                case 0x26:
                    window1left = val;
                    break;
                case 0x27:
                    window1right = val;
                    break;
                case 0x28:
                    window2left = val;
                    break;
                case 0x29:
                    window2right = val;
                    break;
                case 0x2a: // WBGLOG
                    break;
                case 0x2b: // WOBJLOG
                    break;
                case 0x2c: // TM
                    screenEnabled[0] = val;
                    break;
                case 0x2d: // TS
                    screenEnabled[1] = val;
                    break;
                case 0x2e: // TMW
                    screenWindowed[0] = val;
                    break;
                case 0x2f: // TSW
                    screenWindowed[1] = val;
                    break;
                case 0x30: // CGWSEL
                    addSubscreen = (val & 0x2) != 0;
                    preventMathMode = (byte)((val & 0x30) >> 4);
                    clipMode = (byte)((val & 0xc0) >> 6);
                    break;
                case 0x31: // CGADSUB
                    subtractColor = (val & 0x80) != 0;
                    halfColor = (val & 0x40) != 0;
                    mathEnabled = (byte)(val & 0x3f);
                    break;
                case 0x32: // COLDATA
                    if ((val & 0x80) != 0) fixedColorB = (byte)(val & 0x1f);
                    if ((val & 0x40) != 0) fixedColorG = (byte)(val & 0x1f);
                    if ((val & 0x20) != 0) fixedColorR = (byte)(val & 0x1f);
                    break;
                case 0x33:
                    m7extBg_always_zero = (val & 0x40) != 0;
                    break;
                default:
                    break;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void WriteUint32(byte[] buffer, int offset, uint value)
        {
            buffer[offset] = (byte)(value);
            buffer[offset + 1] = (byte)(value >> 8);
            buffer[offset + 2] = (byte)(value >> 16);
            buffer[offset + 3] = (byte)(value >> 24);
        }

        public void SaveLoad(BinaryWriter writer)
        {
            Saveload((data, offset, length) =>
            {
                writer.Write(data, offset, length);
            });
        }

        public void SaveLoad(BinaryReader reader)
        {
            Saveload((data, offset, length) =>
            {
                byte[] read = reader.ReadBytes(length);
                Array.Copy(read, 0, data, offset, Math.Min(read.Length, length));
            });
        }

        public void LoadState(BinaryReader reader)
        {
            SaveLoad(reader);
        }
    }
}
