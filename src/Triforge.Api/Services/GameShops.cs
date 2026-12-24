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
    /// <summary>Its picture asked each frame, over <see cref="Picture"/> (one in the colors of the place Link is in).</summary>
    public Func<ModImage> Shown { get; init; }
    /// <summary>Its price in rupees (0: free, no price shown).</summary>
    public int Price { get; init; }
    /// <summary>When it may be bought (null: always).</summary>
    public Func<bool> CanBuy { get; init; }
    /// <summary>What it costs when it is not rupees (<see cref="Price"/> then left out), null: rupees.</summary>
    public ShopCost Cost { get; init; }
    /// <summary>What the shop says when it may not be bought (<see cref="CanBuy"/>), null: its beep alone.</summary>
    public MessageId? Refusal { get; init; }
    /// <summary>Still there once bought, as often as Link wants; false: its place is empty until he comes back.</summary>
    public bool Stays { get; init; }
    /// <summary>What buying it does (the mod gives the item).</summary>
    public Action Bought { get; init; }
    /// <summary>Not there (any more): the place stays empty (null: always there).</summary>
    public Func<bool> Gone { get; init; }

    /// <summary>An empty place (the other items centered without it: one in the middle, two side by side).</summary>
    public static readonly ShopWare Nothing = new() { Gone = () => true };
}

/// <summary>What a ware costs besides rupees (hearts, magic, bombs...): its picture, how many are shown before it, when
/// Link has enough, and what paying does.</summary>
public sealed class ShopCost
{
    /// <summary>A cost: its picture (8 pixels wide, asked each frame), the number shown (0: the picture alone), when Link can pay, and paying.</summary>
    public ShopCost(Func<ModImage> picture, int amount, Func<bool> canPay, Action pay) =>
        (Picture, Amount, CanPay, Pay) = (picture, amount, canPay, pay);

    /// <summary>Its picture, left of the number.</summary>
    public Func<ModImage> Picture { get; }
    /// <summary>The number shown under the ware (0: none).</summary>
    public int Amount { get; }
    /// <summary>Whether Link has enough of it.</summary>
    public Func<bool> CanPay { get; }
    /// <summary>Takes it from him.</summary>
    public Action Pay { get; }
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

    private Func<RoomId, AreaId, bool> s_keeperSilent;

    /// <summary>
    /// The shopkeeper says nothing in a shop, neither as Link comes in nor when he is asked (the randomizers'), from its
    /// room and the overworld area Link came in from. Null: he speaks. One mod's answer at a time.
    /// </summary>
    public Func<RoomId, AreaId, bool> KeeperSilent
    {
        get => s_keeperSilent;
        set
        {
            s_keeperSilent = value;
            ModHost.Menus.ShopKeeperSilent = value == null ? null : () => value((RoomId)Ram.dungeon_room_index, (AreaId)Ram.overworld_area_index);
        }
    }

    private Func<RoomId, AreaId, bool?> s_keeperDark;

    /// <summary>
    /// The shopkeeper of a shop: the Dark World's (true) or the Light World's (false) whatever the world Link is in, null
    /// the game's own, from its room and the overworld area Link came in from. One mod's answer at a time.
    /// </summary>
    public Func<RoomId, AreaId, bool?> KeeperDark
    {
        get => s_keeperDark;
        set
        {
            s_keeperDark = value;
            ModHost.Menus.ShopKeeperDark = value == null ? null : () => value((RoomId)Ram.dungeon_room_index, (AreaId)Ram.overworld_area_index);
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

    /// <summary>
    /// The pond of happiness is a shop (the randomizers'): its fairy stays over it and <see cref="Wares"/> are put out
    /// before it (its three places; null or <see cref="ShopWare.Nothing"/>: an empty place) instead of the rupees
    /// thrown in for more bombs and arrows.
    /// </summary>
    public bool HappinessPondSells
    {
        get => ModHost.Menus.HappinessPondSells;
        set => ModHost.Menus.HappinessPondSells = value;
    }

    // a price under a ware, centered, in the HUD's digits, what it is in before it when it is not rupees
    internal static void DrawCost(int x, int y, ShopCost cost)
    {
        string number = cost.Amount > 0 ? cost.Amount.ToString() : "";
        var picture = cost.Picture?.Invoke();
        int wide = picture?.FrameWidth ?? 0, px = x + 8 - (wide + number.Length * 8) / 2;
        if (picture != null)
            GraphicsRegistry.Instance.DrawScreen(picture, 0, px, y + 24 - picture.FrameHeight, 2);
        for (int i = 0; i < number.Length; i++)
            GraphicsRegistry.Instance.DrawScreen(ItemRegistry.Instance.DigitIcon(number[i] - '0'), 0, px + wide + i * 8, y + 16, 2);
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
        public bool CanBuy() => _ware.CanBuy?.Invoke() ?? true;
        public int Refusal => _ware.Refusal is { } said ? (int)said : -1;
        public bool Stays => _ware.Stays;
        public void Bought() => _ware.Bought?.Invoke();
        public bool Gone() => _ware.Gone?.Invoke() ?? false;
        public bool Empty => ReferenceEquals(_ware, ShopWare.Nothing);

        public void Draw(int x, int y)
        {
            if ((_ware.Shown?.Invoke() ?? _ware.Picture) is { } pic)
                GraphicsRegistry.Instance.DrawScreen(pic, 0, x + 8 - pic.FrameWidth / 2, y + 16 - pic.FrameHeight, 2);
            if (_ware.Cost is { } cost)
                DrawCost(x, y, cost);
            else
                DrawPrice(x, y, _ware.Price);
        }

        public bool Pay()
        {
            if (_ware.Cost is { } cost)
            {
                if (cost.CanPay?.Invoke() == false)
                    return false;
                cost.Pay?.Invoke();
                return true;
            }
            if (_ware.Price > Ram.link_rupees_goal)
                return false;
            Ram.link_rupees_goal -= (ushort)Math.Max(_ware.Price, 0);
            return true;
        }
    }
}
