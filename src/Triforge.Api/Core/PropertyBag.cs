using System.Collections.Generic;

namespace Triforge.Api;

/// <summary>
/// A typed key for a mod's data on game objects: declare it once, use it on any object.
/// <code>
/// var rage = new PropertyKey&lt;int&gt;("MyMod.Rage", 0);   // kept in a static field of the mod
/// foreach (var enemy in Game.Actors.Enemies)
///     enemy.Properties.Set(rage, enemy.Properties.Get(rage) + 1);
/// </code>
/// </summary>
public sealed class PropertyKey<T>
{
    /// <summary>A key: its name (to see it in the inspector) and the value when not set.</summary>
    public PropertyKey(string name, T defaultValue = default)
    {
        Name = name;
        Default = defaultValue;
    }

    /// <summary>A unique name, best prefixed with the mod's id.</summary>
    public string Name { get; }

    /// <summary>The value an object has before one is set.</summary>
    public T Default { get; }

    /// <summary>The key's <see cref="Name"/>.</summary>
    public override string ToString() => Name;
}

/// <summary>The mods' own data on one game object (or one type), by typed key. Gone with the object.</summary>
public sealed class PropertyBag
{
    /// <summary>An empty bag.</summary>
    public PropertyBag() { }

    private readonly Dictionary<string, object> _values = new();

    /// <summary>The value of a key (its default when not set).</summary>
    public T Get<T>(PropertyKey<T> key) => _values.TryGetValue(key.Name, out var v) && v is T t ? t : key.Default;

    /// <summary>Sets a key's value.</summary>
    public void Set<T>(PropertyKey<T> key, T value) => _values[key.Name] = value;

    /// <summary>A value is set for the key.</summary>
    public bool Has<T>(PropertyKey<T> key) => _values.ContainsKey(key.Name);

    /// <summary>Forgets a key's value; false when it had none.</summary>
    public bool Remove<T>(PropertyKey<T> key) => _values.Remove(key.Name);

    /// <summary>The keys set, by name.</summary>
    public IEnumerable<string> Names => _values.Keys;

    /// <summary>Forgets every value.</summary>
    public void Clear() => _values.Clear();
}
