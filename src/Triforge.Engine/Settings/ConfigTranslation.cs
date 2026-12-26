using System.Collections.Generic;
using System.Globalization;
using Triforge.ZeldaGame;

namespace Triforge.Engine.Settings;

/// <summary>
/// The engine's settings told to the original game in its own terms: the (section, key, value) lines of the C's
/// zelda3.ini, handed to its config parser (<see cref="Config.Load"/>, <see cref="Config.Apply"/>), so the game's
/// config is set exactly as the C sets it.
/// </summary>
public static class ConfigTranslation
{
    private static string B(bool v) => v ? "1" : "0";
    private static string I(int v) => v.ToString(CultureInfo.InvariantCulture);

    /// <summary>The general settings. <paramref name="atStart"/>: with the ones only taken at start (the picture's shape).</summary>
    public static List<(string Section, string Key, string Value)> General(EngineSettings s, bool atStart)
    {
        var d = s.Display;
        var e = s.Effects;
        var a = s.Audio;
        var c = s.Controls;
        var y = s.System;
        var l = new List<(string, string, string)>
        {
            ("Graphics", "WindowSize", string.IsNullOrEmpty(d.Resolution) ? "Auto" : d.Resolution),
            ("Graphics", "WindowScale", I(d.WindowScale)),
            ("Graphics", "Fullscreen", B(d.Fullscreen)),
            ("Graphics", "FillScreen", B(d.FillScreen)),
            ("Graphics", "VSync", B(d.VSync)),
            ("Graphics", "FpsLimit", I(d.FpsLimit)),
            ("Graphics", "NewRenderer", B(d.FastRenderer)),
            ("Graphics", "Filter", d.Filter ?? ""),
            ("Graphics", "ScreenEffect", d.ScreenEffect ?? ""),
            ("Graphics", "MotionSmoothing", B(d.MotionSmoothing)),
            ("General", "ShowFps", I((int)d.ShowFps)),
            ("General", "ShowUps", I((int)d.ShowUps)),
            ("General", "ShowPlayTime", I((int)d.ShowPlayTime)),

            ("Graphics", "EnhWater", B(e.Water)),
            ("Graphics", "EnhWaterSurface", B(e.WaterSurface)),
            ("Graphics", "EnhWaterStyle", e.WaterStyle == WaterStyle.Realistic ? "realistic" : "painted"),
            ("Graphics", "EnhWaterFoam", B(e.WaterFoam)),
            ("Graphics", "EnhWaterMist", B(e.WaterMist)),
            ("Graphics", "EnhReflections", B(e.Reflections)),
            ("Graphics", "EnhSkyReflection", B(e.SkyReflection)),
            ("Graphics", "EnhWaterGlints", B(e.WaterGlints)),
            ("Graphics", "EnhCaustics", B(e.Caustics)),
            ("Graphics", "EnhLights", B(e.Lights)),
            ("Graphics", "EnhAmbience", B(e.Ambience)),
            ("Graphics", "EnhCloudShadows", B(e.CloudShadows)),
            ("Graphics", "EnhDarkMiasma", B(e.DarkMiasma)),
            ("Graphics", "EnhAtmosphere", B(e.Atmosphere)),
            ("Graphics", "EnhShadows", B(e.SoftShadows)),
            ("Graphics", "WorldMap", Config.kWorldMapNames[(int)e.WorldMap]),
            ("Graphics", "EnhancedMode7", B(e.ZoomEffects)),
            ("Graphics", "NoSpriteLimits", B(e.NoSpriteLimit)),
            ("Graphics", "WideCamera", B(e.WideCamera)),

            ("Sound", "EnableAudio", B(a.Enabled)),
            ("Sound", "AudioFreq", I(a.Frequency)),
            ("Sound", "AudioChannels", I(a.Channels)),
            ("Sound", "AudioSamples", I(a.Samples)),
            ("Sound", "Music", B(a.Music)),
            ("Sound", "SoundEffects", B(a.SoundEffects)),
            ("Sound", "EffectSides", I((int)a.EffectSides)),
            ("Sound", "EnableMSU", a.Msu switch
            {
                MsuMode.Msu => "1", MsuMode.Deluxe => "deluxe", MsuMode.Opuz => "opuz", MsuMode.DeluxeOpuz => "deluxe-opuz", _ => "0",
            }),
            ("Sound", "MSUPath", a.MsuPath ?? ""),
            ("Sound", "MSUVolume", I(a.MsuVolume) + "%"),
            ("Sound", "ResumeMSU", B(a.ResumeMsu)),

            ("General", "GameSpeed", I(c.GameSpeed)),
            ("General", "TurboKey", B(c.TurboKey)),
            ("General", "TurboSpeed", I(c.TurboSpeed)),

            ("General", "Autosave", B(y.Autosave)),
            ("Features", "SkipIntroOnKeypress", B(y.SkipIntro)),
            ("Graphics", "DimFlashes", B(y.DimFlashes)),
            ("Graphics", "LinkHairColor", y.LinkHairColor ?? ""),
        };
        if (!string.IsNullOrEmpty(y.Language))
            l.Add(("General", "Language", y.Language));
        if (!string.IsNullOrEmpty(y.LinkGraphics))
            l.Add(("Graphics", "LinkGraphics", y.LinkGraphics));
        if (atStart)
            l.Add(PictureShape(s));
        return l;
    }

    /// <summary>The picture's shape: the aspect ratio and the taller screen.</summary>
    public static (string Section, string Key, string Value) PictureShape(EngineSettings s) =>
        ("General", "ExtendedAspectRatio", (s.Display.TallerScreen ? "extend_y, " : "") + (string.IsNullOrEmpty(s.Display.AspectRatio) ? "4:3" : s.Display.AspectRatio)
            + (s.Display.ConsoleEnemies ? ", unchanged_sprites" : ""));

    /// <summary>A game file's options: the game's [Features].</summary>
    public static List<(string Section, string Key, string Value)> GameFile(GameFileOptions o) => new()
    {
        ("Features", "ItemSwitchLR", B(o.ItemsOnLR)),
        ("Features", "ItemSwitchLRLimit", B(o.LRCycleLimit)),
        ("Features", "TurnWhileDashing", B(o.TurnWhileDashing)),
        ("Features", "MirrorToDarkworld", B(o.MirrorToDarkWorld)),
        ("Features", "CollectItemsWithSword", B(o.SwordCollectsItems)),
        ("Features", "BreakPotsWithSword", B(o.SwordBreaksPots)),
        ("Features", "DisableLowHealthBeep", B(o.NoLowHealthBeep)),
        ("Features", "ShowMaxItemsInYellow", B(o.MaxInYellow)),
        ("Features", "MoreActiveBombs", B(o.MoreBombs)),
        ("Features", "CarryMoreRupees", B(o.BigWallet)),
        ("Features", "CarriedObjectsOnTop", B(o.CarriedObjectsOnTop)),
        ("Features", "MushroomOnce", B(o.MushroomOnce)),
        ("Features", "OpenWorld", B(o.OpenWorld)),
        ("Features", "PondBigGifts", B(o.PondBigGifts)),
        ("Features", "MiscBugFixes", B(o.BugFixes)),
        ("Features", "GameChangingBugFixes", B(o.GameChangingBugFixes)),
        ("Features", "CancelBirdTravel", B(o.CancelBirdTravel)),
    };
}
