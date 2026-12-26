using System;
using Triforge.Snes;

namespace Triforge.ZeldaGame;

public static partial class Nmi
{
    private static readonly byte[] kNmiVramAddrs = {
        0, 0, 4, 8, 12, 8, 12, 0, 4, 0, 8, 4, 12, 4, 12, 0,
        8, 16, 20, 24, 28, 24, 28, 16, 20, 16, 24, 20, 28, 20, 28, 16,
        24, 96, 104,
    };

    private static readonly Action[] kNmiSubroutines;

    static Nmi()
    {
        kNmiSubroutines = new Action[] {
            NMI_UploadTilemap_doNothing,
            NMI_UploadTilemap,
            NMI_UploadBG3Text,
            NMI_UpdateOWScroll,
            NMI_UpdateSubscreenOverlay,
            NMI_UpdateBG1Wall,
            NMI_TileMapNothing,
            NMI_UpdateLoadLightWorldMap,
            NMI_UpdateBG2Left,
            NMI_UpdateBGChar3and4,
            NMI_UpdateBGChar5and6,
            NMI_UpdateBGCharHalf,
            NMI_UploadSubscreenOverlayLatter,
            NMI_UploadSubscreenOverlayFormer,
            NMI_UpdateBGChar0,
            NMI_UpdateBGChar1,
            NMI_UpdateBGChar2,
            NMI_UpdateBGChar3,
            NMI_UpdateObjChar0,
            NMI_UpdateObjChar2,
            NMI_UpdateObjChar3,
            NMI_UploadDarkWorldMap,
            NMI_UploadGameOverText,
            NMI_UpdatePegTiles,
            NMI_UpdateStarTiles,
        };
    }

    private static byte[] g_ram => ZeldaRtl.g_ram;
    private static ZeldaEnv Env => ZeldaRtl.Env;

    // C: memcpy(&g_zenv.vram[dstv], src, len)
    private static void CopyToVram(int dstv, byte[] src, int srcOffset, int len)
    {
        int i = 0;
        for (; i + 1 < len; i += 2)
            Env.vram[dstv + (i >> 1)] = (ushort)(src[srcOffset + i] | (src[srcOffset + i + 1] << 8));
        if ((len & 1) != 0)  // memcpy of an odd byte count only replaces the low byte of the last word
            Env.vram[dstv + (i >> 1)] = (ushort)((Env.vram[dstv + (i >> 1)] & 0xff00) | src[srcOffset + i]);
    }

    // C: memcpy(&g_zenv.vram[dstv], &g_ram[srcRamOffset], len)
    private static void CopyToVram(int dstv, int srcRamOffset, int len) => CopyToVram(dstv, g_ram, srcRamOffset, len);

    // C: CopyToVramVertical
    private static void CopyToVramVertical(int dstv, int srcRamOffset, int len)
    {
        int dst = dstv;
        for (int i = 0, i_end = len >> 1; i < i_end; i++, dst += 32, srcRamOffset += 2)
            Env.vram[dst] = (ushort)(g_ram[srcRamOffset] | (g_ram[srcRamOffset + 1] << 8));
    }

    // C: CopyToVramLow
    private static void CopyToVramLow(byte[] src, int srcOffset, int addr, int num)
    {
        for (int i = 0; i < num; i++)
            Env.vram[addr + i] = (ushort)((Env.vram[addr + i] & 0xff00) | src[srcOffset + i]);
    }

    // C: WritePpuRegisters (lines 67-107)
    public static void WritePpuRegisters()
    {
        ZeldaRtl.PpuWrite(SnesRegs.W12SEL, Ram.W12SEL_copy);
        ZeldaRtl.PpuWrite(SnesRegs.W34SEL, Ram.W34SEL_copy);
        ZeldaRtl.PpuWrite(SnesRegs.WOBJSEL, Ram.WOBJSEL_copy);
        ZeldaRtl.PpuWrite(SnesRegs.CGWSEL, Ram.CGWSEL_copy);
        ZeldaRtl.PpuWrite(SnesRegs.CGADSUB, Ram.CGADSUB_copy);
        ZeldaRtl.PpuWrite(SnesRegs.COLDATA, Ram.COLDATA_copy0);
        ZeldaRtl.PpuWrite(SnesRegs.COLDATA, Ram.COLDATA_copy1);
        ZeldaRtl.PpuWrite(SnesRegs.COLDATA, Ram.COLDATA_copy2);
        ZeldaRtl.PpuWrite(SnesRegs.TM, Ram.TM_copy);
        ZeldaRtl.PpuWrite(SnesRegs.TS, Ram.TS_copy);
        ZeldaRtl.PpuWrite(SnesRegs.TMW, Ram.TMW_copy);
        ZeldaRtl.PpuWrite(SnesRegs.TSW, Ram.TSW_copy);
        ZeldaRtl.PpuWrite(SnesRegs.BG1HOFS, (byte)Ram.BG1HOFS_copy);
        ZeldaRtl.PpuWrite(SnesRegs.BG1HOFS, (byte)(Ram.BG1HOFS_copy >> 8));
        ZeldaRtl.PpuWrite(SnesRegs.BG1VOFS, (byte)Ram.BG1VOFS_copy);
        ZeldaRtl.PpuWrite(SnesRegs.BG1VOFS, (byte)(Ram.BG1VOFS_copy >> 8));
        ZeldaRtl.PpuWrite(SnesRegs.BG2HOFS, (byte)Ram.BG2HOFS_copy);
        ZeldaRtl.PpuWrite(SnesRegs.BG2HOFS, (byte)(Ram.BG2HOFS_copy >> 8));
        ZeldaRtl.PpuWrite(SnesRegs.BG2VOFS, (byte)Ram.BG2VOFS_copy);
        ZeldaRtl.PpuWrite(SnesRegs.BG2VOFS, (byte)(Ram.BG2VOFS_copy >> 8));
        ZeldaRtl.PpuWrite(SnesRegs.BG3HOFS, (byte)Ram.BG3HOFS_copy2);
        ZeldaRtl.PpuWrite(SnesRegs.BG3HOFS, (byte)(Ram.BG3HOFS_copy2 >> 8));
        ZeldaRtl.PpuWrite(SnesRegs.BG3VOFS, (byte)Ram.BG3VOFS_copy2);
        ZeldaRtl.PpuWrite(SnesRegs.BG3VOFS, (byte)(Ram.BG3VOFS_copy2 >> 8));
        ZeldaRtl.PpuWrite(SnesRegs.INIDISP, Ram.INIDISP_copy);
        ZeldaRtl.PpuWrite(SnesRegs.MOSAIC, Ram.MOSAIC_copy);
        ZeldaRtl.PpuWrite(SnesRegs.BGMODE, Ram.BGMODE_copy);
        if ((Ram.BGMODE_copy & 7) == 7)
        {
            ZeldaRtl.PpuWrite(SnesRegs.M7B, 0);
            ZeldaRtl.PpuWrite(SnesRegs.M7B, 0);
            ZeldaRtl.PpuWrite(SnesRegs.M7C, 0);
            ZeldaRtl.PpuWrite(SnesRegs.M7C, 0);
            ZeldaRtl.PpuWrite(SnesRegs.M7X, (byte)Ram.M7X_copy);
            ZeldaRtl.PpuWrite(SnesRegs.M7X, (byte)(Ram.M7X_copy >> 8));
            ZeldaRtl.PpuWrite(SnesRegs.M7Y, (byte)Ram.M7Y_copy);
            ZeldaRtl.PpuWrite(SnesRegs.M7Y, (byte)(Ram.M7Y_copy >> 8));
        }
        ZeldaRtl.PpuWrite(SnesRegs.BG12NBA, 0x22);
        ZeldaRtl.PpuWrite(SnesRegs.BG34NBA, 7);
    }

    // C: Interrupt_NMI_AudioParts_Locked (lines 109-136)
    private static void Interrupt_NMI_AudioParts_Locked()
    {
        if (Ram.music_control == 0)
        {
            // Do nothing - see C comment about unwanted music change
        }
        else if (!Audio.ZeldaIsPlayingMusicTrackWithBug(Ram.music_control))
        {
            Ram.last_music_control = Ram.music_control;
            Audio.PlayMsuAudioTrack(Ram.music_control);
            if (Ram.music_control < 0xf2)
                Ram.music_unk1 = Ram.music_control;
            Ram.music_control = 0;
        }

        if (Ram.sound_effect_ambient == 0)
        {
            if (Audio.ApuRead(1) == Ram.sound_effect_ambient_last)
                Audio.ApuWrite(1, 0);
        }
        else
        {
            Ram.sound_effect_ambient_last = Ram.sound_effect_ambient;
            Audio.ApuWrite(1, Ram.sound_effect_ambient);
            Ram.sound_effect_ambient = 0;
        }
        Audio.ApuWrite(2, Ram.sound_effect_1);
        Audio.ApuWrite(3, Ram.sound_effect_2);
        Ram.sound_effect_1 = 0;
        Ram.sound_effect_2 = 0;
    }

    // C: Interrupt_NMI (lines 138-153)
    public static void Interrupt_NMI(ushort joypadInput)
    {
        Interrupt_NMI_AudioParts_Locked();

        if (Ram.nmi_boolean == 0)
        {
            Ram.nmi_boolean = 1;
            NMI_DoUpdates();
            NMI_ReadJoypads(joypadInput);
        }

        if (Ram.is_nmi_thread_active != 0)
        {
            NMI_UpdateIRQGFX();
            Ram.thread_other_stack = (ushort)(Ram.thread_other_stack != 0x1f31 ? 0x1f31 : 0x1f2);
        }
        WritePpuRegisters();
    }

    // C: NMI_ReadJoypads (lines 155-170)
    public static void NMI_ReadJoypads(ushort joypadInput)
    {
        ushort both = joypadInput;
        ushort reversed = 0;
        for (int i = 0; i < 16; i++, both >>= 1)
            reversed = (ushort)(reversed * 2 + (both & 1));
        byte r0 = (byte)reversed;
        byte r1 = (byte)(reversed >> 8);

        Ram.joypad1L_last = r0;
        Ram.filtered_joypad_L = (byte)((r0 ^ Ram.joypad1L_last2) & r0);
        Ram.joypad1L_last2 = r0;

        Ram.joypad1H_last = r1;
        Ram.filtered_joypad_H = (byte)((r1 ^ Ram.joypad1H_last2) & r1);
        Ram.joypad1H_last2 = r1;
    }

    // C: NMI_DoUpdates (lines 172-273)
    public static void NMI_DoUpdates()
    {
        if (Ram.nmi_disable_core_updates == 0)
        {
            // C: memcpy(&g_zenv.vram[0x4100], &kLinkGraphics[dma_source_addr_0 - 0x8000], 0x40)
            byte[] linkGfx = Assets.kLinkGraphics;
            CopyToVram(0x4100, linkGfx, Ram.dma_source_addr_0 - 0x8000, 0x40);
            CopyToVram(0x4120, linkGfx, Ram.dma_source_addr_1 - 0x8000, 0x40);
            CopyToVram(0x4140, linkGfx, Ram.dma_source_addr_2 - 0x8000, 0x20);

            CopyToVram(0x4000, linkGfx, Ram.dma_source_addr_3 - 0x8000, 0x40);
            CopyToVram(0x4020, linkGfx, Ram.dma_source_addr_4 - 0x8000, 0x40);
            CopyToVram(0x4040, linkGfx, Ram.dma_source_addr_5 - 0x8000, 0x20);
            if (LinkTrueColor.Tiles != null)
            {
                // Port (modding): the same tiles of a mod's true color sheet for the PPU.
                LinkTrueColor.Map(0x4100, Ram.dma_source_addr_0 - 0x8000, 0x40);
                LinkTrueColor.Map(0x4120, Ram.dma_source_addr_1 - 0x8000, 0x40);
                LinkTrueColor.Map(0x4140, Ram.dma_source_addr_2 - 0x8000, 0x20);
                LinkTrueColor.Map(0x4000, Ram.dma_source_addr_3 - 0x8000, 0x40);
                LinkTrueColor.Map(0x4020, Ram.dma_source_addr_4 - 0x8000, 0x40);
                LinkTrueColor.Map(0x4040, Ram.dma_source_addr_5 - 0x8000, 0x20);
            }

            // C: memcpy(&g_zenv.vram[0x4050], &g_ram[dma_source_addr_6], 0x40)
            CopyToVram(0x4050, Ram.dma_source_addr_6, 0x40);
            CopyToVram(0x4070, Ram.dma_source_addr_7, 0x40);
            CopyToVram(0x4090, Ram.dma_source_addr_8, 0x40);
            CopyToVram(0x40b0, Ram.dma_source_addr_9, 0x20);
            CopyToVram(0x40c0, Ram.dma_source_addr_10, 0x40);
            CopyToVram(0x4150, Ram.dma_source_addr_11, 0x40);
            CopyToVram(0x4170, Ram.dma_source_addr_12, 0x40);
            CopyToVram(0x4190, Ram.dma_source_addr_13, 0x40);
            CopyToVram(0x41b0, Ram.dma_source_addr_14, 0x20);
            CopyToVram(0x41c0, Ram.dma_source_addr_15, 0x40);
            CopyToVram(0x4200, Ram.dma_source_addr_16, 0x40);
            CopyToVram(0x4220, Ram.dma_source_addr_17, 0x40);
            CopyToVram(0x4240, 0xbd40, 0x40);
            CopyToVram(0x4300, Ram.dma_source_addr_18, 0x40);
            CopyToVram(0x4320, Ram.dma_source_addr_19, 0x40);
            CopyToVram(0x4340, 0xbd80, 0x40);
            if (LinkTrueColor.RamTiles != null)
            {
                // Port (modding): the same tiles of a mod's true color sword, shield and items for the PPU.
                LinkTrueColor.MapRam(0x4050, Ram.dma_source_addr_6, 0x40);
                LinkTrueColor.MapRam(0x4070, Ram.dma_source_addr_7, 0x40);
                LinkTrueColor.MapRam(0x4090, Ram.dma_source_addr_8, 0x40);
                LinkTrueColor.MapRam(0x40b0, Ram.dma_source_addr_9, 0x20);
                LinkTrueColor.MapRam(0x40c0, Ram.dma_source_addr_10, 0x40);
                LinkTrueColor.MapRam(0x4150, Ram.dma_source_addr_11, 0x40);
                LinkTrueColor.MapRam(0x4170, Ram.dma_source_addr_12, 0x40);
                LinkTrueColor.MapRam(0x4190, Ram.dma_source_addr_13, 0x40);
                LinkTrueColor.MapRam(0x41b0, Ram.dma_source_addr_14, 0x20);
                LinkTrueColor.MapRam(0x41c0, Ram.dma_source_addr_15, 0x40);
                LinkTrueColor.MapRam(0x4200, Ram.dma_source_addr_16, 0x40);
                LinkTrueColor.MapRam(0x4220, Ram.dma_source_addr_17, 0x40);
                LinkTrueColor.MapRam(0x4240, 0xbd40, 0x40);
                LinkTrueColor.MapRam(0x4300, Ram.dma_source_addr_18, 0x40);
                LinkTrueColor.MapRam(0x4320, Ram.dma_source_addr_19, 0x40);
                LinkTrueColor.MapRam(0x4340, 0xbd80, 0x40);
            }

            // C: if (BYTE(flag_travel_bird)) { ... }
            if ((byte)Ram.flag_travel_bird != 0)
            {
                CopyToVram(0x40e0, Ram.dma_source_addr_20, 0x40);
                CopyToVram(0x41e0, Ram.dma_source_addr_21, 0x40);
            }

            // C: memcpy(&g_zenv.vram[animated_tile_vram_addr], &g_ram[animated_tile_data_src], 0x400)
            CopyToVram(Ram.animated_tile_vram_addr, Ram.animated_tile_data_src, 0x400);
        }

        // C: if (flag_update_hud_in_nmi) { memcpy(&g_zenv.vram[word_7E0219], hud_tile_indices_buffer, 165 * sizeof(uint16)) }
        if (Ram.flag_update_hud_in_nmi != 0)
        {
            if (Ram.word_7E0219 == 0x6040 && GameHost.Menus.LaysOutHud)
            {
                // port: the HUD's parts moved or hidden (the editor's database): laid out on the way to the screen, the
                // game's own buffer untouched
                var tiles = new ushort[165];
                for (int i = 0; i < 165; i++) tiles[i] = Ram.Get_hud_tile_indices_buffer(i);
                GameHost.Menus.LayoutHud(tiles);
                for (int i = 0; i < 165; i++) Env.vram[Ram.word_7E0219 + i] = tiles[i];
            }
            else
                CopyToVram(Ram.word_7E0219, Ram.kRam_HudTileIndicesBuffer, 165 * 2);
            if (Ram.word_7E0219 == 0x6040)
                HudView.Sent(Env.vram.AsSpan(0x6040, HudView.Size));   // port: what the HUD's pieces are drawn from
        }

        // C: if (flag_update_cgram_in_nmi) { memcpy(g_zenv.ppu->cgram, main_palette_buffer, 0x200) }
        if (Ram.flag_update_cgram_in_nmi != 0)
        {
            int srcBase = Ram.kRam_MainPaletteBuffer;
            for (int i = 0; i < 256; i++)
            {
                int offset = srcBase + i * 2;
                Env.ppu.cgram[i] = (ushort)(g_ram[offset] | (g_ram[offset + 1] << 8));
            }
        }

        Ram.flag_update_hud_in_nmi = 0;
        Ram.flag_update_cgram_in_nmi = 0;

        // C: memcpy(g_zenv.ppu->oam, &g_ram[0x800], 0x220)
        // ppu.oam is ushort[0x110], 0x220 bytes = 0x110 words
        for (int i = 0; i < 0x110; i++)
        {
            int ofs = 0x800 + i * 2;
            Env.ppu.oam[i] = (ushort)(g_ram[ofs] | (g_ram[ofs + 1] << 8));
        }
        Sprite.UploadOamBanks(Env.ppu);   // port: each entry's graphics bank, with the entry
        OamOverflow.Upload(Env.ppu);   // port: what was drawn over in a full region, as it was (the option: No sprite limit)
        Env.ppu.extOam.Clear();   // port: the extra sprite slots' entries (none in the original game)
        Env.ppu.extOamBank.Clear();
        Env.ppu.extOamBank.AddRange(ExtSpriteSlots.OamBank);
        Env.ppu.extOam.AddRange(ExtSpriteSlots.Oam);
        Env.ppu.extOamTrueX.Clear();
        Env.ppu.extOamTrueX.AddRange(ExtSpriteSlots.OamTrueX);
        Env.ppu.extOamOrder.Clear();
        Env.ppu.extOamOrder.AddRange(ExtSpriteSlots.OamOrder);
        Env.ppu.extOamColors.Clear();
        Env.ppu.extOamColors.AddRange(ExtSpriteSlots.OamColors);

        // C: if (nmi_load_bg_from_vram) { ... }
        if (Ram.nmi_load_bg_from_vram != 0)
        {
            byte[] src;
            int srcOffset = 0;
            switch (Ram.nmi_load_bg_from_vram)
            {
                case 1: src = g_ram; srcOffset = 0x1002; break;
                case 2: src = g_ram; srcOffset = 0x1000; break;
                case 3: src = Assets.GetBgTilemap(0); break;
                case 4: src = g_ram; srcOffset = 0x21b; break;
                case 5: src = Assets.GetBgTilemap(1); break;
                case 6: src = Assets.GetBgTilemap(2); break;
                case 7: src = Assets.GetBgTilemap(3); break;
                case 8: src = Assets.GetBgTilemap(4); break;
                case 9: src = Assets.GetBgTilemap(5); break;
                default: throw new InvalidOperationException($"Invalid nmi_load_bg_from_vram: {Ram.nmi_load_bg_from_vram}");
            }
            HandleStripes14(src, srcOffset);
            if (Ram.nmi_load_bg_from_vram == 1)
                Ram.vram_upload_offset = 0;
            Ram.nmi_load_bg_from_vram = 0;
        }

        // C: if (nmi_update_tilemap_dst) { memcpy(&g_zenv.vram[nmi_update_tilemap_dst * 256], &g_ram[0x10000 + nmi_update_tilemap_src], 0x200) }
        if (Ram.nmi_update_tilemap_dst != 0)
        {
            CopyToVram(Ram.nmi_update_tilemap_dst * 256, 0x10000 + Ram.nmi_update_tilemap_src, 0x200);
            Ram.nmi_update_tilemap_dst = 0;
        }

        // C: if (nmi_copy_packets_flag) { ... }
        if (Ram.nmi_copy_packets_flag != 0)
        {
            int p = 0x1100;  // uvram.data
            do
            {
                int dst = g_ram[p] | (g_ram[p + 1] << 8);
                int vmain = g_ram[p + 2];
                int len = g_ram[p + 3];
                p += 4;
                if (vmain == 0x80)
                {
                    // plain copy
                    CopyToVram(dst, p, len);
                }
                else if (vmain == 0x81)
                {
                    // copy with other increment
                    CopyToVramVertical(dst, p, len);
                }
                else
                {
                    throw new InvalidOperationException($"NMI copy packet: bad vmain {vmain:X2}");  // C: assert(0)
                }
                p += len;
            } while ((g_ram[p] | (g_ram[p + 1] << 8)) != 0xffff);
            Ram.nmi_copy_packets_flag = 0;
            Ram.nmi_disable_core_updates = 0;
        }

        int idx = Ram.nmi_subroutine_index;
        Ram.nmi_subroutine_index = 0;
        kNmiSubroutines[idx]();
    }

    /// <summary>Port (the open world's area switch): the NMI's upload of a part of the sprites' tiles (nmi_update_tilemap_dst), done now.</summary>
    public static void UploadIncremental()
    {
        if (Ram.nmi_update_tilemap_dst != 0)
        {
            CopyToVram(Ram.nmi_update_tilemap_dst * 256, 0x10000 + Ram.nmi_update_tilemap_src, 0x200);
            Ram.nmi_update_tilemap_dst = 0;
        }
    }

    // C: NMI_UploadTilemap_doNothing (line 282)
    public static void NMI_UploadTilemap_doNothing() { }

    // C: NMI_UploadTilemap (lines 275-280)
    public static void NMI_UploadTilemap()
    {
        // C: BYTE(nmi_load_target_addr) = low byte at g_ram[0x116]
        int dst = kNmiVramAddrs[g_ram[Ram.kRam_NmiLoadTargetAddr]] << 8;
        CopyToVram(dst, 0x1000, 0x800);
        // C: *(uint16 *)&g_ram[0x1000] = 0
        g_ram[0x1000] = 0;
        g_ram[0x1001] = 0;
        Ram.nmi_disable_core_updates = 0;
    }

    // C: NMI_UploadBG3Text (lines 285-288)
    public static void NMI_UploadBG3Text()
    {
        CopyToVram(0x7c00, 0x10000, Messaging.JapaneseText.On ? 0x780 : 0x7e0);   // Japan 1.0: 20x6 tiles (00:8D02)
        Ram.nmi_disable_core_updates = 0;
    }

    // C: NMI_UpdateOWScroll (lines 290-303)
    // Reads scroll stripe data from uvram buffer (g_ram[0x1100]) and writes to VRAM.
    // Format: [header:u16] then repeated: [vram_dst:u16] [data:u16 x (len/2)]
    // Terminator: next dst word has high byte bit 7 set (0xFF__ or 0x80+)
    public static void NMI_UpdateOWScroll()
    {
        int src = 0x1100;  // uvram.data
        int f = g_ram[src] | (g_ram[src + 1] << 8);
        int step = (f & 0x8000) != 0 ? 32 : 1;
        int len = f & 0x3fff;
        src += 2;
        do
        {
            int dst = g_ram[src] | (g_ram[src + 1] << 8);
            src += 2;
            for (int i = 0, i_end = len >> 1; i < i_end; i++, dst += step, src += 2)
                Env.vram[dst] = (ushort)(g_ram[src] | (g_ram[src + 1] << 8));
        } while ((g_ram[src + 1] & 0x80) == 0);
        Ram.nmi_disable_core_updates = 0;
    }

    // C: NMI_UpdateSubscreenOverlay (lines 305-307)
    public static void NMI_UpdateSubscreenOverlay()
    {
        NMI_HandleArbitraryTileMap(0x12000, 0, 0x80);
    }

    // C: NMI_UploadSubscreenOverlayFormer (lines 42-44)
    public static void NMI_UploadSubscreenOverlayFormer()
    {
        NMI_HandleArbitraryTileMap(0x12000, 0, 0x40);
    }

    // C: NMI_UploadSubscreenOverlayLatter (lines 46-48)
    public static void NMI_UploadSubscreenOverlayLatter()
    {
        NMI_HandleArbitraryTileMap(0x13000, 0x40, 0x80);
    }

    // C: NMI_HandleArbitraryTileMap (lines 309-316)
    public static void NMI_HandleArbitraryTileMap(int src, int i, int i_end)
    {  // 808dae
        int r10 = Ram.kRam_Word7F4000;  // uint16 *r10 = &word_7F4000
        do
        {
            CopyToVram(g_ram[r10 + (i >> 1) * 2] | g_ram[r10 + (i >> 1) * 2 + 1] << 8, src, 0x80);
            src += 0x80;
        } while ((i += 2) != i_end);
        Ram.nmi_disable_core_updates = 0;
    }

    // C: NMI_UpdateBG1Wall (lines 318-322)
    public static void NMI_UpdateBG1Wall()
    {
        CopyToVramVertical(Ram.nmi_load_target_addr, 0xc880, 0x40);
        CopyToVramVertical(Ram.nmi_load_target_addr + 0x800, 0xc8c0, 0x40);
    }

    // C: NMI_TileMapNothing (lines 324-325)
    public static void NMI_TileMapNothing() { }

    // C: NMI_UpdateLoadLightWorldMap (lines 327-338)
    public static void NMI_UpdateLoadLightWorldMap()
    {
        ushort[] dsts = { 0, 0x20, 0x1000, 0x1020 };
        byte[] src = Assets.GetLightOverworldTilemap();
        int srcOfs = 0;
        for (int j = 0; j < 4; j++)
        {
            int t = dsts[j];
            for (int i = 0x20; i > 0; i--)
            {
                CopyToVramLow(src, srcOfs, t, 0x20);
                srcOfs += 32;
                t += 0x80;
            }
        }
    }

    // C: NMI_UpdateBG2Left (lines 340-343)
    public static void NMI_UpdateBG2Left()
    {
        CopyToVram(0, 0x10000, 0x800);
        CopyToVram(0x800, 0x10800, 0x800);
    }

    // C: NMI_UpdateBGChar3and4 (lines 345-348)
    public static void NMI_UpdateBGChar3and4()
    {
        CopyToVram(0x2c00, 0x10000, 0x1000);
        Ram.nmi_disable_core_updates = 0;
    }

    // C: NMI_UpdateBGChar5and6 (lines 350-353)
    public static void NMI_UpdateBGChar5and6()
    {
        CopyToVram(0x3400, 0x11000, 0x1000);
        Ram.nmi_disable_core_updates = 0;
    }

    // C: NMI_UpdateBGCharHalf (lines 355-357)
    public static void NMI_UpdateBGCharHalf()
    {
        // C: BYTE(nmi_load_target_addr) * 256
        CopyToVram(g_ram[Ram.kRam_NmiLoadTargetAddr] * 256, 0x11000, 0x400);
    }

    // C: NMI_UpdateBGChar0-3 (lines 359-373)
    public static void NMI_UpdateBGChar0() { NMI_RunTileMapUpdateDMA(0x2000); }
    public static void NMI_UpdateBGChar1() { NMI_RunTileMapUpdateDMA(0x2800); }
    public static void NMI_UpdateBGChar2() { NMI_RunTileMapUpdateDMA(0x3000); }
    public static void NMI_UpdateBGChar3() { NMI_RunTileMapUpdateDMA(0x3800); }

    // C: NMI_UpdateObjChar0 (lines 375-378)
    public static void NMI_UpdateObjChar0()
    {
        CopyToVram(0x4400, 0x10000, 0x800);
        Ram.nmi_disable_core_updates = 0;
    }

    // C: NMI_UpdateObjChar2/3 (lines 380-386)
    public static void NMI_UpdateObjChar2() { NMI_RunTileMapUpdateDMA(0x5000); }
    public static void NMI_UpdateObjChar3() { NMI_RunTileMapUpdateDMA(0x5800); }

    // C: NMI_RunTileMapUpdateDMA (lines 388-391)
    public static void NMI_RunTileMapUpdateDMA(int dst)
    {
        CopyToVram(dst, 0x10000, 0x1000);
        Ram.nmi_disable_core_updates = 0;
    }

    // C: NMI_UploadDarkWorldMap (lines 393-401)
    public static void NMI_UploadDarkWorldMap()
    {
        int src = 0x1000;
        int t = 0x810;
        for (int i = 0x20; i > 0; i--)
        {
            CopyToVramLow(g_ram, src, t, 0x20);
            src += 32;
            t += 0x80;
        }
    }

    // C: NMI_UploadGameOverText (lines 403-406)
    public static void NMI_UploadGameOverText()
    {
        CopyToVram(0x7800, 0x2000, 0x800);
        CopyToVram(0x7d00, 0x3400, 0x600);
    }

    // C: NMI_UpdatePegTiles (lines 408-410)
    public static void NMI_UpdatePegTiles()
    {
        CopyToVram(0x3d00, 0x10000, 0x100);
    }

    // C: NMI_UpdateStarTiles (lines 412-414)
    public static void NMI_UpdateStarTiles()
    {
        CopyToVram(0x3ed0, 0x10000, 0x40);
    }

    // C: HandleStripes14 (lines 416-453)
    public static void HandleStripes14(byte[] src, int offset)
    {  // 8092a1
        int p = offset;
        while ((src[p] & 0x80) == 0)
        {
            ushort vmem_addr = (ushort)((src[p] << 8) | src[p + 1]);  // swap16(WORD(p[0]))
            byte vram_incr_amount = (byte)((src[p + 2] & 0x80) >> 7);
            byte is_memset = (byte)(src[p + 2] & 0x40);  // Cpu BUS Address Step  (0=Increment, 2=Decrement, 1/3=Fixed) (DMA only)
            int len = (((src[p + 2] << 8) | src[p + 3]) & 0x3fff) + 1;
            p += 4;

            if (vram_incr_amount == 0)
            {
                int dst = vmem_addr;
                if (is_memset != 0)
                {
                    ushort v = (ushort)(src[p] | src[p + 1] << 8);
                    len = (len + 1) >> 1;
                    for (int i = 0; i < len; i++)
                        Env.vram[dst + i] = v;
                    p += 2;
                }
                else
                {
                    CopyToVram(dst, src, p, len);  // memcpy(dst, p, len)
                    p += len;
                }
            }
            else
            {
                // increment vram by 32 instead of 1
                int dst = vmem_addr;
                if (is_memset != 0)
                {
                    ushort v = (ushort)(src[p] | src[p + 1] << 8);
                    len = (len + 1) >> 1;
                    for (int i = 0; i < len; i++, dst += 32)
                        Env.vram[dst] = v;
                    p += 2;
                }
                else
                {
                    System.Diagnostics.Debug.Assert((len & 1) == 0);
                    len >>= 1;
                    for (int i = 0; i < len; i++, dst += 32, p += 2)
                        Env.vram[dst] = (ushort)(src[p] | src[p + 1] << 8);  // WORD(*dst) = WORD(*p)
                }
            }
        }
    }

    // C: NMI_UpdateIRQGFX (lines 455-460)
    public static void NMI_UpdateIRQGFX()
    {
        if (Ram.nmi_flag_update_polyhedral != 0)
        {
            CopyToVram(0x5800, 0xe800, 0x800);
            Ram.nmi_flag_update_polyhedral = 0;
        }
    }
}
