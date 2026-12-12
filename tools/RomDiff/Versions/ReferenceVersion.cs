using System.Collections.Generic;
using RomDiff.Comparison;
using RomDiff.Emulation;

namespace RomDiff.Versions;

/// <summary>
/// What it takes to run one version's original ROM beside the port and compare them. zelda3's C, and so the port,
/// is the USA ROM with zelda3's PatchRom (src/zelda_cpu_infra.c: undefined reads made defined, variables moved, the
/// sound chip's port relocated...); another version's ROM gets the same patches at its own addresses, its hooks'
/// moved places, and the rules for what the port keeps in the C's layout on purpose.
/// <para>Adding a version: a subclass (its patches found as tools/RomDiff/README.md tells), listed in
/// <see cref="ReferenceVersions"/>.</para>
/// </summary>
public abstract class ReferenceVersion
{
    /// <summary>The ROM's SHA-1 (Triforge.RomData.RomVersions).</summary>
    public abstract string Sha1 { get; }

    public abstract string Name { get; }

    /// <summary>Where a frame's parts start and end in this version's code (the USA's places by default).</summary>
    public virtual FramePlaces Frame => FramePlaces.Usa;

    /// <summary>zelda3's PatchRom, at this version's addresses.</summary>
    public abstract void Patch(RomImage rom);

    /// <summary>The BRK hooks of snes/cpu.c that are elsewhere in this version (their USA address, theirs).</summary>
    public virtual IReadOnlyList<AddressMove> HookSites => [];

    /// <summary>The ROM addresses the hooks jump to or read that are elsewhere in this version.</summary>
    public virtual IReadOnlyList<AddressMove> HookTargets => [];

    /// <summary>What of the WRAM the port keeps otherwise than this version, on purpose.</summary>
    public virtual IReadOnlyList<MemoryRule> RamRules => [];

    /// <summary>What of the cartridge's save RAM the port keeps otherwise than this version, on purpose.</summary>
    public virtual IReadOnlyList<MemoryRule> SramRules => [];

    public override string ToString() => Name;
}
