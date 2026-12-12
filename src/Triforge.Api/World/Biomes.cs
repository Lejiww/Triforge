using System.Collections.Generic;

namespace Triforge.Api;

/// <summary>What kind of land an overworld area is (<see cref="Area.Biome"/>): what lives there, what grows there. The
/// Dark World's areas are the same lands as their Light World ones, darkened (<see cref="Area.IsDarkWorld"/>).</summary>
public enum Biome
{
    /// <summary>None: indoors, the special scenes (the Triforce's room, the backdrops).</summary>
    None,
    /// <summary>Open fields and meadows (around Link's house, the Eastern Palace, the castle's south field).</summary>
    Plains,
    /// <summary>Woods (the Lost Woods, the Haunted Grove, the Master Sword's grove, the Skull Woods).</summary>
    Forest,
    /// <summary>A village (Kakariko, the Village of Outcasts).</summary>
    Village,
    /// <summary>Lakes and rivers (Lake Hylia, Zora's river and waterfall, the river bends).</summary>
    Water,
    /// <summary>Mountains (Death Mountain, the Turtle Rock's peak).</summary>
    Mountain,
    /// <summary>Desert (the Desert of Mystery, the Misery Mire).</summary>
    Desert,
    /// <summary>Wetlands and marsh (the great swamp south, the dam).</summary>
    Swamp,
    /// <summary>A graveyard (the sanctuary's graves, the Dark World's).</summary>
    Graveyard,
    /// <summary>Around Hyrule Castle (the Pyramid in the Dark World).</summary>
    Castle,
}

/// <summary>The areas' biomes: the game's land as a player sees it, by area (a large area by its first, top left, one);
/// a mod may give an area another (its own lands).</summary>
internal static class Biomes
{
    private static readonly Dictionary<AreaId, Biome> s_set = new();

    private static readonly Dictionary<AreaId, Biome> kGame = new()
    {
        // Light World
        [AreaId.LostWoods] = Biome.Forest, [AreaId.Lumberjacks] = Biome.Forest, [AreaId.LostWoodsSW] = Biome.Forest,
        [AreaId.LostWoodsSouth] = Biome.Forest, [AreaId.WestWoods] = Biome.Forest, [AreaId.HauntedGrove] = Biome.Forest,
        [AreaId.HauntedGroveSouth] = Biome.Forest, [AreaId.MasterSwordGrove] = Biome.Forest,
        [AreaId.DeathMountainWest] = Biome.Mountain, [AreaId.DeathMountainEast] = Biome.Mountain, [AreaId.TurtleRockPeak] = Biome.Mountain,
        [AreaId.DeathMountainFoot] = Biome.Mountain, [AreaId.DeathMountainWestSW] = Biome.Mountain, [AreaId.DeathMountainEastSW] = Biome.Mountain,
        [AreaId.ZoraWaterfall] = Biome.Water, [AreaId.ZoraRiver] = Biome.Water, [AreaId.RiverBend] = Biome.Water,
        [AreaId.HyruleBridge] = Biome.Water, [AreaId.LakeHylia] = Biome.Water, [AreaId.LakeHyliaSW] = Biome.Water,
        [AreaId.IceCaves] = Biome.Water, [AreaId.ZorasDomain] = Biome.Water, [AreaId.ZorasDomainSW] = Biome.Water,
        [AreaId.KakarikoFortuneTeller] = Biome.Village, [AreaId.KakarikoPond] = Biome.Village, [AreaId.Kakariko] = Biome.Village,
        [AreaId.Smithy] = Biome.Village, [AreaId.KakarikoRace] = Biome.Village,
        [AreaId.Graveyard] = Biome.Graveyard,
        [AreaId.HyruleCastle] = Biome.Castle, [AreaId.CastleEastBridge] = Biome.Castle, [AreaId.HyruleCastleSW] = Biome.Castle,
        [AreaId.Desert] = Biome.Desert, [AreaId.DesertSW] = Biome.Desert, [AreaId.DesertPath] = Biome.Desert,
        [AreaId.WetlandsWest] = Biome.Swamp, [AreaId.WetlandsEast] = Biome.Swamp, [AreaId.WetlandsSouth] = Biome.Swamp,
        [AreaId.Dam] = Biome.Swamp,
        // Dark World
        [AreaId.SkullWoods] = Biome.Forest, [AreaId.SkullWoodsClearing] = Biome.Forest, [AreaId.SkullWoodsSW] = Biome.Forest,
        [AreaId.SkullWoodsSouth] = Biome.Forest, [AreaId.DarkWestWoods] = Biome.Forest, [AreaId.DarkHauntedGrove] = Biome.Forest,
        [AreaId.DarkHauntedGroveSouth] = Biome.Forest,
        [AreaId.DarkDeathMountainWest] = Biome.Mountain, [AreaId.DarkDeathMountainEast] = Biome.Mountain, [AreaId.TurtleRock] = Biome.Mountain,
        [AreaId.BumperCave] = Biome.Mountain, [AreaId.DarkDeathMountainWestSW] = Biome.Mountain, [AreaId.DarkDeathMountainEastSW] = Biome.Mountain,
        [AreaId.CatfishPond] = Biome.Water, [AreaId.DarkZoraRiver] = Biome.Water, [AreaId.DarkRiverBend] = Biome.Water,
        [AreaId.HammerBridge] = Biome.Water, [AreaId.IcePalace] = Biome.Water, [AreaId.IcePalaceSW] = Biome.Water,
        [AreaId.DarkIceCaves] = Biome.Water,
        [AreaId.DarkFortuneTeller] = Biome.Village, [AreaId.DarkKakarikoPond] = Biome.Village, [AreaId.VillageOfOutcasts] = Biome.Village,
        [AreaId.VillageOfOutcastsSW] = Biome.Village, [AreaId.DarkSmithy] = Biome.Village, [AreaId.DiggingGame] = Biome.Village,
        [AreaId.ArcheryGame] = Biome.Village, [AreaId.BombShopWest] = Biome.Village, [AreaId.BombShop] = Biome.Village,
        [AreaId.DarkChapel] = Biome.Graveyard, [AreaId.DarkGraveyard] = Biome.Graveyard,
        [AreaId.Pyramid] = Biome.Castle, [AreaId.PyramidSW] = Biome.Castle, [AreaId.DarkCastleEastBridge] = Biome.Castle,
        [AreaId.MiseryMire] = Biome.Desert, [AreaId.MiseryMireSW] = Biome.Desert, [AreaId.DarkDesertPath] = Biome.Desert,
        [AreaId.DarkWetlandsWest] = Biome.Swamp, [AreaId.DarkWetlandsEast] = Biome.Swamp, [AreaId.DarkWetlandsSouth] = Biome.Swamp,
        [AreaId.SwampPalace] = Biome.Swamp,
    };

    public static Biome Of(AreaId area)
    {
        if (s_set.TryGetValue(area, out var b) || kGame.TryGetValue(area, out b))
            return b;
        int id = (int)area;
        return id < 0x80 ? Biome.Plains : Biome.None;   // the other areas of the two worlds: fields
    }

    public static Biome Game(AreaId area) => kGame.TryGetValue(area, out var b) ? b : (int)area < 0x80 ? Biome.Plains : Biome.None;

    public static void Set(AreaId area, Biome biome) => s_set[area] = biome;

    public static void Reset(AreaId area) => s_set.Remove(area);
}
