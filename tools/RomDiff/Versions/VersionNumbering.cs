using System;
using System.Collections.Generic;
using System.Linq;
using RomDiff.Comparison;
using Triforge.RomData;

namespace RomDiff.Versions;

/// <summary>
/// The memory rules every version that numbers things its own way needs, made from its RomLayout: the port keeps the
/// USA's numbers (its data renumbered: Map16Numbers, Text.MessageId), the version's code its own.
/// </summary>
public static class VersionNumbering
{
    /// <summary>
    /// The overworld's 16x16 tile numbers in WRAM (RomLayout.Map16Renumber): a map row's ($0500), the overworld's map
    /// ($2000-$5FFF), the tiles changed and kept ($FA00, num_memorized_tiles at $04AC); the 32x32 decoder's scratch
    /// (map16_decode, its result compared at $2000) left out.
    /// </summary>
    public static IReadOnlyList<MemoryRule> OverworldTiles(RomLayout layout)
    {
        if (layout.Map16Renumber == null)
            return [];
        int[] own = UsaToOwn(layout.Map16Renumber);
        int Own(int usa) => usa < own.Length ? own[usa] : usa;
        return
        [
            new TranslatedWords(0x0500, 32, Own, OverworldMap, "the 16x16 tiles of a map row (the USA's numbers)"),
            new TranslatedWords(0x2000, 0x2000, Own, OverworldMap, "the overworld's 16x16 tiles (the USA's numbers)"),
            new TranslatedWords(0xFA00, 0x20, Own, OverworldMap, "the tiles changed and kept (memorized_tile_value)",
                                live: ram => (ram[0x4AC] | ram[0x4AD] << 8) / 2),   // num_memorized_tiles: bytes
            new IgnoredBytes(0x14400, 0x44, "the 32x32 tiles' decoder's scratch (map16_decode: its result, $2000, compared)"),
        ];
    }

    /// <summary>The message shown ($1CF0, dialogue_message_index): the port keeps the USA's number
    /// (RomLayout.MissingMessages: the USA's messages the version lacks).</summary>
    public static IReadOnlyList<MemoryRule> MessageNumber(RomLayout layout)
    {
        if (layout.MissingMessages is not { Length: > 0 } missing)
            return [];
        int Own(int usa) => usa - missing.Count(m => m < usa);
        return [new TranslatedWord(0x1CF0, Own, "the message shown: the port keeps the USA's numbers")];
    }

    /// <summary>
    /// The text layer (BG3) a version keeps elsewhere in VRAM (RomLayout.TextLayerMove): its address in the NMI's
    /// stripes (vram_upload_data, $1002), in the HUD's upload address (word_7E0219) and in the text box's place
    /// (text_msgbox_topleft_copy, text_msgbox_topleft: its code's positions are its layer's).
    /// </summary>
    public static IReadOnlyList<MemoryRule> TextLayer(RomLayout layout) =>
        layout.TextLayerMove is not { } move ? []
        : [new TextLayerAddresses(move.To, move.From, move.Size, [0x1002], [0x219, 0x1CD0, 0x1CD2],
                                  "the text layer's VRAM addresses (the port keeps the USA's place)")];

    /// <summary>
    /// What the overworld's map buffers hold. Outdoors in the game: its 16x16 tiles where the area was loaded and,
    /// elsewhere in them, what earlier areas or rooms left, in the numbering they were written in; so a word is right
    /// in either numbering there (a tile number the port would really keep in the version's numbering would show
    /// anyway, in the 8x8 tiles it sends to the screen and the attributes it reads, compared as they are). At the
    /// intro and the file screens (modules 0-5): the font, or what the game left (a game loaded again): either, copied
    /// as it is (the indoors flag is then what the game left). Indoors: the rooms' own, compared as they are.
    /// </summary>
    public static RangeHolds OverworldMap(ReadOnlySpan<byte> ram) =>
        ram[0x10] < 6 ? RangeHolds.EitherOneCopiedAsItIs
        : ram[0x1B] != 0 ? RangeHolds.Other
        : RangeHolds.EitherOne;

    private static int[] UsaToOwn(IReadOnlyList<(int From, int To, int Count)> ranges)
    {
        var table = new int[0x1000];
        for (int i = 0; i < table.Length; i++)
            table[i] = i;
        foreach (var (own, usa, count) in ranges)
            for (int k = 0; k < count; k++)
                table[usa + k] = own + k;
        return table;
    }
}
