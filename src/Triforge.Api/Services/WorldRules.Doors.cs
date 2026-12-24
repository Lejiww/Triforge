using System;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>Whose fight draws a number (<see cref="WorldRules.FightDraws"/>).</summary>
public enum FightDraw
{
    Lanmolas = Triforge.ZeldaGame.FightDraws.Lanmolas,
    Moldorm = Triforge.ZeldaGame.FightDraws.Moldorm,
    /// <summary>Agahnim in the castle's tower.</summary>
    CastleAgahnim = Triforge.ZeldaGame.FightDraws.CastleAgahnim,
    HelmasaurKing = Triforge.ZeldaGame.FightDraws.Helmasaur,
    Arrghus = Triforge.ZeldaGame.FightDraws.Arrghus,
    Mothula = Triforge.ZeldaGame.FightDraws.Mothula,
    Kholdstare = Triforge.ZeldaGame.FightDraws.Kholdstare,
    Vitreous = Triforge.ZeldaGame.FightDraws.Vitreous,
    Trinexx = Triforge.ZeldaGame.FightDraws.Trinexx,
    /// <summary>Agahnim in Ganon's Tower.</summary>
    TowerAgahnim = Triforge.ZeldaGame.FightDraws.TowerAgahnim,
    Ganon = Triforge.ZeldaGame.FightDraws.Ganon,
    /// <summary>Whether Ganon warps once more.</summary>
    GanonWarps = Triforge.ZeldaGame.FightDraws.GanonWarps,
    /// <summary>What the enemies leave between the uncle's gift and Zelda's rescue.</summary>
    EscapePrizes = Triforge.ZeldaGame.FightDraws.EnemyDrops,
}

// Game.Rules.World: the doors' and the medallions' rules an entrance shuffle turns (its summary is with the class's
// main part).
public sealed partial class WorldRules
{
    /// <summary>The frog and the smith follow Link through any door (the game: not into the caves of several doors).</summary>
    public bool FollowerAnyDoor
    {
        get => ModHost.World.SmithEntersAnyDoor;
        set => ModHost.World.SmithEntersAnyDoor = value;
    }

    /// <summary>The flute's travel no longer floods the floodgate's water back.</summary>
    public bool FloodgateStays
    {
        get => ModHost.World.FloodgateStays;
        set => ModHost.World.FloodgateStays = value;
    }

    /// <summary>The potion shop's powder is there without Link leaving the area first.</summary>
    public bool PowderAnyTime
    {
        get => ModHost.World.PowderAnyTime;
        set => ModHost.World.PowderAnyTime = value;
    }

    /// <summary>
    /// A dark room shows the lamp's cone of light: asked as Link enters it and as a torch goes out, the game's answer
    /// given (with the lamp; a torch that goes out always leaves it).
    /// </summary>
    public Func<bool, bool> LampLights
    {
        get => ModHost.World.LampCone;
        set => ModHost.World.LampCone = value;
    }

    /// <summary>
    /// The mantle behind the castle's throne gives way to Link's push: asked as he pushes, the game's answer given (Zelda
    /// with him, and the lamp).
    /// </summary>
    public Func<bool, bool> MantleMoves
    {
        get => ModHost.World.MantlePushed;
        set => ModHost.World.MantlePushed = value;
    }

    /// <summary>The menu opens again once a boss's heart is taken, before its dungeon's prize falls.</summary>
    public bool MenuAfterBoss
    {
        get => ModHost.World.MenuAfterBoss;
        set => ModHost.World.MenuAfterBoss = value;
    }

    /// <summary>
    /// The smiths keep no sword: asked when Link says yes, true and they give at once what he pays them for, false and
    /// they have nothing left to give; null (or no function): the game's.
    /// </summary>
    public Func<bool?> SmithsGive
    {
        get => ModHost.World.SmithsGiving;
        set => ModHost.World.SmithsGiving = value;
    }

    /// <summary>The wishing ponds' fairy only takes Link's empty bottles, the first one, without a question.</summary>
    public bool PondsTakeOnlyBottles
    {
        get => ModHost.World.PondsTakeBottles;
        set => ModHost.World.PondsTakeBottles = value;
    }

    /// <summary>
    /// The dig of a digging game that finds its prize, told by a riddle's sound; null: the game's (a draw, from the
    /// 25th on, without a word).
    /// </summary>
    public int? DigsForPrize
    {
        get => ModHost.World.DigsForPrize < 0 ? null : ModHost.World.DigsForPrize;
        set => ModHost.World.DigsForPrize = value ?? -1;
    }

    /// <summary>
    /// The chest game's prize is in the last chest Link opens, and in no other, told by a riddle's sound (the game: a
    /// draw at each).
    /// </summary>
    public bool ChestGameLastWins
    {
        get => ModHost.World.ChestGameLastWins;
        set => ModHost.World.ChestGameLastWins = value;
    }

    /// <summary>Link's uncle is drawn with his sword.</summary>
    public bool UncleHasSword
    {
        get => (ModHost.World.UncleHolds & 1) != 0;
        set => ModHost.World.UncleHolds = ModHost.World.UncleHolds & ~1 | (value ? 1 : 0);
    }

    /// <summary>Link's uncle is drawn with his shield.</summary>
    public bool UncleHasShield
    {
        get => (ModHost.World.UncleHolds & 2) != 0;
        set => ModHost.World.UncleHolds = ModHost.World.UncleHolds & ~2 | (value ? 2 : 0);
    }

    /// <summary>What a spiked floor takes from Link: the game's given (8, a heart), in eighths of a heart; null: the game's.</summary>
    public Func<int, int> SpikeFloorDamage
    {
        get => ModHost.World.SpikeFloor;
        set => ModHost.World.SpikeFloor = value;
    }

    /// <summary>
    /// The numbers (0-255) the bosses' fights draw: asked at each draw, null for the game's own; the same numbers in the
    /// same order make the same fight for everyone.
    /// </summary>
    public Func<FightDraw, int?> FightDraws
    {
        get => _fightDraws;
        set
        {
            _fightDraws = value;
            ModHost.World.FightDraw = value == null ? null : who => value((FightDraw)who);
        }
    }
    private Func<FightDraw, int?> _fightDraws;

    /// <summary>Link stands on the sign before Misery Mire (or Turtle Rock), where its medallion opens it.</summary>
    public bool LinkOnMedallionSign(AreaId area) => area switch
    {
        AreaId.MiseryMire => Triforge.ZeldaGame.Ancilla.Ancilla_CheckForEntranceTrigger(2),
        AreaId.TurtleRock => Triforge.ZeldaGame.Ancilla.Ancilla_CheckForEntranceTrigger(3),
        _ => throw new ArgumentException("the areas a medallion opens are Misery Mire's and Turtle Rock's"),
    };

    /// <summary>The medallion that opens Misery Mire (the game's: Ether).</summary>
    public Medallion MiseryMireMedallion
    {
        get => ModHost.World.MireMedallion < 0 ? Medallion.Ether : (Medallion)ModHost.World.MireMedallion;
        set => ModHost.World.MireMedallion = (int)value;
    }

    /// <summary>The medallion that opens Turtle Rock (the game's: Quake).</summary>
    public Medallion TurtleRockMedallion
    {
        get => ModHost.World.TurtleRockMedallion < 0 ? Medallion.Quake : (Medallion)ModHost.World.TurtleRockMedallion;
        set => ModHost.World.TurtleRockMedallion = (int)value;
    }

    /// <summary>The game's medallions back for both.</summary>
    public void ResetMedallions() => ModHost.World.MireMedallion = ModHost.World.TurtleRockMedallion = -1;
}
