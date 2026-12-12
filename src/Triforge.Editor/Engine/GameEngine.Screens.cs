using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor.Engine;

/// <summary>The game's screens the database shows as the game draws them.</summary>
public enum GameScreen { Title, FileSelect, Menu, GameOver, Credits }

public static partial class GameEngine
{
    /// <summary>What the last screen made went through (the self test reads it).</summary>
    public static string LastScreenTrace { get; private set; } = "";

    /// <summary>
    /// One of the game's screens as the game draws it (256 x 224): the game started again and played to it (the title,
    /// Start pressed for the file select; Link outside his house for the menu, with no more hearts for game over; the
    /// end sequence's first scene), its picture taken, then the game file again as at the editor's start.
    /// </summary>
    public static Task<Picture> Screen(GameScreen which) => Run(() =>
    {
        // (the end sequence saves the game file: nothing of it written, the save memory as before after)
        bool foreign = !ZeldaRtl.ForeignGame;
        if (foreign) ZeldaRtl.BeginForeignGame();
        try
        {
            int f = 0;
            void Frames(int n, int input = 0) { for (int i = 0; i < n; i++, f++) ZeldaRtl.RunFrame(input); }
            void Until(Func<bool> done, int most, int input = 0) { for (int i = 0; i < most && !done(); i++, f++) ZeldaRtl.RunFrame(input); }
            switch (which)
            {
                case GameScreen.Title:
                case GameScreen.FileSelect:
                    ZeldaRtl.Reset(false);
                    Until(() => main_module_index == 0 && submodule_index >= 8, 1400);
                    Frames(30);
                    if (which == GameScreen.FileSelect)
                    {
                        Frames(4, 1 << 3);   // Start
                        Until(() => main_module_index == 1 && submodule_index >= 5, 600);
                        Frames(60);
                    }
                    break;
                case GameScreen.Menu:
                    GoOutdoors(0x2c, AreaMap(0x2c));   // (outside Link's house: the menu as one plays)
                    ClearTextLayer();
                    Frames(30);
                    Frames(2, 1 << 3);   // Start
                    Until(() => main_module_index == 0x0e && submodule_index == 1 && subsubmodule_index >= 4, 200);
                    Frames(60);
                    break;
                case GameScreen.GameOver:
                    GoOutdoors(0x2c, AreaMap(0x2c));
                    ClearTextLayer();
                    Frames(10);
                    link_health_current = 0; link_give_damage = 8;   // (his last heart taken)
                    Until(() => main_module_index == 0x12 && submodule_index >= 9, 1200);
                    Frames(120);
                    break;
                case GameScreen.Credits:
                    Boot2();
                    // the end sequence's first scene (Hyrule Castle), as the Triforce's room leaves the game
                    main_module_index = 0x1a; submodule_index = 0; subsubmodule_index = 0;
                    irq_flag = 255; is_nmi_thread_active = 0; nmi_flag_update_polyhedral = 0; savegame_is_darkworld = 0;
                    Frames(700);
                    break;
            }
            LastScreenTrace = $"{which}: frame {f}, module {main_module_index:X2}/{submodule_index:X2}/{subsubmodule_index:X2}";
            // drawn as wide as the game's view is (its side space), the SNES's 256 x 224 in its middle
            int side = ZeldaRtl.Env.ppu.extraLeftRight, wide = 256 + 2 * side;
            var buf = new byte[wide * 240 * 4];
            ZeldaRtl.DrawPpuFrame(buf, wide * 4, Triforge.Snes.Ppu.kPpuRenderFlags_NewRenderer);
            var pic = new Picture(256, 224);
            for (int y = 0; y < 224; y++)
                for (int x = 0; x < 256; x++)
                {
                    int i = (y * 256 + x) * 4, j = (y * wide + x + side) * 4;
                    pic.Bgra[i] = buf[j]; pic.Bgra[i + 1] = buf[j + 1]; pic.Bgra[i + 2] = buf[j + 2]; pic.Bgra[i + 3] = 255;
                }
            return pic;
        }
        finally
        {
            if (foreign) ZeldaRtl.EndForeignGame();
            Boot2();
        }
    });

    // the text layer's map (BG3) blank: what the editor's game showed before (its first room's message) gone
    private static void ClearTextLayer()
    {
        var vram = ZeldaRtl.Env.ppu.vram;
        for (int i = 0x6000; i < 0x6800; i++) vram[i] = 0x207f;
        flag_update_hud_in_nmi = 1;
    }

    // the game file again, as at the start (every map shown is reached from there)
    private static void Boot2()
    {
        ZeldaRtl.Reset(false);
        for (int i = 0; i < 4; i++) ZeldaRtl.RunFrame(0);
        main_module_index = 5;
        submodule_index = 0;
        subsubmodule_index = 0;
        for (int i = 0; i < 600 && !(main_module_index == 7 && submodule_index == 0); i++) ZeldaRtl.RunFrame(0);
    }
}
