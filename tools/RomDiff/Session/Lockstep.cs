using System;
using System.IO;
using System.Linq;
using RomDiff.Comparison;
using RomDiff.Emulation;
using RomDiff.Versions;
using Triforge;
using Triforge.Host;
using Triforge.ZeldaGame;

namespace RomDiff.Session;

/// <summary>
/// The port and the version's original ROM run in lockstep: the port's frame loop (ZeldaRtl.RunFrame) hands each
/// frame to <see cref="RunBoth"/>, which runs the ROM's frame then the port's with the same buttons, as zelda3's own
/// verification does; whenever the port resets or loads a state, <see cref="Synchronize"/> copies it into the
/// emulator through the version's memory rules.
/// </summary>
public sealed class Lockstep
{
    private readonly RomReference _rom;

    public ReferenceVersion Version { get; }
    public VersionMemory Wram { get; }
    public VersionMemory Sram { get; }

    /// <summary>The original game's WRAM (the version's layout).</summary>
    public ReadOnlySpan<byte> RomRam => _rom.Ram;
    public ReadOnlySpan<byte> RomSram => _rom.Sram;

    public Lockstep(ReferenceVersion version, string romPath, string dataPath)
    {
        Version = version;
        Wram = new VersionMemory([.. Zelda3MemoryRules.Ram, .. version.RamRules]);
        Sram = new VersionMemory(version.SramRules);

        var image = RomImage.Load(romPath);
        version.Patch(image);
        _rom = new RomReference(image, version.Frame, version.HookSites, version.HookTargets);

        StartPort(dataPath);
    }

    /// <summary>
    /// The engine started as the game starts it (GameStartup: the data, the version's code tables, the language),
    /// headless and without the port's additions, then copied into the emulator.
    /// </summary>
    private void StartPort(string dataPath)
    {
        Config.ParseConfigFile(Path.Combine(AppContext.BaseDirectory, "__no_config__.ini"));   // the defaults
        Config config = Config.Instance;
        GameFolders.UseAssets(dataPath);
        GameStartup.LoadGame(config);
        GameStartup.ConfigureGame(config);
        ZeldaRtl.g_wanted_zelda_features = 0;
        GameHost.Services = new HeadlessServices(portAdditions: false);
        ZeldaRtl.ZeldaSetupEmuCallbacks(_rom.Ram, RunBoth, Synchronize, comparesText: true);
        Synchronize();
    }

    /// <summary>
    /// Starts from a state saved by the C (zelda3's reference saves, the USA's), replaying its recorded buttons: the
    /// port loads it, writes its files' names in the version's letters and builds the version's text tables, as the
    /// game does for a save another version wrote, and both sides start from that.
    /// </summary>
    public void LoadReplay(string savePath)
    {
        ZeldaRtl.SaveLoadFile(ZeldaRtl.kSaveLoad_Replay, savePath);
        NameLanguages.ToCurrent();
        Messaging.RebuildTextTablesAfterForeignState();
        Synchronize();
    }

    public static bool Replaying => ZeldaRtl.IsReplaying;

    /// <summary>Each write of the ROM's code to this WRAM address is printed from now on.</summary>
    public void WatchRom(int wramAddress) => _rom.Watch(wramAddress);

    /// <summary>One frame of the game: the port's frame loop, which runs both; the ROM's instructions written to
    /// <paramref name="romTrace"/> when given.</summary>
    public void RunFrame(int buttons, string romTrace = null)
    {
        if (romTrace != null)
            _rom.Trace(romTrace);
        ZeldaRtl.RunFrame(buttons);
        if (romTrace != null)
            _rom.Trace(null);
    }

    private void RunBoth(ushort input, int runWhat)
    {
        _rom.RunFrame(input, runWhat);
        ZeldaRtl.RunFrameInternal(input, runWhat);
        GiveScratchLeftoversToPort();
    }

    /// <summary>The original's scratch leftovers into the port, for its next frame (<see cref="ScratchLeftovers"/>).</summary>
    private void GiveScratchLeftoversToPort()
    {
        foreach (var rule in Wram.Rules.OfType<ScratchLeftovers>())
            foreach (int a in rule.Addresses)
                Ram.g_ram[a] = _rom.Ram[a];
    }

    /// <summary>The port's whole state into the emulator (its memories in the version's layout, the PPU's).</summary>
    public void Synchronize()
    {
        Wram.ToVersion(Ram.g_ram).CopyTo(_rom.Ram, 0);
        Sram.ToVersion(ZeldaRtl.Env.sram).AsSpan(0, _rom.Sram.Length).CopyTo(_rom.Sram);
        var ppu = ZeldaRtl.Env.ppu;
        ppu.vram.CopyTo(_rom.Vram);
        ppu.cgram.CopyTo(_rom.Cgram);
        ppu.oam.CopyTo(_rom.Oam);
        _rom.Synced(gameStarted: Ram.animated_tile_data_src != 0);
    }
}
