using Triforge.Api;
namespace Triforge.Editor.Engine;

/// <summary>
/// What Link meets on a square of the overworld, by its type (the game's TileDetect_ExecuteInner), for a person: the
/// types a person picks from, and a name and a colour for each.
/// </summary>
public static class TileTypes
{
    public sealed record Kind(string Name, uint Color);   // (Color: 0xAARRGGBB; 0: nothing drawn)

    /// <summary>The types offered when a square's type is chosen, in a person's order.</summary>
    public static readonly int[] Offered =
    {
        0x00, 0x40, 0x48, 0x01, 0x26, 0x08, 0x09, 0x20, 0x28, 0x29, 0x2a, 0x2b, 0x2c, 0x2d, 0x2e, 0x2f, 0x10, 0x11, 0x12, 0x13,
        0x18, 0x19, 0x1a, 0x1b, 0x1d, 0x1e, 0x22, 0x50, 0x51, 0x52, 0x53, 0x54, 0x55, 0x56, 0x57, 0x44, 0x46, 0x0e, 0x0f, 0x0d, 0x4b, 0x0b, 0x1c, 0x80,
    };

    public static Kind Of(int t) => t switch
    {
        0x00 or 0x05 or 0x06 or 0x07 or 0x14 or 0x15 or 0x16 or 0x17 or 0x0a or 0x60 or 0x61 or 0x62 or 0x64 or 0x65 or 0x66 => new("Ground", 0),
        0x40 => new("Tall grass (Link wades, cut by the sword)", 0x7040c040),
        0x04 => new("Thick grass", 0x7040c040),
        0x48 or 0x4a => new("Soft ground (the shovel digs it)", 0x50a07040),
        0x01 or 0x02 or 0x03 or 0x26 or 0x43 => new("Wall", 0x96e05050),
        0x27 => new("Wall (the hookshot holds on it)", 0x96e07050),
        0x08 => new("Deep water (Link swims)", 0x963c78ff),
        0x0b => new("Deep water (the whirlpool's)", 0x963c78ff),
        0x09 => new("Shallow water (Link wades)", 0x6078c8ff),
        0x1c => new("Stairs into the water", 0x6078c8ff),
        0x20 or >= 0xb0 and <= 0xbd => new("Hole (Link falls)", 0xc81e062e),
        >= 0x28 and <= 0x2f => new("Ledge (Link jumps down over it)", 0x96ff9628),
        >= 0x10 and <= 0x13 => new("Slanted wall (Link slides along)", 0x96e05050),
        >= 0x18 and <= 0x1b => new("Slanted ledge", 0x96ff9628),
        0x1d => new("Stairs", 0xbef2c27b),
        0x1e or 0x1f or 0x22 or >= 0x30 and <= 0x37 or >= 0x3d and <= 0x3f => new("Stairs", 0xbef2c27b),
        0x50 or 0x51 => new("Bush (lifted, cut, dashed through)", 0x9650b050),
        >= 0x52 and <= 0x56 => new("Lifted (a rock, a sign...: the gloves it needs, its pieces)", 0x96a0a0a0),
        0x57 => new("Dashed through (a pile of rocks)", 0x96909070),
        0x44 => new("Hurts Link (a cactus)", 0x96d070c0),
        0x46 => new("Hurts Link, a wall", 0x96d070c0),
        0x67 => new("Spikes", 0x96d070c0),
        0x0d => new("Spikes on the floor", 0x96d070c0),
        0x0e => new("Ice", 0x70c0f0ff),
        0x0f => new("Ice (very slippery)", 0x70c0f0ff),
        0x0c => new("Moving floor", 0x70c8c878),
        0x4b => new("Warp (to the other world)", 0x96b080ff),
        >= 0x58 and <= 0x5d or 0x63 => new("Chest", 0x96d0a03a),
        >= 0x80 and <= 0xaf or >= 0xf0 => new("Doorway", 0xbe7fa8f2),
        >= 0x70 and <= 0x7f => new("Pot, block", 0x96d0a03a),
        _ => new("Something else the game knows", 0x78c878ff),
    };

    /// <summary>The name of a type, its number after it when another type has the same name.</summary>
    public static string Name(int t) => Offered.Contains(t) && Offered.Count(o => Of(o).Name == Of(t).Name) > 1 ? $"{Of(t).Name} ({Array.IndexOf(Offered.Where(o => Of(o).Name == Of(t).Name).ToArray(), t) + 1})" : Of(t).Name;
}
