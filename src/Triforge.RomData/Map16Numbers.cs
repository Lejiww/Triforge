using System;
using System.Collections.Generic;
using System.IO;

namespace Triforge.RomData;

/// <summary>
/// The overworld's 16x16 tiles of a version that moved a few of them (the France one: nine), back to the USA's numbers:
/// the game's code names some tiles by their number (a door opening, a rock lifted...), so the data must number them as
/// the USA's. The tiles themselves (kMap16ToMap8: their four 8x8 tiles; kSomeTileAttr: what they are) take the USA's
/// places, the 32x32 tiles' references to them (kMap32ToMap16_*) follow; the version's own tiles take the places of
/// the USA's ones it lacks.
/// </summary>
internal static class Map16Numbers
{
    public const int Count = 3752;

    /// <summary>For each USA number, the version's own (its ranges the other way): the game reads it where its code
    /// uses a tile's number as a value (VersionTables kMap16ToOwnNumber).</summary>
    public static byte[] UsaToOwn(IReadOnlyList<(int From, int To, int Count)> ranges)
    {
        var own = new ushort[Count];
        for (int u = 0; u < Count; u++)
            own[u] = (ushort)u;
        foreach (var (from, to, n) in ranges)
            for (int k = 0; k < n; k++)
                own[to + k] = (ushort)(from + k);
        var bytes = new byte[Count * 2];
        Buffer.BlockCopy(own, 0, bytes, 0, bytes.Length);
        return bytes;
    }

    public static void ToUsa(AssetFile assets, IReadOnlyList<(int From, int To, int Count)> ranges)
    {
        // P: the version's number -> the USA's; Q: the USA's -> the version's
        var p = new int[Count];
        var q = new int[Count];
        Array.Fill(p, -1);
        Array.Fill(q, -1);
        foreach (var (from, to, n) in ranges)
            for (int k = 0; k < n; k++)
            {
                if (p[from + k] != -1 || q[to + k] != -1)
                    throw new InvalidDataException("The tiles' new numbers overlap.");
                p[from + k] = to + k;
                q[to + k] = from + k;
            }
        if (Array.IndexOf(p, -1) >= 0 || Array.IndexOf(q, -1) >= 0)
            throw new InvalidDataException("The tiles' new numbers leave some out.");

        byte[] map8 = assets.Get("kMap16ToMap8");
        var newMap8 = (byte[])map8.Clone();
        for (int u = 0; u < Count; u++)
            Buffer.BlockCopy(map8, q[u] * 8, newMap8, u * 8, 8);
        assets.Replace("kMap16ToMap8", newMap8);

        byte[] attr = assets.Get("kSomeTileAttr");
        var newAttr = (byte[])attr.Clone();
        for (int u = 0; u < Count && u < attr.Length; u++)
            newAttr[u] = attr[q[u]];
        assets.Replace("kSomeTileAttr", newAttr);

        for (int j = 0; j < 4; j++)
        {
            string name = "kMap32ToMap16_" + j;
            byte[] t = (byte[])assets.Get(name).Clone();
            for (int i = 0; i + 6 <= t.Length; i += 6)
            {
                int[] v =
                {
                    t[i + 0] | (t[i + 4] >> 4) << 8,
                    t[i + 1] | (t[i + 4] & 0xf) << 8,
                    t[i + 2] | (t[i + 5] >> 4) << 8,
                    t[i + 3] | (t[i + 5] & 0xf) << 8,
                };
                for (int k = 0; k < 4; k++)
                    if (v[k] < Count)
                        v[k] = p[v[k]];
                t[i + 0] = (byte)v[0]; t[i + 1] = (byte)v[1]; t[i + 2] = (byte)v[2]; t[i + 3] = (byte)v[3];
                t[i + 4] = (byte)((v[0] >> 8) << 4 | (v[1] >> 8));
                t[i + 5] = (byte)((v[2] >> 8) << 4 | (v[3] >> 8));
            }
            assets.Replace(name, t);
        }
    }
}
