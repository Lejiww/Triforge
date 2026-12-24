using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>
/// The actor objects of the sprite slots: one object per sprite's life. A slot's life counter goes up each time
/// what is in it changes (a sprite comes, goes, or turns into another type: an enemy into its drop), seen at once
/// whenever the slot is looked at and at the end of every frame. The game's sprite events become the actors' and
/// their types' events.
/// </summary>
internal static class ActorTable
{
    private static int[] s_life = new int[64];
    private static Sprite[] s_actor = new Sprite[64];
    // What each slot held when last looked at.
    private static bool[] s_on = new bool[64];
    private static byte[] s_type = new byte[64];
    private static ModSpriteType[] s_mod = new ModSpriteType[64];
    // Sprites come in before the game sets them up (state 8, their health and such given on their first frame):
    // the actor's Spawned waits for that, and an actor gone before it never had any event.
    private static bool[] s_pending = new bool[64];
    private static Action<Sprite>[] s_onReady = new Action<Sprite>[64];
    private static readonly Dictionary<ModSpriteType, ModActorType> s_modTypes = new();
    private static bool s_started, s_linkDied;

    /// <summary>The game's slots then the mods' extra ones.</summary>
    public static int SlotCount => ExtSpriteSlots.First + ExtSpriteSlots.Count;

    public static void Start()
    {
        if (s_started)
            return;
        s_started = true;
        EventHub.Instance.Sprites.Damaged.Subscribe(e =>
        {
            int k = e.Sprite.Slot;
            if (Sync(k) || s_pending[k] || At(k) is not { } a || a.HasDied)
                return;   // the hurt one is gone already, or its death was told
            var args = new ActorEventArgs(a, e.Amount);
            BehaviorRunner.Damaged(a, e.Amount);
            a.OnDamaged?.Raise(args);
            a.CreatureType.OnDamaged?.Raise(args);
        });
        EventHub.Instance.Sprites.Died.Subscribe(e =>
        {
            int k = e.Sprite.Slot;
            Grow(k);
            if (s_pending[k] || Previous(k) is not { } a || a.HasDied)
                return;
            a.HasDied = true;
            BehaviorRunner.Died(a);
            var args = new ActorEventArgs(a);
            a.OnDied?.Raise(args);
            a.CreatureType.OnDied?.Raise(args);
            Sync(k);
        });
        EventHub.Instance.Frame.Ended.Subscribe(_ =>
        {
            for (int k = 0; k < s_on.Length; k++)
                Sync(k);   // past SlotCount: extra slots no longer used, their last sprites are gone
            AncillaTable.EndFrame();
            if (s_linkDied)
            {
                s_linkDied = false;
                Game.Link.RaiseDied();   // after the frame's hurt, which the game shows first
            }
        });
        EventHub.Instance.Player.Damaged.Subscribe(e => Game.Link.RaiseDamaged(e.Amount));
        EventHub.Instance.Player.Died.Subscribe(_ => s_linkDied = true);
    }

    /// <summary>The actor in a slot now, null when the slot is free.</summary>
    public static Sprite At(int slot)
    {
        if (slot < 0 || slot >= SlotCount)
            return null;
        Sync(slot);
        if (!s_on[slot])
            return null;
        return s_actor[slot] ??= Make(slot, s_life[slot], TypeOf(s_type[slot], s_mod[slot]));
    }

    /// <summary>The actor of a slot's life, while it is still the slot's.</summary>
    public static bool IsCurrent(int slot, int life)
    {
        Sync(slot);
        return s_on[slot] && s_life[slot] == life;
    }

    /// <summary>
    /// The actor of a sprite just put in a slot (by the API: its Spawned comes once the game set it up, and
    /// <paramref name="onReady"/> just before).
    /// </summary>
    public static Sprite Adopt(int slot, Action<Sprite> onReady)
    {
        var a = At(slot);
        if (onReady != null && a != null)
        {
            if (s_pending[slot])
                s_onReady[slot] = onReady;
            else
                BehaviorRunner.Safe(a, "Spawn onReady", () => onReady(a));
        }
        return a;
    }

    private static ActorType TypeOf(byte type, ModSpriteType mod)
    {
        if (mod != null)
            return ModType(mod);
        return type < Game.Sprites.Count ? Game.Sprites[(SpriteId)type] : Game.Sprites[SpriteId.Unused03];
    }

    /// <summary>The actor type of a mod's sprite type (one object per type).</summary>
    public static ModActorType ModType(ModSpriteType mod)
    {
        if (!s_modTypes.TryGetValue(mod, out var t))
            s_modTypes[mod] = t = new ModActorType(mod);
        return t;
    }

    // Looks at a slot: when what it holds changed since, the actor before is removed (its events) and the new one is
    // another life. True when it changed.
    private static bool Sync(int k)
    {
        Grow(k);
        bool on = k < SlotCount && sprite_state[k] != 0;
        byte type = on ? sprite_type[k] : (byte)0;
        var mod = on ? ModSpriteRunner.Instance.TypeAt(k) : null;
        // a mod's sprite is its mod type whatever game type it borrows (the game changes that one as it dies)
        bool changed = on != s_on[k] || (on && (mod != s_mod[k] || (mod == null && type != s_type[k])));
        if (changed)
        {
            Triforge.Modding.SpriteVariants.Check(k);   // (a variant's numbers: its sprite only)
            var before = s_pending[k] ? null : Previous(k);
            s_on[k] = on;
            s_type[k] = type;
            s_mod[k] = mod;
            s_life[k]++;
            s_actor[k] = null;
            s_pending[k] = on;
            s_onReady[k] = null;
            if (before != null)
            {
                BehaviorRunner.Gone(before);
                var args = new ActorEventArgs(before);
                before.OnRemoved?.Raise(args);
                before.Type.OnRemoved?.Raise(args);
            }
        }
        if (s_pending[k] && sprite_state[k] != 8)
        {
            s_pending[k] = false;
            var a = s_actor[k] ??= Make(k, s_life[k], TypeOf(type, mod));
            a.SpriteType?.ApplyNumbers(k);
            if (s_onReady[k] is { } ready)
            {
                s_onReady[k] = null;
                BehaviorRunner.Safe(a, "Spawn onReady", () => ready(a));
            }
            a.Type.OnSpawned?.Raise(new ActorEventArgs(a));
        }
        return changed;
    }

    /// <summary>The actor of a slot as last seen, the slot not looked at again (the one that was there, gone or not).</summary>
    public static Sprite Peek(int k)
    {
        Grow(k);
        return Previous(k);
    }

    /// <summary>The actor of the slot's life as last seen (made from what the slot held then if no one asked for it yet).</summary>
    public static Sprite Previous(int k) =>
        !s_on[k] ? null : s_actor[k] ??= Make(k, s_life[k], TypeOf(s_type[k], s_mod[k]));

    private static Sprite Make(int slot, int life, ActorType type) => type.Kind switch
    {
        ActorKind.Boss => new Boss(slot, life, type),
        ActorKind.Npc => new Npc(slot, life, type),
        ActorKind.Pickup => new Pickup(slot, life, type),
        ActorKind.Prop => new Prop(slot, life, type),
        ActorKind.Hazard => new Hazard(slot, life, type),
        ActorKind.Projectile => new Projectile(slot, life, type),
        ActorKind.Effect => new EffectActor(slot, life, type),
        _ => new Enemy(slot, life, type),
    };

    private static void Grow(int slot)
    {
        if (slot < s_life.Length)
            return;
        int n = Math.Max(slot + 1, s_life.Length * 2);
        Array.Resize(ref s_life, n);
        Array.Resize(ref s_actor, n);
        Array.Resize(ref s_on, n);
        Array.Resize(ref s_type, n);
        Array.Resize(ref s_mod, n);
        Array.Resize(ref s_pending, n);
        Array.Resize(ref s_onReady, n);
    }
}
