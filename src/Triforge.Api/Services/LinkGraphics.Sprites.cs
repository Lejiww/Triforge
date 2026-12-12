using System;
using Triforge.ZeldaGame;
using A = Triforge.ZeldaGame.Assets;

using Triforge.Modding;

namespace Triforge.Api;

// Link's look in the game: the game's own one, or a LinkSprite a mod applies.
public sealed partial class LinkGraphics
{
    private LinkSprite s_original;

    /// <summary>The game's own Link (as loaded at start).</summary>
    public LinkSprite Original => s_original ??= Capture("Link", "Nintendo");

    /// <summary>The look a mod applied (null: the game's own).</summary>
    internal LinkSprite Applied { get; private set; }

    private LinkSprite Capture(string name, string author)
    {
        var pal = new byte[LinkSprite.PaletteSize];
        Array.Copy(A.g_asset_ptrs[A.kPalette_ArmorAndGloves_idx], A.g_asset_offsets[A.kPalette_ArmorAndGloves_idx], pal, 0, pal.Length);
        return new LinkSprite((byte[])A.kLinkGraphics.Clone(), pal, (ushort[])LoadGfx.kGlovesColor.Clone())
        {
            Name = name, Author = author, Description = "The hero as in the original game.",
        };
    }

    /// <summary>
    /// The colors of Link's gloves (the power glove's, then the titan's mitt's), as 0xRRGGBB; for every game file. Null:
    /// the game's.
    /// </summary>
    public void SetGloveColors(uint? powerGlove, uint? titansMitt)
    {
        var game = Original.Gloves;
        LoadGfx.kGlovesColor[0] = powerGlove is uint a ? Snes(a) : game[0];
        LoadGfx.kGlovesColor[1] = titansMitt is uint b ? Snes(b) : game[1];
    }

    /// <summary>The colors of Link's gloves now (power glove, titan's mitt), 0xRRGGBB.</summary>
    public (uint PowerGlove, uint TitansMitt) GloveColors => (Rgb(LoadGfx.kGlovesColor[0]), Rgb(LoadGfx.kGlovesColor[1]));

    private static ushort Snes(uint rgb) => (ushort)((rgb >> 19 & 31) | (rgb >> 11 & 31) << 5 | (rgb >> 3 & 31) << 10);
    private static uint Rgb(ushort c) => (uint)((c & 31) << 19 | (c >> 5 & 31) << 11 | (c >> 10 & 31) << 3);

    /// <summary>Gives Link this look at once (the game's tiles and palettes are replaced).</summary>
    public void Apply(LinkSprite sprite)
    {
        ArgumentNullException.ThrowIfNull(sprite);
        _ = Original;   // keep the game's own look before replacing it
        Array.Copy(sprite.Sheet, A.kLinkGraphics, LinkSprite.SheetSize);
        // The armor palette asset is 5 x 15 colors: the sprite gives the first four.
        byte[] asset = A.g_asset_ptrs[A.kPalette_ArmorAndGloves_idx];
        if (!s_paletteCopied)
        {
            // Own copy of the asset so the shared assets file stays as loaded.
            var copy = new byte[A.g_asset_sizes[A.kPalette_ArmorAndGloves_idx]];
            Array.Copy(asset, A.g_asset_offsets[A.kPalette_ArmorAndGloves_idx], copy, 0, copy.Length);
            GameData.Instance.Assets.Replace("kPalette_ArmorAndGloves", copy);
            s_paletteCopied = true;
        }
        Array.Copy(sprite.Palette, A.g_asset_ptrs[A.kPalette_ArmorAndGloves_idx], LinkSprite.PaletteSize);
        var gloves = sprite.Gloves ?? Original.Gloves;
        LoadGfx.kGlovesColor[0] = gloves[0];
        LoadGfx.kGlovesColor[1] = gloves[1];
        Applied = sprite;
        s_reloadPalette = true;
        AfterFrame();
    }

    private bool s_paletteCopied, s_reloadPalette;

    // Link's colors are in the game's palette buffers: reload them the way the game does when his mail changes,
    // as soon as Link is shown (now, or once a game file or a save state is in play).
    internal void AfterFrame()
    {
        if (!s_reloadPalette || Applied == null)
            return;
        int m = Ram.main_module_index;
        if (m == 0x07 || m == 0x09 || m == 0x0b || m == 0x0e)
        {
            LoadGfx.Palette_Load_LinkArmorAndGloves();
            s_reloadPalette = false;
        }
    }

    // A save state brings back the palette buffers of its time.
    internal void OnStateLoaded() => s_reloadPalette = Applied != null;

    // back to the game's own Link
    internal void Restore() => Apply(Original);

    /// <summary>
    /// The look of game file 1-3 on the file select, where the game shows each file's Link (null: the look in use).
    /// Set by a mod whose looks belong to a game file; called each frame of the file select, keep it quick.
    /// </summary>
    public Func<int, LinkSprite> FileLook { get; set; }

    private readonly System.Collections.Generic.Dictionary<(LinkSprite, int, int), ModImage> s_filePictures = new();

    // SelectFile_Func5_DrawOams drew Link of game file k (0-2), head and body at OAM entries oam, oam + 1: when the
    // file has a look of its own, those two are hidden and the same pose is drawn from the file's look and mail.
    internal void DrawFileSelect(int k, int oam)
    {
        var get = FileLook;
        if (get == null)
            return;
        LinkSprite look;
        try { look = get(k + 1); }
        catch (Exception ex)
        {
            FileLook = null;
            ModLog.Write(get.Method.DeclaringType?.Assembly.GetName().Name ?? "mod", ModLogLevel.Error,
                $"LinkGraphics.FileLook threw {ex.GetType().Name}: {ex.Message}", ex.ToString());
            return;
        }
        if (look == null || look == (Applied ?? Original))
            return;
        byte[] sram = ZeldaRtl.Env.sram;
        int armor = Math.Min((int)sram[k * 0x500 + LoadGfx.kSrmOffs_Armor], 3), gloves = sram[k * 0x500 + LoadGfx.kSrmOffs_Gloves];
        if (!s_filePictures.TryGetValue((look, armor, gloves), out var picture))
            s_filePictures[(look, armor, gloves)] = picture = FileSelectPose(look, armor, gloves);
        int at = 0x800 + oam * 4;
        int x = Ram.g_ram[at], y = Ram.g_ram[at + 1], priority = Ram.g_ram[at + 3] >> 4 & 3;
        Ram.g_ram[at + 1] = Ram.g_ram[at + 5] = 0xf0;
        GraphicsRegistry.Instance.DrawScreen(picture, 0, x, y, priority);
    }

    /// <summary>
    /// Link standing, facing the player (the file select's pose), 16 x 24, in his look now (or the one
    /// applied) and the colors of a mail (null: the one worn) and gloves (-1: his; 0 none, 1 the power glove, 2 the
    /// titan's mitt) - for a mod's menus (an equipment screen).
    /// </summary>
    public ModImage Standing(MailColor? mail = null, int gloves = -1) => Standing(mail is { } m ? (int)m : -1, gloves);

    private ModImage Standing(int mail, int gloves)
    {
        var look = Applied ?? Original;
        if (mail < 0) mail = Math.Clamp(ItemRegistry.Instance.Level(Equipment.Armor), 0, 2);
        if (gloves < 0) gloves = ItemRegistry.Instance.Level(Equipment.Gloves);
        if (!s_filePictures.TryGetValue((look, mail, gloves), out var picture))
            s_filePictures[(look, mail, gloves)] = picture = FileSelectPose(look, mail, gloves);
        return picture;
    }

    // The file select's pose (link_dma_graphics_index 0x116 * 2): the head (16 x 16) over the body below it, drawn
    // flipped, in the colors of that mail and gloves (Palette_LoadForFileSelect_Armor).
    private ModImage FileSelectPose(LinkSprite look, int armor, int gloves)
    {
        var rgba = new uint[16 * 24];
        var glovesColors = look.Gloves ?? Original.Gloves;
        void Part(int source, int top, bool flip)
        {
            for (int py = 0; py < 16; py++)
                for (int px = 0; px < 16; px++)
                {
                    int tile = source - 0x8000 + (py >= 8 ? 0x200 : 0) + (px >= 8 ? 32 : 0);
                    int i = look.PixelIndex(tile, px & 7, py & 7);
                    if (i == 0)
                        continue;
                    uint c = i == 13 && gloves != 0 ? Rgba(glovesColors[Math.Min(gloves, 2) - 1]) : look.Color(armor, i);
                    rgba[(top + py) * 16 + (flip ? 15 - px : px)] = c;
                }
        }
        Part(Misc.kLinkDmaSources2[0x116], 8, true);
        Part(Misc.kLinkDmaSources1[0x116], 0, false);
        return new ModImage(16, 24, rgba);
    }

    private uint Rgba(ushort c) =>
        0xff000000 | (uint)(c >> 10 & 0x1f) * 255 / 31 << 16 | (uint)(c >> 5 & 0x1f) * 255 / 31 << 8 | (uint)(c & 0x1f) * 255 / 31;

    /// <summary>Width and height of a true color sheet (16 tiles of 8 x 8 a row, like the game's sheet).</summary>
    public int ColorSheetWidth => 128;
    /// <summary>The height of the sheets of <see cref="ApplyColors"/> (their width: 128).</summary>
    public int ColorSheetHeight => LinkSprite.SheetSize / 32 / 16 * 8;

    /// <summary>
    /// Link drawn with true colors (any of 32768 a pixel, transparent where the picture is) instead of his palette:
    /// a picture of <see cref="ColorSheetWidth"/> x <see cref="ColorSheetHeight"/> laid out like the game's sheet (the
    /// tile at byte offset t * 32 of the sheet is at x = t % 16 * 8, y = t / 16 * 8). Same poses and animations as the
    /// game's; the game's own sheet (or the <see cref="Apply"/>-ed one) still gives the shapes the game checks.
    /// <see cref="ColorSheet"/> makes one from a look to start from.
    /// </summary>
    public void ApplyColors(ModImage sheet)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        if (sheet.Width < ColorSheetWidth || sheet.Height < ColorSheetHeight)
            throw new ArgumentException($"A Link color sheet is {ColorSheetWidth} x {ColorSheetHeight}");
        var tiles = new ushort[LinkSprite.SheetSize / 32][];
        for (int t = 0; t < tiles.Length; t++)
        {
            var px = new ushort[64];
            int sx = t % 16 * 8, sy = t / 16 * 8;
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    px[y * 8 + x] = sheet.Pixels.Pixels[(sy + y) * sheet.Width + sx + x];
            tiles[t] = px;
        }
        LinkTrueColor.Tiles = tiles;
    }

    /// <summary>Link's palette again (after <see cref="ApplyColors"/>).</summary>
    public void ClearColors() => LinkTrueColor.Clear();

    /// <summary>Width and height of a true color sheet of Link's sword, shield and items (16 tiles a row).</summary>
    public int ItemSheetWidth => 128;
    /// <summary>The height of the sheets of <see cref="ApplyItemColors"/> (their width: 128).</summary>
    public int ItemSheetHeight => LinkTrueColor.RamSize / 32 / 16 * 8;

    /// <summary>
    /// Link's sword, shield and the items he holds or uses (hammer, rods, net, lamp, bow, hookshot...) in true
    /// colors: a picture of <see cref="ItemSheetWidth"/> x <see cref="ItemSheetHeight"/> laid out like the game's
    /// graphics of them in its memory (the tile at offset t * 32 at x = t % 16 * 8, y = t / 16 * 8; the sword in the
    /// first 1.5 rows, the shield next, then the items). The game loads the graphics of the sword and shield Link has:
    /// give a sheet for each (see <c>Game.Items[Equipment.Sword].Level</c>) when they change. <see cref="ItemColorSheet(int, bool)"/> makes one
    /// from what the game has now.
    /// </summary>
    public void ApplyItemColors(ModImage sheet)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        if (sheet.Width < ItemSheetWidth || sheet.Height < ItemSheetHeight)
            throw new ArgumentException($"An item color sheet is {ItemSheetWidth} x {ItemSheetHeight}");
        var tiles = new ushort[LinkTrueColor.RamSize / 32][];
        for (int t = 0; t < tiles.Length; t++)
        {
            var px = new ushort[64];
            int sx = t % 16 * 8, sy = t / 16 * 8;
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                    px[y * 8 + x] = sheet.Pixels.Pixels[(sy + y) * sheet.Width + sx + x];
            tiles[t] = px;
        }
        LinkTrueColor.RamTiles = tiles;
    }

    /// <summary>The game's colors again for the sword, shield and items (after <see cref="ApplyItemColors"/>).</summary>
    public void ClearItemColors() => LinkTrueColor.ClearRam();

    /// <summary>
    /// The sword, shield and items as the game has them now, as a true color sheet in the colors of sprite palette
    /// <paramref name="palette"/> (0-7; the sword and the shield use 5, the items the palette their pose gives
    /// them: make sheets with several and keep each part from the one that fits), to repaint and give to
    /// <see cref="ApplyItemColors"/>.
    /// </summary>
    public ModImage ItemColorSheet(int palette) => ItemColorSheet(palette, false);

    /// <summary><paramref name="pending"/> true takes the colors the game has put in its palette buffer
    /// but not shown yet (a piece just put on while the game is paused, e.g. in a menu).</summary>
    public ModImage ItemColorSheet(int palette, bool pending)
    {
        var cg = ZeldaRtl.Env.ppu.cgram;
        var px = new uint[ItemSheetWidth * ItemSheetHeight];
        for (int t = 0; t < LinkTrueColor.RamSize / 32; t++)
        {
            int b = LinkTrueColor.RamBase + t * 32;
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    int bit = 7 - x;
                    int i = (Ram.g_ram[b + y * 2] >> bit & 1) | (Ram.g_ram[b + y * 2 + 1] >> bit & 1) << 1
                          | (Ram.g_ram[b + 16 + y * 2] >> bit & 1) << 2 | (Ram.g_ram[b + 16 + y * 2 + 1] >> bit & 1) << 3;
                    if (i == 0)
                        continue;
                    ushort c = pending ? Ram.Get_main_palette_buffer(0x80 + (palette & 7) * 16 + i) : cg[0x80 + (palette & 7) * 16 + i];
                    px[(t / 16 * 8 + y) * ItemSheetWidth + t % 16 * 8 + x] =
                        0xff000000u | (uint)((c >> 10) & 31) << 19 | (uint)((c >> 5) & 31) << 11 | (uint)(c & 31) << 3;
                }
        }
        return new ModImage(ItemSheetWidth, ItemSheetHeight, px);
    }

    /// <summary>A look as a true color sheet (with the colors of one of its mails), to repaint and give to <see cref="ApplyColors"/>.</summary>
    public ModImage ColorSheet(LinkSprite sprite, MailColor mail = MailColor.Green) => ColorSheet(sprite, (int)mail);

    private ModImage ColorSheet(LinkSprite sprite, int mail)
    {
        ArgumentNullException.ThrowIfNull(sprite);
        var px = new uint[ColorSheetWidth * ColorSheetHeight];
        for (int t = 0; t < LinkSprite.SheetSize / 32; t++)
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    int i = sprite.PixelIndex(t * 32, x, y);
                    px[(t / 16 * 8 + y) * ColorSheetWidth + t % 16 * 8 + x] = i == 0 ? 0u : sprite.Color(mail, i);
                }
        return new ModImage(ColorSheetWidth, ColorSheetHeight, px);
    }
}
