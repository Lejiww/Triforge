using System;
using System.Collections.Generic;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

public static partial class Sprite
{
    /// <summary>
    /// Port: Dungeon_LoadSprites for another part of a mod's big room (<see cref="DungBigRoom"/>): the part's list read
    /// as the game reads it (its dead sprites skipped by its own flags, key drops on the sprite before, overlords to
    /// the overlord slots), each sprite put in a slot from <paramref name="alloc"/> at its world place, sprite_N its
    /// place in the list (the bit of its death flag), its slot noted in <paramref name="slotRoom"/>; the part's top left
    /// is at world (<paramref name="originX"/>, <paramref name="originY"/>).
    /// </summary>
    internal static void BigRoom_LoadPartSprites(int room, int originX, int originY, Func<int> alloc, Dictionary<int, int> slotRoom)
    {
        var assets = Assets.GetAssetPtr(Assets.kDungeonSprites_idx);
        int off = Assets.GetAssetOffset(Assets.kDungeonSprites_idx) + RoomStore.Sprites(room);
        byte fb0 = byte_7E0FB0, fb1 = byte_7E0FB1;
        byte_7E0FB1 = (byte)(originY >> 8);   // the part's world place (as the game's for its room)
        byte_7E0FB0 = (byte)(originX >> 8);
        off++;   // sort_sprites_setting: the current part's
        int k = 0, last = -1;
        for (; assets[off] != 0xff; off += 3)
        {
            byte y = assets[off], x = assets[off + 1], type = assets[off + 2];
            if (type == 0xe4)
            {
                if (y == 0xfe || y == 0xfd)
                {
                    if (last >= 0) sprite_die_action[last] = (byte)((y == 0xfe) ? 1 : 2);
                    continue;
                }
            }
            else if (x >= 0xe0)
            {
                Dungeon_LoadSingleOverlord(assets, off);
                continue;
            }
            int n = k++;
            last = -1;
            if ((kSpriteInit_DeflBits[type] & 1) == 0 && (sprite_where_in_room[room] & (1 << n)) != 0)
                continue;
            int s = alloc();
            if (s < 0)
                break;
            sprite_state[s] = 8;
            sprite_floor[s] = (byte)(y >> 7);
            Sprite_SetY(s, ((y << 4) & 0x1ff) + (byte_7E0FB1 << 8));
            Sprite_SetX(s, ((x << 4) & 0x1ff) + (byte_7E0FB0 << 8));
            sprite_type[s] = type;
            sprite_subtype[s] = (byte)(((y & 0x60) >> 2) | (x >> 5));
            sprite_N[s] = (byte)n;
            sprite_die_action[s] = 0;
            slotRoom[s] = room;
            last = s;
        }
        byte_7E0FB0 = fb0;
        byte_7E0FB1 = fb1;
    }
}
