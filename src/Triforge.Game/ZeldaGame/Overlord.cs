using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.TypeHelpers;

namespace Triforge.ZeldaGame;

/// <summary>
/// Overlord sprites - factory/spawner sprites that create other sprites.
/// Ported from overlord.c
/// </summary>
public static partial class Overlord
{
    public static ushort Overlord_GetX(int k)
    {
        return (ushort)(Get_overlord_x_lo(k) | (Get_overlord_x_hi(k) << 8));
    }

    public static ushort Overlord_GetY(int k)
    {
        return (ushort)(Get_overlord_y_lo(k) | (Get_overlord_y_hi(k) << 8));
    }

    public static void Overlord_SetX(int k, ushort v)
    {
        Set_overlord_x_lo(k, (byte)v);
        Set_overlord_x_hi(k, (byte)(v >> 8));
    }

    public static void Overlord_SetY(int k, ushort v)
    {
        Set_overlord_y_lo(k, (byte)v);
        Set_overlord_y_hi(k, (byte)(v >> 8));
    }

    private static byte ArmosMult(ushort a, byte b)
    {
        if (a >= 256) return b;
        int p = a * b;
        return (byte)((p >> 8) + (p >> 7 & 1));
    }

    // Sinus lookup table for Armos rotation

    private static sbyte ArmosSin(ushort a, byte b)
    {
        byte t = ArmosMult(SpriteMain.kSinusLookupTable[a & 0xff], b);
        return (sbyte)((a & 0x100) != 0 ? -t : t);
    }

    public static void Overlord_SpawnBoulder()
    {
        if (player_is_indoors != 0 || byte_7E0FFD == 0 || (submodule_index | flag_unk1) != 0 || (++byte_7E0FFE & 63) != 0)
            return;

        if (Sign8((byte)((BG2VOFS_copy2 >> 8) - (sprcoll_y_base >> 8) - 2)))
            return;

        Sprite.SpriteSpawnInfo info = new();
        int j = Sprite.Sprite_SpawnDynamically(0, 0xc2, out info);
        if (j >= 0)
        {
            Sprite.Sprite_SetX(j, (ushort)(BG2HOFS_copy2 + (Misc.GetRandomNumber() & 127) + 64));
            Sprite.Sprite_SetY(j, (ushort)(BG2VOFS_copy2 - 0x30));
            Set_sprite_floor(j, 0);
            Set_sprite_D(j, 0);
            Set_sprite_z(j, 0);
        }
    }

    public static void Overlord_Main()
    {
        Overlord_ExecuteAll();
        Overlord_SpawnBoulder();
    }

    public static void Overlord_ExecuteAll()
    {
        if ((submodule_index | flag_unk1) != 0)
            return;
        for (int i = 7; i >= 0; i--)
        {
            if (Get_overlord_type(i) != 0)
                Overlord_ExecuteSingle(i);
        }
    }

    public static void Overlord_ExecuteSingle(int k)
    {
        int j = Get_overlord_type(k);
        Overlord_CheckIfActive(k);
        switch (j)
        {
            case 1: Overlord01_PositionTarget(k); break;
            case 2: Overlord02_FullRoomCannons(k); break;
            case 3: Overlord03_VerticalCannon(k); break;
            case 4: Overlord_StalfosFactory(k); break;
            case 5: Overlord05_FallingStalfos(k); break;
            case 6: Overlord06_BadSwitchSnake(k); break;
            case 7: Overlord07_MovingFloor(k); break;
            case 8: Overlord08_BlobSpawner(k); break;
            case 9: Overlord09_WallmasterSpawner(k); break;
            case 10: case 11: case 12: case 13: case 14: case 15:
                Overlord0A_FallingSquare(k); break;
            case 16: case 17: case 18: case 19:
                Overlord10_PirogusuSpawner_left(k); break;
            case 20: Overlord14_TileRoom(k); break;
            case 21: Overlord15_WizzrobeSpawner(k); break;
            case 22: Overlord16_ZoroSpawner(k); break;
            case 23: Overlord17_PotTrap(k); break;
            case 24: Overlord18_InvisibleStalfos(k); break;
            case 25: Overlord19_ArmosCoordinator_bounce(k); break;
            case 26: Overlord06_BadSwitchSnake(k); break;
        }
    }

    public static void Overlord_StalfosFactory(int k)
    {
        // unused
        // C: assert(0);
    }

    public static void Overlord19_ArmosCoordinator_bounce(int k)
    {
        byte[] kArmosCoordinator_BackWallX = { 49, 77, 105, 131, 159, 187 };

        if (Get_overlord_gen2(k) != 0)
            Set_overlord_gen2(k, (byte)(Get_overlord_gen2(k) - 1));
        switch (Get_overlord_gen1(k))
        {
            case 0:
                if (Get_sprite_A(0) != 0)
                {
                    Set_overlord_x_lo(k, 120);
                    Set_overlord_floor(k, 255);
                    Set_overlord_x_lo(2, 64);
                    Set_overlord_x_lo(0, 192);
                    Set_overlord_x_lo(1, 1);
                    ArmosCoordinator_RotateKnights(k);
                }
                break;
            case 1:
                if (ArmosCoordinator_CheckKnights())
                {
                    Set_overlord_gen1(k, (byte)(Get_overlord_gen1(k) + 1));
                    Set_overlord_gen2(k, 0xff);
                }
                break;
            case 2:
            case 4:
                ArmosCoordinator_RotateKnights(k);
                break;
            case 3:
                {
                    byte val = (byte)(Get_overlord_x_lo(2) - 1);
                    Set_overlord_x_lo(2, val);
                    if (val == 32)
                    {
                        Set_overlord_gen1(k, (byte)(Get_overlord_gen1(k) + 1));
                        Set_overlord_gen2(k, 64);
                    }
                    ArmosCoordinator_Rotate(k);
                }
                break;
            case 5:
                {
                    byte val = (byte)(Get_overlord_x_lo(2) + 1);
                    Set_overlord_x_lo(2, val);
                    if (val == 64)
                    {
                        Set_overlord_gen1(k, (byte)(Get_overlord_gen1(k) + 1));
                        Set_overlord_gen2(k, 64);
                    }
                    ArmosCoordinator_Rotate(k);
                }
                break;
            case 6:
                if (Get_overlord_gen2(k) != 0) return;
                ArmosCoordinator_DisableCoercion(k);
                for (int j = 5; j >= 0; j--)
                {
                    Set_overlord_x_hi(j, kArmosCoordinator_BackWallX[j]);
                    Set_overlord_gen2(j, 48);
                }
                Set_overlord_gen1(k, (byte)(Get_overlord_gen1(k) + 1));
                Set_overlord_gen2(k, 255);
                break;
            case 7:
                if (Get_overlord_gen2(k) != 0) return;
                for (int j = 5; j >= 0; j--)
                {
                    byte v = (byte)(Get_overlord_gen2(j) + 1);
                    Set_overlord_gen2(j, v);
                    if (v == 192)
                    {
                        Set_overlord_gen1(k, 1);
                        Set_overlord_floor(k, (byte)(-(sbyte)Get_overlord_floor(k)));
                        ArmosCoordinator_DisableCoercion(k);
                        ArmosCoordinator_Rotate(k);
                        return;
                    }
                }
                break;
        }
    }

    public static void Overlord18_InvisibleStalfos(int k)
    {
        sbyte[] kRedStalfosTrap_X = { 0, 0, -48, 48 };
        sbyte[] kRedStalfosTrap_Y = { -40, 56, 8, 8 };
        byte[] kRedStalfosTrap_Delay = { 0x30, 0x50, 0x70, 0x90 };

        ushort x = (ushort)(Get_overlord_x_lo(k) | Get_overlord_x_hi(k) << 8);
        ushort y = (ushort)(Get_overlord_y_lo(k) | Get_overlord_y_hi(k) << 8);
        if ((ushort)(x - link_x_coord + 24) >= 48 || (ushort)(y - link_y_coord + 24) >= 48)
            return;
        Set_overlord_type(k, 0);
        tmp_counter = 3;
        do
        {
            Sprite.SpriteSpawnInfo info = new();
            int j = Sprite.Sprite_SpawnDynamicallyEx(k, 0xa7, out info, 12);
            if (j < 0) return;
            Sprite.Sprite_SetX(j, (ushort)(link_x_coord + kRedStalfosTrap_X[tmp_counter]));
            Sprite.Sprite_SetY(j, (ushort)(link_y_coord + kRedStalfosTrap_Y[tmp_counter]));
            Set_sprite_delay_main(j, kRedStalfosTrap_Delay[tmp_counter]);
            Set_sprite_floor(j, Get_overlord_floor(k));
            Set_sprite_E(j, 1);
            Set_sprite_flags2(j, 3);
            Set_sprite_D(j, 2);
        } while (!Sign8((byte)(--tmp_counter)));
    }

    public static void Overlord17_PotTrap(int k)
    {
        ushort x = (ushort)(Get_overlord_x_lo(k) | Get_overlord_x_hi(k) << 8);
        ushort y = (ushort)(Get_overlord_y_lo(k) | Get_overlord_y_hi(k) << 8);
        if ((ushort)(x - link_x_coord + 32) < 64 &&
            (ushort)(y - link_y_coord + 32) < 64)
        {
            Set_overlord_type(k, 0);
            byte_7E0B9E++;
        }
    }

    public static void Overlord16_ZoroSpawner(int k)
    {
        sbyte[] kOverlordZoroFactory_X = { -4, -2, 0, 2, 4, 6, 8, 12 };
        Set_overlord_gen2(k, (byte)(Get_overlord_gen2(k) - 1));
        ushort x = (ushort)(Overlord_GetX(k) + 8);
        ushort y = (ushort)(Overlord_GetY(k) + 8);
        if (Sprite.GetTileAttribute(Get_overlord_floor(k), ref x, y) != 0x82)
            return;
        if (Get_overlord_gen2(k) >= 0x18 || (Get_overlord_gen2(k) & 3) != 0)
            return;
        Sprite.SpriteSpawnInfo info = new();
        int j = Sprite.Sprite_SpawnDynamicallyEx(k, 0x9c, out info, 12);
        if (j >= 0)
        {
            Sprite.Sprite_SetX(j, (ushort)(info.r5_overlord_x + kOverlordZoroFactory_X[Misc.GetRandomNumber() & 7] + 8));
            Set_sprite_y_lo(j, (byte)(info.r7_overlord_y + 8));
            Set_sprite_y_hi(j, (byte)(info.r7_overlord_y >> 8));
            Set_sprite_floor(j, Get_overlord_floor(k));
            Set_sprite_flags4(j, 1);
            Set_sprite_E(j, 1);
            Set_sprite_ignore_projectile(j, 1);
            Set_sprite_y_vel(j, 16);
            Set_sprite_flags2(j, 32);
            Set_sprite_oam_flags(j, 13);
            Set_sprite_subtype2(j, Misc.GetRandomNumber());
            Set_sprite_delay_main(j, 48);
            Set_sprite_bump_damage(j, 3);
        }
    }

    public static void Overlord15_WizzrobeSpawner(int k)
    {
        sbyte[] kOverlordWizzrobe_X = { 48, -48, 0, 0 };
        sbyte[] kOverlordWizzrobe_Y = { 16, 16, 64, -32 };
        byte[] kOverlordWizzrobe_Delay = { 0, 16, 32, 48 };

        if (Get_overlord_gen2(k) != 128)
        {
            if ((frame_counter & 1) != 0)
                Set_overlord_gen2(k, (byte)(Get_overlord_gen2(k) - 1));
            return;
        }
        Set_overlord_gen2(k, 127);
        for (int i = 3; i >= 0; i--)
        {
            Sprite.SpriteSpawnInfo info = new();
            int j = Sprite.Sprite_SpawnDynamicallyEx(k, 0x9b, out info, 12);
            if (j >= 0)
            {
                Sprite.Sprite_SetX(j, (ushort)(link_x_coord + kOverlordWizzrobe_X[i]));
                Sprite.Sprite_SetY(j, (ushort)(link_y_coord + kOverlordWizzrobe_Y[i]));
                Set_sprite_delay_main(j, kOverlordWizzrobe_Delay[i]);
                Set_sprite_floor(j, Get_overlord_floor(k));
                Set_sprite_B(j, 1);
            }
        }
        tmp_counter = 0xff;
    }

    public static void Overlord14_TileRoom(int k)
    {
        ushort x = (ushort)((Get_overlord_x_lo(k) | Get_overlord_x_hi(k) << 8) - BG2HOFS_copy2);
        ushort y = (ushort)((Get_overlord_y_lo(k) | Get_overlord_y_hi(k) << 8) - BG2VOFS_copy2);
        if ((x & 0xff00) != 0 || (y & 0xff00) != 0)
            return;
        byte g2 = (byte)(Get_overlord_gen2(k) - 1);
        Set_overlord_gen2(k, g2);
        if (g2 != 0x80)
            return;
        int j = TileRoom_SpawnTile(k);
        if (j < 0)
        {
            Set_overlord_gen2(k, 0x81);
            return;
        }
        byte g1 = (byte)(Get_overlord_gen1(k) + 1);
        Set_overlord_gen1(k, g1);
        if (g1 != (GameHost.Enemies.FlyingTiles?.Length / 2 ?? 22))   // port: a mod's own places
            Set_overlord_gen2(k, 0xE0);
        else
            Set_overlord_type(k, 0);
    }

    public static int TileRoom_SpawnTile(int k)
    {
        byte[] kSpawnFlyingTile_X = {
            0x70, 0x80, 0x60, 0x90, 0x90, 0x60, 0x70, 0x80, 0x80, 0x70, 0x50, 0xa0, 0xa0, 0x50, 0x50, 0xa0,
            0xa0, 0x50, 0x70, 0x80, 0x80, 0x70,
        };
        byte[] kSpawnFlyingTile_Y = {
            0x80, 0x80, 0x70, 0x90, 0x70, 0x90, 0x60, 0xa0, 0x60, 0xa0, 0x60, 0xb0, 0x60, 0xb0, 0x80, 0x90,
            0x80, 0x90, 0x70, 0x90, 0x70, 0x90,
        };
        Sprite.SpriteSpawnInfo info = new();
        int j = Sprite.Sprite_SpawnDynamically(k, 0x94, out info);
        if (j < 0) return j;
        Set_sprite_E(j, 1);
        int i = Get_overlord_gen1(k);
        byte[] own = GameHost.Enemies.FlyingTiles;   // port: a mod's own places
        Set_sprite_x_lo(j, own != null ? own[i] : kSpawnFlyingTile_X[i]);
        Set_sprite_y_lo(j, (byte)((own != null ? own[own.Length / 2 + i] : kSpawnFlyingTile_Y[i]) - 8));
        Set_sprite_y_hi(j, Get_overlord_y_hi(k));
        Set_sprite_x_hi(j, Get_overlord_x_hi(k));
        Set_sprite_floor(j, Get_overlord_floor(k));
        Set_sprite_health(j, 4);
        Set_sprite_flags5(j, 0);
        Set_sprite_health(j, 0);
        Set_sprite_defl_bits(j, 8);
        Set_sprite_flags2(j, 4);
        Set_sprite_oam_flags(j, 1);
        Set_sprite_bump_damage(j, 4);
        return j;
    }

    public static void Overlord10_PirogusuSpawner_left(int k)
    {
        byte[] kOverlordPirogusu_A = { 2, 3, 0, 1 };

        tmp_counter = (byte)(Get_overlord_type(k) - 16);
        if (Get_overlord_gen2(k) != 128)
        {
            Set_overlord_gen2(k, (byte)(Get_overlord_gen2(k) - 1));
            return;
        }
        Set_overlord_gen2(k, (byte)((Misc.GetRandomNumber() & 31) + 96));
        int n = 0;
        for (int i = 0; i != 16; i++)
        {
            if (Get_sprite_state(i) != 0 && Get_sprite_type(i) == 0x10)
                n++;
        }
        if (n >= 5) return;
        Sprite.SpriteSpawnInfo info = new();
        int j = Sprite.Sprite_SpawnDynamicallyEx(k, 0x94, out info, 12);
        if (j >= 0)
        {
            Sprite.Sprite_SetX(j, info.r5_overlord_x);
            Sprite.Sprite_SetY(j, info.r7_overlord_y);
            Set_sprite_floor(j, Get_overlord_floor(k));
            Set_sprite_delay_main(j, 32);
            Set_sprite_D(j, tmp_counter);
            Set_sprite_A(j, kOverlordPirogusu_A[tmp_counter]);
        }
    }

    public static void Overlord0A_FallingSquare(int k)
    {
        byte[] kCrumbleTilePathData = {
            2, 2, 2, 2, 2, 2, 1, 1, 1, 1, 1, 1, 1, 3, 3, 3,
            3, 3, 3, 0, 0, 0, 0, 0, 0, 0, 3, 1, 3, 0, 3, 1,
            3, 0, 3, 1, 3, 0, 3, 1, 3, 0, 3, 1, 3, 0, 3, 1,
            3, 0, 3, 1, 3, 0, 3, 1, 3, 0, 3, 1, 3, 0, 3, 1,
            3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 2, 2,
            2, 2, 2, 2, 2, 2, 2, 1, 1, 1, 1, 1, 1, 1, 1, 1,
            1, 1, 3, 3, 3, 3, 3, 3, 3, 3, 3, 3, 0xff
        };
        byte[] kCrumbleTilePathOffs = { 0, 25, 66, 77, 87, 98, 108 };
        sbyte[] kCrumbleTilePath_X = { 16, -16, 0, 0 };
        sbyte[] kCrumbleTilePath_Y = { 0, 0, 16, -16 };

        if (Get_overlord_gen2(k) != 0)
        {
            if (Get_overlord_gen3(k) != 0)
            {
                Set_overlord_gen2(k, (byte)(Get_overlord_gen2(k) - 1));
                return;
            }
            ushort x = (ushort)(Overlord_GetX(k) - BG2HOFS_copy2);
            ushort y = (ushort)(Overlord_GetY(k) - BG2VOFS_copy2);
            if (((x & 0xff00) | (y & 0xff00)) == 0)
                Set_overlord_gen3(k, (byte)(Get_overlord_gen3(k) + 1));
            return;
        }

        Set_overlord_gen2(k, VersionTables.Byte("kFallingSquare_Delay", 16));
        SpawnFallingTile(k);
        int jj = Get_overlord_type(k) - 10;
        int ii = Get_overlord_gen1(k);
        Set_overlord_gen1(k, (byte)(ii + 1));
        if (ii == kCrumbleTilePathOffs[jj + 1] - kCrumbleTilePathOffs[jj])
        {
            Set_overlord_type(k, 0);
        }
        int t = kCrumbleTilePathData[kCrumbleTilePathOffs[jj] + ii];
        if (t == 0xff)
        {
            Overlord_SetX(k, (ushort)(Overlord_GetX(k) + 0xc1a));
            Overlord_SetY(k, (ushort)(Overlord_GetY(k) + 0xbb66));
        }
        else
        {
            Overlord_SetX(k, (ushort)(Overlord_GetX(k) + kCrumbleTilePath_X[t]));
            Overlord_SetY(k, (ushort)(Overlord_GetY(k) + kCrumbleTilePath_Y[t]));
        }
    }

    public static void SpawnFallingTile(int k)
    {
        int j = Sprite.GarnishAlloc();
        if (j >= 0)
        {
            Set_garnish_type(j, 3);
            Set_garnish_x_hi(j, Get_overlord_x_hi(k));
            Set_garnish_x_lo(j, Get_overlord_x_lo(k));
            sound_effect_1 = (byte)(Misc.CalculateSfxPan_Arbitrary(Get_garnish_x_lo(j)) | 0x1f);
            int y = Overlord_GetY(k) + 16;
            Set_garnish_y_lo(j, (byte)y);
            Set_garnish_y_hi(j, (byte)(y >> 8));
            Set_garnish_countdown(j, 31);
            garnish_active = 31;
        }
    }

    public static void Overlord09_WallmasterSpawner(int k)
    {
        if (Get_overlord_gen2(k) != 128)
        {
            if ((frame_counter & 1) == 0)
                Set_overlord_gen2(k, (byte)(Get_overlord_gen2(k) - 1));
            return;
        }
        Set_overlord_gen2(k, 127);
        Sprite.SpriteSpawnInfo info = new();
        int j = Sprite.Sprite_SpawnDynamicallyEx(k, 0x90, out info, 12);
        if (j < 0) return;
        Sprite.Sprite_SetX(j, link_x_coord);
        Sprite.Sprite_SetY(j, link_y_coord);
        Set_sprite_z(j, 208);
        Misc.SpriteSfx_QueueSfx2WithPan(j, 0x20);
        Set_sprite_floor(j, link_is_on_lower_level);
    }

    public static void Overlord08_BlobSpawner(int k)
    {
        if (Get_overlord_gen2(k) != 0)
        {
            Set_overlord_gen2(k, (byte)(Get_overlord_gen2(k) - 1));
            return;
        }
        Set_overlord_gen2(k, 0xa0);
        int n = 0;
        for (int i = 0; i != 16; i++)
        {
            if (Get_sprite_state(i) != 0 && Get_sprite_type(i) == 0x8f)
                n++;
        }
        if (n >= 5) return;

        Sprite.SpriteSpawnInfo info = new();
        int j = Sprite.Sprite_SpawnDynamicallyEx(k, 0x8f, out info, 12);
        if (j >= 0)
        {
            sbyte[] kOverlordZol_X = { 0, 0, -48, 48 };
            sbyte[] kOverlordZol_Y = { -40, 56, 8, 8 };
            int ii = link_direction_facing >> 1;
            Sprite.Sprite_SetX(j, (ushort)(link_x_coord + kOverlordZol_X[ii]));
            Sprite.Sprite_SetY(j, (ushort)(link_y_coord + kOverlordZol_Y[ii]));
            Set_sprite_z(j, 192);
            Set_sprite_floor(j, link_is_on_lower_level);
            Set_sprite_ai_state(j, 2);
            Set_sprite_E(j, 2);
            Set_sprite_C(j, 2);
            Set_sprite_head_dir(j, (byte)(Misc.GetRandomNumber() & 31 | 16));
        }
    }

    public static void Overlord07_MovingFloor(int k)
    {
        if (Get_sprite_state(0) == 4)
        {
            Set_overlord_type(k, 0);
            g_ram[0x41A] = 1; // BYTE(dung_floor_move_flags)
            return;
        }
        if (Get_overlord_gen1(k) == 0)
        {
            byte g2 = (byte)(Get_overlord_gen2(k) + 1);
            Set_overlord_gen2(k, g2);
            if (g2 == 32)
            {
                Set_overlord_gen2(k, 0);
                g_ram[0x41A] = (byte)((Misc.GetRandomNumber() & (Get_overlord_x_lo(k) != 0 ? 3 : 1)) * 2);
                Set_overlord_gen2(k, (byte)((Misc.GetRandomNumber() & 127) + 128));
                Set_overlord_gen1(k, (byte)(Get_overlord_gen1(k) + 1));
            }
            else
            {
                g_ram[0x41A] = 1;
            }
        }
        else
        {
            byte g2 = (byte)(Get_overlord_gen2(k) - 1);
            Set_overlord_gen2(k, g2);
            if (g2 == 0)
                Set_overlord_gen1(k, 0);
        }
    }

    public static void Sprite_Overlord_PlayFallingSfx(int k)
    {
        Misc.SpriteSfx_QueueSfx2WithPan(k, 0x20);
    }

    public static void Overlord05_FallingStalfos(int k)
    {
        byte[] kStalfosTrap_Trigger = { 255, 224, 192, 160, 128, 96, 64, 32 };

        ushort x = (ushort)((Get_overlord_x_lo(k) | Get_overlord_x_hi(k) << 8) - BG2HOFS_copy2);
        ushort y = (ushort)((Get_overlord_y_lo(k) | Get_overlord_y_hi(k) << 8) - BG2VOFS_copy2);
        if ((x & 0xff00) != 0 || (y & 0xff00) != 0)
            return;
        if (Get_overlord_gen1(k) == 0)
        {
            if (byte_7E0B9E != 0)
                Set_overlord_gen1(k, (byte)(Get_overlord_gen1(k) + 1));
            return;
        }
        byte g1 = Get_overlord_gen1(k);
        Set_overlord_gen1(k, (byte)(g1 + 1));
        if (g1 == kStalfosTrap_Trigger[k])
        {
            Set_overlord_type(k, 0);
            Sprite.SpriteSpawnInfo info = new();
            int j = Sprite.Sprite_SpawnDynamicallyEx(k, 0x85, out info, 12);
            if (j < 0) return;
            Sprite.Sprite_SetX(j, info.r5_overlord_x);
            Sprite.Sprite_SetY(j, info.r7_overlord_y);
            Set_sprite_z(j, 224);
            Set_sprite_floor(j, Get_overlord_floor(k));
            Set_sprite_D(j, 0);
            Sprite_Overlord_PlayFallingSfx(j);
        }
    }

    public static void Overlord06_BadSwitchSnake(int k)
    {
        byte[] kSnakeTrapOverlord_Tab1 = { 0x20, 0x30, 0x40, 0x50, 0x60, 0x70, 0x80, 0x90 };

        byte a = Get_overlord_gen1(k);
        if (a == 0)
        {
            if (activate_bomb_trap_overlord != 0)
                Set_overlord_gen1(k, 1);
            return;
        }
        Set_overlord_gen1(k, (byte)(a + 1));

        if (a != kSnakeTrapOverlord_Tab1[k])
            return;

        Sprite.SpriteSpawnInfo info = new();
        int j = Sprite.Sprite_SpawnDynamically(k, 0x6e, out info);
        if (j < 0) return;
        Sprite.Sprite_SetX(j, info.r5_overlord_x);
        Sprite.Sprite_SetY(j, info.r7_overlord_y);

        Set_sprite_z(j, 192);
        Set_sprite_E(j, 192);

        Set_sprite_flags3(j, (byte)(Get_sprite_flags3(j) | 0x10));
        Set_sprite_floor(j, Get_overlord_floor(k));
        Misc.SpriteSfx_QueueSfx2WithPan(j, 0x20);
        byte type = Get_overlord_type(k);
        Set_overlord_type(k, 0);
        if (type == 26)
        {
            Set_sprite_type(j, 74);
            Sprite.Sprite_TransmuteToBomb(j);
            Set_sprite_delay_aux1(j, 112);
        }
    }

    // port: a cannon off the console's picture goes on firing in the wide view while it is in Link's part of the room (it
    // may be in sight there); without it (4:3, the enemies as on the console) it stops, as in the C.
    private static bool CannonStops(int k, int offPicture) =>
        (offPicture & 0xff00) != 0 && !ViewReach.KeepsAlive(Overlord_GetX(k), Overlord_GetY(k));

    public static void Overlord02_FullRoomCannons(int k)
    {
        byte[] kAllDirectionMetalBallFactory_Idx = { 2, 2, 2, 2, 1, 1, 1, 1, 3, 3, 3, 3, 0, 0, 0, 0 };
        byte[] kAllDirectionMetalBallFactory_X = { 64, 96, 144, 176, 240, 240, 240, 240, 176, 144, 96, 64, 0, 0, 0, 0 };
        byte[] kAllDirectionMetalBallFactory_Y = { 16, 16, 16, 16, 64, 96, 160, 192, 240, 240, 240, 240, 192, 160, 96, 64 };

        ushort x = (ushort)((Get_overlord_x_lo(k) | Get_overlord_x_hi(k) << 8) - BG2HOFS_copy2);
        ushort y = (ushort)((Get_overlord_y_lo(k) | Get_overlord_y_hi(k) << 8) - BG2VOFS_copy2);
        if (CannonStops(k, x | y) || (frame_counter & 0xf) != 0)
            return;

        byte_7E0FB6 = 0;
        int j = Misc.GetRandomNumber() & 15;
        tmp_counter = kAllDirectionMetalBallFactory_Idx[j];
        Set_overlord_x_lo(k, kAllDirectionMetalBallFactory_X[j]);
        Set_overlord_x_hi(k, byte_7E0FB0);
        Set_overlord_y_lo(k, kAllDirectionMetalBallFactory_Y[j]);
        Set_overlord_y_hi(k, (byte)(byte_7E0FB1 + 1));
        Overlord_SpawnCannonBall(k, 0);
    }

    public static void Overlord03_VerticalCannon(int k)
    {
        ushort x = (ushort)((Get_overlord_x_lo(k) | Get_overlord_x_hi(k) << 8) - BG2HOFS_copy2);
        if (CannonStops(k, x))
        {
            Set_overlord_gen2(k, 255);
            return;
        }
        if ((frame_counter & 1) == 0 && Get_overlord_gen2(k) != 0)
            Set_overlord_gen2(k, (byte)(Get_overlord_gen2(k) - 1));
        tmp_counter = 2;
        byte_7E0FB6 = 0;
        byte g1 = (byte)(Get_overlord_gen1(k) - 1);
        Set_overlord_gen1(k, g1);
        if (!Sign8(g1))
            return;
        Set_overlord_gen1(k, 56);
        int xd;
        if (Get_overlord_gen2(k) == 0)
        {
            Set_overlord_gen2(k, 160);
            byte_7E0FB6 = 160;
            xd = 8;
        }
        else
        {
            xd = (Misc.GetRandomNumber() & 2) * 8;
        }
        Overlord_SpawnCannonBall(k, xd);
    }

    private static readonly sbyte[] kOverlordSpawnBall_Xvel_C = { 24, -24, 0, 0 };   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly sbyte[] kOverlordSpawnBall_Yvel_C = { 0, 0, 24, -24 };   // (a version's own: tools/RomData/code_operands.txt)
    public static void Overlord_SpawnCannonBall(int k, int xd)
    {
        sbyte[] kOverlordSpawnBall_Xvel = VersionTables.SBytes("kOverlordSpawnBall_Xvel", kOverlordSpawnBall_Xvel_C);
        sbyte[] kOverlordSpawnBall_Yvel = VersionTables.SBytes("kOverlordSpawnBall_Yvel", kOverlordSpawnBall_Yvel_C);

        Sprite.SpriteSpawnInfo info = new();
        int j = Sprite.Sprite_SpawnDynamically(k, 0x50, out info);
        if (j < 0) return;

        Sprite.Sprite_SetX(j, (ushort)(info.r5_overlord_x + xd));
        Sprite.Sprite_SetY(j, (ushort)(info.r7_overlord_y - 1));

        Set_sprite_x_vel(j, (byte)kOverlordSpawnBall_Xvel[tmp_counter]);
        Set_sprite_y_vel(j, (byte)kOverlordSpawnBall_Yvel[tmp_counter]);
        Set_sprite_floor(j, Get_overlord_floor(k));
        if (byte_7E0FB6 != 0)
        {
            Set_sprite_ai_state(j, byte_7E0FB6);
            Set_sprite_y_lo(j, (byte)(Get_sprite_y_lo(j) + 8));
            Set_sprite_flags2(j, 3);
            Set_sprite_flags4(j, 9);
        }
        Set_sprite_delay_aux2(j, 64);
        Misc.SpriteSfx_QueueSfx3WithPan(j, 0x7);
    }

    public static void Overlord01_PositionTarget(int k)
    {
        byte_7E0FDE = (byte)k;
    }

    public static void Overlord_CheckIfActive(int k)
    {
        short[] kOverlordInRangeOffs = { 0x130, -0x40 };
        if (player_is_indoors != 0)
            return;
        int j = frame_counter & 1;
        // port: a view wider / taller than the C's (ViewReach) loads overlords that much further out
        // (Sprite_ActivateWhenProximal): the range they stay in grows as much, else they go and come back every frame.
        // The C has that with ExtendScreen64 (loaded 0x40 further out than kept: an overlord near there loads again
        // every other frame, e.g. a Zol spawner spawns all its Zols at once); kept as the C in the game's overworld,
        // a mod's world keeps them over the whole reach.
        int xt = (enhanced_features0 & Features.kFeatures0_ExtendScreen64) != 0 ? 0x40 : 0;
        ViewReach.Widen(xt, out int xl, out int xr);
        if (GameHost.InModWorld != null)
            xt = 0;
        int offX = kOverlordInRangeOffs[j] + (j == 0 ? xr - xt : xt - xl);
        int offY = kOverlordInRangeOffs[j] + (j == 0 ? ViewReach.Bottom : -ViewReach.Top);
        ushort x = (ushort)(BG2HOFS_copy2 + offX - (Get_overlord_x_lo(k) | Get_overlord_x_hi(k) << 8));
        ushort y = (ushort)(BG2VOFS_copy2 + offY - (Get_overlord_y_lo(k) | Get_overlord_y_hi(k) << 8));
        if ((x >> 15) != j || (y >> 15) != j)
        {
            Set_overlord_type(k, 0);
            ushort blk = BitConverter.ToUInt16(g_ram, overlord_offset_sprite_pos_offset + k * 2);
            if (OwBigArea.IsKept(blk))
                OwBigArea.UnloadSprite(blk);   // port: an overlord kept by OwBigArea (a mod's world)
            else if (blk != 0xffff)
            {
                byte loadedmask = (byte)(0x80 >> (blk & 7));
                g_ram[overworld_sprite_was_loaded_offset + (blk >> 3)] &= (byte)~loadedmask;
            }
        }
    }

    public static void ArmosCoordinator_RotateKnights(int k)
    {
        if (Get_overlord_gen2(k) == 0)
            Set_overlord_gen1(k, (byte)(Get_overlord_gen1(k) + 1));
        ArmosCoordinator_Rotate(k);
    }

    public static void ArmosCoordinator_Rotate(int k)
    {
        ushort[] kArmosCoordinator_Tab0 = { 0, 425, 340, 255, 170, 85 };

        // WORD(overlord_x_lo[0]) += (int8)overlord_floor[k]
        ushort wordVal = BitConverter.ToUInt16(g_ram, overlord_x_lo_offset);
        wordVal = (ushort)(wordVal + (sbyte)Get_overlord_floor(k));
        BitConverter.GetBytes(wordVal).CopyTo(g_ram, overlord_x_lo_offset);

        for (int i = 0; i != 6; i++)
        {
            int t0 = BitConverter.ToUInt16(g_ram, overlord_x_lo_offset) + kArmosCoordinator_Tab0[i];
            byte size = Get_overlord_x_lo(2);
            int tx = (Get_overlord_x_lo(k) | Get_overlord_x_hi(k) << 8) + ArmosSin((ushort)t0, size);
            Set_overlord_x_hi(i, (byte)tx);
            Set_overlord_y_hi(i, (byte)(tx >> 8));
            int ty = (Get_overlord_y_lo(k) | Get_overlord_y_hi(k) << 8) + ArmosSin((ushort)(t0 + 0x80), size);
            Set_overlord_gen2(i, (byte)ty);
            Set_overlord_floor(i, (byte)(ty >> 8));
        }
        tmp_counter = 6;
    }

    public static bool ArmosCoordinator_CheckKnights()
    {
        for (int j = 5; j >= 0; j--)
        {
            if (Get_sprite_state(j) != 0 && Get_sprite_ai_state(j) == 0)
                return false;
        }
        return true;
    }

    public static void ArmosCoordinator_DisableCoercion(int k)
    {
        for (int j = 5; j >= 0; j--)
            Set_sprite_ai_state(j, 0);
    }
}
