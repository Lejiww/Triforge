using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

/// <summary>
/// What a kind of actor is, the same for all of them (every Octorok, every arrow): its name, its kind, the mods'
/// data on it, the actors of it there now and the events of all of them.
/// </summary>
public abstract class ActorType
{
    /// <summary>A name to show or to log; a mod's type gives its full id ("MyMod.Slime").</summary>
    public abstract string Name { get; }
    /// <summary>What kind of actor its actors are (an enemy, a boss, a person, a weapon...).</summary>
    public abstract ActorKind Kind { get; }

    /// <summary>The mods' own data on this type.</summary>
    public PropertyBag Properties { get; } = new();

    private IBehavior _behavior;
    private ILook _look;

    private double _scale = 1;

    /// <summary>
    /// The size of every actor of this type (an actor's own <see cref="Actor.Scale"/> comes first): 1.00 the game's,
    /// 0.25 to 4; its picture and its hit box follow.
    /// </summary>
    public double Scale
    {
        get => _scale;
        set
        {
            _scale = Math.Clamp(value, 0.25, 4);
            LookRunner.Install();
        }
    }

    /// <summary>The look of every actor of this type, drawn in the game's place (an actor's own comes first); null: the game's picture.</summary>
    public ILook Look
    {
        get => _look;
        set
        {
            _look = value;
            LookRunner.Install();
        }
    }

    /// <summary>
    /// The behavior of every actor of this type, run each frame one is active instead of the game's own (an actor's
    /// own <see cref="Actor.Behavior"/> comes first); null: the game's own.
    /// </summary>
    public IBehavior Behavior
    {
        get => _behavior;
        set
        {
            _behavior = value;
            BehaviorRunner.Install();
            BehaviorRunner.Changed();
        }
    }

    /// <summary>One of this type appeared (the game has set it up: what is changed on it then holds).</summary>
    public GameEvent<ActorEventArgs> Spawned => _spawned ??= new("Spawned");
    internal GameEvent<ActorEventArgs> OnSpawned => _spawned;
    private GameEvent<ActorEventArgs> _spawned;

    /// <summary>One of this type is gone (its slot freed or taken by another).</summary>
    public GameEvent<ActorEventArgs> Removed => _removed ??= new("Removed");
    internal GameEvent<ActorEventArgs> OnRemoved => _removed;
    private GameEvent<ActorEventArgs> _removed;

    /// <summary>The actors of this type there now.</summary>
    public IEnumerable<Actor> Instances => Game.Actors.Where(a => a.Type == this);

    /// <summary>Its kind and name, for logs.</summary>
    public override string ToString() => $"{Kind} type {Name}";
}

/// <summary>The type of actors with health (sprites): adds the events of their hurts and deaths.</summary>
public abstract class CreatureType : ActorType
{
    /// <summary>One of this type lost health (Amount: how much).</summary>
    public GameEvent<ActorEventArgs> Damaged => _damaged ??= new("Damaged");
    internal GameEvent<ActorEventArgs> OnDamaged => _damaged;
    private GameEvent<ActorEventArgs> _damaged;

    /// <summary>One of this type began to die.</summary>
    public GameEvent<ActorEventArgs> Died => _died ??= new("Died");
    internal GameEvent<ActorEventArgs> OnDied => _died;
    private GameEvent<ActorEventArgs> _died;

    /// <summary>
    /// Puts one in the world at a place (world pixels), set up as the game sets up its own; null when every sprite
    /// slot is taken. <paramref name="onReady"/> runs once the game has set it up (its own set-up would undo what is
    /// changed before: its speed, its facing...), before its type's Spawned.
    /// </summary>
    public abstract Sprite Spawn(int x, int y, Action<Sprite> onReady = null);
}

/// <summary>
/// A sprite type of the game (0x00-0xF2): its numbers are the game's, changed here for every sprite of it
/// (<see cref="Reset"/> brings the game's back).
/// <code>Game.Sprites[SpriteId.Octorok].Health = 8;</code>
/// </summary>
public class SpriteType : CreatureType
{
    internal SpriteType(SpriteId id)
    {
        Id = id;
        (Kind, Name) = SpriteCatalog.Types[(int)id];
    }

    /// <summary>Its number (0x00-0xF2).</summary>
    public SpriteId Id { get; }

    /// <summary>Its name ("Octorok").</summary>
    public override string Name { get; }

    /// <summary>Its pictures as the game draws it, made from the player's own game data whatever its version (a bird, a
    /// squirrel, a bee drawn anywhere by a mod).</summary>
    public SpritePictures Pictures => SpritePictures.Of(Id);

    /// <summary>What it is (an enemy, a boss, a person...).</summary>
    public override ActorKind Kind { get; }

    // The numbers changed here: the game's own set-up of some types gives theirs after the table's (the Octorok's
    // by world...), so these are given again to each one set up. _bump: the whole byte (group and the game's flags).
    private int? _health, _bump;

    /// <summary>Its health when it appears, in hit points (the fighter sword does 2, the master sword 4; 255: never hurt).</summary>
    public int Health
    {
        get => _health ?? EnemyRules.Health?[(int)Id] ?? OriginalHealth;
        set
        {
            _health = Math.Clamp(value, 0, 255);
            EnemyRules.Health = With(EnemyRules.Health, EnemyRules.OriginalHealth, _health.Value);
        }
    }

    /// <summary>The game's own health of the type.</summary>
    public int OriginalHealth => EnemyRules.OriginalHealth((int)Id);

    /// <summary>How fast it moves, in percent of the game's (100: the game's; 1-255): each of its moves along x and y
    /// (not its jumps), whatever its behavior.</summary>
    public int Speed
    {
        get => Triforge.Modding.ModHost.Enemies.SpriteSpeeds?[(int)Id] is byte p && p != 0 ? p : 100;
        set
        {
            var t = Triforge.Modding.ModHost.Enemies.SpriteSpeeds ?? new byte[256];
            t[(int)Id] = (byte)Math.Clamp(value, 1, 255);
            Triforge.Modding.ModHost.Enemies.SpriteSpeeds = t.All(b => b == 0 || b == 100) ? null : t;
        }
    }

    /// <summary>
    /// The damage group (0-9) its touch deals Link: the group's damage by mail is <c>Game.Rules.Enemies[group, mail]</c>.
    /// </summary>
    public int ContactDamage
    {
        get => Bump & 0x0f;
        set
        {
            _bump = Bump & 0xf0 | Math.Clamp(value, 0, 15);
            EnemyRules.Bump = With(EnemyRules.Bump, EnemyRules.OriginalBump, _bump.Value);
        }
    }

    /// <summary>The game's own damage group of the type.</summary>
    public int OriginalContactDamage => EnemyRules.OriginalBump((int)Id) & 0x0f;

    /// <summary>What the game keeps for the type beside its <see cref="ContactDamage"/>.</summary>
    public ContactTraits ContactTraits
    {
        get => (ContactTraits)(Bump & 0xf0);
        set
        {
            _bump = Bump & 0x0f | (int)value & 0xf0;
            EnemyRules.Bump = With(EnemyRules.Bump, EnemyRules.OriginalBump, _bump.Value);
        }
    }

    /// <summary>The game's own <see cref="ContactTraits"/> of the type.</summary>
    public ContactTraits OriginalContactTraits => (ContactTraits)(EnemyRules.OriginalBump((int)Id) & 0xf0);

    private int Bump => _bump ?? EnemyRules.Bump?[(int)Id] ?? EnemyRules.OriginalBump((int)Id);

    /// <summary>
    /// What it may drop when defeated: the game's prize pack (1-7; 0 none) - each pack eight things the game takes in
    /// turn (<c>Game.Items.Functions.PrizePacks</c>), half the time (pack 4: each time).
    /// </summary>
    public int PrizePack
    {
        get => _prize ?? OriginalPrizePack;
        set => _prize = Math.Clamp(value, 0, 7);
    }

    /// <summary>The game's own prize pack of the type.</summary>
    public int OriginalPrizePack => Triforge.ZeldaGame.Sprite.kSpriteInit_Flags5[(int)Id] & 0x0f;
    private int? _prize;

    /// <summary>
    /// The sprite type whose wounds it takes: what each weapon does to it is what it does to that one (itself: the
    /// game's; a thief hurt like a green eyegore can be beaten).
    /// </summary>
    public SpriteId HurtLike
    {
        get => (SpriteId)Triforge.Modding.ModHost.Enemies.HurtLike((int)Id);
        set
        {
            var t = Triforge.Modding.ModHost.Enemies.HurtLikeTypes ?? Enumerable.Range(0, 256).Select(i => (byte)i).ToArray();
            t[(int)Id] = (byte)value;
            Triforge.Modding.ModHost.Enemies.HurtLikeTypes = Enumerable.Range(0, 256).All(i => t[i] == i) ? null : t;
        }
    }

    /// <summary>The game's own numbers (health, contact damage) and wounds back for this type (its behavior: <see cref="ActorType.Behavior"/> = null).</summary>
    public void Reset()
    {
        if (EnemyRules.Health != null) Health = OriginalHealth;
        if (EnemyRules.Bump != null) EnemyRules.Bump = With(EnemyRules.Bump, EnemyRules.OriginalBump, EnemyRules.OriginalBump((int)Id));
        _health = _bump = _prize = null;
        HurtLike = Id;
    }

    // A sprite of this type just set up by the game: the numbers changed here.
    internal void ApplyNumbers(int slot)
    {
        if (!EnemyRules.Instance.SetUpNumbersStay)
        {
            if (_health is int h) Triforge.ZeldaGame.Ram.sprite_health[slot] = (byte)h;
            if (_bump is int d) Triforge.ZeldaGame.Ram.sprite_bump_damage[slot] = (byte)d;
        }
        if (_prize is int p) Triforge.ZeldaGame.Ram.sprite_flags5[slot] = (byte)(Triforge.ZeldaGame.Ram.sprite_flags5[slot] & 0xf0 | p);
    }

    /// <inheritdoc/>
    public override Sprite Spawn(int x, int y, Action<Sprite> onReady = null) =>
        ActorQuery.SpawnGameSprite((int)Id, x, y) is int k and >= 0 ? ActorTable.Adopt(k, Kind == ActorKind.Pickup ? s => { Show(s); onReady?.Invoke(s); } : onReady) : null;

    // The game sets up a pick-up outdoors as one hidden under a bush, unseen and out of reach until the bush goes: a spawned one is
    // there to be taken.
    private static void Show(Sprite s)
    {
        if (Triforge.ZeldaGame.Ram.player_is_indoors == 0) Triforge.ZeldaGame.Ram.sprite_E[s.Slot] = 0;
    }

    /// <summary>
    /// <see cref="Spawn"/>, even when the game's own set-up would take it away at once: King Zora when Link has his
    /// flippers already, a person whose part of the story is over...
    /// </summary>
    public Sprite SpawnAnyway(int x, int y, Action<Sprite> onReady = null)
    {
        if (ActorQuery.SpawnGameSprite((int)Id, x, y) is not (int k and >= 0)) return null;
        Triforge.Modding.ModHost.Enemies.KeepOnceSetUp(k, (int)Id);
        return ActorTable.Adopt(k, onReady);
    }

    // One of the per-type tables (the mods' if changed, else the game's) with this type's number changed: the
    // modding layer keeps a copy of the table it is given.
    private byte[] With(byte[] table, Func<int, int> game, int value)
    {
        if (table == null)
        {
            table = new byte[EnemyRules.TypeCount];
            for (int i = 0; i < table.Length; i++)
                table[i] = (byte)game(i);
        }
        table[(int)Id] = (byte)Math.Clamp(value, 0, 255);
        return table;
    }
}

/// <summary>A sprite type of the game whose sprites are enemies (<see cref="ActorKind.Enemy"/>).</summary>
public sealed class EnemyType : SpriteType { internal EnemyType(SpriteId id) : base(id) { } }
/// <summary>A sprite type of the game whose sprites are bosses or parts of one (<see cref="ActorKind.Boss"/>).</summary>
public sealed class BossType : SpriteType { internal BossType(SpriteId id) : base(id) { } }
/// <summary>A sprite type of the game whose sprites are people or animals (<see cref="ActorKind.Npc"/>).</summary>
public sealed class NpcType : SpriteType { internal NpcType(SpriteId id) : base(id) { } }
/// <summary>A sprite type of the game whose sprites are things Link picks up (<see cref="ActorKind.Pickup"/>).</summary>
public sealed class PickupType : SpriteType { internal PickupType(SpriteId id) : base(id) { } }
/// <summary>A sprite type of the game whose sprites are things of the world that act (<see cref="ActorKind.Prop"/>).</summary>
public sealed class PropType : SpriteType { internal PropType(SpriteId id) : base(id) { } }
/// <summary>A sprite type of the game whose sprites are traps (<see cref="ActorKind.Hazard"/>).</summary>
public sealed class HazardType : SpriteType { internal HazardType(SpriteId id) : base(id) { } }
/// <summary>A sprite type of the game whose sprites are thrown or shot by other sprites (<see cref="ActorKind.Projectile"/>).</summary>
public sealed class ProjectileType : SpriteType { internal ProjectileType(SpriteId id) : base(id) { } }
/// <summary>A sprite type of the game whose sprites have no body of their own (<see cref="ActorKind.Effect"/>), and every sprite type of no other kind.</summary>
public sealed class EffectType : SpriteType { internal EffectType(SpriteId id) : base(id) { } }

/// <summary>
/// A mod's sprite type (<see cref="ModSpriteType"/>) as an actor type: its sprites are enemies, or people for the
/// game's people put by a mod (<see cref="ActorQuery.Spawn(PersonId, int, int, Facing)"/>).
/// </summary>
public sealed class ModActorType : CreatureType
{
    internal ModActorType(ModSpriteType type) => ModType = type;

    /// <summary>The mod's own sprite type object.</summary>
    public ModSpriteType ModType { get; }

    /// <summary>The type's full id: the mod's id, a dot, the type's ("MyMod.Slime").</summary>
    public override string Name => ModType.FullId;
    /// <summary><see cref="ActorKind.Npc"/> for the game's people put by a mod, <see cref="ActorKind.Enemy"/> for every other mod's sprite.</summary>
    public override ActorKind Kind => ModType is GamePeople.NpcType ? ActorKind.Npc : ActorKind.Enemy;

    /// <summary>Puts one in the world at a place (world pixels); null when it could not be put. A mod's sprite is set up at once: <paramref name="onReady"/> has run when Spawn returns.</summary>
    public override Sprite Spawn(int x, int y, Action<Sprite> onReady = null)
    {
        // a mod's sprite is set up at once: the actor is ready when Spawn returns
        if (ModSpriteRunner.Instance.Spawn(ModType, x, y) is not { } s)
            return null;
        var a = ActorTable.Adopt(s.Slot, null);
        if (onReady != null && a != null)
            BehaviorRunner.Safe(a, "Spawn onReady", () => onReady(a));
        return a;
    }
}

/// <summary>
/// An ancilla type of the game (0x01-0x43): what Link's items and the scenes put in the world (arrows, bombs, the
/// boomerang, the rods' shots, the medallions' spells, sparkles, splashes...).
/// </summary>
public sealed class AncillaType : ActorType
{
    internal AncillaType(AncillaId id)
    {
        Id = id;
        (Kind, Name) = AncillaCatalog.Types[(int)id];
    }

    /// <summary>Its number.</summary>
    public AncillaId Id { get; }
    /// <inheritdoc/>
    public override string Name { get; }
    /// <inheritdoc/>
    public override ActorKind Kind { get; }

    /// <summary>Link can put one in the world as his item does (<see cref="LaunchFromLink"/>).</summary>
    public bool CanLaunch => AncillaTable.CanLaunch(Id);

    /// <summary>
    /// Puts one in the world as Link's item does, from where he stands and the way he faces (a bomb at his feet, an
    /// arrow or a rod's shot flying ahead): Bomb, Arrow, Boomerang, FireRodShot, IceRodShot, LampFlame,
    /// SomariaBlock, MagicPowder. Null when the game has no slot for it (or for a type Link cannot launch).
    /// </summary>
    public Ancilla LaunchFromLink() => AncillaTable.Launch(Id);
}
