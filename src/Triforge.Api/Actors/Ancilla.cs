using System;
using System.Collections.Generic;
using static Triforge.ZeldaGame.Ram;
using G = Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// An actor living in one of the game's ancilla slots: what Link's items and the scenes put in the world (an arrow,
/// a bomb, the boomerang, a rod's shot, a spell, sparkles, a splash...). It has no health: it is there until the game
/// or a mod removes it. One object per life, as for sprites.
/// </summary>
public sealed class Ancilla : Actor
{
    private readonly int _life;

    internal Ancilla(int slot, int life, AncillaType type)
    {
        Slot = slot;
        _life = life;
        AncillaType = type;
    }

    /// <summary>The ancilla slot (0-9 the game's, 10 and up when a mod raised the limit).</summary>
    public int Slot { get; }

    /// <summary>Its type.</summary>
    public AncillaType AncillaType { get; }
    /// <summary>Its type's number.</summary>
    public AncillaId Id => AncillaType.Id;
    /// <inheritdoc/>
    public override ActorType Type => AncillaType;
    /// <inheritdoc/>
    public override ActorKind Kind => AncillaType.Kind;
    /// <inheritdoc/>
    public override string Name => AncillaType.Name;

    /// <summary>Its slot still holds this ancilla (false once the game or a mod removed it, or the slot was taken by another).</summary>
    public override bool Exists => AncillaTable.IsCurrent(Slot, _life);
    /// <summary>The same as <see cref="Exists"/>: an ancilla has no health and no dying state.</summary>
    public override bool IsAlive => Exists;

    /// <inheritdoc/>
    public override int X
    {
        get => ancilla_x_lo[Slot] | ancilla_x_hi[Slot] << 8;
        set { ancilla_x_lo[Slot] = (byte)value; ancilla_x_hi[Slot] = (byte)(value >> 8); }
    }

    /// <inheritdoc/>
    public override int Y
    {
        get => ancilla_y_lo[Slot] | ancilla_y_hi[Slot] << 8;
        set { ancilla_y_lo[Slot] = (byte)value; ancilla_y_hi[Slot] = (byte)(value >> 8); }
    }

    /// <summary>Height above the ground in pixels, -128..127 as the game keeps it.</summary>
    public override int Z { get => (sbyte)ancilla_z[Slot]; set => ancilla_z[Slot] = (byte)value; }
    /// <inheritdoc/>
    public override int Floor { get => ancilla_floor[Slot]; set => ancilla_floor[Slot] = (byte)value; }

    /// <inheritdoc/>
    public override int VelocityX { get => (sbyte)ancilla_x_vel[Slot]; set => ancilla_x_vel[Slot] = (byte)Math.Clamp(value, -128, 127); }
    /// <inheritdoc/>
    public override int VelocityY { get => (sbyte)ancilla_y_vel[Slot]; set => ancilla_y_vel[Slot] = (byte)Math.Clamp(value, -128, 127); }
    /// <inheritdoc/>
    public override int VelocityZ { get => (sbyte)ancilla_z_vel[Slot]; set => ancilla_z_vel[Slot] = (byte)Math.Clamp(value, -128, 127); }

    /// <summary>The way it flies (the game's ancilla direction). Read as one of the four ways even while the game holds a diagonal there.</summary>
    public override Facing Facing
    {
        get => (Facing)(ancilla_dir[Slot] & 3);
        set => ancilla_dir[Slot] = (byte)value;
    }

    /// <summary>Its timer, as its type uses it (most count down by one each frame).</summary>
    public int Timer { get => ancilla_timer[Slot]; set => ancilla_timer[Slot] = (byte)value; }

    /// <summary>The step of its behavior (the game's ancilla step).</summary>
    public new int Step { get => ancilla_step[Slot]; set => ancilla_step[Slot] = (byte)value; }

    /// <summary>Its body as the game checks it against sprites (its own hitbox by the way it flies).</summary>
    public override Box HitBox
    {
        get
        {
            if (ancilla_dir[Slot] > 3)
                return new Box(X, Y, 8, 8);
            var hb = new G.Sprite.SpriteHitBox();
            G.Ancilla.Ancilla_SetupHitBox(Slot, ref hb);
            return new Box(hb.r0_xlo | hb.r8_xhi << 8, hb.r1_ylo | hb.r9_yhi << 8, hb.r2, hb.r3);
        }
    }

    /// <summary>Moves by its x and y speed this frame, as the game moves ancillas (its height is not moved).</summary>
    public override void Move()
    {
        G.Ancilla.Ancilla_MoveX(Slot);
        G.Ancilla.Ancilla_MoveY(Slot);
    }

    /// <summary>The game's walls where it is now, as its own flight checks them.</summary>
    public override bool TouchesWall() => G.Ancilla.Ancilla_CheckTileCollision(Slot) != 0;

    internal override bool CanBehave => true;

    internal override void RunGameBehavior() => G.Ancilla.RunGameRoutine(Slot);

    /// <summary>Gone at once (the game frees its slot as it does when one ends).</summary>
    public void Remove()
    {
        if (Exists)
            ancilla_type[Slot] = 0;
    }

    /// <summary>Its kind, name and slot, for logs.</summary>
    public override string ToString() => $"{Kind} {Name} @{Slot}";
}

/// <summary>The actor objects of the ancilla slots: one per life, as the sprites' (see the sprites' table).</summary>
internal static class AncillaTable
{
    private static int[] s_life = new int[16];
    private static Ancilla[] s_actor = new Ancilla[16];
    private static byte[] s_type = new byte[16];

    public static int SlotCount => G.ExtAncillaSlots.Ancillae.End;

    /// <summary>The ancilla in a slot now, null when the slot is free.</summary>
    public static Ancilla At(int slot)
    {
        if (slot < 0 || slot >= SlotCount)
            return null;
        Sync(slot);
        return s_actor[slot];
    }

    public static bool IsCurrent(int slot, int life)
    {
        Sync(slot);
        return s_type[slot] != 0 && s_life[slot] == life;
    }

    public static void EndFrame()
    {
        for (int k = 0; k < Math.Max(SlotCount, s_type.Length); k++)
            Sync(k);
    }

    // Looks at a slot: a new type there is a new life (the one before removed, the new one spawned).
    private static void Sync(int k)
    {
        Grow(k);
        byte type = k < SlotCount ? ancilla_type[k] : (byte)0;
        if (type >= AncillaCatalog.Types.Length)
            type = 0;   // not one of the game's
        if (type == s_type[k])
            return;
        var before = s_actor[k];
        s_type[k] = type;
        s_life[k]++;
        s_actor[k] = type == 0 ? null : new Ancilla(k, s_life[k], Game.Ancillas[(AncillaId)type]);
        if (before != null)
        {
            BehaviorRunner.Gone(before);
            var args = new ActorEventArgs(before);
            before.OnRemoved?.Raise(args);
            before.Type.OnRemoved?.Raise(args);
        }
        if (s_actor[k] is { } a)
            a.Type.OnSpawned?.Raise(new ActorEventArgs(a));
    }

    private static void Grow(int slot)
    {
        if (slot < s_life.Length)
            return;
        int n = Math.Max(slot + 1, s_life.Length * 2);
        Array.Resize(ref s_life, n);
        Array.Resize(ref s_actor, n);
        Array.Resize(ref s_type, n);
    }

    // What Link's items do to put each in the world (the game's own calls).
    private static readonly Dictionary<AncillaId, Action> s_launch = new()
    {
        [AncillaId.Bomb] = () => G.Ancilla.AncillaAdd_Bomb(7, 1),
        [AncillaId.Arrow] = () => G.Ancilla.AncillaAdd_Arrow(9, link_direction_facing, 2, link_x_coord, link_y_coord),
        [AncillaId.Boomerang] = () => G.Ancilla.AncillaAdd_Boomerang(5, 0),
        [AncillaId.FireRodShot] = () => G.Ancilla.AncillaAdd_FireRodShot(2, 1),
        [AncillaId.IceRodShot] = () => G.Ancilla.AncillaAdd_IceRodShot(11, 1),
        [AncillaId.LampFlame] = () => G.Ancilla.AncillaAdd_LampFlame(0x2f, 2),
        [AncillaId.SomariaBlock] = () => G.Ancilla.AncillaAdd_SomariaBlock(0x2c, 1),
        [AncillaId.MagicPowder] = () => G.Ancilla.AncillaAdd_MagicPowder(0x1a, 0),
    };

    public static bool CanLaunch(AncillaId id) => s_launch.ContainsKey(id);

    public static Ancilla Launch(AncillaId id)
    {
        if (!s_launch.TryGetValue(id, out var add))
            return null;
        EndFrame();   // every slot as it is now, to find the new one
        add();
        for (int k = 0; k < SlotCount; k++)
            if (ancilla_type[k] == (byte)id && (k >= s_type.Length || s_type[k] != (byte)id))
                return At(k);
        return null;
    }
}
