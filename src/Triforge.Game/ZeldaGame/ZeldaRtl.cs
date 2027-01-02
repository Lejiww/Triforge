using System;
using System.IO;
using Triforge.Snes;
using Triforge.Diagnostics;

namespace Triforge.ZeldaGame;

public static partial class ZeldaRtl
{
    public static ZeldaEnv Env;
    public static byte[] g_ram = Ram.g_ram; // Share same RAM array as Variables.cs
    public static uint g_wanted_zelda_features;
    public static int frame_ctr_dbg;

    public const int kSaveLoad_Save = 0;
    public const int kSaveLoad_Load = 1;
    public const int kSaveLoad_Replay = 2;

    // HDMA tables from C code
    private static readonly byte[] kAttractDmaTable0 = { 0x20, 0xff, 0x00, 0x50, 0x18, 0xe0, 0x50, 0x18, 0xe0, 1, 0xff, 0x00, 0 };
    private static readonly byte[] kAttractDmaTable1 = { 0x48, 0xff, 0x00, 0x30, 0x30, 0xd8, 1, 0xff, 0x00, 0 };
    private static readonly byte[] kHdmaTableForEnding = {
        0x52, 0x00, 0x06, 8, 0xe2, 0x00, 8, 0x02, 0x06, 5, 0x04, 0x06, 0x10, 0x06, 0x06, 0x81, 0xe2, 0x00, 0
    };
    private static readonly byte[] kSpotlightIndirectHdma = { 0xf8, 0x00, 0x1b, 0xf8, 0xf0, 0x1b, 0 };
    private static readonly byte[] kMapModeHdma0 = { 0xf0, 0x27, 0xdd, 0xf0, 0x07, 0xde, 0 };
    private static readonly byte[] kMapModeHdma1 = { 0xf0, 0xe7, 0xde, 0xf0, 0xc7, 0xdf, 0 };
    private static readonly byte[] kAttractIndirectHdmaTab = { 0xf0, 0x00, 0x1b, 0xf0, 0xe0, 0x1b, 0 };
    private static readonly byte[] kHdmaTableForPrayingScene = { 0xf8, 0x00, 0x1b, 0xf8, 0xf0, 0x1b, 0 };

    private static readonly byte[][] bAdrOffsets = {
        new byte[] {0, 0, 0, 0},
        new byte[] {0, 1, 0, 1},
        new byte[] {0, 0, 0, 0},
        new byte[] {0, 0, 1, 1},
        new byte[] {0, 1, 2, 3},
        new byte[] {0, 1, 0, 1},
        new byte[] {0, 0, 0, 0},
        new byte[] {0, 0, 1, 1}
    };
    private static readonly byte[] transferLength = { 1, 2, 2, 4, 4, 4, 2, 4 };

    public static readonly ushort[] kUpperBitmasks = { 0x8000, 0x4000, 0x2000, 0x1000, 0x800, 0x400, 0x200, 0x100, 0x80, 0x40, 0x20, 0x10, 8, 4, 2, 1 };
    public static readonly byte[] kLitTorchesColorPlus = { 31, 8, 4, 0 };
    public static readonly byte[] kDungeonCrystalPendantBit = { 0, 0, 4, 2, 0, 16, 2, 1, 64, 4, 1, 32, 8 };
    public static readonly sbyte[] kGetBestActionToPerformOnTile_x = { 7, 7, -3, 16 };
    public static readonly sbyte[] kGetBestActionToPerformOnTile_y = { 6, 24, 12, 12 };

    // Mode 7 zoom tables (duplicated from Attract.cs since they are private there)
    // These are the SNES ROM asset data that HDMA indirect pointers reference.
    private static readonly ushort[] kMapMode_Zooms1 = {
        375, 374, 373, 373, 372, 371, 371, 370, 369, 369, 368, 367, 367, 366, 365, 365,
        364, 363, 363, 361, 361, 360, 359, 359, 358, 357, 357, 356, 355, 355, 354, 354,
        353, 352, 352, 351, 351, 350, 349, 349, 348, 348, 347, 346, 346, 345, 345, 344,
        343, 343, 342, 342, 341, 341, 340, 339, 339, 338, 338, 337, 337, 336, 335, 335,
        334, 334, 333, 333, 332, 332, 331, 331, 330, 330, 328, 327, 327, 326, 326, 325,
        325, 324, 324, 323, 323, 322, 322, 321, 321, 320, 320, 319, 319, 318, 318, 317,
        317, 316, 316, 315, 315, 314, 314, 313, 313, 312, 312, 311, 311, 310, 310, 309,
        309, 309, 308, 308, 307, 307, 306, 306, 305, 305, 304, 304, 303, 303, 303, 302,
        302, 301, 301, 300, 300, 299, 299, 299, 298, 298, 297, 297, 295, 295, 294, 294,
        294, 293, 293, 292, 292, 292, 291, 291, 290, 290, 289, 289, 289, 288, 288, 287,
        287, 287, 286, 286, 285, 285, 285, 284, 284, 283, 283, 283, 282, 282, 281, 281,
        281, 280, 280, 279, 279, 279, 278, 278, 278, 277, 277, 276, 276, 276, 275, 275,
        275, 274, 274, 273, 273, 273, 272, 272, 272, 271, 271, 271, 270, 270, 269, 269,
        269, 268, 268, 268, 267, 267, 267, 266, 266, 266, 265, 265, 265, 264, 264, 264,
        263, 263, 262, 262, 262, 261, 261, 261, 260, 260, 260, 259, 259, 259, 258, 258,
    };

    private static readonly ushort[] kMapMode_Zooms2 = {
        136, 136, 135, 135, 135, 135, 135, 134, 134, 134, 133, 133, 133, 133, 132, 132,
        132, 132, 132, 131, 131, 131, 130, 130, 130, 130, 130, 129, 129, 129, 129, 129,
        128, 128, 128, 127, 127, 127, 127, 127, 126, 126, 126, 126, 126, 125, 125, 125,
        124, 124, 124, 124, 124, 124, 123, 123, 123, 123, 123, 122, 122, 122, 121, 121,
        121, 121, 121, 121, 120, 120, 120, 120, 120, 120, 119, 119, 119, 118, 118, 118,
        118, 118, 118, 117, 117, 117, 117, 117, 117, 116, 116, 116, 116, 115, 115, 115,
        115, 115, 115, 114, 114, 114, 114, 114, 114, 113, 113, 113, 113, 112, 112, 112,
        112, 112, 112, 112, 111, 111, 111, 111, 111, 111, 110, 110, 110, 110, 110, 109,
        109, 109, 109, 109, 109, 108, 108, 108, 108, 108, 108, 108, 107, 107, 107, 107,
        107, 106, 106, 106, 106, 106, 106, 106, 105, 105, 105, 105, 105, 105, 105, 104,
        104, 104, 104, 104, 103, 103, 103, 103, 103, 103, 103, 103, 102, 102, 102, 102,
        102, 102, 102, 101, 101, 101, 101, 101, 101, 100, 100, 100, 100, 100, 100, 100,
        100,  99,  99,  99,  99,  99,  99,  99,  99,  98,  98,  98,  98,  98,  97,  97,
         97,  97,  97,  97,  97,  97,  97,  96,  96,  96,  96,  96,  96,  96,  96,  96,
         95,  95,  95,  95,  95,  95,  95,  94,  94,  94,  94,  94,  94,  94,  94,  94,
    };

    // State recorder
    private static int _runFrameExceptionCount;
    /// <summary>Exceptions swallowed by RunFrameInternal so far (the C code would have crashed); read by ZeldaDiff.</summary>
    public static int RunFrameExceptionCount => _runFrameExceptionCount;
    public static Exception LastRunFrameException { get; private set; }

    public static void Initialize()
    {
        GameLog.Initialize();
        GameLog.LogInit("ZeldaRtl.Initialize() starting");
        Env = new ZeldaEnv();
        Env.dma = new Dma();
        Env.ppu = new Ppu();
        Env.ram = g_ram;
        Env.sram = Ram.sram;  // one SRAM: srm_var1 & co. (Variables.cs) read Ram.sram
        Env.vram = Env.ppu.vram;
        Env.player = SpcPlayer.SpcPlayer_Create();
        Env.player.SpcPlayer_Initialize();
        Env.dma.Reset();
        Env.ppu.Reset();
        // C reference: ZeldaSetLanguage called after LoadAssets to set up dialogue data
        ZeldaSetLanguage(null);
        // Initialize sprite dispatch tables
        SpriteMain.InitDispatchTable();
        SpritePrep.Initialize();
        GameLog.LogInit("ZeldaRtl.Initialize() complete");
    }

    public static int GetCurrentRenderScale(int renderFlags)
    {
        return Env.ppu.GetCurrentRenderScale((uint)renderFlags);
    }

    public static void DrawPpuFrame(byte[] pixelBuffer, int pitch, int renderFlags)
    {
        SimpleHdma[] hdmaChans = new SimpleHdma[2];
        hdmaChans[0] = new SimpleHdma();
        hdmaChans[1] = new SimpleHdma();

        Env.ppu.BeginDrawing(pixelBuffer, pitch, (uint)renderFlags);

        Env.dma.StartDma(Ram.HDMAEN_copy, true);

        SimpleHdma_Init(hdmaChans[0], Env.dma.Channel[6]);
        SimpleHdma_Init(hdmaChans[1], Env.dma.Channel[7]);

        // Mode 7 perspective correction hints
        // C reference: check which HDMA table is active and pass correct zoom values
        if ((renderFlags & Ppu.kPpuRenderFlags_4x4Mode7) != 0 && Env.ppu.mode == 7)
        {
            if (hdmaChans[0].table == kMapModeHdma0)
                Env.ppu.SetMode7PerspectiveCorrection(kMapMode_Zooms1[0], kMapMode_Zooms1[223]);
            else if (hdmaChans[0].table == kMapModeHdma1)
                Env.ppu.SetMode7PerspectiveCorrection(kMapMode_Zooms2[0], kMapMode_Zooms2[223]);
            else if (hdmaChans[0].table == kAttractIndirectHdmaTab)
                Env.ppu.SetMode7PerspectiveCorrection(Ram.Get_hdma_table_dynamic(0), Ram.Get_hdma_table_dynamic(223));
            else
                Env.ppu.SetMode7PerspectiveCorrection(0, 0);
        }
        if (GameHost.PortAdditions && Env.ppu.mode == 7 && (XMapShown || FluteMapShown))
        {
            var zooms = hdmaChans[0].table == kMapModeHdma0 ? kMapMode_Zooms1 : hdmaChans[0].table == kMapModeHdma1 ? kMapMode_Zooms2 : null;
            Env.ppu.NotePlane(zooms?[0] ?? 0, zooms?[223] ?? 0);
        }

        // C reference: if (g_zenv.ppu->extraLeftRight != 0 || render_flags & kPpuRenderFlags_Height240)
        if (RegionView!=null || Env.ppu.viewShiftX!=0 || Env.ppu.viewShiftY!=0 ||
            Env.ppu.extraLeftRight != 0 || (renderFlags & Ppu.kPpuRenderFlags_Height240) != 0 || Env.ppu.Grown)
            ConfigurePpuSideSpace();
        PaletteFade.BeforeDraw(Env.ppu);   // port: the colors the game does not hold faded as its own
        RoomPictures.BeforeDraw();   // port: sprites drawn as in another room: its pictures' colors
        OwExtTilemap.BeginFrame(Env.ppu);
        DungBigRoom.BeginDrawing(Env.ppu);   // port: a mod's big room: its other parts from their copies
        DungeonWideView.BeginDrawing(Env.ppu);   // port: the wide camera's room transitions: the old and next rooms

        int height = 224 + Env.ppu.extraBottomMax;

        // The fog of the HD atmosphere (FogIsOnGround): moved with the ground, as far as the ground is drawn (between two
        // frames too, motion smoothing). The picture only: the scroll registers are put back after the frame, the game's
        // RAM never changes.
        ushort fogH = 0, fogV = 0;
        bool fog = FogIsOnGround;
        if (fog)
        {
            fogH = Env.ppu.bgLayer[0].hScroll;
            fogV = Env.ppu.bgLayer[0].vScroll;
            Env.ppu.bgLayer[0].hScroll = (ushort)(fogH + Ram.BG2HOFS_copy2 + (Env.ppu.interpOn ? Env.ppu.interpH[1] : 0));
            Env.ppu.bgLayer[0].vScroll = (ushort)(fogV + Ram.BG2VOFS_copy2 + (Env.ppu.interpOn ? Env.ppu.interpV[1] : 0));
        }

        GameHost.World.TilesDrawing(Env.ppu);   // port: the tiles a mod gives other colors
        HudView.BeginDrawing(Env.ppu);   // port: the HUD's pieces the player (or a wide picture) has elsewhere
        bool doorCircle = (hdmaChans[0].table == kSpotlightIndirectHdma || hdmaChans[1].table == kSpotlightIndirectHdma) && DoorCircle.Begin(Env.ppu);
        for (int i = 0; i <= height; i++)
        {
            if (i == (GameCode.Has(CodeDifference.RasterInterruptAt56) ? 56 : 128) && Ram.irq_flag != 0)
            {
                PpuWrite(SnesRegs.BG3HOFS, (byte)Ram.selectfile_var8);
                PpuWrite(SnesRegs.BG3HOFS, (byte)(Ram.selectfile_var8 >> 8));
                PpuWrite(SnesRegs.BG3VOFS, 0);
                PpuWrite(SnesRegs.BG3VOFS, 0);
                if ((Ram.irq_flag & 0x80) != 0)
                {
                    Ram.irq_flag = 0;
                    zelda_snes_dummy_write(SnesRegs.NMITIMEN, 0x81);
                }
            }
            Env.ppu.RunLine(i);
            WindowLine(hdmaChans[0], i);
            WindowLine(hdmaChans[1], i);
            if (doorCircle)
                Env.ppu.wholeWindow = DoorCircle.EdgesAt(i - Env.ppu.viewShiftY);
        }
        Env.ppu.wholeWindow = null;
        HudView.EndDrawing(Env.ppu);
        Env.ppu.EndDrawing();   // port: the mods' see-through pictures
        if (fog)
        {
            Env.ppu.bgLayer[0].hScroll = fogH;
            Env.ppu.bgLayer[0].vScroll = fogV;
        }
    }

    // Port: a channel's step after a line. The rows of the game's windows (a door's circle, the lamp's light, the water let
    // into a room) are placed as its backgrounds are: the wide camera's shift, which moves these up or down the picture,
    // moves them too (its first row stands for the rows above, its last for those below).
    private static void WindowLine(SimpleHdma c, int line)
    {
        if (c.table != kSpotlightIndirectHdma)
        {
            SimpleHdma_DoLine(c);
            return;
        }
        int shift = Env.ppu.viewShiftY, row = line - shift;
        if (line == 0)
        {
            for (int n = System.Math.Min(shift, 0); n <= 0; n++)
                SimpleHdma_DoLine(c);
            return;
        }
        if (row <= 0)
            return;
        // the picture's rows past the console's 224, where the game sets no window: zeros after a door's circle (a line of
        // one pixel), the water shown before it came after the dam's flood (225 rows, FloodDam_PrepFloodHDMA)
        if (row > 223 && (row > 239 || Ram.Get_hdma_table_dynamic(row) == 0
                          || row > 224 && Ram.main_module_index == 7 && Ram.submodule_index == 13))
            return;
        SimpleHdma_DoLine(c);
    }

    public static void PpuWrite(int addr, byte val)
    {
        Env.ppu.Write((byte)addr, val);
    }

    public static void PpuWriteWord(int addr, ushort val)
    {
        PpuWrite(addr, (byte)val);
        PpuWrite(addr + 1, (byte)(val >> 8));
    }

    // Port enhancement (HD atmosphere): the fog overlays (0x97, 0x9D: the Lost Woods...) are kept still on the screen by the
    // game (only a slow drift, Overworld_OperateCameraScroll), so they seem to follow Link; drawn pinned to the ground
    // instead, wherever the woods are shown: under the item menu and the messages, at a door, as Link falls, as the game is left.
    private static bool FogIsOnGround
    {
        get
        {
            if (!GameHost.PortAdditions || !Config.Instance.EnhAtmosphere || (byte)Ram.overlay_index is not (0x97 or 0x9d))
                return false;
            int module = Ram.main_module_index == 14 ? Ram.saved_module_for_menu : Ram.main_module_index;
            return OwExtTilemap.IsOverworld(module) || module is 0x0f or 0x10 or 0x12 or 0x17 && Ram.player_is_indoors == 0;
        }
    }

    // Port (wide camera): how much of the camera's moves BG1 follows, in quarters. Indoors as Dungeon_HandleCamera moves it:
    // half of them where it is a layer far below (bg2_properties 1 and 5: the Tower of Hera's floors seen through the
    // holes), all of them elsewhere (the lamp's light and the moving floors too, placed from BG2). Outdoors as the
    // overworld's scrolling moves its overlay (the parallax of the camera's steps: a quarter for 0x95 / 0x9E, the Lost
    // Woods' canopy; none for the drifting fog 0x97 / 0x9D, but all where it is pinned to the ground; all for 0x9C; a half
    // for the others).
    internal static int Bg1ShiftQuarters()
    {
        if (Ram.player_is_indoors != 0)
        {
            // while a room loads or scrolls in, the game holds the two layers together: so does the shift
            if ((Ram.main_module_index != 7 || Ram.submodule_index != 0)
                && Ram.BG1HOFS_copy2 == Ram.BG2HOFS_copy2 && Ram.BG1VOFS_copy2 == Ram.BG2VOFS_copy2)
                return 4;
            if (Ram.main_module_index != 7 || Ram.submodule_index != 0)
                return s_bg1Quarters;
            return Ram.dung_hdr_bg2_properties is 1 or 5 && Ram.dung_hdr_collision_2_mirror == 0
                && !(Ram.hdr_dungeon_dark_with_lantern != 0 && Ram.TS_copy != 0) ? 2 : 4;
        }
        byte oi = (byte)Ram.overlay_index;
        return oi == 0x9c || FogIsOnGround ? 4 : oi is 0x97 or 0x9d ? 0 : oi is 0x95 or 0x9e ? 1 : 2;
    }

    // BG1's part of the shift, and what is added to it so that the layer stays where it is when that part changes (a room
    // of two depths entered: they part from there, as in the game).
    private static int s_bg1Quarters = 4, s_bg1MoreX, s_bg1MoreY;

    private static void ShiftBg1(bool commit, int shiftX, int shiftY)
    {
        var (partX, partY) = Bg1Part();
        if (commit)
        {
            int q = Bg1ShiftQuarters();
            if (q == 4 || Ram.player_is_indoors == 0) s_bg1MoreX = s_bg1MoreY = 0;
            else if (q != s_bg1Quarters) (s_bg1MoreX, s_bg1MoreY) = (shiftX - (shiftX * q + partX >> 2), shiftY + (partY - shiftY * q >> 2));
            s_bg1Quarters = q;
        }
        var (smoothX, smoothY) = GameHost.Services.Bg1ShiftOffset(s_bg1Quarters, ref partX, ref partY);
        Env.ppu.SetBg1Shift((shiftX * s_bg1Quarters + smoothX + partX >> 2) + s_bg1MoreX,
                            s_bg1MoreY - (partY - shiftY * s_bg1Quarters - smoothY >> 2));
    }

    /// <summary>Port: whether BG1 moves slower than the ground, by quarters of a pixel.</summary>
    public static bool Bg1InQuarters => Bg1ShiftQuarters() is 1 or 2;

    /// <summary>Port: the quarters of a pixel the game keeps aside for BG1 where it moves slower than the ground. Without
    /// them the layer trembled by a pixel, the camera moving in a wide picture that stands still.</summary>
    public static (int X, int Y) Bg1Part() =>
        Bg1InQuarters ? (Ram.BG1HOFS_subpixel >> 14, Ram.BG1VOFS_subpixel >> 14) : (0, 0);

    // C reference: zelda_rtl.c lines 140-173
    // Tells the PPU about extra rendering space for overworld/dungeon/attract
    /// <summary>Port (motion smoothing): the picture being drawn is another one of the same game frame (its side space
    /// and wide-camera shift are the frame's, not advanced again).</summary>
    public static bool RepeatPicture;

    /// <summary>
    /// Port: the wide picture's sides and shift go on to the frame just played, once: before its first picture, else before the
    /// next frame. Whether a picture is drawn of a frame or not (a replay, the turbo), and wherever a smoothed picture stands
    /// between two frames, what the game asks of the view (<see cref="ViewReach"/>: the sprites kept or removed at its edges) is
    /// then the same each time it is played.
    /// </summary>
    public static void MoveView()
    {
        if (WideView.Moved || Env.ppu == null)
            return;
        WideView.Moved = true;
        ComputeSideSpace(true, out _, out _, out _, out _, out _);
        if (Env.ppu.Grown)
            ComputeOwnShift(true, out _, out _);
        if (Partners.On)
            Partners.SeeAround();
    }

    // Where the player's own picture would be in a larger one (a mod's camera farther away).
    private static void ComputeOwnShift(bool commit, out int x, out int y)
    {
        s_asOwn = true;
        try { ComputeSideSpace(commit, out _, out _, out _, out x, out y); }
        finally { s_asOwn = false; }
    }

    /// <summary>Works something out as if the picture drawn were the player's own.</summary>
    internal static T AsOwn<T>(Func<T> what)
    {
        bool was = s_asOwn;
        s_asOwn = true;
        try { return what(); }
        finally { s_asOwn = was; }
    }

    // A linked field supplies a continuous camera in local map coordinates.
    // The native camera and its scrolling buffers still belong to the active field.
    internal static (int X,int Y,bool Left,bool Right,bool Up,bool Down)? RegionView;
    /// <summary>Where the map played lies in its region (pixels; 0, 0 outside one): what drifts over the ground, the clouds' shadows and the waves, goes on from a map to the next.</summary>
    internal static int RegionX, RegionY;
    internal static bool RegionLoading;
    internal static int WalkOffsetX,WalkOffsetY,WalkPose=-1;

    private static void ConfigurePpuSideSpace()
    {
        MoveView();
        bool another = Partners.Viewing >= 0 && Partners.Viewing != Partners.Here;   // (the view of another Link than the one the game follows)
        int extraLeft, extraRight, extraBottom, shiftX, shiftY;
        if (Partners.ShowsAll)
            Partners.ViewAll(out extraLeft, out extraRight, out extraBottom, out shiftX, out shiftY);
        else if (another)
            Partners.View(Partners.Viewing, out extraLeft, out extraRight, out extraBottom, out shiftX, out shiftY);
        else
            ComputeSideSpace(false, out extraLeft, out extraRight, out extraBottom, out shiftX, out shiftY);
        // port (motion smoothing): the wide camera's shift between the last frame's and this one's too (it moves with
        // the camera near an area's edge: smoothed scrolling on a shift jumping a frame at a time waved)
        if (!RepeatPicture) GameHost.Services.NoteViewShift(shiftX, shiftY);
        ref var noted = ref s_noted[Math.Max(Partners.Viewing, 0)];
        if (noted != (Env.ppu.extraLeftRight, Env.ppu.moreRows))
        {
            noted = (Env.ppu.extraLeftRight, Env.ppu.moreRows);
            GameHost.Services.NoteViewShift(shiftX, shiftY);   // (a picture of another size: not on its way from the last one's)
        }
        var (smoothX, smoothY) = GameHost.Services.ViewShiftOffset();
        Env.ppu.SetViewShift(shiftX + smoothX, shiftY + smoothY);
        int blank = Math.Max(s_rowsAbove, 0);
        int ownX = shiftX, ownY = shiftY;
        if (Env.ppu.Grown && another)
            Partners.ViewAsOwn(Partners.Viewing, out _, out _, out _, out ownX, out ownY);
        else if (Env.ppu.Grown)
            ComputeOwnShift(false, out ownX, out ownY);
        if (Env.ppu.Grown && Partners.ShowsAll)
            Partners.ViewOwn(out ownX, out ownY);
        Env.ppu.blankTop = Env.ppu.Grown ? blank : 0;
        ref var own = ref s_ownShifts[Math.Max(Partners.Viewing, 0)];   // (each player's view has its own)
        if (!RepeatPicture)
            own = (own.X, own.Y, ownX, ownY);
        (Env.ppu.ownShiftWasX, Env.ppu.ownShiftWasY, Env.ppu.ownShiftX, Env.ppu.ownShiftY) = own;
        ShiftBg1(!RepeatPicture && !another, ownX, ownY);
        if (Env.ppu.Grown)
            Env.ppu.SetBg1Shift(Env.ppu.bg1ShiftX + shiftX - ownX, Env.ppu.bg1ShiftY + shiftY - ownY);
        if (another && Ram.player_is_indoors != 0 && Ram.hdr_dungeon_dark_with_lantern != 0 && Partners.Apart)
        {
            var (lampX, lampY, _, _) = Partners.Lamp(Partners.Viewing);   // (his own lamp's light)
            Env.ppu.SetBg1Shift(lampX + shiftX + smoothX, lampY + shiftY + smoothY);
        }
        Partners.OthersLamps(Env.ppu, shiftX + smoothX, shiftY + smoothY);
        Env.ppu.SetExtraSideSpace(extraLeft, extraRight, extraBottom);
        Env.ppu.spriteWrapCentered = GameHost.PortAdditions;
    }

    private static readonly (int, int)[] s_noted = new (int, int)[Partners.Most];   // (each player's view has its own)
    private static readonly (int WasX, int WasY, int X, int Y)[] s_ownShifts = new (int, int, int, int)[Partners.Most];

    // The picture is the player's own, though a larger one is drawn (a mod's camera farther away, ExtZoom): how it would be placed.
    private static bool s_asOwn;
    private static bool Larger => Env.ppu.Grown && !s_asOwn;
    // The wide camera's ways; a larger picture always has them: it stays inside the area or the room.
    private static bool FollowsWide => Config.Instance.WideCamera || Larger || Partners.Together;
    private static int SideSpace => s_asOwn ? Env.ppu.ownLeftRight : Env.ppu.extraLeftRight;
    private static int BottomSpace => s_asOwn ? Env.ppu.ownBottomMax : Env.ppu.extraBottomMax;
    // How many of a larger picture's rows are above the player's own, where there is as much of the place above as below.
    private static int RowsAbove => Larger ? Env.ppu.moreRows / 2 : 0;
    private static int s_rowsAbove;   // rows above all there is, in the picture last worked out

    /// <summary>
    /// The side space and wide-camera shift of the current game state. <paramref name="commit"/> = the frame just played
    /// (advances the transition state, <see cref="MoveView"/>); false = a query (a picture, the game logic's view reach).
    /// </summary>
    public static void ComputeSideSpace(bool commit, out int extraLeft, out int extraRight, out int extraBottom,
                                        out int shiftX, out int shiftY)
    {
        extraRight = 0; extraLeft = 0; extraBottom = 0;
        s_rowsAbove = 0;
        // Port customisation (wide screen): the dungeon map (menu 0x0E, its submodule 3), drawn for 256 pixels, shows
        // as it is, centred, no side space nor the room's wide-camera shift (they moved its panels apart and sent its
        // floors and Link's head to the screen's edge); from its first black frame to its last (states 1-5), the
        // room's view kept for the way back
        if (GameHost.PortAdditions && DungeonMapShown)
        {
            shiftX = 0; shiftY = 0;
            return;
        }
        int roomShiftX = 0, roomShiftY = 0, extraTop = 0;
        bool roomView = false;
        int mod = Ram.main_module_index;
        if (mod == 14)
            mod = Ram.saved_module_for_menu;
        // Port customisation (wide camera): while the spotlight closes (0x0F) the picture keeps the shape and shift it had
        // (the room or the area left is still the one shown): it changes only once the screen is black.
        if (GameHost.PortAdditions && FollowsWide && Ram.main_module_index == 0x0f && Place.Kept.Valid)
        {
            (_, extraLeft, extraRight, extraBottom, shiftX, shiftY, s_rowsAbove) = Place.Kept;
            return;
        }
        // Port customisation (wide camera): the outdoor picture shown while it loads and under the spotlight (coming
        // out of a house, a church, a cave...) takes the same side space and shift as when Link walks there, so it
        // does not jump sideways at the first step (the spotlight opened with no shift, then 78 pixels at once).
        // The special areas (module 0x0B: Zora's waterfall, the Master Sword's glade) are outdoors too: wide as the
        // rest of the world, inside their bounds (the C shows them 4:3).
        // A hole fallen down (0x11), a dungeon entered (0x06) and the spotlight closing or opening (0x0F, 0x10) keep the
        // picture's shape and shift of where Link is - the overworld until the room is loaded, then the room's - so the
        // view changes only while the screen is black.
        if (GameHost.PortAdditions && FollowsWide && Ram.player_is_indoors == 0 &&
            (mod is 0x0b or 0x0f or 0x10 or 0x11 || mod is 0x08 or 0x0a && Ram.submodule_index >= 2))
            mod = 9;
        else if (GameHost.PortAdditions && FollowsWide && Ram.player_is_indoors != 0 && mod is 0x06 or 0x0f or 0x10 or 0x11)
            mod = 7;
        if (mod == 9)
        {
            if (Ram.main_module_index == 14 && Ram.submodule_index == 7 && Ram.overworld_map_state >= 4 ||
                GameHost.PortAdditions && FluteMapShown)
            {
                // World map
                extraLeft = Ppu.kPpuMostLeftRight;   // (all there is: SetExtraSideSpace)
                extraRight = Ppu.kPpuMostLeftRight;
                extraBottom = 16;
            }
            else
            {
                // outdoors (ow_scroll_vars0 at g_ram+0x600: ystart, yend, xstart, xend)
                var (left, right, top, bottom) = Larger ? OpenWorld.CameraRange
                    : (BitConverter.ToUInt16(g_ram, 0x604), BitConverter.ToUInt16(g_ram, 0x606), BitConverter.ToUInt16(g_ram, 0x600), BitConverter.ToUInt16(g_ram, 0x602));
                extraLeft = Ram.BG2HOFS_copy2 - left;
                extraRight = right - Ram.BG2HOFS_copy2;
                extraBottom = bottom - Ram.BG2VOFS_copy2;
                extraTop = Ram.BG2VOFS_copy2 - top;
            }
        }
        else if (mod == 7 && GameHost.PortAdditions && FollowsWide)
        {
            // Port customisation (wide camera): indoors the picture stays inside the room and slides through the
            // room transitions (Extensions/DungeonWideView.cs).
            // A dark room lit by the lamp too: its light cone (BG1, on the subscreen, 512 pixels wide: as wide as
            // the widest picture) moves with the world layers and darkens the side columns as the rest, so lighting
            // a torch neither moves the camera nor shows the sides at once - they brighten with the whole room.
            DungeonWideView.Compute(commit, s_asOwn, SideSpace, BottomSpace, RowsAbove, out extraLeft, out extraRight,
                                    out extraBottom, out roomShiftX, out roomShiftY, out s_rowsAbove);
            roomView = true;
        }
        else if (mod == 7)
        {
            // Indoors, except when the light cone is in use
            if (!(Ram.hdr_dungeon_dark_with_lantern != 0 && Ram.TS_copy != 0))
            {
                int qm = Ram.quadrant_fullsize_x >> 1;
                var rbx = Ram.room_bounds_x;
                extraLeft = Math.Max(Ram.BG2HOFS_copy2 - rbx[qm], 0);
                extraRight = Math.Max(rbx[qm + 2] - Ram.BG2HOFS_copy2, 0);
            }
            int qy = Ram.quadrant_fullsize_y >> 1;
            var rby = Ram.room_bounds_y;
            extraBottom = Math.Max(rby[qy + 2] - Ram.BG2VOFS_copy2, 0);
        }
        else if (mod == 20 || mod == 0 || mod == 1)
        {
            // (these screens' maps are 512 wide: past that they would begin again)
            extraLeft = extraRight = Env.ppu.mode == 7 ? Ppu.kPpuMostLeftRight : 256;
            extraBottom = 16;
        }
        // Port customisation (wide camera): outdoors, when one side of the area has less room than the extra
        // columns, shift the world layers so the picture stays inside the area instead of showing black.
        shiftX = roomShiftX; shiftY = roomShiftY;
        if (!roomView && !s_asOwn)
            DungeonWideView.Reset(commit);
        bool scrollTransition = false;
        if (GameHost.PortAdditions && FollowsWide && mod == 9 &&
            !(Ram.main_module_index == 14 && Ram.submodule_index == 7) && !FluteMapShown)
        {
            int e = SideSpace, bottomSpace = BottomSpace;
            scrollTransition = Ram.main_module_index == 9 && (Ram.submodule_index == 5 || Ram.submodule_index == 6) &&
                               Ram.overworld_screen_transition < 4;
            if (scrollTransition)
            {
                // Area scroll transition: the game slides the SNES screen from one area to the next with the old
                // area's bounds, then switches to the new ones. Slide the shift too, from the old area's to the new
                // area's, in step with the scroll, so the wide picture moves smoothly instead of jumping at the end.
                int dir = Ram.overworld_screen_transition;
                int pos = dir < 2 ? Ram.BG2VOFS_copy2 : Ram.BG2HOFS_copy2;
                if (!WideView.TransActive && !commit)
                {
                    shiftX = Place.LastX;   // transition not drawn yet: its first frame starts from the last shift
                    shiftY = Place.LastY;
                }
                else if (!WideView.TransActive)
                {
                    WideView.TransActive = true;
                    WideView.TransStart = pos;
                    WideView.TransEnd = BitConverter.ToUInt16(g_ram, 0x610 + dir * 2);   // (&up_down_scroll_target)[dir]
                    (Place.FromX, Place.FromY) = (Place.LastX, Place.LastY);
                    int area = (Ram.current_area_of_player >> 1) + Overworld.kOverworld_Func6B_AreaDelta[dir];
                    int big = Ram.overworld_area_is_big != 0 ? 1 : 0;
                    int xs = Overworld.OffsetBaseX(area), ys = Overworld.OffsetBaseY(area);
                    int hofsEnd = dir >= 2 ? WideView.TransEnd : Ram.BG2HOFS_copy2, vofsEnd = dir < 2 ? WideView.TransEnd : Ram.BG2VOFS_copy2;
                    int el = hofsEnd - xs, er = xs + Overworld.AreaSize2(big, area) - hofsEnd;
                    int eb = ys + Overworld.AreaSize1(big, area) - vofsEnd;
                    WideView.Ends = (el, er, vofsEnd - ys, eb);
                    WideCameraShift(e, bottomSpace, RowsAbove, vofsEnd - ys, ref el, ref er, ref eb, out Place.ToX, out Place.ToY);
                }
                else if (s_asOwn && commit && !WideView.OwnTransActive)
                {
                    // (the player's own picture's, once the larger one's transition has begun)
                    WideView.OwnTransActive = true;
                    (Place.FromX, Place.FromY) = (Place.LastX, Place.LastY);
                    var (el, er, et, eb) = WideView.Ends;
                    WideCameraShift(e, bottomSpace, 0, et, ref el, ref er, ref eb, out Place.ToX, out Place.ToY);
                }
                if (WideView.TransActive)
                {
                    int span = WideView.TransEnd - WideView.TransStart;
                    double p = span == 0 ? 1 : Math.Clamp((double)(pos - WideView.TransStart) / span, 0, 1);
                    shiftX = (int)Math.Round(Place.FromX + (Place.ToX - Place.FromX) * p);
                    shiftY = (int)Math.Round(Place.FromY + (Place.ToY - Place.FromY) * p);
                }
                // Both areas are on screen: show the whole width, the extended tilemap draws each side.
                extraLeft = e;
                extraRight = e;
                extraBottom = bottomSpace;
            }
            else
            {
                WideCameraShift(e, bottomSpace, RowsAbove, extraTop, ref extraLeft, ref extraRight, ref extraBottom, out shiftX, out shiftY);
            }
        }
        if (RegionView is {} view && mod == 9 && Ram.player_is_indoors == 0 &&
            !FluteMapShown && !ExtCamera.Active && !scrollTransition)
        {
            int e=Env.ppu.extraLeftRight, b=Env.ppu.extraBottomMax;
            int x=view.X, y=view.Y;
            if(!view.Left)x=Math.Max(x,e);
            if(!view.Right)x=Math.Min(x,BitConverter.ToUInt16(g_ram,0x606)-e);
            if(!view.Up)y=Math.Max(y,0);
            if(!view.Down)y=Math.Min(y,BitConverter.ToUInt16(g_ram,0x602)-b);
            shiftX=x-Ram.BG2HOFS_copy2;
            shiftY=Ram.BG2VOFS_copy2-y;
            extraLeft=extraRight=e;
            extraBottom=b;
        }
        if (commit)
        {
            if (!s_asOwn)
                WideView.TransActive = scrollTransition;
            if (s_asOwn || !Larger)
                WideView.OwnTransActive = scrollTransition;
            Place.LastX = shiftX;
            Place.LastY = shiftY;
            Place.Kept = (true, extraLeft, extraRight, extraBottom, shiftX, shiftY, s_rowsAbove);
        }
    }

    /// <summary>Port: the flute's map is there (from its first black frame to its last): the whole world, drawn as the X map
    /// is, never with the side space and the shift of the place Link plays the flute in (its numbers and Link's head
    /// were drawn that much to the side, in the sea).</summary>
    public static bool FluteMapShown =>
        Ram.main_module_index == 14 && Ram.submodule_index == 0x0a && Ram.overworld_map_state is >= 1 and <= 6;

    /// <summary>Port: the X map is there (from its first black frame to its last). Before, the game fades out the place
    /// Link is in, still drawn as it was.</summary>
    public static bool XMapShown =>
        Ram.main_module_index == 14 && Ram.submodule_index == 7 && Ram.overworld_map_state is >= 1 and <= 6;

    /// <summary>Port: the dungeon map is there (from its first black frame to its last), in BG1 and BG2's place.</summary>
    public static bool DungeonMapShown =>
        Ram.main_module_index == 14 && Ram.submodule_index == 3 && Ram.overworld_map_state is >= 1 and <= 5;

    private static WideView.Placing Place => Larger ? WideView.Farther : WideView.Own;

    // Wide camera: shift the view toward the inside of the area when one side has less room than the extra space.
    // (rowsAbove: how many rows a larger picture shows above, of the top there are)
    private static void WideCameraShift(int e, int bottomSpace, int rowsAbove, int top, ref int extraLeft, ref int extraRight, ref int extraBottom,
                                        out int shiftX, out int shiftY)
    {
        shiftX = shiftY = 0;
        int l = Math.Max(extraLeft, 0), r = Math.Max(extraRight, 0);
        if (l + r < 2 * e)
            shiftX = (r - l) / 2;   // the whole area is narrower than the picture: keep it centred
        else if (l < e)
            shiftX = Math.Min(e - l, Math.Max(0, r - e));
        else if (r < e)
            shiftX = -Math.Min(e - r, Math.Max(0, l - e));
        extraLeft = l + shiftX;
        extraRight = r - shiftX;
        int b = Math.Max(extraBottom, 0);
        if (rowsAbove > 0)
            shiftY = LargerShiftY(bottomSpace, rowsAbove, Math.Max(top, 0), b, out extraBottom, out s_rowsAbove);
        else if (b < bottomSpace)
        {
            shiftY = bottomSpace - b;   // show rows from above instead of black ones at the bottom
            extraBottom = bottomSpace;
        }
    }

    /// <summary>
    /// The rows a larger picture shows above the console's: <paramref name="wanted"/> of them, inside the place (it has
    /// <paramref name="top"/> above and <paramref name="bottom"/> below), or the place in its middle when it is taller than that.
    /// </summary>
    public static int LargerShiftY(int space, int wanted, int top, int bottom, out int shownBelow, out int blankAbove)
    {
        int lacking = space - top - bottom;
        int shift = lacking > 0 ? top + lacking / 2 : Math.Clamp(wanted, Math.Max(space - bottom, 0), Math.Max(Math.Min(top, space), Math.Max(space - bottom, 0)));
        blankAbove = Math.Max(shift - top, 0);
        shownBelow = Math.Min(space, bottom + shift);
        return shift;
    }

    // C reference: zelda_rtl.c ZeldaSetLanguage
    // Uses kDialogueMap asset to find language index, sets dialogue data
    public static void ZeldaSetLanguage(string language)
    {
        byte[] defaultConf = { 0, 0, 0 };
        byte[] found = defaultConf;
        int foundOffset = 0;
        int foundSize = 3;

        if (language != null)
        {
            for (int i = 0; ; i++)
            {
                MemBlk mb = Assets.kDialogueMap(i);
                if (mb.ptr == null)
                    break;
                MemBlk name = TypeHelpers.FindIndexInMemblk(mb, 0);
                if (name.ptr != null && name.size == language.Length)
                {
                    bool match = true;
                    for (int j = 0; j < language.Length; j++)
                    {
                        if (name.ptr[name.offset + j] != (byte)language[j])
                        {
                            match = false;
                            break;
                        }
                    }
                    if (match)
                    {
                        MemBlk conf = TypeHelpers.FindIndexInMemblk(mb, 1);
                        if (conf.ptr != null && conf.size >= 3)
                        {
                            found = conf.ptr;
                            foundOffset = conf.offset;
                            foundSize = conf.size;
                        }
                        break;
                    }
                }
            }
        }

        // found[0] = dialogue index, found[1] = font index, found[2] = flags
        MemBlk dialogueBlk = Assets.kDialogue(found[foundOffset]);
        MemBlk fontBlk = Assets.kDialogueFont(found[foundOffset + 1]);
        Env.dialogueData = dialogueBlk.ptr;
        Env.dialogueDataOffset = dialogueBlk.offset;
        Env.dialogueDataSize = dialogueBlk.size;
        Env.dialogueFontData = fontBlk.ptr;
        Env.dialogueFontDataOffset = fontBlk.offset;
        Env.dialogueFontDataSize = fontBlk.size;
        Env.dialogueFlags = found[foundOffset + 2];
    }

    private static void ZeldaInitializationCode()
    {
        zelda_snes_dummy_write(SnesRegs.NMITIMEN, 0);
        zelda_snes_dummy_write(SnesRegs.HDMAEN, 0);
        zelda_snes_dummy_write(SnesRegs.MDMAEN, 0);

        Misc.Sound_LoadIntroSongBank();

        Startup_InitializeMemory();

        Ram.animated_tile_data_src = 0xa680;
        Ram.dma_source_addr_9 = 0xb280;
        Ram.dma_source_addr_14 = (ushort)(0xb280 + 0x60);
        zelda_snes_dummy_write(SnesRegs.NMITIMEN, 0x81);
    }

    // zelda_rtl.h: static inline void zelda_snes_dummy_write(uint32 adr, uint8 val) {}
    private static void zelda_snes_dummy_write(int adr, byte val) { }

    private static void ClearOamBuffer()
    {  // 80841e
        for (int i = 0; i < 128; i++)
            g_ram[0x800 + i * 4 + 1] = 0xf0;  // oam_buf[i].y
        ExtSpriteSlots.ClearOam();   // port: the extended OAM is rebuilt every frame too
        OamOverflow.Clear();   // port
        Sprite.ClearOamBanks();   // port: the entries' graphics banks go with them
    }

    private static void ZeldaRunGameLoop()
    {
        Ram.frame_counter++;
        ClearOamBuffer();
        DungBigRoom.FrameStart();   // port: a mod's big room left some way other than its edges
        GameLog.NewFrame();
        Misc.Module_MainRouting();
        Misc.NMI_PrepareSprites();
        Ram.nmi_boolean = 0;
    }

    private static void ZeldaRunPolyLoop()
    {
        if (Ram.intro_did_run_step != 0 && Ram.nmi_flag_update_polyhedral == 0)
        {
            Poly.RunFrame();
            Ram.intro_did_run_step = 0;
            Ram.nmi_flag_update_polyhedral = 0xff;
        }
    }

    public static void RunFrameInternal(ushort input, int runWhat)
    {
        // The try/catch is ZeldaDiff/host instrumentation (the C would crash); game logic is unchanged.
        try
        {
            if (Ram.animated_tile_data_src == 0)
                ZeldaInitializationCode();

            if ((runWhat & 2) != 0)
                ZeldaRunPolyLoop();
            if ((runWhat & 1) != 0)
                ZeldaRunGameLoop();
            Nmi.Interrupt_NMI(input);
        }
        catch (Exception ex)
        {
            _runFrameExceptionCount++;
            LastRunFrameException = ex;
            GameLog.LogError($"RunFrame CRASH #{_runFrameExceptionCount}: {ex.GetType().Name}: {ex.Message} | m={Ram.main_module_index} s={Ram.submodule_index} ss={Ram.subsubmodule_index}\n{ex.StackTrace}");
        }
    }

    private static int IncrementCrystalCountdown(int addr, byte v)
    {
        int t = g_ram[addr] + v;
        g_ram[addr] = (byte)t;
        return t >> 8;
    }

    public delegate void ZeldaRunFrameFunc(ushort input, int run_what);
    public delegate void ZeldaSyncAllFunc();
    private static byte[] g_emu_memory_ptr;
    private static ZeldaRunFrameFunc g_emu_runframe;
    private static ZeldaSyncAllFunc g_emu_syncall;
    private static bool g_emu_compares_text;

    /// <summary>
    /// The original game's code run beside the port, frame by frame (zelda3's verification; tools/RomDiff for another
    /// version's ROM). <paramref name="comparesText"/>: the emulated ROM holds the text the port plays (another
    /// version's own text engine, ported from it); otherwise frames are compared only with the C's own English text.
    /// </summary>
    public static void ZeldaSetupEmuCallbacks(byte[] emu_ram, ZeldaRunFrameFunc func, ZeldaSyncAllFunc sync_all, bool comparesText = false)
    {
        g_emu_memory_ptr = emu_ram;
        g_emu_runframe = func;
        g_emu_syncall = sync_all;
        g_emu_compares_text = comparesText;
    }

    private static void EmuSynchronizeWholeState()
    {
        if (g_emu_syncall != null)
            g_emu_syncall();
    }

    // |offs| must be an offset into g_ram, will synchronize the RAM memory with the emulator.
    private static void EmuSyncMemoryRegion(int offs, int n)
    {
        System.Diagnostics.Debug.Assert(offs >= 0 && offs < 0x20000);
        if (g_emu_memory_ptr != null)
            Array.Copy(g_ram, offs, g_emu_memory_ptr, offs, n);
    }

    private static void Startup_InitializeMemory()
    {  // 8087c0
        Array.Clear(g_ram, 0x0, 0x2000);
        Ram.Set_main_palette_buffer(0, 0);
        Ram.srm_var1 = 0;
        byte[] sram = Env.sram;
        if (WORD(sram, 0x3e5) != 0x55aa)
            SetWORD(sram, 0x3e5, 0);
        if (WORD(sram, 0x8e5) != 0x55aa)
            SetWORD(sram, 0x8e5, 0);
        if (WORD(sram, 0xde5) != 0x55aa)
            SetWORD(sram, 0xde5, 0);
        Ram.INIDISP_copy = 0x80;
        Ram.flag_update_cgram_in_nmi++;
    }

    private static ushort WORD(byte[] a, int o) => (ushort)(a[o] | a[o + 1] << 8);
    private static void SetWORD(byte[] a, int o, ushort v) { a[o] = (byte)v; a[o + 1] = (byte)(v >> 8); }

    public static void ByteArray_AppendVl(ByteArray arr, uint v)
    {
        for (; v >= 255; v -= 255)
            Util.ByteArray_AppendByte(arr, 255);
        Util.ByteArray_AppendByte(arr, (byte)v);
    }

    // SaveLoadFunc(void *ctx, void *data, size_t data_size)
    public delegate void SaveLoadFunc(object ctx, byte[] data, int offset, int data_size);

    public static void saveFunc(object ctx_in, byte[] data, int offset, int data_size)
    {
        Util.ByteArray_AppendData((ByteArray)ctx_in, data, offset, data_size);
    }

    public class LoadFuncState
    {
        public byte[] buf;
        public int p, pend;
    }

    public static void loadFunc(object ctx, byte[] data, int offset, int data_size)
    {
        LoadFuncState st = (LoadFuncState)ctx;
        System.Diagnostics.Debug.Assert(st.pend - st.p >= data_size);
        Array.Copy(st.buf, st.p, data, offset, data_size);
        st.p += data_size;
    }

    // dsp_saveload / dma_saveload / ppu_saveload: the Snes classes expose the same byte layout as
    // SaveLoad(BinaryWriter) / SaveLoad(BinaryReader); route them through |func|'s context.
    private static void ComponentSaveLoad(SaveLoadFunc func, object ctx, Action<BinaryWriter> save, Action<BinaryReader> load)
    {
        if (func == saveFunc)
        {
            var ms = new MemoryStream();
            var bw = new BinaryWriter(ms);
            save(bw);
            bw.Flush();
            func(ctx, ms.GetBuffer(), 0, (int)ms.Length);
        }
        else
        {
            LoadFuncState st = (LoadFuncState)ctx;
            var ms = new MemoryStream(st.buf, st.p, st.pend - st.p, false);
            load(new BinaryReader(ms));
            st.p += (int)ms.Position;
        }
    }

    private static void InternalSaveLoad(SaveLoadFunc func, object ctx)
    {
        byte[] junk = new byte[58];
        func(ctx, junk, 0, 27);
        func(ctx, Env.player.Ram, 0, 0x10000);  // apu ram
        func(ctx, junk, 0, 40); // junk
        ComponentSaveLoad(func, ctx, Env.player.Dsp.SaveLoad, Env.player.Dsp.SaveLoad); // 3024 bytes of dsp
        func(ctx, junk, 0, 15); // spc junk
        ComponentSaveLoad(func, ctx, Env.dma.SaveLoad, Env.dma.SaveLoad); // 192 bytes of dma state
        ComponentSaveLoad(func, ctx, Env.ppu.SaveLoad, Env.ppu.SaveLoad); // 66619 + 512 + 174
        func(ctx, Env.sram, 0, 0x2000);  // 8192 bytes of sram
        func(ctx, junk, 0, 58); // snes junk
        func(ctx, Env.ram, 0, 0x20000);  // 0x20000 bytes of ram
        func(ctx, junk, 0, 4); // snes junk
    }

    public static void Reset(bool preserveSram)
    {
        frame_ctr_dbg = 0;
        Env.dma.Reset();
        Env.ppu.Reset();
        Array.Clear(Env.ram, 0, 0x20000);
        if (!preserveSram)
            Array.Clear(Env.sram, 0, 0x2000);
        Audio.ZeldaApuLock();
        Audio.ZeldaRestoreMusicAfterLoad_Locked(true);
        Audio.ZeldaApuUnlock();
        EmuSynchronizeWholeState();
    }

    private static void LoadSnesState(SaveLoadFunc func, object ctx)
    {
        StatesLoaded++;
        // Do the actual loading
        Audio.ZeldaApuLock();
        InternalSaveLoad(func, ctx);
        Array.Copy(Env.ram, 0x1b00, Env.ram, 0x1DBA0, 224 * 2); // hdma table was moved

        Audio.ZeldaRestoreMusicAfterLoad_Locked(false);
        Audio.ZeldaApuUnlock();
        EmuSynchronizeWholeState();
    }

    private static void SaveSnesState(SaveLoadFunc func, object ctx)
    {
        Array.Copy(Env.ram, 0x1DBA0, Env.ram, 0x1b00, 224 * 2); // hdma table was moved
        Audio.ZeldaApuLock();
        Audio.ZeldaSaveMusicStateToRam_Locked();
        InternalSaveLoad(func, ctx);
        Audio.ZeldaApuUnlock();
    }

    // ---- port: the whole state kept in memory (replays, network games), not in a file ----

    /// <summary>The whole game at one moment, kept in memory: the console's state (as a save state has it) and the layers' part.</summary>
    public sealed class GameSnapshot
    {
        public byte[] Snes;      // SaveSnesState's bytes
        public byte[] Hdma;      // WRAM 0x1b00-0x1cbf as it was (SaveSnesState copies the HDMA table over it)
        public byte[] Port;      // the port additions' own state (PortState), null: none
        public byte[] Upper;     // the layers' part (IGameEvents.CaptureState), null: none

        public byte[] ToBytes()
        {
            var ms = new MemoryStream();
            var w = new BinaryWriter(ms);
            w.Write(2);
            foreach (var b in new[] { Snes, Hdma, Port, Upper })
            {
                w.Write(b?.Length ?? -1);
                if (b != null) w.Write(b);
            }
            w.Flush();
            return ms.ToArray();
        }

        public static GameSnapshot FromBytes(byte[] data)
        {
            var r = new BinaryReader(new MemoryStream(data));
            if (r.ReadInt32() != 2)
                throw new InvalidDataException("unknown state version");
            byte[] Next() { int n = r.ReadInt32(); return n < 0 ? null : r.ReadBytes(n); }
            return new GameSnapshot { Snes = Next(), Hdma = Next(), Port = Next(), Upper = Next() };
        }
    }

    private const int kHdmaCopy = 0x1b00, kHdmaCopySize = 224 * 2;

    // SaveSnesState without its trace in WRAM (it copies the HDMA table to 0x1b00, as the C's file states have it).
    private static byte[] SaveSnesStateKeepingRam(ByteArray into)
    {
        byte[] keep = new byte[kHdmaCopySize];
        Array.Copy(Env.ram, kHdmaCopy, keep, 0, kHdmaCopySize);
        SaveSnesState(saveFunc, into);
        Array.Copy(keep, 0, Env.ram, kHdmaCopy, kHdmaCopySize);
        return keep;
    }

    private static readonly ByteArray s_capture = new();   // (used again: a game that can go back is captured ten times a second)

    /// <summary>The whole game now, in memory: the same thing as a save state, without a file or the key log.</summary>
    public static GameSnapshot CaptureState()
    {
        var arr = s_capture;
        arr.size = 0;
        byte[] keep = SaveSnesStateKeepingRam(arr);
        var snes = new byte[arr.size];
        Array.Copy(arr.data, snes, arr.size);
        return new GameSnapshot { Snes = snes, Hdma = keep, Port = PortState.Capture(), Upper = GameHost.Events.CaptureState() };
    }

    /// <summary>
    /// Puts a state captured in memory back, as loading a save state does (the layers are told, the music goes on from
    /// it); the key log starts again from it (a state saved later replays from here).
    /// </summary>
    public static void RestoreState(GameSnapshot s)
    {
        var st = new LoadFuncState { buf = s.Snes, p = 0, pend = s.Snes.Length };
        LoadSnesState(loadFunc, st);
        System.Diagnostics.Debug.Assert(st.p == st.pend);
        Array.Copy(s.Hdma, 0, Env.ram, kHdmaCopy, kHdmaCopySize);
        EmuSyncMemoryRegion(kHdmaCopy, kHdmaCopySize);
        PaletteFade.KeepWanted();   // (a state from before it was kept there)
        PortState.Restore(s.Port);
        // the key log from this moment (as StateRecorder_ClearKeyLog, without replay)
        var sr = state_recorder;
        sr.replay_mode = false;
        sr.base_snapshot = new ByteArray();
        SaveSnesStateKeepingRam(sr.base_snapshot);
        sr.log = new ByteArray();
        sr.frames_since_last = sr.total_frames = 0;
        sr.replay_pos = sr.replay_pos_last_complete = sr.replay_frame_counter = sr.replay_next_cmd_at = 0;
        for (int i = 0; i < 12; i++)
            if (((sr.last_inputs >> i) & 1) != 0)
                StateRecorder_RecordCmd(sr, (byte)(i << 4));
        sr.frames_since_last = 0;
        GameHost.Events.OnStateRestored(s.Upper);
        if (GameHost.PortAdditions)
            LinkColors.AfterStateLoad();
    }

    /// <summary>A hash of the game's memory (WRAM and SRAM): two games with the same one are at the same moment.</summary>
    public static ulong StateHash() => Fnv(Env.sram, Fnv(Env.ram, 14695981039346656037UL));

    /// <summary>The same made fast, with the other players' Links too: two devices that play together compare it at every frame.</summary>
    public static ulong MomentHash()
    {
        // (not the sprites' tiles waiting for the screen, 0x800-0xa9f: made again at every frame, read by none, and a picture drawn may put some away)
        // (nor the sounds asked for, 0x12c-0x12f: an achievement's is one device's own)
        // (nor the colors, and that they go to the screen, 0x15: each player keeps the hair, the clothes, the look they chose for Link, and the game reads none of them to play)
        var h = new MomentPrint();
        h.Add(Env.ram.AsSpan(0, 0x14));
        h.Add(BitConverter.ToUInt32(Env.ram, 0x14) & ~0xff00u);
        h.Add(Env.ram.AsSpan(0x18, 0x12c - 0x18));
        h.Add(Env.ram.AsSpan(0x130, 0x800 - 0x130));
        h.Add(Env.ram.AsSpan(0xaa0, Ram.aux_palette_buffer_offset - 0xaa0));
        h.Add(Env.ram.AsSpan(Ram.main_palette_buffer_offset + 0x200, Ram.mapbak_palette_offset - Ram.main_palette_buffer_offset - 0x200));
        h.Add(Env.ram.AsSpan(Ram.mapbak_palette_offset + 0x200));
        h.Add(Env.sram);
        Partners.Print(ref h);
        return h.Value;
    }

    /// <summary>How many times the game's state was put in place of another (a state loaded, a reset) since the start.</summary>
    public static int StatesLoaded { get; private set; }

    /// <summary>FNV-1a 64 of <paramref name="data"/> on from <paramref name="h"/>.</summary>
    public static ulong Fnv(ReadOnlySpan<byte> data, ulong h = 14695981039346656037UL)
    {
        foreach (byte b in data)
            h = (h ^ b) * 1099511628211UL;
        return h;
    }

    /// <summary>
    /// Whether music plays, as the game frame reads it (APUI00, which the ancilla code waits on): from the sound
    /// heard (-1, the C), or given (0/1) by a replay or a network game, whose players' music may not be at the same
    /// point.
    /// </summary>
    public static int MusicPlayingGiven = -1;

    /// <summary>Whether music plays here, by the sound heard (what the frame takes unless <see cref="MusicPlayingGiven"/>).</summary>
    public static bool MusicPlayingHeard => Audio.ZeldaIsMusicPlaying();

    public class StateRecorder
    {
        public ushort last_inputs;
        public uint frames_since_last;
        public uint total_frames;

        // For replay
        public uint replay_pos, replay_pos_last_complete;
        public uint replay_frame_counter;
        public uint replay_next_cmd_at;
        public byte replay_cmd;
        public bool replay_mode;

        public ByteArray log = new ByteArray();
        public ByteArray base_snapshot = new ByteArray();
    }

    private static StateRecorder state_recorder = new StateRecorder();
    public static bool IsReplaying => state_recorder.replay_mode;

    public static void StateRecorder_Init(StateRecorder sr)
    {
        sr.last_inputs = 0;
        sr.frames_since_last = sr.total_frames = 0;
        sr.replay_pos = sr.replay_pos_last_complete = 0;
        sr.replay_frame_counter = sr.replay_next_cmd_at = 0;
        sr.replay_cmd = 0;
        sr.replay_mode = false;
        sr.log = new ByteArray();
        sr.base_snapshot = new ByteArray();
    }

    public static void StateRecorder_RecordCmd(StateRecorder sr, byte cmd)
    {
        int frames = (int)sr.frames_since_last;
        sr.frames_since_last = 0;
        int x = (cmd < 0xc0) ? 0xf : 0x1;
        Util.ByteArray_AppendByte(sr.log, (byte)(cmd | (frames < x ? frames : x)));
        if (frames >= x)
            ByteArray_AppendVl(sr.log, (uint)(frames - x));
    }

    public static void StateRecorder_Record(StateRecorder sr, ushort inputs)
    {
        ushort diff = (ushort)(inputs ^ sr.last_inputs);
        if (diff != 0)
        {
            sr.last_inputs = inputs;
            for (int i = 0; i < 12; i++)
            {
                if (((diff >> i) & 1) != 0)
                    StateRecorder_RecordCmd(sr, (byte)(i << 4));
            }
        }
        sr.frames_since_last++;
        sr.total_frames++;
    }

    public static void StateRecorder_RecordPatchByte(StateRecorder sr, uint addr, byte[] value, int valueOffset, int num)
    {
        System.Diagnostics.Debug.Assert(addr < 0x20000);

        int lq = (num - 1) <= 3 ? (num - 1) : 3;
        StateRecorder_RecordCmd(sr, (byte)(0xc0 | ((addr & 0x10000) != 0 ? 2 : 0) | lq << 2));
        if (lq == 3)
            ByteArray_AppendVl(sr.log, (uint)(num - 1 - 3));
        Util.ByteArray_AppendByte(sr.log, (byte)(addr >> 8));
        Util.ByteArray_AppendByte(sr.log, (byte)addr);
        for (int i = 0; i < num; i++)
            Util.ByteArray_AppendByte(sr.log, value[valueOffset + i]);
    }

    public static void ReadFromFile(Stream f, byte[] data, int n)
    {
        if (f.ReadAtLeast(data.AsSpan(0, n), n, false) != n)
            TypeHelpers.Die("fread failed\n");
    }

    public static void StateRecorder_Load(StateRecorder sr, Stream f, bool replay_mode)
    {
        // todo: fix robustness on invalid data.
        uint[] hdr = new uint[8];
        byte[] hdrBytes = new byte[32];
        ReadFromFile(f, hdrBytes, 32);
        for (int i = 0; i < 8; i++)
            hdr[i] = BitConverter.ToUInt32(hdrBytes, i * 4);

        System.Diagnostics.Debug.Assert(hdr[0] == 1);

        sr.total_frames = hdr[1];
        Util.ByteArray_Resize(sr.log, (int)hdr[2]);
        ReadFromFile(f, sr.log.data, sr.log.size);
        sr.last_inputs = (ushort)hdr[3];
        sr.frames_since_last = hdr[4];

        Util.ByteArray_Resize(sr.base_snapshot, (int)((hdr[5] & 1) != 0 ? hdr[6] : 0));
        ReadFromFile(f, sr.base_snapshot.data, sr.base_snapshot.size);

        sr.replay_next_cmd_at = 0;

        sr.replay_mode = replay_mode;
        if (replay_mode)
        {
            sr.frames_since_last = 0;
            sr.last_inputs = 0;
            sr.replay_pos = sr.replay_pos_last_complete = 0;
            sr.replay_frame_counter = 0;
            // Load snapshot from |base_snapshot_|, or reset if empty.

            if (sr.base_snapshot.size != 0)
            {
                LoadFuncState state = new LoadFuncState { buf = sr.base_snapshot.data, p = 0, pend = sr.base_snapshot.size };
                LoadSnesState(loadFunc, state);
                System.Diagnostics.Debug.Assert(state.p == state.pend);
            }
            else
            {
                Reset(false);
            }
        }
        else
        {
            // Resume replay from the saved position?
            sr.replay_pos = sr.replay_pos_last_complete = hdr[5] >> 1;
            sr.replay_frame_counter = hdr[7];
            sr.replay_mode = (sr.replay_frame_counter != 0);

            ByteArray arr = new ByteArray();
            Util.ByteArray_Resize(arr, (int)hdr[6]);
            ReadFromFile(f, arr.data, arr.size);
            LoadFuncState state = new LoadFuncState { buf = arr.data, p = 0, pend = arr.size };
            LoadSnesState(loadFunc, state);
            Util.ByteArray_Destroy(arr);
            System.Diagnostics.Debug.Assert(state.p == state.pend);
        }
    }

    public static void StateRecorder_Save(StateRecorder sr, Stream f)
    {
        uint[] hdr = new uint[8];
        ByteArray arr = new ByteArray();
        SaveSnesState(saveFunc, arr);
        System.Diagnostics.Debug.Assert(sr.base_snapshot.size == 0 || sr.base_snapshot.size == arr.size);

        hdr[0] = 1;
        hdr[1] = sr.total_frames;
        hdr[2] = (uint)sr.log.size;
        hdr[3] = sr.last_inputs;
        hdr[4] = sr.frames_since_last;
        hdr[5] = sr.base_snapshot.size != 0 ? 1u : 0u;
        hdr[6] = (uint)arr.size;
        // If saving while in replay mode, also need to persist
        // sr->replay_pos_last_complete and sr->replay_frame_counter
        // so the replaying can be resumed.
        if (sr.replay_mode)
        {
            hdr[5] |= sr.replay_pos_last_complete << 1;
            hdr[7] = sr.replay_frame_counter;
        }
        byte[] hdrBytes = new byte[32];
        for (int i = 0; i < 8; i++)
            BitConverter.TryWriteBytes(hdrBytes.AsSpan(i * 4), hdr[i]);
        f.Write(hdrBytes, 0, 32);
        // C fwrite() of 0 bytes is a no-op even with a NULL buffer; Stream.Write throws on null.
        if (hdr[2] != 0) f.Write(sr.log.data, 0, (int)hdr[2]);
        if (sr.base_snapshot.size != 0) f.Write(sr.base_snapshot.data, 0, sr.base_snapshot.size);
        if (arr.size != 0) f.Write(arr.data, 0, arr.size);

        Util.ByteArray_Destroy(arr);
    }

    public static void StateRecorder_ClearKeyLog(StateRecorder sr)
    {
        Console.Write("Clearing key log!\n");
        sr.base_snapshot.size = 0;
        SaveSnesState(saveFunc, sr.base_snapshot);
        ByteArray old_log = sr.log;
        int old_frames_since_last = (int)sr.frames_since_last;
        sr.log = new ByteArray();
        // If there are currently any active inputs, record them initially at timestamp 0.
        sr.frames_since_last = 0;
        if (sr.last_inputs != 0)
        {
            for (int i = 0; i < 12; i++)
            {
                if (((sr.last_inputs >> i) & 1) != 0)
                    StateRecorder_RecordCmd(sr, (byte)(i << 4));
            }
        }
        if (sr.replay_mode)
        {
            // When clearing the key log while in replay mode, we want to keep
            // replaying but discarding all key history up until this point.
            if (sr.replay_next_cmd_at != 0xffffffff)
            {
                sr.replay_next_cmd_at -= (uint)old_frames_since_last;
                sr.frames_since_last = sr.replay_next_cmd_at;
                sr.replay_pos_last_complete = (uint)sr.log.size;
                StateRecorder_RecordCmd(sr, sr.replay_cmd);
                int old_replay_pos = (int)sr.replay_pos;
                sr.replay_pos = (uint)sr.log.size;
                Util.ByteArray_AppendData(sr.log, old_log.data, old_replay_pos, old_log.size - old_replay_pos);
            }
            sr.total_frames -= sr.replay_frame_counter;
            sr.replay_frame_counter = 0;
        }
        else
        {
            sr.total_frames = 0;
        }
        Util.ByteArray_Destroy(old_log);
        sr.frames_since_last = 0;
    }

    public static ushort StateRecorder_ReadNextReplayState(StateRecorder sr)
    {
        System.Diagnostics.Debug.Assert(sr.replay_mode);
        while (sr.frames_since_last >= sr.replay_next_cmd_at)
        {
            int replay_pos = (int)sr.replay_pos;
            if (replay_pos != sr.replay_pos_last_complete)
            {
                // Apply next command
                sr.frames_since_last = 0;
                if (sr.replay_cmd < 0xc0)
                {
                    sr.last_inputs ^= (ushort)(1 << (sr.replay_cmd >> 4));
                }
                else if (sr.replay_cmd < 0xd0)
                {
                    int nb = 1 + ((sr.replay_cmd >> 2) & 3);
                    byte t;
                    if (nb == 4)
                    {
                        do
                        {
                            nb += t = sr.log.data[replay_pos++];
                        } while (t == 255);
                    }
                    uint addr = (uint)(((sr.replay_cmd >> 1) & 1) << 16);
                    addr |= (uint)(sr.log.data[replay_pos++] << 8);
                    addr |= sr.log.data[replay_pos++];
                    do
                    {
                        g_ram[addr & 0x1ffff] = sr.log.data[replay_pos++];
                        EmuSyncMemoryRegion((int)(addr & 0x1ffff), 1);
                    } while ((addr++, --nb).Item2 != 0);
                }
                else
                {
                    System.Diagnostics.Debug.Assert(false);
                }
            }
            sr.replay_pos_last_complete = (uint)replay_pos;
            if (replay_pos >= sr.log.size)
            {
                sr.replay_pos = (uint)replay_pos;
                sr.replay_next_cmd_at = 0xffffffff;
                break;
            }
            // Read the next one
            byte cmd = sr.log.data[replay_pos++], t2;
            int mask = (cmd < 0xc0) ? 0xf : 0x1;
            int frames = cmd & mask;
            if (frames == mask)
            {
                do
                {
                    frames += t2 = sr.log.data[replay_pos++];
                } while (t2 == 255);
            }
            sr.replay_next_cmd_at = (uint)frames;
            sr.replay_cmd = cmd;
            sr.replay_pos = (uint)replay_pos;
        }
        sr.frames_since_last++;
        // Turn off replay mode after we reached the final frame position
        if (++sr.replay_frame_counter >= sr.total_frames)
        {
            sr.replay_mode = false;
        }
        return sr.last_inputs;
    }

    public static void StateRecorder_StopReplay(StateRecorder sr)
    {
        if (!sr.replay_mode)
            return;
        sr.replay_mode = false;
        sr.total_frames = sr.replay_frame_counter;
        sr.log.size = (int)sr.replay_pos_last_complete;
    }

    /// <summary>The buttons the last frame ran with (a replay's own when replaying): for the test tools.</summary>
    public static int LastFrameInput { get; private set; }

    public static bool RunFrame(int inputs)
    {
        MoveView();   // port: the last frame's, when no picture was drawn of it
        WideView.Moved = false;
        if (Env.ppu != null) Env.ppu.oamStamp++;   // port: OAM entries recorded from here on belong to this frame
        // Avoid up/down and left/right from being pressed at the same time
        if ((inputs & 0x30) == 0x30) inputs ^= 0x30;
        if ((inputs & 0xc0) == 0xc0) inputs ^= 0xc0;

        frame_ctr_dbg++;

        bool is_replay = state_recorder.replay_mode;

        // Either copy state or apply state
        if (is_replay)
        {
            inputs = StateRecorder_ReadNextReplayState(state_recorder);
        }
        else
        {
            StateRecorder_Record(state_recorder, (ushort)inputs);

            // This is whether APUI00 is true or false, this is used by the ancilla code.
            byte apui00 = MusicPlayingGiven >= 0 ? (byte)MusicPlayingGiven : Audio.ZeldaIsMusicPlaying() ? (byte)1 : (byte)0;   // port: given by a replay / network game
            if (apui00 != g_ram[Ram.kRam_APUI00])
            {
                g_ram[Ram.kRam_APUI00] = apui00;
                EmuSyncMemoryRegion(Ram.kRam_APUI00, 1);
                StateRecorder_RecordPatchByte(state_recorder, 0x648, new byte[] { apui00 }, 0, 1);
            }

            if (Ram.animated_tile_data_src != 0)
            {
                // Whenever we're no longer replaying, we'll remember what bugs were fixed,
                // but only if game is initialized.
                if (g_ram[Ram.kRam_BugsFixed] < Ram.kBugFix_Latest)
                {
                    g_ram[Ram.kRam_BugsFixed] = Ram.kBugFix_Latest;
                    EmuSyncMemoryRegion(Ram.kRam_BugsFixed, 1);
                    StateRecorder_RecordPatchByte(state_recorder, Ram.kRam_BugsFixed, g_ram, Ram.kRam_BugsFixed, 1);
                }

                uint wanted = g_wanted_zelda_features;
                if (GameHost.Menus.LRSwapItems == false)   // port: the host has no item on L, R and X
                    wanted &= ~Features.kFeatures0_SwitchLR;
                if (Ram.enhanced_features0 != wanted)
                {
                    Ram.enhanced_features0 = wanted;
                    EmuSyncMemoryRegion(Ram.kRam_Features0, 4);
                    StateRecorder_RecordPatchByte(state_recorder, Ram.kRam_Features0, g_ram, Ram.kRam_Features0, 4);
                }
            }
        }

        LastFrameInput = inputs;

        int run_what;
        if (g_ram[Ram.kRam_BugsFixed] < Ram.kBugFix_PolyRenderer)
        {
            // A previous version of this code alternated the game loop with
            // the poly renderer.
            run_what = (Ram.is_nmi_thread_active != 0 && Ram.thread_other_stack != 0x1f31) ? 2 : 1;
        }
        else
        {
            // The snes seems to let poly rendering run for a little
            // while each fram until it eventually completes a frame.
            // Simulate this by rendering the poly every n:th frame.
            run_what = (Ram.is_nmi_thread_active != 0 && IncrementCrystalCountdown(Ram.kRam_CrystalRotateCounter, Ram.virq_trigger) != 0) ? 3 : 1;
            EmuSyncMemoryRegion(Ram.kRam_CrystalRotateCounter, 1);
        }

        if (g_emu_runframe == null || Ram.enhanced_features0 != 0 || (Env.dialogue_flags != 0 && !g_emu_compares_text))
        {
            // can't compare against real impl when running with extra features.
            RunFrameInternal((ushort)inputs, run_what);
        }
        else
        {
            g_emu_runframe((ushort)inputs, run_what);
        }

        Audio.ZeldaPushApuState();

        return is_replay;
    }

    public static void RenderAudio(short[] buffer, int frames, int channels)
    {
        Audio.RenderAudio(buffer, frames, channels);
    }

    public static void HdmaSetup(uint addr6, uint addr7, byte transferUnit, byte reg6, byte reg7, byte indirectBank)
    {
        var dma = Env.dma;
        if (addr6 != 0)
        {
            dma.WriteReg(SnesRegs.DMAP6, transferUnit);
            dma.WriteReg(SnesRegs.BBAD6, reg6);
            dma.WriteReg(SnesRegs.A1T6L, (byte)addr6);
            dma.WriteReg(SnesRegs.A1T6H, (byte)(addr6 >> 8));
            dma.WriteReg(SnesRegs.A1B6, (byte)(addr6 >> 16));
            dma.WriteReg(SnesRegs.DAS60, indirectBank);
        }
        dma.WriteReg(SnesRegs.DMAP7, transferUnit);
        dma.WriteReg(SnesRegs.BBAD7, reg7);
        dma.WriteReg(SnesRegs.A1T7L, (byte)addr7);
        dma.WriteReg(SnesRegs.A1T7H, (byte)(addr7 >> 8));
        dma.WriteReg(SnesRegs.A1B7, (byte)(addr7 >> 16));
        dma.WriteReg(SnesRegs.DAS70, indirectBank);
    }

    private static readonly string[] kReferenceSaves = {
        "Chapter 1 - Zelda's Rescue.sav",
        "Chapter 2 - After Eastern Palace.sav",
        "Chapter 3 - After Desert Palace.sav",
        "Chapter 4 - After Tower of Hera.sav",
        "Chapter 5 - After Hyrule Castle Tower.sav",
        "Chapter 6 - After Dark Palace.sav",
        "Chapter 7 - After Swamp Palace.sav",
        "Chapter 8 - After Skull Woods.sav",
        "Chapter 9 - After Gargoyle's Domain.sav",
        "Chapter 10 - After Ice Palace.sav",
        "Chapter 11 - After Misery Mire.sav",
        "Chapter 12 - After Turtle Rock.sav",
        "Chapter 13 - After Ganon's Tower.sav",
    };

    // Host: "saves/" is the profile's (GameFolders; the game's own folder by default; the C uses the current directory),
    // the reference saves the game's own.
    public static void SaveLoadSlot(int cmd, int which)
    {
        string name;
        if ((which & 256) != 0)
        {
            if (cmd == kSaveLoad_Save)
                return;
            name = Path.Combine(GameFolders.Game, "saves", "ref", kReferenceSaves[which - 256]);
        }
        else
        {
            name = SlotFile(which);
        }
        SaveLoadFile(cmd, name, which);
    }

    /// <summary>A save state's file (slots 0 to 9: F1 to F10; 10: the player's own shortcuts').</summary>
    public static string SlotFile(int which) => Path.Combine(GameFolders.Saves, $"save{which}.sav");

    /// <summary>Body of SaveLoadSlot once the file name is known (used directly by ZeldaDiff).</summary>
    public static void SaveLoadFile(int cmd, string name, int which = -1)
    {
        FileStream f = null;
        try
        {
            if (cmd != kSaveLoad_Save)
                f = File.Exists(name) ? File.OpenRead(name) : null;
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(name));
                f = File.Create(name);
            }
        }
        catch (IOException) { f = null; }
        if (f != null)
        {
            Console.Write($"*** {(cmd == kSaveLoad_Save ? "Saving" : cmd == kSaveLoad_Load ? "Loading" : "Replaying")} slot {which}\n");

            if (cmd != kSaveLoad_Save)
            {
                StateRecorder_Load(state_recorder, f, cmd == kSaveLoad_Replay);
                GameHost.Events.OnStateLoaded(name);   // port: the mods' part of the state
                PaletteFade.KeepWanted();   // port
                Partners.AfterFileState();   // port: several players
                if (GameHost.PortAdditions)
                    LinkColors.AfterStateLoad();   // port: the colors chosen for Link now
            }
            else
            {
                StateRecorder_Save(state_recorder, f);
                GameHost.Events.OnStateSaved(name);   // port: the mods' part of the state
            }

            f.Close();
        }
    }

    public class StateRecoderMultiPatch
    {
        public uint count;
        public uint addr;
        public byte[] vals = new byte[256];
    }

    public static void StateRecoderMultiPatch_Init(StateRecoderMultiPatch mp)
    {
        mp.count = mp.addr = 0;
    }

    public static void StateRecoderMultiPatch_Commit(StateRecoderMultiPatch mp)
    {
        if (mp.count != 0)
            StateRecorder_RecordPatchByte(state_recorder, mp.addr, mp.vals, 0, (int)mp.count);
    }

    public static void StateRecoderMultiPatch_Patch(StateRecoderMultiPatch mp, uint addr, byte value)
    {
        if (mp.count >= 256 || addr != mp.addr + mp.count)
        {
            StateRecoderMultiPatch_Commit(mp);
            mp.addr = addr;
            mp.count = 0;
        }
        mp.vals[mp.count++] = value;
        g_ram[addr] = value;
        EmuSyncMemoryRegion((int)addr, 1);
    }

    public static void PatchCommand(char c)
    {
        StateRecoderMultiPatch mp = new StateRecoderMultiPatch();

        StateRecoderMultiPatch_Init(mp);
        if (c == 'w')
        {
            StateRecoderMultiPatch_Patch(mp, 0xf372, 80);  // health filler
            StateRecoderMultiPatch_Patch(mp, 0xf373, 80);  // magic filler
            //    b.Patch(0x1FE01, 25);
        }
        else if (c == 'W')
        {
            StateRecoderMultiPatch_Patch(mp, 0xf375, 10);  // link_bomb_filler
            StateRecoderMultiPatch_Patch(mp, 0xf376, 10);  // link_arrow_filler
            ushort rupees = (ushort)(Ram.link_rupees_goal + 100);
            StateRecoderMultiPatch_Patch(mp, 0xf360, (byte)rupees);  // link_rupees_goal
            StateRecoderMultiPatch_Patch(mp, 0xf361, (byte)(rupees >> 8));  // link_rupees_goal
        }
        else if (c == 'k')
        {
            StateRecorder_ClearKeyLog(state_recorder);
        }
        else if (c == 'o')
        {
            StateRecoderMultiPatch_Patch(mp, 0xf36f, 1);
        }
        else if (c == 'l')
        {
            StateRecorder_StopReplay(state_recorder);
        }
        else if (c == 'E')
        {
            StateRecoderMultiPatch_Patch(mp, 0x37f, (byte)(g_ram[0x37f] ^ 1));
        }
        StateRecoderMultiPatch_Commit(mp);
    }

    public static void ZeldaReadSram()
    {
        string path = Path.Combine(GameFolders.Saves, "sram.dat");
        if (File.Exists(path))
        {
            using (var f = File.OpenRead(path))
            {
                if (f.ReadAtLeast(Env.sram.AsSpan(0, 8192), 8192, false) != 8192)
                    Console.Error.Write("Error reading saves/sram.dat\n");
            }
            Array.Copy(Env.sram, s_sramOnDisk, 8192);
            EmuSynchronizeWholeState();
        }
    }

    // Port: what saves/sram.dat holds as far as this game knows (read or written by it).
    private static readonly byte[] s_sramOnDisk = new byte[8192];

    /// <summary>
    /// Port: the save memory has changes not written to saves/sram.dat yet. Every save of the game writes at once, so
    /// leaving the game writes only then (never over a newer file another copy of the game saved meanwhile).
    /// </summary>
    public static bool SramChanged => !ForeignGame && !Env.sram.AsSpan(0, 8192).SequenceEqual(s_sramOnDisk);

    /// <summary>
    /// Port: the game played now is not the player's own (a replay, another player's moment put here): its saves are
    /// not written to the player's files (sram.dat, the autosave, the mods' and the game files' data). Back to the
    /// title it ends (<see cref="EndForeignGame"/>): the save memory is the player's again, as on the disk.
    /// </summary>
    public static bool ForeignGame { get; private set; }

    /// <summary>Port: the game in memory is put from elsewhere (a replay's start, another player's moment).</summary>
    public static void BeginForeignGame() => ForeignGame = true;

    /// <summary>Port: back to the player's own game: the save memory as saves/sram.dat holds it.</summary>
    public static void EndForeignGame()
    {
        if (!ForeignGame)
            return;
        ForeignGame = false;
        Array.Copy(s_sramOnDisk, Env.sram, 8192);
        EmuSynchronizeWholeState();
    }

    public static void ZeldaWriteSram()
    {
        if (ForeignGame)
            return;   // port: not the player's own game
        string basePath = GameFolders.Saves;
        string path = Path.Combine(basePath, "sram.dat");
        string backup = Path.Combine(basePath, "sram.bak");
        Directory.CreateDirectory(basePath);  // main.c: mkdir("saves") at startup
        try { File.Move(path, backup); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        try
        {
            using var f = File.Create(path);
            f.Write(Env.sram, 0, 8192);
            Array.Copy(Env.sram, s_sramOnDisk, 8192);
        }
        catch (Exception)
        {
            Console.Error.Write("Unable to write saves/sram.dat\n");
        }
    }

    // Cached byte[] conversions of zoom tables for HDMA use
    private static byte[] _kMapMode_Zooms1_bytes;
    private static byte[] _kMapMode_Zooms2_bytes;

    private static byte[] GetZooms1Bytes()
    {
        if (_kMapMode_Zooms1_bytes == null)
        {
            _kMapMode_Zooms1_bytes = new byte[kMapMode_Zooms1.Length * 2];
            for (int i = 0; i < kMapMode_Zooms1.Length; i++)
            {
                _kMapMode_Zooms1_bytes[i * 2] = (byte)kMapMode_Zooms1[i];
                _kMapMode_Zooms1_bytes[i * 2 + 1] = (byte)(kMapMode_Zooms1[i] >> 8);
            }
        }
        return _kMapMode_Zooms1_bytes;
    }

    private static byte[] GetZooms2Bytes()
    {
        if (_kMapMode_Zooms2_bytes == null)
        {
            _kMapMode_Zooms2_bytes = new byte[kMapMode_Zooms2.Length * 2];
            for (int i = 0; i < kMapMode_Zooms2.Length; i++)
            {
                _kMapMode_Zooms2_bytes[i * 2] = (byte)kMapMode_Zooms2[i];
                _kMapMode_Zooms2_bytes[i * 2 + 1] = (byte)(kMapMode_Zooms2[i] >> 8);
            }
        }
        return _kMapMode_Zooms2_bytes;
    }

    // const uint8 * pointers are (array, offset) pairs.
    private class SimpleHdma
    {
        public byte[] table; public int table_off;
        public byte[] indir_ptr; public int indir_off;
        public byte rep_count;
        public byte mode;
        public byte ppu_addr;
        public byte indir_bank;
    }

    private static byte[] SimpleHdma_GetPtr(uint p, out int off)
    {
        off = 0;
        switch (p)
        {
            case 0xCFA87: return kAttractDmaTable0;
            case 0xCFA94: return kAttractDmaTable1;
            case 0xebd53: return kHdmaTableForEnding;
            case 0x0F2FB: return kSpotlightIndirectHdma;
            case 0xabdcf: return kMapModeHdma0;             // mode7
            case 0xabdd6: return kMapModeHdma1;             // mode7
            case 0xABDDD: return kAttractIndirectHdmaTab;   // mode7
            case 0x2c80c: return kHdmaTableForPrayingScene;

            case 0x1b00: off = 0x1DBA0; return g_ram;          // hdma_table_dynamic
            case 0x1be0: off = 0x1DBA0 + 0xe0; return g_ram;
            case 0x1bf0: off = 0x1DBA0 + 0xf0; return g_ram;
            case 0xadd27: return GetZooms1Bytes();
            case 0xade07: off = 0xe0; return GetZooms1Bytes();
            case 0xadee7: return GetZooms2Bytes();
            case 0xadfc7: off = 0xe0; return GetZooms2Bytes();
            case 0x600: off = 0x600; return g_ram;
            case 0x602: off = 0x602; return g_ram;
            case 0x604: off = 0x604; return g_ram;
            case 0x606: off = 0x606; return g_ram;
            case 0xe2: off = 0xe2; return g_ram;
            default:
                System.Diagnostics.Debug.Assert(false);
                return null;
        }
    }

    private static void SimpleHdma_Init(SimpleHdma c, DmaChannel dc)
    {
        if (!dc.HdmaActive)
        {
            c.table = null;
            return;
        }
        c.table = SimpleHdma_GetPtr(dc.AAdr | (uint)(dc.ABank << 16), out c.table_off);
        c.rep_count = 0;
        c.mode = (byte)(dc.Mode | (dc.Indirect ? 1 : 0) << 6);
        c.ppu_addr = dc.BAdr;
        c.indir_bank = dc.IndBank;
    }

    private static void SimpleHdma_DoLine(SimpleHdma c)
    {
        if (c.table == null)
            return;
        bool do_transfer = false;
        if ((c.rep_count & 0x7f) == 0)
        {
            c.rep_count = c.table[c.table_off++];
            if (c.rep_count == 0)
            {
                c.table = null;
                return;
            }
            if ((c.mode & 0x40) != 0)
            {
                c.indir_ptr = SimpleHdma_GetPtr((uint)(c.indir_bank << 16 | c.table[c.table_off] | c.table[c.table_off + 1] * 256), out c.indir_off);
                c.table_off += 2;
            }
            do_transfer = true;
        }
        if (do_transfer || (c.rep_count & 0x80) != 0)
        {
            for (int j = 0, j_end = transferLength[c.mode & 7]; j < j_end; j++)
            {
                byte v = (c.mode & 0x40) != 0 ? c.indir_ptr[c.indir_off++] : c.table[c.table_off++];
                PpuWrite(0x2100 + c.ppu_addr + bAdrOffsets[c.mode & 7][j], v);
            }
        }
        c.rep_count--;
    }
}
public class ZeldaEnv
{
    public Dma dma;
    public Ppu ppu;
    public byte[] ram;
    public byte[] sram;
    public ushort[] vram;
    public SpcPlayer player;
    public byte[] dialogueData;
    public int dialogueDataOffset;
    public int dialogueDataSize;
    public byte[] dialogueFontData;
    public int dialogueFontDataOffset;
    public int dialogueFontDataSize;
    public byte dialogueFlags;

    // Snake_case accessors used by Messaging.cs
    public MemBlk dialogue_blk => new MemBlk(dialogueData, dialogueDataOffset, dialogueDataSize);
    public MemBlk dialogue_font_blk => new MemBlk(dialogueFontData, dialogueFontDataOffset, dialogueFontDataSize);
    public byte dialogue_flags => dialogueFlags;
}

