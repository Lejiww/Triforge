using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

/// <summary>
/// One thing sold by a shop opened anywhere (<see cref="GameShops.Open"/>): one of the game's items, a mod's, or
/// anything the mod does when it is bought.
/// </summary>
public sealed class ShopOffer
{
    /// <summary>One of the game's items for a price (Link holds it up and gets it).</summary>
    public ShopOffer(ReceiptId item, int price, string name = null)
    {
        Item = item;
        Price = Math.Max(0, price);
        Name = name ?? Spaced(item.ToString());
    }

    /// <summary>A mod's item for a price (Link holds up its icon and gets it).</summary>
    public ShopOffer(ModItemType item, int price, string name = null)
    {
        ModItem = item ?? throw new ArgumentNullException(nameof(item));
        Price = Math.Max(0, price);
        Name = name ?? item.Name.Trim();
    }

    /// <summary>Anything for a price: <paramref name="bought"/> is called once it is paid.</summary>
    public ShopOffer(string name, int price, Action bought)
    {
        Name = name ?? throw new ArgumentNullException(nameof(name));
        Price = Math.Max(0, price);
        Bought = bought;
    }

    /// <summary>Its name in the shop's question.</summary>
    public string Name { get; }
    /// <summary>Its price, rupees.</summary>
    public int Price { get; }
    /// <summary>The game's item sold, or null.</summary>
    public ReceiptId? Item { get; }
    /// <summary>The mod's item sold, or null.</summary>
    public ModItemType ModItem { get; }
    /// <summary>What is done once it is paid (with neither item: what is sold).</summary>
    public Action Bought { get; init; }
    /// <summary>It can be bought now (null: always); false: the shopkeeper says so (<see cref="GameShops.SoldOutText"/>).</summary>
    public Func<bool> CanBuy { get; init; }

    internal static string Spaced(string id) => string.Concat(id.Select((c, i) => i > 0 && char.IsUpper(c) && !char.IsUpper(id[i - 1]) ? " " + c : c.ToString()));
}

// Game.Shops.Open: a shop anywhere (a person, a sign, a mod's own place), in the game's text box.
public sealed partial class GameShops
{
    /// <summary>What the shopkeeper says when Link has not enough rupees.</summary>
    public string NotEnoughText { get; set; } = "You don't have enough Rupees.";
    /// <summary>What the shopkeeper says when a ware cannot be bought now (<see cref="ShopOffer.CanBuy"/>).</summary>
    public string SoldOutText { get; set; } = "Sorry, I can't sell you that now.";

    /// <summary>
    /// Opens a shop anywhere: the question, then one or two offers and "Nothing"; Link pays and gets what he buys
    /// (not enough rupees: the shopkeeper says so). <paramref name="done"/> gets the offer bought, or null. Only while
    /// Link walks around: false otherwise.
    /// </summary>
    public bool Open(string question, IReadOnlyList<ShopOffer> offers, Action<ShopOffer> done = null)
    {
        ArgumentNullException.ThrowIfNull(offers);
        if (offers.Count is < 1 or > 2) throw new ArgumentException("one or two offers", nameof(offers));
        var answers = offers.Select(o => $"{o.Name} {o.Price}").Append("Nothing").ToList();
        return TextRegistry.Instance.Ask(string.IsNullOrWhiteSpace(question) ? "What will you buy?" : question, answers, i =>
        {
            if (i < 0 || i >= offers.Count) { done?.Invoke(null); return; }
            var o = offers[i];
            if (o.CanBuy != null && !o.CanBuy()) { TextRegistry.Instance.Show(SoldOutText); done?.Invoke(null); return; }
            var link = PlayerCharacter.Instance;
            if (link.Rupees < o.Price) { TextRegistry.Instance.Show(NotEnoughText); done?.Invoke(null); return; }
            link.Rupees -= o.Price;
            if (o.Item is { } item) link.Receive(item);
            else if (o.ModItem != null) link.Receive(o.ModItem);
            o.Bought?.Invoke();
            done?.Invoke(o);
        });
    }

    /// <summary>
    /// Opens an inn anywhere: asked, then the screen goes dark, Link's hearts and magic come back. <paramref name="done"/>
    /// gets whether he rested. Only while Link walks around: false otherwise.
    /// </summary>
    public bool OpenInn(int price, Action<bool> done = null, string question = null) =>
        TextRegistry.Instance.Ask(question ?? $"Rest here for {price} Rupees?", new[] { "Yes", "No" }, i =>
        {
            var link = PlayerCharacter.Instance;
            if (i != 0) { done?.Invoke(false); return; }
            if (link.Rupees < price) { TextRegistry.Instance.Show(NotEnoughText); done?.Invoke(false); return; }
            link.Rupees -= price;
            // the screen dark in 30 frames, a rest of 40, back in 30
            int f = 0;
            IDisposable sub = null;
            sub = EventHub.Instance.Frame.Ended.Subscribe(_ =>
            {
                f++;
                var grade = GraphicsRegistry.Instance.Grade;
                if (f <= 30) grade.Fade = 1f - f / 30f;
                else if (f == 31) { link.Heal(link.MaxHealth); link.Magic = LinkLimits.Instance.MaxMagic; }
                else if (f > 70) grade.Fade = Math.Min(1f, (f - 70) / 30f);
                if (f >= 100) { grade.Fade = 1f; sub?.Dispose(); done?.Invoke(true); }
            });
        });
}
