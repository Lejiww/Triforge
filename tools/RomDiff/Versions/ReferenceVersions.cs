using System;
using System.Collections.Generic;
using System.Linq;

namespace RomDiff.Versions;

/// <summary>The versions RomDiff can run beside the port (the USA has ZeldaDiff, against zelda3's C itself).</summary>
public static class ReferenceVersions
{
    public static readonly IReadOnlyList<ReferenceVersion> All = new ReferenceVersion[]
    {
        new Usa(),
        new Japan10(),
        new Japan11(),
        new Japan12(),
        new Europe(),
        new France(),
        new Germany(),
        new Canada(),
    };

    /// <summary>The version of the ROM with that SHA-1, or null.</summary>
    public static ReferenceVersion Find(string sha1) =>
        All.FirstOrDefault(v => string.Equals(v.Sha1, sha1, StringComparison.OrdinalIgnoreCase));
}
