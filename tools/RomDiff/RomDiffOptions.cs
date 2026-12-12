using System;
using System.Collections.Generic;
using System.Globalization;

namespace RomDiff;

/// <summary>The command line (see <see cref="Usage"/>).</summary>
public sealed class RomDiffOptions
{
    public string Rom;
    public int Frames = 3000;
    public string Input = "autotest";
    public int? RandomSeed;
    public bool Continue;
    public int MaxDivergences = 20;
    public int MaxBytes = 40;
    public int Trace;
    public bool CompareSram;
    public int TraceRomFrame = -1;
    public int WatchRom = -1;
    public int WatchFrom;
    public int Chapter;
    public List<int> Peek = new();

    public const string Usage =
        "RomDiff --rom <rom.sfc> [--frames N] [--input autotest|<script> | --random SEED | --chapter N] [--continue]\n" +
        "        [--sram] [--max-divergences N] [--max-bytes N] [--trace N] [--peek A,B,...]\n" +
        "        [--trace-rom N] [--watch-rom ADDR [FROM]]\n" +
        "Runs another version's original ROM (zelda3's SNES emulator, native/romref.dll) beside the port playing that\n" +
        "version, frame by frame with the same buttons, and compares their WRAM after each frame (--sram: the save\n" +
        "RAM too). --continue copies the port into the emulator after a divergence and goes on.\n" +
        "--chapter N (1-13): zelda3's reference save N (saves/ref) played from its start, its recorded buttons\n" +
        "driving both (the version's text and timings may lead the play elsewhere: both still get the same buttons).\n" +
        "--trace N: the game's state every N frames; --peek: WRAM bytes (hex) printed on both sides on those lines.\n" +
        "--trace-rom N: every instruction the ROM runs in frame N, to romdiff_trace_N.txt. --watch-rom ADDR [FROM]:\n" +
        "each write of the ROM's code to that WRAM address (hex), from frame FROM on.\n" +
        "Versions: tools/RomDiff/Versions.";

    public static RomDiffOptions Parse(string[] args)
    {
        var o = new RomDiffOptions();
        for (int i = 0; i < args.Length; i++)
        {
            string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{args[i]} needs a value");
            int Number() => int.Parse(Next(), CultureInfo.InvariantCulture);
            switch (args[i])
            {
                case "--rom": o.Rom = Next(); break;
                case "--frames": o.Frames = Number(); break;
                case "--input": o.Input = Next(); break;
                case "--random": o.RandomSeed = Number(); break;
                case "--continue": o.Continue = true; break;
                case "--max-divergences": o.MaxDivergences = Number(); break;
                case "--max-bytes": o.MaxBytes = Number(); break;
                case "--trace": o.Trace = Number(); break;
                case "--sram": o.CompareSram = true; break;
                case "--trace-rom": o.TraceRomFrame = Number(); break;
                case "--chapter": o.Chapter = Number(); break;
                case "--peek":
                    foreach (string a in Next().Split(','))
                        o.Peek.Add(int.Parse(a, NumberStyles.HexNumber, CultureInfo.InvariantCulture));
                    break;
                case "--watch-rom":
                    o.WatchRom = int.Parse(Next(), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                    if (i + 1 < args.Length && !args[i + 1].StartsWith("--"))
                        o.WatchFrom = Number();
                    break;
                default: throw new ArgumentException($"Unknown option {args[i]}");
            }
        }
        if (o.Rom == null)
            throw new ArgumentException("--rom is needed");
        return o;
    }
}
