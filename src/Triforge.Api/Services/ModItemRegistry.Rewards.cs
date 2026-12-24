using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;

using Triforge.Modding;

namespace Triforge.Api;

// The mods' items as rewards: in a room's chest (RoomChest.ModItem), as a person's gift (SetGift), or instead of any
// item being given (ItemGivingArgs.ModItem). Link holds up the item's icon with the fanfare and gets it.
public sealed partial class ModItemRegistry
{
    // the chests of the rooms holding a mod's item: (room, the chest's place among the room's chests)
    internal static readonly Dictionary<(int Room, int Chest), ModItemType> ChestItems = new();
    // the people's gifts changed into a mod's item: (the sprite type giving, the game's item)
    internal static readonly Dictionary<(int Sprite, int Item), ModItemType> Gifts = new();

    /// <summary>
    /// When the sprite of type <paramref name="giver"/> hands one of the game's items over (<paramref name="gift"/>),
    /// Link gets the mod's item instead (its icon held up). Null: the game's gift again.
    /// </summary>
    public void SetGift(SpriteId giver, ReceiptId gift, ModItemType instead)
    {
        if (instead == null) Gifts.Remove(((int)giver, (int)gift));
        else Gifts[((int)giver, (int)gift)] = instead;
    }

    /// <summary>The mod's item given for that gift (<see cref="SetGift"/>), or null.</summary>
    public ModItemType GiftOf(SpriteId giver, ReceiptId gift) => Gifts.GetValueOrDefault(((int)giver, (int)gift));

    /// <summary>The mod's item a chest of a room holds (its place among the room's chests, from 0), or null.</summary>
    public ModItemType ChestItemOf(RoomId room, int chest) => ChestItemOf((int)room, chest);
    internal ModItemType ChestItemOf(int room, int chest) => ChestItems.GetValueOrDefault((room, chest));

    // The item being given (the game's), its source known: the mod's item to give instead, or null.
    internal static ModItemType RewardFor(ItemSource source, int item)
    {
        if (source.Kind == ItemSourceKind.Chest && source.Room != null && ChestItems.TryGetValue((source.Room.Number, source.ChestIndex), out var c)) return c;
        if (source.Kind == ItemSourceKind.Sprite && source.SpriteType is { } t && Gifts.TryGetValue(((int)t, item), out var g)) return g;
        return null;
    }

    // The heart's receipt about to come is a mod's item held up (HoldUp): the game's receipt keeps its picture.
    internal static bool HoldingUp;

    // Link holds up the item's icon (as a mod's picture: the heart's receipt, nothing of the game's given) and gets it.
    internal static byte HoldUp(ModItemType type)
    {
        Instance.Give(type);
        return HoldUp(type.Icon, 0);
    }

    // Link holds up a picture alone, nothing given.
    internal static byte HoldUp(ModImage picture, int frame)
    {
        ModHost.ItemFlow.DrawReceiptPicture = (x, y) =>
        {
            if (picture == null) return;
            GraphicsRegistry.Instance.DrawScreen(picture, frame, x - (picture.FrameWidth - 8) / 2, y, 3);
        };
        HeldItem.ModPicture = true;
        HeldItem.TextShown = false;
        HoldingUp = true;   // (the receipt that follows is this heart: its picture kept)
        return 0x42;
    }
}
