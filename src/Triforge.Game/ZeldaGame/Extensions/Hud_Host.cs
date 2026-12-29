using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding, Api.GameItems): the item menu's pictures (its 2 x 2 tiles of BG3) and equipping a Y item the
/// way the menu does, for a mod that shows the items its own way. Nothing here runs unless a mod calls it.
/// </summary>
public static partial class Hud
{
    private static ushort[] Tiles(ItemBoxGfx g) => new[] { g.v0, g.v1, g.v2, g.v3 };

    /// <summary>The menu's picture of a Y item (HUD item 1-20) as the player has it now (Hud_GetIconForItem).</summary>
    internal static ushort[] IconTiles(int hudItem) => Tiles(Hud_GetIconForItem(hudItem));

    /// <summary>The menu's picture of a Y item (HUD item 1-20) at any level, owned or not (kHudItemBoxGfxPtrs).</summary>
    internal static ushort[] IconTiles(int hudItem, int level)
    {
        var t = PwMenu ? PwIconsOf(hudItem - 1) : kHudItemBoxGfxPtrs[hudItem - 1];
        return Tiles(t[System.Math.Clamp(level, 0, t.Length - 1)]);
    }

    /// <summary>The Y item (HUD item 1-20) put on X (1), L (2) or R (3) in the item menu; 0: none, an unknown one, or Link no longer has it.</summary>
    internal static int ItemOnButton(int button)
    {
        byte item = GetItemByIndex(GetCurrentItemButtonPtr(button));
        return item <= kHudItemCount && Hud_DoWeHaveThisItem(item) ? item : 0;
    }

    /// <summary>
    /// The Y items put on X, L and R (0: none), as the game has them. Set: only those Link has, as the game uses the item of a
    /// button without looking.
    /// </summary>
    internal static int[] ItemsOnButtons
    {
        get => new int[] { hud_cur_item_x, hud_cur_item_l, hud_cur_item_r };
        set
        {
            byte Owned(int i) => i < value.Length && value[i] > 0 && value[i] <= kHudItemCount && Hud_DoWeHaveThisItem((byte)value[i]) ? (byte)value[i] : (byte)0;
            hud_cur_item_x = Owned(0);
            hud_cur_item_l = Owned(1);
            hud_cur_item_r = Owned(2);
        }
    }

    private const int kOrderSize = 24;   // hud_inventory_order

    /// <summary>The items' order in the item menu once the player changed it (every item, 1-24, once); null: the game's own. Set: any other list is left out.</summary>
    internal static int[] ItemOrder
    {
        get
        {
            if (get_hud_inventory_order(0) == 0)
                return null;
            var order = new int[kOrderSize];
            for (int i = 0; i < order.Length; i++)
                order[i] = get_hud_inventory_order(i);
            return order;
        }
        set
        {
            if (value == null || value.Length != kOrderSize)
                return;
            for (int item = 1; item <= kOrderSize; item++)
                if (System.Array.IndexOf(value, item) < 0)
                    return;
            for (int i = 0; i < value.Length; i++)
                set_hud_inventory_order(i, (byte)value[i]);
        }
    }

    /// <summary>The menu's picture of a bottle holding <paramref name="content"/> (link_bottle_info's values).</summary>
    internal static ushort[] BottleTiles(int content)
    {
        var t = PwMenu ? PwIconsOf(kHudItem_BottleOld - 1) : kHudItemBoxGfxPtrs[kHudItem_BottleOld - 1];
        return Tiles(t[System.Math.Clamp(content, 0, t.Length - 1)]);
    }

    // The name of what a mod put in a bottle, in the item menu's letters: two rows of eight, a word past the first
    // row's end going to the second.
    private static ushort[] HeldBottleText(int bottle)
    {
        var tiles = new ushort[16];
        System.Array.Fill(tiles, (ushort)0x24f5);
        string name = (GameHost.Items.HeldBottleName(bottle) ?? "").ToUpperInvariant();
        int cut = name.Length <= 8 ? name.Length : name.LastIndexOf(' ', 8);
        if (cut < 0) cut = 8;
        Put(name[..System.Math.Min(cut, name.Length)], 0);
        Put(name[cut..].Trim(), 8);
        return tiles;

        void Put(string word, int at)
        {
            for (int i = 0; i < word.Length && i < 8; i++)
                if (word[i] is >= 'A' and <= 'Z') tiles[at + i] = (ushort)(0x2550 + word[i] - 'A');
        }
    }

    /// <summary>The menu's picture of a piece of equipment: 0 sword, 1 shield, 2 armor, 3 gloves, 4 boots, 5 flippers, 6 moon pearl.</summary>
    internal static ushort[] EquipmentTiles(int kind, int level)
    {
        if (PwMenu)
            return PwEquipmentTiles(kind, level);
        var t = kind switch
        {
            0 => kHudItemSword, 1 => kHudItemShield, 2 => kHudItemArmor, 3 => kHudItemGloves,
            4 => kHudItemBoots, 5 => kHudItemFlippers, _ => kHudItemMoonPearl,
        };
        return Tiles(t[System.Math.Clamp(level, 0, t.Length - 1)]);
    }

    /// <summary>The menu's picture of pendant 0-2 (link_which_pendants' bit), owned or its empty place (2 x 2 tiles).</summary>
    internal static ushort[] PendantTiles(int pendant, bool owned) =>
        PwMenu ? Tiles(PwIcon(kPwPendantPlaces[pendant].Icon, owned ? 1 : 0)) :
        Tiles((pendant == 0 ? kHudPendants0 : pendant == 1 ? kHudPendants1 : kHudPendants2)[owned ? 1 : 0]);

    /// <summary>The menu's picture of a crystal, owned or its empty place (2 x 1 tiles, Hud_DrawProgressIcons_Crystals).</summary>
    // The HUD's counters' icons (kHudInventoryBg): rupee and key 8 x 8, bomb and arrow 16 x 8 (silver: 0x2486-7).
    internal static ushort[] RupeeTiles => PwStatus ? new ushort[] { 0x3c16, 0x3ca8 } : new ushort[] { 0x3ca8 };   // (Parallel Worlds: 8 x 16, so its key)
    internal static ushort[] BombTiles => PwStatus ? IconTiles(kHudItem_Bombs, 1) : new ushort[] { 0x2c88, 0x2c89 };   // (Parallel Worlds has none by its counters: the item's, 16 x 16; so the arrow)
    internal static ushort[] ArrowTiles(bool silver) => PwStatus ? IconTiles(1, silver ? 4 : 2) : silver ? new ushort[] { 0x2486, 0x2487 } : new ushort[] { 0x20a7, 0x20a9 };
    internal static ushort[] KeyTiles => PwStatus ? new ushort[] { 0x2815, 0x2871 } : new ushort[] { 0x2871 };

    // The item menu's heart (kHudItemHeartPieces), with 0-3 pieces of it.
    internal static ushort[] HeartPieceTiles(int pieces) => PwMenu ? Tiles(PwIcon(kPwIconHeart, System.Math.Clamp(pieces, 0, 3))) : Tiles(kHudItemHeartPieces[System.Math.Clamp(pieces, 0, 3)]);

    internal static ushort[] CrystalTiles(bool owned) => owned ? new ushort[] { 0x2D44, 0x2D45 }
        : PwMenu ? new ushort[] { 0x3144, 0x3145 } : new ushort[] { 0x3146, 0x3147 };   // (Parallel Worlds has a word there: its crystal, grey)

    /// <summary>
    /// Puts a Y item (HUD item 1-20; the bottle with <paramref name="bottle"/> 1-4) on Y as the menu does when it closes
    /// on it: Hud_UpdateEquippedItem, Hud_CloseMenu's end, then the HUD redrawn (Hud_RefreshIcon).
    /// </summary>
    internal static void EquipItem(int hudItem, int bottle)
    {
        hud_cur_item = (byte)hudItem;
        if (hudItem == kHudItem_BottleOld && kNewStyleInventory == 0 && bottle >= 1)
            link_item_bottle_index = (byte)bottle;
        if (PwMenu)
            SetBottleOnY(hudItem == kHudItem_BottleOld && bottle >= 1);
        Hud_UpdateEquippedItem();
        if (current_item_y != 5 && current_item_y != 6)
        {
            eq_debug_variable = 2;
            link_debug_value_1 = 0;
        }
        else
        {
            eq_debug_variable = 0;
        }
        Hud_RefreshIcon();
    }
}
