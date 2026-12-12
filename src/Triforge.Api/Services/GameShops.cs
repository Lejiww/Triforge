using System;
using Triforge.ZeldaGame;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>A place of a shop: its room, the overworld area Link came in from, the place 0-2 (left to right) and the
/// game's ware there.</summary>
/// <param name="Room">The shop's room.</param>
/// <param name="Area">The overworld area Link came in from.</param>
/// <param name="Place">The place, 0-2 (left to right).</param>
/// <param name="Ware">The game's ware there.</param>
public readonly record struct ShopPlace(RoomId Room, AreaId Area, int Place, ShopWareKind Ware);

/// <summary>A mod's ware in a shop: its picture (16 x 16 at most, as the game's), its price, when it may be bought, and
/// what buying it does (the mod gives the item: <see cref="PlayerCharacter.Receive"/>...).</summary>
public sealed class ShopWare
{
    /// <summary>A ware: give its picture, price, when it may be bought and what buying does.</summary>
    public ShopWare() { }

    /// <summary>Its picture (16 x 16 at most).</summary>
    public ModImage Picture { get; init; }
    /// <summary>Its price in rupees (0: free, no price shown).</summary>
    public int Price { get; init; }
    /// <summary>When it may be bought (null: always).</summary>
    public Func<bool> CanBuy { get; init; }
    /// <summary>What buying it does (the mod gives the item).</summary>
    public Action Bought { get; init; }
    /// <summary>Not there (any more): the place stays empty (null: always there).</summary>
    public Func<bool> Gone { get; init; }

    /// <summary>An empty place (the other items centered without it: one in the middle, two side by side).</summary>
    public static readonly ShopWare Nothing = new() { Gone = () => true };
}

/// <summary>
/// A mod's wares in the game's shops. <see cref="Wares"/> is asked as a shopkeeper puts out his items;
/// a ware takes the game's item's place (its price under it in the HUD's digits, none when free), null keeps the
/// game's; <see cref="ShopWare.Nothing"/> leaves the place empty.
/// </summary>
public sealed partial class GameShops
{
    /// <summary>The one GameShops (<c>Game</c> gives it).</summary>
    internal static readonly GameShops Instance = new();

    private GameShops() { }

    private Func<ShopPlace, ShopWare> s_wares;

    /// <summary>
    /// The mod's ware at each place of the game's shops, asked as a shopkeeper puts out his items: a ware takes the
    /// game's item's place, null keeps the game's, <see cref="ShopWare.Nothing"/> leaves the place empty. One mod's
    /// answer at a time.
    /// </summary>
    public Func<ShopPlace, ShopWare> Wares
    {
        get => s_wares;
        set
        {
            s_wares = value;
            ModHost.Menus.ShopWare = value == null ? null : (place, item) =>
                s_wares(new ShopPlace((RoomId)Ram.dungeon_room_index, (AreaId)Ram.overworld_area_index, place, (ShopWareKind)item)) is { } w ? new Adapter(w) : null;
        }
    }

    private Func<RoomId, AreaId, bool> s_keeperHidden;

    /// <summary>
    /// The shopkeeper not there in a shop, from its room and the overworld area Link came in from: not drawn, silent,
    /// not in Link's way (a mod puts its own person there: <see cref="ActorQuery.Spawn(PersonId, int, int, Facing)"/>);
    /// his items are still put out. Null: always there. One mod's answer at a time.
    /// </summary>
    public Func<RoomId, AreaId, bool> KeeperHidden
    {
        get => s_keeperHidden;
        set
        {
            s_keeperHidden = value;
            ModHost.Menus.ShopKeeperHidden = value == null ? null : () => value((RoomId)Ram.dungeon_room_index, (AreaId)Ram.overworld_area_index);
        }
    }

    /// <summary>
    /// The price of each of the game's wares (index: <see cref="ShopWareKind"/> - 7: red potion, fighter's shield, fire
    /// shield, heart, arrows, bombs, bee), null or 0: the game's (150, 50, 500, 10, 30, 50, 10), -1: free (no price
    /// under it). A price changed is drawn under the ware in the HUD's digits.
    /// </summary>
    public int[] Prices
    {
        get => ModHost.Menus.WarePrices;
        set => ModHost.Menus.WarePrices = value == null ? null : value.Length == 7 ? (int[])value.Clone() : throw new ArgumentException("7 prices");
    }

    // a price under a ware, centered, in the HUD's digits
    internal static void DrawPrice(int x, int y, int value)
    {
        if (value <= 0) return;
        string price = value.ToString();
        int px = x + 8 - price.Length * 4;
        for (int i = 0; i < price.Length; i++)
            GraphicsRegistry.Instance.DrawScreen(ItemRegistry.Instance.DigitIcon(price[i] - '0'), 0, px + i * 8, y + 16, 2);
    }

    private sealed class Adapter : IShopWare
    {
        private readonly ShopWare _ware;
        public Adapter(ShopWare ware) => _ware = ware;
        public int Price => _ware.Price;
        public bool CanBuy() => _ware.CanBuy?.Invoke() ?? true;
        public void Bought() => _ware.Bought?.Invoke();
        public bool Gone() => _ware.Gone?.Invoke() ?? false;
        public bool Empty => ReferenceEquals(_ware, ShopWare.Nothing);

        public void Draw(int x, int y)
        {
            if (_ware.Picture is { } pic)
                GraphicsRegistry.Instance.DrawScreen(pic, 0, x + 8 - pic.FrameWidth / 2, y + 16 - pic.FrameHeight, 2);
            // the price under it, centered, in the HUD's digits (none when free)
            if (_ware.Price <= 0)
                return;
            string price = _ware.Price.ToString();
            int px = x + 8 - price.Length * 4;
            for (int i = 0; i < price.Length; i++)
                GraphicsRegistry.Instance.DrawScreen(ItemRegistry.Instance.DigitIcon(price[i] - '0'), 0, px + i * 8, y + 16, 2);
        }
    }
}
