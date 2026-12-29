using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.Sprite;
using static Triforge.ZeldaGame.TypeHelpers;

namespace Triforge.ZeldaGame;

/// <summary>sprite_main.c: the bosses and their projectiles.</summary>
public static partial class SpriteMain
{
    public static void Sprite_70_KingHelmasaurFireball(int k)  // 85807f
    {
        int oam = Oam.GetOamCurPtr();
        byte flags = kHelmasaurFireball_Flags[++sprite_subtype2[k] >> 2 & 1];

        if ((byte)((g_ram[oam + 0] = (byte)(sprite_x_lo[k] - BG2HOFS_copy2)) + 32) < 64 ||
            (byte)((g_ram[oam + 1] = (byte)(sprite_y_lo[k] - BG2VOFS_copy2)) + 16) < 32)
        {
            sprite_state[k] = 0;
            return;
        }
        g_ram[oam + 2] = kHelmasaurFireball_Char[sprite_graphics[k]];
        g_ram[oam + 3] = flags;
        bytewise_extended_oam[(oam - Oam.oam_buf) >> 2] = 2;

        if (Sprite_ReturnIfInactive(k))
            return;
        if (((k ^ frame_counter) & 3) == 0 &&
            (ushort)(SpriteAim.LinkX - cur_sprite_x + 8) < 16 &&
            (ushort)(SpriteAim.LinkY - cur_sprite_y + 16) < 16)
        {
            Sprite_AttemptDamageToLinkPlusRecoil(k);
        }
        switch (sprite_ai_state[k])
        {
            case 0:  // pre migrate down
                if (sprite_delay_main[k] == 0)
                {
                    sprite_delay_main[k] = 18;
                    sprite_ai_state[k] = 1;
                    sprite_y_vel[k] = 36;
                }
                break;
            case 1:  // migrate down
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 2;
                    sprite_delay_main[k] = 31;
                }
                sprite_y_vel[k] -= 2;
                Sprite_MoveY(k);
                break;
            case 2:  // delay tri split
                if (sprite_delay_main[k] == 0)
                    HelmasaurFireball_TriSplit(k);
                else
                    sprite_graphics[k] = kHelmasaurFireball_Gfx[sprite_delay_main[k] >> 3];
                break;
            case 3:  // delay quad split
                if (sprite_delay_main[k] == 0)
                {
                    HelmasaurFireball_QuadSplit(k);
                }
                else if (sprite_head_dir[k] < 20)
                {
                    sprite_head_dir[k]++;
                    Sprite_MoveXY(k);
                }
                break;
            case 4:  // move
                Sprite_MoveXY(k);
                break;
        }
    }

    // HelmasaurFireball_TriSplit and HelmasaurFireball_QuadSplit defined in SpriteMain_Part4.cs

    // =========================================================================
    // WallCannon (sprite types 0x66-0x69)
    // =========================================================================
    private static readonly sbyte[] kWallCannon_Xvel = { 0, 0, -16, 16 };
    private static readonly sbyte[] kWallCannon_Yvel = { -16, 16, 0, 0 };
    private static readonly byte[] kWallCannon_Gfx = { 0, 0, 2, 2 };
    private static readonly byte[] kWallCannon_OamFlags = { 0x40, 0, 0, 0x80 };
    private static readonly sbyte[] kWallCannon_Spawn_X = { 8, -8, 0, 0 };
    private static readonly sbyte[] kWallCannon_Spawn_Y = { 0, 0, 8, -8 };
    private static readonly sbyte[] kWallCannon_Spawn_Xvel_C = { 24, -24, 0, 0 };

    private static sbyte[] kWallCannon_Spawn_Xvel => VersionTables.SBytes("kWallCannon_Spawn_Xvel", kWallCannon_Spawn_Xvel_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly sbyte[] kWallCannon_Spawn_Yvel_C = { 0, 0, 24, -24 };

    private static sbyte[] kWallCannon_Spawn_Yvel => VersionTables.SBytes("kWallCannon_Spawn_Yvel", kWallCannon_Spawn_Yvel_C);   // (a version's own: tools/RomData/code_operands.txt)
    // =========================================================================
    // ArmosKnight BOSS (sprite type 0x53)
    // =========================================================================
    public static void Sprite_53_ArmosKnight(int k)
    {
        ReadOnlySpan<byte> kArmosKnight_Gfx1 = [5, 4, 3, 2, 1];
        ReadOnlySpan<sbyte> kArmosKnight_Xv = [16, -16];

        sprite_obj_prio[k] |= 0x30;
        ArmosKnight_Draw(k);
        if (Sprite_ReturnIfPaused(k)) return;
        if (sprite_state[k] != 9)
        {
            if (sprite_delay_main[k] != 0)
            {
                sprite_graphics[k] = kArmosKnight_Gfx1[sprite_delay_main[k] >> 3];
                return;
            }
            if (--byte_7E0FF8 == 1)
            {
                for (int j = 5; j >= 0; j--)
                {
                    sprite_health[j] = 48;
                    sprite_x_vel[j] = sprite_y_vel[j] = sprite_z_vel[j] = 0;
                }
            }
            sprite_state[k] = 0;
            if (Sprite_CheckIfBossScreenIsClear(k))
            {
                SpriteSpawnInfo info;
                int j = Sprite_SpawnDynamically(k, 0xea, out info);
                if (j >= 0)
                {
                    Sprite_SetSpawnedCoordinates(j, ref info);
                    sprite_z_vel[j] = 32;
                    sprite_A[j] = 1;
                }
            }
            return;
        }
        Sprite_MoveXY(k);
        Sprite_MoveZ(k);
        sprite_z_vel[k] -= 4;
        if (sign8(sprite_z[k]))
        {
            sprite_z_vel[k] = 0;
            sprite_z[k] = 0;
            if (byte_7E0FF8 != 1 && sprite_A[k] != 0)
            {
                sprite_z_vel[k] = 48;
                Misc.SpriteSfx_QueueSfx3WithPan(k, 0x16);
            }
        }
        if (sprite_F[k] != 0)
        {
            Sprite_ZeroVelocity_XY(k);
            sprite_ai_state[k] = 0;
            sprite_G[k] = 0;
        }
        if (Sprite_ReturnIfRecoiling(k)) return;
        if (sprite_A[k] == 0)
        {
            if (sprite_delay_main[k] == 0)
            {
                sprite_A[k]++;
                sprite_flags2[k] = (byte)((sprite_flags2[k] & 0x7f) - 2);
                sprite_defl_bits[k] &= unchecked((byte)~4);
                sprite_flags3[k] &= unchecked((byte)~0x40);
            }
            else
            {
                if (sprite_delay_main[k] == 64)
                    sound_effect_1 = 0x35;
                else if (sprite_delay_main[k] < 64)
                {
                    int j = ((sprite_delay_main[k] >> 1) ^ k) & 1;
                    sprite_x_vel[k] = (byte)kArmosKnight_Xv[j];
                    Sprite_MoveX(k);
                    sprite_x_vel[k] = 0;
                }
                Sprite_CheckDamageFromLink(k);
                if (Sprite_CheckDamageToLink_same_layer(k))
                {
                    Sprite_NullifyHookshotDrag();
                    Player.Sprite_RepelDash();
                }
            }
        }
        else if (byte_7E0FF8 == 1)
        {
            Sprite_ArmosCrusher(k);
        }
        else
        {
            Sprite_CheckDamageToAndFromLink(k);
            if (sprite_ai_state[k] == 0)
            {
                ushort x = (ushort)(overlord_y_hi[k] << 8 | overlord_x_hi[k]);
                ushort y = (ushort)(overlord_floor[k] << 8 | overlord_gen2[k]);
                var pt = Sprite_ProjectSpeedTowardsLocation(k, x, y, 16);
                sprite_x_vel[k] = pt.x;
                sprite_y_vel[k] = pt.y;
                Sprite_Get16BitCoords(k);
                if ((ushort)(x - cur_sprite_x + 2) < 4 && (ushort)(y - cur_sprite_y + 2) < 4)
                    sprite_ai_state[k] = 1;
            }
            else
            {
                sprite_x_lo[k] = overlord_x_hi[k];
                sprite_x_hi[k] = overlord_y_hi[k];
                sprite_y_lo[k] = overlord_gen2[k];
                sprite_y_hi[k] = overlord_floor[k];
            }
        }
    }

    // Sprite_ArmosCrusher defined in SpriteMain_Part4.cs

    private static readonly sbyte[] kArmosKnight_Draw_X = {
        -8,  8,  -8,  8, -10, 10, -10, 10, -10, 10, -10, 10, -12, 12, -12, 12,
        -14, 14, -14, 14, -16, 24, -16, 24,
    };
    private static readonly sbyte[] kArmosKnight_Draw_Y = {
        -8,  -8,  8,  8, -10, -10, 10, 10, -10, -10, 10, 10, -12, -12, 12, 12,
        -14, -14, 14, 14, -16, -16, 24, 24,
    };
    private static readonly byte[] kArmosKnight_Draw_Char = {
        0xc0, 0xc2, 0xe0, 0xe2, 0xc0, 0xc2, 0xe0, 0xe2, 0xc4, 0xc4, 0xc4, 0xc4, 0xc6, 0xc6, 0xc6, 0xc6,
        0xc8, 0xc8, 0xc8, 0xc8, 0xd8, 0xd8, 0xd8, 0xd8,
    };
    private static readonly byte[] kArmosKnight_Draw_Flags = {
        0, 0,    0,    0,    0, 0,    0,    0, 0x40, 0, 0xc0, 0x80, 0x40, 0, 0xc0, 0x80,
        0x40, 0, 0xc0, 0x80, 0x40, 0, 0xc0, 0x80,
    };
    private static readonly byte[] kArmosKnight_Draw_Big = {
        2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2, 2,
        2, 2, 2, 2, 0, 0, 0, 0,
    };
    private static void ArmosKnight_Draw(int k)  // 85a274
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        if (sprite_A[k] == 0 && submodule_index != 7)
            Oam_AllocateDeferToPlayer(k);
        int oam = Oam.GetOamCurPtr();
        int g = sprite_graphics[k];
        for (int i = 3; i >= 0; i--, oam += 4)
        {
            int j = g * 4 + i;
            Oam.SetOamHelper0(oam, (ushort)(info.x + kArmosKnight_Draw_X[j]), (ushort)(info.y + kArmosKnight_Draw_Y[j]),
                              kArmosKnight_Draw_Char[j], (byte)(kArmosKnight_Draw_Flags[j] | info.flags),
                              kArmosKnight_Draw_Big[j]);
        }
        if (g != 0)
            return;
        if (sprite_A[k] != 0)
        {
            int spr_idx = 76 + k * 2;
            oam_cur_ptr = (ushort)(0x800 + spr_idx * 4);
            oam_ext_cur_ptr = (ushort)(0xA20 + spr_idx);
        }
        oam = Oam.GetOamCurPtr();
        int z = sprite_z[k];
        z = ((z >= 32) ? 32 : z) >> 3;
        ushort y = (ushort)(Sprite_GetY(k) - BG2VOFS_copy2);
        Oam.SetOamHelper0(oam + 4 * 4, (ushort)(info.x - 8 + z), (ushort)(y + 12), 0xe4, 0x25, 2);
        Oam.SetOamHelper0(oam + 5 * 4, (ushort)(info.x + 8 - z), (ushort)(y + 12), 0xe4, 0x25 | 0x40, 2);
    }

    // =========================================================================
    // Lanmolas BOSS (sprite type 0x54)
    // =========================================================================
    private static readonly byte[] kLanmola_RandB = { 0x58, 0x50, 0x60, 0x70, 0x80, 0x90, 0xa0, 0x98 };
    private static readonly byte[] kLanmola_RandC = { 0x68, 0x60, 0x70, 0x80, 0x90, 0xa0, 0xa8, 0x80 };
    private static readonly sbyte[] kLanmola_ZVel = { 2, -2 };

    public static void Sprite_54_Lanmolas(int k)  // 85a3a2
    {
        PrepOamCoordsRet info = new();
        Sprite_PrepOamCoord(k, ref info);
        Lanmola_Draw(k);
        if (Sprite_ReturnIfPaused(k))
            return;
        switch (sprite_ai_state[k]) {
        case 0:
            if ((sprite_delay_main[k] | sprite_pause[k]) == 0) {
                sprite_delay_main[k] = 127;
                sprite_ai_state[k] = 1;
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x35);
            }
            break;
        case 1:
            if (sprite_delay_main[k] == 0) {
                Lanmola_SpawnShrapnel(k);
                sound_effect_ambient = 0x13;
                sprite_B[k] = kLanmola_RandB[FightDraws.Draw(FightDraws.Lanmolas) & 7];
                sprite_C[k] = kLanmola_RandC[FightDraws.Draw(FightDraws.Lanmolas) & 7];
                sprite_ai_state[k] = 2;
                sprite_z_vel[k] = 24;
                sprite_anim_clock[k] = 0;
                sprite_G[k] = 0;
                Lanmolas_lbl_a(k);
            }
            break;
        case 2: {
            Sprite_CheckDamageToAndFromLink(k);
            Sprite_MoveZ(k);
            if (sprite_anim_clock[k] == 0) {
                if (--sprite_z_vel[k] == 0)
                    sprite_anim_clock[k]++;
            } else if ((frame_counter & 1) == 0) {
                int j = sprite_G[k] & 1;
                if ((sprite_z_vel[k] += (byte)kLanmola_ZVel[j]) == (byte)kDesertBarrier_Xv[j])
                    sprite_G[k]++;
            }
            ushort x = Sprite_GetX(k), y = Sprite_GetY(k);
            ushort x2 = (ushort)(sprite_x_hi[k] << 8 | sprite_B[k]);
            ushort y2 = (ushort)(sprite_y_hi[k] << 8 | sprite_C[k]);
            if ((ushort)(x - x2 + 2) < 4 && (ushort)(y - y2 + 2) < 4)
                sprite_ai_state[k] = 3;
            var pt = Sprite_ProjectSpeedTowardsLocation(k, x2, y2, 10);
            sprite_y_vel[k] = pt.y;
            sprite_x_vel[k] = pt.x;
            Sprite_MoveXY(k);
            break;
        }
        case 3:
            Sprite_CheckDamageToAndFromLink(k);
            Sprite_MoveXY(k);
            Sprite_MoveZ(k);
            if (!sign8((byte)(sprite_z_vel[k] + 20)))
                sprite_z_vel[k] -= 1;
            if (sign8(sprite_z[k])) {
                sprite_ai_state[k] = 4;
                sprite_delay_main[k] = 128;
                Lanmolas_lbl_a(k);
            }
            break;
        case 4:
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k] = 0;
                sprite_x_lo[k] = kLanmola_RandB[FightDraws.Draw(FightDraws.Lanmolas) & 7];
                sprite_y_lo[k] = kLanmola_RandC[FightDraws.Draw(FightDraws.Lanmolas) & 7];
            }
            break;
        case 5:
            if (sprite_delay_main[k] == 0) {
                sprite_state[k] = 0;
                if (Sprite_CheckIfBossScreenIsClear(k)) {
                    int j = Sprite_SpawnDynamically(k, 0xEA, out SpriteSpawnInfo sinfo);
                    Sprite_SetSpawnedCoordinates(j, ref sinfo);
                    sprite_z_vel[j] = 32;
                    sprite_A[j] = 3;
                }
            }
            if (sprite_delay_main[k] >= 32 && sprite_delay_main[k] < 160 && (sprite_delay_main[k] & 15) == 0) {
                int i = ((sprite_subtype2[k] - garnish_y_lo[k] * 8) & 0x3f) + k * 0x40;
                byte xlo = (byte)(moldorm_x_lo[i] - BG2HOFS_copy2);
                byte ylo = (byte)(moldorm_y_lo[i] - beamos_x_hi[i] - BG2VOFS_copy2);
                int j = Sprite_SpawnDynamically(k, 0x00, out SpriteSpawnInfo sinfo);
                if (j >= 0) {
                    load_chr_halfslot_even_odd = 11;
                    sprite_state[j] = 4;
                    sprite_delay_main[j] = 31;
                    sprite_A[j] = 31;
                    Sprite_SetX(j, (ushort)(BG2HOFS_copy2 + xlo));
                    Sprite_SetY(j, (ushort)(BG2VOFS_copy2 + ylo));
                    sprite_flags2[j] = 3;
                    sprite_oam_flags[j] = 0xc;
                    Misc.SpriteSfx_QueueSfx2WithPan(k, 0xc);
                    if (!sign8(garnish_y_lo[k]))
                        garnish_y_lo[k]--;
                }
            }
            break;
        }
    }

    private static void Lanmolas_lbl_a(int k)
    {
        sprite_D[k] = sprite_x_lo[k];
        sprite_wallcoll[k] = sprite_y_lo[k];
        sprite_delay_aux1[k] = 74;
    }

    private static void Sprite_09_GiantMoldorm(int k)
    {
        GiantMoldorm_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (sprite_ai_state[k] == 3)
        {
            if (sprite_delay_aux4[k] == 0) { sprite_state[k] = 4; sprite_A[k] = 0; sprite_delay_main[k] = 224; }
            else sprite_hit_timer[k] = (byte)(sprite_delay_aux4[k] | 224);
            return;
        }
        Sprite.Sprite_CheckDamageFromLink(k);
        bool low_health = sprite_health[k] < VersionTables.Byte("kGiantMoldorm_LowHealth", 3);
        sprite_subtype2[k] += (byte)(low_health ? 2 : 1);
        if ((frame_counter & (low_health ? 3 : 7)) == 0) Misc.SpriteSfx_QueueSfx3WithPan(k, 0x31);
        if (sprite_F[k] != 0) { sprite_delay_aux2[k] = 64; if ((frame_counter & 3) == 0) sprite_F[k]--; return; }
        if (link_incapacitated_timer == 0 && Sprite.Sprite_CheckDamageToLink(k))
        {
            Player.Link_CancelDash();
            SpriteAim.End();   // port: mods, away from Link
            var pt = Sprite.Sprite_ProjectSpeedTowardsLink(k, 0x28);
            link_actual_vel_y = (byte)pt.y;
            link_actual_vel_x = (byte)pt.x;
            link_incapacitated_timer = 24;
            sprite_delay_aux1[k] = 48;
            // For some reason they forgot to or in the sfx.
            sound_effect_2 = (byte)(Misc.Sprite_CalculateSfxPan(k) | ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0 ? 0x32 : 0));
        }
        int j2 = sprite_D[k] + (low_health ? 16 : 0);
        sprite_x_vel[k] = (byte)kGiantMoldorm_Xvel[j2];
        sprite_y_vel[k] = (byte)kGiantMoldorm_Yvel[j2];
        Sprite.Sprite_MoveXY(k);
        if (Sprite.Sprite_CheckTileCollision(k) != 0)
        {
            sprite_D[k] = kGiantMoldorm_NextDir[sprite_D[k]];
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x21);
        }
        switch (sprite_ai_state[k])
        {
            case 0:
                if (sprite_delay_main[k] == 0) { int jj = 1; if (++sprite_G[k] == 3) { sprite_G[k] = 0; jj = 2; } sprite_ai_state[k] = (byte)jj; sprite_head_dir[k] = (byte)((FightDraws.Draw(FightDraws.Moldorm) & 2) - 1); sprite_delay_main[k] = (byte)((FightDraws.Draw(FightDraws.Moldorm) & 31) + 32); }
                break;
            case 1:
                if (sprite_delay_main[k] == 0) { sprite_delay_main[k] = (byte)((FightDraws.Draw(FightDraws.Moldorm) & 15) + 8); sprite_ai_state[k] = 0; }
                else if ((sprite_delay_main[k] & 3) == 0) sprite_D[k] = (byte)((sprite_D[k] + sprite_head_dir[k]) & 0xf);
                break;
            case 2:
                if (((k ^ frame_counter) & 3) == 0)
                {
                    Sprite.Sprite_ApplySpeedTowardsLink(k, 0x1f);
                    byte dir = (byte)(Sprite.Sprite_ConvertVelocityToAngle(sprite_x_vel[k], sprite_y_vel[k]) - sprite_D[k]);
                    if (dir == 0) { sprite_ai_state[k] = 0; sprite_delay_main[k] = 48; }
                    else sprite_D[k] += (byte)(sign8(dir) ? -1 : 1);
                }
                break;
        }
    }

    // =========================================================================
    // Vulture, Deadrock, Sluggula, Poe, MiniMoldorm, Moblin, Snapdragon,
    // Ropa, Hinox, RedBari, MiniHelmasaur, HardhatBeetle, Antifairy,
    // Cucco, Hoarder - simplified stubs (lines 8353-9599)
    // =========================================================================

    private static readonly byte[] kVulture_Gfx = { 1, 2, 3, 2 };
    // -----------------------------------------------------------------------
    // Sprite_D6_Ganon (line 14599) - Full Ganon boss AI
    // -----------------------------------------------------------------------
    /// <summary>Sprite_D6_Ganon's blink after a hit (sprite_delay_aux1): invincible, his frame 15; true while it lasts.</summary>
    private static bool Ganon_Blinks(int k)
    {
        if (sprite_delay_aux1[k] == 0)
            return false;
        if (ParallelWorlds.On)
            return true;   // (1D:8EFB: he only stands still)
        sprite_graphics[k] = 15;
        Ganon_EnableInvincibility(k);
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        return true;
    }

    /// <summary>Sprite_D6_Ganon's health while his bats fly: no hit takes more (1D:9207, 924C, 9293: lower in Parallel Worlds).</summary>
    private static void Ganon_KeepsForTheBats(int k)
    {
        int least = ParallelWorlds.On ? 0x60 : 160;
        if (sprite_health[k] <= least) sprite_health[k] = (byte)least;
    }

    /// <summary>Sprite_D6_Ganon's torches going out (sprite_delay_aux2).</summary>
    private static void Ganon_PutOutTorches(int k)
    {
        if (sprite_delay_aux2[k] == 1)
            Dungeon.Ganon_ExtinguishTorch();
        else if (sprite_delay_aux2[k] == 16)
            Ganon_ExtinguishTorch_adjust_translucency();
    }

    public static void Sprite_D6_Ganon(int k)
    {
        if (sign8((sbyte)sprite_ai_state[k]))
        {
            if (Sprite.Sprite_ReturnIfInactive(k)) return;
            if (sprite_delay_main[k] == 0) sprite_state[k] = 0;
            if ((sprite_delay_main[k] & 1) == 0) Ganon_Draw(k);
            return;
        }

        if (sprite_delay_aux4[k] != 0)
        {
            ReadOnlySpan<byte> kGanon_GfxB = [16, 10];
            sprite_graphics[k] = kGanon_GfxB[sprite_D[k]];
        }

        if (byte_7E04C5 == 2 && byte_7E04C5 != sprite_room[k] && !ParallelWorlds.On)   // (1D:8EE7: no blink when the torches burn again)
            sprite_delay_aux1[k] = 64;

        sprite_room[k] = byte_7E04C5;

        Ganon_Draw(k);
        if (GameCode.Has(CodeDifference.GanonTorchesBeforeHisBlink))
        {
            if (Sprite.Sprite_ReturnIfInactive(k)) return;
            Ganon_PutOutTorches(k);
            if (Ganon_Blinks(k)) return;
        }
        else
        {
            if (Ganon_Blinks(k)) return;
            if (Sprite.Sprite_ReturnIfInactive(k)) return;
            Ganon_PutOutTorches(k);
        }

        PairU8 pair = Sprite.Sprite_IsRightOfLink(k);
        ReadOnlySpan<byte> kGanon_HeadDir0 = [2, 0];
        sprite_head_dir[k] = (byte)((byte)(pair.b + 32) < 64 ? 1 : kGanon_HeadDir0[pair.a]);

        if (sprite_delay_aux4[k] != 0)
        {
            sprite_ignore_projectile[k] = sprite_delay_aux4[k];
            if (Sprite.Sprite_ReturnIfRecoiling(k)) return;
            sprite_delay_main[k] = 0;
            return;
        }

        if ((sprite_ignore_projectile[k] | flag_is_link_immobilized) == 0 && byte_7E04C5 == 2)
            Sprite.Sprite_CheckDamageToAndFromLink(k);
        sprite_ignore_projectile[k] = 0;

        int j;
        switch (sprite_ai_state[k])
        {
            case 0:
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 1;
                    sprite_delay_main[k] = 128;
                }
                else if (sprite_delay_main[k] == 32)
                    music_control = 0x1f;
                else if (sprite_delay_main[k] == 64)
                {
                    dialogue_message_index = 0x16f;
                    Sprite.Sprite_ShowMessageMinimal();
                }
                break;
            case 1:
                if (sprite_health[k] < 209) sprite_health[k] = 208;
                if (sprite_delay_main[k] < 64)
                {
                    ReadOnlySpan<byte> kGanon_Gfx1 = [2, 10];
                    if (sprite_delay_main[k] == 0)
                        Ganon_SelectWarpLocation(k, 5);
                    else
                        sprite_graphics[k] = kGanon_Gfx1[sprite_D[k]];
                }
                else if (sprite_delay_main[k] != 64)
                {
                    Ganon_Phase1_AnimateTridentSpin(k);
                }
                else
                {
                    ReadOnlySpan<sbyte> kGanon_X1 = [24, -16];
                    ReadOnlySpan<sbyte> kGanon_Y1 = [4, 4];
                    ReadOnlySpan<sbyte> kGanon_Xvel1 = [32, 28, 24, 16, 0, -16, -24, -28, -32, -28, -24, -16, 0, 16, 24, 28];
                    ReadOnlySpan<sbyte> kGanon_Yvel1 = [0, 16, 24, 28, 32, 28, 24, 16, 0, -16, -24, -28, -32, -28, -24, -16];
                    sprite_G[k] = 0;
                    j = Sprite.Sprite_SpawnDynamically(k, 0xc9, out SpriteSpawnInfo info);
                    if (j >= 0)
                    {
                        int i = sprite_D[k];
                        Sprite.Sprite_SetX(j, info.r0_x + kGanon_X1[i]);
                        Sprite.Sprite_SetY(j, info.r2_y + kGanon_Y1[i]);
                        Sprite.Sprite_ApplySpeedTowardsLink(k, 31);
                        byte angle = Sprite.Sprite_ConvertVelocityToAngle(sprite_x_vel[k], sprite_y_vel[k]);
                        sprite_x_vel[j] = (byte)kGanon_Xvel1[(angle - 2) & 0xf];
                        sprite_y_vel[j] = (byte)kGanon_Yvel1[(angle - 2) & 0xf];
                        sprite_delay_main[j] = 112;
                        sprite_anim_clock[j] = 2;
                        sprite_oam_flags[j] = 1;
                        sprite_flags2[j] = 4;
                        sprite_defl_bits[j] = 0x84;
                        sprite_D[j] = 2;
                        sprite_bump_damage[j] = 7;
                        sprite_ignore_projectile[j] = 7;
                    }
                }
                break;
            case 2:
            {
                ReadOnlySpan<byte> kGanon_Gfx2_0 = [0, 8];
                if (sprite_health[k] < 209) sprite_health[k] = 208;
                sprite_graphics[k] = kGanon_Gfx2_0[sprite_D[k]];
                if (sprite_delay_main[k] != 0)
                {
                    sprite_ignore_projectile[k]++;
                    if ((sprite_delay_main[k] & 1) != 0) sprite_graphics[k] = 255;
                }
                break;
            }
            case 3:
                if (sprite_health[k] < 209) sprite_health[k] = 208;
                if (sprite_delay_main[k] != 0)
                    Ganon_Phase1_AnimateTridentSpin(k);
                else
                {
                    sprite_ai_state[k] = 6;
                    sprite_delay_main[k] = 127;
                    Ganon_HandleAnimation_Idle(k);
                }
                break;
            case 4:
                if (sprite_health[k] < 209) sprite_health[k] = 208;
                if (sprite_delay_main[k] != 0)
                    Ganon_ShakeHead(k);
                else
                    Ganon_SelectWarpLocation(k, 5);
                break;
            case 13:
                sprite_health[k] = (byte)(ParallelWorlds.On ? 0xc4 : 100);   // (1D:94F6)
                goto case 5;
            case 5:
            case 10:
            case 18:
            {
                sprite_ignore_projectile[k]++;
                ushort tx = (ushort)(sprite_x_hi[k] << 8 | Get_swamola_target_x_lo(0));
                ushort ty = (ushort)(sprite_y_hi[k] << 8 | Get_swamola_target_y_lo(0));
                if (Ganon_AttemptTridentCatch(tx, ty))
                {
                    sprite_D[k] = (byte)(sprite_subtype[k] >> 2);
                    if (sprite_ai_state[k] == 5)
                    {
                        sprite_ai_state[k] = 2;
                        sprite_delay_main[k] = 32;
                    }
                    else if (ParallelWorlds.On)
                        (sprite_ai_state[k], sprite_delay_main[k]) = ParallelWorlds.GanonAfterWarp(sprite_health[k]);
                    else if (sprite_health[k] >= 161)
                    {
                        sprite_ai_state[k] = 11;
                        sprite_delay_main[k] = 40;
                    }
                    else if (sprite_health[k] >= 97)
                    {
                        sprite_ai_state[k] = 14;
                        sprite_delay_main[k] = 40;
                    }
                    else
                    {
                        sprite_ai_state[k] = 17;
                        sprite_delay_main[k] = 104;
                    }
                }
                else
                {
                    ProjectSpeedRet pt = Sprite.Sprite_ProjectSpeedTowardsLocation(k, tx, ty, 32);
                    Sprite.Sprite_ApproachTargetSpeed(k, pt.x, pt.y);
                    Sprite.Sprite_MoveXY(k);
                    if (sprite_delay_main[k] == 0 || (frame_counter & 1) != 0)
                    {
                        sprite_graphics[k] = 255;
                        return;
                    }
                    ReadOnlySpan<byte> kGanon_Gfx5 = [2, 10];
                    sprite_graphics[k] = kGanon_Gfx5[sprite_D[k]];
                    if ((frame_counter & 7) == 0)
                    {
                        j = Sprite.Sprite_SpawnDynamically(k, 0xd6, out SpriteSpawnInfo info);
                        if (j >= 0)
                        {
                            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
                            sprite_ignore_projectile[j] = 24;
                            sprite_delay_main[j] = 24;
                            sprite_ai_state[j] = 255;
                            sprite_graphics[j] = sprite_graphics[k];
                            sprite_head_dir[j] = sprite_head_dir[k];
                        }
                    }
                }
                break;
            }
            case 6:
                if (sprite_health[k] < 209) sprite_health[k] = 208;
                if (sprite_delay_main[k] == 0)
                {
                    if (sprite_health[k] >= 209 && !ParallelWorlds.On)   // (1D:92B5: always on to the bats)
                    {
                        sprite_ai_state[k] = 1;
                        sprite_delay_main[k] = 128;
                    }
                    else
                    {
                        sprite_delay_main[k] = 255;
                        sprite_ai_state[k] = 7;
                    }
                }
                else
                {
                    Ganon_ShakeHead(k);
                }
                break;
            case 7:
                Ganon_KeepsForTheBats(k);
                overlord_x_lo[2] = 40;
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 8;
                    sprite_delay_main[k] = 255;
                }
                else
                {
                    if (sprite_delay_main[k] < 0xc0 && (sprite_delay_main[k] & 0xf) == 0)
                        Ganon_SpawnSpiralBat(k);
                    Ganon_Phase1_AnimateTridentSpin(k);
                    Ganon_HandleFireBatCircle(k);
                }
                break;
            case 8:
            {
                ReadOnlySpan<sbyte> kGanon_Tab2 = [0, 0, 0, 0, -1, -1, -2, -1, 0, 0, 0, 0, 1, 2, 1, 1];
                ReadOnlySpan<byte> kGanon_Delay8 = [0x10, 0x30, 0x50, 0x70, 0x90, 0xb0, 0xd0, 0xbd];
                Ganon_KeepsForTheBats(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 9;
                    sprite_delay_main[k] = 127;
                    Ganon_HandleAnimation_Idle(k);
                    for (j = 8; j != 0; j--)
                    {
                        sprite_ai_state[j] = 2;
                        sprite_delay_main[j] = kGanon_Delay8[j - 1];
                    }
                }
                else
                {
                    overlord_x_lo[2] = (byte)(overlord_x_lo[2] + kGanon_Tab2[sprite_delay_main[k] >> 4 & 15]);
                    Ganon_Phase1_AnimateTridentSpin(k);
                    Ganon_HandleFireBatCircle(k);
                }
                break;
            }
            case 9:
                Ganon_KeepsForTheBats(k);
                if (sprite_delay_main[k] == 0)
                    Ganon_SelectWarpLocation(k, 10);
                else
                    Ganon_ShakeHead(k);
                break;
            case 11:
                sprite_ignore_projectile[k]++;
                Ganon_HandleAnimation_Idle(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_delay_main[k] = 255;
                    sprite_ai_state[k] = 7;
                }
                else if ((sprite_delay_main[k] & 1) != 0)
                    sprite_graphics[k] = 255;
                break;
            case 12:
            {
                j = sprite_delay_main[k];
                if (j == 0)
                {
                    Ganon_SelectWarpLocation(k, 13);
                    return;
                }
                int t = 0;
                if (j < 96)
                {
                    t = 1;
                    if (j < 72)
                    {
                        if (j == 66) Ganon_Func1(k, 3);
                        t = 2;
                    }
                }
                if (sprite_D[k] != 0) t += 3;
                ReadOnlySpan<byte> kGanon_Gfx12 = [5, 6, 7, 13, 14, 10];
                sprite_graphics[k] = kGanon_Gfx12[t];
                if ((sprite_hit_timer[k] & 127) == 1)
                {
                    sprite_ai_state[k] = 15;
                    sprite_z_vel[k] = 24;
                    sprite_delay_main[k] = 0;
                }
                break;
            }
            case 14:
                sprite_ignore_projectile[k]++;
                Ganon_HandleAnimation_Idle(k);
                sprite_G[k] = 0;
                if (sprite_delay_main[k] == 0)
                {
                    if ((FightDraws.Draw(FightDraws.GanonWarps) & 1) != 0)
                        Ganon_SelectWarpLocation(k, 13);
                    else
                    {
                        sprite_delay_main[k] = 127;
                        sprite_ai_state[k] = 12;
                    }
                }
                else if ((sprite_delay_main[k] & 1) != 0)
                    sprite_graphics[k] = 255;
                break;
            case 15:
            {
                ReadOnlySpan<byte> kGanon_Gfx15 = [6, 14];
                if (sprite_delay_main[k] != 0)
                {
                    if (sprite_delay_main[k] == 1)
                    {
                        sprite_ai_state[k] = 16;
                        sprite_z_vel[k] = 160;
                        return;
                    }
                }
                else
                {
                    Sprite.Sprite_MoveZ(k);
                    if (--sprite_z_vel[k] == 0)
                        sprite_delay_main[k] = 32;
                }
                sprite_graphics[k] = kGanon_Gfx15[sprite_D[k]];
                break;
            }
            case 16:
            {
                bg1_y_offset = 0;
                if (sprite_delay_main[k] != 0)
                {
                    if (sprite_delay_main[k] == 1)
                    {
                        sound_effect_ambient = 5;
                        Ganon_SelectWarpLocation(k, 13);
                        flag_is_link_immobilized = 0;
                        Ganon_SpawnFallingTilesOverlord(k);
                        if (sprite_anim_clock[k] >= 4)
                        {
                            Ganon_SelectWarpLocation(k, 10);
                            sprite_health[k] = (byte)(ParallelWorlds.On ? 0xc0 : 96);   // (1D:906F)
                            sprite_delay_aux2[k] = 224;
                            dialogue_message_index = 0x170;
                            Sprite.Sprite_ShowMessageMinimal();
                        }
                    }
                    else
                    {
                        bg1_y_offset = (ushort)(((sprite_delay_main[k] - 1) & 1) != 0 ? -1 : 1);
                        flag_is_link_immobilized = 1;
                    }
                }
                else
                {
                    ReadOnlySpan<byte> kGanon_Gfx16 = [2, 10];
                    Sprite.Sprite_MoveZ(k);
                    if (sign8(sprite_z[k]))
                    {
                        sprite_z_vel[k] = 0;
                        sprite_z[k] = 0;
                        sprite_delay_main[k] = 96;
                        sound_effect_ambient = 7;
                        Misc.SpriteSfx_QueueSfx2WithPan(k, 0xc);
                    }
                    sprite_graphics[k] = kGanon_Gfx16[sprite_D[k]];
                }
                break;
            }
            case 17:
            {
                ReadOnlySpan<byte> kGanon_Gfx17b = [6, 14];
                ReadOnlySpan<byte> kGanon_Gfx17 = [7, 10];
                sprite_graphics[k] = kGanon_Gfx17b[sprite_D[k]];
                if (sprite_delay_main[k] == 0)
                {
                    Ganon_SelectWarpLocation(k, 0x12);
                    return;
                }
                else if (sprite_delay_main[k] == 52)
                    Ganon_Func1(k, 5);
                else if (sprite_delay_main[k] < 52)
                    sprite_graphics[k] = kGanon_Gfx17[sprite_D[k]];
                if (sprite_delay_main[k] >= 72 || sprite_delay_main[k] < 40)
                {
                    sprite_ignore_projectile[k]++;
                    if ((sprite_delay_main[k] & 1) != 0)
                        sprite_graphics[k] = 0xff;
                }
                Ganon_EnableInvincibility(k);
                break;
            }
            case 19:
                sprite_oam_flags[k] = 5;
                sprite_flags[k] = 2;
                if (sprite_delay_main[k] == 0)
                {
                    sprite_oam_flags[k] = 1;
                    Ganon_SelectWarpLocation(k, 18);
                    sprite_type[k] = 0xd6;
                    sprite_hit_timer[k] = 0;
                }
                else
                {
                    ReadOnlySpan<byte> kGanon_Gfx19 = [5, 13];
                    sprite_graphics[k] = kGanon_Gfx19[sprite_D[k]];
                }
                break;
        }
    }

    // -----------------------------------------------------------------------
    // Ganon_Draw data tables
    // -----------------------------------------------------------------------
    private static readonly sbyte[] kGanon_Draw_X = {
         18,  -8,   8, -8,   8, -18, -18, 18,  -8,   8,  -8,   8,  18,  -8,   8, -8,
          8, -18, -18, 18,  -8,   8,  -8,  8,  16,  -8,   8,  -8,   8, -18, -18, 16,
         -8,   8, -11, 11,  16,  -8,   8, -8,   8, -18, -18,  16,  -8,   8, -11, 11,
         16,  -8,   8, -8,   8, -18, -18, 16,  -8,   8, -11,  11,  18,  -8,   8, -8,
          8, -18, -18, 18,  -8,   8,  -8,  8,  18,  -8,   8,  -8,   8, -18, -18, 18,
         -8,   8,  -8,  8,  18,  -8,   8, -8,   8, -18, -18,  18,  -8,   8, -11, 11,
         -8,   8,  -8,  8,  -8,   8,  -8,  8, -18, -18,  18,  18,  -8,   8,  -8,  8,
         -8,   8,  -8,  8, -18, -18,  18, 18,  -8,   8,  -8,   8,  -8,   8, -10, 10,
        -18, -18,  18, 18,  -8,   8,  -8,  8,  -8,   8, -10,  10, -18, -18,  18, 18,
         -8,   8,  -8,  8,  -8,   8, -10, 10, -18, -18,  18,  18,  -8,   8,  -8,  8,
         -8,   8,  -8,  8, -18, -18,  18, 18,  -8,   8,  -8,   8,  -8,   8,  -8,  8,
        -18, -18,  18, 18,  -7,  -8,   8, -8,   8,  -9,   8, -14, -14,  -8,   8,  8,
         -8,   8,  -8,  8, -18, -18,  18, 18,  -8,   8, -11,  11,
    };
    private static readonly sbyte[] kGanon_Draw_Y = {
         -8, -16, -16, -13, -13,  -9,  -1, -16,   3,   3,   8,   8,  -8, -16, -16, -13,
        -13,  -9,  -1, -16,   3,   3,   8,   8,   5, -10, -10, -13, -13,  -7,   1,  -3,
          3,   3,   8,   8,   5, -10, -10, -13, -13,  -7,   1,  -3,   3,   3,   8,   8,
          5, -10, -10, -13, -13,  -7,   1,  -3,   3,   3,   8,   8,  -1, -16, -16, -13,
        -13,  -9,  -1,  -9,   3,   3,   8,   8, -10, -16, -16, -13, -13, -18, -10, -18,
          3,   3,   8,   8,   1, -10, -10, -13, -13,  -7,   1,  -7,   3,   3,   8,   8,
        -12, -12,   4,   4, -18, -18,  10,  10, -16,  -8,  -4,   4, -12, -12,   4,   4,
        -18, -18,  10,  10, -16,  -8,  -4,   4, -12, -12,   4,   4, -12, -12,  10,  10,
         -4,   4,  -4,   4, -12, -12,   4,   4, -12, -12,  10,  10,  -4,   4,  -4,   4,
        -12, -12,   4,   4, -12, -12,  10,  10,  -4,   4,  -4,   4, -12, -12,   4,   4,
        -18, -18,  10,  10,  -4,   4,  -4,   4, -12, -12,   4,   4, -18, -18,  10,  10,
        -16,  -8, -16,  -8,  -7, -12, -12,   4,   4,   7,  13, -11,  -4, -16, -16, -16,
        -10, -10, -13, -13,  -7,  -7,  -7,  -7,   3,   3,   8,   8,
    };
    private static readonly byte[] kGanon_Draw_Char = {
        0x16,    0,    0,    2,    2,    8, 0x18,    6, 0x22, 0x22, 0x20, 0x20, 0x46,    0,    0,    2,
           2,    8, 0x18, 0x36, 0x22, 0x22, 0x20, 0x20, 0x1a,    0,    0,    4,    4, 0x38, 0x48,  0xa,
        0x24, 0x24, 0x20, 0x20, 0x1a, 0x40, 0x42,    4,    4, 0x38, 0x48,  0xa, 0x24, 0x24, 0x20, 0x20,
        0x1a, 0x42, 0x40,    4,    4, 0x38, 0x48,  0xa, 0x24, 0x24, 0x20, 0x20, 0x18,    0,    0,    2,
           2,    8, 0x18,    8, 0x22, 0x22, 0x20, 0x20, 0x16, 0x6a, 0x6a,  0xe,  0xe,    6, 0x16,    6,
        0x22, 0x22, 0x20, 0x20, 0x48,    0,    0,    4,    4, 0x38, 0x48, 0x38, 0x24, 0x24, 0x20, 0x20,
        0x4e, 0x4e, 0x6e, 0x6e, 0x6c, 0x6c, 0xa2, 0xa2,  0xc, 0x1c, 0x3c, 0x4c, 0x4e, 0x4e, 0x6e, 0x6e,
        0x6c, 0x6c, 0xa2, 0xa2, 0x3a, 0x4a, 0x3c, 0x4c, 0x84, 0x84, 0xa4, 0xa4, 0xa0, 0xa0, 0xa2, 0xa2,
        0x3c, 0x4c, 0x3c, 0x4c, 0x84, 0x84, 0xa4, 0xa4, 0x80, 0x82, 0xa2, 0xa2, 0x3c, 0x4c, 0x3c, 0x4c,
        0x84, 0x84, 0xa4, 0xa4, 0x82, 0x80, 0xa2, 0xa2, 0x3c, 0x4c, 0x3c, 0x4c, 0x4e, 0x4e, 0x6e, 0x6e,
        0x6c, 0x6c, 0xa2, 0xa2, 0x3c, 0x4c, 0x3c, 0x4c, 0x4e, 0x4e, 0x6e, 0x6e, 0x6c, 0x6c, 0xa2, 0xa2,
         0xc, 0x1c,  0xc, 0x1c, 0xe0, 0xc6, 0xc8, 0xe6, 0xe8, 0x20, 0x20,    8, 0x18, 0xc0, 0xc2, 0xc2,
           0,    0, 0xce, 0xce, 0xec, 0xec, 0xec, 0xec, 0xee, 0xee, 0xc4, 0xc4,
    };
    private static readonly byte[] kGanon_Draw_Flags = {
        0x4c,  0xc, 0x4c,  0xa, 0x4a,  0xc,  0xc, 0x4c,  0xa, 0x4a,  0xc, 0x4c, 0x4c,  0xc, 0x4c,  0xa,
        0x4a,  0xc,  0xc, 0x4c,  0xa, 0x4a,  0xc, 0x4c, 0x4c,  0xc, 0x4c,  0xa, 0x4a,  0xc,  0xc, 0x4c,
         0xa, 0x4a,  0xc, 0x4c, 0x4c,  0xc,  0xc,  0xa, 0x4a,  0xc,  0xc, 0x4c,  0xa, 0x4a,  0xc, 0x4c,
        0x4c, 0x4c, 0x4c,  0xa, 0x4a,  0xc,  0xc, 0x4c,  0xa, 0x4a,  0xc, 0x4c, 0x4c,  0xc, 0x4c,  0xa,
        0x4a,  0xc,  0xc, 0x4c,  0xa, 0x4a,  0xc, 0x4c, 0x4c,  0xc, 0x4c,  0xa, 0x4a,  0xc,  0xc, 0x4c,
         0xa, 0x4a,  0xc, 0x4c, 0x4c,  0xc, 0x4c,  0xa, 0x4a,  0xc,  0xc, 0x4c,  0xa, 0x4a,  0xc, 0x4c,
         0xa, 0x4a,  0xa, 0x4a,  0xc, 0x4c,  0xc, 0x4c,  0xc,  0xc, 0x4c, 0x4c,  0xa, 0x4a,  0xa, 0x4a,
         0xc, 0x4c,  0xc, 0x4c,  0xc,  0xc, 0x4c, 0x4c,  0xa, 0x4a,  0xa, 0x4a,  0xc, 0x4c,  0xc, 0x4c,
         0xc,  0xc, 0x4c, 0x4c,  0xa, 0x4a,  0xa, 0x4a,  0xc,  0xc,  0xc, 0x4c,  0xc,  0xc, 0x4c, 0x4c,
         0xa, 0x4a,  0xa, 0x4a, 0x4c, 0x4c,  0xc, 0x4c,  0xc,  0xc, 0x4c, 0x4c,  0xa, 0x4a,  0xa, 0x4a,
         0xc, 0x4c,  0xc, 0x4c,  0xc,  0xc, 0x4c, 0x4c,  0xa, 0x4a,  0xa, 0x4a,  0xc, 0x4c,  0xc, 0x4c,
         0xc,  0xc, 0x4c, 0x4c,  0xc,  0xa,  0xa,  0xa,  0xa,  0xc, 0x4c,  0xc,  0xc,  0xc,  0xc,  0xc,
         0xc, 0x4c,  0xa, 0x4a,  0xc,  0xc, 0x4c, 0x4c,  0xa, 0x4a,  0xc, 0x4c,
    };
    private static readonly byte[] kGanon_Draw_Char2 = { 0x40, 0x42, 0, 0, 0x42, 0x40, 0x82, 0x80, 0xa0, 0xa0, 0x80, 0x82 };
    private static readonly byte[] kGanon_Draw_Flags2 = { 0, 0, 0, 0x40, 0x40, 0x40, 0x40, 0x40, 0, 0x40, 0, 0 };
    private static readonly byte[] kGanon_SprOffs = { 1, 1, 1, 1, 1, 1, 15, 1, 4, 4, 4, 4, 4, 4, 4, 15, 15 };

    private static readonly Sprite.DrawMultipleData[] kTrident_Dmd = {
        new( 10, -10, 0x0864, 0), new(  5, -15, 0x0864, 0), new(  0, -20, 0x0864, 0), new( -5, -25, 0x0864, 0), new(-18, -38, 0x0844, 2),
        new(  1,  -4, 0x0865, 0), new(  1, -11, 0x0865, 0), new(  1, -18, 0x0865, 0), new(  1, -25, 0x0865, 0), new( -3, -40, 0x0862, 2),
        new( -8,  -9, 0x4864, 0), new( -3, -14, 0x4864, 0), new(  3, -20, 0x4864, 0), new(  9, -26, 0x4864, 0), new( 12, -37, 0x4844, 2),
        new(-10, -20, 0x4874, 0), new( -3, -20, 0x4874, 0), new(  4, -20, 0x4874, 0), new( 11, -20, 0x4874, 0), new( 18, -23, 0x4860, 2),
        new(-10, -30, 0xc864, 0), new( -4, -24, 0xc864, 0), new(  2, -18, 0xc864, 0), new(  8, -12, 0xc864, 0), new( 12,  -8, 0xc844, 2),
        new(  1, -32, 0x8865, 0), new(  1, -25, 0x8865, 0), new(  1, -18, 0x8865, 0), new(  1, -11, 0x8865, 0), new( -3,  -5, 0x8862, 2),
        new( 13, -30, 0x8864, 0), new(  8, -25, 0x8864, 0), new(  2, -19, 0x8864, 0), new( -4, -13, 0x8864, 0), new(-16,  -9, 0x8844, 2),
        new( 14, -20, 0x0874, 0), new(  7, -20, 0x0874, 0), new(  0, -20, 0x0874, 0), new( -7, -20, 0x0874, 0), new(-21, -23, 0x0860, 2),
        new( 13, -30, 0x8864, 0), new(  8, -25, 0x8864, 0), new(  2, -19, 0x8864, 0), new( -4, -13, 0x8864, 0), new(-16,  -9, 0x8844, 2),
        new(-10, -30, 0xc864, 0), new( -4, -24, 0xc864, 0), new( -4, -24, 0xc864, 0), new( -4, -24, 0xc864, 0), new( -4, -24, 0xc864, 0),
    };

    private static readonly sbyte[] kTrident_Draw_X = { 24, -16, 0, 16, -8 };
    private static readonly sbyte[] kTrident_Draw_Y = { 4, 4, 16, 21, 19 };

    private static readonly Sprite.DrawMultipleData[] kGanon_HoldDmd = {
        new(16, -3, 0x4c0a, 2),
        new(16,  5, 0x4c1a, 2),
    };

    private static readonly Sprite.DrawMultipleData[] kLargeShadow_Dmd = {
        new(-6, 19, 0x086c, 2), new( 0, 19, 0x086c, 2), new( 6, 19, 0x086c, 2),
        new(-5, 19, 0x086c, 2), new( 0, 19, 0x086c, 2), new( 5, 19, 0x086c, 2),
        new(-4, 19, 0x086c, 2), new( 0, 19, 0x086c, 2), new( 4, 19, 0x086c, 2),
        new(-3, 19, 0x086c, 2), new( 0, 19, 0x086c, 2), new( 3, 19, 0x086c, 2),
        new(-2, 19, 0x086c, 2), new( 0, 19, 0x086c, 2), new( 2, 19, 0x086c, 2),
    };

    public static void Trident_Draw(int k)
    {
        int g = sprite_G[k];
        if (g == 0) return;
        int j = sprite_G[k] == 9 ? 3 :
                sprite_G[k] >= 9 ? 4 : sprite_D[k];
        cur_sprite_x = (ushort)(cur_sprite_x + kTrident_Draw_X[j]);
        cur_sprite_y = (ushort)(cur_sprite_y + kTrident_Draw_Y[j]);
        byte bak = sprite_obj_prio[k];
        sprite_obj_prio[k] &= unchecked((byte)~0xf);
        Sprite.Sprite_DrawMultiple(k, kTrident_Dmd, (g - 1) * 5, 5);
        sprite_obj_prio[k] = bak;
        Sprite.Sprite_Get16BitCoords(k);
    }

    public static void Ganon_Draw(int k)  // 9d9adf
    {
        PrepOamCoordsRet info = default;
        if (sign8((sbyte)sprite_graphics[k]) ||
            sprite_ai_state[k] != 19 && sprite_delay_aux4[k] == 0 && byte_7E04C5 == 0)
        {
            Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info);
            return;
        }
        Trident_Draw(k);
        if (Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr() + 5 * 4;
        int g = sprite_graphics[k];
        for (int i = 0; i < 12; i++, oam += 4)
        {
            int j = g * 12 + i;
            Oam.SetOamPlain(oam, (byte)(info.x + kGanon_Draw_X[j]), (byte)(info.y + kGanon_Draw_Y[j]), kGanon_Draw_Char[j],
                            (byte)(info.flags | (kGanon_Draw_Flags[j] & ((info.flags & 0xf) >= 5 ? 0xf0 : 0xff))), 2);
        }
        if (kGanon_SprOffs[g] != 15)
        {
            oam = oam - 12 * 4 + kGanon_SprOffs[g] * 4;
            int j = sprite_head_dir[k] * 2 + (sprite_D[k] != 0 ? 6 : 0);
            g_ram[oam + 0 * 4 + 2] = kGanon_Draw_Char2[j];
            g_ram[oam + 0 * 4 + 3] = (byte)((g_ram[oam + 0 * 4 + 3] & 0x3f) | kGanon_Draw_Flags2[j]);

            g_ram[oam + 1 * 4 + 2] = kGanon_Draw_Char2[j + 1];
            g_ram[oam + 1 * 4 + 3] = (byte)((g_ram[oam + 1 * 4 + 3] & 0x3f) | kGanon_Draw_Flags2[j + 1]);

        }
        if (submodule_index != 0)
            Sprite.Sprite_CorrectOamEntries(k, 9, 0xff);

        if (sprite_G[k] == 9)
        {
            oam_cur_ptr = 0x828;
            oam_ext_cur_ptr = 0xa2a;
            Sprite.Sprite_DrawMultiple(k, kGanon_HoldDmd, 0, 2);
        }

        ushort z = (ushort)(sprite_z[k] - 1);
        int frame = (z >> 11) > 4 ? 4 : (z >> 11);
        cur_sprite_y += z;
        oam_cur_ptr = 0x9f4;
        oam_ext_cur_ptr = 0xa9d;
        byte bak = sprite_oam_flags[k];
        sprite_oam_flags[k] = 0;
        sprite_obj_prio[k] = 48;
        Sprite.Sprite_DrawMultiple(k, kLargeShadow_Dmd, frame * 3, 3);
        sprite_oam_flags[k] = bak;
        Sprite.Sprite_Get16BitCoords(k);
    }

    // -----------------------------------------------------------------------
    // Ganon helper functions (ported from C reference)
    // -----------------------------------------------------------------------
    private static readonly byte[] kGanon_G_Func2 = { 8, 7, 6, 5, 4, 3, 2, 1, 8, 7, 6, 5, 4, 3, 2, 1 };

    public static void Ganon_EnableInvincibility(int k)
    {
        if ((sprite_hit_timer[k] & 127) == 26)
        {
            sprite_hit_timer[k] = 0;
            sprite_ai_state[k] = 19;
            sprite_delay_main[k] = 127;
            sprite_type[k] = 215;
        }
    }

    public static void Ganon_SelectWarpLocation(int k, int a)
    {
        ReadOnlySpan<byte> kGanon_NextSubtype = [
            4, 5, 6, 7, 4, 5, 6, 7, 4, 5, 6, 7, 4, 5, 6, 7,
            0, 1, 2, 3, 0, 1, 2, 3, 0, 1, 2, 3, 0, 1, 2, 3,
        ];
        ReadOnlySpan<byte> kGanon_NextY = [0x40, 0x30, 0x30, 0x40, 0xb0, 0xc0, 0xc0, 0xb0];
        ReadOnlySpan<byte> kGanon_NextX = [0x30, 0x50, 0xa0, 0xc0, 0x40, 0x60, 0x90, 0xb0];

        int j = kGanon_NextSubtype[FightDraws.Draw(FightDraws.Ganon) & 3 | sprite_subtype[k] << 2];
        sprite_subtype[k] = (byte)j;
        Set_swamola_target_x_lo(0, kGanon_NextX[j]);
        Set_swamola_target_y_lo(0, kGanon_NextY[j]);
        sprite_ai_state[k] = (byte)a;
        sprite_x_vel[k] = sprite_y_vel[k] = 0;
        sprite_delay_main[k] = 48;
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x28);
    }

    public static void Ganon_Phase1_AnimateTridentSpin(int k)
    {
        ReadOnlySpan<byte> kGanon_GfxFunc2 = [0, 0, 1, 1, 0, 0, 1, 1, 8, 8, 9, 9, 8, 8, 9, 9];
        int j = (sprite_delay_main[k] >> 2 & 7) + (sprite_D[k] != 0 ? 8 : 0);
        sprite_G[k] = kGanon_G_Func2[j];
        sprite_graphics[k] = kGanon_GfxFunc2[j];
        SwishEvery16Frames(k);
    }

    public static void Ganon_HandleAnimation_Idle(int k)
    {
        ReadOnlySpan<byte> kGanon_G = [9, 10];
        ReadOnlySpan<byte> kGanon_Gfx = [2, 10];
        sprite_G[k] = kGanon_G[sprite_D[k]];
        sprite_graphics[k] = kGanon_Gfx[sprite_D[k]];
    }

    public static void Ganon_ShakeHead(int k)
    {
        ReadOnlySpan<byte> kGanon_HeadDir = [
            0, 0, 0, 1, 2, 2, 2, 1, 0, 0, 0, 1, 1, 1, 1, 1,
            0, 16,
        ];
        sprite_head_dir[k] = kGanon_HeadDir[sprite_delay_main[k] >> 3];
    }

    public static void SwishEvery16Frames(int k)
    {
        if ((frame_counter & 15) == 0)
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x6);
    }

    public static bool Ganon_AttemptTridentCatch(ushort x, ushort y)
    {
        return (ushort)(cur_sprite_x - x + 4) < 8 && (ushort)(cur_sprite_y - y + 4) < 8;
    }

    private static byte GanonMult(ushort a, byte b)
    {
        if (a >= 256) return b;
        int p = a * b;
        return (byte)((p >> 8) + (p >> 7 & 1));
    }

    private static sbyte GanonSin(ushort a, byte b)
    {
        byte t = GanonMult(kSinusLookupTable[a & 0xff], b);
        return (a & 0x100) != 0 ? (sbyte)(-(sbyte)t) : (sbyte)t;
    }

    public static void Ganon_HandleFireBatCircle(int k)
    {
        ReadOnlySpan<sbyte> kGanonMath_X = [0, 16, 24, 28, 32, 28, 24, 16, 0, -16, -24, -28, -32, -28, -24, -16];
        ReadOnlySpan<sbyte> kGanonMath_Y = [32, 28, 24, 16, 0, -16, -24, -28, -32, -28, -24, -16, 0, 16, 24, 28];

        // WORD(overlord_x_lo[0]): overlord_x_lo[0] and overlord_x_lo[1]
        ushort wOverlord0 = (ushort)(overlord_x_lo[1] << 8 | overlord_x_lo[0]);
        wOverlord0 -= 4;
        overlord_x_lo[0] = (byte)wOverlord0;
        overlord_x_lo[1] = (byte)(wOverlord0 >> 8);

        for (int i = 0; i != 8; i++)
        {
            int t = (wOverlord0 + i * 64) & 0x1ff;
            if (sprite_ai_state[i + 1] != 2)
            {
                int j = (t >> 5) - 4 & 0xf;
                sprite_x_vel[i + 1] = (byte)((sbyte)kGanonMath_X[j] >> 2);
                sprite_y_vel[i + 1] = (byte)((sbyte)kGanonMath_Y[j] >> 2);
            }
            int xx = Sprite.Sprite_GetX(0) + GanonSin((ushort)t, overlord_x_lo[2]);
            overlord_x_hi[i + 1] = (byte)xx;
            overlord_y_hi[i + 1] = (byte)(xx >> 8);

            int yy = Sprite.Sprite_GetY(0) + GanonSin((ushort)(t + 0x80), overlord_x_lo[2]);
            overlord_gen2[i + 1] = (byte)yy;
            overlord_floor[i + 1] = (byte)(yy >> 8);
        }
        tmp_counter = 8;
    }

    public static void Ganon_SpawnSpiralBat(int k)
    {
        int j = Sprite.Sprite_SpawnDynamicallyEx(k, 0xc9, out SpriteSpawnInfo info, 8);
        if (j < 0) return;
        Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
        sprite_anim_clock[j] = 4;
        sprite_oam_flags[j] = 3;
        sprite_flags3[j] = 0x40;
        sprite_flags2[j] = 1;
        sprite_defl_bits[j] = 0x80;
        sprite_y_hi[j] = 128;
        sprite_delay_main[j] = 48;
        sprite_bump_damage[j] = 7;
        sprite_ignore_projectile[j] = 7;
    }

    public static void Ganon_SpawnFallingTilesOverlord(int k)
    {
        ReadOnlySpan<byte> kGanon_Ov_Type = [12, 13, 14, 15];
        ReadOnlySpan<byte> kGanon_Ov_X = [0x18, 0xd8, 0xd8, 0x18];
        ReadOnlySpan<byte> kGanon_Ov_Y = [0x28, 0x28, 0xd8, 0xd8];

        int j;
        for (j = 7; j >= 0 && overlord_type[j] != 0; j--) ;

        int t = sprite_anim_clock[k];
        if (t >= 4) return;
        sprite_anim_clock[k] = (byte)(t + 1);

        overlord_type[j] = kGanon_Ov_Type[t];
        overlord_x_lo[j] = kGanon_Ov_X[t];
        overlord_x_hi[j] = DungBigRoom.ScreenX(k);   // (Link's screen; port: a mod's big room: in the boss's part)
        overlord_y_lo[j] = kGanon_Ov_Y[t];
        overlord_y_hi[j] = DungBigRoom.ScreenY(k);
        DungBigRoom.OverlordSpawned(j);
        overlord_gen1[j] = 0;
        overlord_gen2[j] = 0;
    }

    public static void Ganon_Func1(int k, int t)
    {
        tmp_counter = (byte)t;
        int j = Sprite.Sprite_SpawnDynamicallyEx(k, 0xC9, out SpriteSpawnInfo info, 8);
        if (j < 0) return;
        Misc.SpriteSfx_QueueSfx2WithPan(k, 0x2a);
        Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
        sprite_ignore_projectile[j] = sprite_anim_clock[j] = (byte)t;
        sprite_oam_flags[j] = 3;
        sprite_flags3[j] = 0x40;
        sprite_flags2[j] = 0x21;
        sprite_defl_bits[j] = 0x40;
        ReadOnlySpan<sbyte> kGanon_Gfx16_Y = [0, -16];
        Sprite.Sprite_SetY(j, info.r2_y + kGanon_Gfx16_Y[sprite_D[k]]);
        Sprite.Sprite_ApplySpeedTowardsLink(j, 32);
        sprite_delay_main[j] = 16;
        sprite_A[j] = sprite_x_lo[0];
        sprite_B[j] = sprite_x_hi[0];
        sprite_C[j] = sprite_y_lo[0];
        sprite_E[j] = sprite_y_hi[0];
        sprite_bump_damage[j] = 7;
        sprite_ignore_projectile[j] = 7;
    }

    public static void Ganon_ExtinguishTorch_adjust_translucency()
    {
        LoadGfx.Palette_AssertTranslucencySwap();
        byte_7E0333 = 0xc0;
        Dungeon.Dungeon_ExtinguishTorch();
    }

    // -----------------------------------------------------------------------
    // Sprite_CE_Blind (line 15469)
    // -----------------------------------------------------------------------
    public static void Sprite_CE_Blind(int k)
    {
        if (sign8((sbyte)sprite_A[k]))
            Sprite_BlindLaser(k);
        else if (sprite_A[k] == 2)
            Sprite_Blind_Head(k);
        else
            Sprite_Blind_Blind_Blind(k);
    }

    // -----------------------------------------------------------------------
    // Sprite_BlindLaser (line 15478)
    // -----------------------------------------------------------------------
    private static readonly byte[] kBlindLaser_Gfx = { 7, 7, 8, 9, 10, 9, 8, 7, 7, 7, 8, 9, 10, 9, 8, 7 };
    private static readonly byte[] kBlindLaser_OamFlags = { 0, 0, 0, 0, 0, 0x40, 0x40, 0x40, 0x40, 0x40, 0xc0, 0xc0, 0x80, 0x80, 0x80, 0x80 };

    public static void Sprite_BlindLaser(int k)
    {
        int j = sprite_head_dir[k];
        sprite_graphics[k] = kBlindLaser_Gfx[j];
        sprite_oam_flags[k] = (byte)(kBlindLaser_OamFlags[j] | 3);
        PrepOamCoordsRet info = default;
        Sprite.Sprite_PrepOamCoord(k, ref info);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (sprite_delay_main[k] != 0)
        {
            if (sprite_delay_main[k] == 1)
                sprite_state[k] = 0;
            return;
        }
        Sprite.Sprite_CheckDamageToLink_same_layer(k);
        Sprite.Sprite_SetX(k, Sprite.Sprite_GetX(k) + (sbyte)sprite_x_vel[k]);
        Sprite.Sprite_SetY(k, Sprite.Sprite_GetY(k) + (sbyte)sprite_y_vel[k]);
        if (Sprite.Sprite_CheckTileCollision(k) != 0)
            sprite_delay_main[k] = 12;
        BlindLaser_SpawnTrailGarnish(k);
    }

    public static void BlindLaser_SpawnTrailGarnish(int j)
    {
        int k = Sprite.GarnishAllocOverwriteOld();
        garnish_type[k] = 15;
        garnish_active = 15;
        garnish_oam_flags[k] = sprite_graphics[j];
        garnish_sprite[k] = (byte)j;
        garnish_x_lo[k] = sprite_x_lo[j];
        garnish_x_hi[k] = sprite_x_hi[j];
        ushort y = (ushort)(Sprite.Sprite_GetY(j) + 16);
        garnish_y_lo[k] = (byte)y;
        garnish_y_hi[k] = (byte)(y >> 8);
        garnish_countdown[k] = 10;
    }

    // -----------------------------------------------------------------------
    // Sprite_Blind_Head (line 15401)
    // -----------------------------------------------------------------------
    private static readonly byte[] kBlindHead_XposLimit = { 0x98, 0x58 };
    private static readonly byte[] kBlindHead_YposLimit = { 0xb0, 0x50 };
    private static readonly sbyte[] kBlindHead_YvelLimit = { 24, -24 };
    private static readonly sbyte[] kBlindHead_XvelLimit = { 32, -32 };
    private static readonly byte[] kBlindHead_Draw_Char = { 0x86, 0x86, 0x84, 0x82, 0x80, 0x82, 0x84, 0x86, 0x86, 0x86, 0x88, 0x8a, 0x8c, 0x8a, 0x88, 0x86 };
    private static readonly byte[] kBlindHead_Draw_Flags = { 0, 0, 0, 0, 0, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0, 0, 0, 0 };

    public static void Sprite_Blind_Head(int k)
    {
        sprite_obj_prio[k] |= 48;
        Sprite.SpriteDraw_SingleLarge(k);
        int oam = Oam.GetOamCurPtr();
        int j2 = sprite_head_dir[k];
        g_ram[oam + 2] = kBlindHead_Draw_Char[j2];
        g_ram[oam + 3] = (byte)(g_ram[oam + 3] & 0x3f | kBlindHead_Draw_Flags[j2]);

        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (sprite_F[k] == 14) sprite_F[k] = 8;
        if (Sprite.Sprite_ReturnIfRecoiling(k)) return;
        if (sign8((sbyte)(--sprite_subtype[k])))
        {
            sprite_subtype[k] = 2;
            sprite_head_dir[k] = (byte)((sprite_head_dir[k] + 1) & 15);
        }
        if (sprite_delay_main[k] != 0) return;
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        sprite_subtype2[k]++;
        int j = Blind_SpitFireball(k, 0x1f);
        if (j >= 0 && sign8((sbyte)(--sprite_z_subpos[k])))
        {
            sprite_z_subpos[k] = 4;
            ProjectSpeedRet pt = Sprite.Sprite_ProjectSpeedTowardsLink(k, 32);
            sprite_x_vel[j] = pt.x;
            sprite_y_vel[j] = pt.y;
        }
        j = sprite_G[k] & 1;
        if (sprite_x_vel[k] != (byte)kBlindHead_XvelLimit[j])
            sprite_x_vel[k] = (byte)(sprite_x_vel[k] + (j != 0 ? -1 : 1));
        if ((sprite_x_lo[k] & ~1) == kBlindHead_XposLimit[j])
            sprite_G[k]++;
        j = sprite_anim_clock[k] & 1;
        if (sprite_y_vel[k] != (byte)kBlindHead_YvelLimit[j])
            sprite_y_vel[k] = (byte)(sprite_y_vel[k] + (j != 0 ? -1 : 1));
        if ((sprite_y_lo[k] & ~1) == kBlindHead_YposLimit[j])
            sprite_anim_clock[k]++;
        if (sprite_F[k] == 0)
            Sprite.Sprite_MoveXY(k);
    }

    public static void Blind_SpawnHead(int k)
    {
        int j = Sprite.Sprite_SpawnDynamically(k, 0xce, out SpriteSpawnInfo info);
        if (j >= 0)
        {
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_flags3[j] = 0x5b;
            sprite_oam_flags[j] = (byte)(0x5b & 15);
            sprite_defl_bits[j] = 4;
            sprite_A[j] = 2;
            sprite_flags2[j] = 1;
            sprite_flags4[j] = 0;
            sprite_flags[j] = 0;
            sprite_z[j] = 23;
            sprite_y_lo[j] = (byte)(23 + info.r2_y);
            sprite_G[j] = (byte)((info.r0_x >> 7) & 1);
            sprite_anim_clock[j] = (byte)((info.r2_y >> 7) & 1);
            sprite_delay_main[j] = 48;
        }
    }

    // -----------------------------------------------------------------------
    // Blind fireball helpers
    // -----------------------------------------------------------------------
    private static readonly sbyte[] kBlindHead_SpawnFireball_Xvel = { -32, -28, -24, -16, 0, 16, 24, 28, 32, 28, 24, 16, 0, -16, -24, -28 };
    private static readonly sbyte[] kBlindHead_SpawnFireball_Yvel = { 0, 16, 24, 28, 32, 28, 24, 16, 0, -16, -24, -28, -32, -28, -24, -16 };

    public static int Blind_SpitFireball(int k, byte a)
    {
        if ((sprite_subtype2[k] & a) != 0) return -1;
        int j = Sprite.Sprite_SpawnFireball(k);
        if (j >= 0)
        {
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x19);
            int i = sprite_head_dir[k];
            sprite_x_vel[j] = (byte)kBlindHead_SpawnFireball_Xvel[i];
            sprite_y_vel[j] = (byte)kBlindHead_SpawnFireball_Yvel[i];
            sprite_defl_bits[j] |= 8;
            sprite_bump_damage[j] = 4;
        }
        return j;
    }

    public static int SpawnBossPoof(int k)
    {
        int j = Sprite.Sprite_SpawnDynamically(k, 0xce, out SpriteSpawnInfo info);
        Sprite.Sprite_SetX(j, info.r0_x + 16);
        Sprite.Sprite_SetY(j, info.r2_y + 40);
        sprite_graphics[j] = 0xf;
        sprite_A[j] = 1;
        sprite_delay_main[j] = 47;
        sprite_flags2[j] = 9;
        sprite_ignore_projectile[j] = 9;
        sound_effect_1 = 12;
        return j;
    }

    // -----------------------------------------------------------------------
    // Blind helper functions
    // -----------------------------------------------------------------------
    private static readonly byte[] kBlind_HeadDir = { 0, 1, 2, 3, 4, 3, 2, 1, 0, 15, 14, 13, 12, 13, 14, 15, 0 };
    private static readonly byte[] kBlind_Animate_Tab = { 0, 1, 1, 2, 2, 3, 3, 4 };
    private static readonly byte[] kBlind_Gfx_Animate = { 7, 8, 9, 8, 0, 1, 2, 1 };
    private static readonly sbyte[] kBlind_Laser_Xvel = { -8, -8, -8, -4, 0, 4, 8, 8, 8, 8, 8, 4, 0, -4, -8, -8 };
    private static readonly sbyte[] kBlind_Laser_Yvel = { 0, 0, 4, 8, 8, 8, 4, 0, 0, 0, -4, -8, -8, -8, -4, 0 };

    public static void Blind_CheckBumpDamage(int k)
    {
        if ((sprite_delay_aux4[k] | sprite_F[k]) == 0)
            Sprite.Sprite_CheckDamageToAndFromLink(k);
        if ((ushort)(SpriteAim.LinkX - cur_sprite_x + 14) < 28 &&
            (ushort)(SpriteAim.LinkY - cur_sprite_y) < 28 &&
            (countdown_for_blink | link_disable_sprite_damage) == 0)
        {
            link_auxiliary_state = 1;
            link_give_damage = 8;
            link_incapacitated_timer = 16;
            link_actual_vel_x ^= 255;
            link_actual_vel_y ^= 255;
        }
    }

    public static void Blind_Animate(int k)
    {
        if (sprite_wallcoll[k] == 0)
        {
            int t1 = kBlind_Animate_Tab[(byte)link_x_coord >> 5];
            t1 = (sprite_D[k] == 3) ? -t1 : t1;
            int t0 = (sprite_D[k] - 2) * 8;
            int idx = (byte_7E0B69 >> 3 & 7) + (byte_7E0B69 >> 2 & 1) + t0;
            sprite_head_dir[k] = (byte)((kBlind_HeadDir[idx] + t1) & 15);
        }
        Blind_AnimateRobes(k);
    }

    public static void Blind_AnimateRobes(int k)
    {
        sprite_graphics[k] = kBlind_Gfx_Animate[(sprite_subtype2[k] >> 3 & 3) + ((sprite_D[k] - 2) << 2)];
    }

    public static void Blind_SpawnLaser(int k)
    {
        int j = Sprite.Sprite_SpawnDynamically(k, 0xce, out SpriteSpawnInfo info);
        if (j >= 0)
        {
            sound_effect_2 = (byte)(Misc.Sprite_CalculateSfxPan(k) | 0x26);
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_x_lo[j] = (byte)(info.r0_x + 4);
            int i = sprite_head_dir[k];
            sprite_head_dir[j] = (byte)i;
            sprite_x_vel[j] = (byte)kBlind_Laser_Xvel[i];
            sprite_y_vel[j] = (byte)kBlind_Laser_Yvel[i];
            sprite_A[j] = 128;
            sprite_ignore_projectile[j] = 128;
            sprite_flags2[j] = 0x40;
            sprite_flags4[j] = 0x14;
        }
    }

    public static void Blind_Decelerate_X(int k)  // 9da647
    {
        if (sprite_x_vel[k] != 0)
            sprite_x_vel[k] += (byte)(sign8(sprite_x_vel[k]) ? 2 : -2);
        Blind_AnimateRobes(k);
        if (sprite_wallcoll[k] != 0)
            Blind_FireballFlurry(k, sprite_wallcoll[k]);
    }

    public static void Blind_Decelerate_Y(int k)  // 9da6a4
    {
        if (sprite_y_vel[k] != 0)
            sprite_y_vel[k] += (byte)(sign8(sprite_y_vel[k]) ? 4 : -4);
        Sprite.Sprite_MoveY(k);
        if (sprite_wallcoll[k] != 0)
            Blind_FireballFlurry(k, sprite_wallcoll[k]);
    }

    // -----------------------------------------------------------------------
    // Blind_FireballFlurry
    // -----------------------------------------------------------------------
    public static void Blind_FireballFlurry(int k, byte a)
    {
        sprite_wallcoll[k]--;
        sprite_oam_flags[k] = (byte)((a & 7) * 2 + 1);
        if (sign8((sbyte)(--sprite_E[k])))
        {
            sprite_E[k] = sprite_subtype[k];
            sprite_head_dir[k] = (byte)((sprite_head_dir[k] + 1) & 15);
        }
        if ((sprite_subtype2[k] & 31) == 0 && sprite_subtype[k] != 5)
            sprite_subtype[k]++;
        Blind_AnimateRobes(k);
        Blind_SpitFireball(k, 0xf);
    }

    // -----------------------------------------------------------------------
    // Blind_Draw (line 15816) - Full draw with all DMD tables
    // -----------------------------------------------------------------------
    private static readonly Sprite.DrawMultipleData[] kBlindPoof_Dmd = {
        new(-16, -20, 0x0586, 2), new(-11, -28, 0x0586, 2), new(-23, -26, 0x0586, 2), new( -8, -17, 0x0586, 2), new(-20, -13, 0x0586, 2),
        new(-16, -37, 0x0586, 2), new(-27, -31, 0x0586, 2), new(-10, -28, 0x0586, 2), new( -5, -28, 0x0586, 2), new(-20, -27, 0x0586, 2),
        new(-27, -17, 0x0586, 2), new( -4, -17, 0x0586, 2), new(-16, -13, 0x0586, 2), new(-18, -37, 0x458a, 2), new( -5, -33, 0x458a, 2),
        new(-32, -32, 0x058a, 2), new(-23, -31, 0x458a, 2), new(-15, -24, 0x458a, 2), new(-23, -31, 0x458a, 2), new(-15, -24, 0x458a, 2),
        new(-29, -22, 0x058a, 2), new( -5, -22, 0x058a, 2), new(-16, -14, 0x058a, 2), new(-12, -32, 0x458a, 2), new(-26, -29, 0x458a, 2),
        new( -6, -22, 0x458a, 2), new(-19, -20, 0x058a, 2), new(-26, -29, 0x458a, 2), new( -6, -22, 0x458a, 2), new(-19, -20, 0x058a, 2),
        new(-17, -27, 0x059b, 0), new(-10, -26, 0x059b, 0), new(  0, -22, 0x459b, 0), new(-19, -16, 0x459b, 0), new( -6, -12, 0x059b, 0),
        new(  0,  13, 0x0b20, 2), new(  0,  23, 0x0b22, 2),
    };
    private static readonly byte[] kBlindPoof_Offs = { 0, 1, 5, 13, 23, 30, 35, 37 };

    private static readonly Sprite.DrawMultipleData[] kBlind_Dmd = {
        new( -8,  7, 0x0c8e, 2), new(  8,  7, 0x4c8e, 2), new( -8, 23, 0x0ca0, 2), new(  8, 23, 0x4ca4, 2), new(  0,  0, 0x0a8c, 2), new(-19,  3, 0x0aa6, 2), new( 19,  3, 0x4aa6, 2),
        new( -8,  7, 0x0c8e, 2), new(  8,  7, 0x4c8e, 2), new( -8, 23, 0x0ca2, 2), new(  8, 23, 0x4ca0, 2), new(  0,  0, 0x0a8c, 2), new(-19,  3, 0x0aa8, 2), new( 19,  3, 0x4aa8, 2),
        new( -8,  7, 0x0c8e, 2), new(  8,  7, 0x4c8e, 2), new( -8, 23, 0x0ca4, 2), new(  8, 23, 0x4ca2, 2), new(  0,  0, 0x0a8c, 2), new(-19,  3, 0x0aaa, 2), new( 19,  3, 0x4aaa, 2),
        new(-15,  5, 0x0aa6, 2), new( -6,  7, 0x0c8e, 2), new(  6,  7, 0x4c8e, 2), new( -6, 23, 0x0ca4, 2), new(  6, 23, 0x4ca0, 2), new(  0,  0, 0x0a8a, 2), new( 16, -1, 0x4aa6, 2),
        new(-11,  9, 0x0aa6, 2), new( -4,  7, 0x0c8e, 2), new(  5,  7, 0x4c8e, 2), new( -4, 23, 0x0ca4, 2), new(  5, 23, 0x4ca0, 2), new(  0,  0, 0x0a88, 2), new( 10, -2, 0x4aa6, 2),
        new(  0,  0, 0x0a84, 2), new( 13,  8, 0x4aa6, 2), new(-10, -2, 0x0aa6, 2), new( -5,  7, 0x0c8e, 2), new(  5,  7, 0x4c8e, 2), new( -5, 23, 0x0ca0, 2), new(  5, 23, 0x4ca4, 2),
        new(  0,  0, 0x0a82, 2), new( 18,  4, 0x4aa6, 2), new(-15, -1, 0x0aa6, 2), new( -6,  7, 0x0c8e, 2), new(  6,  7, 0x4c8e, 2), new( -6, 23, 0x0ca0, 2), new(  6, 23, 0x4ca4, 2),
        new(  0,  0, 0x0a80, 2), new(-19,  3, 0x0aa6, 2), new( 19,  3, 0x4aa6, 2), new( -8,  7, 0x0c8e, 2), new(  8,  7, 0x4c8e, 2), new( -8, 23, 0x0ca0, 2), new(  8, 23, 0x4ca4, 2),
        new(  0,  0, 0x0a80, 2), new(-19,  3, 0x0aa8, 2), new( 19,  3, 0x4aa8, 2), new( -8,  7, 0x0c8e, 2), new(  8,  7, 0x4c8e, 2), new( -8, 23, 0x0ca2, 2), new(  8, 23, 0x4ca0, 2),
        new(  0,  0, 0x0a80, 2), new(-19,  3, 0x0aaa, 2), new( 19,  3, 0x4aaa, 2), new( -8,  7, 0x0c8e, 2), new(  8,  7, 0x4c8e, 2), new( -8, 23, 0x0ca0, 2), new(  8, 23, 0x4ca4, 2),
        new( -8,  9, 0x0c8e, 2), new(  8,  9, 0x4c8e, 2), new( -8, 23, 0x0cae, 2), new(  8, 23, 0x4cae, 2), new(  8, 23, 0x4cae, 2), new(  8, 23, 0x4cae, 2), new(  0,  2, 0x0a8c, 2),
        new( -8, 16, 0x0c8e, 2), new(  8, 16, 0x4c8e, 2), new( -8, 23, 0x0cae, 2), new(  8, 23, 0x4cae, 2), new(  8, 23, 0x4cae, 2), new(  8, 23, 0x4cae, 2), new(  0,  9, 0x0a8c, 2),
        new( -8, 23, 0x0cae, 2), new(  8, 23, 0x4cae, 2), new(  8, 23, 0x4cae, 2), new(  8, 23, 0x4cae, 2), new(  8, 23, 0x4cae, 2), new(  8, 23, 0x4cae, 2), new(  0, 16, 0x0a8c, 2),
        new( -8, 23, 0x0cac, 2), new(  8, 23, 0x4cac, 2), new(  8, 23, 0x4cac, 2), new(  8, 23, 0x4cac, 2), new(  8, 23, 0x4cac, 2), new(  8, 23, 0x4cac, 2), new(  0, 20, 0x0a8c, 2),
        new( -8, 23, 0x0cac, 2), new(  8, 23, 0x4cac, 2), new(  8, 23, 0x4cac, 2), new(  8, 23, 0x4cac, 2), new(  8, 23, 0x4cac, 2), new(  8, 23, 0x4cac, 2), new(  0, 23, 0x0a8c, 2),
    };
    private static readonly byte[] kBlind_OamIdx = { 4, 4, 4, 5, 5, 0, 0, 0, 0, 0 };

    public static void Blind_Draw(int k)
    {
        if (sprite_graphics[k] >= 15)
        {
            int j = sprite_graphics[k] - 15;
            Sprite.Sprite_DrawMultiple(k, kBlindPoof_Dmd, kBlindPoof_Offs[j], kBlindPoof_Offs[j + 1] - kBlindPoof_Offs[j]);
            return;
        }
        Sprite.Sprite_DrawMultiple(k, kBlind_Dmd, sprite_graphics[k] * 7, 7);
        int oam = Oam.GetOamCurPtr();
        if (sprite_wallcoll[k] == 0)
        {
            if (sprite_C[k] == 6)
            {
                g_ram[oam + 6 * 4 + 1] = 0xf0;
                return;
            }
            if (sprite_C[k] == 4) return;
        }
        if (sprite_graphics[k] >= 10) return;
        oam += kBlind_OamIdx[sprite_graphics[k]] * 4;
        int hd = sprite_head_dir[k];
        g_ram[oam + 2] = kBlindHead_Draw_Char[hd];
        g_ram[oam + 3] = (byte)(g_ram[oam + 3] & 0x3f | kBlindHead_Draw_Flags[hd]);
    }

    // -----------------------------------------------------------------------
    // Sprite_Blind_Blind_Blind (line 15501) - Main Blind body AI
    // -----------------------------------------------------------------------
    private static readonly byte[] kBlind_Gfx0 = { 20, 19, 18, 17, 16, 15, 15 };

    public static void Sprite_Blind_Blind_Blind(int k)
    {
        int j;
        sprite_obj_prio[k] |= 0x30;
        Blind_Draw(k);
        sprite_oam_flags[k] = 1;
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        byte a = sprite_F[k];
        if (a != 0) sprite_F[k]--;

        if (a == 11)
        {
            sprite_hit_timer[k] = 0;
            sprite_wallcoll[k] = 0;
            if (sprite_delay_aux4[k] == 0)
            {
                sprite_health[k] = 128;
                sprite_delay_aux4[k] = 48;
                sprite_oam_flags[k] &= 1;
                if (++sprite_z_subpos[k] < 3)
                {
                    sprite_wallcoll[k] = 96;
                    sprite_subtype[k] = 1;
                }
                else
                {
                    sprite_z_subpos[k] = 0;
                    if (++sprite_limit_instance == 3)
                    {
                        Sprite.Sprite_KillFriends();
                        sprite_state[k] = 4;
                        sprite_A[k] = 0;
                        sprite_delay_main[k] = 255;
                        sprite_hit_timer[k] = 255;
                        flag_block_link_menu++;
                        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x22);
                        return;
                    }
                    sprite_y_vel[k] = sprite_x_vel[k] = 0;
                    sprite_C[k] = 6;
                    sprite_delay_aux2[k] = 255;
                    sprite_ignore_projectile[k] = 255;
                    Blind_SpawnHead(k);
                }
            }
        }

        if (sprite_A[k] != 0)
        {
            if (sprite_delay_main[k] == 0) sprite_state[k] = 0;
            sprite_graphics[k] = kBlind_Gfx0[sprite_delay_main[k] >> 3];
            return;
        }

        if ((++sprite_subtype2[k] & 1) == 0)
            sprite_delay_main[k]++;

        if (sprite_delay_aux1[k] != 0)
        {
            sprite_ai_state[k] = 0;
            if (sprite_delay_aux1[k] == 8) Blind_SpawnLaser(k);
            Blind_CheckBumpDamage(k);
            return;
        }
        byte_7E0B69++;
        if (sprite_stunned[k] == 0)
        {
            if (sprite_ai_state[k] != 0)
            {
                sprite_delay_aux1[k] = 16;
                sprite_stunned[k] = 128;
                sprite_ai_state[k] = 0;
            }
        }
        else
        {
            sprite_stunned[k]--;
            sprite_ai_state[k] = 0;
        }
        sprite_x_hi[k] = DungBigRoom.ScreenX(k);   // (Link's screen; port: a mod's big room: in the boss's part)
        sprite_y_hi[k] = DungBigRoom.ScreenY(k);
        switch (sprite_C[k])
        {
            case 0: // blinded
                dma_var6 = (ushort)(dma_var6 & 0xFF00);
                dma_var7 = (ushort)((dma_var7 & 0xFF00) | 0xA0);
                if (sprite_delay_aux2[k] == 0)
                {
                    sprite_C[k]++;
                    sprite_delay_aux2[k] = 96;
                }
                else if (sprite_delay_aux2[k] == 80)
                {
                    dialogue_message_index = 0x123;
                    Sprite.Sprite_ShowMessageMinimal();
                }
                else if (sprite_delay_aux2[k] == 24)
                {
                    SpawnBossPoof(k);
                }
                break;
            case 1: // retreat to back wall
                Blind_CheckBumpDamage(k);
                sprite_graphics[k] = 9;
                if (sprite_delay_aux2[k] == 0)
                {
                    sprite_C[k]++;
                    sprite_delay_main[k] = 255;
                    sprite_ignore_projectile[k] = 0;
                }
                else if (sprite_delay_aux2[k] < 64)
                {
                    sprite_y_vel[k] = unchecked((byte)-8);
                    Sprite.Sprite_MoveY(k);
                }
                Blind_Animate(k);
                sprite_head_dir[k] = 4;
                break;
            case 2: // oscillate
            {
                ReadOnlySpan<sbyte> kBlind_Oscillate_YVelTarget = [18, -18];
                ReadOnlySpan<sbyte> kBlind_Oscillate_XVelTarget = [24, -24];
                ReadOnlySpan<byte> kBlind_Oscillate_XPosTarget = [164, 76];
                Blind_CheckBumpDamage(k);
                Blind_Animate(k);
                if (((sprite_subtype2[k] & 127) == 0 && Sprite.Sprite_IsBelowLink(k).a + 2 != sprite_D[k] || sprite_delay_main[k] == 0) && sprite_x_lo[k] < 0x78)
                {
                    sprite_C[k]++;
                    sprite_y_vel[k] &= unchecked((byte)~1);
                    sprite_x_vel[k] &= unchecked((byte)~1);
                    sprite_delay_aux2[k] = 0x30;
                    return;
                }
                j = sprite_B[k] & 1;
                sprite_y_vel[k] = (byte)(sprite_y_vel[k] + (j != 0 ? -1 : 1));
                if (sprite_y_vel[k] == (byte)kBlind_Oscillate_YVelTarget[j])
                    sprite_B[k]++;
                j = sprite_G[k] & 1;
                if (sprite_x_vel[k] != (byte)kBlind_Oscillate_XVelTarget[j])
                    sprite_x_vel[k] = (byte)(sprite_x_vel[k] + (j != 0 ? -1 : 1));
                if ((sprite_x_lo[k] & ~1) == kBlind_Oscillate_XPosTarget[j])
                    sprite_G[k]++;
                Sprite.Sprite_MoveXY(k);
                if (sprite_wallcoll[k] != 0)
                    Blind_FireballFlurry(k, sprite_wallcoll[k]);
                else if ((sprite_subtype2[k] & 7) == 0)
                    Sprite_SpawnProbeAlways(k, (byte)(sprite_head_dir[k] << 2));
                break;
            }
            case 3: // switch walls
            {
                Blind_CheckBumpDamage(k);
                if (sprite_delay_aux2[k] != 0)
                {
                    Blind_Decelerate_X(k);
                    Sprite.Sprite_MoveX(k);
                    Blind_Decelerate_Y(k);
                }
                else
                {
                    ReadOnlySpan<sbyte> kBlind_SwitchWall_YVelTarget = [64, -64];
                    ReadOnlySpan<byte> kBlind_SwitchWall_YPosTarget = [0x90, 0x50];
                    j = sprite_D[k] - 2;
                    if (sprite_y_vel[k] != (byte)kBlind_SwitchWall_YVelTarget[j])
                        sprite_y_vel[k] = (byte)(sprite_y_vel[k] + (j != 0 ? -2 : 2));
                    if ((sprite_y_lo[k] & ~3) == kBlind_SwitchWall_YPosTarget[j])
                    {
                        sprite_C[k]++;
                        sprite_B[k] = (byte)(sprite_D[k] - 1);
                    }
                    Sprite.Sprite_MoveXY(k);
                    Blind_Decelerate_X(k);
                }
                break;
            }
            case 4: // whirl around
            {
                Blind_CheckBumpDamage(k);
                if ((sprite_subtype2[k] & 7) == 0)
                {
                    ReadOnlySpan<byte> kBlind_WhirlAround_Gfx = [0, 9];
                    j = sprite_D[k] - 2;
                    if (sprite_graphics[k] == kBlind_WhirlAround_Gfx[j])
                    {
                        sprite_delay_main[k] = 254;
                        sprite_C[k] = 2;
                        sprite_D[k] ^= 1;
                        sprite_G[k] = (byte)(sprite_x_lo[k] >> 7);
                    }
                    else
                    {
                        sprite_graphics[k] = (byte)(sprite_graphics[k] + (j != 0 ? 1 : -1));
                    }
                }
                Blind_Decelerate_Y(k);
                break;
            }
            case 5: // fireball reprisal
                Blind_FireballFlurry(k, 0x65);
                break;
            case 6: // behind the curtain
            {
                sprite_hit_timer[k] = 0;
                sprite_head_dir[k] = 12;
                if (sprite_delay_aux2[k] == 0)
                {
                    sprite_C[k]++;
                    sprite_delay_aux2[k] = 39;
                    Misc.SpriteSfx_QueueSfx1WithPan(k, 0x13);
                }
                else if (sprite_delay_aux2[k] >= 224)
                {
                    ReadOnlySpan<byte> kBlind_Gfx_BehindCurtain = [14, 13, 12, 10];
                    sprite_graphics[k] = kBlind_Gfx_BehindCurtain[(sprite_delay_aux2[k] - 224) >> 3];
                }
                else
                {
                    sprite_graphics[k] = 14;
                }
                break;
            }
            case 7: // rerobe
            {
                if (sprite_delay_aux2[k] == 0)
                {
                    sprite_C[k] = 2;
                    sprite_delay_main[k] = 128;
                    sprite_D[k] = (byte)((sprite_y_lo[k] >> 7) + 2);
                    sprite_G[k] = (byte)((sprite_x_lo[k] << 2) | (sprite_x_lo[k] >> 7));
                    sprite_x_vel[k] = sprite_y_vel[k] = 0;
                    sprite_ignore_projectile[k] = 0;
                }
                else
                {
                    ReadOnlySpan<byte> kBlind_Gfx_Rerobe = [10, 11, 12, 13, 14];
                    sprite_graphics[k] = kBlind_Gfx_Rerobe[sprite_delay_aux2[k] >> 3];
                }
                break;
            }
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_CF_Swamola (line 15220)
    // -----------------------------------------------------------------------
    private static readonly byte[] kSwamola_Target_Dir = { 1, 2, 3, 4, 5, 6, 7, 8 };
    private static readonly sbyte[] kSwamola_Target_X = { 0, 0, 32, 32, 32, 0, -32, -32, -32 };
    private static readonly sbyte[] kSwamola_Target_Y = { 0, -32, -32, 0, 32, 32, 32, 0, -32 };

    static void Sprite_CB_TrinexxRockHead(int k) {
        if (overlord_x_hi[0] != 0) { Sprite_Trinexx_FinalPhase(k); return; }
        TM_copy = 0x17;
        TS_copy = 0;
        SpriteDraw_TrinexxRockHeadAndBody(k);
        if (Sprite_ReturnIfInactive(k)) return;
        if (sign8(sprite_ai_state[k])) {
            flag_block_link_menu = sprite_ai_state[k];
            if (sprite_delay_main[k] == 0) {
                overlord_x_hi[0]++;
                Sprite_InitializedSegmented(k);
                sprite_subtype2[k] = 0;
                sprite_head_dir[k] = 0;
                sprite_flags3[k] &= unchecked((byte)~0x40);
                sprite_defl_bits[k] = 0x80;
                sprite_ai_state[k] = 0;
                sprite_D[k] = 0;
                sprite_A[k] = 0;
                sprite_anim_clock[k] = 16;
                sprite_x_vel[k] = sprite_y_vel[k] = 0;
                sprite_A[k] = 128;
                if (!GameHost.Enemies.ShellTakenOff(k))   // port: in a room a mod changed, whose rest may be above the arena
                    Ram.g_ram[0x311] = 255; // HIBYTE(dung_floor_y_vel)
            } else if (sprite_delay_main[k] >= 0xe0) {
                if ((sprite_delay_main[k] & 3) == 0) {
                    dung_floor_y_vel = unchecked((ushort)(short)-1);
                    dung_hdr_collision_2_mirror = 1;
                }
                sprite_y_vel[k] = unchecked((byte)-8);
                Sprite_MoveY(k);
                Trinexx_CachePosition(k);
                sprite_C[k] = (byte)(sprite_y_lo[k] - 12);
                overlord_x_lo[7] = (byte)(overlord_x_lo[7] + 2);
            } else {
                if ((sprite_delay_main[k] & 3) == 0)
                    Misc.SpriteSfx_QueueSfx2WithPan(k, 0xc);
                if ((sprite_delay_main[k] & 1) == 0) {
                    ReadOnlySpan<sbyte> kX0 = [0, 8, 16, 24, -24, -16, -8, 0];
                    ReadOnlySpan<sbyte> kY0 = [0, 8, 16, 24, -24, -16, -8, 0];
                    cur_sprite_x = (ushort)(Sprite_GetX(k) + kX0[FightDraws.Draw(FightDraws.Trinexx) & 7]);
                    cur_sprite_y = (ushort)(Sprite_GetY(k) + kY0[FightDraws.Draw(FightDraws.Trinexx) & 7] - 8);
                    Sprite_MakeBossDeathExplosion_NoSound(k);
                }
                sprite_head_dir[k] = 255;
            }
            return;
        }
        if ((sprite_state[1] | sprite_state[2]) == 0 && sprite_ai_state[k] < 2) {
            sprite_delay_main[k] = 255;
            sprite_ai_state[k] = 255;
            sound_effect_2 = 0x22;
            return;
        }
        Trinexx_WagTail(k);
        Trinexx_HandleShellCollision(k);
        Sprite_CheckDamageToAndFromLink(k);
        if ((frame_counter & 63) == 0) {
            var pair = Sprite_IsRightOfLink(k);
            sprite_graphics[k] = (byte)((byte)(pair.b + 24) < 48 ? 0 : pair.a != 0 ? 1 : 7);
        }
        if (overlord_x_lo[6] != 0) {
            if ((frame_counter & 1) == 0) overlord_x_lo[6]--;
            return;
        }
        if (sprite_state[1] != 0 && sprite_ai_state[1] == 3) return;
        if (sprite_state[2] != 0 && sprite_ai_state[2] == 3) return;
        switch (sprite_ai_state[k]) {
        case 0:
            if (sprite_delay_main[k] == 0) {
                int j = FightDraws.Draw(FightDraws.Trinexx) & 3;
                if ((sprite_subtype[k] & 0x7f) == j) return;
                if (++sprite_anim_clock[k] == 2) {
                    sprite_anim_clock[k] = 0;
                    sprite_ai_state[k] = 2;
                    sprite_delay_main[k] = 80;
                    return;
                }
                ReadOnlySpan<byte> kTab0 = [0x60, 0x78, 0x78, 0x90];
                ReadOnlySpan<byte> kTab1 = [0x80, 0x70, 0x60, 0x80];
                overlord_x_lo[0] = kTab0[j];
                overlord_x_lo[1] = kTab1[j];
                sprite_subtype[k] = (byte)(j + ((FightDraws.Draw(FightDraws.Trinexx) & 3) == 0 ? 0x80 : 0));
                sprite_ai_state[k] = 1;
            }
            break;
        case 1: {
            if (sprite_subtype[k] == 0xff && (sprite_delay_main[k] == 0 || Sprite_IsBelowLink(k).a == 0)) {
                sprite_subtype[k] = 0;
                sprite_ai_state[k] = 0;
                sprite_delay_main[k] = 48;
            } else {
                ushort x = (ushort)(sprite_x_hi[k] << 8 | overlord_x_lo[0]);
                ushort y = (ushort)(sprite_y_hi[k] << 8 | overlord_x_lo[1]);
                var pt = Sprite_ProjectSpeedTowardsLocation(k, x, y, (byte)(sign8(sprite_subtype[k]) ? 16 : 8));
                sprite_x_vel[k] = pt.x;
                sprite_y_vel[k] = pt.y;
                byte bakx = sprite_x_lo[k];
                byte baky = sprite_y_lo[k];
                Sprite_MoveXY(k);
                dung_floor_y_vel = (ushort)(short)(sbyte)(baky - sprite_y_lo[k]);
                dung_floor_x_vel = (ushort)(short)(sbyte)(bakx - sprite_x_lo[k]);
                dung_hdr_collision_2_mirror = 1;
                Trinexx_CachePosition(k);
                sprite_C[k] = (byte)(sprite_y_lo[k] - 12);
                if ((byte)(overlord_x_lo[0] - sprite_x_lo[k] + 2) < 4 &&
                    (byte)(overlord_x_lo[1] - sprite_y_lo[k] + 2) < 4) {
                    sprite_ai_state[k] = 0;
                    sprite_delay_main[k] = 48;
                }
            }
            int ii = sign8(sprite_subtype[k]) ? 2 : 1;
            do {
                sprite_subtype2[k] = (byte)(sprite_subtype2[k] + (sign8(sprite_x_vel[k]) ? 1 : -1));
                if ((sprite_subtype2[k] & 0xf) == 0)
                    Misc.SpriteSfx_QueueSfx2WithPan(k, 0x21);
            } while (--ii > 0);
            break;
        }
        case 2:
            Trinexx_WagTail(k);
            Trinexx_WagTail(k);
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k] = 3;
                Sprite_ApplySpeedTowardsLink(k, 48);
                sprite_delay_main[k] = 64;
                sound_effect_2 = 0x26;
            }
            break;
        case 3:
            Sprite_MoveXY(k);
            if (sprite_delay_main[k] == 0) {
                Trinexx_RestoreXY(k);
                sprite_ai_state[k] = 0;
                sprite_delay_main[k] = 48;
            } else if (sprite_delay_main[k] == 0x20) {
                sprite_x_vel[k] = (byte)(-(sbyte)sprite_x_vel[k]);
                sprite_y_vel[k] = (byte)(-(sbyte)sprite_y_vel[k]);
            }
            break;
        }
    }

    static void Trinexx_WagTail(int k) {
        if (overlord_x_lo[5] == 0) {
            if ((++overlord_x_lo[4] & 3) == 0) {
                int j = overlord_x_lo[3] & 1;
                overlord_x_lo[2] = (byte)(overlord_x_lo[2] + (j != 0 ? -1 : 1));
                if (overlord_x_lo[2] == (j != 0 ? 0 : 6)) {
                    overlord_x_lo[3] = (byte)(overlord_x_lo[3] + 1);
                    overlord_x_lo[5] = 8;
                }
            }
        } else {
            overlord_x_lo[5]--;
        }
    }

    static void Trinexx_HandleShellCollision(int k) {
        ushort x = (ushort)(sprite_A[k] | sprite_B[k] << 8);
        ushort y = (ushort)(sprite_C[k] | sprite_G[k] << 8);
        if ((ushort)(x - SpriteAim.LinkX + 40) < 80 && (ushort)(y - SpriteAim.LinkY + 16) < 64 &&
            (countdown_for_blink | link_disable_sprite_damage) == 0) {
            link_auxiliary_state = 1;
            link_give_damage = 8;
            link_incapacitated_timer = 16;
            SpriteAim.End();   // port: mods, away from Link
            var pt = Sprite_ProjectSpeedTowardsLink(k, 32);
            link_actual_vel_x = pt.x;
            link_actual_vel_y = pt.y;
        }
    }

    static void SpriteDraw_TrinexxRockHead(int k, ref Sprite.PrepOamCoordsRet info) {
        DrawMultipleData[] kDmd = {
            new(-8, -8, 0x40c0, 2), new(8, -8, 0x00c0, 2), new(-8, 8, 0x40e0, 2), new(8, 8, 0x00e0, 2),
            new(-8, -8, 0x0000, 2), new(8, -8, 0x0002, 2), new(-8, 8, 0x0020, 2), new(8, 8, 0x0022, 2),
            new(-8, -8, 0x00c2, 2), new(8, -8, 0x00c4, 2), new(-8, 8, 0x80c2, 2), new(8, 8, 0x80c4, 2),
            new(-8, -8, 0x8020, 2), new(8, -8, 0x8022, 2), new(-8, 8, 0x8000, 2), new(8, 8, 0x8002, 2),
            new(-8, -8, 0xc0e0, 2), new(8, -8, 0x80e0, 2), new(-8, 8, 0xc0c0, 2), new(8, 8, 0x80c0, 2),
            new(-8, -8, 0xc022, 2), new(8, -8, 0xc020, 2), new(-8, 8, 0xc002, 2), new(8, 8, 0xc000, 2),
            new(-8, -8, 0x40c4, 2), new(8, -8, 0x40c2, 2), new(-8, 8, 0xc0c4, 2), new(8, 8, 0xc0c2, 2),
            new(-8, -8, 0x4002, 2), new(8, -8, 0x4000, 2), new(-8, 8, 0x4022, 2), new(8, 8, 0x4020, 2),
            new(-8, -8, 0x0026, 2), new(8, -8, 0x4026, 2), new(-8, 8, 0x8026, 2), new(8, 8, 0xc026, 2),
        };
        if (!sign8(sprite_ai_state[k]))
            sprite_obj_prio[k] |= 0x30;
        Sprite_DrawMultiple(k, kDmd, sprite_graphics[k] * 4, 4, ref info);
    }

    static readonly sbyte[] kTrinexx_Draw_X = {
        0,   3,   9, 16, 24,  0,  2,  7,  13, 20,  0,  1,   4,   9, 15,  0,
        0,   0,   0,  0,  0, -1, -4, -9, -15,  0, -2, -7, -13, -20,  0, -3,
        -9, -16, -24,
    };
    static readonly sbyte[] kTrinexx_Draw_Y = {
        0x18, 0x20, 0x25, 0x25, 0x21, 0x18, 0x20, 0x27, 0x2a, 0x2c, 0x18, 0x20, 0x28, 0x2f, 0x34, 0x18,
        0x21, 0x2a, 0x34, 0x3d, 0x18, 0x20, 0x28, 0x2f, 0x34, 0x18, 0x20, 0x27, 0x2a, 0x2c, 0x18, 0x20,
        0x25, 0x25, 0x21,
    };
    static readonly byte[] kTrinexx_Draw_Char = {6, 0x28, 0x28, 0x2c, 0x2c};
    static readonly byte[] kTrinexx_Mults = {0xfc, 0xe0, 0xc0, 0xa0, 0x80, 0x60, 0x40, 0x20};
    static readonly sbyte[] kTrinexx_Draw_Xoffs = {0, 2, 3, 4, 4, 4, 3, 2, 0, -2, -3, -4, -4, -4, -3, -2};
    static readonly sbyte[] kTrinexx_Draw_Yoffs = {-4, -4, -3, -2, 0, 2, 3, 4, 4, 4, 3, 2, 0, -2, -3, -4};
    static void SpriteDraw_TrinexxRockHeadAndBody(int k) {  // 9db587
        if (sign8(sprite_head_dir[k]))
            return;

        PrepOamCoordsRet info = default;
        SpriteDraw_TrinexxRockHead(k, ref info);

        info.flags &= unchecked((byte)~0x10);

        int oam;
        if (sprite_ai_state[k] == 3) {
            oam = Oam.GetOamCurPtr() + 4 * 4;
            byte xb0 = (byte)(sprite_A[k] - sprite_x_lo[k]);
            byte yb0 = (byte)(sprite_C[k] - sprite_y_lo[k]);
            for (int i = 7; i >= 0; i--, oam += 4) {
                Oam.SetOamPlain(oam, (byte)(info.x + TrinexxMult(xb0, kTrinexx_Mults[i])), (byte)(info.y + TrinexxMult(yb0, kTrinexx_Mults[i])), 0x28, info.flags, 2);
            }
            byte_7E0FB6 = 0x30;
        }
        oam_cur_ptr = 0x9f0;
        oam_ext_cur_ptr = 0xa9c;
        oam = Oam.GetOamCurPtr();
        byte xb = (byte)(sprite_A[k] - BG2HOFS_copy2);
        ushort yb = (ushort)((sprite_C[k] | sprite_y_hi[k] << 8) - BG2VOFS_copy2);

        byte xidx = (byte)((byte)(sprite_x_vel[k] + 3) < 7 ? 0 : (sprite_subtype2[k] >> 2));
        byte yidx = (byte)(sprite_subtype2[k] >> 2);

        for (int i = 1; i >= 0; i--, oam += 2 * 4) {
            byte x = (byte)(xb + (i != 0 ? -28 : 28) + kTrinexx_Draw_Xoffs[xidx + (1 - i) * 8 & 0xf]);
            byte y = (byte)(yb - 8 + kTrinexx_Draw_Yoffs[yidx + i * 8 & 0xf]);
            byte f = (byte)(info.flags | (i != 0 ? 0 : 0x40));
            Oam.SetOamPlain(oam + 0 * 4, x, y, 0xc, f, 2);
            Oam.SetOamPlain(oam + 1 * 4, x, (byte)(y + 16), 0x2a, f, 2);
        }

        oam = 0x800 + 91 * 4;
        int g = overlord_x_lo[2];
        for (int i = 0; i < 5; i++, oam += 4) {
            int j = g * 5 + i;
            Oam.SetOamHelper0(oam,
                          (ushort)(xb + kTrinexx_Draw_X[j]), (ushort)(yb - kTrinexx_Draw_Y[j] - 0x20 + (overlord_x_lo[7] | overlord_x_lo[8] << 8)),
                          kTrinexx_Draw_Char[i], info.flags, 2);
        }
        tmp_counter = 0xff;

        if (submodule_index != 0)
            Sprite_CorrectOamEntries(k, 3, 2);
        // sprite_main.c:1520 static inline helper (owned by sprA group; local copy)
        static byte TrinexxMult(byte a, byte b) {
            byte at = sign8(a) ? (byte)-a : a;
            int p = at * b;
            byte res = (byte)((p >> 8) + (p >> 7 & 1));
            return sign8(a) ? (byte)-res : res;
        }
    }

    static readonly sbyte[] kTrinexxHead_Xoffs = {-14, 13};
    static readonly byte[] kTrinexxHead_Target0 = {
        0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x58, 0x64, 0x6a, 0x6f, 0x74, 0x7a, 0x7e,
        0x80, 0x80, 0x39, 0x48, 0x52, 0x5c, 0x65, 0x73, 0x77, 0x7a, 0x80, 0x1e, 0x24, 0x29, 0x2e, 0x34,
        0x3a, 0x44, 0x4d, 0x80,  0xa, 0x11, 0x17, 0x1c, 0x22, 0x2a, 0x36, 0x3a, 0x80,
    };
    static readonly byte[] kTrinexxHead_Target1 = {
        0x30, 0x28, 0x23, 0x1e, 0x19, 0x13,  0xc,    6,    0, 0x2f, 0x26, 0x21, 0x1d, 0x18, 0x12,  0xc,
        6,    0, 0x2f, 0x27, 0x22, 0x1d, 0x18, 0x12,  0xc,    6,    0, 0x2f, 0x27, 0x22, 0x1d, 0x18,
        0x12,  0xc,    6,    0, 0x48, 0x3a, 0x32, 0x29, 0x22, 0x19, 0x10,    7,    0,
    };
    static readonly byte[] kTrinexxHead_FrameMask = {1, 1, 3, 3, 7, 0xf, 0x1f, 0x1f};
    static void Sprite_Sidenexx(int k) {  // 9db8a7
        int xx = (sprite_B[0] << 8 | sprite_A[0]) + kTrinexxHead_Xoffs[sprite_type[k] - 0xcc];
        sprite_A[k] = (byte)xx; sprite_B[k] = (byte)(xx >> 8);

        int yy = (sprite_G[0] << 8 | sprite_C[0]) - 0x20;
        sprite_C[k] = (byte)yy; sprite_G[k] = (byte)(yy >> 8);
        sprite_obj_prio[k] |= 0x30;
        TrinexxHead_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        if (sign8(sprite_ai_state[k])) {
            sprite_ignore_projectile[k] = sprite_ai_state[k];
            Sidenexx_Explode(k);
            return;
        }

        if (sprite_hit_timer[k] != 0 && sprite_ai_state[k] != 4) {
            sprite_hit_timer[k] = 0;
            sprite_delay_main[k] = 128;
            sprite_ai_state[k] = 4;
            sprite_z_vel[k] = sprite_oam_flags[k];
            sprite_oam_flags[k] = 3;
        }
        Sprite_CheckDamageToAndFromLink(k);
        sprite_defl_bits[k] |= 4;
        switch (sprite_ai_state[k]) {
        case 0:
            sprite_flags3[k] |= 0x40;
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k] = 2;
                sprite_subtype2[k] = 9;
                sprite_flags3[k] &= unchecked((byte)~0x40);
            }
            break;
        case 1:
            if (sprite_delay_main[k] == 0) {
                int i = (FightDraws.Draw(FightDraws.Trinexx) & 7) + 1;
                int j = sprite_D[k];
                if (i < 5 && sprite_D[k] != i) {
                    sprite_D[k] = (byte)i;
                    sprite_ai_state[k] = 2;
                    if (j == 1 && (FightDraws.Draw(FightDraws.Trinexx) & 1) == 0 && sprite_ai_state[0] < 2) {
                        sprite_graphics[k] = 0;
                        sprite_ai_state[k] = 3;
                        sprite_delay_main[k] = 127;
                    }
                }
            }
            break;
        case 2: {
            int j = sprite_D[k] * 9, f = k * 9;
            int n = 0;
            for (int i = 8; i >= 0; i--, j++, f++) {
                if (alt_sprite_type[f] - kTrinexxHead_Target0[j] != 0) {
                    alt_sprite_type[f] += (byte)(sign8((byte)(alt_sprite_type[f] - kTrinexxHead_Target0[j])) ? 1 : -1);
                    n++;
                }
                if (alt_sprite_type[f] - kTrinexxHead_Target0[j] != 0) {
                    alt_sprite_type[f] += (byte)(sign8((byte)(alt_sprite_type[f] - kTrinexxHead_Target0[j])) ? 1 : -1);
                    n++;
                }
                if (alt_sprite_y_hi[f] - kTrinexxHead_Target1[j] != 0) {
                    alt_sprite_y_hi[f] += (byte)(sign8((byte)(alt_sprite_y_hi[f] - kTrinexxHead_Target1[j])) ? 1 : -1);
                    n++;
                }
            }
            if (n == 0) {
                sprite_ai_state[k] = 1;
                sprite_delay_main[k] = (byte)(FightDraws.Draw(FightDraws.Trinexx) & 15);
            }
            break;
        }
        case 3: {
            int j = sprite_delay_main[k];
            if (j == 0) {
                sprite_ai_state[k] = 0;
                sprite_delay_main[k] = 32;
                return;
            }
            if (j == 64)
                Sidenexx_ExhaleDanger(k);
            sprite_subtype[k] = (byte)((j < 8) ? j : (j < 121) ? 8 : ~(sprite_delay_main[k] + 0x80));
            if (j >= 64 && (frame_counter & kTrinexxHead_FrameMask[(j - 64) >> 3]) == 0) {
                int x = (FightDraws.Draw(FightDraws.Trinexx) & 0xf) - 3;
                int y = (FightDraws.Draw(FightDraws.Trinexx) & 0xf) + 12;
                int jj = Sprite_GarnishSpawn_Sparkle(k, (ushort)x, (ushort)y);
                if (sprite_type[k] == 0xcc)
                    garnish_type[jj] = 0xe;
            }
            break;
        }
        case 4: {
            sprite_defl_bits[k] &= unchecked((byte)~4);
            sprite_subtype[k] = 0;
            int j = sprite_delay_main[k];
            if (j == 0) {
                sprite_ai_state[k] = 1;
                sprite_delay_main[k] = 32;
                sprite_oam_flags[k] = sprite_z_vel[k];
                sprite_hit_timer[k] = 0;
            }
            if (j >= 15) {
                if (j >= 63 && j < 78) {
                    if (sprite_type[k] == 0xcd)
                        LoadGfx.Trinexx_FlashShellPalette_Blue();
                    else
                        LoadGfx.Trinexx_FlashShellPalette_Red();
                }
            } else {
                if (sprite_type[k] == 0xcd)
                    LoadGfx.Trinexx_UnflashShellPalette_Blue();
                else
                    LoadGfx.Trinexx_UnflashShellPalette_Red();
            }
            break;
        }
        }
    }

    static void Sidenexx_ExhaleDanger(int k) {
        if (sprite_type[k] == 0xcd) {
            for (int i = 0; i < 2; i++) {
                int j = Sprite_SpawnDynamically(k, 0xcd, out var info);
                if (j >= 0) {
                    Sprite_SetSpawnedCoordinates(j, ref info);
                    sprite_C[j] = (byte)(i != 0 ? 1 : unchecked((byte)-2));
                    Misc.SpriteSfx_QueueSfx3WithPan(k, 0x19);
                    sprite_ignore_projectile[j] = sprite_E[j] = 1;
                    sprite_y_vel[j] = 24;
                    sprite_flags2[j] = 0;
                    sprite_flags3[j] = 0x40;
                }
            }
            byte_7E0FB6 = 1;
        } else {
            int j = Sprite_SpawnDynamically(k, sprite_type[k], out var info);
            if (j >= 0) {
                Sprite_SetSpawnedCoordinates(j, ref info);
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x2a);
                sprite_ignore_projectile[j] = sprite_E[j] = 1;
                sprite_y_vel[j] = 24;
                sprite_flags2[j] = 0;
                sprite_flags3[j] = 0x40;
            }
        }
    }

    static void Sidenexx_Explode(int k) {  // 9dbb3f
        if (sprite_delay_main[k] == 0) {
            sprite_delay_main[k] = 12;
            if (sprite_subtype2[k] == 1)
                sprite_state[k] = 0;
            sprite_subtype2[k]--;
            cur_sprite_x = (ushort)(cur_sprite_x & 0xff00 | (byte)(cur_sprite_x + BG2HOFS_copy2));
            cur_sprite_y = (ushort)(cur_sprite_y & 0xff00 | (byte)(cur_sprite_y + BG2VOFS_copy2));
            Sprite_MakeBossExplosion(k);
        }
    }

    static readonly sbyte[] kTrinexxHead_FirstPart_X = {-8, 8, -8, 8, 0};
    static readonly sbyte[] kTrinexxHead_FirstPart_Y = {-8, -8, 8, 8, 2};
    static readonly byte[] kTrinexxHead_FirstPart_Char = {4, 4, 0x24, 0x24, 0xa};
    static readonly byte[] kTrinexxHead_FirstPart_Flags = {0x40, 0, 0x40, 0, 0};
    static void TrinexxHead_Draw(int k) {  // 9dbb70
        sprite_x_lo[k] = sprite_A[k];
        sprite_x_hi[k] = sprite_B[k];
        sprite_y_lo[k] = sprite_C[k];
        sprite_y_hi[k] = sprite_G[k];
        Sprite_Get16BitCoords(k);
        PrepOamCoordsRet info = default;
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int i = 0;
        do {
            int j = i + k * 9;

            ushort r6 = (ushort)((k != 2) ? 0x100 + (byte)(-alt_sprite_type[j]) : alt_sprite_type[j]);
            byte r15 = alt_sprite_y_hi[j];

            byte lo = (byte)TrinexxHeadSin(r6, r15);
            dungmap_var7 = (ushort)(dungmap_var7 & 0xff00 | lo);
            byte hi = (byte)TrinexxHeadSin((ushort)(r6 + 0x80), r15);
            dungmap_var7 = (ushort)(dungmap_var7 & 0xff | hi << 8);

            if (i == 0) {
                for (int m = 0; m < 5; m++) {
                    cur_sprite_x = (ushort)(cur_sprite_x & 0xff00 | (byte)(info.x + (byte)dungmap_var7));
                    byte x = (byte)((byte)cur_sprite_x + kTrinexxHead_FirstPart_X[m]);

                    cur_sprite_y = (ushort)(cur_sprite_y & 0xff00 | (byte)(info.y + (byte)(dungmap_var7 >> 8)));
                    byte y = (byte)((byte)cur_sprite_y + kTrinexxHead_FirstPart_Y[m] + (m == 4 ? sprite_subtype[k] : 0));

                    Oam.SetOamPlain(oam, x, y, kTrinexxHead_FirstPart_Char[m], (byte)(info.flags | kTrinexxHead_FirstPart_Flags[m]), 2);
                    oam += 4;
                }
                Sprite_SetX(k, (ushort)((sprite_B[k] << 8 | sprite_A[k]) + (sbyte)(byte)dungmap_var7));
                Sprite_SetY(k, (ushort)((sprite_G[k] << 8 | sprite_C[k]) + (sbyte)(byte)(dungmap_var7 >> 8)));
            } else {
                byte x = (byte)(info.x + (byte)dungmap_var7);
                byte y = (byte)(info.y + (byte)(dungmap_var7 >> 8));
                cur_sprite_x = (ushort)(cur_sprite_x & 0xff00 | x);
                cur_sprite_y = (ushort)(cur_sprite_y & 0xff00 | y);
                Oam.SetOamPlain(oam, x, y, 8, info.flags, 2);
                oam += 4;
            }
        } while (++i != sprite_subtype2[k]);

        tmp_counter = (byte)i;
        byte_7E0FB6 = (byte)(i * 4 + 16);
        if (submodule_index != 0)
            Sprite_CorrectOamEntries(k, 4, 2);
        // sprite_main.c:1527 static inline helpers (owned by sprA group; local copies)
        static byte TrinexxHeadMult(ushort a, byte b) {
            if (a >= 256)
                return b;
            int p = a * b;
            return (byte)((p >> 8) + (p >> 7 & 1));
        }
        static sbyte TrinexxHeadSin(ushort a, byte b) {
            byte t = TrinexxHeadMult(kSinusLookupTable[a & 0xff], b);
            return (sbyte)((a & 0x100) != 0 ? (byte)-t : t);
        }
    }

    // C: sprite_main.c Sprite_CC (Trinexx fire head)
    static void Sprite_CC(int k) {
        if (sprite_E[k] == 0) { Sprite_Sidenexx(k); return; }
        PrepOamCoordsRet info = default;
        Sprite.Sprite_PrepOamCoord(k, ref info);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_MoveXY(k);
        Sprite_TrinexxFire_AddFireGarnish(k);
        Sprite_CC_CD_Common(k);
    }

    // C: sprite_main.c Sprite_CD (Trinexx ice head)
    static void Sprite_CD(int k) {
        if (sprite_E[k] == 0) { Sprite_Sidenexx(k); return; }
        PrepOamCoordsRet info = default;
        Sprite.Sprite_PrepOamCoord(k, ref info);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        byte old_xvel = sprite_x_vel[k];
        sprite_x_vel[k] = (byte)(sprite_x_vel[k] + sprite_C[k]);
        Sprite.Sprite_MoveXY(k);
        sprite_x_vel[k] = old_xvel;
        Sprite_CD_SpawnGarnish(k);
        Sprite_CC_CD_Common(k);
    }

    static void Sprite_CC_CD_Common(int k) {
        if ((frame_counter & 3) == 0) {
            int m = Sprite_IsRightOfLink(k).a != 0 ? -1 : 1;
            if (sprite_x_vel[k] != (byte)(m * 16))
                sprite_x_vel[k] = (byte)(sprite_x_vel[k] + m);
        }
        if (Sprite_CheckTileCollision(k) != 0)
            sprite_state[k] = 0;
    }

    public static void Sprite_InitializedSegmented(int k) {
        for (int i = 0; i < 128; i++) {
            moldorm_x_lo[i] = sprite_x_lo[k];
            moldorm_x_hi[i] = sprite_x_hi[k];
            moldorm_y_lo[i] = sprite_y_lo[k];
            moldorm_y_hi[i] = sprite_y_hi[k];
        }
    }

    // -----------------------------------------------------------------------
    //  Cutscene Agahnim
    // -----------------------------------------------------------------------

    static void Sprite_C1_CutsceneAgahnim(int k) {
        switch (sprite_A[k]) {
        case 0: CutsceneAgahnim_Agahnim(k); break;
        case 1: Sprite_CutsceneAgahnim_Zelda(k); break;
        }
    }

    static void CutsceneAgahnim_Agahnim(int k) {
        ReadOnlySpan<byte> kLevGfx = [2, 0, 3, 0];
        var info = new Sprite.PrepOamCoordsRet();
        if (sprite_C[k] != 0) {
            if (sprite_delay_main[k] == 0) sprite_state[k] = 0;
            if ((sprite_delay_main[k] & 1) == 0) ChattyAgahnim_Draw(k, ref info);
            return;
        }
        ChattyAgahnim_Draw(k, ref info);
        SpriteDraw_CutsceneAgahnimSpell(k, ref info);
        if (sprite_pause[k] != 0) {
            sprite_ai_state[k] = 0;
            sprite_B[k] = 0;
            sprite_graphics[k] = 0;
            sprite_delay_main[k] = 64;
        }
        if (Sprite_ReturnIfInactive(k)) return;
        switch (sprite_ai_state[k]) {
        case 0:
            if (sprite_delay_main[k] == 0) {
                flag_is_link_immobilized = 1;
                dialogue_message_index = 0x13d;
                Sprite_ShowMessageMinimal();
                sprite_ai_state[k]++;
            }
            break;
        case 1: {
            int j = ++sprite_B[k];
            sprite_graphics[k] = sprite_z[15] < 16 ? kLevGfx[j >> 5 & 3] : (byte)1;
            if ((j & 15) == 0) {
                sprite_graphics[15] = 1;
                if (++sprite_z[15] == 22) {
                    sound_effect_2 = 0x27;
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 255;
                    sprite_subtype2[k] = 2;
                    sprite_subtype[k] = 255;
                }
            }
            break;
        }
        case 2:
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k]++;
                sprite_delay_main[k] = 80;
            } else if (sprite_delay_main[k] == 120) {
                intro_times_pal_flash = 120;
            } else if (sprite_delay_main[k] < 128 && (sprite_delay_main[k] & 3) == 0) {
                sound_effect_2 = 0x2b;
                if (sprite_subtype2[k] != 14) sprite_subtype2[k] = (byte)(sprite_subtype2[k] + 4);
            }
            break;
        case 3:
            if (sprite_delay_main[k] != 0) {
                if ((sprite_delay_main[k] & 3) == 0 && sprite_subtype[k] != 9)
                    sprite_subtype[k] = (byte)(sprite_subtype[k] + 2);
            } else {
                sprite_delay_main[15] = 19;
                sprite_ai_state[k]++;
                sprite_delay_main[k] = 80;
                sprite_subtype2[k] = 0;
                sound_effect_1 = 0x33;
            }
            break;
        case 4:
            if (sprite_delay_main[k] == 0) {
                dialogue_message_index = 0x13e;
                Sprite_ShowMessageMinimal();
                sprite_ai_state[k]++;
                sprite_delay_main[k] = 2;
            }
            break;
        case 5:
            if (sprite_delay_main[k] == 1) sound_effect_2 = 0x28;
            sprite_y_vel[k] = unchecked((byte)-32);
            Sprite_MoveY(k);
            if (sprite_y_lo[k] < 48) {
                sprite_delay_aux4[k] = 66;
                sprite_ai_state[k]++;
            }
            Sprite_Agahnim_ApplyMotionBlur(k);
            break;
        case 6:
            if (sprite_delay_aux4[k] == 0) {
                flag_is_link_immobilized = 0;
                sprite_state[k] = 0;
                Sprite_ManuallySetDeathFlagUW(k);
                dung_savegame_state_bits |= 0x4000;
            }
            break;
        }
    }

    static readonly DrawMultipleData[] kChattyAgahnim_Dmd = {
        new(-8, -8, 0x0b82, 2), new(8, -8, 0x4b82, 2), new(-8, 8, 0x0ba2, 2), new(8, 8, 0x4ba2, 2),
        new(-8, -8, 0x0b80, 2), new(8, -8, 0x4b80, 2), new(-8, 8, 0x0ba0, 2), new(8, 8, 0x4ba0, 2),
        new(-8, -8, 0x0b80, 2), new(8, -8, 0x4b82, 2), new(-8, 8, 0x0ba0, 2), new(8, 8, 0x4ba2, 2),
        new(-8, -8, 0x0b82, 2), new(8, -8, 0x4b80, 2), new(-8, 8, 0x0ba2, 2), new(8, 8, 0x4ba0, 2),
    };
    static void ChattyAgahnim_Draw(int k, ref PrepOamCoordsRet info) {  // 9dd451
        if ((sprite_delay_aux4[k] & 1) != 0)
            return;

        if (sprite_C[k] == 0) {
            oam_cur_ptr = 0x900;
            oam_ext_cur_ptr = 0xa60;
        }
        Sprite_DrawMultiple(k, kChattyAgahnim_Dmd, sprite_graphics[k] * 4, 4, ref info);
        SpriteDraw_Shadow_custom(k, ref info, 18);
    }

    static readonly sbyte[] kChattyAgahnim_Telewarp_Data = {  // OamEntSigned {x, y, charnum, flags}
        -10, -16, unchecked((sbyte)0xce), 0x06,
         18, -16, unchecked((sbyte)0xce), 0x06,
         20, -13, 0x26, 0x06,
         20,  -5, 0x36, 0x06,
        -12, -13, 0x26, 0x46,
        -12,  -5, 0x36, 0x46,
         18,   0, 0x26, 0x06,
         18,   8, 0x36, 0x06,
        -10,   0, 0x26, 0x46,
        -10,   8, 0x36, 0x46,
         -8,   0, 0x22, 0x06,
          8,   0, 0x22, 0x46,
         -8,  16, 0x22, unchecked((sbyte)0x86),
          8,  16, 0x22, unchecked((sbyte)0xc6),
        -10, -16, unchecked((sbyte)0xce), 0x04,
         18, -16, unchecked((sbyte)0xce), 0x04,
         20, -13, 0x26, 0x44,
         20,  -5, 0x36, 0x44,
        -12, -13, 0x26, 0x04,
        -12,  -5, 0x36, 0x04,
         18,   0, 0x26, 0x44,
         18,   8, 0x36, 0x44,
        -10,   0, 0x26, 0x04,
        -10,   8, 0x36, 0x04,
         -8,   0, 0x20, 0x04,
          8,   0, 0x20, 0x44,
         -8,  16, 0x20, unchecked((sbyte)0x84),
          8,  16, 0x20, unchecked((sbyte)0xc4),
    };
    static readonly byte[] kChattyAgahnim_Telewarp_Data_Big = {0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 2, 2, 2};
    static void SpriteDraw_CutsceneAgahnimSpell(int k, ref PrepOamCoordsRet info) {  // 9dd516
        Oam_AllocateFromRegionA(0x38);
        int data = 0;
        if ((frame_counter & 2) == 0)
            data += 14;
        int bigp = 0;
        if (sprite_subtype2[k] == 0)
            return;
        int oam = Oam.GetOamCurPtr();
        byte kn = (byte)(sprite_subtype2[k] - 1);
        byte end = sprite_subtype[k];
        byte t = (byte)(end + 1);
        oam += t * 4;
        bigp += t;
        data += t;
        do {
            sbyte dx = kChattyAgahnim_Telewarp_Data[data * 4 + 0], dy = kChattyAgahnim_Telewarp_Data[data * 4 + 1];
            byte dc = (byte)kChattyAgahnim_Telewarp_Data[data * 4 + 2], df = (byte)kChattyAgahnim_Telewarp_Data[data * 4 + 3];
            Oam.SetOamPlain(oam, (byte)(info.x + dx), (byte)(info.y + dy - 8), dc, (byte)(df | 0x31), kChattyAgahnim_Telewarp_Data_Big[bigp]);
            data++; bigp++; oam += 4;
        } while (--kn != end);
    }

    static readonly DrawMultipleData[] kAltarZelda_Dmd = {
        new(-4, 0, 0x0103, 2),
        new( 4, 0, 0x0104, 2),
        new(-4, 0, 0x0100, 2),
        new( 4, 0, 0x0101, 2),
    };
    static void Sprite_CutsceneAgahnim_Zelda(int k) {  // 9dd57d
        int j = sprite_delay_main[k];
        if (j != 0) {
            SpriteDraw_AltarZeldaWarp(k);
            if (j == 1)
                sprite_state[k] = 0;
            if (j < 12)
                return;
        }
        Oam_AllocateFromRegionA(8);
        PrepOamCoordsRet info = default;
        Sprite_DrawMultiple(k, kAltarZelda_Dmd, sprite_graphics[k] * 2, 2, ref info);
        AltarZelda_DrawBody(k, ref info);
    }

    static readonly byte[] kAltarZelda_XOffs = { 4, 4, 3, 3, 2, 2, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0 };
    static void AltarZelda_DrawBody(int k, ref PrepOamCoordsRet info)  // 9dd5e9
    {
        Sprite.Oam_AllocateFromRegionA(8);
        int z = sprite_z[k] < 31 ? sprite_z[k] : 31;
        byte xoffs = kAltarZelda_XOffs[z >> 1];
        int y = Sprite_GetY(k) - BG2VOFS_copy2;
        int oam = Oam.GetOamCurPtr();
        Oam.SetOamHelper0(oam + 0 * 4, (ushort)(info.x + xoffs), (ushort)(y + 7), 0x6c, 0x24, 2);
        Oam.SetOamHelper0(oam + 1 * 4, (ushort)(info.x - xoffs), (ushort)(y + 7), 0x6c, 0x24, 2);
    }

    static void SpriteDraw_AltarZeldaWarp(int k) {
        DrawMultipleData[] kAltarZelda_Warp_Dmd = {
            new(4, 4, 0x0480, 0), new(4, 4, 0x0480, 0),
            new(4, 4, 0x04b7, 0), new(4, 4, 0x04b7, 0),
            new(-6, 0, 0x0524, 2), new(6, 0, 0x4524, 2),
            new(-8, 0, 0x0524, 2), new(8, 0, 0x4524, 2),
            new(0, 0, 0x05c6, 2), new(0, 0, 0x05c6, 2),
        };
        Sprite.Oam_AllocateFromRegionA(8);
        int idx = (sprite_delay_main[k] >> 2) * 2;
        if (idx + 2 > kAltarZelda_Warp_Dmd.Length) idx = 0;
        Sprite_DrawMultiple(k, kAltarZelda_Warp_Dmd, idx, 2);
    }

    // -----------------------------------------------------------------------
    //  Giant Moldorm Draw functions
    // -----------------------------------------------------------------------

    static void GiantMoldorm_Draw(int k) {  // 9dd881
        PrepOamCoordsRet info = default;
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        sprite_oam_flags[k] = 11;
        SpriteDraw_Moldorm_Eyeballs(k, ref info);
        int eyes = GameHost.Enemies.MoldormEyes;   // port: a mod's (the game's 2)
        oam_cur_ptr += (ushort)(eyes * 4); oam_ext_cur_ptr += (ushort)eyes;

        int j = sprite_subtype2[k] & 0x7f;
        moldorm_x_lo[j] = sprite_x_lo[k];
        moldorm_x_hi[j] = sprite_x_hi[k];
        moldorm_y_lo[j] = sprite_y_lo[k];
        moldorm_y_hi[j] = sprite_y_hi[k];

        SpriteDraw_Moldorm_Head(k);
        if (sprite_B[k] < 4) {
            GiantMoldorm_DrawSegment_AB(k, 16);
            if (sprite_B[k] < 3) {
                GiantMoldorm_DrawSegment_AB(k, 28);
                if (sprite_B[k] < 2) {
                    SpriteDraw_Moldorm_SegmentC(k);
                    if (sprite_B[k] == 0)
                        Moldorm_HandleTail(k);
                }
            }
        }
        GiantMoldorm_IncrementalSegmentExplosion(k);
        Sprite_Get16BitCoords(k);
    }

    static void GiantMoldorm_IncrementalSegmentExplosion(int k) {  // 9dd8f2
        if (sprite_state[k] == 9 && sprite_delay_aux4[k] != 0 && sprite_delay_aux4[k] < 80 &&
            (sprite_delay_aux4[k] & 15 | submodule_index | flag_unk1) == 0) {
            sprite_B[k]++;
            Sprite_MakeBossExplosion(k);
        }
    }

    static readonly DrawMultipleData[] kGiantMoldorm_Head_Dmd = {
        new(-8, -8, 0x0080, 2),
        new( 8, -8, 0x0082, 2),
        new(-8,  8, 0x00a0, 2),
        new( 8,  8, 0x00a2, 2),
        new(-8, -8, 0x4082, 2),
        new( 8, -8, 0x4080, 2),
        new(-8,  8, 0x40a2, 2),
        new( 8,  8, 0x40a0, 2),
        new(-6, -6, 0x0080, 2),
        new( 6, -6, 0x0082, 2),
        new(-6,  6, 0x00a0, 2),
        new( 6,  6, 0x00a2, 2),
        new(-6, -6, 0x4082, 2),
        new( 6, -6, 0x4080, 2),
        new(-6,  6, 0x40a2, 2),
        new( 6,  6, 0x40a0, 2),
    };
    static void SpriteDraw_Moldorm_Head(int k) {  // 9dd993
        int t = (sprite_subtype2[k] >> 1 & 1) + (sprite_delay_aux1[k] & 2);
        Sprite_DrawMultiple(k, kGiantMoldorm_Head_Dmd, t * 4, 4);
    }

    static void SpriteDraw_Moldorm_SegmentC(int k) {  // 9dda5f
        sprite_graphics[k] = 0;
        oam_cur_ptr += 0x10;
        oam_ext_cur_ptr += 4;
        GiantMoldorm_DrawSegment_C_OrTail(k, 0x28);
    }

    static void Moldorm_HandleTail(int k) {  // 9ddaba
        SpriteDraw_Moldorm_Tail(k);
        if (sprite_delay_aux2[k] == 0) {
            sprite_A[k] = 1;
            sprite_flags4[k] = 0;
            sprite_defl_bits[k] = 0;
            ushort oldx = Sprite_GetX(k);
            ushort oldy = Sprite_GetY(k);
            Sprite_SetX(k, cur_sprite_x);
            Sprite_SetY(k, cur_sprite_y);
            Sprite_CheckDamageFromLink(k);
            sprite_A[k] = 0;
            sprite_flags4[k] = 9;
            sprite_defl_bits[k] = 4;
            Sprite_SetX(k, oldx);
            Sprite_SetY(k, oldy);
        }
    }

    static void SpriteDraw_Moldorm_Tail(int k) {  // 9ddb17
        oam_cur_ptr += 4;
        oam_ext_cur_ptr += 1;
        sprite_graphics[k]++;
        sprite_oam_flags[k] = 13;
        GiantMoldorm_DrawSegment_C_OrTail(k, 0x30);
    }

    static readonly short[] kGiantMoldorm_Eye_X = {16, 15, 12, 6, 0, -6, -12, -13, -16, -13, -12, -6, 0, 6, 12, 15};
    static readonly short[] kGiantMoldorm_Eye_Y = {0, 6, 12, 15, 16, 15, 12, 6, 0, -6, -12, -13, -16, -13, -12, -6};
    static readonly byte[] kGiantMoldorm_Eye_Char = {0xaa, 0xaa, 0xa8, 0xa8, 0x8a, 0x8a, 0xa8, 0xa8, 0xaa, 0xaa, 0xa8, 0xa8, 0x8a, 0x8a, 0xa8, 0xa8};
    static readonly byte[] kGiantMoldorm_Eye_Flags = {0, 0, 0, 0, 0x80, 0x80, 0x40, 0x40, 0x40, 0x40, 0xc0, 0xc0, 0, 0, 0x80, 0x80};
    static void SpriteDraw_Moldorm_Eyeballs(int k, ref PrepOamCoordsRet info) {  // 9ddb9e
        int oam = Oam.GetOamCurPtr();
        int r7 = sprite_F[k] != 0 ? frame_counter : 0;
        int r6 = sprite_D[k] - 1;
        for (int i = GameHost.Enemies.MoldormEyes - 1; i >= 0; i--, oam += 4, r6 += 2) {
            ushort x = (ushort)(info.x + kGiantMoldorm_Eye_X[r6 & 0xf]);
            ushort y = (ushort)(info.y + kGiantMoldorm_Eye_Y[r6 & 0xf]);
            Oam.SetOamHelper0(oam, x, y, kGiantMoldorm_Eye_Char[(r6 + r7) & 0xf], (byte)(info.flags | kGiantMoldorm_Eye_Flags[(r6 + r7) & 0xf]), 2);
        }
    }

    static void Sprite_ScheduleBossForDeath(int k) {
        sprite_state[k] = 4;
        sprite_A[k] = 0;
        sprite_delay_main[k] = 224;
    }

    static void Sprite_MakeBossExplosion(int k) {
        Misc.SpriteSfx_QueueSfx2WithPan(k, 0xc);
        Sprite_MakeBossDeathExplosion_NoSound(k);
    }

    // port: a boss explosion over sprite k, as the game's bosses make while dying (a mod's boss)
    public static void ModBossExplosion(int k) {
        cur_sprite_x = (ushort)Sprite_GetX(k);
        cur_sprite_y = (ushort)Sprite_GetY(k);
        Sprite_MakeBossExplosion(k);
    }

    // port: the heart container a boss leaves (sprite_A: it ends the dungeon, its prize follows), dropped from sprite k
    public static int ModBossHeartContainer(int k) {
        int j = Sprite_SpawnDynamically(k, 0xea, out var info);
        if (j >= 0) {
            Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_z_vel[j] = 32;
            sprite_A[j] = 1;
        }
        return j;
    }

    static void Sprite_MakeBossDeathExplosion_NoSound(int k) {
        int j = Sprite_SpawnDynamically(k, 0x00, out var info);
        if (j >= 0) {
            load_chr_halfslot_even_odd = 11;
            sprite_state[j] = 4;
            sprite_flags2[j] = 3;
            sprite_oam_flags[j] = 12;
            Sprite_SetX(j, cur_sprite_x);
            Sprite_SetY(j, cur_sprite_y);
            sprite_delay_main[j] = 31;
            sprite_A[j] = 31;
            sprite_floor[j] = 2;
        }
    }

    // -----------------------------------------------------------------------
    //  Vitreous
    // -----------------------------------------------------------------------

    static void Sprite_BD_Vitreous(int k) {
        if (sprite_delay_aux4[k] != 0) sprite_graphics[k] = 3;
        Vitreous_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        Vitreous_SetMinionsForth(k);
        Sprite_CheckDamageToAndFromLink(k);
        switch (sprite_ai_state[k]) {
        case 0:
            byte_7E0FF8 = 0;
            sprite_F[k] = 0;
            sprite_flags3[k] |= 64;
            if ((frame_counter & 1) == 0 && --sprite_A[k] == 0) {
                sprite_flags3[k] &= unchecked((byte)~0x40);
                sprite_delay_aux4[k] = 16;
                sprite_ai_state[k] = 1;
                sprite_delay_main[k] = 128;
                if (sprite_G[k] == 0) {
                    sprite_ai_state[k] = 2;
                    sprite_delay_main[k] = 64;
                    sprite_ignore_projectile[k] = 0;
                    sound_effect_1 = 0x35;
                    return;
                }
            }
            sprite_graphics[k] = (byte)((frame_counter & 0x30) != 0 ? 4 : 5);
            break;
        case 1:
            sprite_F[k] = 0;
            if (sprite_delay_main[k] == 0) {
                ReadOnlySpan<byte> kAfromG = [0x20, 0x20, 0x20, 0x40, 0x60, 0x80, 0xa0, 0xc0, 0xe0, 0];
                sprite_delay_aux4[k] = 16;
                sprite_ai_state[k] = 0;
                sprite_A[k] = kAfromG[sprite_G[k]];
            } else {
                Vitreous_Animate(k, sprite_delay_main[k]);
            }
            break;
        case 2:
            Vitreous_Animate(k, 0x8B);
            if (Sprite_ReturnIfRecoiling(k)) return;
            if (sprite_delay_main[k] != 0) {
                ReadOnlySpan<sbyte> kXvel = [8, -8];
                sprite_x_vel[k] = (byte)kXvel[(sprite_delay_main[k] & 2) >> 1];
                Sprite_MoveX(k);
            } else {
                Sprite_MoveXYZ(k);
                Sprite_CheckTileCollision(k);
                sprite_z_vel[k] = (byte)(sprite_z_vel[k] - 2);
                if (sign8(sprite_z[k])) {
                    sprite_z[k] = 0;
                    sprite_z_vel[k] = 32;
                    Sprite_ApplySpeedTowardsLink(k, 16);
                    Misc.SpriteSfx_QueueSfx2WithPan(k, 0x21);
                }
            }
            break;
        }
    }

    static void Vitreous_Animate(int k, byte a) {
        ReadOnlySpan<sbyte> kGfx = [2, 1];
        if (a == 0x40 || a == 0x41 || a == 0x42)
            Sprite_SpawnLightning(k);
        sprite_graphics[k] = 0;
        var pair = Sprite_IsRightOfLink(k);
        if ((byte)(pair.b + 16) >= 32)
            sprite_graphics[k] = (byte)kGfx[pair.a];
    }

    static void Vitreous_SetMinionsForth(int k) {
        ReadOnlySpan<byte> kWhich = [5, 6, 7, 8, 9, 10, 11, 12, 13, 5, 6, 7, 8, 9, 10, 11];
        if ((++sprite_subtype2[k] & 63) == 0) {
            int j = kWhich[FightDraws.Draw(FightDraws.Vitreous) & 15];
            if (sprite_ai_state[j] == 0) {
                sprite_ai_state[j] = 1;
                sound_effect_1 = 0x15;
            } else {
                sprite_subtype2[k]--;
            }
        }
    }

    static void Sprite_SpawnLightning(int k) {
        ReadOnlySpan<sbyte> kX = [-8, 8, 8, -8, 8, -8, -8, 8];
        int j = Sprite_SpawnDynamically(k, 0xBF, out var info);
        if (j >= 0) {
            sound_effect_2 = 0x26;
            Sprite_SetSpawnedCoordinates(j, ref info);
            int i = FightDraws.Draw(FightDraws.Vitreous) & 7;
            sprite_A[j] = (byte)i;
            int t = info.r0_x + (ushort)kX[i];
            Sprite_SetX(j, (ushort)(info.r0_x + kX[i]));
            sprite_y_lo[j] = (byte)(info.r2_y + 12 + (t >> 16));
            sprite_delay_main[j] = 2;
            intro_times_pal_flash = 32;
        }
    }

    static readonly DrawMultipleData[] kVitreous_Dmd = {
        new(-8, -8, 0x01c0, 2), new(8, -8, 0x41c0, 2), new(-8, 8, 0x01e0, 2), new(8, 8, 0x41e0, 2),
        new(-8, -8, 0x01c8, 2), new(8, -8, 0x01ca, 2), new(-8, 8, 0x01e8, 2), new(8, 8, 0x01ea, 2),
        new(-8, -8, 0x41ca, 2), new(8, -8, 0x41c8, 2), new(-8, 8, 0x41ea, 2), new(8, 8, 0x41e8, 2),
        new(-8, -8, 0x01c2, 2), new(8, -8, 0x41c2, 2), new(-8, 8, 0x01e2, 2), new(8, 8, 0x41e2, 2),
        new(-8, -8, 0x01c4, 2), new(8, -8, 0x41c4, 2), new(-8, 8, 0x01e4, 2), new(8, 8, 0x41e4, 2),
        new(-7, -7, 0x01c4, 2), new(7, -7, 0x41c4, 2), new(-7, 7, 0x01e4, 2), new(7, 7, 0x41e4, 2),
    };
    static void Vitreous_Draw(int k) {  // 9de716
        if (sprite_ai_state[k] == 2 && sprite_state[k] == 9) {
            oam_cur_ptr = 0x800; oam_ext_cur_ptr = 0xa20;
        }
        Sprite_DrawMultiple(k, kVitreous_Dmd, sprite_graphics[k] * 4, 4);
        if (sprite_ai_state[k] == 2) {
            sprite_obj_prio[k] &= unchecked((byte)~0xe);
            Sprite_DrawLargeShadow2(k);
        }
    }

    static void Sprite_BE_VitreousEye(int k) {
        ReadOnlySpan<sbyte> kDx = [1, 0, -1, 0];
        ReadOnlySpan<sbyte> kDy = [0, 1, 0, -1];
        int j = sprite_subtype2[k] >> 4 & 3;
        cur_sprite_x = (ushort)(cur_sprite_x + kDx[j]);
        cur_sprite_y = (ushort)(cur_sprite_y + kDy[j]);
        SpriteDraw_SingleLarge(k);
        if (Sprite_ReturnIfInactive(k)) return;
        sprite_subtype2[k]++;
        if (sprite_graphics[k] != 0) return;
        Sprite_CheckDamageFromLink(k);
        Sprite_CheckDamageToLink(k);
        if (sprite_F[k] == 14) sprite_F[k] = 5;
        switch (sprite_ai_state[k]) {
        case 0:
            sprite_G[k] = (byte)link_x_coord;
            sprite_head_dir[k] = (byte)(link_x_coord >> 8);
            sprite_anim_clock[k] = (byte)link_y_coord;
            sprite_subtype[k] = (byte)(link_y_coord >> 8);
            break;
        case 1:
            if (Sprite_ReturnIfRecoiling(k)) return;
            if (((k ^ frame_counter) & 1) == 0) {
                ushort x = (ushort)(sprite_head_dir[k] << 8 | sprite_G[k]);
                ushort y = (ushort)(sprite_subtype[k] << 8 | sprite_anim_clock[k]);
                var pt = Sprite_ProjectSpeedTowardsLocation(k, x, y, 16);
                sprite_x_vel[k] = pt.x;
                sprite_y_vel[k] = pt.y;
            }
            Sprite_MoveXY(k);
            if ((byte)(sprite_G[k] - sprite_x_lo[k] + 4) < 8 && (byte)(sprite_anim_clock[k] - sprite_y_lo[k] + 4) < 8)
                sprite_ai_state[k] = 2;
            break;
        case 2:
            if (Sprite_ReturnIfRecoiling(k)) return;
            if (((k ^ frame_counter) & 1) == 0) {
                ushort x = (ushort)(sprite_A[k] | sprite_B[k] << 8);
                ushort y = (ushort)(sprite_C[k] | sprite_D[k] << 8);
                var pt = Sprite_ProjectSpeedTowardsLocation(k, x, y, 16);
                sprite_x_vel[k] = pt.x;
                sprite_y_vel[k] = pt.y;
            }
            Sprite_MoveXY(k);
            if ((byte)(sprite_A[k] - sprite_x_lo[k] + 4) < 8 && (byte)(sprite_C[k] - sprite_y_lo[k] + 4) < 8) {
                sprite_x_lo[k] = sprite_A[k];
                sprite_x_hi[k] = sprite_B[k];
                sprite_y_lo[k] = sprite_C[k];
                sprite_y_hi[k] = sprite_D[k];
                sprite_ai_state[k] = 0;
            }
            break;
        }
    }

    // -----------------------------------------------------------------------
    //  Lightning
    // -----------------------------------------------------------------------

    static void Sprite_BF_Lightning(int k) {
        ReadOnlySpan<byte> kGfx = [0, 1, 2, 3, 0, 1, 2, 3];
        ReadOnlySpan<byte> kOamFlags = [0, 0, 0, 0, 0x40, 0x40, 0x40, 0x40];
        int j = sprite_A[k];
        sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & 0xb1 | kOamFlags[j] | frame_counter << 1 & 14);
        sprite_graphics[k] = (byte)(kGfx[j] + (Ram.g_ram[0x48E] == 0x20 ? 4 : 0)); // BYTE(dungeon_room_index2)
        SpriteDraw_SingleLarge(k);
        if (Sprite_ReturnIfInactive(k)) return;
        if (sprite_delay_main[k] != 0) return;
        Lightning_SpawnGarnish(k);
        sprite_delay_main[k] = 2;
        Sprite_SetY(k, (ushort)(Sprite_GetY(k) + 16));
        if ((byte)(sprite_y_lo[k] - BG2VOFS_copy2) >= 0xd0) { sprite_state[k] = 0; return; }
        ReadOnlySpan<sbyte> kXoff = [
            -15, 0, 0, -15, 0, -15, -15, 0, -15, 0, 0, -15, 0, -15, -15, 0,
            0, 15, 15, 0, 15, 0, 0, 15, 0, 15, 15, 0, 15, 0, 0, 15,
            0, 15, 15, 0, 15, 0, 0, 15, 0, 15, 15, 0, 15, 0, 0, 15,
            -15, 0, 0, -15, 0, -15, -15, 0, -15, 0, 0, -15, 0, -15, -15, 0
        ];
        int rr = FightDraws.Draw(FightDraws.Helmasaur) & 7;
        Sprite_SetX(k, (ushort)(Sprite_GetX(k) + kXoff[sprite_A[k] * 8 + rr]));
        sprite_A[k] = (byte)rr;
    }

    static void Lightning_SpawnGarnish(int k) {
        int j = GarnishAllocOverwriteOld();
        garnish_type[j] = 9;
        garnish_active = 9;
        garnish_sprite[j] = sprite_A[k];
        garnish_x_lo[j] = sprite_x_lo[k];
        garnish_x_hi[j] = sprite_x_hi[k];
        int y = Sprite_GetY(k) + 16;
        garnish_y_lo[j] = (byte)y;
        garnish_y_hi[j] = (byte)(y >> 8);
        garnish_countdown[j] = 32;
    }
    static void Sprite_92_HelmasaurKing(int k) {  // 9e8039
        int t, j;

        if (sign8(sprite_C[k])) {
            if (sprite_delay_main[k] == 1)
                sprite_state[k] = 0;
            SpriteDraw_SingleLarge(k);
            if (Sprite_ReturnIfInactive(k))
                return;
            if ((frame_counter & 7 | sprite_delay_aux1[k]) == 0)
                sprite_oam_flags[k] ^= 0x40;
            Sprite_MoveXYZ(k);
            sprite_z_vel[k] -= 2;
            if (sign8(sprite_z[k])) {
                sprite_z[k] = 0;
                sprite_delay_main[k] = 12;
                sprite_z_vel[k] = 24;
                sprite_graphics[k] = 6;
            }
            return;
        }
        if (sprite_C[k] < 3) {
            sprite_obj_prio[k] &= unchecked((byte)~0xE);
            sprite_flags[k] = 0xA;
        } else {
            sprite_flags4[k] = 0x1F;
            sprite_flags[k] = 2;
        }
        HelmasaurKing_Draw(k);
        if (sprite_state[k] == 6) {
            t = sprite_delay_main[k];
            if (t == 0) {
                sprite_state[k] = 4;
                sprite_A[k] = 0;
                sprite_delay_main[k] = 224;
                return;
            }
            sprite_hit_timer[k] = (byte)(t | 240);
            if (t < 128 && (t & 7) == 0 && (j = overlord_gen2[3]) != 0x10) {
                overlord_gen2[3]++;
                cur_sprite_x = (ushort)(Sprite_GetX(k) + (sbyte)overlord_x_lo[5 + j]);
                cur_sprite_y = (ushort)(Sprite_GetY(k) + (sbyte)overlord_y_lo[5 + j]);
                Sprite_MakeBossExplosion(k);
            }
            return;
        }

        if (Sprite_ReturnIfInactive(k))
            return;
        t = kHelmasaurKing_Tab1[Math.Min(sprite_health[k] >> 2, kHelmasaurKing_Tab1.Length - 1)];   // (a mod may give him more health than the 48 the table is for)
        sprite_C[k] = (byte)t;
        if (t == 3) {
            if (t != sprite_E[k]) {
                sprite_hit_timer[k] = 0;
                HelmasaurKing_ExplodeMask(k);
            }
        } else {
            if (t != sprite_E[k])
                HelmasaurKing_ChipAwayAtMask(k);
        }
        sprite_E[k] = sprite_C[k];
        Sprite_CheckDamageFromLink(k);
        HelmasaurKing_SwingTail(k);
        HelmasaurKing_AttemptDamage(k);
        HelmasaurKing_CheckMaskDamageFromHammer(k);
        if (sprite_delay_aux1[k] == 0) {
            if (sprite_delay_aux2[k] != 0) {
                if (sprite_delay_aux2[k] == 0x40) {
                    HelmasaurKing_SpitFireball(k);
                    if (sprite_C[k] >= 3) {
                        // anim_clk:
                        if (sprite_anim_clock[k] == 0) {
                            sprite_anim_clock[k]++;
                            sprite_delay_aux3[k] = 32;
                        }
                    }
                }
                return;
            }
        } else {
            if (sprite_delay_aux1[k] == 96) {
                // goto anim_clk
                if (sprite_anim_clock[k] == 0) {
                    sprite_anim_clock[k]++;
                    sprite_delay_aux3[k] = 32;
                }
            }
            return;
        }
        switch (sprite_ai_state[k]) {
        case 0:
            if ((sprite_hit_timer[k] != 0 || sprite_delay_main[k] == 0) && !HelmasaurKing_MaybeFireball(k)) {
                j = FightDraws.Draw(FightDraws.Helmasaur) & 7;
                sprite_x_vel[k] = (byte)kHelmasaurKing_Xvel0[j];
                sprite_y_vel[k] = (byte)kHelmasaurKing_Yvel0[j];
                sprite_delay_main[k] = 64;
                if (sprite_C[k] >= 3) {
                    sprite_x_vel[k] <<= 1;
                    sprite_y_vel[k] <<= 1;
                    sprite_delay_main[k] >>= 1;
                }
                sprite_ai_state[k]++;
            }
            break;
        case 1:
            HelmasaurKing_HandleMovement(k);
            if (sprite_delay_main[k] == 0) {
                sprite_delay_main[k] = 32;
                sprite_ai_state[k]++;
            }
            break;
        case 2:
            if ((sprite_hit_timer[k] != 0 || sprite_delay_main[k] == 0) && !HelmasaurKing_MaybeFireball(k)) {
                sprite_delay_main[k] = 64;
                if (sprite_E[k] >= 3)
                    sprite_delay_main[k] >>= 1;
                sprite_x_vel[k] = (byte)-sprite_x_vel[k];
                sprite_y_vel[k] = (byte)-sprite_y_vel[k];
                sprite_ai_state[k]++;
            }
            break;
        case 3:
            HelmasaurKing_HandleMovement(k);
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k] = 0;
                sprite_delay_main[k] = 64;
            }
            break;
        }
    }

    static bool HelmasaurKing_MaybeFireball(int k) {  // 9e8253
        if (++sprite_subtype[k] != 4)
            return false;
        sprite_subtype[k] = 0;
        if ((FightDraws.Draw(FightDraws.Helmasaur) & 1) != 0) {
            sprite_delay_aux2[k] = 127;
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x2a);
        } else {
            sprite_delay_aux1[k] = 160;
        }
        return true;
    }

    static void HelmasaurKing_HandleMovement(int k) {
        int n = 1 + ((frame_counter & 3) == 0 ? 1 : 0) + (sprite_C[k] >= 3 ? 1 : 0);
        do {
            if ((++sprite_subtype2[k] & 15) == 0) sound_effect_1 = 0x21;
        } while (--n > 0);
        Sprite_MoveXY(k);
    }

    static void HelmasaurKing_SwingTail(int k) {  // 9e82a0
        overlord_x_lo[4]++;
        HelmasaurKing_Reinitialize(k);
        byte mask = (byte)(sprite_anim_clock[k] != 0 ? 0 : 1);
        if ((frame_counter & mask) == 0) {
            int j = sprite_D[k] & 1;
            overlord_gen2[0] += (byte)(j != 0 ? -1 : 1);
            if (overlord_gen2[0] == (byte)kFluteBoyAnimal_Xvel[j])
                sprite_D[k]++;
            ushort w = (ushort)((overlord_gen1[5] | overlord_gen1[6] << 8) + (sbyte)overlord_gen2[0]);  // WORD(overlord_gen1[5])
            overlord_gen1[5] = (byte)w; overlord_gen1[6] = (byte)(w >> 8);
        }
        if (sprite_anim_clock[k] == 0)
            return;
        if (overlord_gen2[0] == 0)
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x6);

        if (sprite_anim_clock[k] == 2) {
            int j = sprite_head_dir[k];
            ushort w = (ushort)((overlord_gen2[1] | overlord_gen2[2] << 8) + (j != 0 ? -4 : 4));  // WORD(overlord_gen2[1])
            overlord_gen2[1] = (byte)w; overlord_gen2[2] = (byte)(w >> 8);
            if (overlord_gen2[1] == (byte)(j != 0 ? -124 : 124))
                sprite_anim_clock[k] = 3;
            overlord_gen1[7] += 3;
        } else if (sprite_anim_clock[k] == 3) {
            int j = sprite_head_dir[k] ^ 1;
            ushort w = (ushort)((overlord_gen2[1] | overlord_gen2[2] << 8) + (j != 0 ? -4 : 4));  // WORD(overlord_gen2[1])
            overlord_gen2[1] = (byte)w; overlord_gen2[2] = (byte)(w >> 8);
            if (overlord_gen2[1] == 0)
                sprite_anim_clock[k] = 0;
            overlord_gen1[7] -= 3;
        } else {
            if ((overlord_gen2[0] | sprite_delay_aux3[k]) == 0) {
                sprite_head_dir[k] = (byte)(overlord_gen1[6] & 1);
                byte dir = (byte)(Sprite_IsRightOfLink(k).a ^ 1);
                if (dir == sprite_head_dir[k]) {
                    sprite_anim_clock[k] = 2;
                    sound_effect_2 = (byte)(Misc.Sprite_CalculateSfxPan(k) | 0x26);
                }
            }
        }
    }

    static void HelmasaurKing_ChipAwayAtMask(int k) {  // 9e847e
        tmp_counter = (byte)(sprite_C[k] + 7);
        HelmasaurKing_SpawnMaskDebris(k);
        Misc.SpriteSfx_QueueSfx2WithPan(k, 0x1f);
    }

    static void HelmasaurKing_ExplodeMask(int k) {  // 9e848c
        for (int j = 1; j < 16; j++)
            if (j != k)   // (the game's own is always 0; a mod's or a shuffled one may be any)
                sprite_state[j] = 0;
        tmp_counter = 7;
        do {
            HelmasaurKing_SpawnMaskDebris(k);
        } while (!sign8(--tmp_counter));
        Misc.SpriteSfx_QueueSfx2WithPan(k, 0x1f);
    }

    static readonly sbyte[] kHelmasaurKing_Mask_X = {-16, 0, 16, -16, 0, 16, -8, 8, -16, 16};
    static readonly sbyte[] kHelmasaurKing_Mask_Y = {24, 27, 24, 24, 27, 24, 27, 27, 24, 24};
    static readonly sbyte[] kHelmasaurKing_Mask_Z = {29, 32, 29, 13, 16, 13, 0, 0, 13, 13};
    static readonly sbyte[] kHelmasaurKing_Mask_Xvel = {-16, -4, 14, -12, 4, 18, -2, 2, -12, 18};
    static readonly sbyte[] kHelmasaurKing_Mask_Yvel = {-8, -4, -6, 4, 2, 7, 6, 8, 4, 7};
    static readonly sbyte[] kHelmasaurKing_Mask_Zvel = {32, 40, 36, 37, 39, 34, 30, 33, 37, 34};
    static readonly byte[] kHelmasaurKing_Mask_OamFlags = {0, 0, 0x40, 0, 0, 0x40, 0, 0x40, 0, 0x40};
    static readonly byte[] kHelmasaurKing_Mask_Gfx = {0, 1, 0, 2, 3, 2, 4, 4, 5, 5};
    static void HelmasaurKing_SpawnMaskDebris(int k) {  // 9e84aa
        int j = Sprite_SpawnDynamically(k, 0x92, out SpriteSpawnInfo info);
        if (j >= 0) {
            int i = tmp_counter;
            Sprite_SetX(j, (ushort)(info.r0_x + kHelmasaurKing_Mask_X[i]));
            Sprite_SetY(j, (ushort)(info.r2_y + kHelmasaurKing_Mask_Y[i]));
            sprite_z[j] = (byte)kHelmasaurKing_Mask_Z[i];
            sprite_x_vel[j] = (byte)kHelmasaurKing_Mask_Xvel[i];
            sprite_y_vel[j] = (byte)kHelmasaurKing_Mask_Yvel[i];
            sprite_z_vel[j] = (byte)kHelmasaurKing_Mask_Zvel[i];
            sprite_oam_flags[j] = (byte)(kHelmasaurKing_Mask_OamFlags[i] | 13);
            sprite_graphics[j] = kHelmasaurKing_Mask_Gfx[i];
            sprite_C[j] = 128;
            sprite_flags2[j] = 0;
            sprite_delay_aux1[j] = 12;
            sprite_ignore_projectile[j] = 12;
            sprite_subtype[j] = tmp_counter;
        }
    }

    static void HelmasaurKing_SpitFireball(int k) {  // 9e8517
        int j = Sprite_SpawnDynamically(k, 0x70, out SpriteSpawnInfo info);
        if (j >= 0) {
            Sprite_SetSpawnedCoordinates(j, ref info);
            Sprite_SetY(j, (ushort)(info.r2_y + 28));
            sprite_delay_main[j] = 32;
            sprite_ignore_projectile[j] = 32;
        }
    }

    static void HelmasaurKing_CheckMaskDamageFromHammer(int k) {
        if (sprite_C[k] >= 3 || (link_item_in_hand & 10) == 0 || player_oam_y_offset == 0x80)
            return;
        SpriteHitBox hb = default;
        Sprite.Player_SetupActionHitBox(ref hb);
        byte bak = sprite_y_lo[k];
        sprite_y_lo[k] = (byte)(sprite_y_lo[k] + 8);
        Sprite.Sprite_SetupHitBox(k, ref hb);
        sprite_y_lo[k] = bak;
        if (Sprite.CheckIfHitBoxesOverlap(ref hb)) {
            sprite_health[k]--;
            sound_effect_2 = 0x21;
            SpriteAim.End();   // port: mods, away from Link
            var pt = Sprite_ProjectSpeedTowardsLink(k, 0x30);
            link_actual_vel_y = (byte)pt.y;
            link_actual_vel_x = (byte)pt.x;
            link_incapacitated_timer = 8;
            if (repulsespark_timer == 0) {
                repulsespark_x_lo = (byte)pt.y;
                repulsespark_y_lo = (byte)pt.x;
                repulsespark_timer = 5;
            }
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x5);
        }
    }

    static void HelmasaurKing_AttemptDamage(int k) {
        if ((frame_counter & 7) == 0 &&
            (ushort)(SpriteAim.LinkX - cur_sprite_x + 36) < 72 &&
            (ushort)(SpriteAim.LinkY - cur_sprite_y + 40) < 64)
            Sprite_AttemptDamageToLinkPlusRecoil(k);
    }

    static void HelmasaurKing_Draw(int k) {
        oam_cur_ptr = 0x89c;
        oam_ext_cur_ptr = 0xa47;
        var info = new Sprite.PrepOamCoordsRet();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info)) return;
        KingHelmasaur_OperateTail(k, ref info);
        SpriteDraw_KingHelmasaur_Eyes(k, ref info);
        KingHelmasaurMask(k, ref info);
        SpriteDraw_KingHelmasaur_Body(k, ref info);
        SpriteDraw_KingHelmasaur_Legs(k, ref info);
        SpriteDraw_KingHelmasaur_Mouth(k, ref info);
    }

    static readonly sbyte[] kHelmasaurKing_DrawB_X = { -3, 11 };
    static readonly byte[] kHelmasaurKing_DrawB_Char = { 0xce, 0xcf, 0xde, 0xde, 0xde, 0xde, 0xcf, 0xce };
    static readonly byte[] kHelmasaurKing_DrawB_Flags = { 0x3b, 0x7b };
    static void SpriteDraw_KingHelmasaur_Eyes(int k, ref PrepOamCoordsRet info)  // 9e856b
    {
        oam_cur_ptr += 0x40;
        oam_ext_cur_ptr += 0x10;
        int oam = Oam.GetOamCurPtr();
        for (int i = 1; i >= 0; i--, oam += 4)
        {
            int j = overlord_x_lo[4] >> 2 & 7;
            Oam.SetOamPlain(oam, (byte)(info.x + kHelmasaurKing_DrawB_X[i]), (byte)(info.y + 0x14), kHelmasaurKing_DrawB_Char[j], kHelmasaurKing_DrawB_Flags[i], 0);
        }
        if (submodule_index != 0)
            Sprite_CorrectOamEntries(k, 1, 0);
    }

    static readonly DrawMultipleData[] kHelmasaurKing_DrawC_Dmd = {
        new(-16, -5, 0x0dae, 2), new(  0, -5, 0x0dc0, 2), new( 16, -5, 0x4dae, 2),
        new(-16, 11, 0x0dc2, 2), new(  0, 11, 0x0dc4, 2), new( 16, 11, 0x4dc2, 2),
        new( -8, 27, 0x0dc6, 2), new(  8, 27, 0x4dc6, 2),
        new(-16, -5, 0x0dae, 2), new(  0, -5, 0x0dc0, 2), new( 16, -5, 0x4dae, 2),
        new(-16, 11, 0x0dc8, 2), new(  0, 11, 0x0dc4, 2), new( 16, 11, 0x4dc2, 2),
        new( -8, 27, 0x0dc6, 2), new(  8, 27, 0x4dc6, 2),
        new(-16, -5, 0x0dae, 2), new(  0, -5, 0x0dc0, 2), new( 16, -5, 0x4dae, 2),
        new(-16, 11, 0x0dc8, 2), new(  0, 11, 0x0dc4, 2), new( 16, 11, 0x4dc8, 2),
        new( -8, 27, 0x0dc6, 2), new(  8, 27, 0x4dc6, 2),
    };

    static void KingHelmasaurMask(int k, ref PrepOamCoordsRet info) {
        oam_cur_ptr += 8; oam_ext_cur_ptr += 2;
        if (sprite_C[k] >= 3) return;
        Sprite_DrawMultiple(k, kHelmasaurKing_DrawC_Dmd, sprite_C[k] * 8, 8, ref info);
        oam_cur_ptr += 0x20; oam_ext_cur_ptr += 8;
        if (sprite_delay_aux4[k] != 0) return;
        for (int i = 1; i >= 0; i--) {
            if (ancilla_type[i] == 7 && (ancilla_x_vel[i] | ancilla_y_vel[i]) != 0)
                KingHelmasaur_CheckBombDamage(k, i);
        }
    }

    static void KingHelmasaur_CheckBombDamage(int k, int j) {
        SpriteHitBox hb = default;
        Sprite.Sprite_SetupHitBox(k, ref hb);
        int x = (ancilla_x_lo[j] | ancilla_x_hi[j] << 8) - 6;
        int y = (ancilla_y_lo[j] | ancilla_y_hi[j] << 8) - ancilla_z[j];
        hb.r0_xlo = (byte)x; hb.r8_xhi = (byte)(x >> 8);
        hb.r1_ylo = (byte)y; hb.r9_yhi = (byte)(y >> 8);
        hb.r2 = 2;
        hb.r3 = 15;
        if (Sprite.CheckIfHitBoxesOverlap(ref hb)) {
            ancilla_x_vel[j] = (byte)(-(sbyte)ancilla_x_vel[j]);
            ancilla_y_vel[j] = (byte)((sbyte)(-(sbyte)ancilla_y_vel[j]) >> 1);
            sprite_delay_aux4[k] = 32;
            repulsespark_timer = 5;
            repulsespark_x_lo = ancilla_x_lo[j];
            repulsespark_y_lo = (byte)(ancilla_y_lo[j] - ancilla_z[j]);
            sound_effect_1 = 5;
        }
    }

    static readonly DrawMultipleData[] kHelmasaurKing_DrawD_Dmd = {
        new(-24, -32, 0x0b80, 2), new( -8, -32, 0x0b82, 2), new(  8, -32, 0x4b82, 2), new( 24, -32, 0x4b80, 2),
        new(-24, -16, 0x0b84, 2), new( -8, -16, 0x0b86, 2), new(  8, -16, 0x4b86, 2), new( 24, -16, 0x4b84, 2),
        new(-24,   0, 0x0b88, 2), new( -8,   0, 0x0b8a, 2), new(  8,   0, 0x4b8a, 2), new( 24,   0, 0x4b88, 2),
        new(-24,  16, 0x0b8c, 2), new( -8,  16, 0x0b8e, 2), new(  8,  16, 0x4b8e, 2), new( 24,  16, 0x4b8c, 2),
        new( -8,  32, 0x0ba0, 2), new(  8,  32, 0x4ba0, 2),
        new(  0, -40, 0x0bac, 2),
    };

    static void SpriteDraw_KingHelmasaur_Body(int k, ref PrepOamCoordsRet info) {
        Sprite_DrawMultiple(k, kHelmasaurKing_DrawD_Dmd, 0, 19, ref info);
    }

    static readonly sbyte[] kHelmasaurKing_DrawE_X = { -28, -28, 28, 28 };
    static readonly sbyte[] kHelmasaurKing_DrawE_Y = { -28, 4, -28, 4 };
    static readonly byte[] kHelmasaurKing_DrawE_Char = { 0xa2, 0xa6, 0xa2, 0xa6 };
    static readonly byte[] kHelmasaurKing_DrawE_Flags = { 0xb, 0xb, 0x4b, 0x4b };
    static void SpriteDraw_KingHelmasaur_Legs(int k, ref PrepOamCoordsRet info)  // 9e8805
    {
        oam_cur_ptr += 19 * 4;
        oam_ext_cur_ptr += 19;
        int oam = Oam.GetOamCurPtr();
        for (int i = 3; i >= 0; i--, oam += 2 * 4)
        {
            byte x = (byte)(info.x + kHelmasaurKing_DrawE_X[i]);
            byte y = (byte)(info.y + kHelmasaurKing_DrawE_Y[i] + overlord_x_lo[i]);
            byte f = (byte)(kHelmasaurKing_DrawE_Flags[i] ^ info.flags);
            Oam.SetOamPlain(oam + 0 * 4, x, y, kHelmasaurKing_DrawE_Char[i], f, 2);
            Oam.SetOamPlain(oam + 1 * 4, x, (byte)(y + 16), (byte)(kHelmasaurKing_DrawE_Char[i] + 2), f, 2);
        }
        tmp_counter = 0xff;
        if (submodule_index != 0)
        {
            Sprite_CorrectOamEntries(k, 7, 2);
            Sprite_PrepOamCoordOrDoubleRet(k, ref info);
        }
    }

    static readonly byte[] kHelmasaurKing_DrawF_Y = {
        1,  2,  3,  4,  5,  6,  7, 8, 9, 10, 10, 10, 10, 10, 10, 10,
        10, 10, 10, 10, 10, 10, 10, 9, 8,  7,  6,  5,  4,  3,  2,  1,
    };
    static void SpriteDraw_KingHelmasaur_Mouth(int k, ref PrepOamCoordsRet info)  // 9e88bc
    {
        if (sprite_delay_aux2[k] == 0)
            return;
        byte yd = kHelmasaurKing_DrawF_Y[sprite_delay_aux2[k] >> 2];
        Sprite.Oam_AllocateFromRegionB(4);
        int oam = Oam.GetOamCurPtr();
        Oam.SetOamPlain(oam, (byte)info.x, (byte)(info.y + yd + 0x13), 0xaa, (byte)(info.flags ^ 0xb), 2);
    }

    static readonly byte[] kHelmasaurKing_DrawA_Mult = {
        0xff, 0xf0, 0xe0, 0xd0, 0xc0, 0xb0, 0xa0, 0x90, 0x80, 0x70, 0x60, 0x50, 0x40, 0x30, 0x20, 0x10,
        0xff, 0xf8, 0xf0, 0xe8, 0xe0, 0xd8, 0xd0, 0xc8, 0xbc, 0xb0, 0xa0, 0x90, 0x70, 0x40, 0x20, 0x10,
    };
    static readonly byte[] kHelmasaurKing_DrawA_MultB = {
        0xff, 0xf0, 0xe0, 0xd0, 0xc0, 0xb0, 0xa0, 0x90, 0x80, 0x70, 0x60, 0x50, 0x40, 0x30, 0x20, 0x10
    };
    static void KingHelmasaur_OperateTail(int k, ref PrepOamCoordsRet info)  // 9e8920
    {
        for (int i = 0; i < 16; i++)
        {
            int j = i + (sprite_anim_clock[k] != 0 ? 16 : 0);
            ushort rs = (ushort)((overlord_gen1[5] | overlord_gen1[6] << 8) + (overlord_gen2[1] | overlord_gen2[2] << 8));
            byte f = (byte)((rs >> 8) - 1);
            byte r6 = (byte)((byte)(sign8(f) ? -rs : rs) * kHelmasaurKing_DrawA_Mult[j] >> 8);
            ushort angle = (ushort)((rs & 0xff00) | (sign8(f) ? r6 ^ 0xff : r6));
            byte r15 = (byte)(overlord_gen1[7] * kHelmasaurKing_DrawA_MultB[i] >> 8);
            overlord_x_lo[i + 5] = (byte)HelmasaurSin(angle, r15);
            overlord_y_lo[i + 5] = (byte)(HelmasaurSin((ushort)(angle + 0x80), r15) - 40);
        }

        int oam = Oam.GetOamCurPtr();
        bool is_hit = false;
        for (int i = overlord_gen2[3]; i != 16; i++, oam += 4)
        {
            byte x = (byte)(overlord_x_lo[i + 5] + info.x);
            byte y = (byte)(overlord_y_lo[i + 5] + info.y);
            g_ram[oam + 0] = x;
            g_ram[oam + 1] = y;
            g_ram[oam + 2] = (i == overlord_gen2[3]) ? (byte)0xe4 : (byte)0xac;
            g_ram[oam + 3] = (byte)(info.flags ^ 0x1b);

            if (countdown_for_blink == 0 && sprite_anim_clock[k] != 0)
            {
                if ((byte)(SpriteAim.LinkX - BG2HOFS_copy2 - x + 12) < 24 &&
                    (byte)(SpriteAim.LinkY - BG2VOFS_copy2 + 8 - y + 8) < 16)
                {
                    is_hit = true;
                    link_actual_vel_x = 0;
                    link_actual_vel_y = 56;
                }
            }
        }

        if (is_hit && flag_block_link_menu == 0)
            Sprite_AttemptDamageToLinkPlusRecoil(k);
        Sprite_CorrectOamEntries(k, 16, 2);
        Sprite_PrepOamCoordOrDoubleRet(k, ref info);
        tmp_counter = 16;
    }

    // -----------------------------------------------------------------------
    //  Kholdstare / Freezor / Falling Ice / Ostrich / Rabbit / Bird / Zoro
    // -----------------------------------------------------------------------

    static void Sprite_A3_KholdstareShell(int k) {  // 9e9460
        if (Sprite_ReturnIfPaused(k))
            return;
        Sprite_DirectionToFaceLink(k, out PointU8 pt);
        if ((byte)(pt.x + 32) < 64 && (byte)(pt.y + 32) < 64) {
            Sprite_NullifyHookshotDrag();
            Player.Sprite_RepelDash();
        }
        Sprite_CheckDamageFromLink(k);
        if (sprite_ai_state[k] == 0) {
            if (sprite_state[k] == 6) {
                sprite_flags3[k] = 0xc0;
                sprite_ai_state[k] = 1;
                sprite_state[k] = 9;
            } else if (sprite_hit_timer[k] != 0) {
                dung_floor_x_offs = (ushort)((sprite_hit_timer[k] & 2) != 0 ? -1 : 1);
                dung_hdr_collision_2_mirror = 1;
            } else {
                dung_hdr_collision_2_mirror = 0;
            }
        } else if (sprite_ai_state[k]++ != 18) {
            LoadGfx.KholdstareShell_PaletteFiltering();
        } else {
            sprite_state[k] = 0;
            sprite_ai_state[2] = 2;
            sprite_delay_main[2] = 128;
        }
    }

    static readonly sbyte[] kKholdstare_Target_Xvel = {16, 16, -16, -16};
    static readonly sbyte[] kKholdstare_Target_Yvel = {-16, 16, 16, -16};
    static readonly sbyte[] kKholdstare_Triplicate_Tab0 = {32, -32, 0};
    static readonly sbyte[] kKholdstare_Triplicate_Tab1 = {-32, -32, 48};
    static void Sprite_A2_Kholdstare(int k) {  // 9e9518
        int j;

        Kholdstare_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        if (sprite_ai_state[k] < 2) {
            Kholdstare_SpawnPuffCloudGarnish(k);
            if ((frame_counter & 7) == 0)
                sound_effect_1 = 2;
        }
        if (Sprite_ReturnIfRecoiling(k))
            return;

        if (sign8(--sprite_subtype2[k])) {
            sprite_subtype2[k] = 10;
            sprite_graphics[k] = (byte)(sprite_graphics[k] + 1 & 3);
        }

        if ((frame_counter & 3) == 0) {
            ProjectSpeedRet pt = Sprite_ProjectSpeedTowardsLink(k, 31);
            sprite_A[k] = Sprite_ConvertVelocityToAngle(pt.x, pt.y);
        }

        Sprite_MoveXY(k);
        bool check_coll = false;
        switch (sprite_ai_state[k]) {
        case 0:  // Accelerate
            Sprite_CheckDamageToAndFromLink(k);
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k] = 1;
                sprite_delay_main[k] = (byte)((FightDraws.Draw(FightDraws.Kholdstare) & 63) + 32);
                return;
            }
            if (sprite_x_vel[k] - sprite_z_vel[k] != 0)
                sprite_x_vel[k] += (byte)(sign8((byte)(sprite_x_vel[k] - sprite_z_vel[k])) ? 1 : -1);
            if (sprite_y_vel[k] - sprite_z_subpos[k] != 0)
                sprite_y_vel[k] += (byte)(sign8((byte)(sprite_y_vel[k] - sprite_z_subpos[k])) ? 1 : -1);
            check_coll = true;
            break;
        case 1:  // Decelerate
            Sprite_CheckDamageToAndFromLink(k);
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k] = 0;
                sprite_delay_main[k] = (byte)((FightDraws.Draw(FightDraws.Kholdstare) & 63) + 96);
                j = FightDraws.Draw(FightDraws.Kholdstare);
                if ((j & 0x1c) == 0) {
                    ProjectSpeedRet pt = Sprite_ProjectSpeedTowardsLink(k, 24);
                    sprite_z_vel[k] = pt.x;
                    sprite_z_subpos[k] = pt.y;
                } else {
                    sprite_z_vel[k] = (byte)kKholdstare_Target_Xvel[j & 3];
                    sprite_z_subpos[k] = (byte)kKholdstare_Target_Yvel[j & 3];
                }
            } else {
                if (sprite_x_vel[k] != 0)
                    sprite_x_vel[k] += (byte)(sign8(sprite_x_vel[k]) ? 1 : -1);
                if (sprite_y_vel[k] != 0)
                    sprite_y_vel[k] += (byte)(sign8(sprite_y_vel[k]) ? 1 : -1);
                check_coll = true;  // goto check_coll
            }
            break;
        case 2:  // Triplicate
            if (sprite_delay_main[k] == 1) {
                sprite_state[k] = 0;
                sprite_state[k + 1] = 0;
                sprite_state[k + 2] = 0;
                for (int i = 2; i >= 0; i--) {
                    j = Sprite_SpawnDynamicallyEx(k, 0xa2, out SpriteSpawnInfo info, 4);
                    if (j >= 0) {
                        Sprite_SetSpawnedCoordinates(j, ref info);
                        sprite_z_vel[j] = (byte)kKholdstare_Triplicate_Tab0[i];
                        sprite_z_subpos[j] = (byte)kKholdstare_Triplicate_Tab1[i];
                        sprite_delay_main[j] = 32;
                    }
                }
                tmp_counter = 0xff;
            } else {
                sprite_hit_timer[k] |= 0xe0;
            }
            break;
        }
        if (check_coll) {
            j = Sprite_CheckTileCollision(k);
            if ((j & 3) != 0) {
                sprite_x_vel[k] = (byte)-sprite_x_vel[k];
                sprite_z_vel[k] = (byte)-sprite_z_vel[k];
            }
            if ((j & 12) != 0) {
                sprite_y_vel[k] = (byte)-sprite_y_vel[k];
                sprite_z_subpos[k] = (byte)-sprite_z_subpos[k];
            }
        }
    }

    static readonly sbyte[] kNebuleGarnish_XY = {-8, -6, -4, -2, 0, 2, 4, 6};
    static void Kholdstare_SpawnPuffCloudGarnish(int k) {  // 9e96a5
        if (((k ^ frame_counter) & 3) != 0)
            return;
        int j = GarnishAllocLow();
        if (j < 0)
            return;
        garnish_type[j] = 7;
        garnish_active = 7;
        garnish_countdown[j] = 31;
        Garnish_SetX(j, (ushort)(cur_sprite_x + kNebuleGarnish_XY[FightDraws.Draw(FightDraws.Kholdstare) & 7]));
        Garnish_SetY(j, (ushort)(cur_sprite_y + kNebuleGarnish_XY[FightDraws.Draw(FightDraws.Kholdstare) & 7] + 16));
        garnish_floor[j] = 0;
    }

    static readonly DrawMultipleData[] kKholdstare_Dmd = {
        new(-8, -8, 0x0080, 2),
        new( 8, -8, 0x0082, 2),
        new(-8,  8, 0x00a0, 2),
        new( 8,  8, 0x00a2, 2),
        new(-7, -7, 0x0080, 2),
        new( 7, -7, 0x0082, 2),
        new(-7,  7, 0x00a0, 2),
        new( 7,  7, 0x00a2, 2),
        new(-7, -7, 0x0084, 2),
        new( 7, -7, 0x0086, 2),
        new(-7,  7, 0x00a4, 2),
        new( 7,  7, 0x00a6, 2),
        new(-8, -8, 0x0084, 2),
        new( 8, -8, 0x0086, 2),
        new(-8,  8, 0x00a4, 2),
        new( 8,  8, 0x00a6, 2),
    };
    static readonly sbyte[] kKholdstare_Draw_X = {8, 7, 4, 2, 0, -2, -4, -7, -8, -7, -4, -2, 0, 2, 4, 7};
    static readonly sbyte[] kKholdstare_Draw_Y = {0, 2, 4, 7, 8, 7, 4, 2, 0, -2, -4, -7, -8, -7, -4, -2};
    static readonly byte[] kKholdstare_Draw_Char = {0xac, 0xac, 0xaa, 0x8c, 0x8c, 0x8c, 0xaa, 0xac, 0xac, 0xaa, 0xaa, 0x8c, 0x8c, 0x8c, 0xaa, 0xac};
    static readonly byte[] kKholdstare_Draw_Flags = {0x40, 0x40, 0x40, 0, 0, 0, 0, 0, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80, 0xc0, 0xc0};
    static void Kholdstare_Draw(int k) {  // 8dd98f
        PrepOamCoordsRet info = default;
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int j = sprite_A[k];
        Oam.SetOamHelper0(oam, (ushort)(info.x + kKholdstare_Draw_X[j]), (ushort)(info.y + kKholdstare_Draw_Y[j]),
                      kKholdstare_Draw_Char[j], (byte)(kKholdstare_Draw_Flags[j] | info.flags), 2);
        oam_cur_ptr += 4; oam_ext_cur_ptr += 1;
        Sprite_DrawMultiple(k, kKholdstare_Dmd, sprite_graphics[k] * 4, 4, ref info);
    }

    static void Sprite_A4_FallingIce(int k) {  // 9e9710
        if (sprite_C[k] == 0) {
            if (Sprite_ReturnIfInactive(k))
                return;
            if (sprite_state[2] < 9 && sprite_state[3] < 9 && sprite_state[4] < 9)
                sprite_state[k] = 0;
            GenerateIceball(k);
            return;
        }

        sprite_ignore_projectile[k] = 1;
        sprite_obj_prio[k] = 0x30;
        SpriteDraw_SingleLarge(k);
        if (sprite_ai_state[k] == 0)
            sprite_flags3[k] ^= 16;
        if (Sprite_ReturnIfInactive(k))
            return;
        if (sprite_delay_main[k] != 0) {
            if (sprite_delay_main[k] == 1)
                sprite_state[k] = 0;
            sprite_graphics[k] = (byte)((sprite_delay_main[k] >> 3) + 2);
            return;
        }

        Sprite_MoveXY(k);
        bool fall;
        if (sprite_ai_state[k] == 0) {
            fall = true;
        } else {
            Sprite_CheckDamageToLink(k);  // comma operator
            fall = Sprite_CheckTileCollision(k) == 0;
        }
        if (fall) {
            byte old_z = sprite_z[k];
            Sprite_MoveZ(k);
            if (!sign8((byte)(sprite_z_vel[k] + 64)))
                sprite_z_vel[k] -= 3;
            if (!(sign8((byte)(old_z ^ sprite_z[k])) && sign8(sprite_z[k])))
                return;
            sprite_z[k] = 0;
            if (sprite_ai_state[k] == 0) {
                sprite_state[k] = 0;
                IceBall_Split(k);
                return;
            }
        }
        sprite_delay_main[k] = 15;
        sprite_oam_flags[k] = 4;
        if (sound_effect_1 == 0) {
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x1e);
            sprite_graphics[k] = 3;
        }
    }

    static void GenerateIceball(int k) {
        if ((++sprite_subtype2[k] & 127 | sprite_delay_aux1[k]) != 0) return;
        int j = Sprite_SpawnDynamically(k, 0xa4, out var info);
        if (j >= 0) {
            Sprite_SetX(j, link_x_coord);
            Sprite_SetY(j, link_y_coord);
            sprite_z[j] = unchecked((byte)-32);
            sprite_C[j] = unchecked((byte)-32);
            Misc.SpriteSfx_QueueSfx2WithPan(j, 0x20);
        }
    }

    static readonly sbyte[] kFreezor_Xvel = {8, -8, 0, 0};
    static readonly sbyte[] kFreezor_Yvel = {0, 0, 18, -18};
    static readonly byte[] kFreezor_Moving_Gfx = {1, 2, 1, 3};
    static readonly sbyte[] kFreezor_Sparkle_X = {-4, -2, 0, 2, 4, 6, 8, 10};
    static readonly byte[] kFreezor_Melting_Gfx = { 6, 5, 4, 7 };

    static void Sprite_8C_Arrghus(int k)
    {
        sprite_obj_prio[k] |= 0x30;
        Arrghus_Draw(k);
        if (sprite_state[k] != 9 || sprite_z[k] < 96)
        {
            if (Sprite.Sprite_ReturnIfInactive(k))
                return;
        }
        Arrghus_HandlePuffs(k);
        overlord_x_lo[4] = 1;
        if ((sprite_hit_timer[k] & 127) == 2)
        {
            sprite_ai_state[k] = 3;
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x32);
            sprite_subtype2[k] = 0;
            sprite_flags3[k] = 64;
        }
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        Sprite.Sprite_CheckDamageToLink(k);
        if ((sprite_subtype2[k]++ & 3) == 0)
        {
            if (++sprite_G[k] == 9)
                sprite_G[k] = 0;
            sprite_graphics[k] = kArrghus_Gfx[sprite_G[k]];
        }

        byte a = Sprite.Sprite_CheckTileCollision(k);
        if (a != 0)
        {
            if (sprite_ai_state[k] == 5)
            {
                if ((a & 3) != 0)
                    sprite_x_vel[k] = (byte)(-(sbyte)sprite_x_vel[k]);
                else
                    sprite_y_vel[k] = (byte)(-(sbyte)sprite_y_vel[k]);
            }
            else
            {
                Sprite.Sprite_ZeroVelocity_XY(k);
            }
        }

        switch (sprite_ai_state[k])
        {
            case 0: // approach speed
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 1;
                    sprite_delay_main[k] = 48;
                }
                Sprite.Sprite_MoveXY(k);
                Sprite.Sprite_ApproachTargetSpeed(k, sprite_head_dir[k], sprite_D[k]);
                break;
            case 1: // decelerate
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 0;
                    if (!Sprite.Sprite_CheckIfBossScreenIsClear(k))
                    {
                        if (++overlord_x_lo[3] == 4)
                        {
                            overlord_x_lo[3] = 0;
                            sprite_ai_state[k] = 2;
                            sprite_delay_main[k] = 176;
                        }
                        else
                        {
                            sprite_delay_main[k] = (byte)((FightDraws.Draw(FightDraws.Arrghus) & 63) + 48);
                            var pt = Sprite.Sprite_ProjectSpeedTowardsLink(k, (byte)((sprite_delay_main[k] & 3) + 8));
                            sprite_head_dir[k] = pt.x;
                            sprite_D[k] = pt.y;
                        }
                    }
                    else
                    {
                        sprite_ai_state[k] = 3;
                        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x32);
                        sprite_subtype2[k] = 0;
                    }
                }
                else
                {
                    Sprite.Sprite_MoveXY(k);
                    Sprite.Sprite_ApproachTargetSpeed(k, 0, 0);
                }
                break;
            case 2: // case2
                overlord_x_lo[4] = 8;
                if (sprite_delay_main[k] < 32)
                {
                    if (sign8(--overlord_x_lo[2]))
                    {
                        overlord_x_lo[2] = 0;
                        sprite_ai_state[k] = 1;
                        sprite_delay_main[k] = 112;
                    }
                }
                else if (sprite_delay_main[k] < 96)
                {
                    overlord_x_lo[2]++;
                }
                else if (sprite_delay_main[k] == 96)
                {
                    Misc.SpriteSfx_QueueSfx3WithPan(k, 0x26);
                }
                else if ((sprite_delay_main[k] & 0xf) == 0)
                {
                    Misc.SpriteSfx_QueueSfx3WithPan(k, 0x6);
                }
                break;
            case 3: // jump way up
                sprite_z_vel[k] = 120;
                Sprite.Sprite_MoveZ(k);
                if (sprite_z[k] >= 224)
                {
                    sprite_delay_main[k] = 64;
                    sprite_ai_state[k] = 4;
                    sprite_z_vel[k] = 0;
                    sprite_x_lo[k] = (byte)link_x_coord;
                    sprite_y_lo[k] = (byte)link_y_coord;
                }
                break;
            case 4: // swoosh from above
            {
                a = sprite_delay_main[k];
                if (a == 0)
                {
                    sprite_z_vel[k] = 144;
                    byte old_z = sprite_z[k];
                    Sprite.Sprite_MoveZ(k);
                    if (sign8((byte)(old_z ^ sprite_z[k])) && sign8(sprite_z[k]))
                    {
                        sprite_z[k] = 0;
                        Sprite.Sprite_SpawnBigSplash(k);
                        sprite_ai_state[k] = 5;
                        sprite_delay_main[k] = 32;
                        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x3);
                        sprite_x_vel[k] = 32;
                        sprite_y_vel[k] = 32;
                    }
                }
                if (a == 1)
                    Misc.SpriteSfx_QueueSfx2WithPan(k, 0x20);
                break;
            }
            case 5: // swim frantically
                if (sprite_delay_main[k] == 0)
                {
                    sprite_flags3[k] = 0;
                    Sprite.Sprite_MoveXY(k);
                    Sprite.Sprite_CheckDamageFromLink(k);
                    if ((frame_counter & 7) == 0)
                    {
                        Misc.SpriteSfx_QueueSfx2WithPan(k, 0x28);
                        int j = Sprite.GarnishAllocLimit(sign8(sprite_y_vel[k]) ? 29 : 14);
                        if (j >= 0)
                        {
                            garnish_type[j] = 21;
                            garnish_active = 21;
                            garnish_x_lo[j] = sprite_x_lo[k];
                            garnish_x_hi[j] = sprite_x_hi[k];
                            garnish_y_lo[j] = (byte)(sprite_y_lo[k] + 24);
                            garnish_y_hi[j] = sprite_y_hi[k];
                            garnish_countdown[j] = 15;
                        }
                    }
                }
                break;
        }
    }

    static readonly DrawMultipleData[] kArrghus_Dmd = {
        new(-8, -4, 0x0080, 2),
        new( 8, -4, 0x4080, 2),
        new(-8, 12, 0x00a0, 2),
        new( 8, 12, 0x40a0, 2),
        new( 0, 24, 0x00a8, 2),
    };
    static void Arrghus_Draw(int k)  // 9eb840
    {
        Sprite_DrawMultiple(k, kArrghus_Dmd, 0, 5);
        int oam = Oam.GetOamCurPtr();
        byte chr = (byte)(sprite_graphics[k] * 2);
        for (int i = 0; i < 4; i++)
            g_ram[oam + i * 4 + 2] += chr;
        if (sprite_ai_state[k] == 5)
            g_ram[oam + 4 * 4 + 1] = 0xf0;
        if ((sprite_subtype2[k] & 8) != 0)
            g_ram[oam + 4 * 4 + 3] |= 0x40;

        if (sprite_ai_state[k] != 5) {
            oam_cur_ptr += 4; oam_ext_cur_ptr += 1;
            if (sprite_z[k] < 0xa0) {
                byte bak = sprite_oam_flags[k];
                sprite_oam_flags[k] &= unchecked((byte)~1);
                SpriteDraw_BigShadow(k, 0);
                sprite_oam_flags[k] = bak;
            }
        } else {
            Sprite_DrawLargeWaterTurbulence(k);
        }
    }

    static readonly ushort[] kArrgi_Tab0 = {0, 0x40, 0x80, 0xc0, 0x100, 0x140, 0x180, 0x1c0, 0, 0x66, 0xcc, 0x132, 0x198};
    static readonly ushort[] kArrgi_Tab1 = {0, 0, 0, 0, 0, 0, 0, 0, 0x1ff, 0x1ff, 0x1ff, 0x1ff, 0x1ff};
    static readonly byte[] kArrgi_Tab2 = {0x14, 0x14, 0x14, 0x14, 0x14, 0x14, 0x14, 0x14, 0xc, 0xc, 0xc, 0xc, 0xc};
    static readonly sbyte[] kArrgi_Tab3 = {
        0, -1, -2, -3, -4, -5, -6, -6, -5, -4, -3, -2, -1,  0, -1, -2,
        -3, -4, -5, -6, -6, -5, -4, -3, -2, -1,  0, -1, -2, -3, -4, -5,
        -6, -6, -5, -4, -3, -2, -1,  0, -1, -2, -3, -4, -5, -6, -6, -5,
        -4, -3, -2, -1,
    };
    static void Arrghus_HandlePuffs(int k)  // 9eb8b4
    {
        WORD_overlord_x_lo_0 = (ushort)(WORD_overlord_x_lo_0 + overlord_x_lo[4]);
        if ((frame_counter & 3) == 0 && ++sprite_A[k] == 13)
            sprite_A[k] = 0;
        if ((frame_counter & 7) == 0 && ++sprite_B[k] == 13)
            sprite_B[k] = 0;
        for (int i = 0; i != 13; i++) {
            ushort r0 = (ushort)((WORD_overlord_x_lo_0 + kArrgi_Tab0[i]) ^ kArrgi_Tab1[i]);
            byte r14 = (byte)(overlord_x_lo[2] + kArrgi_Tab2[i]);

            sbyte sin_val = ArrgiSin((ushort)(r0 + 0x00), (byte)(r14 + kArrgi_Tab3[sprite_A[k] + i]));
            sbyte cos_val = ArrgiSin((ushort)(r0 + 0x80), (byte)(r14 + kArrgi_Tab3[sprite_B[k] + i]));

            int tx = Sprite_GetX(k) + sin_val;
            overlord_x_hi[i] = (byte)tx;
            overlord_y_hi[i] = (byte)(tx >> 8);

            int ty = Sprite_GetY(k) + cos_val - 0x10;
            overlord_gen2[i] = (byte)ty;
            overlord_floor[i] = (byte)(ty >> 8);
        }
        tmp_counter = 13;

        // sprite_main.c:1456 static inline helpers (owned by sprA group; local copies)
        static byte ArrgiMult(ushort a, byte b) {
            if (a >= 256)
                return b;
            int p = a * b;
            return (byte)((p >> 8) + (p >> 7 & 1));
        }
        static sbyte ArrgiSin(ushort a, byte b) {
            byte t = ArrgiMult(kSinusLookupTable[a & 0xff], b);
            return (sbyte)((a & 0x100) != 0 ? (byte)-t : t);
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_8D_Arrghi  (line 22193)
    // -----------------------------------------------------------------------
    static void Sprite_8D_Arrghi(int k)
    {
        ReadOnlySpan<byte> kArrgi_Gfx = [0, 1, 2, 2, 2, 2, 2, 1];
        sprite_obj_prio[k] |= 0x30;
        Sprite.SpriteDraw_SingleLarge(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        sprite_graphics[k] = kArrgi_Gfx[++sprite_subtype2[k] >> 3 & 7];
        if (sprite_B[k] != 0)
        {
            int j = sprite_B[k] - 1;
            if (ancilla_type[j] != 0)
            {
                sprite_x_lo[k] = ancilla_x_lo[j];
                sprite_x_hi[k] = ancilla_x_hi[j];
                sprite_y_lo[k] = ancilla_y_lo[j];
                sprite_y_hi[k] = ancilla_y_hi[j];
                sprite_oam_flags[k] = 5;
                sprite_flags3[k] &= 0xbf;
                return;
            }
            sprite_ai_state[k] = 1;
            sprite_B[k] = 0;
            sprite_delay_main[k] = 32;
        }
        if (sprite_delay_main[k] == 0)
            Sprite.Sprite_CheckDamageToLink(k);
        if (sprite_ai_state[k] == 0)
        {
            sprite_x_lo[k] = overlord_x_lo[k + 7];
            sprite_x_hi[k] = overlord_y_lo[k + 7];
            sprite_y_lo[k] = overlord_gen1[k + 7];
            sprite_y_hi[k] = overlord_gen3[k + 7];
            return;
        }
        Sprite.Sprite_CheckDamageFromLink(k);
        if (((k ^ frame_counter) & 3) == 0)
        {
            ushort x = (ushort)(overlord_y_lo[k + 7] << 8 | overlord_x_lo[k + 7]);
            ushort y = (ushort)(overlord_gen3[k + 7] << 8 | overlord_gen1[k + 7]);
            var pt = Sprite.Sprite_ProjectSpeedTowardsLocation(k, x, y, 4);
            sprite_y_vel[k] = pt.y;
            sprite_x_vel[k] = pt.x;
            if ((byte)(sprite_x_lo[k] - overlord_x_lo[k + 7] + 8) < 16 &&
                (byte)(sprite_y_lo[k] - overlord_gen1[k + 7] + 8) < 16)
            {
                sprite_ai_state[k] = 0;
                sprite_oam_flags[k] = 0xd;
                sprite_flags3[k] |= 0x40;
            }
        }
        Sprite.Sprite_MoveXY(k);
    }

    // -----------------------------------------------------------------------
    // Sprite_89_MothulaBeam  (line 22322)
    // -----------------------------------------------------------------------
    static void Sprite_89_MothulaBeam(int k)
    {
        Sprite.SpriteDraw_SingleLarge(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        Sprite.Sprite_CheckDamageToLink(k);
        if ((frame_counter & 1) == 0)
            sprite_oam_flags[k] ^= 0x80;
        Sprite.Sprite_MoveXY(k);
        if (sprite_delay_main[k] == 0 && Sprite.Sprite_CheckTileCollision(k) != 0)
            sprite_state[k] = 0;
        if (((k ^ frame_counter) & 3) != 0)
            return;
        for (int i = 14; i >= 0; i--)
        {
            if (garnish_type[i] == 0)
            {
                garnish_type[i] = 2;
                garnish_active = 2;
                garnish_x_lo[i] = sprite_x_lo[k];
                garnish_x_hi[i] = sprite_x_hi[k];
                garnish_y_lo[i] = sprite_y_lo[k];
                garnish_y_hi[i] = sprite_y_hi[k];
                garnish_countdown[i] = 16;
                garnish_sprite[i] = (byte)k;
                garnish_floor[i] = sprite_floor[k];
                break;
            }
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_94_Tile (FlyingTile)  (line 22350)
    // -----------------------------------------------------------------------
    static void Sprite_94_Tile(int k)
    {
        sprite_obj_prio[k] = 0x30;
        FlyingTile_Draw(k);
        if (Sprite.Sprite_ReturnIfPaused(k))
            return;
        if (sprite_hit_timer[k] != 0)
            goto lbl_a;
        sprite_ignore_projectile[k] = 1;
        switch (sprite_ai_state[k])
        {
            case 0: // erase tilemap
                Dungeon.Dungeon_UpdateTileMapWithCommonTile(Sprite.Sprite_GetX(k), (sprite_y_lo[k] + 8) & 0xff | (sprite_y_hi[k] << 8), 6);
                sprite_ai_state[k] = 1;
                sprite_delay_main[k] = 128;
                break;
            case 1: // rise up
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 2;
                    sprite_delay_main[k] = 16;
                    Sprite.Sprite_ApplySpeedTowardsLink(k, VersionTables.Byte("kFlyingTile_Speed", 32));
                }
                else
                {
                    if (sprite_delay_main[k] >= 0x40)
                    {
                        sprite_z_vel[k] = 4;
                        Sprite.Sprite_MoveZ(k);
                    }
                    goto lbl_b;
                }
                break;
            case 2: // towards player
                sprite_ignore_projectile[k] = 0;
                if (sprite_delay_main[k] != 0 && (sprite_delay_main[k] & 3) == 0)
                    Sprite.Sprite_ApplySpeedTowardsLink(k, VersionTables.Byte("kFlyingTile_Speed", 32));
                if (!Sprite.Sprite_CheckDamageToAndFromLink(k))
                {
                    Sprite.Sprite_MoveXY(k);
                    cur_sprite_y = (ushort)(cur_sprite_y - sprite_z[k]);
                    if (Sprite.Sprite_CheckTileCollision(k) == 0)
                        goto lbl_b;
                }
                goto lbl_a;
        }
        return;
    lbl_b:
        sprite_graphics[k] = (byte)(++sprite_subtype2[k] >> 2 & 1);
        if (((k ^ frame_counter) & 7) == 0)
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x7);
        return;
    lbl_a:
        Misc.SpriteSfx_QueueSfx2WithPan(k, 0x1f);
        sprite_state[k] = 6;
        sprite_delay_main[k] = 31;
        sprite_type[k] = 0xec;
        sprite_hit_timer[k] = 0;
        sprite_C[k] = 0x80;
    }

    static readonly DrawMultipleData[] kFlyingTile_Dmd =
    {
        new(0, 0, 0x00d3, 0), new(8, 0, 0x40d3, 0), new(0, 8, 0x80d3, 0), new(8, 8, 0xc0d3, 0),
        new(0, 0, 0x00c3, 0), new(8, 0, 0x40c3, 0), new(0, 8, 0x80c3, 0), new(8, 8, 0xc0c3, 0),
    };

    static void FlyingTile_Draw(int k)
    {
        PrepOamCoordsRet info = default;
        Sprite.Sprite_DrawMultiple(k, kFlyingTile_Dmd, sprite_graphics[k] * 4, 4, ref info);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // -----------------------------------------------------------------------
    // Sprite_88_Mothula  (line 22496)
    // -----------------------------------------------------------------------
    static void Sprite_88_Mothula(int k)
    {
        if ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0)
        {
            enemy_damage_data[0x884] = 1;
            enemy_damage_data[0x885] = 1;
        }
        Mothula_Main(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        Mothula_HandleSpikes(k);
    }

    static void Mothula_Main(int k)
    {
        int j;
        Mothula_Draw(k);
        if (sprite_state[k] == 11)
            sprite_ai_state[k] = 0;
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        sprite_flags3[k] = 0;
        if (sprite_delay_aux3[k] != 0)
            sprite_flags3[k] = 64;
        if ((sprite_F[k] & 127) == 6)
        {
            sprite_F[k] = 0;
            sprite_delay_aux3[k] = 32;
            sprite_ai_state[k] = 2;
            sprite_delay_main[k] = 0;
            sprite_G[k] = 64;
        }
        if (Sprite.Sprite_ReturnIfRecoiling(k))
            return;
        switch (sprite_ai_state[k])
        {
            case 0:
                if (sprite_delay_main[k] == 0)
                    sprite_ai_state[k] = 1;
                break;
            case 1:
                sprite_z_vel[k] = 8;
                Sprite.Sprite_MoveZ(k);
                sprite_z_vel[k] = 0;
                if (sprite_z[k] >= 24)
                {
                    sprite_G[k] = 128;
                    sprite_ai_state[k] = 2;
                    sprite_ignore_projectile[k] = 0;
                    sprite_delay_main[k] = 64;
                }
                Mothula_FlapWings(k);
                break;
            case 2: // FlyAbout
                if (sprite_G[k] == 0)
                {
                    sprite_delay_main[k] = 63;
                    sprite_ai_state[k] = 3;
                    return;
                }
                sprite_G[k]--;
                Mothula_FlapWings(k);
                j = sprite_A[k] & 1;
                sprite_z_vel[k] = (byte)(sprite_z_vel[k] + (j != 0 ? -1 : 1));
                if (sprite_z_vel[k] == (byte)(j != 0 ? -16 : 16))
                    sprite_A[k]++;
                if (sprite_delay_main[k] == 0)
                {
                    if (++sprite_C[k] == 7)
                    {
                        sprite_C[k] = 0;
                        Sprite.Sprite_ApplySpeedTowardsLink(k, 32);
                        sprite_delay_main[k] = 128;
                    }
                    else
                    {
                        ReadOnlySpan<sbyte> kMothula_XYvel = [-16, -12, 0, 12, 16, 12, 0, -12, -16, -12];
                        j = FightDraws.Draw(FightDraws.Mothula) & 7;
                        sprite_x_vel[k] = (byte)kMothula_XYvel[j + 2];
                        sprite_y_vel[k] = (byte)kMothula_XYvel[j];
                        sprite_delay_main[k] = (byte)((FightDraws.Draw(FightDraws.Mothula) & 31) + 64);
                    }
                }
                if (sprite_wallcoll[k] == 0)
                    Sprite.Sprite_MoveXY(k);
                Sprite.Sprite_MoveZ(k);
                if (Sprite.Sprite_CheckTileCollision(k) != 0)
                    sprite_delay_main[k] = 0;
                Sprite.Sprite_CheckDamageToAndFromLink(k);
                sprite_subtype2[k] = (byte)(sprite_subtype2[k] + 2);
                break;
            case 3: // FireBeams
                Sprite.Sprite_CheckDamageToAndFromLink(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k]--;
                    sprite_G[k] = (byte)(FightDraws.Draw(FightDraws.Mothula) & 31 | 64);
                }
                else
                {
                    if (sprite_delay_main[k] == 0x20)
                        Mothula_SpawnBeams(k);
                    Mothula_FlapWings(k);
                }
                break;
        }
    }

    static void Mothula_FlapWings(int k)
    {
        ReadOnlySpan<byte> kMothula_FlapWingsGfx = [0, 1, 2, 1];
        int j = ++sprite_subtype2[k] >> 2 & 3;
        if (j == 0)
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x2);
        sprite_graphics[k] = kMothula_FlapWingsGfx[j];
    }

    static void Mothula_SpawnBeams(int k)
    {
        ReadOnlySpan<sbyte> kMothula_Beam_Xvel = [-16, 0, 16];
        ReadOnlySpan<sbyte> kMothula_Beam_Yvel = [24, 32, 24];
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x36);
        for (int i = 2; i >= 0; i--)
        {
            int j = Sprite.Sprite_SpawnDynamically(k, 0x89, out SpriteSpawnInfo info);
            if (j >= 0)
            {
                Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
                sprite_y_lo[j] = (byte)(info.r2_y - info.r4_z + 3);
                sprite_delay_main[j] = 16;
                sprite_ignore_projectile[j] = 16;
                sprite_x_lo[j] = (byte)(info.r0_x + kMothula_Beam_Xvel[i]);
                sprite_x_vel[j] = (byte)kMothula_Beam_Xvel[i];
                sprite_y_vel[j] = (byte)kMothula_Beam_Yvel[i];
                sprite_z[j] = 0;
            }
        }
        tmp_counter = 0xff;
    }

    static void Mothula_HandleSpikes(int k)
    {
        byte[] kMothula_Spike_XLo =
        {
            0x38, 0x48, 0x58, 0x68, 0x88, 0x98, 0xa8, 0xb8, 0xc8, 0xc8, 0xc8, 0xc8, 0xc8, 0xc8, 0xc8, 0xb8,
            0xa8, 0x98, 0x78, 0x68, 0x58, 0x48, 0x38, 0x28, 0x28, 0x28, 0x28, 0x28, 0x28, 0x28,
        };
        byte[] kMothula_Spike_YLo =
        {
            0x38, 0x38, 0x38, 0x38, 0x38, 0x38, 0x38, 0x38, 0x48, 0x58, 0x68, 0x78, 0x98, 0xa8, 0xb8, 0xc8,
            0xc8, 0xc8, 0xc8, 0xc8, 0xc8, 0xc8, 0xc8, 0xb8, 0xa8, 0x98, 0x78, 0x68, 0x58, 0x48,
        };
        byte[] kMothula_Spike_Dir =
        {
            2, 2, 2, 2, 2, 2, 2, 2, 1, 1, 1, 1, 1, 1, 1, 3,
            3, 3, 3, 3, 3, 3, 3, 0, 0, 0, 0, 0, 0, 0,
        };
        if (--sprite_head_dir[k] != 0)
            return;
        sprite_head_dir[k] = 0x40;
        if (GameHost.Enemies.MothulaHasNoSpikes() || ParallelWorlds.Of123 && (byte)dungeon_room_index != 0x29)   // (1E:C094)   // port: a mod's arena without the spikes
            return;
        int j = Sprite.Sprite_SpawnDynamically(k, 0x8a, out SpriteSpawnInfo info);
        if (j < 0)
            return;
        int i = FightDraws.Draw(FightDraws.Mothula) & 0x1f;
        if (i >= 30) i -= 30;
        sprite_A[j] = sprite_x_lo[j] = kMothula_Spike_XLo[i];
        sprite_B[j] = sprite_y_lo[j] = (byte)(kMothula_Spike_YLo[i] - 1);
        sprite_D[j] = kMothula_Spike_Dir[i];
        sprite_E[j] = 1;
        sprite_x_hi[j] = (byte)(byte_7E0FB0 + 1);
        sprite_y_hi[j] = (byte)(byte_7E0FB1 + 1);
        sprite_x_vel[j] = 1;
        Sprite.Sprite_Get16BitCoords(j);
        Sprite.Sprite_CheckTileCollision(j);
        sprite_x_vel[j] = 0;
        sprite_x_lo[j] = sprite_A[j];
        sprite_y_lo[j] = sprite_B[j];
        if (sprite_wallcoll[j] == 0)
        {
            sprite_state[j] = 0;
            sprite_head_dir[k] = 1;
        }
    }

    static readonly DrawMultipleData[] kMothula_Dmd = {
        new(-24, -8, 0x0080, 2),
        new( -8, -8, 0x0082, 2),
        new(  8, -8, 0x4082, 2),
        new( 24, -8, 0x4080, 2),
        new(-24,  8, 0x00a0, 2),
        new( -8,  8, 0x00a2, 2),
        new(  8,  8, 0x40a2, 2),
        new( 24,  8, 0x40a0, 2),
        new(-24, -8, 0x0084, 2),
        new( -8, -8, 0x0086, 2),
        new(  8, -8, 0x4086, 2),
        new( 24, -8, 0x4084, 2),
        new(-24,  8, 0x00a4, 2),
        new( -8,  8, 0x00a6, 2),
        new(  8,  8, 0x40a6, 2),
        new( 24,  8, 0x40a4, 2),
        new( -8, -8, 0x0088, 2),
        new( -8, -8, 0x0088, 2),
        new(  8, -8, 0x4088, 2),
        new(  8, -8, 0x4088, 2),
        new( -8,  8, 0x00a8, 2),
        new( -8,  8, 0x00a8, 2),
        new(  8,  8, 0x40a8, 2),
        new(  8,  8, 0x40a8, 2),
    };
    static readonly sbyte[] kMothula_Draw_X = {
        0,  3, 6, 9, 12, -3, -6, -9, -12,  0,  2, 4, 6, 8, -2, -4,
        -6, -8, 0, 1,  2,  3,  4, -1,  -2, -3, -4,
    };
    static void Mothula_Draw(int k) {  // 9afdb5
        oam_cur_ptr = 0x920;
        oam_ext_cur_ptr = 0xa68;
        PrepOamCoordsRet info = default;
        Sprite_DrawMultiple(k, kMothula_Dmd, sprite_graphics[k] * 8, 8, ref info);
        if (sprite_pause[k] != 0)
            return;
        info.y = (ushort)(info.y + sprite_z[k]);
        int oam = Oam.GetOamCurPtr() + 10 * 4;
        int g = sprite_graphics[k];
        for (int i = 8; i >= 0; i--, oam += 4) {
            Oam.SetOamHelper0(oam, (ushort)(info.x + kMothula_Draw_X[g * 9 + i]), (ushort)(info.y + 16),
                          0x6c, 0x24, 2);
        }
    }

    // (the same code for both, told apart by the room)
    private static int Agahnim_Draws() => FightDraws.Draw(RoomStore.Here == 0x20 ? FightDraws.CastleAgahnim : FightDraws.TowerAgahnim);

    static void Sprite_7A_Agahnim(int k)
    {
        int j;
        byte t;
        Agahnim_Draw(k);
        if (sprite_pause[k] != 0)
        {
            sprite_delay_main[k] = 32;
            sprite_graphics[k] = 0;
            sprite_D[k] = 3;
        }
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (Sprite.Sprite_ReturnIfRecoiling(k)) return;
        sprite_ignore_projectile[k] = 1;
        switch (sprite_ai_state[k])
        {
            case 0:
                sprite_ai_state[k] = kAgahnim_StartState[is_in_dark_world];
                break;
            case 1:
                if (sprite_delay_main[k] == 0)
                {
                    dialogue_message_index = 0x13f;
                    Sprite.Sprite_ShowMessageMinimal();
                    sprite_ai_state[k] = 3;
                    sprite_delay_main[k] = 32;
                }
                break;
            case 2:
                byte_7E0FF8 = 0;
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 255;
                }
                else
                {
                    sprite_graphics[k] = kAgahnim_Gfx0[sprite_delay_main[k] >> 3];
                }
                break;
            case 3:
                j = sprite_delay_main[k];
                if (j == 192)
                    Misc.SpriteSfx_QueueSfx3WithPan(k, 0x27);
                if (j >= 239 || j < 16)
                {
                    LoadGfx.AgahnimWarpShadowFilter(is_in_dark_world != 0 ? k : 2);
                }
                else
                {
                    if (k == 0)
                    {
                        Sprite.Sprite_CheckDamageToAndFromLink(k);
                        sprite_ignore_projectile[k] = 0;
                    }
                }
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 39;
                    return;
                }
                if (sprite_delay_main[k] >= 128)
                {
                    Sprite.Sprite_ApplySpeedTowardsLink(k, 2);
                    sprite_D[k] = kAgahnim_Dir_LUT[((sbyte)sprite_y_vel[k] + 2) * 5 + 2 + (sbyte)sprite_x_vel[k]];
                    Sprite.Sprite_ApplySpeedTowardsLink(k, 32);
                    if (sprite_subtype[k] == 4)
                        sprite_D[k] = 3;
                }
                else if (sprite_delay_main[k] == 112)
                {
                    Agahnim_PerformAttack(k);
                }
                j = sprite_delay_main[k] >> 4;
                sprite_A[k] = kAgahnim_Tab0[j];
                t = kAgahnim_Tab1[j];
                sprite_head_dir[k] = (byte)(t != 0 ? t + kAgahnim_Tab2[sprite_D[k]] : t);
                sprite_graphics[k] = (byte)(kAgahnim_Gfx1[sprite_D[k]] + sprite_A[k]);
                break;
            case 4:
                sprite_ignore_projectile[k] = sprite_delay_main[k];
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k]++;
                    j = sprite_subtype[k] == 4 ? 4 : Agahnim_Draws() & 0xf;
                    sprite_C[k] = kAgahnim_Tab3[j];
                    sprite_E[k] = kAgahnim_Tab4[j];
                    sprite_G[k] = 8;
                }
                else
                {
                    sprite_graphics[k] = kAgahnim_Gfx2[sprite_delay_main[k] >> 3];
                }
                break;
            case 5:
            {
                if ((ushort)(sprite_x_lo[k] - sprite_C[k] + 7) < 14 &&
                    (ushort)(sprite_y_lo[k] - sprite_E[k] + 7) < 14)
                {
                    sprite_x_lo[k] = sprite_C[k];
                    sprite_y_lo[k] = sprite_E[k];
                    sprite_ai_state[k] = 2;
                    sprite_delay_main[k] = 39;
                    return;
                }
                int x = sprite_x_hi[k] << 8 | sprite_C[k];
                int y = sprite_y_hi[k] << 8 | sprite_E[k];
                var pt = Sprite.Sprite_ProjectSpeedTowardsLocation(k, (ushort)x, (ushort)y, (byte)sprite_G[k]);
                sprite_y_vel[k] = (byte)pt.y;
                sprite_x_vel[k] = (byte)pt.x;
                if (sprite_G[k] < 64) sprite_G[k]++;
                Sprite.Sprite_MoveXY(k);
                break;
            }
            case 6:
                if (sprite_delay_main[k] == 0)
                {
                    dialogue_message_index = 0x141;
                    Sprite.Sprite_ShowMessageMinimal();
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 80;
                }
                break;
            case 7:
                if (sprite_anim_clock[k] != 0)
                {
                    if (sprite_delay_main[k] == 0)
                    {
                        sprite_ai_state[k] = 3;
                        sprite_delay_main[k] = 32;
                    }
                    else
                    {
                        sprite_x_vel[k] = (byte)kAgahnim_Tab5[k - 1];
                        sprite_y_vel[k] = (byte)(sprite_y_vel[k] + 2);
                        Sprite.Sprite_MoveXY(k);
                        j = Sprite_Agahnim_ApplyMotionBlur(k);
                        if (j >= 0)
                            sprite_oam_flags[j] = 4;
                    }
                }
                else
                {
                    if (sprite_delay_main[k] == 0)
                    {
                        sprite_ai_state[k] = 3;
                        sprite_delay_main[k] = 32;
                    }
                    else if (sprite_delay_main[k] == 64)
                    {
                        sound_effect_2 = 0x28;
                        tmp_counter = 1;
                        do
                        {
                            j = Sprite.Sprite_SpawnDynamicallyEx(k, 0x7A, out var info2, 2);
                            Sprite.Sprite_SetSpawnedCoordinates(j, ref info2);
                            sprite_flags3[j] = kAgahnim_Tab6[j - 1];
                            sprite_anim_clock[j] = sprite_oam_flags[j] = (byte)(sprite_flags3[j] & 15);
                            sprite_ai_state[j] = sprite_ai_state[k];
                            sprite_delay_main[j] = 32;
                        } while (!sign8((byte)(--tmp_counter)));
                    }
                }
                break;
            case 8:
                flag_block_link_menu = 2;
                sprite_head_dir[k] = 0;
                if (sprite_delay_main[k] >= 64)
                {
                    sprite_hit_timer[k] |= 0xe0;
                }
                else
                {
                    if (sprite_delay_main[k] == 1)
                    {
                        Sprite_SpawnPhantomGanon(k);
                        music_control = 0x1d;
                    }
                    sprite_hit_timer[k] = 0;
                    sprite_graphics[k] = 17;
                }
                break;
            case 9:
            {
                sprite_head_dir[k] = 0;
                int x = Sprite.Sprite_GetX(0), y = Sprite.Sprite_GetY(0);
                if ((ushort)(cur_sprite_x - x + 4) < 8 &&
                    (ushort)(cur_sprite_y - y + 4) < 8)
                    sprite_state[k] = 0;
                var pt = Sprite.Sprite_ProjectSpeedTowardsLocation(k, (ushort)x, (ushort)y, 0x20);
                sprite_y_vel[k] = (byte)pt.y;
                sprite_x_vel[k] = (byte)pt.x;
                Sprite.Sprite_MoveXY(k);
                Sprite_Agahnim_ApplyMotionBlur(k);
                break;
            }
            case 10:
                if (sprite_delay_main[k] == 0)
                {
                    sprite_state[k] = 0;
                    if (GameFaults.Corrected(GameFaults.AgahnimLeavesFollower)) follower_indicator = 0;
                    Sprite.PrepareDungeonExitFromBossFight();
                }
                if (sprite_delay_main[k] < 16)
                {
                    CGADSUB_copy = 0x7f;
                    TM_copy = 6;
                    TS_copy = 0x10;
                    LoadGfx.PaletteFilter_SP5F();
                }
                if (sprite_z_vel[k] != 0xff)
                    sprite_z_vel[k]++;
                j = sprite_z_subpos[k] + sprite_z_vel[k];
                sprite_z_subpos[k] = (byte)j;
                if ((j & 0x100) != 0 && ++sprite_subtype2[k] == 7)
                {
                    sprite_subtype2[k] = 0;
                    Misc.SpriteSfx_QueueSfx2WithPan(k, 0x4);
                }
                sprite_graphics[k] = kAgahnim_Gfx3[sprite_subtype2[k]];
                break;
        }
    }

    static void Agahnim_PerformAttack(int k)
    {
        ReadOnlySpan<sbyte> kAgahnim_X0 = [0, 10, 8, 0, -10, -10];
        ReadOnlySpan<sbyte> kAgahnim_Y0 = [-9, -2, -2, -9, -2, -2];
        if (k == 0)
        {
            sprite_subtype[k]++;
            if (is_in_dark_world != 0)
                sprite_subtype[k] &= 3;
        }
        if (sprite_subtype[k] == 5)
        {
            sprite_subtype[k] = 0;
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x26);
            for (int i = 0; i < 4; i++)
                Sprite_SpawnLightning(k);
        }
        else
        {
            int j = Sprite.Sprite_SpawnDynamically(k, 0x7B, out SpriteSpawnInfo info);
            if (j >= 0)
            {
                Misc.SpriteSfx_QueueSfx3WithPan(k, 0x29);
                int i = sprite_D[k];
                Sprite.Sprite_SetX(j, (ushort)(info.r0_x + kAgahnim_X0[i]));
                Sprite.Sprite_SetY(j, (ushort)(info.r2_y + kAgahnim_Y0[i]));
                sprite_ignore_projectile[j] = sprite_y_hi[j];
                sprite_x_vel[j] = sprite_x_vel[k];
                sprite_y_vel[j] = sprite_y_vel[k];
                if (sprite_subtype[k] >= 2 && (Agahnim_Draws() & 1) == 0)
                {
                    sprite_B[j] = 1;
                    sprite_delay_main[j] = 32;
                }
            }
        }
    }

    static readonly sbyte[] kAgahnim_Draw_X0 = { -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -8, 8, -6, 6, -6, 6, -8, 8, -8, 8, -6, 6, -6, 6, 0, 8, 0, 8, -8, 8, -8, 8 };
    static readonly sbyte[] kAgahnim_Draw_Y0 = {
        -8, -8, 8, 8, -8, -8, 8, 8, -8, -8, 8, 8, -8, -8, 8, 8,
        -8, -8, 8, 8, -8, -8, 8, 8, -8, -8, 8, 8, -8, -8, 8, 8,
        -8, -8, 8, 8, -8, -8, 8, 8, -8, -8, 8, 8, -8, -8, 8, 8,
        -8, -8, 8, 8, -6, -6, 6, 6, -8, -8, 8, 8, -6, -6, 6, 6,
        0, 0, 8, 8, 8, 8, 8, 8,
    };
    static readonly byte[] kAgahnim_Draw_Char0 = {
        0x82, 0x82, 0xa2, 0xa2, 0x80, 0x80, 0xa0, 0xa0, 0x84, 0x84, 0xa4, 0xa4, 0x86, 0x86, 0xa6, 0xa6,
        0x88, 0x8a, 0xa8, 0xaa, 0x8c, 0x8e, 0xac, 0xae, 0xc4, 0xc2, 0xe4, 0xe6, 0xc0, 0xc2, 0xe0, 0xe2,
        0x8a, 0x88, 0xaa, 0xa8, 0x8e, 0x8c, 0xae, 0xac, 0xc2, 0xc4, 0xe6, 0xe4, 0xc2, 0xc0, 0xe2, 0xe0,
        0xec, 0xec, 0xec, 0xec, 0xec, 0xec, 0xec, 0xec, 0xee, 0xee, 0xee, 0xee, 0xee, 0xee, 0xee, 0xee,
        0xdf, 0xdf, 0xdf, 0xdf, 0x40, 0x42, 0x40, 0x42,
    };
    static readonly byte[] kAgahnim_Draw_Flags0 = {
        0, 0x40, 0, 0x40, 0, 0x40, 0, 0x40, 0, 0x40, 0, 0x40, 0, 0x40, 0, 0x40,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40,
        0, 0x40, 0x80, 0xc0, 0, 0x40, 0x80, 0xc0, 0, 0x40, 0x80, 0xc0, 0, 0x40, 0x80, 0xc0,
        0, 0x40, 0x80, 0xc0, 0, 0, 0, 0,
    };
    static readonly sbyte[] kAgahnim_Draw_X1 = {
        -7, 15, -11, 11, -11, 11, -8, 8, -4, 4, 0, 0, -10, -1, -14, -5,
        -14, -5, -12, -7, -10, -7, -10, -10, 16, 8, 12, 4, 12, 4, 10, 6,
        9, 7, 8, 8, -6, -6, -10, -10, -10, -10, -10, -10, -10, -10, -10, -10,
        14, 14, 10, 10, 10, 10, 10, 10, 10, 10, 10, 10, -7, 15, -11, 11,
        -11, 11, -8, 8, -4, 4, 0, 0,
    };
    static readonly sbyte[] kAgahnim_Draw_Y1 = {
        -5, -5, -9, -9, -9, -9, -9, -9, -9, -9, -9, -9, -3, 9, -7, 5,
        -7, 5, -5, 3, -3, 3, -2, -2, -3, 9, -7, 5, -7, 5, -5, 3,
        -3, 3, -2, -2, -3, 9, -7, 5, -7, 5, -5, 3, -3, 3, -2, -2,
        -3, 9, -7, 5, -7, 5, -5, 3, -3, 3, -2, -2, -5, -5, -9, -9,
        -9, -9, -9, -9, -9, -9, -9, -9,
    };
    static readonly byte[] kAgahnim_Draw_Char1 = {
        0xce, 0xcc, 0xc6, 0xc6, 0xc6, 0xc6, 0xce, 0xcc, 0xc6, 0xc6, 0xc6, 0xc6, 0xce, 0xcc, 0xc6, 0xc6,
        0xc6, 0xc6, 0xce, 0xcc, 0xc6, 0xc6, 0xc6, 0xc6, 0xce, 0xcc, 0xc6, 0xc6, 0xc6, 0xc6, 0xce, 0xcc,
        0xc6, 0xc6, 0xc6, 0xc6,
    };
    static readonly byte[] kAgahnim_Draw_Big1 = {
        0, 2, 2, 2, 2, 2, 0, 2, 2, 2, 2, 2, 0, 2, 2, 2,
        2, 2, 0, 2, 2, 2, 2, 2, 0, 2, 2, 2, 2, 2, 0, 2,
        2, 2, 2, 2,
    };

    static void Agahnim_Draw(int k)  // 9ed978
    {
        PrepOamCoordsRet info = default;
        if (Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int g = sprite_graphics[k];
        for (int i = 3; i >= 0; i--, oam += 4)
        {
            int j = g * 4 + i;
            Oam.SetOamPlain(oam, (byte)(info.x + kAgahnim_Draw_X0[j]), (byte)(info.y + kAgahnim_Draw_Y0[j]),
                            kAgahnim_Draw_Char0[j], (byte)(info.flags | kAgahnim_Draw_Flags0[j]),
                            (byte)((j >= 0x40 && j < 0x44) ? 0 : 2));
        }
        if (g < 12)
            Sprite.SpriteDraw_Shadow_custom(k, ref info, 18);
        if (submodule_index != 0)
            Sprite.Sprite_CorrectOamEntries(k, 3, 0xff);

        if (Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;

        if (sprite_D[k] != 0)
            Sprite.Oam_AllocateFromRegionC(8);
        else
            Sprite.Oam_AllocateFromRegionB(8);
        oam = Oam.GetOamCurPtr();

        if (sprite_head_dir[k] == 0)
            return;
        g = sprite_head_dir[k] - 1;
        byte flags = (byte)((((frame_counter >> 1) & 2) + 2) + 0x31);
        for (int i = 1; i >= 0; i--, oam += 4)
        {
            Oam.SetOamPlain(oam, (byte)(info.x + kAgahnim_Draw_X1[g * 2 + i]), (byte)(info.y + kAgahnim_Draw_Y1[g * 2 + i]),
                            kAgahnim_Draw_Char1[g], flags, kAgahnim_Draw_Big1[g]);
        }
    }

    static int Sprite_Agahnim_ApplyMotionBlur(int k)
    {
        if ((frame_counter & 3) != 0) return -1;
        int j = Sprite.Sprite_SpawnDynamically(k, 0xc1, out SpriteSpawnInfo info);
        if (j >= 0)
        {
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_graphics[j] = sprite_graphics[k];
            sprite_delay_main[j] = 32;
            sprite_ignore_projectile[j] = 32;
            sprite_C[j] = 32;
        }
        return j;
    }

    static void Sprite_SpawnPhantomGanon(int k)
    {
        int j = Sprite.Sprite_SpawnDynamically(k, 0xc9, out SpriteSpawnInfo info);
        if (j >= 0)
        {
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_flags2[j] = 2;
            sprite_ignore_projectile[j] = 2;
            sprite_anim_clock[j] = 1;
            sprite_oam_flags[j] = 0;
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_7B_AgahnimBalls - Energy ball projectiles (line 23836)
    // -----------------------------------------------------------------------
    static void Sprite_7B_AgahnimBalls(int k)
    {
        if (sprite_B[k] != 0)
        {
            if (sprite_delay_main[k] != 0)
                Sprite.Sprite_ApplySpeedTowardsLink(k, 32);
            sprite_oam_flags[k] = 5;
        }
        else
        {
            sprite_oam_flags[k] = (byte)((frame_counter >> 1 & 2) + 3);
        }

        if (sprite_ai_state[k] != 0)
        {
            ReadOnlySpan<byte> kEnergyBall_Gfx = [2, 2, 2, 2, 2, 2, 2, 1, 1, 1, 1, 1, 0, 0, 0, 0];
            if (sprite_graphics[k] != 2)
                Sprite.SpriteDraw_SingleLarge(k);
            else
                Sprite.SpriteDraw_SingleSmall(k);
            if (Sprite.Sprite_ReturnIfInactive(k)) return;
            sprite_ignore_projectile[k] = sprite_delay_main[k];
            if (sprite_delay_main[k] == 0)
            {
                sprite_state[k] = 0;
            }
            else if (sprite_delay_main[k] == 6)
            {
                sprite_x_vel[k] = sprite_y_vel[k] = 64;
                Sprite.Sprite_MoveXY(k);
            }
            sprite_graphics[k] = kEnergyBall_Gfx[sprite_delay_main[k]];
            return;
        }
        if (sprite_B[k] != 0)
            SeekerEnergyBall_Draw(k);
        else
            Sprite.SpriteDraw_SingleLarge(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        sprite_subtype2[k]++;
        Sprite.Sprite_MoveXY(k);
        if (Sprite.Sprite_CheckTileCollision(k) != 0)
        {
            sprite_state[k] = 0;
            if (sprite_B[k] != 0)
            {
                Misc.SpriteSfx_QueueSfx3WithPan(k, 0x36);
                CreateSixBlueBalls(k);
                return;
            }
        }
        // Deflection logic: check if Agahnim (slot 0) can be hit
        if (sprite_A[k] != 0 && sprite_ignore_projectile[0] == 0)
        {
            SpriteHitBox hb = default;
            hb.r0_xlo = sprite_x_lo[k];
            hb.r8_xhi = sprite_x_hi[k];
            hb.r2 = hb.r3 = 15;
            hb.r1_ylo = sprite_y_lo[k];
            hb.r9_yhi = sprite_y_hi[k];
            Sprite.Sprite_SetupHitBox(0, ref hb);
            if (Sprite.CheckIfHitBoxesOverlap(ref hb))
            {
                Sprite.Sprite_GiveDamage(0, 16, 0xa0);
                sprite_state[k] = 0;
                sprite_x_recoil[0] = sprite_x_vel[k];
                sprite_y_recoil[0] = sprite_y_vel[k];
            }
        }
        else
        {
            Sprite.Sprite_CheckDamageToLink(k);
            if ((Sprite.Sprite_CheckDamageFromLink(k) & Sprite.kCheckDamageFromPlayer_Carry) != 0)
            {
                if (sprite_B[k] != 0)
                {
                    sprite_state[k] = 0;
                    Misc.SpriteSfx_QueueSfx3WithPan(k, 0x36);
                    CreateSixBlueBalls(k);
                    return;
                }
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x5);
                Misc.SpriteSfx_QueueSfx3WithPan(k, 0x29);
                Sprite.Sprite_ApplySpeedTowardsLink(k, 0x30);
                sprite_x_vel[k] = (byte)(-(sbyte)sprite_x_vel[k]);
                sprite_y_vel[k] = (byte)(-(sbyte)sprite_y_vel[k]);
                sprite_A[k]++;
            }
        }
        // Spawn trail
        if (((k ^ frame_counter) & 3 | sprite_B[k]) != 0) return;
        int jt = Sprite.Sprite_SpawnDynamically(k, 0x7B, out SpriteSpawnInfo infoT);
        if (jt < 0) return;
        Sprite.Sprite_SetSpawnedCoordinates(jt, ref infoT);
        sprite_delay_main[jt] = 15;
        sprite_ai_state[jt] = 15;
        sprite_B[jt] = sprite_B[k];
    }

    static void CreateSixBlueBalls(int k)
    {
        ReadOnlySpan<sbyte> kSplitXVel = [0, 24, 24, 0, -24, -24];
        ReadOnlySpan<sbyte> kSplitYVel = [-32, -16, 16, 32, 16, -16];
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x36);
        tmp_counter = 5;
        do
        {
            int j = Sprite.Sprite_SpawnDynamically(k, 0x55, out SpriteSpawnInfo info);
            if (j >= 0)
            {
                Sprite.Sprite_SetX(j, (ushort)(info.r0_x + 4));
                Sprite.Sprite_SetY(j, (ushort)(info.r2_y + 4));
                sprite_flags3[j] = (byte)((sprite_flags3[j] & ~1) | 0x40);
                sprite_oam_flags[j] = 4;
                sprite_delay_aux1[j] = 4;
                sprite_flags4[j] = 20;
                sprite_C[j] = 20;
                sprite_E[j] = 20;
                sprite_x_vel[j] = (byte)kSplitXVel[tmp_counter];
                sprite_y_vel[j] = (byte)kSplitYVel[tmp_counter];
            }
        } while (!sign8((byte)(--tmp_counter)));
        tmp_counter = 0;
    }

    static void SeekerEnergyBall_Draw(int k)
    {
        DrawMultipleData[] kDmd = {
            new(4, -3, 0x00ce, 0), new(11, 4, 0x00ce, 0),
            new(4, 11, 0x00ce, 0), new(-3, 4, 0x00ce, 0),
            new(-1, -1, 0x00ce, 0), new(9, -1, 0x00ce, 0),
            new(-1, 9, 0x00ce, 0), new(9, 9, 0x00ce, 0),
        };
        int idx = (sprite_subtype2[k] >> 2 & 1) * 4;
        Sprite.Sprite_DrawMultiple(k, kDmd, idx, 4);
    }
}
