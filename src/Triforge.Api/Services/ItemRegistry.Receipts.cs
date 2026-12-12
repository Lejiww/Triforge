using System;
using System.Collections.Generic;

using Triforge.Modding;

namespace Triforge.Api;

public sealed partial class ItemRegistry
{
    /// <summary>
    /// The picture Link holds up when he receives one of the game's items, a picture file given by its full path (a
    /// mod's: <see cref="ModContext.PathOf"/>; PNG, any size, drawn 16 pixels high in true colors). For every game file.
    /// </summary>
    public void SetHeldPicture(ReceiptId item, string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        (ModHost.ItemFlow.ItemPictures ??= new())[Check(item)] = path;
    }

    /// <summary>The game's picture of the item again.</summary>
    public void ResetHeldPicture(ReceiptId item) => ModHost.ItemFlow.ItemPictures?.Remove(Check(item));

    /// <summary>The picture file of an item set with <see cref="SetHeldPicture"/>, or null.</summary>
    public string HeldPictureOf(ReceiptId item) => ModHost.ItemFlow.ItemPictures?.GetValueOrDefault(Check(item));

    /// <summary>
    /// What a person (or any sprite: the old man, the smithy, the shop's potion...) gives Link instead of one of the
    /// game's gifts: when the sprite of type <paramref name="giver"/> hands <paramref name="gift"/> over, Link receives
    /// <paramref name="instead"/>. Chests are not gifts (their content: the room's <see cref="RoomChest"/>).
    /// </summary>
    public void SetGift(SpriteId giver, ReceiptId gift, ReceiptId instead) =>
        (ModHost.ItemFlow.PersonGifts ??= new())[((int)giver, (byte)Check(gift))] = (byte)Check(instead);

    /// <summary>The game's gift of that person again.</summary>
    public void ResetGift(SpriteId giver, ReceiptId gift) => ModHost.ItemFlow.PersonGifts?.Remove(((int)giver, (byte)Check(gift)));

    /// <summary>Every gift and held picture back to the game's.</summary>
    public void ResetGiftsAndPictures()
    {
        ModHost.ItemFlow.PersonGifts = null;
        ModHost.ItemFlow.ItemPictures = null;
    }

    private static int Check(ReceiptId item) =>
        (int)item is >= 0 and <= 0x4b ? (int)item : throw new ArgumentOutOfRangeException(nameof(item), item, "one of the game's items (0x00-0x4B)");
}
