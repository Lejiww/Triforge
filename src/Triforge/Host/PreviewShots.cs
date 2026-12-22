using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Triforge.Diagnostics;
using Triforge.Presentation.Hd;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Host;

/// <summary>
/// The HD effects' pictures for the options' help (<see cref="EffectPreviews"/>), taken from the game the player is
/// playing: once the screen has shown an effect at work for a few seconds (water filling a good part of it, a room lit
/// by torches, the world outdoors, the Dark World, the world map), with that effect on, in plain play (no menu, no
/// fade, no turbo), the game's picture only (no HUD of the engine's own, no screen over it), made smaller and kept in
/// saves/previews. One picture at a time, none more often than every few minutes; each only once.
/// </summary>
internal sealed class PreviewShots
{
    private const int kSteady = 150;            // frames the scene must show it, unbroken
    // (the tests' --TF_PREVIEWS=1: pictures in a test run too)
    private const double kGapMinutes = 3;       // between two pictures
    private const int kMaxWidth = 640;

    private EffectPreviews.Kind _seen;
    private int _for;
    private DateTime _last = DateTime.MinValue;

    /// <summary>Before the game's picture is drawn: asks for it when it is worth keeping.</summary>
    public void Look(PictureGrab grab, bool blocked)
    {
        var kind = blocked ? null : Showing();
        if (kind == null || kind != _seen)
        {
            _seen = kind;
            _for = 0;
            return;
        }
        if (++_for < kSteady)
            return;
        _for = 0;   // (asked again in a while: a file looked at)
        if ((DateTime.Now - _last).TotalMinutes < (LaunchArgs.Has("TF_PREVIEWS") ? 0 : kGapMinutes) || EffectPreviews.Taken(kind))
            return;
        _last = DateTime.Now;
        grab.Ask(kMaxWidth, (pixels, w, h) => Task.Run(() => Save(pixels, w, h, EffectPreviews.File(kind))));
    }

    // What the screen shows now, with its effect on (null: nothing worth a picture).
    /// <summary>The scene the screen shows now, worth a picture (the previews, the launcher's clips), or null.</summary>
    public static EffectPreviews.Kind Showing()
    {
        var cfg = Config.Instance;
        var ppu = ZeldaRtl.Env.ppu;
        if (ppu.enhFade < 0.999f || ppu.enhCapture == false)
            return null;
        if (Rendering.WorldMapArt.Drawn)
            return cfg.WorldMap >= 2 ? EffectPreviews.Map : null;
        int mod = main_module_index;
        if (mod is not (7 or 9) || submodule_index != 0 || flag_is_link_immobilized != 0)
            return null;
        int area = HdScene.Width * HdScene.Height;
        if (cfg.EnhWater && HdScene.HasWater && HdScene.WaterPixels > area / 6)
            return EffectPreviews.Water;
        if (cfg.EnhLights && HdScene.Indoors && HdScene.Ambience && cur_palace_index_x2 != 0xff)   // a dungeon's room (torches), not a house
            return EffectPreviews.Lights;
        if (HdScene.Outdoors && !HdScene.Indoors && !HdScene.LostWoods)
        {
            if (HdScene.DarkWorld)
                return cfg.EnhDarkMiasma ? EffectPreviews.DarkWorld : null;
            return cfg.EnhCloudShadows || cfg.EnhAtmosphere || cfg.EnhShadows ? EffectPreviews.Outdoors : null;
        }
        return null;
    }

    // Beside the game: the picture as a PNG.
    private static void Save(Color[] pixels, int w, int h, string file)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string tmp = file + ".tmp";
            using (var f = File.Create(tmp))
                ImageFiles.WritePng(f, pixels, w, h);
            File.Move(tmp, file, overwrite: true);
            GameLog.Log($"preview picture taken: {Path.GetFileName(file)}");
        }
        catch (Exception ex) { GameLog.LogOnce("preview_shot", $"preview picture not saved: {ex.Message}"); }
    }
}
