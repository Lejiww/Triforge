using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace Triforge.Diagnostics;

/// <summary>
/// Where the time of a frame goes (TF_PROFILE=1): named sections timed with the high resolution clock, averaged
/// over 300 drawn frames and written to profile.log in the game's folder (milliseconds per frame, the share of the
/// whole, the worst one). Off: each call is a test of a static flag.
/// </summary>
public static class Profiler
{
    public static readonly bool On = Triforge.LaunchArgs.Get("TF_PROFILE") == "1";

    private sealed class Section { public long Ticks, Worst, Count, FrameTicks; }

    private static readonly Dictionary<string, Section> s_sections = new();
    private static readonly List<string> s_order = new();
    private static int s_frames;
    private static long s_frameStart = Stopwatch.GetTimestamp(), s_wallTicks;
    private static long s_methods, s_collections;
    private static TimeSpan s_compiling, s_paused;

    // A frame that took far longer than its share is written on its own: what took the time, and what the runtime did
    // meanwhile (methods compiled, memory collected).
    private static readonly double HitchMs = double.TryParse(Triforge.LaunchArgs.Get("TF_HITCHMS"), out double ms) ? ms : 20;

    /// <summary>Starts timing; pass the result to <see cref="End"/>.</summary>
    public static long Begin() => On ? Stopwatch.GetTimestamp() : 0;

    public static void End(string name, long start)
    {
        if (!On)
            return;
        long t = Stopwatch.GetTimestamp() - start;
        if (!s_sections.TryGetValue(name, out var s))
        {
            s_sections[name] = s = new Section();
            s_order.Add(name);
        }
        s.Ticks += t;
        s.FrameTicks += t;
        s.Count++;
    }

    /// <summary>A frame was shown: closes the frame's sums; every 300 frames, writes the averages.</summary>
    public static void FrameShown()
    {
        if (!On)
            return;
        long now = Stopwatch.GetTimestamp();
        Hitch(now - s_frameStart);
        s_wallTicks += now - s_frameStart;
        s_frameStart = now;
        foreach (var s in s_sections.Values)
        {
            s.Worst = Math.Max(s.Worst, s.FrameTicks);
            s.FrameTicks = 0;
        }
        if (++s_frames < 300)
            return;
        double frameMs = ms(s_wallTicks) / s_frames;
        var lines = new List<string> { $"{DateTime.Now:HH:mm:ss} {s_frames} frames, {frameMs:F2} ms a frame ({1000 / frameMs:F1} fps)" };
        foreach (var name in s_order)
        {
            var s = s_sections[name];
            double avg = ms(s.Ticks) / s_frames;
            lines.Add($"  {name,-28} {avg,7:F2} ms  {100 * avg / frameMs,5:F1} %   worst {ms(s.Worst),7:F2} ms  ({s.Count} calls)");
            s.Ticks = s.Worst = s.Count = 0;
        }
        try { File.AppendAllLines(Path.Combine(ZeldaGame.GameFolders.Data, "profile.log"), lines); }
        catch (IOException) { }
        s_frames = 0;
        s_wallTicks = 0;
    }

    private static double ms(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;

    private static void Hitch(long took)
    {
        long methods = System.Runtime.JitInfo.GetCompiledMethodCount(), collections = GC.CollectionCount(0);
        var compiling = System.Runtime.JitInfo.GetCompilationTime();
        var paused = GC.GetTotalPauseDuration();
        if (ms(took) >= HitchMs)
        {
            var parts = s_order.Where(n => ms(s_sections[n].FrameTicks) >= 1).Select(n => $"{n} {ms(s_sections[n].FrameTicks):F0}");
            var line = $"{DateTime.Now:HH:mm:ss.fff} HITCH {ms(took):F0} ms at game frame {GameLog.CurrentFrame} (module {ZeldaGame.Ram.main_module_index:x2}.{ZeldaGame.Ram.submodule_index:x2}): {string.Join(", ", parts)}; "
                       + $"{methods - s_methods} methods compiled in {(compiling - s_compiling).TotalMilliseconds:F0} ms, "
                       + $"{collections - s_collections} collections, {(paused - s_paused).TotalMilliseconds:F0} ms";
            try { File.AppendAllLines(Path.Combine(ZeldaGame.GameFolders.Data, "profile.log"), new[] { line }); }
            catch (IOException) { }
        }
        (s_methods, s_collections, s_compiling, s_paused) = (methods, collections, compiling, paused);
    }
}
