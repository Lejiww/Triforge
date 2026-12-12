using Triforge.Modding;

namespace Triforge.Api;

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
