
namespace Triforge.ZeldaGame;

/// <summary>
/// How far the visible picture reaches past the 256x224 SNES screen, in pixels, on each side of the BG2 scroll
/// position (widescreen extra columns, 240-line mode, wide-camera shift). The sprite / ancilla activation and
/// despawn ranges use it so enemies are loaded just outside the view instead of popping in inside the extra space.
/// Computed from the game state when asked (camera + area bounds, same code as the PPU side space), so the
/// leading edge only moves when the camera scrolls, and the game's edge scans never skip a column.
/// All zero (C ranges unchanged) when <see cref="GameHost.PortAdditions"/> is false.
/// </summary>
public static class ViewReach
{
    public static int Left, Right, Top, Bottom;

    private static bool s_maxScope;

    // The wide picture with "unchanged_sprites" (ExtendedAspectRatio): the sprites keep the C's ranges too, as the C's
    // own widescreen does without kFeatures0_ExtendScreen64 (the game plays as on the console).
    private static bool WideSprites => (Features.enhanced_features0 & Features.kFeatures0_ExtendScreen64) != 0;

    /// <summary>
    /// Sprite_ActivateAllProxima runs while the area loads, before the view of the area exists: until EndMaxScope
    /// the reach is the widest any view can have (the edge scans then never start inside an unscanned band).
    /// </summary>
    public static void BeginMaxScope()
    {
        s_maxScope = false;
        Left = Right = Top = Bottom = 0;
        var ppu = ZeldaRtl.Env.ppu;
        if (!GameHost.PortAdditions || ppu == null || !WideSprites)
            return;
        Left = Right = ppu.extraLeftRight * (Config.Instance.WideCamera ? 2 : 1);
        Top = Bottom = ppu.extraBottomMax;
        s_maxScope = true;
    }

    public static void EndMaxScope() => s_maxScope = false;

    /// <summary>Between <see cref="BeginMaxScope"/> and <see cref="EndMaxScope"/>: the scroll position is the scan's, not the view's.</summary>
    public static bool IsScanningArea => s_maxScope;

    public static void Refresh()
    {
        if (s_maxScope)
            return;
        Left = Right = Top = Bottom = 0;
        var ppu = ZeldaRtl.Env.ppu;
        if (!GameHost.PortAdditions || ppu == null || !WideSprites || (ppu.extraLeftRight == 0 && ppu.extraBottomMax == 0))
            return;
        ZeldaRtl.ComputeSideSpace(false, out int l, out int r, out int b, out int sx, out int sy);
        l = System.Math.Clamp(l, 0, ppu.extraLeftRight);
        r = System.Math.Clamp(r, 0, ppu.extraLeftRight);
        b = System.Math.Clamp(b, 0, ppu.extraBottomMax);
        Left = System.Math.Max(l - sx, 0);
        Right = System.Math.Max(r + sx, 0);
        Top = System.Math.Max(sy, 0);
        Bottom = System.Math.Max(b - sy, 0);
    }

    /// <summary>
    /// Despawn margins past the visible edges (the C uses 0x40 left, 0x30 right). A 9-bit OAM x only tells apart
    /// 512 pixels: a live sprite further than that from the view centre would be drawn on the opposite side, so the
    /// margins shrink when the view is very wide.
    /// </summary>
    public static void DespawnMargins(int xl, int xr, out int left, out int right)
    {
        // The C margins. Live sprites past the 9-bit OAM range are placed by Ppu.oamTrueX, or hidden by
        // Oam.SpriteOffView while their tiles cannot be on screen.
        left = 0x40;
        right = 0x30;
    }

    /// <summary>
    /// Port customisation (wide view): the whole screen Link is on lives, not only the part the 4:3 SNES view
    /// shows. On, every enemy of the overworld area is loaded when the area loads (<see cref="Sprite.Sprite_ActivateAllProxima"/>),
    /// and a sprite off the view is neither removed nor frozen while it stays in the area (outdoors) or in Link's part of
    /// the room (indoors: <see cref="FrozenBeside"/>); off the view it is only not drawn. Off (no port additions, or the wide picture with
    /// "unchanged_sprites"): the C's ranges.
    /// </summary>
    public static bool WholeScreen
    {
        get
        {
            var ppu = ZeldaRtl.Env.ppu;
            return GameHost.PortAdditions && ppu != null && WideSprites && (ppu.extraLeftRight != 0 || ppu.extraBottomMax != 0)
                && !(OpenWorld.Enabled && Ram.player_is_indoors == 0);   // the open world has its own rule (OpenWorld.FrozenOffView)
        }
    }

    /// <summary>A sprite there lives only because the whole screen does: off the SNES picture, past where the C freezes or removes one.</summary>
    public static bool IsPastTheC(ushort x, ushort y) =>
        ((ushort)(x - Ram.BG2HOFS_copy2 + 0x40) >= 0x170 || (ushort)(y - Ram.BG2VOFS_copy2 + 0x40) >= 0x170) && KeepsAlive(x, y);

    /// <summary>
    /// True when world pixel (x, y) is in the screen Link is on (the overworld area, the dungeon room or big room)
    /// and <see cref="WholeScreen"/> is on: a sprite there stays alive and active off the view.
    /// </summary>
    public static bool KeepsAlive(ushort x, ushort y)
    {
        if (!WholeScreen)
            return false;
        if (Ram.player_is_indoors == 0)
            return (ushort)(x - Ram.sprcoll_x_base) < Ram.sprcoll_x_size && (ushort)(y - Ram.sprcoll_y_base) < Ram.sprcoll_y_size;
        int x0, y0, w, h;
        if (DungBigRoom.Active)
        {
            x0 = DungBigRoom.X0; y0 = DungBigRoom.Y0; w = DungBigRoom.Width * 0x200; h = DungBigRoom.Height * 0x200;
        }
        else
        {
            if (Ram.submodule_index == 0 && !DungeonWideView.InLinksPart(x, y))
                return false;
            x0 = Ram.link_x_coord + 8 & ~0x1ff; y0 = Ram.link_y_coord + 12 & ~0x1ff; w = h = 0x200;
        }
        return (uint)(x - x0) < (uint)w && (uint)(y - y0) < (uint)h;
    }

    /// <summary>
    /// Indoors, a sprite in another part of the room than Link's (behind a wall or a door: the picture slides to it):
    /// it lives as on the console, only within the C's own range around the SNES picture. The wide view never shows
    /// it, and an enemy that moved there before Link comes in would not be where the game means it.
    /// </summary>
    /// <param name="anyHeight">the sprite is not frozen by its height (sprite_flags4 bit 5)</param>
    public static bool FrozenBeside(ushort x, ushort y, bool anyHeight) =>
        WholeScreen && Ram.player_is_indoors != 0 && Ram.submodule_index == 0 && !DungBigRoom.Active && !DungeonWideView.InLinksPart(x, y)
        && ((ushort)(x - Ram.BG2HOFS_copy2 + 0x40) >= 0x170 || (ushort)(y - Ram.BG2VOFS_copy2 + 0x40) >= 0x170 && !anyHeight);

    /// <summary>
    /// True when a sprite at screen offset (rx, ry) from the BG2 scroll is past the C's despawn range (only a sprite
    /// <see cref="KeepsAlive"/> kept can be there): its OAM entries are hidden, as the 8-bit OAM y and 9-bit x would
    /// show it at a wrong place.
    /// </summary>
    public static bool PastCRange(int rx, int ry)
    {
        int xt = (Features.enhanced_features0 & Features.kFeatures0_ExtendScreen64) != 0 ? 0x40 : 0;
        Widen(xt, out int xl, out int xr);
        return rx < -0x40 - xl || rx >= 0x130 + xr || ry < -0x40 - Top || ry >= 0x130 + Bottom;
    }

    /// <summary>Widens a symmetric C margin (the ExtendScreen64 xt) to the visible reach on each side.</summary>
    public static void Widen(int xt, out int left, out int right)
    {
        Refresh();
        left = xt > Left ? xt : Left;
        right = xt > Right ? xt : Right;
    }
}
