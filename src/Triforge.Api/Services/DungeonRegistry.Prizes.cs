using System;
using System.Linq;
using System.Collections.Generic;

using Triforge.Modding;

namespace Triforge.Api;

/// <summary>What a dungeon gives once its boss is beaten.</summary>
public enum PrizeKind { Pendant, Crystal }

/// <summary>
/// A dungeon's prize: a pendant (1 Courage, the green one; 2 Power, blue; 3 Wisdom, red) or a crystal (1-7, the
/// game's numbering: Palace of Darkness 1, Swamp 2, Skull Woods 3, Thieves' Town 4, Ice 5, Misery Mire 6, Turtle Rock 7;
/// Ganon's Tower needs them all, the pyramid's fairy 5 and 6).
/// </summary>
/// <param name="Kind">A pendant or a crystal.</param>
/// <param name="Number">Its number: 1-3 a pendant (Courage, Power, Wisdom), 1-7 a crystal.</param>
public readonly record struct DungeonPrize(PrizeKind Kind, int Number)
{
    /// <summary>A pendant: 1 Courage, 2 Power, 3 Wisdom.</summary>
    public static DungeonPrize Pendant(int number) =>
        number is >= 1 and <= 3 ? new(PrizeKind.Pendant, number) : throw new ArgumentOutOfRangeException(nameof(number), "1-3");

    /// <summary>A crystal, 1-7 (the game's numbering).</summary>
    public static DungeonPrize Crystal(int number) =>
        number is >= 1 and <= 7 ? new(PrizeKind.Crystal, number) : throw new ArgumentOutOfRangeException(nameof(number), "1-7");

    /// <summary>Link has it (the game file's pendants or crystals).</summary>
    public bool Has => ItemRegistry.Instance.Owns(this);

    /// <summary>Link gets it, at once.</summary>
    public void Give() => ItemRegistry.Instance.SetOwned(this, true);

    /// <summary>Link loses it, at once.</summary>
    public void Take() => ItemRegistry.Instance.SetOwned(this, false);

    /// <summary>Its name ("Pendant of Courage", "Crystal 5").</summary>
    public string Name => Kind == PrizeKind.Pendant ? Number switch { 1 => "Pendant of Courage", 2 => "Pendant of Power", _ => "Pendant of Wisdom" } : $"Crystal {Number}";

    /// <summary>Its picture of the item menu: in color (a pendant, 16 x 16) or lit (a crystal, 16 x 8) when Link has it, else its empty place.</summary>
    public ModImage Icon => ItemRegistry.Instance.PrizeIcon(this);

    /// <summary>Its bit in the game file's pendants (0x374) or crystals (0x37A), see <see cref="GameFile"/>.</summary>
    public int Bit => Kind == PrizeKind.Pendant ? kPendantBits[Number] : kCrystalBits[Number];

    internal static readonly int[] kPendantBits = { 0, 4, 2, 1 };
    internal static readonly int[] kCrystalBits = { 0, 2, 16, 64, 32, 4, 1, 8 };
}

// Game.World.Dungeons: the game's dungeons' prizes (its summary is with the class's main part).
public sealed partial class DungeonRegistry
{
    /// <summary>
    /// The bit of the prize the dungeon Link is in gives, as the game sets it on the boss's prize (in
    /// Game.Memory.link_which_pendants for a pendant, link_has_crystals for a crystal); 0 outdoors, in a dungeon
    /// with none, or in a mod's dungeon (its prize is <see cref="Dungeon.Prize"/>'s, set by the mod).
    /// </summary>
    public int PrizeBitHere => Triforge.ZeldaGame.Ram.cur_palace_index_x2 != 0xff && !Triforge.ZeldaGame.DungeonStore.IsMod(Triforge.ZeldaGame.Ram.cur_palace_index_x2) ? Triforge.ZeldaGame.Dungeon.PrizeBit() : 0;

    private readonly int[] kDungeons = { 2, 3, 5, 6, 7, 8, 9, 10, 11, 12 };

    /// <summary>The game's dungeons that have a prize (2, 3, 5-12).</summary>
    public IReadOnlyList<Dungeon> WithPrize => kDungeons.Select(d => this[(DungeonId)d]).ToList();

    internal DungeonPrize OriginalPrize(int dungeon) => dungeon switch
    {
        2 => DungeonPrize.Pendant(1), 3 => DungeonPrize.Pendant(2), 10 => DungeonPrize.Pendant(3),
        6 => DungeonPrize.Crystal(1), 5 => DungeonPrize.Crystal(2), 8 => DungeonPrize.Crystal(3), 11 => DungeonPrize.Crystal(4),
        9 => DungeonPrize.Crystal(5), 7 => DungeonPrize.Crystal(6), 12 => DungeonPrize.Crystal(7),
        _ => throw new ArgumentOutOfRangeException(nameof(dungeon), "a dungeon with a prize: 2, 3, 5-12"),
    };

    internal DungeonPrize Prize(int dungeon)
    {
        var o = OriginalPrize(dungeon);
        if (ModHost.World.PrizeCrystal == null)
            return o;
        bool crystal = ModHost.World.PrizeCrystal[dungeon];
        int bit = ModHost.World.PrizeBit[dungeon];
        int n = Array.IndexOf(crystal ? DungeonPrize.kCrystalBits : DungeonPrize.kPendantBits, bit);
        return new DungeonPrize(crystal ? PrizeKind.Crystal : PrizeKind.Pendant, n);
    }

    internal void SetPrize(int dungeon, DungeonPrize prize)
    {
        if (dungeon < 0x20) OriginalPrize(dungeon);
        if (prize.Number < 1 || prize.Number > (prize.Kind == PrizeKind.Pendant ? 3 : 7))
            throw new ArgumentOutOfRangeException(nameof(prize));
        if (ModHost.World.PrizeCrystal == null)
        {
            var crystal = new bool[0x80];   // (the game's 14, then the mods' dungeons 0x20-0x7E)
            var bit = new byte[0x80];
            var falling = new byte[0x80];
            foreach (int d in kDungeons)
                Write(crystal, bit, falling, d, OriginalPrize(d));
            ModHost.World.PrizeBit = bit;
            ModHost.World.PrizeFalling = falling;
            ModHost.World.PrizeCrystal = crystal;
        }
        Write(ModHost.World.PrizeCrystal, ModHost.World.PrizeBit, ModHost.World.PrizeFalling, dungeon, prize);
    }

    // A mod's dungeon's prize (null: none).
    internal DungeonPrize? ModPrize(int dungeon)
    {
        if (ModHost.World.PrizeBit is not { } bit || dungeon >= bit.Length || bit[dungeon] == 0) return null;
        bool crystal = ModHost.World.PrizeCrystal[dungeon];
        int n = Array.IndexOf(crystal ? DungeonPrize.kCrystalBits : DungeonPrize.kPendantBits, (int)bit[dungeon]);
        return new DungeonPrize(crystal ? PrizeKind.Crystal : PrizeKind.Pendant, n);
    }

    internal void ClearModPrize(int dungeon)
    {
        if (ModHost.World.PrizeBit is { } bit && dungeon < bit.Length)
        {
            bit[dungeon] = 0;
            ModHost.World.PrizeFalling[dungeon] = 0;
            ModHost.World.PrizeCrystal[dungeon] = false;
        }
    }

    /// <summary>Back to the game's own prizes.</summary>
    public void ResetPrizes()
    {
        ModHost.World.PrizeCrystal = null;
        ModHost.World.PrizeBit = null;
        ModHost.World.PrizeFalling = null;
    }

    // AncillaAdd_FallingPrize: 1 the pendant of Courage, 2 Power, 3 Wisdom, 6 a crystal.
    private void Write(bool[] crystal, byte[] bit, byte[] falling, int d, DungeonPrize p)
    {
        crystal[d] = p.Kind == PrizeKind.Crystal;
        bit[d] = (byte)p.Bit;
        falling[d] = (byte)(p.Kind == PrizeKind.Crystal ? 6 : p.Number);
    }
}
