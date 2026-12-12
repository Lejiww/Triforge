using System;
using System.Globalization;
using Triforge.ZeldaGame;

namespace Triforge.Diagnostics;

/// <summary>
/// Poor man's watchpoint for bisecting RAM divergences. Set ZELDA_WATCH=0xSTART-0xEND (inclusive),
/// sprinkle temporary <c>RamWatch.Check("after Foo")</c> calls in the suspect code path and run
/// ZeldaDiff: every checkpoint where the range changed since the previous one is logged to
/// zelda_debug.log with the old and new bytes. ZELDA_WATCH_FROM=N skips frames before N
/// (the log stops after 50 000 lines). Remove the Check calls once the writer is found.
/// </summary>
public static class RamWatch
{
    private static readonly int Start = -1, End = -1, From;
    private static byte[] _last;

    static RamWatch()
    {
        string spec = Triforge.LaunchArgs.Get("ZELDA_WATCH");
        if (string.IsNullOrEmpty(spec))
            return;
        string[] parts = spec.Split('-');
        Start = int.Parse(parts[0].Replace("0x", ""), NumberStyles.HexNumber);
        End = parts.Length > 1 ? int.Parse(parts[1].Replace("0x", ""), NumberStyles.HexNumber) : Start;
        int.TryParse(Triforge.LaunchArgs.Get("ZELDA_WATCH_FROM"), out From);
    }

    public static void Check(string label)
    {
        if (Start < 0 || ZeldaRtl.frame_ctr_dbg < From)
            return;
        var cur = new byte[End - Start + 1];
        Array.Copy(Ram.g_ram, Start, cur, 0, cur.Length);
        if (_last != null && !cur.AsSpan().SequenceEqual(_last))
        {
            GameLog.Log($"[WATCH] F{ZeldaRtl.frame_ctr_dbg} {label}: 0x{Start:X}..0x{End:X} changed");
            GameLog.Log($"[WATCH]   was {BitConverter.ToString(_last)}");
            GameLog.Log($"[WATCH]   now {BitConverter.ToString(cur)}");
        }
        _last = cur;
    }
}
