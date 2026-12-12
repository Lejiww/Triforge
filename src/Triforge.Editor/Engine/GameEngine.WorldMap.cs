using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor.Engine;

/// <summary>The world map (X) as the game draws it: each world's map flat (its mode 7 picture) and the marks' icons.</summary>
public sealed class WorldMapPictures
{
    /// <summary>The Light World's and the Dark World's maps, 512 x 512: the world in the middle 256 (a pixel for 16 of the world's), clouds around.</summary>
    public Picture[] Maps { get; } = new Picture[2];
    /// <summary>Each icon a mark may have (its word as the game's tables hold it: the sprite's flags, then its square), 16 x 16.</summary>
    public Dictionary<int, Picture> Icons { get; } = new();
}

public static partial class GameEngine
{
    /// <summary>The icons the game's marks use (0: the blinking X), the words of kOwMapCrystal*_tab.</summary>
    public static readonly int[] MapIcons = { 0, 0x6038, 0x6032, 0x6034, 0x6434, 0x6234, 0x6632 };

    /// <summary>The world map opened by the game in each world (Link on the Light World, then on the Dark World), read, closed.</summary>
    public static Task<WorldMapPictures> WorldMap() => Run(() =>
    {
        var r = new WorldMapPictures();
        for (int w = 0; w < 2; w++)
        {
            if (!GoTo(w == 0 ? 0x2c : 0x6c)) continue;
            overworld_map_state = 0;
            submodule_index = 7;
            saved_module_for_menu = main_module_index;
            main_module_index = 14;
            for (int f = 0; f < 300 && !(main_module_index == 14 && overworld_map_state == 5); f++) ZeldaRtl.RunFrame(0);
            for (int i = 0; i < 4; i++) ZeldaRtl.RunFrame(0);
            var ppu = ZeldaRtl.Env.ppu;
            r.Maps[w] = Mode7(ppu);
            if (w == 0)
                foreach (int icon in MapIcons) r.Icons[icon] = Icon(ppu, icon);
            // closed as the game does
            overworld_map_state = 6;
            for (int f = 0; f < 300 && main_module_index == 14; f++) ZeldaRtl.RunFrame(0);
            for (int f = 0; f < 120 && submodule_index != 0; f++) ZeldaRtl.RunFrame(0);
        }
        return r;
    });

    // the mode 7 picture: its first 64 x 64 squares (the low bytes of the video memory: NMI_UpdateLoadLightWorldMap's four
    // quarters, the Dark World's middle), each 8 x 8 pixels of 256 colours (the high bytes)
    private static Picture Mode7(Triforge.Snes.Ppu ppu) => Mode7Of(ppu.vram, ppu.cgram);

    private static Picture Mode7Of(ushort[] vram, ushort[] cgram)
    {
        var pic = new Picture(512, 512);
        for (int ty = 0; ty < 64; ty++)
            for (int tx = 0; tx < 64; tx++)
            {
                int ch = vram[ty * 128 + tx] & 0xff;
                for (int y = 0; y < 8; y++)
                    for (int x = 0; x < 8; x++)
                    {
                        int c = vram[ch * 64 + y * 8 + x] >> 8;
                        Put(pic, (ty * 8 + y) * 512 + tx * 8 + x, Rgba(cgram[c]));
                    }
            }
        return pic;
    }

    // a mark's icon: the X a small sprite (its first picture), the others big ones (16 x 16), with their colours and flips
    private static Picture Icon(Triforge.Snes.Ppu ppu, int word)
    {
        int flags = word == 0 ? 0x32 : word & 0xff, ch = word == 0 ? 0x68 : word >> 8;
        int size = word == 0 ? 8 : 16, pal = flags >> 1 & 7;
        var pic = new Picture(16, 16);
        int off = (16 - size) / 2;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int sx = (flags & 0x40) != 0 ? size - 1 - x : x, sy = (flags & 0x80) != 0 ? size - 1 - y : y;
                int c = ch + (sy >> 3) * 16 + (sx >> 3);
                int adr = ppu.objTileAdr1 + (c & 0xff) * 16 + (sy & 7);
                ushort p01 = ppu.vram[adr & 0x7fff], p23 = ppu.vram[(adr + 8) & 0x7fff];
                int bit = 7 - (sx & 7);
                int v = (p01 >> bit & 1) | (p01 >> (8 + bit) & 1) << 1 | (p23 >> bit & 1) << 2 | (p23 >> (8 + bit) & 1) << 3;
                if (v != 0) Put(pic, (off + y) * 16 + off + x, Rgba(ppu.cgram[128 + pal * 16 + v]));
            }
        return pic;
    }
}
