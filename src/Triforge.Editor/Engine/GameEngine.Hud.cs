using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor.Engine;

/// <summary>Numbers the HUD is shown with in the editor (hearts in eighths, magic out of 128).</summary>
public sealed record HudSample(int Hearts = 10, int Capacity = 12, int Magic = 96, int Rupees = 123, int Bombs = 10, int Arrows = 30, int Keys = 2);

public static partial class GameEngine
{
    /// <summary>
    /// The game's HUD as the game draws it (Hud_Rebuild into its tile buffer, then those tiles from the video memory's
    /// BG3 graphics in the game's colours: 256 x 48, its 0 colour see-through), with the numbers given; the game's own
    /// memory is put back after.
    /// </summary>
    public static Task<Picture> Hud(HudSample n) => Run(() =>
    {
        var ppu = ZeldaRtl.Env.ppu;
        bool loaded = false;
        for (int i = 0; i < 512 && !loaded; i++) loaded = ppu.cgram[i] != 0;
        if (!loaded) GoOutdoors(0x2c, AreaMap(0x2c));   // (the game's colours)
        LoadGfx.UploadHudGraphics();   // (its pictures as the game data has them now)
        var keepHud = new byte[0x180];
        Array.Copy(g_ram, 0xC700, keepHud, 0, keepHud.Length);
        var keepLink = new byte[0x80];
        Array.Copy(g_ram, 0xF340, keepLink, 0, keepLink.Length);
        try
        {
            link_health_capacity = (byte)(Math.Clamp(n.Capacity, 1, 20) * 8);
            link_health_current = (byte)Math.Clamp(n.Hearts * 8, 0, link_health_capacity);
            link_magic_power = (byte)Math.Clamp(n.Magic, 0, 128);
            link_rupees_goal = link_rupees_actual = (ushort)Math.Clamp(n.Rupees, 0, 999);
            link_item_bombs = (byte)Math.Clamp(n.Bombs, 0, 99);
            link_num_arrows = (byte)Math.Clamp(n.Arrows, 0, 99);
            link_num_keys = (byte)Math.Clamp(n.Keys, 0, 9);
            for (int i = 0; i < 0x180; i += 2) { g_ram[0xC700 + i] = 0; g_ram[0xC701 + i] = 0; }
            Triforge.ZeldaGame.Hud.Hud_Rebuild();
            var pic = new Picture(256, 48);
            for (int ty = 0; ty < 6; ty++)
                for (int tx = 0; tx < 32; tx++)
                {
                    int k = ty * 32 + tx;
                    if (k >= 165) continue;   // (the game's HUD buffer)
                    int w = BitConverter.ToUInt16(g_ram, 0xC700 + k * 2);
                    int ch = w & 0x3ff, pal = w >> 10 & 7;
                    bool h = (w & 0x4000) != 0, v = (w & 0x8000) != 0;
                    for (int y = 0; y < 8; y++)
                    {
                        ushort p = ppu.vram[(0x7000 + ch * 8 + (v ? 7 - y : y)) & 0x7fff];
                        for (int x = 0; x < 8; x++)
                        {
                            int bit = h ? x : 7 - x;
                            int i = (p >> bit & 1) | (p >> (8 + bit) & 1) << 1;
                            if (i != 0) Put(pic, (ty * 8 + y) * 256 + tx * 8 + x, Rgba(ppu.cgram[pal * 4 + i]));
                        }
                    }
                }
            return pic;
        }
        finally
        {
            Array.Copy(keepHud, 0, g_ram, 0xC700, keepHud.Length);
            Array.Copy(keepLink, 0, g_ram, 0xF340, keepLink.Length);
        }
    });
}
