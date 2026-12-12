using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Triforge.Music;

/// <summary>
/// A music file read as it plays (host, for the music packs): interleaved float samples at the file's own rate, a
/// loop point when the file has one. Formats: MSU-1 .pcm, zelda3's .opuz, .ogg (Vorbis), .opus, .mp3, .wav, .flac.
/// </summary>
public abstract class MusicSource : IDisposable
{
    public int Channels { get; protected set; } = 2;
    public int SampleRate { get; protected set; } = 44100;
    /// <summary>The frame to go back to at the end (the file's loop point), -1 when the file has none.</summary>
    public long LoopStart { get; protected set; } = -1;
    /// <summary>The file loops by itself (zelda3's .opuz ranges): Read returns 0 only when it is over for good.</summary>
    public bool LoopsItself { get; protected set; }
    /// <summary>Frames read since the start (for resuming).</summary>
    public abstract long Position { get; }

    /// <summary>Up to <paramref name="frames"/> frames into dst (interleaved); 0: the end.</summary>
    public abstract int Read(float[] dst, int frames);
    /// <summary>Goes to a frame from the start.</summary>
    public abstract void Seek(long frame);
    public virtual void Dispose() { }

    /// <summary>The extensions read, in the order a pack prefers them when a track has several files.</summary>
    public static readonly string[] Extensions = { ".pcm", ".opuz", ".flac", ".ogg", ".opus", ".wav", ".mp3" };

    /// <summary>Opens a music file by its extension; throws on a missing file or a format error.</summary>
    public static MusicSource Open(string path) => Path.GetExtension(path).ToLowerInvariant() switch
    {
        ".pcm" => new PcmSource(path),
        ".opuz" => new OpuzSource(path),
        ".ogg" => new VorbisSource(path),
        ".opus" => new OpusOggSource(path),
        ".mp3" => new Mp3Source(path),
        ".wav" => new WavSource(path),
        ".flac" => new FlacSource(path),
        _ => throw new InvalidDataException($"unknown music format: {path}"),
    };

    // The loop point of the game-music convention: LOOPSTART (frames), in Vorbis comments / tags.
    protected static long LoopTag(Func<string, string> tag)
    {
        string v = tag("LOOPSTART") ?? tag("LOOP_START") ?? tag("loopstart");
        return long.TryParse(v?.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out long f) && f >= 0 ? f : -1;
    }
}

/// <summary>MSU-1 .pcm: "MSU1", the loop frame, then 44.1 kHz 16-bit stereo.</summary>
internal sealed class PcmSource : MusicSource
{
    private readonly FileStream _f;
    private readonly byte[] _raw = new byte[4096 * 4];
    private long _pos;
    private readonly long _frames;

    public PcmSource(string path)
    {
        _f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16);
        var h = new byte[8];
        if (_f.Read(h, 0, 8) != 8 || BitConverter.ToUInt32(h, 0) != 0x3155534d)
            throw new InvalidDataException("not an MSU-1 .pcm file");
        _frames = (_f.Length - 8) / 4;
        LoopStart = BitConverter.ToUInt32(h, 4);
        if (LoopStart >= _frames)
            LoopStart = 0;
    }

    public override long Position => _pos;

    public override int Read(float[] dst, int frames)
    {
        int n = (int)Math.Min(Math.Min(frames, _raw.Length / 4), _frames - _pos);
        if (n <= 0)
            return 0;
        n = _f.Read(_raw, 0, n * 4) / 4;
        for (int i = 0; i < n * 2; i++)
            dst[i] = BitConverter.ToInt16(_raw, i * 2) / 32768f;
        _pos += n;
        return n;
    }

    public override void Seek(long frame)
    {
        _pos = Math.Clamp(frame, 0, _frames);
        _f.Seek(8 + _pos * 4, SeekOrigin.Begin);
    }

    public override void Dispose() => _f.Dispose();
}

/// <summary>.ogg (Vorbis), through NVorbis; loop point from the LOOPSTART comment.</summary>
internal sealed class VorbisSource : MusicSource
{
    private readonly NVorbis.VorbisReader _r;

    public VorbisSource(string path)
    {
        _r = new NVorbis.VorbisReader(path);
        Channels = _r.Channels;
        SampleRate = _r.SampleRate;
        LoopStart = LoopTag(k => _r.Tags.GetTagSingle(k, true) is { Length: > 0 } v ? v : null);
    }

    public override long Position => _r.SamplePosition;
    public override int Read(float[] dst, int frames) => _r.ReadSamples(dst, 0, frames * Channels) / Channels;
    public override void Seek(long frame) => _r.SeekTo(frame);
    public override void Dispose() => _r.Dispose();
}

/// <summary>
/// .mp3, through NLayer (no loop point: the whole file loops). Gapless: the LAME tag's encoder delay (plus the
/// decoder's 529 samples, as NLayer outputs them) is skipped and its padding cut, so a loop has no gap.
/// </summary>
internal sealed class Mp3Source : MusicSource
{
    private readonly NLayer.MpegFile _r;
    private readonly int _skip;     // samples before the music
    private readonly long _length;  // the music's frames (-1: up to the end of the file)
    private long _pos;

    public Mp3Source(string path)
    {
        (_skip, _length) = LameGapless(path);
        _r = new NLayer.MpegFile(path);
        Channels = _r.Channels;
        SampleRate = _r.SampleRate;
        Seek(0);
    }

    public override long Position => _pos;

    public override int Read(float[] dst, int frames)
    {
        if (_length >= 0)
            frames = (int)Math.Min(frames, _length - _pos);
        if (frames <= 0)
            return 0;
        int n = _r.ReadSamples(dst, 0, frames * Channels) / Channels;
        _pos += n;
        return n;
    }

    public override void Seek(long frame)
    {
        _r.Time = TimeSpan.Zero;
        var skip = new float[4096 * Channels];
        long left = _skip + frame;
        while (left > 0)
        {
            int n = _r.ReadSamples(skip, 0, (int)Math.Min(4096, left) * Channels) / Channels;
            if (n == 0)
                break;
            left -= n;
        }
        _pos = frame;
    }

    // The Xing / Info frame's LAME extension: encoder delay and padding (12 bits each) -> (samples to skip, length).
    private static (int skip, long length) LameGapless(string path)
    {
        var b = new byte[4096];
        int len;
        using (var f = File.OpenRead(path))
            len = f.Read(b, 0, b.Length);
        int p = 0;
        if (len > 10 && b[0] == 'I' && b[1] == 'D' && b[2] == '3')
            p = 10 + (b[6] << 21 | b[7] << 14 | b[8] << 7 | b[9]);   // skip an ID3v2 tag (read only the start here)
        if (p + 200 > len)
        {
            using var f = File.OpenRead(path);
            f.Seek(p, SeekOrigin.Begin);
            len = f.Read(b, 0, b.Length);
            p = 0;
        }
        for (int i = p; i + 120 < len; i++)
        {
            bool xing = b[i] == 'X' && b[i + 1] == 'i' && b[i + 2] == 'n' && b[i + 3] == 'g';
            bool info = b[i] == 'I' && b[i + 1] == 'n' && b[i + 2] == 'f' && b[i + 3] == 'o';
            if (!xing && !info)
                continue;
            int flags = b[i + 7], q = i + 8;
            long frames = -1;
            if ((flags & 1) != 0) { frames = b[q] << 24 | b[q + 1] << 16 | b[q + 2] << 8 | b[q + 3]; q += 4; }
            if ((flags & 2) != 0) q += 4;
            if ((flags & 4) != 0) q += 100;
            if ((flags & 8) != 0) q += 4;
            // the LAME extension ("LAME", or "Lavc" / "Lavf" from ffmpeg's encoder, same layout)
            string enc = Encoding.ASCII.GetString(b, q, 4);
            if (q + 24 > len || enc is not ("LAME" or "Lavc" or "Lavf"))
                return (529, -1);
            int delay = b[q + 21] << 4 | b[q + 22] >> 4, padding = (b[q + 22] & 15) << 8 | b[q + 23];
            return (delay + 529, frames > 0 ? frames * 1152 - delay - padding : -1);
        }
        return (0, -1);
    }

    public override void Dispose() => _r.Dispose();
}

/// <summary>.opus (Ogg Opus), through Concentus; 48 kHz; loop point from the LOOPSTART tag. Seeking reopens the file
/// and decodes forward (the Ogg reader's own seek does not come back from the end).</summary>
internal sealed class OpusOggSource : MusicSource
{
    private readonly string _path;
    private FileStream _f;
    private Concentus.Oggfile.OpusOggReadStream _r;
    private short[] _packet = Array.Empty<short>();
    private int _packetPos;
    private long _pos;
    private readonly int _preSkip;   // OpusHead's pre-skip: samples at the start that are not the music
    private long _length = -1;       // the music's frames: the last granule position less the pre-skip (-1: unknown)

    public OpusOggSource(string path)
    {
        _path = path;
        _preSkip = ReadPreSkip(path);
        Concentus.OpusCodecFactory.AttemptToUseNativeLibrary = false;
        OpenAtStart();
        Channels = 2;
        SampleRate = 48000;
        var tags = _r.Tags?.Fields;
        LoopStart = LoopTag(k => tags != null && tags.TryGetValue(k, out var v) ? v : null);
        if (_r.GranuleCount > _preSkip)
            _length = _r.GranuleCount - _preSkip;   // the last page's padding is not the music
        if (_length > 0 && LoopStart >= _length)
            LoopStart = -1;
    }

    private void OpenAtStart()
    {
        _f?.Dispose();
        _f = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16);
        _r = new Concentus.Oggfile.OpusOggReadStream(Concentus.OpusCodecFactory.CreateDecoder(48000, 2), _f);
        _packet = Array.Empty<short>();
        _packetPos = 0;
        _pos = 0;
        // the reader does not apply the pre-skip: drop those samples here
        var skip = new float[4096 * 2];
        int left = _preSkip;
        while (left > 0)
        {
            int n = Read(skip, Math.Min(4096, left));
            if (n == 0)
                break;
            left -= n;
        }
        _pos = 0;
    }

    private static int ReadPreSkip(string path)
    {
        var head = new byte[512];
        int len;
        using (var f = File.OpenRead(path))
            len = f.Read(head, 0, head.Length);
        for (int i = 0; i + 12 <= len; i++)
            if (head[i] == 'O' && Encoding.ASCII.GetString(head, i, 8) == "OpusHead")
                return BitConverter.ToUInt16(head, i + 10);
        return 0;
    }

    public override long Position => _pos;

    public override int Read(float[] dst, int frames)
    {
        if (_length >= 0)
            frames = (int)Math.Min(frames, _length - _pos);
        int n = 0;
        while (n < frames)
        {
            if (_packetPos >= _packet.Length)
            {
                if (!_r.HasNextPacket)
                    break;
                _packet = _r.DecodeNextPacket() ?? Array.Empty<short>();
                _packetPos = 0;
                if (_packet.Length == 0 && !_r.HasNextPacket)
                    break;
                continue;
            }
            int take = Math.Min(frames - n, (_packet.Length - _packetPos) / 2);
            for (int i = 0; i < take * 2; i++)
                dst[n * 2 + i] = _packet[_packetPos + i] / 32768f;
            _packetPos += take * 2;
            n += take;
        }
        _pos += n;
        return n;
    }

    public override void Seek(long frame)
    {
        OpenAtStart();
        var skip = new float[4096 * 2];
        while (_pos < frame && Read(skip, (int)Math.Min(4096, frame - _pos)) > 0) { }
    }

    public override void Dispose() => _f?.Dispose();
}

/// <summary>.wav: PCM 8 / 16 / 24 / 32-bit or 32-bit float; loop point from a smpl chunk.</summary>
internal sealed class WavSource : MusicSource
{
    private readonly FileStream _f;
    private readonly long _data, _frames;
    private readonly int _bits, _block;
    private readonly bool _float;
    private readonly byte[] _raw;
    private long _pos;

    public WavSource(string path)
    {
        _f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16);
        var br = new BinaryReader(_f, Encoding.ASCII, true);
        if (new string(br.ReadChars(4)) != "RIFF")
            throw new InvalidDataException("not a .wav file");
        br.ReadUInt32();
        if (new string(br.ReadChars(4)) != "WAVE")
            throw new InvalidDataException("not a .wav file");
        long dataLen = 0;
        int format = 0;
        while (_f.Position + 8 <= _f.Length)
        {
            string id = new string(br.ReadChars(4));
            uint len = br.ReadUInt32();
            long next = _f.Position + len + (len & 1);
            if (id == "fmt ")
            {
                format = br.ReadUInt16();
                Channels = br.ReadUInt16();
                SampleRate = (int)br.ReadUInt32();
                br.ReadUInt32();
                _block = br.ReadUInt16();
                _bits = br.ReadUInt16();
                if (format == 0xfffe && len >= 26)   // WAVE_FORMAT_EXTENSIBLE: the sub format's first word
                {
                    br.ReadUInt16(); br.ReadUInt16(); br.ReadUInt32();
                    format = br.ReadUInt16();
                }
            }
            else if (id == "smpl" && len >= 36 + 24)
            {
                _f.Seek(28, SeekOrigin.Current);
                uint loops = br.ReadUInt32();
                br.ReadUInt32();
                if (loops > 0)
                {
                    br.ReadUInt32(); br.ReadUInt32();
                    LoopStart = br.ReadUInt32();
                }
            }
            else if (id == "data")
            {
                _data = _f.Position;
                dataLen = len;
            }
            _f.Seek(next, SeekOrigin.Begin);
        }
        _float = format == 3;
        if (_data == 0 || Channels is < 1 or > 8 || !(format == 1 && _bits is 8 or 16 or 24 or 32 || _float && _bits == 32))
            throw new InvalidDataException("unsupported .wav format");
        _frames = Math.Min(dataLen, _f.Length - _data) / _block;
        _raw = new byte[4096 * _block];
        if (LoopStart >= _frames)
            LoopStart = -1;
        _f.Seek(_data, SeekOrigin.Begin);
    }

    public override long Position => _pos;

    public override int Read(float[] dst, int frames)
    {
        int n = (int)Math.Min(Math.Min(frames, 4096), _frames - _pos);
        if (n <= 0)
            return 0;
        n = _f.Read(_raw, 0, n * _block) / _block;
        int bytes = _bits / 8;
        for (int i = 0; i < n * Channels; i++)
        {
            int o = i * bytes;
            dst[i] = _float ? BitConverter.ToSingle(_raw, o)
                : _bits switch
                {
                    8 => (_raw[o] - 128) / 128f,
                    16 => BitConverter.ToInt16(_raw, o) / 32768f,
                    24 => (_raw[o] << 8 | _raw[o + 1] << 16 | _raw[o + 2] << 24) / 2147483648f,
                    _ => BitConverter.ToInt32(_raw, o) / 2147483648f,
                };
        }
        _pos += n;
        return n;
    }

    public override void Seek(long frame)
    {
        _pos = Math.Clamp(frame, 0, _frames);
        _f.Seek(_data + _pos * _block, SeekOrigin.Begin);
    }

    public override void Dispose() => _f.Dispose();
}

/// <summary>
/// zelda3's .opuz (other/msu/encode_opus.py; audio.c's MsuPlayer opus branch): "OPUZ", a version, then entries of
/// (file offset, samples to play, pre-skip + flags 0x4000 repeat-here / 0x8000 then-repeat) and Opus packets of 960
/// stereo samples at 48 kHz (a 2-byte size whose top bit means "the TOC byte 0xFC is left out"). It loops by itself.
/// </summary>
internal sealed class OpuzSource : MusicSource
{
    private readonly FileStream _f;
    private readonly Concentus.IOpusDecoder _dec;
    private readonly byte[] _packetData = new byte[2 + 1276];
    private readonly short[] _pcm = new short[960 * 2];
    private uint _samplesUntilRepeat;
    private int _preskip, _rangeCur = 8, _rangeRepeat, _bufPos, _bufEnd;
    private long _pos;

    public OpuzSource(string path)
    {
        Concentus.OpusCodecFactory.AttemptToUseNativeLibrary = false;
        _f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16);
        var h = new byte[4];
        if (_f.Read(h, 0, 4) != 4 || Encoding.ASCII.GetString(h) != "OPUZ")
            throw new InvalidDataException("not an .opuz file");
        _dec = Concentus.OpusCodecFactory.CreateDecoder(48000, 2);
        Channels = 2;
        SampleRate = 48000;
        LoopsItself = true;
    }

    public override long Position => _pos;

    public override int Read(float[] dst, int frames)
    {
        int n = 0;
        while (n < frames)
        {
            if (_bufPos >= _bufEnd && !Refill())
                break;
            int take = Math.Min(frames - n, _bufEnd - _bufPos);
            for (int i = 0; i < take * 2; i++)
                dst[n * 2 + i] = _pcm[_bufPos * 2 + i] / 32768f;
            _bufPos += take;
            n += take;
        }
        _pos += n;
        return n;
    }

    // MsuPlayer_Mix's opus branch: the next packet's samples into _pcm[_bufPos.._bufEnd]; false at the end.
    private bool Refill()
    {
        if (_samplesUntilRepeat == 0)
        {
            if (_rangeCur == 0)
                return false;   // finished playing
            _dec.ResetState();
            _f.Seek(_rangeCur, SeekOrigin.Begin);
            var e = new byte[10];
            if (_f.Read(e, 0, 10) != 10)
                return false;
            uint fileOffs = BitConverter.ToUInt32(e, 0);
            _samplesUntilRepeat = BitConverter.ToUInt32(e, 4);
            int preskip = BitConverter.ToUInt16(e, 8);
            _preskip = preskip & 0x3fff;
            if ((preskip & 0x4000) != 0)
                _rangeRepeat = _rangeCur;
            _rangeCur = (preskip & 0x8000) != 0 ? _rangeRepeat : _rangeCur + 10;
            _f.Seek(fileOffs, SeekOrigin.Begin);
            if (_samplesUntilRepeat == 0)
                return false;
        }
        for (;;)
        {
            if (_f.Read(_packetData, 0, 2) != 2)
                return false;
            int word = BitConverter.ToUInt16(_packetData, 0);
            int size = word & 0x7fff, toc = word >> 15;
            if (size > 1275 || _f.Read(_packetData, 2, size) != size)
                return false;
            _packetData[1] = 0xfc;
            int r = _dec.Decode(new ReadOnlySpan<byte>(_packetData, 2 - toc, size + toc), _pcm, 960, false);
            if (r <= 0)
                return false;
            if (r > _preskip)
            {
                _bufPos = _preskip;
                _bufEnd = (int)Math.Min(r, _preskip + _samplesUntilRepeat);
                _samplesUntilRepeat -= (uint)(_bufEnd - _bufPos);
                _preskip = 0;
                return true;
            }
            _preskip -= r;
        }
    }

    // Back to the start (the ranges from the first), then forward to the frame.
    public override void Seek(long frame)
    {
        _rangeCur = 8;
        _rangeRepeat = 0;
        _samplesUntilRepeat = 0;
        _bufPos = _bufEnd = 0;
        _pos = 0;
        var skip = new float[4096 * 2];
        while (_pos < frame && Read(skip, (int)Math.Min(4096, frame - _pos)) > 0) { }
    }

    public override void Dispose() => _f.Dispose();
}
