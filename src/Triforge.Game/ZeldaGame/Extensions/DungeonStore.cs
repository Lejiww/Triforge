using System.Collections.Generic;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (modding): the mods' dungeons. The game knows 14 dungeons: cur_palace_index_x2 (dungeon number x 2) picks
/// the per-dungeon small keys (link_keys_earned_per_dungeon) and a bit of the 16-bit big key, map and compass
/// masks. Mods' dungeons are numbers 0x20 and up (cur_palace_index_x2 0x40-0xFE); theirs are kept here (saved with
/// the game file by the modding layer). The game's dungeons read and write the save file exactly like the C.
/// </summary>
public static class DungeonStore
{
    public const int FirstModDungeon = 0x20, LastModDungeon = 0x7e;
    public const int Compass = 1, BigKey = 2, Map = 4;

    /// <summary>Small keys and items (Compass, BigKey, Map bits) of each mod's dungeon.</summary>
    public static readonly Dictionary<int, byte> Keys = new(), Items = new();

    /// <summary>cur_palace_index_x2 of a mod's dungeon.</summary>
    public static bool IsMod(int palaceX2) => (byte)palaceX2 != 0xff && (byte)palaceX2 >= FirstModDungeon * 2;

    public static byte GetKeys(int palaceX2) => Keys.TryGetValue((byte)palaceX2 >> 1, out byte k) ? k : (byte)0;

    public static void SetKeys(int palaceX2, byte keys) => Keys[(byte)palaceX2 >> 1] = keys;

    public static bool Has(int palaceX2, int item) => Items.TryGetValue((byte)palaceX2 >> 1, out byte b) && (b & item) != 0;

    public static void Give(int palaceX2, int item)
    {
        Items.TryGetValue((byte)palaceX2 >> 1, out byte b);
        Items[(byte)palaceX2 >> 1] = (byte)(b | item);
    }

    /// <summary>The item a receipt of item id 0x25 (compass), 0x32 (big key) or 0x33 (map) gives.</summary>
    public static int ItemOfReceipt(int itemId) => itemId == 0x25 ? Compass : itemId == 0x32 ? BigKey : Map;
}
