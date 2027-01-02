using System.Collections.Generic;
using System.Linq;
using Triforge.ZeldaGame;

namespace Triforge.Api;

// Pictures of what the game has loaded now, read from its video memory and colors (nothing is changed):
// its background layers 1 and 2 without the sprites (a place as it is drawn, e.g. a house's floor and furniture), and
// its sprites' 8 x 8 graphics in a sprite palette (e.g. a character's poses, to animate it on a mod's screen).
public sealed partial class GraphicsRegistry
{
    /// <summary>A person's picture facing <paramref name="facing"/>, frame 0 or 1, and where its top left is from his place.</summary>
    public PersonPicture PersonPicture(PersonId kind, Facing facing = Facing.Down, int frame = 0) => GamePeople.Instance.Picture(kind, facing, frame);

    /// <summary>A person has the game's four directions (else only his front view, whatever his facing).</summary>
    public bool PersonHasDirections(PersonId kind) => GamePeople.Instance.HasDirections(kind);

    /// <summary>The HUD layer's (BG3's) vertical scroll the PPU draws with now (the item menu slides by it).</summary>
    public int HudVScroll => ZeldaRtl.Env.ppu.bgLayer[2].vScroll;

    /// <summary>
    /// Background layers 2 then 1 (1 over 2, their color 0 left out) of a rectangle of the view, in pixels from the
    /// view's top left (as the game draws it now: its scroll; a layer the game does not show is left out). Black where
    /// neither draws.
    /// </summary>
    public ModImage Background(int x, int y, int w, int h)
    {
        var ppu = ZeldaRtl.Env.ppu;
        var px = new uint[w * h];
        for (int layer = 1; layer >= 0; layer--)
        {
            // Outdoors layer 1 is often hidden, its tiles those of an effect that is not there: nothing of it is seen.
            if (((ppu.screenEnabled[0] | ppu.screenEnabled[1]) & 1 << layer) == 0) continue;
            var bg = ppu.bgLayer[layer];
            for (int j = 0; j < h; j++)
            {
                int yy = (y + j + bg.vScroll) & 0x3ff;
                int sc = bg.tilemapAdr + (((yy >> 3) & 0x1f) << 5);
                if ((yy & 0x100) != 0 && bg.tilemapHigher) sc += bg.tilemapWider ? 0x800 : 0x400;
                for (int i = 0; i < w; i++)
                {
                    int xx = (x + i + bg.hScroll) & 0x3ff;
                    int tp = (sc + ((xx >> 8 & 1) != 0 && bg.tilemapWider ? 0x400 : 0) + ((xx >> 3) & 0x1f)) & 0x7fff;
                    int e = ppu.vram[tp];
                    int ch = e & 0x3ff, pal = e >> 10 & 7;
                    int row = (e & 0x8000) != 0 ? 7 - (yy & 7) : yy & 7, col = (e & 0x4000) != 0 ? 7 - (xx & 7) : xx & 7;
                    int c = Pixel(ppu.vram, bg.tileAdr + ch * 16 + row, 7 - col);
                    if (c != 0) px[j * w + i] = Rgba(ppu.cgram[pal * 16 + c]);
                }
            }
        }
        for (int i = 0; i < px.Length; i++) if (px[i] == 0) px[i] = 0xff000000;
        return new ModImage(w, h, px);
    }

    /// <summary>
    /// Sprite graphics loaded now: a square of 8 x 8 chars (<paramref name="size"/> 8 or 16 pixels) from char
    /// <paramref name="ch"/> (0-511, as an OAM entry gives it: + 0x100 for the second name table), in sprite palette
    /// <paramref name="palette"/> (0-7), turned left to right if asked. Color 0 is see-through.
    /// </summary>
    /// <remarks>Inside a look's drawing (<see cref="ILook"/>): the graphics and the colors the actor itself is drawn with.</remarks>
    public ModImage SpriteChars(int ch, int size, int palette, bool flipX = false) =>
        SpriteChars(ch, size, palette & 7, flipX, LookRunner.Bank, LookRunner.Colors?[palette & 7]);

    // The same with the graphics and the colors a sprite has of its own (null: those loaded), as the PPU draws its pieces.
    private static ModImage SpriteChars(int ch, int size, int palette, bool flipX, Triforge.Snes.Ppu.AreaBank bank, ushort[] own)
    {
        var cg = ZeldaRtl.Env.ppu.cgram;
        own ??= bank?.ObjRows[palette];
        var px = new uint[size * size];
        for (int y = 0; y < size; y++)
            for (int tx = 0; tx < size; tx += 8)
            {
                var (words, at) = CharRow(bank, ch, tx >> 3, y);
                for (int x = 0; x < 8; x++)
                    if (Pixel(words, at, 7 - x) is var c and not 0)
                        px[y * size + (flipX ? size - 1 - tx - x : tx + x)] = Rgba(own != null ? own[c] : cg[0x80 + palette * 16 + c]);
            }
        return new ModImage(size, size, px);
    }

    // Where a row of an 8 x 8 char is: in the sprite's own graphics when they have it, else in the video memory.
    private static (ushort[] Words, int At) CharRow(Triforge.Snes.Ppu.AreaBank bank, int ch, int right, int y)
    {
        var ppu = ZeldaRtl.Env.ppu;
        int tile = ((((ch & 0xff) >> 4) + (y >> 3)) << 4) | (((ch & 0xf) + right) & 0xf);
        int at = ((ch & 0x100) != 0 ? ppu.objTileAdr2 : ppu.objTileAdr1) + tile * 16 + (y & 7) & 0x7fff;
        if (bank == null)
            return (ppu.vram, at);
        if (bank.HasObj(at))
            return (bank.ObjChars, at - Triforge.Snes.Ppu.AreaBank.ObjFirst);
        return bank.LowChars != null && (uint)(at - Triforge.Snes.Ppu.AreaBank.LowFirst) < Triforge.Snes.Ppu.AreaBank.LowWords - 8
            ? (bank.LowChars, at - Triforge.Snes.Ppu.AreaBank.LowFirst) : (ppu.vram, at);
    }

    /// <summary>What <see cref="SpriteChars(int, int, int, bool)"/> gives now, as a number: the same graphics in the same colors, the same.</summary>
    internal static ulong CharsKey(int ch, int size, int palette)
    {
        const ulong kPrime = 1099511628211UL;
        ulong key = 1469598103934665603UL ^ (ulong)size;
        var cg = ZeldaRtl.Env.ppu.cgram;
        var own = LookRunner.Colors?[palette] ?? LookRunner.Bank?.ObjRows[palette];
        for (int c = 1; c < 16; c++)
            key = (key ^ (own != null ? own[c] & 0x7fffu : cg[0x80 + palette * 16 + c])) * kPrime;
        for (int y = 0; y < size; y++)
            for (int tx = 0; tx < size; tx += 8)
            {
                var (words, at) = CharRow(LookRunner.Bank, ch, tx >> 3, y);
                key = (key ^ words[at] ^ (ulong)words[at + 8 & 0x7fff] << 16) * kPrime;
            }
        return key;
    }

    // The same from any sprite graphics: words with char 0 (or 0x100) at `table`, colors with the sprites' from `colors`.
    internal static ModImage SpriteChars(ushort[] vram, int table, ushort[] cgram, int colors, int ch, int size, int palette, bool flipX)
    {
        var px = new uint[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int tile = ((((ch & 0xff) >> 4) + (y >> 3)) << 4) | (((ch & 0xf) + (x >> 3)) & 0xf);
                int from = table + tile * 16 + (y & 7);
                if (from < 0 || from + 8 >= vram.Length) continue;   // (graphics that hold a part of the tiles only)
                int c = Pixel(vram, from, 7 - (x & 7));
                if (c != 0) px[y * size + (flipX ? size - 1 - x : x)] = Rgba(cgram[colors + palette * 16 + c]);
            }
        return new ModImage(size, size, px);
    }

    /// <summary>
    /// A game sprite as it is drawn now: the OAM pieces within <paramref name="reach"/> pixels of its place
    /// (not the common shadow), put together from the sprite graphics and colors loaded, cut to what they cover. Null
    /// when nothing of it is drawn. Pieces of another sprite (or of Link) standing that close come in too.
    /// </summary>
    internal ModImage SpritePicture(Sprite sprite, int reach = 20)
    {
        var g = Ram.g_ram;
        int sx = sprite.X - Ram.BG2HOFS_copy2, sy = sprite.Y - Ram.BG2VOFS_copy2 - sprite.Z;
        var pieces = new List<(int x, int y, ModImage img, bool flipY)>();
        for (int e = 127; e >= 0; e--)   // back to front: the first entries are in front
        {
            int o = 0x800 + e * 4;
            int ex = g[o] | (g[0xa20 + e] & 1) << 8, ey = g[o + 1];
            if (ex >= 256) ex -= 512;
            if (ey >= 0xf0) continue;
            int dx = ex - sx, dy = ey - sy;
            if (dx < -reach || dx > reach || dy < -reach || dy > reach) continue;
            int ch = g[o + 2] | (g[o + 3] & 1) << 8, fl = g[o + 3];
            if (ch is >= 0x6c and <= 0x6f) continue;   // the common shadow
            int size = (g[0xa20 + e] & 2) != 0 ? 16 : 8;
            var ppu = ZeldaRtl.Env.ppu;
            var img = SpriteChars(ch, size, fl >> 1 & 7, (fl & 0x40) != 0, ZeldaGame.Sprite.BankAt(e), ppu.oamColorsStamp[e] == ppu.oamStamp ? ppu.oamColors[e] : null);
            pieces.Add((dx, dy, img, (fl & 0x80) != 0));
        }
        if (pieces.Count == 0)
            return null;
        int x0 = pieces.Min(p => p.x), y0 = pieces.Min(p => p.y);
        int w = pieces.Max(p => p.x + p.img.Width) - x0, h = pieces.Max(p => p.y + p.img.Height) - y0;
        return ModImage.Compose(w, h, pieces.Select(p => (p.img, 0, 0, p.img.Width, p.img.Height, p.x - x0, p.y - y0, false, p.flipY)).ToArray());
    }

    /// <summary>
    /// What the game drew of one of its objects this frame (the OAM entries it wrote: 0 Link, his sword and shield
    /// with him), put together and cut to what they cover; its top left from (originX, originY) on the screen. Null
    /// when nothing of it is drawn, or before the first frame that knew its entries (asking starts it).
    /// </summary>
    /// <param name="hiddenToo">Link's pieces as well when a mod hid all of him in this frame</param>
    internal ActorPicture OwnedPicture(int owner, int originX, int originY, bool hiddenToo = false)
    {
        if (!OamOwners.ModsTrack)
        {
            OamOwners.ModsTrack = true;   // the owners are kept from the next frame on
            return null;
        }
        var g = Ram.g_ram;
        var pieces = new List<(int x, int y, ModImage img, bool flipY)>();
        for (int e = 127; e >= 0; e--)   // back to front: the first entries are in front
        {
            int hidden = hiddenToo ? ZeldaGame.LinkParts.HiddenY(e) : -1;
            if (OamOwners.Of[e] != owner + 1 && hidden < 0)
                continue;
            int o = 0x800 + e * 4;
            int ex = g[o] | (g[0xa20 + e] & 1) << 8, ey = hidden >= 0 ? hidden : g[o + 1];
            if (ex >= 256) ex -= 512;
            if (ey >= 0xf0) continue;
            var ppu = ZeldaRtl.Env.ppu;
            if (ppu.oamOffStamp[e] == ppu.oamStamp)   // (far from the console's screen, in a larger picture)
                (ex, ey) = (ex + ppu.oamOff[e].X, ey + ppu.oamOff[e].Y);
            int ch = g[o + 2] | (g[o + 3] & 1) << 8, fl = g[o + 3];
            int size = (g[0xa20 + e] & 2) != 0 ? 16 : 8;
            pieces.Add((ex, ey, SpriteChars(ch, size, fl >> 1 & 7, (fl & 0x40) != 0), (fl & 0x80) != 0));
        }
        if (pieces.Count == 0)
            return null;
        int x0 = pieces.Min(p => p.x), y0 = pieces.Min(p => p.y);
        int w = pieces.Max(p => p.x + p.img.Width) - x0, h = pieces.Max(p => p.y + p.img.Height) - y0;
        var image = ModImage.Compose(w, h, pieces.Select(p => (p.img, 0, 0, p.img.Width, p.img.Height, p.x - x0, p.y - y0, false, p.flipY)).ToArray());
        return new ActorPicture(image, x0 - originX, y0 - originY);
    }

    // A 4 bit pixel: bit planes 0 / 1 in the word at adr, 2 / 3 eight words further.
    private static int Pixel(ushort[] vram, int adr, int bit)
    {
        int p01 = vram[adr & 0x7fff], p23 = vram[(adr + 8) & 0x7fff];
        return (p01 >> bit & 1) | (p01 >> (8 + bit) & 1) << 1 | (p23 >> bit & 1) << 2 | (p23 >> (8 + bit) & 1) << 3;
    }

}
