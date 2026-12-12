using Triforge.Presentation.Ui;
using System;
using System.Collections.Generic;
using System.Linq;

using Triforge.Api;

namespace Triforge.Modding;

/// <summary>Where a mod is in the loading (Done: through the current phase, waiting for the next one).</summary>
internal enum ModLoadState { Waiting, Loading, Ready, Failed, Done }

/// <summary>A mod's line on the loading screen (Warnings / Errors: what it logged or caused while loading).</summary>
internal sealed record ModLoadLine(string Id, string Name, string Version, ModLoadState State, string Step, int Warnings, int Errors);

/// <summary>
/// A problem while the mods loaded: a mod that cannot run (its library, its id, its API version, a dependency), an
/// exception its Load / LoadContent / PostLoad threw, or a warning or error it logged. Detail: the exception's
/// stack, if any.
/// </summary>
internal sealed record ModProblem(string Source, bool IsError, string Message, string Detail);

/// <summary>
/// The progress of the mods' loading, as the loading screen shows it: the phase, the bar, one line per mod with what
/// it is doing, and the problems. Written by the loader (on its own thread), read by the screen (on the drawing
/// thread): every access goes through a lock and the screen reads copies.
/// </summary>
internal static class ModLoading
{
    private static readonly object s_lock = new();
    private static readonly List<Line> s_lines = new();
    private static readonly List<ModProblem> s_problems = new();
    private static string s_phase = "Starting";
    private static double s_units, s_total = 1;
    private static Line s_current;

    private sealed class Line
    {
        public Mod Mod;
        public string Id, Name, Version, Step = "Waiting";
        public ModLoadState State;
        public double Sub;   // part of the current unit done (ModContext.Progress done / total)
        public int Warnings, Errors;
    }

    /// <summary>The loading is over (successful or not for each mod): the game can start.</summary>
    public static bool Finished { get; private set; }

    /// <summary>The phase the loader is in ("Looking for mods", "Initializing"...).</summary>
    public static string Phase { get { lock (s_lock) return s_phase; } }

    /// <summary>Progress of the whole loading, 0 to 1.</summary>
    public static double Fraction
    {
        get
        {
            lock (s_lock)
                return Finished ? 1 : Math.Clamp((s_units + (s_current?.Sub ?? 0)) / s_total, 0, 1);
        }
    }

    /// <summary>The mods' lines, in load order.</summary>
    public static IReadOnlyList<ModLoadLine> Lines
    {
        get
        {
            lock (s_lock)
                return s_lines.Select(l => new ModLoadLine(l.Id, l.Name, l.Version, l.State, l.Step, l.Warnings, l.Errors)).ToArray();
        }
    }

    /// <summary>The problems so far, in the order they came.</summary>
    public static IReadOnlyList<ModProblem> Problems { get { lock (s_lock) return s_problems.ToArray(); } }

    /// <summary>A mod could not load, or an error was logged while loading: the screen waits for the player.</summary>
    public static bool HasErrors { get { lock (s_lock) return s_problems.Any(p => p.IsError); } }

    internal static void SetPhase(string phase)
    {
        lock (s_lock)
        {
            s_phase = phase;
            // A new phase: the mods through the last one wait again (their line keeps what they did).
            foreach (var l in s_lines)
                if (l.State == ModLoadState.Done)
                    l.State = ModLoadState.Waiting;
        }
    }

    internal static void SetTotal(double units)
    {
        lock (s_lock) s_total = Math.Max(units, 1);
    }

    internal static void Advance(double units = 1)
    {
        lock (s_lock)
        {
            s_units += units;
            if (s_current != null) s_current.Sub = 0;
        }
    }

    internal static void AddMod(Mod mod, string folder, string problem)
    {
        // A mod lacking what it must give may throw from its properties: the folder's name stands for it then.
        static string Read(Func<string> get) { try { return get(); } catch (Exception) { return null; } }
        string id = Read(() => mod?.Id);
        var line = new Line
        {
            Mod = mod,
            Id = string.IsNullOrWhiteSpace(id) ? System.IO.Path.GetFileName(folder) : id,
            Name = Read(() => mod?.Name) ?? "",
            Version = Read(() => mod?.Version?.ToString()) ?? "",
            State = problem.Length != 0 ? ModLoadState.Failed : ModLoadState.Waiting,
            Step = problem.Length != 0 ? problem : "Waiting",
        };
        lock (s_lock)
            s_lines.Add(line);
        if (problem.Length != 0)
            ModLog.Write(line.Id, ModLogLevel.Error, $"cannot run: {problem}");
    }

    /// <summary>A mod starts a step (the loader's: "Initializing"...; or the mod's own through ModContext.Progress).</summary>
    internal static void Begin(Mod mod, string step)
    {
        lock (s_lock)
        {
            s_current = s_lines.FirstOrDefault(l => l.Mod == mod);
            if (s_current == null)
                return;
            s_current.State = ModLoadState.Loading;
            s_current.Step = step;
            s_current.Sub = 0;
        }
    }

    internal static void Report(Mod mod, string step, int done, int total)
    {
        lock (s_lock)
        {
            var l = s_lines.FirstOrDefault(x => x.Mod == mod);
            if (l == null || l.State == ModLoadState.Failed)
                return;
            l.Step = step ?? l.Step;
            if (total > 0)
                l.Sub = Math.Clamp((double)done / total, 0, 0.99);
        }
    }

    internal static void End(Mod mod, ModLoadState state, string step)
    {
        lock (s_lock)
        {
            var l = s_lines.FirstOrDefault(x => x.Mod == mod);
            if (l == null)
                return;
            if (l.State != ModLoadState.Failed)
                l.State = state;
            l.Step = step;
            l.Sub = 0;
            if (s_current == l)
                s_current = null;
        }
    }

    // ModLog.Reported while the mods load: a warning or error, counted on its mod's line (the source is a mod's id).
    internal static void OnLogged(string source, ModLogLevel level, string message, string detail)
    {
        lock (s_lock)
        {
            if (Finished)
                return;
            s_problems.Add(new ModProblem(source, level == ModLogLevel.Error, message, detail));
            var l = s_lines.FirstOrDefault(x => string.Equals(x.Id, source, StringComparison.OrdinalIgnoreCase));
            if (l == null)
                return;
            if (level == ModLogLevel.Error) l.Errors++; else l.Warnings++;
        }
    }

    internal static void Finish()
    {
        lock (s_lock)
        {
            int failed = s_lines.Count(l => l.State == ModLoadState.Failed);
            s_phase = failed > 0 ? (failed > 1 ? EngineTexts.LoadingDoneFailedMany : EngineTexts.LoadingDoneFailedOne).Format(failed)
                    : s_problems.Any(p => p.IsError) ? EngineTexts.LoadingDoneErrors.Text : EngineTexts.LoadingDone.Text;
            Finished = true;
        }
    }
}
