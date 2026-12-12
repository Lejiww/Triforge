using System;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// A game sprite lying there that gives an item when Link touches it (a heart piece, a boss's heart
/// container, a key) shown as the item it will give (the randomizers': the item a mod gives instead, Game.Events.Player.ItemGiving).
/// </summary>
public sealed partial class ItemLooks
{
    /// <summary>The one ItemLooks (<c>Game</c> gives it).</summary>
    internal static readonly ItemLooks Instance = new();

    private ItemLooks() { }

    /// <summary>
    /// The item a heart piece, a boss's heart container or a key lying there shows instead of its own look, from where
    /// it lies (an ItemSource as Game.Events.Player.ItemGiving's) and the item the game gives there (a piece of heart,
    /// a boss's heart container, a small key, a big key); null or that item: its own look. The item's picture is drawn
    /// in its place (Game.Items.ReceiptIcon), its shadow kept. Null: the game's looks.
    /// </summary>
    public Func<ItemSource, ReceiptId, ReceiptId?> Standing
    {
        get => s_standing;
        set { s_standing = value; ModHost.ItemFlow.ItemLook = value == null ? null : Look; }
    }
    private Func<ItemSource, ReceiptId, ReceiptId?> s_standing;

    private bool Look(int k)
    {
        int type = sprite_type[k];
        var original = (ReceiptId)(type switch { 0xea => sprite_A[k] != 0 ? 0x3e : 0x26, 0xe4 => 0x24, 0xe5 => 0x32, _ => 0x17 });
        var source = ItemSource.Here(ItemSourceKind.Sprite, -1, k);
        ReceiptId? item;
        try { item = s_standing(source, original); }
        catch (Exception ex)
        {
            ModLog.Write("ui", ModLogLevel.Error, $"ItemLooks.Standing: {ex.Message}", ex.ToString());
            Standing = null;
            return false;
        }
        if (item is not { } shown || shown == original || ItemRegistry.Instance.ReceiptIcon(shown) is not { } icon)
            return false;
        // on the sprite's 16 x 16 square (the small key's 8 x 16), its middle and bottom, lifted as it falls or bounces
        int middle = type == 0xe4 ? 4 : 8;
        GraphicsRegistry.Instance.DrawWorld(icon, 0, ZeldaGame.Sprite.Sprite_GetX(k) + middle - icon.FrameWidth / 2,
                              ZeldaGame.Sprite.Sprite_GetY(k) + 16 - icon.FrameHeight - sprite_z[k], 2);
        return true;
    }
}
