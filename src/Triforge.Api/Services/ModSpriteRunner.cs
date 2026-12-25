using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;
using G = Triforge.ZeldaGame.Sprite;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>Spawning and running mods' sprites in the extra sprite slots.</summary>
internal sealed partial class ModSpriteRunner
{
    /// <summary>The one ModSpriteRunner (<c>Game</c> gives it).</summary>
    internal static readonly ModSpriteRunner Instance = new();

    private ModSpriteRunner() { }

    /// <summary>
    /// Most mods' sprites at the same time (the game itself keeps its 16). Slot numbers stay under 0xD8: the game
    /// passes 0xFF as "no parent sprite" and reads that index as RAM.
    /// </summary>
    internal int MaxSlots => 200;

    private readonly Dictionary<string, ModSpriteType> s_types = new();
    private ModSpriteType[] s_slotType = Array.Empty<ModSpriteType>();
    private object[] s_slotData = Array.Empty<object>();
    private int[] s_slotAge = Array.Empty<int>();

    /// <summary>All registered mod sprite types, by full id.</summary>
    internal IReadOnlyDictionary<string, ModSpriteType> Types => s_types;

    internal void Register(Mod mod, ModSpriteType type)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (!Mod.IsValidId(type.Id))
            throw new ArgumentException($"Invalid sprite type id '{type.Id}' (letters, digits and '_' only)");
        type.Mod = mod;
        if (!s_types.TryAdd(type.FullId, type))
            throw new ArgumentException($"Sprite type '{type.FullId}' is already registered");
        ExtSpriteSlots.ActiveRoutine ??= RunActive;
    }

    /// <summary>
    /// Spawns a sprite of <paramref name="type"/> at a world position (top left of its 16x16 body, like the game's
    /// sprites), on Link's floor. Returns null when every extra slot is taken.
    /// </summary>
    internal Sprite Spawn(ModSpriteType type, int x, int y) => Spawn(type, x, y, true);

    // keep: in a mod's world outdoors, the sprite is kept at its place (OwBigArea.Register) unless StaysOffScreen:
    // removed far out of the view, it comes back there when Link comes near (false: that coming back).
    internal Sprite Spawn(ModSpriteType type, int x, int y, bool keep)
    {
        ArgumentNullException.ThrowIfNull(type);
        if (type.Mod == null)
            throw new InvalidOperationException($"Register sprite type '{type.Id}' before spawning it");
        int k = FindFreeSlot();
        if (k < 0)
            return null;
        int i = k - ExtSpriteSlots.First;
        ExtSpriteSlots.IsGame[k] = 0;
        s_slotType[i] = type;
        s_slotData[i] = null;
        s_slotAge[i] = 0;

        sprite_type[k] = (byte)type.RulesFrom;
        G.SpritePrep_LoadProperties(k);   // the borrowed type's rules (hit box, weapons, drops)
        sprite_health[k] = (byte)Math.Clamp(type.Health, 1, 255);
        sprite_bump_damage[k] = (byte)((sprite_bump_damage[k] & 0xf0) | Math.Clamp(type.ContactDamage, 0, 15));
        sprite_flags2[k] = (byte)((sprite_flags2[k] & 0xe0) | 3);   // room for the death animation's OAM entries
        if (type.HitBoxShape is { } shape)
            sprite_flags4[k] = (byte)(sprite_flags4[k] & 0xe0 | (int)shape & 0x1f);
        if (type.Untouchable) sprite_ignore_projectile[k] = 1;
        sprite_floor[k] = link_is_on_lower_level;
        sprite_die_action[k] = 0;
        if (player_is_indoors != 0) sprite_N[k] = 0xff; else sprite_N_word[k] = 0xffff;   // not from the room's list
        if (keep && player_is_indoors == 0 && !type.StaysOffScreen)
            sprite_N_word[k] = OwBigArea.Register(x, y, 0, type.FullId);   // a mod's world: kept at its place
        G.Sprite_SetX(k, x);
        G.Sprite_SetY(k, y);
        sprite_state[k] = 9;
        var s = ActorTable.At(k);
        try { type.OnSpawn(s); }
        catch (Exception ex) { ModLog.Error(type.Mod, $"{type.FullId}.OnSpawn", ex); }
        return s;
    }

    /// <summary>
    /// One of the game's sprite types (0x00-0xF2) in an extra slot, run by the game's own code (its set-up runs
    /// on the next frame). Returns the slot, or -1 when every extra slot is taken.
    /// </summary>
    internal int SpawnGame(int type, int x, int y)
    {
        int k = FindFreeSlot();
        if (k < 0)
            return -1;
        int i = k - ExtSpriteSlots.First;
        s_slotType[i] = null;
        s_slotData[i] = null;
        s_slotAge[i] = 0;
        ExtSpriteSlots.IsGame[k] = 1;
        sprite_type[k] = (byte)type;
        G.SpritePrep_LoadProperties(k);
        sprite_floor[k] = link_is_on_lower_level;
        sprite_die_action[k] = 0;
        sprite_subtype[k] = 0;
        if (player_is_indoors != 0) sprite_N[k] = 0xff; else sprite_N_word[k] = 0xffff;   // not from the room's list
        G.Sprite_SetX(k, x);
        G.Sprite_SetY(k, y);
        sprite_state[k] = 8;
        return k;
    }

    /// <summary>
    /// An extra slot for one of the game's sprites set up by the game's code (a big room's other parts, see
    /// ZeldaGame/DungBigRoom.cs): marked as the game's, nothing else written. -1 when every extra slot is taken.
    /// </summary>
    internal int AllocGameSlot()
    {
        int k = FindFreeSlot();
        if (k < 0)
            return -1;
        int i = k - ExtSpriteSlots.First;
        s_slotType[i] = null;
        s_slotData[i] = null;
        s_slotAge[i] = 0;
        ExtSpriteSlots.IsGame[k] = 1;
        return k;
    }

    /// <summary>The objects' API's looks (Triforge.Api): true when a look draws the sprite instead of its type's Draw.</summary>
    internal Func<int, bool> DrawOverride;

    /// <summary>The objects' API's behaviors (Triforge.Api): true when one ran instead of the type's Update.</summary>
    internal Func<int, bool> BehaviorOverride;

    /// <summary>A mod's sprite's own Update this frame (for a behavior that runs it too).</summary>
    internal void RunTypeUpdate(int k)
    {
        if (TypeAt(k) is { } type)
            type.Update(ActorTable.At(k));
    }

    private int FindFreeSlot()
    {
        for (int k = ExtSpriteSlots.First; k < ExtSpriteSlots.First + ExtSpriteSlots.Count; k++)
            if (sprite_state[k] == 0)
                return k;
        int n = ExtSpriteSlots.Count;
        if (n >= MaxSlots)
            return -1;
        int grown = Math.Min(MaxSlots, Math.Max(16, n * 2));
        ExtSpriteSlots.Ensure(grown);
        GrowArrays(grown);
        return ExtSpriteSlots.First + n;
    }

    internal ModSpriteType TypeAt(int k)
    {
        int i = k - ExtSpriteSlots.First;
        return (uint)i < (uint)s_slotType.Length && sprite_state[k] != 0 ? s_slotType[i] : null;
    }

    internal int AgeAt(int k)
    {
        int i = k - ExtSpriteSlots.First;
        return (uint)i < (uint)s_slotAge.Length ? s_slotAge[i] : 0;
    }

    internal T DataAt<T>(int k) where T : class, new()
    {
        int i = k - ExtSpriteSlots.First;
        if ((uint)i >= (uint)s_slotData.Length)
            throw new InvalidOperationException("Only mods' sprites have data");
        return s_slotData[i] as T ?? (T)(s_slotData[i] = new T());
    }

    // Sprite_ExecuteSingle -> SpriteActive_Main for an extra slot in state 9.
    private void RunActive(int k)
    {
        int i = k - ExtSpriteSlots.First;
        var type = (uint)i < (uint)s_slotType.Length ? s_slotType[i] : null;
        if (type == null)
        {
            sprite_state[k] = 0;
            return;
        }
        if (sprite_type[k] != (byte)type.RulesFrom)
        {
            // The game made the slot one of its own sprites (the dead enemy's drop - a heart, rupees, a key -, a
            // fairy, a blob...): from now on it is the game's, run by the game's code, no longer the mod's.
            s_slotType[i] = null;
            s_slotData[i] = null;
            ExtSpriteSlots.IsGame[k] = 1;
            SpriteMain.SpriteActive_Main(k);
            return;
        }
        if (!type.StaysOffScreen && OffView(k))
        {
            // A sprite kept at its place in a mod's world comes back when Link comes near it (as the game's).
            if (player_is_indoors == 0 && OwBigArea.IsKept(sprite_N_word[k]))
                OwBigArea.UnloadSprite(sprite_N_word[k]);
            return;
        }
        var s = ActorTable.At(k);
        OamOwners.SpriteAt(k);   // where it is drawn (motion smoothing)
        try
        {
            if (DrawOverride?.Invoke(k) != true)
                type.Draw(s);
        }
        catch (Exception ex) { ModLog.Error(type.Mod, $"{type.FullId}.Draw", ex); }
        if (G.Sprite_ReturnIfInactive(k))
            return;
        s_slotAge[i]++;
        try
        {
            if (BehaviorOverride?.Invoke(k) != true)
                type.Update(s);
        }
        catch (Exception ex)
        {
            ModLog.Error(type.Mod, $"{type.FullId}.Update", ex);
            sprite_state[k] = 0;   // a broken sprite goes away instead of failing every frame
        }
    }

    // The game's range test of Sprite_PrepOamCoordOrDoubleRet (sprites well outside the view go away, unless the
    // borrowed rules keep them: sprite_defl_bits bit 7).
    private bool OffView(int k)
    {
        int x = (ushort)(G.Sprite_GetX(k) - BG2HOFS_copy2), y = (ushort)(G.Sprite_GetY(k) - BG2VOFS_copy2);
        int xt = (enhanced_features0 & Features.kFeatures0_ExtendScreen64) != 0 ? 0x40 : 0;
        ZeldaGame.ViewReach.Widen(xt, out int xl, out int xr);
        int yt = ZeldaGame.ViewReach.Top, yb = ZeldaGame.ViewReach.Bottom;
        int ml = 0x40, mr = 0x30;
        if (xl != xt || xr != xt)
            ZeldaGame.ViewReach.DespawnMargins(xl, xr, out ml, out mr);
        bool off = (ushort)(x + ml + xl) >= 0x100 + ml + mr + xl + xr
                || (ushort)(y + 0x40 + yt) >= 0x170 + yt + yb && (sprite_flags4[k] & 0x20) == 0;
        if (!off || (sprite_defl_bits[k] & 0x80) != 0 || ZeldaGame.ViewReach.KeepsAlive(G.Sprite_GetX(k), G.Sprite_GetY(k)))
            return false;
        sprite_state[k] = 0;
        return true;
    }

    // ---- Save states: the slots' types, ages and data (the slots' bytes are ExtSpriteSlots.Snapshot) ----

    internal sealed record SlotState(int Slot, string Type, int Age, string DataType, System.Text.Json.JsonElement? Data);

    internal List<SlotState> SaveSlots()
    {
        var list = new List<SlotState>();
        for (int i = 0; i < s_slotType.Length; i++)
        {
            int k = ExtSpriteSlots.First + i;
            if (s_slotType[i] == null || sprite_state[k] == 0)
                continue;
            object d = s_slotData[i];
            list.Add(new SlotState(k, s_slotType[i].FullId, s_slotAge[i], d?.GetType().FullName,
                d == null ? null : System.Text.Json.JsonSerializer.SerializeToElement(d, d.GetType(), kJson)));
        }
        return list;
    }

    internal void RestoreSlots(List<SlotState> slots)
    {
        Array.Clear(s_slotType);
        Array.Clear(s_slotData);
        GrowArrays(ExtSpriteSlots.Count);
        foreach (var st in slots)
        {
            int i = st.Slot - ExtSpriteSlots.First;
            if ((uint)i >= (uint)s_slotType.Length || !s_types.TryGetValue(st.Type, out var type))
            {
                if ((uint)i < (uint)s_slotType.Length) sprite_state[st.Slot] = 0;   // its mod is gone
                continue;
            }
            s_slotType[i] = type;
            s_slotAge[i] = st.Age;
            var dt = st.DataType == null ? null : type.GetType().Assembly.GetType(st.DataType);
            if (dt != null && st.Data is System.Text.Json.JsonElement e)
            {
                try { s_slotData[i] = System.Text.Json.JsonSerializer.Deserialize(e, dt, kJson); }
                catch (Exception ex) when (ex is System.Text.Json.JsonException or NotSupportedException) { }
            }
        }
        ExtSpriteSlots.ActiveRoutine ??= RunActive;
    }

    private readonly System.Text.Json.JsonSerializerOptions kJson = new() { IncludeFields = true };

    private void GrowArrays(int n)
    {
        if (s_slotType.Length >= n)
            return;
        Array.Resize(ref s_slotType, n);
        Array.Resize(ref s_slotData, n);
        Array.Resize(ref s_slotAge, n);
    }

    /// <summary>Frees every extra slot (game reset, file loaded).</summary>
    internal void Clear()
    {
        ExtSpriteSlots.Clear();
        ExtAncillaSlots.Clear();
        Array.Clear(s_slotType);
        Array.Clear(s_slotData);
    }
}
