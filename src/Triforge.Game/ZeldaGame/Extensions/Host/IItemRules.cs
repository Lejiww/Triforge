namespace Triforge.ZeldaGame;

/// <summary>How the items work: what they can do, what they cost, what Link wears, the prizes that drop.</summary>
public interface IItemRules
{
    /// <summary>An item's magic cost (x: kLinkItem_MagicCosts' row, consumption 0-2), the game's given.</summary>
    int MagicCost(int x, int consumption, int game);
    /// <summary>What a weapon's damage class does to an enemy of a row (index: class * 8 + row of kEnemyDamages), the game's given.</summary>
    byte WeaponDamage(int index, byte game);
    /// <summary>Whether a sword's swing sends its beam (sword: link_sword_type, healthy: Link's hearts full but half a heart), the game's given.</summary>
    bool SwordBeam(int sword, bool healthy, bool game);
    /// <summary>
    /// A game without a sword (the randomizers' "swordless"): the medallions cast with no sword; the tablets give their
    /// medallion to the Book and the hammer; the curtains the sword slashes are open from the start; the castle's
    /// barrier is broken by the hammer (no shock); Ganon (0xD6) is hurt by the hammer.
    /// </summary>
    bool MedallionsWithoutSword { get; }
    bool TabletsWithHammer { get; }
    bool CurtainsOpen { get; }
    bool HammerBreaksBarrier { get; }
    bool HammerHurtsGanon { get; }

    /// <summary>A potion's health (eighths of a heart) and magic.</summary>
    int PotionHealth { get; }
    int PotionMagic { get; }
    /// <summary>What stuns: the boomerang (1) and the hookshot (2).</summary>
    int Stuns { get; }
    /// <summary>The cape's depletion timers by magic consumption, null the game's.</summary>
    byte[] CapeDepletion { get; }
    bool ByrnaNoProtection { get; }
    bool NoFairyCatching { get; }
    bool SilverArrowsOnlyOnGanon { get; }
    /// <summary>What the powder turns a bubble into.</summary>
    byte PowderFairy { get; }

    /// <summary>The prize that drops in place of the game's prize <paramref name="type"/>.</summary>
    byte Prize(byte type);
    /// <summary>The prizes' tables, null / -1 the game's: the enemies' 56, a pulled tree's three, the rupee crab's each
    /// and last, a stunned enemy's, the saved fish's.</summary>
    byte[] PrizePacks { get; }
    /// <summary>The game data's own chances of the enemies' packs (7: the random number's mask, 0 each time, 1 half
    /// the time...; 255 never), null the game's.</summary>
    byte[] PrizeMasks { get; }
    /// <summary>What each secret of bushes, rocks, pots gives (22 sprite types by secret code - 1; 0 nothing), null the game's.</summary>
    byte[] SecretItems { get; }
    /// <summary>Outdoors, a secret comes out when the random number and this are 0 (the game's 8: half the time; -1 never).</summary>
    int SecretOutdoorMask { get; }
    /// <summary>The digging game's four prizes (sprite types), null the game's.</summary>
    byte[] DigPrizes { get; }
    byte[] TreePullPrizes { get; }
    int CrabPrize { get; }
    int CrabLastPrize { get; }
    int StunPrize { get; }
    int FishPrize { get; }

    /// <summary>The bow shooting rupees (the randomizers' "retro" bow): each arrow costs that many rupees (0: the game's
    /// arrows), and only once the rupee quiver is had.</summary>
    int ArrowRupees { get; }
    int SilverArrowRupees { get; }
    bool RupeeQuiver { get; }

    /// <summary>Universal small keys (the randomizers' "retro"): one count for every dungeon, shown and kept outside the
    /// dungeons too (the game: none there, 0xFF).</summary>
    bool UniversalKeys { get; }

    /// <summary>Link wears a lesser sword / shield / armor than he owns: the best owned (what the story's checks and
    /// the save see), -1 when he wears his best.</summary>
    int RealSword { get; }
    int RealShield { get; }
    int RealArmor { get; }

    /// <summary>A sprite checks what Link's shield stops (fireballs: 2 and up, beams: 3): the shield level to use, from <paramref name="shield"/>.</summary>
    int ShieldLevel(int shield);

    /// <summary>An ancilla's behavior this frame (Link's arrow, bomb, a spell...): true when another one ran instead of the game's.</summary>
    bool RunsOwnAncilla(int k);
    /// <summary>Ancilla k is about to run its frame (a mod's look notes the OAM as it is).</summary>
    void AncillaDrawing(int k);
    /// <summary>Ancilla k has run its frame (a mod's look may take the place of what it drew).</summary>
    void AncillaDrawn(int k);
}
