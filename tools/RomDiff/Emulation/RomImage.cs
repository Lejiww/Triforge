using System;
using System.IO;

namespace RomDiff.Emulation;

/// <summary>
/// An original ROM's bytes (LoROM, no copier header), addressed as the SNES does (BB:AAAA, the banks from 00), to be
/// patched before the emulator runs it. Every write that replaces known code checks what it replaces first: a ROM
/// that is not the one the version describes is refused instead of being run wrongly.
/// </summary>
public sealed class RomImage
{
    private const int kCopierHeader = 0x200;
    private const byte kFreeByte = 0xff;
    private const byte kBrk = 0x00;

    private readonly byte[] _bytes;

    public RomImage(byte[] file)
    {
        int skip = (file.Length & 0xfffff) == kCopierHeader ? kCopierHeader : 0;
        _bytes = file.AsSpan(skip).ToArray();
    }

    public static RomImage Load(string path) => new(File.ReadAllBytes(path));

    public ReadOnlySpan<byte> Bytes => _bytes;

    /// <summary>The file offset of a SNES address (LoROM: 32 KB a bank, the upper half of each bank).</summary>
    public static int Offset(int address) => ((address >> 16) & 0x7f) * 0x8000 + (address & 0x7fff);

    public byte this[int address]
    {
        get => _bytes[Offset(address)];
        set => _bytes[Offset(address)] = value;
    }

    public ushort Word(int address) => (ushort)(this[address] | this[address + 1] << 8);

    /// <summary>Replaces a byte, after checking it is the one expected.</summary>
    public void ReplaceByte(int address, byte expected, byte value)
    {
        Expect(address, this[address] == expected, $"byte {expected:X2}");
        this[address] = value;
    }

    /// <summary>Replaces a 16-bit word (an instruction's operand), after checking it is the one expected.</summary>
    public void ReplaceWord(int address, ushort expected, ushort value)
    {
        Expect(address, Word(address) == expected, $"word {expected:X4}");
        this[address] = (byte)value;
        this[address + 1] = (byte)(value >> 8);
    }

    /// <summary>Writes bytes over code (their place found by its surrounding bytes in both ROMs).</summary>
    public void Write(int address, params byte[] values)
    {
        for (int i = 0; i < values.Length; i++)
            this[address + i] = values[i];
    }

    /// <summary>Puts code where the ROM has unused space (0xFF), after checking it is unused.</summary>
    public void WriteInFreeSpace(int address, params byte[] code)
    {
        for (int i = 0; i < code.Length; i++)
            Expect(address + i, this[address + i] == kFreeByte, "unused space (FF)");
        Write(address, code);
    }

    /// <summary>A BRK in place of an instruction: the emulator's hook runs it (snes/cpu.c, its USA address).</summary>
    public void Breakpoint(int address) => this[address] = kBrk;

    /// <summary>Moves bytes inside the ROM (zelda3's memmove fixes), the regions possibly overlapping.</summary>
    public void Move(int from, int to, int count) =>
        _bytes.AsSpan(Offset(from), count).CopyTo(_bytes.AsSpan(Offset(to), count));

    private static void Expect(int address, bool ok, string what)
    {
        if (!ok)
            throw new InvalidDataException($"The ROM has not the {what} expected at {address:X6}: it is not the version described.");
    }
}
