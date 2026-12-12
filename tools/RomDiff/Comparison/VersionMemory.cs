using System;
using System.Collections.Generic;
using System.Linq;

namespace RomDiff.Comparison;

/// <summary>
/// One memory (WRAM or the save RAM) as the version keeps it: the port's bytes seen through the version's rules,
/// to copy into the emulator and to compare with it.
/// </summary>
public sealed class VersionMemory(IReadOnlyList<MemoryRule> rules)
{
    private readonly HashSet<int> _unrelated = rules.SelectMany(r => r.Unrelated).ToHashSet();

    public IReadOnlyList<MemoryRule> Rules => rules;

    /// <summary>The port's memory in the version's layout.</summary>
    public byte[] ToVersion(ReadOnlySpan<byte> port)
    {
        byte[] view = port.ToArray();
        foreach (var rule in rules)
            rule.ToVersion(port, view);
        return view;
    }

    /// <summary>The addresses where the version's memory is not the port's (in the version's layout).</summary>
    public List<int> Differences(ReadOnlySpan<byte> port, ReadOnlySpan<byte> version)
    {
        byte[] view = ToVersion(port);
        var differences = new List<int>();
        for (int a = 0; a < version.Length; a++)
            if (view[a] != version[a] && !_unrelated.Contains(a) && !Accepted(a, port, version))
                differences.Add(a);
        return differences;
    }

    private bool Accepted(int address, ReadOnlySpan<byte> port, ReadOnlySpan<byte> version)
    {
        foreach (var rule in rules)
            if (rule.Accepts(address, port, version))
                return true;
        return false;
    }
}
