using System;
using System.Collections.Generic;

namespace Triforge.RomData;

/// <summary>The game's compression as the asset tool reads it (util.py, decomp).</summary>
internal static class Decompress
{
    /// <summary>The data compressed at ea; compLen: how many bytes of the ROM it took.</summary>
    public static byte[] Run(Func<int, byte> rb, int ea, bool offsetIsBe, out int compLen)
    {
        var result = new List<byte>();
        int start = ea;
        int p = ea;
        byte Next()
        {
            byte r = rb(p);
            p += 1;
            if ((p & 0xffff) == 0)
                p += 0x8000;
            return r;
        }
        while (true)
        {
            int b = Next();
            if (b == 0xff)
            {
                compLen = (p - start) & 0x7fff;
                return result.ToArray();
            }
            int lx, cmd;
            if ((b & 0xe0) != 0xe0)
            {
                lx = b & 0x1f;
                cmd = b & 0xe0;
            }
            else
            {
                cmd = (b << 3) & 0xe0;
                lx = ((b & 3) << 8) | Next();
            }
            lx += 1;
            if (cmd == 0x00)   // 000 - literal
            {
                while (lx-- > 0)
                    result.Add(Next());
            }
            else if ((cmd & 0x80) != 0)   // 1xx - copy
            {
                int offs = Next() << 8;
                offs |= Next();
                if (!offsetIsBe)
                    offs = ((offs >> 8) | (offs << 8)) & 0xffff;
                while (lx-- > 0)
                    result.Add(result[offs++]);
            }
            else if ((cmd & 0x40) == 0)   // 00x - memset
            {
                byte v = Next();
                while (lx-- > 0)
                    result.Add(v);
            }
            else if ((cmd & 0x20) == 0)   // 010 - memset16
            {
                byte b1 = Next(), b2 = Next();
                while (lx > 0)
                {
                    result.Add(b1);
                    if (lx == 1)
                        break;
                    result.Add(b2);
                    lx -= 2;
                }
            }
            else   // 011 - incr
            {
                int v = Next();
                while (lx-- > 0)
                {
                    result.Add((byte)v);
                    v = (v + 1) & 0xff;
                }
            }
        }
    }

    public static byte[] Run(Rom rom, int ea, bool offsetIsBe, out int compLen) => Run(rom.GetByte, ea, offsetIsBe, out compLen);
}
