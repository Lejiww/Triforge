using System;

namespace Triforge.ZeldaGame;

using static Ram;
using static Misc;

/// <summary>dungeon.c: the doors: their objects, states and drawing.</summary>
public static partial class Dungeon
{
    // ========== Door functions ==========
    public static void Door_Up_EntranceDoor(ushort dsto) { /* unreachable in original */ }
    public static void Door_Down_EntranceDoor(ushort dsto) { /* unreachable in original */ }
    public static void Door_Left_EntranceDoor(ushort dsto) { /* unreachable in original */ }
    public static void Door_Right_EntranceDoor(ushort dsto) { /* unreachable in original */ }

    public static void Door_Draw_Helper4(byte door_type, ushort dsto)
    {
        int t = RoomDraw_FlagDoorsAndGetFinalType(1, door_type, dsto);
        if ((t & 0x100) != 0)
            return;
        int new_type = kDoorType_Regular;
        bool remap = false;
        if (t == kDoorType_1E || t == kDoorType_36)
            remap = true;
        else if (t == kDoorType_38)
        { new_type = kDoorType_ShuttersTwoWay; remap = true; }
        if (remap)
        {
            int i = (dung_cur_door_idx >> 1) - 1;
            Set_door_type_and_slot(i, (ushort)(i << 8 | new_type));
            t = new_type;
        }
        // Draw door tiles from SrcPtr (C: dungeon.c lines 2246-2253)
        ushort srcOff = kDoorTypeSrcData2[t >> 1];
        for (int i = 0; i < 4; i++)
        {
            DstWrite(dsto + XY(0, 1), SrcPtrRead(srcOff, i * 3 + 0));
            DstWrite(dsto + XY(0, 2), SrcPtrRead(srcOff, i * 3 + 1));
            DstWrite(dsto + XY(0, 3), SrcPtrRead(srcOff, i * 3 + 2));
            dsto++;
        }
    }

    public static void RoomDraw_Door_North(int type, int pos_enum)
    {
        ushort dsto = (ushort)(kDoorPositionToTilemapOffs_Up[pos_enum] / 2);
        if (type == kDoorType_LgExplosion)
            RoomDraw_Door_ExplodingWall(pos_enum);
        else if (type == kDoorType_PlayerBgChange)
            RoomDraw_MarkLayerToggleDoor((ushort)(dsto - 0xfe / 2));
        else if (type == kDoorType_EntranceDoor)
            Door_Up_EntranceDoor(dsto);
        else if (type == kDoorType_ThroneRoom)
            RoomDraw_MarkDungeonToggleDoor((ushort)(dsto - 0xfe / 2));
        else if (type == kDoorType_Regular2)
        {
            RoomDraw_MakeDoorPartsHighPriority_Y((ushort)(dsto & (0xF07F / 2)));
            RoomDraw_NormalRangedDoors_North((byte)type, dsto, pos_enum);
        }
        else if (type == kDoorType_ExitToOw)
        {
            Set_dung_exit_door_addresses(dung_exit_door_count >> 1, (ushort)(dsto * 2));
            dung_exit_door_count += 2;
        }
        else if (type == kDoorType_WaterfallTunnel)
        {
            RoomDraw_NormalRangedDoors_North((byte)type, dsto, pos_enum);
            Door_PrioritizeCurDoor();
        }
        else if (type >= kDoorType_StairMaskLocked0 && type <= kDoorType_StairMaskLocked3)
            Door_Up_StairMaskLocked((byte)type, dsto);
        else if (type == kDoorType_Slashable)
            RoomDraw_NorthCurtainDoor(dsto);
        else if (type >= kDoorType_RegularDoor33)
            RoomDraw_HighRangeDoor_North((byte)type, dsto, pos_enum);
        else
            RoomDraw_NormalRangedDoors_North((byte)type, dsto, pos_enum);
    }

    private static void Door_Up_StairMaskLocked(byte door_type, ushort dsto)
    {
        int i = dung_cur_door_idx >> 1;
        Set_dung_door_direction(i, 0);
        Set_dung_door_tilemap_address(i, (ushort)(dsto * 2));
        Set_door_type_and_slot(i, (ushort)(i << 8 | door_type));
        if (DoorInclOpen(DoorBit(i, i & 7)))
        {
            dung_cur_door_idx += 2;
            return;
        }
        if (door_type < kDoorType_StairMaskLocked2)
        {
            RoomDraw_OneSidedShutters_North(door_type, dsto);
            return;
        }
        int t = RoomDraw_FlagDoorsAndGetFinalType(0, door_type, dsto);
        // Draw to BG1 layer
        ushort src = kDoorTypeSrcData[t >> 1];
        for (int j = 0; j < 4; j++)
        {
            Set_dung_bg1(dsto + XY(0, 0), SrcPtrRead(src, j * 3 + 0));
            Set_dung_bg1(dsto + XY(0, 1), SrcPtrRead(src, j * 3 + 1));
            Set_dung_bg1(dsto + XY(0, 2), SrcPtrRead(src, j * 3 + 2));
            dsto++;
        }
        Door_PrioritizeCurDoor();
    }

    private static void RoomDraw_NormalRangedDoors_North(byte door_type, ushort dsto, int pos_enum)
    {
        if (pos_enum >= 6)
        {
            ushort bak = dung_cur_door_idx;
            dung_cur_door_idx = TwinDoorIdx(dung_cur_door_idx);   // port: a mod's room: its next free slot
            RoomDraw_CheckIfLowerLayerDoors_Y(door_type, (ushort)(kDoorPositionToTilemapOffs_Down[pos_enum - 6] / 2));
            dung_cur_door_idx = bak;
        }
        RoomDraw_OneSidedShutters_North(door_type, dsto);
    }

    private static void RoomDraw_OneSidedShutters_North(byte door_type, ushort dsto)
    {
        int t = RoomDraw_FlagDoorsAndGetFinalType(0, door_type, dsto);
        if ((t & 0x100) != 0) return;
        if (t == kDoorType_36 || t == kDoorType_38)
        {
            int new_type = (t == kDoorType_36) ? kDoorType_ShuttersTwoWay : kDoorType_Regular;
            int ii = (dung_cur_door_idx >> 1) - 1;
            Set_door_type_and_slot(ii, (ushort)(ii << 8 | new_type));
            t = new_type;
        }
        ushort srcOff = kDoorTypeSrcData[t >> 1];
        for (int j = 0; j < 4; j++)
        {
            DstWrite(dsto + XY(0, 0), SrcPtrRead(srcOff, j * 3 + 0));
            DstWrite(dsto + XY(0, 1), SrcPtrRead(srcOff, j * 3 + 1));
            DstWrite(dsto + XY(0, 2), SrcPtrRead(srcOff, j * 3 + 2));
            dsto++;
        }
    }

    public static void RoomDraw_Door_South(int type, int pos_enum)
    {
        ushort dsto = (ushort)(kDoorPositionToTilemapOffs_Down[pos_enum] / 2);
        if (type == kDoorType_PlayerBgChange)
            RoomDraw_MarkLayerToggleDoor((ushort)(dsto + XY(1, 4)));
        else if (type == kDoorType_EntranceDoor)
            Door_Down_EntranceDoor(dsto);
        else if (type == kDoorType_ThroneRoom)
            RoomDraw_MarkDungeonToggleDoor((ushort)(dsto + XY(1, 4)));
        else if (type == kDoorType_ExitToOw)
        {
            Set_dung_exit_door_addresses(dung_exit_door_count >> 1, (ushort)(dsto * 2));
            dung_exit_door_count += 2;
        }
        else if (type >= kDoorType_RegularDoor33)
            RoomDraw_OneSidedLowerShutters_South((byte)type, dsto);
        else if (type == kDoorType_EntranceLarge)
        {
            RoomDraw_FlagDoorsAndGetFinalType(1, (byte)type, dsto);
            RoomDraw_SomeBigDecors(10, 0x2656, dsto + XY(-3, -4));
        }
        else if (type == kDoorType_EntranceLarge2)
        {
            ushort dsto2 = (ushort)(dsto | 0x1000);
            RoomDraw_FlagDoorsAndGetFinalType(1, (byte)type, dsto2);
            int decoDst = dsto2 + XY(-3, -4);
            RoomDraw_SomeBigDecors(10, 0x2656, decoDst);
            int prioDst = (dsto2 - 0x1000) + XY(-3, -4) + XY(0, 7);
            for (int i = 0; i < 10; i++)
            {
                Set_dung_bg2(prioDst + i, (ushort)(Get_dung_bg1(prioDst + i) | 0x2000));
            }
        }
        else if (type == kDoorType_EntranceCave || type == kDoorType_EntranceCave2)
        {
            if (type == kDoorType_EntranceCave2)
                RoomDraw_MakeDoorPartsHighPriority_Y((ushort)(dsto + XY(0, 4)));
            RoomDraw_FlagDoorsAndGetFinalType(1, (byte)type, dsto);
            RoomDraw_4x4(0x26f6, dsto);
        }
        else if (type == kDoorType_4)
        {
            ushort dsto_org = dsto;
            ushort dsto2 = (ushort)(dsto | 0x1000);
            RoomDraw_MakeDoorPartsHighPriority_Y((ushort)(dsto2 + XY(0, 4)));
            RoomDraw_FlagDoorsAndGetFinalType(1, (byte)type, dsto2);
            RoomDraw_4x4(0x26f6, dsto2);
            for (int i = 0; i < 4; i++)
            {
                Set_dung_bg2(dsto_org + XY(0, 3), (ushort)(Get_dung_bg1(dsto_org + XY(0, 3)) | 0x2000));
                dsto_org++;
            }
        }
        else
        {
            RoomDraw_CheckIfLowerLayerDoors_Y((byte)type, dsto);
        }
    }

    private static void RoomDraw_OneSidedShutters_South(byte door_type, ushort dsto)
    {
        int t = RoomDraw_FlagDoorsAndGetFinalType(1, door_type, dsto);
        if ((t & 0x100) != 0) return;
        if (t == kDoorType_1E || t == kDoorType_36)
        {
            int new_type = kDoorType_Regular;
            int ii = (dung_cur_door_idx >> 1) - 1;
            Set_door_type_and_slot(ii, (ushort)(ii << 8 | new_type));
            t = new_type;
        }
        else if (t == kDoorType_38)
        {
            int new_type = kDoorType_ShuttersTwoWay;
            int ii = (dung_cur_door_idx >> 1) - 1;
            Set_door_type_and_slot(ii, (ushort)(ii << 8 | new_type));
            t = new_type;
        }
        ushort srcOff = kDoorTypeSrcData2[t >> 1];
        for (int j = 0; j < 4; j++)
        {
            DstWrite(dsto + XY(0, 1), SrcPtrRead(srcOff, j * 3 + 0));
            DstWrite(dsto + XY(0, 2), SrcPtrRead(srcOff, j * 3 + 1));
            DstWrite(dsto + XY(0, 3), SrcPtrRead(srcOff, j * 3 + 2));
            dsto++;
        }
    }

    // C: dungeon.c lines 3145-3155
    public static void RoomDraw_CheckIfLowerLayerDoors_Y(byte door_type, ushort dsto)
    {
        if (door_type == kDoorType_Regular2)
        {
            RoomDraw_MakeDoorPartsHighPriority_Y((ushort)(dsto + XY(0, 4)));
            Door_Draw_Helper4(door_type, dsto);
        }
        else if (door_type == kDoorType_WaterfallTunnel)
        {
            Door_Draw_Helper4(door_type, dsto);
            Door_PrioritizeCurDoor();
        }
        else
        {
            Door_Draw_Helper4(door_type, dsto);
        }
    }

    public static void RoomDraw_Door_West(int type, int pos_enum)
    {
        ushort dsto = (ushort)(kDoorPositionToTilemapOffs_Left[pos_enum] / 2);
        if (type == kDoorType_PlayerBgChange)
            RoomDraw_MarkLayerToggleDoor((ushort)(dsto + XY(-2, 1)));
        else if (type == kDoorType_EntranceDoor)
            Door_Left_EntranceDoor(dsto);
        else if (type == kDoorType_ThroneRoom)
            RoomDraw_MarkDungeonToggleDoor((ushort)(dsto + XY(-2, 1)));
        else if (type == kDoorType_Regular2)
        {
            RoomDraw_MakeDoorPartsHighPriority_X((ushort)(dsto & ~0x1f));
            RoomDraw_NormalRangedDoors_West((byte)type, dsto, pos_enum);
        }
        else if (type == kDoorType_WaterfallTunnel)
        {
            RoomDraw_NormalRangedDoors_West((byte)type, dsto, pos_enum);
            Door_PrioritizeCurDoor();
        }
        else if (type < kDoorType_RegularDoor33)
            RoomDraw_NormalRangedDoors_West((byte)type, dsto, pos_enum);
        else
            RoomDraw_HighRangeDoor_West((byte)type, dsto, pos_enum);
    }

    private static void RoomDraw_NormalRangedDoors_West(byte door_type, ushort dsto, int pos_enum)
    {
        if (pos_enum >= 6)
        {
            ushort bak = dung_cur_door_idx;
            dung_cur_door_idx = TwinDoorIdx(dung_cur_door_idx);   // port: a mod's room: its next free slot
            ushort dsto2 = (ushort)(kDoorPositionToTilemapOffs_Right[pos_enum - 6] / 2);
            RoomDraw_NormalRangedDoors_East(door_type, dsto2);
            dung_cur_door_idx = bak;
        }
        int t = RoomDraw_FlagDoorsAndGetFinalType(2, door_type, dsto);
        if ((t & 0x100) != 0) return;
        if (t == kDoorType_36)
        {
            int ii = (dung_cur_door_idx >> 1) - 1;
            Set_door_type_and_slot(ii, (ushort)(ii << 8 | kDoorType_ShuttersTwoWay));
            t = kDoorType_ShuttersTwoWay;
        }
        else if (t == kDoorType_38)
        {
            int ii = (dung_cur_door_idx >> 1) - 1;
            Set_door_type_and_slot(ii, (ushort)(ii << 8 | kDoorType_Regular));
            t = kDoorType_Regular;
        }
        ushort srcOff = kDoorTypeSrcData3[t >> 1];
        int d = dsto;
        for (int j = 0; j < 3; j++)
        {
            DstWrite(d + XY(0, 0), SrcPtrRead(srcOff, j * 4 + 0));
            DstWrite(d + XY(0, 1), SrcPtrRead(srcOff, j * 4 + 1));
            DstWrite(d + XY(0, 2), SrcPtrRead(srcOff, j * 4 + 2));
            DstWrite(d + XY(0, 3), SrcPtrRead(srcOff, j * 4 + 3));
            d++;
        }
    }

    public static void RoomDraw_Door_East(int type, int pos_enum)
    {
        ushort dsto = (ushort)(kDoorPositionToTilemapOffs_Right[pos_enum] / 2);
        if (type == kDoorType_PlayerBgChange)
            RoomDraw_MarkLayerToggleDoor((ushort)(dsto + XY(4, 1)));
        else if (type == kDoorType_EntranceDoor)
            Door_Right_EntranceDoor(dsto);
        else if (type == kDoorType_ThroneRoom)
            RoomDraw_MarkDungeonToggleDoor((ushort)(dsto + XY(4, 1)));
        else if (type < kDoorType_RegularDoor33)
            RoomDraw_NormalRangedDoors_East((byte)type, dsto);
        else
            RoomDraw_OneSidedLowerShutters_East((byte)type, dsto);
    }

    private static void RoomDraw_NormalRangedDoors_East(byte door_type, ushort dsto)
    {
        if (door_type == kDoorType_Regular2)
            RoomDraw_MakeDoorPartsHighPriority_X((ushort)(dsto + XY(4, 0)));
        if (door_type == kDoorType_WaterfallTunnel)
        {
            RoomDraw_OneSidedShutters_East(door_type, dsto);
            Door_PrioritizeCurDoor();
        }
        else
        {
            RoomDraw_OneSidedShutters_East(door_type, dsto);
        }
    }

    private static void RoomDraw_OneSidedShutters_East(byte door_type, ushort dsto)
    {
        int t = RoomDraw_FlagDoorsAndGetFinalType(3, door_type, dsto), new_type;
        if ((t & 0x100) != 0)
            return;
        if ((new_type = kDoorType_Regular) == kDoorType_Regular && t == kDoorType_36 ||
            (new_type = kDoorType_ShuttersTwoWay) == kDoorType_ShuttersTwoWay && t == kDoorType_38)
        {
            int i = (dung_cur_door_idx >> 1) - 1;
            Set_door_type_and_slot(i, (ushort)((i << 8) | new_type));
            t = new_type;
        }
        ushort src = kDoorTypeSrcData4[t >> 1];
        int s = 0;
        int dst = dsto + 1;
        for (int i = 0; i < 3; i++)
        {
            DstWrite(dst + XY(0, 0), SrcPtrRead(src, s + 0));
            DstWrite(dst + XY(0, 1), SrcPtrRead(src, s + 1));
            DstWrite(dst + XY(0, 2), SrcPtrRead(src, s + 2));
            DstWrite(dst + XY(0, 3), SrcPtrRead(src, s + 3));
            dst++; s += 4;
        }
    }

    private static void RoomDraw_MarkLayerToggleDoor(ushort pos)
    {
        // Mark toggle door position for layer switching
        if (dung_num_toggle_floor < 16)
        {
            Set_dung_toggle_floor_pos(dung_num_toggle_floor >> 1, pos);
            dung_num_toggle_floor += 2;
        }
    }

    private static void RoomDraw_MarkDungeonToggleDoor(ushort pos)
    {
        if (dung_num_toggle_palace < 16)
        {
            Set_dung_toggle_palace_pos(dung_num_toggle_palace >> 1, pos);
            dung_num_toggle_palace += 2;
        }
    }

    private static void RoomDraw_Door_ExplodingWall(int pos_enum)
    {
        ushort dsto = (ushort)(kDoor_BlastWallUp_Dsts[pos_enum] / 2);
        int i = dung_cur_door_idx >> 1;
        Set_dung_door_tilemap_address(i, (ushort)(2 * (dsto + 10)));
        Set_door_type_and_slot(i, (ushort)(i << 8 | kDoorType_LgExplosion));
        if (!DoorInclOpen(DoorBit(i, i & 7)))
        {
            Set_dung_door_direction(i, 0);
            dung_cur_door_idx += 2;
            return;
        }
        int slot = (Get_dung_hdr_tag(0) != 0x20 && Get_dung_hdr_tag(0) != 0x25 && Get_dung_hdr_tag(0) != 0x28) ? 1 : 0;
        Set_dung_hdr_tag(slot, 0);
        quadrant_fullsize_y = 2;
        dung_blastwall_flag_y = 1;
        RoomDraw_ExplodingWallSegment(kDoorTypeSrcData2[42], 0, dsto);
        dung_cur_door_idx += 2;
        dung_unk2 |= 0x200;
        RoomDraw_ExplodingWallSegment(kDoorTypeSrcData[42], 0, (ushort)(dsto + XY(0, 6)));
    }

    // C: dungeon.c:3285 (src = SrcPtr(srcBase) + s)
    private static void RoomDraw_ExplodingWallSegment(ushort srcBase, int s, ushort dsto)
    {
        RoomDraw_ExplodingWallColumn(srcBase, s, dsto);
        s += 12; dsto += 2;
        int n = SrcPtrRead(srcBase, s + 0);
        int d = dsto;
        dung_draw_width_indicator = 18;
        do
        {
            Set_dung_bg2(d + XY(0, 0), (ushort)n); Set_dung_bg2(d + XY(0, 1), (ushort)n); Set_dung_bg2(d + XY(0, 2), (ushort)n);
            Set_dung_bg2(d + XY(0, 3), (ushort)n); Set_dung_bg2(d + XY(0, 4), (ushort)n); Set_dung_bg2(d + XY(0, 5), (ushort)n);
            d++;
        } while (--dung_draw_width_indicator != 0);
        RoomDraw_ExplodingWallColumn(srcBase, s + 1, (ushort)(dsto + 18));
    }

    // C: dungeon.c:3299 (dst = DstoPtr(dsto))
    private static void RoomDraw_ExplodingWallColumn(ushort srcBase, int s, ushort dsto)
    {
        int dst = dsto;
        for (int i = 0; i < 6; i++)
        {
            DstWrite(dst + 0, SrcPtrRead(srcBase, s + 0));
            DstWrite(dst + 1, SrcPtrRead(srcBase, s + 6));
            dst += XY(0, 1); s += 1;
        }
    }

    public static void Door_PrioritizeCurDoor()
    {
        int idx = (dung_cur_door_idx >> 1) - 1;
        Set_dung_door_tilemap_address(idx, (ushort)(Get_dung_door_tilemap_address(idx) | 0x2000));
    }

    public static void Object_Draw_DoorLeft_3x4(ushort src, int door)
    {
        int addr = Get_dung_door_tilemap_address(door) >> 1;
        for (int i = 0; i < 3; i++)
        {
            Set_dung_bg2(addr + XY(0, 0), SrcPtrRead(src, i * 4 + 0));
            Set_dung_bg2(addr + XY(0, 1), SrcPtrRead(src, i * 4 + 1));
            Set_dung_bg2(addr + XY(0, 2), SrcPtrRead(src, i * 4 + 2));
            Set_dung_bg2(addr + XY(0, 3), SrcPtrRead(src, i * 4 + 3));
            addr += 1;
        }
    }

    public static void Object_Draw_DoorRight_3x4(ushort src, int door)
    {
        int addr = Get_dung_door_tilemap_address(door) >> 1;
        for (int i = 0; i < 3; i++)
        {
            Set_dung_bg2(addr + XY(1, 0), SrcPtrRead(src, i * 4 + 0));
            Set_dung_bg2(addr + XY(1, 1), SrcPtrRead(src, i * 4 + 1));
            Set_dung_bg2(addr + XY(1, 2), SrcPtrRead(src, i * 4 + 2));
            Set_dung_bg2(addr + XY(1, 3), SrcPtrRead(src, i * 4 + 3));
            addr += 1;
        }
    }

    // C: dungeon.c:2336-2374 - Door opening state machine
    // Note: DrawDoorOpening_Step1/Dungeon_PrepOverlayDma visual DMA not yet ported
    public static void Dungeon_OpeningLockedDoor_Combined(bool skip_anim)
    {
        byte ctr = 2;
        if (skip_anim)
        {
            door_animation_step_indicator = 16;
            goto step12;
        }

        door_animation_step_indicator++;
        // C: if (step != 4) { if (step != 12) goto middle; step12: ...; ctr = 4; } (C# can't jump into a block)
        if (door_animation_step_indicator == 4)
            goto set_ctr;
        if (door_animation_step_indicator != 12)
            goto middle;
        step12:
        {
            int sl = DoorSlotAt(dung_cur_door_pos, Get_dung_bg2_attr_table((ushort)dung_cur_door_pos));
            int m = DoorBit(sl, sl & 7);
            SetDoorIncl(m);
            SetDoorOpened(m);
            ctr = 4;
        }
        set_ctr:
        door_open_closed_counter = ctr;
        {
            int k2 = DoorSlotAt(dung_cur_door_pos, Get_dung_bg2_attr_table((ushort)dung_cur_door_pos));
            int dma_ptr = DrawDoorOpening_Step1(k2, 0);
            Misc.Dungeon_PrepOverlayDma_nextPrep(dma_ptr, Get_dung_door_tilemap_address(k2));
        }
        sound_effect_2 = 21;
        nmi_copy_packets_flag = 1;
        middle:
        if (door_animation_step_indicator == 16)
        {
            Dungeon_LoadToggleDoorAttr_OtherEntry(DoorSlotAt(dung_cur_door_pos, Get_dung_bg2_attr_table((ushort)dung_cur_door_pos)));
            int k = DoorSlotAt(dung_cur_door_pos, Get_dung_bg2_attr_table((ushort)dung_cur_door_pos));
            if (Get_dung_bg2_attr_table((ushort)dung_cur_door_pos) >= 0xf0)
            {
                byte door_type = (byte)(Get_door_type_and_slot(k) & 0xff);
                if (door_type >= kDoorType_StairMaskLocked0 && door_type <= kDoorType_StairMaskLocked3)
                    DrawCompletelyOpenDoor();
            }
            submodule_index = 0;
        }
    }

    // C: dungeon.c:5266-5314 - Shutter door operation
    // Note: DrawShutterDoorSteps visual DMA not yet ported
    public static void OperateShutterDoors()
    {
        int anim_dst = 0;
        byte y = 2;

        if (++door_animation_step_indicator != 4)
        {
            y = (byte)(dung_flag_trapdoors_down != 0 ? 0 : 4);
            if (door_animation_step_indicator != 8)
                goto getout;
        }
        door_open_closed_counter = y;

        int shutterEnd = RoomStore.AllDoors(dungeon_room_index) ? System.Math.Max(0x18, DoorSlots.NextTwin * 2) : 0x18;   // port: all a mod's room's
        for (dung_cur_door_pos = 0; dung_cur_door_pos != shutterEnd; dung_cur_door_pos += 2)
        {
            int j = dung_cur_door_pos >> 1;
            byte door_type = (byte)(Get_door_type_and_slot(j) & 0xfe);
            if (door_type != kDoorType_Shutter && door_type != kDoorType_ShuttersTwoWay)
                continue;

            int mask = DoorBit(j, j);
            if (dung_flag_trapdoors_down == 0)
            {
                if (DoorInclOpen(mask))
                    continue;
                if (door_animation_step_indicator == 8)
                {
                    sound_effect_2 = 21;
                    SetDoorIncl(mask);
                }
            }
            else
            {
                if (!DoorInclOpen(mask))
                    continue;
                if (door_animation_step_indicator == 8)
                {
                    sound_effect_2 = 22;
                    ClearDoorIncl(mask);
                }
            }
            DrawShutterDoorSteps(j);
            anim_dst = Misc.Dungeon_PrepOverlayDma_nextPrep(anim_dst, Get_dung_door_tilemap_address(j));
            if (door_animation_step_indicator == 8)
                Dungeon_LoadToggleDoorAttr_OtherEntry(j);
        }
        dung_cur_door_pos -= 2;

        if (anim_dst != 0)
        {
            nmi_disable_core_updates = nmi_copy_packets_flag = 1;
            goto getout;
        }
        goto done;
    getout:
        if ((byte)door_animation_step_indicator != 0x10)
            return;
    done:
        submodule_index = 0;
        nmi_copy_packets_flag = 0;
    }

    // C: dungeon.c:5316-5318
    public static void OpenCrackedDoor() { Dungeon_OpeningLockedDoor_Combined(true); }

    // C: dungeon.c:5218-5228
    public static int DrawDoorOpening_Step1(int door, int dma_ptr)
    {
        dung_cur_door_idx = (ushort)(door * 2);
        dung_which_key_x2 = (ushort)(door * 2);
        int dir = Get_dung_door_direction(door) & 3;
        switch (dir)
        {
            case 0: return DoorDoorStep1_North(door, dma_ptr);
            case 1: return DoorDoorStep1_South(door, dma_ptr);
            case 2: return DoorDoorStep1_West(door, dma_ptr);
            case 3: return DoorDoorStep1_East(door, dma_ptr);
        }
        return 0;
    }

    // C: dungeon.c:5230-5239
    public static void DrawShutterDoorSteps(int door)
    {
        dung_cur_door_idx = (ushort)(door * 2);
        dung_which_key_x2 = (ushort)(door * 2);
        int dir = Get_dung_door_direction(door) & 3;
        switch (dir)
        {
            case 0: GetDoorDrawDataIndex_North_clean_door_index(door); break;
            case 1: GetDoorDrawDataIndex_South_clean_door_index(door); break;
            case 2: GetDoorDrawDataIndex_West_clean_door_index(door); break;
            case 3: GetDoorDrawDataIndex_East_clean_door_index(door); break;
        }
    }

    // C: dungeon.c:5320-5323
    public static void Dungeon_LoadToggleDoorAttr_OtherEntry(int door)
    {
        Dungeon_LoadSingleDoorAttribute(door);
        Dungeon_LoadSingleDoorTileAttribute();
    }

    // C: dungeon.c:6956-6960
    public static void DungeonTransition_LoadSpriteGFX()
    {
        LoadGfx.LoadNewSpriteGFXSet();
        Dungeon_ResetSprites();
        DungeonTransition_RunFiltering();
    }

    // C: dungeon.c:6213 - Door animation step for North doors
    private static int DoorDoorStep1_North(int door, int dma_ptr)
    {
        int pos = Get_dung_door_tilemap_address(door);
        if ((pos & 0x1fff) >= kDoorPositionToTilemapOffs_Up[6] && DoorTwin(door) >= 0)   // port: a mod's room: its twin by place (DoorTwin)
        {
            pos -= 0x500;
            if ((Get_door_type_and_slot(door) & 0xfe) >= 0x42) pos -= 0x300;
            GetDoorDrawDataIndex_South(DoorTwin(door), door & 7);
            dma_ptr = Misc.Dungeon_PrepOverlayDma_nextPrep(dma_ptr, (ushort)pos);
            Dungeon_LoadSingleDoorAttribute(DoorTwin(door));
        }
        GetDoorDrawDataIndex_North(door, door & 7);
        return dma_ptr;
    }
    private static int DoorDoorStep1_South(int door, int dma_ptr)
    {
        int pos = Get_dung_door_tilemap_address(door);
        if ((pos & 0x1fff) < kDoorPositionToTilemapOffs_Down[9] && DoorTwin(door) >= 0)   // port: a mod's room: its twin by place (DoorTwin)
        {
            pos += 0x500;
            if ((Get_door_type_and_slot(door) & 0xfe) >= 0x42) pos += 0x300;
            GetDoorDrawDataIndex_North(DoorTwin(door), door & 7);
            dma_ptr = Misc.Dungeon_PrepOverlayDma_nextPrep(dma_ptr, (ushort)pos);
            Dungeon_LoadSingleDoorAttribute(DoorTwin(door));
        }
        GetDoorDrawDataIndex_South(door, door & 7);
        return dma_ptr;
    }
    private static int DoorDoorStep1_West(int door, int dma_ptr)
    {
        int pos = Get_dung_door_tilemap_address(door);
        if ((pos & 0x7ff) >= kDoorPositionToTilemapOffs_Left[6] && DoorTwin(door) >= 0)   // port: a mod's room: its twin by place (DoorTwin)
        {
            pos -= 16;
            if ((Get_door_type_and_slot(door) & 0xfe) >= 0x42) pos -= 12;
            GetDoorDrawDataIndex_East(DoorTwin(door), door & 7);
            dma_ptr = Misc.Dungeon_PrepOverlayDma_nextPrep(dma_ptr, (ushort)pos);
            Dungeon_LoadSingleDoorAttribute(DoorTwin(door));
        }
        GetDoorDrawDataIndex_West(door, door & 7);
        return dma_ptr;
    }
    private static int DoorDoorStep1_East(int door, int dma_ptr)
    {
        int pos = Get_dung_door_tilemap_address(door);
        if ((pos & 0x7ff) < kDoorPositionToTilemapOffs_Right[6] && DoorTwin(door) >= 0)   // port: a mod's room: its twin by place (DoorTwin)
        {
            pos += 16;
            if ((Get_door_type_and_slot(door) & 0xfe) >= 0x42) pos += 12;
            GetDoorDrawDataIndex_West(DoorTwin(door), door & 7);
            dma_ptr = Misc.Dungeon_PrepOverlayDma_nextPrep(dma_ptr, (ushort)pos);
            Dungeon_LoadSingleDoorAttribute(DoorTwin(door));
        }
        GetDoorDrawDataIndex_East(door, door & 7);
        return dma_ptr;
    }
    // C: dungeon.c:6209/6255/6301/6335 - clean_door_index wrappers
    private static void GetDoorDrawDataIndex_North_clean_door_index(int door) { GetDoorDrawDataIndex_North(door, door); }
    private static void GetDoorDrawDataIndex_South_clean_door_index(int door) { GetDoorDrawDataIndex_South(door, door); }
    private static void GetDoorDrawDataIndex_West_clean_door_index(int door) { GetDoorDrawDataIndex_West(door, door); }
    private static void GetDoorDrawDataIndex_East_clean_door_index(int door) { GetDoorDrawDataIndex_East(door, door); }
    // C: dungeon.c:6227
    private static void GetDoorDrawDataIndex_North(int door, int r4_door)
    {
        byte door_type = (byte)(Get_door_type_and_slot(door) & 0xfe);
        int x = door_open_closed_counter;
        if (x == 0 || x == 4)
        {
            DrawDoorToTileMap_North(door, r4_door);
            return;
        }
        x += (door_type == kDoorType_StairMaskLocked2 || door_type == kDoorType_StairMaskLocked3 || door_type >= 0x42) ? 4 : 0;
        x += (door_type == kDoorType_ShuttersTwoWay || door_type == kDoorType_Shutter) ? 2 : 0;
        Object_Draw_DoorUp_4x3(kDoorAnimUpSrc[x >> 1], door);
    }

    public static void DrawDoorToTileMap_North(int door, int r4_door)
    {
        Object_Draw_DoorUp_4x3(kDoorTypeSrcData[GetDoorGraphicsIndex(door, r4_door) >> 1], door);
    }

    public static void Object_Draw_DoorUp_4x3(ushort src, int door)
    {
        int s = 0;
        int dst = Get_dung_door_tilemap_address(door) >> 1;
        for (int i = 0; i < 4; i++)
        {
            Set_dung_bg2(dst + XY(0, 0), SrcPtrRead(src, s + 0));
            Set_dung_bg2(dst + XY(0, 1), SrcPtrRead(src, s + 1));
            Set_dung_bg2(dst + XY(0, 2), SrcPtrRead(src, s + 2));
            dst += 1; s += 3;
        }
    }

    private static void GetDoorDrawDataIndex_South(int door, int r4_door)
    {
        byte door_type = (byte)(Get_door_type_and_slot(door) & 0xfe);
        int x = door_open_closed_counter;
        if (x == 0 || x == 4)
        {
            DrawDoorToTileMap_South(door, r4_door);
            return;
        }
        x += (door_type >= 0x42) ? 4 : 0;
        x += (door_type == kDoorType_ShuttersTwoWay || door_type == kDoorType_Shutter) ? 2 : 0;
        Object_Draw_DoorDown_4x3(kDoorAnimDownSrc[x >> 1], door);
    }

    public static void DrawDoorToTileMap_South(int door, int r4_door)
    {
        Object_Draw_DoorDown_4x3(kDoorTypeSrcData2[GetDoorGraphicsIndex(door, r4_door) >> 1], door);
    }

    public static void Object_Draw_DoorDown_4x3(ushort src, int door)
    {
        int s = 0;
        int dst = Get_dung_door_tilemap_address(door) >> 1;
        for (int i = 0; i < 4; i++)
        {
            Set_dung_bg2(dst + XY(0, 1), SrcPtrRead(src, s + 0));
            Set_dung_bg2(dst + XY(0, 2), SrcPtrRead(src, s + 1));
            Set_dung_bg2(dst + XY(0, 3), SrcPtrRead(src, s + 2));
            dst += 1; s += 3;
        }
    }

    private static void GetDoorDrawDataIndex_West(int door, int r4_door)
    {
        byte door_type = (byte)(Get_door_type_and_slot(door) & 0xfe);
        int x = door_open_closed_counter;
        if (x == 0 || x == 4)
        {
            DrawDoorToTileMap_West(door, r4_door);
            return;
        }
        x += (door_type >= 0x42) ? 4 : 0;
        x += (door_type == kDoorType_ShuttersTwoWay || door_type == kDoorType_Shutter) ? 2 : 0;
        Object_Draw_DoorLeft_3x4(kDoorAnimLeftSrc[x >> 1], door);
    }

    public static void DrawDoorToTileMap_West(int door, int r4_door)
    {
        Object_Draw_DoorLeft_3x4(kDoorTypeSrcData3[GetDoorGraphicsIndex(door, r4_door) >> 1], door);
    }

    private static void GetDoorDrawDataIndex_East(int door, int r4_door)
    {
        byte door_type = (byte)(Get_door_type_and_slot(door) & 0xfe);
        int x = door_open_closed_counter;
        if (x == 0 || x == 4)
        {
            DrawDoorToTileMap_East(door, r4_door);
            return;
        }
        x += (door_type >= 0x42) ? 4 : 0;
        x += (door_type == kDoorType_ShuttersTwoWay || door_type == kDoorType_Shutter) ? 2 : 0;
        Object_Draw_DoorRight_3x4(kDoorAnimRightSrc[x >> 1], door);
    }

    public static void DrawDoorToTileMap_East(int door, int r4_door)
    {
        Object_Draw_DoorRight_3x4(kDoorTypeSrcData4[GetDoorGraphicsIndex(door, r4_door) >> 1], door);
    }

    public static byte GetDoorGraphicsIndex(int door, int r4_door)
    {
        byte door_type = (byte)(Get_door_type_and_slot(door) & 0xfe);
        if (DoorInclOpen(DoorBit(door, r4_door)))
            door_type = kDoorTypeRemap[door_type >> 1];
        return door_type;
    }

    public static void DrawCompletelyOpenDoor()
    {
        ushort t;
        int i;
        for (i = 0, t = 0x3030; i != dung_num_inter_room_upnorth_stairs; i += 2, t += 0x101) { }
        for (; i != dung_num_wall_upnorth_spiral_stairs; i += 2, t += 0x101)
        {
            int pos = Get_dung_inter_starcases(i >> 1);
            WriteAttr2(pos + XY(1, 0), 0x5e5e);
            WriteAttr2(pos + XY(1, 1), t);
            WriteAttr2(pos + XY(1, 2), 0);
            WriteAttr2(pos + XY(1, 3), 0);
        }
        for (; i != dung_num_wall_upnorth_spiral_stairs_2; i += 2, t += 0x101)
        {
            int pos = Get_dung_inter_starcases(i >> 1);
            WriteAttr2(pos + XY(1, 0), 0x5f5f);
            WriteAttr2(pos + XY(1, 1), t);
            WriteAttr2(pos + XY(1, 2), 0);
            WriteAttr2(pos + XY(1, 3), 0);
        }
        for (; i != dung_num_inter_room_upnorth_straight_stairs; i += 2, t += 0x101) { }
        for (; i != dung_num_inter_room_upsouth_straight_stairs; i += 2, t += 0x101) { }
        t = (ushort)((t & 0x707) | 0x3434);
        for (; i != dung_num_inter_room_southdown_stairs; i += 2, t += 0x101) { }
        for (; i != dung_num_wall_downnorth_spiral_stairs; i += 2, t += 0x101)
        {
            int pos = Get_dung_inter_starcases(i >> 1);
            WriteAttr2(pos + XY(1, 0), 0x5e5e);
            WriteAttr2(pos + XY(1, 1), t);
            WriteAttr2(pos + XY(1, 2), 0);
            WriteAttr2(pos + XY(1, 3), 0);
        }
        for (; i != dung_num_wall_downnorth_spiral_stairs_2; i += 2, t += 0x101)
        {
            int pos = Get_dung_inter_starcases(i >> 1);
            WriteAttr2(pos + XY(1, 0), 0x5f5f);
            WriteAttr2(pos + XY(1, 1), t);
            WriteAttr2(pos + XY(1, 2), 0);
            WriteAttr2(pos + XY(1, 3), 0);
        }
    }

    public static int RoomDraw_FlagDoorsAndGetFinalType(byte direction, byte door_type, ushort dsto)
    {
        int slot = dung_cur_door_idx >> 1;
        Set_dung_door_direction(slot, direction);
        Set_dung_door_tilemap_address(slot, (ushort)(dsto * 2));
        Set_door_type_and_slot(slot, (ushort)(slot << 8 | door_type));

        byte door_type_remapped = door_type;
        // port: Game.NoSword, a curtain the sword slashes is open from the start
        if (door_type == kDoorType_Slashable && GameHost.Items.CurtainsOpen)
            SetDoorIncl(DoorBit(slot, slot & 7));

        // port: in a mod's room every slot keeps its state (the game: the first 4 of its 8)
        if ((RoomStore.AllDoors(dungeon_room_index) || (slot & 7) < 4) && DoorInclOpen(DoorBit(slot, slot & 7)))
        {
            if ((door_type == kDoorType_ShuttersTwoWay || door_type == kDoorType_Shutter) && dung_flag_trapdoors_down != 0)
                goto dont_mark_opened;
            door_type_remapped = kDoorTypeRemap[door_type >> 1];

            if (door_type != kDoorType_ShuttersTwoWay && door_type != kDoorType_Shutter &&
                door_type >= kDoorType_InvisibleDoor && door_type != kDoorType_RegularDoor33 && door_type != kDoorType_WarpRoomDoor)
                SetDoorOpened(DoorBit(slot, slot));
        }
    dont_mark_opened:
        dung_cur_door_idx = (ushort)(slot * 2 + 2);

        if (door_type_remapped == kDoorType_Slashable || door_type_remapped == kDoorType_WaterfallTunnel)
            return 0x100 | door_type_remapped;

        if (door_type != kDoorType_InvisibleDoor)
            return door_type_remapped;

        invisible_door_dir_and_index_x2 = (ushort)((slot << 8 | direction) * 2);
        SetDoorIncl(DoorBit(slot, slot));
        return kDoorType_Regular;
    }

    // ========== Door drawing helpers ==========
    public static void RoomDraw_MakeDoorPartsHighPriority_Y(ushort dsto)
    {
        // C: always writes to dung_bg2[] directly, NOT through dung_line_ptrs_row0
        for (int i = 0; i < 7; i++)
        {
            int idx = dsto + XY(0, i);
            Set_dung_bg2(idx + 0, (ushort)(Get_dung_bg2(idx + 0) | 0x2000));
            Set_dung_bg2(idx + 1, (ushort)(Get_dung_bg2(idx + 1) | 0x2000));
            Set_dung_bg2(idx + 2, (ushort)(Get_dung_bg2(idx + 2) | 0x2000));
            Set_dung_bg2(idx + 3, (ushort)(Get_dung_bg2(idx + 3) | 0x2000));
        }
    }

    public static void RoomDraw_MakeDoorPartsHighPriority_X(ushort dsto)
    {
        // C: always writes to dung_bg2[] directly, NOT through dung_line_ptrs_row0
        for (int i = 0; i < 5; i++)
        {
            int idx = dsto + i;
            Set_dung_bg2(idx + XY(0, 0), (ushort)(Get_dung_bg2(idx + XY(0, 0)) | 0x2000));
            Set_dung_bg2(idx + XY(0, 1), (ushort)(Get_dung_bg2(idx + XY(0, 1)) | 0x2000));
            Set_dung_bg2(idx + XY(0, 2), (ushort)(Get_dung_bg2(idx + XY(0, 2)) | 0x2000));
            Set_dung_bg2(idx + XY(0, 3), (ushort)(Get_dung_bg2(idx + XY(0, 3)) | 0x2000));
        }
    }

    // C: dungeon.c:3414 - Sets priority from top of tilemap column down to door position
    public static void RoomDraw_MakeDoorHighPriority_North(ushort dsto)
    {
        ushort dsto_org = dsto;
        dsto = (ushort)(dsto & (0xF07F >> 1));
        do
        {
            Set_dung_bg2(dsto + 0, (ushort)(Get_dung_bg2(dsto + 0) | 0x2000));
            Set_dung_bg2(dsto + 1, (ushort)(Get_dung_bg2(dsto + 1) | 0x2000));
            Set_dung_bg2(dsto + 2, (ushort)(Get_dung_bg2(dsto + 2) | 0x2000));
            Set_dung_bg2(dsto + 3, (ushort)(Get_dung_bg2(dsto + 3) | 0x2000));
            dsto = (ushort)(dsto + XY(0, 1));
        } while (dsto != dsto_org);
    }

    // C: dungeon.c:3426 - Sets priority from door position down to bottom of column
    public static void RoomDraw_MakeDoorHighPriority_South(ushort dsto)
    {
        do
        {
            Set_dung_bg2(dsto + 0, (ushort)(Get_dung_bg2(dsto + 0) | 0x2000));
            Set_dung_bg2(dsto + 1, (ushort)(Get_dung_bg2(dsto + 1) | 0x2000));
            Set_dung_bg2(dsto + 2, (ushort)(Get_dung_bg2(dsto + 2) | 0x2000));
            Set_dung_bg2(dsto + 3, (ushort)(Get_dung_bg2(dsto + 3) | 0x2000));
            dsto = (ushort)(dsto + XY(0, 1));
        } while ((dsto & 0x7c0) != 0);
    }

    // C: dungeon.c:3436 - Sets priority from left edge to door position
    public static void RoomDraw_MakeDoorHighPriority_West(ushort dsto)
    {
        ushort dsto_org = dsto;
        dsto = (ushort)(dsto & 0xffe0);
        do
        {
            Set_dung_bg2(dsto + XY(0, 0), (ushort)(Get_dung_bg2(dsto + XY(0, 0)) | 0x2000));
            Set_dung_bg2(dsto + XY(0, 1), (ushort)(Get_dung_bg2(dsto + XY(0, 1)) | 0x2000));
            Set_dung_bg2(dsto + XY(0, 2), (ushort)(Get_dung_bg2(dsto + XY(0, 2)) | 0x2000));
            Set_dung_bg2(dsto + XY(0, 3), (ushort)(Get_dung_bg2(dsto + XY(0, 3)) | 0x2000));
            dsto = (ushort)(dsto + XY(1, 0));
        } while (dsto != dsto_org);
    }

    // C: dungeon.c:3448 - Sets priority from door position to right edge
    public static void RoomDraw_MakeDoorHighPriority_East(ushort dsto)
    {
        do
        {
            Set_dung_bg2(dsto + XY(0, 0), (ushort)(Get_dung_bg2(dsto + XY(0, 0)) | 0x2000));
            Set_dung_bg2(dsto + XY(0, 1), (ushort)(Get_dung_bg2(dsto + XY(0, 1)) | 0x2000));
            Set_dung_bg2(dsto + XY(0, 2), (ushort)(Get_dung_bg2(dsto + XY(0, 2)) | 0x2000));
            Set_dung_bg2(dsto + XY(0, 3), (ushort)(Get_dung_bg2(dsto + XY(0, 3)) | 0x2000));
            dsto = (ushort)(dsto + 1);
        } while ((dsto & 0x1f) != 0);
    }

    // C: dungeon.c:3256 - Draws curtain/slashable door on north side
    public static void RoomDraw_NorthCurtainDoor(ushort dsto)
    {
        int rv = RoomDraw_FlagDoorsAndGetFinalType(0, kDoorType_Slashable, dsto);
        if ((rv & 0x100) != 0)
            RoomDraw_4x4(0x78a, dsto);
        else
            RoomDraw_4x4(kDoorTypeSrcData[rv >> 1], dsto);
    }

    /// <summary>
    /// Port (modding): in a mod's room a trap shutter (0x48 / 0x4A: a one-way door, open until Link has gone through)
    /// looks like a regular door (the game draws its open state
    /// as the big door's arch); its door slot keeps the game's type, so it shuts as the game's shutter. The game's
    /// rooms: drawn as the game does.
    /// </summary>
    private static bool TrapLooksRegular(byte door_type) =>
        (door_type == kDoorType_ShutterTrapUR || door_type == kDoorType_ShutterTrapDL) && !RoomStore.IsGameRoom(dungeon_room_index);

    /// <summary>Port (modding): the regular door's tiles at a door place of side <paramref name="side"/> (0 top, 1 bottom,
    /// 2 left, 3 right), on the layer being drawn, as RoomDraw_OneSidedShutters_* draw them.</summary>
    private static void RegularDoorTiles(int side, int dsto)
    {
        int t = kDoorType_Regular >> 1;
        switch (side)
        {
            case 0:
                for (int j = 0; j < 4; j++, dsto++)
                    for (int r = 0; r < 3; r++) DstWrite(dsto + XY(0, r), SrcPtrRead(kDoorTypeSrcData[t], j * 3 + r));
                break;
            case 1:
                for (int j = 0; j < 4; j++, dsto++)
                    for (int r = 0; r < 3; r++) DstWrite(dsto + XY(0, 1 + r), SrcPtrRead(kDoorTypeSrcData2[t], j * 3 + r));
                break;
            case 2:
                for (int j = 0; j < 3; j++, dsto++)
                    for (int r = 0; r < 4; r++) DstWrite(dsto + XY(0, r), SrcPtrRead(kDoorTypeSrcData3[t], j * 4 + r));
                break;
            default:
                for (int j = 0, d = dsto + 1; j < 3; j++, d++)
                    for (int r = 0; r < 4; r++) DstWrite(d + XY(0, r), SrcPtrRead(kDoorTypeSrcData4[t], j * 4 + r));
                break;
        }
    }

    // C: dungeon.c:3307 - High range north door (inter-supertile)
    public static void RoomDraw_HighRangeDoor_North(byte door_type, ushort dsto, int pos_enum)
    {
        if (pos_enum >= 6 && door_type != kDoorType_WarpRoomDoor)
        {
            ushort bak = dung_cur_door_idx;
            dung_cur_door_idx = TwinDoorIdx(dung_cur_door_idx);   // port: a mod's room: its next free slot
            RoomDraw_OneSidedLowerShutters_South(door_type, (ushort)(kDoorPositionToTilemapOffs_Down[pos_enum - 6] / 2));
            dung_cur_door_idx = bak;
        }
        byte t = (byte)RoomDraw_FlagDoorsAndGetFinalType(0, door_type, dsto);
        if (t == kDoorType_ShutterTrapUR || t == kDoorType_ShutterTrapDL)
        {
            int new_type = (t == kDoorType_ShutterTrapUR) ? kDoorType_RegularDoor33 : kDoorType_Shutter;
            int ii = (dung_cur_door_idx >> 1) - 1;
            Set_door_type_and_slot(ii, (ushort)(ii << 8 | new_type));
            t = (byte)new_type;
        }
        if (TrapLooksRegular(door_type)) { RegularDoorTiles(0, dsto); return; }   // port: a mod's room's one-way door
        ushort dsto_org = dsto;
        ushort srcOff = kDoorTypeSrcData[t >> 1];
        for (int i = 0; i < 4; i++)
        {
            Set_dung_bg2(dsto + XY(0, 0), SrcPtrRead(srcOff, i * 3 + 0));
            Set_dung_bg1(dsto + XY(0, 1), SrcPtrRead(srcOff, i * 3 + 1));
            Set_dung_bg1(dsto + XY(0, 2), SrcPtrRead(srcOff, i * 3 + 2));
            dsto++;
        }
        if (door_type != kDoorType_WarpRoomDoor)
            RoomDraw_MakeDoorHighPriority_North(dsto_org);
        Door_PrioritizeCurDoor();
    }

    // C: dungeon.c:3334 - Lower shutters south (inter-supertile)
    public static void RoomDraw_OneSidedLowerShutters_South(byte door_type, ushort dsto)
    {
        byte t = (byte)RoomDraw_FlagDoorsAndGetFinalType(1, door_type, dsto);
        if (t == kDoorType_ShutterTrapUR || t == kDoorType_ShutterTrapDL)
        {
            int new_type = (t == kDoorType_ShutterTrapUR) ? kDoorType_Shutter : kDoorType_RegularDoor33;
            int ii = (dung_cur_door_idx >> 1) - 1;
            Set_door_type_and_slot(ii, (ushort)(ii << 8 | new_type));
            t = (byte)new_type;
        }
        if (TrapLooksRegular(door_type)) { RegularDoorTiles(1, dsto); return; }   // port: a mod's room's one-way door
        ushort dsto_org = dsto;
        ushort srcOff = kDoorTypeSrcData2[t >> 1];
        for (int i = 0; i < 4; i++)
        {
            Set_dung_bg1(dsto + XY(0, 1), SrcPtrRead(srcOff, i * 3 + 0));
            Set_dung_bg1(dsto + XY(0, 2), SrcPtrRead(srcOff, i * 3 + 1));
            Set_dung_bg2(dsto + XY(0, 3), SrcPtrRead(srcOff, i * 3 + 2));
            dsto++;
        }
        RoomDraw_MakeDoorHighPriority_South((ushort)(dsto_org + XY(0, 4)));
        Door_PrioritizeCurDoor();
    }

    // C: dungeon.c:3354 - High range west door (inter-supertile)
    public static void RoomDraw_HighRangeDoor_West(byte door_type, ushort dsto, int pos_enum)
    {
        if (pos_enum >= 6)
        {
            ushort bak = dung_cur_door_idx;
            dung_cur_door_idx = TwinDoorIdx(dung_cur_door_idx);   // port: a mod's room: its next free slot
            RoomDraw_OneSidedLowerShutters_East(door_type, (ushort)(kDoorPositionToTilemapOffs_Right[pos_enum - 6] / 2));
            dung_cur_door_idx = bak;
        }
        byte t = (byte)RoomDraw_FlagDoorsAndGetFinalType(2, door_type, dsto);
        if (t == kDoorType_ShutterTrapUR || t == kDoorType_ShutterTrapDL)
        {
            int new_type = (t == kDoorType_ShutterTrapUR) ? kDoorType_Shutter : kDoorType_RegularDoor33;
            int ii = (dung_cur_door_idx >> 1) - 1;
            Set_door_type_and_slot(ii, (ushort)(ii << 8 | new_type));
            t = (byte)new_type;
        }
        if (TrapLooksRegular(door_type)) { RegularDoorTiles(2, dsto); return; }   // port: a mod's room's one-way door
        ushort dsto_org = dsto;
        ushort srcOff = kDoorTypeSrcData3[t >> 1];
        Set_dung_bg2(dsto + XY(0, 0), SrcPtrRead(srcOff, 0));
        Set_dung_bg2(dsto + XY(0, 1), SrcPtrRead(srcOff, 1));
        Set_dung_bg2(dsto + XY(0, 2), SrcPtrRead(srcOff, 2));
        Set_dung_bg2(dsto + XY(0, 3), SrcPtrRead(srcOff, 3));
        dsto++;
        for (int i = 0; i < 2; i++)
        {
            Set_dung_bg1(dsto + XY(0, 0), SrcPtrRead(srcOff, 4 + i * 4 + 0));
            Set_dung_bg1(dsto + XY(0, 1), SrcPtrRead(srcOff, 4 + i * 4 + 1));
            Set_dung_bg1(dsto + XY(0, 2), SrcPtrRead(srcOff, 4 + i * 4 + 2));
            Set_dung_bg1(dsto + XY(0, 3), SrcPtrRead(srcOff, 4 + i * 4 + 3));
            dsto++;
        }
        RoomDraw_MakeDoorHighPriority_West(dsto_org);
        Door_PrioritizeCurDoor();
    }

    // C: dungeon.c:3388 - Lower shutters east (inter-supertile)
    public static void RoomDraw_OneSidedLowerShutters_East(byte door_type, ushort dsto)
    {
        byte t = (byte)RoomDraw_FlagDoorsAndGetFinalType(3, door_type, dsto);
        if (t == kDoorType_ShutterTrapUR || t == kDoorType_ShutterTrapDL)
        {
            int new_type = (t == kDoorType_ShutterTrapUR) ? kDoorType_RegularDoor33 : kDoorType_Shutter;
            int ii = (dung_cur_door_idx >> 1) - 1;
            Set_door_type_and_slot(ii, (ushort)(ii << 8 | new_type));
            t = (byte)new_type;
        }
        if (TrapLooksRegular(door_type)) { RegularDoorTiles(3, dsto); return; }   // port: a mod's room's one-way door
        ushort dst_org = dsto;
        ushort srcOff = kDoorTypeSrcData4[t >> 1];
        for (int i = 0; i < 2; i++)
        {
            Set_dung_bg1(dsto + XY(1, 0), SrcPtrRead(srcOff, i * 4 + 0));
            Set_dung_bg1(dsto + XY(1, 1), SrcPtrRead(srcOff, i * 4 + 1));
            Set_dung_bg1(dsto + XY(1, 2), SrcPtrRead(srcOff, i * 4 + 2));
            Set_dung_bg1(dsto + XY(1, 3), SrcPtrRead(srcOff, i * 4 + 3));
            dsto++;
        }
        Set_dung_bg2(dsto + XY(1, 0), SrcPtrRead(srcOff, 8 + 0));
        Set_dung_bg2(dsto + XY(1, 1), SrcPtrRead(srcOff, 8 + 1));
        Set_dung_bg2(dsto + XY(1, 2), SrcPtrRead(srcOff, 8 + 2));
        Set_dung_bg2(dsto + XY(1, 3), SrcPtrRead(srcOff, 8 + 3));
        RoomDraw_MakeDoorHighPriority_East((ushort)(dst_org + XY(4, 0)));
        Door_PrioritizeCurDoor();
    }
}
