using System;
using System.Diagnostics;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.TypeHelpers;
using static Triforge.ZeldaGame.Misc;

namespace Triforge.ZeldaGame;

/// <summary>
/// Ancilla (auxiliary game objects like arrows, bombs, boomerangs, etc.)
/// Ported from ancilla.c / ancilla.h - 68 ancilla types
/// </summary>
public static partial class Ancilla
{
    // Ancilla WRAM arrays (ancilla_x_lo[k], ...) are RamByteArray members of Ram (Variables.cs / Variables_ancilla.cs).

    // =========================================================================
    // Lookup Tables
    // =========================================================================

    private static readonly byte[] kAncilla_Pflags = {
        0,    8,  0x0c, 0x10, 0x10,    4, 0x10, 0x18,    8,    8,    8,    0, 0x14, 0, 0x10, 0x28,
        0x18, 0x10, 0x10, 0x10, 0x10,  0x0c,    8,    8, 0x50,    0, 0x10,    8, 0x40, 0,  0x0c, 0x24,
        0x10,  0x0c,    8, 0x10, 0x10,    4,  0x0c, 0x1c,    0, 0x10, 0x14, 0x14, 0x10, 8, 0x20, 0x10,
        0x10, 0x10,    4,    0, 0x80, 0x10,    4, 0x30, 0x14, 0x10,    0, 0x10,    0, 0,    8,    0,
        0x10,    8, 0x78, 0x80,
    };

    private static readonly sbyte[] kFireRod_Xvel2_C = { 0, 0, -40, 40, 0, 0, -48, 48, 0, 0, -64, 64 };

    private static sbyte[] kFireRod_Xvel2 => VersionTables.SBytes("kFireRod_Xvel2", kFireRod_Xvel2_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly sbyte[] kFireRod_Yvel2_C = { -40, 40, 0, 0, -48, 48, 0, 0, -64, 64, 0, 0 };
    private static sbyte[] kFireRod_Yvel2 => VersionTables.SBytes("kFireRod_Yvel2", kFireRod_Yvel2_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly byte[] kTagalongLayerBits = { 0x20, 0x10, 0x30, 0x20 };
    private static readonly byte[] kBombos_Sfx = { 0x80, 0x80, 0x80, 0, 0, 0x40, 0x40, 0x40 };
    public static readonly byte[] kBomb_Tab0_C = { 0xA0, 6, 4, 4, 4, 4, 4, 6, 6, 6, 6 };
    public static byte[] kBomb_Tab0 => VersionTables.Bytes("kBomb_Tab0", kBomb_Tab0_C);   // (a version's own: tools/RomData/code_operands.txt)

    private static readonly sbyte[] kAncilla_TileColl_Attrs = {
        0, 1, 0, 0, 1, 0, 0, 0, 0, 0, 3, 0, 0, 0, 0, 0,
        1, 1, 1, 1, 0, 0, 0, 0, 2, 2, 2, 2, 0, 3, 3, 3,
        0, 0, 0, 0, 0, 0, 1, 1, 4, 4, 4, 4, 4, 4, 4, 4,
        1, 1, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0, 3, 3, 3,
        0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 4, 4, 4, 4,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 0, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
    };

    private static readonly byte[] kAncilla_TileColl0_Attrs = {
        0, 1, 0, 3, 0, 0, 0, 0, 0, 0, 3, 0, 0, 0, 0, 0,
        1, 1, 1, 1, 0, 0, 0, 0, 2, 2, 2, 2, 0, 3, 3, 3,
        0, 0, 0, 0, 0, 0, 1, 1, 4, 4, 4, 4, 4, 4, 4, 4,
        1, 1, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0, 3, 3, 3,
        0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 4, 4, 4, 4,
        0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 0, 0,
        0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 0, 1,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
    };

    private static readonly byte[] kBomb_Draw_Tab0 = { 0, 1, 2, 3, 2, 3, 4, 5, 6, 7, 8, 9 };
    private static readonly byte[] kBomb_Draw_Tab2 = { 1, 4, 4, 4, 4, 4, 5, 4, 6, 6, 6 };

    private static readonly byte[] kMagicPowder_Tab0 = {
        13, 14, 15, 0, 1, 2, 3, 4, 5, 6, 10, 11, 12, 0, 1, 2,
        3, 4, 5, 6, 16, 17, 18, 0, 1, 2, 3, 4, 5, 6, 7, 8,
        9, 0, 1, 2, 3, 4, 5, 6,
    };

    private static readonly byte[] kAncilla_FloorFlags = { 0x20, 0x10 };

    // =========================================================================
    // Dispatch Table
    // =========================================================================

    private static readonly Action<int>[] kAncilla_Funcs = {
        Ancilla01_SomariaBullet,       // 0x01
        Ancilla02_FireRodShot,         // 0x02
        Ancilla_Empty,                 // 0x03
        Ancilla04_BeamHit,             // 0x04
        Ancilla05_Boomerang,           // 0x05
        Ancilla06_WallHit,             // 0x06
        Ancilla07_Bomb,                // 0x07
        Ancilla08_DoorDebris,          // 0x08
        Ancilla09_Arrow,               // 0x09
        Ancilla0A_ArrowInTheWall,      // 0x0A
        Ancilla0B_IceRodShot,          // 0x0B
        Ancilla_SwordBeam,             // 0x0C
        Ancilla0D_SpinAttackFullChargeSpark, // 0x0D
        Ancilla33_BlastWallExplosion,  // 0x0E
        Ancilla33_BlastWallExplosion,  // 0x0F
        Ancilla33_BlastWallExplosion,  // 0x10
        Ancilla11_IceRodWallHit,       // 0x11
        Ancilla33_BlastWallExplosion,  // 0x12
        Ancilla13_IceRodSparkle,       // 0x13
        Ancilla_Unused_14,             // 0x14
        Ancilla15_JumpSplash,          // 0x15
        Ancilla16_HitStars,            // 0x16
        Ancilla17_ShovelDirt,          // 0x17
        Ancilla18_EtherSpell,          // 0x18
        Ancilla19_BombosSpell,         // 0x19
        Ancilla1A_PowderDust,          // 0x1A
        Ancilla_SwordWallHit,          // 0x1B
        Ancilla1C_QuakeSpell,          // 0x1C
        Ancilla1D_ScreenShake,         // 0x1D
        Ancilla1E_DashDust,            // 0x1E
        Ancilla1F_Hookshot,            // 0x1F
        Ancilla20_Blanket,             // 0x20
        Ancilla21_Snore,               // 0x21
        Ancilla22_ItemReceipt,         // 0x22
        Ancilla23_LinkPoof,            // 0x23
        Ancilla24_Gravestone,          // 0x24
        Ancilla_Unused_25,             // 0x25
        Ancilla26_SwordSwingSparkle,   // 0x26
        Ancilla27_Duck,                // 0x27
        Ancilla28_WishPondItem,        // 0x28
        Ancilla29_MilestoneItemReceipt,// 0x29
        Ancilla2A_SpinAttackSparkleA,  // 0x2A
        Ancilla2B_SpinAttackSparkleB,  // 0x2B
        Ancilla2C_SomariaBlock,        // 0x2C
        Ancilla2D_SomariaBlockFizz,    // 0x2D
        Ancilla2E_SomariaBlockFission, // 0x2E
        Ancilla2F_LampFlame,           // 0x2F
        Ancilla30_ByrnaWindupSpark,    // 0x30
        Ancilla31_ByrnaSpark,          // 0x31
        Ancilla32_BlastWallFireball,   // 0x32
        Ancilla33_BlastWallExplosion,  // 0x33
        Ancilla34_SkullWoodsFire,      // 0x34
        Ancilla35_MasterSwordReceipt,  // 0x35
        Ancilla36_Flute,               // 0x36
        Ancilla37_WeathervaneExplosion,// 0x37
        Ancilla38_CutsceneDuck,        // 0x38
        Ancilla39_SomariaPlatformPoof, // 0x39
        Ancilla3A_BigBombExplosion,    // 0x3A
        Ancilla3B_SwordUpSparkle,      // 0x3B
        Ancilla3C_SpinAttackChargeSparkle, // 0x3C
        Ancilla3D_ItemSplash,          // 0x3D
        Ancilla_RisingCrystal,         // 0x3E
        Ancilla3F_BushPoof,            // 0x3F
        Ancilla40_DwarfPoof,           // 0x40
        Ancilla41_WaterfallSplash,     // 0x41
        Ancilla42_HappinessPondRupees, // 0x42
        Ancilla43_GanonsTowerCutscene, // 0x43
    };

    // =========================================================================
    // Core Coordinate Functions (public, used by other modules)
    // =========================================================================

    public static ushort Ancilla_GetX(int k)
    {
        return (ushort)(ancilla_x_lo[k] | (ancilla_x_hi[k] << 8));
    }

    public static ushort Ancilla_GetY(int k)
    {
        return (ushort)(ancilla_y_lo[k] | (ancilla_y_hi[k] << 8));
    }

    public static void Ancilla_SetX(int k, ushort x)
    {
        ancilla_x_lo[k] = (byte)x;
        ancilla_x_hi[k] = (byte)(x >> 8);
    }

    public static void Ancilla_SetY(int k, ushort y)
    {
        ancilla_y_lo[k] = (byte)y;
        ancilla_y_hi[k] = (byte)(y >> 8);
    }

    public static void Ancilla_SetXY(int k, int x, int y)
    {
        Ancilla_SetX(k, (ushort)x);
        Ancilla_SetY(k, (ushort)y);
    }

    // =========================================================================
    // Alloc functions
    // =========================================================================

    public static int Ancilla_AllocHigh()
    {
        for (int k = 9; k >= 0; k--)
        {
            if (Ram.ancilla_type[k] == 0)
                return k;
        }
        return ExtAncillaSlots.FreeAncilla();   // port: -1 unless a mod allowed more ancillae
    }

    public static int Ancilla_AllocInit(byte type, byte limit)
    {
        if (g_ram[kRam_BugsFixed] >= kBugFix_PolyRenderer)
            g_ram[0x0E] = (byte)(limit + 1); // BYTE(R14)

        int n = 0;
        for (int i = 0; i < 5; i++)
        {
            if (Ram.ancilla_type[i] == type)
                n++;
        }
        if (limit + 1 == n)
            return -1;

        for (int j = (type == 7 || type == 8) ? limit : (byte)4; j >= 0; j--)
        {
            if (Ram.ancilla_type[j] == 0)
                return j;
        }
        int ext = ExtAncillaSlots.FreeAncilla();   // port: a slot a mod allowed before overwriting a sparkle
        if (ext >= 0)
            return ext;

        int k = ancilla_alloc_rotate;
        do
        {
            if (--k < 0)
                k = limit;
            byte old_type = Ram.ancilla_type[k];
            if (old_type == 0x3c || old_type == 0x13 || old_type == 0x0a)
            {
                ancilla_alloc_rotate = (byte)k;
                return k;
            }
        } while (k != 0);

        ancilla_alloc_rotate = 0;
        return -1;
    }

    // =========================================================================
    // Main Entry Points
    // =========================================================================

    public static void Ancilla_Main()
    {
        Ancilla_WeaponTink();
        Ancilla_ExecuteAll();
    }

    public static void Ancilla_ExecuteAll()
    {
        for (int i = 9; i >= 0; i--)
        {
            cur_object_index = (byte)i;
            if (Ram.ancilla_type[i] != 0)
            {
                OamOwners.Begin();   // port: which object writes each OAM entry (motion smoothing)
                OamOverflow.Begin(17 + i);   // port
                Ancilla_ExecuteOne(Ram.ancilla_type[i], i);
                OamOverflow.End();   // port
                OamOwners.End(17 + i);   // port
            }
        }
        // port: the extra slots a mod allowed (Game.Limits.MaxAncillae), drawn into the extended OAM
        for (int i = ExtAncillaSlots.Ancillae.First; i < ExtAncillaSlots.Ancillae.End; i++)
        {
            if (Ram.ancilla_type[i] == 0)
                continue;
            cur_object_index = (byte)i;
            ExtSpriteSlots.ScratchBegin();
            Ancilla_ExecuteOne(Ram.ancilla_type[i], i);
            ExtSpriteSlots.ScratchEnd();
        }
    }

    public static void Ancilla_ExecuteOne(byte type, int k)
    {
        if (k < 6 || k >= ExtAncillaSlots.Ancillae.First)   // port: an extra slot draws like slots 0-5
        {
            ancilla_oam_idx[k] = (byte)Ancilla_AllocateOamFromRegion_A_or_D_or_F(k, ancilla_numspr[k]);
        }

        if (submodule_index == 0 && ancilla_timer[k] != 0)
            ancilla_timer[k] = (byte)(ancilla_timer[k] - 1);

        GameHost.Items.AncillaDrawing(k);   // port: a mod's look for this ancilla
        if (!GameHost.Items.RunsOwnAncilla(k))   // port: a mod's behavior for this ancilla
            kAncilla_Funcs[type - 1](k);
        GameHost.Items.AncillaDrawn(k);
    }

    /// <summary>The game's own behavior of ancilla k this frame (for a mod's behavior that runs it too).</summary>
    public static void RunGameRoutine(int k)   // port: the modding API's behaviors
    {
        byte type = ancilla_type[k];
        if (type != 0 && type <= kAncilla_Funcs.Length)
            kAncilla_Funcs[type - 1](k);
    }

    // =========================================================================
    // Movement Functions
    // =========================================================================

    public static void Ancilla_MoveX(int k)
    {
        uint t = (uint)(ancilla_x_subpixel[k] + (ancilla_x_lo[k] << 8) + (ancilla_x_hi[k] << 16) + ((sbyte)ancilla_x_vel[k] << 4));
        ancilla_x_subpixel[k] = (byte)t;
        ancilla_x_lo[k] = (byte)(t >> 8);
        ancilla_x_hi[k] = (byte)(t >> 16);
    }

    public static void Ancilla_MoveY(int k)
    {
        uint t = (uint)(ancilla_y_subpixel[k] + (ancilla_y_lo[k] << 8) + (ancilla_y_hi[k] << 16) + ((sbyte)ancilla_y_vel[k] << 4));
        ancilla_y_subpixel[k] = (byte)t;
        ancilla_y_lo[k] = (byte)(t >> 8);
        ancilla_y_hi[k] = (byte)(t >> 16);
    }

    public static void Ancilla_MoveZ(int k)
    {
        uint t = (uint)(ancilla_z_subpixel[k] + (ancilla_z[k] << 8) + ((sbyte)ancilla_z_vel[k] << 4));
        ancilla_z_subpixel[k] = (byte)t;
        ancilla_z[k] = (byte)(t >> 8);
    }

    // =========================================================================
    // Speed Projection
    // =========================================================================

    public static ProjectSpeedRet Ancilla_ProjectSpeedTowardsPlayer(int k, byte vel)
    {
        if (vel == 0)
            return default;

        PairU8 below = Ancilla_IsBelowLink(k);
        byte r12 = Sign8(below.b) ? (byte)(-(sbyte)below.b) : below.b;

        PairU8 right = Ancilla_IsRightOfLink(k);
        byte r13 = Sign8(right.b) ? (byte)(-(sbyte)right.b) : right.b;

        bool swapped = false;
        if (r13 < r12)
        {
            swapped = true;
            (r12, r13) = (r13, r12);
        }

        byte xvel = vel, yvel = 0;
        byte t = 0;
        byte v = vel;
        do
        {
            t += r12;
            if (t >= r13)
            {
                t -= r13;
                yvel++;
            }
        } while (--v != 0);

        if (swapped)
            (xvel, yvel) = (yvel, xvel);

        ProjectSpeedRet rv;
        rv.x = (byte)(right.a != 0 ? -xvel : xvel);
        rv.y = (byte)(below.a != 0 ? -yvel : yvel);
        rv.xdiff = right.b;
        rv.ydiff = below.b;
        return rv;
    }


    public static PairU8 Ancilla_IsRightOfLink(int k)
    {
        ushort x = (ushort)(link_x_coord - Ancilla_GetX(k));
        return new PairU8((byte)(Sign16(x) ? 1 : 0), (byte)x);
    }

    public static PairU8 Ancilla_IsBelowLink(int k)
    {
        int y = link_y_coord - Ancilla_GetY(k);
        return new PairU8((byte)(Sign16(y) ? 1 : 0), (byte)y);
    }


    // =========================================================================
    // SFX Helpers
    // =========================================================================

    public static void Ancilla_Sfx1_Pan(int k, byte v)
    {
        g_ram[0xCF8] = v;
        sound_effect_ambient = (byte)(v | Ancilla_CalculateSfxPan(k));
    }

    public static void Ancilla_Sfx2_Pan(int k, byte v)
    {
        g_ram[0xCF8] = v;
        sound_effect_1 = (byte)(v | Ancilla_CalculateSfxPan(k));
    }

    public static void Ancilla_Sfx3_Pan(int k, byte v)
    {
        g_ram[0xCF8] = v;
        sound_effect_2 = (byte)(v | Ancilla_CalculateSfxPan(k));
    }

    public static byte Ancilla_CalculateSfxPan(int k)
    {
        return CalculateSfxPan(Ancilla_GetX(k));
    }

    // =========================================================================
    // Empty / Unused handlers
    // =========================================================================

    public static void Ancilla_Empty(int k) { }
    public static void Ancilla_Unused_14(int k) { Debug.Assert(false, "Ancilla_Unused_14 called"); }
    public static void Ancilla_Unused_25(int k) { Debug.Assert(false, "Ancilla_Unused_25 called"); }

    // oam = byte address of the OamEnt in g_ram (C pointer semantics)
    private static void Ancilla_SetOam(int oam, ushort x, ushort y, byte chr, byte flags, byte big)
    {
        int addr = oam;
        byte yval = 0xf0;
        int xt = (enhanced_features0 & Features.kFeatures0_ExtendScreen64) != 0 ? 0x40 : 0;
        ViewReach.Widen(xt, out int xl, out int xr);  // port: draw in the whole visible view
        if ((ushort)(x + xl) < 256 + xl + xr && y < 256)
        {
            Oam.RecordTrueX(addr, x);
            big |= (byte)((x >> 8) & 1);
            Ram.g_ram[addr + 0] = (byte)x;
            if (y < 0xf0)
                yval = (byte)y;
        }
        Ram.g_ram[addr + 1] = yval;
        Ram.g_ram[addr + 2] = chr;
        Ram.g_ram[addr + 3] = flags;
        Ram.g_ram[0xA20 + ((oam - Oam.oam_buf) >> 2)] = big;
    }

    private static void Ancilla_SetOam_Safe(int oam, ushort x, ushort y, byte chr, byte flags, byte big)
    {
        int addr = oam;
        byte yval = 0xf0;
        Ram.g_ram[addr + 0] = (byte)x;
        int xt = (enhanced_features0 & Features.kFeatures0_ExtendScreen64) != 0 ? 0x48 : 0;
        ViewReach.Widen(xt, out int xl, out int xr);  // port: draw in the whole visible view
        int xo = xl > 0x80 ? xl : 0x80;
        if ((ushort)(x + xo) < (0x100 + xo + xr))
        {
            Oam.RecordTrueX(addr, x);
            big |= (byte)((x >> 8) & 1);
            if ((ushort)(y + 0x10) < 0x100)
                yval = (byte)y;
        }
        Ram.g_ram[addr + 1] = yval;
        Ram.g_ram[addr + 2] = chr;
        Ram.g_ram[addr + 3] = flags;
        Ram.g_ram[0xA20 + ((oam - Oam.oam_buf) >> 2)] = big;
    }
    private static void Oam_AllocateFromRegionA(int size) { Sprite.Oam_AllocateFromRegionA((byte)size); }
    private static void Oam_AllocateFromRegionC(int size) { Sprite.Oam_AllocateFromRegionC((byte)size); }
    private static void Oam_AllocateFromRegionD(int size) { Sprite.Oam_AllocateFromRegionD((byte)size); }
    private static readonly sbyte[] kMagicPowder_DrawX = {
        -5, -12,  2,  -9, -7, -10, -6, -2, -6, -12,  1, -6,  -6, -12,   1,  -6,
        -6, -12,  1,  -6, -6, -12,  1, -6, -6, -12,  1, -6, -17, -23, -14, -19,
        -11, -18, -9, -13, -4, -13, -1, -8, -3,  -9,  0, -5,  -3, -10,  -1,  -5,
        -4, -13, -1,  -8, -3,  -9,  0, -5, -3, -10, -1, -5,  -3, -13,  -1,  -8,
        9,  15,  6,  11,  3,  10,  1,  5, -4,   5, -7,  0,
    };
    private static readonly sbyte[] kMagicPowder_DrawY = {
        -20, -15, -13,  -7, -18, -13, -13, -13, -20, -13, -13,  -8, -20, -13, -13,  -8,
        -19, -12, -12,  -7, -18, -11, -11,  -6, -17, -10, -10,  -5, -16, -14, -12,  -9,
        -17, -14, -12,  -8, -18, -14, -13,  -6, -33, -31, -29, -26, -28, -25, -23, -19,
        -22, -18, -17, -10,  -2,   0,   2,   5,  -9,  -6,  -4,   0, -16, -12, -11,  -4,
        -16, -14, -12,  -9, -17, -14, -12,  -8, -18, -14, -13,  -6,
    };
    private static readonly byte[] kMagicPowder_Draw_Char = {
        9, 10, 10, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9, 9,
    };
    private static readonly byte[] kMagicPowder_Draw_Flags = {
        0x68, 0x24, 0xa2, 0x28, 0x68, 0xe2, 0x28, 0xa4, 0x68, 0xe2, 0xa4, 0x28, 0x22, 0xa4, 0xe8, 0x62,
        0x24, 0xa8, 0xe2, 0x64, 0x28, 0xa2, 0xe4, 0x68, 0x22, 0xa4, 0xe8, 0x62, 0xe2, 0xa4, 0xe8, 0x64,
        0xe8, 0xa8, 0xe4, 0x62, 0xe4, 0xa8, 0xe2, 0x68, 0xe2, 0xa4, 0xe8, 0x64, 0xe8, 0xa8, 0xe4, 0x62,
        0xe4, 0xa8, 0xe2, 0x68, 0xe2, 0xa4, 0xe8, 0x64, 0xe8, 0xa8, 0xe4, 0x62, 0xe4, 0xa8, 0xe2, 0x68,
        0xe2, 0xa4, 0xe8, 0x64, 0xe8, 0xa8, 0xe4, 0x62, 0xe4, 0xa8, 0xe2, 0x68,
    };
    private static void Ancilla_MagicPowder_Draw(int k)  // 88baeb
    {
        Ancilla_PrepOamCoord(k, out Point16U info);
        int oam = Oam.GetOamCurPtr();
        int b = ancilla_arr25[k];
        for (int i = 0; i < 4; i++, oam += 4)
        {
            Ancilla_SetOam(oam, (ushort)(info.x + kMagicPowder_DrawX[b * 4 + i]), (ushort)(info.y + kMagicPowder_DrawY[b * 4 + i]),
                           kMagicPowder_Draw_Char[b], (byte)(kMagicPowder_Draw_Flags[b * 4 + i] & ~0x30 | (byte)(oam_priority_value >> 8)), 0);
        }
    }
    private static int Ancilla_ReceiveItem_Draw(int k, int x, int y)  // 88c690
    {
        int oam = Oam.GetOamCurPtr();
        int j = ancilla_item_to_link[k];
        g_ram[oam + 2] = 0x24;  // oam->charnum
        byte a = SpriteMain.kWishPond2_OamFlags[j];
        if (Sign8(a))
            a = ancilla_arr4[k];
        Ancilla_SetOam(oam, (ushort)x, (ushort)y, 0x24, (byte)(a * 2 | 0x30), Misc.kReceiveItem_Tab1[j]);
        oam += 4;
        if (Misc.kReceiveItem_Tab1[j] == 0)
        {
            Ancilla_SetOam(oam, (ushort)x, (ushort)(y + 8), 0x34, (byte)(a * 2 | 0x30), 0);
            oam += 4;
        }
        return oam;
    }
    private static void AncillaAdd_OccasionalSparkle(int k)
    {
        if ((frame_counter & 7) == 0)
            AncillaAdd_SwordChargeSparkle(k);
    }
    private static void ItemReceipt_TransmuteToRisingCrystal(int k)
    {
        Ram.ancilla_type[k] = 0x3e;
        ancilla_y_vel[k] = 0;
        ancilla_x_vel[k] = 0;
        ancilla_y_subpixel[k] = 0;
        Ancilla_RisingCrystal(k);
    }
    private static void DecodeAnimatedSpriteTile_variable(byte idx) { LoadGfx.DecodeAnimatedSpriteTile_variable(idx); }
    private static void DecompressShieldGraphics() { LoadGfx.DecompressShieldGraphics(); }
    private static void DecompressSwordGraphics() { LoadGfx.DecompressSwordGraphics(); }
    private static void ItemReceipt_GiveBottledItem(byte item) { Misc.ItemReceipt_GiveBottledItem(item); }
    private static byte zelda_read_apui00() => Audio.zelda_read_apui00();
    public static void Ancilla_TerminateSparkleObjects()
    {
        for (int i = 9; i >= 0; i--)
        {
            if (Ram.ancilla_type[i] == 0x3c || Ram.ancilla_type[i] == 0x13)
                Ram.ancilla_type[i] = 0;
        }
        for (int i = ExtAncillaSlots.Ancillae.First; i < ExtAncillaSlots.Ancillae.End; i++)   // port: extra slots
        {
            if (Ram.ancilla_type[i] == 0x3c || Ram.ancilla_type[i] == 0x13)
                Ram.ancilla_type[i] = 0;
        }
    }

    // RAM variables defined locally in ancilla.c
    private const int link_z_coord_offset = 0x24; // BYTE(link_z_coord)
    private const int index_of_interacting_tile_offset = 0x76;

    // Constants used by ported handlers
    private static readonly byte[] kReceiveItem_Tab0 = { 5, 1, 4 };
    private static readonly byte[] kReceiveItem_Tab4 = { 9, 5, 5 };
    private static readonly byte[] kReceiveItem_Tab5 = { 0x24, 0x25, 0x26 };
    private static readonly short[] kReceiveItemMsgs = {
        -1, 0x70, 0x77, 0x52,   -1, 0x78,  0x78, 0x62, 0x61, 0x66, 0x69, 0x53, 0x52, 0x56,   -1,  0x64,
        0x63, 0x65, 0x51, 0x54, 0x67, 0x68,  0x6b, 0x77, 0x79, 0x55, 0x6e, 0x58, 0x6d, 0x5d, 0x57,  0x5e,
        -1, 0x74, 0x75, 0x76,   -1, 0x5f, 0x158,   -1, 0x6a, 0x5c, 0x8f, 0x71, 0x72, 0x73, 0x71,  0x72,
        0x73, 0x6a, 0x6c, 0x60,   -1,   -1,    -1, 0x59, 0x84, 0x5a,   -1,   -1,   -1,   -1,   -1, 0x159,
        -1,   -1,   -1,   -1,   -1,   -1,    -1,   -1,   -1, 0xdb, 0x67, 0x7c,
    };
    private static readonly short[] kReceiveItemMsgs2 = { 0x5b, 0x83 };
    private static readonly short[] kReceiveItemMsgs3 = { -1, 0x155, 0x156, 0x157 };
    private static readonly byte[] kTravelBird_DmaStuffs = { 0, 0x20, 0x40, 0xe0 };
    private static readonly sbyte[] kTravelBird_Draw_X = { 0, -9, -9 };
    private static readonly sbyte[] kTravelBird_Draw_Y = { 0, 12, 20 };
    private static readonly byte[] kTravelBird_Draw_Char = { 0xe, 0, 2 };
    private static readonly byte[] kTravelBird_Draw_Flags = { 0x22, 0x2e, 0x2e };

    // Player state constants
    private const byte kPlayerState_Swimming = Player.kPlayerState_Swimming;
    private const byte kPlayerState_PermaBunny = Player.kPlayerState_PermaBunny;
    private const byte kPlayerState_Ground = Player.kPlayerState_Ground;
    private const byte kPlayerState_ReceivingEther = Player.kPlayerState_ReceivingEther;
    private const byte kPlayerState_ReceivingBombos = Player.kPlayerState_ReceivingBombos;

    public struct CheckPlayerCollOut { public ushort r4, r6, r8, r10; }
    public struct AncillaRadialProjection { public byte r0, r2, r4, r6; }

    // =========================================================================
    // Weapon Tink (repulse spark)
    // =========================================================================


    // =========================================================================
    // Tile Collision
    // =========================================================================









    // =========================================================================
    // Sprite Collision
    // =========================================================================



    // =========================================================================
    // OAM Helpers
    // =========================================================================

    public static int Ancilla_AllocateOamFromRegion_A_or_D_or_F(int k, byte size)
    {
        if (sort_sprites_setting != 0)
        {
            if (ancilla_floor[k] != 0)
                return Sprite.Oam_AllocateFromRegionF(size);
            else
                return Sprite.Oam_AllocateFromRegionD(size);
        }
        else
        {
            return Sprite.Oam_AllocateFromRegionA(size);
        }
    }

    public static void Ancilla_AllocateOamFromRegion_B_or_E(byte size)
    {
        if (sort_sprites_setting == 0)
            Sprite.Oam_AllocateFromRegionB(size);
        else
            Sprite.Oam_AllocateFromRegionE(size);
    }

    public static void Ancilla_PrepOamCoord(int k, out Point16U info)
    {
        oam_priority_value = (ushort)(kTagalongLayerBits[ancilla_floor[k]] << 8);
        info.x = (ushort)(Ancilla_GetX(k) - BG2HOFS_copy2);
        info.y = (ushort)(Ancilla_GetY(k) - BG2VOFS_copy2);
    }

    public static void Ancilla_PrepAdjustedOamCoord(int k, out Point16U info)
    {
        oam_priority_value = (ushort)(kTagalongLayerBits[ancilla_floor[k]] << 8);
        info.x = (ushort)(Ancilla_GetX(k) - BG2HOFS_copy);
        info.y = (ushort)(Ancilla_GetY(k) - BG2VOFS_copy);
    }


    // =========================================================================
    // Ancilla Add functions (public, called by other modules)
    // =========================================================================

    public static int Ancilla_AddAncilla(byte a, byte y)
    {
        int k = Ancilla_AllocInit(a, y);
        if (k >= 0)
        {
            Ram.ancilla_type[k] = a;
            ancilla_floor[k] = link_is_on_lower_level;
            ancilla_floor2[k] = link_is_on_lower_level_mirror;
            ancilla_y_vel[k] = 0;
            ancilla_x_vel[k] = 0;
            ancilla_objprio[k] = 0;
            ancilla_U[k] = 0;
            ancilla_numspr[k] = kAncilla_Pflags[a];
        }
        return k;
    }

    public static int AncillaAdd_AddAncilla_Bank08(byte type, byte y)
    {
        int k = Ancilla_AllocInit(type, y);
        if (k >= 0)
        {
            Ram.ancilla_type[k] = type;
            ancilla_numspr[k] = kAncilla_Pflags[type];
            ancilla_floor[k] = link_is_on_lower_level;
            ancilla_floor2[k] = link_is_on_lower_level_mirror;
            ancilla_y_vel[k] = 0;
            ancilla_x_vel[k] = 0;
            ancilla_objprio[k] = 0;
            ancilla_U[k] = 0;
        }
        return k;
    }

    public static byte Ancilla_TerminateSelectInteractives(byte y)
    {
        int i = 5;
        do
        {
            if (Ram.ancilla_type[i] == 0x3e)
            {
                y = (byte)i;
            }
            else if (Ram.ancilla_type[i] == 0x2c)
            {
                dung_flag_somaria_block_switch = 0;
                if ((bitmask_of_dragstate & 0x80) != 0)
                {
                    bitmask_of_dragstate = 0;
                    link_speed_setting = 0;
                }
            }

            if (Sign8(link_state_bits))
            {
                if (i + 1 != flag_is_ancilla_to_pick_up)
                    Ram.ancilla_type[i] = 0;
            }
            else
            {
                if (i + 1 == flag_is_ancilla_to_pick_up)
                    flag_is_ancilla_to_pick_up = 0;
                Ram.ancilla_type[i] = 0;
            }
        } while (--i >= 0);

        if ((link_position_mode & 0x10) != 0)
        {
            link_incapacitated_timer = 0;
            link_position_mode = 0;
        }
        flute_countdown = 0;
        tagalong_event_flags = 0;
        g_ram[0x2F3] = 0; // byte_7E02F3
        flag_for_boomerang_in_place = 0;
        is_archer_or_shovel_game = 0;
        link_disable_sprite_damage = 0;
        g_ram[0x3FD] = 0; // byte_7E03FD
        link_electrocute_on_touch = 0;
        if (link_player_handler_state == 19)
        {
            link_player_handler_state = 0;
            button_mask_b_y &= unchecked((byte)~0x40);
            link_cant_change_direction &= unchecked((byte)~1);
            link_position_mode &= unchecked((byte)~4);
            related_to_hookshot = 0;
        }
        return y;
    }

    public static void Ancilla_TerminateIfOffscreen(int j)
    {
        int xt = (enhanced_features0 & Features.kFeatures0_ExtendScreen64) != 0 ? 0x40 : 0;
        ViewReach.Widen(xt, out int xl, out int xr);  // port: keep it while in the visible view
        ushort x = (ushort)(Ancilla_GetX(j) - BG2HOFS_copy2 + xl);
        ushort y = (ushort)(Ancilla_GetY(j) - BG2VOFS_copy2 + ViewReach.Top);
        if (x >= 244 + xl + xr || y >= 240 + ViewReach.Top + ViewReach.Bottom)
            Ram.ancilla_type[j] = 0;
    }

    // =========================================================================
    // AncillaAdd_ creation functions (public API)
    // =========================================================================

    public static void AncillaAdd_VictorySpin()
    {
        if (((link_sword_type + 1) & 0xfe) != 0)
        {
            int k = Ancilla_AddAncilla(0x3b, 0);
            if (k >= 0)
            {
                ancilla_item_to_link[k] = 0;
                ancilla_arr3[k] = 1;
                ancilla_aux_timer[k] = 34;
            }
        }
    }


    public static void AncillaAdd_MSCutscene(byte a, byte y)
    {
        int k = Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            ancilla_item_to_link[k] = 0;
            ancilla_aux_timer[k] = 2;
            ancilla_timer[k] = 64;
            Ancilla_SetXY(k, link_x_coord + 8, link_y_coord - 8);
        }
    }

    // C: ancilla.c:6742


    // AncillaAdd_ItemReceipt is implemented in Misc.cs

    private static readonly sbyte[] kFireRod_Xvel_C = { 0, 0, -64, 64 };   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly sbyte[] kFireRod_Yvel_C = { -64, 64, 0, 0 };   // (a version's own: tools/RomData/code_operands.txt)
    public static void AncillaAdd_FireRodShot(byte type, byte y)
    {
        sbyte[] kFireRod_X = { 0, 0, -8, 16 };
        sbyte[] kFireRod_Y = { -8, 16, 3, 3 };
        sbyte[] kFireRod_Xvel = VersionTables.SBytes("kFireRod_Xvel", kFireRod_Xvel_C);
        sbyte[] kFireRod_Yvel = VersionTables.SBytes("kFireRod_Yvel", kFireRod_Yvel_C);

        y = 1;
        int j = Ancilla_AllocInit(type, 1);
        if (j < 0)
        {
            if (type != 1) Player.Refund_Magic(0);
            return;
        }

        if (type != 1)
            Ancilla_Sfx2_Near(0x0e);

        Ram.ancilla_type[j] = type;
        ancilla_numspr[j] = kAncilla_Pflags[type];
        ancilla_timer[j] = 3;
        ancilla_step[j] = 0;
        ancilla_item_to_link[j] = 0;
        ancilla_objprio[j] = 0;
        ancilla_U[j] = 0;
        int i = link_direction_facing >> 1;
        ancilla_dir[j] = (byte)i;

        if (Ancilla_CheckInitialTile_A(j) < 0)
        {
            Ancilla_SetXY(j, link_x_coord + kFireRod_X[i], link_y_coord + kFireRod_Y[i]);
            if (type != 1)
            {
                ancilla_x_vel[j] = (byte)kFireRod_Xvel[i];
                ancilla_y_vel[j] = (byte)kFireRod_Yvel[i];
            }
            else
            {
                int idx = i + (link_sword_type - 2) * 4;
                ancilla_x_vel[j] = (byte)kFireRod_Xvel2[idx];
                ancilla_y_vel[j] = (byte)kFireRod_Yvel2[idx];
            }
            ancilla_floor[j] = link_is_on_lower_level;
            ancilla_floor2[j] = link_is_on_lower_level_mirror;
        }
        else
        {
            if (type == 1)
            {
                Ram.ancilla_type[j] = 4;
                ancilla_timer[j] = 7;
                ancilla_numspr[j] = 16;
            }
            else
            {
                ancilla_step[j] = 1;
                ancilla_timer[j] = 31;
                ancilla_numspr[j] = 8;
                j = link_direction_facing >> 1;
                Ancilla_Sfx2_Pan(j, 0x2a);
            }
        }
    }

    public static int Ancilla_CheckInitialTile_A(int k)
    {
        sbyte[] kAncilla_Yoffs_Hb = { 8, 0, -8, 8, 16, 24, 8, 8, 8, 8, 8, 8 };
        sbyte[] kAncilla_Xoffs_Hb = { 0, 0, 0, 0, 0, 0, 0, -8, -16, 0, 8, 16 };
        int j = ancilla_dir[k] * 3;
        int i;
        for (i = 2; i >= 0; i--, j++)
        {
            ushort x = (ushort)(link_x_coord + kAncilla_Xoffs_Hb[j]);
            ushort y = (ushort)(link_y_coord + kAncilla_Yoffs_Hb[j]);
            Ancilla_SetXY(k, x, y);
            if (Ancilla_CheckTileCollision(k) != 0)
                break;
        }
        return i;
    }

    // =========================================================================
    // Individual Ancilla Handlers (dispatch targets)
    // =========================================================================










    public static void Ancilla0B_IceRodShot(int k)
    {
        if (submodule_index == 0)
        {
            byte at2 = (byte)(ancilla_aux_timer[k] - 1);
            ancilla_aux_timer[k] = at2;
            if (Sign8(at2))
            {
                byte itl = (byte)(ancilla_item_to_link[k] + 1);
                ancilla_item_to_link[k] = itl;
                if ((itl & ~1) != 0)
                {
                    ancilla_step[k] = 1;
                    ancilla_item_to_link[k] = (byte)((itl & 7) | 4);
                }
                ancilla_aux_timer[k] = 3;
            }
            if (ancilla_step[k] != 0)
            {
                AncillaOamInfo info = default;
                if (Ancilla_ReturnIfOutsideBounds(k, ref info))
                    return;
                Ancilla_MoveY(k);
                Ancilla_MoveX(k);
                if (Ancilla_CheckSpriteCollision(k) >= 0 || Ancilla_CheckTileCollision(k) != 0)
                {
                    Ram.ancilla_type[k] = 0x11;
                    ancilla_numspr[k] = kAncilla_Pflags[0x11];
                    ancilla_item_to_link[k] = 0;
                    ancilla_aux_timer[k] = 4;
                }
            }
        }
        AncillaAdd_IceRodSparkle(k);
    }

    public static void AncillaAdd_IceRodSparkle(int k)
    {
        sbyte[] kIceShotSparkle_Xvel = { 0, 0, -4, 4 };
        sbyte[] kIceShotSparkle_Yvel = { -4, 4, 0, 0 };

        if (submodule_index != 0) return;
        byte a4 = (byte)(ancilla_arr4[k] - 1);
        ancilla_arr4[k] = a4;
        if (!Sign8(a4)) return;

        ancilla_arr4[k] = 5;
        int j = Ancilla_AllocHigh();
        if (j >= 0)
        {
            Ram.ancilla_type[j] = 0x13;
            ancilla_timer[j] = 15;
            int i = ancilla_dir[k];
            ancilla_x_vel[j] = (byte)kIceShotSparkle_Xvel[i];
            ancilla_y_vel[j] = (byte)kIceShotSparkle_Yvel[i];
            ancilla_x_lo[j] = ancilla_x_lo[k];
            ancilla_y_lo[j] = ancilla_y_lo[k];
            ancilla_floor[j] = ancilla_floor[k];
            ancilla_numspr[j] = 0;
        }
    }

















    private static readonly byte[] kBedSpread_Char = { 0xa, 0xa, 0xa, 0xa, 0xc, 0xc, 0xa, 0xa };
    private static readonly byte[] kBedSpread_Flags = { 0, 0x60, 0xa0, 0xe0, 0, 0x60, 0xa0, 0xe0 };
    public static void Ancilla20_Blanket(int k)  // 88c013
    {
        Ancilla_PrepOamCoord(k, out Point16U pt);

        if (link_pose_during_opening == 0)
        {
            Sprite.Oam_AllocateFromRegionB(0x10);
        }
        else
        {
            Oam_AllocateFromRegionA(0x10);
        }

        int oam = Oam.GetOamCurPtr();
        int j = link_pose_during_opening != 0 ? 4 : 0;
        ushort x = pt.x, y = pt.y;
        for (int i = 3; i >= 0; i--, j++, oam += 4)
        {
            Ancilla_SetOam(oam, x, y, kBedSpread_Char[j], (byte)(kBedSpread_Flags[j] | 0xd | (byte)(oam_priority_value >> 8)), 2);
            x += 16;
            if (i == 2)
            {
                x -= 32;
                y += 8;
            }
        }
    }

    private static readonly byte[] kBedSpread_Dma = { 0x44, 0x43, 0x42 };
    public static void Ancilla21_Snore(int k)  // 88c094
    {
        byte at = (byte)(ancilla_aux_timer[k] - 1);
        ancilla_aux_timer[k] = at;
        if (Sign8(at))
        {
            if (ancilla_item_to_link[k] != 2)
                ancilla_item_to_link[k] = (byte)(ancilla_item_to_link[k] + 1);
            ancilla_aux_timer[k] = 7;
        }
        ancilla_x_vel[k] = (byte)(ancilla_x_vel[k] + ancilla_step[k]);
        if (Abs8(ancilla_x_vel[k]) >= 8)
            ancilla_step[k] = (byte)(-ancilla_step[k]);
        Ancilla_MoveY(k);
        Ancilla_MoveX(k);
        if (Ancilla_GetY(k) <= (ushort)(link_y_coord - 24))
            Ram.ancilla_type[k] = 0;
        link_dma_var5 = kBedSpread_Dma[ancilla_item_to_link[k]];
        Ancilla_PrepOamCoord(k, out Point16U pt);
        Ancilla_SetOam(Oam.GetOamCurPtr(), pt.x, pt.y, 9, 0x24, 0);
    }

    public static void Ancilla22_ItemReceipt(int k)
    {
        byte a;

        if (flag_is_link_immobilized == 2)
            goto endif_1;
        if (submodule_index != 0 && submodule_index != 43 && submodule_index != 9)
        {
            if (submodule_index == 2)
            {
                ancilla_timer[k] = 16;
                if (HeldItem.ModPicture) HeldItem.TextShown = true;   // port: a mod's words over its picture
            }
            goto endif_1;
        }
        if (HeldItem.ModPicture && HeldItem.TextShown && ancilla_item_to_link[k] == 0x42 && ancilla_aux_timer[k] > 1)
            ancilla_aux_timer[k] = 1;   // port: the words read and closed, the picture is put down at once
        flag_unk1++;

        if (ancilla_step[k] != 0 && ancilla_step[k] != 3)
        {
            byte at2 = (byte)(ancilla_aux_timer[k] - 1);
            ancilla_aux_timer[k] = at2;
            if (Sign8(at2))
                goto endif_11;
            if (at2 == 0)
                goto endif_6;
            if (at2 == 40 && ancilla_step[k] != 2)
            {
                if (Ancilla_AddRupees(k) || ancilla_item_to_link[k] != 0x17)
                    Ancilla_Sfx3_Near(0xf);
            }
            goto label_b;
        }

        if (ancilla_item_to_link[k] == 1 && ancilla_step[k] != 2)
        {
            if (ancilla_timer[k] == 0)
                goto label_a;
            if (ancilla_timer[k] != 17)
                goto endif_1;
            word_7E02CD = 0xDF3;
            follower_indicator = 0xe;
            goto endif_6;
        }

        a = (byte)(ancilla_aux_timer[k] - 1);
        ancilla_aux_timer[k] = a;
        if (a == 0) goto label_a;
        if (a == 1)
        {
            if (ancilla_item_to_link[k] != 0x37 && ancilla_item_to_link[k] != 0x38 && ancilla_item_to_link[k] != 0x39 || zelda_read_apui00() == 0 || GameHost.Sound.FanfaresAreShort)   // port: the host's word
                goto endif_6;
            ancilla_aux_timer[k] = (byte)(a + 1);
        }
        goto endif_1;

    label_a:
        if ((GameFaults.Corrected(GameFaults.CeremonyFollowsSword) ? (byte)overworld_screen_index == 0x80 && link_x_coord < 0x100 : ancilla_item_to_link[k] == 1) && ancilla_step[k] == 0)
        {
            sound_effect_ambient = 5;
            music_control = 2;
        }
        link_player_handler_state = link_is_in_deep_water != 0 ? kPlayerState_Swimming : (byte)0;
        link_receiveitem_index = 0;
        link_pose_for_item = 0;
        link_disable_sprite_damage = 0;
        Ancilla_AddRupees(k);
    endif_11:
        item_receipt_method = 0;
        a = ancilla_item_to_link[k];
        if (a == 23 && link_heart_pieces == 0)
        {
            Player.Link_ReceiveItem(0x26, 0);
            Ram.ancilla_type[k] = 0;
            flag_unk1 = 0;
            return;
        }

        if (ExtStats.On && (a == 0x26 || a == 0x3f || a == 0x3e))   // port: Link's counters past the game's limits (mods)
        {
            if (a == 0x3e)
                flag_is_link_immobilized = 0;
            if (ExtStats.AddHeartContainer(a != 0x3e))
                Ancilla_Sfx3_Near(0xd);
        }
        else if (a == 0x26 || a == 0x3f)
        {
            if (link_health_capacity != 0xa0)
            {
                link_health_capacity = (byte)(link_health_capacity + 8);
                link_hearts_filler = (byte)(link_hearts_filler + link_health_capacity - link_health_current);
                Ancilla_Sfx3_Near(0xd);
            }
        }
        else if (a == 0x3e)
        {
            flag_is_link_immobilized = 0;
            if (link_health_capacity != 0xa0)
            {
                link_health_capacity = (byte)(link_health_capacity + 8);
                link_hearts_filler = (byte)(link_hearts_filler + 8);
                Ancilla_Sfx3_Near(0xd);
            }
        }
        if (HeldItem.BossHeartReplaced && a != 0x3e)   // port: a boss's heart container that gave another item
        {
            HeldItem.BossHeartReplaced = false;
            flag_is_link_immobilized = 0;
        }
        if (a == 0x42) { if (!HeldItem.ModPicture) link_hearts_filler = (byte)(link_hearts_filler + 8); }   // port: not for a mod's picture
        else if (a == 0x45) { link_magic_filler = (byte)(link_magic_filler + 16); }
        else if (a == 0x22 || a == 0x23) { LoadGfx.Palette_Load_LinkArmorAndGloves(); }
        HeldItem.ModPicture = HeldItem.TextShown = false;   // port
        HeldItem.ItemPicture = null;   // port

        Ram.ancilla_type[k] = 0;
        flag_unk1 = 0;
        a = ancilla_item_to_link[k];
        if (ancilla_step[k] == 3 && a != 0x10 && a != 0x26 && a != 0xf && a != 0x20)
            Dungeon.PrepareDungeonExitFromBossFight();

        if (ancilla_step[k] != 2)
            flag_is_link_immobilized = 0;
        return;

    endif_6:
        if (player_is_indoors != 0)
        {
            int room = dungeon_room_index;
            if (room == 0xff || room == 0x10f || room == 0x110 || room == 0x112 || room == 0x11f)
                goto label_b;
        }
        {
            int msg = -1;
            if (ancilla_item_to_link[k] == 0x38 || ancilla_item_to_link[k] == 0x39)
            {
                if ((link_which_pendants & 7) == 7)
                    msg = kReceiveItemMsgs2[ancilla_item_to_link[k] - 0x38];
                else
                    msg = kReceiveItemMsgs[ancilla_item_to_link[k]];
            }
            else if (ancilla_step[k] != 2)
            {
                if (ancilla_item_to_link[k] == 0x17)
                    msg = kReceiveItemMsgs3[link_heart_pieces];
                else
                    msg = kReceiveItemMsgs[ancilla_item_to_link[k]];
            }
            if (msg != -1)
            {
                dialogue_message_index = (ushort)msg;
                if (msg == 0x70 && !GameFaults.Corrected(GameFaults.MasterSwordTelepathy))
                    sound_effect_ambient = 9;
                Misc.Main_ShowTextMessage();
            }
        }
        goto endif_1;

    label_b:
        if (ancilla_aux_timer[k] >= 24)
        {
            a = (byte)(ancilla_y_vel[k] - 1);
            if (a >= 248) ancilla_y_vel[k] = a;
            Ancilla_MoveY(k);
        }
    endif_1:

        if (ancilla_item_to_link[k] == 0x20)
        {
            ancilla_z[k] = 0;
            AncillaAdd_OccasionalSparkle(k);
            if (zelda_read_apui00() == 0 || GameHost.Sound.FanfaresAreShort)   // port: the host's word
            {
                music_control = 0x1a;
                ItemReceipt_TransmuteToRisingCrystal(k);
                return;
            }
        }
        else if (ancilla_item_to_link[k] == 0x1)
        {
            ancilla_arr4[k] = kReceiveItem_Tab0[0];
            if (ancilla_step[k] != 2)
            {
                if (ancilla_timer[k] < 16)
                {
                    a = 0;
                }
                else
                {
                    byte a3 = (byte)(ancilla_arr3[k] - 1);
                    ancilla_arr3[k] = a3;
                    if (!Sign8(a3)) goto skipit;
                    ancilla_arr3[k] = 2;
                    a = (byte)(ancilla_arr1[k] + 1);
                    if (a == 3) a = 0;
                }
                ancilla_arr1[k] = a;
                ancilla_arr4[k] = kReceiveItem_Tab0[a];
            skipit:;
            }
        }

        if ((ancilla_item_to_link[k] == 0x34 || ancilla_item_to_link[k] == 0x35 || ancilla_item_to_link[k] == 0x36))
        {
            byte a3 = (byte)(ancilla_arr3[k] - 1);
            ancilla_arr3[k] = a3;
            if (Sign8(a3))
            {
                a = (byte)(ancilla_arr1[k] + 1);
                if (a == 3) a = 0;
                ancilla_arr1[k] = a;
                ancilla_arr3[k] = kReceiveItem_Tab4[a];
                LoadGfx.WriteTo4BPPBuffer_at_7F4000(kReceiveItem_Tab5[a]);
            }
        }
        Ancilla_PrepAdjustedOamCoord(k, out Point16U pt);
        if (HeldItem.ModPicture && ancilla_item_to_link[k] == 0x42)
        {
            GameHost.ItemFlow.DrawHeldPicture(pt.x, pt.y);   // port: a mod's picture held up
            return;
        }
        if (HeldItem.ItemPicture != null)
        {
            HeldItem.ItemPicture.Draw(pt.x, pt.y, Misc.kReceiveItem_Tab1[ancilla_item_to_link[k]] == 2 ? 16 : 8);   // port: a game item drawn as a mod's picture
            return;
        }
        Ancilla_ReceiveItem_Draw(k, pt.x, pt.y);
    }


    private static readonly byte[] kAncilla_Gravestone_Char = { 0xc8, 0xc8, 0xd8, 0xd8 };
    private static readonly byte[] kAncilla_Gravestone_Flags = { 0, 0x40, 0, 0x40 };
    public static void Ancilla24_Gravestone(int k)  // 88ee01
    {
        Ancilla_PrepAdjustedOamCoord(k, out Point16U pt);
        Sprite.Oam_AllocateFromRegionB(16);
        int oam = Oam.GetOamCurPtr();
        ushort x = pt.x, y = pt.y;
        for (int i = 0; i < 4; i++, oam += 4)
        {
            Ancilla_SetOam(oam, x, y, kAncilla_Gravestone_Char[i], (byte)(kAncilla_Gravestone_Flags[i] | 0x3d), 2);
            x += 16;
            if (i == 1)
            {
                x -= 32;
                y += 8;
            }
        }
    }


    public static void Ancilla27_Duck(int k)  // 88dde8
    {
        int j;

        if (submodule_index != 0)
            goto endif_1;

        if (ancilla_timer[k] != 0)
        {
            int xt = (enhanced_features0 & Features.kFeatures0_ExtendScreen64) != 0 ? 0x40 : 0;
            ViewReach.Widen(xt, out int xl, out _);  // port: enter from outside the visible view
            Ancilla_SetXY(k, BG2HOFS_copy2 - 16 - xl, link_y_coord - 8);
            return;
        }

        byte gv = (byte)(ancilla_G[k] - 1);
        ancilla_G[k] = gv;
        if (Sign8(gv))
        {
            ancilla_G[k] = 0x28;
            Ancilla_Sfx3_Pan(k, 0x1e);
        }

        if (ancilla_L[k] != 0 || ancilla_step[k] != 0 && (flag_unk1++ >= 0 || true))
        {
            ancilla_z_vel[k] = (byte)(ancilla_z_vel[k] - 1);
            Ancilla_MoveZ(k);
        }
        Ancilla_MoveX(k);


        if (ancilla_L[k] != 0)
        {
            ushort x = Ancilla_GetX(k);
            if (ancilla_step[k] != 0)
                flag_unk1++;
            if (!Sign16(x) && x >= link_x_coord)
            {
                if (ancilla_step[k] != 0)
                {
                    ancilla_step[k] = 0;
                    link_visibility_status = 0;
                    tagalong_var5 = 0;
                    link_pose_for_item = 0;
                    ancilla_y_vel[k] = 0;
                    flag_is_link_immobilized = 0;
                    link_disable_sprite_damage = 0;
                    g_ram[0x3FD] = 0;  // byte_7E03FD
                    countdown_for_blink = 144;
                    if (GameCode.Has(CodeDifference.BirdResetsDroppedFollower) || !((follower_indicator == 12 || follower_indicator == 13) && follower_dropped != 0))
                    {
                        Tagalong.Follower_Initialize();
                    }
                }
            }
            else if ((ushort)(link_x_coord - x) < 48)
            {
                j = 3;
                goto endif_5;
            }
            goto endif_1;
        }

        if (!Ancilla_CheckLinkCollision(k, 1, out CheckPlayerCollOut coll) || main_module_index == 15)
            goto endif_1;

        if (player_is_indoors == 0)
        {
            if (link_player_handler_state == 8 || link_player_handler_state == 9 || link_player_handler_state == 10 ||
                player_near_pit_state == 2 ||
                (link_pose_for_item | related_to_hookshot | link_force_hold_sword_up | link_disable_sprite_damage) != 0 ||
                (link_state_bits & 0x80) != 0)
                goto endif_1;
            for (int i = 4; i >= 0; i--)
            {
                byte a = Ram.ancilla_type[i];
                if (a == 0x2a || a == 0x1f || a == 0x30 || a == 0x31 || a == 0x41)
                    Ram.ancilla_type[i] = 0;
            }
            if (follower_indicator == 9)
            {
                follower_indicator = 0;
                tagalong_var5 = 0;
            }
        }
        link_state_bits = 0;
        link_picking_throw_state = 0;

        bg1_x_offset = 0;
        bg1_y_offset = 0;
        Player.Link_ResetProperties_A();
        link_is_in_deep_water = 0;
        link_need_for_pullforrupees_sprite = 0;
        link_visibility_status = 12;
        link_player_handler_state = 0;
        link_pose_for_item = 1;
        flag_is_link_immobilized = 1;
        link_disable_sprite_damage = 1;
        tagalong_var5 = 1;
        ancilla_step[k] = 2;
        flag_unk1++;
        link_give_damage = 0;
        if (player_is_indoors != 0)
            g_ram[0x3FD] = player_is_indoors;  // byte_7E03FD
    endif_1:
        {
            byte a3 = (byte)(ancilla_arr3[k] - 1);
            ancilla_arr3[k] = a3;
            if (Sign8(a3))
            {
                ancilla_arr3[k] = VersionTables.Byte("kDuck_FlapDelay", 3);
                byte kk = (byte)(ancilla_K[k] + 1);
                ancilla_K[k] = kk;
                if (kk == 3)
                    ancilla_K[k] = 0;
            }
        }
        j = ancilla_K[k];
    endif_5:
        flag_travel_bird = (ushort)(flag_travel_bird & 0xff00 | kTravelBird_DmaStuffs[j]);

        Ancilla_PrepOamCoord(k, out Point16U info);

        int oam = Oam.GetOamCurPtr();
        int z = ancilla_z[k] != 0 ? ancilla_z[k] | ~0xff : 0;
        int ii = 0, n = ancilla_step[k] + 1;
        do
        {
            Ancilla_SetOam(oam, (ushort)(info.x + (sbyte)kTravelBird_Draw_X[ii]), (ushort)(info.y + z + (sbyte)kTravelBird_Draw_Y[ii]),
                           kTravelBird_Draw_Char[ii], (byte)(kTravelBird_Draw_Flags[ii] | 0x30), 2);
            oam += 4;
        } while (++ii != n);

        AncillaDraw_Shadow(oam, 1, info.x, (ushort)(info.y + 28), 0x30);
        oam += 8;
        if (ancilla_step[k] != 0)
            AncillaDraw_Shadow(oam, 1, (ushort)(info.x - 7), (ushort)(info.y + 28), 0x30);

        if (!Sign16(info.x) && info.x >= 0x130)
        {
            Ram.ancilla_type[k] = 0;
            if (ancilla_L[k] == 0 && ancilla_step[k] != 0)
            {
                submodule_index = 10;
                saved_module_for_menu = main_module_index;
                main_module_index = 14;
            }
        }
    }

    public static void Ancilla28_WishPondItem(int k)  // 88c6f2
    {
        Ancilla_AllocateOamFromRegion_A_or_D_or_F(k, 0x10);

        if (submodule_index == 0 && ancilla_timer[k] == 0)
        {
            link_picking_throw_state = 2;
            link_state_bits = 0;
            ancilla_z_vel[k] = (byte)(ancilla_z_vel[k] - 2);
            Ancilla_MoveZ(k);
            Ancilla_MoveY(k);
            Ancilla_MoveX(k);
            if (Sign8(ancilla_z[k]) && ancilla_z[k] < 228)
            {
                ancilla_z[k] = 228;
                Ancilla_SetXY(k,
                    Ancilla_GetX(k) + (Assets.GetAssetU8(Assets.kGeneratedWishPondItem_idx, ancilla_item_to_link[k]) != 0 ? 8 : 4), // wtf
                    Ancilla_GetY(k) + 18);
                Ancilla_TransmuteToSplash(k);
                return;
            }
        }
        WishPondItem_Draw(k);
    }

    public static void WishPondItem_Draw(int k)  // 88c760
    {
        Ancilla_PrepAdjustedOamCoord(k, out Point16U pt);

        if (ancilla_item_to_link[k] == 1)
            ancilla_arr4[k] = 5;

        int oam = Ancilla_ReceiveItem_Draw(k, pt.x, pt.y - (sbyte)ancilla_z[k]);

        if (link_picking_throw_state != 2 || !Sign8(ancilla_z_vel[k]) && ancilla_z_vel[k] >= 2)
            return;

        byte xx = Assets.GetAssetU8(Assets.kGeneratedWishPondItem_idx, ancilla_item_to_link[k]);
        AncillaDraw_Shadow(oam,
          (xx == 2) ? 1 : 2,
          (ushort)(pt.x - (xx == 2 ? 0 : 4)),
          (ushort)(pt.y + 40), (byte)(oam_priority_value >> 8));
    }
    public static void Ancilla29_MilestoneItemReceipt(int k)  // 88ca8c
    {
        if (ancilla_item_to_link[k] != 0x10 && ancilla_item_to_link[k] != 0x0f)
        {
            if ((dung_savegame_state_bits & 0x4000) != 0)
            {
                Ram.ancilla_type[k] = 0;
                return;
            }

            if ((dung_savegame_state_bits & 0x8000) == 0)
                return;

            if (byte_7E04C2 != 0)
            {
                if (byte_7E04C2 == 1)
                {
                    if (ancilla_item_to_link[k] == 0x20)
                    {
                        sound_effect_ambient = 0x0f;
                        DecodeAnimatedSpriteTile_variable(0x28);
                    }
                    else
                    {
                        DecodeAnimatedSpriteTile_variable(0x23);
                    }
                }
                byte_7E04C2--;
                return;
            }
            if (ancilla_arr3[k] == 0 && ancilla_item_to_link[k] == 0x20)
            {
                ancilla_arr3[k] = 1;
                palette_sp6r_indoors = 4;
                overworld_palette_aux_or_main = 0x200;
                LoadGfx.Palette_Load_SpriteEnvironment_Dungeon();
                flag_update_cgram_in_nmi++;
            }
        }
        else
        {
            if (ancilla_G[k] != 0)
            {
                ancilla_G[k] = (byte)(ancilla_G[k] - 1);
                return;
            }
        }

        if (ancilla_item_to_link[k] == 0x20)
            AncillaAdd_OccasionalSparkle(k);

        if (submodule_index == 0)
        {
            CheckPlayerCollOut coll_out;
            if (ancilla_z[k] < 24 && Ancilla_CheckLinkCollision(k, 2, out coll_out) && related_to_hookshot == 0 && link_auxiliary_state == 0)
            {
                Ram.ancilla_type[k] = 0;
                if (link_player_handler_state == kPlayerState_ReceivingEther || link_player_handler_state == kPlayerState_ReceivingBombos)
                {
                    flag_custom_spell_anim_active = 0;
                    link_force_hold_sword_up = 0;
                    link_player_handler_state = 0;
                }
                item_receipt_method = 3;
                Player.Link_ReceiveItem(ancilla_item_to_link[k], 0);
                return;
            }

            if (ancilla_step[k] != 2)
            {
                if (ancilla_step[k] != 0)
                {
                    ancilla_z_vel[k] = (byte)(ancilla_z_vel[k] - 1);
                }
                Ancilla_MoveZ(k);
                if (ancilla_z[k] >= 0xf8)
                {
                    ancilla_step[k] = (byte)(ancilla_step[k] + 1);
                    ancilla_z_vel[k] = 0x18;
                    ancilla_z[k] = 0;
                }
            }
        }

        Ancilla_PrepAdjustedOamCoord(k, out Point16U pt);
        int oam = Ancilla_ReceiveItem_Draw(k, pt.x, pt.y - ancilla_z[k]);

        byte at = (byte)(ancilla_aux_timer[k] - 1);
        ancilla_aux_timer[k] = at;
        if (Sign8(at))
        {
            ancilla_aux_timer[k] = 9;
            byte l = (byte)(ancilla_L[k] + 1);
            ancilla_L[k] = l;
            if (l == 3)
                ancilla_L[k] = 0;
        }

        int t;
        if (ancilla_z[k] == 0)
        {
            t = (dungeon_room_index == 6) ? ancilla_L[k] + 4 : 0;
        }
        else
        {
            t = ancilla_z[k] < 0x20 ? 1 : 2;
        }
        AncillaDraw_Shadow(oam, t, pt.x, (ushort)(pt.y + 12), 0x20);
    }



























    // =========================================================================
    // Lift Logic (used by Bomb and other throwable items)
    // =========================================================================


    public static void Ancilla_LatchAltitudeAboveLink(int k)
    {
        ancilla_z[k] = 17;
        Ancilla_SetY(k, (ushort)(Ancilla_GetY(k) + 17));
        ancilla_objprio[k] = 0;
    }

    public static void Ancilla_LatchLinkCoordinates(int k, int j)
    {
        sbyte[] kAncilla_Func3_X = { 8, 8, -4, 20, 8, 8, 8, 8, 8, 8, 8, 8 };
        sbyte[] kAncilla_Func3_Y = { 16, 8, 4, 4, 8, 2, -1, -1, 2, 2, -1, -1 };
        j = j * 4 + (link_direction_facing >> 1);
        // The C calls this with j = 3 (a bomb lifted: Ancilla07_Bomb) and reads past both 12-entry tables: X runs on
        // into the Y table next to it, Y into whatever follows (0 here). The carried position replaces it next frame.
        int dx = j < 12 ? kAncilla_Func3_X[j] : kAncilla_Func3_Y[j - 12];
        int dy = j < 12 ? kAncilla_Func3_Y[j] : 0;
        Ancilla_SetXY(k, link_x_coord + dx, link_y_coord + dy);
    }

    public static void Ancilla_LatchCarriedPosition(int k)
    {
        sbyte[] kAncilla_Func2_Y = { -2, -1, 0, -2, -1, 0 };
        link_speed_setting = 12;
        ancilla_floor[k] = link_is_on_lower_level;
        ancilla_floor2[k] = link_is_on_lower_level_mirror;
        ushort z = link_z_coord;
        if (z == 0xffff) z = 0;
        Ancilla_SetXY(k,
            link_x_coord + 8,
            link_y_coord - z + 18 + kAncilla_Func2_Y[link_animation_steps]);
    }

    public static ushort Ancilla_LatchYCoordToZ(int k)
    {
        ushort y = Ancilla_GetY(k);
        sbyte z = (sbyte)ancilla_z[k];
        if (ancilla_dir[k] == 1 && z != -1)
            Ancilla_SetY(k, (ushort)(y - z));
        return y;
    }

    // =========================================================================
    // Conveyor
    // =========================================================================

    public static void Ancilla_ApplyConveyor(int k)
    {
        sbyte[] kAncilla_Belt_Xvel = { 0, 0, -8, 8 };
        sbyte[] kAncilla_Belt_Yvel = { -8, 8, 0, 0 };
        int j = ancilla_tile_attr[k] - 0x68;
        ancilla_y_vel[k] = (byte)kAncilla_Belt_Yvel[j];
        ancilla_x_vel[k] = (byte)kAncilla_Belt_Xvel[j];
        Ancilla_MoveY(k);
        Ancilla_MoveX(k);
    }

    // =========================================================================
    // Misc Add functions
    // =========================================================================

    public static void AddDashingDustEx(byte a, byte y, byte flag)
    {
        sbyte[] kAddDashingDust_X = { 4, 4, 6, 0 };
        sbyte[] kAddDashingDust_Y = { 20, 4, 16, 16 };
        int k = Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            ancilla_step[k] = flag;
            ancilla_item_to_link[k] = 0;
            ancilla_timer[k] = 3;
            int j = link_direction_facing >> 1;
            ancilla_dir[k] = (byte)j;
            if (flag == 0)
            {
                Ancilla_SetXY(k, link_x_coord, link_y_coord + 20);
            }
            else
            {
                Ancilla_SetXY(k, link_x_coord + kAddDashingDust_X[j], link_y_coord + kAddDashingDust_Y[j]);
            }
        }
    }



    public static void AncillaAdd_DashDust(byte a, byte y)
    {
        AddDashingDustEx(a, y, 1);
    }

    public static void AncillaAdd_DashDust_charging(byte a, byte y)
    {
        AddDashingDustEx(a, y, 0);
    }








    public static bool Ancilla_AddRupees(int k)
    {
        byte[] kGiveRupeeGift_Tab = { 1, 5, 20, 100, 50 };
        byte a = ancilla_item_to_link[k];
        if (a == 0x34 || a == 0x35 || a == 0x36)
            link_rupees_goal = (ushort)(link_rupees_goal + kGiveRupeeGift_Tab[a - 0x34]);
        else if (a == 0x40 || a == 0x41)
            link_rupees_goal = (ushort)(link_rupees_goal + kGiveRupeeGift_Tab[a - 0x40 + 3]);
        else if (a == 0x46)
            link_rupees_goal = (ushort)(link_rupees_goal + 300);
        else if (a == 0x47)
            link_rupees_goal = (ushort)(link_rupees_goal + 20);
        else
            return false;
        return true;
    }

    public static bool AncillaAdd_CheckForPresence(byte a)
    {
        for (int k = 5; k >= 0; k--)
        {
            if (Ram.ancilla_type[k] == a)
                return true;
        }
        return false;
    }

    public static void CallForDuckIndoors()
    {
        Ancilla_Sfx2_Near(0x13);
        AncillaAdd_Duck_take_off(0x27, 4);
    }

    public static void AncillaAdd_Duck_take_off(byte a, byte y)
    {
        if (AncillaAdd_CheckForPresence(a))
            return;
        int k = Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            ancilla_timer[k] = 0x78;
            ancilla_L[k] = 0;
            ancilla_z_vel[k] = 0;
            ancilla_z[k] = 0;
            ancilla_step[k] = 0;
            AddBirdCommon(k);
        }
    }



    public static void AncillaAdd_QuakeSpell(byte a, byte y)
    {
        int k = Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            ancilla_step[k] = 0;
            ancilla_item_to_link[k] = 0;
            load_chr_halfslot_even_odd = 13;
            sound_effect_1 = 0x35;
            for (int i = 0; i < 5; i++)
                g_ram[quake_arr2_offset + i] = 0;
            quake_var5 = 0;
            for (int i = 0; i < 5; i++)
                g_ram[quake_arr1_offset + i] = 1;
            flag_custom_spell_anim_active = 1;
            ancilla_timer[k] = 2;
            quake_var1 = (ushort)(link_y_coord + 26);
            quake_var2 = (ushort)(link_x_coord + 8);
            quake_var3 = 3;
        }
    }

    private static readonly sbyte[] kIceRod_Xvel_C = { 0, 0, -48, 48 };   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly sbyte[] kIceRod_Yvel_C = { -48, 48, 0, 0 };   // (a version's own: tools/RomData/code_operands.txt)
    public static void AncillaAdd_IceRodShot(byte a, byte y)
    {
        sbyte[] kIceRod_X = { 0, 0, -20, 20 };
        sbyte[] kIceRod_Y = { -16, 24, 8, 8 };
        sbyte[] kIceRod_Xvel = VersionTables.SBytes("kIceRod_Xvel", kIceRod_Xvel_C);
        sbyte[] kIceRod_Yvel = VersionTables.SBytes("kIceRod_Yvel", kIceRod_Yvel_C);

        int k = Ancilla_AddAncilla(a, y);
        if (k < 0)
        {
            Player.Refund_Magic(0);
            return;
        }
        sound_effect_1 = (byte)(Link_CalculateSfxPan() | 15);
        ancilla_step[k] = 0;
        ancilla_arr25[k] = 0;
        ancilla_item_to_link[k] = 255;
        ancilla_L[k] = 1;
        ancilla_aux_timer[k] = 3;
        ancilla_arr3[k] = 6;
        int j = link_direction_facing >> 1;
        ancilla_dir[k] = (byte)j;
        ancilla_y_vel[k] = (byte)kIceRod_Yvel[j];
        ancilla_x_vel[k] = (byte)kIceRod_Xvel[j];

        if (Ancilla_CheckInitialTile_A(k) < 0)
        {
            ushort x = (ushort)(link_x_coord + kIceRod_X[j]);
            ushort iy = (ushort)(link_y_coord + kIceRod_Y[j]);
            if ((((x - BG2HOFS_copy2) | (iy - BG2VOFS_copy2)) & 0xff00) != 0)
            {
                Ram.ancilla_type[k] = 0;
                return;
            }
            Ancilla_SetXY(k, x, iy);
        }
        else
        {
            Ram.ancilla_type[k] = 0x11;
            ancilla_numspr[k] = kAncilla_Pflags[0x11];
            ancilla_item_to_link[k] = 0;
            ancilla_aux_timer[k] = 4;
        }
    }

    public static void AncillaAdd_LampFlame(byte a, byte y)
    {
        sbyte[] kLampFlame_X = { 0, 0, -20, 18 };
        sbyte[] kLampFlame_Y = { -16, 24, 4, 4 };
        int k = Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            ancilla_item_to_link[k] = 0;
            ancilla_aux_timer[k] = 0;
            ancilla_timer[k] = 23;
            int j = link_direction_facing >> 1;
            ancilla_dir[k] = (byte)j;
            Ancilla_SetXY(k, link_x_coord + kLampFlame_X[j], link_y_coord + kLampFlame_Y[j]);
            sound_effect_1 = (byte)(Ancilla_CalculateSfxPan(k) | 42);
        }
    }

    public static void AncillaAdd_MagicPowder(byte a, byte y)
    {
        sbyte[] kMagicPower_X = { -2, -2, -12, 12 };
        sbyte[] kMagicPower_Y = { 0, 20, 16, 16 };
        sbyte[] kMagicPower_X1 = { 10, 10, -8, 28 };
        sbyte[] kMagicPower_Y1 = { 1, 40, 22, 22 };

        int k = Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            ancilla_item_to_link[k] = 0;
            ancilla_z[k] = 0;
            ancilla_aux_timer[k] = 1;
            link_dma_var5 = 80;
            int j = link_direction_facing >> 1;
            ancilla_dir[k] = (byte)j;
            ancilla_arr25[k] = kMagicPowder_Tab0[j * 10];
            Ancilla_SetXY(k, link_x_coord + kMagicPower_X[j], link_y_coord + kMagicPower_Y[j]);
            Ancilla_CheckTileCollision(k);
            g_ram[0x333] = ancilla_tile_attr[k];
            if (current_item_active == 9)
            {
                Ram.ancilla_type[k] = 0;
                return;
            }
            sound_effect_1 = (byte)(Link_CalculateSfxPan() | 0xd);
            Ancilla_SetXY(k, link_x_coord + kMagicPower_X1[j], link_y_coord + kMagicPower_Y1[j]);
        }
    }

    public static void AncillaAdd_WallTapSpark(byte a, byte y)
    {
        sbyte[] kWallTapSpark_X = { 11, 10, -12, 29 };
        sbyte[] kWallTapSpark_Y = { -4, 32, 17, 17 };
        int k = Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            ancilla_item_to_link[k] = 5;
            ancilla_aux_timer[k] = 1;
            int i = link_direction_facing >> 1;
            Ancilla_SetXY(k, link_x_coord + kWallTapSpark_X[i], link_y_coord + kWallTapSpark_Y[i]);
        }
    }

    public static void AncillaAdd_SwordSwingSparkle(byte a, byte y)
    {
        int k = Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            ancilla_item_to_link[k] = 0;
            ancilla_aux_timer[k] = 1;
            ancilla_dir[k] = (byte)(link_direction_facing >> 1);
            Ancilla_SetXY(k, link_x_coord, link_y_coord);
        }
    }

    public static void AncillaAdd_DashTremor(byte a, byte y)
    {
        byte[] kAddDashTremor_Dir = { 2, 2, 0, 0 };
        byte[] kAddDashTremor_Tab = { 0x80, 0x78 };
        if (AncillaAdd_CheckForPresence(a))
            return;
        int k = Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            ancilla_item_to_link[k] = 16;
            ancilla_L[k] = 0;
            int j = link_direction_facing >> 1;
            j = kAddDashTremor_Dir[j];
            ancilla_dir[k] = (byte)j;
            byte ly = (byte)(link_y_coord - BG2VOFS_copy2);
            byte lx = (byte)(link_x_coord - BG2HOFS_copy2);
            Ancilla_SetY(k, (ushort)((j != 0 ? ly : lx) < kAddDashTremor_Tab[j >> 1] ? 3 : (ushort)0xFFFD));
        }
    }

    public static void AncillaAdd_Blanket(byte a)
    {
        int k = 0;
        Ram.ancilla_type[k] = a;
        ancilla_numspr[k] = kAncilla_Pflags[a];
        ancilla_floor[k] = link_is_on_lower_level;
        ancilla_floor2[k] = link_is_on_lower_level_mirror;
        ancilla_objprio[k] = 0;
        Ancilla_SetXY(k, 0x938, 0x2162);
    }

    public static void AncillaAdd_Snoring(byte a, byte y)
    {
        int k = Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            ancilla_item_to_link[k] = 0;
            ancilla_y_vel[k] = unchecked((byte)-8);
            ancilla_aux_timer[k] = 7;
            ancilla_x_vel[k] = 8;
            ancilla_step[k] = 255;
            Ancilla_SetXY(k, link_x_coord + 16, link_y_coord + 4);
        }
    }

    public static void Ancilla_AddHitStars(byte a, byte y)
    {
        sbyte[] kShovelHitStars_XY = { 21, -11, 21, 11, 3, -6, 21, 5, 16, -14, 16, 14 };
        sbyte[] kShovelHitStars_X2 = { -3, 19, 2, 13, -6, 22 };
        int k = Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            ancilla_item_to_link[k] = 0;
            ancilla_aux_timer[k] = 2;
            ancilla_arr3[k] = 1;
            ancilla_y_vel[k] = 0;
            ancilla_x_vel[k] = 0;
            int j = a;
            if (link_item_in_hand != 0)
            {
                j = (link_direction_facing >> 1) + 2;
            }
            else if (link_position_mode != 0)
            {
                j = link_direction_facing != 4 ? 1 : 0;
            }
            ancilla_step[k] = (byte)j;
            int t = link_x_coord + kShovelHitStars_X2[j];
            ancilla_A[k] = (byte)t;
            ancilla_B[k] = (byte)(t >> 8);
            Ancilla_SetXY(k, link_x_coord + kShovelHitStars_XY[j * 2 + 1], link_y_coord + kShovelHitStars_XY[j * 2]);
        }
    }

    public static void AncillaAdd_SpinAttackInitSpark(byte a, byte x, byte y)
    {
        sbyte[] kSpinAttackStartSparkle_Y = { 32, -8, 10, 20 };
        sbyte[] kSpinAttackStartSparkle_X = { 10, 7, 28, -10 };
        int k = Ancilla_AddAncilla(a, y);
        for (int i = 4; i >= 0; i--)
        {
            if (Ram.ancilla_type[i] == 0x31)
                Ram.ancilla_type[i] = 0;
        }
        ancilla_item_to_link[k] = 0;
        ancilla_step[k] = x;
        ancilla_timer[k] = 4;
        ancilla_aux_timer[k] = 3;
        int j = link_direction_facing >> 1;
        Ancilla_SetXY(k,
            link_x_coord + kSpinAttackStartSparkle_X[j],
            link_y_coord + kSpinAttackStartSparkle_Y[j]);
    }


    public static void AncillaAdd_ChargedSpinAttackSparkle()
    {
        for (int k = 9; k >= 0; k--)
        {
            if (Ram.ancilla_type[k] == 0 || Ram.ancilla_type[k] == 0x3c)
            {
                Ram.ancilla_type[k] = 13;
                ancilla_floor[k] = link_is_on_lower_level;
                ancilla_timer[k] = 6;
                break;
            }
        }
    }


    public static void AncillaAdd_CutsceneDuck(byte a, byte y)
    {
        if (AncillaAdd_CheckForPresence(a))
            return;
        int k = Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            ancilla_dir[k] = 2;
            ancilla_arr3[k] = 3;
            ancilla_step[k] = 0;
            ancilla_aux_timer[k] = 32;
            ancilla_item_to_link[k] = 116;
            ancilla_z_vel[k] = 0;
            ancilla_L[k] = 0;
            ancilla_z[k] = 0;
            ancilla_S[k] = 0;
            Ancilla_SetXY(k, GameHost.World.Inverted ? 0x1f8 : 0x200, 0x788);   // port: inverted (bird X)
        }
    }

    private static readonly ushort[] kMoveGravestone_Y = { 0x550, 0x540, 0x530, 0x520, 0x500, 0x4e0, 0x4c0, 0x4b0 };
    private static readonly ushort[] kMoveGravestone_X = { 0x8b0, 0x8f0, 0x910, 0x950, 0x970, 0x9a0, 0x850, 0x870, 0x8b0, 0x8f0, 0x920, 0x950, 0x880, 0x990, 0x840 };
    private static readonly ushort[] kMoveGravestone_Y1 = { 0x540, 0x530, 0x530, 0x530, 0x520, 0x520, 0x510, 0x510, 0x4f0, 0x4f0, 0x4f0, 0x4f0, 0x4d0, 0x4b0, 0x4a0 };
    private static readonly ushort[] kMoveGravestone_X1 = { 0x8b0, 0x8f0, 0x910, 0x950, 0x970, 0x9a0, 0x850, 0x870, 0x8b0, 0x8f0, 0x920, 0x950, 0x880, 0x990, 0x840 };
    private static readonly ushort[] kMoveGravestone_Pos = { 0xa16, 0x99e, 0x9a2, 0x9aa, 0x92e, 0x934, 0x88a, 0x88e, 0x796, 0x79e, 0x7a4, 0x7aa, 0x690, 0x5b2, 0x508 };
    private static readonly byte[] kMoveGravestone_Ctr = { 0x30, 0x30, 0x30, 0x30, 0x30, 0x30, 0x30, 0x30, 0x30, 0x30, 0x30, 0x30, 0x30, 0x38, 0x58 };
    private static readonly byte[] kMoveGravestone_Idx = { 0, 1, 4, 6, 8, 12, 13, 14, 15 };

    /// <summary>
    /// port: the game data's own gravestones (the GD Editor's, from its database): [x, y, kind] each - the stone's top
    /// left in the world (pixels), kind 0 pushed, 1 dashed into (it opens its area's event), 2 pushed with the secret's
    /// sound; null: the game's.
    /// </summary>
    public static int[][] Gravestones;

    /// <summary>port: the game's own gravestones, as <see cref="Gravestones"/> holds them.</summary>
    public static int[][] GameGravestones() => System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0, kMoveGravestone_X1.Length),
        j => new[] { (int)kMoveGravestone_X1[j], (int)kMoveGravestone_Y1[j], kMoveGravestone_Ctr[j] switch { 0x38 => 1, 0x58 => 2, _ => 0 } }));

    /// <summary>port: a gravestone's place in its area's map (big_rock_starting_address), from its top left in the world and the area's top left screen.</summary>
    public static int GravePos(int x, int y, int head) => (((y - (head >> 3 & 7) * 0x200) >> 4) * 64 + ((x - (head & 7) * 0x200) >> 4)) * 2;

    // port: the stone Link moves among the game data's own (Gravestones), as the game picks one of its own
    private static bool OwnGravestone(int t, out int pos, out int ctr, out int yy, out int xx)
    {
        pos = ctr = yy = xx = 0;
        foreach (var g in Gravestones)
        {
            if (g.Length < 3 || g[1] + 16 != t) continue;
            int gx = g[0];
            if (gx < link_x_coord && (ushort)(gx + 15) >= link_x_coord)
            {
                if (g[2] == 1 ? link_is_running == 0 : link_is_running != 0)
                    return false;
                pos = GravePos(gx, g[1], overworld_area_index);
                ctr = g[2] switch { 1 => 0x38, 2 => 0x58, _ => 0x30 };
                yy = g[1]; xx = gx;
                return true;
            }
        }
        return false;
    }

    public static void AncillaAdd_GraveStone(byte ain, byte yin)
    {
        int k = Ancilla_AddAncilla(ain, yin);
        if (k < 0) return;
        int t = ((link_y_coord & 0xf) < 7 ? link_y_coord : link_y_coord + 16) & ~0xf;

        if (Gravestones != null)
        {
            if (OwnGravestone(t, out int opos, out int octr, out int oyy, out int oxx)) { MoveGravestone(k, opos, octr, oyy, oxx); return; }
            Ram.ancilla_type[k] = 0;
            return;
        }

        int i = 7;
        while (kMoveGravestone_Y[i] != t)
        {
            if (--i < 0)
            {
                Ram.ancilla_type[k] = 0;
                return;
            }
        }

        int j = kMoveGravestone_Idx[i];
        int end = kMoveGravestone_Idx[i + 1];
        do
        {
            int gx = kMoveGravestone_X[j];
            if (gx < link_x_coord && (ushort)(gx + 15) >= link_x_coord)
            {
                if (j == 13 ? link_is_running == 0 : link_is_running != 0)
                    break;

                MoveGravestone(k, kMoveGravestone_Pos[j], kMoveGravestone_Ctr[j], kMoveGravestone_Y1[j], kMoveGravestone_X1[j]);
                return;
            }
        } while (++j != end);
        Ram.ancilla_type[k] = 0;
    }

    // the stone found moved (AncillaAdd_GraveStone's end)
    private static void MoveGravestone(int k, int pos, int ctr, int yy, int xx)
    {
        big_rock_starting_address = (ushort)pos;
        door_open_closed_counter = (byte)ctr;
        if (door_open_closed_counter == 0x58)
            sound_effect_2 = (byte)(Link_CalculateSfxPan() | 0x1b);
        else if (door_open_closed_counter == 0x38)
        {
            Set_save_ow_event_info((byte)overworld_screen_index, (byte)(Get_save_ow_event_info((byte)overworld_screen_index) | 0x20));
            sound_effect_2 = (byte)(Link_CalculateSfxPan() | 0x1b);
        }

        g_ram[door_debris_y_offset + k] = (byte)(pos - 0x80);
        g_ram[door_debris_x_offset + k] = (byte)((pos - 0x80) >> 8);

        Overworld.Overworld_DoMapUpdate32x32_B();

        if ((sound_effect_2 & 0x3f) != 0x1b)
            sound_effect_1 = (byte)(Link_CalculateSfxPan() | 0x22);

        bitmask_of_dragstate = 4;
        link_something_with_hookshot = 1;
        ancilla_A[k] = (byte)(yy - 18);
        ancilla_B[k] = (byte)((yy - 18) >> 8);
        Ancilla_SetXY(k, xx, yy - 2);
    }

    public static void AncillaAdd_WaterfallSplash()
    {
        if (AncillaAdd_CheckForPresence(0x41))
            return;
        int k = Ancilla_AddAncilla(0x41, 4);
        if (k >= 0)
        {
            ancilla_timer[k] = 2;
            ancilla_item_to_link[k] = 0;
        }
    }


    private static readonly sbyte[] kSwordBeam_S_C = { -8, -8, -8, 8 };   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly sbyte[] kSwordBeam_Yvel_C = { -64, 64, 0, 0 };   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly sbyte[] kSwordBeam_Xvel_C = { 0, 0, -64, 64 };   // (a version's own: tools/RomData/code_operands.txt)
    public static void AddSwordBeam(byte y)
    {
        sbyte[] kSwordBeam_X = { -8, -10, -22, 4 };
        sbyte[] kSwordBeam_Y = { -24, 8, -6, -6 };
        sbyte[] kSwordBeam_S = VersionTables.SBytes("kSwordBeam_S", kSwordBeam_S_C);
        byte[] kSwordBeam_Tab = { 0x21, 0x1d, 0x19, 0x15, 3, 0x3e, 0x3a, 0x36, 0x12, 0xe, 0xa, 6, 0x31, 0x2d, 0x29, 0x25 };
        sbyte[] kSwordBeam_Yvel = VersionTables.SBytes("kSwordBeam_Yvel", kSwordBeam_Yvel_C);
        sbyte[] kSwordBeam_Xvel = VersionTables.SBytes("kSwordBeam_Xvel", kSwordBeam_Xvel_C);

        int k = Ancilla_AddAncilla(0xc, y);
        if (k < 0) return;
        int j = link_direction_facing * 2;
        swordbeam_arr[0] = kSwordBeam_Tab[j];
        swordbeam_arr[1] = kSwordBeam_Tab[j + 1];
        swordbeam_arr[2] = kSwordBeam_Tab[j + 2];
        swordbeam_arr[3] = swordbeam_var1 = kSwordBeam_Tab[j + 3];
        ancilla_aux_timer[k] = 2;
        ancilla_item_to_link[k] = 0x4c;
        ancilla_arr3[k] = 8;
        ancilla_step[k] = 0;
        ancilla_L[k] = 0;
        ancilla_G[k] = 0;
        ancilla_arr1[k] = 0;
        swordbeam_var2 = 14;
        j = link_direction_facing >> 1;
        ancilla_dir[k] = (byte)j;
        ancilla_y_vel[k] = (byte)kSwordBeam_Yvel[j];
        ancilla_x_vel[k] = (byte)kSwordBeam_Xvel[j];
        ancilla_S[k] = (byte)kSwordBeam_S[j];

        swordbeam_temp_y = (ushort)(link_y_coord + 12);
        swordbeam_temp_x = (ushort)(link_x_coord + 8);

        if (Ancilla_CheckInitialTile_A(k) >= 0)
        {
            Ancilla_SetXY(k, swordbeam_temp_x + kSwordBeam_X[j], swordbeam_temp_y + kSwordBeam_Y[j]);
            sound_effect_2 = (byte)(1 | Ancilla_CalculateSfxPan(k));
            Ram.ancilla_type[k] = 4;
            ancilla_timer[k] = 7;
            ancilla_numspr[k] = 16;
        }
    }

    public static void AncillaSpawn_SwordChargeSparkle()
    {
        byte[] kSwordChargeSparkle_A = { 0, 0, 7, 7 };
        byte[] kSwordChargeSparkle_B = { 0x70, 0x70, 0, 0 };
        byte[] kSwordChargeSparkle_X = { 0, 3, 4, 5 };
        byte[] kSwordChargeSparkle_Y = { 5, 12, 8, 8 };
        int k = Ancilla_AllocHigh();
        if (k < 0) return;
        Ram.ancilla_type[k] = 0x3c;
        ancilla_item_to_link[k] = 0;
        ancilla_timer[k] = 4;
        ancilla_floor[k] = link_is_on_lower_level;
        int j = link_direction_facing >> 1;
        sbyte x = 0, y = 0;
        byte m0 = kSwordChargeSparkle_A[j];
        if (m0 == 0)
        {
            y = (sbyte)(link_spin_attack_step_counter >> 2);
            if (j == 0) y = (sbyte)-y;
        }
        byte m1 = kSwordChargeSparkle_B[j];
        if (m1 == 0)
        {
            x = (sbyte)(link_spin_attack_step_counter >> 2);
            if (j == 2) x = (sbyte)-x;
        }
        byte r = GetRandomNumber();
        Ancilla_SetXY(k,
            link_x_coord + x + kSwordChargeSparkle_X[j] + ((r & m1) >> 4),
            link_y_coord + y + kSwordChargeSparkle_Y[j] + (r & m0));
    }

    // =========================================================================
    // PRIORITY 1: Revival / Game Over (CRITICAL)
    // =========================================================================

    public static void ConfigureRevivalAncillae()
    {
        link_dma_var5 = 80;
        int k = 0;
        ancilla_arr3[k] = 64;
        ancilla_step[k] = 0;
        ancilla_z_vel[k] = 8;
        ancilla_L[k] = 0;
        ancilla_G[k] = 5;
        ancilla_item_to_link[k] = 0;
        ancilla_K[k] = 0;
        Ancilla_SetXY(k, link_x_coord, link_y_coord);
        ancilla_z[k] = 0;
        k += 1;

        ancilla_z[k] = 0;
        ancilla_arr3[k] = 240;
        ancilla_step[k] = 0;
        ancilla_K[k] = 0;
        k += 1;

        ancilla_item_to_link[k] = 2;
        ancilla_aux_timer[k] = 3;
        ancilla_arr3[k] = 8;
        ancilla_step[k] = 0;
        ancilla_dir[k] = 3;
        ancilla_arr25[k] = kMagicPowder_Tab0[30 + ancilla_item_to_link[k]];
        Ancilla_SetXY(k, link_x_coord + 20, link_y_coord + 2);
    }

    private static readonly byte[] kAncilla_RevivalFaerie_Tab0 = { 0, 0x90 };
    private static readonly byte[] kAncilla_RevivalFaerie_Tab1 = { 0x4b, 0x4d, 0x49, 0x47, 0x49 };
    public static void RevivalFairy_Main()  // 88f283
    {
        int k = 0;
        switch (ancilla_step[k])
        {
            case 0:
            {
                byte a3 = (byte)(ancilla_arr3[k] - 1);
                ancilla_arr3[k] = a3;
                if (a3 == 0)
                {
                    byte s = (byte)(ancilla_step[k] + 1);
                    ancilla_step[k] = s;
                    ancilla_arr3[k] = kAncilla_RevivalFaerie_Tab0[s];
                    ancilla_K[k] = 0;
                    ancilla_z_vel[k] = 0;
                }
                else
                {
                    Ancilla_MoveZ(k);
                }
                break;
            }
            case 1:
            {
                byte a3 = (byte)(ancilla_arr3[k] - 1);
                ancilla_arr3[k] = a3;
                if (a3 == 0)
                {
                    ancilla_step[k] = (byte)(ancilla_step[k] + 1);
                    ancilla_z_vel[k] = 0;
                    ancilla_x_vel[k] = 0;
                }
                else
                {
                    if (ancilla_arr3[k] == 0x4f || ancilla_arr3[k] == 0x8f)
                    {
                        ancilla_L[k] = (byte)(ancilla_L[k] + 1);
                        Ancilla_Sfx2_Pan(k, 0x31);
                    }
                    if (ancilla_L[k] != 0)
                    {
                        byte g = (byte)(ancilla_G[k] - 1);
                        ancilla_G[k] = g;
                        if (Sign8(g))
                        {
                            ancilla_G[k] = 5;
                            byte itl = (byte)(ancilla_item_to_link[k] + 1);
                            ancilla_item_to_link[k] = itl;
                            if (itl == 3)
                            {
                                ancilla_item_to_link[k] = 0;
                                ancilla_L[k] = 0;
                            }
                        }
                    }
                    ancilla_z_vel[k] = (byte)(ancilla_z_vel[k] + (ancilla_K[k] != 0 ? 1 : -1));
                    if (Abs8(ancilla_z_vel[k]) == 8)
                        ancilla_K[k] = (byte)(ancilla_K[k] ^ 1);
                    Ancilla_MoveZ(k);
                }
                break;
            }
            case 2:
                if (ancilla_z_vel[k] < 24)
                    ancilla_z_vel[k] = (byte)(ancilla_z_vel[k] + 1);
                if (ancilla_x_vel[k] < 16)
                    ancilla_x_vel[k] = (byte)(ancilla_x_vel[k] + 1);
                Ancilla_MoveX(k);
                Ancilla_MoveZ(k);
                break;
            case 3:
                goto skip_draw;
        }

        {
            Oam_AllocateFromRegionC(12);
            Ancilla_PrepOamCoord(k, out Point16U pt);
            int oam = Oam.GetOamCurPtr();
            int t = (ancilla_step[k] == 1 && ancilla_L[k] != 0) ? ancilla_item_to_link[k] + 1 : 0;
            if (t != 0)
                t += 1;
            else
                t = (frame_counter >> 2) & 1;
            Ancilla_SetOam(oam, pt.x, (ushort)(pt.y - (sbyte)ancilla_z[k]), kAncilla_RevivalFaerie_Tab1[t], 0x74, 2);
            if (g_ram[oam + 1] == 0xf0)
            {
                ancilla_step[k] = 3;
                submodule_index++;
                TM_copy = mapbak_TM;
            }
        }
    skip_draw:
        RevivalFairy_Dust();
        RevivalFairy_MonitorHP();
    }

    public static void RevivalFairy_Dust()
    {
        int k = 2;
        if (ancilla_step[0] == 0 || ancilla_step[k] == 2)
            return;
        byte a3 = (byte)(ancilla_arr3[k] - 1);
        ancilla_arr3[k] = a3;
        if (!Sign8(a3))
            return;
        ancilla_arr3[k] = 0;
        if (sort_sprites_setting == 0)
            Oam_AllocateFromRegionA(16);
        else
            Oam_AllocateFromRegionD(16);
        byte at2 = (byte)(ancilla_aux_timer[k] - 1);
        ancilla_aux_timer[k] = at2;
        if (Sign8(at2))
        {
            ancilla_aux_timer[k] = 3;
            if (ancilla_item_to_link[k] == 9)
            {
                ancilla_arr3[k] = 32;
                ancilla_step[k] = (byte)(ancilla_step[k] + 1);
                ancilla_item_to_link[k] = 2;
                return;
            }
            byte itl = (byte)(ancilla_item_to_link[k] + 1);
            ancilla_item_to_link[k] = itl;
            ancilla_arr25[k] = kMagicPowder_Tab0[30 + itl];
        }
        Ancilla_MagicPowder_Draw(k);
    }

    public static void RevivalFairy_MonitorHP()
    {
        if ((link_health_current == link_health_capacity || link_health_current == 0x38) && is_doing_heart_animation == 0)
        {
            if (link_is_in_deep_water != 0)
            {
                link_some_direction_bits = 4;
                link_player_handler_state = kPlayerState_Swimming;
            }
            else if (link_is_bunny != 0)
            {
                link_player_handler_state = kPlayerState_PermaBunny;
                link_is_bunny_mirror = 1;
                if ((enhanced_features0 & Features.kFeatures0_MiscBugFixes) != 0)
                    LoadGfx.LoadGearPalettes_bunny();
            }
            else
            {
                link_player_handler_state = kPlayerState_Ground;
            }
            link_auxiliary_state = 0;
            player_unk1 = 0;
            link_var30d = 0;
            some_animation_timer_steps = 0;
            g_ram[link_z_coord_offset] = 0;
            link_incapacitated_timer = 0;
            for (int i = 0; i < 5; i++)
                Ram.ancilla_type[i] = 0;
            return;
        }
        int k = 1;
        if (ancilla_step[k] == 0)
        {
            byte a3 = (byte)(ancilla_arr3[k] - 1);
            ancilla_arr3[k] = a3;
            if (a3 == 0)
            {
                ancilla_arr3[k] = (byte)(a3 + 1);
                ancilla_z_vel[k] = 4;
                Ancilla_MoveZ(k);
                if (ancilla_z[k] >= 16)
                {
                    ancilla_step[k] = (byte)(ancilla_step[k] + 1);
                    ancilla_z_vel[k] = 2;
                }
            }
        }
        else
        {
            byte kk = (byte)(ancilla_K[k] - 1);
            ancilla_K[k] = kk;
            if (Sign8(kk))
            {
                ancilla_K[k] = 32;
                ancilla_z_vel[k] = (byte)(-(sbyte)ancilla_z_vel[k]);
            }
            Ancilla_MoveZ(k);
        }
        g_ram[link_z_coord_offset] = ancilla_z[k];
    }

    private static readonly byte[] kGameOverText_Chars = { 0x40, 0x50, 0x41, 0x51, 0x42, 0x52, 0x43, 0x53, 0x44, 0x54, 0x45, 0x55, 0x43, 0x53, 0x46, 0x56 };
    public static void GameOverText_Draw()  // 88f5c4
    {
        oam_cur_ptr = 0x800;
        oam_ext_cur_ptr = 0xa20;
        int oam = Oam.GetOamCurPtr();
        int k = flag_for_boomerang_in_place;
        do
        {
            Ancilla_SetOam(oam + 0, Ancilla_GetX(k), 0x57, kGameOverText_Chars[k * 2 + 0], 0x3c, 0);
            Ancilla_SetOam(oam + 4, Ancilla_GetX(k), 0x5f, kGameOverText_Chars[k * 2 + 1], 0x3c, 0);
            oam += 8;
        } while (--k >= 0);
    }

    // =========================================================================
    // Arrow, FallingPrize, SomariaBlock, TossedPondItem, HappinessPondRupees, SpawnBullets
    // =========================================================================

    public static int AncillaAdd_ArrowFindSlot(byte type, byte ay)
    {
        int k, n = 0;
        for (k = 4; k >= 0; k--)
        {
            if (Ram.ancilla_type[k] == 10)
                n++;
        }
        if (n != ay + 1)
        {
            for (k = 4; k >= 0; k--)
            {
                if (Ram.ancilla_type[k] == 0)
                    break;
            }
        }
        else
        {
            do
            {
                ancilla_alloc_rotate--;
                if (Sign8(ancilla_alloc_rotate))
                    ancilla_alloc_rotate = 4;
                k = ancilla_alloc_rotate;
            } while (Ram.ancilla_type[k] != 10);
        }
        if (k >= 0)
        {
            Ram.ancilla_type[k] = type;
            ancilla_floor[k] = link_is_on_lower_level;
            ancilla_floor2[k] = link_is_on_lower_level_mirror;
            ancilla_y_vel[k] = 0;
            ancilla_x_vel[k] = 0;
            ancilla_objprio[k] = 0;
            ancilla_U[k] = 0;
            ancilla_numspr[k] = kAncilla_Pflags[type];
        }
        return k;
    }

    private static readonly sbyte[] kShootBow_Xvel_C = { 0, 0, -48, 48 };   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly sbyte[] kShootBow_Yvel_C = { -48, 48, 0, 0 };   // (a version's own: tools/RomData/code_operands.txt)
    public static int AncillaAdd_Arrow(byte a, byte ax, byte ay, ushort xcoord, ushort ycoord)
    {
        sbyte[] kShootBow_X = { 4, 4, 0, 4 };
        sbyte[] kShootBow_Y = { -4, 3, 4, 4 };
        sbyte[] kShootBow_Xvel = VersionTables.SBytes("kShootBow_Xvel", kShootBow_Xvel_C);
        sbyte[] kShootBow_Yvel = VersionTables.SBytes("kShootBow_Yvel", kShootBow_Yvel_C);

        scratch_0 = ycoord;
        scratch_1 = xcoord;
        g_ram[index_of_interacting_tile_offset] = ax;

        if (AncillaAdd_CheckForPresence(a))
            return -1;

        int k = AncillaAdd_ArrowFindSlot(a, ay);
        if (k >= 0)
        {
            sound_effect_1 = (byte)(Link_CalculateSfxPan() | 7);
            ancilla_H[k] = 0;
            ancilla_item_to_link[k] = 8;
            int j = ax >> 1;
            ancilla_dir[k] = (byte)(j | 4);
            ancilla_y_vel[k] = (byte)kShootBow_Yvel[j];
            ancilla_x_vel[k] = (byte)kShootBow_Xvel[j];
            Ancilla_SetXY(k, (ushort)(xcoord + kShootBow_X[j]), (ushort)(ycoord + 8 + kShootBow_Y[j]));
        }
        return k;
    }

    public static int AncillaAdd_FallingPrize(byte a, byte item_idx, byte yv)
    {
        sbyte[] kFallingItem_Type = { 0x10, 0x37, 0x39, 0x38, 0x26, 0xf, 0x20 };
        sbyte[] kFallingItem_G = { 0x40, 0, 0, 0, 0, -1, 0 };
        short[] kFallingItem_X = { 0x78, 0x78, 0x78, 0x78, 0x78, 0x80, 0x78 };
        short[] kFallingItem_Y = { 0x48, 0x78, 0x78, 0x78, 0x78, 0x68, 0x78 };
        byte[] kFallingItem_Z = { 0x60, 0x80, 0x80, 0x80, 0x80, 0x80, 0x80 };

        link_receiveitem_index = item_idx;
        int k = Ancilla_AddAncilla(a, yv);
        if (k < 0) return k;
        byte item_type = (byte)kFallingItem_Type[item_idx];
        ancilla_item_to_link[k] = item_type;
        if (item_type == 0x10 || item_type == 0xf)
            DecodeAnimatedSpriteTile_variable(kReceiveItemGfx[item_type]);

        ancilla_z_vel[k] = unchecked((byte)-48);
        ancilla_y_vel[k] = 0;
        ancilla_x_vel[k] = 0;
        ancilla_step[k] = 0;
        ancilla_z[k] = kFallingItem_Z[item_idx];
        ancilla_aux_timer[k] = 9;
        ancilla_arr3[k] = 0;
        ancilla_L[k] = 0;
        ancilla_G[k] = (byte)kFallingItem_G[item_idx];
        link_receiveitem_index = item_type;

        int fx, fy;
        if (item_idx != 0 && item_idx != 5)
        {
            if ((byte)cur_palace_index_x2 == 20)
            {
                fx = (link_x_coord & 0xff00) | 0x100;
                fy = (link_y_coord & 0xff00) | 0x100;
            }
            else
            {
                fx = kFallingItem_X[item_idx] + BG2HOFS_copy2;
                fy = kFallingItem_Y[item_idx] + BG2VOFS_copy2;
            }
        }
        else
        {
            fx = link_x_coord;
            fy = kFallingItem_Y[item_idx] + BG2VOFS_copy2;
        }
        Ancilla_SetXY(k, fx, fy);
        return k;
    }

    public static int AncillaAdd_SomariaBlock(byte type, byte y)
    {
        int k = AncillaAdd_AddAncilla_Bank08(type, y);
        if (k < 0) return k;
        for (int j = 4; j >= 0; j--)
        {
            if (j == k || Ram.ancilla_type[j] != 0x2c)
                continue;
            if (j == flag_is_ancilla_to_pick_up - 1)
                flag_is_ancilla_to_pick_up = 0;
            AncillaAdd_ExplodingSomariaBlock(j);
            Ram.ancilla_type[k] = 0;
            dung_flag_somaria_block_switch = 0;
            if (link_speed_setting == 0x12)
            {
                bitmask_of_dragstate = 0;
                link_speed_setting = 0;
            }
            return k;
        }

        Ancilla_Sfx3_Near(0x2a);
        ancilla_step[k] = 0;
        ancilla_y_vel[k] = 0;
        ancilla_x_vel[k] = 0;
        ancilla_item_to_link[k] = 0;
        ancilla_aux_timer[k] = 0;
        ancilla_arr3[k] = 0;
        ancilla_arr1[k] = 0;
        ancilla_H[k] = 0;
        ancilla_G[k] = 12;
        ancilla_timer[k] = 18;
        ancilla_L[k] = 0;
        ancilla_z[k] = 0;
        ancilla_K[k] = 0;
        ancilla_R[k] = 0;
        ancilla_arr4[k] = 0;
        ancilla_S[k] = 9;
        ancilla_T[k] = 0;
        ancilla_dir[k] = (byte)(link_direction_facing >> 1);
        if (Ancilla_CheckInitialTileCollision_Class2(k))
        {
            Ancilla_SetX(k, (ushort)(link_x_coord + 8));
            Ancilla_SetY(k, (ushort)(link_y_coord + 16));
        }
        else
        {
            sbyte[] kCaneOfSomaria_Y = { -8, 31, 17, 17 };
            sbyte[] kCaneOfSomaria_X = { 8, 8, -8, 23 };
            int j = link_direction_facing >> 1;
            Ancilla_SetX(k, (ushort)(link_x_coord + kCaneOfSomaria_X[j]));
            Ancilla_SetY(k, (ushort)(link_y_coord + kCaneOfSomaria_Y[j]));
            SomariaBlock_CheckForTransitTile(k);
        }
        return k;
    }

    public static void SomariaBlock_CheckForTransitTile(int k)
    {
        sbyte[] kSomariaTransitLine_X = { -8, 0, 8, -8, 0, 8, -16, -16, -16, 16, 16, 16 };
        sbyte[] kSomariaTransitLine_Y = { -16, -16, -16, 16, 16, 16, -8, 0, 8, -8, 0, 8 };
        if (dung_unk6 == 0) return;
        for (int j = 11; j >= 0; j--)
        {
            ushort x = (ushort)(Ancilla_GetX(k) + kSomariaTransitLine_X[j]);
            ushort y = (ushort)(Ancilla_GetY(k) + kSomariaTransitLine_Y[j]);
            byte bak = ancilla_objprio[k];
            Ancilla_CheckTileCollision_targeted(k, x, y);
            ancilla_objprio[k] = bak;
            if (ancilla_tile_attr[k] == 0xb6 || ancilla_tile_attr[k] == 0xbc)
            {
                Ancilla_SetX(k, x);
                Ancilla_SetY(k, y);
                AncillaAdd_SomariaPlatformPoof(k);
                return;
            }
        }
    }

    public static bool Ancilla_CheckInitialTileCollision_Class2(int k)
    {
        short[] kAncilla_InitialTileColl_Y = { 15, 16, 28, 24, 12, 12, 12, 12, 8 };
        short[] kAncilla_InitialTileColl_X = { 8, 8, 8, 8, -1, 0, 17, 16, 0x4b8b };
        int j = ancilla_dir[k] * 2;
        for (int n = 2; n >= 0; n--, j++)
        {
            Ancilla_SetXY(k, link_x_coord + kAncilla_InitialTileColl_X[j],
                             link_y_coord + kAncilla_InitialTileColl_Y[j]);
            if (Ancilla_CheckTileCollision_Class2(k))
                return true;
        }
        return false;
    }

    public static void AncillaAdd_SomariaPlatformPoof(int k)
    {
        Ram.ancilla_type[k] = 0x39;
        ancilla_aux_timer[k] = 7;
        for (int j = 15; j >= 0; j--)
        {
            if (sprite_type[j] == 0xed)
            {
                sprite_state[j] = 0;
                player_on_somaria_platform = 0;
            }
        }
        TileDetect.Player_TileDetectNearby();
    }

    public static void AncillaAdd_TossedPondItem(byte a, byte xin, byte yin)
    {
        byte[] kWishPondItem_X = {
            4, 4, 4, 4, 4, 0, 0, 4, 4, 4, 4, 4, 5, 0, 0, 0,
            0, 0, 0, 4, 0, 4, 0, 0, 4, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 11, 0, 0, 0, 2, 0, 5, 0, 0, 0, 0, 0,
            0, 0, 0, 0, 4, 4, 4, 0, 0, 0, 0, 0, 0, 0, 0, 0,
            0, 0, 4, 4, 0, 4, 0, 0, 0, 4, 0, 0,
        };
        sbyte[] kWishPondItem_Y = {
            -13, -13, -13, -13, -13, -12, -12, -13, -13, -12, -12, -12, -10, -12, -12, -12,
            -12, -12, -12, -12, -12, -12, -12, -12, -12, -12, -12, -12, -12, -12, -12, -12,
            -12, -12, -12, -13, -12, -12, -12, -12, -12, -12, -10, -12, -12, -12, -12, -12,
            -12, -12, -12, -12, -12, -12, -12, -12, -12, -12, -12, -12, -12, -12, -12, -12,
            -12, -12, -12, -12, -12, -12, -12, -12, -12, -13, -12, -12,
        };

        link_receiveitem_index = xin;
        int k = Ancilla_AddAncilla(a, yin);
        if (k >= 0)
        {
            sound_effect_2 = (byte)(Link_CalculateSfxPan() | 0x13);
            byte sb = kReceiveItemGfx[xin];
            if (sb != 0xff)
            {
                if (sb == 0x20) DecompressShieldGraphics();
                DecodeAnimatedSpriteTile_variable(sb);
            }
            else
            {
                DecodeAnimatedSpriteTile_variable(0);
            }
            if (sb == 6) DecompressSwordGraphics();

            link_state_bits = 0x80;
            link_picking_throw_state = 0;
            link_direction_facing = 0;
            link_animation_steps = 0;
            ancilla_z_vel[k] = 20;
            ancilla_y_vel[k] = unchecked((byte)-40);
            ancilla_x_vel[k] = 0;
            ancilla_z[k] = 0;
            ancilla_timer[k] = 16;
            ancilla_item_to_link[k] = link_receiveitem_index;
            Ancilla_SetXY(k,
                link_x_coord + kWishPondItem_X[link_receiveitem_index],
                link_y_coord + kWishPondItem_Y[link_receiveitem_index]);
        }
    }


    public static void SomariaBlock_SpawnBullets(int k)
    {
        sbyte[] kSpawnCentrifugalQuad_X = { -8, -8, -9, -4 };
        sbyte[] kSpawnCentrifugalQuad_Y = { -15, -4, -8, -8 };

        byte z = (ancilla_z[k] == 0xff) ? (byte)0 : ancilla_z[k];
        ushort bx = Ancilla_GetX(k);
        ushort by = (ushort)(Ancilla_GetY(k) - z);

        for (int i = 3; i >= 0; i--)
        {
            int j = Ancilla_AllocInit(1, 4);
            if (j >= 0)
            {
                Ram.ancilla_type[j] = 0x1;
                ancilla_numspr[j] = kAncilla_Pflags[0x1];
                ancilla_step[j] = 4;
                ancilla_item_to_link[j] = 0;
                ancilla_objprio[j] = 0;
                ancilla_dir[j] = (byte)i;
                Ancilla_SetXY(j, bx + kSpawnCentrifugalQuad_X[i], by + kSpawnCentrifugalQuad_Y[i]);
                Ancilla_TerminateIfOffscreen(j);
                ancilla_x_vel[j] = (byte)kFireRod_Xvel2[i];
                ancilla_y_vel[j] = (byte)kFireRod_Yvel2[i];
                ancilla_floor[j] = ancilla_floor[k];
                ancilla_floor2[j] = link_is_on_lower_level_mirror;
            }
        }
        tmp_counter = 0xff;
    }

    public static void AncillaAdd_ExplodingSomariaBlock(int k)
    {
        Ram.ancilla_type[k] = 0x2e;
        ancilla_numspr[k] = kAncilla_Pflags[0x2e];
        ancilla_aux_timer[k] = 3;
        ancilla_step[k] = 0;
        ancilla_item_to_link[k] = 0;
        ancilla_arr3[k] = 0;
        ancilla_arr1[k] = 0;
        ancilla_R[k] = 0;
        ancilla_objprio[k] = 0;
        dung_flag_somaria_block_switch = 0;
        sound_effect_2 = (byte)(Ancilla_CalculateSfxPan(k) | 1);
    }

    public static void AddBirdTravelSomething(byte a, byte y)
    {  // 89951d
        if (AncillaAdd_CheckForPresence(a))
            return;
        int k = Ancilla_AddAncilla(a, y);
        if (k >= 0)
        {
            link_player_handler_state = 0;
            link_speed_setting = 0;
            button_mask_b_y &= unchecked((byte)~0x81);
            button_b_frames = 0;
            link_delay_timer_spin_attack = 0;
            link_cant_change_direction &= unchecked((byte)~1);
            ancilla_L[k] = 1;

            if ((enhanced_features0 & Features.kFeatures0_ExtendScreen64) != 0)
            {
                // todo: tune these better so the angle of attack is better
                ancilla_z_vel[k] = 58;
                ancilla_z[k] = unchecked((byte)-105);
            }
            else
            {
                ancilla_z_vel[k] = 40;
                ancilla_z[k] = unchecked((byte)-51);
            }
            ancilla_step[k] = 2;
            AddBirdCommon(k);
        }
    }

    public static void AddBirdCommon(int k)
    {
        ancilla_y_vel[k] = 0;
        ancilla_item_to_link[k] = 0;
        ancilla_aux_timer[k] = 1;
        ancilla_x_vel[k] = 56;
        ancilla_arr3[k] = 3;
        ancilla_K[k] = 0;
        ancilla_G[k] = 0;
        int xt = (enhanced_features0 & Features.kFeatures0_ExtendScreen64) != 0 ? 0x40 : 0;
        ViewReach.Widen(xt, out int xl, out _);  // port: enter from outside the visible view
        Ancilla_SetXY(k, BG2HOFS_copy2 - 16 - xl, link_y_coord - 8);
    }

}
