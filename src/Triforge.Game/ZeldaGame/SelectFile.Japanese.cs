using System;
using System.Linq;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.TypeHelpers;
using static Triforge.ZeldaGame.LoadGfx;
using static Triforge.ZeldaGame.Messaging;

namespace Triforge.ZeldaGame;

public static partial class SelectFile
{
    /// <summary>
    /// CodeDifference.JapaneseFileSelect: the Japanese version's file select, copy, erase and name entry screens
    /// (Japan 1.0, jpdasm bank 0C:CC6C-0C:DCC6), routine by routine and named after jpdasm's labels. The routines that
    /// are the same as the C's are the C's (FileSelect_EraseTriforce = ReinitializeFileSelectGraphics,
    /// FileSelect_TriggerStripesAndAdvance, Module_CopyFile_2 = CopyFile_FindFileIndices, KILLFile_SetUp,
    /// Module_NamePlayer_2 = NameFile_MakeScreenVisible, ReturnToFileSelect, FileSelect_DrawFairy, CopySaveToWRAM).
    /// <para>The stripes the routines copy and the kana grid are the Japanese ROM's own (VersionTables, made from its
    /// RomLayout); the positions and offsets are the code's own numbers, kept here beside the routines as the C keeps
    /// the USA's. The save keeps the C's layout: the file's mark at $3E5 and the death count at $405 (kSrmOffs_DiedCounter)
    /// where the Japanese code reads $3E1 and $401; the name is the first 4 of the 6 name words ($3D9-$3DF), the other
    /// two left as the erased file holds them (0), so the USA's code finds the file and its counters where it looks.</para>
    /// </summary>
    /// <summary>The names are the Japanese screens' (4 kana: NameLanguages writes them so).</summary>
    internal static bool JapaneseNames => Japanese.On;

    private static class Japanese
    {
        /// <summary>The Japanese screens play: the code has the difference and the data is the Japanese one (its font
        /// sheet, its tables); otherwise the C's.</summary>
        public static bool On => GameCode.Has(CodeDifference.JapaneseFileSelect) && JapaneseText.On &&
                                 VersionTables.Has("NameFile_CharacterLayout");

        private const int kFileUsed = 0x3e5;   // the Japanese code's $3E1 (the C's layout kept)
        private const ushort kBlank = 0x188;   // BG3's blank
        private const ushort kNameBlank = 0x18c;

        private static byte[] Table(string name) => VersionTables.Bytes(name, Array.Empty<byte>());

        // ========== Module01_FileSelect (0C:CC6C) ==========
        public static void Module01_FileSelect()
        {
            switch (submodule_index)
            {
                case 0: FileSelect_InitializeGFX(); break;
                case 1: FileSelect_ReInitSaveFlagsAndEraseTriforce(); break;   // FileSelect_ReInitSaveFlagsAndGraphics
                case 2: FileSelect_TriggerStripesAndAdvance(); break;
                case 3: FileSelect_TriggerNameStripesAndAdvance(); break;
                case 4: FileSelect_Main(); break;
            }
        }

        // ========== FileSelect_InitializeGFX (0C:CC89) ==========
        private static void FileSelect_InitializeGFX()
        {
            EnableForceBlank();
            is_nmi_thread_active = 0;
            nmi_flag_update_polyhedral = 0;
            music_control = 11;
            submodule_index++;
            Ram.g_ram[0xaa9] = 2;   // (its byte only)
            palette_main_indoors = 0;
            Palette_Load_DungeonSet();
            Palette_Load_OWBG3();
            hud_palette = 1;
            Palette_Load_HUD();
            hud_cur_item = 0;
            misc_sprites_graphics_index = 1;
            main_tile_theme_index = 35;
            LoadDefaultGraphics();
            InitializeTilesets();
            ZeldaRtl.PpuWrite(0x07, 0x13); // BG1SC (port: as the C's screen)
            ZeldaRtl.PpuWrite(0x08, 0x03); // BG2SC
            ZeldaRtl.PpuWrite(0x09, 0x63); // BG3SC
            LoadFileSelectGraphics();
            Intro_ValidateSram();
            NameLanguages.ToCurrent();   // port: names written with another version of the game
            Overworld.DecompressEnemyDamageSubclasses();
        }

        // ========== FileSelect_TriggerNameStripesAndAdvance (0C:CDBA) ==========
        private static void FileSelect_TriggerNameStripesAndAdvance()
        {
            FileSelect_SetUpNamesStripes();
            INIDISP_copy = 0xf;
            nmi_disable_core_updates = 0;
            submodule_index++;
            nmi_load_bg_from_vram = 6;
        }

        // ========== FileSelect_SetUpNamesStripes (0C:CDD0) ==========
        private static void FileSelect_SetUpNamesStripes()
        {
            byte[] t = Table("FileSelectNamesTilemap");
            Array.Copy(t, 0, Ram.g_ram, vram_upload_data_offset, t.Length);
        }

        // ========== FileSelect_Main (0C:CDC6) ==========
        private static void FileSelect_Main()
        {
            FileSelect_HandleInput();
            nmi_load_bg_from_vram = 1;   // FileSelect_TriggerTheStripes
        }

        // ========== FileSelect_HandleInput (0C:CDE5) ==========
        private static void FileSelect_HandleInput()
        {
            // Port customisation: an "OPTIONS" entry under COPY / ERASE (ERASE one entry higher), opening the HD options.
            bool custom = GameHost.PortAdditions;
            byte[] kFileSelect_FairyY = custom ? new byte[] { 0x4a, 0x6a, 0x8a, 0xa7, 0xb7, 0xc7 } : new byte[] { 0x4a, 0x6a, 0x8a, 0xa7, 0xc7 };
            if (custom)
                OptionsMenu.DrawFileSelectEntriesJapanese();
            if (selectfile_R16 >= kFileSelect_FairyY.Length) selectfile_R16 = 0;

            if (selectfile_R16 < 3)
                selectfile_var2 = selectfile_R16;

            byte[] cart = ZeldaRtl.Env.sram;
            for (int k = 0; k < 3; k++)
            {
                if (BitConverter.ToUInt16(cart, k * 0x500 + kFileUsed) == 0x55aa)
                {
                    Set_selectfile_arr1(k, 1);
                    FileSelect_CopyNameToStripes(k);
                }
            }

            FileSelect_DrawFairy(0x14, kFileSelect_FairyY[selectfile_R16]);

            byte a = (byte)((filtered_joypad_L & 0xc0 | filtered_joypad_H) & 0xfc);
            if (selectfile_R16 < 3 && Get_selectfile_arr1(selectfile_R16) != 0)
                a = GameHost.Events.ChooseFileButtons(selectfile_R16 + 1, a);   // port: a file saved with other mods: the engine asks first
            if (a == 0)
                return;
            if ((a & 0x2c) != 0)
            {
                sound_effect_2 = 0x20;
                int r = selectfile_R16;
                if ((a & 8) != 0)
                {
                    if (--r < 0)
                        r = kFileSelect_FairyY.Length - 1;
                }
                else if (++r == kFileSelect_FairyY.Length)
                {
                    r = 0;
                }
                selectfile_R16 = (byte)r;
                return;
            }

            sound_effect_1 = 0x2c;
            if (selectfile_R16 < 3)
            {
                selectfile_R17 = 0;
                if (Get_selectfile_arr1(selectfile_R16) == 0)
                {
                    main_module_index = 4;
                    submodule_index = 0;
                    subsubmodule_index = 0;
                    return;
                }
                music_control = 0xf1;
                BitConverter.GetBytes((ushort)(selectfile_R16 * 0x500)).CopyTo(Ram.g_ram, 0);
                srm_var1 = (ushort)(selectfile_R16 * 2 + 2);
                CopySaveToWRAM();
                return;
            }
            if (custom && selectfile_R16 == 5)
            {
                GameHost.Services.OpenOptions();   // over the paused file select
                return;
            }
            if ((Get_selectfile_arr1(0) | Get_selectfile_arr1(1) | Get_selectfile_arr1(2)) == 0)
            {
                sound_effect_1 = 0x3c;
                return;
            }
            main_module_index = (byte)(selectfile_R16 == 3 ? 2 : 3);
            selectfile_R16 = 0;
            submodule_index = 0;
            subsubmodule_index = 0;
        }

        // ========== FileSelect_CopyNameToStripes (0C:D518) ==========
        // A used file on the file select and the erase screen: Link, the death count, the 4 letters, the hearts.
        private static void FileSelect_CopyNameToStripes(int k)
        {
            ushort[] kNameOffset = { 0x0a, 0x6e, 0xd2 };
            ushort[] kHeartsOffset = { 0x1e, 0x82, 0xe6 };

            FileSelect_DrawLink(k);
            FileSelect_DrawDeaths(k);

            byte[] sram = ZeldaRtl.Env.sram;
            int nameOff = k * 0x500 + kSrmOffs_Name;
            int dst = vram_upload_data_offset + kNameOffset[k];
            for (int i = 0; i != 4; i++)
            {
                ushort t = (ushort)(BitConverter.ToUInt16(sram, nameOff + i * 2) + 0x1c00);
                WriteU16(dst, t);
                WriteU16(dst + 0x32, (ushort)(t + 0x10));
                dst += 4;
            }

            ushort health = (ushort)(sram[k * 0x500 + kSrmOffs_Health] >> 3);
            dst = vram_upload_data_offset + kHeartsOffset[k];
            ushort row = 10;
            do
            {
                WriteU16(dst, GameHost.Menus.FileHeart(k, 0x5c0));   // port: the host's own colour
                dst += 2;
                if (--row == 0)
                    dst = vram_upload_data_offset + kHeartsOffset[k] + 0x32;
            } while (--health != 0);
        }

        // ========== FileSelect_DrawLink (0C:D594) ==========
        private static void FileSelect_DrawLink(int k)
        {
            byte[] kOffsetY = { 0x45, 0x65, 0x85 };
            byte[] kOamOffset = { 0x28, 0x3c, 0x50 };
            byte[] kSwordGfx = { 0x85, 0xa1, 0xa1, 0xa1 };
            byte[] kShieldGfx = { 0xc4, 0xca, 0xe0 };
            byte[] kSwordProps = { 0x72, 0x76, 0x7a };
            byte[] kShieldProps = { 0x32, 0x36, 0x3a };
            byte[] kLinkProps = { 0x30, 0x34, 0x38 };

            link_dma_graphics_index = 0x116 * 2;
            byte[] sram = ZeldaRtl.Env.sram;
            int sramOff = 0x500 * k;
            int oam = kOamOffset[k] / 4;
            byte y = kOffsetY[k];

            int sword = (byte)(sram[sramOff + kSrmOffs_Sword] - 1);
            bool noSword = Sign8((byte)sword);
            byte swordChar = kSwordGfx[noSword ? 0 : sword];
            SetOam(oam + 0, 0x34, (byte)(y - 5), swordChar, kSwordProps[k], 0);
            SetOam(oam + 1, 0x34, (byte)(y + 3), swordChar + 0x10, kSwordProps[k], 0);
            if (noSword)
            {
                Ram.g_ram[0x800 + (oam + 0) * 4 + 1] = 0xf0;
                Ram.g_ram[0x800 + (oam + 1) * 4 + 1] = 0xf0;
            }

            int shield = (byte)(sram[sramOff + kSrmOffs_Shield] - 1);
            bool noShield = Sign8((byte)shield);
            SetOam(oam + 2, 0x23, (byte)(y + 10), kShieldGfx[noShield ? 0 : shield], kShieldProps[k], 2);
            if (noShield)
                Ram.g_ram[0x800 + (oam + 2) * 4 + 1] = 0xf0;

            SetOam(oam + 3, 0x28, y, 0, kLinkProps[k], 2);
            SetOam(oam + 4, 0x28, (byte)(y + 8), 2, kLinkProps[k] | 0x40, 2);
            GameHost.Events.OnFileSelectLinkDrawn(k, oam + 3);   // port: a mod's look for this game file
        }

        // ========== FileSelect_DrawDeaths (0C:D6C0) ==========
        private static void FileSelect_DrawDeaths(int k)
        {
            byte[] kDigitChar = { 0xd0, 0xac, 0xad, 0xbc, 0xbd, 0xae, 0xaf, 0xbe, 0xbf, 0xc0 };
            byte[] kBufferOffset = { 0x04, 0x10, 0x1c };
            byte[] kDigitPositionX = { 0x34, 0x2c, 0x24 };   // ones, tens, hundreds
            byte[] kDigitPositionY = { 0x59, 0x79, 0x99 };

            int deaths = BitConverter.ToUInt16(ZeldaRtl.Env.sram, k * 0x500 + kSrmOffs_DiedCounter);
            if (deaths == 0xffff)
                return;
            int[] digits = new int[3];   // $02 ones, $04 tens, $06 hundreds
            if (deaths >= 1000)
            {
                digits[0] = digits[1] = digits[2] = 9;
            }
            else
            {
                digits[0] = deaths % 10;
                digits[1] = deaths / 10 % 10;
                digits[2] = deaths / 100;
            }
            int i = digits[2] != 0 ? 2 : digits[1] != 0 ? 1 : 0;
            int oam = kBufferOffset[k] / 4;
            do
            {
                SetOam(oam++, kDigitPositionX[i], kDigitPositionY[k], kDigitChar[digits[i]], 0x3c, 0);
            } while (--i >= 0);
        }

        // ========== Module02_CopyFile (0C:CF4A) ==========
        public static void Module02_CopyFile()
        {
            selectfile_var2 = 0;
            switch (submodule_index)
            {
                case 0: FileSelect_EraseTriforce(); break;   // ReinitializeFileSelectGraphics
                case 1: Module_CopyFile_2(); break;          // CopyFile_FindFileIndices
                case 2: CopyFile_ChooseSelection(); break;
                case 3: CopyFile_ChooseTarget(); break;
                case 4: CopyFile_ConfirmSelection(); break;
            }
        }

        // ========== CopyFile_ChooseSelection (0C:CF7C) ==========
        private static void CopyFile_ChooseSelection()
        {
            CopyFile_SelectionAndBlinker();
            if (submodule_index == 2 && (frame_counter & 0x30) == 0)
                FilePicker_DeleteHeaderStripe();
            nmi_load_bg_from_vram = 1;
        }

        // ========== CopyFile_ChooseTarget (0C:CF97) ==========
        private static void CopyFile_ChooseTarget()
        {
            CopyFile_TargetSelectionAndBlink();
            if (submodule_index == 3 && (frame_counter & 0x30) == 0)
                FilePicker_DeleteHeaderStripe();
            nmi_load_bg_from_vram = 1;
        }

        // ========== CopyFile_ConfirmSelection (0C:CFAE) ==========
        private static void CopyFile_ConfirmSelection()
        {
            CopyFile_HandleConfirmation();
            nmi_load_bg_from_vram = 1;
        }

        // ========== FilePicker_DeleteHeaderStripe (0C:CFBB) ==========
        private static void FilePicker_DeleteHeaderStripe()
        {
            ushort[] kOffset = { 4, 0x16 };
            for (int j = 1; j >= 0; j--)
            {
                int dst = vram_upload_data_offset + kOffset[j];
                for (int i = 0; i != 7; i++)
                    WriteU16(dst + i * 2, kBlank);
            }
        }

        // ========== CopyFile_SelectionAndBlinker (0C:D02E) ==========
        private static void CopyFile_SelectionAndBlinker()
        {
            byte[] kCopyFile_FairyHeight = { 0x47, 0x67, 0x87, 0xc7 };
            ushort[] kCopyFile_NameStripeBufferOffset = { 0x2c, 0x58, 0x84 };
            byte[] kCopyFile_TargetStripeOffsetAdjuster = { 0x00, 0x0c };

            vram_upload_offset = 0xc0;
            byte[] header = Table("CopyFile_HeaderStripe");
            Array.Copy(header, 0, Ram.g_ram, vram_upload_data_offset, header.Length);

            byte[] sram = ZeldaRtl.Env.sram;
            for (int k = 0; k != 3; k++)
            {
                if ((Get_selectfile_arr1(k) & 1) == 0)
                    continue;
                int nameOff = 0x500 * k + kSrmOffs_Name;
                int dst = vram_upload_data_offset + kCopyFile_NameStripeBufferOffset[k];
                for (int i = 0; i != 4; i++)
                {
                    ushort t = (ushort)(BitConverter.ToUInt16(sram, nameOff + i * 2) + 0x1c00);
                    WriteU16(dst, t);
                    WriteU16(dst + 0x16, (ushort)(t + 0x10));
                    dst += 4;
                }
            }

            FileSelect_DrawFairy(0x14, kCopyFile_FairyHeight[selectfile_R16]);

            byte a = (byte)((filtered_joypad_L & 0xc0 | filtered_joypad_H) & 0xfc);
            if (a == 0)
                return;
            if ((a & 0x2c) != 0)
            {
                int x = selectfile_R16;
                if ((a & 8) != 0)
                {
                    // the previous used file, else Exit
                    for (x--; x >= 0 && Get_selectfile_arr1(x) == 0; x--) { }
                    if (x < 0)
                        x = 3;
                }
                else
                {
                    // the next used file, else Exit; from Exit, the first one
                    x++;
                    if (x >= 3)
                    {
                        if (x == 4)
                            for (x = 0; x != 3 && Get_selectfile_arr1(x) == 0; x++) { }
                    }
                    else
                    {
                        for (; x != 3 && Get_selectfile_arr1(x) == 0; x++) { }
                    }
                }
                sound_effect_2 = 0x20;
                selectfile_R16 = (byte)x;
                return;
            }

            sound_effect_1 = 0x2c;
            if (selectfile_R16 == 3)
            {
                ReturnToFileSelect();
                return;
            }
            selectfile_R20 = (ushort)(selectfile_R16 * 2);
            byte[] menu = Table("CopyFile_CopyToMenuStripe");
            Array.Copy(menu, 0, Ram.g_ram, vram_upload_data_offset + 0x24, menu.Length);
            if (selectfile_R16 != 2)
            {
                // the stripes that clear the chosen file's name: the third file's rows instead
                int x = kCopyFile_TargetStripeOffsetAdjuster[selectfile_R16];
                Ram.g_ram[0x1026 + x] = Ram.g_ram[0x102c + x] = 0x62;
                Ram.g_ram[0x1027 + x] = 0x25;
                Ram.g_ram[0x102d + x] = 0x25 + 0x20;
            }
            submodule_index++;
            selectfile_R16 = 0;
        }

        // ========== CopyFile_TargetSelectionAndBlink (0C:D173) ==========
        private static void CopyFile_TargetSelectionAndBlink()
        {
            byte[] kCopyFile_TargetFairyX = { 0x8c, 0x8c, 0x14 };
            byte[] kCopyFile_TargetFairyY = { 0x47, 0x67, 0xc7 };
            ushort[] kCopyFile_BufferOffset = { 0x28, 0x54 };
            ushort[] kCopyFile_TargetNumerals = { 0x1d41, 0x1d42, 0x1d43 };

            // the two files it can be copied to
            for (int t = 4, x = 1; t >= 0; t -= 2)
            {
                if (t != Ram.g_ram[0xcc])
                    Set_selectfile_arr2(x--, (byte)t);
            }

            byte[] header = Table("CopyFile_TargetHeaderStripes");
            Array.Copy(header, 0, Ram.g_ram, vram_upload_data_offset, header.Length);

            byte[] sram = ZeldaRtl.Env.sram;
            for (int k = 0, j = 0; k != 3; k++)
            {
                if (k * 2 == selectfile_R20)
                    continue;
                int dst = vram_upload_data_offset + kCopyFile_BufferOffset[j++];
                WriteU16(dst, kCopyFile_TargetNumerals[k]);
                WriteU16(dst + 0x16, (ushort)(kCopyFile_TargetNumerals[k] + 0x10));
                if (Get_selectfile_arr1(k) == 0)
                    continue;
                int nameOff = 0x500 * k + kSrmOffs_Name;
                for (int i = 0; i != 4; i++)
                {
                    ushort n = (ushort)(BitConverter.ToUInt16(sram, nameOff + i * 2) + 0x1c00);
                    WriteU16(dst + 4, n);
                    WriteU16(dst + 0x1a, (ushort)(n + 0x10));
                    dst += 4;
                }
            }
            vram_upload_offset = 0x7c;

            FileSelect_DrawFairy(kCopyFile_TargetFairyX[selectfile_R16], kCopyFile_TargetFairyY[selectfile_R16]);

            byte a = (byte)((filtered_joypad_L & 0xc0 | filtered_joypad_H) & 0xfc);
            if (a == 0)
                return;
            if ((a & 0x2c) != 0)
            {
                int x = selectfile_R16;
                if ((a & 8) != 0)
                {
                    if (--x < 0)
                        x = 2;
                }
                else if (++x >= 3)
                {
                    x = 0;
                }
                sound_effect_2 = 0x20;
                selectfile_R16 = (byte)x;
                return;
            }

            sound_effect_1 = 0x2c;
            if (selectfile_R16 == 2)
            {
                ReturnToFileSelect();
                selectfile_R16 = 0;
                return;
            }
            selectfile_R18 = Get_selectfile_arr2(selectfile_R16);
            byte[] confirm = Table("CopyFile_ConfirmationStripes");
            Array.Copy(confirm, 0, Ram.g_ram, vram_upload_data_offset + 0x24, confirm.Length);
            if (selectfile_R16 == 0)
            {
                // the name rows it clears: the second target's, not the first
                Ram.g_ram[0x1027] = 0xb4;
                Ram.g_ram[0x102d] = 0xb4 + 0x20;
            }
            submodule_index++;
            selectfile_R16 = 0;
        }

        // ========== CopyFile_HandleConfirmation (0C:D263) ==========
        private static void CopyFile_HandleConfirmation()
        {
            byte[] kFairyY = { 0xae, 0xc7 };
            FileSelect_DrawFairy(0x14, kFairyY[selectfile_R16]);

            byte a = (byte)((filtered_joypad_L & 0xc0 | filtered_joypad_H) & 0xfc);
            if (a == 0)
                return;
            if ((a & 0x2c) != 0)
            {
                sound_effect_2 = 0x20;
                int r = selectfile_R16;
                if ((a & 0x24) != 0)
                {
                    if (++r >= 2)
                        r = 0;
                }
                else if (--r < 0)
                {
                    r = 1;
                }
                selectfile_R16 = (byte)r;
                return;
            }

            sound_effect_1 = 0x2c;
            if (selectfile_R16 == 0)
            {
                int srcSlot = selectfile_R20 >> 1;
                int dstSlot = selectfile_R18 >> 1;
                byte[] sram = ZeldaRtl.Env.sram;
                Array.Copy(sram, srcSlot * 0x500, sram, dstSlot * 0x500, 0x500);   // CopyFile_CopyData
                Set_selectfile_arr1(dstSlot, 1);
                ZeldaRtl.ZeldaWriteSram();
                GameHost.Events.OnFileCopied(srcSlot + 1, dstSlot + 1);   // port: the mods' data of the file goes with it
                NameLanguages.Copy(srcSlot, dstSlot);
            }
            ReturnToFileSelect();
            selectfile_R16 = 0;
        }

        // ========== Module03_KILLFile (0C:D35F) ==========
        public static void Module03_KILLFile()
        {
            switch (submodule_index)
            {
                case 0: FileSelect_EraseTriforce(); break;   // ReinitializeFileSelectGraphics
                case 1: KILLFile_SetUp(); break;
                case 2: KILLFile_HandleSelection(); break;
                case 3: KILLFile_HandleConfirmation(); break;
            }
        }

        // ========== KILLFile_HandleSelection (0C:D376) ==========
        private static void KILLFile_HandleSelection()
        {
            if (selectfile_R16 < 3)
                selectfile_var2 = selectfile_R16;
            KILLFile_ChooseTarget();
            nmi_load_bg_from_vram = 1;
        }

        // ========== KILLFile_HandleConfirmation (0C:D388) ==========
        private static void KILLFile_HandleConfirmation()
        {
            KILLFile_VerifyDeletion();
            nmi_load_bg_from_vram = 1;
        }

        // ========== KILLFile_ChooseTarget (0C:D391) ==========
        private static void KILLFile_ChooseTarget()
        {
            byte[] kKILLFile_FairyY = { 0x4a, 0x6a, 0x8a, 0xc7 };
            byte[] kKILL_OK_FileNameStripesAdjustment = { 0x00, 0x0c };

            byte[] blank = Table("KILLFile_BlankNameStripes");
            Array.Copy(blank, 0, Ram.g_ram, vram_upload_data_offset, blank.Length);
            for (int k = 0; k < 3; k++)
            {
                if ((Get_selectfile_arr1(k) & 1) != 0)
                    FileSelect_CopyNameToStripes(k);
            }

            FileSelect_DrawFairy(0x14, kKILLFile_FairyY[selectfile_R16]);

            int x = selectfile_R16;
            bool down = (filtered_joypad_H & 0x20) != 0 || (filtered_joypad_H & 0x0c) != 0 && (filtered_joypad_H & 0x04) != 0;
            if (down)
            {
                // Down or Select: the next used file, else Exit; from Exit, the first one
                sound_effect_2 = 0x20;
                x++;
                if (x >= 3)
                {
                    if (x == 4)
                        for (x = 0; x != 3 && Get_selectfile_arr1(x) == 0; x++) { }
                }
                else
                {
                    for (; x != 3 && Get_selectfile_arr1(x) == 0; x++) { }
                }
            }
            else if ((filtered_joypad_H & 0x0c) != 0)
            {
                // Up: the previous used file, else Exit
                sound_effect_2 = 0x20;
                for (x--; x >= 0 && Get_selectfile_arr1(x) == 0; x--) { }
                if (x < 0)
                    x = 3;
            }
            selectfile_R16 = (byte)x;

            byte a = (byte)((filtered_joypad_L & 0xc0 | filtered_joypad_H) & 0xd0);
            if (a == 0)
                return;
            sound_effect_1 = 0x2c;
            if (selectfile_R16 == 3)
            {
                ReturnToFileSelect();
                return;
            }
            byte[] ok = Table("KILL_OK_stripes");
            Array.Copy(ok, 0, Ram.g_ram, vram_upload_data_offset, ok.Length);
            submodule_index++;
            if (selectfile_R16 != 2)
            {
                // the stripes that clear the other files' rows: the third file's instead of the chosen one's
                int o = kKILL_OK_FileNameStripesAdjustment[selectfile_R16];
                Ram.g_ram[0x1002 + o] = Ram.g_ram[0x1008 + o] = 0x62;
                Ram.g_ram[0x1003 + o] = 0x28;
                Ram.g_ram[0x1009 + o] = 0x28 + 0x20;
            }
            subsubmodule_index = selectfile_R16;
            selectfile_R16 = 0;
        }

        // ========== KILLFile_VerifyDeletion (0C:D46F) ==========
        // The C's SelectFile_Func16, which also draws Link and the death count of the file to erase.
        private static void KILLFile_VerifyDeletion()
        {
            byte[] kFairyPosY = { 0xa7, 0xc7 };

            FileSelect_DrawLink(subsubmodule_index);
            FileSelect_DrawDeaths(subsubmodule_index);
            FileSelect_DrawFairy(0x14, kFairyPosY[selectfile_R16]);

            if ((filtered_joypad_H & 0x2c) != 0)
            {
                int x = selectfile_R16 + ((filtered_joypad_H & 0x24) != 0 ? 1 : -1);
                selectfile_R16 = (byte)(x & 1);
                sound_effect_2 = 0x20;
            }

            byte a = (byte)((filtered_joypad_L & 0xc0 | filtered_joypad_H) & 0xd0);
            if (a == 0)
                return;
            sound_effect_1 = 0x2c;
            if (selectfile_R16 == 0)
            {
                sound_effect_2 = 0x22;
                sound_effect_1 = 0;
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

        // ========== Module04_NameFile (0C:D755) ==========
        public static void Module04_NameFile()
        {
            switch (submodule_index)
            {
                case 0: NameFile_EraseSave(); break;
                case 1: Module_NamePlayer_2(); break;   // NameFile_MakeScreenVisible
                case 2: NameFile_DoTheNaming(); break;
            }
        }

        // ========== NameFile_EraseSave (0C:D764) ==========
        private static void NameFile_EraseSave()
        {
            FileSelect_EraseTriforce();   // ReinitializeFileSelectGraphics
            irq_flag = 1;
            selectfile_var4 = 0;   // the letter written next (0-3)
            selectfile_var3 = 0;   // the grid's column (0-31)
            selectfile_var5 = 0;   // the grid's row (0-9)
            Set_selectfile_arr2(0, 0);
            selectfile_var6 = 0;
            selectfile_var7 = 0x3e;   // the bar's y
            selectfile_var8 = 0x19c;  // the grid's scroll (BG3, under the raster interrupt)
            BG3HOFS_copy2 = 0;
            int offs = selectfile_R16 * 0x500;
            attract_legend_ctr = (ushort)offs;
            Array.Clear(ZeldaRtl.Env.sram, offs, 0x500);
            for (int i = 0; i < 4; i++)
                BitConverter.GetBytes(kNameBlank).CopyTo(ZeldaRtl.Env.sram, offs + kSrmOffs_Name + i * 2);
        }

        /// <summary>The name screen's tables in its bank, from NameFile_CharacterLayout (0C:D7DF: 320 bytes) on, as the
        /// code reads them (NameFileRom): the tables below in their places, then the code from 0C:D9C7.</summary>
        public static readonly NameFileRom NameRom = new()
        {
            ColumnX = 0x140, ScrollX = 0x180, RowY = 0x18c, ScrollY = 0x195, RowStart = 0x19c, HeartX = 0x1b0, ScrollStep = 0x1b4,
            Made = () => NameFileRom.Build(0x39c, Table("NameFile_CharacterLayout"), NameRom,
                kNameFile_CursorPositionX.Select(x => (int)x), kNameFile_CursorPositionY, kNameFile_CursorIndexY[..6], 10,
                kNameFile_HeartXPosition),
        };

        // NameFile_CursorPositionX (0C:D91F): the scroll that shows each column under the bar
        private static readonly ushort[] kNameFile_CursorPositionX = {
            0x19c, 0x1ac, 0x1bc, 0x1cc, 0x1dc, 0x1ec, 0x1fc, 0x00c, 0x01c, 0x02c, 0x03c, 0x04c, 0x05c, 0x06c, 0x07c, 0x08c,
            0x09c, 0x0ac, 0x0bc, 0x0cc, 0x0dc, 0x0ec, 0x0fc, 0x10c, 0x11c, 0x12c, 0x13c, 0x14c, 0x15c, 0x16c, 0x17c, 0x18c,
        };
        // NameFile_CursorIndexMovementX, _BoundaryX, _WrapX (0C:D95F) and the bytes after them (NameFile_CursorPositionY),
        // as the code reads them by index
        private static readonly ushort[] kNameFile_CursorIndexX = { 0x0001, 0x00ff, 0x0020, 0x00ff, 0x0000, 0x001f, 0x4e3e, 0x6e5e };
        // NameFile_CursorPositionY (0C:D96B): the bar's y on each row
        private static readonly byte[] kNameFile_CursorPositionY = { 0x3e, 0x4e, 0x5e, 0x6e, 0x7e, 0x8e, 0x9e, 0xae, 0xbe, 0xce };
        // NameFile_CursorIndexMovementY, _BoundaryY, _StickY, NameFile_YtoXIndexOffset (0C:D975), as bytes
        private static readonly byte[] kNameFile_CursorIndexY = {
            0x01, 0xff, 0x0a, 0xff, 0x00, 0x09,
            0x00, 0x00, 0x20, 0x00, 0x40, 0x00, 0x60, 0x00, 0x80, 0x00, 0xa0, 0x00, 0xc0, 0x00, 0xe0, 0x00, 0x00, 0x01, 0x20, 0x01,
        };
        // NameFile_HeartXPosition (0C:D98F)
        private static readonly byte[] kNameFile_HeartXPosition = { 0xa8, 0xb8, 0xc8, 0xd8 };
        // NameFile_CursorMovement (0C:D993): the scroll's steps
        private static readonly short[] kNameFile_CursorMovement = {
            -1, 1, -1, 1, -1, 1, -1, 1, -1, 1, -1, 1, -1, 1, -1, 1,
            -2, 2, -2, 2, -2, 2, -2, 2, -4, 4,
        };

        // ========== NameFile_DoTheNaming (0C:D9C7) ==========
        private static void NameFile_DoTheNaming()
        {
            // the tables read in the ROM's bank, with the ROM's index widths (NameFileRom)
            var at = NameRom;
            byte[] rom = at.Bytes;

            // the grid's sideways scroll toward its column
            for (;;)
            {
                int y = selectfile_var9;
                if (y == 0)
                {
                    NameFile_CheckForScrollInputX();
                    break;
                }
                if (y != 0x31)
                    selectfile_var9 = (byte)(y + 4);
                y--;
                if (selectfile_var8 == at.Word(at.ColumnX + (byte)(selectfile_var3 << 1)))
                {
                    selectfile_var9 = (byte)((joypad1H_last & 3) != 0 ? 0x30 : 0);
                    NameFile_CheckForScrollInputX();
                    continue;
                }
                if (selectfile_var10 == 0)
                    y += 2;
                selectfile_var8 = (ushort)((selectfile_var8 + at.Word(at.ScrollStep + (byte)y)) & 0x1ff);
                break;
            }

            // the bar toward its row
            for (;;)
            {
                if (selectfile_var11 == 0)
                {
                    NameFile_CheckForScrollInputY();
                    break;
                }
                byte target = rom[at.RowY + selectfile_var5];
                if (selectfile_var7 == target)
                {
                    selectfile_var11 = 0;
                    NameFile_CheckForScrollInputY();
                    continue;
                }
                selectfile_var7 = (byte)(selectfile_var7 + (Sign8((byte)(selectfile_var7 - target)) ? 2 : -2));
                break;
            }

            for (int i = 0; i != 26; i++)
                SetOam(i, 0x18 + i * 8, selectfile_var7, 0x2e, 0x3c, 0);
            SetOam(26, rom[at.HeartX + selectfile_var4], 0x14, 0x29, 0x0c, 0);

            if (selectfile_var9 != 0 || selectfile_var11 != 0)
                return;

            if ((filtered_joypad_H & 0x10) == 0)
            {
                if ((filtered_joypad_H & 0xc0) == 0 && (filtered_joypad_L & 0xc0) == 0)
                    return;

                sound_effect_1 = 0x2b;
                // its column read as a word ($0B10 and the bar's y, always even: no change)
                byte c = rom[NameFileRom.Grid + ((at.Word(at.RowStart + selectfile_var5 * 2) + (selectfile_var3 | selectfile_var7 << 8)) & 0x1ff)];
                if (c == 0xca)
                {
                    selectfile_var4 = (byte)((selectfile_var4 - 1) & 3);
                    return;
                }
                if (c == 0xcb)
                {
                    selectfile_var4 = (byte)((selectfile_var4 + 1) & 3);
                    return;
                }
                if (c != 0xcd)
                {
                    // the font's code to its tile in the 8x16 sheet
                    ushort tile = (ushort)((c & 0xf0) << 1 | (c & 0x0f));
                    BitConverter.GetBytes(tile).CopyTo(ZeldaRtl.Env.sram, attract_legend_ctr + selectfile_var4 * 2 + kSrmOffs_Name);
                    NameFile_DrawSelectedCharacter(selectfile_var4, tile);
                    selectfile_var4 = (byte)((selectfile_var4 + 1) & 3);
                    return;
                }
            }

            // END or Start: a name with a letter makes the file; an all-blank one does nothing
            for (int i = 0; i != 4; i++)
            {
                if (BitConverter.ToUInt16(ZeldaRtl.Env.sram, attract_legend_ctr + kSrmOffs_Name + i * 2) != kNameBlank)
                {
                    InitializeSaveFile();
                    return;
                }
            }
        }

        // ========== InitializeSaveFile (0C:DB3E) ==========
        // (Its debug items for a first file named with tile 0xAF, reached only when Player2JoypadReturn is not an RTS,
        // are left out, as the C leaves out the USA's.)
        private static void InitializeSaveFile()
        {
            srm_var1 = (ushort)(selectfile_R16 * 2 + 2);
            byte[] sram = ZeldaRtl.Env.sram;
            int off = selectfile_R16 * 0x500;
            BitConverter.GetBytes((ushort)0x55aa).CopyTo(sram, off + kFileUsed);
            BitConverter.GetBytes((ushort)0xf000).CopyTo(sram, off + 0x20c);
            BitConverter.GetBytes((ushort)0xf000).CopyTo(sram, off + 0x20e);
            BitConverter.GetBytes((ushort)0xffff).CopyTo(sram, off + kSrmOffs_DiedCounter);
            Array.Copy(kSramInit, 0, sram, off + 0x340, 60);   // DefaultSaveFileItems+0x3C: the same bytes
            GameHost.Story.NewFileMade(sram, off);   // port: a new file's start (the editor's database, mods)
            Intro_FixCksum(sram, off);
            ZeldaRtl.ZeldaWriteSram();
            NameLanguages.Written(selectfile_R16);   // port: the version of the game its name is written with
            ReturnToFileSelect();
            irq_flag = 0xff;
            sound_effect_1 = 0x2c;
        }

        // ========== NameFile_CheckForScrollInputX (0C:DBEE) ==========
        private static void NameFile_CheckForScrollInputX()
        {
            int a = joypad1H_last & 3;
            if (a == 0)
                return;
            selectfile_var9++;
            int k = a - 1;
            selectfile_var10 = (byte)k;
            var at = NameRom;
            int t = (ushort)(selectfile_var3 + at.Word(at.ScrollX + k * 2));
            if (t == at.Word(at.ScrollX + 4 + k * 2))
                t = at.Word(at.ScrollX + 8 + k * 2);
            selectfile_var3 = (byte)t;
        }

        // ========== NameFile_CheckForScrollInputY (0C:DC21) ==========
        private static void NameFile_CheckForScrollInputY()
        {
            var at = NameRom;
            byte[] rom = at.Bytes;
            byte a = (byte)(joypad1H_last & 0x0c);
            if (a == 0)
            {
                Ram.g_ram[0xca] = 0;
                Ram.g_ram[0xcb] = Ram.g_ram[0x02];   // (the scratch byte as it is)
                return;
            }
            Ram.g_ram[0x02] = a;
            // up on the first row, down on the last: no move
            if ((byte)(a << 1 | selectfile_var5) == 0x10 || (byte)(a << 2 | selectfile_var5) == 0x19)
            {
                Ram.g_ram[0xcb] = a;
                return;
            }
            int x = a >> 2;
            for (;;)
            {
                int t = (byte)(selectfile_var5 + rom[at.ScrollY + x]);
                if (t == rom[at.ScrollY + 2 + x])
                    t = rom[at.ScrollY + 4 + x];
                selectfile_var5 = (byte)t;
                Ram.g_ram[0x01] = (byte)x;
                // the cell under the new row (its offset read as a byte): never 0xFF in this grid
                byte c = rom[NameFileRom.Grid + (byte)(rom[at.RowStart + selectfile_var5] + selectfile_var3)];
                if (c != 0xff)
                    break;
            }
            selectfile_var11++;
            Ram.g_ram[0xcb] = a;
        }

        // ========== NameFile_DrawSelectedCharacter (0C:DC8A) ==========
        private static void NameFile_DrawSelectedCharacter(int k, ushort chr)
        {
            ushort[] kVramPositionLow = { 0x75, 0x77, 0x79, 0x7b };
            int dst = vram_upload_data_offset;
            ushort addr = (ushort)(0x6000 | kVramPositionLow[k]);
            WriteU16(dst, Swap16(addr));
            WriteU16(dst + 2, 0x100);
            WriteU16(dst + 4, (ushort)(chr | 0x1c00));
            WriteU16(dst + 6, Swap16((ushort)(addr + 0x20)));
            WriteU16(dst + 8, 0x100);
            WriteU16(dst + 10, (ushort)((chr | 0x1c00) + 0x10));
            Ram.g_ram[dst + 12] = 0xff;
            nmi_load_bg_from_vram = 1;
        }
    }
}
