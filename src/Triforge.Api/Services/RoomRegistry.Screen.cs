using System;

using Triforge.Modding;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

public sealed partial class RoomRegistry
{
    /// <summary>
    /// A 16 x 16 tile of the room Link is in changed at once (tile x, y from its top left, 0-31), on its lower layer:
    /// its four 8 x 8 tiles (the game's words) and what each is for Link (its tile kinds), sent to the screen.
    /// </summary>
    public void ShowTile(int x, int y, ushort[] tiles, byte[] kinds)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        ArgumentNullException.ThrowIfNull(kinds);
        if (tiles.Length < 4 || kinds.Length < 4) throw new ArgumentException("four tiles and four kinds");
        int p = (y * 2) * 64 + x * 2;
        int[] at = { p, p + 1, p + 64, p + 65 };
        int off = vram_upload_offset >> 1;
        for (int i = 0; i < 4; i++)
        {
            Set_dung_bg2(at[i], tiles[i]);
            Set_dung_bg2_attr_table(at[i], kinds[i]);
            Set_vram_upload_data(off + i * 3, Triforge.ZeldaGame.Dungeon.Dungeon_MapVramAddr((ushort)at[i]));
            Set_vram_upload_data(off + i * 3 + 1, 0x100);
            Set_vram_upload_data(off + i * 3 + 2, tiles[i]);
        }
        Set_vram_upload_data(off + 12, 0xffff);
        vram_upload_offset += 24;
    }

    /// <summary>Link taken into a room onto a tile (16 pixels, his feet), now (indoors: at once; outdoors: through the iris).</summary>
    public void Enter(RoomId room, int tileX, int tileY) => Enter((int)room, tileX, tileY);
    internal void Enter(int room, int tileX, int tileY) => RoomArrival.Enter(room, tileX, tileY);
}
