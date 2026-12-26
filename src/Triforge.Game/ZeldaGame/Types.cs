using System;
using System.Runtime.InteropServices;

namespace Triforge.ZeldaGame;

public static class TypeConstants
{
    public const bool kEnableLargeScreen = true;
    public const int kPpuExtraLeftRight = kEnableLargeScreen ? 96 : 0;

#if DEBUG
    public const int kDebugFlag = 1;
#else
    public const int kDebugFlag = 0;
#endif
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct Point16U
{
    public ushort x, y;

    public Point16U(ushort x, ushort y)
    {
        this.x = x;
        this.y = y;
    }
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct PointU8
{
    public byte x, y;

    public PointU8(byte x, byte y)
    {
        this.x = x;
        this.y = y;
    }
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct Pair16U
{
    public ushort a, b;

    public Pair16U(ushort a, ushort b)
    {
        this.a = a;
        this.b = b;
    }
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct PairU8
{
    public byte a, b;

    public PairU8(byte a, byte b)
    {
        this.a = a;
        this.b = b;
    }
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct ProjectSpeedRet
{
    public byte x, y;
    public byte xdiff, ydiff;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct OamEnt
{
    public byte x, y, charnum, flags;

    public OamEnt(byte x, byte y, byte charnum, byte flags)
    {
        this.x = x;
        this.y = y;
        this.charnum = charnum;
        this.flags = flags;
    }
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct OamEntSigned
{
    public sbyte x, y;
    public byte charnum, flags;
}

public struct MemBlk
{
    public byte[] ptr;
    public int offset;
    public int size;

    public MemBlk(byte[] ptr, int offset, int size)
    {
        this.ptr = ptr;
        this.offset = offset;
        this.size = size;
    }

    public bool IsNull => ptr == null || size == 0;

    public byte this[int i]
    {
        get => ptr[offset + i];
        set => ptr[offset + i] = value;
    }

    public static MemBlk Null => new MemBlk(null, 0, 0);
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct MovableBlockData
{
    public ushort room;
    public ushort tilemap;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct RoomBounds
{
    public ushort a0, b0, a1, b1;

    public ushort this[int i]
    {
        get
        {
            return i switch
            {
                0 => a0,
                1 => b0,
                2 => a1,
                3 => b1,
                _ => throw new IndexOutOfRangeException()
            };
        }
        set
        {
            switch (i)
            {
                case 0: a0 = value; break;
                case 1: b0 = value; break;
                case 2: a1 = value; break;
                case 3: b1 = value; break;
                default: throw new IndexOutOfRangeException();
            }
        }
    }
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct OwScrollVars
{
    public ushort ystart, yend, xstart, xend;
}

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct MirrorHdmaVars
{
    public ushort var0;
    public ushort var1_0, var1_1;
    public ushort var3_0, var3_1;
    public ushort var5;
    public ushort var6;
    public ushort var7;
    public ushort var8;
    public ushort var9;
    public ushort var10;
    public ushort var11;
    public ushort pad;
    public byte ctr2, ctr;
}

public struct UploadVram_Row
{
    public ushort[] col; // 32 entries

    public static UploadVram_Row Create()
    {
        return new UploadVram_Row { col = new ushort[32] };
    }
}

public struct UploadVram_32x32
{
    public UploadVram_Row[] row; // 32 entries

    public static UploadVram_32x32 Create()
    {
        var result = new UploadVram_32x32 { row = new UploadVram_Row[32] };
        for (int i = 0; i < 32; i++)
            result.row[i] = UploadVram_Row.Create();
        return result;
    }
}

public static class TypeHelpers
{
    public static bool Sign8(int x) => (x & 0x80) != 0;
    public static bool Sign16(int x) => (x & 0x8000) != 0;

    public static ushort Abs16(ushort t) => Sign16(t) ? (ushort)(-(short)t) : t;
    public static byte Abs8(byte t) => Sign8(t) ? (byte)(-(sbyte)t) : t;

    public static int IntMin(int a, int b) => a < b ? a : b;
    public static int IntMax(int a, int b) => a > b ? a : b;
    public static uint UintMin(uint a, uint b) => a < b ? a : b;
    public static uint UintMax(uint a, uint b) => a > b ? a : b;

    public static ushort Swap16(ushort v) => (ushort)((v << 8) | (v >> 8));

    public static int XY(int x, int y) => y * 64 + x;

    public static uint Load24(byte[] data, int offset)
    {
        return (uint)(data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16));
    }

    public static byte BYTE(byte[] ram, int offset) => ram[offset];
    public static byte HIBYTE(byte[] ram, int offset) => ram[offset + 1];
    public static ushort WORD(byte[] ram, int offset) => BitConverter.ToUInt16(ram, offset);
    public static uint DWORD(byte[] ram, int offset) => BitConverter.ToUInt32(ram, offset);

    public static void Die(string error)
    {
        throw new Exception(error);
    }

    public static MemBlk FindIndexInMemblk(MemBlk data, int i)
    {
        if (data.size < 2)
            return MemBlk.Null;

        int end = data.size - 2;
        int leftOff, rightOff;
        ushort mx = BitConverter.ToUInt16(data.ptr, data.offset + end);

        if (mx < 8192)
        {
            if (i > mx || mx * 2 > end)
                return MemBlk.Null;
            leftOff = (i == 0) ? mx * 2 : mx * 2 + BitConverter.ToUInt16(data.ptr, data.offset + i * 2 - 2);
            rightOff = (i == mx) ? end : mx * 2 + BitConverter.ToUInt16(data.ptr, data.offset + i * 2);
        }
        else
        {
            mx -= 8192;
            if (i > mx || mx * 4 > end)
                return MemBlk.Null;
            leftOff = (i == 0) ? mx * 4 : mx * 4 + (int)BitConverter.ToUInt32(data.ptr, data.offset + i * 4 - 4);
            rightOff = (i == mx) ? end : mx * 4 + (int)BitConverter.ToUInt32(data.ptr, data.offset + i * 4);
        }

        if (leftOff > rightOff || rightOff > end)
            return MemBlk.Null;

        return new MemBlk(data.ptr, data.offset + leftOff, rightOff - leftOff);
    }
}

// Player state constants
public static class PlayerState
{
    public const byte Ground = 0;
    public const byte FallingIntoHole = 1;
    public const byte RecoilWall = 2;
    public const byte SpinAttacking = 3;
    public const byte Swimming = 4;
    public const byte TurtleRock = 5;
    public const byte RecoilOther = 6;
    public const byte Electrocution = 7;
    public const byte Ether = 8;
    public const byte Bombos = 9;
    public const byte Quake = 10;
    public const byte FallOfLeftRightLedge = 12;
    public const byte JumpOffLedgeDiag = 14;
    public const byte StartDash = 17;
    public const byte StopDash = 18;
    public const byte Hookshot = 19;
    public const byte Mirror = 20;
    public const byte HoldUpItem = 21;
    public const byte AsleepInBed = 22;
    public const byte PermaBunny = 23;
    public const byte ReceivingEther = 25;
    public const byte ReceivingBombos = 26;
    public const byte OpeningDesertPalace = 27;
    public const byte TempBunny = 28;
    public const byte PullForRupees = 29;
    public const byte SpinAttackMotion = 30;
}

/// <summary>
/// Provides indexed byte access into g_ram at a fixed offset, matching C's (uint8*)(g_ram+offset) pattern.
/// </summary>
public class RamByteArray
{
    private readonly byte[] _ram;
    private readonly int _offset;

    public RamByteArray(byte[] ram, int offset) { _ram = ram; _offset = offset; }

    public byte this[int index]
    {
        get => _ram[_offset + index];
        set => _ram[_offset + index] = value;
    }
}

/// <summary>
/// Provides indexed ushort access into g_ram at a fixed offset, matching C's (uint16*)(g_ram+offset) pattern.
/// </summary>
/// <summary>
/// Port: a WRAM word table indexed by room id (sprite_where_in_room: 0x800 words). Rooms past it (the mods' rooms
/// 0x800 and up) keep their word in <see cref="Ext"/>; the game's rooms read and write WRAM exactly like the C.
/// </summary>
public sealed class RoomUshortArray
{
    private readonly byte[] _ram;
    private readonly int _offset, _count;
    public readonly System.Collections.Generic.Dictionary<int, ushort> Ext = new();

    public RoomUshortArray(byte[] ram, int offset, int count) { _ram = ram; _offset = offset; _count = count; }

    public ushort this[int index]
    {
        get => index < _count || RoomStore.IsGameRoom(index) ? BitConverter.ToUInt16(_ram, _offset + index * 2)
             : Ext.TryGetValue(index, out ushort v) ? v : (ushort)0;
        set
        {
            if (index < _count || RoomStore.IsGameRoom(index))
                BitConverter.GetBytes(value).CopyTo(_ram, _offset + index * 2);
            else if (value != 0)
                Ext[index] = value;
            else
                Ext.Remove(index);
        }
    }
}

public class RamUshortArray
{
    private readonly byte[] _ram;
    private readonly int _offset;

    public RamUshortArray(byte[] ram, int offset) { _ram = ram; _offset = offset; }

    public ushort this[int index]
    {
        get => BitConverter.ToUInt16(_ram, _offset + index * 2);
        set => BitConverter.GetBytes(value).CopyTo(_ram, _offset + index * 2);
    }
}

/// <summary>
/// Port (PC limits lifted): a per-sprite-slot array. Slots 0-15 are the game's, in g_ram as on the Super Nintendo.
/// Slots 16 to 16 + <see cref="ExtSpriteSlots.Count"/> - 1 exist only once mods spawned extra sprites; they live
/// outside g_ram, so the game's own sprites, the RAM and the save states stay exactly as in the original. Any other
/// index (the game sometimes reads past its 16 slots, e.g. a spawn with parent 0xFF) reads g_ram like the C does.
/// </summary>
public sealed class SpriteByteArray
{
    private readonly byte[] _ram;
    private readonly int _offset;
    internal byte[] Ext = System.Array.Empty<byte>();

    public SpriteByteArray(byte[] ram, int offset) { _ram = ram; _offset = offset; ExtSpriteSlots.Register(this); }

    public byte this[int index]
    {
        get => (uint)(index - 16) < (uint)Ext.Length ? Ext[index - 16] : _ram[_offset + index];
        set { if ((uint)(index - 16) < (uint)Ext.Length) Ext[index - 16] = value; else _ram[_offset + index] = value; }
    }
}

/// <summary>The word version of <see cref="SpriteByteArray"/>.</summary>
public sealed class SpriteUshortArray
{
    private readonly byte[] _ram;
    private readonly int _offset;
    internal ushort[] Ext = System.Array.Empty<ushort>();

    public SpriteUshortArray(byte[] ram, int offset) { _ram = ram; _offset = offset; ExtSpriteSlots.Register(this); }

    public ushort this[int index]
    {
        get => (uint)(index - 16) < (uint)Ext.Length ? Ext[index - 16] : BitConverter.ToUInt16(_ram, _offset + index * 2);
        set
        {
            if ((uint)(index - 16) < (uint)Ext.Length) Ext[index - 16] = value;
            else BitConverter.GetBytes(value).CopyTo(_ram, _offset + index * 2);
        }
    }
}

/// <summary>
/// Port (PC limits lifted): extra slots past the game's for a family of per-slot arrays (ancillae from 10, garnish
/// from 30). Index below <see cref="First"/> reads and writes g_ram exactly like the C (neighbouring RAM included);
/// the extra slots exist only once a mod raised the limit (<see cref="Ensure"/>), outside g_ram, so the game's RAM
/// and save states stay the original's.
/// </summary>
public sealed class ExtSlotGroup
{
    private readonly System.Collections.Generic.List<SlotByteArray> _arrays = new();
    public readonly int First;
    /// <summary>Number of extra slots (0: the game's slots only).</summary>
    public int Count { get; private set; }
    /// <summary>The slot index past the last one.</summary>
    public int End => First + Count;

    public ExtSlotGroup(int first) { First = first; }

    internal void Register(SlotByteArray a) => _arrays.Add(a);

    /// <summary>Grows the extra slots to <paramref name="count"/> (contents kept); never shrinks.</summary>
    public void Ensure(int count)
    {
        if (count <= Count)
            return;
        foreach (var a in _arrays) System.Array.Resize(ref a.Ext, count);
        Count = count;
    }

    /// <summary>Empties every extra slot.</summary>
    public void Clear()
    {
        foreach (var a in _arrays) System.Array.Clear(a.Ext);
    }

    /// <summary>Copies every per-slot byte of slot <paramref name="from"/> into slot <paramref name="to"/> (any slots).</summary>
    public void CopySlot(int from, int to)
    {
        foreach (var a in _arrays) a[to] = a[from];
    }

    /// <summary>The extra slots' bytes (every array in turn), for a save state.</summary>
    public byte[] Snapshot()
    {
        var o = new System.IO.MemoryStream();
        var w = new System.IO.BinaryWriter(o);
        w.Write(Count);
        w.Write(_arrays.Count);
        foreach (var a in _arrays) w.Write(a.Ext);
        return o.ToArray();
    }

    /// <summary>Puts back a <see cref="Snapshot"/>; false (slots emptied) when it does not fit this build.</summary>
    public bool Restore(byte[] data)
    {
        var r = new System.IO.BinaryReader(new System.IO.MemoryStream(data));
        int count = r.ReadInt32();
        if (r.ReadInt32() != _arrays.Count || count < 0)
        {
            Clear();
            return false;
        }
        Ensure(count);
        Clear();
        foreach (var a in _arrays) r.Read(a.Ext, 0, count);
        return true;
    }
}

/// <summary>A per-slot byte array of an <see cref="ExtSlotGroup"/> (g_ram below its First, extra slots past it).</summary>
public sealed class SlotByteArray
{
    private readonly byte[] _ram;
    private readonly int _offset, _first;
    internal byte[] Ext = System.Array.Empty<byte>();

    public SlotByteArray(byte[] ram, int offset, ExtSlotGroup group)
    {
        _ram = ram;
        _offset = offset;
        _first = group.First;
        group.Register(this);
    }

    public byte this[int index]
    {
        get => (uint)(index - _first) < (uint)Ext.Length ? Ext[index - _first] : _ram[_offset + index];
        set { if ((uint)(index - _first) < (uint)Ext.Length) Ext[index - _first] = value; else _ram[_offset + index] = value; }
    }
}

/// <summary>Port: the extra ancilla slots (10 and up) and garnish slots (30 and up).</summary>
public static class ExtAncillaSlots
{
    public static readonly ExtSlotGroup Ancillae = new(10);
    public static readonly ExtSlotGroup Garnish = new(30);
    /// <summary>Slots a mod allows in all (Game.Limits.MaxAncillae / MaxGarnish): the game's 10 / 30 unless raised.</summary>
    public static int MaxAncillae = 10, MaxGarnish = 30;

    /// <summary>A free extra ancilla slot when a mod raised the limit, else -1 (the game's own search failed).</summary>
    public static int FreeAncilla()
    {
        if (MaxAncillae <= Ancillae.First)
            return -1;
        Ancillae.Ensure(MaxAncillae - Ancillae.First);
        for (int k = Ancillae.First; k < MaxAncillae; k++)
            if (Ram.ancilla_type[k] == 0)
                return k;
        return -1;
    }

    /// <summary>A free extra garnish slot when a mod raised the limit, else -1.</summary>
    public static int FreeGarnish()
    {
        if (MaxGarnish <= Garnish.First)
            return -1;
        Garnish.Ensure(MaxGarnish - Garnish.First);
        for (int k = Garnish.First; k < MaxGarnish; k++)
            if (Ram.garnish_type[k] == 0)
                return k;
        return -1;
    }

    /// <summary>Empties both (new game, game loaded, reset).</summary>
    public static void Clear()
    {
        Ancillae.Clear();
        Garnish.Clear();
    }
}

/// <summary>Port: the extra sprite slots (16 and up) shared by every <see cref="SpriteByteArray"/>.</summary>
public static class ExtSpriteSlots
{
    private static readonly System.Collections.Generic.List<SpriteByteArray> s_bytes = new();
    private static readonly System.Collections.Generic.List<SpriteUshortArray> s_words = new();

    /// <summary>Number of extra slots (0: the game has its 16 slots only, exactly as the original).</summary>
    public static int Count { get; private set; }

    /// <summary>First extra slot index.</summary>
    public const int First = 16;
    /// <summary>The last slot there is: 15, the game's own, with no extra one.</summary>
    public static int Last => First + Count - 1;

    /// <summary>Runs an active mod's sprite of an extra slot (state 9), set by the mod layer.</summary>
    public static System.Action<int> ActiveRoutine;

    /// <summary>1: the extra slot holds one of the game's sprite types, run by the game's own code.</summary>
    public static readonly SpriteByteArray IsGame = new(new byte[16], 0);

    // ---- Extended OAM ----
    // The sprites of the extra slots draw into these OAM entries instead of the game's 128: each slot's entries
    // are written in a scratch part of the OAM buffer, then moved here (ExtOamTake), and the PPU draws them after
    // the game's ones, with no count or per-line limit.

    /// <summary>The open world: each extended entry's area bank (null: the video memory's sprite set), with <see cref="Oam"/>.</summary>
    public static readonly System.Collections.Generic.List<Triforge.Snes.Ppu.AreaBank> OamBank = new();
    /// <summary>The bank of the extra slot running now (OpenWorld.SpriteBank), null for the others.</summary>
    public static Triforge.Snes.Ppu.AreaBank CurrentBank;

    /// <summary>OAM entries of this frame: the 4 bytes of an entry and its 2 high bits (x bit 8, size).</summary>
    public static readonly System.Collections.Generic.List<(uint entry, byte high)> Oam = new();
    /// <summary>Each <see cref="Oam"/> entry's whole x on the screen (wide view, Oam.RecordTrueX), short.MinValue when not known.</summary>
    public static readonly System.Collections.Generic.List<short> OamTrueX = new();
    /// <summary>Each <see cref="Oam"/> entry's sprite slot, -1 when another object's, -2 - n when object n of <see cref="OamOwners"/> (motion smoothing).</summary>
    public static readonly System.Collections.Generic.List<int> OamSlot = new();
    /// <summary>The game's entry each <see cref="Oam"/> entry is drawn before (<see cref="OamOverflow"/>), in this order; the extra slots' at the end of the region their object draws in, as the game's own.</summary>
    public static readonly System.Collections.Generic.List<byte> OamOrder = new();
    /// <summary>Each <see cref="Oam"/> entry's own colors (a sprite carrying its palette, as Ppu.oamColors), else null.</summary>
    public static readonly System.Collections.Generic.List<ushort[]> OamColors = new();
    private static readonly byte[] s_oamSave = new byte[0x80], s_oamExtSave = new byte[0x20];
    // the whole x the game's own entries had noted, put back with them (the slot's entries are written over them)
    private static readonly short[] s_trueXSave = new short[0x20];
    private static readonly int[] s_trueXStampSave = new int[0x20];
    private static int s_oamBytes;
    private static readonly byte[] s_orders = new byte[0x20];   // each entry's OamOrder

    /// <summary>Sprite_TimersAndOam for an extra slot: its entries go to the start of the buffer, kept aside, to be drawn
    /// before the game's entry <paramref name="order"/> (its region's end: in front of Link or behind him as in the game).</summary>
    public static void ExtOamBegin(int bytes, byte order)
    {
        System.Array.Fill(s_orders, order);
        s_oamBytes = System.Math.Min(bytes, 0x80);
        System.Array.Copy(Ram.g_ram, 0x800, s_oamSave, 0, s_oamBytes);
        System.Array.Copy(Ram.g_ram, 0xa20, s_oamExtSave, 0, s_oamBytes >> 2);
        if (ZeldaRtl.Env.ppu is { } ppu)
        {
            System.Array.Copy(ppu.oamTrueX, s_trueXSave, s_oamBytes >> 2);
            System.Array.Copy(ppu.oamTrueXStamp, s_trueXStampSave, s_oamBytes >> 2);
        }
        for (int i = 0; i < s_oamBytes; i += 4)
            Ram.g_ram[0x800 + i + 1] = 0xf0;   // unused entries stay hidden
        Ram.oam_cur_ptr = 0x800;
        Ram.oam_ext_cur_ptr = 0xa20;
    }

    /// <summary>After the slot ran: its entries move to <see cref="Oam"/> and the buffer is put back.</summary>
    public static void ExtOamEnd(int slot = -1)
    {
        if (s_oamBytes == 0)
            return;
        var ppu = ZeldaRtl.Env.ppu;
        for (int i = 0; i < s_oamBytes; i += 4)
            if (Ram.g_ram[0x800 + i + 1] != 0xf0)
            {
                byte high = (byte)(Ram.g_ram[0xa20 + (i >> 2)] & 3);
                int e = i >> 2, x9 = Ram.g_ram[0x800 + i] | (high & 1) << 8;
                AddOam(System.BitConverter.ToUInt32(Ram.g_ram, 0x800 + i), high,
                    ppu != null && ppu.oamTrueXStamp[e] == ppu.oamStamp && (ppu.oamTrueX[e] & 0x1ff) == x9 ? ppu.oamTrueX[e] : short.MinValue, slot, null, s_orders[e]);
            }
        System.Array.Copy(s_oamSave, 0, Ram.g_ram, 0x800, s_oamBytes);
        System.Array.Copy(s_oamExtSave, 0, Ram.g_ram, 0xa20, s_oamBytes >> 2);
        if (ppu != null)
        {
            System.Array.Copy(s_trueXSave, ppu.oamTrueX, s_oamBytes >> 2);
            System.Array.Copy(s_trueXStampSave, ppu.oamTrueXStamp, s_oamBytes >> 2);
        }
        s_oamBytes = 0;
    }

    /// <summary>One more <see cref="Oam"/> entry, with the running slot's bank, behind those drawn at the same place.</summary>
    internal static void AddOam(uint entry, byte high, short trueX, int slot, ushort[] colors, byte order)
    {
        int at = Oam.Count;
        while (at > 0 && OamOrder[at - 1] > order)
            at--;
        Oam.Insert(at, (entry, high));
        OamBank.Insert(at, CurrentBank);
        OamTrueX.Insert(at, trueX);
        OamSlot.Insert(at, slot);
        OamColors.Insert(at, colors);
        OamOrder.Insert(at, order);
    }

    /// <summary>A new frame's OAM: none.</summary>
    internal static void ClearOam()
    {
        Oam.Clear();
        OamBank.Clear();
        OamTrueX.Clear();
        OamSlot.Clear();
        OamColors.Clear();
        OamOrder.Clear();
    }

    // ---- Scratch OAM for an extra ancilla / garnish slot ----
    // Their routines take their OAM entries through Oam_GetBufferPosition (regions A-F) as they go: while one runs,
    // every allocation is handed out in the scratch part instead, the game's regions untouched.

    /// <summary>True while an extra ancilla or garnish slot runs (Oam_GetBufferPosition gives scratch entries).</summary>
    public static bool OamScratch { get; private set; }
    private static int s_scratchPos;

    public static void ScratchBegin()
    {
        ExtOamBegin(0x80, 128);
        OamScratch = true;
        s_scratchPos = 0;
    }

    public static void ScratchEnd()
    {
        OamScratch = false;
        ExtOamEnd();
    }

    /// <summary>The next <paramref name="bytes"/> of the scratch part (its start again when full), from 0x800,
    /// drawn before the game's entry <paramref name="order"/>.</summary>
    public static int ScratchTake(int bytes, byte order)
    {
        if (s_scratchPos + bytes > 0x80)
            s_scratchPos = 0;
        int p = s_scratchPos;
        s_scratchPos += bytes;
        for (int e = p >> 2; e < p + bytes + 3 >> 2 && e < s_orders.Length; e++)
            s_orders[e] = order;
        return p;
    }

    internal static void Register(SpriteByteArray a) => s_bytes.Add(a);
    internal static void Register(SpriteUshortArray a) => s_words.Add(a);

    /// <summary>Port (modding): two sprite slots' every per-slot value exchanged (a sprite moved to another slot).</summary>
    public static void SwapSlots(int a, int b)
    {
        foreach (var x in s_bytes) (x[a], x[b]) = (x[b], x[a]);
        foreach (var x in s_words) (x[a], x[b]) = (x[b], x[a]);
    }

    /// <summary>Grows the extra slots to at least <paramref name="count"/> (contents kept).</summary>
    public static void Ensure(int count)
    {
        if (count <= Count)
            return;
        foreach (var a in s_bytes) System.Array.Resize(ref a.Ext, count);
        foreach (var a in s_words) System.Array.Resize(ref a.Ext, count);
        Count = count;
    }

    /// <summary>The extra slots' bytes (every array in turn), for a save state.</summary>
    public static byte[] Snapshot()
    {
        var o = new System.IO.MemoryStream();
        var w = new System.IO.BinaryWriter(o);
        w.Write(Count);
        w.Write(s_bytes.Count);
        w.Write(s_words.Count);
        foreach (var a in s_bytes) w.Write(a.Ext);
        foreach (var a in s_words) foreach (ushort v in a.Ext) w.Write(v);
        return o.ToArray();
    }

    /// <summary>Puts back a <see cref="Snapshot"/>; false (slots emptied) when it does not fit this build.</summary>
    public static bool Restore(byte[] data)
    {
        var r = new System.IO.BinaryReader(new System.IO.MemoryStream(data));
        int count = r.ReadInt32();
        if (r.ReadInt32() != s_bytes.Count || r.ReadInt32() != s_words.Count || count < 0)
        {
            Clear();
            return false;
        }
        Ensure(count);
        Clear();
        foreach (var a in s_bytes) r.Read(a.Ext, 0, count);
        foreach (var a in s_words) for (int i = 0; i < count; i++) a.Ext[i] = r.ReadUInt16();
        return true;
    }

    /// <summary>Empties every extra slot (new game, game loaded, reset).</summary>
    public static void Clear()
    {
        foreach (var a in s_bytes) System.Array.Clear(a.Ext);
        foreach (var a in s_words) System.Array.Clear(a.Ext);
    }
}

