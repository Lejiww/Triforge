using System;
using System.Collections.Generic;
using System.IO;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: the door slots of a mod's room past the game's 16 (the game's WRAM holds 16: door_type_and_slot,
/// dung_door_tilemap_address, dung_door_direction at 0x1980-0x19DF, one bit each in dung_door_opened and
/// dung_door_opened_incl_adjacent, the slot in a locked door's tile attribute 0xF0 + slot). A mod's room
/// (RoomStore.AllDoors) has up to <see cref="Max"/>: slots 16+ live here, their opened bits in <see cref="HiOpened"/> /
/// <see cref="HiIncl"/> (bit = 1 &lt;&lt; slot), their locked tiles' attribute 0xF0 + (slot &amp; 15) with the slot in
/// <see cref="s_attrSlot"/>. The game's rooms never reach slot 16: they stay as the C.
/// </summary>
public static class DoorSlots
{
    public const int Max = 64;

    private static readonly ushort[] s_typeAndSlot = new ushort[Max], s_tilemap = new ushort[Max], s_direction = new ushort[Max];
    private static readonly ushort[] s_adjacent = new ushort[Max + 1];
    private static readonly Dictionary<int, int> s_attrSlot = new();

    /// <summary>The opened bits of slots 16+ (bit 1 &lt;&lt; slot): dung_door_opened's and _incl_adjacent's, an adjacent room's.</summary>
    public static ulong HiOpened, HiIncl, HiAdjacent;

    /// <summary>
    /// A mod's room's inner doors' faces (Dungeon.TwinDoorIdx): the slot of a door's other face, -1 none; the next
    /// free slot for one. Set as the room loads (Dungeon_LoadHeader) and as its doors are drawn.
    /// </summary>
    public static readonly int[] Twin = new int[Max];
    public static int NextTwin;

    public static ushort GetTypeAndSlot(int i) => s_typeAndSlot[i];
    public static void SetTypeAndSlot(int i, ushort v) => s_typeAndSlot[i] = v;
    public static ushort GetTilemap(int i) => s_tilemap[i];
    public static void SetTilemap(int i, ushort v) => s_tilemap[i] = v;
    public static ushort GetDirection(int i) => s_direction[i];
    public static void SetDirection(int i, ushort v) => s_direction[i] = v;

    /// <summary>adjacent_doors past the game's (a mod's adjacent room's door list).</summary>
    public static ushort GetAdjacent(int i) => s_adjacent[i];
    public static void SetAdjacent(int i, ushort v) => s_adjacent[i] = v;

    /// <summary>A room is loaded: no slot past 16 yet.</summary>
    public static void Clear()
    {
        Array.Clear(s_typeAndSlot); Array.Clear(s_tilemap); Array.Clear(s_direction);
        s_attrSlot.Clear();
        HiOpened = HiIncl = 0;
    }

    /// <summary>A locked door's tile attribute (0xF0 + slot &amp; 15) written for a slot 16+ at a tile.</summary>
    public static void AttrWritten(int pos, int slot)
    {
        if (slot >= 16) s_attrSlot[pos] = slot;
        else s_attrSlot.Remove(pos);
    }

    /// <summary>The slot of the locked door whose attribute is at a tile: attr &amp; 15, or the slot 16+ written there.</summary>
    public static int SlotAt(int pos, int attr) =>
        s_attrSlot.Count != 0 && s_attrSlot.TryGetValue(pos, out int s) && (s & 15) == (attr & 15) ? s : attr & 15;

    // ---- one room's live state (DungBigRoom's parts, save states) ----

    public static byte[] Snapshot()
    {
        var o = new MemoryStream();
        var w = new BinaryWriter(o);
        for (int i = 16; i < Max; i++) { w.Write(s_typeAndSlot[i]); w.Write(s_tilemap[i]); w.Write(s_direction[i]); }
        w.Write(HiOpened); w.Write(HiIncl);
        foreach (int t in Twin) w.Write((sbyte)t);
        w.Write(NextTwin);
        w.Write(s_attrSlot.Count);
        foreach (var (k, v) in s_attrSlot) { w.Write(k); w.Write(v); }
        return o.ToArray();
    }

    public static void Restore(byte[] a)
    {
        Clear();
        Array.Fill(Twin, -1);
        NextTwin = 0;
        if (a == null || a.Length == 0) return;
        var r = new BinaryReader(new MemoryStream(a));
        for (int i = 16; i < Max; i++) { s_typeAndSlot[i] = r.ReadUInt16(); s_tilemap[i] = r.ReadUInt16(); s_direction[i] = r.ReadUInt16(); }
        HiOpened = r.ReadUInt64(); HiIncl = r.ReadUInt64();
        for (int i = 0; i < Max; i++) Twin[i] = r.ReadSByte();
        NextTwin = r.ReadInt32();
        for (int n = r.ReadInt32(); n > 0; n--) s_attrSlot[r.ReadInt32()] = r.ReadInt32();
    }
}
