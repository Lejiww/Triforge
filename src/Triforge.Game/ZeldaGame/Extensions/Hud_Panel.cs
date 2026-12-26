using System;
using System.Collections.Generic;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: the item menu drawn elsewhere than on the game's own layer (the panel beside the game). The menu's own drawing
/// code runs into the game's buffer, which is then put back as it was with all the menu holds: the game sees nothing of it.
/// </summary>
public static partial class Hud
{
    /// <summary>An item of the menu: its 2 x 2 tiles' place, and what it is (one of the three, the others 0).</summary>
    /// <param name="Item">The game's item, 1-20 as the menu numbers them.</param>
    /// <param name="Bottle">One of the four bottles, 1-4.</param>
    /// <param name="OfMod">An item of the mods, from 1.</param>
    internal readonly record struct MenuCell(int X, int Y, int Item, int Bottle = 0, int OfMod = 0);

    internal const int MenuSide = 32;   // tiles a row, and rows

    private const int kBuffer = 0x1000, kBufferSize = MenuSide * MenuSide * 2;
    private static readonly byte[] s_keptBuffer = new byte[kBufferSize];

    /// <summary>The menu's pages: the game's, then the mods' items', 20 each.</summary>
    internal static int MenuPages => ModItemHost is { } h ? ModItems_Pages(h.OwnedCount) : 1;

    /// <summary>The page of the item on Y.</summary>
    internal static int MenuPageOfY => ModItems_Equipped ? 1 + GameHost.Menus.ModItems.Equipped / kHudItemCount : 0;

    /// <summary>
    /// The item menu's tiles as the menu would open now on page <paramref name="page"/>, 32 a row, and its items' places
    /// (<paramref name="cells"/>). With a bottle on Y the four bottles are there to choose from: in the menu's tall
    /// box, or with <paramref name="shortBottles"/> in one no higher than the pendants', which it covers.
    /// </summary>
    internal static ushort[] MenuTiles(int page, bool shortBottles, List<MenuCell> cells)
    {
        var (item, bottle, pad, circle, modPage, modCursor, selCell) = (hud_cur_item, link_item_bottle_index, joypad1L_last, timer_for_flashing_circle, s_modPage, s_modCursor, s_selCell);
        Array.Copy(g_ram, kBuffer, s_keptBuffer, 0, kBufferSize);
        try
        {
            for (int i = 0; i < MenuSide * MenuSide; i++)
                uvram_write(i, 0x207f);
            joypad1L_last = 0;   // (L, R and X held: the menu of those)
            for (byte n = 1; n <= 5 && !HoldsBottle(link_item_bottle_index); n++)   // (as it opens: the first one there is, or none)
                link_item_bottle_index = (byte)(n % 5);
            if (!Hud_DoWeHaveThisItem(hud_cur_item))
                hud_cur_item = 0;
            var host = ModItemHost;
            int ofMod = ModItems_Equipped ? host.Equipped : -1;
            page = Math.Clamp(page, 0, MenuPages - 1);

            (s_modPage, s_modCursor) = (page > 0, Math.Max(0, page - 1) * kHudItemCount);
            Hud_DrawYButtonItems();
            Hud_DrawAbilityBox();
            Hud_DrawProgressIcons();
            Hud_DrawEquipmentBox();
            // the item on Y, circled on its own page
            (s_modPage, s_modCursor) = (ofMod >= 0, Math.Max(0, ofMod));
            timer_for_flashing_circle = (byte)(page == MenuPageOfY ? 0x10 : 0);
            Hud_DrawSelectedYButtonItem();

            cells.Clear();
            for (int i = 0; i < kHudItemCount; i++)
            {
                int x = kHudItemInVramPtr[i] % MenuSide, y = kHudItemInVramPtr[i] / MenuSide;
                if (page > 0)
                {
                    int n = (page - 1) * kHudItemCount + i;
                    if (n < host.OwnedCount)
                        cells.Add(new MenuCell(x, y, 0, OfMod: n + 1));
                }
                else if (ModItems_GameItemAt(i) is var j && Hud_DoWeHaveThisItem(j))
                    cells.Add(new MenuCell(x, y, j));
            }
            if (ofMod < 0 && hud_cur_item == kHudItem_BottleOld)
                Bottles(shortBottles, cells);
            var tiles = new ushort[MenuSide * MenuSide];
            Buffer.BlockCopy(g_ram, kBuffer, tiles, 0, kBufferSize);
            return tiles;
        }
        finally
        {
            Array.Copy(s_keptBuffer, 0, g_ram, kBuffer, kBufferSize);
            (hud_cur_item, link_item_bottle_index, joypad1L_last, timer_for_flashing_circle, s_modPage, s_modCursor, s_selCell) = (item, bottle, pad, circle, modPage, modCursor, selCell);
        }
    }

    private static bool HoldsBottle(int number) => number is >= 1 and <= 4 && get_link_bottle_info(number - 1) != 0;

    private static void Bottles(bool small, List<MenuCell> cells)
    {
        const int left = 21, top = 11, right = 30, bottom = 29, small_bottom = 19;
        Hud_DrawBox(0, left, top, right, small ? small_bottom : bottom, 2);
        for (int i = 0; i < 4; i++)
        {
            int x = small ? 23 + i % 2 * 4 : 25, y = small ? 13 + i / 2 * 3 : 13 + i * 4;
            Hud_DrawItem(HUDXY(x, y), kHudItemBottles[get_link_bottle_info(i)]);
            if (HoldsBottle(i + 1))
                cells.Add(new MenuCell(x, y, 0, Bottle: i + 1));
        }
        int on = link_item_bottle_index - 1;
        Hud_DrawFlashingCircle(small ? HUDXY(23 + on % 2 * 4, 13 + on / 2 * 3) : HUDXY(25, 13 + on * 4), 7);
    }
}
