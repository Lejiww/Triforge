using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Triforge.ZeldaGame;
using Triforge.Presentation;
using Triforge.Presentation.Hd;
using Triforge.Diagnostics;

namespace Triforge.Host.Rendering;

/// <summary>
/// The game's picture to the screen through the chosen filter, the HD passes and the screen effect (Shaders,
/// Content/Shaders/Screen.fx; the HQx filters in their own Shaders/Hqx.fx). Every pass but the last draws into a
/// picture-sized render target; the last one draws on the screen. Without any pass the pixels are drawn as they are.
/// </summary>
public sealed class ShaderPipeline
{
    private readonly GraphicsDevice _gd;
    private readonly ContentManager _content;
    private readonly SpriteBatch _spriteBatch;
    private readonly HdLayers _hd;

    private Effect _screenEffect;
    private bool _screenEffectFailed;

    /// <summary>Where the last pass draws: the window (null), or a picture of its own (TitleClip's).</summary>
    public RenderTarget2D Output { get; set; }
    private RenderTarget2D _passTarget0, _passTarget1;
    private readonly RenderTarget2D[] _chainTargets = new RenderTarget2D[8];
    private bool _noHighPrecision;   // the graphics card or its driver has no such targets: the picture without those filters
    private RenderTarget2D _stillTarget;   // the world's last picture before the X map (WorldMapZoom)
    private RenderTarget2D _worldMapTarget, _spritesSnes, _spritesMaskSnes, _spritesShown, _spritesMaskShown;
    private Effect _worldMapEffect;
    private bool _worldMapFailed;
    private Effect _hqxEffect;
    private readonly Texture2D[] _hqxTables = new Texture2D[5];
    private Texture2D _mapProps;
    private bool _mapPropsFailed;
    private bool _hqxFailed;

    // A pass drawn without SpriteBatch (the HD passes: several textures, bound only through the effect).
    private readonly VertexPositionColorTexture[] _quad = new VertexPositionColorTexture[4];
    private static readonly short[] kQuadIndices = { 0, 1, 2, 2, 1, 3 };

    // The picture being drawn: its frame and the game's picture size.
    private uint _frame;
    private int _snesWidth, _snesHeight;

    public ShaderPipeline(GraphicsDevice gd, ContentManager content, SpriteBatch spriteBatch, HdLayers hd)
    {
        _gd = gd;
        _content = content;
        _spriteBatch = spriteBatch;
        _hd = hd;
    }

    /// <summary>While the game loads: the effects this player's settings use read and drawn once, else the first picture
    /// with each of them (coming out of a house, opening the map) waited for the driver to make it.</summary>
    public void Warm()
    {
        if (!GameHost.PortAdditions)
            return;
        try
        {
            _hd.Warm();
            _screenEffect ??= _content.Load<Effect>("Shaders/Screen");
            var cfg = Config.Instance;
            var used = Shaders.Passes(cfg.Filter, cfg.ScreenEffect);
            used.AddRange(new[] { "Water", "Lights", "Atmosphere", "Grade" });
            EffectWarmup.Draw(_gd, _screenEffect, used);
            if (cfg.WorldMap >= 2)
            {
                _worldMapEffect ??= _content.Load<Effect>("Shaders/WorldMap");
                EffectWarmup.Draw(_gd, _worldMapEffect);
                WorldMapArt.Reserve(_gd);
            }
        }
        catch (Exception ex) { GameLog.LogOnce("warm_err", $"the effects' warm-up stopped: {ex.Message}"); }   // (each is read at its first use then)
    }

    /// <summary>Draws <paramref name="picture"/> (the game's, at the PPU's scale) at <paramref name="dest"/> on the screen.</summary>
    public void Draw(Texture2D picture, Rectangle dest, uint frame, int snesWidth, int snesHeight)
    {
        (_frame, _snesWidth, _snesHeight) = (frame, snesWidth, snesHeight);
        var cfg = Config.Instance;
        var passes = Shaders.Passes(cfg.Filter, cfg.ScreenEffect);
        int at = Shaders.FilterIndex(cfg.Filter) > 0 ? 1 : 0;   // enhancements go after the filter
        if (_hd.WaterOn && _hd.HasWater)
            passes.Insert(at++, "Water");
        if (_hd.LightsOn && _hd.HasLightMap)
            passes.Insert(at++, "Lights");
        if (_hd.AtmosphereOn && _hd.HasLightMap)
            passes.Insert(at++, "Atmosphere");
        if (_hd.GradeOn && _hd.HasLightMap)
            passes.Insert(at, "Grade");
        if (_screenEffectFailed)
            passes.Clear();
        Texture2D src = picture;
        bool filtered = false;
        if (WorldMapArt.Texture != null && WorldMap(picture, dest.Width, dest.Height) is { } map)
        {
            // the real world map, drawn at the screen's size: no filter over it (it has no pixels to smooth), only the
            // screen effect
            src = map;
            filtered = true;
            if (Shaders.FilterIndex(cfg.Filter) > 0 && passes.Count != 0)
                passes.RemoveAt(0);
        }
        else if (!_screenEffectFailed && Shaders.Chain(cfg.Filter) is { } chain)
            src = RunChain(chain, src);
        for (int i = 0; i < passes.Count - 1; i++)
        {
            var rt = PassTarget(ref (i % 2 == 0 ? ref _passTarget0 : ref _passTarget1), dest.Width, dest.Height);
            _gd.SetRenderTarget(rt);
            var fx = Pass(passes[i], src, dest.Width, dest.Height, filtered);
            if (IsHdPass(passes[i]))
                DrawQuad(fx, new Rectangle(0, 0, dest.Width, dest.Height), dest.Width, dest.Height);
            else
            {
                _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp, null, null, fx, null);
                _spriteBatch.Draw(src, new Rectangle(0, 0, dest.Width, dest.Height), Color.White);
                _spriteBatch.End();
            }
            src = rt;
            filtered = true;
        }
        // the last pass: on the screen, or first into the kept picture of the world (the X map pulls back from it)
        bool keep = WorldMapZoom.KeepsStill;
        var target = keep ? PassTarget(ref _stillTarget, dest.Width, dest.Height) : Output;
        var into = keep ? new Rectangle(0, 0, dest.Width, dest.Height) : dest;
        _gd.SetRenderTarget(target);
        _gd.Clear(Color.Black);
        Effect last = passes.Count != 0 ? Pass(passes[^1], src, dest.Width, dest.Height, filtered) : null;
        if (passes.Count != 0 && IsHdPass(passes[^1]))
            DrawQuad(last, into, keep ? dest.Width : _gd.Viewport.Width, keep ? dest.Height : _gd.Viewport.Height);
        else
        {
            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque,
                last != null ? SamplerState.LinearClamp : SamplerState.PointClamp, null, null, last, null);
            _spriteBatch.Draw(src, into, Color.White);
            _spriteBatch.End();
        }
        if (keep)
        {
            _gd.SetRenderTarget(Output);
            _gd.Clear(Color.Black);
            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp);
            _spriteBatch.Draw(_stillTarget, dest, Color.White);
            _spriteBatch.End();
            WorldMapZoom.StillKept(_snesWidth, _snesHeight);
        }
        else if (WorldMapZoom.StillAlpha > 0f && _stillTarget != null)
        {
            // the kept picture over the map (the start of the pull back, the end of the way down) or over the dark game
            _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.PointClamp);
            _spriteBatch.Draw(_stillTarget, dest, new Color(1f, 1f, 1f, WorldMapZoom.StillAlpha));
            _spriteBatch.End();
        }
    }

    private static bool IsHdPass(string technique) => technique is "Water" or "Lights" or "Atmosphere" or "Grade";

    // Sets the screen effect's technique and sizes for one pass, reading `input`.
    private Effect Pass(string technique, Texture2D input, int outW, int outH, bool filtered)
    {
        if (_screenEffectFailed)
            return null;
        if (_screenEffect == null)
        {
            try { _screenEffect = _content.Load<Effect>("Shaders/Screen"); }
            catch (Exception ex)
            {
                _screenEffectFailed = true;
                GameLog.LogOnce("shader_err", $"Shader load failed: {ex.Message}");
                return null;
            }
        }
        if (technique.StartsWith("Hqx"))
            return HqxPass(technique, input);
        var fx = _screenEffect;
        fx.CurrentTechnique = fx.Techniques[technique == "Water" && _hd.RealWater ? "WaterReal" : technique];
        fx.Parameters["SourceSize"]?.SetValue(new Vector2(_snesWidth, _snesHeight));
        fx.Parameters["TextureSize"]?.SetValue(new Vector2(input.Width, input.Height));
        // Bound by name: with several textures the shader compiler picks the sampler slots, not SpriteBatch.
        fx.Parameters["SpriteTexture"]?.SetValue(input);
        fx.Parameters["OutputSize"]?.SetValue(new Vector2(outW, outH));
        fx.Parameters["Filtered"]?.SetValue(filtered ? 1f : 0f);
        fx.Parameters["Time"]?.SetValue((float)(_frame / 60.0 % 3600.0));   // (the VHS effect's noise)
        fx.Parameters["Fade"]?.SetValue(ZeldaRtl.Env.ppu.enhFade);   // the HD passes fade to black with the game
        _hd.SetParameters(fx, technique, _frame, _snesWidth, _snesHeight);
        return fx;
    }

    // The real world map (Content/Shaders/WorldMap.fx, Host/Rendering/WorldMapArt) at the picture's size on the screen,
    // the game's picture giving only its sprites. Null if its effect cannot load.
    private Texture2D _linkTexture;
    private int _linkVersion = -1;

    private Texture2D WorldMap(Texture2D picture, int w, int h)
    {
        if (_worldMapFailed)
            return null;
        try { _worldMapEffect ??= _content.Load<Effect>("Shaders/WorldMap"); }
        catch (Exception ex)
        {
            _worldMapFailed = true;
            GameLog.LogOnce("worldmap_err", $"World map shader load failed: {ex.Message}");
            return null;
        }
        var ppu = ZeldaRtl.Env.ppu;
        var m = WorldMapZoom.KeepMap ? WorldMapZoom.Mode7 : ppu.m7Frame;   // (the map closing: its plane as it was)
        var fx = _worldMapEffect;
        // the sprites alone, at the SNES's size (one texel each of the PPU's 4 x 4 squares), their colors and their
        // mask, each through the chosen filter to the screen's size, as the game's picture is anywhere else
        fx.Parameters["SpriteTexture"]?.SetValue(picture);
        fx.Parameters["PictureSize"]?.SetValue(new Vector2(_snesWidth, _snesHeight));
        SpriteLayer(fx, "SpriteColors", ref _spritesSnes, ref _spritesShown, w, h);
        SpriteLayer(fx, "SpriteMask", ref _spritesMaskSnes, ref _spritesMaskShown, w, h);
        fx.CurrentTechnique = fx.Techniques[WorldMapArt.Parchment ? "Parchment" : "WorldMap"];
        fx.Parameters["SpriteTexture"]?.SetValue(_spritesShown);
        fx.Parameters["SpriteMaskTexture"]?.SetValue(_spritesMaskShown);
        fx.Parameters["WorldTexture"]?.SetValue(WorldMapArt.Texture);
        fx.Parameters["ShoreTexture"]?.SetValue(WorldMapArt.Shore);
        fx.Parameters["FogTexture"]?.SetValue(WorldMapArt.Fog);
        fx.Parameters["MapZoom"]?.SetValue(WorldMapZoom.Amount);
        fx.Parameters["GameView"]?.SetValue(WorldMapZoom.GameView);
        float camZoom = WorldMapZoom.KeepMap ? WorldMapZoom.CameraZoom : WorldMapCamera.Zoom;
        var camPan = WorldMapZoom.KeepMap ? WorldMapZoom.CameraPan : WorldMapCamera.Pan;
        fx.Parameters["CameraZoom"]?.SetValue(camZoom);
        fx.Parameters["MarkBoxes"]?.SetValue(WorldMapArt.MarkBoxes);
        fx.Parameters["MarkShifts"]?.SetValue(WorldMapArt.MarkShifts);
        fx.Parameters["MarkCount"]?.SetValue((float)WorldMapArt.MarkCount);
        if (m[0] != 0 || m[7] != 0)   // (once the map is drawn)
        {
            // the plane's point in the middle of the view, and the plane's scale there
            var (eyeX, eyeY, a0) = Eye(m, camPan, ppu.extraLeftRight);
            // the game's whole world (its zoom out) fitted to the view: the world's 256 pixels and a band of sea as high as it
            if (!WorldMapZoom.KeepMap)
                WorldMapCamera.Fit(_snesHeight * a0 * 1.3f / (256 + 24));
            // the view kept over the world: past its shores no more than a band of the sea. Found before this picture is
            // drawn, to the very edge: what holds the view there is let go a little each picture, and drawn like that
            // the map shook, by as much as one picture takes longer than the next.
            const float over = 136, under = 376;
            if (a0 > 0 && WorldMapCamera.Follows && !WorldMapZoom.KeepMap)
            {
                var kept = camPan;
                float edge = Math.Clamp(eyeY, over, under);
                for (int i = 0; i < 10 && eyeY != edge; i++)   // (a few steps: the plane's scale changes with the line)
                {
                    kept.Y += (edge - eyeY) / (_snesHeight * a0);
                    (eyeX, eyeY, a0) = Eye(m, kept, ppu.extraLeftRight);
                }
                kept.X += (Math.Clamp(eyeX, over, under) - eyeX) / (_snesWidth * a0);
                eyeX = Math.Clamp(eyeX, over, under);
                if (kept != camPan)
                    WorldMapCamera.Nudge(kept - camPan);
                camPan = WorldMapCamera.Pan;
            }
            // the plane's pixels from the view's middle to its sides and to its top and bottom (the tilt shows more at the top)
            float halfW = _snesWidth * 0.5f * a0 / camZoom, halfH = _snesHeight * 0.5f * a0 / camZoom * 1.3f;
            // the little events (birds, a boat, a fish, a ladybug), around the middle of the view
            if (!WorldMapArt.Parchment)
                WorldMapEvents.Update(WorldMapArt.Seconds, eyeX, eyeY, halfW, halfH, WorldMapArt.DarkWorld);
        }
        fx.Parameters["CameraPan"]?.SetValue(camPan);
        bool events = !WorldMapArt.Parchment;   // (the Parchment has none: the time and the world's life are the Real world map's)
        fx.Parameters["EventNow"]?.SetValue(WorldMapEvents.Now);
        fx.Parameters["EventBirds"]?.SetValue(events ? WorldMapEvents.Birds : new Vector4(0, 0, 0, -1000));
        fx.Parameters["EventBirdsLook"]?.SetValue(WorldMapEvents.BirdsLook);
        fx.Parameters["EventBirdsMove"]?.SetValue(WorldMapEvents.BirdsMove);
        fx.Parameters["EventBoat"]?.SetValue(events ? WorldMapEvents.Boat : new Vector4(0, 0, 1, -1000));
        fx.Parameters["EventBoatLook"]?.SetValue(WorldMapEvents.BoatLook);
        fx.Parameters["EventFish"]?.SetValue(events ? WorldMapEvents.Fish : new Vector4(0, 0, 0, -1000));
        fx.Parameters["EventMonster"]?.SetValue(events ? WorldMapEvents.Monster : new Vector4(0, 0, 1, -1000));
        fx.Parameters["EventMonsterLook"]?.SetValue(WorldMapEvents.MonsterLook);
        fx.Parameters["PropsTexture"]?.SetValue(Props());
        var look = Api.Game.World.Map.Look;   // (a mod's: the hour, the season, the weather)
        fx.Parameters["MapNight"]?.SetValue(Math.Clamp(look.Night, 0f, 1f));
        fx.Parameters["MapClouds"]?.SetValue(Math.Clamp(look.Clouds, 0f, 1f));
        fx.Parameters["MapOvercast"]?.SetValue(Math.Clamp(look.Overcast, 0f, 1f));
        fx.Parameters["MapRain"]?.SetValue(Math.Clamp(look.Rain, 0f, 1f));
        fx.Parameters["MapSnow"]?.SetValue(Math.Clamp(look.Snow, 0f, 1f));
        fx.Parameters["MapAutumn"]?.SetValue(Math.Clamp(look.Autumn, 0f, 1f));
        fx.Parameters["MapTint"]?.SetValue(new Vector4(look.Red, look.Green, look.Blue, look.Saturation));
        fx.Parameters["FogOn"]?.SetValue(WorldMapArt.FogOn && WorldMapArt.Fog != null ? 1f : 0f);
        fx.Parameters["NoiseTexture"]?.SetValue(_hd.NoiseTexture());
        fx.Parameters["Mode7"]?.SetValue(new Vector3(m[0], m[1], m[2]));
        fx.Parameters["Mode7Origin"]?.SetValue(new Vector4(m[3], m[4], m[5], m[6]));
        fx.Parameters["Mode7Perspective"]?.SetValue(new Vector2(m[7], m[8]));
        fx.Parameters["SideSpace"]?.SetValue((float)ppu.extraLeftRight);
        fx.Parameters["Fade"]?.SetValue(WorldMapZoom.Running ? 1f : ppu.enhFade);   // (the camera moving: the map in full light)
        fx.Parameters["CloudTime"]?.SetValue(_hd.CloudTime);
        fx.Parameters["DarkWorld"]?.SetValue(WorldMapArt.DarkWorld ? 1f : 0f);
        fx.Parameters["WorldMargin"]?.SetValue((float)WorldMapArt.Margin / WorldMapArt.TextureSize);
        var names = Engine.Settings.SettingsStore.General.Effects.MapNames;
        bool named = names == Engine.Settings.MapNamesMode.Always || names == Engine.Settings.MapNamesMode.Parchment && WorldMapArt.Parchment;
        var labels = named ? WorldMapLabels.For(WorldMapArt.DarkWorld ? 1 : 0, _gd, _content, _spriteBatch) : null;
        // Link as the game drew him, kept on the map while the camera pulls back, goes through the names' texture (all
        // of the shader's 8 are taken; the names are not drawn until the camera is far up)
        bool still = WorldMapZoom.StillMix > 0f;
        if (still && (_linkTexture == null || _linkVersion != WorldMapZoom.LinkVersion))
        {
            _linkTexture ??= new Texture2D(_gd, WorldMapZoom.LinkSize, WorldMapZoom.LinkSize);
            _linkTexture.SetData(WorldMapZoom.LinkPixels);
            _linkVersion = WorldMapZoom.LinkVersion;
        }
        fx.Parameters["LabelTexture"]?.SetValue(still ? _linkTexture : labels);
        fx.Parameters["LabelsOn"]?.SetValue(labels != null && !still ? 1f : 0f);
        fx.Parameters["StillMix"]?.SetValue(still ? WorldMapZoom.StillMix : 0f);
        fx.Parameters["LinkAt"]?.SetValue(WorldMapZoom.LinkAt);
        var rt = PassTarget(ref _worldMapTarget, w, h);
        _gd.SetRenderTarget(rt);
        DrawQuad(fx, new Rectangle(0, 0, w, h), w, h, SamplerState.AnisotropicClamp);   // (the world's mipmaps, seen tilted)
        return rt;
    }

    // The map's plane (m: Ppu.m7Frame) under the middle of the view shifted by `pan`, and its scale there: PlaneAt of
    // WorldMap.fx.
    private (float X, float Y, float Scale) Eye(float[] m, Vector2 pan, int side)
    {
        var mid = new Vector2(0.5f) + pan;   // the view's middle on the game's picture
        float a = m[7] > 0 ? 1f / MathHelper.Lerp(m[7], m[8], (_snesHeight * mid.Y - 0.125f) / 223f) : m[0];
        float hx = _snesWidth * mid.X - 0.125f - side - 0.5f + m[3], hy = _snesHeight * mid.Y - 0.125f + 0.5f + m[4];
        return (a * hx + m[1] * hy + m[5], m[2] * hx + a * hy + m[6], a);
    }

    // The world map's own pixel art (Content/Map/props.png: the ships, the sea serpent), read the first time.
    private Texture2D Props()
    {
        if (_mapProps == null && !_mapPropsFailed)
        {
            try { _mapProps = Texture2D.FromFile(_gd, Path.Combine(AppContext.BaseDirectory, "Content", "Map", "props.png")); }
            catch (Exception ex)
            {
                _mapPropsFailed = true;
                GameLog.LogOnce("mapprops_err", $"The world map's pictures: {ex.Message}");
            }
        }
        return _mapProps;
    }

    // One layer of the world map's sprites (technique: their colors or their mask) taken to the SNES's size, then
    // through the filter's chain and technique (none: its pixels as they are) to the screen's size in `shown`.
    private void SpriteLayer(Effect fx, string technique, ref RenderTarget2D snes, ref RenderTarget2D shown, int w, int h)
    {
        var small = PassTarget(ref snes, _snesWidth, _snesHeight);
        _gd.SetRenderTarget(small);
        fx.CurrentTechnique = fx.Techniques[technique];
        DrawQuad(fx, new Rectangle(0, 0, _snesWidth, _snesHeight), _snesWidth, _snesHeight);
        var cfg = Config.Instance;
        Texture2D src = small;
        if (!_screenEffectFailed && Shaders.Chain(cfg.Filter) is { } chain)
            src = RunChain(chain, src);
        var passes = Shaders.FilterIndex(cfg.Filter) > 0 ? Shaders.Passes(cfg.Filter, "") : null;
        var target = PassTarget(ref shown, w, h);
        _gd.SetRenderTarget(target);
        Effect filter = passes is { Count: > 0 } ? Pass(passes[0], src, w, h, false) : null;
        _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque,
            filter != null ? SamplerState.LinearClamp : SamplerState.PointClamp, null, null, filter, null);
        _spriteBatch.Draw(src, new Rectangle(0, 0, w, h), Color.White);
        _spriteBatch.End();
    }

    // The HQx filters' passes: their own effect (Shaders/Hqx.fx, LGPL, apart from Screen.fx) and tables
    // (Content/Shaders/Hqx/hqNx.png, read as they are).
    private Effect HqxPass(string technique, Texture2D input)
    {
        if (_hqxFailed)
            return null;
        int scale = technique[^1] - '0';
        try
        {
            _hqxEffect ??= _content.Load<Effect>("Shaders/Hqx");
            if (scale is >= 2 and <= 4 && _hqxTables[scale] == null)
                _hqxTables[scale] = Texture2D.FromFile(_gd, Path.Combine(AppContext.BaseDirectory, "Content", "Shaders", "Hqx", $"hq{scale}x.png"), null);   // (no color processing: the 4 channels are weights)
        }
        catch (Exception ex)
        {
            _hqxFailed = true;
            GameLog.LogOnce("hqx_err", $"HQx load failed: {ex.Message}");
            return null;
        }
        _hqxEffect.CurrentTechnique = _hqxEffect.Techniques[technique];
        _hqxEffect.Parameters["TextureSize"]?.SetValue(new Vector2(input.Width, input.Height));
        _hqxEffect.Parameters["SpriteTexture"]?.SetValue(input);
        if (scale is >= 2 and <= 4)
            _hqxEffect.Parameters["LutTexture"]?.SetValue(_hqxTables[scale]);
        return _hqxEffect;
    }

    // A filter's own passes (Shaders.Chain), each in its own target: a pass may read the chain's first pass
    // (Pass0Texture) and the game's picture (OrigTexture) besides the pass before.
    private Texture2D RunChain(Shaders.ChainPass[] chain, Texture2D orig)
    {
        if (_noHighPrecision && Array.Exists(chain, c => c.Float))
            return orig;
        Texture2D src = orig, first = null;
        int w = orig.Width, h = orig.Height;
        for (int i = 0; i < chain.Length; i++)
        {
            w *= chain[i].Scale;
            h *= chain[i].Scale;
            var format = chain[i].Float ? SurfaceFormat.HalfVector4 : SurfaceFormat.Color;
            ref var rt = ref _chainTargets[i];
            if (rt == null || rt.Width != w || rt.Height != h || rt.Format != format)
            {
                rt?.Dispose();
                rt = null;
                try { rt = new RenderTarget2D(_gd, w, h, false, format, DepthFormat.None); }
                catch (NotSupportedException ex)
                {
                    _noHighPrecision = true;
                    GameLog.LogOnce("chain_format", $"The filter {Config.Instance.Filter} is not drawn: {ex.Message}");
                    return orig;
                }
            }
            _gd.SetRenderTarget(rt);
            var fx = Pass(chain[i].Technique, src, w, h, false);
            if (fx == null)
                return orig;
            if (!chain[i].Quad)
            {
                _spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp, null, null, fx, null);
                _spriteBatch.Draw(src, new Rectangle(0, 0, w, h), Color.White);
                _spriteBatch.End();
                first ??= rt;
                src = rt;
                continue;
            }
            fx.Parameters["OrigTexture"]?.SetValue(orig);
            fx.Parameters["OrigSize"]?.SetValue(new Vector2(orig.Width, orig.Height));
            if (first != null)
            {
                fx.Parameters["Pass0Texture"]?.SetValue(first);
                fx.Parameters["Pass0Size"]?.SetValue(new Vector2(first.Width, first.Height));
            }
            DrawQuad(fx, new Rectangle(0, 0, w, h), w, h);
            first ??= rt;
            src = rt;
        }
        return src;
    }

    private void DrawQuad(Effect fx, Rectangle dest, int targetW, int targetH, SamplerState sampler1 = null)
    {
        _quad[0] = new VertexPositionColorTexture(new Vector3(dest.Left, dest.Top, 0), Color.White, new Vector2(0, 0));
        _quad[1] = new VertexPositionColorTexture(new Vector3(dest.Right, dest.Top, 0), Color.White, new Vector2(1, 0));
        _quad[2] = new VertexPositionColorTexture(new Vector3(dest.Left, dest.Bottom, 0), Color.White, new Vector2(0, 1));
        _quad[3] = new VertexPositionColorTexture(new Vector3(dest.Right, dest.Bottom, 0), Color.White, new Vector2(1, 1));
        fx.Parameters["MatrixTransform"].SetValue(Matrix.CreateOrthographicOffCenter(0, targetW, targetH, 0, 0, 1));
        _gd.BlendState = BlendState.Opaque;
        _gd.DepthStencilState = DepthStencilState.None;
        _gd.RasterizerState = RasterizerState.CullNone;
        foreach (var pass in fx.CurrentTechnique.Passes)
        {
            pass.Apply();
            _gd.SamplerStates[0] = SamplerState.LinearClamp;
            _gd.SamplerStates[1] = sampler1 ?? SamplerState.LinearClamp;
            _gd.SamplerStates[2] = SamplerState.LinearClamp;
            _gd.SamplerStates[3] = SamplerState.LinearClamp;   // (the water's reflection and tint)
            _gd.SamplerStates[4] = SamplerState.LinearClamp;
            _gd.SamplerStates[5] = SamplerState.LinearClamp;   // (the world map's fog)
            _gd.SamplerStates[6] = SamplerState.LinearClamp;   // (the world map's names)
            _gd.SamplerStates[7] = fx.CurrentTechnique.Name == "WaterReal" ? SamplerState.LinearClamp : SamplerState.PointClamp;    // (the shallows' color; the world map's pixel art)
            _gd.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, _quad, 0, 4, kQuadIndices, 0, 2);
        }
    }

    private RenderTarget2D PassTarget(ref RenderTarget2D rt, int w, int h)
    {
        if (rt == null || rt.Width != w || rt.Height != h)
        {
            rt?.Dispose();
            rt = new RenderTarget2D(_gd, w, h, false, SurfaceFormat.Color, DepthFormat.None);
        }
        return rt;
    }
}
