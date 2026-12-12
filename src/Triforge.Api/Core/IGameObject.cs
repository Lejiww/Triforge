using System;

namespace Triforge.Api;

/// <summary>
/// Anything of the game a mod can hold: an enemy, a person, Link, an arrow, an item, a room, a text... Each has a
/// name, may cease to exist (an enemy killed, its slot taken by another), and carries the mods' own data in
/// <see cref="Properties"/>.
/// </summary>
public interface IGameObject
{
    /// <summary>A name to show or to log ("Octorok", "Link", "Kakariko Village").</summary>
    string Name { get; }

    /// <summary>The object is still there (an actor alive or dying; false once its slot is free or reused).</summary>
    bool Exists { get; }

    /// <summary>The mods' own data on this object, by key (see <see cref="PropertyKey{T}"/>).</summary>
    PropertyBag Properties { get; }
}

/// <summary>Something with a place in the world: world pixels (x, y), a height above the ground, a floor.</summary>
public interface IPlaced
{
    /// <summary>Its place along x, world pixels.</summary>
    int X { get; set; }
    /// <summary>Its place along y, world pixels.</summary>
    int Y { get; set; }
    /// <summary>Height above the ground, in pixels.</summary>
    int Z { get; set; }
    /// <summary>The floor (layer) it stands on: 0 the upper, 1 the lower.</summary>
    int Floor { get; set; }
}

/// <summary>What kind of thing an actor is.</summary>
public enum ActorKind
{
    /// <summary>A monster that fights Link.</summary>
    Enemy,
    /// <summary>A dungeon's guardian, or a part of one.</summary>
    Boss,
    /// <summary>A person or animal of the world.</summary>
    Npc,
    /// <summary>Something Link picks up: rupees, hearts, keys, fairies...</summary>
    Pickup,
    /// <summary>A thing of the world that acts: switches, statues, platforms, pipes, signs, a blanket, a gravestone...</summary>
    Prop,
    /// <summary>A trap: sparks, rollers, laser eyes, spike blocks, fire bars...</summary>
    Hazard,
    /// <summary>Something thrown or shot by a sprite: rocks, fireballs, beams...</summary>
    Projectile,
    /// <summary>Something with no body of its own: sparkles, splashes, dust, a scene's helper.</summary>
    Effect,
    /// <summary>What Link's items put in the world: arrows, bombs, the boomerang, the rods' shots, the lamp's fire...</summary>
    Weapon,
    /// <summary>A medallion's spell: Ether, Bombos, Quake.</summary>
    Spell,
    /// <summary>A player's character: Link, or another player's in a game of several.</summary>
    Player,
}

/// <summary>
/// A thing of the game that is somewhere and moves: every actor has these members whatever it is (an enemy, a mod's
/// monster, an arrow, Link), so what works on one works on all.
/// </summary>
public interface IActor : IGameObject, IPlaced
{
    /// <summary>What it is: an enemy, a boss, a person, a projectile, an ancilla...</summary>
    ActorKind Kind { get; }

    /// <summary>What the actor is (its type: the same for every Octorok, every arrow), null for Link.</summary>
    ActorType Type { get; }

    /// <summary>Speed in 1/16 pixel per frame (16 = one pixel each frame), -128..127.</summary>
    int VelocityX { get; set; }
    /// <summary>Speed along y, 1/16 pixel per frame, -128..127.</summary>
    int VelocityY { get; set; }
    /// <summary>Speed up (z), 1/16 pixel per frame, -128..127.</summary>
    int VelocityZ { get; set; }

    /// <summary>The way it faces or flies.</summary>
    Facing Facing { get; set; }

    /// <summary>There and acting (not dying, not gone).</summary>
    bool IsAlive { get; }

    /// <summary>Its body, in world pixels.</summary>
    Box HitBox { get; }
}

/// <summary>An actor with health: it can be hurt and killed (every sprite, Link).</summary>
public interface ICreature : IActor
{
    /// <summary>Health: Link's in eighths of a heart, a sprite's in hit points.</summary>
    int Health { get; set; }

    /// <summary>Hurt by this much (hit points; eighths of a heart for Link).</summary>
    void Damage(int amount);

    /// <summary>Dies as the game makes it die (its animation, its drop).</summary>
    void Kill();
}

/// <summary>Four ways to face, as the game counts them.</summary>
public enum Facing { Up = 0, Down = 1, Left = 2, Right = 3 }

/// <summary>A rectangle in world pixels.</summary>
/// <param name="X">Its left, world pixels.</param>
/// <param name="Y">Its top, world pixels.</param>
/// <param name="Width">Its width.</param>
/// <param name="Height">Its height.</param>
public readonly record struct Box(int X, int Y, int Width, int Height)
{
    /// <summary>Its right edge (X + Width).</summary>
    public int Right => X + Width;
    /// <summary>Its bottom edge (Y + Height).</summary>
    public int Bottom => Y + Height;
    /// <summary>It meets another box.</summary>
    public bool Overlaps(Box o) => X < o.Right && o.X < Right && Y < o.Bottom && o.Y < Bottom;
    /// <summary>The point (x, y) is inside it.</summary>
    public bool Contains(int x, int y) => x >= X && x < Right && y >= Y && y < Bottom;
}

/// <summary>Distances and directions between placed things.</summary>
public static class Placement
{
    /// <summary>The distance in pixels between two things' places.</summary>
    public static int DistanceTo(this IPlaced a, IPlaced b) => DistanceTo(a, b.X, b.Y);

    /// <summary>Its distance to a point, pixels.</summary>
    public static int DistanceTo(this IPlaced a, int x, int y)
    {
        double dx = x - a.X, dy = y - a.Y;
        return (int)Math.Round(Math.Sqrt(dx * dx + dy * dy));
    }

    /// <summary>The way from <paramref name="a"/> toward <paramref name="b"/> (the larger axis).</summary>
    public static Facing FacingToward(this IPlaced a, IPlaced b)
    {
        int dx = b.X - a.X, dy = b.Y - a.Y;
        return Math.Abs(dx) > Math.Abs(dy) ? (dx < 0 ? Facing.Left : Facing.Right) : (dy < 0 ? Facing.Up : Facing.Down);
    }
}
