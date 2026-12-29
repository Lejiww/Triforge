using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

/// <summary>The game's Y items, in the item menu's order (its HUD item numbers 1-20): <c>Game.Items[ItemId.Hookshot]</c>.</summary>
public enum ItemId
{
    None, Bow, Boomerang, Hookshot, Bombs, Mushroom, FireRod, IceRod, Bombos, Ether, Quake, Lamp, Hammer, Flute,
    BugNet, Book, Bottle, CaneOfSomaria, CaneOfByrna, Cape, Mirror,
}

/// <summary>Link's equipment (not on Y): <c>Game.Items[Equipment.Sword]</c>.</summary>
public enum Equipment { Sword, Shield, Armor, Gloves, Boots, Flippers, MoonPearl }

/// <summary>The item menu's pictures that are no item's (<see cref="ItemRegistry.MenuIcon"/>): the pendants, a dungeon's map, compass and big key, a whole heart.</summary>
public enum MenuPicture { GreenPendant, BluePendant, RedPendant, Map, Compass, BigKey, Heart }

/// <summary>What a bottle holds (<see cref="Bottle.Content"/>).</summary>
public enum BottleContent
{
    None, Mushroom, Empty, RedPotion, GreenPotion, BluePotion, Fairy, Bee, GoodBee,
    /// <summary>Something a mod put in it (<see cref="Bottle.Hold"/>).</summary>
    Held,
}

// The game's own items and equipment as the game file holds them, their names and the item menu's pictures, and the
// Y item: for a mod that shows them its own way (a menu of its own). The pictures are the game's (its HUD tiles and
// colors as they are now), 16 x 16.
public sealed partial class ItemRegistry
{
    // the Y items in the menu's order
    internal static readonly ItemId[] kYItems = Array.ConvertAll((ItemId[])Enum.GetValues(typeof(ItemId)), x => x).AsSpan(1).ToArray();

    // The shovel that is no flute (CodeDifference.ShovelHasItsPlace): no ItemId of the game's; the menu's place 16, which has no bottle then.
    internal const ItemId kShovel = (ItemId)21;
    private static int PlaceOf(ItemId item) => (int)(item == kShovel ? ItemId.Bottle : item);

    /// <summary>The level of a Y item, as the game file keeps it (0: not owned; bow 1-4, boomerang 1-2, mushroom 1 / powder 2, shovel 1 / flute 2-3...).</summary>
    internal int Level(ItemId item) => item switch
    {
        ItemId.None => 0,
        ItemId.Bottle => HasBottle() ? 1 : 0,
        kShovel => g_ram[0xF34F],
        _ => g_ram[0xF340 + (int)item - 1],
    };

    internal bool Has(ItemId item) => Level(item) != 0;

    private bool HasBottle()
    {
        for (int i = 1; i <= 4; i++)
            if (Bottle(i) != 0)
                return true;
        return false;
    }

    // what bottle 1-4 holds (BottleContent)
    internal int Bottle(int bottle) => bottle is >= 1 and <= 4 ? g_ram[0xF35C + bottle - 1] : 0;

    internal static string BottleName(BottleContent content) => content switch
    {
        BottleContent.Mushroom => "Mushroom", BottleContent.Empty => "Empty bottle", BottleContent.RedPotion => "Red potion",
        BottleContent.GreenPotion => "Green potion", BottleContent.BluePotion => "Blue potion", BottleContent.Fairy => "Fairy",
        BottleContent.Bee => "Bee", BottleContent.GoodBee => "Good bee", _ => "",
    };

    internal string Name(ItemId item) => (item, Level(item)) switch
    {
        (ItemId.Bow, >= 3) => "Silver bow",
        (ItemId.Bow, _) => "Bow",
        (ItemId.Boomerang, 2) => "Magic boomerang",
        (ItemId.Boomerang, _) => "Boomerang",
        (ItemId.Hookshot, _) => "Hookshot",
        (ItemId.Bombs, _) => "Bombs",
        (ItemId.Mushroom, 2) => "Magic powder",
        (ItemId.Mushroom, _) => "Mushroom",
        (ItemId.FireRod, _) => "Fire rod",
        (ItemId.IceRod, _) => "Ice rod",
        (ItemId.Bombos, _) => "Bombos medallion",
        (ItemId.Ether, _) => "Ether medallion",
        (ItemId.Quake, _) => "Quake medallion",
        (ItemId.Lamp, _) => "Lamp",
        (ItemId.Hammer, _) => "Magic hammer",
        (ItemId.Flute, 1) => "Shovel",
        (ItemId.Flute, _) => "Flute",
        (kShovel, _) => "Shovel",
        (ItemId.BugNet, _) => "Bug-catching net",
        (ItemId.Book, _) => "Book of Mudora",
        (ItemId.Bottle, _) => "Bottle",
        (ItemId.CaneOfSomaria, _) => "Cane of Somaria",
        (ItemId.CaneOfByrna, _) => "Cane of Byrna",
        (ItemId.Cape, _) => "Magic cape",
        (ItemId.Mirror, _) => "Magic mirror",
        _ => "",
    };

    // the game's item on Y and, for the bottle, which one (1-4); (None, 0) while a mod's item is on Y or none is
    internal (ItemId Item, int Bottle) EquippedSlot
    {
        get
        {
            if (ModItemRegistry.Instance.Equipped != null || hud_cur_item is 0 or > 20)
                return (ItemId.None, 0);
            if (Hud.ShovelOnY)
                return (kShovel, 0);
            var item = (ItemId)hud_cur_item;
            return (item, item == ItemId.Bottle ? link_item_bottle_index : 0);
        }
    }

    internal bool Equip(ItemId item, int bottle = 0)
    {
        if (item == ItemId.Bottle ? Bottle(bottle) == 0 : !Has(item))
            return false;
        if (ModItemRegistry.Instance.Equipped != null)
            ModItemRegistry.Instance.Equip(null);
        Hud.EquipItem(PlaceOf(item), bottle);
        return true;
    }

    internal int Level(Equipment e) => e switch
    {
        Equipment.Sword => link_sword_type == 0xff ? 0 : link_sword_type,
        Equipment.Shield => link_shield_type,
        Equipment.Armor => link_armor,
        Equipment.Gloves => link_item_gloves,
        Equipment.Boots => link_item_boots,
        Equipment.Flippers => link_item_flippers,
        _ => link_item_moon_pearl,
    };

    internal string Name(Equipment e) => (e, Level(e)) switch
    {
        (Equipment.Sword, 0) => "No sword",
        (Equipment.Sword, 1) => "Fighter's sword",
        (Equipment.Sword, 2) => "Master sword",
        (Equipment.Sword, 3) => "Tempered sword",
        (Equipment.Sword, _) => "Golden sword",
        (Equipment.Shield, 0) => "No shield",
        (Equipment.Shield, 1) => "Fighter's shield",
        (Equipment.Shield, 2) => "Fire shield",
        (Equipment.Shield, _) => "Mirror shield",
        (Equipment.Armor, 0) => "Green mail",
        (Equipment.Armor, 1) => "Blue mail",
        (Equipment.Armor, _) => "Red mail",
        (Equipment.Gloves, 0) => "No gloves",
        (Equipment.Gloves, 1) => "Power glove",
        (Equipment.Gloves, _) => "Titan's mitt",
        (Equipment.Boots, _) => "Pegasus boots",
        (Equipment.Flippers, _) => "Zora's flippers",
        _ => "Moon pearl",
    };

    /// <summary>The three pendants (1 Courage, 2 Power, 3 Wisdom): whether Link has each (<see cref="DungeonPrize.Has"/>), their pictures.</summary>
    public IReadOnlyList<DungeonPrize> Pendants { get; } = new[] { DungeonPrize.Pendant(1), DungeonPrize.Pendant(2), DungeonPrize.Pendant(3) };

    /// <summary>The seven crystals (1-7, the game's numbering): whether Link has each, their pictures.</summary>
    public IReadOnlyList<DungeonPrize> Crystals { get; } = Enumerable.Range(1, 7).Select(DungeonPrize.Crystal).ToArray();

    // the game file's bits (DungeonPrize.Bit)
    internal int PendantBits => g_ram[0xF374];
    internal int CrystalBits => g_ram[0xF37A];

    internal bool Owns(DungeonPrize p) => ((p.Kind == PrizeKind.Pendant ? PendantBits : CrystalBits) & p.Bit) != 0;
    internal void SetOwned(DungeonPrize p, bool has) => SetBit(p.Kind == PrizeKind.Pendant ? 0xF374 : 0xF37A, p.Bit, has);

    private static void SetBit(int address, int mask, bool on) =>
        g_ram[address] = (byte)(on ? g_ram[address] | mask : g_ram[address] & ~mask);

    internal int BestOwned(Equipment e) => LinkWornGear.Instance.Owned(e);

    // ---------------------------------------------------------------- pictures

    internal ModImage Icon(ItemId item, int bottle = 0) =>
        item == ItemId.Bottle ? Picture(Hud.BottleTiles(Bottle(bottle))) : item == kShovel ? IconAt(item, Level(item)) : Picture(Hud.IconTiles((int)item));

    internal ModImage HudItemIcon(int hudItem) => Picture(Hud.IconTiles(hudItem));

    /// <summary>An item's name in the menu's letters, on their own color.</summary>
    internal ModImage HudItemName(int hudItem) => Picture(Hud.NameTiles(hudItem), 16 / Hud.NameRows, Hud.NameRows);

    internal ModImage HudLineIcon(int hudItem) => Picture(Hud.LineIcon(hudItem));

    internal ModImage IconAt(ItemId item, int level) => Picture(TilesAt(item, level));

    private static ushort[] TilesAt(ItemId item, int level) => item == kShovel ? Hud.ShovelTiles(level > 0) : Hud.IconTiles((int)item, level);

    internal ModImage IconFromData(ItemId item, int level) =>
        item == ItemId.Bottle ? Picture(Hud.BottleTiles(level), 2, 2, true) : Picture(TilesAt(item, level), 2, 2, true);

    internal ModImage IconFromData(Equipment e, int level) => Picture(Hud.EquipmentTiles((int)e, level), 2, 2, true);

    internal ModImage Icon(Equipment e) => Picture(Hud.EquipmentTiles((int)e, Level(e)));
    internal ModImage Icon(Equipment e, int level) => Picture(Hud.EquipmentTiles((int)e, level));

    // a pendant's picture (its place in the item menu: its bit's number) or a crystal's
    internal ModImage PrizeIcon(DungeonPrize p) => p.Kind == PrizeKind.Pendant
        ? Picture(Hud.PendantTiles(System.Numerics.BitOperations.Log2((uint)p.Bit), Owns(p)))
        : Picture(Hud.CrystalTiles(Owns(p)), 2, 1);

    private ModImage Counter(ushort[] tiles, int columns) => Picture(tiles, columns, tiles.Length / columns);   // (Parallel Worlds': higher)

    /// <summary>The HUD's rupee, as by the rupee counter. 8 x 8.</summary>
    public ModImage RupeeIcon => Counter(Hud.RupeeTiles, 1);

    /// <summary>
    /// A rupee as the game draws it lying on the ground (8 x 16): green, blue (5) or red (20), from the sprite graphics
    /// and colors loaded now (outdoors and in rooms they always are).
    /// </summary>
    public ModImage RupeePicture(SpriteId type = SpriteId.GreenRupee)
    {
        var (ch, pal) = ZeldaGame.Sprite.ThinAndTallLook((int)type);
        var top = GraphicsRegistry.Instance.SpriteChars(ch, 8, pal);
        var bottom = GraphicsRegistry.Instance.SpriteChars(ch + 0x10, 8, pal);
        return ModImage.Compose(8, 16, (top, 0, 0, 8, 8, 0, 0, false, false), (bottom, 0, 0, 8, 8, 0, 8, false, false));
    }

    /// <summary>The HUD's bomb, as by the bomb counter. 16 x 8.</summary>
    public ModImage BombIcon => Counter(Hud.BombTiles, 2);

    /// <summary>The HUD's arrow, as by the arrow counter (silver with the silver bow). 16 x 8.</summary>
    public ModImage ArrowIcon => Counter(Hud.ArrowTiles(Level(ItemId.Bow) >= 3), 2);

    /// <summary>The HUD's small key, as by the key counter. 8 x 8.</summary>
    public ModImage KeyIcon => Counter(Hud.KeyTiles, 1);

    /// <summary>One of Link's hearts as at the top of the screen, whole or empty, in the color asked. 8 x 8.</summary>
    /// <param name="color">Its color.</param>
    /// <param name="full">Whole; else empty.</param>
    /// <param name="fromGameData">In the colors of the game's own data, whatever the screen shows now.</param>
    public ModImage HeartIcon(HeartColor color = HeartColor.Red, bool full = true, bool fromGameData = false) => Picture(new[]
        { (ushort)(0x2000 | (color switch { HeartColor.Blue => 3, HeartColor.Green => 7, HeartColor.Yellow => 2, _ => 1 }) << 10 | (full ? 0xa0 : 0xa2)) }, 1, 1, fromGameData);

    /// <summary>A digit of the HUD's counters (rupees, bombs, arrows, keys), 0-9. 8 x 8.</summary>
    public ModImage DigitIcon(int digit) => Picture(new[] { (ushort)(0x2490 + Math.Clamp(digit, 0, 9)) }, 1, 1);

    /// <summary>
    /// A game item as Link holds it up when he gets it (as ItemGivingArgs.Item: a small key, a big key, a map, a
    /// compass...), 16 x 16 or 8 x 16, in the sprites' colors now.
    /// Decoded from the game's data (ItemReceipt's graphics), the game's own buffers untouched. Swords and shields,
    /// held up from graphics of their own, are not drawn.
    /// </summary>
    public ModImage ReceiptIcon(ReceiptId receipt) => ReceiptIcon(receipt, false);

    /// <param name="receipt">The item.</param>
    /// <param name="fromGameData">In the colors of the game's own data, whatever the screen shows now (the file select, a mod's
    /// screen before play).</param>
    public ModImage ReceiptIcon(ReceiptId receipt, bool fromGameData)
    {
        int item = (int)receipt;
        if (item < 0 || item >= Misc.kReceiveItemGfx.Length)
            return null;
        ushort[] cgram = fromGameData ? ReceiptColors(item) : ZeldaRtl.Env.ppu.cgram;
        int pal = SpriteMain.kWishPond2_OamFlags[item];
        if ((pal & 0x80) != 0)
            pal = 5;   // animated items (kReceiveItem_Tab0): their first colors
        pal &= 7;
        ulong colors = 1469598103934665603UL;
        for (int c = 1; c < 16; c++)
            colors = (colors ^ cgram[128 + pal * 16 + c]) * 1099511628211UL;
        if (s_receipts.TryGetValue(item, out var hit) && hit.colors == colors)
            return hit.image;

        // DecodeAnimatedSpriteTile_variable into a buffer of its own: the item's sheet after sheet 0x5a
        byte gfx = Misc.kReceiveItemGfx[item];
        if (gfx == 0xff) gfx = 0;
        byte sheet = (gfx == 0x23 || gfx >= 0x37) ? (byte)0x5d : (gfx == 0xc || gfx >= 0x24) ? (byte)0x5c : (byte)0x5b;
        var raw = new byte[0x2000];
        LoadGfx.Decomp_spr(raw, 0x600, sheet);
        LoadGfx.Decomp_spr(raw, 0, 0x5a);
        // WriteTo4BPPBuffer_at_7F4000: two 3bpp tiles a row, the second row 0x180 further; colors 8-15 (the high
        // expansion): a pixel's index is its 3 bits + 8
        int src0 = LoadGfx.kDecodeAnimatedSpriteTile_Tab[gfx];
        bool wide = Misc.kReceiveItem_Tab1[item] == 2;
        int w = wide ? 16 : 8;
        var px = new uint[w * 16];
        for (int row = 0; row < 2; row++)
        {
            int src = src0 + row * 0x180;
            for (int tile = 0; tile < (wide ? 2 : 1); tile++)
            {
                int planes2 = src + 0x10;
                for (int y = 0; y < 8; y++)
                {
                    int b0 = raw[src + y * 2], b1 = raw[src + y * 2 + 1], b2 = raw[planes2 + y];
                    for (int x = 0; x < 8; x++)
                    {
                        int bit = 7 - x;
                        int c = (b0 >> bit & 1) | (b1 >> bit & 1) << 1 | (b2 >> bit & 1) << 2;
                        if (c == 0)
                            continue;
                        ushort col = cgram[128 + pal * 16 + 8 + c];
                        uint r = (uint)(col & 31) * 255 / 31, g = (uint)(col >> 5 & 31) * 255 / 31, bl = (uint)(col >> 10 & 31) * 255 / 31;
                        px[(row * 8 + y) * w + tile * 8 + x] = 0xff000000 | bl << 16 | g << 8 | r;
                    }
                }
                src = planes2 + 8;
                if ((src & 0x78) == 0)
                    src += 0x180;   // (Expand3To4High's step past a sheet's row)
            }
        }
        var image = new ModImage(w, 16, px);
        s_receipts[item] = (image, colors);
        return image;
    }

    private readonly Dictionary<int, (ModImage image, ulong colors)> s_receipts = new();

    // The sprites' colors a receipt is held up in (Palette_Load_SpriteMain; the crystal's, Palette_Load_SpriteEnvironment_Dungeon).
    private static ushort[] ReceiptColors(int item)
    {
        var colors = new ushort[256];
        for (int pal = 0; pal < 4; pal++)
            for (int i = 0; i < 15; i++)
                colors[128 + (pal + 1) * 16 + 1 + i] = Assets.GetAssetU16(Assets.kPalette_MainSpr_idx, pal * 15 + i);
        for (int i = 0; i < 7; i++)
            colors[128 + 6 * 16 + 9 + i] = Assets.GetAssetU16(Assets.kPalette_MiscSprite_Indoors_idx, 4 * 7 + i);
        return colors;
    }

    /// <summary>
    /// One of the item menu's pictures that are no item's (16 x 16), drawn from the game's own data whatever the screen
    /// shows now (the file select, a mod's screen before play).
    /// </summary>
    public ModImage MenuIcon(MenuPicture picture)
    {
        ushort[] tiles = picture switch
        {
            MenuPicture.RedPendant => Hud.PendantTiles(0, true), MenuPicture.BluePendant => Hud.PendantTiles(1, true), MenuPicture.GreenPendant => Hud.PendantTiles(2, true),
            MenuPicture.Map => Hud.DungeonThingTiles(0) ?? new ushort[] { 0x28de, 0x28df, 0x28ee, 0x28ef }, MenuPicture.Compass => Hud.DungeonThingTiles(1) ?? new ushort[] { 0x24bf, 0x64bf, 0x2ccf, 0x6ccf },
            MenuPicture.BigKey => Hud.DungeonThingTiles(2) ?? new ushort[] { 0x28d6, 0x68d6, 0x28e6, 0x28e7 }, _ => Hud.HeartPieceTiles(3).ToArray(),
        };
        if (picture == MenuPicture.Heart)
            tiles[3] = (ushort)(tiles[2] ^ 0x4000);   // (its fourth quarter as the third, turned round)
        return Picture(tiles, fromData: true);
    }

    /// <summary>The item menu's heart, with the pieces of heart held now (Game.Link.HeartPieces, 0-3). 16 x 16.</summary>
    public ModImage HeartPieceIcon => Picture(Hud.HeartPieceTiles(PlayerCharacter.Instance.HeartPieces));

    private readonly Dictionary<ulong, (ModImage image, ulong colors)> s_pictures = new();

    // Tiles of the HUD's BG3, cols x rows (2 bits a pixel, character base at VRAM word 0x7000), in the colors of its
    // palettes in CGRAM now. Kept until the tiles' palette colors change.
    private ModImage Picture(ushort[] t, int cols = 2, int rows = 2, bool fromData = false)
    {
        var ppu = ZeldaRtl.Env.ppu;
        Func<int, ushort> vram = fromData ? HudCharFromData : a => ppu.vram[a & 0x7fff];
        Func<int, ushort> cgram = fromData ? HudColorFromData : i => ppu.cgram[i];
        ulong key = fromData ? 0x5eedUL : 0;
        foreach (var w in t)
            key = key * 1000003UL ^ w;
        key = key * 31 + (ulong)(cols * 4 + rows);
        ulong colors = 1469598103934665603UL;
        foreach (var w in t)
            for (int c = 1; c < 4; c++)
                colors = (colors ^ cgram(((w >> 10) & 7) * 4 + c)) * 1099511628211UL;
        if (s_pictures.TryGetValue(key, out var hit) && hit.colors == colors)
            return hit.image;
        int pw = cols * 8, ph = rows * 8;
        var px = new uint[pw * ph];
        for (int q = 0; q < t.Length; q++)
        {
            ushort w = t[q];
            int tile = w & 0x3ff, pal = (w >> 10) & 7;
            bool hflip = (w & 0x4000) != 0, vflip = (w & 0x8000) != 0;
            for (int y = 0; y < 8; y++)
            {
                ushort row = vram(0x7000 + tile * 8 + (vflip ? 7 - y : y));
                for (int x = 0; x < 8; x++)
                {
                    int bit = hflip ? x : 7 - x;
                    int c = (row >> bit & 1) | (row >> (8 + bit) & 1) << 1;
                    if (c == 0)
                        continue;
                    ushort col = cgram(pal * 4 + c);
                    uint r = (uint)(col & 31) * 255 / 31, g = (uint)(col >> 5 & 31) * 255 / 31, b = (uint)(col >> 10 & 31) * 255 / 31;
                    px[(q / cols * 8 + y) * pw + q % cols * 8 + x] = 0xff000000 | b << 16 | g << 8 | r;
                }
            }
        }
        ClearBackground(px, pw, ph);
        var image = new ModImage(pw, ph, px);
        s_pictures[key] = (image, colors);
        return image;
    }

    // The HUD's BG3 characters as the game uploads them (LoadGfx: packs 0x6a, 0x6b, 0x69 at VRAM words 0x7000, 0x7400,
    // 0x7800) and its colors (Palette_Load_HUD: kHudPalData, the first 32 colors), decoded once from the game's data.
    private ushort[] s_hudChars;

    private ushort HudCharFromData(int vramWord)
    {
        if (s_hudChars == null)
        {
            var chars = new ushort[0x1000];
            var raw = new byte[0x1000];   // a pack is 0x800 bytes; room to spare for the decompressor
            int[] packs = { 0x6a, 0x6b, 0x69 };
            for (int p = 0; p < packs.Length; p++)
            {
                Array.Clear(raw);
                LoadGfx.Decomp_spr(raw, 0, packs[p]);
                for (int i = 0; i < 0x400; i++)
                    chars[p * 0x400 + i] = (ushort)(raw[i * 2] | raw[i * 2 + 1] << 8);
            }
            s_hudChars = chars;
        }
        int a = vramWord - 0x7000;
        return a >= 0 && a < s_hudChars.Length ? s_hudChars[a] : (ushort)0;
    }

    private ushort HudColorFromData(int index) => Assets.GetAssetU16(Assets.kHudPalData_idx, index);

    // The item menu's pictures fill their square with a dark color (the menu's black, also their outline): the part
    // of it reached from the edges becomes transparent, except the pixels touching the drawing, which stay as a thin
    // outline. The pictures then sit on anything (a mod's screen, the game) with no square around them.
    private void ClearBackground(uint[] px, int w, int h)
    {
        uint bg = px[0];
        if ((bg & 0xff000000) == 0)
            return;   // already transparent around
        var outside = new bool[px.Length];
        var stack = new Stack<int>();
        for (int x = 0; x < w; x++) { stack.Push(x); stack.Push((h - 1) * w + x); }
        for (int y = 0; y < h; y++) { stack.Push(y * w); stack.Push(y * w + w - 1); }
        while (stack.Count != 0)
        {
            int i = stack.Pop();
            if (outside[i] || px[i] != bg)
                continue;
            outside[i] = true;
            int x = i % w, y = i / w;
            if (x > 0) stack.Push(i - 1);
            if (x < w - 1) stack.Push(i + 1);
            if (y > 0) stack.Push(i - w);
            if (y < h - 1) stack.Push(i + w);
        }
        var clear = new List<int>();
        for (int i = 0; i < px.Length; i++)
        {
            if (!outside[i])
                continue;
            int x = i % w, y = i / w;
            bool touches = false;
            for (int dy = -1; dy <= 1 && !touches; dy++)
                for (int dx = -1; dx <= 1 && !touches; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h)
                        continue;
                    uint n = px[ny * w + nx];
                    touches = (n & 0xff000000) != 0 && n != bg;
                }
            if (!touches)
                clear.Add(i);
        }
        foreach (int i in clear)
            px[i] = 0;
    }
}
