using System.Collections.Concurrent;
using Triforge.Api;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor.Engine;

/// <summary>A picture of the editor: BGRA pixels, <see cref="Width"/> x <see cref="Height"/>.</summary>
public sealed class Picture
{
    public int Width { get; }
    public int Height { get; }
    public byte[] Bgra { get; }
    public Picture(int w, int h) { Width = w; Height = h; Bgra = new byte[w * h * 4]; }
}

/// <summary>
/// The game's engine inside the editor, without window nor sound, on a thread of its own (the game is one machine:
/// one thing at a time). A map is drawn by the game itself: Link is taken there as the game does (an overworld area
/// through an exit, a room through an entrance), the game runs until it is up, then the editor reads what the game put
/// in the video memory and colors. Nothing of the game is changed: the editor only looks.
/// </summary>
public static partial class GameEngine
{
    private static readonly BlockingCollection<Action> s_work = new();
    // the small things the window waits for (a text checked, a preview): before the long ones queued (pictures made)
    private static readonly BlockingCollection<Action> s_urgent = new();
    private static Thread s_thread;

    /// <summary>The game's data file read (zelda3_assets.dat).</summary>
    public static string DataPath { get; private set; }

    /// <summary>What went wrong last (for the status line).</summary>
    public static string LastError { get; private set; }

    /// <summary>Runs <paramref name="f"/> on the engine's thread.</summary>
    public static Task<T> Run<T>(Func<T> f)
    {
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        s_work.Add(() =>
        {
            try { tcs.SetResult(f()); }
            catch (Exception e) { LastError = e.Message; tcs.SetException(e); }
        });
        return tcs.Task;
    }

    /// <summary>
    /// Runs <paramref name="f"/> on the engine's thread before the work queued (a small thing the window waits for:
    /// never a long one, which would hold the others).
    /// </summary>
    public static Task<T> RunFirst<T>(Func<T> f)
    {
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        s_urgent.Add(() =>
        {
            try { tcs.SetResult(f()); }
            catch (Exception e) { LastError = e.Message; tcs.SetException(e); }
        });
        return tcs.Task;
    }

    /// <summary>
    /// Starts the engine with that game data. Another data opened later (a project, the game's own) is read by the
    /// same thread: the game is one, never run by two threads.
    /// </summary>
    public static Task Start(string dataPath)
    {
        DataPath = dataPath;
        if (s_thread != null)
            return Run(() => { Boot(dataPath); return 0; });
        s_thread = new Thread(() =>
        {
            var lanes = new[] { s_urgent, s_work };
            while (true)
            {
                BlockingCollection<Action>.TakeFromAny(lanes, out var a);
                a();
            }
        }, 64 << 20) { IsBackground = true, Name = "Game engine" };
        s_thread.Start();
        return Run(() => { Boot(dataPath); return 0; });
    }

    private static void Boot(string assetsPath)
    {
        // A reopened project starts a new entrance table. Cached preview
        // numbers from the previous game can point to an unrelated room.
        s_entrances.Clear();
        Config.ParseConfigFile(null);
        Assets.LoadAssets(assetsPath);
        Triforge.Api.Game.Items.ForgetMenuPictures();
        Triforge.Api.Game.World.Rooms.ForgetEditorTables();
        VersionTables.LoadBeside(assetsPath);   // (its version's own colours and tile sets, and the graphics sets changed here)
        Triforge.Api.Game.Graphics.ForgetRoomPreviews();
        GameFolders.UseAssets(assetsPath);   // (what the game reads beside its data: the database's pictures, the events' files)
        // a sprite's pictures taken where the original game puts it (not where this data's changes put it: a boss put in
        // Kakariko is seen as in its room)
        SpritePictures.UseOriginal(Triforge.Modding.GameDatabase.OriginalData(assetsPath));
        // the pictures the game loads (an event's, a look's) read as the editor reads its own
        ModImage.Decoder ??= s => { var (px, w, h) = Triforge.Editor.Controls.Png.Read(s); return (w, h, px); };
        Assets.LoadLinkGraphics(Config.Instance.LinkGraphics);
        LoadGfx.InitializeStaticTilesetData();
        ZeldaRtl.Initialize();
        SetDataLanguage();
        ZeldaRtl.Reset(false);
        for (int i = 0; i < 4; i++) ZeldaRtl.RunFrame(0);   // the game's start (it sets its modules up)
        // a game file loaded as from the file select (the game's module 05: graphics, tile attributes, Link), into its
        // first room; every map shown is reached from there
        main_module_index = 5;
        submodule_index = 0;
        subsubmodule_index = 0;
        for (int i = 0; i < 600 && !(main_module_index == 7 && submodule_index == 0); i++) ZeldaRtl.RunFrame(0);
    }

    // The game data's own language, as the game takes it (GameStartup.ConfigureGame): its dialogue's first language
    // (kDialogueMap: its ROM's), the one its texts are read and written in.
    private static void SetDataLanguage()
    {
        var langs = new List<string>();
        _dialogueOf.Clear();
        for (int i = 0; ; i++)
        {
            var mb = Assets.kDialogueMap(i);
            if (mb.ptr == null) break;
            var name = TypeHelpers.FindIndexInMemblk(mb, 0);
            var conf = TypeHelpers.FindIndexInMemblk(mb, 1);
            if (name.ptr == null) continue;
            string l = System.Text.Encoding.UTF8.GetString(name.ptr, name.offset, name.size);
            langs.Add(l);
            if (conf.ptr != null && conf.size >= 3) _dialogueOf[l] = conf.ptr[conf.offset];
        }
        Languages = langs;
        if (langs.Count == 0) return;
        string lang = langs[0];
        if (lang != "us") ZeldaRtl.ZeldaSetLanguage(lang);
        DialogueAlphabets.Language = lang;
    }

    /// <summary>The languages of the game data's dialogue (kDialogueMap), the first its own (the one its game plays).</summary>
    public static IReadOnlyList<string> Languages { get; private set; } = Array.Empty<string>();

    private static readonly Dictionary<string, int> _dialogueOf = new();

    /// <summary>Which of the game data's dialogues (kDialogue) a language reads (its kDialogueMap's), or -1.</summary>
    public static int DialogueOf(string lang) => _dialogueOf.TryGetValue(lang, out int d) ? d : -1;

    /// <summary>The language the game's texts are read and written in now (on the engine's thread).</summary>
    public static string Language => DialogueAlphabets.Language;

    /// <summary>The game's texts in another language of its data (on the engine's thread): its dialogue, its letters.</summary>
    public static void UseLanguage(string lang)
    {
        if (lang == DialogueAlphabets.Language || !Languages.Contains(lang)) return;
        ZeldaRtl.ZeldaSetLanguage(lang);
        DialogueAlphabets.Language = lang;
    }

    // ---------------------------------------------------------------- the overworld

    /// <summary>
    /// An overworld area (a large one: its four screens) as the game draws it: its map16 tiles (<paramref name="tiles"/>:
    /// the editor's, maybe changed; else the game's), each drawn with the graphics and colors the game loaded for that
    /// area (Link taken there through an exit). Every tile's picture is kept with it, to draw the changes.
    /// </summary>
    public static Task<MapPicture> Area(int area, int[,] tiles = null, OwnTileset own = null) => Run(() =>
    {
        var map = tiles ?? AreaMap(area);
        bool there = GoOutdoors(area, AreaMap(area));
        var cache = new Dictionary<int, uint[]>();
        uint[] Tile(int t)
        {
            if (!cache.TryGetValue(t, out var px))
                cache[t] = px = t >= Triforge.Modding.BookMap.KeptBase ? Kept(t) : t >= Triforge.Modding.BookMap.OwnBase ? (own != null && t - Triforge.Modding.BookMap.OwnBase < own.Pictures.Count ? own.Pictures[t - Triforge.Modding.BookMap.OwnBase] : null) ?? Tile(Triforge.Modding.BookMap.GroundOf(area))
                    : there ? LiveTile(t) : Game.Graphics.TilePixels((AreaId)(area & 0x7f), t, false);
            return px;
        }
        int h = map.GetLength(0), w = map.GetLength(1);
        var pic = new Picture(w * 16, h * 16);
        for (int ty = 0; ty < h; ty++)
            for (int tx = 0; tx < w; tx++)
                Blit(pic, Tile(map[ty, tx]), tx * 16, ty * 16);
        // the tiles of this look, as the editor's tile palette: every tile the game's areas with the same graphics use
        var look = LookTiles(area);
        var sheet = new List<uint[]>(look.Count);
        foreach (int t in look) sheet.Add(t < 0 ? s_empty : Tile(t));
        // the palette sorted: the objects of the maps of this look, the single tiles by kind
        var objects = Palette.Objects(Game.World.Overworld.GameAreaLook((AreaId)(area & 0xff)), AllAreas());
        foreach (var o in objects)
            foreach (int t in o.Stamp)
                if (t >= 0) Tile(t);
        // the tiles made in the editor (after the game's), drawn with this area's graphics
        var sections = Palette.Sections(look);
        int count = (int)Assets.g_asset_sizes[Assets.kMap16ToMap8_idx] / 8;
        var made = Enumerable.Range(GameTileCount, Math.Max(0, count - GameTileCount)).ToList();
        if (GameTileCount > 0 && made.Count > 0)
        {
            foreach (int t in made) { Tile(t); look.Add(t); sheet.Add(Tile(t)); }
            sections.Insert(0, new TileSection("Made here", made));
        }
        // the map's own tilesets (the project's: free colours), first in the palette
        int at = 0;
        foreach (var part in own?.Parts ?? new())
        {
            if (part.Count == 0) continue;
            var ids = Enumerable.Range(Triforge.Modding.BookMap.OwnBase + part.First, part.Count).ToList();
            foreach (int t in ids) Tile(t);
            sections.Insert(at++, new TileSection("Tileset " + part.Name, ids) { Set = part.Id });
        }
        // the game's paths, banks and water that no map of this look places, though its graphics hold them
        var lent = NativeTiles.Lend(area, cache.Keys);
        // the animated tiles' other pictures (the game's water: its graphics changed every few frames)
        var anim = there ? AnimFrames(cache.Keys.Where(t => t < Triforge.Modding.BookMap.OwnBase).Concat(lent.Keys)) : new Dictionary<int, uint[][]>();
        foreach (var (t, frames) in PicturesOf(cache.Keys.Where(t => t >= Triforge.Modding.BookMap.KeptBase), area).AnimTiles) anim[t] = frames;
        return new MapPicture(pic, map, look, sheet, there) { TilePictures = cache, Objects = objects, Sections = sections, AnimTiles = anim, Lent = lent, Look = Game.World.Overworld.GameAreaLook((AreaId)(area & 0xff)) };
    });

    // a tile taken from another area (BookMap.Keep), as that area shows it
    private static uint[] Kept(int tile) => Game.Graphics.TilePixels((AreaId)Triforge.Modding.BookMap.KeptLook(tile), Triforge.Modding.BookMap.GameTile(tile), false);

    /// <summary>The pictures of tiles on a map of a look (those taken from another area: as it shows them), those of what moves too.</summary>
    internal static MapPicture PicturesOf(IEnumerable<int> tiles, int look)
    {
        var r = new MapPicture(null, null, null, null, false);
        foreach (int t in tiles.Where(t => t is >= 0 and (< Triforge.Modding.BookMap.OwnBase or >= Triforge.Modding.BookMap.KeptBase)).Distinct())
            AddPicture(r, t, t >= Triforge.Modding.BookMap.KeptBase ? Triforge.Modding.BookMap.KeptLook(t) : look & 0x7f, Triforge.Modding.BookMap.GameTile(t));
        return r;
    }

    private static void AddPicture(MapPicture to, int number, int area, int tile)
    {
        to.TilePictures[number] = Game.Graphics.TilePixels((AreaId)area, tile, false);
        if (Game.Graphics.IsMoving(tile)) to.AnimTiles[number] = new[] { Game.Graphics.MovingPixels(area, tile, 1), Game.Graphics.MovingPixels(area, tile, 2) };
    }

    /// <summary>
    /// The number of a tile taken from an area, on a map of another look: it keeps its picture (BookMap.Keep) whatever becomes
    /// of the map's look. The area's plain ground (its grass) is the map's own where it looks the same.
    /// </summary>
    internal static int TakeFrom(int area, int look, int tile)
    {
        area &= 0x7f; look &= 0x7f;
        if (tile is < 0 or >= Triforge.Modding.BookMap.OwnBase || area == look) return tile;
        if (!s_grounds.TryGetValue(area, out int ground)) s_grounds[area] = ground = Triforge.Modding.BookMap.GroundOf(area);
        return tile == ground && Game.Graphics.LooksSame(area, look, tile) ? tile : Triforge.Modding.BookMap.Keep(area, tile);
    }

    private static readonly Dictionary<int, int> s_grounds = new();

    /// <summary>
    /// The palette of a game area for a map of another look: its objects and its single tiles, each as that area shows it
    /// (<see cref="TakeFrom"/>).
    /// </summary>
    public static Task<MapPicture> PaletteFrom(int area, int look) => Run(() =>
    {
        var taken = new Dictionary<int, int>();
        var r = new MapPicture(null, null, null, null, false) { Taken = taken, Look = Game.World.Overworld.GameAreaLook((AreaId)area) };
        int Take(int t)
        {
            if (t < 0) return t;
            if (taken.TryGetValue(t, out int n)) return n;
            AddPicture(r, taken[t] = n = TakeFrom(area, look, t), area, t);
            return n;
        }
        int[,] Stamp(int[,] from)
        {
            var to = (int[,])from.Clone();
            for (int y = 0; y < to.GetLength(0); y++) for (int x = 0; x < to.GetLength(1); x++) to[y, x] = Take(to[y, x]);
            return to;
        }
        r.Objects.AddRange(Palette.Objects(r.Look, AllAreas()).Select(o => o with { Stamp = Stamp(o.Stamp) }));
        var sections = Palette.Sections(LookTiles(area));
        int count = (int)Assets.g_asset_sizes[Assets.kMap16ToMap8_idx] / 8;
        if (GameTileCount > 0 && count > GameTileCount) sections.Insert(0, new TileSection("Made here", Enumerable.Range(GameTileCount, count - GameTileCount).ToList()));
        r.Sections.AddRange(sections.Select(s => s with { Tiles = s.Tiles.Select(Take).ToList() }));
        return r;
    });

    /// <summary>
    /// The map of an area as the game itself decoded it in its memory once Link is there (Overworld_DecompressAndDrawOneQuadrant:
    /// map16 tiles, 64 to a row from 0x2000; a small area: its top left 32 x 32). Null if the game never got there.
    /// </summary>
    public static Task<int[,]> MapInTheGame(int area) => Run(() =>
    {
        var map = AreaMap(area);
        if (!GoOutdoors(area, map)) return null;
        int n = map.GetLength(0);
        var r = new int[n, n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                r[y, x] = Get_dung_bg2(y * 64 + x);
        return r;
    });

    /// <summary>
    /// The game's own tiles after each area's event (Overworld_LoadEventOverlay, run for every area on an empty map:
    /// the tiles it puts), by area: [x, y, map16 tile] each.
    /// </summary>
    public static Task<Dictionary<int, int[][]>> GameEventOverlays() => Run(() =>
    {
        var keep = Overworld.EventOverlays;
        var ram = new byte[0x2000];
        Array.Copy(g_ram, 0x2000, ram, 0, ram.Length);
        ushort si = overworld_screen_index;
        var r = new Dictionary<int, int[][]>();
        try
        {
            Overworld.EventOverlays = null;
            for (int a = 0; a < 0x80; a++)
            {
                Array.Fill(g_ram, (byte)0xff, 0x2000, ram.Length);
                overworld_screen_index = (ushort)a;
                Overworld.Overworld_LoadEventOverlay();
                var l = new List<int[]>();
                for (int i = 0; i < 64 * 64; i++)
                    if (Get_dung_bg2(i) != 0xffff) l.Add(new[] { i % 64, i / 64, (int)Get_dung_bg2(i) });
                if (l.Count > 0) r[a] = l.ToArray();
            }
        }
        finally
        {
            Array.Copy(ram, 0, g_ram, 0x2000, ram.Length);
            overworld_screen_index = si;
            Overworld.EventOverlays = keep;
        }
        return r;
    });

    /// <summary>
    /// The places of an area (16-pixel cells, Link's feet there) the mirror would send Link back from, as the game tests
    /// it (TileCheckForMirrorBonk: a wall under two of his corners, deep water under two): the area's tiles given put in
    /// the game's memory, Link set on each cell.
    /// </summary>
    public static Task<bool[,]> MirrorBonks(int area, int[,] tiles) => Run(() =>
    {
        GoOutdoors(area, AreaMap(area));
        int h = tiles.GetLength(0), w = tiles.GetLength(1);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                Set_dung_bg2(y * 64 + x, (ushort)tiles[y, x]);
        static int Bits(int t) => (t & 1) + (t >> 1 & 1) + (t >> 2 & 1) + (t >> 3 & 1);
        ushort lx = link_x_coord, ly = link_y_coord;
        int ox = (area & 7) * 512, oy = (area >> 3 & 7) * 512;
        var r = new bool[h, w];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                link_x_coord = (ushort)(ox + x * 16);
                link_y_coord = (ushort)(oy + y * 16 - 12);
                TileDetect.TileCheckForMirrorBonk();
                int t = (byte)(R12 | R14);
                r[y, x] = (t & 0xc) != 0 && Bits(t) >= 2 || Bits((byte)tiledetect_deepwater) >= 2;
            }
        link_x_coord = lx; link_y_coord = ly;
        return r;
    });

    /// <summary>An area's map16 tiles (Zora's Domain, the large special area: its four screens).</summary>
    public static int[,] AreaMap(int area)
    {
        if (area != 0x81) return Game.World.Overworld.GameAreaMap((AreaId)area);
        var r = new int[64, 64];
        int[] screens = { 0x81, 0x82, 0x89, 0x8a };
        for (int q = 0; q < 4; q++)
        {
            var m = Game.World.Overworld.GameScreenMap((AreaId)screens[q]);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                    r[(q >> 1) * 32 + y, (q & 1) * 32 + x] = m[y, x];
        }
        return r;
    }

    /// <summary>
    /// The tile palette of an area: the map16 tiles the game's areas drawn with the same graphics use, in the game's own
    /// order of its tiles (the order its makers gave them, pieces of a thing mostly together; the way the known editors
    /// of the game show them, eight to a row).
    /// </summary>
    private static List<int> LookTiles(int area)
    {
        int look = Game.World.Overworld.GameAreaLook((AreaId)(area & 0xff));
        var set = new SortedSet<int>();
        foreach (int a in AllAreas())
        {
            if (Game.World.Overworld.GameAreaLook((AreaId)a) != look) continue;
            foreach (int t in Game.World.Overworld.GameScreenMap((AreaId)a)) set.Add(t);
        }
        return set.ToList();
    }

    /// <summary>
    /// Blended tiles as the project keeps them (<see cref="Triforge.Modding.BlendArt"/>), told from the game's tiles they were
    /// made of: those of <paramref name="before"/>, the looks' own, every other the tools asked for.
    /// </summary>
    internal static byte[] Blend(List<uint[]> tiles, IEnumerable<(int Look, int Tile)> before, IEnumerable<int> looks) =>
        Triforge.Modding.BlendArt.Write(tiles,
            before.Concat(looks.SelectMany(l => LookTiles(l).Select(t => (l & 0x7f, t)))).Concat(Game.Graphics.DrawnTiles()).Where(s => s.Item2 < Game.World.Overworld.Map16Count),
            Triforge.Modding.SurfaceRecipe.LocalTile);

    internal static IEnumerable<int> AllAreas()
    {
        for (int a = 0; a < 0x80; a++) yield return a;
        foreach (int a in MapCatalog.SpecialScreens) yield return a;
    }

    private static readonly byte[] s_frame = new byte[0x400];
    private static readonly uint[] s_empty = new uint[256];

    // the game's ways into its special areas (Overworld_CheckSpecialSwitchArea): from that screen, through that exit
    private static readonly (int Screen, int Exit, int Direction)[] kSpecialWays = { (0x00, 0x180, 8), (0x2d, 0x181, 2), (0x0f, 0x182, 8) };

    private static bool GoOutdoors(int area, int[,] map)
    {
        if (area == 0x88)
        {
            // the Triforce's room: only the game's ending goes there (its module 19 loads it), from the overworld
            if (!GoOutdoors(0x2c, Game.World.Overworld.GameAreaMap((AreaId)0x2c))) return false;
            main_module_index = 0x19;
            submodule_index = 0;
            subsubmodule_index = 0;
            int f = 0;
            for (; f < 900 && !(main_module_index == 0x19 && subsubmodule_index >= 6); f++) ZeldaRtl.RunFrame(0);
            // the room fades in: until its colors are whole
            for (int i = 0; i < 120 && palette_filter_countdown != 0; i++) ZeldaRtl.RunFrame(0);
            for (int i = 0; i < 4; i++) ZeldaRtl.RunFrame(0);
            LastInfo = $"module {main_module_index:X2}/{subsubmodule_index:X2} area {overworld_area_index:X2} after {f} frames";
            return main_module_index == 0x19 && overworld_area_index == 0x88;
        }
        if (area >= 0x80)
        {
            // walked into as the game does: Link on the screen the way starts from, then the game's special switch
            foreach (var (screen, exit, dir) in kSpecialWays)
            {
                if (!GoOutdoors(screen, Game.World.Overworld.GameAreaMap((AreaId)screen))) continue;
                dungeon_room_index = (ushort)exit;
                g_ram[0x410] = g_ram[0x416] = link_direction = (byte)dir;
                ushort dirEnum = (ushort)Overworld.DirToEnum(dir);
                BitConverter.GetBytes(dirEnum).CopyTo(g_ram, 0x418);
                BitConverter.GetBytes(dirEnum).CopyTo(g_ram, 0x69C);
                submodule_index = 23;
                main_module_index = 11;
                if (RunUntilOutdoors(0x0b) && overworld_area_index == (area & 0xff)) { FirstAnimFrame(); return true; }
            }
            return false;
        }
        int tx = map.GetLength(1) / 2, ty = map.GetLength(0) / 2;
        try { Game.World.ModWorlds.Warp(null, area, tx, ty); }
        catch { return false; }
        if (!RunUntilOutdoors(9) || overworld_area_index != (area & 0xff)) return false;
        FirstAnimFrame();
        return true;
    }

    private static bool RunUntilOutdoors(int module)
    {
        int f = 0;
        for (; f < 900; f++)
        {
            ZeldaRtl.RunFrame(0);
            if (main_module_index == module && submodule_index == 0 && f > 20) break;
        }
        for (int i = 0; i < 4; i++) ZeldaRtl.RunFrame(0);
        LastInfo = $"module {main_module_index:X2}/{submodule_index:X2} area {overworld_area_index:X2} after {f} frames";
        return main_module_index == module;
    }

    /// <summary>What the game did last (for the self test's log).</summary>
    public static string LastInfo { get; private set; }

    /// <summary>Link taken to an area of the overworld as for its picture (on the engine's thread); true when he is there.</summary>
    internal static bool GoTo(int area) => GoOutdoors(area, AreaMap(area));

    /// <summary>Link taken to a tile (16 pixels) of an overworld area (on the engine's thread); true when he is there.</summary>
    internal static bool GoTo(int area, int tx, int ty)
    {
        try { Game.World.ModWorlds.Warp(null, area, tx, ty); }
        catch { return false; }
        return RunUntilOutdoors(9) && overworld_area_index == (area & 0xff);
    }

    /// <summary>A line for the self test's log.</summary>
    internal static void Note(string s) => LastInfo = s;

    /// <summary>The game data's own overworld tiles (the editor's are after them: the palette's "Made here").</summary>
    public static int GameTileCount { get; set; }

    private const int kAnimFirst = 0x1c0, kAnimLast = 0x1df;   // the squares the game's animation rewrites (video memory 0x3c00, 0x400 bytes)

    /// <summary>A map16 tile drawn with a square the game animates.</summary>
    internal static bool Animated(int tile)
    {
        for (int q = 0; q < 4; q++)
        {
            int ch = Assets.GetAssetU16(Assets.kMap16ToMap8_idx, (tile & 0xfff) * 4 + q) & 0x3ff;
            if (ch >= kAnimFirst && ch <= kAnimLast) return true;
        }
        return false;
    }

    // the animated tiles' pictures at the game's 2nd and 3rd frames (Misc: word_7EC00F steps 0x400 up to 0xc00), frame 1 put back
    private static Dictionary<int, uint[][]> AnimFrames(IEnumerable<int> tiles)
    {
        var list = tiles.Where(Animated).ToList();
        var r = list.ToDictionary(t => t, _ => new uint[2][]);
        if (list.Count == 0) return r;
        var vram = ZeldaRtl.Env.ppu.vram;
        for (int f = 1; f < 3; f++)
        {
            for (int i = 0; i < 0x200; i++) vram[0x3c00 + i] = (ushort)(ZeldaRtl.Env.ram[0xa680 + f * 0x400 + i * 2] | ZeldaRtl.Env.ram[0xa680 + f * 0x400 + i * 2 + 1] << 8);
            foreach (int t in list) r[t][f - 1] = LiveTile(t);
        }
        FirstAnimFrame();
        return r;
    }

    /// <summary>
    /// An area's 512 squares of graphics as the game has them there (8 x 8 colour numbers each) and its 8 colour rows of
    /// 16 (RGBA 0xAABBGGRR): what a new tile is made of.
    /// </summary>
    public static Task<(byte[][] Squares, uint[][] Colors)> Squares(int area) => Run(() =>
    {
        GoOutdoors(area, AreaMap(area));
        var ppu = ZeldaRtl.Env.ppu;
        var sq = new byte[0x200][];
        for (int ch = 0; ch < 0x200; ch++)
        {
            var px = sq[ch] = new byte[64];
            for (int y = 0; y < 8; y++)
            {
                ushort p01 = ppu.vram[(0x2000 + ch * 16 + y) & 0x7fff], p23 = ppu.vram[(0x2000 + ch * 16 + 8 + y) & 0x7fff];
                for (int x = 0; x < 8; x++)
                {
                    int bit = 7 - x;
                    px[y * 8 + x] = (byte)((p01 >> bit & 1) | (p01 >> (8 + bit) & 1) << 1 | (p23 >> bit & 1) << 2 | (p23 >> (8 + bit) & 1) << 3);
                }
            }
        }
        var colors = Enumerable.Range(0, 8).Select(p => Enumerable.Range(0, 16).Select(i => Rgba(i == 0 ? ppu.cgram[0] : ppu.cgram[p * 16 + i])).ToArray()).ToArray();
        return (sq, colors);
    });

    // the animated tiles at their first frame (water, ponds), as the game's NMI puts them in the video memory
    private static void FirstAnimFrame()
    {
        Array.Copy(ZeldaRtl.Env.ram, 0xa680, s_frame, 0, 0x400);
        for (int i = 0; i < 0x200; i++) ZeldaRtl.Env.ppu.vram[0x3c00 + i] = (ushort)(s_frame[i * 2] | s_frame[i * 2 + 1] << 8);
    }

    /// <summary>A map16 tile as the game's video memory and colors draw it now (RGBA 0xAABBGGRR, 16 x 16; color 0 the backdrop).</summary>
    private static uint[] LiveTile(int tile)
    {
        var ppu = ZeldaRtl.Env.ppu;
        var px = new uint[256];
        for (int q = 0; q < 4; q++)
        {
            int w = Assets.GetAssetU16(Assets.kMap16ToMap8_idx, (tile & 0xfff) * 4 + q);
            int ch = w & 0x3ff, pal = w >> 10 & 7;
            bool h = (w & 0x4000) != 0, v = (w & 0x8000) != 0;
            int ox = (q & 1) * 8, oy = (q >> 1) * 8;
            for (int y = 0; y < 8; y++)
            {
                int row = v ? 7 - y : y;
                ushort p01 = ppu.vram[(0x2000 + ch * 16 + row) & 0x7fff], p23 = ppu.vram[(0x2000 + ch * 16 + 8 + row) & 0x7fff];
                for (int x = 0; x < 8; x++)
                {
                    int bit = h ? x : 7 - x;
                    int i = (p01 >> bit & 1) | (p01 >> (8 + bit) & 1) << 1 | (p23 >> bit & 1) << 2 | (p23 >> (8 + bit) & 1) << 3;
                    ushort c = i == 0 ? ppu.cgram[0] : ppu.cgram[pal * 16 + i];
                    px[(oy + y) * 16 + ox + x] = Rgba(c);
                }
            }
        }
        return px;
    }

    // ---------------------------------------------------------------- rooms

    private const int kShownRoom = 0x4e00;   // a free mod room id: the room shown is a copy of the game's, entered as the game enters rooms
    private static readonly Dictionary<int, int> s_entrances = new();   // the game's entrance -> the editor's copy into the room shown

    /// <summary>
    /// The editor's engine given a changed byte of one of the overworld's tables (an area's graphics, colours, sprites'
    /// graphics...), so the next drawing of the area shows it (the engine only draws for the editor).
    /// </summary>
    public static Task Patch(string table, int index, byte value) => Run(() => { PatchNow(table, index, value); return 0; });

    /// <summary>
    /// The game data in memory given to the engine: the tables it draws the overworld from (its maps and pieces, the
    /// areas' looks and music, the layout, the signs) take the editor's bytes - in place when the engine's copy is as long
    /// or longer (its own rows after them kept), else as a new array. Rooms, events, entrances and exits are not given:
    /// the editor draws them from its own models (a room from its shape and header, events from its lists), the API keeps
    /// the game's own room tables for itself, and the editor's engine has an entrance of its own after the game's (the
    /// one it shows rooms through).
    /// </summary>
    public static Task Sync(IReadOnlyList<string> names, byte[][] assets) => Run(() =>
    {
        Palette.Forget();   // (the tiles' types may have changed)
        for (int i = 0; i < assets.Length && i < Assets.kNumberOfAssets; i++)
        {
            if (!Followed(names[i])) continue;
            var now = Assets.g_asset_ptrs[i];
            int at = Assets.g_asset_offsets[i];
            if (now != null && Assets.g_asset_sizes[i] >= assets[i].Length)
            {
                if (!now.AsSpan(at, assets[i].Length).SequenceEqual(assets[i])) assets[i].CopyTo(now, at);
                if (names[i] == "kMap16ToMap8") Assets.g_asset_sizes[i] = (uint)assets[i].Length;   // (its length: how many tiles there are)
                continue;
            }
            Assets.g_asset_ptrs[i] = (byte[])assets[i].Clone();
            Assets.g_asset_offsets[i] = 0;
            Assets.g_asset_sizes[i] = (uint)assets[i].Length;
        }
        return 0;
    });

    private static bool Followed(string name) =>
        name is "kOverworld_Hibytes_Comp" or "kOverworld_Lobytes_Comp" or "kOverworldMapIsSmall" or "kOverworld_SignText"
            or "kOverworldAuxTileThemeIndexes" or "kOverworldBgPalettes" or "kOverworldSpriteGfx" or "kOverworldSpritePalettes" or "kOwMusicSets" or "kOwMusicSets2"
            or "kMap16ToMap8" or "kMap8DataToTileAttr"
        || name.StartsWith("kMap32ToMap16_");

    /// <summary>Several bytes given at once (one turn of the engine's thread).</summary>
    public static Task Patch(IReadOnlyList<(string Table, int Index, byte Value)> bytes) => Run(() =>
    {
        foreach (var (t, i, v) in bytes) PatchNow(t, i, v);
        return 0;
    });

    private static void PatchNow(string table, int index, byte value)
    {
        int idx = table switch
        {
            "kOverworldAuxTileThemeIndexes" => Assets.kOverworldAuxTileThemeIndexes_idx,
            "kOverworldBgPalettes" => Assets.kOverworldBgPalettes_idx,
            "kOverworldSpriteGfx" => Assets.kOverworldSpriteGfx_idx,
            "kOverworldSpritePalettes" => Assets.kOverworldSpritePalettes_idx,
            "kOwMusicSets" => Assets.kOwMusicSets_idx,
            "kOwMusicSets2" => Assets.kOwMusicSets2_idx,
            "kEntranceData_musicTrack" => Assets.kEntranceData_musicTrack_idx,
            "kOverworldMapIsSmall" => Assets.kOverworldMapIsSmall_idx,
            _ => -1,
        };
        if (idx >= 0) Assets.GetAssetPtr(idx)[Assets.GetAssetOffset(idx) + index] = value;
    }

    /// <summary>The game's loading of a room (the editor's header and shape when given), to its end: whether it got there.</summary>
    private static bool LoadRoom(int room, byte[] header, RoomShape shape, out bool layer2)
    {
        // (a room past the game's, made by the editor: its header and shape are all given; nothing of a game room kept)
        bool made = room >= MapCatalog.RoomCount;
        var d = Game.World.Rooms[made ? 0 : room].Original;
        if (made) { d.Sprites.Clear(); d.Secrets.Clear(); d.Chests.Clear(); d.Blocks.Clear(); d.Torches.Clear(); }
        if (header != null) Array.Copy(header, d.Header, Math.Min(header.Length, d.Header.Length));   // the editor's (changed) header
        if (shape != null) ShapeInto(d, shape);   // the editor's (changed) objects, doors, blocks, torches
        layer2 = (int)d.Background is 3 or 4 or 7;
        savegame_is_darkworld = (byte)(MapCatalog.IsDarkWorldRoom(room) ? 0x40 : 0);   // (the room's world: its pots' look)
        Game.World.Rooms[kShownRoom].Set(d);
        Game.World.Rooms[kShownRoom].ForgetState();
        // (the room entered like the game's test enters it: an entrance into it or its dungeon's - its set of tiles)
        int like = made ? (shape?.RockWalls == true ? (int)EntranceId.OldMansCaveUpper : -1)
            : Triforge.Modding.RoomArrival.EntranceLike(room);
        if (like < 0) like = (int)EntranceId.DesertPalaceMain;
        if (!s_entrances.TryGetValue(like, out int entrance))
            s_entrances[like] = entrance = (int)Game.World.Entrances.AddLike((EntranceId)like, kShownRoom);
        which_entrance = (byte)entrance;
        RoomStore.EntranceHi = entrance >> 8;
        link_auxiliary_state = 0;
        link_incapacitated_timer = 0;
        main_module_index = 6;
        submodule_index = 0;
        subsubmodule_index = 0;
        try
        {
            int f = 0;
            for (; f < 600; f++)
            {
                ZeldaRtl.RunFrame(0);
                if (main_module_index == 7 && submodule_index == 0) break;
            }
            for (int i = 0; i < 8; i++) ZeldaRtl.RunFrame(0);   // the last uploads of the room's tiles
        }
        catch (Exception e) when (e is IndexOutOfRangeException or ArgumentException)
        {
            // (the game's loading broke on the room: the room is refused; the next one loads from the start again)
            main_module_index = 0;
            return false;
        }
        return main_module_index == 7;
    }

    // The game's tables of a room's special pieces, one after the other in its memory (variables.h): what goes past
    // one's end lands in the next one, harmless only while that one is unused (the Swamp Palace's room 0x16 has five
    // stairs in a table of four: the room has no floor toggles).
    private static (string Name, int Start, int Size, Func<int> Used)[] Tables() => new (string, int, int, Func<int>)[]
    {
        ("star switches", 0x6A0, 8, () => dung_num_star_shaped_switches),
        ("staircases to another room", 0x6B0, 4, () => new[] { dung_num_inter_room_upnorth_stairs, dung_num_wall_upnorth_spiral_stairs,
            dung_num_wall_upnorth_spiral_stairs_2, dung_num_inter_room_upnorth_straight_stairs, dung_num_inter_room_upsouth_straight_stairs,
            dung_num_inter_room_southdown_stairs, dung_num_wall_downnorth_spiral_stairs, dung_num_wall_downnorth_spiral_stairs_2,
            dung_num_inter_room_downnorth_straight_stairs, dung_num_inter_room_downsouth_straight_stairs }.Max()),
        ("stairs between layers and water ladders", 0x6B8, 4, () => new[] { dung_num_inroom_upnorth_stairs, dung_num_inroom_southdown_stairs,
            dung_num_interpseudo_upnorth_stairs, dung_num_inroom_upnorth_stairs_water, dung_num_activated_water_ladders,
            dung_num_water_ladders, dung_some_stairs_unk4, dung_num_stairs_1 }.Max()),
        ("doors between layers", 0x6C0, 8, () => dung_num_toggle_floor),
        ("doors of the palace switch", 0x6D0, 8, () => dung_num_toggle_palace),
        ("stairs between layers (south)", 0x6EC, 10, () => new[] { dung_num_stairs_2, dung_num_stairs_wet, dung_num_inroom_upsouth_stairs_water }.Max()),
    };

    /// <summary>
    /// Why the game cannot load this room as the editor has it (two of its tables of special pieces - stairs, star
    /// switches, doors - overlapping in its memory), or null: the game loads it and counts them.
    /// </summary>
    public static Task<string> RoomTablesFull(int room, byte[] header, RoomShape shape) => Run(() =>
    {
        if (!LoadRoom(room, header, shape, out _))
            return "The game cannot load the room with this piece (its stairs, ladders and switches are counted in an order this one breaks): put it elsewhere, or another kind.";
        var used = Tables().Select(t => (t.Name, t.Start, t.Size, End: t.Start + t.Used())).ToList();   // (counts are x2: bytes)
        for (int i = 0; i < used.Count; i++)
        {
            var a = used[i];
            if (a.End <= a.Start + a.Size * 2) continue;
            bool clash = a.End > 0x700 || used.Skip(i + 1).Any(b => b.End > b.Start && b.Start < a.End);
            if (clash) return $"A room holds {a.Size} {a.Name} at most (the game's table of them): this one has {(a.End - a.Start) / 2}.";
        }
        return null;
    });

    /// <summary>
    /// A room (512 x 512) as the game draws it when Link enters: its two layers read from the tilemaps the game drew in
    /// its memory and the characters and colors it put in the video memory, in the order the screen shows them (layer 1
    /// low, layer 2 low, layer 1 high, layer 2 high; layer 2 only when the room's header shows it). Null if the game
    /// never got there.
    /// </summary>
    public static Task<MapPicture> Room(int room, byte[] header = null, RoomShape shape = null) => Run(() =>
    {
        bool there = LoadRoom(room, header, shape, out bool layer2);
        var pic = new Picture(512, 512);
        var ppu = ZeldaRtl.Env.ppu;
        var back = Rgba(ppu.cgram[0]);
        for (int i = 0; i < 512 * 512; i++) Put(pic, i, back);
        // the layers as the game shows them: its main screen in front; the other layer on the sub screen only (the floor
        // below a room's upper floor, seen through it: the Eastern Palace's big chest room) drawn behind it
        bool bg1Main = there ? (ppu.screenEnabled[0] & 1) != 0 : layer2, bg1Sub = there && !bg1Main && (ppu.screenEnabled[1] & 1) != 0;
        if (bg1Sub)
            for (int prio = 0; prio < 2; prio++) RoomLayer(pic, dung_bg1_offset, ppu.bgLayer[0].tileAdr, prio);
        for (int prio = 0; prio < 2; prio++)
        {
            RoomLayer(pic, dung_bg2_offset, ppu.bgLayer[1].tileAdr, prio);
            if (bg1Main) RoomLayer(pic, dung_bg1_offset, ppu.bgLayer[0].tileAdr, prio);
        }
        // each layer alone (see-through where it has nothing): the editor shows the one chosen bright, the other faded
        var main = new Picture(512, 512);
        var other = new Picture(512, 512);
        for (int prio = 0; prio < 2; prio++)
        {
            RoomLayer(main, dung_bg2_offset, ppu.bgLayer[1].tileAdr, prio);
            RoomLayer(other, dung_bg1_offset, ppu.bgLayer[0].tileAdr, prio);
        }
        // what each 8-pixel tile is to Link (walls, holes, water, stairs...): the main layer's table, then the other's
        var attributes = new byte[0x2000];
        for (int i = 0; i < 0x2000; i++) attributes[i] = dung_bg2_attr_table[i];
        // the room's blocks (each 16 x 16 piece drawn differently), as the editor's tile palette
        var seen = new Dictionary<string, int>();
        var sheet = new List<uint[]>();
        var ids = new List<int>();
        for (int by = 0; by < 32; by++)
            for (int bx = 0; bx < 32; bx++)
            {
                var px = new uint[256];
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        int s = ((by * 16 + y) * 512 + bx * 16 + x) * 4;
                        px[y * 16 + x] = 0xff000000u | (uint)pic.Bgra[s + 2] | (uint)pic.Bgra[s + 1] << 8 | (uint)pic.Bgra[s] << 16;
                    }
                string key = Convert.ToBase64String(System.Runtime.InteropServices.MemoryMarshal.AsBytes(px.AsSpan()).ToArray());
                if (seen.ContainsKey(key)) continue;
                seen[key] = sheet.Count;
                ids.Add(sheet.Count);
                sheet.Add(px);
            }
        return new MapPicture(pic, null, ids, sheet, there)
        {
            Main = main, Other = other, Attributes = attributes, Backdrop = back,
            OtherLayer = bg1Main ? RoomOtherLayer.InFront : bg1Sub ? RoomOtherLayer.Behind : RoomOtherLayer.Hidden,
        };
    });

    /// <summary>A room's shape (the Rooms tool's) into a definition of the API's.</summary>
    public static void ShapeInto(RoomDefinition d, RoomShape shape)
    {
        d.Floor1 = shape.FloorByte & 15;
        d.Floor2 = shape.FloorByte >> 4;
        d.Layout = (RoomLayout)(shape.LayoutByte >> 2);
        d.StartQuadrant = shape.LayoutByte & 3;
        for (int l = 0; l < 3; l++)
        {
            d.Objects[l].Clear(); d.Objects[l].AddRange(shape.Objects[l]);
            d.Doors[l].Clear(); d.Doors[l].AddRange(shape.Doors[l]);
        }
        d.Blocks.Clear();
        foreach (var t in shape.Blocks) d.Blocks.Add(new RoomBlock((t & 0x3fff) / 2 % 64, (t & 0x3fff) / 128, (t & 0x4000) != 0));
        d.Torches.Clear();
        foreach (var t in shape.Torches) d.Torches.Add(new RoomTorch((t & 0x3fff) / 2 % 64, (t & 0x3fff) / 128, (t & 0x8000) != 0, (t & 0x4000) != 0));
    }

    private static void RoomLayer(Picture pic, int ramOffset, int tileAdr, int prio)
    {
        var ppu = ZeldaRtl.Env.ppu;
        var vram = ppu.vram;
        var pieces=Triforge.Api.TileRegistry.Instance.PiecesOf(kShownRoom);
        int first=ramOffset==dung_bg1_offset?4096:0;
        for (int ty = 0; ty < 64; ty++)
            for (int tx = 0; tx < 64; tx++)
            {
                int o = ramOffset + (ty * 64 + tx) * 2;
                int w = g_ram[o] | g_ram[o + 1] << 8;
                if ((w >> 13 & 1) != prio) continue;
                // The PPU applies object looks after decoding VRAM. The editor reads VRAM
                // directly, so resolve the same winning object and flipped tile here too.
                if(pieces?.At(first+ty*64+tx,w) is {} art)
                {
                    var square=art.Square(w,0);
                    for(int i=0;i<64;i++)
                        if(square[i]!=0)Put(pic,(ty*8+i/8)*512+tx*8+i%8,Rgba(square[i]));
                    continue;
                }
                int ch = w & 0x3ff, pal = w >> 10 & 7;
                bool hf = (w & 0x4000) != 0, vf = (w & 0x8000) != 0;
                int baseAdr = (tileAdr + ch * 16) & 0x7fff;
                for (int y = 0; y < 8; y++)
                {
                    int sy = vf ? 7 - y : y;
                    int p01 = vram[(baseAdr + sy) & 0x7fff], p23 = vram[(baseAdr + 8 + sy) & 0x7fff];
                    for (int x = 0; x < 8; x++)
                    {
                        int bit = 7 - (hf ? 7 - x : x);
                        int c = (p01 >> bit & 1) | (p01 >> (8 + bit) & 1) << 1 | (p23 >> bit & 1) << 2 | (p23 >> (8 + bit) & 1) << 3;
                        if (c == 0) continue;
                        Put(pic, (ty * 8 + y) * 512 + tx * 8 + x, Rgba(ppu.cgram[pal * 16 + c]));
                    }
                }
            }
    }

    // ---------------------------------------------------------------- pixels

    private static uint Rgba(ushort c)
    {
        int r = c & 31, g = c >> 5 & 31, b = c >> 10 & 31;
        return 0xff000000u | (uint)(b << 3 | b >> 2) << 16 | (uint)(g << 3 | g >> 2) << 8 | (uint)(r << 3 | r >> 2);
    }

    /// <summary>One pixel (RGBA 0xAABBGGRR) into the picture's BGRA.</summary>
    private static void Put(Picture pic, int i, uint rgba)
    {
        int s = i * 4;
        pic.Bgra[s] = (byte)(rgba >> 16);
        pic.Bgra[s + 1] = (byte)(rgba >> 8);
        pic.Bgra[s + 2] = (byte)rgba;
        pic.Bgra[s + 3] = (byte)(rgba >> 24);
    }

    /// <summary>
    /// Tiles as an upper layer draws them over the lower one (RGBA 16 x 16, their colour 0 see-through), in the graphics
    /// and colours of a game area: as the game draws a map's upper layer (WorldBook).
    /// </summary>
    public static Task<Dictionary<int, uint[]>> UpperTiles(int area, IEnumerable<int> tiles)
    {
        var ids = tiles.Where(t => t is >= 0 and (< Triforge.Modding.BookMap.OwnBase or >= Triforge.Modding.BookMap.KeptBase)).Distinct().ToList();
        return Run(() => ids.ToDictionary(t => t, t => Game.Graphics.TilePixels((AreaId)(t >= Triforge.Modding.BookMap.KeptBase ? Triforge.Modding.BookMap.KeptLook(t) : area & 0x7f), Triforge.Modding.BookMap.GameTile(t), true)));
    }

    /// <summary>A tile put on a picture of its own see-through pixels (an upper layer's): what it does not cover left clear.</summary>
    public static void BlitClear(Picture pic, uint[] tile, int x0, int y0)
    {
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                Put(pic, (y0 + y) * pic.Width + x0 + x, tile == null || tile[y * 16 + x] >> 24 < 128 ? 0u : tile[y * 16 + x] | 0xff000000u);
    }

    public static void Blit(Picture pic, uint[] tile, int x0, int y0)
    {
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                Put(pic, (y0 + y) * pic.Width + x0 + x, tile[y * 16 + x] | 0xff000000u);
    }
}

/// <summary>The tilesets of a project's map as the editor draws them: each tile's picture (RGBA 16 x 16) and type by its number on
/// the map (a number no tileset has: null), and which numbers each tileset has (the map's main one first).</summary>
public sealed record OwnTileset(string Name, List<uint[]> Pictures, int[] Types)
{
    public List<(int Id, string Name, int First, int Count)> Parts { get; init; } = new();
}

/// <summary>
/// A map drawn: its picture, its map16 tiles (the overworld's; null for a room), the tiles of its palette (their
/// numbers and pictures, RGBA 16 x 16) and whether the game itself drew it (false: the editor's own drawing of the
/// tiles, when the game could not be taken there).
/// </summary>
public sealed record MapPicture(Picture Picture, int[,] Tiles, List<int> PaletteIds, List<uint[]> PaletteTiles, bool ByTheGame)
{
    /// <summary>Each map16 tile's picture in this area's graphics (the overworld's), to draw changes.</summary>
    public Dictionary<int, uint[]> TilePictures { get; init; } = new();
    /// <summary>The animated tiles' pictures at the game's 2nd and 3rd frames (the 1st: <see cref="TilePictures"/>).</summary>
    public Dictionary<int, uint[][]> AnimTiles { get; init; } = new();
    /// <summary>The game's paths, banks and water that no map of this look places, though its graphics draw them as others do.</summary>
    public Dictionary<int, uint[]> Lent { get; init; } = new();
    /// <summary>The graphics an area is drawn with (the overworld's: its look).</summary>
    public int Look { get; init; }
    /// <summary>The objects of the game's maps with these graphics (the overworld's).</summary>
    public List<MapObject> Objects { get; init; } = new();
    /// <summary>The single tiles under their headings (the overworld's).</summary>
    public List<TileSection> Sections { get; init; } = new();
    /// <summary>A palette taken from another area: the number each of its tiles has on the map (null: the map's own palette).</summary>
    public Dictionary<int, int> Taken { get; init; }
    /// <summary>A room's main layer alone (the game's BG2: its objects of layers 1 and 3), see-through where it has nothing.</summary>
    public Picture Main { get; init; }
    /// <summary>A room's other layer alone (the game's BG1: its objects of layer 2), see-through where it has nothing.</summary>
    public Picture Other { get; init; }
    /// <summary>How the game shows a room's other layer.</summary>
    public RoomOtherLayer OtherLayer { get; init; }
    /// <summary>A room's backdrop colour (RGBA 0xAABBGGRR).</summary>
    public uint Backdrop { get; init; }
    /// <summary>What each 8-pixel tile of a room is to Link (64 x 64 the main layer's, then 64 x 64 the other's).</summary>
    public byte[] Attributes { get; init; }
}

/// <summary>How the game shows a room's other layer (BG1): behind the main one (a floor below, seen through it), in front of it, or not at all.</summary>
public enum RoomOtherLayer { Hidden, Behind, InFront }
