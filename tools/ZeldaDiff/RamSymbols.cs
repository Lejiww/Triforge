using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace ZeldaDiff;

/// <summary>
/// Address → variable name lookup built from the reference's src/variables.h and features.h, so a RAM
/// difference can be reported as "sprite_x_lo[3]" instead of "0x0D13".
/// </summary>
internal sealed class RamSymbols
{
    private readonly List<(int addr, string name, int elemSize, bool isArray)> _syms = new();

    // #define link_x_coord (*(uint16*)(g_ram+0x22))   /   #define sprite_x_lo ((uint8*)(g_ram+0xD10))
    private static readonly Regex DefineRe = new(
        @"^#define\s+(\w+)\s+\((\*)?\((u?int(8|16|32))\s*\*\)\(g_ram\s*\+\s*(0x[0-9A-Fa-f]+|\d+)\)\)",
        RegexOptions.Compiled);

    // kRam_BugsFixed = 0x64a,   (features.h: RAM bytes used by the PC port itself)
    private static readonly Regex EnumRe = new(@"^\s*(kRam_\w+)\s*=\s*0x([0-9A-Fa-f]+)", RegexOptions.Compiled);

    public RamSymbols(string refSrcDir)
    {
        string features = Path.Combine(refSrcDir, "features.h");
        if (File.Exists(features))
            foreach (string line in File.ReadLines(features))
            {
                Match e = EnumRe.Match(line);
                if (e.Success)
                    _syms.Add((Convert.ToInt32(e.Groups[2].Value, 16), e.Groups[1].Value, 1, false));
            }
        string variables = Path.Combine(refSrcDir, "variables.h");
        if (!File.Exists(variables))
            return;
        foreach (string line in File.ReadLines(variables))
        {
            Match m = DefineRe.Match(line);
            if (!m.Success)
                continue;
            string a = m.Groups[5].Value;
            int addr = a.StartsWith("0x") ? Convert.ToInt32(a, 16) : int.Parse(a);
            int elemSize = int.Parse(m.Groups[4].Value) / 8;
            bool isArray = !m.Groups[2].Success;
            _syms.Add((addr, m.Groups[1].Value, elemSize, isArray));
        }
        _syms.Sort((a, b) => a.addr.CompareTo(b.addr));
    }

    /// <summary>Best symbolic name for a byte address, e.g. "link_x_coord.hi" or "sprite_state[5]".</summary>
    public string Describe(int addr)
    {
        // Last symbol starting at or below addr.
        int lo = 0, hi = _syms.Count - 1, best = -1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            if (_syms[mid].addr <= addr) { best = mid; lo = mid + 1; }
            else hi = mid - 1;
        }
        if (best < 0)
            return "?";
        var s = _syms[best];
        int off = addr - s.addr;
        if (!s.isArray)
        {
            if (off < s.elemSize)
                return s.elemSize == 1 ? s.name : $"{s.name}.b{off}";
            return $"{s.name}+0x{off:X}?";
        }
        int nextAddr = best + 1 < _syms.Count ? _syms[best + 1].addr : int.MaxValue;
        if (off > 0x400 || addr >= nextAddr)
            return $"{s.name}+0x{off:X}?";
        return s.elemSize == 1 ? $"{s.name}[{off}]" : $"{s.name}[{off / s.elemSize}]{(off % s.elemSize != 0 ? ".hi" : "")}";
    }
}
