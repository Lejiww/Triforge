using System;
using System.Diagnostics;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.TypeHelpers;
using static Triforge.ZeldaGame.Misc;
using static Triforge.ZeldaGame.Sprite;
using static Triforge.ZeldaGame.LoadGfx;

namespace Triforge.ZeldaGame;

/// <summary>C: typedef struct AncillaOamInfo { uint8 x, y, flags; }</summary>
public struct AncillaOamInfo
{
    public byte x, y, flags;
}

/// <summary>
/// Line-for-line ports of ancilla.c functions (OamEnt* = byte address in g_ram).
/// </summary>
public static partial class Ancilla
{
    private static readonly byte[] kInitialSpinSpark_Char = {
        0x92, 0xff, 0xff, 0xff, 0x8c, 0x8c, 0x8c, 0x8c, 0xd6, 0xd6, 0xd6, 0xd6, 0x93, 0x93, 0x93, 0x93,
        0xd6, 0xd6, 0xd6, 0xd6, 0xd7, 0xff, 0xff, 0xff, 0x80, 0xff, 0xff, 0xff, 0x22, 0xff, 0xff, 0xff,  // wtf oob
    };
    private static readonly byte[] kInitialSpinSpark_Flags = {
        0x22, 0xff, 0xff, 0xff, 0x22, 0x62, 0xa2, 0xe2, 0x24, 0x64, 0xa4, 0xe4, 0x22, 0x62, 0xa2, 0xe2,
        0x22, 0x62, 0xa2, 0xe2, 0x22, 0xff, 0xff, 0xff, 0x22, 0xff, 0xff, 0xff,
        0xfc,
    };
    private static readonly sbyte[] kInitialSpinSpark_Y = {
        -4,  0, 0, 0, -8, -8, 0, 0, -8, -8, 0, 0, -8, -8, 0, 0,
        -8, -8, 0, 0, -4,  0, 0, 0, -4,  0, 0, 0,
        -4,
    };
    private static readonly short[] kInitialSpinSpark_X = {
        -4, 0,  0, 0, -8, 0, -8, 0, -8, 0, -8, 0, -8, 0, -8, 0,
        -8, 0, -8, 0, -4, 0,  0, 0, -4, 0,  0, 0,
        0x11a5
    };

    public static void SpinSpark_Draw(int k, int offs)
    {
        Point16U info;
        Ancilla_PrepOamCoord(k, out info);
        int oam = Oam.GetOamCurPtr();
        int t = (ancilla_item_to_link[k] + offs) * 4;
        Debug.Assert(t < 32);
        for (int i = 0; i < 4; i++, t++)
        {
            if (kInitialSpinSpark_Char[t] != 0xff)
            {
                Ancilla_SetOam(oam, (ushort)(info.x + kInitialSpinSpark_X[t]), (ushort)(info.y + kInitialSpinSpark_Y[t]),
                               kInitialSpinSpark_Char[t], (byte)(kInitialSpinSpark_Flags[t] & ~0x30 | (oam_priority_value >> 8)), 0);
                oam += 4;
            }
        }
    }

    public static bool SomarianBlock_CheckEmpty(int oam)
    {
        for (int i = 0; i != 4; i++)
        {
            if (g_ram[oam + i * 4 + 1] == 0xf0)
                continue;
            for (i = 0; i < 4; i++)
                if ((bytewise_extended_oam[((oam - Oam.oam_buf) >> 2) + i] & 1) == 0)
                    return false;
            break;
        }
        return true;
    }

    public static ProjectSpeedRet Bomb_ProjectSpeedTowardsPlayer(int k, ushort x, ushort y, byte vel)  // 84eb63
    {
        ushort old_x = Sprite_GetX(0), old_y = Sprite_GetY(0), old_z = sprite_z[0];
        Sprite_SetX(0, x);
        Sprite_SetY(0, y);
        if (!GameCode.Has(CodeDifference.BombRecoilKeepsAltitude))
            sprite_z[0] = 0;
        ProjectSpeedRet pt = Sprite_ProjectSpeedTowardsLink(0, vel);
        sprite_z[0] = (byte)old_z;
        Sprite_SetX(0, old_x);
        Sprite_SetY(0, old_y);
        return pt;
    }

    public static void Boomerang_CheatWhenNoOnesLooking(int k, ref ProjectSpeedRet pt)  // 86809f
    {
        ushort x = (ushort)(link_x_coord - Ancilla_GetX(k) + 0xf0);
        ushort y = (ushort)(link_y_coord - Ancilla_GetY(k) + 0xf0);
        if (x >= 0x1e0)
        {
            pt.x = Sign16(x - 0x1e0) ? (byte)0x90 : (byte)0x70;
        }
        else if (y >= 0x1e0)
        {
            pt.y = Sign16(y - 0x1e0) ? (byte)0x90 : (byte)0x70;
        }
    }

    public static void Medallion_CheckSpriteDamage(int k)  // 86ec5c
    {
        tmp_counter = ancilla_type[k];
        for (int j = ExtSpriteSlots.Last; j >= 0; j--)   // port: the mods' sprites in the extra slots too (15 with none)
        {
            if (sprite_state[j] >= 9 && (sprite_ignore_projectile[j] | sprite_pause[j]) == 0)
            {
                Ancilla_CheckDamageToSprite_aggressive(j, tmp_counter);
            }
        }
    }

    public static void Ancilla_CheckDamageToSprite(int k, byte type)  // 86ecb7
    {
        if (!Sign8(sprite_hit_timer[k]))
            Ancilla_CheckDamageToSprite_aggressive(k, type);
    }

    private static readonly byte[] kAncilla_Damage = {
        6, 1, 11, 0, 0, 0, 0, 8,  0,  6, 0, 12,  1, 0, 0,  0,
        0, 1,  0, 0, 0, 0, 0, 0, 14, 13, 0,  0, 15, 0, 0,  7,
        1, 1,  1, 1, 1, 1, 1, 1,  1,  1, 1,  1,  1, 1, 1, 11,
        0, 1,  1, 1, 1, 1, 1, 1,  1,
    };

    public static void Ancilla_CheckDamageToSprite_aggressive(int k, byte type)  // 86ecbd
    {
        byte dmg = kAncilla_Damage[type];
        if (dmg == 6 && link_item_bow >= 3 && (!GameHost.Items.SilverArrowsOnlyOnGanon || sprite_type[k] is 0xd6 or 0xd7))   // port: Game.ItemFunctions
        {
            if (sprite_type[k] == 0xd7)
                sprite_delay_aux4[k] = 32;
            dmg = 9;
        }
        Ancilla_CheckDamageToSprite_preset(k, dmg);
    }

    public static ProjectSpeedRet Ancilla_ProjectReflexiveSpeedOntoSprite(int k, ushort x, ushort y, byte vel)  // 88824d
    {
        ushort old_x = link_x_coord, old_y = link_y_coord;
        link_x_coord = x;
        link_y_coord = y;
        ProjectSpeedRet pt = Sprite_ProjectSpeedTowardsLink(k, vel);
        link_x_coord = old_x;
        link_y_coord = old_y;
        return pt;
    }

    public static void Bomb_CheckSpriteDamage(int k)  // 888287
    {
        for (int j = ExtSpriteSlots.Last; j >= 0; j--)   // port: the mods' sprites in the extra slots too (15 with none)
        {
            if (((j ^ frame_counter) & 3 | sprite_hit_timer[j] | sprite_ignore_projectile[j]) != 0)
                continue;
            if (sprite_floor[j] != ancilla_floor[k] || sprite_state[j] < 9)
                continue;
            SpriteHitBox hb = default;
            int ax = Ancilla_GetX(k) - 24;
            int ay = Ancilla_GetY(k) - 24 - ancilla_z[k];
            hb.r0_xlo = (byte)ax;
            hb.r8_xhi = (byte)(ax >> 8);
            hb.r1_ylo = (byte)ay;
            hb.r9_yhi = (byte)(ay >> 8);
            hb.r2 = 48;
            hb.r3 = 48;
            Sprite_SetupHitBox(j, ref hb);
            if (!CheckIfHitBoxesOverlap(ref hb))
                continue;
            if (sprite_type[j] == 0x92 && sprite_C[j] >= 3)
                continue;
            Ancilla_CheckDamageToSprite(j, ancilla_type[k]);
            ProjectSpeedRet pt = Ancilla_ProjectReflexiveSpeedOntoSprite(j, Ancilla_GetX(k), Ancilla_GetY(k), 64);
            sprite_x_recoil[j] = (byte)-pt.x;
            sprite_y_recoil[j] = (byte)-pt.y;
        }
    }

    private static readonly byte[] kIceShotSparkle_X = { 2, 7, 6, 1, 1, 7, 7, 1, 0, 7, 8, 1, 4, 9, 4, 0xff };
    private static readonly byte[] kIceShotSparkle_Y = { 2, 3, 8, 7, 1, 1, 7, 7, 1, 0, 7, 8, 0xff, 4, 9, 4 };
    private static readonly byte[] kIceShotSparkle_Char = { 0x83, 0x83, 0x83, 0x83, 0xb6, 0x80, 0xb6, 0x80, 0xb7, 0xb6, 0xb7, 0xb6, 0xb7, 0xb6, 0xb7, 0xb6 };

    public static void Ancilla13_IceRodSparkle(int k)  // 888435
    {
        if (ancilla_timer[k] == 0)
            ancilla_type[k] = 0;
        if (submodule_index == 0)
        {
            Ancilla_MoveX(k);
            Ancilla_MoveY(k);
        }
        AncillaOamInfo info = default;
        if (Ancilla_ReturnIfOutsideBounds(k, ref info))
            return;

        int j;
        for (j = 4; j >= 0 && ancilla_type[j] != 0xb; j--) { }
        if (j >= 0 && ancilla_objprio[j] != 0)
            info.flags = 0x30;

        if (sort_sprites_setting != 0)
        {
            if (ancilla_floor[k] != 0)
                Sprite.Oam_AllocateFromRegionE(0x10);
            else
                Sprite.Oam_AllocateFromRegionD(0x10);
        }
        else
        {
            Sprite.Oam_AllocateFromRegionA(0x10);
        }

        int oam = Oam.GetOamCurPtr();
        j = ancilla_timer[k] & 0x1c;
        for (int i = 3; i >= 0; i--, oam += 4)
            Oam.SetOamPlain(oam, (byte)(info.x + kIceShotSparkle_X[i + j]), (byte)(info.y + kIceShotSparkle_Y[i + j]), kIceShotSparkle_Char[i + j], (byte)(info.flags | 4), 0);
    }

    private static readonly byte[] kSomarianBlast_Mask = { 7, 3, 1, 0, 0, 0 };

    public static void Ancilla01_SomariaBullet(int k)  // 88851b
    {
        if (submodule_index == 0)
        {
            if ((frame_counter & kSomarianBlast_Mask[ancilla_step[k]]) == 0)
            {
                Ancilla_MoveX(k);
                Ancilla_MoveY(k);
            }
            if (ancilla_timer[k] == 0)
            {
                ancilla_timer[k] = 3;
                byte a = (byte)(ancilla_step[k] + 1);
                if (a >= 6)
                    a = 4;
                ancilla_step[k] = a;
            }
            if (Ancilla_CheckSpriteCollision(k) >= 0 || Ancilla_CheckTileCollision_staggered(k) != 0)
            {
                ancilla_type[k] = 4;
                ancilla_timer[k] = 7;
                ancilla_numspr[k] = 16;
            }
        }
        SomarianBlast_Draw(k);
    }

    public static bool Ancilla_ReturnIfOutsideBounds(int k, ref AncillaOamInfo info)  // 88862a
    {
        info.flags = kAncilla_FloorFlags[ancilla_floor[k]];
        if ((info.x = (byte)(ancilla_x_lo[k] - BG2HOFS_copy2)) >= 0xf4 ||
            (info.y = (byte)(ancilla_y_lo[k] - BG2VOFS_copy2)) >= 0xf0)
        {
            ancilla_type[k] = 0;
            return true;
        }
        return false;
    }

    private static readonly byte[] kSomarianBlast_Flags = { 2, 6 };
    private static readonly sbyte[] kSomarianBlast_Draw_X0 = {
        0, 0, 0, 0, 4, 4, 0, 0, 0, 0, 4, 4, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0,
    };
    private static readonly sbyte[] kSomarianBlast_Draw_X1 = {
        8, 8, 8, 8, 4, 4, 8, 8, 8, 8, 4, 4, 0, 0, 0, 0,
        8, 8, 0, 0, 0, 0, 8, 8,
    };
    private static readonly byte[] kSomarianBlast_Draw_Y0 = {
        0x80, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        4, 4, 0, 0, 0, 0, 4, 4,
    };
    private static readonly byte[] kSomarianBlast_Draw_Y1 = {
        0, 0,    0, 0, 8, 8, 0x80, 0, 0, 0, 8, 8, 0x80, 8, 8, 8,
        4, 4, 0x80, 8, 8, 8,    4, 4,
    };
    private static readonly byte[] kSomarianBlast_Draw_Flags0 = {
        0xc0, 0xc0, 0xc0, 0xc0, 0x80, 0xc0, 0x40, 0x40, 0x40, 0x40, 0, 0x40, 0x40, 0x40, 0x40, 0x40,
        0x40, 0xc0,    0,    0,    0,    0,    0, 0x80,
    };
    private static readonly byte[] kSomarianBlast_Draw_Flags1 = {
        0x80, 0x80, 0x80, 0x80, 0x80, 0xc0, 0,    0, 0, 0, 0, 0x40, 0xc0, 0xc0, 0xc0, 0xc0,
        0x40, 0xc0, 0x80, 0x80, 0x80, 0x80, 0, 0x80,
    };
    private static readonly byte[] kSomarianBlast_Draw_Char0 = {
        0x50, 0x50, 0x44, 0x44, 0x52, 0x52, 0x50, 0x50, 0x44, 0x44, 0x51, 0x51, 0x43, 0x43, 0x42, 0x42,
        0x41, 0x41, 0x43, 0x43, 0x42, 0x42, 0x40, 0x40,
    };
    private static readonly byte[] kSomarianBlast_Draw_Char1 = {
        0x50, 0x50, 0x44, 0x44, 0x51, 0x51, 0x50, 0x50, 0x44, 0x44, 0x52, 0x52, 0x43, 0x43, 0x42, 0x42,
        0x40, 0x40, 0x43, 0x43, 0x42, 0x42, 0x41, 0x41,
    };

    public static void SomarianBlast_Draw(int k)  // 888650
    {
        AncillaOamInfo info = default;
        if (Ancilla_ReturnIfOutsideBounds(k, ref info))
            return;
        info.flags |= kSomarianBlast_Flags[ancilla_item_to_link[k]];
        if (ancilla_objprio[k] != 0)
            info.flags |= 0x30;
        int oam = Oam.GetOamCurPtr();
        int j = ancilla_dir[k] * 6 + ancilla_step[k];
        Oam.SetOamPlain(oam + 0, (byte)(info.x + kSomarianBlast_Draw_X0[j]), Sign8(kSomarianBlast_Draw_Y0[j]) ? (byte)0xf0 : (byte)(info.y + kSomarianBlast_Draw_Y0[j]),
                    (byte)(0x82 + kSomarianBlast_Draw_Char0[j]), (byte)(info.flags | kSomarianBlast_Draw_Flags0[j]), 0);
        Oam.SetOamPlain(oam + 4, (byte)(info.x + kSomarianBlast_Draw_X1[j]), Sign8(kSomarianBlast_Draw_Y1[j]) ? (byte)0xf0 : (byte)(info.y + kSomarianBlast_Draw_Y1[j]),
                    (byte)(0x82 + kSomarianBlast_Draw_Char1[j]), (byte)(info.flags | kSomarianBlast_Draw_Flags1[j]), 0);
    }

    private static readonly byte[] kFireShot_Draw_Char = { 0xa2, 0xa0, 0x8e };

    public static void Ancilla02_FireRodShot(int k)  // 8886d2
    {
        if (ancilla_step[k] == 0)
        {
            if (submodule_index == 0)
            {
                ancilla_L[k] = 0;
                Ancilla_MoveX(k);
                Ancilla_MoveY(k);
                byte coll = (byte)(Ancilla_CheckSpriteCollision(k) >= 0 ? 1 : 0);
                if (coll == 0)
                {
                    ancilla_dir[k] |= 8;
                    coll = Ancilla_CheckTileCollision(k);
                    ancilla_L[k] = ancilla_tile_attr[k];
                    if (coll == 0)
                    {
                        ancilla_dir[k] |= 12;
                        byte bak = ancilla_U[k];
                        coll = Ancilla_CheckTileCollision(k);
                        ancilla_U[k] = bak;
                    }
                }
                if (coll != 0)
                {
                    ancilla_step[k]++;
                    ancilla_timer[k] = 31;
                    ancilla_numspr[k] = 8;
                    Ancilla_Sfx2_Pan(k, 0x2a);
                }
                ancilla_item_to_link[k]++;
                ancilla_dir[k] &= unchecked((byte)~0xC);
                if (((byte_7E0333 = ancilla_L[k]) & 0xf0) == 0xc0 || ((byte_7E0333 = ancilla_tile_attr[k]) & 0xf0) == 0xc0)
                {
                    // port: a mod's big room: the torch's own part becomes the current room
                    if (DungBigRoom.FocusOnAttr(Ancilla_GetX(k), Ancilla_GetY(k), byte_7E0333, ancilla_floor[k] != 0 ? 0x1000 : 0))
                    {
                        ObjectSlots.AimAtTorch(Ancilla_GetX(k), Ancilla_GetY(k), byte_7E0333, ancilla_floor[k] != 0 ? 0x1000 : 0);
                        Misc.Dungeon_LightTorch();
                    }
                    else
                        byte_7E0333 = 0;
                }
            }
            FireShot_Draw(k);
        }
        else
        {
            AncillaOamInfo info = default;
            Ancilla_CheckBasicSpriteCollision(k);
            if (Ancilla_ReturnIfOutsideBounds(k, ref info))
                return;
            int oam = Oam.GetOamCurPtr();
            if (ancilla_timer[k] == 0)
            {
                byte old_type = ancilla_type[k];
                ancilla_type[k] = 0;
                if (old_type != 0x2f && (byte)overworld_screen_index == 64 && ancilla_tile_attr[k] == 0x43)
                    FireRodShot_BecomeSkullWoodsFire(k);
                return;
            }
            int j = ancilla_timer[k] >> 3;
            if (j != 0)
            {
                Oam.SetOamPlain(oam, info.x, info.y, kFireShot_Draw_Char[j - 1], (byte)(info.flags | 2), 2);
            }
            else
            {
                Oam.SetOamPlain(oam + 0, (byte)(info.x + 0), (byte)(info.y - 3), 0xa4, (byte)(info.flags | 2), 0);
                Oam.SetOamPlain(oam + 4, (byte)(info.x + 8), (byte)(info.y - 3), 0xa5, (byte)(info.flags | 2), 0);
            }
        }
    }

    private static readonly byte[] kFireShot_Draw_X2 = { 7, 0, 8, 0, 8, 4, 0, 0, 2, 8, 0, 0, 1, 4, 9, 0 };
    private static readonly byte[] kFireShot_Draw_Y2 = { 1, 4, 9, 0, 7, 0, 8, 0, 8, 4, 0, 0, 2, 8, 0, 0 };
    private static readonly byte[] kFireShot_Draw_Char2 = { 0x8d, 0x9d, 0x9c };

    public static void FireShot_Draw(int k)  // 88877c
    {
        AncillaOamInfo info = default;
        if (Ancilla_ReturnIfOutsideBounds(k, ref info))
            return;
        if (ancilla_objprio[k] != 0)
            info.flags |= 0x30;

        int oam = Oam.GetOamCurPtr();
        int j = ancilla_item_to_link[k] & 0xc;
        for (int i = 2; i >= 0; i--, oam += 4)
            Oam.SetOamPlain(oam, (byte)(info.x + kFireShot_Draw_X2[j + i]), (byte)(info.y + kFireShot_Draw_Y2[j + i]), kFireShot_Draw_Char2[i], (byte)(info.flags | 2), 0);
    }

    public static byte Ancilla_CheckTileCollision_staggered(int k)  // 88897b
    {
        if (((frame_counter ^ k) & 1) != 0)
            return Ancilla_CheckTileCollision(k);
        return 0;
    }

    public static byte Ancilla_CheckTileCollision(int k)  // 888981
    {
        if (player_is_indoors == 0 && ancilla_objprio[k] != 0)
        {
            ancilla_tile_attr[k] = 0;
            return 0;
        }
        if (dung_hdr_collision == 0)
            return (byte)(Ancilla_CheckTileCollisionOneFloor(k) ? 1 : 0);
        ushort x = 0, y = 0;
        if (dung_hdr_collision < 3)
        {
            x = (ushort)(BG1HOFS_copy2 - BG2HOFS_copy2);
            y = (ushort)(BG1VOFS_copy2 - BG2VOFS_copy2);
        }
        ushort oldx = Ancilla_GetX(k), oldy = Ancilla_GetY(k);
        Ancilla_SetX(k, (ushort)(oldx + x));
        Ancilla_SetY(k, (ushort)(oldy + y));
        ancilla_floor[k] = 1;
        byte b = (byte)(Ancilla_CheckTileCollisionOneFloor(k) ? 1 : 0);
        ancilla_floor[k] = 0;
        Ancilla_SetX(k, oldx);
        Ancilla_SetY(k, oldy);
        return (byte)((b << 1) | (Ancilla_CheckTileCollisionOneFloor(k) ? 1 : 0));
    }

    private static readonly sbyte[] kAncilla_CheckTileColl0_X = {
        8, 8, 0, 16, 4, 4, 0, 16, 4, 4, 4, 12, 12, 12, 4, 12, 0, 0, 0, 0,
    };
    private static readonly sbyte[] kAncilla_CheckTileColl0_Y = {
        0, 16, 5, 5, 0, 16, 4, 4, 4, 12, 5, 5, 4, 12, 12, 12, 0, 0, 0, 0,
    };

    public static bool Ancilla_CheckTileCollisionOneFloor(int k)  // 888a03
    {
        ushort x = (ushort)(Ancilla_GetX(k) + kAncilla_CheckTileColl0_X[ancilla_dir[k]]);
        ushort y = (ushort)(Ancilla_GetY(k) + kAncilla_CheckTileColl0_Y[ancilla_dir[k]]);
        return Ancilla_CheckTileCollision_targeted(k, x, y);
    }

    public static bool Ancilla_CheckTileCollision_targeted(int k, ushort x, ushort y)  // 888a26
    {
        if ((ushort)(y - BG2VOFS_copy2) >= 224 || (ushort)(x - BG2HOFS_copy2) >= 256)
            return false;
        byte tile_attr;
        if (player_is_indoors == 0)
        {
            x >>= 3;
            tile_attr = TileDetect.Overworld_GetTileAttributeAtLocation(x, y);
        }
        else
        {
            tile_attr = GetTileAttribute(ancilla_floor[k], ref x, y);
        }

        ancilla_tile_attr[k] = tile_attr;
        if (tile_attr == 3 && ancilla_floor2[k] != 0)
            return false;

        byte t = kAncilla_TileColl0_Attrs[tile_attr];

        if (ancilla_type[k] == 2 && (tile_attr & 0xf0) == 0xc0)
            t = 0;

        if (ancilla_objprio[k] == 0)
        {
            if (t == 0)
                return false;
            if (t == 1)
                goto return_true_set_alert;
            if (t == 2)
                return Sprite.Entity_CheckSlopedTileCollision(x, y);
            if (t == 3)
            {
                if (ancilla_floor2[k] != 0)
                    goto return_true_set_alert;
                return false;
            }
        }
        if (Sign8(--ancilla_U[k]))
        {
            ancilla_U[k] = 0;
            if (t == 4)
            {
                ancilla_U[k] = 6;
                ancilla_objprio[k] ^= 1;
            }
        }
        return false;

    return_true_set_alert:
        sprite_alert_flag = 3;
        return true;
    }

    public static bool Ancilla_CheckTileCollision_Class2(int k)  // 888bcf
    {
        if (dung_hdr_collision == 0)
            return Ancilla_CheckTileCollision_Class2_Inner(k);
        ushort x = 0, y = 0;
        if (dung_hdr_collision < 3)
        {
            x = (ushort)(BG1HOFS_copy2 - BG2HOFS_copy2);
            y = (ushort)(BG1VOFS_copy2 - BG2VOFS_copy2);
        }
        ushort oldx = Ancilla_GetX(k), oldy = Ancilla_GetY(k);
        Ancilla_SetX(k, (ushort)(oldx + x));
        Ancilla_SetY(k, (ushort)(oldy + y));
        ancilla_floor[k] = 1;
        bool b = Ancilla_CheckTileCollision_Class2_Inner(k);
        ancilla_floor[k] = 0;
        Ancilla_SetX(k, oldx);
        Ancilla_SetY(k, oldy);
        return (b | Ancilla_CheckTileCollision_Class2_Inner(k));
    }

    private static readonly sbyte[] kAncilla_CheckTileColl_Y = { -8, 8, 0, 0 };
    private static readonly sbyte[] kAncilla_CheckTileColl_X = { 0, 0, -8, 8 };

    public static bool Ancilla_CheckTileCollision_Class2_Inner(int k)  // 888c43
    {
        ushort x = (ushort)(Ancilla_GetX(k) + kAncilla_CheckTileColl_X[ancilla_dir[k]]);
        ushort y = (ushort)(Ancilla_GetY(k) + kAncilla_CheckTileColl_Y[ancilla_dir[k]]);

        if ((ushort)(y - BG2VOFS_copy2) >= 224 || (ushort)(x - BG2HOFS_copy2) >= 256)
            return false;
        byte tile_attr;
        if (player_is_indoors == 0)
        {
            x >>= 3;
            tile_attr = TileDetect.Overworld_GetTileAttributeAtLocation(x, y);
        }
        else
        {
            tile_attr = GetTileAttribute(ancilla_floor[k], ref x, y);
        }

        ancilla_tile_attr[k] = tile_attr;
        if (tile_attr == 3 && ancilla_floor2[k] != 0)
            return false;

        byte t = (byte)kAncilla_TileColl_Attrs[tile_attr];
        if (t == 0)
            return false;
        if (t == 2)
            return Sprite.Entity_CheckSlopedTileCollision(x, y);
        if (t == 4)
        {
            if (ancilla_floor2[k] != 0)
                return true;
            ancilla_objprio[k] = 1;
            return false;
        }
        if (t == 3)
            return ancilla_floor2[k] != 0;
        return true;
    }

    private static readonly sbyte[] kBeamHit_X = { -12, 20, -12, 20, -8, 16, -8, 16, -4, 12, -4, 12, 0, 8, 0, 8 };
    private static readonly sbyte[] kBeamHit_Y = { -12, -12, 20, 20, -8, -8, 16, 16, -4, -4, 12, 12, 0, 0, 8, 8 };
    private static readonly byte[] kBeamHit_Char = { 0x53, 0x53, 0x53, 0x53, 0x53, 0x53, 0x53, 0x53, 0x53, 0x53, 0x53, 0x53, 0x54, 0x54, 0x54, 0x54 };
    private static readonly byte[] kBeamHit_Flags = { 0x40, 0, 0xc0, 0x80, 0x40, 0, 0xc0, 0x80, 0x40, 0, 0xc0, 0x80, 0, 0x40, 0x80, 0xc0 };

    public static void Ancilla04_BeamHit(int k)  // 888d19
    {
        AncillaOamInfo info = default;
        if (Ancilla_ReturnIfOutsideBounds(k, ref info))
            return;
        if (ancilla_timer[k] == 0)
        {
            ancilla_type[k] = 0;
            return;
        }
        int oam = Oam.GetOamCurPtr();
        int j = ancilla_timer[k] >> 1;
        ushort ancilla_x = Ancilla_GetX(k);
        ushort ancilla_y = Ancilla_GetY(k);
        byte r7 = (byte)(ancilla_x - BG2HOFS_copy2);
        byte r6 = (byte)(ancilla_y - BG2VOFS_copy2);
        for (int i = 3; i >= 0; i--, oam += 4)
        {
            int m = j * 4 + i;
            byte x = (byte)(info.x + kBeamHit_X[m]);
            byte y = (byte)(info.y + kBeamHit_Y[m]);
            ushort x_adj = (ushort)(ancilla_x + (sbyte)(x - r7) - BG2HOFS_copy2);
            ushort y_adj = (ushort)(ancilla_y + (sbyte)(y - r6) - BG2VOFS_copy2 + 0x10);
            Oam.SetOamPlain(oam, x, (y_adj >= 0x100) ? (byte)0xf0 : y,
                        (byte)(kBeamHit_Char[m] + 0x82), (byte)(kBeamHit_Flags[m] | 2 | info.flags), (x_adj >= 0x100) ? (byte)1 : (byte)0);
        }
    }

    public static int Ancilla_CheckSpriteCollision(int k)  // 888d68
    {
        for (int j = 15; j >= 0; j--)
        {
            if (ancilla_type[k] == 9 || ancilla_type[k] == 0x1f || ((j ^ frame_counter) & 3 | sprite_pause[j]) == 0)
            {
                if ((sprite_state[j] >= 9 && ((sprite_defl_bits[j] & 2) != 0 || ancilla_objprio[k] == 0)) && ancilla_floor[k] == sprite_floor[j])
                {
                    if (Ancilla_CheckSpriteCollision_Single(k, j))
                        return j;
                }
            }
        }
        // Port: the mods' sprites in the extra slots can be hit too (none in the original game).
        for (int j = ExtSpriteSlots.First; j < ExtSpriteSlots.First + ExtSpriteSlots.Count; j++)
        {
            if (ancilla_type[k] == 9 || ancilla_type[k] == 0x1f || ((j ^ frame_counter) & 3 | sprite_pause[j]) == 0)
            {
                if ((sprite_state[j] >= 9 && ((sprite_defl_bits[j] & 2) != 0 || ancilla_objprio[k] == 0)) && ancilla_floor[k] == sprite_floor[j])
                {
                    if (Ancilla_CheckSpriteCollision_Single(k, j))
                        return j;
                }
            }
        }
        return -1;
    }

    private static readonly byte[] kAncilla_CheckSpriteColl_Dir = { 2, 3, 0, 1 };
    private static readonly sbyte[] kAncilla_CheckSpriteColl_RecoilX = { 0, 0, -64, 64 };
    private static readonly sbyte[] kAncilla_CheckSpriteColl_RecoilY = { -64, 64, 0, 0 };

    public static bool Ancilla_CheckSpriteCollision_Single(int k, int j)  // 888dae
    {
        int i;
        SpriteHitBox hb = default;
        Ancilla_SetupHitBox(k, ref hb);

        Sprite_SetupHitBox(j, ref hb);
        if (!CheckIfHitBoxesOverlap(ref hb))
            return false;

        bool return_value = true;
        if ((sprite_flags[j] & 8) != 0 && ancilla_type[k] == 9)
        {
            if (sprite_type[j] != 0x1b)
            {
                Sprite_CreateDeflectedArrow(k);
                return false;
            }
            if (link_item_bow < 3)
            {
                Sprite_CreateDeflectedArrow(k);
            }
            else
            {
                return_value = false;
            }
        }

        if ((sprite_defl_bits[j] & 0x10) != 0)
        {
            ancilla_dir[k] &= 3;
            if (ancilla_dir[k] == kAncilla_CheckSpriteColl_Dir[ancilla_dir[k]])
                goto return_true_set_alert;
        }

        if (ancilla_type[k] == 5 || ancilla_type[k] == 0x1f)
        {
            if (ancilla_type[k] == 0x1f && sprite_type[j] == 0x8d)
                goto skip;
            if (sprite_hit_timer[j] != 0)
                goto return_true_set_alert;
            if ((sprite_defl_bits[j] & 2) != 0)
                goto skip;
        }
        goto after_skip;
    skip:
        sprite_B[j] = (byte)(k + 1);
        sprite_unk2[j] = ancilla_type[k];
        goto return_true_set_alert;
    after_skip:

        if (sprite_ignore_projectile[j] == 0)
        {
            if (sprite_type[j] == 0x92 && sprite_C[j] < 3)
                goto return_true_set_alert;
            i = ancilla_dir[k] & 3;
            sprite_x_recoil[j] = (byte)kAncilla_CheckSpriteColl_RecoilX[i];
            sprite_y_recoil[j] = (byte)kAncilla_CheckSpriteColl_RecoilY[i];
            byte_7E0FB6 = (byte)k;
            Ancilla_CheckDamageToSprite(j, ancilla_type[k]);
            goto return_true_set_alert;
        }
        return false;
    return_true_set_alert:
        sprite_unk2[j] = ancilla_type[k];
        sprite_alert_flag = 3;
        return return_value;
    }

    private static readonly sbyte[] kAncilla_HitBox_X = { 4, 4, 4, 4, 3, 3, 2, 11, -16, -16, -1, -8 };
    private static readonly sbyte[] kAncilla_HitBox_Y = { 4, 4, 4, 4, 2, 11, 3, 3, -1, -8, -16, -16 };
    private static readonly byte[] kAncilla_HitBox_W = { 8, 8, 8, 8, 1, 1, 1, 1, 32, 32, 8, 8 };
    private static readonly byte[] kAncilla_HitBox_H = { 8, 8, 8, 8, 1, 1, 1, 1, 8, 8, 32, 32 };

    public static void Ancilla_SetupHitBox(int k, ref SpriteHitBox hb)  // 888ead
    {
        int j = ancilla_dir[k];
        if (ancilla_type[k] == 0xc)
            j |= 8;
        int x = Ancilla_GetX(k) + kAncilla_HitBox_X[j];
        hb.r0_xlo = (byte)x;
        hb.r8_xhi = (byte)(x >> 8);
        int y = Ancilla_GetY(k) + kAncilla_HitBox_Y[j];
        hb.r1_ylo = (byte)y;
        hb.r9_yhi = (byte)(y >> 8);
        hb.r2 = kAncilla_HitBox_W[j];
        hb.r3 = kAncilla_HitBox_H[j];
    }

    public static void FireRodShot_BecomeSkullWoodsFire(int k)  // 899c4f
    {
        if (player_is_indoors != 0 || ((byte)overworld_screen_index & 0x40) == 0)
            return;

        ancilla_type[0] = 0x34;
        ancilla_type[1] = 0;
        ancilla_type[2] = 0;
        ancilla_type[3] = 0;
        ancilla_type[4] = 0;
        ancilla_type[5] = 0;
        flag_for_boomerang_in_place = 0;
        ancilla_numspr[0] = kAncilla_Pflags[0x34];
        skullwoodsfire_var0[0] = 253;
        skullwoodsfire_var0[1] = 254;
        skullwoodsfire_var0[2] = 255;
        skullwoodsfire_var0[3] = 0;
        skullwoodsfire_var4 = 0;
        skullwoodsfire_var5[0] = 5;
        skullwoodsfire_var5[1] = 5;
        skullwoodsfire_var5[2] = 5;
        skullwoodsfire_var5[3] = 5;
        ancilla_aux_timer[0] = 5;
        skullwoodsfire_var9 = 0x100;
        skullwoodsfire_var10 = 0x100;
        skullwoodsfire_var11 = 0x98;
        skullwoodsfire_var12 = 0x98;

        trigger_special_entrance = 2;
        subsubmodule_index = 0;
        g_ram[0xc8] = 0;  // BYTE(R16)
        ancilla_floor[0] = link_is_on_lower_level;
        ancilla_floor2[0] = link_is_on_lower_level_mirror;
        ancilla_item_to_link[0] = 0;
        ancilla_step[0] = 0;
    }

    public static void Sprite_CreateDeflectedArrow(int k)  // 9d8040
    {
        ancilla_type[k] = 0;
        SpriteSpawnInfo info;
        int j = Sprite_SpawnDynamically(k, 0x1b, out info);
        if (j >= 0)
        {
            sprite_x_lo[j] = ancilla_x_lo[k];
            sprite_x_hi[j] = ancilla_x_hi[k];
            sprite_y_lo[j] = ancilla_y_lo[k];
            sprite_y_hi[j] = ancilla_y_hi[k];
            sprite_state[j] = 6;
            sprite_delay_main[j] = 31;
            sprite_x_vel[j] = ancilla_x_vel[k];
            sprite_y_vel[j] = ancilla_y_vel[k];
            sprite_floor[j] = link_is_on_lower_level;
            Sprite_PlaceWeaponTink(j);
        }
    }

    private static readonly byte[] kRepulseSpark_Flags = { 0x22, 0x12, 0x22, 0x22 };
    private static readonly byte[] kRepulseSpark_Char = { 0x93, 0x82, 0x81 };

    public static void Ancilla_WeaponTink()  // 888f89
    {
        if (repulsespark_timer == 0)
            return;
        sprite_alert_flag = 2;
        if (Sign8(--repulsespark_anim_delay))
        {
            repulsespark_timer--;
            repulsespark_anim_delay = 1;
        }

        if (sort_sprites_setting != 0)
        {
            if (repulsespark_floor_status != 0)
                Sprite.Oam_AllocateFromRegionF(0x10);
            else
                Sprite.Oam_AllocateFromRegionD(0x10);
        }
        else
        {
            Sprite.Oam_AllocateFromRegionA(0x10);
        }

        byte x = (byte)(repulsespark_x_lo - BG2HOFS_copy2);
        byte y = (byte)(repulsespark_y_lo - BG2VOFS_copy2);

        if (x >= 0xf8 || y >= 0xf0)
        {
            repulsespark_timer = 0;
            return;
        }

        int oam = Oam.GetOamCurPtr();
        byte flags = kRepulseSpark_Flags[repulsespark_floor_status];
        if (repulsespark_timer >= 3)
        {
            Oam.SetOamPlain(oam, x, y, (repulsespark_timer < 9) ? (byte)0x92 : (byte)0x80, flags, 0);
            return;
        }
        byte c = kRepulseSpark_Char[repulsespark_timer];
        Oam.SetOamPlain(oam + 0, (byte)(x - 4), (byte)(y - 4), c, (byte)(flags | 0x00), 0);
        Oam.SetOamPlain(oam + 4, (byte)(x + 4), (byte)(y - 4), c, (byte)(flags | 0x40), 0);
        Oam.SetOamPlain(oam + 8, (byte)(x - 4), (byte)(y + 4), c, (byte)(flags | 0x80), 0);
        Oam.SetOamPlain(oam + 12, (byte)(x + 4), (byte)(y + 4), c, (byte)(flags | 0xc0), 0);
    }

    private static readonly sbyte[] kBoomerang_X0 = { 0, 0, -8, 8, 8, 8, -8, -8 };
    private static readonly sbyte[] kBoomerang_Y0 = { -16, 6, 0, 0, -8, 8, -8, 8 };

    // C: WORD(ancilla_A[k]) - 16-bit little-endian access at &ancilla_A[k]
    private static ushort WORD_ancilla_A(int k) => (ushort)(g_ram[ancilla_A_offset + k] | g_ram[ancilla_A_offset + k + 1] << 8);
    private static void WORD_ancilla_A(int k, ushort v) { g_ram[ancilla_A_offset + k] = (byte)v; g_ram[ancilla_A_offset + k + 1] = (byte)(v >> 8); }

    public static void Ancilla05_Boomerang(int k)  // 8890fc
    {
        int hit_spr;

        for (int j = 4; j >= 0; j--)
        {
            if (ancilla_type[j] == 0x22)
                goto exit_and_draw;
        }
        if (submodule_index != 0)
            goto exit_and_draw;

        if ((frame_counter & 7) == 0)
            Ancilla_Sfx2_Pan(k, 0x9);

        if (ancilla_aux_timer[k] == 0)
        {
            if (button_b_frames < 9 && player_handler_timer == 0)
            {
                if (link_is_bunny_mirror != 0 || link_auxiliary_state != 0 || link_item_in_hand == 0 && (enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0)
                {
                    Boomerang_Terminate(k);
                    return;
                }
                goto exit_and_draw;
            }
            int j = ancilla_arr23[k] >> 1;
            Ancilla_SetXY(k, link_x_coord + kBoomerang_X0[j], link_y_coord + 8 + kBoomerang_Y0[j]);
            ancilla_aux_timer[k]++;
        }
        // endif_2
        if (ancilla_G[k] != 0 && (frame_counter & 1) == 0)
            AncillaAdd_SwordChargeSparkle(k);

        if (ancilla_item_to_link[k] != 0)
        {
            if (ancilla_K[k] != 0)
                ancilla_K[k]++;
            WORD_ancilla_A(k, link_y_coord);
            link_y_coord += 8;
            ProjectSpeedRet pt = Ancilla_ProjectSpeedTowardsPlayer(k, ancilla_H[k]);
            Boomerang_CheatWhenNoOnesLooking(k, ref pt);
            ancilla_x_vel[k] = pt.x;
            ancilla_y_vel[k] = pt.y;
            link_y_coord = WORD_ancilla_A(k);
        }

        if (ancilla_y_vel[k] != 0)
            ancilla_y_vel[k] += ancilla_K[k];
        Ancilla_MoveY(k);

        if (ancilla_x_vel[k] != 0)
            ancilla_x_vel[k] += ancilla_K[k];
        Ancilla_MoveX(k);
        hit_spr = Ancilla_CheckSpriteCollision(k);

        if (ancilla_item_to_link[k] == 0)
        {
            if (hit_spr >= 0)
            {
                ancilla_item_to_link[k] ^= 1;
            }
            else if (Ancilla_CheckTileCollision(k) != 0)
            {
                AncillaAdd_BoomerangWallClink(k);
                Ancilla_Sfx2_Pan(k, (ancilla_tile_attr[k] == 0xf0) ? (byte)6 : (byte)5);
                ancilla_item_to_link[k] ^= 1;
            }
            else if (Boomerang_ScreenEdge(k) || --ancilla_step[k] == 0)
            {
                ancilla_item_to_link[k] ^= 1;
            }
            else
            {
                if (ancilla_step[k] < 5)
                    ancilla_K[k]--;
            }
        }
        else
        {
            byte bak0 = ancilla_objprio[k];
            byte bak1 = ancilla_floor[k];
            ancilla_floor[k] = 0;
            Ancilla_CheckTileCollision(k);
            ancilla_floor[k] = bak1;
            ancilla_objprio[k] = bak0;
            Boomerang_StopOffScreen(k);
        }

    exit_and_draw:
        Boomerang_Draw(k);
    }

    public static bool Boomerang_ScreenEdge(int k)  // 88924b
    {
        ushort x = Ancilla_GetX(k), y = Ancilla_GetY(k);
        if ((hookshot_effect_index & 3) != 0)
        {
            ushort t = (ushort)(x + ((hookshot_effect_index & 1) != 0 ? 16 : 0) - BG2HOFS_copy2);
            if (t >= 0x100)
                return true;
        }
        if ((hookshot_effect_index & 12) != 0)
        {
            ushort t = (ushort)(y + ((hookshot_effect_index & 4) != 0 ? 16 : 0) - BG2VOFS_copy2);
            if (t >= 0xe2)
                return true;
        }
        return false;
    }

    public static void Boomerang_StopOffScreen(int k)  // 8892ab
    {
        ushort x = (ushort)(Ancilla_GetX(k) + 8), y = (ushort)(Ancilla_GetY(k) + 8);
        if (x >= link_x_coord && x < (ushort)(link_x_coord + 16) &&
            y >= link_y_coord && y < (ushort)(link_y_coord + 24))
            Boomerang_Terminate(k);
    }

    public static void Boomerang_Terminate(int k)  // 8892f5
    {
        ancilla_type[k] = 0;
        flag_for_boomerang_in_place = 0;
        if ((link_item_in_hand & 0x80) != 0)
        {
            link_item_in_hand = 0;
            button_mask_b_y &= unchecked((byte)~0x40);
            if ((button_mask_b_y & 0x80) == 0)
                link_cant_change_direction &= unchecked((byte)~1);
        }
    }

    private static readonly byte[] kBoomerang_Flags = { 0xa4, 0xe4, 0x64, 0x24, 0xa2, 0xe2, 0x62, 0x22 };
    private static readonly sbyte[] kBoomerang_Draw_XY = { 2, -2, 2, 2, -2, 2, -2, -2 };
    private static readonly ushort[] kBoomerang_Draw_OamIdx = { 0x180, 0xd0 };
    private static readonly byte[] kBoomerang_Draw_Tab0 = { 3, 2 };

    public static void Boomerang_Draw(int k)  // 889338
    {
        Point16U info;
        Ancilla_PrepOamCoord(k, out info);

        if (ancilla_item_to_link[k] != 0)
        {
            ancilla_floor[k] = link_is_on_lower_level;
            oam_priority_value = (ushort)(kTagalongLayerBits[link_is_on_lower_level] << 8);
        }

        if (ancilla_objprio[k] != 0)
            oam_priority_value = 0x3000;

        if (submodule_index == 0 && ancilla_aux_timer[k] != 0 && Sign8(--ancilla_arr3[k]))
        {
            ancilla_arr3[k] = kBoomerang_Draw_Tab0[ancilla_G[k]];
            ancilla_arr1[k] = (byte)((ancilla_arr1[k] + (ancilla_S[k] != 0 ? -1 : 1)) & 3);
        }

        int j = ancilla_arr1[k];
        ushort x = (ushort)(info.x + kBoomerang_Draw_XY[j * 2 + 1]);
        ushort y = (ushort)(info.y + kBoomerang_Draw_XY[j * 2 + 0]);
        if (ancilla_aux_timer[k] == 0)
        {
            int i = kBoomerang_Draw_OamIdx[PlayerOam.SpriteSort];
            if (LeftHanded.Shows(9)) i = PlayerOam.BehindLinkOamPos;   // port: in his far hand
            oam_ext_cur_ptr = (ushort)((i >> 2) + 0xa20);
            oam_cur_ptr = (ushort)(i + 0x800);
        }
        Ancilla_SetOam_Safe(Oam.GetOamCurPtr(), x, y, 0x26, (byte)(kBoomerang_Flags[ancilla_G[k] * 4 + j] & ~0x30 | (oam_priority_value >> 8)), 2);
    }

    public static void Ancilla06_WallHit(int k)  // 8893e8
    {
        if (Sign8(--ancilla_arr3[k]))
        {
            byte t = (byte)(ancilla_item_to_link[k] + 1);
            if (t == 5)
            {
                ancilla_type[k] = 0;
                return;
            }
            ancilla_item_to_link[k] = t;
            ancilla_arr3[k] = 1;
        }
        WallHit_Draw(k);
    }

    public static void Ancilla_SwordWallHit(int k)  // 8893ff
    {
        sprite_alert_flag = 3;
        if (Sign8(--ancilla_aux_timer[k]))
        {
            byte t = (byte)(ancilla_item_to_link[k] + 1);
            if (t == 8)
            {
                ancilla_type[k] = 0;
                return;
            }
            ancilla_item_to_link[k] = t;
            ancilla_aux_timer[k] = 1;
        }
        WallHit_Draw(k);
    }

    private static readonly sbyte[] kWallHit_X = {
        -4, 0,  0, 0, -4, 0, 0, 0, -8, 0, -8, 0, -8, 0, -8, 0,
        -8, 0, -8, 0, -4, 0, 0, 0, -4, 0,  0, 0, -8, 0,  0, 0,
    };
    private static readonly sbyte[] kWallHit_Y = {
        -4,  0, 0, 0, -4, 0, 0, 0, -8, -8, 0, 0, -8, -8, 0, 0,
        -8, -8, 0, 0, -4, 0, 0, 0, -4,  0, 0, 0, -8,  0, 0, 0,
    };
    private static readonly byte[] kWallHit_Char = {
        0x80,    0,    0,    0, 0x92, 0, 0, 0, 0x81, 0x81, 0x81, 0x81, 0x82, 0x82, 0x82, 0x82,
        0x93, 0x93, 0x93, 0x93, 0x92, 0, 0, 0, 0xb9,    0,    0,    0, 0x90, 0x90,    0,    0,
    };
    private static readonly byte[] kWallHit_Flags = {
        0x32,    0,    0,    0, 0x32, 0, 0, 0, 0x32, 0x72, 0xb2, 0xf2, 0x32, 0x72, 0xb2, 0xf2,
        0x32, 0x72, 0xb2, 0xf2, 0x32, 0, 0, 0, 0x72,    0,    0,    0, 0x32, 0xf2,    0,    0,
    };

    public static void WallHit_Draw(int k)  // 8894df
    {
        Point16U info;
        Ancilla_PrepOamCoord(k, out info);

        int t = ancilla_item_to_link[k] * 4;

        int oam = Oam.GetOamCurPtr();
        for (int n = 3; n >= 0; n--, t++)
        {
            if (kWallHit_Char[t] != 0)
            {
                Ancilla_SetOam(oam, (ushort)(info.x + kWallHit_X[t]), (ushort)(info.y + kWallHit_Y[t]), kWallHit_Char[t],
                               (byte)(kWallHit_Flags[t] & ~0x30 | (oam_priority_value >> 8)), 0);
                oam += 4;
            }
            oam = Ancilla_AllocateOamFromCustomRegion(oam);
        }
    }

    public static int Ancilla_AllocateOamFromCustomRegion(int oam)  // 88f9ba
    {
        int a = oam;
        if (sort_sprites_setting != 0)
        {
            if (a < 0x900)
            {
                if (a < 0x8e0)
                    return oam;
                a = 0x820;
            }
            else
            {
                if (a < 0x9d0)
                    return oam;
                a = 0x940;
            }
        }
        else
        {
            if (a < 0x990)
                return oam;
            a = 0x820;
        }
        oam_cur_ptr = (ushort)a;
        oam_ext_cur_ptr = (ushort)(((a - 0x800) >> 2) + 0xa20);
        return Oam.GetOamCurPtr();
    }

    public static int HitStars_UpdateOamBufferPosition(int oam)  // 88fa00
    {
        int a = oam;
        if (sort_sprites_setting == 0 && a >= 0x9d0)
        {
            oam_cur_ptr = 0x820;
            oam_ext_cur_ptr = 0xa20 + (0x20 >> 2);
            oam = Oam.GetOamCurPtr();
        }
        return oam;
    }

    private static readonly sbyte[] kBomb_Place_X0 = { 8, 8, 0, 16 };
    private static readonly sbyte[] kBomb_Place_Y0 = { 0, 24, 12, 12 };
    private static readonly sbyte[] kBomb_Place_X1 = { 8, 8, -6, 22 };
    private static readonly sbyte[] kBomb_Place_Y1 = { 4, 28, 12, 12 };

    public static void AncillaAdd_Bomb(byte a, byte y)  // 89811f
    {
        int k = Ancilla_AddAncilla(a, y);
        if (k < 0)
            return;
        bool endless = (GameHost.Items.Endless & 2) != 0;   // port: Game.ItemFunctions
        if (link_item_bombs == 0 && !endless)
        {
            ancilla_type[k] = 0;
            return;
        }

        if (!endless && --link_item_bombs == 0)
            Hud.Hud_RefreshIcon();

        ancilla_R[k] = 0;
        ancilla_step[k] = 0;
        ancilla_item_to_link[k] = 0;
        ancilla_L[k] = 0;
        ancilla_arr3[k] = kBomb_Tab0[0];

        // These are not used directly by bombs, but used by door debris
        ancilla_arr25[k] = 0;
        ancilla_arr26[k] = 7;

        ancilla_z[k] = 0;
        ancilla_timer[k] = 8;
        ancilla_dir[k] = (byte)(link_direction_facing >> 1);
        ancilla_T[k] = 0;
        if (!GameCode.Has(CodeDifference.NoBombRipples))
        {
            ancilla_arr23[k] = 0;
            ancilla_arr22[k] = 0;
        }
        if (Ancilla_CheckInitialTileCollision_Class2(k))
        {
            int j = link_direction_facing >> 1;
            Ancilla_SetXY(k, link_x_coord + kBomb_Place_X0[j], link_y_coord + kBomb_Place_Y0[j]);
        }
        else
        {
            int j = link_direction_facing >> 1;
            Ancilla_SetXY(k, link_x_coord + kBomb_Place_X1[j], link_y_coord + kBomb_Place_Y1[j]);
        }
        sound_effect_1 = (byte)(Link_CalculateSfxPan() | 0xb);
    }

    private static readonly byte[] kBoomerang_Tab0_C = { 0x20, 0x18, 0x30, 0x28 };

    private static byte[] kBoomerang_Tab0 => VersionTables.Bytes("kBoomerang_Tab0", kBoomerang_Tab0_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly byte[] kBoomerang_Tab1 = { 0x20, 0x60 };
    private static readonly byte[] kBoomerang_Tab2 = { 3, 2 };
    private static readonly byte[] kBoomerang_Tab3 = { 8, 4, 2, 1 };
    private static readonly byte[] kBoomerang_Tab4 = { 8, 4, 2, 1, 9, 5, 10, 6 };
    private static readonly byte[] kBoomerang_Tab5 = { 2, 3, 3, 2, 2, 3, 3, 3 };
    private static readonly sbyte[] kBoomerang_Tab6 = { -10, -8, -9, -9, -10, -8, -9, -9 };
    private static readonly sbyte[] kBoomerang_Tab7 = { -10, 11, 8, -8, -10, 11, 8, -8 };
    private static readonly sbyte[] kBoomerang_Tab8 = { -16, 6, 0, 0, -8, 8, -8, 8 };
    private static readonly sbyte[] kBoomerang_Tab9 = { 0, 0, -8, 8, 8, 8, -8, -8 };

    public static byte AncillaAdd_Boomerang(byte a, byte y)  // 89820f
    {
        int k = Ancilla_AddAncilla(a, y);
        if (k < 0)
            return 0;
        ancilla_aux_timer[k] = 0;
        ancilla_item_to_link[k] = 0;
        ancilla_K[k] = 0;
        ancilla_z[k] = 0;
        ancilla_L[k] = ancilla_numspr[k];
        flag_for_boomerang_in_place = 1;
        int j = link_item_boomerang - 1;
        ancilla_G[k] = (byte)j;
        ancilla_step[k] = kBoomerang_Tab1[j];
        ancilla_arr3[k] = kBoomerang_Tab2[j];

        int s = ancilla_G[k] * 2 + ((joypad1H_last & 0xc) != 0 && (joypad1H_last & 3) != 0 ? 1 : 0);
        byte r0 = kBoomerang_Tab0[s];
        ancilla_H[k] = r0;

        byte r1 = (joypad1H_last & 0xf) != 0 ? (byte)(joypad1H_last & 0xf) : kBoomerang_Tab3[link_direction_facing >> 1];
        hookshot_effect_index = 0;

        if ((r1 & 0xc) != 0)
        {
            ancilla_y_vel[k] = (r1 & 8) != 0 ? (byte)-r0 : r0;
            int i = Sign8(ancilla_y_vel[k]) ? 0 : 1;
            ancilla_dir[k] = (byte)i;
            hookshot_effect_index = kBoomerang_Tab3[i];
        }
        ancilla_S[k] = 0;

        if ((r1 & 3) != 0)
        {
            if ((r1 & 2) == 0)
                ancilla_S[k] = 1;
            ancilla_x_vel[k] = (r1 & 2) != 0 ? (byte)-r0 : r0;
            int i = Sign8(ancilla_x_vel[k]) ? 2 : 3;
            ancilla_dir[k] = (byte)i;
            hookshot_effect_index |= kBoomerang_Tab3[i];
        }

        j = Util.FindInByteArray(kBoomerang_Tab4, r1, 8);
        if (j < 0)
            j = 0;
        ancilla_arr1[k] = kBoomerang_Tab5[j];
        ancilla_arr23[k] = (byte)(j << 1);
        if (button_b_frames >= 9)
        {
            ancilla_aux_timer[k]++;
        }
        else
        {
            if (s != 0 || (joypad1H_last & 0xf) == 0)
                j = link_direction_facing >> 1;
        }
        s = Ancilla_CheckInitialTile_A(k);
        if (s < 0)
        {
            if (ancilla_aux_timer[k] != 0)
            {
                Ancilla_SetXY(k, link_x_coord + kBoomerang_Tab9[j], link_y_coord + 8 + kBoomerang_Tab8[j]);
            }
            else
            {
                Ancilla_SetXY(k, link_x_coord + kBoomerang_Tab7[j], link_y_coord + 8 + kBoomerang_Tab6[j]);
            }
        }
        else
        {
            ancilla_type[k] = 0;
            flag_for_boomerang_in_place = 0;
            if (ancilla_tile_attr[k] != 0xf0)
            {
                sound_effect_1 = (byte)(Ancilla_CalculateSfxPan(k) | 5);
            }
            else
            {
                sound_effect_1 = (byte)(Ancilla_CalculateSfxPan(k) | 6);
            }
            AncillaAdd_BoomerangWallClink(k);
        }
        return (byte)s;
    }

    private static readonly sbyte[] kBlastWall_XY = {
        -64, 0, -22,  42, -38,  38, -42,  22, 0,  64,  22,  42,  38,  38,  42,  22,
        64, 0,  22, -42,  38, -38,  42, -22, 0, -64, -22, -42, -38, -38, -42, -22,
    };

    public static void AncillaAdd_BlastWallFireball(byte a, byte y, int r4)  // 899031
    {
        for (int k = 10; k != 4; k--)
        {
            if (ancilla_type[k] == 0)
            {
                ancilla_type[k] = 0x32;
                ancilla_floor[k] = link_is_on_lower_level;
                blastwall_var12[k] = 16;
                int j = frame_counter & 15;
                ancilla_y_vel[k] = (byte)kBlastWall_XY[j * 2 + 0];
                ancilla_x_vel[k] = (byte)kBlastWall_XY[j * 2 + 1];
                Ancilla_SetXY(k, blastwall_var11[r4] + 16, blastwall_var10[r4] + 8);
                return;
            }
        }
    }

    public static void AncillaAdd_BunnyPoof(byte a, byte y)  // 899102
    {
        int k = Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            link_visibility_status = 0xc;
            ancilla_step[k] = 0;
            if (link_is_bunny_mirror == 0)
                sound_effect_1 = (byte)(Link_CalculateSfxPan() | 0x14);
            else
                sound_effect_1 = (byte)(Link_CalculateSfxPan() | 0x15);

            ancilla_item_to_link[k] = 0;
            ancilla_aux_timer[k] = 7;
            Ancilla_SetXY(k, link_x_coord, link_y_coord + 4);
        }
    }

    public static void AncillaAdd_DwarfPoof(byte ain, byte yin)  // 89915f
    {
        int k = Ancilla_AddAncilla(ain, yin);
        if (k < 0)
            return;
        if (follower_indicator == 8)
            sound_effect_1 = (byte)(Link_CalculateSfxPan() | 0x14);
        else
            sound_effect_1 = (byte)(Link_CalculateSfxPan() | 0x15);

        ancilla_item_to_link[k] = 0;
        ancilla_step[k] = 0;
        ancilla_aux_timer[k] = 7;
        tagalong_var5 = 1;
        int j = tagalong_var2;
        int x = tagalong_x_lo[j] | tagalong_x_hi[j] << 8;
        int y = tagalong_y_lo[j] | tagalong_y_hi[j] << 8;
        Ancilla_SetXY(k, x, y + 4);
    }

    private static readonly sbyte[] kBoomerangWallHit_X = { 8, 8, 0, 10, 12, 8, 4, 0 };
    private static readonly sbyte[] kBoomerangWallHit_Y = { 0, 8, 8, 8, 4, 8, 12, 8 };
    private static readonly byte[] kBoomerangWallHit_Tab0 = { 0, 6, 4, 0, 2, 10, 12, 0, 0, 8, 14, 0, 0, 0, 0, 0 };

    public static void AncillaAdd_BoomerangWallClink(int k)  // 899478
    {
        boomerang_temp_x = Ancilla_GetX(k);
        boomerang_temp_y = Ancilla_GetY(k);
        k = Ancilla_AddAncilla(6, 1);
        if (k >= 0)
        {
            ancilla_item_to_link[k] = 0;
            ancilla_arr3[k] = 1;
            int j = kBoomerangWallHit_Tab0[hookshot_effect_index] >> 1;
            Ancilla_SetXY(k, boomerang_temp_x + kBoomerangWallHit_X[j], boomerang_temp_y + kBoomerangWallHit_Y[j]);
        }
    }

    private static readonly sbyte[] kHookshotWallHit_X = { 8, 8, 0, 10, 12, 8, 4, 0 };
    private static readonly sbyte[] kHookshotWallHit_Y = { 0, 8, 8, 8, 4, 8, 12, 8 };

    public static void AncillaAdd_HookshotWallClink(int kin, byte a, byte y)  // 8994c6
    {
        int k = Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            ancilla_item_to_link[k] = 0;
            ancilla_arr3[k] = 1;
            int j = ancilla_dir[kin];
            Ancilla_SetXY(k, Ancilla_GetX(kin) + kHookshotWallHit_X[j], Ancilla_GetY(kin) + kHookshotWallHit_Y[j]);
        }
    }

    private static readonly sbyte[] kBlastWall_Tab3 = { -16, 16, 0, 0 };
    private static readonly sbyte[] kBlastWall_Tab4 = { 0, 0, -16, 16 };
    private static readonly sbyte[] kBlastWall_Tab5 = { -8, 0, -8, 16, 16, 0, 16, 16, 0, -8, 16, -8, 0, 16, 16, 16 };

    public static void AncillaAdd_BlastWall()  // 899692
    {
        ancilla_type[0] = 0x33;
        ancilla_type[1] = 0x33;
        ancilla_type[2] = 0;
        ancilla_type[3] = 0;
        ancilla_type[4] = 0;
        ancilla_type[5] = 0;

        ancilla_item_to_link[0] = 0;
        flag_is_ancilla_to_pick_up = 0;
        link_state_bits = 0;
        link_cant_change_direction = 0;
        ancilla_K[0] = 0;
        ancilla_floor[0] = link_is_on_lower_level;
        ancilla_floor[1] = link_is_on_lower_level;
        ancilla_floor2[0] = link_is_on_lower_level_mirror;
        blastwall_var1 = 0;
        blastwall_var6[1] = 0;
        blastwall_var5[1] = 0;
        blastwall_var4 = 0;
        blastwall_var5[0] = 1;
        flag_custom_spell_anim_active = 1;
        blastwall_var6[0] = 3;
        int j = blastwall_var7;
        blastwall_var8 += (ushort)kBlastWall_Tab3[j];
        blastwall_var9 += (ushort)kBlastWall_Tab4[j];
        j = (j < 4) ? 4 : 0;
        for (int k = 3; k >= 0; k--, j++)
        {
            blastwall_var10[k] = (ushort)(blastwall_var8 + kBlastWall_Tab5[j * 2 + 0]);
            blastwall_var11[k] = (ushort)(blastwall_var9 + kBlastWall_Tab5[j * 2 + 1]);
            ushort x = (ushort)(blastwall_var11[k] - BG2HOFS_copy2);
            if (x < 256)
                sound_effect_1 = (byte)(kBombos_Sfx[x >> 5] | 0xc);
        }
        // In dark world forest castle hole outside door
    }

    public static void AncillaAdd_SwordChargeSparkle(int k)  // 899757
    {
        int j;
        for (j = 9; ancilla_type[j] != 0;)
        {
            if (--j < 0)
                return;
        }
        ancilla_type[j] = 60;
        ancilla_floor[j] = link_is_on_lower_level;
        ancilla_item_to_link[j] = 0;
        ancilla_timer[j] = 4;

        byte rand = GetRandomNumber();

        byte z = ancilla_z[k];
        if (z >= 0xF8)
            z = 0;
        Ancilla_SetXY(j, Ancilla_GetX(k) + 2 + (rand >> 5), Ancilla_GetY(k) - 2 - z + (rand & 0xf));
    }

    private static readonly short[] kBombos_YDelta = { 16, 24, -128, -16 };
    private static readonly short[] kBombos_XDelta = { -16, -128, 0, 128 };

    public static void AncillaAdd_BombosSpell(byte a, byte y)  // 88af66
    {
        int k = AncillaAdd_AddAncilla_Bank08(a, y);
        if (k < 0)
            return;
        for (int i = 0; i < 10; i++)
        {
            bombos_arr2[i] = 0;
            bombos_arr1[i] = 3;
        }
        for (int i = 0; i < 8; i++)
        {
            bombos_arr3[i] = 0;
            bombos_arr4[i] = 3;
        }
        bombos_var4 = 0;
        bombos_var2 = 0;
        bombos_var3 = 0x80;
        bombos_arr7[0] = 0x10;
        load_chr_halfslot_even_odd = 11;
        flag_custom_spell_anim_active = 1;
        ancilla_step[k] = 0;
        ancilla_item_to_link[k] = 0;
        Ancilla_Sfx2_Near(0x2a);

        byte t = Assets.GetAssetU8(Assets.kGeneratedBombosArr_idx, frame_counter);
        t = (t < 0xe0) ? t : (byte)(t & 0x7f);
        bombos_x_coord[0] = (ushort)(link_x_coord & ~0xff | t);
        bombos_y_coord[0] = (ushort)(link_y_coord & ~0xff | t);

        for (int i = 0; i < 1; i++)
        {
            bombos_x_coord2[i] = (ushort)(link_x_coord + kBombos_XDelta[i]);
            bombos_y_coord2[i] = (ushort)(link_y_coord + kBombos_YDelta[i]);
            bombos_var1 = 16;
            AncillaRadialProjection arp = Ancilla_GetRadialProjection(bombos_arr7[i], 16);
            int x = (arp.r6 != 0 ? -arp.r4 : arp.r4) + bombos_x_coord2[i];
            int yy = (arp.r2 != 0 ? -arp.r0 : arp.r0) + bombos_y_coord2[i];
            bombos_x_lo[i] = (byte)x;
            bombos_x_hi[i] = (byte)(x >> 8);
            bombos_y_lo[i] = (byte)yy;
            bombos_y_hi[i] = (byte)(yy >> 8);
        }
    }

    private static readonly byte[] kRadialProjection_Tab0 = {
        255, 254, 251, 244, 236, 225, 212, 197, 181, 162, 142, 120,  97,  74,  49,  25,
          0,  25,  49,  74,  97, 120, 142, 162, 181, 197, 212, 225, 236, 244, 251, 254,
        255, 254, 251, 244, 236, 225, 212, 197, 181, 162, 142, 120,  97,  74,  49,  25,
          0,  25,  49,  74,  97, 120, 142, 162, 181, 197, 212, 225, 236, 244, 251, 254,
    };
    private static readonly byte[] kRadialProjection_Tab2 = {
          0,  25,  49,  74,  97, 120, 142, 162, 181, 197, 212, 225, 236, 244, 251, 254,
        255, 254, 251, 244, 236, 225, 212, 197, 181, 162, 142, 120,  97,  74,  49,  25,
          0,  25,  49,  74,  97, 120, 142, 162, 181, 197, 212, 225, 236, 244, 251, 254,
        255, 254, 251, 244, 236, 225, 212, 197, 181, 162, 142, 120,  97,  74,  49,  25,
    };
    private static readonly byte[] kRadialProjection_Tab1 = {
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
    };
    private static readonly byte[] kRadialProjection_Tab3 = {
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
    };

    public static AncillaRadialProjection Ancilla_GetRadialProjection(byte a, byte r8)  // 88fadd
    {
        // port: one of 64 angles. Ganon's Tower's last crystal starts with what another effect left in its place (the Rupees thrown
        // into the Pond of Happiness): the console read past its tables, here the game stopped
        a &= 63;
        AncillaRadialProjection rv;
        int p0 = kRadialProjection_Tab0[a] * r8;
        int p1 = kRadialProjection_Tab2[a] * r8;
        rv.r0 = (byte)((p0 >> 8) + (p0 >> 7 & 1));
        rv.r2 = kRadialProjection_Tab1[a];
        rv.r4 = (byte)((p1 >> 8) + (p1 >> 7 & 1));
        rv.r6 = kRadialProjection_Tab3[a];
        return rv;
    }

    public static void Ancilla07_Bomb(int k)  // 88955a
    {
        if (submodule_index != 0)
        {
            if (submodule_index == 8 || submodule_index == 16)
            {
                Ancilla_HandleLiftLogic(k);
            }
            else if (k + 1 == flag_is_ancilla_to_pick_up && ancilla_K[k] != 0)
            {
                if (ancilla_K[k] != 3)
                {
                    Ancilla_LatchLinkCoordinates(k, 3);
                    Ancilla_LatchAltitudeAboveLink(k);
                    ancilla_K[k] = 3;
                }
                Ancilla_LatchCarriedPosition(k);
            }
            Bomb_Draw(k);
            return;
        }
        Ancilla_HandleLiftLogic(k);

        ushort old_y = Ancilla_LatchYCoordToZ(k);
        byte s1a = ancilla_dir[k];
        byte s1b = ancilla_objprio[k];
        ancilla_objprio[k] = 0;
        bool flag = Ancilla_CheckTileCollision_Class2(k);

        if (player_is_indoors != 0 && ancilla_L[k] != 0 && ancilla_tile_attr[k] == 0x1c)
            ancilla_T[k] = 1;

    label1:
        if (flag && ((link_state_bits & 0x80) == 0 || link_picking_throw_state != 0))
        {
            if (s1b == 0 && ancilla_arr4[k] == 0)
            {
                ancilla_arr4[k] = 1;
                int qq = (ancilla_dir[k] == 1) ? 16 : 4;
                if (ancilla_y_vel[k] != 0)
                    ancilla_y_vel[k] = (byte)(Sign8(ancilla_y_vel[k]) ? qq : -qq);
                if (ancilla_x_vel[k] != 0)
                    ancilla_x_vel[k] = (byte)(Sign8(ancilla_x_vel[k]) ? 4 : -4);
                if (ancilla_dir[k] == 1 && ancilla_z[k] != 0)
                {
                    ancilla_y_vel[k] = unchecked((byte)-4);
                    ancilla_L[k] = 2;
                }
            }
        }
        else if (!((GameCode.Has(CodeDifference.BombTossAnyBomb) || k + 1 == flag_is_ancilla_to_pick_up) && (link_state_bits & 0x80) != 0) && (ancilla_z[k] == 0 || ancilla_z[k] == 0xff))
        {
            ancilla_dir[k] = 16;
            byte bak0 = ancilla_objprio[k];
            Ancilla_CheckTileCollision(k);
            ancilla_objprio[k] = bak0;
            byte a = ancilla_tile_attr[k];
            if (a == 0x26)
            {
                flag = true;
                goto label1;
            }
            else if (a == 0xc || a == 0x1c)
            {
                if (dung_hdr_collision != 3)
                {
                    if (ancilla_floor[k] == 0 && ancilla_z[k] != 0 && ancilla_z[k] != 0xff)
                        ancilla_floor[k] = 1;
                }
                else
                {
                    old_y = (ushort)(Ancilla_GetY(k) + dung_floor_y_vel);
                    Ancilla_SetX(k, (ushort)(Ancilla_GetX(k) + dung_floor_x_vel));
                }
            }
            else if (a == 0x20 || (a & 0xf0) == 0xb0 && a != 0xb6 && a != 0xbc)
            {
                if ((link_state_bits & 0x80) == 0)
                {
                    if (k + 1 == flag_is_ancilla_to_pick_up)
                        flag_is_ancilla_to_pick_up = 0;
                    if (ancilla_timer[k] == 0)
                    {
                        ancilla_type[k] = 0;
                        return;
                    }
                }
            }
            else if (a == 8)
            {
                if (k + 1 == flag_is_ancilla_to_pick_up)
                    flag_is_ancilla_to_pick_up = 0;
                if (ancilla_timer[k] == 0)
                {
                    Ancilla_SetY(k, (ushort)(Ancilla_GetY(k) - 24));
                    Ancilla_TransmuteToSplash(k);
                    return;
                }
            }
            else if (a == 0x68 || a == 0x69 || a == 0x6a || a == 0x6b)
            {
                Ancilla_ApplyConveyor(k);
                old_y = Ancilla_GetY(k);
            }
            else
            {
                ancilla_timer[k] = ancilla_L[k] != 0 ? (byte)0 : (byte)2;
            }
        }
        // endif_3

        Ancilla_SetY(k, old_y);
        ancilla_dir[k] = s1a;
        ancilla_objprio[k] |= s1b;
        Bomb_CheckSpriteAndPlayerDamage(k);
        if (--ancilla_arr3[k] == 0)
        {
            if (++ancilla_item_to_link[k] == 1)
            {
                Ancilla_Sfx2_Pan(k, 0xc);
                if (k + 1 == flag_is_ancilla_to_pick_up)
                {
                    flag_is_ancilla_to_pick_up = 0;
                    if ((link_state_bits & 0x80) != 0)
                    {
                        link_state_bits = 0;
                        link_cant_change_direction = 0;
                    }
                }
            }

            if (ancilla_item_to_link[k] == 11)
            {
                // transmute to door debris?
                ancilla_type[k] = ancilla_step[k] != 0 ? (byte)8 : (byte)0;
                return;
            }
            ancilla_arr3[k] = kBomb_Tab0[ancilla_item_to_link[k]];
        }

        if (ancilla_item_to_link[k] == 7 && ancilla_arr3[k] == 2)
        {
            // check whether the bomb causes any door debris, the bomb
            // will transmute to debris later on.
            door_debris_x[k] = 0;
            Dungeon.Bomb_CheckForDestructibles(Ancilla_GetX(k), Ancilla_GetY(k), (byte)k);
            if (door_debris_x[k] != 0)
                ancilla_step[k] = 1;
        }
        Bomb_Draw(k);
    }

    private static readonly byte[] kBomb_Dmg_Speed = { 32, 32, 32, 32, 32, 32, 28, 28, 28, 28, 28, 28, 24, 24, 24, 24 };
    private static readonly byte[] kBomb_Dmg_Zvel = { 16, 16, 16, 16, 16, 16, 12, 12, 12, 12, 8, 8, 8, 8, 8, 8 };
    private static readonly byte[] kBomb_Dmg_Delay = { 32, 32, 32, 32, 32, 32, 24, 24, 24, 24, 24, 24, 16, 16, 16, 16 };
    private static readonly byte[] kBomb_Dmg_ToLink = { 8, 4, 2 };

    public static void Bomb_CheckSpriteAndPlayerDamage(int k)  // 889815
    {
        if (ancilla_item_to_link[k] == 0 || ancilla_item_to_link[k] >= 9)
            return;
        Bomb_CheckSpriteDamage(k);
        if (link_disable_sprite_damage != 0)
        {
            if (k + 1 == flag_is_ancilla_to_pick_up && (link_state_bits & 0x80) != 0)
            {
                link_state_bits &= unchecked((byte)~0x80);
                link_cant_change_direction = 0;
            }
            return;
        }

        if (link_auxiliary_state != 0 || link_incapacitated_timer != 0 || ancilla_floor[k] != link_is_on_lower_level)
            return;

        SpriteHitBox hb = default;
        hb.r0_xlo = (byte)link_x_coord;
        hb.r8_xhi = (byte)(link_x_coord >> 8);
        hb.r1_ylo = (byte)link_y_coord;
        hb.r9_yhi = (byte)(link_y_coord >> 8);
        hb.r2 = 0x10;
        hb.r3 = 0x18;

        int ax = Ancilla_GetX(k) - 16, ay = Ancilla_GetY(k) - 16;
        hb.r6_spr_xsize = 32;
        hb.r7_spr_ysize = 32;
        hb.r4_spr_xlo = (byte)ax;
        hb.r10_spr_xhi = (byte)(ax >> 8);
        hb.r5_spr_ylo = (byte)ay;
        hb.r11_spr_yhi = (byte)(ay >> 8);

        if (!CheckIfHitBoxesOverlap(ref hb))
            return;

        int x = Ancilla_GetX(k) - 8, y = Ancilla_GetY(k) - 12;

        int j = Bomb_GetDisplacementFromLink(k);
        ProjectSpeedRet pt = Bomb_ProjectSpeedTowardsPlayer(k, (ushort)x, (ushort)y, kBomb_Dmg_Speed[j]);
        if (countdown_for_blink != 0 || flag_block_link_menu == 2)
            return;
        link_actual_vel_x = pt.x;
        link_actual_vel_y = pt.y;

        link_actual_vel_z_copy = link_actual_vel_z = kBomb_Dmg_Zvel[j];
        link_incapacitated_timer = kBomb_Dmg_Delay[j];
        link_auxiliary_state = 1;
        countdown_for_blink = 58;
        if ((dung_savegame_state_bits & 0x8000) == 0)
            link_give_damage = ParallelWorlds.Of123 ? (byte)0 : kBomb_Dmg_ToLink[link_armor];   // (08:990C) a bomb only throws Link
    }

    private static readonly byte[] kAncilla_Liftable_Delay = { 16, 8, 9 };
    private static readonly sbyte[] kAncilla_Liftable_Yvel_C = { -32, 32, 0, 0 };
    private static sbyte[] kAncilla_Liftable_Yvel => VersionTables.SBytes("kAncilla_Liftable_Yvel", kAncilla_Liftable_Yvel_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly sbyte[] kAncilla_Liftable_Xvel_C = { 0, 0, -32, 32 };
    private static sbyte[] kAncilla_Liftable_Xvel => VersionTables.SBytes("kAncilla_Liftable_Xvel", kAncilla_Liftable_Xvel_C);   // (a version's own: tools/RomData/code_operands.txt)

    public static void Ancilla_HandleLiftLogic(int k)  // 889976
    {
        int j;
        if (ancilla_R[k] != 0)
        {
            goto label_6;
        }
        if (ancilla_L[k] == 0)
        {
            if (flag_is_ancilla_to_pick_up == 0)
            {
                goto clear_pickup_item;
            }

            if (flag_is_ancilla_to_pick_up != k + 1)
                return;
            if (link_disable_sprite_damage == 0 && link_incapacitated_timer != 0 || byte_7E03FD != 0 || link_auxiliary_state == 1)
            {
                ancilla_R[k] = 1;
                ancilla_z_vel[k] = 0;
                flag_is_ancilla_to_pick_up = 0;
                ancilla_arr4[k] = 0;
                goto label_6;
            }
            if ((link_state_bits & 0x80) == 0)
                goto clear_pickup_item;
            j = ancilla_K[k];
            if (link_picking_throw_state != 2 && flag_is_ancilla_to_pick_up != 0 && j != 3)
            {
                if (j == 0 && ancilla_aux_timer[k] == 16)
                    Ancilla_Sfx2_Pan(k, 0x1d);
                if (Sign8(--ancilla_aux_timer[k]))
                {
                    ancilla_K[k] = (byte)++j;
                    ancilla_aux_timer[k] = j == 3 ? unchecked((byte)-2) : kAncilla_Liftable_Delay[j];
                    if (j == 3)
                    {
                        Ancilla_LatchAltitudeAboveLink(k);
                        return;
                    }
                }
                Ancilla_LatchLinkCoordinates(k, j);
                return;
            }
            if (j != 3)
                return;

            if (link_picking_throw_state != 2 && (submodule_index != 0 || ((filtered_joypad_L | filtered_joypad_H) & 0x80) == 0))
            {
                if (ancilla_item_to_link[k] != 0)
                    return;
                if (player_near_pit_state >= 2)
                {
                    link_speed_setting = 0;
                    if (k + 1 == flag_is_ancilla_to_pick_up)
                    {
                        flag_is_ancilla_to_pick_up = 0;
                        ancilla_type[k] = 0;
                    }
                    return;
                }
                if ((link_is_in_deep_water | link_is_bunny_mirror) == 0)
                {
                    Ancilla_LatchCarriedPosition(k);
                    return;
                }
                link_state_bits = 0;
            }
            j = link_direction_facing >> 1;
            ancilla_dir[k] = (byte)j;
            ancilla_z_vel[k] = 24;
            ancilla_y_vel[k] = (byte)kAncilla_Liftable_Yvel[j];
            ancilla_x_vel[k] = (byte)kAncilla_Liftable_Xvel[j];
            link_picking_throw_state = 2;
            ancilla_L[k] = 1;
            flag_is_ancilla_to_pick_up = 0;
            ancilla_arr4[k] = 0;
            ancilla_K[k] = 0;
            ancilla_objprio[k] = 0;
            Ancilla_Sfx3_Pan(k, 0x13);
        }
        // endif_1
        if (ancilla_item_to_link[k] == 0)
        {
            ancilla_z_vel[k] -= 2;
            Ancilla_MoveY(k);
            Ancilla_MoveX(k);
            byte old_z = ancilla_z[k];
            Ancilla_MoveZ(k);
            if (ancilla_arr4[k] != 0 && ancilla_dir[k] == 1 && !Sign8(ancilla_z[k]))
                Ancilla_SetY(k, (ushort)(Ancilla_GetY(k) + (sbyte)(ancilla_z[k] - old_z)));
            if (!Sign8(ancilla_z[k]) || ancilla_z[k] == 0xff)
                return;
            ancilla_z[k] = 0;
            Ancilla_Sfx2_Pan(k, 0x21);
            if (++ancilla_L[k] != 3)
            {
                ancilla_y_vel[k] = (byte)((sbyte)ancilla_y_vel[k] / 2);
                ancilla_x_vel[k] = (byte)((sbyte)ancilla_x_vel[k] / 2);
                ancilla_z_vel[k] = 16;
                ancilla_arr4[k] = 0;
            }
            else
            {
                ancilla_z[k] = 0;
                ancilla_L[k] = 0;
                ancilla_arr4[k] = 0;
                link_speed_setting = 0;
                ancilla_y_vel[k] = 0;
                ancilla_x_vel[k] = 0;
                ancilla_z_vel[k] = 0;
                if (ancilla_T[k] != 0)
                {
                    ancilla_floor[k] = ancilla_T[k];
                    ancilla_T[k] = 0;
                }
            }
        }
        return;

    label_6:
        if (ancilla_item_to_link[k] != 0)
            return;
        if (ancilla_K[k] == 3)
        {
            ancilla_z_vel[k] -= 2;
            Ancilla_MoveZ(k);
            if (ancilla_z[k] != 0 && ancilla_z[k] < 252)
                return;
            ancilla_z[k] = 0;
            if (++ancilla_R[k] != 3)
            {
                ancilla_z_vel[k] = 24;
                return;
            }
            ancilla_K[k] = 0;
        }
        ancilla_R[k] = 0;
        link_speed_setting = 0;
        return;

    clear_pickup_item:
        flag_is_ancilla_to_pick_up = 0;
        CheckPlayerCollOut coll;
        if (ancilla_item_to_link[k] != 0 || link_state_bits != 0 || !Ancilla_CheckLinkCollision(k, 0, out coll) || ancilla_floor[k] != link_is_on_lower_level)
            return;
        if (coll.r8 >= 16 || coll.r10 >= 12)
        {
            int jj = (coll.r8 >= coll.r10) ? (Sign8(coll.r4) ? 1 : 0) : (Sign8(coll.r6) ? 3 : 2);
            if (jj * 2 != link_direction_facing)
                return;
        }
        flag_is_ancilla_to_pick_up = (byte)(k + 1);
        ancilla_K[k] = 0;
        ancilla_aux_timer[k] = kAncilla_Liftable_Delay[0];
        ancilla_L[k] = 0;
        ancilla_z[k] = 0;
        return;
    }

    public static int Bomb_GetDisplacementFromLink(int k)  // 889cce
    {
        int x = Ancilla_GetX(k), y = Ancilla_GetY(k);
        return ((Abs16((ushort)(link_x_coord + 8 - x)) + Abs16((ushort)(link_y_coord + 12 - y))) & 0xfc) >> 2;
    }

    public static void Bomb_Draw(int k)  // 889e9e
    {
        Point16U pt;
        Ancilla_PrepAdjustedOamCoord(k, out pt);
        int z = (sbyte)ancilla_z[k];
        if (z != 0 && z != -1 && ancilla_K[k] != 3 && ancilla_objprio[k] != 0)
            oam_priority_value = 0x3000;
        pt.y -= (ushort)z;
        if (GameHost.Menus.DrawsBomb(k, pt.x, pt.y, z,
                ancilla_item_to_link[k] == 0 && ancilla_arr3[k] < 0x20 && (ancilla_arr3[k] & 4) != 0))
            return;   // port: a mod's bomb drew its own look
        int j = kBomb_Draw_Tab0[ancilla_item_to_link[k]] * 6;

        byte r11 = 2;
        if (ancilla_item_to_link[k] == 0)
        {
            r11 = (ancilla_arr3[k] < VersionTables.Byte("kBombDraw_Blink", 0x20)) ? (byte)(ancilla_arr3[k] & 0xe) : (byte)4;
        }

        if (ancilla_item_to_link[k] == 0)
        {
            if (ancilla_L[k] == 0 && (sprite_type[0] == 0x92 || k + 1 == flag_is_ancilla_to_pick_up) && ((link_state_bits & 0x80) == 0 || ancilla_K[k] != 3 && link_direction_facing == 0))
            {
                Ancilla_AllocateOamFromRegion_B_or_E(12);
            }
            else if (sort_sprites_setting != 0 && ancilla_floor[k] != 0 && (ancilla_L[k] != 0 || k + 1 == flag_is_ancilla_to_pick_up && (link_state_bits & 0x80) != 0))
            {
                oam_cur_ptr = 0x800 + 0x34 * 4;
                oam_ext_cur_ptr = 0xa20 + 0x34;
            }
        }

        int oam = Oam.GetOamCurPtr(), oam_org = oam;
        byte numframes = kBomb_Draw_Tab2[ancilla_item_to_link[k]];

        oam += (!GameCode.Has(CodeDifference.NoBombRipples) && ancilla_item_to_link[k] == 0 && (ancilla_tile_attr[k] == 9 || ancilla_tile_attr[k] == 0x40)) ? 2 * 4 : 0;

        AncillaDraw_Explosion(oam, j, 0, numframes, r11, pt.x, pt.y);
        oam += numframes * 4;

        byte r10;
        if (!Bomb_CheckUndersideSpriteStatus(k, ref pt, out r10))
        {
            if (oam != oam_org + 4)
                oam = oam_org;
            AncillaDraw_Shadow(oam, r10, pt.x, pt.y, (byte)(oam_priority_value >> 8));
        }
    }

    public static void Ancilla08_DoorDebris(int k)  // 889fb6
    {
        DoorDebris_Draw(k);
        if (Sign8(--ancilla_arr26[k]))
        {
            ancilla_arr26[k] = 7;
            if (++ancilla_arr25[k] == 4)
                ancilla_type[k] = 0;
        }
    }

    private static readonly ushort[] kDoorDebris_XY = {
         4,  7,  3, 17,  8,  8,  7, 17, 11,  7, 10, 16, 16,  7, 17, 17,
        20,  7, 21, 17, 16,  8, 17, 17, 13,  7, 14, 16,  8,  7,  7, 17,
         7,  4, 17,  3,  8,  8, 17,  7,  7, 11, 16, 10,  7, 16, 17, 17,
         7, 20, 17, 21,  8, 16, 17, 17,  7, 13, 16, 14,  7,  8, 17,  7,
    };
    private static readonly ushort[] kDoorDebris_CharFlags = {
        0x205e, 0xe05e, 0xa05e, 0x605e, 0x204f, 0x204f, 0x204f, 0x204f, 0x605e, 0x605e, 0x205e, 0xe05e, 0x604f, 0x604f, 0x604f, 0x604f,
        0x205e, 0xe05e, 0xa05e, 0x605e, 0x204f, 0xe04f, 0x204f, 0x204f, 0x605e, 0x605e, 0x205e, 0xe05e, 0x604f, 0x604f, 0x604f, 0x604f,
    };

    public static void DoorDebris_Draw(int k)  // 88a091
    {
        Point16U pt;
        Ancilla_PrepAdjustedOamCoord(k, out pt);
        int oam = Oam.GetOamCurPtr();
        int y = door_debris_y[k] - BG2VOFS_copy2;
        int x = door_debris_x[k] - BG2HOFS_copy2;
        int j = ancilla_arr25[k] + door_debris_direction[k] * 4;

        for (int i = 0; i != 2; i++)
        {
            int t = j * 2 + i;
            //kDoorDebris_XY
            ushort d = kDoorDebris_CharFlags[t];
            Ancilla_SetOam(oam, (ushort)(x + kDoorDebris_XY[t * 2 + 1]), (ushort)(y + kDoorDebris_XY[t * 2 + 0]),
                           (byte)d, (byte)((d >> 8) & 0xc0 | (oam_priority_value >> 8)), 0);
            oam = Ancilla_AllocateOamFromCustomRegion(oam + 4);
        }
    }

    private static readonly sbyte[] kArrow_Y = { -4, 2, 0, 0 };
    private static readonly sbyte[] kArrow_X = { 0, 0, -4, 4 };

    public static void Ancilla09_Arrow(int k)  // 88a131
    {
        int j;

        if (submodule_index != 0)
        {
            Arrow_Draw(k);
            return;
        }

        if (!Sign8(--ancilla_item_to_link[k]))
        {
            if (ancilla_item_to_link[k] >= 4)
                return;
        }
        else
        {
            ancilla_item_to_link[k] = 0xff;
        }
        Ancilla_MoveY(k);
        Ancilla_MoveX(k);
        if ((link_item_bow & 4) != 0 && (frame_counter & 1) == 0)
            AncillaAdd_SilverArrowSparkle(k);
        ancilla_S[k] = 255;
        if ((j = Ancilla_CheckSpriteCollision(k)) >= 0)
        {
            ancilla_x_vel[k] = (byte)(ancilla_x_lo[k] - sprite_x_lo[j]);
            ancilla_y_vel[k] = (byte)(ancilla_y_lo[k] - sprite_y_lo[j] + sprite_z[j]);
            ancilla_S[k] = (byte)j;
            if (sprite_type[j] == 0x65)
            {
                if (sprite_A[j] == 1)
                {
                    sound_effect_2 = 0x2d;
                    sprite_delay_aux2[j] = 0x80;
                    sprite_delay_aux4[0] = 128;
                    if (byte_7E0B88 < 9)
                        byte_7E0B88++;
                    sprite_B[j] = byte_7E0B88;
                    sprite_G[j] += 1;
                }
                else
                {
                    sprite_delay_aux3[j] = 4;
                    byte_7E0B88 = 0;
                }
            }
            else
            {
                byte_7E0B88 = 0;
            }
        }
        else if ((j = Ancilla_CheckTileCollision(k)) != 0)
        {
            ancilla_H[k] = (byte)(j >> 1);
            j = ancilla_dir[k] & 3;
            Ancilla_SetX(k, (ushort)(Ancilla_GetX(k) + kArrow_X[j]));
            Ancilla_SetY(k, (ushort)(Ancilla_GetY(k) + kArrow_Y[j]));
            byte_7E0B88 = 0;
        }
        else
        {
            Arrow_Draw(k);
            return;
        }
        if (sprite_type[j] != 0x1b)
            Ancilla_Sfx2_Pan(k, 8);
        ancilla_item_to_link[k] = 0;
        ancilla_type[k] = 10;
        ancilla_aux_timer[k] = 1;
        if (ancilla_H[k] != 0)
        {
            ancilla_x_lo[k] += (byte)(BG1HOFS_copy2 - BG2HOFS_copy2);
            ancilla_y_lo[k] += (byte)(BG1VOFS_copy2 - BG2VOFS_copy2);
        }
        Arrow_Draw(k);
    }

    private static readonly byte[] kArrow_Draw_Char = {
        0x2b, 0x2a, 0x2a, 0x2b, 0x3d, 0x3a, 0x3a, 0x3d, 0x2b, 0xff, 0x2b, 0xff, 0x3d, 0xff, 0x3d, 0xff,
        0x3c, 0x2c, 0x3c, 0x2a, 0x3c, 0x2c, 0x3c, 0x2a, 0x2c, 0x3c, 0x2a, 0x3c, 0x2c, 0x3c, 0x2a, 0x3c,
        0x3b, 0x2d, 0x3b, 0x3a, 0x3b, 0x2d, 0x3b, 0x3a, 0x2d, 0x3b, 0x3a, 0x3b, 0x2d, 0x3b, 0x3a, 0x3b,
    };
    private static readonly byte[] kArrow_Draw_Flags = {
        0xa4, 0xa4, 0x24, 0x24, 0x64, 0x64, 0x24, 0x24, 0xa4, 0xff, 0x24, 0xff, 0x64, 0xff, 0x24, 0xff,
        0xa4, 0xa4, 0xa4, 0xa4, 0xa4, 0xe4, 0xa4, 0xa4, 0x24, 0x24, 0x24, 0x24, 0x64, 0x24, 0x24, 0x24,
        0x64, 0x64, 0x64, 0xe4, 0x64, 0xe4, 0x64, 0xe4, 0x24, 0x24, 0x24, 0xa4, 0xa4, 0x24, 0x24, 0xa4,
    };
    private static readonly sbyte[] kArrow_Draw_Y = {
        0,  8, 0, 8, 0, 0, 0, 0,  0,  0, 0, 0, 0, 0, 0, 0,
        0,  8, 0, 8, 0, 8, 0, 8,  0,  8, 0, 8, 0, 8, 0, 8,
        -1, -1, 0, 0, 0, 1, 0, 0, -1, -1, 0, 0, 1, 0, 0, 0,
    };
    private static readonly sbyte[] kArrow_Draw_X = {
        0, 0, 0, 0,  0,  8, 0, 8, 0, 0, 0, 0,  0,  0, 0, 0,
        1, 1, 0, 0, -1, -2, 0, 0, 1, 1, 0, 0, -2, -1, 0, 0,
        0, 8, 0, 8,  0,  8, 0, 8, 0, 8, 0, 8,  0,  8, 0, 8,
    };

    public static void Arrow_Draw(int k)  // 88a36e
    {
        Point16U pt;
        Ancilla_PrepAdjustedOamCoord(k, out pt);
        if (ancilla_objprio[k] != 0)
            oam_priority_value = (ushort)(oam_priority_value & 0xff | 0x30 << 8);  // HIBYTE(oam_priority_value) = 0x30
        ushort x = pt.x, y = pt.y;
        if (ancilla_H[k] != 0)
        {
            x += (ushort)(BG2VOFS_copy2 - BG1VOFS_copy2);
            y += (ushort)(BG2HOFS_copy2 - BG1HOFS_copy2);
        }
        byte r7 = ancilla_item_to_link[k];
        int j = ancilla_dir[k] & ~4;
        if (ancilla_type[k] == 0xa)
        {
            j = j * 4 + 8 + ((r7 & 8) != 0 ? 1 : (r7 & 3));
        }
        else if (!Sign8(r7))
        {
            j |= 4;
        }

        j *= 2;

        int oam = Oam.GetOamCurPtr(), oam_org = oam;
        byte flags = (link_item_bow & 4) != 0 ? (byte)2 : (byte)4;
        for (int i = 0; i != 2; i++, j++)
        {
            if (kArrow_Draw_Char[j] != 0xff)
            {
                Ancilla_SetOam(oam, (ushort)(x + kArrow_Draw_X[j]), (ushort)(y + kArrow_Draw_Y[j]),
                               kArrow_Draw_Char[j], (byte)(kArrow_Draw_Flags[j] & ~0x3E | flags | (oam_priority_value >> 8)), 0);
                oam += 4;
            }
        }

        if (g_ram[oam_org + 1] == 0xf0 && g_ram[oam_org + 4 + 1] == 0xf0)
            ancilla_type[k] = 0;
    }

    public static void Ancilla0A_ArrowInTheWall(int k)  // 88a45b
    {
        int j = ancilla_S[k];
        if (!Sign8(j))
        {
            if (sprite_state[j] < 9 || Sign8(sprite_z[j]) || sprite_ignore_projectile[j] != 0 || (sprite_defl_bits[j] & 2) != 0)
            {
                ancilla_type[k] = 0;
                return;
            }
            Ancilla_SetX(k, (ushort)(Sprite_GetX(j) + (sbyte)ancilla_x_vel[k]));
            Ancilla_SetY(k, (ushort)(Sprite_GetY(j) + (sbyte)ancilla_y_vel[k] - sprite_z[j]));
        }
        if (submodule_index == 0 && --ancilla_aux_timer[k] == 0)
        {
            ancilla_aux_timer[k] = 2;
            if (++ancilla_item_to_link[k] == 9)
            {
                ancilla_type[k] = 0;
                return;
            }
            else if ((ancilla_item_to_link[k] & 8) != 0)
            {
                ancilla_aux_timer[k] = (byte)(GameCode.Has(CodeDifference.LodgedArrowWaitsLonger) ? 0xa0 : 0x80);
            }
        }
        Arrow_Draw(k);
    }

    private static readonly sbyte[] kBomb_DrawExplosion_XY = {
         -8,  -8,   0,   0,   0,   0,   0,   0,   0,   0,   0,  0,  -8,  -8,  -8,  0,
          0,  -8,   0,   0,   0,   0,   0,   0, -16, -16, -16,  0,   0, -16,   0,  0,
          0,   0,   0,   0, -16, -16, -16,   0,   0, -16,   0,  0,   0,   0,   0,  0,
         -8,  -8, -21, -22, -21,   8,   9, -22,   9,   8,   0,  0,  -6, -15,   0, -1,
        -16,  -2,  -8,  -7,   0,   0,   0,   0,  -9,  -4, -21, -5, -12, -18, -11,  7,
          0, -15,   4,  -2,  -9,  -4, -22,  -5, -13, -20, -11,  8,   1, -16,   5, -2,
        -20,   4, -12, -19,  -9,  16,  -5,  -2,   2,  -9,  10,  6,
    };
    private static readonly byte[] kBomb_DrawExplosion_CharFlags = {
        0x6e, 0x26, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0x8c, 0x22, 0x8c, 0x62,
        0x8c, 0xa2, 0x8c, 0xe2, 0xff, 0xff, 0xff, 0xff, 0x84, 0x22, 0x84, 0x62, 0x84, 0xa2, 0x84, 0xe2,
        0xff, 0xff, 0xff, 0xff, 0x88, 0x22, 0x88, 0x62, 0x88, 0xa2, 0x88, 0xe2, 0xff, 0xff, 0xff, 0xff,
        0x86, 0x22, 0x88, 0x22, 0x88, 0x62, 0x88, 0xa2, 0x88, 0xe2, 0xff, 0xff, 0x86, 0x22, 0x86, 0x62,
        0x86, 0xe2, 0x86, 0xe2, 0xff, 0xff, 0xff, 0xff, 0x86, 0xe2, 0x86, 0x22, 0x86, 0x22, 0x86, 0x62,
        0x86, 0xa2, 0x86, 0xa2, 0x8a, 0xa2, 0x8a, 0x62, 0x8a, 0x22, 0x8a, 0x62, 0x8a, 0x62, 0x8a, 0xe2,
        0x9b, 0x22, 0x9b, 0xa2, 0x9b, 0x62, 0x9b, 0xe2, 0x9b, 0xa2, 0x9b, 0x22,
    };
    private static readonly byte[] kBomb_DrawExplosion_Ext = {
        2, 1, 1, 1, 1, 1, 0, 0, 0, 0, 1, 1, 2, 2, 2, 2,
        1, 1, 2, 2, 2, 2, 1, 1, 2, 2, 2, 2, 2, 1, 2, 2,
        2, 2, 1, 1, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2,
        0, 0, 0, 0, 0, 0,
    };

    public static int AncillaDraw_Explosion(int oam, int frame, int idx, int idx_end, byte r11, int x, int y)  // 88a7ab
    {
        int base_frame = frame;
        do
        {
            if (kBomb_DrawExplosion_CharFlags[frame * 2] != 0xff)
            {
                int i = idx + base_frame;
                Ancilla_SetOam_Safe(oam, (ushort)(x + kBomb_DrawExplosion_XY[i * 2 + 1]), (ushort)(y + kBomb_DrawExplosion_XY[i * 2 + 0]),
                                    kBomb_DrawExplosion_CharFlags[frame * 2],
                                    (byte)(kBomb_DrawExplosion_CharFlags[frame * 2 + 1] & ~0x3E | (oam_priority_value >> 8) | r11),
                                    kBomb_DrawExplosion_Ext[frame]);
                oam += 4;
            }
            frame++;
        } while (++idx != idx_end);
        return oam;
    }

    private static readonly byte[] kAncilla_DrawShadow_Char = { 0x6c, 0x6c, 0x28, 0x28, 0x38, 0xff, 0xc8, 0xc8, 0xd8, 0xd8, 0xd9, 0xd9, 0xda, 0xda };
    private static readonly byte[] kAncilla_DrawShadow_Flags = { 0x28, 0x68, 0x28, 0x68, 0x28, 0xff, 0x22, 0x22, 0x24, 0x64, 0x24, 0x64, 0x24, 0x64 };

    private static void AncillaDraw_Shadow(int oam, int k, int x, int y, byte pal)  // 88f897
    {
        if (k == 2)
            x += 4;
        Ancilla_SetOam_Safe(oam, (ushort)x, (ushort)y,
                            kAncilla_DrawShadow_Char[k * 2],
                            (byte)(kAncilla_DrawShadow_Flags[k * 2] & ~0x30 | pal), 0);
        byte ch = kAncilla_DrawShadow_Char[k * 2 + 1];
        if (ch != 0xff)
        {
            x += 8;
            Ancilla_SetOam_Safe(oam + 4, (ushort)x, (ushort)y, ch, (byte)(kAncilla_DrawShadow_Flags[k * 2 + 1] & ~0x30 | pal), 0);
        }
    }

    public static bool Bomb_CheckUndersideSpriteStatus(int k, ref Point16U out_pt, out byte out_r10)  // 8ffdcf
    {
        if (GameCode.Has(CodeDifference.NoBombRipples))
            return Bomb_CheckShadowStatus(k, ref out_pt, out out_r10);
        out_r10 = 0;
        if (ancilla_item_to_link[k] != 0)
            return true;

        byte r10 = 0;
        if (ancilla_tile_attr[k] == 9)
        {
            if (Sign8(--ancilla_arr22[k]))
            {
                ancilla_arr22[k] = 3;
                if (++ancilla_arr23[k] == 3)
                    ancilla_arr23[k] = 0;
            }
            r10 = (byte)(ancilla_arr23[k] + 4);
            if ((sound_effect_1 & 0x3f) == 0xb || (sound_effect_1 & 0x3f) == 0x21)
                sound_effect_1 = (byte)(Ancilla_CalculateSfxPan(k) | 0x28);
        }
        else if (ancilla_tile_attr[k] == 0x40)
        {
            r10 = 3;
        }

        if (ancilla_z[k] >= 2 && ancilla_z[k] < 252)
            r10 = 2;
        if (k + 1 == flag_is_ancilla_to_pick_up && (link_state_bits & 0x80) != 0)
            return true;
        int z = (sbyte)ancilla_z[k];
        out_pt.y += (ushort)(z + 2);
        out_pt.x += unchecked((ushort)-8);
        out_r10 = r10;
        return false;
    }

    private static readonly short[] kAncilla_Coll_Yoffs = { 0, 8, 8, 8, 0 };
    private static readonly short[] kAncilla_Coll_Xoffs = { 0, 8, 8, 8, 0 };
    private static readonly short[] kAncilla_Coll_H = { 20, 20, 8, 28, 14 };
    private static readonly short[] kAncilla_Coll_W = { 20, 3, 8, 24, 14 };
    private static readonly short[] kAncilla_Coll_LinkYoffs = { 12, 12, 12, 12, 12 };
    private static readonly short[] kAncilla_Coll_LinkXoffs = { 8, 8, 8, 12, 8 };

    public static bool Ancilla_CheckLinkCollision(int k, int j, out CheckPlayerCollOut out_)  // 88f76b
    {
        ushort x = Ancilla_GetX(k), y = Ancilla_GetY(k);
        y += (ushort)(kAncilla_Coll_Yoffs[j] + (sbyte)ancilla_z[k]);
        x += (ushort)kAncilla_Coll_Xoffs[j];
        out_.r4 = (ushort)(link_y_coord + kAncilla_Coll_LinkYoffs[j] - y);
        out_.r8 = Abs16(out_.r4);
        out_.r6 = (ushort)(link_x_coord + kAncilla_Coll_LinkXoffs[j] - x);
        out_.r10 = Abs16(out_.r6);
        return out_.r8 < kAncilla_Coll_H[j] && out_.r10 < kAncilla_Coll_W[j];
    }

    // Callers in other groups (player.c) use the C signature without reading the out values.
    public static bool Ancilla_CheckLinkCollision(int k, int j)
    {
        return Ancilla_CheckLinkCollision(k, j, out _);
    }

    public static void Ancilla11_IceRodWallHit(int k)  // 88a536
    {
        if (Sign8(--ancilla_aux_timer[k]))
        {
            ancilla_aux_timer[k] = 7;
            if (++ancilla_item_to_link[k] == 2)
            {
                ancilla_type[k] = 0;
                return;
            }
        }
        IceShotSpread_Draw(k);
    }

    private static readonly byte[] kIceShotSpread_CharFlags = { 0xcf, 0x24, 0xcf, 0x24, 0xcf, 0x24, 0xcf, 0x24, 0xdf, 0x24, 0xdf, 0x24, 0xdf, 0x24, 0xdf, 0x24 };
    private static readonly byte[] kIceShotSpread_XY = { 0, 0, 0, 8, 8, 0, 8, 8, 0xf8, 0xf8, 0xf8, 0x10, 0x10, 0xf8, 0x10, 0x10 };

    public static void IceShotSpread_Draw(int k)  // 88a571
    {
        Point16U info;
        Ancilla_PrepOamCoord(k, out info);

        Ancilla_AllocateOamFromRegion_A_or_D_or_F(k, ancilla_numspr[k]);
        int oam = Oam.GetOamCurPtr();
        int j = ancilla_item_to_link[k] * 4;
        for (int i = 0; i != 4; i++, j++)
        {
            ushort y = (ushort)(info.y + (sbyte)kIceShotSpread_XY[j * 2 + 0]);
            ushort x = (ushort)(info.x + (sbyte)kIceShotSpread_XY[j * 2 + 1]);
            byte yv = 0xf0;
            if (x < 256 && y < 256)
            {
                g_ram[oam + 0] = (byte)x;
                if (y < 224)
                    yv = (byte)y;
            }
            g_ram[oam + 1] = yv;
            g_ram[oam + 2] = kIceShotSpread_CharFlags[j * 2 + 0];
            g_ram[oam + 3] = (byte)(kIceShotSpread_CharFlags[j * 2 + 1] & ~0x30 | (oam_priority_value >> 8));
            bytewise_extended_oam[(oam - Oam.oam_buf) >> 2] = 0;
            oam = Ancilla_AllocateOamFromCustomRegion(oam + 4);
        }
        oam = Oam.GetOamCurPtr();
        if (g_ram[oam + 1] == 0xf0 && g_ram[oam + 4 + 1] == 0xf0)
            ancilla_type[k] = 0;
    }

    public static void Ancilla33_BlastWallExplosion(int k)  // 88a60e
    {
        if (submodule_index == 0)
        {
            if (blastwall_var5[k] != 0)
            {
                if (--blastwall_var6[k] == 0)
                {
                    if (++blastwall_var5[k] != 0 && blastwall_var5[k] < 9)
                    {
                        AncillaAdd_BlastWallFireball(0x32, 10, k * 4);
                    }
                    if (blastwall_var5[k] == 11)
                    {
                        blastwall_var5[k] = 0;
                        blastwall_var6[k] = 0;
                    }
                    else
                    {
                        blastwall_var6[k] = 3;
                    }
                }
            }
            else if ((k ^= 1) >= 0 && blastwall_var5[k] == 6 && blastwall_var6[k] == 2 && (byte)(ancilla_item_to_link[0] + 1) < 7)
            {
                ancilla_item_to_link[0]++;
                blastwall_var5[k] = 1;
                blastwall_var6[k] = 3;
                for (int i = 3; i >= 0; i--)
                {
                    sbyte[] arr = { 0, 0 };
                    int j = blastwall_var7 < 4 ? 1 : 0;
                    arr[j] = (sbyte)((i & 2) != 0 ? -13 : 13);
                    j = k * 4 + i;
                    blastwall_var10[j] += (ushort)arr[0];
                    blastwall_var11[j] += (ushort)arr[1];
                    ushort x = (ushort)(blastwall_var11[j] - BG2HOFS_copy2);
                    if (x < 256)
                        sound_effect_1 = (byte)(kBombos_Sfx[x >> 5] | 0xc);
                }
            }
        }

        if (blastwall_var5[ancilla_K[0]] != 0)
        {
            int i = (ancilla_K[0] == 1) ? 7 : 3;
            do
            {
                AncillaDraw_BlastWallBlast(ancilla_K[0], blastwall_var11[i], blastwall_var10[i]);
            } while ((--i & 3) != 3);
        }
        if (ancilla_item_to_link[0] == 6)
        {
            if (blastwall_var5[0] == 0 && blastwall_var5[1] == 0)
            {
                ancilla_type[0] = 0;
                ancilla_type[1] = 0;
                flag_custom_spell_anim_active = 0;
            }
        }
    }

    public static void AncillaDraw_BlastWallBlast(int k, int x, int y)  // 88a756
    {
        oam_priority_value = 0x3000;
        if (sort_sprites_setting != 0)
            Sprite.Oam_AllocateFromRegionD(0x18);
        else
            Sprite.Oam_AllocateFromRegionA(0x18);
        int oam = Oam.GetOamCurPtr();
        int i = blastwall_var5[k];
        AncillaDraw_Explosion(oam, kBomb_Draw_Tab0[i] * 6, 0, kBomb_Draw_Tab2[i], 0x32,
            x - BG2HOFS_copy2, y - BG2VOFS_copy2);
    }

    private static readonly byte[] kAncilla_JumpSplash_Char = { 0xac, 0xae };

    public static void Ancilla15_JumpSplash(int k)  // 88a80f
    {
        if (submodule_index == 0)
        {
            if (Sign8(--ancilla_aux_timer[k]))
            {
                ancilla_aux_timer[k] = 0;
                ancilla_item_to_link[k] = 1;
            }
            if (ancilla_item_to_link[k] != 0)
            {
                ancilla_x_vel[k] = ancilla_y_vel[k] = (byte)(ancilla_y_vel[k] - 4);
                if (ancilla_y_vel[k] < 232)
                {
                    ancilla_type[k] = 0;
                    if ((link_is_bunny_mirror != 0 || link_player_handler_state == kPlayerState_Swimming) && link_is_in_deep_water != 0)
                        Player.CheckAbilityToSwim();
                    return;
                }
                Ancilla_MoveX(k);
                Ancilla_MoveY(k);
            }
        }
        Point16U pt;
        Ancilla_PrepOamCoord(k, out pt);
        int oam = Oam.GetOamCurPtr();
        int ax = Ancilla_GetX(k);
        int x8 = link_x_coord * 2 - ax - BG2HOFS_copy2;
        int x6 = ax + 12 - BG2HOFS_copy2;
        int j = ancilla_item_to_link[k];
        byte flags = 0;
        for (int i = 0; i < 2; i++)
        {
            Ancilla_SetOam(oam, pt.x, pt.y, kAncilla_JumpSplash_Char[j], (byte)(0x24 | flags), 2);
            oam = Ancilla_AllocateOamFromCustomRegion(oam + 4);
            pt.x = (ushort)x8;
            flags = 0x40;
        }
        Ancilla_SetOam(oam, (ushort)x6, pt.y, 0xc0, 0x24, (byte)((j == 1) ? 1 : 2));
    }

    private static readonly byte[] kAncilla_HitStars_Char = { 0x90, 0x91 };

    public static void Ancilla16_HitStars(int k)  // 88a8e5
    {
        if (!Sign8(--ancilla_arr3[k]))
            return;

        ancilla_arr3[k] = 0;
        if (submodule_index == 0)
        {
            if (Sign8(--ancilla_aux_timer[k]))
            {
                ancilla_aux_timer[k] = 0;
                ancilla_item_to_link[k] = 1;
            }
            if (ancilla_item_to_link[k] != 0)
            {
                ancilla_x_vel[k] = (ancilla_y_vel[k] -= 4);
                if (ancilla_y_vel[k] < 232)
                {
                    ancilla_type[k] = 0;
                    return;
                }
                Ancilla_MoveY(k);
                Ancilla_MoveX(k);
            }
        }
        Point16U info;
        Ancilla_PrepOamCoord(k, out info);

        ushort ax = Ancilla_GetX(k);
        ushort tt = (ushort)(ancilla_B[k] << 8 | ancilla_A[k]);

        ushort r8 = (ushort)(2 * tt - ax - 8 - BG2HOFS_copy2);

        if (ancilla_step[k] == 2)
            Ancilla_AllocateOamFromRegion_B_or_E(8);

        int oam = Oam.GetOamCurPtr();
        ushort x = info.x, y = info.y;
        byte flags = 0;
        for (int i = 1; i >= 0; i--)
        {
            Ancilla_SetOam(oam, x, y,
                           kAncilla_HitStars_Char[ancilla_item_to_link[k]],
                           (byte)((oam_priority_value >> 8) | 4 | flags), 0);
            flags = 0x40;
            x = (ushort)(x & 0xff00 | (byte)r8);  // BYTE(x) = r8
            oam = HitStars_UpdateOamBufferPosition(oam + 4);
        }
    }

    private static readonly sbyte[] kShovelDirt_XY = { 18, -13, -9, 4, 18, 13, -9, -11 };
    private static readonly sbyte[] kShovelDirt_Char = { 0x40, 0x50 };

    public static void Ancilla17_ShovelDirt(int k)  // 88a9a9
    {
        Point16U pt;
        Ancilla_PrepOamCoord(k, out pt);
        int oam = Oam.GetOamCurPtr();
        if (ancilla_timer[k] == 0)
        {
            ancilla_timer[k] = 8;
            if (++ancilla_item_to_link[k] == 2)
            {
                ancilla_type[k] = 0;
                return;
            }
        }
        int b = ancilla_item_to_link[k];
        int j = b + ((link_direction_facing == 4) ? 0 : 2);
        pt.x += (ushort)kShovelDirt_XY[j * 2 + 1];
        pt.y += (ushort)kShovelDirt_XY[j * 2 + 0];
        for (int i = 0; i < 2; i++)
        {
            Ancilla_SetOam(oam, (ushort)(pt.x + i * 8), pt.y, (byte)(kShovelDirt_Char[b] + i), (byte)(4 | (oam_priority_value >> 8)), 0);
            oam = Ancilla_AllocateOamFromCustomRegion(oam + 4);
        }
    }

    private static readonly byte[] kBlastWallFireball_Char = { 0x9d, 0x9c, 0x8d };

    public static void Ancilla32_BlastWallFireball(int k)  // 88aa35
    {
        if (submodule_index == 0)
        {
            ancilla_item_to_link[k] += 2;
            ancilla_y_vel[k] += ancilla_item_to_link[k];
            Ancilla_MoveY(k);
            Ancilla_MoveX(k);
            if (Sign8(--blastwall_var12[k]))
            {
                ancilla_type[k] = 0;
                return;
            }
        }

        if (sort_sprites_setting != 0)
            Sprite.Oam_AllocateFromRegionD(4);
        else
            Sprite.Oam_AllocateFromRegionA(4);

        Point16U pt;
        Ancilla_PrepOamCoord(k, out pt);
        Ancilla_SetOam(Oam.GetOamCurPtr(), pt.x, pt.y, kBlastWallFireball_Char[(blastwall_var12[k] & 8) != 0 ? 0 : (blastwall_var12[k] & 4) != 0 ? 1 : 2], 0x22, 0);
    }

    public static void Ancilla18_EtherSpell(int k)  // 88aaa0
    {
        if (submodule_index != 0)
            return;

        if (ancilla_step[k] != 0)
        {
            byte flag;

            if (step_counter_for_spin_attack == 0)
            {
                flag = (byte)((++ancilla_arr4[k] & 4) == 0 ? 1 : 0);
            }
            else
            {
                flag = (byte)(step_counter_for_spin_attack == 11 ? 1 : 0);
            }
            if (flag != 0)
            {
                Palette_ElectroThemedGear();
                Filter_Majorly_Whiten_Bg();
            }
            else
            {
                LoadActualGearPalettes();
                Palette_Restore_BG_From_Flash();
            }
        }

        if (ancilla_step[k] == 2)
        {
            if (Sign8(--ancilla_aux_timer[k]))
            {
                ancilla_aux_timer[k] = 2;
                if (++ancilla_item_to_link[k] == 2)
                {
                    ancilla_item_to_link[k]--;
                    ancilla_x_vel[k] = 16;
                    ancilla_step[k] = 3;
                }
            }
            ancilla_x_vel[k] += 1;
            EtherSpell_HandleRadialSpin(k);
            return;
        }
        else
        {
            if (Sign8(--ancilla_aux_timer[k]))
            {
                ancilla_aux_timer[k] = 2;
                ancilla_item_to_link[k] ^= 1;
            }
            if (ancilla_step[k] == 0)
            {
                EtherSpell_HandleLightningStroke(k);
            }
            else if (ancilla_step[k] == 1)
            {
                EtherSpell_HandleOrbPulse(k);
            }
            else if (ancilla_step[k] == 3)
            {
                EtherSpell_HandleRadialSpin(k);
            }
            else if (ancilla_step[k] == 4)
            {
                if (--ether_var1 == 0)
                    ancilla_step[k] = 5;
                EtherSpell_HandleRadialSpin(k);
            }
            else
            {
                byte vel = (byte)(ancilla_x_vel[k] + 0x10);
                if (Sign8(vel)) vel = 0x7f;
                ancilla_x_vel[k] = vel;
                EtherSpell_HandleRadialSpin(k);
            }
        }
    }

    public static void EtherSpell_HandleLightningStroke(int k)  // 88ab63
    {
        Ancilla_MoveY(k);
        ushort y = Ancilla_GetY(k);

        if ((byte)ether_y_adjusted != (y & 0xf0))
        {
            ether_y_adjusted = (ushort)(ether_y_adjusted & 0xff00 | (y & 0xf0));  // BYTE(ether_y_adjusted) = y & 0xf0
            ancilla_arr25[k]++;
        }
        if (y < 0xe000 && ether_y2 < 0xe000 && ether_y2 <= y)
        {
            ancilla_step[k] = 1;
        }
        AncillaDraw_EtherBlitz(k);
    }

    public static void EtherSpell_HandleOrbPulse(int k)  // 88aba7
    {
        if (!Sign8(ancilla_arr25[k]))
        {
            if (!Sign8(--ancilla_arr3[k]))
            {
                AncillaDraw_EtherBlitz(k);
                return;
            }
            ancilla_arr3[k] = 3;
            if (!Sign8(--ancilla_arr25[k]))
            {
                AncillaDraw_EtherBlitz(k);
                return;
            }
            ancilla_arr3[k] = 9;
        }
        if (Sign8(--ancilla_arr3[k]))
        {
            ancilla_step[k] = 2;
            ancilla_y_vel[k] = 0;
            ancilla_x_vel[k] = 16;
            ancilla_item_to_link[k] = 0;
            ancilla_aux_timer[k] = 2;
            if (step_counter_for_spin_attack != 0)
                Medallion_CheckSpriteDamage(k);
        }
        AncillaDraw_EtherOrb(k, Oam.GetOamCurPtr());
    }

    public static void EtherSpell_HandleRadialSpin(int k)  // 88abef
    {
        if (ancilla_step[k] == 4)
        {
            if ((frame_counter & 7) == 0)
                sound_effect_2 = 0x2a;
            else if ((frame_counter & 7) == 4)
                sound_effect_2 = 0xaa;
            else if ((frame_counter & 7) == 7)
                sound_effect_2 = 0x6a;
        }
        else
        {
            ancilla_x_lo[k] = ether_var2;
            ancilla_x_hi[k] = 0;
            Ancilla_MoveX(k);
            ether_var2 = ancilla_x_lo[k];
            if (ether_var2 == 0x40)
                ancilla_step[k] = 4;
        }

        byte sb = ancilla_step[k];
        byte sa = ancilla_item_to_link[k];
        int oam = Oam.GetOamCurPtr();
        for (int i = 7; i >= 0; i--)
        {
            if (sb != 2 && sb != 5)
            {
                ether_arr1[i] = (byte)((ether_arr1[i] + 1) & 0x3f);
            }
            AncillaRadialProjection arp = Ancilla_GetRadialProjection(ether_arr1[i], ether_var2);
            if (sb != 2)
                oam = AncillaDraw_EtherBlitzBall(oam, arp, sa);
            else
                oam = AncillaDraw_EtherBlitzSegment(oam, arp, sa, i);
        }
        if (ether_var2 < 0xf0)
        {
            int oam2 = Oam.GetOamCurPtr();
            for (int i = 0; i != 8; i++)
            {
                if (g_ram[oam2 + i * 4 + 1] != 0xf0)
                    return;
            }
        }
        ancilla_type[k] = 0;
        load_chr_halfslot_even_odd = 1;
        byte_7E0324 = 0;
        state_for_spin_attack = 0;
        step_counter_for_spin_attack = 0;
        link_cant_change_direction = 0;
        flag_unk1 = 0;

        MedallionOpensEntrance(1);   // port: Misery Mire opens with Ether (or the medallion a mod set)

        if (link_player_handler_state != kPlayerState_ReceivingEther)
        {
            link_player_handler_state = kPlayerState_Ground;
            link_delay_timer_spin_attack = 0;
            button_mask_b_y = button_b_frames != 0 ? (byte)(joypad1H_last & 0x80) : (byte)0;
        }
        link_speed_setting = 0;
        byte_7E0325 = 0;
        LoadActualGearPalettes();
        Palette_Restore_BG_And_HUD();
    }

    private static readonly byte[] kEther_BlitzOrb_Char = { 0x48, 0x48, 0x4a, 0x4a, 0x4c, 0x4c, 0x4e, 0x4e };
    private static readonly byte[] kEther_BlitzOrb_Flags = { 0x3c, 0x7c, 0x3c, 0x7c, 0x3c, 0x7c, 0x3c, 0x7c };
    private static readonly byte[] kEther_BlitzSegment_Char = { 0x40, 0x42, 0x44, 0x46 };
    private static readonly byte[] kEther_BlitzBall_Char = { 0x68, 0x6a };

    public static int AncillaDraw_EtherBlitzBall(int oam, in AncillaRadialProjection arp, int s)  // 88aced
    {
        int x = (arp.r6 != 0 ? -arp.r4 : arp.r4) + ether_x2 - 8 - BG2HOFS_copy2;
        int y = (arp.r2 != 0 ? -arp.r0 : arp.r0) + ether_y3 - 8 - BG2VOFS_copy2;
        Ancilla_SetOam(oam, (ushort)x, (ushort)y, kEther_BlitzBall_Char[s], 0x3c, 2);
        return Ancilla_AllocateOamFromCustomRegion(oam + 4);
    }

    private static readonly sbyte[] kEther_SpllittingBlitzSegment_X = { -8, -16, -24, -16, -8, 0, 8, -16, -8, -16, -24, -16, -8, 0, 8, 0 };
    private static readonly sbyte[] kEther_SpllittingBlitzSegment_Y = { 8, 0, -8, -16, -24, -16, -8, -16, 8, 0, -8, -16, -24, -16, -8, 0 };
    private static readonly byte[] kEther_SpllittingBlitzSegment_Char = {
        0x40, 0x42, 0x66, 0x64, 0x62, 0x60, 0x64, 0x66, 0x42, 0x40, 0x66, 0x64, 0x60, 0x62, 0x64, 0x66,
        0x68, 0x42, 0x68, 0x64, 0x68, 0x60, 0x68, 0x64, 0x68, 0x40, 0x68, 0x66, 0x68, 0x62, 0x68, 0x64,
    };
    private static readonly byte[] kEther_SpllittingBlitzSegment_Flags = {
        0x3c, 0x3c, 0xfc, 0xfc, 0x3c, 0x3c, 0xbc, 0xbc, 0x3c, 0x3c, 0x3c, 0x3c, 0x3c, 0x3c, 0x7c, 0x7c,
        0x3c, 0x7c, 0x3c, 0x3c, 0x3c, 0xbc, 0x3c, 0x7c, 0x3c, 0x7c, 0x3c, 0xfc, 0x3c, 0xbc, 0x3c, 0xbc,
    };

    public static int AncillaDraw_EtherBlitzSegment(int oam, in AncillaRadialProjection arp, int s, int k)  // 88adc9
    {
        int x = (arp.r6 != 0 ? -arp.r4 : arp.r4);
        int y = (arp.r2 != 0 ? -arp.r0 : arp.r0);
        int t = s * 8 + k;
        Ancilla_SetOam(oam, (ushort)(x + ether_x2 - 8 - BG2HOFS_copy2), (ushort)(y + ether_y3 - 8 - BG2VOFS_copy2),
                       kEther_SpllittingBlitzSegment_Char[t * 2], kEther_SpllittingBlitzSegment_Flags[t * 2], 2);
        Ancilla_SetOam(oam + 4,
            (ushort)(x + ether_x2 + kEther_SpllittingBlitzSegment_X[t] - BG2HOFS_copy2),
            (ushort)(y + ether_y3 + kEther_SpllittingBlitzSegment_Y[t] - BG2VOFS_copy2),
            kEther_SpllittingBlitzSegment_Char[t * 2 + 1],
            kEther_SpllittingBlitzSegment_Flags[t * 2 + 1], 2);
        return Ancilla_AllocateOamFromCustomRegion(oam + 8);
    }

    public static void AncillaDraw_EtherBlitz(int k)  // 88ae87
    {
        Point16U info;
        Ancilla_PrepOamCoord(k, out info);
        int oam = Oam.GetOamCurPtr();
        int t = ancilla_item_to_link[k];
        int i = ancilla_arr25[k];
        int m = 0;
        do
        {
            Ancilla_SetOam(oam, info.x, info.y,
                           kEther_BlitzSegment_Char[t * 2 + m],
                           (byte)(kEther_BlitzOrb_Flags[0] | (oam_priority_value >> 8)), 2);
            info.y -= 16;
            oam += 4;
            m ^= 1;
        } while (--i >= 0);
        if (ancilla_step[k] == 1)
            AncillaDraw_EtherOrb(k, oam);
    }

    public static void AncillaDraw_EtherOrb(int k, int oam)  // 88aedd
    {
        ushort y = (ushort)(ether_y - 1 - BG2VOFS_copy2);
        ushort x = (ushort)(ether_x - 8 - BG2HOFS_copy2);
        int t = ancilla_item_to_link[k] * 4;

        for (int i = 0; i < 4; i++)
        {
            Ancilla_SetOam(oam, x, y, kEther_BlitzOrb_Char[t + i], kEther_BlitzOrb_Flags[t + i], 2);
            oam += 4;
            oam = Ancilla_AllocateOamFromCustomRegion(oam);
            x += 16;
            if (i == 1)
            {
                x -= 32;
                y += 16;
            }
        }
    }

    private static ushort[] kEntranceTrigger_BaseY => VersionTables.Words("kEntranceTrigger_BaseY", kEntranceTrigger_BaseY_Own);
    private static readonly ushort[] kEntranceTrigger_BaseY_Own = { 0xd40, 0x210, 0xcfc, 0x100 };
    private static ushort[] kEntranceTrigger_BaseX => VersionTables.Words("kEntranceTrigger_BaseX", kEntranceTrigger_BaseX_Own);
    private static readonly ushort[] kEntranceTrigger_BaseX_Own = { 0xd80, 0xe68, 0x130, 0xf10 };
    private static readonly byte[] kEntranceTrigger_SizeY = { 11, 32, 16, 12 };
    private static byte[] kEntranceTrigger_SizeX => VersionTables.LowBytes("kEntranceTrigger_SizeX", kEntranceTrigger_SizeX_Own);
    private static readonly byte[] kEntranceTrigger_SizeX_Own = { 16, 16, 16, 16 };

    public static bool Ancilla_CheckForEntranceTrigger(int what)  // 88f844
    {
        return
            Abs16((ushort)(link_y_coord + 12 - kEntranceTrigger_BaseY[what])) < kEntranceTrigger_SizeY[what] &&
            Abs16((ushort)(link_x_coord + 8 - kEntranceTrigger_BaseX[what])) < kEntranceTrigger_SizeX[what];
    }

    public static bool Hookshot_CheckProximityToLink(int x, int y)  // 88f7dc
    {
        return Abs16((ushort)(link_y_coord - BG2VOFS_copy2 + 12 - y - 4)) < 12 &&
               Abs16((ushort)(link_x_coord - BG2HOFS_copy2 + 8 - x - 4)) < 12;
    }

    public static bool Hookshot_ShouldIEvenBotherWithTiles(int k)  // 88fa2d
    {
        ushort x = Ancilla_GetX(k), y = Ancilla_GetY(k);
        if (player_is_indoors == 0 && OpenWorld.Active)
            return x >= 0x1000 || y >= 0x1000;   // port: the open world: the tiles past the area are known (its edge is no wall)
        if (player_is_indoors == 0)
        {
            if ((ancilla_dir[k] & 2) == 0)
            {
                ushort t = (ushort)(y - Overworld.OffsetBaseY((byte)current_area_of_player >> 1));
                return (t < 4) || (t >= overworld_right_bottom_bound_for_scroll);
            }
            else
            {
                ushort t = (ushort)(x - Overworld.OffsetBaseX((byte)current_area_of_player >> 1));
                return (t < 6) || (t >= OwBigArea.BoundX(overworld_right_bottom_bound_for_scroll));   // port: an area as wide as it likes
            }
        }
        if (DungBigRoom.Active)
            return DungBigRoom.HookshotAtEdge(x, y, (ancilla_dir[k] & 2) == 0);   // port: a mod's big room: its edges
        if ((ancilla_dir[k] & 2) == 0)
        {
            return (y & 0x1ff) < 4 || (y & 0x1ff) >= 0x1e8 || (y & 0x200) != (link_y_coord & 0x200);
        }
        else
        {
            return (x & 0x1ff) < 4 || (x & 0x1ff) >= 0x1f0 || (x & 0x200) != (link_x_coord & 0x200);
        }
    }

    private static readonly byte[] kBombosBlasts_Tab = {
  0xb6, 0x5d, 0xa1, 0x30, 0x69, 0xb5, 0xa3, 0x24, 0x96, 0xac, 0x73, 0x5f, 0x92, 0x48, 0x52, 0x81,
  0x39, 0x95, 0x7f, 0x20, 0x88, 0x5d, 0x34, 0x98, 0xbc, 0xd2, 0x51, 0x77, 0xa2, 0x47, 0x94, 0xb2,
  0x34, 0xda, 0x30, 0x62, 0x9f, 0x76, 0x51, 0x46, 0x98, 0x5c, 0x9b, 0x61, 0x58, 0x95, 0x4c, 0xba,
  0x7e, 0xcb, 0x12, 0xd0, 0x70, 0xa6, 0x46, 0xbf, 0x40, 0x50, 0x7e, 0x8c, 0x2d, 0x61, 0xac, 0x88,
  0x20, 0x6a, 0x72, 0x5f, 0xd2, 0x28, 0x52, 0x80,
};

    private static readonly byte[] kQuake_Tab1 = {0x17, 0x16, 0x17, 0x16, 0x10};

    private static readonly byte[] kQuakeDrawGroundBolts_Char = { 0x40, 0x42, 0x44, 0x46, 0x48, 0x4a, 0x4c, 0x4e, 0x60, 0x62, 0x64, 0x66, 0x68, 0x6a, 0x63 };

    private static readonly QuakeItem[] kQuakeItems = {
    new(0, -16, 0x00),
    new(0, -16, 0x01),
    new(0, -16, 0x02),
    new(0, -16, 0x03),
    new(0, -16, 0x43),
    new(0, -16, 0x42),
    new(0, -16, 0x41),
    new(0, -16, 0x40),
    new(0, -16, 0x40), new(14, -8, 0x84),
    new(29, -8, 0x44), new(13, -7, 0x84),
    new(31, -7, 0x44), new(47, -4, 0x84),
    new(49, -11, 0x06), new(63, -5, 0x44), new(47, -4, 0x84),
    new(36, -17, 0x08), new(49, -11, 0x06), new(63, -5, 0x44), new(78, 4, 0x08),
    new(22, -31, 0x08), new(36, -17, 0x08), new(78, 4, 0x08), new(93, 20, 0x08),
    new(7, -46, 0x08), new(23, -45, 0x48), new(22, -31, 0x08), new(93, 20, 0x08), new(93, 36, 0x48),
    new(-7, -61, 0x08), new(37, -59, 0x48), new(7, -46, 0x08), new(23, -45, 0x48), new(93, 36, 0x48), new(93, 52, 0x08),
    new(-22, -75, 0x08), new(47, -74, 0x01), new(-8, -61, 0x08), new(36, -60, 0x48), new(93, 52, 0x08), new(108, 67, 0x08),
    new(-37, -90, 0x08), new(-22, -75, 0x08), new(47, -74, 0x01), new(59, -62, 0x81), new(108, 67, 0x08), new(121, 80, 0x08),
    new(-44, -104, 0xc9), new(-37, -90, 0x08), new(73, -74, 0x48), new(59, -62, 0x81), new(121, 80, 0x08),
    new(-44, -120, 0x09), new(-44, -104, 0xc9), new(87, -89, 0x48), new(73, -74, 0x48),
    new(-44, -120, 0x09), new(102, -104, 0x48), new(87, -89, 0x48),
    new(102, -104, 0x48), new(87, -89, 0x48),
    new(112, -116, 0x48), new(102, -104, 0x48),
    new(112, -116, 0x48),
    new(-13, -16, 0x00),
    new(-13, -16, 0x01),
    new(-13, -16, 0x02),
    new(-13, -16, 0x03),
    new(-11, -16, 0x43),
    new(-11, -16, 0x42),
    new(-11, -16, 0x41),
    new(-11, -16, 0x40), new(-24, -10, 0x04),
    new(-38, -18, 0x08), new(-24, -10, 0x04), new(-40, -7, 0xc4),
    new(-45, -33, 0xc9), new(-38, -18, 0x08), new(-57, -7, 0x04), new(-40, -7, 0xc4),
    new(-48, -45, 0x07), new(-45, -33, 0xc9), new(-57, -7, 0x04), new(-71, 2, 0x48),
    new(-48, -45, 0x06), new(-71, 2, 0x48), new(-70, 18, 0x08),
    new(-48, -45, 0x05), new(-70, 18, 0x08), new(-56, 33, 0x08),
    new(-48, -45, 0x07), new(-54, 34, 0x08), new(-54, 49, 0x88),
    new(-48, -45, 0x06), new(-54, 49, 0x88), new(-69, 64, 0x88),
    new(-48, -45, 0x07), new(-69, 64, 0x88), new(-85, 73, 0xc4),
    new(-48, -45, 0x05), new(-101, 73, 0x04), new(-85, 73, 0xc4),
    new(-60, -53, 0x08), new(-48, -45, 0x06), new(-101, 73, 0x04), new(-116, 77, 0xc4),
    new(-75, -67, 0x08), new(-60, -53, 0x08), new(-128, 76, 0x04), new(-116, 77, 0xc4),
    new(-90, -82, 0x08), new(-75, -67, 0x08), new(-128, 76, 0x04),
    new(-105, -97, 0x08), new(-90, -82, 0x08),
    new(-120, -111, 0x08), new(-105, -97, 0x08),
    new(-120, -111, 0x08),
    new(0, -5, 0x0a),
    new(0, -5, 0x0b),
    new(2, -3, 0x0c),
    new(1, -3, 0x0d),
    new(0, -3, 0x8d),
    new(1, -3, 0x8c),
    new(1, -3, 0x8b),
    new(1, -3, 0x8a), new(-6, 12, 0x89),
    new(-6, 12, 0x89), new(-10, 28, 0xc9),
    new(-10, 28, 0x49), new(-8, 44, 0x89),
    new(-8, 44, 0x89), new(-10, 56, 0x02),
    new(-10, 56, 0x02), new(-23, 70, 0x48), new(5, 70, 0x08),
    new(-23, 70, 0x48), new(5, 70, 0x08), new(-38, 85, 0x48), new(19, 85, 0x08),
    new(-38, 85, 0x48), new(19, 85, 0x08), new(-52, 99, 0x48), new(33, 101, 0x08),
    new(-52, 99, 0x48), new(33, 101, 0x08), new(-66, 113, 0x48), new(47, 115, 0x08),
    new(-66, 113, 0x48), new(47, 115, 0x08),
    };

    private static readonly byte[] kQuakeItemPos = {
  0, 1, 2, 3, 4, 5, 6, 7, 8, 10, 12, 14, 17, 21, 25, 30,
  36, 42, 48, 53, 57, 60, 62, 64, 65, 66, 67, 68, 69, 70, 71, 72, 74, 77, 81, 85, 88, 91, 94, 97, 100, 103, 107, 111, 114, 116, 118, 119, 120, 121, 122, 123, 124, 125, 126, 128, 130, 132, 134, 137, 141, 145, 149, 151
};

    private static readonly QuakeItem[] kQuakeItems2 = {
    new(-96, 112, 0x20),
    new(-96, 112, 0x21),
    new(-96, 112, 0x66),
    new(-96, 112, 0x22),
    new(-96, 112, 0x23),
    new(-96, 112, 0x63),
    new(-96, 112, 0x62),
    new(-96, 112, 0x26),
    new(-96, 112, 0x27), new(-86, 124, 0x28),
    new(-86, 124, 0x28), new(-72, -117, 0x28),
    new(-72, -117, 0x28), new(-59, -102, 0xa1),
    new(-59, -102, 0xa1), new(-44, -116, 0x68),
    new(-44, -116, 0x68), new(-29, 126, 0x68),
    new(-29, 126, 0x68),
    new(-19, 125, 0xc5),
    new(-112, 96, 0x2a),
    new(-112, 96, 0x2b),
    new(-112, 96, 0x2c),
    new(-112, 96, 0x2d),
    new(-119, 82, 0x29), new(-112, 96, 0x2a),
    new(-123, 66, 0xe9), new(-119, 82, 0x29),
    new(-121, 50, 0x29), new(-123, 66, 0xe9),
    new(126, 34, 0x28), new(-115, 34, 0x68), new(-121, 50, 0x29),
    new(-106, 18, 0xa9), new(111, 19, 0x28), new(126, 34, 0x28), new(-115, 34, 0x68),
    new(-100, 2, 0x68), new(102, 4, 0xe9), new(-106, 18, 0xa9), new(111, 19, 0x28),
    new(-91, -14, 0xa9), new(95, -11, 0x28), new(-100, 2, 0x68), new(102, 4, 0xe9),
    new(96, 112, 0x60),
    new(96, 112, 0x61),
    new(96, 112, 0x26),
    new(96, 112, 0x62),
    new(96, 112, 0x63),
    new(96, 112, 0x23),
    new(96, 112, 0x22),
    new(96, 112, 0x66),
    new(85, 111, 0xe8), new(96, 112, 0x67),
    new(70, 104, 0x24), new(85, 111, 0xe8),
    new(70, 104, 0x24), new(54, 108, 0xe4),
    new(40, 100, 0x28), new(38, 107, 0x24), new(54, 108, 0xe4),
    new(25, 85, 0x28), new(40, 100, 0x28), new(38, 107, 0x24), new(22, 110, 0xe4),
    new(11, 70, 0x28), new(25, 85, 0x28), new(7, 108, 0x24), new(22, 110, 0xe4),
    new(11, 70, 0x28), new(7, 108, 0x24),
    new(112, 112, 0x2a),
    new(112, 112, 0x2b),
    new(112, 112, 0x2c),
    new(112, 112, 0x2d),
    new(112, 112, 0x2a), new(108, 125, 0x29),
    new(108, 125, 0x29), new(114, -116, 0x28),
    new(114, -116, 0x28), new(124, -100, 0x29),
    new(124, -100, 0x29), new(123, -84, 0xe9),
    new(123, -84, 0xe9), new(117, -74, 0xe4), new(-124, -69, 0x28),
    new(117, -74, 0xe4), new(-124, -69, 0x28), new(103, -67, 0x68), new(-110, -54, 0x28),
    new(103, -67, 0x68), new(-110, -54, 0x28), new(95, -52, 0x69), new(-102, -39, 0x29),
    new(95, -52, 0x69), new(-102, -39, 0x29), new(96, -36, 0xe9), new(-102, -24, 0xe9),
    new(96, -36, 0xe9), new(-102, -24, 0xe9),
    new(-123, -14, 0x29), new(-115, -14, 0x2e), new(49, -12, 0x28),
    };

    private static readonly byte[] kQuakeItemPos2 = {
  0, 1, 2, 3, 4, 5, 6, 7, 8, 10, 12, 14, 16, 18, 19, 20, 21, 22, 23, 24, 26, 28, 30, 33, 37, 41, 45, 46, 47, 48, 49, 50, 51, 52, 53, 55, 57, 59, 62, 66, 70, 72, 73, 74, 75, 76, 78, 80, 82, 84, 87, 91, 95, 99, 101, 104
};

    private readonly struct QuakeItem
    {
        public readonly sbyte x, y;
        public readonly byte f;
        public QuakeItem(int x, int y, int f) { this.x = (sbyte)x; this.y = (sbyte)y; this.f = (byte)f; }
    }

    public static void Ancilla19_BombosSpell(int k)  // 88b0ce
    {
        if (bombos_var4 == 0)
        {
            if (submodule_index == 0)
            {
                BombosSpell_ControlFireColumns(k);
                return;
            }
            for (int i = 9; i >= 0; i--)
                AncillaDraw_BombosFireColumn(i);
        }
        else if (bombos_var4 != 2)
        {
            if (submodule_index == 0)
            {
                BombosSpell_FinishFireColumns(k);
                return;
            }
            for (int i = 9; i >= 0; i--)
                AncillaDraw_BombosFireColumn(i);
        }
        else
        {
            if (submodule_index == 0)
            {
                BombosSpell_ControlBlasting(k);
                return;
            }
            int i = ancilla_step[k];
            do
            {
                AncillaDraw_BombosBlast(i);
            } while (--i >= 0);
        }
    }

    public static void BombosSpell_ControlFireColumns(int k)  // 88b10a
    {
        byte sa = ancilla_item_to_link[k];
        byte sb = ancilla_step[k];

        int j = 0, i = sb;  // j is always assigned before use in the C
        do
        {
            if (bombos_arr2[i] == 13)
                continue;

            if (Sign8(--bombos_arr1[i]))
            {
                bombos_arr1[i] = 3;
                if (++bombos_arr2[i] == 13)
                    continue;

                if (bombos_arr2[i] == 2)
                {
                    if (sa != 0)
                        continue;

                    // pushed x
                    if (sb == 9)
                    {
                        for (j = 9; j >= 0; j--)
                        {
                            if (bombos_arr2[j] == 13)
                            {
                                bombos_arr2[j] = 0;
                                goto exit_loop;
                            }
                        }
                    }
                    sb = (byte)(j = (sb + 1) != 10 ? sb + 1 : 9);
                exit_loop:
                    bombos_var1 = (byte)((bombos_var1 + 3 >= 207) ? 207 : bombos_var1 + 3);
                    bombos_arr7[0] += 6;
                    AncillaRadialProjection arp = Ancilla_GetRadialProjection((byte)(bombos_arr7[0] & 0x3f), bombos_var1);
                    int x = (arp.r6 != 0 ? -arp.r4 : arp.r4) + bombos_x_coord2[0];
                    int y = (arp.r2 != 0 ? -arp.r0 : arp.r0) + bombos_y_coord2[0];
                    bombos_x_lo[j] = (byte)x;
                    bombos_x_hi[j] = (byte)(x >> 8);
                    bombos_y_lo[j] = (byte)y;
                    bombos_y_hi[j] = (byte)(y >> 8);

                    ushort t = (ushort)(x - BG2HOFS_copy2 + 8);
                    if (t < 256)
                        sound_effect_1 = (byte)(kBombos_Sfx[t >> 5] | 0x2a);
                }
            }
            AncillaDraw_BombosFireColumn(i);

        } while (--i >= 0);
        if (bombos_arr7[0] >= 0x80)
            bombos_var4 = 1;
        ancilla_step[k] = sb;
    }

    public static void BombosSpell_FinishFireColumns(int kk)  // 88b236
    {
        int k = ancilla_step[kk];
        do
        {
            if (Sign8(--bombos_arr1[k]))
            {
                bombos_arr1[k] = 3;
                if (++bombos_arr2[k] >= 13)
                    bombos_arr2[k] = 13;
            }
            AncillaDraw_BombosFireColumn(k);
        } while (--k >= 0);
        for (k = 9; k >= 0; k--)
        {
            if (bombos_arr2[k] != 13)
                return;
        }
        bombos_var4 = 2;
        Medallion_CheckSpriteDamage(kk);
        ancilla_step[kk] = 0;
    }

    private static readonly sbyte[] kBombosSpell_FireColumn_X = {
         0, -1, -1,  0, 0, -1,  0, 0, -1, 0, 0, -1, 0, 0, -1, 0,
         0,  0,  0,  0, 0,  0,  0, 0,  0, 0, 0,  0, 0, 0,  0, 0,
        -1,  1, -1, -1, 2, -1, -1,
    };
    private static readonly sbyte[] kBombosSpell_FireColumn_Y = {
         0,  -1, -1,  0,  -4, -1,   0,  -8, -1,   0, -12, -1,   0, -16,  -1,   0,
        -4, -20,  0, -8, -24,  0, -12, -28,  0, -16, -32,  0, -16, -32, -18, -34,
        -1, -35, -1, -1, -36, -1,  -1,
    };
    private static readonly byte[] kBombosSpell_FireColumn_Flags = {
        0x3c, 0xff, 0xff, 0x3c, 0x3c, 0xff, 0x3c, 0x3c, 0xff, 0x7c, 0x7c, 0xff, 0x3c, 0x7c, 0xff, 0x3c,
        0x3c, 0x3c, 0xbc, 0x3c, 0x3c, 0x7c, 0x3c, 0x3c, 0x3c, 0x3c, 0x7c, 0x3c, 0x3c, 0x3c, 0x3c, 0x3c,
        0xff, 0x3c, 0xff, 0xff, 0x3c, 0xff, 0xff,
    };
    private static readonly byte[] kBombosSpell_FireColumn_Char = {
        0x40, 0xff, 0xff, 0x42, 0x44, 0xff, 0x42, 0x44, 0xff, 0x42, 0x44, 0xff, 0x42, 0x44, 0xff, 0x40,
        0x46, 0x44, 0x4a, 0x4a, 0x48, 0x4c, 0x4c, 0x4a, 0x4e, 0x4c, 0x4a, 0x4e, 0x6a, 0x4c, 0x4e, 0x68,
        0xff, 0x6a, 0xff, 0xff, 0x4e, 0xff, 0xff,
    };

    public static void AncillaDraw_BombosFireColumn(int kk)  // 88b373
    {
        Ancilla_AllocateOamFromRegion_A_or_D_or_F(kk, 0x10);
        int oam = Oam.GetOamCurPtr();
        for (int i = 0; i < 1; i++)
        {
            int k = bombos_arr2[kk];
            if (k == 13)
                continue;
            k = k * 3 + 2;
            for (int j = 0; j < 3; j++, k--)
            {
                if (kBombosSpell_FireColumn_Char[k] != 0xff)
                {
                    ushort x = (ushort)(bombos_x_lo[kk] | bombos_x_hi[kk] << 8);
                    ushort y = (ushort)(bombos_y_lo[kk] | bombos_y_hi[kk] << 8);
                    y += (ushort)(kBombosSpell_FireColumn_Y[k] - BG2VOFS_copy2);
                    x += (ushort)(kBombosSpell_FireColumn_X[k] - BG2HOFS_copy2);
                    Ancilla_SetOam(oam, x, y,
                                   kBombosSpell_FireColumn_Char[k],
                                   kBombosSpell_FireColumn_Flags[k], 2);
                    oam += 4;
                }
                oam = Ancilla_AllocateOamFromCustomRegion(oam);
            }
        }
    }

    // Port: the end of a medallion's spell (0 Bombos, 1 Ether, 2 Quake) next to Misery Mire's or Turtle Rock's
    // entrance opens it when it is that entrance's medallion: Ether and Quake in the game (Ancilla18_EtherSpell,
    // Ancilla1C_QuakeSpell), or the ones mods set (GameHost.World.MireMedallion / TurtleRockMedallion).
    private static void MedallionOpensEntrance(int medallion)
    {
        if (medallion == (GameHost.World.MireMedallion >= 0 ? GameHost.World.MireMedallion : 1) &&
            (byte)overworld_screen_index == 0x70 && (save_ow_event_info[0x70] & 0x20) == 0 && Ancilla_CheckForEntranceTrigger(2))
        {
            trigger_special_entrance = 3;
            subsubmodule_index = 0;
            g_ram[0xc8] = 0;  // BYTE(R16)
        }
        if (medallion == (GameHost.World.TurtleRockMedallion >= 0 ? GameHost.World.TurtleRockMedallion : 2) &&
            (byte)overworld_screen_index == 0x47 && (save_ow_event_info[0x47] & 0x20) == 0 && Ancilla_CheckForEntranceTrigger(3))
        {
            trigger_special_entrance = 4;
            subsubmodule_index = 0;
            g_ram[0xc8] = 0;  // BYTE(R16)
        }
    }

    public static void BombosSpell_ControlBlasting(int kk)  // 88b40d
    {
        int k = ancilla_step[kk], sb = k;
        for (; k >= 0; k--)
        {
            if (bombos_arr3[k] != 8 && Sign8(--bombos_arr4[k]))
            {
                bombos_arr4[k] = 3;
                if (++bombos_arr3[k] == 1 && bombos_var2 == 0)
                {
                    int j = sb;
                    if (j != 15)
                    {
                        j = ++sb;
                    }
                    else
                    {
                        for (; j >= 0 && bombos_arr3[j] != 8; j--) { }
                    }
                    bombos_arr3[j] = 0;
                    bombos_arr4[j] = 3;

                    ushort y = kBombosBlasts_Tab[frame_counter & 0x3f];
                    ushort x = kBombosBlasts_Tab[(frame_counter & 0x3f) + 3];
                    bombos_y_coord[j] = (ushort)(y + BG2VOFS_copy2);
                    bombos_x_coord[j] = (ushort)(x + BG2HOFS_copy2);

                    sound_effect_1 = (byte)(0xc | kBombos_Sfx[bombos_x_coord[j] >> 5 & 7]);
                }
            }
            AncillaDraw_BombosBlast(k);
        }

        for (int j = 15; j >= 0; j--)
        {
            if (bombos_arr3[j] != 8)
            {
                ancilla_step[kk] = (byte)sb;
                goto getout;
            }
        }
        ancilla_type[kk] = 0;
        load_chr_halfslot_even_odd = 1;
        byte_7E0324 = 0;
        state_for_spin_attack = 0;
        step_counter_for_spin_attack = 0;
        link_cant_change_direction = 0;
        flag_unk1 = 0;
        if (GameHost.World.MireMedallion >= 0 || GameHost.World.TurtleRockMedallion >= 0)
            MedallionOpensEntrance(0);   // port: an entrance a mod opens with Bombos
        if (link_player_handler_state != kPlayerState_ReceivingBombos)
        {
            link_player_handler_state = kPlayerState_Ground;
            link_delay_timer_spin_attack = 0;
            button_mask_b_y = button_b_frames != 0 ? (byte)(joypad1H_last & 0x80) : (byte)0;
        }
        link_speed_setting = 0;
        byte_7E0325 = 0;
    getout:
        if (--bombos_var3 == 0)
            bombos_var2 = bombos_var3 = 1;
    }

    private static readonly sbyte[] kBombosSpell_DrawBlast_X = {
         -8, -1,  -1, -1, -12, -4, -12, -4, -16, 0, -16, 0, -16, 0, -16, 0,
        -17,  1, -17,  1, -19,  3, -19,  3, -19, 3, -19, 3, -19, 3, -19, 3,
    };
    private static readonly sbyte[] kBombosSpell_DrawBlast_Y = {
         -8,  -1, -1, -1, -12, -12, -4, -4, -16, -16, 0, 0, -16, -16, 0, 0,
        -17, -17,  1,  1, -19, -19,  3,  3, -19, -19, 3, 3, -19, -19, 3, 3,
    };
    private static readonly byte[] kBombosSpell_DrawBlast_Flags = {
        0x3c, 0xff, 0xff, 0xff, 0x3c, 0x7c, 0xbc, 0xfc, 0x3c, 0x7c, 0xbc, 0xfc, 0x3c, 0x7c, 0xbc, 0xfc,
        0x3c, 0x7c, 0xbc, 0xfc, 0x3c, 0x7c, 0xbc, 0xfc, 0x3c, 0x7c, 0xbc, 0xfc, 0x3c, 0x7c, 0xbc, 0xfc,
    };
    private static readonly byte[] kBombosSpell_DrawBlast_Char = {
        0x60, 0xff, 0xff, 0xff, 0x62, 0x62, 0x62, 0x62, 0x64, 0x64, 0x64, 0x64, 0x66, 0x66, 0x66, 0x66,
        0x68, 0x68, 0x68, 0x68, 0x68, 0x68, 0x68, 0x68, 0x6a, 0x6a, 0x6a, 0x6a, 0x4e, 0x4e, 0x4e, 0x4e,
    };

    public static void AncillaDraw_BombosBlast(int k)  // 88b5e1
    {
        ushort x = bombos_x_coord[k];
        ushort y = bombos_y_coord[k];
        if (bombos_arr3[k] == 8)
            return;

        Ancilla_AllocateOamFromRegion_A_or_D_or_F(k, 0x10);
        int oam = Oam.GetOamCurPtr();

        int t = bombos_arr3[k] * 4 + 3;
        for (int j = 0; j < 4; j++, t--)
        {
            if (kBombosSpell_DrawBlast_Char[t] != 0xff)
            {
                Ancilla_SetOam(oam,
                  (ushort)(x + kBombosSpell_DrawBlast_X[t] - BG2HOFS_copy2),
                  (ushort)(y + kBombosSpell_DrawBlast_Y[t] - BG2VOFS_copy2),
                  kBombosSpell_DrawBlast_Char[t],
                  kBombosSpell_DrawBlast_Flags[t], 2);
                oam += 4;
            }
            oam = Ancilla_AllocateOamFromCustomRegion(oam);
        }
    }

    public static void Ancilla1C_QuakeSpell(int k)  // 88b66a
    {
        if (submodule_index != 0)
        {
            if (quake_arr2[4] != kQuake_Tab1[4])
                AncillaDraw_QuakeInitialBolts(k);
            return;
        }
        if (ancilla_step[k] != 2)
        {
            QuakeSpell_ShakeScreen(k);
            QuakeSpell_ControlBolts(k);
            QuakeSpell_SpreadBolts(k);
            return;
        }
        Medallion_CheckSpriteDamage(k);
        Prepare_ApplyRumbleToSprites();
        ancilla_type[k] = 0;
        link_player_handler_state = 0;
        load_chr_halfslot_even_odd = 1;
        byte_7E0324 = 0;
        state_for_spin_attack = 0;
        step_counter_for_spin_attack = 0;
        link_cant_change_direction = 0;
        link_delay_timer_spin_attack = 0;
        flag_unk1 = 0;
        bg1_x_offset = 0;
        bg1_y_offset = 0;
        MedallionOpensEntrance(2);   // port: Turtle Rock opens with Quake (or the medallion a mod set)
        button_mask_b_y = button_b_frames != 0 ? (byte)(joypad1H_last & 0x80) : (byte)0;
        link_speed_setting = 0;
        byte_7E0325 = 0;
    }

    public static void QuakeSpell_ShakeScreen(int k)  // 88b6f7
    {
        bg1_y_offset = quake_var3;
        quake_var3 = (ushort)-quake_var3;
        link_y_vel += (byte)bg1_y_offset;
    }

    public static void QuakeSpell_ControlBolts(int k)  // 88b718
    {
        quake_var4 = ancilla_step[k];
        int j = quake_var5;
        do
        {
            if (quake_arr2[j] == kQuake_Tab1[j])
                continue;

            if (Sign8(--quake_arr1[j]))
            {
                quake_arr1[j] = 1;
                if (++quake_arr2[j] == kQuake_Tab1[j])
                    continue;

                if (j == 0 && quake_arr2[j] == 2)
                {
                    Ancilla_Sfx2_Near(0xc);
                    quake_var5 = 1;
                }
                else if (j == 1 && quake_arr2[j] == 2)
                {
                    quake_var5 = 4;
                }
                else if (j == 4 && quake_arr2[j] == 7)
                {
                    quake_var4 = 1;
                }
            }
            AncillaDraw_QuakeInitialBolts(j);
        } while (--j >= 0);
        ancilla_step[k] = quake_var4;
    }

    private static readonly byte[] kQuakeDrawGroundBolts_Tab = { 0, 0x18, 0, 0x18, 0x2f };

    public static void AncillaDraw_QuakeInitialBolts(int k)  // 88b793
    {
        int t = quake_arr2[k] + kQuakeDrawGroundBolts_Tab[k];
        int oam = Oam.GetOamCurPtr();
        int idx = kQuakeItemPos[t], num = kQuakeItemPos[t + 1] - idx;
        int p = idx, pend = p + num;
        do
        {
            ushort x = (ushort)(kQuakeItems[p].x + quake_var2 - BG2HOFS_copy2);
            ushort y = (ushort)(kQuakeItems[p].y + quake_var1 - BG2VOFS_copy2);

            byte xval = g_ram[oam + 0], yval = 0xf0;
            if (x < 256 && y < 256)
            {
                xval = (byte)x;
                if (y < 0xf0)
                    yval = (byte)y;
            }
            Oam.SetOamPlain(oam, xval, yval, kQuakeDrawGroundBolts_Char[kQuakeItems[p].f & 0x0f], (byte)(kQuakeItems[p].f & 0xc0 | 0x3c), 2);
            oam += 4;
            oam_cur_ptr += 4;
            oam_ext_cur_ptr += 1;
        } while (++p != pend);
    }

    public static void QuakeSpell_SpreadBolts(int k)  // 88b84f
    {
        if (ancilla_step[k] != 1)
            return;
        if (ancilla_timer[k] == 0)
        {
            ancilla_timer[k] = 2;
            if (++ancilla_item_to_link[k] == 55)
            {
                ancilla_step[k] = 2;
                return;
            }
        }
        int t = ancilla_item_to_link[k];
        int idx = kQuakeItemPos2[t], num = kQuakeItemPos2[t + 1] - idx;
        int p = idx, pend = p + num;
        int oam = Oam.GetOamCurPtr();
        do
        {
            QuakeItem q = kQuakeItems2[p];
            Oam.SetOamPlain(oam, (byte)q.x, (byte)q.y, kQuakeDrawGroundBolts_Char[q.f & 0x0f], (byte)(q.f & 0xc0 | 0x3c), (byte)(q.f >> 4 & 3));
            oam_cur_ptr += 4;
            oam_ext_cur_ptr += 1;
            oam = Ancilla_AllocateOamFromCustomRegion(oam + 4);
        } while (++p != pend);
    }

    public static void Ancilla1A_PowderDust(int k)  // 88bab0
    {
        if (submodule_index == 0)
        {
            Powder_ApplyDamageToSprites(k);
            if (Sign8(--ancilla_aux_timer[k]))
            {
                ancilla_aux_timer[k] = 1;
                int j = ancilla_dir[k];
                if (ancilla_item_to_link[k] == 9)
                {
                    ancilla_type[k] = 0;
                    byte_7E0333 = 0;
                    return;
                }
                ancilla_arr25[k] = kMagicPowder_Tab0[++ancilla_item_to_link[k] + j * 10];
            }
        }
        Ancilla_AllocateOamFromRegion_B_or_E(ancilla_numspr[k]);
        Ancilla_MagicPowder_Draw(k);
    }

    public static void Powder_ApplyDamageToSprites(int k)  // 88bb58
    {
        byte a;
        for (int j = ExtSpriteSlots.Last; j >= 0; j--)   // port: the mods' sprites in the extra slots too (15 with none)
        {
            if (j >= ExtSpriteSlots.First && sprite_ignore_projectile[j] != 0)
                continue;   // port: a mod's person or thing, which nothing strikes
            if (((frame_counter ^ j) & 3) != 0 || sprite_state[j] != 9 || (sprite_bump_damage[j] & 0x20) != 0)
                continue;
            SpriteHitBox hb = default;
            Ancilla_SetupBasicHitBox(k, ref hb);
            Sprite_SetupHitBox(j, ref hb);
            if (!CheckIfHitBoxesOverlap(ref hb))
                continue;

            if ((a = sprite_type[j]) != 0xb || (a = player_is_indoors) == 0 || (a = (byte)(dungeon_room_index2 - 1)) != 0)
            {
                if (a != 0xd)
                {
                    Ancilla_CheckDamageToSprite_preset(j, 10);
                    continue;
                }
                if (sprite_head_dir[j] != 0)
                    continue;
            }
            sprite_head_dir[j] = 1;
            Sprite_SpawnPoofGarnish(j);
        }
    }

    public static void Ancilla1D_ScreenShake(int k)  // 88bbbc
    {
        if (submodule_index == 0)
        {
            if (Sign8(--ancilla_item_to_link[k]))
            {
                bg1_x_offset = 0;
                bg1_y_offset = 0;
                ancilla_type[k] = 0;
                return;
            }
            int offs = DashTremor_TwiddleOffset(k);
            int j = ancilla_dir[k];
            if (j == 0)
            {
                bg1_x_offset = (ushort)offs;
                link_x_vel += (byte)offs;
            }
            else
            {
                bg1_y_offset = (ushort)offs;
                link_y_vel += (byte)offs;
            }
        }
        sprite_alert_flag = 3;
    }

    public static int DashTremor_TwiddleOffset(int k)  // 8ffafe
    {
        int j = ancilla_dir[k];
        ushort y = (ushort)-Ancilla_GetY(k);
        Ancilla_SetY(k, y);
        if (player_is_indoors != 0)
            return y;
        if (j == 2)
        {
            ushort start = (ushort)(ow_scroll_vars0.ystart + 1);
            ushort end = (ushort)(ow_scroll_vars0.yend - 1);
            ushort a = (ushort)(y + BG2VOFS_copy2);
            return (a <= start || a >= end) ? 0 : y;
        }
        else
        {
            ushort start = (ushort)(ow_scroll_vars0.xstart + 1);
            ushort end = (ushort)(ow_scroll_vars0.xend - 1);
            ushort a = (ushort)(y + BG2HOFS_copy2);
            return (a <= start || a >= end) ? 0 : y;
        }
    }

    public static int Ancilla_CheckBasicSpriteCollision(int k)  // 88e1f9
    {
        for (int j = ExtSpriteSlots.Last; j >= 0; j--)   // port: the sprites of the extra slots too (15 with none)
        {
            if (((j ^ frame_counter) & 3 | sprite_pause[j] | sprite_hit_timer[j]) != 0)
                continue;
            if (sprite_state[j] < 9 || (sprite_defl_bits[j] & 2) == 0 && ancilla_objprio[k] != 0)
                continue;
            if (ancilla_floor[k] != sprite_floor[j])
                continue;
            if (ancilla_type[k] == 0x2c && (sprite_type[j] == 0x1e || sprite_type[j] == 0x90))
                continue;
            if (Ancilla_CheckBasicSpriteCollision_Single(k, j))
                return j;
        }
        return -1;
    }

    public static bool Ancilla_CheckBasicSpriteCollision_Single(int k, int j)  // 88e23d
    {
        SpriteHitBox hb = default;
        Ancilla_SetupBasicHitBox(k, ref hb);
        Sprite_SetupHitBox(j, ref hb);
        if (!CheckIfHitBoxesOverlap(ref hb))
            return false;
        if (sprite_type[j] == 0x92 && sprite_C[j] < 3)
            return true;
        if (sprite_type[j] == 0x80 && sprite_delay_aux4[j] == 0)
        {
            sprite_delay_aux4[j] = 24;
            sprite_D[j] ^= 1;
        }
        if (sprite_ignore_projectile[j] != 0)
            return false;

        int x = Ancilla_GetX(k) - 8, y = Ancilla_GetY(k) - 8 - ancilla_z[k];
        ProjectSpeedRet pt = Sprite_ProjectSpeedTowardsLocation(j, (ushort)x, (ushort)y, 80);
        sprite_y_recoil[j] = (byte)~pt.y;
        sprite_x_recoil[j] = (byte)~pt.x;
        Ancilla_CheckDamageToSprite(j, ancilla_type[k]);
        return true;
    }

    public static void Ancilla_SetupBasicHitBox(int k, ref SpriteHitBox hb)  // 88e2ca
    {
        int x = Ancilla_GetX(k) - 8;
        hb.r0_xlo = (byte)x;
        hb.r8_xhi = (byte)(x >> 8);
        int y = Ancilla_GetY(k) - 8 - ancilla_z[k];
        hb.r1_ylo = (byte)y;
        hb.r9_yhi = (byte)(y >> 8);
        hb.r2 = 15;
        hb.r3 = 15;
    }

    private static readonly sbyte[] kDashDust_Draw_X1 = { 0, 0, 4, -4 };
    private static readonly short[] kDashDust_Draw_X = {
        10,  5, -1,  0, 10, 5, 0,  5, -1,  0, -1, -1,  9, -1, -1, 10,
        5, -1,  0, 10,  5, 0, 5, -1,  0, -1, -1,  9, -1, -1,
    };
    private static readonly short[] kDashDust_Draw_Y = {
        -2,  0, -1, -3, -2,  0, -3,  0, -1, -3, -1, -1, -2, -1, -1, -2,
        0, -1, -3, -2,  0, -3,  0, -1, -3, -1, -1, -2, -1, -1,
    };
    private static readonly byte[] kDashDust_Draw_Char = {
        0xcf, 0xa9, 0xff, 0xa9, 0xdf, 0xcf, 0xcf, 0xdf, 0xff, 0xdf, 0xff, 0xff, 0xa9, 0xff, 0xff, 0xcf,
        0xcf, 0xff, 0xcf, 0xdf, 0xcf, 0xcf, 0xdf, 0xff, 0xdf, 0xff, 0xff, 0xcf, 0xff, 0xff,
    };

    public static void Ancilla1E_DashDust(int k)  // 88bc92
    {
        if (ancilla_step[k] != 0)
        {
            DashDust_Motive(k);
            return;
        }
        if (ancilla_timer[k] == 0)
        {
            ancilla_timer[k] = 3;
            if (++ancilla_item_to_link[k] == 5)
                return;
            if (ancilla_item_to_link[k] == 6)
            {
                ancilla_type[k] = 0;
                return;
            }
        }
        if (ancilla_item_to_link[k] == 5)
            return;

        Point16U info;
        Ancilla_PrepOamCoord(k, out info);
        int oam = Oam.GetOamCurPtr();

        int r12 = kDashDust_Draw_X1[link_direction_facing >> 1];
        int t = 3 * (ancilla_item_to_link[k] + (draw_water_ripples_or_grass == 1 ? 5 : 0));

        for (int n = 2; n >= 0; n--, t++)
        {
            if (kDashDust_Draw_Char[t] != 0xff)
            {
                Ancilla_SetOam(oam, (ushort)(info.x + r12 + kDashDust_Draw_X[t]), (ushort)(info.y + kDashDust_Draw_Y[t]), kDashDust_Draw_Char[t], (byte)(4 | (oam_priority_value >> 8)), 0);
                oam += 4;
            }
        }
    }

    private static readonly byte[] kMotiveDashDust_Draw_Char = { 0xa9, 0xcf, 0xdf };

    public static void DashDust_Motive(int k)  // 89adf4
    {
        if (ancilla_timer[k] == 0)
        {
            ancilla_timer[k] = 3;
            if (++ancilla_item_to_link[k] == 3)
            {
                ancilla_type[k] = 0;
                return;
            }
        }
        if (link_direction_facing == 2)
            Sprite.Oam_AllocateFromRegionB(4);
        Point16U info;
        Ancilla_PrepOamCoord(k, out info);
        Ancilla_SetOam(Oam.GetOamCurPtr(), info.x, info.y,
                       kMotiveDashDust_Draw_Char[ancilla_item_to_link[k]], (byte)(4 | (oam_priority_value >> 8)), 0);
    }

    private static readonly sbyte[] kHookShot_Move_X = { 0, 0, 8, -8 };
    private static readonly sbyte[] kHookShot_Move_Y = { 8, -9, 0, 0 };
    private static readonly byte[] kHookShot_Draw_Flags = { 0, 0, 0xff, 0x80, 0x80, 0xff, 0x40, 0xff, 0x40, 0, 0xff, 0 };
    private static readonly byte[] kHookShot_Draw_Char = { 9, 0xa, 0xff, 9, 0xa, 0xff, 9, 0xff, 0xa, 9, 0xff, 0xa };

    public static void Ancilla1F_Hookshot(int k)  // 88bd74
    {
        Point16U info;
        byte r0;
        if (submodule_index != 0)
            goto do_draw;

        if (ancilla_timer[k] == 0)
        {
            ancilla_timer[k] = 7;
            Ancilla_Sfx2_Pan(k, 0xa);
        }

        if (related_to_hookshot != 0)
            goto do_draw;
        Ancilla_MoveY(k);
        Ancilla_MoveX(k);
        if (ancilla_step[k] != 0)
        {
            if (Sign8(--ancilla_item_to_link[k]))
            {
                ancilla_type[k] = 0;
                return;
            }
            goto do_draw;
        }

        if (++ancilla_item_to_link[k] == 32)
        {
            ancilla_step[k] = 1;
            ancilla_x_vel[k] = (byte)-ancilla_x_vel[k];
            ancilla_y_vel[k] = (byte)-ancilla_y_vel[k];
        }

        if (Hookshot_ShouldIEvenBotherWithTiles(k))
            goto do_draw;

        if (ancilla_L[k] == 0 && ancilla_step[k] == 0 && Ancilla_CheckSpriteCollision(k) >= 0 && ancilla_step[k] == 0)
        {
            ancilla_step[k] = 1;
            ancilla_y_vel[k] = (byte)-ancilla_y_vel[k];
            ancilla_x_vel[k] = (byte)-ancilla_x_vel[k];
        }

        TileDetect.Hookshot_CheckTileCollision(k);

        r0 = 0;

        if (player_is_indoors != 0)
        {
            if ((ancilla_dir[k] & 2) == 0)
            {
                r0 = (byte)((tiledetect_vertical_ledge | (tiledetect_vertical_ledge >> 4)) & 3);
            }
            else
            {
                r0 = (byte)(detection_of_ledge_tiles_horiz_uphoriz & 3);
            }
            if (r0 == 0)
                goto endif_7;
        }
        else
        {
            if (((detection_of_ledge_tiles_horiz_uphoriz & 3 | tiledetect_vertical_ledge | detection_of_unknown_tile_types) & 0x33) == 0)
                goto endif_7;
        }
        if (Sign8(--ancilla_G[k]))
        {
            if (ancilla_K[k] != 0 && ((r0 & 3) != 0 || ancilla_K[k] != (byte)index_of_interacting_tile))
            {
                ancilla_G[k] = 2;
                if (Sign8(--ancilla_L[k]))
                    ancilla_L[k] = 0;
            }
            else
            {
                ancilla_L[k]++;
                ancilla_K[k] = (byte)index_of_interacting_tile;
                ancilla_G[k] = 1;
            }
        }
    endif_7:
        if (ancilla_L[k] != 0)
            goto do_draw;
        if (!Sign8(ancilla_G[k]))
        {
            ancilla_G[k]--;
            goto do_draw;
        }

        if (((R14 >> 4 | R14 | tiledetect_stair_tile | R12) & 3) != 0 && ancilla_step[k] == 0)
        {
            ancilla_step[k] = 1;
            ancilla_y_vel[k] = (byte)-ancilla_y_vel[k];
            ancilla_x_vel[k] = (byte)-ancilla_x_vel[k];
            if ((tiledetect_misc_tiles & 3) == 0)
            {
                AncillaAdd_HookshotWallClink(k, 6, 1);
                Ancilla_Sfx2_Pan(k, (tiledetect_misc_tiles & 0x30) != 0 ? (byte)6 : (byte)5);
            }
        }

        if ((tiledetect_misc_tiles & 3) != 0)
        {
            if (ancilla_item_to_link[k] < 4)
            {
                ancilla_type[k] = 0;
                return;
            }
            related_to_hookshot = 1;
            hookshot_effect_index = (byte)k;
        }

    do_draw:
        Ancilla_PrepOamCoord(k, out info);
        if (ancilla_L[k] != 0)
            oam_priority_value = 0x3000;
        int oam = Oam.GetOamCurPtr();

        int j = ancilla_dir[k] * 3;
        int x = info.x, y = info.y;
        for (int i = 2; i >= 0; i--, j++)
        {
            if (kHookShot_Draw_Char[j] != 0xff)
            {
                Ancilla_SetOam(oam, (ushort)x, (ushort)y, kHookShot_Draw_Char[j], (byte)(kHookShot_Draw_Flags[j] | 2 | (oam_priority_value >> 8)), 0);
                oam += 4;
            }
            if (i == 1)
            {
                x -= 8;
                y += 8;
            }
            else
                x += 8;
        }

        int r10 = 0;
        int n = ancilla_item_to_link[k] >> 1;
        if (n >= 7)
        {
            r10 = n - 7;
            n = 6;
        }
        if (n == 0)
            return;
        if ((ancilla_dir[k] & 1) != 0)
            r10 = -r10;
        x = info.x;
        y = info.y;
        j = ancilla_dir[k];
        if (kHookShot_Move_Y[j] == 0)
            y += 4;
        if (kHookShot_Move_X[j] == 0)
            x += 4;
        do
        {
            if (kHookShot_Move_Y[j] != 0)
                y += kHookShot_Move_Y[j] + r10;
            if (kHookShot_Move_X[j] != 0)
                x += kHookShot_Move_X[j] + r10;
            if (!Hookshot_CheckProximityToLink(x, y))
            {
                Ancilla_SetOam(oam, (ushort)x, (ushort)y, 0x19, (byte)((frame_counter & 2) << 6 | 2 | (oam_priority_value >> 8)), 0);
                oam += 4;
            }
        } while (--n >= 0);
    }

    private static readonly sbyte[] kAncilla_VictorySparkle_X = { 16, 0, 0, 0, 8, 16, 8, 16, 9, 15, 0, 0, 12, 0, 0, 0 };
    private static readonly sbyte[] kAncilla_VictorySparkle_Y = { -7, 0, 0, 0, -11, -11, -3, -3, -7, -7, 0, 0, -7, 0, 0, 0 };
    private static readonly byte[] kAncilla_VictorySparkle_Char = { 0x92, 0xff, 0xff, 0xff, 0x93, 0x93, 0x93, 0x93, 0xf9, 0xf9, 0xff, 0xff, 0x80, 0xff, 0xff, 0xff };
    private static readonly byte[] kAncilla_VictorySparkle_Flags = { 0, 0xff, 0xff, 0xff, 0, 0x40, 0x80, 0xc0, 0, 0x40, 0xff, 0xff, 0, 0xff, 0xff, 0xff };

    public static void Ancilla3B_SwordUpSparkle(int k)  // 88c167
    {
        if (ancilla_aux_timer[k] != 0)
        {
            ancilla_aux_timer[k]--;
            return;
        }

        if (Sign8(--ancilla_arr3[k]))
        {
            ancilla_arr3[k] = 1;
            if (++ancilla_item_to_link[k] == 4)
            {
                ancilla_type[k] = 0;
                ancilla_aux_timer[k]--;
                return;
            }
        }
        Point16U pt;
        Ancilla_PrepOamCoord(k, out pt);
        int oam = Oam.GetOamCurPtr();
        int j = ancilla_item_to_link[k] * 4;
        for (int i = 0; i < 4; i++, j++)
        {
            if (kAncilla_VictorySparkle_Char[j] != 0xff)
            {
                Ancilla_SetOam(oam,
                               (ushort)(link_x_coord + kAncilla_VictorySparkle_X[j] - BG2HOFS_copy2),
                               (ushort)(link_y_coord + kAncilla_VictorySparkle_Y[j] - BG2VOFS_copy2),
                               kAncilla_VictorySparkle_Char[j],
                               (byte)(kAncilla_VictorySparkle_Flags[j] | 4 | (oam_priority_value >> 8)), 0);
                oam += 4;
            }
        }
    }

    private static readonly byte[] kSwordChargeSpark_Char = { 0xb7, 0x80, 0x83 };
    private static readonly byte[] kSwordChargeSpark_Flags = { 4, 4, 0x84 };

    public static void Ancilla3C_SpinAttackChargeSparkle(int k)  // 88c1ea
    {
        if (submodule_index == 0 && ancilla_timer[k] == 0)
        {
            ancilla_timer[k] = 4;
            if (++ancilla_item_to_link[k] == 3)
            {
                ancilla_type[k] = 0;
                return;
            }
        }
        ancilla_oam_idx[k] = (byte)Ancilla_AllocateOamFromRegion_A_or_D_or_F(k, 4);
        Point16U info;
        Ancilla_PrepOamCoord(k, out info);
        int j = ancilla_item_to_link[k];
        Ancilla_SetOam(Oam.GetOamCurPtr(), info.x, info.y,
                       kSwordChargeSpark_Char[j], (byte)(kSwordChargeSpark_Flags[j] | (oam_priority_value >> 8)), 0);
    }

    private static readonly sbyte[] kSwordCeremony_X = { -1, 8, -1, 8, 0, 7, 0, 7 };
    private static readonly sbyte[] kSwordCeremony_Y = { 1, 1, 9, 9, 1, 1, 9, 9 };
    private static readonly byte[] kSwordCeremony_Char = { 0x86, 0x86, 0x96, 0x96, 0x87, 0x87, 0x97, 0x97 };
    private static readonly byte[] kSwordCeremony_Flags = { 1, 0x41, 1, 0x41, 1, 0x41, 1, 0x41 };

    public static void Ancilla35_MasterSwordReceipt(int k)  // 88c25f
    {
        if (ancilla_timer[k] == 0)
        {
            ancilla_type[k] = 0;
            return;
        }
        if (Sign8(--ancilla_aux_timer[k]))
        {
            ancilla_item_to_link[k] = (ancilla_item_to_link[k] == 2) ? (byte)0 : (byte)(ancilla_item_to_link[k] + 1);
        }

        Point16U pt;
        Ancilla_PrepOamCoord(k, out pt);
        int oam = Oam.GetOamCurPtr();
        int j = (ancilla_item_to_link[k] - 1) * 4;
        if (j < 0 || GameHost.World.FlashesOff)   // port: the sword without its light
            return;

        for (int i = 0; i < 4; i++, j++, oam += 4)
        {
            Ancilla_SetOam(oam, (ushort)(pt.x + kSwordCeremony_X[j]), (ushort)(pt.y + kSwordCeremony_Y[j]),
                           kSwordCeremony_Char[j], (byte)(kSwordCeremony_Flags[j] & ~0x30 | 4 | (oam_priority_value >> 8)), 0);
        }
    }

    public static void Ancilla42_HappinessPondRupees(int k)  // 88c7de
    {
        link_picking_throw_state = 2;
        link_state_bits = 0;
        for (int i = 9; i >= 0; i--)
        {
            if (happiness_pond_arr1[i] != 0)
            {
                HapinessPondRupees_ExecuteRupee(k, i);
                if (happiness_pond_step[i] == 2)
                    happiness_pond_arr1[i] = 0;
            }
        }
        for (int i = 9; i >= 0; i--)
        {
            if (happiness_pond_arr1[i] != 0)
                return;
        }
        ancilla_type[k] = 0;
    }

    public static void HapinessPondRupees_ExecuteRupee(int k, int i)  // 88c819
    {
        Ancilla_AllocateOamFromRegion_A_or_D_or_F(k, 0x10);
        HapinessPondRupees_GetState(k, i);

        if (ancilla_step[k] != 0)
        {
            if (submodule_index == 0 && ancilla_timer[k] == 0)
            {
                ancilla_timer[k] = 6;
                if (++ancilla_item_to_link[k] == 5)
                {
                    ancilla_step[k]++;
                }
                else
                {
                    ObjectSplash_Draw(k);
                }
            }
            else
            {
                ObjectSplash_Draw(k);
            }
        }
        else if (submodule_index == 0 && ancilla_timer[k] == 0)
        {
            ancilla_z_vel[k] -= 2;
            Ancilla_MoveY(k);
            Ancilla_MoveX(k);
            Ancilla_MoveZ(k);
            if (!Sign8(ancilla_z[k]) || ancilla_z[k] >= 0xe4)
                goto else_label;
            ancilla_z[k] = 0xe4;
            Ancilla_SetXY(k, Ancilla_GetX(k) - 4, Ancilla_GetY(k) + 30);
            ancilla_item_to_link[k] = 0;
            ancilla_timer[k] = 6;
            Ancilla_Sfx2_Pan(k, 0x28);
            ancilla_step[k]++;
            ObjectSplash_Draw(k);
        }
        else
        {
            goto else_label;
        }
        goto after_else;
    else_label:
        ancilla_arr4[k] = 2;
        ancilla_floor[k] = 0;
        WishPondItem_Draw(k);
    after_else:
        HapinessPondRupees_SaveState(i, k);
    }

    public static void HapinessPondRupees_GetState(int j, int k)  // 88c8be
    {
        ancilla_y_lo[j] = happiness_pond_y_lo[k];
        ancilla_y_hi[j] = happiness_pond_y_hi[k];
        ancilla_x_lo[j] = happiness_pond_x_lo[k];
        ancilla_x_hi[j] = happiness_pond_x_hi[k];
        ancilla_z[j] = happiness_pond_z[k];
        ancilla_y_vel[j] = happiness_pond_y_vel[k];
        ancilla_x_vel[j] = happiness_pond_x_vel[k];
        ancilla_z_vel[j] = happiness_pond_z_vel[k];
        ancilla_y_subpixel[j] = happiness_pond_y_subpixel[k];
        ancilla_x_subpixel[j] = happiness_pond_x_subpixel[k];
        ancilla_z_subpixel[j] = happiness_pond_z_subpixel[k];
        ancilla_item_to_link[j] = happiness_pond_item_to_link[k];
        ancilla_step[j] = happiness_pond_step[k];
        ancilla_timer[j] = happiness_pond_timer[k] != 0 ? (byte)(happiness_pond_timer[k] - 1) : (byte)0;
    }

    public static void HapinessPondRupees_SaveState(int k, int j)  // 88c924
    {
        happiness_pond_y_lo[k] = ancilla_y_lo[j];
        happiness_pond_y_hi[k] = ancilla_y_hi[j];
        happiness_pond_x_lo[k] = ancilla_x_lo[j];
        happiness_pond_x_hi[k] = ancilla_x_hi[j];
        happiness_pond_z[k] = ancilla_z[j];
        happiness_pond_y_vel[k] = ancilla_y_vel[j];
        happiness_pond_x_vel[k] = ancilla_x_vel[j];
        happiness_pond_z_vel[k] = ancilla_z_vel[j];
        happiness_pond_y_subpixel[k] = ancilla_y_subpixel[j];
        happiness_pond_x_subpixel[k] = ancilla_x_subpixel[j];
        happiness_pond_z_subpixel[k] = ancilla_z_subpixel[j];
        happiness_pond_item_to_link[k] = ancilla_item_to_link[j];
        happiness_pond_timer[k] = ancilla_timer[j];
        happiness_pond_step[k] = ancilla_step[j];
    }

    public static void Ancilla_TransmuteToSplash(int k)  // 88c9cd
    {
        ancilla_type[k] = 0x3d;
        ancilla_item_to_link[k] = 0;
        ancilla_timer[k] = 6;
        Ancilla_SetXY(k, Ancilla_GetX(k) - 8, Ancilla_GetY(k) + 12);
        Ancilla_Sfx2_Pan(k, 0x28);
        Ancilla3D_ItemSplash(k);
    }

    public static void Ancilla3D_ItemSplash(int k)  // 88ca01
    {
        Ancilla_AllocateOamFromRegion_A_or_D_or_F(k, 8);
        if (submodule_index == 0 && ancilla_timer[k] == 0)
        {
            ancilla_timer[k] = 6;
            if (++ancilla_item_to_link[k] == 5)
            {
                ancilla_type[k] = 0;
                return;
            }
        }
        ObjectSplash_Draw(k);
    }

    private static readonly sbyte[] kObjectSplash_Draw_X = { 0, 0, 0, 0, 11, -3, 15, -7, 15, -7 };
    private static readonly sbyte[] kObjectSplash_Draw_Y = { 0, 0, -6, 0, -13, -8, -17, -4, -17, -4 };
    private static readonly byte[] kObjectSplash_Draw_Char = { 0xc0, 0xff, 0xe7, 0xff, 0xaf, 0xbf, 0x80, 0x80, 0x83, 0x83 };
    private static readonly byte[] kObjectSplash_Draw_Flags = { 0, 0xff, 0, 0xff, 0x40, 0, 0x40, 0, 0xc0, 0x80 };
    private static readonly byte[] kObjectSplash_Draw_Ext = { 2, 0, 2, 0, 0, 0, 0, 0, 0, 0 };

    public static void ObjectSplash_Draw(int k)  // 88ca22
    {
        Point16U pt;
        Ancilla_PrepOamCoord(k, out pt);
        int oam = Oam.GetOamCurPtr();
        int j = ancilla_item_to_link[k] * 2;
        for (int i = 0; i != 2; i++, j++)
        {
            if (kObjectSplash_Draw_Char[j] != 0xff)
            {
                Ancilla_SetOam(oam, (ushort)(pt.x + kObjectSplash_Draw_X[j]), (ushort)(pt.y + kObjectSplash_Draw_Y[j]),
                               kObjectSplash_Draw_Char[j], (byte)(kObjectSplash_Draw_Flags[j] | 0x24),
                               kObjectSplash_Draw_Ext[j]);
                oam += 4;
            }
        }
    }

    public static void Ancilla_RisingCrystal(int k)  // 88cbf2
    {
        ancilla_z[k] = 0;
        AncillaAdd_OccasionalSparkle(k);
        byte yy = (byte)(ancilla_y_vel[k] - 1);
        if (yy < 0xf0)
            yy = 0xf0;
        ancilla_y_vel[k] = yy;
        Ancilla_MoveY(k);

        ushort y = (ushort)(Ancilla_GetY(k) - BG2VOFS_copy);
        if (y < 0x49)
        {
            Ancilla_SetY(k, (ushort)(0x49 + BG2VOFS_copy));
            if (submodule_index == 0)
            {
                if (!DungeonStore.IsMod(cur_palace_index_x2) && GameHost.Story.GameWritesEvent(GameHost.kEvCrystalGot))   // port: a mod's dungeon has no crystal of the game; story event (mods)
                    link_has_crystals |= (byte)Dungeon.PrizeBit();
                if (Dungeon.PrizeWithoutMaiden())
                {
                    ancilla_type[k] = 0;
                    flag_is_link_immobilized = 0;
                    link_player_handler_state = Player.kPlayerState_Ground;   // as the maiden's scene ends (Module16_04_FadeAndEnd):
                    link_receiveitem_index = 0;                               // the crystal put down
                    link_pose_for_item = 0;
                    link_disable_sprite_damage = 0;
                    Dungeon.PrepareDungeonExitFromBossFight();
                    return;
                }
                submodule_index = 0x18;
                subsubmodule_index = 0;
                for (int i = 0; i < 0x60; i++)  // memset(aux_palette_buffer + 0x20, 0, sizeof(uint16) * 0x60)
                    aux_palette_buffer[0x20 + i] = 0;
                palette_filter_countdown = 0;
                darkening_or_lightening_screen = 0;
            }
        }

        Point16U pt;
        Ancilla_PrepAdjustedOamCoord(k, out pt);
        Ancilla_ReceiveItem_Draw(k, pt.x, pt.y);
    }

    public static void Ancilla43_GanonsTowerCutscene(int k)  // 88cca0
    {
        int oam = Oam.GetOamCurPtr();
        Point16U info;
        byte astep;
        if (ancilla_step[k] == 0)
        {
            byte yy = (byte)(ancilla_y_vel[k] - 1);
            ancilla_y_vel[k] = (yy < 0xf0) ? (byte)0xf0 : yy;
            Ancilla_MoveY(k);
            ushort x = Ancilla_GetX(k), y = Ancilla_GetY(k);
            if ((ushort)(y - BG2VOFS_copy) >= 0x38)
                goto lbl_else;
            breaktowerseal_y = (ushort)(0x38 + 8 + BG2VOFS_copy);
            breaktowerseal_x = (ushort)(x + 8);
            Ancilla_SetY(k, (ushort)(0x38 + BG2VOFS_copy));
            ancilla_step[k]++;
            sound_effect_ambient = 5;
            music_control = 0xf1;
            dialogue_message_index = 0x13b;
            Misc.Main_ShowTextMessage();
            goto label_a;
        }
    lbl_else:
        if (ancilla_step[k] == 1 && submodule_index == 0)
        {
            ancilla_x_vel[k] = 16;
            byte bak0 = ancilla_x_lo[k];
            byte bak1 = ancilla_x_hi[k];
            ancilla_x_lo[k] = breaktowerseal_var4;
            ancilla_x_hi[k] = 0;
            Ancilla_MoveX(k);
            breaktowerseal_var4 = ancilla_x_lo[k];
            ancilla_x_lo[k] = bak0;
            ancilla_x_hi[k] = bak1;
            if (breaktowerseal_var4 >= 48)
            {
                breaktowerseal_var4 = 48;
                ancilla_step[k]++;
            }
        }
        if (submodule_index != 0)
            goto label_b;
        if (ancilla_step[k] == 0)
            goto label_a;
        if (ancilla_step[k] == 1)
            goto label_b;
        if (ancilla_step[k] == 2)
        {
            if (--breaktowerseal_var5 == 0)
            {
                if (GameHost.World.Inverted)
                {
                    // port: no stairs rising in the inverted world, the door is the castle's (GanonTowerAnimation)
                    sound_effect_2 = 0x1b;
                    trigger_special_entrance = 0;
                    subsubmodule_index = 0;
                    g_ram[0x710] = 0;   // (skip OAM)
                    flag_is_link_immobilized = 0;
                    flag_unk1 = 0;      // (sprites frozen)
                    g_ram[0x11a] = g_ram[0x11b] = g_ram[0x11c] = g_ram[0x11d] = 0;   // (BG1 shake)
                    music_control = 2;
                    g_ram[0x12d] = 9;   // (sound_effect_ambient)
                    ancilla_step[k]++;
                }
                else
                {
                trigger_special_entrance = 5;
                subsubmodule_index = 0;
                g_ram[0xc8] = 0;  // BYTE(R16)
                ancilla_step[k]++;
                }
            }
        }
        else
        {
            ancilla_x_vel[k] = 48;
            byte bak0 = ancilla_x_lo[k];
            byte bak1 = ancilla_x_hi[k];
            ancilla_x_lo[k] = breaktowerseal_var4;
            ancilla_x_hi[k] = 0;
            Ancilla_MoveX(k);
            breaktowerseal_var4 = ancilla_x_lo[k];
            ancilla_x_lo[k] = bak0;
            ancilla_x_hi[k] = bak1;
            if (breaktowerseal_var4 >= 240)
            {
                palette_sp6r_indoors = 0;
                overworld_palette_aux_or_main = 0x200;
                Palette_Load_SpriteEnvironment_Dungeon();
                flag_update_cgram_in_nmi++;
                ancilla_type[k] = 0;
                return;
            }
        }
    label_b:

        astep = ancilla_step[k];
        if (astep != 0)
            oam = GTCutscene_SparkleALot(oam);

        for (int j = 6; j >= 0; j--)
        {
            if (submodule_index == 0 && astep != 1 && (frame_counter & 1) == 0)
                breaktowerseal_var3[j] = (byte)(breaktowerseal_var3[j] + 1 & 63);
            AncillaRadialProjection arp = Ancilla_GetRadialProjection(breaktowerseal_var3[j], breaktowerseal_var4);
            int x = (arp.r6 != 0 ? -arp.r4 : arp.r4) + breaktowerseal_x - 8 - BG2HOFS_copy;
            int y = (arp.r2 != 0 ? -arp.r0 : arp.r0) + breaktowerseal_y - 8 - BG2VOFS_copy;

            breaktowerseal_base_sparkle_x_lo[j] = (byte)x;
            breaktowerseal_base_sparkle_x_hi[j] = (byte)(x >> 8);

            breaktowerseal_base_sparkle_y_lo[j] = (byte)y;
            breaktowerseal_base_sparkle_y_hi[j] = (byte)(y >> 8);

            AncillaDraw_GTCutsceneCrystal(oam, x, y);
            oam += 4;
        }
    label_a:
        Ancilla_PrepAdjustedOamCoord(k, out info);

        breaktowerseal_base_sparkle_x_lo[7] = (byte)info.x;
        breaktowerseal_base_sparkle_x_hi[7] = (byte)(info.x >> 8);
        breaktowerseal_base_sparkle_y_lo[7] = (byte)info.y;
        breaktowerseal_base_sparkle_y_hi[7] = (byte)(info.y >> 8);

        AncillaDraw_GTCutsceneCrystal(oam, info.x, info.y);

        if (ancilla_step[k] == 0)
            AncillaAdd_OccasionalSparkle(k);
        else if (submodule_index == 0)
            GTCutscene_ActivateSparkle();
    }

    public static void AncillaDraw_GTCutsceneCrystal(int oam, int x, int y)  // 88ceaa
    {
        Ancilla_SetOam_Safe(oam, (ushort)x, (ushort)y, 0x24, 0x3c, 2);
    }

    public static void GTCutscene_ActivateSparkle()  // 88cec7
    {
        for (int k = 0x17; k >= 0; k--)
        {
            if (breaktowerseal_sparkle_var1[k] == 0xff)
            {
                breaktowerseal_sparkle_var1[k] = 0;
                breaktowerseal_sparkle_var2[k] = 4;
                int r = GetRandomNumber();
                int x = breaktowerseal_base_sparkle_x_hi[k & 7] << 8 | breaktowerseal_base_sparkle_x_lo[k & 7];
                int y = breaktowerseal_base_sparkle_y_hi[k & 7] << 8 | breaktowerseal_base_sparkle_y_lo[k & 7];
                x += r >> 4;
                y += r & 0xf;
                breaktowerseal_sparkle_x_lo[k] = (byte)x;
                breaktowerseal_sparkle_x_hi[k] = (byte)(x >> 8);
                breaktowerseal_sparkle_y_lo[k] = (byte)y;
                breaktowerseal_sparkle_y_hi[k] = (byte)(y >> 8);
                return;
            }
        }
    }

    public static int GTCutscene_SparkleALot(int oam)  // 88cf35
    {
        for (int k = 0x17; k >= 0; k--)
        {
            if (breaktowerseal_sparkle_var1[k] == 0xff)
                continue;

            if (Sign8(--breaktowerseal_sparkle_var2[k]))
            {
                breaktowerseal_sparkle_var2[k] = 4;
                if (++breaktowerseal_sparkle_var1[k] == 3)
                {
                    breaktowerseal_sparkle_var1[k] = 0xff;
                    continue;
                }
            }

            int x = breaktowerseal_sparkle_x_hi[k] << 8 | breaktowerseal_sparkle_x_lo[k];
            int y = breaktowerseal_sparkle_y_hi[k] << 8 | breaktowerseal_sparkle_y_lo[k];
            int j = breaktowerseal_sparkle_var1[k];
            Ancilla_SetOam(oam, (ushort)x, (ushort)y, kSwordChargeSpark_Char[j], (byte)(kSwordChargeSpark_Flags[j] | 0x30), 0);
            oam += 4;
        }
        return oam;
    }

    private static readonly byte[] kFlute_Vels = { 0x18, 0x10, 0xa, 0 };

    public static void Ancilla36_Flute(int k)  // 88cfaa
    {
        if (submodule_index == 0)
        {
            if (ancilla_step[k] != 3)
            {
                ancilla_z_vel[k] -= 2;
                Ancilla_MoveX(k);
                Ancilla_MoveZ(k);
                if (Sign8(ancilla_z[k]) || ancilla_z[k] >= 0xf0)
                {
                    ancilla_z_vel[k] = kFlute_Vels[++ancilla_step[k]];
                    ancilla_z[k] = 0;
                }
            }
            else
            {
                CheckPlayerCollOut coll_out;
                if (Ancilla_CheckLinkCollision(k, 2, out coll_out) && related_to_hookshot == 0 && link_auxiliary_state == 0)
                {
                    ancilla_type[k] = 0;
                    item_receipt_method = 0;
                    Player.Link_ReceiveItem(0x14, 0);
                    return;
                }
            }
        }

        Point16U pt;
        Ancilla_PrepAdjustedOamCoord(k, out pt);
        int oam = Oam.GetOamCurPtr();
        Ancilla_SetOam(oam, pt.x, (ushort)(pt.y - (sbyte)ancilla_z[k]), 0x24, (byte)((oam_priority_value >> 8) | 4), 2);
        if (g_ram[oam + 1] == 0xf0)
            ancilla_type[k] = 0;
    }

    public static void Ancilla37_WeathervaneExplosion(int k)  // 88d03d
    {
        if (--weathervane_var2 != 0)
            return;
        weathervane_var2 = 1;
        if (weathervane_var1 == 0)
        {
            weathervane_var1 = 1;
            music_control = 0xf3;
        }
        if (--ancilla_G[k] != 0)
            return;
        ancilla_G[k] = 1;
        if (ancilla_arr3[k] == 0)
        {
            ancilla_arr3[k] += 1;
            Ancilla_Sfx2_Near(0xc);
        }
        if (ancilla_step[k] == 0 && Sign8(--ancilla_aux_timer[k]))
        {
            ancilla_step[k] = 1;
            Overworld.Overworld_AlterWeathervane();
            AncillaAdd_CutsceneDuck(0x38, 0);
        }
        weathervane_var13 = (byte)k;
        weathervane_var14 = 0;
        for (int i = 11; i >= 0; i--)
        {
            if (weathervane_arr12[i] == 0xff)
                continue;
            if (Sign8(--weathervane_arr11[i]))
            {
                weathervane_arr11[i] = 1;
                weathervane_arr12[i] ^= 1;
            }

            ancilla_item_to_link[k] = weathervane_arr12[i];
            ancilla_y_lo[k] = weathervane_arr6[i];
            ancilla_y_hi[k] = weathervane_arr7[i];
            ancilla_x_lo[k] = weathervane_arr8[i];
            ancilla_x_hi[k] = weathervane_arr9[i];
            ancilla_z[k] = weathervane_arr10[i];
            ancilla_y_vel[k] = weathervane_arr3[i];
            ancilla_x_vel[k] = weathervane_arr4[i];
            weathervane_arr5[i] = ancilla_z_vel[k] = (byte)(weathervane_arr5[i] - 1);

            Ancilla_MoveY(k);
            Ancilla_MoveX(k);
            Ancilla_MoveZ(k);

            byte c = (ancilla_z[k] < 0xf0) ? (byte)0 : (byte)0xff;
            AncillaDraw_WeathervaneExplosionWoodDebris(k);
            if (Sign8(c))
                weathervane_arr12[i] = c;
            weathervane_arr6[i] = ancilla_y_lo[k];
            weathervane_arr7[i] = ancilla_y_hi[k];
            weathervane_arr8[i] = ancilla_x_lo[k];
            weathervane_arr9[i] = ancilla_x_hi[k];
            weathervane_arr10[i] = ancilla_z[k];
        }
        for (int i = 11; i >= 0; i--)
        {
            if (weathervane_arr12[i] != 0xff)
                return;
        }
        ancilla_type[k] = 0;
    }

    private static readonly byte[] kWeathervane_Explode_Char = { 0x4e, 0x4f };

    public static void AncillaDraw_WeathervaneExplosionWoodDebris(int k)  // 88d188
    {
        Point16U pt;
        Ancilla_PrepOamCoord(k, out pt);
        pt.y -= (ushort)(sbyte)ancilla_z[k];
        int i = ancilla_item_to_link[k];
        if (Sign8(i))
            return;
        Ancilla_SetOam(Oam.GetOamCurPtr() + (weathervane_var14 >> 2) * 4, pt.x, pt.y, kWeathervane_Explode_Char[i], 0x3c, 0);
        weathervane_var14 += 4;
    }

    private static readonly byte[] kTravelBirdIntro_Tab0 = { 0x40, 0 };
    private static readonly byte[] kTravelBirdIntro_Tab1 = { 28, 60 };

    public static void Ancilla38_CutsceneDuck(int k)  // 88d1d8
    {
        if ((frame_counter & 31) == 0)
            Ancilla_Sfx3_Pan(k, 0x1e);

        if (Sign8(--ancilla_arr3[k]))
        {
            ancilla_arr3[k] = 3;
            ancilla_K[k] ^= 1;
        }

        if (--ancilla_aux_timer[k] == 0)
        {
            ancilla_aux_timer[k] = 1;
            if (ancilla_L[k] == 0)
            {
                if (!Sign8(--ancilla_item_to_link[k]))
                {
                    ancilla_z_vel[k] += (byte)(ancilla_step[k] != 0 ? 1 : -1);
                    if (Abs8(ancilla_z_vel[k]) >= 12)
                        ancilla_step[k] ^= 1;
                    goto after_stuff;
                }
                ancilla_item_to_link[k] = 0;
                ancilla_step[k] = 0;
                ancilla_x_vel[k] = kTravelBirdIntro_Tab1[0];
                ancilla_z_vel[k] = unchecked((byte)-16);
                ancilla_L[k]++;
                ancilla_step[k] = 3;
            }
            ancilla_x_vel[k] += (byte)((ancilla_step[k] & 1) == 0 ? 1 : -1);
            byte absx = Abs8(ancilla_x_vel[k]);
            if (absx == 0 && ++ancilla_L[k] == 7)
                ancilla_S[k] = 1;
            if (absx >= kTravelBirdIntro_Tab1[ancilla_S[k]])
            {
                ancilla_step[k] ^= 3;
            }
            ancilla_dir[k] = Sign8(ancilla_x_vel[k]) ? (byte)2 : (byte)3;
            byte t = (byte)((byte)(kTravelBirdIntro_Tab1[ancilla_S[k]] - absx) >> 1);
            ancilla_z_vel[k] = (ancilla_step[k] & 2) != 0 ? (byte)-t : t;
        }
    after_stuff:
        Ancilla_MoveX(k);
        Ancilla_MoveZ(k);
        flag_travel_bird = (ushort)(flag_travel_bird & 0xff00 | kTravelBird_DmaStuffs[ancilla_K[k] + 1]);  // BYTE(flag_travel_bird)
        Point16U info;
        Ancilla_PrepOamCoord(k, out info);
        int oam = Oam.GetOamCurPtr();
        Ancilla_SetOam(oam, (ushort)(info.x + kTravelBird_Draw_X[0]), (ushort)(info.y + (sbyte)ancilla_z[k] + kTravelBird_Draw_Y[0]),
                       kTravelBird_Draw_Char[0],
                       (byte)(kTravelBird_Draw_Flags[0] | 0x30 | kTravelBirdIntro_Tab0[ancilla_dir[k] & 1]), 2);
        oam += 4;
        AncillaDraw_Shadow(oam, 1, info.x, info.y + 48, 0x30);
        if ((short)info.x + FarObjects.Off.X >= 248)   // port: the view may stand by the bird
        {
            ancilla_type[k] = 0;
            submodule_index = 0;
            link_item_flute = 3;
        }
    }

    public static void Ancilla23_LinkPoof(int k)  // 88d3bc
    {
        if (Sign8(--ancilla_aux_timer[k]))
        {
            ancilla_aux_timer[k] = 7;
            if (++ancilla_item_to_link[k] == 3)
            {
                ancilla_type[k] = 0;
                link_is_transforming = 0;
                link_cant_change_direction = 0;
                if (ancilla_step[k] == 0)
                {
                    link_animation_steps = 0;
                    link_visibility_status = 0;
                    link_is_bunny = link_is_bunny_mirror = GameHost.IsBunnyWorld(((byte)overworld_screen_index & 0x40) != 0) ? (byte)1 : (byte)0;
                    if (link_is_bunny != 0)
                        LoadGearPalettes_bunny();
                    else
                        LoadActualGearPalettes();
                }
                return;
            }
        }
        MorphPoof_Draw(k);
    }

    private static readonly sbyte[] kMorphPoof_X = { 0, 0, 0, 0, 0, 8, 0, 8, -4, 12, -4, 12 };
    private static readonly sbyte[] kMorphPoof_Y = { 0, 0, 0, 0, 0, 0, 8, 8, -4, -4, 12, 12 };
    private static readonly byte[] kMorphPoof_Flags = { 0, 0xff, 0xff, 0xff, 0x40, 0, 0xc0, 0x80, 0, 0x40, 0x80, 0xc0 };
    private static readonly byte[] kMorphPoof_Char = { 0x86, 0xa9, 0x9b };
    private static readonly byte[] kMorphPoof_Ext = { 2, 0, 0 };

    public static void MorphPoof_Draw(int k)  // 88d3fd
    {
        if (sort_sprites_setting != 0 && ancilla_floor[k] != 0 && (flag_for_boomerang_in_place == 0 || (frame_counter & 1) == 0))
        {
            oam_cur_ptr = 0x8d0;
            oam_ext_cur_ptr = 0xa20 + (0xd0 >> 2);
        }
        Point16U info;
        Ancilla_PrepOamCoord(k, out info);
        int oam = Oam.GetOamCurPtr();
        int j = ancilla_item_to_link[k];
        byte ext = kMorphPoof_Ext[j];
        byte chr = kMorphPoof_Char[j];
        for (int i = 0; i < 4; i++, oam += 4)
        {
            Ancilla_SetOam(oam, (ushort)(info.x + kMorphPoof_X[j * 4 + i]), (ushort)(info.y + kMorphPoof_Y[j * 4 + i]), chr,
                           (byte)(kMorphPoof_Flags[j * 4 + i] | 4 | (oam_priority_value >> 8)), ext);
            if (ext == 2)
                break;
        }
    }

    public static void Ancilla40_DwarfPoof(int k)  // 88d49a
    {
        if (Sign8(--ancilla_aux_timer[k]))
        {
            ancilla_aux_timer[k] = 7;
            if (++ancilla_item_to_link[k] == 3)
            {
                ancilla_type[k] = 0;
                tagalong_var5 = 0;
                return;
            }
        }
        MorphPoof_Draw(k);
    }

    private static readonly sbyte[] kBushPoof_Draw_X = { 0, 8, 0, 8, 0, 8, 0, 8, 0, 8, 0, 8, -2, 10, -2, 10 };
    private static readonly sbyte[] kBushPoof_Draw_Y = { 0, 0, 8, 8, 0, 0, 8, 8, 0, 0, 8, 8, -2, -2, 10, 10 };
    private static readonly byte[] kBushPoof_Draw_Char = { 0x86, 0x87, 0x96, 0x97, 0xa9, 0xa9, 0xa9, 0xa9, 0x8a, 0x8b, 0x9a, 0x9b, 0x9b, 0x9b, 0x9b, 0x9b };
    private static readonly byte[] kBushPoof_Draw_Flags = { 0, 0, 0, 0, 0, 0x40, 0x80, 0xc0, 0, 0, 0, 0, 0xc0, 0x80, 0x40, 0 };

    public static void Ancilla3F_BushPoof(int k)  // 88d519
    {
        if (ancilla_timer[k] == 0)
        {
            ancilla_timer[k] = 7;
            if (++ancilla_item_to_link[k] == 4)
            {
                ancilla_type[k] = 0;
                return;
            }
        }
        Sprite.Oam_AllocateFromRegionC(0x10);
        Point16U pt;
        Ancilla_PrepOamCoord(k, out pt);
        int oam = Oam.GetOamCurPtr();

        int j = ancilla_item_to_link[k] * 4;
        for (int i = 0; i < 4; i++, j++, oam += 4)
        {
            Ancilla_SetOam(oam, (ushort)(pt.x + kBushPoof_Draw_X[j]), (ushort)(pt.y + kBushPoof_Draw_Y[j]),
                           kBushPoof_Draw_Char[j], (byte)(kBushPoof_Draw_Flags[j] | 4 | (oam_priority_value >> 8)), 0);
        }
    }

    private static readonly sbyte[] kSwordSwingSparkle_X = {
        5,  10, -1,  5, 10, -4,  5, 10,  -4,  -4, -1,  -1,   0,   5,  -1,   0,
        5,  14,  0,  5, 14, 14, -1, -1, -23, -27, -1, -23, -27, -22, -23, -27,
        -22, -22, -1, -1, 32, 35, -1, 32,  35,  30, 32,  35,  30,  30,  -1,  -1,
    };
    private static readonly sbyte[] kSwordSwingSparkle_Y = {
        -22, -18, -1, -22, -18, -17, -22, -18, -17, -17, -1, -1, 35, 40, -1, 35,
        40,  37, 35,  40,  37,  37,  -1,  -1,   2,   7, -1,  2,  7, 19,  2,  7,
        19,  19, -1,  -1,   2,   7,  -1,   2,   7,  19,  2,  7, 19, 19, -1, -1,
    };
    private static readonly byte[] kSwordSwingSparkle_Char = {
        0xb7, 0xb7, 0xff, 0x80, 0x80, 0xb7, 0x83, 0x83, 0x80, 0x83, 0xff, 0xff, 0xb7, 0xb7, 0xff, 0x80,
        0x80, 0xb7, 0x83, 0x83, 0x80, 0x83, 0xff, 0xff, 0xb7, 0xb7, 0xff, 0x80, 0x80, 0xb7, 0x83, 0x83,
        0x80, 0x83, 0xff, 0xff, 0xb7, 0xb7, 0xff, 0x80, 0x80, 0xb7, 0x83, 0x83, 0x80, 0x83, 0xff, 0xff,
    };
    private static readonly byte[] kSwordSwingSparkle_Flags = {
        0,    0, 0xff,    0, 0,    0, 0x80, 0x80, 0, 0x80, 0xff, 0xff, 0,    0, 0xff,    0,
        0,    0, 0x80, 0x80, 0, 0x80, 0xff, 0xff, 0,    0, 0xff,    0, 0,    0, 0x80, 0x80,
        0, 0x80, 0xff, 0xff, 0,    0, 0xff,    0, 0,    0, 0x80, 0x80, 0, 0x80, 0xff, 0xff,
    };

    public static void Ancilla26_SwordSwingSparkle(int k)  // 88d65a
    {
        if (Sign8(--ancilla_aux_timer[k]))
        {
            ancilla_aux_timer[k] = 0;
            if (++ancilla_item_to_link[k] == 4)
            {
                ancilla_type[k] = 0;
                return;
            }
        }
        Ancilla_SetXY(k, link_x_coord, link_y_coord);

        Point16U info;
        Ancilla_PrepOamCoord(k, out info);

        k = ancilla_item_to_link[k] * 3 + ancilla_dir[k] * 12;

        int oam = Oam.GetOamCurPtr();
        for (int n = 2; n >= 0; n--, k++, oam += 4)
        {
            byte chr = kSwordSwingSparkle_Char[k];
            if (chr == 0xff)
                continue;
            Ancilla_SetOam(oam, (ushort)(info.x + kSwordSwingSparkle_X[k]), (ushort)(info.y + kSwordSwingSparkle_Y[k]),
                           chr, (byte)(kSwordSwingSparkle_Flags[k] | 0x4 | (oam_priority_value >> 8)), 0);
        }
    }

    private static readonly byte[] kInitialSpinSpark_Timer = { 4, 2, 3, 3, 2, 1 };

    public static void Ancilla2A_SpinAttackSparkleA(int k)  // 88d7b2
    {
        if (submodule_index == 0 && Sign8(--ancilla_aux_timer[k]))
        {
            ancilla_aux_timer[k] = 0;
            if (ancilla_timer[k] == 0)
            {
                int j = ++ancilla_item_to_link[k];
                ancilla_timer[k] = kInitialSpinSpark_Timer[j];
                if (j == 5)
                {
                    if (ancilla_step[k] != 0)
                        AddSwordBeam((byte)j);
                    else
                        SpinAttackSparkleA_TransmuteToNextSpark(k);
                    return;
                }
            }
        }
        if (ancilla_item_to_link[k] == 0)
            return;
        SpinSpark_Draw(k, -1);
    }

    private static readonly byte[] kTransmuteSpinSpark_Arr = { 0x21, 0x20, 0x1f, 0x1e, 3, 2, 1, 0, 0x12, 0x11, 0x10, 0xf, 0x31, 0x30, 0x2f, 0x2e };
    private static readonly sbyte[] kTransmuteSpinSpark_X = { -3, 21, 25, -8 };
    private static readonly sbyte[] kTransmuteSpinSpark_Y = { 28, -2, 24, 6 };

    public static void SpinAttackSparkleA_TransmuteToNextSpark(int k)  // 88d86d
    {
        ancilla_type[k] = 0x2b;
        int j = link_direction_facing * 2;
        swordbeam_arr[0] = kTransmuteSpinSpark_Arr[j + 0];
        swordbeam_arr[1] = kTransmuteSpinSpark_Arr[j + 1];
        swordbeam_arr[2] = kTransmuteSpinSpark_Arr[j + 2];
        swordbeam_arr[3] = swordbeam_var1 = kTransmuteSpinSpark_Arr[j + 3];
        ancilla_aux_timer[k] = 2;
        ancilla_item_to_link[k] = 0x4c;
        ancilla_arr3[k] = 8;
        ancilla_step[k] = 0;
        ancilla_L[k] = 0;
        ancilla_arr1[k] = 255;
        swordbeam_var2 = 20;

        swordbeam_temp_x = (ushort)(link_x_coord + 8);
        swordbeam_temp_y = (ushort)(link_y_coord + 12);

        j = link_direction_facing >> 1;
        Ancilla_SetXY(k,
            link_x_coord + kTransmuteSpinSpark_X[j],
            link_y_coord + kTransmuteSpinSpark_Y[j]);
        Ancilla2B_SpinAttackSparkleB(k);
    }

    private static readonly byte[] kSpinSpark_Char = { 0xd7, 0xb7, 0x80, 0x83 };
    // The C table has 3 entries; with submodule_index != 0 ancilla_arr1[k] is not masked and the C reads past it.
    // Entries 3+ are the bytes that follow it in the reference build (tools/scripts/ref_oob_bytes.py).
    private static readonly byte[] kSpinSpark_Char2 = {
        0xb7, 0x80, 0x83, 0x00, 0x03, 0x01, 0x00, 0x00, 0x0d, 0x10, 0x0c, 0x0c, 0x18, 0x07, 0xfc, 0xf6,
        0xf8, 0x09, 0x16, 0x1a, 0x05, 0x00, 0xfd, 0xfa, 0xf8, 0xfd, 0x0c, 0x1c, 0x05, 0x00, 0x08, 0x10,
        0x05, 0x00, 0x08, 0x10, 0xfc, 0x00, 0x00, 0x00, 0xf8, 0x00, 0xf8, 0x00, 0xf8, 0x00, 0xf8, 0x00,
        0xf8, 0x00, 0xf8, 0x00, 0xfc, 0x00, 0x00, 0x00, 0xf8, 0xf8, 0x00, 0x00, 0xf8, 0xf8, 0x00, 0x00,
        0xf8, 0xf8, 0x00, 0x00, 0x92, 0xff, 0xff, 0xff, 0x8c, 0x8c, 0x8c, 0x8c, 0xd6, 0xd6, 0xd6, 0xd6,
        0x93, 0x93, 0x93, 0x93, 0x22, 0xff, 0xff, 0xff, 0x22, 0x62, 0xa2, 0xe2, 0x24, 0x64, 0xa4, 0xe4,
        0x22, 0x62, 0xa2, 0xe2, 0x34, 0x33, 0x32, 0x31, 0x16, 0x15, 0x14, 0x13, 0x2a, 0x29, 0x28, 0x27,
        0x10, 0x0f, 0x0e, 0x0d, 0x04, 0x02, 0x01, 0x00, 0xd7, 0xb7, 0x80, 0x83, 0x00, 0x00, 0xfa, 0xfa,
        0xf8, 0xf6, 0x00, 0x00, 0xd7, 0xb7, 0x80, 0x83, 0xb7, 0x80, 0x83, 0x00, 0xf8, 0x1b, 0x0c, 0x0c,
        0x04, 0x04, 0xf3, 0x14, 0x20, 0x10, 0x30, 0x20, 0xf8, 0x1f, 0x11, 0x11, 0x08, 0x08, 0xf8, 0x17,
        0x00, 0x00, 0x00, 0x00, 0xf8, 0x00, 0x08, 0xf8, 0x00, 0x08, 0xf0, 0xf0, 0xf0, 0x10, 0x10, 0x10,
        0x00, 0x00, 0x00, 0x00, 0xf0, 0xf0, 0xf0, 0x10, 0x10, 0x10, 0xf8, 0x00, 0x08, 0xf8, 0x00, 0x08,
        0x00, 0x00, 0x00, 0x00, 0xf8, 0x00, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0xf8, 0xf8, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x40, 0x80, 0xc0, 0x00, 0x40, 0x80, 0xc0, 0x00, 0x40, 0x80, 0xc0,
        0x00, 0x00, 0xfc, 0x04, 0xfc, 0x04, 0x00, 0x00, 0xfc, 0xff, 0xf8, 0x00, 0xfa, 0xfe, 0x00, 0x00,
    };

    public static void Ancilla2B_SpinAttackSparkleB(int k)  // 88d8fd
    {
        if (ancilla_L[k] != 0)
        {
            SpinAttackSparkleB_Closer(k);
            return;
        }
        byte flags = 2;
        if (submodule_index == 0)
        {
            byte t2 = (ancilla_item_to_link[k] -= 3);
            if (t2 < 13)
            {
                ancilla_aux_timer[k] = 1;
                ancilla_L[k] = 1;
                ancilla_item_to_link[k] = 0;
                SpinAttackSparkleB_Closer(k);
                return;
            }
            ancilla_step[k] = (t2 < 0x42) ? (byte)3 : (t2 == 0x46) ? (byte)1 : (t2 == 0x43) ? (byte)2 : (byte)0;
            if (Sign8(--ancilla_aux_timer[k]))
            {
                flags = 4;
                ancilla_aux_timer[k] = 2;
            }
        }
        int oam = Oam.GetOamCurPtr(), oam_org = oam;
        int i = ancilla_step[k];
        do
        {
            if (submodule_index == 0)
                swordbeam_arr[i] = (byte)((swordbeam_arr[i] + 4) & 0x3f);
            Point16U pt = Sparkle_PrepOamFromRadial(Ancilla_GetRadialProjection(swordbeam_arr[i], swordbeam_var2));
            Ancilla_SetOam(oam, pt.x, pt.y, kSpinSpark_Char[i], (byte)(flags | (oam_priority_value >> 8)), 0);
            oam += 4;
        } while (--i >= 0);

        if (submodule_index == 0)
        {
            if (!Sign8(--ancilla_arr3[k]))
                goto endif_2;

            ancilla_arr3[k] = 0;
            ancilla_arr1[k] = (byte)((ancilla_arr1[k] + 1) & 3);
            if (ancilla_arr1[k] == 3)
                swordbeam_var1 = (byte)((swordbeam_var1 + 9) & 0x3f);
        }

        byte t;

        t = ancilla_arr1[k];
        if (t != 3)
        {
            Point16U pt = Sparkle_PrepOamFromRadial(Ancilla_GetRadialProjection(swordbeam_var1, swordbeam_var2));
            Ancilla_SetOam(oam, pt.x, pt.y, kSpinSpark_Char2[t], (byte)(4 | (oam_priority_value >> 8)), 0);
        }
    endif_2:
        if (ancilla_item_to_link[k] == 7)
            bytewise_extended_oam[((oam_org - Oam.oam_buf) >> 2) + 3] = 1;
    }

    public static Point16U Sparkle_PrepOamFromRadial(AncillaRadialProjection p)  // 88da17
    {
        Point16U pt;
        pt.y = (ushort)((p.r2 != 0 ? -p.r0 : p.r0) + swordbeam_temp_y - 4 - BG2VOFS_copy2);
        pt.x = (ushort)((p.r6 != 0 ? -p.r4 : p.r4) + swordbeam_temp_x - 4 - BG2HOFS_copy2);
        return pt;
    }

    public static void SpinAttackSparkleB_Closer(int k)  // 88da4c
    {
        if (Sign8(--ancilla_aux_timer[k]))
        {
            ancilla_aux_timer[k] = 1;
            if (++ancilla_item_to_link[k] == 3)
                ancilla_type[k] = 0;
        }
        SpinSpark_Draw(k, 4);
    }

    private static readonly sbyte[] kInitialCaneSpark_X = { 3, 1, 0, 0, 13, 16, 12, 12, 24, 7, -4, -10, -8, 9, 22, 26 };
    private static readonly sbyte[] kInitialCaneSpark_Y = { 5, 0, -3, -6, -8, -3, 12, 28, 5, 0, 8, 16, 5, 0, 8, 16 };
    private static readonly sbyte[] kInitialCaneSpark_Draw_X = { -4, 0, 0, 0, -8, 0, -8, 0, -8, 0, -8, 0, -8, 0, -8, 0 };
    private static readonly sbyte[] kInitialCaneSpark_Draw_Y = { -4, 0, 0, 0, -8, -8, 0, 0, -8, -8, 0, 0, -8, -8, 0, 0 };
    private static readonly byte[] kInitialCaneSpark_Draw_Char = { 0x92, 0xff, 0xff, 0xff, 0x8c, 0x8c, 0x8c, 0x8c, 0xd6, 0xd6, 0xd6, 0xd6, 0x93, 0x93, 0x93, 0x93 };
    private static readonly byte[] kInitialCaneSpark_Draw_Flags = { 0x22, 0xff, 0xff, 0xff, 0x22, 0x62, 0xa2, 0xe2, 0x24, 0x64, 0xa4, 0xe4, 0x22, 0x62, 0xa2, 0xe2 };

    public static void Ancilla30_ByrnaWindupSpark(int k)  // 88db24
    {
        if (submodule_index == 0 && Sign8(--ancilla_aux_timer[k]))
        {
            ancilla_aux_timer[k] = 1;
            if (++ancilla_item_to_link[k] == 17)
            {
                ByrnaWindupSpark_TransmuteToNormal(k);
                return;
            }
        }
        if (ancilla_item_to_link[k] == 0)
            return;

        int j = player_handler_timer;
        if (j == 2)
        {
            byte a2 = (byte)(ancilla_arr3[k] - 1);
            if (Sign8(a2))
            {
                a2 = 0;
                j = 3;
            }
            ancilla_arr3[k] = a2;
        }
        j += link_direction_facing * 2;
        Ancilla_SetXY(k, link_x_coord + kInitialCaneSpark_X[j], link_y_coord + kInitialCaneSpark_Y[j]);
        Point16U pt;
        Ancilla_PrepOamCoord(k, out pt);

        byte a = (byte)((ancilla_item_to_link[k] - 1) & 0xf);
        j = 0;
        if (a != 0)
            j = 4 * ((a != 15) ? (a & 1) + 1 : 3);

        int oam = Oam.GetOamCurPtr();
        for (int i = 0; i < 4; i++, j++)
        {
            if (kInitialCaneSpark_Draw_Char[j] != 255)
            {
                Ancilla_SetOam(oam, (ushort)(pt.x + kInitialCaneSpark_Draw_X[j]), (ushort)(pt.y + kInitialCaneSpark_Draw_Y[j]),
                               kInitialCaneSpark_Draw_Char[j],
                               (byte)(kInitialCaneSpark_Draw_Flags[j] & ~0x30 | (oam_priority_value >> 8)), 0);
                oam += 4;
            }
        }
    }

    private static readonly byte[] kCaneSpark_Transmute_Tab = { 0x34, 0x33, 0x32, 0x31, 0x16, 0x15, 0x14, 0x13, 0x2a, 0x29, 0x28, 0x27, 0x10, 0xf, 0xe, 0xd };

    public static void ByrnaWindupSpark_TransmuteToNormal(int k)  // 88dc21
    {
        ancilla_type[k] = 0x31;
        int j = link_direction_facing << 1;
        swordbeam_arr[0] = kCaneSpark_Transmute_Tab[j + 0];
        swordbeam_arr[1] = kCaneSpark_Transmute_Tab[j + 1];
        swordbeam_arr[2] = kCaneSpark_Transmute_Tab[j + 2];
        swordbeam_arr[3] = kCaneSpark_Transmute_Tab[j + 3];
        ancilla_aux_timer[k] = 0x17;
        ancilla_G[k] = 0;
        ancilla_item_to_link[k] = 0;
        ancilla_arr3[k] = 8;
        ancilla_step[k] = 0;
        ancilla_L[k] = 0;
        ancilla_arr1[k] = 2;
        ancilla_timer[k] = 21;
        swordbeam_var2 = 20;
        Ancilla_Sfx3_Near(0x30);
        Ancilla31_ByrnaSpark(k);
    }

    private static readonly byte[] kCaneSpark_Magic = { 4, 2, 1 };
    private static readonly byte[] kCaneSpark_Char = { 0xd7, 0xb7, 0x80, 0x83 };

    public static void Ancilla31_ByrnaSpark(int k)  // 88dc70
    {
        byte flags = 2;
        if (submodule_index == 0)
        {
            if (current_item_y != 13)
                goto kill_me;
            if (!GameHost.Items.ByrnaNoProtection)   // port: Game.ItemFunctions
                link_disable_sprite_damage = 1;
            if (--ancilla_aux_timer[k] == 0)
            {
                ancilla_aux_timer[k] = 1;
                byte r0 = (GameHost.Items.ByrnaDepletion ?? kCaneSpark_Magic)[link_magic_consumption];   // port: Game.ItemFunctions
                if (ExtStats.On)   // port: Link's counters past the game's limits (mods)
                {
                    if (ExtStats.Magic == 0 || ExtStats.Magic < r0)
                        goto kill_me;
                    if (Sign8(--ancilla_G[k]))
                    {
                        ancilla_G[k] = 0x17;
                        ExtStats.TakeMagic(r0);
                    }
                }
                else
                {
                if (link_magic_power == 0 || (r0 = (byte)(link_magic_power - r0)) >= 0x80)
                    goto kill_me;

                if (Sign8(--ancilla_G[k]))
                {
                    ancilla_G[k] = 0x17;
                    link_magic_power = r0;
                }
                }
                if ((filtered_joypad_H & 0x40) != 0)
                    goto kill_me;
            }
            if (ancilla_step[k] != 3)
            {
                byte a = ++ancilla_item_to_link[k];
                ancilla_step[k] = (a >= 4) ? (byte)3 : (a == 2) ? (byte)1 : (a == 3) ? (byte)2 : (byte)0;
            }
            if (Sign8(--ancilla_arr1[k]))
            {
                ancilla_arr1[k] = 2;
                flags = 4;
            }
        }

        int z = (sbyte)link_z_coord;
        if (z == -1)
            z = 0;
        swordbeam_temp_y = (ushort)(link_y_coord + 12 - z);
        swordbeam_temp_x = (ushort)(link_x_coord + 8);
        if (ancilla_timer[k] == 0)
        {
            ancilla_timer[k] = 21;
            Ancilla_Sfx3_Near(0x30);
        }
        int oam = Oam.GetOamCurPtr();
        int i = ancilla_step[k];
        do
        {
            if (submodule_index == 0)
                swordbeam_arr[i] = (byte)((swordbeam_arr[i] + VersionTables.Byte("kByrnaSpark_Turn", 3)) & 0x3f);
            Point16U pt = Sparkle_PrepOamFromRadial(Ancilla_GetRadialProjection(swordbeam_arr[i], swordbeam_var2));
            Ancilla_SetOam(oam, pt.x, pt.y, kCaneSpark_Char[i], (byte)(flags | (oam_priority_value >> 8)), 0);
            Ancilla_SetXY(k, pt.x + BG2HOFS_copy2, pt.y + BG2VOFS_copy2);
            ancilla_dir[k] = 0;
            Ancilla_CheckSpriteCollision(k);
            oam += 4;
        } while (--i >= 0);
        return;

    kill_me:
        link_disable_sprite_damage = 0;
        ancilla_type[k] = 0;
        link_give_damage = 0;
        return;
    }

    private static readonly sbyte[] kSwordBeam_Yvel2 = { 0, 0, -6, -6 };
    private static readonly sbyte[] kSwordBeam_Xvel2 = { -8, -10, 0, 0 };
    private static readonly byte[] kSwordBeam_Char = { 0xd7, 0xb7, 0x80, 0x83 };
    private static readonly byte[] kSwordBeam_Char2 = { 0xb7, 0x80, 0x83 };

    public static void Ancilla_SwordBeam(int k)  // 88ddc5
    {
        byte flags = 2;

        if (submodule_index == 0)
        {
            Ancilla_SetXY(k, swordbeam_temp_x, swordbeam_temp_y);
            Ancilla_MoveX(k);
            Ancilla_MoveY(k);
            swordbeam_temp_x = Ancilla_GetX(k);
            swordbeam_temp_y = Ancilla_GetY(k);

            if ((ancilla_G[k]++ & 0xf) == 0)
            {
                sound_effect_2 = (byte)(Ancilla_CalculateSfxPan(k) | 1);
            }

            if (Ancilla_CheckSpriteCollision(k) >= 0 || Ancilla_CheckTileCollision(k) != 0)
            {
                int j = ancilla_dir[k];
                Ancilla_SetXY(k,
                    Ancilla_GetX(k) + kSwordBeam_Xvel2[j],
                    Ancilla_GetY(k) + kSwordBeam_Yvel2[j]);
                ancilla_type[k] = 4;
                ancilla_timer[k] = 7;
                ancilla_numspr[k] = 0x10;
                return;
            }
            if (Sign8(--ancilla_aux_timer[k]))
            {
                flags = 4;
                ancilla_aux_timer[k] = 2;
            }
        }

        int oam = Oam.GetOamCurPtr();
        byte s = ancilla_S[k];
        for (int i = 3; i >= 0; i--, oam += 4)
        {
            if (submodule_index == 0)
                swordbeam_arr[i] = (byte)((swordbeam_arr[i] + s) & 0x3f);
            Point16U pt = Sparkle_PrepOamFromRadial(Ancilla_GetRadialProjection(swordbeam_arr[i], swordbeam_var2));
            Ancilla_SetOam(oam, pt.x, pt.y, kSwordBeam_Char[i], (byte)(flags | (oam_priority_value >> 8)), 0);
        }

        if (submodule_index == 0)
        {
            if (!Sign8(--ancilla_arr3[k]))
                goto endif_2;

            ancilla_arr3[k] = 0;
            ancilla_arr1[k] = (byte)((ancilla_arr1[k] + 1) & 3);
            if (ancilla_arr1[k] == 3)
                swordbeam_var1 = (byte)((swordbeam_var1 + s) & 0x3f);
        }

        byte t;

        t = ancilla_arr1[k];
        if (t != 3)
        {
            Point16U pt = Sparkle_PrepOamFromRadial(Ancilla_GetRadialProjection(swordbeam_var1, swordbeam_var2));
            Ancilla_SetOam(oam, pt.x, pt.y, kSwordBeam_Char2[t], (byte)(4 | (oam_priority_value >> 8)), 0);
        }
    endif_2:
        oam -= 4 * 4;
        for (int i = 0; i < 4; i++)
        {
            if (g_ram[oam + i * 4 + 1] != 0xf0)
                return;
        }
        ancilla_type[k] = 0;
    }

    private static readonly sbyte[] kSwordFullChargeSpark_Y = { -8, 27, 12, 12 };
    private static readonly sbyte[] kSwordFullChargeSpark_X = { 4, 4, -13, 20 };
    private static readonly byte[] kSwordFullChargeSpark_Flags = { 0x20, 0x10, 0x30, 0x20 };

    public static void Ancilla0D_SpinAttackFullChargeSpark(int k)  // 88ddca
    {
        ancilla_oam_idx[k] = (byte)Ancilla_AllocateOamFromRegion_A_or_D_or_F(k, 4);

        if (ancilla_timer[k] == 0)
        {
            ancilla_type[k] = 0;
            return;
        }

        int j = link_direction_facing >> 1;

        ushort x = (ushort)(link_x_coord + kSwordFullChargeSpark_X[j] - BG2HOFS_copy2);
        ushort y = (ushort)(link_y_coord + kSwordFullChargeSpark_Y[j] - BG2VOFS_copy2);

        oam_priority_value = (ushort)(kSwordFullChargeSpark_Flags[ancilla_floor[k]] << 8);
        int oam = Oam.GetOamCurPtr();
        Ancilla_SetOam(oam, x, y, 0xd7, (byte)((oam_priority_value >> 8) | 2), 0);
    }

    private static readonly sbyte[] kSomarianBlock_Coll_X = { 0, 0, -8, 8, 0, 0, 0, 0, 8, -8, -8, 8 };
    private static readonly sbyte[] kSomarianBlock_Coll_Y = { -8, 8, 0, 0, 0, 0, 0, 0, -8, 8, -8, 8 };

    public static void Ancilla2C_SomariaBlock(int k)  // 88e365
    {
        if (!Sign8(--ancilla_G[k]))
            return;
        ancilla_G[k] = 0;

        if (ancilla_H[k] != 0)
            goto label_1;
        if (submodule_index == 0 || submodule_index == 8 || submodule_index == 16)
        {
            Ancilla_HandleLiftLogic(k);
        }
        else if (k + 1 == flag_is_ancilla_to_pick_up && ancilla_K[k] != 0)
        {
            if (ancilla_K[k] != 3)
            {
                Ancilla_LatchLinkCoordinates(k, 3);
                Ancilla_LatchAltitudeAboveLink(k);
                ancilla_K[k] = 3;
            }
            Ancilla_LatchCarriedPosition(k);
        }
        if (player_is_indoors != 0)
        {
            if (ancilla_K[k] == 0 && (link_state_bits & 0x80) == 0 && (ancilla_z[k] == 0 || ancilla_z[k] == 0xff))
            {
                if (dung_unk6 != 0)
                {
                    int j = frame_counter & 3;
                    do
                    {
                        byte bak = ancilla_objprio[k];
                        ushort x = (ushort)(Ancilla_GetX(k) + kSomarianBlock_Coll_X[j]);
                        ushort y = (ushort)(Ancilla_GetY(k) + kSomarianBlock_Coll_Y[j]);
                        Ancilla_CheckTileCollision_targeted(k, x, y);
                        ancilla_objprio[k] = bak;
                        if (ancilla_tile_attr[k] == 0xb6 || ancilla_tile_attr[k] == 0xbc)
                        {
                            Ancilla_SetXY(k, x, y);
                            AncillaAdd_SomariaPlatformPoof(k);
                            if (k + 1 == flag_is_ancilla_to_pick_up)
                                flag_is_ancilla_to_pick_up = 0;
                            return;
                        }
                    } while ((j += 4) < 12);
                }
                else
                {
                    if (!SomariaBlock_CheckForSwitch(k) && (ancilla_z[k] == 0 || ancilla_z[k] == 0xff))
                        dung_flag_somaria_block_switch++;
                }
            }
            else
            {
                goto label_1;
            }
        }
        goto after_label_1;
    label_1:
        if (flag_is_ancilla_to_pick_up == k + 1)
            dung_flag_somaria_block_switch = 0;
    after_label_1:

        ushort old_y = Ancilla_LatchYCoordToZ(k);
        byte s1a = ancilla_dir[k];
        byte s1b = ancilla_objprio[k];
        ancilla_objprio[k] = 0;
        bool flag = Ancilla_CheckTileCollision_Class2(k);

        if (player_is_indoors != 0 && ancilla_L[k] != 0 && ancilla_tile_attr[k] == 0x1c)
            ancilla_T[k] = 1;

    label1:
        if (flag && ((link_state_bits & 0x80) == 0 || link_picking_throw_state != 0))
        {
            if (s1b == 0 && ancilla_arr4[k] == 0 && ancilla_z[k] != 0)
            {
                ancilla_arr4[k] = 1;
                int qq = (ancilla_dir[k] == 1) ? 16 : 4;
                if (ancilla_y_vel[k] != 0)
                    ancilla_y_vel[k] = (byte)(Sign8(ancilla_y_vel[k]) ? qq : -qq);
                if (ancilla_x_vel[k] != 0)
                    ancilla_x_vel[k] = (byte)(Sign8(ancilla_x_vel[k]) ? 4 : -4);
                if (ancilla_dir[k] == 1 && ancilla_z[k] != 0)
                {
                    ancilla_y_vel[k] = unchecked((byte)-4);
                    ancilla_L[k] = 2;
                }
            }
        }
        else if ((link_state_bits & 0x80) == 0 && (ancilla_z[k] == 0 || ancilla_z[k] == 0xff))
        {
            ancilla_dir[k] = 16;
            byte bak0 = ancilla_objprio[k];
            Ancilla_CheckTileCollision(k);
            ancilla_objprio[k] = bak0;
            byte a = ancilla_tile_attr[k];
            if (a == 0x26)
            {
                flag = true;
                goto label1;
            }
            else if (a == 0xc || a == 0x1c)
            {
                if (dung_hdr_collision != 3)
                {
                    if (ancilla_floor[k] == 0 && ancilla_z[k] != 0 && ancilla_z[k] != 0xff)
                        ancilla_floor[k] = 1;
                }
                else
                {
                    old_y = (ushort)(Ancilla_GetY(k) + dung_floor_y_vel);
                    Ancilla_SetX(k, (ushort)(Ancilla_GetX(k) + dung_floor_x_vel));
                }
            }
            else if (a == 0x20 || (a & 0xf0) == 0xb0 && a != 0xb6 && a != 0xbc)
            {
                if ((link_state_bits & 0x80) == 0)
                {
                    if (k + 1 == flag_is_ancilla_to_pick_up)
                        flag_is_ancilla_to_pick_up = 0;
                    if (ancilla_timer[k] == 0)
                    {
                        if (link_speed_setting == 18)
                        {
                            link_speed_setting = 0;
                            bitmask_of_dragstate = 0;
                        }
                        ancilla_type[k] = 0;
                        return;
                    }
                }
            }
            else if (a == 8)
            {
                if (k + 1 == flag_is_ancilla_to_pick_up)
                    flag_is_ancilla_to_pick_up = 0;
                if (ancilla_timer[k] == 0)
                {
                    Ancilla_SetY(k, (ushort)(Ancilla_GetY(k) - 24));
                    Ancilla_TransmuteToSplash(k);
                    return;
                }
            }
            else if (a == 0x68 || a == 0x69 || a == 0x6a || a == 0x6b)
            {
                Ancilla_ApplyConveyor(k);
                old_y = Ancilla_GetY(k);
            }
            else
            {
                ancilla_timer[k] = (ancilla_L[k] | ancilla_H[k]) != 0 ? (byte)0 : (byte)2;
            }
        }
        // endif_3
        s1b |= ancilla_objprio[k];

        if ((link_state_bits & 0x80) == 0 && --ancilla_S[k] == 0)
        {
            ancilla_S[k] = 1;
            ancilla_objprio[k] = 0;
            if (Ancilla_CheckBasicSpriteCollision(k) >= 0)
            {
                ancilla_S[k] = 7;
                if (++ancilla_step[k] == 5)
                {
                    SomariaBlock_FizzleAway(k);
                    return;
                }
            }
        }
        Ancilla_SetY(k, old_y);
        ancilla_dir[k] = s1a;
        ancilla_objprio[k] = s1b;

        AncillaDraw_SomariaBlock(k);
    }

    private static readonly sbyte[] kSomarianBlock_Draw_X = { -8, 0, -8, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
    private static readonly sbyte[] kSomarianBlock_Draw_Y = { -8, -8, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
    private static readonly byte[] kSomarianBlock_Draw_Flags = { 0, 0x40, 0x80, 0xc0, 0, 0x40, 0x80, 0xc0, 0, 0x40, 0x80, 0xc0 };

    public static void AncillaDraw_SomariaBlock(int k)  // 88e61b
    {
        if (k + 1 == flag_is_ancilla_to_pick_up && (link_state_bits & 0x80) != 0 && ancilla_K[k] != 3 && link_direction_facing == 0)
        {
            Ancilla_AllocateOamFromRegion_B_or_E(ancilla_numspr[k]);
        }
        else if (sort_sprites_setting != 0 && ancilla_floor[k] != 0 && (ancilla_L[k] != 0 || k + 1 == flag_is_ancilla_to_pick_up && (link_state_bits & 0x80) != 0))
        {
            oam_cur_ptr = 0x8d0;
            oam_ext_cur_ptr = 0xa20 + 0x34;
        }

        Point16U pt;
        Ancilla_PrepAdjustedOamCoord(k, out pt);
        int oam = Oam.GetOamCurPtr(), oam_org = oam;
        int z = (sbyte)ancilla_z[k];
        if (z != 0 && z != -1 && ancilla_K[k] != 3 && ancilla_objprio[k] != 0)
            oam_priority_value = 0x3000;
        pt.y -= (ushort)z;
        int j = ancilla_arr1[k] * 4;
        int r8 = 0;
        do
        {
            Ancilla_SetOam_Safe(oam, (ushort)(pt.x + kSomarianBlock_Draw_X[j]), (ushort)(pt.y + kSomarianBlock_Draw_Y[j]), 0xe9,
                                (byte)(kSomarianBlock_Draw_Flags[j] & ~0x30 | 2 | (oam_priority_value >> 8)), 0);
            oam += 4;
            j++;
        } while ((++r8 & 3) != 0);

        if (SomarianBlock_CheckEmpty(oam_org)
            && !ViewReach.ShowsPastTheC((short)pt.x, (short)pt.y, 8))   // port: gone once off the visible view
        {
            dung_flag_somaria_block_switch = 0;
            ancilla_type[k] = 0;
            if (k + 1 == flag_is_ancilla_to_pick_up)
            {
                flag_is_ancilla_to_pick_up = 0;
                if ((link_state_bits & 128) != 0)
                    link_state_bits = 0;
            }
        }
    }

    private static readonly sbyte[] kSomarianBlock_CheckCover_X = { 0, 0, -4, 4 };
    private static readonly sbyte[] kSomarianBlock_CheckCover_Y = { -4, 4, 0, 0 };

    public static bool SomariaBlock_CheckForSwitch(int k)  // 88e75c
    {
        dung_flag_somaria_block_switch = 0;
        ancilla_arr24[k] = 0;
        for (int j = 3; j >= 0; j--)
        {
            ushort y = (ushort)(Ancilla_GetY(k) + kSomarianBlock_CheckCover_Y[j]);
            ushort x = (ushort)(Ancilla_GetX(k) + kSomarianBlock_CheckCover_X[j]);
            byte bak = ancilla_objprio[k];
            Ancilla_CheckTileCollision_targeted(k, x, y);
            ancilla_objprio[k] = bak;
            byte a = ancilla_tile_attr[k];
            if (a == 0x23 || a == 0x24 || a == 0x25 || a == 0x3b)
                ancilla_arr24[k]++;
        }
        return ancilla_arr24[k] != 4;
    }

    public static void SomariaBlock_FizzleAway(int k)  // 88e9b2
    {
        if (link_speed_setting == 18)
        {
            bitmask_of_dragstate = 0;
            link_speed_setting = 0;
        }
        dung_flag_somaria_block_switch = 0;
        ancilla_type[k] = 0x2d;
        ancilla_aux_timer[k] = 0;
        ancilla_step[k] = 0;
        ancilla_item_to_link[k] = 0;
        ancilla_arr3[k] = 0;
        ancilla_arr1[k] = 0;
        ancilla_R[k] = 0;
        if (k + 1 == flag_is_ancilla_to_pick_up)
        {
            flag_is_ancilla_to_pick_up = 0;
            link_state_bits &= 0x80;
        }
        Ancilla2D_SomariaBlockFizz(k);
    }

    private static readonly sbyte[] kSomariaBlockFizzle_X = { -4, -1, -8, 0, -6, -2 };
    private static readonly sbyte[] kSomariaBlockFizzle_Y = { -4, -1, -4, -4, -4, -4 };
    private static readonly byte[] kSomariaBlockFizzle_Char = { 0x92, 0xff, 0xf9, 0xf9, 0xf9, 0xf9 };
    private static readonly byte[] kSomariaBlockFizzle_Flags = { 6, 0xff, 0x86, 0xc6, 0x86, 0xc6 };

    public static void Ancilla2D_SomariaBlockFizz(int k)  // 88e9e8
    {
        if (Sign8(--ancilla_aux_timer[k]))
        {
            ancilla_aux_timer[k] = 3;
            if (++ancilla_item_to_link[k] == 3)
            {
                ancilla_type[k] = 0;
                return;
            }
        }
        Point16U pt;
        Ancilla_PrepAdjustedOamCoord(k, out pt);
        int oam = Oam.GetOamCurPtr();
        byte z = ancilla_z[k];
        if (z == 0xff)
            z = 0;
        int x = pt.x, y = pt.y - (sbyte)z;
        int j = ancilla_item_to_link[k] * 2;
        for (int i = 0; i < 2; i++, j++, oam += 4)
        {
            if (kSomariaBlockFizzle_Char[j] != 0xff)
            {
                Ancilla_SetOam(oam, (ushort)(x + kSomariaBlockFizzle_X[j]), (ushort)(y + kSomariaBlockFizzle_Y[j]),
                               kSomariaBlockFizzle_Char[j],
                               (byte)(kSomariaBlockFizzle_Flags[j] & ~0x30 | (oam_priority_value >> 8)), 0);
            }
        }
    }

    private static readonly byte[] kSomarianPlatformPoof_Tab0 = { 1, 0, 3, 2 };

    public static void Ancilla39_SomariaPlatformPoof(int k)  // 88ea83
    {
        if (!Sign8(--ancilla_aux_timer[k]))
            return;
        ancilla_type[k] = 0;
        SpriteSpawnInfo info;
        int x = Ancilla_GetX(k) & ~7 | 4, y = Ancilla_GetY(k) & ~7 | 4;
        byte floor = ancilla_floor[k];
        int j = Sprite_SpawnDynamically(k, 0xed, out info);  // wtf
        if (j >= 0)
        {
            player_on_somaria_platform = 0;
            Sprite_SetX(j, x);
            Sprite_SetY(j, y);

            int pos = ((x & 0x1f8) >> 3) + ((y & 0x1f8) << 3) + (floor >= 1 ? 0x1000 : 0);

            int t = 0;
            if ((dung_bg2_attr_table[pos + XY(0, -1)] & 0xf0) != 0xb0)
            {
                t += 1;
                if ((dung_bg2_attr_table[pos + XY(0, 1)] & 0xf0) != 0xb0)
                {
                    t += 1;
                    if ((dung_bg2_attr_table[pos + XY(-1, 0)] & 0xf0) != 0xb0)
                    {
                        t += 1;
                    }
                }
            }
            sprite_D[j] = kSomarianPlatformPoof_Tab0[t];
            sprite_floor[j] = 0;
        }
        else
        {
            AncillaDraw_SomariaBlock(k);
        }
    }

    private static readonly sbyte[] kSomarianBlockDivide_X = { -8, 0, -8, 0, -10, -10, 2, 2, -8, 0, -8, 0, -12, -12, 4, 4 };
    private static readonly sbyte[] kSomarianBlockDivide_Y = { -10, -10, 2, 2, -8, 0, -8, 0, -12, -12, 4, 4, -8, 0, -8, 0 };
    private static readonly byte[] kSomarianBlockDivide_Char = { 0xc6, 0xc6, 0xc6, 0xc6, 0xc4, 0xc4, 0xc4, 0xc4, 0xd2, 0xd2, 0xd2, 0xd2, 0xc5, 0xc5, 0xc5, 0xc5 };
    private static readonly byte[] kSomarianBlockDivide_Flags = { 0xc6, 0x86, 0x46, 6, 0x46, 0xc6, 6, 0x86, 0xc6, 0x86, 0x46, 6, 0x46, 0xc6, 6, 0x86 };

    public static void Ancilla2E_SomariaBlockFission(int k)  // 88eb3e
    {
        if (Sign8(--ancilla_aux_timer[k]))
        {
            ancilla_aux_timer[k] = 3;
            if (++ancilla_item_to_link[k] == 2)
            {
                ancilla_type[k] = 0;
                SomariaBlock_SpawnBullets(k);
                return;
            }
        }
        Point16U pt;
        Ancilla_PrepAdjustedOamCoord(k, out pt);
        int oam = Oam.GetOamCurPtr();

        sbyte z = (sbyte)(ancilla_z[k] + (ancilla_K[k] == 3 && (byte)link_z_coord != 0xff ? (byte)link_z_coord : 0));
        int j = ancilla_item_to_link[k] * 8;
        for (int i = 0; i != 8; i++, j++, oam += 4)
        {
            Ancilla_SetOam(oam, (ushort)(pt.x + kSomarianBlockDivide_X[j]), (ushort)(pt.y + kSomarianBlockDivide_Y[j] - z),
                           kSomarianBlockDivide_Char[j], (byte)(kSomarianBlockDivide_Flags[j] & ~0x30 | (oam_priority_value >> 8)), 0);
        }
    }

    private static readonly byte[] kLampFlame_Draw_Char = { 0x9c, 0x9c, 0xff, 0xff, 0xa4, 0xa5, 0xb2, 0xb3, 0xe3, 0xf3, 0xff, 0xff };
    private static readonly sbyte[] kLampFlame_Draw_Y = { -3, 0, 0, 0, 0, 0, 8, 8, 0, 8, 0, 0 };
    private static readonly sbyte[] kLampFlame_Draw_X = { 4, 10, 0, 0, 1, 9, 2, 7, 4, 4, 0, 0 };

    public static void Ancilla2F_LampFlame(int k)  // 88ec13
    {
        Point16U pt;
        Ancilla_PrepAdjustedOamCoord(k, out pt);
        int oam = Oam.GetOamCurPtr();
        if (ancilla_timer[k] == 0)
        {
            ancilla_type[k] = 0;
            return;
        }
        int j = (ancilla_timer[k] & 0xf8) >> 1;
        do
        {
            if (kLampFlame_Draw_Char[j] != 0xff)
            {
                Ancilla_SetOam(oam, (ushort)(pt.x + kLampFlame_Draw_X[j]), (ushort)(pt.y + kLampFlame_Draw_Y[j]), kLampFlame_Draw_Char[j], (byte)((oam_priority_value >> 8) | 2), 0);
                oam += 4;
            }
        } while ((++j & 3) != 0);
    }

    private static readonly sbyte[] kWaterfallSplash_X = { 0, 0, -4, 4, -7, 7, -9, 17 };
    private static readonly sbyte[] kWaterfallSplash_Y = { -4, 0, -5, -5, -3, -3, 12, 12 };
    private static readonly byte[] kWaterfallSplash_Char = { 0xc0, 0xff, 0xac, 0xac, 0xae, 0xae, 0xbf, 0xbf };
    private static readonly byte[] kWaterfallSplash_Flags = { 0x84, 0xff, 0x84, 0xc4, 0x84, 0xc4, 0x84, 0xc4 };
    private static readonly byte[] kWaterfallSplash_Ext = { 2, 0xff, 2, 2, 2, 2, 0, 0 };

    public static void Ancilla41_WaterfallSplash(int k)  // 88ecaf
    {
        if (!Ancilla_CheckForEntranceTrigger(player_is_indoors != 0 ? 0 : 1))
        {
            ancilla_type[k] = 0;
            return;
        }

        if (submodule_index == 0 && (frame_counter & 7) == 0)
            Ancilla_Sfx2_Near(0x1c);

        draw_water_ripples_or_grass = 1;
        if (!Sign8(link_animation_steps - 6))
            link_animation_steps -= 6;

        if (ancilla_timer[k] == 0)
        {
            ancilla_timer[k] = 2;
            ancilla_item_to_link[k] = (byte)((ancilla_item_to_link[k] + 1) & 3);
        }

        if (player_is_indoors != 0 && (byte)link_y_coord < 0x38)
        {
            Ancilla_SetY(k, 0xd38);
        }
        else
        {
            Ancilla_SetY(k, link_y_coord);
        }
        Ancilla_SetX(k, link_x_coord);

        Point16U pt;
        Ancilla_PrepAdjustedOamCoord(k, out pt);
        int oam = Oam.GetOamCurPtr();

        byte z = (byte)link_z_coord;
        pt.y -= (ushort)(Sign8(z) ? 0 : z);

        int j = ancilla_item_to_link[k] * 2;
        for (int i = 0; i != 2; i++, j++, oam += 4)
        {
            if (kWaterfallSplash_Char[j] != 0xff)
            {
                Ancilla_SetOam(oam, (ushort)(pt.x + kWaterfallSplash_X[j]), (ushort)(pt.y + kWaterfallSplash_Y[j]), kWaterfallSplash_Char[j],
                               (byte)(kWaterfallSplash_Flags[j] | 0x30), kWaterfallSplash_Ext[j]);
            }
        }
    }

    private static readonly sbyte[] kSkullWoodsFire_Draw_Y = { 0, 0, 0, -3 };
    private static readonly byte[] kSkullWoodsFire_Draw_Char = { 0x8e, 0xa0, 0xa2, 0xa4 };
    private static readonly byte[] kSkullWoodsFire_Draw_Ext = { 2, 2, 2, 0 };
    private static readonly sbyte[] kSkullWoodsFire_Draw2_X = {
        -13, -21, -10, -1,  -1,  -1, -16, -27, -4, -16, -6, -25, -16, -27, -4, -16,
        -6, -25, -13, -5, -27, -11, -22,  -3,
    };
    private static readonly sbyte[] kSkullWoodsFire_Draw2_Y = {
        -31, -24, -22,  -1,  -1,  -1, -37, -32, -32, -23, -16, -14, -37, -32, -32, -23,
        -16, -14, -35, -29, -28, -20, -13, -11,
    };
    private static readonly byte[] kSkullWoodsFire_Draw2_Char = {
        0x86, 0x86, 0x86, 0xff, 0xff, 0xff, 0x86, 0x86, 0x86, 0x86, 0x86, 0x86, 0x8a, 0x8a, 0x8a, 0x8a,
        0x8a, 0x8a, 0x9b, 0x9b, 0x9b, 0x9b, 0x9b, 0x9b,
    };
    private static readonly byte[] kSkullWoodsFire_Draw2_Flags = {
        0, 0,    0,    0,    0,    0,    0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0x80, 0x40, 0x40, 0x80, 0x40, 0,
    };
    private static readonly byte[] kSkullWoodsFire_Draw2_Ext = {
        2, 2, 2, 2, 1, 1, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2,
        2, 2, 0, 0, 0, 0, 0, 0,
    };

    public static void Ancilla34_SkullWoodsFire(int k)  // 88ef9a
    {
        if (skullwoodsfire_var4 != 0 && ancilla_item_to_link[k] != 4 && Sign8(--ancilla_aux_timer[k]))
        {
            ancilla_aux_timer[k] = 5;
            ancilla_item_to_link[k]++;
        }
        int oam = Oam.GetOamCurPtr();
        for (int kk = 3; kk >= 0; kk--)  // C: inner 'int k' shadows the outer k
        {
            if (Sign8(--skullwoodsfire_var5[kk]))
            {
                skullwoodsfire_var5[kk] = 5;
                if (skullwoodsfire_var0[kk] == 128)
                    goto endif_2;
                if (++skullwoodsfire_var0[kk] != 0)
                {
                    if (skullwoodsfire_var0[kk] != 4)
                        goto endif_2;
                    skullwoodsfire_var0[kk] = 0;
                }
                skullwoodsfire_var9 -= 8;
                if (skullwoodsfire_var9 < 200 && skullwoodsfire_var4 != 1)
                {
                    skullwoodsfire_var4 = 1;
                    sound_effect_1 = (byte)(kBombos_Sfx[(byte)(0x98 - BG2HOFS_copy2) >> 5] | 0xc);
                }
                if (skullwoodsfire_var9 < 168)
                    skullwoodsfire_var0[kk] = 128;
                skullwoodsfire_x_arr[kk] = skullwoodsfire_var11;
                skullwoodsfire_y_arr[kk] = skullwoodsfire_var9;
                if (sound_effect_1 == 0)
                    sound_effect_1 = (byte)(kBombos_Sfx[(byte)(skullwoodsfire_var11 - BG2HOFS_copy2) >> 5] | 0x2a);
            }
        endif_2:
            if (!Sign8(skullwoodsfire_var0[kk]))
            {
                int j = skullwoodsfire_var0[kk];
                ushort x = (ushort)(skullwoodsfire_x_arr[kk] - BG2HOFS_copy2);
                ushort y = (ushort)(skullwoodsfire_y_arr[kk] - BG2VOFS_copy2 + kSkullWoodsFire_Draw_Y[j]);
                Ancilla_SetOam(oam, x, y, kSkullWoodsFire_Draw_Char[j], 0x32, kSkullWoodsFire_Draw_Ext[j]);
                oam += 4;
                if (kSkullWoodsFire_Draw_Ext[j] != 2)
                {
                    Ancilla_SetOam(oam, (ushort)(x + 8), y, (byte)(kSkullWoodsFire_Draw_Char[j] + 1), 0x32, kSkullWoodsFire_Draw_Ext[j]);
                    oam += 4;
                }
            }
        }

        for (int i = 3; Sign8(skullwoodsfire_var0[i]);)
        {
            if (--i < 0)
            {
                ancilla_type[k] = 0;
                return;
            }
        }

        if (skullwoodsfire_var4 == 0 || ancilla_item_to_link[k] == 4)
            return;

        int jj = ancilla_item_to_link[k] * 6;
        for (int i = 0; i < 6; i++, jj++)
        {
            if (kSkullWoodsFire_Draw2_Char[jj] != 0xff)
            {
                Ancilla_SetOam(oam,
                    (ushort)(168 - BG2HOFS_copy2 + kSkullWoodsFire_Draw2_X[jj]),
                    (ushort)(200 - BG2VOFS_copy2 + kSkullWoodsFire_Draw2_Y[jj]),
                    kSkullWoodsFire_Draw2_Char[jj],
                    (byte)(kSkullWoodsFire_Draw2_Flags[jj] | 0x32), kSkullWoodsFire_Draw2_Ext[jj]);
                oam += 4;
            }
        }
    }

    private static readonly sbyte[] kSuperBombExplode_X = { 0, -16, 0, 16, -24, 24, -16, 0, 16 };
    private static readonly sbyte[] kSuperBombExplode_Y = { 0, -16, -24, -16, 0, 0, 16, 24, 16 };

    public static void Ancilla3A_BigBombExplosion(int k)  // 88f18d
    {
        if (submodule_index == 0 && --ancilla_arr3[k] == 0)
        {
            if (++ancilla_item_to_link[k] == 2)
                Ancilla_Sfx2_Pan(k, 0xc);
            if (ancilla_item_to_link[k] == 11)
            {
                ancilla_type[k] = 0;
                return;
            }
            ancilla_arr3[k] = kBomb_Tab0[ancilla_item_to_link[k]];
        }
        oam_priority_value = 0x3000;
        byte numframes = kBomb_Draw_Tab2[ancilla_item_to_link[k]];
        int j = kBomb_Draw_Tab0[ancilla_item_to_link[k]] * 6;
        ancilla_step[k] = (byte)(j * 2);

        int yy = 0;  // byte offset (C: OamEnt count)
        for (int i = 8; i >= 0; i--)
        {
            ushort x = (ushort)(Ancilla_GetX(k) + kSuperBombExplode_X[i] - BG2HOFS_copy2);
            ushort y = (ushort)(Ancilla_GetY(k) + kSuperBombExplode_Y[i] - BG2VOFS_copy2);
            if (x < 256 && y < 256)
            {
                Ancilla_AllocateOamFromRegion_A_or_D_or_F((byte)(j * 2), 0x18); // wtf
                int oam = Oam.GetOamCurPtr() + yy;
                yy += AncillaDraw_Explosion(oam, j, 0, numframes, 0x32, x, y) - oam;
            }
        }
        if (ancilla_item_to_link[k] == 3 && ancilla_arr3[k] == 1 && ancilla_R[k] == 0)   // port: R 1, a mod's blast for show only
        {
            // Changed so this is reset elsewhere. Some code depends on the value 13.
            byte old = (enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0 ? follower_indicator : (byte)0;
            follower_indicator = 13;
            Dungeon.Bomb_CheckForDestructibles(Ancilla_GetX(k), Ancilla_GetY(k), 0); // r14?
            follower_indicator = old;
        }
    }

    private static readonly sbyte[] kHappinessPond_Start = { 0, 4, 4, 9 };
    private static readonly sbyte[] kHappinessPond_End = { -1, 0, -1, -1 };
    private static readonly sbyte[] kHappinessPond_Xvel = { 0, -12, -6, 6, 12, -9, -5, 0, 5, 9 };
    private static readonly sbyte[] kHappinessPond_Yvel = { -40, -40, -40, -40, -40, -32, -32, -32, -32, -32 };
    private static readonly sbyte[] kHappinessPond_Zvel = { 20, 20, 20, 20, 20, 16, 16, 16, 16, 16 };

    public static void AddHappinessPondRupees(byte arg)  // 898ae0
    {
        int k = Ancilla_AddAncilla(0x42, 9);
        if (k < 0)
            return;
        sound_effect_2 = (byte)(Link_CalculateSfxPan() | 0x13);
        byte sb = kReceiveItemGfx[0x35];
        DecodeAnimatedSpriteTile_variable(sb);
        link_state_bits = 0x80;
        link_picking_throw_state = 0;
        link_direction_facing = 0;
        link_animation_steps = 0;

        for (int i = 0; i < 10; i++)  // memset(happiness_pond_arr1, 0, 10)
            happiness_pond_arr1[i] = 0;

        int j = kHappinessPond_Start[arg], j_end = kHappinessPond_End[arg];
        k = 9;
        do
        {
            happiness_pond_arr1[k] = 1;
            happiness_pond_z_vel[k] = (byte)kHappinessPond_Zvel[j];
            happiness_pond_y_vel[k] = (byte)kHappinessPond_Yvel[j];
            happiness_pond_x_vel[k] = (byte)kHappinessPond_Xvel[j];
            happiness_pond_z[k] = 0;
            happiness_pond_step[k] = 0;
            happiness_pond_timer[k] = 16;
            happiness_pond_item_to_link[k] = 53;
            int x = link_x_coord + 4;
            int y = link_y_coord - 12;
            happiness_pond_x_lo[k] = (byte)x;
            happiness_pond_x_hi[k] = (byte)(x >> 8);
            happiness_pond_y_lo[k] = (byte)y;
            happiness_pond_y_hi[k] = (byte)(y >> 8);
            --k;
        } while (--j != j_end);
    }

    private static readonly sbyte[] kWeathervane_Tab4 = { 8, 10, 9, 4, 11, 12, -10, -8, 4, -6, -10, -4 };
    private static readonly sbyte[] kWeathervane_Tab5 = { 20, 22, 20, 20, 22, 20, 20, 22, 20, 22, 20, 20 };
    private static readonly byte[] kWeathervane_Tab6 = { 0xb0, 0xa3, 0xa0, 0xa2, 0xa0, 0xa8, 0xa0, 0xa0, 0xa8, 0xa1, 0xb0, 0xa0 };
    private static readonly byte[] kWeathervane_Tab8 = { 0, 2, 4, 6, 3, 8, 14, 8, 12, 7, 10, 8 };
    private static readonly byte[] kWeathervane_Tab10 = { 48, 18, 32, 20, 22, 24, 32, 20, 24, 22, 20, 32 };

    public static void AncillaAdd_ExplodingWeatherVane(byte a, byte y)  // 898d11
    {
        int k = Ancilla_AddAncilla(a, y);
        if (k < 0)
            return;

        ancilla_aux_timer[k] = 10;
        ancilla_G[k] = 128;
        ancilla_step[k] = 0;
        ancilla_arr3[k] = 0;
        sound_effect_1 = 0;
        music_control = 0xf2;
        sound_effect_ambient = 0x17;

        weathervane_var1 = 0;
        weathervane_var2 = 0x280;

        for (int i = 11; i >= 0; i--)
        {
            weathervane_arr3[i] = 0;
            weathervane_arr4[i] = (byte)kWeathervane_Tab4[i];
            weathervane_arr5[i] = (byte)kWeathervane_Tab5[i];
            weathervane_arr6[i] = kWeathervane_Tab6[i];
            weathervane_arr7[i] = 7;
            weathervane_arr8[i] = GameHost.World.Inverted ? (byte)0xf8 : kWeathervane_Tab8[i];   // port: inverted (rock X)
            weathervane_arr9[i] = (byte)(GameHost.World.Inverted ? 1 : 2);
            weathervane_arr10[i] = kWeathervane_Tab10[i];
            weathervane_arr11[i] = 1;
            weathervane_arr12[i] = (byte)(i & 1);
        }
    }

    public static int AncillaAdd_SuperBombExplosion(byte a, byte y)  // 898df9
    {
        int k = Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            ancilla_R[k] = 0;
            ancilla_step[k] = 0;
            ancilla_arr25[k] = 0;
            ancilla_L[k] = 0;
            ancilla_arr3[k] = kBomb_Tab0[1];
            ancilla_item_to_link[k] = 1;
            int j = g_ram[0x2CF] | g_ram[0x2D0] << 8;  // WORD(tagalong_var2)
            int yy = tagalong_y_lo[j] | tagalong_y_hi[j] << 8;
            int x = tagalong_x_lo[j] | tagalong_x_hi[j] << 8;
            Ancilla_SetXY(k, x + 8, yy + 16);
        }
        return k;
    }

    public static void AncillaAdd_CapePoof(byte a, byte y)  // 89912c
    {
        int k = Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            ancilla_step[k] = 1;
            link_is_transforming = 1;
            link_cant_change_direction |= 1;
            link_direction = 0;
            link_direction_last = 0;
            ancilla_item_to_link[k] = 0;
            ancilla_aux_timer[k] = 7;
            Ancilla_SetXY(k, link_x_coord, link_y_coord + 4);
        }
    }

    public static void AncillaAdd_BushPoof(ushort x, ushort y)  // 8991c3
    {
        if ((link_item_in_hand & 0x40) == 0)
            return;
        int k = Ancilla_AddAncilla(0x3f, 4);
        if (k >= 0)
        {
            ancilla_item_to_link[k] = 0;
            ancilla_timer[k] = 7;
            sound_effect_1 = (byte)(Link_CalculateSfxPan() | 21);
            Ancilla_SetXY(k, x, y - 2);
        }
    }

    public static void AncillaAdd_EtherSpell(byte a, byte y)  // 8991fc
    {
        int k = Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            ancilla_item_to_link[k] = 0;
            ancilla_arr25[k] = 0;
            ancilla_step[k] = 0;
            flag_custom_spell_anim_active = 1;
            ancilla_aux_timer[k] = 2;
            ancilla_arr3[k] = 3;
            ancilla_y_vel[k] = 127;
            ether_var2 = 40;
            load_chr_halfslot_even_odd = 9;
            ether_var1 = 0x40;
            sound_effect_2 = (byte)(Link_CalculateSfxPan() | 0x26);
            for (int i = 0; i < 8; i++)
                ether_arr1[i] = (byte)(i * 8);
            ether_y = link_y_coord;
            ushort yy = (ushort)(BG2VOFS_copy2 - 16);
            ether_y_adjusted = (ushort)(yy & 0xf0);
            ether_x = link_x_coord;
            ether_x2 = (ushort)(ether_x + 8);
            ether_y2 = (ushort)(link_y_coord - 16);
            ether_y3 = (ushort)(ether_y2 + 0x24);
            Ancilla_SetXY(k, link_x_coord, yy);
        }
    }

    private static readonly sbyte[] kSilverArrowSparkle_X = { -4, -4, 0, 2 };
    private static readonly sbyte[] kSilverArrowSparkle_Y = { 0, 2, -4, -4 };

    public static void AncillaAdd_SilverArrowSparkle(int kin)  // 8997de
    {
        int k = Ancilla_AllocHigh();
        if (k >= 0)
        {
            ancilla_type[k] = 0x3c;
            ancilla_item_to_link[k] = 0;
            ancilla_timer[k] = 4;
            ancilla_floor[k] = link_is_on_lower_level;
            int m = GetRandomNumber();
            int j = ancilla_dir[kin] & 3;
            Ancilla_SetXY(k,
              Ancilla_GetX(kin) + kSilverArrowSparkle_X[j] + (m >> 4 & 7),
              Ancilla_GetY(kin) + kSilverArrowSparkle_Y[j] + (m & 7));
        }
    }

    public static bool AncillaAdd_Splash(byte a, byte y)  // 8998fc
    {
        int k = Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            sound_effect_1 = (byte)(Link_CalculateSfxPan() | 0x24);
            ancilla_item_to_link[k] = 0;
            ancilla_aux_timer[k] = 2;
            if (player_is_indoors != 0 && link_is_in_deep_water == 0)
                link_is_on_lower_level = 0;
            Ancilla_SetXY(k, link_x_coord - 11, link_y_coord + 8);
        }
        return k < 0;
    }

    public static void AncillaAdd_GTCutscene()  // 899b83
    {
        if (((link_state_bits & 0x80) | link_auxiliary_state) != 0 ||
           !GameHost.StoryAnswer(GameHost.kStoryGanonsTower, (link_has_crystals & 0x7f) == 0x7f) ||
            (save_ow_event_info[0x43] & 0x20) != 0)
            return;

        Ancilla_TerminateSparkleObjects();

        if (AncillaAdd_CheckForPresence(0x43))
            return;

        int k = Ancilla_AddAncilla(0x43, 4);
        if (k < 0)
            return;

        for (int i = ExtSpriteSlots.Last; i >= 0; i--)   // port: the game's sprites of the extra slots too (15 with none), not a mod's own
        {
            if (sprite_type[i] == 0x37 && !ExtSpriteSlots.IsMods(i))
                sprite_state[i] = 0;
        }

        for (int i = 0x17; i >= 0; i--)
            breaktowerseal_sparkle_var1[i] = 0xff;
        if (GameHost.World.Inverted)
            save_ow_event_info[0x43] |= 0x20;   // port: the tower's door open at once (FlagAgahnimDoor)
        DecodeAnimatedSpriteTile_variable(0x28);
        palette_sp6r_indoors = 4;
        overworld_palette_aux_or_main = 0x200;
        Palette_Load_SpriteEnvironment_Dungeon();
        flag_update_cgram_in_nmi++;
        flag_is_link_immobilized = 1;
        ancilla_y_subpixel[k] = 0;
        ancilla_x_subpixel[k] = 0;
        ancilla_step[k] = 0;
        breaktowerseal_var5 = 240;
        breaktowerseal_var4 = 0;

        breaktowerseal_var3[0] = 0;

        breaktowerseal_var3[1] = 10;
        breaktowerseal_var3[2] = 22;
        breaktowerseal_var3[3] = 32;
        breaktowerseal_var3[4] = 42;
        breaktowerseal_var3[5] = 54;
        // port: six turn around the seventh, but the scene draws one more, wherever its angle was left: over the first one
        if ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0)
            breaktowerseal_var3[6] = 0;

        Ancilla_SetXY(k, link_x_coord, link_y_coord - 16);
    }

    public static int AncillaAdd_DoorDebris()  // 899c38
    {
        int k = Ancilla_AddAncilla(8, 1);
        if (k >= 0)
        {
            ancilla_arr25[k] = 0;
            ancilla_arr26[k] = 7;
        }
        return k;
    }
}
