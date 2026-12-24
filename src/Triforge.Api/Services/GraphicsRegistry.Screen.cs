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
    public ModImage SpriteChars(int ch, int size, int palette, bool flipX = false)
    {
        var ppu = ZeldaRtl.Env.ppu;
        int baseAdr = (ch & 0x100) != 0 ? ppu.objTileAdr2 : ppu.objTileAdr1;
        var px = new uint[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int tile = ((((ch & 0xff) >> 4) + (y >> 3)) << 4) | (((ch & 0xf) + (x >> 3)) & 0xf);
                int c = Pixel(ppu.vram, baseAdr + tile * 16 + (y & 7), 7 - (x & 7));
                if (c != 0) px[y * size + (flipX ? size - 1 - x : x)] = Rgba(ppu.cgram[0x80 + palette * 16 + c]);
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
            var img = SpriteChars(ch, size, fl >> 1 & 7, (fl & 0x40) != 0);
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
    internal ActorPicture OwnedPicture(int owner, int originX, int originY)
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
            if (OamOwners.Of[e] != owner + 1)
                continue;
            int o = 0x800 + e * 4;
            int ex = g[o] | (g[0xa20 + e] & 1) << 8, ey = g[o + 1];
            if (ex >= 256) ex -= 512;
            if (ey >= 0xf0) continue;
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
    private int Pixel(ushort[] vram, int adr, int bit)
    {
        int p01 = vram[adr & 0x7fff], p23 = vram[(adr + 8) & 0x7fff];
        return (p01 >> bit & 1) | (p01 >> (8 + bit) & 1) << 1 | (p23 >> bit & 1) << 2 | (p23 >> (8 + bit) & 1) << 3;
    }

}
