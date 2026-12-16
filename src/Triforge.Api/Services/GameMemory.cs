using System;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// The game's RAM, read and written directly: its 128 KB of WRAM and 8 KB of SRAM, by address or by the names of
/// the C's variables (variables.h: <c>Game.Memory.link_x_coord</c>, <c>Game.Memory.Get_sprite_state(k)</c>,
/// <c>Game.Memory.sprite_x_lo[k]</c>). What is written here is what the game reads on its next frame.
/// </summary>
public sealed partial class GameMemory
{
    /// <summary>The one GameMemory (<c>Game</c> gives it).</summary>
    internal static readonly GameMemory Instance = new();

    private GameMemory() { }

    /// <summary>The WRAM, 0x20000 bytes (the game's g_ram).</summary>
    public byte[] g_ram => Ram.g_ram;

    /// <summary>The SRAM, 0x2000 bytes (the game files).</summary>
    public byte[] sram => Ram.sram;

    /// <summary>The byte at a WRAM address.</summary>
    public byte Byte(int address) => Ram.g_ram[address];
    /// <summary>Writes a byte at a WRAM address.</summary>
    public void SetByte(int address, byte value) => Ram.g_ram[address] = value;

    /// <summary>The 16-bit word at a WRAM address (low byte first).</summary>
    public ushort Word(int address) => BitConverter.ToUInt16(Ram.g_ram, address);
    /// <summary>Writes a 16-bit word at a WRAM address (low byte first).</summary>
    public void SetWord(int address, ushort value) => BitConverter.GetBytes(value).CopyTo(Ram.g_ram, address);
}

/// <summary>An array of the game's RAM (by slot, by index), read and written in place.</summary>
public sealed class MemoryArray<T>
{
    private readonly Func<int, T> _get;
    private readonly Action<int, T> _set;

    internal MemoryArray(Func<int, T> get, Action<int, T> set)
    {
        _get = get;
        _set = set;
    }

    /// <summary>A value of the array.</summary>
    public T this[int index]
    {
        get => _get(index);
        set => _set(index, value);
    }
}

/// <summary>A room's bounds as the game keeps them (room_bounds_x / y): two pairs of edges.</summary>
/// <param name="a0">The room's left bound (the game's a0).</param>
/// <param name="b0">Its right bound.</param>
/// <param name="a1">Its top bound.</param>
/// <param name="b1">Its bottom bound.</param>
public readonly record struct MemoryBounds(ushort a0, ushort b0, ushort a1, ushort b1)
{
    internal static MemoryBounds Of(RoomBounds b) => new(b.a0, b.b0, b.a1, b.b1);
}
