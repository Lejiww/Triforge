using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: Link's counters past the game's limits (more than 20 hearts, a bigger magic meter, more rupees, bombs and
/// arrows), for mods only. The real values live here as ints; the game's RAM keeps a stand-in of each (a "proxy")
/// in the game's own range, so every test of the game code still means the same thing:
/// - health and magic are scaled to the game's 20 hearts / 128 units (full only when really full, empty only when
///   really empty), and the places that hurt Link, spend or refill magic and grow his hearts use the real values;
/// - rupees, bombs and arrows are the real value while it fits, else just under the game's maximum (or the maximum
///   when really full); what the game adds or takes from them is added to or taken from the real value.
/// <see cref="Push"/> writes the proxies (before each frame and after every change here), <see cref="Pull"/> turns
/// what the game did to them since into real changes. Nothing here runs while <see cref="On"/> is false, which it
/// stays without mods: the original game is untouched.
/// </summary>
public static class ExtStats
{
    /// <summary>A mod lifted a limit: the game's counters go through here.</summary>
    public static bool On;

    // Limits (set by mods for the whole session; 0 / -1 = the game's own).
    /// <summary>Most health Link can reach with heart containers and pieces, eighths of a heart (game: 160).</summary>
    public static int HeartLimit = 160;
    /// <summary>Size of the magic meter in magic units (game: 128); costs stay the game's, refills are a share of the meter.</summary>
    public static int MaxMagic = 128;
    /// <summary>Most rupees (0: the game's 999, or 9999 with the "carry more rupees" option).</summary>
    public static int RupeeLimit;
    /// <summary>Most bombs / arrows (-1: the game's, by upgrade level).</summary>
    public static int BombLimit = -1, ArrowLimit = -1;

    // Real values of the game file played.
    public static int Health, MaxHealth = 24, Magic, Rupees, RupeesShown, Bombs, Arrows;

    // Proxies written last time, to see what the game changed since.
    private static int s_health, s_capacity, s_magic, s_rupees, s_shown, s_bombs, s_arrows;
    private static int s_magicCarry;
    /// <summary>A refill to full health is under way (the game asked for 20 hearts or more at once).</summary>
    internal static bool FullHeal;
    /// <summary>Health given by mods still to go through the game's heart refill (eighths of a heart).</summary>
    public static int PendingHeal;

    public static int RupeeMax => RupeeLimit > 0 ? RupeeLimit : Hud.MaxRupees();
    public static int BombMax => BombLimit >= 0 ? BombLimit : Hud.kMaxBombsForLevel[link_bomb_upgrades & 7];
    public static int ArrowMax => ArrowLimit >= 0 ? ArrowLimit : Hud.kMaxArrowsForLevel[link_arrow_upgrades & 7];

    /// <summary>The game's "full" for bombs / arrows (what its upgrade table would say).</summary>
    public static int ProxyBombMax => Math.Min(BombMax, 250);
    public static int ProxyArrowMax => Math.Min(ArrowMax, 250);
    private static int ProxyRupeeMax => Math.Min(RupeeMax, 60000);

    private static int HealthProxy(int h) =>
        MaxHealth <= 160 ? Math.Clamp(h, 0, 160) : h >= MaxHealth ? 160 : h <= 0 ? 0 : Math.Clamp(h * 160 / MaxHealth, 1, 159);
    private static int MagicProxy(int m) =>
        MaxMagic == 128 ? Math.Clamp(m, 0, 128) : m >= MaxMagic ? 128 : m <= 0 ? 0 : Math.Clamp((int)((long)m * 128 / MaxMagic), 1, 127);
    private static int CountProxy(int v, int max, int proxyMax) => v >= max ? proxyMax : Math.Min(v, Math.Max(proxyMax - 1, 0));

    /// <summary>Takes the real values from the game's (a game file without saved real values).</summary>
    public static void FromGame()
    {
        MaxHealth = link_health_capacity;
        Health = link_health_current;
        Magic = link_magic_power * MaxMagic / 128;
        Rupees = link_rupees_goal;
        RupeesShown = link_rupees_actual;
        Bombs = link_item_bombs;
        Arrows = link_num_arrows;
        FullHeal = false;
        PendingHeal = 0;
        Push();
    }

    /// <summary>Writes the game's proxies of the real values.</summary>
    public static void Push()
    {
        MaxHealth = Math.Max(MaxHealth, 8);
        Health = Math.Clamp(Health, 0, MaxHealth);
        Magic = Math.Clamp(Magic, 0, MaxMagic);
        Rupees = Math.Clamp(Rupees, 0, RupeeMax);
        RupeesShown = Math.Clamp(RupeesShown, 0, RupeeMax);
        Bombs = Math.Clamp(Bombs, 0, BombMax);
        Arrows = Math.Clamp(Arrows, 0, ArrowMax);
        link_health_capacity = (byte)(s_capacity = Math.Min(MaxHealth, 160));
        link_health_current = (byte)(s_health = HealthProxy(Health));
        link_magic_power = (byte)(s_magic = MagicProxy(Magic));
        link_rupees_goal = (ushort)(s_rupees = CountProxy(Rupees, RupeeMax, ProxyRupeeMax));
        link_rupees_actual = (ushort)(s_shown = CountProxy(RupeesShown, RupeeMax, ProxyRupeeMax));
        link_item_bombs = (byte)(s_bombs = CountProxy(Bombs, BombMax, ProxyBombMax));
        link_num_arrows = (byte)(s_arrows = CountProxy(Arrows, ArrowMax, ProxyArrowMax));
    }

    /// <summary>Turns what the game did to the proxies since the last <see cref="Push"/> into real changes.</summary>
    public static void Pull()
    {
        int cap = link_health_capacity, cur = link_health_current;
        if (cap != s_capacity && !(MaxHealth > 160 && cap == 160))
            MaxHealth = Math.Max(cap, 8);
        if (cur != s_health)
            Health = cur == 0 ? 0 : MaxHealth <= 160 ? cur : cur >= 160 ? MaxHealth
                   : Math.Clamp(Health + (cur - s_health) * MaxHealth / 160, 1, MaxHealth);
        int mag = link_magic_power;
        if (mag != s_magic)
            Magic = mag == 0 ? 0 : MaxMagic == 128 ? mag : mag >= 128 ? MaxMagic
                  : Math.Clamp(Magic + (mag - s_magic) * MaxMagic / 128, 1, MaxMagic);
        Rupees += link_rupees_goal - s_rupees;
        RupeesShown += link_rupees_actual - s_shown;
        Bombs += link_item_bombs - s_bombs;
        Arrows += link_num_arrows - s_arrows;
        Push();
    }

    /// <summary>Link loses <paramref name="amount"/> eighths of a heart; the new proxy (0: he is out of health).</summary>
    public static byte Damage(int amount)
    {
        Pull();
        Health = Math.Max(Health - amount, 0);
        Push();
        return (byte)s_health;
    }

    /// <summary>A heart container (+8 eighths); false when Link is at the limit. Full: refill all his health.</summary>
    public static bool AddHeartContainer(bool full)
    {
        Pull();
        if (MaxHealth >= HeartLimit)
            return false;
        MaxHealth += 8;
        if (full)
            FullHeal = true;
        link_hearts_filler = (byte)Math.Min(link_hearts_filler + 8, 255);
        Push();
        return true;
    }

    /// <summary>Spends magic (the game's cost, in magic units); false, nothing spent, when there is not enough.</summary>
    public static bool TakeMagic(int cost)
    {
        Pull();
        if (Magic == 0 || Magic < cost)
            return false;
        Magic -= cost;
        Push();
        return true;
    }

    /// <summary>Takes up to <paramref name="amount"/> magic; false when there was none.</summary>
    public static bool DrainMagic(int amount)
    {
        Pull();
        bool had = Magic != 0;
        Magic = Math.Max(Magic - amount, 0);
        Push();
        return had;
    }

    public static void AddMagic(int amount)
    {
        Pull();
        Magic = Math.Min(Magic + amount, MaxMagic);
        Push();
    }

    /// <summary>One step of the magic refill: one unit of the game's filler is 1/128 of the meter.</summary>
    internal static void MagicRefillStep()
    {
        s_magicCarry += MaxMagic;
        Magic = Math.Min(Magic + s_magicCarry / 128, MaxMagic);
        s_magicCarry %= 128;
    }

    /// <summary>Real values, to keep with the game file (and save states).</summary>
    public static int[] Save() => [Health, MaxHealth, Magic, Rupees, RupeesShown, Bombs, Arrows];

    public static void Load(int[] v)
    {
        if (v == null || v.Length < 7)
        {
            FromGame();
            return;
        }
        (Health, MaxHealth, Magic, Rupees, RupeesShown, Bombs, Arrows) = (v[0], v[1], v[2], v[3], v[4], v[5], v[6]);
        FullHeal = false;
        PendingHeal = 0;
        Push();
    }
}
