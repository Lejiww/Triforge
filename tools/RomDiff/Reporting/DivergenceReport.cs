using System;
using System.Collections.Generic;
using System.Linq;
using RomDiff.Session;
using ZeldaDiff;

namespace RomDiff.Reporting;

/// <summary>What differs after a frame, with the game's state on both sides and the reference's variable names.</summary>
internal sealed class DivergenceReport(RamSymbols symbols, int maxBytes)
{
    public void Print(string memory, int frame, int buttons, ReadOnlySpan<byte> rom, ReadOnlySpan<byte> port, List<int> differences)
    {
        Console.WriteLine();
        Console.WriteLine($"=== {memory} DIVERGENCE at frame {frame} (input {InputSources.Names(buttons)}): {differences.Count} byte(s) ===");
        if (memory == "WRAM")
        {
            Console.WriteLine($"    rom : {State(rom)}");
            Console.WriteLine($"    port: {State(port)}");
            Console.WriteLine($"    rom  sprites: {Objects(rom, 0xDD0, 0xE20, 16)}   ancillae: {Objects(rom, 0xC4A, 0xC4A, 10)}");
            Console.WriteLine($"    port sprites: {Objects(port, 0xDD0, 0xE20, 16)}   ancillae: {Objects(port, 0xC4A, 0xC4A, 10)}");
        }
        Console.WriteLine("    addr    variable                          rom  port   (words: rom port)");
        foreach (int a in differences.Take(maxBytes))
        {
            int w = a & ~1;
            Console.WriteLine($"    {a:X5}   {(memory == "WRAM" ? symbols.Describe(a) : ""),-32}  {rom[a]:X2}   {port[a]:X2}" +
                              $"     {rom[w] | rom[w + 1] << 8:X4} {port[w] | port[w + 1] << 8:X4}");
        }
        if (differences.Count > maxBytes)
            Console.WriteLine($"    ... {differences.Count - maxBytes} more");
    }

    public static string State(ReadOnlySpan<byte> ram) =>
        $"module={ram[0x10]:X2} sub={ram[0x11]:X2} subsub={ram[0xB0]:X2} room={ram[0xA0] | ram[0xA1] << 8:X3} " +
        $"ow={ram[0x8A]:X2} link=({ram[0x22] | ram[0x23] << 8},{ram[0x20] | ram[0x21] << 8})";

    /// <summary>"slot:type(state)" for each slot in use.</summary>
    private static string Objects(ReadOnlySpan<byte> ram, int stateAddr, int typeAddr, int n)
    {
        var parts = new List<string>();
        for (int i = 0; i < n; i++)
            if (ram[stateAddr + i] != 0)
                parts.Add(stateAddr == typeAddr ? $"{i}:{ram[typeAddr + i]:X2}" : $"{i}:{ram[typeAddr + i]:X2}({ram[stateAddr + i]:X})");
        return parts.Count == 0 ? "-" : string.Join(" ", parts);
    }
}
