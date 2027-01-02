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
    private float _flash, _stormFlash;
    private uint _frame;         // the picture's
    private double _cloudTime;   // the clouds' clock (Presentation.Hd.SkyFx.Wind scales it), one step per game frame
    private float _woods;        // the Lost Woods' trees over the picture: 0 none, 1 under them; half a second between the two, as Link walks in
    private bool _wasOutdoors;
    // the night's world lights (Api.WorldLights; Screen.fx MAX_LIGHTS): x, y, radius, strength; r, g, b, their edge
    private readonly Vector4[] _gradeLights = new Vector4[Api.LightRegistry.Instance.MaxShown], _gradeLightTints = new Vector4[Api.LightRegistry.Instance.MaxShown];

    public HdLayers(GraphicsDevice gd, ContentManager content)
    {
        _gd = gd;
        _prep = new HdPrep(gd, content);
        Mods = new ModShaders(gd, this);
    }

    /// <summary>The mods' own shaders.</summary>
    public ModShaders Mods { get; }

    /// <summary>While the game loads: what the first picture outdoors needs, made ready.</summary>
    public void Warm()
    {
        _prep.Warm();
        NoiseTexture();
        Mods.Warm();
    }

    public bool WaterOn { get; private set; }
    public bool LightsOn { get; private set; }
    public bool AtmosphereOn { get; private set; }
    public bool GradeOn { get; private set; }
    /// <summary>The ice that mirrors and shines (the player's option), where the room may have some.</summary>
    public bool IceOn { get; private set; }
    public bool HasIce => _prep.HasIce;
    /// <summary>The soft light around what is bright (the player's option).</summary>
    public bool GlowOn { get; private set; }

    /// <summary>The mods' drawings under the HUD (Game.Ui.Hud.AddUnder) go over this picture: it is the world, not a map.</summary>
    public bool UnderOn { get; private set; }
    /// <summary>The world of this picture is another view's (<see cref="WorldView"/>): the game's own is made too, its HUD and texts apart.</summary>
    public bool OtherWorld { get; private set; }

    /// <summary>An effect's scene in the options, another place than the one the mods know: they draw nothing over it.</summary>
    public bool IsPreview { get; init; }
    // Where the HUD is, for them: asked of the PPU only while they draw something (a mod that darkens the dungeons draws
    // nothing outdoors), and a second longer.
    private bool _underMap;
    private int _underLeft;

    /// <summary>Something was drawn under this picture's HUD.</summary>
    public void UnderDrawn() => _underLeft = 60;

    /// <summary>That is the first time in a while, and the picture was made without where its HUD is: it is to be made again.</summary>
    public bool Incomplete => UnderOn && _underLeft > 0 && !NeedLightMap;

    // the light map serves the Lights, Atmosphere and Grade passes, and what is drawn under the HUD
    private bool NeedLightMap => LightsOn || AtmosphereOn || GradeOn || GlowOn || _underMap || Mods.NeedLight;
    private bool NeedWater => WaterOn || Mods.NeedWater;

    public bool HasLightMap => _prep.HasLightMap;
    public bool HasWater => _prep.HasWater;

    /// <summary>The mods' see-through pictures of this picture, to be laid once its water is drawn (Ppu.extMix): without water in view
    /// they are in the picture already.</summary>
    public bool HasOver { get; private set; }
    private readonly TextureRing _over = new();
    public Texture2D Over => _over.Now;

    /// <summary>The HUD's layer and the texts, apart from the picture while a mod zooms (Ppu.hudApart).</summary>
    public Texture2D Apart => _apart.Now;
    private readonly TextureRing _apart = new();

    /// <summary>Before the PPU draws: which passes this picture has, and what the PPU must capture for them.</summary>
    public void Choose()
    {
        var cfg = Config.Instance;
        // none over a world map: the drawn ones have their own look (WorldMapArt), the original is the console's
        bool on = GameHost.PortAdditions && !WorldMapArt.Drawn;
        WaterOn = on && cfg.EnhWater;
        LightsOn = on && cfg.EnhLights;
        IceOn = on && Engine.Settings.SettingsStore.General.Effects.Ice && HdScene.MayHaveIce();
        GlowOn = on && Engine.Settings.SettingsStore.General.Effects.Glow != Engine.Settings.SoftGlow.Off;
        AtmosphereOn = on && (cfg.EnhAtmosphere || cfg.EnhShadows || cfg.EnhCloudShadows || cfg.EnhDarkMiasma);
        // A mod's color grade or sky (Presentation.Hd.ScreenGrade / Sky): its pass needs the HUD map too.
        GradeOn = on && (Presentation.Hd.GradeFx.IsSet || Presentation.Hd.SkyFx.IsSet || HdScene.StormOutside());   // (the storm's night)
        UnderOn = GameHost.PortAdditions && !IsPreview && Presentation.Ui.UiScreens.HasUnder && !WorldMapArt.Drawn && !ZeldaRtl.DungeonMapShown;
        _underMap = UnderOn && _underLeft > 0;
        if (_underLeft > 0)
            _underLeft--;
        Mods.Choose(GameHost.PortAdditions && !IsPreview, !WorldMapArt.Drawn && !ZeldaRtl.DungeonMapShown, WorldMapArt.Drawn);
        var ppu = ZeldaRtl.Env.ppu;
        OtherWorld = !IsPreview && !WorldMapArt.Drawn && WorldView.Current is { Shows: true };
        ppu.hudApart = !IsPreview && !WorldMapArt.Drawn && Presentation.Hd.Lens.Wanted || OtherWorld;
        ppu.enhCapture = NeedWater || NeedLightMap || IceOn || Mods.NeedScene;
        SpriteFires.Mark(ppu, NeedLightMap);
        ppu.extMixKept = WaterOn || Mods.AtWater;   // (the water is drawn over the picture: what is see-through goes over it)
        ppu.enhNoMath = (LightsOn || Mods.Takes(FxStep.Lights)) && HdScene.InDarkRoom() || HdScene.GameRainHidden()
            || HdScene.SunHidden();   // (the rain overlay and the woods' sunlit canopy are the color math)
    }

    /// <summary>After the PPU drew the picture (BGR0, <paramref name="scale"/> times the SNES's size): its scene.</summary>
    public void Build(byte[] pixels, int pitch, int scale, int snesHeight, uint frame, bool firstPicture)
    {
        long pt = Profiler.Begin();
        if (ZeldaRtl.Env.ppu.enhCapture)
        {
            var cfg = Config.Instance;
            HdScene.Update(ZeldaRtl.Env.ppu, snesHeight, (int)frame, pixels, pitch, scale, NeedWater, NeedLightMap,
                cfg.EnhShadows, cfg.EnhReflections || Mods.NeedWater, IceOn);
        }
        Profiler.End("HD scene (CPU)", pt);
        var ppu = ZeldaRtl.Env.ppu;
        HasOver = ppu.extMixed && ppu.extMixKept && ppu.enhCapture && HdScene.HasWater;
        if (ppu.extMixed && ppu.extMixKept && !HasOver)
            ppu.LayMix(pixels, pitch, scale);
        _frame = frame;
        if (firstPicture)
        {
            _stormFlash = HdScene.StormLightning(_stormFlash);
            // (the storm's own lightning lifts the night rather than whitening it: SetGradeParameters; a touch of
            // cold light added only)
            _flash = Math.Max(Presentation.Hd.SkyFx.TakeFlash(), _stormFlash * 0.22f);
        }
        if (firstPicture)   // (once a game frame, however many pictures)
        {
            _cloudTime += Presentation.Hd.SkyFx.Wind / 60.0;
            float over = HdScene.LostWoods ? 1f : 0f;
            _woods = HdScene.Outdoors && _wasOutdoors ? Math.Clamp(over, _woods - 1 / 32f, _woods + 1 / 32f) : over;
            _wasOutdoors = HdScene.Outdoors;
        }
        if (IsPreview)   // (from one scene to another: no walk between the two)
            _woods = HdScene.LostWoods ? 1f : 0f;
    }

    /// <summary>Once the picture is in its texture: the passes' maps, made on the GPU.</summary>
    public void Prepare(Texture2D picture, int scale)
    {
        var ppu = ZeldaRtl.Env.ppu;
        if (ppu.enhCapture)
        {
            _prep.Run(picture, scale, NeedLightMap, NeedWater, IceOn, Mods.NeedDepths);
        }
        if (HasOver)
            _over.Next(_gd, ppu.roomWidth, ppu.roomLines).SetData(ppu.extMix);
        if (ppu.hudApart)
            _apart.Next(_gd, ppu.roomWidth, 240).SetData(ppu.hudApartPixels);
        Mods.DrawMaps(picture, _frame, picture.Width / scale, picture.Height / scale);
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
    public Texture2D NoiseTexture() => EnhNoise.Texture(_gd);

    // A picture that has no HUD (its map cannot be made: HdPrep).
    private Texture2D NoHud()
    {
        if (_noHud == null)
        {
            _noHud = new Texture2D(_gd, 1, 1);
            _noHud.SetData(new[] { Color.Transparent });
        }
        return _noHud;
    }
    private Texture2D _noHud;

    // Weather and sky of the picture, for the cloud shadows and the sky mirrored in the water.
    internal void SetSkyParameters(Effect fx, uint frame)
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

    /// <summary>The maps a mod's shader reads, by their names in Triforge.fxh; <paramref name="none"/> for one this picture has not.</summary>
    internal void SetMapParameters(Effect fx, Texture2D none)
    {
        fx.Parameters["LightMapTexture"]?.SetValue(HasLightMap ? _prep.LightMap : none);
        fx.Parameters["LayerTexture"]?.SetValue(HasLightMap ? _prep.Capture : none);
        fx.Parameters["LayerPlace"]?.SetValue(HasLightMap ? new Vector3(HdPrep.CaptureColumn, _prep.Capture.Width, _prep.Capture.Height) : Vector3.Zero);
        fx.Parameters["WaterInfoTexture"]?.SetValue(HasWater ? _prep.WaterInfo : none);
        fx.Parameters["WaterTintTexture"]?.SetValue(HasWater ? _prep.WaterTint : none);
        fx.Parameters["WaterReflectionTexture"]?.SetValue(HasWater ? _prep.WaterReflection : none);
        fx.Parameters["WaterDeepTexture"]?.SetValue(HasWater && _prep.HasDepths ? _prep.WaterDeep : none);
        fx.Parameters["WaterShallowTexture"]?.SetValue(HasWater && _prep.HasDepths ? _prep.WaterShallow : none);
    }

    /// <summary>The HD pass's own parameters (nothing for the filters and screen effects).</summary>
    public void SetParameters(Effect fx, string technique, uint frame, int snesWidth, int snesHeight)
    {
        fx.Parameters["Spotlight"]?.SetValue(HdScene.Spotlight ? 1f : 0f);
        switch (technique)
        {
            case "Grade":
                SetGradeParameters(fx, frame);
                break;
            case "NightLights":
                SetNightLights(fx, frame, snesWidth, snesHeight);
                break;
            case "Ice":
                fx.Parameters["EnhTexture"].SetValue(_prep.IceMap);
                fx.Parameters["ReflectionTexture"].SetValue(_prep.IceReflection);
                fx.Parameters["NoiseTexture"]?.SetValue(NoiseTexture());
                fx.Parameters["WorldOrigin"].SetValue(new Vector2(HdScene.DriftLeft, HdScene.DriftTop));
                break;
            case "Edges":
                fx.Parameters["EnhTexture"].SetValue(_prep.LightMap);
                break;
            case "GlowBright" or "Glow":
                fx.Parameters["EnhTexture"].SetValue(_prep.LightMap);
                fx.Parameters["GlowAmount"]?.SetValue(Engine.Settings.SettingsStore.General.Effects.Glow == Engine.Settings.SoftGlow.Strong ? 0.9f : 0.5f);
                break;
            case "Under":
                fx.Parameters["EnhTexture"].SetValue(NeedLightMap && HasLightMap ? _prep.LightMap : NoHud());
                break;
            case "Atmosphere":
            {
                var cfg = Config.Instance;
                fx.Parameters["EnhTexture"].SetValue(_prep.LightMap);
                SetSkyParameters(fx, frame);
                fx.Parameters["WorldOrigin"].SetValue(new Vector2(HdScene.DriftLeft, HdScene.DriftTop));
                // (beside the woods and the swamp in the open world: their mist and rain end softly, as the overlay does)
                int shown = ZeldaGame.OwOverlay.Shown;
                bool isSwampNear = shown == ZeldaGame.OwOverlay.kRain;
                fx.Parameters["LostWoods"].SetValue(shown != 0 && !isSwampNear ? 1f : _woods);
                fx.Parameters["Raining"]?.SetValue(HdScene.Raining || isSwampNear ? 1f : 0f);
                fx.Parameters["RainFalls"]?.SetValue((HdScene.Raining || isSwampNear) && !HdScene.Sheltered ? 1f : 0f);
                var (edge, start) = ZeldaGame.OwOverlay.Edge;
                fx.Parameters["WeatherEdge"]?.SetValue(new Vector4(edge.X, edge.Y, start.X, start.Y));
                fx.Parameters["CloudStrength"].SetValue(cfg.EnhAtmosphere ? 1f : 0f);
                fx.Parameters["MistShows"]?.SetValue(Presentation.Hd.SkyFx.HideMist ? 0f : 1f);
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
                var (red, green, blue) = HdScene.WindowColor ?? (1, 1, 1);
                fx.Parameters["WindowColor"]?.SetValue(new Vector4(red, green, blue, _prep.HasWindowMap ? 1 : 0));
                fx.Parameters["WindowTexture"]?.SetValue(_prep.HasWindowMap ? _prep.WindowMap : _prep.LightMap);
                fx.Parameters["GlowStrength"].SetValue((HdScene.DarkRoom ? 0.9f : HdScene.Ambience ? 0.8f : 0.45f) * power);
                fx.Parameters["TorchLight"]?.SetValue(1.3f * power);   // the flames' light around them in a lit room
                fx.Parameters["StormNight"]?.SetValue(HdScene.StormNight ? 1f : 0f);
                fx.Parameters["Lightning"]?.SetValue(HdScene.Lightning);
                fx.Parameters["StormTime"]?.SetValue((float)(HdScene.Frame % 216_000 / 60.0));   // the water on the panes
                fx.Parameters["WorldOrigin"]?.SetValue(new Vector2(HdScene.DriftLeft, HdScene.DriftTop));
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
                fx.Parameters["WorldOrigin"].SetValue(new Vector2(HdScene.DriftLeft, HdScene.DriftTop));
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

    // The night of the Grade pass: a mod's, or the story's stormy one; a strike shows the world for an instant, cold and white,
    // before the night falls back.
    private float Darkness => Math.Clamp(Math.Max(Presentation.Hd.GradeFx.Darkness,
        HdScene.StormOutside() ? HdScene.kStormDarkness * (1f - Math.Min(_stormFlash * 1.6f, 0.85f)) : 0f), 0f, 5f);

    /// <summary>The Grade pass has a night: its lights are to be drawn first (Screen.fx, NightLights).</summary>
    public bool Night => Darkness > 0f;

    // the picture's corner in the world
    internal static (int Left, int Top) Corner
    {
        get
        {
            var ppu = ZeldaRtl.Env.ppu;
            return (Ram.BG2HOFS_copy2 + MotionSmoothing.CamDX + ppu.viewShiftX - ppu.extraLeftRight, Ram.BG2VOFS_copy2 + MotionSmoothing.CamDY - ppu.viewShiftY);
        }
    }

    private void SetGradeParameters(Effect fx, uint frame)
    {
        fx.Parameters["EnhTexture"].SetValue(_prep.LightMap);
        SetSkyParameters(fx, frame);
        fx.Parameters["WorldOrigin"].SetValue(new Vector2(HdScene.DriftLeft, HdScene.DriftTop));
        float fade = Presentation.Hd.GradeFx.Fade;   // (a mod's fade over its grade)
        fx.Parameters["GradeTint"].SetValue(new Vector3(Presentation.Hd.GradeFx.Red, Presentation.Hd.GradeFx.Green, Presentation.Hd.GradeFx.Blue) * fade);
        fx.Parameters["GradeSaturation"].SetValue(Presentation.Hd.GradeFx.Saturation);
        fx.Parameters["StormCold"]?.SetValue(HdScene.StormOutside() ? 0.75f : 0f);
        fx.Parameters["GradeDarkness"].SetValue(Darkness);
        fx.Parameters["GradeFog"].SetValue(Math.Clamp(Presentation.Hd.GradeFx.Fog, 0f, 1f));
        fx.Parameters["GradeFogColor"].SetValue(new Vector3(Presentation.Hd.GradeFx.FogRed, Presentation.Hd.GradeFx.FogGreen, Presentation.Hd.GradeFx.FogBlue));
        fx.Parameters["GradeAutumn"].SetValue(Math.Clamp(Presentation.Hd.GradeFx.Autumn, 0f, 1f));
        fx.Parameters["GradeSnow"].SetValue(Math.Clamp(Presentation.Hd.GradeFx.Snow, 0f, 1f));
        fx.Parameters["NightTintMax"]?.SetValue(_nightTintMax);
        fx.Parameters["FallKind"].SetValue((float)Presentation.Hd.SkyFx.Fall);
        fx.Parameters["FallAmount"].SetValue(Presentation.Hd.SkyFx.Amount);
        fx.Parameters["WindScale"].SetValue(Presentation.Hd.SkyFx.Wind);
        fx.Parameters["FlashLevel"].SetValue(_flash);
        var sky = Presentation.Hd.SkyFx.RainbowStrength;
        var (left, top) = Corner;
        fx.Parameters["Rainbow"].SetValue(sky > 0f ? new Vector4(Presentation.Hd.SkyFx.RainbowX - left, Presentation.Hd.SkyFx.RainbowY - top,
            Presentation.Hd.SkyFx.RainbowRadius, sky) : Vector4.Zero);
    }

    private const int FewLights = 5;   // (Screen.fx, FEW_LIGHTS)
    private readonly Vector4[] _fewLights = new Vector4[FewLights], _fewLightTints = new Vector4[FewLights];
    private readonly Vector4[] _otherLamps = new Vector4[3];
    private float _nightTintMax = 1.1f;   // the strongest of the night's lights' colors (their picture holds 0 .. 1)

    // How far Link is out of the doorway he comes out of, down (1: out, or in none): his lamp's light comes out with him. Till then
    // he is inside, behind the wall over the door: the circle opens on him, a big door opens before him, he takes his 16 last steps.
    private static float OutOfDoor() => (Ram.main_module_index, Ram.submodule_index) switch
    {
        (16, _) => Ram.link_direction_facing != 0 && GameHost.World.ModWorld?.PeekArrivalFacing() == null ? 0f : 1f,   // (a mod's warp: no door)
        (9, 9) => 0f,
        (9, 10) => 1f - Math.Min(Ram.ow_countdown_transition, (byte)16) / 16f,
        _ => 1f,
    };

    // The night's lights (Screen.fx, NightLights): Link's lamp and the mods', flickering a little.
    private void SetNightLights(Effect fx, uint frame, int snesWidth, int snesHeight)
    {
        double t = frame / 60.0 % 3600.0;
        var (left, top) = Corner;
        fx.Parameters["EnhTexture"].SetValue(_prep.LightMap);   // (what is drawn over Link)
        // Link's middle on the picture (the light he carries); outdoors in the story's stormy night (HdScene.StormOutside), his
        // lamp lights his way if he has it
        var link = HdScene.LinkShown;
        fx.Parameters["GradeLightPos"].SetValue(new Vector2(link.X - left + 8, link.Y - top + 12 - link.Z));
        int face = link.Face;   // 0 up, 1 down, 2 left, 3 right: the lamp's cone
        fx.Parameters["GradeLightFace"].SetValue(new Vector2(face == 2 ? -1 : face == 3 ? 1 : 0, face == 0 ? -1 : face == 1 ? 1 : 0));
        for (int i = 0, n = 0; i < _otherLamps.Length; i++)   // (several players in the picture: each one's)
        {
            _otherLamps[i] = new Vector4(-9999, -9999, 0, 0);
            for (; n < Partners.Count && Partners.LampsOfAll; n++)
            {
                if (n == Partners.Here || Partners.IsDown(n))
                    continue;
                int way = Partners.Of(n, 0x2F) >> 1 & 3;
                _otherLamps[i] = new Vector4(Partners.X(n) - left + 8, Partners.Y(n) - top + 12 - (sbyte)Partners.Of(n, 0x24), way == 2 ? -1 : way == 3 ? 1 : 0, way == 0 ? -1 : way == 1 ? 1 : 0);
                n++;
                break;
            }
        }
        fx.Parameters["GradeOthers"].SetValue(_otherLamps);
        float lamp = Math.Max(0f, Presentation.Hd.GradeFx.LightRadius);
        if (HdScene.StormOutside() && Ram.link_item_torch != 0)
            lamp = Math.Max(lamp, 44f);
        // in that storm, a mod's sky or not, the player may do without this light, and a mod (the same answer as for the dark rooms)
        if (HdScene.GameRainHidden() && (!Engine.Settings.SettingsStore.General.Effects.StormLamp || Ram.link_item_torch != 0 && !GameHost.World.LampLights(true)))
            lamp = 0f;
        lamp *= OutOfDoor() * HdScene.LampReach;
        fx.Parameters["GradeLightRadius"].SetValue(lamp * 1.6f * (float)(1 + 0.03 * Math.Sin(t * 13) + 0.02 * Math.Sin(t * 7.3)));
        fx.Parameters["GradeLightWarmth"].SetValue(Math.Clamp(Presentation.Hd.GradeFx.LightWarmth, 0f, 1f));
        // the mods' lights in the world (Api.WorldLights) that reach the view, on the picture
        var lights = Api.LightRegistry.Instance.InView(left, top, snesWidth, snesHeight);
        _nightTintMax = 1.1f;
        for (int i = 0; i < _gradeLights.Length; i++)
        {
            var l = i < lights.Count ? lights[i] : null;
            _gradeLights[i] = l == null ? Vector4.Zero : new Vector4(l.X - left, l.Y - top, l.Radius, Math.Clamp(l.Strength, 0f, 1f));
            _gradeLightTints[i] = l == null ? Vector4.One : new Vector4(l.Color.Red, l.Color.Green, l.Color.Blue,
                (float)(1 + Math.Clamp(l.Flicker, 0f, 1f) * (0.06 * Math.Sin(t * 11 + i * 1.7) + 0.04 * Math.Sin(t * 6.1 + i * 2.9))));
            if (l != null)
                _nightTintMax = Math.Max(_nightTintMax, Math.Max(l.Color.Red, Math.Max(l.Color.Green, l.Color.Blue)));
        }
        fx.Parameters["NightTintMax"].SetValue(_nightTintMax);
        if (lights.Count > FewLights)
        {
            fx.Parameters["GradeLights"].SetValue(_gradeLights);
            fx.Parameters["GradeLightTints"].SetValue(_gradeLightTints);
            return;
        }
        Array.Copy(_gradeLights, _fewLights, FewLights);
        Array.Copy(_gradeLightTints, _fewLightTints, FewLights);
        fx.Parameters["FewLights"].SetValue(_fewLights);
        fx.Parameters["FewLightTints"].SetValue(_fewLightTints);
        fx.CurrentTechnique = fx.Techniques["NightFewLights"];
    }
}
