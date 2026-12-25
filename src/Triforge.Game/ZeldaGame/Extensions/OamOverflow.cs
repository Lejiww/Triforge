using System;
using System.Collections.Generic;
using Triforge.Snes;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (the "No sprite limit" option): the game shares its 128 OAM entries out by regions (Oam_GetBufferPosition), and
/// once a region is full it hands out places in it that others have already drawn in, other ones each frame: with many
/// enemies about, their pieces blink in turn. With the option on, what is written in such a place goes to the picture's
/// extended entries (<see cref="ExtSpriteSlots.Oam"/>), drawn just behind its region's own, and the picture keeps what
/// was there before. Only the picture's copy of the OAM is put right, when it is handed to the PPU (<see cref="Upload"/>):
/// the RAM, which save states, replays and the other players share, is the same with the option on or off.
/// </summary>
public static class OamOverflow
{
    // An entry as the picture shows it, with what goes with it beside the OAM.
    private struct Shown
    {
        public ulong Entry;
        public Ppu.AreaBank Bank;
        public short TrueX;
        public int TrueXStamp, ColorsStamp;
        public ushort[] Colors;
        public byte Owner;
    }

    // (a place of the last region can reach past the 128: those entries are in no picture without the option)
    private const int kEntries = 128 + 64;
    private static readonly Shown[] s_shown = new Shown[128];
    private static readonly bool[] s_over = new bool[128];        // written over by an overflow: s_shown is its picture...
    private static readonly ulong[] s_written = new ulong[128];   // ...while the RAM still has this there
    private static readonly List<(int E, byte Order)> s_taken = new();   // the running object's places, not collected yet
    private static readonly ulong[] s_before = new ulong[kEntries];
    private static int s_object = -1;
    private static ushort[][] s_colors;

    private static ulong At(int e) => BitConverter.ToUInt32(Ram.g_ram, 0x800 + e * 4) | (ulong)(Ram.g_ram[0xa20 + e] & 3) << 32;

    /// <summary>A new frame's OAM (ClearOamBuffer): nothing written over.</summary>
    internal static void Clear()
    {
        Array.Clear(s_over);
        s_taken.Clear();
        s_object = -1;
        s_colors = null;
    }

    /// <summary>An object about to run (numbered as <see cref="OamOwners"/>'s; -1 another).</summary>
    internal static void Begin(int obj)
    {
        Collect();
        s_object = obj;
        s_colors = obj is >= 1 and <= 16 && GameHost.Enemies.HasSpriteColors ? GameHost.Enemies.ColorsOf(obj - 1) : null;
    }

    /// <summary>...and run: what it wrote in the places it got from a full region is collected.</summary>
    internal static void End()
    {
        Collect();
        s_object = -1;
        s_colors = null;
    }

    /// <summary>Oam_GetBufferPosition gives a place of a full region (<paramref name="bytes"/> from
    /// <paramref name="start"/>); the region's own entries end before entry <paramref name="order"/>.</summary>
    internal static void Take(int start, int bytes, int order)
    {
        if (!Config.Instance.NoSpriteLimits)
            return;
        int from = start >> 2, to = Math.Min(start + bytes + 3 >> 2, kEntries);
        for (int i = 0; i < s_taken.Count; i++)
            if (s_taken[i].E >= from && s_taken[i].E < to)
            {
                Collect();   // (the same object got this place already: what it wrote there first is kept too)
                break;
            }
        var ppu = ZeldaRtl.Env.ppu;
        for (int e = from; e < to; e++)
        {
            s_before[e] = At(e);
            s_taken.Add((e, (byte)order));
            if (e >= 128 || s_over[e] && s_written[e] == s_before[e])
                continue;   // (what the picture shows there is kept already)
            s_over[e] = false;
            ref var s = ref s_shown[e];
            s.Entry = s_before[e];
            s.Bank = Sprite.BankAt(e);
            s.Owner = OamOwners.Of[e];
            if (ppu == null)
                continue;
            (s.TrueX, s.TrueXStamp) = (ppu.oamTrueX[e], ppu.oamTrueXStamp[e]);
            (s.Colors, s.ColorsStamp) = (ppu.oamColors[e], ppu.oamColorsStamp[e]);
        }
    }

    private static void Collect()
    {
        if (s_taken.Count == 0)
            return;
        var ppu = ZeldaRtl.Env.ppu;
        foreach (var (e, order) in s_taken)
        {
            ulong now = At(e);
            if (now == s_before[e])
                continue;
            if (e < 128)
                (s_over[e], s_written[e]) = (true, now);
            uint entry = (uint)now;
            // (its high bits only: another's piece, gone over with the object's own - Sprite_CorrectOamEntries)
            if (entry == (uint)s_before[e] || (entry >> 8 & 0xff) == 0xf0)
                continue;
            byte high = (byte)(now >> 32);
            int x9 = (int)(entry & 0xff) | (high & 1) << 8;
            short trueX = e < 128 && ppu != null && ppu.oamTrueXStamp[e] == ppu.oamStamp && (ppu.oamTrueX[e] & 0x1ff) == x9 ? ppu.oamTrueX[e] : short.MinValue;
            int slot = s_object is >= 1 and <= 16 ? s_object - 1 : s_object >= 0 ? -2 - s_object : -1;
            ExtSpriteSlots.AddOam(entry, high, trueX, slot, s_colors?[entry >> 25 & 7], order);
        }
        s_taken.Clear();
    }

    /// <summary>With the OAM's upload to the PPU (the NMI): the entries written over as the picture shows them.</summary>
    internal static void Upload(Ppu ppu)
    {
        Collect();
        for (int e = 0; e < 128; e++)
        {
            if (!s_over[e] || At(e) != s_written[e])
                continue;   // (or drawn in since by the one it belongs to)
            ref var s = ref s_shown[e];
            ppu.oam[e * 2] = (ushort)s.Entry;
            ppu.oam[e * 2 + 1] = (ushort)(s.Entry >> 16);
            int sh = (e & 7) * 2;
            ref ushort h = ref ppu.oam[0x100 + (e >> 3)];
            h = (ushort)(h & ~(3 << sh) | (int)(s.Entry >> 32) << sh);
            ppu.oamBank[e] = s.Bank;
            (ppu.oamTrueX[e], ppu.oamTrueXStamp[e]) = (s.TrueX, s.TrueXStamp);
            (ppu.oamColors[e], ppu.oamColorsStamp[e]) = (s.Colors, s.ColorsStamp);
        }
    }

    /// <summary>The objects of the picture's entries (motion smoothing), from the RAM's (<see cref="OamOwners.Of"/>).</summary>
    public static void ShownOwners(byte[] owners)
    {
        for (int e = 0; e < 128; e++)
            if (s_over[e] && At(e) == s_written[e])
                owners[e] = s_shown[e].Owner;
    }
}
