using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// A GD Editor project's own maps, kept beside its zelda3_assets.dat in <see cref="FileName"/> (RPG Maker's map tree):
/// what kind of project it is (an empty game, or the real game made of events), its name, its folders, its maps -
/// each an outdoor map of any size counted in 16-pixel tiles (from one screen to 256 x 256), drawn with the graphics,
/// colours and music of a game area of its choice (its "tiles from"), its map16 tiles - and where Link starts. The
/// game reads it at the start (<see cref="Apply"/>): each map is a world of the game data's own (ModWorld, one area as
/// big as the map, the camera stopping at its edge, solid tiles past it), and a file loaded starts on the starting map.
/// A game data without it plays the original game.
/// </summary>
internal sealed class WorldBook
{
    /// <summary>The file beside the game data.</summary>
    public const string FileName = "zelda3_world.json";

    /// <summary>The smallest map: one screen (16 x 15 tiles: the camera's height is 14 tiles and a bit).</summary>
    public const int MinWidth = 16, MinHeight = 15;
    /// <summary>The biggest: a world of 8 x 8 cells of 32 tiles.</summary>
    public const int MaxSize = 256;

    public int Version { get; set; } = 1;
    /// <summary>Authoring preference only. Existing expanded tiles are retained when enabled.</summary>
    public bool VanillaTilesOnly { get; set; }
    /// <summary>Native graphics only, but allow new map16 combinations from original map8 squares.</summary>
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public bool CompleteNativeCorners { get; set; }
    /// <summary>What the project began as.</summary>
    public ProjectKind Kind { get; set; } = ProjectKind.Game;
    /// <summary>The project's name (its simple title screen shows it).</summary>
    public string Name { get; set; }
    public List<BookFolder> Folders { get; set; } = new();
    public List<BookMap> Maps { get; set; } = new();
    /// <summary>Where a game file starts: a map of the book (null: the game's own start).</summary>
    public BookStart Start { get; set; }
    /// <summary>The real game's story scenes made events of the project (GameScenes; the GD Editor does it at the project's first opening).</summary>
    public bool Scenes { get; set; }
    /// <summary>What the conversion made of them (1: the story; 2: the people's words and gifts too): a project of before gets the rest at its opening.</summary>
    public int ScenesLot { get; set; }
    /// <summary>The project's own tilesets (GD Editor 2, phase 6): pictures of 16 x 16 tiles in free colours, each with its type.</summary>
    public List<BookTileset> Tilesets { get; set; }
    /// <summary>The other game areas whose tiles the GD Editor's palette shows beside a game area's own, by area (the editor's own note, not read by the game).</summary>
    public Dictionary<int, List<int>> AreaPalettes { get; set; }
    /// <summary>The next ids: never given twice.</summary>
    public int NextMapId { get; set; } = 1;
    public int NextFolderId { get; set; } = 1;

    /// <summary>The game's own areas' upper layers (RPG Maker's upper layer: tiles drawn over Link), drawn by the engine.</summary>
    public List<BookUpper> AreaUppers { get; set; }
    /// <summary>Independent authored visual layers, above the two native tile planes.</summary>
    public List<BookLayerDefinition> NumberedLayers { get; set; }
    public List<BookAreaLayers> AreaLayers { get; set; }
    /// <summary>Native ground cells carrying another area's appearance; reference IDs only, no image data.</summary>
    public List<BookUpper> AreaLooks { get; set; }
    /// <summary>The tiles that, put in an upper layer, stop Link (the others: he passes under them, RPG Maker's star).</summary>
    public List<int> UpperSolid { get; set; }

    public bool IsEmpty => !VanillaTilesOnly && Maps.Count == 0 && Folders.Count == 0 && Start == null && Name == null && !Scenes && (AreaUppers == null || AreaUppers.Count == 0) && (AreaLooks == null || AreaLooks.Count == 0) && (AreaLayers == null || AreaLayers.Count == 0) && (NumberedLayers == null || NumberedLayers.Count == 0);

    /// <summary>A project of the launcher's, or one that has maps of its own: not a game data where only a preference or a few tiles were kept.</summary>
    [JsonIgnore] public bool IsProject => Name != null || Maps.Count > 0 || Folders.Count > 0 || Start != null || Scenes;

    /// <summary>A game area's upper layer (null when it has none).</summary>
    public BookUpper AreaUpper(int area) => AreaUppers?.FirstOrDefault(u => u.Area == area);
    /// <summary>A game area's tiles that keep another area's look (null when it has none).</summary>
    public BookUpper AreaLook(int area) => AreaLooks?.FirstOrDefault(u => u.Area == area);
    public BookAreaLayers AreaLayerStack(int area)=>AreaLayers?.FirstOrDefault(a=>a.Area==area);
    public static List<BookLayerDefinition> DefaultLayers()=>new()
    {
        new(){Id=3,Name="Structures / scenery",AboveActors=false},
        new(){Id=4,Name="Details",AboveActors=false},
        new(){Id=5,Name="Foreground",AboveActors=true}
    };
    public List<BookLayerDefinition> LayerDefinitions()=>NumberedLayers??DefaultLayers();

    private static readonly JsonSerializerOptions kJson = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() },
    };

    public string ToJson() => JsonSerializer.Serialize(this, kJson);
    public static WorldBook FromJson(string json) => JsonSerializer.Deserialize<WorldBook>(json, kJson) ?? new WorldBook();
    public WorldBook Clone() => FromJson(ToJson());

    /// <summary>The book beside a game data (an empty one when it has none).</summary>
    public static WorldBook Beside(string assetsFile)
    {
        string path = PathBeside(assetsFile);
        return path != null && File.Exists(path) ? FromJson(File.ReadAllText(path)) : new WorldBook();
    }

    public static string PathBeside(string assetsFile) =>
        string.IsNullOrEmpty(assetsFile) ? null : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(assetsFile)) ?? "", FileName);

    /// <summary>Written beside a game data (an empty book: the file taken away).</summary>
    public void WriteBeside(string assetsFile)
    {
        string path = PathBeside(assetsFile);
        if (IsEmpty) { if (File.Exists(path)) File.Delete(path); return; }
        File.WriteAllText(path + ".new", ToJson());
        File.Move(path + ".new", path, true);
    }

    public BookMap Map(int id) => Maps.FirstOrDefault(m => m.Id == id);
    public BookTileset Tileset(int id) => Tilesets?.FirstOrDefault(t => t.Id == id);

    /// <summary>A map's tilesets, each with the number its first tile has on the map: its main one (0), then those added beside it.</summary>
    public IEnumerable<(BookTileset Set, int First)> TilesetsOf(BookMap m)
    {
        if (m == null) yield break;
        if (m.Tileset > 0 && Tileset(m.Tileset) is { } main) yield return (main, 0);
        foreach (int id in m.MoreTilesets ?? new())
            if (id != m.Tileset && Tileset(id) is { First: int first } set) yield return (set, first);
    }

    /// <summary>The types of a map's own tiles, by their number on the map (null: it has no tileset).</summary>
    public int[] TypesOf(BookMap m)
    {
        var sets = TilesetsOf(m).ToList();
        if (sets.Count == 0 || sets.Count == 1 && sets[0].First == 0) return sets.Count == 0 ? null : sets[0].Set.Types;
        var all = new int[sets.Max(s => s.First + (s.Set.Types?.Length ?? 0))];
        foreach (var (set, first) in Enumerable.Reverse(sets)) set.Types?.CopyTo(all, first);   // (the main one last: its numbers are its own)
        return all;
    }

    /// <summary>A tileset given to a map: its main one when it has none, else put beside it. Put beside, its tiles get numbers no other
    /// tileset added this way has (nor had, where a map still uses them), the same on every map. False: there are none left.</summary>
    public bool AddTileset(BookMap m, int id)
    {
        if (Tileset(id) is not { } set || m == null) return false;
        if (m.Tileset == id || m.MoreTilesets?.Contains(id) == true) return true;
        if (m.Tileset == 0 && m.MoreTilesets == null && set.First == null && LastOwn(m) < 0) { m.Tileset = id; return true; }
        if ((Tileset(m.Tileset)?.Types?.Length ?? 0) > BookTileset.FirstAdded) return false;
        if (set.First == null)
        {
            int first = Math.Max(BookTileset.FirstAdded, (Tilesets ?? new()).Where(t => t.First != null).Select(t => t.First.Value + Room(t)).DefaultIfEmpty().Max());
            first = Math.Max(first, (Maps.Select(LastOwn).DefaultIfEmpty(-1).Max() + 1024) / 1024 * 1024);
            if (first + (set.Types?.Length ?? 0) > BookTileset.LastNumber) return false;
            set.First = first;
        }
        (m.MoreTilesets ??= new()).Add(id);
        return true;
    }

    // the highest number an own tile has on a map (-1: none)
    private static int LastOwn(BookMap m)
    {
        IEnumerable<int> all = BookUpper.Decode(m.Upper, m.Width * m.Height).Concat(m.Layers?.SelectMany(l => BookUpper.Decode(l.Tiles, l.Width * l.Height)) ?? Array.Empty<int>());
        if (m.Own != null) all = all.Concat(m.GetTiles());
        return all.Where(t => t is >= BookMap.OwnBase and < BookMap.KeptBase).Select(t => t - BookMap.OwnBase).DefaultIfEmpty(-1).Max();
    }

    private static int Room(BookTileset t) => (Math.Max(1, t.Types?.Length ?? 0) + 1023) / 1024 * 1024;

    /// <summary>How many tiles a tileset can have without taking the numbers of another.</summary>
    public int MostTiles(BookTileset t)
    {
        bool main = Maps.Any(m => m.Tileset == t.Id && m.MoreTilesets is { Count: > 0 });
        int most = main ? BookTileset.FirstAdded : BookTileset.LastNumber;
        if (t.First is int first)
            most = Math.Min(most, (Tilesets ?? new()).Where(o => o.First > first).Select(o => o.First.Value).DefaultIfEmpty(BookTileset.LastNumber).Min() - first);
        return most;
    }
    public BookFolder Folder(int id) => Folders.FirstOrDefault(f => f.Id == id);

    /// <summary>A new map in the book (its id never given before), all of one tile.</summary>
    public BookMap AddMap(string name, int folder, int width, int height, int look, int tile)
    {
        width = Math.Clamp(width, MinWidth, MaxSize);
        height = Math.Clamp(height, MinHeight, MaxSize);
        var m = new BookMap { Id = NextMapId++, Name = name, Folder = folder, Width = width, Height = height, Look = look };
        m.SetTiles(Enumerable.Repeat(tile, width * height).ToArray());
        Maps.Add(m);
        return m;
    }

    public BookFolder AddFolder(string name, int parent)
    {
        var f = new BookFolder { Id = NextFolderId++, Name = name, Parent = parent };
        Folders.Add(f);
        return f;
    }

    // ---------------------------------------------------------------- in the game

    private static readonly Dictionary<int, ModWorld> s_worlds = new();
    private static BookStart s_start;

    /// <summary>The world a map of the book is, once applied; null: none.</summary>
    public static ModWorld WorldOf(int map) => s_worlds.TryGetValue(map, out var w) ? w : null;

    /// <summary>The last tile (x, y) of a map of the book in the game (-1, -1: none).</summary>
    public static (int X, int Y) LastTile(int map) =>
        s_worlds.TryGetValue(map, out var w) ? (w.PixelWidth(0) / 16 - 1, w.PixelHeight(0) / 16 - 1) : (-1, -1);

    /// <summary>The map of the book a world is; -1: none.</summary>
    public static int MapOf(ModWorld w)
    {
        foreach (var (id, world) in s_worlds) if (world == w && w != null) return id;
        return -1;
    }

    /// <summary>
    /// The first map16 tile Link cannot walk on at all (its four squares walls): what lies past a map's edge, inside
    /// its last cell, never seen (the camera stops at the edge).
    /// </summary>
    public static int SolidTile()
    {
        int count = Game.World.Overworld.Map16Count;
        for (int t = 0; t < count; t++)
            if (Array.TrueForAll(Game.World.Overworld.Map16Behaviors(t), b => b == 1)) return t;
        return 0;
    }

    /// <summary>
    /// Read beside the game data played: each map made a world of the game data's own, the start given to the game.
    /// True when there is anything (the hooks then start).
    /// </summary>
    public static bool Apply(string assetsFile)
    {
        WorldBook book;
        try { book = Beside(assetsFile); }
        catch (Exception e) { Game.Log.Error("World", "The game data's maps could not be read: " + e.Message); return false; }
        NumberedMapLayers.Clear();
        if (book.IsEmpty) return false;
        int solid = SolidTile();
        string folder = Path.GetDirectoryName(Path.GetFullPath(assetsFile)) ?? "";
#if TRIFORGE_ENGINE
        var terrain = FieldTerrain.Read(folder);
#endif
        var sets = new Dictionary<int, (ModImage Image, int[] Types)>();
        foreach (var ts in book.Tilesets ?? new())
            try
            {
                if (ts.Surfaces != null) sets[ts.Id] = (SurfaceRecipe.Image(ts.Surfaces), ts.Types ?? Array.Empty<int>());
                else if (ts.Picture is { Length: > 0 } p && File.Exists(Path.Combine(folder, p)))
                    sets[ts.Id] = (BlendArt.Is(p) ? BlendArt.Image(File.ReadAllBytes(Path.Combine(folder, p))) : ModImage.Load(Path.Combine(folder, p), 16, 16), ts.Types ?? Array.Empty<int>());
                else Game.Log.Warning("World", $"Tileset {ts.Id} ({ts.Name}): its picture {ts.Picture} is not beside the game data. The maps show their ground in place of its tiles; in the GD Editor: Database, Tilesets, Re-import.");
            }
            catch (Exception e) { Game.Log.Error("World", $"Tileset {ts.Id} ({ts.Name}): " + e.Message); }
        foreach (var m in book.Maps)
        {
            try
            {
                s_worlds[m.Id] = m.Make(solid); s_maps[m.Id] = m;
                if (m.Looks != null) PutLooks(s_worlds[m.Id], m);
                var own = new OwnTiles();
                foreach (var (ts, first) in book.TilesetsOf(m))
                    if (sets.TryGetValue(ts.Id, out var drawn)) own.Add(first, drawn.Image, drawn.Types);
                if (m.Own != null) PutOwnTiles(s_worlds[m.Id], m, own);
                if (m.Upper != null)
                {
                    foreach (var (x, y, t) in UpperCells(m.Upper, m.Width, m.Height))
                        PutUpper(s_worlds[m.Id], x * 16, y * 16, t, m.Look, own, book.UpperSolid, false);
                }
#if TRIFORGE_ENGINE
                FieldTerrain.Attach(terrain,m,s_worlds[m.Id],own,book.UpperSolid);
#endif
                NumberedMapLayers.Register(s_worlds[m.Id],false,0,0,m.Width,m.Height,m.Look,m.Layers,book.LayerDefinitions(),own);
            }
            catch (Exception e) { Game.Log.Error("World", $"Map {m.Id} ({m.Name}): " + e.Message); }
        }
#if TRIFORGE_ENGINE
        try { OpenBorders.Load(book,MapEventRunner.Instance.Book,terrain); }
        catch (Exception e) { Game.Log.Error("World", "The maps' open borders: " + e.Message); }
#endif
        // Native ground keeps its real map16 IDs and behavior. Only its graphics/palette context changes.
        foreach (var u in book.AreaLooks ?? new())
            try
            {
                if (u.Area is < 0 or >= 128 || u.Size is not (32 or 64)) throw new InvalidDataException("Invalid native appearance area.");
                int a = u.Area;
                foreach (var (x, y, t) in UpperCells(u.Tiles, u.Size, u.Size))
                {
                    if (t < BookMap.KeptBase || BookMap.KeptLook(t) >= 128) throw new InvalidDataException("Invalid native appearance reference.");
                    Game.World.Tiles.SetLook(null, (a & 7) * 512 + x * 16, ((a & 0x3f) >> 3) * 512 + y * 16,
                        16, 16, (AreaId)BookMap.KeptLook(t), a >= 0x40);
                }
            }
            catch (Exception e) { Game.Log.Error("World", $"Area {u.Area:X2}'s source appearances: " + e.Message); }
        // the game's own areas' upper layers
        foreach (var u in book.AreaUppers ?? new())
            try
            {
                int a = u.Area & 0x7f, size = u.Size;
                foreach (var (x, y, t) in UpperCells(u.Tiles, size, size))
                    PutUpper(null, (a & 7) * 512 + x * 16, ((a & 0x3f) >> 3) * 512 + y * 16, t, a, null, book.UpperSolid, a >= 0x40);
            }
            catch (Exception e) { Game.Log.Error("World", $"Area {u.Area:X2}'s upper layer: " + e.Message); }
        foreach(var area in book.AreaLayers??new())
            try
            {
                int a=area.Area;
                if(a<0||a>=0x80||area.Size is not (32 or 64))continue;
                NumberedMapLayers.Register(null,a>=0x40,(a&7)*512,((a&0x3f)>>3)*512,area.Size,area.Size,a,area.Layers,book.LayerDefinitions(),null);
            }
            catch(Exception e){Game.Log.Error("World",$"Area {area.Area:X2} layers: {e.Message}");}
        if (book.Start is { Room: int sr } rs && RoomBook.IsMade(sr))
        {
            // a room made (a dungeon, a house, a cave): a starting point of its own, on the tile
            s_start = rs;
            Game.Story.FirstStart = Game.Story.AddStartingPoint(
                Game.World.Entrances.Add((RoomId)sr, rs.X, rs.Y, RoomBook.DungeonOf(sr)?.DungeonId, floor: RoomBook.FloorOf(sr)));
        }
        else if (book.Start is { Room: null } st && s_worlds.ContainsKey(st.Map))
        {
            s_start = st;
            Game.Story.NewFile.StartOutdoors(s_worlds[st.Map], 0, st.X, st.Y);
        }
        // the real game begun elsewhere than in Link's bed: the first house he walks into does not put him to bed, his own still does
        if (s_start != null)
            Game.Story.SetRule(StoryRule.Intro, () => Game.Story.OriginalRuleHolds(StoryRule.Intro) && !(Game.World.Room is { } r && (int)r != 0x104));
        if (book.Kind == ProjectKind.Empty)
        {
            // an empty game: no story, no rain of its beginning, Link never put in his bed as he enters a room
            Game.Story.SetRule(StoryRule.Rain, () => false);
            Game.Story.SetRule(StoryRule.Intro, () => false);
        }
        Game.Log.Write("World", $"{book.Maps.Count} map(s) of the game data's own, start {(s_start != null ? $"{(s_start.Room is int r ? $"room {r:X}" : $"map {s_start.Map}")} at {s_start.X},{s_start.Y}" : "the game's")}");
        return true;
    }

    /// <summary>A map's own tiles drawn into its world (free colours, over its ground) with their types.</summary>
    private static void PutOwnTiles(ModWorld world, BookMap m, OwnTiles own)
    {
        var tiles = m.GetTiles();
        for (int y = 0; y < m.Height; y++)
            for (int x = 0; x < m.Width; x++)
                if (own.Find(tiles[y * m.Width + x], out var image, out int frame, out int type))
                    Game.World.Tiles.SetPicture(world, x * 16, y * 16, image, frame, TileLayer.Ground, (TileBehavior)type);
    }

    /// <summary>The cells of an upper layer that hold a tile: (column, row, tile).</summary>
    public static IEnumerable<(int X, int Y, int Tile)> UpperCells(string upper, int width, int height)
    {
        var t = BookUpper.Decode(upper, width * height);
        for (int i = 0; i < t.Length; i++)
            if (t[i] >= 0) yield return (i % width, i / width, t[i]);
    }

    private static readonly Dictionary<(int Look, int Tile), ModImage> s_upperPictures = new();

    // one tile of an upper layer drawn over Link at world pixel (x, y) (the game's tile in the look's graphics, a tileset's own)
    private static void PutUpper(ModWorld world, int x, int y, int tile, int look, OwnTiles own, List<int> solid, bool dark)
    {
        ModImage pic;
        int frame = 0, number = tile;
        if (tile >= BookMap.KeptBase) (look, tile) = (BookMap.KeptLook(tile), BookMap.GameTile(tile));
        if (tile >= BookMap.OwnBase)
        {
            if (own == null || !own.Find(tile, out pic, out frame, out _)) return;
        }
        else if (!s_upperPictures.TryGetValue((look & 0x7f, tile), out pic))
            s_upperPictures[(look & 0x7f, tile)] = pic = new ModImage(16, 16, Game.Graphics.TilePixels((AreaId)(look & 0x7f), tile, true));
        Game.World.Tiles.SetPicture(world, x, y, pic, frame, TileLayer.Top, solid != null && solid.Contains(number) ? TileBehavior.Solid : null, dark);
    }

    // The tiles taken from other areas: each as its own area shows it.
    private static void PutLooks(ModWorld world, BookMap m)
    {
        var tiles = m.GetTiles();
        for (int i = 0; i < tiles.Length; i++)
            if (tiles[i] >= BookMap.KeptBase)
                Game.World.Tiles.SetLook(world, i % m.Width * 16, i / m.Width * 16, 16, 16, (AreaId)BookMap.KeptLook(tiles[i]));
    }

    private static readonly Dictionary<int, BookMap> s_maps = new();
    internal static BookMap StampField(int id) => s_maps.GetValueOrDefault(id);
    private static string s_in;
    private static bool s_fell;

    /// <summary>
    /// After a game frame: Link come onto a map of the book, its music played (when it has its own) and its weather
    /// set; out of it, the weather it brought taken away.
    /// </summary>
    public static void AfterFrame()
    {
        NumberedMapLayers.Draw();
#if TRIFORGE_ENGINE
        if(s_maps.Count==0 && !RoomBook.HasEffects)return;
        if(RoomRelief.Any && RoomRelief.Shown)
            RoomRelief.Frame(Game.Memory.dungeon_room_index);
#else
        if (s_maps.Count == 0) return;
#endif
#if TRIFORGE_ENGINE
        RegionScroll.Camera();
        FieldTerrain.Draw();
#endif
        string now = MapEventRunner.MapNow();
        if (now == s_in || now == null || !Game.World.IsPlaying) return;
        s_in = now;
        BookMap m = now.StartsWith("map:") && s_maps.TryGetValue(Convert.ToInt32(now[4..], 16), out var mm) ? mm : null;
#if TRIFORGE_ENGINE
        if(now.StartsWith("room:"))
        {
            int room=Convert.ToInt32(now[5..],16);
            FieldAtmosphere.Use(RoomBook.EffectAt(room));
            RoomBook.PlayTheme(room);
        }
        else FieldAtmosphere.Use(m?.Overlay);
#endif
        if (m != null && m.Music > 0) Game.Sound.PlayMusic((MusicTrack)m.Music);
        if (m != null && m.Weather != 0)
        {
            Game.Graphics.Sky.SetFall(m.Weather == 1 ? Precipitation.Rain : Precipitation.Snow, 0.5f);
            s_fell = true;
        }
        else if (s_fell) { Game.Graphics.Sky.SetFall(Precipitation.None, 0.5f); s_fell = false; }
    }
}

/// <summary>What a project began as.</summary>
internal enum ProjectKind
{
    /// <summary>The real game (its maps the game's, its scenes events).</summary>
    Game,
    /// <summary>An empty game: one field, no story.</summary>
    Empty,
}

/// <summary>A folder of the map tree.</summary>
internal sealed class BookFolder
{
    public int Id { get; set; }
    public string Name { get; set; }
    /// <summary>The folder it is in (0: the top).</summary>
    public int Parent { get; set; }
}

/// <summary>Where a game file starts: a tile of a map of the book.</summary>
internal sealed class BookStart
{
    public int Map { get; set; }
    /// <summary>A room made instead of a map (its id in the room book; <see cref="Map"/> is then 0).</summary>
    public int? Room { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
}

/// <summary>An outdoor map of the project: its size in 16-pixel tiles, the game area it takes its look from, its tiles.</summary>
/// <summary>A tileset of the project's: a PNG of 16 x 16 tiles (row after row) beside the game data, each tile's type (a game's tile attribute).</summary>
internal sealed class BookTileset
{
    public int Id { get; set; }
    public string Name { get; set; }
    /// <summary>Its picture beside the game data ("zelda3_tilesets/1.png"; a painted map's: "zelda3_tilesets/blend-2-1.tfblend", <see cref="BlendArt"/>).</summary>
    public string Picture { get; set; }
    /// <summary>Locally reconstructed surface tiles, in map tile order. Never saved as pictures.</summary>
    public List<SurfaceRecipe> Surfaces { get; set; }
    /// <summary>Each tile's type (0 ground, 1 wall, 8 deep water...: the game's attributes), in the picture's order.</summary>
    public int[] Types { get; set; }
    /// <summary>The number its first tile has on a map that has it beside its main tileset (<see cref="BookMap.MoreTilesets"/>); null: on none yet.</summary>
    public int? First { get; set; }
    /// <summary>A painted map's sheet: the tileset the map had before, whose tiles are its first ones (<see cref="FromCount"/>), as they were then. Null: none.</summary>
    public int? From { get; set; }
    public int? FromCount { get; set; }

    /// <summary>The numbers of the tilesets added beside a map's main one begin here (a painted map's sheet stays below), and end before <see cref="LastNumber"/>.</summary>
    public const int FirstAdded = 16384, LastNumber = 0xfffe;

    public const string Folder = "zelda3_tilesets";
    public static string PictureOf(int id) => $"{Folder}/{id}.png";
    /// <summary>Its picture taken again (the n-th one): a name of its own, for Undo to find each.</summary>
    public static string PictureOf(int id, int n) => $"{Folder}/{id}-{n}.png";
    /// <summary>What the painting tools blended for a map, kept without the game's pictures.</summary>
    public static string BlendOf(int map, int id) => $"{Folder}/blend-{map}-{id}{BlendArt.Extension}";
}

/// <summary>A map's own tiles in the game: the pictures and types of all its tilesets, by the number a tile has on the map.</summary>
internal sealed class OwnTiles
{
    private readonly List<(int First, ModImage Image, int[] Types)> _sets = new();

    public void Add(int first, ModImage image, int[] types) => _sets.Add((first, image, types));

    /// <summary>The picture and type of a map's tile (<see cref="BookMap.OwnBase"/> + its number); false: not one of its tilesets'.</summary>
    public bool Find(int tile, out ModImage image, out int frame, out int type)
    {
        int n = tile - BookMap.OwnBase;
        foreach (var (first, picture, types) in _sets)
            if (n >= first && n - first < picture.FrameCount)
            {
                (image, frame, type) = (picture, n - first, n - first < types.Length ? types[n - first] : 0);
                return true;
            }
        (image, frame, type) = (null, 0, 0);
        return false;
    }

    public bool Has(int tile) => Find(tile, out _, out _, out _);

    /// <summary>A tile's type; null: not a tile of these, or its tileset says nothing of it.</summary>
    public int? TypeOf(int tile)
    {
        int n = tile - BookMap.OwnBase;
        foreach (var (first, picture, types) in _sets)
            if (n >= first && n - first < picture.FrameCount) return n - first < types.Length ? types[n - first] : null;
        return null;
    }
}

/// <summary>A game area's upper layer: its tiles drawn over Link (RPG Maker's upper layer).</summary>
internal sealed class BookUpper
{
    /// <summary>The area (0x00-0xBF; a large one: its first).</summary>
    public int Area { get; set; }
    /// <summary>Its side in tiles (32, or 64 for a large area).</summary>
    public int Size { get; set; } = 32;
    /// <summary>Its tiles, row after row (<see cref="Encode"/>).</summary>
    public string Tiles { get; set; }

    /// <summary>Tiles (-1: none) as little-endian 32-bit words of tile + 1, base 64; null when there is none at all.</summary>
    public static string Encode(int[] tiles)
    {
        if (tiles.All(t => t < 0)) return null;
        var b = new byte[tiles.Length * 4];
        for (int i = 0; i < tiles.Length; i++) BitConverter.TryWriteBytes(b.AsSpan(i * 4), tiles[i] + 1);
        return Convert.ToBase64String(b);
    }

    /// <summary>The tiles of <see cref="Encode"/>'s coding (-1: none), <paramref name="count"/> of them.</summary>
    public static int[] Decode(string coded, int count)
    {
        var t = new int[count];
        Array.Fill(t, -1);
        if (string.IsNullOrEmpty(coded)) return t;
        var b = Convert.FromBase64String(coded);
        for (int i = 0; i < count && i * 4 + 3 < b.Length; i++) t[i] = BitConverter.ToInt32(b, i * 4) - 1;
        return t;
    }
}

internal sealed class BookMap
{
#if TRIFORGE_ENGINE
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public RegionAddress Region {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public FieldOverlay Overlay {get;set;}
#endif
    public int Id { get; set; }
    public string Name { get; set; }
    /// <summary>The folder it is in (0: the top).</summary>
    public int Folder { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    /// <summary>The game area whose graphics, colours and music it has ("tiles from").</summary>
    public int Look { get; set; }
    /// <summary>Its music (a MusicTrack; 0: the music of the area it takes its look from).</summary>
    public int Music { get; set; }
    /// <summary>What falls from its sky (0 none, 1 rain, 2 snow).</summary>
    public int Weather { get; set; }
    /// <summary>Its map16 tiles, row after row (Width x Height little-endian words, base 64).</summary>
    public string Tiles { get; set; }
    /// <summary>The project's tileset its own tiles are of (0: none).</summary>
    public int Tileset { get; set; }
    /// <summary>The tilesets added beside it (their tiles' numbers: <see cref="BookTileset.First"/> on), null: none.</summary>
    public List<int> MoreTilesets { get; set; }
    /// <summary>The other game areas whose tiles the GD Editor's palette shows for it (the editor's own note), null: none.</summary>
    public List<int> MoreAreas { get; set; }
    /// <summary>Its own tiles over the game's (Width x Height little-endian words, base 64: 0 none, n the tileset's tile n - 1).</summary>
    public string Own { get; set; }

    /// <summary>The game's tiles that keep the picture another area gives them (Width x Height bytes, base 64: 0 as the map's own
    /// look shows them, n as area n - 1 does), null: none.</summary>
    public string Looks { get; set; }

    /// <summary>Its upper layer (RPG Maker's: drawn over Link; <see cref="BookUpper"/>'s coding), null: none.</summary>
    public string Upper { get; set; }
    public List<BookLayerTiles> Layers { get; set; }

    /// <summary>What its bushes, grass and rocks hide, by tile (null: nothing).</summary>
    public List<OverworldSecret> Secrets { get; set; }

    /// <summary>A tile of the editor's: an own tile is <see cref="OwnBase"/> + its number in the map's tileset.</summary>
    public const int OwnBase = 0x10000;

    /// <summary>A tile of the editor's: a game tile that keeps an area's picture is <see cref="Keep"/> of them, from here on.</summary>
    public const int KeptBase = 0x1000000;
    /// <summary>A game tile as an area shows it, on a map of another look.</summary>
    public static int Keep(int area, int tile) => KeptBase | (area & 0x7f) << 16 | tile & 0xffff;
    /// <summary>The area a kept tile has its picture from.</summary>
    public static int KeptLook(int tile) => tile >> 16 & 0x7f;
    /// <summary>The game's number of a tile, a kept one's too.</summary>
    public static int GameTile(int tile) => tile >= KeptBase ? tile & 0xffff : tile;

    /// <summary>Its size in 512-pixel cells.</summary>
    [JsonIgnore] public int CellsWide => (Width + 31) / 32;
    [JsonIgnore] public int CellsHigh => (Height + 31) / 32;

    public int[] GetTiles()
    {
        var t = new int[Width * Height];
        if (Tiles == "area")
        {
            // the look's own game map, over and over (a map begun as a copy of a game area)
            var a = Game.World.Overworld.GameAreaMap((AreaId)(Look & 0x7f));
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++) t[y * Width + x] = a[y % a.GetLength(0), x % a.GetLength(1)];
            return t;
        }
        var b = string.IsNullOrEmpty(Tiles) ? Array.Empty<byte>() : Convert.FromBase64String(Tiles);
        if (b.Length == 0) Array.Fill(t, GroundOf(Look));
        for (int i = 0; i < t.Length && i * 2 + 1 < b.Length; i++) t[i] = b[i * 2] | b[i * 2 + 1] << 8;
        var o = string.IsNullOrEmpty(Own) ? Array.Empty<byte>() : Convert.FromBase64String(Own);
        for (int i = 0; i < t.Length && i * 2 + 1 < o.Length; i++) if ((o[i * 2] | o[i * 2 + 1] << 8) is int n && n > 0) t[i] = OwnBase + n - 1;
        var l = string.IsNullOrEmpty(Looks) ? Array.Empty<byte>() : Convert.FromBase64String(Looks);
        for (int i = 0; i < t.Length && i < l.Length; i++) if (l[i] is > 0 and <= 0x80 && t[i] < OwnBase) t[i] = Keep(l[i] - 1, t[i]);
        return t;
    }

    public void SetTiles(int[] tiles)
    {
        var b = new byte[Width * Height * 2];
        var o = new byte[Width * Height * 2];
        var l = new byte[Width * Height];
        bool own = false, kept = false;
        for (int i = 0; i < Width * Height && i < tiles.Length; i++)
        {
            if (tiles[i] >= KeptBase) { l[i] = (byte)(KeptLook(tiles[i]) + 1); kept = true; }
            else if (tiles[i] >= OwnBase) { int n = tiles[i] - OwnBase + 1; o[i * 2] = (byte)n; o[i * 2 + 1] = (byte)(n >> 8); own = true; continue; }   // (the game's tile under it: none, the map's ground at play)
            b[i * 2] = (byte)tiles[i]; b[i * 2 + 1] = (byte)(tiles[i] >> 8);
        }
        Tiles = Convert.ToBase64String(b);
        Own = own ? Convert.ToBase64String(o) : null;
        Looks = kept ? Convert.ToBase64String(l) : null;
    }

    /// <summary>The tile a game area has most of (its ground: the grass of a field): what a new map is filled with.</summary>
    public static int GroundOf(int area)
    {
        var counts = new Dictionary<int, int>();
        foreach (int t in Game.World.Overworld.GameAreaMap((AreaId)(area & 0x7f))) counts[t] = counts.GetValueOrDefault(t) + 1;
        return counts.Count == 0 ? 0 : counts.MaxBy(p => p.Value).Key;
    }

    /// <summary>The map as a world of the game data's own: one area of its cells, its tiles, solid past its edge.</summary>
    public ModWorld Make(int solid)
    {
        var w = Game.World.ModWorlds.CreateForData("m" + Id, string.IsNullOrWhiteSpace(Name) ? "Map" : Name);
        w.IsOutdoors = true;
        int cw = CellsWide, ch = CellsHigh;
        w.SetSize(cw, ch);
        if (cw > 1 || ch > 1) w.SetArea(0, cw, ch);
        w.SetLookFrom(0, (AreaId)(Look & 0x7f));
        w.SetTileSize(0, Width, Height);
        var tiles = GetTiles();
        int ground = Own != null ? GroundOf(Look) : 0;
        for (int y = 0; y < ch * 32; y++)
            for (int x = 0; x < cw * 32; x++)
                w.SetTile(0, x, y, x < Width && y < Height ? (GameTile(tiles[y * Width + x]) is var t && t >= OwnBase ? ground : t) : solid);
        foreach (var s in Secrets ?? new())
            if (s.X >= 0 && s.Y >= 0 && s.X < Width && s.Y < Height) w.AddSecret(0, s.X, s.Y, s.What);
        return w;
    }
}
