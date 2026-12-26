using System;
using System.IO;
using System.Runtime.InteropServices;
using Triforge.Snes;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>The steps of the game's start, before the window shows: settings, game data, the engine's setup.</summary>
public static class GameStartup
{
    [DllImport("winmm.dll")]
    private static extern uint timeBeginPeriod(uint ms);

    /// <summary>Sleep(1) lasts a whole 15.6 ms system tick otherwise, too coarse to pace pictures and game frames.</summary>
    public static void FineTimer()
    {
        try { if (OperatingSystem.IsWindows()) timeBeginPeriod(1); } catch (Exception) { }
    }

    /// <summary>settings.json (the game's config made from it), the key bindings, the widescreen ratio when automatic.</summary>
    public static Config LoadSettings()
    {
        Engine.Settings.SettingsStore.Load();
        Presentation.Input.InputBindings.Load();
        var cfg = Config.Instance;
        Display.ResolveAutoAspect(cfg);
        return cfg;
    }

    /// <summary>The game's data (GameFolders.AssetsFile: the launcher's, else Assets/zelda3_assets.dat; Link's graphics, the tile sets), then the engine.</summary>
    public static void LoadGame(Config cfg)
    {
        Assets.LoadAssets(GameFolders.AssetsFile);
        VersionTables.LoadBeside(GameFolders.AssetsFile);   // another version's own tables of the code (its words in tiles, its colours)
        Assets.LoadLinkGraphics(cfg.LinkGraphics);
        LoadGfx.InitializeStaticTilesetData();
        ZeldaRtl.Initialize();
    }

    /// <summary>
    /// The options menu changed a setting: the picture's shape (aspect ratio, taller screen; Auto follows the
    /// resolution) read again from the settings and given to the PPU.
    /// </summary>
    public static void ApplyPictureShape(Config cfg)
    {
        cfg.ExtendedAspectRatio = 0;
        cfg.ExtendY = false;
        cfg.AutoAspect = false;
        cfg.Features0 &= ~(Features.kFeatures0_ExtendScreen64 | Features.kFeatures0_WidescreenVisualFixes);
        Config.Apply(new[] { Engine.Settings.ConfigTranslation.PictureShape(Engine.Settings.SettingsStore.General) });
        Display.ResolveAutoAspect(cfg);
        if (ImposedShape is { } shape)
        {
            // a game played together: the host's shape, whatever the settings say (it changes which enemies are awake)
            if (s_ownWideCamera == null)
                s_ownWideCamera = cfg.WideCamera;
            cfg.ExtendedAspectRatio = (byte)Math.Clamp(shape.Sides, 0, (int)Ppu.kPpuExtraLeftRight);
            cfg.ExtendY = shape.Taller;
            cfg.WideCamera = shape.WideCamera;
            if (cfg.ExtendedAspectRatio != 0)
                cfg.Features0 |= Features.kFeatures0_ExtendScreen64 | Features.kFeatures0_WidescreenVisualFixes;
        }
        else if (s_ownWideCamera is { } own)
        {
            cfg.WideCamera = own;   // the settings' own again
            s_ownWideCamera = null;
        }
        ZeldaRtl.Env.ppu.extraLeftRight = (byte)Math.Min((int)cfg.ExtendedAspectRatio, (int)Ppu.kPpuExtraLeftRight);
        // the last frame's sides are not this picture's: the fast renderer would draw them outside it (a black picture)
        ZeldaRtl.Env.ppu.SetExtraSideSpace(0, 0, 0);
        ZeldaRtl.Env.ppu.SetViewShift(0, 0);
        // the taller screen is told now, not by the next picture drawn: a replay's first frames are played before it, unseen
        int flags = ZeldaRtl.Env.ppu.renderFlags & ~Ppu.kPpuRenderFlags_Height240;
        ZeldaRtl.Env.ppu.renderFlags = (byte)(cfg.ExtendY ? flags | Ppu.kPpuRenderFlags_Height240 : flags);
    }

    /// <summary>The picture's shape a game played together imposes (IHostServices.ImposeViewShape), null: the settings'.</summary>
    public static (int Sides, bool Taller, bool WideCamera)? ImposedShape;

    private static bool? s_ownWideCamera;   // the settings' wide camera while another is imposed

    /// <summary>The languages of the game's dialogue in its data (kDialogueMap), the first one its ROM's.</summary>
    public static System.Collections.Generic.List<string> DataLanguages()
    {
        var list = new System.Collections.Generic.List<string>();
        for (int i = 0; i < 32; i++)
        {
            MemBlk mb = Assets.kDialogueMap(i);
            if (mb.ptr == null)
                break;
            MemBlk name = TypeHelpers.FindIndexInMemblk(mb, 0);
            if (name.ptr == null)
                break;
            list.Add(System.Text.Encoding.UTF8.GetString(name.ptr, name.offset, name.size));
        }
        return list;
    }

    /// <summary>The settings the engine takes once: the PPU's side space, the language (over ZeldaRtl.Initialize's), MSU.</summary>
    public static void ConfigureGame(Config cfg)
    {
        ZeldaRtl.Env.ppu.extraLeftRight = (byte)Math.Min((int)cfg.ExtendedAspectRatio, (int)Ppu.kPpuExtraLeftRight);
        // the language asked when the game's data has it; else the data's own first language (its ROM's: the USA one's
        // is what ZeldaRtl.Initialize set, the same); the data made from another version holds its own language only
        var langs = DataLanguages();
        string lang = !string.IsNullOrEmpty(cfg.Language) && langs.Contains(cfg.Language) ? cfg.Language : langs.Count > 0 ? langs[0] : null;
        if (lang != null && (lang != "us" || !string.IsNullOrEmpty(cfg.Language)))
            ZeldaRtl.ZeldaSetLanguage(lang);
        DialogueAlphabets.Language = lang ?? "us";
        if (cfg.EnableMsu != 0)
            Audio.EnableMsu(cfg.EnableMsu);
    }
}
