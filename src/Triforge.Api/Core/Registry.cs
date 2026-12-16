using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

/// <summary>
/// The types of one kind, by id and by name: <c>Game.Enemies[EnemyId.Octorok]</c>, <c>Game.Enemies["Octorok"]</c>
/// (the id's name or the name in words, any case), and every one in a loop.
/// </summary>
public sealed class Registry<TId, TType> : IReadOnlyCollection<TType> where TId : struct, Enum where TType : ActorType
{
    private readonly Dictionary<int, TType> _byId = new();
    private readonly Dictionary<string, TType> _byName = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<TType> _all = new();

    internal Registry(IEnumerable<(int Id, TType Type)> types)
    {
        foreach (var (id, type) in types)
        {
            _byId[id] = type;
            _all.Add(type);
            _byName[Enum.GetName(typeof(TId), id) ?? type.Name] = type;
            _byName[type.Name] = type;
        }
    }

    /// <summary>The type of that id (throws when there is none: <see cref="Contains"/>).</summary>
    public TType this[TId id] => _byId.TryGetValue(Convert.ToInt32(id), out var t) ? t
        : throw new KeyNotFoundException($"no {typeof(TType).Name} {id}");

    /// <summary>The type of that name, the id's or in words, any case (throws when there is none: <see cref="Find"/>).</summary>
    public TType this[string name] => _byName.TryGetValue(name, out var t) ? t
        : throw new KeyNotFoundException($"no {typeof(TType).Name} named \"{name}\"");

    /// <summary>How many types there are.</summary>
    public int Count => _all.Count;

    /// <summary>The type of that name, or null.</summary>
    public TType Find(string name) => _byName.TryGetValue(name, out var t) ? t : null;

    /// <summary>There is a type of that id.</summary>
    public bool Contains(TId id) => _byId.ContainsKey(Convert.ToInt32(id));

    /// <summary>Every type, in the ids' order.</summary>
    public IEnumerator<TType> GetEnumerator() => _all.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// The mods' sprite types (<see cref="ModContext.RegisterSprite{T}(T)"/>), by their full id: <c>Game.ModTypes["MyMod.Slime"]</c>.
/// Read anew each time (mods register theirs as they load).
/// </summary>
public sealed class ModTypeRegistry : IEnumerable<ModActorType>
{
    internal ModTypeRegistry() { }

    /// <summary>The type of that full id ("Mod.Id"; throws when there is none: <see cref="Find"/>).</summary>
    public ModActorType this[string id] => Find(id) ?? throw new KeyNotFoundException($"no mod sprite type \"{id}\"");

    /// <summary>The type of that id, or null.</summary>
    public ModActorType Find(string id) => ModSpriteRunner.Instance.Types.TryGetValue(id, out var t) ? ActorTable.ModType(t) : null;

    /// <summary>The actor type of a mod's own sprite type object.</summary>
    public ModActorType Of(ModSpriteType type) => ActorTable.ModType(type);

    /// <summary>How many types the mods registered.</summary>
    public int Count => ModSpriteRunner.Instance.Types.Count;

    /// <summary>Every mod's type.</summary>
    public IEnumerator<ModActorType> GetEnumerator() =>
        ModSpriteRunner.Instance.Types.Values.Select(ActorTable.ModType).ToList().GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// Actors to filter, in any order: <c>Game.Actors.Enemies.Alive.Near(Game.Link, 64).NearestTo(Game.Link)</c>. A query
/// is read anew each time it is walked (the game's slots change every frame).
/// </summary>
public class ActorQuery<T> : IEnumerable<T> where T : Actor
{
    private readonly Func<IEnumerable<T>> _source;

    internal ActorQuery(Func<IEnumerable<T>> source) => _source = source;

    /// <summary>Walks the actors that match now (read anew from the game's slots at each call).</summary>
    public IEnumerator<T> GetEnumerator() => _source().GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>Those <paramref name="keep"/> keeps.</summary>
    public ActorQuery<T> Where(Func<T, bool> keep) => new(() => _source().Where(keep));

    /// <summary>Those of one class of actor (<c>Of&lt;Enemy&gt;()</c>, <c>Of&lt;Creature&gt;()</c>...).</summary>
    public ActorQuery<U> Of<U>() where U : Actor => new(() => _source().OfType<U>());

    /// <summary>Those of one kind.</summary>
    public ActorQuery<T> OfKind(ActorKind kind) => Where(a => a.Kind == kind);

    /// <summary>Those of one type (the game's or a mod's).</summary>
    public ActorQuery<T> OfType(ActorType type) => Where(a => a.Type == type);

    /// <summary>Those of one of the game's sprite types.</summary>
    public ActorQuery<T> OfType(SpriteId id) => Where(a => a is Sprite s && s.SpriteType?.Id == id);

    /// <summary>Those of one of the game's ancilla types.</summary>
    public ActorQuery<T> OfType(AncillaId id) => Where(a => a is Ancilla n && n.Id == id);

    /// <summary>Within <paramref name="radius"/> pixels of a place.</summary>
    public ActorQuery<T> Near(IPlaced place, int radius) => Where(a => a.DistanceTo(place) <= radius);

    /// <summary>Within <paramref name="radius"/> pixels of a point in world pixels.</summary>
    public ActorQuery<T> Near(int x, int y, int radius) => Where(a => a.DistanceTo(x, y) <= radius);

    /// <summary>Only those there and acting (no dying sprites).</summary>
    public ActorQuery<T> Alive => Where(a => a.IsAlive);

    /// <summary>The ones touching a box.</summary>
    public ActorQuery<T> Touching(Box box) => Where(a => a.HitBox.Overlaps(box));

    /// <summary>The ones touching another actor's body.</summary>
    public ActorQuery<T> Touching(IActor other) => Where(a => a != other && a.Touches(other));

    /// <summary>The sprites among them (not Link, not the ancillas).</summary>
    public ActorQuery<Sprite> Sprites => Of<Sprite>();
    /// <summary>Those with health (the sprites, Link).</summary>
    public ActorQuery<Creature> Creatures => Of<Creature>();
    /// <summary>The enemies, bosses among them.</summary>
    public ActorQuery<Enemy> Enemies => Of<Enemy>();
    /// <summary>The bosses among them.</summary>
    public ActorQuery<Boss> Bosses => Of<Boss>();
    /// <summary>The people and animals among them.</summary>
    public ActorQuery<Npc> Npcs => Of<Npc>();
    /// <summary>The things to pick up among them (hearts, rupees, keys...).</summary>
    public ActorQuery<Pickup> Pickups => Of<Pickup>();
    /// <summary>The objects among them (pots, signs, switches...).</summary>
    public ActorQuery<Prop> Props => Of<Prop>();
    /// <summary>The hazards among them (traps, spikes...).</summary>
    public ActorQuery<Hazard> Hazards => Of<Hazard>();
    /// <summary>The sprites' shots among them.</summary>
    public ActorQuery<Projectile> Projectiles => Of<Projectile>();
    /// <summary>The ancillas among them (arrows, bombs, effects).</summary>
    public ActorQuery<Ancilla> Ancillas => Of<Ancilla>();

    /// <summary>The nearest to a place, or null.</summary>
    public T NearestTo(IPlaced place) => _source().OrderBy(a => a.DistanceTo(place)).FirstOrDefault();
}

/// <summary>
/// The actors there now (<see cref="Game.Actors"/>): every sprite and ancilla, the game's and the mods', not Link
/// (<see cref="Game.Link"/>); filter them with the query's members.
/// </summary>
public sealed partial class ActorQuery : ActorQuery<Actor>
{
    internal ActorQuery(Func<IEnumerable<Actor>> source) : base(source) { }

    /// <summary>The sprite of a slot, or null.</summary>
    public Sprite At(int slot) => ActorTable.At(slot);

    /// <summary>The ancilla of a slot, or null.</summary>
    public Ancilla AncillaAt(int slot) => AncillaTable.At(slot);
}
