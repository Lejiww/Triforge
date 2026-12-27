using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Diagnostics;
using Triforge.Host.Rendering;
using Triforge.Presentation.Hd;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// The scenes of the HD effects' previews (<see cref="EffectPreviews"/>): made once per profile from its own game data,
/// each by a run of the game of its own (hidden, silent, no mod, a profile of its own in saves\previews\maker: the
/// player's saves never touched) that takes Link there the way the GD Editor's Test here does (--TF_TESTHERE), lets
/// the place settle, keeps the moment (<see cref="ScenePicture"/>) in saves\previews\&lt;kind&gt;.tfscene and quits.
/// Made again for another game data or another build of the game. While the options show an effect's help, its scene
/// is drawn here before the screens, with the settings as they are (its own renderer and HD passes, the game's moment
/// put back right after): a setting changed shows at once, the water moves.
/// </summary>
internal sealed class PreviewScenes
{
    /// <summary>A scene: the place (TF_TESTHERE's way of saying it), what Link carries (TF_TESTKIT) and whether the
    /// world map is opened there.</summary>
    private sealed record Scene(EffectPreviews.Kind Kind, string Place, string Kit, bool Map);

    private static readonly Scene[] kScenes =
    {
        new(EffectPreviews.Water, "a:35:21:13:1", null, false),         // Lake Hylia, on its north shore
        new(EffectPreviews.Lights, "r:0C9:30:40:1", null, false),       // the Eastern Palace's hall, its torches
        new(EffectPreviews.Outdoors, "a:18:20:20:1", null, false),      // Kakariko Village by day, its houses and trees
        new(EffectPreviews.DarkWorld, "a:58:20:20:2", "pearl=1", false), // the Village of Outcasts, Agahnim beaten
        new(EffectPreviews.Map, "a:2C:20:20:1", null, true),            // the world map, opened outside Link's house
    };

    private const int kMakeSeconds = 90;   // a run that takes longer is stopped

    private readonly Dictionary<EffectPreviews.Kind, ScenePicture> _loaded = new();
    private readonly HashSet<EffectPreviews.Kind> _making = new();
    private readonly HashSet<EffectPreviews.Kind> _broken = new();   // could not be drawn: not tried again this session
    private Task _maker;
    private bool _tried;

    private HdLayers _hd;
    private FrameRenderer _renderer;
    private ShaderPipeline _shaders;
    private RenderTarget2D _target;
    private EffectPreviews.Kind _drawn;
    private readonly Stopwatch _clock = Stopwatch.StartNew();

    public PreviewScenes()
    {
        EffectPreviews.StateOf = StateOf;
        EffectPreviews.PictureOf = k => k == _drawn ? _target : null;
    }

    private EffectPreviews.SceneState StateOf(EffectPreviews.Kind k)
    {
        if (_broken.Contains(k)) return EffectPreviews.SceneState.None;
        if (Load(k) != null) return EffectPreviews.SceneState.Ready;
        lock (_making) return _making.Contains(k) ? EffectPreviews.SceneState.Making : EffectPreviews.SceneState.None;
    }

    // ---- the files

    // What the scenes were made from: the game data (its size and time) and the build, written before the moment.
    private static string Source()
    {
        var f = new FileInfo(GameFolders.AssetsFile);
        return $"{(f.Exists ? f.Length : 0)}:{(f.Exists ? f.LastWriteTimeUtc.Ticks : 0)}";
    }

    private ScenePicture Load(EffectPreviews.Kind k)
    {
        if (_loaded.TryGetValue(k, out var s))
            return s;
        lock (_making)
            if (_making.Contains(k))
                return null;   // (its file is being written: one of another version of the game, open here, could not be replaced)
        string file = EffectPreviews.SceneFile(k);
        if (!File.Exists(file))
            return null;
        try
        {
            using var r = new BinaryReader(File.OpenRead(file));
            if (r.ReadString() != Source())
                return null;
            s = ScenePicture.FromBytes(r.ReadBytes((int)(r.BaseStream.Length - r.BaseStream.Position)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or EndOfStreamException)
        {
            s = null;
        }
        if (s != null)
            _loaded[k] = s;
        return s;
    }

    // ---- making them

    /// <summary>Runs of the game are making scenes now (they take the processor).</summary>
    public bool Making => _maker is { IsCompleted: false };

    /// <summary>The scenes not there made in the background, one run after the other (once a session).</summary>
    public void MakeMissing()
    {
        if (_tried || SceneMaker.Active)
            return;
        _tried = true;
        var todo = new List<Scene>();
        foreach (var sc in kScenes)
            if (Load(sc.Kind) == null)
                todo.Add(sc);
        if (todo.Count == 0)
            return;
        lock (_making) foreach (var sc in todo) _making.Add(sc.Kind);
        string assets = GameFolders.AssetsFile, folder = EffectPreviews.Folder, source = Source(), settings = Engine.Settings.SettingsStore.SettingsPath;
        _maker = Task.Run(() =>
        {
            string maker = Path.Combine(folder, "maker");
            try
            {
                foreach (var sc in todo)
                {
                    try { MakeOne(sc, maker, assets, settings, source); }
                    catch (Exception ex) { GameLog.Log($"preview scene {sc.Kind.Name} not made: {ex.Message}"); }
                    lock (_making) _making.Remove(sc.Kind);
                }
            }
            finally
            {
                try { if (Directory.Exists(maker)) Directory.Delete(maker, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            }
        });
    }

    private static void MakeOne(Scene sc, string maker, string assets, string settings, string source)
    {
        // a profile of its own: a fresh game file each time, the player's settings with the picture's shape fixed
        if (Directory.Exists(maker)) Directory.Delete(maker, true);
        Directory.CreateDirectory(maker);
        JsonObject json;
        try { json = JsonNode.Parse(File.ReadAllText(settings)) as JsonObject ?? new JsonObject(); }
        catch (Exception ex) when (ex is IOException or System.Text.Json.JsonException) { json = new JsonObject(); }
        JsonObject Part(string name) => json[name] as JsonObject ?? (JsonObject)(json[name] = new JsonObject());
        var d = Part("display");
        d["resolution"] = "960x540"; d.Remove("windowScale"); d["renderLines"] = 0; d["fullscreen"] = false; d["aspectRatio"] = "16:9"; d["tallerScreen"] = false;
        d["fpsLimit"] = 60; d["vSync"] = false; d["motionSmoothing"] = false;
        Part("audio")["enabled"] = false;
        var sy = Part("system");
        sy["autosave"] = false; sy["skipIntro"] = true; sy["debugMode"] = false;
        File.WriteAllText(Path.Combine(maker, "settings.json"), json.ToJsonString());

        string file = EffectPreviews.SceneFile(sc.Kind), tmp = Path.Combine(maker, sc.Kind.Name + ".scene");
        var psi = new ProcessStartInfo(Environment.ProcessPath) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = GameFolders.Game };
        foreach (var a in new[] { "--profile", maker, "--assets", assets, "--TF_TESTHERE=" + sc.Place, "--TF_PREVIEWSCENE=" + tmp,
                                  "--TF_NOAUDIO=1", "--TF_NOTOASTS=1" })
            psi.ArgumentList.Add(a);
        if (sc.Map) psi.ArgumentList.Add("--TF_PREVIEWMAP=1");
        if (sc.Kit != null) psi.ArgumentList.Add("--TF_TESTKIT=" + sc.Kit);
        using var p = Process.Start(psi);
        try { p.PriorityClass = ProcessPriorityClass.BelowNormal; } catch (Exception) { }
        if (!p.WaitForExit(kMakeSeconds * 1000))
        {
            try { p.Kill(true); } catch (Exception) { }
            throw new TimeoutException("the run took too long");
        }
        if (!File.Exists(tmp))
            throw new IOException($"the run ended without its scene (exit {p.ExitCode})");
        using (var w = new BinaryWriter(File.Create(file + ".tmp")))
        {
            w.Write(source);
            w.Write(File.ReadAllBytes(tmp));
        }
        File.Move(file + ".tmp", file, overwrite: true);
        GameLog.Log($"preview scene made: {sc.Kind.Name}");
    }

    // ---- drawing the one asked

    /// <summary>
    /// Before the screens are drawn: the scene the options ask for, drawn into its picture with the settings as they
    /// are now. True when one was drawn (the game's own picture must be drawn again: the HD state it shares was the scene's).
    /// </summary>
    public bool Draw(GraphicsDevice gd, ContentManager content, SpriteBatch sb, int renderFlags)
    {
        var kind = EffectPreviews.Asked(out var size);
        if (kind == null)
            return false;
        MakeMissing();
        var scene = _broken.Contains(kind) ? null : Load(kind);
        if (scene == null || size.X < 16 || size.Y < 16)
            return false;
        // the picture as wide as the scene's shape asks (the box takes its middle)
        float aspect = scene.Width / (float)scene.Height * (8f / 7f);   // (the Super Nintendo's pixels a little wider than tall)
        int w = Math.Max(size.X, (int)(size.Y * aspect)), h = Math.Max(size.Y, (int)(size.X / aspect));
        if (_target == null || _target.Width != w || _target.Height != h)
        {
            _target?.Dispose();
            _target = new RenderTarget2D(gd, w, h, false, SurfaceFormat.Color, DepthFormat.None);
        }
        if (_hd == null)
        {
            _hd = new HdLayers(gd, content) { IsPreview = true };
            _renderer = new FrameRenderer(gd, _hd);
            _renderer.Create(scene.Width, scene.Height, renderFlags);
            _shaders = new ShaderPipeline(gd, content, sb, _hd);
        }
        int flags = renderFlags | Snes.Ppu.kPpuRenderFlags_NewRenderer;
        flags = scene.Height > 224 ? flags | Snes.Ppu.kPpuRenderFlags_Height240 : flags & ~Snes.Ppu.kPpuRenderFlags_Height240;
        uint frame = (uint)(_clock.ElapsedMilliseconds * 60 / 1000);   // the HD passes move with the time
        var targets = gd.GetRenderTargets();
        ulong before = ZeldaRtl.StateHash();
        // (the world map's camera and zoom, moved by any picture drawn: the game's own go on as they were)
        var mapState = StaticState.Take(typeof(WorldMapArt), typeof(WorldMapZoom), typeof(WorldMapCamera));
        try
        {
            scene.Draw(() =>
            {
                _renderer.Invalidate();
                _renderer.Render(scene.Width, scene.Height, WorldMapArt.RenderFlags(flags), frame, 1);
                _shaders.Output = _target;
                _shaders.Draw(_renderer.Picture, new Rectangle(0, 0, w, h), frame, scene.Width, scene.Height, _renderer.Hud);
            });
            _drawn = kind;
            if (ZeldaRtl.StateHash() != before)   // (never: the game's memory is put back whole)
                GameLog.LogOnce("preview_scene_state", "preview scene: the game's memory differs after its drawing");
        }
        catch (Exception ex)
        {
            // (not shown again this session: the picture the game took while playing instead)
            GameLog.LogOnce("preview_scene_draw", $"preview scene not drawn: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
            _broken.Add(kind);
            _drawn = null;
        }
        finally
        {
            mapState.PutBack();
            gd.SetRenderTargets(targets.Length == 0 ? null : targets);
        }
        return true;
    }
}

/// <summary>
/// --TF_PREVIEWSCENE=&lt;file&gt;: this run makes one of the previews' scenes (<see cref="PreviewScenes"/> starts it,
/// with --TF_TESTHERE for the place and --TF_PREVIEWMAP=1 for the world map). Its window never shown, its frames run at
/// once; once Link is there and the place has settled (the map opened and zoomed in, for the map), the moment is
/// written to the file and the game quits. A test that fails, or never gets there, quits without a file.
/// </summary>
internal sealed class SceneMaker
{
    private const int kSettle = 150, kMapOpen = 90, kMapSettle = 300, kLatest = 40000;
    private const int kButtonX = 512;

    private readonly string _file;
    private readonly bool _map = LaunchArgs.Get("TF_PREVIEWMAP") == "1";
    private long _readyAt = -1, _xAt = -1;

    private SceneMaker(string file) => _file = Path.GetFullPath(file);

    /// <summary>This run makes a scene.</summary>
    public static bool Active => LaunchArgs.Get("TF_PREVIEWSCENE") is { Length: > 0 };

    /// <summary>The maker of this run, or null.</summary>
    public static SceneMaker Requested() => LaunchArgs.Get("TF_PREVIEWSCENE") is { Length: > 0 } f ? new SceneMaker(f) : null;

    /// <summary>The scene is written (or cannot be): the game may quit.</summary>
    public bool Done { get; private set; }

    /// <summary>The buttons it holds at that frame (X, to open the world map).</summary>
    public int Buttons(uint frame) => _xAt >= 0 && frame >= _xAt && frame < _xAt + 4 ? kButtonX : 0;

    /// <summary>After the frames of an update: the moment written once it is time.</summary>
    public void AfterFrames(uint frame, int width, int height)
    {
        if (Done)
            return;
        if (Modding.EditorTest.HasFailed || frame > kLatest)
        {
            GameLog.Log($"preview scene: not made ({(Modding.EditorTest.HasFailed ? "the place could not be reached" : "too long")})");
            Done = true;
            return;
        }
        if (!Modding.EditorTest.IsReady)
            return;
        if (_readyAt < 0)
            _readyAt = frame;
        if (_map && _xAt < 0 && frame >= _readyAt + kMapOpen)
            _xAt = frame;
        if (_map ? _xAt < 0 || frame < _xAt + kMapSettle : frame < _readyAt + kSettle)
            return;
        File.WriteAllBytes(_file + ".tmp", ScenePicture.Capture(width, height).ToBytes());
        File.Move(_file + ".tmp", _file, overwrite: true);
        GameLog.Log($"preview scene written at frame {frame} ({width}x{height})");
        Done = true;
    }
}
