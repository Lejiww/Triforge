using System;
using System.Collections.Generic;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// A sprite of one's own made from one of the game's types (the GD Editor's Duplicate, "New enemy"): the type's code
/// and pictures with its own hit points, contact damage, prize pack, speed, colours and look. Placed on the maps where a
/// sprite of its base type stands (<see cref="PlaceInRoom"/>, <see cref="PlaceInArea"/>), it gets its numbers as the
/// game sets that sprite up; the other sprites of the type stay the game's.
/// </summary>
public sealed class SpriteVariant
{
    /// <summary>A variant of a game type, with that type's numbers until some are given.</summary>
    public SpriteVariant(SpriteId baseType) => Base = baseType;

    /// <summary>The game's type it is made from (its code, its pictures).</summary>
    public SpriteId Base { get; }
    /// <summary>Its hit points (null: its type's).</summary>
    public int? Health { get; set; }
    /// <summary>The damage it does by touching Link (0-15, the game's classes; null: its type's).</summary>
    public int? ContactDamage { get; set; }
    /// <summary>Its prize pack (0-7; null: its type's).</summary>
    public int? PrizePack { get; set; }
    /// <summary>Its speed (1/16 of its type's per 16: 16 the same, 32 twice; null: its type's).</summary>
    public int? Speed { get; set; }
    /// <summary>Its 15 colours of its palette, BGR555 (null: its type's).</summary>
    public IReadOnlyList<int> Colors { get; set; }
    /// <summary>Its look of its own (null: the game's pictures).</summary>
    public ILook Look { get; set; }

    /// <summary>The game sprite of its base type at tile (x, y) of a room (16-pixel tiles, 0-31) is this variant.</summary>
    public void PlaceInRoom(RoomId room, int x, int y) => PlaceInRoom((int)room, x, y);
    internal void PlaceInRoom(int room, int x, int y) => SpriteVariants.Place(SpriteVariants.RoomKey(room, x, y), this);

    /// <summary>The game sprite of its base type at tile (x, y) of an area (16-pixel tiles from its top left) is this variant.</summary>
    public void PlaceInArea(AreaId area, int x, int y) => SpriteVariants.Place(SpriteVariants.AreaKey((int)area, x, y), this);

    /// <summary>The sprite at tile (x, y) of a room the game's again.</summary>
    public static void ClearRoomPlace(RoomId room, int x, int y) => ClearRoomPlace((int)room, x, y);
    internal static void ClearRoomPlace(int room, int x, int y) => SpriteVariants.Place(SpriteVariants.RoomKey(room, x, y), null);

    /// <summary>The sprite at tile (x, y) of an area the game's again.</summary>
    public static void ClearAreaPlace(AreaId area, int x, int y) => SpriteVariants.Place(SpriteVariants.AreaKey((int)area, x, y), null);

    /// <summary>Every place of every variant the game's again.</summary>
    public static void ClearAll() => SpriteVariants.Clear();
}
