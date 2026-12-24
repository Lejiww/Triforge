using System;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;
using G = Triforge.ZeldaGame.Sprite;

namespace Triforge.Api;

/// <summary>
/// A sprite: every enemy, boss, person, pickup, prop, trap and projectile of the game, and the mods' own (in their
/// extra slots, 16 and up). One object per life: once the sprite is gone or its slot taken by another,
/// <see cref="Exists"/> turns false and the new sprite is another object. Positions are world pixels (the top left of
/// its 16 x 16 body), velocities 1/16 pixel per frame, as the game's.
/// </summary>
public abstract partial class Sprite : Creature
{
    private readonly int _life;
    private readonly ActorType _type;
    private readonly SpriteId _gameType;

    internal Sprite(int slot, int life, ActorType type)
    {
        Slot = slot;
        _life = life;
        _type = type;
        _gameType = (SpriteId)sprite_type[slot];
    }

    // Its Died was raised: no hurt told after it.
    internal bool HasDied;

    /// <summary>The sprite slot (0-15 the game's, 16 and up the mods').</summary>
    public int Slot { get; }

    /// <summary>What it is: a game sprite type (<see cref="Api.SpriteType"/>) or a mod's (<see cref="ModActorType"/>).</summary>
    public override ActorType Type => _type;

    /// <summary>Its type with the creatures' members (Spawn, Damaged, Died).</summary>
    public CreatureType CreatureType => (CreatureType)_type;

    /// <summary>The game's sprite type it is, null for a mod's sprite.</summary>
    public SpriteType SpriteType => _type as SpriteType;
    /// <inheritdoc/>
    public override ActorKind Kind => _type.Kind;
    /// <inheritdoc/>
    public override string Name => _type.Name;

    /// <summary>The game's sprite type it runs as (a mod's sprite: the type it borrows its rules from).</summary>
    public SpriteId GameType => Exists ? (SpriteId)sprite_type[Slot] : _gameType;

    /// <summary>A mod's sprite type, null for the game's own.</summary>
    public ModSpriteType ModType => _type is ModActorType m ? m.ModType : null;

    /// <summary>Its slot still holds this sprite, alive or dying (false once the slot is free or taken by another).</summary>
    public override bool Exists => ActorTable.IsCurrent(Slot, _life);
    /// <summary>There and acting: active, carried by Link or stunned (not dying, falling, burning, nor being set up).</summary>
    public override bool IsAlive => Exists && sprite_state[Slot] >= 9;

    /// <summary>The game's state of the slot: 6 dying, 8 being set up, 9 active, 10 carried, 11 stunned...</summary>
    public SpriteState State { get => (SpriteState)sprite_state[Slot]; set => sprite_state[Slot] = (byte)value; }

    /// <summary>It runs its normal behavior (not dying, stunned, carried, falling...).</summary>
    public bool IsActive => Exists && sprite_state[Slot] == 9;

    /// <summary>It was just hit and flashes.</summary>
    public bool IsHit => (sprite_hit_timer[Slot] & 0x7f) != 0;

    /// <inheritdoc/>
    public override int X { get => G.Sprite_GetX(Slot); set => G.Sprite_SetX(Slot, value); }
    /// <inheritdoc/>
    public override int Y { get => G.Sprite_GetY(Slot); set => G.Sprite_SetY(Slot, value); }
    /// <summary>Height above the ground (pixels).</summary>
    public override int Z { get => sprite_z[Slot]; set => sprite_z[Slot] = (byte)value; }
    /// <summary>The floor it is on in rooms with two levels: 0 the upper, 1 the lower (as Link's).</summary>
    public override int Floor { get => sprite_floor[Slot]; set => sprite_floor[Slot] = (byte)value; }
    /// <summary>Its health in hit points, 0-255. Setting 0 does not kill it by itself: see <see cref="Kill"/> and <see cref="Damage"/>.</summary>
    public override int Health { get => sprite_health[Slot]; set => sprite_health[Slot] = (byte)Math.Clamp(value, 0, 255); }
    /// <inheritdoc/>
    public override int VelocityX { get => (sbyte)sprite_x_vel[Slot]; set => sprite_x_vel[Slot] = (byte)Math.Clamp(value, -128, 127); }
    /// <inheritdoc/>
    public override int VelocityY { get => (sbyte)sprite_y_vel[Slot]; set => sprite_y_vel[Slot] = (byte)Math.Clamp(value, -128, 127); }
    /// <inheritdoc/>
    public override int VelocityZ { get => (sbyte)sprite_z_vel[Slot]; set => sprite_z_vel[Slot] = (byte)Math.Clamp(value, -128, 127); }

    // The game's sprites face 0 right, 1 left, 2 down, 3 up (sprite_D)
    private static readonly Facing[] kFacingOf = { Facing.Right, Facing.Left, Facing.Down, Facing.Up };
    private static readonly byte[] kDirectionOf = { 3, 2, 1, 0 };   // by Facing: Up, Down, Left, Right

    /// <summary>The way it faces (the game's sprite direction).</summary>
    public override Facing Facing
    {
        get => kFacingOf[sprite_D[Slot] & 3];
        set => sprite_D[Slot] = kDirectionOf[(int)value & 3];
    }

    /// <summary>The step of its behavior (the game's AI state of the slot).</summary>
    public int AiState { get => sprite_ai_state[Slot]; set => sprite_ai_state[Slot] = (byte)value; }

    /// <summary>Its timers, counting down by one each frame to 0 (the game's main and second delays).</summary>
    public int Timer { get => sprite_delay_main[Slot]; set => sprite_delay_main[Slot] = (byte)Math.Clamp(value, 0, 255); }
    /// <summary>The game's second timer of the sprite (counts down each frame).</summary>
    public int Timer2 { get => sprite_delay_aux1[Slot]; set => sprite_delay_aux1[Slot] = (byte)Math.Clamp(value, 0, 255); }

    /// <summary>The picture of its animation shown now.</summary>
    public int Frame { get => sprite_graphics[Slot]; set => sprite_graphics[Slot] = (byte)value; }

    /// <summary>The game's OAM flags of the sprite (vhppcccn: flips, priority, palette, name table; each its own
    /// property: <see cref="FlipX"/>, <see cref="Palette"/>...).</summary>
    public int OamFlags { get => sprite_oam_flags[Slot]; set => sprite_oam_flags[Slot] = (byte)value; }

    /// <summary>The game's second subtype (sprite_subtype2: which part of a type, e.g. a smith or his spark).</summary>
    public int Subtype2 { get => sprite_subtype2[Slot]; set => sprite_subtype2[Slot] = (byte)value; }

    /// <summary>A mod's sprite: the frames it has been active (handy for animations; 0 for the game's).</summary>
    public int Age => ModSpriteRunner.Instance.AgeAt(Slot);

    /// <summary>
    /// A mod's sprite's own data (made on first use, freed with the sprite, kept in save states: plain classes,
    /// their fields saved with System.Text.Json).
    /// </summary>
    public T Data<T>() where T : class, new() => ModSpriteRunner.Instance.DataAt<T>(Slot);

    /// <summary>Its body in world pixels, as the game checks it against Link and his weapons. An empty box at 0, 0 when the game gives it none (off screen).</summary>
    public override Box HitBox
    {
        get
        {
            var hb = default(G.SpriteHitBox);
            G.Sprite_SetupHitBox(Slot, ref hb);
            if (hb.r10_spr_xhi == 0x80 && hb.r6_spr_xsize == 0)
                return new Box(0, 0, 0, 0);
            return new Box(hb.r10_spr_xhi << 8 | hb.r4_spr_xlo, hb.r11_spr_yhi << 8 | hb.r5_spr_ylo, hb.r6_spr_xsize, hb.r7_spr_ysize);
        }
    }

    // ---- Moving ----

    /// <summary>Moves by its velocities (x, y).</summary>
    public override void Move() => G.Sprite_MoveXY(Slot);

    /// <summary>Moves up or down by <see cref="VelocityZ"/> with gravity; lands on the ground.</summary>
    public void MoveZ()
    {
        G.Sprite_MoveZ(Slot);
        sprite_z_vel[Slot] = (byte)(sprite_z_vel[Slot] - 2);
        if ((sbyte)sprite_z[Slot] < 0) { sprite_z[Slot] = 0; sprite_z_vel[Slot] = 0; }
    }

    /// <summary>Stops moving on the ground.</summary>
    public void Stop() => G.Sprite_ZeroVelocity_XY(Slot);

    /// <summary>
    /// The game's walls (and its floor's tiles that stop sprites) ahead of it, the way its speed goes; as in the
    /// game, it is pushed back out of one it ran into.
    /// </summary>
    public override bool TouchesWall() => G.Sprite_CheckTileCollision(Slot) != 0;

    /// <summary>The walls around it, its velocity turned back off the one it touches. True when it touched one.</summary>
    public bool BounceOffWalls() => G.Sprite_BounceFromTileCollision(Slot) != 0;

    /// <summary>Moves by its x and y speed, then checks the walls as the game's sprites do (pushed back out of the one ahead). True when it ran into one.</summary>
    public override bool Step()
    {
        Move();
        return TouchesWall();
    }

    /// <summary>
    /// Moved by something else than itself (a wave, a wind, a line pulled in), whenever a mod likes: that many pixels, or
    /// as far as the game's walls let it. As when it is knocked back, it falls into a pit it comes over
    /// (<see cref="FallsInPits"/>) and spikes hurt it; with <paramref name="intoPits"/> false pits stop it. Its own
    /// speed is left as it was. True when something stopped it (it is still at the place before it).
    /// </summary>
    public bool Push(int dx, int dy, bool intoPits = true)
    {
        int k = Slot, steps = Math.Max(Math.Abs(dx), Math.Abs(dy)), x0 = X, y0 = Y;
        byte vx = sprite_x_vel[k], vy = sprite_y_vel[k], f = sprite_F[k];
        ushort cx = cur_sprite_x, cy = cur_sprite_y;
        bool stopped = false;
        for (int i = 1; i <= steps && !stopped && sprite_state[k] >= 9; i++)
        {
            int x = X, y = Y;
            X = x0 + dx * i / steps;
            Y = y0 + dy * i / steps;
            // (the game looks at the tiles from the place of the sprite whose turn it is, ahead of its speed)
            (cur_sprite_x, cur_sprite_y) = ((ushort)X, (ushort)Y);
            (sprite_x_vel[k], sprite_y_vel[k]) = ((byte)(Math.Sign(dx) * 16), (byte)(Math.Sign(dy) * 16));
            sprite_F[k] = (byte)(intoPits ? 1 : 0);
            if (G.Sprite_CheckTileCollision(k) == 0 || sprite_state[k] < 9) continue;
            (X, Y, stopped) = (x, y, true);
        }
        (sprite_x_vel[k], sprite_y_vel[k], sprite_F[k], cur_sprite_x, cur_sprite_y) = (vx, vy, f, cx, cy);
        return stopped;
    }

    // ---- Fighting ----

    /// <summary>
    /// The game's contact rules, to call each frame while active: Link's sword and other weapons hurt it (recoil,
    /// flash, death and drop like the game's enemies), and touching Link hurts him. True when Link was hit.
    /// </summary>
    public bool CheckContactWithLink() => G.Sprite_CheckDamageToAndFromLink(Slot);

    /// <summary>Only the first half of <see cref="CheckContactWithLink"/>: Link's sword and other weapons hurt it, its
    /// touch does not hurt Link (e.g. a monster lying down).</summary>
    public void CheckHitByLink() => G.Sprite_CheckDamageFromLink(Slot);

    /// <summary>
    /// Hit with one of the game's weapons: what that weapon does to this kind of enemy (damage, stun, freeze, no
    /// effect...) as the game decides it, with the hit flash and recoil. Nothing while it flashes.
    /// </summary>
    public void Hurt(Weapon weapon)
    {
        if (sprite_state[Slot] < 9 || (sprite_hit_timer[Slot] & 0x80) != 0)
            return;
        G.Sprite_Func15(Slot, (int)weapon);
    }

    /// <summary>Takes health away, with no flash and no recoil; at 0 it dies as <see cref="Kill"/> does. Nothing when <paramref name="amount"/> is 0 or less, or when it is not alive.</summary>
    /// <param name="amount">Hit points to take away.</param>
    public override void Damage(int amount)
    {
        if (amount <= 0 || !IsAlive)
            return;
        Health = Math.Max(0, Health - amount);
        if (Health == 0)
            Kill();
    }

    /// <summary>Defeated: death animation, sound and maybe a drop, like the game's enemies.</summary>
    public override void Kill()
    {
        if (!Exists)
            return;
        Misc.SpriteSfx_QueueSfx3WithPan(Slot, 9);
        G.Sprite_Func3(Slot);
    }

    /// <summary>Gone at once, with no death (no animation, no drop).</summary>
    public void Remove()
    {
        if (Exists)
            sprite_state[Slot] = 0;
    }

    /// <summary>
    /// Taken away as the game does when it goes far off screen: a sprite placed in the overworld area comes in again
    /// when its place nears the view (<see cref="EventHub.SpriteEvents.Loading"/> may keep it away); anything else
    /// is simply removed.
    /// </summary>
    public void Unload()
    {
        if (!Exists)
            return;
        if (ModType != null || player_is_indoors != 0)
        {
            Remove();
            return;
        }
        byte r0 = Ram.g_ram[0], r1 = Ram.g_ram[1], r2 = Ram.g_ram[2];   // Sprite_KillSelf leaves values there
        G.Sprite_KillSelf(Slot);
        Ram.g_ram[0] = r0; Ram.g_ram[1] = r1; Ram.g_ram[2] = r2;
    }

    internal override bool CanBehave => true;

    internal override void RunGameBehavior()
    {
        if (ModType != null)
            ModSpriteRunner.Instance.RunTypeUpdate(Slot);
        else
            SpriteMain.RunGameRoutine(Slot);
    }

    // ---- Sound and drawing ----

    /// <summary>Plays one of the game's sound effects, panned to the sprite's side of the screen, as the game's sprites do.</summary>
    public void PlaySound(SoundEffect effect)
    {
        var (channel, id) = GameSound.Split(effect);
        if (channel == 1) Misc.SpriteSfx_QueueSfx2WithPan(Slot, (byte)id);   // the game's "Sfx2" helper writes sound_effect_1
        else Misc.SpriteSfx_QueueSfx3WithPan(Slot, (byte)id);
    }

    /// <summary>
    /// Draws a frame of a picture at its place (its feet at the bottom center of the frame, raised by <see cref="Z"/>),
    /// behind or in front of the scenery like the game's sprites, flashing while hit. Call it every frame: what is
    /// drawn only lasts one frame.
    /// </summary>
    public void Draw(ModImage image, int frame = 0, bool flipX = false, int offsetX = 0, int offsetY = 0)
    {
        if (image == null)
            return;
        int prio = ((sprite_oam_flags[Slot] ^ sprite_obj_prio[Slot]) >> 4) & 3;
        bool flash = IsHit && (frame_counter & 2) != 0;
        int x = X + 8 - image.FrameWidth / 2 + offsetX, y = Y + 16 - image.FrameHeight - Z + offsetY;
        GraphicsRegistry.Instance.DrawWorld(image, frame, x, y, prio, flipX, false, flash);
    }

    /// <summary>Draws the game's small round shadow under it.</summary>
    public void DrawShadow() => GraphicsRegistry.Instance.DrawShadow(X + 8, Y + 14);

    /// <summary>
    /// Its picture as the game draws it now (its pieces of the sprite layer within <paramref name="reach"/> pixels of
    /// it), to show it elsewhere: a trophy, a portrait. Null when nothing is drawn.
    /// </summary>
    public ModImage Picture(int reach = 20) => GraphicsRegistry.Instance.SpritePicture(this, reach);

    /// <summary>Its kind, name and slot, for logs.</summary>
    public override string ToString() => $"{Kind} {Name} #{Slot}";
}

/// <summary>A monster that fights Link.</summary>
public class Enemy : Sprite
{
    internal Enemy(int slot, int life, ActorType type) : base(slot, life, type) { }
}

/// <summary>A dungeon's guardian, or a part of one.</summary>
public sealed class Boss : Enemy
{
    internal Boss(int slot, int life, ActorType type) : base(slot, life, type) { }
}

/// <summary>A person or an animal of the world.</summary>
public sealed class Npc : Sprite
{
    internal Npc(int slot, int life, ActorType type) : base(slot, life, type) { }
}

/// <summary>Something Link picks up.</summary>
public sealed class Pickup : Sprite
{
    internal Pickup(int slot, int life, ActorType type) : base(slot, life, type) { }
}

/// <summary>A thing of the world that acts: a switch, a statue, a platform, a sign...</summary>
public sealed class Prop : Sprite
{
    internal Prop(int slot, int life, ActorType type) : base(slot, life, type) { }
}

/// <summary>A trap.</summary>
public sealed class Hazard : Sprite
{
    internal Hazard(int slot, int life, ActorType type) : base(slot, life, type) { }
}

/// <summary>Something thrown or shot by a sprite.</summary>
public sealed class Projectile : Sprite
{
    internal Projectile(int slot, int life, ActorType type) : base(slot, life, type) { }
}

/// <summary>A scene's helper sprite.</summary>
public sealed class EffectActor : Sprite
{
    internal EffectActor(int slot, int life, ActorType type) : base(slot, life, type) { }
}
