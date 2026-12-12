using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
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
/// saves/previews. One picture at a time, none more often than every few minutes; each again after a few days.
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

    /// <summary>After the game's picture is drawn into <paramref name="picture"/> (before anything over it).</summary>
    public void AfterGamePicture(GraphicsDevice gd, Rectangle picture, bool blocked)
    {
        var kind = blocked ? null : Showing();
        if (kind == null || kind != _seen)
        {
            _seen = kind;
            _for = 0;
            return;
        }
        if (++_for < kSteady || EffectPreviews.Fresh(kind) || (DateTime.Now - _last).TotalMinutes < (LaunchArgs.Has("TF_PREVIEWS") ? 0 : kGapMinutes))
            return;
        _last = DateTime.Now;
        try { Save(gd, picture, EffectPreviews.File(kind)); }
        catch (Exception ex) { GameLog.LogOnce("preview_shot", $"preview picture not saved: {ex.Message}"); }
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

    // The game's picture, made smaller (an average of the pixels each one covers), as a PNG.
    private static void Save(GraphicsDevice gd, Rectangle picture, string file)
    {
        var view = new Rectangle(0, 0, gd.PresentationParameters.BackBufferWidth, gd.PresentationParameters.BackBufferHeight);
        var r = Rectangle.Intersect(picture, view);
        if (r.Width < 64 || r.Height < 64)
            return;
        var data = new Color[r.Width * r.Height];
        gd.GetBackBufferData(r, data, 0, data.Length);
        int k = Math.Max(1, (int)Math.Ceiling(r.Width / (double)kMaxWidth));
        int w = r.Width / k, h = r.Height / k;
        var small = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int R = 0, G = 0, B = 0;
                for (int dy = 0; dy < k; dy++)
                    for (int dx = 0; dx < k; dx++)
                    {
                        var c = data[(y * k + dy) * r.Width + x * k + dx];
                        R += c.R; G += c.G; B += c.B;
                    }
                int n = k * k;
                small[y * w + x] = new Color(R / n, G / n, B / n, 255);
            }
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        using var tex = new Texture2D(gd, w, h);
        tex.SetData(small);
        string tmp = file + ".tmp";
        using (var f = File.Create(tmp))
            tex.SaveAsPng(f, w, h);
        File.Move(tmp, file, overwrite: true);
        GameLog.Log($"preview picture taken: {Path.GetFileName(file)}");
    }
}
