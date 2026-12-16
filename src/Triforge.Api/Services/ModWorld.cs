using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// A new overworld made by a mod, on the game's grid of 512-pixel cells (cell = area index: x + y * 8):
/// - its own layout: its size (1 to 8 cells across and down; Link cannot walk out of it, except where its edge is
///   joined to another world, see <see cref="JoinEdge"/>, so worlds join into lands of any size) and its areas,
///   rectangles of any number of cells (1 x 1, 2 x 2 like the game's, 1 x 2, 3 x 3, 8 x 8...) where it likes
///   (<see cref="SetArea"/>); default: the Light World's;
/// - its own map in every cell (each cell starts from any game cell's map, then the mod's map16 tiles), and new tiles
///   of any picture (<see cref="SetPicture"/>);
/// - the look and music of any game area per area, and its own colors over them (<see cref="SetColor"/>);
/// - its own doors into rooms, its own map screen (X), its sprites (the game's and the mod's, <see cref="AddSprite(WorldCell, int, int, ModSpriteType)"/>),
///   secrets under bushes and rocks (<see cref="AddSecret"/>), music and biome per area (<see cref="SetMusic"/>,
///   <see cref="SetBiome"/>), flute spots, a mirror's other side and whirlpools (<see cref="AddFluteSpot"/>,
///   <see cref="MirrorSide"/>, <see cref="AddWhirlpool"/>).
/// Link gets in and out through warps (<see cref="AddWarp"/>, <see cref="ModWorldRegistry.AddWarp"/>,
/// <see cref="ModWorldRegistry.Warp(ModWorld, WorldCell, int, int)"/>) and joined edges.
/// </summary>
public sealed class ModWorld
{
    /// <summary>Name of the world inside its mod (letters, digits, '_'); full id "ModId.Id".</summary>
    public string Id { get; }
    /// <summary>The mod it is of.</summary>
    public Mod Mod { get; }
    /// <summary>Its full id: "Mod.Id".</summary>
    public string FullId => Mod == null ? "data." + Id : $"{Mod.Id}.{Id}";

    /// <summary>1, 2...: the world's number (its doors are kept under area + Number * 0x100).</summary>
    public int Number { get; }

    /// <summary>
    /// The world stands for a place of the game's overworld (a garden behind a gate, a hidden valley):
    /// X there opens the game's own map of the world (the Dark World's with <paramref name="darkWorld"/>) with Link
    /// shown at world point (<paramref name="x"/>, <paramref name="y"/>) (it may be past the world's edges, in the map's border woods), instead of the world's own
    /// map screen. Pictures drawn into that map (Game.World.Map.SetPicture) show the place.
    /// </summary>
    public void ShowGameMap(int x, int y, bool darkWorld = false) => GameMapAt = (x, y, darkWorld);

    /// <summary>Back to the world's own map screen.</summary>
    public void ShowOwnMap() => GameMapAt = null;

    internal (int x, int y, bool dark)? GameMapAt;

    /// <summary>The name its map screen shows (default: its id).</summary>
    public string Name { get; set; }

    /// <summary>The world lies under the open sky (a garden, a village's alley): the mods that make time and weather pass
    /// show their night, weather and seasons there as over the game's own world. False (the default): like a room.</summary>
    public bool IsOutdoors { get; set; }

    /// <summary>A picture of the whole world for its map screen (any size: it stands for Width x Height cells); null: a plan of its areas.</summary>
    public ModImage MapPicture { get; set; }

    internal readonly int[] MapFrom = new int[64], LookFrom = new int[64];
    internal readonly Dictionary<int, ushort>[] Tiles = new Dictionary<int, ushort>[64];
    internal readonly List<Warp> Warps = new();
    internal readonly List<(int X, int Y, byte Type)>[] Sprites = new List<(int X, int Y, byte Type)>[64];   // by head cell
    internal readonly byte[] Head = new byte[64];
    internal readonly byte[] AreaW = new byte[64], AreaH = new byte[64];   // by head cell: the area's size in cells
    internal readonly int[] PixelW = new int[64], PixelH = new int[64];   // by head cell: its size in pixels when less (a map of the game data's own), 0: its cells'
    internal readonly Dictionary<int, Dictionary<int, ushort>> Colors = new();   // area (-1: all) -> CGRAM index -> BGR555
    internal readonly Dictionary<(int area, Facing side), (ModWorld to, int area)> Joins = new();
    internal readonly HashSet<int> Visited = new();
    internal readonly Dictionary<(int Head, int X, int Y), SecretKind> Secrets = new();   // by area (its top left cell) and tile
    internal readonly Dictionary<int, MusicTrack> Music = new();   // by area (its top left cell)
    private readonly Dictionary<(int area, int x, int y), int> _exits = new();

    /// <summary>Size in cells (1-8 across, 1-8 down; the Light World's: 8 x 8).</summary>
    public int Width { get; private set; } = 8;
    /// <summary>Its height, in areas.</summary>
    public int Height { get; private set; } = 8;

    internal ModWorld(Mod mod, string id, int number)
    {
        Mod = mod;
        Id = id;
        Name = id;
        Number = number;
        var heads = GameData.Instance.Tables.Get<byte>("kOverworldAreaHeads");
        for (int a = 0; a < 64; a++)
        {
            MapFrom[a] = a;
            LookFrom[a] = a;
            Tiles[a] = new Dictionary<int, ushort>();
            Sprites[a] = new List<(int X, int Y, byte Type)>();
            Head[a] = heads[a];
        }
        for (int a = 0; a < 64; a++)
            if (Head[a] == a)
                AreaW[a] = AreaH[a] = (byte)((a & 7) < 7 && Head[a + 1] == a ? 2 : 1);
    }

    // ---- Layout ----

    /// <summary>
    /// The world's size in cells (its areas are the cells x &lt; width, y &lt; height); areas sticking out are made
    /// small. Link cannot walk past its edges (unless joined, see <see cref="JoinEdge"/>).
    /// </summary>
    public void SetSize(int width, int height)
    {
        if (width < 1 || width > 8 || height < 1 || height > 8)
            throw new ArgumentOutOfRangeException(nameof(width), "A world is 1 to 8 cells across and down");
        Width = width;
        Height = height;
        for (int c = 0; c < 64; c++)
            if (Head[c] == c && ((c & 7) + AreaW[c] > Width || (c >> 3) + AreaH[c] > Height))
                SetSmall(c);
    }

    /// <summary>The area (any of its cells) is more than one cell (2 x 2 like the game's large areas, or any other size).</summary>
    public bool IsLarge(WorldCell area) => AreaSize(area) != (1, 1);

    /// <summary>The size in cells (width, height) of the area a cell belongs to.</summary>
    public (int Width, int Height) AreaSize(WorldCell area)
    {
        CheckArea(area);
        int h = Head[area];
        return (AreaW[h], AreaH[h]);
    }

    /// <summary>True for the cells that start an area of the world (a small area, or a larger one's top left).</summary>
    public bool IsArea(WorldCell area) => (uint)area.Index < 64 && Head[area] == area && InWorld(area);

    /// <summary>
    /// Makes an area of <paramref name="widthCells"/> x <paramref name="heightCells"/> cells (512 pixels each) with its
    /// top left at cell <paramref name="headCell"/>; it must fit in the world (<see cref="SetSize"/>). Areas it
    /// overlaps are made small (one cell each) first. Scrolling, the camera, the transitions to the neighbour areas,
    /// tiles, collision and the map screen follow its size. Set the shape before the area's doors and tiles
    /// (<see cref="AddDoor"/>, <see cref="SetTile"/>, <see cref="AddExit"/>).
    /// </summary>
    public void SetArea(WorldCell headCell, int widthCells, int heightCells)
    {
        CheckArea(headCell);
        if (widthCells < 1 || heightCells < 1 || (headCell & 7) + widthCells > Width || (headCell >> 3) + heightCells > Height)
            throw new ArgumentException($"An area of {widthCells} x {heightCells} cells at 0x{headCell:X2} would stick out of the world ({Width} x {Height})");
        for (int y = 0; y < heightCells; y++)
            for (int x = 0; x < widthCells; x++)
            {
                int c = headCell + y * 8 + x;
                if (AreaW[Head[c]] * AreaH[Head[c]] > 1)
                    SetSmall(Head[c]);
            }
        for (int y = 0; y < heightCells; y++)
            for (int x = 0; x < widthCells; x++)
                Head[headCell + y * 8 + x] = (byte)headCell;
        AreaW[headCell] = (byte)widthCells;
        AreaH[headCell] = (byte)heightCells;
    }

    /// <summary>Makes a large area (2 x 2 cells) with its top left at cell <paramref name="area"/>: SetArea(area, 2, 2).</summary>
    public void SetLarge(WorldCell area)
    {
        CheckArea(area);
        if ((area & 7) + 2 > Width || (area >> 3) + 2 > Height)
            throw new ArgumentException($"A large area at 0x{area:X2} would stick out of the world");
        SetArea(area, 2, 2);
    }

    /// <summary>Makes cell <paramref name="area"/>'s area (all its cells) small areas of one cell each: SetArea(cell, 1, 1) for each.</summary>
    public void SetSmall(WorldCell area)
    {
        CheckArea(area);
        int h = Head[area], w = AreaW[h], ht = AreaH[h];
        for (int y = 0; y < ht; y++)
            for (int x = 0; x < w; x++)
            {
                int c = h + y * 8 + x;
                Head[c] = (byte)c;
                AreaW[c] = AreaH[c] = 1;
            }
    }

    internal bool InWorld(int cell) => (cell & 7) < Width && (cell >> 3) < Height;

    /// <summary>World pixel of an area's top left (its cell's: x * 512, y * 512), for positions in it.</summary>
    public static int AreaX(WorldCell area) => (area & 7) * 512;
    /// <summary>The row of an area of its grid (8 areas a row).</summary>
    public static int AreaY(WorldCell area) => (area >> 3 & 7) * 512;

    /// <summary>
    /// The area's size counted in 16-pixel tiles, less than its cells' (a map of the game data's own, made in the GD
    /// Editor: 30 x 30 tiles in one cell): the camera stops at that edge. The tiles past it should hold Link back.
    /// </summary>
    public void SetTileSize(WorldCell area, int tilesWide, int tilesHigh)
    {
        CheckArea(area);
        int h = Head[area];
        PixelW[h] = Math.Clamp(tilesWide, 16, AreaW[h] * 32) * 16;
        PixelH[h] = Math.Clamp(tilesHigh, 15, AreaH[h] * 32) * 16;
    }

    /// <summary>The width in pixels of the area (of its big area) that holds <paramref name="area"/>.</summary>
    public int PixelWidth(WorldCell area) { int h = Head[area & 0x3f]; return PixelW[h] != 0 ? PixelW[h] : AreaW[h] * 0x200; }
    /// <summary>The height in pixels of the area (of its big area) that holds <paramref name="area"/>.</summary>
    public int PixelHeight(WorldCell area) { int h = Head[area & 0x3f]; return PixelH[h] != 0 ? PixelH[h] : AreaH[h] * 0x200; }

    // ---- Maps and look ----

    /// <summary>
    /// Starts an area's map from a game area's (Dark World areas are 0x40-0x7F): each cell of the area takes the map of
    /// the game's cell at the same place from <paramref name="gameArea"/> (for an area of several cells: the game's
    /// cells to the right of and below it, as many as the area has).
    /// Default: the Light World's cell of the same number.
    /// </summary>
    public void SetMapFrom(WorldCell area, AreaId gameArea)
    {
        CheckArea(area);
        int h = Head[area];
        for (int y = 0; y < AreaH[h]; y++)
            for (int x = 0; x < AreaW[h]; x++)
                MapFrom[h + y * 8 + x] = ((int)gameArea & 0x40) | (((int)gameArea & 0x3f) + y * 8 + x) & 0x3f;
    }

    /// <summary>One cell's map from any game cell (to make a large area of cells the game has apart, or the reverse).</summary>
    public void SetCellMapFrom(WorldCell cell, WorldCell gameCell)
    {
        CheckArea(cell);
        MapFrom[cell] = gameCell;
    }

    /// <summary>Gives an area the graphics, palettes, sprite set and music of a game area (default: the area of the same number).</summary>
    public void SetLookFrom(WorldCell area, AreaId gameArea)
    {
        CheckArea(area);
        LookFrom[Head[area]] = (int)gameArea;
    }

    /// <summary>The game area whose look (graphics, palettes) an area of this world has (SetLookFrom).</summary>
    public AreaId LookOf(WorldCell area) => (AreaId)LookFrom[Head[area & 0x3f]];

    /// <summary>The game cell a cell of this world takes its map from (SetMapFrom / SetCellMapFrom).</summary>
    public int MapOf(WorldCell cell) => MapFrom[cell & 0x3f];

    /// <summary>Sets both the map and the look of an area from one game area.</summary>
    public void CopyArea(WorldCell area, AreaId gameArea)
    {
        SetMapFrom(area, gameArea);
        SetLookFrom(area, gameArea);
    }

    /// <summary>
    /// Puts map16 tile <paramref name="tile"/> at (x, y) of an area (16-pixel tiles from its top left: 0-31 a cell,
    /// up to width * 32 - 1 and height * 32 - 1 for an area of several cells).
    /// </summary>
    public void SetTile(WorldCell area, int x, int y, int tile)
    {
        CheckArea(area);
        int h = Head[area];
        if ((uint)x >= AreaW[h] * 32 || (uint)y >= AreaH[h] * 32)
            throw new ArgumentOutOfRangeException(nameof(x), $"The area is {AreaW[h] * 32} x {AreaH[h] * 32} tiles");
        Tiles[h][y * 256 + x] = (ushort)tile;   // key y * 256 + x (OverworldMap.OnDecoded)
    }

    /// <summary>Takes the mod's tile at (x, y) away (the cell's map shows again).</summary>
    public void ResetTile(WorldCell area, int x, int y)
    {
        CheckArea(area);
        Tiles[Head[area]].Remove(y * 256 + x);
    }

    /// <summary>
    /// A mod's own sprite type put at tile (x, y) of an area (16-pixel tiles from its top left): spawned each time Link
    /// comes into the area, then loaded again as he comes near as the game's own.
    /// </summary>
    public void AddSprite(WorldCell area, int x, int y, ModSpriteType type)
    {
        CheckArea(area);
        System.ArgumentNullException.ThrowIfNull(type);
        Triforge.Modding.ModSpritePlaces.Add(this, Head[area], x, y, type);
    }

    /// <summary>Takes away the sprite put at tile (x, y) (AddSprite).</summary>
    public void RemoveSprite(WorldCell area, int x, int y)
    {
        CheckArea(area);
        Triforge.Modding.ModSpritePlaces.Remove(this, Head[area], x, y);
        Sprites[Head[area]].RemoveAll(s => s.X == x && s.Y == y);
    }

    /// <summary>Takes away the warps whose rectangle holds tile (x, y).</summary>
    public void RemoveWarp(WorldCell area, int x, int y)
    {
        CheckArea(area);
        int h = Head[area];
        Warps.RemoveAll(w => w.Area == h && x >= w.X && x < w.X + w.Width && y >= w.Y && y < w.Y + w.Height);
    }

    /// <summary>Takes away the door at tile (x, y) (AddDoor).</summary>
    public void RemoveDoor(WorldCell area, int x, int y)
    {
        CheckArea(area);
        int h = Head[area];
        if (OwBigArea.IsExtShape(AreaW[h], AreaH[h]))
            EntranceRegistry.Instance.RemoveOverworldDoor((AreaId)(h + (y >> 5) * 8 + (x >> 5) + Number * 0x100), x & 31, y & 31);
        else
            EntranceRegistry.Instance.RemoveOverworldDoor((AreaId)(h + Number * 0x100), x, y);
    }

    /// <summary>Puts a block of tiles (rows of map16 tiles) with its top left at (x, y).</summary>
    public void SetTiles(WorldCell area, int x, int y, int[,] tiles)
    {
        for (int r = 0; r < tiles.GetLength(0); r++)
            for (int c = 0; c < tiles.GetLength(1); c++)
                SetTile(area, x + c, y + r, tiles[r, c]);
    }

    /// <summary>
    /// A secret under the 16-pixel tile (x, y) of an area (from its top left): what lifting, cutting or bombing what
    /// is there reveals - an item drop (<c>(SecretKind)code</c>, the game's codes 0x01-0x16) or a <see cref="SecretKind"/>
    /// (a hole, a staircase, a warp...), as the game's own areas' secrets.
    /// </summary>
    public void AddSecret(WorldCell area, int x, int y, SecretKind what)
    {
        CheckArea(area);
        Secrets[(Head[area], x, y)] = what;
    }

    /// <summary>Takes away the secret under a tile of an area.</summary>
    public void RemoveSecret(WorldCell area, int x, int y)
    {
        CheckArea(area);
        Secrets.Remove((Head[area], x, y));
    }

    /// <summary>The secrets of an area: their tiles and what they are.</summary>
    public IReadOnlyList<(int X, int Y, SecretKind What)> SecretsOf(WorldCell area)
    {
        CheckArea(area);
        int h = Head[area];
        return Secrets.Where(s => s.Key.Head == h).Select(s => (s.Key.X, s.Key.Y, s.Value)).ToList();
    }

    /// <summary>
    /// The music of an area (one of the game's overworld songs, 1-15), instead of the one of the game area it takes its look from
    /// (<see cref="SetLookFrom"/>); null: that one again.
    /// </summary>
    public void SetMusic(WorldCell area, MusicTrack? track)
    {
        CheckArea(area);
        if (track is { } t && (int)t is < 1 or > 15) throw new ArgumentOutOfRangeException(nameof(track), "an overworld song (1-15)");
        if (track is { } m) Music[Head[area]] = m; else Music.Remove(Head[area]);
    }

    /// <summary>The music of an area set by <see cref="SetMusic"/>, or null.</summary>
    public MusicTrack? MusicOf(WorldCell area) => Music.TryGetValue(Head[area & 0x3f], out var t) ? t : null;

    /// <summary>Fills a rectangle of an area with one tile (to clear land, make a lake...).</summary>
    public void Fill(WorldCell area, int x, int y, int width, int height, int tile)
    {
        for (int r = 0; r < height; r++)
            for (int c = 0; c < width; c++)
                SetTile(area, x + c, y + r, tile);
    }

    /// <summary>
    /// New tiles in the area: a frame of a picture (true colors, any size) at pixel (x, y) from the area's top left
    /// (multiples of 8), in a layer of the game, with a behavior for the tiles it covers (see <see cref="TileRegistry.SetPicture"/>).
    /// </summary>
    public void SetPicture(WorldCell area, int x, int y, ModImage image, int frame = 0, TileLayer layer = TileLayer.Ground,
                           TileBehavior? behavior = null)
    {
        CheckArea(area);
        TileRegistry.Instance.SetPicture(this, AreaX(Head[area]) + x, AreaY(Head[area]) + y, image, frame, layer, behavior);
    }

    /// <summary>
    /// A color of the game's palette (CGRAM index: 32-127 the area's background colors, 0 its backdrop, 0-31 the HUD
    /// and text box, 128-255 the sprites') in an area (-1: all the world's areas), over the look it takes from the
    /// game (0xAABBGGRR, alpha unused).
    /// </summary>
    public void SetColor(WorldCell area, int index, uint rgba)
    {
        if (area != -1)
            CheckArea(area);
        if ((uint)index > 255)
            throw new ArgumentOutOfRangeException(nameof(index));
        int key = area == -1 ? -1 : Head[area];
        if (!Colors.TryGetValue(key, out var d))
            Colors[key] = d = new();
        d[index] = (ushort)((rgba >> 3 & 31) | (rgba >> 11 & 31) << 5 | (rgba >> 19 & 31) << 10);
    }

    /// <summary>
    /// The area's colors made by a function from the game's (an autumn, a night, a sepia land...): it gets each
    /// background color (CGRAM 0 and 32-127) the area loads (0xAABBGGRR) and returns the one to show; area -1: all
    /// the world's areas. Colors given by <see cref="SetColor"/> come over it.
    /// </summary>
    public void SetColorFilter(WorldCell area, Func<int, uint, uint> filter)
    {
        if (area != -1)
            CheckArea(area);
        Filters[area == -1 ? -1 : Head[area]] = filter;
    }

    internal readonly Dictionary<int, Func<int, uint, uint>> Filters = new();

    /// <summary>Several colors from CGRAM index <paramref name="first"/> on (e.g. a whole palette of 16).</summary>
    public void SetColors(WorldCell area, int first, params uint[] rgba)
    {
        for (int i = 0; i < rgba.Length; i++)
            SetColor(area, first + i, rgba[i]);
    }

    /// <summary>
    /// Places a game sprite of type <paramref name="type"/> (0x00-0xF2; 0xF3 + n - 1: the game's overlord n) on tile
    /// (x, y) of an area (16-pixel tiles from its top left, as <see cref="SetTile"/>). The game loads it as its own
    /// areas' sprites: when Link comes near (the view's edge), anywhere in an area of any size; it goes when far out of
    /// the view and comes back when Link returns, until killed for good (as the game's). Its graphics must be in the
    /// area's sprite set (<see cref="SetLookFrom"/>). Set the area's shape first.
    /// </summary>
    public void AddSprite(WorldCell area, int x, int y, SpriteId type)
    {
        CheckArea(area);
        int h = Head[area];
        if ((uint)x >= AreaW[h] * 32 || (uint)y >= AreaH[h] * 32)
            throw new ArgumentOutOfRangeException(nameof(x), $"The area is {AreaW[h] * 32} x {AreaH[h] * 32} tiles");
        if ((uint)(int)type > 0xfe)
            throw new ArgumentOutOfRangeException(nameof(type));
        Sprites[h].RemoveAll(s => s.X == x && s.Y == y);   // one per tile, as the game's table
        Sprites[h].Add((x, y, (byte)(int)type));
    }

    // ---- Ways in and out ----

    internal readonly List<(string Name, int Area, int X, int Y)> FluteSpots = new();
    private readonly Dictionary<int, Biome> _biomes = new();

    /// <summary>The kind of land an area is (Game.World.Biome there); not set: the one of the game area it looks like.</summary>
    public Biome BiomeOf(WorldCell area) => _biomes.TryGetValue(Head[area & 0x3f], out var b) ? b : Biomes.Of(LookOf(area));

    /// <summary>Sets the kind of land an area is (what the mods that bring the world to life put there).</summary>
    public void SetBiome(WorldCell area, Biome biome)
    {
        CheckArea(area);
        _biomes[Head[area]] = biome;
    }

    /// <summary>
    /// A place the flute takes Link to inside this world (its name in the choice, an area and a tile): with one or more,
    /// the flute played here asks where to fly and takes him there (the game's bird flies over the game's own
    /// overworld only).
    /// </summary>
    public void AddFluteSpot(string name, WorldCell area, int tileX, int tileY)
    {
        CheckArea(area);
        FluteSpots.Add((name ?? throw new ArgumentNullException(nameof(name)), area, tileX, tileY));
    }

    /// <summary>Takes away every place of the flute (the flute played here does nothing again).</summary>
    public void ClearFluteSpots() => FluteSpots.Clear();

    /// <summary>
    /// This world's other side, as the Dark World is the Light World's: the mirror used outdoors here takes Link to the
    /// same tile of the same area there (null: the mirror does what the game does).
    /// </summary>
    public ModWorld MirrorSide { get; set; }

    /// <summary>
    /// A whirlpool (or any 2 x 2 tiles to step on) at tile (x, y) of an area: Link is taken to a tile of an area of a
    /// world (to: null, the game's overworld).
    /// </summary>
    public void AddWhirlpool(WorldCell area, int x, int y, ModWorld to, WorldCell toArea, int tileX, int tileY)
    {
        int exit = to != null ? to.AddExitNumber(toArea, tileX, tileY) : ExitRegistry.Instance.Add((AreaId)toArea.Index, tileX, tileY).Number;
        AddWarp(area, x, y, 2, 2, to, exit);
    }

    // The flute's choice: the places two at a time, then "More" while there are more.
    internal void ChooseFluteSpot(int from = 0)
    {
        var page = FluteSpots.Skip(from).Take(2).ToList();
        bool more = FluteSpots.Count > from + 2;
        var answers = page.Select(p => p.Name).ToList();
        answers.Add(more ? "More" : "Stay");
        if (answers.Count < 2) answers.Add("Stay");
        TextRegistry.Instance.Ask("Where to?", answers, i =>
        {
            if (i < page.Count) { var p = page[i]; ModWorldRegistry.Instance.Warp(this, p.Area, p.X, p.Y); }
            else if (more && i == page.Count) ChooseFluteSpot(from + 2);
        });
    }

    /// <summary>A door of this world: the tile at (x, y) of an area leads to an entrance (see Game.World.Entrances).</summary>
    public void AddDoor(WorldCell area, int x, int y, EntranceId entrance)
    {
        CheckArea(area);
        int h = Head[area];
        if (OwBigArea.IsExtShape(AreaW[h], AreaH[h]))   // an area of another size than the game's: doors kept per cell
            EntranceRegistry.Instance.AddOverworldDoor((AreaId)(h + (y >> 5) * 8 + (x >> 5) + Number * 0x100), x & 31, y & 31, entrance);
        else
            EntranceRegistry.Instance.AddOverworldDoor((AreaId)(h + Number * 0x100), x, y, entrance);
    }

    /// <summary>
    /// A warp: when Link steps into the rectangle (tiles) of an area of this world, he goes to another world
    /// (null: the game's own) and arrives where game exit <paramref name="exit"/> puts him (see Game.World.ModWorlds.Exits, or
    /// <see cref="AddExit"/> for a place of a mod's world). <paramref name="when"/>: the warp only works while it
    /// returns true (e.g. once a quest step is done).
    /// </summary>
    public void AddWarp(WorldCell area, int x, int y, int width, int height, ModWorld to, Exit exit, Func<bool> when = null) => AddWarp(area, x, y, width, height, to, exit.Number, when);
    internal void AddWarp(int area, int x, int y, int width, int height, ModWorld to, int exit, Func<bool> when = null)
    {
        CheckArea(area);
        Warps.Add(new Warp(Head[area], x, y, width, height, to, exit, when));
    }

    /// <summary>
    /// An exit (a place a warp or a room's way out puts Link) at tile (x, y) of an area of this world (16-pixel
    /// tiles from its top left), Link facing down with the view around him. The same place gives the same exit.
    /// </summary>
    public Exit AddExit(WorldCell area, int tileX, int tileY) => ExitRegistry.Instance[AddExitNumber(area, tileX, tileY)];
    internal int AddExitNumber(int area, int tileX, int tileY)
    {
        CheckArea(area);
        int h = Head[area];
        if (_exits.TryGetValue((h, tileX, tileY), out int id))
            return id;
        return _exits[(h, tileX, tileY)] = ExitRegistry.Instance.AddAt(h, AreaX(h), AreaY(h), AreaW[h] * 512, AreaH[h] * 512, tileX, tileY);
    }

    /// <summary>
    /// Joins a side of an area on the world's edge to an area of another world (null: the game's overworld): walking
    /// out there, Link arrives on the other side of <paramref name="toArea"/> at the same place along the edge (a
    /// quick fade). Join both ways for a way back. Worlds joined this way make lands of any size.
    /// </summary>
    public void JoinEdge(WorldCell area, Facing side, ModWorld to, WorldCell toArea)
    {
        CheckArea(area);
        Joins[(Head[area], side)] = (to, toArea);
    }

    private static void CheckArea(int area)
    {
        if ((uint)area >= 64)
            throw new ArgumentOutOfRangeException(nameof(area), "A world's cells are 0x00-0x3F (x + y * 8)");
    }

    internal sealed record Warp(int Area, int X, int Y, int Width, int Height, ModWorld To, int Exit, Func<bool> When);
}

/// <summary>A game exit: where it puts Link (area, tile from the area's top left).</summary>
/// <param name="Id">The exit's id.</param>
/// <param name="Area">The area it puts Link in.</param>
/// <param name="TileX">Link's tile there, x (16-pixel tiles).</param>
/// <param name="TileY">Link's tile there, y.</param>
public readonly record struct WorldExit(int Id, int Area, int TileX, int TileY);

/// <summary>
/// A cell of a mod's world: its column and its row in the world's grid (0-7 each, the top left cell first). An
/// area is named by any of its cells. Written <c>new WorldCell(2, 5)</c>; one of the game's areas stands for the
/// cell at its own place in the game's world (<c>AreaId.LinksHouse</c>), and a cell's number (row * 8 + column) is
/// taken too.
/// </summary>
/// <param name="Column">Its column in the grid (0-7, from the left).</param>
/// <param name="Row">Its row in the grid (0-7, from the top).</param>
public readonly record struct WorldCell(int Column, int Row)
{
    /// <summary>Its number in the grid: row * 8 + column (0-63).</summary>
    public int Index => Row * 8 + Column;

    /// <summary>The cell of that number (row * 8 + column).</summary>
    public static WorldCell At(int index) => new(index & 7, index >> 3);

    /// <summary>The cell at the place a game area has in the game's world.</summary>
    public static WorldCell Of(AreaId area) => At((int)area);

    /// <summary>The cell of a number (row * 8 + column).</summary>
    public static implicit operator WorldCell(int index) => At(index);
    /// <summary>The cell at the place a game area has in the game's world.</summary>
    public static implicit operator WorldCell(AreaId area) => Of(area);
    /// <summary>Its number in the grid.</summary>
    public static implicit operator int(WorldCell cell) => cell.Index;

    /// <summary>Its column and row, as "(2, 5)".</summary>
    public override string ToString() => $"({Column}, {Row})";
}
