using System;
using Microsoft.Xna.Framework;
using Triforge.ZeldaGame;

namespace Triforge.Host.Rendering;

/// <summary>
/// How the X map of the Real world and the Parchment opens and closes: no fade to black, the camera pulls back from the
/// very picture Link was in to the map's view, and back down into it as the map closes, so the map seems part of the
/// world. The game opens and closes its map as always (its fade, its loading); only the picture changes: the last
/// picture of the world before the map is kept (<see cref="ShaderPipeline"/> draws it over everything while the game is
/// dark), the map drawn from that picture's place in the world (<see cref="Amount"/> 0) to its own view (1). Once the
/// map is ready the world's picture gives way to the map's own picture of that place, with Link alone kept on it as
/// the game drew him (<see cref="LinkPixels"/>, no HUD), at the map's scale, smaller and smaller as the camera pulls back,
/// until he becomes the map's mark of his head; the other way on the way back down.
/// </summary>
public static class WorldMapZoom
{
    private enum Phase { None, Opening, Open, Closing, Returning }

    private const double OpenSeconds = 1.6, CloseSeconds = 1.2, CrossSeconds = 0.3, ReturnLimit = 3.0;

    private static Phase s_phase;
    private static double s_t0;

    /// <summary>The view between the world's picture (0) and the map's own (1), eased.</summary>
    public static float Amount { get; private set; } = 1f;

    /// <summary>How much the kept picture of the world covers the map (1: only it shows).</summary>
    public static float StillAlpha { get; private set; }

    /// <summary>How much Link, as the game drew him, shows on the map at his place (1 while the camera pulls back,
    /// 0 once the map's mark of his head is there; the other way coming back down).</summary>
    public static float StillMix { get; private set; }

    // Link gives way to the mark of his head between these (Amount)
    private const float SwitchFrom = 0.80f, SwitchTo = 0.94f;
    private static float Mix(float amount) => 1f - SmoothStep(SwitchFrom, SwitchTo, amount);

    /// <summary>Link alone as the game drew him in the kept picture (his OAM pieces, RGBA 0xAABBGGRR), LinkSize square.</summary>
    public const int LinkSize = 64;
    public static readonly uint[] LinkPixels = new uint[LinkSize * LinkSize];

    /// <summary>The middle of <see cref="LinkPixels"/>, in the world's uv.</summary>
    public static Vector2 LinkAt { get; private set; }

    /// <summary>Changes each time Link's picture is kept anew (to upload it).</summary>
    public static int LinkVersion { get; private set; }

    // Link's pieces in the OAM the game drew (Link's own chars, the first two rows of the sprites' first name table,
    // close to him), drawn the PPU's way: the later entries behind.
    private static void KeepLink(float left, float top)
    {
        var ppu = ZeldaRtl.Env.ppu;
        Array.Clear(LinkPixels);
        int lx = Ram.link_x_coord - Ram.BG2HOFS_copy2, ly = Ram.link_y_coord - Ram.BG2VOFS_copy2;
        int ox = lx + 8 - LinkSize / 2, oy = ly + 12 - LinkSize / 2;
        int small = ppu.objSize switch { 3 or 4 => 16, 5 => 32, _ => 8 }, big = ppu.objSize switch { 0 => 16, 1 or 3 => 32, 6 or 7 => 32, _ => 64 };
        for (int i = 127; i >= 0; i--)
        {
            int lo = ppu.oam[i * 2], hi = ppu.oam[i * 2 + 1];
            int y = lo >> 8;
            if (y == 0xf0) continue;
            int hb = ppu.oam[0x100 + (i >> 3)] >> ((i & 7) * 2);
            int x = (lo & 0xff) | (hb & 1) << 8;
            if (x >= 384) x -= 512;
            if (y >= 224) y -= 256;
            int ch = hi & 0x1ff, size = (hb & 2) != 0 ? big : small;
            if ((ch & 0x100) != 0 || (ch & 0xff) >= 0x20) continue;   // not one of Link's chars
            if (Math.Abs(x + size / 2 - lx - 8) > 24 || Math.Abs(y + size / 2 - ly - 12) > 28) continue;
            int pal = hi >> 9 & 7, baseAdr = ppu.objTileAdr1;
            bool hf = (hi & 0x4000) != 0, vf = (hi & 0x8000) != 0;
            for (int py = 0; py < size; py++)
                for (int px = 0; px < size; px++)
                {
                    int sx = hf ? size - 1 - px : px, sy = vf ? size - 1 - py : py;
                    int tile = ((((ch & 0xff) >> 4) + (sy >> 3)) << 4) | (((ch & 0xf) + (sx >> 3)) & 0xf);
                    int a = (baseAdr + tile * 16 + (sy & 7)) & 0x7fff, b = 7 - (sx & 7);
                    int w0 = ppu.vram[a], w1 = ppu.vram[(a + 8) & 0x7fff];
                    int c = (w0 >> b & 1) | (w0 >> (8 + b) & 1) << 1 | (w1 >> b & 1) << 2 | (w1 >> (8 + b) & 1) << 3;
                    if (c == 0) continue;
                    int dx = x + px - ox, dy = y + py - oy;
                    if ((uint)dx >= LinkSize || (uint)dy >= LinkSize) continue;
                    ushort col = ppu.cgram[128 + pal * 16 + c];
                    uint r = (uint)(col & 31) * 255 / 31, g = (uint)(col >> 5 & 31) * 255 / 31, bl = (uint)(col >> 10 & 31) * 255 / 31;
                    LinkPixels[dy * LinkSize + dx] = 0xff000000 | bl << 16 | g << 8 | r;
                }
        }
        LinkAt = new Vector2(left + ox + LinkSize / 2f, top + oy + LinkSize / 2f) / WorldMapArt.WorldSize;
        LinkVersion++;
    }

    /// <summary>The kept picture's place in the world, in the world's uv (its left, top, width, height).</summary>
    public static Vector4 GameView { get; private set; }

    /// <summary>The map is drawn though the game has left it (its way back down into the world).</summary>
    public static bool KeepMap => s_phase == Phase.Closing || s_phase == Phase.Returning && StillAlpha < 1f;

    /// <summary>The transition runs: the map at full light whatever the game's fade.</summary>
    public static bool Running => s_phase is Phase.Opening or Phase.Closing or Phase.Returning;

    /// <summary>The X map opens from the kept picture of the world, or the camera moves: the map drawn from its first
    /// picture on, under the kept one. Without it (a special area, the flute's map) the game fades to black first.</summary>
    public static bool Covers => Running || s_hasStill && XMap && Enabled;

    /// <summary>The map is opening: it opens on the whole world (WorldMapCamera gives the game the X that shows it).</summary>
    public static bool Opening => s_phase == Phase.Opening;

    /// <summary>The map is open and still (the view free to move).</summary>
    public static bool Settled => s_phase == Phase.Open || s_phase == Phase.None;

    /// <summary>The world's picture is to be kept this picture (the next X map may start from it).</summary>
    public static bool KeepsStill => s_phase == Phase.None && Enabled && Ram.main_module_index == 0x09;

    /// <summary>The map's plane and the view as they were when it began to close (the game clears them as it leaves).</summary>
    public static float[] Mode7 { get; } = new float[9];
    public static float CameraZoom { get; private set; } = 1f;
    public static Vector2 CameraPan { get; private set; }

    private static bool Enabled => GameHost.PortAdditions && Config.Instance.WorldMap >= 2;

    private static bool XMap => Ram.main_module_index == 0x0e && Ram.submodule_index == 7;

    private static bool s_hasStill;

    /// <summary>The world's picture was kept (ShaderPipeline), with the view it shows: the camera's place, the picture's size.</summary>
    public static void StillKept(int width, int height)
    {
        var ppu = ZeldaRtl.Env.ppu;
        float left = Ram.BG2HOFS_copy2 - ppu.extraLeftRight + ppu.viewShiftX, top = Ram.BG2VOFS_copy2 + ppu.viewShiftY;   // (the wide camera shifts the view)
        GameView = new Vector4(left, top, width, height) / WorldMapArt.WorldSize;
        KeepLink(Ram.BG2HOFS_copy2, Ram.BG2VOFS_copy2);
        s_hasStill = true;
    }

    /// <summary>Each picture, before it is drawn (<paramref name="now"/>: the game's time, seconds).</summary>
    public static void Update(double now)
    {
        int state = Ram.overworld_map_state;
        switch (s_phase)
        {
            case Phase.None:
                Amount = 1f;
                StillAlpha = 0f;
                StillMix = 0f;
                if ((byte)Ram.overworld_screen_index >= 0x80)
                    s_hasStill = false;   // (a special area is not on the map: the kept picture is the area's before it)
                if (XMap && Enabled && s_hasStill)
                {
                    s_phase = Phase.Opening;
                    s_t0 = -1;
                    Amount = 0f;
                    StillAlpha = 1f;
                    StillMix = 1f;
                }
                return;
            case Phase.Opening:
                if (!XMap)
                {
                    s_phase = Phase.Returning;
                    s_t0 = now - CrossSeconds;   // (the map never showed: the kept picture at once)
                    break;
                }
                if (state >= 3 && s_t0 < 0)
                    s_t0 = now;   // the map is ready: the camera pulls back from the picture laid on it
                Amount = s_t0 < 0 ? 0f : Ease((now - s_t0) / OpenSeconds);
                StillAlpha = s_t0 < 0 ? 1f : 0f;   // (the map at Amount 0 with the picture on it: the same picture)
                StillMix = Mix(Amount);
                if (Amount >= 1f)
                    s_phase = Phase.Open;
                if (state >= 6)
                    Close(now);
                break;
            case Phase.Open:
                Amount = 1f;
                StillAlpha = 0f;
                StillMix = 0f;
                if (!XMap || state >= 6)
                    Close(now);
                break;
            case Phase.Closing:
                Amount = 1f - Ease((now - s_t0) / CloseSeconds);
                StillAlpha = 0f;
                StillMix = Mix(Amount);   // the place's picture becomes the game's own again as the camera comes down
                if (Amount <= 0f)
                {
                    Amount = 0f;
                    StillMix = 1f;
                    s_phase = Phase.Returning;
                    s_t0 = now;
                }
                break;
            case Phase.Returning:
                Amount = 0f;
                StillAlpha = 1f;   // (the map down at the picture, the picture on it: the same picture, kept over the game)
                StillMix = 1f;
                // the world back at its full light: its own picture again
                if (StillAlpha >= 1f && !XMap && (Ram.main_module_index is 0x09 or 0x0b) && ZeldaRtl.Env.ppu.enhFade >= 0.999f || now - s_t0 > ReturnLimit)
                {
                    s_phase = Phase.None;
                    s_hasStill = false;
                    Amount = 1f;
                    StillAlpha = 0f;
                    StillMix = 0f;
                    return;
                }
                break;
        }
    }

    // The map begins to close: its plane and the view kept as they are, the way back down started.
    private static void Close(double now)
    {
        var m = ZeldaRtl.Env.ppu.m7Frame;
        for (int i = 0; i < Mode7.Length; i++)
            Mode7[i] = m[i];
        CameraZoom = WorldMapCamera.Zoom;
        CameraPan = WorldMapCamera.Pan;
        // from wherever the pull back was (a map closed before it ended)
        s_t0 = now - (1.0 - InverseEase(Amount)) * CloseSeconds;
        s_phase = Phase.Closing;
    }

    // Slow at both ends.
    private static float Ease(double k)
    {
        float x = (float)Math.Clamp(k, 0.0, 1.0);
        return x * x * x * (x * (x * 6 - 15) + 10);
    }

    private static double InverseEase(float a)
    {
        double lo = 0, hi = 1;
        for (int i = 0; i < 24; i++)
        {
            double mid = (lo + hi) / 2;
            if (Ease(mid) < a) lo = mid; else hi = mid;
        }
        return lo;
    }

    private static float SmoothStep(float a, float b, float x)
    {
        float t = Math.Clamp((x - a) / (b - a), 0f, 1f);
        return t * t * (3 - 2 * t);
    }
}
