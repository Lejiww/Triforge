using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Triforge;
using Triforge.Host;
using Triforge.Host.DevTools;
using Triforge.ZeldaGame;
using Triforge.Snes;

namespace ZeldaDiff;

/// <summary>
/// Differential tester: runs the zelda3 C reference (zelda3ref.dll) and the C# port in lockstep
/// with identical joypad input and compares the 128 KB WRAM after every frame.
/// The first differing frame and the differing variables point at the C# code that diverges.
/// </summary>
internal static class Program
{
    private sealed class Options
    {
        public int Frames = 3000;
        public string Input = "autotest";
        public string RefRoot;
        public string Assets;
        public bool Continue;
        public int MaxDivergences = 20;
        public int MaxBytes = 40;
        public bool Video;
        public int Trace;
        public List<int> Shots = new();
        public int Replay;      // 1..13: replay reference chapter save N (inputs come from its key log)
        public int Load;        // 1..13: start from the state at the end of reference chapter N
        public string StateDir; public int StateSlot;
        public string SavePort;
        public bool Custom;
        public int Widescreen; public bool Tall;  // --widescreen EXTRA (columns each side), --tall (240 lines): both engines  // --custom: run the port with its customisations on, no comparison (screenshots / dumps only)
        public int DumpPpuFrame = -1; public string DumpPpuDir;  // --dump-ppu FRAME DIR: port VRAM/CGRAM + BG layer setup  // --save-port PATH: save the port's state at the end (tests the game's Shift+F save path)  // --state DIR SLOT: start from DIR/saves/saveSLOT.sav
        public int? RandomSeed; // random inputs instead of a script
        public List<int> Peek = new(); // extra WRAM bytes printed by --trace
        public int WatchRef = -1;       // reference WRAM address to watch for writes
        public int WatchFrom;           // ... from this ZeldaDiff frame on
    }

    private static int Main(string[] args)
    {
        Options o;
        try { o = ParseArgs(args); }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            PrintUsage();
            return 2;
        }

        string repo = FindRepoRoot();
        o.RefRoot ??= Path.GetFullPath(Path.Combine(repo, "external", "zelda3-reference"));
        o.Assets ??= Path.Combine(repo, "src", "Triforge", "Assets", "zelda3_assets.dat");
        if (!File.Exists(o.Assets))
        {
            Console.Error.WriteLine($"Assets not found: {o.Assets}");
            return 2;
        }

        Func<int, int> input = o.RandomSeed is int seed ? RandomInput(seed)
            : o.Input == "autotest" ? AutoTestInput() : ScriptInput(o.Input);
        var symbols = new RamSymbols(Path.Combine(o.RefRoot, "src"));

        ReferenceEngine.Init(o.Assets);
        InitPort(o.Assets);
        if (o.Widescreen != 0)
        {
            ReferenceEngine.SetWidescreen(o.Widescreen);
            ZeldaRtl.Env.ppu.extraLeftRight = (byte)Math.Min(o.Widescreen, (int)Triforge.Snes.Ppu.kPpuExtraLeftRight);
            ZeldaRtl.g_wanted_zelda_features |= Features.kFeatures0_ExtendScreen64 | Features.kFeatures0_WidescreenVisualFixes;
        }
        s_shotExtra = o.Widescreen;
        s_shotHeight = o.Tall ? 240 : 224;
        s_shotFlags = (o.Tall ? Triforge.Snes.Ppu.kPpuRenderFlags_Height240 : 0)
                    | (o.Widescreen != 0 || o.Tall ? Triforge.Snes.Ppu.kPpuRenderFlags_NewRenderer : 0);  // only it draws the extra space
        if (o.Custom)
            GameHost.Services = new HeadlessServices(portAdditions: true);
        int chapter = o.Replay != 0 ? o.Replay : o.Load;
        if (o.StateDir != null)
        {
            ReferenceEngine.LoadSlot(o.StateDir, o.StateSlot);
            ZeldaRtl.SaveLoadFile(ZeldaRtl.kSaveLoad_Load, Path.Combine(o.StateDir, "saves", $"save{o.StateSlot}.sav"));
            List<int> loadDiffs = Diff(ReferenceEngine.Ram, Ram.g_ram);
            if (loadDiffs.Count != 0)
            {
                Report(0, 0, ReferenceEngine.Ram, Ram.g_ram, loadDiffs, symbols, o.MaxBytes);
                Console.WriteLine("Stopped: WRAM differs right after loading the state.");
                return 1;
            }
        }
        else if (chapter != 0)
        {
            int cmd = o.Replay != 0 ? ZeldaRtl.kSaveLoad_Replay : ZeldaRtl.kSaveLoad_Load;
            ReferenceEngine.LoadRefSave(o.RefRoot, cmd, chapter - 1);
            ZeldaRtl.SaveLoadFile(cmd, Path.Combine(o.RefRoot, "saves", "ref", kReferenceSaves[chapter - 1]));
            List<int> loadDiffs = Diff(ReferenceEngine.Ram, Ram.g_ram);
            if (loadDiffs.Count != 0)
            {
                Report(0, 0, ReferenceEngine.Ram, Ram.g_ram, loadDiffs, symbols, o.MaxBytes);
                Console.WriteLine("Stopped: WRAM differs right after loading the save.");
                return 1;
            }
        }

        int frameBase = ReferenceEngine.FrameCounter;
        if (o.WatchRef >= 0)
        {
            ReferenceEngine.Watch(o.WatchRef, frameBase + o.WatchFrom);
            Console.WriteLine($"Watching reference writes to 0x{o.WatchRef:X} (game frame = ZeldaDiff frame + {frameBase})");
        }
        Console.WriteLine($"ZeldaDiff: {o.Frames} frames, input={o.Input}, {(o.Continue ? "resync after each divergence" : "stop at first divergence")}");
        int divergences = 0;
        int lastModule = -1;
        for (int frame = 1; frame <= o.Frames; frame++)
        {
            int buttons = input(frame - 1);
            bool refReplay = ReferenceEngine.RunFrame(buttons);
            int exceptionsBefore = ZeldaRtl.RunFrameExceptionCount;
            bool portReplay = ZeldaRtl.RunFrame(buttons);
            if (o.Custom && Triforge.LaunchArgs.Get("ZD_WATERSCAN") == "1") ZeldaRtl.Env.ppu.enhCapture = true;
            if (o.Custom && !o.Shots.Contains(frame))
                ZeldaRtl.DrawPpuFrame(s_scratchFrame, Ppu.kPpuXPixels * 4, s_shotFlags);   // like the game: custom code reads the view each frame
            if (o.Custom && Triforge.LaunchArgs.Get("ZD_WATERSCAN") == "1" && frame % 30 == 0)
            {
                // the water tiles' pixels as the HD water sees them (its scene; the maps themselves are the GPU's)
                Triforge.Presentation.Hd.HdScene.Update(ZeldaRtl.Env.ppu, 224, frame, s_scratchFrame, Ppu.kPpuXPixels * 4, 1, true, false, false, true);
                int n = Triforge.Presentation.Hd.HdScene.WaterPixels, nr = Triforge.Presentation.Hd.HdScene.Mirrors.Count;
                if (n > int.Parse(Triforge.LaunchArgs.Get("ZD_WATERMIN") ?? "2000")) Console.WriteLine($"WATERSCAN f={frame} mod={Ram.g_ram[0x10]:X2}.{Ram.g_ram[0x11]:X2} ow={Ram.g_ram[0x8A]:X2} water={n} mirrored={nr}");
            }
            if (o.Custom && Triforge.LaunchArgs.Get("ZD_WRAPCHECK") == "1")
            {
                var pp = ZeldaRtl.Env.ppu;
                int hofs = Ram.g_ram[0xE2] | Ram.g_ram[0xE3] << 8;
                int visL = pp.viewShiftX - pp.extraLeftCur, visR = pp.viewShiftX + 256 + pp.extraRightCur;
                for (int k = 0; k < 16; k++)
                {
                    if (Ram.g_ram[0xDD0 + k] == 0 || Ram.g_ram[0x10] != 9) continue;
                    int sx = Ram.g_ram[0xD10 + k] | Ram.g_ram[0xD30 + k] << 8;
                    int rel = (short)(sx - hofs);
                    int centre = pp.viewShiftX + (256 + pp.extraRightCur - pp.extraLeftCur) / 2;
                    int wrapped = ((rel - (centre - 256)) & 0x1ff) + (centre - 256);
                    bool visTrue = rel + 16 > visL && rel < visR, visWrapped = wrapped + 16 > visL && wrapped < visR;
                    if (visWrapped && !visTrue)
                        Console.WriteLine($"WRAPVIS f={frame} k={k} type={Ram.g_ram[0xE20 + k]:X2} rel={rel} vis=[{visL},{visR})");
                }
            }
            if (ZeldaRtl.RunFrameExceptionCount != exceptionsBefore)
            {
                Console.WriteLine($"=== C# EXCEPTION at frame {frame}: {ZeldaRtl.LastRunFrameException}");
                return 1;
            }

            Span<byte> refRam = ReferenceEngine.Ram;
            byte[] portRam = Ram.g_ram;
            int module = refRam[0x10];
            if (module != lastModule)
            {
                Console.WriteLine($"  frame {frame}: reference module {module:X2}");
                lastModule = module;
            }

            if (frame == o.DumpPpuFrame)
            {
                var ppu = ZeldaRtl.Env.ppu;
                Directory.CreateDirectory(o.DumpPpuDir);
                File.WriteAllBytes(Path.Combine(o.DumpPpuDir, "vram.bin"), ppu.vram.SelectMany(BitConverter.GetBytes).ToArray());
                File.WriteAllBytes(Path.Combine(o.DumpPpuDir, "cgram.bin"), ppu.cgram.SelectMany(BitConverter.GetBytes).ToArray());
                File.WriteAllBytes(Path.Combine(o.DumpPpuDir, "oam.bin"), ppu.oam.SelectMany(BitConverter.GetBytes).ToArray());
                File.WriteAllText(Path.Combine(o.DumpPpuDir, "view.txt"), $"shift={ppu.viewShiftX},{ppu.viewShiftY} extra={ppu.extraLeftCur},{ppu.extraRightCur},{ppu.extraBottomCur} max={ppu.extraLeftRight} " +
                    $"TM={ppu.screenEnabled[0]:X2} TS={ppu.screenEnabled[1]:X2} math={ppu.mathEnabled:X2} addSub={ppu.addSubscreen} sub={ppu.subtractColor} half={ppu.halfColor} prevent={ppu.preventMathMode} clip={ppu.clipMode}");
                File.WriteAllLines(Path.Combine(o.DumpPpuDir, "layers.txt"), Enumerable.Range(0, 4).Select(i =>
                    $"bg{i + 1} tilemap=0x{ppu.bgLayer[i].tilemapAdr:X4} tiles=0x{ppu.bgLayer[i].tileAdr:X4}").Append($"mode={ppu.mode}"));
                Console.WriteLine($"  [{frame}] PPU dumped to {o.DumpPpuDir}");
            }
            if (o.Shots.Contains(frame))
            {
                ReferenceEngine.SaveScreenshot($"ref_{frame}.bmp", s_shotExtra, s_shotHeight, s_shotFlags);
                SavePortScreenshot($"port_{frame}.bmp");
                Console.WriteLine($"  [{frame}] screenshots ref_{frame}.bmp port_{frame}.bmp");
            }
            if (o.Trace > 0 && frame % o.Trace == 0)
                Console.WriteLine($"  [{frame}] input={ButtonNames(buttons)} module={refRam[0x10]:X2}.{refRam[0x11]:X2} room={refRam[0xA0] | refRam[0xA1] << 8:X3} ow={refRam[0x8A]:X2} " +
                                  $"link=({refRam[0x22] | refRam[0x23] << 8},{refRam[0x20] | refRam[0x21] << 8}) indoors={refRam[0x1B]}" +
                                  PeekText(o.Peek, portRam) + (o.Peek.Count != 0 ? " | ref" + PeekText(o.Peek, refRam) : "") +
                                  (o.Custom ? $" view={ZeldaRtl.Env.ppu.viewShiftX},{ZeldaRtl.Env.ppu.viewShiftY}" : ""));

            if (o.Custom)
                continue;
            if (refReplay != portReplay)
            {
                Console.WriteLine($"=== Replay state differs at frame {frame}: ref={refReplay} port={portReplay}");
                return 1;
            }

            List<int> diffs = Diff(refRam, portRam);
            bool videoDiff = o.Video && ReportVideo(frame);
            if (diffs.Count == 0 && !videoDiff)
                continue;

            divergences++;
            if (diffs.Count != 0)
                Report(frame, buttons, refRam, portRam, diffs, symbols, o.MaxBytes);
            if (!o.Continue || divergences >= o.MaxDivergences)
            {
                Console.WriteLine($"Stopped at frame {frame} ({divergences} divergence(s)).");
                return 1;
            }
            // Copy the reference RAM into the port so later, independent divergences can be found.
            refRam.CopyTo(portRam);
        }
        if (o.Replay != 0 && divergences == 0)
            Console.WriteLine($"Replay of chapter {o.Replay}: {(ZeldaRtl.IsReplaying ? "still running" : "finished")} after {o.Frames} frames.");
        Console.WriteLine(divergences == 0
            ? $"OK: WRAM identical for {o.Frames} frames."
            : $"Done: {divergences} divergence(s) in {o.Frames} frames.");
        if (o.SavePort != null)
        {
            if (ZeldaRtl.IsReplaying)
                ZeldaRtl.PatchCommand('l');   // stop the replay: the saved state then plays normally in the game
            ZeldaRtl.SaveLoadFile(ZeldaRtl.kSaveLoad_Save, Path.GetFullPath(o.SavePort));
            Console.WriteLine($"Saved port state to {o.SavePort} ({new FileInfo(o.SavePort).Length} bytes)");
        }
        return divergences == 0 ? 0 : 1;
    }

    /// <summary>Same engine setup as TriforgeEngine.Initialize, minus window/audio, with default config
    /// and no enhanced features (matches zref_init in native/zref_api.c).</summary>
    private static void InitPort(string assetsPath)
    {
        Config.ParseConfigFile(Path.Combine(AppContext.BaseDirectory, "__no_config__.ini"));
        Assets.LoadAssets(assetsPath);
        Assets.LoadLinkGraphics(Config.Instance.LinkGraphics);
        LoadGfx.InitializeStaticTilesetData();
        ZeldaRtl.Initialize();
        ZeldaRtl.g_wanted_zelda_features = 0;
        GameHost.Services = new HeadlessServices(portAdditions: false);  // compare the engine exactly as the C, without the port's additions
    }

    // Port RAM is identical to the reference RAM until the first divergence.
    private static string PeekText(List<int> addrs, ReadOnlySpan<byte> ram)
    {
        var sb = new System.Text.StringBuilder();
        foreach (int a in addrs)
            sb.Append($" {a:X}={ram[a]:X2}");
        return sb.ToString();
    }

    private static List<int> Diff(ReadOnlySpan<byte> a, byte[] b)
    {
        var res = new List<int>();
        for (int i = 0; i < a.Length; i++)
            if (a[i] != b[i])
                res.Add(i);
        return res;
    }

    private static void Report(int frame, int buttons, ReadOnlySpan<byte> refRam, byte[] portRam,
                               List<int> diffs, RamSymbols symbols, int maxBytes)
    {
        Console.WriteLine();
        Console.WriteLine($"=== DIVERGENCE at frame {frame} (input {ButtonNames(buttons)}) — {diffs.Count} byte(s) differ ===");
        Console.WriteLine($"    ref : module={refRam[0x10]:X2} sub={refRam[0x11]:X2} subsub={refRam[0xB0]:X2} " +
                          $"room={refRam[0xA0] | refRam[0xA1] << 8:X3} ow={refRam[0x8A]:X2} link=({refRam[0x22] | refRam[0x23] << 8},{refRam[0x20] | refRam[0x21] << 8})");
        Console.WriteLine($"    port: module={portRam[0x10]:X2} sub={portRam[0x11]:X2} subsub={portRam[0xB0]:X2} " +
                          $"room={portRam[0xA0] | portRam[0xA1] << 8:X3} ow={portRam[0x8A]:X2} link=({portRam[0x22] | portRam[0x23] << 8},{portRam[0x20] | portRam[0x21] << 8})");
        Console.WriteLine($"    ref  sprites: {Objects(refRam, 0xDD0, 0xE20, 16)}   ancillae: {Objects(refRam, 0xC4A, 0xC4A, 10)}");
        Console.WriteLine($"    port sprites: {Objects(portRam, 0xDD0, 0xE20, 16)}   ancillae: {Objects(portRam, 0xC4A, 0xC4A, 10)}");
        Console.WriteLine($"    ref  garnish: {Objects(refRam, 0x1F800, 0x1F800, 30)}   port garnish: {Objects(portRam, 0x1F800, 0x1F800, 30)}");
        Console.WriteLine("    addr    variable                          ref  port");
        foreach (int a in diffs.Take(maxBytes))
            Console.WriteLine($"    {a:X5}   {symbols.Describe(a),-32}  {refRam[a]:X2}   {portRam[a]:X2}");
        if (diffs.Count > maxBytes)
            Console.WriteLine($"    ... {diffs.Count - maxBytes} more");
    }

    /// <summary>"slot:type(state)" for every active slot; sprites use sprite_state/sprite_type,
    /// ancillae only ancilla_type.</summary>
    private static string Objects(ReadOnlySpan<byte> ram, int stateAddr, int typeAddr, int n)
    {
        var parts = new List<string>();
        for (int i = 0; i < n; i++)
        {
            if (ram[stateAddr + i] == 0)
                continue;
            parts.Add(stateAddr == typeAddr ? $"{i}:{ram[typeAddr + i]:X2}" : $"{i}:{ram[typeAddr + i]:X2}({ram[stateAddr + i]:X})");
        }
        return parts.Count == 0 ? "-" : string.Join(" ", parts);
    }

    private static int s_shotExtra, s_shotHeight = 224, s_shotFlags;
    private static readonly byte[] s_scratchFrame = new byte[Ppu.kPpuXPixels * 240 * 4];

    private static void SavePortScreenshot(string path)
    {
        // Same layout as the reference: render kPpuXPixels-wide, keep the centre 256 + 2*extra.
        const int bw = Ppu.kPpuXPixels;
        int ox = s_shotExtra != 0 ? 0 : Ppu.kPpuExtraLeftRight, w = 256 + 2 * s_shotExtra, h = s_shotHeight;
        var full = new byte[bw * h * 4];
        ZeldaRtl.DrawPpuFrame(full, bw * 4, s_shotFlags);
        var buf = new byte[w * h * 4];
        for (int yy = 0; yy < h; yy++)
            Array.Copy(full, (yy * bw + ox) * 4, buf, yy * w * 4, w * 4);
        using var f = new System.IO.BinaryWriter(System.IO.File.Create(path));
        int row = w * 3, size = 54 + row * h;
        f.Write((byte)'B'); f.Write((byte)'M'); f.Write(size); f.Write(0); f.Write(54);
        f.Write(40); f.Write(w); f.Write(h); f.Write((short)1); f.Write((short)24); f.Write(0); f.Write(row * h); f.Write(2835); f.Write(2835); f.Write(0); f.Write(0);
        for (int y = h - 1; y >= 0; y--)
            for (int x = 0; x < w; x++)
            {
                int o = (y * w + x) * 4;
                f.Write(buf[o]); f.Write(buf[o + 1]); f.Write(buf[o + 2]);
            }
    }

    private static bool ReportVideo(int frame)
    {
        var ppu = ZeldaRtl.Env.ppu;
        bool any = false;
        any |= ReportArray("VRAM", frame, ReferenceEngine.Vram, ppu.vram);
        any |= ReportArray("CGRAM", frame, ReferenceEngine.Cgram, ppu.cgram);
        any |= ReportArray("OAM", frame, ReferenceEngine.Oam, ppu.oam);
        return any;
    }

    private static bool ReportArray(string what, int frame, ReadOnlySpan<ushort> refArr, ushort[] portArr)
    {
        int n = Math.Min(refArr.Length, portArr.Length), count = 0, first = -1;
        for (int i = 0; i < n; i++)
            if (refArr[i] != portArr[i]) { count++; if (first < 0) first = i; }
        if (count != 0)
        {
            Console.WriteLine($"=== {what} differs at frame {frame}: {count} word(s), first at word 0x{first:X4} (ref {refArr[first]:X4}, port {portArr[first]:X4})");
            for (int i = first, shown = 0; i < n && shown < 24; i++)
                if (refArr[i] != portArr[i]) { Console.WriteLine($"    {what} word 0x{i:X4}  ref {refArr[i]:X4}  port {portArr[i]:X4}"); shown++; }
        }
        return count != 0;
    }

    // --- Inputs -----------------------------------------------------------------------

    private static readonly (string name, int bit)[] Buttons =
    {
        ("B", JoypadButtons.B), ("Y", JoypadButtons.Y), ("SELECT", JoypadButtons.Select), ("START", JoypadButtons.Start),
        ("UP", JoypadButtons.Up), ("DOWN", JoypadButtons.Down), ("LEFT", JoypadButtons.Left), ("RIGHT", JoypadButtons.Right),
        ("A", JoypadButtons.A), ("X", JoypadButtons.X), ("L", JoypadButtons.L), ("R", JoypadButtons.R),
    };

    private static string ButtonNames(int b)
    {
        var names = Buttons.Where(x => (b & x.bit) != 0).Select(x => x.name).ToList();
        return names.Count == 0 ? "none" : string.Join("+", names);
    }

    /// <summary>The game's own --autotest script (boot → file select → gameplay pattern); frame-based, so deterministic.</summary>
    private static Func<int, int> AutoTestInput()
    {
        var at = new AutoTest(true);
        var cache = new List<int>();
        return frame =>
        {
            while (cache.Count <= frame)
            {
                cache.Add(at.GetFrameInput());
                at.Tick();
            }
            return cache[frame];
        };
    }

    /// <summary>
    /// Input script: one entry per line, "start[-end] BUTTON[+BUTTON...]" with 0-based frame numbers,
    /// e.g. "181 START" or "500-560 RIGHT+B". '#' starts a comment. Overlapping entries are OR-ed.
    /// </summary>
    private static Func<int, int> ScriptInput(string path)
    {
        var entries = new List<(int start, int end, int buttons)>();
        int lineNo = 0;
        foreach (string raw in File.ReadLines(path))
        {
            lineNo++;
            string line = raw.Split('#')[0].Trim();
            if (line.Length == 0)
                continue;
            string[] parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2)
                throw new FormatException($"{path}:{lineNo}: expected 'start[-end] BUTTONS'");
            string[] range = parts[0].Split('-');
            int start = int.Parse(range[0], CultureInfo.InvariantCulture);
            int end = range.Length > 1 ? int.Parse(range[1], CultureInfo.InvariantCulture) : start;
            int buttons = 0;
            foreach (string name in parts[1].ToUpperInvariant().Split('+'))
            {
                var match = Buttons.FirstOrDefault(x => x.name == name);
                if (match.name == null)
                    throw new FormatException($"{path}:{lineNo}: unknown button '{name}'");
                buttons |= match.bit;
            }
            entries.Add((start, end, buttons));
        }
        return frame => entries.Where(e => frame >= e.start && frame <= e.end).Aggregate(0, (acc, e) => acc | e.buttons);
    }

    // --- Plumbing ---------------------------------------------------------------------

    private static string FindRepoRoot()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "Triforge.sln")))
                return d.FullName;
        return Directory.GetCurrentDirectory();
    }

    private static Options ParseArgs(string[] args)
    {
        var o = new Options();
        for (int i = 0; i < args.Length; i++)
        {
            string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{args[i]} needs a value");
            switch (args[i])
            {
                case "--frames": o.Frames = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--input": o.Input = Next(); break;
                case "--ref": o.RefRoot = Next(); break;
                case "--assets": o.Assets = Next(); break;
                case "--continue": o.Continue = true; break;
                case "--replay": o.Replay = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--load": o.Load = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--dump-ppu": o.DumpPpuFrame = int.Parse(Next(), CultureInfo.InvariantCulture); o.DumpPpuDir = Next(); break;
                case "--custom": o.Custom = true; break;
                case "--widescreen": o.Widescreen = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--tall": o.Tall = true; break;
                case "--save-port": o.SavePort = Next(); break;
                case "--state": o.StateDir = Next(); o.StateSlot = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--peek": o.Peek.AddRange(Next().Split(',').Select(x => Convert.ToInt32(x, 16))); break;
                case "--watch-ref": o.WatchRef = Convert.ToInt32(Next(), 16); break;
                case "--watch-from": o.WatchFrom = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--random": o.RandomSeed = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--max-divergences": o.MaxDivergences = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--max-bytes": o.MaxBytes = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--video": o.Video = true; break;
                case "--trace": o.Trace = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                case "--shot": o.Shots.Add(int.Parse(Next(), CultureInfo.InvariantCulture)); break;
                case "-h": case "--help": PrintUsage(); Environment.Exit(0); break;
                default:
                    if (Triforge.LaunchArgs.IsSetting(args[i]))
                        break;   // a run's setting (--NAME=value: ZD_WATERSCAN...), read by LaunchArgs
                    throw new ArgumentException($"Unknown argument {args[i]}");
            }
        }
        return o;
    }

    private static readonly string[] kReferenceSaves =
    {
        "Chapter 1 - Zelda's Rescue.sav", "Chapter 2 - After Eastern Palace.sav", "Chapter 3 - After Desert Palace.sav",
        "Chapter 4 - After Tower of Hera.sav", "Chapter 5 - After Hyrule Castle Tower.sav", "Chapter 6 - After Dark Palace.sav",
        "Chapter 7 - After Swamp Palace.sav", "Chapter 8 - After Skull Woods.sav", "Chapter 9 - After Gargoyle's Domain.sav",
        "Chapter 10 - After Ice Palace.sav", "Chapter 11 - After Misery Mire.sav", "Chapter 12 - After Turtle Rock.sav",
        "Chapter 13 - After Ganon's Tower.sav",
    };

    /// <summary>Deterministic random play: a d-pad direction (or none) plus occasional action buttons,
    /// held for 1-40 frames. Same seed = same inputs.</summary>
    private static Func<int, int> RandomInput(int seed)
    {
        var rng = new Random(seed);
        int[] dirs = { 0, JoypadButtons.Up, JoypadButtons.Down, JoypadButtons.Left, JoypadButtons.Right,
                       JoypadButtons.Up | JoypadButtons.Left, JoypadButtons.Up | JoypadButtons.Right,
                       JoypadButtons.Down | JoypadButtons.Left, JoypadButtons.Down | JoypadButtons.Right };
        (int bit, double p)[] extras = { (JoypadButtons.A, 0.15), (JoypadButtons.B, 0.20), (JoypadButtons.Y, 0.05), (JoypadButtons.X, 0.03),
                                         (JoypadButtons.L, 0.02), (JoypadButtons.R, 0.02), (JoypadButtons.Start, 0.01), (JoypadButtons.Select, 0.005) };
        var cache = new List<int>();
        return frame =>
        {
            while (cache.Count <= frame)
            {
                int b = dirs[rng.Next(dirs.Length)];
                foreach (var (bit, p) in extras)
                    if (rng.NextDouble() < p) b |= bit;
                int hold = 1 + rng.Next(40);
                for (int i = 0; i < hold; i++) cache.Add(b);
            }
            return cache[frame];
        };
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Usage: ZeldaDiff [--frames N] [--input autotest|script.txt] [--continue] [--max-divergences N]");
        Console.WriteLine("                 [--max-bytes N] [--video] [--trace N] [--shot FRAME]...");
        Console.WriteLine("                 [--replay CHAPTER | --load CHAPTER] [--random SEED] [--peek A,B] [--watch-ref ADDR --watch-from FRAME] [--ref external/zelda3-reference] [--assets path/zelda3_assets.dat]");
    }
}
