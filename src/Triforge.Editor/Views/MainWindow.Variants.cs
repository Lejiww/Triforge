using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// The database's own sprites (variants, the database's Duplicate) on the maps: a sprite put of a variant is its
/// type's in the game's lists, with the variant's number on it in the editor; the database's "placed" (by room or
/// area and tile, as the game finds it: Triforge.Modding.SpriteVariants) read as the game data opens and written
/// again from the lists on Save.
/// </summary>
public partial class MainWindow
{
    // the variants' numbers put back on the sprites of the lists, from the database's "placed"
    private bool TagVariants()
    {
        GameDatabase db;
        try { db = GameDatabase.Read(_data.DataPath); }
        catch { return false; }
        var placed = db.Placed ?? new();
        var bases = (db.Variants ?? new()).Where(kv => int.TryParse(kv.Key, out _)).ToDictionary(kv => int.Parse(kv.Key), kv => kv.Value.Base);
        if (placed.Count > 0 && bases.Count > 0)
        {
            int Of(string key, int type) => placed.TryGetValue(key, out int v) && bases.TryGetValue(v, out int b) && b == type ? v : 0;
            _rm.TagVariants((room, s) => Of(SpriteVariants.RoomKey(room, s.X, s.Y), s.Type));
            _ow.TagVariants((area, s) => Of(SpriteVariants.AreaKey(area, s.X, s.Y), s.Type));
        }
        return bases.Count > 0;
    }

    // where the variants are put now, from the lists
    private Dictionary<string, int> PlacedVariants()
    {
        var d = new Dictionary<string, int>();
        foreach (var (room, s) in _rm.Variants()) d[SpriteVariants.RoomKey(room, s.X, s.Y)] = s.Variant;
        foreach (var (area, s) in _ow.Variants()) d[SpriteVariants.AreaKey(area, s.X, s.Y)] = s.Variant;
        return d;
    }

    /// <summary>The Place panel's brush value of a variant: this + its number.</summary>
    private const int VariantBrush = 0x1000;

    // a sprite brush's type and variant (a variant's: its type's, its number)
    private (int Type, int Variant) SpriteOfBrush(int value) =>
        value >= VariantBrush && VariantOf(value - VariantBrush) is { } v ? (v.Id, v.Variant) : (value & 0xff, 0);

    // the self test's hands: a variant put in a room, in an area (its first step's list)
    internal void TestPlaceVariant(int room, int x, int y, int number)
    {
        var v = VariantOf(number);
        _rm.SetSprites(room, _rm.Sprites(room).Append(new RmSprite((byte)y, (byte)x, (byte)v.Id) { Variant = number }));
    }
    internal void TestPlaceVariantOutside(int area, int x, int y, int number)
    {
        var v = VariantOf(number);
        _ow.SetSprites(area, 1, _ow.Sprites(area, 1).Append(new OverworldSprite(x, y, v.Id) { Variant = number }));
    }

    /// <summary>A variant by its number (null: none, or taken away).</summary>
    internal SpriteEntry VariantOf(int number) => _sprites?.Variants.FirstOrDefault(v => v.Variant == number);
}
