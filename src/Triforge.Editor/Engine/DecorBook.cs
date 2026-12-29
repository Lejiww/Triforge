using System.Text.Json;
using System.Text.Json.Serialization;

namespace Triforge.Editor.Engine;

/// <summary>
/// The decor objects a person keeps (the plan's phase 4): a name, the graphics they were made with (an overworld
/// look: their tiles are drawn with it) and their tiles (-1 where the ground is left as it is). The editor's own, kept
/// beside the game data (zelda3_objects.json): the terrain extension reads verified field marks from it.
/// </summary>
public sealed class DecorBook
{
    public const string FileName = "zelda3_objects.json";

    public sealed class Item
    {
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("look")] public int Look { get; set; }
        [JsonPropertyName("tiles")] public int[][] Tiles { get; set; } = Array.Empty<int[]>();

        [JsonIgnore] public int[,] Stamp
        {
            get
            {
                int h = Tiles.Length, w = h == 0 ? 0 : Tiles.Max(r => r.Length);
                var s = new int[h, w];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++) s[y, x] = x < Tiles[y].Length ? Tiles[y][x] : -1;
                return s;
            }
        }

        public static int[][] Rows(int[,] s) => Enumerable.Range(0, s.GetLength(0)).Select(y => Enumerable.Range(0, s.GetLength(1)).Select(x => s[y, x]).ToArray()).ToArray();
    }

    [JsonPropertyName("objects")] public List<Item> Objects { get; set; } = new();

    // Editor metadata only; the game receives ordinary tiles.
    public sealed record TerrainMark(int Tile, string Sample);
    [JsonPropertyName("terrain")] public Dictionary<string, Dictionary<int, TerrainMark>> Terrain { get; set; } = new();
    // Editor metadata only. Game maps still contain ordinary tiles and room objects.
    public sealed record Mark(int Tile, int Foot, string Terrain = null,
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] string Stamp=null,
        int Under=-1, int Crown=-1, int Detail=-1, int Bank=0, int Surface=-1, [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] bool WaterArt=false,
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] int Plant=0,
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] int Biome=0,
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] int GroundSource=0,
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] int Rise=0,
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] int HillBase=0,
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] bool Ramp=false,
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] bool Trail=false,
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] int Ivy=0,
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] Passage Crossing=null,
        // Tile + 1 before the last ground pass. Repeated refinement never bakes in old noise.
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] int RefineBase=0,
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] Triforge.Modding.BookWaterfall Cascade=null,
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] Building Design=null,
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] byte[] TreeDepth=null,
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] bool ClassicDark=false,
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] Module Piece=null);
    public sealed record Module(int Type,int Ground,int Panel=0);
    public sealed record Building(int Kind,int Floors,int Roof,int Door,int Depth,string Ground,
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] int Finish=0,
        [property:JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] int Home=0);
    public sealed record Passage(int X,int Y,int W,int H,bool Vertical,bool Tunnel,int Art,int Previous);
    public sealed record Part(int X, int Y, int Family, int Id, int Sx, int Sy, int W, int H,
        int OffsetX, int OffsetY, RmChest Chest = null, RmSecret Pot = null);
    public sealed record Group(string Name, int Width, int Height, List<Part> Parts, int Style);
    public sealed record Run(int Start, int Foot, int[] Bytes);
    [JsonIgnore] public Dictionary<string, Dictionary<int, Mark>> Depth { get; set; } = new();
    [JsonIgnore] public List<Group> Groups { get; set; } = new();
    [JsonIgnore] public Dictionary<string, List<Run>> Runs { get; set; } = new();
    // (in the file: only what is there, a project without them stays as it was)
    [JsonPropertyName("Depth"), JsonInclude, JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    internal Dictionary<string, Dictionary<int, Mark>> DepthKept { get => Depth.Count > 0 ? Depth : null; set => Depth = value ?? new(); }
    [JsonPropertyName("Groups"), JsonInclude, JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    internal List<Group> GroupsKept { get => Groups.Count > 0 ? Groups : null; set => Groups = value ?? new(); }
    [JsonPropertyName("Runs"), JsonInclude, JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    internal Dictionary<string, List<Run>> RunsKept { get => Runs.Count > 0 ? Runs : null; set => Runs = value ?? new(); }
    public sealed record RoomPair(int Light,int Dark,int LightPlace,int DarkPlace);
    public sealed record Pair(int Light,int Dark,int Outbound,int Return)
    {
        [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public List<RoomPair> Interiors {get;set;}
    }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public List<Pair> WorldPairs { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public Dictionary<string,int[]> WorldGuards { get; set; }
    // Generation history travels with the editor's undoable project data.
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public List<JsonElement> WorldHistory { get; set; }
    [JsonIgnore] public bool IsEmpty => !(WorldHistory?.Count>0) && Objects.Count == 0 && Terrain.Count == 0 && Groups.Count == 0 && Depth.Count == 0 && Runs.Count == 0 && !(WorldPairs?.Count>0) && !(WorldGuards?.Count>0);

    private static readonly JsonSerializerOptions s_json = new() { WriteIndented = true };

    // (the marks of a painted world are hundreds of thousands: each on a line of its own, the file would be twice as long)
    public string ToJson() => JsonSerializer.Serialize(this, Depth.Count > 0 || Runs.Count > 0 ? null : s_json);

    public static DecorBook FromJson(string json) => string.IsNullOrWhiteSpace(json) ? new DecorBook() : JsonSerializer.Deserialize<DecorBook>(json) ?? new DecorBook();

    /// <summary>The book beside a game data (none: an empty one).</summary>
    public static DecorBook Beside(string dataPath)
    {
        string p = Path.Combine(Path.GetDirectoryName(dataPath)!, FileName);
        return File.Exists(p) ? FromJson(File.ReadAllText(p)) : new DecorBook();
    }

    /// <summary>Written beside a game data (empty: the file taken away).</summary>
    public void WriteBeside(string dataPath)
    {
        string p = Path.Combine(Path.GetDirectoryName(dataPath)!, FileName);
        if (IsEmpty) { if (File.Exists(p)) File.Delete(p); return; }
        File.WriteAllText(p, ToJson());
    }
}
