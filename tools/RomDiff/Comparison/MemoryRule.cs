using System;
using System.Collections.Generic;
using System.Linq;

namespace RomDiff.Comparison;

/// <summary>
/// Something of the memory the port keeps otherwise than the version's ROM, on purpose (the C's layout kept so that
/// the USA's code and the saves work the same). A rule turns the port's memory into the version's view of it; the
/// comparison and the synchronisation both go through that view.
/// </summary>
public abstract class MemoryRule(string why)
{
    /// <summary>Why the port keeps it otherwise (shown with the rules).</summary>
    public string Why { get; } = why;

    /// <summary>Writes into <paramref name="view"/> (a copy of the port's memory) what the version keeps there.</summary>
    public abstract void ToVersion(ReadOnlySpan<byte> port, Span<byte> view);

    /// <summary>Addresses that mean nothing in one of the two layouts: never compared.</summary>
    public virtual IEnumerable<int> Unrelated => [];

    /// <summary>Whether a byte that still differs in the view is one this rule cannot tell about at this moment (a
    /// range whose content the RAM does not say then): the version's value is then the port's as it is.</summary>
    public virtual bool Accepts(int address, ReadOnlySpan<byte> port, ReadOnlySpan<byte> version) => false;
}

/// <summary>What a range of RAM holds at a given moment, as a rule sees it.</summary>
public enum RangeHolds
{
    /// <summary>Something else: compared as it is.</summary>
    Other,
    /// <summary>Its values for sure: turned into the version's.</summary>
    Values,
    /// <summary>Either (a transition fills it, earlier contents stay): the port's value is right as it is or turned
    /// into the version's; copied into the emulator turned.</summary>
    EitherOne,
    /// <summary>Either, as <see cref="EitherOne"/>, but copied into the emulator as it is (it may hold other things).</summary>
    EitherOneCopiedAsItIs,
}

/// <summary>Bytes the port keeps at one address and the version at another; the port's place the version leaves
/// unused is zero in the view (what an erased file holds there).</summary>
public sealed class MovedBytes(int portAddress, int versionAddress, int count, string why) : MemoryRule(why)
{
    public override void ToVersion(ReadOnlySpan<byte> port, Span<byte> view)
    {
        foreach (int a in Unrelated)
            view[a] = 0;
        port.Slice(portAddress, count).CopyTo(view.Slice(versionAddress, count));
    }

    /// <summary>The port's place, where the version keeps something the port does not have.</summary>
    public override IEnumerable<int> Unrelated =>
        Enumerable.Range(portAddress, count).Where(a => a < versionAddress || a >= versionAddress + count);

    public override string ToString() => $"{portAddress:X5} (port) = {versionAddress:X5} (version), {count} bytes: {Why}";
}

/// <summary>A 16-bit value the port numbers its own way (the USA's numbers): turned into the version's.</summary>
public sealed class TranslatedWord(int address, Func<int, int> toVersion, string why) : MemoryRule(why)
{
    public override void ToVersion(ReadOnlySpan<byte> port, Span<byte> view)
    {
        int value = toVersion(port[address] | port[address + 1] << 8);
        view[address] = (byte)value;
        view[address + 1] = (byte)(value >> 8);
    }

    public override string ToString() => $"{address:X5}: {Why}";
}

/// <summary>
/// 16-bit values the port numbers its own way, in a range that holds them only at times (the overworld's 16x16 tile
/// numbers: the same RAM holds the font at the intro, the rooms' tile maps indoors, and a transition fills it):
/// <c>holds</c> tells, from the port's RAM, what the range holds then; <c>live</c>, when given, how many of its
/// words are in use (the others are left from before: values or not, in either numbering).
/// </summary>
public sealed class TranslatedWords(int address, int count, Func<int, int> toVersion, Func<ReadOnlySpan<byte>, RangeHolds> holds,
                                    string why, Func<ReadOnlySpan<byte>, int> live = null) : MemoryRule(why)
{
    public override void ToVersion(ReadOnlySpan<byte> port, Span<byte> view)
    {
        if (holds(port) is RangeHolds.Other or RangeHolds.EitherOneCopiedAsItIs)
            return;
        for (int a = address; a < address + count * 2; a += 2)
        {
            int value = toVersion(port[a] | port[a + 1] << 8);
            view[a] = (byte)value;
            view[a + 1] = (byte)(value >> 8);
        }
    }


    public override bool Accepts(int a, ReadOnlySpan<byte> port, ReadOnlySpan<byte> version)
    {
        if (a < address || a >= address + count * 2)
            return false;
        bool leftFromBefore = live != null && (a - address) / 2 >= live(port);
        if (!leftFromBefore && holds(port) is not (RangeHolds.EitherOne or RangeHolds.EitherOneCopiedAsItIs))
            return false;
        int word = a & ~1;
        int portValue = port[word] | port[word + 1] << 8, theirs = version[word] | version[word + 1] << 8;
        return theirs == portValue || theirs == toVersion(portValue);
    }

    public override string ToString() => $"{address:X5}-{address + count * 2 - 1:X5}: {Why}";
}

/// <summary>
/// A save file's checksum, made again over the version's layout (the port's is summed over the C's): the words of
/// the file summed with it make 0x5A5A. Only a file whose checksum is right in the port (a saved file, not an erased
/// one) gets one. Listed after the rules that move the file's bytes.
/// </summary>
public sealed class SaveChecksum(int file, int size, string why) : MemoryRule(why)
{
    private const int kRightSum = 0x5a5a;

    private static int Sum(ReadOnlySpan<byte> memory, int from, int to)
    {
        int sum = 0;
        for (int a = from; a < to; a += 2)
            sum += memory[a] | memory[a + 1] << 8;
        return sum & 0xffff;
    }

    public override void ToVersion(ReadOnlySpan<byte> port, Span<byte> view)
    {
        if (Sum(port, file, file + size) != kRightSum)
            return;
        int checksum = file + size - 2;
        int sum = Sum(view, file, checksum);
        int value = (kRightSum - sum) & 0xffff;
        view[checksum] = (byte)value;
        view[checksum + 1] = (byte)(value >> 8);
    }

    public override string ToString() => $"{file + size - 2:X5}: {Why}";
}

/// <summary>Bytes never compared: what one side leaves there means nothing to the other.</summary>
public class IgnoredBytes(int address, int count, string why) : MemoryRule(why)
{
    public override void ToVersion(ReadOnlySpan<byte> port, Span<byte> view) { }

    public override IEnumerable<int> Unrelated => Enumerable.Range(address, count);

    public override string ToString() => $"{address:X5}-{address + count - 1:X5}: {Why}";
}

/// <summary>
/// Scratch bytes the original code leaves values in where zelda3's C keeps them in local variables (the 3bpp to 4bpp
/// expansion's $BD and $BF-$CE...): never compared, and given to the port after each frame, so that code which reads
/// such a leftover (the item menu's hud_tmp1, $BD) sees the original's. The C - and so the port, by the project's
/// rule - does not keep those leftovers: a known difference of zelda3 from every ROM, the USA's too.
/// </summary>
public sealed class ScratchLeftovers(int address, int count, string why) : IgnoredBytes(address, count, why)
{
    public IEnumerable<int> Addresses => Unrelated;
}

/// <summary>
/// VRAM addresses of the text layer (BG3) a version keeps elsewhere in VRAM (RomLayout.TextLayerMove: the France one at
/// $7800, the port at the USA's $6000), in the stripes of an upload buffer (big-endian address, length, data, up to the
/// end mark) and in words that hold such an address. Past the end mark a buffer still holds older stripes (a shorter
/// upload written over the start of a longer one): there a word the version holds as the port's moved address is
/// accepted.
/// </summary>
public sealed class TextLayerAddresses(int portLayer, int versionLayer, int size, int[] stripeBuffers, int[] words, string why)
    : MemoryRule(why)
{
    private int Moved(int vramAddress) =>
        vramAddress >= portLayer && vramAddress < portLayer + size ? vramAddress - portLayer + versionLayer : vramAddress;

    public override void ToVersion(ReadOnlySpan<byte> port, Span<byte> view)
    {
        foreach (int word in words)
        {
            int value = Moved(port[word] | port[word + 1] << 8);
            view[word] = (byte)value;
            view[word + 1] = (byte)(value >> 8);
        }
        foreach (int buffer in stripeBuffers)
            for (int p = buffer, end = buffer + 0x800; p + 4 <= end && (port[p] & 0x80) == 0;)
            {
                int value = Moved(port[p] << 8 | port[p + 1]);
                view[p] = (byte)(value >> 8);
                view[p + 1] = (byte)value;
                bool repeat = (port[p + 2] & 0x40) != 0;
                int length = ((port[p + 2] << 8 | port[p + 3]) & 0x3fff) + 1;
                p += 4 + (repeat ? 2 : length);
            }
    }

    // an older stripe's address left past the end mark: the high byte of a big-endian word that the version holds moved
    public override bool Accepts(int address, ReadOnlySpan<byte> port, ReadOnlySpan<byte> version)
    {
        foreach (int buffer in stripeBuffers)
            if (address >= buffer && address + 1 < buffer + 0x800)
            {
                int word = port[address] << 8 | port[address + 1], moved = Moved(word);
                // (or a word the chain reads as a header that is now another buffer's data, the same in both)
                return moved != word && version[address + 1] == port[address + 1]
                       && (version[address] == (byte)(moved >> 8) || version[address] == port[address]);
            }
        return false;
    }

    public override string ToString() => $"VRAM {portLayer:X4} (port) = {versionLayer:X4} (version): {Why}";
}
