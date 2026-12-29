using System;

namespace Triforge.ZeldaGame;

using static Ram;
using static Misc;

/// <summary>dungeon.c: drawing the rooms' objects.</summary>
public static partial class Dungeon
{
    // ========== DstoPtr equivalent - dynamic write/read based on dung_line_ptrs_row0 ==========
    /// <summary>
    /// Write a uint16 to the tilemap buffer at the address determined by dung_line_ptrs_row0.
    /// This mirrors the C DstoPtr(d)[offset] = value pattern.
    /// dung_line_ptrs_row0 points to either 0x2000 (BG1 layer) or 0x4000 (BG2 layer).
    /// </summary>
    public static void DstWrite(int index, ushort value)
    {
        int addr = dung_line_ptrs_row0 + index * 2;
        if (addr >= 0 && addr + 1 < g_ram.Length)
            BitConverter.TryWriteBytes(g_ram.AsSpan(addr), value);
    }

    public static ushort DstRead(int index)
    {
        int addr = dung_line_ptrs_row0 + index * 2;
        if (addr >= 0 && addr + 1 < g_ram.Length)
            return BitConverter.ToUInt16(g_ram, addr);
        return 0;
    }

    // ========== Drawing helpers ==========
    public static void RoomDraw_Rightwards2x2(int srcIdx, int dstIdx)
    {
        // C reference: src[0]=(0,0), src[1]=(0,1), src[2]=(1,0), src[3]=(1,1) -- column-major
        DstWrite(dstIdx + XY(0, 0), SrcPtrRead((ushort)srcIdx, 0));
        DstWrite(dstIdx + XY(0, 1), SrcPtrRead((ushort)srcIdx, 1));
        DstWrite(dstIdx + XY(1, 0), SrcPtrRead((ushort)srcIdx, 2));
        DstWrite(dstIdx + XY(1, 1), SrcPtrRead((ushort)srcIdx, 3));
    }

    public static void RoomDraw_4x4(int srcIdx, int dstIdx)
    {
        // C reference: RoomDraw_4x4 calls RoomDraw_Object_Nx4(4, src, dst)
        RoomDraw_Object_Nx4(4, srcIdx, dstIdx);
    }

    public static void RoomDraw_Object_Nx4(int n, int srcIdx, int dstIdx)
    {
        // C reference: column-major -- for each column, write 4 vertical entries
        // do { dst[XY(0,0)]=src[0]; dst[XY(0,1)]=src[1]; dst[XY(0,2)]=src[2]; dst[XY(0,3)]=src[3];
        //      src+=4; dst+=XY(1,0); } while(--n);
        int si = 0;
        for (int col = 0; col < n; col++)
        {
            DstWrite(dstIdx + XY(col, 0), SrcPtrRead((ushort)srcIdx, si + 0));
            DstWrite(dstIdx + XY(col, 1), SrcPtrRead((ushort)srcIdx, si + 1));
            DstWrite(dstIdx + XY(col, 2), SrcPtrRead((ushort)srcIdx, si + 2));
            DstWrite(dstIdx + XY(col, 3), SrcPtrRead((ushort)srcIdx, si + 3));
            si += 4;
        }
    }

    public static void RoomDraw_1x3_rightwards(int n, int srcIdx, int dstIdx)
    {
        for (int col = 0; col < n; col++)
        {
            DstWrite(dstIdx + XY(col, 0), SrcPtrRead((ushort)srcIdx, col * 3 + 0));
            DstWrite(dstIdx + XY(col, 1), SrcPtrRead((ushort)srcIdx, col * 3 + 1));
            DstWrite(dstIdx + XY(col, 2), SrcPtrRead((ushort)srcIdx, col * 3 + 2));
        }
    }

    public static void RoomDraw_Downwards4x2VariableSpacing(int increment, int srcIdx, int dstIdx)
    {
        do
        {
            DstWrite(dstIdx + XY(0, 0), SrcPtrRead((ushort)srcIdx, 0));
            DstWrite(dstIdx + XY(1, 0), SrcPtrRead((ushort)srcIdx, 1));
            DstWrite(dstIdx + XY(2, 0), SrcPtrRead((ushort)srcIdx, 2));
            DstWrite(dstIdx + XY(3, 0), SrcPtrRead((ushort)srcIdx, 3));
            DstWrite(dstIdx + XY(0, 1), SrcPtrRead((ushort)srcIdx, 4));
            DstWrite(dstIdx + XY(1, 1), SrcPtrRead((ushort)srcIdx, 5));
            DstWrite(dstIdx + XY(2, 1), SrcPtrRead((ushort)srcIdx, 6));
            DstWrite(dstIdx + XY(3, 1), SrcPtrRead((ushort)srcIdx, 7));
            dstIdx += increment;
            dung_draw_width_indicator--;
        } while (dung_draw_width_indicator != 0);
    }

    public static void Object_Draw_3x2(int srcIdx, int dstIdx)
    {
        DstWrite(dstIdx + XY(0, 0), SrcPtrRead((ushort)srcIdx, 0));
        DstWrite(dstIdx + XY(1, 0), SrcPtrRead((ushort)srcIdx, 1));
        DstWrite(dstIdx + XY(2, 0), SrcPtrRead((ushort)srcIdx, 2));
        DstWrite(dstIdx + XY(0, 1), SrcPtrRead((ushort)srcIdx, 3));
        DstWrite(dstIdx + XY(1, 1), SrcPtrRead((ushort)srcIdx, 4));
        DstWrite(dstIdx + XY(2, 1), SrcPtrRead((ushort)srcIdx, 5));
    }

    public static void RoomDraw_A_Many32x32Blocks(int n, int srcIdx, int dstIdx)
    {
        // C reference: draws 4x2 block twice (rows 0-1 then rows 2-3) using only 8 source entries.
        // do {
        //   for (i=0; i<2; i++) {
        //     dst[XY(0,0)]=src[0]; dst[XY(1,0)]=src[1]; dst[XY(2,0)]=src[2]; dst[XY(3,0)]=src[3];
        //     dst[XY(0,1)]=src[4]; dst[XY(1,1)]=src[5]; dst[XY(2,1)]=src[6]; dst[XY(3,1)]=src[7];
        //     dst += XY(0,2);
        //   }
        //   dst += XY(4,-4);
        // } while(--n);
        do
        {
            for (int i = 0; i < 2; i++)
            {
                DstWrite(dstIdx + XY(0, 0), SrcPtrRead((ushort)srcIdx, 0));
                DstWrite(dstIdx + XY(1, 0), SrcPtrRead((ushort)srcIdx, 1));
                DstWrite(dstIdx + XY(2, 0), SrcPtrRead((ushort)srcIdx, 2));
                DstWrite(dstIdx + XY(3, 0), SrcPtrRead((ushort)srcIdx, 3));
                DstWrite(dstIdx + XY(0, 1), SrcPtrRead((ushort)srcIdx, 4));
                DstWrite(dstIdx + XY(1, 1), SrcPtrRead((ushort)srcIdx, 5));
                DstWrite(dstIdx + XY(2, 1), SrcPtrRead((ushort)srcIdx, 6));
                DstWrite(dstIdx + XY(3, 1), SrcPtrRead((ushort)srcIdx, 7));
                dstIdx += XY(0, 2);
            }
            dstIdx += XY(4, -4);
        } while (--n != 0);
    }

    // ========== New drawing helpers for complete object dispatch ==========

    public static void RoomDraw_DrawObject2x2and1(int srcIdx, int dstIdx)
    {
        // Writes 5 vertical tiles from src to dst column
        DstWrite(dstIdx + XY(0, 0), SrcPtrRead((ushort)srcIdx, 0));
        DstWrite(dstIdx + XY(0, 1), SrcPtrRead((ushort)srcIdx, 1));
        DstWrite(dstIdx + XY(0, 2), SrcPtrRead((ushort)srcIdx, 2));
        DstWrite(dstIdx + XY(0, 3), SrcPtrRead((ushort)srcIdx, 3));
        DstWrite(dstIdx + XY(0, 4), SrcPtrRead((ushort)srcIdx, 4));
    }

    public static void RoomDraw_RightwardShelfEnd(int srcIdx, int dstIdx)
    {
        DstWrite(dstIdx + XY(0, 0), SrcPtrRead((ushort)srcIdx, 0));
        DstWrite(dstIdx + XY(0, 1), SrcPtrRead((ushort)srcIdx, 1));
        DstWrite(dstIdx + XY(0, 2), SrcPtrRead((ushort)srcIdx, 2));
        DstWrite(dstIdx + XY(0, 3), SrcPtrRead((ushort)srcIdx, 3));
    }

    public static void RoomDraw_RightwardBarSegment(int srcIdx, int dstIdx)
    {
        DstWrite(dstIdx + XY(0, 0), SrcPtrRead((ushort)srcIdx, 0));
        DstWrite(dstIdx + XY(0, 1), SrcPtrRead((ushort)srcIdx, 1));
        DstWrite(dstIdx + XY(0, 2), SrcPtrRead((ushort)srcIdx, 2));
    }

    public static void Object_Fill_Nx1(int n, int srcIdx, int dstIdx)
    {
        ushort t = SrcPtrRead((ushort)srcIdx, 0);
        do { DstWrite(dstIdx, t); dstIdx++; } while (--n != 0);
    }

    public static void Object_Hole(int srcIdx, int dstIdx)
    {
        Object_SizeAtoAplus15(4);
        int w = dung_draw_width_indicator;
        for (int i = 0; i < w; i++)
            Object_Fill_Nx1(w, srcIdx, dstIdx + XY(0, i));
        // Fill top/bottom edges
        ushort edgeSrc = 0x63c;
        DstWrite(dstIdx + XY(0, 0), SrcPtrRead(edgeSrc, 0));
        Object_Fill_Nx1(w - 2, (ushort)(edgeSrc + 1 * 2), dstIdx + XY(1, 0));
        DstWrite(dstIdx + XY(w - 1, 0), SrcPtrRead(edgeSrc, 2));
        DstWrite(dstIdx + XY(0, w - 1), SrcPtrRead(edgeSrc, 3));
        Object_Fill_Nx1(w - 2, (ushort)(edgeSrc + 4 * 2), dstIdx + XY(1, w - 1));
        DstWrite(dstIdx + XY(w - 1, w - 1), SrcPtrRead(edgeSrc, 5));
        // Fill left/right edge
        ushort sideSrc = 0x648;
        for (int i = 1; i < w - 1; i++)
        {
            DstWrite(dstIdx + XY(0, i), SrcPtrRead(sideSrc, 0));
            DstWrite(dstIdx + XY(w - 1, i), SrcPtrRead(sideSrc, 1));
        }
    }

    public static void Object_DrawNx4_BothBgs(int n, int srcIdx, int dsto)
    {
        int si = 0;
        do
        {
            Set_dung_bg1(dsto + XY(0, 0), SrcPtrRead((ushort)srcIdx, si + 0)); Set_dung_bg2(dsto + XY(0, 0), SrcPtrRead((ushort)srcIdx, si + 0));
            Set_dung_bg1(dsto + XY(0, 1), SrcPtrRead((ushort)srcIdx, si + 1)); Set_dung_bg2(dsto + XY(0, 1), SrcPtrRead((ushort)srcIdx, si + 1));
            Set_dung_bg1(dsto + XY(0, 2), SrcPtrRead((ushort)srcIdx, si + 2)); Set_dung_bg2(dsto + XY(0, 2), SrcPtrRead((ushort)srcIdx, si + 2));
            Set_dung_bg1(dsto + XY(0, 3), SrcPtrRead((ushort)srcIdx, si + 3)); Set_dung_bg2(dsto + XY(0, 3), SrcPtrRead((ushort)srcIdx, si + 3));
            si += 4; dsto++;
        } while (--n != 0);
    }

    public static void Object_DrawNx3_BothBgs(int n, int srcIdx, int dsto)
    {
        int si = 0;
        do
        {
            Set_dung_bg1(dsto + XY(0, 0), SrcPtrRead((ushort)srcIdx, si + 0)); Set_dung_bg2(dsto + XY(0, 0), SrcPtrRead((ushort)srcIdx, si + 0));
            Set_dung_bg1(dsto + XY(0, 1), SrcPtrRead((ushort)srcIdx, si + 1)); Set_dung_bg2(dsto + XY(0, 1), SrcPtrRead((ushort)srcIdx, si + 1));
            Set_dung_bg1(dsto + XY(0, 2), SrcPtrRead((ushort)srcIdx, si + 2)); Set_dung_bg2(dsto + XY(0, 2), SrcPtrRead((ushort)srcIdx, si + 2));
            si += 3; dsto++;
        } while (--n != 0);
    }

    public static void Object_Draw_5x4(int srcIdx, int dstIdx)
    {
        int si = 0;
        for (int row = 0; row < 5; row++)
        {
            DstWrite(dstIdx + XY(0, 0), SrcPtrRead((ushort)srcIdx, si + 0));
            DstWrite(dstIdx + XY(1, 0), SrcPtrRead((ushort)srcIdx, si + 1));
            DstWrite(dstIdx + XY(2, 0), SrcPtrRead((ushort)srcIdx, si + 2));
            DstWrite(dstIdx + XY(3, 0), SrcPtrRead((ushort)srcIdx, si + 3));
            dstIdx += XY(0, 1); si += 4;
        }
    }

    public static void Object_Draw_4x2_BothBgs(int srcIdx, int dsto)
    {
        Set_dung_bg1(dsto + XY(0, 0), SrcPtrRead((ushort)srcIdx, 0)); Set_dung_bg2(dsto + XY(0, 0), SrcPtrRead((ushort)srcIdx, 0));
        Set_dung_bg1(dsto + XY(1, 0), SrcPtrRead((ushort)srcIdx, 1)); Set_dung_bg2(dsto + XY(1, 0), SrcPtrRead((ushort)srcIdx, 1));
        Set_dung_bg1(dsto + XY(2, 0), SrcPtrRead((ushort)srcIdx, 2)); Set_dung_bg2(dsto + XY(2, 0), SrcPtrRead((ushort)srcIdx, 2));
        Set_dung_bg1(dsto + XY(3, 0), SrcPtrRead((ushort)srcIdx, 3)); Set_dung_bg2(dsto + XY(3, 0), SrcPtrRead((ushort)srcIdx, 3));
        Set_dung_bg1(dsto + XY(0, 1), SrcPtrRead((ushort)srcIdx, 4)); Set_dung_bg2(dsto + XY(0, 1), SrcPtrRead((ushort)srcIdx, 4));
        Set_dung_bg1(dsto + XY(1, 1), SrcPtrRead((ushort)srcIdx, 5)); Set_dung_bg2(dsto + XY(1, 1), SrcPtrRead((ushort)srcIdx, 5));
        Set_dung_bg1(dsto + XY(2, 1), SrcPtrRead((ushort)srcIdx, 6)); Set_dung_bg2(dsto + XY(2, 1), SrcPtrRead((ushort)srcIdx, 6));
        Set_dung_bg1(dsto + XY(3, 1), SrcPtrRead((ushort)srcIdx, 7)); Set_dung_bg2(dsto + XY(3, 1), SrcPtrRead((ushort)srcIdx, 7));
    }

    public static void Object_Draw8x8(int srcIdx, int dstIdx)
    {
        // src is a byte offset into the tile data: src + 16 words = srcIdx + 32
        RoomDraw_4x4(srcIdx, dstIdx + XY(0, 0));
        RoomDraw_4x4(srcIdx + 32, dstIdx + XY(4, 0));
        RoomDraw_4x4(srcIdx + 64, dstIdx + XY(0, 4));
        RoomDraw_4x4(srcIdx + 96, dstIdx + XY(4, 4));
    }

    public static void RoomDraw_WaterHoldingObject(int n, int srcIdx, int dstIdx)
    {
        int si = 0;
        do
        {
            DstWrite(dstIdx + 0, SrcPtrRead((ushort)srcIdx, si + 0));
            DstWrite(dstIdx + 1, SrcPtrRead((ushort)srcIdx, si + 1));
            DstWrite(dstIdx + 2, SrcPtrRead((ushort)srcIdx, si + 2));
            DstWrite(dstIdx + 3, SrcPtrRead((ushort)srcIdx, si + 3));
            si += 4;
            dstIdx += XY(0, 1);
        } while (--n != 0);
    }

    public static void RoomDraw_SomeBigDecors(int n, int srcIdx, int dsto)
    {
        int d = dsto | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x1000);
        int si = 0;
        for (int i = 0; i < 8; i++)
        {
            for (int j = 0; j < n; j++)
                Set_dung_bg2(d + j, SrcPtrRead((ushort)srcIdx, si + j));
            d += 64; si += n;
        }
    }

    public static void RoomDraw_SinglePot(int srcIdx, int dstIdx, int dsto)
    {
        int i = dung_misc_objs_index >> 1;
        if (!ObjectSlots.Take(i)) return;   // port
        dung_misc_objs_index += 2;
        ObjectSlots.SetState(i, 0x1111);
        Set_dung_object_pos_in_objdata(i, dung_load_ptr_offs);
        Set_dung_object_tilemap_pos(i, (ushort)((dsto * 2) | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x2000)));
        Set_replacement_tilemap_UL(i, 0x0d0e);
        Set_replacement_tilemap_LL(i, 0x0d1e);
        Set_replacement_tilemap_UR(i, 0x4d0e);
        Set_replacement_tilemap_LR(i, 0x4d1e);
        int s = srcIdx;
        if (savegame_is_darkworld != 0)
            s = 0xe92;
        RoomDraw_Rightwards2x2(s, dstIdx);
    }

    public static void RoomDraw_HammerPegSingle(int srcIdx, int dstIdx, int dsto)
    {
        int i = dung_misc_objs_index >> 1;
        if (!ObjectSlots.Take(i)) return;   // port
        dung_misc_objs_index += 2;
        ObjectSlots.SetState(i, 0x4040);
        Set_dung_object_pos_in_objdata(i, dung_load_ptr_offs);
        Set_dung_object_tilemap_pos(i, (ushort)((dsto * 2) | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x2000)));
        Set_replacement_tilemap_UL(i, 0x19d8);
        Set_replacement_tilemap_LL(i, 0x19d9);
        Set_replacement_tilemap_UR(i, 0x59d8);
        Set_replacement_tilemap_LR(i, 0x59d9);
        RoomDraw_Rightwards2x2(srcIdx, dstIdx);
    }

    public static void Object_Table_Helper(int srcIdx, int dstIdx)
    {
        int n = dung_draw_width_indicator;
        DstWrite(dstIdx, SrcPtrRead((ushort)srcIdx, 0));
        do
        {
            DstWrite(dstIdx + 1, SrcPtrRead((ushort)srcIdx, 1));
            DstWrite(dstIdx + 2, SrcPtrRead((ushort)srcIdx, 2));
            dstIdx += 2;
        } while (--n != 0);
        DstWrite(dstIdx + 1, SrcPtrRead((ushort)srcIdx, 3));
    }

    public static void Object_ChestPlatform_Helper(int srcIdx, int dsto)
    {
        Set_dung_bg2(dsto, SrcPtrRead((ushort)srcIdx, 0));
        ushort n = SrcPtrRead((ushort)srcIdx, 3);
        for (int i = dung_draw_width_indicator; i > 0; i--)
        { dsto++; Set_dung_bg2(dsto, n); }
        Set_dung_bg2(dsto + 1, SrcPtrRead((ushort)srcIdx, 6));
        ushort n2 = SrcPtrRead((ushort)srcIdx, 9);
        Set_dung_bg2(dsto + 2, n2); Set_dung_bg2(dsto + 3, n2);
        Set_dung_bg2(dsto + 4, n2); Set_dung_bg2(dsto + 5, n2);
        Set_dung_bg2(dsto + 6, SrcPtrRead((ushort)srcIdx, 12));
        ushort n3 = SrcPtrRead((ushort)srcIdx, 15);
        for (int i = dung_draw_width_indicator; i > 0; i--)
        { Set_dung_bg2(dsto + 7, n3); dsto++; }
        Set_dung_bg2(dsto + 7, SrcPtrRead((ushort)srcIdx, 18));
    }

    public static void DrawBigGraySegment(int a, int srcIdx, int dstIdx, int dsto)
    {
        int i = dung_misc_objs_index >> 1;
        if (!ObjectSlots.Take(i)) return;   // port
        ObjectSlots.SetState(i, (ushort)a);
        dung_misc_objs_index += 2;
        Set_dung_object_pos_in_objdata(i, dung_load_ptr_offs);
        Set_dung_object_tilemap_pos(i, (ushort)(dsto * 2 | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x2000)));
        Set_replacement_tilemap_UL(i, DstRead(dstIdx + XY(0, 0)));
        Set_replacement_tilemap_LL(i, DstRead(dstIdx + XY(0, 1)));
        Set_replacement_tilemap_UR(i, DstRead(dstIdx + XY(1, 0)));
        Set_replacement_tilemap_LR(i, DstRead(dstIdx + XY(1, 1)));
        RoomDraw_Rightwards2x2(srcIdx, dstIdx);
    }

    public static void RoomDraw_BombableFloor(int srcIdx, int dstIdx, int dsto)
    {
        if (RoomStore.Here == 101 && (dung_savegame_state_bits & 0x1000) != 0)
        {
            dung_draw_width_indicator = 0;
            dung_draw_height_indicator = 0;
            Object_Hole(0x5aa, dstIdx);
            return;
        }
        int s = 0x220;
        int sBelow = 0x5ba;
        Object_BombableFloorHelper(0x3030, s, sBelow, dstIdx, dsto);
        Object_BombableFloorHelper(0x3131, s + 4 * 2, sBelow + 4 * 2, dstIdx + XY(2, 0), dsto + XY(2, 0));
        Object_BombableFloorHelper(0x3232, s + 8 * 2, sBelow + 8 * 2, dstIdx + XY(0, 2), dsto + XY(0, 2));
        Object_BombableFloorHelper(0x3333, s + 12 * 2, sBelow + 12 * 2, dstIdx + XY(2, 2), dsto + XY(2, 2));
    }

    public static void Object_BombableFloorHelper(int a, int srcIdx, int srcBelowIdx, int dstIdx, int dsto)
    {
        int i = dung_misc_objs_index >> 1;
        if (!ObjectSlots.Take(i)) return;   // port
        ObjectSlots.SetState(i, (ushort)a);
        dung_misc_objs_index += 2;
        Set_dung_object_pos_in_objdata(i, dung_load_ptr_offs);
        Set_dung_object_tilemap_pos(i, (ushort)(dsto * 2 | (dung_line_ptrs_row0 != 0x4000 ? 0 : 0x2000)));
        Set_replacement_tilemap_UL(i, SrcPtrRead((ushort)srcBelowIdx, 0));
        Set_replacement_tilemap_LL(i, SrcPtrRead((ushort)srcBelowIdx, 1));
        Set_replacement_tilemap_UR(i, SrcPtrRead((ushort)srcBelowIdx, 2));
        Set_replacement_tilemap_LR(i, SrcPtrRead((ushort)srcBelowIdx, 3));
        RoomDraw_Rightwards2x2(srcIdx, dstIdx);
    }

    public static void DrawWaterThing(int dsto, int srcIdx)
    {
        // Writes 4x4 block to bg2 at dsto
        for (int i = 0; i < 4; i++)
        {
            Set_dung_bg2(dsto + 0, SrcPtrRead((ushort)srcIdx, i * 4 + 0));
            Set_dung_bg2(dsto + 1, SrcPtrRead((ushort)srcIdx, i * 4 + 1));
            Set_dung_bg2(dsto + 2, SrcPtrRead((ushort)srcIdx, i * 4 + 2));
            Set_dung_bg2(dsto + 3, SrcPtrRead((ushort)srcIdx, i * 4 + 3));
            dsto += XY(0, 1);
        }
    }

    public static bool RoomDraw_CheckIfWallIsMoved()
    {
        Set_dung_some_subpixel(0, 0); Set_dung_some_subpixel(1, 0);
        dung_floor_move_flags = 0;
        int i;
        if (((i = 0) == 0 && Get_dung_hdr_tag(0) >= 0x1c && Get_dung_hdr_tag(0) < 0x20) ||
            ((i = 1) == 1 && Get_dung_hdr_tag(1) >= 0x1c && Get_dung_hdr_tag(1) < 0x20))
        {
            if ((dung_savegame_state_bits & (0x1000 >> i)) != 0)
            {
                dung_hdr_collision = 0;
                Set_dung_hdr_tag(i, 0);
                dung_hdr_bg2_properties = 0;
                return false;
            }
        }
        return true;
    }

    // C: dungeon.c:2784
    public static void MovingWall_FillReplacementBuffer(ushort dsto)
    {
        for (int i = 0; i < 64; i++) Set_moving_wall_arr1(i, 0x1ec);
        moving_wall_var1 = (ushort)((dsto & 0x1f) | ((dsto & 0x20) != 0 ? 0x400 : 0) | 0x1000);
    }

    // C: dungeon.c:2872
    public static void RoomDraw_SingleLampCone(int a, int y)
    {
        int src = 0;
        int dst = a / 2;
        for (int i = 0; i < 12; i++)
        {
            for (int j = 0; j < 12; j++)
                Set_dung_bg1(dst++, SrcPtrRead((ushort)y, src++));
            dst += 64 - 12;
        }
    }

    private static void Bg2Set(int i, int v) => Set_dung_bg2(i, (ushort)v);

    // C: dungeon.c:2882
    public static void RoomDraw_AgahnimsWindows(int dsto)
    {
        ushort S;
        int src;

        int d = dsto;
        S = 0x1BF2; src = 0;
        for (int i = 0; i < 6; i++)
        {
            int v;
            v = SrcPtrRead(S, src + 0); Bg2Set(d + XY(7, 4), v); Bg2Set(d + XY(13, 4), v); Bg2Set(d + XY(19, 4), v);
            v = SrcPtrRead(S, src + 1); Bg2Set(d + XY(7, 5), v); Bg2Set(d + XY(13, 5), v); Bg2Set(d + XY(19, 5), v);
            v = SrcPtrRead(S, src + 2); Bg2Set(d + XY(7, 6), v); Bg2Set(d + XY(13, 6), v); Bg2Set(d + XY(19, 6), v);
            v = SrcPtrRead(S, src + 3); Bg2Set(d + XY(7, 7), v); Bg2Set(d + XY(13, 7), v); Bg2Set(d + XY(19, 7), v);
            src += 4; d += XY(1, 0);
        }
        d -= 6;

        S = 0x1c22; src = 0;
        for (int i = 0; i < 5; i++)
        {
            int j = SrcPtrRead(S, src + 0);
            Bg2Set(d + XY(2, 10), j); Bg2Set(d + XY(3, 9), j); Bg2Set(d + XY(4, 8), j); Bg2Set(d + XY(5, 7), j);
            Bg2Set(d + XY(6, 6), j); Bg2Set(d + XY(7, 5), j); Bg2Set(d + XY(8, 4), j);
            Bg2Set(d + XY(23, 4), j | 0x4000); Bg2Set(d + XY(24, 5), j | 0x4000); Bg2Set(d + XY(25, 6), j | 0x4000); Bg2Set(d + XY(26, 7), j | 0x4000);
            Bg2Set(d + XY(27, 8), j | 0x4000); Bg2Set(d + XY(28, 9), j | 0x4000); Bg2Set(d + XY(29, 10), j | 0x4000);
            src++; d += XY(0, 1);
        }
        d -= XY(0, 1) * 5;

        S = 0x1c2c; src = 0;
        for (int i = 0; i < 6; i++)
        {
            int j = SrcPtrRead(S, src + 0);
            Bg2Set(d + XY(2, 11), j); Bg2Set(d + XY(2, 17), j); Bg2Set(d + XY(2, 23), j);
            Bg2Set(d + XY(29, 11), j | 0x4000); Bg2Set(d + XY(29, 17), j | 0x4000); Bg2Set(d + XY(29, 23), j | 0x4000);
            j = SrcPtrRead(S, src + 1);
            Bg2Set(d + XY(3, 11), j); Bg2Set(d + XY(3, 17), j); Bg2Set(d + XY(3, 23), j);
            Bg2Set(d + XY(28, 11), j | 0x4000); Bg2Set(d + XY(28, 17), j | 0x4000); Bg2Set(d + XY(28, 23), j | 0x4000);
            j = SrcPtrRead(S, src + 2);
            Bg2Set(d + XY(4, 11), j); Bg2Set(d + XY(4, 17), j); Bg2Set(d + XY(4, 23), j);
            Bg2Set(d + XY(27, 11), j | 0x4000); Bg2Set(d + XY(27, 17), j | 0x4000); Bg2Set(d + XY(27, 23), j | 0x4000);
            j = SrcPtrRead(S, src + 3);
            Bg2Set(d + XY(5, 11), j); Bg2Set(d + XY(5, 17), j); Bg2Set(d + XY(5, 23), j);
            Bg2Set(d + XY(26, 11), j | 0x4000); Bg2Set(d + XY(26, 17), j | 0x4000); Bg2Set(d + XY(26, 23), j | 0x4000);
            src += 4; d += XY(0, 1);
        }
        d -= XY(0, 1) * 6;

        S = 0x1c5c; src = 0;
        for (int i = 0; i < 6; i++)
        {
            int v = SrcPtrRead(S, src + 0);
            Bg2Set(d + XY(12, 9), v); Bg2Set(d + XY(18, 9), v);
            v = SrcPtrRead(S, src + 6);
            Bg2Set(d + XY(12, 10), v); Bg2Set(d + XY(18, 10), v);
            src += 1; d += XY(1, 0);
        }
        d -= XY(1, 0) * 6;

        S = 0x1c74; src = 0;
        for (int i = 0; i < 6; i++)
        {
            int v = SrcPtrRead(S, src + 0);
            Bg2Set(d + XY(7, 14), v); Bg2Set(d + XY(7, 20), v);
            v = SrcPtrRead(S, src + 1);
            Bg2Set(d + XY(8, 14), v); Bg2Set(d + XY(8, 20), v);
            src += 2; d += XY(0, 1);
        }
        d -= XY(0, 1) * 6;

        S = 0x1c8c; src = 0;
        for (int i = 0; i < 5; i++)
        {
            Bg2Set(d + XY(7, 9), SrcPtrRead(S, src + 0));
            Bg2Set(d + XY(7, 10), SrcPtrRead(S, src + 1));
            Bg2Set(d + XY(7, 11), SrcPtrRead(S, src + 2));
            Bg2Set(d + XY(7, 12), SrcPtrRead(S, src + 3));
            Bg2Set(d + XY(7, 13), SrcPtrRead(S, src + 4));
            src += 5; d += XY(1, 0);
        }
        d -= XY(1, 0) * 5;

        for (int i = 0; i < 4; i++)
        {
            Bg2Set(d + XY(14, 28), Get_dung_bg2(d + XY(14, 28)) | 0x2000);
            Bg2Set(d + XY(14, 29), Get_dung_bg2(d + XY(14, 29)) | 0x2000);
            d += XY(1, 0);
        }
    }

    public static void RoomDraw_FortuneTellerRoom(int dsto)
    {
        ushort srcOff = 0x202e;
        ushort s0 = SrcPtrRead(srcOff, 0), s1 = SrcPtrRead(srcOff, 1);
        for (int i = 0; i < 6; i++)
        {
            Set_dung_bg2(dsto + XY(1 + i * 2, 0), s0); Set_dung_bg2(dsto + XY(2 + i * 2, 0), s0);
            Set_dung_bg2(dsto + XY(1 + i * 2, 1), s0); Set_dung_bg2(dsto + XY(2 + i * 2, 1), s0);
            Set_dung_bg2(dsto + XY(1 + i * 2, 2), s1); Set_dung_bg2(dsto + XY(2 + i * 2, 2), (ushort)(s1 | 0x4000));
        }
        for (int r = 0; r < 3; r++)
        {
            ushort v2 = SrcPtrRead(srcOff, 2 + r), v5 = SrcPtrRead(srcOff, 5 + r);
            Set_dung_bg2(dsto + XY(0, 3 + r), v2); Set_dung_bg2(dsto + XY(2, 3 + r), v2); Set_dung_bg2(dsto + XY(10, 3 + r), v2); Set_dung_bg2(dsto + XY(12, 3 + r), v2);
            Set_dung_bg2(dsto + XY(1, 3 + r), (ushort)(v2 | 0x4000)); Set_dung_bg2(dsto + XY(3, 3 + r), (ushort)(v2 | 0x4000)); Set_dung_bg2(dsto + XY(11, 3 + r), (ushort)(v2 | 0x4000)); Set_dung_bg2(dsto + XY(13, 3 + r), (ushort)(v2 | 0x4000));
            Set_dung_bg2(dsto + XY(4, 3 + r), v5); Set_dung_bg2(dsto + XY(6, 3 + r), v5); Set_dung_bg2(dsto + XY(8, 3 + r), v5);
            Set_dung_bg2(dsto + XY(5, 3 + r), (ushort)(v5 | 0x4000)); Set_dung_bg2(dsto + XY(7, 3 + r), (ushort)(v5 | 0x4000)); Set_dung_bg2(dsto + XY(9, 3 + r), (ushort)(v5 | 0x4000));
        }
        ushort v6 = SrcPtrRead(srcOff, 3 + 5), v7 = SrcPtrRead(srcOff, 3 + 6);  // src advanced by 3 in the loop above
        Set_dung_bg2(dsto + XY(0, 0), v6); Set_dung_bg2(dsto + XY(0, 1), v6);
        Set_dung_bg2(dsto + XY(13, 0), (ushort)(v6 | 0x4000)); Set_dung_bg2(dsto + XY(13, 1), (ushort)(v6 | 0x4000));
        Set_dung_bg2(dsto + XY(0, 2), v7); Set_dung_bg2(dsto + XY(13, 2), (ushort)(v7 | 0x4000));
        for (int i = 0; i < 4; i++)
        {
            ushort j1 = SrcPtrRead(srcOff, 10 + i), j2 = SrcPtrRead(srcOff, 14 + i), j3 = SrcPtrRead(srcOff, 18 + i), j4 = SrcPtrRead(srcOff, 22 + i);
            Set_dung_bg2(dsto + XY(3, 10 + i), j1); Set_dung_bg2(dsto + XY(10, 10 + i), (ushort)(j1 ^ 0x4000));
            Set_dung_bg2(dsto + XY(4, 10 + i), j2); Set_dung_bg2(dsto + XY(9, 10 + i), (ushort)(j2 ^ 0x4000));
            Set_dung_bg2(dsto + XY(5, 10 + i), j3); Set_dung_bg2(dsto + XY(8, 10 + i), (ushort)(j3 ^ 0x4000));
            Set_dung_bg2(dsto + XY(6, 10 + i), j4); Set_dung_bg2(dsto + XY(7, 10 + i), (ushort)(j4 ^ 0x4000));
        }
    }

    // C: dungeon.c:4937 - Water gate flooring tile update (uses kWatergateLayout defined elsewhere)
    public static void RoomTag_OperateWaterFlooring()
    {
        dung_load_ptr_offs = 0;
        int p = 0;
        for (;;)
        {
            dung_draw_width_indicator = 0;
            dung_draw_height_indicator = 0;
            if (p + 1 >= kWatergateLayout.Length) break;
            ushort t = (ushort)(kWatergateLayout[p] | (kWatergateLayout[p + 1] << 8));
            if (t == 0xffff) break;
            int w = (t & 3) + 1;
            int h = ((t >> 8) & 3) + 1;
            dung_draw_width_indicator = (ushort)w;
            dung_draw_height_indicator = (ushort)h;
            dung_load_ptr_offs += 3; p += 3;
            ushort srcOff = 0x110;
            int dsto2 = ((t & 0xfc) >> 2) | (((t >> 10) & 0x3f) << 6);
            for (int hh = 0; hh < h; hh++)
            {
                int dd = dsto2;
                for (int ww = 0; ww < w; ww++)
                {
                    for (int nn = 0; nn < 2; nn++)
                    {
                        Set_dung_bg1(dd + XY(0, nn * 2), SrcPtrRead(srcOff, 0));
                        Set_dung_bg1(dd + XY(1, nn * 2), SrcPtrRead(srcOff, 1));
                        Set_dung_bg1(dd + XY(2, nn * 2), SrcPtrRead(srcOff, 2));
                        Set_dung_bg1(dd + XY(3, nn * 2), SrcPtrRead(srcOff, 3));
                        Set_dung_bg1(dd + XY(0, nn * 2 + 1), SrcPtrRead(srcOff, 4));
                        Set_dung_bg1(dd + XY(1, nn * 2 + 1), SrcPtrRead(srcOff, 5));
                        Set_dung_bg1(dd + XY(2, nn * 2 + 1), SrcPtrRead(srcOff, 6));
                        Set_dung_bg1(dd + XY(3, nn * 2 + 1), SrcPtrRead(srcOff, 7));
                    }
                    dd += XY(4, 0);
                }
                dsto2 += XY(0, 4);
            }
            dung_draw_height_indicator = 0;  // C: do { ... } while (--dung_draw_height_indicator)
        }
    }

    // --- Ported functions ---
    public static void Dungeon_ResetTorchBackgroundAndPlayer()
    {
        byte ts = unchecked((byte)kSpiralTab1[dung_hdr_bg2_properties]);
        byte tm = 0x16;
        if ((ts & 0x80) != 0)
        {
            tm = 0x17;
            ts = 0;
        }
        if (dung_hdr_bg2_properties == 2)
            ts = 3;
        TM_copy = tm;
        TS_copy = ts;
        Hud.Hud_RestoreTorchBackground();
        Dungeon_ResetTorchBackgroundAndPlayerInner();
    }

    public static void ResetTorchBackgroundAndPlayerInner() => Dungeon_ResetTorchBackgroundAndPlayerInner();

    public static void Dungeon_ResetTorchBackgroundAndPlayerInner()
    {
        Ancilla.Ancilla_TerminateSelectInteractives(0);
        if (link_is_running != 0 && (enhanced_features0 & Features.kFeatures0_TurnWhileDashing) == 0 && !ParallelWorlds.Of123)   // (02:8B10)
        {
            link_auxiliary_state = 0;
            link_incapacitated_timer = 0;
            link_actual_vel_z = 0xff;
            g_ram[0xc7] = 0xff;
            link_delay_timer_spin_attack = 0;
            link_speed_setting = 0;
            Set_swimcoll_var5(0, (ushort)(Get_swimcoll_var5(0) & ~0xff));
            link_is_running = 0;
            link_player_handler_state = 0;
        }
    }

    public static void Link_CheckBunnyStatus()
    {
        if (link_player_handler_state == Player.kPlayerState_RecoilWall)
        {
            byte bunny = GameCode.Has(CodeDifference.SuperBunny) ? (byte)BG1HOFS_copy2 : link_is_bunny_mirror;
            link_player_handler_state =
                bunny == 0 ? Player.kPlayerState_Ground :
                GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0) ? Player.kPlayerState_TempBunny : Player.kPlayerState_PermaBunny;
        }
    }

    public static void ResetThenCacheRoomEntryProperties()
    {
        overworld_map_state = 0;
        subsubmodule_index = 0;
        overworld_screen_transition = 0;
        submodule_index = 0;
        dung_flag_statechange_waterpuzzle = 0;
        dung_flag_movable_block_was_pushed = 0;
        Player.CacheCameraProperties();
    }

    public static void Dungeon_ResetSprites()
    {
        Sprite.Dungeon_ResetSprites();
    }

    public static void SetAndSaveVisitedQuadrantFlags()
    {
        int idx = (quadrant_fullsize_y << 2) + (quadrant_fullsize_x << 1) + link_quadrant_y + link_quadrant_x;
        if (idx >= 0 && idx < kQuadrantVisitingFlags.Length)
            dung_quadrants_visited |= kQuadrantVisitingFlags[idx];
        Set_save_dung_info(dungeon_room_index, (ushort)(Get_save_dung_info(dungeon_room_index) | dung_quadrants_visited));
    }

    public static void SaveQuadrantsToSram()
    {
        Set_save_dung_info(dungeon_room_index, (ushort)(Get_save_dung_info(dungeon_room_index) | dung_quadrants_visited));
    }

    public static void Dungeon_PlayBlipAndCacheQuadrantVisits()
    {
        hud_floor_changed_timer = 1;
        sound_effect_2 = 36;
        SetAndSaveVisitedQuadrantFlags();
    }

    public static void Dungeon_FlagRoomData_Quadrants()
    {
        int idx = (quadrant_fullsize_y << 2) + (quadrant_fullsize_x << 1) + link_quadrant_y + link_quadrant_x;
        if (idx >= 0 && idx < kQuadrantVisitingFlags.Length)
            dung_quadrants_visited |= kQuadrantVisitingFlags[idx];
        Dung_SaveDataForCurrentRoom();
    }

    public static void Dung_SaveDataForCurrentRoom()
    {
        DungBigRoom.EndRun();   // port: a mod's big room: a sprite of another part saves the room Link is in
        if (RoomStore.AllDoors(dungeon_room_index))   // port: a mod's room's doors, all its slots
            RoomStore.SetExtDoors(dungeon_room_index, dung_door_opened | DoorSlots.HiOpened);
        Set_save_dung_info(dungeon_room_index, (ushort)(
            (dung_savegame_state_bits >> 4) |
            (dung_door_opened & 0xf000) |
            dung_quadrants_visited));
    }

    public static void OrientLampLightCone()
    {
        ReadOnlySpan<ushort> kOrientLampBgTab0 = [0, 256, 0, 256];
        ReadOnlySpan<ushort> kOrientLampBgTab1 = [0, 0, 256, 256];
        ReadOnlySpan<short> kOrientLampBgTab2 = [52, -2, 56, 6];
        ReadOnlySpan<short> kOrientLampBgTab3 = [64, 64, 82, -176];
        ReadOnlySpan<short> kOrientLampBgTab4 = [128, 384, 160, 160];

        if (hdr_dungeon_dark_with_lantern == 0 || submodule_index == 20)
            return;

        byte a = (byte)(link_direction_facing >> 1), idx = a;
        if (is_standing_in_doorway != 0)
        {
            idx = (byte)(is_standing_in_doorway & 0xfe);
            if (idx != 0)
            {
                if (a < 2)
                    idx += (byte)(((byte)(link_x_coord + 8) >= 0x80) ? 1 : 0);
                else
                    idx = a;
            }
            else
            {
                if (a >= 2)
                    idx += (byte)(((byte)link_y_coord >= 0x80) ? 1 : 0);
                else
                    idx = a;
            }
        }

        if (idx < 2)
        {
            BG1HOFS_copy2 = (ushort)(BG2HOFS_copy2 - (link_x_coord - 0x77) + kOrientLampBgTab0[idx]);
            ushort t = (ushort)(BG2VOFS_copy2 - (link_y_coord - 0x58) + kOrientLampBgTab1[idx] + kOrientLampBgTab2[idx] + kOrientLampBgTab3[idx]);
            if ((short)t < 0) t = 0;
            if (t > kOrientLampBgTab4[idx]) t = (ushort)kOrientLampBgTab4[idx];
            BG1VOFS_copy2 = (ushort)(t - kOrientLampBgTab3[idx]);
        }
        else
        {
            BG1VOFS_copy2 = (ushort)(BG2VOFS_copy2 - (link_y_coord - 0x72) + kOrientLampBgTab1[idx]);
            ushort t = (ushort)(BG2HOFS_copy2 - (link_x_coord - 0x58) + kOrientLampBgTab0[idx] + kOrientLampBgTab2[idx] + kOrientLampBgTab3[idx]);
            if ((short)t < 0) t = 0;
            if (t > kOrientLampBgTab4[idx]) t = (ushort)kOrientLampBgTab4[idx];
            BG1HOFS_copy2 = (ushort)(t - kOrientLampBgTab3[idx]);
        }
    }

    public static void Dungeon_HandleCamera()
    {
        if (ExtCamera.Leads && ExtCamera.Run(Dungeon_HandleCamera, room: true))   // port: a mod leads the camera (cutscene)
            return;
        if (RoomFrame.Camera())   // port: a mod's room with bounds: the view kept in them
            return;
        if (link_y_vel != 0)
        {
            int z = (allow_scroll_z != 0 && link_z_coord != 0xffff) ? link_z_coord : 0;
            // port: in a mod's big room the triggers are in the whole rectangle's frame
            int y = (DungBigRoom.Active ? DungBigRoom.CamY(link_y_coord - z) : ((link_y_coord - z) & 0x1ff)) + 12;
            int scrollamt = 1;
            int y_vel_abs;
            if ((sbyte)link_y_vel < 0) { scrollamt = -1; y_vel_abs = -(sbyte)link_y_vel; } else { y_vel_abs = link_y_vel; }
            for (int i = 0; i < y_vel_abs; i++)
            {
                int qm = quadrant_fullsize_y >> 1;
                if ((sbyte)link_y_vel < 0)
                {
                    if (y > camera_y_coord_scroll_low) continue;
                }
                else
                {
                    if (y < camera_y_coord_scroll_hi) continue;
                    qm += 2;
                }
                if (BG2VOFS_copy2 == room_bounds_y[qm]) continue;
                BG2VOFS_copy2 = (ushort)(BG2VOFS_copy2 + scrollamt);
                if (dungeon_room_index == 0xffff) continue;
                BG1VOFS_subpixel += 0x8000;
                BG1VOFS_copy2 = (ushort)(BG1VOFS_copy2 + (scrollamt >> 1) + ((BG1VOFS_subpixel & 0x8000) == 0 ? 1 : 0));
                camera_y_coord_scroll_low = (ushort)(camera_y_coord_scroll_low + scrollamt);
                camera_y_coord_scroll_hi = (ushort)(camera_y_coord_scroll_low + 2);
            }
        }
        if (link_x_vel != 0)
        {
            int x = (DungBigRoom.Active ? DungBigRoom.CamX(link_x_coord) : (link_x_coord & 0x1ff)) + 8;   // port: a big room
            int scrollamt = 1;
            int x_vel_abs;
            if ((sbyte)link_x_vel < 0) { scrollamt = -1; x_vel_abs = -(sbyte)link_x_vel; } else { x_vel_abs = link_x_vel; }
            for (int i = 0; i < x_vel_abs; i++)
            {
                int qm = quadrant_fullsize_x >> 1;
                if ((sbyte)link_x_vel < 0)
                {
                    if (x > camera_x_coord_scroll_low) continue;
                }
                else
                {
                    if (x < camera_x_coord_scroll_hi) continue;
                    qm += 2;
                }
                if (BG2HOFS_copy2 == room_bounds_x[qm]) continue;
                BG2HOFS_copy2 = (ushort)(BG2HOFS_copy2 + scrollamt);
                if (dungeon_room_index == 0xffff) continue;
                BG1HOFS_subpixel += 0x8000;
                BG1HOFS_copy2 = (ushort)(BG1HOFS_copy2 + (scrollamt >> 1) + ((BG1HOFS_subpixel & 0x8000) == 0 ? 1 : 0));
                camera_x_coord_scroll_low = (ushort)(camera_x_coord_scroll_low + scrollamt);
                camera_x_coord_scroll_hi = (ushort)(camera_x_coord_scroll_low + 2);
            }
        }
        if (dungeon_room_index != 0xffff)
        {
            if (dung_hdr_bg2_properties == 0 || dung_hdr_bg2_properties == 2 || dung_hdr_bg2_properties == 3 || dung_hdr_bg2_properties == 4 || dung_hdr_bg2_properties >= 6)
            {
                BG1HOFS_copy2 = BG2HOFS_copy2;
                BG1VOFS_copy2 = BG2VOFS_copy2;
            }
        }
    }
    public static void MirrorBg1Bg2Offs()
    {
        BG1HOFS_copy2 = BG1HOFS_copy = BG2HOFS_copy2;
        BG1VOFS_copy2 = BG1VOFS_copy = BG2VOFS_copy2;
    }
}
