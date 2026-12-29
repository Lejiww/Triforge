using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// CodeDifference.WideStatusDisplay and CodeDifference.ItemMenuOf24: Parallel Worlds' status display and item menu. Its
/// status display is a template of its own with a lying magic gauge, the item's box at the right, rupees and keys on the
/// picture's last rows and the place's name between them; its menu has one page of 24 places (each bottle its own), the
/// medallions, the equipment, the dungeon's things and a clock around them. What it draws is read from its ROM
/// (RomLayout.ParallelWorlds' CodeTables, kPw_*); the addresses are its code's (bank 0D). The mods' items use the same
/// 24 places (Hud_ModItems).
/// </summary>
public static partial class Hud
{
    private static bool PwStatus => GameCode.Has(CodeDifference.WideStatusDisplay);
    private static bool PwMenu => GameCode.Has(CodeDifference.ItemMenuOf24);

    /// <summary>The tiles the status display takes in the video memory, 32 a row (165; its whole picture: 00:8B7D).</summary>
    internal static int StatusDisplayTiles => PwStatus ? kStatusTilesMost : 165;
    internal const int kStatusTilesMost = 0x300;

    /// <summary>The status display has parts at the picture's foot too, and its own places for them all (PwPieceTiles).</summary>
    internal static bool StatusIsHigh => PwStatus;

    // The pieces of its display (HudPiece): the item's box has the bombs' and arrows' count in it.
    private static (int X, int Y, int W, int H) PwPieceTiles(HudPiece piece) => piece switch
    {
        HudPiece.Magic => (3, 2, 10, 2),
        HudPiece.ItemBox => (25, 0, 4, 4),
        HudPiece.Rupees => (3, 22, 5, 2),
        HudPiece.Keys => (3, 20, 2, 2),
        HudPiece.Life => (kPwHearts, 0, 10, 2),
        HudPiece.Floor => (25, 4, 2, 2),
        HudPiece.PlaceName => (10, 23, 20, 1),
        _ => default,
    };

    private static readonly ushort[] PwSampleKeys = { 0x2815, 0x2401, 0x2871, 0x2402 };

    // Its display as a new player has it, for a screen where the game shows none (SampleTiles).
    private static ushort[] PwSampleTiles()
    {
        var t = new ushort[kStatusTilesMost];
        System.Array.Fill(t, (ushort)0x207f);
        VersionTables.Words("kPw_StatusTemplate", new ushort[140]).CopyTo(t, 0);
        for (int x = 0; x < 3; x++)
            t[kPwHearts + x] = 0x24A0;
        for (int x = 4; x < 12; x++)
            (t[2 * 32 + x], t[3 * 32 + x]) = ((ushort)0x3c5e, (ushort)0xbc5e);
        var bow = PwIconOfItem(1, 1);
        (t[32 + 26], t[32 + 27], t[64 + 26], t[64 + 27]) = (bow.v0, bow.v1, bow.v2, bow.v3);
        (t[22 * 32 + 3], t[23 * 32 + 3]) = ((ushort)0x3C16, (ushort)0x3CA8);
        for (int x = 4; x < 8; x++)
            (t[22 * 32 + x], t[23 * 32 + x]) = ((ushort)0x2401, (ushort)0x2402);
        VersionTables.Words("kPw_PlaceNames", new ushort[20])[..20].CopyTo(t, 23 * 32 + 10);
        return t;
    }

    // 7F:5021: the bottle of link_item_bottle_index is on Y (its place 16 holds the shovel otherwise)
    private const int kPwBottleEquipped = 0x15021;
    internal static void NoBottleOnY()
    {
        if (ShovelHasItsPlace)
            g_ram[0x15020] = g_ram[kPwBottleEquipped] = 0;
    }
    internal static bool BottleOnY => ShovelHasItsPlace ? g_ram[kPwBottleEquipped] == 1 : hud_cur_item == kHudItem_BottleOld;
    private static void SetBottleOnY(bool isOnY)
    {
        if (ShovelHasItsPlace)
            g_ram[kPwBottleEquipped] = (byte)(isOnY ? 1 : 0);
    }
    private static bool ShovelHasItsPlace => GameCode.Has(CodeDifference.ShovelHasItsPlace);
    // 7E:CD00: the status display stays as it is in the video memory (a message is open there)
    internal const int kPwStatusHeld = 0xCD00;
    // 7E:E000 / E001: its clock, hours and minutes
    internal const int kPwHours = 0xE000, kPwMinutes = 0xE001;

    private const int kPwHearts = 6 / 2;   // 7E:C706

    private const int kPwIcons = 0xF629;   // where kPw_Icons starts in its bank 0D

    // the item menu's pictures, by their address in its bank 0D
    private const int kPwIconFlute = 0xF711, kPwIconBottles = 0xF751;

    /// <summary>The 24 places of its item menu, in the menu's tiles (0D:E5A4).</summary>
    private static ushort[] PwMenuPlaces => s_pwPlaces ??= System.Array.ConvertAll(
        VersionTables.Words("kPw_MenuPlaces", new ushort[24]), a => (ushort)((a - 0x1000) >> 1));
    private static ushort[] s_pwPlaces;

    private static ItemBoxGfx PwIcon(int address, int value)
    {
        byte[] t = VersionTables.Bytes("kPw_Icons", new byte[8]);
        int at = address - kPwIcons + value * 8;
        if (at < 0 || at + 8 > t.Length)
            return kHudItemEmpty[0];
        ushort W(int i) => (ushort)(t[at + i] | t[at + i + 1] << 8);
        return new ItemBoxGfx(W(0), W(2), W(4), W(6));
    }

    /// <summary>The picture of a Y item (1-20: 0D:FA93's pointers; 16 is its shovel; 21-24 the bottles).</summary>
    private static ItemBoxGfx PwIconOfItem(int item, int value)
    {
        ushort[] pointers = VersionTables.Words("kPw_IconTables", new ushort[33]);
        return PwIcon(item >= kHudItem_Bottle1 ? kPwIconBottles : item == kHudItem_BottleOld ? kPwIconFlute : pointers[item - 1], value);
    }

    /// <summary>The menu's picture of its shovel, owned or its empty place.</summary>
    internal static ushort[] ShovelTiles(bool owned) => Tiles(PwIcon(kPwIconFlute, owned ? 1 : 0));

    // Hud_GetIconForItem
    private static ItemBoxGfx PwIconNow(int i)
    {
        if (i >= kHudItem_Bottle1)
            return PwIcon(kPwIconBottles, get_link_bottle_info(i - kHudItem_Bottle1));
        if (i == kHudItem_BottleOld && BottleOnY)
            return PwIcon(kPwIconBottles, link_item_bottle_index != 0 ? get_link_bottle_info(link_item_bottle_index - 1) : 0);
        if (i == kHudItem_BottleOld && !ShovelHasItsPlace)
            return PwIcon(kPwIconBottles, 0);   // (its place in the menu stays empty)
        int value = get_link_item(i - 1);
        return PwIconOfItem(i, i == kHudItem_Bombs && value != 0 ? 1 : value);
    }

    /// <summary>0D:E594: a bottle the menu's cursor finds is the one in use. (Always true: asked for a full bottle's place.)</summary>
    private static bool PwMenu_BottleFound(int item)
    {
        if (PwMenu)
            link_item_bottle_index = (byte)(item - kHudItem_Bottle1 + 1);
        return true;
    }

    /// <summary>All the pictures of an item (Hud_GetItemBoxPtr: 0 the bow's), as kHudItemBoxGfxPtrs has them.</summary>
    private static ItemBoxGfx[] PwIconsOf(int table)
    {
        ushort[] pointers = VersionTables.Words("kPw_IconTables", new ushort[33]);
        int from = pointers[table], to = 0xF931;
        foreach (ushort p in pointers)
            if (p > from && p < to)
                to = p;
        var icons = new ItemBoxGfx[(to - from) / 8];
        for (int i = 0; i < icons.Length; i++)
            icons[i] = PwIcon(from, i);
        return icons;
    }

    // ---------------------------------------------------------------- the status display

    /// <summary>RebuildHUD (0D:FA70).</summary>
    private static void PwStatus_Rebuild()
    {
        g_ram[kPwStatusHeld] = 0;   // 0D:B06D
        ushort[] template = VersionTables.Words("kPw_StatusTemplate", new ushort[140]);   // 0D:FE77
        for (int i = 0; i < template.Length; i++)
            hud_write(i, template[i]);
        if (link_item_bow != 0)   // 0D:FAFD
        {
            int silver = link_item_bow >= 3 ? 2 : 0;
            link_item_bow = (byte)(1 + silver + (link_num_arrows != 0 ? 1 : 0));
        }
        PwStatus_ItemBox();
        PwStatus_Hearts();
        PwStatus_Counters();
        flag_update_hud_in_nmi++;
    }

    /// <summary>UpdateHUDBuffer from its hearts on (0D:FB94), then the place's name (20:A7D3): each frame.</summary>
    private static void PwStatus_EachFrame()
    {
        PwStatus_Hearts();
        PwStatus_Counters();
        PwStatus_PlaceName();
    }

    private const int kBox = 0x74 / 2;   // 0D:FB74: its item box, in the HUD's buffer

    /// <summary>Port: the column of the item box's picture in the HUD's buffer, for the mods' layer that draws over it.</summary>
    internal static int ItemBoxColumn => GameCode.Has(CodeDifference.WideStatusDisplay) ? kBox % 32 : 5;

    private static void PwStatus_ItemBox()
    {
        if (ModItems_Equipped)   // port: a mod's item on Y; the mods' layer draws its icon over the box
        {
            Hud_DrawItem_Hud(kBox, kModItemEmpty);
            return;
        }
        if (hud_cur_item >= kHudItem_Bottle1)   // 0D:FADE, EA78: a bottle's place is the 16th once it is on Y
        {
            SetBottleOnY(true);
            hud_cur_item = kHudItem_BottleOld;
        }
        if (hud_cur_item != 0)
            Hud_DrawItem_Hud(kBox, Hud_GetIconForItem(hud_cur_item));
    }

    private static void PwStatus_Hearts()
    {
        if (ExtStats.On) { Hud_Update_HeartsExt(); return; }   // port: Link's counters past the game's limits (mods)
        Hud_UpdateHearts_Inner(kPwHearts, new ushort[] { 0x24A2, 0x24A2, 0x24A2 }, link_health_capacity);
        Hud_UpdateHearts_Inner(kPwHearts, new ushort[] { 0x24A2, 0x24A1, 0x24A0 }, (link_health_current + 3) & 0xfc);
    }

    /// <summary>0D:FC09: the magic, the rupees, what the item on Y counts, the keys.</summary>
    private static void PwStatus_Counters()
    {
        // the gauge: full tiles, the one it ends in, empty ones (0D:FDEF: how many bytes in, the tile)
        const int kGauge = 0x88 / 2, kGaugeTiles = 8;
        byte[] gauge = VersionTables.Bytes("kPw_MagicGauge", new byte[132]);
        int entry = (link_magic_power + 3) & 0xfc, end = gauge[entry] / 2;
        for (int x = 0; x < kGaugeTiles; x++)
        {
            byte tile = x < end ? (byte)0x5e : x == end ? gauge[entry + 1] : (byte)0x4f;
            for (int row = 0; row < 2; row++)   // (0D:E900: the tile's low byte, twice)
                g_ram[0xC700 + (kGauge + x + row * 32) * 2] = tile;
        }

        const int kRupees = 0x588 / 2;   // 7E:CC88
        byte[] d = new byte[4];
        Hud_IntToDecimal(link_rupees_actual, d);
        for (int i = 0; i < 4; i++)
            Hud_DrawTallDigit(kRupees + i, d[i], InYellow(link_rupees_actual >= 9999));
        hud_write(kRupees - 1, 0x3C16);
        hud_write(kRupees + 31, 0x3CA8);

        // 0D:FFAF, 00:E852: magic comes back by itself, and the display goes to the video memory, but for a message
        if (g_ram[kPwStatusHeld] == 0)
        {
            if (PwMagicComesBack() && link_magic_power != 0x80)
                link_magic_power++;
            flag_update_hud_in_nmi = 1;
        }
        else
            flag_update_hud_in_nmi = 0;

        const int kCount = 0xF4 / 2;
        int count = ModItems_Equipped ? -1 : hud_cur_item == 1 ? link_num_arrows : hud_cur_item == kHudItem_Bombs ? link_item_bombs : -1;
        if (count >= 0)
        {
            Hud_IntToDecimal((uint)count, d);
            int color = InYellow(count >= (hud_cur_item == 1 ? ArrowCapacity() : BombCapacity()));
            hud_write(kCount, (ushort)(color | d[2]));
            hud_write(kCount + 1, (ushort)(color | d[3]));
        }
        else
        {
            hud_write(kCount, 0xA85B);
            hud_write(kCount + 1, 0xA85B);
        }

        const int kKeys = 0x506 / 2;   // 7E:CC06
        if (link_num_keys == 0xff)
        {
            hud_write(kKeys, 0x207F);
            hud_write(kKeys + 1, 0x207F);
            hud_write(kKeys + 32, 0x207F);
            hud_write(kKeys + 33, 0x207F);
        }
        else
        {
            Hud_IntToDecimal(link_num_keys, d);
            Hud_DrawTallDigit(kKeys + 1, d[3], 0x2400);
            hud_write(kKeys, 0x2815);
            hud_write(kKeys + 32, 0x2871);
        }
    }

    // port: the option, as the game's own display has it (Hud_Update_Inventory)
    private static int InYellow(bool full) => full && (Features.enhanced_features0 & Features.kFeatures0_ShowMaxItemsInYellow) != 0 ? 0x3400 : 0x2400;

    private static void Hud_DrawTallDigit(int at, int digit, int color)
    {
        int tile = color | ((digit & 0xf) * 2 + 1);
        hud_write(at, (ushort)tile);
        hud_write(at + 32, (ushort)(tile + 1));
    }

    /// <summary>07:FE40: one magic each 128, 64 or 32 frames with none, one or both of the items of the medallions'
    /// places 1 and 3.</summary>
    private static bool PwMagicComesBack()
    {
        int i = (link_item_bombos_medallion << 1 | link_item_quake_medallion) & 7;
        byte[] wait = VersionTables.Bytes("kPw_MagicWait", new byte[] { 0x7f, 0x3f, 0x3f, 0x1f, 0xff, 0xff, 0xff, 0xff });
        return (frame_counter & wait[i]) == 0;
    }

    /// <summary>20:A7D3: the name of the place on the last rows: the area's, or the entrance's, its floor's in the tower.</summary>
    private static void PwStatus_PlaceName()
    {
        const int kName = 0x5D4 / 2, kLength = 20;   // 7E:CCD4
        int name = PwPlaceNumber();
        ushort[] names = VersionTables.Words("kPw_PlaceNames", new ushort[kLength]);
        for (int i = 0; i < kLength; i++)
            hud_write(kName + i, name * kLength + i < names.Length ? names[name * kLength + i] : (ushort)0);
    }

    /// <summary>The line of kPw_PlaceNames for where Link is.</summary>
    internal static int PwPlaceNumber()
    {
        int name;
        if (player_is_indoors != 0)
        {
            byte[] ofEntrance = VersionTables.Bytes("kPw_NameOfEntrance", new byte[133]);
            name = which_entrance < ofEntrance.Length ? ofEntrance[which_entrance] : 0;
            if (name == 0xff)
                name = PwNameOfRoom(dungeon_room_index);
            if (name == 0)
                name = 1;   // (none)
        }
        else
        {
            name = overworld_screen_index;
            if (name == 0x80 && dungeon_room_index == 0x181)
                name = 0x82;
        }
        return name;
    }

    // 20:A720
    private static int PwNameOfRoom(int room) => room switch
    {
        0x51 => 0x92,
        0x12 => 0x9a,
        0x02 => 0x99,
        < 0x23 => 0x98,
        0x41 => 0x96,
        < 0x43 => 0x97,
        0x70 => 0x93,
        < 0x63 => 0x91,
        0x80 or 0x81 => 0x94,
        _ => 0x95,
    };

    // ---------------------------------------------------------------- the item menu

    /// <summary>0D:E5D4: a bottle on Y is found again at its own place when the menu opens.</summary>
    private static void PwMenu_FindBottle()
    {
        if (hud_cur_item != kHudItem_BottleOld || !BottleOnY)
            return;
        SetBottleOnY(false);
        hud_cur_item = (byte)(link_item_bottle_index + kHudItem_Bottle1 - 1);
    }

    /// <summary>ItemMenu_Initialize's drawing (0D:DDB1): the frame, then all that is in it.</summary>
    private static void PwMenu_Draw()
    {
        PwMenu_DrawFrame();
        PwMenu_DrawItems();
        PwMenu_DrawDungeonThings();
        PwMenu_DrawNameBox();
        PwMenu_DrawStory();
        PwMenu_DrawEquipment();
        PwMenu_DrawClock();
    }

    // 0D:E3D9
    private static void PwMenu_DrawFrame()
    {
        const int kTop = 0x1C2 / 2, kBottom = 0x682 / 2, kWide = 28, kHigh = 18;
        uvram_write(kTop, 0x2CFB);
        uvram_write(kTop + kWide + 1, 0x6CFB);
        uvram_write(kBottom, 0xACFB);
        uvram_write(kBottom + kWide + 1, 0xECFB);
        for (int y = 0; y < kHigh; y++)
        {
            uvram_write(kTop + 32 * (y + 1), 0x2CFC);
            uvram_write(kTop + 32 * (y + 1) + kWide + 1, 0x6CFC);
        }
        for (int x = 1; x <= kWide; x++)
        {
            uvram_write(kTop + x, 0x2C82);
            uvram_write(kBottom + x, 0xAC82);
            uvram_write(kTop + 32 + x, 0x2C83);
            uvram_write(kTop + 64 + x, 0x2C83);
        }
        for (int x = 0; x < 9; x++)   // its title: two rows, the letters' tiles by turns
        {
            uvram_write(0x216 / 2 + x, (ushort)(0x2C17 + x * 2));
            uvram_write(0x256 / 2 + x, (ushort)(0x2C18 + x * 2));
        }
    }

    // 0D:E479
    private static void PwMenu_DrawItems()
    {
        for (int y = 0; y < 13; y++)
            for (int x = 0; x < 19; x++)
                uvram_write(0x284 / 2 + 32 * y + x, 0x2CF5);
        if (ModItems_DrawGrid())   // port: mods' items page
            return;
        ushort[] places = PwMenuPlaces;
        for (int i = 0; i < places.Length; i++)
        {
            int j = get_hud_inventory_order(i);
            Hud_DrawItem(places[i], Hud_GetIconForItem(j == 0 ? i + 1 : j));
        }
    }

    // 0D:E544, EE57: the line between, the big key, the compass and the map of the dungeon
    private static void PwMenu_DrawDungeonThings()
    {
        for (int y = 0; y < 13; y++)
        {
            uvram_write(0x2AA / 2 + 32 * y, 0x2D24);
            for (int x = 1; x < 9; x++)
                uvram_write(0x2AA / 2 + 32 * y + x, 0x2CF5);
        }
        uvram_write(0x32A / 2, 0x2D23);
        for (int x = 0; x < 8; x++)
            uvram_write(0x32C / 2 + x, 0x2D21);
        bool Has(ushort bits, int modThing) => DungeonStore.IsMod(cur_palace_index_x2) ? DungeonStore.Has(cur_palace_index_x2, modThing)   // port
            : cur_palace_index_x2 != 0xff && (bits << (cur_palace_index_x2 >> 1) & 0x8000) != 0;
        if (Has(link_dungeon_map, DungeonStore.Map))
            Hud_DrawItem(0x2AC / 2, PwIcon(kPwIconMap, 1));
        if (Has(link_compass, DungeonStore.Compass))
            Hud_DrawItem(0x2B2 / 2, PwIcon(kPwIconCompass, 1));
        if (Has(link_bigkey, DungeonStore.BigKey) && !GameHost.Menus.HideMenuBigKey)   // port: a mod draws its own big key there
            Hud_DrawItem(0x2B8 / 2, PwIcon(kPwIconBigKey, 1 + CheckPalaceItemPosession()));
    }

    // 0D:E6A4: the box of the item's name
    private static void PwMenu_DrawNameBox()
    {
        const int kLeft = 0x68E / 2, kWide = 16;
        for (int x = 1; x <= kWide; x++)
        {
            uvram_write(kLeft + x, 0x2C32);
            uvram_write(kLeft + 32 + x, 0x2CF5);
            uvram_write(kLeft + 64 + x, 0x2CF2);
        }
        for (int row = 0; row < 3; row++)
        {
            ushort side = row switch { 0 => 0x2C31, 1 => 0x2CF0, _ => 0x2CF1 };
            uvram_write(kLeft + 32 * row, side);
            uvram_write(kLeft + 32 * row + kWide + 1, (ushort)(side | 0x4000));
        }
    }

    private static readonly ushort[] kPwCrystalPlaces = { 0x3EE / 2, 0x3F6 / 2, 0x4AC / 2, 0x4B2 / 2, 0x4B8 / 2, 0x56E / 2, 0x576 / 2 };
    private static readonly (int At, int Icon)[] kPwPendantPlaces = { (0x3F2 / 2, 0xF8D1), (0x4EE / 2, 0xF8E1), (0x4F6 / 2, 0xF8F1) };

    // 0D:E6EA: the seven of link_has_crystals and the three of link_which_pendants, under their word
    private static void PwMenu_DrawStory()
    {
        for (int i = 0; i < s_pwStoryWord.Length; i++)
            uvram_write(0x36C / 2 + i, (ushort)(0x2D50 + s_pwStoryWord[i] - 'A'));
        for (int i = 0; i < kPwCrystalPlaces.Length; i++)
        {
            if ((link_has_crystals & 1 << i) == 0)
                continue;
            uvram_write(kPwCrystalPlaces[i], 0x2D44);
            uvram_write(kPwCrystalPlaces[i] + 1, 0x2D45);
        }
        for (int i = 0; i < kPwPendantPlaces.Length; i++)
            Hud_DrawItem(kPwPendantPlaces[i].At, PwIcon(kPwPendantPlaces[i].Icon, link_which_pendants >> i & 1));
    }
    private const string s_pwStoryWord = "KEYITEMS";

    // the equipment's pictures in its bank 0D: sword, shield, armor, gloves, boots, flippers, pearl (0D:E800)
    private static readonly int[] kPwEquipment = { 0xF839, 0xF861, 0xF881, 0xF7E9, 0xF801, 0xF811, 0xF821 };
    private const int kPwIconHeart = 0xF911, kPwIconMap = 0xF8C1, kPwIconCompass = 0xF899, kPwIconBigKey = 0xF8A9;

    private static ushort[] PwEquipmentTiles(int kind, int level)
    {
        int[] most = { 4, 3, 2, 2, 1, 1, 1 };
        kind = System.Math.Clamp(kind, 0, most.Length - 1);
        return Tiles(PwIcon(kPwEquipment[kind], System.Math.Clamp(level, 0, most[kind])));
    }

    /// <summary>The menu's pictures of a dungeon's map, compass and big key; null in the other versions (their tiles are fixed).</summary>
    internal static ushort[] DungeonThingTiles(int thing) => !PwMenu ? null
        : Tiles(PwIcon(thing switch { 0 => kPwIconMap, 1 => kPwIconCompass, _ => kPwIconBigKey }, 1));

    /// <summary>The item on Y is its shovel, in the place the bottles have in the other versions.</summary>
    internal static bool ShovelOnY => PwMenu && hud_cur_item == kHudItem_BottleOld && !BottleOnY;

    // 0D:E800: gloves, boots, flippers, pearl; shield, armor, sword's places; the pieces of heart; the half magic
    private static void PwMenu_DrawEquipment()
    {
        for (int x = 0; x < 28; x++)
        {
            uvram_write(0x5C4 / 2 + x, 0x2D21);
            uvram_write(0x604 / 2 + x, 0x2CF5);
            uvram_write(0x644 / 2 + x, 0x2CF5);
        }
        uvram_write(0x5EA / 2, 0x2D22);
        Hud_DrawItem(0x60C / 2, PwIcon(0xF7E9, link_item_gloves));
        Hud_DrawItem(0x612 / 2, PwIcon(0xF801, link_item_boots));
        Hud_DrawItem(0x618 / 2, PwIcon(0xF811, link_item_flippers));
        Hud_DrawItem(0x61E / 2, PwIcon(0xF821, link_item_moon_pearl));
        Hud_DrawItem(0x62A / 2, PwIcon(0xF839, link_sword_type == 0xff ? 0 : link_sword_type));
        Hud_DrawItem(0x624 / 2, PwIcon(0xF861, link_shield_type));
        Hud_DrawItem(0x630 / 2, PwIcon(0xF881, link_armor));
        Hud_DrawItem(0x636 / 2, PwIcon(kPwIconHeart, link_heart_pieces));
        if (link_magic_consumption != 0)
        {
            Hud_DrawItem(0x606 / 2, new ItemBoxGfx(0x2D36, (link_magic_consumption & 2) != 0 ? (ushort)0x2D35 : (ushort)0x2D37, 0x2D46, 0x2D47));
        }
    }

    // 0D:E9A9, E920: the clock, once the story has one, over the frame's left; a second empty box at its right with
    // the mark of its second quest (7E:F358)
    private static void PwMenu_DrawClock()
    {
        const int kWide = 10, kClock = 0x144 / 2, kSecond = 0x168 / 2;
        ushort[] box = VersionTables.Words("kPw_ClockBox", new ushort[40]);
        if (g_ram[0xF358] != 0)
        {
            for (int row = 0; row < 3; row++)
                for (int x = 0; x < kWide; x++)
                    uvram_write(kSecond + 32 * row + x, box[row * kWide + x]);
        }
        for (int x = 0; x < kWide; x++)
        {
            uvram_write(kClock + x, box[x]);
            uvram_write(kClock + 32 + x, box[30 + x]);
            uvram_write(kClock + 64 + x, box[20 + x]);
        }
        if (sram_progress_indicator < 2 && !ParallelWorlds.Remodel)   // 0D:EA48: the clock starts with the morning
            return;
        byte[] d = new byte[4];
        Hud_IntToDecimal(g_ram[kPwHours], d);
        uvram_write(0x18C / 2, (ushort)(0x2400 | d[2]));
        uvram_write(0x18E / 2, (ushort)(0x2400 | d[3]));
        Hud_IntToDecimal(g_ram[kPwMinutes], d);
        uvram_write(0x192 / 2, (ushort)(0x2400 | d[2]));
        uvram_write(0x194 / 2, (ushort)(0x2400 | d[3]));
        uvram_write(0x186 / 2, 0x257C);
        uvram_write(0x188 / 2, 0x257D);
        uvram_write(0x190 / 2, 0x257F);
    }

    /// <summary>DrawEquippedYItem (0D:EB3A): the cursor, and the item's name on one row at the foot.</summary>
    private static void PwMenu_DrawSelected()
    {
        const int kName = 0x6D0 / 2;
        int button = GetCurrentItemButtonIndex();
        int item = GetItemByIndex(GetCurrentItemButtonPtr(button));
        if (button == 0 && ModItems_DrawSelected(0, 7))   // port: mods' items page
            return;
        if (item != 0 && (timer_for_flashing_circle & 0x10) != 0)
            Hud_DrawFlashingCircle(PwMenuPlaces[Hud_GetItemPosition(item)], kSwitchLR_palettes[button]);
        ushort[] text = PwItemName(item);
        for (int i = 0; i < text.Length; i++)
            uvram_write(kName + i, text[i]);
    }

    /// <summary>The name its menu writes of an item, 16 tiles in one line.</summary>
    private static ushort[] PwItemName(int item)
    {
        const int kLength = 16;
        ushort[] text = new ushort[kLength];
        System.Array.Fill(text, (ushort)0x24F5);
        if (item != 0)
        {
            var (table, line) = PwNameOf(item);
            ushort[] words = VersionTables.Words(table, new ushort[kLength]);
            if (item >= kHudItem_Bottle1 && get_link_bottle_info(item - kHudItem_Bottle1) == 9)   // port: a mod's
                (words, line) = (HeldBottleText(item - kHudItem_Bottle1), 0);
            for (int i = 0; i < kLength && line >= 0 && line * kLength + i < words.Length; i++)
                text[i] = words[line * kLength + i];
        }
        return text;
    }

    /// <summary>Port: the item on Y by its place in the menu (its 16th is the shovel; a bottle on Y takes that number).</summary>
    private static byte ItemOnY => PwMenu && hud_cur_item == kHudItem_BottleOld && BottleOnY && link_item_bottle_index != 0
        ? (byte)(link_item_bottle_index + kHudItem_Bottle1 - 1) : hud_cur_item;

    /// <summary>Port: an item chosen in play (L and R) put on Y, as from the menu.</summary>
    private static void PutOnY(byte item)
    {
        if (PwMenu)
        {
            SetBottleOnY(false);
            if (item >= kHudItem_Bottle1)
                link_item_bottle_index = (byte)(item - kHudItem_Bottle1 + 1);
        }
        hud_cur_item = item;
    }

    /// <summary>Port: an item's picture in the line of items (<see cref="LineItems"/>), as the menu has it at its place.</summary>
    internal static ushort[] LineIcon(int hudItem) => PwMenu && hudItem == kHudItem_BottleOld ? ShovelTiles(true) : IconTiles(hudItem);

    // 0D:EBB0
    private static (string Table, int Line) PwNameOf(int item) => item switch
    {
        >= kHudItem_Bottle1 => ("kHudBottlesItemText", get_link_bottle_info(item - kHudItem_Bottle1) - 1),
        kHudItem_Mushroom when link_item_mushroom > 1 => ("kHudMushroomItemText", link_item_mushroom - 2),
        20 when link_item_mirror > 1 => ("kHudMirrorItemText", link_item_mirror - 2),
        kHudItem_Flute when link_item_flute > 1 => ("kHudFluteItemText", link_item_flute - 2),
        1 when link_item_bow > 1 => ("kHudBowItemText", link_item_bow - 2),
        kHudItem_Shovel => ("kHudItemText", 12),   // (0D:EAD1: the shovel's words are the flute's place's)
        _ => ("kHudItemText", item - 1),
    };
}
