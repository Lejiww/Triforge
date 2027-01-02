using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.Sprite;
using static Triforge.ZeldaGame.TypeHelpers;

namespace Triforge.ZeldaGame;

/// <summary>sprite_main.c: the enemies.</summary>
public static partial class SpriteMain
{
    // =========================================================================
    // CannonTrooper (sprite type 0x6B)
    // =========================================================================
    public static void Sprite_6B_CannonTrooper(int k)
    {
        if (sprite_C[k] != 0)
        {
            Sprite_Cannonball(k);
            return;
        }
        // port: the C stops here, no room of the game holds one. A mod may put it somewhere (the Randomizer's shuffle of the enemies):
        // the soldier as the cartridge has him (85abec), who faces Link, fires, is thrown back by his shot and walks back to his place.
        byte dir = sprite_D[k];
        if (sprite_delay_aux1[k] != 0)
            sprite_D[k] = kSoldier_DirectionLockSettings[dir];
        CannonTrooper_Draw(k);
        sprite_D[k] = dir;
        if (Sprite_ReturnIfInactive(k))
            return;
        Sprite_CheckDamageToAndFromLink(k);
        switch (sprite_ai_state[k])
        {
            case 0:   // looks where Link is
                sprite_A[k] = 0;
                if (sprite_delay_main[k] != 0)
                    break;
                sprite_ai_state[k]++;
                sprite_delay_main[k] = 0x60;
                sprite_D[k] = Sprite_DirectionToFaceLink(k);
                if (dir != sprite_D[k] && ((dir ^ sprite_D[k]) & 2) == 0)   // (behind him: he turns by his side)
                    sprite_delay_aux1[k] = 12;
                break;
            case 1:   // aims, then fires
                if (sprite_delay_main[k] != 0)
                {
                    sprite_A[k] = (byte)(sprite_delay_main[k] >= 0x30 ? 0 : 2);
                    break;
                }
                sprite_ai_state[k]++;
                sprite_delay_main[k] = 4;
                CannonTrooper_Fire(k);
                break;
            case 2:   // thrown back
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 32;
                }
                sprite_x_vel[k] = (byte)kCannonTrooper_Recoil_Xvel[dir];
                sprite_y_vel[k] = (byte)kCannonTrooper_Recoil_Yvel[dir];
                Sprite_MoveXY(k);
                break;
            case 3:
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 16;
                }
                break;
            case 4:   // walks back to his place
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 0;
                    sprite_delay_main[k] = 0x80;
                }
                sprite_x_vel[k] = (byte)kCannonTrooper_Walk_Xvel[dir];
                sprite_y_vel[k] = (byte)kCannonTrooper_Walk_Yvel[dir];
                Sprite_MoveXY(k);
                sprite_A[k] = (byte)(frame_counter >> 2 & 1);
                break;
        }
    }

    private static readonly sbyte[] kCannonTrooper_Recoil_Xvel = { -32, 32, 0, 0 };
    private static readonly sbyte[] kCannonTrooper_Recoil_Yvel = { 0, 0, -32, 32 };
    private static readonly sbyte[] kCannonTrooper_Walk_Xvel = { 8, -8, 0, 0 };
    private static readonly sbyte[] kCannonTrooper_Walk_Yvel = { 0, 0, 8, -8 };
    private static readonly sbyte[] kCannonTrooper_Ball_X = { 16, -16, 0, 0 };
    private static readonly sbyte[] kCannonTrooper_Ball_Y = { 0, 0, 8, -16 };
    private static readonly sbyte[] kCannonTrooper_Ball_Xvel = { 24, -24, 0, 0 };
    private static readonly sbyte[] kCannonTrooper_Ball_Yvel = { 0, 0, 24, -24 };

    private static void CannonTrooper_Fire(int k)  // 85ac83
    {
        int j = Sprite_SpawnDynamically(k, 0x6b, out SpriteSpawnInfo info);
        if (j < 0)
            return;
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x7);
        sprite_C[j] = 1;
        int dir = sprite_D[k];
        Sprite_SetX(j, (ushort)(info.r0_x + kCannonTrooper_Ball_X[dir]));
        Sprite_SetY(j, (ushort)(info.r2_y + kCannonTrooper_Ball_Y[dir]));
        sprite_x_vel[j] = (byte)kCannonTrooper_Ball_Xvel[dir];
        sprite_y_vel[j] = (byte)kCannonTrooper_Ball_Yvel[dir];
        sprite_flags2[j] = (byte)(sprite_flags2[j] & 0xf0 | 1);
        sprite_flags3[j] |= 0x47;
        sprite_defl_bits[j] |= 0x44;
        sprite_delay_main[j] = 32;
    }

    // five pieces for each of his twelve pictures: right 9-11, left 3-5, down 0-2, up 6-8
    private static readonly sbyte[] kCannonTrooper_Draw_X = {
        -4, 4, 0, 0, 0, -4, 4, 0, 0, 0, -4, 4, 0, 0, 12, 4, 4, -8, -8, -8,
        4, 4, -8, -8, -8, 4, 4, -8, 9, 9, 0, -4, 4, 0, 0, 0, -4, 4, 0, 0,
        0, -4, 4, 0, -5, -4, -4, 8, 8, 8, -4, -4, 8, 8, 8, -4, -4, 8, -1, -1,
    };
    private static readonly sbyte[] kCannonTrooper_Draw_Y = {
        0, 0, -9, 7, 7, 0, 0, -9, 7, 7, 0, 0, -9, 7, -3, 0, -9, 0, 0, 0,
        0, -9, 0, 0, 0, 0, -9, 0, 0, 0, -12, 0, 0, -9, -9, -12, 0, 0, -9, -9,
        -12, 0, 0, -9, -3, 0, -9, 0, 0, 0, 0, -9, 0, 0, 0, 0, -9, 0, 0, 0,
    };
    private static readonly byte[] kCannonTrooper_Draw_Char = {
        0x46, 0x46, 0x00, 0x24, 0x24, 0x48, 0x49, 0x00, 0x24, 0x24, 0x46, 0x06, 0x00, 0x24, 0x2f, 0x4e, 0x02, 0x26, 0x26, 0x26,
        0x60, 0x02, 0x26, 0x26, 0x26, 0x08, 0x02, 0x26, 0x2f, 0x2f, 0x28, 0x64, 0x64, 0x04, 0x04, 0x28, 0x66, 0x67, 0x04, 0x04,
        0x28, 0x0a, 0x64, 0x04, 0x2f, 0x4e, 0x02, 0x26, 0x26, 0x26, 0x60, 0x02, 0x26, 0x26, 0x26, 0x08, 0x02, 0x26, 0x2f, 0x2f,
    };
    private static readonly byte[] kCannonTrooper_Draw_Flags = {
        0x00, 0x40, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x40, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x40, 0x00, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40,
    };
    private static readonly byte[] kCannonTrooper_Draw_Big = {
        2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 0, 2, 2, 2, 2, 2,
        2, 2, 2, 2, 2, 2, 2, 2, 0, 0, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2,
        2, 2, 2, 2, 0, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 0, 0,
    };
    private static readonly byte[] kCannonTrooper_Draw_Gfx = { 9, 3, 0, 6 };

    private static void CannonTrooper_Draw(int k)  // 85aef9
    {
        PrepOamCoordsRet info = default;
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr(), first = (kCannonTrooper_Draw_Gfx[sprite_D[k]] + sprite_A[k]) * 5;
        for (int i = 4; i >= 0; i--, oam += 4)
        {
            int j = first + i;
            byte ch = kCannonTrooper_Draw_Char[j], flags = (byte)(kCannonTrooper_Draw_Flags[j] | info.flags);
            if (ch is >= 0x24 and <= 0x28)   // the cannon: its own colors
                flags = (byte)(flags & 0xf1 | 6);
            Oam.SetOamHelper0(oam, (ushort)(info.x + kCannonTrooper_Draw_X[j]), (ushort)(info.y + kCannonTrooper_Draw_Y[j]), ch, flags, kCannonTrooper_Draw_Big[j]);
        }
    }

    private static void Sprite_Cannonball(int k)  // 85ab54
    {
        SpriteDraw_SingleLarge(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        Sprite_MoveXY(k);
        if (sprite_delay_main[k] == 30) {
            Sprite_SpawnPoofGarnish(k);
        } else if (sprite_delay_main[k] == 0 && Sprite_CheckTileCollision(k) != 0) {
            sprite_state[k] = 0;
            sprite_x_lo[k] += 4;
            sprite_y_lo[k] += 4;
            Sprite_PlaceRupulseSpark_2(k);
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x5);
        }
        Sprite_CheckDamageToAndFromLink(k);
    }

    // =========================================================================
    // KingHelmasaurFireball (sprite type 0x70)
    // =========================================================================
    private static readonly byte[] kHelmasaurFireball_Char = { 0xcc, 0xcc, 0xca };
    private static readonly byte[] kHelmasaurFireball_Flags = { 0x33, 0x73 };
    private static readonly byte[] kHelmasaurFireball_Gfx = { 2, 2, 1, 0 };

    public static void Sprite_63_DebirandoPit(int k)
    {
        PointU8 pt;
        Sprite_DirectionToFaceLink(k, out pt);
        if ((byte)(pt.y + 0x20) < 0x40 && (byte)(pt.x + 0x20) < 0x40)
            Oam_AllocateFromRegionB(16);
        DebirandoPit_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        int j = sprite_head_dir[k];
        if (sprite_state[j] == 6)
        {
            sprite_state[k] = sprite_state[j];
            sprite_delay_main[k] = sprite_delay_main[j];
            sprite_flags2[k] += 4;
            return;
        }
        if (sprite_graphics[k] < 3 && Sprite_CheckDamageToLink_same_layer(k))
        {
            Player.Link_CancelDash();
            if ((filtered_joypad_L & 16) == 0)
                link_prevent_from_moving = 1;
            Sprite_ApplySpeedTowardsLink(k, 16);
            byte v = sprite_y_vel[k];
            int t;
            sprite_A[k] = (byte)(t = (sign8(v) ? (byte)(-(sbyte)v) : v) + sprite_A[k]);
            if (t >= 256)
                drag_player_y = (ushort)(sign8(v) ? 1 : -1);
            v = sprite_x_vel[k];
            sprite_B[k] = (byte)(t = (sign8(v) ? (byte)(-(sbyte)v) : v) + sprite_B[k]);
            if (t >= 256)
                drag_player_x = (ushort)(sign8(v) ? 1 : -1);
        }
        switch (sprite_ai_state[k])
        {
            case 0: // closed
                sprite_graphics[k] = 6;
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 1;
                    sprite_delay_main[k] = 63;
                }
                break;
            case 1: // opening
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 2;
                    sprite_delay_main[k] = 255;
                }
                else
                    sprite_graphics[k] = kDebirandoPit_OpeningGfx[sprite_delay_main[k] >> 4];
                break;
            case 2: // open
                if ((frame_counter & 15) == 0 && ++sprite_graphics[k] >= 3)
                    sprite_graphics[k] = 0;
                if (sprite_delay_main[k] == 0)
                {
                    sprite_delay_main[k] = 63;
                    sprite_ai_state[k] = 3;
                }
                break;
            case 3: // closing
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 0;
                    sprite_delay_main[k] = 32;
                }
                else
                    sprite_graphics[k] = kDebirandoPit_ClosingGfx[sprite_delay_main[k] >> 4];
                break;
        }
    }

    private static readonly short[] kDebirandoPit_Draw_X = {
        -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, 0, 8, 0, 8,
        0, 8,  0, 8, -8, 8, -8, 8,
    };
    private static readonly short[] kDebirandoPit_Draw_Y = {
        -8, -8, 8, 8, -8, -8, 8, 8, -8, -8, 8, 8, 0, 0, 8, 8,
        0,  0, 8, 8, -8, -8, 8, 8,
    };
    private static readonly byte[] kDebirandoPit_Draw_Char = {
        4,    4,    4,    4, 0x22, 0x22, 0x22, 0x22, 2, 2, 2, 2, 0x29, 0x29, 0x29, 0x29,
        0x39, 0x39, 0x39, 0x39, 0x2a, 0x2a, 0x2a, 0x2a,
    };
    private static readonly byte[] kDebirandoPit_Draw_Flags = {
        0, 0x40, 0x80, 0xc0, 0, 0x40, 0x80, 0xc0, 0, 0x40, 0x80, 0xc0, 0, 0x40, 0x80, 0xc0,
        0, 0x40, 0x80, 0xc0, 0, 0x40, 0x80, 0xc0,
    };
    private static readonly byte[] kDebirandoPit_Draw_Big = { 2, 2, 2, 0, 0, 2 };
    private static void DebirandoPit_Draw(int k)  // 8586e4
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int g = sprite_graphics[k];
        if (g == 6)
            return;
        int oam = Oam.GetOamCurPtr();
        byte big = kDebirandoPit_Draw_Big[g];
        for (int i = 3; i >= 0; i--, oam += 4)
        {
            int j = g * 4 + i;
            Oam.SetOamHelper0(oam, (ushort)(info.x + kDebirandoPit_Draw_X[j]),
                              (ushort)(info.y + kDebirandoPit_Draw_Y[j]),
                              kDebirandoPit_Draw_Char[j],
                              (byte)(kDebirandoPit_Draw_Flags[j] | info.flags), big);
        }
    }

    // =========================================================================
    // Debirando (sprite type 0x64)
    // =========================================================================
    private static readonly byte[] kDebirando_Emerge_Gfx = { 1, 0 };
    private static readonly byte[] kDebirando_Submerge_Gfx = { 0, 1 };

    public static void Sprite_64_Debirando(int k)
    {
        Debirando_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        switch (sprite_ai_state[k])
        {
            case 0: // under sand
                sprite_ignore_projectile[k] = sprite_delay_main[k];
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 31;
                }
                break;
            case 1: // emerge
                Sprite_CheckDamageToAndFromLink(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 128;
                }
                else
                    sprite_graphics[k] = kDebirando_Emerge_Gfx[sprite_delay_main[k] >> 4];
                break;
            case 2: // fireball
                Sprite_CheckDamageToAndFromLink(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_delay_main[k] = 31;
                    sprite_ai_state[k]++;
                }
                else
                {
                    if ((sprite_delay_main[k] & 31 | sprite_G[k] | submodule_index | sprite_pause[k] | flag_unk1) == 0)
                        Sprite_SpawnFireball(k);
                    sprite_graphics[k] = (byte)((++sprite_subtype2[k] >> 3 & 1) + 2);
                }
                break;
            case 3: // submerge
                Sprite_CheckDamageToAndFromLink(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 0;
                    sprite_delay_main[k] = 223;
                }
                else
                    sprite_graphics[k] = kDebirando_Submerge_Gfx[sprite_delay_main[k] >> 4];
                break;
        }
    }

    private static readonly sbyte[] kDebirando_Draw_X = { 0, 8, 0, 8, 0, 0, 0, 8, 0, 0, 0, 0, 0, 0, 0, 0 };
    private static readonly sbyte[] kDebirando_Draw_Y = { 2, 2, 6, 6, -2, -2, 6, 6, -4, -4, -4, -4, -4, -4, -4, -4 };
    private static readonly byte[] kDebirando_Draw_Char = { 0, 0, 0xd8, 0xd8, 0, 0, 0xd9, 0xd9, 0, 0, 0, 0, 0x20, 0x20, 0x20, 0x20 };
    private static readonly byte[] kDebirando_Draw_Flags = { 1, 0x41, 0, 0x40, 1, 1, 0, 0x40, 1, 1, 1, 1, 1, 1, 1, 1 };
    private static readonly byte[] kDebirando_Draw_Big = { 0, 0, 0, 0, 2, 2, 0, 0, 2, 2, 2, 2, 2, 2, 2, 2 };
    private static void Debirando_Draw(int k)  // 858857
    {
        if (sprite_ai_state[k] == 0)
            return;
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int d = sprite_graphics[k] * 4;
        for (int i = 3; i >= 0; i--, oam += 4)
        {
            int j = d + i;
            byte f = kDebirando_Draw_Flags[j];
            Oam.SetOamHelper0(oam,
                              (ushort)(info.x + kDebirando_Draw_X[j]),
                              (ushort)(info.y + kDebirando_Draw_Y[j]),
                              kDebirando_Draw_Char[j],
                              (byte)((f ^ info.flags) & ((f & 0xf) == 0 ? 0xf0 : 0xff)),
                              kDebirando_Draw_Big[j]);
        }
    }

    public static void Sprite_5D_Roller_VerticalDownFirst(int k)
    {
        sprite_graphics[k] = (byte)((sprite_subtype2[k] >> 1 & 1) | (sprite_D[k] & 2));
        SpikeRoller_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        Sprite_CheckDamageToAndFromLink(k);
        if (sprite_delay_main[k] == 0)
        {
            sprite_delay_main[k] = 112;
            sprite_D[k] ^= 1;
        }
        int j = sprite_D[k];
        sprite_x_vel[k] = (byte)kSpikeRoller_XYvel[j];
        sprite_y_vel[k] = (byte)kSpikeRoller_XYvel[j + 2];
        Sprite_MoveXY(k);
        sprite_subtype2[k]++;
    }

    private static readonly byte[] kSpikeRoller_Draw_X = {
        0,    0,    0,    0,    0,    0,    0,    0, 0,    0,    0,    0,    0,    0,    0,    0,
        0, 0x10, 0x20, 0x30, 0x40, 0x50, 0x60, 0x70, 0, 0x10, 0x20, 0x30, 0x40, 0x50, 0x60, 0x70,
    };
    private static readonly byte[] kSpikeRoller_Draw_Y = {
        0, 0x10, 0x20, 0x30, 0x40, 0x50, 0x60, 0x70, 0, 0x10, 0x20, 0x30, 0x40, 0x50, 0x60, 0x70,
        0,    0,    0,    0,    0,    0,    0,    0, 0,    0,    0,    0,    0,    0,    0,    0,
    };
    private static readonly byte[] kSpikeRoller_Draw_Char = {
        0x8e, 0x9e, 0x9e, 0x9e, 0x9e, 0x9e, 0x9e, 0x8e, 0x8e, 0x9e, 0x9e, 0x9e, 0x9e, 0x9e, 0x9e, 0x8e,
        0x88, 0x89, 0x89, 0x89, 0x89, 0x89, 0x89, 0x88, 0x88, 0x89, 0x89, 0x89, 0x89, 0x89, 0x89, 0x88,
    };
    private static readonly byte[] kSpikeRoller_Draw_Flags = {
        0, 0, 0, 0x80, 0, 0, 0, 0x80, 0x40, 0x40, 0x40, 0xc0, 0x40, 0x40, 0x40, 0xc0,
        0, 0, 0, 0x40, 0, 0, 0, 0x40, 0x80, 0x80, 0x80, 0xc0, 0x80, 0x80, 0x80, 0xc0,
    };
    private static void SpikeRoller_Draw(int k)  // 858ee3
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int g = sprite_graphics[k];
        byte chr = kSpikeRoller_Draw_Char[g * 8];

        for (int i = sprite_ai_state[k] != 0 ? 7 : 3; i >= 0; i--, oam += 4)
        {
            int j = g * 8 + i;
            Oam.SetOamHelper0(oam,
                              (ushort)(info.x + kSpikeRoller_Draw_X[j]),
                              (ushort)(info.y + kSpikeRoller_Draw_Y[j]),
                              chr != 0 ? chr : kSpikeRoller_Draw_Char[j],
                              (byte)(kSpikeRoller_Draw_Flags[j] | info.flags), 2);
            chr = 0;
        }
    }

    // =========================================================================
    // Beamos (sprite type 0x61)
    // =========================================================================
    public static void Sprite_61_Beamos(int k)
    {
        if (sprite_C[k] == 1)
        {
            Sprite_Beamos_Laser(k);
            return;
        }
        else if (sprite_C[k] != 0)
        {
            Sprite_Beamos_LaserHit(k);
            return;
        }
        Beamos_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        Sprite_CheckTileCollision(k);
        Sprite_CheckDamageToLink(k);
        switch (sprite_ai_state[k])
        {
            case 0:
                if (((k ^ frame_counter) & 3) == 0)
                {
                    Sprite_SpawnProbeAlways(k, sprite_D[k]);
                    sprite_D[k]++;
                }
                sprite_D[k] &= 63;
                break;
            case 3:
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 4;
                    sprite_delay_main[k] = 80;
                    SpritePrep_LoadPalette(k);
                }
                else
                {
                    if (sprite_delay_main[k] == 15)
                        Beamos_FireLaser(k);
                    sprite_oam_flags[k] ^= (byte)(sprite_delay_main[k] >> 1 & 0xe);
                }
                break;
            default:
                if (sprite_delay_main[k] == 0)
                    sprite_ai_state[k] = 0;
                break;
        }
    }

    private static readonly sbyte[] kBeamos_Draw_Y = { -16, 0 };
    private static readonly sbyte[] kBeamos_Draw_Char = { 0x48, 0x68 };
    private static void Beamos_Draw(int k)  // 859068
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int spr_offs = 0;
        if (sprite_D[k] < 0x20)
        {
            Oam_AllocateFromRegionB(12);
            spr_offs = 1;
        }
        else
        {
            Oam_AllocateFromRegionC(12);
        }
        int oam = Oam.GetOamCurPtr() + spr_offs * 4;
        for (int i = 1; i >= 0; i--, oam += 4)
            Oam.SetOamHelper0(oam, info.x, (ushort)(info.y + kBeamos_Draw_Y[i]), (byte)kBeamos_Draw_Char[i], info.flags, 2);
        SpriteDraw_Beamos_Eyeball(k, ref info);
    }

    private static readonly sbyte[] kBeamosEyeball_Draw_X = {
        -1,  0,  1,  2,  3,  4,  5, 7, 8, 10, 11, 12, 13, 14, 15, 16,
        17, 15, 14, 13, 12, 11, 10, 8, 7,  5,  4,  3,  2,  1,  0, -2,
    };
    private static readonly sbyte[] kBeamosEyeball_Draw_Y = {
        11, 12, 13, 14, 14, 15, 15, 15, 15, 15, 15, 14, 14, 13, 12, 11,
        10,  9,  8,  7,  7,  6,  6,  6,  6,  6,  6,  7,  7,  8,  9, 10,
    };
    private static readonly byte[] kBeamosEyeball_Draw_Char = {
        0x5b, 0x5b, 0x5a, 0x5a, 0x4b, 0x4b, 0x4a, 0x4a, 0x4a, 0x4a, 0x4b, 0x4b, 0x5a, 0x5a, 0x5b, 0x5b,
        0x5b, 0x5b, 0x4c, 0x4c, 0x4c, 0x4c, 0x4c, 0x4c, 0x5b, 0x5b, 0x4c, 0x4c, 0x4c, 0x4c, 0x4c, 0x4c,
    };
    private static readonly byte[] kBeamosEyeball_Draw_Flags = {
        0,    0,    0,    0,    0,    0,    0,    0, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40,
        0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40,    0,    0,    0,    0,    0,    0,    0,    0,
    };
    private static void SpriteDraw_Beamos_Eyeball(int k, ref PrepOamCoordsRet info)  // 859151
    {
        int n = (sprite_D[k] < 0x20) ? 0 : 2;
        int oam = Oam.GetOamCurPtr() + n * 4;
        int i = sprite_D[k] >> 1;
        dungmap_var7 = (ushort)(dungmap_var7 & 0xff00 | (byte)(kBeamosEyeball_Draw_X[i] - 3));
        g_ram[oam + 0] = (byte)((byte)dungmap_var7 + info.x);
        dungmap_var7 = (ushort)(dungmap_var7 & 0xff | (byte)(kBeamosEyeball_Draw_Y[i] - 18) << 8);
        g_ram[oam + 1] = (byte)((byte)(dungmap_var7 >> 8) + info.y);
        g_ram[oam + 2] = kBeamosEyeball_Draw_Char[i];
        g_ram[oam + 3] = (byte)(info.flags & 0x31 | 0xA | kBeamosEyeball_Draw_Flags[i]);
        oam_cur_ptr += (ushort)(n * 4);
        oam_ext_cur_ptr += (ushort)n;
        Sprite_CorrectOamEntries(k, 0, 0);
    }

    private static void Beamos_FireLaser(int k)  // 858fc2
    {
        if (sprite_limit_instance >= 4)
            return;
        SpriteSpawnInfo info;
        int j, t;
        if ((j = Sprite_SpawnDynamically(k, 0x61, out info)) < 0)
            return;
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x19);
        Sprite_SetX(j, info.r0_x + (sbyte)(byte)dungmap_var7);
        Sprite_SetY(j, info.r2_y + (sbyte)(byte)(dungmap_var7 >> 8));
        Sprite_ApplySpeedTowardsLink(j, 0x20);
        sprite_flags2[j] = 0x3f;
        sprite_flags4[j] = 0x54;
        sprite_C[j] = 1;
        sprite_defl_bits[j] = 0x48;
        sprite_oam_flags[j] = 3;
        sprite_bump_damage[j] = 4;
        sprite_delay_aux1[j] = 12;
        sprite_graphics[j] = (byte)(t = sprite_limit_instance++);
        for (int i = 0; i < 32; i++) {
            Set_beamos_x_lo(t * 32 + i, sprite_x_lo[j]);
            beamos_x_hi[t * 32 + i] = sprite_x_hi[j];
            Set_beamos_y_lo(t * 32 + i, sprite_y_lo[j]);
            beamos_y_hi[t * 32 + i] = sprite_y_hi[j];
        }
    }

    private static void BeamosLaser_Draw(int k)  // 85925b
    {
        PrepOamCoordsRet info = new();
        Sprite_PrepOamCoord(k, ref info);
        int oam = Oam.GetOamCurPtr();
        int g = sprite_graphics[k];
        for (int i = 31; i >= 0; i--, oam += 4)
        {
            int j = g * 32 + i;
            ushort x = (ushort)((Ram.Get_beamos_x_lo(j) | Ram.Get_beamos_x_hi(j) << 8) - BG2HOFS_copy2);
            ushort y = (ushort)((Ram.Get_beamos_y_lo(j) | Ram.Get_beamos_y_hi(j) << 8) - BG2VOFS_copy2);
            Oam.SetOamHelper0(oam, x, y, 0x5c, info.flags, 0);
        }
    }

    private static void Sprite_Beamos_Laser(int k)
    {
        if (sprite_delay_aux1[k] != 0) return;
        BeamosLaser_Draw(k);
        if (sprite_state[k] == 0)
        {
            sprite_limit_instance--;
            return;
        }
        if (Sprite_ReturnIfInactive(k)) return;
        for (int i = 3; i >= 0; i--)
        {
            int t = (sprite_subtype2[k]++ & 31) + sprite_graphics[k] * 32;
            Ram.Set_beamos_y_hi(t, sprite_y_hi[k]);
            Ram.Set_beamos_y_lo(t, sprite_y_lo[k]);
            Ram.Set_beamos_x_hi(t, sprite_x_hi[k]);
            Ram.Set_beamos_x_lo(t, sprite_x_lo[k]);
            Sprite_MoveXY(k);
        }
        if (sprite_delay_main[k] != 0)
        {
            if (sprite_delay_main[k] == 1)
            {
                sprite_state[k] = 0;
                sprite_limit_instance--;
            }
            return;
        }
        if (!Sprite_CheckDamageToLink_same_layer(k) && Sprite_CheckTileCollision(k) == 0)
            return;
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x26);
        sprite_delay_main[k] = 16;
        Sprite_ZeroVelocity_XY(k);
        SpriteSpawnInfo sinfo;
        int j = Sprite_SpawnDynamically(k, 0x61, out sinfo);
        if (j >= 0)
        {
            Sprite_SetSpawnedCoordinates(j, ref sinfo);
            sprite_delay_main[j] = 16;
            sprite_flags2[j] = 3;
            sprite_C[j] = 2;
            sprite_flags3[j] = 0x40;
        }
        sprite_y_hi[k] = 128;
    }

    private static readonly sbyte[] kBeamosLaserHit_Draw_X = { -4, 4, -4, 4 };
    private static readonly sbyte[] kBeamosLaserHit_Draw_Y = { -4, -4, 4, 4 };
    private static readonly byte[] kBeamosLaserHit_Draw_Flags = { 6, 0x46, 0x86, 0xc6 };
    private static void Sprite_Beamos_LaserHit(int k)  // 8592da
    {
        if (sprite_delay_main[k] == 0)
            sprite_state[k] = 0;
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        for (int i = 3; i >= 0; i--, oam += 4)
        {
            Oam.SetOamHelper0(oam, (ushort)(info.x + kBeamosLaserHit_Draw_X[i]), (ushort)(info.y + kBeamosLaserHit_Draw_Y[i]),
                              0xd6, (byte)(kBeamosLaserHit_Draw_Flags[i] | info.flags & 0x30), 0);
        }
    }

    private static void Sprite_SpawnProbeAlways(int k, byte r15)
    {
        SpriteSpawnInfo info;
        int j = Sprite_SpawnDynamicallyEx(k, 0x41, out info, 10);
        if (j < 0) return;
        int t = info.r0_x + 8;
        sprite_x_lo[j] = (byte)t;
        sprite_x_hi[j] = (byte)(t >> 8);
        t = info.r2_y + 4;
        sprite_y_lo[j] = (byte)t;
        sprite_y_hi[j] = (byte)(t >> 8);
        sprite_D[j] = r15;
        sprite_x_vel[j] = (byte)kSpawnProbe_Xvel[r15 & 0x3f];
        sprite_y_vel[j] = (byte)kSpawnProbe_Yvel[r15 & 0x3f];
        sprite_flags2[j] = (byte)((sprite_flags2[j] & 0xf0) | 0xa0);
        sprite_C[j] = (byte)(k + 1);
        sprite_ignore_projectile[j] = (byte)(k + 1);
        sprite_flags4[j] = 0x40;
        sprite_flags3[j] = 0x40;
        sprite_defl_bits[j] = 2;
    }

    public static void Sprite_5B_Spark_Clockwise(int k)
    {
        ReadOnlySpan<byte> kSpark_OamFlags = [0, 0x40, 0x80, 0xc0];
        ReadOnlySpan<byte> kSpark_directions = [1, 3, 2, 0, 7, 5, 6, 4];

        SpriteDraw_SingleLarge(k);
        if (Sprite_ReturnIfInactive(k)) return;
        if ((frame_counter & 1) == 0)
            sprite_oam_flags[k] ^= 6;
        if (sprite_ai_state[k] == 0)
        {
            sprite_ai_state[k] = 1;
            sprite_x_vel[k] = sprite_y_vel[k] = 1;
            byte coll = Sprite_CheckTileCollision(k);
            sprite_x_vel[k] = sprite_y_vel[k] = unchecked((byte)(-1));
            coll |= Sprite_CheckTileCollision(k);
            int j;
            if (coll < 4)
                j = (coll & 1) != 0 ? 0 : 1;
            else
                j = (coll & 4) != 0 ? 2 : 3;
            sprite_D[k] = kSpark_directions[(sprite_type[k] != 0x5c ? 1 : 0) * 4 + j];
        }

        sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & 0x3f) | kSpark_OamFlags[frame_counter >> 2 & 3]);
        Sprite_MoveXY(k);
        Sprite_CheckDamageToLink(k);
        int jj = sprite_D[k];
        sprite_x_vel[k] = (byte)kSoldierB_Xvel[jj];
        sprite_y_vel[k] = (byte)kSoldierB_Yvel[jj];
        Sprite_CheckTileCollision(k);

        jj = sprite_D[k];
        if (sprite_delay_aux2[k] != 0)
        {
            if (sprite_delay_aux2[k] == 6)
                jj = kSoldierB_NextB[jj];
        }
        else
        {
            if ((sprite_wallcoll[k] & kSoldierB_Mask[jj]) == 0)
                sprite_delay_aux2[k] = 10;
        }
        if ((sprite_wallcoll[k] & kSoldierB_Mask2[jj]) != 0)
            jj = kSoldierB_NextB2[jj];
        sprite_D[k] = (byte)jj;
        sprite_x_vel[k] = (byte)(kSoldierB_Xvel2[jj] * 2);
        sprite_y_vel[k] = (byte)(kSoldierB_Yvel2[jj] * 2);
    }

    // =========================================================================
    // Crab (sprite type 0x58)
    // =========================================================================
    public static void Sprite_58_Crab(int k)
    {
        ReadOnlySpan<sbyte> kCrab_Xvel = [28, -28, 0, 0];
        ReadOnlySpan<sbyte> kCrab_Yvel = [0, 0, 12, -12];
        Crab_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        if (Sprite_ReturnIfRecoiling(k)) return;
        Sprite_CheckDamageToAndFromLink(k);
        Sprite_MoveXY(k);
        if (Sprite_CheckTileCollision(k) != 0 || sprite_delay_main[k] == 0)
        {
            sprite_delay_main[k] = (byte)((GetRandomNumber() & 63) + 32);
            sprite_D[k] = (byte)(sprite_delay_main[k] & 3);
        }
        int j = sprite_D[k];
        sprite_x_vel[k] = (byte)kCrab_Xvel[j & 3];
        sprite_y_vel[k] = (byte)kCrab_Yvel[j & 3];
        sprite_graphics[k] = (byte)((++sprite_subtype2[k] >> (j < 2 ? 1 : 3)) & 1);
    }

    private static readonly short[] kCrab_Draw_X = { -8, 8, -8, 8 };
    private static readonly byte[] kCrab_Draw_Char = { 0x8e, 0x8e, 0xae, 0xae };
    private static readonly sbyte[] kCrab_Draw_Flags = { 0, 0x40, 0, 0x40 };
    private static void Crab_Draw(int k)  // 859510
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int d = sprite_graphics[k] * 2;
        for (int i = 1; i >= 0; i--, oam += 4)
        {
            int j = d + i;
            Oam.SetOamHelper0(oam, (ushort)(info.x + kCrab_Draw_X[j]), info.y, kCrab_Draw_Char[j], (byte)(kCrab_Draw_Flags[j] | info.flags), 2);
        }
        SpriteDraw_Shadow(k, ref info);
    }

    // =========================================================================
    // DesertStatue / DesertBarrier (sprite type 0x57)
    // =========================================================================
    private static readonly byte[] kDesertBarrier_NextD = { 3, 2, 0, 1 };

    // =========================================================================
    // Zora (sprite type 0x55)
    // =========================================================================
    public static void Sprite_55_Zora(int k)
    {
        if (sprite_E[k] != 0)
            Sprite_Fireball(k);
        else
            Sprite_Zora_Main(k);
    }

    private static readonly byte[] kSprite_ZoraFireball_Offs = { 3, 2, 0, 0 };
    private static readonly sbyte[] kSprite_ZoraFireball_X = { 4, 4, -4, 16 };
    private static readonly sbyte[] kSprite_ZoraFireball_Y = { 0, 16, 8, 8 };
    private static readonly byte[] kSprite_ZoraFireball_W = { 8, 8, 4, 4 };
    private static readonly byte[] kSprite_ZoraFireball_H = { 4, 4, 8, 8 };
    public static void Sprite_Fireball(int k)  // 859683
    {
        sprite_ignore_projectile[k] = sprite_E[k];
        if (sprite_delay_main[k] != 0)
            Oam_AllocateFromRegionC(4);
        SpriteDraw_SingleSmall(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        Fireball_SpawnTrailGarnish(k);
        if (Sprite_CheckDamageToLink(k)) {
            sprite_state[k] = 0;
            return;
        }
        Sprite_MoveXY(k);
        if (player_is_indoors != 0 && sprite_delay_aux1[k] == 0 && ((k ^ frame_counter) & 3) == 0 && Sprite_CheckTileCollision(k) != 0) {
            sprite_state[k] = 0;
            return;
        }

        if ((link_is_bunny_mirror | link_disable_sprite_damage) != 0 || (link_state_bits & 0x80) != 0 || GameHost.Items.ShieldLevel(link_shield_type) < 2 ||
            link_is_on_lower_level != sprite_floor[k])
            return;
        SpriteHitBox hb = new();
        Sprite_SetupHitBox(k, ref hb);
        int j = link_direction_facing >> 1;
        if (button_b_frames != 0)
            j = j == 3 && LeftHanded.On ? 1 : kSprite_ZoraFireball_Offs[j];   // port: LeftHanded, his shield is below him
        int x = link_x_coord + kSprite_ZoraFireball_X[j], y = link_y_coord + kSprite_ZoraFireball_Y[j];
        hb.r0_xlo = (byte)x;
        hb.r8_xhi = (byte)(x >> 8);
        hb.r2 = kSprite_ZoraFireball_W[j];
        hb.r1_ylo = (byte)y;
        hb.r9_yhi = (byte)(y >> 8);
        hb.r3 = kSprite_ZoraFireball_H[j];
        if (CheckIfHitBoxesOverlap(ref hb)) {
            Sprite_PlaceRupulseSpark_2(k);
            sprite_state[k] = 0;
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x6);
        }
    }
    private static void Sprite_Zora_Main(int k)
    {
        ReadOnlySpan<sbyte> kSprite_Zora_Surface_XY = [-32, -24, -16, -8, 8, 16, 24, 32];
        ReadOnlySpan<byte> kSprite_Zora_AttackGfx = [5, 5, 6, 10, 6, 5, 5, 5];
        ReadOnlySpan<byte> kSprite_Zora_SubmergeGfx = [12, 11, 9, 8, 7, 0, 0, 0, 0, 0, 0, 0];
        PrepOamCoordsRet info = new();
        if (sprite_ai_state[k] == 0)
            Sprite_PrepOamCoord(k, ref info);
        else
            Zora_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        switch (sprite_ai_state[k])
        {
            case 0: // choose surfacing location
                sprite_ignore_projectile[k] = sprite_delay_main[k];
                if (sprite_delay_main[k] == 0)
                {
                    int org_x = sprite_A[k] | (sprite_B[k] << 8);
                    int org_y = sprite_C[k] | (sprite_head_dir[k] << 8);
                    Sprite_SetX(k, org_x + kSprite_Zora_Surface_XY[GetRandomNumber() & 7]);
                    Sprite_SetY(k, org_y + kSprite_Zora_Surface_XY[GetRandomNumber() & 7]);
                    Sprite_Get16BitCoords(k);
                    Sprite_CheckTileCollision(k);
                    bool spawn_anyway = sprite_tiletype == 8;
                    if (!spawn_anyway) {
                        // In Misery Mire some Zoras are placed in shallow water so they can't spawn
                        // This fixes so they will be able to spawn in shallow water after a delay.
                        if ((enhanced_features0 & Features.kFeatures0_GameChangingBugFixes) != 0) {
                            if (sprite_tiletype == 9 && sprite_delay_aux2[k] == 1) {
                                spawn_anyway = true;
                            } else {
                                Sprite_SetX(k, org_x);
                                Sprite_SetY(k, org_y);
                                sprite_ignore_projectile[k] = 1;
                                if (sprite_delay_aux2[k] == 0)
                                    sprite_delay_aux2[k] = 32;
                            }
                        }
                    }
                    if (spawn_anyway) {
                        sprite_delay_main[k] = 127;
                        sprite_ai_state[k]++;
                        sprite_flags3[k] |= 0x40;
                    }
                }
                break;
            case 1: // surfacing
                sprite_ignore_projectile[k] = sprite_delay_main[k];
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 127;
                    sprite_flags3[k] &= unchecked((byte)~0x40);
                }
                else
                    sprite_graphics[k] = kSprite_Zora_SurfacingGfx[sprite_delay_main[k] >> 3];
                break;
            case 2: // attack
                Sprite_CheckDamageToAndFromLink(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 23;
                }
                else
                {
                    if (sprite_delay_main[k] == 48)
                        Sprite_SpawnFireball(k);
                    sprite_graphics[k] = kSprite_Zora_AttackGfx[sprite_delay_main[k] >> 4];
                }
                break;
            case 3: // submerging
                if (sprite_delay_main[k] == 0)
                {
                    sprite_delay_main[k] = 128;
                    sprite_graphics[k] = 0;
                    sprite_ai_state[k] = 0;
                }
                else
                    sprite_graphics[k] = kSprite_Zora_SubmergeGfx[sprite_delay_main[k] >> 2];
                break;
        }
    }

    private static readonly sbyte[] kZora_Draw_X = {
        4, 4,  0,  0, 0, 0,  0,  0,  0,  0, 0, 0, 0, 0, 0, 0,
        0, 0, -4, 11, 0, 4, -8, 18, -8, 18,
    };
    private static readonly sbyte[] kZora_Draw_Y = {
        4,  4,  0,  0,  0, 0,   0,  -3,   0,  -3, -3, -3, -3, -3, -3, -3,
        -6, -6, -8, -9, -3, 5, -10, -11, -10, -11,
    };
    private static readonly byte[] kZora_Draw_Char = {
        0xa8, 0xa8, 0x88, 0x88, 0x88, 0x88, 0x88, 0xa4, 0x88, 0xa4, 0xa4, 0xa4, 0xa6, 0xa6, 0xa4, 0xc0,
        0x8a, 0x8a, 0xae, 0xaf, 0xa6, 0x8d, 0xcf, 0xcf, 0xdf, 0xdf,
    };
    private static readonly byte[] kZora_Draw_Flags = {
        0x25, 0x25, 0x25, 0x25, 0xe5, 0xe5, 0x25, 0x20, 0xe5, 0x20, 0x20, 0x20, 0x20, 0x20, 0x20, 0x24,
        0x25, 0x25, 0x24, 0x64, 0x20, 0x26, 0x24, 0x64, 0x24, 0x64,
    };
    private static readonly byte[] kZora_Draw_Big = {
        0, 0, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2,
        2, 2, 0, 0, 2, 0, 0, 0, 0, 0,
    };
    private static void Zora_Draw(int k)  // 8598f5
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int d = sprite_graphics[k] * 2;
        for (int i = 1; i >= 0; i--, oam += 4)
        {
            int j = d + i;
            byte f = kZora_Draw_Flags[j];
            Oam.SetOamHelper0(oam, (ushort)(info.x + kZora_Draw_X[j]), (ushort)(info.y + kZora_Draw_Y[j]), kZora_Draw_Char[j], (byte)(f | ((f & 0xf) != 0 ? 0 : info.flags)), kZora_Draw_Big[j]);
        }
    }

    // =========================================================================
    // WalkingZora (sprite type 0x56)
    // =========================================================================
    public static void Sprite_56_WalkingZora(int k)  // 859d4a
    {
        if (sprite_F[k] != 0) {
            sprite_F[k] = 0;
            sprite_B[k] = 3;
            sprite_G[k] = 192;
            sprite_x_vel[k] = (byte)((sbyte)sprite_x_recoil[k] >> 1);
            sprite_y_vel[k] = (byte)((sbyte)sprite_y_recoil[k] >> 1);
        }
        PrepOamCoordsRet info = new();
        switch (sprite_B[k]) {
        case 0:  // Waiting
            Sprite_PrepOamCoord(k, ref info);
            if (Sprite_ReturnIfInactive(k))
                return;
            if (sprite_delay_main[k] == 0) {
                sprite_delay_main[k] = 127;
                sprite_B[k]++;
                sprite_flags3[k] |= 64;
            }
            break;
        case 1:  // Surfacing
            Zora_Draw(k);
            if (Sprite_ReturnIfInactive(k))
                return;
            sprite_ignore_projectile[k] = sprite_delay_main[k];
            if (sprite_delay_main[k] == 0) {
                sprite_flags3[k] &= unchecked((byte)~0x40);
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x28);
                sprite_B[k]++;
                sprite_z_vel[k] = 48;
                sprite_head_dir[k] = sprite_D[k] = Sprite_DirectionToFaceLink(k);
            } else {
                sprite_graphics[k] = kSprite_Zora_SurfacingGfx[sprite_delay_main[k] >> 3];
            }
            break;
        case 2:  // Ambulating
            sprite_graphics[k] = (byte)kSprite_Recruit_Gfx[(sprite_subtype2[k] >> 1 & 4) + sprite_D[k]];
            WalkingZora_Draw(k);
            if (Sprite_ReturnIfInactive(k))
                return;
            Sprite_CheckDamageToAndFromLink(k);
            Sprite_MoveZ(k);
            sprite_z_vel[k] -= 2;
            if (sign8((byte)(sprite_z[k] - 1))) {
                if (sign8((byte)(sprite_z_vel[k] + 16)))
                    Sprite_ZeroVelocity_XY(k);
                sprite_z[k] = 0;
                sprite_z_vel[k] = 0;
                if (((k ^ frame_counter) & 15) == 0) {
                    int j = Sprite_DirectionToFaceLink(k);
                    sprite_head_dir[k] = (byte)j;
                    if (((k ^ frame_counter) & 31) == 0) {
                        sprite_D[k] = (byte)j;
                        Sprite_ApplySpeedTowardsLink(k, 8);
                    }
                }
            }
            Sprite_MoveXY(k);
            Sprite_CheckTileCollision(k);
            if (sign8((byte)(sprite_z[k] - 1))) {
                WalkingZora_AdjustShadow(k);
                if (sprite_tiletype == 8) {
                    Sprite_KillSelf(k);
                    Misc.SpriteSfx_QueueSfx2WithPan(k, 0x28);
                    sprite_state[k] = 3;
                    sprite_delay_main[k] = 15;
                    sprite_ai_state[k] = 0;
                    sprite_flags2[k] = 3;
                }
            }
            sprite_subtype2[k]++;
            break;
        case 3:  // Depressed
            Sprite_CheckDamageFromLink(k);
            if ((frame_counter & 3) == 0 && --sprite_G[k] == 0) {
                sprite_B[k] = 2;
                if (sprite_state[k] == 10) {
                    link_state_bits = 0;
                    link_picking_throw_state = 0;
                }
                sprite_state[k] = 9;
            }
            if (sprite_G[k] < 48 && (frame_counter & 1) == 0)
                Sprite_SetX(k, Sprite_GetX(k) + ((frame_counter & 2) != 0 ? -1 : 1));
            sprite_graphics[k] = 0;
            sprite_wallcoll[k] = 0;
            WalkingZora_DrawWaterRipples(k);
            sprite_flags2[k] -= 2;
            SpriteDraw_SingleLarge(k);
            sprite_flags2[k] += 2;
            sprite_anim_clock[k] = 0;
            if (Sprite_ReturnIfInactive(k))
                return;
            if (Sprite_ReturnIfRecoiling(k))
                return;
            Sprite_MoveXY(k);
            ThrownSprite_TileAndSpriteInteraction(k);
            WalkingZora_AdjustShadow(k);
            break;
        }
    }

    public static void Sprite_6D_Rat(int k)
    {
        ReadOnlySpan<byte> kSpriteRat_Tab0 = [0, 0, 3, 3, 1, 2, 4, 5, 1, 2, 4, 5, 0, 0, 3, 3];
        ReadOnlySpan<byte> kSpriteRat_Tab1 = [0, 0x40, 0, 0x40, 0, 0, 0, 0, 0x40, 0x40, 0x40, 0x40, 0x80, 0xc0, 0x80, 0xc0];
        ReadOnlySpan<byte> kSpriteRat_Tab2 = [10, 11, 6, 7, 2, 3, 14, 15];
        ReadOnlySpan<byte> kSpriteRat_Tab4 = [8, 9, 4, 5, 0, 1, 12, 13];
        ReadOnlySpan<sbyte> kSpriteRat_Xvel = [24, -24, 0, 0];
        ReadOnlySpan<sbyte> kSpriteRat_Yvel = [0, 0, 24, -24];
        ReadOnlySpan<byte> kSpriteRat_Tab3 = [2, 3, 1, 0];

        int j = sprite_A[k];
        sprite_graphics[k] = kSpriteRat_Tab0[j];
        sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & 0x3f) | kSpriteRat_Tab1[j]);
        SpriteDraw_SingleLarge(k);
        if (Sprite_ReturnIfInactive(k)) return;
        if (Sprite_ReturnIfRecoiling(k)) return;
        Sprite_CheckDamageToAndFromLink(k);
        Sprite_MoveXY(k);
        Sprite_CheckTileCollision(k);
        if (sprite_ai_state[k] != 0)
        {
            if (sprite_delay_main[k] == 0)
            {
                if (is_in_dark_world == 0)
                    Misc.SpriteSfx_QueueSfx3WithPan(k, 0x17);
                sprite_ai_state[k] = 0;
                sprite_delay_main[k] = 80;
            }
            j = sprite_D[k];
            if (sprite_wallcoll[k] != 0)
                sprite_D[k] = (byte)(j = kSpriteRat_Tab3[j]);
            sprite_x_vel[k] = (byte)kSpriteRat_Xvel[j];
            sprite_y_vel[k] = (byte)kSpriteRat_Yvel[j];
            sprite_A[k] = kSpriteRat_Tab4[sprite_D[k] * 2 + (frame_counter >> 2 & 1)];
        }
        else
        {
            Sprite_ZeroVelocity_XY(k);
            if (sprite_delay_main[k] == 0)
            {
                byte a = GetRandomNumber();
                sprite_D[k] = (byte)(a & 3);
                sprite_ai_state[k]++;
                sprite_delay_main[k] = (byte)((a & 0x7f) + 0x40);
            }
            sprite_A[k] = kSpriteRat_Tab2[sprite_D[k] * 2 + (frame_counter >> 3 & 1)];
        }
    }

    public static void Sprite_6E_Rope(int k)
    {
        int j = sprite_A[k];
        sprite_graphics[k] = (byte)kSpriteRope_Gfx[j];
        sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & 0x3f) | (byte)kSpriteRope_Flags[j]);
        SpriteDraw_SingleLarge(k);
        if (Sprite_ReturnIfInactive(k)) return;

        if (sprite_E[k] != 0)
        {
            int oam = Oam.GetOamCurPtr();
            Ram.g_ram[oam + 3] |= 0x30;

            byte old_z = sprite_z[k];
            Sprite_MoveZ(k);
            if (!sign8((byte)(sprite_z_vel[k] - 0xc0)))
                sprite_z_vel[k] -= 2;
            if (!sign8((byte)(old_z ^ sprite_z[k])) || !sign8(sprite_z[k]))
                return;
            sprite_z[k] = 0;
            sprite_z_vel[k] = 0;
            sprite_E[k] = 0;
            sprite_flags3[k] &= unchecked((byte)~0x10);
            return;
        }

        sprite_flags2[k] = 0;
        if (Sprite_ReturnIfRecoiling(k)) return;
        Sprite_CheckDamageToAndFromLink(k);
        Sprite_MoveXY(k);
        Sprite_CheckTileCollision(k);
        if (sprite_ai_state[k] != 0)
        {
            if (sprite_delay_main[k] == 0)
            {
                sprite_ai_state[k] = 0;
                sprite_delay_main[k] = 32;
            }
            j = sprite_D[k];
            if (sprite_wallcoll[k] != 0)
                sprite_D[k] = (byte)(j = kSpriteRope_Tab0[j]);
            j += sprite_G[k];
            sprite_x_vel[k] = (byte)kSpriteRope_Xvel[j];
            sprite_y_vel[k] = (byte)kSpriteRope_Yvel[j];
            int i = frame_counter;
            if (j < 4) i >>= 1;
            sprite_A[k] = (byte)kSpriteRope_Tab1[sprite_D[k] * 2 + (i >> 1 & 1)];
        }
        else
        {
            Sprite_ZeroVelocity_XY(k);
            if (sprite_delay_main[k] == 0)
            {
                sprite_G[k] = 0;
                byte a = GetRandomNumber();
                sprite_D[k] = (byte)(a & 3);
                sprite_ai_state[k]++;
                sprite_delay_main[k] = (byte)((a & 0x7f) + 0x40);
                PointU8 pt;
                byte dir = Sprite_DirectionToFaceLink(k, out pt);
                if ((byte)(pt.y + 0x10) < 0x20 || (byte)(pt.x + 0x18) < 0x20)
                {
                    sprite_G[k] = 4;
                    sprite_D[k] = dir;
                }
            }
            sprite_A[k] = (byte)kSpriteRope_Tab1[sprite_D[k] * 2 + (frame_counter >> 3 & 1)];
        }
    }

    public static void Sprite_6F_Keese(int k)
    {
        ReadOnlySpan<sbyte> kSpriteKeese_Tab1_local = [1, -1];
        ReadOnlySpan<sbyte> kSpriteKeese_Tab0_local = [2, 10, 6, 14];

        sprite_obj_prio[k] |= 0x30;
        SpriteDraw_SingleLarge(k);
        if (Sprite_ReturnIfInactive(k)) return;
        if (Sprite_ReturnIfRecoiling(k)) return;
        Sprite_CheckDamageToAndFromLink(k);
        Sprite_MoveXY(k);
        if (sprite_ai_state[k] != 0)
        {
            if (sprite_delay_main[k] == 0)
            {
                sprite_ai_state[k] = 0;
                sprite_delay_main[k] = 64;
                sprite_graphics[k] = 0;
                Sprite_ZeroVelocity_XY(k);
            }
            else
            {
                if ((sprite_delay_main[k] & 7) == 0)
                {
                    sprite_A[k] = (byte)(sprite_A[k] + kSpriteKeese_Tab1_local[sprite_B[k] & 1]);
                    if ((GetRandomNumber() & 3) == 0)
                        sprite_B[k]++;
                }
                int j = sprite_A[k] & 0xf;
                sprite_x_vel[k] = (byte)kSpriteKeese_Tab2[j];
                sprite_y_vel[k] = (byte)kSpriteKeese_Tab3[j];
                sprite_graphics[k] = (byte)(((frame_counter >> 2) & 1) + 1);
            }
        }
        else
        {
            if (((k ^ frame_counter) & 3 | sprite_delay_main[k]) != 0)
                return;
            PointU8 pt;
            byte dir = Sprite_DirectionToFaceLink(k, out pt);
            if ((byte)(pt.y + 0x28) >= 0x50 || (byte)(pt.x + 0x28) >= 0x50)
                return;
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x1e);
            sprite_ai_state[k]++;
            sprite_delay_main[k] = 64;
            sprite_B[k] = 64;
            sprite_A[k] = (byte)kSpriteKeese_Tab0_local[dir];
        }
    }

    // =========================================================================
    // BallNChain Trooper (sprite type 0x6A)
    // =========================================================================
    public static void Sprite_6A_BallNChain(int k)
    {
        ChainBallTrooper_Draw(k);
        if (sprite_ai_state[k] < 2)
            Ram.g_ram[0xFAB] = 0x80; // HIBYTE(dungmap_var8)
        if (Sprite_ReturnIfInactive(k)) return;
        Guard_ParrySwordAttacks(k);
        int t = sprite_B[k] << 8 | sprite_A[k];
        t += kChainBallTrooper_Tab1[sprite_ai_state[k]];
        sprite_A[k] = (byte)t;
        sprite_B[k] = (byte)(t >> 8 & 1);
        if (Sprite_ReturnIfRecoiling(k)) return;
        Sprite_CheckTileCollision(k);
        Sprite_MoveXY(k);
        Sprite_CheckDamageToLink(k);
        PointU8 pt2 = new();
        if (((k ^ frame_counter) & 0xf) == 0)
            sprite_head_dir[k] = Sprite_DirectionToFaceLink(k, out pt2);
        switch (sprite_ai_state[k])
        {
            case 0:
                if (((k ^ frame_counter) & 0xf) == 0)
                {
                    sprite_D[k] = sprite_head_dir[k];
                    if ((byte)(pt2.y + 0x40) < 0x68 && (byte)(pt2.x + 0x30) < 0x60)
                    {
                        sprite_ai_state[k]++;
                        sprite_delay_main[k] = 24;
                        return;
                    }
                    Sprite_ApplySpeedTowardsLink(k, 8);
                }
                BallNChain_Animate(k);
                break;
            case 1:
                Sprite_ZeroVelocity_XY(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_delay_main[k] = 48;
                    sprite_ai_state[k]++;
                }
                break;
            case 2:
                if (sprite_delay_main[k] == 0 &&
                    sprite_head_dir[k] == kFlailTrooperAttackDir[(sprite_A[k] >> 7 & 1) + sprite_B[k] * 2])
                {
                    sprite_ai_state[k]++;
                    sprite_delay_aux2[k] = 31;
                }
                sprite_subtype2[k]++;
                BallNChain_Animate(k);
                if (((k ^ frame_counter) & 0xf) == 0)
                    Misc.SpriteSfx_QueueSfx3WithPan(k, 6);
                break;
            case 3:
                Sprite_ZeroVelocity_XY(k);
                t = sprite_delay_aux2[k];
                if (t == 0)
                    sprite_ai_state[k] = 0;
                else if (t >= 0x10)
                {
                    sprite_subtype2[k]++;
                    BallNChain_Animate(k);
                    if (((k ^ frame_counter) & 0xf) == 0)
                        Misc.SpriteSfx_QueueSfx3WithPan(k, 6);
                    return;
                }
                sprite_subtype2[k]++;
                BallNChain_Animate(k);
                break;
        }
    }

    private static void Guard_AnimateHead(int k, int oam_offs, ref PrepOamCoordsRet poc)  // 85c6de
    {
        int oam = Oam.GetOamCurPtr() + oam_offs * 4;
        int dir = sprite_head_dir[k];
        Oam.SetOamHelper0(oam, poc.x, (ushort)(poc.y - kSoldier_Draw1_Yd[sprite_graphics[k]]),
                          kSoldier_Draw1_Char[dir], (byte)(kSoldier_Draw1_Flags[dir] | poc.flags), 2);
    }

    private static void Guard_AnimateBody(int k, int oam_idx, ref PrepOamCoordsRet poc)  // 85ca09
    {
        int g = sprite_graphics[k] * 4;
        byte type = sprite_type[k];
        int oam = Oam.GetOamCurPtr() + oam_idx * 4;
        for (int i = 3; i >= 0; i--)
        {
            int j = i + g;
            if ((type >= 0x46 || GameHost.Enemies.IsUnguarded(k)) && (kSoldier_Draw2_Big[j] == 0 || i == 3 && kSoldier_Draw2_Char[j] == 0x20))   // port: IsUnguarded, his shield torn away
                continue;
            byte flags = (byte)(kSoldier_Draw2_Flags[j] | poc.flags);
            if (kSoldier_Draw2_Char[j] == 0x20)
            {
                flags = (byte)(flags & 0xf1 | 2);
            }
            else if (kSoldier_Draw2_Big[j] == 0)
            {
                flags = (byte)(flags & 0xf1 | 8);
            }
            Oam.SetOamHelper0(oam, (ushort)(poc.x + kSoldier_Draw2_Xd[j]), (ushort)(poc.y + kSoldier_Draw2_Yd[j]),
                              kSoldier_Draw2_Char[j], flags, kSoldier_Draw2_Big[j]);
            if (g_ram[oam + 2] == 0x20 && type == 0x46)
                g_ram[oam + 1] = 0xf0;
            oam += 4;
        }
    }

    private static void Guard_AnimateWeapon(int k, ref PrepOamCoordsRet poc)  // 85cb64
    {
        int oam_idx = kSoldier_Draw3_OamIdx[sprite_D[k]] >> 2;
        int g = sprite_graphics[k] * 2;
        byte type = sprite_type[k];
        int oam = Oam.GetOamCurPtr() + oam_idx * 4;
        for (int i = 1; i >= 0; i--, oam += 4)
        {
            int j = i + g;
            dungmap_var8 = (ushort)(kSoldier_Draw3_Xd[j] << 8 | (byte)kSoldier_Draw3_Yd[j]);
            Oam.SetOamHelper0(oam, (ushort)(poc.x + kSoldier_Draw3_Xd[j]), (ushort)(poc.y + kSoldier_Draw3_Yd[j]),
                              (byte)(kSoldier_Draw3_Char[j] + (type < 0x43 ? 3 : 0)),
                              (byte)(kSoldier_Draw3_Flags[j] | poc.flags), 0);
        }
    }

    private static void SpriteDraw_GuardHead(int k, ref PrepOamCoordsRet info, int spr_offs)  // 85b160
    {
        int j = sprite_head_dir[k];
        int oam = Oam.GetOamCurPtr() + spr_offs * 4;
        Oam.SetOamHelper0(oam, info.x, (ushort)(info.y - 9), kChainBallTrooperHead_Char[j], (byte)(info.flags | kChainBallTrooperHead_Flags[j]), 2);
    }

    private static void SpriteDraw_BNCBody(int k, ref PrepOamCoordsRet info, int spr_offs)  // 85b3cb
    {
        int g = sprite_graphics[k];
        spr_offs += kFlailTrooperBody_SprOffs[g] >> 2;
        int oam = Oam.GetOamCurPtr() + spr_offs * 4;
        int n = kFlailTrooperBody_Num[g];
        do
        {
            int j = g * 3 + n;
            Oam.SetOamHelper0(oam, (ushort)(info.x + kFlailTrooperBody_X[j]), (ushort)(info.y + kFlailTrooperBody_Y[j]),
                              kFlailTrooperBody_Char[j], (byte)(info.flags | kFlailTrooperBody_Flags[j]),
                              kFlailTrooperBody_Big[j]);
            if (n == 2)
                oam += 4;
            oam += 4;
        } while (--n >= 0);
    }

    private static readonly sbyte[] kSolderThrowing_Draw_X = { 15, 7, 17, 9, -8, 0, -10, -2, 13, 13, 13, 13, -4, -4, -4, -4 };
    private static readonly sbyte[] kSolderThrowing_Draw_Y = { -2, -2, -2, -2, -2, -2, -2, -2, 8, 0, 10, 2, -14, -6, -16, -8 };
    private static readonly byte[] kSolderThrowing_Draw_Char = { 0x6f, 0x7f, 0x6f, 0x7f, 0x6f, 0x7f, 0x6f, 0x7f, 0x6e, 0x7e, 0x6e, 0x7e, 0x6e, 0x7e, 0x6e, 0x7e };
    private static readonly byte[] kSolderThrowing_Draw_Flags = { 0x40, 0x40, 0x40, 0x40, 0, 0, 0, 0, 0x80, 0x80, 0x80, 0x80, 0, 0, 0, 0 };
    private static void SpriteDraw_GuardSpear(int k, ref PrepOamCoordsRet info, int spr_offs)  // 85cd54
    {
        int oam = Oam.GetOamCurPtr() + spr_offs * 4;
        byte r6 = (byte)(sprite_D[k] * 4 + (((sprite_A[k] ^ 1) << 1) & 2));
        for (int i = 1; i >= 0; i--, oam += 4)
        {
            int j = r6 + i;
            ushort x = (ushort)(info.x + kSolderThrowing_Draw_X[j]);
            ushort y = (ushort)(info.y + kSolderThrowing_Draw_Y[j]);
            dungmap_var8 = (ushort)(dungmap_var8 & 0xff | (byte)kSolderThrowing_Draw_X[j] << 8);
            dungmap_var8 = (ushort)(dungmap_var8 & 0xff00 | (byte)kSolderThrowing_Draw_Y[j]);
            Oam.SetOamHelper0(oam, x, y,
                              (byte)(kSolderThrowing_Draw_Char[j] - (sprite_type[k] >= 0x48 ? 3 : 0)),
                              (byte)((kSolderThrowing_Draw_Flags[j] | info.flags) & 0xf1 | 8), 0);
        }
    }

    private static void BallNChain_Animate(int k)
    {
        sprite_graphics[k] = kFlailTrooperGfx[sprite_D[k] * 8 + (++sprite_subtype2[k] >> 2 & 7)];
    }

    private static void BombTrooper_Draw(int k)
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info)) return;
        SpriteDraw_GuardHead(k, ref info, 2);
        SpriteDraw_BNCBody(k, ref info, 1);
        if (sprite_graphics[k] < 20)
            SpriteDraw_BombGuard_Arm(k, ref info);
        SpriteDraw_Shadow_custom(k, ref info, 10);
    }

    private static readonly sbyte[] kBombTrooper_DrawArm_X = { -1, 1, 2, 0, 9, 9, -8, -8 };
    private static readonly sbyte[] kBombTrooper_DrawArm_Y = { -12, -12, -12, -12, -16, -14, -12, -14 };
    private static void SpriteDraw_BombGuard_Arm(int k, ref PrepOamCoordsRet info)  // 85c089
    {
        int oam = Oam.GetOamCurPtr();
        int j = sprite_D[k] * 2 | sprite_subtype2[k];
        Oam.SetOamHelper0(oam,
                          (ushort)(info.x + kBombTrooper_DrawArm_X[j]),
                          (ushort)(info.y + kBombTrooper_DrawArm_Y[j]), 0x6e, (byte)(info.flags & 0x30 | 0x8), 2);
    }

    private static void PsychoTrooper_Draw(int k)
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info)) return;
        SpriteDraw_GuardHead(k, ref info, 3);
        SpriteDraw_BNCBody(k, ref info, 2);
        SpriteDraw_GuardSpear(k, ref info, 0);
        if ((sprite_flags3[k] & 0x10) != 0)
            SpriteDraw_Shadow_custom(k, ref info, kSoldier_DrawShadow[sprite_D[k]]);
    }

    private static void JavelinTrooper_Draw(int k)
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info)) return;
        SpriteDraw_GuardHead(k, ref info, 3);
        SpriteDraw_BNCBody(k, ref info, 2);
        if (sprite_graphics[k] < 20)
            SpriteDraw_GuardSpear(k, ref info, 0);
        if ((sprite_flags3[k] & 0x10) != 0)
            SpriteDraw_Shadow_custom(k, ref info, kSoldier_DrawShadow[sprite_D[k]]);
    }

    private static readonly sbyte[] kBushSoldierCommon_Y = { 8, 8, 8, 8, 2, 8, 0, 8, -3, 8, -3, 8, -3, 8 };
    private static readonly byte[] kBushSoldierCommon_Char = { 0x20, 0x20, 0x20, 0x20, 0x40, 0x20, 0x40, 0x20, 0x40, 0x20, 0x42, 0x20, 0x42, 0x20 };
    private static readonly byte[] kBushSoldierCommon_Flags = { 9, 3, 0x49, 0x43, 9, 3, 0x49, 0x43, 9, 3, 0x49, 0x43, 9, 3 };
    private static void BushSoldierCommon_Draw(int k)  // 85d321
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int g = sprite_graphics[k] * 2;
        for (int i = 1; i >= 0; i--, oam += 4)
        {
            int j = g + i;
            byte flags = (byte)(kBushSoldierCommon_Flags[j] | 0x20);
            if (i == 0)
                flags = (byte)(flags & ~0xe | info.flags);
            Oam.SetOamHelper0(oam, info.x, (ushort)(info.y + kBushSoldierCommon_Y[j]), kBushSoldierCommon_Char[j], flags, 2);
        }
    }

    private static void BushJavelinSoldier_Draw(int k)
    {
        byte bak0 = sprite_graphics[k];
        sprite_graphics[k] = 0;
        byte bak1 = sprite_oam_flags[k];
        sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & 0xf1) | 2);
        ushort bak2 = cur_sprite_y;
        cur_sprite_y += 8;
        SpriteDraw_SingleLarge(k);
        cur_sprite_y = bak2;
        sprite_oam_flags[k] = bak1;
        sprite_graphics[k] = bak0;

        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info)) return;
        Guard_AnimateHead(k, 0x10 / 4, ref info);
        SpriteDraw_BNCBody(k, ref info, 0xC / 4);
        if (sprite_graphics[k] < 20)
            SpriteDraw_GuardSpear(k, ref info, 4 / 4);
        if ((sprite_flags3[k] & 0x10) != 0)
            SpriteDraw_Shadow_custom(k, ref info, kSoldier_DrawShadow[sprite_D[k]]);
    }

    private static void ArcherSoldier_Draw(int k)
    {
        ReadOnlySpan<byte> kArcherSoldier_WeaponOamOffs = [0, 0, 0, 16];
        ReadOnlySpan<byte> kArcherSoldier_HeadOamOffs = [16, 16, 16, 0];
        ReadOnlySpan<byte> kArcherSoldier_BodyOamOffs = [20, 20, 20, 4];
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info)) return;
        Guard_AnimateHead(k, kArcherSoldier_HeadOamOffs[sprite_D[k]] >> 2, ref info);
        Guard_AnimateBody(k, kArcherSoldier_BodyOamOffs[sprite_D[k]] >> 2, ref info);
        SpriteDraw_Archer_Weapon(k, kArcherSoldier_WeaponOamOffs[sprite_D[k]] >> 2, ref info);
        if ((sprite_flags3[k] & 0x10) != 0)
            SpriteDraw_Shadow_custom(k, ref info, kSoldier_DrawShadow[sprite_D[k]]);
    }

    private static readonly byte[] kArcherSoldier_Tab1 = { 9, 3, 0, 6 };
    private static readonly sbyte[] kArcherSoldier_Draw_X = {
        -1,  7,  3,  3, -1,  7,  3,  3, -1,  7,  7,  7, -5, -5, -10, -2,
        -4, -4, -6,  2, -5, -5, -5, -5,  6, 14, 11, 11,  6, 14,  11, 11,
        6, 14, 14, 14, 11, 11, 18, 10, 12, 12, 14,  6, 11, 11,  11, 11,
    };
    private static readonly sbyte[] kArcherSoldier_Draw_Y = {
        7,  7,  3, 11,  6, 6, 1, 9,  7,  7,   7,  7, -2,  6,  2,  2,
        -2,  6,  2,  2, -2, 6, 6, 6, -6, -6, -12, -4, -6, -6, -9, -1,
        -6, -6, -6, -6, -2, 6, 2, 2, -2,  6,   2,  2, -2,  6,  6,  6,
    };
    private static readonly byte[] kArcherSoldier_Draw_Char = {
        0xa,  0xa, 0x2a, 0x2b, 0x1a, 0x1a, 0x2a, 0x2b,  0xa,  0xa,  0xa,  0xa, 0xb, 0xb, 0x3d, 0x3a,
        0x1b, 0x1b, 0x3d, 0x3a,  0xb,  0xb,  0xb,  0xb,  0xa,  0xa, 0x2b, 0x2a, 0xa, 0xa, 0x2b, 0x2a,
        0xa,  0xa,  0xa,  0xa,  0xb,  0xb, 0x3d, 0x3a, 0x1b, 0x1b, 0x3d, 0x3a, 0xb, 0xb,  0xb,  0xb,
    };
    private static readonly byte[] kArcherSoldier_Draw_Flags = {
        0xd, 0x4d,    8,    8,  0xd, 0x4d,    8,    8,  0xd, 0x4d, 0x4d, 0x4d,  0xd, 0x8d, 0x48, 0x48,
        0xd, 0x8d, 0x48, 0x48,  0xd, 0x8d, 0x8d, 0x8d, 0x8d, 0xcd, 0x88, 0x88, 0x8d, 0xcd, 0x88, 0x88,
        0x8d, 0xcd, 0xcd, 0xcd, 0x4d, 0xcd,    8,    8, 0x4d, 0xcd,    8,    8, 0x4d, 0xcd, 0xcd, 0xcd,
    };
    private static void SpriteDraw_Archer_Weapon(int k, int spr_offs, ref PrepOamCoordsRet info)  // 85d4d4
    {
        int oam = Oam.GetOamCurPtr() + spr_offs * 4;
        int @base = sprite_graphics[k] - 14;
        if (@base < 0)
            @base = kArcherSoldier_Tab1[sprite_D[k]];
        for (int i = 3; i >= 0; i--, oam += 4)
        {
            int j = @base * 4 + i;
            Oam.SetOamHelper0(oam, (ushort)(info.x + kArcherSoldier_Draw_X[j]), (ushort)(info.y + kArcherSoldier_Draw_Y[j]), kArcherSoldier_Draw_Char[j], (byte)(kArcherSoldier_Draw_Flags[j] | 0x20), 0);
        }
    }

    private static readonly sbyte[] kGerudoMan_Draw_X = { 4, 4, 4, 4, 4, 4, -8, 8, 8, -8, 8, 8, -16, 0, 16, -16, 0, 16 };
    private static readonly sbyte[] kGerudoMan_Draw_Y = { 8, 8, 8, 8, 8, 8, 4, 4, 4, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
    private static readonly byte[] kGerudoMan_Draw_Char = {
        0xb8, 0xb8, 0xb8, 0xb8, 0xb8, 0xb8, 0xa6, 0xa6, 0xa6, 0xa6, 0xa6, 0xa6, 0xa4, 0xa2, 0xa0, 0xa0, 0xa2, 0xa4,
    };
    private static readonly byte[] kGerudoMan_Draw_Flags = {
        0, 0, 0, 0x40, 0x40, 0x40, 0, 0x40, 0x40, 0, 0x40, 0x40, 0x40, 0x40, 0x40, 0, 0, 0,
    };
    private static readonly byte[] kGerudoMan_Draw_Big = { 0, 0, 0, 0, 0, 0, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2 };
    private static void GerudoMan_Draw(int k)  // 85ba24
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int g = sprite_graphics[k];
        for (int i = 2; i >= 0; i--, oam += 4)
        {
            int j = g * 3 + i;
            Oam.SetOamHelper0(oam, (ushort)(info.x + kGerudoMan_Draw_X[j]), (ushort)(info.y + kGerudoMan_Draw_Y[j]),
                              kGerudoMan_Draw_Char[j], (byte)(kGerudoMan_Draw_Flags[j] | info.flags), kGerudoMan_Draw_Big[j]);
        }
    }

    private static readonly sbyte[] kToppo_Draw_X = { 0, 8, 8, 0, 8, 8, 0, 0, 8, 0, 0, 0, 0, 0, 0 };
    private static readonly sbyte[] kToppo_Draw_Y = { 8, 8, 8, 8, 8, 8, 0, 8, 8, 0, 0, 0, 0, 0, 0 };
    private static readonly byte[] kToppo_Draw_Char = { 0xc8, 0xc8, 0xc8, 0xca, 0xca, 0xca, 0xc0, 0xc8, 0xc8, 0xc2, 0xc2, 0xc2, 0xc2, 0xc2, 0xc2 };
    private static readonly byte[] kToppo_Draw_Flags = { 0, 0x40, 0x40, 0, 0x40, 0x40, 0, 0, 0x40, 0, 0, 0, 0x40, 0x40, 0x40 };
    private static readonly byte[] kToppo_Draw_Big = { 0, 0, 0, 0, 0, 0, 2, 0, 0, 2, 2, 2, 2, 2, 2 };
    private static void Toppo_Draw(int k)  // 85bbff
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int g = sprite_graphics[k];
        ushort ybase = (ushort)(Sprite_GetY(k) - BG2VOFS_copy2);
        for (int i = 2; i >= 0; i--, oam += 4)
        {
            int j = i + g * 3;
            byte big = kToppo_Draw_Big[j];
            byte flags = (byte)(kToppo_Draw_Flags[j] | info.flags);
            if (big == 0)
                flags = (byte)(flags & ~0xf | 2);
            Oam.SetOamHelper0(oam,
                              (ushort)(info.x + kToppo_Draw_X[j]),
                              (ushort)((big != 0 ? info.y : ybase) + kToppo_Draw_Y[j]),
                              kToppo_Draw_Char[j], flags, big);
        }
    }

    private static void Toppo_VerifyTile(int k)
    {
        ushort x = Sprite_GetX(k);
        if (GetTileAttribute(0, ref x, Sprite_GetY(k)) != 0x40)
            sprite_ai_state[k] = 5;
    }

    // =========================================================================
    // ArmosStatue (sprite type 0x51)
    // =========================================================================
    public static void Sprite_51_ArmosStatue(int k)
    {
        Armos_Draw(k);
        if (sprite_F[k] != 0) Sprite_ZeroVelocity_XY(k);
        if (Sprite_ReturnIfInactive(k)) return;
        Sprite_MoveZ(k);
        sprite_z_vel[k] -= 2;
        if (sign8(sprite_z[k]))
        {
            sprite_z[k] = 0;
            sprite_z_vel[k] = 0;
            Sprite_ZeroVelocity_XY(k);
        }
        if (sprite_ai_state[k] == 0)
        {
            sprite_flags3[k] |= 0x40;
            if (sprite_delay_main[k] == 1)
            {
                sprite_flags3[k] &= unchecked((byte)~0x40);
                sprite_ai_state[k]++;
                sprite_flags2[k] &= unchecked((byte)~0x80);
                sprite_flags3[k] &= unchecked((byte)~0x40);
                sprite_oam_flags[k] = 0xb;
            }
            else
            {
                if (((k ^ frame_counter) & 3) == 0 &&
                    (ushort)(link_x_coord - cur_sprite_x + 31) < 62 &&
                    (ushort)(link_y_coord + 8 - cur_sprite_y + 48) < 88 && sprite_delay_main[k] == 0)
                {
                    sprite_delay_main[k] = 48;
                    Misc.SpriteSfx_QueueSfx2WithPan(k, 0x22);
                }
                if (Sprite_CheckDamageToLink_same_layer(k))
                {
                    Sprite_NullifyHookshotDrag();
                    Player.Sprite_RepelDash();
                }
                if (sprite_delay_main[k] != 0)
                    sprite_oam_flags[k] ^= (byte)((sprite_delay_main[k] >> 1) & 0xe);
            }
        }
        else
        {
            Sprite_CheckDamageToAndFromLink(k);
            if (Sprite_ReturnIfRecoiling(k)) return;
            Sprite_MoveXY(k);
            Sprite_CheckTileCollision(k);
            if ((sprite_delay_main[k] | sprite_z[k]) == 0)
            {
                sprite_delay_main[k] = 8;
                sprite_z_vel[k] = 16;
                Sprite_ApplySpeedTowardsLink(k, 12);
            }
        }
    }

    private static readonly DrawMultipleData[] kArmos_Dmd = {
        new(0, -16, 0x00c0, 2), new(0, 0, 0x00e0, 2),
    };

    private static void Armos_Draw(int k)
    {
        PrepOamCoordsRet info = new();
        if (sprite_ai_state[k] == 0)
        {
            if (Sprite_PrepOamCoordOrDoubleRet(k, ref info)) return;
        }
        Sprite_DrawMultiple(k, kArmos_Dmd, 0, 2, ref info);
        SpriteDraw_Shadow(k, ref info);
    }

    // =========================================================================
    // Popo / Bot (sprite types 0x4E, 0x4F)
    // =========================================================================
    public static void Sprite_4E_Popo(int k)
    {
        Bot_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        if (Sprite_ReturnIfRecoiling(k)) return;
        sprite_subtype2[k]++;
        sprite_A[k] = (byte)(sprite_subtype2[k] >> 4 & 3);
        Sprite_CheckDamageToAndFromLink(k);
        switch (sprite_ai_state[k])
        {
            case 0:
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 1;
                    sprite_delay_main[k] = 105;
                }
                break;
            case 1:
                sprite_subtype2[k]++;
                if (sprite_delay_main[k] == 0)
                {
                    sprite_delay_main[k] = (byte)((GetRandomNumber() & 63) + 128);
                    sprite_ai_state[k]++;
                    int j = GetRandomNumber() & 15;
                    sprite_x_vel[k] = (byte)(kSpriteKeese_Tab2[j] << 2);
                    sprite_y_vel[k] = (byte)(kSpriteKeese_Tab3[j] << 2);
                }
                break;
            case 2:
                sprite_subtype2[k]++;
                if (sprite_delay_main[k] != 0)
                {
                    if (((k ^ frame_counter) & sprite_B[k]) != 0)
                    {
                        Sprite_CheckTileCollision(k);
                        return;
                    }
                    Sprite_MoveXY(k);
                    if (sprite_wallcoll[k] == 0)
                    {
                        Sprite_CheckTileCollision(k);
                        return;
                    }
                }
                sprite_ai_state[k] = 0;
                sprite_delay_main[k] = 80;
                break;
        }
    }

    private static void Bot_Draw(int k)
    {
        ReadOnlySpan<byte> kBot_Gfx = [0, 1, 0, 1];
        ReadOnlySpan<byte> kBot_OamFlags = [0, 0, 0x40, 0x40];
        int j = sprite_A[k];
        sprite_graphics[k] = kBot_Gfx[j];
        sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & ~0x40) | kBot_OamFlags[j]);
        SpriteDraw_SingleLarge(k);
    }

    // =========================================================================
    // Geldman (sprite type 0x4C)
    // =========================================================================
    public static void Sprite_4C_Geldman(int k)
    {
        ReadOnlySpan<byte> kGerudoMan_EmergeGfx = [3, 2, 0, 0, 0, 0, 0, 0];
        ReadOnlySpan<byte> kGerudoMan_PursueGfx = [4, 5];
        ReadOnlySpan<byte> kGerudoMan_SubmergeGfx = [0, 1, 2, 3, 3];
        PrepOamCoordsRet info = new();
        if (sprite_ai_state[k] < 2)
            Sprite_PrepOamCoord(k, ref info);
        else
            GerudoMan_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        if (Sprite_ReturnIfRecoiling(k)) return;
        sprite_ignore_projectile[k] = 1;
        switch (sprite_ai_state[k])
        {
            case 0: // return
                if (sprite_delay_main[k] == 0)
                {
                    sprite_x_lo[k] = sprite_A[k];
                    sprite_x_hi[k] = sprite_B[k];
                    sprite_y_lo[k] = sprite_C[k];
                    sprite_y_hi[k] = sprite_head_dir[k];
                    sprite_ai_state[k] = 1;
                }
                break;
            case 1: // wait
                if (((k ^ frame_counter) & 7) == 0 &&
                    (ushort)(link_x_coord - cur_sprite_x + 0x30) < 0x60 &&
                    (ushort)(link_y_coord - cur_sprite_y + 0x30) < 0x60)
                {
                    sprite_ai_state[k] = 2;
                    sprite_delay_main[k] = 31;
                }
                break;
            case 2: // emerge
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 3;
                    sprite_delay_main[k] = 96;
                    Sprite_ApplySpeedTowardsLink(k, 16);
                }
                else
                    sprite_graphics[k] = kGerudoMan_EmergeGfx[sprite_delay_main[k] >> 2];
                break;
            case 3: // pursue
                sprite_ignore_projectile[k] = 0;
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 4;
                    sprite_delay_main[k] = 8;
                }
                else
                {
                    sprite_graphics[k] = kGerudoMan_PursueGfx[sprite_delay_main[k] >> 2 & 1];
                    Sprite_CheckDamageToAndFromLink(k);
                    Sprite_MoveXY(k);
                }
                break;
            case 4: // submerge
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 0;
                    sprite_delay_main[k] = 16;
                }
                else
                    sprite_graphics[k] = kGerudoMan_SubmergeGfx[sprite_delay_main[k] >> 1];
                break;
        }
    }

    // =========================================================================
    // Toppo (sprite type 0x4D)
    // =========================================================================
    public static void Sprite_4D_Toppo(int k)
    {
        ReadOnlySpan<sbyte> kToppo_XOffs = [-32, 32, 0, 0];
        ReadOnlySpan<sbyte> kToppo_YOffs = [0, 0, -32, 32];
        if (sprite_ai_state[k] != 0)
        {
            sprite_obj_prio[k] |= 0x30;
            Toppo_Draw(k);
        }
        if (Sprite_ReturnIfInactive(k)) return;
        switch (sprite_ai_state[k])
        {
            case 0: // Hiding
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 1;
                    sprite_delay_main[k] = 8;
                    int j = GetRandomNumber() & 3;
                    ushort x = (ushort)(sprite_A[k] | (sprite_B[k] << 8));
                    ushort y = (ushort)(sprite_C[k] | (sprite_head_dir[k] << 8));
                    Sprite_SetX(k, x + kToppo_XOffs[j]);
                    Sprite_SetY(k, y + kToppo_YOffs[j]);
                }
                break;
            case 1: // RustleGrass
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 2;
                    sprite_delay_main[k] = 16;
                }
                else
                {
                    sprite_graphics[k] = (byte)(sprite_delay_main[k] >> 2 & 1);
                    Toppo_VerifyTile(k);
                }
                break;
            case 2: // PokingOut
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 3;
                    sprite_z_vel[k] = 64;
                }
                sprite_graphics[k] = 2;
                Toppo_VerifyTile(k);
                break;
            case 3: // Leaping
                Sprite_CheckDamageToAndFromLink(k);
                Sprite_MoveZ(k);
                sprite_z_vel[k] -= 2;
                if (sign8(sprite_z[k]))
                {
                    sprite_z[k] = 0;
                    sprite_ai_state[k] = 4;
                    sprite_delay_main[k] = 16;
                    Toppo_VerifyTile(k);
                }
                break;
            case 4: // Retreat
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 0;
                    sprite_delay_main[k] = 32;
                }
                else
                    sprite_graphics[k] = (byte)(sprite_delay_main[k] >> 2 & 1);
                Toppo_VerifyTile(k);
                break;
            case 5:  // Toppo_Flustered
                Toppo_Flustered(k);
                break;
        }
    }
    // =========================================================================
    // GreenKnifeGuard (sprite type 0x4B)
    // =========================================================================
    public static void Sprite_4B_GreenKnifeGuard(int k)
    {
        sprite_graphics[k] = (byte)kSprite_Recruit_Gfx[sprite_D[k] + (sprite_subtype2[k] >> 1 & 4)];
        Recruit_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        if (Sprite_ReturnIfRecoiling(k)) return;
        Sprite_CheckDamageToAndFromLink(k);
        Sprite_MoveXY(k);
        Sprite_CheckTileCollision(k);
        if (sprite_ai_state[k] != 0)
        {
            GreenKnifeGuard_Moving(k);
            return;
        }
        if (sprite_delay_main[k] != 0) return;
        sprite_delay_main[k] = (byte)((GetRandomNumber() & 0x3f) + 0x30);
        sprite_ai_state[k]++;
        sprite_D[k] = sprite_head_dir[k];
        PointU8 outp;
        int jj = sprite_D[k];
        if (jj == Sprite_DirectionToFaceLink(k, out outp) &&
            ((byte)(outp.x + 0x10) < 0x20 || (byte)(outp.y + 0x10) < 0x20))
        {
            jj += 4;
            sprite_delay_main[k] = 128;
        }
        sprite_x_vel[k] = (byte)kSprite_Recruit_Xvel[jj];
        sprite_y_vel[k] = (byte)kSprite_Recruit_Yvel[jj];
    }

    private static void GreenKnifeGuard_Moving(int k)
    {
        byte t = 0x10;
        if (sprite_wallcoll[k] == 0)
        {
            if (sprite_delay_main[k] != 0)
                goto finish;
            t = 0x30;
        }
        sprite_delay_main[k] = t;
        Sprite_ZeroVelocity_XY(k);
        sprite_head_dir[k] = kRecruit_Moving_HeadDir[sprite_D[k] * 2 | (GetRandomNumber() & 1)];
        sprite_ai_state[k] = 0;
    finish:
        sprite_subtype2[k] += (byte)(sprite_delay_aux1[k] != 0 ? 2 : 1);
    }

    private static void Recruit_Draw(int k)  // 85bd7e
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int hd = sprite_head_dir[k];
        Oam.SetOamHelper0(oam + 0 * 4, info.x, (ushort)(info.y - 11), kSoldier_Draw1_Char[hd], (byte)(kSoldier_Draw1_Flags[hd] | info.flags), 2);
        int r6 = sprite_graphics[k];
        Oam.SetOamHelper0(oam + 1 * 4, (ushort)(info.x + kRecruit_Draw_X[r6]), info.y, kRecruit_Draw_Char[r6], (byte)(kRecruit_Draw_Flags[r6] | info.flags), 2);
        SpriteDraw_Shadow(k, ref info);
    }

    // =========================================================================
    // BombGuard (sprite type 0x4A)
    // =========================================================================
    public static void Sprite_4A_BombGuard(int k)
    {
        if (sprite_C[k] == 0)
        {
            BombGuard(k);
            return;
        }
        if (sprite_C[k] < 2)
        {
            SpriteBomb_ExplosionIncoming(k);
            return;
        }
        if (sprite_C[k] == 2)
        {
            for (int j = ExtSpriteSlots.Last; j >= 0; j--)   // port: the sprites of the extra slots too (15 with none)
            {
                if (j != cur_object_index && sprite_state[j] >= 9 && ((frame_counter ^ j) & 7 | sprite_hit_timer[j]) == 0)
                    SpriteBomb_CheckDamageToSprite(k, j);
            }
            Sprite_CheckDamageToLink(k);
        }
        SpriteDraw_SpriteBombExplosion(k);
        if (sprite_delay_aux1[k] == 0)
            sprite_state[k] = 0;
    }

    private static void SpriteBomb_CheckDamageToSprite(int k, int j)
    {
        int x = Sprite_GetX(k) - 16, y = Sprite_GetY(k) - 16;
        SpriteHitBox hb = new();
        hb.r0_xlo = (byte)x;
        hb.r8_xhi = (byte)(x >> 8);
        hb.r3 = hb.r2 = 48;
        hb.r1_ylo = (byte)y;
        hb.r9_yhi = (byte)(y >> 8);
        Sprite_SetupHitBox(j, ref hb);
        if (!CheckIfHitBoxesOverlap(ref hb) || sprite_type[j] == 0x11) return;
        Ancilla_CheckDamageToSprite_preset(j, 8);
        x = Sprite_GetX(j);
        y = Sprite_GetY(j) - sprite_z[j];
        var pt = Sprite_ProjectSpeedTowardsLocation(k, (ushort)x, (ushort)y, 32);
        sprite_y_recoil[j] = pt.y;
        sprite_x_recoil[j] = pt.x;
    }

    private static void SpriteBomb_ExplosionIncoming(int k)  // 85bed3
    {
        if (sprite_E[k] != 0)
            sprite_obj_prio[k] |= 48;
        SpriteDraw_SingleLarge(k);
        if (sprite_hit_timer[k] != 0 || sprite_delay_aux1[k] == 1) {
            sprite_hit_timer[k] = 0;
            if (sprite_state[k] == 10) {
                link_state_bits = 0; link_picking_throw_state = 0;
            }
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0xc);
            sprite_C[k]++;
            sprite_flags4[k] = 9;
            sprite_oam_flags[k] = 2;
            sprite_delay_aux1[k] = 31;
            sprite_state[k] = 6;
            sprite_flags2[k] = 3;
            return;
        }
        if (sprite_delay_aux1[k] < 64)
            sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & ~0xe | (sprite_delay_aux1[k] >> 1) & 0xe);
        if (Sprite_ReturnIfInactive(k))
            return;
        if (sprite_delay_aux3[k] == 0)
            Sprite_CheckDamageFromLink(k);
        Sprite_MoveXY(k);
        if (player_is_indoors != 0)
            Sprite_CheckTileCollision(k);
        ThrownSprite_TileAndSpriteInteraction(k);
    }

    private static readonly sbyte[] kEnemyBombExplosion_X = { -12, 12, -12, 12, -8, 8, -8, 8, -8, 8, -8, 8, 0, 0, 0, 0 };
    private static readonly sbyte[] kEnemyBombExplosion_Y = { -12, -12, 12, 12, -8, -8, 8, 8, -8, -8, 8, 8, 0, 0, 0, 0 };
    private static readonly byte[] kEnemyBombExplosion_Char = { 0x88, 0x88, 0x88, 0x88, 0x8a, 0x8a, 0x8a, 0x8a, 0x84, 0x84, 0x84, 0x84, 0x86, 0x86, 0x86, 0x86 };
    private static readonly byte[] kEnemyBombExplosion_Flags = { 0, 0x40, 0x80, 0xc0, 0, 0x40, 0x80, 0xc0, 0, 0x40, 0x80, 0xc0, 0, 0, 0, 0 };
    private static void SpriteDraw_SpriteBombExplosion(int k)  // 85c113
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int @base = sprite_delay_aux1[k] >> 1 & 0xc;
        for (int i = 3; i >= 0; i--, oam += 4)
        {
            int j = @base + i;
            g_ram[oam + 0] = (byte)(kEnemyBombExplosion_X[j] + info.x);
            g_ram[oam + 1] = (byte)(kEnemyBombExplosion_Y[j] + info.y);
            g_ram[oam + 2] = kEnemyBombExplosion_Char[j];
            g_ram[oam + 3] = (byte)(kEnemyBombExplosion_Flags[j] | info.flags);
        }
        Sprite_CorrectOamEntries(k, 3, 2);
    }

    private static void BombGuard(int k)
    {
        BombTrooper_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        Sprite_CheckDamageToAndFromLink(k);
        sprite_head_dir[k] = sprite_D[k] = Sprite_DirectionToFaceLink(k);
        if (sprite_ai_state[k] == 0)
        {
            if (sprite_delay_main[k] == 0)
            {
                sprite_ai_state[k] = 1;
                sprite_delay_main[k] = 112;
            }
        }
        else
        {
            int j = sprite_delay_main[k];
            if (j == 0)
            {
                sprite_ai_state[k] = 0;
                sprite_delay_main[k] = 32;
                return;
            }
            sprite_subtype2[k] = (byte)(j >= 80 ? 1 : 0);
            if (j == 32)
                BombGuard_CreateBomb(k);
            sprite_graphics[k] = kJavelinTrooper_Tab2[(sprite_D[k] << 3 | j >> 4) + 32];
        }
    }

    private static void BombGuard_CreateBomb(int k)
    {
        ReadOnlySpan<sbyte> kBombTrooperBomb_X = [0, 1, 9, -8];
        ReadOnlySpan<sbyte> kBombTrooperBomb_Y = [-12, -12, -15, -13];
        ReadOnlySpan<sbyte> kBombTrooperBomb_Zvel = [32, 40, 48, 56, 64, 64, 64, 64, 64, 64, 64, 64, 64, 64, 64, 64];
        SpriteSpawnInfo info;
        int j = Sprite_SpawnDynamically(k, 0x4a, out info);
        if (j >= 0)
        {
            int i = sprite_D[k];
            Sprite_SetX(j, info.r0_x + kBombTrooperBomb_X[i]);
            Sprite_SetY(j, info.r2_y + kBombTrooperBomb_Y[i]);
            Sprite_ApplySpeedTowardsLink(j, 16);
            PointU8 pt;
            sprite_C[j] = 1;
            Sprite_DirectionToFaceLink(j, out pt);
            byte px = pt.x, py = pt.y;
            if (sign8(px)) px = (byte)(-(sbyte)px);
            if (sign8(py)) py = (byte)(-(sbyte)py);
            sprite_z_vel[j] = (byte)kBombTrooperBomb_Zvel[(py | px) >> 4];
            sprite_flags3[j] = (byte)((sprite_flags3[k] & 0xee) | 0x18);
            sprite_oam_flags[j] = 8;
            sprite_delay_aux1[j] = 255;
            sprite_health[j] = 0;
            Misc.SpriteSfx_QueueSfx3WithPan(j, 0x13);
        }
    }

    // =========================================================================
    // BlueGuard / Soldier (sprite types 0x41-0x43)
    // =========================================================================
    public static void Sprite_41_BlueGuard(int k)
    {
        if (sprite_C[k] != 0)
            Probe(k);
        else
            Guard_Main(k);
    }

    private static void Probe(int k)  // 85c15d
    {
        SpriteAddXY(k, (sbyte)sprite_x_vel[k], (sbyte)sprite_y_vel[k]);
        bool is_close;
        if (sprite_type[sprite_C[k] - 1] == 0xce) {
            // parent is blind the thief?
            ushort x = (ushort)(cur_sprite_x - link_x_coord + 16);
            ushort y = (ushort)(link_y_coord - cur_sprite_y + 24);
            is_close = (x < 32 && y < 32);
        } else {
            if (Probe_CheckTileSolidity(k) && sprite_tiletype != 9 || link_cape_mode != 0) {
                sprite_state[k] = 0;
                return;
            }
            ushort x = (ushort)(cur_sprite_x - link_x_coord);
            ushort y = (ushort)(cur_sprite_y - link_y_coord);
            is_close = (x < 16 && y < 16 && sprite_floor[k] == link_is_on_lower_level);
        }
        if (is_close) {
            int p = sprite_C[k] - 1;
            if (sprite_ai_state[p] != 3) {
                sprite_ai_state[p] = 3;
                if (sprite_type[p] != 0xce) {
                    sprite_delay_main[p] = 16;
                    sprite_subtype2[p] = 0;
                }
            }
            sprite_state[k] = 0;
        } else {
            PrepOamCoordsRet oam = new();
            if (Sprite_PrepOamCoordOrDoubleRet(k, ref oam))
                return;
            if ((oam.x | oam.y) >= 256)
                sprite_state[k] = 0;
        }
    }

    private static void Guard_Main(int k)
    {
        byte bak1 = sprite_graphics[k];
        byte bak2 = sprite_D[k];
        if (sprite_delay_aux1[k] != 0)
        {
            sprite_D[k] = kSoldier_DirectionLockSettings[bak2];
            sprite_graphics[k] = kSoldier_Gfx[bak2];
        }
        Guard_HandleAllAnimation(k);
        sprite_D[k] = bak2;
        sprite_graphics[k] = bak1;
        if (sprite_state[k] == 5)
        {
            if (submodule_index == 0)
            {
                sprite_subtype2[k]++;
                Guard_TickAndUpdateBody(k);
                sprite_subtype2[k]++;
                Guard_TickAndUpdateBody(k);
            }
            return;
        }
        if (Sprite_ReturnIfInactive(k)) return;
        Guard_ParrySwordAttacks(k);
        if ((Sprite_CheckDamageToLink(k) || sprite_alert_flag != 0) && sprite_ai_state[k] < 3)
        {
            sprite_ai_state[k] = 3;
            Guard_SetTimerAndAssertTileHitBox(k, 0x20);
        }
        else if (sprite_F[k] != 0 && sprite_F[k] >= 4)
        {
            sprite_ai_state[k] = 4;
            Guard_SetTimerAndAssertTileHitBox(k, 0x80);
        }
        if (Sprite_ReturnIfRecoiling(k)) return;
        if ((sprite_subtype[k] & 7) < 5)
        {
            if (sprite_wallcoll[k] == 0)
                ParallelWorlds.GuardMoves(k);
            Sprite_CheckTileCollision(k);
        }
        else
        {
            ParallelWorlds.GuardMoves(k);
        }
        if (sprite_ai_state[k] != 4)
            sprite_G[k] = 0;
        switch (sprite_ai_state[k])
        {
            case 0:
                Sprite_ZeroVelocity_XY(k);
                if (sprite_delay_main[k] != 0) break;
                sprite_ai_state[k]++;
                if (sprite_subtype[k] != 0 && (sprite_subtype[k] & 7) < 5)
                {
                    sprite_delay_main[k] = kSoldier_Delay[sprite_subtype[k] >> 3 & 3];
                    sprite_D[k] ^= 1;
                    sprite_subtype2[k] = 0;
                }
                else
                {
                    sprite_delay_main[k] = (byte)((GetRandomNumber() & 0x3f) + 0x28);
                    byte tt = sprite_D[k];
                    byte u = (byte)(GetRandomNumber() & 3);
                    sprite_D[k] = u;
                    if (tt == u || ((tt ^ u) & 2) != 0) return;
                }
                sprite_delay_aux1[k] = 12;
                break;
            case 1:
                Sprite_Guard_SendOutProbe(k);
                if ((sprite_subtype[k] & 7) >= 5)
                {
                    Guard_ShootProbeAndStuff(k);
                    return;
                }
                if (sprite_delay_main[k] == 0)
                {
                    Sprite_ZeroVelocity_XY(k);
                    sprite_ai_state[k] = 2;
                    sprite_delay_main[k] = 160;
                    return;
                }
                if ((sprite_subtype2[k] & 1) == 0)
                    sprite_delay_main[k]++;
                if ((sprite_wallcoll[k] & 0xf) != 0)
                {
                    sprite_D[k] ^= 1;
                    Guard_SetGlanceTo12(k);
                }
                {
                    int dir = sprite_D[k];
                    sprite_x_vel[k] = (byte)kSoldier_Xvel[dir];
                    sprite_y_vel[k] = (byte)kSoldier_Yvel[dir];
                    sprite_head_dir[k] = (byte)dir;
                }
                Guard_TickAndUpdateBody(k);
                break;
            case 2:
                Sprite_ZeroVelocity_XY(k);
                Sprite_Guard_SendOutProbe(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_delay_main[k] = 0x20;
                    sprite_ai_state[k] = 0;
                }
                else if (sprite_delay_main[k] < 0x80)
                {
                    int tt2 = sprite_D[k] * 8 | (sprite_delay_main[k] >> 3 & 7);
                    sprite_head_dir[k] = kSoldier_HeadDirs[tt2];
                }
                break;
            case 3:
                Sprite_ZeroVelocity_XY(k);
                sprite_head_dir[k] = Sprite_DirectionToFaceLink(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 4;
                    Guard_SetTimerAndAssertTileHitBox(k, 255);
                }
                break;
            case 4:
                if (sprite_delay_main[k] != 0)
                    Soldier_Func12(k);
                else
                {
                    sprite_anim_clock[k] = kSoldier_Tab1[sprite_D[k]];
                    Sprite_ZeroVelocity_XY(k);
                    sprite_ai_state[k] = 2;
                    sprite_delay_main[k] = 160;
                }
                break;
        }
    }

    public static void Guard_HandleAllAnimation(int k)
    {
        PrepOamCoordsRet poc = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref poc)) return;
        Guard_AnimateHead(k, 0, ref poc);
        Guard_AnimateBody(k, kSoldier_Draw2_OamIdx[sprite_D[k]] >> 2, ref poc);
        Guard_AnimateWeapon(k, ref poc);
        if ((sprite_flags3[k] & 0x10) != 0)
            SpriteDraw_Shadow_custom(k, ref poc, kSoldier_DrawShadow[sprite_D[k]]);
    }

    private static void Guard_TickAndUpdateBody(int k)
    {
        sprite_subtype2[k]++;
        int t = sprite_D[k] * 4 + (sprite_subtype2[k] >> 3 & 3);
        sprite_graphics[k] = kSoldier_Gfx2[t];
    }

    private static void Guard_SetTimerAndAssertTileHitBox(int k, byte a)
    {
        sprite_delay_main[k] = a;
        sprite_subtype[k] = 0;
        sprite_flags[k] = (byte)((sprite_flags[k] & 0xf) | 0x60);
    }

    private static void Soldier_Func12(int k)
    {
        if (((k ^ frame_counter) & 0x1f) == 0)
        {
            if (sprite_G[k] == 0)
            {
                sprite_G[k] = 1;
                Misc.SpriteSfx_QueueSfx3WithPan(k, 4);
            }
            Sprite_ApplySpeedTowardsLink(k, 16);
            sprite_D[k] = sprite_head_dir[k] = Sprite_DirectionToFaceLink(k);
        }
        Guard_ApplySpeedInDirection(k);
        sprite_subtype2[k]++;
        Guard_TickAndUpdateBody(k);
    }

    private static void Guard_ApplySpeedInDirection(int k)
    {
        if (sprite_wallcoll[k] == 0) return;
        int i;
        if ((sprite_wallcoll[k] & 3) != 0)
            i = 2 + Sprite_IsBelowLink(k).a;
        else
            i = Sprite_IsRightOfLink(k).a;
        sprite_x_vel[k] = (byte)kSoldier_SetTowardsVel[i];
        sprite_y_vel[k] = (byte)kSoldier_SetTowardsVel[i + 2];
    }

    private static void Sprite_Guard_SendOutProbe(int k)
    {
        if (((k + frame_counter) & 3 | sprite_pause[k]) != 0) return;
        byte a = sprite_anim_clock[k]++;
        byte r15 = (byte)(((a & 0x1f) + kSprite_SpawnProbeStaggered_Tab[sprite_D[k]]) & 0x3f);
        Sprite_SpawnProbeAlways(k, r15);
    }

    // =========================================================================
    // HogSpearMan / Bold pursuit guard (sprite type 0x45)
    // =========================================================================
    public static void Sprite_45_HogSpearMan(int k)
    {
        Guard_HandleAllAnimation(k);
        if (Sprite_ReturnIfInactive(k)) return;
        BoltGuard_TriggerChaseTheme(k);
        Guard_ParrySwordAttacks(k);
        if (Sprite_ReturnIfRecoiling(k)) return;
        if (sprite_wallcoll[k] == 0)
            ParallelWorlds.GuardMoves(k);
        Sprite_CheckTileCollision(k);
        Sprite_CheckDamageToLink(k);
        if (((k ^ frame_counter) & 15) == 0)
        {
            sprite_head_dir[k] = sprite_D[k] = Sprite_DirectionToFaceLink(k);
            Sprite_ApplySpeedTowardsLink(k, 18);
            Guard_ApplySpeedInDirection(k);
        }
        sprite_subtype2[k]++;
        Guard_TickAndUpdateBody(k);
    }

    private static void BoltGuard_TriggerChaseTheme(int k)
    {
        if (sprite_G[k] != 16 && sprite_G[k]++ == 15)
        {
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x4);
            if (GameHost.Story.WorldStep() == 2 && (byte)overworld_area_index == 24 && GameHost.World.SongAt(SongMoment.SoldiersAlarm, 12) is not 0 and var song)   // port: mods
                music_control = (byte)song;
        }
    }

    // =========================================================================
    // BluesainBolt / Psycho Trooper (sprite type 0x44)
    // =========================================================================
    public static void Sprite_44_BluesainBolt(int k)
    {
        PsychoTrooper_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        BoltGuard_TriggerChaseTheme(k);
        Guard_ParrySwordAttacks(k);
        if (Sprite_ReturnIfRecoiling(k)) return;
        if (sprite_wallcoll[k] == 0)
            ParallelWorlds.GuardMoves(k);
        Sprite_CheckTileCollision(k);
        Sprite_CheckDamageToLink(k);
        if (((k ^ frame_counter) & 15) == 0)
        {
            sprite_D[k] = sprite_head_dir[k] = Sprite_DirectionToFaceLink(k);
            Sprite_ApplySpeedTowardsLink(k, 18);
            Guard_ApplySpeedInDirection(k);
        }
        sprite_graphics[k] = kFlailTrooperGfx[++sprite_subtype2[k] >> 1 & 7 | sprite_D[k] << 3];
    }

    // =========================================================================
    // RedJavelinGuard (sprite type 0x48)
    // =========================================================================
    public static void Sprite_48_RedJavelinGuard(int k)
    {
        ReadOnlySpan<byte> kJavelinTrooper_Gfx = [12, 0, 18, 8];
        byte bak0 = sprite_graphics[k];
        int j = sprite_D[k];
        if (sprite_delay_aux1[k] != 0)
        {
            sprite_D[k] = kSoldier_DirectionLockSettings[j];
            sprite_graphics[k] = kJavelinTrooper_Gfx[j];
        }
        JavelinTrooper_Draw(k);
        sprite_D[k] = (byte)j;
        sprite_graphics[k] = bak0;
        SoldierThrowing_Common(k);
    }

    // =========================================================================
    // BlueArcher (sprite type 0x46)
    // =========================================================================
    public static void Sprite_46_BlueArcher(int k)
    {
        byte bak0 = sprite_graphics[k];
        int j = sprite_D[k];
        if (sprite_delay_aux1[k] != 0)
        {
            sprite_D[k] = kSoldier_DirectionLockSettings[j];
            sprite_graphics[k] = kSoldier_Gfx[j];
        }
        ArcherSoldier_Draw(k);
        sprite_D[k] = (byte)j;
        sprite_graphics[k] = bak0;
        SoldierThrowing_Common(k);
    }

    private static void SoldierThrowing_Common(int k)
    {
        ReadOnlySpan<byte> kSolderThrowing_DirFlags = [3, 3, 12, 12];
        ReadOnlySpan<sbyte> kSolderThrowing_Xd = [-80, 80, 0, -8, -80, 80, -8, 8];
        ReadOnlySpan<sbyte> kSolderThrowing_Yd = [8, 8, -80, 80, 8, 8, -80, 80];

        if (Sprite_ReturnIfInactive(k)) return;
        if ((Sprite_CheckDamageToAndFromLink(k) || sprite_alert_flag != 0) && sprite_ai_state[k] < 3)
        {
            sprite_ai_state[k] = 3;
            sprite_delay_main[k] = 32;
        }
        if (sprite_F[k] >= 4)
        {
            sprite_ai_state[k] = 4;
            sprite_delay_main[k] = 60;
            sprite_subtype2[k] = 0;
        }
        if (Sprite_ReturnIfRecoiling(k)) return;
        if (sprite_wallcoll[k] == 0)
            Sprite_MoveXY(k);
        Sprite_CheckTileCollision(k);
        int j;
        switch (sprite_ai_state[k])
        {
            case 0: // resting
                Sprite_ZeroVelocity_XY(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = (byte)(0x50 + (GetRandomNumber() & 0x7f));
                    byte jbak = sprite_D[k];
                    sprite_D[k] = (byte)(GetRandomNumber() & 3);
                    if (sprite_D[k] != jbak && ((sprite_D[k] ^ jbak) & 2) == 0)
                        sprite_delay_aux1[k] = 12;
                }
                break;
            case 1: // walking
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 2;
                    sprite_delay_main[k] = 160;
                    return;
                }
                Sprite_Guard_SendOutProbe(k);
                if ((sprite_wallcoll[k] & 0xf) != 0)
                {
                    sprite_D[k] ^= 1;
                    Guard_SetGlanceTo12(k);
                }
                j = sprite_D[k];
                sprite_x_vel[k] = (byte)kSoldier_Xvel[j];
                sprite_y_vel[k] = (byte)kSoldier_Yvel[j];
                sprite_head_dir[k] = (byte)j;
                sprite_subtype2[k]++;
                if ((sprite_subtype2[k] & 0xf) == 0 && ++sprite_A[k] == 2)
                    sprite_A[k] = 0;
                sprite_graphics[k] = kSoldier_Gfx2[sprite_D[k] * 4 + sprite_A[k] + (sprite_type[k] == 0x48 ? 16 : 0)];
                break;
            case 2: // looking
                Sprite_ZeroVelocity_XY(k);
                Sprite_Guard_SendOutProbe(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_delay_main[k] = 32;
                    sprite_ai_state[k] = 0;
                }
                else if (sprite_delay_main[k] < 0x80)
                {
                    int tt = sprite_D[k] * 8 | (sprite_delay_main[k] >> 3 & 7);
                    sprite_head_dir[k] = kSoldier_HeadDirs[tt];
                }
                break;
            case 3: // noticed player
                Sprite_ZeroVelocity_XY(k);
                sprite_head_dir[k] = Sprite_DirectionToFaceLink(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 4;
                    sprite_delay_main[k] = 60;
                    sprite_subtype2[k] = 0;
                }
                break;
            case 4: // agitated
                j = sprite_D[k];
                if ((sprite_wallcoll[k] & kSolderThrowing_DirFlags[j]) != 0 || sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 24;
                    return;
                }
                if (((frame_counter ^ k) & 7) == 0)
                {
                    sprite_D[k] = sprite_head_dir[k] = (byte)(j = Sprite_DirectionToFaceLink(k));
                    if (sprite_type[k] == 0x48) j += 4;
                    ushort x = (ushort)(link_x_coord + kSolderThrowing_Xd[j]);
                    ushort y = (ushort)(link_y_coord + kSolderThrowing_Yd[j]);
                    var pt = Sprite_ProjectSpeedTowardsLocation(k, x, y, 24);
                    sprite_x_vel[k] = pt.x;
                    sprite_y_vel[k] = pt.y;
                    if ((byte)(pt.xdiff + 6) < 12 && (byte)(pt.ydiff + 6) < 12)
                    {
                        sprite_ai_state[k]++;
                        sprite_delay_main[k] = 24;
                        return;
                    }
                }
                sprite_subtype2[k]++;
                // C: goto agitated_jump_to (increments sprite_subtype2 a second time)
                sprite_subtype2[k]++;
                if ((sprite_subtype2[k] & 0xf) == 0 && ++sprite_A[k] == 2)
                    sprite_A[k] = 0;
                sprite_graphics[k] = kSoldier_Gfx2[sprite_D[k] * 4 + sprite_A[k] + (sprite_type[k] == 0x48 ? 16 : 0)];
                break;
            case 5: // attack
                sprite_anim_clock[k] = kSoldier_Tab1[sprite_D[k]];
                Sprite_ZeroVelocity_XY(k);
                j = sprite_delay_main[k];
                if (j == 0)
                {
                    sprite_ai_state[k] = 2;
                    sprite_delay_main[k] = 160;
                    return;
                }
                sprite_subtype2[k] = (byte)(j >= 40 ? 255 : 0);
                if (j == 12)
                    Guard_LaunchProjectile(k);
                sprite_graphics[k] = kJavelinTrooper_Tab2[sprite_D[k] * 8 + (j >> 3) + (sprite_type[k] == 0x48 ? 32 : 0)];
                break;
        }
    }

    private static readonly sbyte[] kJavelinProjectile_Xvel_C = { 48, -48, 0, 0, 32, -32, 0, 0 };   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly sbyte[] kJavelinProjectile_Yvel_C = { 0, 0, 48, -48, 0, 0, 32, -32 };   // (a version's own: tools/RomData/code_operands.txt)
    private static void Guard_LaunchProjectile(int k)
    {
        ReadOnlySpan<sbyte> kJavelinProjectile_X = [16, -8, 3, 11, 12, -4, 12, -4];
        ReadOnlySpan<sbyte> kJavelinProjectile_Y = [2, 2, 16, -8, -2, -2, 2, -8];
        sbyte[] kJavelinProjectile_Xvel = VersionTables.SBytes("kJavelinProjectile_Xvel", kJavelinProjectile_Xvel_C);
        sbyte[] kJavelinProjectile_Yvel = VersionTables.SBytes("kJavelinProjectile_Yvel", kJavelinProjectile_Yvel_C);
        ReadOnlySpan<byte> kJavelinProjectile_Flags4 = [5, 5, 6, 6];
        SpriteSpawnInfo info;
        int j = Sprite_SpawnDynamically(k, 0x1b, out info);
        if (j < 0) return;
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x5);
        int i = sprite_D[k] + (sprite_type[k] >= 0x48 ? 4 : 0);
        Sprite_SetX(j, info.r0_x + kJavelinProjectile_X[i]);
        Sprite_SetY(j, info.r2_y + kJavelinProjectile_Y[i]);
        sprite_x_vel[j] = (byte)kJavelinProjectile_Xvel[i];
        sprite_y_vel[j] = (byte)kJavelinProjectile_Yvel[i];
        i &= 3;
        sprite_D[j] = (byte)i;
        sprite_flags4[j] = kJavelinProjectile_Flags4[i];
        sprite_z[j] = 0;
        sprite_A[j] = (byte)(sprite_type[k] >= 0x48 ? 1 : 0);
        if (sprite_A[j] != 0 && link_shield_type == 0)
            sprite_flags5[j] &= unchecked((byte)~0x20);
    }

    private static void Guard_ShootProbeAndStuff(int k)
    {
        int i = sprite_B[k];
        sprite_x_vel[k] = (byte)kSoldierB_Xvel[i];
        sprite_y_vel[k] = (byte)kSoldierB_Yvel[i];
        Sprite_CheckTileCollision(k);
        if (sprite_delay_aux2[k] != 0)
        {
            if (sprite_delay_aux2[k] == 44)
                sprite_B[k] = (byte)(i = kSoldierB_NextB[i]);
        }
        else if ((sprite_wallcoll[k] & kSoldierB_Mask[i]) == 0)
        {
            sprite_delay_aux2[k] = 88;
        }
        if ((sprite_wallcoll[k] & kSoldierB_Mask2[i]) != 0)
            sprite_B[k] = (byte)(i = kSoldierB_NextB2[i]);
        sprite_x_vel[k] = (byte)kSoldierB_Xvel2[i];
        sprite_y_vel[k] = (byte)kSoldierB_Yvel2[i];
        sprite_head_dir[k] = sprite_D[k] = kSoldierB_Dir[i];
        Guard_TickAndUpdateBody(k);
    }

    // =========================================================================
    // RedBushGuard (sprite type 0x49)
    // =========================================================================
    public static void Sprite_49_RedBushGuard(int k)
    {
        if (sprite_ai_state[k] != 0)
        {
            if (sprite_ai_state[k] == 2)
                BushJavelinSoldier_Draw(k);
            else
                BushSoldierCommon_Draw(k);
        }
        Sprite_BushGuard_Main(k);
    }

    // =========================================================================
    // GreenBushGuard (sprite type 0x47)
    // =========================================================================
    public static void Sprite_47_GreenBushGuard(int k)
    {
        if (sprite_ai_state[k] != 0)
        {
            if (sprite_graphics[k] >= 14)
                ArcherSoldier_Draw(k);
            else
                BushSoldierCommon_Draw(k);
        }
        Sprite_BushGuard_Main(k);
    }

    private static void Sprite_BushGuard_Main(int k)
    {
        ReadOnlySpan<byte> kBushSoldier_Gfx = [
            4, 4, 4, 4, 4, 4, 4, 4, 0, 1, 0, 1, 0, 1, 0, 1,
            0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1
        ];
        ReadOnlySpan<byte> kBushSoldier_Gfx2 = [0, 1, 0, 1, 0, 1, 0, 1, 0, 2, 3, 4, 4, 4, 4, 4];
        if (Sprite_ReturnIfInactive(k)) return;
        sprite_ignore_projectile[k] = 1;
        switch (sprite_ai_state[k])
        {
            case 0:
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 1;
                    sprite_delay_main[k] = 64;
                }
                break;
            case 1:
                Sprite_CheckDamageFromLink(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 2;
                    sprite_delay_main[k] = 48;
                    sprite_head_dir[k] = sprite_D[k] = Sprite_DirectionToFaceLink(k);
                }
                else
                {
                    if (sprite_delay_main[k] == 0x20)
                        BushGuard_SpawnFoliage(k);
                    sprite_graphics[k] = kBushSoldier_Gfx[sprite_delay_main[k] >> 2];
                }
                break;
            case 2:
                sprite_ignore_projectile[k] = 0;
                Sprite_CheckDamageToAndFromLink(k);
                {
                    int j = sprite_delay_main[k];
                    if (j == 0)
                    {
                        sprite_ai_state[k] = 3;
                        sprite_delay_main[k] = 48;
                        goto case 3;
                    }
                    sprite_A[k] = (byte)(j < 40 ? 0xff : 0x00);
                    if (j == 16)
                        Guard_LaunchProjectile(k);
                    sprite_graphics[k] = kJavelinTrooper_Tab2[sprite_D[k] * 8 + (j >> 3) + (sprite_type[k] == 0x49 ? 32 : 0)];
                }
                break;
            case 3:
                Sprite_CheckDamageToAndFromLink(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 0;
                    sprite_delay_main[k] = 64;
                }
                else
                    sprite_graphics[k] = kBushSoldier_Gfx2[sprite_delay_main[k] >> 2];
                break;
        }
    }

    private static void BushGuard_SpawnFoliage(int k)
    {
        SpriteSpawnInfo info;
        int j = Sprite_SpawnDynamically(k, 0xec, out info);
        if (j < 0) return;
        Sprite_SetSpawnedCoordinates(j, ref info);
        sprite_state[j] = 6;
        sprite_delay_main[j] = 32;
        sprite_flags2[j] += 3;
        sprite_C[j] = 2;
    }

    // Constants used in MirrorPortal
    private const byte kPlayerState_Mirror = Player.kPlayerState_Mirror;

    static void Sprite_Raven(int k)
    {
        bool fleeing = false;
        sprite_obj_prio[k] |= 0x30;
        Sprite.SpriteDraw_SingleLarge(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (Sprite.Sprite_ReturnIfRecoiling(k)) return;
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        Sprite.Sprite_MoveXY(k);
        switch (sprite_ai_state[k]) {
        case 0: {
            var r = Sprite.Sprite_IsRightOfLink(k);
            sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & ~0x40) | (r.a * 0x40));
            int x = link_x_coord - cur_sprite_x;
            int y = link_y_coord - cur_sprite_y;
            if ((ushort)(x + 0x50 + (x >= 0 ? 1 : 0)) < 0xa0 && (ushort)(y + 0x58 + (y >= 0 ? 1 : 0)) < 0xa0) {
                sprite_ai_state[k]++;
                sprite_delay_main[k] = 24;
                Misc.SpriteSfx_QueueSfx3WithPan(k, 0x1e);
            }
            break;
        }
        case 1:
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k]++;
                int j = sprite_A[k];
                sprite_delay_main[k] = kRaven_AscendTime[j];
                Sprite.Sprite_ApplySpeedTowardsLink(k, 32);
            }
            sprite_z[k]++;
            sprite_graphics[k] = (byte)((frame_counter >> 1 & 1) + 1);
            break;
        case 2:
            if (sprite_delay_main[k] == 0 && !(is_in_dark_world != 0 && sprite_A[k] != 0))
                sprite_ai_state[k]++;
            goto case_fly;
        case 3:
            fleeing = true;
            goto case_fly;
        }
        return;
    case_fly:
        if (((k ^ frame_counter) & 1) == 0) {
            var pt = Sprite.Sprite_ProjectSpeedTowardsLink(k, (byte)(fleeing ? 48 : 32));
            int ptx = fleeing ? -pt.x : pt.x;
            int pty = fleeing ? -pt.y : pt.y;
            if (sprite_x_vel[k] != (byte)ptx)
                sprite_x_vel[k] = (byte)(sprite_x_vel[k] + (sign8(sprite_x_vel[k] - (byte)ptx) ? 1 : -1));
            if (sprite_y_vel[k] != (byte)pty)
                sprite_y_vel[k] = (byte)(sprite_y_vel[k] + (sign8(sprite_y_vel[k] - (byte)pty) ? 1 : -1));
        }
        sprite_graphics[k] = (byte)((frame_counter >> 1 & 1) + 1);
        int jj = (sprite_x_vel[k] >> 7) & 1;
        sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & ~0x40) | (jj * 0x40));
        return;
    }

    // =========================================================================
    // Sprite_HumanMulti_1 (C: sprite_main.c:12624)
    // =========================================================================
    static readonly DrawMultipleData[] kFluteBoyFather_Dmd = {
        new(0, -7, 0x0086, 2), new(0,  0, 0x0088, 2),
        new(0, -6, 0x0086, 2), new(0,  0, 0x0088, 2),
        new(0, -8, 0x0084, 2), new(0,  0, 0x0088, 2),
    };
    static readonly DrawMultipleData[] kBlindHideoutGuy_Dmd = {
        new(0, -8, 0x000c, 2), new(0,  0, 0x00ca, 2),
        new(0, -8, 0x000c, 2), new(0,  0, 0x40ca, 2),
        new(0, -8, 0x000c, 2), new(0,  0, 0x00ca, 2),
        new(0, -8, 0x000c, 2), new(0,  0, 0x40ca, 2),
        new(0, -8, 0x000e, 2), new(0,  0, 0x00ca, 2),
        new(0, -8, 0x000e, 2), new(0,  0, 0x40ca, 2),
        new(0, -8, 0x400e, 2), new(0,  0, 0x00ca, 2),
        new(0, -8, 0x400e, 2), new(0,  0, 0x40ca, 2),
    };
    private static void Sprite_08_PullSwitchUp(int k) { Sprite_PullSwitch_bounce(k); }

    // =========================================================================
    // Priest / SanctuaryMantle (lines 5473-5603)
    // =========================================================================

    public static void Priest_SpawnMantle(int k)
    {
        sprite_state[15]++;
        SpriteSpawnInfo info = default;
        int j = Sprite.Sprite_SpawnDynamically(k, 0x73, out info);
        sprite_state[15] = 0;
        if (j < 0) return;
        sprite_flags2[j] = (byte)((sprite_flags2[j] & 0xf0) | 0x3);
        sprite_x_lo[j] = 0xF0;
        sprite_x_hi[j] = 4;
        sprite_y_lo[j] = 0x37;
        sprite_y_hi[j] = 2;
        sprite_E[j] = 2;
        sprite_flags4[j] = 11;
        sprite_defl_bits[j] |= 0x20;
        sprite_subtype2[j] = 1;
        if (link_y_coord < Sprite.Sprite_GetY(j))
            sprite_C[j] = 1;
    }

    private static void Sprite_SanctuaryMantle(int k)  // 85db9b
    {
        SageMantle_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;

        bool lbl = false;
        if (sprite_C[k] != 0) {
            sprite_A[k] = 0x40;
            goto lbl2;
        }
        if (Sprite.Sprite_CheckDamageToLink_same_layer(k)) {
            Sprite.Sprite_NullifyHookshotDrag();
            link_speed_setting = 0;
            Player.Sprite_RepelDash();
            sprite_delay_aux1[k] = 7;
            lbl = true;
        } else {  // no collision
            if (sprite_delay_aux1[k] != 0) {
                lbl = true;
            } else {
                switch (sprite_subtype2[k]) {
                case 0:
                    sprite_A[k] = 0;
                    bitmask_of_dragstate = 0;
                    link_speed_setting = 0;
                    sprite_subtype2[k]++;
                    break;
                case 1:
                    break;
                }
                return;
            }
        }
        if (lbl) {
            sprite_subtype2[k] = 0;
            bitmask_of_dragstate = 0x81;
            link_speed_setting = 8;
        }
    lbl2:
        switch (sprite_ai_state[k]) {
        case 0: {
            ushort x = Sprite.Sprite_GetX(k);
            Sprite.Sprite_SetX(k, (ushort)(x + 19));
            byte dir = Sprite.Sprite_DirectionToFaceLink(k);
            Sprite.Sprite_SetX(k, x);
            if (dir == 1 || dir == 3) {
                sprite_A[k]++;
                if (sprite_A[k] >= 64) {
                    sprite_ai_state[k]++;
                    flag_is_link_immobilized = 1;
                }
            }
            break;
        }
        case 1:
            Misc.SpriteSfx_QueueSfx3WithPan(k, 24);
            sprite_ai_state[k]++;
            sprite_delay_main[k] = 168;
            sprite_x_vel[k] = 3;
            sprite_delay_aux1[k] = 2;
            break;
        case 2:
            Sprite.Sprite_MoveXY(k);
            if (sprite_delay_main[k] == 0) {
                flag_is_link_immobilized = 0;
                sprite_x_vel[k] = 0;
                sprite_C[k] = 0;
            } else {
                sprite_delay_aux1[k] = 2;
            }
            break;
        }
    }

    // C: sprite_main.c:5559
    private static void SageMantle_Draw(int k)  // 85dc8a
    {
        if (sprite_C[k] == 0)
            Sprite.Oam_AllocateFromRegionB(0x10);
        Sprite.Sprite_DrawMultiple(k, kSageMantle_Dmd, 0, 4);
    }

    // =========================================================================
    // Sprite_Priest (line 5565)
    // =========================================================================

    private static void Sprite_Priest(int k)  // 85dce6
    {
        if (sprite_A[k] == 0)
            Priest_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        Sprite.Sprite_BehaveAsBarrier(k);
        if (Sprite.Sprite_TrackBodyToHead(k))
            Sprite.Sprite_MoveXY(k);
        switch (sprite_subtype2[k]) {
        case 0: Priest_Dying(k); break;
        case 1: Priest_RunRescueCutscene(k); break;
        case 2: Priest_Chillin(k); break;
        }
    }
    private static void Priest_Dying(int k)
    {
        sprite_head_dir[k] = 4;
        sprite_D[k] = 4;
        switch (sprite_ai_state[k])
        {
            case 0:
                if ((Sprite.Sprite_ShowSolicitedMessage(k, 0x1b) & 0x100) != 0)
                {
                    sprite_ai_state[k]++;
                    sprite_graphics[k]++;
                    if (GameHost.Story.GameWritesEvent(GameHost.kEvPriestDying))   // port: story event (mods)
                        sram_progress_flags |= 0x2;
                    sprite_delay_aux2[k] = VersionTables.Byte("kPriestDying_Delay", 128);
                }
                break;
            case 1:
                sprite_graphics[k] = 0;
                if (sprite_delay_aux2[k] == 0)
                    sprite_ai_state[k]++;
                sprite_A[k] = (byte)(frame_counter & 2);
                if ((sprite_delay_aux2[k] & 7) == 0)
                    Misc.SpriteSfx_QueueSfx2WithPan(k, 0x33);
                break;
            case 2:
                sprite_state[k] = 0;
                break;
        }
    }

    private static void Priest_RunRescueCutscene(int k)
    {
        switch (sprite_ai_state[k])
        {
            case 0:
                sprite_head_dir[k] = 0;
                sprite_D[k] = 0;
                if (sprite_delay_main[k] == 0)
                {
                    Sprite.Sprite_ShowMessageUnconditional(0x17);
                    sprite_ai_state[k]++;
                    byte_7FFE01 = 1;
                    Priest_SpawnRescuedPrincess();
                    flag_is_link_immobilized = 1;
                    if (GameHost.Story.GameWritesEvent(GameHost.kEvPriestSentLink))   // port: story event (mods)
                        savegame_map_icons_indicator = 1;
                }
                break;
            case 1:
                if (byte_7FFE01 == 2)
                {
                    Sprite.Sprite_ShowMessageUnconditional(0x18);
                    sprite_ai_state[k]++;
                }
                break;
            case 2:
                if (choice_in_multiselect_box == 0)
                {
                    sprite_ai_state[k]++;
                    flag_is_link_immobilized = 0;
                }
                else
                    sprite_ai_state[k] = 1;
                break;
            case 3:
                sprite_head_dir[k] = (byte)(Sprite.Sprite_DirectionToFaceLink(k, out _) ^ 3);
                int j = Sprite.Sprite_ShowSolicitedMessage(k, 0x16);
                if ((j & 0x100) != 0)
                    sprite_D[k] = sprite_head_dir[k] = (byte)j;
                break;
        }
    }

    private static void Priest_Chillin(int k)
    {
        sprite_head_dir[k] = (byte)(Sprite.Sprite_DirectionToFaceLink(k, out _) ^ 3);
        int m = (link_which_pendants & 7) == 7 ? 0x1a :
                savegame_map_icons_indicator >= 3 ? 0x19 : 0x16;
        int j = Sprite.Sprite_ShowSolicitedMessage(k, (ushort)m);
        if ((j & 0x100) != 0)
        {
            sprite_D[k] = sprite_head_dir[k] = (byte)j;
            link_hearts_filler = 0xa0;
        }
    }

    private static void Priest_SpawnRescuedPrincess()
    {
        SpriteSpawnInfo info = default;
        int k = Sprite.Sprite_SpawnDynamically(0, 0x76, out info);
        if (k < 0) return;
        sprite_D[k] = sprite_head_dir[k] = (byte)(Get_tagalong_layerbits(tagalong_var2) & 3);
        Sprite.Sprite_SetX(k, link_x_coord);
        Sprite.Sprite_SetY(k, link_y_coord);
        sprite_subtype2[k] = 1;
        follower_indicator = 0;
        sprite_ignore_projectile[k]++;
        sprite_flags4[k] = 3;
    }

    // =========================================================================
    // Sprite_Uncle (line 5655)
    // =========================================================================

    private static void Sprite_Uncle(int k)  // 85de2c
    {
        Uncle_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (sprite_subtype2[k] == 0)
            Uncle_AtHouse(k);
        else
            Uncle_InPassage(k);
    }
    private static void Uncle_AtHouse(int k)
    {
        Sprite.Sprite_MoveXY(k);
        switch (sprite_ai_state[k])
        {
            case 0:
                link_x_coord_prev = 0x940;
                link_y_coord_prev = 0x215a;
                Sprite.Sprite_ShowMessageUnconditional(0x1f);
                sprite_ai_state[k]++;
                break;
            case 1:
                if ((frame_counter & 3) != 0) break;
                if (COLDATA_copy0 != 32) { COLDATA_copy0--; COLDATA_copy1--; break; }
                link_pose_during_opening++;
                player_sleep_in_bed_state++;
                link_y_coord = 0x2157;
                flag_is_link_immobilized = 1;
                sprite_ai_state[k]++;
                break;
            case 2:
                Sprite.Sprite_ShowMessageUnconditional(0x0d);
                music_control = 3;
                sprite_graphics[k] = 1;
                sprite_ai_state[k]++;
                break;
            case 3:
                sprite_graphics[k] = (byte)(frame_counter >> 3 & 1);
                if (sprite_delay_main[k] == 0)
                {
                    int j = sprite_A[k];
                    if (j == 2) { sprite_ai_state[k]++; }
                    else
                    {
                        sprite_A[k]++;
                        if (j == 0) sprite_y_lo[k] -= 2;
                        sprite_delay_main[k] = kUncle_LeaveHouse_Delay[j];
                        int d = kUncle_LeaveHouse_Dir[j];
                        sprite_D[k] = (byte)d;
                        sprite_x_vel[k] = (byte)kUncle_LeaveHouse_Xvel[d];
                        sprite_y_vel[k] = (byte)kUncle_LeaveHouse_Yvel[d];
                    }
                }
                break;
            case 4:
                follower_indicator = (byte)(GameFaults.Corrected(GameFaults.UncleLeavesZeldasCall) ? 0 : 5);
                word_7E02CD = 0xdf3;
                if (GameHost.Story.GameWritesEvent(GameHost.kEvUncleLeftHouse))   // port: story event (mods)
                    sram_progress_flags |= 0x10;
                sprite_state[k] = 0;
                flag_is_link_immobilized = 0;
                break;
        }
    }

    private static void Uncle_InPassage(int k)
    {
        switch (sprite_ai_state[k])
        {
            case 0:
                if (Sprite.Sprite_CheckDamageToLink_same_layer(k))
                    Player.Link_CancelDash();
                if ((Sprite.Sprite_ShowMessageOnContact(k, 0xe) & 0x100) != 0)
                {
                    follower_indicator = 0;
                    sprite_ai_state[k]++;
                }
                break;
            case 1:
                item_receipt_method = 0;
                Player.Link_ReceiveItem(0, 0);
                sprite_ai_state[k]++;
                sprite_graphics[k] = 1;
                if (GameHost.Story.GameWritesEvent(GameHost.kEvUncleGaveSword))   // port: story event (mods)
                {
                    which_starting_point = 3;
                    sram_progress_flags |= 1;
                    sram_progress_indicator = 1;
                }
                break;
        }
    }
    private static void Sprite_01_Vulture_bounce(int k)  // 869473
    {
        sprite_obj_prio[k] |= 0x30;
        Vulture_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        Sprite.Sprite_MoveXY(k);
        switch (sprite_ai_state[k]) {
        case 0:  // dormant
            if (++sprite_subtype2[k] == 160) {
                sprite_ai_state[k] = 1;
                Misc.SpriteSfx_QueueSfx3WithPan(k, 0x1e);
                sprite_delay_main[k] = 16;
            }
            break;
        case 1: { // circling
            sprite_graphics[k] = kVulture_Gfx[frame_counter >> 1 & 3];
            if (sprite_delay_main[k] != 0) {
                sprite_z[k]++;
                return;
            }
            if (((k ^ frame_counter) & 1) != 0)
                return;
            var pt = Sprite.Sprite_ProjectSpeedTowardsLink(k, (byte)((k & 0xf) + 24));
            sprite_x_vel[k] = (byte)-pt.y;
            sprite_y_vel[k] = (byte)pt.x;
            if ((byte)(pt.xdiff + 0x28) < 0x50 && (byte)(pt.ydiff + 0x28) < 0x50)
                return;
            sprite_y_vel[k] += (byte)((sbyte)pt.y >> 2);
            sprite_x_vel[k] += (byte)((sbyte)pt.x >> 2);
            break;
        }
        }
    }
    // C: sprite_main.c:8391 - Deadrock (petrification enemy, 3 states)
    private static readonly byte[] kDeadRock_Gfx = { 0, 1, 0, 1, 2, 2, 3, 3, 4 };
    private static readonly byte[] kDeadRock_OamFlags = { 0x40, 0x40, 0, 0, 0, 0x40, 0, 0x40, 0 };
    private static readonly sbyte[] kDeadRock_Xvel = { 32, -32, 0, 0 };
    private static readonly sbyte[] kDeadRock_Yvel = { 0, 0, 32, -32 };
    private static void Sprite_27_Deadrock(int k)  // 86948a
    {
        int j = (sprite_delay_aux2[k] != 0 ? (sprite_delay_aux2[k] & 4) : (sprite_ai_state[k] != 2 ? 1 : 0)) != 0 ? sprite_A[k] : 8;
        sprite_graphics[k] = kDeadRock_Gfx[j];
        sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & ~0x40 | kDeadRock_OamFlags[j]);
        Sprite.SpriteDraw_SingleLarge(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (sprite_F[k] == 0 && (Sprite.Sprite_CheckDamageFromLink(k) & Sprite.kCheckDamageFromPlayer_Carry) != 0 && sound_effect_1 == 0)
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0xb);
        if (Sprite.Sprite_CheckDamageToLink_same_layer(k)) {
            Sprite.Sprite_NullifyHookshotDrag();
            Player.Sprite_RepelDash();
        }
        if (sprite_F[k] == 14) {
            sprite_ai_state[k] = 2;
            sprite_delay_aux1[k] = 255;
            sprite_delay_aux2[k] = 64;
        }
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        switch (sprite_ai_state[k]) {
        case 0:  // pick dir
            if (sprite_delay_main[k] == 0) {
                sprite_flags2[k] &= unchecked((byte)~0x80);
                sprite_defl_bits[k] &= unchecked((byte)~4);
                sprite_flags3[k] &= unchecked((byte)~0x40);
                sprite_ai_state[k]++;
                sprite_delay_main[k] = (byte)((Misc.GetRandomNumber() & 31) + 32);
                if (++sprite_B[k] == 4) {
                    sprite_B[k] = 0;
                    j = Sprite.Sprite_DirectionToFaceLink(k);
                } else {
                    j = Misc.GetRandomNumber() & 3;
                }
                Deadrock_set_dir(k, j);
            }
            break;
        case 1:  // walk
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k] = 0;
                sprite_delay_main[k] = 32;
            } else {
                Sprite.Sprite_MoveXY(k);
                if (Sprite.Sprite_CheckTileCollision(k) != 0) {
                    j = sprite_D[k] ^ 1;
                    Deadrock_set_dir(k, j);
                    break;
                }
                sprite_A[k] = (byte)(sprite_D[k] << 1 | ++sprite_subtype2[k] >> 2 & 1);
            }
            break;
        case 2:  // petrified
            sprite_flags2[k] |= 0x80;
            sprite_defl_bits[k] |= 4;
            sprite_flags3[k] |= 0x40;
            if ((frame_counter & 1) == 0) {
                if (sprite_delay_aux1[k] == 0) {
                    sprite_ai_state[k] = 0;
                    sprite_delay_main[k] = 16;
                } else if (sprite_delay_aux1[k] == 0x20) {
                    sprite_delay_aux2[k] = 0x40;
                }
            } else {
                sprite_delay_aux1[k]++;
            }
            break;
        }
    }
    // C: set_dir label of Sprite_27_Deadrock
    private static void Deadrock_set_dir(int k, int j)
    {
        sprite_D[k] = (byte)j;
        sprite_x_vel[k] = (byte)kDeadRock_Xvel[j];
        sprite_y_vel[k] = (byte)kDeadRock_Yvel[j];
    }

    // C: sprite_main.c:8466 - Sluggula (wandering bomb dropper, 2 states)
    private static readonly sbyte[] kSluggula_XYvel = { 16, -16, 0, 0, 16, -16 };
    private static readonly byte[] kSluggula_Gfx = { 0, 1, 0, 1, 2, 3, 4, 5 };
    private static readonly byte[] kSluggula_OamFlags = { 0x40, 0x40, 0, 0, 0, 0, 0, 0 };
    private static void Sprite_20_Sluggula(int k)  // 8695d9
    {
        int j = sprite_D[k] << 1 | (sprite_subtype2[k] & 8) >> 3;
        sprite_graphics[k] = kSluggula_Gfx[j];
        sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & 191 | kSluggula_OamFlags[j]);
        Sprite.SpriteDraw_SingleLarge(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        sprite_subtype2[k]++;
        switch (sprite_ai_state[k]) {
        case 0:  // normal
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k] = 1;
                sprite_delay_main[k] = (byte)((Misc.GetRandomNumber() & 31) + 32);
                sprite_D[k] = (byte)(j = sprite_delay_main[k] & 3);
                sprite_x_vel[k] = (byte)kSluggula_XYvel[j];
                sprite_y_vel[k] = (byte)kSluggula_XYvel[j + 2];
            } else if (sprite_delay_main[k] == 16 && (Misc.GetRandomNumber() & 1) == 0) {
                Sluggula_DropBomb(k);
            }
            break;
        case 1:  // break from bombing
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k] = 0;
                sprite_delay_main[k] = 32;
            }
            Sprite.Sprite_MoveXY(k);
            if (Sprite.Sprite_CheckTileCollision(k) == 0)
                return;
            j = (sprite_D[k] ^= 1);
            sprite_x_vel[k] = (byte)kSluggula_XYvel[j];
            sprite_y_vel[k] = (byte)kSluggula_XYvel[j + 2];
            break;
        }
    }

    // C: sprite_main.c:8506
    private static void Sluggula_DropBomb(int k)  // 869673
    {
        int j = Sprite.Sprite_SpawnDynamicallyEx(k, 0x4a, out Sprite.SpriteSpawnInfo info, 11);
        if (j >= 0) {
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
            Sprite.Sprite_TransmuteToBomb(j);
        }
    }
    private static readonly sbyte[] kPoe_Accel = { 1, -1, 2, -2 };
    private static readonly sbyte[] kPoe_ZvelTarget = { 8, -8 };
    private static readonly sbyte[] kPoe_XvelTarget = { 16, -16, 28, -28 };
    private static readonly byte[] kPoe_OamFlags = { 0x40, 0 };
    private static readonly sbyte[] kPoe_Yvel = { 8, -8 };
    private static void Sprite_19_Poe(int k)  // 869688
    {
        int j;
        sprite_D[k] = (byte)(j = sprite_x_vel[k] >> 7);
        sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & ~0x40 | kPoe_OamFlags[j]);
        if (sprite_E[k] == 0)
            sprite_obj_prio[k] |= 0x30;
        Poe_Draw(k);
        oam_cur_ptr += 4;
        oam_ext_cur_ptr++;
        sprite_flags2[k]--;
        Sprite.SpriteDraw_SingleLarge(k);
        sprite_flags2[k]++;
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        if (sprite_E[k] != 0) {
            if (++sprite_z[k] == 12)
                sprite_E[k] = 0;
            return;
        }
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        sprite_subtype2[k]++;
        Sprite.Sprite_MoveXY(k);
        if ((frame_counter & 1) == 0) {
            j = sprite_G[k] & 1;
            sprite_z_vel[k] += (byte)kPoe_Accel[j];
            if (sprite_z_vel[k] == (byte)kPoe_ZvelTarget[j])
                sprite_G[k]++;
        }
        Sprite.Sprite_MoveZ(k);
        sprite_y_vel[k] = 0;
        switch (sprite_ai_state[k]) {
        case 0:  // select vertical dir
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k] = 1;
                if ((Misc.GetRandomNumber() & 12) == 0)
                    sprite_head_dir[k] = Sprite.Sprite_IsBelowLink(k).a;
                else
                    sprite_head_dir[k] = (byte)(Misc.GetRandomNumber() & 1);
            }
            break;
        case 1:  // roaming
            if ((frame_counter & 1) == 0) {
                int j2 = (sprite_anim_clock[k] & 1) + is_in_dark_world * 2;
                sprite_x_vel[k] += (byte)kPoe_Accel[j2];
                if (sprite_x_vel[k] == (byte)kPoe_XvelTarget[j2]) {
                    sprite_anim_clock[k]++;
                    sprite_ai_state[k] = 0;
                    sprite_delay_main[k] = (byte)((Misc.GetRandomNumber() & 31) + 16);
                }
            }
            sprite_y_vel[k] = (byte)kPoe_Yvel[sprite_head_dir[k]];
            break;
        }
    }
    private static readonly sbyte[] kMoldorm_Xvel = { 24, 22, 17, 9, 0, -9, -17, -22, -24, -22, -17, -9, 0, 9, 17, 22 };
    private static readonly sbyte[] kMoldorm_Yvel = { 0, 9, 17, 22, 24, 22, 17, 9, 0, -9, -17, -22, -24, -22, -17, -9 };
    private static readonly byte[] kMoldorm_NextDir = { 8, 9, 10, 11, 12, 13, 14, 15, 0, 1, 2, 3, 4, 5, 6, 7 };
    private static void Sprite_18_MiniMoldorm(int k)  // 869808
    {
        Moldorm_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (sprite_F[k] != 0)
            SpritePrep.SpritePrep_MiniMoldorm_bounce_ext(k);
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        sprite_subtype2[k]++;
        int j = sprite_D[k];
        sprite_x_vel[k] = (byte)kMoldorm_Xvel[j];
        sprite_y_vel[k] = (byte)kMoldorm_Yvel[j];
        Sprite.Sprite_MoveXY(k);
        if (Sprite.Sprite_CheckTileCollision(k) != 0) {
            if ((Misc.GetRandomNumber() & 1) != 0)
                sprite_head_dir[k] = (byte)-sprite_head_dir[k];
            sprite_D[k] = kMoldorm_NextDir[sprite_D[k]];
        }
        switch (sprite_ai_state[k]) {
        case 0:  // configure
            if (sprite_delay_main[k] == 0) {
                if (++sprite_G[k] == 6) {
                    sprite_G[k] = 0; sprite_ai_state[k] = 2;
                } else {
                    sprite_ai_state[k] = 1;
                }
                sprite_head_dir[k] = (byte)((Misc.GetRandomNumber() & 2) - 1);
                sprite_delay_main[k] = (byte)((Misc.GetRandomNumber() & 0x1f) + 0x20);
            }
            break;
        case 1:  // meander
            if (sprite_delay_main[k] == 0) {
                sprite_delay_main[k] = (byte)((Misc.GetRandomNumber() & 15) + 8);
                sprite_ai_state[k] = 0;
            } else if ((sprite_delay_main[k] & 3) == 0) {
                sprite_D[k] = (byte)((sprite_D[k] + sprite_head_dir[k]) & 0xf);
            }
            break;
        case 2:  // seek player
            if (((k ^ frame_counter) & 3) == 0) {
                Sprite.Sprite_ApplySpeedTowardsLink(k, 31);
                byte d = (byte)(Sprite.Sprite_ConvertVelocityToAngle(sprite_x_vel[k], sprite_y_vel[k]) - sprite_D[k]);
                if (d == 0) {
                    sprite_ai_state[k] = 0;
                    sprite_delay_main[k] = 48;
                } else {
                    sprite_D[k] = (byte)((sprite_D[k] + (sign8(d) ? -1 : 1)) & 0xf);
                }
            }
            break;
        }
    }
    private static readonly sbyte[] kMoblin_Xvel = { 16, -16, 0, 0 };
    private static readonly sbyte[] kMoblin_Yvel = { 0, 0, 16, -16 };
    private static readonly byte[] kMoblin_Delay = { 0x10, 0x20, 0x30, 0x40 };
    private static readonly byte[] kMoblin_Gfx2 = { 11, 10, 8, 9, 7, 5, 0, 2 };
    private static readonly byte[] kMoblin_Dirs = { 2, 3, 2, 3, 0, 1, 0, 1 };
    private static readonly byte[] kMoblin_Gfx = { 6, 4, 0, 2 };
    private static void Sprite_12_Moblin(int k)  // 8698e4
    {
        int j;
        Moblin_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        Sprite.Sprite_MoveXY(k);
        Sprite.Sprite_CheckTileCollision2(k);
        switch (sprite_ai_state[k]) {
        case 0:  // select dir
            if (sprite_delay_main[k] == 0) {
                sprite_delay_main[k] = kMoblin_Delay[Misc.GetRandomNumber() & 3];
                sprite_ai_state[k]++;
                sprite_D[k] = sprite_head_dir[k];
                j = sprite_head_dir[k];
                sprite_x_vel[k] = (byte)kMoblin_Xvel[j];
                sprite_y_vel[k] = (byte)kMoblin_Yvel[j];
            }
            break;
        case 1:  // walk
            sprite_graphics[k] = (byte)((sprite_subtype2[k] & 1) + kMoblin_Gfx[sprite_D[k]]);
            if (sprite_wallcoll[k] == 0) {
                if (sprite_delay_main[k] != 0) {
                    if (sign8(--sprite_E[k])) {
                        sprite_E[k] = 11;
                        sprite_subtype2[k]++;
                    }
                    return;
                }
                if (sprite_D[k] == Sprite.Sprite_DirectionToFaceLink(k)) {
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 32;
                    Sprite.Sprite_ZeroVelocity_XY(k);
                    sprite_z_vel[k] = 0;
                    return;
                }
                sprite_delay_main[k] = 0x10;
            } else {
                sprite_delay_main[k] = 0xc;
            }
            sprite_head_dir[k] = kMoblin_Dirs[sprite_D[k] << 1 | Misc.GetRandomNumber() & 1];
            sprite_ai_state[k] = 0;
            if (++sprite_C[k] == 4) {
                sprite_C[k] = 0;
                sprite_head_dir[k] = Sprite.Sprite_DirectionToFaceLink(k);
            }
            Sprite.Sprite_ZeroVelocity_XY(k);
            sprite_z_vel[k] = 0;
            break;
        case 2:  // throw spear
            j = sprite_D[k];
            if (sprite_delay_main[k] == 0)
                sprite_ai_state[k] = 0;
            if (sprite_delay_main[k] < 16) {
                if (sprite_delay_main[k] == 15) {
                    Moblin_MaterializeSpear(k);
                    sprite_delay_aux1[k] = 32;
                }
                j += 4;
            }
            sprite_graphics[k] = kMoblin_Gfx2[j];
            break;
        }
    }

    // C: sprite_main.c:8718
    private static readonly sbyte[] kMoblinSpear_X = { 11, -2, -3, 11 };
    private static readonly sbyte[] kMoblinSpear_Y = { -3, -3, 3, -11 };
    private static readonly sbyte[] kMoblinSpear_Xvel_C = { 32, -32, 0, 0 };
    private static sbyte[] kMoblinSpear_Xvel => VersionTables.SBytes("kMoblinSpear_Xvel", kMoblinSpear_Xvel_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly sbyte[] kMoblinSpear_Yvel_C = { 0, 0, 32, -32 };
    private static sbyte[] kMoblinSpear_Yvel => VersionTables.SBytes("kMoblinSpear_Yvel", kMoblinSpear_Yvel_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static void Moblin_MaterializeSpear(int k)  // 8699eb
    {
        int j = Sprite.Sprite_SpawnDynamically(k, 0x1b, out Sprite.SpriteSpawnInfo info), i;
        if (j >= 0) {
            sprite_A[j] = 3;
            sprite_D[j] = (byte)(i = sprite_D[k]);
            Sprite.Sprite_SetX(j, (ushort)(info.r0_x + kMoblinSpear_X[i]));
            Sprite.Sprite_SetY(j, (ushort)(info.r2_y + kMoblinSpear_Y[i]));
            sprite_x_vel[j] = (byte)kMoblinSpear_Xvel[i];
            sprite_y_vel[j] = (byte)kMoblinSpear_Yvel[i];
        }
    }
    // C: sprite_main.c:8807
    private static readonly byte[] kSnapDragon_Delay = { 0x20, 0x30, 0x40, 0x50 };
    private static readonly byte[] kSnapDragon_Gfx = { 4, 0, 6, 2 };
    private static readonly sbyte[] kSnapDragon_Xvel = { 8, -8, 8, -8, 16, -16, 16, -16 };
    private static readonly sbyte[] kSnapDragon_Yvel = { 8, 8, -8, -8, 16, 16, -16, -16 };
    private static void Sprite_0E_Snapdragon(int k)  // 869c24
    {
        int j;
        sprite_graphics[k] = (byte)(sprite_B[k] + kSnapDragon_Gfx[sprite_D[k]]);
        SnapDragon_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        sprite_B[k] = 0;
        switch (sprite_ai_state[k]) {
        case 0:  // resting
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k]++;
                sprite_delay_main[k] = kSnapDragon_Delay[(Misc.GetRandomNumber() & 12) >> 2];
                if (sign8(--sprite_A[k])) {
                    sprite_A[k] = 3;
                    sprite_delay_main[k] = 96;
                    sprite_C[k]++;
                    sprite_D[k] = (byte)(Sprite.Sprite_IsBelowLink(k).a * 2 + Sprite.Sprite_IsRightOfLink(k).a);
                } else {
                    sprite_D[k] = (byte)(Misc.GetRandomNumber() & 3);
                }
            } else if ((sprite_delay_main[k] & 0x18) != 0) {
                sprite_B[k]++;
            }
            break;
        case 1:  // attack
            sprite_B[k]++;
            Sprite.Sprite_MoveXY(k);
            if (Sprite.Sprite_CheckTileCollision(k) != 0)
                sprite_D[k] ^= 3;
            j = sprite_D[k] + (sprite_C[k] != 0 ? 4 : 0);
            sprite_x_vel[k] = (byte)kSnapDragon_Xvel[j];
            sprite_y_vel[k] = (byte)kSnapDragon_Yvel[j];
            Sprite.Sprite_MoveZ(k);
            sprite_z_vel[k] -= 4;
            if (sign8(sprite_z[k])) {
                sprite_z[k] = 0;
                if (sprite_delay_main[k] == 0) {
                    sprite_ai_state[k] = 0;
                    sprite_C[k] = 0;
                    sprite_delay_main[k] = 63;
                } else {
                    sprite_z_vel[k] = 20;
                }
            }
            break;
        }
    }

    // C: sprite_main.c:8862
    private static readonly DrawMultipleData[] kSnapDragon_Dmd = {
        new( 4, -8, 0x008f, 0),
        new(12, -8, 0x009f, 0),
        new(-4,  0, 0x008c, 2),
        new( 4,  0, 0x008d, 2),
        new( 4, -8, 0x002b, 0),
        new(12, -8, 0x003b, 0),
        new(-4,  0, 0x0028, 2),
        new( 4,  0, 0x0029, 2),
        new(-4, -8, 0x003c, 0),
        new( 4, -8, 0x003d, 0),
        new(-4,  0, 0x00aa, 2),
        new( 4,  0, 0x00ab, 2),
        new(-4, -8, 0x003e, 0),
        new( 4, -8, 0x003f, 0),
        new(-4,  0, 0x00ad, 2),
        new( 4,  0, 0x00ae, 2),
        new(-4, -8, 0x409f, 0),
        new( 4, -8, 0x408f, 0),
        new(-4,  0, 0x408d, 2),
        new( 4,  0, 0x408c, 2),
        new(-4, -8, 0x403b, 0),
        new( 4, -8, 0x402b, 0),
        new(-4,  0, 0x4029, 2),
        new( 4,  0, 0x4028, 2),
        new( 4, -8, 0x403d, 0),
        new(12, -8, 0x403c, 0),
        new(-4,  0, 0x40ab, 2),
        new( 4,  0, 0x40aa, 2),
        new( 4, -8, 0x403f, 0),
        new(12, -8, 0x403e, 0),
        new(-4,  0, 0x40ae, 2),
        new( 4,  0, 0x40ad, 2),
    };
    private static void SnapDragon_Draw(int k)  // 869e02
    {
        PrepOamCoordsRet info = new();
        Sprite.Sprite_DrawMultiple(k, kSnapDragon_Dmd, sprite_graphics[k] * 4, 4, ref info);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // C: sprite_main.c:8902
    private static void Sprite_22_Ropa(int k)  // 869e1f
    {
        Ropa_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        sprite_subtype2[k]++;
        sprite_graphics[k] = (byte)(sprite_subtype2[k] >> 3 & 3);
        switch (sprite_ai_state[k]) {
        case 0:  // stationary
            if (sprite_delay_main[k] == 0) {
                Sprite.Sprite_ApplySpeedTowardsLink(k, 16);
                sprite_z_vel[k] = (byte)((Misc.GetRandomNumber() & 15) + 20);
                sprite_ai_state[k]++;
            }
            break;
        case 1:  // pounce
            Sprite.Sprite_MoveXY(k);
            if (Sprite.Sprite_CheckTileCollision(k) != 0)
                Sprite.Sprite_ZeroVelocity_XY(k);
            Sprite.Sprite_MoveZ(k);
            sprite_z_vel[k] -= 2;
            if (sign8(sprite_z[k])) {
                sprite_z[k] = 0;
                sprite_delay_main[k] = 48;
                sprite_ai_state[k] = 0;
            }
            break;
        }
    }

    // C: sprite_main.c:8934
    private static readonly DrawMultipleData[] kRopa_Dmd = {
        new(0, -8, 0x0026, 0),
        new(8, -8, 0x0027, 0),
        new(0,  0, 0x0008, 2),
        new(0, -8, 0x0036, 0),
        new(8, -8, 0x0037, 0),
        new(0,  0, 0x000a, 2),
        new(0, -8, 0x4027, 0),
        new(8, -8, 0x4026, 0),
        new(0,  0, 0x4008, 2),
        new(0, -8, 0x4037, 0),
        new(8, -8, 0x4036, 0),
        new(0,  0, 0x4008, 2),
    };
    private static void Ropa_Draw(int k)  // 869ee5
    {
        PrepOamCoordsRet info = new();
        Sprite.Sprite_DrawMultiple(k, kRopa_Dmd, sprite_graphics[k] * 3, 3, ref info);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // C: sprite_main.c:8955
    private static readonly byte[] kHinox_RandomDirs = { 2, 3, 3, 2, 0, 1, 1, 0 };
    private static readonly byte[] kHinox_WalkGfx = { 6, 4, 0, 2 };
    private static readonly sbyte[] kHinox_BombX = { 8, -8, -13, 13 };
    private static readonly sbyte[] kHinox_BombY = { -11, -11, -16, -16 };
    private static readonly sbyte[] kHinox_BombXvel = { 24, -24, 0, 0 };
    private static readonly sbyte[] kHinox_BombYvel = { 0, 0, 24, -24 };
    private static readonly byte[] kHinox_Gfx = { 11, 10, 8, 9, 7, 5, 1, 3 };
    private static void Sprite_11_Hinox(int k)  // 869f05
    {
        Hinox_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (sprite_F[k] != 0) {
            Hinox_FaceLink(k);
            sprite_ai_state[k] = 2;
            sprite_delay_main[k] = 48;
        }
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        switch (sprite_ai_state[k]) {
        case 0:  // select dir
            if (sprite_delay_main[k] == 0) {
                if ((Misc.GetRandomNumber() & 3) == 0) {
                    sprite_ai_state[k] = 2;
                    sprite_delay_main[k] = 64;
                } else {
                    if (++sprite_C[k] == 4) {
                        sprite_C[k] = 0;
                        Hinox_FaceLink(k);
                    } else {
                        Hinox_SetDirection(k, kHinox_RandomDirs[sprite_D[k] * 2 + (Misc.GetRandomNumber() & 1)]);
                    }
                }
            }
            break;
        case 1:  // walk
            if (sprite_delay_main[k] != 0) {
                if (sign8(--sprite_A[k])) {
                    sprite_A[k] = 11;
                    sprite_subtype2[k]++;
                }
                Sprite.Sprite_MoveXY(k);
                if (Sprite.Sprite_CheckTileCollision(k) == 0) {
                    sprite_graphics[k] = (byte)(kHinox_WalkGfx[sprite_D[k]] + (sprite_subtype2[k] & 1));
                    return;
                }
            }
            sprite_delay_main[k] = 16;
            sprite_ai_state[k] = 0;
            break;
        case 2:  // throw bomb
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k] = 0;
                sprite_delay_main[k] = 2;
                return;
            }
            if (sprite_delay_main[k] == 32) {
                int j = Sprite.Sprite_SpawnDynamically(k, 0x4a, out Sprite.SpriteSpawnInfo info);
                if (j >= 0) {
                    Sprite.Sprite_TransmuteToBomb(j);
                    sprite_delay_aux1[j] = 64;
                    int i = sprite_D[k];
                    Sprite.Sprite_SetX(j, (ushort)(info.r0_x + kHinox_BombX[i]));
                    Sprite.Sprite_SetY(j, (ushort)(info.r2_y + kHinox_BombY[i]));
                    sprite_x_vel[j] = (byte)kHinox_BombXvel[i];
                    sprite_y_vel[j] = (byte)kHinox_BombYvel[i];
                    sprite_z_vel[j] = 40;
                }
            } else {
                sprite_graphics[k] = kHinox_Gfx[sprite_D[k] + (sprite_delay_main[k] < 32 ? 4 : 0)];
            }
            break;
        }
    }

    // C: sprite_main.c:9032
    private static void Hinox_ThrowBomb(int k)  // 869f4a
    {
    }

    // C: sprite_main.c:9036
    private static void Hinox_FaceLink(int k)  // 869fe1
    {
        Hinox_SetDirection(k, Sprite.Sprite_DirectionToFaceLink(k));
        sprite_x_vel[k] <<= 1;
        sprite_y_vel[k] <<= 1;
    }

    // C: sprite_main.c:9042
    private static readonly sbyte[] kHinox_Xvel = { 8, -8, 0, 0 };
    private static readonly sbyte[] kHinox_Yvel = { 0, 0, 8, -8 };
    private static void Hinox_SetDirection(int k, byte dir)  // 86a004
    {
        sprite_D[k] = dir;
        sprite_delay_main[k] = (byte)((Misc.GetRandomNumber() & 63) + 96);
        sprite_ai_state[k]++;
        sprite_x_vel[k] = (byte)kHinox_Xvel[dir];
        sprite_y_vel[k] = (byte)kHinox_Yvel[dir];
    }

    // C: sprite_main.c:9052
    private static readonly DrawMultipleData[] kHinox_Dmd = {
        new(  0, -13, 0x0600, 2),
        new( -8,  -5, 0x0624, 2),
        new(  8,  -5, 0x4624, 2),
        new(  0,   1, 0x0606, 2),
        new(  0, -13, 0x0600, 2),
        new( -8,  -5, 0x0624, 2),
        new(  8,  -5, 0x4624, 2),
        new(  0,   1, 0x4606, 2),
        new( -8,  -6, 0x0624, 2),
        new(  8,  -6, 0x4624, 2),
        new(  0,   0, 0x0606, 2),
        new(  0, -13, 0x0604, 2),
        new( -8,  -6, 0x0624, 2),
        new(  8,  -6, 0x4624, 2),
        new(  0,   0, 0x4606, 2),
        new(  0, -13, 0x0604, 2),
        new( -3, -13, 0x0602, 2),
        new(  0,  -8, 0x060c, 2),
        new(  0,   0, 0x061c, 2),
        new( -3, -12, 0x0602, 2),
        new(  0,  -8, 0x060e, 2),
        new(  0,   0, 0x061e, 2),
        new(  3, -13, 0x4602, 2),
        new(  0,  -8, 0x460c, 2),
        new(  0,   0, 0x461c, 2),
        new(  3, -12, 0x4602, 2),
        new(  0,  -8, 0x460e, 2),
        new(  0,   0, 0x461e, 2),
        new(-13, -16, 0x056e, 2),
        new(  0, -13, 0x0600, 2),
        new( -8,  -5, 0x0620, 2),
        new(  8,  -5, 0x4624, 2),
        new(  0,   1, 0x0606, 2),
        new( -8,  -5, 0x0624, 2),
        new(  8,  -5, 0x4620, 2),
        new(  0,   1, 0x0606, 2),
        new(  0, -13, 0x0604, 2),
        new( 13, -16, 0x056e, 2),
        new( -8, -11, 0x056e, 2),
        new( -3, -13, 0x0602, 2),
        new(  0,   0, 0x0622, 2),
        new(  0,  -8, 0x060c, 2),
        new(  8, -11, 0x056e, 2),
        new(  3, -13, 0x4602, 2),
        new(  0,   0, 0x4622, 2),
        new(  0,  -8, 0x460c, 2),
    };
    private static readonly byte[] kHinoxNum = { 4, 4, 4, 4, 3, 3, 3, 3, 5, 5, 4, 4 };
    private static readonly byte[] kHinoxOffs = { 0, 4, 8, 12, 16, 19, 22, 25, 28, 33, 38, 42 };
    private static void Hinox_Draw(int k)  // 86a1f9
    {
        PrepOamCoordsRet info = new();
        int j = sprite_graphics[k];
        Sprite.Sprite_DrawMultiple(k, kHinox_Dmd, kHinoxOffs[j], kHinoxNum[j], ref info);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // C: sprite_main.c:9109
    private static readonly sbyte[] kBari_Xvel2 = { 0, 8, 11, 14, 16, 14, 11, 8, 0, -8, -11, -14, -16, -14, -11, -8 };
    private static readonly sbyte[] kBari_Yvel2 = { -16, -14, -11, -8, 0, 8, 11, 14, 16, 14, 11, 8, 0, -9, -11, -14 };
    private static readonly byte[] kBari_Gfx = { 0, 3 };
    private static readonly sbyte[] kBari_Xvel = { 8, -8 };
    private static void Sprite_23_RedBari(int k)  // 86a23d
    {
        int j;

        if (sign8(sprite_C[k])) {
            if (sprite_head_dir[k] != 16) {
                sprite_head_dir[k]++;
            } else {
                sprite_x_vel[k] = 255;
                sprite_subtype[k] = 255;
                Sprite.Sprite_CheckTileCollision2(k);
                sprite_subtype[k] = 0;
                if (sprite_tiletype == 0) {
                    sprite_C[k] = 0;
                    sprite_ignore_projectile[k] = 0;
                    goto set_electrocute_delay;
                }
                sprite_ignore_projectile[k] = sprite_tiletype;
            }
            return;
        }
        if (sprite_C[k] != 0) {
            Sprite.SpriteDraw_SingleSmall(k);
        } else if (sprite_graphics[k] >= 2) {
            Sprite.SpriteDraw_SingleLarge(k);
        } else {
            RedBari_Draw(k);
        }

        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        if (sprite_delay_aux2[k] != 0)
            goto recoil_from_split;

        if (sprite_ai_state[k] == 2) {
            sprite_ignore_projectile[k] = sprite_ai_state[k];
            sprite_x_vel[k] = (byte)kBari_Xvel[frame_counter >> 1 & 1];
            Sprite.Sprite_MoveX(k);
            if (sprite_delay_main[k] == 0) {
                RedBari_Split(k);
                sprite_state[k] = 0;
            }
            return;
        }

        Sprite.Sprite_CheckDamageToAndFromLink(k);
        if (((k ^ frame_counter) & 15) == 0) {
            sprite_A[k] += (byte)((sprite_B[k] & 1) != 0 ? -1 : 1);
            if ((Misc.GetRandomNumber() & 3) == 0)
                sprite_B[k]++;
        }
        j = sprite_A[k] & 15;
        sprite_x_vel[k] = (byte)kBari_Xvel2[j];
        sprite_y_vel[k] = (byte)kBari_Yvel2[j];

        if ((((k ^ frame_counter) & 3) | sprite_delay_main[k]) == 0)
            goto recoil_from_split;
        goto after_move;
    recoil_from_split:
        if (sprite_wallcoll[k] == 0)
            Sprite.Sprite_MoveXY(k);
        Sprite.Sprite_CheckTileCollision2(k);
    after_move:
        j = sprite_C[k];
        sprite_graphics[k] = (byte)((frame_counter >> 3 & 1) + kBari_Gfx[j]);
        if (sprite_ai_state[k] != 0) {
            if (sprite_delay_main[k] != 0) {
                sprite_graphics[k] = (byte)((frame_counter >> 1 & 2) + kBari_Gfx[j]);
                return;
            }
            sprite_ai_state[k] = 0;
        } else if (sprite_delay_aux1[k] != 0) {
            return;
        } else if ((Misc.GetRandomNumber() & 1) == 0) {
            sprite_delay_main[k] = 128;
            sprite_ai_state[k]++;
            return;
        }
    set_electrocute_delay:
        sprite_delay_aux1[k] = (byte)((Misc.GetRandomNumber() & 63) + 128);
    }

    // C: sprite_main.c:9194
    private static readonly sbyte[] kRedBari_SplitX = { 0, 8 };
    private static readonly sbyte[] kRedBari_SplitXvel = { -32, 32 };
    private static void RedBari_Split(int k)  // 86a34e
    {
        tmp_counter = 1;
        do {
            int j = Sprite.Sprite_SpawnDynamically(k, 0x23, out Sprite.SpriteSpawnInfo info);
            if (j >= 0) {
                Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
                sprite_flags3[j] = 0x33;
                sprite_oam_flags[j] = 3;
                sprite_flags4[j] = 1;
                sprite_C[j] = 1;
                Sprite.Sprite_SetX(j, (ushort)(info.r0_x + kRedBari_SplitX[tmp_counter]));
                sprite_x_vel[j] = (byte)kRedBari_SplitXvel[tmp_counter];
                sprite_delay_aux2[j] = 8;
                sprite_delay_aux1[j] = 64;
            }
        } while (!sign8(--tmp_counter));
    }

    // C: sprite_main.c:9217
    private static readonly DrawMultipleData[] kRedBari_Dmd = {
        new(0, 0, 0x0022, 0),
        new(8, 0, 0x4022, 0),
        new(0, 8, 0x0032, 0),
        new(8, 8, 0x4032, 0),
        new(0, 0, 0x0023, 0),
        new(8, 0, 0x4023, 0),
        new(0, 8, 0x0033, 0),
        new(8, 8, 0x4033, 0),
    };
    private static void RedBari_Draw(int k)  // 86a3dc
    {
        PrepOamCoordsRet info = new();
        Sprite.Sprite_DrawMultiple(k, kRedBari_Dmd, sprite_graphics[k] * 4, 4, ref info);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // C: sprite_main.c:9233
    private static readonly byte[] kHelmasaur_Gfx = { 3, 4, 3, 4, 2, 2, 5, 5 };
    private static readonly byte[] kHelmasaur_OamFlags = { 0x40, 0x40, 0, 0, 0, 0x40, 0x40, 0 };
    private static void Sprite_13_MiniHelmasaur(int k)  // 86a409
    {
        int j = sprite_subtype2[k] >> 2 & 1 | sprite_D[k] << 1;
        sprite_graphics[k] = kHelmasaur_Gfx[j];
        sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & ~0x40 | kHelmasaur_OamFlags[j]);
        if (((k ^ frame_counter) & 15) == 0) {
            byte x = sprite_x_vel[k];
            if (sign8(x)) x = (byte)-x;
            byte y = sprite_y_vel[k];
            if (sign8(y)) y = (byte)-y;
            sprite_D[k] = (byte)((x >= y) ? (sprite_x_vel[k] >> 7) : (sprite_y_vel[k] >> 7) + 2);
        }
        Sprite.SpriteDraw_SingleLarge(k);
        HelmasaurHardHatBeetleCommon(k);
    }

    // C: sprite_main.c:9250
    private static void Sprite_26_HardhatBeetle(int k)  // 86a460
    {
        sprite_graphics[k] = (byte)(sprite_subtype2[k] >> 2 & 1);
        HardHatBeetle_Draw(k);
        HelmasaurHardHatBeetleCommon(k);
    }

    // C: sprite_main.c:9256
    private static void HelmasaurHardHatBeetleCommon(int k)  // 86a46d
    {
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        sprite_subtype2[k]++;
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        if ((sprite_wallcoll[k] & 15) != 0) {
            if ((sprite_wallcoll[k] & 3) != 0)
                sprite_x_vel[k] = 0;
            sprite_y_vel[k] = 0;
        } else {
            Sprite.Sprite_MoveXY(k);
        }
        Sprite.Sprite_CheckTileCollision(k);
        if (((k ^ frame_counter) & 31) == 0) {
            var pt = Sprite.Sprite_ProjectSpeedTowardsLink(k, sprite_A[k]);
            sprite_B[k] = (byte)pt.y;
            sprite_C[k] = (byte)pt.x;
        }
        if (((k ^ frame_counter) & sprite_ai_state[k]) != 0)
            return;
        sprite_y_vel[k] += (byte)(sign8((byte)(sprite_y_vel[k] - sprite_B[k])) ? 1 : -1);
        sprite_x_vel[k] += (byte)(sign8((byte)(sprite_x_vel[k] - sprite_C[k])) ? 1 : -1);
    }

    // C: sprite_main.c:9282
    private static readonly DrawMultipleData[] kHardHatBeetle_Dmd = {
        new(0, -4, 0x0140, 2),
        new(0,  2, 0x0142, 2),
        new(0, -5, 0x0140, 2),
        new(0,  2, 0x0144, 2),
    };
    private static void HardHatBeetle_Draw(int k)  // 86a4f2
    {
        PrepOamCoordsRet info = new();
        Sprite.Sprite_DrawMultiple(k, kHardHatBeetle_Dmd, sprite_graphics[k] * 2, 2, ref info);
        if ((sprite_flags3[k] & 0x10) != 0)
            Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // C: sprite_main.c:9295
    private static void Sprite_15_Antifairy(int k)  // 86a50c
    {
        SpriteDraw_Antfairy(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (Sprite.Sprite_CheckDamageToLink(k) && sprite_delay_main[k] == 0) {
            sprite_delay_main[k] = 16;
            if (ExtStats.On) { if (ExtStats.DrainMagic(8)) sound_effect_2 = 0x1d; goto after_drain; }   // port: Link's counters past the game's limits (mods)
            int t = link_magic_power - 8;
            if (t < 0)
                t = 0;
            else
                sound_effect_2 = 0x1d;
            link_magic_power = (byte)t;
        }
    after_drain:
        Sprite.Sprite_MoveXY(k);
        Sprite.Sprite_BounceFromTileCollision(k);
    }

    // C: sprite_main.c:9470
    private static void Sprite_17_Hoarder(int k)  // 86a86c
    {
        if (sprite_ai_state[k] != 0)
            Sprite_Hoarder_Frantic(k);
        else
            Sprite_Hoarder_Covered(k);
    }

    // C: sprite_main.c:9477
    private static readonly byte[] kRupeeCoveredGrab_Gfx = { 3, 4, 5, 4 };
    private static readonly sbyte[] kRupeeCoveredGrab_Xvel = { -12, 12, 0, 0 };
    private static readonly sbyte[] kRupeeCoveredGrab_Yvel = { 0, 0, -12, 12 };
    private static void Sprite_Hoarder_Covered(int k)  // 86a874
    {
        CoveredRupeeCrab_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        sprite_graphics[k] = 0;
        PointU8 pt;
        byte dir = Sprite.Sprite_DirectionToFaceLink(k, out pt);
        if (sprite_delay_main[k] != 0 || ((byte)(pt.y + 0x30) < 0x60 && (byte)(pt.x + 0x20) < 0x40)) {
            if (sprite_delay_main[k] == 0)
                sprite_delay_main[k] = 32;
            // lbl:
            sprite_x_vel[k] = (byte)kRupeeCoveredGrab_Xvel[dir];
            sprite_y_vel[k] = (byte)kRupeeCoveredGrab_Yvel[dir];
            if (sprite_wallcoll[k] == 0)
                Sprite.Sprite_MoveXY(k);
            Sprite.Sprite_CheckTileCollision2(k);
            Sprite.Sprite_CheckDamageFromLink(k);
            sprite_graphics[k] = kRupeeCoveredGrab_Gfx[++sprite_subtype2[k] >> 1 & 3];
        }
        if (sprite_type[k] != 0x3e || link_item_gloves >= 1)
            Sprite.Sprite_CheckIfLifted_permissive(k);  // note, dont ret
        if (sprite_state[k] != 9) {
            sprite_C[k] = (byte)((sprite_type[k] == 0x17) ? 2 : 1);
            sprite_type[k] = 0xec;
            sprite_oam_flags[k] &= unchecked((byte)~1);
            sprite_graphics[k] = 0;
            int j = Sprite.Sprite_SpawnDynamically(k, 0x3e, out Sprite.SpriteSpawnInfo info);
            if (j >= 0) {
                Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
                sprite_flags2[j] &= unchecked((byte)~0x80);
                sprite_delay_aux2[j] = 128;
                sprite_oam_flags[j] = 9;
                sprite_ai_state[j] = 9;
            }
        }
    }

    // C: sprite_main.c:9518
    private static readonly byte[] kRupeeCrab_Gfx = { 0, 1, 0, 1 };
    private static readonly byte[] kRupeeCrab_OamFlags = { 0, 0, 0x40, 0 };
    private static readonly sbyte[] kRupeeCrab_Xvel = { -16, 16, -16, 16 };
    private static readonly sbyte[] kRupeeCrab_Yvel = { -16, -16, 16, 16 };
    private static void Sprite_Hoarder_Frantic(int k)  // 86a91d
    {
        Sprite.SpriteDraw_SingleLarge(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        Sprite.Sprite_CheckDamageFromLink(k);
        if (sprite_delay_aux2[k] == 0)
            Sprite.Sprite_CheckDamageToLink(k);
        int j = ++sprite_subtype2[k] >> 1 & 3;
        sprite_graphics[k] = kRupeeCrab_Gfx[j];
        sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & ~0x40 | kRupeeCrab_OamFlags[j]);
        if (sprite_wallcoll[k] != 0) {
            sprite_delay_aux4[k] = 16;
            j = Misc.GetRandomNumber() & 3;
            sprite_x_vel[k] = (byte)kRupeeCrab_Xvel[j];
            sprite_y_vel[k] = (byte)kRupeeCrab_Yvel[j];
        } else {
            Sprite.Sprite_MoveXY(k);
        }
        Sprite.Sprite_CheckTileCollision2(k);
        if (sprite_delay_aux4[k] == 0 && ((k ^ frame_counter) & 31) == 0) {
            var pt = Sprite.Sprite_ProjectSpeedTowardsLink(k, 16);
            sprite_y_vel[k] = (byte)-pt.y;
            sprite_x_vel[k] = (byte)-pt.x;
        }
        if ((frame_counter & 1) != 0)
            return;

        int end;
        byte type;
        if (++sprite_G[k] == 192) {
            sprite_delay_main[k] = 15;
            sprite_state[k] = 6;
            sprite_flags2[k] += 4;
            end = 1;
            type = GameHost.PrizeOr(0xd9, GameHost.Items.CrabLastPrize);   // port: Game.ItemFunctions
        } else {
            if ((sprite_G[k] & 15) != 0)
                return;
            end = 0;
            type = sprite_head_dir[k] == 6 ? GameHost.Items.Prize(0xdb) : GameHost.PrizeOr(0xd9, GameHost.Items.CrabPrize);   // port: Game.ItemFunctions
        }
        j = Sprite.Sprite_SpawnDynamicallyEx(k, type, out Sprite.SpriteSpawnInfo info, end);
        if (j >= 0) {
            sprite_head_dir[k]++;
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
            Sprite.Sprite_SetX(j, (ushort)(info.r0_x + 8));
            sprite_z_vel[j] = 32;
            sprite_delay_aux4[j] = 16;
            var pt = Sprite.Sprite_ProjectSpeedTowardsLink(j, 16);
            sprite_y_vel[j] = (byte)~pt.y;
            sprite_x_vel[j] = (byte)~pt.x;
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x30);
        }
    }

    // C: sprite_main.c:9581
    private static readonly sbyte[] kCoveredRupeeCrab_DrawY = { 0, 0, 0, -3, 0, -5, 0, -6, 0, -6, 0, -6 };
    private static readonly byte[] kCoveredRupeeCrab_DrawChar = { 0x44, 0x44, 0xe8, 0x44, 0xe8, 0x44, 0xe6, 0x44, 0xe8, 0x44, 0xe6, 0x44 };
    private static readonly byte[] kCoveredRupeeCrab_DrawFlags = { 0, 0xc, 3, 0xc, 3, 0xc, 3, 0xc, 3, 0xc, 0x43, 0xc };
    private static void CoveredRupeeCrab_Draw(int k)  // 86aa48
    {
        PrepOamCoordsRet info = new();
        if (Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        if (byte_7E0FC6 >= 3)
            return;
        int oam = Oam.GetOamCurPtr();
        byte r7 = (byte)((sprite_type[k] == 0x17) ? 2 : 0);
        byte r6 = (byte)(sprite_graphics[k] * 2);
        for (int i = 1; i >= 0; i--, oam += 4) {
            int j = i + r6;
            byte ch = kCoveredRupeeCrab_DrawChar[j];
            Oam.SetOamHelper0(oam, info.x, (ushort)(info.y + kCoveredRupeeCrab_DrawY[j]),
                          (byte)(ch + (ch == 0x44 ? r7 : 0)),
                          (byte)((info.flags & ~1) | kCoveredRupeeCrab_DrawFlags[j]), 2);
        }
    }

    public static void Sprite_71_Leever(int k)
    {
        if (sprite_ai_state[k] != 0)
            Leever_Draw(k);
        else
        {
            PrepOamCoordsRet info = default;
            Sprite.Sprite_PrepOamCoord(k, ref info);
        }
        if (sprite_pause[k] != 0)
            sprite_state[k] = 8;
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (Sprite.Sprite_ReturnIfRecoiling(k)) return;
        switch (sprite_ai_state[k])
        {
            case 0: // under sand
                sprite_ignore_projectile[k] = sprite_delay_main[k];
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 1;
                    sprite_delay_main[k] = 127;
                }
                else
                {
                    Sprite.Sprite_ApplySpeedTowardsLink(k, 16);
                    Sprite.Sprite_MoveXY(k);
                    Sprite.Sprite_CheckTileCollision2(k);
                }
                break;
            case 1: // emerge
                sprite_ignore_projectile[k] = sprite_delay_main[k];
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = (byte)((GetRandomNumber() & 63) + 160);
                    Sprite.Sprite_ZeroVelocity_XY(k);
                }
                else
                {
                    sprite_graphics[k] = kLeever_EmergeGfx[sprite_delay_main[k] >> 3];
                }
                break;
            case 2: // attack
                Sprite.Sprite_CheckDamageToAndFromLink(k);
                if (sprite_delay_main[k] == 0)
                {
                    goto stop_attack;
                }
                else
                {
                    if ((sprite_subtype2[k] & 7) == 0)
                        Sprite.Sprite_ApplySpeedTowardsLink(k, kLeever_AttackSpd[sprite_A[k]]);
                    Sprite.Sprite_MoveXY(k);
                    if (Sprite.Sprite_CheckTileCollision(k) != 0)
                        goto stop_attack;
                    sprite_graphics[k] = kLeever_AttackGfx[++sprite_subtype2[k] >> 2 & 3];
                }
                break;
            stop_attack:
                sprite_ai_state[k]++;
                sprite_delay_main[k] = 127;
                break;
            case 3: // submerge
                sprite_ignore_projectile[k] = sprite_delay_main[k];
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 0;
                    sprite_delay_main[k] = (byte)((GetRandomNumber() & 31) + 64);
                }
                else
                {
                    sprite_graphics[k] = kLeever_EmergeGfx[sprite_delay_main[k] >> 3 ^ 15];
                }
                break;
        }
    }

    // -----------------------------------------------------------------------
    // Leever_Draw (line 11696)
    // -----------------------------------------------------------------------
    private static readonly byte[] kLeever_Draw_Num = { 1, 1, 1, 3, 3, 3, 3, 3, 3, 1, 1, 1, 1, 1 };
    private static readonly sbyte[] kLeever_Draw_X = {
        2, 6, 6, 6, 0, 8, 8, 8, 0, 8, 8, 8, 0, 8, 0, 8,
        0, 8, 0, 8, 0, 0, 0, 8, 0, 0, 0, 8, 0, 0, 0, 8,
        0, 0, 0, 8, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0,
    };
    private static readonly sbyte[] kLeever_Draw_Y = {
        8,  8,  8, 8, 8,  8,  8, 8, 8,  8,  8, 8, 5,  5,  8, 8,
        5,  5,  8, 8, 2,  2,  8, 8, 1,  1,  8, 8, 0,  0,  8, 8,
        -1, -1,  8, 8, 8, -2, -2, 0, 8, -2, -2, 0, 8, -2, -2, 0,
        8, -2, -2, 0, 8, -2, -2, 0,
    };
    private static readonly byte[] kLeever_Draw_Char = {
        0x28, 0x28, 0x28, 0x28, 0x28, 0x28, 0x28, 0x28, 0x38, 0x38, 0x38, 0x38,    8, 9, 0x28, 0x28,
        8,    9, 0xd9, 0xd9,    8,    8, 0xd8, 0xd8,    8,    8, 0xda, 0xda,    6, 6, 0xd9, 0xd9,
        0x26, 0x26, 0xd8, 0xd8, 0x6c,    6,    6,    0, 0x6c, 0x26, 0x26,    0, 0x6c, 6,    6,    0,
        0x6c, 0x26, 0x26,    0, 0x6c,    8,    8,    0,
    };
    private static readonly byte[] kLeever_Draw_FlagsArr = {
        1, 0x41, 0x41, 0x41, 1, 0x41, 0x41, 0x41, 1, 0x41, 0x41, 0x41, 1, 1, 1, 0x41,
        1,    1,    0, 0x40, 1,    1,    0, 0x40, 1,    1,    0, 0x40, 1, 1, 0, 0x40,
        0,    1,    0, 0x40, 6, 0x41, 0x41,    0, 6, 0x41, 0x41,    0, 6, 1, 1,    0,
        6,    1,    1,    0, 6,    1,    1,    0,
    };
    private static readonly byte[] kLeever_Draw_Big = {
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 2, 2, 0, 0, 2, 2, 0, 0, 2, 2, 0, 0,
        2, 2, 0, 0, 2, 2, 2, 0, 2, 2, 2, 0, 2, 2, 2, 0,
        2, 2, 2, 0, 2, 2, 2, 0,
    };

    public static void Leever_Draw(int k)  // 86ce45
    {
        PrepOamCoordsRet info = default;
        if (Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int d = sprite_graphics[k];
        for (int i = kLeever_Draw_Num[d]; i >= 0; i--, oam += 4)
        {
            int j = d * 4 + i;
            byte charnum = kLeever_Draw_Char[j];
            byte f = info.flags;
            if (charnum >= 0x60 || charnum == 0x28 || charnum == 0x38)
                f &= 0xf0;
            Oam.SetOamHelper0(oam, (ushort)(info.x + kLeever_Draw_X[j]), (ushort)(info.y + kLeever_Draw_Y[j]),
                              charnum, (byte)(kLeever_Draw_FlagsArr[j] | f), kLeever_Draw_Big[j]);
        }
    }

    public static void Sprite_08_Octorok(int k)
    {
        int j = sprite_D[k];
        if (sprite_delay_aux1[k] != 0)
            sprite_D[k] = kOctorock_Dir[j];
        sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & ~0x40 | kOctorock_OamFlags[j] | (sprite_graphics[k] == 7 ? 0x40 : 0));
        Octorock_Draw(k);
        sprite_D[k] = (byte)j;

        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (Sprite.Sprite_ReturnIfRecoiling(k)) return;
        Sprite.Sprite_MoveXY(k);
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        if ((sprite_ai_state[k] & 1) == 0)
        {
            sprite_graphics[k] = (byte)(++sprite_subtype2[k] >> 3 & 3 | (sprite_D[k] & 2) << 1);
            if (sprite_delay_main[k] == 0)
            {
                sprite_ai_state[k]++;
                sprite_delay_main[k] = (byte)(sprite_type[k] == 8 ? 60 : 160);
            }
            else
            {
                j = sprite_D[k];
                sprite_x_vel[k] = (byte)kOctorock_Xvel[j];
                sprite_y_vel[k] = (byte)kOctorock_Yvel[j];
                if (Sprite.Sprite_CheckTileCollision(k) != 0)
                    sprite_D[k] ^= 1;
            }
        }
        else
        {
            Sprite.Sprite_ZeroVelocity_XY(k);
            if (sprite_delay_main[k] == 0)
            {
                sprite_ai_state[k]++;
                sprite_delay_main[k] = (byte)((GetRandomNumber() & 0x3f) + 48);
                sprite_D[k] = (byte)(sprite_delay_main[k] & 3);
            }
            else
            {
                switch (sprite_type[k])
                {
                    case 8: // normal
                        j = sprite_delay_main[k];
                        if (j == 28) Octorok_FireLoogie(k);
                        sprite_C[k] = kOctorock_Tab0[j >> 3];
                        break;
                    case 10: // four shooter
                        j = sprite_delay_main[k];
                        if (j < 128)
                        {
                            if ((j & 15) == 0) sprite_D[k] = kOctorock_NextDir[sprite_D[k]];
                            if ((j & 15) == 8) Octorok_FireLoogie(k);
                        }
                        sprite_C[k] = kOctorock_Tab1[j >> 4];
                        break;
                }
            }
        }
    }

    // -----------------------------------------------------------------------
    // Octorok_FireLoogie (line 11976)
    // -----------------------------------------------------------------------
    private static readonly sbyte[] kOctorock_Spit_X = { 12, -12, 0, 0 };
    private static readonly sbyte[] kOctorock_Spit_Y = { 4, 4, 12, -12 };
    private static readonly sbyte[] kOctorock_Spit_Xvel = { 44, -44, 0, 0 };
    private static readonly sbyte[] kOctorock_Spit_Yvel = { 0, 0, 44, -44 };

    public static void Octorok_FireLoogie(int k)
    {
        Misc.SpriteSfx_QueueSfx2WithPan(k, 0x7);
        int j = Sprite.Sprite_SpawnDynamically(k, 0xc, out SpriteSpawnInfo info);
        if (j >= 0)
        {
            int i = sprite_D[k];
            Sprite.Sprite_SetX(j, info.r0_x + kOctorock_Spit_X[i]);
            Sprite.Sprite_SetY(j, info.r2_y + kOctorock_Spit_Y[i]);
            sprite_x_vel[j] = (byte)kOctorock_Spit_Xvel[i];
            sprite_y_vel[j] = (byte)kOctorock_Spit_Yvel[i];
        }
    }

    // -----------------------------------------------------------------------
    // Octorock_Draw (line 11993)
    // -----------------------------------------------------------------------
    private static readonly sbyte[] kOctorock_Draw_X = { 8, 0, 4, 8, 0, 4, 9, -1, 4 };
    private static readonly sbyte[] kOctorock_Draw_Y = { 6, 6, 9, 6, 6, 9, 6, 6, 9 };
    private static readonly byte[] kOctorock_Draw_Char = { 0xbb, 0xbb, 0xba, 0xab, 0xab, 0xaa, 0xa9, 0xa9, 0xb9 };
    private static readonly byte[] kOctorock_Draw_FlagsArr = { 0x65, 0x25, 0x25, 0x65, 0x25, 0x25, 0x65, 0x25, 0x25 };

    public static void Octorock_Draw(int k)  // 86d54a
    {
        PrepOamCoordsRet info = default;
        if (Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        if (sprite_D[k] != 3)
        {
            int oam = Oam.GetOamCurPtr();
            int j = sprite_C[k] * 3 + sprite_D[k];
            Oam.SetOamHelper0(oam, (ushort)(info.x + kOctorock_Draw_X[j]), (ushort)(info.y + kOctorock_Draw_Y[j]),
                              kOctorock_Draw_Char[j], (byte)(kOctorock_Draw_FlagsArr[j] | info.flags), 0);
        }
        oam_cur_ptr += 4;
        oam_ext_cur_ptr++;
        sprite_flags2[k]--;
        Sprite.Sprite_PrepAndDrawSingleLargeNoPrep(k, ref info);
        sprite_flags2[k]++;
    }

    // -----------------------------------------------------------------------
    // Sprite_0C_OctorokStone (line 12014)
    // -----------------------------------------------------------------------
    public static void Sprite_0C_OctorokStone(int k)
    {
        if (sprite_state[k] == 6)
        {
            SpriteDraw_OctorokStoneCrumbling(k);
            if (Sprite.Sprite_ReturnIfPaused(k)) return;
            if (sprite_delay_main[k] == 30)
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x1f);
        }
        else
        {
            Sprite.SpriteDraw_SingleLarge(k);
            if (Sprite.Sprite_ReturnIfInactive(k)) return;
            Sprite.Sprite_CheckDamageToLink(k);
            Sprite.Sprite_MoveXY(k);
            if (((k ^ frame_counter) & 3) == 0 && Sprite.Sprite_CheckTileCollision(k) != 0)
                Sprite.Sprite_Func3(k);
        }
    }

    // -----------------------------------------------------------------------
    // SpriteDraw_OctorokStoneCrumbling (line 12032)
    // -----------------------------------------------------------------------
    private static readonly sbyte[] kOctostone_Draw_X = { 0, 8, 0, 8, -8, 16, -8, 16, -12, 20, -12, 20, -14, 22, -14, 22 };
    private static readonly sbyte[] kOctostone_Draw_Y = { 0, 0, 8, 8, -8, -8, 16, 16, -12, -12, 20, 20, -14, -14, 22, 22 };
    private static readonly byte[] kOctostone_Draw_Flags = { 0, 0x40, 0x80, 0xc0, 0, 0x40, 0x80, 0xc0, 0, 0x40, 0x80, 0xc0, 0, 0x40, 0x80, 0xc0 };

    public static void SpriteDraw_OctorokStoneCrumbling(int k)  // 86d643
    {
        PrepOamCoordsRet info = default;
        if (Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int g = ((sprite_delay_main[k] >> 1 & 0xc) ^ 0xc);
        for (int i = 3; i >= 0; i--, oam += 4)
        {
            int j = g + i;
            Oam.SetOamHelper0(oam, (ushort)(info.x + kOctostone_Draw_X[j]), (ushort)(info.y + kOctostone_Draw_Y[j]),
                              0xbc, (byte)(kOctostone_Draw_Flags[j] | 0x2d), 0);
        }

    }

    // -----------------------------------------------------------------------
    // Sprite_0F_Octoballoon (line 12050)
    // -----------------------------------------------------------------------
    private static readonly byte[] kSprite_Octoballoon_Z = { 16, 17, 18, 19, 20, 19, 18, 17 };

    public static void Sprite_0F_Octoballoon(int k)
    {
        sprite_z[k] = kSprite_Octoballoon_Z[sprite_subtype2[k] >> 3 & 7];
        Octoballoon_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (sprite_delay_main[k] == 0)
        {
            sprite_delay_main[k] = 3;
            if (!Octoballoon_Find())
            {
                sprite_state[k] = 6;
                sprite_hit_timer[k] = 0;
                sprite_delay_main[k] = 15;
                return;
            }
        }
        if (Sprite.Sprite_ReturnIfRecoiling(k)) return;
        sprite_subtype2[k]++;
        if (((k ^ frame_counter) & 15) == 0)
        {
            ProjectSpeedRet pt = Sprite.Sprite_ProjectSpeedTowardsLink(k, 4);
            if ((byte)(sprite_x_vel[k] - pt.x) != 0)
                sprite_x_vel[k] = (byte)(sprite_x_vel[k] + (sign8((byte)(sprite_x_vel[k] - pt.x)) ? 1 : -1));
            if ((byte)(sprite_y_vel[k] - pt.y) != 0)
                sprite_y_vel[k] = (byte)(sprite_y_vel[k] + (sign8((byte)(sprite_y_vel[k] - pt.y)) ? 1 : -1));
        }
        Sprite.Sprite_MoveXY(k);
        if (Sprite.Sprite_CheckDamageToLink(k))
            Octoballoon_RecoilLink(k);
        Sprite.Sprite_CheckDamageFromLink(k);
        Sprite.Sprite_CheckTileCollision2(k);
        Sprite.Sprite_BounceOffWall(k);
    }

    public static bool Octoballoon_Find()
    {
        for (int i = ExtSpriteSlots.Last; i >= 0; i--)   // port: the game's sprites of the extra slots too (15 with none), not a mod's own
        {
            if (sprite_state[i] != 0 && sprite_type[i] == 0x10 && !ExtSpriteSlots.IsMods(i))
                return true;
        }
        return false;
    }
    // -----------------------------------------------------------------------
    // Octoballoon_Draw (line 12091)
    // -----------------------------------------------------------------------
    private static readonly sbyte[] kOctoballoon_Draw_X = { -4, 4, -4, 4, -8, 8, -8, 8, -4, 4, -4, 4 };
    private static readonly sbyte[] kOctoballoon_Draw_Y = { -4, -4, 4, 4, -8, -8, 8, 8, -4, -4, 4, 4 };
    private static readonly byte[] kOctoballoon_Draw_Char = { 0x8c, 0x8c, 0x9c, 0x9c, 0x86, 0x86, 0x86, 0x86, 0x86, 0x86, 0x86, 0x86 };
    private static readonly byte[] kOctoballoon_Draw_FlagsArr = { 0, 0x40, 0, 0x40, 0, 0x40, 0x80, 0xc0, 0, 0x40, 0x80, 0xc0 };
    private static readonly sbyte[] kOctoballoon_Spawn_Xv = { 16, 11, -11, -16, -11, 11 };
    private static readonly sbyte[] kOctoballoon_Spawn_Yv = { 0, 11, 11, 0, -11, -11 };

    public static void Octoballoon_Draw(int k)  // 86d784
    {
        int d = 0;
        if (sprite_state[k] == 6)
        {
            if (sprite_delay_main[k] == 6 && submodule_index == 0)
                Octoballoon_FormBabby(k);
            d = (sprite_delay_main[k] >> 1 & 4) + 4;
        }
        PrepOamCoordsRet info = default;
        if (Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        for (int i = 3; i >= 0; i--, oam += 4)
        {
            int j = d + i;
            Oam.SetOamHelper0(oam, (ushort)(info.x + kOctoballoon_Draw_X[j]), (ushort)(info.y + kOctoballoon_Draw_Y[j]),
                              kOctoballoon_Draw_Char[j], (byte)(kOctoballoon_Draw_FlagsArr[j] | info.flags), 2);
        }
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    public static void Octoballoon_FormBabby(int k)
    {
        Misc.SpriteSfx_QueueSfx2WithPan(k, 0xc);
        for (int i = 5; i >= 0; i--)
        {
            int j = Sprite.Sprite_SpawnDynamically(k, 0x10, out SpriteSpawnInfo info);
            if (j >= 0)
            {
                Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
                sprite_x_vel[j] = (byte)kOctoballoon_Spawn_Xv[i];
                sprite_y_vel[j] = (byte)kOctoballoon_Spawn_Yv[i];
                sprite_z_vel[j] = 48;
                sprite_subtype2[j] = 255;
            }
        }
    }
    public static void Octoballoon_RecoilLink(int k)
    {
        if (link_incapacitated_timer == 0)
        {
            link_incapacitated_timer = 4;
            Sprite.Sprite_ApplyRecoilToLink(k, 16);
            Sprite.Sprite_InvertSpeed_XY(k);
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_10_OctoballoonBaby (line 12132)
    // -----------------------------------------------------------------------
    public static void Sprite_10_OctoballoonBaby(int k)
    {
        if (sprite_subtype2[k] == 0) sprite_state[k] = 0;
        if (sprite_subtype2[k] >= 64 || (sprite_subtype2[k] & 1) == 0)
            Sprite.SpriteDraw_SingleSmall(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        sprite_subtype2[k]--;
        if (Sprite.Sprite_ReturnIfRecoiling(k)) return;
        sprite_z_vel[k]--;
        Sprite.Sprite_MoveZ(k);
        if (sign8(sprite_z[k]))
        {
            sprite_z[k] = 0;
            sprite_z_vel[k] = 16;
        }
        Sprite.Sprite_MoveXY(k);
        Sprite.Sprite_CheckTileCollision2(k);
        Sprite.Sprite_BounceOffWall(k);
        Sprite.Sprite_CheckDamageToAndFromLink(k);
    }

    // -----------------------------------------------------------------------
    // Sprite_0D_Buzzblob (line 12154)
    // -----------------------------------------------------------------------
    private static readonly byte[] kBuzzBlob_Gfx = { 0, 1, 0, 2 };
    private static readonly byte[] kBuzzBlob_ObjPrio = { 10, 2, 8, 2 };
    private static readonly sbyte[] kBuzzBlob_Xvel = { 3, 2, -2, -3, -2, 2, 0, 0 };
    private static readonly sbyte[] kBuzzBlob_Yvel_arr = { 0, 2, 2, 0, -2, -2, 0, 0 };
    private static readonly byte[] kBuzzBlob_DelayArr = { 48, 48, 48, 48, 48, 48, 64, 64 };

    public static void Sprite_0D_Buzzblob(int k)
    {
        if (sprite_delay_aux1[k] != 0)
            sprite_obj_prio[k] = (byte)(sprite_obj_prio[k] & 0xf1 | kBuzzBlob_ObjPrio[sprite_delay_aux1[k] >> 1 & 3]);
        Sprite_Cukeman(k);
        BuzzBlob_Draw(k);
        sprite_graphics[k] = (byte)(kBuzzBlob_Gfx[sprite_subtype2[k] >> 3 & 3] + (sprite_delay_aux1[k] != 0 ? 3 : 0));
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (Sprite.Sprite_ReturnIfRecoiling(k)) return;
        sprite_subtype2[k]++;
        if (sprite_delay_main[k] == 0)
            Buzzblob_SelectNewDirection(k);
        if (sprite_delay_aux1[k] == 0)
            Sprite.Sprite_MoveXY(k);
        Sprite.Sprite_CheckTileCollision2(k);
        Sprite.Sprite_BounceOffWall(k);
        Sprite.Sprite_CheckDamageToAndFromLink(k);
    }

    public static void Buzzblob_SelectNewDirection(int k)
    {
        int j = GetRandomNumber() & 7;
        sprite_x_vel[k] = (byte)kBuzzBlob_Xvel[j];
        sprite_y_vel[k] = (byte)kBuzzBlob_Yvel_arr[j];
        sprite_delay_main[k] = kBuzzBlob_DelayArr[j];
    }

    // -----------------------------------------------------------------------
    // BuzzBlob_Draw (line 12186)
    // -----------------------------------------------------------------------
    private static readonly ushort[] kBuzzBlob_DrawX = { 0, 8, 0 };
    private static readonly short[] kBuzzBlob_DrawY = { -8, -8, 0 };
    private static readonly byte[] kBuzzBlob_DrawChar = {
        0xf0, 0xf0, 0xe1, 0, 0, 0xce, 0, 0, 0xce, 0xe3, 0xe3, 0xca, 0xe4, 0xe5, 0xcc, 0xe5, 0xe4, 0xcc,
    };
    private static readonly byte[] kBuzzBlob_DrawFlags = {
        0, 0x40, 0, 0, 0, 0, 0, 0, 0x40, 0, 0x40, 0, 0, 0, 0, 0x40, 0x40, 0x40,
    };
    private static readonly byte[] kBuzzBlob_DrawExt = { 0, 0, 2 };

    public static void BuzzBlob_Draw(int k)  // 86d953
    {
        PrepOamCoordsRet info = default;
        if (Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int g = sprite_graphics[k];
        for (int i = 2; i >= 0; i--, oam += 4)
        {
            Oam.SetOamHelper0(oam, (ushort)(info.x + kBuzzBlob_DrawX[i]), (ushort)(info.y + kBuzzBlob_DrawY[i]),
                              kBuzzBlob_DrawChar[g * 3 + i],
                              (byte)(kBuzzBlob_DrawFlags[g * 3 + i] | info.flags), kBuzzBlob_DrawExt[i]);
            if (g_ram[oam + 2] == 0)
                g_ram[oam + 1] = 240;
        }
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // -----------------------------------------------------------------------
    // Sprite_02_StalfosHead (line 12208)
    // -----------------------------------------------------------------------
    private static readonly byte[] kStalfosHead_OamFlags = { 0, 0, 0, 0x40 };
    private static readonly byte[] kStalfosHead_Gfx = { 0, 1, 2, 1 };

    public static void Sprite_02_StalfosHead(int k)
    {
        sprite_floor[k] = link_is_on_lower_level;
        if (sprite_delay_aux1[k] != 0)
            Sprite.Oam_AllocateFromRegionC(8);
        int j = sprite_subtype2[k] >> 3 & 3;
        sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & ~0x40 | kStalfosHead_OamFlags[j]);
        sprite_graphics[k] = kStalfosHead_Gfx[j];
        sprite_obj_prio[k] = 0x30;
        Sprite.SpriteDraw_SingleLarge(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (Sprite.Sprite_ReturnIfRecoiling(k)) return;
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        if (sprite_F[k] != 0)
            Sprite.Sprite_ZeroVelocity_XY(k);
        Sprite.Sprite_MoveXY(k);
        sprite_subtype2[k]++;
        ProjectSpeedRet pt;
        if (sprite_delay_main[k] != 0)
        {
            if ((sprite_delay_main[k] & 1) != 0) return;
            pt = Sprite.Sprite_ProjectSpeedTowardsLink(k, 16);
        }
        else
        {
            if (((k ^ frame_counter) & 3) != 0) return;
            pt = Sprite.Sprite_ProjectSpeedTowardsLink(k, 16);
            pt = new ProjectSpeedRet { x = (byte)(-pt.x), y = (byte)(-pt.y) };
        }
        if ((byte)(sprite_x_vel[k] - pt.x) != 0)
            sprite_x_vel[k] = (byte)(sprite_x_vel[k] + (sign8((byte)(sprite_x_vel[k] - pt.x)) ? 1 : -1));
        if ((byte)(sprite_y_vel[k] - pt.y) != 0)
            sprite_y_vel[k] = (byte)(sprite_y_vel[k] + (sign8((byte)(sprite_y_vel[k] - pt.y)) ? 1 : -1));
    }

    // -----------------------------------------------------------------------
    // Sprite_D0_Lynel (line 14209)
    // -----------------------------------------------------------------------
    private static readonly sbyte[] kLynel_AttackGfx = { 5, 2, 8, 10 };
    private static readonly sbyte[] kLynel_Gfx = { 3, 0, 6, 9, 4, 1, 7, 10 };

    public static void Sprite_D0_Lynel(int k)
    {
        Lynel_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (Sprite.Sprite_ReturnIfRecoiling(k)) return;
        sprite_D[k] = Sprite.Sprite_DirectionToFaceLink(k, out _);
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        switch (sprite_ai_state[k])
        {
            case 0: // target
            {
                if (sprite_delay_main[k] == 0)
                {
                    ReadOnlySpan<sbyte> kLynel_Xtarget = [-96, 96, 0, 0];
                    ReadOnlySpan<sbyte> kLynel_Ytarget = [8, 8, -96, 112];
                    int j = sprite_D[k];
                    int x = link_x_coord + kLynel_Xtarget[j];
                    sprite_A[k] = (byte)x; sprite_B[k] = (byte)(x >> 8);
                    int y = link_y_coord + kLynel_Ytarget[j];
                    sprite_C[k] = (byte)y; sprite_E[k] = (byte)(y >> 8);
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 80;
                }
                sprite_graphics[k] = (byte)kLynel_Gfx[sprite_subtype2[k] & 4 | sprite_D[k]];
                break;
            }
            case 1: // approach
            {
                if (sprite_delay_main[k] != 0)
                {
                    if (((k ^ frame_counter) & 3) == 0)
                    {
                        ushort x = (ushort)(sprite_A[k] | sprite_B[k] << 8);
                        ushort y = (ushort)(sprite_C[k] | sprite_E[k] << 8);
                        if ((ushort)(x - cur_sprite_x + 5) < 10 && (ushort)(y - cur_sprite_y + 5) < 10)
                            goto incr_lynel;
                        ProjectSpeedRet pt = Sprite.Sprite_ProjectSpeedTowardsLocation(k, x, y, 24);
                        sprite_x_vel[k] = pt.x;
                        sprite_y_vel[k] = pt.y;
                    }
                    Sprite.Sprite_MoveXY(k);
                    if (Sprite.Sprite_CheckTileCollision(k) != 0)
                        goto incr_lynel;
                    sprite_graphics[k] = (byte)kLynel_Gfx[++sprite_subtype2[k] & 4 | sprite_D[k]];
                }
                else
                {
                    goto incr_lynel;
                }
                break;
            incr_lynel:
                sprite_ai_state[k]++;
                sprite_delay_main[k] = 32;
                break;
            }
            case 2: // attack
            {
                if (sprite_delay_main[k] == 0)
                {
                    sprite_delay_main[k] = (byte)((GetRandomNumber() & 15) + 16);
                    sprite_ai_state[k] = 0;
                    return;
                }
                if (sprite_delay_main[k] == 16)
                {
                    int j = SpriteMain.Sprite_SpawnFirePhlegm(k);
                    if (j >= 0 && GameHost.Items.ShieldLevel(link_shield_type) != 3)
                        sprite_flags5[j] = 0;
                }
                sprite_graphics[k] = (byte)kLynel_AttackGfx[sprite_D[k]];
                Sprite.Sprite_CheckTileCollision(k);
                break;
            }
        }
    }

    // -----------------------------------------------------------------------
    // Lynel_Draw (line 14272)
    // -----------------------------------------------------------------------
    private static readonly Sprite.DrawMultipleData[] kLynel_Dmd = {
        new(-5, -11, 0x00cc, 2), new(-4,   0, 0x00e4, 2), new( 4,   0, 0x00e5, 2),
        new(-5, -10, 0x00cc, 2), new(-4,   0, 0x00e7, 2), new( 4,   0, 0x00e8, 2),
        new(-5, -11, 0x00c8, 2), new(-4,   0, 0x00e4, 2), new( 4,   0, 0x00e5, 2),
        new( 5, -11, 0x40cc, 2), new(-4,   0, 0x40e5, 2), new( 4,   0, 0x40e4, 2),
        new( 5, -10, 0x40cc, 2), new(-4,   0, 0x40e8, 2), new( 4,   0, 0x40e7, 2),
        new( 5, -11, 0x40c8, 2), new(-4,   0, 0x40e8, 2), new( 4,   0, 0x40e7, 2),
        new( 0,  -9, 0x00ce, 2), new(-4,   0, 0x00ea, 2), new( 4,   0, 0x00eb, 2),
        new( 0,  -9, 0x00ce, 2), new(-4,   0, 0x40eb, 2), new( 4,   0, 0x40ea, 2),
        new( 0,  -9, 0x00ca, 2), new(-4,   0, 0x40eb, 2), new( 4,   0, 0x00eb, 2),
        new( 0, -14, 0x00c6, 2), new(-4,   0, 0x00ed, 2), new( 4,   0, 0x00ee, 2),
        new( 0, -14, 0x00c6, 2), new(-4,   0, 0x40ee, 2), new( 4,   0, 0x40ed, 2),
    };

    public static void Lynel_Draw(int k)
    {
        PrepOamCoordsRet info = default;
        Sprite.Sprite_DrawMultiple(k, kLynel_Dmd, sprite_graphics[k] * 3, 3, ref info);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // -----------------------------------------------------------------------
    // Sprite_D1_BunnyBeam (line 14119)
    // -----------------------------------------------------------------------
    public static void Sprite_D1_BunnyBeam(int k)
    {
        if (player_is_indoors != 0)
            Sprite_BunnyBeam(k);
        else
            Sprite_Chimney(k);
    }

    // -----------------------------------------------------------------------
    // Sprite_Chimney (line 14127) - Chimney smoke spawner
    // -----------------------------------------------------------------------
    private static readonly Sprite.DrawMultipleData[] kChimneySmoke_Dmd = {
        new(0, 0, 0x0086, 0), new(8, 0, 0x0087, 0), new(0, 8, 0x0096, 0), new(8, 8, 0x0097, 0),
        new(1, 1, 0x0086, 0), new(7, 1, 0x0087, 0), new(1, 7, 0x0096, 0), new(7, 7, 0x0097, 0),
    };

    public static void ChimneySmoke_Draw(int k)
    {
        Sprite.Sprite_DrawMultiple(k, kChimneySmoke_Dmd, (sprite_graphics[k] & 1) * 4, 4);
    }

    public static void Sprite_Chimney(int k)
    {
        sprite_flags3[k] = 64;
        sprite_ignore_projectile[k] = 64;
        if (sprite_ai_state[k] == 0)
        {
            if (Sprite.Sprite_ReturnIfInactive(k)) return;
            if (sprite_delay_main[k] != 0) return;
            sprite_delay_main[k] = 67;
            int j = Sprite.Sprite_SpawnDynamically(k, 0xd1, out SpriteSpawnInfo info);
            if (j < 0) return;
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
            int t = (byte)info.r0_x + 8;
            sprite_x_lo[j] = (byte)t;
            sprite_y_lo[j] = (byte)(info.r2_y + 4 + (t >> 8));
            sprite_oam_flags[j] = 4;
            sprite_ai_state[j] = 4;
            sprite_flags2[j] = 67;
            sprite_flags3[j] = 67;
            sprite_x_vel[j] = unchecked((byte)-4);
            sprite_y_vel[j] = unchecked((byte)-6);
        }
        else
        {
            sprite_obj_prio[k] = 0x30;
            ChimneySmoke_Draw(k);
            if (Sprite.Sprite_ReturnIfInactive(k)) return;
            Sprite.Sprite_MoveXY(k);
            if ((++sprite_subtype2[k] & 7) == 0)
            {
                int j = sprite_D[k] & 1;
                sprite_x_vel[k] = (byte)(sprite_x_vel[k] + (j != 0 ? -1 : 1));
                if (sprite_x_vel[k] == (byte)(j != 0 ? -4 : 4))
                    sprite_D[k]++;
            }
            if ((sprite_subtype2[k] & 31) == 0)
                sprite_graphics[k]++;
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_BunnyBeam (line 14167) - Bunny beam projectile
    // -----------------------------------------------------------------------
    private static readonly byte[] kRabbitBeam_Gfx = { 0xd7, 0xd7, 0xd7, 0x91, 0x91, 0x91 };

    public static void Sprite_BunnyBeam(int k)
    {
        PrepOamCoordsRet info = default;
        if (sprite_ai_state[k] == 0)
        {
            Sprite.Sprite_PrepOamCoord(k, ref info);
            if (Sprite.Sprite_ReturnIfInactive(k)) return;
            if (Sprite.Sprite_CheckTileCollision(k) == 0)
            {
                sprite_ai_state[k]++;
                sprite_delay_main[k] = 128;
            }
            return;
        }
        SpriteMain.SpriteDraw_Antfairy(k);
        if (sprite_pause[k] == 0)
        {
            int oam = Oam.GetOamCurPtr();
            byte charnum = kRabbitBeam_Gfx[sprite_graphics[k]];
            for (int i = 0; i < 5; i++)
            {
                g_ram[oam + i * 4 + 2] = charnum;
                g_ram[oam + i * 4 + 3] = (byte)(g_ram[oam + i * 4 + 3] & 0xf0 | 2);
            }
        }
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (sprite_delay_main[k] == 0)
        {
            sprite_bump_damage[k] = 0x30;
            if (Sprite.Sprite_CheckDamageToLink(k))
            {
                sprite_state[k] = 0;
                link_timer_tempbunny = 256;
            }
            if (link_is_on_lower_level == sprite_floor[k])
                Sprite.Sprite_ApplySpeedTowardsLink(k, 16);
            Sprite.Sprite_MoveXY(k);
            if (Sprite.Sprite_CheckTileCollision(k) != 0)
            {
                sprite_state[k] = 0;
                Sprite.Sprite_SpawnPoofGarnish(k);
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x15);
            }
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_D3_Stal (line 13901)
    // -----------------------------------------------------------------------
    private static readonly byte[] kStal_Gfx_arr = { 2, 2, 1, 0, 1 };

    public static void Sprite_D3_Stal(int k)
    {
        if (byte_7E0FC6 < 3)
        {
            if (sprite_ai_state[k] == 0)
                Sprite.Oam_AllocateFromRegionB(4);
            Stal_Draw(k);
        }
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (Sprite.Sprite_ReturnIfRecoiling(k)) return;
        switch (sprite_ai_state[k])
        {
            case 0: // dormant
                sprite_ignore_projectile[k] = 1;
                if (Sprite.Sprite_CheckDamageToLink_same_layer(k))
                {
                    Sprite.Sprite_NullifyHookshotDrag();
                    Player.Sprite_RepelDash();
                    if (sprite_delay_main[k] == 0)
                    {
                        sprite_delay_main[k] = 64;
                        Misc.SpriteSfx_QueueSfx2WithPan(k, 0x22);
                    }
                }
                if (sprite_delay_main[k] != 0)
                {
                    if (sprite_delay_main[k] - 1 != 0)
                    {
                        sprite_hit_timer[k] = (byte)((sprite_delay_main[k] - 1) | 64);
                    }
                    else
                    {
                        sprite_ignore_projectile[k] = 0;
                        sprite_ai_state[k]++;
                        sprite_hit_timer[k] = 0;
                        sprite_flags3[k] &= unchecked((byte)~0x40);
                        sprite_flags2[k] &= unchecked((byte)~0x80);
                    }
                }
                break;
            case 1: // active
                Sprite.Sprite_CheckDamageToAndFromLink(k);
                Sprite.Sprite_MoveXYZ(k);
                Sprite.Sprite_CheckTileCollision(k);
                sprite_z_vel[k] -= 2;
                if (sign8(sprite_z[k]))
                {
                    sprite_z[k] = 0;
                    sprite_z_vel[k] = 16;
                    Sprite.Sprite_ApplySpeedTowardsLink(k, 12);
                }
                if ((frame_counter & 3) == 0 && ++sprite_subtype2[k] == 5)
                    sprite_subtype2[k] = 0;
                sprite_graphics[k] = kStal_Gfx_arr[sprite_subtype2[k]];
                break;
        }
    }

    // -----------------------------------------------------------------------
    // Stal_Draw (line 13952)
    // -----------------------------------------------------------------------
    private static readonly Sprite.DrawMultipleData[] kStal_Dmd = {
        new(0,  0, 0x0044, 2), new(4, 11, 0x0070, 0),
        new(0,  0, 0x0044, 2), new(4, 12, 0x0070, 0),
        new(0,  0, 0x0044, 2), new(4, 13, 0x0070, 0),
    };

    public static void Stal_Draw(int k)
    {
        PrepOamCoordsRet info = default;
        int n = sprite_ai_state[k] != 0 ? 2 : 1;
        Sprite.Sprite_DrawMultiple(k, kStal_Dmd, sprite_graphics[k] * 2, n, ref info);
        if (sprite_ai_state[k] != 0)
            Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // -----------------------------------------------------------------------
    // Sprite_D4_Landmine (line 13859)
    // -----------------------------------------------------------------------
    private static readonly byte[] kLandMine_OamFlags = { 4, 2, 8, 2 };

    public static void Sprite_D4_Landmine(int k)
    {
        Landmine_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (!Landmine_CheckDetonationFromHammer(k))
        {
            if (sprite_delay_main[k] == 0)
            {
                sprite_oam_flags[k] = 4;
                if (Sprite.Sprite_CheckDamageToLink(k))
                    sprite_delay_main[k] = 8;
                return;
            }
            if (sprite_delay_main[k] != 1)
            {
                sprite_oam_flags[k] = kLandMine_OamFlags[sprite_delay_main[k] >> 1 & 3];
                return;
            }
        }
        sprite_state[k] = 0;
        int j = Sprite_SpawnBomb(k);
        if (j >= 0)
        {
            sprite_state[j] = 6;
            sprite_C[j] = 2;
            sprite_oam_flags[j] = 2;
            sprite_flags4[j] = 9;
            sprite_delay_aux1[j] = 31;
            sprite_flags2[j] = 3;
            sound_effect_1 = (byte)(Misc.Sprite_CalculateSfxPan(k) | 12);
        }
    }

    // -----------------------------------------------------------------------
    // Landmine_Draw (line 13890)
    // -----------------------------------------------------------------------
    private static readonly Sprite.DrawMultipleData[] kLandmine_Dmd = {
        new(0, 4, 0x0070, 0),
        new(8, 4, 0x4070, 0),
    };

    public static void Landmine_Draw(int k)
    {
        Sprite.Oam_AllocateFromRegionB(8);
        if (byte_7E0FC6 >= 3) return;
        Sprite.Sprite_DrawMultiple(k, kLandmine_Dmd, 0, 2);
    }

    public static bool Landmine_CheckDetonationFromHammer(int k)
    {
        if ((link_item_in_hand & 10) == 0 || player_oam_y_offset == 0x80)
            return false;
        SpriteHitBox hb = default;
        Sprite.Player_SetupActionHitBox(ref hb);
        Sprite.Sprite_SetupHitBox(k, ref hb);
        return Sprite.CheckIfHitBoxesOverlap(ref hb);
    }

    // -----------------------------------------------------------------------
    // Sprite_D2_FloppingFish (line 13968)
    // -----------------------------------------------------------------------
    private static readonly sbyte[] kFish_Xvel = { 0, 12, 16, 12, 0, -12, -16, -12 };
    private static readonly sbyte[] kFish_Yvel = { -16, -12, 0, 12, 16, 12, 0, -12 };
    private static readonly byte[] kFish_Tab1 = { 2, 0 };
    private static readonly byte[] kFish_Gfx = { 1, 5, 3 };
    private static readonly byte[] kFish_Gfx2 = { 5, 5, 6, 6, 5, 5, 4, 4, 3, 7, 7, 8, 8, 7, 7, 8, 8 };

    public static void Sprite_D2_FloppingFish(int k)
    {
        if (byte_7E0FC6 < 3) Fish_Draw(k);
        if (sprite_state[k] == 10)
        {
            sprite_ai_state[k] = 4;
            sprite_graphics[k] = (byte)((frame_counter >> 4 & 1) + 3);
        }
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        switch (sprite_ai_state[k])
        {
            case 0: // check deep water
                Sprite.Sprite_CheckTileCollision(k);
                if (sprite_tiletype == 8) sprite_state[k] = 0;
                else sprite_ai_state[k] = 1;
                break;
            case 1: // flop around
                Sprite.Sprite_CheckIfLifted_permissive(k);
                Sprite.Sprite_BounceFromTileCollision(k);
                Sprite.Sprite_MoveXYZ(k);
                sprite_z_vel[k] -= 2;
                if (sign8(sprite_z[k]))
                {
                    sprite_z[k] = 0;
                    if (sprite_tiletype == 9)
                        Sprite.Sprite_SpawnSmallSplash(k);
                    else if (sprite_tiletype == 8)
                    {
                        sprite_state[k] = 0;
                        Sprite.Sprite_SpawnSmallSplash(k);
                    }
                    sprite_z_vel[k] = (byte)((GetRandomNumber() & 15) + 16);
                    int j = GetRandomNumber() & 7;
                    sprite_x_vel[k] = (byte)kFish_Xvel[j];
                    sprite_y_vel[k] = (byte)kFish_Yvel[j];
                    sprite_D[k]++;
                    sprite_subtype2[k] = 3;
                }
                sprite_subtype2[k]++;
                if ((sprite_subtype2[k] & 7) == 0)
                {
                    int j = sprite_D[k] & 1;
                    if (sprite_A[k] != kFish_Tab1[j])
                        sprite_A[k] = (byte)(sprite_A[k] + (j != 0 ? -1 : 1));
                }
                sprite_graphics[k] = (byte)(kFish_Gfx[sprite_A[k]] + (frame_counter >> 3 & 1));
                break;
            case 2: // pause before leap
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 3;
                    sprite_z_vel[k] = 48;
                    Sprite.Sprite_SpawnSmallSplash(k);
                }
                break;
            case 3: // leaping
                Sprite.Sprite_MoveZ(k);
                sprite_z_vel[k] -= 2;
                if (sprite_z_vel[k] == 0 && sprite_A[k] != 0)
                {
                    dialogue_message_index = 0x176;
                    Sprite.Sprite_ShowMessageMinimal();
                }
                if (sign8(sprite_z[k]))
                {
                    sprite_z[k] = 0;
                    Sprite.Sprite_SpawnSmallSplash(k);
                    if (sprite_A[k] != 0)
                    {
                        int j = Sprite.Sprite_SpawnDynamically(k, GameHost.PrizeOr(0xdb, GameHost.Items.FishPrize), out SpriteSpawnInfo info);   // port: Game.ItemFunctions
                        if (j >= 0)
                        {
                            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
                            Sprite.Sprite_SetX(j, info.r0_x + 4);
                            sprite_stunned[j] = 255;
                            sprite_z_vel[j] = 48;
                            sprite_delay_aux3[j] = 48;
                            Sprite.Sprite_ApplySpeedTowardsLink(j, 16);
                        }
                    }
                    sprite_state[k] = 0;
                }
                sprite_graphics[k] = kFish_Gfx2[++sprite_subtype2[k] >> 2];
                break;
            case 4: // wiggle
                if (sprite_z[k] == 0) sprite_ai_state[k] = 1;
                Sprite.Sprite_MoveXY(k);
                ThrownSprite_TileAndSpriteInteraction(k);
                break;
        }
    }

    // -----------------------------------------------------------------------
    // Fish_Draw (line 14061)
    // -----------------------------------------------------------------------
    private static readonly Sprite.DrawMultipleData[] kFish_Dmd = {
        new(-4, 8, 0x045e, 0), new( 4, 8, 0x045f, 0),
        new(-4, 8, 0x845e, 0), new( 4, 8, 0x845f, 0),
        new(-4, 8, 0x445f, 0), new( 4, 8, 0x445e, 0),
        new(-4, 8, 0xc45f, 0), new( 4, 8, 0xc45e, 0),
        new( 0, 0, 0x0461, 0), new( 0, 8, 0x0471, 0),
        new( 0, 0, 0x4461, 0), new( 0, 8, 0x4471, 0),
        new( 0, 0, 0x8471, 0), new( 0, 8, 0x8461, 0),
        new( 0, 0, 0xc471, 0), new( 0, 8, 0xc461, 0),
    };
    private static readonly Sprite.DrawMultipleData[] kFish_Dmd2 = {
        new(-2, 11, 0x0438, 0), new( 0, 11, 0x0438, 0), new( 2, 11, 0x0438, 0),
        new(-1, 11, 0x0438, 0), new( 0, 11, 0x0438, 0), new( 1, 11, 0x0438, 0),
        new( 0, 11, 0x0438, 0), new( 0, 11, 0x0438, 0), new( 0, 11, 0x0438, 0),
    };

    public static void Fish_Draw(int k)
    {
        PrepOamCoordsRet info = default;
        if (sprite_graphics[k] == 0)
        {
            Sprite.Sprite_PrepOamCoord(k, ref info);
            return;
        }
        cur_sprite_x += 4;
        Sprite.Sprite_DrawMultiple(k, kFish_Dmd, (sprite_graphics[k] - 1) * 2, 2, ref info);
        cur_sprite_y += sprite_z[k];
        int j = sprite_z[k] >> 2;
        oam_cur_ptr += 8;
        oam_ext_cur_ptr += 2;
        Sprite.Sprite_DrawMultiple(k, kFish_Dmd2, ((j >= 2) ? 2 : j) * 3, 3, ref info);
        Sprite.Sprite_Get16BitCoords(k);
    }

    public static void Sprite_CF_Swamola(int k)
    {
        if (sprite_ai_state[k] != 0)
        {
            if (sign8((sbyte)sprite_ai_state[k]))
            {
                Sprite_Swamola_Ripples(k);
                return;
            }
            Swamola_Draw(k);
        }
        Sprite.Sprite_Get16BitCoords(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        sprite_subtype2[k]++;
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        byte old_vel = sprite_y_vel[k];
        sprite_y_vel[k] = (byte)(sprite_y_vel[k] + sprite_z_vel[k]);
        Sprite.Sprite_MoveXY(k);
        sprite_y_vel[k] = old_vel;
        int j;
        switch (sprite_ai_state[k])
        {
            case 0: // emerge
                if (sprite_delay_main[k] == 0 && (j = kSwamola_Target_Dir[GetRandomNumber() & 7]) != sprite_D[k])
                {
                    int t = (sprite_B[k] << 8 | sprite_A[k]) + kSwamola_Target_X[j];
                    int u = (sprite_head_dir[k] << 8 | sprite_C[k]) + kSwamola_Target_Y[j];
                    SpriteTrails.SetTarget(k, t, u);
                    sprite_ai_state[k] = 1;
                    sprite_x_vel[k] = sprite_y_vel[k] = 0;
                    sprite_z_vel[k] = unchecked((byte)-15);
                    Swamola_SpawnRipples(k);
                }
                break;
            case 1: // ascending
                if ((sprite_subtype2[k] & 3) == 0)
                {
                    if (++sprite_z_vel[k] == 0) sprite_ai_state[k] = 2;
                    ProjectSpeedRet pt = Swamola_ProjectVelocityTowardsTarget(k);
                    Sprite.Sprite_ApproachTargetSpeed(k, pt.x, pt.y);
                }
                break;
            case 2: // wiggle
            {
                ReadOnlySpan<sbyte> kSwamola_Z_Accel = [2, -2];
                ReadOnlySpan<sbyte> kSwamola_Z_Vel_Target = [12, -12];
                j = sprite_G[k] & 1;
                sprite_z_vel[k] = (byte)(sprite_z_vel[k] + kSwamola_Z_Accel[j]);
                if (sprite_z_vel[k] == (byte)kSwamola_Z_Vel_Target[j]) sprite_G[k]++;
                var (x, y) = SpriteTrails.Target(k);
                if ((ushort)(cur_sprite_x - x + 8) < 16 && (ushort)(cur_sprite_y - y + 8) < 16)
                    sprite_ai_state[k] = 3;
                ProjectSpeedRet pt = Swamola_ProjectVelocityTowardsTarget(k);
                sprite_x_vel[k] = pt.x;
                sprite_y_vel[k] = pt.y;
                break;
            }
            case 3: // descending
                if ((sprite_subtype2[k] & 3) == 0 && ++sprite_z_vel[k] == 16)
                {
                    sprite_ai_state[k] = 4;
                    Swamola_SpawnRipples(k);
                    sprite_y_hi[k] = 128;
                    sprite_delay_main[k] = 80;
                }
                if ((sprite_subtype2[k] & 3) == 0)
                    Sprite.Sprite_ApproachTargetSpeed(k, 0, 0);
                break;
            case 4: // submerge
                if (sprite_delay_main[k] == 0)
                {
                    sprite_D[k] = (byte)(j = kSwamola_Target_Dir[GetRandomNumber() & 7]);
                    Sprite.Sprite_SetX(k, (sprite_B[k] << 8 | sprite_A[k]) + kSwamola_Target_X[j]);
                    Sprite.Sprite_SetY(k, (sprite_head_dir[k] << 8 | sprite_C[k]) + kSwamola_Target_Y[j]);
                    sprite_ai_state[k] = 0;
                    sprite_delay_main[k] = 48;
                    sprite_x_vel[k] = sprite_y_vel[k] = 0;
                    sprite_z_vel[k] = 0;
                }
                break;
        }
    }

    public static ProjectSpeedRet Swamola_ProjectVelocityTowardsTarget(int k)
    {
        var (x, y) = SpriteTrails.Target(k);
        return Sprite.Sprite_ProjectSpeedTowardsLocation(k, x, y, 15);
    }

    // -----------------------------------------------------------------------
    // Swamola_Draw (line 15346)
    // -----------------------------------------------------------------------
    private static readonly byte[] kSwamola_Gfx = { 7, 6, 5, 4, 3, 4, 5, 6, 7, 6, 5, 4, 3, 4, 5, 6 };
    private static readonly byte[] kSwamola_Gfx2 = { 0, 0, 1, 2 };
    private static readonly byte[] kSwamola_Draw_OamFlags = { 0xc0, 0xc0, 0xc0, 0xc0, 0x80, 0x80, 0x80, 0x80, 0, 0, 0, 0, 0, 0x40, 0x40, 0x40 };
    private static readonly byte[] kSwamola_HistOffs = { 8, 16, 22, 26 };

    public static void Swamola_Draw(int k)
    {
        int j = Sprite.Sprite_ConvertVelocityToAngle(sprite_x_vel[k], (byte)(sprite_y_vel[k] + sprite_z_vel[k]));
        sprite_graphics[k] = kSwamola_Gfx[j];
        sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & 63) | kSwamola_Draw_OamFlags[j]);
        Sprite.SpriteDraw_SingleLarge(k);
        bool own = k >= SpriteTrails.SwamolaSlots;   // port: a slot past the game's tables
        j = (sprite_subtype2[k] & 0x1f) + k * 32;
        if (own)
            SpriteTrails.Put(k, j);
        else
        {
            Ram.Set_swamola_x_lo(j, sprite_x_lo[k]);
            Ram.Set_swamola_x_hi(j, sprite_x_hi[k]);
            Ram.Set_swamola_y_lo(j, sprite_y_lo[k]);
            Ram.Set_swamola_y_hi(j, sprite_y_hi[k]);
        }
        j = sign8((sbyte)sprite_y_vel[k]) ? 5 : 0;
        int delta = sign8((sbyte)sprite_y_vel[k]) ? -1 : 1;
        oam_cur_ptr += (ushort)(j * 4);
        oam_ext_cur_ptr += (ushort)j;
        for (int i = 0; i < 4; i++)
        {
            sprite_graphics[k] = kSwamola_Gfx2[i];
            j = ((sprite_subtype2[k] - kSwamola_HistOffs[i]) & 31) + k * 32;
            (cur_sprite_x, cur_sprite_y) = own ? SpriteTrails.At(k, j)
                : ((ushort)(Ram.Get_swamola_x_hi(j) << 8 | Ram.Get_swamola_x_lo(j)), (ushort)(Ram.Get_swamola_y_hi(j) << 8 | Ram.Get_swamola_y_lo(j)));
            oam_cur_ptr += (ushort)(delta * 4);
            oam_ext_cur_ptr += (ushort)delta;
            Sprite.SpriteDraw_SingleLarge(k);
        }
        byte_7E0FB6 = 4;
    }
    public static void Swamola_SpawnRipples(int k)
    {
        int j = Sprite.Sprite_SpawnDynamically(k, 0xcf, out SpriteSpawnInfo info);
        if (j >= 0)
        {
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_ai_state[j] = 128;
            sprite_delay_main[j] = 32;
            sprite_oam_flags[j] = 4;
            sprite_ignore_projectile[j] = 4;
            sprite_flags2[j] = 0;
        }
    }

    public static void Sprite_Swamola_Ripples(int k)
    {
        SwamolaRipples_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (sprite_delay_main[k] == 0) sprite_state[k] = 0;
    }

    private static readonly Sprite.DrawMultipleData[] kSwamolaRipples_Dmd = {
        new(0, 4, 0x00d8, 0), new(8, 4, 0x40d8, 0),
        new(0, 4, 0x00d9, 0), new(8, 4, 0x40d9, 0),
        new(0, 4, 0x00da, 0), new(8, 4, 0x40da, 0),
        new(0, 4, 0x00d9, 0), new(8, 4, 0x40d9, 0),
    };

    public static void SwamolaRipples_Draw(int k)
    {
        Sprite.Oam_AllocateFromRegionB(8);
        Sprite.Sprite_DrawMultiple(k, kSwamolaRipples_Dmd, (sprite_delay_main[k] >> 2 & 3) * 2, 2);
    }

    // -----------------------------------------------------------------------
    // Waterfall (line 13466)
    // -----------------------------------------------------------------------
    public static void Waterfall(int k)
    {
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (Sprite.Sprite_CheckDamageToLink_same_layer(k))
        {
            if (OpenWorld.AreaOf(k) == 0x43 && !GameHost.World.Inverted)   // port: GanonTowerInvertedCheck
                Ancilla.AncillaAdd_GTCutscene();
            else
                Ancilla.AncillaAdd_WaterfallSplash();
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_BatCrash (line 13477) - Full bat crash cutscene
    // -----------------------------------------------------------------------
    private static readonly ushort[] kRetreatBat_Xpos = { 0x7dc, 0x7f0, 0x820, 0x818 };
    private static readonly ushort[] kRetreatBat_Ypos = { 0x62e, 0x636, 0x630, 0x5e0 };
    private static readonly byte[] kRetreatBat_Delay = { 4, 3, 4, 6, 0 };

    public static void Sprite_BatCrash(int k)
    {
        int j;
        RetreatBat_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_MoveXY(k);
        BatCrash_DrawHardcodedGarbage(k);
        bg1_y_offset = 0;
        if (sprite_delay_aux3[k] != 0)
        {
            if (sprite_delay_aux3[k] == 1)
                sound_effect_ambient = 5;
            bg1_y_offset = (ushort)(((sprite_delay_aux3[k] & 1) != 0) ? 1 : 0xffff);
        }
        if (sprite_delay_main[k] == 0)
        {
            sprite_graphics[k] = (byte)((sprite_graphics[k] + 1) & 3);
            if (sprite_graphics[k] == 0 && sprite_ai_state[k] < 2)
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x3);
            sprite_delay_main[k] = kRetreatBat_Delay[sprite_D[k]];
        }
        switch (sprite_ai_state[k])
        {
            case 0:
            {
                j = sprite_A[k];
                if (kRetreatBat_Xpos[j] < cur_sprite_x)
                {
                    if (j >= 2)
                    {
                        sprite_ai_state[k]++;
                        sprite_delay_aux1[k] = 208;
                    }
                    sprite_A[k]++;
                    sprite_D[k]++;
                }
                BatCrash_UpdatePos(k, j);
                break;
            }
            case 1:
                if (sprite_delay_aux1[k] == 0)
                {
                    sprite_ai_state[k]++;
                    Misc.SpriteSfx_QueueSfx3WithPan(k, 0x26);
                    sprite_D[k]++;
                    sprite_x_lo[k] = (byte)(GameHost.World.Inverted ? 0xf0 : 232);   // port: inverted, over the castle's hole
                    sprite_x_hi[k] = 7;
                    sprite_y_lo[k] = 224;
                    sprite_y_hi[k] = 5;
                    sprite_x_vel[k] = 0;
                    sprite_y_vel[k] = 64;
                    sprite_delay_aux1[k] = (byte)(GameHost.World.Inverted ? 0x33 : 45);
                }
                else
                {
                    if ((frame_counter & 3) == 0)
                        sprite_x_vel[k]--;
                    j = sprite_A[k];
                    BatCrash_UpdatePos(k, j);
                }
                break;
            case 2:
                if (sprite_delay_aux1[k] == 0)
                {
                    sprite_y_vel[k] = 0;
                    sprite_delay_aux1[k] = 96;
                    sprite_ai_state[k]++;
                }
                if (sprite_delay_aux1[k] == 9)
                {
                    BatCrash_SpawnDebris(k);
                    Overworld.CreatePyramidHole();
                }
                break;
            case 3:
                if (sprite_delay_aux1[k] == 0)
                {
                    sprite_state[k] = 0;
                    overworld_map_state++;
                }
                break;
        }
    }

    private static void BatCrash_UpdatePos(int k, int j)
    {
        if ((frame_counter & 7) == 0)
            sprite_y_vel[k] = (byte)(sprite_y_vel[k] + (kRetreatBat_Ypos[j] >= cur_sprite_y ? 1 : -1));
        if ((frame_counter & 15) == 0)
            sprite_x_vel[k]++;
    }

    public static void BatCrash_DrawHardcodedGarbage(int k)
    {
        // Write 8 hardcoded OAM entries at oam_buf[76] (RAM 0x800 + 76*4)
        sbyte[] oamX = { 104, 120, -120, 104, 120, -120, 101, -117 };
        sbyte[] oamY = { -105, -105, -105, -89, -89, -89, -112, -112 };
        if (GameHost.World.Inverted)
        {
            // port: the inverted world's crash is in the castle's court (Rom.py 0x1AF730)
            oamX = new sbyte[] { 0x6a, 0x7a, unchecked((sbyte)0x8a), 0x6a, 0x7a, unchecked((sbyte)0x8a), 0x67, unchecked((sbyte)0x8d) };
            oamY = new sbyte[] { unchecked((sbyte)0x9e), unchecked((sbyte)0x9e), unchecked((sbyte)0x9e), unchecked((sbyte)0xae),
                                 unchecked((sbyte)0xae), unchecked((sbyte)0xae), unchecked((sbyte)0x97), unchecked((sbyte)0x97) };
        }
        int baseAddr = 0x800 + 76 * 4;
        for (int i = 0; i < 8; i++)
        {
            g_ram[baseAddr + i * 4 + 0] = (byte)oamX[i];
            g_ram[baseAddr + i * 4 + 1] = (byte)oamY[i];
            g_ram[baseAddr + i * 4 + 2] = (byte)(GameHost.World.Inverted ? 0x0c : 0x57);
            g_ram[baseAddr + i * 4 + 3] = (byte)(GameHost.World.Inverted ? 0x00 : 0x01);
            bytewise_extended_oam[i + 76] = 2;
        }
        // Original writes 9 ext entries (including one extra)
        bytewise_extended_oam[76 + 8] = 2;
    }

    public static void BatCrash_SpawnDebris(int k)
    {
        ReadOnlySpan<sbyte> kPyramidDebris_X = [
            -8,  0,  8, 16, 24, 32, -8,  0,  8, 16, 24, 32, -8,  0, 8, 16,
            24, 32, -8,  0,  8, 16, 24, 32, -8,  0,  8, 16, 24, 32,
        ];
        ReadOnlySpan<sbyte> kPyramidDebris_Y = [
            0x30, 0x30, 0x30, 0x30, 0x30, 0x30, 0x28, 0x28, 0x28, 0x28, 0x28, 0x28, 0x20, 0x20, 0x20, 0x20,
            0x20, 0x20, 0x18, 0x18, 0x18, 0x18, 0x18, 0x18, 0x10, 0x10, 0x10, 0x10, 0x10, 0x10,
        ];
        ReadOnlySpan<sbyte> kPyramidDebris_Xvel = [
            -30, -25,  -8,   8,  25, 30, -50, -45, -20,  20,  45, 50, -50, -35, -25, 25,
             35,  50, -45, -50, -60, 60,  50,  45, -30, -35, -40, 40,  35,  30,
        ];
        ReadOnlySpan<sbyte> kPyramidDebris_Yvel = [
             2,  5,  10,  10,   5,   2,   5,  20,  30,  30,  20,   5,  10,  30, 40, 40,
            30, 10, -20, -40, -60, -60, -40, -20, -10, -20, -40, -40, -20, -10,
        ];
        for (int j = 29; j >= 0; j--)
            GarnishSpawn_PyramidDebris(kPyramidDebris_X[j], kPyramidDebris_Y[j], kPyramidDebris_Xvel[j], kPyramidDebris_Yvel[j]);
        sprite_delay_aux3[k] = 32;
    }

    public static void GarnishSpawn_PyramidDebris(int x, int y, int xvel, int yvel)
    {
        int k = Sprite.GarnishAllocForce();
        sound_effect_2 = 3;
        sound_effect_1 = 31;
        sound_effect_ambient = 5;
        garnish_type[k] = 19;
        garnish_active = 19;
        garnish_x_lo[k] = (byte)(232 + x);
        garnish_y_lo[k] = (byte)(96 + y);
        Set_garnish_x_vel(k, (byte)xvel);
        Set_garnish_y_vel(k, (byte)yvel);
        garnish_countdown[k] = (byte)((Misc.GetRandomNumber() & 31) + 48);
    }

    // -----------------------------------------------------------------------
    // RetreatBat_Draw (line 13615)
    // -----------------------------------------------------------------------
    private static readonly Sprite.DrawMultipleData[] kRetreatBat_Dmds = {
        new( 0,  0, 0x044b, 0), new( 5, -4, 0x045b, 0), new(-2, -4, 0x0464, 2),
        new(-2, -4, 0x0449, 2), new(-8, -9, 0x046c, 2), new( 8, -9, 0x446c, 2),
        new(-8, -7, 0x044c, 2), new( 8, -7, 0x444c, 2), new(-8, -9, 0x0444, 2),
        new( 8, -9, 0x4444, 2), new(-8, -8, 0x0462, 2), new( 8, -8, 0x4462, 2),
        new(-8, -7, 0x0460, 2), new( 8, -7, 0x4460, 2), new( 0,  0, 0x044e, 2),
        new(16,  0, 0x444e, 2), new( 0, 16, 0x046e, 2), new(16, 16, 0x446e, 2),
    };
    // port: the inverted world's bat, in the castle area's sprite graphics (Rom.py 0x1AF504...)
    private static readonly Sprite.DrawMultipleData[] kRetreatBat_DmdsInverted = Remap(kRetreatBat_Dmds, new ushort[]
    {
        0x148b, 0x149b, 0x14a4, 0x1489, 0x14ac, 0x54ac, 0x148c, 0x548c, 0x1484, 0x5484, 0x14a2, 0x54a2, 0x14a0, 0x54a0, 0x148e, 0x548e, 0x14ae, 0x54ae,
    });

    private static Sprite.DrawMultipleData[] Remap(Sprite.DrawMultipleData[] d, ushort[] chars)
    {
        var r = (Sprite.DrawMultipleData[])d.Clone();
        for (int i = 0; i < r.Length; i++)
            r[i].char_flags = chars[i];
        return r;
    }

    private static readonly byte[] kRetreatBat_Offs = { 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 6, 6, 8, 10, 12, 10, 14, 14, 14, 14 };
    private static readonly byte[] kRetreatBat_Count = { 1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2, 2, 2, 4, 4, 4, 4 };

    public static void RetreatBat_Draw(int k)
    {
        oam_cur_ptr = 0x960;
        oam_ext_cur_ptr = 0xa78;
        int j = sprite_D[k] * 4 + sprite_graphics[k];
        Sprite.Sprite_DrawMultiple(k, GameHost.World.Inverted ? kRetreatBat_DmdsInverted : kRetreatBat_Dmds, kRetreatBat_Offs[j], kRetreatBat_Count[j]);
    }

    public static void Sprite_SpawnDummyDeathAnimation(int k)
    {
        int j = Sprite.Sprite_SpawnDynamically(k, 0xb, out SpriteSpawnInfo info);
        if (j >= 0)
        {
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_state[j] = 6;
            sprite_delay_main[j] = 15;
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x14);
            sprite_floor[j] = 2;
        }
    }

    public static void Sprite_MagicBat_SpawnLightning(int k)
    {
        ReadOnlySpan<sbyte> kSpawnMadderBolts_Xvel = [-8, -4, 4, 8];
        ReadOnlySpan<byte> kSpawnMadderBolts_St2 = [0, 0x11, 0x22, 0x33];
        for (int i = 0; i < 4; i++)
        {
            int j = Sprite.Sprite_SpawnDynamically(k, 0x3a, out SpriteSpawnInfo info);
            if (j >= 0)
            {
                Misc.SpriteSfx_QueueSfx3WithPan(k, 0x1);
                Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
                Sprite.Sprite_SetX(j, info.r0_x + 4);
                Sprite.Sprite_SetY(j, info.r2_y + 12 - sprite_z[k]);
                sprite_z[j] = 0;
                sprite_y_vel[j] = 24;
                sprite_head_dir[j] = 24;
                sprite_ignore_projectile[j] = 24;
                sprite_flags2[j] = 0x80;
                sprite_flags3[j] = 3;
                sprite_oam_flags[j] = 3;
                sprite_delay_main[j] = 32;
                sprite_graphics[j] = 2;
                int idx = sprite_G[k];
                sprite_x_vel[j] = (byte)kSpawnMadderBolts_Xvel[idx];
                sprite_subtype2[j] = kSpawnMadderBolts_St2[idx];
                sprite_floor[j] = 2;
                sprite_G[k]++;
            }
        }
    }

    public static void Sprite_Cukeman(int k)
    {
        if (sprite_head_dir[k] == 0) return;
        if (sprite_state[k] == 9 && (submodule_index | flag_unk1) == 0 &&
            (ushort)(cur_sprite_x - link_x_coord + 0x18) < 0x30 &&
            (ushort)(link_y_coord - cur_sprite_y + 0x20) < 0x30 &&
            Sprite.Sprite_PressedA(k))
        {
            dialogue_message_index = (ushort)(0x17a + (sprite_subtype[k]++ & 1));
            Sprite.Sprite_ShowMessageMinimal();
        }
        byte old = (byte)(sprite_oam_flags[k] & 0xf0);
        sprite_oam_flags[k] = (byte)(old | 8);
        Cukeman_Draw(k);
        sprite_oam_flags[k] = (byte)(old | 0xd);
        Sprite.Oam_AllocateFromRegionA(0x10);
    }

    // -----------------------------------------------------------------------
    // Cukeman_Draw (line 13725)
    // -----------------------------------------------------------------------
    private static readonly Sprite.DrawMultipleData[] kCukeman_Dmd = {
        new( 0, 0, 0x01f3, 0), new( 7, 0, 0x41f3, 0), new( 4, 7, 0x07e0, 0),
        new(-1, 2, 0x01f3, 0), new( 6, 1, 0x41f3, 0), new( 4, 8, 0x07e0, 0),
        new( 1, 1, 0x01f3, 0), new( 8, 2, 0x41f3, 0), new( 4, 8, 0x07e0, 0),
        new(-2, 0, 0x01f3, 0), new(10, 0, 0x41f3, 0), new( 4, 7, 0x07e0, 0),
        new( 0, 0, 0x01f3, 0), new( 8, 0, 0x41f3, 0), new( 4, 6, 0x07e0, 0),
        new(-5, 0, 0x01f3, 0), new(16, 0, 0x41f3, 0), new( 4, 8, 0x07e0, 0),
    };

    public static void Cukeman_Draw(int k)
    {
        Sprite.Sprite_DrawMultiple(k, kCukeman_Dmd, sprite_graphics[k] * 3, 3);
    }

    // -----------------------------------------------------------------------
    // BugNetKid_Draw (line 13192)
    // -----------------------------------------------------------------------
    private static readonly Sprite.DrawMultipleData[] kBugNetKid_Dmd = {
        new( 4,  0, 0x0027, 0), new( 0, -5, 0x000e, 2), new(-8,  6, 0x040a, 2),
        new( 8,  6, 0x440a, 2), new(-8, 14, 0x840a, 2), new( 8, 14, 0xc40a, 2),
        new( 0, -5, 0x000e, 2), new( 0, -5, 0x000e, 2), new(-8,  6, 0x040a, 2),
        new( 8,  6, 0x440a, 2), new(-8, 14, 0x840a, 2), new( 8, 14, 0xc40a, 2),
        new( 0, -5, 0x002e, 2), new( 0, -5, 0x002e, 2), new(-8,  7, 0x040a, 2),
        new( 8,  7, 0x440a, 2), new(-8, 14, 0x840a, 2), new( 8, 14, 0xc40a, 2),
    };

    public static void BugNetKid_Draw(int k)
    {
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kBugNetKid_Dmd, sprite_graphics[k] * 6, 6);
    }

    // -----------------------------------------------------------------------
    // Ancilla_TerminateSparkleObjects (line 12259)
    // -----------------------------------------------------------------------
    public static void Ancilla_TerminateSparkleObjects_Part3()
    {
        for (int i = 4; i >= 0; i--)
        {
            byte t = ancilla_type[i];
            if (t == 0x2a || t == 0x2b || t == 0x30 || t == 0x31 || t == 0x18 || t == 0x19 || t == 0xc)
                ancilla_type[i] = 0;
        }
    }

    // -----------------------------------------------------------------------
    // Pipe_ValidateEntry (line 12247)
    // -----------------------------------------------------------------------
    public static bool Pipe_ValidateEntry()
    {
        for (int k = 4; k >= 0; k--)
        {
            if (ancilla_type[k] == 0x31)
            {
                link_position_mode = 0;
                link_cant_change_direction = 0;
                ancilla_type[k] = 0;
                break;
            }
        }
        return ((link_state_bits & 0x80) | link_auxiliary_state) != 0;
    }

    // -----------------------------------------------------------------------
    // GetTileAttribute_ForSwitch - delegates to Sprite.GetTileAttribute
    // -----------------------------------------------------------------------
    private static byte GetTileAttribute_ForSwitch(byte floor, ushort x, ushort y)
    {
        return Sprite.GetTileAttribute(floor, ref x, y);
    }

    // -----------------------------------------------------------------------
    //  Chain Chomp
    // -----------------------------------------------------------------------

    static void Sprite_CA_ChainChomp(int k) {
        ChainChomp_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        Sprite_CheckDamageToAndFromLink(k);
        ChainChomp_HandleLeash(k);
        if (((k ^ frame_counter) & 3) == 0 && (sprite_x_vel[k] | sprite_y_vel[k]) != 0)
            sprite_D[k] = (byte)(Sprite_ConvertVelocityToAngle(sprite_x_vel[k], sprite_y_vel[k]) & 0xf);
        Sprite_MoveXYZ(k);
        sprite_z_vel[k] = (byte)(sprite_z_vel[k] - 2);
        if (sign8(sprite_z[k])) { sprite_z[k] = 0; sprite_z_vel[k] = 0; }
        Sprite_Get16BitCoords(k);
        ushort x = (ushort)(sprite_A[k] | sprite_B[k] << 8);
        ushort y = (ushort)(sprite_C[k] | sprite_G[k] << 8);
        sprite_anim_clock[k] = (byte)((ushort)(cur_sprite_x - x + 48) < 96 && (ushort)(cur_sprite_y - y + 48) < 96 ? 1 : 0);
        switch (sprite_ai_state[k]) {
        case 0:
            if (sprite_delay_main[k] == 0) {
                ReadOnlySpan<sbyte> kXvel = [0, 8, 11, 14, 16, 14, 11, 8, 0, -8, -11, -14, -16, -14, -11, -8];
                ReadOnlySpan<sbyte> kYvel = [-16, -14, -11, -8, 0, 8, 11, 14, 16, 14, 11, 8, 0, -9, -11, -14];
                if (++sprite_subtype2[k] == 4) {
                    sprite_subtype2[k] = 0;
                    sprite_ai_state[k] = 2;
                    int j = GetRandomNumber() & 15;
                    sprite_x_vel[k] = (byte)(kXvel[j] << 2);
                    sprite_y_vel[k] = (byte)(kYvel[j] << 2);
                    GetRandomNumber();
                    Sprite_ApplySpeedTowardsLink(k, 64);
                    Misc.SpriteSfx_QueueSfx3WithPan(k, 0x4);
                } else {
                    sprite_delay_main[k] = (byte)((GetRandomNumber() & 31) + 16);
                    int j = GetRandomNumber() & 15;
                    sprite_x_vel[k] = (byte)kXvel[j];
                    sprite_y_vel[k] = (byte)kYvel[j];
                    sprite_ai_state[k] = 1;
                }
            } else {
                sprite_x_vel[k] = 0;
                sprite_y_vel[k] = 0;
            }
            break;
        case 1:
            if (sprite_delay_main[k] == 0) { sprite_delay_main[k] = 32; sprite_ai_state[k] = 0; }
            if ((sprite_delay_main[k] & 15) == 0) ChainChomp_MoveChain(k);
            if (sprite_z[k] == 0) sprite_z_vel[k] = 16;
            if (sprite_anim_clock[k] == 0) {
                ushort cx = (ushort)(sprite_A[k] | sprite_B[k] << 8);
                ushort cy = (ushort)(sprite_C[k] | sprite_G[k] << 8);
                var pt = Sprite_ProjectSpeedTowardsLocation(k, cx, cy, 16);
                sprite_x_vel[k] = pt.x;
                sprite_y_vel[k] = pt.y;
                Sprite_MoveXY(k);
                sprite_delay_main[k] = 12;
            }
            break;
        case 2:
            if (sprite_anim_clock[k] == 0) {
                sprite_x_vel[k] = (byte)(-(sbyte)sprite_x_vel[k]);
                sprite_y_vel[k] = (byte)(-(sbyte)sprite_y_vel[k]);
                Sprite_MoveXY(k);
                sprite_x_vel[k] = sprite_y_vel[k] = 0;
                sprite_ai_state[k] = 3;
                sprite_delay_aux1[k] = 48;
            }
            ChainChomp_MoveChain(k); ChainChomp_MoveChain(k);
            break;
        case 3:
            if (sprite_delay_aux1[k] == 0) { sprite_ai_state[k] = 0; sprite_delay_main[k] = 48; }
            ChainChomp_MoveChain(k); ChainChomp_MoveChain(k);
            break;
        }
    }

    static readonly byte[] kChainChomp_Muls = {205, 154, 102, 51, 8, 0xbd}; // wtf
    static void ChainChomp_MoveChain(int k) {  // 9dc02a
        ushort x = (ushort)(sprite_A[k] | sprite_B[k] << 8);
        ushort y = (ushort)(sprite_C[k] | sprite_G[k] << 8);
        int pos = k * 8;
        ushort x2 = (ushort)(SpriteTrails.ChainX(pos) - x);
        ushort y2 = (ushort)(SpriteTrails.ChainY(pos) - y);
        pos++;
        for (int i = 5; i >= 0; i--) {
            ushort x3 = (ushort)(x + ChainChomp_OneMult((byte)x2, kChainChomp_Muls[(pos & 7) - 1]));
            ushort y3 = (ushort)(y + ChainChomp_OneMult((byte)y2, kChainChomp_Muls[(pos & 7) - 1]));
            if (SpriteTrails.ChainX(pos) - x3 != 0)
                SpriteTrails.ChainX(pos) += (ushort)(sign16((ushort)(SpriteTrails.ChainX(pos) - x3)) ? 1 : -1);
            if (SpriteTrails.ChainY(pos) - y3 != 0)
                SpriteTrails.ChainY(pos) += (ushort)(sign16((ushort)(SpriteTrails.ChainY(pos) - y3)) ? 1 : -1);
            pos++;
        }
        // sprite_main.c:1514 helper (owned by sprA group; local copy)
        static int ChainChomp_OneMult(byte a, byte b) {
            byte at = sign8(a) ? (byte)-a : a;
            byte prod = (byte)(at * b >> 8);
            return sign8(a) ? ~prod : prod;
        }
    }

    static void ChainChomp_HandleLeash(int k) {
        int pos = k * 8;
        SpriteTrails.ChainX(pos) = cur_sprite_x;
        SpriteTrails.ChainY(pos) = cur_sprite_y;
        for (int i = 0; i < 6; i++, pos++) {
            int dx = (short)(SpriteTrails.ChainX(pos) - SpriteTrails.ChainX(pos + 1));
            if (dx >= 8) SpriteTrails.ChainX(pos + 1) = (ushort)(SpriteTrails.ChainX(pos) - 8);
            else if (dx <= -8) SpriteTrails.ChainX(pos + 1) = (ushort)(SpriteTrails.ChainX(pos) + 8);
            int dy = (short)(SpriteTrails.ChainY(pos) - SpriteTrails.ChainY(pos + 1));
            if (dy >= 8) SpriteTrails.ChainY(pos + 1) = (ushort)(SpriteTrails.ChainY(pos) - 8);
            else if (dy <= -8) SpriteTrails.ChainY(pos + 1) = (ushort)(SpriteTrails.ChainY(pos) + 8);
        }
    }

    static readonly byte[] kChainChomp_Gfx = {0, 1, 2, 3, 3, 3, 2, 1, 0, 0, 0, 4, 4, 4, 0, 0};
    static readonly byte[] kChainChomp_OamFlags = {0x40, 0x40, 0x40, 0x40, 0, 0, 0, 0, 0, 0, 0, 0, 0x40, 0x40, 0x40, 0x40};
    static void ChainChomp_Draw(int k) {  // 9dc192
        int j = sprite_D[k];
        sprite_graphics[k] = kChainChomp_Gfx[j];
        sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & 0x3f | kChainChomp_OamFlags[j]);
        SpriteDraw_SingleLarge(k);
        int oam = Oam.GetOamCurPtr() + 1 * 4;
        byte flags = (byte)(sprite_oam_flags[k] ^ sprite_obj_prio[k]);
        int r8 = (sprite_delay_aux1[k] & 1) + 4;
        int pos = k * 8;
        for (int i = 5; i >= 0; i--, pos++, oam += 4) {
            Oam.SetOamHelper0(oam,
                          (ushort)(SpriteTrails.ChainX(pos) + r8 - BG2HOFS_copy2),
                          (ushort)(SpriteTrails.ChainY(pos) + r8 - BG2VOFS_copy2),
                          0x8b,
                          (byte)(flags & 0xf0 | 0xd), 0);
        }
    }

    // -----------------------------------------------------------------------
    //  Tektite
    // -----------------------------------------------------------------------

    static void Sprite_C9_Tektite(int k) {
        int j = sprite_anim_clock[k];
        if (j != 0) { sprite_ignore_projectile[k] = (byte)j; sprite_obj_prio[k] = 0x30; }
        switch (j) {
        case 0: Sprite_Tektite(k); break;
        case 1: Sprite_PhantomGanon(k); break;
        case 2: Sprite_GanonTrident(k); break;
        case 3: Sprite_SpiralFireBat(k); break;
        case 4: Sprite_FireBat_Launched(k); break;
        case 5: Sprite_FireBat_Trailer(k); break;
        }
    }

    static void Sprite_Tektite(int k) {
        if (sprite_delay_aux1[k] != 0) sprite_graphics[k] = 0;
        Tektite_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        if (Sprite_ReturnIfRecoiling(k)) return;
        Sprite_CheckDamageToAndFromLink(k);
        Sprite_MoveXYZ(k);
        Sprite_BounceFromTileCollision(k);
        sprite_z_vel[k] = (byte)(sprite_z_vel[k] - 1);
        if (sign8(sprite_z[k])) { sprite_z[k] = 0; sprite_z_vel[k] = 0; }
        switch (sprite_ai_state[k]) {
        case 0: {
            ReadOnlySpan<byte> kDir = [3, 2, 1, 0];
            ReadOnlySpan<sbyte> kXvel = [16, -16, 16, -16];
            ReadOnlySpan<sbyte> kYvel = [16, 16, -16, -16];
            PointU8 pt;
            int j = Sprite_DirectionToFaceLink(k, out pt);
            if ((byte)(pt.x + 40) < 80 && (byte)(pt.y + 40) < 80 && player_oam_y_offset != 0x80 &&
                (sprite_z[k] | sprite_pause[k]) == 0 && link_is_on_lower_level == sprite_floor[k] &&
                j != kDir[link_direction_facing >> 1]) {
                var pp = Sprite_ProjectSpeedTowardsLink(k, 32);
                sprite_x_vel[k] = (byte)(-pp.x);
                sprite_y_vel[k] = (byte)(-pp.y);
                sprite_z_vel[k] = 16;
                sprite_ai_state[k] = 1;
                return;
            }
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k]++;
                sprite_B[k]++;
                if (sprite_B[k] == 4) {
                    sprite_B[k] = 0;
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = (byte)((GetRandomNumber() & 63) + 48);
                    sprite_z_vel[k] = 12;
                    j = Sprite_IsBelowLink(k).a * 2 + Sprite_IsRightOfLink(k).a;
                } else {
                    sprite_z_vel[k] = (byte)((GetRandomNumber() & 7) + 24);
                    j = GetRandomNumber() & 3;
                }
                sprite_x_vel[k] = (byte)kXvel[j];
                sprite_y_vel[k] = (byte)kYvel[j];
            } else {
                sprite_graphics[k] = (byte)(sprite_delay_main[k] >> 4 & 1);
            }
            break;
        }
        case 1:
            if (sprite_z[k] == 0) goto reset_state;
            sprite_graphics[k] = 2;
            break;
        case 2:
            if (sprite_delay_main[k] == 0) goto reset_state;
            if (sprite_z[k] == 0) {
                sprite_z_vel[k] = 12;
                sprite_z[k]++;
                sprite_delay_aux1[k] = 8;
            }
            sprite_graphics[k] = 2;
            break;
        }
        return;
    reset_state:
        sprite_ai_state[k] = 0;
        sprite_delay_main[k] = (byte)((GetRandomNumber() & 63) + 72);
        sprite_y_vel[k] = 0;
        sprite_x_vel[k] = 0;
    }

    static readonly DrawMultipleData[] kTektite_Dmd = {
        new(-8, 0, 0x00c8, 2),
        new( 8, 0, 0x40c8, 2),
        new(-8, 0, 0x00ca, 2),
        new( 8, 0, 0x40ca, 2),
        new(-8, 0, 0x00ea, 2),
        new( 8, 0, 0x40ea, 2),
    };
    static void Tektite_Draw(int k) {  // 9dc3f5
        PrepOamCoordsRet info = default;
        Sprite_DrawMultiple(k, kTektite_Dmd, sprite_graphics[k] * 2, 2, ref info);
        SpriteDraw_Shadow(k, ref info);
    }

    // -----------------------------------------------------------------------
    //  Pokey / Hokbok
    // -----------------------------------------------------------------------

    static void Sprite_C7_Pokey(int k) {
        if (sprite_C[k] != 0) {
            SpriteDraw_SingleLarge(k);
            if (Sprite_ReturnIfInactive(k)) return;
            Sprite_CheckDamageToAndFromLink(k);
            Sprite_MoveXYZ(k);
            sprite_z_vel[k] = (byte)(sprite_z_vel[k] - 2);
            if (sign8(sprite_z[k])) { sprite_z_vel[k] = 16; sprite_z[k] = 0; }
            if (Sprite_BounceFromTileCollision(k) != 0)
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x21);
            if (sprite_G[k] >= 3) {
                sprite_state[k] = 6;
                sprite_delay_main[k] = 10;
                sprite_flags5[k] = 0;
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x1e);
            }
            return;
        }
        Hokbok_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        if (sprite_A[k] != 0 && sprite_F[k] == 15) {
            sprite_F[k] = 6;
            sprite_z[k] = (byte)(sprite_z[k] + sprite_B[k]);
            if (--sprite_A[k] == 0) sprite_health[k] = 17;
            sprite_x_vel[k] = (byte)(sprite_x_vel[k] + (sign8(sprite_x_vel[k]) ? -4 : 4));
            sprite_y_vel[k] = (byte)(sprite_y_vel[k] + (sign8(sprite_y_vel[k]) ? -4 : 4));
            int j = Sprite_SpawnDynamically(k, 0xc7, out var info);
            if (j >= 0) {
                Sprite_SetSpawnedCoordinates(j, ref info);
                sprite_C[j] = 1;
                sprite_health[j] = 1;
                sprite_x_vel[j] = sprite_x_recoil[k];
                sprite_y_vel[j] = sprite_y_recoil[k];
                sprite_defl_bits[j] = 64;
            }
        }
        if (Sprite_ReturnIfRecoiling(k)) return;
        Sprite_CheckDamageToAndFromLink(k);
        switch (sprite_ai_state[k]) {
        case 0:
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k] = 1;
                sprite_z_vel[k] = 16;
            } else {
                ReadOnlySpan<byte> kHokbok_B = [8, 7, 6, 5, 4, 5, 6, 7];
                sprite_B[k] = kHokbok_B[sprite_delay_main[k] >> 1];
            }
            break;
        case 1:
            Sprite_MoveXYZ(k);
            sprite_z_vel[k] = (byte)(sprite_z_vel[k] - 2);
            if (sign8(sprite_z[k])) {
                sprite_z[k] = 0;
                sprite_ai_state[k] = 0;
                sprite_delay_main[k] = 15;
            }
            Sprite_BounceFromTileCollision(k);
            break;
        }
    }

    static void Hokbok_Draw(int k) {  // 9dc77d
        PrepOamCoordsRet info = default;
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr() + 3 * 4;
        int d = sprite_B[k];
        ushort y = info.y;
        for (int i = sprite_A[k]; i >= 0; i--, oam -= 4) {
            Oam.SetOamHelper0(oam, info.x, y,
                          (byte)(((i == 0) ? 0xa2 : 0xa0) - ((d < 7) ? 0x20 : 0)), info.flags, 2);
            y -= (ushort)d;
        }
        SpriteDraw_Shadow(k, ref info);
    }

    // -----------------------------------------------------------------------
    //  Medusa
    // -----------------------------------------------------------------------

    static void Sprite_C5_Medusa(int k) {
        var info = new Sprite.PrepOamCoordsRet();
        Sprite_PrepOamCoord(k, ref info);
        if (player_is_indoors == 0) {
            sprite_x_vel[k] = 255;
            sprite_subtype[k] = 255;
            if (Sprite_CheckTileCollision(k) == 0) return;
            if (Sprite_ReturnIfInactive(k)) return;
            sprite_type[k] = 0x19;
            SpritePrep_LoadProperties(k);
            sprite_E[k]++;
            sprite_x_lo[k] = (byte)(sprite_x_lo[k] + 8);
            sprite_y_lo[k] = (byte)(sprite_y_lo[k] - 8);
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x19);
            sprite_defl_bits[k] = 0x80;
        } else {
            if (Sprite_ReturnIfInactive(k)) return;
            sprite_subtype2[k]++;
            if ((ParallelWorlds.On ? ParallelWorlds.MedusaShoots(k) : (sprite_subtype2[k] & 0x7f) == 0) && sprite_floor[k] == link_is_on_lower_level) {
                int j = Sprite_SpawnFireball(k);
                if (j >= 0) {
                    sprite_defl_bits[j] |= 8;
                    sprite_bump_damage[j] = 4;
                }
            }
        }
    }

    // -----------------------------------------------------------------------
    //  Thief
    // -----------------------------------------------------------------------

    static void Sprite_C4_Thief(int k) {
        Thief_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        if (Sprite_ReturnIfRecoiling(k)) return;
        Sprite_CheckDamageFromLink(k);
        if (sprite_ai_state[k] != 3) {
            int j = Sprite_DirectionToFaceLink(k, out _);
            sprite_head_dir[k] = (byte)j;
            if ((j ^ sprite_D[k]) == 1) sprite_D[k] = (byte)j;
        }
        switch (sprite_ai_state[k]) {
        case 0:
            Thief_CheckCollisionWithLink(k);
            if (sprite_delay_main[k] == 0) {
                if ((ushort)(link_x_coord - cur_sprite_x + 0x50) < 0xa0 &&
                    (ushort)(link_y_coord - cur_sprite_y + 0x50) < 0xa0) {
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 16;
                }
            }
            sprite_graphics[k] = kThief_Gfx[sprite_D[k]];
            break;
        case 1:
            Thief_CheckCollisionWithLink(k);
            sprite_D[k] = sprite_head_dir[k] = (byte)Sprite_DirectionToFaceLink(k, out _);
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k] = 2;
                sprite_delay_main[k] = 32;
            }
            goto thief_common;
        case 2:
            Sprite_ApplySpeedTowardsLink(k, 18);
            if (sprite_wallcoll[k] == 0) Sprite_MoveXY(k);
            Sprite_CheckTileCollision(k);
            if (sprite_delay_main[k] == 0) {
                if ((ushort)(link_x_coord - cur_sprite_x + 0x50) >= 0xa0 ||
                    (ushort)(link_y_coord - cur_sprite_y + 0x50) >= 0xa0) {
                    sprite_ai_state[k] = 0;
                    sprite_delay_main[k] = 128;
                }
            }
            if (Sprite_CheckDamageToLink(k)) {
                sprite_ai_state[k]++;
                sprite_delay_main[k] = 32;
                Thief_SpillItems(k);
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0xb);
            }
            goto thief_common;
        case 3:
            Thief_CheckCollisionWithLink(k);
            int jj = Thief_ScanForBooty(k);
            if (sprite_delay_main[k] == 0) {
                sprite_graphics[k] = kThief_Gfx[4 + sprite_D[k] + (++sprite_subtype2[k] & 4)];
                if (sprite_wallcoll[k] == 0) Sprite_MoveXY(k);
                Sprite_CheckTileCollision(k);
                sprite_D[k] = sprite_head_dir[k];
            }
            if (((k ^ frame_counter) & 3) == 0)
                sprite_head_dir[k] = (byte)Sprite_DirectionToFaceLocation(k, Sprite_GetX(jj), Sprite_GetY(jj));
            break;
        default:
            return;
        }
        return;
    thief_common:
        if ((frame_counter & 31) == 0)
            sprite_D[k] = sprite_head_dir[k];
        sprite_graphics[k] = kThief_Gfx[4 + sprite_D[k] + (++sprite_subtype2[k] & 4)];
    }

    static byte Thief_ScanForBooty(int k) {
        for (int j = ExtSpriteSlots.Last; j >= 0; j--) {   // port: the game's sprites of the extra slots too (15 with none), not a mod's own
            if (sprite_state[j] != 0 && (sprite_type[j] == 0xdc || sprite_type[j] == 0xe1 || sprite_type[j] == 0xd9) && !ExtSpriteSlots.IsMods(j)) {
                Thief_TargetBooty(k, j);
                return (byte)j;
            }
        }
        sprite_ai_state[k] = 0;
        sprite_delay_main[k] = 64;
        return 0xff;
    }

    static void Thief_TargetBooty(int k, int j) {
        if (((k ^ frame_counter) & 3) == 0) {
            var pt = Sprite_ProjectSpeedTowardsLocation(k, Sprite_GetX(j), Sprite_GetY(j), 19);
            sprite_x_vel[k] = pt.x;
            sprite_y_vel[k] = pt.y;
        }
        for (j = ExtSpriteSlots.Last; j >= 0; j--) {   // port: the game's sprites of the extra slots too (15 with none), not a mod's own
            if (((j ^ frame_counter) & 3 | sprite_delay_aux4[j]) == 0 && sprite_state[j] != 0 && !ExtSpriteSlots.IsMods(j) &&
                (sprite_type[j] == 0xdc || sprite_type[j] == 0xe1 || sprite_type[j] == 0xd9)) {
                Thief_GrabBooty(k, j);
            }
        }
    }

    static void Thief_GrabBooty(int k, int j) {
        if ((ushort)(Sprite_GetX(j) - cur_sprite_x + 8) < 16 &&
            (ushort)(Sprite_GetY(j) - cur_sprite_y + 12) < 24) {
            sprite_state[j] = 0;
            int t = sprite_type[j] - 0xd8;
            Misc.SpriteSfx_QueueSfx3WithPan(t, Sprite.kAbsorptionSfx[t]);
            sprite_delay_main[k] = 14;
        }
    }

    static void Thief_CheckCollisionWithLink(int k) {
        if (Sprite_CheckDamageToLink_same_layer(k)) {
            SpriteAim.End();   // port: mods, away from Link
            var pt = Sprite_ProjectSpeedTowardsLink(k, 32);
            link_actual_vel_y = pt.y;
            sprite_y_recoil[k] = (byte)(pt.y ^ 0xff);
            link_actual_vel_x = pt.x;
            sprite_x_recoil[k] = (byte)(pt.x ^ 0xff);
            link_incapacitated_timer = 4;
            sprite_F[k] = 12;
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0xb);
        }
    }

    static void Thief_SpillItems(int k) {
        ReadOnlySpan<byte> kItems = [0xd9, 0xe1, 0xdc, 0xd9];
        ReadOnlySpan<sbyte> kXvel = [0, 24, 24, 0, -24, -24];
        ReadOnlySpan<sbyte> kYvel = [-32, -16, 16, 32, 16, -16];
        tmp_counter = 5;
        do {
            byte_7E0FB6 = (byte)(GetRandomNumber() & 3);
            int j;
            if (byte_7E0FB6 == 1) j = GameHost.Items.ArrowRupees != 0 ? 0 : link_num_arrows;   // port: Game.ItemFunctions, no arrows but rupees
            else if (byte_7E0FB6 == 2) j = link_item_bombs;
            else j = link_rupees_goal;
            if (j == 0) return;
            j = Sprite_SpawnDynamicallyEx(k, kItems[byte_7E0FB6], out var info, 7);
            if (j < 0) return;
            if (byte_7E0FB6 == 1) link_num_arrows--;
            else if (byte_7E0FB6 == 2) link_item_bombs--;
            else link_rupees_goal--;
            Sprite_SetX(j, SpriteAim.LinkX);
            Sprite_SetY(j, SpriteAim.LinkY);
            sprite_z_vel[j] = 0x18;
            sprite_x_vel[j] = (byte)kXvel[tmp_counter];
            sprite_y_vel[j] = (byte)kYvel[tmp_counter];
            sprite_delay_aux4[j] = 32;
            sprite_head_dir[j] = 1;
            sprite_stunned[j] = 255;
        } while (!sign8(--tmp_counter));
    }

    static readonly DrawMultipleData[] kThief_Dmd = {
        new(0, -6, 0x0000, 2), new(0, 0, 0x0006, 2),
        new(0, -6, 0x0000, 2), new(0, 0, 0x4006, 2),
        new(0, -6, 0x0000, 2), new(0, 0, 0x0020, 2),
        new(0, -7, 0x0004, 2), new(0, 0, 0x0022, 2),
        new(0, -7, 0x0004, 2), new(0, 0, 0x4022, 2),
        new(0, -7, 0x0004, 2), new(0, 0, 0x0024, 2),
        new(0, -8, 0x0002, 2), new(0, 0, 0x000a, 2),
        new(0, -7, 0x0002, 2), new(0, 0, 0x000e, 2),
        new(0, -7, 0x0002, 2), new(0, 0, 0x000a, 2),
        new(0, -8, 0x4002, 2), new(0, 0, 0x400a, 2),
        new(0, -7, 0x4002, 2), new(0, 0, 0x400e, 2),
        new(0, -7, 0x4002, 2), new(0, 0, 0x400a, 2),
    };
    static readonly byte[] kThief_DrawChar = {2, 2, 0, 4};
    static readonly byte[] kThief_DrawFlags = {0x40, 0, 0, 0};
    static void Thief_Draw(int k) {  // 9dcc9e
        PrepOamCoordsRet info = default;
        Sprite_DrawMultiple(k, kThief_Dmd, sprite_graphics[k] * 2, 2, ref info);
        if (sprite_pause[k] == 0) {
            int oam = Oam.GetOamCurPtr();
            int j = sprite_head_dir[k];
            g_ram[oam + 2] = kThief_DrawChar[j];
            g_ram[oam + 3] = (byte)((g_ram[oam + 3] & ~0x40) | kThief_DrawFlags[j]);
            SpriteDraw_Shadow(k, ref info);
        }
    }

    // -----------------------------------------------------------------------
    //  Gibo
    // -----------------------------------------------------------------------

    static void Sprite_C3_Gibo(int k) {
        if (sprite_B[k] != 0) {
            SpriteDraw_SingleLarge(k);
            if (Sprite_ReturnIfInactive(k)) return;
            Sprite_CheckDamageToAndFromLink(k);
            sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & 0x3f | kGibo_OamFlags[++sprite_subtype2[k] >> 2 & 3]);
            if (sprite_delay_main[k] != 0) {
                Sprite_MoveXY(k);
                Sprite_BounceFromTileCollision(k);
            }
            return;
        }
        Gibo_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        sprite_anim_clock[k]++;
        int j = sprite_head_dir[k];
        if (sprite_state[j] == 6) {
            sprite_state[k] = sprite_state[j];
            sprite_delay_main[k] = sprite_delay_main[j];
            sprite_flags2[k] = (byte)(sprite_flags2[k] + 4);
            return;
        }
        sprite_subtype2[k] = (byte)(frame_counter >> 3 & 3);
        if ((frame_counter & 63) == 0)
            sprite_D[k] = (byte)(Sprite_IsRightOfLink(k).a << 2);
        Sprite_CheckDamageToLink(k);
        switch (sprite_ai_state[k]) {
        case 0:
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k]++;
                sprite_delay_main[k] = 48;
                sprite_A[k]++;
                int jj = Sprite_SpawnDynamically(k, 0xc3, out var info);
                if (jj >= 0) {
                    ReadOnlySpan<sbyte> kXvel = [16, 16, 0, -16, -16, -16, 0, 16];
                    ReadOnlySpan<sbyte> kYvel = [0, 0, 16, -16, 16, 16, -16, -16];
                    Sprite_SetSpawnedCoordinates(jj, ref info);
                    sprite_head_dir[k] = (byte)jj;
                    sprite_flags2[jj] = 1;
                    sprite_B[jj] = 1;
                    sprite_flags3[jj] = 16;
                    sprite_health[jj] = sprite_G[k];
                    sprite_oam_flags[jj] = 7;
                    sprite_delay_main[jj] = 48;
                    int i;
                    if (++sprite_C[k] == 3) {
                        sprite_C[k] = 0;
                        i = Sprite_DirectionToFaceLink(k, out _);
                    } else {
                        i = GetRandomNumber() & 7;
                    }
                    sprite_x_vel[jj] = (byte)kXvel[i];
                    sprite_y_vel[jj] = (byte)kYvel[i];
                }
            } else if (sprite_delay_main[k] == 32) {
                sprite_delay_aux1[k] = 32;
            }
            break;
        case 1:
            if (sprite_delay_main[k] == 0) sprite_ai_state[k]++;
            break;
        case 2:
            if (((k ^ frame_counter) & 3) == 0) {
                ushort x = Sprite_GetX(j); ushort y = Sprite_GetY(j);
                if ((ushort)(cur_sprite_x - x + 2) < 4 && (ushort)(cur_sprite_y - y + 2) < 4) {
                    j = sprite_head_dir[k];
                    sprite_state[j] = 0;
                    sprite_A[k] = 0;
                    sprite_ai_state[k] = 0;
                    sprite_G[k] = sprite_health[j];
                    sprite_delay_main[k] = (byte)((GetRandomNumber() & 31) + 32);
                    return;
                }
                var pt = Sprite_ProjectSpeedTowardsLocation(k, x, y, 16);
                sprite_x_vel[k] = pt.x;
                sprite_y_vel[k] = pt.y;
            }
            Sprite_MoveXY(k);
            break;
        }
    }

    static readonly DrawMultipleData[] kGibo_Dmd = {
        new( 4, -4, 0x408a, 2),
        new(-4, -4, 0x408f, 0),
        new(12, 12, 0x408e, 0),
        new(-4,  4, 0x408c, 2),
        new( 4, -4, 0x40aa, 2),
        new(-4, -4, 0x409f, 0),
        new(12, 12, 0x409e, 0),
        new(-4,  4, 0x40ac, 2),
        new( 3, -3, 0x40aa, 2),
        new(-3, -3, 0x409f, 0),
        new(11, 11, 0x409e, 0),
        new(-3,  3, 0x40ac, 2),
        new( 3, -3, 0x408a, 2),
        new(-3, -3, 0x408f, 0),
        new(11, 11, 0x408e, 0),
        new(-3,  3, 0x408c, 2),
        new(-3, -4, 0x008a, 2),
        new(13, -4, 0x008f, 0),
        new(-3, 12, 0x008e, 0),
        new( 5,  4, 0x008c, 2),
        new(-3, -4, 0x00aa, 2),
        new(13, -4, 0x009f, 0),
        new(-3, 12, 0x009e, 0),
        new( 5,  4, 0x00ac, 2),
        new(-2, -3, 0x00aa, 2),
        new(12, -3, 0x009f, 0),
        new(-2, 11, 0x009e, 0),
        new( 4,  3, 0x00ac, 2),
        new(-2, -3, 0x008a, 2),
        new(12, -3, 0x008f, 0),
        new(-2, 11, 0x008e, 0),
        new( 4,  3, 0x008c, 2),
    };
    static void Gibo_Draw(int k) {  // 9dcf5e
        if (sprite_A[k] == 0) {
            byte bak0 = sprite_flags2[k];
            sprite_flags2[k] = 1;
            byte bak1 = sprite_oam_flags[k];
            sprite_oam_flags[k] = (byte)(kGibo_OamFlags[sprite_anim_clock[k] >> 2 & 3] |
                                  kGibo_OamFlags2[sprite_delay_aux1[k] >> 2 & 1]);
            SpriteDraw_SingleLarge(k);
            sprite_oam_flags[k] = bak1;
            sprite_flags2[k] = bak0;
        }
        oam_cur_ptr += 8;
        oam_ext_cur_ptr += 2;
        Sprite_DrawMultiple(k, kGibo_Dmd, (sprite_subtype2[k] + sprite_D[k]) * 4, 4);
    }

    // -----------------------------------------------------------------------
    //  Stalfos / Zazak
    // -----------------------------------------------------------------------

    static void Sprite_A7_Stalfos(int k) {
        if (sprite_A[k] != 0) { Sprite_StalfosBone(k); return; }
        if (sprite_E[k] == 0) { Stalfos_Skellington(k); return; }
        if (sprite_delay_main[k] == 0) {
            sprite_x_vel[k] = 1;
            sprite_y_vel[k] = 1;
            if (Sprite_CheckTileCollision(k) != 0) { sprite_state[k] = 0; return; }
            sprite_E[k] = 0;
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x15);
            Sprite_SpawnPoofGarnish(k);
            sprite_delay_aux2[k] = 8;
            sprite_delay_main[k] = 64;
            sprite_y_vel[k] = 0;
            sprite_x_vel[k] = 0;
        }
        var info = new Sprite.PrepOamCoordsRet();
        Sprite_PrepOamCoord(k, ref info);
    }

    static readonly byte[] kStalfos_AnimState2 = {8, 9, 10, 11};
    static readonly byte[] kStalfos_CheckDir = {3, 2, 1, 0};
    static void Stalfos_Skellington(int k) {  // 9e90b5
        if (sprite_state[k] == 9 &&
            (ushort)(link_x_coord - cur_sprite_x + 40) < 80 &&
            (ushort)(link_y_coord - cur_sprite_y + 48) < 80 &&
            player_oam_y_offset != 0x80 &&
            (sprite_z[k] | sprite_pause[k]) == 0 &&
            sprite_floor[k] == link_is_on_lower_level) {
            byte dir = Sprite_DirectionToFaceLink(k);
            bool if_1;
            if (link_is_running == 0 && button_b_frames >= 0x90)
                if_1 = true;  // goto if_1
            else if (link_is_running == 0 && !sign8((byte)(button_b_frames - 9)))
                if_1 = false;  // goto endif_1
            else
                if_1 = dir != kStalfos_CheckDir[link_direction_facing >> 1];
            if (if_1) {
                sprite_D[k] = dir;
                ProjectSpeedRet pt = Sprite_ProjectSpeedTowardsLink(k, 32);
                sprite_x_vel[k] = (byte)-pt.x;
                sprite_y_vel[k] = (byte)-pt.y;
                sprite_z_vel[k] = 32;
                Misc.SpriteSfx_QueueSfx3WithPan(k, 0x13);
                sprite_z[k]++;
            }
        }
        // endif_1:
        if (sprite_z[k] == 0) {
            Sprite_Zazak_Main(k);
            return;
        }
        sprite_graphics[k] = kStalfos_AnimState2[sprite_D[k]];
        Stalfos_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        if (sprite_F[k] != 0)
            sprite_z_vel[k] = 0;
        if (Sprite_ReturnIfRecoiling(k))
            return;
        Sprite_CheckDamageToAndFromLink(k);
        byte t = Sprite_CheckTileCollision(k);
        if ((t & 3) != 0)
            sprite_x_vel[k] = 0;
        if ((t & 12) != 0)
            sprite_y_vel[k] = 0;
        Sprite_MoveXYZ(k);
        sprite_z_vel[k] -= 2;
        if (sign8((byte)(sprite_z[k] - 1))) {
            sprite_z[k] = 0;
            Sprite_ZeroVelocity_XY(k);
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x21);
            if (sprite_subtype[k] != 0) {
                sprite_delay_aux3[k] = 16;
                sprite_subtype2[k] = 0;
            }
        }
    }

    static readonly byte[] kStalfos_AnimState1 = {6, 4, 0, 2, 7, 5, 1, 3};
    static readonly byte[] kStalfos_Delay = {16, 32, 64, 32};
    static void Sprite_Zazak_Main(int k) {  // 9e919f
        if (sprite_B[k] != 0) {
            FirePhlegm_Draw(k);
            if (Sprite_ReturnIfInactive(k))
                return;
            sprite_graphics[k] = (byte)(frame_counter >> 1 & 1);
            Sprite_CheckDamageToLink(k);
            Sprite_MoveXY(k);
            if (Sprite_CheckTileCollision(k) != 0) {
                sprite_state[k] = 0;
                Sprite_PlaceRupulseSpark_2(k);
            }
            return;
        }
        int t = sprite_delay_aux3[k];
        if (t != 0) {
            sprite_ai_state[k] = 0;
            sprite_delay_main[k] = 32;
            Sprite_ZeroVelocity_XY(k);
            sprite_head_dir[k] = Sprite_DirectionToFaceLink(k);
        }
        if (t == 1) {
            Stalfos_ThrowBone(k);
            sprite_subtype2[k] = 1;
        }
        sprite_graphics[k] = kStalfos_AnimState1[(sprite_subtype2[k] & 1) * 4 + sprite_D[k]];
        if (sprite_type[k] == 0xa7)
            Stalfos_Draw(k);
        else
            Zazak_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        if (Sprite_ReturnIfRecoiling(k))
            return;
        Sprite_CheckDamageToAndFromLink(k);
        Sprite_MoveXY(k);
        Sprite_CheckTileCollision(k);
        switch (sprite_ai_state[k]) {
        case 0:  // walk then track head
            if (sprite_delay_main[k] == 0) {
                sprite_delay_main[k] = kStalfos_Delay[GetRandomNumber() & 3];
                sprite_ai_state[k] = 1;
                int j = sprite_head_dir[k];
                sprite_D[k] = (byte)j;
                sprite_x_vel[k] = (byte)kFluteBoyAnimal_Xvel[j];
                sprite_y_vel[k] = (byte)kZazak_Yvel[j];
            }
            break;
        case 1:  // halt and change dir
            if (sprite_wallcoll[k] != 0) {
                sprite_delay_main[k] = 16;
            } else {
                if (sprite_delay_main[k] != 0) {
                    if (sign8(--sprite_G[k])) {
                        sprite_G[k] = 11;
                        sprite_subtype2[k]++;
                    }
                    return;
                } else if (sprite_type[k] == 0xa6 &&
                           sprite_D[k] == Sprite_DirectionToFaceLink(k) &&
                           sprite_floor[k] == link_is_on_lower_level) {
                    sprite_ai_state[k] = 2;
                    sprite_delay_main[k] = 48;
                    sprite_delay_aux1[k] = 48;
                    sprite_y_vel[k] = sprite_x_vel[k] = 0;
                    return;
                }
                sprite_delay_main[k] = 32;
            }
            sprite_head_dir[k] = kZazak_Dir2[sprite_D[k] * 2 + (GetRandomNumber() & 1)];
            sprite_ai_state[k] = 0;
            if (++sprite_C[k] == 4) {
                sprite_C[k] = 0;
                sprite_head_dir[k] = Sprite_DirectionToFaceLink(k);
                sprite_delay_main[k] = 24;
            }
            sprite_y_vel[k] = sprite_x_vel[k] = 0;
            break;
        case 2:  // shoot
            if (sprite_delay_main[k] == 0)
                sprite_ai_state[k] = 0;
            else if (sprite_delay_main[k] == 24)
                Sprite_SpawnFirePhlegm(k);
            break;
        }
    }

    static void Sprite_StalfosBone(int k) {
        StalfosBone_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        Sprite_CheckDamageToLink(k);
        sprite_subtype2[k]++;
        Sprite_MoveXY(k);
        if (sprite_delay_main[k] == 0 && Sprite_CheckTileCollision(k) != 0) {
            sprite_state[k] = 0;
            Sprite_PlaceWeaponTink(k);
        }
    }

    static void StalfosBone_Draw(int k) {
        DrawMultipleData[] kDmd = {
            new(-4, -2, 0x802f, 0), new(4, 2, 0x402f, 0),
            new(-4, 2, 0x002f, 0), new(4, -2, 0xc02f, 0),
            new(2, -4, 0x403f, 0), new(-2, 4, 0x803f, 0),
            new(-2, -4, 0x003f, 0), new(2, 4, 0xc03f, 0),
        };
        Sprite_DrawMultiple(k, kDmd, (sprite_subtype2[k] >> 2 & 3) * 2, 2);
    }

    static void FirePhlegm_Draw(int k) {
        DrawMultipleData[] kDmd = {
            new(0, 0, 0x00c3, 0), new(-8, 0, 0x00c2, 0),
            new(0, 0, 0x80c3, 0), new(-8, 0, 0x80c2, 0),
            new(0, 0, 0x40c3, 0), new(8, 0, 0x40c2, 0),
            new(0, 0, 0xc0c3, 0), new(8, 0, 0xc0c2, 0),
            new(0, 0, 0x00d4, 0), new(0, -8, 0x00d3, 0),
            new(0, 0, 0x40d4, 0), new(0, -8, 0x40d3, 0),
            new(0, 0, 0x80d4, 0), new(0, 8, 0x80d3, 0),
            new(0, 0, 0xc0d4, 0), new(0, 8, 0xc0d3, 0),
        };
        Sprite_DrawMultiple(k, kDmd, sprite_D[k] * 4 + sprite_graphics[k] * 2, 2);
    }

    static readonly byte[] kStalfos_Char = { 2, 2, 0, 4 };
    static readonly byte[] kStalfos_Flags = { 0x70, 0x30, 0x30, 0x30 };
    static readonly DrawMultipleData[] kStalfos_Dmd = {
        new( 0, -10, 0x0000, 2),
        new( 0,   0, 0x0006, 2),
        new( 0,   0, 0x0006, 2),
        new( 0,  -9, 0x0000, 2),
        new( 0,   1, 0x4006, 2),
        new( 0,   1, 0x4006, 2),
        new( 0, -10, 0x0004, 2),
        new( 0,   0, 0x0006, 2),
        new( 0,   0, 0x0006, 2),
        new( 0,  -9, 0x0004, 2),
        new( 0,   1, 0x4006, 2),
        new( 0,   1, 0x4006, 2),
        new( 0, -10, 0x0002, 2),
        new( 5,   5, 0x002e, 0),
        new( 0,   0, 0x0024, 2),
        new( 0, -10, 0x0002, 2),
        new( 0,   0, 0x000e, 2),
        new( 0,   0, 0x000e, 2),
        new( 0, -10, 0x4002, 2),
        new( 3,   5, 0x402e, 0),
        new( 0,   0, 0x4024, 2),
        new( 0, -10, 0x4002, 2),
        new( 0,   0, 0x400e, 2),
        new( 0,   0, 0x000e, 2),
        new( 2,  -8, 0x4002, 2),
        new( 0,   0, 0x4008, 2),
        new( 0,   0, 0x4008, 2),
        new(-2,  -8, 0x0002, 2),
        new( 0,   0, 0x0008, 2),
        new( 0,   0, 0x0008, 2),
        new( 0,  -6, 0x0000, 2),
        new( 0,   0, 0x000a, 2),
        new( 0,   0, 0x000a, 2),
        new( 0,   0, 0x000a, 2),
        new( 0,  -6, 0x0004, 2),
        new( 0,  -6, 0x0004, 2),
    };
    static void Stalfos_Draw(int k)  // 8dc21c
    {
        PrepOamCoordsRet info = new();
        if (sprite_delay_aux2[k] != 0) {
            Sprite_PrepOamCoord(k, ref info);
            return;
        }
        Sprite_DrawMultiple(k, kStalfos_Dmd, sprite_graphics[k] * 3, 3, ref info);
        if (sprite_graphics[k] < 8 && sprite_pause[k] == 0) {
            int oam = Oam.GetOamCurPtr();
            int i = sprite_head_dir[k];
            g_ram[oam + 2] = kStalfos_Char[i];
            g_ram[oam + 3] = (byte)((g_ram[oam + 3] & ~0x70) | kStalfos_Flags[i]);
        }
        SpriteDraw_Shadow(k, ref info);
    }
    static readonly byte[] kZazak_Char = { 0x82, 0x82, 0x80, 0x84, 0x88, 0x88, 0x86, 0x84 };
    static readonly byte[] kZazak_Flags = { 0x40, 0, 0, 0, 0x40, 0, 0, 0 };
    static readonly DrawMultipleData[] kZazak_Dmd = {
        new( 0, -8, 0x0008, 2),
        new(-4,  0, 0x00a0, 2),
        new( 4,  0, 0x00a1, 2),
        new( 0, -7, 0x0008, 2),
        new(-4,  1, 0x40a1, 2),
        new( 4,  1, 0x40a0, 2),
        new( 0, -8, 0x000e, 2),
        new(-4,  0, 0x00a3, 2),
        new( 4,  0, 0x00a4, 2),
        new( 0, -7, 0x000e, 2),
        new(-4,  1, 0x40a4, 2),
        new( 4,  1, 0x40a3, 2),
        new( 0, -9, 0x000c, 2),
        new( 0,  0, 0x00a6, 2),
        new( 0,  0, 0x00a6, 2),
        new( 0, -8, 0x000c, 2),
        new( 0,  0, 0x00a8, 2),
        new( 0,  0, 0x00a8, 2),
        new( 0, -9, 0x400c, 2),
        new( 0,  0, 0x40a6, 2),
        new( 0,  0, 0x40a6, 2),
        new( 0, -8, 0x400c, 2),
        new( 0,  0, 0x40a8, 2),
        new( 0,  0, 0x40a8, 2),
    };
    static void Zazak_Draw(int k)  // 8dc0a6
    {
        PrepOamCoordsRet info = new();
        Sprite_DrawMultiple(k, kZazak_Dmd, sprite_graphics[k] * 3, 3, ref info);
        if (sprite_pause[k] != 0)
            return;
        int i = sprite_head_dir[k] + (sprite_delay_aux1[k] == 0 ? 0 : 4);
        int oam = Oam.GetOamCurPtr();
        g_ram[oam + 2] = kZazak_Char[i];
        g_ram[oam + 3] = (byte)((g_ram[oam + 3] & ~0x40) | kZazak_Flags[i]);
        SpriteDraw_Shadow(k, ref info);
    }

    // -----------------------------------------------------------------------
    //  Pikit
    // -----------------------------------------------------------------------

    static void Sprite_AA_Pikit(int k) {  // 9e8bbf
        int j;
        Pikit_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        if (Sprite_ReturnIfRecoiling(k))
            return;
        Sprite_CheckDamageToAndFromLink(k);
        switch (sprite_ai_state[k]) {
        case 0:  // set next vel
            if (sprite_delay_main[k] == 0) {
                int jj;
                sprite_ai_state[k]++;
                if (++sprite_C[k] == 4) {
                    sprite_C[k] = 0;
                    jj = Sprite_DirectionToFaceLink(k);
                } else {
                    jj = GetRandomNumber() & 3;
                }
                sprite_x_vel[k] = (byte)kFluteBoyAnimal_Xvel[jj];
                sprite_y_vel[k] = (byte)kZazak_Yvel[jj];
                sprite_z_vel[k] = (byte)((GetRandomNumber() & 7) + 19);
            }
            sprite_graphics[k] = (byte)(++sprite_subtype2[k] >> 3 & 1);
            break;
        case 1:  // finish jump then attack
            Sprite_MoveXYZ(k);
            Sprite_CheckTileCollision(k);
            sprite_z_vel[k]--;
            sprite_z_vel[k]--;
            if (sign8(sprite_z[k])) {
                sprite_z[k] = 0;
                sprite_z_vel[k] = 0;
                Sprite_DirectionToFaceLink(k, out PointU8 pt);
                if ((byte)(pt.x + 48) < 96 && (byte)(pt.y + 48) < 96) {
                    sprite_ai_state[k]++;
                    ProjectSpeedRet pp = Sprite_ProjectSpeedTowardsLink(k, 31);
                    sprite_D[k] = (byte)(Sprite_ConvertVelocityToAngle(pp.x, pp.y) >> 1);
                    sprite_delay_main[k] = 95;
                    return;
                }
                sprite_ai_state[k] = 0;
                sprite_delay_main[k] = 16;
            }
            sprite_graphics[k] = (byte)(++sprite_subtype2[k] >> 3 & 1);
            break;
        case 2: { // attempt item grab
            j = sprite_delay_main[k];
            if (j == 0) {
                sprite_ai_state[k] = 0;
                sprite_delay_main[k] = 16;
                sprite_A[k] = 0;
                sprite_B[k] = 0;
                sprite_G[k] = 0;
                return;
            }
            j >>= 2;
            sprite_graphics[k] = kPikit_Gfx[j];
            sbyte xo = kPikit_XyOffs[j + kPikit_Tab0[sprite_D[k]]];
            sbyte yo = kPikit_XyOffs[j + kPikit_Tab1[sprite_D[k]]];
            sprite_A[k] = (byte)xo;
            sprite_B[k] = (byte)yo;
            if (sprite_G[k] == 0 &&
                (ushort)(cur_sprite_x + xo - SpriteAim.LinkX + 12) < 24 &&
                (ushort)(cur_sprite_y + yo - SpriteAim.LinkY + 12) < 32 &&
                sprite_delay_main[k] < 46) {
                sound_effect_1 = (byte)(Misc.Link_CalculateSfxPan() | 0x26);
                j = (GetRandomNumber() & 3) + 1;
                sprite_E[k] = sprite_G[k] = (byte)j;
                if (j == 1) {
                    if (link_item_bombs != 0)
                        link_item_bombs--;
                    else
                        sprite_G[k] = 0;
                } else if (j == 2) {
                    if (link_num_arrows != 0 && GameHost.Items.ArrowRupees == 0)   // port: Game.ItemFunctions, no arrows but rupees
                        link_num_arrows--;
                    else
                        sprite_G[k] = 0;
                } else if (j == 3) {
                    if (link_rupees_goal != 0)
                        link_rupees_goal--;
                    else
                        sprite_G[k] = 0;
                } else {
                    sprite_subtype[k] = link_shield_type;
                    if (link_shield_type != 0 && link_shield_type != 3)
                        link_shield_type = 0;
                    else
                        sprite_G[k] = 0;
                }
            }
            break;
        }
        }
    }
    static readonly byte[] kPikit_Gfx = {
        2, 2, 2, 2, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3,
        3, 3, 3, 3, 2, 2, 2, 2,
    };
    static readonly sbyte[] kPikit_XyOffs = {
         0,  0,  0,  0,  0,  0,  0,  0,   0,   0,   0,   0,   0,   0,   0,   0,
         0,  0,  0,  0,  0,  0,  0,  0,   0,   0,   0,   0,   0,   0,   0,   0,
        12, 16, 24, 32, 32, 24, 16, 12,   0,   0,   0,   0,   0,   0,   0,   0,
         0,  0,  0,  0,  0,  0,  0,  0, -12, -16, -24, -32, -32, -24, -16, -12,
         0,  0,  0,  0,  0,  0,  0,  0,
    };
    static readonly byte[] kPikit_Tab0 = {24, 24, 0, 48, 48, 48, 0, 24};
    static readonly byte[] kPikit_Tab1 = {0, 24, 24, 24, 0, 48, 48, 48};

    static readonly DrawMultipleData[] kPikit_Dmd = {
        new( 0, 0, 0x00c8, 2),
        new( 0, 0, 0x00c8, 2),
        new( 0, 0, 0x00ca, 2),
        new( 0, 0, 0x00ca, 2),
        new(-8, 0, 0x00cc, 2),
        new( 8, 0, 0x40cc, 2),
        new(-8, 0, 0x00ce, 2),
        new( 8, 0, 0x40ce, 2),
    };
    static void Pikit_Draw(int k) {  // 8dd6e6
        PrepOamCoordsRet info = default;
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        SpriteDraw_Pikit_Tongue(k, ref info);
        int oam = Oam.GetOamCurPtr();
        tmp_counter = g_ram[oam + 0];
        byte_7E0FB6 = g_ram[oam + 1];
        oam_cur_ptr += 24;
        oam_ext_cur_ptr += 6;
        Sprite_DrawMultiple(k, kPikit_Dmd, sprite_graphics[k] * 2, 2, ref info);
        byte bak = sprite_flags2[k];
        sprite_flags2[k] -= 6;
        SpriteDraw_Shadow(k, ref info);
        sprite_flags2[k] = bak;
        SpriteDraw_Pikit_Loot(k, ref info);
    }

    // -----------------------------------------------------------------------
    //  Zirro / Bomber
    // -----------------------------------------------------------------------

    static readonly byte[] kBomber_Gfx = {9, 10, 8, 7};
    static readonly sbyte[] kBomber_Xvel = {16, 12, 0, -12, -16, -12, 0, 12};
    static readonly sbyte[] kBomber_Yvel = {0, 12, 16, 12, 0, -12, -16, -12};
    static readonly byte[] kBomber_Tab0 = {0, 4, 2, 6};
    static void Sprite_A8_GreenZirro(int k) {  // 9e8dd2
        sprite_obj_prio[k] = 0x30;
        if (sprite_A[k] != 0) {
            switch (sprite_ai_state[k]) {
            case 0: // bomberpellet falling
                SpriteDraw_SingleSmall(k);
                if (Sprite_ReturnIfInactive(k))
                    return;
                Sprite_MoveXY(k);
                Sprite_MoveZ(k);
                sprite_z_vel[k] -= 2;
                if (sign8(sprite_z[k])) {
                    sprite_z[k] = 0;
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 19;
                    sprite_flags2[k]++;
                    Misc.SpriteSfx_QueueSfx2WithPan(k, 0xc);
                }
                break;
            case 1: // bomberpellet exploding
                SpriteDraw_ZirroBomb(k);
                if (Sprite_ReturnIfInactive(k))
                    return;
                if ((frame_counter & 3) == 0)
                    sprite_delay_main[k]++;
                Sprite_CheckDamageToLink(k);
                break;
            }
            return;
        }

        if (sprite_delay_aux1[k] != 0)
            sprite_graphics[k] = kBomber_Gfx[sprite_D[k]];
        sprite_obj_prio[k] |= 0x30;
        Bomber_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        if (Sprite_ReturnIfRecoiling(k))
            return;
        if (sprite_delay_aux1[k] == 8)
            Zirro_DropBomb(k);
        Sprite_CheckDamageToAndFromLink(k);
        if ((frame_counter & 1) == 0) {
            int jj = sprite_G[k] & 1;
            sprite_z_vel[k] += (byte)(jj != 0 ? -1 : 1);
            if (sprite_z_vel[k] == (byte)(jj != 0 ? -8 : 8))
                sprite_G[k]++;
        }
        Sprite_MoveZ(k);
        Sprite_DirectionToFaceLink(k, out PointU8 pt);
        if ((byte)(pt.x + 40) < 80 && (byte)(pt.y + 40) < 80 && player_oam_y_offset != 0x80 &&
            (link_is_running != 0 || sign8((byte)(button_b_frames - 9)))) {
            ProjectSpeedRet pp = Sprite_ProjectSpeedTowardsLink(k, 0x30);
            sprite_x_vel[k] = (byte)-pp.x;
            sprite_y_vel[k] = (byte)-pp.y;
            sprite_delay_main[k] = 8;
            sprite_ai_state[k] = 2;
        }
        bool set_dir = false;
        switch (sprite_ai_state[k]) {
        case 0:
            if (sprite_delay_main[k] == 0) {
                int j;
                sprite_ai_state[k]++;
                sprite_B[k]++;
                if (sprite_B[k] == 3) {
                    sprite_B[k] = 0;
                    sprite_delay_main[k] = 48;
                    j = kBomber_Tab0[Sprite_DirectionToFaceLink(k)];
                } else {
                    j = GetRandomNumber();
                    sprite_delay_main[k] = (byte)(j & 0x1f | 0x20);
                    j &= 7;
                }
                sprite_x_vel[k] = (byte)kBomber_Xvel[j];
                sprite_y_vel[k] = (byte)kBomber_Yvel[j];
            }
            set_dir = true;  // goto set_dir
            break;
        case 1:
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k] = 0;
                sprite_delay_main[k] = 10;
                if (sprite_type[k] == 0xa8)
                    sprite_delay_aux1[k] = 16;
            } else {
                Sprite_MoveXY(k);
                set_dir = true;
            }
            break;
        case 2:
            if (sprite_delay_main[k] == 0)
                sprite_ai_state[k] = 0;
            sprite_subtype2[k] += 2;
            Sprite_MoveXY(k);
            set_dir = true;  // goto set_dir
            break;
        }
        if (set_dir) {
            sprite_D[k] = Sprite_DirectionToFaceLink(k);
            sprite_graphics[k] = (byte)(sprite_D[k] << 1 | ++sprite_subtype2[k] >> 3 & 1);
        }
    }

    static readonly DrawMultipleData[] kBomber_Dmd = {
        new( 0, 0, 0x40c6, 2),
        new( 0, 0, 0x40c6, 2),
        new( 0, 0, 0x40c4, 2),
        new( 0, 0, 0x40c4, 2),
        new( 0, 0, 0x00c6, 2),
        new( 0, 0, 0x00c6, 2),
        new( 0, 0, 0x00c4, 2),
        new( 0, 0, 0x00c4, 2),
        new(-8, 0, 0x00c0, 2),
        new( 8, 0, 0x40c0, 2),
        new(-8, 0, 0x00c2, 2),
        new( 8, 0, 0x40c2, 2),
        new(-8, 0, 0x00e0, 2),
        new( 8, 0, 0x40e0, 2),
        new(-8, 0, 0x00e2, 2),
        new( 8, 0, 0x40e2, 2),
        new(-8, 0, 0x00e4, 2),
        new( 8, 0, 0x40e4, 2),
        new( 0, 0, 0x40e6, 2),
        new( 0, 0, 0x40e6, 2),
        new( 0, 0, 0x00e6, 2),
        new( 0, 0, 0x00e6, 2),
    };
    static void Bomber_Draw(int k) {  // 8dd56c
        PrepOamCoordsRet info = default;
        Sprite_DrawMultiple(k, kBomber_Dmd, sprite_graphics[k] * 2, 2, ref info);
        SpriteDraw_Shadow(k, ref info);
    }
    static readonly DrawMultipleData[] kBomberPellet_Dmd = {
        new(-11,   0, 0x019b, 0),
        new(  0,  -8, 0xc19b, 0),
        new(  6,   6, 0x419b, 0),
        new(-15,  -6, 0x018a, 2),
        new( -4, -14, 0x018a, 2),
        new(  2,   0, 0x018a, 2),
        new(-15,  -6, 0x0186, 2),
        new( -4, -14, 0x0186, 2),
        new(  2,   0, 0x0186, 2),
        new( -4,  -4, 0x0186, 2),
        new( -4,  -4, 0x0186, 2),
        new( -4,  -4, 0x0186, 2),
        new( -4,  -4, 0x01aa, 2),
        new( -4,  -4, 0x01aa, 2),
        new( -4,  -4, 0x01aa, 2),
    };
    static void SpriteDraw_ZirroBomb(int k) {  // 8dd606
        if (sprite_delay_main[k] == 0)
            sprite_state[k] = 0;
        Sprite_DrawMultiple(k, kBomberPellet_Dmd, (sprite_delay_main[k] >> 2) * 3, 3);
    }
    static void Sprite_A1_Freezor(int k) {  // 9e981d
        Freezor_Draw(k);
        if (sprite_state[k] != 9) {
            sprite_ai_state[k] = 3;
            sprite_delay_main[k] = 31;
            sprite_ignore_projectile[k] = 31;
            sprite_state[k] = 9;
            sprite_hit_timer[k] = 0;
        }
        if (Sprite_ReturnIfInactive(k))
            return;
        if (sprite_ai_state[k] != 3) {
            if (Sprite_ReturnIfRecoiling(k))
                return;
        }
        switch (sprite_ai_state[k]) {
        case 0:  // stasis
            sprite_ignore_projectile[k]++;
            if ((byte)(Sprite_IsRightOfLink(k).b + 16) < 32) {
                sprite_ai_state[k] = 1;
                sprite_delay_main[k] = 32;
            }
            break;
        case 1: { // awakening
            sprite_ignore_projectile[k] = sprite_delay_main[k];
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k] = 2;
                ushort x = (ushort)(Sprite_GetX(k) - 5);
                ushort y = Sprite_GetY(k);
                Dungeon.Dungeon_UpdateTileMapWithCommonTile(x, y, 8);
                sprite_delay_aux1[k] = 96;
                sprite_D[k] = 2;
                sprite_delay_main[k] = 80;
            } else {
                sprite_x_vel[k] = (byte)((sprite_delay_main[k] & 1) != 0 ? -16 : 16);
                Sprite_MoveX(k);
            }
            break;
        }
        case 2: { // moving
            Sprite_CheckDamageToLink(k);
            if (Sprite_CheckDamageFromLink(k) != 0)
                sprite_hit_timer[k] = 0;
            if (sprite_delay_aux1[k] != 0 && ((k ^ frame_counter) & 7) == 0) {
                Sprite_GarnishSpawn_Sparkle(k, (ushort)kFreezor_Sparkle_X[GetRandomNumber() & 7], unchecked((ushort)-4));
            }
            if (sprite_delay_main[k] == 0)
                sprite_D[k] = Sprite_DirectionToFaceLink(k);
            int j = sprite_D[k];
            sprite_x_vel[k] = (byte)kFreezor_Xvel[j];
            sprite_y_vel[k] = (byte)kFreezor_Yvel[j];
            if ((sprite_wallcoll[k] & 15) == 0)
                Sprite_MoveXY(k);
            Sprite_CheckTileCollision(k);
            sprite_graphics[k] = kFreezor_Moving_Gfx[(k ^ frame_counter) >> 2 & 3];
            break;
        }
        case 3: {  // melting
            if (sprite_delay_main[k] == 0) {
                Sprite_ManuallySetDeathFlagUW(k);
                sprite_state[k] = 0;
            }
            sprite_graphics[k] = kFreezor_Melting_Gfx[sprite_delay_main[k] >> 3];
            break;
        }
        }
    }

    static readonly DrawMultipleData[] kFreezor_Dmd0 = {
        new(-8,  0, 0x00a6, 2),
        new( 8,  0, 0x40a6, 2),
        new(-8,  0, 0x00a6, 2),
        new( 8,  0, 0x40a6, 2),
        new(-8,  0, 0x00a6, 2),
        new( 8,  0, 0x40a6, 2),
        new( 0, 11, 0x00ab, 0),
        new( 8, 11, 0x40ab, 0),
        new(-8,  0, 0x00ac, 2),
        new( 8,  0, 0x40a8, 2),
        new( 0, 11, 0x00ba, 0),
        new( 8, 11, 0x00bb, 0),
        new(-8,  0, 0x00a8, 2),
        new( 8,  0, 0x40ac, 2),
        new( 0, 11, 0x40bb, 0),
        new( 8, 11, 0x40ba, 0),
        new( 0,  2, 0x00ae, 0),
        new( 8,  2, 0x40ae, 0),
        new( 0, 10, 0x00be, 0),
        new( 8, 10, 0x40be, 0),
        new( 0,  4, 0x00af, 0),
        new( 8,  4, 0x40af, 0),
        new( 0, 12, 0x00bf, 0),
        new( 8, 12, 0x40bf, 0),
        new( 0,  8, 0x00aa, 0),
        new( 8,  8, 0x40aa, 0),
        new( 0,  8, 0x00aa, 0),
        new( 8,  8, 0x40aa, 0),
    };
    static readonly DrawMultipleData[] kFreezor_Dmd1 = {
        new( 0, 0, 0x00ae, 0),
        new( 8, 0, 0x40ae, 0),
        new( 0, 8, 0x00be, 0),
        new( 8, 8, 0x40be, 0),
        new(-2, 0, 0x00ae, 0),
        new(10, 0, 0x40ae, 0),
        new(-2, 8, 0x00be, 0),
        new(10, 8, 0x40be, 0),
    };
    static void Freezor_Draw(int k)  // 8dbfa6
    {
        if (sprite_graphics[k] != 7) {
            Sprite_DrawMultiple(k, kFreezor_Dmd0, sprite_graphics[k] * 4, 4);
        } else {
            Sprite_DrawMultiple(k, kFreezor_Dmd1, 0, 8);
        }
    }

    static void Sprite_9C_Zoro(int k) {
        if (sprite_E[k] != 0) Zoro(k);
        else Babasu(k);
    }

    static void Zoro(int k) {  // 9e9bd0
        if (sprite_C[k] == 0) {
            sprite_C[k]++;
            if (Sprite_IsBelowLink(k).a != 0) {
                sprite_state[k] = 0;
                return;
            }
        }
        SpriteDraw_SingleSmall(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        Sprite_CheckDamageToAndFromLink(k);
        sprite_graphics[k] = (byte)(++sprite_subtype2[k] >> 1 & 1);
        sprite_x_vel[k] = (byte)kFluteBoyAnimal_Xvel[sprite_subtype2[k] >> 2 & 1];
        Sprite_MoveXY(k);
        if (sprite_delay_main[k] == 0 && Sprite_CheckTileCollision(k) != 0)
            sprite_state[k] = 0;

        if ((sprite_subtype2[k] & 3) != 0)
            return;

        int j = GarnishAlloc();
        if (j < 0)
            return;
        garnish_type[j] = 6;
        garnish_active = 6;
        Garnish_SetX(j, Sprite_GetX(k));
        Garnish_SetY(j, (ushort)(Sprite_GetY(k) + 16));
        garnish_countdown[j] = 10;
        garnish_sprite[j] = (byte)k;
        garnish_floor[j] = sprite_floor[k];
    }

    static readonly byte[] kBabusu_Gfx = {5, 4, 3, 2, 1, 0};
    static readonly byte[] kBabusu_DirGfx = {6, 6, 0, 0};
    static readonly sbyte[] kBabusu_XyVel = {32, -32, 0, 0, 32, -32};
    static readonly byte[] kBabusu_Scurry_Gfx = {18, 14, 12, 16};
    static void Babasu(int k) {  // 9e9c6b
        Babusu_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        switch (sprite_ai_state[k]) {
        case 0:  // reset
            sprite_ai_state[k]++;
            sprite_delay_main[k] = 128;
            sprite_graphics[k] = 255;
            break;
        case 1:  // hiding
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k]++;
                sprite_delay_main[k] = 55;
            }
            break;
        case 2: { // terror sprinkles
            int j = sprite_delay_main[k], i = sprite_D[k];
            if (j == 0) {
                sprite_ai_state[k] = 3;
                sprite_x_vel[k] = (byte)kBabusu_XyVel[i];
                sprite_y_vel[k] = (byte)kBabusu_XyVel[i + 2];
                sprite_delay_main[k] = 32;
            }
            if (j >= 32) {
                sprite_graphics[k] = (byte)(kBabusu_Gfx[(j - 32) >> 2] + kBabusu_DirGfx[i]);
            } else {
                sprite_graphics[k] = 0xff;
            }
            break;
        }
        case 3: { // scurry across
            Sprite_CheckDamageToAndFromLink(k);
            Sprite_MoveXY(k);
            sprite_graphics[k] = (byte)((frame_counter >> 1 & 1) + kBabusu_Scurry_Gfx[sprite_D[k]]);
            if (sprite_delay_main[k] == 0 && Sprite_CheckTileCollision(k) != 0) {
                sprite_D[k] ^= 1;
                sprite_ai_state[k] = 0;
            }
            break;
        }
        }
    }

    static readonly DrawMultipleData[] kBabusu_Dmd = {
        new( 0,  4, 0x4380, 0),
        new( 0,  4, 0x4380, 0),
        new( 0,  4, 0x43b6, 0),
        new( 0,  4, 0x43b6, 0),
        new( 0,  4, 0x43b7, 0),
        new( 8,  4, 0x0380, 0),
        new( 0,  4, 0x4380, 0),
        new( 8,  4, 0x03b6, 0),
        new( 8,  4, 0x03b7, 0),
        new( 8,  4, 0x03b7, 0),
        new( 8,  4, 0x0380, 0),
        new( 8,  4, 0x0380, 0),
        new( 4,  0, 0x8380, 0),
        new( 4,  0, 0x8380, 0),
        new( 4,  0, 0x83b6, 0),
        new( 4,  0, 0x83b6, 0),
        new( 4,  0, 0x83b7, 0),
        new( 4,  8, 0x0380, 0),
        new( 4,  0, 0x8380, 0),
        new( 4,  8, 0x03b6, 0),
        new( 4,  8, 0x03b7, 0),
        new( 4,  8, 0x03b7, 0),
        new( 4,  8, 0x0380, 0),
        new( 4,  8, 0x0380, 0),
        new( 0, -8, 0x0a4e, 2),
        new( 0,  0, 0x0a5e, 2),
        new( 0, -8, 0x4a4e, 2),
        new( 0,  0, 0x4a5e, 2),
        new( 8,  0, 0x0a6c, 2),
        new( 0,  0, 0x0a6b, 2),
        new( 8,  0, 0x8a6c, 2),
        new( 0,  0, 0x8a6b, 2),
        new( 0,  8, 0x8a4e, 2),
        new( 0,  0, 0x8a5e, 2),
        new( 0,  8, 0xca4e, 2),
        new( 0,  0, 0xca5e, 2),
        new(-8,  0, 0x4a6c, 2),
        new( 0,  0, 0x4a6b, 2),
        new(-8,  0, 0xca6c, 2),
        new( 0,  0, 0xca6b, 2),
    };
    static void Babusu_Draw(int k)  // 8dbd20
    {
        if (sprite_graphics[k] != 0xff) {
            Sprite_DrawMultiple(k, kBabusu_Dmd, sprite_graphics[k] * 2, 2);
        } else {
            PrepOamCoordsRet info = new();
            Sprite_PrepOamCoord(k, ref info);
        }
    }

    // -----------------------------------------------------------------------
    //  Helmasaur Fireball splits
    // -----------------------------------------------------------------------

    static void HelmasaurFireball_TriSplit(int k) {
        ReadOnlySpan<sbyte> kXvel = [0, 28, -28];
        ReadOnlySpan<sbyte> kYvel = [-32, 24, 24];
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x36);
        sprite_state[k] = 0;
        byte_7E0FB6 = GetRandomNumber();
        ReadOnlySpan<byte> kDelay = [32, 80, 128, 32, 80, 128];
        for (int i = 2; i >= 0; i--) {
            int j = Sprite_SpawnDynamically(k, 0x70, out var info);
            if (j >= 0) {
                Sprite_SetSpawnedCoordinates(j, ref info);
                sprite_x_vel[j] = (byte)kXvel[i];
                sprite_y_vel[j] = (byte)kYvel[i];
                sprite_ai_state[j] = 3;
                sprite_ignore_projectile[j] = 3;
                sprite_delay_main[j] = kDelay[(byte_7E0FB6 & 3) + i];
                sprite_head_dir[j] = 0;
                sprite_graphics[j] = 1;
            }
        }
        tmp_counter = unchecked((byte)-1);
    }

    static void HelmasaurFireball_QuadSplit(int k) {
        ReadOnlySpan<sbyte> kXvel = [32, 32, -32, -32];
        ReadOnlySpan<sbyte> kYvel = [-32, 32, -32, 32];
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x36);
        sprite_state[k] = 0;
        for (int i = 3; i >= 0; i--) {
            int j = Sprite_SpawnDynamically(k, 0x70, out var info);
            if (j >= 0) {
                Sprite_SetSpawnedCoordinates(j, ref info);
                sprite_x_vel[j] = (byte)kXvel[i];
                sprite_y_vel[j] = (byte)kYvel[i];
                sprite_ai_state[j] = 4;
                sprite_ignore_projectile[j] = 4;
            }
        }
        tmp_counter = unchecked((byte)-1);
    }

    // -----------------------------------------------------------------------
    //  Misc draw stubs (Moldorm, Vulture, etc.)
    // -----------------------------------------------------------------------

    static readonly sbyte[] kMoldorm_Draw_X = {11, 10, 9, 6, 3, 0, -2, -3, -4, -3, -2, 1, 4, 7, 9, 10};
    static readonly sbyte[] kMoldorm_Draw_Y = {4, 6, 9, 10, 11, 10, 9, 6, 3, 0, -2, -3, -4, -3, -2, 1};
    static readonly byte[] kMoldorm_Draw_Char = {0x5d, 0x62, 0x60};
    static readonly sbyte[] kMoldorm_Draw_XY = {4, 0, 0};
    static readonly byte[] kMoldorm_Draw_Big = {0, 2, 2};
    static readonly byte[] kMoldorm_Draw_GetOffs = {21, 26, 0};
    static void Moldorm_Draw(int k) {  // 9df822
        PrepOamCoordsRet info = default;
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        byte @base = (byte)(sprite_D[k] - 1);
        for (int i = 1; i >= 0; i--, oam += 4, @base += 2) {
            Oam.SetOamHelper0(oam, (ushort)(info.x + kMoldorm_Draw_X[@base & 0xf]), (ushort)(info.y + kMoldorm_Draw_Y[@base & 0xf]),
                          0x4d, info.flags, 0);
        }
        oam_cur_ptr += 8;
        oam_ext_cur_ptr += 2;

        bool own = k >= SpriteTrails.MoldormSlots;   // port: a slot past the game's tables
        int j = (sprite_subtype2[k] & 0x1f) + k * 32;
        if (own)
            SpriteTrails.Put(k, j);
        else {
            moldorm_x_lo[j] = sprite_x_lo[k];
            moldorm_x_hi[j] = sprite_x_hi[k];
            moldorm_y_lo[j] = sprite_y_lo[k];
            moldorm_y_hi[j] = sprite_y_hi[k];
        }

        for (int i = 2; i >= 0; i--, oam += 4) {
            j = ((sprite_subtype2[k] + kMoldorm_Draw_GetOffs[i]) & 0x1f) + k * 32;
            var (px, py) = own ? SpriteTrails.At(k, j)
                : ((ushort)(moldorm_x_lo[j] | moldorm_x_hi[j] << 8), (ushort)(moldorm_y_lo[j] | moldorm_y_hi[j] << 8));
            ushort x = (ushort)(px - BG2HOFS_copy2 + kMoldorm_Draw_XY[i]);
            ushort y = (ushort)(py - BG2VOFS_copy2 + kMoldorm_Draw_XY[i]);
            Oam.SetOamHelper0(oam, x, y, kMoldorm_Draw_Char[i], info.flags, kMoldorm_Draw_Big[i]);
        }
    }

    // -----------------------------------------------------------------------
    // Phantom Ganon sub-handlers (line 14323)
    // -----------------------------------------------------------------------
    static readonly byte[] kGanonBat_Gfx = { 0, 1, 2, 1 };
    static readonly sbyte[] kGanonBat_TargetXvel = { 32, -32 };
    static readonly sbyte[] kGanonBat_TargetYvel = { 16, -16 };

    static void Sprite_PhantomGanon(int k)
    {
        if (sprite_ai_state[k] == 0)
        {
            PhantomGanon_Draw(k);
            if (Sprite_ReturnIfInactive(k)) return;
            Sprite_MoveY(k);
            if ((++sprite_subtype2[k] & 31) == 0)
            {
                sprite_y_vel[k]--;
                if (sprite_y_vel[k] == 252)
                {
                    int j = SpawnBossPoof(k);
                    Sprite_SetY(j, (ushort)(Sprite_GetY(j) - 20));
                }
                else if (sprite_y_vel[k] == 251)
                {
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 255;
                    sprite_y_vel[k] = unchecked((byte)-4);
                }
            }
        }
        else
        {
            GanonBat_Draw(k);
            if (sprite_pause[k] != 0)
            {
                sprite_state[k] = 0;
                dung_savegame_state_bits |= 0x8000;
            }
            if (Sprite_ReturnIfInactive(k)) return;
            sprite_graphics[k] = kGanonBat_Gfx[frame_counter >> 2 & 3];
            if (sprite_delay_main[k] != 0)
            {
                if (sprite_delay_main[k] < 208)
                {
                    int j = sprite_head_dir[k] & 1;
                    sprite_y_vel[k] = (byte)(sprite_y_vel[k] + (j != 0 ? -1 : 1));
                    if (sprite_y_vel[k] == (byte)kGanonBat_TargetYvel[j])
                        sprite_head_dir[k]++;
                    j = sprite_D[k] & 1;
                    sprite_x_vel[k] = (byte)(sprite_x_vel[k] + (j != 0 ? -1 : 1));
                    if (sprite_x_vel[k] == (byte)kGanonBat_TargetXvel[j])
                        sprite_D[k]++;
                    if (sprite_x_vel[k] == 0)
                        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x1e);
                }
                var pt = Sprite_ProjectSpeedTowardsLocation(k, (ushort)(link_x_coord & 0xff00 | 0x78), (ushort)(link_y_coord & 0xff00 | 0x50), 5);
                byte xvel = sprite_x_vel[k], yvel = sprite_y_vel[k];
                sprite_x_vel[k] = (byte)(xvel + pt.x);
                sprite_y_vel[k] = (byte)(yvel + pt.y);
                Sprite_MoveXY(k);
                sprite_x_vel[k] = xvel;
                sprite_y_vel[k] = yvel;
            }
            else
            {
                Sprite_MoveXY(k);
                if (sprite_x_vel[k] != 64)
                {
                    sprite_x_vel[k]++;
                    sprite_y_vel[k]--;
                }
            }
        }
    }

    static void PhantomGanon_Draw(int k)
    {
        DrawMultipleData[] kDmd = {
            new(-16, -8, 0x0d46, 2), new(-8, -8, 0x0d47, 2),
            new(8, -8, 0x4d47, 2), new(16, -8, 0x4d46, 2),
            new(-16, 8, 0x0d69, 2), new(-8, 8, 0x0d6a, 2),
            new(8, 8, 0x4d6a, 2), new(16, 8, 0x4d69, 2),
            new(-16, -8, 0x0d46, 2), new(-8, -8, 0x0d47, 2),
            new(8, -8, 0x4d47, 2), new(16, -8, 0x4d46, 2),
            new(-16, 8, 0x0d66, 2), new(-8, 8, 0x0d67, 2),
            new(8, 8, 0x4d67, 2), new(16, 8, 0x4d66, 2),
        };
        oam_cur_ptr = 0x950;
        oam_ext_cur_ptr = 0xa74;
        int idx = sprite_graphics[k] * 8;
        if (idx + 8 > kDmd.Length) idx = 0;
        Sprite_DrawMultiple(k, kDmd, idx, 8);
    }

    static void GanonBat_Draw(int k)
    {
        DrawMultipleData[] kDmd = {
            new(-8, 0, 0x0560, 2), new(8, 0, 0x4560, 2),
            new(-8, 0, 0x0562, 2), new(8, 0, 0x4562, 2),
            new(-8, 0, 0x0544, 2), new(8, 0, 0x4544, 2),
        };
        int idx = sprite_graphics[k] * 2;
        if (idx + 2 > kDmd.Length) idx = 0;
        Sprite_DrawMultiple(k, kDmd, idx, 2);
    }

    static void Sprite_GanonTrident(int k)  // 9d8ab6
    {
        Trident_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        Sprite_CheckDamageToAndFromLink(k);
        SwishEvery16Frames(k);
        Sprite_MoveXY(k);
        sprite_G[k] = kGanon_G_Func2[--sprite_subtype2[k] >> 2 & 7];
        if (sprite_delay_main[k] != 0) {
            if ((sprite_delay_main[k] & 1) != 0)
                return;
            ProjectSpeedRet pt = Sprite_ProjectSpeedTowardsLink(k, 32);
            Sprite_ApproachTargetSpeed(k, pt.x, pt.y);
        } else {
            int x = Sprite_GetX(0) + (sprite_D[0] != 0 ? -16 : 24);
            int y = Sprite_GetY(0) - 16;
            if (Ganon_AttemptTridentCatch((ushort)x, (ushort)y)) {
                sprite_state[k] = 0;
                sprite_ai_state[0] = 3;
                sprite_delay_main[0] = 16;
            }
            ProjectSpeedRet pt = Sprite_ProjectSpeedTowardsLocation(k, (ushort)x, (ushort)y, 32);
            Sprite_ApproachTargetSpeed(k, pt.x, pt.y);
        }
    }

    static void Sprite_SpiralFireBat(int k)
    {
        FireBat_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        ushort x = (ushort)(sprite_A[k] | sprite_B[k] << 8);
        ushort y = (ushort)(sprite_C[k] | sprite_E[k] << 8);
        var pt = Sprite_ProjectSpeedTowardsLocation(k, x, y, 2);
        var pt2 = Sprite_ProjectSpeedTowardsLocation(k, x, y, 80);
        sprite_x_vel[k] = (byte)(pt2.y - pt.x);
        sprite_y_vel[k] = (byte)(-pt2.x - pt.y);
        FireBat_Move(k);
    }

    static void Sprite_FireBat_Launched(int k)
    {
        FireBat_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        Sprite_CheckDamageToLink(k);
        switch (sprite_ai_state[k])
        {
            case 0:
                GetPositionRelativeToTheGreatOverlordGanon(k);
                if (sprite_delay_main[k] == 0)
                    sprite_ai_state[k] = 1;
                else
                    sprite_graphics[k] = (byte)(sprite_delay_main[k] >> 2 & 1);
                break;
            case 1:
                GetPositionRelativeToTheGreatOverlordGanon(k);
                sprite_graphics[k] = (byte)(++sprite_subtype2[k] >> 2 & 1);
                break;
            case 2:
                Sprite_MoveXY(k);
                sprite_defl_bits[k] = 64;
                if (sprite_delay_aux1[k] == 0)
                {
                    if (sprite_delay_main[k] == 0)
                    {
                        FireBat_Animate(k);
                        FireBat_Animate(k);
                    }
                    else
                    {
                        byte t = (byte)(sprite_delay_main[k] - 1);
                        if (t == 0) sprite_delay_aux1[k] = t = 35;
                        sprite_graphics[k] = (byte)(t >> 2 & 1);
                    }
                }
                else if (sprite_delay_aux1[k] == 1)
                {
                    Sprite_ApplySpeedTowardsLink(k, 48);
                    Misc.SpriteSfx_QueueSfx3WithPan(k, 0x1e);
                    FireBat_Animate(k);
                    FireBat_Animate(k);
                }
                else
                {
                    ReadOnlySpan<byte> kGfx2 = [4, 4, 4, 3, 3, 3, 2, 2, 2];
                    int gi = sprite_delay_aux1[k] >> 2;
                    sprite_graphics[k] = gi < kGfx2.Length ? kGfx2[gi] : (byte)4;
                }
                break;
        }
    }

    static void Sprite_FireBat_Trailer(int k)
    {
        FireBat_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        FireBat_Move(k);
    }

    static void FireBat_Move(int k)
    {
        FireBat_Animate(k);
        Sprite_MoveXY(k);
        if ((sprite_subtype2[k] & 7) != 0) return;
        int j = Garnish_FlameTrail(k, true);
        garnish_countdown[j] = (byte)(sprite_anim_clock[k] == 5 ? 0x2f : 0x4f);
    }

    static void FireBat_Animate(int k)
    {
        ReadOnlySpan<byte> kGfx = [4, 5, 6, 5];
        sprite_graphics[k] = kGfx[++sprite_subtype2[k] >> 2 & 3];
    }

    static readonly sbyte[] kFirebat_Draw_X = { -8, 8 };
    static readonly byte[] kFirebat_Draw_Char = { 0x88, 0x88, 0x8a, 0x8c, 0x68, 0xaa, 0xa8 };
    static readonly byte[] kFirebat_Draw_Flags = { 0, 0xc0, 0x80, 0x40, 0, 0x40, 0, 0x40, 0, 0x40, 0, 0x40, 0, 0x40 };
    static void FireBat_Draw(int k)  // 9d8ca9
    {
        PrepOamCoordsRet info = default;
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int g = sprite_graphics[k];
        for (int i = 1; i >= 0; i--, oam += 4)
        {
            Oam.SetOamHelper0(oam, (ushort)(info.x + kFirebat_Draw_X[i]), info.y, kFirebat_Draw_Char[g],
                              (byte)(kFirebat_Draw_Flags[g * 2 + i] | info.flags), 2);
        }
    }

    static void GetPositionRelativeToTheGreatOverlordGanon(int k) {  // 9d8bee
        int j = sprite_D[0];
        Sprite_SetX(k, (ushort)((overlord_x_hi[k] | overlord_y_hi[k] << 8) + kFirebat_X[j]));
        Sprite_SetY(k, (ushort)((overlord_gen2[k] | overlord_floor[k] << 8) + kFirebat_Y[j]));
    }
    static readonly sbyte[] kFirebat_X = { 20, -18 };
    static readonly sbyte[] kFirebat_Y = { -20, -20 };

    // Evil Barrier
    static void Sprite_EvilBarrier(int k) {  // 9df06b
        EvilBarrier_Draw(k);
        if (sprite_graphics[k] == 4)
            return;

        sprite_graphics[k] = (byte)(frame_counter >> 1 & 3);
        if (Sprite_ReturnIfInactive(k))
            return;
        if (GameHost.Story.RuleAnswer(GameHost.kStoryCastleBarrier) == 1 && GearStory.StorySword < 2) {   // port: a story gate open (mods, projects): the barrier lets Link through
            return;
        }
        if (Sprite_CheckDamageFromLink(k) != 0 && GearStory.StorySword < 2 &&
            !(GameHost.Items.HammerBreaksBarrier && (link_item_in_hand & 10) != 0)) {   // port: Game.NoSword, the hammer breaks it
            sprite_hit_timer[k] = 0;
            Sprite_AttemptDamageToLinkPlusRecoil(k);
            if (countdown_for_blink == 0)
                link_electrocute_on_touch = 64;
        }

        if ((ushort)(SpriteAim.LinkY - cur_sprite_y + 8) < 24 &&
            (ushort)(SpriteAim.LinkX - cur_sprite_x + 32) < 64 &&
            sign8((byte)(link_actual_vel_y - 1))) {
            link_electrocute_on_touch = 64;
            link_incapacitated_timer = 12;
            link_auxiliary_state = 1;
            link_give_damage = 2;
            link_actual_vel_x = 0;
            link_actual_vel_y = 48;
        }
    }

    static void EvilBarrier_Draw(int k) {
        DrawMultipleData[] kEvilBarrier_Dmd = {
            new(  0,  0, 0x00e8, 2), new(-29,  3, 0x00ca, 0), new(-29, 11, 0x00da, 0),
            new( 37,  3, 0x40ca, 0), new( 37, 11, 0x40da, 0), new(-24, -2, 0x00e6, 2),
            new( -8, -2, 0x00e6, 2), new(  8, -2, 0x40e6, 2), new( 24, -2, 0x40e6, 2),
            new(  0,  0, 0x00cc, 2), new(-29,  3, 0x00cb, 0), new(-29, 11, 0x00db, 0),
            new( 37,  3, 0x40cb, 0), new( 37, 11, 0x40db, 0), new(  0,  0, 0x00cc, 2),
            new(  0,  0, 0x00cc, 2), new(  0,  0, 0x00cc, 2), new(  0,  0, 0x00cc, 2),
            new(  0,  0, 0x00cc, 2), new(-29,  3, 0x00cb, 0), new(-29, 11, 0x00db, 0),
            new( 37,  3, 0x40cb, 0), new( 37, 11, 0x40db, 0), new(-24, -2, 0x80e6, 2),
            new( -8, -2, 0x80e6, 2), new(  8, -2, 0xc0e6, 2), new( 24, -2, 0xc0e6, 2),
            new(  0,  0, 0x00e8, 2), new(-29,  3, 0x00ca, 0), new(-29, 11, 0x00da, 0),
            new( 37,  3, 0x40ca, 0), new( 37, 11, 0x40da, 0), new(  0,  0, 0x00e8, 2),
            new(  0,  0, 0x00e8, 2), new(  0,  0, 0x00e8, 2), new(  0,  0, 0x00e8, 2),
            new(-29,  3, 0x00cb, 0), new(-29, 11, 0x00db, 0), new( 37,  3, 0x40cb, 0),
            new( 37, 11, 0x40db, 0), new( 37, 11, 0x40db, 0), new( 37, 11, 0x40db, 0),
            new( 37, 11, 0x40db, 0), new( 37, 11, 0x40db, 0), new( 37, 11, 0x40db, 0),
        };
        cur_sprite_y += 8;
        int idx = sprite_graphics[k] * 9;
        if (idx + 9 > kEvilBarrier_Dmd.Length) idx = 0;
        Sprite_DrawMultiple(k, kEvilBarrier_Dmd, idx, 9);
        Sprite_Get16BitCoords(k);
    }

    // Armos Crusher
    static void Sprite_ArmosCrusher(int k) {  // 9def7e
        sprite_oam_flags[k] = 7;
        bg1_y_offset = (ushort)(sprite_delay_aux4[k] != 0 ? ((sprite_delay_aux4[k] & 1) != 0 ? -1 : 1) : 0);
        switch (sprite_G[k]) {
        case 0:  // retarget
            Sprite_CheckDamageToAndFromLink(k);
            if ((sprite_delay_main[k] | sprite_z[k]) == 0) {
                Sprite_ApplySpeedTowardsLink(k, 32);
                sprite_z_vel[k] = 32;
                sprite_G[k]++;
                sprite_B[k] = (byte)link_x_coord;
                sprite_C[k] = (byte)(link_x_coord >> 8);
                sprite_E[k] = (byte)link_y_coord;
                sprite_head_dir[k] = (byte)(link_y_coord >> 8);
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x20);
            }
            break;
        case 1: { // approach target
            sprite_z_vel[k] += 3;
            bool advance = Sprite_CheckTileCollision(k) != 0;
            if (!advance) {
                Sprite_Get16BitCoords(k);
                ushort x, y;
                x = (ushort)(sprite_B[k] | sprite_C[k] << 8);
                y = (ushort)(sprite_E[k] | sprite_head_dir[k] << 8);
                advance = (ushort)(x - cur_sprite_x + 16) < 32 && (ushort)(y - cur_sprite_y + 16) < 32;
            }
            if (advance) {
                sprite_G[k]++;
                sprite_delay_main[k] = 16;
                sprite_x_vel[k] = 0;
                sprite_y_vel[k] = 0;
            }
            break;
        }
        case 2:  // hover
            sprite_z_vel[k] = 0;
            if (sprite_delay_main[k] == 0)
                sprite_G[k]++;
            break;
        case 3:  // crush
            sprite_z_vel[k] = unchecked((byte)-104);
            if (!sign8(sprite_z[k])) {
                sprite_delay_main[k] = 32;
                sprite_delay_aux4[k] = 32;
                sprite_G[k] = 0;
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0xc);
            }
            break;
        }
    }

    // Garnish helpers
    static void Sprite_CD_SpawnGarnish(int k) {
        if ((++sprite_subtype2[k] & 7) != 0) return;
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x14);
        int j = GarnishAllocOverwriteOld();
        garnish_active = garnish_type[j] = 0xc;
        garnish_sprite[j] = (byte)k;
        Garnish_SetX(j, Sprite_GetX(k));
        Garnish_SetY(j, (ushort)(Sprite_GetY(k) + 16));
        garnish_countdown[j] = 127;
    }

    static void Sprite_TrinexxFire_AddFireGarnish(int k) {
        if ((++sprite_subtype2[k] & 7) != 0) return;
        Misc.SpriteSfx_QueueSfx2WithPan(k, 0x2a);
        Garnish_FlameTrail(k, false);
    }

    static int Garnish_FlameTrail(int k, bool is_low) {
        int j = is_low ? GarnishAllocOverwriteOldLow() : GarnishAllocOverwriteOld();
        garnish_active = garnish_type[j] = 0x10;
        garnish_sprite[j] = (byte)k;
        Garnish_SetX(j, Sprite_GetX(k));
        Garnish_SetY(j, (ushort)(Sprite_GetY(k) + 16));
        garnish_countdown[j] = 127;
        return j;
    }

    // Vitreous smaller eyes spawn
    public static void Vitreous_SpawnSmallerEyes(int k) {
        sprite_G[k] = 9;
        sprite_graphics[k] = 4;
        int j = Sprite_SpawnDynamicallyEx(k, 0x4, out var info, 13);
        ReadOnlySpan<sbyte> kX = [8, 22, -8, -22, 0, 14, 19, 33, 26, -14, -19, -33, -26];
        ReadOnlySpan<sbyte> kY = [-8, -12, -8, -12, 0, -20, -1, -12, -24, -20, -1, -12, -24];
        ReadOnlySpan<sbyte> kGfx = [1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0];
        for (j = 13; j != 0; j--) {
            DungBigRoom.Spawned(j);   // port: a mod's big room
            RoomPictures.Spawned(j, k);
            sprite_state[j] = 9;
            sprite_type[j] = 0xbe;
            SpritePrep_LoadProperties(j);
            if (GameHost.Enemies.VitreousEyesEmpty) sprite_die_action[j] = 0;   // port: a mod
            sprite_floor[j] = 0;
            Sprite_SetX(j, (ushort)(info.r0_x + kX[j - 1]));
            Sprite_SetY(j, (ushort)(info.r2_y + kY[j - 1] + 32));
            sprite_A[j] = sprite_x_lo[j];
            sprite_B[j] = sprite_x_hi[j];
            sprite_C[j] = sprite_y_lo[j];
            sprite_D[j] = sprite_y_hi[j];
            sprite_ignore_projectile[j] = sprite_graphics[j] = (byte)kGfx[j - 1];
            sprite_subtype2[j] = (byte)((j - 1) * 8 + GetRandomNumber());
        }
    }

    // kTalkingTree_Gfx2_oob is {0, 2, 3, 1}; index 4 (delay 8) is an OOB read in the C: the reference DLL has 0x08 next.
    static readonly sbyte[] kTalkingTree_Gfx2_oob = {0, 2, 3, 1, 8};
    static readonly byte[] kTalkingTree_Msgs2 = { 0x82, 0x7d };
    // kTalkingTree_Msgs is {0x7e, 0x7f, 0x80, 0x81}; FindInByteArray can return -1: the reference DLL has 0x00 before it.
    static readonly byte[] kTalkingTree_Msgs_m1 = {0x00, 0x7e, 0x7f, 0x80, 0x81};
    static readonly byte[] kTalkingTree_Screens = {0x58, 0x5d, 0x72, 0x6b};
    static readonly byte[] kTalkingTree_Gfx = { 1, 2, 3, 1, 3, 1, 2, 3 };
    static readonly byte[] kTalkingTree_Delay = { 13, 13, 13, 11, 11, 6, 16, 8 };
    static void TalkingTree_Mouth(int k) {  // 9df956
        int j = 0;
        TalkingTree_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        sprite_flags4[k] = 0;
        switch (sprite_ai_state[k]) {
        case 0:
            sprite_graphics[k] = 0;
            if (Sprite_CheckDamageToLink_same_layer(k)) {
                Player.Link_CancelDash();
                link_incapacitated_timer = 16;
                ProjectSpeedRet pt = Sprite_ProjectSpeedTowardsLink(k, 48);
                link_actual_vel_y = pt.y;
                link_actual_vel_x = pt.x;
                Misc.SpriteSfx_QueueSfx3WithPan(k, 0x32);
                sprite_ai_state[k]++;
                sprite_delay_main[k] = 48;
            }
            break;
        case 1:
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k]++;
                sprite_delay_main[k] = 8;
            }
            sprite_graphics[k] = (byte)(sprite_delay_main[k] >> 1 & 3);
            break;
        case 2:
            sprite_graphics[k] = (byte)kTalkingTree_Gfx2_oob[sprite_delay_main[k] >> 1]; // zelda bug wtf
            if (sprite_delay_main[k] == 7)
                TalkingTree_SpawnBomb(k);
            if (sprite_delay_main[k] == 0)
                sprite_ai_state[k]++;
            break;
        case 3:
            sprite_flags4[k] = 7;
            if (sprite_A[k] == 0) {
                j = sprite_x_lo[k] >> 4 & 1 ^ 1;
                sprite_A[k] = (byte)j;
                if ((Sprite_ShowSolicitedMessage(k, kTalkingTree_Msgs2[j]) & 0x100) == 0)
                    sprite_A[k] = 0;
            } else {
                j = Util.FindInByteArray(kTalkingTree_Screens, OpenWorld.AreaOf(k), 4);
                Sprite_ShowMessageUnconditional(kTalkingTree_Msgs_m1[j + 1]);
                sprite_A[k] = 0;
            }
            if (sprite_delay_main[k] == 0) {
                sprite_B[k] = (byte)(j = sprite_B[k] + 1 & 7);
                sprite_graphics[k] = kTalkingTree_Gfx[j];
                sprite_delay_main[k] = kTalkingTree_Delay[j];
            }
            break;
        }
    }

    static void TalkingTree_SpawnBomb(int k) {
        int j = Sprite_SpawnDynamically(k, 0x4a, out var info);
        if (j >= 0) {
            Sprite_TransmuteToBomb(j);
            Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_delay_aux1[j] = 64;
            sprite_y_vel[j] = 24;
            sprite_z_vel[j] = 18;
        }
    }

    static readonly DrawMultipleData[] kTalkingTree_Dmd = {
        new(1, -1, 0x00e8, 0), new(1,  7, 0x00f8, 0), new(7, -1, 0x40e8, 0), new(7,  7, 0x40f8, 0),
        new(0, -1, 0x00e8, 0), new(0,  7, 0x00f8, 0), new(8, -1, 0x40e8, 0), new(8,  7, 0x40f8, 0),
        new(0,  0, 0x00e8, 0), new(0,  7, 0x00f8, 0), new(8,  0, 0x40e8, 0), new(8,  7, 0x40f8, 0),
    };
    static void TalkingTree_Draw(int k) {  // 9dfadb
        int g = sprite_graphics[k] - 1;
        if (g < 0)
            return;
        Sprite_DrawMultiplePlayerDeferred(k, kTalkingTree_Dmd, g * 4, 4);
    }

    static void RupeePull_SpawnPrize(int k) {
        ReadOnlySpan<sbyte> kXvel = [-18, -12, 12, 18];
        ReadOnlySpan<sbyte> kYvel = [16, 24, 24, 16];
        ReadOnlySpan<byte> kType = [0xd9, 0xda, 0xdb];
        if (num_sprites_killed != 0) {
            byte_7E0FB6 = (byte)(num_sprites_killed < 4 ? 0 :
                          number_of_times_hurt_by_sprites != 0 ? 1 : 2);
            tmp_counter = 3;
            do {
                int j = Sprite_SpawnDynamically(k, GameHost.Items.Prize(GameHost.Items.TreePullPrizes?[byte_7E0FB6] ?? kType[byte_7E0FB6]), out var info);   // port: Game.ItemFunctions
                if (j < 0) break;
                Sprite_SetSpawnedCoordinates(j, ref info);
                sprite_x_vel[j] = (byte)kXvel[tmp_counter];
                sprite_y_vel[j] = (byte)kYvel[tmp_counter];
                sprite_stunned[j] = 255;
                sprite_delay_aux4[j] = 32;
                sprite_delay_aux3[j] = 32;
                sprite_z_vel[j] = 32;
            } while (!sign8((byte)(--tmp_counter)));
        }
        num_sprites_killed = 0;
        number_of_times_hurt_by_sprites = 0;
    }

    static void OldMountainMan_Draw(int k) {
        DrawMultipleData[] kDmd0 = {
            new(0, 0, 0x00ac, 2), new(0, 8, 0x00ae, 2),
        };
        DrawMultipleData[] kDmd1 = {
            new( 0, 0, 0x0120, 2), new( 0, 8, 0x0122, 2),
            new( 0, 1, 0x0120, 2), new( 0, 9, 0x4122, 2),
            new( 0, 0, 0x0120, 2), new( 0, 8, 0x0122, 2),
            new( 0, 1, 0x0120, 2), new( 0, 9, 0x4122, 2),
            new(-2, 0, 0x0120, 2), new( 0, 8, 0x0122, 2),
            new(-2, 1, 0x0120, 2), new( 0, 9, 0x0122, 2),
            new( 2, 0, 0x4120, 2), new( 0, 8, 0x4122, 2),
            new( 2, 1, 0x4120, 2), new( 0, 9, 0x4122, 2),
        };
        ReadOnlySpan<byte> kDma = [0x20, 0xc0, 0x20, 0xc0, 0, 0xa0, 0, 0xa0, 0x40, 0x80, 0x40, 0x60, 0x40, 0x80, 0x40, 0x60];
        if (sprite_subtype2[k] != 2) {
            int j = sprite_D[k] * 4 + sprite_graphics[k] * 2;
            if (j + 1 < kDma.Length) {
                dma_var6 = (ushort)((dma_var6 & 0xff00) | kDma[j]);
                dma_var7 = (ushort)((dma_var7 & 0xff00) | kDma[j + 1]);
            }
            if (j + 2 > kDmd1.Length) j = 0;
            Sprite_DrawMultiplePlayerDeferred(k, kDmd1, j, 2);
        } else {
            Sprite_DrawMultiplePlayerDeferred(k, kDmd0, 0, 2);
        }
    }

    // Mad Batter Bolt
    static readonly sbyte[] kMadderBolt_X = {0, 4, 8, 12, 12, 4, 8, 0};
    static readonly sbyte[] kMadderBolt_Y = {0, 4, 8, 12, 12, 4, 8, 0};
    static void Sprite_MadBatterBolt(int k) {  // 9e8a96
        if ((sprite_subtype2[k] & 16) != 0)
            Oam_AllocateFromRegionB(4);
        SpriteDraw_SingleSmall(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        if (sprite_ai_state[k] == 0) {
            Sprite_MoveXY(k);
            if (sprite_delay_main[k] == 0)
                sprite_ai_state[k] = 1;
        } else {
            if (++sprite_ai_state[k] == 0)
                sprite_state[k] = 0;
            int j = ++sprite_subtype2[k];
            if ((j & 7) == 0)
                sound_effect_2 = 48;
            Sprite_SetX(k, (ushort)(link_x_coord + kMadderBolt_X[j >> 2 & 7]));
            Sprite_SetY(k, (ushort)(link_y_coord + kMadderBolt_Y[j >> 4 & 7]));
        }
    }

    // Antfairy draw
    static void SpriteDraw_Antfairy(int k) {
        DrawMultipleData[] kDmd = {
            new(4, 2, 0x02e1, 0), new(4, -3, 0x02e3, 0), new(-1, 2, 0x02e3, 0), new(9, 2, 0x02e3, 0), new(4, 7, 0x02e3, 0),
            new(4, 2, 0x02e1, 0), new(3, -3, 0x02e3, 0), new(9, 1, 0x02e3, 0), new(-1, 3, 0x02e3, 0), new(5, 7, 0x02e3, 0),
            new(4, 2, 0x02e1, 0), new(1, -3, 0x02e3, 0), new(9, -1, 0x02e3, 0), new(-1, 5, 0x02e3, 0), new(7, 7, 0x02e3, 0),
            new(4, 2, 0x02e1, 0), new(0, -2, 0x02e3, 0), new(8, -2, 0x02e3, 0), new(0, 6, 0x02e3, 0), new(8, 6, 0x02e3, 0),
            new(4, 2, 0x02e1, 0), new(7, -3, 0x02e3, 0), new(-1, -1, 0x02e3, 0), new(9, 5, 0x02e3, 0), new(1, 7, 0x02e3, 0),
            new(4, 2, 0x02e1, 0), new(5, -3, 0x02e3, 0), new(-1, 1, 0x02e3, 0), new(9, 3, 0x02e3, 0), new(3, 7, 0x02e3, 0),
        };
        if ((++sprite_subtype2[k] & 1 | submodule_index | flag_unk1) == 0) {
            if (++sprite_graphics[k] == 6) sprite_graphics[k] = 0;
        }
        Sprite_DrawMultiple(k, kDmd, sprite_graphics[k] * 5, 5);
    }

    // IceBall split
    static void IceBall_Split(int k) {
        ReadOnlySpan<sbyte> kXvel = [0, 32, 0, -32, 24, 24, -24, -24];
        ReadOnlySpan<sbyte> kYvel = [-32, 0, 32, 0, -24, 24, -24, 24];
        Misc.SpriteSfx_QueueSfx2WithPan(k, 0x1f);
        int b = FightDraws.Draw(FightDraws.Kholdstare) & 4;
        for (int i = 3; i >= 0; i--) {
            int j = Sprite_SpawnDynamically(k, 0xa4, out var info);
            if (j >= 0) {
                Sprite_SetSpawnedCoordinates(j, ref info);
                sprite_ai_state[j] = 1;
                sprite_graphics[j] = 1;
                sprite_C[j] = 1;
                sprite_z_vel[j] = 32;
                sprite_x_vel[j] = (byte)kXvel[i + b];
                sprite_y_vel[j] = (byte)kYvel[i + b];
                sprite_flags4[j] = 0x1c;
            }
        }
        tmp_counter = 0xff;
    }

    // Catfish helpers
    static void Catfish_RegurgitateMedallion(int k) {
        int j = Sprite_SpawnDynamically(k, 0xc0, out var info);
        if (j >= 0) {
            Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_x_vel[j] = VersionTables.Byte("kCatfish_MedallionXvel", 24);
            sprite_z_vel[j] = 48;
            sprite_A[j] = 17;
            Misc.SpriteSfx_QueueSfx2WithPan(j, 0x20);
            sprite_flags2[j] = 0x83;
            sprite_flags3[j] = 0x58;
            sprite_oam_flags[j] = 0x58 & 0xf;
            LoadGfx.DecodeAnimatedSpriteTile_variable(0x1c);
        }
    }

    static void Catfish_SpawnPlop(int k) {
        int j = Sprite_SpawnDynamically(k, 0xec, out var info);
        if (j >= 0) {
            Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_state[j] = 3;
            sprite_delay_main[j] = 15;
            sprite_ai_state[j] = 0;
            sprite_flags2[j] = 3;
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x28);
        }
    }

    static int Sprite_SpawnBomb(int k) {
        int j = Sprite_SpawnDynamically(k, 0x4a, out var info);
        if (j >= 0) {
            Sprite_SetSpawnedCoordinates(j, ref info);
            Sprite_TransmuteToBomb(j);
            sprite_delay_aux1[j] = 80;
            sprite_x_vel[j] = 24;
            sprite_z_vel[j] = 48;
        }
        return j;
    }

    static void Sprite_Zora_RegurgitateFlippers(int k) {
        int j = Sprite_SpawnDynamically(k, 0xc0, out var info);
        if (j < 0) return;
        Sprite_SetSpawnedCoordinates(j, ref info);
        sprite_z_vel[j] = 32;
        sprite_y_vel[j] = 16;
        sprite_A[j] = 30;
        Misc.SpriteSfx_QueueSfx2WithPan(j, 0x20);
        sprite_flags2[j] = 0x83;
        sprite_flags3[j] = 0x54;
        sprite_oam_flags[j] = 0x54 & 15;
        sprite_delay_aux3[j] = 0x30;
        LoadGfx.DecodeAnimatedSpriteTile_variable(0x11);
    }

    static void Goriya_Draw(int k) {
        DrawMultipleData[] kGoriya_Dmd2 = {
            new(10, 4, 0x4077, 0), new(-2, 4, 0x0077, 0), new(4, 4, 0x0076, 0),
        };
        DrawMultipleData[] kGoriya_Dmd = {
            new(-4, -8, 0x0044, 2), new(12, -8, 0x4044, 0), new(-4,  8, 0x0064, 0), new( 4,  0, 0x4054, 2),
            new(-4, -8, 0x0044, 2), new(12, -8, 0x4044, 0), new(-4,  8, 0x4074, 0), new( 4,  0, 0x4062, 2),
            new(-4, -8, 0x0044, 0), new( 4, -8, 0x4044, 2), new(-4,  0, 0x0062, 2), new(12,  8, 0x4064, 0),
            new(-4, -8, 0x0046, 2), new(12, -8, 0x4046, 0), new(-4,  8, 0x0066, 0), new( 4,  0, 0x4056, 2),
            new(-4, -8, 0x0046, 2), new(12, -8, 0x4046, 0), new(-4,  8, 0x4075, 0), new( 4,  0, 0x406a, 2),
            new(-4, -8, 0x0046, 0), new( 4, -8, 0x4046, 2), new(-4,  0, 0x006a, 2), new(12,  8, 0x0075, 0),
            new(-2, -8, 0x004e, 2), new( 0,  0, 0x006c, 2),
            new(-2, -7, 0x004e, 2), new( 0,  0, 0x006e, 2),
            new( 2, -8, 0x404e, 2), new( 0,  0, 0x406c, 2),
            new( 2, -7, 0x404e, 2), new( 0,  0, 0x406e, 2),
        };
        ReadOnlySpan<byte> kGoriyaDmdOffs = [0, 4, 8, 12, 16, 20, 24, 26, 28, 30, 32];
        if (sprite_delay_aux1[k] != 0 && sprite_D[k] != 3)
            Sprite_DrawMultiple(k, kGoriya_Dmd2, sprite_D[k], 1);
        oam_cur_ptr += 4; oam_ext_cur_ptr++;
        int g = sprite_graphics[k];
        PrepOamCoordsRet info = default;
        Sprite_DrawMultiple(k, kGoriya_Dmd, kGoriyaDmdOffs[g], kGoriyaDmdOffs[g + 1] - kGoriyaDmdOffs[g], ref info);
        sprite_flags2[k]--;
        SpriteDraw_Shadow(k, ref info);
        sprite_flags2[k]++;
    }

    static void Toppo_Flustered(int k) {
        sprite_flags2[k] = 130;
        sprite_ignore_projectile[k] = 130;
        sprite_flags3[k] = 73;
        if (sprite_subtype[k] == 0) {
            if (Sprite_CheckDamageToLink(k)) {
                dialogue_message_index = 0x174;
                Sprite_ShowMessageMinimal();
                sprite_subtype[k] = 1;
            }
        } else if (sprite_subtype[k] < 16) {
            sprite_subtype[k]++;
        } else if (sprite_subtype[k] == 16) {
            sprite_flags5[k] = 0;
            sprite_state[k] = 6;
            sprite_delay_main[k] = 15;
            sprite_flags2[k] += 4;
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x15);
            int j = Sprite_SpawnDynamically(k, 0x4d, out var info);
            if (j >= 0) {
                Sprite_SetSpawnedCoordinates(j, ref info);
                ForcePrizeDrop(j, 6, 6);
            }
            sprite_subtype[k]++;
        }
        sprite_graphics[k] = (byte)((((++sprite_subtype2[k]) & 4) >> 2) + 3);
    }

    // Spawn fire phlegm
    private static readonly sbyte[] kSpawnFirePhlegm_Xvel_C = { 48, -48, 0, 0 };   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly sbyte[] kSpawnFirePhlegm_Yvel_C = { 0, 0, 48, -48 };
    static int Sprite_SpawnFirePhlegm(int k) {
        ReadOnlySpan<sbyte> kX = [16, -8, 4, 4];
        ReadOnlySpan<sbyte> kY = [-2, -2, 8, -20];
        sbyte[] kXvel = VersionTables.SBytes("kSpawnFirePhlegm_Xvel", kSpawnFirePhlegm_Xvel_C);
        sbyte[] kYvel = VersionTables.SBytes("kSpawnFirePhlegm_Yvel", kSpawnFirePhlegm_Yvel_C);
        int j = Sprite_SpawnDynamically(k, 0xa5, out var info);
        if (j >= 0) {
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x5);
            Sprite_SetSpawnedCoordinates(j, ref info);
            int i = sprite_D[k];
            Sprite_SetX(j, (ushort)(info.r0_x + kX[i]));
            Sprite_SetY(j, (ushort)(info.r2_y + kY[i]));
            sprite_x_vel[j] = (byte)kXvel[i];
            sprite_y_vel[j] = (byte)kYvel[i];
            sprite_flags3[j] |= 0x40;
            sprite_defl_bits[j] = 0x40;
            sprite_flags2[j] = 0x21;
            sprite_B[j] = 0x21;
            sprite_oam_flags[j] = 2;
            sprite_flags4[j] = 0x14;
            sprite_ignore_projectile[j] = 20;
            sprite_bump_damage[j] = 37;
            if (GameHost.Items.ShieldLevel(link_shield_type) >= 3) sprite_flags5[j] = 0x20;
        }
        return j;
    }

    static void Stalfos_ThrowBone(int k) {
        int j = Sprite_SpawnDynamically(k, 0xa7, out var info);
        if (j >= 0) {
            sprite_A[j] = 1;
            Sprite_SetSpawnedCoordinates(j, ref info);
            Sprite_ApplySpeedTowardsLink(j, 32);
            sprite_flags2[j] = 0x21;
            sprite_ignore_projectile[j] = 33;
            sprite_flags3[j] |= 0x40;
            sprite_defl_bits[j] = 0x48;
            sprite_delay_main[j] = 16;
            sprite_flags4[j] = 0x14;
            sprite_oam_flags[j] = 7;
            sprite_bump_damage[j] = 32;
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x2);
        }
    }

    // Zirro drop bomb
    static readonly sbyte[] kBomber_SpawnPellet_X = {14, -6, 4, 4};
    static readonly sbyte[] kBomber_SpawnPellet_Y = {7, 7, 12, -4};
    static void Zirro_DropBomb(int k) {  // 9e8f81
        int j = Sprite_SpawnDynamically(k, 0xa8, out SpriteSpawnInfo info);
        if (j >= 0) {
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x20);
            sprite_z[j] = info.r4_z;
            int i = sprite_D[j];
            Sprite_SetX(j, (ushort)(info.r0_x + kBomber_SpawnPellet_X[i]));
            Sprite_SetY(j, (ushort)(info.r2_y + kBomber_SpawnPellet_Y[i]));
            sprite_x_vel[j] = (byte)kFluteBoyAnimal_Xvel[i];
            sprite_y_vel[j] = (byte)kZazak_Yvel[i];
            sprite_A[j] = 1;
            sprite_ignore_projectile[j] = 1;
            sprite_flags4[j] = 9;
            sprite_flags3[j] = 0x33;
            sprite_oam_flags[j] = 0x33 & 15;
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_9B_Wizzrobe  (line 20831)
    // -----------------------------------------------------------------------
    static void Sprite_9B_Wizzrobe(int k)
    {
        int j;
        if (sprite_C[k] != 0)
        {
            Sprite_Wizzbeam(k);
            return;
        }
        if (sprite_ai_state[k] == 0 || ((sprite_ai_state[k] & 1) != 0 && (sprite_delay_main[k] & 1) != 0))
        {
            PrepOamCoordsRet info = default;
            Sprite.Sprite_PrepOamCoord(k, ref info);
        }
        else
        {
            Wizzrobe_Draw(k);
        }
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        sprite_ignore_projectile[k] = 1;
        switch (sprite_ai_state[k])
        {
            case 0: // cloaked
            {
                if (sprite_delay_main[k] == 0)
                {
                    sprite_y_vel[k] = sprite_x_vel[k] = 1;
                    if (Sprite.Sprite_CheckTileCollision(k) == 0)
                    {
                        ReadOnlySpan<byte> kWizzrobe_Cloak_Gfx = [4, 2, 0, 6];
                        sprite_ai_state[k] = 1;
                        sprite_delay_main[k] = 63;
                        sprite_D[k] = (byte)(j = Sprite.Sprite_DirectionToFaceLink(k));
                        sprite_graphics[k] = kWizzrobe_Cloak_Gfx[j];
                    }
                    else
                    {
                        sprite_state[k] = 0;
                    }
                }
                break;
            }
            case 1: // phasing in
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 2;
                    sprite_delay_main[k] = 63;
                }
                break;
            case 2: // attack
            {
                ReadOnlySpan<byte> kWizzrobe_Attack_Gfx = [0, 1, 1, 1, 1, 1, 1, 0];
                ReadOnlySpan<byte> kWizzrobe_Attack_DirGfx = [4, 2, 0, 6];
                sprite_ignore_projectile[k] = 0;
                Sprite.Sprite_CheckDamageToAndFromLink(k);
                j = sprite_delay_main[k];
                if (j == 0)
                {
                    sprite_ai_state[k] = 3;
                    sprite_delay_main[k] = 63;
                    return;
                }
                if (j == 32)
                    Wizzrobe_FireBeam(k);
                sprite_graphics[k] = (byte)(kWizzrobe_Attack_Gfx[j >> 3] + kWizzrobe_Attack_DirGfx[sprite_D[k]]);
                break;
            }
            case 3: // phasing out
                if (sprite_delay_main[k] == 0)
                {
                    if (sprite_B[k] != 0)
                        sprite_state[k] = 0;
                    sprite_ai_state[k] = 0;
                    sprite_delay_main[k] = (byte)((GetRandomNumber() & 31) + 32);
                }
                break;
        }
    }

    static void Wizzrobe_FireBeam(int k)
    {
        ReadOnlySpan<sbyte> kWizzrobe_Beam_XYvel = [32, -32, 0, 0, 32, -32];
        int j = Sprite.Sprite_SpawnDynamically(k, 0x9b, out SpriteSpawnInfo info);
        if (j >= 0)
        {
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x36);
            sprite_C[j] = 1;
            sprite_ignore_projectile[j] = 1;
            Sprite.Sprite_SetX(j, info.r0_x + 4);
            Sprite.Sprite_SetY(j, info.r2_y);
            int i = sprite_D[k];
            sprite_x_vel[j] = (byte)kWizzrobe_Beam_XYvel[i];
            sprite_y_vel[j] = (byte)kWizzrobe_Beam_XYvel[i + 2];
            sprite_defl_bits[j] = 0x48;
            sprite_oam_flags[j] = 2;
            sprite_flags5[j] = (byte)(GameHost.Items.ShieldLevel(link_shield_type) == 3 ? 0x20 : 0);
            sprite_flags4[j] = 0x14;
        }
    }

    static void Sprite_Wizzbeam(int k)
    {
        Wizzbeam_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        sprite_oam_flags[k] ^= 6;
        sprite_subtype2[k]++;
        if (sprite_ai_state[k] == 0)
            Sprite.Sprite_CheckDamageToLink(k);
        Sprite.Sprite_MoveXY(k);
        if (Sprite.Sprite_CheckTileCollision(k) != 0)
            sprite_state[k] = 0;
    }

    static void Wizzrobe_Draw(int k)
    {
        DrawMultipleData[] kDmd = {
            new(0, -8, 0x00b2, 0), new(8, -8, 0x00b3, 0), new(0, 0, 0x0088, 2),
            new(0, -8, 0x00b2, 0), new(8, -8, 0x00b3, 0), new(0, 0, 0x0086, 2),
            new(0, -8, 0x00b2, 0), new(8, -8, 0x00b3, 0), new(0, 0, 0x008c, 2),
            new(0, -8, 0x00b2, 0), new(8, -8, 0x00b3, 0), new(0, 0, 0x008a, 2),
            new(0, -8, 0x00b2, 0), new(8, -8, 0x00b3, 0), new(0, 0, 0x408c, 2),
            new(0, -8, 0x00b2, 0), new(8, -8, 0x00b3, 0), new(0, 0, 0x408a, 2),
            new(0, -8, 0x00b2, 0), new(8, -8, 0x00b3, 0), new(0, 0, 0x00a4, 2),
            new(0, -8, 0x00b2, 0), new(8, -8, 0x00b3, 0), new(0, 0, 0x008e, 2),
        };
        int idx = sprite_graphics[k] * 3;
        if (idx + 3 > kDmd.Length) idx = 0;
        Sprite.Sprite_DrawMultiple(k, kDmd, idx, 3);
    }

    // -----------------------------------------------------------------------
    // Sprite_9A_Kyameron  (line 20916)
    // -----------------------------------------------------------------------
    static void Sprite_9A_Kyameron(int k)
    {
        PrepOamCoordsRet info = default;
        if (sprite_ai_state[k] == 0)
            Sprite.Sprite_PrepOamCoord(k, ref info);
        else
            Kyameron_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        sprite_ignore_projectile[k] = 1;
        switch (sprite_ai_state[k])
        {
            case 0: // reset
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 1;
                    sprite_delay_main[k] = (byte)((GetRandomNumber() & 63) + 96);
                    sprite_x_lo[k] = sprite_A[k];
                    sprite_x_hi[k] = sprite_B[k];
                    sprite_y_lo[k] = sprite_C[k];
                    sprite_y_hi[k] = sprite_head_dir[k];
                    sprite_subtype2[k] = 5;
                    sprite_graphics[k] = 8;
                }
                break;
            case 1: // puddleup
                if (sprite_delay_main[k] == 0)
                {
                    sprite_delay_main[k] = 31;
                    sprite_ai_state[k] = 2;
                }
                if (sign8(--sprite_subtype2[k]))
                {
                    sprite_subtype2[k] = 5;
                    sprite_graphics[k] = (byte)(((sprite_graphics[k] + 1) & 3) + 8);
                }
                break;
            case 2: // coagulate
            {
                ReadOnlySpan<sbyte> kKyameron_Coagulate_Gfx = [4, 7, 14, 13, 12, 6, 6, 5];
                ReadOnlySpan<sbyte> kKyameron_Xvel = [32, -32, 32, -32];
                ReadOnlySpan<sbyte> kKyameron_Yvel = [32, 32, -32, -32];
                int j = sprite_delay_main[k];
                if (j == 0)
                {
                    sprite_ai_state[k] = 3;
                    j = Sprite.Sprite_IsBelowLink(k).a * 2 + Sprite.Sprite_IsRightOfLink(k).a;
                    sprite_x_vel[k] = (byte)kKyameron_Xvel[j];
                    sprite_y_vel[k] = (byte)kKyameron_Yvel[j];
                }
                else
                {
                    if (j == 7)
                        Sprite.Sprite_SetY(k, Sprite.Sprite_GetY(k) - 29);
                    sprite_graphics[k] = (byte)kKyameron_Coagulate_Gfx[j >> 2];
                }
                break;
            }
            case 3: // moving
            {
                ReadOnlySpan<byte> kKyameron_Moving_Gfx = [3, 2, 1, 0];
                sprite_ignore_projectile[k] = 0;
                if (!Sprite.Sprite_CheckDamageToAndFromLink(k))
                {
                    Sprite.Sprite_MoveXY(k);
                    int j = Sprite.Sprite_CheckTileCollision(k);
                    if ((j & 3) != 0)
                    {
                        sprite_x_vel[k] = (byte)(-(sbyte)sprite_x_vel[k]);
                        sprite_anim_clock[k]++;
                    }
                    if ((j & 12) != 0)
                    {
                        sprite_y_vel[k] = (byte)(-(sbyte)sprite_y_vel[k]);
                        sprite_anim_clock[k]++;
                    }
                    if (sprite_anim_clock[k] < 3)
                        goto skip_sound;
                }
                sprite_ai_state[k] = 4;
                sprite_delay_main[k] = 15;
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x28);
            skip_sound:
                sprite_graphics[k] = kKyameron_Moving_Gfx[(++sprite_subtype2[k]) >> 3 & 3];
                if (((k ^ frame_counter) & 7) == 0)
                {
                    ushort x = (ushort)((GetRandomNumber() & 0xf) - 4);
                    ushort y = (ushort)((GetRandomNumber() & 0xf) - 4);
                    Sprite.Sprite_GarnishSpawn_Sparkle(k, x, y);
                }
                break;
            }
            case 4: // disperse
                if (sprite_delay_main[k] == 0)
                {
                    sprite_anim_clock[k] = 0;
                    sprite_ai_state[k] = 0;
                    sprite_z[k] = 0;
                    sprite_delay_main[k] = 64;
                }
                else
                {
                    sprite_graphics[k] = (byte)((sprite_delay_main[k] >> 2) + 15);
                }
                break;
        }
    }

    static readonly byte[] kKyameron_OamFlags = { 0x40, 0, 0, 0, 0, 0, 0, 0, 0, 0x40, 0xc0, 0x80 };
    static readonly DrawMultipleData[] kKyameron_Dmd =
    {
        new( 1,   8, 0x00b4, 0), new( 7,   8, 0x00b5, 0), new( 4,  -3, 0x0086, 0), new( 0, -13, 0x80a2, 2),
        new( 2,   8, 0x00b4, 0), new( 6,   8, 0x00b5, 0), new( 4,  -6, 0x0096, 0), new( 0, -20, 0x00a2, 2),
        new( 4,  -1, 0x0096, 0), new( 0, -27, 0x00a2, 2), new( 0, -27, 0x00a2, 2), new( 0, -27, 0x00a2, 2),
        new(-6,  -6, 0x01df, 0), new(14,  -6, 0x41df, 0), new(-6,  14, 0x81df, 0), new(14,  14, 0xc1df, 0),
        new(-6,  -6, 0x0096, 0), new(14,  -6, 0x4096, 0), new(-6,  14, 0x8096, 0), new(14,  14, 0xc096, 0),
        new(-4,  -4, 0x018d, 0), new(12,  -4, 0x418d, 0), new(-4,  12, 0x818d, 0), new(12,  12, 0xc18d, 0),
        new( 0,   0, 0x018d, 0), new( 8,   0, 0x418d, 0), new( 0,   8, 0x818d, 0), new( 8,   8, 0xc18d, 0),
    };

    static void Kyameron_Draw(int k)
    {
        int j = sprite_graphics[k];
        if (j < 12)
        {
            byte bak = sprite_oam_flags[k];
            sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & 0x3f) | kKyameron_OamFlags[j]);
            Sprite.SpriteDraw_SingleLarge(k);
            sprite_oam_flags[k] = bak;
        }
        else
        {
            Sprite.Sprite_DrawMultiple(k, kKyameron_Dmd, (j - 12) * 4, 4);
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_99_Pengator  (line 21052)
    // -----------------------------------------------------------------------
    static readonly byte[] kPengator_Gfx = { 5, 0, 10, 15 };

    static void Sprite_99_Pengator(int k)
    {
        sprite_graphics[k] = (byte)(sprite_A[k] + kPengator_Gfx[sprite_D[k]]);
        Pengator_Draw(k);
        if (sprite_F[k] != 0 || (sprite_wallcoll[k] & 15) != 0)
        {
            sprite_ai_state[k] = 0;
            sprite_x_vel[k] = 0;
            sprite_y_vel[k] = 0;
        }
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        Sprite.Sprite_MoveXYZ(k);
        sprite_z_vel[k] = (byte)(sprite_z_vel[k] - 2);
        if (sign8(sprite_z[k]))
        {
            sprite_z_vel[k] = 0;
            sprite_z[k] = 0;
        }
        Sprite.Sprite_CheckTileCollision(k);
        switch (sprite_ai_state[k])
        {
            case 0: // face player
                sprite_D[k] = Sprite.Sprite_DirectionToFaceLink(k);
                sprite_ai_state[k] = 1;
                break;
            case 1: // speedup
            {
                if (((k ^ frame_counter) & 3) == 0)
                {
                    ReadOnlySpan<sbyte> kPengator_XYVel = [1, -1, 0, 0, 1, -1];
                    bool flag = false;
                    int j = sprite_D[k];
                    if (sprite_x_vel[k] != (byte)kFluteBoyAnimal_Xvel[j])
                    { sprite_x_vel[k] = (byte)(sprite_x_vel[k] + kPengator_XYVel[j]); flag = true; }
                    if (sprite_y_vel[k] != (byte)kZazak_Yvel[j])
                    { sprite_y_vel[k] = (byte)(sprite_y_vel[k] + kPengator_XYVel[j + 2]); flag = true; }
                    if (!flag)
                    {
                        sprite_delay_main[k] = 15;
                        sprite_ai_state[k] = 2;
                    }
                }
                sprite_A[k] = (byte)((frame_counter & 4) >> 2);
                break;
            }
            case 2: // jump
            {
                ReadOnlySpan<byte> kPengator_Jump = [4, 4, 3, 2];
                if (sprite_delay_main[k] == 0)
                    sprite_ai_state[k]++;
                else if (sprite_delay_main[k] == 5)
                    sprite_z_vel[k] = 24;
                sprite_A[k] = kPengator_Jump[sprite_delay_main[k] >> 2];
                break;
            }
            case 3: // slide and sparkle
            {
                if (((k ^ frame_counter) & 7 | sprite_z[k]) == 0)
                {
                    ReadOnlySpan<sbyte> kPengator_Garnish_Y = [8, 10, 12, 14, 12, 12, 12, 12];
                    ReadOnlySpan<sbyte> kPengator_Garnish_X = [4, 4, 4, 4, 0, 4, 8, 12];
                    int i = sprite_D[k];
                    int x = kPengator_Garnish_X[(GetRandomNumber() & 3) + (i >= 2 ? 4 : 0)];
                    int y = kPengator_Garnish_Y[(GetRandomNumber() & 3) + (i >= 2 ? 4 : 0)];
                    Sprite.Sprite_GarnishSpawn_Sparkle_limited(k, (ushort)x, (ushort)y);
                }
                break;
            }
        }
    }

    static readonly DrawMultipleData[] kPengator_Dmd0 =
    {
        new(-1, -8, 0x0082, 2), new( 0,  0, 0x0088, 2),
        new(-1, -7, 0x0082, 2), new( 0,  0, 0x008a, 2),
        new(-3, -6, 0x0082, 2), new( 0,  0, 0x0088, 2),
        new(-6, -4, 0x0082, 2), new( 0,  0, 0x008a, 2),
        new(-4,  0, 0x00a2, 2), new( 4,  0, 0x00a3, 2),
        new( 1, -8, 0x4082, 2), new( 0,  0, 0x4088, 2),
        new( 1, -7, 0x4082, 2), new( 0,  0, 0x408a, 2),
        new( 3, -6, 0x4082, 2), new( 0,  0, 0x4088, 2),
        new( 6, -4, 0x4082, 2), new( 0,  0, 0x408a, 2),
        new( 4,  0, 0x40a2, 2), new(-4,  0, 0x40a3, 2),
        new( 0, -7, 0x0080, 2), new( 0,  0, 0x0086, 2),
        new( 0, -7, 0x4080, 2), new( 0,  0, 0x4086, 2),
        new( 0, -4, 0x0080, 2), new( 0,  0, 0x0086, 2),
        new( 0, -1, 0x0080, 2), new( 0,  0, 0x0086, 2),
        new(-8,  0, 0x008e, 2), new( 8,  0, 0x408e, 2),
        new( 0, -8, 0x0084, 2), new( 0,  0, 0x008c, 2),
        new( 0, -8, 0x4084, 2), new( 0,  0, 0x408c, 2),
        new( 0, -7, 0x0084, 2), new( 0,  0, 0x008c, 2),
        new( 0,  0, 0x408c, 2), new( 0, -6, 0x4084, 2),
        new(-8,  0, 0x00a0, 2), new( 8,  0, 0x40a0, 2),
    };
    static readonly DrawMultipleData[] kPengator_Dmd1 =
    {
        new(0, 16, 0x00b5, 0), new(8, 16, 0x40b5, 0),
        new(0, -8, 0x00a5, 0), new(8, -8, 0x40a5, 0),
    };

    static void Pengator_Draw(int k)
    {
        PrepOamCoordsRet info = default;
        Sprite.Sprite_DrawMultiple(k, kPengator_Dmd0, sprite_graphics[k] * 2, 2, ref info);
        int i = 0;
        if (sprite_graphics[k] == 14 || (sprite_graphics[k] == 19 && (i = 1) == 1))
        {
            oam_cur_ptr += 8; oam_ext_cur_ptr += 2;
            Sprite.Sprite_DrawMultiple(k, kPengator_Dmd1, i * 2, 2, ref info);
        }
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // -----------------------------------------------------------------------
    // Sprite_LaserBeam / Sprite_95_LaserEyeLeft  (line 21175)
    // -----------------------------------------------------------------------
    static void Sprite_LaserBeam(int k)
    {
        Sprite.SpriteDraw_SingleSmall(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        LaserBeam_BuildUpGarnish(k);
        Sprite.Sprite_MoveXY(k);
        Sprite.Sprite_CheckDamageToLink_same_layer(k);
        if (sprite_delay_main[k] == 0 && Sprite.Sprite_CheckTileCollision(k) != 0)
        {
            sprite_state[k] = 0;
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x26);
        }
    }

    static void LaserBeam_BuildUpGarnish(int k)
    {
        int j = Sprite.GarnishAllocOverwriteOld();
        garnish_type[j] = 4;
        garnish_active = 4;
        Sprite.Garnish_SetX(j, Sprite.Sprite_GetX(k));
        Sprite.Garnish_SetY(j, Sprite.Sprite_GetY(k) + 16);
        garnish_countdown[j] = 16;
        garnish_oam_flags[j] = sprite_graphics[k];
        garnish_sprite[j] = (byte)k;
        garnish_floor[j] = sprite_floor[k];
    }

    static readonly byte[] kLaserEye_Dirs = { 2, 3, 0, 1 };

    // -----------------------------------------------------------------------
    // Sprite_94_Pirogusu  (line 21291)
    // -----------------------------------------------------------------------
    static void Sprite_94_Pirogusu(int k)
    {
        ReadOnlySpan<byte> kPirogusu_A0 = [2, 3, 0, 1];
        ReadOnlySpan<byte> kPirogusu_A1 = [9, 11, 5, 7, 5, 11, 7, 9];
        ReadOnlySpan<byte> kPirogusu_A2 = [16, 17, 18, 19, 12, 13, 14, 15];
        ReadOnlySpan<sbyte> kPirogusu_XYvel = [0, 0, 4, -4, 0, 0];
        ReadOnlySpan<sbyte> kPirogusu_XYvel2 = [2, -2, 0, 0, 2, -2];
        ReadOnlySpan<sbyte> kPirogusu_XYvel3 = [24, -24, 0, 0, 24, -24];

        if (sprite_E[k] != 0)
        {
            Sprite_94_Tile(k);
            return;
        }
        sprite_obj_prio[k] |= 0x30;
        Pirogusu_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        switch (sprite_ai_state[k])
        {
            case 0: // wriggle in hole
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 1;
                    sprite_delay_main[k] = 31;
                }
                sprite_ignore_projectile[k] = sprite_delay_main[k];
                sprite_A[k] = kPirogusu_A0[sprite_D[k]];
                break;
            case 1: // emerge
            {
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 2;
                    sprite_delay_main[k] = 32;
                    sprite_ignore_projectile[k] = 0;
                    Sprite.Sprite_ZeroVelocity_XY(k);
                }
                else
                {
                    sprite_A[k] = kPirogusu_A1[(sprite_delay_main[k] >> 3 & 1) | (sprite_D[k] << 1)];
                    int j = sprite_D[k];
                    sprite_x_vel[k] = (byte)kPirogusu_XYvel[j + 2];
                    sprite_y_vel[k] = (byte)kPirogusu_XYvel[j];
                    Sprite.Sprite_MoveXY(k);
                }
                break;
            }
            case 2: // splash into play
            {
                Sprite.Sprite_CheckDamageToAndFromLink(k);
                Sprite.Sprite_MoveXY(k);
                int j = sprite_D[k];
                sprite_x_vel[k] = (byte)(sprite_x_vel[k] + kPirogusu_XYvel2[j]);
                sprite_y_vel[k] = (byte)(sprite_y_vel[k] + kPirogusu_XYvel2[j + 2]);
                if (sprite_delay_main[k] == 0)
                {
                    Sprite.Sprite_SpawnSmallSplash(k);
                    sprite_delay_aux1[k] = 16;
                    sprite_ai_state[k] = 3;
                }
                sprite_A[k] = kPirogusu_A2[(frame_counter >> 2 & 1) | (sprite_D[k] << 1)];
                break;
            }
            case 3: // swim
            {
                if (Sprite.Sprite_ReturnIfRecoiling(k))
                    return;
                Sprite.Sprite_CheckDamageToAndFromLink(k);
                sprite_A[k] = (byte)(kPirogusu_A2[(frame_counter >> 2 & 1) | (sprite_D[k] << 1)] + 8);
                if (sprite_delay_aux1[k] == 0)
                {
                    Pirogusu_SpawnSplash(k);
                    Sprite.Sprite_MoveXY(k);
                    if ((Sprite.Sprite_CheckTileCollision(k) & 15) != 0)
                    {
                        ReadOnlySpan<byte> kPirogusu_Dir = [2, 3, 2, 3, 0, 1, 0, 1];
                        sprite_D[k] = kPirogusu_Dir[sprite_D[k] << 1 | (GetRandomNumber() & 1)];
                    }
                    int j = sprite_D[k];
                    sprite_x_vel[k] = (byte)kPirogusu_XYvel3[j];
                    sprite_y_vel[k] = (byte)kPirogusu_XYvel3[j + 2];
                }
                break;
            }
        }
    }

    static void Pirogusu_SpawnSplash(int k)
    {
        ReadOnlySpan<byte> kPirogusu_Tab0 = [3, 4, 5, 4];
        if (((k ^ frame_counter) & 3) != 0)
            return;
        int x = kPirogusu_Tab0[GetRandomNumber() & 3];
        int y = kPirogusu_Tab0[GetRandomNumber() & 3];
        int j = Sprite.GarnishAllocLow();
        if (j >= 0)
        {
            garnish_type[j] = 11;
            garnish_active = 11;
            Sprite.Garnish_SetX(j, Sprite.Sprite_GetX(k) + x);
            Sprite.Garnish_SetY(j, Sprite.Sprite_GetY(k) + y + 16);
            garnish_countdown[j] = 15;
        }
    }

    static void Pirogusu_Draw(int k)
    {
        byte[] kPirogusu_OamFlags =
        {
            0, 0x80, 0x40, 0, 0, 0, 0, 0x80, 0x80, 0xc0, 0x40, 0x40, 0, 0x40, 0x80, 0xc0,
            0x40, 0xc0, 0, 0x80, 0, 0x40, 0x80, 0xc0, 0x40, 0xc0, 0, 0x80,
        };
        byte[] kPirogusu_Gfx =
        {
            0, 0, 1, 1, 2, 3, 4, 3, 2, 3, 4, 3, 5, 5, 5, 5,
            7, 7, 7, 7, 6, 6, 6, 6, 8, 8, 8, 8,
        };
        int j = sprite_A[k];
        sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & 0x3f) | kPirogusu_OamFlags[j]);
        sprite_graphics[k] = kPirogusu_Gfx[j];
        if (j < 4)
        {
            cur_sprite_x += 4; cur_sprite_y += 4;
            Sprite.SpriteDraw_SingleSmall(k);
        }
        else
        {
            Sprite.SpriteDraw_SingleLarge(k);
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_91_StalfosKnight  (line 21449)
    // -----------------------------------------------------------------------
    static void Sprite_91_StalfosKnight(int k)
    {
        int j;
        if (sprite_ai_state[k] == 0)
        {
            PrepOamCoordsRet info = default;
            Sprite.Sprite_PrepOamCoord(k, ref info);
        }
        else
        {
            StalfosKnight_Draw(k);
        }
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if ((sprite_hit_timer[k] & 127) == 1)
        {
            sprite_hit_timer[k] = 0;
            sprite_ai_state[k] = 6;
            sprite_delay_main[k] = 255;
            sprite_x_vel[k] = 0;
            sprite_y_vel[k] = 0;
            enemy_damage_data[0x918] = 2;
        }
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        switch (sprite_ai_state[k])
        {
            case 0: // waiting for player
            {
                sprite_flags4[k] = 9;
                sprite_ignore_projectile[k] = 9;
                byte bak0 = sprite_flags2[k];
                sprite_flags2[k] |= 128;
                bool flag = Sprite.Sprite_CheckDamageToLink(k);
                sprite_flags2[k] = bak0;
                if (flag)
                {
                    sprite_z[k] = 144;
                    sprite_ai_state[k] = 1;
                    sprite_head_dir[k] = 2;
                    sprite_graphics[k] = 2;
                    Misc.SpriteSfx_QueueSfx2WithPan(k, 0x20);
                }
                break;
            }
            case 1: // falling
            {
                byte old_z = sprite_z[k];
                Sprite.Sprite_MoveZ(k);
                if (!sign8((byte)(sprite_z_vel[k] + 64)))
                    sprite_z_vel[k] = (byte)(sprite_z_vel[k] - 3);
                if (sign8((byte)(old_z ^ sprite_z[k])) && sign8(sprite_z[k]))
                {
                    sprite_ai_state[k] = 2;
                    sprite_ignore_projectile[k] = 0;
                    sprite_z[k] = 0;
                    sprite_z_vel[k] = 0;
                    sprite_delay_main[k] = 63;
                }
                break;
            }
            case 2:
            {
                ReadOnlySpan<byte> kStalfosKnight_Case2_Gfx = [0, 1];
                enemy_damage_data[0x918] = 0;
                Sprite.Sprite_CheckDamageToAndFromLink(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 3;
                    sprite_B[k] = (byte)(GetRandomNumber() & 63);
                    sprite_delay_main[k] = 127;
                }
                else
                {
                    sprite_C[k] = sprite_graphics[k] = kStalfosKnight_Case2_Gfx[sprite_delay_main[k] >> 5];
                    sprite_head_dir[k] = 2;
                }
                break;
            }
            case 3:
            {
                Sprite.Sprite_CheckDamageToAndFromLink(k);
                if (sprite_delay_main[k] == sprite_B[k])
                {
                    sprite_head_dir[k] = Sprite.Sprite_IsRightOfLink(k).a;
                    sprite_ai_state[k] = 4;
                    sprite_delay_main[k] = 32;
                }
                else
                {
                    ReadOnlySpan<byte> kStalfosKnight_Case2_Dir = [0, 0, 0, 2, 1, 1, 1, 2, 0, 0, 0, 2, 1, 1, 1, 2];
                    sprite_head_dir[k] = kStalfosKnight_Case2_Dir[sprite_delay_main[k] >> 3];
                    sprite_C[k] = 0;
                    sprite_graphics[k] = 0;
                }
                break;
            }
            case 4:
                Sprite.Sprite_CheckDamageToAndFromLink(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 5;
                    sprite_delay_main[k] = 255;
                    sprite_delay_aux1[k] = 32;
                }
                sprite_C[k] = 1;
                sprite_graphics[k] = 1;
                break;
            case 5:
                Sprite.Sprite_CheckDamageToAndFromLink(k);
                if (sprite_delay_aux1[k] == 0)
                {
                    Sprite.Sprite_MoveXYZ(k);
                    Sprite.Sprite_CheckTileCollision(k);
                    if (!sign8((byte)(sprite_z_vel[k] + 64)))
                        sprite_z_vel[k] = (byte)(sprite_z_vel[k] - 2);
                    if (sign8((byte)(sprite_z[k] - 1)))
                    {
                        sprite_z[k] = 0;
                        sprite_z_vel[k] = 0;
                        if (sprite_delay_main[k] == 0)
                            goto SetToGround;
                        sprite_delay_aux1[k] = 16;
                    }
                    sprite_graphics[k] = (byte)(sign8((byte)(sprite_z_vel[k] - 24)) ? 2 : 0);
                }
                else
                {
                    if (sprite_delay_aux1[k] == 1)
                    {
                        sprite_z_vel[k] = 48;
                        Sprite.Sprite_ApplySpeedTowardsLink(k, 16);
                        sprite_head_dir[k] = Sprite.Sprite_IsRightOfLink(k).a;
                        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x13);
                    }
                    sprite_C[k] = 1;
                    sprite_graphics[k] = 1;
                }
                break;
            case 6:
                Sprite.Sprite_MoveXYZ(k);
                Sprite.Sprite_CheckTileCollision(k);
                if (!sign8((byte)(sprite_z_vel[k] + 64)))
                    sprite_z_vel[k] = (byte)(sprite_z_vel[k] - 2);
                if (sign8((byte)(sprite_z[k] - 1)))
                {
                    sprite_z[k] = 0;
                    sprite_z_vel[k] = 0;
                }
                j = sprite_delay_main[k];
                if (j == 0)
                {
                    if ((GetRandomNumber() & 1) != 0)
                        goto SetToGround;
                    sprite_ai_state[k] = 7;
                    sprite_delay_main[k] = 80;
                }
                else
                {
                    if (j >= 224 && (j & 3) == 0)
                        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x14);
                    byte[] kStalfosKnight_Case6_C =
                    {
                        0,  4,  8, 12, 14, 14, 14, 14, 14, 14, 14, 14, 14, 14, 14, 14,
                        14, 14, 14, 14, 14, 14, 14, 14, 14, 14, 15, 14, 12,  8,  4,  0,
                    };
                    sprite_C[k] = kStalfosKnight_Case6_C[j >> 3];
                    sprite_graphics[k] = 3;
                    sprite_head_dir[k] = 2;
                }
                break;
            case 7:
                if (sprite_delay_main[k] == 0)
                {
                    goto SetToGround;
                }
                else
                {
                    ReadOnlySpan<byte> kStalfosKnight_Case7_Gfx = [1, 4];
                    sprite_graphics[k] = kStalfosKnight_Case7_Gfx[sprite_delay_main[k] >> 2 & 1];
                }
                break;
        }
        return;
    SetToGround:
        sprite_ai_state[k] = 2;
        sprite_ignore_projectile[k] = 0;
        sprite_z[k] = 0;
        sprite_z_vel[k] = 0;
        sprite_delay_main[k] = 63;
    }

    static readonly DrawMultipleData[] kStalfosKnight_Dmd =
    {
        new(-4, -8, 0x0064, 0), new(-4,  0, 0x0061, 2), new( 4,  0, 0x0062, 2), new(-3, 16, 0x0074, 0), new(11, 16, 0x4074, 0),
        new(-4, -7, 0x0064, 0), new(-4,  1, 0x0061, 2), new( 4,  1, 0x0062, 2), new(-3, 16, 0x0065, 0), new(11, 16, 0x4065, 0),
        new(-4, -8, 0x0048, 2), new( 4, -8, 0x0049, 2), new(-4,  8, 0x004b, 2), new( 4,  8, 0x004c, 2), new( 4,  8, 0x004c, 2),
        new(-4,  8, 0x0068, 2), new( 4,  8, 0x0069, 2), new( 4,  8, 0x0069, 2), new( 4,  8, 0x0069, 2), new( 4,  8, 0x0069, 2),
        new(12, -7, 0x4064, 0), new(-4,  1, 0x4062, 2), new( 4,  1, 0x4061, 2), new(-3, 16, 0x0065, 0), new(11, 16, 0x4065, 0),
        new(12, -8, 0x4064, 0), new(-4,  0, 0x4062, 2), new( 4,  0, 0x4061, 2), new(-3, 16, 0x0074, 0), new(11, 16, 0x4074, 0),
        new(-4, -8, 0x4049, 2), new( 4, -8, 0x4048, 2), new(-4,  8, 0x404c, 2), new( 4,  8, 0x404b, 2), new( 4,  8, 0x404b, 2),
    };

    static void StalfosKnight_Draw(int k)
    {
        PrepOamCoordsRet info = default;
        if (Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        SpriteDraw_StalfosKnight_Head(k, ref info);
        oam_cur_ptr += 4; oam_ext_cur_ptr += 1;
        Sprite.Sprite_DrawMultiple(k, kStalfosKnight_Dmd, sprite_graphics[k] * 5, 5, ref info);
        oam_cur_ptr -= 4; oam_ext_cur_ptr -= 1;
        Sprite.SpriteDraw_Shadow_custom(k, ref info, 18);
    }

    static readonly byte[] kStalfosKnight_DrawHead_Char = { 0x66, 0x66, 0x46, 0x46 };
    static readonly byte[] kStalfosKnight_DrawHead_Flags = { 0x40, 0, 0, 0 };
    static void SpriteDraw_StalfosKnight_Head(int k, ref PrepOamCoordsRet info)  // 9eae4e
    {
        if (sprite_graphics[k] == 2)
            return;
        int i = sprite_head_dir[k];
        int oam = Oam.GetOamCurPtr();
        Oam.SetOamHelper0(oam, info.x, (ushort)(info.y + sprite_C[k] - 12),
                          kStalfosKnight_DrawHead_Char[i],
                          (byte)(info.flags | kStalfosKnight_DrawHead_Flags[i]), 2);
    }

    // -----------------------------------------------------------------------
    // Sprite_90_Wallmaster  (line 21666)
    // -----------------------------------------------------------------------
    static void Sprite_90_Wallmaster(int k)
    {
        sprite_obj_prio[k] |= 0x30;
        WallMaster_Draw(k);
        if (sprite_state[k] != 9)
        {
            flag_is_link_immobilized = 0;
            link_disable_sprite_damage = 0;
        }
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (sprite_A[k] != 0)
        {
            link_x_coord = Sprite.Sprite_GetX(k);
            link_y_coord = (ushort)(Sprite.Sprite_GetY(k) - sprite_z[k] + 3);
            flag_is_link_immobilized = 1;
            link_disable_sprite_damage = 1;
            if (!GameCode.Has(CodeDifference.WallmasterClearsSpeedOnce))
            {
                link_incapacitated_timer = 0;
                link_actual_vel_x = link_actual_vel_y = 0;
                link_y_vel = link_x_vel = 0;
            }
            if ((ushort)(link_y_coord - BG2VOFS_copy2 - 16) >= 0x100)
            {
                flag_is_link_immobilized = 0;
                link_disable_sprite_damage = 0;
                Misc.WallMaster_SendPlayerToLastEntrance();
                Player.Link_Initialize();
                return;
            }
        }
        else
        {
            Sprite.Sprite_CheckDamageFromLink(k);
        }
        switch (sprite_ai_state[k])
        {
            case 0: // Descend
            {
                byte old_z = sprite_z[k];
                Sprite.Sprite_MoveZ(k);
                if (!sign8((byte)(sprite_z_vel[k] + 64)))
                    sprite_z_vel[k] = (byte)(sprite_z_vel[k] - 3);
                if (sign8((byte)(old_z ^ sprite_z[k])) && sign8(sprite_z[k]))
                {
                    sprite_ai_state[k] = 1;
                    sprite_z[k] = 0;
                    sprite_z_vel[k] = 0;
                    sprite_delay_main[k] = 63;
                }
                break;
            }
            case 1: // Attempt Grab
                if (sprite_delay_main[k] == 0)
                    sprite_ai_state[k] = 2;
                sprite_graphics[k] = (byte)(((sprite_delay_main[k] & 0x20) != 0) ? 0 : 1);
                if (Sprite.Sprite_CheckDamageToLink(k))
                {
                    sprite_A[k] = 1;
                    sprite_flags3[k] = 64;
                    if (GameCode.Has(CodeDifference.WallmasterClearsSpeedOnce))
                        link_y_vel = link_x_vel = 0;
                    if (GameFaults.Corrected(GameFaults.WallmasterMovesCamera))
                    {
                        g_ram[0xa7] = 0;   // (quadrant_fullsize_y)
                        camera_y_coord_scroll_low = camera_y_coord_scroll_hi = 0;
                    }
                    Misc.SpriteSfx_QueueSfx3WithPan(k, 0x2a);
                }
                break;
            case 2: // Ascend
            {
                byte old_z = sprite_z[k];
                Sprite.Sprite_MoveZ(k);
                if (sign8((byte)(sprite_z_vel[k] - 64)))
                    sprite_z_vel[k] = (byte)(sprite_z_vel[k] + 2);
                if (sign8((byte)(old_z ^ sprite_z[k])) && !sign8(sprite_z[k]))
                    sprite_state[k] = 0;
                break;
            }
        }
    }

    static readonly DrawMultipleData[] kWallMaster_Dmd =
    {
        new(-4,  0, 0x01a6, 2), new(12,  0, 0x01aa, 0), new(-4, 16, 0x01ba, 0), new( 4,  8, 0x01a8, 2),
        new(-4,  0, 0x01ab, 2), new(12,  0, 0x01af, 0), new(-4, 16, 0x01bf, 0), new( 4,  8, 0x01ad, 2),
    };

    static void WallMaster_Draw(int k)
    {
        Sprite.Sprite_DrawMultiple(k, kWallMaster_Dmd, sprite_graphics[k] * 4, 4);
        SpriteMain.Sprite_DrawLargeShadow2(k);
    }

    // -----------------------------------------------------------------------
    // Sprite_8F_Blob (Zol)  (line 21746)
    // -----------------------------------------------------------------------
    static void Sprite_8F_Blob(int k)
    {
        if (sprite_state[k] == 9 && sprite_E[k] != 0)
        {
            sprite_E[k] = 0;
            sprite_x_vel[k] = 1;
            byte t = Sprite.Sprite_CheckTileCollision(k);
            sprite_x_vel[k] = 0;
            if (t != 0) { sprite_state[k] = 0; return; }
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x20);
        }
        if (sprite_C[k] != 0)
            sprite_obj_prio[k] = 0x30;
        Zol_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (sprite_ai_state[k] >= 2)
            Sprite.Sprite_CheckDamageFromLink(k);
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        switch (sprite_ai_state[k])
        {
            case 0: // hiding unseen
            {
                byte bak = sprite_flags4[k];
                sprite_flags4[k] |= 9;
                sprite_flags2[k] |= 0x80;
                byte t = (byte)(Sprite.Sprite_CheckDamageToLink(k) ? 1 : 0);
                sprite_flags4[k] = bak;
                if (t != 0)
                {
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 127;
                    sprite_flags2[k] &= 0x7f;
                    Sprite.Sprite_SetX(k, link_x_coord);
                    Sprite.Sprite_SetY(k, (ushort)(link_y_coord + 8));
                    sprite_delay_aux4[k] = 48;
                    sprite_ignore_projectile[k] = 0;
                }
                break;
            }
            case 1: // popping out
            {
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k]++;
                    sprite_z_vel[k] = 32;
                    Sprite.Sprite_ApplySpeedTowardsLink(k, 16);
                    Misc.SpriteSfx_QueueSfx3WithPan(k, 0x30);
                }
                else
                {
                    ReadOnlySpan<sbyte> kZol_PoppingOutGfx = [0, 1, 7, 7, 6, 6, 5, 5, 6, 6, 5, 5, 4, 4, 4, 4];
                    sprite_graphics[k] = (byte)kZol_PoppingOutGfx[sprite_delay_main[k] >> 3];
                }
                break;
            }
            case 2: // falling
            {
                if (sprite_delay_main[k] == 0)
                {
                    Sprite.Sprite_CheckDamageFromLink(k);
                    Sprite.Sprite_MoveXY(k);
                    Sprite.Sprite_CheckTileCollision(k);
                    byte oldz = sprite_z[k];
                    Sprite.Sprite_MoveZ(k);
                    if (!sign8((byte)(sprite_z_vel[k] + 64)))
                        sprite_z_vel[k] = (byte)(sprite_z_vel[k] - 2);
                    if (sign8((byte)(sprite_z[k] ^ oldz)) && sign8(sprite_z[k]))
                    {
                        sprite_z_vel[k] = 0;
                        sprite_z[k] = 0;
                        sprite_C[k] = 0;
                        sprite_delay_main[k] = 31;
                        sprite_head_dir[k] = 8;
                    }
                }
                else if (sprite_delay_main[k] == 1)
                {
                    sprite_delay_main[k] = 32;
                    sprite_ai_state[k]++;
                    sprite_graphics[k] = 0;
                }
                else
                {
                    ReadOnlySpan<sbyte> kZol_FallingGfx = [0, 1];
                    sprite_graphics[k] = (byte)kZol_FallingGfx[((sprite_delay_main[k] - 1) >> 4) & 1];
                    ReadOnlySpan<sbyte> kZol_FallingXvel = [-8, 8];
                    sprite_x_vel[k] = (byte)kZol_FallingXvel[frame_counter >> 1 & 1];
                    Sprite.Sprite_MoveX(k);
                }
                break;
            }
            case 3: // active
                Sprite.Sprite_CheckDamageToLink(k);
                if (sprite_delay_aux1[k] == 0)
                {
                    Sprite.Sprite_ApplySpeedTowardsLink(k, 48);
                    sprite_delay_aux1[k] = (byte)(GetRandomNumber() & 63 | 96);
                    sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & 0x3f) | (sign8(sprite_x_vel[k]) ? 0x40 : 0));
                }
                if (sprite_delay_aux2[k] == 0)
                {
                    sprite_subtype2[k]++;
                    if (((sprite_subtype2[k] & 14) | sprite_wallcoll[k]) == 0)
                    {
                        Sprite.Sprite_MoveXY(k);
                        if (++sprite_G[k] == sprite_head_dir[k])
                        {
                            sprite_G[k] = 0;
                            sprite_delay_aux2[k] = (byte)((GetRandomNumber() & 31) + 64);
                            sprite_head_dir[k] = (byte)(GetRandomNumber() & 31 | 16);
                        }
                    }
                    Sprite.Sprite_CheckTileCollision(k);
                    sprite_graphics[k] = (byte)((sprite_subtype2[k] & 8) >> 3);
                }
                else
                {
                    sprite_graphics[k] = (byte)((sprite_delay_aux2[k] & 0x10) != 0 ? 1 : 0);
                }
                break;
        }
    }

    static void Zol_Draw(int k)
    {
        PrepOamCoordsRet info = default;
        if ((sprite_oam_flags[k] & 1) == 0 && byte_7E0FC6 >= 3)
            return;
        if (sprite_delay_aux4[k] != 0)
            Sprite.Oam_AllocateFromRegionB(8);
        if (sprite_ai_state[k] == 0)
        {
            Sprite.Sprite_PrepOamCoord(k, ref info);
            return;
        }
        byte gfx = sprite_graphics[k];
        if (gfx < 4)
        {
            ReadOnlySpan<byte> kZol_OamFlags = [0, 0, 0x40, 0x40];
            byte bak1 = sprite_oam_flags[k];
            sprite_oam_flags[k] = (byte)(bak1 ^ kZol_OamFlags[gfx]);
            sprite_graphics[k] = (byte)(gfx + (((sprite_oam_flags[k] & 1) ^ 1) << 2));
            Sprite.SpriteDraw_SingleLarge(k);
            sprite_graphics[k] = gfx;
            sprite_oam_flags[k] = bak1;
        }
        else
        {
            DrawMultipleData[] kZol_Dmd =
            {
                new(0, 8, 0x036c, 0), new(8, 8, 0x036d, 0),
                new(0, 8, 0x0060, 0), new(8, 8, 0x0070, 0),
                new(0, 8, 0x4070, 0), new(8, 8, 0x4060, 0),
                new(0, 0, 0x0040, 2), new(0, 0, 0x0040, 2),
            };
            Sprite.Sprite_DrawMultiple(k, kZol_Dmd, (gfx - 4) * 2, 2);
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_8E_Terrorpin  (line 21890)
    // -----------------------------------------------------------------------
    static void Sprite_8E_Terrorpin(int k)
    {
        int j;
        ReadOnlySpan<sbyte> kTerrorpin_Xvel = [8, -8, 0, 0, 12, -12, 0, 0];
        ReadOnlySpan<sbyte> kTerrorpin_Yvel = [0, 0, 8, -8, 0, 0, 12, -12];
        ReadOnlySpan<byte> kTerrorpin_Oamflags = [0, 0x40];
        ReadOnlySpan<sbyte> kTerrorpin_Overturned_Xvel = [8, -8];
        Sprite.SpriteDraw_SingleLarge(k);
        Sprite.Sprite_CheckTileCollision(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        if (sprite_delay_aux2[k] == 0)
            Sprite.Sprite_CheckDamageFromLink(k);
        Terrorpin_CheckForHammer(k);
        Sprite.Sprite_MoveXYZ(k);
        switch (sprite_B[k])
        {
            case 0: // upright
                if (sprite_delay_aux4[k] == 0)
                {
                    sprite_delay_aux4[k] = (byte)((GetRandomNumber() & 31) + 32);
                    sprite_D[k] = GameHost.Enemies.TerrorpinsWander ? (byte)(sprite_delay_aux4[k] & 3)   // port: a mod
                        : Sprite.Sprite_DirectionToFaceLink(k);
                }
                j = sprite_D[k] + sprite_G[k];
                sprite_x_vel[k] = (byte)kTerrorpin_Xvel[j];
                sprite_y_vel[k] = (byte)kTerrorpin_Yvel[j];
                sprite_z_vel[k] = (byte)(sprite_z_vel[k] - 2);
                if (sign8(sprite_z[k]))
                {
                    sprite_z[k] = 0;
                    sprite_z_vel[k] = 0;
                }
                sprite_graphics[k] = (byte)(frame_counter >> (sprite_G[k] != 0 ? 2 : 3) & 1);
                sprite_flags3[k] |= 64;
                sprite_defl_bits[k] = 4;
                Sprite.Sprite_CheckDamageToLink(k);
                break;
            case 1: // overturned
                sprite_flags3[k] &= 191;
                sprite_defl_bits[k] = 0;
                if (sprite_delay_aux4[k] == 0)
                {
                    sprite_B[k] = 0;
                    sprite_z_vel[k] = 32;
                    sprite_delay_aux4[k] = 64;
                    return;
                }
                sprite_z_vel[k] = (byte)(sprite_z_vel[k] - 2);
                if (sign8(sprite_z[k]))
                {
                    sprite_z[k] = 0;
                    byte t = (byte)((byte)(-(sbyte)sprite_z_vel[k]) >> 1);
                    sprite_z_vel[k] = (byte)(t < 9 ? 0 : t);
                    sprite_x_vel[k] = (byte)((sbyte)sprite_x_vel[k] >> 1);
                    if (sprite_x_vel[k] == 0xff) sprite_x_vel[k] = 0;
                    sprite_y_vel[k] = (byte)((sbyte)sprite_y_vel[k] >> 1);
                    if (sprite_y_vel[k] == 0xff) sprite_y_vel[k] = 0;
                }
                if (sprite_delay_aux4[k] < 64)
                {
                    sprite_x_vel[k] = (byte)kTerrorpin_Overturned_Xvel[sprite_delay_aux4[k] >> 1 & 1];
                    sprite_subtype2[k]++;
                }
                sprite_graphics[k] = 2;
                sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & ~0x40) | kTerrorpin_Oamflags[++sprite_subtype2[k] >> 3 & 1]);
                break;
        }
    }

    static void Terrorpin_CheckForHammer(int k)
    {
        if ((sprite_z[k] | sprite_delay_aux2[k]) == 0 &&
            sprite_floor[k] == link_is_on_lower_level &&
            player_oam_y_offset != 0x80 &&
            (link_item_in_hand & 0xa) != 0)
        {
            SpriteHitBox hb = default;
            Sprite.Player_SetupActionHitBox(ref hb);
            Terrorpin_SetUpHammerHitBox(k, ref hb);
            if (Sprite.CheckIfHitBoxesOverlap(ref hb))
                Terrorpin_TurnOver(k);
        }
        sprite_head_dir[k] = 0;
    }

    // (port: on its own, for a mod's hammer too: GroundTools)
    internal static void Terrorpin_TurnOver(int k)
    {
        sprite_x_vel[k] = (byte)(-(sbyte)sprite_x_vel[k]);
        sprite_y_vel[k] = (byte)(-(sbyte)sprite_y_vel[k]);
        sprite_delay_aux2[k] = 32;
        sprite_z_vel[k] = 32;
        sprite_G[k] = 4;
        sprite_B[k] = (byte)(sprite_B[k] ^ 1);
        sprite_delay_aux4[k] = (byte)(sprite_B[k] != 0 ? 0xff : 0x40);
    }

    static void Terrorpin_SetUpHammerHitBox(int k, ref SpriteHitBox hb)
    {
        int x = Sprite.Sprite_GetX(k) - 16;
        int y = Sprite.Sprite_GetY(k) - 16;
        hb.r4_spr_xlo = (byte)x;
        hb.r10_spr_xhi = (byte)(x >> 8);
        hb.r5_spr_ylo = (byte)y;
        hb.r11_spr_yhi = (byte)(y >> 8);
        hb.r6_spr_xsize = hb.r7_spr_ysize = 48;
    }

    // -----------------------------------------------------------------------
    // Sprite_8C_Arrghus  (line 21987)
    // -----------------------------------------------------------------------
    static readonly byte[] kArrghus_Gfx = { 1, 1, 1, 2, 2, 1, 1, 0, 0 };

    // -----------------------------------------------------------------------
    // Sprite_8B_Gibdo  (line 22243)
    // -----------------------------------------------------------------------
    static void Sprite_8B_Gibdo(int k)
    {
        Gibdo_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        switch (sprite_ai_state[k])
        {
            case 0:
            {
                ReadOnlySpan<byte> kGibdo_DirTarget = [2, 6, 4, 0];
                ReadOnlySpan<byte> kGibdo_Gfx = [4, 8, 11, 10, 0, 6, 3, 7];
                sprite_graphics[k] = kGibdo_Gfx[sprite_D[k]];
                if ((frame_counter & 7) == 0)
                {
                    int j = sprite_A[k];
                    if ((byte)(sprite_D[k] - kGibdo_DirTarget[j]) != 0)
                    {
                        sprite_D[k] = (byte)(sprite_D[k] + (sign8((byte)(sprite_D[k] - kGibdo_DirTarget[j])) ? 1 : -1));
                    }
                    else
                    {
                        sprite_delay_main[k] = (byte)((GetRandomNumber() & 31) + 48);
                        sprite_ai_state[k] = 1;
                    }
                }
                break;
            }
            case 1:
            {
                ReadOnlySpan<sbyte> kGibdo_XyVel = [-16, 0, 0, 0, 16, 0, 0, 0, -16, 0];
                ReadOnlySpan<byte> kGibdo_Gfx2 = [9, 2, 0, 4, 11, 3, 1, 5];
                int j = sprite_D[k];
                sprite_x_vel[k] = (byte)kGibdo_XyVel[j + 2];
                sprite_y_vel[k] = (byte)kGibdo_XyVel[j];
                Sprite.Sprite_MoveXY(k);
                Sprite.Sprite_CheckTileCollision(k);
                if ((sprite_delay_main[k] == 0 || sprite_wallcoll[k] != 0) &&
                    (j = Sprite.Sprite_DirectionToFaceLink(k)) != sprite_A[k])
                {
                    sprite_A[k] = (byte)j;
                    sprite_ai_state[k] = 0;
                }
                else
                {
                    if (sign8(--sprite_B[k]))
                    {
                        sprite_B[k] = 14;
                        sprite_subtype2[k]++;
                    }
                    sprite_graphics[k] = kGibdo_Gfx2[(sprite_subtype2[k] & 1) << 2 | sprite_A[k]];
                }
                break;
            }
        }
    }

    static readonly DrawMultipleData[] kGibdo_Dmd =
    {
        new(0, -9, 0x0080, 2), new(0,  0, 0x008a, 2), new(0, -8, 0x0080, 2), new(0,  1, 0x408a, 2),
        new(0, -9, 0x0082, 2), new(0,  0, 0x008c, 2), new(0, -8, 0x0082, 2), new(0,  0, 0x008e, 2),
        new(0, -9, 0x0084, 2), new(0,  0, 0x00a0, 2), new(0, -8, 0x0084, 2), new(0,  1, 0x40a0, 2),
        new(0, -9, 0x0086, 2), new(0,  0, 0x00a2, 2), new(0, -9, 0x0088, 2), new(0,  0, 0x00a4, 2),
        new(0, -9, 0x4088, 2), new(0,  0, 0x40a4, 2), new(0, -9, 0x4082, 2), new(0,  0, 0x408c, 2),
        new(0, -9, 0x4086, 2), new(0,  0, 0x40a2, 2), new(0, -8, 0x4082, 2), new(0,  1, 0x408e, 2),
    };

    static void Gibdo_Draw(int k)
    {
        PrepOamCoordsRet info = default;
        Sprite.Sprite_DrawMultiple(k, kGibdo_Dmd, sprite_graphics[k] * 2, 2, ref info);
        if (sprite_pause[k] == 0)
            Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // -----------------------------------------------------------------------
    // Remaining sprite handlers - Kodongo through end of range
    // Many are simplified stubs that call existing drawing/behavior methods
    // -----------------------------------------------------------------------

    static void Sprite_86_Kodongo(int k)
    {
        ReadOnlySpan<sbyte> kKodondo_Xvel = [1, -1, 0, 0];
        ReadOnlySpan<sbyte> kKodondo_Yvel = [0, 0, 1, -1];
        ReadOnlySpan<byte> kKodondo_Gfx = [2, 2, 0, 5, 3, 3, 0, 5];
        ReadOnlySpan<byte> kKodondo_OamFlags = [0x40, 0, 0, 0, 0x40, 0, 0x40, 0x40];
        ReadOnlySpan<byte> kKodondo_FlameGfx = [2, 2, 0, 5, 4, 4, 1, 6];
        int j;
        Sprite.SpriteDraw_SingleLarge(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (Sprite.Sprite_ReturnIfRecoiling(k)) return;
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        sprite_flags[k] = 0;
        switch (sprite_ai_state[k])
        {
            case 0:
                sprite_ai_state[k]++;
                sprite_D[k] = (byte)(GetRandomNumber() & 3);
                sprite_flags[k] = 176;
                for (;;)
                {
                    j = sprite_D[k];
                    sprite_x_vel[k] = (byte)kKodondo_Xvel[j];
                    sprite_y_vel[k] = (byte)kKodondo_Yvel[j];
                    if (Sprite.Sprite_CheckTileCollision(k) == 0) break;
                    sprite_D[k] = (byte)((sprite_D[k] + 1) & 3);
                    if (GameHost.Enemies.KodongosGiveUp && ++sprite_B[k] >= 32) { sprite_state[k] = 0; break; }   // port: a mod
                }
                Kodongo_SetDirection(k);
                break;
            case 1:
                Sprite.Sprite_MoveXY(k);
                if (Sprite.Sprite_CheckTileCollision(k) != 0)
                {
                    sprite_D[k] = (byte)(sprite_D[k] ^ 1);
                    Kodongo_SetDirection(k);
                }
                if ((sprite_x_lo[k] & 0x1f) == 4 && (sprite_y_lo[k] & 0x1f) == 0x1b && (GetRandomNumber() & 3) == 0)
                {
                    sprite_delay_main[k] = 111;
                    sprite_ai_state[k] = 2;
                    sprite_A[k] = 0;
                }
                j = (++sprite_subtype2[k] & 4) | sprite_D[k];
                sprite_graphics[k] = kKodondo_Gfx[j];
                sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & ~0x40) | kKodondo_OamFlags[j]);
                break;
            case 2:
                if (sprite_delay_main[k] == 0) sprite_ai_state[k] = 0;
                j = (byte)(sprite_delay_main[k] - 0x20) < 0x30 ? 1 : 0;
                if (j != 0 && (sprite_delay_main[k] & 0xf) == 0)
                    Kodongo_SpawnFire(k);
                sprite_graphics[k] = kKodondo_FlameGfx[j * 4 + sprite_D[k]];
                break;
        }
    }

    static void Kodongo_SetDirection(int k)
    {
        int j = sprite_D[k];
        sprite_x_vel[k] = (byte)kFluteBoyAnimal_Xvel[j];
        sprite_y_vel[k] = (byte)kZazak_Yvel[j];
    }

    static void Kodongo_SpawnFire(int k)
    {
        ReadOnlySpan<sbyte> kKodondo_Flame_X = [8, -8, 0, 0];
        ReadOnlySpan<sbyte> kKodondo_Flame_Y = [0, 0, 8, -8];
        ReadOnlySpan<sbyte> kKodondo_Flame_Xvel = [24, -24, 0, 0];
        ReadOnlySpan<sbyte> kKodondo_Flame_Yvel = [0, 0, 24, -24];
        int j = Sprite.Sprite_SpawnDynamicallyEx(k, 0x87, out SpriteSpawnInfo info, 13);
        if (j >= 0)
        {
            int i = sprite_D[k];
            Sprite.Sprite_SetX(j, info.r0_x + kKodondo_Flame_X[i]);
            Sprite.Sprite_SetY(j, info.r2_y + kKodondo_Flame_Y[i]);
            sprite_x_vel[j] = (byte)kKodondo_Flame_Xvel[i];
            sprite_y_vel[j] = (byte)kKodondo_Flame_Yvel[i];
            sprite_ignore_projectile[j] = 1;
        }
    }

    static void Sprite_87_KodongoFire(int k)
    {
        ReadOnlySpan<byte> kFlame_OamFlags = [0, 0x40, 0xc0, 0x80];
        if (sprite_delay_main[k] == 0)
        {
            Sprite.SpriteDraw_SingleLarge(k);
            if (Sprite.Sprite_ReturnIfInactive(k)) return;
            sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & 0x3f) | kFlame_OamFlags[frame_counter >> 2 & 3]);
            if (!Sprite.Sprite_CheckDamageToLink(k))
            {
                Sprite.Sprite_MoveXY(k);
                if (Sprite.Sprite_CheckTileCollision(k) == 0) return;
            }
            sprite_delay_main[k] = 127;
            sprite_oam_flags[k] &= 63;
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x2a);
        }
        else
        {
            sbyte[] kFlame_Gfx =
            {
                5, 4, 3, 1, 2, 0, 3, 0, 1, 2, 3, 0, 1, 2, 3, 0,
                1, 2, 3, 0, 1, 2, 3, 0, 1, 2, 3, 0, 1, 2, 3, 0,
            };
            if ((Sprite.Sprite_CheckDamageFromLink(k) & Sprite.kCheckDamageFromPlayer_Carry) != 0 && --sprite_delay_main[k] == 0 || sprite_delay_main[k] == 1)
                sprite_state[k] = 0;
            sprite_graphics[k] = (byte)kFlame_Gfx[sprite_delay_main[k] >> 3];
            Sprite.Flame_Draw(k);
            Sprite.Sprite_CheckDamageToLink(k);
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_7A_Agahnim - First major boss (line 23510)
    // -----------------------------------------------------------------------
    static readonly byte[] kAgahnim_StartState = { 1, 6 };
    static readonly byte[] kAgahnim_Gfx0 = { 12, 13, 14, 15, 16 };
    static readonly sbyte[] kAgahnim_Tab5 = { 32, -32 };
    static readonly byte[] kAgahnim_Tab6 = { 9, 11 };
    static readonly byte[] kAgahnim_Dir_LUT = {
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 5, 5, 0, 1, 1, 4,
        4, 0, 2, 2, 4, 4, 3, 2, 2,
    };
    static readonly byte[] kAgahnim_Gfx1 = { 2, 10, 8, 0, 4, 6 };
    static readonly byte[] kAgahnim_Tab0 = { 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 0, 0 };
    static readonly byte[] kAgahnim_Tab1 = { 0, 0, 0, 0, 0, 0, 0, 6, 5, 4, 3, 2, 1, 0, 0, 0 };
    static readonly byte[] kAgahnim_Tab2 = { 30, 24, 12, 0, 6, 18 };
    static readonly byte[] kAgahnim_Gfx2 = { 16, 15, 14, 13, 12 };
    static readonly byte[] kAgahnim_Tab3 = { 0x38, 0x38, 0x38, 0x58, 0x78, 0x98, 0xb8, 0xb8, 0xb8, 0x98, 0x58, 0x58, 0x60, 0x90, 0x98, 0x78 };
    static readonly byte[] kAgahnim_Tab4 = { 0xb8, 0x78, 0x58, 0x48, 0x48, 0x48, 0x58, 0x78, 0xb8, 0xb8, 0xb8, 0x90, 0x70, 0x70, 0x90, 0xa0 };
    static readonly byte[] kAgahnim_Gfx3 = { 0, 8, 10, 2, 2, 6, 4 };

    // -----------------------------------------------------------------------
    // Sprite_7C_GreenStalfos (line 23474)
    // -----------------------------------------------------------------------
    static void Sprite_7C_GreenStalfos(int k)
    {
        ReadOnlySpan<byte> kDir = [4, 6, 0, 2];
        ReadOnlySpan<byte> kOamFlags = [0x40, 0, 0, 0];
        ReadOnlySpan<byte> kGfx = [0, 0, 1, 2];
        int j = sprite_D[k];
        sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & ~0x40) | kOamFlags[j & 3]);
        sprite_graphics[k] = kGfx[j & 3];
        Sprite.SpriteDraw_SingleLarge(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (Sprite.Sprite_ReturnIfRecoiling(k)) return;
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        j = Sprite.Sprite_DirectionToFaceLink(k);
        if (kDir[j] != link_direction_facing)
        {
            sprite_A[k] = 0;
            if (((k ^ frame_counter) & 7) == 0)
            {
                byte vel = sprite_B[k];
                if (vel != 4) sprite_B[k]++;
                Sprite.Sprite_ApplySpeedTowardsLink(k, vel);
                sprite_D[k] = (byte)Sprite.Sprite_IsRightOfLink(k).a;
            }
        }
        else
        {
            sprite_A[k] = 1;
            if (((k ^ frame_counter) & 15) == 0)
            {
                byte vel = sprite_B[k];
                if (vel != 0) sprite_B[k]--;
                Sprite.Sprite_ApplySpeedTowardsLink(k, vel);
                sprite_D[k] = (byte)Sprite.Sprite_IsRightOfLink(k).a;
            }
        }
        Sprite.Sprite_MoveXY(k);
    }

    // -----------------------------------------------------------------------
    // Sprite_80_Firesnake (line 23431)
    // -----------------------------------------------------------------------
    static void Sprite_80_Firesnake(int k)
    {
        ReadOnlySpan<byte> kOamFlags = [0, 0x40, 0x80, 0xc0];
        ReadOnlySpan<sbyte> kXvel = [24, -24, 0, 0];
        ReadOnlySpan<sbyte> kYvel = [0, 0, 24, -24];
        Sprite.SpriteDraw_SingleLarge(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (Sprite.Sprite_ReturnIfRecoiling(k)) return;
        sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & 0x3f) | kOamFlags[frame_counter >> 2 & 3]);
        if (sprite_A[k] != 0)
        {
            sprite_ignore_projectile[k] = sprite_delay_main[k];
            if (sprite_delay_main[k] == 0) sprite_state[k] = 0;
            return;
        }
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        Firesnake_SpawnFireball(k);
        if (sprite_wallcoll[k] == 0) Sprite.Sprite_MoveXY(k);
        if (Sprite.Sprite_CheckTileCollision(k) != 0)
            sprite_D[k] = kZazak_Dir2[sprite_D[k] * 2 + (GetRandomNumber() & 1)];
        int j = sprite_D[k];
        sprite_x_vel[k] = (byte)kXvel[j];
        sprite_y_vel[k] = (byte)kYvel[j];
    }

    static void Firesnake_SpawnFireball(int j)  // 9ed239
    {
        if (((j ^ frame_counter) & 7) != 0)
            return;
        int k = GarnishAlloc();  // may return -1: the C then writes just before each garnish array, as RamByteArray does
        if (k < 0 && ParallelWorlds.On)
            return;   // (1ed24d: no tail)
        garnish_type[k] = 1;
        garnish_active = 1;
        garnish_x_lo[k] = sprite_x_lo[j];
        garnish_x_hi[k] = sprite_x_hi[j];
        int y = Sprite_GetY(j) + 16;
        garnish_y_lo[k] = (byte)y;
        garnish_y_hi[k] = (byte)(y >> 8);
        garnish_countdown[k] = 32;
        garnish_sprite[k] = (byte)j;
        garnish_floor[k] = sprite_floor[j];
    }

    // -----------------------------------------------------------------------
    // Sprite_81_Hover (line 23205)
    // -----------------------------------------------------------------------
    static void Sprite_81_Hover(int k)
    {
        ReadOnlySpan<sbyte> kOamFlags = [0x40, 0, 0x40, 0];
        sprite_obj_prio[k] |= 48;
        Sprite.SpriteDraw_SingleLarge(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (sprite_F[k] != 0) sprite_ai_state[k] = 0;
        if (Sprite.Sprite_ReturnIfRecoiling(k)) return;
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        if (sprite_wallcoll[k] == 0) Sprite.Sprite_MoveXY(k);
        Sprite.Sprite_CheckTileCollision(k);
        sprite_graphics[k] = (byte)(++sprite_subtype2[k] >> 3 & 2);
        switch (sprite_ai_state[k])
        {
            case 0:
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 1;
                    int j = Sprite.Sprite_IsRightOfLink(k).a + Sprite.Sprite_IsBelowLink(k).a * 2;
                    sprite_D[k] = (byte)j;
                    sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & ~0x40) | kOamFlags[j & 3]);
                    sprite_delay_main[k] = (byte)((GetRandomNumber() & 15) + 12);
                    Sprite.Sprite_ZeroVelocity_XY(k);
                }
                break;
            case 1:
            {
                ReadOnlySpan<sbyte> kAX0 = [1, -1, 1, -1];
                ReadOnlySpan<sbyte> kAY0 = [1, 1, -1, -1];
                ReadOnlySpan<sbyte> kAX1 = [-1, 1, -1, 1];
                ReadOnlySpan<sbyte> kAY1 = [-1, -1, 1, 1];
                int j = sprite_D[k] & 3;
                if (sprite_delay_main[k] != 0)
                {
                    sprite_x_vel[k] = (byte)(sprite_x_vel[k] + kAX0[j]);
                    sprite_y_vel[k] = (byte)(sprite_y_vel[k] + kAY0[j]);
                    sprite_graphics[k] = (byte)(sprite_subtype2[k] >> 3 & 1);
                }
                else
                {
                    sprite_x_vel[k] = (byte)(sprite_x_vel[k] + kAX1[j]);
                    sprite_y_vel[k] = (byte)(sprite_y_vel[k] + kAY1[j]);
                    if (sprite_y_vel[k] == 0)
                    {
                        sprite_ai_state[k] = 0;
                        sprite_delay_main[k] = 64;
                    }
                }
                break;
            }
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_82_AntifairyCircle (line 23181)
    // -----------------------------------------------------------------------
    static void Sprite_82_AntifairyCircle(int k)
    {
        ReadOnlySpan<sbyte> kVel = [1, -1];
        ReadOnlySpan<byte> kTarget = [18, unchecked((byte)-18)];
        SpriteDraw_Antfairy(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        int j = sprite_A[k] & 1;
        sprite_x_vel[k] = (byte)(sprite_x_vel[k] + kVel[j]);
        if (sprite_x_vel[k] == kTarget[j]) sprite_A[k]++;
        j = sprite_B[k] & 1;
        sprite_y_vel[k] = (byte)(sprite_y_vel[k] + kVel[j]);
        if (sprite_y_vel[k] == kTarget[j]) sprite_B[k]++;
        Sprite.Sprite_MoveXY(k);
        // port: the original game has it in one room only. Outdoors (a mod's, a project's) no room is cleared: it stays whole.
        if ((player_is_indoors != 0 || !GameHost.PortAdditions) && sprite_x_vel[k] != 0 && sprite_y_vel[k] != 0 && Sprite.Sprite_CheckIfRoomIsClear())
        {
            sprite_type[k] = 0x15;
            sprite_x_vel[k] = (byte)(sign8(sprite_x_vel[k]) ? -16 : 16);
            sprite_y_vel[k] = (byte)(sign8(sprite_y_vel[k]) ? -16 : 16);
        }
        Sprite.Sprite_CheckDamageToLink(k);
    }

    // -----------------------------------------------------------------------
    // Sprite_83_GreenEyegore (line 22976)
    // -----------------------------------------------------------------------
    static readonly sbyte[] kGoriya_Xvel = {
        0, 16, -16, 0, 0, 13, -13, 0, 0, 13, -13, 0, 0, 0, 0, 0,
        0, -24, 24, 0, 0, -16, 16, 0, 0, -16, 16, 0, 0, 0, 0, 0,
    };
    static readonly sbyte[] kGoriya_Yvel = {
        0, 0, 0, 0, -16, -5, -5, 0, 16, 13, 13, 0, 0, 0, 0, 0,
        0, 0, 0, 0, -24, -16, -16, 0, 24, 16, 16, 0, 0, 0, 0, 0,
    };
    static readonly byte[] kGoriya_Dir = {
        0, 0, 1, 0, 3, 3, 3, 0, 2, 2, 2, 0, 0, 0, 0, 0,
        0, 1, 0, 0, 3, 3, 3, 0, 2, 2, 2, 0, 0, 0, 0, 0,
    };
    static readonly byte[] kGoriya_Gfx = { 8, 6, 0, 3, 9, 7, 1, 4, 8, 6, 0, 3, 9, 7, 2, 5 };

    static void Sprite_83_GreenEyegore(int k)
    {
        if (sprite_B[k] == 0)
        {
            Eyegore_Main(k);
            return;
        }
        Goriya_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (Sprite.Sprite_ReturnIfRecoiling(k)) return;
        if (sprite_delay_aux1[k] == 8)
            Sprite_SpawnFirePhlegm(k);
        if (bitmask_of_dragstate != 0 || (joypad1H_last & 0xf) == 0)
        {
            sprite_A[k] = 0;
            Sprite.Sprite_CheckDamageToAndFromLink(k);
            Sprite.Sprite_CheckTileCollision(k);
            return;
        }
        int j = (joypad1H_last & 0xf) | (sprite_type[k] == 0x84 ? 16 : 0);
        sprite_D[k] = kGoriya_Dir[j];
        sprite_x_vel[k] = (byte)kGoriya_Xvel[j];
        sprite_y_vel[k] = (byte)kGoriya_Yvel[j];
        if (sprite_wallcoll[k] == 0) Sprite.Sprite_MoveXY(k);
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        Sprite.Sprite_CheckTileCollision(k);
        sprite_graphics[k] = kGoriya_Gfx[++sprite_subtype2[k] & 12 | sprite_D[k]];
        if (sprite_type[k] == 0x84)
        {
            byte dir = Sprite.Sprite_DirectionToFaceLink(k, out PointU8 pt);
            if (((byte)(pt.x + 8) < 16 || (byte)(pt.y + 8) < 16) && sprite_D[k] == dir)
            {
                if ((sprite_A[k] & 0x1f) == 0)
                    sprite_delay_aux1[k] = 16;
                sprite_A[k]++;
                return;
            }
        }
        sprite_A[k] = 0;
    }

    static readonly byte[] kEyeGore_Closing_Gfx = { 0, 0, 1, 1, 2, 2, 2, 2 };
    static readonly byte[] kEyeGore_Opening_Gfx = { 2, 2, 2, 2, 1, 1, 0, 0 };
    static readonly byte[] kEyeGore_Chasing_Gfx = { 7, 5, 2, 9, 8, 6, 3, 10, 7, 5, 2, 9, 8, 6, 4, 11 };
    static readonly byte[] kEyeGore_Opening_Delay = { 0x60, 0x80, 0xa0, 0x80 };

    static void Eyegore_Main(int k)  // 9ec839
    {
        Eyegore_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        if (Sprite_ReturnIfRecoiling(k))
            return;
        Sprite_CheckDamageToAndFromLink(k);
        sprite_flags3[k] |= 64;
        sprite_defl_bits[k] |= 4;
        switch (sprite_ai_state[k]) {
        case 0:  // wait until player
            if (sprite_delay_main[k] == 0) {
                Sprite_DirectionToFaceLink(k, out PointU8 pt);
                if ((byte)(pt.x + 48) < 96 &&
                    (byte)(pt.y + 48) < 96) {
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 63;
                }
            }
            break;
        case 1:  // openig eye
            if (sprite_delay_main[k] == 0) {
                sprite_D[k] = Sprite_DirectionToFaceLink(k);
                sprite_ai_state[k] = 2;
                sprite_delay_main[k] = kEyeGore_Opening_Delay[GetRandomNumber() & 3];
            } else {
                sprite_graphics[k] = kEyeGore_Opening_Gfx[sprite_delay_main[k] >> 3];
            }
            break;
        case 2:  // chase player
            sprite_flags3[k] &= unchecked((byte)~0x40);
            if (sprite_type[k] != 0x84)
                sprite_defl_bits[k] &= unchecked((byte)~4);
            if (sprite_delay_main[k] == 0) {
                sprite_delay_main[k] = 63;
                sprite_ai_state[k]++;
                sprite_graphics[k] = 0;
            } else {
                if (((k ^ frame_counter) & 31) == 0)
                    sprite_D[k] = Sprite_DirectionToFaceLink(k);
                int j = sprite_D[k];
                sprite_x_vel[k] = (byte)kFluteBoyAnimal_Xvel[j];
                sprite_y_vel[k] = (byte)kZazak_Yvel[j];
                if (sprite_wallcoll[k] == 0)
                    Sprite_MoveXY(k);
                Sprite_CheckTileCollision(k);
                sprite_graphics[k] = kEyeGore_Chasing_Gfx[++sprite_subtype2[k] & 12 | sprite_D[k]];
            }
            break;
        case 3:  // closing eye
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k] = 0;
                sprite_delay_main[k] = 96;
            } else {
                sprite_graphics[k] = kEyeGore_Closing_Gfx[sprite_delay_main[k] >> 3];
            }
            break;
        }
    }

    static readonly DrawMultipleData[] kEyeGore_Dmd = {
        new(-4, -4, 0x00a2, 2),
        new( 4, -4, 0x40a2, 2),
        new(-4,  4, 0x009c, 2),
        new( 4,  4, 0x409c, 2),
        new(-4, -4, 0x00a4, 2),
        new( 4, -4, 0x40a4, 2),
        new(-4,  4, 0x009c, 2),
        new( 4,  4, 0x409c, 2),
        new(-4, -4, 0x008c, 2),
        new( 4, -4, 0x408c, 2),
        new(-4,  4, 0x009c, 2),
        new( 4,  4, 0x409c, 2),
        new(-4, -3, 0x008c, 2),
        new(12, -3, 0x408c, 0),
        new(-4, 13, 0x00bc, 0),
        new( 4,  5, 0x408a, 2),
        new(-4, -3, 0x008c, 0),
        new( 4, -3, 0x408c, 2),
        new(-4,  5, 0x008a, 2),
        new(12, 13, 0x40bc, 0),
        new( 0, -4, 0x00aa, 2),
        new( 0,  4, 0x00a6, 2),
        new( 0, -4, 0x00aa, 2),
        new( 0,  4, 0x00a6, 2),
        new( 0, -3, 0x00aa, 2),
        new( 0,  4, 0x00a8, 2),
        new( 0, -3, 0x00aa, 2),
        new( 0,  4, 0x00a8, 2),
        new( 0, -4, 0x40aa, 2),
        new( 0,  4, 0x40a6, 2),
        new( 0, -4, 0x40aa, 2),
        new( 0,  4, 0x40a6, 2),
        new( 0, -3, 0x40aa, 2),
        new( 0,  4, 0x40a8, 2),
        new( 0, -3, 0x40aa, 2),
        new( 0,  4, 0x40a8, 2),
        new(-4, -4, 0x008e, 2),
        new( 4, -4, 0x408e, 2),
        new(-4,  4, 0x009e, 2),
        new( 4,  4, 0x409e, 2),
        new(-4, -3, 0x008e, 2),
        new(12, -3, 0x408e, 0),
        new(-4, 13, 0x00bd, 0),
        new( 4,  5, 0x40a0, 2),
        new(-4, -3, 0x008e, 0),
        new( 4, -3, 0x408e, 2),
        new(-4,  5, 0x00a0, 2),
        new(12, 13, 0x40bd, 0),
    };
    static void Eyegore_Draw(int k)  // 9ecacf
    {
        PrepOamCoordsRet info = default;
        Sprite_DrawMultiple(k, kEyeGore_Dmd, sprite_graphics[k] * 4, 4, ref info);
        if (sprite_pause[k] == 0)
            SpriteDraw_Shadow_custom(k, ref info, 14);
    }

    // -----------------------------------------------------------------------
    // Sprite_85_YellowStalfos (line 22786)
    // -----------------------------------------------------------------------

    static readonly sbyte[] kYellowStalfos_ObjPrio = {0x30, 0, 0, 0, 0x30, 0};
    static readonly sbyte[] kYellowStalfos_Gfx = {
        8, 5, 1, 1, 8, 5, 1, 1, 8, 5, 1, 1, 7, 4, 2, 2,
        7, 4, 2, 2, 7, 4, 2, 2, 7, 4, 2, 2, 7, 4, 2, 2,
    };
    static readonly sbyte[] kYellowStalfos_HeadX = {
        -0x80, -0x80, -0x80, -0x80, -0x80, -0x80, -0x80, -0x80, -0x80, -0x80, -0x80, -0x80, 0, 0, 0, 0,
        0,     0,     0,     0,    -1,     0,     1,     0,    -1,     0,     1,     0, 0, 0, 0, 0,
    };
    static readonly byte[] kYellowStalfos_HeadY = {
        13, 13, 13, 13, 13, 13, 13, 13, 13, 13, 13, 13, 13, 13, 13, 13,
        13, 12, 11, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10,
    };
    static readonly sbyte[] kYellowStalfos_NeutralizedGfx = {1, 1, 1, 9, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, 9};
    static readonly sbyte[] kYellowStalfos_NeutralizedHeadY = {10, 10, 10, 7, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 7};
    static void Sprite_85_YellowStalfos(int k)  // 9ec37f
    {
        int j;

        if (sprite_A[k] == 0) {
            sprite_x_vel[k] = 1;
            sprite_y_vel[k] = 1;
            if (Sprite_CheckTileCollision(k) != 0) {
                sprite_state[k] = 0;
                return;
            }
            sprite_A[k]++;
            sprite_C[k] = 10;
            sprite_flags3[k] |= 64;
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x20);
        }

        sprite_obj_prio[k] |= (byte)kYellowStalfos_ObjPrio[sprite_ai_state[k]];
        YellowStalfos_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        if (link_sword_type >= 3) {
            if (Sprite_ReturnIfRecoiling(k))
                return;
        } else if (sprite_ai_state[k] != 5 && sprite_hit_timer[k] != 0) {
            sprite_hit_timer[k] = 0;
            sprite_ai_state[k] = 5;
            sprite_delay_main[k] = 255;
        }
        sprite_ignore_projectile[k] = 1;
        switch (sprite_ai_state[k]) {
        case 0: { // descend
            sprite_head_dir[k] = 2;
            byte bak0 = sprite_z[k];
            Sprite_MoveZ(k);
            if (!sign8((byte)(sprite_z_vel[k] - 192)))
                sprite_z_vel[k] -= 3;
            if (!sign8(bak0) && sign8(sprite_z[k])) {
                sprite_ai_state[k]++;
                sprite_z[k] = 0;
                sprite_z_vel[k] = 0;
                sprite_delay_main[k] = 64;
                YellowStalfos_Animate(k);
            }
            break;
        }
        case 1:  // face player
            sprite_ignore_projectile[k] = 0;
            Sprite_CheckDamageToAndFromLink(k);
            sprite_head_dir[k] = sprite_D[k] = Sprite_DirectionToFaceLink(k);
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k]++;
                sprite_delay_main[k] = 127;
            }
            sprite_flags3[k] &= unchecked((byte)~0x40);
            break;
        case 2:  // pause then detach head
            sprite_ignore_projectile[k] = 0;
            Sprite_CheckDamageToAndFromLink(k);
            j = sprite_delay_main[k];
            if (j == 0) {
                sprite_ai_state[k]++;
                sprite_delay_main[k] = 64;
                return;
            }
            if (j == 48)
                YellowStalfos_EmancipateHead(k);
            sprite_graphics[k] = (byte)kYellowStalfos_Gfx[j >> 2 & ~3 | sprite_D[k]];
            j = sprite_delay_main[k] >> 2;
            sprite_B[k] = (byte)kYellowStalfos_HeadX[j];
            sprite_C[k] = kYellowStalfos_HeadY[j];
            sprite_flags3[k] &= unchecked((byte)~0x40);
            break;
        case 3:  // delay before ascending
            sprite_ignore_projectile[k] = 0;
            Sprite_CheckDamageToAndFromLink(k);
            if (sprite_delay_main[k] == 0)
                sprite_ai_state[k]++;
            YellowStalfos_Animate(k);
            break;
        case 4:  // ascend
            sprite_graphics[k] = 0;
            sprite_head_dir[k] = 2;
            j = sprite_z[k];
            Sprite_MoveZ(k);
            if (sign8((byte)(sprite_z_vel[k] - 64)))
                sprite_z_vel[k] += 2;
            if (sign8((byte)j) && !sign8(sprite_z[k]))
                sprite_state[k] = 0;
            break;
        case 5:  // neutralized
            sprite_ignore_projectile[k] = 0;
            Sprite_CheckDamageFromLink(k);
            j = sprite_delay_main[k];
            if (j == 0)
                sprite_ai_state[k]--;
            sprite_graphics[k] = (byte)kYellowStalfos_NeutralizedGfx[j >> 4];
            sprite_C[k] = (byte)kYellowStalfos_NeutralizedHeadY[j >> 4];
            break;
        }
    }

    static readonly byte[] kYellowStalfos_Gfx2 = {6, 3, 1, 1};
    static void YellowStalfos_Animate(int k)  // 9ec509
    {
        sprite_graphics[k] = kYellowStalfos_Gfx2[sprite_D[k]];
        sprite_flags3[k] &= unchecked((byte)~0x40);
    }

    static readonly DrawMultipleData[] kYellowStalfos_Dmd = {
        new(0, 0, 0x000a, 2),
        new(0, 0, 0x000a, 2),
        new(0, 0, 0x000c, 2),
        new(0, 0, 0x000c, 2),
        new(0, 0, 0x002c, 2),
        new(0, 0, 0x002c, 2),
        new(5, 5, 0x002e, 0),
        new(0, 0, 0x0024, 2),
        new(4, 1, 0x003e, 0),
        new(0, 0, 0x0024, 2),
        new(0, 0, 0x000e, 2),
        new(0, 0, 0x000e, 2),
        new(3, 5, 0x402e, 0),
        new(0, 0, 0x4024, 2),
        new(4, 1, 0x403e, 0),
        new(0, 0, 0x4024, 2),
        new(0, 0, 0x400e, 2),
        new(0, 0, 0x400e, 2),
        new(0, 0, 0x002a, 2),
        new(0, 0, 0x002a, 2),
        new(0, 0, 0x002a, 2),
        new(0, 0, 0x002a, 2),
    };
    static void YellowStalfos_Draw(int k)  // 9ec655
    {
        oam_cur_ptr += 4; oam_ext_cur_ptr++;
        PrepOamCoordsRet info = default;
        Sprite_DrawMultiple(k, kYellowStalfos_Dmd, sprite_graphics[k] * 2, 2, ref info);
        oam_cur_ptr -= 4; oam_ext_cur_ptr--;
        if (sprite_pause[k] == 0) {
            YellowStalfos_DrawHead(k, ref info);
            SpriteDraw_Shadow(k, ref info);
        }
    }

    static readonly byte[] kYellowStalfos_Head_Char = {2, 2, 0, 4};
    static readonly byte[] kYellowStalfos_Head_Flags = {0x40, 0, 0, 0};
    static void YellowStalfos_DrawHead(int k, ref PrepOamCoordsRet info)  // 9ec69a
    {
        int oam = Oam.GetOamCurPtr();
        if (sprite_graphics[k] == 10 || sprite_B[k] == 0x80)
            return;
        int j = sprite_head_dir[k];
        Oam.SetOamHelper0(oam, (ushort)(info.x + (sbyte)sprite_B[k]), (ushort)(info.y - sprite_C[k]),
                      kYellowStalfos_Head_Char[j],
                      (byte)(kYellowStalfos_Head_Flags[j] | info.flags), 2);
    }

    static void YellowStalfos_EmancipateHead(int k)
    {
        int j = Sprite.Sprite_SpawnDynamically(k, 2, out SpriteSpawnInfo info);
        if (j >= 0)
        {
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_z[j] = 13;
            Sprite.Sprite_ApplySpeedTowardsLink(j, 16);
            sprite_delay_main[j] = 255;
            sprite_delay_aux1[j] = 32;
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_AB_CrystalMaiden (line 23254)
    // -----------------------------------------------------------------------
    static readonly ushort[] kCrystalMaiden_Msgs = { 0x133, 0x132, 0x137, 0x134, 0x136, 0x132, 0x135, 0x138, 0x13c };

    // -----------------------------------------------------------------------
    // Sprite_79_Bee (line 23961)
    // -----------------------------------------------------------------------
    static void Sprite_79_Bee(int k)
    {
        switch (sprite_ai_state[k])
        {
            case 0: Bee_DormantHive(k); break;
            case 1: Bee_Main(k); break;
            case 2: Bee_PutInBottle(k); break;
        }
    }

    static void Bee_DormantHive(int k)
    {
        if (sprite_E[k] != 0) return;
        sprite_state[k] = 0;
        for (int i = 11; i >= 0; i--)
            SpawnBeeFromHive(k);
    }

    static void SpawnBeeFromHive(int k)
    {
        int j = Sprite.Sprite_SpawnDynamically(k, 0x79, out SpriteSpawnInfo info);
        if (j >= 0)
        {
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
            InitializeSpawnedBee(j);
        }
    }

    static void InitializeSpawnedBee(int k)
    {
        sprite_ai_state[k] = 1;
        sprite_A[k] = sprite_delay_main[k] = kSpawnBee_InitDelay[k & 3];
        sprite_delay_aux4[k] = 96;
        sprite_x_vel[k] = (byte)kSpawnBee_InitVel[GetRandomNumber() & 7];
        sprite_y_vel[k] = (byte)kSpawnBee_InitVel[GetRandomNumber() & 7];
    }

    static void Bee_Main(int k)
    {
        Bee_HandleZ(k);
        Sprite.SpriteDraw_SingleSmall(k);
        Bee_HandleInteractions(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (Sprite.Sprite_ReturnIfRecoiling(k)) return;
        if (sprite_head_dir[k] != 0)
            Sprite.Sprite_SpawnSparkleGarnish(k);
        Bee_Bzzt(k);
        Sprite.Sprite_MoveXY(k);
        sprite_graphics[k] = (byte)((k ^ frame_counter) >> 1 & 1);
        if (sprite_delay_aux4[k] == 0)
        {
            Sprite.Sprite_CheckDamageToLink(k);
            if ((Sprite.Sprite_CheckDamageFromLink(k) & Sprite.kCheckDamageFromPlayer_Ne) != 0)
            {
                Sprite.Sprite_ShowMessageUnconditional(0xc8);
                sprite_ai_state[k] = 2;
                return;
            }
        }
        if (frame_counter == 0 && sprite_A[k] != 16)
            sprite_A[k] = (byte)(sprite_A[k] - 8);
        if (sprite_delay_main[k] == 0)
        {
            ushort x = (ushort)(link_x_coord + (GetRandomNumber() & 3) * 5);
            ushort y = (ushort)(link_y_coord + (GetRandomNumber() & 3) * 5);
            var pt = Sprite.Sprite_ProjectSpeedTowardsLocation(k, x, y, VersionTables.Byte("kBee_Speed", 20));
            sprite_y_vel[k] = (byte)pt.y;
            sprite_x_vel[k] = (byte)pt.x;
            sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & ~0x40) | (sign8((byte)pt.x) ? 0 : 0x40));
            sprite_delay_main[k] = (byte)(k + sprite_A[k]);
        }
    }

    static void Bee_HandleZ(int k)
    {
        sprite_z[k] = 16;
        if (sprite_head_dir[k] != 0)
            sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & 0xf1) | (((frame_counter >> 4 & 3) + 1) << 1));
    }

    static void Bee_HandleInteractions(int k)
    {
        if (submodule_index == 2 && (dialogue_message_index == 0xc8 || dialogue_message_index == 0xca))
            sprite_delay_aux4[k] = 40;
    }

    static void Bee_PutInBottle(int k)
    {
        Bee_HandleInteractions(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (choice_in_multiselect_box == 0)
        {
            int j = Sprite_Find_EmptyBottle();
            if (j >= 0)
            {
                Ram.Set_link_bottle_info(j, (byte)(7 + sprite_head_dir[k]));
                Hud.Hud_RefreshIcon();
                sprite_state[k] = 0;
                return;
            }
            Sprite.Sprite_ShowMessageUnconditional(0xca);
        }
        sprite_delay_aux4[k] = 64;
        sprite_ai_state[k] = 1;
    }

    static void Bee_Bzzt(int k)
    {
        if (((k ^ frame_counter) & 31) == 0)
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x2c);
    }

    static int Sprite_Find_EmptyBottle()
    {
        for (int i = 0; i < 4; i++)
            if (Ram.Get_link_bottle_info(i) == 2) return i;
        return -1;
    }

    // -----------------------------------------------------------------------
    // Sprite_B2_PlayerBee (line 24068)
    // -----------------------------------------------------------------------
    static readonly byte[] kGoodBee_Tab0 = {0xa, 0x14};
}
