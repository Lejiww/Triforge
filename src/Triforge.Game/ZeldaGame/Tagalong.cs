using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.TypeHelpers;

namespace Triforge.ZeldaGame;

/// <summary>
/// Tagalong/Follower system - NPCs that follow Link.
/// Ported from tagalong.c / tagalong.h
/// </summary>
public static partial class Tagalong
{
    private struct TagalongMessageInfo
    {
        public ushort y, x;
        public byte bit;
        public ushort msg;
        public byte tagalong;
        public TagalongMessageInfo(ushort y, ushort x, byte bit, ushort msg, byte tagalong)
        { this.x = x; this.y = y; this.bit = bit; this.msg = msg; this.tagalong = tagalong; }
    }

    private struct TagalongSprXY
    {
        public sbyte y1, x1, y2, x2;
        public TagalongSprXY(sbyte y1, sbyte x1, sbyte y2, sbyte x2)
        { this.y1 = y1; this.x1 = x1; this.y2 = y2; this.x2 = x2; }
    }

    private struct TagalongDmaFlags
    {
        public byte dma6, dma7, flags;
        public TagalongDmaFlags(byte dma6, byte dma7, byte flags)
        { this.dma6 = dma6; this.dma7 = dma7; this.flags = flags; }
    }

    private static readonly byte[] kTagalongFlags = { 0x20, 0x10, 0x30, 0x20 };
    private static readonly byte[] kTagalong_Tab5 = { 0, 0, 0, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
    private static readonly byte[] kTagalong_Tab4 = { 0, 0, 3, 3, 4, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 };
    private static readonly byte[] kTagalong_Tab0 = { 5, 9, 0xa };
    private static readonly ushort[] kTagalong_Tab1 = { 0xdf3, 0x6f9, 0xdf3 };
    private static readonly ushort[] kTagalong_Msg = { 0x20, 0x108, 0x11d };

    private static readonly TagalongMessageInfo[] kTagalong_IndoorInfos = {
        new(0x1ef0, 0x288, 1, 0x99, 4),
        new(0x1e58, 0x2f0, 2, 0x9a, 4),
        new(0x1ea8, 0x3b8, 4, 0x9b, 4),
        new(0xcf8, 0x25b, 1, 0x21, 1),
        new(0xcf8, 0x39d, 2, 0x21, 1),
        new(0xc78, 0x238, 4, 0x21, 1),
        new(0xa30, 0x2f8, 1, 0x22, 1),
        new(0x178, 0x550, 1, 0x23, 1),
        new(0x168, 0x4f8, 2, 0x2a, 1),
        new(0x1bd8, 0x16fc, 1, 0x124, 6),
        new(0x1520, 0x167c, 1, 0x124, 6),
        new(0x5ac, 0x4fc, 1, 0x29, 1),
    };
    private static readonly TagalongMessageInfo[] kTagalong_OutdoorInfos = {
        new(0x3c0, 0x730, 1, 0x9d, 4),
        new(0x648, 0xf50, 0, 0xffff, 0xa),
        new(0x6c8, 0xd78, 1, 0xffff, 0xa),
        new(0x688, 0xc78, 2, 0xffff, 0xa),
        new(0xe8, 0x90, 0, 0x28, 0xe),
    };
    private static readonly byte[] kTagalong_IndoorOffsets = { 0, 3, 6, 7, 9, 10, 11, 12 };
    private static readonly byte[] kTagalong_OutdoorOffsets = { 0, 1, 4, 5 };
    private static readonly ushort[] kTagalong_IndoorRooms = { 0xf1, 0x61, 0x51, 2, 0xdb, 0xab, 0x22 };
    private static readonly ushort[] kTagalong_OutdoorRooms = { 3, 0x5e, 0 };

    private static readonly TagalongSprXY[] kTagalongDraw_SprXY = {
        new(-2, 0, 0, 0), new(-2, 0, 0, 0), new(-2, 0, 0, 0), new(-2, 0, 0, 0),
        new(-1, 0, 1, 0), new(-1, 0, 1, 0), new(-1, 0, 1, 0), new(-1, 0, 1, 0),
        new( 0, 0, 0, 0), new( 0, 0, 0, 0), new( 0, 0, 0, 0), new( 0, 0, 0, 0),
        new( 1, 0, 0, 0), new( 1, 0, 0, 0), new( 1, 0, 0, 0), new( 1, 0, 0, 0),
        new( 0, 0, 0, 0), new( 0, 0, 0, 0), new( 0,-3, 0, 0), new( 0, 3, 0, 0),
        new( 1, 0, 0, 0), new( 1, 0, 0, 0), new( 1,-3, 1, 0), new( 1, 3, 1, 0),
        new( 0, 0, 0, 0), new( 0, 0, 0, 0), new( 0, 0, 0, 0), new( 0, 0, 0, 0),
        new( 0, 0, 1, 0), new( 0, 0, 1, 0), new( 0, 0, 1, 0), new( 0, 0, 1, 0),
        new(-1, 0, 0, 0), new(-1, 0, 0, 0), new(-1, 0, 0, 0), new(-1, 0, 0, 0),
        new( 0, 0, 1, 0), new( 0, 0, 1, 0), new( 0, 0, 1, 0), new( 0, 0, 1, 0),
        new( 0, 0, 0, 0), new( 0, 0, 0, 0), new( 0, 0, 0, 0), new( 0, 0, 0, 0),
        new( 0, 0, 0, 0), new( 0, 0, 0, 0), new( 0, 0, 0, 0), new( 0, 0, 0, 0),
        new( 2, 0, 0, 0), new( 2, 0, 0, 0), new( 2,-1, 0, 0), new( 2, 1, 0, 0),
        new( 3, 0, 1, 0), new( 3, 0, 1, 0), new( 3,-1, 1, 0), new( 3, 1, 1, 0),
    };
    private static readonly TagalongDmaFlags[] kTagalongDmaAndFlags = {
        new(0x20, 0xc0, 0x00), new(0x00, 0xa0, 0x00), new(0x40, 0x60, 0x00), new(0x40, 0x60, 0x44),
        new(0x20, 0xc0, 0x04), new(0x00, 0xa0, 0x04), new(0x40, 0x80, 0x00), new(0x40, 0x80, 0x44),
        new(0x20, 0xe0, 0x00), new(0x00, 0xe0, 0x00), new(0x40, 0xe0, 0x00), new(0x40, 0xe0, 0x44),
        new(0x20, 0xe0, 0x04), new(0x00, 0xe0, 0x04), new(0x40, 0xe0, 0x04), new(0x40, 0xe0, 0x40),
    };
    private static readonly byte[] kTagalongDraw_Pals = { 0, 4, 4, 4, 4, 0, 7, 4, 4, 3, 4, 4, 4, 4 };
    private static readonly ushort[] kTagalongDraw_Offs = { 0, 0, 0x80, 0x80, 0x80, 0, 0, 0xc0, 0xc0, 0x100, 0x180, 0x180, 0x140, 0x140 };
    private static readonly byte[] kTagalongDraw_SprInfo0 = {
        0xd8, 0x24, 0xd8, 0x64, 0xd9, 0x24, 0xd9, 0x64, 0xda, 0x24, 0xda, 0x64,
        0xc8, 0x22, 0xc8, 0x62, 0xc9, 0x22, 0xc9, 0x62, 0xca, 0x22, 0xca, 0x62,
    };
    private static readonly ushort[] kTagalongDraw_SprOffs0 = { 0x170, 0xc0 };
    private static readonly ushort[] kTagalongDraw_SprOffs1 = { 0x1c0, 0x110 };

    public static bool Tagalong_IsFollowing()
    {
        byte main = main_module_index;
        byte sub = submodule_index;
        return flag_is_link_immobilized == 0 && sub != 10 &&
               !(main == 9 && sub == 0x23) &&
               !(main == 14 && (sub == 1 || sub == 2));
    }

    public static bool Follower_ValidateMessageFreedom()
    {
        byte ps = link_player_handler_state;
        if (ps != Player.kPlayerState_Ground && ps != Player.kPlayerState_Swimming && ps != Player.kPlayerState_StartDash)
            return false;
        byte t = (byte)(button_mask_b_y & 0x80 | link_unk_master_sword | link_item_in_hand |
                  link_position_mode | flag_is_ancilla_to_pick_up | flag_is_sprite_to_pick_up |
                  link_state_bits | link_grabbing_wall);
        return t == 0;
    }

    public static void Follower_MoveTowardsLink()
    {
        for (; ; )
        {
            int k = 9;
            int j = tagalong_var1;
            Set_ancilla_y_lo(k, Get_tagalong_y_lo(j));
            Set_ancilla_y_hi(k, Get_tagalong_y_hi(j));
            Set_ancilla_x_lo(k, Get_tagalong_x_lo(j));
            Set_ancilla_x_hi(k, Get_tagalong_x_hi(j));

            ProjectSpeedRet pt = Ancilla.Ancilla_ProjectSpeedTowardsPlayer(k, 24);
            Set_ancilla_x_vel(k, pt.x);
            Set_ancilla_y_vel(k, pt.y);
            Ancilla.Ancilla_MoveY(k);
            Ancilla.Ancilla_MoveX(k);

            ushort x = Ancilla.Ancilla_GetX(k);
            ushort y = Ancilla.Ancilla_GetY(k);
            if (Abs16((ushort)(x - link_x_coord)) < 2 && Abs16((ushort)(y - link_y_coord)) < 2)
                return;
            k = ++tagalong_var1;
            if (k == 18)
                return;
            Set_tagalong_y_lo(k, (byte)y);
            Set_tagalong_y_hi(k, (byte)(y >> 8));
            Set_tagalong_x_lo(k, (byte)x);
            Set_tagalong_x_hi(k, (byte)(x >> 8));
            Set_tagalong_layerbits(k, (byte)(kTagalongFlags[link_is_on_lower_level] >> 2 | 1));
        }
    }

    public static bool Follower_CheckBlindTrigger()
    {
        int k = tagalong_var2;
        ushort x = (ushort)(Get_tagalong_x_hi(k) << 8 | Get_tagalong_x_lo(k));
        ushort y = (ushort)(Get_tagalong_y_hi(k) << 8 | Get_tagalong_y_lo(k));
        ushort z = (ushort)(sbyte)Get_tagalong_z(k);
        y = (ushort)(y + z + 12);
        x = (ushort)(x + 8);
        return Abs16((ushort)(0x1568 - y)) < 24 && Abs16((ushort)(0x1980 - x)) < 24;
    }

    public static void Follower_Initialize()
    {
        Set_tagalong_y_lo(0, (byte)link_y_coord);
        Set_tagalong_y_hi(0, (byte)(link_y_coord >> 8));
        Set_tagalong_x_lo(0, (byte)link_x_coord);
        Set_tagalong_x_hi(0, (byte)(link_x_coord >> 8));
        Set_tagalong_layerbits(0, (byte)(kTagalongFlags[link_is_on_lower_level] >> 2 | (link_direction_facing >> 1)));
        timer_tagalong_reacquire = 64;
        tagalong_var2 = 0;
        tagalong_var1 = 0;
        tagalong_var3 = 0;
        tagalong_var4 = 0;
        link_speed_setting = 0;
        if (ParallelWorlds.Of123)
            link_player_handler_state = link_is_running = 0;   // (09:9F32, 07:FFCA)

        if ((enhanced_features0 & Features.kFeatures0_TurnWhileDashing) != 0)
        {
            link_player_handler_state = Player.kPlayerState_Ground;
            link_is_running = 0;
        }
    }

    public static void Sprite_BecomeFollower(int k)
    {
        tagalong_var5 = 0;
        int y = Sprite.Sprite_GetY(k) - 6;
        Set_tagalong_y_lo(0, (byte)y);
        Set_tagalong_y_hi(0, (byte)(y >> 8));
        int x = Sprite.Sprite_GetX(k) + 1;
        Set_tagalong_x_lo(0, (byte)x);
        Set_tagalong_x_hi(0, (byte)(x >> 8));
        Set_tagalong_layerbits(0, (byte)(kTagalongFlags[link_is_on_lower_level] >> 2 | 1));
        timer_tagalong_reacquire = 64;
        tagalong_var1 = 0;
        tagalong_var2 = 0;
        tagalong_var3 = 0;
        tagalong_var4 = 0;
        link_speed_setting = 0;
        tagalong_var5 = 0;
        follower_dropped = 0;
        Follower_MoveTowardsLink();
    }

    public static void Follower_Main()
    {
        if (follower_indicator == 0) return;
        if (follower_indicator == 0xe)
        {
            Follower_HandleTrigger();
            return;
        }
        int j = Util.FindInByteArray(kTagalong_Tab0, follower_indicator, 3);
        if (j >= 0 && submodule_index == 0 && !(j == 2 && (overworld_screen_index & 0x40) != 0) && Sign16((ushort)(--word_7E02CD)))
        {
            // port: the words also wait while a door's circle closes or opens (modules 15 and 16, or 15 just set by the door
            // Link took): shown there, the text leaves that module as the one to go on with, and the circle starts again
            // for ever (the original's fault). They come once Link plays again, in a room (7) or outside (9, 11).
            if (ParallelWorlds.On || !Follower_ValidateMessageFreedom() || GameHost.PortAdditions && main_module_index is not (7 or 9 or 11))
            {
                word_7E02CD = 0;
            }
            else
            {
                word_7E02CD = kTagalong_Tab1[j];
                dialogue_message_index = kTagalong_Msg[j];
                Misc.Main_ShowTextMessage();
            }
        }
        if (j != 0)
            Follower_NoTimedMessage();
    }

    public static void Follower_NoTimedMessage()
    {
        if (follower_dropped != 0)
        {
            Follower_NotFollowing();
            return;
        }

        if (follower_indicator == 12)
        {
            if (link_auxiliary_state != 0)
                goto label_a;
        }
        else if (follower_indicator == 13)
        {
            if (link_auxiliary_state == 2 || player_near_pit_state == 2)
                goto label_c;
        }
        else
        {
            goto label_a;
        }

        if (submodule_index != 0 || link_auxiliary_state == 1 || (link_state_bits & 0x80) != 0 ||
            tagalong_var5 != 0 || tagalong_var3 != 0 ||
            (sbyte)Get_tagalong_z(tagalong_var2) > 0 || (filtered_joypad_L & 0x80) == 0)
            goto label_a;

    label_c:
        if (follower_indicator == 13 && player_is_indoors == 0)
        {
            if (link_player_handler_state == Player.kPlayerState_Ether ||
                link_player_handler_state == Player.kPlayerState_Bombos ||
                link_player_handler_state == Player.kPlayerState_Quake)
                goto label_a;
            super_bomb_indicator_unk2 = 3;
            super_bomb_indicator_unk1 = 0xbb;
        }

        follower_dropped = 128;
        timer_tagalong_reacquire = 64;

        {
            int k = tagalong_var2;
            saved_tagalong_y = (ushort)(Get_tagalong_y_lo(k) | Get_tagalong_y_hi(k) << 8);
            saved_tagalong_x = (ushort)(Get_tagalong_x_lo(k) | Get_tagalong_x_hi(k) << 8);
            saved_tagalong_floor = link_is_on_lower_level;
            saved_tagalong_indoors = player_is_indoors;
        }
        Follower_NotFollowing();
        return;

    label_a:
        Follower_CheckGameMode();
    }

    public static void Follower_CheckGameMode()
    {
        if (Tagalong_IsFollowing() && (link_x_vel | link_y_vel) != 0)
        {
            int k = tagalong_var1 + 1;
            if (k == 20) k = 0;
            tagalong_var1 = (byte)k;
            byte z = (byte)link_z_coord;
            if (z >= 0xf0) z = 0;
            Set_tagalong_z(k, z);
            ushort y = (ushort)(link_y_coord - z);
            Set_tagalong_y_lo(k, (byte)y);
            Set_tagalong_y_hi(k, (byte)(y >> 8));
            ushort x = link_x_coord;
            Set_tagalong_x_lo(k, (byte)x);
            Set_tagalong_x_hi(k, (byte)(x >> 8));
            byte layerbits = (byte)(link_direction_facing >> 1 | kTagalongFlags[link_is_on_lower_level] >> 2);
            if (link_player_handler_state == Player.kPlayerState_Swimming)
            {
                layerbits |= 0x20;
            }
            else
            {
                if (link_player_handler_state == Player.kPlayerState_Hookshot && related_to_hookshot != 0)
                    layerbits |= 0x10;
                if (draw_water_ripples_or_grass != 0)
                    layerbits |= (byte)((draw_water_ripples_or_grass == 1) ? 0x80 : 0x40);
            }
            Set_tagalong_layerbits(k, layerbits);
        }

        switch (follower_indicator)
        {
            case 2: case 4:
                Follower_OldMan();
                return;
            case 3: case 11:
                Follower_OldManUnused();
                return;
            case 5: case 14:
                return; // assert(0) in C code - unknown Y
            default:
                Follower_BasicMover();
                return;
        }
    }

    public static void Follower_BasicMover()
    {
        int k;
        if (!Tagalong_IsFollowing())
        {
            Tagalong_Draw();
            return;
        }

        Follower_HandleTrigger();

        if (follower_indicator == 10 && link_auxiliary_state != 0 && countdown_for_blink != 0)
        {
            k = tagalong_var2 + 1 == 20 ? 0 : tagalong_var2 + 1;
            Kiki_SpawnHandler_B(k);
            follower_indicator = 0;
            return;
        }

        if (follower_indicator == 6 && RoomStore.Here == 0xac &&
            (Get_save_dung_info(101) & 0x100) != 0 && Follower_CheckBlindTrigger())
        {
            k = tagalong_var2;
            ushort x = (ushort)(Get_tagalong_x_lo(k) | Get_tagalong_x_hi(k) << 8);
            ushort y = (ushort)(Get_tagalong_y_lo(k) | Get_tagalong_y_hi(k) << 8);
            follower_indicator = 0;
            Blind_SpawnFromMaiden(x, y);
            g_ram[0x468]++; // BYTE(dung_flag_trapdoors_down)++
            g_ram[0x68E] = 0; // BYTE(dung_cur_door_pos) = 0
            g_ram[0x690] = 0; // BYTE(door_animation_step_indicator) = 0
            submodule_index = 5;
            music_control = 21;
            return;
        }

        if (tagalong_var3 == 0)
        {
            if (link_player_handler_state == Player.kPlayerState_Hookshot && related_to_hookshot != 0)
            {
                tagalong_var3 = 1;
                goto label_e;
            }
        }
        else
        {
            if (link_player_handler_state == Player.kPlayerState_Hookshot)
                goto label_e;
            if (tagalong_var7 != tagalong_var2)
                goto label_d;
            tagalong_var3 = 0;
        }

        k = tagalong_var2;
        if ((sbyte)Get_tagalong_z(k) > 0)
        {
            if (tagalong_var1 != k)
                goto label_d;
            Set_tagalong_z(k, 0);
            ushort y = link_y_coord, x = link_x_coord;
            Set_tagalong_y_lo(k, (byte)y);
            Set_tagalong_y_hi(k, (byte)(y >> 8));
            Set_tagalong_x_lo(k, (byte)x);
            Set_tagalong_x_hi(k, (byte)(x >> 8));
        }

        if ((link_x_vel | link_y_vel) != 0)
            goto label_e;
        goto skip_label_e;
    label_e:
        {
            byte t = (byte)(tagalong_var1 - 15);
            if (Sign8(t)) t = (byte)(t + 20);
            if (t == tagalong_var2)
                goto label_d;
        }
        goto skip_label_d;
    label_d:
        tagalong_var2 = (byte)((tagalong_var2 + 1 == 20) ? 0 : tagalong_var2 + 1);
    skip_label_d:
    skip_label_e:
        Tagalong_Draw();
    }

    public static void Follower_NotFollowing()
    {
        if (saved_tagalong_indoors != player_is_indoors) return;
        if (link_is_running == 0 && !Follower_CheckProximityToLink())
        {
            Follower_Initialize();
            saved_tagalong_indoors = player_is_indoors;
            if (follower_indicator == 13)
            {
                super_bomb_indicator_unk2 = 254;
                super_bomb_indicator_unk1 = 0;
            }
            follower_dropped = 0;
            Tagalong_Draw();
        }
        else
        {
            if (follower_indicator == 13 && player_is_indoors == 0 && super_bomb_indicator_unk2 == 0)
            {
                if (Ancilla.AncillaAdd_SuperBombExplosion(0x3a, 0) >= 0)
                {
                    follower_dropped = 0;
                    if ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0)
                    {
                        follower_indicator = 0;
                        return;
                    }
                }
                else
                {
                    super_bomb_indicator_unk1 = 1;
                }
            }
            Follower_DoLayers();
        }
    }

    public static void Follower_OldMan()
    {
        byte t;

        if (!Tagalong_IsFollowing())
        {
            Tagalong_Draw();
            return;
        }

        if (link_speed_setting != 4)
            link_speed_setting = 12;

        Follower_HandleTrigger();

        if (follower_indicator == 0)
        {
            return;
        }
        else if (follower_indicator == 4)
        {
            if ((sbyte)Get_tagalong_z(tagalong_var2) > 0 && tagalong_var1 != tagalong_var2)
            {
                tagalong_var2 = (byte)((tagalong_var2 + 1 >= 20) ? 0 : tagalong_var2 + 1);
                Tagalong_Draw();
                return;
            }
        }
        else
        {
            if ((link_auxiliary_state & 1) != 0 && link_player_handler_state == Player.kPlayerState_RecoilOther)
            {
                if (tagalong_var1 != tagalong_var2)
                    goto transform;
                // assert(0) in C - X undefined
            }

            if ((link_auxiliary_state & 2) != 0)
                goto transform;
            goto skip_transform;
        transform:
            follower_indicator = kTagalong_Tab4[follower_indicator];
            timer_tagalong_reacquire = 64;
            {
                int k = tagalong_var2;
                saved_tagalong_y = (ushort)(Get_tagalong_y_lo(k) | Get_tagalong_y_hi(k) << 8);
                saved_tagalong_x = (ushort)(Get_tagalong_x_lo(k) | Get_tagalong_x_hi(k) << 8);
                saved_tagalong_floor = link_is_on_lower_level;
            }
            Follower_OldManUnused();
            return;
        skip_transform:;
        }

        if ((link_x_vel | link_y_vel) != 0)
        {
            t = (byte)(tagalong_var1 - 20);
            if (Sign8(t)) t = (byte)(t + 20);
            if (t == tagalong_var2)
            {
                tagalong_var2 = (byte)((tagalong_var2 + 1 >= 20) ? 0 : tagalong_var2 + 1);
            }
        }
        else if ((frame_counter & 3) == 0 && tagalong_var1 != tagalong_var2)
        {
            t = (byte)(tagalong_var1 - 9);
            if (Sign8(t)) t = (byte)(t + 20);
            if (t != tagalong_var2)
            {
                tagalong_var2 = (byte)((tagalong_var2 + 1 >= 20) ? 0 : tagalong_var2 + 1);
            }
        }
        Tagalong_Draw();
    }

    public static void Follower_OldManUnused()
    {
        link_speed_setting = 16;
        if (link_is_running == 0 && link_auxiliary_state == 0 && link_player_handler_state != Player.kPlayerState_Swimming)
        {
            link_speed_setting = 0;
            if (link_player_handler_state != Player.kPlayerState_Hookshot && !Follower_CheckProximityToLink())
            {
                Follower_Initialize();
                follower_indicator = kTagalong_Tab5[follower_indicator];
                return;
            }
        }
        Follower_DoLayers();
    }

    public static void Follower_DoLayers()
    {
        oam_priority_value = (ushort)(kTagalongFlags[saved_tagalong_floor] << 8);
        byte a = (byte)((follower_indicator == 12 || follower_indicator == 13) ? 2 : 1);
        Follower_AnimateMovement_preserved(a, saved_tagalong_x, saved_tagalong_y);
    }

    public static bool Follower_CheckProximityToLink()
    {
        byte t = (byte)(timer_tagalong_reacquire - 1);
        timer_tagalong_reacquire = t;
        if (!Sign8(t))
            return true;
        timer_tagalong_reacquire = 0;
        if ((ushort)(saved_tagalong_y - 1) >= link_y_coord ||
            (ushort)(saved_tagalong_y + 19) < link_y_coord ||
            (ushort)(saved_tagalong_x - 1) >= link_x_coord ||
            (ushort)(saved_tagalong_x + 19) < link_x_coord)
            return true;
        return false;
    }

    public static void Follower_HandleTrigger()
    {
        if (submodule_index != 0)
            return;

        int tmiStart, tmiEnd;
        if (player_is_indoors != 0)
        {
            int j = FindInWordArrayLocal(kTagalong_IndoorRooms, (ushort)RoomStore.Here, 7);
            if (j < 0 || GameFaults.Corrected(GameFaults.FollowersTalkIndoors)) return;   // port: they keep silent (mods)
            tmiStart = kTagalong_IndoorOffsets[j];
            tmiEnd = kTagalong_IndoorOffsets[j + 1];
            int st = (tagalong_var2 + 1 >= 20) ? 0 : tagalong_var2 + 1;
            for (int idx = tmiStart; idx < tmiEnd; idx++)
            {
                var tmi = kTagalong_IndoorInfos[idx];
                if (tmi.tagalong == follower_indicator && Follower_CheckForTrigger(tmi))
                {
                    if ((tmi.bit & tagalong_event_flags) != 0) return;
                    tagalong_event_flags |= tmi.bit;
                    dialogue_message_index = tmi.msg;
                    if (tmi.msg == 0xffff)
                    {
                        if ((tmi.bit & 3) == 0) Kiki_RevertToSprite(st);
                        else if ((Get_save_ow_event_info((byte)overworld_screen_index) & 1) == 0) Kiki_SpawnHandler_A(st);
                        return;
                    }
                    if (tmi.msg == 0x9d) OldMan_RevertToSprite(st);
                    else if (tmi.msg == 0x28) follower_indicator = 0;
                    Misc.Main_ShowTextMessage();
                    return;
                }
            }
        }
        else
        {
            int j = FindInWordArrayLocal(kTagalong_OutdoorRooms, (ushort)overworld_screen_index, 3);
            if (j < 0) return;
            tmiStart = kTagalong_OutdoorOffsets[j];
            tmiEnd = kTagalong_OutdoorOffsets[j + 1];
            int st = (tagalong_var2 + 1 >= 20) ? 0 : tagalong_var2 + 1;
            for (int idx = tmiStart; idx < tmiEnd; idx++)
            {
                var tmi = kTagalong_OutdoorInfos[idx];
                if (tmi.tagalong == follower_indicator && Follower_CheckForTrigger(tmi))
                {
                    if ((tmi.bit & tagalong_event_flags) != 0) return;
                    tagalong_event_flags |= tmi.bit;
                    dialogue_message_index = tmi.msg;
                    if (tmi.msg == 0xffff)
                    {
                        if ((tmi.bit & 3) == 0) Kiki_RevertToSprite(st);
                        else if ((Get_save_ow_event_info((byte)overworld_screen_index) & 1) == 0) Kiki_SpawnHandler_A(st);
                        return;
                    }
                    if (tmi.msg == 0x9d) OldMan_RevertToSprite(st);
                    else if (tmi.msg == 0x28) follower_indicator = 0;
                    Misc.Main_ShowTextMessage();
                    return;
                }
            }
        }
    }

    private static int FindInWordArrayLocal(ushort[] array, ushort lookfor, int count)
    {
        for (int i = count - 1; i >= 0; i--)
            if (array[i] == lookfor)
                return i;
        return -1;
    }

    public static void Tagalong_Draw()
    {
        if (tagalong_var5 != 0)
            return;
        oam_priority_value = (ushort)(
            ((Get_tagalong_z(tagalong_var2) != 0 && player_is_indoors == 0) ? 0x20 :
            (submodule_index == 14) ? kTagalongFlags[link_is_on_lower_level] :
                                      (Get_tagalong_layerbits(tagalong_var2) & 0xc) << 2) << 8);
        int k = tagalong_var2;
        if (Sign8((byte)k)) k = 0;
        ushort x = (ushort)(Get_tagalong_x_lo(k) | Get_tagalong_x_hi(k) << 8);
        ushort y = (ushort)(Get_tagalong_y_lo(k) | Get_tagalong_y_hi(k) << 8);
        byte a = Get_tagalong_layerbits(k);
        Follower_AnimateMovement_preserved(a, x, y);
    }

    private static void SetOam_Follower(int oamAddr, int extAddr, ushort x, ushort y, byte charnum, byte flags, byte big)
    {
        g_ram[oamAddr] = (byte)x;
        // C: (x+0x80)<0x180 && (big |= x>>8&1, (y+0x10)<0x100) -- big only updated when the x test passes
        g_ram[oamAddr + 1] = (ushort)(x + 0x80) < 0x180 && ((big |= (byte)((x >> 8) & 1)) >= 0 && (ushort)(y + 0x10) < 0x100) ? (byte)y : (byte)0xf0;
        g_ram[oamAddr + 2] = charnum;
        g_ram[oamAddr + 3] = flags;
        g_ram[extAddr] = big;
    }

    public static void Follower_AnimateMovement_preserved(byte ain, ushort xin, ushort yin)
    {
        OamOwners.Begin();   // port: the OAM entries the follower writes are its (motion smoothing)
        OamOverflow.Begin(OamOwners.Follower);   // port
        Follower_AnimateMovement_preservedBody(ain, xin, yin);
        OamOverflow.End();   // port
        OamOwners.End(OamOwners.Follower);   // port
        OamOwners.FollowerAt(xin, yin);      // port
    }

    private static void Follower_AnimateMovement_preservedBody(byte ain, ushort xin, ushort yin)
    {
        byte yt = 0, av = 0;
        byte sc = 0;

        if (((ain >> 2) & 8) != 0 && (follower_indicator == 6 || follower_indicator == 1))
        {
            yt = 8;
            if ((Get_swimcoll_var7(0) | Get_swimcoll_var7(1)) != 0)
                av = (byte)((frame_counter >> 1) & 4);
            else
                av = (byte)((frame_counter >> 2) & 4);
        }
        else if (submodule_index == 8 || submodule_index == 14 || submodule_index == 16)
        {
            av = (byte)(link_is_running != 0 ? (frame_counter & 4) : ((frame_counter >> 1) & 4));
        }
        else if (follower_indicator == 11)
        {
            av = (byte)((frame_counter >> 1) & 4);
        }
        else if (((follower_indicator == 12 || follower_indicator == 13) && follower_dropped != 0) ||
                 flag_is_link_immobilized != 0 ||
                 submodule_index == 10 || (main_module_index == 9 && submodule_index == 0x23) ||
                 (main_module_index == 14 && (submodule_index == 1 || submodule_index == 2)) ||
                 (link_y_vel | link_x_vel) == 0)
        {
            av = sc = 4;
        }
        else
        {
            av = (byte)(link_is_running != 0 ? (frame_counter & 4) : ((frame_counter >> 1) & 4));
        }
        byte frame = (byte)((ain & 3) + av + yt);

        int spr_offs =
            (link_y_coord == yin && (ain & 3) == 0 || link_y_coord < yin) ?
                kTagalongDraw_SprOffs0[PlayerOam.SpriteSort] >> 2 :
                kTagalongDraw_SprOffs1[PlayerOam.SpriteSort] >> 2;
        oam_ext_cur_ptr = (ushort)(0xa20 + spr_offs);
        oam_cur_ptr = (ushort)(0x800 + spr_offs * 4);

        int oamBase = oam_cur_ptr;
        int extBase = oam_ext_cur_ptr;
        ushort scrolly = (ushort)(yin - BG2VOFS_copy2);
        ushort scrollx = (ushort)(xin - BG2HOFS_copy2);

        int skIdx = 0;
        if (follower_indicator == 1 || follower_indicator == 6 || (ain & 0x20) == 0)
        {
            if ((ain & 0xc0) == 0)
                goto skip_first_sprites;
            if ((ain & 0x80) != 0)
                goto incr;
            skIdx += 12;
            if (sc == 0)
                goto incr;
            byte_7E02D7 = 0;
            goto after_incr;
        }
    incr:
        if ((frame_counter & 7) == 0 && ++byte_7E02D7 == 3)
            byte_7E02D7 = 0;
    after_incr:;
        skIdx += byte_7E02D7 * 4;
        SetOam_Follower(oamBase, extBase, scrollx, (ushort)(scrolly + 16), kTagalongDraw_SprInfo0[skIdx], kTagalongDraw_SprInfo0[skIdx + 1], 0);
        SetOam_Follower(oamBase + 4, extBase + 1, (ushort)(scrollx + 8), (ushort)(scrolly + 16), kTagalongDraw_SprInfo0[skIdx + 2], kTagalongDraw_SprInfo0[skIdx + 3], 0);
        oamBase += 8;
        extBase += 2;

    skip_first_sprites:
        byte pal = kTagalongDraw_Pals[follower_indicator];
        if (pal == 7 && palette_swap_flag != 0)
            pal = 0;

        if (follower_indicator == 13)
        {
            if ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0 ? (super_bomb_indicator_unk2 <= 1) : (super_bomb_indicator_unk2 == 1))
                pal = (byte)(frame_counter & 7);
        }

        var sprd = kTagalongDraw_SprXY[frame + (kTagalongDraw_Offs[follower_indicator] >> 3)];
        var sprf = kTagalongDmaAndFlags[frame];

        if (follower_indicator != 12 && follower_indicator != 13)
        {
            SetOam_Follower(oamBase, extBase, (ushort)(scrollx + sprd.x1), (ushort)(scrolly + sprd.y1), 0x20,
                          (byte)((sprf.flags & 0xf0) | pal << 1 | (oam_priority_value >> 8)), 2);
            oamBase += 4;
            extBase += 1;
            g_ram[0xAE8] = sprf.dma6; // BYTE(dma_var6)
        }
        {
            SetOam_Follower(oamBase, extBase, (ushort)(scrollx + sprd.x2), (ushort)(scrolly + sprd.y2 + 8), 0x22,
                          (byte)(((sprf.flags & 0xf) << 4) | pal << 1 | (oam_priority_value >> 8)), 2);
            g_ram[0xAEA] = sprf.dma7; // BYTE(dma_var7)
        }
    }

    private static bool Follower_CheckForTrigger(TagalongMessageInfo info)
    {
        ushort x = (ushort)(link_x_coord + 12 - (info.x + 8));
        ushort y = (ushort)(link_y_coord + 12 - (info.y + 8));
        if (Sign16(x)) x = (ushort)(-(short)x);
        if (Sign16(y)) y = (ushort)(-(short)y);
        return x < 24 && y < 28;
    }

    public static void Follower_Disable()
    {
        if (follower_indicator == 9 || follower_indicator == 10)
            follower_indicator = 0;
    }

    public static void Blind_SpawnFromMaiden(ushort x, ushort y)
    {
        int k = 0;
        Set_sprite_state(k, 9);
        Set_sprite_type(k, 206);
        Sprite.Sprite_SetX(k, x);
        Sprite.Sprite_SetY(k, (ushort)(y - 16));
        Sprite.SpritePrep_LoadProperties(k);
        Set_sprite_delay_aux2(k, 192);
        Set_sprite_graphics(k, 21);
        Set_sprite_D(k, 2);
        Set_sprite_ignore_projectile(k, 2);
        dung_savegame_state_bits |= 0x2000;
        byte_7E0B69 = 0;
    }

    public static void Kiki_RevertToSprite(int k)
    {
        int j = Kiki_SpawnHandlerMonke(k);
        if (j >= 0) Set_sprite_subtype2(j, 1);
        follower_indicator = 0;
    }

    public static int Kiki_SpawnHandlerMonke(int k)
    {
        Sprite.SpriteSpawnInfo info;
        int j = Sprite.Sprite_SpawnDynamically(k, 0xb6, out info);
        if (j >= 0)
        {
            Set_sprite_head_dir(j, (byte)(Get_tagalong_layerbits(k) & 3));
            Set_sprite_D(j, (byte)(Get_tagalong_layerbits(k) & 3));
            int x = Get_tagalong_x_hi(k) << 8 | Get_tagalong_x_lo(k);
            int y = Get_tagalong_y_hi(k) << 8 | Get_tagalong_y_lo(k);
            Sprite.Sprite_SetX(j, (ushort)(x + 2));
            Sprite.Sprite_SetY(j, (ushort)(y + 2));
            Set_sprite_floor(j, link_is_on_lower_level);
            Set_sprite_ignore_projectile(j, 1);
            Set_sprite_floor(j, 2);
            link_speed_setting = 0;
        }
        return j;
    }

    public static void Kiki_SpawnHandler_A(int k)
    {
        int j = Kiki_SpawnHandlerMonke(k);
        if (j >= 0) Set_sprite_subtype2(j, 2);
    }

    public static void Kiki_SpawnHandler_B(int k)
    {
        int j = Kiki_SpawnHandlerMonke(k);
        if (j >= 0)
        {
            Set_sprite_z(j, 1);
            Set_sprite_z_vel(j, 16);
            Set_sprite_subtype2(j, 3);
        }
        follower_indicator = 0;
    }

    private static void OldMan_RevertToSprite(int k)  // 9ee938
    {
        int j = Sprite.Sprite_SpawnDynamically(k, 0xAD, out Sprite.SpriteSpawnInfo info);
        sprite_D[j] = sprite_head_dir[j] = (byte)(Get_tagalong_layerbits(k) & 3);
        Sprite.Sprite_SetY(j, (Get_tagalong_y_lo(k) | Get_tagalong_y_hi(k) << 8) + 2);
        Sprite.Sprite_SetX(j, (Get_tagalong_x_lo(k) | Get_tagalong_x_hi(k) << 8) + 2);
        sprite_floor[j] = link_is_on_lower_level;
        sprite_ignore_projectile[j] = 1;
        sprite_subtype2[j] = 1;
        SpriteMain.OldMan_EnableCutscene();
        follower_indicator = 0;
        link_speed_setting = 0;
    }
}
