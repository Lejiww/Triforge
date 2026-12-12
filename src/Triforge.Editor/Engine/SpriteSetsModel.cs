using System.Text;
using Triforge.Api;
using Triforge.ZeldaGame;

namespace Triforge.Editor.Engine;

/// <summary>
/// The sprite graphics sets for the database (Graphics sets tab): the game's 144 sets of four sprite sheets
/// (kSpriteTilesets: 0-63 the overworld's, 64-143 the rooms'; 0 in a slot keeps the sheet loaded before), which areas
/// (at each step of the story) and rooms load each, and what a sprite needs in them. The table is in the game's code: a
/// changed one is written into the game data's version tables (zelda3_assets.tables, which the game reads beside its
/// data: VersionTables, LoadGfx's OwnTilesets).
/// </summary>
public sealed class SpriteSetsModel
{
    public const int Count = 144;
    public int[][] Sets { get; private set; }
    private int[][] _saved;
    /// <summary>For each set: the areas (with the story's step) and rooms that load it.</summary>
    public List<string>[] UsedBy { get; private set; }

    public bool Changed => !Same(Sets, _saved);

    private static bool Same(int[][] a, int[][] b) => a.Length == b.Length && Enumerable.Range(0, a.Length).All(i => a[i].SequenceEqual(b[i]));

    public static Task<SpriteSetsModel> Load() => GameEngine.Run(() =>
    {
        var m = new SpriteSetsModel { Sets = Enumerable.Range(0, Count).Select(i => Game.Graphics.SpriteSets.GetNumbers(i).ToArray()).ToArray() };
        m._saved = m.Sets.Select(s => s.ToArray()).ToArray();
        m.UsedBy = Enumerable.Range(0, Count).Select(_ => new List<string>()).ToArray();
        // the overworld: the light world's areas at each step (kOverworldSpriteGfx: 3 x 64), the dark world's (0xC0 on)
        string[] steps = { "beginning", "middle", "end" };
        for (int a = 0; a < 0x80; a++)
        {
            var seen = new HashSet<int>();
            if (a < 0x40)
                for (int step = 0; step < 3; step++)
                {
                    int set = Assets.GetAssetU8(Assets.kOverworldSpriteGfx_idx, step * 64 + a);
                    if (set < Count && seen.Add(set * 4 + step)) m.UsedBy[set].Add($"{MapCatalog.AreaName(a)} ({steps[step]})");
                }
            else
            {
                int set = Assets.GetAssetU8(Assets.kOverworldSpriteGfx_idx, 0xC0 + a - 0x40);
                if (set < Count) m.UsedBy[set].Add(MapCatalog.AreaName(a));
            }
        }
        // the rooms: their header's byte 3, + 0x40
        for (int r = 0; r < MapCatalog.RoomCount; r++)
        {
            int set = Assets.GetAssetU8(Assets.kDungeonRoomHeaders_idx, RoomStore.Header(r) + 3) + 0x40;
            if (set < Count) m.UsedBy[set].Add(MapCatalog.Title(r));
        }
        return m;
    });

    /// <summary>A set's slots given to the game at once (the maps drawn and the sprites' pictures show it).</summary>
    public Task Set(int set, int[] sheets) => GameEngine.Run(() =>
    {
        Sets[set] = sheets.ToArray();
        Game.Graphics.SpriteSets.Set(set, sheets[0], sheets[1], sheets[2], sheets[3]);
        return true;
    });

    /// <summary>Said saved (the game data saved with the table written).</summary>
    public void MarkSaved() => _saved = Sets.Select(s => s.ToArray()).ToArray();

    /// <summary>The table written into the game data's version tables when changed.</summary>
    public void WriteTo(string assetsFile, bool copy = false)
    {
        if (!Changed) return;
        string path = Path.ChangeExtension(assetsFile, ".tables");
        var t = TablesFile.Read(path);
        var bytes = new byte[Count * 4];
        for (int i = 0; i < Count; i++) for (int k = 0; k < 4; k++) bytes[i * 4 + k] = (byte)Sets[i][k];
        t.Tables["kSpriteTilesets"] = bytes;
        t.Write(path);
        if (!copy) _saved = Sets.Select(s => s.ToArray()).ToArray();   // (a copy for a test: still to save)
    }
}

/// <summary>A game data's version tables file (zelda3_assets.tables: "TFVT", 2, its language, its code, its tables by name).</summary>
public sealed class TablesFile
{
    public string Language { get; set; } = "us";
    public string Code { get; set; } = "us";
    public List<string> Order { get; } = new();
    public Dictionary<string, byte[]> Tables { get; } = new(StringComparer.Ordinal);

    public static TablesFile Read(string path)
    {
        var t = new TablesFile();
        if (!File.Exists(path)) return t;
        byte[] d = File.ReadAllBytes(path);
        if (d.Length == 0) return t;
        if (d.Length < 6 || Encoding.ASCII.GetString(d, 0, 4) != "TFVT" || d[4] != 2) throw new InvalidDataException(Path.GetFileName(path) + " is not a version tables file this editor reads.");
        int p = 5;
        t.Language = Encoding.UTF8.GetString(d, p + 1, d[p]); p += 1 + d[p];
        t.Code = Encoding.UTF8.GetString(d, p + 1, d[p]); p += 1 + d[p];
        int count = BitConverter.ToInt32(d, p); p += 4;
        for (int i = 0; i < count; i++)
        {
            string name = Encoding.UTF8.GetString(d, p + 1, d[p]); p += 1 + d[p];
            int n = BitConverter.ToInt32(d, p); p += 4;
            t.Tables[name] = d.AsSpan(p, n).ToArray(); t.Order.Add(name);
            p += n;
        }
        return t;
    }

    public void Write(string path)
    {
        using var ms = new MemoryStream();
        var w = new BinaryWriter(ms);
        w.Write(Encoding.ASCII.GetBytes("TFVT"));
        w.Write((byte)2);
        foreach (var s in new[] { Language, Code }) { var b = Encoding.UTF8.GetBytes(s); w.Write((byte)b.Length); w.Write(b); }
        var names = Order.Concat(Tables.Keys.Where(k => !Order.Contains(k))).ToList();
        w.Write(names.Count);
        foreach (var name in names)
        {
            var b = Encoding.UTF8.GetBytes(name);
            w.Write((byte)b.Length); w.Write(b);
            w.Write(Tables[name].Length); w.Write(Tables[name]);
        }
        w.Flush();
        File.WriteAllBytes(path, ms.ToArray());
    }
}
