using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Triforge.RomData;

/// <summary>
/// Makes zelda3_assets.dat from the player's ROM, as the asset tool does (restool.py --extract-from-rom: the
/// extraction, then compile_resources.py's print_all and write_assets_to_file), in its order.
/// </summary>
public static partial class GameDataBuilder
{
    /// <summary>The name of the file the game reads.</summary>
    public const string FileName = "zelda3_assets.dat";

    /// <summary>The way the data is made: one more when it changes (the data made before is made again).</summary>
    public const int Version = 21;   // 21: the French, German and Canadian versions' second half of the text's tiles, their end's captions in the text layer's place, their credits' big P, and the Japanese ones' last caption whole, their roll's lines from the first; 20: the European versions' messages in their own codes; 19: the name screen's bank as the ROM has it (kNameFile_Rom); 18: the messages' own pointers; 17: Europe, the PAL operands; 16: Japan 1.1 / 1.2, Germany, the PAL text waits; 15: (its altar scene); 14: Japan 1.0's attract leftovers and legend picture; 13: the France one's night tint; 12: the France one's spotlight; 11: (its game line's operand); 10: (its operands); 9: the France one's PAL polyhedron lines; 8: the 16x16 tiles' own numbers (kMap16ToOwnNumber); 7: Japan 1.0's title triangles; 6: Japan 1.0's own tile sets; 5: the version of its code in its tables' file; 4: its dungeon map floors; 2: the France version (its tiles renumbered, its code's tables beside the data); 3: its floor indicator, map label, name filter, colours

    /// <summary>The data of a ROM in <paramref name="language"/> made by that version of the builder is the one it makes
    /// now: what changed since is in other versions of the game only (their players' alone is made again).</summary>
    public static bool IsCurrent(int madeBy, string language) =>
        madeBy == VersionOf(language) || madeBy == 20 && (language is "us" or "en");

    /// <summary>The way that version's data is made: Parallel Worlds has a number the Triforge before it does not take (it
    /// would play its data as the USA's, in the game's own saves: a folder shared by two computers).</summary>
    public static int VersionOf(string language) => language is "pw" or "pr" ? 22 : Version;

    /// <summary>
    /// The game's data made from that ROM; <paramref name="dialogueRoms"/>: other versions whose dialogue (and its
    /// font) is added as more languages (the tool's --languages). <paramref name="progress"/> gets each step's share
    /// done (0..1) and its name.
    /// </summary>
    public static byte[] Build(Rom rom, IReadOnlyList<Rom> dialogueRoms = null, Action<double, string> progress = null)
    {
        var version = rom.Version;
        if (version == null)
            throw new InvalidDataException("This ROM is not a version of A Link to the Past that Triforge knows.");
        if (!version.Supported)
            throw new NotSupportedException($"{version.Label}: this version cannot make the game's data yet.");
        var L = version.Layout;
        var assets = new AssetFile();
        int step = 0;
        const int steps = 14;
        void Step(string what) => progress?.Invoke(step++ / (double)steps, what);

        // the extraction (extract_resources.main)
        Step("overworld");
        var overworld = Overworld.Extract(rom, L);
        Step("dungeons");
        var dungeons = Dungeon.Extract(rom, L);
        var languages = new List<(string Lang, Rom Rom)> { (version.Language, rom) };
        foreach (var other in dialogueRoms ?? Array.Empty<Rom>())
        {
            string lang = other.Version?.Language;
            if (lang == null || !TextLanguages.All.ContainsKey(lang) || languages.Any(l => l.Lang == lang))
                throw new InvalidDataException($"Language {lang ?? "?"} is not valid");
            languages.Add((lang, other));
        }
        Step("dialogue");
        var dialogues = L.OwnText != null ? null : languages.Select(l => Text.ReadStrings(l.Rom, l.Lang)).ToList();
        // the European versions' messages in their own codes, as their ROM has them (their code reads them so)
        var rawDialogues = L.OwnText != null ? null : languages.Select(l => Text.UsesRomEuropeanCodes(l.Lang) ? Text.ReadRawMessages(l.Rom, l.Lang) : null).ToList();
        var fonts = L.OwnText != null ? null : languages.Select(l => Font.Decode(l.Rom, l.Lang)).ToList();
        Step("music");
        var music = L.RawSoundBanks ? null : Music.Songs.ToDictionary(s => s, s => Music.Extract(rom, L, s));
        var map32 = ExtractMap32ToMap16(rom, L);
        byte[] linkPicture = DecodeLinkSprites(rom, L);

        // the compilation (compile_resources.print_all)
        Step("music");
        foreach (string song in Music.Songs)
            assets.Uint8("kSoundBank_" + song, music == null ? Music.RawBank(rom, L, song) : Music.Compile(song, music[song]));
        Step("dungeons");
        Dungeon.CompileRooms(assets, rom, L, dungeons);
        assets.Uint8("kEnemyDamageData", Decompress.Run(rom, L.EnemyDamageData, true, out _));
        Step("graphics");
        assets.Uint8("kLinkGraphics", EncodeLinkGraphics(linkPicture));
        Dungeon.CompileSprites(assets, dungeons);
        CompileMap32ToMap16(assets, map32);
        Step("graphics");
        CompileImages(assets, rom, L);
        Step("palettes");
        foreach (var m in L.Misc)
        {
            if (L.Ending != null && m.Name is "kEnding_Credits_Offs" or "kEnding_MapData" or "kEnding0_Offs" or "kEnding0_Data")
                continue;
            if (L.Ending != null && m.Name == "kEnding_Credits_Text")
                EndingText.Compile(assets, rom, L);
            else if (m.Words)
                assets.Uint16(m.Name, rom.GetWords(m.Addr, m.Count));
            else
                assets.Uint8(m.Name, rom.GetBytes(m.Addr, m.Count));
        }
        Step("dialogue");
        if (L.OwnText != null)
            CompileOwnText(assets, rom, L);
        else
            CompileDialogue(assets, languages.Select(l => l.Lang).ToList(), dialogues, rawDialogues, fonts);
        Step("maps");
        CompileDungeonMap(assets, rom, L);
        CompileTilemaps(assets, rom, L);
        Step("overworld");
        CompileOverworldMaps(assets, rom, L);
        Step("overworld");
        Overworld.Compile(assets, rom, L, overworld);
        if (L.Map16Renumber != null)
            Map16Numbers.ToUsa(assets, L.Map16Renumber);
        Step("writing");
        byte[] file = assets.Write();
        progress?.Invoke(1, "done");
        return file;
    }

    /// <summary>
    /// What the game must know of this ROM's version beside its data (zelda3_assets.tables: the game's VersionTables):
    /// its language, the version of its code (RomLayout.CodeRevision), the tables of the code it holds its own way
    /// (RomLayout.CodeTables...); null for the USA's (the C's code, its own tables).
    /// </summary>
    public static byte[] BuildTables(Rom rom)
    {
        var L = rom.Version?.Layout;
        if (L == null || L.CodeTables == null && L.CodeOperands == null && L.CodeTablePrefixes == null && L.CodeConstants == null && L.CodeRevision == "us" && L.NameFileRom == 0)
            return null;
        var ms = new MemoryStream();
        var w = new BinaryWriter(ms);
        w.Write(Encoding.ASCII.GetBytes("TFVT"));
        w.Write((byte)2);
        foreach (string text in new[] { rom.Version.Language, L.CodeRevision })
        {
            byte[] b = Encoding.UTF8.GetBytes(text);
            w.Write((byte)b.Length);
            w.Write(b);
        }
        var all = (L.CodeTables ?? Array.Empty<RomLayout.Raw>()).Concat(L.CodeOperands ?? Array.Empty<RomLayout.Raw>())
            .Concat(L.CodeTablePrefixes ?? Array.Empty<RomLayout.Raw>()).ToList();
        var constants = (L.CodeConstants ?? Array.Empty<(string, byte[])>()).Append(("kGfxSheetEnds", GfxSheetEnds(rom, L))).ToList();
        if (L.CreditsLetters != null)
            constants.Add(("kCredits_Letters", L.CreditsLetters.SelectMany(t => new[] { (byte)t, (byte)(t >> 8) }).ToArray()));   // its credits' letters
        if (L.FontSecondHalf != 0)
            constants.Add(("kFont_SecondHalf", rom.GetBytes(L.FontSecondHalf, 0x1000)));   // its text's tiles 0x100-0x1FF
        if (L.HudNoLatinLetters)
            constants.Add(("kHud_NoLatinLetters", Array.Empty<byte>()));   // its HUD's letters are another alphabet
        if (L.Map16Renumber != null)
            constants.Add(("kMap16ToOwnNumber", Map16Numbers.UsaToOwn(L.Map16Renumber)));   // its own tile numbers
        if (L.NameFileRom != 0)
            constants.Add(("kNameFile_Rom", Enumerable.Range(0, L.NameFileRomLength).Select(k => rom.GetByte(L.NameFileRom + k)).ToArray()));
        if (L.OwnText == null && rom.Version.Language != "us")
            constants.Add(("kTextMessagePointers", Text.MessagePointers(rom, rom.Version.Language)));   // its code's own
        w.Write(all.Count + constants.Count);
        foreach (var (cname, cdata) in constants)
        {
            byte[] n = Encoding.UTF8.GetBytes(cname);
            w.Write((byte)n.Length);
            w.Write(n);
            w.Write(cdata.Length);
            w.Write(cdata);
        }
        foreach (var t in all)
        {
            byte[] name = Encoding.UTF8.GetBytes(t.Name);
            w.Write((byte)name.Length);
            w.Write(name);
            byte[] data = rom.GetBytes(t.Addr, t.Count * (t.Words ? 2 : 1));
            if (L.CodeTableStripes?.Contains(t.Name) == true)
                data = MoveTextLayer(data, L);
            w.Write(data.Length);
            w.Write(data);
        }
        w.Flush();
        return ms.ToArray();
    }

    /// <summary>
    /// Where the ROM's decompressor stops reading each graphics sheet (its long pointer to the byte after the sheet's
    /// end, as the console leaves it in $C8-$CA: one past 0xFFFF goes to the next bank's 0x8000), the backgrounds'
    /// then the sprites', 3 bytes each (low, high, bank); a sheet kept uncompressed (the first 12 sprites'): 0.
    /// </summary>
    internal static byte[] GfxSheetEnds(Rom rom, RomLayout L)
    {
        var ptrs = L.CompBgPtrs(rom).Concat(L.CompSpritePtrs(rom)).ToArray();
        var ends = new byte[ptrs.Length * 3];
        for (int i = 0; i < ptrs.Length; i++)
        {
            if (i >= RomLayout.BgGfxCount && i - RomLayout.BgGfxCount < 12)
                continue;
            int last = 0;
            Decompress.Run(ea => rom.GetByte(last = ea), ptrs[i], false, out _);
            int bank = last >> 16, addr = (last & 0xffff) + 1;   // the byte after its end (its 0xFF)
            if (addr == 0x10000)
            {
                addr = 0x8000;
                bank++;
            }
            ends[i * 3] = (byte)addr;
            ends[i * 3 + 1] = (byte)(addr >> 8);
            ends[i * 3 + 2] = (byte)bank;
        }
        return ends;
    }

    /// <summary>
    /// Stripes (VRAM uploads: the address high byte first, then the count with its flags, then the words) of a version
    /// that keeps its text layer elsewhere (RomLayout.TextLayerMove): those to it go to the USA's place.
    /// </summary>
    internal static byte[] MoveTextLayer(byte[] d, RomLayout L)
    {
        if (L.TextLayerMove is not { } m)
            return d;
        d = (byte[])d.Clone();
        for (int p = 0; p + 4 <= d.Length && (d[p] & 0x80) == 0;)
        {
            int addr = d[p] << 8 | d[p + 1];
            if (addr >= m.From && addr < m.From + m.Size)
            {
                addr += m.To - m.From;
                d[p] = (byte)(addr >> 8);
                d[p + 1] = (byte)addr;
            }
            bool repeat = (d[p + 2] & 0x40) != 0;
            int len = ((d[p + 2] << 8 | d[p + 3]) & 0x3fff) + 1;
            p += 4 + (repeat ? 2 : len);
        }
        return d;
    }

    /// <summary>The name of the file of the code's tables beside the game's data.</summary>
    public const string TablesFileName = "zelda3_assets.tables";

    /// <summary>The names of the assets as they come (the order the game finds them in), for the checks.</summary>
    internal static IReadOnlyList<(string Name, byte[] Data)> Read(byte[] file)
    {
        int count = BitConverter.ToInt32(file, 80), keyLen = BitConverter.ToInt32(file, 84);
        var names = Encoding.UTF8.GetString(file, 88 + count * 4, keyLen).Split('\0', StringSplitOptions.RemoveEmptyEntries);
        var list = new List<(string, byte[])>();
        long offset = 88 + count * 4 + keyLen;
        for (int i = 0; i < count; i++)
        {
            int size = BitConverter.ToInt32(file, 88 + i * 4);
            offset = (offset + 3) & ~3L;
            list.Add((names[i], file.AsSpan((int)offset, size).ToArray()));
            offset += size;
        }
        return list;
    }

    // ------------------------------------------------------------------ the smaller steps

    /// <summary>map32_to_map16.txt: each map32 tile's four map16 tiles, by quarter.</summary>
    private static int[][] ExtractMap32ToMap16(Rom rom, RomLayout L)
    {
        var tab = new int[L.Map32Groups * 4][];
        for (int i = 0; i < L.Map32Groups; i++)
        {
            int[] GetIt(int ea)
            {
                var ov = Enumerable.Range(0, 6).Select(j => (int)rom.GetByte(ea + j)).ToArray();
                return new[]
                {
                    ov[0] | (ov[4] >> 4) << 8,
                    ov[1] | (ov[4] & 0xf) << 8,
                    ov[2] | (ov[5] >> 4) << 8,
                    ov[3] | (ov[5] & 0xf) << 8,
                };
            }
            var t = L.Map32ToMap16.Select(a => GetIt(a + i * 6)).ToArray();
            for (int j = 0; j < 4; j++)
                tab[i * 4 + j] = new[] { t[0][j], t[1][j], t[2][j], t[3][j] };
        }
        return tab;
    }

    private static void CompileMap32ToMap16(AssetFile assets, int[][] tab)
    {
        static int[] Pack(int a0, int a1, int a2, int a3) => new[]
        {
            a0 & 0xff, a1 & 0xff, a2 & 0xff, a3 & 0xff,
            (a0 >> 8) << 4 | (a1 >> 8),
            (a2 >> 8) << 4 | (a3 >> 8),
        };
        var res = new List<int>[] { new(), new(), new(), new() };
        for (int i = 0; i < tab.Length; i += 4)
            for (int j = 0; j < 4; j++)
                res[j].AddRange(Pack(tab[i][j], tab[i + 1][j], tab[i + 2][j], tab[i + 3][j]));
        for (int j = 0; j < 4; j++)
            assets.Uint8("kMap32ToMap16_" + j, res[j]);
    }

    /// <summary>Link's graphics as a 128 x 448 picture of indices (decode_link_sprites: the tool's linksprite.png).</summary>
    private static byte[] DecodeLinkSprites(Rom rom, RomLayout L)
    {
        const int height = 448;
        byte[] data = rom.GetBytes(L.LinkGraphics, 0x800 * height / 32);
        var dst = new byte[128 * height];
        for (int i = 0; i < 16 * height / 8; i++)
        {
            int x = i % 16, y = i / 16;
            int offs = i * 32, toffs = x * 8 + y * 8 * 128;
            for (int yy = 0; yy < 8; yy++)
            {
                int d0 = data[offs + yy * 2 + 0], d1 = data[offs + yy * 2 + 1], d2 = data[offs + yy * 2 + 16], d3 = data[offs + yy * 2 + 17];
                for (int xx = 0; xx < 8; xx++)
                    dst[toffs + yy * 128 + (7 - xx)] = (byte)(((d0 >> xx) & 1) * 1 + ((d1 >> xx) & 1) * 2 + ((d2 >> xx) & 1) * 4 + ((d3 >> xx) & 1) * 8);
            }
        }
        return dst;
    }

    /// <summary>print_link_graphics: the picture back to the game's 4-bit tiles.</summary>
    private static byte[] EncodeLinkGraphics(byte[] data)
    {
        var all = new List<byte>();
        for (int y = 0; y < 56; y++)
            for (int x = 0; x < 16; x++)
            {
                int offset = y * 128 * 8 + x * 8;
                var b = new byte[32];
                for (int yy = 0; yy < 8; yy++)
                    for (int xx = 0; xx < 8; xx++)
                    {
                        int v = data[offset + yy * 128 + xx];
                        b[yy * 2 + 0] |= (byte)((v & 1) << (7 - xx));
                        b[yy * 2 + 1] |= (byte)((v >> 1 & 1) << (7 - xx));
                        b[yy * 2 + 16] |= (byte)((v >> 2 & 1) << (7 - xx));
                        b[yy * 2 + 17] |= (byte)((v >> 3 & 1) << (7 - xx));
                    }
                all.AddRange(b);
            }
        return all.ToArray();
    }

    /// <summary>print_images: the sprites' and backgrounds' graphics, as they are compressed in the ROM.</summary>
    private static void CompileImages(AssetFile assets, Rom rom, RomLayout L)
    {
        var all = new List<byte[]>();
        int[] spritePtrs = L.CompSpritePtrs(rom);
        for (int i = 0; i < 108; i++)
        {
            if (i < 12)
                all.Add(rom.GetBytes(spritePtrs[i], 0x600));
            else
            {
                Decompress.Run(rom, spritePtrs[i], false, out int compLen);
                all.Add(rom.GetBytes(spritePtrs[i], compLen));
            }
        }
        assets.Packed("kSprGfx", all);
        all = new List<byte[]>();
        foreach (int ptr in L.CompBgPtrs(rom))
        {
            Decompress.Run(rom, ptr, false, out int compLen);
            all.Add(rom.GetBytes(ptr, compLen));
        }
        assets.Packed("kBgGfx", all);
    }

    /// <summary>print_dialogue: each language's dictionary and messages, its font, its code. A European version's
    /// messages (<paramref name="rawDialogues"/>) in its own codes: dialogue flags 8 (Text.UsesRomEuropeanCodes).</summary>
    private static void CompileDialogue(AssetFile assets, List<string> languages, List<List<string>> dialogues, List<List<byte[]>> rawDialogues,
        List<byte[]> fonts)
    {
        var allLangs = new List<byte[]>();
        var allFonts = new List<byte[]>();
        var mappings = new List<byte[]>();
        for (int i = 0; i < languages.Count; i++)
        {
            string lang = languages[i];
            byte[] dictPacked = AssetFile.PackArrays(Text.EncodeDictionary(lang));
            byte[] dialoguePacked = AssetFile.PackArrays(rawDialogues[i] ?? Text.Compress(dialogues[i], lang));
            allLangs.Add(AssetFile.PackArrays(new[] { dictPacked, dialoguePacked }));
            var (fontData, fontWidth) = Font.Encode(fonts[i], lang);
            allFonts.Add(AssetFile.PackArrays(new[] { fontData, fontWidth }));
            int flags = rawDialogues[i] != null ? 8 : Text.UsesNewFormat(lang) ? 1 : 0;
            if (i != 0)
                flags |= 2;   // no us rom match?
            mappings.Add(AssetFile.PackArrays(new[] { Encoding.UTF8.GetBytes(lang), new[] { (byte)i, (byte)i, (byte)flags } }));
        }
        assets.Packed("kDialogue", allLangs);
        assets.Packed("kDialogueFont", allFonts);
        assets.Packed("kDialogueMap", mappings);
    }

    /// <summary>
    /// The dialogue of a version whose text is its own (RomLayout.OwnText): its one language, its messages as the ROM
    /// holds them and, for each of the USA's message numbers, its own (0xFFFF: one it lacks); its font's glyphs and
    /// masks. The language's flags say so (4): the game reads them with that version's code (JapaneseText).
    /// </summary>
    private static void CompileOwnText(AssetFile assets, Rom rom, RomLayout L)
    {
        if (rom.Version.Language == "zh")
        {
            CompileChineseText(assets, rom, L);
            return;
        }

        var t = L.OwnText;
        byte[] messages = rom.GetBytes(t.Messages, t.MessagesEnd - t.Messages);
        int count = messages.Count(b => b == 0xfb) + (L.MissingMessages?.Length ?? 0);
        var numbers = new List<byte>();
        for (int us = 0, own = 0; us < count; us++)
        {
            int n = L.MissingMessages != null && L.MissingMessages.Contains(us) ? 0xffff : own++;
            numbers.Add((byte)n);
            numbers.Add((byte)(n >> 8));
        }
        byte[] gfx = rom.GetBytes(t.FontGfx, t.FontGfxEnd - t.FontGfx);
        byte[] masks = rom.GetBytes(t.FontMasks, t.FontMasksSize);
        string lang = rom.Version.Language;
        assets.Packed("kDialogue", new[] { AssetFile.PackArrays(new[] { messages, numbers.ToArray() }) });
        assets.Packed("kDialogueFont", new[] { AssetFile.PackArrays(new[] { gfx, masks }) });
        assets.Packed("kDialogueMap", new[] { AssetFile.PackArrays(new[] { Encoding.UTF8.GetBytes(lang), new byte[] { 0, 0, 4 } }) });
    }

    /// <summary>print_dungeon_map: each dungeon's floors and their tiles.</summary>
    private static void CompileDungeonMap(AssetFile assets, Rom rom, RomLayout L)
    {
        var r = new List<byte[]>();
        var r2 = new List<byte[]>();
        for (int i = 0; i < L.DungMapSizes.Length; i++)
        {
            int addr = L.DungMapBank + rom.GetWord(L.DungMapFloorLayout + i * 2);
            byte[] b = rom.GetBytes(addr, L.DungMapSizes[i]);
            int nonzero = b.Length - b.Count(v => v == 0xf);
            r.Add(b);
            addr = L.DungMapBank + rom.GetWord(L.DungMapTiles + i * 2);
            r2.Add(rom.GetBytes(addr, nonzero));
        }
        assets.Packed("kDungMap_FloorLayout", r);
        assets.Packed("kDungMap_Tiles", r2);
    }

    /// <summary>print_tilemaps: the background tile maps, each up to its end mark.</summary>
    private static void CompileTilemaps(AssetFile assets, Rom rom, RomLayout L)
    {
        int[] tilemaps = L.BgTilemaps(rom);
        for (int i = 0; i < tilemaps.Length; i++)
        {
            int p = tilemaps[i], pOrg = p;
            while ((rom.GetByte(p) & 0x80) == 0)
            {
                bool isMemset = (rom.GetByte(p + 2) & 0x40) != 0;
                int len = ((rom.GetByte(p + 2) * 256 + rom.GetByte(p + 3)) & 0x3fff) + 1;
                p += 4;
                p += isMemset ? 2 : len;
            }
            assets.Uint8("kBgTilemap_" + i, MoveTextLayer(rom.GetBytes(tilemaps[i], p - pOrg + 1), L));
        }
    }

    /// <summary>print_overworld: the overworld's maps, as they are compressed in the ROM.</summary>
    private static void CompileOverworldMaps(AssetFile assets, Rom rom, RomLayout L)
    {
        foreach (var (ptrs, name) in new[] { (L.OwHibytesPtrs, "kOverworld_Hibytes_Comp"), (L.OwLobytesPtrs, "kOverworld_Lobytes_Comp") })
        {
            var r = new List<byte[]>();
            for (int i = 0; i < 160; i++)
            {
                int addr = rom.Get24(ptrs + i * 3);
                Decompress.Run(rom, addr, true, out int compLen);
                r.Add(rom.GetBytes(addr, compLen));
            }
            assets.Packed(name, r);
        }
    }
}
