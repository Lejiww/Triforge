namespace Triforge.Editor.Engine;

/// <summary>
/// What the game's people say and give, read from the game's code (each sprite type's routine and the functions it
/// calls: the messages it shows, the items it hands to Link with a number of its own). The database's People page
/// shows them, the Texts page says who says a message, and a gift can be another item (the database's "gifts").
/// </summary>
internal static class People
{
    /// <summary>The messages a sprite type shows, by type.</summary>
    public static readonly IReadOnlyDictionary<int, int[]> Says = new Dictionary<int, int[]>
    {
        [0x16] = new[] { 0x030, 0x031, 0x032, 0x033, 0x034, 0x037, 0x125, 0x126, 0x127, 0x128, 0x129 },
        [0x1A] = new[] { 0x0D8, 0x0D9, 0x0DA, 0x0DB, 0x0DC, 0x0DD, 0x0DE, 0x0DF, 0x0E0, 0x0E1, 0x0E2, 0x0E3, 0x0E4 },
        [0x1F] = new[] { 0x104, 0x105, 0x106 },
        [0x28] = new[] { 0x0FE, 0x0FF, 0x100, 0x101, 0x102, 0x103, 0x149 },
        [0x29] = new[] { 0x0A1, 0x0A2, 0x0A3, 0x0A4, 0x171, 0x172 },
        [0x2A] = new[] { 0x0A5 },
        [0x2B] = new[] { 0x0D7 },
        [0x2E] = new[] { 0x0E5, 0x0E6, 0x0E7, 0x0E8, 0x0E9 },
        [0x2F] = new[] { 0x0CC, 0x0D0 },
        [0x30] = new[] { 0x0CB, 0x0CD, 0x0CE, 0x0CF, 0x0D0 },
        [0x31] = new[] { 0x0F2, 0x0F3, 0x0F4, 0x0F5 },
        [0x32] = new[] { 0x12F, 0x130, 0x131 },
        [0x34] = new[] { 0x02F, 0x0AD },
        [0x36] = new[] { 0x04A, 0x04B, 0x04C },
        [0x39] = new[] { 0x107, 0x109, 0x10A, 0x10B, 0x10C },
        [0x3A] = new[] { 0x110, 0x111 },
        [0x3C] = new[] { 0x147, 0x148 },
        [0x3D] = new[] { 0x02F, 0x0AD },
        [0x72] = new[] { 0x089, 0x08A, 0x08B, 0x08C, 0x08D, 0x08E, 0x094, 0x095, 0x096, 0x097, 0x098, 0x14A, 0x14B, 0x14C, 0x14D, 0x14E, 0x14F, 0x154 },
        [0x73] = new[] { 0x00D, 0x00E, 0x016, 0x017, 0x018, 0x01B, 0x01F },
        [0x74] = new[] { 0x0A6 },
        [0x75] = new[] { 0x0D1, 0x0D2, 0x0D3, 0x0D4, 0x0D5, 0x0D6 },
        [0x76] = new[] { 0x01C, 0x01D, 0x01E, 0x024, 0x025 },
        [0x78] = new[] { 0x02B, 0x02C, 0x02D, 0x02E },
        [0x79] = new[] { 0x0C8, 0x0CA },
        [0xAB] = new[] { 0x139, 0x13A },
        [0xAD] = new[] { 0x09C },
        [0xB3] = new[] { 0x0B6, 0x0B7, 0x0BC, 0x0BD },
        [0xB4] = new[] { 0x116 },
        [0xB5] = new[] { 0x119, 0x11A, 0x16E, 0x17C },
        [0xB6] = new[] { 0x11B, 0x11C, 0x11D, 0x11E, 0x11F, 0x120 },
        [0xB7] = new[] { 0x122 },
        [0xBB] = new[] { 0x160, 0x161, 0x164, 0x166, 0x16D, 0x16E, 0x176, 0x17C, 0x17E, 0x17F, 0x180, 0x181 },
        [0xBC] = new[] { 0x175 },
        [0xD5] = new[] { 0x187, 0x188, 0x189, 0x18B, 0x18C },
        [0xE3] = new[] { 0x0C9, 0x0CA },
        [0xE8] = new[] { 0x06F },
        [0xE9] = new[] { 0x04F, 0x050, 0x17C },
    };

    /// <summary>
    /// The items a person gives (the game's receipt ids), by its type; each with the sprite type that hands it over
    /// (King Zora's flippers and the catfish's Quake come out of the water as a sprite of their own, 0xC0). The
    /// witch's Cane of Byrna is left out: the game never gets there.
    /// </summary>
    public static readonly IReadOnlyDictionary<int, (int By, int Item)[]> Gives = new Dictionary<int, (int, int)[]>
    {
        [0x16] = new[] { (0x16, 0x4B) },               // the elder: the boots
        [0x1A] = new[] { (0x1A, 0x02) },               // the smithy: the tempered sword
        [0x1F] = new[] { (0x1F, 0x21) },               // the sick kid: the bug net
        [0x2B] = new[] { (0x2B, 0x16) },               // the hobo: a bottle
        [0x2E] = new[] { (0x2E, 0x13) },               // the flute kid's stump: the shovel
        [0x39] = new[] { (0x39, 0x16) },               // the locksmith: a bottle
        [0x3B] = new[] { (0x3B, 0x1D) },               // the dash item: the Book of Mudora
        [0x52] = new[] { (0xC0, 0x1E) },               // King Zora: the flippers
        [0x62] = new[] { (0x62, 0x01) },               // the Master Sword
        [0x73] = new[] { (0x73, 0x00) },               // the uncle: the fighter's sword and shield
        [0x75] = new[] { (0x75, 0x16) },               // the bottle vendor: a bottle
        [0xAD] = new[] { (0xAD, 0x1A) },               // the old man: the mirror
        [0xC0] = new[] { (0xC0, 0x11), (0xC0, 0x1E) }, // the catfish: Quake (and King Zora's flippers)
        [0xE7] = new[] { (0xE7, 0x29) },               // the mushroom
        [0xE9] = new[] { (0xE9, 0x0D), (0xE9, 0x2E), (0xE9, 0x2F), (0xE9, 0x30) },   // the potion shop: the powder, the potions
    };

    /// <summary>The sprites' names (the game data's), as the database last read them.</summary>
    public static readonly Dictionary<int, string> Names = new();

    /// <summary>The people saying a message (their sprite types).</summary>
    public static IEnumerable<int> SayersOf(int message) => Says.Where(kv => kv.Value.Contains(message)).Select(kv => kv.Key);

    /// <summary>The database's key of a gift: "36:18".</summary>
    public static string GiftKey(int type, int item) => $"{type:X2}:{item:X2}";

    /// <summary>The game data's own names of the items (the database's "itemNames"), by receipt id.</summary>
    public static Dictionary<int, string> ItemNames = new();

    /// <summary>The message the game shows as Link gets each item (kReceiveItemMsgs, by receipt id; -1 none).</summary>
    public static readonly short[] ReceiptMessages =
    {
        -1, 0x70, 0x77, 0x52,   -1, 0x78,  0x78, 0x62, 0x61, 0x66, 0x69, 0x53, 0x52, 0x56,   -1,  0x64,
        0x63, 0x65, 0x51, 0x54, 0x67, 0x68,  0x6b, 0x77, 0x79, 0x55, 0x6e, 0x58, 0x6d, 0x5d, 0x57,  0x5e,
        -1, 0x74, 0x75, 0x76,   -1, 0x5f, 0x158,   -1, 0x6a, 0x5c, 0x8f, 0x71, 0x72, 0x73, 0x71,  0x72,
        0x73, 0x6a, 0x6c, 0x60,   -1,   -1,    -1, 0x59, 0x84, 0x5a,   -1,   -1,   -1,   -1,   -1, 0x159,
        -1,   -1,   -1,   -1,   -1,   -1,    -1,   -1,   -1, 0xdb, 0x67, 0x7c,
    };

    /// <summary>A receipt id's words ("Cane of Byrna"): the game data's own name, else the game's.</summary>
    public static string ItemName(int item) => ItemNames.TryGetValue(item, out var own) ? own : GameItemName(item);

    /// <summary>A receipt id's words as the game names it.</summary>
    public static string GameItemName(int item) => Enum.IsDefined(typeof(Triforge.Api.ReceiptId), item)
        ? System.Text.RegularExpressions.Regex.Replace(((Triforge.Api.ReceiptId)item).ToString(), "(?<=[a-z])(?=[A-Z0-9])", " ").Replace(" Of ", " of ").Replace(" With ", " with ").Replace(" And ", " and ")
        : $"item {item}";
}
