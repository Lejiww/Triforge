using System;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Api;
using Triforge.Snes;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Assets;
using Triforge.Diagnostics;

namespace Triforge.Host.Rendering;

/// <summary>
/// The real world map ([Graphics] WorldMap = real): the Light and the Dark World as the game draws them when Link walks
/// there - their 64 screens of 32 x 32 tiles, each with its own area's graphics and colors (Game.Graphics), 4096 x 4096
/// pixels - made from the player's game data with the mods' tiles (Game.World.Overworld.SetTile: a map pack, the
/// Inverted world...) into a texture with its mipmaps, and made again, a little each picture, when the mods change
/// their tiles (the old picture shown meanwhile). The map is then drawn on the GPU
/// (Content/Shaders/WorldMap.fx, <see cref="ShaderPipeline"/>), the game's mode 7 plane not at all: the world where the
/// plane shows it (its pixels 128-383, the world at 1 / 16), its edges made a shore that goes round every tree, rock and
/// hill (<see cref="WorldMapCoast"/>), the sea around it, the whole plane slightly tilted, and clouds drifting over it all, their
/// shadows on the ground. The game draws its map as always
/// for the rest: the PPU leaves the plane transparent and draws only what lies on it (Ppu.m7Overlay) - Link's mark,
/// the dungeons and every sprite stay where the game puts them. Shown on the world map (X) and the flute's map only.
/// </summary>
public static class WorldMapArt
{
    public const int WorldSize = 4096;
    /// <summary>The land past each edge of the world, to its shore (the texture: the world in the middle).</summary>
    public const int Margin = WorldMapCoast.Margin;
    public const int TextureSize = WorldMapCoast.TextureSize;
    private static readonly Texture2D[] s_textures = new Texture2D[2], s_shores = new Texture2D[2];
    private static readonly bool[] s_failed = new bool[2];
    // (kept with the textures themselves: put back alone after an options' preview made the map, the same texture was taken
    // again as the spare one, filled, then disposed as the old one: a black map until the game was restarted)
    [KeptThrough] private static readonly int[] s_builtVersion = { -1, -1 };   // the mods' tiles the texture was made with (OverworldMap.TilesVersion)

    /// <summary>The world's texture for this picture (null: the game draws its own map).</summary>
    public static Texture2D Texture { get; private set; }

    /// <summary>How much land is around each point of <see cref="Texture"/> (R, 0-1; 1 / 8 of its size): the shallow sea.</summary>
    public static Texture2D Shore { get; private set; }

    /// <summary>The map drawn as a parchment (Parchment), not as the world seen from the sky (Real world).</summary>
    public static bool Parchment => Config.Instance.WorldMap == 3;

    // The world whose map Link sees: his (TF_MAPWORLD=1: the Dark World's, for the tests).
    private static int MapWorld =>
        (Ram.savegame_is_darkworld & 0x40) != 0 || Triforge.LaunchArgs.Get("TF_MAPWORLD") == "1" ? 1 : 0;

    /// <summary>The Dark World's map is shown.</summary>
    public static bool DarkWorld { get; private set; }

    /// <summary>The world map is on the screen (module 0x0E, the messaging module: submodule 7 the X map, 0x0A the flute's).
    /// Not while the game fades the place Link is in, unless the zoom covers that.</summary>
    public static bool Showing =>
        GameHost.PortAdditions && (ZeldaRtl.XMapShown || ZeldaRtl.FluteMapShown || Ram.main_module_index == 0x0e && WorldMapZoom.Covers);

    /// <summary>
    /// The PPU's render flags for this picture: on the world map, drawn at 4x for Original HD and Real world (the line
    /// renderer, the only one that draws mode 7 at 4x), at the SNES's size for Original; elsewhere as the settings say.
    /// </summary>
    public static int RenderFlags(int flags)
    {
        if (!Showing)
            return flags;
        return Config.Instance.WorldMap == 0 ? flags & ~Ppu.kPpuRenderFlags_4x4Mode7
             : flags | Ppu.kPpuRenderFlags_4x4Mode7 | Ppu.kPpuRenderFlags_NewRenderer;
    }

    /// <summary>Before the PPU draws the frame (<paramref name="frames"/>: the game's frames run, with the part of the
    /// next one this picture shows): the world's texture for this frame, or none. The X map's camera pulling back from
    /// the world and down into it again (<see cref="WorldMapZoom"/>) keeps it drawn a little after the game has left it.</summary>
    public static void Prepare(GraphicsDevice gd, double frames)
    {
        var ppu = ZeldaRtl.Env.ppu;
        ppu.m7Overlay = false;
        Texture = null;
        Seconds = frames / 60.0;
        WorldMapZoom.Update(Seconds);
        bool kept = WorldMapZoom.KeepMap && s_textures[DarkWorld ? 1 : 0] != null;
        if (!kept && (!Showing || Config.Instance.WorldMap < 2))
            return;
        int w = kept ? (DarkWorld ? 1 : 0) : MapWorld;
        Step(gd, w, finish: s_textures[w] == null);   // (made ahead while Link plays: Warm; the first time whatever is left now,
                                                       // made again after the mods' tiles changed: the old one shown meanwhile)
        Texture = s_textures[w];
        Shore = s_shores[w];
        DarkWorld = w == 1;
        ppu.m7Overlay = Texture != null && Showing;
        double real = s_realClock.Elapsed.TotalSeconds;
        WorldMapCamera.Update((float)(real - s_lastReal));
        s_lastReal = real;
        FogOn = Engine.Settings.SettingsStore.Current.MapFog;
        if (FogOn)
            FillFog(gd, w);
    }

    /// <summary>The map is drawn this picture over the game's (shown, or still being left: the camera going back down).</summary>
    public static bool Drawn => Showing || WorldMapZoom.KeepMap;

    /// <summary>The game's time this picture, in seconds (the map's animations and events).</summary>
    public static double Seconds { get; private set; }

    private static readonly System.Diagnostics.Stopwatch s_realClock = System.Diagnostics.Stopwatch.StartNew();
    private static double s_lastReal;

    // ---- the map made ahead, a little each picture, so its first opening does not stop the game ----

    // A world's map being made: its screens drawn (on the game's thread: its graphics), then its shore, land map and
    // mipmaps on a worker, then its texture filled a slice a picture.
    private sealed class Build
    {
        public uint[] Raw = new uint[WorldSize * WorldSize];
        public int NextScreen;
        public System.Threading.Tasks.Task Work;
        public uint[][] Mips;
        public uint[] ShoreData;
        public Texture2D Tex;
        public int Level, Row;
        public int Version;   // the mods' tiles it is made with
    }
    private static readonly Build[] s_builds = new Build[2];

    /// <summary>Each picture: while Link plays in the overworld with the Real world or Parchment map chosen, a little
    /// more of his world's map made ahead (a few screens, then the worker, then about 4 MB into the texture).</summary>
    public static void Warm(GraphicsDevice gd)
    {
        if (!GameHost.PortAdditions || Config.Instance.WorldMap < 2
            || Ram.main_module_index is not (0x09 or 0x0b) && !(OnPanel && Ram.main_module_index == 0x07 && !Messaging.InMappedDungeon))
            return;
        Step(gd, MapWorld, finish: false);
    }

    /// <summary>A panel beside the game can show the map (<see cref="ForPanel"/>): made ahead in the houses and the caves too.</summary>
    internal static bool OnPanel { get; set; }

    /// <summary>A world's map for the panel beside the game, with what its fog hides brought up to date: made as
    /// <see cref="Warm"/> makes it, a little at each call. False until it is ready.</summary>
    internal static bool ForPanel(GraphicsDevice gd, bool dark, out Texture2D world, out Texture2D shore)
    {
        int w = dark ? 1 : 0;
        Step(gd, w, finish: false);
        (world, shore) = (s_textures[w], s_shores[w]);
        if (world != null && Engine.Settings.SettingsStore.Current.MapFog)
            FillFog(gd, w);
        return world != null;
    }

    // A map's texture (some hundred megabytes with its smaller sizes: the driver takes a tenth of a second to make room
    // for it): the first one made while the game loads, the other as its world's map begins, behind the change of world.
    [KeptThrough] private static Texture2D s_spare;

    public static void Reserve(GraphicsDevice gd) => s_spare ??= NewTexture(gd);

    private static Texture2D NewTexture(GraphicsDevice gd) => new(gd, TextureSize, TextureSize, true, SurfaceFormat.Color);

    private static Texture2D TakeTexture(GraphicsDevice gd)
    {
        var t = s_spare ?? NewTexture(gd);
        s_spare = null;
        return t;
    }

    // The next part of world w's map (all that is left with finish).
    private static void Step(GraphicsDevice gd, int w, bool finish)
    {
        if (s_failed[w] || s_textures[w] != null && s_builtVersion[w] == OverworldMap.Instance.TilesVersion && s_builds[w] == null)
            return;
        var b = s_builds[w] ??= new Build { Version = OverworldMap.Instance.TilesVersion, Tex = TakeTexture(gd) };
        try
        {
            while (b.NextScreen < 64)
            {
                RenderScreen(w, b.Raw, b.NextScreen++);
                if (!finish && b.NextScreen % 4 == 0)
                    return;
            }
            if (b.Work == null)
            {
                var raw = b.Raw;
                b.Raw = null;
                b.Work = System.Threading.Tasks.Task.Run(() =>
                {
                    var px = WorldMapCoast.Extend(raw, w);
                    b.ShoreData = ShoreData(px, w);
                    b.Mips = MipChain(px);
                });
            }
            if (!b.Work.IsCompleted)
            {
                if (!finish)
                    return;
                b.Work.Wait();
            }
            if (b.Work.IsFaulted)
                throw b.Work.Exception?.InnerException ?? new InvalidOperationException("the map's worker failed");
            while (b.Level < b.Mips.Length && b.Level < b.Tex.LevelCount)
            {
                int n = Math.Max(1, TextureSize >> b.Level);
                int rows = Math.Min(n - b.Row, Math.Max(1, (1 << 20) / n));   // about a million pixels a picture
                b.Tex.SetData(b.Level, new Microsoft.Xna.Framework.Rectangle(0, b.Row, n, rows), b.Mips[b.Level], b.Row * n, rows * n);
                b.Row += rows;
                if (b.Row >= n)
                {
                    b.Mips[b.Level] = null;
                    b.Level++;
                    b.Row = 0;
                }
                if (!finish)
                    return;
            }
            var shore = new Texture2D(gd, TextureSize / 8, TextureSize / 8, false, SurfaceFormat.Color);
            shore.SetData(b.ShoreData);
            var (oldTex, oldShore) = (s_textures[w], s_shores[w]);
            s_shores[w] = shore;
            s_textures[w] = b.Tex;
            s_builtVersion[w] = b.Version;
            s_builds[w] = null;
            oldTex?.Dispose();
            oldShore?.Dispose();
        }
        catch (Exception ex)
        {
            GameLog.LogOnce("worldmapart", $"the world map picture: {ex.Message}");
            s_failed[w] = true;
            s_builds[w] = null;
        }
    }

    // ---- the game's marks (Link's head, the dungeons...), each kept its own size whatever the view's zoom ----

    public const int MaxMarks = 24;

    /// <summary>The game's marks on the map this picture: their boxes on the game's picture (its uv: left, top, right,
    /// bottom), the largest first.</summary>
    public static readonly Microsoft.Xna.Framework.Vector4[] MarkBoxes = new Microsoft.Xna.Framework.Vector4[MaxMarks];
    public static int MarkCount { get; private set; }

    /// <summary>How far each mark goes from where the game put it to its true place on the HD map (parts of the
    /// game's picture; x, y): the game's own table is made for its drawn map, up to 10 pixels too low in the south (every
    /// place of the last 240 pixels of the world on one line: the flute's 6, 7 and 8 in the sea).</summary>
    public static readonly Microsoft.Xna.Framework.Vector4[] MarkShifts = new Microsoft.Xna.Framework.Vector4[MaxMarks];

    // The plane of this picture's map (Ppu.m7Frame, as the shader's PlaneAt reads it) the other way: where a world point is.
    private static bool TruePlace(int x, int y, int side, out float px, out float py)
    {
        px = py = 0;
        var m = ZeldaRtl.Env.ppu.m7Frame;
        if (m[1] != 0 || m[2] != 0 || m[7] <= 0 && m[0] <= 0)
            return false;
        float q = 128 + y / 16f - m[6], line, a;
        if (m[7] > 0)
        {
            float slope = 1 - q * (m[8] - m[7]) / 223f;
            if (slope <= 0.01f)
                return false;
            line = (q * m[7] - 0.5f - m[4]) / slope;
            a = 1f / (m[7] + (m[8] - m[7]) * line / 223f);
        }
        else
        {
            a = m[0];
            line = q / a - 0.5f - m[4];
        }
        px = (128 + x / 16f - m[5]) / a + side + 0.5f - m[3] + 0.125f;
        py = line + 0.125f;
        return true;
    }

    private static Microsoft.Xna.Framework.Vector4 ShiftOf((int x0, int y0, int x1, int y1) b, int w, int h)
    {
        int side = ZeldaRtl.Env.ppu.extraLeftRight;
        float cx = (b.x0 + b.x1 + 1) * 0.5f, cy = (b.y0 + b.y1 + 1) * 0.5f, near = 14;
        var shift = Microsoft.Xna.Framework.Vector4.Zero;
        foreach (var p in Messaging.MapPoints)
        {
            float d = Math.Max(Math.Abs(p.SX + side - cx), Math.Abs(p.SY - cy));
            if (d >= near || !TruePlace(p.X, p.Y, side, out float tx, out float ty) || Math.Abs(ty - p.SY) > 24)
                continue;
            near = d;
            shift = new Microsoft.Xna.Framework.Vector4((tx - p.SX - side) / w, (ty - p.SY) / h, 0, 0);
        }
        return shift;
    }

    private static bool[] s_markMask = Array.Empty<bool>();
    private static int[] s_markStack = Array.Empty<int>();
    private static readonly System.Collections.Generic.List<(int x0, int y0, int x1, int y1)> s_boxes = new();

    /// <summary>After the PPU drew the map (<paramref name="px"/>: BGRA at 4x, <paramref name="w"/> x <paramref name="h"/>):
    /// the boxes of the sprites over its plane (alpha 255; the mods' plane tiles are 254, part of the map), each piece
    /// of a mark together (pieces a pixel or two apart are one mark).</summary>
    public static void FindMarks(byte[] px, int pitch, int w, int h)
    {
        int sw = w / 4, sh = h / 4;
        if (s_markMask.Length != sw * sh)
        {
            s_markMask = new bool[sw * sh];
            s_markStack = new int[sw * sh];
        }
        for (int y = 0; y < sh; y++)
            for (int x = 0; x < sw; x++)
                s_markMask[y * sw + x] = px[(y * 4 + 2) * pitch + (x * 4 + 2) * 4 + 3] == 255;
        s_boxes.Clear();
        for (int start = 0; start < s_markMask.Length; start++)
        {
            if (!s_markMask[start])
                continue;
            int top = 0, x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
            s_markStack[top++] = start;
            s_markMask[start] = false;
            while (top > 0)
            {
                int i = s_markStack[--top], x = i % sw, y = i / sw;
                x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y);
                if (x > 0 && s_markMask[i - 1]) { s_markMask[i - 1] = false; s_markStack[top++] = i - 1; }
                if (x < sw - 1 && s_markMask[i + 1]) { s_markMask[i + 1] = false; s_markStack[top++] = i + 1; }
                if (y > 0 && s_markMask[i - sw]) { s_markMask[i - sw] = false; s_markStack[top++] = i - sw; }
                if (y < sh - 1 && s_markMask[i + sw]) { s_markMask[i + sw] = false; s_markStack[top++] = i + sw; }
            }
            s_boxes.Add((x0, y0, x1, y1));
        }
        // the pieces of one mark together: boxes 2 pixels apart or less merged, until none are
        for (bool merged = true; merged; )
        {
            merged = false;
            for (int a = 0; a < s_boxes.Count && !merged; a++)
                for (int b = a + 1; b < s_boxes.Count; b++)
                {
                    var p = s_boxes[a]; var q = s_boxes[b];
                    if (p.x0 - 2 > q.x1 || q.x0 - 2 > p.x1 || p.y0 - 2 > q.y1 || q.y0 - 2 > p.y1)
                        continue;
                    s_boxes[a] = (Math.Min(p.x0, q.x0), Math.Min(p.y0, q.y0), Math.Max(p.x1, q.x1), Math.Max(p.y1, q.y1));
                    s_boxes.RemoveAt(b);
                    merged = true;
                    break;
                }
        }
        s_boxes.Sort((p, q) => ((q.x1 - q.x0) * (q.y1 - q.y0)).CompareTo((p.x1 - p.x0) * (p.y1 - p.y0)));
        MarkCount = Math.Min(MaxMarks, s_boxes.Count);
        for (int i = 0; i < MarkCount; i++)
        {
            var b = s_boxes[i];   // a pixel round it (a filter's smoothing spreads a little)
            MarkBoxes[i] = new Microsoft.Xna.Framework.Vector4((b.x0 - 1f) / sw, (b.y0 - 1f) / sh, (b.x1 + 2f) / sw, (b.y1 + 2f) / sh);
            MarkShifts[i] = ShiftOf(b, sw, sh);
        }
    }

    /// <summary>The map shows only the places Link has been to (the game file's option Map fog).</summary>
    public static bool FogOn { get; private set; }

    /// <summary>The world's 8 x 8 screens, R 255 where Link has been (Game.World.Map.IsExplored), for the map's fog.</summary>
    public static Texture2D Fog { get; private set; }
    private static readonly uint[] s_fog = new uint[64];

    private static void FillFog(GraphicsDevice gd, int w)
    {
        Fog ??= new Texture2D(gd, 8, 8, false, SurfaceFormat.Color);
        for (int s = 0; s < 64; s++)
            s_fog[s] = Game.World.Map.IsExplored((AreaId)(s | w << 6)) ? 0xff0000ffu : 0xff000000u;
        Fog.SetData(s_fog);
    }

    // A large area's four screens are drawn with its first one's graphics and colors (its top left): each screen's.
    private static int[] s_parent;

    /// <summary>Screen <paramref name="s"/> (0-63) of world <paramref name="w"/> (0 Light, 1 Dark) drawn into the whole
    /// world's picture <paramref name="px"/> (4096 x 4096 at the game's own scale, 0xAABBGGRR).</summary>
    public static void RenderScreen(int w, uint[] px, int s)
    {
        if (s_parent == null)
        {
            var parent = new int[64];
            Array.Fill(parent, -1);
            for (int i = 0; i < 64; i++)
            {
                if (parent[i] >= 0)
                    continue;
                parent[i] = i;
                if (GetAssetU8(kOverworldMapIsSmall_idx, i) == 0 && (i & 7) != 7 && i < 56)
                    parent[i + 1] = parent[i + 8] = parent[i + 9] = i;
            }
            s_parent = parent;
        }
        int screen = s | w << 6, area = s_parent[s] | w << 6;
        var map = OverworldMap.Instance.GameScreenMap((AreaId)screen);
        // the mods' tiles over the game's (theirs are kept by area: this screen's place in its area)
        int ax = ((s & 7) - (s_parent[s] & 7)) * 32, ay = ((s >> 3) - (s_parent[s] >> 3)) * 32;
        for (int ty = 0; ty < 32; ty++)
            for (int tx = 0; tx < 32; tx++)
                if (OverworldMap.Instance.PatchedTile(area, ax + tx, ay + ty) is int t and >= 0)
                    map[ty, tx] = t;
        int ox = (s & 7) * 512, oy = (s >> 3) * 512;
        for (int ty = 0; ty < 32; ty++)
            for (int tx = 0; tx < 32; tx++)
            {
                var tile = GraphicsRegistry.Instance.TilePixels((AreaId)area, map[ty, tx], false);
                int d = (oy + ty * 16) * WorldSize + ox + tx * 16;
                for (int y = 0; y < 16; y++, d += WorldSize)
                    for (int x = 0; x < 16; x++)
                        px[d + x] = tile[y * 16 + x] | 0xff000000;
            }
    }

    // The land around each 8 x 8 pixels of the texture, blurred over about 100 pixels (a box blur run twice each way).
    private static uint[] ShoreData(uint[] px, int w)
    {
        const int n = TextureSize / 8, r = 6;
        var land = new float[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int sum = 0;
                for (int yy = 0; yy < 8; yy++)
                    for (int xx = 0; xx < 8; xx++)
                        sum += (int)(px[(y * 8 + yy) * TextureSize + x * 8 + xx] >> 24);
                land[y * n + x] = sum / (64f * 255f);
            }
        var tmp = new float[n * n];
        for (int pass = 0; pass < 4; pass++)
        {
            bool across = (pass & 1) == 0;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float sum = 0;
                    for (int k = -r; k <= r; k++)
                    {
                        int xx = across ? Math.Clamp(x + k, 0, n - 1) : x, yy = across ? y : Math.Clamp(y + k, 0, n - 1);
                        sum += land[yy * n + xx];
                    }
                    tmp[y * n + x] = sum / (2 * r + 1);
                }
            (land, tmp) = (tmp, land);
        }
        var data = new uint[n * n];
        for (int i = 0; i < data.Length; i++)
            data[i] = 0xff000000 | (uint)Math.Clamp((int)(land[i] * 255f + 0.5f), 0, 255);
        return data;
    }

    // The texture's mipmaps down to 1 x 1 (the first the picture itself), each the one before averaged 2 x 2 (its alpha
    // too: the shore fades).
    private static uint[][] MipChain(uint[] full)
    {
        var mips = new System.Collections.Generic.List<uint[]> { full };
        uint[] src = full;
        for (int sn = TextureSize; sn > 1; )
        {
            int n = Math.Max(1, sn >> 1);
            var dst = new uint[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int x0 = Math.Min(x * 2, sn - 1), x1 = Math.Min(x * 2 + 1, sn - 1);
                    int y0 = Math.Min(y * 2, sn - 1) * sn, y1 = Math.Min(y * 2 + 1, sn - 1) * sn;
                    uint a = src[y0 + x0], b = src[y0 + x1], c = src[y1 + x0], d = src[y1 + x1];
                    uint v = 0;
                    for (int sft = 0; sft < 32; sft += 8)
                        v |= (((a >> sft & 0xff) + (b >> sft & 0xff) + (c >> sft & 0xff) + (d >> sft & 0xff) + 2) >> 2) << sft;
                    dst[y * n + x] = v;
                }
            mips.Add(dst);
            src = dst;
            sn = n;
        }
        return mips.ToArray();
    }
}
