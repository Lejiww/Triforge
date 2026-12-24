namespace Triforge.ZeldaGame;

/// <summary>The items Link gets: given, picked up, how they look.</summary>
public interface IItemFlow
{
    /// <summary>Link_ReceiveItem is about to give <paramref name="item"/>: the item to give instead, or the same.</summary>
    byte ItemToGive(byte item);

    /// <summary>
    /// Link picks up sprite slot <paramref name="k"/> (heart, rupee, bombs, key, a key dashed out of a torch...): a
    /// receipt id gives that item over his head instead of the pick-up's effect (a key or big key still counts as
    /// taken), -1: the pick-up's own.
    /// </summary>
    int PickUpItem(int k);

    /// <summary>The sprite <paramref name="k"/> of an item lying there (a heart piece or container, a key, the library's book, the
    /// mushroom, the witch's powder, what the catfish and King Zora throw) just drawn: true when the item it gives is drawn
    /// in its place (the game's look hidden, its shadow kept).</summary>
    bool DrawsItemLook(int k);

    /// <summary>The picture held up in place of the heart (receipt 0x42 with nothing given, <see cref="HeldItem.ModPicture"/>), at screen (x, y).</summary>
    void DrawHeldPicture(int x, int y);
}

/// <summary>A game item held up drawn as another picture, at screen (x, y); width: the game item's, 8 or 16.</summary>
public interface IHeldPicture
{
    void Draw(int x, int y, int width);
}

/// <summary>The item Link holds up (Ancilla22_ItemReceipt), as the game and the layers above share it.</summary>
public static class HeldItem
{
    /// <summary>A picture held up (receipt 0x42 with nothing given): drawn by <see cref="IItemFlow.DrawHeldPicture"/> instead of the heart.</summary>
    public static bool ModPicture;

    /// <summary>A text box was shown while that picture was held up: once it closes, the picture is put down at once.</summary>
    public static bool TextShown;

    /// <summary>The game item held up drawn as this picture instead of its own look; null: its own. Cleared when it is put down.</summary>
    public static IHeldPicture ItemPicture;

    /// <summary>A boss's heart container gave another item: its receipt lets Link go at the end, as the heart
    /// container's does (else he stays held still after the boss).</summary>
    public static bool BossHeartReplaced;
}

/// <summary>Where the item being given comes from, for the layers above.</summary>
public static class ItemOrigin
{
    /// <summary>OpenChestForItem opened this chest of the room (0: its first one; -2: the chest game's chest), -1 when none.</summary>
    public static int ChestIndex = -1;

    /// <summary>The sprite slot whose code runs (Sprite_ExecuteSingle), -1 outside sprite code.</summary>
    public static int RunningSprite = -1;
}
