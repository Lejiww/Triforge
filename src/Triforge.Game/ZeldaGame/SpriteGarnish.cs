using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Garnish (small visual effects attached to sprites), ported from sprite.c.
/// </summary>
public static partial class Sprite
{
    private static readonly byte[] kGarnish_OamMemSize = {
        0, 4, 4, 4, 4, 4,  4, 4, 4, 4, 4, 4, 4, 4, 4, 4, 4,
        8, 4, 4, 4, 8, 16,
    };

    private static readonly System.Action<int>[] kGarnish_Funcs = {
        Garnish01_FireSnakeTail,
        Garnish02_MothulaBeamTrail,
        Garnish03_FallingTile,
        Garnish04_LaserTrail,
        Garnish_SimpleSparkle,
        Garnish06_ZoroTrail,
        Garnish07_BabasuFlash,
        Garnish08_KholdstareTrail,
        Garnish09_LightningTrail,
        Garnish0A_CannonSmoke,
        Garnish_WaterTrail,
        Garnish0C_TrinexxIceBreath,
        null,
        Garnish0E_TrinexxFireBreath,
        Garnish0F_BlindLaserTrail,
        Garnish10_GanonBatFlame,
        Garnish11_WitheringGanonBatFlame,
        Garnish12_Sparkle,
        Garnish13_PyramidDebris,
        Garnish14_KakKidDashDust,
        Garnish15_ArrghusSplash,
        Garnish16_ThrownItemDebris,
    };

    public static void Garnish_ExecuteSingle(int k)
    {  // 89b0b6
        cur_object_index = (byte)k;
        byte type = garnish_type[k];
        if (type == 0)
            return;
        if ((type == 5 || (submodule_index | flag_unk1) == 0) && garnish_countdown[k] != 0 && --garnish_countdown[k] == 0)
        {
            garnish_type[k] = 0;
            return;
        }
        byte sprsize = kGarnish_OamMemSize[garnish_type[k]];
        if (sort_sprites_setting != 0)
        {
            if (garnish_floor[k] != 0)
                Oam_AllocateFromRegionF(sprsize);
            else
                Oam_AllocateFromRegionD(sprsize);
        }
        else
        {
            Oam_AllocateFromRegionA(sprsize);
        }
        kGarnish_Funcs[garnish_type[k] - 1](k);
        OamOverflow.End();   // port
    }

    private static readonly byte[] kGarnishSparkle_Char = { 0x83, 0xc7, 0x80, 0xb7 };

    public static void Garnish_SparkleCommon(int k, byte shift)
    {
        byte t = (byte)(garnish_countdown[k] >> shift);
        if (Garnish_ReturnIfPrepFails(k, out Point16U pt))
            return;
        int oam = Oam.GetOamCurPtr();
        int j = garnish_sprite[k];
        Oam.SetOamPlain(oam, (byte)pt.x, (byte)pt.y, kGarnishSparkle_Char[t],
                        (byte)((sprite_oam_flags[j] | sprite_obj_prio[j]) & 0xf0 | 4), 0);
    }

    private static readonly byte[] kRunningManDust_Char = { 0xdf, 0xcf, 0xa9 };

    public static void Garnish_DustCommon(int k, byte shift)
    {
        tmp_counter = (byte)(garnish_countdown[k] >> shift);
        if (Garnish_ReturnIfPrepFails(k, out Point16U pt))
            return;
        int oam = Oam.GetOamCurPtr();
        Oam.SetOamPlain(oam, (byte)pt.x, (byte)pt.y, kRunningManDust_Char[tmp_counter], 0x24, 0);
    }

    private static readonly sbyte[] kArrghusSplash_X = { -12, 20, -10, 10, -8, 8, -4, 4 };
    private static readonly sbyte[] kArrghusSplash_Y = { -4, -4, -2, -2, 0, 0, 0, 0 };
    private static readonly byte[] kArrghusSplash_Char = { 0xae, 0xae, 0xae, 0xae, 0xae, 0xae, 0xac, 0xac };
    private static readonly byte[] kArrghusSplash_Flags = { 0x34, 0x74, 0x34, 0x74, 0x34, 0x74, 0x34, 0x74 };
    private static readonly byte[] kArrghusSplash_Ext = { 0, 0, 2, 2, 2, 2, 2, 2 };

    public static void Garnish15_ArrghusSplash(int k)
    {  // 89b178
        if (Garnish_ReturnIfPrepFails(k, out Point16U pt))
            return;
        int oam = Oam.GetOamCurPtr();
        int g = (garnish_countdown[k] >> 1) & 6;
        for (int i = 1; i >= 0; i--, oam += 4)
        {
            int j = i + g;
            Oam.SetOamPlain(oam, (byte)(pt.x + kArrghusSplash_X[j]), (byte)(pt.y + kArrghusSplash_Y[j]), kArrghusSplash_Char[j], kArrghusSplash_Flags[j], kArrghusSplash_Ext[j]);
        }
    }

    public static void Garnish13_PyramidDebris(int k)
    {  // 89b216
        int oam = Oam.GetOamCurPtr();

        int y = (garnish_y_lo[k] << 8) + garnish_y_subpixel[k] + ((sbyte)garnish_y_vel[k] << 4);
        garnish_y_subpixel[k] = (byte)y;
        garnish_y_lo[k] = (byte)(y >> 8);

        int x = (garnish_x_lo[k] << 8) + garnish_x_subpixel[k] + ((sbyte)garnish_x_vel[k] << 4);
        garnish_x_subpixel[k] = (byte)x;
        garnish_x_lo[k] = (byte)(x >> 8);

        garnish_y_vel[k] = (byte)(garnish_y_vel[k] + 3);
        byte t;
        if ((t = (byte)(garnish_x_lo[k] - BG2HOFS_copy2)) >= 248)
        {
            garnish_type[k] = 0;
            return;
        }
        g_ram[oam + 0] = t;  // oam->x
        if ((t = (byte)(garnish_y_lo[k] - BG2VOFS_copy2)) >= 240)
        {
            garnish_type[k] = 0;
            return;
        }
        g_ram[oam + 1] = t;  // oam->y
        g_ram[oam + 2] = 0x5c;
        g_ram[oam + 3] = (byte)((frame_counter << 3) & 0xc0 | 0x34);
        g_ram[0xA20 + ((oam - Oam.oam_buf) >> 2)] = 0;  // bytewise_extended_oam[oam - oam_buf]
    }

    public static void Garnish11_WitheringGanonBatFlame(int k)
    {  // 89b2b2
        if ((submodule_index | flag_unk1) == 0)
            Garnish_SetY(k, (ushort)(Garnish_GetY(k) - 1));
        if (Garnish_ReturnIfPrepFails(k, out Point16U pt))
            return;
        int oam = Oam.GetOamCurPtr();
        Oam.SetOamPlain(oam + 0, (byte)(pt.x + 0), (byte)pt.y, 0xa4, 0x22, 0);
        Oam.SetOamPlain(oam + 4, (byte)(pt.x + 8), (byte)pt.y, 0xa5, 0x22, 0);
    }

    private static readonly byte[] kGanonBatFlame_Idx = {
        7, 6, 5, 4, 5, 4, 5, 4, 5, 4, 5, 4, 5, 4, 5, 4,
        5, 4, 5, 4, 5, 4, 5, 4, 5, 4, 5, 4, 5, 4, 5, 4,
    };
    private static readonly byte[] kGanonBatFlame_Char = { 0xac, 0xac, 0x66, 0x66, 0x8e, 0xa0, 0xa2 };
    private static readonly byte[] kGanonBatFlame_Flags = { 1, 0x41, 1, 0x41, 0, 0, 0 };

    public static void Garnish10_GanonBatFlame(int k)
    {  // 89b306
        if (garnish_countdown[k] == 8)
            garnish_type[k] = 0x11;
        if (Garnish_ReturnIfPrepFails(k, out Point16U pt))
            return;
        int j = kGanonBatFlame_Idx[garnish_countdown[k] >> 3];
        Oam.SetOamPlain(Oam.GetOamCurPtr(), (byte)pt.x, (byte)pt.y, kGanonBatFlame_Char[j], (byte)(kGanonBatFlame_Flags[j] | 0x22), 2);
        Garnish_CheckPlayerCollision(k, pt.x, pt.y);
    }

    private static readonly byte[] kTrinexxIce_Char = { 0xe8, 0xe8, 0xe6, 0xe6, 0xe4, 0xe4, 0xe4, 0xe4, 0xe4, 0xe4, 0xe4, 0xe4 };
    private static readonly byte[] kTrinexxIce_Flags = { 0, 0x40, 0xc0, 0x80 };

    public static void Garnish0C_TrinexxIceBreath(int k)
    {  // 89b34f
        if (garnish_countdown[k] == 0x50 && (submodule_index | flag_unk1) == 0 && !GameHost.Enemies.TrinexxNoIceFloor)   // port: a mod may leave the floor
            Dungeon.Dungeon_UpdateTileMapWithCommonTile(Garnish_GetX(k), (ushort)(Garnish_GetY(k) - 16), 18);
        if (Garnish_ReturnIfPrepFails(k, out Point16U pt))
            return;
        Oam.SetOamPlain(Oam.GetOamCurPtr(), (byte)pt.x, (byte)pt.y, kTrinexxIce_Char[garnish_countdown[k] >> 4],
                        (byte)(kTrinexxIce_Flags[(garnish_countdown[k] >> 2) & 3] | 0x35), 2);
    }

    public static void Garnish14_KakKidDashDust(int k)
    {  // 89b3bc
        Garnish_DustCommon(k, 2);
    }

    public static void Garnish_WaterTrail(int k)
    {  // 89b3c2
        Garnish_DustCommon(k, 3);
    }

    private static readonly byte[] kGarnish_CannonPoof_Char = { 0x8a, 0x86 };
    private static readonly byte[] kGarnish_CannonPoof_Flags = { 0x20, 0x10, 0x30, 0x30 };

    public static void Garnish0A_CannonSmoke(int k)
    {  // 89b3ee
        if (Garnish_ReturnIfPrepFails(k, out Point16U pt))
            return;
        int j = garnish_sprite[k];
        Oam.SetOamPlain(Oam.GetOamCurPtr(), (byte)pt.x, (byte)pt.y, kGarnish_CannonPoof_Char[garnish_countdown[k] >> 3], (byte)(kGarnish_CannonPoof_Flags[j] | 4), 2);
    }

    private static readonly byte[] kLightningTrail_Char = { 0xcc, 0xec, 0xce, 0xee, 0xcc, 0xec, 0xce, 0xee };
    private static readonly byte[] kLightningTrail_Flags = { 0x31, 0x31, 0x31, 0x31, 0x71, 0x71, 0x71, 0x71 };

    public static void Garnish09_LightningTrail(int k)
    {  // 89b429
        if (Garnish_ReturnIfPrepFails(k, out Point16U pt))
            return;
        int j = garnish_sprite[k];
        Oam.SetOamPlain(Oam.GetOamCurPtr(), (byte)pt.x, (byte)pt.y,
                        (byte)(kLightningTrail_Char[j] - (g_ram[0x48E] == 0x20 ? 0x80 : 0)),  // BYTE(dungeon_room_index2)
                        (byte)((frame_counter << 1) & 0xe | kLightningTrail_Flags[j]), 2);
        Garnish_CheckPlayerCollision(k, pt.x, pt.y);
    }

    public static void Garnish_CheckPlayerCollision(int k, int x, int y)
    {  // 89b459
        if ((((k ^ frame_counter) & 7) | countdown_for_blink | link_disable_sprite_damage) != 0)
            return;

        if ((byte)(link_x_coord - BG2HOFS_copy2 - x + 12) < 24 &&
            (byte)(link_y_coord - BG2VOFS_copy2 - y + 22) < 28)
        {
            link_auxiliary_state = 1;
            link_incapacitated_timer = 16;
            link_give_damage = 16;
            link_actual_vel_x ^= 255;
            link_actual_vel_y ^= 255;
        }
    }

    private static readonly byte[] kBabusuFlash_Char = { 0xa8, 0x8a, 0x86, 0x86 };
    private static readonly byte[] kBabusuFlash_Flags = { 0x2d, 0x2c, 0x2c, 0x2c };

    public static void Garnish07_BabasuFlash(int k)
    {  // 89b49e
        if (Garnish_ReturnIfPrepFails(k, out Point16U pt))
            return;
        int j = garnish_countdown[k] >> 3;
        Oam.SetOamPlain(Oam.GetOamCurPtr(), (byte)pt.x, (byte)pt.y, kBabusuFlash_Char[j], kBabusuFlash_Flags[j], 2);
    }

    private static readonly sbyte[] kGarnish_Nebule_XY = { -1, -1, 0 };
    private static readonly byte[] kGarnish_Nebule_Char = { 0x9c, 0x9d, 0x8d };

    public static void Garnish08_KholdstareTrail(int k)
    {  // 89b4c6
        if (Garnish_ReturnIfPrepFails(k, out Point16U pt))
            return;
        int i = garnish_countdown[k] >> 2;
        int j = garnish_sprite[k];
        Oam.SetOamPlain(Oam.GetOamCurPtr(), (byte)(pt.x + kGarnish_Nebule_XY[i]), (byte)(pt.y + kGarnish_Nebule_XY[i]), kGarnish_Nebule_Char[i],
                        (byte)((sprite_oam_flags[j] | sprite_obj_prio[j]) & ~1), 0);
    }

    public static void Garnish06_ZoroTrail(int k)
    {  // 89b4fb
        if (Garnish_ReturnIfPrepFails(k, out Point16U pt))
            return;
        int j = garnish_sprite[k];
        Oam.SetOamPlain(Oam.GetOamCurPtr(), (byte)pt.x, (byte)pt.y, 0x75, (byte)(sprite_oam_flags[j] | sprite_obj_prio[j]), 0);
    }

    public static void Garnish12_Sparkle(int k)
    {  // 89b520
        Garnish_SparkleCommon(k, 2);
    }

    public static void Garnish_SimpleSparkle(int k)
    {  // 89b526
        Garnish_SparkleCommon(k, 3);
    }

    private static readonly byte[] kTrinexxLavaBubble_Char = { 0x83, 0xc7, 0x80, 0x9d };

    public static void Garnish0E_TrinexxFireBreath(int k)
    {  // 89b55d
        if (Garnish_ReturnIfPrepFails(k, out Point16U pt))
            return;
        int j = garnish_sprite[k];
        Oam.SetOamPlain(Oam.GetOamCurPtr(), (byte)pt.x, (byte)pt.y, kTrinexxLavaBubble_Char[garnish_countdown[k] >> 3],
                        (byte)((sprite_oam_flags[j] | sprite_obj_prio[j]) & 0xf0 | 0xe), 0);
    }

    private static readonly byte[] kBlindLaserTrail_Char = { 0x61, 0x71, 0x70, 0x60 };

    public static void Garnish0F_BlindLaserTrail(int k)
    {  // 89b591
        if (Garnish_ReturnIfPrepFails(k, out Point16U pt))
            return;
        int j = garnish_sprite[k];
        Oam.SetOamPlain(Oam.GetOamCurPtr(), (byte)pt.x, (byte)pt.y, kBlindLaserTrail_Char[garnish_oam_flags[k] - 7], (byte)(sprite_oam_flags[j] | sprite_obj_prio[j]), 0);
    }

    private static readonly byte[] kLaserBeamTrail_Char = { 0xd2, 0xf3 };

    public static void Garnish04_LaserTrail(int k)
    {  // 89b5bb
        if (Garnish_ReturnIfPrepFails(k, out Point16U pt))
            return;
        Oam.SetOamPlain(Oam.GetOamCurPtr(), (byte)pt.x, (byte)pt.y, kLaserBeamTrail_Char[garnish_oam_flags[k]], 0x25, 0);
    }

    public static bool Garnish_ReturnIfPrepFails(int k, out Point16U pt)
    {  // 89b5de
        ushort x = (ushort)(Garnish_GetX(k) - BG2HOFS_copy2);
        ushort y = (ushort)(Garnish_GetY(k) - BG2VOFS_copy2);
        pt = default;
        if (x >= 256 || y >= 256)
        {
            garnish_type[k] = 0;
            return true;
        }
        pt.x = x;
        pt.y = (ushort)(y - 16);
        return false;
    }

    private static readonly byte[] kCrumbleTile_XY = { 4, 0, 0, 0, 0 };
    private static readonly byte[] kCrumbleTile_Char = { 0x80, 0xcc, 0xcc, 0xea, 0xca };
    private static readonly byte[] kCrumbleTile_Flags = { 0x30, 0x31, 0x31, 0x31, 0x31 };
    private static readonly byte[] kCrumbleTile_Ext = { 0, 2, 2, 2, 2 };

    public static void Garnish03_FallingTile(int k)
    {  // 89b627
        int j;
        if ((j = garnish_countdown[k]) == 0x1e && (j = (submodule_index | flag_unk1)) == 0)
            Dungeon.Dungeon_UpdateTileMapWithCommonTile(Garnish_GetX(k), (ushort)(Garnish_GetY(k) - 16), 4);
        j >>= 3;
        ushort x = (ushort)(Garnish_GetX(k) + kCrumbleTile_XY[j] - BG2HOFS_copy2);
        ushort y = (ushort)(Garnish_GetY(k) + kCrumbleTile_XY[j] - BG2VOFS_copy2);
        if (x < 256 && y < 256)
            Oam.SetOamPlain(Oam.GetOamCurPtr(), (byte)x, (byte)(y - 16), kCrumbleTile_Char[j], kCrumbleTile_Flags[j], kCrumbleTile_Ext[j]);
    }

    public static void Garnish01_FireSnakeTail(int k)
    {  // 89b6c0
        if (Garnish_ReturnIfPrepFails(k, out Point16U pt))
            return;
        int j = garnish_sprite[k];
        Oam.SetOamPlain(Oam.GetOamCurPtr(), (byte)pt.x, (byte)pt.y, 0x28, (byte)(sprite_oam_flags[j] | sprite_obj_prio[j]), 2);
    }

    public static void Garnish02_MothulaBeamTrail(int k)
    {  // 89b6e1
        int j = garnish_sprite[k];
        Oam.SetOamPlain(Oam.GetOamCurPtr(), (byte)(garnish_x_lo[k] - BG2HOFS_copy2), (byte)(garnish_y_lo[k] - BG2VOFS_copy2), 0xaa,
                        (byte)(sprite_oam_flags[j] | sprite_obj_prio[j]), 2);
    }

    private static readonly short[] kScatterDebris_Draw_X = {
         0,  8,  0,  8, -2,  9, -1,  9, -4,  9, -1, 10, -6,  9, -1, 12,
        -7,  9, -2, 13, -9,  9, -3, 14, -4, -4,  9, 15, -3, -3, -3,  9,
        -4,  4,  6, 10, -1,  4,  6,  7,  0,  2,  4,  7,  1,  1,  5,  7,
         0, -2,  8,  9, -1, -6,  9, 10, -2, -7, 12, 11, -3, -9,  4,  6,
    };
    private static readonly sbyte[] kScatterDebris_Draw_Y = {
          0,  0,  8,  8,   0, -1, 10, 10,   0, -3, 11,  7,   1, -4, 12,  8,
          1, -4, 13,  9,   2, -4, 16, 10,  14, 14, -4, 11,  16, 16, 16, -1,
          2, -5,  5,  1,   3, -7,  8,  2,   4, -8,  4, 10,  -9,  4,  4, 12,
        -10,  4,  8, 14, -12,  4,  8, 15, -15,  3,  8, 17, -17,  1, 18, 15,
    };
    private static readonly byte[] kScatterDebris_Draw_Char = {
        0x58, 0x58, 0x58, 0x58, 0x58, 0x58, 0x58, 0x58, 0x58, 0x58, 0x58, 0x58, 0x58, 0x58, 0x58, 0x58,
        0x48, 0x58, 0x58, 0x58, 0x48, 0x58, 0x58, 0x48, 0x48, 0x48, 0x58, 0x48, 0x48, 0x48, 0x48, 0x48,
        0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59,
        0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59,
    };
    private static readonly byte[] kScatterDebris_Draw_Flags = {
        0x80,    0, 0x80, 0x40, 0x80, 0x40, 0x80,    0,    0, 0xc0,    0, 0x80, 0x80, 0x40, 0x80,    0,
        0x80, 0xc0,    0, 0x80,    0,    0, 0x80,    0, 0x80, 0x80, 0x80, 0x80,    0,    0,    0,    0,
        0x40, 0x40, 0x40,    0, 0x40, 0x40, 0x40,    0, 0x40, 0x40,    0,    0, 0x80,    0, 0x40, 0x40,
        0x40,    0, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40,    0,    0, 0x40,    0,    0,    0,
    };

    public static void Garnish16_ThrownItemDebris(int k)
    {  // 89f0cb
        if (Garnish_ReturnIfPrepFails(k, out Point16U pt))
            return;
        byte r5 = garnish_oam_flags[k];
        if (byte_7E0FC6 >= 3)
            return;
        if (garnish_sprite[k] == 3)
        {
            ScatterDebris_Draw(k, pt);
            return;
        }
        int oam = Oam.GetOamCurPtr();
        tmp_counter = garnish_sprite[k];
        byte bas = (byte)(((garnish_countdown[k] >> 2) ^ 7) << 2);
        if (tmp_counter == 4 || tmp_counter == 2 && player_is_indoors == 0)
            bas += 0x20;
        for (int i = 3; i >= 0; i--, oam += 4)
        {
            int j = i + bas;
            Oam.SetOamHelper1(oam, (ushort)(pt.x + kScatterDebris_Draw_X[j]), (byte)(pt.y + kScatterDebris_Draw_Y[j]),
                              (tmp_counter == 0) ? (byte)0x4E : (tmp_counter >= 0x80) ? (byte)0xF2 : kScatterDebris_Draw_Char[j],
                              (byte)(kScatterDebris_Draw_Flags[j] | r5), 0);
        }
    }

    private static readonly sbyte[] kScatterDebris_Draw_X2 = { -8, 8, 16, -5, 8, 15, -1, 7, 11, 1, 3, 8 };
    private static readonly sbyte[] kScatterDebris_Draw_Y2 = { 7, 2, 12, 9, 2, 10, 11, 2, 11, 7, 3, 8 };
    private static readonly byte[] kScatterDebris_Draw_Char2 = { 0xe2, 0xe2, 0xe2, 0xe2, 0xf2, 0xf2, 0xf2, 0xe2, 0xe2, 0xf2, 0xe2, 0xe2 };
    private static readonly byte[] kScatterDebris_Draw_Flags2 = { 0, 0, 0, 0, 0x80, 0x40, 0, 0x80, 0x40, 0, 0, 0 };

    public static void ScatterDebris_Draw(int k, Point16U pt)
    {  // 89f198
        if (garnish_countdown[k] == 16)
            garnish_type[k] = 0;

        int oam = Oam.GetOamCurPtr();
        int bas = ((garnish_countdown[k] & 0xf) >> 2) * 3;

        for (int i = 2; i >= 0; i--, oam += 4)
        {
            int j = i + bas;
            Oam.SetOamHelper1(oam, (ushort)(pt.x + kScatterDebris_Draw_X2[j]), (byte)(pt.y + kScatterDebris_Draw_Y2[j]),
                              kScatterDebris_Draw_Char2[j], (byte)(kScatterDebris_Draw_Flags2[j] | 0x22), 0);
        }
    }
}
