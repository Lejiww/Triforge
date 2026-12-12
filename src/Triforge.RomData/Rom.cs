using System;
using System.IO;
using System.Security.Cryptography;

namespace Triforge.RomData;

/// <summary>
/// A ROM of the game as the asset tool reads it (util.py, LoadedRom): a copier's 512-byte header taken away, known by
/// its SHA-1 (<see cref="RomVersions"/>), read at the SNES's own addresses (LoROM: bank &amp; 0x7f, 32 KB a bank).
/// </summary>
public sealed class Rom
{
    private readonly byte[] _rom;

    /// <summary>The ROM's SHA-1, upper-case hexadecimal (of the ROM without a copier's header).</summary>
    public string Sha1 { get; }

    /// <summary>Which version of the game it is; null when it is none the tool knows.</summary>
    public RomVersion Version { get; }

    /// <summary>The ROM's size, without a copier's header.</summary>
    public int Length => _rom.Length;

    public Rom(byte[] file)
    {
        byte[] rom = file;
        // Remove the SMC header?
        if ((rom.Length & 0xfffff) == 0x200)
            rom = rom.AsSpan(0x200).ToArray();
        string hash = Convert.ToHexString(SHA1.HashData(rom));
        RomVersion version = RomVersions.Find(hash);
        // Workaround for swedish rom with broken size
        if (version?.Language == "sv" && rom.Length == 0x10083b)
            rom = rom.AsSpan(0x200).ToArray();
        _rom = rom;
        Sha1 = hash;
        Version = version;
    }

    public static Rom Load(string path) => new(File.ReadAllBytes(path));

    public byte GetByte(int ea)
    {
        if ((ea & 0x8000) == 0)
            throw new InvalidDataException($"Not a ROM address: 0x{ea:x}");
        int i = ((ea >> 16) & 0x7f) * 0x8000 + (ea & 0x7fff);
        if ((uint)i >= (uint)_rom.Length)
            throw new InvalidDataException($"Address 0x{ea:x} is past the end of the ROM.");
        return _rom[i];
    }

    public int GetWord(int ea) => GetByte(ea) + GetByte(ea + 1) * 256;

    public int Get24(int ea) => GetByte(ea) + GetByte(ea + 1) * 256 + GetByte(ea + 2) * 65536;

    public int GetInt8(int ea) => (sbyte)GetByte(ea);

    public int GetInt16(int ea) => (short)GetWord(ea);

    /// <summary>n bytes from addr, skipping the lower half of each bank.</summary>
    public byte[] GetBytes(int addr, int n)
    {
        var r = new byte[n];
        for (int i = 0; i < n; i++)
        {
            r[i] = GetByte(addr);
            addr += 1;
            if ((addr & 0x8000) == 0)
                addr += 0x8000;
        }
        return r;
    }

    /// <summary>n words from addr, skipping the lower half of each bank.</summary>
    public int[] GetWords(int addr, int n)
    {
        var r = new int[n];
        for (int i = 0; i < n; i++)
        {
            r[i] = GetWord(addr);
            addr += 2;
            if ((addr & 0x8000) == 0)
                addr += 0x8000;
        }
        return r;
    }
}
