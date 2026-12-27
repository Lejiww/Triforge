using System.Text.Json;
using System.Text.Json.Serialization;

namespace Triforge.Editor.Engine;

/// <summary>
/// The decor objects a person keeps (the plan's phase 4): a name, the graphics they were made with (an overworld
/// look: their tiles are drawn with it) and their tiles (-1 where the ground is left as it is). The editor's own, kept
/// beside the game data (zelda3_objects.json): the game never reads it.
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
    [JsonIgnore] public bool IsEmpty => Objects.Count == 0 && Terrain.Count == 0;

    private static readonly JsonSerializerOptions s_json = new() { WriteIndented = true };

    public string ToJson() => JsonSerializer.Serialize(this, s_json);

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
