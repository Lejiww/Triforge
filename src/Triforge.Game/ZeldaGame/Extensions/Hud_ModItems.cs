using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding): more pages of the Y item menu for the items mods add (<see cref="GameHost.Menus.ModItems"/>).
/// Moving past the game's last item (right) or before its first (left) turns to the mods' pages, laid out like
/// the game's 5 x 4 grid (20 items a page, as many pages as needed: moving on from a page's last cell shows the
/// next); moving past their ends turns back. L / R turn the pages too (unless L and R hold items: the ItemSwitchLR
/// setting; nor with the mods' inventory pages, Api.Inventory, which L / R turn then), and marks under the box show the pages and the one shown. The boxes, cursor and name are the game's
/// own tiles, the icons the mods' pictures. Nothing here runs without mods' items: the menu is then the original one.
/// </summary>
public static partial class Hud
{
    private static bool s_modPage;   // the cursor is on the mods' page
    private static int s_modCursor;  // its slot there

    private static readonly ItemBoxGfx kModItemEmpty = new(0x20f5, 0x20f5, 0x20f5, 0x20f5);

    private static IModItemHost ModItemHost => GameHost.Menus.ModItems is { OwnedCount: > 0 } h ? h : null;

    // Hud_Init: open on the page of the equipped item.
    private static void ModItems_OnMenuOpen()
    {
        var host = ModItemHost;
        s_modPage = host != null && host.Equipped >= 0 && host.Equipped < host.OwnedCount;
        s_modCursor = s_modPage ? host.Equipped : 0;
    }

    /// <summary>
    /// Hud_NormalMenu's d-pad when there are mods' items (Y button only). True when it moved the cursor itself
    /// (on the mods' page, or from the game's page onto it).
    /// </summary>
    private static bool ModItems_MenuInput(int itemIdx, int btnIndex)
    {
        var host = ModItemHost;
        if (host == null || btnIndex != 0)
        {
            if (s_modPage && host != null)
                host.Equipped = -1;
            s_modPage = false;
            return false;
        }
        byte f = filtered_joypad_H;
        int n = host.OwnedCount;
        if (ModItems_PagesByLR && (filtered_joypad_L & (kJoypadL_L | kJoypadL_R)) != 0)
        {
            // L / R: the page before / after (the game's is page 0), round
            int pages = ModItems_Pages(n);
            int page = (ModItems_Page(n) + ((filtered_joypad_L & kJoypadL_R) != 0 ? 1 : pages - 1)) % pages;
            if (page == 0)
            {
                s_modPage = false;
                host.Equipped = -1;
                if (Hud_HaveAnyItems() && GetItemByIndex(itemIdx) == 0)
                {
                    SetItemByIndex(itemIdx, ModItems_GameItemAt(kHudItemCount - 1));
                    Hud_EquipNextItem(itemIdx);
                }
            }
            else
            {
                s_modPage = true;
                s_modCursor = (page - 1) * kHudItemCount;
                host.Equipped = s_modCursor;
            }
            sound_effect_2 = 32;
            return true;
        }
        if (!s_modPage)
        {
            if ((f & (kJoypadH_Left | kJoypadH_Right)) == 0)
                return false;
            // The game's move; past its last / before its first item it would wrap around: go to the mods' page.
            bool right = (f & kJoypadH_Right) != 0;
            byte old = GetItemByIndex(itemIdx);
            int oldPos = Hud_GetItemPosition(old);
            if (right) Hud_EquipNextItem(itemIdx); else Hud_EquipPrevItem(itemIdx);
            int newPos = Hud_GetItemPosition(GetItemByIndex(itemIdx));
            if (old != 0 && (right ? newPos > oldPos : newPos < oldPos))
                return true;
            SetItemByIndex(itemIdx, old);
            s_modPage = true;
            s_modCursor = right ? 0 : n - 1;
            host.Equipped = s_modCursor;
            return true;
        }
        s_modCursor = System.Math.Min(s_modCursor, n - 1);
        int c = s_modCursor;
        if ((f & kJoypadH_Right) != 0) c++;
        else if ((f & kJoypadH_Left) != 0) c--;
        else if ((f & kJoypadH_Down) != 0 && c + 5 < n) c += 5;
        else if ((f & kJoypadH_Up) != 0 && c - 5 >= 0) c -= 5;
        if (c >= n || c < 0)
        {
            // Back to the game's page, on its first (right) or last (left) item.
            s_modPage = false;
            host.Equipped = -1;
            if (Hud_HaveAnyItems())
            {
                SetItemByIndex(itemIdx, ModItems_GameItemAt(c >= n ? kHudItemCount - 1 : 0));
                if (c >= n) Hud_EquipNextItem(itemIdx); else Hud_EquipPrevItem(itemIdx);
            }
            return true;
        }
        s_modCursor = c;
        host.Equipped = c;
        return true;
    }

    // The game's page and the mods' (20 items each); the one shown.
    private static int ModItems_Pages(int n) => 1 + (n + kHudItemCount - 1) / kHudItemCount;
    private static int ModItems_Page(int n) => s_modPage ? 1 + System.Math.Min(s_modCursor, n - 1) / kHudItemCount : 0;
    // L / R turn the items' pages (not with ItemSwitchLR, nor with the mods' inventory pages: L / R turn those then)
    private static bool ModItems_PagesByLR => (Features.enhanced_features0 & Features.kFeatures0_SwitchLR) == 0 && GameHost.Menus.ItemMenuPageCount() == 0;

    private static int s_selCell = -1;   // the selected item's box (Hud_DrawSelectedYButtonItem), for its icon

    /// <summary>
    /// After each frame of the item menu (module 0x0E, submodule 1; the modding layer calls it): the pictures over its
    /// tiles, drawn every frame since the game redraws the tiles only when they change: the mods' icons on their
    /// page and in the selected item's box, and the pages' marks on the items' box bottom edge (row 19).
    /// </summary>
    public static void ModItems_DrawOverlay()
    {
        var host = ModItemHost;
        if (host == null || main_module_index != 0x0e || submodule_index != 1 || GetCurrentItemButtonIndex() != 0)
            return;
        int n = host.OwnedCount;
        int x0 = kNewStyleInventory != 0 ? 0 : 1;
        host.DrawPages(ModItems_Page(n), ModItems_Pages(n), ModItems_PagesByLR, (x0 + 21) * 4, ModItems_ScreenY(HUDXY(0, 19)) + 4);
        if (!s_modPage)
            return;
        var cells = kHudItemInVramPtr;
        int first = s_modCursor / kHudItemCount * kHudItemCount;   // the page of the cursor
        for (int i = 0; i < kHudItemCount && first + i < n; i++)
            host.DrawIcon(first + i, cells[i] % 32 * 8, ModItems_ScreenY(cells[i]));
        if (s_selCell >= 0 && s_modCursor < n)
            host.DrawIcon(s_modCursor, s_selCell % 32 * 8, ModItems_ScreenY(s_selCell));
    }

    private static byte ModItems_GameItemAt(int pos)
    {
        byte j = get_hud_inventory_order(pos);
        return j != 0 ? j : (byte)(pos + 1);
    }

    // Hud_DrawYButtonItems: on the mods' page, empty cells (their icons: ModItems_DrawOverlay).
    private static bool ModItems_DrawGrid()
    {
        var host = ModItemHost;
        if (!s_modPage || host == null)
            return false;
        for (int i = 0; i < kHudItemCount; i++)
            Hud_DrawItem(kHudItemInVramPtr[i], kModItemEmpty);
        return true;
    }

    // Hud_DrawSelectedYButtonItem: on the mods' page, the cursor, the icon in the box and the name.
    private static bool ModItems_DrawSelected(int dstBoxBase, byte palette)
    {
        var host = ModItemHost;
        if (!s_modPage || host == null)
            return false;
        int p = kHudItemInVramPtr[s_modCursor % kHudItemCount];
        Hud_DrawItem(dstBoxBase + HUDXY(25, 6), kModItemEmpty);
        s_selCell = dstBoxBase + HUDXY(25, 6);   // its icon: ModItems_DrawOverlay
        if ((timer_for_flashing_circle & 0x10) != 0)
            Hud_DrawFlashingCircle(p, palette);
        string name = (host.Name(s_modCursor) ?? "").ToUpperInvariant().PadRight(16);
        var text = new ushort[16];
        for (int i = 0; i < 16; i++)
            text[i] = name[i] >= 'A' && name[i] <= 'Z' ? (ushort)(0x2550 + name[i] - 'A') : (ushort)0x24f5;
        Hud_DrawNxN(dstBoxBase + HUDXY(22, 8), text, 0, 8, 2);
        return true;
    }

    // Line of a menu cell on the HUD layer, in BG3's own coordinates (the HUD's pictures follow its scroll, so they
    // slide with the menu). The renderer compares a picture's y with the line's BG3 row (y - 1 + scroll, the scroll
    // in -512..511, not wrapped): the cell's tilemap row is put in the window the screen shows now.
    private static int ModItems_ScreenY(int cell)
    {
        int vs = BG3VOFS_copy2 & 0x3ff;
        if (vs >= 0x200) vs -= 0x400;
        const int wrap = 512;   // the tilemap's 64 rows, the menu in its last 32
        int y = ((wrap / 2 + cell / 32 * 8 - vs) % wrap + wrap) % wrap;
        return (y > wrap - 16 ? y - wrap : y) + vs;   // (one half out at the top while the menu slides)
    }

    // Hud_UpdateItemBox / Hud_UpdateEquippedItem: a mod's item on Y leaves the game's item off.
    private static bool ModItems_Equipped => GameHost.Menus.ModItems is { } h && h.Equipped >= 0 && h.Equipped < h.OwnedCount;
}
