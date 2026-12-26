using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Triforge.ZeldaGame;
using Triforge.Diagnostics;
using Triforge.Presentation;
using Triforge.Presentation.Hd;

namespace Triforge.Host.Rendering;

/// <summary>
/// The HD passes over the game's picture (Water, Lights, Atmosphere, Grade): which are on for this picture, the scene
/// they need from the game (<see cref="HdScene"/>, on the CPU), the maps the GPU makes of it (<see cref="HdPrep"/>) and
/// their shader parameters.
/// </summary>
public sealed class HdLayers
{
    private readonly GraphicsDevice _gd;
    private readonly HdPrep _prep;
    private Texture2D _noiseTexture;
    private float _flash, _stormFlash;
    private double _cloudTime;   // the clouds' clock (Presentation.Hd.SkyFx.Wind scales it), one step per game frame
    // the Grade shader's world lights (Api.WorldLights; Screen.fx MAX_LIGHTS): x, y, radius, strength; r, g, b, flicker
    private readonly Vector4[] _gradeLights = new Vector4[Api.LightRegistry.Instance.MaxShown], _gradeLightTints = new Vector4[Api.LightRegistry.Instance.MaxShown];

    public HdLayers(GraphicsDevice gd, ContentManager content)
    {
        _gd = gd;
        _prep = new HdPrep(gd, content);
    }

    /// <summary>While the game loads: what the first picture outdoors needs, made ready.</summary>
    public void Warm()
    {
        _prep.Warm();
        NoiseTexture();
    }

    public bool WaterOn { get; private set; }
    public bool LightsOn { get; private set; }
    public bool AtmosphereOn { get; private set; }
    public bool GradeOn { get; private set; }

    // the light map serves the Lights, Atmosphere and Grade passes
    private bool NeedLightMap => LightsOn || AtmosphereOn || GradeOn;

    public bool HasLightMap => _prep.HasLightMap;
    public bool HasWater => _prep.HasWater;

    /// <summary>Before the PPU draws: which passes this picture has, and what the PPU must capture for them.</summary>
    public void Choose()
    {
        var cfg = Config.Instance;
        // none over the real world map and the parchment: they have their own look (WorldMapArt)
        bool on = GameHost.PortAdditions && !(WorldMapArt.Drawn && cfg.WorldMap >= 2);
        WaterOn = on && cfg.EnhWater;
        LightsOn = on && cfg.EnhLights;
        AtmosphereOn = on && (cfg.EnhAtmosphere || cfg.EnhShadows || cfg.EnhCloudShadows || cfg.EnhDarkMiasma);
        // A mod's color grade or sky (Presentation.Hd.ScreenGrade / Sky): its pass needs the HUD map too.
        GradeOn = on && (Presentation.Hd.GradeFx.IsSet || Presentation.Hd.SkyFx.IsSet || HdScene.StormOutside());   // (the storm's night)
        var ppu = ZeldaRtl.Env.ppu;
        ppu.enhCapture = WaterOn || LightsOn || AtmosphereOn || GradeOn;
        ppu.enhNoMath = LightsOn && HdScene.InDarkRoom() || HdScene.GameRainHidden()
            || HdScene.SunHidden();   // (the rain overlay and the woods' sunlit canopy are the color math)
    }

    /// <summary>After the PPU drew the picture (BGR0, <paramref name="scale"/> times the SNES's size): its scene.</summary>
    public void Build(byte[] pixels, int pitch, int scale, int snesHeight, uint frame, bool firstPicture)
    {
        long pt = Profiler.Begin();
        if (ZeldaRtl.Env.ppu.enhCapture)
        {
            var cfg = Config.Instance;
            HdScene.Update(ZeldaRtl.Env.ppu, snesHeight, (int)frame, pixels, pitch, scale, WaterOn, NeedLightMap,
                cfg.EnhShadows, cfg.EnhReflections);
        }
        Profiler.End("HD scene (CPU)", pt);
        if (firstPicture)
        {
            _stormFlash = HdScene.StormLightning(_stormFlash);
            // (the storm's own lightning lifts the night rather than whitening it: SetGradeParameters; a touch of
            // cold light added only)
            _flash = Math.Max(Presentation.Hd.SkyFx.TakeFlash(), _stormFlash * 0.22f);
        }
        if (firstPicture) _cloudTime += Presentation.Hd.SkyFx.Wind / 60.0;   // (once a game frame, however many pictures)
    }

    /// <summary>Once the picture is in its texture: the passes' maps, made on the GPU.</summary>
    public void Prepare(Texture2D picture, int scale)
    {
        long pt = Profiler.Begin();
        if (ZeldaRtl.Env.ppu.enhCapture)
        {
            _prep.Run(picture, scale, NeedLightMap, WaterOn);
        }
        Profiler.End("HD maps (GPU calls)", pt);
    }

    /// <summary>The clouds' clock (seconds, scaled by the wind), for the world map's clouds too.</summary>
    public float CloudTime => (float)(_cloudTime % 3600.0);

    /// <summary>The Realistic style of the HD water surface: its waves (Content/Water/waves.png) are there.</summary>
    public bool RealWater
    {
        get
        {
            var cfg = Config.Instance;
            if (cfg.EnhWaterStyle != 1 || !cfg.EnhWaterSurface || _wavesFailed)
                return false;
            if (_wavesTexture == null)
                try
                {
                    using var f = System.IO.File.OpenRead(System.IO.Path.Combine(AppContext.BaseDirectory, "Content", "Water", "waves.png"));
                    _wavesTexture = Texture2D.FromStream(_gd, f);
                }
                catch (Exception ex) { _wavesFailed = true; GameLog.LogOnce("waves_err", $"Water waves load failed: {ex.Message}"); }
            return !_wavesFailed;
        }
    }
    private Texture2D _wavesTexture;
    private bool _wavesFailed;
    private readonly Vector4[] _ripples = new Vector4[HdScene.kMaxRipples];

    // Waves and clouds shared by the Water and Atmosphere passes and the world map (Hd.EnhNoise), made the first time
    // it is needed.
    public Texture2D NoiseTexture()
    {
        if (_noiseTexture == null)
        {
            _noiseTexture = new Texture2D(_gd, EnhNoise.Size, EnhNoise.Size, false, SurfaceFormat.Color);
            _noiseTexture.SetData(EnhNoise.Build());
        }
        return _noiseTexture;
    }

    // Weather and sky of the picture, for the cloud shadows and the sky mirrored in the water.
    private void SetSkyParameters(Effect fx, uint frame)
    {
        fx.Parameters["NoiseTexture"]?.SetValue(NoiseTexture());
        fx.Parameters["Time"]?.SetValue((float)(frame / 60.0 % 3600.0));
        fx.Parameters["Outdoors"]?.SetValue(HdScene.Outdoors ? 1f : 0f);
        fx.Parameters["DarkWorld"]?.SetValue(HdScene.DarkWorld ? 1f : 0f);
        fx.Parameters["Raining"]?.SetValue(HdScene.Raining ? 1f : 0f);
        fx.Parameters["NightLevel"]?.SetValue(Math.Clamp(Presentation.Hd.GradeFx.Darkness, 0f, 1f));   // (a mod's night: the moon on the water)
        fx.Parameters["RainFalls"]?.SetValue(HdScene.Raining && !HdScene.Sheltered ? 1f : 0f);   // none under the bridge
        fx.Parameters["CloudTime"]?.SetValue((float)(_cloudTime % 3600.0));
        fx.Parameters["CloudCover"]?.SetValue(Presentation.Hd.SkyFx.CloudCover is float cc ? Math.Clamp(cc, 0f, 1f) : -1f);
    }

    /// <summary>The HD pass's own parameters (nothing for the filters and screen effects).</summary>
    public void SetParameters(Effect fx, string technique, uint frame, int snesWidth, int snesHeight)
    {
        fx.Parameters["Spotlight"]?.SetValue(HdScene.Spotlight ? 1f : 0f);
        switch (technique)
        {
            case "Grade":
                SetGradeParameters(fx, frame, snesWidth, snesHeight);
                break;
            case "Atmosphere":
            {
                var cfg = Config.Instance;
                fx.Parameters["EnhTexture"].SetValue(_prep.LightMap);
                SetSkyParameters(fx, frame);
                fx.Parameters["WorldOrigin"].SetValue(new Vector2(HdScene.WorldLeft % 4096, HdScene.WorldTop % 4096));
                fx.Parameters["LostWoods"].SetValue(HdScene.LostWoods ? 1f : 0f);
                fx.Parameters["CloudStrength"].SetValue(cfg.EnhAtmosphere ? 1f : 0f);
                fx.Parameters["CloudShadowStrength"].SetValue(cfg.EnhCloudShadows ? 1f : 0f);
                fx.Parameters["MiasmaStrength"].SetValue(cfg.EnhDarkMiasma ? 1f : 0f);
                fx.Parameters["ShadowStrength"].SetValue(cfg.EnhShadows ? 1f : 0f);
                break;
            }
            case "Lights":
                float power = Math.Clamp(Engine.Settings.SettingsStore.General.Effects.LightStrength, 0, 100) / 100f;
                fx.Parameters["LightPower"]?.SetValue(HdScene.StormNight ? 1f : power);   // (the lightning by the windows is no flame's)
                fx.Parameters["EnhTexture"].SetValue(_prep.LightMap);
                fx.Parameters["DarkRoom"].SetValue(HdScene.Lit ? 1f : 0f);
                fx.Parameters["GlowStrength"].SetValue((HdScene.DarkRoom ? 0.9f : HdScene.Ambience ? 0.8f : 0.45f) * power);
                fx.Parameters["TorchLight"]?.SetValue(1.3f * power);   // the flames' light around them in a lit room
                fx.Parameters["StormNight"]?.SetValue(HdScene.StormNight ? 1f : 0f);
                fx.Parameters["Lightning"]?.SetValue(HdScene.Lightning);
                fx.Parameters["StormTime"]?.SetValue((float)(HdScene.Frame % 216_000 / 60.0));   // the water on the panes
                fx.Parameters["WorldOrigin"]?.SetValue(new Vector2(HdScene.WorldLeft % 4096, HdScene.WorldTop % 4096));
                break;
            case "Water":
            {
                var cfg = Config.Instance;
                fx.Parameters["EnhTexture"].SetValue(_prep.WaterInfo);
                fx.Parameters["ReflectionTexture"].SetValue(_prep.WaterReflection);
                fx.Parameters["TintTexture"].SetValue(_prep.WaterTint);
                if (RealWater)
                {
                    fx.Parameters["WavesTexture"]?.SetValue(_wavesTexture);
                    fx.Parameters["DeepTexture"]?.SetValue(_prep.WaterDeep);
                    fx.Parameters["ShallowTexture"]?.SetValue(_prep.WaterShallow);
                    Array.Clear(_ripples);
                    for (int i = 0; i < HdScene.Ripples.Count; i++)
                    {
                        var r = HdScene.Ripples[i];
                        _ripples[i] = new Vector4(r.X - HdScene.WorldLeft, r.Y - HdScene.WorldTop, (HdScene.Frame - r.Born) / (float)HdScene.kRippleFrames, r.Strength);
                    }
                    fx.Parameters["Ripples"]?.SetValue(_ripples);
                }
                SetSkyParameters(fx, frame);
                fx.Parameters["WorldOrigin"].SetValue(new Vector2(HdScene.WorldLeft % 4096, HdScene.WorldTop % 4096));
                fx.Parameters["ReflectionStrength"].SetValue(cfg.EnhReflections ? 1f : 0f);
                fx.Parameters["SkyStrength"].SetValue(!cfg.EnhSkyReflection ? 0f : HdScene.Outdoors ? 1f : 0.8f);
                fx.Parameters["GlintStrength"].SetValue(!cfg.EnhWaterGlints ? 0f : HdScene.Outdoors ? 1f : 0.5f);
                fx.Parameters["CausticStrength"].SetValue(cfg.EnhCaustics ? 1f : 0f);
                fx.Parameters["SurfaceHd"].SetValue(cfg.EnhWaterSurface ? 1f : 0f);
                fx.Parameters["FoamStrength"].SetValue(cfg.EnhWaterSurface && cfg.EnhWaterFoam ? 1f : 0f);
                fx.Parameters["MistStrength"].SetValue(cfg.EnhWaterMist ? 1f : 0f);
                break;
            }
        }
    }

    private void SetGradeParameters(Effect fx, uint frame, int snesWidth, int snesHeight)
    {
        var ppu = ZeldaRtl.Env.ppu;
        fx.Parameters["EnhTexture"].SetValue(_prep.LightMap);
        SetSkyParameters(fx, frame);
        fx.Parameters["WorldOrigin"].SetValue(new Vector2(HdScene.WorldLeft % 4096, HdScene.WorldTop % 4096));
        float fade = Presentation.Hd.GradeFx.Fade;   // (a mod's fade over its grade)
        fx.Parameters["GradeTint"].SetValue(new Vector3(Presentation.Hd.GradeFx.Red, Presentation.Hd.GradeFx.Green, Presentation.Hd.GradeFx.Blue) * fade);
        fx.Parameters["GradeSaturation"].SetValue(Presentation.Hd.GradeFx.Saturation);
        // the story's stormy night outdoors (HdScene.StormOutside): a real night, Link's lamp lighting his way if he has it
        bool storm = HdScene.StormOutside();
        fx.Parameters["StormCold"]?.SetValue(storm ? 0.75f : 0f);
        // a strike shows the world for an instant, cold and white, before the night falls back
        float darkness = Math.Max(Presentation.Hd.GradeFx.Darkness, storm ? HdScene.kStormDarkness * (1f - Math.Min(_stormFlash * 1.6f, 0.85f)) : 0f);
        float lamp = storm && Ram.link_item_torch != 0 ? Math.Max(Presentation.Hd.GradeFx.LightRadius, 44f) : Presentation.Hd.GradeFx.LightRadius;
        fx.Parameters["GradeDarkness"].SetValue(Math.Clamp(darkness, 0f, 5f));
        fx.Parameters["GradeLightRadius"].SetValue(Math.Max(0f, lamp));
        fx.Parameters["GradeLightWarmth"].SetValue(Math.Clamp(Presentation.Hd.GradeFx.LightWarmth, 0f, 1f));
        fx.Parameters["GradeFog"].SetValue(Math.Clamp(Presentation.Hd.GradeFx.Fog, 0f, 1f));
        fx.Parameters["GradeFogColor"].SetValue(new Vector3(Presentation.Hd.GradeFx.FogRed, Presentation.Hd.GradeFx.FogGreen, Presentation.Hd.GradeFx.FogBlue));
        fx.Parameters["GradeAutumn"].SetValue(Math.Clamp(Presentation.Hd.GradeFx.Autumn, 0f, 1f));
        fx.Parameters["GradeSnow"].SetValue(Math.Clamp(Presentation.Hd.GradeFx.Snow, 0f, 1f));
        // Link's middle on the picture (the light he carries)
        float lx = Ram.link_x_coord + MotionSmoothing.LinkDX - Ram.BG2HOFS_copy2 - MotionSmoothing.CamDX - ppu.viewShiftX + ppu.extraLeftRight + 8;
        float ly = Ram.link_y_coord + MotionSmoothing.LinkDY - Ram.BG2VOFS_copy2 - MotionSmoothing.CamDY + ppu.viewShiftY + 12 - (sbyte)Ram.link_z_coord;
        fx.Parameters["GradeLightPos"].SetValue(new Vector2(lx, ly));
        int face = (Ram.link_direction_facing >> 1) & 3;   // 0 up, 1 down, 2 left, 3 right: the lamp's cone
        fx.Parameters["GradeLightFace"]?.SetValue(new Vector2(face == 2 ? -1 : face == 3 ? 1 : 0, face == 0 ? -1 : face == 1 ? 1 : 0));
        // the mods' lights in the world (Api.WorldLights) that reach the view, on the picture
        int left = Ram.BG2HOFS_copy2 + MotionSmoothing.CamDX + ppu.viewShiftX - ppu.extraLeftRight, top = Ram.BG2VOFS_copy2 + MotionSmoothing.CamDY - ppu.viewShiftY;
        var lights = Api.LightRegistry.Instance.InView(left, top, snesWidth, snesHeight);
        for (int i = 0; i < _gradeLights.Length; i++)
        {
            var l = i < lights.Count ? lights[i] : null;
            _gradeLights[i] = l == null ? Vector4.Zero : new Vector4(l.X - left, l.Y - top, l.Radius, Math.Clamp(l.Strength, 0f, 1f));
            _gradeLightTints[i] = l == null ? Vector4.One : new Vector4(l.Color.Red, l.Color.Green, l.Color.Blue, Math.Clamp(l.Flicker, 0f, 1f));
        }
        fx.Parameters["GradeLights"].SetValue(_gradeLights);
        fx.Parameters["GradeLightTints"].SetValue(_gradeLightTints);
        fx.Parameters["FallKind"].SetValue((float)Presentation.Hd.SkyFx.Fall);
        fx.Parameters["FallAmount"].SetValue(Presentation.Hd.SkyFx.Amount);
        fx.Parameters["WindScale"].SetValue(Presentation.Hd.SkyFx.Wind);
        fx.Parameters["FlashLevel"].SetValue(_flash);
        var sky = Presentation.Hd.SkyFx.RainbowStrength;
        fx.Parameters["Rainbow"].SetValue(sky > 0f ? new Vector4(Presentation.Hd.SkyFx.RainbowX - left, Presentation.Hd.SkyFx.RainbowY - top,
            Presentation.Hd.SkyFx.RainbowRadius, sky) : Vector4.Zero);
    }
}
