using System;
using System.Collections.Generic;
using System.IO;
using Triforge.Engine.Settings;

namespace Triforge.Presentation.Hd;

/// <summary>
/// The pictures of the HD effects shown in the options' help: taken by the player's own game while it plays (the
/// program's Host/PreviewShots), when the screen shows an effect at work (water, a room lit by torches, the world
/// outdoors, the Dark World, the world map), and kept in the player's saves folder (saves/previews): never made with
/// the game, never shared. Until one is taken the help says where to play for it.
/// </summary>
public static class EffectPreviews
{
    /// <summary>What a picture shows, and where to play for it.</summary>
    public sealed record Kind(string Name, string Where);

    /// <summary>The picture of the water effects; taken near water.</summary>
    public static readonly Kind Water = new("water", "Play near water (a lake, a river, the sea) and its picture appears here.");
    /// <summary>The picture of the lights; taken in a room lit by torches.</summary>
    public static readonly Kind Lights = new("lights", "Go into a room lit by torches and its picture appears here.");
    /// <summary>The picture of the outdoor effects (cloud shadows, atmosphere, shadows); taken outdoors in the Light World.</summary>
    public static readonly Kind Outdoors = new("outdoors", "Play outdoors in the Light World and its picture appears here.");
    /// <summary>The picture of the Dark World's effect; taken outdoors in the Dark World.</summary>
    public static readonly Kind DarkWorld = new("darkworld", "Play outdoors in the Dark World and its picture appears here.");
    /// <summary>The picture of the world map; taken while the map is open.</summary>
    public static readonly Kind Map = new("map", "Open the world map (X) and its picture appears here.");

    /// <summary>Every kind of picture.</summary>
    public static IReadOnlyList<Kind> All { get; } = new[] { Water, Lights, Outdoors, DarkWorld, Map };

    private static readonly Dictionary<string, Kind> s_byKey = new()
    {
        ["EnhWater"] = Water, ["EnhWaterSurface"] = Water, ["EnhWaterFoam"] = Water, ["EnhWaterMist"] = Water,
        ["EnhReflections"] = Water, ["EnhSkyReflection"] = Water, ["EnhWaterGlints"] = Water, ["EnhCaustics"] = Water,
        ["EnhLights"] = Lights, ["EnhAmbience"] = Lights,
        ["EnhCloudShadows"] = Outdoors, ["EnhAtmosphere"] = Outdoors, ["EnhShadows"] = Outdoors, ["NoSpriteLimits"] = Outdoors,
        ["EnhDarkMiasma"] = DarkWorld,
        ["WorldMap"] = Map, ["MapNames"] = Map, ["EnhancedMode7"] = Map,
    };

    /// <summary>The picture a setting shows (its key), null for one with none.</summary>
    public static Kind Of(string key) => key != null && s_byKey.TryGetValue(key, out var k) ? k : null;

    /// <summary>The folder of the pictures (the player's saves).</summary>
    public static string Folder => Path.Combine(SettingsStore.Folder, "saves", "previews");

    /// <summary>The path of a kind's picture: its name with ".png" in <see cref="Folder"/> (the file may not be there yet: <see cref="Fresh"/>).</summary>
    public static string File(Kind k) => Path.Combine(Folder, k.Name + ".png");

    /// <summary>The picture is there and recent enough (taken again after a few days, as the game changes).</summary>
    public static bool Fresh(Kind k)
    {
        var f = new FileInfo(File(k));
        return f.Exists && DateTime.Now - f.LastWriteTime < TimeSpan.FromDays(3);
    }
}
