using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Triforge.Music;

/// <summary>
/// .flac, decoded here (no library: the Mac builds need managed code): the stream info, the Vorbis comments
/// (LOOPSTART), and frames of constant, verbatim, fixed and LPC subframes with Rice-coded residuals and the stereo
/// decorrelations. The file is read whole (a track: a few tens of MB); seeking goes back to the nearest frame decoded
/// before (or the start) and decodes forward.
/// </summary>
internal sealed class FlacSource : MusicSource
{
    private readonly byte[] _d;
    private readonly int _firstFrame, _bps;
    private int _byte, _bit;                  // bit reader: byte position, bits used in it
    private int[][] _block = Array.Empty<int[]>();
    private int _blockSize, _blockPos;
    private long _pos;                        // frames handed out
    private long _blockStart;                 // frame number of the block in _block
    private readonly SortedList<long, int> _seen = new();   // frame number -> byte offset of frames decoded
    private readonly long _total;

    public FlacSource(string path)
    {
        _d = File.ReadAllBytes(path);
        if (_d.Length < 42 || Encoding.ASCII.GetString(_d, 0, 4) != "fLaC")
            throw new InvalidDataException("not a .flac file");
        int p = 4;
        bool last = false;
        while (!last)
        {
            last = (_d[p] & 0x80) != 0;
            int type = _d[p] & 0x7f, len = _d[p + 1] << 16 | _d[p + 2] << 8 | _d[p + 3];
            p += 4;
            if (type == 0)
            {
                SampleRate = _d[p + 10] << 12 | _d[p + 11] << 4 | _d[p + 12] >> 4;
                Channels = ((_d[p + 12] >> 1) & 7) + 1;
                _bps = ((_d[p + 12] & 1) << 4 | _d[p + 13] >> 4) + 1;
                _total = (long)(_d[p + 13] & 15) << 32 | (long)_d[p + 14] << 24 | (long)_d[p + 15] << 16 | (long)_d[p + 16] << 8 | _d[p + 17];
            }
            else if (type == 4)
                LoopStart = LoopTag(k => Comment(p, len, k));
            p += len;
        }
        _firstFrame = p;
        _byte = p;
        _seen[0] = p;
        if (_total > 0 && LoopStart >= _total)
            LoopStart = -1;
    }

    // A Vorbis comment ("KEY=value", key case-insensitive) of the metadata block at p.
    private string Comment(int p, int len, string key)
    {
        int end = p + len;
        int vendor = BitConverter.ToInt32(_d, p);
        p += 4 + vendor;
        int count = BitConverter.ToInt32(_d, p);
        p += 4;
        for (int i = 0; i < count && p + 4 <= end; i++)
        {
            int l = BitConverter.ToInt32(_d, p);
            string s = Encoding.UTF8.GetString(_d, p + 4, Math.Min(l, end - p - 4));
            p += 4 + l;
            int eq = s.IndexOf('=');
            if (eq > 0 && s[..eq].Equals(key, StringComparison.OrdinalIgnoreCase))
                return s[(eq + 1)..];
        }
        return null;
    }

    public override long Position => _pos;

    public override int Read(float[] dst, int frames)
    {
        int n = 0;
        float scale = 1f / (1L << (_bps - 1));
        while (n < frames)
        {
            if (_blockPos >= _blockSize)
            {
                _blockStart += _blockSize;
                if (!DecodeFrame())
                    break;
                continue;
            }
            int take = Math.Min(frames - n, _blockSize - _blockPos);
            for (int i = 0; i < take; i++)
                for (int c = 0; c < Channels; c++)
                    dst[(n + i) * Channels + c] = _block[c][_blockPos + i] * scale;
            _blockPos += take;
            n += take;
        }
        _pos += n;
        return n;
    }

    public override void Seek(long frame)
    {
        // the nearest frame known at or before it, then forward
        int i = _seen.Count - 1;
        while (i > 0 && _seen.Keys[i] > frame)
            i--;
        _byte = _seen.Values[i];
        _bit = 0;
        _blockStart = _seen.Keys[i];
        _blockSize = _blockPos = 0;
        _pos = _blockStart;
        var skip = new float[4096 * Channels];
        while (_pos < frame && Read(skip, (int)Math.Min(4096, frame - _pos)) > 0) { }
    }

    // ---------------------------------------------------------------- frames

    private bool DecodeFrame()
    {
        // find the sync code (frames start byte-aligned)
        _bit = 0;
        while (_byte + 1 < _d.Length && !(_d[_byte] == 0xff && (_d[_byte + 1] & 0xfe) == 0xf8))
            _byte++;
        if (_byte + 4 >= _d.Length)
            return false;
        int frameStart = _byte;
        if (!_seen.ContainsKey(_blockStart))
            _seen[_blockStart] = frameStart;
        Bits(16);
        int bsCode = (int)Bits(4), srCode = (int)Bits(4), chan = (int)Bits(4), ssCode = (int)Bits(3);
        Bits(1);
        // the frame / sample number, UTF-8 style
        uint first = (uint)Bits(8);
        int extra = first < 0x80 ? 0 : first < 0xe0 ? 1 : first < 0xf0 ? 2 : first < 0xf8 ? 3 : first < 0xfc ? 4 : first < 0xfe ? 5 : 6;
        for (int i = 0; i < extra; i++)
            Bits(8);
        int size = bsCode switch
        {
            1 => 192,
            >= 2 and <= 5 => 576 << (bsCode - 2),
            6 => (int)Bits(8) + 1,
            7 => (int)Bits(16) + 1,
            >= 8 => 256 << (bsCode - 8),
            _ => 0,
        };
        if (srCode == 12) Bits(8); else if (srCode is 13 or 14) Bits(16);
        Bits(8);   // header CRC-8
        if (size == 0)
            return false;
        int bps = ssCode switch { 1 => 8, 2 => 12, 4 => 16, 5 => 20, 6 => 24, 7 => 32, _ => _bps };
        int channels = chan < 8 ? chan + 1 : 2;
        if (_block.Length != channels || _block[0].Length < size)
        {
            _block = new int[channels][];
            for (int c = 0; c < channels; c++)
                _block[c] = new int[Math.Max(size, 4608)];
        }
        for (int c = 0; c < channels; c++)
        {
            // the side channel has one bit more
            int b = bps + ((chan == 8 && c == 1) || (chan == 9 && c == 0) || (chan == 10 && c == 1) ? 1 : 0);
            Subframe(_block[c], size, b);
        }
        switch (chan)
        {
            case 8:   // left, side
                for (int i = 0; i < size; i++) _block[1][i] = _block[0][i] - _block[1][i];
                break;
            case 9:   // side, right
                for (int i = 0; i < size; i++) _block[0][i] += _block[1][i];
                break;
            case 10:  // mid, side
                for (int i = 0; i < size; i++)
                {
                    long mid = (long)_block[0][i] << 1 | (_block[1][i] & 1L), side = _block[1][i];
                    _block[0][i] = (int)((mid + side) >> 1);
                    _block[1][i] = (int)((mid - side) >> 1);
                }
                break;
        }
        if (_bit != 0) { _byte++; _bit = 0; }
        _byte += 2;   // frame CRC-16
        _blockSize = size;
        _blockPos = 0;
        return true;
    }

    private void Subframe(int[] s, int n, int bps)
    {
        Bits(1);
        int type = (int)Bits(6);
        int wasted = 0;
        if (Bits(1) == 1)
        {
            wasted = 1;
            while (Bits(1) == 0)
                wasted++;
            bps -= wasted;
        }
        if (type == 0)
        {
            int v = SBits(bps);
            Array.Fill(s, v, 0, n);
        }
        else if (type == 1)
        {
            for (int i = 0; i < n; i++)
                s[i] = SBits(bps);
        }
        else if (type is >= 8 and <= 12)
        {
            int order = type - 8;
            for (int i = 0; i < order; i++)
                s[i] = SBits(bps);
            Residual(s, n, order);
            for (int i = order; i < n; i++)
                s[i] += order switch
                {
                    0 => 0,
                    1 => s[i - 1],
                    2 => 2 * s[i - 1] - s[i - 2],
                    3 => 3 * s[i - 1] - 3 * s[i - 2] + s[i - 3],
                    _ => 4 * s[i - 1] - 6 * s[i - 2] + 4 * s[i - 3] - s[i - 4],
                };
        }
        else if (type >= 32)
        {
            int order = type - 31;
            for (int i = 0; i < order; i++)
                s[i] = SBits(bps);
            int precision = (int)Bits(4) + 1;
            int shift = SBits(5);
            var coef = new int[order];
            for (int i = 0; i < order; i++)
                coef[i] = SBits(precision);
            Residual(s, n, order);
            for (int i = order; i < n; i++)
            {
                long sum = 0;
                for (int j = 0; j < order; j++)
                    sum += (long)coef[j] * s[i - 1 - j];
                s[i] += (int)(sum >> shift);
            }
        }
        else
            throw new InvalidDataException("bad FLAC subframe");
        if (wasted > 0)
            for (int i = 0; i < n; i++)
                s[i] <<= wasted;
    }

    // The residual (Rice partitions) into s[order..n].
    private void Residual(int[] s, int n, int order)
    {
        int method = (int)Bits(2);
        int paramBits = method == 0 ? 4 : 5, escape = method == 0 ? 15 : 31;
        int partOrder = (int)Bits(4);
        int parts = 1 << partOrder, i = order;
        for (int part = 0; part < parts; part++)
        {
            int count = (n >> partOrder) - (part == 0 ? order : 0);
            int param = (int)Bits(paramBits);
            if (param == escape)
            {
                int raw = (int)Bits(5);
                for (int k = 0; k < count; k++)
                    s[i++] = raw == 0 ? 0 : SBits(raw);
                continue;
            }
            for (int k = 0; k < count; k++)
            {
                uint q = 0;
                while (Bits(1) == 0)
                    q++;
                uint v = q << param | (uint)Bits(param);
                s[i++] = (int)(v >> 1) ^ -(int)(v & 1);
            }
        }
    }

    private ulong Bits(int n)
    {
        ulong v = 0;
        while (n > 0)
        {
            if (_byte >= _d.Length)
                throw new EndOfStreamException();
            int avail = 8 - _bit, take = Math.Min(avail, n);
            int b = (_d[_byte] >> (avail - take)) & ((1 << take) - 1);
            v = v << take | (uint)b;
            _bit += take;
            n -= take;
            if (_bit == 8) { _bit = 0; _byte++; }
        }
        return v;
    }

    private int SBits(int n)
    {
        if (n == 0)
            return 0;
        long v = (long)Bits(n);
        return (int)(v << (64 - n) >> (64 - n));
    }
}
