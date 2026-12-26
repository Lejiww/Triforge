using System;

namespace Triforge.Host;

/// <summary>The C's names of the game's RAM, by address: what a byte that changed is, for a person who reads the code.</summary>
internal static partial class MemoryNames
{
    private static readonly short[] s_of;   // each address: its line of kNames, -1: no name

    static MemoryNames() => s_of = Fill();   // (here: kNames, in the other file, is made before)

    private static short[] Fill()
    {
        var of = new short[0x20000];
        Array.Fill(of, (short)-1);
        // the tables first (one goes on until the next name, 0x800 bytes at most), then the values over them
        for (int i = 0; i < kNames.Length; i++)
            if (kNames[i].Table)
            {
                int end = Math.Min(i + 1 < kNames.Length ? kNames[i + 1].At : of.Length, kNames[i].At + 0x800);
                Array.Fill(of, (short)i, kNames[i].At, Math.Min(end, of.Length) - kNames[i].At);
            }
        for (int i = 0; i < kNames.Length; i++)
            if (!kNames[i].Table)
                Array.Fill(of, (short)i, kNames[i].At, kNames[i].Size);
        return of;
    }

    /// <summary>The value that byte is in: its first address, its bytes (1 or 2), its name ("sprite_state[3]"; "0x0123" without one).</summary>
    public static (int At, int Size, string Name) Of(int address)
    {
        int i = s_of[address];
        if (i < 0)
            return (address, 1, $"0x{address:X4}");
        var (at, size, table, name) = kNames[i];
        int n = (address - at) / size;
        return (at + n * size, size, table ? $"{name}[{n}]" : name);
    }
}
