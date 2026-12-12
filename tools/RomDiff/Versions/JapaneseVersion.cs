using System.Collections.Generic;
using RomDiff.Comparison;
using Triforge.RomData;

namespace RomDiff.Versions;

/// <summary>
/// The Japanese versions (1.0, 1.1...): their save and their numbering, the same in each; their places their own.
/// </summary>
public abstract class JapaneseVersion : ReferenceVersion
{
    /// <summary>Its layout (RomLayout.Jp, Jp11...): its message and 16x16 tile numbers.</summary>
    protected abstract RomLayout Layout { get; }

    // ------------------------------------------------------------------------------------------------ the memory

    // The save: the file's mark, the deaths in each dungeon and the death counters, $3E5-$406 where the USA's code
    // (and the port: SelectFile.Japanese.cs keeps the C's layout) has them, $3E1-$402 in the Japanese versions (their name is 4
    // words, not 6).
    private const int kSaveBlock = 0x3e5, kSaveBlockHere = 0x3e1, kSaveBlockSize = 0x407 - 0x3e5;
    private const int kSaveInWram = 0x0F000, kSlotSize = 0x500, kBackups = 0xF00;

    public override IReadOnlyList<MemoryRule> RamRules =>
    [
        new MovedBytes(kSaveInWram + kSaveBlock, kSaveInWram + kSaveBlockHere, kSaveBlockSize,
                       "the save's file mark, deaths and death counters (the C's place)"),
        new IgnoredBytes(kSaveInWram + kSlotSize - 2, 2,
                         "the last save's checksum, summed over the C's layout (checked in the save RAM, made again there)"),
        .. VersionNumbering.MessageNumber(Layout),
        .. VersionNumbering.OverworldTiles(Layout),
    ];

    public override IReadOnlyList<MemoryRule> SramRules
    {
        get
        {
            var rules = new List<MemoryRule>();
            for (int slot = 0; slot < 3; slot++)
                foreach (int copy in new[] { 0, kBackups })
                {
                    int file = slot * kSlotSize + copy;
                    rules.Add(new MovedBytes(file + kSaveBlock, file + kSaveBlockHere, kSaveBlockSize,
                                             $"file {slot + 1}'s mark, deaths and death counters"));
                    rules.Add(new SaveChecksum(file, kSlotSize, $"file {slot + 1}'s checksum (the port sums the C's layout)"));
                }
            return rules;
        }
    }
}
