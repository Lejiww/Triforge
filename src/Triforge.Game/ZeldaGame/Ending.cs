using System;
using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.ZeldaRtl;
using static Triforge.ZeldaGame.Player;
using static Triforge.ZeldaGame.Sprite;
using static Triforge.ZeldaGame.Dungeon;
using static Triforge.ZeldaGame.Overworld;
using static Triforge.ZeldaGame.LoadGfx;
using static Triforge.ZeldaGame.Misc;
using static Triforge.ZeldaGame.Messaging;
using static Triforge.ZeldaGame.PlayerOam;
using static Triforge.ZeldaGame.Hud;

namespace Triforge.ZeldaGame;

public static partial class Ending
{
    private static int _introStuckCounter;
    private static bool sign8(int v) => (v & 0x80) != 0;
    private static bool sign16(int v) => (v & 0x8000) != 0;

    // ending_which_dung at Ram.g_ram+0xcc (ushort)
    private static ushort ending_which_dung { get => BitConverter.ToUInt16(Ram.g_ram, 0xcc); set => BitConverter.GetBytes(value).CopyTo(Ram.g_ram, 0xcc); }
    // intro_sword macros
    private static ushort intro_sword_ypos { get => BitConverter.ToUInt16(Ram.g_ram, 0xc8); set => BitConverter.GetBytes(value).CopyTo(Ram.g_ram, 0xc8); }
    private static byte intro_sword_18 { get => Ram.g_ram[0xca]; set => Ram.g_ram[0xca] = value; }
    private static byte intro_sword_19 { get => Ram.g_ram[0xcb]; set => Ram.g_ram[0xcb] = value; }
    private static byte intro_sword_20 { get => Ram.g_ram[0xcc]; set => Ram.g_ram[0xcc] = value; }
    private static byte intro_sword_21 { get => Ram.g_ram[0xcd]; set => Ram.g_ram[0xcd] = value; }
    private static byte intro_sword_24 { get => Ram.g_ram[0xd0]; set => Ram.g_ram[0xd0] = value; }

    private static PrepOamCoordsRet g_ending_coords;

    // ========== Stubs for functions not yet ported ==========
    internal static void Text_GenerateMessagePointers()
    {
        // Port of messaging.c:Text_GenerateMessagePointers (8ed3eb)
        // Generates 24-bit SNES-style message pointers into g_ram for RAM compatibility.
        // The C reference notes: "This is not actually used. Only for ram compat."
        if (Messaging.JapaneseText.On) { Messaging.JapaneseText.Intro_CreateTextPointers(); return; }   // Japan 1.0: 02:8022
        if (VersionTables.Has("kTextMessagePointers"))
        {
            // another version's: its code's own pointers into its own text (RomData's, as its code makes them)
            byte[] own = VersionTables.Bytes("kTextMessagePointers", null);
            Array.Copy(own, 0, Ram.g_ram, Ram.kTextDialoguePointers_offset, own.Length);
            return;
        }
        MemBlk dialogue = TypeHelpers.FindIndexInMemblk(ZeldaRtl.Env.dialogue_blk, 1);
        uint p = 0x1c8000;
        int dst = Ram.kTextDialoguePointers_offset;
        for (int i = 0; i < 398; i++)
        {
            if (i == 359)
                p = 0xedf40;
            Ram.g_ram[dst] = (byte)p;
            Ram.g_ram[dst + 1] = (byte)(p >> 8);
            Ram.g_ram[dst + 2] = (byte)(p >> 16);
            dst += 3;
            MemBlk entry = TypeHelpers.FindIndexInMemblk(dialogue, i);
            p += (uint)entry.size + 1;
        }
    }
    private static void LoadItemGFXIntoWRAM4BPPBuffer() { LoadGfx.LoadItemGFXIntoWRAM4BPPBuffer(); }
    private static void DecompressAnimatedDungeonTiles(int tile) { LoadGfx.DecompressAnimatedDungeonTiles((byte)tile); }
    private static void Palette_FadeIntro2()
    {
        LoadGfx.PaletteFilter_RestoreAdditive(0x40, 0xc0);
        LoadGfx.PaletteFilter_RestoreAdditive(0x40, 0xc0);
        // C: BYTE(palette_filter_countdown) -= 1 — only modifies the low byte
        Ram.g_ram[0xC007] = (byte)(Ram.g_ram[0xC007] - 1);
        flag_update_cgram_in_nmi++;
    }
    private static void Palette_Load_OWBG2() { LoadGfx.Palette_Load_OWBG2(); }
    private static void Sprite_SpawnBatCrashCutscene()
    {
        // Port of sprite_main.c:Sprite_SpawnBatCrashCutscene (9af6f5)
        Sprite.SpriteSpawnInfo info;
        int j = Sprite.Sprite_SpawnDynamically(0, 0x37, out info);
        if (j >= 0)
        {
            sprite_y_vel[j] = 0;
            sprite_B[j] = 0;
            sprite_D[j] = 0;
            sprite_floor[j] = 0;
            sprite_subtype2[j] = 1;
            sprite_flags2[j] = 1;
            sprite_flags3[j] = 1;
            sprite_oam_flags[j] = 1;
            sprite_x_lo[j] = 204;
            sprite_x_hi[j] = 7;
            sprite_y_lo[j] = 50;
            sprite_y_hi[j] = 6;
            sprite_defl_bits[j] = 128;
        }
    }
    private static void Overworld_LoadAreaPalettesEx(int a) { LoadGfx.Overworld_LoadAreaPalettesEx((byte)a); }
    private static void PaletteFilter_BlindingWhiteTriforce()
    {
        LoadGfx.PaletteFilter_RestoreAdditive(0x40, 0x200);
        LoadGfx.PaletteFilter_StartBlindingWhite();
    }
    // ========== LOOKUP TABLES ==========

    private static ushort[] kPolyhedralPalette => VersionTables.Words("kPolyhedralPalette", kPolyhedralPalette_Own);
    private static readonly ushort[] kPolyhedralPalette_Own = { 0, 0x14d, 0x1b0, 0x1f3, 0x256, 0x279, 0x2fd, 0x35f };
    private static readonly sbyte[] kIntroSprite0_Xvel = { 1, 0, -1 };
    private static readonly sbyte[] kIntroSprite0_Yvel = { -1, 1, -1 };
    // the title's sparkles beside its logo, a version's own (VersionTables)
    private static byte[] kIntroSprite3_X => VersionTables.Bytes("kIntroSprite3_X", kIntroSprite3_X_Own);
    private static byte[] kIntroSprite3_Y => VersionTables.Bytes("kIntroSprite3_Y", kIntroSprite3_Y_Own);
    private static readonly byte[] kIntroSprite3_X_Own = { 0xc2, 0x98, 0x6f, 0x34 };
    private static readonly byte[] kIntroSprite3_Y_Own = { 0x7c, 0x54, 0x7c, 0x57 };
    private static readonly byte[] kIntroSprite3_State = { 0, 1, 2, 3, 2, 1, 0xff, 0xff };
    private static readonly byte[] kTriforce_Xfinal = { 0x59, 0x5f, 0x67 };
    private static readonly byte[] kTriforce_Yfinal = { 0x74, 0x68, 0x74 };

    private static readonly ushort[] kEndingSprites_X = {
        0x1e0, 0x200, 0x1ed, 0x203, 0x1da, 0x216, 0x1c8, 0x228, 0x1c0, 0x1e0, 0x208, 0x228,
        0xf8, 0xf0, 0x278, 0x298, 0x1e0, 0x200, 0x220, 0x288, 0x1e2,
        0xe0, 0x150, 0xe8, 0x168, 0x128, 0x170, 0x170,
        0x335, 0x335, 0x300, 0xb8, 0xce, 0xac, 0xc4,
        0x3b0, 0x390, 0x3d0, 0xf8, 0xc8, 0x80,
        0xf8, 0xf8, 0xf8, 0xf8, 0xf8, 0xe8, 0xf8, 0xd8, 0xf8, 0xc8, 0x108,
        0x70, 0x70, 0x70, 0x68, 0x88, 0x70,
        0x40, 0x70, 0x4f, 0x61, 0x37, 0x79,
        0xc8, 0x278, 0x258, 0x1d8, 0x1c8, 0x188, 0x270, 0x180,
        0x2e8, 0x270, 0x270, 0x2a0, 0x2a0, 0x2a4, 0x2fc,
        0x76, 0x73, 0x76, 0x0, 0xd0, 0x80,
    };
    private static readonly ushort[] kEndingSprites_Y = {
        0x158, 0x158, 0x138, 0x138, 0x140, 0x140, 0x150, 0x150, 0x120, 0x120, 0x120, 0x120,
        0x60, 0x37, 0xc2, 0xc2, 0x16b, 0x16c, 0x16b, 0xb8, 0x16b,
        0x80, 0x60, 0x146, 0x146, 0x1c6, 0x70, 0x70,
        0x128, 0x128, 0x16f, 0xf5, 0xfc, 0x10d, 0x10d,
        0x40, 0x40, 0x40, 0x150, 0x158, 0xf4,
        0x120, 0x120, 0x120, 0x120, 0x120, 0x108, 0x100, 0xd8, 0xd8, 0xf0, 0xf0,
        0x3c, 0x3c, 0x3c, 0x90, 0x80, 0x3c,
        0x16c, 0x16c, 0x174, 0x174, 0x175, 0x175,
        0x250, 0x2b0, 0x2b0, 0x2a0, 0x2b0, 0x2b0, 0x2b8, 0xd8,
        0x24b, 0x1b0, 0x1c8, 0x1c8, 0x1b0, 0x230, 0x230,
        0x8b, 0x83, 0x85, 0x2c, 0xf8, 0x100,
    };
    private static readonly byte[] kEndingSprites_Idx = { 0, 12, 14, 21, 28, 31, 35, 38, 40, 41, 52, 58, 64, 71, 72, 79, 85 };

    private static readonly ushort[] kEnding1_TargetScrollY = { 0x6f2, 0x210, 0x72c, 0xc00, 0x10c, 0xa9b, 0x10, 0x510, 0x89, 0xa8e, 0x222c, 0x2510, 0x826, 0x5c, 0x20a, 0x30 };
    private static readonly ushort[] kEnding1_TargetScrollX = { 0x77f, 0x480, 0x193, 0xaa, 0x878, 0x847, 0x4fd, 0xc57, 0x40f, 0x478, 0xa00, 0x200, 0x201, 0xaa1, 0x26f, 0 };
    private static readonly sbyte[] kEnding1_Yvel = { -1, -1, 1, -1, 1, 1, 0, 1, 0, -1, -1, 0, 0, 0, 1, -1 };
    private static readonly sbyte[] kEnding1_Xvel = { 0, 0, -1, 0, 0, -1, 1, 0, -1, 0, 0, 0, 1, -1, 1, 0 };

    private static readonly ushort[] kEnding_Tab1 = {
        0x1000, 2, 0x1002, 0x1012, 0x1004, 0x1006, 0x1010, 0x1014, 0x100a,
        0x1016, 0x5d, 0x64, 0x100e, 0x1008, 0x1018, 0x180
    };
    private static readonly byte[] kEnding_SpritePack = {
        0x28, 0x46, 0x27, 0x2e, 0x2b, 0x2b, 0xe, 0x2c, 0x1a, 0x29, 0x47, 0x28, 0x27, 0x28, 0x2a, 0x28, 0x2d,
    };
    private static readonly byte[] kEnding_SpritePal = {
        1, 0x40, 1, 4, 1, 1, 1, 0x11, 1, 1, 0x47, 0x40, 1, 1, 1, 1, 1,
    };

    private static readonly byte[] kHealthAfterDeath = {
        0x18, 0x18, 0x18, 0x18, 0x18, 0x20, 0x20, 0x28, 0x28, 0x30, 0x30, 0x38, 0x38, 0x38, 0x40, 0x40,
        0x40, 0x48, 0x48, 0x48, 0x50,
    };

    // Function pointer arrays replaced with Action arrays
    private static readonly Action[] kEndSequence0_Funcs = {
        Credits_LoadScene_Overworld_PrepGFX,
        Credits_LoadScene_Overworld_Overlay,
        Credits_LoadScene_Overworld_LoadMap,
    };

    private static readonly Action[] kEndSequence_Funcs = {
        Credits_LoadNextScene_Overworld, Credits_ScrollScene_Overworld,
        Credits_LoadNextScene_Dungeon, Credits_ScrollScene_Dungeon,
        Credits_LoadNextScene_Overworld, Credits_ScrollScene_Overworld,
        Credits_LoadNextScene_Overworld, Credits_ScrollScene_Overworld,
        Credits_LoadNextScene_Overworld, Credits_ScrollScene_Overworld,
        Credits_LoadNextScene_Overworld, Credits_ScrollScene_Overworld,
        Credits_LoadNextScene_Overworld, Credits_ScrollScene_Overworld,
        Credits_LoadNextScene_Overworld, Credits_ScrollScene_Overworld,
        Credits_LoadNextScene_Overworld, Credits_ScrollScene_Overworld,
        Credits_LoadNextScene_Overworld, Credits_ScrollScene_Overworld,
        Credits_LoadNextScene_Dungeon, Credits_ScrollScene_Dungeon,
        Credits_LoadNextScene_Dungeon, Credits_ScrollScene_Dungeon,
        Credits_LoadNextScene_Overworld, Credits_ScrollScene_Overworld,
        Credits_LoadNextScene_Overworld, Credits_ScrollScene_Overworld,
        Credits_LoadNextScene_Overworld, Credits_ScrollScene_Overworld,
        Credits_LoadNextScene_Overworld, Credits_ScrollScene_Overworld,
        EndSequence_32,
        Credits_BrightenTriangles,
        Credits_FadeColorAndBeginAnimating,
        Credits_StopCreditsScroll,
        Credits_FadeAndDisperseTriangles,
        Credits_FadeInTheEnd,
        Credits_HangForever,
    };

    // ========== INTRO FUNCTIONS ==========

    public static void Intro_SetupScreen()
    {
        nmi_disable_core_updates = 0x80;
        EnableForceBlank();
        TM_copy = 16;
        TS_copy = 0;
        Intro_InitializeBackgroundSettings();
        CGWSEL_copy = 0x20;
        load_chr_halfslot_even_odd = 20;
        Overworld.Graphics_LoadChrHalfSlot();
        load_chr_halfslot_even_odd = 0;
        Dungeon.LoadOWMusicIfNeeded();

        for (int i = 0; i < 17; i++)
            Set_main_palette_buffer(144 + i, 0x7fff);

        for (int i = 0; i < 17; i++)
            Env.vram[0x27f0 + i] = 0;

        // Reset BG scroll offsets to 0 so the title screen is centered.
        // On real SNES hardware these are 0 at boot; in the C# port they
        // may retain stale values from gameplay if returning to the intro.
        BG1HOFS_copy = BG1HOFS_copy2 = 0;
        BG1VOFS_copy = BG1VOFS_copy2 = 0;
        BG2HOFS_copy = BG2HOFS_copy2 = 0;
        BG2VOFS_copy = BG2VOFS_copy2 = 0;

        R16 = 0x1ffe;
        R18 = 0x1bfe;
    }

    public static void Intro_LoadTextPointersAndPalettes()
    {
        Text_GenerateMessagePointers();
        Overworld_LoadAllPalettes();
    }

    public static void Intro_InitializeBackgroundSettings()
    {
        BGMODE_copy = 9;
        MOSAIC_copy = 0;
        PpuWrite(0x07, 0x13); // BG1SC
        PpuWrite(0x08, 3);    // BG2SC
        PpuWrite(0x09, 0x63); // BG3SC
        CGADSUB_copy = 32;
        COLDATA_copy0 = 32;
        COLDATA_copy1 = 64;
        COLDATA_copy2 = 128;
    }

    public static void Polyhedral_InitializeThread()
    {
        byte[] kPolyThreadInit = { 9, 0, 0x1f, 0, 0, 0, 0, 0, 0, 0x30, 0x1d, 0xf8, 9 };
        Array.Clear(Ram.g_ram, 0x1f00, 256);
        thread_other_stack = 0x1f31;
        Array.Copy(kPolyThreadInit, 0, Ram.g_ram, 0x1f32, 13);
    }

    public static void Module00_Intro()
    {
        if (GameCode.Has(CodeDifference.TitleWithoutSword))
        {
            Module00_Intro_TitleCard();
            return;
        }
        byte skip_at = (byte)((enhanced_features0 & Features.kFeatures0_SkipIntroOnKeypress) != 0 ||
                              GameCode.Has(CodeDifference.IntroSkippedFromItsFourthStep) ? 4 : 8);

        if (submodule_index >= skip_at && ((filtered_joypad_L & 0xc0 | filtered_joypad_H) & 0xd0) != 0)
        {
            FadeMusicAndResetSRAMMirror();
            return;
        }
        switch (submodule_index)
        {
            case 0: Intro_Init(); break;
            case 1: Intro_Init_Continue(); break;
            case 10:
            case 2: Intro_InitializeTriforcePolyThread(); break;
            case 3: case 4: case 9: case 11: Intro_HandleAllTriforceAnimations(); break;
            case 5: IntroZeldaFadein(); break;
            case 6: Intro_SwordComingDown(); break;
            case 7: Intro_FadeInBg(); break;
            case 8: Intro_WaitPlayer(); break;
        }
    }

    public static void Intro_Init()
    {
        Intro_SetupScreen();
        INIDISP_copy = 15;
        subsubmodule_index = 0;
        flag_update_cgram_in_nmi++;
        submodule_index++;
        sound_effect_2 = 10;
        Intro_Init_Continue();
    }

    public static void Intro_Init_Continue()
    {
        if (Messaging.JapaneseText.On) { Intro_InitializeMemory_WithFont(); return; }   // Japan 1.0: 12 steps (0C:C17C)
        Intro_DisplayLogo();
        int t = subsubmodule_index++;
        if (t >= 11)
        {
            if (--INIDISP_copy != 0) return;
            Intro_InitializeMemory_darken();
            return;
        }
        switch (t)
        {
            case 0: case 1: case 2: case 3: case 4: case 5: case 6: case 7:
                Intro_Clear1kbBlocksOfWRAM(); break;
            case 8: Intro_LoadTextPointersAndPalettes(); break;
            case 9: LoadItemGFXIntoWRAM4BPPBuffer(); break;
            case 10: LoadFollowerGraphics(); break;
        }
    }

    public static void Intro_Clear1kbBlocksOfWRAM()
    {
        ushort i = R16;
        do
        {
            for (int j = 0; j < 15; j++)
            {
                int addr = 0x2000 + i + j * 0x2000;
                if (addr + 1 < Ram.g_ram.Length)
                { Ram.g_ram[addr] = 0; Ram.g_ram[addr + 1] = 0; }
            }
        } while ((i -= 2) != R18);
        R16 = i;
        R18 = (ushort)(i - 0x400);
    }

    public static void Intro_InitializeMemory_darken()
    {
        EnableForceBlank();
        EraseTileMaps_normal();
        main_tile_theme_index = 35;
        sprite_graphics_index = 125;
        aux_tile_theme_index = 81;
        misc_sprites_graphics_index = 8;
        LoadDefaultGraphics();
        InitializeTilesets();
        DecompressAnimatedDungeonTiles(0x5d);
        bg_tile_animation_countdown = 2;
        Ram.g_ram[0x8A] = 0; // BYTE(overworld_screen_index)
        palette_main_indoors = 0;
        overworld_palette_aux3_bp7_lo = 0;
        R16 = 0;
        R18 = 0;
        darkening_or_lightening_screen = 2;
        palette_filter_countdown = 31;
        mosaic_target_level = 0;
        submodule_index++;
    }

    public static void IntroZeldaFadein()
    {
        Intro_HandleAllTriforceAnimations();
        if ((frame_counter & 1) == 0) return;
        Palette_FadeIntroOneStep();
        if ((byte)palette_filter_countdown == 0)
        {
            subsubmodule_index = 42;
            submodule_index++;
            Intro_SetupSwordAndIntroFlash();
        }
        else if ((byte)palette_filter_countdown == 13)
        {
            TM_copy = 0x15;
            TS_copy = 0;
        }
    }

    public static void Intro_FadeInBg()
    {
        Intro_PeriodicSwordAndIntroFlash();
        Intro_HandleAllTriforceAnimations();
        if ((byte)palette_filter_countdown != 0)
        {
            if ((frame_counter & 1) != 0) Palette_FadeIntro2();
        }
        else
        {
            if (((filtered_joypad_L & 0xc0 | filtered_joypad_H) & 0xd0) != 0)
                FadeMusicAndResetSRAMMirror();
            else { if (--subsubmodule_index == 0) submodule_index++; }
        }
    }

    public static void Intro_SwordComingDown()
    {
        Intro_HandleAllTriforceAnimations();
        intro_did_run_step = 0;
        is_nmi_thread_active = 0;
        Intro_PeriodicSwordAndIntroFlash();
        if (--subsubmodule_index == 0)
        {
            submodule_index++;
            if (GameCode.Has(CodeDifference.IntroBackgroundWaitsHalf))
                subsubmodule_index = 0x80;   // the next step's wait (the C: 256 frames)
            CGWSEL_copy = 2;
            CGADSUB_copy = 0x22;
            palette_filter_countdown = 31;
            TS_copy = 2;
        }
    }

    public static void Intro_WaitPlayer()
    {
        Intro_HandleAllTriforceAnimations();
        intro_did_run_step = 0;
        is_nmi_thread_active = 0;
        Intro_PeriodicSwordAndIntroFlash();
        if (--subsubmodule_index == 0 && !GameHost.Menus.TitleStays())   // port: a mod may keep the title up
        {
            // Transition to attract mode (module 20) like the C reference
            Ram.submodule_index++;
            Ram.main_module_index = 20;
            Ram.submodule_index = 0;
            Ram.g_ram[0x22] = 0; // BYTE(link_x_coord)
        }
    }

    public static void FadeMusicAndResetSRAMMirror()
    {
        irq_flag = 255;
        TM_copy = 0x15;
        TS_copy = 0;
        player_is_indoors = 0;
        music_control = 0xf1;
        SetBackdropcolorBlack();

        Array.Clear(Ram.g_ram, 0x20, 0x70); // memset(&link_y_coord, 0, 0x70)
        Array.Clear(Ram.g_ram, save_dung_info_offset, 256 * 5); // memset(save_dung_info, 0, 256 * 5)

        main_module_index = 1;
        death_var4 = 1;
        submodule_index = 0;
    }

    public static void Intro_InitializeTriforcePolyThread()
    {
        misc_sprites_graphics_index = 8;
        LoadCommonSprites();
        Intro_InitGfx_Helper();
        Set_intro_sprite_isinited(0, 1);
        Set_intro_sprite_isinited(1, 1);
        Set_intro_sprite_isinited(2, 1);
        Set_intro_sprite_subtype(0, 0);
        Set_intro_sprite_subtype(1, 0);
        Set_intro_sprite_subtype(2, 0);
        Set_intro_sprite_isinited(4, 1);
        Set_intro_sprite_subtype(4, 2);
        INIDISP_copy = 15;
        submodule_index++;
    }

    /// <summary>The line of the screen the title's polyhedron is drawn from (virq_trigger); a PAL version's own.</summary>
    private static readonly byte[] kVirqTrigger_Title = { 0x90 };

    public static void Intro_InitGfx_Helper()
    {
        Polyhedral_InitializeThread();
        LoadTriforceSpritePalette();
        virq_trigger = VersionTables.Bytes("kVirqTrigger_Title", kVirqTrigger_Title)[0];   // (a PAL version's own line)
        poly_config1 = 255;
        poly_base_x = 32;
        poly_base_y = 32;
        Ram.g_ram[0x1F08] = 32; // BYTE(poly_var1)
        poly_a = 0xA0;
        poly_b = 0x60;
        poly_config_color_mode = 1;
        poly_which_model = 1;
        is_nmi_thread_active = 1;
        intro_did_run_step = 1;
        Array.Clear(Ram.g_ram, 0x1E00, 7 * 16); // memset(&intro_step_index, 0, 7*16)
    }

    public static void LoadTriforceSpritePalette()
    {
        for (int i = 0; i < 8; i++)
            Set_main_palette_buffer(0xd0 + i, kPolyhedralPalette[i]);
        flag_update_cgram_in_nmi++;
    }

    public static void Intro_HandleAllTriforceAnimations()
    {
        intro_frame_ctr++;
        Intro_AnimateTriforce();
        Scene_AnimateEverySprite();
    }

    public static void Scene_AnimateEverySprite()
    {
        intro_sprite_alloc = 0x800;
        for (int k = 7; k >= 0; k--)
            Intro_AnimOneObj(k);
    }

    public static void Intro_AnimateTriforce()
    {
        is_nmi_thread_active = 1;
        if (intro_did_run_step == 0)
        {
            Intro_RunStep();
            intro_did_run_step = 1;
        }
    }

    public static void Intro_RunStep()
    {
        switch (intro_step_index)
        {
            case 0:
                if (++Ram.g_ram[0x1E01] == 64) // intro_step_timer
                    intro_step_index++;
                poly_b += 5; poly_a += 3;
                break;
            case 1:
                if (poly_config1 < 2) { poly_config1 = 0; intro_step_index++; Ram.g_ram[0x1E01] = 64; return; }
                poly_config1 -= 2;
                poly_b += 5; poly_a += 3;
                if (poly_config1 < 225) submodule_index = 4;
                if (poly_config1 == VersionTables.Byte("kIntroTitleMusicAt", 113)) music_control = 1;
                break;
            case 2:
                if (--Ram.g_ram[0x1E01] == 0) { intro_step_index++; }
                else { poly_b += 5; poly_a += 3; }
                break;
            case 3:
                if (poly_b >= 250 && poly_a >= 252) { intro_step_index++; Ram.g_ram[0x1E01] = 32; }
                else { poly_b += 5; poly_a += 3; }
                break;
            case 4:
                poly_b = 0; poly_a = 0;
                if (--Ram.g_ram[0x1E01] == 0)
                {
                    intro_step_index++;
                    Set_intro_sprite_isinited(5, 1);
                    Set_intro_sprite_subtype(5, 3);
                    TM_copy = 0x10; TS_copy = 5;
                    CGWSEL_copy = 2; CGADSUB_copy = 0x31;
                    subsubmodule_index = 0;
                    flag_update_cgram_in_nmi++;
                    nmi_load_bg_from_vram = 3;
                    submodule_index++;
                }
                break;
        }
    }

    public static void Intro_AnimOneObj(int k)
    {
        switch (Get_intro_sprite_isinited(k))
        {
            case 0: break;
            case 1:
                switch (Get_intro_sprite_subtype(k))
                {
                    case 0: Intro_SpriteType_A_0(k); break;
                    case 1: if (GameCode.Has(CodeDifference.TitleWithoutSword)) InitializeSceneSprite_TitleCard(k); else EXIT_0CCA90(k); break;
                    case 2: InitializeSceneSprite_Copyright(k); break;
                    case 3: InitializeSceneSprite_Sparkle(k); break;
                    case 4: case 5: case 6: InitializeSceneSprite_TriforceRoomTriangle(k); break;
                    case 7: InitializeSceneSprite_CreditsTriangle(k); break;
                }
                break;
            case 2:
                switch (Get_intro_sprite_subtype(k))
                {
                    case 0: Intro_SpriteType_B_0(k); break;
                    case 1: if (GameCode.Has(CodeDifference.TitleWithoutSword)) AnimateSceneSprite_TitleCard(k); else EXIT_0CCA90(k); break;
                    case 2: AnimateSceneSprite_Copyright(k); break;
                    case 3: AnimateSceneSprite_Sparkle(k); break;
                    case 4: case 5: case 6: Intro_SpriteType_B_456(k); break;
                    case 7: AnimateSceneSprite_CreditsTriangle(k); break;
                }
                break;
        }
    }

    public static void Intro_SpriteType_A_0(int k)
    {
        short[] kIntroSprite0_X = { -38, 95, 230 };
        short[] kIntroSprite0_Y = { 200, -67, 200 };
        Set_intro_x_lo(k, (byte)kIntroSprite0_X[k]);
        Set_intro_x_hi(k, (byte)(kIntroSprite0_X[k] >> 8));
        Set_intro_y_lo(k, (byte)kIntroSprite0_Y[k]);
        Set_intro_y_hi(k, (byte)(kIntroSprite0_Y[k] >> 8));
        Ram.g_ram[intro_x_vel_offset + k] = (byte)kIntroSprite0_Xvel[k];
        Ram.g_ram[intro_y_vel_offset + k] = (byte)kIntroSprite0_Yvel[k];
        Set_intro_sprite_isinited(k, (byte)(Get_intro_sprite_isinited(k) + 1));
    }

    public static void Intro_SpriteType_B_0(int k)
    {
        byte[] kIntroSprite0_XLimit = { 75, 95, 117 };
        byte[] kIntroSprite0_YLimit = VersionTables.Bytes("kIntroSprite0_YLimit", new byte[] { 88, 48, 88 });   // (a version's title: its own)

        AnimateSceneSprite_DrawTriangle(k);
        AnimateSceneSprite_MoveTriangle(k);
        if (intro_step_index != 5)
        {
            if ((intro_frame_ctr & 31) == 0)
            {
                Ram.g_ram[intro_x_vel_offset + k] = (byte)(Ram.g_ram[intro_x_vel_offset + k] + kIntroSprite0_Xvel[k]);
                Ram.g_ram[intro_y_vel_offset + k] = (byte)(Ram.g_ram[intro_y_vel_offset + k] + kIntroSprite0_Yvel[k]);
            }
            if (Get_intro_x_lo(k) == kIntroSprite0_XLimit[k]) Ram.g_ram[intro_x_vel_offset + k] = 0;
            if (Get_intro_y_lo(k) == kIntroSprite0_YLimit[k]) Ram.g_ram[intro_y_vel_offset + k] = 0;
        }
        else
        {
            Ram.g_ram[intro_x_vel_offset + k] = 0;
            Ram.g_ram[intro_y_vel_offset + k] = 0;
        }
    }

    // IntroSpriteEnt: (sbyte x, sbyte y, byte charnum, byte flags, byte ext)
    private static void AnimateSceneSprite_AddObjectsToOamBuffer(int k, sbyte[] data, int offset, int num)
    {
        // C reference: ending.c line 981-989
        ushort x = (ushort)(Get_intro_x_hi(k) << 8 | Get_intro_x_lo(k));
        ushort y = (ushort)(Get_intro_y_hi(k) << 8 | Get_intro_y_lo(k));
        int oamAddr = intro_sprite_alloc;
        intro_sprite_alloc = (ushort)(intro_sprite_alloc + num * 4);
        for (int i = 0; i < num; i++)
        {
            int idx = offset + i * 5;
            ushort sx = (ushort)(x + (sbyte)data[idx + 0]);
            ushort sy = (ushort)(y + (sbyte)data[idx + 1]);
            byte charnum = (byte)data[idx + 2];
            byte flags = (byte)data[idx + 3];
            byte ext = (byte)data[idx + 4];
            // SetOamHelper0 equivalent: clip Y if offscreen
            byte finalY = (byte)(((ushort)(sy + 0x10) < 0x100) ? sy : 0xf0);
            int addr = oamAddr + i * 4;
            Ram.g_ram[addr + 0] = (byte)sx;
            Ram.g_ram[addr + 1] = finalY;
            Ram.g_ram[addr + 2] = charnum;
            Ram.g_ram[addr + 3] = flags;
            // Extended OAM: oamAddr is absolute RAM, oam_buf starts at 0x800
            int oamIdx = (addr - 0x800) / 4;
            if (oamIdx >= 0 && oamIdx < 128)
                Ram.g_ram[0xA20 + oamIdx] = (byte)(ext | (sx >> 8 & 1));
        }
    }

    // Packed IntroSpriteEnt arrays: (sbyte x, sbyte y, byte charnum, byte flags, byte ext)
    private static readonly sbyte[] kIntroSprite0_Left_Ents = {
          0,  0, unchecked((sbyte)0x80), 0x1b, 2,   16,  0, unchecked((sbyte)0x82), 0x1b, 2,
         32,  0, unchecked((sbyte)0x84), 0x1b, 2,   48,  0, unchecked((sbyte)0x86), 0x1b, 2,
          0, 16, unchecked((sbyte)0xa0), 0x1b, 2,   16, 16, unchecked((sbyte)0xa2), 0x1b, 2,
         32, 16, unchecked((sbyte)0xa4), 0x1b, 2,   48, 16, unchecked((sbyte)0xa6), 0x1b, 2,
          0, 32, unchecked((sbyte)0x88), 0x1b, 2,   16, 32, unchecked((sbyte)0x8a), 0x1b, 2,
         32, 32, unchecked((sbyte)0x8c), 0x1b, 2,   48, 32, unchecked((sbyte)0x8e), 0x1b, 2,
          0, 48, unchecked((sbyte)0xa8), 0x1b, 2,   16, 48, unchecked((sbyte)0xaa), 0x1b, 2,
         32, 48, unchecked((sbyte)0xac), 0x1b, 2,   48, 48, unchecked((sbyte)0xae), 0x1b, 2,
    };
    private static readonly sbyte[] kIntroSprite0_Right_Ents = {
         48,  0, unchecked((sbyte)0x80), 0x5b, 2,   32,  0, unchecked((sbyte)0x82), 0x5b, 2,
         16,  0, unchecked((sbyte)0x84), 0x5b, 2,    0,  0, unchecked((sbyte)0x86), 0x5b, 2,
         48, 16, unchecked((sbyte)0xa0), 0x5b, 2,   32, 16, unchecked((sbyte)0xa2), 0x5b, 2,
         16, 16, unchecked((sbyte)0xa4), 0x5b, 2,    0, 16, unchecked((sbyte)0xa6), 0x5b, 2,
         48, 32, unchecked((sbyte)0x88), 0x5b, 2,   32, 32, unchecked((sbyte)0x8a), 0x5b, 2,
         16, 32, unchecked((sbyte)0x8c), 0x5b, 2,    0, 32, unchecked((sbyte)0x8e), 0x5b, 2,
         48, 48, unchecked((sbyte)0xa8), 0x5b, 2,   32, 48, unchecked((sbyte)0xaa), 0x5b, 2,
         16, 48, unchecked((sbyte)0xac), 0x5b, 2,    0, 48, unchecked((sbyte)0xae), 0x5b, 2,
    };
    private static readonly sbyte[] kIntroSprite2_Ents = {
         0, 0, 0x40, 0x0a, 0,    8, 0, 0x41, 0x0a, 0,
        16, 0, 0x42, 0x0a, 0,   24, 0, 0x68, 0x0a, 0,
        32, 0, 0x41, 0x0a, 0,   40, 0, 0x42, 0x0a, 0,
        48, 0, 0x43, 0x0a, 0,   56, 0, 0x44, 0x0a, 0,
        64, 0, 0x50, 0x0a, 0,   72, 0, 0x51, 0x0a, 0,
        80, 0, 0x52, 0x0a, 0,   88, 0, 0x53, 0x0a, 0,
        96, 0, 0x54, 0x0a, 0,
    };
    private static readonly sbyte[] kIntroSprite3_Ents = {
         0,  0, unchecked((sbyte)0x80), 0x34, 0,
         0,  0, unchecked((sbyte)0xb7), 0x34, 0,
        -4, -3, 0x64, 0x38, 2,
        -4, -3, 0x62, 0x34, 2,
    };

    public static void AnimateSceneSprite_DrawTriangle(int k)
    {
        // C reference: ending.c AnimateSceneSprite_DrawTriangle lines 845-883
        AnimateSceneSprite_AddObjectsToOamBuffer(k, k == 2
            ? VersionTables.SBytes("kIntroSprite0_Right_Ents", kIntroSprite0_Right_Ents)
            : VersionTables.SBytes("kIntroSprite0_Left_Ents", kIntroSprite0_Left_Ents), 0, 16);   // (a version's own flags)
    }

    public static void AnimateSceneSprite_Copyright(int k)
    {
        // C reference: ending.c AnimateSceneSprite_Copyright lines 937-954
        sbyte[] ents = VersionTables.SBytes("kIntroSprite2_Ents", kIntroSprite2_Ents);   // the copyright line, a version's own
        AnimateSceneSprite_AddObjectsToOamBuffer(k, ents, 0, ents.Length / 5);
    }

    public static void AnimateSceneSprite_MoveTriangle(int k)
    {
        if (Ram.g_ram[intro_x_vel_offset + k] != 0)
        {
            uint t = (uint)(Get_intro_x_subpixel(k) + (Get_intro_x_lo(k) << 8) + (Get_intro_x_hi(k) << 16) + ((sbyte)Ram.g_ram[intro_x_vel_offset + k] << 4));
            Set_intro_x_subpixel(k, (byte)t);
            Set_intro_x_lo(k, (byte)(t >> 8));
            Set_intro_x_hi(k, (byte)(t >> 16));
        }
        if (Ram.g_ram[intro_y_vel_offset + k] != 0)
        {
            uint t = (uint)(Get_intro_y_subpixel(k) + (Get_intro_y_lo(k) << 8) + (Get_intro_y_hi(k) << 16) + ((sbyte)Ram.g_ram[intro_y_vel_offset + k] << 4));
            Set_intro_y_subpixel(k, (byte)t);
            Set_intro_y_lo(k, (byte)(t >> 8));
            Set_intro_y_hi(k, (byte)(t >> 16));
        }
    }

    private static readonly byte[] kIntroCopyright_X = { 76 };

    public static void EXIT_0CCA90(int k)
    {  // 8cc84f
        // empty
    }

    public static void InitializeSceneSprite_Copyright(int k)
    {
        Set_intro_x_lo(k, VersionTables.Bytes("kIntroCopyright_X", kIntroCopyright_X)[0]); Set_intro_x_hi(k, 0);
        Set_intro_y_lo(k, 184); Set_intro_y_hi(k, 0);
        Set_intro_sprite_isinited(k, (byte)(Get_intro_sprite_isinited(k) + 1));
    }

    public static void InitializeSceneSprite_Sparkle(int k)
    {
        int j = intro_frame_ctr >> 5 & 3;
        Set_intro_x_lo(k, kIntroSprite3_X[j]); Set_intro_x_hi(k, 0);
        Set_intro_y_lo(k, kIntroSprite3_Y[j]); Set_intro_y_hi(k, 0);
        Set_intro_sprite_isinited(k, (byte)(Get_intro_sprite_isinited(k) + 1));
    }

    public static void AnimateSceneSprite_Sparkle(int k)
    {
        // C reference: ending.c AnimateSceneSprite_Sparkle lines 965-978
        byte state = Get_intro_sprite_state(k);
        if (state < 4)
            AnimateSceneSprite_AddObjectsToOamBuffer(k, kIntroSprite3_Ents, state * 5, 1);

        Set_intro_sprite_state(k, kIntroSprite3_State[intro_frame_ctr >> 2 & 7]);
        int j = intro_frame_ctr >> 5 & 3;
        Set_intro_x_lo(k, kIntroSprite3_X[j]);
        Set_intro_y_lo(k, kIntroSprite3_Y[j]);
    }

    public static void InitializeSceneSprite_TriforceRoomTriangle(int k)
    {
        short[] kIntroTriforce_X = { 0x4e, 0x5f, 0x72 };
        short[] kIntroTriforce_Y = { 0x9c, 0x9c, 0x9c };
        sbyte[] kIntroTriforce_Xvel = { -2, 0, 2 };
        sbyte[] kIntroTriforce_Yvel = { 4, -4, 4 };
        Set_intro_x_lo(k, (byte)kIntroTriforce_X[k]); Set_intro_x_hi(k, 0);
        Set_intro_y_lo(k, (byte)kIntroTriforce_Y[k]); Set_intro_y_hi(k, 0);
        Ram.g_ram[intro_x_vel_offset + k] = (byte)kIntroTriforce_Xvel[k];
        Ram.g_ram[intro_y_vel_offset + k] = (byte)kIntroTriforce_Yvel[k];
        Set_intro_sprite_isinited(k, (byte)(Get_intro_sprite_isinited(k) + 1));
    }

    // OAM data for Intro_CopySpriteType4ToOam (triforce room triangles)
    private static readonly sbyte[] kIntroTriforceOam_Left = {
          0,  0, unchecked((sbyte)0x80), 0x2b, 2,   16,  0, unchecked((sbyte)0x82), 0x2b, 2,
         32,  0, unchecked((sbyte)0x84), 0x2b, 2,   48,  0, unchecked((sbyte)0x86), 0x2b, 2,
          0, 16, unchecked((sbyte)0xa0), 0x2b, 2,   16, 16, unchecked((sbyte)0xa2), 0x2b, 2,
         32, 16, unchecked((sbyte)0xa4), 0x2b, 2,   48, 16, unchecked((sbyte)0xa6), 0x2b, 2,
          0, 32, unchecked((sbyte)0x88), 0x2b, 2,   16, 32, unchecked((sbyte)0x8a), 0x2b, 2,
         32, 32, unchecked((sbyte)0x8c), 0x2b, 2,   48, 32, unchecked((sbyte)0x8e), 0x2b, 2,
          0, 48, unchecked((sbyte)0xa8), 0x2b, 2,   16, 48, unchecked((sbyte)0xaa), 0x2b, 2,
         32, 48, unchecked((sbyte)0xac), 0x2b, 2,   48, 48, unchecked((sbyte)0xae), 0x2b, 2,
    };
    private static readonly sbyte[] kIntroTriforceOam_Right = {
         48,  0, unchecked((sbyte)0x80), 0x6b, 2,   32,  0, unchecked((sbyte)0x82), 0x6b, 2,
         16,  0, unchecked((sbyte)0x84), 0x6b, 2,    0,  0, unchecked((sbyte)0x86), 0x6b, 2,
         48, 16, unchecked((sbyte)0xa0), 0x6b, 2,   32, 16, unchecked((sbyte)0xa2), 0x6b, 2,
         16, 16, unchecked((sbyte)0xa4), 0x6b, 2,    0, 16, unchecked((sbyte)0xa6), 0x6b, 2,
         48, 32, unchecked((sbyte)0x88), 0x6b, 2,   32, 32, unchecked((sbyte)0x8a), 0x6b, 2,
         16, 32, unchecked((sbyte)0x8c), 0x6b, 2,    0, 32, unchecked((sbyte)0x8e), 0x6b, 2,
         48, 48, unchecked((sbyte)0xa8), 0x6b, 2,   32, 48, unchecked((sbyte)0xaa), 0x6b, 2,
         16, 48, unchecked((sbyte)0xac), 0x6b, 2,    0, 48, unchecked((sbyte)0xae), 0x6b, 2,
    };

    private static void Intro_CopySpriteType4ToOam(int k)
    {
        AnimateSceneSprite_AddObjectsToOamBuffer(k,
            k == 2 ? kIntroTriforceOam_Right : kIntroTriforceOam_Left, 0, 16);
    }

    public static void Intro_SpriteType_B_456(int k)
    {
        // C reference: ending.c Intro_SpriteType_B_456 lines 1118-1155
        sbyte[] kTriforce_Xacc = { -1, 0, 1 };
        sbyte[] kTriforce_Yacc = { -1, -1, -1 };
        byte[] kTriforce_Yfinal2 = { 0x72, 0x66, 0x72 };

        Intro_CopySpriteType4ToOam(k);
        if (intro_want_double_ret != 0) return;
        AnimateSceneSprite_MoveTriangle(k);
        switch (intro_step_index)
        {
            case 0:
                if ((intro_frame_ctr & 7) == 0)
                    Ram.g_ram[intro_x_vel_offset + k] = (byte)(Ram.g_ram[intro_x_vel_offset + k] + kTriforce_Xacc[k]);
                if ((intro_frame_ctr & 3) == 0)
                    Ram.g_ram[intro_y_vel_offset + k] = (byte)(Ram.g_ram[intro_y_vel_offset + k] + kTriforce_Yacc[k]);
                break;
            case 1:
                Ram.g_ram[intro_x_vel_offset + k] = 0;
                Ram.g_ram[intro_y_vel_offset + k] = 0;
                break;
            case 2:
                if ((intro_frame_ctr & 3) == 0)
                    AnimateTriforceRoomTriangle_HandleContracting(k);
                if (kTriforce_Xfinal[k] == Get_intro_x_lo(k))
                    Ram.g_ram[intro_x_vel_offset + k] = 0;
                if (kTriforce_Yfinal[k] == Get_intro_y_lo(k))
                    Ram.g_ram[intro_y_vel_offset + k] = 0;
                break;
            case 3:
            case 4:
                if (triforce_ctr == 0)
                    Set_intro_y_lo(k, kTriforce_Yfinal2[k]);
                else
                    triforce_ctr--;
                break;
        }
    }

    private static void AnimateTriforceRoomTriangle_HandleContracting(int k)
    {
        // C reference: ending.c AnimateTriforceRoomTriangle_HandleContracting lines 1157-1162
        byte new_vel = (byte)(Ram.g_ram[intro_x_vel_offset + k] + (Get_intro_x_lo(k) <= kTriforce_Xfinal[k] ? 1 : -1));
        Ram.g_ram[intro_x_vel_offset + k] = (byte)(new_vel == 0x11 ? 0x10 : new_vel == 0xef ? 0xf0 : new_vel);
        new_vel = (byte)(Ram.g_ram[intro_y_vel_offset + k] + (Get_intro_y_lo(k) <= kTriforce_Yfinal[k] ? 1 : -1));
        Ram.g_ram[intro_y_vel_offset + k] = (byte)(new_vel == 0x11 ? 0x10 : new_vel == 0xef ? 0xf0 : new_vel);
    }

    public static void InitializeSceneSprite_CreditsTriangle(int k)
    {
        byte[] kIntroSprite7_X = { 0x29, 0x5f, 0x97 };
        byte[] kIntroSprite7_Y = { 0x70, 0x20, 0x70 };
        Set_intro_x_lo(k, kIntroSprite7_X[k]); Set_intro_x_hi(k, 0);
        Set_intro_y_lo(k, kIntroSprite7_Y[k]); Set_intro_y_hi(k, 0);
        Set_intro_sprite_isinited(k, (byte)(Get_intro_sprite_isinited(k) + 1));
    }

    public static void AnimateSceneSprite_CreditsTriangle(int k)
    {
        // C reference: ending.c AnimateSceneSprite_CreditsTriangle lines 1174-1190
        sbyte[] kIntroSprite7_XAcc = { -1, 0, 1 };
        sbyte[] kIntroSprite7_YAcc = { 1, -1, 1 };

        LoadTriforceSpritePalette();
        Intro_CopySpriteType4ToOam(k);
        AnimateSceneSprite_MoveTriangle(k);
        if (submodule_index != 36)
        {
            Set_intro_sprite_state(k, 0);
            return;
        }
        if (Get_intro_sprite_state(k) != 80)
        {
            Set_intro_sprite_state(k, (byte)(Get_intro_sprite_state(k) + 1));
            Ram.g_ram[intro_x_vel_offset + k] = (byte)(Ram.g_ram[intro_x_vel_offset + k] + kIntroSprite7_XAcc[k]);
            Ram.g_ram[intro_y_vel_offset + k] = (byte)(Ram.g_ram[intro_y_vel_offset + k] + kIntroSprite7_YAcc[k]);
        }
    }

    public static void Intro_DisplayLogo()
    {
        byte[] kIntroLogo_X = { 0x60, 0x70, 0x80, 0x88 };
        byte[] kIntroLogo_Tile = { 0x69, 0x6b, 0x6d, 0x6e };
        for (int i = 0; i < 4; i++)
        {
            int oam = 0x800 + i * 4;
            Ram.g_ram[oam] = kIntroLogo_X[i];
            Ram.g_ram[oam + 1] = 0x68;
            Ram.g_ram[oam + 2] = kIntroLogo_Tile[i];
            Ram.g_ram[oam + 3] = 0x32;
            Set_bytewise_extended_oam(i, 2);
        }
    }

    public static void Intro_SetupSwordAndIntroFlash()
    {
        intro_sword_19 = 7;
        intro_sword_20 = 0;
        intro_sword_21 = 0;
        intro_sword_ypos = unchecked((ushort)-130);
        Intro_PeriodicSwordAndIntroFlash();
    }

    private static readonly byte[] kIntroSword_Char = { 0, 2, 0x20, 0x22, 4, 6, 8, 0xa, 0xc, 0xe };
    private static readonly byte[] kIntroSword_X = { 0x40, 0x40, 0x30, 0x50, 0x40, 0x40, 0x40, 0x40, 0x40, 0x40 };
    private static readonly ushort[] kIntroSword_Y = { 0x10, 0x20, 0x28, 0x28, 0x30, 0x40, 0x50, 0x60, 0x70, 0x80 };
    private static readonly byte[] kSwordSparkle_Tab = { 4, 4, 6, 6, 6, 4, 4, 0 };
    private static readonly byte[] kSwordSparkle_Char = { 0x28, 0x37, 0x27, 0x36, 0x27, 0x37, 0x28 };
    private static readonly byte[] kIntroSwordSparkle_Char = { 0x26, 0x20, 0x24, 0x34, 0x25, 0x20, 0x35, 0x20 };
    public static void Intro_PeriodicSwordAndIntroFlash()  // 8cfe56
    {
        if (intro_sword_18 != 0)
            intro_sword_18--;
        SetBackdropcolorBlack();
        if (intro_times_pal_flash != 0)
        {
            if ((intro_times_pal_flash & 3) != 0)
            {
                Ram.g_ram[0x9C + intro_sword_24] |= (byte)((enhanced_features0 & Features.kFeatures0_DimFlashes) != 0 ? 0x05 : 0x1f);  // (&COLDATA_copy0)[intro_sword_24]
                intro_sword_24 = (byte)((intro_sword_24 == 2) ? 0 : intro_sword_24 + 1);
            }
            intro_times_pal_flash--;
        }
        int oam = Oam.oam_buf + 0x52 * 4;
        for (int j = 9; j >= 0; j--)
        {
            ushort y = (ushort)(intro_sword_ypos + kIntroSword_Y[j]);
            Oam.SetOamPlain(oam + j * 4, kIntroSword_X[j], (byte)(((y & 0xff00) != 0 ? 0xf8 : y) - 8), kIntroSword_Char[j], 0x21, 2);
        }

        if (intro_sword_ypos != 30)
        {
            if (intro_sword_ypos == 0xffbe)
            {
                sound_effect_1 = 1;
            }
            else if (intro_sword_ypos == 14)
            {
                Ram.g_ram[0xd0] = 0; Ram.g_ram[0xd1] = 0;  // WORD(intro_sword_24) = 0
                intro_times_pal_flash = 0x20;
                sound_effect_1 = 0x2c;
            }
            intro_sword_ypos = (ushort)(intro_sword_ypos + 16);
        }

        switch (intro_sword_20 >> 1)
        {
            case 0:
                if (intro_times_pal_flash == 0 && intro_sword_ypos == 30)
                    intro_sword_20 += 2;
                break;
            case 1:
            {
                if (intro_sword_18 == 0)
                {
                    intro_sword_19 -= 1;
                    if ((intro_sword_19 & 0x80) != 0)  // sign8
                    {
                        intro_sword_19 = 0;
                        intro_sword_18 = 2;
                        intro_sword_20 += 2;
                        return;
                    }
                    intro_sword_18 = kSwordSparkle_Tab[intro_sword_19];
                }
                Oam.SetOamPlain(Oam.oam_buf + 0x50 * 4, 0x44, 0x43, kSwordSparkle_Char[intro_sword_19], 0x25, 0);
                break;
            }
            case 2:
            {
                int k = intro_sword_19;
                if (k >= 7)
                    return;
                byte y = (byte)((intro_sword_21 < 0x50 ? intro_sword_21 : 0x4f) + intro_sword_ypos + 0x31);
                Oam.SetOamPlain(Oam.oam_buf + 0x50 * 4, 0x42, (byte)(y + 0), kIntroSwordSparkle_Char[k + 0], 0x23, 0);
                Oam.SetOamPlain(Oam.oam_buf + 0x51 * 4, 0x42, (byte)(y + 8), kIntroSwordSparkle_Char[k + 1], 0x23, 0);
                if (intro_sword_18 == 0)
                {
                    intro_sword_21 += 4;
                    if (intro_sword_21 == 0x4 || intro_sword_21 == 0x48 || intro_sword_21 == 0x4c || intro_sword_21 == 0x58)
                        intro_sword_19 += 2;
                }
                break;
            }
        }
    }

    // ========== CREDITS / ENDING FUNCTIONS ==========

    public static void Module1A_Credits()
    {
        Set_oam_region_base(0, 0x30);
        Set_oam_region_base(1, 0x1d0);
        Set_oam_region_base(2, 0x0);
        if (subsubmodule_index == 0)   // port: scenes skipped (Api.Credits)
            while (submodule_index < 32 && (submodule_index & 1) == 0 && GameHost.Story.SkipsCreditsScene(submodule_index >> 1))
                submodule_index += 2;
        kEndSequence_Funcs[submodule_index]();
    }

    public static void Credits_LoadNextScene_Overworld()
    {
        kEndSequence0_Funcs[subsubmodule_index]();
        Credits_SetTextColor();
        Credits_AddEndingSequenceText();
    }

    public static void Credits_LoadNextScene_Dungeon()
    {
        Credits_LoadScene_Dungeon();
        Credits_AddEndingSequenceText();
    }

    public static void Credits_LoadScene_Overworld_PrepGFX()
    {
        EnableForceBlank();
        EraseTileMaps_normal();
        CGWSEL_copy = 0x82;
        int k = submodule_index >> 1;
        dungeon_room_index = kEnding_Tab1[k];

        if (k != 6 && k != 15) LoadOverworldFromDungeon();
        else Overworld_EnterSpecialArea();
        music_control = 0;
        sound_effect_ambient = 0;

        int t = Ram.g_ram[0x8A] & ~0x40; // BYTE(overworld_screen_index) & ~0x40
        DecompressAnimatedOverworldTiles((t == 3 || t == 5 || t == 7) ? (byte)0x58 : (byte)0x5a);

        k = submodule_index >> 1;
        sprite_graphics_index = kEnding_SpritePack[k];
        byte sprpal = kEnding_SpritePal[k];
        InitializeTilesets();
        OverworldLoadScreensPaletteSet();
        Overworld_LoadPalettes(GetOverworldBgPalette(Ram.g_ram[0x8A]), sprpal);

        hud_palette = 1;
        Palette_Load_HUD();
        if (submodule_index == 0) { if (Messaging.JapaneseText.On) Messaging.JapaneseText.DecompressFontGFX(); TransferFontToVRAM(); }   // Japan 1.0: 02:8579
        Overworld_LoadPalettesInner();
        Overworld_SetFixedColAndScroll();
        if (Ram.g_ram[0x8A] >= 128) Palette_SetOwBgColor();
        BGMODE_copy = 9;
        subsubmodule_index++;
    }

    public static void Credits_LoadScene_Overworld_Overlay()
    {
        Overworld_LoadOverlays2();
        music_control = 0;
        sound_effect_ambient = 0;
        submodule_index--;
        subsubmodule_index++;
    }

    public static void Credits_LoadScene_Overworld_LoadMap()
    {
        Overworld_LoadAndBuildScreen();
        Credits_PrepAndLoadSprites();
        R16 = 0;
        subsubmodule_index = 0;
    }

    public static void Credits_OperateScrollingAndTileMap()
    {
        Credits_HandleCameraScrollControl();
        if (Ram.g_ram[0x416] != 0) // BYTE(overworld_screen_trans_dir_bits2)
            OverworldHandleMapScroll();
    }

    public static void Credits_LoadCoolBackground()
    {
        main_tile_theme_index = 33;
        aux_tile_theme_index = 59;
        sprite_graphics_index = 45;
        InitializeTilesets();
        Ram.g_ram[0x8A] = 0x5b;
        Overworld_LoadPalettes(GetOverworldBgPalette(Ram.g_ram[0x8A]), 0x13);
        overworld_palette_aux2_bp5to7_hi = 3;
        Palette_Load_OWBG2();
        Overworld_CopyPalettesToCache();
        Overworld_LoadOverlays2();
        BG1VOFS_copy2 = 0;
        BG1HOFS_copy2 = 0;
        submodule_index--;
    }

    public static void Credits_LoadScene_Dungeon()
    {
        EnableForceBlank();
        EraseTileMaps_normal();
        BitConverter.GetBytes(kEnding_Tab1[submodule_index >> 1]).CopyTo(Ram.g_ram, 0x10E);  // WORD(which_entrance)
        Dungeon_LoadEntrance();
        dung_num_lit_torches = 0;
        hdr_dungeon_dark_with_lantern = 0;
        Dungeon_LoadAndDrawRoom();
        DecompressAnimatedDungeonTiles(kDungAnimatedTiles[main_tile_theme_index]);

        int i = submodule_index >> 1;
        sprite_graphics_index = kEnding_SpritePack[i];
        DungPalInfo dpi = GetDungPalInfo(kEnding_SpritePal[i] & 0x3f);
        palette_sp5l = dpi.pal2;
        palette_sp6l = dpi.pal3;
        misc_sprites_graphics_index = 10;
        InitializeTilesets();
        palette_sp6r_indoors = 10;
        Dungeon_LoadPalettes();
        BGMODE_copy = 9;
        R16 = 0;
        Credits_SetTextColor();
        INIDISP_copy = 0;
        submodule_index++;
        Credits_PrepAndLoadSprites();
    }

    public static void Module18_GanonEmerges()
    {
        ushort hofs2 = BG2HOFS_copy2, vofs2 = BG2VOFS_copy2;
        ushort hofs1 = BG1HOFS_copy2, vofs1 = BG1VOFS_copy2;

        BG2HOFS_copy2 = BG2HOFS_copy = (ushort)(hofs2 + bg1_x_offset);
        BG2VOFS_copy2 = BG2VOFS_copy = (ushort)(vofs2 + bg1_y_offset);
        BG1HOFS_copy2 = BG1HOFS_copy = (ushort)(hofs1 + bg1_x_offset);
        BG1VOFS_copy2 = BG1VOFS_copy = (ushort)(vofs1 + bg1_y_offset);
        Sprite.Sprite_Main();
        BG1VOFS_copy2 = vofs1; BG1HOFS_copy2 = hofs1;
        BG2VOFS_copy2 = vofs2; BG2HOFS_copy2 = hofs2;

        switch (overworld_map_state)
        {
            case 0:
                Dungeon_HandleLayerEffect();
                Ancilla.CallForDuckIndoors();
                SaveDungeonKeys();
                overworld_map_state++;
                flag_is_link_immobilized++;
                break;
            case 1:
                Dungeon_HandleLayerEffect();
                if (submodule_index == 10)
                {
                    overworld_screen_index = 91;
                    player_is_indoors = 0;
                    main_module_index = 24;
                    submodule_index = 0;
                    overworld_map_state = 2;
                }
                break;
            case 2:
                Dungeon_HandleLayerEffect();
                if (--INIDISP_copy != 0) break;
                EnableForceBlank();
                overworld_map_state++;
                Hud.Hud_RebuildIndoor();
                link_x_vel = link_y_vel = 0;
                break;
            case 3:
                Set_birdtravel_var1(0, 8);
                Set_birdtravel_var1(1, 0);
                // port: the flute's map left with X (kFeatures0_CancelBirdTravel) leaves that press there: this flight, never
                // cancelled, left Link and the camera at the room's place
                if (GameHost.PortAdditions)
                    some_menu_ctr = 0;
                Messaging.FluteMenu_LoadSelectedScreen();
                Dungeon.LoadOWMusicIfNeeded();
                music_control = 9;
                if (GameHost.World.Inverted)
                {
                    // port: the inverted world's hole is the castle's, in the light world: a bunny there without the
                    // Moon Pearl (z3randomizer's FixAga2Bunny)
                    savegame_is_darkworld = 0;
                    if (!GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0))
                    {
                        link_player_handler_state = Player.kPlayerState_PermaBunny;
                        link_is_bunny = link_is_bunny_mirror = 1;
                        LoadGfx.LoadGearPalettes_bunny();
                        music_control = 4;
                    }
                }
                break;
            case 4:
                Overworld_LoadOverlayAndMap();
                subsubmodule_index = 0;
                break;
            case 5:
                if (++INIDISP_copy == 15)
                {
                    dung_savegame_state_bits = 0;
                    flag_unk1 = 0;
                    Sprite_SpawnBatCrashCutscene();
                    link_direction_facing = 2;
                    saved_module_for_menu = 9;
                    player_is_indoors = 0;
                    overworld_map_state++;
                    subsubmodule_index = VersionTables.Byte("kGanonEmerges_BatDelay", 128);
                    Ram.g_ram[0x40C] = 255; // BYTE(cur_palace_index_x2)
                }
                break;
            case 6: break;
            case 7:
                if (--subsubmodule_index == 0) overworld_map_state++;
                break;
            case 8:
                Messaging.BirdTravel_Finish_Doit();
                break;
        }
        LinkOam_Main();
    }

    public static void Module19_TriforceRoom()
    {
        switch (subsubmodule_index)
        {
            case 0:
                Link_ResetProperties_A();
                link_last_direction_moved_towards = 0;
                music_control = 0xf1;
                ResetTransitionPropsAndAdvance_ResetInterface();
                break;
            case 1:
                ConditionalMosaicControl();
                LoadGfx.ApplyPaletteFilter_bounce();
                break;
            case 2:
                EnableForceBlank();
                LoadCreditsSongs();
                dungeon_room_index = 0x189;
                EraseTileMaps_normal();
                Palette_RevertTranslucencySwap();
                Overworld_EnterSpecialArea();
                Overworld_LoadOverlays2();
                subsubmodule_index++;
                main_module_index = 25;
                submodule_index = 0;
                break;
            case 3:
                if (GameCode.Has(CodeDifference.PalTriforceRoom))
                    Ram.g_ram[0x20] = 236;   // BYTE(link_y_coord)
                main_tile_theme_index = 36;
                sprite_graphics_index = 125;
                aux_tile_theme_index = 81;
                InitializeTilesets();
                Overworld_LoadAreaPalettesEx(4);
                Overworld_LoadPalettes(14, 0);
                SpecialOverworld_CopyPalettesToCache();
                subsubmodule_index++;
                break;
            case 4:
            {
                byte bak0 = subsubmodule_index;
                if (GameCode.Has(CodeDifference.PalTriforceRoom))
                    Ram.g_ram[0x20] = 236;   // BYTE(link_y_coord)
                Module08_02_LoadAndAdvance();
                subsubmodule_index = (byte)(bak0 + 1);
                INIDISP_copy = GameCode.Has(CodeDifference.PalTriforceRoom) ? (byte)0x80 : (byte)15;   // (PAL: still blank)
                palette_filter_countdown = 31;
                mosaic_target_level = 0;
                Ram.g_ram[0xE1] = 1; // HIBYTE(BG1HOFS_copy2)
                CGWSEL_copy = 2;
                CGADSUB_copy = 50;
                mosaic_level = 240;
                Ram.g_ram[0x20] = 236; // BYTE(link_y_coord)
                Ram.g_ram[0x22] = 120; // BYTE(link_x_coord)
                link_is_on_lower_level = 2;
                music_control = 32;
                main_module_index = 25;
                submodule_index = 0;
                break;
            }
            case 5:
                link_direction = 8;
                link_direction_last = 8;
                link_direction_facing = 0;
                if (Ram.g_ram[0x20] < 192) // BYTE(link_y_coord)
                {
                    link_direction = 0;
                    link_direction_last = 0;
                    link_animation_steps = 0;
                    subsubmodule_index++;
                }
                break;
            case 6:
                if ((palette_filter_countdown & 1) == 0 && mosaic_level != 0)
                    mosaic_level -= 0x10;
                BGMODE_copy = 9;
                MOSAIC_copy = (byte)(mosaic_level | 7);
                LoadGfx.ApplyPaletteFilter_bounce();
                break;
            case 7:
                TriforceRoom_PrepGFXSlotForPoly();
                dialogue_message_index = 0x173;
                Main_ShowTextMessage();
                Messaging.RenderText();
                Ram.g_ram[0xC8] = 0x80; // BYTE(R16)
                main_module_index = 25;
                subsubmodule_index++;
                break;
            case 8: case 10:
                AdvancePolyhedral();
                if (subsubmodule_index == 11)
                {
                    music_control = 33;
                    main_module_index = 25;
                    link_direction = 0;
                    link_direction_last = 0;
                    submodule_index++;
                }
                break;
            case 9:
                AdvancePolyhedral();
                Messaging.RenderText();
                if (submodule_index == 0)
                {
                    overworld_map_state = 0;
                    main_module_index = 25;
                    subsubmodule_index++;
                }
                break;
            case 11:
                AdvancePolyhedral();
                TriforceRoom_LinkApproachTriforce();
                if (subsubmodule_index == 12) { link_direction = 0; link_direction_last = 0; }
                break;
            case 12:
                AdvancePolyhedral();
                if (--Ram.g_ram[0xC8] == 0)  // --BYTE(R16)
                {
                    Palette_AnimGetMasterSword2();
                    submodule_index++;
                }
                break;
            case 13:
                AdvancePolyhedral();
                PaletteFilter_BlindingWhiteTriforce();
                if (Ram.g_ram[0xC009] == 255)  // BYTE(darkening_or_lightening_screen)
                    subsubmodule_index++;
                break;
            case 14:
                if (--INIDISP_copy == 0)
                {
                    main_module_index = 26;
                    submodule_index = 0;
                    subsubmodule_index = 0;
                    irq_flag = 255;
                    is_nmi_thread_active = 0;
                    nmi_flag_update_polyhedral = 0;
                    savegame_is_darkworld = 0;
                }
                break;
        }
        BG1HOFS_copy = BG1HOFS_copy2;
        BG1VOFS_copy = BG1VOFS_copy2;
        BG2HOFS_copy = BG2HOFS_copy2;
        BG2VOFS_copy = BG2VOFS_copy2;
        if (subsubmodule_index < 7 || subsubmodule_index >= 11)
        {
            Link_HandleVelocity();
            Link_HandleMovingAnimation_FullLongEntry();
        }
        LinkOam_Main();
    }

    public static void TriforceRoom_PrepGFXSlotForPoly()
    {
        misc_sprites_graphics_index = 8;
        LoadCommonSprites();
        Intro_InitGfx_Helper();
        Set_intro_sprite_isinited(0, 1);
        Set_intro_sprite_isinited(1, 1);
        Set_intro_sprite_isinited(2, 1);
        Set_intro_sprite_subtype(0, 4);
        Set_intro_sprite_subtype(1, 5);
        Set_intro_sprite_subtype(2, 6);
        INIDISP_copy = 15;
        submodule_index++;
    }

    public static void Credits_InitializePolyhedral()
    {
        misc_sprites_graphics_index = 8;
        LoadCommonSprites();
        Intro_InitGfx_Helper();
        poly_config1 = 0;
        Set_intro_sprite_isinited(0, 1);
        Set_intro_sprite_isinited(1, 1);
        Set_intro_sprite_isinited(2, 1);
        Set_intro_sprite_subtype(0, 7);
        Set_intro_sprite_subtype(1, 7);
        Set_intro_sprite_subtype(2, 7);
        INIDISP_copy = 15;
        submodule_index++;
    }

    public static void AdvancePolyhedral()
    {
        TriforceRoom_HandlePoly();
        Scene_AnimateEverySprite();
    }

    public static void TriforceRoom_HandlePoly()
    {
        is_nmi_thread_active = 1;
        intro_want_double_ret = 1;
        if (intro_did_run_step != 0) return;
        switch (intro_step_index)
        {
            case 0:
                poly_config1 -= 2;
                if (poly_config1 < 2) { poly_config1 = 0; intro_step_index++; subsubmodule_index++; }
                goto case 1;
            case 1:
                if (subsubmodule_index >= 10)
                {
                    intro_step_index++;
                    Ram.g_ram[intro_y_vel_offset + 1] = VersionTables.Byte("kTriforceRoom_TriangleSpeed", 5);
                    if (GameCode.Has(CodeDifference.TriforceRoomSideTrianglesRise))
                        Ram.g_ram[intro_y_vel_offset + 0] = Ram.g_ram[intro_y_vel_offset + 2] = 0xf9;   // the side triangles too
                }
                poly_b += 2; poly_a += 1;
                break;
            case 2:
                triforce_ctr = 0x1c0;
                if (poly_config1 < 128)
                {
                    poly_config1 += 1;
                }
                else
                {
                    if (((poly_b - 10) & 0x7f) >= 92 && (byte)(poly_a - 11) >= 220)
                    {
                        poly_a = 0; poly_b = 0;
                        subsubmodule_index++; intro_step_index++;
                        sound_effect_1 = 44;
                        Set_main_palette_buffer(0xd7, 0x7fff);
                        flag_update_cgram_in_nmi++;
                        Ram.g_ram[0x1E01] = 6; // intro_step_timer
                        break;
                    }
                }
                poly_b += 5; poly_a += 3;
                break;
            case 3:
                if (--Ram.g_ram[0x1E01] == 0)
                {
                    Set_main_palette_buffer(0xd7, kPolyhedralPalette[7]);
                    flag_update_cgram_in_nmi++;
                    intro_step_index++;
                }
                break;
            case 4: break;
        }
        intro_did_run_step = 1;
        intro_want_double_ret = 0;
        intro_frame_ctr++;
    }

    public static void Credits_AnimateTheTriangles()
    {
        intro_frame_ctr++;
        is_nmi_thread_active = 1;
        if (intro_did_run_step == 0)
        {
            poly_b += 3; poly_a += 1;
            intro_did_run_step = 1;
        }
        Scene_AnimateEverySprite();
    }

    private static ushort swap16(ushort v) => (ushort)((v >> 8) | (v << 8));

    public static void Credits_PrepAndLoadSprites()
    {  // 8e98b9
        for (int kk = 15; kk >= 0; kk--)
        {
            SpritePrep_ResetProperties(kk);
            sprite_state[kk] = 0;
            sprite_flags5[kk] = 0;
            sprite_defl_bits[kk] = 0;
        }
        int k = submodule_index >> 1;
        switch (k)
        {
            case 0: case 4: case 5: case 8: case 13:
                goto init_sprites_0;
            case 1:
                goto init_sprites_1;
            case 2:
                sprite_y_vel[6] = unchecked((byte)-16);
                goto init_sprites_0;
            case 3:
                sprite_A[5] = 22;
                sprite_y_vel[0] = unchecked((byte)-16);
                sprite_y_vel[1] = 16;
                sprite_head_dir[1] = 1;
                for (int j = 2; j >= 0; j--)
                {
                    sprite_type[2 + j] = 0x57;
                    sprite_oam_flags[2 + j] = 0x31;
                }
                goto init_sprites_0;
            case 6:
                sprite_delay_main[0] = 255;
                sprite_delay_main[1] = 255;
                sprite_delay_main[2] = 255;
                goto init_sprites_0;
            case 7:
                sprite_delay_main[1] = 255;
                goto init_sprites_0;
            case 9:
                for (int j = 4; j >= 0; j--)
                {
                    sprite_delay_main[j] = (byte)(j * 19);
                    sprite_state[j] = 0;
                }
                sprite_type[5] = 0x2e;
                for (int j = 1; j >= 0; j--)
                {
                    sprite_type[7 + j] = 0x9f;
                    sprite_type[9 + j] = 0xa0;
                    sprite_flags2[7 + j] = 1;
                    sprite_flags2[9 + j] = 2;
                    sprite_flags3[7 + j] = 0x10;
                    sprite_flags3[9 + j] = 0x10;
                }
                goto init_sprites_0;
            case 10:
                sprite_delay_main[1] = 0x10;
                sprite_delay_main[2] = 0x20;
                sprite_oam_flags[3] = 8;
                sprite_oam_flags[4] = 8;
                goto init_sprites_1;
            case 11:
                sprite_oam_flags[4] = 0x79;
                sprite_oam_flags[5] = 0x39;
                sprite_D[1] = 1;
                sprite_A[1] = 4;
                goto init_sprites_1;
            case 12:
                for (int j = 1; j >= 0; j--)
                {
                    sprite_oam_flags[j + 3] = 0x39;
                    sprite_type[j + 3] = 0xb;
                    sprite_flags3[j + 3] = 0x10;
                    sprite_flags2[j + 3] = 1;
                }
                sprite_type[5] = 0x2a;
                sprite_type[6] = 0x79;
                sprite_ai_state[6] = 1;
                sprite_z[6] = 5;
                goto init_sprites_0;
            case 14:
                sprite_y_vel[5] = unchecked((byte)-16);
                sprite_y_vel[6] = 16;
                sprite_head_dir[6] = 1;
                sprite_A[0] = 8;
                for (int j = 3; j >= 0; j--)
                    sprite_y_vel[1 + j] = 4;
                goto init_sprites_0;
            case 15:
                sprite_C[4] = 2;
                sprite_y_vel[5] = 8;
                sprite_delay_main[1] = 0x13;
                sprite_delay_main[4] = 0x40;
                goto init_sprites_0;
            default:
                return;
        }
    init_sprites_0:
        {
            int idx = kEndingSprites_Idx[k];
            int num = kEndingSprites_Idx[k + 1] - idx;
            for (k = num - 1; k >= 0; k--)
            {
                sprcoll_x_size = sprcoll_y_size = 0xffff;
                ushort x = (ushort)((swap16((ushort)(overworld_area_index << 1)) & 0xf00) + kEndingSprites_X[idx + k]);
                ushort y = (ushort)((swap16((ushort)(overworld_area_index >> 2)) & 0xe00) + kEndingSprites_Y[idx + k]);
                Sprite_SetX(k, x);
                Sprite_SetY(k, y);
            }
            return;
        }
    init_sprites_1:
        {
            int idx = kEndingSprites_Idx[k];
            int num = kEndingSprites_Idx[k + 1] - idx;
            byte_7E0FB1 = (byte)(dungeon_room_index2 >> 3 & 254);
            byte_7E0FB0 = (byte)((dungeon_room_index2 & 15) << 1);
            for (k = num - 1; k >= 0; k--)
            {
                sprcoll_x_size = sprcoll_y_size = 0xffff;
                ushort x = (ushort)(byte_7E0FB0 * 256 + kEndingSprites_X[idx + k]);
                ushort y = (ushort)(byte_7E0FB1 * 256 + kEndingSprites_Y[idx + k]);
                Sprite_SetX(k, x);
                Sprite_SetY(k, y);
            }
            return;
        }
    }

    public static void Credits_ScrollScene_Overworld()
    {
        for (int k = 15; k >= 0; k--)
        {
            byte d = Get_sprite_delay_main(k);
            if (d != 0) Set_sprite_delay_main(k, (byte)(d - 1));
        }

        int i = submodule_index >> 1;
        link_x_vel = link_y_vel = 0;
        if (R16 >= 0x40 && Credits_ScrollsThisFrame())
        {
            if (BG2VOFS_copy2 != kEnding1_TargetScrollY[i])
                link_y_vel = (byte)Credits_Step(BG2VOFS_copy2, kEnding1_TargetScrollY[i], (sbyte)kEnding1_Yvel[i]);
            if (BG2HOFS_copy2 != kEnding1_TargetScrollX[i])
                link_x_vel = (byte)Credits_Step(BG2HOFS_copy2, kEnding1_TargetScrollX[i], (sbyte)kEnding1_Xvel[i]);
        }
        Credits_OperateScrollingAndTileMap();
        Credits_HandleSceneFade();
    }

    public static void Credits_ScrollScene_Dungeon()
    {
        for (int k = 15; k >= 0; k--)
        {
            byte d = Get_sprite_delay_main(k);
            if (d != 0) Set_sprite_delay_main(k, (byte)(d - 1));
        }

        int i = submodule_index >> 1;
        if (R16 >= 0x40 && Credits_ScrollsThisFrame())
        {
            if (BG2VOFS_copy2 != kEnding1_TargetScrollY[i])
                BG2VOFS_copy2 = (ushort)(BG2VOFS_copy2 + Credits_Step(BG2VOFS_copy2, kEnding1_TargetScrollY[i], (sbyte)kEnding1_Yvel[i]));
            if (BG2HOFS_copy2 != kEnding1_TargetScrollX[i])
                BG2HOFS_copy2 = (ushort)(BG2HOFS_copy2 + Credits_Step(BG2HOFS_copy2, kEnding1_TargetScrollX[i], (sbyte)kEnding1_Xvel[i]));
        }
        Credits_HandleSceneFade();
    }

    private static readonly ushort[] kEnding1_3_Tab0_C = { 0x300, 0x280, 0x250, 0x2e0, 0x280, 0x250, 0x2c0, 0x2c0, 0x250, 0x250, 0x280, 0x250, 0x480, 0x400, 0x250, 0x500 };

    private static ushort[] kEnding1_3_Tab0 => VersionTables.Words("kEnding1_3_Tab0", kEnding1_3_Tab0_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly byte[] kEndSequence_Case0_Tab1 = { 0x1e, 0x20, 0x22, 0x22, 0x22, 0x22, 0x22, 0x22, 0x16, 0x16, 0x16, 0x16 };
    private static readonly byte[] kEndSequence_Case0_Tab0 = { 6, 3, 2, 2, 2, 2, 2, 2, 6, 6, 6, 6 };
    private static readonly byte[] kEndSequence_Case0_OamFlags = { 0x3b, 0x31, 0x3d, 0x3f, 0x39, 0x3b, 0x37, 0x3d, 0x39, 0x37, 0x37, 0x39 };
    private static readonly byte[] kEnding_Case2_Tab0 = { 0x20, 0x40 };
    private static readonly sbyte[] kEnding_Case2_Tab1 = { 16, -16 };
    private static readonly sbyte[] kEnding_Case2_Tab2 = { 0x28, 0x2a, 0x2c, 0x2e, 0x2c };
    private static readonly sbyte[] kEnding_Case2_Tab3 = { 3, 3, 3, 3, 3 };
    private static readonly byte[] kEnding_Case2_Delay = { 0x30, 0x10 };
    private static readonly byte[] kEnding_Case3_Gfx = { 1, 2, 3, 2 };
    private static readonly byte[] kEnding_Case4_Tab1 = { 0x30, 0x32 };
    private static readonly byte[] kEnding_Case4_Tab0 = { 2, 2 };
    private static readonly byte[] kEnding_Case4_Ctr = { 0x20, 0 };
    private static readonly sbyte[] kEnding_Case4_XYvel = { 0, -12, -16, -12, 0, 12, 16, 12, 0, -12 };
    private static readonly byte[] kEnding_Case4_DelayVel = {
        0x3b, 0x14, 0x1e, 0x1d, 0x2c, 0x2b, 0x42, 0x20, 0x27, 0x28, 0x2e, 0x38, 0x3a, 0x4c, 0x32, 0x44,
        0x2e, 0x2f, 0x1e, 0x28, 0x47, 0x35, 0x32, 0x30,
    };
    private static readonly byte[] kEnding_Case5_Tab0 = { 0, 4 };
    private static readonly ushort[] kEnding_Case5_Tab1 = { 0xa, 0x224 };
    private static readonly byte[] kEnding_Case5_Tab2 = { 10, 14 };
    private static readonly byte[] kEnding_Case6_SprType = { 0x52, 0x55, 0x55 };
    private static readonly byte[] kEnding_Case6_OamSize = { 0x20, 8, 8 };
    private static readonly byte[] kEnding_Case6_State = { 3, 1, 1 };
    private static readonly byte[] kEnding_Case6_Gfx = { 0, 5, 5, 1, 6, 6 };
    private static readonly sbyte[] kEnding_Case7_Gfx = { 1, -1 };
    private static readonly byte[] kEnding_Case8_Delay1 = { 16, 14, 16, 18 };
    private static readonly byte[] kEnding_Case8_Delay2 = { 20, 48, 20, 20 };
    private static readonly byte[] kEnding_Case8_D = { 0, 1, 0, 1 };
    private static readonly byte[] kEnding_Case8_OamFlags = { 55, 55, 59, 61 };
    private static readonly byte[] kEnding_Case8_Tab0 = { 8, 8, 12, 12 };
    private static readonly byte[] kWishPond_X = { 0, 4, 8, 12, 16, 20, 24, 0 };
    private static readonly byte[] kWishPond_Y = { 0, 8, 16, 24, 32, 40, 4, 36 };
    private static readonly byte[] kEnding_Case11_Gfx = { 1, 1, 2, 2, 1, 1, 1, 1, 2, 2, 2, 2, 0, 0, 0, 0 };
    private static readonly byte[] kEnding_Case12_Tab = { 3, 3, 8 };
    private static readonly byte[] kEnding_Case12_Z = { 2, 4, 5, 6, 6, 7, 7, 7, 7, 6, 6, 5, 4, 2, 0 };
    private static readonly sbyte[] kEnding_Case14_Tab1 = { 0, 1, 0, 2 };
    private static readonly sbyte[] kEnding_Case14_Tab0 = { 2, 8, 32, 32, 8 };
    private static readonly byte[] kEnding_Case15_X = { 0x76, 0x73, 0x71, 0x78 };
    private static readonly byte[] kEnding_Case15_Y = { 0x8b, 0x83, 0x8d, 0x85 };
    private static readonly byte[] kEnding_Case15_Delay = { 6, 6, 6, 6, 6, 6, 10, 8 };
    private static readonly byte[] kEnding_Case15_OamFlags = { 0x61, 0x61, 0x3b, 0x39 };

    public static void Credits_HandleSceneFade()
    {  // 8e9a2a
        int i = submodule_index >> 1, j, k;

        switch (i)
        {
            case 0:
                for (int kk = 11; kk != 7; kk--)
                {
                    sprite_oam_flags[kk] = kEndSequence_Case0_OamFlags[kk];
                    Credits_SpriteDraw_Single(kk, kEndSequence_Case0_Tab0[kk], kEndSequence_Case0_Tab1[kk]);
                }
                for (int kk = 7; kk != 1; kk--)
                {
                    sprite_oam_flags[kk] = (byte)(kEndSequence_Case0_OamFlags[kk] | (frame_counter << 2 & 0x40));
                    Credits_SpriteDraw_Single(kk, kEndSequence_Case0_Tab0[kk], kEndSequence_Case0_Tab1[kk]);
                }
                for (int kk = 1; kk >= 0; kk--)
                {
                    sprite_oam_flags[kk] = kEndSequence_Case0_OamFlags[kk];
                    Credits_SpriteDraw_Single(kk, kEndSequence_Case0_Tab0[kk], kEndSequence_Case0_Tab1[kk]);
                }
                break;
            case 1:
                Credits_SpriteDraw_Single(0, 3, 12);
                Credits_SpriteDraw_DrawShadow(0);
                k = 1;
                sprite_type[k] = 0x73;
                sprite_oam_flags[k] = 0x27;
                sprite_E[k] = 2;
                Credits_SpriteDraw_PreexistingSpriteDraw(k, 16);
                break;
            case 2:
                Ram.g_ram[0xAF4] = kEnding_Case2_Tab0[frame_counter >> 2 & 1];  // BYTE(flag_travel_bird)
                k = 6;
                j = sprite_x_vel[k] >> 7 & 1;
                sprite_oam_flags[k] = (byte)((sprite_x_vel[k] + kEnding_Case2_Tab1[j]) >> 1 & 0x40 | 0x32);
                Credits_SpriteDraw_Single(k, 2, 0x24);
                Credits_SpriteDraw_CirclingBirds(k);
                k -= 1;
                sprite_oam_flags[k] = 0x31;
                if (sprite_delay_main[k] == 0)
                {
                    j = sprite_A[k];
                    sprite_A[k] ^= 1;
                    sprite_delay_main[k] = kEnding_Case2_Delay[j];
                    sprite_graphics[k] = (byte)(sprite_graphics[k] + 1 & 3);
                }
                Credits_SpriteDraw_Single(k, 2, 0x26);
                k -= 1;
                do
                {
                    if ((frame_counter & 15) == 0)
                        sprite_graphics[k] ^= 1;
                    sprite_oam_flags[k] = 0x31;
                    Credits_SpriteDraw_Single(k, (byte)kEnding_Case2_Tab3[k], (byte)kEnding_Case2_Tab2[k]);
                    EndSequence_DrawShadow2(k);
                } while (--k >= 0);
                break;
            case 3:
                for (k = 0; k < 5; k++)
                {
                    if (k < 2)
                    {
                        sprite_type[k] = 1;
                        sprite_oam_flags[k] = 0xb;
                        Credits_SpriteDraw_SetShadowProp(k, 2);
                        sprite_z[k] = 48;
                        j = (frame_counter + (k != 0 ? 0x5f : 0x7d)) >> 2 & 3;
                        sprite_graphics[k] = kEnding_Case3_Gfx[j];
                        Credits_SpriteDraw_CirclingBirds(k);
                        Credits_SpriteDraw_PreexistingSpriteDraw(k, 12);
                    }
                    else
                    {
                        Credits_SpriteDraw_PreexistingSpriteDraw(k, 16);
                    }
                }
                Credits_SpriteDraw_Single(k, 2, 0x38);
                Ending_Func2(k, 0x30);
                k++;
                Credits_SpriteDraw_Single(k, 3, 0x3a);
                break;
            case 4:
                k = 2;
                sprite_oam_flags[k] = 0x35;
                Credits_SpriteDraw_Single(k, 1, 0x3c);
                k--;
                do
                {
                    sprite_oam_flags[k] = (byte)(((sprite_x_vel[k] - 1) >> 1 & 0x40) ^ 0x71);
                    sprite_graphics[k] = (byte)(frame_counter >> 3 & 1);
                    if (R16 >= kEnding_Case4_Ctr[k] && sprite_delay_main[k] == 0)
                    {
                        byte a = kEnding_Case4_DelayVel[sprite_A[k]];
                        sprite_delay_main[k] = (byte)(a & 0xf8);
                        sprite_y_vel[k] = (byte)kEnding_Case4_XYvel[(a & 7) + 2];
                        sprite_x_vel[k] = (byte)kEnding_Case4_XYvel[a & 7];
                        sprite_A[k]++;
                    }
                    Credits_SpriteDraw_Single(k, kEnding_Case4_Tab0[k], kEnding_Case4_Tab1[k]);
                    EndSequence_DrawShadow2(k);
                    Sprite_MoveXY(k);
                } while (--k >= 0);
                break;
            case 5:
            {
                if (R16 == 0x200)
                    sound_effect_1 = 1;
                else if (R16 == 0x208)
                    sound_effect_1 = 0x2c;
                if ((ushort)(R16 - 0x208) < 0x30)
                    Credits_SpriteDraw_AddSparkle(2, 10, (byte)(R16 - 0x208)); // wtf x,y
                k = 3;
                if (R16 >= 0x200)
                    sprite_graphics[k] = 1;
                sprite_oam_flags[k] = 0x31;
                Credits_SpriteDraw_Single(k, 4, 8);
                EndSequence_DrawShadow2(k);
                int jj = sprite_graphics[k];
                sprite_graphics[--k] = (byte)jj;
                link_dma_var3 = 0;
                link_dma_var4 = kEnding_Case5_Tab0[jj];
                sprite_oam_flags[k] = 0x30;

                link_dma_graphics_index = kEnding_Case5_Tab1[jj];
                Credits_SpriteDraw_Single(k, 5, kEnding_Case5_Tab2[jj]);
                EndSequence_DrawShadow2(k);
                break;
            }
            case 6:
            {
                int idx = kEndingSprites_Idx[i];
                int num = kEndingSprites_Idx[i + 1] - idx;

                for (int kk = num - 1; kk >= 0; kk--)
                {
                    cur_object_index = (byte)kk;
                    sprite_type[kk] = kEnding_Case6_SprType[kk];
                    Sprite.Oam_AllocateFromRegionA(kEnding_Case6_OamSize[kk]);
                    sprite_ai_state[kk] = kEnding_Case6_State[kk];
                    ushort lastLine = VersionTables.Word("kCreditsSprite_LastLine", 0x26f);
                    j = (R16 >= lastLine) ? kk + 3 : kk;
                    if (R16 == lastLine)
                        sound_effect_2 = 0x21;
                    sprite_graphics[kk] = kEnding_Case6_Gfx[j];
                    sprite_oam_flags[kk] = 0x33;
                    Sprite_Get16BitCoords(kk);
                    SpriteActive_Main(kk);
                }
                break;
            }
            case 7:
                k = 1;
                Credits_SpriteDraw_SetShadowProp(k, 2);
                sprite_type[k] = 0xe9;
                Sprite.Oam_AllocateFromRegionA(0xc);
                sprite_oam_flags[k] = 0x37;
                Sprite_Get16BitCoords(k);
                if ((frame_counter & 15) == 0)
                    sprite_graphics[k] ^= 1;
                SpriteActive_Main(k);
                if (R16 >= VersionTables.Word("kCreditsSprite_ShowFrom", 0x180))
                {
                    sprite_y_vel[k] = 4;
                    if (sprite_y_lo[k] != 0x7c)
                        Sprite_MoveXY(k);
                }
                k--;
                sprite_type[k] = 0x36;
                Sprite.Oam_AllocateFromRegionA(0x18);
                sprite_oam_flags[k] = 0x39;
                Sprite_Get16BitCoords(k);
                if (sprite_delay_main[k] == 0)
                {
                    sprite_delay_main[k] = 4;
                    sprite_graphics[k] = (byte)(sprite_graphics[k] + kEnding_Case7_Gfx[R16 >> 9 & 1] & 7);
                }
                SpriteActive_Main(k);
                break;
            case 8:
                k = 0;
                sprite_type[k] = 0x2c;
                Sprite.Oam_AllocateFromRegionA(0x2c);
                sprite_oam_flags[k] = 0x3b;
                Sprite_Get16BitCoords(k);
                sprite_graphics[k] = (byte)(R16 < 0x1c0 ? R16 >> 5 & 1 : 2);
                SpriteActive_Main(k);
                break;
            case 9:
                for (k = 0; k < 5; k++)
                {
                    if (sprite_delay_main[k] == 0)
                    {
                        sprite_delay_main[k] = 96;
                        sprite_state[k] = 96;
                        sprite_x_vel[k] = 0;
                        sprite_x_lo[k] = 238;
                        sprite_x_hi[k] = 4;
                        sprite_y_lo[k] = 24;
                        sprite_y_hi[k] = 11;
                    }
                    if (sprite_state[k] != 0)
                    {
                        sprite_y_vel[k] = unchecked((byte)-8);
                        Sprite_MoveXY(k);
                        if ((frame_counter & 1) == 0)
                            sprite_x_vel[k] += unchecked((byte)((((frame_counter >> 5) ^ k) & 1) != 0 ? -1 : 1));
                        Credits_SpriteDraw_Single(k, 1, 0x10);
                    }
                }
                for (;;)
                {
                    if (sprite_delay_main[k] == 0)
                    {
                        sprite_delay_main[k] = (k == 5) ? kEnding_Case8_Delay1[sprite_A[k]] : kEnding_Case8_Delay2[sprite_A[k]];
                        sprite_A[k] = (byte)(sprite_A[k] + 1 & 3);
                        sprite_graphics[k] ^= 1;
                    }
                    if (k == 5)
                    {
                        sprite_oam_flags[k] = 0x31;
                        Credits_SpriteDraw_PreexistingSpriteDraw(k, 0x10);
                        k++;
                    }
                    else
                    {
                        Credits_SpriteDraw_Single(k, 2, 0x12);
                        k++;
                        break;
                    }
                }
                do
                {
                    sprite_oam_flags[k] = kEnding_Case8_OamFlags[k - 7];
                    sprite_D[k] = kEnding_Case8_D[k - 7];
                    Credits_SpriteDraw_ActivateAndRunSprite(k, kEnding_Case8_Tab0[k - 7]);
                } while (++k != 11);
                break;
            case 10:
            {
                k = 5;
                Sprite_Get16BitCoords(k);
                if (sprite_pause[k] == 0)
                {
                    byte xb = (byte)(kWishPond_X[GetRandomNumber() & 7] + cur_sprite_x);
                    byte yb = (byte)(kWishPond_Y[GetRandomNumber() & 7] + cur_sprite_y);
                    Credits_SpriteDraw_AddSparkle(3, xb, yb);
                }
                for (int kk = 3; kk < 5; kk++)
                {
                    if (sprite_delay_aux1[kk] != 0)
                        sprite_delay_aux1[kk]--;
                    sprite_type[kk] = 0xe3;
                    Credits_SpriteDraw_SetShadowProp(kk, 1);
                    Credits_SpriteDraw_ActivateAndRunSprite(kk, 8);
                }
                sprite_type[k] = 0x72;
                sprite_oam_flags[k] = 0x3b;
                sprite_state[k] = 9;
                sprite_B[k] = 9;
                Credits_SpriteDraw_PreexistingSpriteDraw(k, 0x30);
                break;
            }
            case 11:
                if (R16 >= 0x170)
                {
                    for (int kk = 4; kk != 6; kk++)
                    {
                        Credits_SpriteDraw_Single(kk, 1, 0x3e);
                    }
                    k = 0;
                    sprite_oam_flags[k] = 0x39;
                    if (R16 < 0x1c0)
                    {
                        sprite_graphics[k] = 2;
                    }
                    else if (sprite_delay_main[k] == 0)
                    {
                        sprite_delay_main[k] = 0x20;
                        sprite_graphics[k] = (byte)((sprite_graphics[k] ^ 1) & 1);
                    }
                    Credits_SpriteDraw_Single(k, 4, 6);
                }
                else
                {
                    for (int kk = 0; kk < 2; kk++)
                    {
                        sprite_type[kk] = 0x1a;
                        sprite_oam_flags[kk] = 0x39;
                        Credits_SpriteDraw_SetShadowProp(kk, 2);
                        byte bak0 = main_module_index;
                        Credits_SpriteDraw_ActivateAndRunSprite(kk, 0xc);
                        main_module_index = bak0;
                        if (sprite_B[kk] == 15 && sprite_A[kk] == 4)
                            sprite_delay_main[kk + 2] = 15;
                        int jj = sprite_delay_main[kk + 2];
                        if (jj != 0)
                        {
                            sprite_oam_flags[kk + 2] = 2;
                            sprite_graphics[kk + 2] = kEnding_Case11_Gfx[jj];
                            Credits_SpriteDraw_Single(kk + 2, 2, 0x36);
                        }
                    }
                }
                break;
            case 12:
                k = 6;
                sprite_graphics[k] = (byte)(frame_counter & 1);
                if (sprite_graphics[k] == 0)
                {
                    sprite_x_vel[k] += unchecked((byte)(((sprite_x_lo[k] - 0x80) & 0x80) != 0 ? 1 : -1));
                    sprite_y_vel[k] += unchecked((byte)(((sprite_y_lo[k] - 0xb0) & 0x80) != 0 ? 1 : -1));
                    Sprite_MoveXY(k);
                }

                sprite_oam_flags[k] = (byte)((sprite_x_vel[k] >> 1 & 0x40) ^ 0x7e);
                sprite_flags2[k] = 1;
                sprite_flags3[k] = 0x30;
                sprite_z[k] = 16;
                Credits_SpriteDraw_PreexistingSpriteDraw(k, 8);
                k--;
                sprite_oam_flags[k] = 0x37;
                Credits_SpriteDraw_SetShadowProp(k, 2);
                Credits_SpriteDraw_ActivateAndRunSprite(k, 12);
                k--;
                Credits_SpriteDraw_ActivateAndRunSprite(k, 8);
                k--;
                Credits_SpriteDraw_ActivateAndRunSprite(k, 8);
                k--;
                do
                {
                    Credits_SpriteDraw_Single(k, kEnding_Case12_Tab[k], (byte)(k * 2));
                    if (k == 0)
                    {
                        Ending_Func2(k, 0x30);
                    }
                    else if ((k & ~1) != 0)
                    {
                        sprite_graphics[k] = (byte)(frame_counter >> 3 & 1);
                    }
                    else
                    {
                        int jj = frame_counter & 0x1f;
                        if (jj < 0xf)
                        {
                            sprite_z[k] = kEnding_Case12_Z[jj];
                        }
                        sprite_graphics[k] = (byte)((jj < 0xf) ? 1 : 0);
                        Credits_SpriteDraw_DrawShadow(k);
                    }
                } while (--k >= 0);
                break;
            case 13:
                k = 0;
                if (R16 == 0x200)
                    sprite_x_vel[k] = unchecked((byte)-4);
                sprite_graphics[k] = (byte)(frame_counter >> 4 & 1);
                if (sprite_x_lo[k] == 56)
                {
                    sprite_x_vel[k] = 0;
                    sprite_graphics[k] += 2;
                }
                Credits_SpriteDraw_Single(k, 3, 0x34);
                Sprite_MoveXY(k);
                break;
            case 14:
                for (k = 6; k != 0; k--)
                {
                    if (k >= 5)
                    {
                        sprite_type[k] = 0;
                        Credits_SpriteDraw_SetShadowProp(k, 1);
                        sprite_graphics[k] = (byte)((frame_counter + 0x4a & 8) >> 3);
                        sprite_z[k] = 32;
                        Credits_SpriteDraw_CirclingBirds(k);
                        sprite_oam_flags[k] = (byte)((sprite_x_vel[k] >> 1 & 0x40) ^ 0xf);
                        Credits_SpriteDraw_PreexistingSpriteDraw(k, 8);
                    }
                    else
                    {
                        sprite_type[k] = 0xd;
                        if (k == 1)
                            sprite_head_dir[k] = 0xd;
                        Credits_SpriteDraw_SetShadowProp(k, 3);
                        sprite_oam_flags[k] = 0x2b;
                        byte a = sprite_delay_main[k];
                        if (a == 0)
                            sprite_delay_main[k] = a = 0xc0;
                        a >>= 1;
                        if (a == 0)
                        {
                            sprite_y_vel[k] = sprite_x_vel[k] = 0;
                        }
                        else
                        {
                            if (a < kEnding_Case14_Tab0[k] && (frame_counter & 3) == 0 && (a = sprite_y_vel[k]) != 0)
                            {
                                sprite_y_vel[k] = --a;
                                a -= 4;
                                if (k < 3)
                                    a = (byte)-a;
                                sprite_x_vel[k] = a;
                            }
                        }
                        Sprite_MoveXY(k);
                        sprite_graphics[k] = (byte)kEnding_Case14_Tab1[frame_counter >> 3 & 3];
                        Credits_SpriteDraw_PreexistingSpriteDraw(k, 16);
                    }
                }
                Credits_SpriteDraw_Single(k, 3, 0x18);
                Ending_Func2(k, 0x20);
                break;
            case 15:
                j = Assets.GetAssetU8(Assets.kGeneratedEndSequence15_idx, frame_counter) & 3;  // kGeneratedEndSequence15[frame_counter]
                Credits_SpriteDraw_AddSparkle(2, kEnding_Case15_X[j], kEnding_Case15_Y[j]);
                k = 2;
                sprite_type[k] = 0x62;
                sprite_oam_flags[k] = 0x39;
                Credits_SpriteDraw_PreexistingSpriteDraw(k, 0x18);
                for (j = 1; j >= 0; j--)
                {
                    k++;
                    if (sprite_delay_aux1[k] != 0)
                        sprite_delay_aux1[k]--;
                    sprite_oam_flags[k] = (byte)((sprite_x_vel[k] >> 1 & 0x40) ^ kEnding_Case15_OamFlags[j]);
                    if (sprite_delay_main[k] == 0)
                    {
                        sprite_delay_main[k] = 128;
                        sprite_A[k] = 0;
                    }
                    if (sprite_A[k] == 0)
                    {
                        sprite_graphics[k] = (byte)((frame_counter >> 2 & 1) + 2);
                        Credits_SpriteDraw_MoveSquirrel(k);
                    }
                    else if (sprite_delay_aux1[k] == 0)
                    {
                        if (sprite_B[k] == 8)
                            sprite_B[k] = 0;
                        sprite_delay_aux1[k] = kEnding_Case15_Delay[sprite_B[k] & 7];
                        sprite_graphics[k] = (byte)(sprite_graphics[k] & 1 ^ 1);
                        sprite_B[k]++;
                    }
                    Credits_SpriteDraw_Single(k, 1, 20);
                    EndSequence_DrawShadow2(k);
                }
                Credits_SpriteDraw_WalkLinkAwayFromPedestal(k + 1);
                break;
        }

        k = submodule_index >> 1;
        if (R16 >= kEnding1_3_Tab0[k])
        {
            if ((R16 & 1) == 0 && --INIDISP_copy == 0)
                submodule_index++;
            else
                Credits_CountFrame();
        }
        else
        {
            if ((R16 & 1) == 0 && INIDISP_copy != 15)
                INIDISP_copy++;
            Credits_CountFrame();
        }
        BG2HOFS_copy = BG2HOFS_copy2;
        BG2VOFS_copy = BG2VOFS_copy2;
        BG1HOFS_copy = BG1HOFS_copy2;
        BG1VOFS_copy = BG1VOFS_copy2;
    }

    public static void Credits_SpriteDraw_DrawShadow(int k)
    {  // 8ea5f8
        sprite_oam_flags[k] = 0x30;
        Credits_SpriteDraw_SetShadowProp(k, 0);
        Sprite.Oam_AllocateFromRegionA(4);
        SpriteDraw_Shadow(k, ref g_ending_coords);
    }

    public static void EndSequence_DrawShadow2(int k)
    {  // 8ea5fd
        Credits_SpriteDraw_SetShadowProp(k, 0);
        Sprite.Oam_AllocateFromRegionA(4);
        SpriteDraw_Shadow(k, ref g_ending_coords);
    }

    private static readonly byte[] kEnding_Func2_Delay_C = {
        10, 10, 10, 10, 20, 8, 8, 0, 255, 12, 12, 12, 12, 12, 12, 30,
        8, 4, 4, 4, 0, 0, 255, 255, 144, 4, 0,
    };

    private static byte[] kEnding_Func2_Delay => VersionTables.Bytes("kEnding_Func2_Delay", kEnding_Func2_Delay_C);   // (a version's own: tools/RomData/code_operands.txt)
    private static readonly sbyte[] kEnding_Func2_Tab0 = {
        0, 0, 1, 0, 1, 0, 2, 3, 0, 2, 0, 1, 0, 1, 0, 1,
        2, 3, 4, 5, 6, 3, 0, -1, -1, -1, 2, 3,
    };

    public static void Ending_Func2(int k, byte ain)
    {  // 8ea645
        sprite_oam_flags[k] = ain;
        EndSequence_DrawShadow2(k);
        int j = sprite_A[k];
        if (sprite_delay_main[k] == 0)
        {
            j++;
            if (j == 8)
                j = 6;
            else if (j == 22)
                j = 21;
            else if (j == 28)
                j = 27;
            sprite_A[k] = (byte)j;
            sprite_delay_main[k] = kEnding_Func2_Delay[j - 1];
        }
        byte a = (byte)kEnding_Func2_Tab0[j];
        sprite_graphics[k] = (byte)((a == 255) ? frame_counter >> 3 & 1 : a);
        if ((j < 5 || j >= 10 && j < 15) && (frame_counter & 1) == 0)
            sprite_y_lo[k]++;
    }

    public static void Credits_SpriteDraw_ActivateAndRunSprite(int k, byte a)
    {  // 8ea694
        cur_object_index = (byte)k;
        Sprite.Oam_AllocateFromRegionA(a);
        Sprite_Get16BitCoords(k);
        byte bak0 = submodule_index;
        submodule_index = 0;
        sprite_state[k] = 9;
        SpriteActive_Main(k);
        submodule_index = bak0;
    }

    public static void Credits_SpriteDraw_PreexistingSpriteDraw(int k, byte a)
    {  // 8ea6b3
        Sprite.Oam_AllocateFromRegionA(a);
        cur_object_index = (byte)k;
        Sprite_Get16BitCoords(k);
        SpriteActive_Main(k);
    }

    private static readonly DrawMultipleData[] kEndSequence_Dmd0 = {
        new DrawMultipleData(0, -8, 0x072a, 2),
        new DrawMultipleData(0, -8, 0x072a, 2),
        new DrawMultipleData(0, 0, 0x4fca, 2),
        new DrawMultipleData(0, -8, 0x072a, 2),
        new DrawMultipleData(0, -8, 0x072a, 2),
        new DrawMultipleData(0, 0, 0x0fca, 2),
        new DrawMultipleData(-2, 0, 0x0f77, 0),
        new DrawMultipleData(0, -8, 0x072a, 2),
        new DrawMultipleData(0, 0, 0x4fca, 2),
        new DrawMultipleData(-3, 0, 0x0f66, 0),
        new DrawMultipleData(0, -8, 0x072a, 2),
        new DrawMultipleData(0, 0, 0x4fca, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd1 = {
        new DrawMultipleData(14, -7, 0x0d48, 2),
        new DrawMultipleData(0, -6, 0x0944, 2),
        new DrawMultipleData(0, 0, 0x094e, 2),
        new DrawMultipleData(13, -14, 0x0d48, 2),
        new DrawMultipleData(0, -8, 0x0944, 2),
        new DrawMultipleData(0, 0, 0x0946, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd2 = {
        new DrawMultipleData(-2, -16, 0x3d78, 0),
        new DrawMultipleData(0, -24, 0x3d24, 2),
        new DrawMultipleData(0, -16, 0x3dc2, 2),
        new DrawMultipleData(61, -16, 0x3777, 0),
        new DrawMultipleData(64, -24, 0x37c4, 2),
        new DrawMultipleData(64, -16, 0x77ca, 2),
        new DrawMultipleData(0, -6, 0x326c, 2),
        new DrawMultipleData(64, -6, 0x326c, 2),
        new DrawMultipleData(-2, -16, 0x3d68, 0),
        new DrawMultipleData(0, -24, 0x3d24, 2),
        new DrawMultipleData(0, -16, 0x3dc2, 2),
        new DrawMultipleData(61, -16, 0x3766, 0),
        new DrawMultipleData(64, -24, 0x37c4, 2),
        new DrawMultipleData(64, -16, 0x77ca, 2),
        new DrawMultipleData(0, -6, 0x326c, 2),
        new DrawMultipleData(64, -6, 0x326c, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd3 = {
        new DrawMultipleData(0, 0, 0x0022, 2),
        new DrawMultipleData(48, 0, 0x0064, 2),
        new DrawMultipleData(0, 10, 0x016c, 2),
        new DrawMultipleData(48, 10, 0x016c, 2),
        new DrawMultipleData(0, 0, 0x0064, 2),
        new DrawMultipleData(48, 0, 0x0022, 2),
        new DrawMultipleData(0, 10, 0x016c, 2),
        new DrawMultipleData(48, 10, 0x016c, 2),
        new DrawMultipleData(0, 0, 0x0064, 2),
        new DrawMultipleData(48, 0, 0x0064, 2),
        new DrawMultipleData(0, 10, 0x016c, 2),
        new DrawMultipleData(48, 10, 0x016c, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd4 = {
        new DrawMultipleData(10, 8, 0x8a32, 0),
        new DrawMultipleData(10, 16, 0x8a22, 0),
        new DrawMultipleData(0, -10, 0x0800, 2),
        new DrawMultipleData(0, 0, 0x082c, 2),
        new DrawMultipleData(10, -14, 0x0a22, 0),
        new DrawMultipleData(10, -6, 0x0a32, 0),
        new DrawMultipleData(0, -10, 0x082a, 2),
        new DrawMultipleData(0, 0, 0x0828, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd5 = {
        new DrawMultipleData(10, 16, 0x8a05, 0),
        new DrawMultipleData(10, 8, 0x8a15, 0),
        new DrawMultipleData(-4, 2, 0x0a07, 2),
        new DrawMultipleData(0, -7, 0x0e00, 2),
        new DrawMultipleData(0, 1, 0x0e02, 2),
        new DrawMultipleData(10, -20, 0x0a05, 0),
        new DrawMultipleData(10, -12, 0x0a15, 0),
        new DrawMultipleData(-7, 1, 0x4a07, 2),
        new DrawMultipleData(0, -7, 0x0e00, 2),
        new DrawMultipleData(0, 1, 0x0e02, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd6 = {
        new DrawMultipleData(-6, -2, 0x0706, 2),
        new DrawMultipleData(0, -9, 0x090e, 2),
        new DrawMultipleData(0, -1, 0x0908, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd7 = {
        new DrawMultipleData(0, -10, 0x082a, 2),
        new DrawMultipleData(0, 0, 0x0828, 2),
        new DrawMultipleData(10, 16, 0x8a05, 0),
        new DrawMultipleData(10, 8, 0x8a15, 0),
        new DrawMultipleData(-4, 2, 0x0a07, 2),
        new DrawMultipleData(0, -7, 0x0e00, 2),
        new DrawMultipleData(0, 1, 0x0e02, 2),
        new DrawMultipleData(10, -20, 0x0a05, 0),
        new DrawMultipleData(10, -12, 0x0a15, 0),
        new DrawMultipleData(-7, 1, 0x4a07, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd8 = {
        new DrawMultipleData(0, -19, 0x39af, 0),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd9 = {
        new DrawMultipleData(-16, -24, 0x3704, 2),
        new DrawMultipleData(-16, -16, 0x3764, 2),
        new DrawMultipleData(-16, -24, 0x3762, 2),
        new DrawMultipleData(-16, -16, 0x3764, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd10 = {
        new DrawMultipleData(0, 0, 0x0c0c, 2),
        new DrawMultipleData(0, 0, 0x0c0a, 2),
        new DrawMultipleData(0, 0, 0x0cc5, 2),
        new DrawMultipleData(0, 0, 0x0ce1, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd11 = {
        new DrawMultipleData(1, 4, 0x002a, 0),
        new DrawMultipleData(1, 12, 0x003a, 0),
        new DrawMultipleData(4, 0, 0x0026, 2),
        new DrawMultipleData(0, 9, 0x0024, 2),
        new DrawMultipleData(8, 9, 0x4024, 2),
        new DrawMultipleData(4, 20, 0x016c, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd12 = {
        new DrawMultipleData(0, -7, 0x0d00, 2),
        new DrawMultipleData(0, -7, 0x0d00, 2),
        new DrawMultipleData(0, 0, 0x0d06, 2),
        new DrawMultipleData(0, -7, 0x0d00, 2),
        new DrawMultipleData(0, -7, 0x0d00, 2),
        new DrawMultipleData(0, 0, 0x4d06, 2),
        new DrawMultipleData(0, -8, 0x0d00, 2),
        new DrawMultipleData(0, -8, 0x0d00, 2),
        new DrawMultipleData(0, 0, 0x0d20, 2),
        new DrawMultipleData(0, -8, 0x0d02, 2),
        new DrawMultipleData(0, -8, 0x0d02, 2),
        new DrawMultipleData(0, 0, 0x0d2c, 2),
        new DrawMultipleData(-3, 0, 0x0d2f, 0),
        new DrawMultipleData(0, -7, 0x0d02, 2),
        new DrawMultipleData(0, 0, 0x0d2c, 2),
        new DrawMultipleData(-5, 2, 0x0d2f, 0),
        new DrawMultipleData(0, -8, 0x0d02, 2),
        new DrawMultipleData(0, 0, 0x0d2c, 2),
        new DrawMultipleData(-5, 2, 0x0d3f, 0),
        new DrawMultipleData(0, -8, 0x0d02, 2),
        new DrawMultipleData(0, 0, 0x0d2c, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd13 = {
        new DrawMultipleData(0, -7, 0x0e00, 2),
        new DrawMultipleData(0, 1, 0x4e02, 2),
        new DrawMultipleData(0, -8, 0x0e00, 2),
        new DrawMultipleData(0, 1, 0x0e02, 2),
        new DrawMultipleData(0, -9, 0x0e00, 2),
        new DrawMultipleData(0, 1, 0x0e02, 2),
        new DrawMultipleData(0, -7, 0x0e00, 2),
        new DrawMultipleData(0, 1, 0x0e02, 2),
        new DrawMultipleData(0, -7, 0x0e00, 2),
        new DrawMultipleData(0, 1, 0x4e02, 2),
        new DrawMultipleData(0, -8, 0x0e00, 2),
        new DrawMultipleData(0, 1, 0x4e02, 2),
        new DrawMultipleData(0, -9, 0x0e00, 2),
        new DrawMultipleData(0, 1, 0x4e02, 2),
        new DrawMultipleData(0, -7, 0x0e00, 2),
        new DrawMultipleData(0, 1, 0x4e02, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd14 = {
        new DrawMultipleData(0, 0, 0, 0),
        new DrawMultipleData(0, 0, 0x34c7, 0),
        new DrawMultipleData(0, 0, 0x3480, 0),
        new DrawMultipleData(0, 0, 0x34b6, 0),
        new DrawMultipleData(0, 0, 0x34b7, 0),
        new DrawMultipleData(0, 0, 0x34a6, 0),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd15 = {
        new DrawMultipleData(-3, 17, 0x002b, 0),
        new DrawMultipleData(-3, 25, 0x003b, 0),
        new DrawMultipleData(0, 0, 0x000e, 2),
        new DrawMultipleData(16, 0, 0x400e, 2),
        new DrawMultipleData(0, 16, 0x002e, 2),
        new DrawMultipleData(16, 16, 0x402e, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd16 = {
        new DrawMultipleData(8, 5, 0x0a04, 2),
        new DrawMultipleData(0, 16, 0x0806, 2),
        new DrawMultipleData(16, 16, 0x4806, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd17 = {
        new DrawMultipleData(0, 0, 0x0000, 2),
        new DrawMultipleData(0, 11, 0x0002, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd18 = {
        new DrawMultipleData(0, 0, 0x000e, 2),
        new DrawMultipleData(0, 64, 0x006c, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd19 = {
        new DrawMultipleData(0, 0, 0x0882, 2),
        new DrawMultipleData(0, 7, 0x0a4e, 2),
        new DrawMultipleData(0, 0, 0x4880, 2),
        new DrawMultipleData(0, 7, 0x0a4e, 2),
        new DrawMultipleData(0, 0, 0x0882, 2),
        new DrawMultipleData(0, 7, 0x0a4e, 2),
        new DrawMultipleData(0, 0, 0x0880, 2),
        new DrawMultipleData(0, 7, 0x0a4e, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd20 = {
        new DrawMultipleData(-4, 1, 0x0c68, 0),
        new DrawMultipleData(0, -8, 0x0c40, 2),
        new DrawMultipleData(0, 1, 0x0c42, 2),
        new DrawMultipleData(-4, 1, 0x0c78, 0),
        new DrawMultipleData(0, -8, 0x0c40, 2),
        new DrawMultipleData(0, 1, 0x0c42, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd21 = {
        new DrawMultipleData(8, 5, 0x0679, 0),
        new DrawMultipleData(0, -10, 0x088e, 2),
        new DrawMultipleData(0, 0, 0x066e, 2),
        new DrawMultipleData(0, -10, 0x088e, 2),
        new DrawMultipleData(0, -10, 0x088e, 2),
        new DrawMultipleData(0, 0, 0x066e, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd22 = {
        new DrawMultipleData(11, -3, 0x0869, 0),
        new DrawMultipleData(0, -12, 0x0804, 2),
        new DrawMultipleData(0, 0, 0x0860, 2),
        new DrawMultipleData(10, -3, 0x0867, 0),
        new DrawMultipleData(0, -12, 0x0804, 2),
        new DrawMultipleData(0, 0, 0x0860, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd23 = {
        new DrawMultipleData(-2, 1, 0x0868, 0),
        new DrawMultipleData(0, -8, 0x08c0, 2),
        new DrawMultipleData(0, 0, 0x08c2, 2),
        new DrawMultipleData(-3, 1, 0x0878, 0),
        new DrawMultipleData(0, -8, 0x08c0, 2),
        new DrawMultipleData(0, 0, 0x08c2, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd24 = {
        new DrawMultipleData(0, -10, 0x084c, 2),
        new DrawMultipleData(0, 0, 0x0a6c, 2),
        new DrawMultipleData(0, -9, 0x084c, 2),
        new DrawMultipleData(0, 0, 0x0aa8, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd25 = {
        new DrawMultipleData(0, -7, 0x084a, 2),
        new DrawMultipleData(0, 0, 0x0c6a, 2),
        new DrawMultipleData(0, -7, 0x084a, 2),
        new DrawMultipleData(0, 0, 0x0ca6, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd26 = {
        new DrawMultipleData(-18, -24, 0x39a4, 2),
        new DrawMultipleData(-16, -16, 0x39a8, 2),
        new DrawMultipleData(-18, -24, 0x39a4, 2),
        new DrawMultipleData(-18, -24, 0x39a4, 2),
        new DrawMultipleData(-16, -16, 0x39a6, 2),
        new DrawMultipleData(-18, -24, 0x39a4, 2),
        new DrawMultipleData(-6, -17, 0x392d, 0),
        new DrawMultipleData(-16, -24, 0x39a0, 2),
        new DrawMultipleData(-16, -16, 0x39aa, 2),
        new DrawMultipleData(-5, -17, 0x392c, 0),
        new DrawMultipleData(-16, -24, 0x39a0, 2),
        new DrawMultipleData(-16, -16, 0x39aa, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd27 = {
        new DrawMultipleData(0, -4, 0x30aa, 2),
        new DrawMultipleData(0, -4, 0x30aa, 2),
        new DrawMultipleData(-4, -8, 0x3090, 0),
        new DrawMultipleData(12, -8, 0x7090, 0),
        new DrawMultipleData(-6, -10, 0x3091, 0),
        new DrawMultipleData(14, -10, 0x7091, 0),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd28 = {
        new DrawMultipleData(0, 0, 0x0722, 2),
        new DrawMultipleData(0, -8, 0x09c2, 2),
        new DrawMultipleData(0, 0, 0x4722, 2),
        new DrawMultipleData(0, -8, 0x09c2, 2),
        new DrawMultipleData(0, -9, 0x09c4, 2),
        new DrawMultipleData(0, 0, 0x0722, 2),
        new DrawMultipleData(0, -9, 0x0924, 2),
        new DrawMultipleData(0, 0, 0x0722, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd29 = {
        new DrawMultipleData(-16, -12, 0x3f08, 2),
        new DrawMultipleData(0, -12, 0x3f20, 2),
        new DrawMultipleData(16, -12, 0x3f20, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd30 = {
        new DrawMultipleData(0, 0, 0x0086, 2),
    };
    private static readonly DrawMultipleData[] kEndSequence_Dmd31 = {
        new DrawMultipleData(0, 0, 0x8060, 2),
    };
    private static readonly DrawMultipleData[][] kEndSequence_Dmds = {
        kEndSequence_Dmd0, kEndSequence_Dmd1, kEndSequence_Dmd2, kEndSequence_Dmd3, kEndSequence_Dmd4, kEndSequence_Dmd5, kEndSequence_Dmd6, kEndSequence_Dmd7, kEndSequence_Dmd8, kEndSequence_Dmd9, kEndSequence_Dmd10, kEndSequence_Dmd11, kEndSequence_Dmd12, kEndSequence_Dmd13, kEndSequence_Dmd14, kEndSequence_Dmd15, kEndSequence_Dmd16, kEndSequence_Dmd17, kEndSequence_Dmd18, kEndSequence_Dmd19, kEndSequence_Dmd20, kEndSequence_Dmd21, kEndSequence_Dmd22, kEndSequence_Dmd23, kEndSequence_Dmd24, kEndSequence_Dmd25, kEndSequence_Dmd26, kEndSequence_Dmd27, kEndSequence_Dmd28, kEndSequence_Dmd29, kEndSequence_Dmd30, kEndSequence_Dmd31,
    };

    public static void Credits_SpriteDraw_Single(int k, byte a, byte j)
    {  // 8ea703
        Sprite.Oam_AllocateFromRegionA((byte)(a * 4));
        Sprite_Get16BitCoords(k);
        Sprite_DrawMultiple(k, kEndSequence_Dmds[j >> 1], a * sprite_graphics[k], a, ref g_ending_coords);
    }

    public static void Credits_SpriteDraw_SetShadowProp(int k, byte a)
    {  // 8eaca2
        sprite_flags2[k] = a;
        sprite_flags3[k] = 16;
    }

    private static readonly byte[] kEnding_Func3_Delay = { 32, 4, 4, 4, 5, 6 };

    public static void Credits_SpriteDraw_AddSparkle(int j_count, byte xb, byte yb)
    {  // 8eace5
        sprite_C[0] = (byte)j_count;
        for (int k = 0; k < j_count; k++)
        {
            int j = sprite_graphics[k];
            if (sprite_delay_main[k] == 0)
            {
                if (++j >= 6)
                {
                    sprite_x_lo[k] = xb;
                    sprite_y_lo[k] = yb;
                    j = 0;
                }
                sprite_graphics[k] = (byte)j;
                sprite_delay_main[k] = kEnding_Func3_Delay[j];
            }
            if (j != 0)
                Credits_SpriteDraw_Single(k, 1, 0x1c);
        }
    }

    private static readonly ushort[] kEnding_Func6_Dma = { 0x16c, 0x16e, 0x170, 0x172, 0x16c, 0x174, 0x176, 0x178 };

    public static void Credits_SpriteDraw_WalkLinkAwayFromPedestal(int k)
    {  // 8eadf7
        if (sprite_delay_main[k] == 0)
        {
            sprite_graphics[k] = (byte)(sprite_graphics[k] + 1 & 7);
            sprite_delay_main[k] = 4;
        }
        link_dma_graphics_index = kEnding_Func6_Dma[sprite_graphics[k]];
        sprite_oam_flags[k] = 32;
        Credits_SpriteDraw_Single(k, 2, 26);
        EndSequence_DrawShadow2(k);
        Sprite_MoveXY(k);
    }

    private static readonly sbyte[] kEnding_Func5_Xvel = { 32, 24, -32, -24 };
    private static readonly sbyte[] kEnding_Func5_Yvel = { 8, -8, -8, 8 };

    public static void Credits_SpriteDraw_MoveSquirrel(int k)
    {  // 8eae35
        if (sprite_delay_main[k] < 64)
        {
            sprite_C[k] = (byte)(sprite_C[k] + 1 & 3);
            sprite_A[k]++;
        }
        else
        {
            int j = sprite_C[k];
            sprite_x_vel[k] = (byte)kEnding_Func5_Xvel[j];
            sprite_y_vel[k] = (byte)kEnding_Func5_Yvel[j];
            Sprite_MoveXY(k);
        }
    }

    private static readonly sbyte[] kEnding_MoveSprite_Func1_TargetX = { 0x20, -0x20 };
    private static readonly sbyte[] kEnding_MoveSprite_Func1_TargetY = { 0x10, -0x10 };

    public static void Credits_SpriteDraw_CirclingBirds(int k)
    {  // 8eae63
        int j = sprite_D[k] & 1;
        sprite_x_vel[k] += unchecked((byte)(j != 0 ? -1 : 1));
        if (sprite_x_vel[k] == (byte)kEnding_MoveSprite_Func1_TargetX[j])
            sprite_D[k]++;
        if ((frame_counter & 1) == 0)
        {
            j = sprite_head_dir[k] & 1;
            sprite_y_vel[k] += unchecked((byte)(j != 0 ? -1 : 1));
            if (sprite_y_vel[k] == (byte)kEnding_MoveSprite_Func1_TargetY[j])
                sprite_head_dir[k]++;
        }
        Sprite_MoveXY(k);
    }

    public static void Credits_HandleCameraScrollControl()
    {  // 8eaea6
        if (link_y_vel != 0)
        {
            byte yvel = link_y_vel;
            BG2VOFS_copy2 = (ushort)(BG2VOFS_copy2 + (sbyte)yvel);
            int which = sign8(yvel) ? 0x624 : 0x626;  // &overworld_unk1 : &overworld_unk1_neg
            ushort w = (ushort)(RamW(which) + (sign8(yvel) ? -(sbyte)yvel : yvel));  // abs8(yvel)
            RamWSet(which, w);
            if (!sign16((ushort)(w - 0x10)))
            {
                w -= 0x10; RamWSet(which, w);
                overworld_screen_trans_dir_bits2 |= (byte)(sign8(yvel) ? 8 : 4);
            }
            RamWSet(sign8(yvel) ? 0x626 : 0x624, (ushort)-w);
            ushort r4 = (ushort)(sbyte)yvel, subp;
            BitConverter.GetBytes(r4).CopyTo(Ram.g_ram, 0x69E);  // WORD(byte_7E069E[0]) = r4
            byte oi = (byte)overlay_index;
            if (oi != 0x97 && oi != 0x9d)
            {
                if (oi == 0xb5 || oi == 0xbe)
                {
                    subp = (ushort)((r4 & 3) << 14);
                    r4 >>= 2;
                    if (r4 >= 0x3000)
                        r4 |= 0xf000;
                }
                else
                {
                    subp = (ushort)((r4 & 1) << 15);
                    r4 >>= 1;
                    if (r4 >= 0x7000)
                        r4 |= 0xf000;
                }
                uint tmp = (uint)(BG1VOFS_subpixel | BG1VOFS_copy2 << 16);
                tmp += (uint)(subp | r4 << 16);
                BG1VOFS_subpixel = (ushort)(tmp);
                BG1VOFS_copy2 = (ushort)(tmp >> 16);
            }
        }

        if (link_x_vel != 0)
        {
            byte xvel = link_x_vel;
            BG2HOFS_copy2 = (ushort)(BG2HOFS_copy2 + (sbyte)xvel);
            int which = sign8(xvel) ? 0x628 : 0x62A;  // &overworld_unk3 : &overworld_unk3_neg
            ushort w = (ushort)(RamW(which) + (sign8(xvel) ? -(sbyte)xvel : xvel));  // abs8(xvel)
            RamWSet(which, w);
            if (!sign16((ushort)(w - 0x10)))
            {
                w -= 0x10; RamWSet(which, w);
                overworld_screen_trans_dir_bits2 |= (byte)(sign8(xvel) ? 2 : 1);
            }
            RamWSet(sign8(xvel) ? 0x62A : 0x628, (ushort)-w);

            ushort r4 = (ushort)(sbyte)xvel, subp;
            BitConverter.GetBytes(r4).CopyTo(Ram.g_ram, 0x69F);  // WORD(byte_7E069E[1]) = r4
            byte oi = (byte)overlay_index;
            if (oi != 0x97 && oi != 0x9d && r4 != 0)
            {
                if (oi == 0x95 || oi == 0x9e)
                {
                    subp = (ushort)((r4 & 3) << 14);
                    r4 >>= 2;
                    if (r4 >= 0x3000)
                        r4 |= 0xf000;
                }
                else
                {
                    subp = (ushort)((r4 & 1) << 15);
                    r4 >>= 1;
                    if (r4 >= 0x7000)
                        r4 |= 0xf000;
                }
                uint tmp = (uint)(BG1HOFS_subpixel | BG1HOFS_copy2 << 16);
                tmp += (uint)(subp | r4 << 16);
                BG1HOFS_subpixel = (ushort)(tmp); BG1HOFS_copy2 = (ushort)(tmp >> 16);
            }
        }

        if ((byte)overlay_index == 0x9c)
        {
            uint tmp = (uint)(BG1VOFS_subpixel | BG1VOFS_copy2 << 16);
            tmp -= 0x2000;
            BG1VOFS_subpixel = (ushort)(tmp); BG1VOFS_copy2 = (ushort)((ushort)(tmp >> 16) + BitConverter.ToUInt16(Ram.g_ram, 0x69E));
            BG1HOFS_copy2 = BG2HOFS_copy2;
        }
        else if ((byte)overlay_index == 0x97 || (byte)overlay_index == 0x9d)
        {
            uint tmp = (uint)(BG1VOFS_subpixel | BG1VOFS_copy2 << 16);
            tmp += 0x2000;
            BG1VOFS_subpixel = (ushort)(tmp); BG1VOFS_copy2 = (ushort)(tmp >> 16);
            tmp = (uint)(BG1HOFS_subpixel | BG1HOFS_copy2 << 16);
            tmp += 0x2000;
            BG1HOFS_subpixel = (ushort)(tmp); BG1HOFS_copy2 = (ushort)(tmp >> 16);
        }

        if (dungeon_room_index == 0x181)
        {
            BG1VOFS_copy2 = (ushort)(BG2VOFS_copy2 | 0x100);
            BG1HOFS_copy2 = BG2HOFS_copy2;
        }
    }

    private static ushort RamW(int addr) => BitConverter.ToUInt16(Ram.g_ram, addr);
    private static void RamWSet(int addr, ushort v) => BitConverter.GetBytes(v).CopyTo(Ram.g_ram, addr);

    public static void EndSequence_32()
    {
        EnableForceBlank();
        EraseTileMaps_triforce();
        if (Messaging.JapaneseText.On) Messaging.JapaneseText.DecompressFontGFX();   // Japan 1.0: 0E:E64D
        TransferFontToVRAM();
        Credits_LoadCoolBackground();
        Credits_InitializePolyhedral();
        INIDISP_copy = 128;
        overworld_palette_aux_or_main = 0x200;
        hud_palette = 1;
        Palette_Load_HUD();
        flag_update_cgram_in_nmi++;
        Set_deaths_per_palace(4, 0);
        Set_deaths_per_palace(13, (ushort)(Get_deaths_per_palace(13) + death_save_counter));
        int sum = Get_deaths_per_palace(13);
        for (int i = 12; i >= 0; i--) sum += Get_deaths_per_palace(i);
        death_var2 = (ushort)sum;
        death_save_counter = 0;
        link_health_current = Messaging.HealthAfterDeath();
        savegame_is_darkworld = 0x40;
        SaveGameFile();
        if (GameCode.Has(CodeDifference.CreditsPalFadeCounters))
            Credits_StartPalScrollCounter();
        Set_aux_palette_buffer(38, 0);
        Set_main_palette_buffer(38, 0);
        Set_aux_palette_buffer(0, 0);
        Set_main_palette_buffer(0, 0);
        TM_copy = 0x16; TS_copy = 0;
        R16 = 0x6800; R18 = 0;
        ending_which_dung = 0;
        BG2VOFS_copy2 = unchecked((ushort)-0x48);
        BG2HOFS_copy2 = 0x90;
        BG3VOFS_copy2 = 0; BG3HOFS_copy2 = 0;
        Credits_AddNextAttribution();
        music_control = 0x22;
        CGWSEL_copy = 0; CGADSUB_copy = 162;
        PpuWrite(0x08, 0x13); // BG2SC
        COLDATA_copy0 = 0x3f; COLDATA_copy1 = 0x5f; COLDATA_copy2 = 0x9f;
        subsubmodule_index = 64;
        INIDISP_copy = 0;

        HdmaSetup(0, 0xebd53, 0x42, 0, 0x0F, 0); // BG2HOFS = 0x0F
        HDMAEN_copy = 0x80;

        BG2HOFS_copy = BG2HOFS_copy2;
        BG2VOFS_copy = BG2VOFS_copy2;
        BG1HOFS_copy = BG1HOFS_copy2;
        BG1VOFS_copy = BG1VOFS_copy2;
    }

    /// <summary>Whether a credits scene scrolls this frame (once R16 reaches 0x40): on even frames (4 in 8); with
    /// CodeDifference.CreditsScrollPalCadence on odd frames and every 8th (5 in 8, for 50 frames a second).</summary>
    private static bool Credits_ScrollsThisFrame() =>
        GameCode.Has(CodeDifference.CreditsScrollPalCadence) ? (R16 & 7) == 0 || (R16 & 1) != 0 : (R16 & 1) == 0;

    // port: the credits four times as fast (mods): what a scene's view moves in a frame, never past its end; a scene's frames
    private static int Credits_Step(ushort at, ushort end, int step) => !GameHost.Story.CreditsAreFast() ? step
        : Math.Abs((short)(end - at)) < Math.Abs(step * 4) ? (short)(end - at) : step * 4;

    private static void Credits_CountFrame() => R16 = (ushort)(GameHost.Story.CreditsAreFast() ? R16 + 4 & ~1 : R16 + 1);

    public static void Credits_FadeOutFixedCol()
    {
        if (--subsubmodule_index == 0)
        {
            subsubmodule_index = VersionTables.Byte("kCredits_FadeOutFixedColDelay", 16);
            if (COLDATA_copy0 != 32) COLDATA_copy0--;
            else if (COLDATA_copy1 != 64) COLDATA_copy1--;
            else if (COLDATA_copy2 != 128) COLDATA_copy2--;
        }
    }

    public static void Credits_FadeColorAndBeginAnimating()
    {
        Credits_FadeOutFixedCol();
        nmi_disable_core_updates = 1;
        Credits_AnimateTheTriangles();
        if (GameHost.Story.CreditsAreFast() || (GameCode.Has(CodeDifference.CreditsPalFadeCounters) ? Credits_PalScrollStep() : (frame_counter & 3) == 0))
        {
            if (++BG2HOFS_copy2 == 0xc00)
                PpuWrite(0x08, 0x13); // BG2SC
            {
                RoomBounds rb = room_bounds_y;
                rb.a1 = (ushort)(BG2HOFS_copy2 >> 1);
                rb.a0 = (ushort)(rb.a1 + BG2HOFS_copy2);
                rb.b0 = (ushort)(rb.a0 >> 1);
                rb.b1 = (ushort)(rb.a1 >> 1);
                room_bounds_y = rb;
            }
            if (BG3VOFS_copy2 == 3288)
            {
                R16 = 0x80;
                submodule_index++;
            }
            else
            {
                BG3VOFS_copy2++;
                if ((BG3VOFS_copy2 & 7) == 0)
                {
                    R18 = (ushort)(BG3VOFS_copy2 >> 3);
                    Credits_AddNextAttribution();
                }
            }
        }
        BG2HOFS_copy = BG2HOFS_copy2;
        BG2VOFS_copy = BG2VOFS_copy2;
        BG1HOFS_copy = BG1HOFS_copy2;
        BG1VOFS_copy = BG1VOFS_copy2;
    }

    private static readonly byte[] kEnding_Func9_Tab2 = { 1, 0, 2, 3, 10, 6, 5, 8, 11, 9, 7, 12, 13, 15 };
    private static ushort[] kEnding_Digits_ScrollY => VersionTables.Words("kEnding_Digits_ScrollY", kEnding_Digits_ScrollY_Own);   // (a version's own credits)
    private static readonly ushort[] kEnding_Digits_ScrollY_Own = { 0x290, 0x298, 0x2a0, 0x2a8, 0x2b0, 0x2ba, 0x2c2, 0x2ca, 0x2d2, 0x2da, 0x2e2, 0x2ea, 0x2f2, 0x310 };
    private static readonly ushort[] kEnding_Credits_DigitChar = { 0x3ce6, 0x3cf6 };

    private static ushort kEnding_MapData(int i) => Assets.GetAssetU16(Assets.kEnding_MapData_idx, i);

    private static readonly ushort[] kEnding_Credits_Lines = { 394 };   // the credits' lines (a version's own)

    public static void Credits_AddNextAttribution()
    {  // 8ebe24
        int dst = vram_upload_offset >> 1;  // index into vram_upload_data (uint16)

        Set_vram_upload_data(dst + 0, swap16(R16));
        Set_vram_upload_data(dst + 1, 0x3e40);
        Set_vram_upload_data(dst + 2, kEnding_MapData(159));
        dst += 3;

        if (R18 < VersionTables.Words("kEnding_Credits_Lines", kEnding_Credits_Lines)[0])
        {
            int src = Assets.GetAssetU16(Assets.kEnding_Credits_Offs_idx, R18);  // &kEnding_Credits_Text[kEnding_Credits_Offs[R18]]
            if (Assets.GetAssetU8(Assets.kEnding_Credits_Text_idx, src) != 0xff)
            {
                Set_vram_upload_data(dst++, swap16((ushort)(R16 + Assets.GetAssetU8(Assets.kEnding_Credits_Text_idx, src++))));
                int n = Assets.GetAssetU8(Assets.kEnding_Credits_Text_idx, src++);
                Set_vram_upload_data(dst++, swap16((ushort)n));
                n = (n + 1) >> 1;
                do
                {
                    Set_vram_upload_data(dst++, kEnding_MapData(Assets.GetAssetU8(Assets.kEnding_Credits_Text_idx, src++)));
                } while (--n != 0);
            }

            if (GameHost.Story.CreditsTellDeaths && ((ending_which_dung & 1) != 0 || R18 * 2 == kEnding_Digits_ScrollY[ending_which_dung >> 1]))
            {
                int t = VersionTables.Words("kEnding_Credits_DigitChar", kEnding_Credits_DigitChar)[ending_which_dung & 1];   // (a version's own digits)
                BitConverter.GetBytes((ushort)t).CopyTo(Ram.g_ram, 0xce);  // WORD(g_ram[0xce]) = t

                Set_vram_upload_data(dst + 0, swap16((ushort)(R16 + 0x19)));
                Set_vram_upload_data(dst + 1, 0x500);

                ushort deaths = Get_deaths_per_palace(kEnding_Func9_Tab2[ending_which_dung >> 1]);
                if (deaths >= 1000)
                    deaths = 999;

                Set_vram_upload_data(dst + 4, (ushort)(t + deaths % 10)); deaths /= 10;
                Set_vram_upload_data(dst + 3, (ushort)(t + deaths % 10)); deaths /= 10;
                Set_vram_upload_data(dst + 2, (ushort)(t + deaths));
                dst += 5;
                ending_which_dung++;
            }
        }

        R16 += 0x20;
        if ((R16 & 0x3ff) == 0)
            R16 = (ushort)((R16 & 0x6800) ^ 0x800);
        vram_upload_offset = (ushort)(dst * 2);
        Ram.g_ram[Ram.vram_upload_data_offset + dst * 2] = 0xff;  // BYTE(*dst) = 0xff
        nmi_load_bg_from_vram = 1;
    }

    public static void Credits_AddEndingSequenceText()
    {  // 8ec303
        int dst = 0;  // index into vram_upload_data (uint16)
        Set_vram_upload_data(0, 0x60);
        Set_vram_upload_data(1, 0xfe47);
        Set_vram_upload_data(2, kEnding_MapData(159));
        dst += 3;

        int curo = Assets.GetAssetU16(Assets.kEnding0_Offs_idx, submodule_index >> 1);
        int endo = Assets.GetAssetU16(Assets.kEnding0_Offs_idx, (submodule_index >> 1) + 1);
        do
        {
            Set_vram_upload_data(dst + 0, (ushort)(Assets.GetAssetU8(Assets.kEnding0_Data_idx, curo + 0) | Assets.GetAssetU8(Assets.kEnding0_Data_idx, curo + 1) << 8));
            Set_vram_upload_data(dst + 1, (ushort)(Assets.GetAssetU8(Assets.kEnding0_Data_idx, curo + 2) | Assets.GetAssetU8(Assets.kEnding0_Data_idx, curo + 3) << 8));
            int m = (Get_vram_upload_data(dst + 1) >> 9) & 0x7f;
            dst += 2; curo += 4;
            do
            {
                Set_vram_upload_data(dst++, kEnding_MapData(Assets.GetAssetU8(Assets.kEnding0_Data_idx, curo++)));
            } while (--m >= 0);
        } while (curo != endo);

        vram_upload_offset = (ushort)(dst * 2);
        Ram.g_ram[Ram.vram_upload_data_offset + dst * 2] = 0xff;  // BYTE(*dst) = 0xff
        nmi_load_bg_from_vram = 1;
    }

    public static void Credits_BrightenTriangles()
    {
        if ((frame_counter & 15) == 0 && ++INIDISP_copy == 15) submodule_index++;
        Credits_AnimateTheTriangles();
    }

    public static void Credits_StopCreditsScroll()
    {
        if (--Ram.g_ram[0xC8] == 0) // --BYTE(R16)
        {
            darkening_or_lightening_screen = 0;
            palette_filter_countdown = 0;
            Ram.g_ram[0xC00B] = 0x1f; Ram.g_ram[0xC00C] = 0;  // WORD(mosaic_target_level) = 0x1f
            submodule_index++;
            R16 = VersionTables.Byte("kCredits_StopDelay", 0xc0); R18 = 0;
        }
        Credits_AnimateTheTriangles();
    }

    public static void Credits_FadeAndDisperseTriangles()
    {
        Ram.g_ram[0xC8]--; // BYTE(R16)--
        if (Ram.g_ram[0xCA] == 0) // !BYTE(R18)
        {
            LoadGfx.ApplyPaletteFilter_bounce();
            if ((byte)palette_filter_countdown != 0)
            {
                Credits_AnimateTheTriangles();
                return;
            }
            Ram.g_ram[0xCA]++; // BYTE(R18)++
        }
        if (Ram.g_ram[0xC8] != 0) // BYTE(R16)
        {
            Credits_AnimateTheTriangles();
            return;
        }
        if (GameCode.Has(CodeDifference.CreditsPalFadeCounters))
            Ram.g_ram[0xD3] = 8;   // the end's fade: every 8 frames from now
        submodule_index++;
        PaletteFilter_WishPonds_Inner();
    }

    public static void Credits_FadeInTheEnd()
    {
        if (GameCode.Has(CodeDifference.CreditsPalFadeCounters) ? Credits_PalFadeStep() : (frame_counter & 7) == 0)
        {
            PaletteFilter_SP5F();
            if ((byte)palette_filter_countdown == 0) submodule_index++;
        }
        Credits_HangForever();
    }

    /// <summary>CodeDifference.CreditsTextColor: the credits' text colour (main palette colour 29) the version's own
    /// as each scene loads (the France one's 0x3084: VersionTables kCreditsTextColor).</summary>
    private static void Credits_SetTextColor()
    {
        if (GameCode.Has(CodeDifference.CreditsTextColor))
            Set_main_palette_buffer(29, VersionTables.Word("kCreditsTextColor", 0));
    }

    // ---- CodeDifference.CreditsPalFadeCounters: the PAL versions' own counters ($D1, $D3, $D5) ----

    private static ushort ReadU16(int at) => (ushort)(Ram.g_ram[at] | Ram.g_ram[at + 1] << 8);
    private static void WriteU16(int at, ushort v) { Ram.g_ram[at] = (byte)v; Ram.g_ram[at + 1] = (byte)(v >> 8); }

    /// <summary>The credits' scroll counter: 3 frames.</summary>
    private static void Credits_StartPalScrollCounter()
    {
        WriteU16(0xD1, 3);
        WriteU16(0xD5, 0);
    }

    /// <summary>The credits scroll every 3, 3 and 4 frames (the C: every 4th frame).</summary>
    private static bool Credits_PalScrollStep()
    {
        ushort left = (ushort)(ReadU16(0xD1) - 1);
        WriteU16(0xD1, left);
        if (left != 0)
            return false;
        WriteU16(0xD1, 3);
        ushort turn = (ushort)(ReadU16(0xD5) + 1);
        WriteU16(0xD5, turn);
        if (turn == 3)
        {
            WriteU16(0xD5, 0);
            WriteU16(0xD1, 4);
        }
        return true;
    }

    /// <summary>The end's fade every 8 frames from its start (the C: when the frame counter is a multiple of 8).</summary>
    private static bool Credits_PalFadeStep()
    {
        if (--Ram.g_ram[0xD3] != 0)
            return false;
        Ram.g_ram[0xD3] = 8;
        return true;
    }

    public static void Credits_HangForever()
    {
        // THE END text - 4 OAM entries
        int[] xs = { -96, -80, -64, -48 };
        byte[] tiles = { 0x00, 0x02, 0x04, 0x06 };
        for (int i = 0; i < 4; i++)
        {
            int oam = 0x800 + i * 4;
            Ram.g_ram[oam] = (byte)xs[i];
            Ram.g_ram[oam + 1] = unchecked((byte)-72);
            Ram.g_ram[oam + 2] = tiles[i];
            Ram.g_ram[oam + 3] = 0x3b;
            Set_bytewise_extended_oam(i, 2);
        }
    }

    public static void CrystalCutscene_InitializePolyhedral()
    {
        poly_config1 = 156;
        poly_config_color_mode = 1;
        is_nmi_thread_active = 1;
        intro_did_run_step = 1;
        poly_base_x = 32; poly_base_y = 32;
        Ram.g_ram[0x1F08] = 32; // BYTE(poly_var1)
        poly_which_model = 0;
        poly_a = 16;
        TS_copy = 0; TM_copy = 0x16;
    }

    // Additional offset constants needed
}
