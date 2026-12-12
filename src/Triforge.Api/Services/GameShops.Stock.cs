using System;
using System.Collections.Generic;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// One of the three places of a shop (<see cref="GameShops.SetStock"/>): the game's ware put out there (null: the one
/// the game puts), its price (0: the ware's usual price, -1: free) or the place left empty.
/// </summary>
/// <param name="Ware">The game's ware put out there; null: the game's.</param>
/// <param name="Price">Its price in rupees; 0: its usual one (<see cref="GameShops.Prices"/>), -1: free.</param>
/// <param name="Empty">Nothing at that place.</param>
public readonly record struct ShopSlot(ShopWareKind? Ware = null, int Price = 0, bool Empty = false)
{
    /// <summary>An empty place.</summary>
    public static ShopSlot None => new(Empty: true);
}

public sealed partial class GameShops
{
    /// <summary>
    /// What a game shop puts out, by its room and the overworld area Link came in from: its three places, left to right
    /// (<see cref="ShopSlot"/>). A mod's own wares (<see cref="Wares"/>) still come first.
    /// </summary>
    public void SetStock(RoomId room, AreaId area, ShopSlot left, ShopSlot middle, ShopSlot right) => SetStock((int)room, area, left, middle, right);
    internal void SetStock(int room, AreaId area, ShopSlot left, ShopSlot middle, ShopSlot right)
    {
        var wares = new int[3];
        var prices = new int[3];
        var slots = new[] { left, middle, right };
        for (int i = 0; i < 3; i++)
        {
            wares[i] = slots[i].Empty ? -1 : slots[i].Ware is { } w ? (int)w : 0;
            prices[i] = slots[i].Price;
        }
        (ModHost.Menus.Shops ??= new())[(room, (int)area)] = (wares, prices);
    }

    /// <summary>The shop of that room and area back to what the game puts out.</summary>
    public void ResetStock(RoomId room, AreaId area) => ResetStock((int)room, area);
    internal void ResetStock(int room, AreaId area) => ModHost.Menus.Shops?.Remove((room, (int)area));

    /// <summary>Every shop back to what the game puts out.</summary>
    public void ResetAllStock() => ModHost.Menus.Shops = null;

    /// <summary>The shops whose stock was set (<see cref="SetStock"/>), by room and area.</summary>
    public IReadOnlyCollection<(RoomId Room, AreaId Area)> StockedShops
    {
        get
        {
            var r = new List<(RoomId, AreaId)>();
            foreach (var k in ModHost.Menus.Shops?.Keys ?? (IEnumerable<(int, int)>)Array.Empty<(int, int)>())
                r.Add(((RoomId)k.Item1, (AreaId)k.Item2));
            return r;
        }
    }
}
