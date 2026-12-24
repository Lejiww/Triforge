using System;

namespace Triforge.ZeldaGame;

using static Ram;
using static Misc;

/// <summary>dungeon.c: the rooms' tag routines (switches, kills, holes, water...).</summary>
public static partial class Dungeon
{
    // ========== Room tag routines ==========
    // C: dungeon.c:4280 - Room tag dispatch
    private static readonly Action<int>[] kDungTagroutines = {
        Dung_TagRoutine_0x00,
        RoomTag_NorthWestTrigger,
        Dung_TagRoutine_0x2A,
        Dung_TagRoutine_0x2B,
        Dung_TagRoutine_0x2C,
        Dung_TagRoutine_0x2D,
        Dung_TagRoutine_0x2E,
        Dung_TagRoutine_0x2F,
        Dung_TagRoutine_0x30,
        RoomTag_QuadrantTrigger,
        RoomTag_RoomTrigger,
        RoomTag_NorthWestTrigger,
        Dung_TagRoutine_0x2A,
        Dung_TagRoutine_0x2B,
        Dung_TagRoutine_0x2C,
        Dung_TagRoutine_0x2D,
        Dung_TagRoutine_0x2E,
        Dung_TagRoutine_0x2F,
        Dung_TagRoutine_0x30,
        RoomTag_QuadrantTrigger,
        RoomTag_RoomTrigger_BlockDoor,
        RoomTag_PrizeTriggerDoorDoor,
        RoomTag_SwitchTrigger_HoldDoor,
        RoomTag_SwitchTrigger_ToggleDoor,
        RoomTag_WaterOff,
        RoomTag_WaterOn,
        RoomTag_WaterGate,
        Dung_TagRoutine_0x1B,
        RoomTag_MovingWall_East,
        RoomTag_MovingWall_West,
        RoomTag_MovingWallTorchesCheck,
        RoomTag_MovingWallTorchesCheck,
        RoomTag_Switch_ExplodingWall,
        RoomTag_Holes0,
        RoomTag_ChestHoles0,
        Dung_TagRoutine_0x23,
        RoomTag_Holes2,
        RoomTag_GetHeartForPrize,
        RoomTag_KillRoomBlock,
        RoomTag_TriggerChest,
        RoomTag_PullSwitchExplodingWall,
        RoomTag_NorthWestTrigger,
        Dung_TagRoutine_0x2A,
        Dung_TagRoutine_0x2B,
        Dung_TagRoutine_0x2C,
        Dung_TagRoutine_0x2D,
        Dung_TagRoutine_0x2E,
        Dung_TagRoutine_0x2F,
        Dung_TagRoutine_0x30,
        RoomTag_QuadrantTrigger,
        RoomTag_RoomTrigger,
        RoomTag_TorchPuzzleDoor,
        Dung_TagRoutine_0x34,
        Dung_TagRoutine_0x35,
        Dung_TagRoutine_0x36,
        Dung_TagRoutine_0x37,
        RoomTag_Agahnim,
        Dung_TagRoutine_0x39,
        Dung_TagRoutine_0x3A,
        Dung_TagRoutine_0x3B,
        RoomTag_PushBlockForChest,
        RoomTag_GanonDoor,
        RoomTag_TorchPuzzleChest,
        RoomTag_RekillableBoss,
    };

    // WORD(dung_bg2_attr_table[p])
    private static ushort DungAttrWord(int p) => (ushort)(g_ram[0x12000 + p] | g_ram[0x12000 + p + 1] << 8);
    private static void SetDungAttrWord(int p, ushort v) { g_ram[0x12000 + p] = (byte)v; g_ram[0x12000 + p + 1] = (byte)(v >> 8); }
    // WORD(overworld_map_state)
    private static ushort overworld_map_state_word { get => BitConverter.ToUInt16(g_ram, 0x200); set => BitConverter.GetBytes(value).CopyTo(g_ram, 0x200); }

    public static void Dung_TagRoutine_0x00(int k)
    {
    }

    public static void RoomTag_NorthWestTrigger(int k)
    {
        if ((link_x_coord & 0x100) == 0 && (link_y_coord & 0x100) == 0)
            RoomTag_QuadrantTrigger(k);
    }

    public static void Dung_TagRoutine_0x2A(int k)
    {
        if ((link_x_coord & 0x100) != 0 && (link_y_coord & 0x100) == 0)
            RoomTag_QuadrantTrigger(k);
    }

    public static void Dung_TagRoutine_0x2B(int k)
    {
        if ((link_x_coord & 0x100) == 0 && (link_y_coord & 0x100) != 0)
            RoomTag_QuadrantTrigger(k);
    }

    public static void Dung_TagRoutine_0x2C(int k)
    {
        if ((link_x_coord & 0x100) != 0 && (link_y_coord & 0x100) != 0)
            RoomTag_QuadrantTrigger(k);
    }

    public static void Dung_TagRoutine_0x2D(int k)
    {
        if ((link_x_coord & 0x100) == 0)
            RoomTag_QuadrantTrigger(k);
    }

    public static void Dung_TagRoutine_0x2E(int k)
    {
        if ((link_x_coord & 0x100) != 0)
            RoomTag_QuadrantTrigger(k);
    }

    public static void Dung_TagRoutine_0x2F(int k)
    {
        if ((link_y_coord & 0x100) == 0)
            RoomTag_QuadrantTrigger(k);
    }

    public static void Dung_TagRoutine_0x30(int k)
    {
        if ((link_y_coord & 0x100) != 0)
            RoomTag_QuadrantTrigger(k);
    }

    public static void RoomTag_QuadrantTrigger(int k)
    {
        byte tag = Get_dung_hdr_tag(k);
        if (tag >= 0xb)
        {
            if (tag >= 0x29)
            {
                if (Sprite.Sprite_CheckIfScreenIsClear())
                    RoomTag_OperateChestReveal(k);
            }
            else
            {
                byte a = (byte)(dung_flag_movable_block_was_pushed ^ 1);
                if (a != (byte)dung_flag_trapdoors_down)
                {
                    g_ram[0x468] = a;  // BYTE(dung_flag_trapdoors_down)
                    sound_effect_2 = 37;
                    submodule_index = 5;
                    dung_cur_door_pos = 0;
                    door_animation_step_indicator = 0;
                }
            }
        }
        else
        {
            if (Sprite.Sprite_CheckIfScreenIsClear())
                Dung_TagRoutine_TrapdoorsUp();
        }
    }

    public static void Dung_TagRoutine_TrapdoorsUp()
    {
        if (dung_flag_trapdoors_down != 0)
        {
            dung_flag_trapdoors_down = 0;
            dung_cur_door_pos = 0;
            door_animation_step_indicator = 0;
            sound_effect_2 = 0x1b;
            OperateDoors();
        }
    }

    public static void RoomTag_RoomTrigger(int k)
    {
        if (Get_dung_hdr_tag(k) == 10)
        {
            if (Sprite.Sprite_CheckIfRoomIsClear())
                Dung_TagRoutine_TrapdoorsUp();
        }
        else
        {
            if (Sprite.Sprite_CheckIfRoomIsClear())
                RoomTag_OperateChestReveal(k);
        }
    }

    public static void RoomTag_RekillableBoss(int k)
    {
        if (Sprite.Sprite_CheckIfRoomIsClear())
        {
            flag_block_link_menu = 0;
            Set_dung_hdr_tag(1, 0);
        }
    }

    public static void RoomTag_RoomTrigger_BlockDoor(int k)
    {
        if (dung_flag_statechange_waterpuzzle != 0 && dung_flag_trapdoors_down != 0)
        {
            dung_flag_trapdoors_down = 0;
            dung_cur_door_pos = 0;
            door_animation_step_indicator = 0;
            submodule_index = 5;
        }
    }

    // Used for bosses
    public static void RoomTag_PrizeTriggerDoorDoor(int k)
    {
        int t = PrizeIsCrystal() ? link_has_crystals : link_which_pendants;
        if (PrizeHere() && (t & PrizeBit()) != 0)
        {
            dung_flag_trapdoors_down = 0;
            dung_cur_door_pos = 0;
            door_animation_step_indicator = 0;
            OperateDoors();
            Set_dung_hdr_tag(k, 0);
        }
    }

    public static void RoomTag_SwitchTrigger_HoldDoor(int k)
    {
        ushort i = unchecked((ushort)-2), v;
        byte tmp;
        for (;;)
        {
            i += 2;
            if (i == dung_index_of_torches_start)
                break;
            if (Get_dung_replacement_tile_state(i >> 1) == 5)
            {
                v = related_to_trapdoors_somehow;
                if (v != 0xffff)
                    goto shortcut;
                break;
            }
        }
        v = (ushort)((dung_flag_somaria_block_switch == 0 && dung_flag_statechange_waterpuzzle == 0 && !RoomTag_CheckForPressedSwitch(out tmp)) ? 1 : 0);
    shortcut:
        if (v != dung_flag_trapdoors_down)
        {
            dung_flag_trapdoors_down = v;
            dung_cur_door_pos = 0;
            door_animation_step_indicator = 0;
            if (v == 0)
                sound_effect_2 = 0x25;
            OperateDoors();
        }
    }

    public static void RoomTag_SwitchTrigger_ToggleDoor(int k)
    {
        byte attr;
        if (dung_door_switch_triggered == 0)
        {
            if (RoomTag_MaybeCheckShutters(out attr))
            {
                dung_cur_door_pos = 0;
                door_animation_step_indicator = 0;
                sound_effect_2 = 0x25;
                PushPressurePlate(attr);
                dung_flag_trapdoors_down ^= 1;
                dung_door_switch_triggered = 1;
            }
        }
        else
        {
            if (!RoomTag_MaybeCheckShutters(out attr))
                dung_door_switch_triggered = 0;
        }
    }

    public static void RoomTag_TorchPuzzleDoor(int k)
    {
        int j = 0;
        for (int i = 0; i < 16; i++)
            if ((Get_dung_object_tilemap_pos(i) & 0x8000) != 0)
                j++;
        int down = (j < 4) ? 1 : 0;
        if (down != dung_flag_trapdoors_down)
        {
            dung_flag_trapdoors_down = (ushort)down;
            dung_cur_door_pos = 0;
            door_animation_step_indicator = 0;
            sound_effect_2 = 0x1b;
            OperateDoors();
        }
    }

    public static void RoomTag_Switch_ExplodingWall(int k)
    {
        byte yv;
        if (!RoomTag_MaybeCheckShutters(out yv))
            return;

        Dung_TagRoutine_BlastWallStuff(k);
    }

    public static void RoomTag_PullSwitchExplodingWall(int k)
    {
        if (dung_flag_statechange_waterpuzzle == 0)
            return;
        Dung_TagRoutine_BlastWallStuff(k);
    }

    private static readonly byte[] kBlastWall_Tab0 = { 4, 6, 0, 0, 2 };
    private static readonly ushort[] kBlastWall_Tab1 = { 0, 0xa, 0, 0, 0x280 };
    public static void Dung_TagRoutine_BlastWallStuff(int k)
    {
        Set_dung_hdr_tag(k, 0);

        int j = -1;
        do
        {
            j++;
        } while ((Get_door_type_and_slot(j) & ~1) != 0x30);
        dung_unk_blast_walls_3 = (ushort)(j * 2);

        int i = (((link_y_coord >> 8) & 1) + 1) * 2;
        if ((Get_dung_door_direction(j) & 2) != 0)
            i = ((link_x_coord >> 8) & 1);

        Set_messaging_buf(0x1c / 2, kBlastWall_Tab0[i]);
        j = Get_dung_door_tilemap_address(j) + kBlastWall_Tab1[i];

        Set_messaging_buf(0x1a / 2, (ushort)((j & 0x7e) * 4 + dung_loade_bgoffs_h_copy));
        Set_messaging_buf(0x18 / 2, (ushort)(((j & 0x1f80) >> 4) + dung_loade_bgoffs_v_copy));
        sound_effect_2 = 27;
        g_ram[0x454] = 1;  // BYTE(dung_unk_blast_walls_2)
        Ancilla.AncillaAdd_BlastWall();
    }

    // Used for bosses
    private static readonly byte[] kBossFinishedFallingItem = { 0, 0, 1, 2, 0, 6, 6, 6, 6, 6, 3, 6, 6 };

    // Port: the prize of the dungeon Link is in, as mods set it (GameHost.Prize*) or the game's own.
    // (Outside the game's dungeons, 0xFF, the C reads past its table: no prize there.)
    public static bool PrizeIsCrystal()
    {
        int d = (cur_palace_index_x2 & 0xff) >> 1;
        return GameHost.World.PrizeCrystal != null && d < GameHost.World.PrizeCrystal.Length ? GameHost.World.PrizeCrystal[d] : savegame_is_darkworld != 0;
    }
    public static int PrizeBit()
    {
        int d = (cur_palace_index_x2 & 0xff) >> 1;
        if (GameHost.World.PrizeBit != null && d < GameHost.World.PrizeBit.Length)
            return GameHost.World.PrizeBit[d];
        return d < ZeldaRtl.kDungeonCrystalPendantBit.Length ? ZeldaRtl.kDungeonCrystalPendantBit[d] : 0;
    }
    // Port: the dungeon Link is in has a prize: the game's dungeons, a mod's one only when a mod gave it one.
    private static bool PrizeHere() =>
        !DungeonStore.IsMod(cur_palace_index_x2) || GameHost.World.PrizeBit is { } b && ((cur_palace_index_x2 & 0xff) >> 1) < b.Length && b[(cur_palace_index_x2 & 0xff) >> 1] != 0;
    // Port: a crystal rising where no maiden waits (a light world boss's room, mods' prizes): out as after a pendant.
    public static bool PrizeWithoutMaiden() => GameHost.World.PrizeCrystal != null && Array.IndexOf(kBossRooms, dungeon_room_index) < 4;

    public static void RoomTag_GetHeartForPrize(int k)
    {
        if ((dung_savegame_state_bits & 0x8000) == 0)
            return;
        int t = PrizeIsCrystal() ? link_has_crystals : link_which_pendants;
        if (PrizeHere() && (t & PrizeBit()) == 0)
        {
            byte_7E04C2 = 128;
            int d = (cur_palace_index_x2 & 0xff) >> 1;
            if (Sprite.Ancilla_SpawnFallingPrize(GameHost.World.PrizeFalling != null ? GameHost.World.PrizeFalling[d] : kBossFinishedFallingItem[d]) < 0)
                return; // Zelda bugfix. Price won't spawn if we're out of ancillas
        }
        Set_dung_hdr_tag(k, 0);
    }

    public static void RoomTag_Agahnim(int k)
    {
        if (GameHost.World.BirdComes((Get_save_ow_event_info(0x5b) & 0x20) == 0) && (dung_savegame_state_bits & 0x8000) != 0)
        {
            LoadGfx.Palette_RevertTranslucencySwap();
            Set_dung_hdr_tag(0, 0);
            PrepareDungeonExitFromBossFight();
        }
    }

    public static void RoomTag_GanonDoor(int tagidx)
    {
        for (int k = 15; k >= 0; k--)
        {
            if (Get_sprite_state(k) == 4 || (Get_sprite_flags4(k) & 64) == 0 && Get_sprite_state(k) != 0)
                return;
        }
        if (link_player_handler_state != Player.kPlayerState_FallingIntoHole)
        {
            flag_is_link_immobilized = 26;
            submodule_index = 26;
            subsubmodule_index = 0;
            Set_dung_hdr_tag(0, 0);
            link_force_hold_sword_up = 1;
            button_mask_b_y = 0;
            button_b_frames = 0;
            R16 = (ushort)(VersionTables.Byte("kRoomTag_GanonDoor_DelayHigh", 3) << 8 | 0x64);
        }
    }

    public static void RoomTag_KillRoomBlock(int k)
    {
        if ((link_x_coord & 0x100) != 0 && (link_y_coord & 0x100) != 0)
        {
            if (Sprite.Sprite_CheckIfScreenIsClear())
            {
                sound_effect_2 = 0x1b;
                Set_dung_hdr_tag(k, 0);
            }
        }
    }

    public static void RoomTag_PushBlockForChest(int k)
    {
        if (nmi_load_bg_from_vram == 0 && dung_flag_movable_block_was_pushed != 0)
            RoomTag_OperateChestReveal(k);
    }

    public static void RoomTag_TriggerChest(int k)
    {
        byte attr;
        if (countdown_for_blink == 0 && RoomTag_MaybeCheckShutters(out attr))
            RoomTag_OperateChestReveal(k);
    }

    public static void RoomTag_OperateChestReveal(int k)
    {
        Set_dung_hdr_tag(k, 0);
        vram_upload_offset = 0;
        overworld_map_state_word = 0;
        ushort attr = 0x5858;
        do
        {
            int pos = (Get_dung_chest_locations(overworld_map_state_word >> 1) >> 1) & 0x1fff;

            attr = ChestAttr(overworld_map_state_word >> 1);   // port: more than 6 chests in a mod's room
            SetDungAttrWord(pos + XY(0, 0), attr);
            SetDungAttrWord(pos + XY(0, 1), attr);
            attr += 0x101;

            ushort src0 = SrcPtrRead(0x149c, 0), src1 = SrcPtrRead(0x149c, 1), src2 = SrcPtrRead(0x149c, 2), src3 = SrcPtrRead(0x149c, 3);
            Set_dung_bg2(pos + XY(0, 0), src0);
            Set_dung_bg2(pos + XY(0, 1), src1);
            Set_dung_bg2(pos + XY(1, 0), src2);
            Set_dung_bg2(pos + XY(1, 1), src3);

            ushort yy = overworld_map_state_word;

            int dst = vram_upload_offset >> 1;
            Set_vram_upload_data(dst + 0, RoomTag_BuildChestStripes((ushort)(XY(0, 0) * 2), yy));
            Set_vram_upload_data(dst + 3, RoomTag_BuildChestStripes((ushort)(XY(0, 1) * 2), yy));
            Set_vram_upload_data(dst + 6, RoomTag_BuildChestStripes((ushort)(XY(1, 0) * 2), yy));
            Set_vram_upload_data(dst + 9, RoomTag_BuildChestStripes((ushort)(XY(1, 1) * 2), yy));

            Set_vram_upload_data(dst + 2, src0);
            Set_vram_upload_data(dst + 5, src1);
            Set_vram_upload_data(dst + 8, src2);
            Set_vram_upload_data(dst + 11, src3);

            Set_vram_upload_data(dst + 1, 0x100);
            Set_vram_upload_data(dst + 4, 0x100);
            Set_vram_upload_data(dst + 7, 0x100);
            Set_vram_upload_data(dst + 10, 0x100);

            Set_vram_upload_data(dst + 12, 0xffff);

            vram_upload_offset += 24;
            overworld_map_state_word += 2;
        } while (overworld_map_state_word != dung_num_chests_x2);
        overworld_map_state_word = 0;
        sound_effect_2 = 26;
        nmi_load_bg_from_vram = 1;
    }

    public static void RoomTag_TorchPuzzleChest(int k)
    {
        int j = 0;
        for (int i = 0; i < 16; i++)
            if ((Get_dung_object_tilemap_pos(i) & 0x8000) != 0)
                j++;
        if (j >= 4)
            RoomTag_OperateChestReveal(k);
    }

    private static readonly short[] kMovingWall_Tab1 = { -63, -127, -191, -255, -71, -135, -199, -263 };
    public static void RoomTag_MovingWall_East(int k)
    {
        if (dung_floor_move_flags == 0)
        {
            RoomTag_MovingWallTorchesCheck(k);
            dung_floor_x_vel = 0;
        }
        else
        {
            flag_unk1 = 1;
            RoomTag_MovingWallShakeItUp(k);
            dung_floor_x_vel = (ushort)MovingWall_MoveALittle();
        }
        dung_floor_x_offs -= dung_floor_x_vel;
        BG1HOFS_copy2 = (ushort)(BG2HOFS_copy2 + dung_floor_x_offs);

        if (dung_floor_x_vel != 0)
        {
            if (dung_floor_x_offs < (ushort)kMovingWall_Tab1[moving_wall_var2 >> 1] &&
                dung_floor_x_offs < (ushort)kMovingWall_Tab1[RoomTag_AdvanceGiganticWall(k) >> 1])
            {
                sound_effect_2 = 0x1b;
                sound_effect_ambient = 5;
                Set_dung_hdr_tag(k, 0);
                flag_is_link_immobilized = 0;
                flag_unk1 = 0;
                bg1_x_offset = bg1_y_offset = 0;
            }
            nmi_subroutine_index = 5;
            nmi_load_target_addr = (ushort)((moving_wall_var1 - ((-dung_floor_x_offs & 0x1f8) >> 3)) & 0x141f);
        }
    }

    public static void RoomTag_MovingWallShakeItUp(int k)
    {
        int i = frame_counter & 1;
        bg1_x_offset = (ushort)(i != 0 ? -1 : 1);
        bg1_y_offset = (ushort)-bg1_x_offset;
        if (Get_dung_hdr_tag(k) == 0)
            bg1_x_offset = bg1_y_offset = 0;
    }

    private static readonly ushort[] kMovingWall_Tab0 = { 0x42, 0x82, 0xc2, 0x102, 0x4a, 0x8a, 0xca, 0x10a };
    public static void RoomTag_MovingWall_West(int k)
    {
        if (dung_floor_move_flags == 0)
        {
            RoomTag_MovingWallTorchesCheck(k);
            dung_floor_x_vel = 0;
        }
        else
        {
            flag_unk1 = 1;
            RoomTag_MovingWallShakeItUp(k);
            dung_floor_x_vel = (ushort)MovingWall_MoveALittle();
        }
        dung_floor_x_offs += dung_floor_x_vel;
        BG1HOFS_copy2 = (ushort)(BG2HOFS_copy2 + dung_floor_x_offs);
        if (dung_floor_x_vel != 0)
        {
            if (dung_floor_x_offs >= kMovingWall_Tab0[moving_wall_var2 >> 1] &&
                dung_floor_x_offs >= kMovingWall_Tab0[RoomTag_AdvanceGiganticWall(k) >> 1])
            {
                sound_effect_2 = 0x1b;
                sound_effect_ambient = 5;
                Set_dung_hdr_tag(k, 0);
                flag_is_link_immobilized = 0;
                flag_unk1 = 0;
                bg1_x_offset = bg1_y_offset = 0;
            }
            nmi_subroutine_index = 5;
            nmi_load_target_addr = (ushort)(moving_wall_var1 + ((dung_floor_x_offs & 0x1f8) >> 3));
            if ((nmi_load_target_addr & 0x1020) != 0)
                nmi_load_target_addr = (ushort)((nmi_load_target_addr & 0x1020) ^ 0x420);
        }
    }

    public static void RoomTag_MovingWallTorchesCheck(int k)
    {
        if (dung_flag_statechange_waterpuzzle == 0)
        {
            int count = 0;
            for (int i = 0; i < 16; i++)
                count += (Get_dung_object_tilemap_pos(i) & 0x8000) != 0 ? 1 : 0;
            if (count < 4)
                return;
        }
        dung_floor_move_flags++;
        g_ram[0x642] = 0; g_ram[0x643] = 0;  // WORD(dung_flag_statechange_waterpuzzle) = 0
        dung_savegame_state_bits |= (ushort)(0x1000 >> k);
        sound_effect_ambient = 7;
        flag_is_link_immobilized = 1;
        flag_unk1 = 1;
    }

    public static int MovingWall_MoveALittle()
    {
        int t = Get_dung_some_subpixel(1) + VersionTables.Byte("kMovingWall_Speed", 0x22);
        Set_dung_some_subpixel(1, (byte)t);
        return t >> 8;
    }

    public static int RoomTag_AdvanceGiganticWall(int k)
    {
        int i = moving_wall_var2;
        if (Get_dung_hdr_tag(k) < 0x20)
        {
            dung_hdr_collision = 0;
            TM_copy = 0x16;
            i += 8;
        }
        return i;
    }

    public static void RoomTag_WaterOff(int k)
    {
        if (dung_flag_statechange_waterpuzzle != 0)
        {
            W12SEL_copy = 3;
            W34SEL_copy = 0;
            WOBJSEL_copy = 0;
            TMW_copy = 22;
            TSW_copy = 1;
            turn_on_off_water_ctr = 1;
            LoadGfx.AdjustWaterHDMAWindow();
            submodule_index = 11;
            palette_filter_countdown = 0;
            darkening_or_lightening_screen = 0;
            mosaic_target_level = 31;
            flag_update_cgram_in_nmi++;
            Set_dung_hdr_tag(1, 0);
            dung_savegame_state_bits |= 0x800;
            dung_flag_statechange_waterpuzzle = 0;
            int dsto = ((water_hdma_var1 & 0x1ff) - 0x10) << 3 | ((water_hdma_var0 & 0x1ff) - 0x10) >> 3;
            DrawWaterThing(dsto, 0x1438);
            Misc.Dungeon_PrepOverlayDma_nextPrep(0, (ushort)(dsto * 2));
            sound_effect_2 = 0x1b;
            sound_effect_1 = 0x2e;
            nmi_copy_packets_flag = 1;
        }
    }

    public static void RoomTag_WaterOn(int k)
    {
        if (dung_flag_statechange_waterpuzzle != 0)
        {
            sound_effect_2 = 0x1b;
            sound_effect_1 = 0x2f;
            submodule_index = 12;
            subsubmodule_index = 0;
            g_ram[0x424] = 1;  // BYTE(dung_floor_y_offs)
            Set_dung_hdr_tag(1, 0);
            dung_savegame_state_bits |= 0x800;
            dung_flag_statechange_waterpuzzle = 0;
            dung_cur_quadrant_upload = 0;
        }
    }

    public static void RoomTag_WaterGate(int k)
    {
        if ((dung_savegame_state_bits & 0x800) != 0 || dung_flag_statechange_waterpuzzle == 0)
            return;
        submodule_index = 13;
        subsubmodule_index = 0;
        Set_dung_hdr_tag(1, 0);
        dung_savegame_state_bits |= 0x800;
        dung_flag_statechange_waterpuzzle = 0;
        g_ram[0x684] = 0;  // BYTE(water_hdma_var2)
        g_ram[0x67A] = 0;  // BYTE(spotlight_var4)
        W12SEL_copy = 3;
        W34SEL_copy = 0;
        WOBJSEL_copy = 0;
        TMW_copy = 0x16;
        TSW_copy = 1;
        CGWSEL_copy = 2;
        CGADSUB_copy = 0x62;
        Set_save_ow_event_info(0x3b, (byte)(Get_save_ow_event_info(0x3b) | 32));
        Set_save_ow_event_info(0x7b, (byte)(Get_save_ow_event_info(0x7b) | 32));
        Set_save_dung_info(0x28, (ushort)(Get_save_dung_info(0x28) | 0x100));
        RoomTag_OperateWaterFlooring();
        water_hdma_var0 = (ushort)(((watergate_pos & 0x7e) << 2) + (dung_draw_width_indicator * 16 + dung_loade_bgoffs_h_copy + 40));
        word_7E0678 = spotlight_y_upper = (ushort)((watergate_pos & 0x1f80) >> 4);
        water_hdma_var1 = (ushort)(word_7E0678 + dung_loade_bgoffs_v_copy);
        water_hdma_var3 = 0;
        sound_effect_2 = 0x1b;
        sound_effect_1 = 0x2f;
    }

    public static void Dung_TagRoutine_0x1B(int k)
    {
        // empty
    }

    public static void RoomTag_Holes0(int k) { Dung_TagRoutine_Func2(1); }
    public static void Dung_TagRoutine_0x23(int k) { Dung_TagRoutine_Func2(3); }
    public static void Dung_TagRoutine_0x34(int k) { Dung_TagRoutine_Func2(6); }
    public static void Dung_TagRoutine_0x35(int k) { Dung_TagRoutine_Func2(8); }
    public static void Dung_TagRoutine_0x36(int k) { Dung_TagRoutine_Func2(10); }
    public static void Dung_TagRoutine_0x37(int k) { Dung_TagRoutine_Func2(12); }
    public static void Dung_TagRoutine_0x39(int k) { Dung_TagRoutine_Func2(14); }
    public static void Dung_TagRoutine_0x3A(int k) { Dung_TagRoutine_Func2(16); }

    public static void Dung_TagRoutine_Func2(byte av)
    {
        byte yv;
        if (dung_overlay_to_load == 0)
            dung_overlay_to_load = av;

        if (RoomTag_CheckForPressedSwitch(out yv) && (av += yv) != dung_overlay_to_load)
        {
            dung_overlay_to_load = av;
            dung_load_ptr_offs = 0;
            subsubmodule_index = 0;
            sound_effect_2 = 27;
            submodule_index = 3;
            byte_7E04BC ^= 1;
            Dungeon_RestoreStarTileChr();
        }
    }

    public static void RoomTag_ChestHoles0(int k) { Dung_TagRoutine_0x22_0x3B(k, 0x0); }
    public static void Dung_TagRoutine_0x3B(int k) { Dung_TagRoutine_0x22_0x3B(k, 0x12); }

    public static void RoomTag_Holes2(int k)
    {
        byte yv;

        if (!RoomTag_CheckForPressedSwitch(out yv))
            return;

        Set_dung_hdr_tag(k, 0);
        dung_overlay_to_load = 5;
        dung_load_ptr_offs = 0;
        subsubmodule_index = 0;
        sound_effect_2 = 0x1b;
        submodule_index = 3;
    }

    public static bool RoomTag_MaybeCheckShutters(out byte attr_out)
    {
        attr_out = 0;
        int p, t;
        word_7E04B6 = 0;
        if (flag_is_link_immobilized != 0 || link_auxiliary_state != 0)
            return false;
        if (DungBigRoom.Active)
        {
            // port: a mod's big room: the tiles under Link's feet may be in two parts (world places)
            if (!DungBigRoom.FloorSwitchUnderLink(0x2323, 0x2424, -1, out t, out p))
                return false;
            attr_out = (byte)t;
            word_7E04B6 = (ushort)p;
            return true;
        }
        p = RoomTag_GetTilemapCoords();
        t = DungAttrWord(p);
        if (t == 0x2323 || t == 0x2424)
            goto done;
        t = DungAttrWord(p += 64);
        if (t == 0x2323 || t == 0x2424)
            goto done;
        t = DungAttrWord(p -= 63);
        if (t == 0x2323 || t == 0x2424)
            goto done;
        t = DungAttrWord(p += 64);
        if (t == 0x2323 || t == 0x2424)
            goto done;
        return false;
    done:
        if (t != DungAttrWord(p + 64))
            return false;
        attr_out = (byte)t;
        word_7E04B6 = (ushort)p;
        return true;
    }

    public static int RoomTag_GetTilemapCoords()
    {
        return ((link_x_coord - 1) & 0x1f8) >> 3 | ((link_y_coord + 14) & 0x1f8) << 3 | (link_is_on_lower_level != 0 ? 0x1000 : 0);
    }

    public static bool RoomTag_CheckForPressedSwitch(out byte y_out)
    {
        y_out = 0;
        int p, t;
        word_7E04B6 = 0;
        if (flag_is_link_immobilized != 0 || link_auxiliary_state != 0)
            return false;
        if (DungBigRoom.Active)
        {
            // port: a mod's big room: the tiles under Link's feet may be in two parts (world places)
            if (!DungBigRoom.FloorSwitchUnderLink(0x2323, 0x3a3a, 0x3b3b, out t, out p))
                return false;
            y_out = (byte)(t == 0x3b3b ? 1 : 0);
            word_7E04B6 = (ushort)p;
            return true;
        }
        p = RoomTag_GetTilemapCoords();
        t = DungAttrWord(p);
        if (t == 0x2323 || t == 0x3a3a || t == 0x3b3b)
            goto done;
        t = DungAttrWord(p += 64);
        if (t == 0x2323 || t == 0x3a3a || t == 0x3b3b)
            goto done;
        t = DungAttrWord(p -= 63);
        if (t == 0x2323 || t == 0x3a3a || t == 0x3b3b)
            goto done;
        t = DungAttrWord(p += 64);
        if (t == 0x2323 || t == 0x3a3a || t == 0x3b3b)
            goto done;
        return false;
    done:
        if (t != DungAttrWord(p + 64))
            return false;
        y_out = (byte)(t == 0x3b3b ? 1 : 0);
        word_7E04B6 = (ushort)p;
        return true;
    }

    // The trap doors move, over anything the dungeon was doing (port: not with GameFaults.DoorsBreakIn).
    private static void OperateDoors()
    {
        if (submodule_index == 0 || !GameFaults.Corrected(GameFaults.DoorsBreakIn))
            submodule_index = 5;
    }

    public static void Dungeon_HandleRoomTags()
    {
        if (flag_skip_call_tag_routines == 0)
        {
            Dungeon_DetectStaircase();
            if ((Features.enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0 && submodule_index != 0)
                return;
            g_ram[14] = 0;
            kDungTagroutines[Get_dung_hdr_tag(0)](0);
            g_ram[14] = 1;
            kDungTagroutines[Get_dung_hdr_tag(1)](1);
        }
        flag_skip_call_tag_routines = 0;
    }

    /// <summary>
    /// Port: Dungeon_HandleRoomTags' routines for a part of a mod's big room other than the one Link's code uses
    /// (DungBigRoom.RunOtherParts): the tags testing which quarter of the room Link is in (NorthWestTrigger,
    /// 0x2A-0x30) only when Link is in that part.
    /// </summary>
    internal static void BigRoom_RunTags(bool linkInPart)
    {
        for (int k = 0; k < 2; k++)
        {
            int tag = Get_dung_hdr_tag(k);
            if (!linkInPart && (tag >= 1 && tag <= 8 || tag >= 11 && tag <= 18 || tag >= 41 && tag <= 48))
                continue;
            g_ram[14] = (byte)k;
            kDungTagroutines[tag](k);
        }
    }

    // C: dungeon.c:4302 - Full staircase detection (56 lines)
    private static readonly sbyte[] kBuggyLookup = { 7, 24, 8, 8, 0, 0, -1, 17 };
    public static void Dungeon_DetectStaircase()
    {
        int k = link_direction & 12;
        if (k == 0) return;

        int pos = ((link_y_coord + kBuggyLookup[k >> 1]) & 0x1f8) << 3;
        pos |= (link_x_coord & 0x1f8) >> 3;
        pos |= (link_is_on_lower_level != 0 ? 0x1000 : 0);

        byte at = Get_dung_bg2_attr_table((ushort)(pos + (k == 4 ? 0x80 : 0)));
        if (at != 0x26 && at != 0x38 && at != 0x39 && at != 0x5e && at != 0x5f) return;

        byte attr2 = Get_dung_bg2_attr_table((ushort)(pos + XY(0, 1)));
        if ((attr2 & 0xf8) != 0x30) return;

        if ((link_state_bits & 0x80) != 0) { link_y_coord = link_y_coord_prev; return; }
        if (DungBigRoom.GlideBeforeExit())
            return;   // port: a mod's big room: the view first glides inside the part Link leaves from

        which_staircase_index = attr2;
        which_staircase_index_PADDING = (byte)(pos >> 8);
        dungeon_room_index_prev = dungeon_room_index;
        Dungeon_FlagRoomData_Quadrants();

        if (at == 0x38 || at == 0x39)
        {
            staircase_var1 = 0x20;
            if (at == 0x38) Dungeon_StartInterRoomTrans_Up();
            else Dungeon_StartInterRoomTrans_Down();
        }

        int j = which_staircase_index & 3;
        g_ram[0xA0] = Get_dung_hdr_travel_destinations(j + 1);
        if (RoomStore.CurTravelHi[j + 1] >= 0) g_ram[0xA1] = (byte)RoomStore.CurTravelHi[j + 1];   // port: a mod's stairs to another bank
        cur_staircase_plane = Get_dung_hdr_staircase_plane(j);
        byte_7E0492 = (byte)((link_is_on_lower_level != 0 || link_is_on_lower_level_mirror != 0) ? 2 : 0);
        subsubmodule_index = 0;
        bitmask_of_dragstate = 0;
        link_delay_timer_spin_attack = 0;
        button_mask_b_y = 0; button_b_frames = 0;
        link_cant_change_direction &= unchecked((byte)~1);
        if (at == 0x26) { submodule_index = 6; sound_effect_1 = (byte)(cur_staircase_plane < 0x34 ? 22 : 24); }
        else if (at == 0x38 || at == 0x39) { submodule_index = (byte)(at == 0x38 ? 18 : 19); link_timer_push_get_tired = 7; }
        else { UsedForStraightInterRoomStaircase(); submodule_index = 14; }
    }

    private static readonly short[] kDungLinkOffs1X = { 0, 0, -1, 17 };
    private static readonly short[] kDungLinkOffs1Y = { 7, 24, 8, 8 };
    private static readonly ushort[] kDungLinkOffs1Pos = { 0x2, 0x2, 0x80, 0x80 };
    private static readonly byte[] kOpenDoorPanning = { 0x0, 0x0, 0x80, 0x40 };
    private static readonly ushort[] kSrcTiles1 = { 0x7ea, 0x80a, 0x80a, 0x82a };
    public static void Dungeon_ProcessTorchesAndDoors()
    {
        if ((frame_counter & 3) == 0 && flag_custom_spell_anim_active == 0)
        {
            for (int i = 0; i != 16; i++)
            {
                if (Get_dung_torch_timers(i) != 0)
                {
                    Set_dung_torch_timers(i, (byte)(Get_dung_torch_timers(i) - 1));
                    if (Get_dung_torch_timers(i) == 0)
                    {
                        byte_7E0333 = (byte)(0xc0 + i);
                        Dungeon_ExtinguishTorch();
                    }
                }
            }
        }

        if (flag_is_link_immobilized == 0)
        {
            int dir = link_direction_facing >> 1;
            int pos = ((link_y_coord + kDungLinkOffs1Y[dir]) & 0x1f8) << 3;
            pos |= ((link_x_coord + kDungLinkOffs1X[dir]) & 0x1f8) >> 3;
            pos |= (link_is_on_lower_level != 0 ? 0x1000 : 0);

            if ((Get_dung_bg2_attr_table(pos) & 0xf0) == 0xf0 ||
                (Get_dung_bg2_attr_table(pos += kDungLinkOffs1Pos[dir]) & 0xf0) == 0xf0)
            {
                int k = DoorSlotAt(pos, Get_dung_bg2_attr_table(pos));
                dung_which_key_x2 = (ushort)(2 * k);

                if ((Get_dung_door_direction(k) & 3) != dir)
                    goto not_openable;

                byte door_type = (byte)(Get_door_type_and_slot(k) & 0xfe);
                bool has_key_for_door = false;
                if (door_type == kDoorType_BreakableWall)
                {
                    if (link_is_running != 0 && link_dash_ctr < 63 && !Player.BonksInVain)
                    {
                        dung_cur_door_pos = (ushort)pos;

                        int db = Ancilla.AncillaAdd_DoorDebris();
                        if (db >= 0)
                        {
                            Set_door_debris_direction(db, (byte)(Get_dung_door_direction(k) & 3));
                            Set_door_debris_x(db, (ushort)(dung_loade_bgoffs_h_copy + (Get_dung_door_tilemap_address(k) & 0x7e) * 4));
                            Set_door_debris_y(db, (ushort)(dung_loade_bgoffs_v_copy + ((Get_dung_door_tilemap_address(k) & 0x1f80) >> 4)));
                        }
                        sound_effect_2 = 27;
                        submodule_index = 9;
                        Player.Sprite_RepelDash();
                        return;
                    }
                }
                else if (door_type == kDoorType_1E)
                {
                    door_animation_step_indicator = 0;
                    dung_cur_door_pos = (ushort)pos;
                    if (HasBigKey())
                        has_key_for_door = true;
                    else if (big_key_door_message_triggered == 0)
                    {
                        big_key_door_message_triggered = 1;
                        dialogue_message_index = 0x7a;
                        Misc.Main_ShowTextMessage();
                    }
                }
                else if (door_type >= kDoorType_SmallKeyDoor && door_type < 0x2c && door_type != 0x2a && link_num_keys != 0)
                {
                    link_num_keys -= 1;
                    has_key_for_door = true;
                }
                if (has_key_for_door)
                {
                    door_animation_step_indicator = 0;
                    dung_cur_door_pos = (ushort)pos;
                    submodule_index = 4;
                    sound_effect_2 = (byte)(20 | kOpenDoorPanning[Get_dung_door_direction(k) & 3]);
                    return;
                }
                goto after_door;
            }
        not_openable:
            big_key_door_message_triggered = 0;
        after_door:;
        }

        if ((invisible_door_dir_and_index_x2 & 0x80) == 0 && is_standing_in_doorway == 0 && (link_x_coord >> 8) == 0xc)
        {
            byte dir = (byte)invisible_door_dir_and_index_x2;
            int j = (invisible_door_dir_and_index_x2 >> 8) >> 1;
            bool open = dir != link_direction_facing && (dir ^ 2) == link_direction_facing;
            if (open != DoorInclOpen(DoorBit(j, j)))
            {
                if (open) SetDoorIncl(DoorBit(j, j)); else ClearDoorIncl(DoorBit(j, j));
                DrawEyeWatchDoor(j);
                Misc.Dungeon_PrepOverlayDma_nextPrep(0, Get_dung_door_tilemap_address(j));
                Dungeon_LoadToggleDoorAttr_OtherEntry(j);
                nmi_copy_packets_flag = 1;
                sound_effect_2 = 21;
                return;
            }
        }

        if ((button_mask_b_y & 0x80) == 0 || button_b_frames != 4)
            return;

        int pos2 = ((link_y_coord + (sbyte)player_oam_y_offset) & 0x1f8) << 3;
        pos2 |= ((link_x_coord + (sbyte)player_oam_x_offset) & 0x1f8) >> 3;
        byte attr = 0, y = 0;

        bool is_6c_fx(byte yv, int x)
        {
            y = yv;
            return (attr = (byte)(Get_dung_bg2_attr_table(x) & 0xfc)) == 0x6c || (attr & 0xf0) == 0xf0;
        }

        if (!(is_6c_fx(0x41, pos2) || is_6c_fx(0x40, pos2 += 1) || is_6c_fx(1, pos2 += 63) || is_6c_fx(0, pos2 += 1)))
            return;

        int addr;

        if (attr == 0x6c)
        {
            if ((y & 0x40) != 0 && (Get_dung_bg2_attr_table(pos2 -= 64) & 0xfc) != 0x6c)
                pos2 += 64;
            if ((y & 1) != 0 && (Get_dung_bg2_attr_table(pos2 -= 1) & 0xfc) != 0x6c)
                pos2 += 1;
            attr = Get_dung_bg2_attr_table(pos2);
            WriteAttr2(pos2 + XY(0, 0), 0x202);
            WriteAttr2(pos2 + XY(0, 1), 0x202);
            addr = (pos2 - XY(1, 1)) * 2;
            RoomDraw_Object_Nx4_Bg2(4, kSrcTiles1[attr & 3], addr >> 1);
        }
        else
        {
            dung_cur_door_pos = (ushort)pos2;
            int k = DoorSlotAt(pos2, attr);

            byte door_type = (byte)Get_door_type_and_slot(k);
            if (door_type != kDoorType_Slashable)
            {
                if (GameCode.Has(CodeDifference.SlashAnyDoor))
                    SlashUncuttableDoor();
                return;
            }
            sound_effect_2 = 27;
            addr = Get_dung_door_tilemap_address(k);
            SetDoorIncl(DoorBit(k, k));
            SetDoorOpened(DoorBit(k, k));
            door_open_closed_counter = 0;
            dung_cur_door_idx = (ushort)(k * 2);
            dung_which_key_x2 = (ushort)(k * 2);
            RoomDraw_Object_Nx4_Bg2(4, kDoorTypeSrcData[0x56 / 2], addr >> 1);
            Dungeon_LoadToggleDoorAttr_OtherEntry(k);
        }

        Misc.Dungeon_PrepOverlayDma_nextPrep(0, (ushort)addr);
        sound_effect_1 = (byte)(30 | Misc.CalculateSfxPan_Arbitrary((byte)((addr & 0x7f) * 2)));
        nmi_copy_packets_flag = 1;
    }

    // RoomDraw_Object_Nx4(n, SrcPtr(src), &dung_bg2[dsto])
    private static void RoomDraw_Object_Nx4_Bg2(int n, ushort src, int dsto)
    {
        int si = 0;
        do
        {
            Set_dung_bg2(dsto + XY(0, 0), SrcPtrRead(src, si + 0));
            Set_dung_bg2(dsto + XY(0, 1), SrcPtrRead(src, si + 1));
            Set_dung_bg2(dsto + XY(0, 2), SrcPtrRead(src, si + 2));
            Set_dung_bg2(dsto + XY(0, 3), SrcPtrRead(src, si + 3));
            si += 4; dsto += XY(1, 0);
        } while (--n != 0);
    }

    // C: dungeon.c:5241
    public static void DrawEyeWatchDoor(int door)
    {
        dung_cur_door_idx = (ushort)(door * 2);
        dung_which_key_x2 = (ushort)(door * 2);
        switch (Get_dung_door_direction(door) & 3)
        {
            case 0: DrawDoorToTileMap_North(door, door); break;
            case 1: DrawDoorToTileMap_South(door, door); break;
            case 2: DrawDoorToTileMap_West(door, door); break;
            case 3: DrawDoorToTileMap_East(door, door); break;
        }
    }

    public static void Dungeon_ClearAwayExplodingWall()
    {
        flag_is_link_immobilized = 6;
        flag_unk1 = 6;
        if ((byte)Get_messaging_buf(0) != 6)
            return;

        word_7E045E = 0;
        g_ram[12] = 0;
        door_animation_step_indicator = 0;
        dung_cur_door_idx = dung_unk_blast_walls_3;
        int idx = dung_unk_blast_walls_3 >> 1;
        Set_dung_door_tilemap_address(idx, (ushort)(Get_dung_door_tilemap_address(idx) - 2));
        int dsto = Get_dung_door_tilemap_address(idx) >> 1;

        Door_BlastWallExploding_Draw(dsto);
        ClearAndStripeExplodingWall((ushort)dsto);

        g_ram[0x710] = 0xff; g_ram[0x711] = 0xff;  // WORD(nmi_disable_core_updates) = 0xffff
        dung_unk_blast_walls_2 += 2;

        if (dung_unk_blast_walls_2 == 21)
        {
            int m = DoorBit(dung_unk_blast_walls_3 >> 1, dung_unk_blast_walls_3 >> 1);
            SetDoorIncl(m);
            SetDoorOpened(m);

            if ((Get_dung_door_direction(dung_unk_blast_walls_3 >> 1) & 2) != 0)
            {
                dung_blastwall_flag_x = 1;
                quadrant_fullsize_x = 2;
            }
            else
            {
                dung_blastwall_flag_y = 1;
                quadrant_fullsize_y = 2;
            }
            g_ram[0xC19C] = g_ram[0xA6]; g_ram[0xC19D] = g_ram[0xA7];  // WORD(quadrant_fullsize_x_cached) = WORD(quadrant_fullsize_x)
            Door_LoadBlastWallAttr(dung_unk_blast_walls_3 >> 1);
            dung_unk_blast_walls_2 = 0;
            dung_unk_blast_walls_3 = 0;
            Dungeon_FlagRoomData_Quadrants();
            flag_is_link_immobilized = 0;
            flag_unk1 = 0;
        }
        nmi_copy_packets_flag = 3;
    }

    // C: dungeon.c:5252
    public static void Door_BlastWallExploding_Draw(int dsto)
    {
        int dst = dsto;
        const ushort src = 0x31ea;
        ClearExplodingWallFromTileMap_ClearOnePair(dst, src, 0);
        dst += 2;
        ushort v = SrcPtrRead(src, 24);
        for (int n = dung_unk_blast_walls_2 - 1; n != 0; n--)
        {
            for (int j = 0; j < 12; j++)
                Set_dung_bg2(dst + XY(0, j), v);
            dst++;
        }
        ClearExplodingWallFromTileMap_ClearOnePair(dst, src, 25);
    }

    // C: dungeon.c:6376 (src = SrcPtr(srcBase) + srcOff)
    public static void ClearExplodingWallFromTileMap_ClearOnePair(int dst, ushort srcBase, int srcOff)
    {
        for (int i = 2; i != 0; i--)
        {
            for (int j = 0; j < 12; j++)
                Set_dung_bg2(dst + XY(0, j), SrcPtrRead(srcBase, srcOff + j));
            dst++;
            srcOff += 12;
        }
    }

    // C: dungeon.c:6136
    private static readonly ushort[] kBlastWall_Tab2 = { 4, 8, 0xc, 0x10, 0x14, 0x18, 0x1c, 0x20, 0x100, 0x200, 0x300, 0x400, 0x500, 0x600, 0x700, 0x800 };
    public static void ClearAndStripeExplodingWall(ushort dsto)
    {
        ushort r6 = 0x80;
        ushort r14 = 0;
        ushort r10 = (ushort)(dung_unk_blast_walls_2 + 3);
        ushort r2 = 0;

        if ((short)(r10 - 8) >= 0)
        {
            r2 = (ushort)(r10 - 6);
            r14 = 1;
            r10 = 3;
        }
        if ((Get_dung_door_direction(dung_cur_door_idx >> 1) & 2) == 0)
            r6++;

        int uvdata = 0x1100;  // &uvram.data[0]
        for (;;)
        {
            int bg2 = dsto;
            do
            {
                ushort vram_addr = Dungeon_MapVramAddrNoSwap(dsto);
                WriteRamWord(uvdata + 0, vram_addr);
                WriteRamWord(uvdata + 2, (ushort)(r6 | 0xa00));
                WriteRamWord(uvdata + 4, Get_dung_bg2(bg2 + XY(0, 0)));
                WriteRamWord(uvdata + 6, Get_dung_bg2(bg2 + XY(0, 1)));
                WriteRamWord(uvdata + 8, Get_dung_bg2(bg2 + XY(0, 2)));
                WriteRamWord(uvdata + 10, Get_dung_bg2(bg2 + XY(0, 3)));
                WriteRamWord(uvdata + 12, Get_dung_bg2(bg2 + XY(0, 4)));
                WriteRamWord(uvdata + 14, (ushort)(vram_addr + 0x4a0));
                WriteRamWord(uvdata + 16, (ushort)(r6 | 0xe00));
                WriteRamWord(uvdata + 18, Get_dung_bg2(bg2 + XY(0, 5)));
                WriteRamWord(uvdata + 20, Get_dung_bg2(bg2 + XY(0, 6)));
                WriteRamWord(uvdata + 22, Get_dung_bg2(bg2 + XY(0, 7)));
                WriteRamWord(uvdata + 24, Get_dung_bg2(bg2 + XY(0, 8)));
                WriteRamWord(uvdata + 26, Get_dung_bg2(bg2 + XY(0, 9)));
                WriteRamWord(uvdata + 28, Get_dung_bg2(bg2 + XY(0, 10)));
                WriteRamWord(uvdata + 30, Get_dung_bg2(bg2 + XY(0, 11)));
                dsto++; bg2++; uvdata += 32;
            } while (--r10 != 0);
            if (r14 == 0)
                break;
            r14--;
            dsto += (ushort)(kBlastWall_Tab2[(r2 >> 1) + ((r6 & 1) != 0 ? 0 : 8) - 1] >> 1);
            r10 = 3;
        }
        WriteRamWord(uvdata, 0xffff);
    }

    private static void WriteRamWord(int addr, ushort v) { g_ram[addr] = (byte)v; g_ram[addr + 1] = (byte)(v >> 8); }

    // C: dungeon.c:4244
    public static void Door_LoadBlastWallAttr(int k)
    {
        int j = Get_dung_door_tilemap_address(k) >> 1;
        if ((Get_dung_door_direction(k) & 2) == 0)
        {
            for (int n = 12; n != 0; n--)
            {
                WriteAttr2(j + XY(0, 0), 0x102);
                for (int i = 2; i < 20; i += 2)
                    WriteAttr2(j + XY(i, 0), 0x0);
                WriteAttr2(j + XY(20, 0), 0x201);
                j += XY(0, 1);
            }
        }
        else
        {
            for (int n = 5; n != 0; n--)
            {
                WriteAttr2(j + XY(0, 0), 0x101);
                WriteAttr2(j + XY(0, 21), 0x101);
                WriteAttr2(j + XY(0, 1), 0x202);
                WriteAttr2(j + XY(0, 20), 0x202);
                for (int i = 2; i < 20; i++)
                    WriteAttr2(j + XY(0, i), 0x0);
                j += XY(2, 0);
            }
        }
    }

    // C: dungeon.c:5170 - Full bomb destructible check (3x3 tile scan)
    public static void Bomb_CheckForDestructibles(ushort x, ushort y, byte r14)
    {
        if (main_module_index != 7)
        {
            Overworld.Overworld_BombTiles32x32(x, y);
            return;
        }
        int k = ((y & 0x1f8) << 3 | (x & 0x1f8) >> 3) - 0x82;
        for (int i = 2; i >= 0; i--)
        {
            // Check 3 tiles per row: k, k+2, k+4
            for (int t = 0; t < 3; t++)
            {
                int pos = k + t * 2;
                byte a = Get_dung_bg2_attr_table(pos);
                if (a == 0x62)
                {
                    if (dungeon_room_index == 0x65) dung_savegame_state_bits |= 0x1000;
                    var pt = new Point16U();
                    ThievesAttic_DrawLightenedHole(0, 0, ref pt);
                    sound_effect_2 = 0x1b;
                    return;
                }
                if ((a & 0xf0) == 0xf0)
                {
                    int j = DoorSlotAt(pos, a);
                    a = (byte)(Get_door_type_and_slot(j) & 0xfe);
                    if (a != kDoorType_BreakableWall && a != 0x2A && a != 0x2E) return;
                    dung_cur_door_pos = (ushort)pos;
                    Set_door_debris_x(r14, (ushort)(((Get_dung_door_tilemap_address(j) & 0x7e) << 2) + dung_loade_bgoffs_h_copy));
                    Set_door_debris_y(r14, (ushort)(((Get_dung_door_tilemap_address(j) & 0x1f80) >> 4) + dung_loade_bgoffs_v_copy));
                    Set_door_debris_direction(r14, (byte)(Get_dung_door_direction(j) & 3));
                    sound_effect_2 = 0x1b;
                    submodule_index = 9;
                    return;
                }
            }
            k += 0x80; // advance to next row (0x7c + the 4 we already advanced = 0x80)
        }
    }
    public static void PushPressurePlate(byte attr)
    {
        submodule_index = 5;
        if (attr == 0x23 || word_7E04B6 == 0)
            return;
        saved_module_for_menu = submodule_index;
        submodule_index = 23;
        subsubmodule_index = VersionTables.Byte("kPushPressurePlate_Delay", 32);
        link_y_coord += 2;
        ushort attrVal = (ushort)(Get_dung_bg2_attr_table(word_7E04B6) | (Get_dung_bg2_attr_table(word_7E04B6 + 1) << 8));
        if ((attrVal & 0xfe00) != 0x2400)
            word_7E04B6++;
        Dungeon_UpdateTileMapWithCommonTile((word_7E04B6 & 0x3f) << 3, (word_7E04B6 >> 3) & 0x1f8, 0x10);
    }
    public static void Dung_TagRoutine_0x22_0x3B(int k, byte j)
    {
        if ((dung_savegame_state_bits & 0x100) != 0)
        {
            Set_dung_hdr_tag(k, 0);
            dung_overlay_to_load = j;
            dung_load_ptr_offs = 0;
            subsubmodule_index = 0;
            sound_effect_2 = 0x1b;
            submodule_index = 3;
        }
    }
}
