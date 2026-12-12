using System.Collections.Generic;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Modding;

/// <summary>
/// A boss put away from its room by an edited game data (the editor: Vitreous in Kakariko, Moldorm in a cave) starts as
/// in its room, its code untouched. The game's boss set-up expects that room, so the boss is given what the room gives it:
/// <list type="bullet">
/// <item>its slot: the first slots, as there (Lanmolas read a table by their slot, 0-2; Vitreous puts its 13 eyes in slots
/// 1-13; the Armos Knights heal slots 0-5; Kholdstare's shell wakes slot 2, Trinexx's heads are slots 1 and 2): moved
/// to that slot, else the first slot that holds no boss, the sprite there to its own;</item>
/// <item>a Kholdstare with no shell around (none put with it) out of it at once, fighting (as when its shell breaks);</item>
/// <item>the other sprites kept: the set-up (Sprite_ReturnIfBossFinished) takes away every sprite but the bosses, to clear
/// its room; elsewhere the villagers, the soldiers stay (and those Vitreous's eyes would cover move to a free slot);</item>
/// <item>the room's state: not "its boss beaten" (another room's bits are in use), Blind's maiden freed, Ganon's two
/// torches lit (he shows himself and can be hurt only then; away from his room no torch is there to light).</item>
/// </list>
/// Where the original game puts the boss nothing changes (SpriteFit.OriginalHere); the original game data is never
/// changed (an edited one only: SpriteFit runs).
/// </summary>
internal static class BossesAway
{
    // the sprites whose prep is the game's boss set-up (Sprite_ReturnIfBossFinished): Moldorm, the Armos Knights,
    // Lanmolas, Agahnim, Mothula, Arrghus and its puffs, Helmasaur King, Kholdstare and its shell, Vitreous, Trinexx,
    // Blind, Ganon
    private static readonly HashSet<int> kBosses = new() { 0x09, 0x53, 0x54, 0x7A, 0x88, 0x8C, 0x8D, 0x92, 0xA2, 0xA3, 0xBD, 0xCB, 0xCC, 0xCD, 0xCE, 0xD6 };
    private const int Vitreous = 0xBD, Blind = 0xCE, Lanmolas = 0x54, Ganon = 0xD6, Kholdstare = 0xA2, KholdstareShell = 0xA3;
    // the slot a boss's code takes it to be in (its room's): Kholdstare (its shell wakes slot 2), Trinexx's three parts
    private static readonly Dictionary<int, int> kSlotOf = new() { [0xA2] = 2, [0xCB] = 0, [0xCC] = 1, [0xCD] = 2 };

    private static bool s_on;
    private static int s_handled = -1;   // the slot a boss left (the sprite moved there kept; still to start: it starts)
    private static int s_dropped = -1;   // a boss that has no slot it can be in (taken away)

    // a boss's set-up under way: what the room gives it, put back after
    private sealed class Guard
    {
        public int Slot;
        public byte[] States = new byte[16], Types = new byte[16];
        public ushort Bits;
        public byte Follower;
    }
    private static readonly Stack<Guard> s_guards = new();

    public static void Start()
    {
        if (s_on) return;
        s_on = true;
        ModHost.Enemies.BossStarts = Starts;
        ModHost.Enemies.BossMoved = k =>
        {
            if (k == s_dropped) { s_dropped = -1; return true; }
            if (k != s_handled) return false;
            s_handled = -1;
            return sprite_state[k] != 8;   // the sprite moved there already started: kept as it is; still to start: it starts here
        };
    }

    /// <summary>A boss away from its room (the original game puts no sprite of its type where Link is).</summary>
    public static bool Away(int type) => s_on && kBosses.Contains(type) && !SpriteFit.OriginalHere(type);

    private static void Starts(int k, bool prepared)
    {
        if (k < 0 || k >= 16) return;
        if (prepared)
        {
            if (s_guards.Count > 0 && s_guards.Peek().Slot == k) End(s_guards.Pop());
            return;
        }
        int type = sprite_type[k];
        if (!Away(type)) return;
        // its slot: the first one with no boss (as in its room, where the bosses are the first sprites)
        int to = -1;
        if (kSlotOf.TryGetValue(type, out int own))
        {
            if (own != k && (sprite_state[own] == 0 || !kBosses.Contains(sprite_type[own]))) to = own;
        }
        else
            for (int j = 0; j < k && to < 0; j++)
                if (sprite_state[j] == 0 || !kBosses.Contains(sprite_type[j])) to = j;
        if (type == Lanmolas && k > 2 && (to < 0 || to > 2))
        {
            s_dropped = k;   // no slot a Lanmola can have (0-2): it does not come (the game reads past its table)
            return;
        }
        if (to >= 0)
        {
            ExtSpriteSlots.SwapSlots(k, to);   // the boss there (still to start), that slot's sprite here as it was
            ZeldaGame.Sprite.SpriteModule_Initialize(to);
            s_handled = k;
            return;
        }
        Begin(k, type);
    }

    private static void Begin(int k, int type)
    {
        // Vitreous's eyes take slots 1-13: the sprites there (not a boss) to a free slot out of them, if any
        if (type == Vitreous)
            for (int j = 1; j <= 13; j++)
            {
                if (j == k || sprite_state[j] == 0 || kBosses.Contains(sprite_type[j])) continue;
                foreach (int free in new[] { 0, 14, 15 })
                    if (free != k && sprite_state[free] == 0) { ExtSpriteSlots.SwapSlots(j, free); break; }
            }
        var g = new Guard { Slot = k, Bits = dung_savegame_state_bits, Follower = follower_indicator };
        for (int j = 0; j < 16; j++) (g.States[j], g.Types[j]) = (sprite_state[j], sprite_type[j]);
        s_guards.Push(g);
        dung_savegame_state_bits &= unchecked((ushort)~0x8000);   // its boss not beaten here
        if (type == Blind)
        {
            dung_savegame_state_bits |= 0x2000;   // the maiden freed: Blind shows itself
            if (follower_indicator == 6) follower_indicator = 0;
        }
    }

    private static bool Any(int type)
    {
        for (int j = 0; j < 16; j++)
            if (sprite_state[j] != 0 && sprite_type[j] == type) return true;
        return false;
    }

    private static void End(Guard g)
    {
        // the sprites the set-up took away to clear its room, back (those another sprite took the place of stay gone)
        for (int j = 0; j < 16; j++)
            if (j != g.Slot && g.States[j] != 0 && sprite_state[j] == 0 && sprite_type[j] == g.Types[j])
                sprite_state[j] = g.States[j];
        dung_savegame_state_bits = g.Bits;
        follower_indicator = g.Follower;
        if (sprite_type[g.Slot] == Ganon && sprite_state[g.Slot] != 0)
            byte_7E04C5 = 2;   // both torches lit (only his room's layer effect counts them: here none does)
        if (sprite_type[g.Slot] == Kholdstare && sprite_state[g.Slot] != 0 && !Any(KholdstareShell))
        {
            sprite_ai_state[g.Slot] = 0;   // no shell to break: out of it, flying at Link
            sprite_delay_main[g.Slot] = 64;
        }
    }
}
