using System;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>What a sprite leaves when it dies (the game's sprite_die_action).</summary>
public enum SpriteDrop
{
    /// <summary>A thing of its prize pack (<see cref="Sprite.PrizePack"/>), by the game's chances.</summary>
    Prize = 0,
    /// <summary>A small key.</summary>
    SmallKey = 1,
    /// <summary>A big key.</summary>
    BigKey = 2,
    /// <summary>A small magic jar (killed while stunned).</summary>
    MagicJar = 3,
}

/// <summary>The sides where a sprite ran into a wall this frame (the game's sprite_wallcoll).</summary>
[Flags]
public enum WallSides
{
    None = 0, Right = 1, Left = 2, Down = 4, Up = 8,
    /// <summary>Pushed by a conveyor or at a falling edge.</summary>
    Pushed = 0x20,
}

// Everything the game keeps for a sprite, by name: what each of its numbers and flags does in the game (the C's
// sprite_* tables). Set at once in the slot; the game's own behavior may set some again (its AI, a hit...).
public abstract partial class Sprite
{
    private bool Has(SpriteByteArray a, int mask) => (a[Slot] & mask) != 0;
    private void Put(SpriteByteArray a, int mask, bool on) => a[Slot] = (byte)(on ? a[Slot] | mask : a[Slot] & ~mask);
    private int Field(SpriteByteArray a, int mask, int shift) => (a[Slot] & mask) >> shift;
    private void PutField(SpriteByteArray a, int mask, int shift, int v) => a[Slot] = (byte)(a[Slot] & ~mask | (v << shift) & mask);
    private static byte B(int v) => (byte)Math.Clamp(v, 0, 255);

    // ---------------------------------------------------------------- what it is

    /// <summary>Its subtype (the game's sprite_subtype: a variant of its type; indoors, read from the room's data).</summary>
    public int Subtype { get => sprite_subtype[Slot]; set => sprite_subtype[Slot] = (byte)value; }

    /// <summary>The room (indoors) or the overworld area it belongs to; outdoors it goes when Link leaves that area.</summary>
    public int Home { get => sprite_room[Slot]; set => sprite_room[Slot] = (byte)value; }

    /// <summary>Its place in its room's or area's list of sprites (the bit of it that stays dead), -1 for none.</summary>
    public int PlacementIndex => player_is_indoors != 0 ? sprite_N[Slot] == 0xff ? -1 : sprite_N[Slot]
                                                         : sprite_N_word[Slot] == 0xffff ? -1 : sprite_N_word[Slot];

    // ---------------------------------------------------------------- moving

    /// <summary>The fraction of its x position (0-255 of a pixel).</summary>
    public int SubpixelX { get => sprite_x_subpixel[Slot]; set => sprite_x_subpixel[Slot] = (byte)value; }
    /// <summary>The fraction of its y position (0-255 of a pixel).</summary>
    public int SubpixelY { get => sprite_y_subpixel[Slot]; set => sprite_y_subpixel[Slot] = (byte)value; }
    /// <summary>The fraction of its height (0-255 of a pixel).</summary>
    public int SubpixelZ { get => sprite_z_subpos[Slot]; set => sprite_z_subpos[Slot] = (byte)value; }

    /// <summary>Its knockback speed along x while it recoils (<see cref="RecoilTimer"/>), 1/16 pixel per frame.</summary>
    public int RecoilX { get => (sbyte)sprite_x_recoil[Slot]; set => sprite_x_recoil[Slot] = (byte)Math.Clamp(value, -128, 127); }
    /// <summary>Its knockback speed along y.</summary>
    public int RecoilY { get => (sbyte)sprite_y_recoil[Slot]; set => sprite_y_recoil[Slot] = (byte)Math.Clamp(value, -128, 127); }
    /// <summary>Frames it is still knocked back (15 after a hit): its behavior waits meanwhile.</summary>
    public int RecoilTimer { get => sprite_F[Slot]; set => sprite_F[Slot] = B(value); }

    /// <summary>The sides it ran into a wall this frame.</summary>
    public WallSides WallsHit => (WallSides)sprite_wallcoll[Slot];

    /// <summary>It is off the screen this frame (its behavior waits unless <see cref="AlwaysActive"/>).</summary>
    public bool IsOffScreen => sprite_pause[Slot] != 0;

    /// <summary>The way its head faces, for the sprites that turn it apart from the body (soldiers); scratch for others.</summary>
    public int HeadDirection { get => sprite_head_dir[Slot]; set => sprite_head_dir[Slot] = (byte)value; }

    // ---------------------------------------------------------------- timers

    /// <summary>The game's third timer of the sprite (sprite_delay_aux2, counts down each frame).</summary>
    public int Timer3 { get => sprite_delay_aux2[Slot]; set => sprite_delay_aux2[Slot] = B(value); }
    /// <summary>The game's fourth timer of the sprite (sprite_delay_aux3).</summary>
    public int Timer4 { get => sprite_delay_aux3[Slot]; set => sprite_delay_aux3[Slot] = B(value); }
    /// <summary>The game's fifth timer of the sprite (sprite_delay_aux4: a hit's cool-down, a lift's wait).</summary>
    public int Timer5 { get => sprite_delay_aux4[Slot]; set => sprite_delay_aux4[Slot] = B(value); }

    /// <summary>Its animation clock (counted by its behavior: which picture comes next).</summary>
    public int AnimationClock { get => sprite_anim_clock[Slot]; set => sprite_anim_clock[Slot] = (byte)value; }

    /// <summary>
    /// Its own numbers kept by its behavior (the game's sprite_A, B, C, E, G: a different use by each type): read
    /// and set them to steer the game's behavior.
    /// </summary>
    public int VarA { get => sprite_A[Slot]; set => sprite_A[Slot] = (byte)value; }
    /// <inheritdoc cref="VarA"/>
    public int VarB { get => sprite_B[Slot]; set => sprite_B[Slot] = (byte)value; }
    /// <inheritdoc cref="VarA"/>
    public int VarC { get => sprite_C[Slot]; set => sprite_C[Slot] = (byte)value; }
    /// <inheritdoc cref="VarA"/>
    public int VarE { get => sprite_E[Slot]; set => sprite_E[Slot] = (byte)value; }
    /// <inheritdoc cref="VarA"/>
    public int VarG { get => sprite_G[Slot]; set => sprite_G[Slot] = (byte)value; }

    // ---------------------------------------------------------------- hurt and hurting

    /// <summary>Its hurt flash: frames left (0-127); while it runs, Link's sword does not hit it again.</summary>
    public int HitFlash { get => sprite_hit_timer[Slot] & 0x7f; set => sprite_hit_timer[Slot] = (byte)(sprite_hit_timer[Slot] & 0x80 | Math.Clamp(value, 0, 127)); }

    /// <summary>The damage it is about to take this frame (the strongest hit of the frame), before its health.</summary>
    public int PendingDamage { get => sprite_give_damage[Slot]; set => sprite_give_damage[Slot] = B(value); }

    /// <summary>Frames it stays stunned (in the Stunned state; it shakes near the end); an item's time before it vanishes.</summary>
    public int StunTimer { get => sprite_stunned[Slot]; set => sprite_stunned[Slot] = B(value); }

    /// <summary>It is frozen in ice (stunned by the ice rod): the hammer shatters it.</summary>
    public bool IsFrozen { get => sprite_unk5[Slot] != 0; set => sprite_unk5[Slot] = (byte)(value ? 1 : 0); }

    /// <summary>
    /// For the next <paramref name="frames"/> frames it does not know where Link is: it wanders, looks for him in
    /// other places, cannot touch him; his blows still reach it. Its own behavior runs as usual otherwise (a guard
    /// walks on, a skeleton hops about). Renew it for as long as it should last; 0: it sees him again.
    /// </summary>
    public void LoseLink(int frames)
    {
        if (Slot < ModHost.Enemies.LostFrames.Length) ModHost.Enemies.LostFrames[Slot] = Math.Max(0, frames);
    }

    /// <summary>It does not know where Link is (<see cref="LoseLink"/>).</summary>
    public bool HasLostLink => Slot < ModHost.Enemies.LostFrames.Length && ModHost.Enemies.LostFrames[Slot] > 0;

    /// <summary>
    /// No enemy, though of a soldier's type: what a soldier sends ahead of him to look for Link. It is never seen and flies
    /// through the room; what goes through the enemies one by one leaves it out.
    /// </summary>
    public bool IsLookout => GameType == SpriteId.BlueSwordSoldier && sprite_C[Slot] != 0;

    /// <summary>
    /// What guarded it was taken away: a soldier's shield (he parries the sword no more and is drawn without it; he fights on),
    /// a mini helmasaur's mask (the sword hurts it from the front too). For as long as it lives.
    /// </summary>
    public bool Unguarded
    {
        get => ModHost.Enemies.IsUnguarded(Slot);
        set { if (Slot < ModHost.Enemies.Unguarded.Length) ModHost.Enemies.Unguarded[Slot] = value; }
    }

    /// <summary>
    /// Link's sword and hammer go through it: no blow, no push back, no sound (what he shoots or throws still reaches it:
    /// <see cref="EventHub.SpriteEvents.Damaging"/>). Until set back, or for as long as it lives.
    /// </summary>
    public bool Untouchable
    {
        get => ModHost.Enemies.IsUntouchable(Slot);
        set { if (Slot < ModHost.Enemies.Untouchable.Length) ModHost.Enemies.Untouchable[Slot] = value; }
    }

    /// <summary>
    /// A lever in a wall is pulled without Link's hands: it goes through its whole movement and does what it does, Link stays
    /// where he is. False when it is no lever, or one that is moving or was pulled already.
    /// </summary>
    public bool PullLever()
    {
        if (!IsActive || GameType is < SpriteId.PullSwitch or > SpriteId.PullSwitchUnused07 || Frame != 0) return false;
        ModHost.Enemies.PulledFromAfar[Slot] = true;
        Frame = 1;
        Timer = GameType is SpriteId.PullSwitchUnused05 or SpriteId.PullSwitchUnused07 ? 8 : 12;   // (as the game starts them)
        PlaySound(SoundEffect.HeavyPush);
        return true;
    }

    /// <summary>It takes no damage at all (sword, arrows, bombs, powder, thrown things).</summary>
    public bool Invincible { get => Has(sprite_flags3, 0x40); set => Put(sprite_flags3, 0x40, value); }

    /// <summary>Link's sword clinks off it (he recoils, no damage).</summary>
    public bool SwordClinks { get => Has(sprite_defl_bits, 0x04); set => Put(sprite_defl_bits, 0x04, value); }

    /// <summary>Arrows bounce off it.</summary>
    public bool DeflectsArrows { get => Has(sprite_flags, 0x08); set => Put(sprite_flags, 0x08, value); }

    /// <summary>Thrown things, arrows, the boomerang and bees go through it.</summary>
    public bool IgnoresProjectiles { get => sprite_ignore_projectile[Slot] != 0; set => sprite_ignore_projectile[Slot] = (byte)(value ? 1 : 0); }

    /// <summary>Magic powder does nothing to it.</summary>
    public bool ImmuneToPowder { get => Has(sprite_bump_damage, 0x20); set => Put(sprite_bump_damage, 0x20, value); }

    /// <summary>It is knocked back even by a hit that does no damage.</summary>
    public bool RecoilsWithoutDamage { get => Has(sprite_flags, 0x04); set => Put(sprite_flags, 0x04, value); }

    /// <summary>Its knockback goes through walls.</summary>
    public bool KnockbackIgnoresWalls { get => Has(sprite_bump_damage, 0x80); set => Put(sprite_bump_damage, 0x80, value); }

    /// <summary>It plays the other hurt sound.</summary>
    public bool OtherHurtSound { get => Has(sprite_flags5, 0x10); set => Put(sprite_flags5, 0x10, value); }

    /// <summary>
    /// How hard its touch hurts Link: the game's damage class 0-9 (the damage by his armor: <c>Game.Rules</c>'s
    /// player damages). <see cref="Harmless"/>: no hurt at all.
    /// </summary>
    public int ContactDamage { get => Field(sprite_bump_damage, 0x0f, 0); set => PutField(sprite_bump_damage, 0x0f, 0, Math.Clamp(value, 0, 9)); }

    /// <summary>Its touch does not hurt Link (people, the friendly ones): the touch is only noticed.</summary>
    public bool Harmless { get => Has(sprite_flags2, 0x80); set => Put(sprite_flags2, 0x80, value); }

    /// <summary>Link's shield stops it (a projectile): bounced or gone when he faces it.</summary>
    public bool BlockedByShield { get => Has(sprite_flags5, 0x20); set => Put(sprite_flags5, 0x20, value); }

    /// <summary>The player's bee may go for it even though it is <see cref="Harmless"/>.</summary>
    public bool BeeTarget { get => Has(sprite_bump_damage, 0x40); set => Put(sprite_bump_damage, 0x40, value); }

    /// <summary>The shape of its body for touching: one of the game's 32 hit boxes (the first with no other flag: the
    /// game's fixed small box for Link's touch). <see cref="Actor.HitBox"/> is the box now.</summary>
    public HitBoxShape HitBoxShape { get => (HitBoxShape)Field(sprite_flags4, 0x1f, 0); set => PutField(sprite_flags4, 0x1f, 0, Math.Clamp((int)value, 0, 31)); }

    // ---------------------------------------------------------------- dying

    /// <summary>It dies as a boss: it explodes and every other sprite of the room dies with it.</summary>
    public bool DiesLikeBoss { get => Has(sprite_flags, 0x02); set => Put(sprite_flags, 0x02, value); }

    /// <summary>Its behavior goes on while it dies (its own death).</summary>
    public bool RunsWhileDying { get => Has(sprite_flags3, 0x80); set => Put(sprite_flags3, 0x80, value); }

    /// <summary>
    /// Part of a boss of several bodies, or a boss: a boss dying does not kill it with the others, the arrows do not
    /// stick in it, the boomerang and hookshot are given to it.
    /// </summary>
    public bool IsBossPart { get => Has(sprite_defl_bits, 0x02); set => Put(sprite_defl_bits, 0x02, value); }

    /// <summary>It comes back every time (its death is never kept in the room).</summary>
    public bool NeverStaysDead { get => Has(sprite_defl_bits, 0x01); set => Put(sprite_defl_bits, 0x01, value); }

    /// <summary>It stays when the boss's room is cleared at the boss's death.</summary>
    public bool SurvivesBossDeath { get => Has(sprite_bump_damage, 0x10); set => Put(sprite_bump_damage, 0x10, value); }

    /// <summary>What it leaves when it dies.</summary>
    public SpriteDrop Drop { get => (SpriteDrop)Math.Min(3, sprite_die_action[Slot] & 0x0f); set => sprite_die_action[Slot] = (byte)value; }

    /// <summary>Its prize pack (1-7, 0 none): the things it may leave (hearts, rupees, bombs, magic...).</summary>
    public int PrizePack { get => Field(sprite_flags5, 0x0f, 0); set => PutField(sprite_flags5, 0x0f, 0, Math.Clamp(value, 0, 7)); }

    // ---------------------------------------------------------------- the room and the screen

    /// <summary>It runs even off the screen and is never taken away there.</summary>
    public bool AlwaysActive { get => Has(sprite_defl_bits, 0x80); set => Put(sprite_defl_bits, 0x80, value); }

    /// <summary>Indoors, it is taken away when it leaves the screen.</summary>
    public bool RemovedOffScreen { get => Has(sprite_defl_bits, 0x40); set => Put(sprite_defl_bits, 0x40, value); }

    /// <summary>It is not taken away when it goes off the screen up or down.</summary>
    public bool StaysOffScreenVertically { get => Has(sprite_flags4, 0x20); set => Put(sprite_flags4, 0x20, value); }

    /// <summary>It is taken away when it leaves the room's or area's edges (else the edges are walls to it).</summary>
    public bool RemovedAtEdges { get => Has(sprite_flags2, 0x40); set => Put(sprite_flags2, 0x40, value); }

    /// <summary>It does not count as an enemy: a room's "beat every enemy" doors and chests open without it.</summary>
    public bool NotAnEnemy { get => Has(sprite_flags4, 0x40); set => Put(sprite_flags4, 0x40, value); }

    // ---------------------------------------------------------------- the ground

    /// <summary>It falls into pits and holes.</summary>
    public bool FallsInPits { get => Has(sprite_flags, 0x01); set => Put(sprite_flags, 0x01, value); }

    /// <summary>It goes into deep water (the game's swimmers: Zoras, the water bugs...).</summary>
    public bool Swims { get => Has(sprite_flags5, 0x40); set => Put(sprite_flags5, 0x40, value); }

    /// <summary>The floor's kinds do nothing to it (no pits, water ripples or conveyors): a flier.</summary>
    public bool IgnoresFloor { get => Has(sprite_flags5, 0x80); set => Put(sprite_flags5, 0x80, value); }

    /// <summary>Its walls are found with one point only (a small thing).</summary>
    public bool SimpleWalls { get => Has(sprite_flags2, 0x20); set => Put(sprite_flags2, 0x20, value); }

    /// <summary>Its walls are the floor kinds' simplified ones (as a frozen sprite's).</summary>
    public bool SimplifiedTiles { get => Has(sprite_defl_bits, 0x08); set => Put(sprite_defl_bits, 0x08, value); }

    /// <summary>It finds walls on its own layer only, ahead of it only.</summary>
    public bool OwnLayerWalls { get => Has(sprite_flags4, 0x80); set => Put(sprite_flags4, 0x80, value); }

    /// <summary>Which of the game's sets of wall-finding points it uses (0-15, by its size).</summary>
    public int WallProbes { get => Field(sprite_flags, 0xf0, 4); set => PutField(sprite_flags, 0xf0, 4, Math.Clamp(value, 0, 15)); }

    // ---------------------------------------------------------------- its picture

    /// <summary>It draws a shadow under it.</summary>
    public bool HasShadow { get => Has(sprite_flags3, 0x10); set => Put(sprite_flags3, 0x10, value); }

    /// <summary>It is a small (8 x 8) sprite: a small shadow, its puff and ripples moved to fit.</summary>
    public bool IsSmall { get => Has(sprite_flags3, 0x20); set => Put(sprite_flags3, 0x20, value); }

    /// <summary>Its colors: one of the 8 sprite palettes (0-7).</summary>
    public int Palette
    {
        get => Field(sprite_oam_flags, 0x0e, 1);
        set
        {
            PutField(sprite_oam_flags, 0x0e, 1, value & 7);
            PutField(sprite_flags3, 0x0e, 1, value & 7);
        }
    }

    /// <summary>Its graphics come from the second page of sprite graphics.</summary>
    public bool SecondGraphicsPage
    {
        get => Has(sprite_oam_flags, 0x01);
        set
        {
            Put(sprite_oam_flags, 0x01, value);
            Put(sprite_flags3, 0x01, value);
        }
    }

    /// <summary>Its picture is mirrored left to right.</summary>
    public bool FlipX { get => Has(sprite_oam_flags, 0x40); set => Put(sprite_oam_flags, 0x40, value); }

    /// <summary>Its picture is upside down.</summary>
    public bool FlipY { get => Has(sprite_oam_flags, 0x80); set => Put(sprite_oam_flags, 0x80, value); }

    /// <summary>How far in front it is drawn (0-3, as the game's sprites: 3 in front of everything).</summary>
    public int DrawPriority { get => Field(sprite_obj_prio, 0x30, 4); set => PutField(sprite_obj_prio, 0x30, 4, value & 3); }

    /// <summary>How many of the game's sprite pieces (8 x 8 or 16 x 16) it draws with (1-32), its shadow after them.</summary>
    public int PieceCount { get => Field(sprite_flags2, 0x1f, 0) + 1; set => PutField(sprite_flags2, 0x1f, 0, Math.Clamp(value, 1, 32) - 1); }

    // ---------------------------------------------------------------- all of it, as the game keeps it

    /// <summary>
    /// The game's own numbers of the slot, by their C names (sprite_flags... - each bit is a property above), for
    /// what a property does not cover. Reading and writing the game's RAM: Game.Memory for the rest.
    /// </summary>
    public int this[SpriteField field]
    {
        get => ArrayOf(field)[Slot];
        set => ArrayOf(field)[Slot] = (byte)value;
    }

    private static SpriteByteArray ArrayOf(SpriteField f) => f switch
    {
        SpriteField.Flags => sprite_flags, SpriteField.Flags2 => sprite_flags2, SpriteField.Flags3 => sprite_flags3,
        SpriteField.Flags4 => sprite_flags4, SpriteField.Flags5 => sprite_flags5, SpriteField.DeflBits => sprite_defl_bits,
        SpriteField.BumpDamage => sprite_bump_damage, SpriteField.OamFlags => sprite_oam_flags, SpriteField.ObjPrio => sprite_obj_prio,
        SpriteField.DieAction => sprite_die_action, SpriteField.Unk1 => sprite_unk1, SpriteField.Unk2 => sprite_unk2,
        SpriteField.Unk3 => sprite_unk3, SpriteField.Unk4 => sprite_unk4, SpriteField.I => sprite_I,
        _ => throw new ArgumentOutOfRangeException(nameof(f)),
    };
}

/// <summary>The game's per-sprite numbers by their C names (<see cref="Sprite"/>'s indexer).</summary>
public enum SpriteField
{
    Flags, Flags2, Flags3, Flags4, Flags5, DeflBits, BumpDamage, OamFlags, ObjPrio, DieAction,
    /// <summary>Killed by a dash: no prize.</summary>
    Unk1,
    /// <summary>The ancilla that grabbed it (boomerang, hookshot).</summary>
    Unk2,
    /// <summary>Its lift's step (0-3, 3 held over Link's head).</summary>
    Unk3,
    /// <summary>The state it goes back to after being carried.</summary>
    Unk4,
    /// <summary>The floor's kind under it last frame.</summary>
    I,
}
