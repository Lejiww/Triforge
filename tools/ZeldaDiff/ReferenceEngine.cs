using System;
using System.Runtime.InteropServices;

namespace ZeldaDiff;

/// <summary>
/// P/Invoke wrapper around zelda3ref.dll (the zelda3 C reference engine, see native/zref_api.c).
/// The DLL holds global state, so there is exactly one reference engine per process.
/// </summary>
internal static unsafe class ReferenceEngine
{
    private const string Dll = "zelda3ref";

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    private static extern int zref_init([MarshalAs(UnmanagedType.LPStr)] string assetsPath);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr zref_last_error();

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    private static extern int zref_run_frame(int inputState);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    private static extern int zref_frame_counter();

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    private static extern void zref_watch(int addr, int fromFrame);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    private static extern void zref_load_ref_save([MarshalAs(UnmanagedType.LPStr)] string refRoot, int cmd, int chapter);

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    private static extern byte* zref_ram();

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    private static extern ushort* zref_vram();

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    private static extern ushort* zref_cgram();

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    private static extern ushort* zref_oam();

    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    private static extern void zref_draw_frame(byte* pixels, int pitch, int renderFlags);

    public const int RamSize = 0x20000;

    /// <summary>Renders the reference's current frame (256x224, BGRX) and saves it as a 24-bit BMP.</summary>
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    private static extern void zref_set_widescreen(int extra);
    public static void SetWidescreen(int extra) => zref_set_widescreen(extra);

    /// <summary>extra = visible extra columns on each side (0 = 4:3), h = 224 or 240.</summary>
    public static void SaveScreenshot(string path, int extra = 0, int h = 224, int renderFlags = 0)
    {
        // The PPU renders into a kPpuXPixels-wide buffer (extra 96 px each side); keep the centre 256 + 2*extra.
        const int bw = 448;
        extra = Math.Min(extra, 96);   // the C engine stops at 96 (2:1); the port goes wider
        int ox = extra != 0 ? 0 : 96, w = 256 + 2 * extra;   // widescreen: extraLeftRight == extra, row starts at 0
        var full = new byte[bw * h * 4];
        fixed (byte* p = full) zref_draw_frame(p, bw * 4, renderFlags);
        var buf = new byte[w * h * 4];
        for (int yy = 0; yy < h; yy++)
            System.Array.Copy(full, (yy * bw + ox) * 4, buf, yy * w * 4, w * 4);
        using var f = new System.IO.BinaryWriter(System.IO.File.Create(path));
        int row = w * 3, size = 54 + row * h;
        f.Write((byte)'B'); f.Write((byte)'M'); f.Write(size); f.Write(0); f.Write(54);
        f.Write(40); f.Write(w); f.Write(h); f.Write((short)1); f.Write((short)24); f.Write(0); f.Write(row * h); f.Write(2835); f.Write(2835); f.Write(0); f.Write(0);
        for (int y = h - 1; y >= 0; y--)
            for (int x = 0; x < w; x++)
            {
                int o = (y * w + x) * 4;
                f.Write(buf[o]); f.Write(buf[o + 1]); f.Write(buf[o + 2]);
            }
    }

    public static void Init(string assetsPath)
    {
        if (zref_init(assetsPath) != 0)
            throw new InvalidOperationException("zelda3ref init failed: " + Marshal.PtrToStringAnsi(zref_last_error()));
    }

    /// <summary>Runs one frame; returns true while a replay feeds the inputs.</summary>
    public static bool RunFrame(int input) => zref_run_frame(input) != 0;

    /// <summary>Hardware write watchpoint on reference WRAM[addr]: each write from game frame
    /// <paramref name="fromFrame"/> on prints the writing C function and its callers.</summary>
    public static int FrameCounter => zref_frame_counter();

    public static void Watch(int addr, int fromFrame) => zref_watch(addr, fromFrame);

    /// <summary>Loads reference save <paramref name="chapter"/> (0-based) with SaveLoadSlot (1 = load, 2 = replay).</summary>
    public static void LoadRefSave(string refRoot, int cmd, int chapter) => zref_load_ref_save(refRoot, cmd, chapter);
    [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
    private static extern void zref_load_slot([MarshalAs(UnmanagedType.LPStr)] string dir, int slot);
    public static void LoadSlot(string dir, int slot) => zref_load_slot(dir, slot);

    public static Span<byte> Ram => new Span<byte>(zref_ram(), RamSize);
    public static Span<ushort> Vram => new Span<ushort>(zref_vram(), 0x8000);
    public static Span<ushort> Cgram => new Span<ushort>(zref_cgram(), 0x100);
    public static Span<ushort> Oam => new Span<ushort>(zref_oam(), 0x110);
}
