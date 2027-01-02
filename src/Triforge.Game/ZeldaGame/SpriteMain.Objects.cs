using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.Sprite;
using static Triforge.ZeldaGame.TypeHelpers;

namespace Triforge.ZeldaGame;

/// <summary>sprite_main.c: the objects: switches, statues, traps, platforms, items to pick up.</summary>
public static partial class SpriteMain
{
    // =========================================================================
    // Sprite Handler Functions (lines 959-5200)
    // Functions that call into sub-functions not yet ported are implemented as
    // stubs that will be filled in as the Sprite module is completed.
    // =========================================================================

    // =========================================================================
    // PullSwitch bounce (sprite types 0x04-0x07)
    // =========================================================================
    public static void Sprite_PullSwitch_bounce(int k)
    {
        if (sprite_type[k] == 5 || sprite_type[k] == 7)
            PullSwitch_FacingUp(k);
        else
            PullSwitch_FacingDown(k);
    }

    private static readonly byte[] kBadPullSwitch_Tab1 = { 8, 24, 4, 4, 4, 4, 4, 4, 2, 10 };
    private static readonly byte[] kBadPullSwitch_Tab0 = { 6, 7, 8, 8, 8, 8, 8, 9, 9, 9 };
    private static void PullSwitch_FacingUp(int k)  // 85d6d4
    {
        PullSwitch_HandleUpPulling(k);
        int j = sprite_graphics[k];
        if (j != 0 && j != 11) {
            if (!GameHost.Enemies.IsPulledFromAfar(k)) {   // port: Sprite.PullLever
                link_unk_master_sword = kBadPullSwitch_Tab0[j - 1];
                link_y_coord = (ushort)(Sprite_GetY(k) - 19);
                link_x_coord = Sprite_GetX(k);
            }
            if (sprite_delay_main[k] == 0) {
                sprite_graphics[k] = (byte)++j;
                if (j == 11) {
                    sound_effect_2 = 0x1b;
                    dung_flag_statechange_waterpuzzle = 1;
                }
                sprite_delay_main[k] = kBadPullSwitch_Tab1[j - 2];
            }
        }
        if (sprite_type[k] != 7)
            BadPullDownSwitch_Draw(k);
        else
            BadPullUpSwitch_Draw(k);
    }

    private static readonly byte[] kGoodPullSwitch_Tab1 = { 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5, 5 };
    private static readonly byte[] kGoodPullSwitch_Tab0 = { 1, 1, 2, 2, 3, 3, 1, 1, 4, 4, 5, 5 };
    private static readonly byte[] kGoodPullSwitch_YOffs = { 9, 9, 10, 10, 11, 11, 12, 12, 13, 13, 14, 14 };
    private static void PullSwitch_FacingDown(int k)  // 85d8b5
    {
        PullSwitch_HandleDownPulling(k);
        int j = sprite_graphics[k];
        if (j != 0 && j != 13) {
            if (!GameHost.Enemies.IsPulledFromAfar(k)) {   // port: Sprite.PullLever
                link_unk_master_sword = kGoodPullSwitch_Tab0[j - 1];
                link_y_coord = (ushort)(Sprite_GetY(k) + kGoodPullSwitch_YOffs[j - 1]);
                link_x_coord = Sprite_GetX(k);
            }
            if (sprite_delay_main[k] == 0) {
                sprite_graphics[k] = (byte)++j;
                if (j == 13) {
                    if (sprite_type[k] == 6) {
                        activate_bomb_trap_overlord = 1;
                        sound_effect_1 = 0x3c;
                    } else {
                        dung_flag_statechange_waterpuzzle = 1;
                        sound_effect_2 = 0x1b;
                    }
                }
                sprite_delay_main[k] = kGoodPullSwitch_Tab1[j - 2];
            }
        }
        GoodPullSwitch_Draw(k);
        if (sprite_pause[k] != 0)
            sprite_graphics[k] = 0;
    }
    // =========================================================================
    // MovableMantle (sprite type 0xEE)
    // =========================================================================
    public static void Sprite_EE_MovableMantle(int k)
    {
        MovableMantle_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        if (!Sprite_CheckDamageToLink_same_layer(k)) return;
        Sprite_NullifyHookshotDrag();
        Player.Sprite_RepelDash();
        if (!GameHost.World.MantleMoves(follower_indicator == 1 && link_item_torch != 0) || link_is_running != 0 ||   // port: Game.Rules.World
            sprite_G[k] == 0x90 || sign8((byte)(link_actual_vel_x - 24)))
            return;
        if (GameHost.Story.GameWritesEvent(GameHost.kEvMantlePushed))   // port: story event (mods)
            which_starting_point = 4;
        sprite_subtype2[k]++;
        if ((sprite_subtype2[k] & 1) == 0)
            sprite_G[k]++;
        if (sprite_G[k] < 8) return;
        if (sound_effect_1 == 0)
            sound_effect_1 = 34;
        sprite_x_vel[k] = 2;
        Sprite_MoveXY(k);
    }

    private static void MovableMantle_Draw(int k)  // 9afcb3
    {
        Oam_AllocateFromRegionB(0x20);
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        for (int i = 5; i >= 0; i--, oam += 4)
        {
            g_ram[oam + 0] = (byte)(kMovableMantle_X[i] + info.x);
            g_ram[oam + 1] = (byte)(kMovableMantle_Y[i] + info.y);
            g_ram[oam + 2] = kMovableMantle_Char[i];
            g_ram[oam + 3] = kMovableMantle_Flags[i];
        }
        Sprite_CorrectOamEntries(k, 5, 2);
    }

    public static void Sprite_66_WallCannonVerticalLeft(int k)
    {
        int j = sprite_D[k];
        sprite_graphics[k] = (byte)(kWallCannon_Gfx[j] + (sprite_delay_aux2[k] != 0 ? 1 : 0));
        sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & ~0x40) | kWallCannon_OamFlags[j]);
        SpriteDraw_SingleLarge(k);
        if (Sprite_ReturnIfInactive(k)) return;
        if (sprite_delay_main[k] == 0)
        {
            sprite_delay_main[k] = 128;
            sprite_A[k] ^= 1;
        }
        j = sprite_A[k];
        sprite_x_vel[k] = (byte)kWallCannon_Xvel[j];
        sprite_y_vel[k] = (byte)kWallCannon_Yvel[j];
        Sprite_MoveXY(k);
        if (((k << 2) + frame_counter & 31) == 0)
            sprite_delay_aux2[k] = 16;
        if (sprite_delay_aux2[k] != 1 || sprite_pause[k] != 0) return;
        SpriteSpawnInfo info;
        j = Sprite_SpawnDynamicallyEx(k, 0x6B, out info, 13);
        if (j >= 0)
        {
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x7);
            sprite_C[j] = 1;
            sprite_graphics[j] = 1;
            int i = sprite_D[k];
            Sprite_SetX(j, info.r0_x + kWallCannon_Spawn_X[i]);
            Sprite_SetY(j, info.r2_y + kWallCannon_Spawn_Y[i]);
            sprite_x_vel[j] = (byte)kWallCannon_Spawn_Xvel[i];
            sprite_y_vel[j] = (byte)kWallCannon_Spawn_Yvel[i];
            sprite_flags2[j] = (byte)((sprite_flags2[j] & 0xf0) | 1);
            sprite_flags3[j] |= 0x47;
            sprite_defl_bits[j] |= 0x44;
            sprite_delay_main[j] = 32;
        }
    }

    // =========================================================================
    // MasterSword (sprite type 0x62)
    // =========================================================================
    public static void Sprite_62_MasterSword(int k)
    {
        switch (sprite_subtype2[k])
        {
            case 0: MasterSword_Main(k); break;
            case 1: Sprite_MasterSword_LightFountain(k); break;
            case 2: Sprite_MasterSword_LightBeam(k); break;
            case 3: Sprite_MasterSword_Prop(k); break;
            case 4: Sprite_MasterSword_LightWell(k); break;
        }
    }

    private static void MasterSword_Main(int k)  // 8588d6
    {
        if (main_module_index != 26 && (Ram.Get_save_ow_event_info((byte)overworld_screen_index) & 0x40) != 0) {
            sprite_state[k] = 0;
            return;
        }
        if (sprite_ai_state[k] != 5)
            MasterSword_Draw(k);
        switch (sprite_ai_state[k]) {
        case 0:  // waiting
            if (Sprite_CheckIfLinkIsBusy() || !Sprite_CheckDamageToLink_same_layer(k) || link_direction_facing != 2 ||
                !GameHost.StoryAnswer(GameHost.kStoryMasterSword, (link_which_pendants & 7) == 7) || !Sprite_PressedA(k))
                return;

            music_control = 10;
            link_disable_sprite_damage = 1;
            MasterSword_SpawnPendantProp(k, (byte)(ParallelWorlds.Of123 ? 13 : 9));   // (05:8933)
            MasterSword_SpawnPendantProp(k, 11);
            MasterSword_SpawnPendantProp(k, (byte)(ParallelWorlds.Of123 ? 9 : 15));
            MasterSword_SpawnLightWell(k);
            sprite_ai_state[k] = 1;
            sprite_delay_main[k] = 240;
            break;
        case 1:  // pendants transfer
            if (sprite_delay_main[k] == 0) {
                MasterSword_SpawnLightFountain(k);
                sprite_ai_state[k] = 2;
                sprite_delay_main[k] = 192;
            }
            link_unk_master_sword = 10;
            flag_is_link_immobilized = 1;
            break;
        case 2:  // light show
            if (sprite_delay_main[k] == 0) {
                MasterSword_SpawnLightBeam(k, 0, 0xff);
                sprite_ai_state[k] = 3;
                sprite_delay_main[k] = 8;
            }
            link_unk_master_sword = 10;
            flag_is_link_immobilized = 1;
            break;
        case 3:  //
            if (sprite_delay_main[k] == 0) {
                MasterSword_SpawnLightBeam(k, 1, 0xff);
                sprite_ai_state[k] = 4;
                sprite_delay_main[k] = 16;
            }
            link_unk_master_sword = 11;
            flag_is_link_immobilized = 1;
            break;
        case 4:  // give to player
            if (sprite_delay_main[k] == 0) {
                Ram.Set_save_ow_event_info((byte)overworld_screen_index, (byte)(Ram.Get_save_ow_event_info((byte)overworld_screen_index) | 0x40));
                item_receipt_method = 0;
                Player.Link_ReceiveItem((byte)(ParallelWorlds.On ? 3 : 1), 0);   // (05:89B0)
                if (GameHost.Story.GameWritesEvent(GameHost.kEvMasterSwordDrawn))   // port: story event (mods)
                    savegame_map_icons_indicator = 5;
                link_unk_master_sword = 0;
                sprite_ai_state[k] = 5;
            }
            break;
        case 5:  // stop
            sprite_state[k] = 0;
            break;
        }
    }
    private static readonly sbyte[] kMasterSword_Draw_X = { -8, 0, -8, 0, -8, 0 };
    private static readonly sbyte[] kMasterSword_Draw_Y = { -8, -8, 0, 0, 8, 8 };
    private static readonly byte[] kMasterSword_Draw_Char = { 0xc3, 0xc4, 0xd3, 0xd4, 0xe0, 0xf0 };
    private static void MasterSword_Draw(int k)  // 858da8
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        for (int i = 5; i >= 0; i--, oam += 4)
        {
            g_ram[oam + 0] = (byte)(kMasterSword_Draw_X[i] + info.x);
            g_ram[oam + 1] = (byte)(kMasterSword_Draw_Y[i] + info.y);
            g_ram[oam + 2] = kMasterSword_Draw_Char[i];
            g_ram[oam + 3] = info.flags;
        }
        Sprite_CorrectOamEntries(k, 5, 0);
    }

    private static readonly byte[] kMasterSword_Gfx1 = { 0, 1, 1, 2, 2, 2, 1, 1, 0 };
    private static readonly byte[] kMasterSword_NumLightBeams = { 0, 0, 1, 1, 2, 2, 0, 0, 0 };
    private static void Sprite_MasterSword_LightFountain(int k)  // 8589dc
    {
        SpriteDraw_LightFountain(k);
        sprite_A[k]++;
        if (sprite_A[k] == 0) {
            sprite_C[k]++;
            sprite_state[k] = 0;
        }
        sprite_D[k] = (byte)(sprite_A[k] >> 2 & 3);
        int j = sprite_A[k] >> 5 & 7;
        sprite_graphics[k] = kMasterSword_Gfx1[j];
        if (kMasterSword_NumLightBeams[j] != 0)
            MasterSword_SpawnLightBeam(k, (byte)(sprite_A[k] >> 2 & 1), kMasterSword_NumLightBeams[j]);
    }

    private static void Sprite_MasterSword_LightWell(int k)  // 858a16
    {
        SpriteDraw_LightFountain(k);
        sprite_A[k]++;
        if (sprite_A[k] == 0) {
            sprite_C[k]++;
            sprite_state[k] = 0;
        }
        sprite_D[k] = (byte)(sprite_A[k] >> 2 & 3);
        sprite_graphics[k] = 0;
    }

    private static void Sprite_MasterSword_LightBeam(int k)  // 858aea
    {
        SpriteDraw_SingleLarge(k);
        if (sprite_A[k] != 0) {
            Sprite_MoveXY(k);
            if ((frame_counter & 3) != 0)
                return;
            MasterSword_SpawnReplacementLightBeam(k);
        }
        if (--sprite_B[k] == 0)
            sprite_state[k] = 0;
    }
    private static void Sprite_MasterSword_Prop(int k)
    {
        Oam_AllocateFromRegionB(4);
        SpriteDraw_SingleLarge(k);
        switch (sprite_ai_state[k])
        {
            case 0: // drifting away
                Sprite_MoveXY(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 1;
                    sprite_delay_main[k] = 208;
                    sprite_A[k] = sprite_oam_flags[k];
                }
                break;
            case 1: // flashing
                sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & ~0xe) | ((k << 1 ^ frame_counter) & 0xe));
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 2;
                    sprite_oam_flags[k] = sprite_A[k];
                }
                break;
            case 2: // fly
                Sprite_MoveXY(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_x_vel[k] <<= 1;
                    sprite_y_vel[k] <<= 1;
                    sprite_delay_main[k] = 6;
                }
                sprite_E[k]++;
                if (sprite_E[k] == 0)
                    sprite_state[k] = 0;
                break;
        }
    }

    // =========================================================================
    // Roller / Spike Roller (sprite types 0x5D-0x60)
    // =========================================================================
    private static readonly sbyte[] kSpikeRoller_XYvel = { -16, 16, 0, 0, -16, 16 };

    public static void Sprite_57_DesertStatue(int k)
    {
        DesertBarrier_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        bool dmg = Sprite_CheckDamageToLink_same_layer(k);
        if (dmg)
        {
            Sprite_NullifyHookshotDrag();
            Player.Sprite_RepelDash();
        }
        if (sprite_delay_main[k] != 0 || sign8(sprite_ai_state[k])) return;
        if (sprite_ai_state[k] == 0)
        {
            if (byte_7E02F0 == 0) return;
            sprite_ai_state[k] = byte_7E02F0;
            sprite_delay_main[k] = 128;
            sound_effect_ambient = 7;
        }
        if (dmg && link_incapacitated_timer == 0)
        {
            link_incapacitated_timer = 16;
            Sprite_ApplySpeedTowardsLink(k, 32);
        }
        int j = sprite_D[k];
        sprite_x_vel[k] = (byte)kDesertBarrier_Xv[j];
        sprite_y_vel[k] = (byte)kDesertBarrier_Yv[j];
        Sprite_MoveXY(k);
        if (Sprite_CheckTileCollision(k) != 0)
            sprite_D[k] = kDesertBarrier_NextD[sprite_D[k]];
        flag_is_link_immobilized = 1;
        if ((++sprite_subtype2[k] & 1) == 0)
        {
            if (++sprite_G[k] == 130)
            {
                sprite_ai_state[k] = 128;
                flag_is_link_immobilized = 0;
            }
        }
    }

    private static readonly DrawMultipleData[] kDesertBarrier_Dmd = {
        new(-8, -8, 0x008e, 2), new(8, -8, 0x408e, 2),
        new(-8, 8, 0x00ae, 2), new(8, 8, 0x40ae, 2),
    };

    private static void DesertBarrier_Draw(int k)  // 859626
    {
        if (sprite_delay_main[k] == 1) {
            sound_effect_2 = 0x1b;
            sound_effect_ambient = 5;
        }
        cur_sprite_x = (ushort)((cur_sprite_x & 0xff00) | (byte)(cur_sprite_x + ((sprite_delay_main[k] >> 1) & 1)));
        PointU8 pt;
        Sprite_DirectionToFaceLink(k, out pt);
        if ((byte)(pt.x + 0x20) < 0x40 && (byte)(pt.y + 0x20) < 0x40)
            Oam_AllocateFromRegionB(16);
        Sprite_DrawMultiple(k, kDesertBarrier_Dmd, 0, 4);
    }

    // =========================================================================
    // MirrorPortal (sprite type 0x6C)
    // =========================================================================
    public static void Sprite_6C_MirrorPortal(int k)
    {
        if (!GameHost.InHomeWorld(savegame_is_darkworld))   // port: inverted, in the light world
        {
            sprite_state[k] = 0;
        }
        else
        {
            if ((byte)overworld_screen_index >= 0x80) return;
            if (submodule_index != 0x23 && byte_7E0FC6 < 3)
                SpriteDraw_SingleLarge(k);
            if (Sprite_ReturnIfInactive(k)) return;
            int j = frame_counter >> 2 & 3;
            sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & 0x3f) | kSprite_WarpVortex_Flags[j]);
            if (Sprite_CheckIfLinkIsBusy()) return;
            if (Sprite_CheckDamageToLink_same_layer(k))
            {
                if (sprite_A[k] != 0 && (link_disable_sprite_damage | countdown_for_blink) == 0 && flag_is_link_immobilized == 0 &&
                    (main_module_index == 9 || !GameCode.Has(CodeDifference.MirrorPortalInOverworldModuleOnly)))
                {
                    submodule_index = 0x23;
                    link_triggered_by_whirlpool_sprite = 1;
                    subsubmodule_index = 0;
                    link_actual_vel_y = 0;
                    link_actual_vel_x = 0;
                    link_player_handler_state = kPlayerState_Mirror;
                    last_light_vs_dark_world = (byte)(overworld_screen_index & 0x40);
                    sprite_state[k] = 0;
                }
            }
            else
            {
                sprite_A[k] = 1;
            }
        }
        if (++sprite_B[k] == 0)
            sprite_A[k] = 1;
        sprite_x_lo[k] = bird_travel_x_lo[15];
        sprite_x_hi[k] = bird_travel_x_hi[15];
        int t2 = (bird_travel_y_lo[15] | (bird_travel_y_hi[15] << 8)) + 8;
        sprite_y_lo[k] = (byte)t2;
        sprite_y_hi[k] = (byte)(t2 >> 8);
    }

    public static void Sprite_50_Cannonball(int k)
    {
        if (sprite_ai_state[k] == 0)
            SpriteDraw_SingleLarge(k);
        else
            SpriteDraw_BigCannonball(k);
        if (Sprite_ReturnIfInactive(k)) return;
        sprite_graphics[k] = (byte)(++sprite_subtype2[k] >> 2 & 1);
        Sprite_MoveXY(k);
        if (sprite_delay_main[k] != 0)
        {
            if (sprite_delay_main[k] == 1)
                sprite_state[k] = 0;
            return;
        }
        Sprite_CheckDamageToAndFromLink(k);
        if (sprite_delay_aux2[k] == 0 && Sprite_CheckTileCollision(k) != 0)
            sprite_delay_main[k] = 16;
    }

    private static readonly sbyte[] kMetalBallLarge_X = { -8, 8, -8, 8 };
    private static readonly sbyte[] kMetalBallLarge_Y = { -8, -8, 8, 8 };
    private static readonly byte[] kMetalBallLarge_Char = { 0x84, 0x88, 0x88, 0x88, 0x86, 0x88, 0x88, 0x88 };
    private static readonly byte[] kMetalBallLarge_Flags = { 0, 0, 0xc0, 0x80 };
    private static void SpriteDraw_BigCannonball(int k)  // 85b6a4
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int g = sprite_graphics[k];
        for (int i = 3; i >= 0; i--, oam += 4)
        {
            Oam.SetOamHelper0(oam, (ushort)(info.x + kMetalBallLarge_X[i]), (ushort)(info.y + kMetalBallLarge_Y[i]),
                              kMetalBallLarge_Char[g * 4 + i], (byte)(kMetalBallLarge_Flags[i] | info.flags), 2);
        }
    }

    // =========================================================================
    // Sprite_2D_TelepathicTile (C: sprite_main.c:11205) - stub in C reference
    // =========================================================================
    static void Sprite_2D_TelepathicTile(int k) { }

    // =========================================================================
    // Sprite_Raven (C: sprite_main.c:18092)
    // =========================================================================
    static readonly byte[] kRaven_AscendTime = { 16, 248 };

    // =========================================================================
    // PullSwitch handlers (lines 5321-5471)
    // =========================================================================

    // --- PullSwitch handlers (85d6d4, 85d8b5) ---
    // PullSwitch_FacingDown and PullSwitch_FacingUp are already defined in SpriteMain_Part1.cs
    // These sprite handler entries delegate to the Part1 implementations via Sprite_PullSwitch_bounce.
    private static void Sprite_05_PullSwitchDown(int k) { Sprite_PullSwitch_bounce(k); }
    private static void Sprite_06_PullSwitchDown(int k) { Sprite_PullSwitch_bounce(k); }
    private static void Sprite_07_PullSwitchUp(int k) { Sprite_PullSwitch_bounce(k); }

    // =========================================================================
    // Mushroom, FakeSword, HeartContainer, HeartPiece (lines 6375-6513)
    // =========================================================================

    private static void Sprite_E7_Mushroom(int k)
    {
        Sprite.SpriteDraw_SingleLarge(k);
        if (GameHost.ItemFlow.DrawsItemLook(k))   // port: a mod's item shown instead
            g_ram[oam_cur_ptr + 1] = 0xf0;
        if (Sprite.Sprite_CheckIfLinkIsBusy()) return;
        if ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0 && submodule_index != 0) return;
        if (Sprite.Sprite_CheckDamageToLink_same_layer(k))
        {
            sprite_state[k] = 0;
            item_receipt_method = 0;
            Player.Link_ReceiveItem(0x29, 0);
        }
        else if ((frame_counter & 0x1f) == 0)
            sprite_oam_flags[k] ^= 0x40;
    }

    private static void Sprite_E8_FakeSword(int k)
    {
        FakeSword_Draw(k);
        if (Sprite.Sprite_ReturnIfPaused(k)) return;
        if (sprite_unk3[k] == 3)
        {
            if (sprite_C[k] == 0) { sprite_C[k] = 1; Sprite.Sprite_ShowMessageUnconditional(0x6f); }
        }
        else
        {
            Sprite.Sprite_MoveXY(k);
            ThrownSprite_TileAndSpriteInteraction(k);
        }
    }

    // C: sprite_main.c:6416
    private static void Sprite_HeartContainer(int k)  // 85ef47
    {
        if ((byte)cur_palace_index_x2 == 26 || ParallelWorlds.On) {   // (05:EF4C: heart containers come from chests and people)
            sprite_state[k] = 0;
            return;
        }
        sprite_ignore_projectile[k] = sprite_G[k];
        if (sprite_G[k] == 0) {
            if (GameHost.Enemies.HeartContainerMiddle)
            {
                // port: the middle of the screen Link is in, or his place (Api.BossFights, the Enemizer's)
                bool onLink = RoomStore.Here == GameHost.Enemies.HeartContainerOnLinkRoom;
                sprite_x_lo[k] = onLink ? (byte)link_x_coord : (byte)0x78;
                sprite_y_lo[k] = onLink ? (byte)link_y_coord : (byte)0x78;
                sprite_x_hi[k] = DungBigRoom.ScreenX(k);
                sprite_y_hi[k] = DungBigRoom.ScreenY(k);
            }
            LoadGfx.DecodeAnimatedSpriteTile_variable(3);
            Sprite.Sprite_Get16BitCoords(k);
            sprite_G[k] = 1;
        }

        if (RoomStore.RoomByte(dungeon_room_index2, 6) && sprite_z[k] == 0)
            SpriteDraw_WaterRipple_WithOamAdjust(k);
        Sprite.SpriteDraw_SingleLarge(k);
        if (GameHost.ItemFlow.DrawsItemLook(k))   // port: a mod's item shown instead
            g_ram[oam_cur_ptr + 1] = 0xf0;
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        sprite_z_vel[k] -= 2;
        Sprite.Sprite_MoveZ(k);
        if (sign8(sprite_z[k])) {
            sprite_z[k] = 0;
            sprite_z_vel[k] = (byte)((byte)-sprite_z_vel[k] >> 2);
            if (RoomStore.RoomByte(dungeon_room_index2, 6) && sprite_subtype[k] == 0) {
                sprite_flags2[k] += 2;
                sprite_subtype[k] = 1;
                Sprite_SpawnWaterSplash(k);
            }
        }
        if (Sprite.Sprite_CheckIfLinkIsBusy())
            return;
        if (!Sprite.Sprite_CheckDamageToLink_same_layer(k))
            return;
        sprite_state[k] = 0;
        if (sprite_A[k] != 0) {
            item_receipt_method = 2;
            Player.Link_ReceiveItem(0x3e, 0);
            dung_savegame_state_bits |= 0x8000;
            return;
        }
        Player.Link_CancelDash();
        item_receipt_method = 0;
        Player.Link_ReceiveItem(0x26, 0);
        if (player_is_indoors == 0)
            Set_save_ow_event_info(OpenWorld.AreaOf(k), (byte)(Get_save_ow_event_info(OpenWorld.AreaOf(k)) | 0x40));
        else
            dung_savegame_state_bits |= (ushort)((sprite_x_hi[k] & 1) != 0 ? 0x2000 : 0x4000);
    }

    // C: sprite_main.c:6464
    private static readonly ushort[] kHeartPieceMsg = { 0x158, 0x155, 0x156, 0x157 };
    private static void Sprite_HeartPiece(int k)  // 85f020
    {
        if (sprite_ai_state[k] == 0) {
            sprite_ai_state[k]++;
            SpritePrep.HeartUpgrade_CheckIfAlreadyObtained(k);
            if (sprite_state[k] == 0)
                return;
        }
        Sprite.SpriteDraw_SingleLarge(k);
        if (GameHost.ItemFlow.DrawsItemLook(k))   // port: a mod's item shown instead
            g_ram[oam_cur_ptr + 1] = 0xf0;
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (Sprite.Sprite_CheckIfLinkIsBusy())
            return;

        if ((Sprite.Sprite_CheckTileCollision(k) & 3) != 0)
            sprite_x_vel[k] = (byte)-sprite_x_vel[k];

        sprite_z_vel[k]--;
        Sprite.Sprite_MoveZ(k);
        Sprite.Sprite_MoveXY(k);
        if (sign8(sprite_z[k])) {
            sprite_z[k] = 0;
            sprite_z_vel[k] = (byte)(((sprite_z_vel[k] ^ 255) & 248) >> 1);
            sprite_x_vel[k] = (byte)((sbyte)sprite_x_vel[k] >> 1);
        }

        if (sprite_delay_aux4[k] != 0 || !Sprite.Sprite_CheckDamageToLink_same_layer(k))
            return;

        link_heart_pieces = (byte)(link_heart_pieces + 1 & 3);
        if (link_heart_pieces == 0) {
            Player.Link_CancelDash();
            item_receipt_method = 0;
            Player.Link_ReceiveItem(0x26, 0);
        } else {
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x2d);
            Sprite.Sprite_ShowMessageUnconditional(kHeartPieceMsg[link_heart_pieces]);
        }
        sprite_state[k] = 0;
        HeartUpgrade_SetObtainedFlag(k);
    }

    // C: sprite_main.c:6506
    private static void HeartUpgrade_SetObtainedFlag(int k)  // 85f0c3
    {
        if (player_is_indoors == 0) {
            Set_save_ow_event_info(OpenWorld.AreaOf(k), (byte)(Get_save_ow_event_info(OpenWorld.AreaOf(k)) | 0x40));
        } else {
            int j = sprite_x_hi[k] & 1;
            dung_savegame_state_bits |= (ushort)(j != 0 ? 0x2000 : 0x4000);
        }
    }
    // =========================================================================
    // Aginah / Sahasrahla / Elder (lines 6515-6587)
    // =========================================================================

    public static void Sprite_Aginah(int k)
    {
        if ((sram_progress_flags & 0x20) == 0) { sram_progress_flags |= 0x20; Sprite.Sprite_ShowSolicitedMessage(k, 0x125); }
        else if (GearStory.StorySword >= 2) Sprite.Sprite_ShowSolicitedMessage(k, 0x128);
        else if ((link_which_pendants & 7) == 7) Sprite.Sprite_ShowSolicitedMessage(k, 0x126);
        else if ((link_which_pendants & 2) != 0) Sprite.Sprite_ShowSolicitedMessage(k, 0x129);
        else if (GearStory.Book != 0) Sprite.Sprite_ShowSolicitedMessage(k, 0x127);
        else { sram_progress_flags |= 0x20; Sprite.Sprite_ShowSolicitedMessage(k, 0x125); }
        sprite_graphics[k] = (byte)(frame_counter >> 5 & 1);
    }

    public static void Sprite_Sahasrahla(int k)
    {
        switch (sprite_ai_state[k])
        {
            case 0: Sasha_Idle(k); break;
            case 1: Sprite.Sprite_ShowMessageUnconditional(0x33); sprite_ai_state[k] = 0; if (GameHost.Story.GameWritesEvent(GameHost.kEvSahasrahlaSpoke)) savegame_map_icons_indicator = 3; break;
            case 2: item_receipt_method = 0; Player.Link_ReceiveItem(0x4b, 0); sprite_ai_state[k] = 3; if (GameHost.Story.GameWritesEvent(GameHost.kEvSahasrahlaSpoke)) savegame_map_icons_indicator = 3; break;
            case 3: Sprite.Sprite_ShowMessageUnconditional(0x37); sprite_ai_state[k] = 0; break;
        }
    }

    private static void Sasha_Idle(int k)
    {
        if ((link_which_pendants & 4) == 0) { if ((Sprite.Sprite_ShowSolicitedMessage(k, 0x32) & 0x100) != 0) sprite_ai_state[k] = 1; }
        else if (GearStory.Boots == 0) { int m = savegame_map_icons_indicator >= 3 ? 0x38 : 0x39; if ((Sprite.Sprite_ShowSolicitedMessage(k, (ushort)m) & 0x100) != 0) sprite_ai_state[k] = 2; }
        else if (GearStory.IceRod == 0) Sprite.Sprite_ShowSolicitedMessage(k, 0x37);
        else if ((link_which_pendants & 7) != 7) Sprite.Sprite_ShowSolicitedMessage(k, 0x34);
        else if (GearStory.StorySword < 2) Sprite.Sprite_ShowSolicitedMessage(k, 0x30);
        else Sprite.Sprite_ShowSolicitedMessage(k, 0x31);
        sprite_graphics[k] = (byte)(frame_counter >> 5 & 1);
    }

    internal static readonly DrawMultipleData[] kElder_Dmd = {
        new(0, -9, 0x00a0, 2), new(0, 0, 0x00a2, 2),
        new(0, -8, 0x00a0, 2), new(0, 0, 0x40a4, 2),
    };

    public static void Elder_Draw(int k)  // 85f23a
    {
        PrepOamCoordsRet info = new();
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kElder_Dmd, 2, ref info, sprite_graphics[k] * 2);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // =========================================================================
    // DustCloud (line 6589)
    // =========================================================================

    private static readonly byte[] kDustCloud_Gfx = { 0, 1, 2, 3, 4, 5, 1, 0, 0xff };

    public static void Sprite_DustCloud(int k)
    {
        DustCloud_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (sprite_delay_main[k] != 0) return;
        sprite_delay_main[k] = 5;
        if (!sign8(kDustCloud_Gfx[sprite_A[k]])) { sprite_graphics[k] = kDustCloud_Gfx[sprite_A[k]]; sprite_A[k]++; }
        else sprite_state[k] = 0;
    }

    private static readonly ushort[] kMedallionTabletMsg = { 0x10d, 0x10f };
    private static readonly ushort[] kMedallionTabletEtherMsg = { 0x10d, 0x10e };
    private const int kHudItem_BookMudora = 15;
    private const int kHudItem_Hammer = 12;

    public static void MedallionTablet_Main(int k)
    {
        MedallionTablet_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        link_position_mode &= unchecked((byte)~0x20);
        sprite_A[k] = 0;
        if (Sprite.Sprite_CheckDamageToLink_same_layer(k))
        {
            Sprite.Sprite_NullifyHookshotDrag();
            link_speed_setting = 0;
            Player.Sprite_RepelDash();
            sprite_A[k]++;
        }
        if (Sprite.Sprite_CheckIfLinkIsBusy()) return;
        switch (sprite_ai_state[k])
        {
            case 0: // wait for mudora
                if (OpenWorld.AreaOf(k) != 3)
                    BombosTablet(k);
                else
                    EtherTablet(k);
                break;
            case 1: // delay
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 128;
                }
                break;
            case 2: // crumbling
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k]++;
                    sprite_delay_main[k] = 240;
                }
                else
                {
                    if (sprite_delay_main[k] == 0x20 || sprite_delay_main[k] == 0x40 || sprite_delay_main[k] == 0x60)
                        sprite_graphics[k]++;
                    if ((frame_counter & 7) == 0)
                        Sprite_SpawnDustCloud(k);
                }
                break;
            case 3: // final animstate
                sprite_graphics[k] = 4;
                break;
        }
    }

    private static void BombosTablet(int k)
    {
        if (link_direction_facing != 0 || Sprite.Sprite_DirectionToFaceLink(k, out _) != 2)
            return;
        if ((ushort)(cur_sprite_y + 16) < link_y_coord)
            return;
        if ((filtered_joypad_H & 0x80) != 0 && GearStory.StorySword == 2)
            return;
        int j = 1;
        bool doAction = hud_cur_item == kHudItem_BookMudora && (filtered_joypad_H & 0x40) != 0 || AutomaticTranslation.Reads(k);   // port: A too
        if (!doAction)
        {
            j = 0;
            if (!Sprite.Sprite_PressedA(k))
                return;
        }
        if (j != 0)
        {
            player_handler_timer = 0;
            link_position_mode = 32;
            sound_effect_1 = 0;
            if ((!Sign8(GearStory.StorySword) && GearStory.StorySword >= 2) || (GameHost.Items.TabletsWithHammer && link_item_hammer != 0))   // port: Game.NoSword
            {
                sprite_ai_state[k]++;
                BombosTablet_StartCutscene();
                sprite_delay_main[k] = 64;
            }
        }
        Sprite.Sprite_ShowMessageUnconditional(kMedallionTabletMsg[j]);
    }

    private static void EtherTablet(int k)
    {
        if (link_direction_facing != 0 || Sprite.Sprite_DirectionToFaceLink(k, out _) != 2)
            return;
        if ((byte)(sprite_y_lo[k] + 16) < (byte)link_y_coord)
            return;
        if ((filtered_joypad_H & 0x80) != 0 && GearStory.StorySword == 2)
            return;
        int j = 1;
        bool doAction = hud_cur_item == kHudItem_BookMudora && (filtered_joypad_H & 0x40) != 0 || AutomaticTranslation.Reads(k);   // port: A too
        if (!doAction)
        {
            j = 0;
            if (!Sprite.Sprite_PressedA(k))
                return;
        }
        if (j != 0)
        {
            player_handler_timer = 0;
            link_position_mode = 32;
            sound_effect_1 = 0;
            if ((!Sign8(GearStory.StorySword) && GearStory.StorySword >= 2) || (GameHost.Items.TabletsWithHammer && link_item_hammer != 0))   // port: Game.NoSword
            {
                sprite_ai_state[k]++;
                EtherTablet_StartCutscene();
                sprite_delay_main[k] = 64;
            }
        }
        Sprite.Sprite_ShowMessageUnconditional(kMedallionTabletEtherMsg[j]);
    }

    // C: sprite_main.c:6968
    private static void Sprite_DashItem(int k)  // 85fbf7
    {
        switch (sprite_graphics[k]) {
        case 0: Sprite_BookOfMudora(k); break;
        case 1: Sprite_BonkKey(k); break;
        case 2: Sprite_LumberjackTree(k); break;
        }
    }

    private static void Sprite_BonkKey(int k)  // 85fc04
    {
        Sprite.Sprite_DrawThinAndTall(k);
        if (GameHost.ItemFlow.DrawsItemLook(k)) {   // port: a mod's item shown instead (the key's two halves), its shadow under it once it falls
            int shadow = oam_cur_ptr + (sprite_flags2[k] & 0x1f) * 4;
            g_ram[oam_cur_ptr + 1] = g_ram[oam_cur_ptr + 5] = 0xf0;
            if (sprite_ai_state[k] == 0)
                g_ram[shadow + 1] = 0xf0;
            else if (g_ram[shadow] < 0xfc)
                g_ram[shadow] += 4;
        }
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (Sprite.Sprite_CheckDamageToLink_same_layer(k))
            sprite_ai_state[k] = 3;
        Sprite.Sprite_MoveXY(k);
        sprite_z_vel[k]--;
        Sprite.Sprite_MoveZ(k);
        if (sign8(sprite_z[k])) {
            sprite_y_vel[k] = 0;
            sprite_z[k] = 0;
            sprite_z_vel[k] = (byte)((byte)-sprite_z_vel[k] >> 2);
            if ((sprite_z_vel[k] & 254) != 0)
                Misc.SpriteSfx_QueueSfx3WithPan(k, 0x14);
        }
        switch (sprite_ai_state[k]) {
        case 0:  // wait for dash
            if ((ushort)(cur_sprite_x - link_x_coord + 16) < 33 &&
                (ushort)(cur_sprite_y - link_y_coord + 24) < 41 && (bg1_x_offset | bg1_y_offset) != 0)
                sprite_ai_state[k] = 1;
            break;
        case 1:  // being falling
            sprite_z_vel[k] = 32;
            sprite_y_vel[k] = unchecked((byte)-5);
            sound_effect_2 = 27;
            sprite_ai_state[k] = 2;
            break;
        case 2:  // falling
            if (sprite_z[k] == 0)
                sprite_floor[k] = link_is_on_lower_level;
            break;
        case 3:  // give to player
        {
            int give = GameHost.ItemFlow.PickUpItem(k);   // port: a mod may make the key an item shown over Link
            if (give >= 0)
            {
                item_receipt_method = 0;
                Player.Link_ReceiveItem((byte)give, 0);
            }
            else
                link_num_keys++;
            sprite_state[k] = 0;
            dung_savegame_state_bits |= (ushort)(sprite_die_action[k] != 0 ? 0x2000 : 0x4000);
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x2f);
            break;
        }
        }
    }

    private static void Sprite_BookOfMudora(int k)  // 85fc9e
    {
        Sprite.SpriteDraw_SingleLarge(k);
        if (GameHost.ItemFlow.DrawsItemLook(k))   // port: a mod's item shown instead
            g_ram[oam_cur_ptr + 1] = 0xf0;
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (Sprite.Sprite_CheckDamageToLink_same_layer(k))
            sprite_ai_state[k] = 3;
        Sprite.Sprite_MoveXY(k);
        sprite_z_vel[k]--;
        Sprite.Sprite_MoveZ(k);
        if (sign8(sprite_z[k])) {
            sprite_y_vel[k] = 0;
            sprite_z[k] = 0;
            sprite_z_vel[k] = (byte)((byte)-sprite_z_vel[k] >> 2);
            if ((sprite_z_vel[k] & 254) != 0)
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x21);
        }
        switch (sprite_ai_state[k]) {
        case 0:  // wait for dash
            if (link_direction_facing == 0 &&
                (ushort)(cur_sprite_x - link_x_coord + 39) < 47 &&
                (ushort)(cur_sprite_y - link_y_coord + 40) < 46 && (bg1_x_offset | bg1_y_offset) != 0)
                sprite_ai_state[k] = 1;
            break;
        case 1:  // being falling
            sprite_z_vel[k] = 32;
            sprite_y_vel[k] = unchecked((byte)-5);
            sound_effect_2 = 27;
            sprite_ai_state[k] = 2;
            break;
        case 2:  // falling
            if (sprite_z[k] == 0)
                sprite_floor[k] = link_is_on_lower_level;
            break;
        case 3:  // give to player
            Player.Link_CancelDash();
            item_receipt_method = 0;
            Player.Link_ReceiveItem(0x1d, 0);
            sprite_state[k] = 0;
            break;
        }
    }

    private static void Sprite_LumberjackTree(int k)  // 85fd4d
    {
        sprite_flags2[k] = 0x8f;
        sprite_flags4[k] = 0x47;
        DashTreeTop_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (Sprite.Sprite_CheckDamageToLink_same_layer(k)) {
            Sprite.Sprite_NullifyHookshotDrag();
            link_speed_setting = 0;
            Player.Sprite_RepelDash();
        }
        Sprite.Sprite_MoveXY(k);
        sprite_z_vel[k]--;
        Sprite.Sprite_MoveZ(k);
        if (sign8(sprite_z[k])) {
            sprite_z[k] = 0;
            sprite_z_vel[k] = (byte)((byte)-sprite_z_vel[k] >> 2);
        }
        switch (sprite_ai_state[k]) {
        case 0:  // wait for dash
            sprite_subtype2[k] = 0;
            if ((ushort)(cur_sprite_x - link_x_coord + 24) < 65 &&
                (ushort)(cur_sprite_y - link_y_coord + 32) < 81 && ((bg1_x_offset | bg1_y_offset) & 0xff) != 0) {
                sprite_z_vel[k] = 20;
                sprite_ai_state[k] = 1;
            }
            break;
        case 1:  // spawn leaves
            if (sprite_z[k] == 0) {
                sprite_ai_state[k]++;
                sound_effect_2 = 0x1b;
                sprite_x_vel[k] = unchecked((byte)-4);
                sprite_y_vel[k] = unchecked((byte)-4);
                int j = LumberjackTree_SpawnLeaves(k);
                sprite_x_vel[j] = 5;
                sprite_y_vel[j] = 5;
                j = LumberjackTree_SpawnLeaves(k);
                sprite_x_vel[j] = 5;
                sprite_y_vel[j] = unchecked((byte)-4);
                j = LumberjackTree_SpawnLeaves(k);
                sprite_x_vel[j] = unchecked((byte)-4);
                sprite_y_vel[j] = 4;
            }
            break;
        case 2: // dancing leaves
            if (sprite_delay_main[k] == 0) {
                sprite_delay_main[k] = 8;
                if (sprite_subtype2[k] == 6)
                    sprite_state[k] = 0;
                sprite_subtype2[k]++;
            }
            break;
        }
    }

    private static readonly ushort[] kDashTreeTop_CharFlags = { 0x3100, 0x3102, 0x7102, 0x7100, 0x3120, 0x3122, 0x7122, 0x7120, 0x3104, 0x3106, 0x7106, 0x7104, 0x3124, 0x3126, 0x7126, 0x7124 };
    private static readonly sbyte[] kDashTreeTop_X = { 10, 22, 30, 1, 34, 5, 13, 29, 0, 17, 27, 44, 15, 33, 18, 26 };
    private static readonly sbyte[] kDashTreeTop_Y = { 0, 4, 2, 7, 10, 16, 24, 23, 34, 35, 30, 31, 46, 42, 10, 11 };
    private static readonly sbyte[] kDashTreeTop_Char = { 8, 8, 0x28, 0x28, 0x2a, 0x2a };
    private static readonly sbyte[] kDashTreeTop_Flags = { 0x31, 0x71, 0x31, 0x71, 0x31, 0x71 };
    private static void DashTreeTop_Draw(int k)  // 85fe6f
    {
        PrepOamCoordsRet info = new();
        if (Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();

        dungmap_var7 = (ushort)((dungmap_var7 & 0xff00) | (byte)(dungmap_var7 - 0x20));
        dungmap_var7 = (ushort)((dungmap_var7 & 0x00ff) | (byte)((dungmap_var7 >> 8) - 0x20) << 8);

        if (sprite_subtype2[k] == 0) {
            byte x = (byte)dungmap_var7;
            byte y = (byte)(dungmap_var7 >> 8);
            for (int i = 0; i < 16; i++) {
                g_ram[oam + i * 4 + 0] = (byte)(x + (i & 3) * 0x10);
                g_ram[oam + i * 4 + 1] = (byte)(y + (i >> 2) * 0x10);
                g_ram[oam + i * 4 + 2] = (byte)kDashTreeTop_CharFlags[i];
                g_ram[oam + i * 4 + 3] = (byte)(kDashTreeTop_CharFlags[i] >> 8);
            }
            Sprite.Sprite_CorrectOamEntries(k, 15, 2);
        } else {
            int j = sprite_subtype2[k] - 1;
            for (int i = 15; i >= 0; i--, oam += 4) {
                g_ram[oam + 0] = (byte)((byte)dungmap_var7 + kDashTreeTop_X[i]);
                g_ram[oam + 1] = (byte)((dungmap_var7 >> 8) + kDashTreeTop_Y[i]);
                g_ram[oam + 2] = (byte)kDashTreeTop_Char[j];
                g_ram[oam + 3] = (byte)kDashTreeTop_Flags[j];
            }
            Sprite.Sprite_CorrectOamEntries(k, 15, 2);
        }
    }

    private static int LumberjackTree_SpawnLeaves(int k)  // 85ff39
    {
        int j = Sprite.Sprite_SpawnDynamically(k, 0x3B, out Sprite.SpriteSpawnInfo info);
        sprite_graphics[j] = 2;
        sprite_z_vel[j] = sprite_z_vel[k];
        sprite_subtype2[j] = 1;
        sprite_ai_state[j] = 2;
        sprite_delay_main[j] = 8;
        Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
        return j;
    }
    // =========================================================================
    // DashItem (line 6968)
    // =========================================================================


    // =========================================================================
    // Sprite_09_GiantMoldorm (line 8262)
    // =========================================================================

    private static readonly sbyte[] kGiantMoldorm_Xvel = {
        24, 22, 17, 9, 0, -9, -17, -22, -24, -22, -17, -9, 0, 9, 17, 22,
        36, 33, 25, 13, 0, -13, -25, -33, -36, -33, -25, -13, 0, 13, 25, 33,
    };
    private static readonly sbyte[] kGiantMoldorm_Yvel = {
        0, 9, 17, 22, 24, 22, 17, 9, 0, -9, -17, -22, -24, -22, -17, -9,
        0, 13, 25, 33, 36, 33, 25, 13, 0, -13, -25, -33, -36, -33, -25, -13,
    };
    private static readonly byte[] kGiantMoldorm_NextDir = { 8, 9, 10, 11, 12, 13, 14, 15, 0, 1, 2, 3, 4, 5, 6, 7 };
    // Sprite_1B_Arrow moved to full implementation below

    private static void Sprite_1E_CrystalSwitch(int k)  // 86b8d0
    {
        sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & ~0xe | kCrystalSwitchPal[orange_blue_barrier_state & 1]);
        Sprite.Oam_AllocateDeferToPlayer(k);
        Sprite.SpriteDraw_SingleLarge(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (Sprite.Sprite_CheckDamageToLink_same_layer(k)) {
            Sprite.Sprite_NullifyHookshotDrag();
            link_speed_setting = 0;
            Player.Sprite_RepelDash();
        }
        if (sprite_delay_main[k] == 0) {
            Sprite.Sprite_GarnishSpawn_Sparkle(k, (ushort)(frame_counter & 7), (ushort)(Misc.GetRandomNumber() & 7));
            sprite_delay_main[k] = 31;
        }
        if (sprite_F[k] == 0) {
            if (sign8((byte)(button_b_frames - 9)))
                Sprite.Sprite_CheckDamageFromLink(k);
        } else if (sprite_F[k]-- == 11) {
            orange_blue_barrier_state ^= 1;
            submodule_index = 22;
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x25);
        }
    }

    private static void Sprite_EC_ThrownItem(int k)
    {
        if (byte_7E0FC6 < 3)
        {
            if (sort_sprites_setting != 0 && sprite_floor[k] != 0)
            {
                int spr_slot = 0x2c + (k & 3);
                oam_cur_ptr = (ushort)(0x0800 + spr_slot * 4);
                oam_ext_cur_ptr = (ushort)(0x0A20 + spr_slot);
            }
            sprite_ignore_projectile[k] = sprite_state[k];
            if (sprite_C[k] >= 6)
            {
                SpriteDraw_ThrownItem_Gigantic(k);
            }
            else
            {
                Sprite.SpriteDraw_SingleLarge(k);
                int oam = Oam.GetOamCurPtr();
                byte t = (byte)(player_is_indoors + is_in_dark_world);
                int j = sprite_C[k];
                g_ram[oam + 2] = kThrowableScenery_Char[j + ((t >= 2) ? 6 : 0)];
                g_ram[oam + 3] = (byte)((g_ram[oam + 3] & 0xf0) | kThrowableScenery_Flags[j]);
                sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & 0xc0) | (g_ram[oam + 3] & 0xf));
            }
        }
        if (sprite_state[k] == 9)
        {
            if (Lifting.IsHeld(k))
                return;   // port: a mod holds it in the air
            if (Sprite.Sprite_ReturnIfInactive(k))
                return;
            Sprite.ThrowableScenery_InteractWithSpritesAndTiles(k);
        }
    }

    private static void SpriteDraw_ThrownItem_Gigantic(int k)
    {
        PrepOamCoordsRet info = default;
        sprite_oam_flags[k] = kThrowableScenery_DrawLarge_OamFlags[sprite_C[k] - 6];

        if (Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;

        int oam = Oam.GetOamCurPtr();
        for (int i = 3; i >= 0; i--, oam += 4)
        {
            Oam.SetOamHelper0(oam, (ushort)(info.x + kThrowableScenery_DrawLarge_X[i]), (ushort)(info.y + kThrowableScenery_DrawLarge_Y[i]),
                              0x4a, (byte)(kThrowableScenery_DrawLarge_Flags[i] | info.flags), 2);
        }
        Sprite.Oam_AllocateFromRegionB(12);
        oam = Oam.GetOamCurPtr();
        info.y = (ushort)(Sprite.Sprite_GetY(k) - BG2VOFS_copy2);
        for (int i = 2; i >= 0; i--, oam += 4)
        {
            Oam.SetOamHelper0(oam, (ushort)(info.x + kThrowableScenery_DrawLarge_X2[i]), (ushort)(info.y + 12), 0x6c, 0x24, 2);
        }
    }

    // C: sprite_main.c:10301 - Enemy arrow projectile
    private static readonly sbyte[] kEnemyArrow_Xvel = { 0, 0, 16, 16, 0, 0, -16, -16 };
    private static readonly sbyte[] kEnemyArrow_Yvel = { 16, 16, 0, 0, -16, -16, 0, 0 };
    private static readonly byte[] kEnemyArrow_Dirs = { 0, 2, 1, 3 };
    private static void Sprite_1B_Arrow(int k)  // 86b754
    {
        int j;

        EnemyArrow_Draw(k);
        if (Sprite.Sprite_ReturnIfPaused(k))
            return;
        if (sprite_state[k] == 9) {
            j = sprite_delay_main[k];
            if (j != 0) {
                if (--j == 0) {
                    sprite_state[k] = 0;
                } else if (j >= 32 && (j & 1) == 0) {
                    j = (frame_counter << 1 & 4) | sprite_D[k];
                    sprite_x_vel[k] = (byte)kEnemyArrow_Xvel[j];
                    sprite_y_vel[k] = (byte)kEnemyArrow_Yvel[j];
                    Sprite.Sprite_MoveXY(k);
                }
                return;
            }
            Sprite.Sprite_CheckDamageToLink_same_layer(k);
            if (sprite_E[k] == 0 && Sprite.Sprite_CheckTileCollision(k) != 0) {
                if (sprite_A[k] != 0) {
                    Misc.SpriteSfx_QueueSfx2WithPan(k, 0x5);
                    Sprite.Sprite_ScheduleForBreakage(k);
                    Sprite.Sprite_PlaceWeaponTink(k);
                } else {
                    sprite_delay_main[k] = 48;
                    sprite_A[k] = 2;
                    Misc.SpriteSfx_QueueSfx2WithPan(k, 0x8);
                }
            } else {
                Sprite.Sprite_MoveXY(k);
            }
        } else {
            if (sprite_ai_state[k] == 0) {
                Sprite.Sprite_ApplyRicochet(k);
                sprite_z_vel[k] = 24;
                sprite_delay_main[k] = 255;
                sprite_ai_state[k]++;
                sprite_hit_timer[k] = 0;
            }
            sprite_D[k] = kEnemyArrow_Dirs[sprite_delay_main[k] >> 3 & 3];
            Sprite.Sprite_MoveZ(k);
            Sprite.Sprite_MoveXY(k);
            sprite_z_vel[k] -= 2;
            if (sign8(sprite_z[k]))
                sprite_state[k] = 0;
        }
    }

    public static void Sprite_21_WaterSwitch(int k)
    {
        PushSwitch_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        switch (sprite_ai_state[k])
        {
            case 0:
                if (sprite_C[k] != 0)
                {
                    if (--sprite_B[k] == 0)
                        sprite_ai_state[k] = 1;
                    if ((frame_counter & 3) == 0)
                        Misc.SpriteSfx_QueueSfx2WithPan(k, 0x22);
                }
                else
                {
                    sprite_B[k] = 48;
                }
                break;
            case 1:
                if (sprite_delay_main[k] == 0)
                {
                    int j = ++sprite_A[k];
                    if (j == 10)
                    {
                        sprite_ai_state[k] = 2;
                        dung_flag_statechange_waterpuzzle++;
                        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x25);
                    }
                    else
                    {
                        sprite_delay_main[k] = kPushSwitch_Delay[j];
                        sprite_D[k] = kPushSwitch_Dir[j];
                        Misc.SpriteSfx_QueueSfx2WithPan(k, 0x22);
                    }
                }
                break;
            case 2:
                break;
        }
    }

    // -----------------------------------------------------------------------
    // PushSwitch_Draw (line 10483)
    // -----------------------------------------------------------------------

    // OamEntSigned {x, y, charnum, flags} x40
    private static readonly byte[] kPushSwitch_Oam = {
        4, 20, 0xdc, 0x20,
        4, 12, 0xdd, 0x20,
        4, 12, 0xdd, 0x20,
        4, 12, 0xdd, 0x20,
        0,  0, 0xca, 0x20,
        3, 12, 0xdd, 0x20,
        3, 20, 0xdc, 0x20,
        3, 20, 0xdc, 0x20,
        3, 20, 0xdc, 0x20,
        0,  0, 0xca, 0x20,
        unchecked((byte)-8),  8, 0xea, 0x20,
        0,  8, 0xeb, 0x20,
        unchecked((byte)-8), 16, 0xfa, 0x20,
        0, 16, 0xfb, 0x20,
        0,  0, 0xca, 0x20,
        unchecked((byte)-12),  4, 0xcc, 0x20,
        unchecked((byte)-4),  4, 0xcd, 0x20,
        unchecked((byte)-4),  4, 0xcd, 0x20,
        unchecked((byte)-4),  4, 0xcd, 0x20,
        0,  0, 0xca, 0x20,
        unchecked((byte)-10),  4, 0xcc, 0x20,
        unchecked((byte)-4),  4, 0xcd, 0x20,
        unchecked((byte)-4),  4, 0xcd, 0x20,
        unchecked((byte)-4),  4, 0xcd, 0x20,
        0,  0, 0xca, 0x20,
        unchecked((byte)-8),  4, 0xcc, 0x20,
        unchecked((byte)-4),  4, 0xcd, 0x20,
        unchecked((byte)-4),  4, 0xcd, 0x20,
        unchecked((byte)-4),  4, 0xcd, 0x20,
        0,  0, 0xca, 0x20,
        4,  3, 0xe2, 0x20,
        unchecked((byte)-6),  4, 0xcc, 0x20,
        unchecked((byte)-4),  4, 0xcd, 0x20,
        unchecked((byte)-4),  4, 0xcd, 0x20,
        0,  0, 0xca, 0x20,
        4,  3, 0xf1, 0x20,
        unchecked((byte)-6),  4, 0xcc, 0x20,
        unchecked((byte)-4),  4, 0xcd, 0x20,
        unchecked((byte)-4),  4, 0xcd, 0x20,
        0,  0, 0xca, 0x20,
    };
    private static readonly byte[] kPushSwitch_WH = { 8, 6, 0x10, 0x10, 0x10, 8, 0x10, 8, 0x10, 8, 0x10, 8, 0x10, 3, 0x10, 8 };
    public static void PushSwitch_Draw(int k)  // 86bb22
    {
        Sprite.Oam_AllocateDeferToPlayer(k);
        PrepOamCoordsRet info = default;
        if (Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        byte flags;
        sprite_oam_flags[k] = flags = (byte)(palette_swap_flag != 0 ? sprite_oam_flags[k] | 0xe : sprite_oam_flags[k] & ~0xe);
        byte r1 = (byte)(sprite_B[k] >> 2 & 3);

        oam_cur_ptr += 4; oam_ext_cur_ptr += 1;

        int oam = Oam.GetOamCurPtr();
        Array.Copy(kPushSwitch_Oam, sprite_D[k] * 5 * 4, g_ram, oam, 20);

        byte xv = (byte)(-r1 + (byte)dungmap_var7);
        byte yv = (byte)((dungmap_var7 >> 8) - (r1 >> 1));

        g_ram[oam + 0 * 4 + 0] += xv;
        g_ram[oam + 1 * 4 + 0] += xv;
        g_ram[oam + 2 * 4 + 0] += xv;
        g_ram[oam + 3 * 4 + 0] += xv;
        g_ram[oam + 4 * 4 + 0] += (byte)dungmap_var7;

        g_ram[oam + 0 * 4 + 1] += yv;
        g_ram[oam + 1 * 4 + 1] += yv;
        g_ram[oam + 2 * 4 + 1] += yv;
        g_ram[oam + 3 * 4 + 1] += yv;
        g_ram[oam + 4 * 4 + 1] += (byte)(dungmap_var7 >> 8);

        g_ram[oam + 0 * 4 + 3] |= flags;
        g_ram[oam + 1 * 4 + 3] |= flags;
        g_ram[oam + 2 * 4 + 3] |= flags;
        g_ram[oam + 3 * 4 + 3] |= flags;
        g_ram[oam + 4 * 4 + 3] |= flags;

        int big = oam_ext_cur_ptr;
        g_ram[big + 0] = g_ram[big + 1] = g_ram[big + 2] = g_ram[big + 3] = 0;
        g_ram[big + 4] = 2;

        Sprite.Sprite_CorrectOamEntries(k, 4, 0xff);

        if (sprite_floor[k] == link_is_on_lower_level) {
            sprite_C[k] = 0;
            int d = sprite_D[k];
            int x = Sprite.Sprite_GetX(k) + (sbyte)kPushSwitch_Oam[d * 4 * 4 + 0];
            int y = Sprite.Sprite_GetY(k) + (sbyte)kPushSwitch_Oam[d * 4 * 4 + 1];

            Sprite.SpriteHitBox hb = new();
            hb.r4_spr_xlo = (byte)x;
            hb.r10_spr_xhi = (byte)(x >> 8);
            hb.r5_spr_ylo = (byte)y;
            hb.r11_spr_yhi = (byte)(y >> 8);
            hb.r6_spr_xsize = kPushSwitch_WH[d * 2 + 0];
            hb.r7_spr_ysize = kPushSwitch_WH[d * 2 + 1];
            Sprite.Link_SetupHitBox(ref hb);
            if (Sprite.CheckIfHitBoxesOverlap(ref hb)) {
                ushort oldy = Sprite.Sprite_GetY(k);
                Sprite.Sprite_SetY(k, (ushort)(oldy + 19));
                byte new_dir = Sprite.Sprite_DirectionToFaceLink(k);
                Sprite.Sprite_SetY(k, oldy);
                if (new_dir == 0 && link_direction_facing == 4)
                    sprite_C[k]++;
            } else {
                if (!Sprite.Sprite_CheckDamageToLink_same_layer(k))
                    return;
            }
            Sprite.Sprite_NullifyHookshotDrag();
            link_speed_setting = 0;
            Player.Sprite_RepelDash();
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_F2_MedallionTablet (line 10959)
    // -----------------------------------------------------------------------
    public static void Sprite_F2_MedallionTablet(int k)
    {
        switch (sprite_subtype2[k])
        {
            case 0: MedallionTablet_Main(k); break;
            case 1: Sprite_DustCloud(k); break;
        }
    }

    // MedallionTablet_Main and Sprite_DustCloud are in SpriteMain_Part2.cs

    // -----------------------------------------------------------------------
    // Sprite_33_RupeePull (line 10970)
    // -----------------------------------------------------------------------
    public static void Sprite_33_RupeePull(int k)
    {
        PrepOamCoordsRet info = default;
        Sprite.Sprite_PrepOamCoord(k, ref info);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (Sprite.Sprite_CheckIfLinkIsBusy()) return;
        if (Sprite.Sprite_CheckDamageToLink_same_layer(k))
        {
            link_need_for_pullforrupees_sprite = 1;
            sprite_A[k] = 1;
        }
        else
        {
            if (sprite_A[k] != 0)
            {
                link_need_for_pullforrupees_sprite = 0;
                if ((link_state_bits & 1) != 0)
                {
                    sprite_state[k] = 0;
                    RupeePull_SpawnPrize(k);
                    Sprite.Sprite_SpawnPoofGarnish(k);
                }
            }
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_14_ThievesTownGrate (line 10992)
    // -----------------------------------------------------------------------
    public static void Sprite_14_ThievesTownGrate(int k)
    {
        PrepOamCoordsRet info = default;
        Sprite.Sprite_PrepOamCoord(k, ref info);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (Sprite.Sprite_CheckIfLinkIsBusy()) return;
        if (Sprite.Sprite_CheckDamageToLink_same_layer(k))
        {
            link_need_for_pullforrupees_sprite = 1;
            sprite_A[k] = 1;
        }
        else
        {
            if (sprite_A[k] == 0) return;
            link_need_for_pullforrupees_sprite = 0;
            if ((link_state_bits & 1) == 0) return;
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x1f);
            OpenGargoylesDomain();
            int j = Sprite_SpawnDustCloud(k);
            Sprite.Sprite_SetX(j, Sprite.Sprite_GetX(k));
            Sprite.Sprite_SetY(j, Sprite.Sprite_GetY(k));
            sprite_state[k] = 0;
        }
    }

    public static void OpenGargoylesDomain()
    {
        Overworld.OpenGargoylesDomain();
    }
    public static int Sprite_SpawnDustCloud(int k)
    {
        int j = Sprite.Sprite_SpawnDynamically(k, 0xF2, out SpriteSpawnInfo info);
        if (j >= 0)
        {
            info.r2_y += (ushort)(GetRandomNumber() & 15);
            info.r0_x += (ushort)((GetRandomNumber() & 15) - 8);
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_subtype2[j] = 1;
        }
        return j;
    }

    // -----------------------------------------------------------------------
    // Sprite_37_Waterfall (line 11025)
    // -----------------------------------------------------------------------
    public static void Sprite_37_Waterfall(int k)
    {
        switch (sprite_subtype2[k])
        {
            case 0: Waterfall(k); break;
            case 1: Sprite_BatCrash(k); break;
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_38_EyeStatue (line 11032)
    // -----------------------------------------------------------------------
    public static void Sprite_38_EyeStatue(int k)
    {
        if (sprite_B[k] == 0)
        {
            PrepOamCoordsRet info = default;
            Sprite.Sprite_PrepOamCoord(k, ref info);
            if (Sprite.Sprite_ReturnIfInactive(k)) return;
            if (Sprite.Sprite_DirectionToFaceLink(k, out _) == 2 && sprite_unk2[k] == 9)
            {
                dung_flag_statechange_waterpuzzle++;
                sprite_B[k] = 1;
            }
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_3A_MagicBat (line 11045)
    // -----------------------------------------------------------------------
    private static readonly sbyte[] kMadBatter_RisingUp_XAccel = { -8, 7 };
    private static readonly sbyte[] kMadBatter_PseudoAttack_OamFlags = { 0xa, 4, 2, 4, 2, 0xa, 4, 2 };

    public static void Sprite_1C_Statue(int k)
    {
        if (sprite_D[k] != 0)
        {
            sprite_D[k] = 0;
            link_speed_setting = 0;
            bitmask_of_dragstate = 0;
        }
        if (sprite_delay_main[k] != 0)
        {
            sprite_D[k] = 1;
            bitmask_of_dragstate = 129;
            link_speed_setting = 8;
        }
        MovableStatue_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Statue_BlockSprites(k);
        dung_flag_statechange_waterpuzzle = 0;
        if (Statue_CheckForSwitch(k))
            dung_flag_statechange_waterpuzzle = 1;
        Sprite.Sprite_MoveXY(k);
        Sprite.Sprite_Get16BitCoords(k);
        Sprite.Sprite_CheckTileCollision2(k);
        Sprite.Sprite_ZeroVelocity_XY(k);
        int j;
        if (Sprite.Sprite_CheckDamageToLink_same_layer(k))
        {
            sprite_delay_main[k] = 7;
            Player.Sprite_RepelDash();
            if (sprite_delay_aux1[k] != 0)
            {
                Sprite.Sprite_NullifyHookshotDrag();
                return;
            }
            j = Sprite.Sprite_DirectionToFaceLink(k, out _);
            sprite_x_vel[k] = (byte)kMovableStatue_Xvel[j];
            sprite_y_vel[k] = (byte)kMovableStatue_Yvel[j];
        }
        else
        {
            if (sprite_delay_main[k] == 0)
                sprite_delay_aux1[k] = 13;
            j = 0;
            if ((ushort)(cur_sprite_x - link_x_coord + 16) < 35 &&
                (ushort)(cur_sprite_y - link_y_coord + 12) < 36 &&
                link_direction_facing == kMovableStatue_Dir[j = Sprite.Sprite_DirectionToFaceLink(k, out _)] &&
                link_is_running == 0)
            {
                link_is_near_moveable_statue = 1;
                sprite_A[k] = 1;
                if ((link_grabbing_wall & 2) == 0 || (kMovableStatue_Joypad[j] & joypad1H_last) == 0 || (link_x_vel | link_y_vel) == 0)
                    return;
                j ^= 1;
                sprite_x_vel[k] = (byte)kMovableStatue_Xvel[j];
                sprite_y_vel[k] = (byte)kMovableStatue_Yvel[j];
            }
            else
            {
                if (sprite_A[k] != 0)
                {
                    sprite_A[k] = 0;
                    link_speed_setting = 0;
                    link_grabbing_wall = 0;
                    link_is_near_moveable_statue = 0;
                    link_cant_change_direction &= unchecked((byte)~1);
                }
                return;
            }
        }
        if ((link_grabbing_wall & 2) == 0)
            Sprite.Sprite_NullifyHookshotDrag();
        if ((sprite_wallcoll[k] & 15) == 0 && sprite_delay_aux4[k] == 0)
        {
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0x22);
            sprite_delay_aux4[k] = 8;
        }
    }

    // -----------------------------------------------------------------------
    // Statue_CheckForSwitch (line 11286)
    // -----------------------------------------------------------------------
    private static readonly sbyte[] kMovableStatue_SwitchX = { 3, 12, 3, 12 };
    private static readonly sbyte[] kMovableStatue_SwitchY = { 3, 3, 12, 12 };

    public static bool Statue_CheckForSwitch(int k)
    {
        for (int j = 3; j >= 0; j--)
        {
            ushort x = (ushort)(Sprite.Sprite_GetX(k) + kMovableStatue_SwitchX[j]);
            ushort y = (ushort)(Sprite.Sprite_GetY(k) + kMovableStatue_SwitchY[j]);
            byte t = GetTileAttribute_ForSwitch(sprite_floor[k], x, y);
            if (t != 0x23 && t != 0x24 && t != 0x25 && t != 0x3b)
                return false;
        }
        return true;
    }

    // -----------------------------------------------------------------------
    // MovableStatue_Draw (line 11299)
    // -----------------------------------------------------------------------
    private static readonly Sprite.DrawMultipleData[] kMovableStatue_Dmd = {
        new(0, -8, 0x00c2, 0),
        new(8, -8, 0x40c2, 0),
        new(0,  0, 0x00c0, 2),
    };

    public static void MovableStatue_Draw(int k)
    {
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kMovableStatue_Dmd, 0, 3);
    }

    public static void Statue_BlockSprites(int k)
    {
        for (int j = ExtSpriteSlots.Last; j >= 0; j--)   // port: the sprites of the extra slots too (15 with none)
        {
            if (sprite_type[j] == 0x1c || j == k || ((j ^ frame_counter) & 1) != 0 || sprite_state[j] < 9)
                continue;
            int x = Sprite.Sprite_GetX(j), y = Sprite.Sprite_GetY(j);
            if ((ushort)(cur_sprite_x - x + 12) < 24 &&
                (ushort)(cur_sprite_y - y + 12) < 36)
            {
                sprite_F[j] = 4;
                ProjectSpeedRet pt = Sprite.Sprite_ProjectSpeedTowardsLocation(k, (ushort)x, (ushort)y, 32);
                sprite_y_recoil[j] = pt.y;
                sprite_x_recoil[j] = pt.x;
            }
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_72_FairyPond (line 11337)
    // -----------------------------------------------------------------------
    // kWishPond_X and kWishPond_Y defined in Part1

    public static void Sprite_72_FairyPond(int k)
    {
        if (sprite_A[k] != 0)
        {
            if (--sprite_C[k] == 0)
                sprite_state[k] = 0;
            sprite_graphics[k] = (byte)(sprite_C[k] >> 3);
            Sprite.Oam_AllocateFromRegionC(4);
            Sprite.SpriteDraw_SingleSmall(k);
            return;
        }
        if (sprite_B[k] != 0)
        {
            FaerieQueen_Draw(k);
            sprite_graphics[k] = (byte)(frame_counter >> 4 & 1);
            if ((frame_counter & 15) != 0) return;
            int j = Sprite.Sprite_SpawnDynamically(k, 0x72, out SpriteSpawnInfo info);
            if (j >= 0)
            {
                Sprite.Sprite_SetX(j, info.r0_x + kWishPond_X[GetRandomNumber() & 7]);
                Sprite.Sprite_SetY(j, info.r2_y + kWishPond_Y[GetRandomNumber() & 7]);
                sprite_C[j] = 31;
                sprite_A[j] = 31;
                sprite_flags2[j] = 0;
                sprite_flags3[j] = 0x48;
                sprite_oam_flags[j] = (byte)(0x48 & 0xf);
                sprite_B[j] = 1;
            }
            return;
        }
        PrepOamCoordsRet info2 = default;
        Sprite.Sprite_PrepOamCoord(k, ref info2);
        Sprite_WishPond2(k);
    }

    // -----------------------------------------------------------------------
    // Sprite_WishPond2 (line 11370)
    // -----------------------------------------------------------------------
    private static readonly Sprite.DrawMultipleData[] kWishPond2_Dmd = {
        new(32, -64, 0x0024, 0), new(32, -56, 0x0034, 0),
        new(32, -64, 0x0024, 0), new(32, -56, 0x0034, 0),
        new(32, -64, 0x0024, 2), new(32, -64, 0x0024, 2),
        new(32, -64, 0x0024, 2), new(32, -64, 0x0024, 2),
    };

    public static void Sprite_WishPond2(int k)
    {
        WishPond2_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (!RoomStore.RoomByte(dungeon_room_index, 21))
            Sprite_WishPond3(k);
        else if (GameHost.Menus.HappinessPondSells)
            HappinessPond_PutOutWares(k);   // port: a shop there (Api.Shops)
        else
            Sprite_HappinessPond(k);
    }

    public static void WishPond2_Draw(int k)
    {
        if (RoomStore.RoomByte(dungeon_room_index, 21)) return;
        byte t = sprite_ai_state[k];
        if (t != 5 && t != 6 && t != 11 && t != 12) return;
        int g = sprite_graphics[k];
        byte f = kWishPond2_OamFlags[g];
        if (f == 0xff) f = 5;
        sprite_oam_flags[k] = (byte)((f & 7) * 2);
        Sprite.Sprite_DrawMultiple(k, kWishPond2_Dmd, (Misc.kReceiveItem_Tab1[g] >> 1) * 4, 4);
    }

    // These are complex WishPond state machines - minimal stubs for now
    // that handle the core state transitions without crashing.
    private static byte[] kWishPondMsgs => VersionTables.Bytes("kWishPondMsgs", kWishPondMsgs_Own);
    private static readonly byte[] kWishPondMsgs_Own = { 0x8f, 0x90, 0x92, 0x91, 0x93 };
    // port: Game.Rules.World.PondsTakeBottles: no question asked, Link's first empty bottle thrown in when he comes near
    private static void WishPond_TakesBottles(int k)
    {
        if (!Sprite_CheckDamageToLink_same_layer(k))
            return;
        Player.Link_CancelDash();
        for (int bottle = 0; bottle < 4; bottle++)
            if (g_ram[0xF35C + bottle] == 2)
            {
                Player.Link_ResetProperties_A();
                sprite_ai_state[k] = 2;
                link_direction_facing = 0;
                flag_is_link_immobilized = 1;
                choice_in_multiselect_box = (byte)(0x1c + bottle);
                sprite_head_dir[k] = 0;
                return;
            }
        Sprite.Sprite_ShowMessageOnContact(k, 0x153);
        sprite_ai_state[k] = 10;
        sprite_head_dir[k] = 0;
    }

    // port: GameFaults.SlowPondFairies: the wait before the fairy, and one step of her light every so many frames
    private static byte PondWait => (byte)(GameFaults.Corrected(GameFaults.SlowPondFairies) ? 0x30 : 255);
    private static int PondFade => GameFaults.Corrected(GameFaults.SlowPondFairies) ? 3 : 7;

    public static void Sprite_WishPond3(int k)
    {
        int j;

        switch (sprite_ai_state[k]) {
        case 0:
            flag_is_link_immobilized = 0;
            if (sprite_delay_main[k] != 0 || Sprite.Sprite_CheckIfLinkIsBusy())
                return;
            if (GameHost.World.PondsTakeBottles) {   // port: Game.Rules.World
                WishPond_TakesBottles(k);
                return;
            }
            if ((Sprite.Sprite_ShowMessageOnContact(k, 0x14a) & 0x100) != 0) {
                sprite_ai_state[k] = 1;
                Player.Link_ResetProperties_A();
                link_direction_facing = 0;
                sprite_head_dir[k] = 0;
            }
            break;
        case 1:
            if (choice_in_multiselect_box == 0) {
                Sprite.Sprite_ShowMessageUnconditional(0x8a);
                sprite_ai_state[k] = 2;
                flag_is_link_immobilized = 1;
            } else {
                Sprite.Sprite_ShowMessageUnconditional(0x14b);
                sprite_ai_state[k] = 0;
                sprite_delay_main[k] = 255;
            }
            break;
        case 2: {
            sprite_ai_state[k] = 3;
            j = choice_in_multiselect_box;
            sprite_C[k] = (byte)j;
            byte item = g_ram[0xF340 + j];
            g_ram[0xF340 + j] = 0;
            byte t = kWishPondItemData[kWishPondItemOffs[j] + ((j == 3 || j == 32) ? 1 : item) - 1];
            Ancilla.AncillaAdd_TossedPondItem(0x28, t, 4);
            Hud.Hud_RefreshIcon();
            sprite_graphics[k] = t;
            sprite_D[k] = item;
            sprite_delay_main[k] = PondWait;
            break;
        }
        case 3:
            if (sprite_delay_main[k] == 0) {
                int j2 = Sprite.Sprite_SpawnDynamically(k, 0x72, out Sprite.SpriteSpawnInfo info);
                Sprite.Sprite_SetX(j2, info.r0_x);
                Sprite.Sprite_SetY(j2, (ushort)(info.r2_y - 80));
                music_control = 0x1b;
                last_music_control = 0;
                sprite_B[j2] = 1;
                LoadGfx.Palette_AssertTranslucencySwap();
                LoadGfx.PaletteFilter_WishPonds();
                sprite_E[k] = (byte)j2;
                sprite_ai_state[k] = 4;
                sprite_delay_main[k] = 255;
            }
            break;
        case 4:
            if ((frame_counter & PondFade) == 0) {
                LoadGfx.PaletteFilter_SP5F();
                if ((byte)palette_filter_countdown == 0) {
                    Sprite.Sprite_ShowMessageUnconditional(0x8b);
                    LoadGfx.Palette_RevertTranslucencySwap();
                    TS_copy = 0;
                    CGADSUB_copy = 0x20;
                    flag_update_cgram_in_nmi++;
                    sprite_ai_state[k] = 5;
                }
            }
            break;
        case 5:
            if (choice_in_multiselect_box == 0) {
                sprite_ai_state[k] = 6;
            } else {
                sprite_ai_state[k] = 11;
            }
            break;
        case 6:
            sprite_ai_state[k] = 7;
            if (ParallelWorlds.On) {
                ParallelWorlds.FairyAnswers(k);
                return;
            }
            if (savegame_is_darkworld == 0) {
                if (sprite_graphics[k] == 12) {
                    sprite_graphics[k] = 42;
                    sprite_head_dir[k] = 1;
                } else if (sprite_graphics[k] == 4) {
                    sprite_graphics[k] = 5;
                    sprite_head_dir[k] = 2;
                } else if (sprite_graphics[k] == 22) {
                    sprite_graphics[k] = 44;
                    sprite_head_dir[k] = 3;
                } else {
                    Sprite.Sprite_ShowMessageUnconditional(0x14d);
                    return;
                }
            } else {
                if (sprite_graphics[k] == 58) {
                    sprite_graphics[k] = 59;
                    sprite_head_dir[k] = 4;
                    Sprite.Sprite_ShowMessageUnconditional(0x14f);
                    return;
                } else if (sprite_graphics[k] == 2) {
                    sprite_graphics[k] = 3;
                    sprite_head_dir[k] = 5;
                } else if (sprite_graphics[k] == 22) {
                    sprite_graphics[k] = 44;
                    sprite_head_dir[k] = 3;
                } else {
                    Sprite.Sprite_ShowMessageUnconditional(0x14d);
                    return;
                }
            }
            Sprite.Sprite_ShowMessageUnconditional(0x8c);
            break;
        case 7:
            if (sprite_C[k] == 3)
                g_ram[0xF340 + sprite_C[k]] = sprite_D[k];
            LoadGfx.Palette_AssertTranslucencySwap();
            TS_copy = 2;
            CGADSUB_copy = 0x30;
            flag_update_cgram_in_nmi++;
            sprite_ai_state[k] = 8;
            break;
        case 8:
            if ((frame_counter & PondFade) == 0) {
                LoadGfx.PaletteFilter_SP5F();
                if ((byte)palette_filter_countdown == 30) {
                    sprite_state[sprite_E[k]] = 0;
                } else if ((byte)palette_filter_countdown == 0) {
                    sprite_ai_state[k] = 9;
                }
            }
            break;
        case 9:
            LoadGfx.PaletteFilter_RestoreSP5F();
            LoadGfx.Palette_RevertTranslucencySwap();
            item_receipt_method = 2;
            Player.Link_ReceiveItem(sprite_graphics[k], 0);
            sprite_ai_state[k] = 10;
            break;
        case 10: {
            if (sprite_head_dir[k] != 0)
                Sprite.Sprite_ShowMessageUnconditional(kWishPondMsgs[sprite_head_dir[k] - 1]);
            sprite_ai_state[k] = 0;
            sprite_delay_main[k] = 255;
            break;
        }
        case 11:
            Sprite.Sprite_ShowMessageUnconditional(0x8d);
            sprite_ai_state[k] = 12;
            break;
        case 12:
            if (choice_in_multiselect_box == 0)
                sprite_ai_state[k] = 13;
            else
                sprite_ai_state[k] = 6;
            break;
        case 13:
            Sprite.Sprite_ShowMessageUnconditional(0x8e);
            sprite_ai_state[k] = 7;
            break;
        }
    }

    private static readonly byte[] kHappinessPondCost = { 5, 20, 25, 50 };
    private static readonly byte[] kHappinessPondCostHex = { 5, 0x20, 0x25, 0x50 };
    private static byte[] kMaxBombsForLevelHex => VersionTables.Bytes("kMaxBombsForLevelHex", kMaxBombsForLevelHex_Own);
    private static readonly byte[] kMaxBombsForLevelHex_Own = { 0x10, 0x15, 0x20, 0x25, 0x30, 0x35, 0x40, 0x50 };
    private static byte[] kMaxArrowsForLevelHex => VersionTables.Bytes("kMaxArrowsForLevelHex", kMaxArrowsForLevelHex_Own);
    private static readonly byte[] kMaxArrowsForLevelHex_Own = { 0x30, 0x35, 0x40, 0x45, 0x50, 0x55, 0x60, 0x70 };
    private static readonly ushort[] kHappinessPondLuckMsg = { 0x150, 0x151, 0x152, 0x153 };
    private static readonly byte[] kHappinessPondLuck = { 1, 0, 0, 2 };
    public static void Sprite_HappinessPond(int k)  // 86c44c
    {
        switch (sprite_ai_state[k]) {
        case 0:
            flag_is_link_immobilized = 0;
            if (sprite_delay_main[k] != 0 || Sprite.Sprite_CheckIfLinkIsBusy())
                return;
            if ((Sprite.Sprite_ShowMessageOnContact(k, 0x89) & 0x100) != 0) {
                sprite_ai_state[k] = 1;
                Player.Link_ResetProperties_A();
                Ancilla.Ancilla_TerminateSparkleObjects();
                link_direction_facing = 0;
            }
            break;
        case 1:
            if (choice_in_multiselect_box == 0) {
                int i = (link_bomb_upgrades | link_arrow_upgrades) != 0 ? 1 : 0;
                sprite_graphics[k] = (byte)(i * 2);
                Ram.Set_dialogue_number(0, kHappinessPondCostHex[i * 2]);  // WORD(dialogue_number[0]) = WORD(kHappinessPondCostHex[i * 2])
                Ram.Set_dialogue_number(1, kHappinessPondCostHex[i * 2 + 1]);
                PondGifts.Offer(k);   // port: bigger ones
                Sprite.Sprite_ShowMessageUnconditional(0x14e);
                sprite_ai_state[k] = 2;
                flag_is_link_immobilized = 1;
            } else {
                HappinessPond_show_later_msg(k);
            }
            break;
        case 2: {
            if (PondGifts.Offered(k)) {   // port
                if (!PondGifts.Take(k, choice_in_multiselect_box))
                    HappinessPond_show_later_msg(k);
                break;
            }
            int i = sprite_graphics[k] + choice_in_multiselect_box;
            Ram.Set_dialogue_number(1, kHappinessPondCostHex[i]);
            if (link_rupees_goal < kHappinessPondCost[i]) {
                HappinessPond_show_later_msg(k);
            } else {
                sprite_D[k] = kHappinessPondCost[i];
                sprite_head_dir[k] = (byte)i;
                sprite_ai_state[k] = 3;
            }
            break;
        }
        case 3: {
            sprite_delay_main[k] = 80;
            int i = sprite_D[k];
            link_rupees_goal -= (ushort)i;
            link_rupees_in_pond += (byte)i;
            Ancilla.AddHappinessPondRupees(sprite_head_dir[k]);
            if (PondGifts.Wishes(k) != 0) {   // port: (counted in the pond until the fairy comes)
                sprite_ai_state[k] = 5;
                return;
            }
            if (link_rupees_in_pond >= 100) {
                link_rupees_in_pond -= 100;
                sprite_ai_state[k] = 5;
                return;
            }
            Ram.Set_dialogue_number(0, (byte)((link_rupees_in_pond / 10) * 16 + (link_rupees_in_pond % 10)));
            sprite_ai_state[k] = 4;
            break;
        }
        case 4:
            if (sprite_delay_main[k] == 0) {
                Sprite.Sprite_ShowMessageUnconditional(0x94);
                sprite_ai_state[k] = 13;
            }
            break;
        case 5:
            if (sprite_delay_main[k] == 0) {
                if (PondGifts.Wishes(k) != 0)
                    link_rupees_in_pond -= 100;   // port: the first upgrade's
                int j = Sprite.Sprite_SpawnDynamically(k, 0x72, out SpriteSpawnInfo info);
                Sprite.Sprite_SetX(j, info.r0_x);
                Sprite.Sprite_SetY(j, (ushort)(info.r2_y - 80));
                music_control = 0x1b;
                last_music_control = 0;
                sprite_B[j] = 1;
                LoadGfx.Palette_AssertTranslucencySwap();
                LoadGfx.PaletteFilter_WishPonds();
                sprite_E[k] = (byte)j;
                sprite_ai_state[k] = 6;
                sprite_delay_main[k] = 255;
            }
            break;
        case 6:
            if ((frame_counter & 7) == 0) {
                LoadGfx.PaletteFilter_SP5F();
                if ((byte)palette_filter_countdown == 0) {
                    Sprite.Sprite_ShowMessageUnconditional(0x95);
                    LoadGfx.Palette_RevertTranslucencySwap();
                    TS_copy = 0;
                    CGADSUB_copy = 0x20;
                    flag_update_cgram_in_nmi++;
                    sprite_ai_state[k] = 7;
                }
            }
            break;
        case 7:
            if (choice_in_multiselect_box == 0)
                sprite_ai_state[k] = 8;
            else
                sprite_ai_state[k] = 12;
            break;
        case 8: {
            int i = link_bomb_upgrades + 1;
            if (i != 8) {
                i += PondGifts.MoreUpgrades(k, i);   // port
                link_bomb_upgrades = (byte)i;
                link_bomb_filler = kMaxBombsForLevelHex[i];
                Ram.Set_dialogue_number(0, link_bomb_filler);
                Sprite.Sprite_ShowMessageUnconditional(0x96);
            } else {
                link_rupees_goal += 100;
                Sprite.Sprite_ShowMessageUnconditional(0x98);
            }
            sprite_ai_state[k] = 9;
            break;
        }
        case 9:
            LoadGfx.Palette_AssertTranslucencySwap();
            TS_copy = 2;
            CGADSUB_copy = 0x30;
            flag_update_cgram_in_nmi++;
            sprite_ai_state[k] = 10;
            break;
        case 10:
            if ((frame_counter & 7) == 0) {
                LoadGfx.PaletteFilter_SP5F();
                if ((byte)palette_filter_countdown == 30) {
                    sprite_state[sprite_E[k]] = 0;
                } else if ((byte)palette_filter_countdown == 0) {
                    sprite_ai_state[k] = 11;
                }
            }
            break;
        case 11:
            LoadGfx.PaletteFilter_RestoreSP5F();
            LoadGfx.Palette_RevertTranslucencySwap();
            sprite_ai_state[k] = 0;
            sprite_delay_main[k] = 255;
            break;
        case 12: {
            int i = link_arrow_upgrades + 1;
            if (i != 8) {
                i += PondGifts.MoreUpgrades(k, i);   // port
                link_arrow_upgrades = (byte)i;
                link_arrow_filler = kMaxArrowsForLevelHex[i];
                Ram.Set_dialogue_number(0, link_arrow_filler);
                Sprite.Sprite_ShowMessageUnconditional(0x97);
            } else {
                link_rupees_goal += 100;
                Sprite.Sprite_ShowMessageUnconditional(0x98);
            }
            sprite_ai_state[k] = 9;
            break;
        }
        case 13:
            Sprite.Sprite_ShowMessageUnconditional(0x154);
            sprite_ai_state[k] = 14;
            break;
        case 14: {
            int i = Misc.GetRandomNumber() & 3;
            item_drop_luck = kHappinessPondLuck[i];
            luck_kill_counter = 0;
            Sprite.Sprite_ShowMessageUnconditional(kHappinessPondLuckMsg[i]);
            sprite_ai_state[k] = 0;
            sprite_delay_main[k] = 255;
            break;
        }
        }
    }
    // C: show_later_msg label of Sprite_HappinessPond
    private static void HappinessPond_show_later_msg(int k)
    {
        Sprite.Sprite_ShowMessageUnconditional(0x14c);
        sprite_ai_state[k] = 0;
        sprite_delay_main[k] = 255;
    }

    // -----------------------------------------------------------------------
    // FaerieQueen_Draw (line 11572)
    // -----------------------------------------------------------------------
    private static readonly byte[] kFaerieQueen_Draw_X = {
        0, 16, 0, 8, 16, 24, 0,  8, 16, 24, 0, 16, 0, 16, 0, 8, 16, 24, 0, 8, 16, 24, 0, 16,
    };
    private static readonly byte[] kFaerieQueen_Draw_Y = {
        0,  0, 16, 16, 16, 16, 24, 24, 24, 24, 32, 32, 0, 0, 16, 16, 16, 16, 24, 24, 24, 24, 32, 32,
    };
    private static readonly byte[] kFaerieQueen_Draw_Char = {
        0xc7, 0xc7, 0xcf, 0xca, 0xca, 0xcf, 0xdf, 0xda, 0xda, 0xdf, 0xcb, 0xcb, 0xcd, 0xcd, 0xc9, 0xca,
        0xca, 0xc9, 0xd9, 0xda, 0xda, 0xd9, 0xcb, 0xcb,
    };
    private static readonly byte[] kFaerieQueen_Draw_FlagsArr = {
        0, 0x40, 0, 0, 0x40, 0x40, 0, 0, 0x40, 0x40, 0, 0x40, 0, 0x40, 0, 0, 0x40, 0x40, 0, 0, 0x40, 0x40, 0, 0x40,
    };
    private static readonly byte[] kFaerieQueen_Draw_Big = {
        2, 2, 0, 0, 0, 0, 0, 0, 0, 0, 2, 2, 2, 2, 0, 0, 0, 0, 0, 0, 0, 0, 2, 2,
    };
    private static readonly Sprite.DrawMultipleData[] kFaerieQueen_Dmd = {
        new( 0,  0, 0x00e9, 2), new(16,  0, 0x40e9, 2),
        new( 0,  0, 0x00e9, 2), new(16,  0, 0x40e9, 2),
        new( 0,  0, 0x00e9, 2), new(16,  0, 0x40e9, 2),
        new( 0, 16, 0x00eb, 2), new(16, 16, 0x40eb, 2),
        new( 0, 32, 0x00ed, 2), new(16, 32, 0x40ed, 2),
        new( 0,  0, 0x00ef, 0), new(24,  0, 0x40ef, 0),
        new( 0,  8, 0x00ff, 0), new(24,  8, 0x40ff, 0),
        new( 0,  0, 0x00e9, 2), new(16,  0, 0x40e9, 2),
        new( 0, 16, 0x00eb, 2), new(16, 16, 0x40eb, 2),
        new( 0, 32, 0x00ed, 2), new(16, 32, 0x40ed, 2),
    };

    public static void FaerieQueen_Draw(int k)  // 86cb26
    {
        if (savegame_is_darkworld == 0)
        {
            PrepOamCoordsRet info = default;
            if (Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info))
                return;
            int oam = Oam.GetOamCurPtr();
            int g = sprite_graphics[k];
            for (int i = 11; i >= 0; i--, oam += 4)
            {
                int j = g * 12 + i;
                Oam.SetOamPlain(oam, (byte)(kFaerieQueen_Draw_X[j] + info.x), (byte)(kFaerieQueen_Draw_Y[j] + info.y),
                                kFaerieQueen_Draw_Char[j], (byte)(info.flags | kFaerieQueen_Draw_FlagsArr[j]), kFaerieQueen_Draw_Big[j]);
            }
            Sprite.Sprite_CorrectOamEntries(k, 11, 0xff);
        }
        else
        {
            Sprite.Sprite_DrawMultiple(k, kFaerieQueen_Dmd, sprite_graphics[k] * 10, 10);
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_71_Leever (line 11628)
    // -----------------------------------------------------------------------
    private static readonly byte[] kLeever_EmergeGfx = { 10, 9, 8, 7, 6, 5, 4, 3, 2, 1, 2, 1, 2, 1, 0, 0 };
    private static readonly byte[] kLeever_AttackGfx = { 9, 10, 11, 12 };
    private static readonly byte[] kLeever_AttackSpd = { 12, 8 };

    // -----------------------------------------------------------------------
    // Sprite_D8_Heart (line 11744)
    // -----------------------------------------------------------------------
    // kHeartRefill_AccelX and kHeartRefill_VelTarget defined in Part1

    public static void Sprite_D8_Heart(int k)
    {
        if (Sprite.SpriteDraw_AbsorbableTransient(k, true)) return;
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_CheckAbsorptionByPlayer(k);
        if (sprite_state[k] == 0 && (enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0) return;
        if (Sprite.Sprite_HandleDraggingByAncilla(k)) return;
        Sprite.Sprite_MoveXY(k);
        Sprite.Sprite_MoveZ(k);
        if (sign8(sprite_z[k]))
        {
            sprite_z[k] = 0;
            sprite_ai_state[k]++;
            sprite_graphics[k] = 0;
        }
        sprite_oam_flags[k] &= unchecked((byte)~0x40);
        if (!sign8((sbyte)sprite_x_vel[k]))
            sprite_oam_flags[k] |= 0x40;
        int state = sprite_ai_state[k] >= 3 ? 3 : sprite_ai_state[k];
        switch (state)
        {
            case 0: // InitializeAscent
                sprite_ai_state[k]++;
                sprite_delay_main[k] = 18;
                sprite_z_vel[k] = 20;
                sprite_graphics[k] = 1;
                sprite_D[k] = 0;
                break;
            case 1: // BeginDescending
                if (sprite_delay_main[k] != 0)
                    sprite_z_vel[k]--;
                else
                {
                    sprite_ai_state[k]++;
                    sprite_z_vel[k] = 253;
                    sprite_x_vel[k] = 0;
                }
                break;
            case 2: // GlideGroundward
                if (sprite_delay_main[k] == 0)
                {
                    int j = sprite_D[k] & 1;
                    sprite_x_vel[k] = (byte)(sprite_x_vel[k] + kHeartRefill_AccelX[j]);
                    if (sprite_x_vel[k] == (byte)kHeartRefill_VelTarget[j])
                    {
                        sprite_D[k]++;
                        sprite_delay_main[k] = 8;
                    }
                }
                break;
            case 3: // Grounded
                sprite_z_vel[k] = sprite_x_vel[k] = sprite_y_vel[k] = 0;
                break;
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_E3_Fairy (line 11801)
    // -----------------------------------------------------------------------
    public static void Sprite_E3_Fairy(int k)
    {
        sprite_ignore_projectile[k] = 1;
        if (sprite_ai_state[k] == 0)
        {
            if (player_is_indoors == 0) sprite_obj_prio[k] = 48;
            if (Sprite.SpriteDraw_AbsorbableTransient(k, true)) return;
        }
        Fairy_CheckIfTouchable(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        switch (sprite_ai_state[k])
        {
            case 0: // normal
                if (sprite_delay_aux4[k] == 0)
                {
                    if (Sprite.Sprite_CheckDamageToLink(k))
                        Sprite.Sprite_HandleAbsorptionByPlayer(k);
                    else if ((Sprite.Sprite_CheckDamageFromLink(k) & Sprite.kCheckDamageFromPlayer_Ne) != 0 && !GameHost.Items.NoFairyCatching)   // port: Game.ItemFunctions
                    {
                        sprite_ai_state[k]++;
                        Sprite.Sprite_ShowMessageUnconditional(0xc9);
                        return;
                    }
                }
                if (sprite_state[k] == 0 && (enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0) return;
                if (Sprite.Sprite_HandleDraggingByAncilla(k)) return;
                Faerie_HandleMovement(k);
                break;
            case 1: // capture
                if (choice_in_multiselect_box == 0)
                {
                    int j = SpriteMain.Sprite_Find_EmptyBottle();
                    if (j >= 0)
                    {
                        Ram.Set_link_bottle_info(j, 6);
                        Hud.Hud_RefreshIcon();
                        sprite_state[k] = 0;
                        return;
                    }
                    Sprite.Sprite_ShowMessageUnconditional(0xca);
                }
                sprite_delay_aux4[k] = 48;
                sprite_ai_state[k] = 0;
                break;
        }
    }

    public static void Fairy_CheckIfTouchable(int k)
    {
        if (submodule_index == 2 && (dialogue_message_index == 0xc9 || dialogue_message_index == 0xca))
            sprite_delay_aux4[k] = 40;
    }

    // -----------------------------------------------------------------------
    // Faerie_HandleMovement (line 25836)
    // -----------------------------------------------------------------------
    public static void Faerie_HandleMovement(int k)
    {
        sprite_graphics[k] = (byte)(frame_counter >> 3 & 1);
        if (player_is_indoors != 0 && sprite_delay_aux1[k] == 0)
        {
            if ((Sprite.Sprite_CheckTileCollision(k) & 3) != 0)
            {
                sprite_x_vel[k] = (byte)(-(sbyte)sprite_x_vel[k]);
                sprite_D[k] = (byte)(-(sbyte)sprite_D[k]);
                sprite_delay_aux1[k] = 32;
            }
            if ((sprite_wallcoll[k] & 12) != 0)
            {
                sprite_y_vel[k] = (byte)(-(sbyte)sprite_y_vel[k]);
                sprite_A[k] = (byte)(-(sbyte)sprite_A[k]);
                sprite_delay_aux1[k] = 32;
            }
        }
        if (sprite_x_vel[k] != 0)
        {
            if (sign8((sbyte)sprite_x_vel[k]))
                sprite_oam_flags[k] &= unchecked((byte)~0x40);
            else
                sprite_oam_flags[k] |= 0x40;
        }
        Sprite.Sprite_MoveXY(k);
        if ((frame_counter & 63) == 0)
        {
            ushort x = (ushort)((link_x_coord & ~0xff) + GetRandomNumber());
            ushort y = (ushort)((link_y_coord & ~0xff) + GetRandomNumber());
            ProjectSpeedRet pt = Sprite.Sprite_ProjectSpeedTowardsLocation(k, x, y, 16);
            sprite_A[k] = pt.y;
            sprite_D[k] = pt.x;
        }
        if ((frame_counter & 15) == 0)
        {
            sprite_y_vel[k] = (byte)(((sbyte)sprite_A[k] + (sbyte)sprite_y_vel[k]) >> 1);
            sprite_x_vel[k] = (byte)(((sbyte)sprite_D[k] + (sbyte)sprite_x_vel[k]) >> 1);
        }
        Sprite.Sprite_MoveZ(k);
        sprite_z_vel[k] = (byte)(sprite_z_vel[k] + ((GetRandomNumber() & 1) != 0 ? -1 : 1));
        if (sprite_z[k] < 8)
        {
            sprite_z[k] = 8;
            sprite_z_vel[k] = 5;
        }
        else if (sprite_z[k] >= 24)
        {
            sprite_z[k] = 24;
            sprite_z_vel[k] = unchecked((byte)-5);
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_E4_SmallKey (line 11853)
    // -----------------------------------------------------------------------
    private static readonly ushort[] kAbsorbBigKey = { 0x40, 0x20 };

    public static void Sprite_E4_SmallKey(int k)
    {
        if ((dung_savegame_state_bits & (kAbsorbBigKey[sprite_die_action[k]] << 8)) != 0)
        {
            sprite_state[k] = 0;
            return;
        }
        Sprite.Sprite_DrawRippleIfInWater(k);
        if (Sprite.SpriteDraw_AbsorbableTransient(k, false)) return;
        if (GameHost.ItemFlow.DrawsItemLook(k)) {   // port: a mod's item shown instead
            g_ram[oam_cur_ptr + 1] = 0xf0;
            if (sprite_type[k] == 0xe4)   // the small key: thin and tall, two halves
                g_ram[oam_cur_ptr + 5] = 0xf0;
        }
        Sprite_Absorbable_Main(k);
    }

    // -----------------------------------------------------------------------
    // Sprite_D9_GreenRupee (line 11864)
    // -----------------------------------------------------------------------
    public static void Sprite_D9_GreenRupee(int k)
    {
        Sprite.Sprite_DrawRippleIfInWater(k);
        if (Sprite.SpriteDraw_AbsorbableTransient(k, true)) return;
        if (PotFinds.At(k) >= 0 && GameHost.ItemFlow.DrawsItemLook(k))   // port: what a mod put in a pot, shown as it is
            g_ram[oam_cur_ptr + 1] = g_ram[oam_cur_ptr + 5] = 0xf0;
        Sprite_Absorbable_Main(k);
    }

    // -----------------------------------------------------------------------
    // Sprite_Absorbable_Main (line 11871)
    // -----------------------------------------------------------------------
    public static void Sprite_Absorbable_Main(int k)
    {
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_MoveZ(k);
        Sprite.Sprite_MoveXY(k);
        if (sprite_delay_aux3[k] == 0)
        {
            Sprite.Sprite_CheckTileCollision2(k);
            Sprite.Sprite_BounceOffWall(k);
        }
        sprite_z_vel[k] -= 2;
        if (sign8(sprite_z[k]))
        {
            sprite_z[k] = 0;
            sprite_x_vel[k] = (byte)((sbyte)sprite_x_vel[k] >> 1);
            sprite_y_vel[k] = (byte)((sbyte)sprite_y_vel[k] >> 1);
            byte t = (byte)(-(sbyte)sprite_z_vel[k]);
            t >>= 1;
            if (t < 9)
            {
                sprite_z_vel[k] = sprite_x_vel[k] = sprite_y_vel[k] = 0;
            }
            else
            {
                sprite_z_vel[k] = t;
                if (sprite_I[k] == 8 || sprite_I[k] == 9)
                {
                    sprite_z_vel[k] = 0;
                    int j = Sprite.Sprite_SpawnSmallSplash(k);
                    if (j >= 0 && (sprite_flags3[k] & 0x20) != 0) {
                        // wtf carry propagation
                        Sprite.Sprite_SetX(j, Sprite.Sprite_GetX(j) - 4);
                        Sprite.Sprite_SetY(j, Sprite.Sprite_GetY(j) - 4);
                    }
                }
                else
                {
                    if (sprite_type[k] >= 0xe4 && player_is_indoors != 0)
                        Misc.SpriteSfx_QueueSfx2WithPan(k, 5);
                }
            }
        }
        if (Sprite.Sprite_HandleDraggingByAncilla(k)) return;
        Sprite.Sprite_CheckAbsorptionByPlayer(k);
    }

    // -----------------------------------------------------------------------
    // Sprite_08_Octorok (line 11910)
    // -----------------------------------------------------------------------
    private static readonly byte[] kOctorock_Tab0 = {
        0, 2, 2, 2, 1, 1, 1, 0, 0, 0, 0, 0, 2, 2, 2, 2, 2, 1, 1, 0,
    };
    private static readonly byte[] kOctorock_Tab1 = { 2, 2, 2, 2, 2, 2, 2, 2, 1, 0 };
    private static readonly byte[] kOctorock_NextDir = { 2, 3, 1, 0 };
    private static readonly byte[] kOctorock_Dir = { 3, 2, 0, 1 };
    private static readonly sbyte[] kOctorock_Xvel = { 24, -24, 0, 0 };
    private static readonly sbyte[] kOctorock_Yvel = { 0, 0, 24, -24 };
    private static readonly byte[] kOctorock_OamFlags = { 0x40, 0, 0, 0 };

    // -----------------------------------------------------------------------
    //  4-Way Shooter
    // -----------------------------------------------------------------------

    static void Sprite_C6_4WayShooter(int k) {
        ReadOnlySpan<sbyte> kX = [12, -12, 0, 0];
        ReadOnlySpan<sbyte> kY = [0, 0, 12, -12];
        ReadOnlySpan<sbyte> kXYvel = [0, 0, 40, -40, 0, 0];
        var info = new Sprite.PrepOamCoordsRet();
        Sprite_PrepOamCoord(k, ref info);
        if (Sprite_ReturnIfInactive(k)) return;
        if (sprite_delay_main[k] == (ParallelWorlds.On ? 5 : 24)) {
            int j = Sprite_SpawnFireball(k);
            if (j >= 0) {
                sprite_defl_bits[j] |= 8;
                sprite_bump_damage[j] = 4;
                int i = Sprite_DirectionToFaceLink(j, out _);
                if (!ParallelWorlds.On) {   // (1D:C887: straight at Link)
                    sprite_x_vel[j] = (byte)kXYvel[i + 2];
                    sprite_y_vel[j] = (byte)kXYvel[i];
                }
                Sprite_SetX(j, (ushort)(Sprite_GetX(j) + kX[i]));
                Sprite_SetY(j, (ushort)(Sprite_GetY(j) + kY[i]));
            }
        } else if (sprite_delay_main[k] == 0) {
            if (button_b_frames != 0 && sprite_floor[k] == link_is_on_lower_level)
                sprite_delay_main[k] = (byte)(ParallelWorlds.On ? 12 : 32);
        }
    }

    // -----------------------------------------------------------------------
    //  Boulder
    // -----------------------------------------------------------------------

    static void Sprite_C2_Boulder(int k) {
        if (player_is_indoors == 0) { Boulder_OutdoorsMain(k); return; }
        if (byte_7E0FC6 < 3) SpriteDraw_SingleSmall(k);
        if (Sprite_ReturnIfInactive(k)) return;
        sprite_oam_flags[k] = (byte)(frame_counter << 2 & 0xc0);
        Sprite_MoveXYZ(k);
        if (((k ^ frame_counter) & 3) != 0) return;
        if ((ushort)(cur_sprite_x - link_x_coord + 4) < 16 && (ushort)(cur_sprite_y - link_y_coord - 4) < 12)
            Sprite_AttemptDamageToLinkPlusRecoil(k);
        if (((k ^ frame_counter) & 3) == 0 && Sprite_CheckTileCollision(k) != 0)
            sprite_state[k] = 0;
    }

    static void Boulder_OutdoorsMain(int k) {
        ReadOnlySpan<sbyte> kZvel = [32, 48];
        ReadOnlySpan<sbyte> kYvel = [8, 32];
        ReadOnlySpan<sbyte> kXvel = [24, 16, -24, -16];
        sprite_obj_prio[k] = 0x30;
        Boulder_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        sprite_subtype2[k] = (byte)(sprite_subtype2[k] - sprite_D[k]);
        Sprite_CheckDamageToAndFromLink(k);
        Sprite_MoveXYZ(k);
        sprite_z_vel[k] = (byte)(sprite_z_vel[k] - 2);
        if (sign8(sprite_z[k])) {
            sprite_z[k] = 0;
            int j = Sprite_CheckTileCollision(k) != 0 ? 1 : 0;
            sprite_z_vel[k] = (byte)kZvel[j];
            sprite_y_vel[k] = (byte)kYvel[j];
            j += (GetRandomNumber() & 1) * 2;
            sprite_x_vel[k] = (byte)kXvel[j];
            sprite_D[k] = (byte)((j & 2) - 1);
            Misc.SpriteSfx_QueueSfx2WithPan(k, 0xb);
        }
    }

    static void Boulder_Draw(int k) {
        DrawMultipleData[] kDmd = {
            new(-8, -8, 0x01cc, 2), new(8, -8, 0x01ce, 2), new(-8, 8, 0x01ec, 2), new(8, 8, 0x01ee, 2),
            new(-8, -8, 0x41ce, 2), new(8, -8, 0x41cc, 2), new(-8, 8, 0x41ee, 2), new(8, 8, 0x41ec, 2),
            new(-8, -8, 0xc1ee, 2), new(8, -8, 0xc1ec, 2), new(-8, 8, 0xc1ce, 2), new(8, 8, 0xc1cc, 2),
            new(-8, -8, 0x81ec, 2), new(8, -8, 0x81ee, 2), new(-8, 8, 0x81cc, 2), new(8, 8, 0x81ce, 2),
        };
        Sprite_DrawMultiple(k, kDmd, (sprite_subtype2[k] >> 3 & 3) * 4, 4);
        Sprite_DrawLargeShadow2(k);
    }

    static void Sprite_DrawLargeShadow2(int k) {
        int z = sprite_z[k] >> 3;
        Sprite.SpriteDraw_BigShadow(k, z > 4 ? 4 : z);
    }

    static void Sprite_95_LaserEyeLeft(int k)
    {
        if (sprite_A[k] != 0)
        {
            Sprite_LaserBeam(k);
            return;
        }
        LaserEye_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        switch (sprite_ai_state[k])
        {
            case 0: // monitor firing zone
                if (sprite_head_dir[k] == 0 && sprite_D[k] != kLaserEye_Dirs[link_direction_facing >> 1])
                {
                    sprite_graphics[k] = 0;
                }
                else
                {
                    ushort j = (ushort)((sprite_D[k] < 2) ? link_y_coord - cur_sprite_y : link_x_coord - cur_sprite_x);
                    if ((ushort)(j + 16) < 32)
                    {
                        sprite_delay_main[k] = 32;
                        sprite_ai_state[k] = 1;
                    }
                    else
                    {
                        sprite_graphics[k] = 0;
                    }
                }
                break;
            case 1: // firing beam
                sprite_graphics[k] = 1;
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 0;
                    LaserEye_FireBeam(k);
                    sprite_delay_aux4[k] = 12;
                }
                break;
        }
    }

    static void LaserEye_FireBeam(int k)
    {
        ReadOnlySpan<sbyte> kLaserEye_SpawnXY = [12, -4, 4, 4, 12, -4];
        ReadOnlySpan<sbyte> kLaserEye_SpawnXYVel = [112, -112, 0, 0, 112, -112];
        int j = Sprite.Sprite_SpawnDynamically(k, 0x95, out SpriteSpawnInfo info);
        if (j >= 0)
        {
            int i = sprite_D[k];
            sprite_graphics[j] = (byte)((i & 2) >> 1);
            Sprite.Sprite_SetX(j, info.r0_x + kLaserEye_SpawnXY[i]);
            Sprite.Sprite_SetY(j, info.r2_y + kLaserEye_SpawnXY[i + 2]);
            sprite_x_vel[j] = (byte)kLaserEye_SpawnXYVel[i];
            sprite_y_vel[j] = (byte)kLaserEye_SpawnXYVel[i + 2];
            sprite_flags2[j] = 0x20;
            sprite_A[j] = 0x20;
            sprite_oam_flags[j] = 5;
            sprite_defl_bits[j] = 0x48;
            sprite_ignore_projectile[j] = 0x48;
            sprite_delay_main[j] = 5;
            if (GameHost.Items.ShieldLevel(link_shield_type) == 3)
                sprite_flags5[j] = 32;
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x19);
        }
    }

    static readonly DrawMultipleData[] kLaserEye_Dmd =
    {
        new( 8, -4, 0x40c8, 0), new( 8,  4, 0x40d8, 0), new( 8, 12, 0xc0c8, 0),
        new( 8, -4, 0x40c9, 0), new( 8,  4, 0x40d9, 0), new( 8, 12, 0xc0c9, 0),
        new( 0, -4, 0x00c8, 0), new( 0,  4, 0x00d8, 0), new( 0, 12, 0x80c8, 0),
        new( 0, -4, 0x00c9, 0), new( 0,  4, 0x00d9, 0), new( 0, 12, 0x80c9, 0),
        new(-4,  8, 0x00d6, 0), new( 4,  8, 0x00d7, 0), new(12,  8, 0x40d6, 0),
        new(-4,  8, 0x00c6, 0), new( 4,  8, 0x00c7, 0), new(12,  8, 0x40c6, 0),
        new(-4,  0, 0x80d6, 0), new( 4,  0, 0x80d7, 0), new(12,  0, 0xc0d6, 0),
        new(-4,  0, 0x80c6, 0), new( 4,  0, 0x80c7, 0), new(12,  0, 0xc0c6, 0),
    };

    static void LaserEye_Draw(int k)
    {
        if (sprite_head_dir[k] != 0)
            sprite_graphics[k] = (byte)(sprite_delay_aux4[k] == 0 ? 1 : 0);
        sprite_obj_prio[k] = 0x30;
        Sprite.Sprite_DrawMultiple(k, kLaserEye_Dmd, (sprite_graphics[k] + sprite_D[k] * 2) * 3, 3);
    }

    // -----------------------------------------------------------------------
    // Sprite_93_Bumper  (line 21402)
    // -----------------------------------------------------------------------
    static void Sprite_93_Bumper(int k)
    {
        ReadOnlySpan<sbyte> kBumper_Vels = [0, 2, -2, 0];
        Bumper_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        Sprite.Sprite_CheckTileCollision(k);
        if (link_cape_mode == 0 && Sprite.Sprite_CheckDamageToLink_same_layer(k))
        {
            Player.Link_CancelDash();
            sprite_delay_main[k] = 32;
            var pt = Sprite.Sprite_ProjectSpeedTowardsLink(k, 0x30);
            link_actual_vel_y = (byte)(pt.y + kBumper_Vels[joypad1H_last >> 2 & 3]);
            link_actual_vel_x = (byte)(pt.x + kBumper_Vels[joypad1H_last & 3]);
            link_incapacitated_timer = 20;
            Player.Link_ResetSwimmingState();
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x32);
        }
        for (int j = ExtSpriteSlots.Last; j >= 0; j--)   // port: the sprites of the extra slots too (15 with none)
        {
            if (((j ^ frame_counter) & 3 | sprite_z[j]) != 0)
                continue;
            if (sprite_state[j] < 9 || ((sprite_flags3[j] | sprite_flags4[j]) & 0x40) != 0)
                continue;
            int x = Sprite.Sprite_GetX(j), y = Sprite.Sprite_GetY(j);
            if ((ushort)(cur_sprite_x - x + 16) < 32 && (ushort)(cur_sprite_y - y + 16) < 32)
            {
                sprite_F[j] = 15;
                var pt = Sprite.Sprite_ProjectSpeedTowardsLocation(k, (ushort)x, (ushort)y, 0x40);
                sprite_y_recoil[j] = pt.y;
                sprite_x_recoil[j] = pt.x;
                sprite_delay_main[k] = 32;
                Misc.SpriteSfx_QueueSfx3WithPan(k, 0x32);
            }
        }
    }

    static readonly DrawMultipleData[] kBumper_Dmd =
    {
        new(-8, -8, 0x00ec, 2), new( 8, -8, 0x40ec, 2), new(-8,  8, 0x80ec, 2), new( 8,  8, 0xc0ec, 2),
        new(-7, -7, 0x00ec, 2), new( 7, -7, 0x40ec, 2), new(-7,  7, 0x80ec, 2), new( 7,  7, 0xc0ec, 2),
    };

    static void Bumper_Draw(int k)
    {
        Sprite.Sprite_DrawMultiple(k, kBumper_Dmd, (sprite_delay_main[k] >> 1 & 1) * 4, 4);
    }

    // -----------------------------------------------------------------------
    // Sprite_8A_SpikeBlock  (line 22417)
    // -----------------------------------------------------------------------
    static void Sprite_8A_SpikeBlock(int k)
    {
        if (sprite_E[k] == 0)
        {
            Sprite.SpriteDraw_SingleLarge(k);
            if (Sprite.Sprite_ReturnIfInactive(k))
                return;
            Sprite.Sprite_CheckDamageToAndFromLink(k);
            Sprite.Sprite_MoveXY(k);
            Sprite.Sprite_CheckTileCollision(k);
            if (sprite_delay_main[k] == 0 && (!SpikeBlock_CheckStatueCollision(k) || (sprite_wallcoll[k] & 0xf) != 0))
            {
                sprite_delay_main[k] = 4;
                sprite_x_vel[k] = (byte)(-(sbyte)sprite_x_vel[k]);
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x5);
            }
            return;
        }
        Sprite.Oam_AllocateFromRegionB(4);
        Sprite.SpriteDraw_SingleLarge(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        if (sprite_ai_state[k] == 0)
        {
            Dungeon.Dungeon_UpdateTileMapWithCommonTile(Sprite.Sprite_GetX(k), Sprite.Sprite_GetY(k), 0);
            sprite_ai_state[k] = 1;
            sprite_delay_main[k] = 64;
            sprite_delay_aux1[k] = 105;
        }
        else if (sprite_delay_main[k] != 0)
        {
            if (sprite_delay_main[k] == 1)
            {
                sprite_x_lo[k] = sprite_A[k];
                sprite_y_lo[k] = sprite_B[k];
            }
            else
            {
                sprite_x_vel[k] = (byte)(((sprite_delay_main[k] >> 1) & 1) != 0 ? -8 : 8);
                Sprite.Sprite_MoveX(k);
                sprite_x_vel[k] = 0;
            }
        }
        else if (sprite_ai_state[k] == 1)
        {
            ReadOnlySpan<sbyte> kSpikeBlock_XVelTarget = [32, -32, 0, 0];
            ReadOnlySpan<sbyte> kSpikeBlock_YVelTarget = [0, 0, 32, -32];
            ReadOnlySpan<sbyte> kSpikeBlock_XVelDelta = [1, -1, 0, 0];
            ReadOnlySpan<sbyte> kSpikeBlock_YVelDelta = [0, 0, 1, -1];
            int j = sprite_D[k];
            if (sprite_x_vel[k] != (byte)kSpikeBlock_XVelTarget[j])
                sprite_x_vel[k] = (byte)(sprite_x_vel[k] + kSpikeBlock_XVelDelta[j]);
            if (sprite_y_vel[k] != (byte)kSpikeBlock_YVelTarget[j])
                sprite_y_vel[k] = (byte)(sprite_y_vel[k] + kSpikeBlock_YVelDelta[j]);
            Sprite.Sprite_MoveXY(k);
            if (sprite_delay_aux1[k] == 0)
            {
                Sprite.Sprite_Get16BitCoords(k);
                if (Sprite.Sprite_CheckTileCollision(k) != 0)
                {
                    sprite_ai_state[k] = 2;
                    sprite_delay_aux1[k] = 64;
                }
            }
        }
        else if (sprite_delay_aux1[k] == 0)
        {
            ReadOnlySpan<sbyte> kSpikeBlock_XVel = [-16, 16, 0, 0];
            ReadOnlySpan<sbyte> kSpikeBlock_YVel = [0, 0, -16, 16];
            int j = sprite_D[k];
            sprite_x_vel[k] = (byte)kSpikeBlock_XVel[j];
            sprite_y_vel[k] = (byte)kSpikeBlock_YVel[j];
            Sprite.Sprite_MoveXY(k);
            if (sprite_x_lo[k] == sprite_A[k] && sprite_y_lo[k] == sprite_B[k])
            {
                sprite_state[k] = 0;
                Dungeon.Dungeon_UpdateTileMapWithCommonTile(Sprite.Sprite_GetX(k), Sprite.Sprite_GetY(k), 2);
            }
        }
    }

    static bool SpikeBlock_CheckStatueCollision(int k)
    {
        for (int j = ExtSpriteSlots.Last; j >= 0; j--)   // port: the game's sprites of the extra slots too (15 with none), not a mod's own
        {
            if (((j ^ frame_counter) & 1) == 0 && sprite_state[j] != 0 && sprite_type[j] == 0x1c && !ExtSpriteSlots.IsMods(j))
            {
                int x0 = Sprite.Sprite_GetX(k), y0 = Sprite.Sprite_GetY(k);
                int x1 = Sprite.Sprite_GetX(j), y1 = Sprite.Sprite_GetY(j);
                if ((ushort)(x0 - x1 + 16) < 32 && (ushort)(y0 - y1 + 16) < 32)
                    return false;
            }
        }
        return true;
    }

    // -----------------------------------------------------------------------
    // Sprite_7D_BigSpike (line 23339)
    // -----------------------------------------------------------------------
    static void Sprite_7D_BigSpike(int k)
    {
        ReadOnlySpan<sbyte> kXvel = [32, -32, 0, 0];
        ReadOnlySpan<sbyte> kXvel2 = [-16, 16, 0, 0];
        ReadOnlySpan<sbyte> kYvel = [0, 0, 32, -32];
        ReadOnlySpan<sbyte> kYvel2 = [0, 0, -16, 16];
        ReadOnlySpan<byte> kDelay = [0x40, 0x40, 0x38, 0x38];
        int j;

        SpikeTrap_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        if (sprite_ai_state[k] == 0)
        {
            sprite_D[k] = (byte)(j = Sprite.Sprite_DirectionToFaceLink(k, out PointU8 pt));
            if ((byte)(pt.x + 16) < 32 || (byte)(pt.y + 16) < 32)
            {
                sprite_delay_main[k] = kDelay[j];
                sprite_ai_state[k] = 1;
                sprite_x_vel[k] = (byte)kXvel[j];
                sprite_y_vel[k] = (byte)kYvel[j];
            }
        }
        else if (sprite_ai_state[k] == 1)
        {
            if (Sprite.Sprite_CheckTileCollision(k) != 0 || sprite_delay_main[k] == 0)
            {
                sprite_ai_state[k] = 2;
                sprite_delay_main[k] = 96;
            }
            Sprite.Sprite_MoveXY(k);
        }
        else
        {
            if (sprite_delay_main[k] == 0)
            {
                j = sprite_D[k];
                sprite_x_vel[k] = (byte)kXvel2[j];
                sprite_y_vel[k] = (byte)kYvel2[j];
                Sprite.Sprite_MoveXY(k);
                if (sprite_x_lo[k] == sprite_A[k] && sprite_y_lo[k] == sprite_C[k])
                    sprite_ai_state[k] = 0;
            }
        }
    }

    static void SpikeTrap_Draw(int k)
    {
        DrawMultipleData[] kDmd = {
            new(-8, -8, 0x00c4, 2), new(8, -8, 0x40c4, 2),
            new(-8, 8, 0x80c4, 2), new(8, 8, 0xc0c4, 2),
        };
        Sprite.Sprite_DrawMultiple(k, kDmd, 0, 4);
    }

    // -----------------------------------------------------------------------
    // Sprite_7E_Firebar_Clockwise (line 23388)
    // -----------------------------------------------------------------------
    static void Sprite_7E_Firebar_Clockwise(int k)
    {
        ReadOnlySpan<sbyte> kIncr = [-2, 2, -1, 1];
        Firebar_Main(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        sprite_subtype2[k]++;
        int j = (sprite_type[k] - 0x7e) + ((byte)cur_palace_index_x2 == 18 ? 1 : 0) * 2;
        int t = sprite_A[k] | sprite_B[k] << 8;
        t = (t + kIncr[j & 3]) & 0x1ff;
        sprite_A[k] = (byte)t;
        sprite_B[k] = (byte)(t >> 8);
    }

    static void Firebar_Main(int k)  // 9ed049
    {
        PrepOamCoordsRet info = default;
        if (Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        byte_7E0FB6 = info.flags;
        dungmap_var7 = (ushort)(dungmap_var7 & 0xff00 | (byte)info.x);
        dungmap_var7 = (ushort)(dungmap_var7 & 0xff | (byte)info.y << 8);
        int angle = sprite_A[k] | sprite_B[k] << 8;
        sbyte sinval = GuruguruBarSin((ushort)angle, 0x40);
        sbyte cosval = GuruguruBarSin((ushort)((angle + 0x80) & 0x1ff), 0x40);
        byte flags = (byte)((sprite_subtype2[k] << 4 & 0xc0) | info.flags);
        for (int i = 3; i >= 0; i--, oam += 4)
        {
            Oam.SetOamPlain(oam, (byte)(info.x + sinval * (i + 1) / 4), (byte)(info.y + cosval * (i + 1) / 4), 0x28, flags, 2);
        }
        Sprite.Sprite_CorrectOamEntries(k, 3, 0xff);
        if (((k ^ frame_counter) & 3 | submodule_index | flag_unk1) == 0
            && (link_is_on_lower_level == sprite_floor[k] || !GameFaults.Corrected(GameFaults.FirebarsReachBothFloors)))
        {
            oam = Oam.GetOamCurPtr();
            for (int i = 0; i < 4; i++, oam += 4)
            {
                if (Oam.WideView)
                {
                    // port: the OAM's bytes only tell places of a 256 pixel picture. In a wide one the bar also hit Link 256 pixels beside
                    // it, on a bare floor (gothman669): its balls' whole places.
                    if ((uint)((short)info.x + sinval * (4 - i) / 4 + BG2HOFS_copy2 - link_x_coord + 12) < 24 &&
                        (uint)((short)info.y + cosval * (4 - i) / 4 + BG2VOFS_copy2 - link_y_coord + 4) < 16)
                        Sprite.Sprite_AttemptDamageToLinkPlusRecoil(k);
                    continue;
                }
                if ((bytewise_extended_oam[(oam - Oam.oam_buf) >> 2] & 1) != 0)
                    continue;
                if ((byte)(g_ram[oam + 0] + BG2HOFS_copy2 - link_x_coord + 12) < 24 &&
                    g_ram[oam + 1] < 0xf0 &&
                    (byte)(g_ram[oam + 1] + BG2VOFS_copy2 - link_y_coord + 4) < 16)
                    Sprite.Sprite_AttemptDamageToLinkPlusRecoil(k);
            }
        }
    }
    static void Sprite_B2_PlayerBee(int k)  // 9ede63
    {
        switch (sprite_ai_state[k]) {
        case 0:  // wait
            if (sprite_E[k] == 0) {
                sprite_state[k] = 0;
                byte or_bottle = (byte)(Ram.Get_link_bottle_info(0) | Ram.Get_link_bottle_info(1) | Ram.Get_link_bottle_info(2) | Ram.Get_link_bottle_info(3));
                if ((or_bottle & 8) == 0)
                    GoldBee_SpawnSelf(k);
            }
            break;
        case 1: { // activated
            sprite_ignore_projectile[k] = 1;
            Bee_HandleZ(k);
            SpriteDraw_SingleSmall(k);
            Bee_HandleInteractions(k);
            if (Sprite_ReturnIfInactive(k))
                return;
            Bee_Bzzt(k);
            Sprite_MoveXY(k);
            sprite_graphics[k] = (byte)((k ^ frame_counter) >> 1 & 1);
            if (sprite_head_dir[k] != 0)
                Sprite_SpawnSparkleGarnish(k);
            if (sprite_B[k] >= kGoodBee_Tab0[sprite_head_dir[k]]) {
                sprite_defl_bits[k] = 64;
                return;
            }
            if (sprite_delay_aux4[k] != 0)
                return;
            if ((Sprite_CheckDamageFromLink(k) & kCheckDamageFromPlayer_Ne) != 0) {
                Sprite_ShowMessageUnconditional(0xc8);
                sprite_ai_state[k]++;
                return;
            }
            if (((k ^ frame_counter) & 3) != 0)
                return;
            Point16U pt2;
            if (!PlayerBee_FindTarget(k, out pt2)) {
                pt2.x = (ushort)(link_x_coord + (GetRandomNumber() & 3) * 5);
                pt2.y = (ushort)(link_y_coord + (GetRandomNumber() & 3) * 5);
            }
            if (((k ^ frame_counter) & 7) != 0)
                return;
            ProjectSpeedRet pt = Sprite_ProjectSpeedTowardsLocation(k, pt2.x, pt2.y, VersionTables.Byte("kPlayerBee_Speed", 32));
            sprite_x_vel[k] = pt.x;
            sprite_y_vel[k] = pt.y;
            sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & ~0x40 | (sign8(pt.x) ? 0 : 0x40));
            break;
        }
        case 2:  // bottle
            Bee_PutInBottle(k);
            break;
        }
    }

    static bool PlayerBee_FindTarget(int k, out Point16U pt)  // 9edfab
    {
        pt = default;
        int n = 16;
        int j = k * 4 & 0xf;
        do {
            if (j == k || sprite_state[j] < 9 || sprite_pause[j] != 0)
                continue;
            if ((sprite_flags2[j] & 0x80) == 0) {
                if (sprite_floor[k] != sprite_floor[j] || (sprite_flags4[j] & 0x40) != 0 || sprite_ignore_projectile[j] != 0)
                    continue;
            } else {
                if (sprite_head_dir[k] == 0 || (sprite_bump_damage[j] & 0x40) == 0)
                    continue;
            }
            PlayerBee_HoneInOnTarget(j, k);
            pt.x = (ushort)(Sprite_GetX(j) + (GetRandomNumber() & 3) * 5);
            pt.y = (ushort)(Sprite_GetY(j) + (GetRandomNumber() & 3) * 5);
            return true;
        } while ((j = (j - 1) & 0xf) >= 0 && --n != 0);
        return false;
    }

    static readonly sbyte[] kSpawnBee_XY_C = {8, 2, -2, -8, 10, 5, -5, -10};
    static sbyte[] kSpawnBee_XY => VersionTables.SBytes("kSpawnBee_XY", kSpawnBee_XY_C);   // (a version's own: tools/RomData/code_operands.txt)
    public static int ReleaseBeeFromBottle(int x_value)  // 9edccf
    {
        int j = Sprite_SpawnDynamically(x_value, 0xb2, out SpriteSpawnInfo info);
        if (j >= 0) {
            sprite_floor[j] = link_is_on_lower_level;
            Sprite_SetX(j, link_x_coord + 8);
            Sprite_SetY(j, link_y_coord + 16);
            if (Ram.Get_link_bottle_info(link_item_bottle_index - 1) == 8)
                sprite_head_dir[j] = 1;
            InitializeSpawnedBee(j);
            sprite_x_vel[j] = (byte)kSpawnBee_XY[GetRandomNumber() & 7];
            sprite_y_vel[j] = (byte)kSpawnBee_XY[GetRandomNumber() & 7];
            sprite_delay_main[j] = 64;
            sprite_A[j] = 64;
        }
        return j;
    }

    static void GoldBee_SpawnSelf(int k)
    {
        int j = Sprite.Sprite_SpawnDynamically(k, 0x79, out SpriteSpawnInfo info);
        if (j >= 0)
        {
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_ai_state[j] = 1;
            sprite_delay_main[j] = 64;
            sprite_A[j] = 64;
            sprite_delay_aux4[j] = 96;
            sprite_head_dir[j] = 1;
            sprite_x_vel[j] = (byte)kSpawnBee_InitVel[GetRandomNumber() & 7];
            sprite_y_vel[j] = (byte)kSpawnBee_InitVel[GetRandomNumber() & 7];
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_B3_PedestalPlaque (line 24171)
    // -----------------------------------------------------------------------
    static void Sprite_B3_PedestalPlaque(int k)
    {
        PrepOamCoordsRet info = default;
        Sprite.Sprite_PrepOamCoord(k, ref info);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (flag_is_link_immobilized == 0 && Sprite.Sprite_CheckIfLinkIsBusy()) return;
        link_position_mode &= unchecked((byte)~0x20);
        bool own = ParallelWorlds.On && OpenWorld.AreaOf(k) != 0x80;   // (1E:E091)
        if (OpenWorld.AreaOf(k) != 48)
        {
            if (link_direction_facing != 0 || !Sprite.Sprite_CheckDamageToLink_same_layer(k)) return;
            if (hud_cur_item == 15 && (filtered_joypad_H & 0x40) != 0 || AutomaticTranslation.Reads(k)) // kHudItem_BookMudora (port: A too)
            {
                player_handler_timer = 0;
                link_position_mode = 32;
                sound_effect_1 = 0;
                Sprite.Sprite_ShowMessageUnconditional((ushort)(own ? 0x20 : 0xb7));
            }
            else
            {
                if (!Sprite.Sprite_PressedA(k)) return;
                Sprite.Sprite_ShowMessageUnconditional((ushort)(own ? 0xbc : 0xb6));
            }
        }
        else
        {
            if (link_direction_facing != 0 || !Sprite.Sprite_CheckDamageToLink_same_layer(k)) return;
            bool reads = AutomaticTranslation.Reads(k);   // port: A too
            if (reads && byte_7E02F0 != 0)
                Sprite.Sprite_ShowMessageUnconditional(0xbd);   // port: the way is open: he reads it, with no other prayer
            else if (hud_cur_item == 15 && (filtered_joypad_H & 0x40) != 0 || reads)
            {
                player_handler_timer = 0;
                link_position_mode = 32;
                sound_effect_1 = 0;
                button_b_frames = 1;
                link_delay_timer_spin_attack = 0;
                link_player_handler_state = Player.kPlayerState_OpeningDesertPalace;
                Sprite.Sprite_ShowMessageUnconditional((ushort)(ParallelWorlds.On ? 0x20 : 0xbd));
            }
            else
            {
                if (!Sprite.Sprite_PressedA(k)) return;
                Sprite.Sprite_ShowMessageUnconditional(0xbc);
            }
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_B4_PurpleChest (line 24212)
    // -----------------------------------------------------------------------
    static void Sprite_B4_PurpleChest(int k)
    {
        Sprite.SpriteDraw_SingleLarge(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (sprite_ai_state[k] == 0)
        {
            if ((Sprite.Sprite_ShowMessageOnContact(k, 0x116) & 0x100) != 0 && follower_indicator == 0)
                sprite_ai_state[k] = 1;
        }
        else
        {
            sprite_state[k] = 0;
            follower_indicator = 12;
            LoadGfx.LoadFollowerGraphics();
            Tagalong.Sprite_BecomeFollower(k);
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_BA_Whirlpool (line 24937)
    // -----------------------------------------------------------------------
    static void Sprite_BA_Whirlpool(int k)
    {
        ReadOnlySpan<byte> kOamFlags = [0, 0x40, 0xc0, 0x80];
        if (OpenWorld.AreaOf(k) == 0x1b && !GameHost.World.Inverted)   // port: no warp at the inverted castle's gate
        {
            PrepOamCoordsRet info = default;
            Sprite.Sprite_PrepOamCoord(k, ref info);
            if (Sprite.Sprite_ReturnIfInactive(k)) return;
            ushort x = (ushort)(cur_sprite_x - link_x_coord + 0x40);
            ushort y = (ushort)(cur_sprite_y - link_y_coord + 0xf);
            if (x < 0x51 && y < 0x12)
            {
                submodule_index = 35;
                link_triggered_by_whirlpool_sprite = 1;
                subsubmodule_index = 0;
                link_actual_vel_y = 0;
                link_actual_vel_x = 0;
                link_player_handler_state = 20;
                if (!GameCode.Has(CodeDifference.CastleGateKeepsWorldCache))
                    last_light_vs_dark_world = (byte)(overworld_screen_index & 0x40);
            }
        }
        else
        {
            sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & 0x3f) | kOamFlags[frame_counter >> 3 & 3]);
            Sprite.Oam_AllocateFromRegionB(4);
            cur_sprite_x -= 5;
            Sprite.SpriteDraw_SingleLarge(k);
            if (Sprite.Sprite_ReturnIfInactive(k)) return;
            if (Sprite.Sprite_CheckDamageToLink_same_layer(k))
            {
                if (sprite_A[k] == 0)
                {
                    if (GameHost.World.HoldsWhirlpool(k)) sprite_A[k] = 1;   // port: a mod answers it (WhirlpoolEntering): nothing more until Link has left it
                    else { submodule_index = 46; subsubmodule_index = 0; }
                }
            }
            else
            {
                sprite_A[k] = 0;
            }
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_ED_SomariaPlatform (line 25468)
    // -----------------------------------------------------------------------
    static void Sprite_ED_SomariaPlatform(int k)
    {
        if (!Partners.On || sprite_graphics[k] != 1)
        {
            SomariaPlatform(k);
            return;
        }
        // port: several players: any of those who stand on it leads it, and it carries them all
        byte held = joypad1H_last, was = player_on_somaria_platform;
        joypad1H_last = Partners.HeldOnBoard();
        s_carries = null;
        SomariaPlatform(k);
        joypad1H_last = held;
        byte on = player_on_somaria_platform;
        if (on == 0 && was != 0 && (drag_player_x | drag_player_y) != 0 && StandsOnAPlatform())
            player_on_somaria_platform = was;   // (another platform, at the same place, carries him already)
        Partners.EachOfTheOthers(() =>
        {
            if (on != 0 && (drag_player_x | drag_player_y) == 0 && player_near_pit_state < 2 && link_player_handler_state != Player.kPlayerState_Hookshot
                && Sprite.Sprite_CheckDamageToLink_ignore_layer(k))
            {
                Player.Link_CancelDash();
                player_on_somaria_platform = on;
                if (s_carries is not { } by)
                    return;
                (drag_player_x, drag_player_y) = by;
                SomariaPlatform_DragLink(k);
            }
        });
    }

    // port: how far the platform goes in this frame, for those on it; nothing: it stands still.
    private static (ushort, ushort)? s_carries;

    internal static bool StandsOnAPlatform()
    {
        for (int j = 0; j < 16; j++)
            if (sprite_type[j] == 0xed && sprite_state[j] == 9 && sprite_graphics[j] == 1 && Sprite.Sprite_CheckDamageToLink_ignore_layer(j))
                return true;
        return false;
    }

    static void SomariaPlatform(int k)
    {
        switch (sprite_graphics[k])
        {
            case 0:
                SomariaPlatform_LocatePath(k);
                int j = SpriteMain.Sprite_SpawnSuperficialBombBlast(k);
                if (j >= 0)
                {
                    Sprite.Sprite_SetX(j, (ushort)(Sprite.Sprite_GetX(j) - 8));
                    Sprite.Sprite_SetY(j, (ushort)(Sprite.Sprite_GetY(j) - 8));
                }
                break;
            case 1:
                SomariaPlatform_Draw(k);
                if (Sprite.Sprite_ReturnIfInactive(k)) return;
                if ((drag_player_x | drag_player_y) == 0 && sign8((byte)(player_near_pit_state - 2)) && Sprite.Sprite_CheckDamageToLink_ignore_layer(k))
                {
                    sprite_C[k] = 1;
                    Player.Link_CancelDash();
                    if (link_player_handler_state != Player.kPlayerState_Hookshot && link_player_handler_state != Player.kPlayerState_SpinAttacking)
                    {
                        if (sprite_ai_state[k] != 0)
                        {
                            SomariaPlatformAndPipe_HandleMovement(k);
                            return;
                        }
                        sprite_A[k]++;
                        player_on_somaria_platform = 2;
                        if ((sprite_A[k] & 7) == 0)
                        {
                            byte a = SomariaPlatformAndPipe_CheckTile(k);
                            if (a != sprite_E[k])
                            {
                                sprite_E[k] = a;
                                sprite_head_dir[k] = sprite_D[k];
                                SomariaPlatformAndPipe_HandleMovement(k);
                                SomariaPlatform_HandleDrag(k);
                            }
                        }
                        if (!RoomStore.RoomByte(dungeon_room_index, 36))
                        {
                            ReadOnlySpan<sbyte> kDragX = [0, 0, -1, 1, -1, 1, 1, -1];
                            ReadOnlySpan<sbyte> kDragY = [-1, 1, 0, 0, -1, 1, -1, 1];
                            int d = sprite_D[k];
                            drag_player_x = (ushort)(drag_player_x + kDragX[d]);
                            drag_player_y = (ushort)(drag_player_y + kDragY[d]);
                            Sprite.Sprite_MoveXY(k);
                            if (Partners.On) s_carries = (drag_player_x, drag_player_y);   // port
                            SomariaPlatform_DragLink(k);
                        }
                        else
                        {
                            player_on_somaria_platform = 1;
                        }
                        return;
                    }
                }
                if (sprite_C[k] != 0)
                {
                    player_on_somaria_platform = 0;
                    sprite_C[k] = 0;
                }
                break;
        }
    }

    static void SomariaPlatform_LocatePath(int k)
    {
        for (int step = 0; ; step++)
        {
            byte tiletype = SomariaPlatformAndPipe_CheckTile(k);
            sprite_E[k] = tiletype;
            if (tiletype >= 0xb0 && tiletype < 0xbf) break;
            // port: no rail down to the right within a room's size (a pipe or a platform put where none is - the C looks
            // for ever and the game stops): the sprite goes; the game's rooms find theirs well before
            if (step >= 64) { sprite_state[k] = 0; return; }
            Sprite.Sprite_SetX(k, (ushort)(Sprite.Sprite_GetX(k) + 8));
            Sprite.Sprite_SetY(k, (ushort)(Sprite.Sprite_GetY(k) + 8));
        }
        sprite_x_lo[k] = (byte)((sprite_x_lo[k] & ~7) + 4);
        sprite_y_lo[k] = (byte)((sprite_y_lo[k] & ~7) + 4);
        sprite_head_dir[k] = sprite_D[k];
        SomariaPlatformAndPipe_HandleMovement(k);
        sprite_ignore_projectile[k]++;
        player_on_somaria_platform = 0;
        sprite_delay_aux4[k] = 14;
        sprite_graphics[k]++;
    }

    static void SomariaPlatformAndPipe_HandleMovement(int k)
    {
        ReadOnlySpan<sbyte> kXvel = [0, 0, -16, 16, -16, 16, 16, -16];
        ReadOnlySpan<sbyte> kYvel = [-16, 16, 0, 0, -16, 16, -16, 16];
        SomariaPlatform_HandleJunctions(k);
        int j = sprite_D[k] & 7;
        sprite_x_vel[k] = (byte)kXvel[j];
        sprite_y_vel[k] = (byte)kYvel[j];
    }

    static byte SomariaPlatformAndPipe_CheckTile(int k)
    {
        ushort x = Sprite.Sprite_GetX(k);
        ushort y = Sprite.Sprite_GetY(k);
        return Sprite.GetTileAttribute(0, ref x, y);
    }

    static readonly byte[] kSomariaPlatform_TransitDir = {4, 8, 1, 2};
    static readonly byte[] kSomariaPlatform_Keys1 = {3, 7, 6, 5};
    static readonly byte[] kSomariaPlatform_Keys2 = {11, 3, 10, 9};
    static readonly byte[] kSomariaPlatform_Keys3 = {9, 5, 12, 13};
    static readonly byte[] kSomariaPlatform_Keys4 = {0xa, 6, 0xe, 0xc};
    static readonly byte[] kSomariaPlatform_Keys5 = {0xb, 7, 0xe, 0xd};
    static readonly byte[] kSomariaPlatform_Keys6 = {0xc, 0xc, 3, 3};
    static void SomariaPlatform_HandleJunctions(int k)  // 9ef87d
    {
        switch (sprite_E[k]) {
        case 0xb2:
        case 0xb5:  // ZigZagRisingSlope
            sprite_D[k] ^= 3;
            break;
        case 0xb3:
        case 0xb4:  // ZigZagFallingSlope
            sprite_D[k] ^= 2;
            break;
        case 0xb6: { // TransitTile
            sprite_ai_state[k] = 1;
            if (link_auxiliary_state == 0 && (joypad1H_last & kSomariaPlatform_TransitDir[sprite_D[k]]) != 0) {
                sprite_ai_state[k] = 0;
                sprite_D[k] ^= 1;
            }
            link_visibility_status = 0;
            player_on_somaria_platform = 1;
            break;
        }
        case 0xb7: {  // Tjunc_NoUp
            byte t = (byte)(joypad1H_last & kSomariaPlatform_Keys1[sprite_D[k]]);
            if ((t & 8) != 0) {
                sprite_D[k] = 0;
            } else if ((t & 4) != 0) {
                sprite_D[k] = 1;
            } else if ((t & 2) != 0) {
                sprite_D[k] = 2;
            } else if ((t & 1) != 0) {
                sprite_D[k] = 3;
            } else if (sprite_D[k] == 0) {
                sprite_D[k] = 2;
            }
            sprite_ai_state[k] = 0;
            break;
        }
        case 0xb8: {  // Tjunc_NoDown
            byte t = (byte)(joypad1H_last & kSomariaPlatform_Keys2[sprite_D[k]]);
            if ((t & 8) != 0) {
                sprite_D[k] = 0;
            } else if ((t & 4) != 0) {
                sprite_D[k] = 1;
            } else if ((t & 2) != 0) {
                sprite_D[k] = 2;
            } else if ((t & 1) != 0) {
                sprite_D[k] = 3;
            } else if (sprite_D[k] == 1) {
                sprite_D[k] = 2;
            }
            sprite_ai_state[k] = 0;
            break;
        }
        case 0xb9: {  // Tjunc_NoLeft
            byte t = (byte)(joypad1H_last & kSomariaPlatform_Keys3[sprite_D[k]]);
            if ((t & 8) != 0) {
                sprite_D[k] = 0;
            } else if ((t & 4) != 0) {
                sprite_D[k] = 1;
            } else if ((t & 2) != 0) {
                sprite_D[k] = 2;
            } else if ((t & 1) != 0) {
                sprite_D[k] = 3;
            } else if (sprite_D[k] == 2) {
                sprite_D[k] = 0;
            }
            sprite_ai_state[k] = 0;
            break;
        }
        case 0xba: {  // Tjunc_NoRight
            byte t = (byte)(joypad1H_last & kSomariaPlatform_Keys4[sprite_D[k]]);
            if ((t & 8) != 0) {
                sprite_D[k] = 0;
            } else if ((t & 4) != 0) {
                sprite_D[k] = 1;
            } else if ((t & 2) != 0) {
                sprite_D[k] = 2;
            } else if ((t & 1) != 0) {
                sprite_D[k] = 3;
            } else if (sprite_D[k] == 3) {
                sprite_D[k] = 0;
            }
            sprite_ai_state[k] = 0;
            break;
        }
        case 0xbb: {  // TransitTileNoBack
            byte t = (byte)(joypad1H_last & kSomariaPlatform_Keys5[sprite_D[k]]);
            if ((t & 8) != 0) {
                sprite_D[k] = 0;
            } else if ((t & 4) != 0) {
                sprite_D[k] = 1;
            } else if ((t & 2) != 0) {
                sprite_D[k] = 2;
            } else if ((t & 1) != 0) {
                sprite_D[k] = 3;
            }
            break;
        }
        case 0xbc: {  // TransitTileQuestion
            sprite_ai_state[k] = 1;
            byte t = (byte)(joypad1H_last & kSomariaPlatform_Keys6[sprite_D[k]]);
            if (t != 0) {
                if ((t & 8) != 0) {
                    sprite_D[k] = 0;
                } else if ((t & 4) != 0) {
                    sprite_D[k] = 1;
                } else if ((t & 2) != 0) {
                    sprite_D[k] = 2;
                } else {
                    sprite_D[k] = 3;
                }
                sprite_ai_state[k] = 0;
            }
            player_on_somaria_platform = 1;
            break;
        }
        case 0xbe:  // endpoint
            sprite_ai_state[k] = 0;
            sprite_D[k] ^= 1;
            link_visibility_status = 0;
            player_on_somaria_platform = 1;
            break;
        }
    }

    static readonly DrawMultipleData[] kSomariaPlatform_Dmd = {
        new(-16, -16, 0x00ac, 2),
        new(  0, -16, 0x40ac, 2),
        new(-16,   0, 0x80ac, 2),
        new(  0,   0, 0xc0ac, 2),
        new(-13, -13, 0x00ac, 2),
        new( -3, -13, 0x40ac, 2),
        new(-13,  -3, 0x80ac, 2),
        new( -3,  -3, 0xc0ac, 2),
        new(-10, -10, 0x00ac, 2),
        new( -6, -10, 0x40ac, 2),
        new(-10,  -6, 0x80ac, 2),
        new( -6,  -6, 0xc0ac, 2),
        new( -8,  -8, 0x00ac, 2),
        new( -8,  -8, 0x40ac, 2),
        new( -8,  -8, 0x80ac, 2),
        new( -8,  -8, 0xc0ac, 2),
    };
    static void SomariaPlatform_Draw(int k)  // 9ef860
    {
        Oam_AllocateFromRegionB(0x10);
        Sprite_DrawMultiple(k, kSomariaPlatform_Dmd, sprite_delay_aux4[k] & 12, 4);
    }

    static void SomariaPlatform_HandleDragX(int k)  // 9ef8ad
    {
        if (((sprite_D[k] ^ sprite_head_dir[k]) & 2) != 0) {
            byte x = (byte)((sprite_x_lo[k] & ~7) + 4);
            byte t = (byte)(x - sprite_x_lo[k]);
            if (t == 0)
                return;
            drag_player_x = (ushort)(sbyte)t;
            sprite_x_lo[k] = x;
        }
    }

    static void SomariaPlatform_HandleDragY(int k)  // 9ef8d7
    {
        if (((sprite_D[k] ^ sprite_head_dir[k]) & 2) != 0) {
            byte y = (byte)((sprite_y_lo[k] & ~7) + 4);
            byte t = (byte)(y - sprite_y_lo[k]);
            if (t == 0)
                return;
            drag_player_y = (ushort)(sbyte)t;
            sprite_y_lo[k] = y;
        }
    }

    static void SomariaPlatform_HandleDrag(int k)  // 9ef901
    {
        SomariaPlatform_HandleDragX(k);
        SomariaPlatform_HandleDragY(k);
    }

    static void SomariaPlatform_DragLink(int k)
    {
        ushort x = (ushort)(cur_sprite_x - 8 - link_x_coord);
        if (x != 0) drag_player_x = (ushort)(drag_player_x + (sign16(x) ? -1 : 1));
        ushort y = (ushort)(cur_sprite_y - 16 - link_y_coord);
        if (y != 0) drag_player_y = (ushort)(drag_player_y + (sign16(y) ? -1 : 1));
    }

    // -----------------------------------------------------------------------
    // Sprite_AE_Pipe_Down (line 25728)
    // -----------------------------------------------------------------------
    static void Sprite_AE_Pipe_Down(int k)
    {
        ReadOnlySpan<byte> kPipe_Dirs = [8, 4, 2, 1];
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        switch (sprite_graphics[k])
        {
            case 0: // locate transit tile
                alt_sprite_spawned_flag[0] = 255;
                sprite_D[k] = (byte)(sprite_type[k] - 0xae);
                SomariaPlatform_LocatePath(k);
                break;
            case 1: // locate endpoint
            {
                byte t = SomariaPlatformAndPipe_CheckTile(k);
                if (t == 0xbe)
                {
                    sprite_graphics[k]++;
                    sprite_D[k] ^= 1;
                    t = sprite_D[k];
                }
                sprite_E[k] = t;
                sprite_head_dir[k] = sprite_D[k];
                SomariaPlatformAndPipe_HandleMovement(k);
                Sprite.Sprite_MoveXY(k);
                break;
            }
            case 2: // wait for player
                if (alt_sprite_spawned_flag[0] == 255 && Sprite.Sprite_CheckDamageToLink_ignore_layer(k))
                {
                    if (!Pipe_ValidateEntry())
                    {
                        sprite_graphics[k]++;
                        sprite_delay_aux1[k] = 4;
                        Player.Link_ResetProperties_A();
                        flag_is_link_immobilized = 1;
                        link_disable_sprite_damage = 1;
                        alt_sprite_spawned_flag[0] = (byte)k;
                    }
                    else
                    {
                        Sprite.Sprite_HaltAllMovement();
                    }
                }
                break;
            case 3: // draw player in
                if (sprite_delay_aux1[k] == 0)
                {
                    sprite_graphics[k]++;
                    link_visibility_status = 12;
                }
                else
                {
                    flag_is_link_immobilized = 1;
                    link_disable_sprite_damage = 1;
                    Pipe_HandlePlayerMovement(kPipe_Dirs[sprite_D[k]]);
                }
                break;
            case 4: // draw player along
                sprite_subtype2[k] = 3;
                link_x_coord_safe_return_lo = (byte)link_x_coord;
                link_x_coord_safe_return_hi = (byte)(link_x_coord >> 8);
                link_y_coord_safe_return_lo = (byte)link_y_coord;
                link_y_coord_safe_return_hi = (byte)(link_y_coord >> 8);
                do
                {
                    if ((++sprite_A[k] & 7) == 0)
                    {
                        byte t = SomariaPlatformAndPipe_CheckTile(k);
                        if (t >= 0xb2 && t < 0xb6)
                            Misc.SpriteSfx_QueueSfx2WithPan(k, 0xb);
                        if (t != sprite_E[k])
                        {
                            sprite_E[k] = t;
                            if (t == 0xbe)
                            {
                                sprite_graphics[k]++;
                                sprite_delay_aux1[k] = 24;
                            }
                            sprite_head_dir[k] = sprite_D[k];
                            SomariaPlatformAndPipe_HandleMovement(k);
                            SomariaPlatform_HandleDrag(k);
                        }
                    }
                    Sprite.Sprite_MoveXY(k);
                    ushort px = (ushort)(Sprite.Sprite_GetX(k) - 8);
                    ushort py = (ushort)(Sprite.Sprite_GetY(k) - 14);
                    if (px != link_x_coord) link_x_coord += (ushort)(px < link_x_coord ? -1 : 1);
                    if (py != link_y_coord) link_y_coord += (ushort)(py < link_y_coord ? -1 : 1);
                } while (--sprite_subtype2[k] != 0);
                link_x_vel = (byte)(link_x_coord - link_x_coord_safe_return_lo);
                link_y_vel = (byte)(link_y_coord - link_y_coord_safe_return_lo);
                link_direction_last = kPipe_Dirs[sprite_D[k]];
                Player.Link_HandleMovingAnimation_FullLongEntry();
                Player.HandleIndoorCameraAndDoors();
                Player.Link_CancelDash();
                break;
            case 5:
                if (sprite_delay_aux1[k] == 0)
                {
                    flag_is_link_immobilized = 0;
                    player_on_somaria_platform = 0;
                    link_disable_sprite_damage = 0;
                    link_visibility_status = 0;
                    link_x_vel = link_y_vel = 0;
                    alt_sprite_spawned_flag[0] = 255;
                    sprite_graphics[k] = 2;
                    if (Partners.On) Partners.Through();   // port: several players, a pipe is a way for all, as a door
                }
                else
                {
                    Pipe_HandlePlayerMovement(kPipe_Dirs[sprite_D[k] ^ 1]);
                }
                break;
        }
    }

    // Pipe_ValidateEntry is defined in Part3

    static void Pipe_HandlePlayerMovement(byte dir)
    {
        link_direction_last = link_direction = dir;
        Player.Link_HandleVelocity();
        Player.Link_HandleMovingAnimation_FullLongEntry();
        Player.HandleIndoorCameraAndDoors();
    }

    // -----------------------------------------------------------------------
    // Sprite_AC_Apple (line 25374)
    // -----------------------------------------------------------------------
    static void Sprite_AC_Apple(int k)
    {
        if (sprite_ai_state[k] != 0)
        {
            Sprite_Apple(k);
            return;
        }
        if (sprite_E[k] == 0)
        {
            sprite_state[k] = 0;
            int n = (GetRandomNumber() & 3) + 2;
            do { SpawnApple(k); } while (--n >= 0);
        }
    }

    static void SpawnApple(int k)
    {
        int j = Sprite.Sprite_SpawnDynamically(k, 0xac, out SpriteSpawnInfo info);
        if (j < 0) return;
        Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
        sprite_ai_state[j] = 1;
        sprite_A[j] = 255;
        sprite_z[j] = 8;
        sprite_z_vel[j] = 22;
        ushort x = (ushort)((info.r0_x & ~0xff) | GetRandomNumber());
        ushort y = (ushort)((info.r2_y & ~0xff) | GetRandomNumber());
        var pt = Sprite.Sprite_ProjectSpeedTowardsLocation(k, x, y, 10);
        sprite_x_vel[j] = (byte)pt.x;
        sprite_y_vel[j] = (byte)pt.y;
    }

    static void Sprite_Apple(int k)
    {
        if (sprite_A[k] >= 16 || (frame_counter & 2) != 0)
            Sprite.SpriteDraw_SingleLarge(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (sprite_A[k] == 0) { sprite_state[k] = 0; return; }
        Sprite.Sprite_MoveXYZ(k);
        if (Sprite.Sprite_CheckDamageToLink(k))
        {
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0xb);
            link_hearts_filler = (byte)(link_hearts_filler + 8);
            sprite_state[k] = 0;
            return;
        }
        if ((frame_counter & 1) == 0) sprite_A[k]--;
        if (!sign8((byte)(sprite_z[k] - 1)))
        {
            sprite_z_vel[k] = (byte)(sprite_z_vel[k] - 1);
            return;
        }
        sprite_z[k] = 0;
        byte a = sign8(sprite_z_vel[k]) ? sprite_z_vel[k] : (byte)0;
        sprite_z_vel[k] = (byte)((byte)(-(sbyte)a) >> 1);
        if (sprite_x_vel[k] != 0)
            sprite_x_vel[k] = (byte)(sprite_x_vel[k] + (sign8(sprite_x_vel[k]) ? 1 : -1));
        if (sprite_y_vel[k] != 0)
            sprite_y_vel[k] = (byte)(sprite_y_vel[k] + (sign8(sprite_y_vel[k]) ? 1 : -1));
    }

    // -----------------------------------------------------------------------
    // Sprite_AD_OldMan (line 24649)
    // -----------------------------------------------------------------------
    static readonly ushort[] kOldMountainManMsgs = { 0x9e, 0x9f, 0xa0 };
}
