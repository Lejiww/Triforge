using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Triforge.ZeldaGame;

/// <summary>
/// Dynamically resizable byte array, equivalent to the C ByteArray struct.
/// </summary>
public class ByteArray
{
    public byte[] data;
    public int size;
    public int capacity;

    public ByteArray()
    {
        data = null;
        size = 0;
        capacity = 0;
    }
}

/// <summary>
/// Utility functions ported from util.c / util.h.
/// C strings that the C splits in place are C# strings; |s| ref parameters play the role of char **s.
/// </summary>
public static partial class Util
{
    public static string NextDelim(ref string s, char sep)
    {
        string r = s;
        if (r != null)
        {
            int i = 0;
            while (i < r.Length && (r[i] == ' ' || r[i] == '\t'))
                i++;
            r = r.Substring(i);
            int t = r.IndexOf(sep);
            s = t >= 0 ? r.Substring(t + 1) : null;
            if (t >= 0)
                r = r.Substring(0, t);
        }
        return r;
    }

    private static int ToLower(int a)
    {
        return a + (a >= 'A' && a <= 'Z' ? 1 : 0) * 32;
    }

    // C string read: index past the end is the terminating 0.
    private static int CharAt(string s, int i) => i < s.Length ? s[i] : 0;

    public static bool StringEqualsNoCase(string a, string b)
    {
        for (int i = 0; ; i++)
        {
            int aa = ToLower(CharAt(a, i)), bb = ToLower(CharAt(b, i));
            if (aa != bb)
                return false;
            if (aa == 0)
                return true;
        }
    }

    public static string StringStartsWithNoCase(string a, string b)
    {
        for (int i = 0; ; i++)
        {
            int aa = ToLower(CharAt(a, i)), bb = ToLower(CharAt(b, i));
            if (bb == 0)
                return a.Substring(i);
            if (aa != bb)
                return null;
        }
    }

    public static byte[] ReadWholeFile(string name, out int length)
    {
        length = 0;
        FileStream f;
        try { f = File.OpenRead(name); } catch (Exception) { return null; }
        using (f)
        {
            int size = (int)f.Length;
            byte[] buffer = new byte[size + 1];
            // Always zero terminate so this function can be used also for strings.
            buffer[size] = 0;
            if (f.ReadAtLeast(buffer.AsSpan(0, size), size, false) != size)
                TypeHelpers.Die("fread failed");
            length = size;
            return buffer;
        }
    }

    public static byte[] ReadWholeFile(string name) => ReadWholeFile(name, out _);

    public static string NextLineStripComments(ref string s)
    {
        string p = s;
        if (p == null)
            return null;
        // find end of line
        int eol = p.IndexOf('\n');
        s = eol >= 0 ? p.Substring(eol + 1) : null;
        eol = eol >= 0 ? eol : p.Length;
        // strip comments
        int comment = p.IndexOf('#', 0, eol);
        eol = comment >= 0 ? comment : eol;
        // strip trailing whitespace
        while (eol > 0 && (p[eol - 1] == '\r' || p[eol - 1] == ' ' || p[eol - 1] == '\t'))
            eol--;
        p = p.Substring(0, eol);
        // strip leading whitespace
        int i = 0;
        while (i < p.Length && (p[i] == ' ' || p[i] == '\t'))
            i++;
        return p.Substring(i);
    }

    // Return the next possibly quoted string, space separated, or the empty string
    public static string NextPossiblyQuotedString(ref string s)
    {
        string str = s;
        int r = 0, t;
        while (CharAt(str, r) == ' ' || CharAt(str, r) == '\t')
            r++;
        if (CharAt(str, r) == '"')
        {
            for (t = ++r; CharAt(str, t) != 0 && CharAt(str, t) != '"'; t++) ;
        }
        else
        {
            for (t = r; CharAt(str, t) != 0 && CharAt(str, t) != ' ' && CharAt(str, t) != '\t'; t++) ;
        }
        string result = str.Substring(r, t - r);
        if (CharAt(str, t) != 0) t++;
        while (CharAt(str, t) == ' ' || CharAt(str, t) == '\t')
            t++;
        s = str.Substring(t);
        return result;
    }

    public static string ReplaceFilenameWithNewPath(string old_path, string new_path)
    {
        int olen = old_path.Length;
        while (olen != 0 && old_path[olen - 1] != '/' && old_path[olen - 1] != '\\')
            olen--;
        return old_path.Substring(0, olen) + new_path;
    }

    // Returns the value (or null if there is no '='); |p| is cut down to the key.
    public static string SplitKeyValue(ref string p)
    {
        int equals = p.IndexOf('=');
        if (equals < 0)
            return null;
        int kr = equals;
        while (kr > 0 && (p[kr - 1] == ' ' || p[kr - 1] == '\t'))
            kr--;
        int v = equals + 1;
        while (CharAt(p, v) == ' ' || CharAt(p, v) == '\t')
            v++;
        string value = p.Substring(v);
        p = p.Substring(0, kr);
        return value;
    }

    public static string SkipPrefix(string big, string little)
    {
        int i = 0;
        for (; i < little.Length; i++)
        {
            if (little[i] != CharAt(big, i))
                return null;
        }
        return big.Substring(i);
    }

    public static void StrSet(ref string rv, string s)
    {
        string news = s;
        rv = news;
    }

    // C: vsnprintf into a 4096-byte buffer; callers pass an already formatted (interpolated) string.
    public static string StrFmt(string formatted)
    {
        int n = formatted.Length;
        if (n < 0 || n >= 4096) TypeHelpers.Die("vsnprintf failed");
        return formatted;
    }

    public static void ByteArray_Resize(ByteArray arr, int new_size)
    {
        arr.size = new_size;
        if (new_size > arr.capacity)
        {
            int minsize = arr.capacity + (arr.capacity >> 1) + 8;
            arr.capacity = new_size < minsize ? minsize : new_size;
            byte[] data = arr.data;
            Array.Resize(ref data, arr.capacity);
            arr.data = data;
        }
    }

    public static void ByteArray_Destroy(ByteArray arr)
    {
        arr.data = null;
    }

    public static void ByteArray_AppendData(ByteArray arr, byte[] data, int offset, int data_size)
    {
        ByteArray_Resize(arr, arr.size + data_size);
        Array.Copy(data, offset, arr.data, arr.size - data_size, data_size);
    }

    public static void ByteArray_AppendByte(ByteArray arr, byte v)
    {
        ByteArray_Resize(arr, arr.size + 1);
        arr.data[arr.size - 1] = v;
    }

    // ---- BPS Patching ----

    private const uint CRC32_POLYNOMIAL = 0xEDB88320;

    private static uint crc32(byte[] data, int offset, int length)
    {
        uint crc = 0xFFFFFFFF;
        for (int i = 0; i < length; i++)
        {
            crc ^= data[offset + i];
            for (int j = 0; j < 8; j++)
                crc = (crc >> 1) ^ ((crc & 1) * CRC32_POLYNOMIAL);
        }
        return crc ^ 0xFFFFFFFF;
    }

    private static ulong BpsDecodeInt(byte[] src, ref int pos)
    {
        ulong data = 0;
        ulong shift = 1;
        while (true)
        {
            byte x = src[pos++];
            data += (ulong)(x & 0x7f) * shift;
            if ((x & 0x80) != 0) break;
            shift <<= 7;
            data += shift;
        }
        return data;
    }

    /// <summary>
    /// Applies a BPS patch to source data.
    /// </summary>
    public static byte[] ApplyBps(byte[] src, byte[] bps)
    {
        int bpsSize = bps.Length;
        int bpsEndOff = bpsSize - 12;

        if (bpsSize < 16) return null;
        if (bps[0] != (byte)'B' || bps[1] != (byte)'P' || bps[2] != (byte)'S' || bps[3] != (byte)'1')
            return null;

        if (crc32(src, 0, src.Length) != BitConverter.ToUInt32(bps, bpsEndOff))
            return null;
        if (crc32(bps, 0, bpsSize - 4) != BitConverter.ToUInt32(bps, bpsEndOff + 8))
            return null;

        int bpsPos = 4;
        uint srcSize = (uint)BpsDecodeInt(bps, ref bpsPos);
        uint dstSize = (uint)BpsDecodeInt(bps, ref bpsPos);
        uint metaSize = (uint)BpsDecodeInt(bps, ref bpsPos);
        bpsPos += (int)metaSize; // skip metadata

        if (srcSize != src.Length)
            return null;

        byte[] dst = new byte[dstSize];
        uint outputOffset = 0;
        uint sourceRelativeOffset = 0;
        uint targetRelativeOffset = 0;

        while (bpsPos < bpsEndOff)
        {
            uint cmd = (uint)BpsDecodeInt(bps, ref bpsPos);
            uint length = (cmd >> 2) + 1;

            switch (cmd & 3)
            {
                case 0: // SourceRead
                    while (length-- > 0)
                    {
                        dst[outputOffset] = src[outputOffset];
                        outputOffset++;
                    }
                    break;

                case 1: // TargetRead
                    while (length-- > 0)
                        dst[outputOffset++] = bps[bpsPos++];
                    break;

                case 2: // SourceCopy
                {
                    uint data2 = (uint)BpsDecodeInt(bps, ref bpsPos);
                    sourceRelativeOffset += ((data2 & 1) != 0 ? (uint)(-(int)(data2 >> 1)) : (data2 >> 1));
                    while (length-- > 0)
                        dst[outputOffset++] = src[sourceRelativeOffset++];
                    break;
                }

                case 3: // TargetCopy
                {
                    uint data3 = (uint)BpsDecodeInt(bps, ref bpsPos);
                    targetRelativeOffset += ((data3 & 1) != 0 ? (uint)(-(int)(data3 >> 1)) : (data3 >> 1));
                    while (length-- > 0)
                        dst[outputOffset++] = dst[targetRelativeOffset++];
                    break;
                }
            }
        }

        if (dstSize != outputOffset)
            return null;
        if (crc32(dst, 0, (int)dstSize) != BitConverter.ToUInt32(bps, bpsEndOff + 4))
            return null;

        return dst;
    }

    // ---- Helper functions from misc.h (inlined) ----

    /// <summary>
    /// Finds the index of a byte value in an array, searching from the end.
    /// Returns -1 if not found.
    /// </summary>
    public static int FindInByteArray(byte[] data, byte lookfor, int size)
    {
        for (int i = size - 1; i >= 0; i--)
            if (data[i] == lookfor)
                return i;
        return -1;
    }

    /// <summary>
    /// Finds the index of a byte value in the RAM array starting at an offset.
    /// </summary>
    public static int FindInByteArray(byte[] data, int offset, byte lookfor, int size)
    {
        for (int i = size - 1; i >= 0; i--)
            if (data[offset + i] == lookfor)
                return i;
        return -1;
    }

    /// <summary>
    /// Finds the index of a ushort value in a uint16 array within a byte buffer.
    /// </summary>
    public static int FindInWordArray(byte[] data, int offset, ushort lookfor, int count)
    {
        for (int i = count - 1; i >= 0; i--)
            if (BitConverter.ToUInt16(data, offset + i * 2) == lookfor)
                return i;
        return -1;
    }
}
