using System;
using System.Collections.Generic;
using Triforge.Snes;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>Port: the world map's marks for a map drawn elsewhere (the panel beside the game). Reads only.</summary>
public static partial class Messaging
{
    /// <summary>A mark of the world map: its place (world pixels), and its picture as the map's sprites have it.</summary>
    internal readonly record struct PanelMark(int X, int Y, int Tile, int Flags, bool Big);

    private const int kCrossTile = 0x68, kNumberFlags = 0x32, kPortal = 15, kPortalTile = 0x6a, kCastleArea = 0x5b;

    /// <summary>The marks a world's map shows at that frame (they blink and turn), as WorldMap_HandleSprites draws them.</summary>
    internal static List<PanelMark> MarksOf(bool dark, uint frame)
    {
        var marks = new List<PanelMark>();
        bool second = (frame & 0x10) != 0;
        void Add(int x, int y, int icon, int number)
        {
            int tile = icon >> 8, flags = icon & 0xff;
            if (tile == 0)
                marks.Add(new PanelMark(x, y, kOwMap_tab2[frame >> 3 & 3], kNumberFlags, false));
            else if (tile != 100)
            {
                if (!second)
                    marks.Add(new PanelMark(x, y, tile, flags, true));
            }
            else if (second)
                marks.Add(new PanelMark(x, y, tile, flags, true));
            else
                marks.Add(new PanelMark(x, y, number, kNumberFlags, false));   // (a crystal's number and the crystal, in turn)
        }

        if (!dark && (bird_travel_x_lo[kPortal] | bird_travel_x_hi[kPortal] | bird_travel_y_lo[kPortal] | bird_travel_y_hi[kPortal]) != 0)
            marks.Add(new PanelMark(bird_travel_x_hi[kPortal] << 8 | bird_travel_x_lo[kPortal], bird_travel_y_hi[kPortal] << 8 | bird_travel_y_lo[kPortal],
                kPortalTile, kOverworldMap_Table4[frame >> 1 & 3], true));
        if (GameHost.World.MapMarks(dark) is { } ofMod)
        {
            for (int i = 0; i < ofMod.Count && i <= kFirstHostMark - 8; i++)
                if (ofMod[i][0] >= 0)
                    Add(ofMod[i][0], ofMod[i][1], ofMod[i][2], ofMod[i][3] is >= 1 and <= 7 and var n ? kCrystalNumbers[n - 1] : kOverworldMapData[kFirstHostMark - i - 8]);
            return marks;
        }
        int step = savegame_map_icons_indicator;
        if ((Get_save_ow_event_info(kCastleArea) & 0x20) != 0 || step >= 6 != dark)
            return marks;
        var all = MapMarks ?? GameMapMarks();
        for (int i = 0; step < all.Length && i < all[step].Length && i < 7; i++)
            if (all[step][i] is { Length: >= 3 } m && m[0] >= 0 && !(i < 3 && OverworldMap_CheckForPendant(i)) && !OverworldMap_CheckForCrystal(i))
                Add(m[0], m[1], m[2], kOverworldMapData[kFirstHostMark - i - 8]);
        return marks;
    }

    /// <summary>A mark's picture, 16 x 16 or 8 x 8, from the game's data: the map's own sprites, in a world's colors.</summary>
    internal static Ppu.ExtImage MarkPicture(PanelMark mark, bool dark) =>
        LoadGfx.MapSprite(mark.Tile, mark.Flags >> 1 & 7, mark.Big ? 2 : 1, (mark.Flags & 0x40) != 0, (mark.Flags & 0x80) != 0, dark);
}
