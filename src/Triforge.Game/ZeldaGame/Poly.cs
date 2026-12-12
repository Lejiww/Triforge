using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.TypeHelpers;

namespace Triforge.ZeldaGame;

/// <summary>
/// Polygon renderer for Mode 7 effects (triforce room).
/// Ported from poly.c
/// </summary>
public static partial class Poly
{
    private struct Vertex3
    {
        public sbyte x, y, z;
        public Vertex3(sbyte x, sbyte y, sbyte z) { this.x = x; this.y = y; this.z = z; }
    }

    private struct PolyConfig
    {
        public byte num_vtx, num_poly;
        public ushort vtx_val, polys_val;
        public Vertex3[] vertex;
        public byte[] poly;
    }

    private static readonly sbyte[] kPolySinCos = {
        0,   2,   3,   5,   6,   8,   9,  11,  12,  14,  16,  17,  19,  20,  22,  23,
        24,  26,  27,  29,  30,  32,  33,  34,  36,  37,  38,  39,  41,  42,  43,  44,
        45,  46,  47,  48,  49,  50,  51,  52,  53,  54,  55,  56,  56,  57,  58,  59,
        59,  60,  60,  61,  61,  62,  62,  62,  63,  63,  63,  64,  64,  64,  64,  64,
        64,  64,  64,  64,  64,  64,  63,  63,  63,  62,  62,  62,  61,  61,  60,  60,
        59,  59,  58,  57,  56,  56,  55,  54,  53,  52,  51,  50,  49,  48,  47,  46,
        45,  44,  43,  42,  41,  39,  38,  37,  36,  34,  33,  32,  30,  29,  27,  26,
        24,  23,  22,  20,  19,  17,  16,  14,  12,  11,   9,   8,   6,   5,   3,   2,
        0,  -2,  -3,  -5,  -6,  -8,  -9, -11, -12, -14, -16, -17, -19, -20, -22, -23,
       -24, -26, -27, -29, -30, -32, -33, -34, -36, -37, -38, -39, -41, -42, -43, -44,
       -45, -46, -47, -48, -49, -50, -51, -52, -53, -54, -55, -56, -56, -57, -58, -59,
       -59, -60, -60, -61, -61, -62, -62, -62, -63, -63, -63, -64, -64, -64, -64, -64,
       -64, -64, -64, -64, -64, -64, -63, -63, -63, -62, -62, -62, -61, -61, -60, -60,
       -59, -59, -58, -57, -56, -56, -55, -54, -53, -52, -51, -50, -49, -48, -47, -46,
       -45, -44, -43, -42, -41, -39, -38, -37, -36, -34, -33, -32, -30, -29, -27, -26,
       -24, -23, -22, -20, -19, -17, -16, -14, -12, -11,  -9,  -8,  -6,  -5,  -3,  -2,
        0,   2,   3,   5,   6,   8,   9,  11,  12,  14,  16,  17,  19,  20,  22,  23,
        24,  26,  27,  29,  30,  32,  33,  34,  36,  37,  38,  39,  41,  42,  43,  44,
        45,  46,  47,  48,  49,  50,  51,  52,  53,  54,  55,  56,  56,  57,  58,  59,
        59,  60,  60,  61,  61,  62,  62,  62,  63,  63,  63,  64,  64,  64,  64,  64,
    };

    private static readonly Vertex3[] kPoly0_Vtx = {
        new(  0,  65,   0),
        new(  0, -65,   0),
        new(  0,   0, -40),
        new(-40,   0,   0),
        new(  0,   0,  40),
        new( 40,   0,   0),
    };
    private static readonly byte[] kPoly0_Polys = {
        3, 0, 5, 2, 4,
        3, 0, 2, 3, 1,
        3, 0, 3, 4, 2,
        3, 0, 4, 5, 3,
        3, 1, 2, 5, 4,
        3, 1, 3, 2, 1,
        3, 1, 4, 3, 2,
        3, 1, 5, 4, 3,
    };
    private static readonly Vertex3[] kPoly1_Vtx = {
        new(  0,  40,  10),
        new( 40, -40,  10),
        new(-40, -40,  10),
        new(  0,  40, -10),
        new(-40, -40, -10),
        new( 40, -40, -10),
    };
    private static readonly byte[] kPoly1_Polys = {
        3, 0, 1, 2, 7,
        3, 3, 4, 5, 6,
        4, 0, 3, 5, 1, 5,
        4, 1, 5, 4, 2, 4,
        4, 3, 0, 2, 4, 3,
    };

    private static readonly PolyConfig[] kPolyConfigs = {
        new() { num_vtx = 6, num_poly = 8, vtx_val = 0xff98, polys_val = 0xffaa, vertex = kPoly0_Vtx, poly = kPoly0_Polys },
        new() { num_vtx = 6, num_poly = 5, vtx_val = 0xffd2, polys_val = 0xffe4, vertex = kPoly1_Vtx, poly = kPoly1_Polys },
    };

    private static readonly uint[] kPoly_RasterColors = {
        0x00, 0xff, 0xff00, 0xffff,
        0xff0000, 0xff00ff, 0xffff00, 0xffffff,
        0xff000000, 0xff0000ff, 0xff00ff00, 0xff00ffff,
        0xffff0000, 0xffff00ff, 0xffffff00, 0xffffffff,
    };
    private static readonly ushort[] kPoly_LeftSideMask = { 0xffff, 0x7f7f, 0x3f3f, 0x1f1f, 0x0f0f, 0x0707, 0x0303, 0x0101 };
    private static readonly ushort[] kPoly_RightSideMask = { 0x8080, 0xc0c0, 0xe0e0, 0xf0f0, 0xf8f8, 0xfcfc, 0xfefe, 0xffff };

    public static ushort Poly_Divide(ushort a, ushort b)
    {
        poly_tmp1 = (ushort)(Sign16(a) ? (ushort)(-(short)a) : a);
        poly_tmp0 = b;
        while (poly_tmp0 >= 256)
        {
            poly_tmp0 >>= 1;
            poly_tmp1 >>= 1;
        }
        int q = poly_tmp1 / poly_tmp0;
        return (ushort)(Sign16(a) ? -q : q);
    }

    public static void RunFrame() { Poly_RunFrame(); }  // entry used by ZeldaRtl

    public static void Poly_RunFrame()
    {
        Polyhedral_EmptyBitMapBuffer();
        Polyhedral_SetShapePointer();
        Polyhedral_SetRotationMatrix();
        Polyhedral_OperateRotation();
        Polyhedral_DrawPolyhedron();
    }

    public static void Polyhedral_SetShapePointer()
    {
        poly_var1 = (ushort)(poly_config1 * 2 + 0x80);
        poly_tmp0 = (ushort)(poly_which_model * 2);

        var poly_config = kPolyConfigs[poly_which_model];
        poly_config_num_vertex = poly_config.num_vtx;
        poly_config_num_polys = poly_config.num_poly;
        poly_fromlut_ptr2 = poly_config.vtx_val;
        poly_fromlut_ptr4 = poly_config.polys_val;
    }

    public static void Polyhedral_SetRotationMatrix()
    {
        poly_sin_a = (ushort)(sbyte)kPolySinCos[poly_a];
        poly_cos_a = (ushort)(sbyte)kPolySinCos[poly_a + 64];
        poly_sin_b = (ushort)(sbyte)kPolySinCos[poly_b];
        poly_cos_b = (ushort)(sbyte)kPolySinCos[poly_b + 64];
        poly_e0 = (ushort)(((short)poly_sin_b * (sbyte)poly_sin_a >> 8) << 2);
        poly_e1 = (ushort)(((short)poly_cos_b * (sbyte)poly_cos_a >> 8) << 2);
        poly_e2 = (ushort)(((short)poly_cos_b * (sbyte)poly_sin_a >> 8) << 2);
        poly_e3 = (ushort)(((short)poly_sin_b * (sbyte)poly_cos_a >> 8) << 2);
    }

    public static void Polyhedral_OperateRotation()
    {
        var poly_config = kPolyConfigs[poly_which_model];
        var vtx = poly_config.vertex;
        int i = poly_config_num_vertex;
        do
        {
            i -= 1;
            // C reads the Vertex3 bytes backwards: x <- src[2] (.z), y <- src[1], z <- src[0] (.x)
            poly_fromlut_x = (byte)vtx[i].z;
            poly_fromlut_y = (byte)vtx[i].y;
            poly_fromlut_z = (byte)vtx[i].x;
            Polyhedral_RotatePoint();
            Polyhedral_ProjectPoint();
            Set_poly_arr_x(i, (byte)(poly_base_x + (byte)poly_f0));
            Set_poly_arr_y(i, (byte)(poly_base_y - (byte)poly_f1));
        } while (i != 0);
    }

    public static void Polyhedral_RotatePoint()
    {
        int x = (sbyte)poly_fromlut_x;
        int y = (sbyte)poly_fromlut_y;
        int z = (sbyte)poly_fromlut_z;

        poly_f0 = (ushort)((short)poly_cos_b * z - (short)poly_sin_b * x);
        poly_f1 = (ushort)((short)poly_e0 * z + (short)poly_cos_a * y + (short)poly_e2 * x);
        poly_f2 = (ushort)(((short)poly_e3 * z >> 8) - ((short)poly_sin_a * y >> 8) + ((short)poly_e1 * x >> 8) + poly_var1);
    }

    public static void Polyhedral_ProjectPoint()
    {
        poly_f0 = Poly_Divide(poly_f0, poly_f2);
        poly_f1 = Poly_Divide(poly_f1, poly_f2);
    }

    public static void Polyhedral_DrawPolyhedron()
    {
        var poly_config = kPolyConfigs[poly_which_model];
        var src = poly_config.poly;
        int srcIdx = 0;
        do
        {
            poly_num_vertex_in_poly = src[srcIdx++];
            g_ram[0x1FB0] = poly_num_vertex_in_poly; // BYTE(poly_tmp0)
            Set_poly_xy_coords(0, (byte)(poly_num_vertex_in_poly * 2));

            int ii = 1;
            do
            {
                int j = src[srcIdx++];
                Set_poly_xy_coords(ii + 0, Get_poly_arr_x(j));
                Set_poly_xy_coords(ii + 1, Get_poly_arr_y(j));
                ii += 2;
            } while (--g_ram[0x1FB0] != 0); // --BYTE(poly_tmp0)

            poly_raster_color_config = src[srcIdx++];
            int order = Polyhedral_CalculateCrossProduct();
            if (order > 0)
            {
                Polyhedral_SetForegroundColor();
                Polyhedral_DrawFace();
            }
        } while (--poly_config_num_polys != 0);
    }

    public static void Polyhedral_SetForegroundColor()
    {
        byte t = (byte)(poly_which_model != 0 ? (poly_config1 >> 5) : 0);
        byte a = (byte)((poly_tmp0 << (t + 1)) >> 8);
        Polyhedral_SetColorMask(a <= 1 ? 1 : a >= 7 ? 7 : a);
    }

    public static short Polyhedral_CalculateCrossProduct()
    {
        short a = (short)(Get_poly_xy_coords(3) - Get_poly_xy_coords(1));
        int tmp = a * (sbyte)(Get_poly_xy_coords(6) - Get_poly_xy_coords(4));
        a = (short)(Get_poly_xy_coords(5) - Get_poly_xy_coords(3));
        tmp -= a * (sbyte)(Get_poly_xy_coords(4) - Get_poly_xy_coords(2));
        poly_tmp0 = (ushort)tmp;
        return (short)tmp;
    }

    public static void Polyhedral_SetColorMask(int c)
    {
        uint v = kPoly_RasterColors[c];
        poly_raster_color0 = (ushort)v;
        poly_raster_color1 = (ushort)(v >> 16);
    }

    public static void Polyhedral_EmptyBitMapBuffer()
    {
        Array.Clear(g_ram, 0xe800, 0x800);
    }

    public static void Polyhedral_DrawFace()
    {
        int n = Get_poly_xy_coords(0);
        byte min_y = Get_poly_xy_coords(n);
        int min_idx = n;
        while ((n -= 2) != 0)
        {
            if (Get_poly_xy_coords(n) < min_y)
            {
                min_y = Get_poly_xy_coords(n);
                min_idx = n;
            }
        }
        poly_raster_dst_ptr = (ushort)(0xe800 + (((min_y & 0x38) ^ (((min_y & 0x20) != 0) ? 0x24 : 0)) << 6) + (min_y & 7) * 2);
        poly_cur_vertex_idx0 = (byte)min_idx;
        poly_cur_vertex_idx1 = (byte)min_idx;
        poly_total_num_steps = (byte)(Get_poly_xy_coords(0) >> 1);
        poly_y0_cur = min_y;
        poly_y1_cur = min_y;
        poly_x0_cur = Get_poly_xy_coords(min_idx - 1);
        poly_x1_cur = Get_poly_xy_coords(min_idx - 1);
        if (Polyhedral_SetLeft() || Polyhedral_SetRight())
            return;
        for (; ; )
        {
            Polyhedral_FillLine();
            if ((byte)poly_raster_dst_ptr != 0x0e)
            {
                poly_raster_dst_ptr += 2;
            }
            else
            {
                byte a = (byte)((poly_raster_dst_ptr >> 8) + 2);
                poly_raster_dst_ptr = (ushort)((a ^ (((a & 8) != 0) ? 0 : 0x19)) << 8);
            }
            if (poly_y0_cur == poly_y0_trig)
            {
                poly_x0_cur = poly_x0_target;
                if (Polyhedral_SetLeft())
                    return;
            }
            poly_y0_cur++;
            if (poly_y1_cur == poly_y1_trig)
            {
                poly_x1_cur = poly_x1_target;
                if (Polyhedral_SetRight())
                    return;
            }
            poly_y1_cur++;
            poly_x0_frac = (ushort)(poly_x0_frac + poly_x0_step);
            poly_x1_frac = (ushort)(poly_x1_frac + poly_x1_step);
        }
    }

    private static void PolyWriteWord(int addr, ushort mask, ushort color)
    {
        ushort v = BitConverter.ToUInt16(g_ram, addr);
        BitConverter.GetBytes((ushort)(v ^ ((v ^ color) & mask))).CopyTo(g_ram, addr);
    }

    private static void PolyFillWord(int addr, ushort color)
    {
        BitConverter.GetBytes(color).CopyTo(g_ram, addr);
    }

    public static void Polyhedral_FillLine()
    {
        ushort left = kPoly_LeftSideMask[(poly_x0_frac >> 8) & 7];
        ushort right = kPoly_RightSideMask[(poly_x1_frac >> 8) & 7];
        poly_tmp2 = (byte)((poly_x0_frac >> 8) & 0x38);
        int d0 = (poly_x1_frac >> 8) & 0x38;
        int ptrBase = poly_raster_dst_ptr + d0 * 4;
        if ((d0 - poly_tmp2) == 0)
        {
            poly_tmp1 = (ushort)(left & right);
            PolyWriteWord(ptrBase, poly_tmp1, poly_raster_color0);
            PolyWriteWord(ptrBase + 16, poly_tmp1, poly_raster_color1);
            return;
        }
        if ((d0 - poly_tmp2) < 0)
            return;
        int nn = (d0 - poly_tmp2) >> 3;
        PolyWriteWord(ptrBase, right, poly_raster_color0);
        PolyWriteWord(ptrBase + 16, right, poly_raster_color1);
        ptrBase -= 0x20;
        while (--nn != 0)
        {
            PolyFillWord(ptrBase, poly_raster_color0);
            PolyFillWord(ptrBase + 16, poly_raster_color1);
            ptrBase -= 0x20;
        }
        PolyWriteWord(ptrBase, left, poly_raster_color0);
        PolyWriteWord(ptrBase + 16, left, poly_raster_color1);
        poly_tmp1 = left;
        poly_raster_numfull = 0;
    }

    public static bool Polyhedral_SetLeft()
    {
        int i;
        for (; ; )
        {
            if (Sign8(--poly_total_num_steps))
                return true;
            i = poly_cur_vertex_idx0 - 2;
            if (i == 0)
                i = Get_poly_xy_coords(0);
            if (Get_poly_xy_coords(i) < poly_y0_cur)
                return true;
            if (Get_poly_xy_coords(i) != poly_y0_cur)
                break;
            poly_x0_cur = Get_poly_xy_coords(i - 1);
            poly_cur_vertex_idx0 = (byte)i;
        }
        poly_y0_trig = Get_poly_xy_coords(i);
        poly_x0_target = Get_poly_xy_coords(i - 1);
        poly_cur_vertex_idx0 = (byte)i;
        int t = poly_x0_target - poly_x0_cur;
        int u = t;
        if (t < 0) t = -t;
        t = ((t & 0xff) << 8) / (byte)(poly_y0_trig - poly_y0_cur);
        poly_x0_frac = (ushort)((poly_x0_cur << 8) | 0x80);
        poly_x0_step = (ushort)(u < 0 ? -t : t);
        return false;
    }

    public static bool Polyhedral_SetRight()
    {
        int i;
        for (; ; )
        {
            if (Sign8(--poly_total_num_steps))
                return true;
            i = poly_cur_vertex_idx1;
            if (i == Get_poly_xy_coords(0))
                i = 0;
            i += 2;
            if (Get_poly_xy_coords(i) < poly_y1_cur)
                return true;
            if (Get_poly_xy_coords(i) != poly_y1_cur)
                break;
            poly_x1_cur = Get_poly_xy_coords(i - 1);
            poly_cur_vertex_idx1 = (byte)i;
        }
        poly_y1_trig = Get_poly_xy_coords(i);
        poly_x1_target = Get_poly_xy_coords(i - 1);
        poly_cur_vertex_idx1 = (byte)i;
        int t = poly_x1_target - poly_x1_cur;
        int u = t;
        if (t < 0) t = -t;
        t = ((t & 0xff) << 8) / (byte)(poly_y1_trig - poly_y1_cur);
        poly_x1_frac = (ushort)((poly_x1_cur << 8) | 0x80);
        poly_x1_step = (ushort)(u < 0 ? -t : t);
        return false;
    }
}
