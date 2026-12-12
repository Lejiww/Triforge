using System.Collections.Generic;
using Triforge.Api;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Modding;

/// <summary>
/// The variants of the game's sprites (<see cref="SpriteVariant"/>) put on the maps in place of their type: a variant by
/// where it is put (a room's sprite list: the room and its tile; an area's: the area and its tile), given its numbers as
/// the game sets the sprite up.
/// </summary>
internal static class SpriteVariants
{
    private static readonly Dictionary<string, SpriteVariant> s_placed = new();
    private static readonly SpriteVariant[] s_slot = new SpriteVariant[16];

    /// <summary>The key of a place: "r:C8:12:7" (a room, its tile), "a:18:10:20" (an area, its tile).</summary>
    public static string RoomKey(int room, int x, int y) => $"r:{room:X}:{x}:{y}";
    public static string AreaKey(int area, int x, int y) => $"a:{area:X}:{x}:{y}";

    /// <summary>A variant put at a place (null: the place the game's again).</summary>
    public static void Place(string key, SpriteVariant v)
    {
        if (v == null) s_placed.Remove(key); else s_placed[key] = v;
        Hook();
    }

    public static void Clear()
    {
        s_placed.Clear();
        Hook();
    }

    private static void Hook()
    {
        bool any = s_placed.Count > 0;
        ModHost.Enemies.Starts = any ? Starts : null;
        ModHost.Enemies.SpriteSlotSpeeds = any ? ModHost.Enemies.SpriteSlotSpeeds ?? new byte[16] : null;
    }

    /// <summary>Slot k changed: when it holds no variant's sprite any more, what the variant gave it taken back.</summary>
    public static void Check(int k)
    {
        if (k >= 0 && k < 16 && s_slot[k] is { } v && (sprite_state[k] == 0 || sprite_type[k] != (int)v.Base)) Gone(k);
    }

    /// <summary>Slot k holds another sprite now (or none): what a variant gave it taken back.</summary>
    public static void Gone(int k)
    {
        if (k < 0 || k >= 16 || s_slot[k] == null) return;
        s_slot[k] = null;
        if (ModHost.Enemies.SpriteSlotSpeeds is { } sp) sp[k] = 0;
        SpritePalettes.Instance.ClearSlot(k);
    }

    private static void Starts(int k, bool prepared)
    {
        if (k < 0 || k >= 16) return;
        if (!prepared)
        {
            Gone(k);
            string key;
            if (player_is_indoors != 0)
                key = RoomKey(dungeon_room_index2, (sprite_x_lo[k] | sprite_x_hi[k] << 8) >> 4 & 31, (sprite_y_lo[k] | sprite_y_hi[k] << 8) >> 4 & 31);
            else
            {
                int blk = sprite_N_word[k];
                if (blk == 0xffff) return;   // (not from the area's list: made by another sprite)
                key = AreaKey(overworld_area_index, (blk & 15) | (blk >> 8 & 3) << 4, (blk >> 4 & 15) | (blk >> 10 & 3) << 4);
            }
            if (s_placed.TryGetValue(key, out var v) && (int)v.Base == sprite_type[k])
            {
                s_slot[k] = v;
                ModLog.Write("variants", $"variant of {v.Base} at {key} (slot {k})");
            }
            return;
        }
        if (s_slot[k] is not { } w || (int)w.Base != sprite_type[k]) { s_slot[k] = null; return; }
        if (w.Health is int h) sprite_health[k] = (byte)System.Math.Clamp(h, 0, 255);
        if (w.ContactDamage is int d) sprite_bump_damage[k] = (byte)(sprite_bump_damage[k] & 0xf0 | System.Math.Clamp(d, 0, 15));
        if (w.PrizePack is int p) sprite_flags5[k] = (byte)(sprite_flags5[k] & 0xf0 | System.Math.Clamp(p, 0, 7));
        ModHost.Enemies.SpriteSlotSpeeds[k] = (byte)(w.Speed is int s ? System.Math.Clamp(s, 1, 255) : 0);
        if (w.Colors is { Count: 15 } c) SpritePalettes.Instance.SetSlotColors(k, -1, c);
        if (w.Look != null && ActorTable.At(k) is { } actor) actor.Look = w.Look;
    }
}
