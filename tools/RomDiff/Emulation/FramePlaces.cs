namespace RomDiff.Emulation;

/// <summary>
/// Where the parts of a frame start and end in a version's code (SNES addresses): the emulator runs the polyhedral
/// thread, the main loop and the NMI each up to one of them, as zelda3's RunEmulatedSnesFrame does.
/// </summary>
public sealed record FramePlaces(int MainLoopWait, int NmiBody, int NmiReturn, int IrqThreadReturn, int PolyhedralThread)
{
    /// <summary>The USA's (Japan 1.0 has its bank 00 there too).</summary>
    public static readonly FramePlaces Usa = new(
        MainLoopWait: 0x008034,       // MainGameLoop: LDA $12 : BEQ (waiting for the NMI)
        NmiBody: 0x0080D9,            // NMI, after its register saves (LDA RDNMI)
        NmiReturn: 0x008225,          // the NMI's REP #$30 before its pulls and RTI
        IrqThreadReturn: 0x0082D2,    // the IRQ's PLB after switching to the polyhedral thread's stack
        PolyhedralThread: 0x09F81D);  // Polyhedral_RunThread
}
