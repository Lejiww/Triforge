using static Triforge.ZeldaGame.Ram;
using static Triforge.ZeldaGame.LoadGfx;

namespace Triforge.ZeldaGame;

/// <summary>ending.c (the title, the attract mode, the end) as other versions of the code have it
/// (<see cref="CodeDifference"/>).</summary>
public static partial class Ending
{
    // ---- CodeDifference.TitleWithoutSword: the title with its subtitle card, no sword (Japan 1.0: 0C:C100) ----

    /// <summary>Module00_Intro of that title: a button skips it from step 4; steps 5 to 7 its own (the logo fading in,
    /// the subtitle card, the wait), 8 and 9 the triforce again (the C's 10 and 11).</summary>
    private static void Module00_Intro_TitleCard()
    {
        if (submodule_index >= 4 && ((filtered_joypad_L & 0xc0 | filtered_joypad_H) & 0xd0) != 0)
        {
            FadeMusicAndResetSRAMMirror();
            return;
        }
        switch (submodule_index)
        {
            case 0: Intro_Init(); break;
            case 1: Intro_Init_Continue(); break;
            case 2: case 8: Intro_InitializeTriforcePolyThread(); break;
            case 3: case 4: case 9: Intro_HandleAllTriforceAnimations(); break;
            case 5: Intro_FadeLogoIn(); break;
            case 6: Intro_PopSubtitleCard(); break;
            case 7: Intro_WaitBeforeAttract(); break;
        }
    }

    /// <summary>The logo fades in through the palette filter (the C's IntroZeldaFadein has its own steps), then 32
    /// frames before the card (no sword, no flash). Japan 1.0: 0C:C26B.</summary>
    private static void Intro_FadeLogoIn()
    {
        Intro_HandleAllTriforceAnimations();
        if ((frame_counter & 1) == 0)
            return;
        ApplyPaletteFilter_bounce();
        if ((byte)palette_filter_countdown == 0)
        {
            subsubmodule_index = 0x20;
            submodule_index++;
        }
        else if ((byte)palette_filter_countdown == 13)
        {
            TM_copy = 0x15;
            TS_copy = 0;
        }
    }

    /// <summary>After its wait, the subtitle card shows (scene sprite 3, kind 1). Japan 1.0: 0C:C290.</summary>
    private static void Intro_PopSubtitleCard()
    {
        Intro_HandleAllTriforceAnimations();
        if (--subsubmodule_index != 0)
            return;
        Set_intro_sprite_isinited(3, 1);
        Set_intro_sprite_subtype(3, 1);
        submodule_index++;
    }

    /// <summary>256 frames, then the attract mode (as Intro_WaitPlayer's end). Japan 1.0: 0C:C2A5.</summary>
    private static void Intro_WaitBeforeAttract()
    {
        Intro_HandleAllTriforceAnimations();
        if (--subsubmodule_index != 0 || GameHost.Menus.TitleStays())   // port: a mod may keep the title up
            return;
        main_module_index = 20;
        submodule_index = 0;
        g_ram[0x22] = 0;   // BYTE(link_x_coord)
    }

    /// <summary>The subtitle card under the logo, at (0x80, 0x7e). Japan 1.0: 0C:C6FD.</summary>
    private static void InitializeSceneSprite_TitleCard(int k)
    {
        Set_intro_x_lo(k, 0x80); Set_intro_x_hi(k, 0);
        Set_intro_y_lo(k, 0x7e); Set_intro_y_hi(k, 0);
        Set_intro_sprite_isinited(k, (byte)(Get_intro_sprite_isinited(k) + 1));
    }

    /// <summary>The card's six 16x16 tiles. Japan 1.0: 0C:C711.</summary>
    private static void AnimateSceneSprite_TitleCard(int k)
    {
        AnimateSceneSprite_AddObjectsToOamBuffer(k, kIntroTitleCard_Ents, 0, 6);
    }

    // ---- CodeDifference.JapaneseText ----

    /// <summary>Intro_InitializeMemory with the Japanese text (0C:C17C): 12 steps, its step 8 building the text's
    /// tables (Intro_CreateTextPointers, then the palettes), its step 9 the menus' font sheet (DecompressFontGFX);
    /// the darkening one frame later.</summary>
    private static void Intro_InitializeMemory_WithFont()
    {
        Intro_DisplayLogo();
        int t = subsubmodule_index++;
        if (t >= 12)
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
            case 9: Messaging.JapaneseText.DecompressFontGFX(); break;
            case 10: LoadItemGFXIntoWRAM4BPPBuffer(); break;
            case 11: LoadFollowerGraphics(); break;
        }
    }

    private static readonly sbyte[] kIntroTitleCard_Ents = {
         0, 0, 0x46, 0x0c, 2,   16, 0, 0x48, 0x0c, 2,   32, 0, 0x4a, 0x0c, 2,
        48, 0, 0x4c, 0x0c, 2,   64, 0, 0x4e, 0x0c, 2,   80, 0, 0x60, 0x0c, 2,
    };
}
