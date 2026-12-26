using System;
using System.Collections.Generic;
using System.Linq;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.TypeHelpers;
using static Triforge.ZeldaGame.LoadGfx;
using static Triforge.ZeldaGame.Messaging;

namespace Triforge.ZeldaGame;

public static partial class SelectFile
{
    // Local aliases for the Ram.g_ram[0xc8..0xcd] scratch area used by the C code
    // #define selectfile_R16 Ram.g_ram[0xc8]
    // #define selectfile_R17 Ram.g_ram[0xc9]
    // #define selectfile_R18 WORD(g_ram[0xca])
    // #define selectfile_R20 WORD(g_ram[0xcc])
    private static byte selectfile_R16
    {
        get => Ram.g_ram[0xc8];
        set => Ram.g_ram[0xc8] = value;
    }
    private static byte selectfile_R17
    {
        get => Ram.g_ram[0xc9];
        set => Ram.g_ram[0xc9] = value;
    }
    private static ushort selectfile_R18
    {
        get => BitConverter.ToUInt16(Ram.g_ram, 0xca);
        set => BitConverter.GetBytes(value).CopyTo(Ram.g_ram, 0xca);
    }
    private static ushort selectfile_R20
    {
        get => BitConverter.ToUInt16(Ram.g_ram, 0xcc);
        set => BitConverter.GetBytes(value).CopyTo(Ram.g_ram, 0xcc);
    }

    private static readonly byte[] kSelectFile_Draw_Y = { 0x43, 0x63, 0x83 };

    // ========== Helper: SetOamPlain for pointer-style OAM access ==========
    // C code uses: SetOamPlain(oam + N, x, y, char, flags, big)
    // where oam = oam_buf + (oamIdx / 4), oam_buf is OamEnt* at Ram.g_ram[0x800]
    // Each OamEnt is 4 bytes; 'big' goes to Ram.g_ram[0xA20 + index]
    private static void SetOam(int oamIndex, int x, int y, int charnum, int flags, int big)
    {
        int addr = 0x800 + oamIndex * 4;
        Ram.g_ram[addr + 0] = (byte)x;
        Ram.g_ram[addr + 1] = (byte)y;
        Ram.g_ram[addr + 2] = (byte)charnum;
        Ram.g_ram[addr + 3] = (byte)flags;
        Ram.g_ram[0xA20 + oamIndex] = (byte)big;
    }

    // ========== Intro_CheckCksum ==========
    public static bool Intro_CheckCksum(byte[] s, int offset)
    {
        ushort sum = 0;
        for (int i = 0; i < 0x280; i++)
            sum += BitConverter.ToUInt16(s, offset + i * 2);
        return sum == 0x5a5a;
    }

    /// <summary>The name grid of the code (the USA's): its letters' codes (another version's: VersionTables).</summary>
    internal static readonly sbyte[] kNamePlayer_Tab3_Own = {
           6,    7, 0x5f,    9, 0x59, 0x59, 0x1a, 0x1b, 0x1c, 0x1d, 0x1e, 0x1f, 0x20, 0x21, 0x60, 0x23,
        0x59, 0x59, 0x76, 0x77, 0x78, 0x79, 0x7a, 0x59, 0x59, 0x59,    0,    1,    2,    3,    4,    5,
        0x10, 0x11, 0x12, 0x13, 0x59, 0x59, 0x24, 0x5f, 0x26, 0x27, 0x28, 0x29, 0x2a, 0x2b, 0x2c, 0x2d,
        0x59, 0x59, 0x7b, 0x7c, 0x7d, 0x7e, 0x7f, 0x59, 0x59, 0x59,  0xa,  0xb,  0xc,  0xd,  0xe,  0xf,
        0x40, 0x41, 0x42, 0x59, 0x59, 0x59, 0x2e, 0x2f, 0x30, 0x31, 0x32, 0x33, 0x40, 0x41, 0x42, 0x59,
        0x59, 0x59, 0x61, 0x3f, 0x45, 0x46, 0x59, 0x59, 0x59, 0x59, 0x14, 0x15, 0x16, 0x17, 0x18, 0x19,
        0x44, 0x59, 0x6f, 0x6f, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x5a, 0x44, 0x59, 0x6f, 0x6f,
        0x59, 0x59, 0x5a, 0x44, 0x59, 0x6f, 0x6f, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x59, 0x5a,
    };

    /// <summary>
    /// A name entry screen's tables as the ROM lays them out in its bank, from the name grid on, and the code after
    /// them: the routines read them there as the ROM does, so a scroll past a table (left and right, or up and down,
    /// held together: the C reads past its arrays) reads what the ROM reads. The version's own bytes (VersionTables
    /// kNameFile_Rom, from its ROM: RomLayout.NameFileRom); without them its tables in that order, zeros after them.
    /// </summary>
    private sealed class NameFileRom
    {
        public int ColumnX;      // the grid's scroll that shows each column under the bar: words
        public int ScrollX;      // the column's step, limit and wrap: 2 words each
        public int RowY;         // the bar's y on each row: bytes
        public int ScrollY;      // the row's step, limit and wrap (from index 1): 2 bytes each, overlapping
        public int RowStart;     // the first letter of each row in the grid: words
        public int HeartX;       // the heart's x over each letter of the name: bytes
        public int ScrollStep;   // the scroll's steps: words
        public Func<byte[]> Made { private get; init; }   // its tables without the version's bytes
        private byte[] _bytes;

        public const int Grid = 0;   // the name grid: the window's start

        public byte[] Bytes => VersionTables.Has("kNameFile_Rom") ? VersionTables.Bytes("kNameFile_Rom", null) : _bytes ??= Made();

        public ushort Word(int at) => (ushort)(Bytes[at] | Bytes[at + 1] << 8);

        /// <summary>The USA's (0C:D935): its grid of 128 letters, kTab0, kAdd/kCmp/kSet, kTab2, kAdd/kCmp/kSet of the
        /// rows, the rows' starts, kX, kTab1, then the code from 0C:DA4D.</summary>
        public static readonly NameFileRom Usa = new()
        {
            ColumnX = 0x80, ScrollX = 0xc0, RowY = 0xcc, ScrollY = 0xcf, RowStart = 0xd6, HeartX = 0xde, ScrollStep = 0xe4,
            Made = () => Build(0x2d6, VersionTables.SBytes("kNamePlayer_Tab3", kNamePlayer_Tab3_Own).Select(c => (byte)c).ToArray(),
                Usa, Enumerable.Range(0, 32).Select(i => i == 0 ? 0x1f0 : (i - 1) * 0x10), new byte[] { 131, 147, 163, 179 },
                new byte[] { 1, 0xff, 4, 0xff, 0, 3 }, 4, new byte[] { 31, 47, 63, 79, 95, 111 }),
        };

        /// <summary>Its tables put in their places, the code after them zeros.</summary>
        public static byte[] Build(int length, byte[] grid, NameFileRom at, IEnumerable<int> columnX, byte[] rowY, byte[] scrollY,
            int rows, byte[] heartX)
        {
            var b = new byte[length];
            grid.CopyTo(b, Grid);
            int i = 0;
            foreach (int x in columnX)
                PutWord(b, at.ColumnX + i++ * 2, x);
            ushort[] scrollX = { 1, 0xff, 0x20, 0xff, 0, 0x1f };
            for (i = 0; i < scrollX.Length; i++)
                PutWord(b, at.ScrollX + i * 2, scrollX[i]);
            rowY.CopyTo(b, at.RowY);
            scrollY.CopyTo(b, at.ScrollY + 1);
            for (i = 0; i < rows; i++)
                PutWord(b, at.RowStart + i * 2, i * 0x20);
            heartX.CopyTo(b, at.HeartX);
            short[] steps = { -1, 1, -1, 1, -1, 1, -1, 1, -1, 1, -1, 1, -1, 1, -1, 1, -2, 2, -2, 2, -2, 2, -2, 2, -4, 4 };
            for (i = 0; i < steps.Length; i++)
                PutWord(b, at.ScrollStep + i * 2, steps[i]);
            return b;
        }

        private static void PutWord(byte[] b, int at, int v)
        {
            b[at] = (byte)v;
            b[at + 1] = (byte)(v >> 8);
        }
    }

    // ========== Intro_FixCksum ==========
    public static void Intro_FixCksum(byte[] s, int offset)
    {
        ushort sum = 0;
        for (int i = 0; i < 0x27f; i++)
            sum += BitConverter.ToUInt16(s, offset + i * 2);
        ushort fix = (ushort)(0x5a5a - sum);
        BitConverter.GetBytes(fix).CopyTo(s, offset + 0x27f * 2);
    }

    // ========== SelectFile_Func1 ==========
    // Fills vram_upload_data area starting at Ram.g_ram[0x1002]
    // Returns the byte offset past the written data (relative to Ram.g_ram[0x1002])
    private static int SelectFile_Func1()
    {
        ushort[] kTab = { 0x3581, 0x3582, 0x3591, 0x3592 };
        int dst = vram_upload_data_offset; // 0x1002
        WriteU16(dst, 0x10); dst += 2;
        WriteU16(dst, 0xff07); dst += 2;
        for (int i = 0; i < 1024; i++)
        {
            WriteU16(dst, kTab[((i & 0x20) >> 4) + (i & 1)]);
            dst += 2;
        }
        return dst; // absolute offset into g_ram
    }

    // ========== SelectFile_Func5_DrawOams ==========
    private static void SelectFile_Func5_DrawOams(int k)
    {
        byte[] kOamIdx = { 0x28, 0x3c, 0x50 };
        byte[] kSwordChar = { 0x85, 0xa1, 0xa1, 0xa1 };
        byte[] kShieldChar = { 0xc4, 0xca, 0xe0 };
        byte[] kFlags = { 0x72, 0x76, 0x7a };
        byte[] kFlags2 = { 0x32, 0x36, 0x3a };
        byte[] kFlags3 = { 0x30, 0x34, 0x38 };

        link_dma_graphics_index = 0x116 * 2;
        byte[] sram = ZeldaRtl.Env.sram;
        int sramOff = 0x500 * k;

        int oam = kOamIdx[k] / 4;
        byte x = 0x34;
        byte y = kSelectFile_Draw_Y[k];

        int swordRaw = sram[sramOff + kSrmOffs_Sword] - 1;
        bool swordNeg = Sign8((byte)swordRaw);
        byte swordchar = kSwordChar[swordNeg ? 0 : swordRaw];
        SetOam(oam + 0, x + 0xc, (byte)(y - 5), swordchar, kFlags[k], 0);
        SetOam(oam + 1, x + 0xc, (byte)(y + 3), swordchar + 16, kFlags[k], 0);
        if (swordNeg)
        {
            Ram.g_ram[0x800 + (oam + 0) * 4 + 1] = 0xf0;
            Ram.g_ram[0x800 + (oam + 1) * 4 + 1] = 0xf0;
        }

        int shieldRaw = sram[sramOff + kSrmOffs_Shield] - 1;
        bool shieldNeg = Sign8((byte)shieldRaw);
        SetOam(oam + 2, (byte)(x - 5), (byte)(y + 10), kShieldChar[shieldNeg ? 0 : shieldRaw], kFlags2[k], 2);
        if (shieldNeg)
            Ram.g_ram[0x800 + (oam + 2) * 4 + 1] = 0xf0;

        SetOam(oam + 3, x, y, 0, kFlags3[k], 2);
        SetOam(oam + 4, x, (byte)(y + 8), 2, kFlags3[k] | 0x40, 2);
        GameHost.Events.OnFileSelectLinkDrawn(k, oam + 3);   // port: a mod's look for this game file
    }

    // ========== SelectFile_Func6_DrawOams2 ==========
    private static void SelectFile_Func6_DrawOams2(int k)
    {
        byte[] kDigitChar = { 0xd0, 0xac, 0xad, 0xbc, 0xbd, 0xae, 0xaf, 0xbe, 0xbf, 0xc0 };
        int[] kDigitOamIdx = { 4, 16, 28 };
        int[] kDigitX = { 12, 4, -4 };

        byte[] sram = ZeldaRtl.Env.sram;
        int sramOff = 0x500 * k;
        byte x = 0x34;
        byte y = kSelectFile_Draw_Y[k];

        int died_ctr = BitConverter.ToUInt16(sram, sramOff + kSrmOffs_DiedCounter);
        if (died_ctr == 0xffff)
            return;

        if (died_ctr > 999)
            died_ctr = 999;

        int[] digits = new int[3];
        digits[2] = died_ctr / 100;
        died_ctr %= 100;
        digits[1] = died_ctr / 10;
        digits[0] = died_ctr % 10;

        int i = (digits[2] != 0) ? 2 : (digits[1] != 0) ? 1 : 0;
        int oam = kDigitOamIdx[k] / 4;
        do
        {
            SetOam(oam, (byte)(x + kDigitX[i]), (byte)(y + 0x10), kDigitChar[digits[i]], 0x3c, 0);
            oam++;
        } while (--i >= 0);
    }

    // ========== SelectFile_Func17 ==========
    private static void SelectFile_Func17(int k)
    {
        ushort[] kVramOffs = { 8, 0x5c, 0xb0 };
        ushort[] kHealthVramOffs = { 0x16, 0x6a, 0xbe };
        byte[] sram = ZeldaRtl.Env.sram;
        int sramOff = 0x500 * k;

        int nameOff = sramOff + kSrmOffs_Name;
        int dst = vram_upload_data_offset + kVramOffs[k];
        for (int i = 5; i >= 0; i--)
        {
            ushort t = (ushort)(BitConverter.ToUInt16(sram, nameOff) + 0x1800);
            WriteU16(dst, t);
            WriteU16(dst + 21 * 2, (ushort)(t + 0x10));
            dst += 2;
            nameOff += 2;
        }

        int health = sram[sramOff + kSrmOffs_Health] >> 3;
        dst = vram_upload_data_offset + kHealthVramOffs[k];
        int dst_org = dst;
        int row = 10;
        do
        {
            WriteU16(dst, GameHost.Menus.FileHeart(k, 0x520));   // port: the host's own colour
            dst += 2;
            if (--row == 0)
                dst = dst_org + 21 * 2;
        } while (--health != 0);
    }

    // ========== SelectFile_Func16 ==========
    private static void SelectFile_Func16()
    {
        byte[] kFaerieY = { 175, 191 };
        FileSelect_DrawFairy(0x1c, kFaerieY[selectfile_R16]);

        int k = selectfile_R16;
        if ((filtered_joypad_H & 0x2c) != 0)
        {
            k += (filtered_joypad_H & 0x24) != 0 ? 1 : -1;
            selectfile_R16 = (byte)(k & 1);
            sound_effect_2 = 0x20;
        }

        byte a = (byte)((filtered_joypad_L & 0xc0 | filtered_joypad_H) & 0xd0);
        if (a != 0)
        {
            sound_effect_1 = 0x2c;
            if (selectfile_R16 == 0)
            {
                sound_effect_2 = 0x22;
                sound_effect_1 = 0x0;
                int idx = subsubmodule_index;
                Set_selectfile_arr1(idx, 0);
                Array.Clear(ZeldaRtl.Env.sram, idx * 0x500, 0x500);
                Array.Clear(ZeldaRtl.Env.sram, idx * 0x500 + 0xf00, 0x500);
                ZeldaRtl.ZeldaWriteSram();
                GameHost.Events.OnFileErased(idx + 1);   // port: the mods' data of the file goes with it
                NameLanguages.Forget(idx);
            }
            ReturnToFileSelect();
            subsubmodule_index = 0;
        }
    }

    // ========== Module_NamePlayer_1 ==========
    private static void Module_NamePlayer_1()
    {
        int dst = SelectFile_Func1();
        WriteU16(dst, 0xffff);
        nmi_load_bg_from_vram = 1;
        submodule_index++;
    }

    // ========== Module_NamePlayer_2 ==========
    private static void Module_NamePlayer_2()
    {
        nmi_load_bg_from_vram = 5;
        submodule_index++;
        INIDISP_copy = 15;
        nmi_disable_core_updates = 0;
    }

    // ========== LoadFileSelectGraphics ==========
    private static void LoadFileSelectGraphics()
    {
        Decomp_spr(Ram.g_ram, 0x14000, 0x5e);
        Do3To4High_AtOffset(0x5000, Ram.g_ram, 0x14000);

        Decomp_spr(Ram.g_ram, 0x14000, 0x5f);
        Do3To4High_AtOffset(0x5400, Ram.g_ram, 0x14000);
        if (JapaneseText.On) { JapaneseText.LoadFileSelectGraphics_Font(); return; }   // Japan 1.0: 00:E557

        TransferFontToVRAM();

        Decomp_spr(Ram.g_ram, 0x14000, 0x6b);
        // memcpy(&g_zenv.vram[0x7800], &g_ram[0x14000], 0x300 * sizeof(uint16))
        for (int i = 0; i < 0x300; i++)
            ZeldaRtl.Env.vram[0x7800 + i] = BitConverter.ToUInt16(Ram.g_ram, 0x14000 + i * 2);
    }

    // Wrapper for Do3To4High with vram offset
    private static void Do3To4High_AtOffset(int vramWordOffset, byte[] decompSrc, int srcOffset)
    {
        Do3To4High(ZeldaRtl.Env.vram, vramWordOffset, decompSrc, srcOffset);
    }

    // ========== Intro_ValidateSram ==========
    public static void Intro_ValidateSram()
    {
        byte[] cart = ZeldaRtl.Env.sram;
        for (int i = 0; i < 3; i++)
        {
            int c = i * 0x500;
            if (!Intro_CheckCksum(cart, c))
            {
                if (Intro_CheckCksum(cart, c + 0xf00))
                {
                    Array.Copy(cart, c + 0xf00, cart, c, 0x500);
                }
                else
                {
                    Array.Clear(cart, c, 0x500);
                    Array.Clear(cart, c + 0xf00, 0x500);
                }
            }
        }
        Array.Clear(Ram.g_ram, 0xd00, 256 * 3);
    }

    // ========== Module01_FileSelect ==========
    public static void Module01_FileSelect()
    {
        BG3HOFS_copy2 = 0;
        BG3VOFS_copy2 = 0;
        if (Japanese.On) { Japanese.Module01_FileSelect(); return; }   // Japan 1.0: 0C:CC74
        switch (submodule_index)
        {
            case 0: Module_SelectFile_0(); break;
            case 1: FileSelect_ReInitSaveFlagsAndEraseTriforce(); break;
            case 2: Module_EraseFile_1(); break;
            case 3: FileSelect_TriggerStripesAndAdvance(); break;
            case 4: FileSelect_TriggerNameStripesAndAdvance(); break;
            case 5: FileSelect_Main(); break;
        }
    }

    // ========== Module_SelectFile_0 ==========
    private static void Module_SelectFile_0()
    {
        EnableForceBlank();
        is_nmi_thread_active = 0;
        nmi_flag_update_polyhedral = 0;
        selectfile_R16 = 0;
        music_control = 11;
        submodule_index++;
        overworld_palette_aux_or_main = 0x200;
        palette_main_indoors = 6;
        nmi_disable_core_updates = 6;
        Palette_Load_DungeonSet();
        Palette_Load_OWBG3();
        hud_palette = 0;
        Palette_Load_HUD();
        hud_cur_item = 0;
        misc_sprites_graphics_index = 1;
        main_tile_theme_index = 35;
        aux_tile_theme_index = 81;
        LoadDefaultGraphics();
        InitializeTilesets();
        // Set BG tilemap addresses for file select screen
        ZeldaRtl.PpuWrite(0x07, 0x13); // BG1SC
        ZeldaRtl.PpuWrite(0x08, 0x03); // BG2SC
        ZeldaRtl.PpuWrite(0x09, 0x63); // BG3SC
        LoadFileSelectGraphics();
        Intro_ValidateSram();
        NameLanguages.ToCurrent();   // port: names written with another version of the game, in this one's letters
        Overworld.DecompressEnemyDamageSubclasses();
    }

    // ========== FileSelect_ReInitSaveFlagsAndEraseTriforce ==========
    private static void FileSelect_ReInitSaveFlagsAndEraseTriforce()
    {
        // memset(selectfile_arr1, 0, 6) - 6 bytes = 3 uint16
        for (int i = 0; i < 3; i++)
            Set_selectfile_arr1(i, 0);
        FileSelect_EraseTriforce();
    }

    // ========== FileSelect_EraseTriforce ==========
    private static void FileSelect_EraseTriforce()
    {
        nmi_disable_core_updates = 128;
        EnableForceBlank();
        EraseTileMaps_triforce();
        Palette_LoadForFileSelect();
        flag_update_cgram_in_nmi++;
        submodule_index++;
    }

    // ========== Module_EraseFile_1 ==========
    private static void Module_EraseFile_1()
    {
        byte[] kGfx0 = VersionTables.Bytes("kSelectFile_Gfx0", new byte[] {
            0x10, 0x42,    0, 0x27, 0x89, 0x35, 0x8a, 0x35, 0x8b, 0x35, 0x8c, 0x35, 0x8b, 0x35, 0x8c, 0x35,
            0x8b, 0x35, 0x8c, 0x35, 0x8b, 0x35, 0x8c, 0x35, 0x8b, 0x35, 0x8c, 0x35, 0x8b, 0x35, 0x8c, 0x35,
            0x8b, 0x35, 0x8c, 0x35, 0x8b, 0x35, 0x8c, 0x35, 0x8a, 0x75, 0x89, 0x75, 0x10, 0x62,    0,    3,
            0x99, 0x35, 0x9a, 0x35, 0x10, 0x64, 0x40, 0x1e, 0x7f, 0x34, 0x10, 0x74,    0,    3, 0x9a, 0x75,
            0x99, 0x75, 0x10, 0x82,    0,    3, 0xa9, 0x35, 0xaa, 0x35, 0x10, 0x84, 0x40, 0x1e, 0x7f, 0x34,
            0x10, 0x94,    0,    3, 0xaa, 0x75, 0xa9, 0x75, 0x10, 0xa2,    0, 0x27, 0x9d, 0x35, 0xad, 0x35,
            0x9b, 0x35, 0x9c, 0x35, 0x9b, 0x35, 0x9c, 0x35, 0x9b, 0x35, 0x9c, 0x35, 0x9b, 0x35, 0x9c, 0x35,
            0x9b, 0x35, 0x9c, 0x35, 0x9b, 0x35, 0x9c, 0x35, 0x9b, 0x35, 0x9c, 0x35, 0x9b, 0x35, 0x9c, 0x35,
            0xad, 0x75, 0x9d, 0x75, 0x10, 0xc2,    0, 0x27, 0xab, 0x35, 0xac, 0x35, 0xab, 0x35, 0xac, 0x35,
            0xab, 0x35, 0xac, 0x35, 0xab, 0x35, 0xac, 0x35, 0xab, 0x35, 0xac, 0x35, 0xab, 0x35, 0xac, 0x35,
            0xab, 0x35, 0xac, 0x35, 0xab, 0x35, 0xac, 0x35, 0xab, 0x35, 0xac, 0x35, 0xab, 0x75, 0xac, 0x75,
            0x10, 0xe2,    0,    1, 0x83, 0x35, 0x10, 0xe3, 0x40, 0x32, 0x85, 0x35, 0x10, 0xfd,    0,    1,
            0x84, 0x35, 0x11,    2, 0xc0, 0x22, 0x86, 0x35, 0x11, 0x1d, 0xc0, 0x22, 0x96, 0x35, 0x13, 0x42,
               0,    1, 0x93, 0x35, 0x13, 0x43, 0x40, 0x32, 0x95, 0x35, 0x13, 0x5d,    0,    1, 0x94, 0x35,
        });

        int dst = SelectFile_Func1();
        Array.Copy(kGfx0, 0, Ram.g_ram, dst, kGfx0.Length);   // (224; another version's own: VersionTables)
        dst += kGfx0.Length;
        ushort t = 0x1103;
        for (int i = 17; i >= 0; i--)
        {
            WriteU16(dst, Swap16(t)); dst += 2;
            t += 0x20;
            WriteU16(dst, 0x3240); dst += 2;
            WriteU16(dst, 0x347f); dst += 2;
        }
        Ram.g_ram[dst] = 0xff;
        submodule_index++;
        nmi_load_bg_from_vram = 1;
    }

    // ========== FileSelect_TriggerStripesAndAdvance ==========
    private static void FileSelect_TriggerStripesAndAdvance()
    {
        selectfile_R16 = selectfile_var2;
        submodule_index++;
        nmi_load_bg_from_vram = 6;
    }

    // ========== FileSelect_TriggerNameStripesAndAdvance ==========
    private static void FileSelect_TriggerNameStripesAndAdvance()
    {
        byte[] kData = VersionTables.Bytes("kSelectFile_Func3_Data", new byte[] {
            0x61, 0x29,    0, 0x25, 0xe7, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0x61, 0x49,    0, 0x25, 0xf7, 0x18,
            0x91, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0x61, 0xa9,    0, 0x25, 0xe8, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0x61, 0xc9,
               0, 0x25, 0xf8, 0x18, 0x91, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0x62, 0x29,    0, 0x25, 0xe9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0x62, 0x49,    0, 0x25, 0xf9, 0x18, 0x91, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xff,
        });
        Array.Copy(kData, 0, Ram.g_ram, vram_upload_data_offset, kData.Length);
        INIDISP_copy = 0xf;
        nmi_disable_core_updates = 0;
        submodule_index++;
        nmi_load_bg_from_vram = 6;
    }

    // ========== FileSelect_Main ==========
    private static void FileSelect_Main()
    {
        // Port customisation: an "OPTIONS" entry under COPY / ERASE (one line higher), opening the HD options.
        bool custom = GameHost.PortAdditions;
        byte[] kFaerieY = custom ? new byte[] { 0x4a, 0x6a, 0x8a, 0x9f, 0xaf, 0xbf } : new byte[] { 0x4a, 0x6a, 0x8a, 0xaf, 0xbf };
        if (custom)
            OptionsMenu.DrawFileSelectEntries();
        if (selectfile_R16 >= kFaerieY.Length) selectfile_R16 = 0;

        byte[] cart = ZeldaRtl.Env.sram;

        if (selectfile_R16 < 3)
            selectfile_var2 = selectfile_R16;

        for (int k = 0; k < 3; k++)
        {
            if (BitConverter.ToUInt16(cart, k * 0x500 + 0x3E5) == 0x55AA)
            {
                Set_selectfile_arr1(k, 1);
                SelectFile_Func5_DrawOams(k);
                SelectFile_Func6_DrawOams2(k);
                SelectFile_Func17(k);
            }
        }

        FileSelect_DrawFairy(0x1c, kFaerieY[selectfile_R16]);
        nmi_load_bg_from_vram = 1;

        byte a = (byte)((filtered_joypad_L & 0xc0 | filtered_joypad_H) & 0xfc);
        if (selectfile_R16 < 3 && Get_selectfile_arr1(selectfile_R16) != 0)
            a = GameHost.Events.ChooseFileButtons(selectfile_R16 + 1, a);   // port: a file saved with other mods: the engine asks first
        if ((a & 0x2c) != 0)
        {
            if ((a & 8) != 0)
            {
                sound_effect_2 = 0x20;
                int r = selectfile_R16 - 1;
                if (r < 0) r = kFaerieY.Length - 1;
                selectfile_R16 = (byte)r;
            }
            else
            {
                sound_effect_2 = 0x20;
                int r = selectfile_R16 + 1;
                if (r == kFaerieY.Length) r = 0;
                selectfile_R16 = (byte)r;
            }
        }
        else if (a != 0)
        {
            sound_effect_1 = 0x2c;
            if (selectfile_R16 < 3)
            {
                selectfile_R17 = 0;
                if (Get_selectfile_arr1(selectfile_R16) == 0)
                {
                    main_module_index = 4;
                    submodule_index = 0;
                    subsubmodule_index = 0;
                }
                else
                {
                    music_control = 0xf1;
                    srm_var1 = (ushort)(selectfile_R16 * 2 + 2);
                    BitConverter.GetBytes((ushort)(selectfile_R16 * 0x500)).CopyTo(Ram.g_ram, 0);
                    CopySaveToWRAM();
                }
            }
            else if (custom && selectfile_R16 == 5)
            {
                GameHost.Services.OpenOptions();   // over the paused file select
            }
            else if ((Get_selectfile_arr1(0) | Get_selectfile_arr1(1) | Get_selectfile_arr1(2)) != 0)
            {
                main_module_index = (byte)(selectfile_R16 == 3 ? 2 : 3);
                selectfile_R16 = 0;
                submodule_index = 0;
                subsubmodule_index = 0;
            }
            else
            {
                sound_effect_1 = 0x3c;
            }
        }
    }

    // ========== Module02_CopyFile ==========
    public static void Module02_CopyFile()
    {
        if (Japanese.On) { Japanese.Module02_CopyFile(); return; }   // Japan 1.0: 0C:CF4A
        selectfile_var2 = 0;
        switch (submodule_index)
        {
            case 0: FileSelect_EraseTriforce(); break;
            case 1: Module_EraseFile_1(); break;
            case 2: Module_CopyFile_2(); break;
            case 3: CopyFile_ChooseSelection(); break;
            case 4: CopyFile_ChooseTarget(); break;
            case 5: CopyFile_ConfirmSelection(); break;
        }
    }

    // ========== Module_CopyFile_2 ==========
    private static void Module_CopyFile_2()
    {
        nmi_load_bg_from_vram = 7;
        submodule_index++;
        INIDISP_copy = 0xf;
        nmi_disable_core_updates = 0;
        int i = 0;
        for (; Get_selectfile_arr1(i) == 0; i++) { }
        selectfile_R16 = (byte)i;
    }

    // ========== CopyFile_ChooseSelection ==========
    private static void CopyFile_ChooseSelection()
    {
        CopyFile_SelectionAndBlinker();
        if (submodule_index == 3 && (frame_counter & 0x30) == 0)
            FilePicker_DeleteHeaderStripe();
        nmi_load_bg_from_vram = 1;
    }

    // ========== CopyFile_ChooseTarget ==========
    private static void CopyFile_ChooseTarget()
    {
        CopyFile_TargetSelectionAndBlink();
        if (submodule_index == 4 && (frame_counter & 0x30) == 0)
            FilePicker_DeleteHeaderStripe();
        nmi_load_bg_from_vram = 1;
    }

    // ========== CopyFile_ConfirmSelection ==========
    private static void CopyFile_ConfirmSelection()
    {
        CopyFile_HandleConfirmation();
        nmi_load_bg_from_vram = 1;
    }

    // ========== FilePicker_DeleteHeaderStripe ==========
    private static void FilePicker_DeleteHeaderStripe()
    {
        ushort[] kDst = { 4, 0x1e };
        for (int j = 1; j >= 0; j--)
        {
            int dst = vram_upload_data_offset + kDst[j];
            for (int i = 0; i != 11; i++)
                WriteU16(dst + i * 2, 0xa9);
        }
    }

    // ========== CopyFile_SelectionAndBlinker ==========
    // The C tables have 4 entries; selectfile_R16 can wrap past 3 in CopyFile_SelectionAndBlinker (uint8 k), and the
    // C then reads past them: entries 4+ are the bytes that follow each table in the reference build
    // (tools/scripts/ref_oob_bytes.py).
    private static readonly byte[] kCopyFile_SelectionAndBlinker_FaerieX = {
        0x24, 0x24, 0x24, 0x1c, 0x57, 0x6f, 0x87, 0xbf, 0x00, 0x00, 0x00, 0x00, 0x61, 0x51, 0x00, 0x15,
        0x85, 0x18, 0x23, 0x18, 0x0e, 0x18, 0xa9, 0x18, 0x26, 0x18, 0x07, 0x18, 0xaf, 0x18, 0x02, 0x18,
        0x07, 0x18, 0x6f, 0x18, 0x86, 0x18, 0x61, 0x71, 0x00, 0x15, 0x95, 0x18, 0x33, 0x18, 0x1e, 0x18,
        0xb9, 0x18, 0x36, 0x18, 0x17, 0x18, 0xbf, 0x18, 0x12, 0x18, 0x17, 0x18, 0x7f, 0x18, 0x96, 0x18,
        0x61, 0xb4, 0x00, 0x0f, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
        0xa9, 0x18, 0xa9, 0x18, 0x61, 0xd4, 0x00, 0x0f, 0xa9, 0x18, 0x91, 0x18, 0xa9, 0x18, 0xa9, 0x18,
        0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0x62, 0x14, 0x00, 0x0f, 0xa9, 0x18, 0xa9, 0x18,
        0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0x62, 0x34, 0x00, 0x0f,
        0xa9, 0x18, 0x91, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
        0xff, 0x00, 0x00, 0x00, 0x61, 0xb4, 0x40, 0x0e, 0xa9, 0x00, 0x61, 0xd4, 0x40, 0x0e, 0xa9, 0x00,
        0x62, 0xc6, 0x00, 0x0d, 0x02, 0x18, 0x0e, 0x18, 0x0f, 0x18, 0x28, 0x18, 0xa9, 0x18, 0x0e, 0x18,
        0x0a, 0x18, 0x62, 0xe6, 0x00, 0x0d, 0x12, 0x18, 0x1e, 0x18, 0x1f, 0x18, 0x38, 0x18, 0xa9, 0x18,
        0x1e, 0x18, 0x1a, 0x18, 0xff, 0x00, 0x00, 0x00, 0x8c, 0x8c, 0x1c, 0x00, 0x67, 0x7f, 0xbf, 0x00,
        0x38, 0x00, 0x60, 0x00, 0xe7, 0x18, 0xe8, 0x18, 0xe9, 0x18, 0x00, 0x00, 0xaf, 0xbf, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x61, 0xa7, 0x00, 0x25,
        0xe7, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
    };
    private static readonly byte[] kCopyFile_SelectionAndBlinker_FaerieY = {
        0x57, 0x6f, 0x87, 0xbf, 0x00, 0x00, 0x00, 0x00, 0x61, 0x51, 0x00, 0x15, 0x85, 0x18, 0x23, 0x18,
        0x0e, 0x18, 0xa9, 0x18, 0x26, 0x18, 0x07, 0x18, 0xaf, 0x18, 0x02, 0x18, 0x07, 0x18, 0x6f, 0x18,
        0x86, 0x18, 0x61, 0x71, 0x00, 0x15, 0x95, 0x18, 0x33, 0x18, 0x1e, 0x18, 0xb9, 0x18, 0x36, 0x18,
        0x17, 0x18, 0xbf, 0x18, 0x12, 0x18, 0x17, 0x18, 0x7f, 0x18, 0x96, 0x18, 0x61, 0xb4, 0x00, 0x0f,
        0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
        0x61, 0xd4, 0x00, 0x0f, 0xa9, 0x18, 0x91, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
        0xa9, 0x18, 0xa9, 0x18, 0x62, 0x14, 0x00, 0x0f, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
        0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0x62, 0x34, 0x00, 0x0f, 0xa9, 0x18, 0x91, 0x18,
        0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xff, 0x00, 0x00, 0x00,
        0x61, 0xb4, 0x40, 0x0e, 0xa9, 0x00, 0x61, 0xd4, 0x40, 0x0e, 0xa9, 0x00, 0x62, 0xc6, 0x00, 0x0d,
        0x02, 0x18, 0x0e, 0x18, 0x0f, 0x18, 0x28, 0x18, 0xa9, 0x18, 0x0e, 0x18, 0x0a, 0x18, 0x62, 0xe6,
        0x00, 0x0d, 0x12, 0x18, 0x1e, 0x18, 0x1f, 0x18, 0x38, 0x18, 0xa9, 0x18, 0x1e, 0x18, 0x1a, 0x18,
        0xff, 0x00, 0x00, 0x00, 0x8c, 0x8c, 0x1c, 0x00, 0x67, 0x7f, 0xbf, 0x00, 0x38, 0x00, 0x60, 0x00,
        0xe7, 0x18, 0xe8, 0x18, 0xe9, 0x18, 0x00, 0x00, 0xaf, 0xbf, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x61, 0xa7, 0x00, 0x25, 0xe7, 0x18, 0xa9, 0x18,
        0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
    };

    private static void CopyFile_SelectionAndBlinker()
    {
        byte[] kTab = VersionTables.Bytes("kCopyFile_SelectionAndBlinker_Tab", new byte[] {
            0x61,    4,    0, 0x15, 0x85, 0x18, 0x26, 0x18,    7, 0x18, 0xaf, 0x18,    2, 0x18,    7, 0x18,
            0x6f, 0x18, 0x86, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0x61, 0x24,    0, 0x15, 0x95, 0x18,
            0x36, 0x18, 0x17, 0x18, 0xbf, 0x18, 0x12, 0x18, 0x17, 0x18, 0x7f, 0x18, 0x96, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0x61, 0x67,    0,  0xf, 0xe7, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0x61, 0x87,    0,  0xf, 0xf7, 0x18, 0x91, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0x61, 0xc7,    0,  0xf,
            0xe8, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0x61, 0xe7,    0,  0xf, 0xf8, 0x18, 0x91, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0x62, 0x27,    0,  0xf, 0xe9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0x62, 0x47,    0,  0xf, 0xf9, 0x18, 0x91, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xff,
        });
        byte[] kTab1 = VersionTables.Bytes("kCopyFile_SelectionAndBlinker_Tab1", new byte[] {
            0x61, 0x67, 0x40,  0xe, 0xa9,    0, 0x61, 0x87, 0x40,  0xe, 0xa9,    0, 0x61, 0xc7, 0x40,  0xe,
            0xa9,    0, 0x61, 0xe7, 0x40,  0xe, 0xa9,    0, 0x11, 0x30,    0,    1, 0x83, 0x35, 0x11, 0x31,
            0x40, 0x14, 0x85, 0x35, 0x11, 0x3c,    0,    1, 0x84, 0x35, 0x11, 0x50, 0xc0,  0xe, 0x86, 0x35,
            0x11, 0x5c, 0xc0,  0xe, 0x96, 0x35, 0x12, 0x50,    0,    1, 0x93, 0x35, 0x12, 0x51, 0x40, 0x14,
            0x95, 0x35, 0x12, 0x5c,    0,    1, 0x94, 0x35, 0xff,
        });
        ushort[] kDst = { 0x3c, 0x64, 0x8c };

        vram_upload_offset = 0xac;
        Array.Copy(kTab, 0, Ram.g_ram, vram_upload_data_offset, kTab.Length);

        for (int k = 0; k != 3; k++)
        {
            if ((Get_selectfile_arr1(k) & 1) != 0)
            {
                byte[] sram = ZeldaRtl.Env.sram;
                int nameOff = 0x500 * k + kSrmOffs_Name;
                int dst = vram_upload_data_offset + kDst[k];
                for (int i = 0; i != 6; i++)
                {
                    ushort t = (ushort)(BitConverter.ToUInt16(sram, nameOff) + 0x1800);
                    WriteU16(dst, t);
                    WriteU16(dst + 10 * 2, (ushort)(t + 0x10));
                    dst += 2;
                    nameOff += 2;
                }
            }
        }

        FileSelect_DrawFairy(VersionTables.BytesPrefix("kCopyFile_SelectionAndBlinker_FaerieX", kCopyFile_SelectionAndBlinker_FaerieX)[selectfile_R16], kCopyFile_SelectionAndBlinker_FaerieY[selectfile_R16]);

        byte a = (byte)((filtered_joypad_L & 0xc0 | filtered_joypad_H) & 0xfc);
        if ((a & 0x2c) != 0)
        {
            byte k = selectfile_R16;
            if ((a & 8) != 0)
            {
                // C: uint8 k; if (--k < 0) { k = 3; break; } never holds: k wraps to 255 and the search goes on
                // through selectfile_arr1[255], [254]... (WRAM past the three files) until a non-zero word.
                do
                {
                    k--;
                } while (Get_selectfile_arr1(k) == 0);
            }
            else
            {
                do
                {
                    k++;
                    if (k >= 4) k = 0;
                } while (k != 3 && Get_selectfile_arr1(k) == 0);
            }
            selectfile_R16 = (byte)k;
            sound_effect_2 = 0x20;
        }
        else if (a != 0)
        {
            sound_effect_1 = 0x2c;
            if (selectfile_R16 == 3)
            {
                ReturnToFileSelect();
                return;
            }
            selectfile_R20 = (ushort)(selectfile_R16 * 2);
            Array.Copy(kTab1, 0, Ram.g_ram, vram_upload_data_offset + 26 * 2, kTab1.Length);
            if (selectfile_R16 != 2)
            {
                int dst = vram_upload_data_offset + selectfile_R16 * 6 * 2;
                WriteU16(dst + 26 * 2, 0x2762);
                WriteU16(dst + 29 * 2, 0x4762);
            }
            submodule_index++;
            selectfile_R16 = 0;
        }
    }

    // ========== ReturnToFileSelect ==========
    private static void ReturnToFileSelect()
    {
        main_module_index = 1;
        submodule_index = 1;
        subsubmodule_index = 0;
        selectfile_R16 = 0;
    }

    // ========== CopyFile_TargetSelectionAndBlink ==========
    private static void CopyFile_TargetSelectionAndBlink()
    {
        // Build selectfile_arr2 with target slots
        {
            int k = 1, t = 4;
            do
            {
                if (t != selectfile_R20)
                    Set_selectfile_arr2(k--, (byte)t);
            } while ((t -= 2) >= 0);
        }

        byte[] kTab0 = VersionTables.Bytes("kCopyFile_TargetSelectionAndBlink_Tab0", new byte[] {
            0x61, 0x51,    0, 0x15, 0x85, 0x18, 0x23, 0x18,  0xe, 0x18, 0xa9, 0x18, 0x26, 0x18,    7, 0x18,
            0xaf, 0x18,    2, 0x18,    7, 0x18, 0x6f, 0x18, 0x86, 0x18, 0x61, 0x71,    0, 0x15, 0x95, 0x18,
            0x33, 0x18, 0x1e, 0x18, 0xb9, 0x18, 0x36, 0x18, 0x17, 0x18, 0xbf, 0x18, 0x12, 0x18, 0x17, 0x18,
            0x7f, 0x18, 0x96, 0x18, 0x61, 0xb4,    0,  0xf, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0x61, 0xd4,    0,  0xf, 0xa9, 0x18, 0x91, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0x62, 0x14,    0,  0xf,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0x62, 0x34,    0,  0xf, 0xa9, 0x18, 0x91, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xff,
        });
        byte[] kTab2 = VersionTables.Bytes("kCopyFile_TargetSelectionAndBlink_Tab2", new byte[] {
            0x61, 0xb4, 0x40,  0xe, 0xa9,    0, 0x61, 0xd4, 0x40,  0xe, 0xa9,    0, 0x62, 0xc6,    0,  0xd,
               2, 0x18,  0xe, 0x18,  0xf, 0x18, 0x28, 0x18, 0xa9, 0x18,  0xe, 0x18,  0xa, 0x18, 0x62, 0xe6,
               0,  0xd, 0x12, 0x18, 0x1e, 0x18, 0x1f, 0x18, 0x38, 0x18, 0xa9, 0x18, 0x1e, 0x18, 0x1a, 0x18,
            0xff,
        });
        byte[] kFaerieX = VersionTables.Bytes("kCopyFile_TargetSelectionAndBlink_FaerieX", new byte[] { 0x8c, 0x8c, 0x1c });
        byte[] kFaerieY = { 0x67, 0x7f, 0xbf };
        // C: 2 entries; with the phantom source file of CopyFile_SelectionAndBlinker (selectfile_R20 not 0/2/4) the loop
        // reaches kDst[2], the next bytes of the reference build: Tab1[0] (tools/scripts/ref_oob_bytes.py).
        ushort[] kDst = { 0x38, 0x60, 0x18e7 };
        ushort[] kTab1 = { 0x18e7, 0x18e8, 0x18e9 };

        Array.Copy(kTab0, 0, Ram.g_ram, vram_upload_data_offset, kTab0.Length);

        for (int k = 0, j = 0; k != 3; k++)
        {
            if (k * 2 == selectfile_R20)
                continue;

            int dst = vram_upload_data_offset + kDst[j++] / 2 * 2;   // C: vram_upload_data + kDst[j] / 2 (uint16 *)
            ushort t = kTab1[k];
            WriteU16(dst, t);
            WriteU16(dst + 10 * 2, (ushort)(t + 0x10));
            dst += 2 * 2; // skip 2 entries (dst += 2 in C means 2 uint16)
            if (Get_selectfile_arr1(k) != 0)
            {
                byte[] sram = ZeldaRtl.Env.sram;
                int nameOff = 0x500 * k + kSrmOffs_Name;
                for (int i = 0; i != 6; i++)
                {
                    ushort nt = (ushort)(BitConverter.ToUInt16(sram, nameOff) + 0x1800);
                    WriteU16(dst, nt);
                    WriteU16(dst + 10 * 2, (ushort)(nt + 0x10));
                    dst += 2;
                    nameOff += 2;
                }
            }
        }

        vram_upload_offset = 132;

        FileSelect_DrawFairy(kFaerieX[selectfile_R16], kFaerieY[selectfile_R16]);

        byte a = (byte)((filtered_joypad_L & 0xc0 | filtered_joypad_H) & 0xfc);
        if ((a & 0x2c) != 0)
        {
            int k = selectfile_R16;
            if ((a & 8) != 0)
            {
                k--;
                if (k < 0) k = 2;
            }
            else
            {
                k++;
                if (k >= 3) k = 0;
            }
            selectfile_R16 = (byte)k;
            sound_effect_2 = 0x20;
        }
        else if (a != 0)
        {
            sound_effect_1 = 0x2c;
            if (selectfile_R16 == 2)
            {
                ReturnToFileSelect();
                selectfile_R16 = 0;
                return;
            }
            selectfile_R18 = Get_selectfile_arr2(selectfile_R16);
            Array.Copy(kTab2, 0, Ram.g_ram, vram_upload_data_offset + 26 * 2, kTab2.Length);
            if (selectfile_R16 == 0)
            {
                int dst = vram_upload_data_offset;
                WriteU16(dst + 26 * 2, 0x1462);
                WriteU16(dst + 29 * 2, 0x3462);
            }
            submodule_index++;
            selectfile_R16 = 0;
        }
    }

    // ========== CopyFile_HandleConfirmation ==========
    private static void CopyFile_HandleConfirmation()
    {
        byte[] kFaerieY = { 0xaf, 0xbf };
        FileSelect_DrawFairy(0x1c, kFaerieY[selectfile_R16]);

        byte a = (byte)((filtered_joypad_L & 0xc0 | filtered_joypad_H) & 0xfc);
        if ((a & 0x2c) != 0)
        {
            sound_effect_2 = 0x20;
            if ((a & 0x24) != 0)
            {
                int r = selectfile_R16 + 1;
                if (r >= 2) r = 0;
                selectfile_R16 = (byte)r;
            }
            else
            {
                int r = selectfile_R16 - 1;
                if (r < 0) r = 1;
                selectfile_R16 = (byte)r;
            }
        }
        else if (a != 0)
        {
            sound_effect_1 = 0x2c;
            if (selectfile_R16 == 0)
            {
                CopyFileData(selectfile_R20 >> 1, selectfile_R18 >> 1);
            }
            ReturnToFileSelect();
            selectfile_R16 = 0;
        }
    }

    // The phantom source file (see CopyFile_SelectionAndBlinker) makes the C read past its 8 KB SRAM buffer
    // (heap memory: not reproducible). Out-of-range bytes are read mirrored, like a cartridge's SRAM.
    private static void CopyFileData(int srcSlot, int dstSlot)
    {
        byte[] sram = ZeldaRtl.Env.sram;
        if (srcSlot <= 2)
            Array.Copy(sram, srcSlot * 0x500, sram, dstSlot * 0x500, 0x500);
        else
            for (int i = 0; i != 0x500; i++)
                sram[dstSlot * 0x500 + i] = sram[(srcSlot * 0x500 + i) & 0x1fff];
        Set_selectfile_arr1(dstSlot, 1);
        ZeldaRtl.ZeldaWriteSram();
        if (srcSlot <= 2)
        {
            GameHost.Events.OnFileCopied(srcSlot + 1, dstSlot + 1);   // port: the mods' data of the file goes with it
            NameLanguages.Copy(srcSlot, dstSlot);
        }
        else   // port: a file from nowhere, nothing goes with it
        {
            GameHost.Events.OnFileErased(dstSlot + 1);
            NameLanguages.Forget(dstSlot);
        }
    }

    // ========== Module03_KILLFile ==========
    public static void Module03_KILLFile()
    {
        if (Japanese.On) { Japanese.Module03_KILLFile(); return; }   // Japan 1.0: 0C:D35F
        switch (submodule_index)
        {
            case 0: FileSelect_EraseTriforce(); break;
            case 1: Module_EraseFile_1(); break;
            case 2: KILLFile_SetUp(); break;
            case 3: KILLFile_HandleSelection(); break;
            case 4: KILLFile_HandleConfirmation(); break;
        }
    }

    // ========== KILLFile_SetUp ==========
    private static void KILLFile_SetUp()
    {
        nmi_load_bg_from_vram = 8;
        submodule_index++;
        INIDISP_copy = 0xf;
        nmi_disable_core_updates = 0;
        int i = 0;
        for (; Get_selectfile_arr1(i) == 0; i++) { }
        selectfile_R16 = (byte)i;
    }

    // ========== KILLFile_HandleSelection ==========
    private static void KILLFile_HandleSelection()
    {
        if (selectfile_R16 < 3)
            selectfile_var2 = selectfile_R16;
        KILLFile_ChooseTarget();
        nmi_load_bg_from_vram = 1;
    }

    // ========== KILLFile_HandleConfirmation ==========
    private static void KILLFile_HandleConfirmation()
    {
        SelectFile_Func16();
        nmi_load_bg_from_vram = 1;
    }

    // ========== KILLFile_ChooseTarget ==========
    private static void KILLFile_ChooseTarget()
    {
        byte[] kTab = VersionTables.Bytes("kKILLFile_ChooseTarget_Tab", new byte[] {
            0x61, 0xa7,    0, 0x25, 0xe7, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0x61, 0xc7,    0, 0x25, 0xf7, 0x18,
            0x91, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0x62,    7,    0, 0x25, 0xe8, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0x62, 0x27,
               0, 0x25, 0xf8, 0x18, 0x91, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0x62, 0x67,    0, 0x25, 0xe9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0x62, 0x87,    0, 0x25, 0xf9, 0x18, 0x91, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18,
            0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xa9, 0x18, 0xff,
        });
        byte[] kTab2 = VersionTables.Bytes("kKILLFile_ChooseTarget_Tab2", new byte[] {
            0x61, 0xa7, 0x40, 0x24, 0xa9,    0, 0x61, 0xc7, 0x40, 0x24, 0xa9,    0, 0x62,    7, 0x40, 0x24,
            0xa9,    0, 0x62, 0x27, 0x40, 0x24, 0xa9,    0, 0x62, 0xc6,    0, 0x21,    4, 0x18, 0x21, 0x18,
               0, 0x18, 0x22, 0x18,    4, 0x18, 0xa9, 0x18, 0x23, 0x18,    7, 0x18, 0xaf, 0x18, 0x22, 0x18,
            0xa9, 0x18,  0xf, 0x18,  0xb, 0x18,    0, 0x18, 0x28, 0x18,    4, 0x18, 0x21, 0x18, 0x62, 0xe6,
               0, 0x21, 0x14, 0x18, 0x31, 0x18, 0x10, 0x18, 0x32, 0x18, 0x14, 0x18, 0xa9, 0x18, 0x33, 0x18,
            0x17, 0x18, 0xbf, 0x18, 0x32, 0x18, 0xa9, 0x18, 0x1f, 0x18, 0x1b, 0x18, 0x10, 0x18, 0x38, 0x18,
            0x14, 0x18, 0x31, 0x18, 0xff,
        });
        byte[] kFaerieX = { 36, 36, 36, 28 };
        byte[] kFaerieY = { 103, 127, 151, 191 };

        Array.Copy(kTab, 0, Ram.g_ram, vram_upload_data_offset, kTab.Length);
        for (int k = 0; k < 3; k++)
        {
            if (Get_selectfile_arr1(k) != 0)
                SelectFile_Func17(k);
        }

        FileSelect_DrawFairy(kFaerieX[selectfile_R16], kFaerieY[selectfile_R16]);

        int kk = selectfile_R16;
        if ((filtered_joypad_H & 0x2c) != 0)
        {
            if ((filtered_joypad_H & 0x24) == 0)
            {
                do
                {
                    kk--;
                    if (kk < 0) { kk = 3; break; }
                } while (Get_selectfile_arr1(kk) == 0);
            }
            else
            {
                do
                {
                    kk++;
                    if (kk >= 4) kk = 0;
                } while (kk != 3 && Get_selectfile_arr1(kk) == 0);
            }
            sound_effect_2 = 0x20;
        }
        selectfile_R16 = (byte)kk;

        byte a = (byte)((filtered_joypad_L & 0xc0 | filtered_joypad_H) & 0xd0);
        if (a != 0)
        {
            sound_effect_1 = 0x2c;
            if (kk == 3)
            {
                ReturnToFileSelect();
                return;
            }

            Array.Copy(kTab2, 0, Ram.g_ram, vram_upload_data_offset, kTab2.Length);
            submodule_index++;
            if (selectfile_R16 != 2)
            {
                int dst = vram_upload_data_offset + selectfile_R16 * 6 * 2;
                WriteU16(dst, 0x6762);
                WriteU16(dst + 3 * 2, 0x8762);
            }
            subsubmodule_index = selectfile_R16;
            selectfile_R16 = 0;
        }
    }

    // ========== FileSelect_DrawFairy ==========
    internal static void FileSelect_DrawFairy(int x, int y)
    {
        byte chr = (byte)(((frame_counter & 8) != 0) ? 0xaa : 0xa8);
        SetOam(0, x, y, chr, 0x7e, 2);
    }

    // ========== Module04_NameFile ==========
    public static void Module04_NameFile()
    {
        if (Japanese.On) { Japanese.Module04_NameFile(); return; }   // Japan 1.0: 0C:D755
        switch (submodule_index)
        {
            case 0: NameFile_EraseSave(); break;
            case 1: Module_NamePlayer_1(); break;
            case 2: Module_NamePlayer_2(); break;
            case 3: NameFile_DoTheNaming(); break;
        }
    }

    // ========== NameFile_EraseSave ==========
    private static void NameFile_EraseSave()
    {
        FileSelect_EraseTriforce();
        irq_flag = 1;
        selectfile_var3 = 0;
        selectfile_var4 = 0;
        selectfile_var5 = 0;
        Set_selectfile_arr2(0, 0);
        selectfile_var6 = 0;
        selectfile_var7 = 0x83;
        selectfile_var8 = 0x1f0;
        BG3HOFS_copy2 = 0;
        int offs = selectfile_R16 * 0x500;
        attract_legend_ctr = (ushort)offs;
        Array.Clear(ZeldaRtl.Env.sram, offs, 0x500);
        int nameBase = offs + kSrmOffs_Name;
        for (int i = 0; i < 6; i++)
            BitConverter.GetBytes((ushort)0xa9).CopyTo(ZeldaRtl.Env.sram, nameBase + i * 2);
    }

    // ========== NameFile_DoTheNaming ==========
    private static void NameFile_DoTheNaming()
    {
        // kTab0, kTab1, kTab2, kTab3 and kX: read in the ROM's bank (NameFileRom), with the ROM's index widths
        var at = NameFileRom.Usa;
        byte[] rom = at.Bytes;

        bool pal = GameCode.Has(CodeDifference.PalNameScreen);

        // X-scrolling loop
        for (;;)
        {
            if (pal)
                flag_update_cgram_in_nmi++;   // (at its start, where the loop comes back)
            int j = selectfile_var9;
            if (j == 0)
            {
                NameFile_CheckForScrollInputX();
                break;
            }
            if (j != 0x31)
                selectfile_var9 = (byte)(selectfile_var9 + 4);
            j--;
            if (at.Word(at.ColumnX + (byte)(selectfile_var3 << 1)) == selectfile_var8)
            {
                // the PAL code: on while the same direction is held
                bool held = pal ? ((selectfile_var10 + 1) & joypad1H_last) != 0 : (joypad1H_last & 3) != 0;
                selectfile_var9 = (byte)(held ? 0x30 : 0);
                NameFile_CheckForScrollInputX();
                continue;
            }
            if (selectfile_var10 == 0)
                j += 2;
            // kTab1's word at byte offset j
            int x = (ushort)((selectfile_var8 + at.Word(at.ScrollStep + (byte)j)) & 0x1ff);
            if (pal && ((byte)j == 0x30 || (byte)j == 0x32))
                x &= 0x1fc;   // the PAL code: its last steps kept on 4 pixels
            selectfile_var8 = (ushort)x;
            break;
        }

        // Y-scrolling loop
        for (;;)
        {
            if (selectfile_var11 == 0)
            {
                NameFile_CheckForScrollInputY();
                break;
            }
            byte rowY = rom[at.RowY + selectfile_var5];
            int diff = (byte)(selectfile_var7 - rowY);
            if (diff != 0)
            {
                bool neg = Sign8((byte)(selectfile_var7 - rowY));
                selectfile_var7 = (byte)(selectfile_var7 + (neg ? 2 : -2));
                if (pal)
                    NameFile_StopBarAtGrid();
                break;
            }
            selectfile_var11 = 0;
            NameFile_CheckForScrollInputY();
        }

        // Draw cursor row
        for (int i = 0; i != 26; i++)
            SetOam(i, 0x18 + i * 8, selectfile_var7, 0x2e, 0x3c, 0);
        SetOam(26, rom[at.HeartX + selectfile_var4], 0x58, 0x29, 0xc, 0);

        if (selectfile_var9 != 0 || selectfile_var11 != 0)
            return;

        if ((filtered_joypad_H & 0x10) == 0)
        {
            if ((filtered_joypad_H & 0xc0) == 0 && (filtered_joypad_L & 0xc0) == 0)
                return;

            sound_effect_1 = 0x2b;
            // port: the codes of the grid's arrows and END, and whether a letter is kept as its tile itself (the PAL
            // versions) or made into it (the USA's): a version's own (VersionTables)
            byte[] kCodes = VersionTables.Bytes("kNamePlayer_Codes", new byte[] { 0x5a, 0x44, 0x6f, 0 });
            byte t = rom[NameFileRom.Grid + (byte)(at.Word(at.RowStart + selectfile_var5 * 2) + selectfile_var3)];
            if (t == kCodes[0])
            {
                if (selectfile_var4 == 0)
                    selectfile_var4 = 5;
                else
                    selectfile_var4--;
                return;
            }
            else if (t == kCodes[1])
            {
                selectfile_var4++;
                if (selectfile_var4 == 6)
                    selectfile_var4 = 0;
                return;
            }
            else if (t != kCodes[2])
            {
                int p = selectfile_var4 * 2 + attract_legend_ctr;
                ushort chr = kCodes[3] != 0 ? t : (ushort)((t & 0xfff0) * 2 + (t & 0xf));
                BitConverter.GetBytes(chr).CopyTo(ZeldaRtl.Env.sram, p + kSrmOffs_Name);
                NameFile_DrawSelectedCharacter(selectfile_var4, chr);
                selectfile_var4++;
                if (selectfile_var4 == 6)
                    selectfile_var4 = 0;
                return;
            }
        }

        // Confirm name - check that at least one char is not blank
        int ci = 0;
        for (;;)
        {
            ushort ca = BitConverter.ToUInt16(ZeldaRtl.Env.sram, ci * 2 + attract_legend_ctr + kSrmOffs_Name);
            if (ca != 0xa9)
                break;
            if (++ci == 6)
            {
                sound_effect_1 = 0x3c;
                return;
            }
        }

        srm_var1 = (ushort)(selectfile_R16 * 2 + 2);
        byte[] sramSlot = ZeldaRtl.Env.sram;
        int slotOff = selectfile_R16 * 0x500;
        BitConverter.GetBytes((ushort)0x55aa).CopyTo(sramSlot, slotOff + 0x3e5);
        BitConverter.GetBytes((ushort)0xf000).CopyTo(sramSlot, slotOff + 0x20c);
        BitConverter.GetBytes((ushort)0xf000).CopyTo(sramSlot, slotOff + 0x20e);
        BitConverter.GetBytes((ushort)0xffff).CopyTo(sramSlot, slotOff + kSrmOffs_DiedCounter);

        Array.Copy(kSramInit, 0, sramSlot, slotOff + 0x340, 60);
        GameHost.Story.NewFileMade(sramSlot, slotOff);   // port: a new file's start (the editor's database, mods)
        Intro_FixCksum(sramSlot, slotOff);
        ZeldaRtl.ZeldaWriteSram();
        NameLanguages.Written(selectfile_R16);   // port: the version of the game its name is written with
        ReturnToFileSelect();
        irq_flag = 0xff;
        sound_effect_1 = 0x2c;
    }

    // The C's kSramInit: a new file's items and abilities ($340-$37B)
    private static readonly byte[] kSramInit = {
        0, 0, 0, 0, 0, 0, 0, 0, 0,    0, 0, 0,    0,    0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0,    0, 0, 0,    0,    0, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0,    0, 0, 0, 0x18, 0x18, 0, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0xf8, 0, 0,
    };

    /// <summary>CodeDifference.PalNameScreen: the bar stops at the grid's first and last rows.</summary>
    private static void NameFile_StopBarAtGrid()
    {
        if (Sign8((byte)(selectfile_var7 - 0x83)))
        {
            selectfile_var5 = 0;
            selectfile_var7 = VersionTables.Byte("kNameFile_BarTop", 0x83);
        }
        else if (selectfile_var7 >= 0xb4)
        {
            selectfile_var5 = 3;
            selectfile_var7 = 0xb3;
        }
        else
            return;
        selectfile_var11 = 0;
    }

    // ========== NameFile_CheckForScrollInputX ==========
    private static void NameFile_CheckForScrollInputX()
    {
        // the C's kAdd, kCmp and kSet, words in the ROM's bank (NameFileRom): left and right held together (index 2)
        // read past each one into the next, as the ROM does

        if ((joypad1H_last & 3) != 0)
        {
            int k = (joypad1H_last & 3) - 1;
            selectfile_var10 = (byte)k;
            selectfile_var9++;
            var at = NameFileRom.Usa;
            int t = (ushort)(selectfile_var3 + at.Word(at.ScrollX + k * 2));   // (16-bit, its low byte kept)
            if (t == at.Word(at.ScrollX + 4 + k * 2))
                t = at.Word(at.ScrollX + 8 + k * 2);
            selectfile_var3 = (byte)t;
        }
    }

    // ========== NameFile_CheckForScrollInputY ==========
    private static void NameFile_CheckForScrollInputY()
    {
        // the C's kAdd, kCmp and kSet, bytes in the ROM's bank (NameFileRom, read from index 1, overlapping): up and
        // down held together (index 3) read past them, as the ROM does
        var at = NameFileRom.Usa;
        byte[] rom = at.Bytes;

        byte a = (byte)(joypad1H_last & 0xc);
        if (a != 0)
        {
            if ((a * 2 | selectfile_var5) == 0x10 || (a * 4 | selectfile_var5) == 0x13)
            {
                Set_selectfile_arr2(1, a);
                return;
            }
            int aShift = a >> 2;
            byte t = (byte)(selectfile_var5 + rom[at.ScrollY + aShift]);
            if (t == rom[at.ScrollY + 2 + aShift])
                t = rom[at.ScrollY + 4 + aShift];
            selectfile_var5 = t;
            selectfile_var11++;
            Set_selectfile_arr2(1, (byte)aShift);
        }
        else
        {
            Set_selectfile_arr2(0, 0);
        }
    }

    // ========== NameFile_DrawSelectedCharacter ==========
    private static void NameFile_DrawSelectedCharacter(int k, ushort chr)
    {
        ushort[] kCharTab = { 0x84, 0x86, 0x88, 0x8a, 0x8c, 0x8e };
        int dst = vram_upload_data_offset;
        ushort addrVal = (ushort)(kCharTab[k] | 0x6100);
        WriteU16(dst, Swap16(addrVal)); dst += 2;
        WriteU16(dst, 0x100); dst += 2;
        WriteU16(dst, (ushort)(0x1800 | chr)); dst += 2;
        WriteU16(dst, Swap16((ushort)(addrVal + 0x20))); dst += 2;
        WriteU16(dst, 0x100); dst += 2;
        WriteU16(dst, (ushort)((0x1800 | chr) + 0x10)); dst += 2;
        Ram.g_ram[dst] = 0xff;
        nmi_load_bg_from_vram = 1;
    }

    // ========== Module05_LoadFile (delegates to Misc which has the full impl) ==========
    public static void Module05_LoadFile()
    {
        Misc.Module05_LoadFile();
    }

    // ========== Utility: write ushort to g_ram ==========
    private static void WriteU16(int offset, ushort value)
    {
        Ram.g_ram[offset] = (byte)value;
        Ram.g_ram[offset + 1] = (byte)(value >> 8);
    }
}
