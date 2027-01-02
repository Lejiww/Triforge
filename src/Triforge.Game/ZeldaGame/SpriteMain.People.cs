using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.Sprite;
using static Triforge.ZeldaGame.TypeHelpers;

namespace Triforge.ZeldaGame;

/// <summary>sprite_main.c: the people, animals and shops of the world.</summary>
public static partial class SpriteMain
{
    // =========================================================================
    // ArcheryGame (sprite type 0x65)
    // =========================================================================
    public static void Sprite_65_ArcheryGame(int k)
    {
        link_num_arrows = sprite_subtype[k];
        if (sprite_A[k] == 0)
            ArcheryGame_Host(k);
        else
            Sprite_GoodOrBadArcheryTarget(k);
    }

    private static readonly byte[] kArcheryGameGuy_Gfx = { 3, 4, 3, 2 };
    private static void ArcheryGame_Host(int k)  // 858217
    {
        if (archery_game_arrows_left == 0)
            archery_game_out_of_arrows++;
        ArcheryGameGuy_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        sprite_flags4[k] = 0;
        if (Sprite_CheckDamageToLink_same_layer(k)) {
            Sprite_NullifyHookshotDrag();
            link_speed_setting = 0;
            Player.Link_CancelDash();
        }
        if (sprite_delay_main[k] != 0) {
            if ((sprite_delay_main[k] & 7) == 0)
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x11);
            sprite_graphics[k] = (byte)((sprite_delay_main[k] & 4) >> 2);
        } else {
            sprite_graphics[k] = kArcheryGameGuy_Gfx[sprite_ai_state[k] != 0 ? (frame_counter >> 5 & 3) : 0];
        }

        switch (sprite_ai_state[k]) {
        case 0:
            sprite_flags4[k] = 10;
            if (Sprite_CheckDamageToLink_same_layer(k) && Sprite_PressedA(k)) {
                sprite_ai_state[k] = 1;
                ArcheryGameGuy_ShowMsg(k, 0x85);
            }
            break;
        case 1:
        case 3:
            if (choice_in_multiselect_box == 0 && link_rupees_goal >= 20) {
                sprite_head_dir[k] = 0;
                byte_7E0B88 = 0;
                sprite_ai_state[k] = 2;
                ArcheryGameGuy_ShowMsg(k, 0x86);
            } else {
                sprite_ai_state[k] = 0;
                ArcheryGameGuy_ShowMsg(k, 0x87);
            }
            break;
        case 2:
            ArcheryGame_Host_ProctorGame(k);
            break;
        }
    }

    private static readonly byte[] kArcheryGame_CashPrize = { 4, 8, 16, 32, 64, 99, 99, 99, 99, 99 };
    private static readonly sbyte[] kArcheryTarget_X = { -24, 8 };
    private static void Sprite_GoodOrBadArcheryTarget(int k)
    {
        if (sprite_A[k] == 1) {
            // good target
            if (sprite_G[k] >= 5)
                sprite_B[k] = 6;
            sprite_flags2[k] &= unchecked((byte)~0x1f);
            int j = sprite_delay_aux2[k] != 0 ? sprite_delay_aux2[k] : (sprite_subtype2[k] >> 3);
            sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & ~0x40 | (j & 4) << 4);
            cur_sprite_y = (ushort)((cur_sprite_y & 0xff00) | (byte)(cur_sprite_y - 3));
            SpriteDraw_SingleLarge(k);
            if (sprite_delay_aux2[k] != 0) {
                if (sprite_delay_aux2[k] == 96 && submodule_index == 0) {
                    sprite_delay_main[0] = 112;
                    link_rupees_goal += kArcheryGame_CashPrize[sprite_B[k] - 1];
                }
                sprite_flags2[k] |= 5;
                ArcheryGame_DrawPrize(k);
            }
        } else {
            // bad target
            sprite_flags2[k] &= unchecked((byte)~0x1f);
            cur_sprite_y = (ushort)((cur_sprite_y & 0xff00) | (byte)(cur_sprite_y + 3));
            SpriteDraw_SingleLarge(k);
        }
        if (Sprite_ReturnIfInactive(k))
            return;

        if (sprite_delay_aux3[k] == 1)
            sound_effect_1 = 0x3c;
        sprite_subtype2[k]++;
        Sprite_MoveX(k);
        if (sprite_delay_aux1[k] == 0) {
            sprite_ignore_projectile[k] = sprite_delay_main[k];
            if (sprite_delay_main[k] == 0) {
                if (Sprite_CheckTileCollision(k) != 0) {
                    sprite_delay_main[k] = 16;
                    sprite_delay_aux2[k] = 0;
                }
            } else if (sprite_delay_main[k] == 1) {
                sprite_x_lo[k] = (byte)kArcheryTarget_X[sprite_graphics[k]];
                sprite_x_hi[k] = DungBigRoom.ScreenX(k);   // (Link's screen; port: a mod's big room: in its part)
                sprite_delay_aux1[k] = 32;
                sprite_G[k] = 0;
            }
        }
    }
    // =========================================================================
    // DebirandoPit (sprite type 0x63)
    // =========================================================================
    private static readonly byte[] kDebirandoPit_OpeningGfx = { 5, 4, 3, 3 };
    private static readonly byte[] kDebirandoPit_ClosingGfx = { 3, 3, 4, 5 };

    public static void Sprite_59_LostWoodsBird(int k)
    {
        if (sprite_delay_aux1[k] != 0) return;
        sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & ~0x40) | (sign8(sprite_x_vel[k]) ? 0 : 0x40));
        SpriteDraw_SingleLarge(k);
        if (Sprite_ReturnIfInactive(k)) return;
        Sprite_MoveXY(k);
        Sprite_MoveZ(k);
        if (sprite_ai_state[k] == 0)
        {
            sprite_graphics[k] = 0;
            sprite_z_vel[k]--;
            if (sign8((byte)(sprite_z_vel[k] - 0xf1)))
                sprite_ai_state[k] = 1;
        }
        else
        {
            sprite_z_vel[k] += 2;
            if (!sign8((byte)(sprite_z_vel[k] - 0x10)))
                sprite_ai_state[k] = 0;
            sprite_graphics[k] = (byte)(++sprite_subtype2[k] >> 1 & 1);
        }
    }

    public static void Sprite_5A_LostWoodsSquirrel(int k)
    {
        if (sprite_delay_aux1[k] != 0) return;
        sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & ~0x40) | (sign8(sprite_x_vel[k]) ? 0 : 0x40));
        SpriteDraw_SingleLarge(k);
        if (Sprite_ReturnIfInactive(k)) return;
        Sprite_MoveXY(k);
        Sprite_MoveZ(k);
        sprite_z_vel[k] -= 2;
        if (sign8(sprite_z[k]))
        {
            sprite_z[k] = 0;
            sprite_z_vel[k] = 16;
            sprite_delay_main[k] = 12;
        }
        sprite_graphics[k] = (byte)(sprite_delay_main[k] != 0 ? 1 : 0);
    }

    // =========================================================================
    // KingZora (sprite type 0x52)
    // =========================================================================
    public static void Sprite_52_KingZora(int k)
    {
        ZoraKing_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        switch (sprite_ai_state[k])
        {
            case 0: // WaitingForPlayer
                if ((ushort)(link_x_coord - cur_sprite_x + 16) < 32 &&
                    (ushort)(link_y_coord - cur_sprite_y + 48) < 96)
                {
                    Player.Link_CancelDash();
                    sprite_delay_main[k] = 127;
                    sound_effect_1 = 0x35;
                    sprite_ai_state[k] = 1;
                    for (int j = 15; j >= 0; j--)
                    {
                        if (j != k && (sprite_defl_bits[j] & 0x80) == 0)
                        {
                            if (sprite_state[j] == 10)
                            {
                                link_state_bits = 0;
                                link_picking_throw_state = 0;
                            }
                            Sprite_KillSelf(j);
                        }
                    }
                }
                break;
            case 1: // RumblingGround
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 2;
                    sprite_delay_main[k] = 127;
                    bg1_x_offset = 0;
                    sprite_graphics[k] = 4;
                }
                else
                {
                    bg1_x_offset = (ushort)(short)((sprite_delay_main[k] & 1) != 0 ? -1 : 1);
                    flag_is_link_immobilized = 1;
                }
                break;
            case 2: // Surfacing
            {
                ReadOnlySpan<byte> kZoraKing_Surfacing_Gfx = [0, 0, 0, 3, 9, 8, 7, 6, 9, 8, 7, 6, 5, 4, 5, 4];
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k] = 3;
                    sprite_delay_main[k] = 127;
                }
                else
                {
                    if (sprite_delay_main[k] == 28)
                    {
                        sprite_delay_aux2[k] = 15;
                        Sprite_SpawnBigSplash(k);
                    }
                    sprite_graphics[k] = kZoraKing_Surfacing_Gfx[sprite_delay_main[k] >> 3];
                }
                break;
            }
            case 3: // Dialogue
            {
                ReadOnlySpan<byte> kZoraKing_Dialogue_Gfx = [0, 0, 1, 2, 1, 2, 0, 0];
                int j = sprite_delay_main[k];
                if (j == 0)
                {
                    sprite_ai_state[k] = 4;
                    sprite_delay_main[k] = 36;
                    return;
                }
                sprite_graphics[k] = kZoraKing_Dialogue_Gfx[j >> 4];
                if (j == 80)
                {
                    dialogue_message_index = 0x142;
                    Sprite_ShowMessageMinimal();
                }
                else if (j == 79)
                {
                    if (choice_in_multiselect_box == 0)
                    {
                        dialogue_message_index = 0x143;
                        Sprite_ShowMessageMinimal();
                    }
                    else
                    {
                        dialogue_message_index = 0x146;
                        Sprite_ShowMessageMinimal();
                        sprite_delay_main[k] = 0x30;
                    }
                }
                else if (j == 78)
                {
                    if (choice_in_multiselect_box == 0 && link_rupees_goal >= (ParallelWorlds.On ? 50 : 500))   // (05:9A9A)
                    {
                        link_rupees_goal -= (ushort)(ParallelWorlds.On ? 50 : 500);
                        dialogue_message_index = 0x144;
                        Sprite_ShowMessageMinimal();
                        sprite_E[k] = 1;
                    }
                    else
                    {
                        dialogue_message_index = 0x145;
                        Sprite_ShowMessageMinimal();
                        sprite_delay_main[k] = 0x30;
                    }
                }
                else if (j == 77)
                {
                    if (sprite_E[k] != 0)
                        Sprite_Zora_RegurgitateFlippers(k);
                }
                break;
            }
            case 4: // Submerge
            {
                ReadOnlySpan<byte> kZoraKing_Submerge_Gfx = [
                    12, 12, 12, 12, 12, 12, 11, 11, 11, 11, 11, 10, 10, 10, 10, 3, 3, 3, 3, 3, 3
                ];
                int j = sprite_delay_main[k];
                if (j == 0)
                {
                    Sprite_KillSelf(k);
                    flag_is_link_immobilized = 0;
                }
                else
                {
                    if (j == 29)
                    {
                        sprite_delay_aux2[k] = 15;
                        Sprite_SpawnBigSplash(k);
                    }
                    sprite_graphics[k] = kZoraKing_Submerge_Gfx[sprite_delay_main[k] >> 1];
                }
                break;
            }
        }
    }

    // Sprite_Zora_RegurgitateFlippers defined in SpriteMain_Part4.cs

    // Sprite_SpawnBigSplash defined in Sprite.cs

    private static readonly sbyte[] kZoraKing_Draw_X0 = {
        -8,  8,  -8,  8, -8, 8, -8, 8, -8, 8, -8, 8,  -8,  8,  -8,  8,
        0,  0,   0,  0,  0, 0,  0, 0, -8, 8, -8, 8,  -8,  8,  -8,  8,
        -8,  8,  -8,  8, -8, 8, -8, 8, -9, 9, -9, 9, -10, 10, -10, 10,
        -11, 11, -11, 11,
    };
    private static readonly sbyte[] kZoraKing_Draw_Y0 = {
        -18, -18, -2, -2, -18, -18, -2, -2, -18, -18, -2, -2, -12, -12, 4, 4,
        0,   0,  0,  0,   0,   0,  0,  0,  -8,  -8,  8,  8,  -8,  -8, 8, 8,
        -8,  -8,  8,  8,  -8,  -8,  8,  8,  -5,  -5,  5,  5,  -5,  -5, 5, 5,
        -5,  -5,  5,  5,
    };
    private static readonly byte[] kZoraKing_Draw_Char0 = {
        0xc0, 0xc0, 0xe0, 0xe0, 0xc2, 0xea, 0xe2, 0xe2, 0xea, 0xc2, 0xe2, 0xe2, 0xc0, 0xc0, 0xe4, 0xe6,
        0x88, 0x88, 0x88, 0x88, 0x88, 0x88, 0x88, 0x88, 0xc4, 0xc6, 0xe4, 0xe6, 0xc6, 0xc4, 0xe6, 0xe4,
        0xe6, 0xe4, 0xc6, 0xc4, 0xe4, 0xe6, 0xc4, 0xc6, 0x88, 0x88, 0x88, 0x88, 0x88, 0x88, 0x88, 0x88,
        0x88, 0x88, 0x88, 0x88,
    };
    private static readonly byte[] kZoraKing_Draw_Flags0 = {
        0, 0x40,    0, 0x40,    0, 0x40,    0, 0x40, 0, 0x40,    0, 0x40,    0, 0x40,    5,    5,
        5,    5,    5,    5, 0xc5, 0xc5, 0xc5, 0xc5, 5,    5,    5,    5, 0x45, 0x45, 0x45, 0x45,
        0xc5, 0xc5, 0xc5, 0xc5, 0x85, 0x85, 0x85, 0x85, 4, 0x44, 0x84, 0xc4,    4, 0x44, 0x84, 0xc4,
        4, 0x44, 0x84, 0xc4,
    };
    private static readonly sbyte[] kZoraKing_Draw_X1 = { -23, 23, 23, 23, -20, -15, 13, 18 };
    private static readonly sbyte[] kZoraKing_Draw_Y1 = { -8, -8, -8, -8, -7, 0, 0, -7 };
    private static readonly byte[] kZoraKing_Draw_Char1 = { 0xae, 0xae, 0xae, 0xae, 0xac, 0xac, 0xac, 0xac };
    private static readonly byte[] kZoraKing_Draw_Flags1 = { 0, 0x40, 0x40, 0x40, 0, 0, 0x40, 0x40 };
    private static void ZoraKing_Draw(int k)  // 859cab
    {
        PrepOamCoordsRet info = new();
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;

        if (sprite_ai_state[k] >= 2) {
            int oam0 = Oam.GetOamCurPtr();
            int g0 = sprite_graphics[k];
            for (int i = 3; i >= 0; i--, oam0 += 4) {
                int j = g0 * 4 + i;
                g_ram[oam0 + 0] = (byte)(kZoraKing_Draw_X0[j] + info.x);
                g_ram[oam0 + 1] = (byte)(kZoraKing_Draw_Y0[j] + info.y);
                g_ram[oam0 + 2] = kZoraKing_Draw_Char0[j];
                byte f = kZoraKing_Draw_Flags0[j];
                g_ram[oam0 + 3] = (byte)(((f & 0xf) != 0 ? f : f | info.flags) | 0x20);
            }
            Sprite_CorrectOamEntries(k, 3, 2);
            if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
                return;
        }

        if (sprite_delay_aux2[k] == 0)
            return;

        Oam_AllocateFromRegionC(0x10);
        int oam = Oam.GetOamCurPtr();
        int g = (sprite_delay_aux2[k] >> 1) & 4;
        for (int i = 3; i >= 0; i--, oam += 4) {
            int j = g + i;
            Oam.SetOamPlain(oam, (byte)(kZoraKing_Draw_X1[j] + info.x), (byte)(kZoraKing_Draw_Y1[j] + info.y),
                         kZoraKing_Draw_Char1[j], (byte)(kZoraKing_Draw_Flags1[j] | 0x24), 2);
        }
    }

    static void Sprite_HumanMulti_1(int k)
    {
        switch (sprite_subtype2[k]) {
        case 0: Sprite_FluteDad(k); break;
        case 1: Sprite_ThiefHideoutGuy(k); break;
        case 2: Sprite_BlindsHutGuy(k); break;
        }
    }

    static void Sprite_FluteDad(int k)
    {
        FluteBoyFather_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        sprite_graphics[k] = (byte)(frame_counter < 48 ? 2 : (frame_counter >> 7) & 1);
        if (sprite_ai_state[k] != 0) {
            Sprite.Sprite_ShowSolicitedMessage(k, 0xa3);
            sprite_graphics[k] = 2;
        } else if (GearStory.Flute < 2) {
            Sprite.Sprite_ShowSolicitedMessage(k, 0xa1);
        } else {
            int r = Sprite.Sprite_ShowSolicitedMessage(k, 0xa4);
            if ((r & 0x100) == 0 && hud_cur_item == 13 && (joypad1H_last & 0x40) != 0 && Sprite.Sprite_CheckDamageToLink_same_layer(k)) {
                Sprite.Sprite_ShowMessageUnconditional(0xa2);
                sprite_ai_state[k]++;
                sprite_graphics[k] = 2;
            }
        }
    }

    static void FluteBoyFather_Draw(int k)
    {
        PrepOamCoordsRet info = default;
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kFluteBoyFather_Dmd, 2, ref info, sprite_graphics[k] * 2);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    static void Sprite_ThiefHideoutGuy(int k)
    {
        if ((frame_counter & 3) == 0) {
            sprite_graphics[k] = 2;
            byte dir = Sprite.Sprite_DirectionToFaceLink(k);
            sprite_head_dir[k] = (byte)(dir == 3 ? 2 : dir);
        }
        sprite_oam_flags[k] = 15;
        Sprite.Oam_AllocateDeferToPlayer(k);
        Thief_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        Sprite.Sprite_ShowSolicitedMessage(k, 0x171);
        sprite_graphics[k] = 2;
    }

    static void Sprite_BlindsHutGuy(int k)
    {
        BlindHideoutGuy_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        Sprite.Sprite_TrackBodyToHead(k);
        sprite_head_dir[k] = 0;
        int j = Sprite.Sprite_ShowSolicitedMessage(k, 0x172);
        if ((j & 0x100) != 0)
            sprite_D[k] = sprite_head_dir[k] = (byte)j;
    }

    static void BlindHideoutGuy_Draw(int k)
    {
        PrepOamCoordsRet info = default;
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kBlindHideoutGuy_Dmd, 2, ref info, sprite_graphics[k] * 2 + sprite_D[k] * 4);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // =========================================================================
    // Sprite_SweepingLady (C: sprite_main.c:12719)
    // =========================================================================
    internal static readonly DrawMultipleData[] kSweepingLadyDmd = {
        new(0, -7, 0x008e, 2), new(0,  5, 0x008a, 2),
        new(0, -8, 0x008e, 2), new(0,  4, 0x008c, 2),
    };

    static void Sprite_SweepingLady(int k)
    {
        SweepingLady_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_ShowSolicitedMessage(k, 0xa5);
        Sprite.Sprite_BehaveAsBarrier(k);
        sprite_graphics[k] = (byte)(frame_counter >> 4 & 1);
    }

    static void SweepingLady_Draw(int k)
    {
        PrepOamCoordsRet info = default;
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kSweepingLadyDmd, 2, ref info, sprite_graphics[k] * 2);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // =========================================================================
    // Sprite_Lumberjacks (C: sprite_main.c:12740)
    // =========================================================================
    static readonly ushort[] kLumberJackMsg = { 0x12c, 0x12d, 0x12e, 0x12d };
    static readonly DrawMultipleData[] kLumberJacks_Dmd = {
        new(-23,  5, 0x02be, 0), new(-15,  5, 0x02bf, 0), new( -7,  5, 0x02bf, 0),
        new(  1,  5, 0x02bf, 0), new(  9,  5, 0x02bf, 0), new( 17,  5, 0x02bf, 0),
        new( 25,  5, 0x42be, 0), new(-32, -8, 0x40a8, 2), new(-32,  4, 0x40a6, 2),
        new( 30, -8, 0x00a8, 2), new( 31,  4, 0x00a4, 2),
        new(-19,  5, 0x02be, 0), new(-11,  5, 0x02bf, 0), new( -3,  5, 0x02bf, 0),
        new(  5,  5, 0x02bf, 0), new( 13,  5, 0x02bf, 0), new( 21,  5, 0x02bf, 0),
        new( 29,  5, 0x42be, 0), new(-31, -8, 0x40a8, 2), new(-32,  4, 0x40a4, 2),
        new( 31, -8, 0x00a8, 2), new( 31,  4, 0x00a6, 2),
        new(-19,  5, 0x02be, 0), new(-11,  5, 0x02bf, 0), new( -3,  5, 0x02bf, 0),
        new(  5,  5, 0x02bf, 0), new( 13,  5, 0x02bf, 0), new( 21,  5, 0x02bf, 0),
        new( 29,  5, 0x42be, 0), new(-32, -8, 0x400e, 2), new(-32,  4, 0x40a4, 2),
        new( 32, -8, 0x000e, 2), new( 31,  4, 0x00a6, 2),
    };

    static void Sprite_Lumberjacks(int k)
    {
        Lumberjacks_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (Lumberjack_CheckProximity(k, 0)) {
            Sprite.Sprite_NullifyHookshotDrag();
            link_speed_setting = 0;
            Player.Link_CancelDash();
        }
        if (!Sprite.Sprite_CheckIfLinkIsBusy() && Lumberjack_CheckProximity(k, 1) && Sprite.Sprite_PressedA(k)) {
            int msg = ((byte)link_x_coord >= sprite_x_lo[k] ? 1 : 0) + (GearStory.StorySword >= 2 ? 2 : 0);
            Sprite.Sprite_ShowMessageUnconditional(kLumberJackMsg[msg]);
        }
        sprite_graphics[k] = (byte)(frame_counter >> 5 & 1);
    }

    static bool Lumberjack_CheckProximity(int k, int j)
    {
        ReadOnlySpan<byte> kX = [48, 52]; byte[] kY = { 19, 20 }; byte[] kW = { 98, 106 }; byte[] kH = { 37, 40 };
        return (ushort)(cur_sprite_x - link_x_coord + kX[j]) < kW[j] &&
               (ushort)(cur_sprite_y - link_y_coord + kY[j]) < kH[j];
    }

    static void Lumberjacks_Draw(int k)
    {
        Sprite.Sprite_DrawMultiple(k, kLumberJacks_Dmd, sprite_graphics[k] * 11, 11);
    }

    // =========================================================================
    // Sprite_FortuneTeller (C: sprite_main.c:12805)
    // =========================================================================
    static readonly byte[] kFortuneTeller_Prices = { 10, 15, 20, 30 };
    static readonly byte[] kFortuneTeller_Readings = {
        0xea, 0xeb, 0xec, 0xed, 0xee, 0xef, 0xf0, 0xf1,
        0xf6, 0xf7, 0xf8, 0xf9, 0xfa, 0xfb, 0xfc, 0xfd
    };
    static readonly DrawMultipleData[] kFortuneTeller_Dmd = {
        new( 0, -48, 0x000c, 2), new( 0, -32, 0x002c, 0), new( 8, -32, 0x402c, 0),
        new( 0, -48, 0x000a, 2), new( 0, -32, 0x002a, 0), new( 8, -32, 0x402a, 0),
        new(-4, -40, 0x0066, 2), new( 4, -40, 0x4066, 2), new(-4, -40, 0x0066, 2),
        new(-4, -40, 0x0068, 2), new( 4, -40, 0x4068, 2), new(-4, -40, 0x0068, 2),
    };

    static void Sprite_FortuneTeller(int k)
    {
        switch (sprite_subtype2[k]) {
        case 0:
            FortuneTeller_Draw(k);
            if (Sprite.Sprite_ReturnIfInactive(k)) return;
            FortuneTeller_LightOrDarkWorld(k, (savegame_is_darkworld >> 6 & 1) != 0);
            break;
        case 1:
            if (Sprite.Sprite_ReturnIfInactive(k)) return;
            if (Sprite.Sprite_CheckDamageToLink_same_layer(k)) {
                Sprite.Sprite_NullifyHookshotDrag();
                link_speed_setting = 0;
                Player.Link_CancelDash();
            }
            break;
        }
    }

    static void FortuneTeller_LightOrDarkWorld(int k, bool dark_world)
    {
        int j;
        switch (sprite_ai_state[k]) {
        case 0:
            sprite_graphics[k] = 0;
            sprite_A[k] = (byte)((j = (Misc.GetRandomNumber() & 3)) << 1);
            sprite_ai_state[k] = (byte)(link_rupees_goal < kFortuneTeller_Prices[j] ? 1 : 2);
            break;
        case 1:
            Sprite.Sprite_ShowSolicitedMessage(k, 0xf2);
            break;
        case 2:
            if ((Sprite.Sprite_ShowSolicitedMessage(k, 0xf3) & 0x100) != 0) {
                sprite_delay_main[k] = 255;
                flag_is_link_immobilized = 1;
                sprite_ai_state[k] = 3;
            }
            break;
        case 3:
            if (choice_in_multiselect_box == 0) {
                if (sprite_delay_main[k] == 0) sprite_ai_state[k]++;
                sprite_graphics[k] = (byte)(frame_counter >> 4 & 1);
            } else {
                if (!GameCode.Has(CodeDifference.FortuneTellerSilentNo))
                    Sprite.Sprite_ShowMessageUnconditional(0xf5);
                sprite_ai_state[k] = 2;
                flag_is_link_immobilized = 0;
            }
            break;
        case 4:
            FortuneTeller_PerformPseudoScience(k);
            break;
        case 5:
            if (!dark_world) sprite_graphics[k] = 0;
            j = kFortuneTeller_Prices[sprite_A[k] >> 1];
            Ram.Set_dialogue_number(0, (byte)((j / 10) | ((j % 10) << 4)));
            Ram.Set_dialogue_number(1, 0);
            Sprite.Sprite_ShowMessageUnconditional(0xf4);
            sprite_ai_state[k]++;
            break;
        case 6:
            link_rupees_goal = (ushort)(link_rupees_goal - kFortuneTeller_Prices[sprite_A[k] >> 1]);
            sprite_ai_state[k]++;
            link_hearts_filler = 160;
            flag_is_link_immobilized = 0;
            break;
        case 7:
            break;
        }
    }

    static void FortuneTeller_PerformPseudoScience(int k)
    {
        sprite_graphics[k] = 0;
        sprite_ai_state[k]++;
        byte[] slots = { 0, 0 };
        int n = 0;
        if (savegame_map_icons_indicator < 3) goto done;
        if (GearStory.Book == 0) { slots[n++] = 2; if (n == 2) goto done; }
        if ((link_which_pendants & 2) == 0) { slots[n++] = 1; if (n == 2) goto done; }
        if (GearStory.Mushroom < 2) { slots[n++] = 3; if (n == 2) goto done; }
        if (GearStory.Flippers == 0) { slots[n++] = 4; if (n == 2) goto done; }
        if (GearStory.MoonPearl == 0) { slots[n++] = 5; if (n == 2) goto done; }
        if (sram_progress_indicator < 3) { slots[n++] = 6; if (n == 2) goto done; }
        if (link_magic_consumption == 0) { slots[n++] = 7; if (n == 2) goto done; }
        if (GearStory.Bombos == 0) { slots[n++] = 8; if (n == 2) goto done; }
        if ((sram_progress_indicator_3 & 0x10) == 0) { slots[n++] = 9; if (n == 2) goto done; }
        if ((sram_progress_indicator_3 & 0x20) == 0) { slots[n++] = 10; if (n == 2) goto done; }
        if (GearStory.Cape == 0) { slots[n++] = 11; if (n == 2) goto done; }
        if ((Ram.Get_save_ow_event_info(0x5b) & 2) == 0) { slots[n++] = 12; if (n == 2) goto done; }
        if (GearStory.StorySword < 4) { slots[n++] = 13; if (n == 2) goto done; }
        slots[n++] = 14; if (n == 2) goto done;
        slots[n++] = 15;
    done:
        int jj = ((sram_progress_flags ^= 0x40) & 0x40) != 0 ? 1 : 0;
        int reading = kFortuneTeller_Readings[slots[jj]];
        reading = GameHost.Story.FortuneFor(reading);   // port: mods' readings (Game.Story.FortuneTeller)
        Sprite.Sprite_ShowMessageUnconditional((ushort)reading);
    }

    static void FortuneTeller_Draw(int k)
    {
        int j = (savegame_is_darkworld >> 6 & 1) * 2 + sprite_graphics[k];
        Sprite.Sprite_DrawMultiple(k, kFortuneTeller_Dmd, j * 3, 3);
    }

    // =========================================================================
    // Sprite_MazeGameGuy (C: sprite_main.c:12926)
    // =========================================================================
    static readonly DrawMultipleData[] kMazeGameGuy_Dmd = {
        new(0, -10, 0x0000, 2), new(0,   0, 0x0020, 2),
        new(0, -10, 0x0000, 2), new(0,   0, 0x0020, 2),
        new(0, -10, 0x0000, 2), new(0,   0, 0x0020, 2),
        new(0, -10, 0x0000, 2), new(0,   0, 0x0020, 2),
        new(0, -10, 0x4002, 2), new(0,   0, 0x0020, 2),
        new(0, -10, 0x4002, 2), new(0,   0, 0x0020, 2),
        new(0, -10, 0x0002, 2), new(0,   0, 0x0020, 2),
        new(0, -10, 0x0002, 2), new(0,   0, 0x0020, 2),
    };

    /// <summary>Port: the maze race's own mark of having gone elsewhere (GameFaults.RaceSharesItsFlag), a byte the game has no use for.</summary>
    internal static byte RaceLeft { get => g_ram[0x21b]; set => g_ram[0x21b] = value; }

    static void Sprite_MazeGameGuy(int k)
    {
        MazeGameGuy_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_TrackBodyToHead(k);
        sprite_head_dir[k] = 0;
        Sprite.Sprite_BehaveAsBarrier(k);
        sprite_graphics[k] = (byte)(frame_counter >> 3 & 1);
        if (ParallelWorlds.On) {   // (0D:CC10)
            Sprite.Sprite_ShowMessageOnContact(k, 0xac);
            return;
        }
        if ((GameFaults.Corrected(GameFaults.RaceSharesItsFlag) ? RaceLeft : flag_overworld_area_did_change) != 0) {
            Sprite.Sprite_ShowMessageOnContact(k, 0xd0);
            return;
        }
        switch (sprite_ai_state[k]) {
        case 0: {
            word_7FFE04 = word_7FFE00;
            word_7FFE06 = word_7FFE02;
            int t = word_7FFE04 % 6000;
            int a = t / 600; t %= 600;
            int b = t / 60; t %= 60;
            int c = t / 10; t %= 10;
            Ram.Set_dialogue_number(0, (byte)(t | (c << 4)));
            Ram.Set_dialogue_number(1, (byte)(b | (a << 4)));
            int r = Sprite.Sprite_ShowMessageOnContact(k, 0xcb);
            if ((r & 0x100) != 0) {
                sprite_D[k] = sprite_head_dir[k] = (byte)r;
                sprite_ai_state[k] = 1;
            }
            break;
        }
        case 1:
            if ((Ram.Get_save_ow_event_info(OpenWorld.AreaOf(k)) & 0x40) != 0) {
                Sprite.Sprite_ShowMessageUnconditional(0xcf);
                sprite_ai_state[k] = 4;
            } else if (word_7FFE04 < 16) {
                Sprite.Sprite_ShowMessageUnconditional(0xcd);
                sprite_D[k] = sprite_head_dir[k] = (byte)link_player_handler_state;
                sprite_ai_state[k] = 3;
            } else {
                Sprite.Sprite_ShowMessageUnconditional(0xce);
                sprite_D[k] = sprite_head_dir[k] = (byte)link_player_handler_state;
                sprite_ai_state[k] = 2;
            }
            break;
        case 2: {
            int j = Sprite.Sprite_ShowMessageOnContact(k, 0xce);
            if ((j & 0x100) != 0) sprite_D[k] = sprite_head_dir[k] = (byte)j;
            break;
        }
        case 3: {
            int j = Sprite.Sprite_ShowSolicitedMessage(k, 0xcd);
            if ((j & 0x100) != 0) sprite_D[k] = sprite_head_dir[k] = (byte)j;
            break;
        }
        case 4: {
            int j = Sprite.Sprite_ShowSolicitedMessage(k, 0xcf);
            if ((j & 0x100) != 0) sprite_D[k] = sprite_head_dir[k] = (byte)j;
            break;
        }
        }
    }

    static void MazeGameGuy_Draw(int k)
    {
        PrepOamCoordsRet info = default;
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kMazeGameGuy_Dmd, 2, ref info, sprite_graphics[k] * 2 + sprite_D[k] * 4);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // =========================================================================
    // QuarrelBros, YoungSnitch, InnKeeper, Witch, OldSnitch, RunningMan,
    // BottleVendor, TroughBoy (lines 5743-7192) - stubs
    // =========================================================================

    // C: sprite_main.c:5743
    private static void Sprite_QuarrelBros(int k)  // 85e013
    {
        QuarrelBros_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        Sprite.Sprite_TrackBodyToHead(k);
        sprite_head_dir[k] = (byte)(Sprite.Sprite_DirectionToFaceLink(k) ^ 3);
        if (ParallelWorlds.On) {   // (05:E026)
            Sprite.Sprite_ShowSolicitedMessage(k, (ushort)(sprite_x_hi[k] == 6 ? 0xbd : 0x131));
        } else if ((dungeon_room_index & 1) == 0) {
            Sprite.Sprite_ShowSolicitedMessage(k, 0x131);
        } else if ((dung_door_opened & 0xff00) == 0) {
            Sprite.Sprite_ShowSolicitedMessage(k, 0x12f);
        } else {
            Sprite.Sprite_ShowSolicitedMessage(k, 0x130);
        }
        Sprite.Sprite_BehaveAsBarrier(k);
    }

    private static readonly Sprite.DrawMultipleData[] kQuarrelBros_Dmd = {
        new(0, -12, 0x0004, 2),
        new(0,   0, 0x000a, 2),
        new(0, -11, 0x0004, 2),
        new(0,   1, 0x400a, 2),
        new(0, -12, 0x0004, 2),
        new(0,   0, 0x000a, 2),
        new(0, -11, 0x0004, 2),
        new(0,   1, 0x400a, 2),
        new(0, -12, 0x0008, 2),
        new(0,   0, 0x000a, 2),
        new(0, -11, 0x0008, 2),
        new(0,   1, 0x400a, 2),
        new(0, -12, 0x4008, 2),
        new(0,   0, 0x000a, 2),
        new(0, -11, 0x4008, 2),
        new(0,   1, 0x400a, 2),
    };
    private static void QuarrelBros_Draw(int k)  // 85e17f
    {
        PrepOamCoordsRet info = new();
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kQuarrelBros_Dmd, 2, ref info, sprite_graphics[k] * 2 + sprite_D[k] * 4);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    private static void Sprite_YoungSnitchLady(int k)  // 85e2f2
    {
        Sprite_OldSnitchLady(k);
    }

    internal static readonly Sprite.DrawMultipleData[] kYoungSnitchLady_Dmd = {
        new(0, -8, 0x0026, 2),
        new(0,  0, 0x00e8, 2),
        new(0, -7, 0x0026, 2),
        new(0,  1, 0x40e8, 2),
        new(0, -8, 0x0024, 2),
        new(0,  0, 0x00c2, 2),
        new(0, -7, 0x0024, 2),
        new(0,  1, 0x40c2, 2),
        new(0, -8, 0x0028, 2),
        new(0,  0, 0x00e4, 2),
        new(0, -7, 0x0028, 2),
        new(0,  1, 0x00e6, 2),
        new(0, -8, 0x4028, 2),
        new(0,  0, 0x40e4, 2),
        new(0, -7, 0x4028, 2),
        new(0,  1, 0x40e6, 2),
    };
    private static void YoungSnitchLady_Draw(int k)  // 85e37f
    {
        PrepOamCoordsRet info = new();
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kYoungSnitchLady_Dmd, 2, ref info, sprite_graphics[k] * 2 + sprite_D[k] * 4);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    private static void Sprite_InnKeeper(int k)  // 85e3af
    {
        InnKeeper_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        Sprite.Sprite_BehaveAsBarrier(k);
        Sprite.Sprite_ShowSolicitedMessage(k, (ushort)((ParallelWorlds.On ? player_is_indoors : GearStory.Flippers) != 0 ? 0x183 : 0x182));
    }

    internal static readonly Sprite.DrawMultipleData[] kInnKeeper_Dmd = {
        new(0, -8, 0x00c4, 2),
        new(0,  0, 0x00ca, 2),
    };
    private static void InnKeeper_Draw(int k)  // 85e3dc
    {
        PrepOamCoordsRet info = new();
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kInnKeeper_Dmd, 2, ref info, 0);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    private static void Sprite_Witch(int k)  // 85e3fb
    {
        Witch_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        byte bak0 = sprite_flags4[k];
        sprite_flags4[k] = 2;
        if (Sprite.Sprite_CheckDamageToLink_same_layer(k)) {
            Sprite.Sprite_NullifyHookshotDrag();
            link_speed_setting = 0;
            Player.Link_CancelDash();
        }
        sprite_flags4[k] = bak0;
        if (frame_counter == 0)
            sprite_A[k] = (byte)((Misc.GetRandomNumber() & 1) + 2);
        int shift = sprite_A[k] + 1;
        sprite_graphics[k] = (byte)((frame_counter >> shift) & 7);
        if (Sprite.Sprite_CheckIfLinkIsBusy())
            return;
        switch (sprite_ai_state[k]) {
        case 0:  // main
            byte mushroom = ParallelWorlds.Of123 && g_ram[0xF349] != 0 ? (byte)0 : GearStory.Mushroom;   // (05:E462)
            if (mushroom == 0) {
                if ((Get_save_dung_info(0x109) & 0x80) != 0)
                    Sprite.Sprite_ShowSolicitedMessage(k, 0x4b);
                else
                    Sprite.Sprite_ShowSolicitedMessage(k, 0x4a);
            } else if (mushroom == 1) {
                if ((joypad1H_last & 0x40) == 0) {
                    Sprite.Sprite_ShowSolicitedMessage(k, 0x4c);
                } else if (Sprite.Sprite_CheckDamageToLink_same_layer(k) && hud_cur_item == 5 /* kHudItem_Mushroom */) {
                    Witch_AcceptShroom(k);
                }
            } else {
                Sprite.Sprite_ShowSolicitedMessage(k, 0x4a);
            }
            break;
        case 1:  // grant cane of byrna
            sprite_ai_state[k] = 0;
            item_receipt_method = 0;
            Player.Link_ReceiveItem(0x18, 0);
            break;
        }
    }

    /// <summary>Port: Link stands where the witch takes the mushroom.</summary>
    internal static bool IsWitchNear()
    {
        for (int k = 0; k < 16; k++)
            if (sprite_state[k] == 9 && sprite_type[k] == 0x36 && Sprite.Sprite_CheckDamageToLink_same_layer(k))
                return true;
        return false;
    }

    private static void Witch_AcceptShroom(int k)  // 85e4cf
    {
        if (link_item_mushroom != 2) link_item_mushroom = 0;   // port: the powder he already had stays (GearStory.Mushroom)
        Set_save_dung_info(0x109, (ushort)(Get_save_dung_info(0x109) | 0x80));
        sound_effect_1 = 0;
        Hud.Hud_RefreshIcon();
        Sprite.Sprite_ShowMessageUnconditional(0x4b);
        Misc.SpriteSfx_QueueSfx1WithPan(k, 0xd);
        flag_overworld_area_did_change = 0;
    }

    // OamEntSigned {x, y, charnum, flags}
    private static readonly sbyte[] kWitch_DrawDataA_X = { -3, -3, -2, -2, -1, -1, 0, 0, 1, 1, 0, 0, -1, -1, -3, -3 };
    private static readonly sbyte[] kWitch_DrawDataA_Y = { 8, 16, 8, 16, 8, 16, 9, 17, 10, 18, 11, 18, 10, 18, 9, 17 };
    private static readonly byte[] kWitch_DrawDataA_Char = { 0xae, 0xbe, 0xae, 0xbe, 0xaf, 0xbf, 0xaf, 0xbf, 0xaf, 0xbf, 0xaf, 0xbf, 0xae, 0xbe, 0xae, 0xbe };
    private static readonly sbyte[] kWitch_DrawDataB_X = { 0, -11, -3 };
    private static readonly sbyte[] kWitch_DrawDataB_Y = { -4, 15, 15 };
    private static readonly byte[] kWitch_DrawDataB_Char = { 0x80, 0x86, 0x86 };
    private static readonly byte[] kWitch_DrawDataB_Flags = { 0x00, 0x04, 0x44 };
    private static readonly sbyte[] kWitch_DrawDataC_X = { 0, 0 };
    private static readonly sbyte[] kWitch_DrawDataC_Y = { 4, 4 };
    private static readonly byte[] kWitch_DrawDataC_Char = { 0x84, 0x82 };
    private static void Witch_Draw(int k)  // 85e55d
    {
        PrepOamCoordsRet info = new();
        if (Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        Sprite.Oam_AllocateDeferToPlayer(k);
        int oam = Oam.GetOamCurPtr();
        int g = sprite_graphics[k] * 2;
        byte x = (byte)dungmap_var7;
        byte y = (byte)(dungmap_var7 >> 8);

        Oam.SetOamPlain(oam + 0, (byte)(x + kWitch_DrawDataA_X[g + 0]), (byte)(y + kWitch_DrawDataA_Y[g + 0]), (byte)(info.r4 | kWitch_DrawDataA_Char[g + 0]), info.flags, 0);
        Oam.SetOamPlain(oam + 4, (byte)(x + kWitch_DrawDataA_X[g + 1]), (byte)(y + kWitch_DrawDataA_Y[g + 1]), (byte)(info.r4 | kWitch_DrawDataA_Char[g + 1]), info.flags, 0);

        for (int i2 = 0; i2 < 3; i2++) {
            Oam.SetOamPlain(oam + (i2 + 2) * 4, (byte)(x + kWitch_DrawDataB_X[i2]), (byte)(y + kWitch_DrawDataB_Y[i2]),
                        (byte)(info.r4 ^ kWitch_DrawDataB_Char[i2]),
                        (byte)(info.flags ^ kWitch_DrawDataB_Flags[i2]), 2);
        }
        int i = (ushort)(g - 6) < 6 ? 1 : 0;
        Oam.SetOamPlain(oam + 5 * 4, (byte)(x + kWitch_DrawDataC_X[i]), (byte)(y + kWitch_DrawDataC_Y[i]),
                    (byte)(info.r4 | kWitch_DrawDataC_Char[i]),
                    info.flags, 2);
        Sprite.Sprite_CorrectOamEntries(k, 5, 0xff);
    }

    private static readonly sbyte[] kOldSnitchLady_Xd = { -32, 32 };
    private static readonly sbyte[] kOldSnitchLady_Xvel = { 0, 0, -9, 9 };
    private static readonly sbyte[] kOldSnitchLady_Yvel = { -9, 9, 0, 0 };
    private static void Sprite_OldSnitchLady(int k)  // 85e6aa
    {
        int j;

        if (sprite_type[k] == 0x34) {
            if (sprite_ai_state[k] < 2)
                YoungSnitchLady_Draw(k);
        } else {
            if (sprite_subtype[k] != 0) {
                Sprite_ChickenLady(k);
                return;
            }
            if (sprite_ai_state[k] < 3)
                Lady_Draw(k);
        }

        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (sprite_ai_state[k] < 3) {
            if (player_is_indoors != 0) {
                Sprite.Sprite_TrackBodyToHead(k);
                sprite_head_dir[k] = (byte)(Sprite.Sprite_DirectionToFaceLink(k) ^ 3);
                Sprite.Sprite_ShowSolicitedMessage(k, (ushort)(!ParallelWorlds.On ? 0xad : sprite_type[k] == 0x3d ? 0x28 : 0x2f));   // (05:E772)
                return;
            }
            if (sprite_ai_state[k] == 0 && Sprite.Sprite_CheckDamageToLink_same_layer(k)) {
                sprite_D[k] = (byte)(Sprite.Sprite_DirectionToFaceLink(k) ^ 3);
                sprite_delay_main[k] = 1;
            } else {
                if (Sprite.Sprite_TrackBodyToHead(k))
                    Sprite.Sprite_MoveXY(k);
                else
                    sprite_delay_main[k] = 1;
            }
        }

        switch (sprite_ai_state[k]) {
        case 0: {
            if (sprite_delay_main[k] == 0) {
                ushort t = (ushort)((sprite_A[k] | sprite_B[k] << 8) + kOldSnitchLady_Xd[sprite_C[k]]);
                if (t == Sprite.Sprite_GetX(k)) {
                    sprite_head_dir[k] = (byte)(j = sprite_D[k] ^ 1);
                    sprite_x_vel[k] = (byte)kOldSnitchLady_Xvel[j];
                    sprite_y_vel[k] = (byte)kOldSnitchLady_Yvel[j];
                    sprite_C[k] ^= 1;
                }
            }
            sprite_graphics[k] = (byte)((k ^ frame_counter) >> 4 & 1);
            byte bak0 = sprite_flags4[k];
            sprite_flags4[k] = 3;
            j = Sprite.Sprite_ShowMessageOnContact(k, 0x2f);
            sprite_flags4[k] = bak0;
            if ((j & 0x100) != 0) {
                sprite_D[k] = (byte)j;
                Snitch_SpawnGuard(k);
                sprite_ai_state[k] = 1;
            }
            break;
        }
        case 1: {
            ushort ovx = (ushort)(overlord_x_lo[byte_7E0FDE] | overlord_x_hi[byte_7E0FDE] << 8);
            ushort ovy = (ushort)(overlord_y_lo[byte_7E0FDE] | overlord_y_hi[byte_7E0FDE] << 8);
            if (ovy >= Sprite.Sprite_GetY(k)) {
                sprite_ai_state[k] = 2;
                sprite_x_vel[k] = 0;
                sprite_y_vel[k] = 0;
                sprite_flags4[k] = 2;
                ushort pos = (ushort)(((ovy - overworld_offset_base_y) & overworld_offset_mask_y) * 8);
                pos += (ushort)(((ovx >> 3) - overworld_offset_base_x) & overworld_offset_mask_x);
                bool far = OwBigArea.FarBegin(ovx >> 3, ovy, pos, 2, 1);   // port: past the window of a mod's area of any size
                Overworld_DrawWoodenDoor(pos, false);
                if (far) OwBigArea.FarEnd();
                sprite_delay_main[k] = 16;
            } else {
                flag_is_link_immobilized = 1;
                var pt = Sprite.Sprite_ProjectSpeedTowardsLocation(k, ovx, ovy, 64);
                sprite_x_vel[k] = pt.x;
                sprite_y_vel[k] = pt.y;
                sprite_D[k] = 0;
                sprite_head_dir[k] = 0;
                sprite_graphics[k] = (byte)((k ^ frame_counter) >> 3 & 1);
            }
            break;
        }
        case 2:
            if (sprite_delay_main[k] == 0) {
                ushort ovx = (ushort)(overlord_x_lo[byte_7E0FDE] | overlord_x_hi[byte_7E0FDE] << 8);
                ushort ovy = (ushort)(overlord_y_lo[byte_7E0FDE] | overlord_y_hi[byte_7E0FDE] << 8);
                Sprite.Sprite_SetX(k, ovx);
                Sprite.Sprite_SetY(k, ovy);
                ushort pos = (ushort)(((ovy - overworld_offset_base_y) & overworld_offset_mask_y) * 8);
                pos += (ushort)(((ovx >> 3) - overworld_offset_base_x) & overworld_offset_mask_x);
                bool far = OwBigArea.FarBegin(ovx >> 3, ovy, pos, 2, 1);   // port: past the window of a mod's area of any size
                Overworld_DrawWoodenDoor(pos, true);
                if (far) OwBigArea.FarEnd();
                sprite_ai_state[k] = 3;
            }
            Sprite.Sprite_MoveXY(k);
            break;
        case 3:
            sprite_state[k] = 0;
            flag_is_link_immobilized = 0;
            break;
        }
    }

    private static readonly sbyte[] kRunningMan_Xvel2 = { -24, 24 };
    private static readonly sbyte[] kRunningMan_Xvel = { 0, 0, -54, 54 };
    private static readonly sbyte[] kRunningMan_Yvel = { -54, 54, 0, 0 };
    private static readonly sbyte[] kRunningMan_Dir = { 3, 1, 3, -1 };
    private static readonly byte[] kRunningMan_A = { 120, 24, 128, 3 };
    /// <summary>
    /// Port (the open world, the wide view): Kakariko's running man once he has left his place. He runs until he is off the
    /// screen, where the C takes him away (he is back at his place the next time): kept alive there as the others, he
    /// waited in the middle of his way, or stopped at its end, which the C never shows.
    /// </summary>
    internal static bool RunsOff(int k) => sprite_type[k] == 0x74 && (sprite_ai_state[k] != 0 || sprite_B[k] != 0);

    private static void Sprite_RunningMan(int k)  // 85e8b2
    {
        int j;
        RunningMan_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        Sprite.Sprite_TrackBodyToHead(k);
        Sprite.Sprite_BehaveAsBarrier(k);
        sprite_subtype[k] = 255;
        Sprite.Sprite_CheckTileCollision(k);
        byte bak0 = sprite_flags4[k];
        sprite_flags4[k] = 7;
        // port: caught, he speaks once, then goes on his way through Link: with Link still in his way when the text closes,
        // the C has him say it again, for ever (sprite_G: he has spoken and still touches Link)
        bool caught = Sprite.Sprite_CheckDamageToLink_same_layer(k);
        if (!caught && GameHost.PortAdditions) sprite_G[k] = 0;
        if (caught && !(GameHost.PortAdditions && sprite_G[k] != 0)) {
            sprite_C[k] = sprite_ai_state[k];
            sprite_ai_state[k] = 3;
        }
        sprite_flags4[k] = bak0;
        switch (sprite_ai_state[k]) {
        case 0:  // chill
            Sprite.Sprite_TrackBodyToHead(k);
            j = Sprite.Sprite_DirectionToFaceLink(k);
            sprite_head_dir[k] = (byte)(j ^ 3);
            if (Sprite.Sprite_CheckDamageToLink_same_layer(k)) {
                Player.Link_CancelDash();
                sprite_D[k] = (byte)(j ^ 3);
                sprite_head_dir[k] = (byte)(j | 2);
                sprite_ai_state[k] = (byte)((j & 1) + 1);
                sprite_x_vel[k] = (byte)kRunningMan_Xvel2[j & 1];
                sprite_delay_main[k] = 32;
            } else {
                sprite_x_vel[k] = 0;
                sprite_y_vel[k] = 0;
            }
            break;
        case 1:  // run left
        case 2:  // run right
            if (sprite_delay_main[k] != 0) {
                sprite_graphics[k] = (byte)(frame_counter >> 3 & 1);
                Sprite.Sprite_MoveXY(k);
            } else {
                RunningBoy_SpawnDustGarnish(k);
                sprite_graphics[k] = (byte)(frame_counter >> 2 & 1);
                j = sprite_head_dir[k];
                sprite_x_vel[k] = (byte)kRunningMan_Xvel[j];
                sprite_y_vel[k] = (byte)kRunningMan_Yvel[j];
                Sprite.Sprite_MoveXY(k);
                if (sprite_A[k] != 0) {
                    sprite_A[k]--;
                    break;
                }
                if (sprite_ai_state[k] == 1) {  // left
                    sprite_A[k] = 255;
                    sprite_head_dir[k] = 2;
                } else if (sprite_B[k] >= kRunningMan_A.Length) {
                    sprite_A[k] = 255;   // port: sent off again from his way's end (past the C's tables): straight on
                    sprite_head_dir[k] = 3;
                } else {
                    j = sprite_B[k]++;
                    sprite_A[k] = kRunningMan_A[j];
                    if (kRunningMan_Dir[j] < 0) {
                        sprite_ai_state[k] = 0;
                        sprite_subtype2[k] = 0;
                    } else {
                        sprite_head_dir[k] = (byte)kRunningMan_Dir[j];
                    }
                }
            }
            break;
        case 3:  // caught
            Sprite.Sprite_ShowMessageUnconditional((ushort)(ParallelWorlds.On ? 0xaa : 0xa6));   // (05:E999)
            if (link_player_handler_state >= Player.kPlayerState_RecoilWall)  // wtf
                sprite_D[k] = link_player_handler_state;
            sprite_ai_state[k] = sprite_C[k];
            if (GameHost.PortAdditions) sprite_G[k] = 1;
            break;
        }
    }

    internal static readonly Sprite.DrawMultipleData[] kRunningMan_Dmd = {
        new(0, -8, 0x002c, 2),
        new(0,  0, 0x08ee, 2),
        new(0, -7, 0x002c, 2),
        new(0,  1, 0x48ee, 2),
        new(0, -8, 0x002a, 2),
        new(0,  0, 0x08ca, 2),
        new(0, -7, 0x002a, 2),
        new(0,  1, 0x48ca, 2),
        new(0, -8, 0x002e, 2),
        new(0,  0, 0x08cc, 2),
        new(0, -7, 0x002e, 2),
        new(0,  1, 0x08ce, 2),
        new(0, -8, 0x402e, 2),
        new(0,  0, 0x48cc, 2),
        new(0, -7, 0x402e, 2),
        new(0,  1, 0x48ce, 2),
    };
    private static void RunningMan_Draw(int k)  // 85ea4d
    {
        PrepOamCoordsRet info = new();
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kRunningMan_Dmd, 2, ref info, (sprite_D[k] * 4 + sprite_graphics[k] * 2) & 0xf);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    private static void Sprite_BottleVendor(int k)  // 85ea79
    {
        int j;

        sprite_A[k] = BottleVendor_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        BottleMerchant_DetectFish(k);
        Sprite.Sprite_BehaveAsBarrier(k);
        if (Sprite.Sprite_CheckIfLinkIsBusy())
            return;
        if (Misc.GetRandomNumber() == 0) {
            sprite_delay_main[k] = 20;
            sprite_graphics[k] = 1;
        } else if (sprite_delay_main[k] == 0) {
            sprite_graphics[k] = 0;
        }
        switch (sprite_ai_state[k]) {
        case 0:  // base
            if (sprite_A[k] == 0 && sprite_E[k] != 0)
                sprite_ai_state[k] = 3;
            else if ((sram_progress_indicator_3 & 2) != 0)
                Sprite.Sprite_ShowSolicitedMessage(k, 0xd4);
            else if ((Sprite.Sprite_ShowSolicitedMessage(k, 0xd1) & 0x100) != 0)
                sprite_ai_state[k] = 1;
            break;
        case 1:  // selling
            if (choice_in_multiselect_box == 0 && link_rupees_goal >= 100) {
                Sprite.Sprite_ShowMessageUnconditional(0xd2);
                sprite_ai_state[k] = 2;
            } else {
                Sprite.Sprite_ShowMessageUnconditional(0xd3);
                sprite_ai_state[k] = 0;
            }
            break;
        case 2:  // giving
            item_receipt_method = 0;
            Player.Link_ReceiveItem(0x16, 0);
            if (GameHost.Story.GameWritesEvent(GameHost.kEvBottleVendorSold))   // port: story event (mods)
                sram_progress_indicator_3 |= 2;
            link_rupees_goal -= 100;
            sprite_ai_state[k] = 0;
            break;
        case 3:  // buying
            if (!sign8(sprite_E[k]))
                Sprite.Sprite_ShowMessageUnconditional(0xd5);
            else
                Sprite.Sprite_ShowMessageUnconditional(0xd6);
            sprite_ai_state[k] = 4;
            break;
        case 4:  // reward
            j = sprite_E[k];
            if (!sign8((byte)j)) {
                sprite_state[j - 1] = 0;
                BottleMerchant_BuyBee(k);
            } else {
                sprite_state[j & 0x7f] = 0;   // port: 0x7f, a fish of an extra slot too (0xf in the C, the same for the game's 16)
                BottleMerchant_BuyFish(k);
            }
            sprite_E[k] = 0;
            sprite_ai_state[k] = 0;
            break;
        }
    }

    internal static readonly Sprite.DrawMultipleData[] kBottleVendor_Dmd = {
        new(0, -7, 0x00ac, 2),
        new(0,  0, 0x0088, 2),
        new(0, -6, 0x00ac, 2),
        new(0,  0, 0x00a2, 2),
    };
    private static byte BottleVendor_Draw(int k)  // 85eba7
    {
        PrepOamCoordsRet info = new();
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kBottleVendor_Dmd, 2, ref info, sprite_graphics[k] * 2);
        Sprite.SpriteDraw_Shadow(k, ref info);
        return (byte)((info.x | info.y) >> 8);
    }

    // C: sprite_main.c:7162
    private static void Sprite_TroughBoy(int k)  // 85ff66
    {
        TroughBoy_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        Sprite.Sprite_BehaveAsBarrier(k);
        Sprite.Sprite_TrackBodyToHead(k);
        sprite_head_dir[k] = (byte)(Sprite.Sprite_DirectionToFaceLink(k) ^ 3);

        if (savegame_map_icons_indicator < 3) {
            if ((Sprite.Sprite_ShowSolicitedMessage(k, 0x147) & 0x100) != 0 && GameHost.Story.GameWritesEvent(GameHost.kEvTroughBoySpoke))   // port: story event (mods)
                savegame_map_icons_indicator = 2;
        } else {
            Sprite.Sprite_ShowSolicitedMessage(k, 0x148);
        }
    }

    internal static readonly Sprite.DrawMultipleData[] kTroughBoy_Dmd = {
        new(0, -8, 0x0882, 2),
        new(0,  0, 0x0aaa, 2),
        new(0, -8, 0x0882, 2),
        new(0,  0, 0x0aaa, 2),
        new(0, -8, 0x4880, 2),
        new(0,  0, 0x0aaa, 2),
        new(0, -8, 0x0880, 2),
        new(0,  0, 0x0aaa, 2),
    };
    private static void TroughBoy_Draw(int k)  // 85ffdf
    {
        PrepOamCoordsRet info = new();
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kTroughBoy_Dmd, 2, ref info, sprite_D[k] * 2);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // C: sprite_main.c:7194
    private static void BottleMerchant_DetectFish(int k)  // 868000
    {
        for (int i = ExtSpriteSlots.Last; i >= 0; i--) {   // port: the game's sprites of the extra slots too (15 with none), not a mod's own
            if (sprite_state[i] != 0 && sprite_type[i] == 0xd2 && !ExtSpriteSlots.IsMods(i)) {
                Sprite.SpriteHitBox hb = new();
                hb.r0_xlo = sprite_x_lo[k];
                hb.r8_xhi = sprite_x_hi[k];
                hb.r2 = 16;
                hb.r1_ylo = sprite_y_lo[k];
                hb.r9_yhi = sprite_y_hi[k];
                hb.r3 = 16;
                Sprite.Sprite_SetupHitBox(i, ref hb);
                if (Sprite.CheckIfHitBoxesOverlap(ref hb))
                    sprite_E[k] = (byte)(0x80 | i);
                return;
            }
        }
    }

    // C: sprite_main.c:7212
    private static readonly byte[] kBottleVendor_FishRewardType = { 0xdb, 0xe0, 0xde, 0xe2, 0xd9 };
    private static readonly sbyte[] kBottleVendor_FishRewardXv = { -6, -3, 0, 4, 7 };
    private static readonly sbyte[] kBottleVendor_FishRewardYv = { 11, 14, 16, 14, 11 };
    private static void BottleMerchant_BuyFish(int k)  // 868054
    {
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x13);
        tmp_counter = 4;
        do {
            int j = Sprite.Sprite_SpawnDynamically(k, GameHost.Items.HiddenPrize(kBottleVendor_FishRewardType[tmp_counter]), out Sprite.SpriteSpawnInfo info);
            if (j < 0)
                return;
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_x_lo[j] = (byte)(info.r0_x + 4);
            sprite_stunned[j] = 0xff;
            sprite_x_vel[j] = (byte)kBottleVendor_FishRewardXv[tmp_counter];
            sprite_y_vel[j] = (byte)kBottleVendor_FishRewardYv[tmp_counter];
            sprite_z_vel[j] = 32;
            sprite_delay_aux4[j] = 32;
        } while (!sign8(--tmp_counter));
    }
    // =========================================================================
    // Zelda (line 6250)
    // =========================================================================

    private static void Sprite_76_Zelda(int k)
    {
        CrystalMaiden_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        if (Sprite.Sprite_TrackBodyToHead(k)) Sprite.Sprite_MoveXY(k);
        switch (sprite_subtype2[k])
        {
            case 0: Zelda_InCell(k); break;
            case 1: Zelda_EnteringSanctuary(k); break;
            case 2: Zelda_AtSanctuary(k); break;
        }
    }

    // --- Zelda_InCell (85ecbf) ---
    // kZelda_Xvel and kZelda_Yvel are defined in SpriteMain_Part1.cs

    private static void Zelda_InCell(int k)
    {
        sprite_head_dir[k] = (byte)(Sprite.Sprite_DirectionToFaceLink(k, out _) ^ 3);
        switch (sprite_ai_state[k])
        {
            case 0: // AwaitingRescue
                if (!Sprite.Sprite_CheckDamageToLink_same_layer(k))
                    return;
                sprite_ai_state[k]++;
                flag_is_link_immobilized++;
                {
                    int j = sprite_head_dir[k];
                    sprite_x_vel[k] = (byte)kZelda_Xvel[j];
                    sprite_y_vel[k] = (byte)kZelda_Yvel[j];
                }
                sprite_delay_main[k] = 16;
                break;
            case 1: // ApproachingPlayer
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k]++;
                    Sprite.Sprite_ShowMessageUnconditional(0x1c);
                    sprite_x_vel[k] = 0;
                    sprite_y_vel[k] = 0;
                    if (GameHost.World.SongAt(SongMoment.ZeldaRescue, 25) is not 0 and var song)   // port: mods
                        music_control = (byte)song;
                }
                sprite_graphics[k] = (byte)(frame_counter >> 3 & 1);
                break;
            case 2: // TheWizardIsBadMkay
                sprite_ai_state[k]++;
                ParallelWorlds.ZeldaTellsTheHour();
                Sprite.Sprite_ShowMessageUnconditional(0x25);
                break;
            case 3: // WaitUntilPlayerPaysAttention
                if (choice_in_multiselect_box != 0)
                    sprite_ai_state[k] = 2;
                else
                {
                    sprite_ai_state[k]++;
                    Sprite.Sprite_ShowMessageUnconditional(0x24);
                }
                break;
            case 4: // TransitionToTagalong
                flag_is_link_immobilized = 0;
                if (GameHost.Story.GameWritesEvent(GameHost.kEvZeldaFreed))   // port: story event (mods)
                    which_starting_point = 2;
                Dungeon.SavePalaceDeaths();
                follower_indicator = 1;
                Dungeon.Dungeon_FlagRoomData_Quadrants();
                Tagalong.Sprite_BecomeFollower(k);
                sprite_state[k] = 0;
                music_control = 16;
                break;
        }
    }

    // --- Zelda_EnteringSanctuary (85ed69) ---
    private static readonly byte[] kZelda_Delay0 = { 38, 26, 44, 1 };
    private static readonly byte[] kZelda_Dir0 = { 1, 3, 1, 2 };

    private static void Zelda_EnteringSanctuary(int k)
    {
        switch (sprite_ai_state[k])
        {
            case 0: // walk to priest
                if (sprite_delay_main[k] == 0)
                {
                    int j = sprite_A[k];
                    if (j >= 4)
                    {
                        sprite_ai_state[k]++;
                        sprite_head_dir[k] = sprite_D[k] = 0;
                        sprite_x_vel[k] = 0;
                        sprite_y_vel[k] = 0;
                        return;
                    }
                    sprite_delay_main[k] = kZelda_Delay0[j];
                    sprite_D[k] = sprite_head_dir[k] = (byte)(j = kZelda_Dir0[j]);
                    sprite_A[k]++;
                    sprite_x_vel[k] = (byte)kZelda_Xvel[j];
                    sprite_y_vel[k] = (byte)kZelda_Yvel[j];
                }
                sprite_graphics[k] = (byte)(frame_counter >> 3 & 1);
                break;
            case 1: // respond to priest
                Sprite.Sprite_ShowMessageUnconditional(0x1d);
                sprite_ai_state[k]++;
                byte_7FFE01 = 2;
                {
                    bool writes = GameHost.Story.GameWritesEvent(GameHost.kEvZeldaAtSanctuary);   // port: story event (mods)
                    if (writes)
                        which_starting_point = 1;
                    Dungeon.SavePalaceDeaths();
                    if (writes)
                        sram_progress_indicator = 2;
                }
                Overworld.Sprite_LoadGraphicsProperties_light_world_only();
                break;
            case 2: // be careful
                sprite_head_dir[k] = (byte)(Sprite.Sprite_DirectionToFaceLink(k, out _) ^ 3);
                {
                    int j = Sprite.Sprite_ShowSolicitedMessage(k, 0x1e);
                    if ((j & 0x100) != 0)
                        sprite_D[k] = sprite_head_dir[k] = (byte)j;
                }
                break;
        }
    }
    private static void Zelda_AtSanctuary(int k)
    {
        sprite_head_dir[k] = (byte)(Sprite.Sprite_DirectionToFaceLink(k, out _) ^ 3);
        int m = (link_which_pendants & 7) == 7 ? 0x27 :
                savegame_map_icons_indicator >= 3 ? 0x26 : 0x1e;
        int j = Sprite.Sprite_ShowSolicitedMessage(k, (ushort)m);
        if ((j & 0x100) != 0)
        {
            sprite_D[k] = sprite_head_dir[k] = (byte)j;
            link_hearts_filler = 0xa0;
        }
    }

    // Sprite_SpawnDustCloud is defined in SpriteMain_Part3.cs

    // =========================================================================
    // PotionShop (lines 6722-6933)
    // =========================================================================

    private static void Sprite_E9_PotionShop(int k)
    {
        switch (sprite_subtype2[k])
        {
            case 0: Sprite_MagicShopAssistant_Main(k); return;
            case 1: Sprite_BagOfPowder(k); return;
            case 2: Sprite_GreenCauldron(k); return;
            case 3: Sprite_BlueCauldron(k); return;
            case 4: Sprite_RedCauldron(k); return;
        }
    }

    private static void Sprite_BagOfPowder(int k)  // 85f644
    {
        MagicPowderItem_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        Sprite.Sprite_BehaveAsBarrier(k);
        if (!Sprite.Sprite_CheckDamageToLink_same_layer(k) || !Sprite.Sprite_PressedA(k))
            return;
        Player.Link_CancelDash();
        item_receipt_method = 0;
        Player.Link_ReceiveItem(0xd, 0);
        sprite_state[k] = 0;
    }

    private static readonly Sprite.DrawMultipleData[] kMagicPowder_Dmd = {
        new(0, 0, 0x04e6, 2),
        new(0, 0, 0x04e6, 2),
    };
    private static void MagicPowderItem_Draw(int k)  // 85f67b
    {
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kMagicPowder_Dmd, 0, 2);
        if (GameHost.ItemFlow.DrawsItemLook(k))   // port: a mod's item shown instead
            g_ram[oam_cur_ptr + 1] = g_ram[oam_cur_ptr + 5] = 0xf0;
    }

    private static void Sprite_GreenCauldron(int k)  // 85f68e
    {
        GreenPotionItem_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        Sprite.Sprite_BehaveAsBarrier(k);
        if (sprite_delay_main[k] != 0)
            return;
        if (!PotionCauldron_CheckBottles()) {
            if ((Sprite.Sprite_ShowMessageOnContact(k, 0x4f) & 0x100) != 0)
                PotionCauldron_GoBeep(k);
            return;
        }
        if (!Sprite.Sprite_CheckDamageToLink_same_layer(k) || !Sprite.Sprite_PressedA(k))
            return;
        if (link_rupees_goal < 60) {
            Sprite.Sprite_ShowMessageUnconditional(0x17c);
            PotionCauldron_GoBeep(k);
            return;
        }
        if (Sprite_Find_EmptyBottle() < 0) {
            Sprite.Sprite_ShowMessageUnconditional(0x50);
            PotionCauldron_GoBeep(k);
            return;
        }
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x1d);
        sprite_delay_main[k] = 64;
        link_rupees_goal -= 60;
        item_receipt_method = 0;
        Player.Link_ReceiveItem(0x2f, 0);
    }

    private static readonly Sprite.DrawMultipleData[] kGreenPotionItem_Dmd = {
        new( 0,  0, 0x08c0, 2),
        new( 8, 18, 0x0a30, 0),
        new(-1, 18, 0x0a22, 0),
    };
    private static void GreenPotionItem_Draw(int k)  // 85f718
    {
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, Priced(kGreenPotionItem_Dmd), 0, 3);
    }

    private static void Sprite_BlueCauldron(int k)  // 85f72b
    {
        BluePotionItem_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        Sprite.Sprite_BehaveAsBarrier(k);
        if (sprite_delay_main[k] != 0)
            return;
        if (!PotionCauldron_CheckBottles()) {
            if ((Sprite.Sprite_ShowMessageOnContact(k, 0x4f) & 0x100) != 0)
                PotionCauldron_GoBeep(k);
            return;
        }
        if (!Sprite.Sprite_CheckDamageToLink_same_layer(k) || !Sprite.Sprite_PressedA(k))
            return;
        if (link_rupees_goal < 160) {
            Sprite.Sprite_ShowMessageUnconditional(0x17c);
            PotionCauldron_GoBeep(k);
            return;
        }
        if (Sprite_Find_EmptyBottle() < 0) {
            Sprite.Sprite_ShowMessageUnconditional(0x50);
            PotionCauldron_GoBeep(k);
            return;
        }
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x1d);
        sprite_delay_main[k] = 64;
        link_rupees_goal -= 160;
        item_receipt_method = 0;
        Player.Link_ReceiveItem(0x30, 0);
    }

    private static readonly Sprite.DrawMultipleData[] kBluePotionItem_Dmd = {
        new( 0,  0, 0x04c0, 2),
        new(13, 18, 0x0a30, 0),
        new( 5, 18, 0x0a22, 0),
        new(-3, 18, 0x0a31, 0),
    };
    private static void BluePotionItem_Draw(int k)  // 85f7bd
    {
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, Priced(kBluePotionItem_Dmd), 0, 4);
    }

    private static void Sprite_RedCauldron(int k)  // 85f7d0
    {
        RedPotionItem_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        Sprite.Sprite_BehaveAsBarrier(k);
        if (sprite_delay_main[k] != 0)
            return;
        if (!PotionCauldron_CheckBottles()) {
            if ((Sprite.Sprite_ShowMessageOnContact(k, 0x4f) & 0x100) != 0)
                PotionCauldron_GoBeep(k);
            return;
        }
        if (!Sprite.Sprite_CheckDamageToLink_same_layer(k) || !Sprite.Sprite_PressedA(k))
            return;
        if (link_rupees_goal < 120) {
            Sprite.Sprite_ShowMessageUnconditional(0x17c);
            PotionCauldron_GoBeep(k);
            return;
        }
        if (Sprite_Find_EmptyBottle() < 0) {
            Sprite.Sprite_ShowMessageUnconditional(0x50);
            PotionCauldron_GoBeep(k);
            return;
        }
        Misc.SpriteSfx_QueueSfx3WithPan(k, 0x1d);
        sprite_delay_main[k] = 64;
        link_rupees_goal -= 120;
        item_receipt_method = 0;
        Player.Link_ReceiveItem(0x2e, 0);
    }

    private static void PotionCauldron_GoBeep(int k)  // 85f846
    {
        Misc.SpriteSfx_QueueSfx2WithPan(k, 0x3c);
    }

    private static readonly Sprite.DrawMultipleData[] kRedPotionItem_Dmd = {
        new( 0,  0, 0x02c0, 2),
        new(13, 18, 0x0a30, 0),
        new( 5, 18, 0x0a02, 0),
        new(-3, 18, 0x0a31, 0),
    };
    private static void RedPotionItem_Draw(int k)  // 85f86d
    {
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, Priced(kRedPotionItem_Dmd), 0, 4);
    }

    private static bool PotionCauldron_CheckBottles()  // 85f880
    {
        return (Get_link_bottle_info(0) | Get_link_bottle_info(1) | Get_link_bottle_info(2) | Get_link_bottle_info(3)) >= 2;
    }

    private static void Sprite_MagicShopAssistant_Main(int k)  // 85f893
    {
        Shopkeeper_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        Sprite.Sprite_BehaveAsBarrier(k);
        if (Sprite.Sprite_CheckIfLinkIsBusy())
            return;
        if (sprite_ai_state[k] != 0) {
            link_hearts_filler = 160;
            sprite_ai_state[k] = 0;
        }
        sprite_graphics[k] = (byte)(frame_counter >> 5 & 1);
        int msg;
        if (Get_link_bottle_info(0) >= 2 || Get_link_bottle_info(1) >= 2 || Get_link_bottle_info(2) >= 2 || Get_link_bottle_info(3) >= 2 || flag_overworld_area_did_change == 0)
            msg = 0x4e;
        else
            msg = 0x4d;
        if ((Sprite.Sprite_ShowSolicitedMessage(k, (ushort)msg) & 0x100) != 0)
            sprite_ai_state[k] = 1;
    }

    // C: sprite_main.c:9312
    private static void Sprite_0B_Cucco(int k)  // 86a5c2
    {
        if (sprite_x_vel[k] != 0)
            sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & ~0x40 | (sign8(sprite_x_vel[k]) ? 0 : 0x40));

        Sprite.SpriteDraw_SingleLarge(k);
        if (sprite_head_dir[k] != 0) {
            sprite_type[k] = 0x3d;
            Sprite.SpritePrep_LoadProperties(k);
            sprite_subtype[k]++;
            sprite_delay_main[k] = 48;
            sound_effect_1 = 21;
            sprite_ignore_projectile[k] = 21;
            return;
        }
        if (sprite_state[k] == 10) {
            sprite_ai_state[k] = 3;
            if (submodule_index == 0) {
                Chicken_IncrSubtype2(k, 3);
                Cucco_DrawPANIC(k);
                if ((frame_counter & 0xf) == 0)
                    BawkBawk(k);
            }
        }
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if (sprite_C[k] != 0) {
            sprite_oam_flags[k] |= 0x10;
            Sprite.Sprite_MoveXY(k);
            sprite_z[k] = 12;
            sprite_ignore_projectile[k] = 12;
            if (((k ^ frame_counter) & 7) == 0)
                Sprite.Sprite_CheckDamageToLink(k);
            Chicken_IncrSubtype2(k, 4);
        } else {
            sprite_health[k] = 255;
            if (sprite_B[k] >= 35)
                Cucco_SummonAvenger(k);
            if (sprite_F[k] != 0) {
                sprite_F[k] = 0;
                if (sprite_B[k] < 35) {
                    sprite_B[k]++;
                    BawkBawk(k);
                }
                sprite_ai_state[k] = 2;
            }
            Sprite.Sprite_CheckDamageFromLink(k);
            switch (sprite_ai_state[k]) {
            case 0: Cucco_Calm(k); break;
            case 1: Chicken_Hopping(k); break;
            case 2: Cucco_Flee(k); break;
            case 3: Cucco_Carried(k); break;
            }
        }
    }

    // C: sprite_main.c:9367
    private static void Cucco_Calm(int k)  // 86a67f
    {
        if (sprite_delay_main[k] == 0) {
            int j = Misc.GetRandomNumber() & 0xf;
            sprite_x_vel[k] = (byte)kSpriteKeese_Tab2[j];
            sprite_y_vel[k] = (byte)kSpriteKeese_Tab3[j];
            sprite_delay_main[k] = (byte)((Misc.GetRandomNumber() & 0x1f) + 0x10);
            sprite_ai_state[k]++;
        }
        sprite_graphics[k] = 0;
        Sprite.Sprite_ReturnIfLifted(k);
    }

    // C: sprite_main.c:9379
    private static void Chicken_Hopping(int k)  // 86a6b1
    {
        if (((k ^ frame_counter) & 1) != 0 && Cucco_DoMovement_XY(k) != 0)
            sprite_ai_state[k] = 0;
        Sprite.Sprite_MoveZ(k);
        sprite_z_vel[k] -= 2;
        if (sign8(sprite_z[k])) {
            sprite_z[k] = 0;
            if (sprite_delay_main[k] == 0) {
                sprite_delay_main[k] = 32;
                sprite_ai_state[k] = 0;
                if (GameCode.Has(CodeDifference.CuccoLandingReturns))
                    return;
            }
            sprite_z_vel[k] = 10;
        }
        Chicken_IncrSubtype2(k, 4);
    }

    // C: sprite_main.c:9395
    private static void Cucco_Flee(int k)  // 86a6fc
    {
        Sprite.Sprite_ReturnIfLifted(k);
        Cucco_DoMovement_XY(k);
        sprite_z[k] = 0;
        if (((k ^ frame_counter) & 0x1f) == 0) {
            var pt = Sprite.Sprite_ProjectSpeedTowardsLink(k, 16);
            sprite_x_vel[k] = (byte)-pt.x;
            sprite_y_vel[k] = (byte)-pt.y;
        }
        Chicken_IncrSubtype2(k, 5);
        Cucco_DrawPANIC(k);
    }

    // C: sprite_main.c:9408
    private static void Cucco_DrawPANIC(int k)  // 86a727
    {
        PrepOamCoordsRet info = new();
        if (Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        Sprite.Sprite_DrawDistress_custom(info.x, info.y, frame_counter);
    }

    // C: sprite_main.c:9415
    private static void Cucco_Carried(int k)  // 86a78e
    {
        Sprite.Sprite_MoveZ(k);
        if (Cucco_DoMovement_XY(k) != 0) {
            sprite_x_vel[k] = (byte)-sprite_x_vel[k];
            sprite_y_vel[k] = (byte)-sprite_y_vel[k];
            Sprite.Sprite_MoveXY(k);
            Sprite.Sprite_HalveSpeed_XY(k);
            Sprite.Sprite_HalveSpeed_XY(k);
            BawkBawk(k);
        }
        sprite_z_vel[k]--;
        if (sign8(sprite_z[k])) {
            sprite_z[k] = 0;
            sprite_ai_state[k] = 2;
            var pt = Sprite.Sprite_ProjectSpeedTowardsLink(k, 16);
            sprite_x_vel[k] = (byte)-pt.x;
            sprite_y_vel[k] = (byte)-pt.y;
            Chicken_IncrSubtype2(k, 5);
            Cucco_DrawPANIC(k);
        } else {
            Chicken_IncrSubtype2(k, 4);
        }
    }

    // C: sprite_main.c:9439
    private static byte Cucco_DoMovement_XY(int k)  // 86a7bb
    {
        Sprite.Sprite_MoveXY(k);
        return Sprite.Sprite_CheckTileCollision(k);
    }

    // C: sprite_main.c:9444
    private static readonly byte[] kChicken_Avenger = { 0, 0xff };
    private static void Cucco_SummonAvenger(int k)  // 86a7d3
    {
        if ((((k ^ frame_counter) & 0xf) | player_is_indoors) != 0)
            return;
        int j = Sprite.Sprite_SpawnDynamicallyEx(k, 0xB, out Sprite.SpriteSpawnInfo info, 10);
        if (j < 0)
            return;
        Misc.SpriteSfx_QueueSfx3WithPan(j, 0x1e);
        sprite_C[j] = 1;
        byte t = Misc.GetRandomNumber();
        ushort x = BG2HOFS_copy2, y = BG2VOFS_copy2;
        if ((t & 2) != 0) {
            x += t; y += kChicken_Avenger[t & 1];
        } else {
            y += t; x += kChicken_Avenger[t & 1];
        }
        Sprite.Sprite_SetX(j, x);
        Sprite.Sprite_SetY(j, y);
        Sprite.Sprite_ApplySpeedTowardsLink(j, 32);
        BawkBawk(k);
    }

    // C: sprite_main.c:9466
    private static void BawkBawk(int k)  // 86a84c
    {
        Misc.SpriteSfx_QueueSfx2WithPan(k, 0x30);
    }

    // =========================================================================
    // DarkWorldHintNPC, FluteKid, Smithy, Arrow, CrystalSwitch, ThrownItem
    // (lines 9695-10400) - stubs
    // =========================================================================

    // C: sprite_main.c:9695
    private static void Sprite_28_DarkWorldHintNPC(int k)  // 86ad6f
    {
        StoryTeller_1_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        Sprite.Sprite_BehaveAsBarrier(k);
        if (sprite_delay_main[k] == 0)
            sprite_graphics[k] = (byte)(frame_counter >> 4 & 1);

        switch (sprite_subtype2[k]) {
        case 0:
            switch (sprite_ai_state[k]) {
            case 0: DarkWorldHintNPC_Idle(k); break;
            case 1:
                if (choice_in_multiselect_box == 0 && DarkWorldHintNPC_HandlePayment()) {
                    Sprite.Sprite_ShowMessageUnconditional(0xff);
                    sprite_ai_state[k] = 2;
                } else {
                    Sprite.Sprite_ShowMessageUnconditional(0x100);
                    sprite_ai_state[k] = 0;
                }
                break;
            case 2: DarkWorldHintNPC_RestoreHealth(k); break;
            }
            break;
        case 1:
            switch (sprite_ai_state[k]) {
            case 0: DarkWorldHintNPC_Idle(k); break;
            case 1:
                if (choice_in_multiselect_box == 0 && DarkWorldHintNPC_HandlePayment()) {
                    Sprite.Sprite_ShowMessageUnconditional(0x101);
                    sprite_ai_state[k] = 2;
                } else {
                    Sprite.Sprite_ShowMessageUnconditional(0x100);
                    sprite_ai_state[k] = 0;
                }
                break;
            case 2: DarkWorldHintNPC_RestoreHealth(k); break;
            }
            break;
        case 2:
            switch (sprite_ai_state[k]) {
            case 0: DarkWorldHintNPC_Idle(k); break;
            case 1:
                if (choice_in_multiselect_box == 0 && DarkWorldHintNPC_HandlePayment()) {
                    Sprite.Sprite_ShowMessageUnconditional(0x102);
                    sprite_ai_state[k] = 2;
                } else {
                    Sprite.Sprite_ShowMessageUnconditional(0x100);
                    sprite_ai_state[k] = 0;
                }
                break;
            case 2: DarkWorldHintNPC_RestoreHealth(k); break;
            }
            break;
        case 3:
            if (sprite_delay_main[k] == 0) {
                if ((frame_counter & 0x3f) == 0)
                    sprite_oam_flags[k] ^= 0x40;
                if (Misc.GetRandomNumber() == 0)
                    sprite_delay_main[k] = 32;
            }
            Sprite.Sprite_ShowSolicitedMessage(k, 0x149);
            break;
        case 4:
            sprite_graphics[k] = (byte)(frame_counter >> 1 & 1);
            Sprite.Sprite_MoveZ(k);
            if (sign8(sprite_z[k]))
                sprite_z[k] = 0;
            sprite_z_vel[k] += (byte)((sprite_z[k] >= 4) ? -1 : 1);
            switch (sprite_ai_state[k]) {
            case 0: DarkWorldHintNPC_Idle(k); break;
            case 1:
                if (choice_in_multiselect_box == 0 && DarkWorldHintNPC_HandlePayment()) {
                    Sprite.Sprite_ShowMessageUnconditional(ParallelWorlds.On ? ParallelWorlds.FortuneMessage : (ushort)0x103);
                    sprite_ai_state[k] = 2;
                } else {
                    Sprite.Sprite_ShowMessageUnconditional(0x100);
                    sprite_ai_state[k] = 0;
                }
                break;
            case 2: DarkWorldHintNPC_RestoreHealth(k); break;
            }
            break;
        }
    }

    // C: sprite_main.c:9816
    private static void Sprite_2E_FluteKid(int k)  // 86af3b
    {
        switch (sprite_head_dir[k]) {
        case 0:
            switch (sprite_subtype2[k]) {
            case 0: FluteKid_Human(k); break;
            case 1: Sprite_FluteKid_Stumpy(k); break;
            }
            break;
        case 1: Sprite_FluteKid_Quaver(k); break;
        }
    }

    // C: sprite_main.c:9981
    private static void Sprite_1A_Smithy(int k)  // 86b1ee
    {
        switch (sprite_subtype2[k]) {
        case 0: Smithy_Main(k); break;
        case 1: Smithy_Spark(k); break;
        case 2: Smithy_Frog(k); break;
        case 3: Smithy_Homecoming(k); break;
        }
    }

    public static void Sprite_1F_SickKid(int k)
    {
        BugNetKid_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        switch (sprite_ai_state[k])
        {
            case 0: // resting
                if (Sprite.Sprite_CheckIfLinkIsBusy() || !Sprite.Sprite_CheckDamageToLink_same_layer(k)) return;
                if ((Ram.Get_link_bottle_info(0) | Ram.Get_link_bottle_info(1) | Ram.Get_link_bottle_info(2) | Ram.Get_link_bottle_info(3)) < 2)
                    Sprite.Sprite_ShowSolicitedMessage(k, 0x104);
                else
                {
                    flag_is_link_immobilized++;
                    sprite_ai_state[k] = 1;
                }
                break;
            case 1: // perk
                if (sprite_delay_main[k] != 0) return;
                {
                    int j = sprite_A[k];
                    if (kBugNetKid_Gfx[j] >= 0)
                    {
                        sprite_graphics[k] = (byte)kBugNetKid_Gfx[j];
                        sprite_delay_main[k] = kBugNetKid_Delay[j];
                        sprite_A[k] = (byte)(j + 1);
                    }
                    else
                    {
                        Sprite.Sprite_ShowMessageUnconditional(0x105);
                        sprite_ai_state[k] = 2;
                    }
                }
                break;
            case 2: // grant
                item_receipt_method = 0;
                Player.Link_ReceiveItem(0x21, 0);
                flag_is_link_immobilized = 0;
                sprite_ai_state[k] = 3;
                break;
            case 3: // back to rest
                sprite_graphics[k] = 1;
                Sprite.Sprite_ShowSolicitedMessage(k, 0x106);
                break;
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_21_WaterSwitch (line 10447)
    // -----------------------------------------------------------------------
    private static readonly byte[] kPushSwitch_Delay = { 40, 6, 3, 3, 3, 5, 1, 1, 3, 12 };
    private static readonly byte[] kPushSwitch_Dir = { 0, 1, 2, 3, 4, 5, 5, 6, 7, 6 };

    // -----------------------------------------------------------------------
    // Sprite_39_Locksmith (line 10598)
    // -----------------------------------------------------------------------
    public static void Sprite_39_Locksmith(int k)
    {
        MiddleAgedMan_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        switch (sprite_ai_state[k])
        {
            case 0: // chilling
                Sprite.Sprite_ShowSolicitedMessage(k, 0x107);
                {
                    byte bak = sprite_x_lo[k];
                    sprite_x_lo[k] -= 16;
                    Sprite.Sprite_Get16BitCoords(k);
                    sprite_x_vel[k] = 1;
                    sprite_y_vel[k] = 1;
                    if (Sprite.Sprite_CheckTileCollision(k) == 0)
                    {
                        sprite_ai_state[k]++;
                        if (follower_indicator != 0)
                            sprite_ai_state[k] = 5;
                    }
                    sprite_x_lo[k] = bak;
                }
                break;
            case 1: // transition to tagalong
                follower_indicator = 9;
                tagalong_var5 = 0;
                LoadGfx.LoadFollowerGraphics();
                Tagalong.Follower_Initialize();
                word_7E02CD = 0x40;
                sprite_state[k] = 0;
                break;
            case 2: // offer chest
                if (Sprite.Sprite_CheckIfLinkIsBusy()) return;
                {
                    int j;
                    if (follower_dropped != 0)
                        j = Sprite.Sprite_ShowSolicitedMessage(k, 0x109);
                    else
                        j = Sprite.Sprite_ShowMessageOnContact(k, 0x109);
                    if ((j & 0x100) != 0)
                        sprite_ai_state[k] = 3;
                }
                break;
            case 3: // react to secret keeping
                if (choice_in_multiselect_box == 0)
                {
                    if (follower_dropped != 0)
                    {
                        Sprite.Sprite_ShowMessageUnconditional(0x10c);
                        sprite_ai_state[k] = 2;
                    }
                    else
                    {
                        item_receipt_method = 0;
                        Player.Link_ReceiveItem(0x16, 0);
                        if (GameHost.Story.GameWritesEvent(GameHost.kEvLocksmithRewarded))   // port: story event (mods)
                            sram_progress_indicator_3 |= 0x10;
                        sprite_ai_state[k] = 4;
                        follower_indicator = 0;
                    }
                }
                else
                {
                    Sprite.Sprite_ShowMessageUnconditional(0x10a);
                    sprite_ai_state[k] = 2;
                }
                break;
            case 4: // promise reminder
                Sprite.Sprite_ShowSolicitedMessage(k, 0x10b);
                break;
            case 5: // silence other tagalong
                Sprite.Sprite_ShowSolicitedMessage(k, 0x107);
                break;
        }
    }

    // -----------------------------------------------------------------------
    // MiddleAgedMan_Draw (line 10667)
    // -----------------------------------------------------------------------
    private static readonly Sprite.DrawMultipleData[] kMiddleAgedMan_Dmd = {
        new(0, -8, 0x00ea, 2),
        new(0,  0, 0x00ec, 2),
    };

    public static void MiddleAgedMan_Draw(int k)
    {
        PrepOamCoordsRet info = default;
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kMiddleAgedMan_Dmd, 2, ref info, 0);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // -----------------------------------------------------------------------
    // Sprite_2B_Hobo (line 10677)
    // -----------------------------------------------------------------------
    public static void Sprite_2B_Hobo(int k)
    {
        switch (sprite_subtype2[k])
        {
            case 0: Sprite_Hobo_Bum(k); break;
            case 1: Sprite_Hobo_Bubble(k); break;
            case 2: Sprite_Hobo_Fire(k); break;
            case 3: Sprite_Hobo_Smoke(k); break;
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_Hobo_Bum (line 10694)
    // -----------------------------------------------------------------------
    private static readonly sbyte[] kHobo_Gfx = { 0, 1, 0, 1, 0, 1, 2 };
    private static readonly sbyte[] kHobo_Delay = { 6, 2, 6, 6, 2, 100, 30 };

    public static void Sprite_Hobo_Bum(int k)
    {
        Hobo_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        sprite_flags4[k] = 3;
        if (Sprite.Sprite_CheckDamageToLink_same_layer(k))
        {
            Sprite.Sprite_NullifyHookshotDrag();
            link_speed_setting = 0;
            Player.Link_CancelDash();
        }
        switch (sprite_ai_state[k])
        {
            case 0: // sleeping
                sprite_flags4[k] = 7;
                if (Sprite.Sprite_CheckDamageToLink_same_layer(k) && Sprite.Sprite_PressedA(k))
                {
                    sprite_ai_state[k] = 1;
                    int j = sprite_E[k];
                    sprite_delay_main[j] = 4;
                    flag_is_link_immobilized = 1;
                }
                if (sprite_delay_aux2[k] == 0)
                {
                    sprite_delay_aux2[k] = 160;
                    sprite_E[k] = (byte)Hobo_SpawnBubble(k);
                }
                break;
            case 1: // wake up
                if (sprite_delay_main[k] == 0)
                {
                    int j = sprite_A[k];
                    if (j != 7)
                    {
                        sprite_graphics[k] = (byte)kHobo_Gfx[j];
                        sprite_delay_main[k] = (byte)kHobo_Delay[j];
                        sprite_A[k]++;
                    }
                    else
                    {
                        Sprite.Sprite_ShowMessageUnconditional(0xd7);
                        sprite_ai_state[k] = 2;
                    }
                }
                break;
            case 2: // grant bottle
                sprite_ai_state[k] = 3;
                sprite_graphics[k] = 1;
                Ram.Set_save_ow_event_info((byte)overworld_screen_index, (byte)(Ram.Get_save_ow_event_info((byte)overworld_screen_index) | 0x20));
                item_receipt_method = 0;
                Player.Link_ReceiveItem(0x16, 0);
                if (GameHost.Story.GameWritesEvent(GameHost.kEvHoboGaveBottle))   // port: story event (mods)
                    sram_progress_indicator_3 |= 1;
                break;
            case 3: // back to sleep
                flag_is_link_immobilized = 0;
                sprite_graphics[k] = 0;
                if (sprite_delay_main[k] == 0)
                {
                    sprite_delay_main[k] = 160;
                    Hobo_SpawnBubble(k);
                }
                break;
        }
    }

    private static readonly Sprite.DrawMultipleData[] kHobo_Dmd = {
        new(-5,   3, 0x00a6, 2), new( 3,   3, 0x00a7, 2),
        new(-5,   3, 0x00a6, 2), new( 3,   3, 0x00a7, 2),
        new(-5,   3, 0x00ab, 0), new( 3,   3, 0x00a7, 2),
        new(-5,   3, 0x00a6, 2), new( 3,   3, 0x00a7, 2),
        new( 5, -11, 0x008a, 2), new(-5,   3, 0x00ab, 0),
        new( 3,   3, 0x0088, 2), new(-5,   3, 0x00a6, 2),
    };

    public static void Hobo_Draw(int k)
    {
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kHobo_Dmd, sprite_graphics[k] * 4, 4);
    }

    public static void Sprite_Hobo_Bubble(int k)
    {
        Sprite.Oam_AllocateFromRegionC(4);
        Sprite.SpriteDraw_SingleSmall(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        sprite_graphics[k] = (byte)((frame_counter >> 4 & 1) + 2);
        if (sprite_delay_aux1[k] == 0)
        {
            sprite_graphics[k]++;
            Sprite.Sprite_MoveZ(k);
            if (sprite_delay_main[k] == 0)
                sprite_state[k] = 0;
        }
        if (sprite_delay_main[k] < 4)
            sprite_graphics[k] = 3;
    }

    public static int Hobo_SpawnBubble(int k)
    {
        int j = Sprite.Sprite_SpawnDynamically(k, 0x2b, out SpriteSpawnInfo info);
        if (j >= 0)
        {
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_subtype2[j] = 1;
            sprite_z_vel[j] = 2;
            sprite_delay_main[j] = 96;
            sprite_delay_aux1[j] = 96 >> 1;
            sprite_ignore_projectile[j] = 96 >> 1;
            sprite_flags2[j] = 0;
        }
        return j;
    }

    public static void Sprite_Hobo_Fire(int k)
    {
        Sprite.SpriteDraw_SingleSmall(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        sprite_graphics[k] = (byte)(frame_counter >> 3 & 1);
        sprite_oam_flags[k] &= unchecked((byte)~0x40);
        if (sprite_delay_main[k] == 0)
        {
            Hobo_SpawnSmoke(k);
            sprite_delay_main[k] = 47;
        }
    }

    private static readonly byte[] kHoboSmoke_OamFlags = { 0, 64, 128, 192 };

    public static void Sprite_Hobo_Smoke(int k)
    {
        sprite_graphics[k] = 6;
        Sprite.SpriteDraw_SingleSmall(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_MoveXY(k);
        Sprite.Sprite_MoveZ(k);
        sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & 0x3f | kHoboSmoke_OamFlags[frame_counter >> 4 & 3]);
        if (sprite_delay_main[k] == 0)
            sprite_state[k] = 0;
    }

    public static void Hobo_SpawnSmoke(int k)
    {
        int j = Sprite.Sprite_SpawnDynamically(k, 0x2b, out SpriteSpawnInfo info);
        if (j >= 0)
        {
            Sprite.Sprite_SetSpawnedCoordinates(j, ref info);
            Sprite.Sprite_SetY(j, info.r2_y - 4);
            sprite_subtype2[j] = 3;
            sprite_z_vel[j] = 7;
            sprite_delay_main[j] = 96;
            sprite_ignore_projectile[j] = 96;
            sprite_flags2[j] = 0;
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_73_UncleAndPriest (line 10845)
    // -----------------------------------------------------------------------
    public static void Sprite_73_UncleAndPriest(int k)
    {
        switch (sprite_E[k])
        {
            case 0: Sprite_Uncle(k); break;
            case 1: Sprite_Priest(k); break;
            case 2: Sprite_SanctuaryMantle(k); break;
        }
    }

    // Uncle/Priest/SanctuaryMantle/Priest_SpawnMantle are in SpriteMain_Part2.cs

    // -----------------------------------------------------------------------
    // Sprite_TutorialGuardOrBarrier (line 10926)
    // Uses kSoldier_DirectionLockSettings and kSprite_TutorialEntities_Tab from Part1
    // -----------------------------------------------------------------------
    public static void Sprite_TutorialGuardOrBarrier(int k)
    {
        if (sprite_type[k] == 0x40)
        {
            Sprite_EvilBarrier(k);
            return;
        }
        int jbak = sprite_D[k];
        if (sprite_delay_aux1[k] != 0)
            sprite_D[k] = kSoldier_DirectionLockSettings[jbak];

        sprite_graphics[k] = kSprite_TutorialEntities_Tab[sprite_D[k]];
        TutorialSoldier_Draw(k);
        sprite_D[k] = (byte)jbak;

        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_CheckDamageFromLink(k);

        if ((byte)overworld_area_index == 0x1b && (sprite_y_lo[k] == 0x50 || sprite_y_lo[k] == 0x90))
        {
            Sprite.Sprite_TutorialGuard_ShowMessageOnContact(k, (ushort)(sprite_y_lo[k] == 0x50 ? 0xB2 : 0xB3));
        }
        else
        {
            if (Sprite.Sprite_TutorialGuard_ShowMessageOnContact(k, (ushort)(byte_7E0B69 + 0xf)))
                byte_7E0B69 = (byte)(byte_7E0B69 != 6 ? byte_7E0B69 + 1 : 0);
        }
        Sprite.Sprite_CheckDamageToAndFromLink(k);
        if (((k ^ frame_counter) & 0x1f) == 0)
        {
            byte jbak2 = sprite_D[k];
            sprite_D[k] = Sprite.Sprite_DirectionToFaceLink(k, out _);
            if (sprite_D[k] != jbak2 && ((sprite_D[k] ^ jbak2) & 2) == 0)
                sprite_delay_aux1[k] = 12;
        }
    }

    public static void TutorialSoldier_Draw(int k)  // 85d64b
    {
        PrepOamCoordsRet info = default;
        if (Sprite.Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int d = sprite_graphics[k] * 5;
        for (int i = 4; i >= 0; i--, oam += 4)
        {
            int j = d + i;
            byte flags = (byte)(kTutorialSoldier_Flags[j] | info.flags);
            if (kTutorialSoldier_Char[j] < 0x40)
                flags = (byte)((flags & 0xf1) | 8);
            Oam.SetOamHelper0(oam, (ushort)(info.x + kTutorialSoldier_X[j]), (ushort)(info.y + kTutorialSoldier_Y[j]), kTutorialSoldier_Char[j], flags, kTutorialSoldier_Big[j]);
        }
        Sprite.SpriteDraw_Shadow_custom(k, ref info, 12);
    }

    public static void Sprite_3A_MagicBat(int k)
    {
        if (sprite_head_dir[k] != 0)
        {
            Sprite_MadBatterBolt(k);
            return;
        }
        if (sprite_ai_state[k] != 0)
            Sprite.SpriteDraw_SingleLarge(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_MoveXY(k);
        Sprite.Sprite_MoveZ(k);
        switch (sprite_ai_state[k])
        {
            case 0: // wait for summon
                if (link_magic_consumption >= 2) return;
                if (!Sprite.Sprite_CheckDamageToLink_same_layer(k)) return;
                for (int i = 4; i >= 0; i--)
                {
                    if (ancilla_type[i] == 0x1a)
                    {
                        Sprite_SpawnSuperficialBombBlast(k);
                        Misc.SpriteSfx_QueueSfx1WithPan(k, 0xd);
                        sprite_ai_state[k]++;
                        sprite_A[k] = 20;
                        flag_is_link_immobilized = 1;
                        sprite_oam_flags[k] |= 32;
                        return;
                    }
                }
                break;
            case 1: // RisingUp
                if (sprite_delay_main[k] == 0)
                {
                    sprite_delay_main[k] = --sprite_A[k];
                    if (sprite_delay_main[k] != 1)
                    {
                        sprite_z_vel[k] = (byte)(sprite_delay_main[k] >> 2);
                        sprite_x_vel[k] = (byte)(sprite_x_vel[k] + kMadBatter_RisingUp_XAccel[sprite_A[k] & 1]);
                        sprite_graphics[k] ^= 1;
                    }
                    else
                    {
                        Sprite.Sprite_ShowMessageUnconditional(0x110);
                        sprite_ai_state[k]++;
                        sprite_graphics[k] = 0;
                        sprite_z_vel[k] = 0;
                        sprite_x_vel[k] = 0;
                        sprite_delay_main[k] = 255;
                    }
                }
                break;
            case 2: // PseudoAttackPlayer
                if (sprite_delay_main[k] == 0)
                {
                    sprite_ai_state[k]++;
                    sprite_delay_aux1[k] = 64;
                }
                sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & ~0xE | kMadBatter_PseudoAttack_OamFlags[sprite_delay_main[k] >> 1 & 7]);
                if (sprite_delay_main[k] == 240)
                    Sprite_MagicBat_SpawnLightning(k);
                break;
            case 3: // DoublePlayerMagicPower
                if (sprite_delay_aux1[k] == 0)
                {
                    Sprite.Sprite_ShowMessageUnconditional(0x111);
                    Palette_Restore_BG_And_HUD();
                    flag_update_cgram_in_nmi++;
                    sprite_ai_state[k]++;
                    link_magic_consumption = 1;
                    Hud.Hud_RefreshIcon();
                }
                else if (sprite_delay_aux1[k] == 0x10)
                {
                    intro_times_pal_flash = 0x10;
                }
                break;
            case 4: // LaterBitches
                Sprite_SpawnDummyDeathAnimation(k);
                sprite_state[k] = 0;
                flag_is_link_immobilized = 0;
                break;
        }
    }

    public static new void Palette_Restore_BG_And_HUD()
    {
        LoadGfx.Palette_Restore_BG_And_HUD();
    }

    // -----------------------------------------------------------------------
    // Sprite_78_MrsSahasrahla (line 11152)
    // -----------------------------------------------------------------------
    public static void Sprite_78_MrsSahasrahla(int k)
    {
        ElderWife_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        switch (sprite_ai_state[k])
        {
            case 0: // initial
                if (GearStory.StorySword < 2)
                {
                    if ((Sprite.Sprite_ShowSolicitedMessage(k, 0x2b) & 0x100) != 0)
                        sprite_ai_state[k] = 1;
                }
                else
                {
                    Sprite.Sprite_ShowSolicitedMessage(k, 0x2e);
                }
                sprite_graphics[k] = (byte)(frame_counter >> 4 & 1);
                break;
            case 1: // tell legend
                Sprite.Sprite_ShowMessageUnconditional(0x2c);
                sprite_ai_state[k] = 2;
                break;
            case 2: // loop until player not dumb
                if (choice_in_multiselect_box == 0)
                {
                    sprite_ai_state[k] = 3;
                    Sprite.Sprite_ShowMessageUnconditional(0x2d);
                }
                else
                {
                    Sprite.Sprite_ShowMessageUnconditional(0x2c);
                }
                break;
            case 3: // go away find old man
                Sprite.Sprite_ShowSolicitedMessage(k, 0x2d);
                sprite_graphics[k] = (byte)(frame_counter >> 4 & 1);
                break;
        }
    }

    // -----------------------------------------------------------------------
    // ElderWife_Draw (line 6712)
    // -----------------------------------------------------------------------
    private static readonly Sprite.DrawMultipleData[] kElderWife_Dmd = {
        new(0, -5, 0x008e, 2), new(0,  5, 0x0028, 2),
        new(0, -4, 0x008e, 2), new(0,  5, 0x4028, 2),
    };

    public static void ElderWife_Draw(int k)
    {
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kElderWife_Dmd, sprite_graphics[k] * 2, 2);
    }

    // -----------------------------------------------------------------------
    // Sprite_16_Elder_bounce (line 11186)
    // -----------------------------------------------------------------------
    public static void Sprite_16_Elder_bounce(int k)
    {
        Elder_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        switch (sprite_subtype2[k])
        {
            case 0: Sprite_Sahasrahla(k); break;
            case 1: Sprite_Aginah(k); break;
        }
    }

    // Elder_Draw, Sprite_Sahasrahla, Sprite_Aginah are in SpriteMain_Part2.cs

    // -----------------------------------------------------------------------
    // Sprite_25_TalkingTree (line 11209)
    // -----------------------------------------------------------------------
    public static void Sprite_25_TalkingTree(int k)
    {
        switch (sprite_subtype2[k])
        {
            case 0: TalkingTree_Mouth(k); break;
            case 1: TalkingTree_Eye(k); break;
        }
    }

    // -----------------------------------------------------------------------
    // TalkingTree_Eye (line 19091)
    // -----------------------------------------------------------------------
    private static readonly sbyte[] kTalkingTree_Type1_X = { 9, -9 };
    private static readonly sbyte[] kTalkingTree_X1 = { -2, -1, 0, 1, 2 };
    private static readonly sbyte[] kTalkingTree_Y1 = { -1, 0, 0, 0, -1 };

    public static void TalkingTree_Eye(int k)
    {
        Sprite.SpriteDraw_SingleSmall(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        int j = sprite_head_dir[k];
        Sprite.Sprite_SetX(k, (sprite_A[k] | sprite_B[k] << 8) + kTalkingTree_Type1_X[j]);
        Sprite.Sprite_SetY(k, sprite_C[k] | sprite_E[k] << 8);
        ProjectSpeedRet pt = Sprite.Sprite_ProjectSpeedTowardsLink(k, 2);
        if (!sign8((sbyte)pt.y))
        {
            sprite_D[k] = (byte)(pt.x + 2);
        }
        else if (sprite_D[k] != 2)
        {
            sprite_D[k] = (byte)(sprite_D[k] + (sprite_D[k] >= 2 ? -1 : 1));
        }
        j = sprite_D[k];
        Sprite.Sprite_SetX(k, (sprite_A[k] | sprite_B[k] << 8) + kTalkingTree_X1[j]);
        Sprite.Sprite_SetY(k, (sprite_C[k] | sprite_E[k] << 8) + kTalkingTree_Y1[j]);
    }

    // -----------------------------------------------------------------------
    // Sprite_1C_Statue (line 11216)
    // -----------------------------------------------------------------------
    private static readonly byte[] kMovableStatue_Dir = { 4, 6, 0, 2 };
    private static readonly byte[] kMovableStatue_Joypad = { 1, 2, 4, 8 };
    private static readonly sbyte[] kMovableStatue_Xvel = { -16, 16, 0, 0 };
    private static readonly sbyte[] kMovableStatue_Yvel = { 0, 0, -16, 16 };

    // -----------------------------------------------------------------------
    // Sprite_1D_FluteQuest (line 11323)
    // -----------------------------------------------------------------------
    public static void Sprite_1D_FluteQuest(int k)
    {
        PrepOamCoordsRet info = default;
        Sprite.Sprite_PrepOamCoord(k, ref info);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (OpenWorld.AreaOf(k) == 0x18)
        {
            if (GearStory.Flute == 3) sprite_state[k] = 0;
        }
        else
        {
            if ((GearStory.Flute & 2) != 0) sprite_state[k] = 0;
        }
    }

    // -----------------------------------------------------------------------
    //  Big Fairy
    // -----------------------------------------------------------------------

    static void Sprite_C8_BigFairy(int k) {
        if (sprite_head_dir[k] != 0) Sprite_FairyCloud(k);
        else Sprite_BigFairy(k);
    }

    static void Sprite_FairyCloud(int k) {
        var info = new Sprite.PrepOamCoordsRet();
        Sprite_PrepOamCoord(k, ref info);
        if (Sprite_ReturnIfInactive(k)) return;
        sprite_subtype2[k]++;
        FaerieCloud_Draw(k);
        if ((sprite_subtype2[k] & 31) == 0) Misc.SpriteSfx_QueueSfx2WithPan(k, 0x31);
        switch (sprite_ai_state[k]) {
        case 0:
            sprite_A[k] = 0;
            Sprite_ApplySpeedTowardsLink(k, 8);
            Sprite_MoveXY(k);
            Sprite_Get16BitCoords(k);
            if ((ushort)(link_x_coord - cur_sprite_x + 3) < 6 &&
                (ushort)(link_y_coord - cur_sprite_y + 11) < 6) {
                ushort val = (ushort)(BitConverter.ToUInt16(Ram.g_ram, 0xF372) + 0xa0);
                BitConverter.TryWriteBytes(Ram.g_ram.AsSpan(0xF372), val); // WORD(link_hearts_filler)
                sprite_ai_state[k] = 1;
            }
            break;
        case 1:
            if (link_health_current == link_health_capacity) {
                sprite_ai_state[k]++;
                sprite_delay_aux2[FairyOf(k)] = 112;
            }
            break;
        case 2:
            if ((sprite_subtype2[k] & 15) != 0 || sign8(sprite_A[k])) return;
            sprite_A[k] = (byte)(sprite_A[k] * 2 + 1);
            if (sprite_A[k] >= 0x80) {
                sprite_A[k] = 255;
                flag_is_link_immobilized = 0;
                sprite_state[k] = 0;
            }
            break;
        }
    }

    // port: the fairy the cloud came from, to leave now: the first sprite of the game's own rooms, any other in a mod's (another part
    // of a big room, more than one put anywhere): the nearest
    static int FairyOf(int cloud) {
        int near = 0, best = int.MaxValue;
        for (int j = ExtSpriteSlots.Last; j >= 0; j--)
            if (sprite_state[j] != 0 && sprite_type[j] == 0xc8 && sprite_head_dir[j] == 0 && !ExtSpriteSlots.IsMods(j) && sprite_delay_aux2[j] == 0
                && Math.Abs(Sprite_GetX(j) - Sprite_GetX(cloud)) + Math.Abs(Sprite_GetY(j) - Sprite_GetY(cloud)) is var d && d <= best)
                (near, best) = (j, d);
        return near;
    }

    static void Sprite_BigFairy(int k) {
        int i = sprite_delay_aux2[k];
        if (i != 0 && i < 0x40) {
            if (--i == 0) sprite_state[k] = 0;
            if ((i & 1) != 0) return;
        }
        BigFaerie_Draw(k);
        if (sign8(--sprite_G[k])) {
            sprite_G[k] = 5;
            sprite_graphics[k] = (byte)((sprite_graphics[k] + 1) & 3);
        }
        if (Sprite_ReturnIfInactive(k)) return;
        sprite_subtype2[k]++;
        switch (sprite_ai_state[k]) {
        case 0:
            FaerieCloud_Draw(k);
            sprite_A[k] = 1;
            PointU8 pt;
            Sprite_DirectionToFaceLink(k, out pt);
            if ((byte)(pt.x + 0x30) < 0x60 && (byte)(pt.y + 0x30) < 0x60) {
                Player.Link_CancelDash();
                sprite_ai_state[k] = 1;
                dialogue_message_index = 0x15a;
                Sprite_ShowMessageMinimal();
                flag_is_link_immobilized = 1;
                int j = Sprite_SpawnDynamically(k, 0xC8, out var info);
                Sprite_SetSpawnedCoordinates(j, ref info);
                sprite_head_dir[j] = 1;
                sprite_y_lo[j] = (byte)(sprite_y_lo[j] - sprite_z[k]);
                sprite_z[j] = 0;
            }
            break;
        case 1:
            break;
        }
    }

    static readonly DrawMultipleData[] kBigFaerie_Dmd = {
        new(-4, -8, 0x008e, 2), new(4, -8, 0x408e, 2), new(-4, 8, 0x00ae, 2), new(4, 8, 0x40ae, 2),
        new(-4, -8, 0x008c, 2), new(4, -8, 0x408c, 2), new(-4, 8, 0x00ac, 2), new(4, 8, 0x40ac, 2),
        new(-4, -8, 0x008a, 2), new(4, -8, 0x408a, 2), new(-4, 8, 0x00aa, 2), new(4, 8, 0x40aa, 2),
        new(-4, -8, 0x008c, 2), new(4, -8, 0x408c, 2), new(-4, 8, 0x00ac, 2), new(4, 8, 0x40ac, 2),
    };
    static void BigFaerie_Draw(int k) {  // 9dc5d0
        PrepOamCoordsRet info = default;
        Sprite_DrawMultiple(k, kBigFaerie_Dmd, sprite_graphics[k] * 4, 4, ref info);
        SpriteDraw_Shadow(k, ref info);
    }

    static void FaerieCloud_Draw(int k) {
        ReadOnlySpan<sbyte> kXY = [-12, -6, 0, 6, 12, 18, 0, 6];
        if (!sign8(sprite_A[k]) && (sprite_A[k] & sprite_subtype2[k]) == 0) {
            int x = kXY[GetRandomNumber() & 7];
            int y = kXY[GetRandomNumber() & 7];
            Sprite_GarnishSpawn_Sparkle(k, (ushort)x, (ushort)y);
        }
    }

    // -----------------------------------------------------------------------
    //  Catfish
    // -----------------------------------------------------------------------

    static void Sprite_C0_Catfish(int k) {
        if ((sprite_A[k] & 0x80) != 0) Sprite_Catfish_SplashOfWater(k);
        else if (sprite_A[k] == 0) Catfish_BigFish(k);
        else Sprite_Catfish_QuakeMedallion(k);
    }

    static readonly byte[] kStandaloneItem_Zvel = {0x20, 0x10, 8, 0};
    static void Sprite_Catfish_QuakeMedallion(int k) {  // 9ddf54
        if (sprite_z[k] == 0 && (link_player_handler_state == 0 || !GameCode.Has(CodeDifference.CatfishItemOnlyForLinkOnGround))) {
            SpriteDraw_WaterRipple_WithOamAdjust(k);
            if (submodule_index == 0 && Sprite_CheckDamageToLink_same_layer(k)) {
                sprite_state[k] = 0;
                item_receipt_method = 0;
                Player.Link_ReceiveItem((byte)sprite_A[k], 0);
            }
        }
        if (sprite_delay_aux3[k] != 0)
            Sprite.Oam_AllocateFromRegionC(8);
        SpriteDraw_SingleLarge(k);
        if (GameHost.ItemFlow.DrawsItemLook(k))   // port: a mod's item shown instead
            g_ram[oam_cur_ptr + 1] = 0xf0;
        if (Sprite_ReturnIfInactive(k))
            return;
        Sprite_MoveXYZ(k);
        sprite_z_vel[k] -= 2;
        if (sign8(sprite_z[k])) {
            sprite_z[k] = 0;
            sprite_x_vel[k] = (byte)((sbyte)sprite_x_vel[k] >> 1);
            sprite_y_vel[k] = (byte)((sbyte)sprite_y_vel[k] >> 1);
            int j = sprite_ai_state[k];
            if (j == 4) {
                sprite_x_vel[k] = 0;
                sprite_y_vel[k] = 0;
                sprite_z_vel[k] = 0;
            } else {
                sprite_ai_state[k]++;
                sprite_z_vel[k] = kStandaloneItem_Zvel[j];
                if (j < 2 && (j = Sprite_SpawnWaterSplash(k)) >= 0)
                    sprite_delay_main[j] = 16;
            }
        }
    }

    static readonly byte[] kGreatCatfish_Emerge_Gfx = {1, 2, 2, 2, 2, 3, 3, 3, 4, 4, 4, 5, 0, 0, 0, 0};
    static readonly byte[] kGreatCatfish_Conversate_Gfx = { 0, 6, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 7, 6, 6 };
    static void Catfish_BigFish(int k) {  // 9ddfd1
        GreatCatfish_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        switch (sprite_ai_state[k]) {
        case 0:  // AwaitSpriteThrownInCircle
            for (int j = ExtSpriteSlots.Last; j >= 0; j--) {   // port: the sprites of the extra slots too (15 with none)
                if (j == k || sprite_state[j] != 3)
                    continue;
                if ((ushort)(cur_sprite_x - Sprite_GetX(j) + 32) < 64 && (ushort)(cur_sprite_y - Sprite_GetY(j) + 32) < 64) {
                    sprite_ai_state[k] = 1;
                    sprite_delay_main[k] = 255;
                    return;
                }
            }
            break;
        case 1: { // RumbleBeforeEmergence
            int j = sprite_delay_main[k];
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k] = 2;
                sprite_delay_main[k] = 255;
                bg1_x_offset = 0;
                if (!GameCode.Has(CodeDifference.CatfishRumbleAsSoundEffect))
                    sound_effect_ambient = 5;
                sprite_z_vel[k] = 48;
                sprite_x_vel[k] = 0;
                Catfish_SpawnPlop(k);
            } else if (sprite_delay_main[k] < 0xc0) {
                if (sprite_delay_main[k] == 0xbf)
                {
                    if (GameCode.Has(CodeDifference.CatfishRumbleAsSoundEffect))
                        sound_effect_2 = 0x35;
                    else
                        sound_effect_ambient = 7;
                }
                bg1_x_offset = (ushort)((j & 1) != 0 ? -1 : 1);
                flag_is_link_immobilized = 1;
            }
            break;
        }
        case 2: { // Emerge
            sprite_subtype2[k]++;
            Sprite_MoveXYZ(k);
            sprite_z_vel[k] -= 2;
            if (sprite_z_vel[k] == unchecked((byte)(-48)))
                Catfish_SpawnPlop(k);
            if (sign8(sprite_z[k])) {
                sprite_z[k] = 0;
                sprite_ai_state[k]++;
                sprite_delay_main[k] = 255;
            }
            sprite_graphics[k] = kGreatCatfish_Emerge_Gfx[sprite_subtype2[k] >> 2];
            break;
        }
        case 3: { // ConversateThenSubmerge
            int j = sprite_delay_main[k];
            if (j == 0) {
                sprite_state[k] = 0;
            } else {
                if (j == 160 || j == 252 || j == 4) {
                    Sprite_SpawnWaterSplash(k);
                } else if (j == 10) {
                    Catfish_SpawnPlop(k);
                } else if (j == 96) {
                    flag_is_link_immobilized = 0;
                    dialogue_message_index = (ushort)(GearStory.Quake != 0 ? 0x12b : 0x12a);
                    Sprite_ShowMessageMinimal();
                    return;
                } else if (j == 80) {
                    if (GearStory.Quake != 0) {
                        if ((GetRandomNumber() & 1) != 0)
                            Sprite_SpawnBomb(k);
                        else
                            Sprite_SpawnFireball(k);
                    } else {
                        Catfish_RegurgitateMedallion(k);
                    }
                }
                if (j < 160)
                    sprite_graphics[k] = kGreatCatfish_Conversate_Gfx[j >> 3];
            }
            break;
        }
        }
    }

    static readonly DrawMultipleData[] kGreatCatfish_Dmd = {
        new(-4,  4, 0x008c, 2),
        new( 4,  4, 0x008d, 2),
        new(-4,  4, 0x008c, 2),
        new( 4,  4, 0x008d, 2),
        new(-4, -4, 0x008c, 2),
        new( 4, -4, 0x008d, 2),
        new(-4,  4, 0x009c, 2),
        new( 4,  4, 0x009d, 2),
        new(-4, -4, 0x408d, 2),
        new( 4, -4, 0x408c, 2),
        new(-4,  4, 0x409d, 2),
        new( 4,  4, 0x409c, 2),
        new(-4, -4, 0xc09d, 2),
        new( 4, -4, 0xc09c, 2),
        new(-4,  4, 0xc08d, 2),
        new( 4,  4, 0xc08c, 2),
        new(-4,  4, 0xc09d, 2),
        new( 4,  4, 0xc09c, 2),
        new(-4,  4, 0xc09d, 2),
        new( 4,  4, 0xc09c, 2),
        new( 0,  8, 0x00bd, 0),
        new( 8,  8, 0x40bd, 0),
        new( 8,  8, 0x40bd, 0),
        new( 8,  8, 0x40bd, 0),
        new(-8,  0, 0x0086, 2),
        new( 8,  0, 0x4086, 2),
        new( 8,  0, 0x4086, 2),
        new( 8,  0, 0x4086, 2),
    };
    static void GreatCatfish_Draw(int k) {  // 9de320
        if (sprite_graphics[k] != 0)
            Sprite_DrawMultiple(k, kGreatCatfish_Dmd, (sprite_graphics[k] - 1) * 4, 4);
    }

    static readonly DrawMultipleData[] kWaterSplash_Dmd = {
        new(-8, -4, 0x0080, 0),
        new(18, -7, 0x0080, 0),
        new(-5, -2, 0x00bf, 0),
        new(15, -4, 0x40af, 0),
        new( 0, -4, 0x00e7, 2),
        new( 0, -4, 0x00e7, 2),
        new( 0, -4, 0x00c0, 2),
        new( 0, -4, 0x00c0, 2),
    };
    static void Sprite_Catfish_SplashOfWater(int k) {  // 9de37d
        if (sprite_delay_main[k] == 0)
            sprite_state[k] = 0;
        Sprite_DrawMultiple(k, kWaterSplash_Dmd, (sprite_delay_main[k] >> 3) * 2, 2);
    }

    static int Sprite_SpawnWaterSplash(int k) {
        int j = Sprite_SpawnDynamically(k, 0xc0, out var info);
        if (j >= 0) {
            Sprite_SetSpawnedCoordinates(j, ref info);
            sprite_A[j] = 0x80;
            sprite_flags2[j] = 2;
            sprite_ignore_projectile[j] = 2;
            sprite_oam_flags[j] = 4;
            sprite_delay_main[j] = 31;
        }
        return j;
    }

    // -----------------------------------------------------------------------
    //  Helmasaur King
    // -----------------------------------------------------------------------

    static void HelmasaurKing_Initialize(int k) {
        overlord_gen1[7] = 0x30;
        overlord_gen1[5] = 0x80;
        overlord_gen1[6] = 0;
        overlord_gen2[0] = 0;
        overlord_gen2[3] = 0;
        overlord_gen2[1] = 0;
        overlord_gen2[2] = 0;
        HelmasaurKing_Reinitialize(k);
    }

    static void HelmasaurKing_Reinitialize(int k) {
        byte t = sprite_subtype2[k];
        for (int i = 3; i >= 0; i--)
            overlord_x_lo[i] = kHelmasaur_Tab0[(t + i * 8) & 0x1f];
    }

    static readonly byte[] kHelmasaurKing_Tab1 = {3, 3, 3, 3, 3, 3, 3, 3, 2, 2, 1, 1, 0};
    static readonly sbyte[] kHelmasaurKing_Xvel0 = {-12, -12, -4, 0, 4, 12, 12, 0};
    static readonly sbyte[] kHelmasaurKing_Yvel0 = {0, 4, 12, 12, 12, 4, 0, 12};

    // -----------------------------------------------------------------------
    //  Digging Game Guy
    // -----------------------------------------------------------------------

    static void Sprite_D5_DigGameGuy(int k) {
        DiggingGameGuy_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        Sprite_BehaveAsBarrier(k);
        Sprite_MoveXY(k);
        sprite_x_vel[k] = 0;
        switch (sprite_ai_state[k]) {
        case 0:
            if ((byte)(sprite_y_lo[k] + 7) < (byte)link_y_coord && Sprite_DirectionToFaceLink(k, out _) == 2) {
                if (follower_indicator == 0) {
                    if ((Sprite_ShowSolicitedMessage(k, 0x187) & 0x100) != 0)
                        sprite_ai_state[k]++;
                } else {
                    Sprite_ShowSolicitedMessage(k, 0x18c);
                }
            }
            break;
        case 1:
            if (choice_in_multiselect_box == 0 && link_rupees_goal >= 80) {
                link_rupees_goal -= 80;
                Sprite_ShowMessageUnconditional(0x188);
                sprite_ai_state[k] = 2;
                sprite_graphics[k] = 1;
                sprite_delay_main[k] = 80;
                beamos_x_hi[0] = 0;
                beamos_x_hi[1] = 0;
                sprite_delay_aux1[k] = 5;
                Sprite_InitializeSecondaryItemMinigame(1);
                music_control = 14;
            } else {
                Sprite_ShowMessageUnconditional(0x189);
                sprite_ai_state[k] = 0;
            }
            break;
        case 2:
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k]++;
                sprite_graphics[k] = 1;
            } else if (sprite_delay_aux1[k] == 0) {
                sprite_graphics[k] ^= 3;
                if ((sprite_graphics[k] & 1) != 0) sprite_x_vel[k] = unchecked((byte)-16);
                sprite_delay_aux1[k] = 5;
            }
            break;
        case 3:
            sprite_ai_state[k]++;
            super_bomb_indicator_unk1 = 0;
            super_bomb_indicator_unk2 = 30;
            break;
        case 4:
            if ((sbyte)super_bomb_indicator_unk2 > 0 || (link_position_mode & 1) != 0) return;
            music_control = 9;
            sprite_ai_state[k]++;
            is_archer_or_shovel_game = 0;
            dialogue_message_index = 0x18a;
            Sprite_ShowMessageMinimal();
            super_bomb_indicator_unk2 = 254;
            break;
        case 5:
            Sprite_ShowSolicitedMessage(k, 0x18b);
            break;
        }
    }

    static readonly DrawMultipleData[] kDiggingGameGuy_Dmd = {
        new( 0, -8, 0x0a40, 2),
        new( 4,  9, 0x0c56, 0),
        new( 0,  0, 0x0a42, 2),
        new( 0, -8, 0x0a40, 2),
        new( 0,  0, 0x0a42, 2),
        new( 0,  0, 0x0a42, 2),
        new(-1, -7, 0x0a40, 2),
        new(-1,  0, 0x0a44, 2),
        new(-1,  0, 0x0a44, 2),
    };
    static void DiggingGameGuy_Draw(int k) {  // 9dfe4b
        PrepOamCoordsRet info = default;
        Sprite_DrawMultiplePlayerDeferred(k, kDiggingGameGuy_Dmd, 3, ref info, sprite_graphics[k] * 3);
        SpriteDraw_Shadow(k, ref info);
    }

    static void Sprite_9E_HauntedGroveOstritch(int k) {
        ReadOnlySpan<byte> kGfx = [0, 1, 0, 2];
        FluteBoyOstrich_Draw(k);
        if (Sprite_ReturnIfInactive(k)) return;
        switch (sprite_ai_state[k]) {
        case 0:
            sprite_graphics[k] = (byte)((frame_counter & 0x18) != 0 ? 3 : 0);
            if (byte_7E0FDD != 0) {
                sprite_ai_state[k] = 1;
                sprite_y_vel[k] = unchecked((byte)-8);
                sprite_x_vel[k] = unchecked((byte)-16);
            }
            break;
        case 1:
            Sprite_MoveXYZ(k);
            sprite_z_vel[k] = (byte)(sprite_z_vel[k] - 2);
            if (sign8(sprite_z[k])) {
                sprite_z_vel[k] = 32; sprite_z[k] = 0;
                sprite_subtype2[k] = 0; sprite_A[k] = 0;
            }
            if ((++sprite_subtype2[k] & 7) == 0 && sprite_A[k] != 3) sprite_A[k]++;
            sprite_graphics[k] = kGfx[sprite_A[k]];
            break;
        }
    }

    static readonly DrawMultipleData[] kFluteBoyOstrich_Dmd = {
        new(-4, -8, 0x0080, 2), new(4, -8, 0x0081, 2), new(-4, 8, 0x00a3, 2), new(4, 8, 0x00a4, 2),
        new(-4, -8, 0x0080, 2), new(4, -8, 0x0081, 2), new(-4, 8, 0x00a0, 2), new(4, 8, 0x00a1, 2),
        new(-4, -8, 0x0080, 2), new(4, -8, 0x0081, 2), new(-4, 8, 0x0083, 2), new(4, 8, 0x0084, 2),
        new(-4, -7, 0x0080, 2), new(4, -7, 0x0081, 2), new(-4, 9, 0x00a3, 2), new(4, 9, 0x00a4, 2),
    };
    static void FluteBoyOstrich_Draw(int k) {  // 9e9a4b
        PrepOamCoordsRet info = default;
        Sprite_DrawMultiple(k, kFluteBoyOstrich_Dmd, sprite_graphics[k] * 4, 4, ref info);
        SpriteDraw_Shadow_custom(k, ref info, 18);
    }

    static void Sprite_9F_HauntedGroveRabbit(int k) {
        sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & ~0x40 | kFluteBoyAnimal_OamFlags[sprite_D[k]]);
        SpriteDraw_SingleLarge(k);
        switch (sprite_ai_state[k]) {
        case 0:
            int says = GameHost.Enemies.GroveRabbitSays;   // port: a mod's (0: the game's)
            if (says == 0) sprite_graphics[k] = 3;
            if (says != 0 ? (Sprite.Sprite_ShowMessageOnContact(k, (ushort)says) & 0x100) != 0 : byte_7E0FDD != 0) {
                sprite_ai_state[k] = 1;
                sprite_D[k] ^= 1;
                sprite_x_vel[k] = (byte)kFluteBoyAnimal_Xvel[sprite_D[k]];
                sprite_y_vel[k] = unchecked((byte)-8);
            }
            break;
        case 1:
            Sprite_MoveXYZ(k);
            sprite_z_vel[k] = (byte)(sprite_z_vel[k] - 3);
            if (sign8(sprite_z[k])) {
                sprite_z_vel[k] = 24; sprite_z[k] = 0;
                sprite_subtype2[k] = 0; sprite_A[k] = 0;
            }
            sprite_subtype2[k]++;
            if ((sprite_subtype2[k] & 3) == 0 && sprite_A[k] != 2) sprite_A[k]++;
            sprite_graphics[k] = kFluteBoyAnimal_Gfx[sprite_A[k]];
            break;
        }
    }

    static void Sprite_A0_HauntedGroveBird(int k) {  // 9e9aec
        if (sprite_graphics[k] == 3)
            HauntedGroveBird_Blink(k);
        sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & ~0x40 | kFluteBoyAnimal_OamFlags[sprite_D[k]]);
        oam_cur_ptr += 4;
        oam_ext_cur_ptr++;
        sprite_flags2[k]--;
        SpriteDraw_SingleLarge(k);
        sprite_flags2[k]++;
        Sprite_MoveXYZ(k);
        switch (sprite_ai_state[k]) {
        case 0:  // wait
            sprite_graphics[k] = (byte)((frame_counter & 0x18) != 0 ? 0 : 3);
            if (byte_7E0FDD != 0) {
                sprite_ai_state[k] = 1;
                sprite_D[k] ^= 1;
                sprite_x_vel[k] = (byte)kFluteBoyAnimal_Xvel[sprite_D[k]];
                sprite_delay_main[k] = 32;
                sprite_z_vel[k] = 16;
                sprite_y_vel[k] = unchecked((byte)-8);
            }
            break;
        case 1:  // rising
            if (sprite_delay_main[k] == 0) {
                sprite_z_vel[k] += 2;
                if (!sign8((byte)(sprite_z_vel[k] - 0x10)))
                    sprite_ai_state[k] = 2;
            }
            sprite_graphics[k] = (byte)((++sprite_subtype2[k] >> 1 & 1) + 1);
            break;
        case 2:  // falling
            sprite_graphics[k] = 1;
            sprite_z_vel[k] -= 1;
            if (sign8((byte)(sprite_z_vel[k] + 15)))
                sprite_ai_state[k] = 1;
            break;
        }
    }

    static readonly sbyte[] kFluteBoyBird_X = {8, 0};
    static void HauntedGroveBird_Blink(int k) {  // 9e9b9c
        PrepOamCoordsRet info = default;
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        int oam = Oam.GetOamCurPtr();
        int j = sprite_D[k];
        g_ram[oam + 0] = (byte)(info.x + kFluteBoyBird_X[j]);
        g_ram[oam + 1] = (byte)info.y;
        g_ram[oam + 2] = 0xae;
        g_ram[oam + 3] = (byte)(info.flags | kFluteBoyAnimal_OamFlags[j]);
        Sprite_CorrectOamEntries(k, 0, 0);
    }

    static void Sprite_AB_CrystalMaiden(int k)
    {
        cur_sprite_x -= dung_floor_x_offs;
        cur_sprite_y -= dung_floor_y_offs;
        if (sprite_ai_state[k] >= 3)
            CrystalMaiden_Draw(k);
        is_nmi_thread_active = 1;
        if ((byte)intro_did_run_step == 0)
        {
            CrystalMaiden_RunCutscene(k);
            intro_did_run_step = 1;
        }
    }

    static void CrystalMaiden_RunCutscene(int k)
    {
        sprite_E[k]++;
        poly_b = (byte)(poly_b + 6);
        if (submodule_index != 0) return;
        switch (sprite_ai_state[k])
        {
            case 0: TS_copy = 0; sprite_ai_state[k]++; break;
            case 1: TS_copy = 1; sprite_ai_state[k]++; break;
            case 2:
                if (poly_config1 < 6)
                {
                    poly_config1 = 0;
                    sprite_ai_state[k]++;
                }
                else
                {
                    poly_config1 = (byte)(poly_config1 - 3);
                    if (poly_config1 >= 64)
                        Ancilla.AncillaAdd_SwordChargeSparkle(sprite_A[k]);
                }
                break;
            case 3: sprite_ai_state[k]++; goto case 4;
            case 4:
                if ((sprite_E[k] & 1) == 0)
                {
                    LoadGfx.PaletteFilter_SP5F();
                    if ((byte)palette_filter_countdown == 0)
                    {
                        sprite_ai_state[k]++;
                        flag_is_link_immobilized = 1;
                        link_receiveitem_index = 0;
                        link_pose_for_item = 0;
                        link_animation_steps = 0;
                        link_direction_facing = 0;
                    }
                }
                break;
            case 5:
            {
                int j = (byte)cur_palace_index_x2 - 10;
                bool writes = GameHost.Story.GameWritesEvent(GameHost.kEvMaidenSpoke);   // port: story event (mods)
                if (writes && j == 2 && savegame_map_icons_indicator < 7)
                    savegame_map_icons_indicator = 7;
                if (j == 14 && (link_has_crystals & 0x7f) != 0x7f)
                    j = 16;
                Sprite.Sprite_ShowMessageUnconditional(kCrystalMaiden_Msgs[j >> 1]);
                sprite_ai_state[k]++;
                if (writes && (link_has_crystals & 0x7f) == 0x7f)
                    savegame_map_icons_indicator = 8;
                break;
            }
            case 6:
                Sprite.Sprite_ShowMessageUnconditional(0x13a);
                sprite_ai_state[k]++;
                break;
            case 7:
                if (choice_in_multiselect_box != 0)
                    sprite_ai_state[k] = 5;
                else
                {
                    Sprite.Sprite_ShowMessageUnconditional(0x139);
                    sprite_ai_state[k]++;
                }
                break;
            case 8:
                TS_copy = 0;
                Sprite.PrepareDungeonExitFromBossFight();
                sprite_state[k] = 0;
                break;
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_B5_BombShop (line 24227)
    // -----------------------------------------------------------------------
    static void Sprite_B5_BombShop(int k)
    {
        switch (sprite_subtype2[k])
        {
            case 0: Sprite_BombShop_Clerk(k); break;
            case 1: Sprite_BombShop_Bomb(k); break;
            case 2: Sprite_BombShop_SuperBomb(k); break;
            case 3: Sprite_BombShop_Huff(k); break;
        }
    }

    static void Sprite_BombShop_Clerk(int k)
    {
        ReadOnlySpan<byte> kGfx = [0, 1, 0, 1, 0, 1, 0, 1];
        ReadOnlySpan<byte> kDelay = [255, 32, 255, 24, 15, 24, 255, 15];
        BombShopEntity_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        if (sprite_delay_main[k] == 0)
        {
            int j = sprite_E[k];
            sprite_E[k] = (byte)((j + 1) & 7);
            sprite_delay_main[k] = kDelay[j & 7];
            sprite_graphics[k] = kGfx[j & 7];
            if (sprite_graphics[k] == 0)
            {
                Misc.SpriteSfx_QueueSfx3WithPan(k, 0x11);
                BombShop_ClerkExhalation(k);
            }
            else
            {
                Misc.SpriteSfx_QueueSfx3WithPan(k, 0x12);
            }
        }
        bool flag = ParallelWorlds.On ? link_has_crystals != 0 : (link_has_crystals & 5) == 5 && ((sram_progress_indicator_3 & 32) != 0 || GameFaults.Corrected(GameFaults.BigBombNeedsSmiths));
        Sprite.Sprite_ShowSolicitedMessage(k, (ushort)(flag ? 0x118 : 0x117));
        Sprite.Sprite_BehaveAsBarrier(k);
    }

    static void Sprite_BombShop_Bomb(int k)
    {
        BombShopEntity_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        if (!ShopItem_CheckForAPress(k)) return;
        if (link_item_bombs != Hud.MaxBombsNow())   // port: the mods' limit
        {
            if (!ShopItem_HandleCost(100))
            {
                Sprite.Sprite_ShowMessageUnconditional(0x17c);
                ShopItem_PlayBeep(k);
            }
            else
            {
                link_bomb_filler = 27;
                sprite_state[k] = 0;
                Sprite.Sprite_ShowMessageUnconditional(0x119);
                ShopItem_HandleReceipt(k, 0x28);
            }
        }
        else
        {
            Sprite.Sprite_ShowMessageUnconditional(0x16e);
            ShopItem_PlayBeep(k);
        }
    }

    static void Sprite_BombShop_SuperBomb(int k)
    {
        BombShopEntity_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        if (ShopItem_CheckForAPress(k))
        {
            if (!ShopItem_HandleCost(100))
            {
                Sprite.Sprite_ShowMessageUnconditional(0x17c);
                ShopItem_PlayBeep(k);
            }
            else
            {
                follower_indicator = 13;
                LoadGfx.LoadFollowerGraphics();
                Tagalong.Sprite_BecomeFollower(k);
                sprite_state[k] = 0;
                Sprite.Sprite_ShowMessageUnconditional(0x11a);
            }
        }
    }

    static void Sprite_BombShop_Huff(int k)
    {
        ReadOnlySpan<byte> kFlags = [4, 0x44, 0xc4, 0x84];
        Sprite.Oam_AllocateFromRegionC(4);
        Sprite.SpriteDraw_SingleSmall(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & 0x30) | kFlags[frame_counter >> 2 & 3]);
        sprite_z_vel[k]++;
        Sprite.Sprite_MoveZ(k);
        if (sprite_delay_main[k] == 0) sprite_state[k] = 0;
        sprite_graphics[k] = (byte)(sprite_delay_main[k] >> 3 & 3);
    }

    static void BombShop_ClerkExhalation(int k)
    {
        int j = Sprite.Sprite_SpawnDynamically(k, 0xb5, out SpriteSpawnInfo info);
        if (j >= 0)
        {
            Sprite.Sprite_SetX(j, (ushort)(info.r0_x + 4));
            Sprite.Sprite_SetY(j, (ushort)(info.r2_y + 16));
            sprite_subtype2[j] = 3;
            sprite_ignore_projectile[j] = 3;
            sprite_z[j] = 4;
            sprite_z_vel[j] = unchecked((byte)-12);
            sprite_delay_main[j] = 23;
            sprite_flags3[j] &= unchecked((byte)~0x11);
        }
    }

    static void BombShopEntity_Draw(int k)
    {
        DrawMultipleData[] kDmd = {
            new(0, 0, 0x0a48, 2), new(0, 0, 0x0a4c, 2),
            new(0, 0, 0x04c2, 2), new(0, 0, 0x04c2, 2),
            new(0, 0, 0x084e, 2), new(0, 0, 0x084e, 2),
        };
        int idx = sprite_subtype2[k] * 2 + sprite_graphics[k];
        if (idx >= kDmd.Length) idx = 0;
        PrepOamCoordsRet info = default;
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kDmd, 1, ref info, idx);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    // -----------------------------------------------------------------------
    // Sprite_B6_Kiki (line 24349)
    // -----------------------------------------------------------------------
    static void Sprite_B6_Kiki(int k)
    {
        switch (sprite_subtype2[k])
        {
            case 0: Kiki_LyingInwait(k); break;
            case 1: Kiki_OfferEntranceService(k); break;
            case 2: Kiki_OfferInitialService(k); break;
            case 3: Kiki_Flee(k); break;
        }
    }

    static void Kiki_LyingInwait(int k)
    {
        PrepOamCoordsRet info = new();
        Sprite.Sprite_PrepOamCoord(k, ref info);
        if (Sprite.Sprite_ReturnIfInactive(k))
            return;
        if ((link_is_bunny_mirror | link_disable_sprite_damage | countdown_for_blink) != 0 || follower_indicator == 10)
            return;
        if ((Get_save_ow_event_info(OpenWorld.AreaOf(k)) & 0x20) != 0)
            return;
        if (Sprite.Sprite_CheckDamageToLink_same_layer(k)) {
            // Kiki Big Bomb Fix
            if ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0 || GameFaults.Corrected(GameFaults.KikiKeepsBomb))
                follower_dropped = 0;  // defuse bomb

            follower_indicator = 10;
            tagalong_var5 = 0;
            LoadGfx.LoadFollowerGraphics();
            Tagalong.Follower_Initialize();
        }
    }

    static void Kiki_Flee(int k)  // 9ee2fe
    {
        bool flag = Kiki_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        if (sprite_z[k] == 0 &&
            (ushort)(cur_sprite_x - 0xc98) < 0xd0 &&
            (ushort)(cur_sprite_y - 0x6a5) < 0xd0)
            flag = true;

        if (flag)
            sprite_state[k] = 0;
        sprite_z_vel[k] -= 2;
        Sprite_MoveXYZ(k);
        if (sign8(sprite_z[k])) {
            sprite_z[k] = 0;
            sprite_z_vel[k] = (byte)(GetRandomNumber() & 15 | VersionTables.Byte("kKiki_FleeHop", 16));
        }
        ProjectSpeedRet pt = Sprite_ProjectSpeedTowardsLocation(k, 0xcf5, 0x6fe, 16);
        sprite_x_vel[k] = (byte)(pt.x << 1);
        sprite_y_vel[k] = (byte)(pt.y << 1);
        tagalong_event_flags &= unchecked((byte)~3);
        if (sign8(pt.x)) pt.x = (byte)-pt.x;
        if (sign8(pt.y)) pt.y = (byte)-pt.y;
        sprite_D[k] = (byte)((pt.x >= pt.y) ? (sprite_x_vel[k] >> 7) ^ 3 : (sprite_y_vel[k] >> 7) ^ 1);
        sprite_graphics[k] = (byte)(frame_counter >> 3 & 1);
    }

    static void Kiki_OfferInitialService(int k)  // 9ee3af
    {
        if (!sign8((byte)(sprite_ai_state[k] - 2)))
            Kiki_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        Sprite_MoveXYZ(k);
        sprite_z_vel[k]--;
        if (sign8(sprite_z[k])) {
            sprite_z_vel[k] = 0;
            sprite_z[k] = 0;
        }
        sprite_graphics[k] = (byte)(frame_counter >> 3 & 1);
        switch (sprite_ai_state[k]) {
        case 0:
            Sprite_ShowMessageUnconditional(0x11e);
            sprite_ai_state[k]++;
            break;
        case 1:
            if (choice_in_multiselect_box == 0 && ShopItem_HandleCost(10)) {
                Sprite_ShowMessageUnconditional(0x11f);
                tagalong_event_flags |= 3;
                sprite_state[k] = 0;
            } else {
                Sprite_ShowMessageUnconditional(0x120);
                tagalong_event_flags &= unchecked((byte)~3);
                follower_indicator = 0;
                sprite_ai_state[k]++;
                flag_is_link_immobilized++;
            }
            break;
        case 2: {
            sprite_ai_state[k]++;
            ProjectSpeedRet pt = Sprite_ProjectSpeedTowardsLocation(k, 0xc45, 0x6fe, VersionTables.Byte("kKiki_InitialSpeed", 9));
            sprite_y_vel[k] = pt.y;
            sprite_x_vel[k] = pt.x;
            sprite_D[k] = (byte)((pt.x >> 7) ^ 3);
            sprite_delay_main[k] = VersionTables.Byte("kKiki_InitialDelay", 32);
            break;
        }
        case 3:
            if (sprite_delay_main[k] == 0) {
                sprite_ai_state[k]++;
                sprite_z_vel[k] = 16;
                sprite_delay_main[k] = 16;
            }
            break;
        case 4:
            if (sprite_delay_main[k] == 0 && sprite_z[k] == 0) {
                sprite_state[k] = 0;
                flag_is_link_immobilized = 0;
            }
            break;
        }
    }

    static readonly ushort[] kKiki_Leave_X = {0xf4f, 0xf70, 0xf5d};
    static readonly ushort[] kKiki_Leave_Y = { 0x661, 0x64c, 0x624 };
    static readonly byte[] kKiki_Zvel = {32, 28};
    static readonly byte[] kKiki_Tab7 = {2, 1, 0xff};
    static readonly byte[] kKiki_Delay7 = {82, 0};
    static readonly sbyte[] kKiki_Xvel7 = {0, 0, -9, 9};
    static readonly sbyte[] kKiki_Yvel7 = {-9, 9, 0, 0};
    static void Kiki_OfferEntranceService(int k)  // 9ee4c9
    {
        int j, t;
        Kiki_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        Sprite_MoveXYZ(k);
        sprite_z_vel[k] -= (byte)(GameCode.Has(CodeDifference.KikiFallsFaster) ? 2 : 1);
        if (sign8(sprite_z[k])) {
            sprite_z_vel[k] = 0;
            sprite_z[k] = 0;
        }
        switch (sprite_ai_state[k]) {
        case 0:
            Sprite_ShowMessageUnconditional(0x11b);
            sprite_ai_state[k]++;
            break;
        case 1:
            if (choice_in_multiselect_box != 0 || !ShopItem_HandleCost(100)) {
                Sprite_ShowMessageUnconditional(0x11c);
                sprite_subtype2[k] = 3;
            } else {
                Sprite_ShowMessageUnconditional(0x11d);
                flag_is_link_immobilized++;
                sprite_ai_state[k]++;
                sprite_D[k] = 0;
            }
            break;
        case 2:
        case 4:
        case 6: {
            sprite_graphics[k] = (byte)(frame_counter >> 3 & 1);
            j = (sprite_ai_state[k] >> 1) - 1;
            if ((byte)(kKiki_Leave_X[j] - sprite_x_lo[k] + 2) < 4 &&
                (byte)(kKiki_Leave_Y[j] - sprite_y_lo[k] + 2) < 4) {
                sprite_ai_state[k]++;
                sprite_x_vel[k] = sprite_y_vel[k] = 0;
                sprite_delay_aux1[k] = 32;
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x21);
                return;
            }
            ProjectSpeedRet pt = Sprite_ProjectSpeedTowardsLocation(k, kKiki_Leave_X[j], kKiki_Leave_Y[j], 9);
            sprite_x_vel[k] = pt.x;
            sprite_y_vel[k] = pt.y;
            break;
        }
        case 3:
        case 5:
            if (sprite_delay_aux1[k] == 0) {
                sprite_z_vel[k] = kKiki_Zvel[sprite_ai_state[k]++ >> 1 & 1];
                Misc.SpriteSfx_QueueSfx2WithPan(k, 0x20);
                sprite_D[k] = (byte)(sprite_ai_state[k] >> 1 & 1 | 4);
            } else {
                sprite_D[k] = (byte)(sprite_ai_state[k] >> 1 & 1 | 6);
                sprite_graphics[k] = (byte)(frame_counter >> 3 & 1);
            }
            break;
        case 7: {
            sprite_graphics[k] = (byte)(frame_counter >> 3 & 1);
            if (sprite_z[k] != 0 || sprite_delay_main[k] != 0)
                return;
            j = sprite_A[k]++;
            t = kKiki_Tab7[j];
            if (!sign8((byte)t)) {
                sprite_D[k] = (byte)t;
                sprite_delay_main[k] = kKiki_Delay7[j];
                sprite_x_vel[k] = (byte)kKiki_Xvel7[t];
                sprite_y_vel[k] = (byte)kKiki_Yvel7[t];
            } else {
                sprite_ai_state[k]++;
                sprite_x_vel[k] = sprite_y_vel[k] = 0;
                trigger_special_entrance = 1;
                subsubmodule_index = 0;
                overworld_entrance_sequence_counter = 0;
                sprite_D[k] = 0;
                flag_is_link_immobilized = 0;
            }
            break;
        }
        case 8:
            sprite_D[k] = 8;
            sprite_graphics[k] = 0;
            sprite_z_vel[k] = (byte)((GetRandomNumber() & 15) + 16);
            sprite_ai_state[k]++;
            break;
        case 9:
            if (sign8(sprite_z_vel[k]) && sprite_z[k] == 0) {
                sprite_ai_state[k]++;
                Misc.SpriteSfx_QueueSfx3WithPan(k, 0x25);
            }
            break;
        case 10:
            break;
        }
    }

    static readonly DrawMultipleData[] kKiki_Dmd1 = {
        new( 0, -6, 0x0020, 2),
        new( 0,  0, 0x0022, 2),
        new( 0, -6, 0x0020, 2),
        new( 0,  0, 0x4022, 2),
        new( 0, -6, 0x0020, 2),
        new( 0,  0, 0x0022, 2),
        new( 0, -6, 0x0020, 2),
        new( 0,  0, 0x4022, 2),
        new(-1, -6, 0x0020, 2),
        new( 0,  0, 0x0022, 2),
        new(-1, -6, 0x0020, 2),
        new( 0,  0, 0x0022, 2),
        new( 1, -6, 0x4020, 2),
        new( 0,  0, 0x4022, 2),
        new( 1, -6, 0x4020, 2),
        new( 0,  0, 0x4022, 2),
        new( 0, -6, 0x01ce, 2),
        new( 0,  0, 0x01ee, 2),
        new( 0, -6, 0x01ce, 2),
        new( 0,  0, 0x01ee, 2),
        new( 0, -6, 0x41ce, 2),
        new( 0,  0, 0x41ee, 2),
        new( 0, -6, 0x41ce, 2),
        new( 0,  0, 0x41ee, 2),
        new(-1, -6, 0x01ce, 2),
        new( 0,  0, 0x01ec, 2),
        new(-1, -6, 0x41ce, 2),
        new( 0,  0, 0x01ec, 2),
        new( 1, -6, 0x41ce, 2),
        new( 0,  0, 0x41ec, 2),
        new( 1, -6, 0x01ce, 2),
        new( 0,  0, 0x41ec, 2),
    };
    static readonly DrawMultipleData[] kKiki_Dmd2 = {
        new(0, -6, 0x01ca, 0),
        new(8, -6, 0x41ca, 0),
        new(0,  2, 0x01da, 0),
        new(8,  2, 0x41da, 0),
        new(0, 10, 0x01cb, 0),
        new(8, 10, 0x41cb, 0),
        new(0, -6, 0x01db, 0),
        new(8, -6, 0x41db, 0),
        new(0,  2, 0x01cc, 0),
        new(8,  2, 0x41cc, 0),
        new(0, 10, 0x01dc, 0),
        new(8, 10, 0x41dd, 0),
    };
    static readonly byte[] kKikiDma = {
        0x20, 0xc0, 0x20, 0xc0, 0, 0xa0, 0, 0xa0, 0x40, 0x80, 0x40, 0x60, 0x40, 0x80, 0x40, 0x60,
        0, 0, 0xfa, 0xff, 0x20, 0, 0, 2, 0, 0, 0, 0, 0x22, 0, 0, 2  // zelda bug: OOB read
    };
    static bool Kiki_Draw(int k)  // 9ee859
    {
        PrepOamCoordsRet info = default;
        if (sprite_D[k] < 8) {
            int j = sprite_D[k] * 2 + sprite_graphics[k];
            dma_var6 = (ushort)(dma_var6 & 0xff00 | kKikiDma[j * 2 + 0]);
            dma_var7 = (ushort)(dma_var7 & 0xff00 | kKikiDma[j * 2 + 1]);
            Sprite_DrawMultiple(k, kKiki_Dmd1, j * 2, 2, ref info);
            if (sprite_pause[k] == 0)
                SpriteDraw_Shadow(k, ref info);
        } else {
            Sprite_DrawMultiple(k, kKiki_Dmd2, sprite_graphics[k] * 6, 6, ref info);
            if (sprite_pause[k] == 0)
                SpriteDraw_Shadow(k, ref info);
        }

        return ((info.x | info.y) & 0xff00) != 0;
    }

    // -----------------------------------------------------------------------
    // Sprite_B7_BlindMaiden (line 24613)
    // -----------------------------------------------------------------------
    static void Sprite_B7_BlindMaiden(int k)
    {
        CrystalMaiden_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_TrackBodyToHead(k);
        sprite_head_dir[k] = (byte)(Sprite.Sprite_DirectionToFaceLink(k) ^ 3);
        if (sprite_ai_state[k] == 0)
        {
            if ((Sprite.Sprite_ShowMessageOnContact(k, 0x122) & 0x100) != 0)
                sprite_ai_state[k] = 1;
        }
        else
        {
            sprite_state[k] = 0;
            follower_indicator = 6;
            LoadGfx.LoadFollowerGraphics();
            Tagalong.Sprite_BecomeFollower(k);
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_B8_DialogueTester
    // -----------------------------------------------------------------------
    static void Sprite_B8_DialogueTester(int k)
    {
        if (GameHost.Enemies.CopyingEyegores) Sprite_83_GreenEyegore(k);   // port: a mod's (assert(0) in the original)
    }

    // -----------------------------------------------------------------------
    // Sprite_B9_BullyAndPinkBall (line 24739)
    // -----------------------------------------------------------------------
    static void Sprite_B9_BullyAndPinkBall(int k)  // 9eeb33
    {
        switch (sprite_subtype2[k]) {
        case 0: Sprite_PinkBall(k); return;
        case 1: PinkBall_Distress(k); return;
        case 2: Sprite_Bully(k); return;
        }
    }

    static void Sprite_PinkBall(int k)  // 9eeb40
    {
        Oam_AllocateDeferToPlayer(k);
        SpriteDraw_SingleLarge(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        PinkBall_HandleMessage(k);
        sprite_oam_flags[k] = (byte)(sprite_oam_flags[k] & ~0x80 | sprite_head_dir[k]);
        Sprite_MoveXYZ(k);
        int t = Sprite_CheckTileCollision(k);
        if (t != 0) {
            bool play_sound = false;
            if ((t & 3) == 0) {
                sprite_y_vel[k] = (byte)-sprite_y_vel[k];
                if (sprite_E[k] != 0)
                    play_sound = true;  // goto play_sound
            }
            if (!play_sound) {
                sprite_x_vel[k] = (byte)-sprite_x_vel[k];
                play_sound = sprite_E[k] != 0;
            }
            if (play_sound) {
                BallGuy_PlayBounceNoise(k);
            }
        }

        sprite_z_vel[k]--;
        if (sign8(sprite_z[k])) {
            sprite_z[k] = 0;
            sprite_z_vel[k] = (byte)((byte)-sprite_z_vel[k] >> 2);
            if ((sprite_z_vel[k] & 0xfc) != 0)
                BallGuy_PlayBounceNoise(k);
            PinkBall_HandleDeceleration(k);
        }
        if (sprite_E[k] == 0) {
            if (sprite_head_dir[k] == 0) {
                PinkBall_Distress(k);
                sprite_graphics[k] = (byte)((k ^ frame_counter) >> 3 & 1);
                if (((k ^ frame_counter) & 0x3f) == 0) {
                    ushort x = (ushort)((link_x_coord & 0xff00) | GetRandomNumber());
                    ushort y = (ushort)((link_y_coord & 0xff00) | GetRandomNumber());
                    ProjectSpeedRet pt = Sprite_ProjectSpeedTowardsLocation(k, x, y, 8);
                    sprite_B[k] = pt.x;
                    sprite_A[k] = pt.y;
                    if (pt.y != 0) {
                        sprite_oam_flags[k] |= 64;
                        sprite_oam_flags[k] ^= (byte)(sprite_x_vel[k] >> 1 & 64);
                    }
                }
                sprite_x_vel[k] = sprite_B[k];
                sprite_y_vel[k] = sprite_A[k];
            } else {
                PinkBall_Distress(k);
                if ((k ^ frame_counter) != 0) {
                    sprite_graphics[k] = (byte)((k ^ frame_counter) >> 2 & 1);
                    sprite_x_vel[k] = 0;
                    sprite_y_vel[k] = 0;
                } else {
                    sprite_head_dir[k] = 0;
                }
            }
        } else {
            if ((sprite_x_vel[k] | sprite_y_vel[k]) == 0) {
                sprite_E[k] = 0;
            } else {
                sprite_graphics[k] = (byte)((k ^ frame_counter) >> 2 & 1);
                sprite_head_dir[k] = (byte)((k ^ frame_counter) << 2 & 128);
            }
        }
    }

    static void PinkBall_HandleDeceleration(int k)
    {
        if (sprite_x_vel[k] != 0)
            sprite_x_vel[k] = (byte)(sprite_x_vel[k] + (sign8(sprite_x_vel[k]) ? 2 : -2));
        if (sprite_y_vel[k] != 0)
            sprite_y_vel[k] = (byte)(sprite_y_vel[k] + (sign8(sprite_y_vel[k]) ? 2 : -2));
    }

    static void PinkBall_Distress(int k)  // 9eec74
    {
        PrepOamCoordsRet info = default;
        if (Sprite_PrepOamCoordOrDoubleRet(k, ref info))
            return;
        Sprite_DrawDistress_custom(info.x, info.y, (byte)frame_counter);
    }

    static void Sprite_Bully(int k)  // 9eec7c
    {
        Bully_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        Bully_HandleMessage(k);
        Sprite_MoveXYZ(k);
        int t = Sprite_CheckTileCollision(k);
        if (t != 0) {
            if ((t & 3) == 0)
                sprite_y_vel[k] = (byte)-sprite_y_vel[k];
            else
                sprite_x_vel[k] = (byte)-sprite_x_vel[k];
        }
        switch (sprite_ai_state[k]) {
        case 0: { // chase
            sprite_graphics[k] = (byte)((k ^ frame_counter) >> 3 & 1);
            int j = sprite_head_dir[k];
            if (((k ^ frame_counter) & 0x1f) == 0) {
                ProjectSpeedRet pt = Sprite_ProjectSpeedTowardsLocation(k, Sprite_GetX(j), Sprite_GetY(j), 14);
                sprite_y_vel[k] = pt.y;
                sprite_x_vel[k] = pt.x;
                if (pt.x != 0)
                    sprite_D[k] = (byte)(sprite_x_vel[k] >> 7);
            }
            if (sprite_z[j] == 0) {
                if ((byte)(sprite_x_lo[k] - sprite_x_lo[j] + 8) < 16 &&
                    (byte)(sprite_y_lo[k] - sprite_y_lo[j] + 8) < 16) {
                    sprite_ai_state[k]++;
                    BallGuy_PlayBounceNoise(k);
                }
            }
            break;
        }
        case 1: { // kick ball
            sprite_ai_state[k] = 2;
            int j = sprite_head_dir[k];
            sprite_x_vel[j] = (byte)(sprite_x_vel[k] << 1);
            sprite_y_vel[j] = (byte)(sprite_y_vel[k] << 1);
            sprite_x_vel[k] = 0;
            sprite_y_vel[k] = 0;
            sprite_z_vel[j] = (byte)(GetRandomNumber() & 31);
            sprite_delay_main[k] = 96;
            sprite_graphics[k] = 1;
            sprite_E[j] = 1;
            break;
        }
        case 2:  // waiting
            if (sprite_delay_main[k] == 0)
                sprite_ai_state[k] = 0;
            break;
        }
    }

    static readonly DrawMultipleData[] kBully_Dmd = {
        new(0, -7, 0x46e0, 2),
        new(0,  0, 0x46e2, 2),
        new(0, -7, 0x46e0, 2),
        new(0,  0, 0x46c4, 2),
        new(0, -7, 0x06e0, 2),
        new(0,  0, 0x06e2, 2),
        new(0, -7, 0x06e0, 2),
        new(0,  0, 0x06c4, 2),
    };
    static void Bully_Draw(int k)  // 9eed9e
    {
        PrepOamCoordsRet info = default;
        Sprite_DrawMultiplePlayerDeferred(k, kBully_Dmd, 2, ref info, sprite_D[k] * 4 + sprite_graphics[k] * 2);
        SpriteDraw_Shadow(k, ref info);
    }

    static void BallGuy_PlayBounceNoise(int k) { Misc.SpriteSfx_QueueSfx3WithPan(k, 0x32); }

    static void PinkBall_HandleMessage(int k)
    {
        if (sprite_delay_aux4[k] != 0) return;
        int msg = (GearStory.MoonPearl & 1) != 0 ? 0x15c : 0x15b;
        if ((Sprite.Sprite_ShowMessageOnContact(k, (ushort)msg) & 0x100) != 0)
        {
            sprite_x_vel[k] ^= 255;
            sprite_y_vel[k] ^= 255;
            if (sprite_E[k] != 0) BallGuy_PlayBounceNoise(k);
            sprite_delay_aux4[k] = 64;
        }
    }

    static void Bully_HandleMessage(int k)
    {
        if (sprite_delay_aux4[k] != 0) return;
        int msg = (GearStory.MoonPearl & 1) != 0 ? 0x15e : 0x15d;
        if ((Sprite.Sprite_ShowMessageOnContact(k, (ushort)msg) & 0x100) != 0)
        {
            sprite_x_vel[k] ^= 255;
            sprite_y_vel[k] ^= 255;
            sprite_delay_aux4[k] = 64;
        }
    }

    // -----------------------------------------------------------------------
    // Sprite_BB_Shopkeeper (line 24974)
    // -----------------------------------------------------------------------
    static void Sprite_BB_Shopkeeper(int k)
    {
        if (sprite_subtype2[k] >= 7 && s_shopWares.TryGetValue(k, out var ware) && ware != null)
        {
            ShopItem_ModWare(k, ware);   // port: a mod's ware in the game's place
            return;
        }
        switch (sprite_subtype2[k])
        {
            case 0: Shopkeeper_StandardClerk(k); break;
            case 1: ChestGameGuy(k); break;
            case 2: NiceThiefWithGift(k); break;
            case 3: MiniChestGameGuy(k); break;
            case 4: LostWoodsChestGameGuy(k); break;
            case 5:
            case 6: NiceThiefUnderRock(k); break;
            case 7: ShopItem_RedPotion150(k); break;
            case 8: ShopItem_FighterShield(k); break;
            case 9: ShopItem_FireShield(k); break;
            case 10: ShopItem_Heart(k); break;
            case 11: ShopItem_Arrows(k); break;
            case 12: ShopItem_Bombs(k); break;
            case 13: ShopItem_Bee(k); break;
        }
    }

    static void Shopkeeper_StandardClerk(int k)
    {
        if (GameHost.Menus.IsShopKeeperHidden())
            return;   // port: a mod's person in his place (Api.Shops)
        if (GameHost.Menus.IsShopKeeperDark(is_in_dark_world != 0))   // port: the look a mod gives him (Api.Shops)
        {
            Sprite.Oam_AllocateDeferToPlayer(k);
            Sprite.SpriteDraw_SingleLarge(k);
            if (Sprite.Sprite_ReturnIfInactive(k)) return;
            sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & 63) | (frame_counter << 3 & 64));
        }
        else
        {
            sprite_oam_flags[k] = 7;
            Shopkeeper_Draw(k);
            if (Sprite.Sprite_ReturnIfInactive(k)) return;
            sprite_graphics[k] = (byte)(frame_counter >> 4 & 1);
        }
        Sprite.Sprite_BehaveAsBarrier(k);
        if (GameHost.Menus.IsShopKeeperSilent())
            return;   // port: a mod's shop where he does not speak (Api.Shops)
        int msg = is_in_dark_world == 0 ? 0x165 : 0x15f;
        Sprite.Sprite_ShowSolicitedMessage(k, (ushort)msg);
        if (sprite_ai_state[k] == 0 && (ushort)(cur_sprite_y + 0x60) >= link_y_coord
            && !ViewReach.IsPastTheC(cur_sprite_x, cur_sprite_y))   // port: not from the cave beside, which the wide view keeps alive
        {
            Sprite.Sprite_ShowMessageUnconditional((ushort)msg);
            sprite_ai_state[k] = 1;
        }
    }

    static void Shopkeeper_Draw(int k)
    {
        DrawMultipleData[] kDmd = {
            new(0, -8, 0x0c00, 2), new(0, 0, 0x0c10, 2),
            new(0, -8, 0x0c00, 2), new(0, 0, 0x4c10, 2),
        };
        int idx = sprite_graphics[k] * 2;
        if (idx >= kDmd.Length) idx = 0;
        PrepOamCoordsRet info = default;
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kDmd, 2, ref info, idx);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    static void ChestGameGuy(int k)
    {
        Sprite.Oam_AllocateDeferToPlayer(k);
        Sprite.SpriteDraw_SingleLarge(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        sprite_oam_flags[k] = (byte)((sprite_oam_flags[k] & 63) | (frame_counter << 3 & 64));
        switch (sprite_ai_state[k])
        {
            case 0:
                if ((byte)(minigame_credits - 1) >= 2 && (Sprite.Sprite_ShowSolicitedMessage(k, 0x160) & 0x100) != 0)
                    sprite_ai_state[k] = 1;
                break;
            case 1:
                if (choice_in_multiselect_box == 0 && ShopItem_HandleCost(30))
                {
                    minigame_credits = 2;
                    Sprite.Sprite_ShowMessageUnconditional(0x164);
                    sprite_ai_state[k] = 2;
                }
                else
                {
                    Sprite.Sprite_ShowMessageUnconditional(0x161);
                    sprite_ai_state[k] = 0;
                }
                break;
            case 2:
                Sprite.Sprite_ShowSolicitedMessage(k, (ushort)(minigame_credits == 0 ? 0x163 : 0x17f));
                break;
        }
    }

    static void NiceThiefWithGift(int k)
    {
        NiceThief_Animate(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        switch (sprite_ai_state[k])
        {
            case 0:
                if ((Sprite.Sprite_ShowSolicitedMessage(k, 0x176) & 0x100) != 0)
                    sprite_ai_state[k] = 1;
                break;
            case 1:
                if ((dung_savegame_state_bits & 0x4000) == 0)
                {
                    dung_savegame_state_bits |= 0x4000;
                    sprite_ai_state[k] = 2;
                    ShopItem_HandleReceipt(k, 0x46);
                }
                else sprite_ai_state[k] = 0;
                break;
            case 2: sprite_ai_state[k] = 0; break;
        }
    }

    static void MiniChestGameGuy(int k)
    {
        sprite_D[k] = (byte)(Sprite.Sprite_DirectionToFaceLink(k) ^ 3);
        sprite_graphics[k] = 0;
        MazeGameGuy_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        switch (sprite_ai_state[k])
        {
            case 0:
                if ((byte)(minigame_credits - 1) >= 2 && (Sprite.Sprite_ShowSolicitedMessage(k, 0x17e) & 0x100) != 0)
                    sprite_ai_state[k] = 1;
                break;
            case 1:
                if (choice_in_multiselect_box == 0 && ShopItem_HandleCost(20))
                { minigame_credits = 1; Sprite.Sprite_ShowMessageUnconditional(0x17f); sprite_ai_state[k] = 2; }
                else
                { Sprite.Sprite_ShowMessageUnconditional(0x180); sprite_ai_state[k] = 0; }
                break;
            case 2:
                Sprite.Sprite_ShowSolicitedMessage(k, (ushort)(minigame_credits == 0 ? 0x163 : 0x17f));
                break;
        }
    }

    static void LostWoodsChestGameGuy(int k)
    {
        NiceThief_Animate(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        switch (sprite_ai_state[k])
        {
            case 0:
                if ((byte)(minigame_credits - 1) >= 2 && (Sprite.Sprite_ShowSolicitedMessage(k, 0x181) & 0x100) != 0)
                    sprite_ai_state[k] = 1;
                break;
            case 1:
                if (choice_in_multiselect_box == 0 && ShopItem_HandleCost(100))
                { minigame_credits = 1; Sprite.Sprite_ShowMessageUnconditional(0x17f); sprite_ai_state[k] = 2; }
                else
                { Sprite.Sprite_ShowMessageUnconditional(0x180); sprite_ai_state[k] = 0; }
                break;
            case 2:
                Sprite.Sprite_ShowSolicitedMessage(k, (ushort)(minigame_credits == 0 ? 0x163 : 0x17f));
                break;
        }
    }

    static void NiceThiefUnderRock(int k)
    {
        NiceThief_Animate(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        Sprite.Sprite_ShowSolicitedMessage(k, (ushort)(sprite_subtype2[k] == 5 ? 0x177 : 0x178));
    }

    static void NiceThief_Animate(int k)
    {
        if ((frame_counter & 3) == 0)
        {
            sprite_graphics[k] = 2;
            byte dir = (byte)Sprite.Sprite_DirectionToFaceLink(k);
            sprite_head_dir[k] = (byte)(dir == 3 ? 2 : dir);
        }
        Sprite.Oam_AllocateDeferToPlayer(k);
        Thief_Draw(k);
    }

    static void ShopItem_RedPotion150(int k)
    {
        SpriteDraw_ShopItem(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        if (ShopItem_CheckForAPress(k))
        {
            if (Sprite_Find_EmptyBottle() < 0)
            {
                Sprite.Sprite_ShowMessageUnconditional(0x16d);
                ShopItem_PlayBeep(k);
            }
            else if (ShopItem_HandleCost(WarePrice(7)))
            {
                sprite_state[k] = 0;
                ShopItem_HandleReceipt(k, 0x2e);
            }
            else
            {
                Sprite.Sprite_ShowMessageUnconditional(0x17c);
                ShopItem_PlayBeep(k);
            }
        }
    }

    static void ShopItem_FighterShield(int k)
    {
        SpriteDraw_ShopItem(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        ShopItem_MakeShieldsDeflect(k);
        if (ShopItem_CheckForAPress(k))
        {
            if (GearStory.Shield != 0) { Sprite.Sprite_ShowMessageUnconditional(0x166); ShopItem_PlayBeep(k); return; }
            if (!ShopItem_HandleCost(WarePrice(8))) { Sprite.Sprite_ShowMessageUnconditional(0x17c); ShopItem_PlayBeep(k); return; }
            sprite_state[k] = 0;
            ShopItem_HandleReceipt(k, 4);
        }
        sprite_flags4[k] = 0x1c;
    }

    static void ShopItem_FireShield(int k)
    {
        SpriteDraw_ShopItem(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        ShopItem_MakeShieldsDeflect(k);
        if (ShopItem_CheckForAPress(k))
        {
            if (GearStory.Shield >= 2) { Sprite.Sprite_ShowMessageUnconditional(0x166); ShopItem_PlayBeep(k); return; }
            if (!ShopItem_HandleCost(WarePrice(9))) { Sprite.Sprite_ShowMessageUnconditional(0x17c); ShopItem_PlayBeep(k); return; }
            sprite_state[k] = 0;
            ShopItem_HandleReceipt(k, 5);
        }
        sprite_flags4[k] = 0x1c;
    }

    static void ShopItem_MakeShieldsDeflect(int k)
    {
        sprite_ignore_projectile[k] = 0;
        sprite_flags[k] = 8;
        sprite_defl_bits[k] = 4;
        sprite_flags4[k] = 0x1c;
        Sprite.Sprite_CheckDamageFromLink(k);
        sprite_flags4[k] = 0xa;
    }

    static void ShopItem_Heart(int k)
    {
        SpriteDraw_ShopItem(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        if (ShopItem_CheckForAPress(k))
        {
            if (link_health_current == link_health_capacity)
                ShopItem_PlayBeep(k);
            else if (ShopItem_HandleCost(WarePrice(10)))
            { sprite_state[k] = 0; ShopItem_HandleReceipt(k, 0x42); }
            else
            { Sprite.Sprite_ShowMessageUnconditional(0x17c); ShopItem_PlayBeep(k); }
        }
    }

    static void ShopItem_Arrows(int k)
    {
        SpriteDraw_ShopItem(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        if (ShopItem_CheckForAPress(k))
        {
            if (link_num_arrows == Hud.MaxArrowsNow())   // port: the mods' limit
            { Sprite.Sprite_ShowSolicitedMessage(k, 0x16e); ShopItem_PlayBeep(k); }
            else if (ShopItem_HandleCost(WarePrice(11)))
            { sprite_state[k] = 0; ShopItem_HandleReceipt(k, 0x44); }
            else
            { Sprite.Sprite_ShowMessageUnconditional(0x17c); ShopItem_PlayBeep(k); }
        }
    }

    static void ShopItem_Bombs(int k)
    {
        SpriteDraw_ShopItem(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        if (ShopItem_CheckForAPress(k))
        {
            if (link_item_bombs == Hud.MaxBombsNow())   // port: the mods' limit
            { Sprite.Sprite_ShowSolicitedMessage(k, 0x16e); ShopItem_PlayBeep(k); }
            else if (ShopItem_HandleCost(WarePrice(12)))
            { sprite_state[k] = 0; ShopItem_HandleReceipt(k, 0x31); }
            else
            { Sprite.Sprite_ShowMessageUnconditional(0x17c); ShopItem_PlayBeep(k); }
        }
    }

    static void ShopItem_Bee(int k)
    {
        SpriteDraw_ShopItem(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        if (ShopItem_CheckForAPress(k))
        {
            if (Sprite_Find_EmptyBottle() < 0)
            { Sprite.Sprite_ShowSolicitedMessage(k, 0x16d); ShopItem_PlayBeep(k); }
            else if (ShopItem_HandleCost(WarePrice(13)))
            { sprite_state[k] = 0; ShopItem_HandleReceipt(k, 0xe); }
            else
            { Sprite.Sprite_ShowMessageUnconditional(0x17c); ShopItem_PlayBeep(k); }
        }
    }

    static readonly ushort[] kShopKeeper_GiveItemMsgs = { 0x168, 0x167, 0x167, 0x16c, 0x169, 0x16a, 0x16b };

    static void ShopItem_HandleReceipt(int k, byte item)
    {
        item_receipt_method = 0;
        Player.Link_ReceiveItem(item, 0);
        int j = sprite_subtype2[k];
        if (j >= 7)
        {
            Sprite.Sprite_ShowMessageUnconditional(kShopKeeper_GiveItemMsgs[j - 7]);
            ShopKeeper_RapidTerminateReceiveItem();
        }
    }

    static void ShopItem_PlayBeep(int k) { Misc.SpriteSfx_QueueSfx2WithPan(k, 0x3c); }

    // port: the mods' wares by sprite slot (set as the shopkeeper puts its items out)
    static readonly System.Collections.Generic.Dictionary<int, IShopWare> s_shopWares = new();

    // port: a mod's ware: as the game's items, its picture and price drawn by the mod, bought with A
    static void ShopItem_ModWare(int k, IShopWare ware)
    {
        if (ware.Gone())
        {
            sprite_state[k] = 0;   // (another one of the place taken: a take-any cave)
            return;
        }
        ware.Draw(Sprite.Sprite_GetX(k) - BG2HOFS_copy2, Sprite.Sprite_GetY(k) - BG2VOFS_copy2);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        if (!ShopItem_CheckForAPress(k) || ware.Stays && link_pose_for_item != 0)   // (one at a time)
            return;
        if (!ware.CanBuy())
        {
            if (ware.Refusal >= 0)
                Sprite.Sprite_ShowMessageUnconditional((ushort)ware.Refusal);
            ShopItem_PlayBeep(k);
        }
        else if (ware.Pay())
        {
            if (!ware.Stays)
            {
                sprite_state[k] = 0;
                s_shopWares.Remove(k);
            }
            ware.Bought();
        }
        else
        {
            Sprite.Sprite_ShowMessageUnconditional(0x17c);
            ShopItem_PlayBeep(k);
        }
    }

    static bool ShopItem_CheckForAPress(int k)
    {
        // port: for what shows what A would do (bit 7 of flags2: it never hurts him, so asking if he touches it writes nothing)
        if ((sprite_flags2[k] & 0x80) != 0 && Sprite.Sprite_CheckDamageToLink_same_layer(k)) Sprite.WareTouched = k;
        if ((filtered_joypad_L & 0x80) == 0) return false;
        return Sprite.Sprite_CheckDamageToLink_same_layer(k);
    }

    static bool ShopItem_HandleCost(int amt)
    {
        if (amt > link_rupees_goal) return false;
        link_rupees_goal -= (ushort)amt;
        return true;
    }

    static void ShopKeeper_RapidTerminateReceiveItem()
    {
        for (int i = 4; i >= 0; i--)
        {
            if (ancilla_type[i] == 0x22)
                Ram.Set_ancilla_aux_timer(i, 1);
        }
    }

    static readonly DrawMultipleData[] kShopKeeper_ItemWithPrice_Dmd = {
        new(-4, 16, 0x0231, 0),
        new( 4, 16, 0x0213, 0),
        new(12, 16, 0x0230, 0),
        new( 0,  0, 0x02c0, 2),
        new( 0, 11, 0x036c, 2),
        new( 0, 16, 0x0213, 0),
        new( 0, 16, 0x0213, 0),
        new( 8, 16, 0x0230, 0),
        new( 0,  0, 0x04ce, 2),
        new( 4, 12, 0x0338, 0),
        new(-4, 16, 0x0213, 0),
        new( 4, 16, 0x0230, 0),
        new(12, 16, 0x0230, 0),
        new( 0,  0, 0x08cc, 2),
        new( 4, 12, 0x0338, 0),
        new( 0, 16, 0x0231, 0),
        new( 0, 16, 0x0231, 0),
        new( 8, 16, 0x0230, 0),
        new( 4,  8, 0x0329, 0),
        new( 4, 11, 0x0338, 0),
        new(-4, 16, 0x0203, 0),
        new(-4, 16, 0x0203, 0),
        new( 4, 16, 0x0230, 0),
        new( 0,  0, 0x04c4, 2),
        new( 0, 11, 0x0338, 0),
        new( 0, 16, 0x0213, 0),
        new( 0, 16, 0x0213, 0),
        new( 8, 16, 0x0230, 0),
        new( 0,  0, 0x04e8, 2),
        new( 0, 11, 0x036c, 2),
        new( 0, 16, 0x0231, 0),
        new( 0, 16, 0x0231, 0),
        new( 8, 16, 0x0230, 0),
        new( 4,  8, 0x0ff4, 0),
        new( 4, 11, 0x0338, 0),
    };
    // 1E:F423: one ware has other colours in Parallel Worlds
    static DrawMultipleData[] s_shopWaresPw;
    static DrawMultipleData[] ShopWares
    {
        get
        {
            if (!ParallelWorlds.On)
                return kShopKeeper_ItemWithPrice_Dmd;
            if (s_shopWaresPw == null)
            {
                var own = (DrawMultipleData[])kShopKeeper_ItemWithPrice_Dmd.Clone();
                own[13] = new(0, 0, (ushort)(ParallelWorlds.Remodel ? 0x04cc : 0x0acc), 2);
                s_shopWaresPw = own;
            }
            return s_shopWaresPw;
        }
    }

    // port: their prices' digits (the small tiles under the ware) to be read in the mirrored world
    private static DrawMultipleData[] Priced(DrawMultipleData[] wares) => !MirrorWorld.World ? wares
        : System.Array.ConvertAll(wares, d => d.y < 16 || d.ext != 0 ? d : new((sbyte)(8 - d.x), d.y, (ushort)(d.char_flags ^ 0x4000), 0));

    static void SpriteDraw_ShopItem(int k)  // 9ef4ce
    {
        int ware = sprite_subtype2[k], price = WarePrice(ware);
        if (price == kWarePrices[ware - 7])
        {
            Sprite_DrawMultiplePlayerDeferred(k, Priced(ShopWares), (ware - 7) * 5, 5);
            GearPicture.OnWare(ware);   // port: a shield in the colors chosen for it
            return;
        }
        // port: a price of the game data's own (the editor's database): the ware without its digits, the price drawn by the host
        var pictures = s_wareWithoutPrice[ware - 7] ??= System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(System.Linq.Enumerable.Take(System.Linq.Enumerable.Skip(ShopWares, (ware - 7) * 5), 5), d => !(d.y == 16 && d.ext == 0)));
        Sprite_DrawMultiplePlayerDeferred(k, pictures, 0, pictures.Length);
        GearPicture.OnWare(ware);
        GameHost.Menus.DrawWarePrice(Sprite.Sprite_GetX(k) - BG2HOFS_copy2, Sprite.Sprite_GetY(k) - BG2VOFS_copy2, price);
    }

    // port: the shops' prices (the C's in each ware's code), the host's when the game data has its own
    static readonly int[] kWarePrices = { 150, 50, 500, 10, 30, 50, 10 };
    static readonly DrawMultipleData[][] s_wareWithoutPrice = new DrawMultipleData[7][];
    static int WarePrice(int ware) => GameHost.Menus.WarePrice(ware, kWarePrices[ware - 7]);

    static readonly sbyte[] kShopKeeper_ItemX = {-44, 8, 60};
    // port: the three places put out (their sprite slots), to center the items when a mod leaves places empty
    static readonly int[] s_shopRow = new int[3];
    internal static void ShopKeeper_SpawnShopItem(int k, int pos, int what)  // 9ef1b3
    {
        what = GameHost.Menus.ShopItem(pos, what);   // port: the game data's own ware there (the editor's Shops)
        int j = Sprite_SpawnDynamicallyEx(k, 0xbb, out SpriteSpawnInfo info, 12);
        sprite_ignore_projectile[j] = sprite_subtype2[j] = (byte)what;
        s_shopWares[j] = GameHost.Menus.WareAt(pos, what);   // port: a mod's ware there (Api.Shops)
        if (s_shopWares[j]?.Gone() == true)
            sprite_state[j] = 0;
        Sprite_SetX(j, info.r0_x + kShopKeeper_ItemX[pos]);
        Sprite_SetY(j, info.r2_y + 0x27);
        sprite_flags2[j] |= 4;
        s_shopRow[pos] = j;
        if (pos == 2)
            ShopKeeper_CenterItems(info.r0_x);
    }

    // port: a mod's ware in the place of one of the witch's potions (Api.Shops): false, the game's potion there
    internal static bool MagicShop_SpawnWare(int k, int pos, int what)
    {
        if (GameHost.Menus.WareAt(pos, what) is not { } ware)
            return false;
        if (ware.Gone())
            return true;
        int j = Sprite.Sprite_SpawnDynamically(k, 0xbb, out SpriteSpawnInfo info);
        sprite_ignore_projectile[j] = sprite_subtype2[j] = (byte)what;
        s_shopWares[j] = ware;
        Sprite_SetX(j, info.r0_x - 88 + pos * 48);
        Sprite_SetY(j, info.r2_y - 72);
        sprite_flags2[j] |= 4;
        return true;
    }

    // port: the pond of happiness as a shop (the randomizers'): the fairy stays over it, her wares before it, the pond itself gone
    internal static void HappinessPond_PutOutWares(int k)
    {
        int x = Sprite.Sprite_GetX(k), y = Sprite.Sprite_GetY(k);
        int j = Sprite.Sprite_SpawnDynamically(k, 0x72, out _);
        Sprite_SetX(j, x);
        Sprite_SetY(j, y - 0x40);
        sprite_B[j] = 1;
        Sprite_SetY(k, y - 0x20);
        for (int pos = 0; pos < 3; pos++)
        {
            ShopKeeper_SpawnShopItem(k, pos, 7 + pos);
            if (s_shopRow[pos] is >= 0 and var place && s_shopWares[place] == null)   // (nothing of the game's there)
            {
                sprite_state[place] = 0;
                s_shopRow[pos] = -1;
            }
        }
        ShopKeeper_CenterItems(x);
        sprite_state[k] = 0;
    }

    // port: places a mod leaves empty (ShopWare.Nothing) taken out of the row: one item in the middle, two centered
    static void ShopKeeper_CenterItems(int x)
    {
        var shown = new System.Collections.Generic.List<int>();
        foreach (int j in s_shopRow)
            if (j >= 0 && !(s_shopWares.TryGetValue(j, out var w) && w != null && w.Empty))
                shown.Add(j);
        if (shown.Count is 0 or 3)
            return;
        for (int i = 0; i < shown.Count; i++)
            Sprite_SetX(shown[i], x + 8 + (i * 2 - (shown.Count - 1)) * 26);
    }

    // -----------------------------------------------------------------------
    // Sprite_BC_Drunkard (line 25437)
    // -----------------------------------------------------------------------
    static void Sprite_BC_Drunkard(int k)
    {
        DrinkingGuy_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        Sprite.Sprite_BehaveAsBarrier(k);
        if (GetRandomNumber() == 0)
            sprite_delay_main[k] = 32;
        sprite_graphics[k] = (byte)(sprite_delay_main[k] != 0 ? 1 : 0);
        if (ParallelWorlds.On)
            sprite_graphics[k] = 0;   // (1E:F61F)
        if ((Sprite.Sprite_ShowSolicitedMessage(k, (ushort)(ParallelWorlds.On && player_is_indoors == 0 ? 0xae : 0x175)) & 0x100) != 0)
            sprite_graphics[k] = 0;
    }

    static void DrinkingGuy_Draw(int k)
    {
        DrawMultipleData[] kDmd = {
            new(8, 2, 0x00ae, 0), new(0, -9, 0x0822, 2), new(0, 0, 0x0006, 2),
            new(7, 0, 0x00af, 0), new(0, -9, 0x0822, 2), new(0, 0, 0x0006, 2),
        };
        PrepOamCoordsRet info = default;
        Sprite.Sprite_DrawMultiplePlayerDeferred(k, kDmd, 3, ref info, sprite_graphics[k] * 3);
        Sprite.SpriteDraw_Shadow(k, ref info);
    }

    static void Sprite_AD_OldMan(int k)
    {
        int j;
        OldMountainMan_Draw(k);
        if (Sprite.Sprite_ReturnIfInactive(k)) return;
        switch (sprite_subtype2[k])
        {
            case 0: // lost
                switch (sprite_ai_state[k])
                {
                    case 0: // supplicate
                        Sprite.Sprite_TrackBodyToHead(k);
                        sprite_head_dir[k] = (byte)(Sprite.Sprite_DirectionToFaceLink(k) ^ 3);
                        j = Sprite.Sprite_ShowMessageOnContact(k, 0x9c);
                        if ((j & 0x100) != 0)
                        {
                            sprite_D[k] = sprite_head_dir[k] = (byte)j;
                            sprite_ai_state[k] = 1;
                        }
                        break;
                    case 1: // switch to tagalong
                        follower_indicator = 4;
                        Tagalong.Sprite_BecomeFollower(k);
                        if (GameHost.Story.GameWritesEvent(GameHost.kEvOldManFollows))   // port: story event (mods)
                            which_starting_point = 5;
                        sprite_state[k] = 0;
                        Player.CacheCameraProperties();
                        break;
                }
                break;
            case 1: // entering domicile
                Sprite.Sprite_MoveXY(k);
                switch (sprite_ai_state[k])
                {
                    case 0:
                        sprite_ai_state[k]++;
                        item_receipt_method = 0;
                        Player.Link_ReceiveItem(0x1a, 0);
                        if (GameHost.Story.GameWritesEvent(GameHost.kEvOldManHome))   // port: story event (mods)
                            which_starting_point = 1;
                        OldMan_EnableCutscene();
                        sprite_delay_main[k] = 48;
                        sprite_x_vel[k] = 8;
                        sprite_y_vel[k] = 4;
                        sprite_D[k] = sprite_head_dir[k] = 3;
                        break;
                    case 1:
                        OldMan_EnableCutscene();
                        if (sprite_delay_main[k] == 0) sprite_ai_state[k]++;
                        sprite_graphics[k] = (byte)((k ^ frame_counter) >> 3 & 1);
                        break;
                    case 2:
                    {
                        sprite_head_dir[k] = 0;
                        sprite_D[k] = 0;
                        j = byte_7E0FDE;
                        int x = overlord_x_lo[j] | overlord_x_hi[j] << 8;
                        int y = overlord_y_lo[j] | overlord_y_hi[j] << 8;
                        if (y >= Sprite.Sprite_GetY(k))
                        {
                            sprite_ai_state[k]++;
                            sprite_y_vel[k] = sprite_x_vel[k] = 0;
                        }
                        else
                        {
                            var pt = Sprite.Sprite_ProjectSpeedTowardsLocation(k, (ushort)x, (ushort)y, 8);
                            sprite_y_vel[k] = (byte)pt.y;
                            sprite_x_vel[k] = (byte)pt.x;
                            sprite_graphics[k] = (byte)((k ^ frame_counter) >> 3 & 1);
                            OldMan_EnableCutscene();
                        }
                        break;
                    }
                    case 3:
                        sprite_state[k] = 0;
                        flag_is_link_immobilized = 0;
                        link_disable_sprite_damage = 0;
                        break;
                }
                break;
            case 2: // sitting at home
                Sprite.Sprite_BehaveAsBarrier(k);
                if (sprite_ai_state[k] != 0)
                {
                    link_hearts_filler = 160;
                    sprite_ai_state[k] = 0;
                }
                j = sram_progress_indicator >= 3 ? 2 : GearStory.MoonPearl;
                if ((Sprite.Sprite_ShowSolicitedMessage(k, kOldMountainManMsgs[j]) & 0x100) != 0)
                    sprite_ai_state[k]++;
                break;
        }
    }

    internal static void OldMan_EnableCutscene()
    {
        flag_is_link_immobilized = 1;
        link_disable_sprite_damage = 1;
    }

    // Helper for WORD(overlord_x_lo[0])
    static ushort WORD_overlord_x_lo_0
    {
        get => (ushort)(overlord_x_lo[0] | (overlord_x_lo[1] << 8));
        set { overlord_x_lo[0] = (byte)value; overlord_x_lo[1] = (byte)(value >> 8); }
    }

    // C: sprite_main.c:12889
    private static void Sprite_MazeGameLady(int k)  // 8dcb5c
    {
        Lady_Draw(k);
        if (Sprite_ReturnIfInactive(k))
            return;
        Sprite_TrackBodyToHead(k);
        sprite_head_dir[k] = (byte)(Sprite_DirectionToFaceLink(k) ^ 3);
        if (ParallelWorlds.On) {   // (0D:CB83)
            Sprite_ShowMessageOnContact(k, 0xad);
            return;
        }
        switch (sprite_ai_state[k]) {
        case 0:  // startup
            if (sprite_x_lo[k] < (byte)link_x_coord) {
                int j = Sprite_ShowMessageOnContact(k, 0xcc);
                if ((j & 0x100) != 0) {
                    sprite_D[k] = sprite_head_dir[k] = (byte)j;
                    sprite_ai_state[k] = 1;
                    word_7FFE00 = 0;
                    word_7FFE02 = 0;
                    sprite_A[k] = 0;
                    if (GameFaults.Corrected(GameFaults.RaceSharesItsFlag)) RaceLeft = 0;
                    else flag_overworld_area_did_change = 0;
                }
            } else {
                Sprite_ShowMessageOnContact(k, 0xd0);
            }
            break;
        case 1:  // sound
            Misc.SpriteSfx_QueueSfx3WithPan(k, 0x7);
            sprite_ai_state[k] = 2;
            break;
        case 2:  // accumulate time
            if (++sprite_A[k] == 63) {
                sprite_A[k] = 0;
                word_7FFE00 += 1;
                if (word_7FFE00 == 0)
                    word_7FFE02++;
            }
            break;
        }
    }
}
