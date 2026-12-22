using System;
using System.IO;
using Triforge.Snes;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port addition: a moment of the game kept for its picture only (the options' previews of the HD effects, made by a
/// run of the game of its own): the PPU and the DMA whole (every field, not the few a save state keeps: the game
/// writes the others again each frame), the RAM and the port additions' state. <see cref="Draw"/> puts that moment in
/// place of the game's for the time of a drawing, then the game's own back as it was: nothing of the game changes
/// (no frame runs, no sound, no hook, the key log untouched). The C has none of this.
/// </summary>
public sealed class ScenePicture
{
    private const int kMagic = 0x43535446;   // "TFSC"
    private const int kVersion = 1;

    private byte[] _ppu, _dma, _ram, _port;
    private Ppu _scenePpu;
    private Dma _sceneDma;
    private byte[] _liveRam;

    /// <summary>The picture's size in Super Nintendo pixels when the moment was kept (256 and the side space, 224 or 240 lines).</summary>
    public int Width { get; private set; }
    /// <summary>See <see cref="Width"/>.</summary>
    public int Height { get; private set; }

    /// <summary>The game's moment now (its picture <paramref name="width"/> x <paramref name="height"/>).</summary>
    public static ScenePicture Capture(int width, int height)
    {
        var env = ZeldaRtl.Env;
        var buffer = env.ppu.renderBuffer;
        env.ppu.renderBuffer = null;   // (the picture drawn last: not the moment's)
        try
        {
            return new ScenePicture
            {
                Width = width, Height = height,
                _ppu = PortState.CaptureObject(env.ppu), _dma = PortState.CaptureObject(env.dma),
                _ram = (byte[])env.ram.Clone(), _port = PortState.Capture() ?? Array.Empty<byte>(),
            };
        }
        finally { env.ppu.renderBuffer = buffer; }
    }

    // The build the moment was kept with: the fields written by reflection are this build's own.
    private static Guid Build => typeof(ScenePicture).Assembly.ManifestModule.ModuleVersionId;

    /// <summary>The moment as bytes (a file of the player's saves).</summary>
    public byte[] ToBytes()
    {
        var ms = new MemoryStream();
        var w = new BinaryWriter(ms);
        w.Write(kMagic);
        w.Write(kVersion);
        w.Write(Build.ToByteArray());
        w.Write(Width);
        w.Write(Height);
        foreach (var b in new[] { _ppu, _dma, _ram, _port })
        {
            w.Write(b.Length);
            w.Write(b);
        }
        w.Flush();
        return ms.ToArray();
    }

    /// <summary>A moment read back, or null when it is not one of this build's (made again then).</summary>
    public static ScenePicture FromBytes(byte[] data)
    {
        try
        {
            var r = new BinaryReader(new MemoryStream(data));
            if (r.ReadInt32() != kMagic || r.ReadInt32() != kVersion || new Guid(r.ReadBytes(16)) != Build)
                return null;
            var s = new ScenePicture { Width = r.ReadInt32(), Height = r.ReadInt32() };
            byte[] Next() => r.ReadBytes(r.ReadInt32());
            (s._ppu, s._dma, s._ram, s._port) = (Next(), Next(), Next(), Next());
            return s._ram.Length == ZeldaRtl.Env.ram.Length ? s : null;
        }
        catch (Exception ex) when (ex is IOException or EndOfStreamException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>
    /// <paramref name="draw"/> run with this moment in place of the game's (the PPU, the DMA, the RAM, the port's
    /// state), then the game's own put back whatever happens. The moment is taken afresh from its bytes each time (a
    /// drawing changes the PPU's and the DMA's working state).
    /// </summary>
    public void Draw(Action draw)
    {
        var env = ZeldaRtl.Env;
        _scenePpu ??= new Ppu();
        _sceneDma ??= new Dma();
        PortState.RestoreObject(_scenePpu, _ppu);
        PortState.RestoreObject(_sceneDma, _dma);
        int n = env.ram.Length;
        _liveRam ??= new byte[n];
        Buffer.BlockCopy(env.ram, 0, _liveRam, 0, n);
        byte[] livePort = PortState.Capture();
        var (ppu, dma, vram) = (env.ppu, env.dma, env.vram);
        try
        {
            env.ppu = _scenePpu;
            env.dma = _sceneDma;
            env.vram = _scenePpu.vram;
            Buffer.BlockCopy(_ram, 0, env.ram, 0, n);
            if (_port.Length != 0)
                PortState.Restore(_port);   // (after the PPU: what it reaches of it is the scene's)
            draw();
        }
        finally
        {
            env.ppu = ppu;
            env.dma = dma;
            env.vram = vram;
            Buffer.BlockCopy(_liveRam, 0, env.ram, 0, n);
            PortState.Restore(livePort);
        }
    }
}
