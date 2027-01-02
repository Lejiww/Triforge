using System;
using System.IO;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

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

    public partial class Ppu
    {
        public const int kEnableLargeScreen = 1;
        // The C allows 96 extra columns per side (2:1). The port goes to 160 (576 wide, about 2.4:1 at 240 lines)
        // for 21:9 screens, and to kPpuMostLeftRight for the 32:9 ones; past 512 the 9-bit OAM x and the 64-tile tilemaps
        // need the port's helpers (see oamTrueX, ReachesFar and PatchExtRow).
        public const int kPpuExtraLeftRight = kEnableLargeScreen != 0 ? 160 : 0;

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
        public int extraLeftCur, extraRightCur, extraLeftRight, extraBottomCur;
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
        private readonly uint[] shownColors = new uint[0x8000];   // each color as it is seen at that brightness
        /// <summary>Another picture's colors are seen as this one's.</summary>
        internal bool ShowsAs(Ppu other) => other.shownColors != null && lastBrightnessMult == other.lastBrightnessMult;
        public byte[] brightnessMultHalf = new byte[32 * 2];
        public ushort[] cgram = new ushort[0x100];
        public byte[] mosaicModulo;
        public uint[] colorMapRgb = new uint[256];
        public ushort[][] bgBuffers = new ushort[2][];
        public ushort[] objBuffer;
        // The map supplies this only while a two-level crossing is in use.
        // Clip before filling the sprite buffer so an actor on the other
        // level can still draw at exactly the same screen pixel.
        public static Func<int,int,int,bool> PassageCover;
        // Map atmosphere is drawn over the world, before movable HUD pieces and top pictures.
        internal static Action<Ppu, int> FieldEffect;
        private static bool UnderRoof(int entry,int x,int y)
        {
            int owner=ZeldaGame.OamOwners.Of[entry];
            return owner is >=1 and <=17 && PassageCover(owner-2,x,y);
        }
        private static bool UnderRoofExtra(int entry,int x,int y)
        {
            var slots=ZeldaGame.ExtSpriteSlots.OamSlot;
            if((uint)entry>=slots.Count)return false;
            int slot=slots[entry];
            if(slot is <=-2 and >=-18)slot=-3-slot;
            else if(slot<0)return false;
            return PassageCover(slot,x,y);
        }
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
            MakeRoom(kPpuExtraLeftRight, 240);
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
            extEntriesOf = default;
            colorLineOf[0] = colorLineOf[1] = default;
            BeginMix();
            if (hudApart)
            {
                hudApartPixels ??= new uint[roomWidth * 240];
                Array.Clear(hudApartPixels);
            }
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
                for (int c = 0; c < shownColors.Length; c++)
                    shownColors[c] = brightnessMult[c >> 10] | (uint)brightnessMult[c >> 5 & 0x1f] << 8 | (uint)brightnessMult[c & 0x1f] << 16;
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
            Array.Fill(buf, kBackdrop);
        }

        // Window calculation helper struct
        private struct PpuWindows
        {
            public WindowEdges edges;
            public int nr;
            public byte bits;
        }

        // (held in the structure itself: a line asks for several windows, an array for each would be garbage by the megabyte)
        [InlineArray(6)]
        private struct WindowEdges { private short _edge; }

        private PpuWindows PpuWindowsClear(int layer)
        {
            PpuWindows win = default;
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
            PpuWindows win = default;
            uint winflags = GetWindowFlags(layer);
            int wsx = wide ? viewShiftX : 0;   // wide camera: windows move with the world layers
            int window1left = this.window1left - wsx, window1right = this.window1right - wsx;
            int window2left = this.window2left - wsx, window2right = this.window2right - wsx;
            int nr = 1;
            int window_right = 256 + (wide ? extraRightCur : 0);
            win.edges[0] = (short)(-(wide ? extraLeftCur : 0));
            win.edges[1] = (short)window_right;
            if (wide && wholeWindow is { } whole)
            {
                window1left = Math.Max(whole.Left - wsx, win.edges[0]);
                window1right = Math.Min(whole.Right - wsx, window_right - 1);
            }
            // port: of both only what lies in this picture (one that lies past its side, the camera far from the console's screen, is none)
            (window1left, window1right) = (Math.Max(window1left, win.edges[0]), Math.Min(window1right, window_right - 1));
            (window2left, window2right) = (Math.Max(window2left, win.edges[0]), Math.Min(window2right, window_right - 1));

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

        // For each byte of a tile's row, its 8 bits as 8 bytes of 0 or 1: the first pixel in the lowest byte, and the same mirrored.
        private static readonly ulong[] s_bitsToRight = SpreadBits(false), s_bitsToLeft = SpreadBits(true);

        private static ulong[] SpreadBits(bool flip)
        {
            var spread = new ulong[256];
            for (int b = 0; b < 256; b++)
                for (int i = 0; i < 8; i++)
                    spread[b] |= (ulong)(b >> (flip ? i : 7 - i) & 1) << 8 * i;
            return spread;
        }

        /// <summary>A tile's row, 8 bits of each of its 4 planes, as the numbers of its 8 pixels, a byte each.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static ulong EightPixels(uint bits, bool flip)
        {
            ulong[] spread = flip ? s_bitsToLeft : s_bitsToRight;
            return spread[bits & 0xff] | spread[bits >> 8 & 0xff] << 1 | spread[bits >> 16 & 0xff] << 2 | spread[bits >> 24] << 3;
        }

        /// <summary>Lays 8 pixels at once over those that are farther back; 0 is see-through.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void LayTile(ulong pixels, ushort z, ushort[] dstz, int at)
        {
            if (!Vector128.IsHardwareAccelerated)   // (32-bit ARM: one by one is faster there)
            {
                for (int i = at; pixels != 0; i++, pixels >>= 8)
                {
                    uint pixel = (uint)pixels & 0xff;
                    if (pixel != 0 && z > dstz[i])
                        dstz[i] = (ushort)(z + pixel);
                }
                return;
            }
            var row = dstz.AsSpan(at, 8);
            var under = Vector128.Create<ushort>(row);
            var over = Vector128.WidenLower(Vector128.CreateScalar(pixels).AsByte());
            var shows = Vector128.GreaterThan(over, Vector128<ushort>.Zero) & Vector128.GreaterThan(Vector128.Create(z), under);
            Vector128.ConditionalSelect(shows, over + Vector128.Create(z), under).CopyTo(row);
        }

        private void DrawBackground_4bpp(int y, bool sub, int layer, ushort zhi, ushort zlo)
        {
            int subIdx = sub ? 1 : 0;
            if (!IsScreenEnabled(subIdx, layer))
            {
                // port: the mods' foreground tiles where the game has no BG1 (gone with the ground: game over)
                if (layer == 0 && (extBgTiles != null || extRecolored != null) && (IsScreenEnabled(1, 1) || !sub && IsScreenEnabled(0, 1)))
                    DrawColorTilesOnly(y, sub, zhi, zlo);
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
            ExtBgTile[] cl = layer < 2 && (extBgTiles != null || extGroundTiles != null || extRecolored != null) ? ColorTileRow(layer, bglayer, yy, shiftX) : null;   // port: mods' tiles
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
                int dstzBase = win.edges[windex] + roomSide;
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
                        DrawColorTile(ct0, crow, x & 7, curw, ct0.High ? zhi : zlo, dstz, dstzBase, subIdx, zlo);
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
                        DrawColorTile(ct, crow, 0, 8, ct.High ? zhi : zlo, dstz, dstzBase, subIdx, zlo);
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
                        LayTile(EightPixels(bits, (tile & 0x4000) != 0), z, dstz, dstzBase);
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
                        DrawColorTile(ct1, crow, 0, w, ct1.High ? zhi : zlo, dstz, dstzBase, subIdx, zlo);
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
                int dstzBase = win.edges[windex] + roomSide;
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
            ExtBgTile[] cl = layer < 2 && extRecolored?[layer] != null ? ColorTileRow(layer, bglayer, yy, shiftX) : null;   // port: a mod's colors
            int tileadr = bgLayer[layer].tileAdr;
            int tileadr1 = tileadr + 7 - (yy & 0x7);
            int tileadr0 = tileadr + (yy & 0x7);

            for (int windex = 0; windex < win.nr; windex++)
            {
                if ((win.bits & (1 << windex)) != 0)
                    continue;
                int sx = win.edges[windex];
                int dstzBase = sx + roomSide;
                int dstzEnd = win.edges[windex + 1] + roomSide;
                ushort[] dstz = bgBuffers[subIdx];
                int x = (int)((uint)(sx + shiftX + bglayer.hScroll));
                int tpIdx = (x >> 8) & 1;
                int tp = (tpIdx == 0 ? tp0base : tp1base) + ((x >> 3) & 0x1f);
                int tp_last = (tpIdx == 0 ? tp0base : tp1base) + 31;
                int tp_next = (tpIdx == 0 ? tp1base : tp0base);
                int li = ext ? ((extWorldLeft + shiftX + sx) >> 3) - extFirst : 0;   // port: extended tilemap
                int cti = cl != null ? ((colorWorldLeft + shiftX + sx) >> 3) - colorFirst : 0;
                x &= 7;
                // (port: left of the SNES screen, sx < 0, its own place in the mosaic's block - the table starts at 0 -
                // not the first pixel's: the wide picture's left columns streaked)
                int w = sx < 0 ? mosaicSize - (((sx % mosaicSize) + mosaicSize) % mosaicSize)
                              : mosaicSize - (sx - mosaicModulo[sx >= roomWidth ? roomWidth - 1 : sx]);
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
                    if (cl != null && (uint)cti < (uint)extLineLen && cl[cti] is { } ct)
                    {
                        int at = (yy & 7) * 8 + x;
                        ushort px = ct.Pixels[at];
                        z = ct.High ? zhi : zlo;
                        bool behind = px == 0 && !sub && ct.Behind != 0 && (ct.BehindAt >> at & 1) != 0;   // (as DrawColorTile)
                        if (behind)
                            (px, z) = (ct.Behind, (ushort)(zlo & 0x0f00));
                        for (int i = 0; i < w && (px & 0x8000) != 0; i++)
                            if (behind ? dstz[dstzBase + i] == kBackdrop : z > dstz[dstzBase + i])
                            {
                                dstz[dstzBase + i] = z;
                                extBgColor[subIdx][dstzBase + i] = (ushort)(px & 0x7fff);
                            }
                    }
                    else if (pixel != 0)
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
                        if (tp != tp_last) tp += 1;
                        else { tp = tp_next; tp_next = tp_last - 31; tp_last = tp + 31; }   // (port: a wide picture may go on to a third map, as without the mosaic)
                        li++;
                        cti++;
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
                int dstzBase = sx + roomSide;
                int dstzEnd = win.edges[windex + 1] + roomSide;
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
                              : mosaicSize - (sx - mosaicModulo[sx >= roomWidth ? roomWidth - 1 : sx]);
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
                        if (tp != tp_last) tp += 1;
                        else { tp = tp_next; tp_next = tp_last - 31; tp_last = tp + 31; }   // (port: a wide picture may go on to a third map, as without the mosaic)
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
                int srcBase = left + roomSide;
                int dstBase = left + roomSide;
                if (clear_backdrop)
                {
                    Array.Copy(objBuffer, srcBase, bgBuffers[subIdx], dstBase, width);
                }
                else
                {
                    ReadOnlySpan<ushort> src = objBuffer.AsSpan(srcBase, width);
                    Span<ushort> dst = bgBuffers[subIdx].AsSpan(dstBase, width);
                    for (int i = 0; i < width; i++)
                        if (src[i] > dst[i])
                            dst[i] = src[i];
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
                int dstzBase = x + roomSide;
                int dstzEnd = x2 + roomSide;
                ushort[] dstzBuf = bgBuffers[subIdx];
                uint rx = m7xFlip ? (uint)(255 - x) : (uint)x;
                uint xpos = m7startXLocal + (uint)(m7matrix[0] * (int)rx);
                uint ypos = m7startYLocal + (uint)(m7matrix[2] * (int)rx);
                uint dx = m7xFlip ? (uint)(-m7matrix[0]) : (uint)m7matrix[0];
                uint dy = m7xFlip ? (uint)(-m7matrix[2]) : (uint)m7matrix[2];
                uint outside_value = m7largeField ? 0x3ffffu : 0xffffffff;
                bool char_fill = m7charFill;
                uint plane = m7Repeat ? 0x1ffffu : 0xffffffffu;
                var (mapFrom, mapTo, mapMiddle) = MapColumns(xpos + dx * (uint)(128 - x), (int)dx, 8);
                (mapFrom, mapTo, mapMiddle) = (mapFrom + 128 + roomSide, mapTo + 128 + roomSide, mapMiddle - (128L + roomSide) * (int)dx);

                if (mosaic_enabled)
                {
                    int w = mosaicSize - (x - mosaicModulo[x < 0 ? 0 : (x >= roomWidth ? roomWidth - 1 : x)]);
                    int curIdx = dstzBase;
                    do
                    {
                        w = IntMin(w, dstzEnd - curIdx);
                        int tileVal;
                        uint px = curIdx < mapFrom || curIdx >= mapTo ? PastMap(mapMiddle + (long)curIdx * (int)dx, 8) : xpos & plane;
                        if ((px | ypos) > outside_value)
                        {
                            if (!char_fill) { xpos += dx * (uint)w; ypos += dy * (uint)w; curIdx += w; w = mosaicSize; continue; }
                            tileVal = 0;
                        }
                        else
                        {
                            tileVal = vram[(ypos >> 11 & 0x7f) * 128 + (px >> 11 & 0x7f)] & 0xff;
                            if (m7Tiles != null && Mode7TilePixel(px >> 8, ypos >> 8) is var mp && (mp & 0x8000) != 0)
                            {
                                for (int i = 0; i < w; i++) { dstzBuf[curIdx + i] = (ushort)(z & 0xff00); extBgColor[subIdx][curIdx + i] = (ushort)(mp & 0x7fff); }
                                xpos += dx * (uint)w; ypos += dy * (uint)w; curIdx += w; w = mosaicSize;
                                continue;
                            }
                        }
                        byte pixel = (byte)(vram[tileVal * 64 + (ypos >> 8 & 7) * 8 + (px >> 8 & 7)] >> 8);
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
                        uint px = curIdx < mapFrom || curIdx >= mapTo ? PastMap(mapMiddle + (long)curIdx * (int)dx, 8) : xpos & plane;
                        if ((px | ypos) > outside_value)
                        {
                            if (!char_fill) { xpos += dx; ypos += dy; continue; }
                            tileVal = 0;
                        }
                        else
                        {
                            tileVal = vram[(ypos >> 11 & 0x7f) * 128 + (px >> 11 & 0x7f)] & 0xff;
                            if (m7Tiles != null && Mode7TilePixel(px >> 8, ypos >> 8) is var mp && (mp & 0x8000) != 0)
                            {
                                dstzBuf[curIdx] = (ushort)(z & 0xff00);   // index 0: a true color pixel (IsColorTilePixel)
                                extBgColor[subIdx][curIdx] = (ushort)(mp & 0x7fff);
                                xpos += dx; ypos += dy;
                                continue;
                            }
                        }
                        byte pixel = (byte)(vram[tileVal * 64 + (ypos >> 8 & 7) * 8 + (px >> 8 & 7)] >> 8);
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
            /// <summary>Of its sprite set's four sheets, those the game leaves as they are in the video memory when Link
            /// enters the area (bit n: the nth, 0x400 words): drawn from there, whatever was in memory as the bank was made.</summary>
            public byte ObjLeft;
            /// <summary>Whether the 8 x 8 picture at a video memory address is one of its own sprites' (not left as it is).</summary>
            public bool HasObj(int addr) => (uint)(addr - ObjFirst) < ObjWords - 8 && (ObjLeft >> (addr - ObjFirst >> 10) & 1) == 0;
            /// <summary>Optional (a sprite's own graphics): VRAM words 0x4400-0x4FFF too, the misc sheet and sheets 6, 7.</summary>
            public ushort[] LowChars;
            public const int LowFirst = 0x4400, LowWords = 0x0c00;
            public ushort[] Colors = new ushort[256];               // BGR555
            public bool[] Kept = new bool[256];                     // colors the area's palettes do not load: the game's own (CGRAM) on the ground
            /// <summary>Its background tiles that Link's area has too: only they take that area's colors near its border
            /// (<see cref="extBankBlend"/>). The palette of another picture holds other things' colors there: a hedge
            /// would turn as blue as the river.</summary>
            public bool[] Shared = new bool[BgWords / 16];
            /// <summary>It is Link's area's: its graphics and colors are the console's own.</summary>
            public bool IsLive;
            /// <summary>Optional: the neighbour that has the same trees in other palettes. Beside their border the two go over
            /// to each other by the place alone, wherever Link is: a color would change all at once as he crosses else.</summary>
            public AreaBank Next;
            /// <summary><see cref="Next"/>'s palette for each of the bank's, and the tiles both have.</summary>
            public readonly int[] NextRows = { 0, 1, 2, 3, 4, 5, 6, 7 };
            public readonly bool[] SharedWithNext = new bool[BgWords / 16];
            public ushort[][] ObjRows = new ushort[8][];             // the sprite palettes as true colors (| 0x8000)
            public void MakeRows()
            {
                for (int r = 0; r < 8; r++)
                {
                    var row = ObjRows[r] ??= new ushort[16];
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
        /// the border with Link's area, down to 0 farther in, so two areas' colors never meet on a hard line. Below 0: how
        /// much of <see cref="AreaBank.Next"/>'s instead.
        /// </summary>
        public delegate int BankBlendSource(int worldX, int worldY);
        public BankBlendSource extBankBlend;
        private int[] extBankBlendLine;
        /// <summary>
        /// The color (BGR555) another area's background shows where its tiles have nothing, -1: the game's backdrop, as
        /// everywhere. For Link in an area with something else behind its map (the pyramid's sky): it is not theirs.
        /// </summary>
        public int extBankGround = -1;
        private const ushort kBackdrop = 0x0500;   // a line's pixel with nothing drawn yet
        /// <summary>
        /// The reverse: another area with something behind its own map (the pyramid's sky, a picture of BG1), seen from
        /// Link's area, which shows none. Its bank (null: none in view), its place in the world (a square), and the
        /// scroll BG1 would have there. The video memory holds the sky's tilemap wherever Link is.
        /// </summary>
        public AreaBank extSkyBank;
        public int extSkyLeft, extSkyTop, extSkySize, extSkyX, extSkyY;
        /// <summary>
        /// What the game does to its colors this frame (a fade, a mod's tint: ZeldaGame.PaletteFade), for the colors it does
        /// not hold; null when it shows them as they are. The background's: another area's.
        /// </summary>
        public ColorFade bankFade;
        /// <summary>The same for the sprites' colors: the mods' pictures, another area's sprites.</summary>
        public ColorFade objFade;
        /// <summary>The same for Link's own colors (<see cref="OfLink"/>): a mod's look of him.</summary>
        public ColorFade linkFade;

        /// <summary>A fade of the game's colors: the level shown for each level of each channel (red, green, blue).</summary>
        public sealed class ColorFade
        {
            public readonly byte[][] Levels = { new byte[32], new byte[32], new byte[32] };

            /// <summary>The color (BGR555) as it is shown.</summary>
            public ushort Of(ushort c) => (ushort)(Levels[0][c & 31] | Levels[1][c >> 5 & 31] << 5 | Levels[2][c >> 10 & 31] << 10);

            /// <summary>A color that is shown as this one (the darkest there is, where the fade brings several together).</summary>
            public ushort Before(ushort c)
            {
                int Level(int channel) { int shown = c >> channel * 5 & 31, l = 0; while (l < 31 && Levels[channel][l] < shown) l++; return l; }
                return (ushort)(Level(0) | Level(1) << 5 | Level(2) << 10);
            }

            /// <summary>How far black is on its way to white (0-1): the mirror's passage, a flash; 0 when a level gets darker.</summary>
            public float White
            {
                get
                {
                    int least = 31;
                    foreach (var channel in Levels)
                    {
                        for (int level = 0; level < 32; level++)
                            if (channel[level] < level)
                                return 0f;
                        least = System.Math.Min(least, channel[0]);
                    }
                    return least / 31f;
                }
            }
        }

        /// <summary>A color's place in the palette is of Link's own: his mail (row 7 of the sprites'), his sword and shield (row 5's second half).</summary>
        public static bool OfLink(int place) => place >= 0xf0 || (place & 0xf8) == 0xd8;
        private AreaBank[] extBankLine;
        /// <summary>Each OAM entry's sprite set when not the video memory's (another area's, a sprite's own graphics):
        /// uploaded with the OAM at the NMI (ZeldaGame.Sprite.UploadOamBanks), null for the others.</summary>
        public readonly AreaBank[] oamBank = new AreaBank[128];

        private ushort BankColor(ushort c) => bankFade != null ? bankFade.Of(c) : (ushort)(c & 0x7fff);
        // place: that of the palette's color it stands for (a mod's picture stands for none)
        private ushort ObjColor(ushort c, int place = 0x80) =>
            (OfLink(place) ? linkFade : objFade) is { } fade ? fade.Of(c) : (ushort)(c & 0x7fff);

        // a + (b - a) * w / 256 on each channel (BGR555)
        private static ushort BlendColor(ushort a, ushort b, int w, int round = 0)
        {
            int r = (a & 31) + (((b & 31) - (a & 31)) * w + round >> 8);
            int g = (a >> 5 & 31) + (((b >> 5 & 31) - (a >> 5 & 31)) * w + round >> 8);
            int bl = (a >> 10 & 31) + (((b >> 10 & 31) - (a >> 10 & 31)) * w + round >> 8);
            return (ushort)(r | g << 5 | bl << 10);
        }

        /// <summary>
        /// Port: the 64 colors (BGR555 | 0x8000; 0: transparent) of BG1's (layer 0) or BG2's (1) tile at a world place,
        /// on the picture or past its edges, as the lines draw it: the extended tilemaps' entries, the neighbours' own
        /// graphics, the mods' tiles. False where nothing is known of the place. (The HD water: the shore goes on past
        /// the picture.)
        /// </summary>
        public bool TileColorsAt(int layer, int wx, int wy, ushort[] colors) => TileColorsAt(layer, wx, wy, colors, out _);

        /// <summary>The same, with the tilemap's word there (0x2000: over Link); a picture laid there: -1, over Link -2.</summary>
        public bool TileColorsAt(int layer, int wx, int wy, ushort[] colors, out int entry)
        {
            entry = -1;
            ExtBgTile mods = null;
            extBgTiles?[layer]?.TryGetValue(ExtBgKey(wx >> 3, wy >> 3), out mods);
            if (mods != null)
            {
                mods.Pixels.CopyTo(colors, 0);
                entry = mods.High ? -2 : -1;
                return true;
            }
            if (layer == extLayer && extGroundTiles != null && extGroundTiles.TryGetValue(ExtBgKey(wx >> 3, wy >> 3), out var ground))
            {
                ground.Pixels.CopyTo(colors, 0);
                entry = ground.High ? -2 : -1;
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
            EntryColors(map, bank, tile, wx, wy, colors);
            entry = tile;
            return true;
        }

        /// <summary>What a tile shows is: the game's, one the open world laid (<see cref="extGroundTiles"/>), a mod's picture.</summary>
        public enum TileOrigin { Game, Laid, Picture }

        /// <summary>A background's tile as it is drawn, read by <see cref="ReadTile"/>.</summary>
        public sealed class TileReading
        {
            /// <summary>BGR555 | 0x8000 a pixel (0: transparent): as shown this frame, and before the fade the game plays.</summary>
            public readonly ushort[] Shown = new ushort[64], Wanted = new ushort[64];
            /// <summary>Each pixel's place in the 256 colors (a tile of the game's only).</summary>
            public readonly byte[] Indexes = new byte[64];
            public TileOrigin Source;
            public int Entry;      // the tilemap's word, -1 for a picture
            public bool High;
            public ExtBgTile Placed;   // the mods' or the open world's tile there, null: the game's
            public ushort Empty;   // (ExtBgTile.Empty)
            internal AreaBank Bank;
            internal int Blend;
        }

        /// <summary>A background layer is on the main screen or the sub screen.</summary>
        public bool IsShown(int layer) => IsScreenEnabled(0, layer) || IsScreenEnabled(1, layer);

        /// <summary>The game lays a picture over the backdrop alone (the pyramid's sky): no plain color is seen through BG2's tiles.</summary>
        public bool IsPictureBehind => addSubscreen && IsScreenEnabled(1, 0) && (mathEnabled & 0x22) == 0x20;

        /// <summary>Whether the mods' BG1 tiles are drawn on the ground's scroll on one of the screens (DrawColorTilesOnly).</summary>
        public bool HasColorTilesOnly => !IsScreenEnabled(0, 0) || !IsScreenEnabled(1, 0) && IsScreenEnabled(1, 1);

        /// <summary>The colors the game wants, by their place, before the fade it plays (PaletteFade).</summary>
        public ushort[] wantedColors;

        /// <summary>
        /// BG1's (layer 0) or BG2's (1) tile at a world place as the lines draw it, a mod's recoloring apart. False where
        /// nothing is drawn.
        /// </summary>
        public bool ReadTile(int layer, int wx, int wy, int scrollX, int scrollY, TileReading r)
        {
            r.Empty = 0;
            r.Entry = -1;
            r.Bank = null;
            r.Blend = 0;
            ExtBgTile placed = null;
            long key = ExtBgKey(wx >> 3, wy >> 3);
            extBgTiles?[layer]?.TryGetValue(key, out placed);
            r.Source = placed != null ? TileOrigin.Picture : TileOrigin.Laid;
            if (placed == null && layer == extLayer)
                extGroundTiles?.TryGetValue(key, out placed);
            r.Placed = placed;
            if (placed != null)
            {
                placed.Pixels.CopyTo(r.Shown, 0);
                for (int i = 0; i < 64; i++)
                    r.Wanted[i] = r.Source == TileOrigin.Laid && r.Shown[i] != 0 && bankFade != null ? (ushort)(bankFade.Before(r.Shown[i]) | 0x8000) : r.Shown[i];
                r.High = placed.High;
                return true;
            }
            r.Source = TileOrigin.Game;
            var map = bgLayer[layer];
            int tile = -1;
            if (layer == extLayer && extTileSource != null)
            {
                // (as PatchExtRow: the video memory's on the console's own screen, unless the open world draws all of it)
                if (extCoreToo || (uint)((wx & ~7) - scrollX) >= 256 || (wy & ~7) + 7 < scrollY || (wy & ~7) >= scrollY + 224)
                {
                    tile = extTileSource(wx, wy);
                    if (tile < 0)
                        return false;
                    r.Bank = extBankSource?.Invoke(wx, wy);
                }
            }
            else if (roomTileSource != null)
                tile = roomTileSource(layer, wx, wy);
            if (tile < 0)
            {
                int at = map.tilemapAdr + (wy >> 3 & 31) * 32 + (wx >> 3 & 31);
                if ((wx & 0x100) != 0 && map.tilemapWider)
                    at += 0x400;
                if ((wy & 0x100) != 0 && map.tilemapHigher)
                    at += map.tilemapWider ? 0x800 : 0x400;
                tile = vram[at & 0x7fff];
            }
            else if (tile == ExtNone)
                return false;
            r.Entry = tile;
            r.High = (tile & 0x2000) != 0;
            r.Blend = r.Bank != null && extBankBlend != null ? extBankBlend((wx & ~7) + 4, wy) : 0;
            int first = (map.tileAdr + (tile & 0x3ff) * 16 & 0x7fff) - AreaBank.BgFirst;
            if (r.Bank != null && (uint)first < AreaBank.BgWords && !IsBlended(r.Bank, r.Blend, first >> 4))
                r.Blend = 0;
            var look = (layer, tile, r.Blend, r.Bank);
            if (readTiles != null && readTiles.TryGetValue(look, out var same))
            {
                Array.Copy(same.Shown, r.Shown, 64);
                Array.Copy(same.Wanted, r.Wanted, 64);
                Array.Copy(same.Indexes, r.Indexes, 64);
                r.Empty = same.Empty;
                return true;
            }
            EntryColors(map, r.Bank, tile, wx, wy, r.Shown, r.Indexes);
            for (int i = 0; i < 64; i++)
            {
                if ((r.Indexes[i] & 15) != 0)
                {
                    r.Wanted[i] = bankFade == null ? r.Shown[i] : (ushort)(WantedColor(r, r.Indexes[i]) | 0x8000);
                    continue;
                }
                r.Empty |= r.Shown[i];   // (the same for all: the ground's color where a bank's tile is empty)
                r.Shown[i] = r.Wanted[i] = 0;
            }
            if (readTiles != null)
            {
                if (readTilesUsed == readTilesMade.Count)
                    readTilesMade.Add(new TileReading());
                var kept = readTilesMade[readTilesUsed++];
                Array.Copy(r.Shown, kept.Shown, 64);
                Array.Copy(r.Wanted, kept.Wanted, 64);
                Array.Copy(r.Indexes, kept.Indexes, 64);
                kept.Empty = r.Empty;
                readTiles[look] = kept;
            }
            return true;
        }

        // The game's tiles ReadTile has read for this picture: most are there many times. Null while nothing keeps them.
        private System.Collections.Generic.Dictionary<(int, int, int, AreaBank), TileReading> readTiles;
        private readonly System.Collections.Generic.Dictionary<(int, int, int, AreaBank), TileReading> readTilesKept = new();
        private readonly System.Collections.Generic.List<TileReading> readTilesMade = new();
        private int readTilesUsed;

        /// <summary>From here to the end (<paramref name="on"/> false) nothing changes what the tiles show: each is read once.</summary>
        public void KeepReadTiles(bool on)
        {
            readTilesKept.Clear();
            readTilesUsed = 0;
            readTiles = on ? readTilesKept : null;
        }

        /// <summary>A color of the palettes a tile was read with, by its place in the 256, before the fade the game plays.</summary>
        public ushort WantedColor(TileReading r, int index)
        {
            ushort own = Of(r.Bank);
            return r.Blend == 0 ? own
                : r.Blend > 0 ? BlendColor(own, Of(null), r.Blend)
                : BlendColor(own, ColorOfNext(), -r.Blend, 64);

            ushort Of(AreaBank bank, int at = -1)
            {
                at = at < 0 ? index : at;
                return (ushort)((bank is { IsLive: false } && !bank.Kept[at] ? bank.Colors[at]
                    : bankFade == null ? cgram[at]
                    : at == 0 ? bankFade.Before(cgram[0])   // (the ground's: the game fades it apart)
                    : wantedColors != null && at >= 0x20 && (at & 15) != 0 ? wantedColors[at] : cgram[at]) & 0x7fff);
            }
            ushort ColorOfNext() => Of(r.Bank.Next, r.Bank.NextRows[index >> 4] << 4 | index & 15);
        }

        /// <summary>The 64 colors, as <see cref="TileColorsAt"/> gives them, a tilemap entry of the ground (BG2) would have at a world place.</summary>
        public void GroundColors(int tile, int wx, int wy, ushort[] colors, byte[] indexes = null) =>
            EntryColors(bgLayer[extLayer], extBankSource?.Invoke(wx, wy), tile, wx, wy, colors, indexes);

        /// <summary>A background color of an area's, as the game's own are shown this frame.</summary>
        public ushort ColorOf(AreaBank bank, int index) => bank.IsLive || bank.Kept[index] ? (ushort)(cgram[index] & 0x7fff) : BankColor(bank.Colors[index]);

        // A bank's background color with as much of the neighbour's as its place takes (extBankBlend).
        private ushort BlendedColor(AreaBank bank, int index, int blend)
        {
            ushort own = ColorOf(bank, index);
            return blend == 0 ? own
                : blend > 0 ? BlendColor(own, (ushort)(cgram[index] & 0x7fff), blend)
                : BlendColor(own, ColorOf(bank.Next, bank.NextRows[index >> 4] << 4 | index & 15), -blend, 64);   // (rounded so that both sides meet in the same color)
        }

        private static bool IsBlended(AreaBank bank, int blend, int tile) => blend < 0 ? bank.SharedWithNext[tile] : bank.Shared[tile];

        /// <summary>The 64 places in the 256 colors of a tilemap entry's pixels, with an area's graphics.</summary>
        public void TileIndexes(AreaBank bank, int tile, byte[] indexes)
        {
            int pal = (tile & 0x1c00) >> 6;
            for (int i = 0; i < 64; i++)
            {
                int row = (tile & 0x8000) != 0 ? 7 - i / 8 : i / 8, bit = (tile & 0x4000) != 0 ? i % 8 : 7 - i % 8;
                int vi = (bgLayer[extLayer].tileAdr + (tile & 0x3ff) * 16 + row) & 0x7fff, bi = vi - AreaBank.BgFirst;
                uint bits = (uint)bi < AreaBank.BgWords - 8 ? (uint)(bank.BgChars[bi] | bank.BgChars[bi + 8] << 16) : (uint)(vram[vi] | vram[(vi + 8) & 0x7fff] << 16);
                indexes[i] = (byte)(pal | (bits >> bit & 1) | (bits >> bit + 8 & 1) << 1 | (bits >> bit + 16 & 1) << 2 | (bits >> bit + 24 & 1) << 3);
            }
        }

        private void EntryColors(BgLayer map, AreaBank bank, int tile, int wx, int wy, ushort[] colors, byte[] indexes = null)
        {
            int blend = bank != null && extBankBlend != null ? extBankBlend((wx & ~7) + 4, wy) : 0;
            int pal = (tile & 0x1c00) >> 6;
            for (int row = 0; row < 8; row++)
            {
                int vi = (map.tileAdr + (tile & 0x3ff) * 16 + ((tile & 0x8000) != 0 ? 7 - row : row)) & 0x7fff;
                int bi = vi - AreaBank.BgFirst;
                if (bank != null && (uint)bi < AreaBank.BgWords && !IsBlended(bank, blend, bi >> 4))
                    blend = 0;
                uint bits = bank is { IsLive: false } && (uint)bi < AreaBank.BgWords - 8
                    ? (uint)(bank.BgChars[bi] | (bank.BgChars[bi + 8] << 16))
                    : (uint)(vram[vi] | (vram[(vi + 8) & 0x7fff] << 16));
                for (int i = 0; i < 8; i++)
                {
                    uint b = bits >> ((tile & 0x4000) != 0 ? i : 7 - i);
                    int pixel = (int)((b & 1) | (b >> 7) & 2 | (b >> 14) & 4 | (b >> 21) & 8);
                    int ci = (pal + pixel) & 0xff;
                    ushort own = (ushort)(cgram[ci] & 0x7fff);
                    if (bank != null)
                        own = BlendedColor(bank, ci, blend);
                    colors[row * 8 + i] = pixel != 0 ? (ushort)(own | 0x8000)
                        : bank != null && extBankGround >= 0 ? (ushort)(BankColor((ushort)extBankGround) | 0x8000) : (ushort)0;
                    if (indexes != null)
                        indexes[row * 8 + i] = (byte)ci;
                }
            }
        }

        // One 8-pixel row of a background tile from an area bank, drawn as true colors (as DrawColorTile).
        private void DrawBankTile(AreaBank bank, int blend, uint tile, int tileadr0, int tileadr1, int col0, int count, ushort zhi, ushort zlo,
                                  ushort[] dstz, int dst, int screen)
        {
            int ta = (tile & 0x8000) != 0 ? tileadr1 : tileadr0;
            int vi = (ta + (int)(tile & 0x3ff) * 16) & 0x7fff;
            int bi = vi - AreaBank.BgFirst;
            if ((uint)bi < AreaBank.BgWords && !IsBlended(bank, blend, bi >> 4))
                blend = 0;
            uint bits = !bank.IsLive && (uint)bi < AreaBank.BgWords - 8
                ? (uint)(bank.BgChars[bi] | (bank.BgChars[bi + 8] << 16))
                : (uint)(vram[vi] | (vram[(vi + 8) & 0x7fff] << 16));
            bool ground = extBankGround >= 0 && screen == 0;
            if (bits == 0 && !ground)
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
                    colors[dst] = BlendedColor(bank, ci, blend);
                }
                else if (ground && pixel == 0 && dstz[dst] == kBackdrop)
                {
                    dstz[dst] = (ushort)(zlo & 0x0f00);   // the layer's, behind everything
                    colors[dst] = BankColor((ushort)extBankGround);
                }
            }
        }

        // Port: the tilemap row seen by line yy, as a straight list of tiles from the left edge of the picture
        // (a picture wider than 512 pixels would wrap around the 64-tile VRAM row): VRAM inside the SNES
        // screen, extTileSource outside it.
        private int extLineLen;
        private const ushort ExtNone = 0xffff;   // an extended tilemap's entry with nothing (drawn transparent: the backdrop)
        private ushort[] extLine;
        private int extFirst, extWorldLeft;
        private int[] extEntries = [];   // what extTileSource said, the same for the 8 lines of a row of tiles
        private (bool Known, int Row, int Left, int First, bool RowInCore) extEntriesOf;

        private bool PatchExtRow(BgLayer bglayer, int yy, int tp0base, int tp1base, int shiftX)
        {
            int wy0 = extWorldY + (((bglayer.vScroll - extWorldY) << 22) >> 22);   // world y of the BG scroll
            int wy = wy0 + (yy - bglayer.vScroll);
            int wx0 = extWorldX + (((bglayer.hScroll - extWorldX) << 22) >> 22);
            bool rowInCore = wy >= wy0 && wy < wy0 + 224;
            extWorldLeft = wx0;
            extFirst = (wx0 + shiftX - extraLeftRight) >> 3;
            var row = (true, wy >> 3, wx0, extFirst, rowInCore);
            if (extEntries.Length != extLineLen)
                extEntries = new int[extLineLen];
            else if (extEntriesOf == row)
                row = default;
            for (int n = 0; n < extLineLen; n++)
            {
                int t = extFirst + n;
                int slot = t & 63;
                int tp = (slot < 32 ? tp0base : tp1base) + (slot & 31);
                int wx = t << 3;
                if (row.Item1)
                    extEntries[n] = extCoreToo || !(rowInCore && wx >= wx0 && wx < wx0 + 256) ? extTileSource(wx, wy) : -1;
                int e = extEntries[n];
                // (outside the SNES screen and outside every area the map knows - beyond an area's edge while the screen
                // slides to the next one: nothing, not VRAM's tile, which wraps round to another part of the map)
                extLine[n] = e >= 0 ? (ushort)e : rowInCore && wx >= wx0 && wx < wx0 + 256 ? vram[tp & 0x7fff] : ExtNone;
                extBankLine[n] = e >= 0 && extBankSource != null ? extBankSource(wx, wy) : null;
                extBankBlendLine[n] = extBankLine[n] != null && extBankBlend != null ? extBankBlend(wx + 4, wy) : 0;
            }
            if (row.Item1)
                extEntriesOf = row;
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

        public class ExtBgTile
        {
            public ushort[] Pixels;   // 64, BGR555 | 0x8000 where opaque
            public bool High;         // the layer's high priority (BG1 high: over Link)
            public ushort Empty;      // what shows behind everything where it is transparent (extBankGround), | 0x8000; 0: nothing
            public ushort Behind;     // a mod's own color there (TileRecolor), | 0x8000, at the pixels set in BehindAt
            public ulong BehindAt;
        }

        public System.Collections.Generic.Dictionary<long, ExtBgTile>[] extBgTiles;
        /// <summary>Port: the open world's own tiles on the ground (BG2), under the mods' (ZeldaGame.OwBlends); null without any.</summary>
        public System.Collections.Generic.Dictionary<long, ExtBgTile> extGroundTiles;
        /// <summary>Port: tiles of each layer as a mod recolors them this picture (Api: TileRecolor), over the game's, the open world's and the mods'; null without any.
        /// The third: the mods' BG1 tiles on a screen that has no BG1, by the place on the ground they follow (DrawColorTilesOnly).</summary>
        public System.Collections.Generic.Dictionary<long, ExtBgTile>[] extRecolored;
        /// <summary>World position of each layer's scroll this frame (BG1, BG2), as the game keeps it (BGnHOFS_copy2).</summary>
        public readonly int[] extBgWorldX = new int[2], extBgWorldY = new int[2];
        private ExtBgTile[] colorLine;
        // each layer's row of tiles as ColorTileRow last found it, the same for its 8 lines
        private readonly ExtBgTile[][] colorLines = new ExtBgTile[2][];
        private readonly (bool Known, int Row, int First, bool Any)[] colorLineOf = new (bool, int, int, bool)[2];
        private readonly ushort[][] extBgColor = new ushort[2][];   // main, sub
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
        // Port: the world map's plane goes on past its 512 pixels, as its clouds do: a picture wider than the console's sees there,
        // and showed the console's empty memory (black on one side, a tile of another picture on the other).
        public bool m7Repeat;
        // a, b, c (1 = 256; d is a here, as below), clipped H, clipped V, centre X, centre Y, then the map's own perspective
        // (mode7PerspectiveLow, High: 1 / a at the first and the last line, 0 none)
        public readonly float[] m7Frame = new float[9];

        // Port: the same numbers for the plane of the game's own map, whichever way its lines are drawn (NotePlane, as the
        // picture begins), for what is laid over it at the window's size (Game.World.Map.PointOn).
        public readonly float[] m7Plane = new float[9];

        /// <summary>Port: a map's picture begins; its perspective: a (1/256) at its first and its last line, 0 none.</summary>
        public void NotePlane(int low, int high)
        {
            int xCenter = (short)(m7matrix[4] << 3) >> 3, yCenter = (short)(m7matrix[5] << 3) >> 3;
            for (int i = 0; i < 3; i++)
                m7Plane[i] = m7matrix[i] / 256f;
            (m7Plane[3], m7Plane[4]) = (((short)(m7matrix[6] << 3) >> 3) - xCenter, ((short)(m7matrix[7] << 3) >> 3) - yCenter);
            (m7Plane[5], m7Plane[6]) = (xCenter, yCenter);
            (m7Plane[7], m7Plane[8]) = (low != 0 ? 256f / low : 0, high != 0 ? 256f / high : 0);
        }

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
            var map = extBgTiles?[layer];
            var ground = layer == extLayer ? extGroundTiles : null;
            var recolored = extRecolored?[layer];
            if ((map == null || map.Count == 0) && ground == null && recolored == null)
                return null;
            int wy0 = extBgWorldY[layer] + (((bglayer.vScroll - extBgWorldY[layer]) << 22) >> 22);
            int wy = wy0 + (yy - bglayer.vScroll);
            int wx0 = extBgWorldX[layer] + (((bglayer.hScroll - extBgWorldX[layer]) << 22) >> 22);
            colorWorldLeft = wx0;
            colorFirst = (wx0 + shiftX - extraLeftRight) >> 3;
            bool any = false;
            int ty = wy >> 3;
            if (colorLines[layer]?.Length != extLineLen)
            {
                colorLines[layer] = new ExtBgTile[extLineLen];
                colorLineOf[layer] = default;
            }
            colorLine = colorLines[layer];
            if (colorLineOf[layer] is { Known: true } of && of.Row == ty && of.First == colorFirst)
                return of.Any ? colorLine : null;
            for (int n = 0; n < extLineLen; n++)
            {
                ExtBgTile t = null;
                if ((recolored == null || !recolored.TryGetValue(ExtBgKey(colorFirst + n, ty), out t))
                    && (map == null || !map.TryGetValue(ExtBgKey(colorFirst + n, ty), out t)))
                    ground?.TryGetValue(ExtBgKey(colorFirst + n, ty), out t);
                colorLine[n] = t;
                any |= t != null;
            }
            colorLineOf[layer] = (true, ty, colorFirst, any);
            return any ? colorLine : null;
        }

        private void DrawColorTile(ExtBgTile t, int row, int col0, int count, ushort z, ushort[] dstz, int dst, int screen, ushort zlo)
        {
            bool empty = (t.Empty != 0 || t.BehindAt != 0) && screen == 0;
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
                else if (empty && px == 0 && dstz[dst] == kBackdrop)
                {
                    ushort behind = (t.BehindAt >> src + i & 1) != 0 && !(extBackLine && extBackColor[dst] != 0) ? t.Behind : t.Empty;
                    if (behind == 0)
                        continue;
                    dstz[dst] = (ushort)(zlo & 0x0f00);   // (as DrawBankTile: the layer's, behind everything)
                    colors[dst] = (ushort)(behind & 0x7fff);
                }
            }
        }

        private int oldExtColor = -1;

        // The mods' BG1 tiles on a line where the game does not show BG1 (most of the overworld): they follow BG2's
        // scroll (the ground they stand on), the game's BG1 tiles stay off. On the sub screen too when the game has
        // BG2 there (they stand on it).
        private void DrawColorTilesOnly(int y, bool sub, ushort zhi, ushort zlo)
        {
            var map = extBgTiles?[0];
            var recolored = extRecolored?[2];
            if ((map == null || map.Count == 0) && recolored == null)
                return;
            var bg2 = bgLayer[1];
            int yy = y - viewShiftY + bg2.vScroll;
            int wy = extBgWorldY[1] + (((bg2.vScroll - extBgWorldY[1]) << 22) >> 22) + (yy - bg2.vScroll);
            int wx0 = extBgWorldX[1] + (((bg2.hScroll - extBgWorldX[1]) << 22) >> 22) + viewShiftX;
            var dstz = bgBuffers[sub ? 1 : 0];
            var colors = extBgColor[sub ? 1 : 0];
            for (int i = 0; i < roomWidth; i++)
            {
                int wx = wx0 + i - roomSide;
                ExtBgTile t = null;
                if ((recolored == null || !recolored.TryGetValue(ExtBgKey(wx >> 3, wy >> 3), out t)) && (map == null || !map.TryGetValue(ExtBgKey(wx >> 3, wy >> 3), out t)))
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
            var map = extBgTiles?[layer];
            var ground = layer == extLayer ? extGroundTiles : null;
            var recolored = extRecolored?[layer];
            if ((map == null || map.Count == 0) && ground == null && recolored == null)
                return false;
            var bglayer = bgLayer[layer];
            int wx = extBgWorldX[layer] + (((bglayer.hScroll - extBgWorldX[layer]) << 22) >> 22) + x;
            int wy = extBgWorldY[layer] + (((bglayer.vScroll - extBgWorldY[layer]) << 22) >> 22) + y;
            ExtBgTile t = null;
            if ((recolored == null || !recolored.TryGetValue(ExtBgKey(wx >> 3, wy >> 3), out t))
                && (map == null || !map.TryGetValue(ExtBgKey(wx >> 3, wy >> 3), out t)) && (ground == null || !ground.TryGetValue(ExtBgKey(wx >> 3, wy >> 3), out t)))
                return false;
            ushort px = t.Pixels[(wy & 7) * 8 + (wx & 7)];
            if (t.High == priority && (px & 0x8000) != 0)
                color = px & 0x7fff;
            return true;
        }

        // The old renderer: the color a mod gives the ground seen through BG2's tile there, | 0x8000; 0: none.
        private ushort BehindTilePixel(int x, int y)
        {
            var bg2 = bgLayer[1];
            int wx = extBgWorldX[1] + (((bg2.hScroll - extBgWorldX[1]) << 22) >> 22) + x;
            int wy = extBgWorldY[1] + (((bg2.vScroll - extBgWorldY[1]) << 22) >> 22) + y;
            return IsScreenEnabled(0, 1) && extRecolored[1].TryGetValue(ExtBgKey(wx >> 3, wy >> 3), out var t) && (t.BehindAt >> ((wy & 7) * 8 + (wx & 7)) & 1) != 0 ? t.Behind : (ushort)0;
        }

        // The old renderer: a mods' BG1 tile's pixel where the game shows no BG1, following BG2's scroll (the ground it
        // stands on), of the priority asked; color: its pixel. False where there is none or it is transparent.
        private bool ColorTileOnlyPixel(int x, int y, bool priority, out int color)
        {
            color = -1;
            var map = extBgTiles?[0];
            var recolored = extRecolored?[2];
            if ((map == null || map.Count == 0) && recolored == null)
                return false;
            var bg2 = bgLayer[1];
            int wx = extBgWorldX[1] + (((bg2.hScroll - extBgWorldX[1]) << 22) >> 22) + x;
            int wy = extBgWorldY[1] + (((bg2.vScroll - extBgWorldY[1]) << 22) >> 22) + y;
            ExtBgTile t = null;
            if ((recolored == null || !recolored.TryGetValue(ExtBgKey(wx >> 3, wy >> 3), out t)) && (map == null || !map.TryGetValue(ExtBgKey(wx >> 3, wy >> 3), out t)) || t.High != priority)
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
        // layer alone (RGBA, 0 = none), plus BG2's scroll on each line. Indexed [row * roomWidth + i], i as in the
        // line buffers; the HD passes take them as they are (textures of the line buffers' width).
        public bool enhCapture;
        public float enhFade = 1f;   // the frame's screen brightness (0 black .. 1): the HD passes fade with it
        public float enhWhite;   // how far the background is on its way to white (0 .. 1, ColorFade.White): the HD passes leave with it
        public bool enhNoMath;   // dark room with HD lights: no color math (the game's darkness), the shader darkens
        /// <summary>
        /// The main screen pixel's layer (bits 0-3: 0-3 BG, 4 and 6 OBJ, 5 backdrop, 7 a mod's picture, 8 a fire of the game's that is a sprite) and priority level (bits 8-11, 0-15, see DrawBackgrounds: sprites of
        /// OAM priority p are 4p+2), its color's place in CGRAM (bits 16-23): the bytes R, G and B of a texel.
        /// </summary>
        public uint[] enhInfo;
        public int EnhLayer(int i) => (int)(enhInfo[i] & 0xf);
        public uint[] enhObj;
        public ushort[] enhBg2H, enhBg2V;

        private void CaptureEnhLine(int y)
        {
            int row = y - 1;
            if ((uint)row >= (uint)roomLines)
                return;
            var main = bgBuffers[0].AsSpan(0, roomWidth);
            var info = enhInfo.AsSpan(row * roomWidth, roomWidth);
            int i = 0;
            // Nearly always the same bits of each pixel, moved to where the effects look for them.
            if (Vector.IsHardwareAccelerated && !extObjLine && !oamHasFire)
                for (; i <= info.Length - Vector<ushort>.Count; i += Vector<ushort>.Count)
                {
                    Vector.Widen(new Vector<ushort>(main[i..]), out var left, out var right);
                    Told(left).CopyTo(info[i..]);
                    Told(right).CopyTo(info[(i + Vector<uint>.Count)..]);
                }
            for (; i < info.Length; i++)
            {
                uint v = main[i], layer = v >> 8 & 0xf;
                if ((layer == 4 || layer == 6) && (v & 0x8f) == 0x80 && extObjLine)
                    layer = 7;   // a mod's picture (GraphicsRegistry): told apart for the HD effects (no flame there)
                else if (oamHasFire && layer is 4 or 6 && objFire[i])
                    layer = 8;   // one of the game's fires (oamFire): a flame, where the other sprites are none
                info[i] = layer | v >> 12 << 8 | (v & 0xff) << 16;
            }
            static Vector<uint> Told(Vector<uint> v) =>
                v >>> 8 & new Vector<uint>(0xf) | v >>> 12 << 8 | (v & new Vector<uint>(0xff)) << 16;

            // The sprites alone: mostly there is nothing.
            var objs = objBuffer.AsSpan(0, roomWidth);
            var seen = enhObj.AsSpan(row * roomWidth, roomWidth);
            seen.Clear();
            for (i = lineHasSprites ? 0 : roomWidth; i < objs.Length; i++)
            {
                int p = objs[i] & 0xff;
                if (p == 0)
                    continue;
                uint c = (p & 0x8f) == 0x80 && extObjLine ? extObjColor[i] : cgram[p];
                seen[i] = brightnessMult[c & 0x1f] | (uint)brightnessMult[(c >> 5) & 0x1f] << 8 |
                          (uint)brightnessMult[(c >> 10) & 0x1f] << 16 | 0xff000000;
            }
            enhBg2H[row] = bgLayer[1].hScroll;
            enhBg2V[row] = bgLayer[1].vScroll;
        }
        // The OAM entries that draw a fire of the game (the HD lights' SpriteFires), and the sprite layer's pixels that are theirs.
        public readonly bool[] oamFire = new bool[128];
        public bool oamHasFire;
        private bool[] objFire;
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
        // Port: the OAM entries written this frame with a picture laid over them (ZeldaGame.LinkGear: the player's own on Link's
        // shields), 16 pixels a row, an entry of 8 x 8 its first eight: 256 pixels, BGR555 | 0x8000, 0 the sprite's own. Valid when the stamp matches.
        public readonly ushort[][] oamPicture = new ushort[128][];
        public readonly int[] oamPictureStamp = new int[128];

        /// <summary>Extra lines below the 224 the current frame can show (16 with the 240-line flag).</summary>
        public int extraBottomMax => ownBottomMax + moreRows;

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
            extraLeftCur = (int)UintMin((uint)left, (uint)extraLeftRight);
            extraRightCur = (int)UintMin((uint)right, (uint)extraLeftRight);
            extraBottomCur = (int)UintMin((uint)bottom, Grown ? (uint)extraBottomMax : 16);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static float FloatInterpolate(float x, float xmin, float xmax, float ymin, float ymax)
        {
            return ymin + (ymax - ymin) * (x - xmin) * (1.0f / (xmax - xmin));
        }

        // Port: a very wide picture sees past the clouds around the world map, where the plane goes on (m7Repeat): the world
        // came again there. Which columns show the map and the clouds next to it, counted from the picture's middle, where it is
        // at x and goes on by step for each column (bits: those of a pixel's part); past them, the clouds alone (PastMap).
        private const int kCloudsLeft = 64, kCloudsRight = 48;   // (nothing but clouds in the map's first and last columns)

        private (int From, int To, long Middle) MapColumns(uint x, int step, int bits)
        {
            const int far = 1 << 20;
            if (!m7Repeat || step <= 0)
                return (-far, far, 0);
            long at = x & (512L << bits) - 1, first = -((long)kCloudsRight << bits), last = 512L + kCloudsLeft << bits;
            return ((int)Math.Clamp(-((at - first) / step), -far, far), (int)Math.Clamp((last - at + step - 1) / step, -far, far), at);
        }

        private static uint PastMap(long x, int bits)
        {
            const int clouds = kCloudsLeft + kCloudsRight;
            long first = 512L - kCloudsRight << bits, inside = (x - first) % ((long)clouds << bits);
            return (uint)(first + (inside < 0 ? inside + ((long)clouds << bits) : inside)) & (512u << bits) - 1;
        }

        private readonly uint[] mode7Colors = new uint[256];

        // Port: the plane's colors with the fixed color the console mixes in (the map of the opening's story): zoomed at a higher
        // resolution, it keeps the game's colors. The C draws it without.
        private uint[] Mode7Colors()
        {
            if ((mathEnabled & 0x21) == 0 || addSubscreen || halfColor || preventMathMode != 0 || (fixedColorR | fixedColorG | fixedColorB) == 0)
                return colorMapRgb;
            int sign = subtractColor ? -1 : 1;
            for (int i = 0; i < 256; i++)
            {
                if ((mathEnabled & (i == 0 ? 0x20 : 1)) == 0)
                {
                    mode7Colors[i] = colorMapRgb[i];
                    continue;
                }
                int c = cgram[i];
                int r = Math.Max(0, (c & 0x1f) + sign * fixedColorR), g = Math.Max(0, (c >> 5 & 0x1f) + sign * fixedColorG), b = Math.Max(0, (c >> 10 & 0x1f) + sign * fixedColorB);
                mode7Colors[i] = (uint)(brightnessMult[b] | brightnessMult[g] << 8 | brightnessMult[r] << 16);
            }
            return mode7Colors;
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
            uint plane = m7Repeat ? 0x7fffffffu : 0xffffffffu;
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
                int middle = (extraLeftCur + 128) * 4;
                var (mapFrom, mapTo, mapMiddle) = MapColumns(xcur + (uint)middle * m0, (int)m0, 22);
                (mapFrom, mapTo, mapMiddle) = (dstLine + (mapFrom + middle) * 4, dstLine + (mapTo + middle) * 4, mapMiddle - (long)middle * (int)m0);

                if (m7Overlay && m7Tiles == null)
                {
                    Array.Clear(renderBuffer, dstLine, dstEnd - dstLine);   // port: the real world map draws the plane itself
                    continue;
                }
                if (!halfColor)
                {
                    uint[] colors = Mode7Colors();
                    for (int dst = dstLine; dst < dstEnd; )
                    {
                        for (int rep = 0; rep < 4 && dst < dstEnd; rep++)
                        {
                            uint px = dst < mapFrom || dst >= mapTo ? PastMap(mapMiddle + (long)(dst - dstLine >> 2) * (int)m0, 22) : xcur & plane;
                            uint tile = (uint)(vram[(ycur >> 25 & 0x7f) * 128 + (px >> 25 & 0x7f)] & 0xff);
                            uint pixel = (uint)(vram[tile * 64 + (ycur >> 22 & 7) * 8 + (px >> 22 & 7)] >> 8);
                            if ((px & 0x80000000) != 0) pixel = 0;
                            uint color = m7Overlay ? 0 : colors[pixel];   // port: the real world map draws the plane itself
                            if (m7Tiles != null && (px & 0x80000000) == 0 && Mode7TilePixel(px >> 22, ycur >> 22) is var mp && (mp & 0x8000) != 0)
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
                            uint px = dst < mapFrom || dst >= mapTo ? PastMap(mapMiddle + (long)(dst - dstLine >> 2) * (int)m0, 22) : xcur & plane;
                            uint tile = (uint)(vram[(ycur >> 25 & 0x7f) * 128 + (px >> 25 & 0x7f)] & 0xff);
                            uint pixel = (uint)(vram[tile * 64 + (ycur >> 22 & 7) * 8 + (px >> 22 & 7)] >> 8);
                            if ((px & 0x80000000) != 0) pixel = 0;
                            uint color = m7Overlay ? 0 : (colorMapRgb[pixel] & 0xfefefe) >> 1;
                            if (m7Tiles != null && (px & 0x80000000) == 0 && Mode7TilePixel(px >> 22, ycur >> 22) is var mp && (mp & 0x8000) != 0)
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
                int pixelsBase = roomSide - extraLeftCur;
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

        /// <summary>
        /// Port (a mod's own zoom: Presentation/Hd/Lens): the HUD's layer, and what goes over it, left out of the picture and
        /// drawn into <see cref="hudApartPixels"/> (RGBA, <see cref="roomWidth"/> x 240, transparent where it has nothing).
        /// </summary>
        public bool hudApart;
        public uint[] hudApartPixels;
        private ushort[] _apartLine;

        // A larger picture (Grow) has lines the HUD's layer has nothing for: its map goes on there with the item menu, which is under the screen until it opens.
        private bool PastHudLayer(int line) => _isGrown && line > 224 + ownBottomMax;

        private void DrawHudLayer(int y, bool sub)
        {
            if (PastHudLayer(y)) { }
            else if (IsMosaicEnabled(2))
                DrawBackground_2bpp_mosaic(y, sub, 2, 0xf200, 0x1200);
            else
                DrawBackground_2bpp(y, sub, 2, 0xf200, 0x1200);
            DrawHudObjs(y, sub ? 1 : 0, 0xf200);   // port: mods' HUD pictures, in the HUD's layer
        }

        private void DrawHudApart(int line)
        {
            if (forcedBlank || mode != 1 || line > 240)
                return;
            _apartLine ??= new ushort[roomWidth];
            ClearBackdrop(_apartLine);
            var main = bgBuffers[0];
            bgBuffers[0] = _apartLine;
            DrawHudLayer(line, false);
            bgBuffers[0] = main;
            for (int i = 0; i < roomWidth; i++)
                if (_apartLine[i] >= 0xf000)
                    hudApartPixels[(line - 1) * roomWidth + i] = Rgba(Rgb((ushort)Color(_apartLine[i], i)));
        }

        private static uint Rgba(uint bgr) => 0xff000000u | bgr & 0xff00u | bgr >> 16 & 0xffu | (bgr & 0xffu) << 16;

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

                if (!hudApart)
                    DrawHudLayer(y, sub);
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

            // port: HD lights draws dark rooms itself; the open world its overlay
            uint math_enabled = enhNoMath || LaidOverlay is { ReplacesGame: true } ? 0u : mathEnabled;

            bool rendered_subscreen = false;
            if (preventMathMode != 3 && addSubscreen && math_enabled != 0)
            {
                ClearBackdrop(bgBuffers[1]);
                if (screenEnabled[1] != 0)
                {
                    DrawBackgrounds(y, true);
                    if (moreLightCount > 0)
                        AddLights(y);   // port: several players in a dark room, one picture
                    rendered_subscreen = true;
                }
            }

            PpuWindows cwin = PpuWindowsCalc(5);
            ReadOnlySpan<byte> kCwBitsMod = [0x00, 0xff, 0xff, 0x00, 0xff, 0x00, 0xff, 0x00];
            uint cw_clip_math = (uint)(((cwin.bits & kCwBitsMod[clipMode]) ^ kCwBitsMod[clipMode + 4]) |
                                       ((cwin.bits & kCwBitsMod[preventMathMode]) ^ kCwBitsMod[preventMathMode + 4]) << 8);

            int dstBase = (y - 1) * (int)renderPitch;
            int dstOrg = dstBase;
            dstBase += (extraLeftRight - extraLeftCur) * 4;

            int windex = 0;
            do
            {
                int left = cwin.edges[windex] + roomSide;
                int right = cwin.edges[windex + 1] + roomSide;
                uint clip_color_mask = (cw_clip_math & 1) != 0 ? 0x1fu : 0u;
                uint math_enabled_cur = (cw_clip_math & 0x100) != 0 ? math_enabled : 0;
                uint fixed_color = (uint)(fixedColorR | fixedColorG << 5 | fixedColorB << 10);

                if ((math_enabled_cur == 0 || (fixed_color == 0 && !halfColor && !rendered_subscreen)) && clip_color_mask != 0)
                {
                    // Nothing mixed: most of what is seen. What is not one of the console's 256 colors (Color) ends in 0.
                    ReadOnlySpan<ushort> from = bgBuffers[0].AsSpan(left, right - left);
                    var to = MemoryMarshal.Cast<byte, uint>(renderBuffer.AsSpan(dstBase, 4 * from.Length));
                    ReadOnlySpan<ushort> colors = cgram.AsSpan(0, 256);
                    uint[] shown = shownColors;
                    for (int i = 0; i < from.Length; i++)
                    {
                        ushort v = from[i];
                        to[i] = shown[((v & 0xf) != 0 ? colors[v & 0xff] : Color(v, left + i)) & 0x7fff];
                    }
                    dstBase += 4 * from.Length;
                }
                else if (math_enabled_cur == 0 || (fixed_color == 0 && !halfColor && !rendered_subscreen))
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

            if (LaidOverlay != null && !enhNoMath)
                LayOverlay(y);

            if (extraLeftRight - extraLeftCur != 0)
                Array.Clear(renderBuffer, dstOrg, 4 * (extraLeftRight - extraLeftCur));
            if (extraLeftRight - extraRightCur != 0)
                Array.Clear(renderBuffer, dstOrg + 4 * (256 + extraLeftRight * 2 - (extraLeftRight - extraRightCur)),
                    4 * (extraLeftRight - extraRightCur));
        }

        // ---- Port: an overlay with a place in the world ----

        /// <summary>
        /// Port (the open world, ZeldaGame/Extensions/OwOverlay.cs): a picture mixed with the ground and most sprites as the
        /// console's color math does it, but as strong at each place of the world as its weights say.
        /// </summary>
        public sealed class PlacedOverlay
        {
            public byte[] Pixels;                                 // 512 x 512, repeating: indexes into Colors
            public readonly ushort[] Colors = new ushort[256];    // BGR555; the first of each 16 is see-through
            public ushort[] WeightX, WeightY;                     // 0-256 by world x and by world y, multiplied
            public int X, Y;                                      // its scroll: from the picture's corner, or the world's
            public bool IsOnGround;                               // from the world's
            public bool IsHalf;                                   // the mean of the two colors, else their sum
            public bool ReplacesGame;                             // the game shows the same one: its color math not drawn
        }
        public PlacedOverlay placedOverlay;
        // (a mod that hides the game's foreground, the overlay's layer, hides it too: it draws a fog or rain of its own)
        private PlacedOverlay LaidOverlay => ((extHiddenLayers | recHiddenLayers) & 1) != 0 ? null : placedOverlay;
        private const uint kPlacedOverlayLayers = 0x32;   // BG2, the sprites' palettes 4-7, the backdrop: the game's own choice

        /// <summary>Its 64 x 64 tiles as a mod recolors them this picture (Api: TileRecolor), null each where it does not; null without any.</summary>
        public ExtBgTile[] overlayRecolored;

        /// <summary>An overlay is laid over this picture (<see cref="placedOverlay"/>), and takes the place of the game's own.</summary>
        public bool IsOverlayLaid => LaidOverlay != null && !enhNoMath;
        public bool IsGameOverlayReplaced => IsOverlayLaid && placedOverlay.ReplacesGame;

        /// <summary>The place in the laid overlay's 512 x 512 pixels (repeating) of the picture's pixel (x, y).</summary>
        public (int X, int Y) OverlayPlace(int x, int y)
        {
            var o = placedOverlay;
            if (o.IsOnGround)
            {
                x += extWorldX + (((bgLayer[extLayer].hScroll - extWorldX) << 22) >> 22) + viewShiftX;
                y += extWorldY + (((bgLayer[extLayer].vScroll - extWorldY) << 22) >> 22) - viewShiftY;
            }
            return (x + o.X & 511, y + o.Y & 511);
        }

        /// <summary>One of the laid overlay's tiles, by its place in the picture's pixels, as <see cref="ReadTile"/>.</summary>
        public void ReadOverlayTile(int px, int py, TileReading r)
        {
            var o = placedOverlay;
            r.Empty = 0;
            r.Entry = -1;
            r.Bank = null;
            r.Blend = 0;
            r.High = false;
            r.Source = TileOrigin.Laid;
            for (int i = 0; i < 64; i++)
            {
                int at = o.Pixels[((py & 511 & ~7) + (i >> 3)) << 9 | (px & 511 & ~7) + (i & 7)];
                ushort color = (at & 15) == 0 ? (ushort)0 : (ushort)(o.Colors[at] | 0x8000);
                r.Shown[i] = color;
                r.Wanted[i] = color != 0 && bankFade != null ? (ushort)(bankFade.Before(color) | 0x8000) : color;
            }
        }

        // The overlay's color at a picture's place and its weight there (0: none).
        private int OverlayAt(PlacedOverlay o, int x, int y, out uint color)
        {
            int left = extWorldX + (((bgLayer[extLayer].hScroll - extWorldX) << 22) >> 22);
            int top = extWorldY + (((bgLayer[extLayer].vScroll - extWorldY) << 22) >> 22);
            int wx = left + viewShiftX + x, wy = top - viewShiftY + y;
            int weight = o.WeightX[Math.Clamp(wx, 0, o.WeightX.Length - 1)] * o.WeightY[Math.Clamp(wy, 0, o.WeightY.Length - 1)] >> 8;
            color = 0;
            if (weight == 0)
                return 0;
            int px = (o.IsOnGround ? wx : x) + o.X & 511, py = (o.IsOnGround ? wy : y) + o.Y & 511;
            if (overlayRecolored?[(py >> 3) << 6 | px >> 3] is { } recolored)
            {
                ushort own = recolored.Pixels[(py & 7) << 3 | px & 7];
                color = own & 0x7fffu;
                return (own & 0x8000) != 0 ? weight : 0;
            }
            int at = o.Pixels[py << 9 | px];
            color = o.Colors[at];
            return (at & 15) != 0 ? weight : 0;
        }

        private void LayOverlay(int y)
        {
            var o = LaidOverlay;
            byte[] mix = o.IsHalf ? brightnessMultHalf : brightnessMult;
            int dst = (y - 1) * (int)renderPitch + (extraLeftRight - extraLeftCur) * 4;
            // Where the color window makes the picture black (round the circle of a door) nothing is laid: Misery Mire's rain
            // brought the ground back there, in a strip under the circle (Vaskie, Village of Outcasts).
            var colors = PpuWindowsCalc(5);
            int black = clipMode switch { 0 => 0, 1 => ~colors.bits, 2 => colors.bits, _ => 0xff }, part = 0;
            for (int x = -extraLeftCur; x < 256 + extraRightCur; x++, dst += 4)
            {
                while (part < colors.nr - 1 && x >= colors.edges[part + 1])
                    part++;
                if ((black & 1 << part) != 0)
                    continue;
                int i = x + roomSide;
                ushort main = bgBuffers[0][i];
                if ((kPlacedOverlayLayers >> (main >> 8 & 0xf) & 1) == 0)
                    continue;
                int weight = OverlayAt(o, x, y, out uint over);
                if (weight == 0)
                    continue;
                uint under = Color(main, i);
                renderBuffer[dst] = Mix(under >> 10 & 31, over >> 10 & 31);
                renderBuffer[dst + 1] = Mix(under >> 5 & 31, over >> 5 & 31);
                renderBuffer[dst + 2] = Mix(under & 31, over & 31);

                byte Mix(uint a, uint b) => (byte)(brightnessMult[a] + ((mix[a + b] - brightnessMult[a]) * weight >> 8));
            }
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
                // Preserve the same text/HUD mask as the scanline renderer for active field effects.
                if (FieldEffect != null) bgBuffers[0][roomSide + x] = (ushort)(mainLayer << 8);
                bool colorWindowState = GetWindowState(5, x);
                bool black = clipMode == 3 ||
                    (clipMode == 2 && colorWindowState) ||
                    (clipMode == 1 && !colorWindowState);
                if (black)
                    r = g = b = 0;
                int secondLayer = 5;
                bool mathEnabledFlag = mainLayer < 6 && LaidOverlay is not { ReplacesGame: true } && (mathEnabled & (1 << mainLayer)) != 0 && !(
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
                if (!black && LaidOverlay is { } placed && (kPlacedOverlayLayers >> mainLayer & 1) != 0
                    && OverlayAt(placed, x, y, out uint over) is var weight and > 0)
                {
                    r += (Mixed(r, over & 31) - r) * weight >> 8;
                    g += (Mixed(g, over >> 5 & 31) - g) * weight >> 8;
                    b += (Mixed(b, over >> 10 & 31) - b) * weight >> 8;

                    int Mixed(int a, uint c) => placed.IsHalf ? a + (int)c >> 1 : Math.Min(a + (int)c, 31);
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
                if (!layerActive && curLayer == 0 && mode != 7 && (extBgTiles != null || extRecolored != null) && !IsScreenEnabled(sub ? 1 : 0, 0)
                    && (!sub || IsScreenEnabled(1, 1)) && ColorTileOnlyPixel(x + viewShiftX, y - viewShiftY, curPriority != 0, out int oc))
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
                        int lx = x + (curLayer<2 && mode!=7 ? ShiftX(curLayer) : 0);
                        int ly = y - (curLayer<2 && mode!=7 ? ShiftY(curLayer) : 0);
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
                        else if (curLayer == 2 && PastHudLayer(y))
                            pixel = 0;
                        else if ((extBgTiles != null || extGroundTiles != null || extRecolored != null) && curLayer < 2 && ColorTilePixelHit(curLayer, lx, ly, curPriority != 0, out int ec))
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
                        if ((objBuffer[x + roomSide] >> 12) == SpritePrioToPrioHi(curPriority))
                            pixel = objBuffer[x + roomSide] & 0xff;
                    }
                }
                if (pixel > 0)
                {
                    layer = curLayer;
                    break;
                }
            }
            bool modPicture = layer == 4 && (pixel & 0x8f) == 0x80 && extObjLine;
            ushort color = modPicture ? extObjColor[x + roomSide] : cgram[pixel & 0xff];
            if (oldExtColor >= 0)   // port: a mods' tile's pixel
            {
                color = (ushort)oldExtColor;
                oldExtColor = -1;
            }
            if (layer == 5 && extBackLine && extBackColor[x + roomSide] != 0)   // port: the mods' backdrop layer
                color = (ushort)(extBackColor[x + roomSide] & 0x7fff);
            else if (layer == 5 && !sub && extRecolored != null && BehindTilePixel(x, y) is not 0 and var behind)   // port: a mod's color for the ground behind BG2's tiles
                color = (ushort)(behind & 0x7fff);
            r = color & 0x1f;
            g = (color >> 5) & 0x1f;
            b = (color >> 10) & 0x1f;
            if (layer == 4 && pixel < 0xc0) layer = 6;
            if (modPicture && pixel < 0xc0) layer = 7;   // port: a mod's picture (GraphicsRegistry), no color math on it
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
            var (window1left, window1right) = layer != 2 && wholeWindow is { } whole ? whole : ((int)this.window1left, (int)this.window1right);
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
            if ((renderFlags & kPpuRenderFlags_NoSpriteLimits) != 0 || Grown)
                spritesLeft = tilesLeft = 1024;
            int tilesLeftOrg = tilesLeft;
            bool among = false;   // port: a mod's picture at one of the entries
            foreach (ref var o in CollectionsMarshal.AsSpan(extObjs))
                among |= o.EntryPlusOne > 0;
            int ext = 0, extAt = ExtOamAt(0);   // port: the extended entries drawn before one of the 128 (OamOverflow)
            if (oamHasFire)
                Array.Clear(objFire);

            do
            {
                if (index >= extAt)
                {
                    ext = EvaluateExtOam(line, spriteSize0, spriteSize1, ext, index >> 1);
                    extAt = ExtOamAt(ext);
                }
                if (among)
                    EvaluateAmong(line, index >> 1);
                int yy = oam[index] >> 8;
                if (yy == 0xf0)
                {
                    index = (index + 2) & 0xff;
                    continue;
                }
                bool walking = ZeldaGame.ZeldaRtl.WalkPose >= 0 && ZeldaGame.OamOwners.Of[index>>1]==1;
                if(walking)yy+=ZeldaGame.ZeldaRtl.WalkOffsetY;
                var off = ReachesFar && oamOffStamp[index >> 1] == oamStamp ? oamOff[index >> 1] : default;
                int row = ReachesFar ? RowOf(line, yy, off.Y) : (line - yy) & 0xff;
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
                    x = oamTrueX[index >> 1] + off.X;
                }
                else if (ReachesFar)
                    x = NearX(x) + off.X;
                else if (spriteWrapCentered)
                {
                    // Port: wrap the 9-bit x around the centre of the visible view (OAM coordinates) instead
                    // of around 256 + extra, so sprites past one edge never show up at the other one.
                    int centre = viewShiftX + (256 + extraRightCur - extraLeftCur) / 2;
                    x = ((x - (centre - 256)) & 0x1ff) + (centre - 256);
                }
                else if (x >= 256 + extra_left_right) x -= 512;
                if(walking)x+=ZeldaGame.ZeldaRtl.WalkOffsetX;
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
                bool fire = oamHasFire && oamFire[index >> 1];
                ushort[] over = spriteSize <= 16 && oamPictureStamp[index >> 1] == oamStamp ? oamPicture[index >> 1] : null;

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
                        if (obank != null && obank.HasObj(addrIdx))
                            plane = (uint)(obank.ObjChars[addrIdx - AreaBank.ObjFirst] | (obank.ObjChars[addrIdx - AreaBank.ObjFirst + 8] << 16));   // port: its area's sprite set
                        else if (obank?.LowChars != null && (uint)(addrIdx - AreaBank.LowFirst) < AreaBank.LowWords - 8)
                            plane = (uint)(obank.LowChars[addrIdx - AreaBank.LowFirst] | (obank.LowChars[addrIdx - AreaBank.LowFirst + 8] << 16));   // port: a sprite's own graphics
                        int px_left = IntMax(-(col + x + roomSide), 0);
                        int px_right = IntMin(256 + roomSide - (col + x), 8);
                        int dstIdx = col + x + px_left + roomSide;
                        ushort[] tc = trueColorTiles?[addrIdx >> 4];
                        if (tc != null)
                        {
                            // Port (modding): a tile with true colors (Link's look from a mod's picture).
                            ushort zt = (ushort)(0x80 + (prio << 8));
                            for (int px = px_left; px < px_right; px++, dstIdx++)
                            {
                                int tcol = (oam1 & 0x4000) != 0 ? 7 - px : px;
                                ushort cv = tc[(row & 7) * 8 + tcol];
                                if ((cv & 0x8000) != 0 && (objBuffer[dstIdx] & 0xff) == 0 &&
                                    (PassageCover==null || !UnderRoof(index>>1,x+col+px+viewShiftX,line)))
                                {
                                    objBuffer[dstIdx] = zt;
                                    extObjColor[dstIdx] = ObjColor(cv, paletteBase | 8);   // (port: as the game fades its own; row 5: his sword, his shield)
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
                            if (pixel != 0 && (objBuffer[dstIdx] & 0xff) == 0 &&
                                (PassageCover==null || !UnderRoof(index>>1,x+col+px+viewShiftX,line)))
                            {
                                objFire[dstIdx] = fire;
                                if (over != null && over[row * 16 + (usedCol & 8) + 7 - shift] is > 0 and var laid)
                                {
                                    objBuffer[dstIdx] = z;
                                    extObjColor[dstIdx] = ObjColor(laid, paletteBase | 8);
                                    trueColorLine = true;
                                    continue;
                                }
                                if (own != null && (own[pixel] & 0x8000) != 0)
                                {
                                    // port (modding): the sprite's own color, marked as its palette's color 0
                                    objBuffer[dstIdx] = z;
                                    extObjColor[dstIdx] = ObjColor(own[pixel], paletteBase + pixel);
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
                var off = ReachesFar && extOamOff.Count == extOam.Count ? extOamOff[ei] : default;
                int row = ReachesFar ? RowOf(line, yy, off.Y) : (line - yy) & 0xff;
                if (row >= spriteSize)
                    continue;
                int x = (int)(entry & 0xff) + (high & 1) * 256;
                if (spriteWrapCentered && trueX != null && trueX[ei] != short.MinValue && (trueX[ei] & 0x1ff) == x)
                    x = trueX[ei] + off.X;   // its whole x: a picture wider than 512 pixels never shows it on the other side
                else if (ReachesFar)
                    x = NearX(x) + off.X;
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
                    if (ebank != null && ebank.HasObj(addrIdx))
                        plane = (uint)(ebank.ObjChars[addrIdx - AreaBank.ObjFirst] | (ebank.ObjChars[addrIdx - AreaBank.ObjFirst + 8] << 16));   // port: its area's sprite set
                    else if (ebank?.LowChars != null && (uint)(addrIdx - AreaBank.LowFirst) < AreaBank.LowWords - 8)
                        plane = (uint)(ebank.LowChars[addrIdx - AreaBank.LowFirst] | (ebank.LowChars[addrIdx - AreaBank.LowFirst + 8] << 16));   // port: a sprite's own graphics
                    int px_left = IntMax(-(col + x + roomSide), 0);
                    int px_right = IntMin(256 + roomSide - (col + x), 8);
                    int dstIdx = col + x + px_left + roomSide;
                    for (int px = px_left; px < px_right; px++, dstIdx++)
                    {
                        int shift = (oam1 & 0x4000) != 0 ? px : 7 - px;
                        uint bits = plane >> shift;
                        int pixel = (int)((bits >> 0) & 1 | (bits >> 7) & 2 | (bits >> 14) & 4 | (bits >> 21) & 8);
                        if (pixel != 0 && (objBuffer[dstIdx] & 0xff) == 0 &&
                            (PassageCover==null || !UnderRoofExtra(ei,dstIdx-roomSide+viewShiftX,line)))
                        {
                            if (own != null && (own[pixel] & 0x8000) != 0)
                            {
                                objBuffer[dstIdx] = z;   // the sprite's own color, as in EvaluateSprites
                                extObjColor[dstIdx] = ObjColor(own[pixel], paletteBase + pixel);
                                trueColorLine = true;
                            }
                            else if (ebank != null)
                            {
                                // port: the open world, its area's colors (as a sprite's own colors)
                                objBuffer[dstIdx] = z;
                                extObjColor[dstIdx] = ObjColor(ebank.Colors[paletteBase + pixel], paletteBase + pixel);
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
            /// <summary>For an <see cref="ExtStyle"/>, when some pixels are only partly there (else null): every pixel's color, and how
            /// much of it there is (0-255). Drawn without a style, <see cref="Pixels"/> says it all.</summary>
            public readonly ushort[] Soft;
            public readonly byte[] Alpha;
            public ExtImage(int width, int height, ushort[] pixels) : this(width, height, pixels, null, null) { }   // (the mods built before call this one)
            public ExtImage(int width, int height, ushort[] pixels, ushort[] soft, byte[] alpha)
            { Width = width; Height = height; Pixels = pixels; Soft = soft; Alpha = alpha; }
        }

        /// <summary>One picture to draw: X, Y in OAM coordinates (screen pixels before the wide view shift).</summary>
        public struct ExtObj
        {
            public int PassageSlotPlusOne;
            public ExtImage Image;
            public int SrcX, SrcY, Width, Height;   // part of the image
            public int X, Y;
            public byte Priority;                  // 0-3 like the OAM priority bits
            public bool HFlip, VFlip, Flash;       // Flash: drawn lighter (a hit sprite)
            public bool Top;                       // above everything, the HUD and text included (mods' menus)
            public bool Screen;                    // X, Y fixed on the screen (the HUD): the view shift is taken when drawn
            public bool Blended;                   // the color math takes it (rain, mist, darkness), as the game's sprites of palettes 4-7
            public bool Front;                     // in front of the game's own sprites where both overlap
            public bool Shadow;                    // the game's own shadow of a sprite, drawn as a picture (the HD shadows add none there)
            public bool World;                     // among backObjs: placed in the world, it goes with the ground between two frames
            public bool Still;                     // among backObjs: stays where it is on the screen between two frames (stillX, stillY)
            public bool Window;                    // among extObjs: goes with the ground between two frames, what is seen in it stays still
            public int[] FrontRects;               // in front of them only in these rectangles (x0, y0, x1, y1 each, as X, Y)
            public string Of;                      // on the HUD: what it is a part of there (IHostServices.HudPicturePlace); null: nothing told
            public bool OnlyTold;                  // among hudPieces, not drawn: the program draws it (hudSheet)
            public byte Faint;                     // among hudPieces: how much of what is under it shows (of 16; 0: none)
            public ExtStyle Style;                 // turned, resized, see-through (extObjs only); null: as it is
            public int EntryPlusOne;               // among the game's sprites, at this OAM entry (Link's body, a mod's): behind the entries before it; 0: not
            public int Id;                         // the same thing from frame to frame (a particle); 0: not told
            public byte Viewer;                    // in that player's own view only (their place among the Links, from 1 on); 0: in everybody's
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
        /// <summary>The HUD at another size than the game's: drawn by the program over the finished picture, not here (null: none is).</summary>
        public Triforge.ZeldaGame.HudSheet hudSheet;
        /// <summary>The pieces show whatever the layers, the windows and the brightness are (the player moves them).</summary>
        public bool hudAlways;
        /// <summary>A piece is on the item menu, seen once the menu is all the way down too (ZeldaGame/MailPicture).</summary>
        public bool menuPieces;
        private System.Collections.Generic.List<ExtObj> HudPictures => hudKept ?? hudObjs;

        /// <summary>How the HUD's layer is now: false when nothing of it shows; how far it has slid, the squares of its mosaic (1: none).</summary>
        internal bool HudLayer(out int slidX, out int slidY, out int squares)
        {
            (slidX, slidY, squares) = (0, 0, 1);
            if (hudAlways)
                return true;
            if (forcedBlank || !IsScreenEnabled(0, 2) || GetCurrentRenderScale(renderFlags) != 1)
                return false;
            slidX = bgLayer[2].hScroll & 0x3ff;
            slidY = bgLayer[2].vScroll & 0x3ff;
            if (slidX >= 0x200) slidX -= 0x400;
            if (slidY >= 0x200) slidY -= 0x400;
            if (IsMosaicEnabled(2))
                squares = Math.Max(1, (int)mosaicSize);
            return menuPieces || slidY > -224;   // (the item menu all the way down: the HUD is past the picture's foot)
        }

        private void DrawHudPieces(int line)
        {
            if (!HudLayer(out int hs, out int vs, out int m))
                return;
            int scale = GetCurrentRenderScale(renderFlags);
            bool mos = m > 1;
            int hy = (mos ? mosaicModulo[line] : line) - 1 + vs;
            int from = -extraLeftRight, to = 256 + extraLeftRight;
            PpuWindows win = hudAlways || !IsScreenWindowed(0, 2) ? PpuWindowsClear(0) : PpuWindowsCalc(2, true);
            // (a black side beside the room is as the picture's edge next to it)
            win.edges[0] = (short)from;
            win.edges[win.nr] = (short)to;
            int start = (line - 1) * (int)renderPitch * scale;
            if (start < 0)
                return;
            if (hudSheet != null && !hudAlways && IsScreenWindowed(0, 2))
                hudSheet.CutLine(line - 1, win.edges, win.nr, win.bits);
            var span = CollectionsMarshal.AsSpan(hudPieces);
            for (int n = span.Length - 1; n >= 0; n--)   // (the front one last)
            {
                ref var o = ref span[n];
                int row = hy - o.Y;
                if ((uint)row >= (uint)o.Height || o.Image == null || o.OnlyTold)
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
                        if (hudApart)
                        {
                            if (line <= 240)
                                hudApartPixels[(line - 1) * roomWidth + x + roomSide] = o.Faint == 0 ? Rgba(color) : Rgba(Mix(color, 0, o.Faint)) & 0xffffffu | (uint)(255 * (16 - o.Faint) / 16) << 24;
                            continue;
                        }
                        if (o.Faint != 0)   // (somebody is behind it: the picture's own pixel, the HUD's color over it)
                        {
                            int on = start + (x - from) * 4 * scale;
                            for (int sy = 0; sy < scale; sy++)
                                for (int sx = 0; sx < scale; sx++)
                                    if (on + sy * (int)renderPitch + sx * 4 + 4 <= renderBuffer.Length)
                                    {
                                        int pixel = on + sy * (int)renderPitch + sx * 4;
                                        WriteUint32(renderBuffer, pixel, Mix(color, System.BitConverter.ToUInt32(renderBuffer, pixel), o.Faint));
                                    }
                            continue;
                        }
                        if (extMixed && line <= roomLines)
                            extMix[(line - 1) * roomWidth + x + roomSide] = 0;
                        if (enhCapture && line <= roomLines)
                        {
                            ref uint info = ref enhInfo[(line - 1) * roomWidth + x + roomSide];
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

        // That much (of 16) of what is under a color.
        private static uint Mix(uint color, uint under, int faint)
        {
            uint Of(int part) => ((color >> part & 0xff) * (uint)(16 - faint) + (under >> part & 0xff) * (uint)faint) >> 4 << part;
            return Of(0) | Of(8) | Of(16);
        }

        private readonly ushort[][] hudColor = new ushort[2][];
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
                    int dst = sx + roomSide;
                    if ((uint)dst >= roomWidth || z <= dstz[dst])
                        continue;
                    int mx = mos ? sx - (((sx % m) + m) % m) : sx;
                    int hx = mx + hs;
                    for (int n = 0; n < span.Length; n++)
                    {
                        ref var o = ref span[n];
                        int row = hy - o.Y, c = hx - o.X;
                        if ((uint)row >= (uint)o.Height || (uint)c >= (uint)o.Width || o.Image == null || !Shows(o))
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
        private ushort[] extObjColor;
        private bool extObjLine;   // the current line has extended OBJ pixels
        private ushort[] extTopColor;   // Top pictures: color | 0x8000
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
            if (v == kBackdrop && extBackLine && extBackColor[i] != 0)
                return (uint)(extBackColor[i] & 0x7fff);
            return cgram[v & 0xff];
        }

        // A mods' tile pixel on BG1 / BG2: palette index 0, never drawn by the layer itself (the backdrop is 0x0500).
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private bool IsColorTilePixel(ushort v) => (v & 0x0eff) == 0 && (extBgTiles != null || extGroundTiles != null || extRecolored != null || m7Tiles != null || extBankSource != null);   // (port: the open world's banks too)

        // ---- Port: the mods' backdrop layer ----
        // Pictures behind every layer of the game, seen wherever the game shows its backdrop color (nothing drawn
        // on the main screen there): skies, parallax, a picture under a room without floor. Empty unless a mod
        // draws, so the original game renders exactly as before.

        /// <summary>Front to back. Filled by the mod layer during a game frame, emptied before the next one.</summary>
        public readonly System.Collections.Generic.List<ExtObj> backObjs = new();
        /// <summary>What the wide camera's own movement between two frames moves the picture being drawn by: taken back for a
        /// <see cref="ExtObj.Still"/> one.</summary>
        public int stillX, stillY;
        private ushort[] extBackColor;   // color | 0x8000, 0 = the game's backdrop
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
                int row = line - o.Y - (o.Still ? stillY : 0);
                if ((uint)row >= (uint)o.Height || o.Image == null)
                    continue;
                int x0 = o.X - viewShiftX + (o.Still ? stillX : 0);
                int src = (o.SrcY + (o.VFlip ? o.Height - 1 - row : row)) * o.Image.Width + o.SrcX;
                int c0 = Math.Max(0, -(x0 + roomSide)), c1 = Math.Min(o.Width, roomWidth - roomSide - x0);
                for (int c = c0; c < c1; c++)
                {
                    int dst = x0 + c + roomSide;
                    ushort px = o.Image.Pixels[src + (o.HFlip ? o.Width - 1 - c : c)];
                    if ((px & 0x8000) == 0 || extBackColor[dst] != 0)
                        continue;
                    extBackColor[dst] = px;
                    extBackLine = true;
                }
            }
            if (extSkyBank != null)
                DrawSkyLine(line + 1);
        }

        // Port: another area's sky (extSkyBank) on a row of its part of the picture, behind everything as the mods' pictures.
        private void DrawSkyLine(int row)
        {
            BgLayer bg1 = bgLayer[0], bg2 = bgLayer[1];
            int wy = extWorldY + (((bg2.vScroll - extWorldY) << 22) >> 22) + row;
            if ((uint)(wy - extSkyTop) >= (uint)extSkySize)
                return;
            // the world's x of the picture's pixel 0 (its first one is extraLeftRight before it)
            int wx0 = extWorldX + (((bg2.hScroll - extWorldX) << 22) >> 22) + viewShiftX;
            int x0 = Math.Max(-extraLeftRight, extSkyLeft - wx0), x1 = Math.Min(256 + extraLeftRight, extSkyLeft + extSkySize - wx0);
            int y = row + viewShiftY - ShiftY(0) + extSkyY;
            int map = bg1.tilemapAdr + (y >> 3 & 31) * 32 + ((y & 0x100) != 0 && bg1.tilemapHigher ? (bg1.tilemapWider ? 0x800 : 0x400) : 0);
            uint bits = 0;
            int pal = 0, at = -1;
            bool flip = false;
            for (int i = x0; i < x1; i++)
            {
                int x = i + ShiftX(0) + extSkyX;
                if (x >> 3 != at)
                {
                    at = x >> 3;
                    int tile = vram[map + (at & 31) + ((x & 0x100) != 0 && bg1.tilemapWider ? 0x400 : 0) & 0x7fff];
                    int vi = (bg1.tileAdr + (tile & 0x3ff) * 16 + ((tile & 0x8000) != 0 ? 7 - (y & 7) : y & 7)) & 0x7fff;
                    int bi = vi - AreaBank.BgFirst;
                    bits = (uint)bi < AreaBank.BgWords - 8 ? (uint)(extSkyBank.BgChars[bi] | extSkyBank.BgChars[bi + 8] << 16)
                                                           : (uint)(vram[vi] | vram[(vi + 8) & 0x7fff] << 16);
                    pal = (tile & 0x1c00) >> 6;
                    flip = (tile & 0x4000) != 0;
                }
                uint b = bits >> (flip ? x & 7 : 7 - (x & 7));
                int pixel = (int)((b & 1) | (b >> 7) & 2 | (b >> 14) & 4 | (b >> 21) & 8);
                int ci = pal + pixel;
                ref ushort to = ref extBackColor[i + roomSide];
                if (to == 0)   // (a mod's picture is before it)
                    to = (ushort)((pixel == 0 ? 0 : extSkyBank.Kept[ci] ? cgram[ci] & 0x7fff : BankColor(extSkyBank.Colors[ci])) | 0x8000);
            }
            extBackLine |= x1 > x0;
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

        // A picture's mark in the sprites' line: color 0 of a sprite palette (never drawn by a sprite), one that the color math takes or not.
        private static ushort ExtDepth(in ExtObj o) => (ushort)((o.Blended ? 0xc0 : 0x80) + (SpritePrioToPrio(o.Priority & 3, !o.Blended) << 8));

        private bool[] objOver = Array.Empty<bool>();   // this line's pixels of the mods' pictures before or behind the game's sprites: the first one there is in front
        private bool objOverLine;

        // The mods' pictures at an OAM entry: as a sprite of the game there, behind the entries before it.
        private void EvaluateAmong(int line, int entry)
        {
            foreach (ref var o in CollectionsMarshal.AsSpan(extObjs))
            {
                if (o.EntryPlusOne != entry + 1 || o.Image == null || !Shows(o))
                    continue;
                bool walking = ZeldaGame.ZeldaRtl.WalkPose >= 0;
                int top = o.Y + (walking ? ZeldaGame.ZeldaRtl.WalkOffsetY : 0), row = line - top;
                if ((uint)row >= (uint)o.Height)
                    continue;
                int x0 = o.X + (walking ? ZeldaGame.ZeldaRtl.WalkOffsetX : 0) - viewShiftX;
                int src = (o.SrcY + (o.VFlip ? o.Height - 1 - row : row)) * o.Image.Width + o.SrcX;
                ushort z = ExtDepth(o);
                int c0 = Math.Max(0, -(x0 + roomSide)), c1 = Math.Min(o.Width, roomWidth - roomSide - x0);
                for (int c = c0; c < c1; c++)
                {
                    int dst = x0 + c + roomSide;
                    ushort px = o.Image.Pixels[src + (o.HFlip ? o.Width - 1 - c : c)];
                    if ((px & 0x8000) == 0 || (objBuffer[dst] & 0xff) != 0 || PassageCover != null && UnderRoof(entry, x0 + c + viewShiftX, line))
                        continue;
                    objBuffer[dst] = z;
                    extObjColor[dst] = ObjColor(px);
                    trueColorLine = true;
                }
            }
        }

        private bool EvaluateExtObjs(int line)
        {
            if (objOverLine)
                Array.Clear(objOver);
            objOverLine = false;
            var span = CollectionsMarshal.AsSpan(extObjs);
            var rows = _extRows.AsSpan(0, Math.Min(_extRowCount, span.Length));
            for (int n = 0; n < span.Length; n++)
            {
                if (n < rows.Length && (uint)(line - rows[n].Top) >= rows[n].Height)
                    continue;   // (hundreds of particles: most are on other lines)
                ref var o = ref span[n];
                if (o.EntryPlusOne > 0)
                    continue;   // (drawn with the game's sprites)
                int row = line - (o.Screen ? o.Y - viewShiftY : o.Y);   // the HUD: placed with this picture's view shift
                if (o.Style != null && o.Image != null)
                {
                    EvaluateStyled(ref o, o.X - viewShiftX, row, line, ExtDepth(o));
                    continue;
                }
                if ((uint)row >= (uint)o.Height || o.Image == null)
                    continue;
                int x0 = o.Screen ? o.X : o.X - viewShiftX;
                int src = (o.SrcY + (o.VFlip ? o.Height - 1 - row : row)) * o.Image.Width + o.SrcX;
                ushort z = ExtDepth(o);
                int c0 = Math.Max(0, -(x0 + roomSide)), c1 = Math.Min(o.Width, roomWidth - roomSide - x0);
                for (int c = c0; c < c1; c++)
                {
                    int dst = x0 + c + roomSide;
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
                    if (o.PassageSlotPlusOne>0 && PassageCover?.Invoke(o.PassageSlotPlusOne-1,o.X+c,line)==true)continue;
                    if ((objBuffer[dst] & 0xff) != 0 && (objOver[dst] || !(o.Front || InRects(o.FrontRects, o.X + c, line))))
                        continue;   // a game sprite's pixel there (kept unless this one is in front), or a mod's in front of it
                    objBuffer[dst] = z;
                    extObjColor[dst] = ObjColor(px);   // (as the game fades its own sprites)
                    objOver[dst] = objOverLine = extObjLine = true;
                }
            }
            return extObjLine;
        }

        // Port: what only the line renderer knows makes it draw whatever the option says: the open world (the world's map and
        // the neighbours' own graphics) and what the effects read of the picture (enhInfo: a mod's color grade leaves the HUD and
        // Link as they are). Not in mode 7, whose picture's size comes from the option (GetCurrentRenderScale).
        private bool ByLines => (renderFlags & kPpuRenderFlags_NewRenderer) != 0 || mode != 7 && (extCoreToo || enhCapture || hudApart || _mixUsed != 0);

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
                if ((backObjs.Count != 0 || extBackLine || extSkyBank != null) && !forcedBlank)
                    EvaluateBackObjs(line - 1 - viewShiftY);

                if (line >= 225 + extraBottomCur || line <= blankTop)
                {
                    int clrOfs = (line - 1) * (int)renderPitch;
                    int clrLen = 4 * (256 + extraLeftRight * 2);
                    if (clrOfs >= 0 && clrOfs + clrLen <= renderBuffer.Length)
                        Array.Clear(renderBuffer, clrOfs, clrLen);
                    if (_mixUsed != 0)
                        EndMixLine(0);   // (nothing of the world is shown there)
                    if (hudApart && line <= blankTop)   // (a larger picture with nothing above the place: the HUD is at its own size, over what shows of it)
                    {
                        DrawHudApart(line);
                        if (extTopLine)
                            DrawExtTop(line);
                    }
                    if (hudPieces.Count != 0)
                        DrawHudPieces(line);   // (under a picture shorter than the screen: Link's death on a taller one)
                    return;
                }

                if (ByLines)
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
                if (_mixUsed != 0)
                    EndMixLine(line);
                if (!forcedBlank && brightness != 0 && mode != 7)
                    FieldEffect?.Invoke(this, line - 1);
                if (hudApart)
                    DrawHudApart(line);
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
            for (int i = 0; i < roomWidth; i++)
            {
                ushort c = extTopColor[i];
                if (c == 0)
                    continue;
                extTopColor[i] = 0;
                if (hudApart)
                {
                    if (line >= 1 && line <= 240)
                        hudApartPixels[(line - 1) * roomWidth + i] = Rgba(Rgb(c));
                    continue;
                }
                if (extMixed && line >= 1 && line <= roomLines)
                    extMix[(line - 1) * roomWidth + i] = 0;
                if (enhCapture && line >= 1 && line <= roomLines)
                    enhInfo[(line - 1) * roomWidth + i] = enhInfo[(line - 1) * roomWidth + i] & ~0xfu | 2;   // like the HUD: the HD effects leave it as it is
                int x = i - roomSide + extraLeftRight;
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

        /// <summary>Port (modding): the picture drawn last, 0xAABBGGRR; null when there is none.</summary>
        internal uint[] LastPicture(out int width, out int height, out int scale)
        {
            scale = GetCurrentRenderScale(renderFlags);
            int pitch = (int)renderPitch;
            width = (256 + 2 * extraLeftRight) * scale;
            height = pitch == 0 || renderBuffer == null ? 0 : Math.Min(renderBuffer.Length / pitch, (224 + extraBottomMax) * scale);
            if (height <= 0 || pitch < width * 4)
                return null;
            var pixels = new uint[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0, at = y * pitch; x < width; x++, at += 4)
                    pixels[y * width + x] = 0xff000000u | (uint)renderBuffer[at + 2] << 16 | (uint)renderBuffer[at + 1] << 8 | renderBuffer[at];
            return pixels;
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
