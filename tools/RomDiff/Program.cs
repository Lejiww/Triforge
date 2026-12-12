using System;
using System.IO;
using System.Linq;
using RomDiff;
using RomDiff.Reporting;
using RomDiff.Session;
using RomDiff.Versions;
using Triforge.RomData;
using Triforge.ZeldaGame;
using ZeldaDiff;

RomDiffOptions options;
try
{
    options = RomDiffOptions.Parse(args);
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine(ex.Message);
    Console.Error.WriteLine(RomDiffOptions.Usage);
    return 2;
}

string repo = RepoRoot();
string sha1 = Rom.Load(options.Rom).Sha1;
ReferenceVersion version = ReferenceVersions.Find(sha1);
if (version == null)
{
    Console.Error.WriteLine($"No version described for this ROM (SHA-1 {sha1}): see tools/RomDiff/Versions.");
    return 2;
}

var lockstep = new Lockstep(version, options.Rom, GameDataCache.For(options.Rom, repo));
var report = new DivergenceReport(new RamSymbols(Path.Combine(repo, "external", "zelda3-reference", "src")), options.MaxBytes);
Func<int, int> input = options.RandomSeed is int seed ? InputSources.Random(seed)
    : options.Input == "autotest" ? InputSources.AutoTest() : InputSources.Script(options.Input);

if (options.Chapter != 0)
{
    string save = ReferenceSaves.Path(repo, options.Chapter);
    lockstep.LoadReplay(save);
    Console.WriteLine($"Replaying {System.IO.Path.GetFileNameWithoutExtension(save)}");
}

Console.WriteLine($"RomDiff: {version} against the port, {options.Frames} frames, input={options.Input}, " +
                  (options.Continue ? "going on after each divergence" : "stopping at the first divergence"));
foreach (var rule in version.RamRules)
    Console.WriteLine($"  kept otherwise on purpose: {rule}");

int divergences = 0, lastModule = -1;
for (int frame = 1; frame <= options.Frames; frame++)
{
    if (options.Chapter != 0 && !Lockstep.Replaying)
    {
        Console.WriteLine($"  frame {frame}: the chapter's recorded buttons are over");
        break;
    }
    int buttons = input(frame - 1);   // (a replay plays its own)
    if (options.WatchRom >= 0 && frame == Math.Max(1, options.WatchFrom))
        lockstep.WatchRom(options.WatchRom);
    int exceptions = ZeldaRtl.RunFrameExceptionCount;
    try
    {
        lockstep.RunFrame(buttons, frame == options.TraceRomFrame ? Path.GetFullPath($"romdiff_trace_{frame}.txt") : null);
    }
    catch (InvalidOperationException ex) when (ex.Message.StartsWith("romref:"))
    {
        Console.WriteLine($"=== THE ROM STOPPED at frame {frame} (input {InputSources.Names(buttons)}): {ex.Message}");
        Console.WriteLine($"    rom : {DivergenceReport.State(lockstep.RomRam)}");
        Console.WriteLine($"    port: {DivergenceReport.State(Ram.g_ram)}");
        return 1;
    }
    if (ZeldaRtl.RunFrameExceptionCount != exceptions)
    {
        Console.WriteLine($"=== C# EXCEPTION at frame {frame}: {ZeldaRtl.LastRunFrameException}");
        return 1;
    }

    ReadOnlySpan<byte> romRam = lockstep.RomRam;
    if (romRam[0x10] != lastModule)
    {
        lastModule = romRam[0x10];
        Console.WriteLine($"  frame {frame}: module {lastModule:X2}");
    }
    if (options.Trace > 0 && frame % options.Trace == 0)
    {
        byte[] romBytes = romRam.ToArray();
        string peek = string.Concat(options.Peek.Select(a => $" {a:X}={romBytes[a]:X2}/{Ram.g_ram[a]:X2}"));
        string pressed = options.Chapter != 0 ? $"replay={InputSources.Names(ZeldaRtl.LastFrameInput)}" : $"input={InputSources.Names(buttons)}";
        Console.WriteLine($"  [{frame}] {pressed} {DivergenceReport.State(romRam)}{(peek.Length != 0 ? " | rom/port" + peek : "")}");
    }

    var wram = lockstep.Wram.Differences(Ram.g_ram, romRam);
    var sram = options.CompareSram ? lockstep.Sram.Differences(ZeldaRtl.Env.sram, lockstep.RomSram) : [];
    if (wram.Count == 0 && sram.Count == 0)
        continue;

    divergences++;
    if (wram.Count != 0)
        report.Print("WRAM", frame, buttons, romRam, lockstep.Wram.ToVersion(Ram.g_ram), wram);
    if (sram.Count != 0)
        report.Print("SRAM", frame, buttons, lockstep.RomSram, lockstep.Sram.ToVersion(ZeldaRtl.Env.sram), sram);
    if (!options.Continue || divergences >= options.MaxDivergences)
    {
        Console.WriteLine($"Stopped at frame {frame} ({divergences} divergence(s)).");
        return 1;
    }
    lockstep.Synchronize();   // the port's state again on both sides: the next divergence is a new one
}
Console.WriteLine(divergences == 0
    ? $"OK: WRAM identical to {version}'s for {options.Frames} frames."
    : $"Done: {divergences} divergence(s) in {options.Frames} frames.");
return divergences == 0 ? 0 : 1;

static string RepoRoot()
{
    for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
        if (File.Exists(Path.Combine(d.FullName, "Triforge.sln")))
            return d.FullName;
    return Directory.GetCurrentDirectory();
}
