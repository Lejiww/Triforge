using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Diagnostics;
using Triforge.Presentation.Hd;
using Triforge.Snes;
using Triforge.ZeldaGame;

namespace Triforge.Host.Rendering;

/// <summary>
/// The HD passes' data, made on the GPU (Content/Shaders/HdPrep.fx, its passes in the order it gives) from the picture
/// the PPU drew, what the PPU captured while drawing it (Ppu.enhInfo, Ppu.enhObj) and the scene
/// (<see cref="HdScene"/>): the light map, and the water's info, tint and reflections. Owns its input textures and
/// render targets, made again when the picture's size changes. Draws only into its own targets.
/// </summary>
public sealed class HdPrep
{
    private readonly GraphicsDevice _gd;
    private readonly ContentManager _content;
    private Effect _fx;
    private bool _failed;

    // inputs
    private Texture2D _capture, _obj, _tiles, _rows, _shores;   // (this picture's, of the rings below)
    private readonly TextureRing _captures = new(), _objs = new(), _tileMaps = new(), _rowMaps = new(), _shoreMaps = new(), _fireMaps = new();
    // lights
    private RenderTarget2D _cellsA, _cellsB, _poolA, _poolB;
    // the flames' cells smoothed over the frames (one kept from the frame before, one made now)
    private RenderTarget2D _smoothA, _smoothB;
    private int _smoothFrame = int.MinValue, _smoothPlace = -1;
    private Vector2 _smoothWorld;
    // water
    private RenderTarget2D _maskA, _maskB, _edgeRows, _distColumns, _tintRows;

    private readonly VertexPositionColorTexture[] _quad = new VertexPositionColorTexture[4];
    private static readonly short[] kQuadIndices = { 0, 1, 2, 2, 1, 3 };
    private readonly Vector4[] _shadows = new Vector4[HdScene.kMaxShadows];
    private readonly Vector4[] _windows = new Vector4[HdScene.kMaxWindows], _glass = new Vector4[HdScene.kMaxWindows];
    private readonly Vector4[] _roomLights = new Vector4[8];   // (HdPrep.fx MAX_ROOM_LIGHTS)
    private readonly Vector4[] _waterColors = new Vector4[HdScene.kMaxWaterColors];
    private readonly Vector4[] _mirrors = new Vector4[HdScene.kMaxMirrors];
    private readonly float[] _mirrorGaps = new float[HdScene.kMaxMirrors];

    public HdPrep(GraphicsDevice gd, ContentManager content)
    {
        _gd = gd;
        _content = content;
    }

    /// <summary>The light map (R glow, G light level in dark rooms, B contact shadows, A HUD / sprite layer).</summary>
    public RenderTarget2D LightMap;
    /// <summary>The water: R mask (1 deep, 0.6 shallow), G shore fade, B distance from the shore.</summary>
    public RenderTarget2D WaterInfo;
    /// <summary>The water's own color around each pixel (alpha: how deep it is around, 0 no water near).</summary>
    public RenderTarget2D WaterTint;
    public RenderTarget2D WaterDeep, WaterShallow;   // the Realistic water: the deep's colors around, the shallows'
    private RenderTarget2D _depthRows;
    /// <summary>The characters mirrored under their feet over the water (alpha = strength).</summary>
    public RenderTarget2D WaterReflection;

    public bool HasLightMap { get; private set; }
    public bool HasWater { get; private set; }

    /// <summary>
    /// The maps of the picture just drawn (<paramref name="picture"/>, <paramref name="scale"/> times its size), for
    /// the scene <see cref="HdScene.Update"/> made of it.
    /// </summary>
    public void Run(Texture2D picture, int scale, bool lights, bool water)
    {
        HasLightMap = false;
        HasWater = false;
        if (!lights && !water || !Load())
            return;
        int w = HdScene.Width, h = HdScene.Height;
        UploadInputs(h);
        SetCommon(picture, scale, w, h);
        if (lights)
        {
            RunLights(w, h);
            HasLightMap = true;
        }
        if (water && HdScene.HasWater)
        {
            RunWater(w, h);
            HasWater = true;
        }
        _gd.SetRenderTarget(null);
    }

    /// <summary>While the game loads: the effect read and each of its passes drawn once (<see cref="EffectWarmup"/>).</summary>
    public void Warm()
    {
        if (Load())
            EffectWarmup.Draw(_gd, _fx);
    }

    private bool Load()
    {
        if (_failed)
            return false;
        if (_fx != null)
            return true;
        try { _fx = _content.Load<Effect>("Shaders/HdPrep"); }
        catch (Exception ex)
        {
            _failed = true;
            GameLog.LogOnce("hdprep_err", $"HD passes' shader load failed: {ex.Message}");
            return false;
        }
        return true;
    }

    // ---- inputs

    private void UploadInputs(int h)
    {
        var ppu = ZeldaRtl.Env.ppu;
        _capture = _captures.Next(_gd, Ppu.kPpuXPixels, 240);
        _obj = _objs.Next(_gd, Ppu.kPpuXPixels, 240);
        var rows = new Rectangle(0, 0, Ppu.kPpuXPixels, h);
        _capture.SetData(0, rows, ppu.enhInfo, 0, Ppu.kPpuXPixels * h);
        _obj.SetData(0, rows, ppu.enhObj, 0, Ppu.kPpuXPixels * h);
        int tw = Math.Max(HdScene.TileColumns, 1), th = Math.Max(HdScene.TileRows, 1);
        _tiles = _tileMaps.Next(_gd, tw, th);
        if (HdScene.TileColumns > 0)
            _tiles.SetData(HdScene.Tiles, 0, tw * th);
        _rows = _rowMaps.Next(_gd, h, 1, SurfaceFormat.Vector2);
        _rows.SetData(HdScene.Rows, 0, h * 2);
        if (HdScene.HasWater)
        {
            _shores = _shoreMaps.Next(_gd, HdScene.ShoreBeyond.Length / 8, 2, SurfaceFormat.Vector4);
            _shores.SetData(HdScene.ShoreBeyond, 0, HdScene.ShoreBeyond.Length);
        }
    }

    private RenderTarget2D Target(ref RenderTarget2D rt, int w, int h, SurfaceFormat format)
    {
        if (rt == null || rt.Width != w || rt.Height != h)
        {
            rt?.Dispose();
            rt = new RenderTarget2D(_gd, w, h, false, format, DepthFormat.None);
        }
        return rt;
    }

    private void SetCommon(Texture2D picture, int scale, int w, int h)
    {
        var p = _fx.Parameters;
        p["PictureTexture"]?.SetValue(picture);
        p["PictureTexSize"]?.SetValue(new Vector2(picture.Width, picture.Height));
        p["PictureScale"]?.SetValue((float)scale);
        p["CaptureTexture"]?.SetValue(_capture);
        p["ObjTexture"]?.SetValue(_obj);
        p["CaptureTexSize"]?.SetValue(new Vector2(_capture.Width, _capture.Height));
        p["CaptureColumn"]?.SetValue((float)(Ppu.kPpuExtraLeftRight - ZeldaRtl.Env.ppu.extraLeftRight));
        p["TileTexture"]?.SetValue(_tiles);
        p["TileOrigin"]?.SetValue(new Vector2(HdScene.TileLeft, HdScene.TileTop));
        p["TileTexSize"]?.SetValue(new Vector2(HdScene.TileColumns, HdScene.TileRows));
        p["RowTexture"]?.SetValue(_rows);
        p["RowCount"]?.SetValue((float)h);
        p["PictureSize"]?.SetValue(new Vector2(w, h));
        p["WorldLeftTop"]?.SetValue(new Vector2((int)HdScene.WorldLeft, (int)HdScene.WorldTop));
        p["Indoors"]?.SetValue(HdScene.Indoors ? 1f : 0f);
        p["WaterOnBg1"]?.SetValue(HdScene.WaterOnBg1 ? 1f : 0f);
        p["Chests"]?.SetValue(HdScene.Chests ? 1f : 0f);
        p["InWorld"]?.SetValue(HdScene.Indoors || HdScene.Outdoors ? 1f : 0f);   // (the file select's Links are no flames)
        p["DrawnColumns"]?.SetValue(new Vector2(HdScene.DrawnFrom, HdScene.DrawnTo));
    }

    // ---- lights

    /// <summary>How much a flame's cells, blurred wide, light around it (the pool of a wall torch).</summary>
    public const float TorchGain = 60f;

    /// <summary>How fast the flames' light follows them, each game frame (a flame that grows and shrinks, a lamp whose
    /// fire comes and goes: their light stays steady, a torch lit comes up in some half a second).</summary>
    public const float FlameSmoothing = 0.06f;

    // The flames' cells of this frame, smoothed with those of the frames before (moved as the view moved, in whole
    // cells); started afresh in another place, after a jump of the view or a pause in the frames.
    private RenderTarget2D SmoothCells(RenderTarget2D now, int cw, int ch)
    {
        var world = new Vector2((int)HdScene.WorldLeft, (int)HdScene.WorldTop);
        int frames = HdScene.Frame - _smoothFrame;
        var moved = world - _smoothWorld;
        bool fresh = _smoothA == null || _smoothA.Width != cw || _smoothA.Height != ch || HdScene.Place != _smoothPlace
                     || frames < 0 || frames > 8 || Math.Abs(moved.X) > 64 || Math.Abs(moved.Y) > 64;
        var before = Target(ref _smoothA, cw, ch, SurfaceFormat.Single);
        var made = Target(ref _smoothB, cw, ch, SurfaceFormat.Single);
        var shift = new Vector2(MathF.Round(moved.X / 4f), MathF.Round(moved.Y / 4f));
        float rate = fresh ? 1f : 1f - MathF.Pow(1f - FlameSmoothing, frames);
        _fx.Parameters["CellShift"]?.SetValue(shift);
        _fx.Parameters["SmoothRate"]?.SetValue(rate);
        Pass("CellSmooth", made, now, before);
        (_smoothA, _smoothB) = (made, before);   // kept for the next frame
        _smoothFrame = HdScene.Frame;
        _smoothPlace = HdScene.Place;
        // (the view moved by whole cells only: what is left of it counts at the next frame)
        _smoothWorld = fresh ? world : _smoothWorld + shift * 4f;
        return made;
    }

    private void RunLights(int w, int h)
    {
        // (the picture's cells and those around it, where the flames just off the picture are: FiresBeyond)
        int cw = FiresBeyond.Columns, ch = FiresBeyond.Rows;
        var beyond = _fireMaps.Next(_gd, cw, ch, SurfaceFormat.Single);
        beyond.SetData(FiresBeyond.Cells, 0, cw * ch);
        var a = Target(ref _cellsA, cw, ch, SurfaceFormat.Single);
        var b = Target(ref _cellsB, cw, ch, SurfaceFormat.Single);
        Pass("FireCells", a, beyond);
        var cells = SmoothCells(a, cw, ch);
        for (int i = 0; i < 2; i++)
        {
            _fx.Parameters["BlurDir"]?.SetValue(new Vector2(1, 0));
            Pass("CellBlur", b, i == 0 ? cells : a);
            _fx.Parameters["BlurDir"]?.SetValue(new Vector2(0, 1));
            Pass("CellBlur", a, b);
        }
        // the flames' light on what is around them: the glow blurred far wider (every 2nd, then every 3rd cell: some 60
        // pixels around a flame), a pool of light rather than a halo
        var pa = Target(ref _poolA, cw, ch, SurfaceFormat.Single);
        var pb = Target(ref _poolB, cw, ch, SurfaceFormat.Single);
        _fx.Parameters["BlurDir"]?.SetValue(new Vector2(2, 0));
        Pass("CellBlur", pa, a);
        _fx.Parameters["BlurDir"]?.SetValue(new Vector2(0, 2));
        Pass("CellBlur", pb, pa);
        _fx.Parameters["BlurDir"]?.SetValue(new Vector2(3, 0));
        Pass("CellBlur", pa, pb);
        _fx.Parameters["BlurDir"]?.SetValue(new Vector2(0, 3));
        Pass("CellBlur", pb, pa);
        var p = _fx.Parameters;
        p["DarkRoom"]?.SetValue(HdScene.Lit ? 1f : 0f);   // (a lit room under the ambience: lit the same way, softer)
        p["LightPos"]?.SetValue(new Vector2(HdScene.LightX, HdScene.LightY));
        p["LightFace"]?.SetValue(new Vector2(HdScene.FaceX, HdScene.FaceY));
        p["LightParams"]?.SetValue(new Vector4(HdScene.LightR1, HdScene.LightR2, HdScene.LightStrength, HdScene.Ambient));
        // the mods' lights, where it is really dark
        Array.Clear(_roomLights);
        if (HdScene.DarkRoom)
        {
            var lights = Api.LightRegistry.Instance.InView((int)HdScene.WorldLeft, (int)HdScene.WorldTop, w, h, fires: false);
            for (int i = 0; i < lights.Count && i < _roomLights.Length; i++)
            {
                var l = lights[i];
                float wave = 1f + Math.Clamp(l.Flicker, 0f, 1f) * 0.1f * (float)Math.Sin(HdScene.Frame * 0.18 + i * 1.7);
                _roomLights[i] = new Vector4(l.X - HdScene.WorldLeft, l.Y - HdScene.WorldTop, l.Radius * wave, Math.Clamp(l.Strength, 0f, 1f));
            }
        }
        p["RoomLights"]?.SetValue(_roomLights);
        Array.Clear(_windows);
        for (int i = 0; i < HdScene.Windows.Count && i < _windows.Length; i++)
            _windows[i] = new Vector4(HdScene.Windows[i].X, HdScene.Windows[i].Y, HdScene.Windows[i].Dx, HdScene.Windows[i].Dy);
        p["Windows"]?.SetValue(_windows);
        for (int i = 0; i < _glass.Length; i++)
            _glass[i] = new Vector4(i < HdScene.Glass.Count ? HdScene.Glass[i] : -1, 0, 0, 0);
        p["Glass"]?.SetValue(_glass);
        p["WindowCount"]?.SetValue((float)HdScene.Windows.Count);
        p["SunLight"]?.SetValue(HdScene.WindowLight);
        p["Storm"]?.SetValue(HdScene.StormNight ? 1f : 0f);
        p["StormTime"]?.SetValue((float)(HdScene.Frame % 216_000 / 60.0));   // (the game's: the rain stops with it)
        p["StormFlash"]?.SetValue(Math.Clamp(HdScene.Lightning, 0f, 1f));
        p["Flicker"]?.SetValue(HdScene.Flicker);
        p["TorchGain"]?.SetValue(TorchGain);
        Array.Clear(_shadows);
        for (int i = 0; i < HdScene.Shadows.Count; i++)
            _shadows[i] = new Vector4(HdScene.Shadows[i].X, HdScene.Shadows[i].Y, HdScene.Shadows[i].Level, 1);
        p["Shadows"]?.SetValue(_shadows);
        p["ShadowCount"]?.SetValue((float)HdScene.Shadows.Count);
        Pass("LightMap", Target(ref LightMap, w, h, SurfaceFormat.Color), a, pb);
    }

    // ---- water

    private void RunWater(int w, int h)
    {
        var a = Target(ref _maskA, w, h, SurfaceFormat.Color);
        var b = Target(ref _maskB, w, h, SurfaceFormat.Color);
        Pass("WaterMask", a);
        var p = _fx.Parameters;
        p["ShoreTexture"]?.SetValue(_shores);
        p["ShorePlaces"]?.SetValue((float)_shores.Width);
        if (HdScene.WaterColors.Count > 0)
        {
            Array.Clear(_waterColors);
            for (int i = 0; i < HdScene.WaterColors.Count; i++)
                _waterColors[i] = new Vector4(HdScene.WaterColors[i].R, HdScene.WaterColors[i].G, HdScene.WaterColors[i].B, 1);
            p["WaterColors"]?.SetValue(_waterColors);
            p["WaterColorCount"]?.SetValue((float)HdScene.WaterColors.Count);
            for (int step = 1; step <= HdScene.kShoreSteps; step++)
            {
                p["Step"]?.SetValue((float)step);
                Pass("ShoreStep", b, a);
                (a, b) = (b, a);
            }
        }
        Pass("WaterBehind", b, a);
        var mask = b;
        Pass("EdgeRows", Target(ref _edgeRows, w, h, SurfaceFormat.Single), mask);
        Pass("DistColumns", Target(ref _distColumns, w, h, SurfaceFormat.Single), mask);
        Pass("WaterInfo", Target(ref WaterInfo, w, h, SurfaceFormat.Color), mask, _edgeRows, _distColumns);
        Pass("TintRows", Target(ref _tintRows, w, h, SurfaceFormat.Vector4), mask);
        Pass("WaterTint", Target(ref WaterTint, w, h, SurfaceFormat.Color), _tintRows);
        if (Triforge.ZeldaGame.Config.Instance.EnhWaterStyle == 1)
        {
            p["TintDeep"]?.SetValue(1f);
            Pass("DepthRows", Target(ref _depthRows, w, h, SurfaceFormat.Vector4), mask);
            Pass("DepthTint", Target(ref WaterDeep, w, h, SurfaceFormat.HalfVector4), _depthRows);
            p["TintDeep"]?.SetValue(0f);
            Pass("DepthRows", _depthRows, mask);
            Pass("DepthTint", Target(ref WaterShallow, w, h, SurfaceFormat.HalfVector4), _depthRows);
        }
        Array.Clear(_mirrors);
        Array.Clear(_mirrorGaps);
        for (int i = 0; i < HdScene.Mirrors.Count; i++)
        {
            var m = HdScene.Mirrors[i];
            _mirrors[i] = new Vector4(m.Left, m.Right, m.Feet, m.Height);
            _mirrorGaps[i] = m.Gap;
        }
        p["Mirrors"]?.SetValue(_mirrors);
        p["MirrorGaps"]?.SetValue(_mirrorGaps);
        p["MirrorCount"]?.SetValue((float)HdScene.Mirrors.Count);
        Pass("WaterReflection", Target(ref WaterReflection, w, h, SurfaceFormat.Color), WaterInfo);
    }

    // ---- drawing

    // One pass into `target`, reading the work textures given (point sampled, as every input).
    private void Pass(string technique, RenderTarget2D target, Texture2D work0 = null, Texture2D work1 = null, Texture2D work2 = null)
    {
        var p = _fx.Parameters;
        _fx.CurrentTechnique = _fx.Techniques[technique];
        p["OutSize"]?.SetValue(new Vector2(target.Width, target.Height));
        if (work0 != null) { p["Work0"]?.SetValue(work0); p["Work0Size"]?.SetValue(new Vector2(work0.Width, work0.Height)); }
        if (work1 != null) { p["Work1"]?.SetValue(work1); p["Work1Size"]?.SetValue(new Vector2(work1.Width, work1.Height)); }
        if (work2 != null) { p["Work2"]?.SetValue(work2); p["Work2Size"]?.SetValue(new Vector2(work2.Width, work2.Height)); }
        _gd.SetRenderTarget(target);
        p["MatrixTransform"].SetValue(Matrix.CreateOrthographicOffCenter(0, target.Width, target.Height, 0, 0, 1));
        _quad[0] = new VertexPositionColorTexture(new Vector3(0, 0, 0), Color.White, new Vector2(0, 0));
        _quad[1] = new VertexPositionColorTexture(new Vector3(target.Width, 0, 0), Color.White, new Vector2(1, 0));
        _quad[2] = new VertexPositionColorTexture(new Vector3(0, target.Height, 0), Color.White, new Vector2(0, 1));
        _quad[3] = new VertexPositionColorTexture(new Vector3(target.Width, target.Height, 0), Color.White, new Vector2(1, 1));
        _gd.BlendState = BlendState.Opaque;
        _gd.DepthStencilState = DepthStencilState.None;
        _gd.RasterizerState = RasterizerState.CullNone;
        foreach (var pass in _fx.CurrentTechnique.Passes)
        {
            pass.Apply();
            for (int s = 0; s < 8; s++)
                _gd.SamplerStates[s] = SamplerState.PointClamp;
            _gd.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, _quad, 0, 4, kQuadIndices, 0, 2);
        }
    }
}
