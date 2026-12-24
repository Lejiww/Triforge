using System;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>
/// How strong the items are (the randomizers' "item functionality"). Everything is the game's own in the
/// original game; a mod changes what it wants (for every game file, until it calls <see cref="Reset"/>).
/// </summary>
public sealed partial class ItemFunctions
{
    /// <summary>The one ItemFunctions (<c>Game</c> gives it).</summary>
    internal static readonly ItemFunctions Instance = new();

    private ItemFunctions() { }

    /// <summary>
    /// What each weapon's damage class does to the enemies of each row (128: class * 8 + row - the class: 0 boomerang,
    /// 1-4 the swords, 5 thrown things, 6 arrows, 7 hookshot, 8 bombs, 9 silver arrows, 10 powder, 11 fire rod, 12 ice
    /// rod, 13 Bombos, 14 Ether, 15 Quake; the row: each enemy type's for that class, kEnemyDamageData): hit points, or
    /// 249 a fairy, 250 a slime, 251/252/255 stun, 253 burn, 254 freeze. -1 (or null): the game's.
    /// </summary>
    public int[] WeaponDamages
    {
        get => ModHost.Items.WeaponDamages;
        set => ModHost.Items.WeaponDamages = value == null ? null : value.Length == 128 ? (int[])value.Clone() : throw new ArgumentException("128 damages");
    }

    /// <summary>The first sword whose swing sends a beam (1 the fighter's, 2 the Master Sword - the game's -, 3, 4; 0 none; null: the game's).</summary>
    public int? SwordBeamFrom
    {
        get => ModHost.Items.BeamFrom < 0 ? null : ModHost.Items.BeamFrom;
        set => ModHost.Items.BeamFrom = value is int v ? Math.Clamp(v, 0, 4) : -1;
    }

    /// <summary>The beam whatever Link's hearts (the game's: only with his hearts full, but half a heart).</summary>
    public bool SwordBeamAtAnyHealth { get => ModHost.Items.BeamAnyHealth; set => ModHost.Items.BeamAnyHealth = value; }

    /// <summary>The game's own <see cref="WeaponDamages"/> (class * 8 + row).</summary>
    public int OriginalWeaponDamage(int index) => Triforge.ZeldaGame.Sprite.GameEnemyDamage(index >> 3, index & 7);

    /// <summary>
    /// The magic each kind of item takes with the full magic meter (128 full), by the game's rows: 0 the rods, 1 the
    /// medallions, 2 the powder, 4 the Cane of Somaria, 6 the lamp, 8 the Cane of Byrna (9 rows; 0: the game's). Half
    /// and quarter magic take a half and a quarter of it.
    /// </summary>
    public int[] MagicCosts
    {
        get => ModHost.Items.MagicCosts;
        set => ModHost.Items.MagicCosts = value == null ? null : value.Length == 9 ? (int[])value.Clone() : throw new ArgumentException("9 costs");
    }

    /// <summary>The health a red (or blue) potion gives back, in 1/8 hearts (0xA0 and over: all, the game's).</summary>
    public int PotionHealth { get => ModHost.Items.PotionHealth; set => ModHost.Items.PotionHealth = value; }

    /// <summary>The magic a green (or blue) potion gives back (0x80, the whole bar: the game's).</summary>
    public int PotionMagic { get => ModHost.Items.PotionMagic; set => ModHost.Items.PotionMagic = value; }

    /// <summary>
    /// The cape's frames per point of magic with normal, half and quarter consumption (null: the game's 4, 8, 8);
    /// smaller drains faster.
    /// </summary>
    public byte[] CapeDepletion
    {
        get => ModHost.Items.CapeDepletion;
        set => ModHost.Items.CapeDepletion = value == null ? null : value.Length == 3 ? (byte[])value.Clone()
            : throw new ArgumentException("three timers: normal, half and quarter magic");
    }

    /// <summary>Link strikes with his sword while he swims: B swings it, without the charge nor the spin attack, and the
    /// fast stroke stays on A and Y (the game: no, B is a stroke too).</summary>
    public bool SwordWhileSwimming { get => ModHost.Items.SwordWhileSwimming; set => ModHost.Items.SwordWhileSwimming = value; }

    /// <summary>Link dashes without the Pegasus Boots, but not from the edge of a pit (the game: no).</summary>
    public bool DashWithoutBoots { get => ModHost.Items.DashWithoutBoots; set => ModHost.Items.DashWithoutBoots = value; }

    /// <summary>Running into something without the Pegasus Boots neither shakes nor breaks anything (cracked walls, piles of
    /// rocks, graves, what hangs in the trees), and Link bounces back lower (the game: the boots make no difference).</summary>
    public bool BonksNeedBoots { get => ModHost.Items.BonksNeedBoots; set => ModHost.Items.BonksNeedBoots = value; }

    /// <summary>The Cane of Byrna's sparks protect Link from enemies and spikes (the game: yes).</summary>
    public bool ByrnaProtects { get => !ModHost.Items.ByrnaNoProtection; set => ModHost.Items.ByrnaNoProtection = !value; }

    /// <summary>Fairies are caught with the bug net (the game: yes).</summary>
    public bool CatchFairies { get => !ModHost.Items.NoFairyCatching; set => ModHost.Items.NoFairyCatching = !value; }

    /// <summary>What the magic powder turns a bubble (anti-fairy) into (the game: a fairy).</summary>
    public SpriteId PowderedBubble { get => (SpriteId)ModHost.Items.PowderFairy; set => ModHost.Items.PowderFairy = (byte)value; }

    /// <summary>The silver arrows do their damage to Ganon only, normal arrows' to the others (the game: to all).</summary>
    public bool SilverArrowsOnlyOnGanon { get => ModHost.Items.SilverArrowsOnlyOnGanon; set => ModHost.Items.SilverArrowsOnlyOnGanon = value; }

    /// <summary>The boomerang stuns enemies (the game: yes).</summary>
    public bool BoomerangStuns { get => (ModHost.Items.Stuns & 1) != 0; set => ModHost.Items.Stuns = ModHost.Items.Stuns & ~1 | (value ? 1 : 0); }

    /// <summary>The hookshot stuns enemies (the game: yes).</summary>
    public bool HookshotStuns { get => (ModHost.Items.Stuns & 2) != 0; set => ModHost.Items.Stuns = ModHost.Items.Stuns & ~2 | (value ? 2 : 0); }

    /// <summary>
    /// The prizes enemies drop and bushes / rocks hide (and trees, the crab, the fish... give), changed: the sprite type the game drops (0xD8 heart... 0xE0
    /// full magic, 0xE3 fairy) to the one dropped instead (null: the game's).
    /// </summary>
    public Func<byte, byte> Prizes { get => ModHost.Items.PrizeReplace; set => ModHost.Items.PrizeReplace = value; }

    /// <summary>
    /// The prizes' tables (null / -1: the game's; <see cref="Prizes"/> still changes what they give):
    /// the enemies' packs (56: 7 packs of 8 by the enemy's kind, the game's order), a pulled tree's three (few enemies
    /// beaten, beaten while hurt, beaten unhurt), the rupee crab's each prize and last one, a stunned enemy's, the
    /// saved fish's.
    /// </summary>
    public byte[] PrizePacks
    {
        get => ModHost.Items.PrizePacks;
        set => ModHost.Items.PrizePacks = value == null ? null : value.Length == 56 ? (byte[])value.Clone() : throw new ArgumentException("56 prizes");
    }
    /// <summary>The prizes of the trees Link pulls with the boots (the game's table's values; null: the game's).</summary>
    public byte[] TreePullPrizes
    {
        get => ModHost.Items.TreePullPrizes;
        set => ModHost.Items.TreePullPrizes = value == null ? null : value.Length == 3 ? (byte[])value.Clone() : throw new ArgumentException("3 prizes");
    }
    /// <summary>
    /// What lies under the pots and in the grass, and what the bottle seller gives for the fish: the game's sprite given,
    /// the one that comes instead returned; null: as <see cref="Prizes"/> says.
    /// </summary>
    public Func<byte, byte> HiddenPrizes { get => ModHost.Items.HiddenPrizeReplace; set => ModHost.Items.HiddenPrizeReplace = value; }
    /// <summary>
    /// The magic the cane of Byrna takes at each turn: three values, for Link's full, half and quarter magic (the game: 4, 2,
    /// 1); null: the game's.
    /// </summary>
    public byte[] ByrnaDepletion
    {
        get => ModHost.Items.ByrnaDepletion;
        set => ModHost.Items.ByrnaDepletion = value is null or { Length: 3 } ? value : throw new ArgumentException("three values");
    }
    /// <summary>Link never runs out of bombs: he lays them even with none, and his count does not go down.</summary>
    public bool EndlessBombs { get => (ModHost.Items.Endless & 2) != 0; set => ModHost.Items.Endless = ModHost.Items.Endless & ~2 | (value ? 2 : 0); }
    /// <summary>Link never runs out of arrows: he shoots even with none, and nothing is taken for them.</summary>
    public bool EndlessArrows { get => (ModHost.Items.Endless & 1) != 0; set => ModHost.Items.Endless = ModHost.Items.Endless & ~1 | (value ? 1 : 0); }
    /// <summary>The crab's prizes (a sprite: a rupee, a heart...), null: the game's.</summary>
    public SpriteId? CrabPrize { get => Prize(ModHost.Items.CrabPrize); set => ModHost.Items.CrabPrize = Prize(value); }
    /// <summary>The last prize of the crab under the bush, null: the game's.</summary>
    public SpriteId? CrabLastPrize { get => Prize(ModHost.Items.CrabLastPrize); set => ModHost.Items.CrabLastPrize = Prize(value); }
    /// <summary>What a stunned enemy drops, null: the game's.</summary>
    public SpriteId? StunPrize { get => Prize(ModHost.Items.StunPrize); set => ModHost.Items.StunPrize = Prize(value); }
    /// <summary>What the fish thrown back gives, null: the game's.</summary>
    public SpriteId? FishPrize { get => Prize(ModHost.Items.FishPrize); set => ModHost.Items.FishPrize = Prize(value); }

    private static SpriteId? Prize(int v) => v < 0 ? null : (SpriteId)v;
    private static int Prize(SpriteId? v) => v is { } s ? (int)s : -1;

    /// <summary>The bombs Link can carry (0-99), null: the game's (10, more by the fairy's upgrades).</summary>
    public int? BombCapacity { get => Capacity(ModHost.Items.BombCapacity); set => ModHost.Items.BombCapacity = Capacity(value); }
    /// <summary>The arrows Link can carry (0-99), null: the game's (30, more by the fairy's upgrades).</summary>
    public int? ArrowCapacity { get => Capacity(ModHost.Items.ArrowCapacity); set => ModHost.Items.ArrowCapacity = Capacity(value); }

    /// <summary>
    /// The rupees Link can carry (0-9999), null: the game's (999, or 9999 with the player's "Big wallet"). From 1000 on the
    /// HUD always shows four digits, and two for the small keys when he has ten or more.
    /// </summary>
    public int? RupeeCapacity { get => Capacity(ModHost.Items.RupeeCapacity); set => ModHost.Items.RupeeCapacity = value is { } n ? Math.Clamp(n, 0, 9999) : -1; }

    private static int? Capacity(int v) => v < 0 ? null : v;
    private static int Capacity(int? v) => v is { } n ? Math.Clamp(n, 0, 99) : -1;

    /// <summary>
    /// The bow shooting rupees (the randomizers' "retro" bow): what an arrow and a silver arrow cost (0:
    /// the game's arrows). The bow shoots only once <see cref="RupeeQuiver"/> is had (a mod sells it).
    /// </summary>
    public int ArrowRupees { get => ModHost.Items.ArrowRupees; set => ModHost.Items.ArrowRupees = Math.Max(0, value); }
    /// <summary>What a silver arrow costs with <see cref="RupeeQuiver"/>.</summary>
    public int SilverArrowRupees { get => ModHost.Items.SilverArrowRupees; set => ModHost.Items.SilverArrowRupees = Math.Max(0, value); }
    /// <summary>The quiver takes rupees: each arrow shot costs <see cref="ArrowRupees"/> (the randomizers' "retro").</summary>
    public bool RupeeQuiver { get => ModHost.Items.RupeeQuiver; set => ModHost.Items.RupeeQuiver = value; }

    /// <summary>Everything back to the game's own.</summary>
    public void Reset()
    {
        PotionHealth = 0xa0;
        PotionMagic = 0x80;
        CapeDepletion = null;
        SwordWhileSwimming = DashWithoutBoots = BonksNeedBoots = false;
        ByrnaProtects = CatchFairies = BoomerangStuns = HookshotStuns = true;
        PowderedBubble = (SpriteId)0xe3;
        SilverArrowsOnlyOnGanon = false;
        Prizes = HiddenPrizes = null;
        ByrnaDepletion = null;
        EndlessBombs = EndlessArrows = false;
        PrizePacks = TreePullPrizes = null;
        CrabPrize = CrabLastPrize = StunPrize = FishPrize = null;
        BombCapacity = ArrowCapacity = RupeeCapacity = null;
        ArrowRupees = SilverArrowRupees = 0;
        RupeeQuiver = false;
        WeaponDamages = null;
        SwordBeamFrom = null;
        SwordBeamAtAnyHealth = false;
        ResetDrops();
    }
}
