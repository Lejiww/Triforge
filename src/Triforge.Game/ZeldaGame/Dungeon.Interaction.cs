using System;

namespace Triforge.ZeldaGame;

using static Ram;
using static Misc;

/// <summary>dungeon.c: what Link touches: tiles, chests, water, push blocks, stairs, torches.</summary>
public static partial class Dungeon
{
    // ========== Tile interaction ==========
    public static ushort Dungeon_CheckForAndIDLiftableTile()
    {
        if (LooseThings.Here != null && LooseThings.Here.LiftableAt(link_x_coord + kDungeon_QueryIfTileLiftable_x[link_direction_facing >> 1],
                link_y_coord + kDungeon_QueryIfTileLiftable_y[link_direction_facing >> 1], LooseThings.Level) is >= 0 and var loose)
            return (ushort)(loose == 0 ? 0xffff : loose);   // port: tiles a mod brought
        ushort x = (ushort)((link_x_coord + kDungeon_QueryIfTileLiftable_x[link_direction_facing >> 1]) & 0x1f8);
        ushort y = (ushort)((link_y_coord + kDungeon_QueryIfTileLiftable_y[link_direction_facing >> 1]) & 0x1f8);
        ushort xy = (ushort)((y << 3) | (x >> 3) | (link_is_on_lower_level != 0 ? 0x1000 : 0x0));

        byte attr = Get_dung_bg2_attr_table(xy);
        if ((attr & 0xf0) != 0x70)
            return 0xffff;

        ushort rt = ObjectSlots.State(ObjectSlots.At(xy, attr));
        if (rt == 0)
            return 0xffff;
        if ((rt & 0xf0f0) == 0x2020)
            return 0x55;
        return kDungeon_QueryIfTileLiftable_rv[rt & 0xf];
    }
    public static void Dungeon_PushBlock_Handler()
    {
        while (dung_misc_objs_index != dung_index_of_torches_start)
        {
            int k = dung_misc_objs_index >> 1;
            int st = ObjectSlots.State(k);
            if (st == 1)
            {
                RoomDraw_16x16Single((byte)(k * 2));
                Set_dung_object_tilemap_pos(k, (ushort)(Get_dung_object_tilemap_pos(k) + kPushBlockMoveDistances[push_block_direction >> 1]));
                ObjectSlots.SetState(k, 2);
            }
            else if (st == 2)
            {
                PushBlock_Slide((byte)(k * 2));

                if (ObjectSlots.State(dung_misc_objs_index >> 1) == 3)
                {
                    PushBlock_CheckForPit((byte)dung_misc_objs_index);
                    ObjectSlots.SetState(dung_misc_objs_index >> 1,
                        (ushort)(ObjectSlots.State(dung_misc_objs_index >> 1) + 1));
                }
            }
            else if (st == 4)
            {
                PushBlock_HandleFalling((byte)(k * 2));
            }
            dung_misc_objs_index += 2;
        }
    }

    // C: dungeon.c:5490
    public static void PushBlock_CheckForPit(byte y)
    {
        y >>= 1;
        if ((Get_dung_object_tilemap_pos(y) & 0x4000) == 0)
            dung_flag_movable_block_was_pushed ^= 1;
        if (DungBigRoom.BlockLandsInOtherPart(y))
            return;   // port: a mod's big room: pushed across a seam, the block lands in the part past it

        int p = (Get_dung_object_tilemap_pos(y) & 0x3fff) >> 1;
        byte attr = Get_dung_bg2_attr_table(p);
        if (attr == 0x20)
        {  // fall into pit
            sound_effect_1 = 0x20;
            int k = Get_dung_object_pos_in_objdata(y) >> 2;
            if ((Get_dung_object_pos_in_objdata(y) & RoomStore.ExtSlot) != 0)   // port: a mod's room's block
            {
                RoomStore.SetBlock(Get_dung_object_pos_in_objdata(y), RoomStore.TravelRoom(0, dungeon_room_index, Get_dung_hdr_travel_destinations(0), true),
                                   Get_dung_object_tilemap_pos(y));
                return;
            }
            WriteRamWord(0xf940 + k * 4 + 0, Get_dung_hdr_travel_destinations(0));  // movable_block_datas[k].room
            WriteRamWord(0xf940 + k * 4 + 2, Get_dung_object_tilemap_pos(y));       // movable_block_datas[k].tilemap
            return;
        }

        int i = (Get_index_of_changable_dungeon_objs(1) - 1) == y ? 1 : 0;
        Set_index_of_changable_dungeon_objs(i, 0);

        if (attr == 0x23)
        {
            related_to_trapdoors_somehow = (ushort)(dung_flag_trapdoors_down ^ 1);
            ObjectSlots.SetState(y, 4);
        }
        else
        {
            ObjectSlots.SetState(y, 0xffff);
        }
        DungBigRoom.BlockRests(y, dungeon_room_index, p);   // port: a mod's big room: to be put back
        ObjectSlots.BlockCovers(p);   // port: for a mod that asks for the plate under it
        Dungeon_Store2x2((ushort)p, 0x922, 0x932, 0x923, 0x933, 0x27);
    }

    // C: dungeon.c:8447
    public static void PushBlock_HandleFalling(byte y)
    {
        y >>= 1;

        if (!sign8(--pushedblocks_maybe_timeout))
            return;

        pushedblocks_maybe_timeout = 9;

        if (++pushedblocks_some_index == 4)
        {
            ObjectSlots.SetState(y, (ushort)(ObjectSlots.State(y) & 0xff00));  // BYTE(dung_replacement_tile_state[y]) = 0
            pushedblocks_some_index = 0;
            int i = (Get_index_of_changable_dungeon_objs(1) - 1) == y ? 1 : 0;
            Set_index_of_changable_dungeon_objs(i, 0);
        }
    }

    public static void RoomDraw_16x16Single(byte index)
    {
        int idx = index >> 1;
        ushort pos = (ushort)((Get_dung_object_tilemap_pos(idx) & 0x3fff) >> 1);
        Dungeon_Store2x2(pos,
            Get_replacement_tilemap_UL(idx),
            Get_replacement_tilemap_LL(idx),
            Get_replacement_tilemap_UR(idx),
            Get_replacement_tilemap_LR(idx),
            Get_attributes_for_tile(Get_replacement_tilemap_LR(idx) & 0x3ff));
    }
    public static byte Dungeon_LiftAndReplaceLiftable(ref Point16U pt)
    {
        ushort x = (ushort)(link_x_coord + kDungeon_QueryIfTileLiftable_x[link_direction_facing >> 1]);
        ushort y = (ushort)(link_y_coord + kDungeon_QueryIfTileLiftable_y[link_direction_facing >> 1]);
        pt.x = x;
        pt.y = y;
        if (LooseThings.Here != null && LooseThings.Here.Lift(x, y, LooseThings.Level, ref pt) is >= 0 and var loose)
            return (byte)loose;   // port: tiles a mod brought

        R16 = y;
        R18 = x;

        x &= 0x1f8;
        y &= 0x1f8;
        ushort xy = (ushort)((y << 3) | (x >> 3) | (link_is_on_lower_level != 0 ? 0x1000 : 0x0));

        byte attr = Get_dung_bg2_attr_table(xy);
        attr = (byte)ObjectSlots.At(xy, attr);
        ushort rt = ObjectSlots.State(attr);

        if ((rt & 0xf0f0) == 0x1010)
        {
            LooseThings.Here?.GameLifted(pt.x, pt.y, LooseThings.Level);   // port
            dung_misc_objs_index = (ushort)(attr * 2);
            RevealPotItem(xy, Get_dung_object_tilemap_pos(attr));
            RoomDraw_16x16Single((byte)dung_misc_objs_index);
            ManipBlock_Something(ref pt);
            GameHost.Events.OnTerrainBroken(Breakables.Pot, pt.x, pt.y);   // port: mods (a pot lifted)
            return (byte)kDungeon_QueryIfTileLiftable_rv[rt & 0xf];
        }
        else if ((rt & 0xf0f0) == 0x2020)
        {
            return ThievesAttic_DrawLightenedHole(xy, (ushort)((attr - (rt & 0xf)) * 2), ref pt);
        }
        else
        {
            return 0;
        }
    }
    public static byte ThievesAttic_DrawLightenedHole(ushort pos6, ushort a, ref Point16U pt)
    {
        dung_misc_objs_index = a;
        RevealPotItem(pos6, Get_dung_object_tilemap_pos(a >> 1));
        RoomDraw_16x16Single((byte)a);
        RoomDraw_16x16Single((byte)(a + 2));
        RoomDraw_16x16Single((byte)(a + 4));
        RoomDraw_16x16Single((byte)(a + 6));
        ManipBlock_Something(ref pt);
        return 0x55;
    }
    /// <summary>Port: the pot at a world place is taken off the floor (Lifting), as above for the one before Link. Its tile type; 0: none there.</summary>
    internal static byte LiftPot(int x, int y, ref Point16U pt)
    {
        ushort at = (ushort)((y & 0x1f8) << 3 | (x & 0x1f8) >> 3 | (link_is_on_lower_level != 0 ? 0x1000 : 0));
        byte tile = Get_dung_bg2_attr_table(at);
        int slot = (tile & 0xf0) == 0x70 ? ObjectSlots.At(at, tile) : -1;
        if (slot < 0 || (ObjectSlots.State(slot) & 0xf0f0) != 0x1010)
            return 0;
        int kind = ObjectSlots.State(slot) & 0xf;
        LooseThings.Here?.GameLifted(x, y, LooseThings.Level);
        dung_misc_objs_index = (ushort)(slot * 2);
        RevealPotItem(at, Get_dung_object_tilemap_pos(slot));
        RoomDraw_16x16Single((byte)dung_misc_objs_index);
        ManipBlock_Something(ref pt);
        GameHost.Events.OnTerrainBroken(Breakables.Pot, pt.x, pt.y);
        return (byte)kDungeon_QueryIfTileLiftable_rv[kind];
    }

    public static byte HandleItemTileAction_Dungeon(ushort x, ushort y)
    {
        if ((link_item_in_hand & 2) == 0 && !(ParallelWorlds.Of123 && (value_computed_for_player_oam & 0x27) != 0))   // 21:FC70: its sword breaks pots
        {
            if ((enhanced_features0 & Features.kFeatures0_BreakPotsWithSword) == 0 ||
                button_b_frames == 0 ||
                GearStory.Sword == 1 && (enhanced_features0 & Features.kFeatures0_PotsWithFirstSword) == 0)   // port: the first sword too
                return 0;
        }
        ushort pos = (ushort)((y & 0x1f8) * 8 + x + (link_is_on_lower_level != 0 ? 0x1000 : 0));
        byte tile = Get_dung_bg2_attr_table(pos);
        if ((tile & 0xf0) == 0x70)
        {
            int slot = ObjectSlots.At(pos, tile);
            ushort tile2 = ObjectSlots.State(slot);
            if ((tile2 & 0xf0f0) == 0x4040)
            {
                // Hammer peg - only hammers
                if ((link_item_in_hand & 2) == 0)
                    return 0;
                dung_misc_objs_index = (ushort)(slot * 2);
                GameHost.Events.OnPegPounded((link_x_coord & 0xfe00) + ((Get_dung_object_tilemap_pos(slot) & 0x7e) << 2) + 8, (link_y_coord & 0xfe00) + ((Get_dung_object_tilemap_pos(slot) & 0x1f80) >> 4) + 8);   // port: mods
                RoomDraw_16x16Single((byte)dung_misc_objs_index);
                sound_effect_1 = 0x11;
            }
            else if ((tile2 & 0xf0f0) == 0x1010)
            {
                if (ParallelWorlds.Of123 && link_player_handler_state == Player.kPlayerState_StartDash && link_direction_facing == 2)
                    link_y_coord -= 2;   // 21:FCC0
                // Pot
                dung_misc_objs_index = (ushort)(slot * 2);
                RevealPotItem(pos, Get_dung_object_tilemap_pos(slot));
                RoomDraw_16x16Single((byte)dung_misc_objs_index);
                Point16U pt = default;
                ManipBlock_Something(ref pt);
                g_ram[0xB9C] |= 0x80; // BYTE(dung_secrets_unk1)
                Sprite.Sprite_SpawnImmediatelySmashedTerrain(1, pt.x, pt.y);
                Ancilla.AncillaAdd_BushPoof(pt.x, pt.y);
                GameHost.Events.OnTerrainBroken(Breakables.Pot, pt.x, pt.y);   // port: mods
            }
        }
        return 0;
    }
    public static void ManipBlock_Something(ref Point16U pt)
    {
        ushort pos = Get_dung_object_tilemap_pos(dung_misc_objs_index >> 1);
        pt.x = (ushort)((link_x_coord & 0xfe00) | ((pos & 0x007e) << 2));
        pt.y = (ushort)((link_y_coord & 0xfe00) | ((pos & 0x1f80) >> 4));
    }

    public static void RevealPotItem(ushort pos6, ushort pos4)
    {
        g_ram[0xB9C] = 0; // BYTE(dung_secrets_unk1)
        if (PotFinds.Reveal(pos4))
            return;   // port: a mod's (Game.Events.World.PotOpening)

        // src_ptr = kDungeonSecrets + WORD(kDungeonSecrets[dungeon_room_index * 2])
        byte[] srcPtr = Assets.g_asset_ptrs[Assets.kDungeonSecrets_idx];
        int baseOff = Assets.g_asset_offsets[Assets.kDungeonSecrets_idx];
        int srcOff = baseOff + RoomStore.Secrets(dungeon_room_index);   // port: or a mod's room

        int index = 0;
        for (;;)
        {
            ushort test_pos = BitConverter.ToUInt16(srcPtr, srcOff);
            if (test_pos == 0xffff)
                return;
            if (test_pos == pos4)
                break;
            srcOff += 3;
            index++;
        }

        byte data = srcPtr[srcOff + 2];
        if (data == 0)
            return;

        if (data < 0x80)
        {
            if (data != 8 && index >= 16)   // port: a mod's room's pots past the 16th
            {
                if (!RoomStore.TakeFromPot(dungeon_room_index, index))
                    return;
            }
            else if (data != 8)
            {
                ushort mask = (ushort)(1 << index);
                ushort pr = Get_pots_revealed_in_room(dungeon_room_index);
                if ((pr & mask) != 0)
                    return;
                Set_pots_revealed_in_room(dungeon_room_index, (ushort)(pr | mask));
            }
            g_ram[0xB9C] |= data; // BYTE(dung_secrets_unk1)
        }
        else if (data != 0x88)
        {
            int j = ObjectSlots.At(pos6, Get_dung_bg2_attr_table(pos6));
            int k = j - (ObjectSlots.State(j) & 0xf);
            dung_misc_objs_index = (ushort)(2 * k);
            sound_effect_2 = 0x1b;
            int src = 0;
            for (int i = 0; i < 4; i++, k++, src += 4)
            {
                Set_replacement_tilemap_UL(k, SrcPtrRead(0x5ba, src + 0));
                Set_replacement_tilemap_LL(k, SrcPtrRead(0x5ba, src + 1));
                Set_replacement_tilemap_UR(k, SrcPtrRead(0x5ba, src + 2));
                Set_replacement_tilemap_LR(k, SrcPtrRead(0x5ba, src + 3));
            }
        }
        else
        {
            int k = dung_misc_objs_index >> 1;
            Set_replacement_tilemap_UL(k, 0xD0B);
            Set_replacement_tilemap_LL(k, 0xD1B);
            Set_replacement_tilemap_UR(k, 0x4D0B);
            Set_replacement_tilemap_LR(k, 0x4D1B);
        }
    }

    public static void Dungeon_UpdateTileMapWithCommonTile(int x, int y, byte v, bool inRoom = false)
    {
        // port: a mod's big room: x, y a place of the world (inRoom: of the current room), whose tiles may be another part's
        int before = vram_upload_offset;
        if (v == 8)
            Dungeon_PrepSpriteInducedDma(x + 16, y, (byte)(v + 2), inRoom);
        Dungeon_PrepSpriteInducedDma(x, y, v, inRoom);
        if (vram_upload_offset == before && DungBigRoom.Active)
            return;   // port: nothing for VRAM
        nmi_load_bg_from_vram = 1;
    }

    private static readonly ushort[] kPrepSpriteInducedDma_Srcs = { 0xe0, 0xade, 0x5aa, 0x198, 0x210, 0x218, 0x1f3a, 0xeaa, 0xeb2, 0x140 };

    public static void Dungeon_PrepSpriteInducedDma(int x, int y, byte v, bool inRoom = false)
    {
        int pos = ((y + 1) & 0x1f8) << 3 | (x & 0x1f8) >> 3;
        ushort srcOff = kPrepSpriteInducedDma_Srcs[v >> 1];
        if (!inRoom && DungBigRoom.Active &&   // port
            DungBigRoom.PutBlock(x, y + 1, SrcPtrRead(srcOff, 0), SrcPtrRead(srcOff, 1), SrcPtrRead(srcOff, 2), SrcPtrRead(srcOff, 3),
                                 Get_attributes_for_tile(SrcPtrRead(srcOff, 3) & 0x3ff)))
            return;
        int off = vram_upload_offset >> 1;
        Set_vram_upload_data(off + 0, Dungeon_MapVramAddr((ushort)(pos + 0)));
        Set_vram_upload_data(off + 3, Dungeon_MapVramAddr((ushort)(pos + 64)));
        Set_vram_upload_data(off + 6, Dungeon_MapVramAddr((ushort)(pos + 1)));
        Set_vram_upload_data(off + 9, Dungeon_MapVramAddr((ushort)(pos + 65)));
        ushort s0 = SrcPtrRead(srcOff, 0);
        ushort s1 = SrcPtrRead(srcOff, 1);
        ushort s2 = SrcPtrRead(srcOff, 2);
        ushort s3 = SrcPtrRead(srcOff, 3);
        byte attr = Get_attributes_for_tile(s3 & 0x3ff);
        Set_dung_bg2_attr_table(pos + XY(0, 0), attr);
        Set_dung_bg2_attr_table(pos + XY(0, 1), attr);
        Set_dung_bg2_attr_table(pos + XY(1, 0), attr);
        Set_dung_bg2_attr_table(pos + XY(1, 1), attr);
        Set_dung_bg2(pos + XY(0, 0), s0);
        Set_dung_bg2(pos + XY(0, 1), s1);
        Set_dung_bg2(pos + XY(1, 0), s2);
        Set_dung_bg2(pos + XY(1, 1), s3);
        Set_vram_upload_data(off + 2, s0);
        Set_vram_upload_data(off + 5, s1);
        Set_vram_upload_data(off + 8, s2);
        Set_vram_upload_data(off + 11, s3);
        Set_vram_upload_data(off + 1, 0x100);
        Set_vram_upload_data(off + 4, 0x100);
        Set_vram_upload_data(off + 7, 0x100);
        Set_vram_upload_data(off + 10, 0x100);
        Set_vram_upload_data(off + 12, 0xffff);
        vram_upload_offset += 24;
    }

    public static void Dungeon_DeleteRupeeTile(ushort x, ushort y)
    {
        if (DungBigRoom.TakeRupees(x, y, 0x190f, Get_attributes_for_tile(0x190f & 0x3ff)))   // port: in another part of a mod's big room
            return;
        int pos = (y & 0x1f8) * 8 | (x & 0x1f8) >> 3;
        int off = vram_upload_offset >> 1;
        Set_vram_upload_data(off + 2, 0x190f);
        Set_vram_upload_data(off + 5, 0x190f);
        Set_dung_bg2(pos + XY(0, 0), 0x190f);
        Set_dung_bg2(pos + XY(0, 1), 0x190f);
        byte attr = Get_attributes_for_tile(0x190f & 0x3ff);
        Set_dung_bg2_attr_table(pos + XY(0, 0), attr);
        Set_dung_bg2_attr_table(pos + XY(0, 1), attr);
        Set_dung_bg2_attr_table(pos + 1, attr);
        Set_dung_bg2_attr_table(pos + 65, attr);
        Set_vram_upload_data(off + 0, Dungeon_MapVramAddr((ushort)(pos + XY(0, 0))));
        Set_vram_upload_data(off + 3, Dungeon_MapVramAddr((ushort)(pos + XY(0, 1))));
        Set_vram_upload_data(off + 1, 0x100);
        Set_vram_upload_data(off + 4, 0x100);
        Set_vram_upload_data(off + 6, 0xffff);
        vram_upload_offset += 24;
        dung_savegame_state_bits |= 0x1000;
        nmi_load_bg_from_vram = 1;
    }

    // ========== Chest ==========
    public static byte OpenChestForItem(byte tile, ref int chest_position)
    {
        if (tile == 0x63)
        {
            ItemOrigin.ChestIndex = -2;   // port: where mods' items come from
            return OpenMiniGameChest(ref chest_position);
        }

        int chest_idx = tile - 0x58, chest_idx_org = chest_idx;
        if (tile == 0x5d && dung_num_bigkey_locks_x2 > 12)   // port: more than 6 chests in a mod's room
            chest_idx = chest_idx_org = RoomStore.ExtChestTouched;

        ushort loc = Get_dung_chest_locations(chest_idx);
        byte data = 0xff;

        if (loc >= 0x8000)
        {
            // big key lock
            if (!HasBigKey())
            {
                dialogue_message_index = 0x7a;
                Misc.Main_ShowTextMessage();
                return 0xff;
            }
            else
            {
                SetChestOpened(chest_idx);   // port: more than 6 chests in a mod's room
                sound_effect_1 = 0x29;
                sound_effect_2 = 0x15;
                ushort pos = (ushort)((loc & 0x7fff) >> 1);

                ushort s0 = SrcPtrRead(dung_floor_2_filler_tiles, 0);
                ushort s1 = SrcPtrRead(dung_floor_2_filler_tiles, 1);
                ushort s2 = SrcPtrRead(dung_floor_2_filler_tiles, 2);
                ushort s3 = SrcPtrRead(dung_floor_2_filler_tiles, 3);
                Set_dung_bg2(pos + 0, s0);
                Set_dung_bg2(pos + 64, s1);
                Set_dung_bg2(pos + 1, s2);
                Set_dung_bg2(pos + 65, s3);

                // afterStoreCrap
                byte attr = (byte)(loc < 0x8000 ? 0x27 : 0x00);
                Set_dung_bg2_attr_table(pos + 0, attr);
                Set_dung_bg2_attr_table(pos + 64, attr);
                Set_dung_bg2_attr_table(pos + 1, attr);
                Set_dung_bg2_attr_table(pos + 65, attr);

                int off = vram_upload_offset >> 1;
                Set_vram_upload_data(off + 0, Dungeon_MapVramAddr(pos));
                Set_vram_upload_data(off + 3, Dungeon_MapVramAddr((ushort)(pos + 64)));
                Set_vram_upload_data(off + 6, Dungeon_MapVramAddr((ushort)(pos + 1)));
                Set_vram_upload_data(off + 9, Dungeon_MapVramAddr((ushort)(pos + 65)));

                Set_vram_upload_data(off + 2, s0);
                Set_vram_upload_data(off + 5, s1);
                Set_vram_upload_data(off + 8, s2);
                Set_vram_upload_data(off + 11, s3);

                Set_vram_upload_data(off + 1, 0x100);
                Set_vram_upload_data(off + 4, 0x100);
                Set_vram_upload_data(off + 7, 0x100);
                Set_vram_upload_data(off + 10, 0x100);

                Set_vram_upload_data(off + 12, 0xffff);

                vram_upload_offset += 24;
                nmi_load_bg_from_vram = 1;
                Dungeon_FlagRoomData_Quadrants();
                if (sound_effect_2 == 0)
                    sound_effect_2 = 14;

                chest_position = loc & 0x7fff;
                return data;
            }
        }
        else
        {
            // Search chest data table
            byte[] chest_data = Assets.GetAssetPtr(Assets.kDungeonRoomChests_idx);
            int off2 = Assets.GetAssetOffset(Assets.kDungeonRoomChests_idx);
            int chest_size = (int)Assets.GetAssetSize(Assets.kDungeonRoomChests_idx);
            for (int i = 0; i < chest_size; i += 3)
            {
                ushort chest_room = BitConverter.ToUInt16(chest_data, off2 + i);
                if ((chest_room & 0x7fff) == dungeon_room_index && --chest_idx < 0)
                {
                    data = chest_data[off2 + i + 2];
                    ItemOrigin.ChestIndex = chest_idx_org;   // port: where mods' items come from
                    if ((chest_room & 0x8000) != 0)
                    {
                        // Big chest - needs big key
                        if (!(ParallelWorlds.On ? ParallelWorlds.HasChestKey : HasBigKey()))
                        {
                            dialogue_message_index = 0x7a;
                            Misc.Main_ShowTextMessage();
                            return 0xff;
                        }
                        SetChestOpened(chest_idx_org);   // port: more than 6 chests in a mod's room
                        OpenBigChest(loc, ref chest_position);
                        return data;
                    }
                    else
                    {
                        SetChestOpened(chest_idx_org);   // port: more than 6 chests in a mod's room
                        ushort pos = (ushort)(loc >> 1);

                        ushort s0 = SrcPtrRead(0x14A4, 0);
                        ushort s1 = SrcPtrRead(0x14A4, 1);
                        ushort s2 = SrcPtrRead(0x14A4, 2);
                        ushort s3 = SrcPtrRead(0x14A4, 3);
                        Set_dung_bg2(pos + 0, s0);
                        Set_dung_bg2(pos + 64, s1);
                        Set_dung_bg2(pos + 1, s2);
                        Set_dung_bg2(pos + 65, s3);

                        byte attr = (byte)(loc < 0x8000 ? 0x27 : 0x00);

                        Set_dung_bg2_attr_table(pos + 0, attr);
                        Set_dung_bg2_attr_table(pos + 64, attr);
                        Set_dung_bg2_attr_table(pos + 1, attr);
                        Set_dung_bg2_attr_table(pos + 65, attr);

                        int off = vram_upload_offset >> 1;
                        Set_vram_upload_data(off + 0, Dungeon_MapVramAddr(pos));
                        Set_vram_upload_data(off + 3, Dungeon_MapVramAddr((ushort)(pos + 64)));
                        Set_vram_upload_data(off + 6, Dungeon_MapVramAddr((ushort)(pos + 1)));
                        Set_vram_upload_data(off + 9, Dungeon_MapVramAddr((ushort)(pos + 65)));

                        Set_vram_upload_data(off + 2, s0);
                        Set_vram_upload_data(off + 5, s1);
                        Set_vram_upload_data(off + 8, s2);
                        Set_vram_upload_data(off + 11, s3);

                        Set_vram_upload_data(off + 1, 0x100);
                        Set_vram_upload_data(off + 4, 0x100);
                        Set_vram_upload_data(off + 7, 0x100);
                        Set_vram_upload_data(off + 10, 0x100);

                        Set_vram_upload_data(off + 12, 0xffff);

                        vram_upload_offset += 24;
                        nmi_load_bg_from_vram = 1;
                        Dungeon_FlagRoomData_Quadrants();
                        if (sound_effect_2 == 0)
                            sound_effect_2 = 14;

                        chest_position = loc & 0x7fff;
                        return data;
                    }
                }
            }
            return 0xff;
        }
    }
    public static void OpenBigChest(ushort loc, ref int chest_position)
    {
        ushort pos = (ushort)(loc >> 1);
        ushort src_off = 0x14C4;

        for (int i = 0; i < 4; i++)
        {
            Set_dung_bg2(pos + XY(i, 0), SrcPtrRead(src_off, i * 3 + 0));
            Set_dung_bg2(pos + XY(i, 1), SrcPtrRead(src_off, i * 3 + 1));
            Set_dung_bg2(pos + XY(i, 2), SrcPtrRead(src_off, i * 3 + 2));
        }

        Misc.Dungeon_PrepOverlayDma_nextPrep(0, loc);
        chest_position = loc + 2;
        WriteAttr2(pos + XY(0, 0), 0x2727);
        WriteAttr2(pos + XY(2, 0), 0x2727);
        WriteAttr2(pos + XY(0, 1), 0x2727);
        WriteAttr2(pos + XY(2, 1), 0x2727);
        WriteAttr2(pos + XY(0, 2), 0x2727);
        WriteAttr2(pos + XY(2, 2), 0x2727);
        Dungeon_FlagRoomData_Quadrants();
        sound_effect_2 = 14;
        nmi_copy_packets_flag = 1;
        byte_7E0B9E = 1;
    }
    public static byte OpenMiniGameChest(ref int chest_position)
    {
        if (minigame_credits == 0)
        {
            dialogue_message_index = 0x163;
            Misc.Main_ShowTextMessage();
            return 0xff;
        }
        if (minigame_credits == 255)
        {
            dialogue_message_index = 0x162;
            Misc.Main_ShowTextMessage();
            return 0xff;
        }
        minigame_credits--;

        int pos = ((link_y_coord - 4) & 0x1f8) * 8;
        pos |= ((link_x_coord + 7) & 0x1f8) >> 3;

        // Check WORD(dung_bg2_attr_table[pos]) == 0x6363
        if (Get_dung_bg2_attr_table(pos) != 0x63 || Get_dung_bg2_attr_table(pos + 1) != 0x63)
        {
            pos--;
            if (Get_dung_bg2_attr_table(pos) != 0x63 || Get_dung_bg2_attr_table(pos + 1) != 0x63)
                pos += 2;
        }

        chest_position = pos * 2;

        // WORD(dung_bg2_attr_table[pos + XY(0,0)]) = 0x202
        Set_dung_bg2_attr_table(pos + XY(0, 0), 0x02);
        Set_dung_bg2_attr_table(pos + XY(0, 0) + 1, 0x02);
        // WORD(dung_bg2_attr_table[pos + XY(0,1)]) = 0x202
        Set_dung_bg2_attr_table(pos + XY(0, 1), 0x02);
        Set_dung_bg2_attr_table(pos + XY(0, 1) + 1, 0x02);

        ushort s0 = SrcPtrRead(0x14A4, 0);
        ushort s1 = SrcPtrRead(0x14A4, 1);
        ushort s2 = SrcPtrRead(0x14A4, 2);
        ushort s3 = SrcPtrRead(0x14A4, 3);

        int pos_wrong = pos + XY(0, 2); // zelda bug
        Set_dung_bg2(pos_wrong + XY(0, 0), s0);
        Set_dung_bg2(pos_wrong + XY(0, 1), s1);
        Set_dung_bg2(pos_wrong + XY(1, 0), s2);
        Set_dung_bg2(pos_wrong + XY(1, 1), s3);

        int off = vram_upload_offset >> 1;
        Set_vram_upload_data(off + 0, Dungeon_MapVramAddr((ushort)(pos + 0)));
        Set_vram_upload_data(off + 3, Dungeon_MapVramAddr((ushort)(pos + 64)));
        Set_vram_upload_data(off + 6, Dungeon_MapVramAddr((ushort)(pos + 1)));
        Set_vram_upload_data(off + 9, Dungeon_MapVramAddr((ushort)(pos + 65)));

        Set_vram_upload_data(off + 2, s0);
        Set_vram_upload_data(off + 5, s1);
        Set_vram_upload_data(off + 8, s2);
        Set_vram_upload_data(off + 11, s3);

        Set_vram_upload_data(off + 1, 0x100);
        Set_vram_upload_data(off + 4, 0x100);
        Set_vram_upload_data(off + 7, 0x100);
        Set_vram_upload_data(off + 10, 0x100);

        Set_vram_upload_data(off + 12, 0xffff);

        vram_upload_offset += 24;

        byte rv;
        ushort r16val = some_menu_ctr;

        int t = Misc.GetRandomNumber();
        bool lastWins = GameHost.World.ChestGameLastWins;   // port: Game.Rules.World
        if (RoomStore.RoomByte(dungeon_room_index, 0))
        {
            t = t & 0xf;
            rv = kDungeon_RupeeChestMinigamePrizes[t & 0xf];
        }
        else if (RoomStore.RoomByte(dungeon_room_index, 0x18))
        {
            t = 0x10 + (t & 0xf);
            rv = kDungeon_RupeeChestMinigamePrizes[0x10 + (t & 0xf)];
        }
        else
        {
            t &= 7;
            if (lastWins)
                t = minigame_credits == 0 && (dung_savegame_state_bits & 0x4000) == 0 ? 7
                    : t == 7 && (t = Misc.GetRandomNumber() & 7) == 7 ? 0 : t;
            if (t >= 2 && t == r16val && !(lastWins && t == 7))
                t = (t + 1) & 7;
            if (lastWins && t == 7 && minigame_credits != 0)
                t = 0;
            if (t == 7)
            {
                if ((dung_savegame_state_bits & 0x4000) != 0)
                    t = 0;
                else
                    dung_savegame_state_bits |= 0x4000;
            }
            rv = kDungeon_MinigameChestPrizes1[t];
        }
        some_menu_ctr = (byte)t;
        nmi_load_bg_from_vram = 1;
        sound_effect_2 = (byte)(lastWins && t == 7 ? 0x1b : 14);   // port: Game.Rules.World
        return rv;
    }
    public static ushort RoomTag_BuildChestStripes(ushort pos, ushort y)
    {
        pos = (ushort)(pos + Get_dung_chest_locations(y >> 1));
        ushort val = (ushort)(((pos & 0x40) << 4) | ((pos & 0x303f) >> 1) | ((pos & 0xf80) >> 2));
        return swap16(val);
    }

    // ========== Water ==========
    public static void Dungeon_SetAttrForActivatedWaterOff()
    {
        CGWSEL_copy = 2;
        CGADSUB_copy = 0x32;
        TS_copy = 0;
        W12SEL_copy = 0;
        dung_hdr_collision = 0;
        TMW_copy = TSW_copy = 0;
        for (int j = 0; j != dung_num_inroom_upnorth_stairs_water; j += 2)
        {
            int dsto = Get_dung_stairs_table_1(j >> 1);
            WriteAttr2(dsto + XY(1, 1), 0x1d1d);
            WriteAttr2(dsto + XY(1, 2), 0x1d1d);
        }
        for (int j = 0; j != dung_num_inroom_upsouth_stairs_water; j += 2)
        {
            int dsto = Get_dung_stairs_table_2(j >> 1);
            WriteAttr2(dsto + XY(1, 1), 0x1d1d);
            WriteAttr2(dsto + XY(1, 2), 0x1d1d);
        }
        flag_update_cgram_in_nmi++;
        subsubmodule_index++;
    }
    public static void Dungeon_FloodSwampWater_PrepTileMap()
    {
        WaterFlood_BuildOneQuadrantForVRAM();
        dung_cur_quadrant_upload += 4;
        if (++subsubmodule_index == 6)
        {
            dung_cur_quadrant_upload = 0;
            subsubmodule_index = 0;
            submodule_index = 0;
        }
    }
    public static void Dungeon_SetAttrForActivatedWater()
    {
        TMW_copy = TSW_copy = 0;
        for (int j = 0; j != dung_num_interpseudo_upnorth_stairs; j += 2)
        {
            int dsto = Get_dung_stairs_table_1(j >> 1);
            WriteAttr2(dsto + 0, 0x003);
            WriteAttr2(dsto + 2, 0x300);
            WriteAttr1(dsto + 0, 0xa03);
            WriteAttr1(dsto + 2, 0x30a);
            WriteAttr2(dsto + XY(0, 1), 0x808);
            WriteAttr2(dsto + XY(2, 1), 0x808);
            WriteAttr1(dsto + XY(0, 1), 0x808);
            WriteAttr1(dsto + XY(2, 1), 0x808);
            WriteAttr1(dsto + XY(0, 2), 0x808);
            WriteAttr1(dsto + XY(2, 2), 0x808);
            WriteAttr1(dsto + XY(0, 3), 0x808);
            WriteAttr1(dsto + XY(2, 3), 0x808);
        }
        for (int j = 0; j != dung_num_stairs_wet; j += 2)
        {
            int dsto = Get_dung_stairs_table_2(j >> 1);
            WriteAttr2(dsto + XY(0, 3), 0x003);
            WriteAttr2(dsto + XY(2, 3), 0x300);
            WriteAttr1(dsto + XY(0, 3), 0xa03);
            WriteAttr1(dsto + XY(2, 3), 0x30a);
            WriteAttr2(dsto + XY(0, 2), 0x808);
            WriteAttr2(dsto + XY(2, 2), 0x808);
            WriteAttr1(dsto + XY(0, 0), 0x808);
            WriteAttr1(dsto + XY(2, 0), 0x808);
            WriteAttr1(dsto + XY(0, 1), 0x808);
            WriteAttr1(dsto + XY(2, 1), 0x808);
            WriteAttr1(dsto + XY(0, 2), 0x808);
            WriteAttr1(dsto + XY(2, 2), 0x808);
        }
        submodule_index = 0;
        nmi_boolean = 0;
        subsubmodule_index = 0;
    }

    public static void WaterFlood_BuildOneQuadrantForVRAM()
    {
        TileMapPrep_NotWaterOnTag();
    }

    public static void TileMapPrep_NotWaterOnTag()
    {
        int ofs = (overworld_screen_transition & 0xf) + dung_cur_quadrant_upload;
        int srcBase = kUploadBgSrcs[ofs] / 2;
        int p = 0;
        do
        {
            do
            {
                // UploadVram_32x32 *d = &g_ram[0x1000 + p * 2]; d->row[N].col[M] = d + N*64 + M*2
                int d = 0x1000 + p * 2;
                WriteRamWord(d + 0, Get_dung_bg1(srcBase + XY(0, 0)));    // row0 col0
                WriteRamWord(d + 2, Get_dung_bg1(srcBase + XY(1, 0)));    // row0 col1
                WriteRamWord(d + 64, Get_dung_bg1(srcBase + XY(0, 1)));   // row1 col0
                WriteRamWord(d + 66, Get_dung_bg1(srcBase + XY(1, 1)));   // row1 col1
                WriteRamWord(d + 128, Get_dung_bg1(srcBase + XY(0, 2)));  // row2 col0
                WriteRamWord(d + 130, Get_dung_bg1(srcBase + XY(1, 2)));  // row2 col1
                WriteRamWord(d + 192, Get_dung_bg1(srcBase + XY(0, 3)));  // row3 col0
                WriteRamWord(d + 194, Get_dung_bg1(srcBase + XY(1, 3)));  // row3 col1
                srcBase += 2;
                p += 2;
            } while ((p & 0x1f) != 0);
            srcBase += 224;
            p += 128 - 32;
        } while (p != 0x400);
        g_ram[0x116] = (byte)(kUploadBgDsts[ofs] + 0x10); // BYTE(nmi_load_target_addr)
        nmi_subroutine_index = 1;
        nmi_disable_core_updates = 1;
    }
    // ========== Attributes ==========
    public static void Dungeon_LoadAttribute_Selectable()
    {
        switch (overworld_map_state)
        {
            case 0:
                overworld_map_state = 1;
                dung_draw_width_indicator = dung_draw_height_indicator = 0;
                goto case 1;
            case 1:
                Dungeon_LoadBasicAttribute_full(0x40);
                break;
            case 2:
                Dungeon_LoadObjectAttribute();
                break;
            case 3:
                Dungeon_LoadDoorAttribute();
                break;
            case 4:
                overworld_map_state = 5;
                if (orange_blue_barrier_state != 0)
                    Dungeon_FlipCrystalPegAttribute();
                break;
            case 5:
                break;
        }
    }
    public static void Dungeon_LoadAttributeTable()
    {
        dung_draw_width_indicator = 0;
        dung_draw_height_indicator = 0;
        Dungeon_LoadBasicAttribute_full(0x1000);
        Dungeon_LoadObjectAttribute();
        Dungeon_LoadDoorAttribute();
        if (orange_blue_barrier_state != 0)
            Dungeon_FlipCrystalPegAttribute();
        overworld_map_state = 0;
    }

    private static void Dungeon_LoadBasicAttribute_full(int loops)
    {
        do
        {
            int i = dung_draw_width_indicator / 2;
            byte a0 = Get_attributes_for_tile(Get_dung_bg2(i) & 0x3ff);
            if (a0 >= 0x10 && a0 < 0x1c)
                a0 |= (byte)(Get_dung_bg2(i) >> 14);
            byte a1 = Get_attributes_for_tile(Get_dung_bg2(i + 1) & 0x3ff);
            if (a1 >= 0x10 && a1 < 0x1c)
                a1 |= (byte)(Get_dung_bg2(i + 1) >> 14);
            int j = dung_draw_height_indicator;
            Set_dung_bg2_attr_table(j, a0);
            Set_dung_bg2_attr_table(j + 1, a1);
            dung_draw_height_indicator = (ushort)(j + 2);
            dung_draw_width_indicator = (ushort)(dung_draw_width_indicator + 4);
        } while (--loops != 0);
        if (dung_draw_height_indicator == 0x2000)
            overworld_map_state++;
    }

    private static void WriteAttr1(int j, ushort attr)
    {
        Set_dung_bg1_attr_table(j + 0, (byte)attr);
        Set_dung_bg1_attr_table(j + 1, (byte)(attr >> 8));
    }

    private static void WriteAttr2(int j, ushort attr)
    {
        Set_dung_bg2_attr_table(j + 0, (byte)attr);
        Set_dung_bg2_attr_table(j + 1, (byte)(attr >> 8));
    }

    private static void Dungeon_LoadObjectAttribute()
    {  // 81b967
        for (int i0 = 0; i0 != dung_num_star_shaped_switches; i0 += 2)
        {
            int j = Get_star_shaped_switches_tile(i0 >> 1);
            WriteAttr2(j + XY(0, 0), 0x3b3b);
            WriteAttr2(j + XY(0, 1), 0x3b3b);
        }

        int i = 0, t = 0x3030;
        for (; i != dung_num_inter_room_upnorth_stairs; i += 2, t += 0x101)
        {
            int j = Get_dung_inter_starcases(i >> 1);
            WriteAttr2(j + XY(1, 2), 0);
            WriteAttr2(j + XY(1, 0), 0x2626);
            WriteAttr2(j + XY(1, 1), (ushort)t);
        }
        for (; i != dung_num_wall_upnorth_spiral_stairs; i += 2, t += 0x101)
        {
            int j = Get_dung_inter_starcases(i >> 1);
            WriteAttr2(j + XY(1, 0), 0x5e5e);
            WriteAttr2(j + XY(1, 2), 0x5e5e);
            WriteAttr2(j + XY(1, 3), 0x5e5e);
            WriteAttr2(j + XY(1, 1), (ushort)t);
        }
        for (; i != dung_num_wall_upnorth_spiral_stairs_2; i += 2, t += 0x101)
        {
            int j = Get_dung_inter_starcases(i >> 1);
            WriteAttr2(j + XY(1, 0), 0x5f5f);
            WriteAttr2(j + XY(1, 2), 0x5f5f);
            WriteAttr2(j + XY(1, 3), 0x5f5f);
            WriteAttr2(j + XY(1, 1), (ushort)t);
        }
        for (; i != dung_num_inter_room_upnorth_straight_stairs; i += 2, t += 0x101)
        {
            int j = Get_dung_inter_starcases(i >> 1);
            WriteAttr2(j + XY(1, 0), 0x3838);
            WriteAttr2(j + XY(1, 2), 0);
            WriteAttr2(j + XY(1, 3), 0);
            WriteAttr2(j + XY(1, 1), (ushort)t);
        }
        for (; i != dung_num_inter_room_upsouth_straight_stairs; i += 2, t += 0x101)
        {
            int j = Get_dung_inter_starcases(i >> 1);
            WriteAttr2(j + XY(1, 0), 0);
            WriteAttr2(j + XY(1, 1), 0);
            WriteAttr2(j + XY(1, 2), (ushort)t);
            WriteAttr2(j + XY(1, 3), 0x3939);
        }
        t = (t & 0x707) | 0x3434;
        for (; i != dung_num_inter_room_southdown_stairs; i += 2, t += 0x101)
        {
            int j = Get_dung_inter_starcases(i >> 1);
            WriteAttr2(j + XY(1, 2), (ushort)t);
            WriteAttr2(j + XY(1, 3), 0x2626);
        }
        for (; i != dung_num_wall_downnorth_spiral_stairs; i += 2, t += 0x101)
        {
            int j = Get_dung_inter_starcases(i >> 1);
            WriteAttr2(j + XY(1, 0), 0x5e5e);
            WriteAttr2(j + XY(1, 1), (ushort)t);
            WriteAttr2(j + XY(1, 2), 0x5e5e);
            WriteAttr2(j + XY(1, 3), 0x5e5e);
        }
        for (; i != dung_num_wall_downnorth_spiral_stairs_2; i += 2, t += 0x101)
        {
            int j = Get_dung_inter_starcases(i >> 1);
            WriteAttr2(j + XY(1, 0), 0x5f5f);
            WriteAttr2(j + XY(1, 1), (ushort)t);
            WriteAttr2(j + XY(1, 2), 0x5f5f);
            WriteAttr2(j + XY(1, 3), 0x5f5f);
        }
        for (; i != dung_num_inter_room_downnorth_straight_stairs; i += 2, t += 0x101)
        {
            int j = Get_dung_inter_starcases(i >> 1);
            WriteAttr2(j + XY(1, 0), 0x3838);
            WriteAttr2(j + XY(1, 1), (ushort)t);
            WriteAttr2(j + XY(1, 2), 0);
            WriteAttr2(j + XY(1, 3), 0);
        }
        for (; i != dung_num_inter_room_downsouth_straight_stairs; i += 2, t += 0x101)
        {
            int j = Get_dung_inter_starcases(i >> 1);
            WriteAttr2(j + XY(1, 0), 0);
            WriteAttr2(j + XY(1, 1), 0);
            WriteAttr2(j + XY(1, 2), (ushort)t);
            WriteAttr2(j + XY(1, 3), 0x3939);
        }

        i = 0;
        int type = 0, iend = dung_num_inroom_upnorth_stairs;
        ushort attr = 0x1f1f;
        if (iend == 0)
        {
            type = 1; attr = 0x1e1e;
            iend = dung_num_inroom_southdown_stairs;
            if (iend == 0)
            {
                type = 2; attr = 0x1d1d;
                iend = dung_num_interpseudo_upnorth_stairs;
                if (iend == 0)
                    goto skip3;
            }
        }
        kind_of_in_room_staircase = (byte)type;
        for (; i != iend; i += 2)
        {
            int j = Get_dung_stairs_table_1(i >> 1);
            WriteAttr2(j + XY(0, 0), 0x02);
            WriteAttr1(j + XY(0, 3), 0x02);
            WriteAttr2(j + XY(2, 0), 0x0200);
            WriteAttr1(j + XY(2, 3), 0x0200);
            WriteAttr2(j + XY(0, 1), 0x01);
            WriteAttr1(j + XY(0, 2), 0x01);
            WriteAttr2(j + XY(2, 1), 0x0100);  // (C comment: use 8-bit write?)
            WriteAttr1(j + XY(2, 2), 0x0100);
            WriteAttr2(j + XY(1, 1), attr);
            WriteAttr1(j + XY(1, 1), attr);
            WriteAttr2(j + XY(1, 2), attr);
            WriteAttr1(j + XY(1, 2), attr);
        }
    skip3:
        if (i != dung_some_stairs_unk4)
        {
            kind_of_in_room_staircase = 2;
            for (; i != dung_some_stairs_unk4; i += 2)
            {
                int j = Get_dung_stairs_table_1(i >> 1);
                WriteAttr2(j + XY(0, 0), 0xa03);
                WriteAttr1(j + XY(0, 0), 0xa03);
                WriteAttr2(j + XY(2, 0), 0x30a);
                WriteAttr1(j + XY(2, 0), 0x30a);
                WriteAttr2(j + XY(0, 1), 0x803);
                WriteAttr2(j + XY(2, 1), 0x308);
            }
        }
        i = 0;
        if (i != dung_num_inroom_upnorth_stairs_water)
        {
            kind_of_in_room_staircase = 2;
            for (; i != dung_num_inroom_upnorth_stairs_water; i += 2)
            {
                int j = Get_dung_stairs_table_1(i >> 1);
                WriteAttr2(j + XY(0, 0), 0x003);
                WriteAttr2(j + XY(2, 0), 0x300);
                WriteAttr1(j + XY(0, 0), 0xa03);
                WriteAttr1(j + XY(2, 0), 0x30a);
                WriteAttr2(j + XY(0, 1), 0x808);
                WriteAttr2(j + XY(2, 1), 0x808);
            }
        }
        if (i != dung_num_activated_water_ladders)
        {
            kind_of_in_room_staircase = 2;
            for (; i != dung_num_activated_water_ladders; i += 2)
            {
                int j = Get_dung_stairs_table_1(i >> 1);
                WriteAttr2(j + XY(0, 0), 0x003);
                WriteAttr2(j + XY(2, 0), 0x300);
                WriteAttr1(j + XY(0, 0), 0xa03);
                WriteAttr1(j + XY(2, 0), 0x30a);
            }
        }

        for (i = 0, t = 0x7070; i != dung_misc_objs_index; i += 2, t = (t & 0xf0f) == 0xf0f ? 0x7070 : t + 0x101)
        {
            ushort k = ObjectSlots.State(i >> 1);
            if ((k & 0xf0) != 0x30)
            {
                int j = (Get_dung_object_tilemap_pos(i >> 1) & 0x3fff) >> 1;
                WriteAttr2(j + XY(0, 0), (ushort)t);
                WriteAttr2(j + XY(0, 1), (ushort)t);
                ObjectSlots.BehaviorWritten(j, i >> 1);
            }
        }

        if (i != dung_index_of_torches)
        {
            for (t = 0xc0c0; i != dung_index_of_torches; i += 2, t = t + 0x101 & 0xefef)
            {
                int j = (Get_dung_object_tilemap_pos(i >> 1) & 0x3fff) >> 1;
                WriteAttr2(j + XY(0, 0), (ushort)t);
                WriteAttr2(j + XY(0, 1), (ushort)t);
                ObjectSlots.BehaviorWritten(j, i - dung_index_of_torches_start >> 1);
            }
            dung_index_of_torches = 0;
        }

        t = 0x5858; i = 0;
        if (dung_num_chests_x2 != 0)
        {
            byte tag0 = Get_dung_hdr_tag(0), tag1 = Get_dung_hdr_tag(1);
            if (tag0 == 0x27 || tag0 == 0x3c || tag0 == 0x3e || tag0 >= 0x29 && tag0 < 0x33)
                goto no_big_key_locks;
            if (tag1 == 0x27 || tag1 == 0x3c || tag1 == 0x3e || tag1 >= 0x29 && tag1 < 0x33)
                goto no_big_key_locks;
            bool hides = tag0 == kTagHidesChests || tag1 == kTagHidesChests;   // port: a mod's: the small chests only, a big one and the locks are there

            for (; i != dung_num_chests_x2; i += 2, t += 0x101)
            {
                int k = Get_dung_chest_locations(i >> 1);
                if (k != 0 && !(hides && (k & 0x8000) == 0))
                {
                    int j = (k & 0x7fff) >> 1;
                    t = ChestAttr(i >> 1);   // port: more than 6 chests in a mod's room
                    WriteAttr2(j + XY(0, 0), (ushort)t);
                    WriteAttr2(j + XY(0, 1), (ushort)t);
                    if ((k & 0x8000) != 0)
                    {
                        Set_dung_chest_locations(i >> 1, (ushort)(k & 0x7fff));
                        WriteAttr2(j + XY(2, 1), (ushort)t);
                        WriteAttr2(j + XY(0, 2), (ushort)t);
                        WriteAttr2(j + XY(2, 2), (ushort)t);
                    }
                }
            }
        }
        for (; i != dung_num_bigkey_locks_x2; i += 2, t += 0x101)
        {
            int k = Get_dung_chest_locations(i >> 1);
            Set_dung_chest_locations(i >> 1, (ushort)(k | 0x8000));
            int j = (k & 0x7fff) >> 1;
            t = ChestAttr(i >> 1);   // port: more than 6 chests in a mod's room
            WriteAttr2(j + XY(0, 0), (ushort)t);
            WriteAttr2(j + XY(0, 1), (ushort)t);
        }
    no_big_key_locks:

        i = 0;
        type = 0; iend = dung_num_stairs_1;
        attr = 0x3f3f;
        if (iend == 0)
        {
            type = 1; attr = 0x3e3e;
            iend = dung_num_stairs_2;
            if (iend == 0)
            {
                type = 2; attr = 0x3d3d;
                iend = dung_num_stairs_wet;
                if (iend == 0)
                    goto skip7;
            }
        }
        kind_of_in_room_staircase = (byte)type;
        for (i = 0; i != iend; i += 2)
        {
            int j = Get_dung_stairs_table_2(i >> 1);
            WriteAttr1(j + XY(0, 0), 0x02);
            WriteAttr2(j + XY(0, 3), 0x02);
            WriteAttr1(j + XY(0, 1), 0x01);
            WriteAttr2(j + XY(0, 2), 0x01);
            WriteAttr1(j + XY(2, 0), 0x0200);
            WriteAttr2(j + XY(2, 3), 0x0200);
            WriteAttr1(j + XY(2, 1), 0x0100);  // (C comment: use 8-bit write?)
            WriteAttr2(j + XY(2, 2), 0x0100);
            WriteAttr1(j + XY(1, 1), attr);
            WriteAttr2(j + XY(1, 1), attr);
            WriteAttr1(j + XY(1, 2), attr);
            WriteAttr2(j + XY(1, 2), attr);
        }
    skip7:

        if (dung_num_inroom_upsouth_stairs_water != 0)
        {
            kind_of_in_room_staircase = 2;
            for (i = 0; i != dung_num_inroom_upsouth_stairs_water; i += 2)
            {
                int j = Get_dung_stairs_table_2(i >> 1);
                WriteAttr1(j + XY(0, 3), 0xa03);
                WriteAttr1(j + XY(2, 3), 0x30a);
                WriteAttr2(j + XY(0, 3), 0x003);
                WriteAttr2(j + XY(2, 3), 0x300);
                WriteAttr2(j + XY(0, 2), 0x808);
                WriteAttr2(j + XY(2, 2), 0x808);
            }
        }
        overworld_map_state += 1;
    }

    private static void Dungeon_LoadDoorAttribute()
    {
        int doors = RoomStore.AllDoors(dungeon_room_index) ? DoorSlots.Max : 16;   // port: a mod's room's slots past 16
        for (int i = 0; i != doors; i++)
        {
            if (Get_dung_door_tilemap_address(i) != 0)
                Dungeon_LoadSingleDoorAttribute(i);
        }
        Dungeon_LoadSingleDoorTileAttribute();
        ChangeDoorToSwitch();
        RoomFrame.DoorwayAttributes();   // port: a mod's room's doorways anywhere: their passage walkable
        overworld_map_state++;
    }

    private static void Dungeon_LoadSingleDoorAttribute(int k)
    {
        byte doorType = (byte)(Get_door_type_and_slot(k) & 0xfe);
        ushort attr;
        int j;
        byte dir;

        if (doorType == kDoorType_Regular || doorType == kDoorType_EntranceDoor ||
            doorType == kDoorType_ExitToOw || doorType == kDoorType_EntranceLarge ||
            doorType == kDoorType_EntranceCave)
            goto alpha;

        if (doorType == kDoorType_EntranceLarge2 || doorType == kDoorType_EntranceCave2 ||
            doorType == kDoorType_4 || doorType == kDoorType_Regular2 ||
            doorType == kDoorType_WaterfallTunnel)
            goto beta;

        if (doorType == kDoorType_LgExplosion)
            return;

        if (doorType >= kDoorType_RegularDoor33)
        {
            if (doorType == kDoorType_RegularDoor33 || doorType == kDoorType_WarpRoomDoor)
                goto beta;
            if (DoorInclOpen(DoorBit(k, k)))
                goto beta;
            WriteLockedDoorAttr(Get_dung_door_tilemap_address(k) >> 1, k);
            return;
        }

        {
            int idx = DoorBit(k, (doorType == kDoorType_ShuttersTwoWay || doorType == kDoorType_Shutter) ? k : k & 7);
            if (!DoorInclOpen(idx))
            {
                WriteLockedDoorAttr(Get_dung_door_tilemap_address(k) >> 1, k);
                return;
            }
        }

    alpha:
        if (doorType >= kDoorType_StairMaskLocked0 && doorType <= kDoorType_StairMaskLocked3)
            return;
        attr = kTileAttrsByDoor[doorType >> 1];
        dir = (byte)(Get_dung_door_direction(k) & 3);
        if (dir == 0)
        {
            ushort a = Get_dung_door_tilemap_address(k);
            if (a == Get_dung_exit_door_addresses(0) || a == Get_dung_exit_door_addresses(1) ||
                a == Get_dung_exit_door_addresses(2) || a == Get_dung_exit_door_addresses(3))
                attr = 0x8e8e;
            j = (a >> 1) & ~0x7c0;
            for (int r = 0; r < 7; r++)
                WriteAttr2(j + XY(1, r), attr);
            WriteAttr2(j + XY(1, 7), 0);
        }
        else if (dir == 1)
        {
            ushort a = Get_dung_door_tilemap_address(k);
            if (doorType == kDoorType_EntranceLarge || doorType == kDoorType_EntranceCave ||
                a == Get_dung_exit_door_addresses(0) || a == Get_dung_exit_door_addresses(1) ||
                a == Get_dung_exit_door_addresses(2) || a == Get_dung_exit_door_addresses(3))
                attr = 0x8e8e;
            j = a >> 1;
            for (int r = 1; r < 6; r++)
                WriteAttr2(j + XY(1, r), attr);
        }
        else if (dir == 2)
        {
            j = (Get_dung_door_tilemap_address(k) >> 1) & ~0x1f;
            WriteAttr2(j + XY(0, 1), (ushort)(attr + 0x101));
            WriteAttr2(j + XY(2, 1), (ushort)(attr + 0x101));
            WriteAttr2(j + XY(0, 2), (ushort)(attr + 0x101));
            WriteAttr2(j + XY(2, 2), (ushort)(attr + 0x101));
            WriteAttr2(j + XY(4, 1), (ushort)((attr + 0x101) & 0xff));
            WriteAttr2(j + XY(4, 2), (ushort)((attr + 0x101) & 0xff));
        }
        else
        {
            j = Get_dung_door_tilemap_address(k) >> 1;
            WriteAttr2(j + XY(2, 1), (ushort)(attr + 0x101));
            WriteAttr2(j + XY(4, 1), (ushort)(attr + 0x101));
            WriteAttr2(j + XY(2, 2), (ushort)(attr + 0x101));
            WriteAttr2(j + XY(4, 2), (ushort)(attr + 0x101));
            WriteAttr2(j + XY(0, 1), (ushort)((attr + 0x101) & 0xff00));
            WriteAttr2(j + XY(0, 2), (ushort)((attr + 0x101) & 0xff00));
        }
        return;

    beta:
        attr = kTileAttrsByDoor[doorType >> 1];
        dir = (byte)(Get_dung_door_direction(k) & 3);
        if (dir == 0)
        {
            j = (Get_dung_door_tilemap_address(k) >> 1) & ~0x7c0;
            for (int r = 0; r < 10; r++)
                WriteAttr2(j + XY(1, r), attr);
        }
        else if (dir == 1)
        {
            // C: uses raw address for j, masked 'a' only for exit door comparison
            ushort a = (ushort)(Get_dung_door_tilemap_address(k) & 0x1fff);
            if (doorType == kDoorType_EntranceLarge2 || doorType == kDoorType_EntranceCave2 ||
                doorType == kDoorType_4 ||
                a == Get_dung_exit_door_addresses(0) || a == Get_dung_exit_door_addresses(1) ||
                a == Get_dung_exit_door_addresses(2) || a == Get_dung_exit_door_addresses(3))
                attr = 0x8e8e;
            j = Get_dung_door_tilemap_address(k) >> 1; // C: uses raw, NOT masked
            for (int r = 1; r < 9; r++) // C: 8 rows (1-8), NOT 9
                WriteAttr2(j + XY(1, r), attr);
        }
        else if (dir == 2)
        {
            j = (Get_dung_door_tilemap_address(k) >> 1) & ~0x1f;
            for (int c = 0; c < 8; c += 2) // C: 4 cols (0,2,4,6), NOT 3
            {
                WriteAttr2(j + XY(c, 1), (ushort)(attr + 0x101));
                WriteAttr2(j + XY(c, 2), (ushort)(attr + 0x101));
            }
        }
        else
        {
            j = (Get_dung_door_tilemap_address(k) >> 1) + 1; // C: has +1
            for (int c = 0; c < 8; c += 2) // C: 4 cols (0,2,4,6), NOT 3
            {
                WriteAttr2(j + XY(c, 1), (ushort)(attr + 0x101));
                WriteAttr2(j + XY(c, 2), (ushort)(attr + 0x101));
            }
        }
    }

    private static void Dungeon_LoadSingleDoorTileAttribute()
    {
        for (int i = 0; i != dung_num_toggle_floor; i += 2)
        {
            int j = Get_dung_toggle_floor_pos(i >> 1);
            if ((Get_dung_bg2_attr_table(j) & 0xf0) == 0x80)
            {
                ushort attr = (ushort)(Get_dung_bg2_attr_table(j) | (Get_dung_bg2_attr_table(j + 1) << 8));
                WriteAttr2(j + XY(0, 0), (ushort)(attr | 0x1010));
                WriteAttr2(j + XY(0, 1), (ushort)(attr | 0x1010));
            }
            else
            {
                ushort attr = (ushort)(Get_dung_bg1_attr_table(j) | (Get_dung_bg1_attr_table(j + 1) << 8));
                WriteAttr1(j + XY(0, 0), (ushort)(attr | 0x1010));
                WriteAttr1(j + XY(0, 1), (ushort)(attr | 0x1010));
            }
        }
        for (int i = 0; i != dung_num_toggle_palace; i += 2)
        {
            int j = Get_dung_toggle_palace_pos(i >> 1);
            if ((Get_dung_bg2_attr_table(j) & 0xf0) == 0x80)
            {
                ushort attr = (ushort)(Get_dung_bg2_attr_table(j) | (Get_dung_bg2_attr_table(j + 1) << 8));
                WriteAttr2(j + XY(0, 0), (ushort)(attr | 0x2020));
                WriteAttr2(j + XY(0, 1), (ushort)(attr | 0x2020));
            }
            else
            {
                ushort attr = (ushort)(Get_dung_bg1_attr_table(j) | (Get_dung_bg1_attr_table(j + 1) << 8));
                WriteAttr1(j + XY(0, 0), (ushort)(attr | 0x2020));
                WriteAttr1(j + XY(0, 1), (ushort)(attr | 0x2020));
            }
        }
    }

    private static void ChangeDoorToSwitch()
    {
        // In the original C, this asserts dung_unk5 == 0 (no-op in practice)
    }

    public static void Dungeon_FlipCrystalPegAttribute()
    {
        for (int i = 0xfff; i >= 0; i--)
        {
            if ((Get_dung_bg2_attr_table(i) & ~1) == 0x66)
                Set_dung_bg2_attr_table(i, (byte)(Get_dung_bg2_attr_table(i) ^ 1));
            byte b1 = g_ram[dung_bg1_attr_table_offset + i];
            if ((b1 & ~1) == 0x66)
                g_ram[dung_bg1_attr_table_offset + i] = (byte)(b1 ^ 1);
        }
        DungBigRoom.FlipPegsInOtherParts();   // port: a mod's big room: its other parts' pegs too
    }

    public static void Dungeon_LoadCustomTileAttr()
    {
        ushort offs = Assets.GetAssetU16(Assets.kDungAttrsForTile_Offs_idx, aux_tile_theme_index);
        var src = Assets.g_asset_ptrs[Assets.kDungAttrsForTile_idx];
        int srcBase = Assets.g_asset_offsets[Assets.kDungAttrsForTile_idx];
        Array.Copy(src, srcBase + offs, g_ram, attributes_for_tile_offset + 0x140, 0x80);
    }

    // ========== Push blocks ==========
    // C: dungeon.c:8435 - Push block slide + collision
    private static readonly byte[] kPushedBlockDirMask = { 0x8, 0x4, 0x2, 0x1 };
    public static void PushBlock_Slide(byte j)
    {
        if (submodule_index != 0) return;
        int i = (Get_index_of_changable_dungeon_objs(1) - 1) * 2 == j ? 1 : 0;
        pushedblocks_maybe_timeout = 9;
        pushedblocks_some_index = 0;
        PushBlock_ApplyVelocity(i);
        int y = Get_pushedblocks_y_lo(i) | (Get_pushedblocks_y_hi(i) << 8);
        int x = Get_pushedblocks_x_lo(i) | (Get_pushedblocks_x_hi(i) << 8);
        PushBlock_HandleCollision(i, (ushort)x, (ushort)y);
    }
    private static void PushBlock_ApplyVelocity(int i)
    {
        byte m = kPushedBlockDirMask[(byte)Get_pushedblock_facing(i) >> 1];
        link_actual_vel_x = link_actual_vel_y = 0;
        uint o;
        if ((m & 3) != 0)
        {
            sbyte vel = (sbyte)((m & 2) != 0 ? -12 : 12);
            link_actual_vel_x = (byte)vel;
            o = (uint)(Get_pushedblocks_subpixel(i) | (Get_pushedblocks_x_lo(i) << 8) | (Get_pushedblocks_x_hi(i) << 16)) + (uint)(vel * 16);
            Set_pushedblocks_subpixel(i, (byte)o);
            Set_pushedblocks_x_lo(i, (byte)(o >> 8));
            Set_pushedblocks_x_hi(i, (byte)(o >> 16));
        }
        else
        {
            sbyte vel = (sbyte)((m & 8) != 0 ? -12 : 12);
            link_actual_vel_y = (byte)vel;
            o = (uint)(Get_pushedblocks_subpixel(i) | (Get_pushedblocks_y_lo(i) << 8) | (Get_pushedblocks_y_hi(i) << 16)) + (uint)(vel * 16);
            Set_pushedblocks_subpixel(i, (byte)o);
            Set_pushedblocks_y_lo(i, (byte)(o >> 8));
            Set_pushedblocks_y_hi(i, (byte)(o >> 16));
        }
        if (((o >> 8) & 0xf) == (byte)Get_pushedblocks_target(i))
        {
            int j = Get_index_of_changable_dungeon_objs(i) - 1;
            ObjectSlots.SetState(j, (ushort)(ObjectSlots.State(j) + 1));
            link_cant_change_direction &= unchecked((byte)~4);
            bitmask_of_dragstate &= unchecked((byte)~4);
        }
        ushort x = (ushort)(Get_pushedblocks_x_lo(i) | (Get_pushedblocks_x_hi(i) << 8));
        ushort y = (ushort)(Get_pushedblocks_y_lo(i) | (Get_pushedblocks_y_hi(i) << 8));
        for (int j = ExtSpriteSlots.Last; j >= 0; j--)   // port: the sprites of the extra slots too (15 with none)
        {
            if (sprite_state[j] >= 9)
            {
                ushort sx = (ushort)(sprite_x_lo[j] | sprite_x_hi[j] << 8);
                ushort sy = (ushort)(sprite_y_lo[j] | sprite_y_hi[j] << 8);
                if ((ushort)(x - sx + 0x10) < 0x20 && (ushort)(y - sy + 0x10) < 0x20)
                {
                    sprite_F[j] = 8;
                    ReadOnlySpan<byte> kPushBlockTab1 = [0x0, 0x0, 0xe0, 0x20];
                    ReadOnlySpan<byte> kPushBlockTab2 = [0xe0, 0x20, 0x0, 0x0];
                    int k = (byte)Get_pushedblock_facing(i) >> 1;
                    sprite_x_recoil[j] = kPushBlockTab1[k];
                    sprite_y_recoil[j] = kPushBlockTab2[k];
                }
            }
        }
    }
    private static void PushBlock_HandleCollision(int i, ushort x, ushort y)
    {
        byte[] kPBA = { 0, 0, 8, 8 }, kPBB = { 15, 15, 23, 23 };
        byte[] kPBD = { 15, 15, 15, 15 }, kPBC = { 0, 0, 0, 0 };
        byte[] kPBE = { 8, 24, 0, 16 }, kPBF = { 15, 0, 15, 0 };
        link_y_coord_safe_return_hi = (byte)(link_y_coord >> 8);
        link_x_coord_safe_return_hi = (byte)(link_x_coord >> 8);
        int dir = 3; byte m = (byte)(link_direction & 0xf);
        while ((m & 1) == 0) { m >>= 1; if (--dir < 0) return; }
        int l = dir < 2 ? link_x_coord : link_y_coord;
        int o2 = dir < 2 ? x : y;
        ushort r0 = (ushort)(l + kPBA[dir]), r2 = (ushort)(l + kPBB[dir]);
        ushort r4 = (ushort)(o2 + kPBC[dir]), r6 = (ushort)(o2 + kPBD[dir]);
        ushort coord = (ushort)(dir < 2 ? link_y_coord : link_x_coord);
        ushort r8 = (ushort)(coord + kPBE[dir]);
        ushort r10 = (ushort)((dir < 2 ? y : x) + kPBF[dir]);
        bitmask_of_dragstate &= unchecked((byte)~4);
        if ((r0 >= r4 && r0 < r6) || (r2 >= r4 && r2 < r6))
        {
            if (link_direction_facing == (byte)Get_pushedblock_facing(i))
                bitmask_of_dragstate |= (byte)(Get_index_of_changable_dungeon_objs(i) != 0 ? 4 : 1);
            int diff = r8 - r10;
            bool hit = (dir & 1) != 0 ? (r8 >= r10 && (ushort)diff < 8) : (ushort)diff >= 0xfff8;
            if (hit)
            {
                if (dir < 2) { link_y_coord = (ushort)(link_y_coord - diff); link_y_vel = (byte)(link_y_vel - diff); }
                else { link_x_coord = (ushort)(link_x_coord - diff); link_x_vel = (byte)(link_x_vel - diff); }
            }
        }
        Player.HandleIndoorCameraAndDoors();
    }

    // C: dungeon.c:8508 area - Push block OAM rendering
    public static void Sprite_HandlePushedBlocks_One(int i)
    {
        Sprite.Oam_AllocateFromRegionB(4);

        int y = (byte)Get_pushedblocks_y_lo(i) | (byte)Get_pushedblocks_y_hi(i) << 8;
        int x = (byte)Get_pushedblocks_x_lo(i) | (byte)Get_pushedblocks_x_hi(i) << 8;

        y -= BG2VOFS_copy2 + 1;
        x -= BG2HOFS_copy2;

        if (LooseThings.Here != null && LooseThings.Here.DrawBlock(i, x, y + 1))
            return;   // port: with another look
        if (pushedblocks_some_index < 3)
        {
            int oam = oam_cur_ptr;
            g_ram[oam + 0] = (byte)x;
            g_ram[oam + 1] = (byte)y;
            g_ram[oam + 2] = 12;
            g_ram[oam + 3] = 0x20;
            g_ram[oam_ext_cur_ptr] = 2;
        }
    }
    public static void Sprite_Dungeon_DrawAllPushBlocks()
    {
        for (int i = 1; i >= 0; i--)
            if (Get_index_of_changable_dungeon_objs(i) != 0)
                Sprite_HandlePushedBlocks_One(i);
    }

    // ========== Stairs ==========
    public static void UsedForStraightInterRoomStaircase()
    {
        if (!GameCode.Has(CodeDifference.StairsKeepSpinSparkle))
            for (int i = 9; i >= 0; i--)
                if (Get_ancilla_type(i) == 13)
                    Set_ancilla_type(i, 0);
        if (link_animation_steps >= 5)
            link_animation_steps = 0;
        link_subpixel_x = 0;
        link_subpixel_y = 0;
        some_animation_timer_steps = 0;
        link_timer_push_get_tired = 28;
        countdown_timer_for_staircases = 32;
        link_disable_sprite_damage = 1;
        Misc.Ancilla_Sfx2_Near((byte)((which_staircase_index & 4) != 0 ? 0x18 : 0x16));

        Set_tiledetect_which_y_pos(1, (ushort)(link_x_coord + ((which_staircase_index & 4) != 0 ? -15 : 16)));
        Set_tiledetect_which_y_pos(0, link_y_coord);
    }

    public static void HandleLinkOnSpiralStairs()
    {
        link_x_coord_prev = link_x_coord;
        link_y_coord_prev = link_y_coord;
        if (some_animation_timer_steps != 0)
            return;

        link_give_damage = 0;
        link_incapacitated_timer = 0;
        link_auxiliary_state = 0;

        if ((which_staircase_index & 4) != 0)
        {
            link_actual_vel_y = unchecked((byte)-2);
            if (sign8(--link_timer_push_get_tired))
            {
                link_timer_push_get_tired = 0;
                link_actual_vel_y = 0;
                link_actual_vel_x = unchecked((byte)-2);
            }
        }
        else
        {
            link_actual_vel_y = unchecked((byte)-2);
            if (sign8(--link_timer_push_get_tired))
            {
                link_timer_push_get_tired = 0;
                link_actual_vel_y = unchecked((byte)-2);
                link_actual_vel_x = 2;
            }
        }
        Player.Link_MovePosition();
        Player.Link_HandleMovingAnimation_StartWithDash();
        if (link_timer_push_get_tired == 0 && sign8(--countdown_timer_for_staircases))
        {
            countdown_timer_for_staircases = 0;
            link_direction_facing = (byte)((which_staircase_index & 4) != 0 ? 4 : 6);
        }

        sbyte xd = (sbyte)(link_x_coord - Get_tiledetect_which_y_pos(1));
        if (xd < 0)
            xd = (sbyte)-xd;
        if (xd != 0)
            return;

        RepositionLinkAfterSpiralStairs();
        if (follower_indicator != 0)
            Tagalong.Follower_Initialize();

        Set_tiledetect_which_y_pos(1, (ushort)(link_x_coord + ((which_staircase_index & 4) != 0 ? -8 : 12)));
        some_animation_timer_steps = 1;
        countdown_timer_for_staircases = 6;
        Misc.Ancilla_Sfx2_Near((byte)((which_staircase_index & 4) != 0 ? 25 : 23));
    }

    public static void SpiralStairs_FindLandingSpot()
    {
        link_give_damage = 0;
        link_incapacitated_timer = 0;
        link_auxiliary_state = 0;
        link_disable_sprite_damage = 0;
        link_x_coord_prev = link_x_coord;
        link_y_coord_prev = link_y_coord;
        if (sign8(--countdown_timer_for_staircases))
        {
            countdown_timer_for_staircases = 0;
            link_direction_facing = 2;
        }
        link_actual_vel_x = 4; link_actual_vel_y = 0;
        if ((which_staircase_index & 4) != 0)
        {
            link_actual_vel_x = unchecked((byte)-4); link_actual_vel_y = 2;
        }
        if (some_animation_timer_steps == 2)
        {
            link_actual_vel_x = 0; link_actual_vel_y = 16;
        }
        Player.Link_MovePosition();
        Player.Link_HandleMovingAnimation_StartWithDash();
        if ((byte)link_x_coord == (byte)Get_tiledetect_which_y_pos(1))
            some_animation_timer_steps = 2;
    }

    public static void SpiralStairs_MakeNearbyWallsHighPriority_Entering()
    {
        int pos = Get_dung_inter_starcases(which_staircase_index & 3) - 4;
        word_7E048C = (ushort)(pos * 2);
        for (int i = 0; i < 5; i++)
        {
            int idx = pos + i;
            Set_dung_bg2(idx + XY(0, 0), (ushort)(Get_dung_bg2(idx + XY(0, 0)) | 0x2000));
            Set_dung_bg2(idx + XY(0, 1), (ushort)(Get_dung_bg2(idx + XY(0, 1)) | 0x2000));
            Set_dung_bg2(idx + XY(0, 2), (ushort)(Get_dung_bg2(idx + XY(0, 2)) | 0x2000));
            Set_dung_bg2(idx + XY(0, 3), (ushort)(Get_dung_bg2(idx + XY(0, 3)) | 0x2000));
        }
        int dp = Misc.Dungeon_PrepOverlayDma_nextPrep(0, (ushort)(pos * 2));
        Misc.Dungeon_PrepOverlayDma_nextPrep(dp, (ushort)(pos * 2 + 8));
        nmi_copy_packets_flag = 1;
    }

    public static void SpiralStairs_MakeNearbyWallsLowPriority()
    {
        int pos = word_7E048C >> 1;
        for (int i = 0; i < 5; i++)
        {
            int idx = pos + i;
            Set_dung_bg2(idx + XY(0, 0), (ushort)(Get_dung_bg2(idx + XY(0, 0)) & ~0x2000));
            Set_dung_bg2(idx + XY(0, 1), (ushort)(Get_dung_bg2(idx + XY(0, 1)) & ~0x2000));
            Set_dung_bg2(idx + XY(0, 2), (ushort)(Get_dung_bg2(idx + XY(0, 2)) & ~0x2000));
            Set_dung_bg2(idx + XY(0, 3), (ushort)(Get_dung_bg2(idx + XY(0, 3)) & ~0x2000));
        }
        int dp = Misc.Dungeon_PrepOverlayDma_nextPrep(0, (ushort)(pos * 2));
        Misc.Dungeon_PrepOverlayDma_nextPrep(dp, (ushort)(pos * 2 + 8));
        nmi_copy_packets_flag = 1;
    }

    // ========== Crystal / Bunny ==========
    public static void CrystalCutscene_Initialize()
    {
        ushort[] kCrystalMaiden_Pal = VersionTables.Words("kCrystalMaiden_Pal", new ushort[] { 0, 0x3821, 0x4463, 0x54a5, 0x5ce7, 0x6d29, 0x79ad, 0x7e10 });
        CGADSUB_copy = 0x33;
        g_ram[0xC007] = 0; // BYTE(palette_filter_countdown)
        g_ram[0xC009] = 0; // BYTE(darkening_or_lightening_screen)
        LoadGfx.Palette_AssertTranslucencySwap();
        LoadGfx.PaletteFilter_Crystal();
        for (int i = 0; i < 8; i++)
            Set_main_palette_buffer(112 + i, kCrystalMaiden_Pal[i]);
        flag_update_cgram_in_nmi++;
        CrystalCutscene_SpawnMaiden();
        Ending.CrystalCutscene_InitializePolyhedral();
    }

    public static void CrystalCutscene_SpawnMaiden()
    {
        Array.Clear(g_ram, 0xDD0, 16);  // memset(sprite_state, 0, 16)
        Sprite.SpriteSpawnInfo info;
        int j = Sprite.Sprite_SpawnDynamically(0, 0xab, out info);
        Set_sprite_x_hi(j, (byte)(link_x_coord >> 8));
        Set_sprite_y_hi(j, (byte)(link_y_coord >> 8));
        Set_sprite_x_lo(j, 0x78);
        Set_sprite_y_lo(j, 0x7c);
        Set_sprite_D(j, 1);
        Set_sprite_oam_flags(j, 0xb);
        Set_sprite_subtype2(j, 0);
        Set_sprite_floor(j, 0);
        Set_sprite_A(j, Ancilla.Ancilla_TerminateSelectInteractives((byte)j));
        item_receipt_method = 0;
        if ((byte)cur_palace_index_x2 == 24)
        {
            Set_sprite_oam_flags(j, 9);
            follower_indicator = 1;
        }
        else
        {
            follower_indicator = 6;
        }
        LoadGfx.LoadFollowerGraphics();
        follower_indicator = 0;
        dung_floor_x_offs = (ushort)(BG2HOFS_copy2 - link_x_coord + 0x79);
        dung_floor_y_offs = (ushort)(0x30 - (byte)BG1VOFS_copy2);
        dung_hdr_collision_2_mirror = 1;
    }

    // ========== Torch ==========
    public static void Dungeon_ExtinguishTorch()
    {
        int torch = ObjectSlots.Torch(byte_7E0333);
        int y = torch * 2 + dung_index_of_torches_start;
        Set_dung_object_tilemap_pos(y >> 1, (ushort)(Get_dung_object_tilemap_pos(y >> 1) & 0x7fff));
        ushort r8 = Get_dung_object_tilemap_pos(y >> 1);

        if ((Get_dung_object_pos_in_objdata(y >> 1) & RoomStore.ExtSlot) != 0)   // port: a mod's room's torch
            RoomStore.SetTorch(dungeon_room_index, Get_dung_object_pos_in_objdata(y >> 1), r8);
        else
            Set_dung_torch_data((Get_dung_object_pos_in_objdata(y >> 1) & 0xff) >> 1, r8);

        r8 &= 0x3fff;
        Misc.RoomDraw_AdjustTorchLightingChange(r8, 0xec2, r8);
        nmi_copy_packets_flag = 1;
        GameHost.Events.OnTorchChanged((link_x_coord & 0xfe00) + ((r8 & 0x7e) << 2), (link_y_coord & 0xfe00) + ((r8 & 0x1f80) >> 4), false);   // port: mods

        if (dung_want_lights_out != 0 && dung_num_lit_torches != 0 && --dung_num_lit_torches < 3)
        {
            if (dung_num_lit_torches == 0)
                TS_copy = (byte)(GameHost.World.LampLights(true) ? 1 : 0);   // port: Game.Rules.World (the game: the cone, lamp or not)
            overworld_fixed_color_plusminus = RoomDarkness(dung_num_lit_torches);
            submodule_index = 10;
            subsubmodule_index = 0;
        }
        Set_dung_torch_timers(torch, 0);
        byte_7E0333 = 0;
    }

    public static void Ganon_ExtinguishTorch()
    {
        byte_7E0333 = 193;
        Dungeon_ExtinguishTorch();
    }

    // AncillaAdd_VictorySpin, AncillaAdd_CapePoof, AncillaAdd_MSCutscene,
    // Ancilla_AddAncilla, Ancilla_SetXY are all implemented in Ancilla.cs

    public static void LoadPalettes()
    {
        LoadGfx.Dungeon_LoadPalettes();
    }

    public static void Dungeon_LoadSongBankIfNeeded()
    {
        if (queued_music_control == 0xff || queued_music_control == 0xf2)
            return;
        if (queued_music_control == 3 || queued_music_control == 7 || queued_music_control == 14)
        {
            LoadOWMusicIfNeeded();
        }
        else
        {
            if (flag_which_music_type != 0)
                return;
            flag_which_music_type = 1;
            if (!Audio.KeepsSongs)   // port: a mod's track plays
                LoadDungeonSongs();
        }
    }

    public static void LoadOWMusicIfNeeded()
    {
        if (flag_which_music_type == 0)
            return;
        flag_which_music_type = 0;
        if (!Audio.KeepsSongs)   // port
            LoadOverworldSongs();
    }
}
