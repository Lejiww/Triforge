using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>A piece of the game's HUD, shown as one (<see cref="HudView"/>): the same order as the mods' HudPart.</summary>
public enum HudPiece { Magic, ItemBox, Rupees, Bombs, Arrows, Keys, Life, Floor }

/// <summary>Port: where the pieces of the HUD are among its tiles (32 a row, five rows, the magic meter's foot on a sixth).</summary>
public static partial class Hud
{
    /// <summary>
    /// A piece's tiles as the HUD is laid out now: the counters are wider with more digits, the hearts further right when
    /// the numbers need the room.
    /// </summary>
    internal static (int X, int Y, int W, int H) PieceTiles(HudPiece piece)
    {
        int bombs = NumberColumn(1), arrows = NumberColumn(2), keys = NumberColumn(3);
        if (HudView.Sample)
            (bombs, arrows, keys) = (12, 15, 18);
        // the silver arrows' picture stays at its place when a fourth digit moves the counters (Hud_Update_Inventory)
        if (!ExtStats.On && arrows > 15) arrows = 15;
        bool twoDigits = WideCounters && !ExtStats.On && !HudView.Sample && link_num_keys is >= 10 and not 0xff;
        return piece switch
        {
            HudPiece.Magic => (2, 0, 3, 6),
            HudPiece.ItemBox => (5, 0, 3, 4),
            HudPiece.Rupees => (8, 0, bombs - 9, 2),
            HudPiece.Bombs => (bombs, 0, 2 + (ExtStats.On ? arrows - bombs - 3 : 0), 2),
            HudPiece.Arrows => (arrows, 0, keys - 1 - arrows, 2),
            HudPiece.Keys => (keys - (twoDigits ? 1 : 0), 0, twoDigits ? 2 : 1, 2),
            HudPiece.Life => ExtStats.On ? (ExtHeartsX, 0, ExtHeartsPerRow, 3) : (20, 0, 10, 3),
            _ => (25, 3, 2, 2),   // the dungeon's floor, the big bomb's count (Hud_FloorIndicator, Hud_SuperBombIndicator)
        };
    }

    /// <summary>A piece the game shows only at times, as it is when shown (the player moves the pieces): the key's count, the first floor.</summary>
    internal static ushort SampleTile(HudPiece piece, int x, int y, ushort now) => piece switch
    {
        HudPiece.Keys when (now & 0x3ff) == 0x7f => y == 0 ? (ushort)0x2871 : (ushort)0x2490,
        HudPiece.Floor when (now & 0x3ff) == 0x7f =>
            (x, y) switch { (0, 0) => kDungFloorIndicator_Gfx0[0], (0, 1) => kDungFloorIndicator_Gfx1[0], (1, 0) => 0x250f, _ => 0x251f },
        _ => now,
    };

    /// <summary>The HUD a player starting out has, for a screen where the game shows none: its tiles, as Hud_Rebuild writes them.</summary>
    internal static ushort[] SampleTiles()
    {
        var t = new ushort[HudView.Size];
        System.Array.Fill(t, (ushort)0x207f);
        void Put(int x, int y, params ushort[] row) => row.CopyTo(t, HUDXY(x, y));
        Put(2, 0, 0x2850, 0xa856, 0x2852, 0x285b, 0x285b, 0x285c);
        Put(2, 1, 0x2854, 0x2871, 0x2858, 0x207f, 0x207f, 0x285d);
        Put(2, 2, 0x2854, 0x304e, 0x2858, 0x207f, 0x207f, 0x285d);
        Put(2, 3, 0x2854, 0x305e, 0x2859, 0xa85b, 0xa85b, 0xa85c);
        Put(2, 4, 0x2854, 0x305e, 0x6854);
        Put(2, 5, 0xa850, 0x2856, 0xe850);
        for (int y = 1; y <= 4; y++)
            t[HUDXY(3, y)] = kUpdateMagicPowerTilemap[16, y - 1];
        var bow = kHudItemBow[1];
        Put(5, 1, bow.v0, bow.v1);
        Put(5, 2, bow.v2, bow.v3);
        Put(9, 0, 0x3ca8);
        Put(12, 0, 0x2c88, 0x2c89);
        Put(15, 0, 0x20a7, 0x20a9);
        Put(18, 0, 0x2871);
        Put(8, 1, 0x2490, 0x2492, 0x2490);
        Put(12, 1, 0x2490, 0x2495);
        Put(15, 1, 0x2491, 0x2490);
        Put(18, 1, 0x2491);
        Put(22, 0, 0x288b, 0x288f, 0x24ab, 0x24ac, 0x688f, 0x688b);
        for (int x = 20; x < 30; x++)
            Put(x, 1, 0x24a0);
        return t;
    }
}
