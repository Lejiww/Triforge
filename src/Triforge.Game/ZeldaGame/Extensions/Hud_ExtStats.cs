using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.Features;

namespace Triforge.ZeldaGame;

// Port: the HUD with Link's counters past the game's limits (ExtStats, mods only): the refill logic on the real
// values, and a HUD laid out for them: as many digits as the limits need, the hearts moved right when the numbers
// need the room, two rows of hearts as the game (the mods' layer draws more below). Each is the game's function line for line
// where the values allow it, entered from the top of the game's own when ExtStats.On.
public static partial class Hud
{
    /// <summary>Where the hearts are on the HUD (tiles), and how many the HUD's tile rows show.</summary>
    public static int ExtHeartsX = 20, ExtHeartsPerRow = 10, ExtHeartsShown = 20;
    private const int kExtHeartRows = 2;   // rows 3-4 hold the dungeon floor indicator

    /// <summary>The bombs and arrows Link can carry: the host's own numbers, else the game's by his upgrades.</summary>
    public static int BombCapacity() => GameHost.Items.BombCapacity is >= 0 and var n ? n : kMaxBombsForLevel[link_bomb_upgrades];
    public static int ArrowCapacity() => GameHost.Items.ArrowCapacity is >= 0 and var n ? n : kMaxArrowsForLevel[link_arrow_upgrades];

    /// <summary>The game's "full" bombs for the code comparing with its upgrade table.</summary>
    public static int MaxBombsNow() => ExtStats.On ? ExtStats.ProxyBombMax : BombCapacity();
    public static int MaxArrowsNow() => ExtStats.On ? ExtStats.ProxyArrowMax : ArrowCapacity();

    /// <summary>The host's rupees take four digits: the HUD leaves them their room.</summary>
    internal static bool WideCounters => GameHost.Items.RupeeCapacity >= 1000;

    /// <summary>The HUD's column (tiles) where a counter's number begins: 0 rupees, 1 bombs, 2 arrows, 3 the last digit of the keys.</summary>
    internal static int NumberColumn(int counter)
    {
        if (ExtStats.On)
        {
            var (r, b, a) = ExtDigitCounts();
            return counter switch { 0 => 8, 1 => 8 + r + 1, 2 => 8 + r + 1 + b + 1, _ => 8 + r + 1 + b + 1 + a + 1 };
        }
        int right = WideCounters || link_rupees_actual >= 1000 ? 1 : 0;
        return counter switch { 0 => 8, 1 => 12 + right, 2 => 15 + right, _ => 18 + right };
    }

    /// <summary>The HUD's column (tiles) of the arrows' picture, two tiles wide.</summary>
    internal static int ArrowsPictureColumn => NumberColumn(2) + (ExtStats.On ? (ExtDigitCounts().a - 2) / 2 : 0);

    private static int Digits(int v)
    {
        int n = 1;
        for (; v >= 10; v /= 10)
            n++;
        return n;
    }

    // Widths of the numbers: rupees, bombs, arrows (at least the game's 3, 2, 2).
    private static (int r, int b, int a) ExtDigitCounts() =>
        (Math.Max(3, Digits(ExtStats.RupeeMax)), Math.Max(2, Digits(ExtStats.BombMax)), Math.Max(2, Digits(ExtStats.ArrowMax)));

    private static void Hud_ExtLayout()
    {
        var (nr, nb, na) = ExtDigitCounts();
        int end = 8 + nr + 1 + nb + 1 + na + 1 + 1;   // rupees, bombs, arrows, key, with a tile between them
        ExtHeartsX = Math.Max(20, end + 1);
        ExtHeartsPerRow = Math.Min(10, 32 - ExtHeartsX);
        ExtHeartsShown = ExtHeartsPerRow * kExtHeartRows;
    }

    private static void Hud_RefillLogicExt()
    {
        if (overworld_map_state != 0)
            return;
        ExtStats.Pull();
        if (link_magic_filler != 0)
        {
            if (ExtStats.Magic >= ExtStats.MaxMagic)
            {
                link_magic_filler = 0;
            }
            else
            {
                link_magic_filler--;
                ExtStats.MagicRefillStep();
                if ((frame_counter & 3) == 0 && sound_effect_1 == 0)
                    sound_effect_1 = 45;
            }
        }

        int a = ExtStats.RupeesShown, goal = ExtStats.Rupees;
        if (a != goal)
        {
            // One a frame like the game; faster for big amounts so the counter still catches up in a few seconds.
            int step = 1 + Math.Abs(goal - a) / 64;
            ExtStats.RupeesShown = a < goal ? Math.Min(a + step, goal) : Math.Max(a - step, goal);
            if (sound_effect_1 == 0)
            {
                if ((rupee_sfx_sound_delay++ & 7) == 0)
                    sound_effect_1 = 41;
            }
            else
            {
                rupee_sfx_sound_delay = 0;
            }
        }
        else
        {
            rupee_sfx_sound_delay = 0;
        }

        if (link_bomb_filler != 0)
        {
            link_bomb_filler--;
            if (ExtStats.Bombs < ExtStats.BombMax)
                ExtStats.Bombs++;
        }

        if (link_arrow_filler != 0)
        {
            link_arrow_filler--;
            if (ExtStats.Arrows < ExtStats.ArrowMax)
                ExtStats.Arrows++;
            if (link_item_bow != 0 && (link_item_bow & 1) == 1)
            {
                link_item_bow++;
                Hud_RefreshIcon();
            }
        }

        if (flag_is_link_immobilized == 0 && link_hearts_filler == 0 && !ExtStats.FullHeal &&
            ExtStats.Health < kMaxHealthForLevel[Math.Min(ExtStats.MaxHealth >> 3, 20)])
        {
            if (link_lowlife_countdown_timer_beep != 0)
            {
                link_lowlife_countdown_timer_beep--;
            }
            else if (sound_effect_1 == 0)
            {
                int beep = GameHost.Menus.HeartBeep;
                if (beep < 0 ? (Features.enhanced_features0 & kFeatures0_DisableLowHealthBeep) == 0 : beep > 0)
                    sound_effect_1 = 43;
                link_lowlife_countdown_timer_beep = beep > 0 ? (byte)(beep - 1) : (byte)(32 - 1);
            }
        }

        // Mods' heals go through the refill a part at a time (the game's filler is a byte; 0xA0 means "fill all").
        if (ExtStats.PendingHeal > 0 && link_hearts_filler < 0x98)
        {
            int m = Math.Min(ExtStats.PendingHeal, 0x98 - link_hearts_filler);
            link_hearts_filler += (byte)m;
            ExtStats.PendingHeal -= m;
        }

        if (is_doing_heart_animation != 0)
            goto doing_animation;
        if (link_hearts_filler != 0 || ExtStats.FullHeal)
        {
            // The game fills 20 hearts (its whole bar) for a full refill: past 20 hearts, fill until full.
            if (link_hearts_filler >= 0xa0)
                ExtStats.FullHeal = true;
            if (ExtStats.Health < ExtStats.MaxHealth)
            {
                ExtStats.Health = Math.Min(ExtStats.Health + 8, ExtStats.MaxHealth);

                if (sound_effect_2 == 0)
                    sound_effect_2 = 13;

                if (!ExtStats.FullHeal)
                    link_hearts_filler = (byte)Math.Max(link_hearts_filler - 8, 0);
                is_doing_heart_animation++;
                animate_heart_refill_countdown = 7;
                goto doing_animation;
            }
            ExtStats.Health = ExtStats.MaxHealth;
            link_hearts_filler = 0;
            ExtStats.FullHeal = false;
        }
        ExtStats.Push();
        Hud_Update_Hearts();
        Hud_Update_Magic();
        Hud_Update_Inventory();
        flag_update_hud_in_nmi++;
        return;
    doing_animation:
        ExtStats.Push();
        Hud_Update_Magic();
        Hud_Update_Inventory();
        Hud_AnimateHeartRefill();
        flag_update_hud_in_nmi++;
    }

    // Hud_AnimateHeartRefill on the real health and the moved hearts (a heart past the HUD's rows: the mods' layer).
    private static void Hud_AnimateHeartRefillExt()
    {
        if (--animate_heart_refill_countdown != 0)
            return;
        int n = ((ExtStats.Health & ~7) - 1) >> 3;
        animate_heart_refill_countdown = 1;

        ushort[] kAnimHeartPartial = { 0x24A3, 0x24A4, 0x24A3, 0x24A0 };
        if (n >= 0 && n < ExtHeartsShown)
            hud_write(HUDXY(ExtHeartsX + n % ExtHeartsPerRow, 1 + n / ExtHeartsPerRow), kAnimHeartPartial[animate_heart_refill_countdown_subpos]);

        animate_heart_refill_countdown_subpos = (byte)((animate_heart_refill_countdown_subpos + 1) & 3);
        if (animate_heart_refill_countdown_subpos == 0)
        {
            Hud_Rebuild();
            is_doing_heart_animation = 0;
        }
    }

    private static void Hud_Update_HeartsExt()
    {
        Hud_ExtLayout();
        // The "-LIFE-" label over the hearts, and the rows emptied (the hearts may have moved).
        ushort[] kLifeLabel = { 0x288b, 0x288f, 0x24ab, 0x24ac, 0x688f, 0x688b };
        for (int x = 20; x < 32; x++)
            for (int y = 0; y <= kExtHeartRows; y++)
                if (x >= ExtHeartsX)
                    hud_write(HUDXY(x, y), 0x207f);
        for (int i = 0; i < 6; i++)
            hud_write(HUDXY(ExtHeartsX + Math.Max(ExtHeartsPerRow - 6, 0) / 2 + i, 0), kLifeLabel[i]);

        ushort[] kHudItemBoxTab1 = { 0x24A2, 0x24A2, 0x24A2 };
        ushort[] kHudItemBoxTab2 = { 0x24A2, 0x24A1, 0x24A0 };
        Hud_UpdateHeartsExt_Inner(kHudItemBoxTab1, ExtStats.MaxHealth);
        Hud_UpdateHeartsExt_Inner(kHudItemBoxTab2, (ExtStats.Health + 3) & ~3);
    }

    private static void Hud_UpdateHeartsExt_Inner(ushort[] src, int n)
    {
        for (int i = 0; n > 0 && i < ExtHeartsShown; i++, n -= 8)
            hud_write(HUDXY(ExtHeartsX + i % ExtHeartsPerRow, 1 + i / ExtHeartsPerRow), src[n >= 5 ? 2 : 1]);
    }

    private static void Hud_Update_InventoryExt()
    {
        Hud_ExtLayout();
        var (nr, nb, na) = ExtDigitCounts();
        ushort base_tile_normal = 0x2400;
        ushort base_tile_max = (Features.enhanced_features0 & kFeatures0_ShowMaxItemsInYellow) != 0 ? (ushort)0x3400 : (ushort)0x2400;

        for (int x = 8; x < ExtHeartsX; x++)
        {
            hud_write(HUDXY(x, 0), 0x207f);
            hud_write(HUDXY(x, 1), 0x207f);
        }

        // Icons centred over their numbers, as the game's are.
        int rx = 8, bx = rx + nr + 1, ax = bx + nb + 1, kx = ax + na + 1;
        hud_write(HUDXY(rx + (nr - 1) / 2, 0), 0x3ca8);
        hud_write(HUDXY(bx + (nb - 2) / 2, 0), 0x2c88);
        hud_write(HUDXY(bx + (nb - 2) / 2 + 1, 0), 0x2c89);
        hud_write(HUDXY(ax + (na - 2) / 2, 0), 0x20a7);
        hud_write(HUDXY(ax + (na - 2) / 2 + 1, 0), 0x20a9);
        hud_write(HUDXY(kx, 0), 0x2871);

        if (link_item_bow != 0)
        {
            if (link_item_bow >= 3)
            {
                hud_write(HUDXY(ax + (na - 2) / 2, 0), 0x2486);
                hud_write(HUDXY(ax + (na - 2) / 2 + 1, 0), 0x2487);
                link_item_bow = (byte)(ExtStats.Arrows != 0 ? 4 : 3);
            }
            else
            {
                link_item_bow = (byte)(ExtStats.Arrows != 0 ? 2 : 1);
            }
        }

        Hud_ExtNumber(rx, nr, ExtStats.RupeesShown, ExtStats.RupeesShown == ExtStats.RupeeMax ? base_tile_max : base_tile_normal);
        Hud_ExtNumber(bx, nb, ExtStats.Bombs, ExtStats.Bombs == ExtStats.BombMax ? base_tile_max : base_tile_normal);
        Hud_ExtNumber(ax, na, ExtStats.Arrows, ExtStats.Arrows == ExtStats.ArrowMax ? base_tile_max : base_tile_normal);

        byte[] d = new byte[4];
        d[3] = 0x7f;
        if (link_num_keys != 0xff)
            Hud_IntToDecimal(link_num_keys, d);
        hud_write(HUDXY(kx, 1), (ushort)(0x2400 | d[3]));
        if (hud_read(HUDXY(kx, 1)) == 0x247f || GameHost.Menus.HideHudKeyIcon)   // port: a mod draws its own key
            hud_write(HUDXY(kx, 0), 0x247f);
    }

    // A number on the HUD's second row with its leading zeros, as the game shows its counters.
    private static void Hud_ExtNumber(int x, int digits, int value, ushort baseTile)
    {
        for (int i = digits - 1; i >= 0; i--, value /= 10)
            hud_write(HUDXY(x + i, 1), (ushort)(baseTile | (0x90 + value % 10)));
    }
}
