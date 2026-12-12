using System.Collections.Generic;

namespace RomDiff.Comparison;

/// <summary>
/// How zelda3 itself compares its C with the ROM (src/zelda_cpu_infra.c: MakeSnapshot, VerifySnapshotsEq), for every
/// version: the HDMA table the C moved, and what it leaves out - scratch bytes and the stack, which the C and the
/// ROM's code leave differently without it changing the game, and buffers only the C keeps.
/// </summary>
public static class Zelda3MemoryRules
{
    public static readonly IReadOnlyList<MemoryRule> Ram =
    [
        new MovedBytes(0x1DBA0, 0x1B00, 224 * 2, "the HDMA table (224 lines; zelda3 moved it)"),
        new ScratchLeftovers(0x0000, 16, "scratch R0-R15"),
        new ScratchLeftovers(0x0072, 4, "scratch_0..3"),
        new IgnoredBytes(0x00A0, 1, "(zelda3 leaves it out)"),
        new ScratchLeftovers(0x00B7, 5, "scratch"),
        new ScratchLeftovers(0x00BD, 2, "scratch (hud_tmp1: the 3bpp expansion leaves its last byte there)"),
        new ScratchLeftovers(0x00C8, 6, "scratch"),
        new IgnoredBytes(0x0128, 1, "irq_flag"),
        new IgnoredBytes(0x0138, 0xC8, "the stack"),
        new IgnoredBytes(0x0463, 1, "which_staircase_index_padding"),
        new IgnoredBytes(0x0654, 1, "msu_volume (the C's only)"),
        new IgnoredBytes(0x0FA1, 1, "the random seed's scratch"),
        new IgnoredBytes(0x1CC0, 2, "leftovers in the HDMA table"),
        new IgnoredBytes(0x1F0A, 2, "the polyhedral thread's stack pointer"),
        new IgnoredBytes(0x1F0D, 0x32, "the polyhedral thread's stack"),
        new IgnoredBytes(0x1DB20, 128, "the MSU state (the C's only)"),
        new IgnoredBytes(0x1DD60, 32, "leftovers in the HDMA table"),
    ];
}
