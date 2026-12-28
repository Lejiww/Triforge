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
    /// <summary>The next ids: never given twice.</summary>
    public int NextMapId { get; set; } = 1;
    public int NextFolderId { get; set; } = 1;

    /// <summary>The game's own areas' upper layers (RPG Maker's upper layer: tiles drawn over Link), drawn by the engine.</summary>
    public List<BookUpper> AreaUppers { get; set; }
    /// <summary>The tiles that, put in an upper layer, stop Link (the others: he passes under them, RPG Maker's star).</summary>
    public List<int> UpperSolid { get; set; }

    public bool IsEmpty => Maps.Count == 0 && Folders.Count == 0 && Start == null && Name == null && !Scenes && (AreaUppers == null || AreaUppers.Count == 0);

    /// <summary>A game area's upper layer (null when it has none).</summary>
    public BookUpper AreaUpper(int area) => AreaUppers?.FirstOrDefault(u => u.Area == area);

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
        if (book.IsEmpty) return false;
        int solid = SolidTile();
        string folder = Path.GetDirectoryName(Path.GetFullPath(assetsFile)) ?? "";
        var sets = new Dictionary<int, (ModImage Image, int[] Types)>();
        foreach (var ts in book.Tilesets ?? new())
            try
            {
                if (ts.Surfaces != null) sets[ts.Id] = (SurfaceRecipe.Image(ts.Surfaces), ts.Types ?? Array.Empty<int>());
                else if (ts.Picture is { Length: > 0 } p && File.Exists(Path.Combine(folder, p)))
                    sets[ts.Id] = (ModImage.Load(Path.Combine(folder, p), 16, 16), ts.Types ?? Array.Empty<int>());
            }
            catch (Exception e) { Game.Log.Error("World", $"Tileset {ts.Id} ({ts.Name}): " + e.Message); }
        foreach (var m in book.Maps)
        {
            try
            {
                s_worlds[m.Id] = m.Make(solid); s_maps[m.Id] = m;
                if (m.Own != null && sets.TryGetValue(m.Tileset, out var set)) PutOwnTiles(s_worlds[m.Id], m, set.Image, set.Types);
                if (m.Upper != null)
                {
                    var own = sets.TryGetValue(m.Tileset, out var os) ? os.Image : null;
                    foreach (var (x, y, t) in UpperCells(m.Upper, m.Width, m.Height))
                        PutUpper(s_worlds[m.Id], x * 16, y * 16, t, m.Look, own, book.UpperSolid, false);
                }
            }
            catch (Exception e) { Game.Log.Error("World", $"Map {m.Id} ({m.Name}): " + e.Message); }
        }
        // the game's own areas' upper layers
        foreach (var u in book.AreaUppers ?? new())
            try
            {
                int a = u.Area & 0x7f, size = u.Size;
                foreach (var (x, y, t) in UpperCells(u.Tiles, size, size))
                    PutUpper(null, (a & 7) * 512 + x * 16, ((a & 0x3f) >> 3) * 512 + y * 16, t, a, null, book.UpperSolid, a >= 0x40);
            }
            catch (Exception e) { Game.Log.Error("World", $"Area {u.Area:X2}'s upper layer: " + e.Message); }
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
    private static void PutOwnTiles(ModWorld world, BookMap m, ModImage image, int[] types)
    {
        var tiles = m.GetTiles();
        int count = image.FrameCount;
        for (int y = 0; y < m.Height; y++)
            for (int x = 0; x < m.Width; x++)
                if (tiles[y * m.Width + x] - BookMap.OwnBase is int n && n >= 0 && n < count)
                    Game.World.Tiles.SetPicture(world, x * 16, y * 16, image, n, TileLayer.Ground, (TileBehavior)(n < types.Length ? types[n] : 0));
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
    private static void PutUpper(ModWorld world, int x, int y, int tile, int look, ModImage own, List<int> solid, bool dark)
    {
        ModImage pic;
        int frame = 0;
        if (tile >= BookMap.OwnBase)
        {
            if (own == null || tile - BookMap.OwnBase >= own.FrameCount) return;
            pic = own; frame = tile - BookMap.OwnBase;
        }
        else if (!s_upperPictures.TryGetValue((look & 0x7f, tile), out pic))
            s_upperPictures[(look & 0x7f, tile)] = pic = new ModImage(16, 16, Game.Graphics.TilePixels((AreaId)(look & 0x7f), tile, true));
        Game.World.Tiles.SetPicture(world, x, y, pic, frame, TileLayer.Top, solid != null && solid.Contains(tile) ? TileBehavior.Solid : null, dark);
    }

    private static readonly Dictionary<int, BookMap> s_maps = new();
    private static string s_in;
    private static bool s_fell;

    /// <summary>
    /// After a game frame: Link come onto a map of the book, its music played (when it has its own) and its weather
    /// set; out of it, the weather it brought taken away.
    /// </summary>
    public static void AfterFrame()
    {
        if (s_maps.Count == 0) return;
        string now = MapEventRunner.MapNow();
        if (now == s_in || now == null || !Game.World.IsPlaying) return;
        s_in = now;
        BookMap m = now.StartsWith("map:") && s_maps.TryGetValue(Convert.ToInt32(now[4..], 16), out var mm) ? mm : null;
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
    /// <summary>Its picture beside the game data ("zelda3_tilesets/1.png").</summary>
    public string Picture { get; set; }
    /// <summary>Locally reconstructed surface tiles, in map tile order. Never saved as pictures.</summary>
    public List<SurfaceRecipe> Surfaces { get; set; }
    /// <summary>Each tile's type (0 ground, 1 wall, 8 deep water...: the game's attributes), in the picture's order.</summary>
    public int[] Types { get; set; }

    public const string Folder = "zelda3_tilesets";
    public static string PictureOf(int id) => $"{Folder}/{id}.png";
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
    /// <summary>Its own tiles over the game's (Width x Height little-endian words, base 64: 0 none, n the tileset's tile n - 1).</summary>
    public string Own { get; set; }

    /// <summary>Its upper layer (RPG Maker's: drawn over Link; <see cref="BookUpper"/>'s coding), null: none.</summary>
    public string Upper { get; set; }

    /// <summary>A tile of the editor's: an own tile is <see cref="OwnBase"/> + its number in the map's tileset.</summary>
    public const int OwnBase = 0x10000;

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
        return t;
    }

    public void SetTiles(int[] tiles)
    {
        var b = new byte[Width * Height * 2];
        var o = new byte[Width * Height * 2];
        bool own = false;
        for (int i = 0; i < Width * Height && i < tiles.Length; i++)
        {
            if (tiles[i] >= OwnBase) { int n = tiles[i] - OwnBase + 1; o[i * 2] = (byte)n; o[i * 2 + 1] = (byte)(n >> 8); own = true; continue; }   // (the game's tile under it: none, the map's ground at play)
            b[i * 2] = (byte)tiles[i]; b[i * 2 + 1] = (byte)(tiles[i] >> 8);
        }
        Tiles = Convert.ToBase64String(b);
        Own = own ? Convert.ToBase64String(o) : null;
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
                w.SetTile(0, x, y, x < Width && y < Height ? (tiles[y * Width + x] is var t && t >= OwnBase ? ground : t) : solid);
        return w;
    }
}
