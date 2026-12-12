using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace RomDiff.Emulation;

/// <summary>
/// The original game: romref.dll (zelda3's SNES emulator, native/) running a patched ROM, one frame at a time, with
/// the same parts of a frame as the port (polyhedral thread, main loop, NMI). Its WRAM is a managed array the
/// emulator writes in place, so the comparison and the synchronisation read and write it directly.
/// </summary>
public sealed unsafe class RomReference
{
    private const string Dll = "romref.dll";
    public const int RamSize = 0x20000;

    [DllImport(Dll)] private static extern int romref_init(byte* rom, int size, byte* ram);
    [DllImport(Dll)] private static extern void romref_set_hooks(uint* usa, uint* here, int n);
    [DllImport(Dll)] private static extern void romref_set_targets(uint* usa, uint* here, int n);
    [DllImport(Dll)] private static extern IntPtr romref_last_error();
    [DllImport(Dll)] private static extern void romref_set_frame_places(uint mainLoopWait, uint nmiBody, uint nmiReturn,
                                                                         uint irqThreadReturn, uint polyhedralThread);
    [DllImport(Dll)] private static extern void romref_run_frame(int input, int runWhat);
    [DllImport(Dll)] private static extern void romref_synced(int gameStarted);
    [DllImport(Dll, CharSet = CharSet.Ansi)] private static extern void romref_trace(string path);
    [DllImport(Dll)] private static extern void romref_watch(int wramAddress);
    [DllImport(Dll)] private static extern byte* romref_sram();
    [DllImport(Dll)] private static extern int romref_sram_size();
    [DllImport(Dll)] private static extern ushort* romref_vram();
    [DllImport(Dll)] private static extern ushort* romref_cgram();
    [DllImport(Dll)] private static extern ushort* romref_oam();

    private readonly GCHandle _ramHandle;

    /// <summary>The emulated game's 128 KB of WRAM.</summary>
    public byte[] Ram { get; } = new byte[RamSize];

    public RomReference(RomImage rom, FramePlaces frame, IReadOnlyList<AddressMove> hookSites, IReadOnlyList<AddressMove> hookTargets)
    {
        _ramHandle = GCHandle.Alloc(Ram, GCHandleType.Pinned);
        byte[] bytes = rom.Bytes.ToArray();
        fixed (byte* p = bytes)
            if (romref_init(p, bytes.Length, (byte*)_ramHandle.AddrOfPinnedObject()) != 0)
                throw new InvalidOperationException("romref: " + LastError);
        romref_set_frame_places((uint)frame.MainLoopWait, (uint)frame.NmiBody, (uint)frame.NmiReturn,
                                (uint)frame.IrqThreadReturn, (uint)frame.PolyhedralThread);
        SetTable(hookSites, romref_set_hooks);
        SetTable(hookTargets, romref_set_targets);
    }

    private delegate void TableSetter(uint* usa, uint* here, int n);

    private static void SetTable(IReadOnlyList<AddressMove> moves, TableSetter set)
    {
        uint[] usa = moves.Select(m => (uint)m.Usa).ToArray(), here = moves.Select(m => (uint)m.Here).ToArray();
        fixed (uint* u = usa, h = here)
            set(u, h, moves.Count);
    }

    public static string LastError => Marshal.PtrToStringAnsi(romref_last_error()) ?? "";

    /// <summary>One frame of the ROM's code with these buttons; run_what as the port's (ZeldaRtl.RunFrame).</summary>
    public void RunFrame(int input, int runWhat)
    {
        romref_run_frame(input, runWhat);
        if (LastError.Length != 0)
            throw new InvalidOperationException("romref: " + LastError);
    }

    /// <summary>Writes each instruction the ROM runs into that file from now on (null: no more).</summary>
    public void Trace(string path) => romref_trace(path);

    /// <summary>Prints each write of the ROM's code to this WRAM address, with the instruction's place (-1: none).</summary>
    public void Watch(int wramAddress) => romref_watch(wramAddress);

    /// <summary>Tells the emulator the port's state was copied in (power-on: its CPU starts from reset).</summary>
    public void Synced(bool gameStarted) => romref_synced(gameStarted ? 1 : 0);

    public Span<byte> Sram => new(romref_sram(), romref_sram_size());
    public Span<ushort> Vram => new(romref_vram(), 0x8000);
    public Span<ushort> Cgram => new(romref_cgram(), 0x100);
    public Span<ushort> Oam => new(romref_oam(), 0x110);
}
