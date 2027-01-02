using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using GdeMcp.Art;
using GdeMcp.Bridge;
using Triforge.Editor.Engine;
using Triforge.Modding;
using Mark = Triforge.Editor.Engine.DecorBook.Mark;

namespace GdeMcp;

/// <summary>Maps of the project's own (and the game's areas), their two layers of tiles, tilesets, what stops Link, water and depth.</summary>
internal static class MapTools
{
    private static Triforge.Editor.Views.MainWindow W => WorldHost.W;
    private const string TileHelp = "A tile: \"c,r\" (column, row of the map's own tileset), \"sN\" (its Nth, from 0), \"2/c,r\" or \"2/sN\" (of tileset 2, which the map has beside it: map_set moreTilesets), N (the game's, by number), \"2C:N\" (the game's as area 2C shows it), \"-\" (none)";

    // ---------------------------------------------------------------- maps

    [Tool("map_set", "Makes a map of the project's own, or changes one: size, name, folder, music, weather, tileset, mist or light over it, its place among the maps Link walks between without a cut. Also folders, and copies of maps and of the game's areas.", World = true)]
    [Arg("map", "any?", "the map to change (number or name); none: a new one is made")]
    [Arg("name", "string?", "its name (Link sees it)")]
    [Arg("width", "integer?", "tiles, 16 to 256")]
    [Arg("height", "integer?", "tiles, 15 to 256")]
    [Arg("folder", "any?", "a folder's number or name (a new name makes it), 0: none")]
    [Arg("look", "string?", "the game area whose graphics and colours the game's tiles have there, hexadecimal (2C)")]
    [Arg("music", "any?", "a MusicTrack's name or number, 0: as before")]
    [Arg("weather", "string?", "what falls", OneOf = new[] { "none", "rain", "snow", "storm" })]
    [Arg("tileset", "any?", "the project tileset it is painted with (number or name, 0 none)")]
    [Arg("moreTilesets", "array?", "the tilesets it has beside that one (numbers or names), the whole list; each is a tab in the editor's palette, their tiles are \"ID/c,r\" in tiles_paint. A tileset taken off: its tiles show the ground")]
    [Arg("overlay", "object?", "{\"Kind\": name, \"Amount\": 0-100, \"Wind\": n, \"Speed\": n}: mist, leaves, light... over it (Kind \"None\": none; a wrong name lists them)")]
    [Arg("region", "object?", "{\"group\": n, \"column\": x, \"row\": y, \"open\": true}: maps of one group side by side (same height) or one over the other (same width) join: Link walks over the edge and the picture scrolls. null: alone")]
    [Arg("beside", "object?", "instead of region, as the editor's \"Move maps\": {\"map\": MAP, \"side\": \"right\" (or left, above, below), \"match\": true}: put on that side of the other map; what was there is put aside. match: both made as long on the side they share")]
    [Arg("copyOf", "any?", "a new one: begun as a copy of this map, or of \"area:2C\"")]
    internal static Answer MapSet(Args a)
    {
        int folder = -1;
        if (a.Has("folder"))
        {
            var f = a["folder"];
            if (f.GetValueKind() == JsonValueKind.Number) { folder = (int)f; if (folder != 0 && W.World.Folder(folder) == null) throw new ToolException($"no folder {folder}: world_status lists them, a name makes a new one"); }
            else folder = W.World.Folders.FirstOrDefault(x => x.Name == (string)f)?.Id ?? -2;
        }
        if (folder == -2) WorldHost.Run(() => W.RemoteWorld($"New folder {a["folder"]}", w => folder = w.AddFolder((string)a["folder"], 0).Id));
        int music = -1;
        if (a.Has("music"))
        {
            if (a["music"].GetValueKind() == JsonValueKind.Number) music = a.Int("music");
            else music = Enum.TryParse<Triforge.Api.MusicTrack>((string)a["music"], true, out var t) ? (int)t : throw new ToolException("music: " + string.Join(", ", Enum.GetNames<Triforge.Api.MusicTrack>()));
        }
        int weather = a.Has("weather") ? Array.IndexOf(new[] { "none", "rain", "snow", "storm" }, a.Text("weather")) : -1;
        int set = a.Has("tileset") ? TilesetOf(a["tileset"])?.Id ?? 0 : -1;
        int look = a.Has("look") ? ProjectTools.Hex(a.Text("look")) : -1;
        FieldOverlay over = null;
        if (a.Object("overlay") is { } o)
        {
            if (!Enum.TryParse<AtmosphereKind>((string)o["Kind"], true, out var k)) throw new ToolException("overlay Kind: " + string.Join(", ", Enum.GetNames<AtmosphereKind>()));
            var d = new FieldOverlay();
            over = new(k, (int?)o["Amount"] ?? d.Amount, (int?)o["Wind"] ?? d.Wind, (int?)o["Speed"] ?? d.Speed);
        }
        int id;
        if (a.Has("map"))
        {
            id = Field(a["map"]).Id;
        }
        else if (a.Has("copyOf"))
        {
            var (kind, from) = WorldTools.MapOf(a["copyOf"]);
            id = WorldHost.Run(() => Task.FromResult(kind == MapKind.Area ? W.CopyArea(from) : kind == MapKind.Field ? W.CopyField(from) : throw new ToolException("copyOf: a map or an area")));
        }
        else
        {
            if (!a.Has("name")) throw new ToolException("A new map needs a name (map: the number or name of one that is there, to change it).");
            id = WorldHost.Run(() => Task.FromResult(W.MakeField(a.Text("name"), Math.Max(0, folder), Math.Clamp(a.Int("width", 64), WorldBook.MinWidth, WorldBook.MaxSize), Math.Clamp(a.Int("height", 64), WorldBook.MinHeight, WorldBook.MaxSize),
                look < 0 ? 0x2c : look, Math.Max(0, music), Math.Max(0, weather), Math.Max(0, set), over)));
        }
        var m = W.World.Map(id);
        WorldHost.Run(() =>
        {
            W.ChangeField(id, a.Text("name", m.Name), folder < 0 ? m.Folder : folder, a.Int("width", m.Width), a.Int("height", m.Height), look < 0 ? m.Look : look, music < 0 ? m.Music : music, weather < 0 ? m.Weather : weather, set, over);
            return Task.CompletedTask;
        });
        if (a.List("moreTilesets") is { } more)
        {
            var want = more.Select(v => TilesetOf(v)?.Id ?? 0).Where(t => t > 0 && t != W.World.Map(id).Tileset).Distinct().ToList();
            string full = null;
            WorldHost.Run(() => W.RemoteWorld($"The tilesets of {m.Name}", w =>
            {
                var at = w.Map(id);
                at.MoreTilesets?.RemoveAll(t => !want.Contains(t));
                if (at.MoreTilesets?.Count == 0) at.MoreTilesets = null;
                foreach (int t in want.Where(t => at.MoreTilesets?.Contains(t) != true)) if (!w.AddTileset(at, t)) full = w.Tileset(t).Name;
            }));
            if (full != null) throw new ToolException($"moreTilesets: no room for \"{full}\": all tilesets of a map together can have about 65,000 tiles, its first one at most {BookTileset.FirstAdded}");
        }
        if (a.Raw.ContainsKey("region"))
        {
            var g = a.Object("region");
            var at = g == null ? null : new RegionAddress((int?)g["group"] ?? 1, (int?)g["column"] ?? 0, (int?)g["row"] ?? 0, (bool?)g["open"] ?? true);
            WorldHost.Run(() => W.RemoteWorld($"The place of {m.Name}", w => w.Map(id).Region = at));
        }
        if (a.Object("beside") is { } b)
        {
            int side = Array.IndexOf(new[] { "above", "below", "left", "right" }, (string)b["side"]);
            if (side < 0) throw new ToolException("beside: side is above, below, left or right");
            int other = Field(b["map"] ?? throw new ToolException("beside: the map it goes to")).Id;
            if (other == id) throw new ToolException("beside: another map than itself");
            WorldHost.Run(() =>
            {
                W.PlaceMap(id, other, side);
                if ((bool?)b["match"] ?? false) W.MatchSizes(id, other, side);
                return Task.CompletedTask;
            });
        }
        m = W.World.Map(id);
        string joined = m.Region == null ? "" : Joined(m);
        return $"map {id} \"{m.Name}\": {m.Width} x {m.Height}, tileset {Sets(m)}, music {m.Music}{joined}";
    }

    // what the game will make of its place: which edges can be walked over, by the game's own code
    private static string Joined(BookMap m)
    {
        var next = W.World.Maps.Where(n => n.Id != m.Id && n.Region is { } r && r.Group == m.Region.Group && Math.Abs(r.Column - m.Region.Column) + Math.Abs(r.Row - m.Region.Row) == 1).ToList();
        var o = new StringBuilder();
        foreach (var n in next)
        {
            bool beside = n.Region.Row == m.Region.Row;
            string why = beside ? n.Height != m.Height ? "the heights differ: no way across" : null : n.Width != m.Width ? "the widths differ: no way across" : null;
            if (why == null && (Math.Min(m.Width, m.Height) < 32 || Math.Min(n.Width, n.Height) < 32)) why = "a map of a region is 32 x 32 at least: no way across";
            o.Append($"\n{(beside ? n.Region.Column > m.Region.Column ? "east" : "west" : n.Region.Row > m.Region.Row ? "south" : "north")}: map {n.Id} \"{n.Name}\"{(why != null ? $" ({why})" : " (open where both sides are free ground two tiles deep: tiles_get, edges)")}");
        }
        return o.Length == 0 ? "\nno map beside it in its region yet" : o.ToString();
    }

    internal static BookMap Field(JsonNode v) => WorldTools.MapOf(v) is var m && m.Kind == MapKind.Field ? W.World.Map(m.Id) : throw new ToolException("A map of the world's own is wanted here, not one of the game's: its number or name (world_status lists them).");

    [Tool("map_delete", "Deletes a map of the project's own with its events (world_undo brings it back), or a folder with all in it.", World = true)]
    [Arg("map", "any?", "number or name")]
    [Arg("folder", "integer?", "a folder's number")]
    internal static Answer MapDelete(Args a)
    {
        if (a.Has("folder"))
        {
            int f = a.Int("folder");
            var row = Nodes(W.Maps).FirstOrDefault(n => n.OwnFolder && n.Id == f) ?? throw new ToolException($"no folder {f}: world_status lists them");
            WorldHost.Run(() => W.DeleteNode(row));
        }
        else { var m = Field(a["map"]); WorldHost.Run(() => W.DeleteNode(W.Find(MapKind.Field, m.Id))); }
        return W.RemoteState;
    }

    internal static IEnumerable<MapNode> Nodes(IEnumerable<MapNode> l) => l.SelectMany(n => Nodes(n.Children).Prepend(n));

    [Tool("start_set", "Where Link starts a new game (a tile of a map or of a room made), and what he has then. Without \"with\": three hearts and nothing in his hands.", World = true)]
    [Arg("map", "any?", "a map's number or name, or \"room:200\"")]
    [Arg("x", "integer?", "tile")]
    [Arg("y", "integer?", "tile")]
    [Arg("with", "object?", "{\"hearts\": 6 (whole ones), \"magic\": 128, \"rupees\": 50, \"bombs\": 5, \"arrows\": 10, \"items\": {\"Lamp\": 1}, \"equipment\": {\"Sword\": 1, \"Shield\": 1}, \"progress\": the story's step 1-3}: in place of what he had")]
    internal static Answer StartSet(Args a)
    {
        string has = "";
        if (a.Object("with") is { } with)
        {
            Names<Triforge.Api.ItemId>(with, "items");
            Names<Triforge.Api.Equipment>(with, "equipment");
            GameDatabase.StartData start;
            try { start = with.Deserialize<GameDatabase.StartData>(new JsonSerializerOptions { UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow }); }
            catch (JsonException x) { throw new ToolException($"with: {x.Message}"); }
            // at the story's very start the game lets Link use no sword and shows no shield, whatever he has
            string step = "";
            if (start.Progress is null or 0 && start.Equipment is { } eq && (eq.GetValueOrDefault("Sword") > 0 || eq.GetValueOrDefault("Shield") > 0)) { start.Progress = 1; step = " The story begins at its step 1 (progress): before it the game lets him use no sword and no shield."; }
            WorldHost.Run(() => W.RemoteDatabaseChange("What Link starts with", g => { g.Start = start; return Task.CompletedTask; }));
            has = $" He has {with.ToJsonString()}.{step}";
            if (!a.Has("map")) return "Set." + has;
        }
        if (!a.Has("map") || !a.Has("x") || !a.Has("y")) throw new ToolException("Give map, x and y (where he starts), or \"with\" (what he has), or both.");
        var (kind, id) = WorldTools.MapOf(a["map"]);
        if (kind == MapKind.Area) throw new ToolException("He starts on a map or in a room of the world's own, not in an area of the game: world_status lists them.");
        WorldHost.Run(() => W.RemoteWorld("Link starts here", w => w.Start = new BookStart { Map = kind == MapKind.Field ? id : 0, Room = kind == MapKind.Room ? id : null, X = a.Int("x"), Y = a.Int("y") }));
        return W.StartProblem() is { } why ? $"Set, but: {why}" : $"Link starts on {a["map"]} at {a.Int("x")},{a.Int("y")}.{has}";
    }

    // the names as the game has them; one it does not know would be left out without a word
    private static void Names<T>(JsonObject o, string key) where T : struct, Enum
    {
        if (o[key] is not JsonObject given) return;
        var now = new JsonObject();
        foreach (var (k, v) in given)
            now[Enum.TryParse<T>(k, true, out var e) && Enum.IsDefined(e) ? e.ToString() : throw new ToolException($"{key}: no \"{k}\" ({string.Join(", ", Enum.GetNames<T>())})")] = v?.DeepClone();
        o[key] = now;
    }

    // ---------------------------------------------------------------- tilesets

    internal static BookTileset TilesetOf(JsonNode v)
    {
        if (v == null) return null;
        if (v.GetValueKind() == JsonValueKind.Number) return (int)v == 0 ? null : W.World.Tilesets?.FirstOrDefault(t => t.Id == (int)v) ?? throw new ToolException($"no tileset {v}: world_status lists them, tileset_set makes one");
        return W.World.Tilesets?.FirstOrDefault(t => t.Name == (string)v) ?? throw new ToolException($"no tileset \"{v}\": {string.Join(", ", (W.World.Tilesets ?? new()).Select(t => $"{t.Id} {t.Name}"))}");
    }

    /// <summary>A file to read, from the server's root.</summary>
    private static string There(string file) => Project.InsideRoot(file) is var full && File.Exists(full) ? full : throw new ToolException($"There is no file {full}.");

    private static int Columns(BookTileset t)
    {
        if (t?.Picture is not { Length: > 0 } || t.Surfaces != null) return 16;
        using var f = File.OpenRead(W.TilesetFile(t));
        var h = new byte[24];
        return f.Read(h) == 24 && h[1] == 'P' ? Math.Max(1, (h[16] << 24 | h[17] << 16 | h[18] << 8 | h[19]) / 16) : 16;
    }

    private static readonly Dictionary<string, int> kTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ground"] = 0, ["wall"] = 1, ["shallow"] = 9, ["deep"] = 8, ["hole"] = 0x20, ["grass"] = 0x40, ["thick"] = 4, ["dig"] = 0x48, ["stairs"] = 0x1d, ["ice"] = 0x0e, ["hurts"] = 0x44, ["spikes"] = 0x0d,
        ["hookshot"] = 0x27, ["ledge_up"] = 0x28, ["ledge_down"] = 0x29, ["ledge_left"] = 0x2a, ["ledge_right"] = 0x2b,
        ["ledge_up_left"] = 0x2c, ["ledge_down_left"] = 0x2d, ["ledge_up_right"] = 0x2e, ["ledge_down_right"] = 0x2f,
        ["slant_10"] = 0x10, ["slant_11"] = 0x11, ["slant_12"] = 0x12, ["slant_13"] = 0x13, ["pot"] = 0x71,
    };

    [Tool("tileset_set", "Makes a tileset of the project's own from a drawing (or replaces its picture: same tile, same place), and says what each tile does to Link. A sheet's tiles are 16 x 16. The lower layer's tiles lie under Link, the upper layer's over him: a roof's or a crown's upper part goes on the upper layer, its foot on the lower one as a wall. A transparent pixel of a LOWER tile shows the map's plain ground, not the tile below: draw ground and thing together there.", World = true)]
    [Arg("tileset", "any?", "the one to change (number or name); none: a new one")]
    [Arg("name", "string?", "its name")]
    [Arg("sprite", "string?", "a drawing of the project: its frame 0 is the sheet")]
    [Arg("png", "string?", "or a PNG file, from the server's root")]
    [Arg("types", "object?", "{ type: [tiles] }: type is ground, wall, shallow, deep, hole, grass (tall, cut), thick, dig, stairs, ice, hurts, spikes, hookshot, ledge_up/_down/_left/_right (and _up_left...), slant_10.._13, or a number 0-255; tiles are numbers, \"c,r\", \"a-b\" or [c, r, w, h]")]
    [Arg("solidAbove", "array?", "tiles that stop Link when they are on the upper layer (the whole list, for this tileset)")]
    [Arg("delete", "boolean?", "true: the tileset is taken away")]
    internal static Answer TilesetSet(Args a)
    {
        var t = TilesetOf(a["tileset"]);
        if (a.Flag("delete")) { if (t == null) throw new ToolException("tileset: which one? world_status lists them."); WorldHost.Run(() => W.RemoteWorld($"Take away the tileset {t.Name}", _ => W.RemoveTileset(t.Id))); return $"Tileset {t.Id} is gone."; }
        string png = null;
        if (a.Has("sprite"))
        {
            var d = SpriteTools.Load(a.Text("sprite"));
            if (d.W % 16 != 0 || d.H % 16 != 0) throw new ToolException($"{a.Text("sprite")} is {d.W} x {d.H}: a sheet's sides are multiples of 16");
            var bytes = Png.Write(d.Frame(0), d.W, d.H);
            png = Project.Scratch($"tilesets/{a.Text("sprite")}-{Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(bytes))[..8]}.png", bytes);
        }
        else if (a.Has("png")) png = There(a.Text("png"));
        if (t == null && png == null) throw new ToolException("A new tileset needs a picture: sprite (a drawing of the project) or png (a file in the server's root).");
        int id = WorldHost.Run(() => W.RemoteTileset(t?.Id ?? 0, png, a.Text("name")));
        t = TilesetOf(id);
        int cols = Columns(t), count = t.Types.Length;
        if (a.Object("types") is { } types || a.List("solidAbove") != null)
        {
            var set = new Dictionary<int, int>();
            foreach (var (k, v) in a.Object("types") ?? new())
            {
                int type = kTypes.TryGetValue(k, out int kt) ? kt : int.TryParse(k, out int n) && n is >= 0 and < 256 ? n : throw new ToolException($"no type \"{k}\": {string.Join(", ", kTypes.Keys)}, or 0-255");
                foreach (int i in Cells(v as JsonArray ?? throw new ToolException($"types: {k}: an array of tiles"), cols, count)) set[i] = type;
            }
            var solid = a.List("solidAbove") is { } sl ? Cells(sl, cols, count).Select(i => BookMap.OwnBase + i).ToList() : null;
            WorldHost.Run(() => W.RemoteWorld($"What the tiles of {t.Name} do", w =>
            {
                var own = w.Tilesets.First(x => x.Id == id);
                foreach (var (i, type) in set) own.Types[i] = type;
                if (solid != null) { w.UpperSolid = (w.UpperSolid ?? new()).Where(n => n < BookMap.OwnBase || n >= BookMap.KeptBase || n - BookMap.OwnBase >= count).Concat(solid).Distinct().OrderBy(n => n).ToList(); }
            }));
        }
        t = TilesetOf(id);
        return $"tileset {id} \"{t.Name}\": {count} tiles, {cols} across. {string.Join(", ", t.Types.GroupBy(x => x).OrderBy(g => g.Key).Select(g => $"{g.Count()} {TileTypes.Name(g.Key)}"))}. {(W.World.UpperSolid?.Count(n => n >= BookMap.OwnBase && n < BookMap.KeptBase) ?? 0)} stop Link above.";
    }

    private static IEnumerable<int> Cells(JsonArray l, int cols, int count)
    {
        var o = new List<int>();
        foreach (var v in l)
        {
            if (v is JsonArray { Count: 4 } r) { for (int y = 0; y < (int)r[3]; y++) for (int x = 0; x < (int)r[2]; x++) o.Add(((int)r[1] + y) * cols + (int)r[0] + x); }
            else if (v?.GetValueKind() == JsonValueKind.Number) o.Add((int)v);
            else if (v?.GetValueKind() == JsonValueKind.String && ((string)v).Split(',') is { Length: 2 } cr) o.Add(int.Parse(cr[1]) * cols + int.Parse(cr[0]));
            else if (v?.GetValueKind() == JsonValueKind.String && ((string)v).Split('-') is { Length: 2 } ab) o.AddRange(Enumerable.Range(int.Parse(ab[0]), int.Parse(ab[1]) - int.Parse(ab[0]) + 1));
            else throw new ToolException($"tiles: {v}: a number, \"c,r\", \"a-b\" or [c, r, w, h]");
        }
        foreach (int i in o) if (i < 0 || i >= count) throw new ToolException($"tile {i}: the tileset has 0 to {count - 1}");
        return o;
    }

    [Tool("tileset_get", "SHOWS a tileset with its columns and rows numbered and what each tile does (red wall, blue water, green grass...); or the game's own tiles, as an area shows them.", ReadOnly = true, World = true)]
    [Arg("tileset", "any?", "number or name; none: the game's tiles")]
    [Arg("look", "string?", "the game's: the area, hexadecimal (2C)")]
    [Arg("from", "integer?", "the first tile (0)")]
    [Arg("count", "integer?", "how many (256)")]
    [Arg("types", "boolean?", "false: only the pictures")]
    internal static Answer TilesetGet(Args a)
    {
        var t = TilesetOf(a["tileset"]);
        int from = Math.Max(0, a.Int("from")), z = 2, cols = 16;
        List<uint[]> tiles; Func<int, int[]> types;
        if (t != null)
        {
            cols = Columns(t);
            tiles = Triforge.Editor.Views.MainWindow.CutTiles(W.TilesetFile(t));
            types = i => Enumerable.Repeat(i < t.Types.Length ? t.Types[i] : 0, 4).ToArray();
        }
        else
        {
            int area = ProjectTools.Hex(a.Text("look", "2C"));
            tiles = WorldHost.Run(() => GameEngine.Run(() => Enumerable.Range(0, W.RemoteTileKinds.Count).Select(i => i >= from && i < from + Math.Clamp(a.Int("count", 256), 1, 1024) ? Triforge.Api.Game.Graphics.TilePixels((Triforge.Api.AreaId)area, i, false).ToArray() : null).ToList()));
            types = i => W.RemoteTileKinds.Types(i);
        }
        int count = Math.Min(Math.Clamp(a.Int("count", 256), 1, 1024), tiles.Count - from), rows = (count + cols - 1) / cols;
        if (count < 1) throw new ToolException($"from: 0 to {tiles.Count - 1}");
        const int left = 26, top = 12;
        var s = new Sheet(left + cols * (16 * z + 2), top + rows * (16 * z + 2), 0xff2a2430);
        for (int i = 0; i < count; i++)
        {
            int x = left + i % cols * (16 * z + 2), y = top + i / cols * (16 * z + 2);
            for (int v = 0; v < 16 * z; v += 8) for (int u = 0; u < 16 * z; u += 8) s.Rect(x + u, y + v, 8, 8, ((u + v) / 8 & 1) == 0 ? 0xff484050 : 0xff585060);
            if (tiles[from + i] is not { } p) continue;
            s.Put(p, 16, 16, x, y, z);
            if (!a.Flag("types", true)) continue;
            var ty = types(from + i);
            for (int q = 0; q < 4; q++)
                if (TileTypes.Of(ty[q]).Color is not 0 and var c) s.Frame(x + (q & 1) * 8 * z, y + (q >> 1) * 8 * z, 8 * z, 8 * z, 0xff000000 | (c & 255) << 16 | c & 0xff00 | c >> 16 & 255);
        }
        for (int c = 0; c < cols; c++) s.Text($"{c}", left + c * (16 * z + 2) + 4, 2, 0xffffffff);
        for (int r = 0; r < rows; r++) s.Text(t != null ? $"{from / cols + r}" : $"{from + r * cols}", 1, top + r * (16 * z + 2) + 12, 0xffffffff);
        return new Answer(t != null ? $"tileset {t.Id} \"{t.Name}\": tiles {from} to {from + count - 1} of {tiles.Count} (column, row at the edges)" : $"the game's tiles {from} to {from + count - 1} of {tiles.Count}").Picture(s.Png());
    }

    // ---------------------------------------------------------------- tiles

    /// <summary>A map's tilesets in a word: its own one, and those beside it.</summary>
    internal static string Sets(BookMap m) => m.MoreTilesets is { Count: > 0 } more ? $"{m.Tileset} and {string.Join(", ", more)}" : $"{m.Tileset}";

    // the tilesets a map has beside its own one: their first tile's number there
    [ThreadStatic] private static List<(BookTileset Set, int First, int Columns)> t_beside;
    private static void Beside(BookMap m) => t_beside = m == null ? new() : W.World.TilesetsOf(m).Where(s => s.First > 0).Select(s => (s.Set, s.First, Columns(s.Set))).ToList();
    private static (BookTileset Set, int First, int Columns) BesideOf(string which) => t_beside?.FirstOrDefault(s => s.Set.Id.ToString() == which || s.Set.Name == which) is { Set: not null } s ? s
        : throw new ToolException($"the map has no tileset \"{which}\" beside its own{(t_beside is { Count: > 0 } l ? ": " + string.Join(", ", l.Select(x => $"{x.Set.Id} {x.Set.Name}")) : " (map_set, moreTilesets)")}");

    private static int Tile(JsonNode v, int cols, int own)
    {
        if (v == null) return -1;
        if (v.GetValueKind() == JsonValueKind.Number) return Checked((int)v, own);
        string s = (string)v;
        if (s is "-" or "") return -1;
        try
        {
            if (s.LastIndexOf('/') is > 0 and var slash)
            {
                var (set, first, across) = BesideOf(s[..slash]);
                string at = s[(slash + 1)..];
                int k = at[0] == 's' ? int.Parse(at[1..]) : at.Split(',') is { Length: 2 } xy ? int.Parse(xy[1]) * across + int.Parse(xy[0]) : throw new FormatException();
                return k >= 0 && k < (set.Types?.Length ?? 0) ? BookMap.OwnBase + first + k : throw new ToolException($"tile {s}: tileset {set.Id} has {set.Types?.Length ?? 0} tiles, {across} across");
            }
            if (s[0] == 's') return Checked(BookMap.OwnBase + int.Parse(s[1..]), own);
            if (s.Split(',') is { Length: 2 } cr) return Checked(BookMap.OwnBase + int.Parse(cr[1]) * cols + int.Parse(cr[0]), own);
            if (s.Split(':') is { Length: 2 } ka) return BookMap.Keep(Convert.ToInt32(ka[0], 16), Checked(int.Parse(ka[1]), own));
            return Checked(int.Parse(s), own);
        }
        catch (FormatException) { throw new ToolException($"\"{s}\" is no tile. {TileHelp}"); }
    }

    private static int Checked(int t, int own) => t == -1 || t >= 0 && t < W.RemoteTileKinds.Count || t >= BookMap.OwnBase && t - BookMap.OwnBase < own || t >= BookMap.KeptBase ? t
        : throw new ToolException(t >= BookMap.OwnBase ? $"tile s{t - BookMap.OwnBase}: the map's tileset has {own} tiles{(own == 0 ? " (map_set, tileset)" : "")}" : $"tile {t}: the game has 0 to {W.RemoteTileKinds.Count - 1}");

    private static string Said(int t, int cols) => t < 0 ? "-" : t >= BookMap.KeptBase ? $"{BookMap.KeptLook(t):X}:{BookMap.GameTile(t)}" : t >= BookMap.OwnBase ? SaidOwn(t - BookMap.OwnBase, cols) : $"{t}";
    private static string SaidOwn(int n, int cols) => t_beside?.LastOrDefault(s => n >= s.First && n - s.First < (s.Set.Types?.Length ?? 0)) is { Set: not null } s ? $"{s.Set.Id}/{(n - s.First) % s.Columns},{(n - s.First) / s.Columns}" : $"{n % cols},{n / cols}";

    [Tool("tiles_get", "The tiles of a map, area or part of one as text (both layers), or which of a map's edges Link can walk over to the map beside it.", ReadOnly = true, World = true)]
    [Arg("map", "any", "number, name or \"area:2C\"")]
    [Arg("rect", "array?", "[x, y, w, h]")]
    [Arg("layer", "string?", "both by default", OneOf = new[] { "lower", "upper" })]
    [Arg("edges", "boolean?", "true: only the open borders")]
    internal static Answer TilesGet(Args a)
    {
        int key = WorldTools.Key(a["map"]);
        var m = key >= 0x100000 ? W.World.Map(key - 0x100000) : null;
        if (a.Flag("edges"))
        {
            if (m?.Region == null) throw new ToolException("this map has no place in a region: map_set, region");
            var routes = Routes();
            var mine = routes.Where(r => r.From == m.Id).GroupBy(r => (r.Side, r.To)).Select(g => $"{g.Key.Side} to map {g.Key.To}: at {Runs(g.Select(r => r.Along))}").ToList();
            return mine.Count == 0 ? "No edge is open: on both sides two tiles of free ground are needed, and no event." : string.Join("\n", mine);
        }
        var set = TilesetOf(m == null || m.Tileset == 0 ? null : JsonValue.Create(m.Tileset));
        Beside(m);
        int cols = Columns(set);
        var o = new StringBuilder();
        foreach (bool upper in new[] { false, true })
        {
            if (a.Text("layer") is { } l && l == "upper" != upper) continue;
            var t = W.RemoteTiles(key, upper);
            var r = a.List("rect");
            int x0 = Math.Clamp((int?)r?[0] ?? 0, 0, t.GetLength(1) - 1), y0 = Math.Clamp((int?)r?[1] ?? 0, 0, t.GetLength(0) - 1), w = Math.Clamp((int?)r?[2] ?? t.GetLength(1), 1, t.GetLength(1) - x0), h = Math.Clamp((int?)r?[3] ?? t.GetLength(0), 1, t.GetLength(0) - y0);
            o.Append($"{(upper ? "upper" : "lower")} layer, {x0},{y0} to {x0 + w - 1},{y0 + h - 1}:\n");
            for (int y = y0; y < y0 + h; y++) o.Append(string.Join(" ", Enumerable.Range(x0, w).Select(x => Said(t[y, x], cols)))).Append('\n');
        }
        return o.ToString();
    }

    private static string Runs(IEnumerable<int> l)
    {
        var o = new List<string>(); int a = -9, b = -9;
        foreach (int i in l.Distinct().OrderBy(i => i).Append(int.MaxValue)) { if (i == b + 1) { b = i; continue; } if (b >= 0) o.Add(a == b ? $"{a}" : $"{a}-{b}"); (a, b) = (i, i); }
        return string.Join(", ", o);
    }

    // the game's own rule on the maps as they are now (what is not saved is not in the book yet)
    private static List<(int From, Triforge.Api.Facing Side, int Along, int To)> Routes()
    {
        var now = WorldBook.FromJson(W.RemoteJson("world"));
        foreach (var m in now.Maps.Where(m => m.Region != null))
        {
            m.SetTiles(W.RemoteTiles(0x100000 + m.Id, false).Cast<int>().ToArray());
            m.Upper = BookUpper.Encode(W.RemoteTiles(0x100000 + m.Id, true).Cast<int>().ToArray());
        }
        return OpenBorders.Build(now, W.RemoteBook, JsonSerializer.Deserialize<FieldTerrain.Book>(W.RemoteMarks.ToJson()), _ => true).Paths.Select(p => (p.Key.map, p.Key.side, p.Key.along, p.Value.Map)).ToList();
    }

    [Tool("tiles_paint", "Paints tiles, one step to undo. " + TileHelp + ". Water and standing things (depth_set) stay with the ground painted under them.", World = true)]
    [Arg("map", "any", "number, name or \"area:2C\"")]
    [Arg("ops", "array", "in order, each with \"layer\": \"lower\" (default) or \"upper\": {\"fill\": [x,y,w,h], \"tile\": T}; {\"at\": [x,y], \"sheet\": [c,r,w,h]} (a piece of the tileset as it is drawn there; empty tiles are skipped; \"tileset\": ID for one beside the map's own); {\"at\": [x,y], \"tiles\": [[T...]...], \"own\": true} (own: the numbers are the tileset's; null: left as it is); {\"at\": [x,y], \"rows\": [\"##..\"], \"key\": {\"#\": T}}; {\"put\": [[x,y,T]...]}; {\"copy\": [x,y,w,h], \"at\": [x,y]} (both layers); {\"scatter\": [x,y,w,h], \"tiles\": [T...], \"chance\": 0.1, \"on\": [T...], \"seed\": 1}; {\"replace\": T, \"tile\": T, \"in\": [x,y,w,h]}")]
    internal static Answer TilesPaint(Args a)
    {
        int key = WorldTools.Key(a["map"]);
        var m = key >= 0x100000 ? W.World.Map(key - 0x100000) : null;
        var set = m == null || m.Tileset == 0 ? null : TilesetOf(JsonValue.Create(m.Tileset));
        Beside(m);
        int cols = Columns(set), own = set?.Types?.Length ?? 0;
        var layers = new[] { W.RemoteTiles(key, false), W.RemoteTiles(key, true) };
        var before = layers.Select(l => (int[,])l.Clone()).ToArray();
        int h = layers[0].GetLength(0), w = layers[0].GetLength(1), n = 0;
        HashSet<int> empty = null;
        foreach (var x in a.List("ops"))
        {
            n++;
            if (x is not JsonObject o) throw new ToolException($"op {n}: an object");
            int layer = (string)o["layer"] switch { null or "lower" => 0, "upper" => 1, var bad => throw new ToolException($"op {n}: layer \"{bad}\"") };
            void Set(int l, int px, int py, int t)
            {
                if (px < 0 || py < 0 || px >= w || py >= h) throw new ToolException($"op {n}: tile {px},{py} is outside the map ({w} x {h})");
                if (l == 0 && t < 0) throw new ToolException($"op {n}: the lower layer always has a tile");
                layers[l][py, px] = t;
            }
            int[] Rect(string name) => o[name] is JsonArray { Count: 4 } r ? r.Select(v => (int)v).ToArray() : throw new ToolException($"op {n}: \"{name}\": [x, y, w, h]");
            int[] at = o["at"] is JsonArray { Count: 2 } p ? p.Select(v => (int)v).ToArray() : null;
            try
            {
                if (o["fill"] != null) { var r = Rect("fill"); int t = Tile(o["tile"], cols, own); for (int j = 0; j < r[3]; j++) for (int i = 0; i < r[2]; i++) Set(layer, r[0] + i, r[1] + j, t); }
                else if (o["sheet"] != null && at != null)
                {
                    var r = Rect("sheet");
                    if (o["tileset"] is { } which && TilesetOf(which) is { } other && other.Id != set?.Id)
                    {
                        var (beside, first, across) = BesideOf($"{other.Id}");
                        var clear = Empty(beside);
                        for (int j = 0; j < r[3]; j++)
                            for (int i = 0; i < r[2]; i++)
                                if ((r[1] + j) * across + r[0] + i is var k && !clear.Contains(k))
                                    Set(layer, at[0] + i, at[1] + j, k >= 0 && k < beside.Types.Length ? BookMap.OwnBase + first + k : throw new ToolException($"op {n}: sheet: tileset {other.Id} has {beside.Types.Length} tiles, {across} across"));
                        continue;
                    }
                    empty ??= Empty(set);
                    for (int j = 0; j < r[3]; j++) for (int i = 0; i < r[2]; i++) { int k = (r[1] + j) * cols + r[0] + i; if (!empty.Contains(k)) Set(layer, at[0] + i, at[1] + j, Checked(BookMap.OwnBase + k, own)); }
                }
                else if (o["tiles"] is JsonArray rows && at != null)
                {
                    bool mine = (bool?)o["own"] ?? false;
                    for (int j = 0; j < rows.Count; j++)
                        for (int i = 0; i < rows[j].AsArray().Count; i++)
                            if (rows[j][i] is { } v) Set(layer, at[0] + i, at[1] + j, mine && v.GetValueKind() == JsonValueKind.Number ? (int)v < 0 ? -1 : Checked(BookMap.OwnBase + (int)v, own) : Tile(v, cols, own));
                }
                else if (o["rows"] is JsonArray text && at != null)
                {
                    var k = o["key"] as JsonObject ?? throw new ToolException($"op {n}: key");
                    for (int j = 0; j < text.Count; j++) { string line = (string)text[j]; for (int i = 0; i < line.Length; i++) if (k.TryGetPropertyValue(line[i].ToString(), out var v)) Set(layer, at[0] + i, at[1] + j, Tile(v, cols, own)); }
                }
                else if (o["put"] is JsonArray put) foreach (var c in put) Set(layer, (int)c[0], (int)c[1], Tile(c[2], cols, own));
                else if (o["copy"] != null && at != null)
                {
                    var r = Rect("copy");
                    var from = layers.Select(l => (int[,])l.Clone()).ToArray();
                    for (int l = 0; l < 2; l++) for (int j = 0; j < r[3]; j++) for (int i = 0; i < r[2]; i++) Set(l, at[0] + i, at[1] + j, from[l][r[1] + j, r[0] + i]);
                }
                else if (o["scatter"] != null)
                {
                    var r = Rect("scatter");
                    var of = o["tiles"].AsArray().Select(v => Tile(v, cols, own)).ToArray();
                    var on = (o["on"] as JsonArray)?.Select(v => Tile(v, cols, own)).ToHashSet();
                    var random = new Random((int?)o["seed"] ?? 1);
                    double chance = (double?)o["chance"] ?? 0.1;
                    for (int j = 0; j < r[3]; j++) for (int i = 0; i < r[2]; i++) if (random.NextDouble() < chance && (on == null || on.Contains(layers[layer][r[1] + j, r[0] + i]))) Set(layer, r[0] + i, r[1] + j, of[random.Next(of.Length)]);
                }
                else if (o.ContainsKey("replace"))
                {
                    var r = o["in"] != null ? Rect("in") : new[] { 0, 0, w, h };
                    int was = Tile(o["replace"], cols, own), to = Tile(o["tile"], cols, own);
                    for (int j = r[1]; j < r[1] + r[3]; j++) for (int i = r[0]; i < r[0] + r[2]; i++) if (layers[layer][j, i] == was) Set(layer, i, j, to);
                }
                else throw new ToolException($"op {n}: fill, at + sheet / tiles / rows, put, copy, scatter or replace");
            }
            catch (IndexOutOfRangeException) { throw new ToolException($"op {n}: outside the map ({w} x {h})"); }
        }
        int changed = 0;
        for (int l = 0; l < 2; l++) for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (layers[l][y, x] != before[l][y, x]) changed++;
        if (changed == 0) return "Nothing changed: the tiles were like that.";
        bool low = !Same(layers[0], before[0]), up = !Same(layers[1], before[1]);
        WorldHost.Run(() => W.RemotePaint($"Paint {a["map"]}", key, low ? layers[0] : null, up ? layers[1] : null, m == null ? null : d => Follow(d, m, before, layers)));
        return $"{changed} tiles painted.";
    }

    private static bool Same(int[,] a, int[,] b) => a.Cast<int>().SequenceEqual(b.Cast<int>());

    private static HashSet<int> Empty(BookTileset t) => t == null ? throw new ToolException("the map has no tileset: map_set, tileset")
        : Triforge.Editor.Views.MainWindow.CutTiles(W.TilesetFile(t)).Select((p, i) => (p, i)).Where(x => x.p.All(c => c >> 24 == 0)).Select(x => x.i).ToHashSet();

    internal static string MarkKey(BookMap m, int layer) => $"{0x100000 + m.Id}/{layer}/{m.Width}/{m.Height}";

    // the marks of the cells painted: with a new ground they go on, with another tile above they are gone
    private static void Follow(DecorBook d, BookMap m, int[][,] was, int[][,] now)
    {
        if (!d.Depth.TryGetValue(MarkKey(m, 0), out var marks)) return;
        foreach (var (pos, k) in marks.ToList())
        {
            int x = pos & 0xffff, y = pos >> 16;
            if (x >= m.Width || y >= m.Height) continue;
            if (now[1][y, x] != was[1][y, x] && now[1][y, x] != k.Detail && now[1][y, x] != k.Crown) { marks.Remove(pos); continue; }
            if (now[0][y, x] != was[0][y, x] && k.Tile == was[0][y, x]) marks[pos] = k with { Tile = now[0][y, x], Under = k.Under == k.Tile ? now[0][y, x] : k.Under };
        }
        if (marks.Count == 0) d.Depth.Remove(MarkKey(m, 0));
    }

    [Tool("depth_set", "Gives tiles of a project map their depth. standing: a thing of the tileset put up on the map so that Link goes BEHIND it above its foot and in front of it below (trees, houses, posts, statues). water: own water tiles that move, with their finer edges. Shown by world_picture as drawn; the order is seen in play.", World = true)]
    [Arg("map", "any", "number or name")]
    [Arg("standing", "array?", "[{\"at\": [x,y], \"sheet\": [c,r,w,h], \"foot\": ROW, \"name\": \"oak1\"}]: the tileset's piece put on the upper layer with its top left at x,y; foot: the map's tile row where it touches the ground (default the last row of the piece): Link's feet above it are behind the whole thing. What stops Link is the lower layer's tiles: paint its base there as a wall")]
    [Arg("water", "array?", "[{\"rect\": [x,y,w,h], \"edges\": {T: \"8811\"}}]: the own tiles of the lower layer there become moving water (its blue pixels); edges: what the four quarters of a tile are (top left, top right, bottom left, bottom right: 0 ground, 1 wall, 8 deep, 9 shallow)")]
    [Arg("clear", "array?", "[x,y,w,h]: standing things whose cells are in it, and water, are taken away (their upper tiles too)")]
    internal static Answer DepthSet(Args a)
    {
        var m = Field(a["map"]);
        var set = m.Tileset == 0 ? null : TilesetOf(JsonValue.Create(m.Tileset));
        Beside(m);
        int cols = Columns(set), own = set?.Types?.Length ?? 0, key = 0x100000 + m.Id;
        var (low, up) = (W.RemoteTiles(key, false), W.RemoteTiles(key, true));
        var put = new Dictionary<int, Mark>();
        var gone = new HashSet<int>();
        int things = 0, wet = 0;
        var old = W.RemoteMarks.Depth.GetValueOrDefault(MarkKey(m, 0)) ?? new();
        if (a.List("clear") is { } c)
        {
            bool In(int pos) => (pos & 0xffff) is var x && pos >> 16 is var y && x >= (int)c[0] && y >= (int)c[1] && x < (int)c[0] + (int)c[2] && y < (int)c[1] + (int)c[3];
            var names = old.Where(k => In(k.Key) && k.Value.Stamp != null).Select(k => k.Value.Stamp).ToHashSet();
            foreach (var (pos, k) in old) if (In(pos) || k.Stamp != null && names.Contains(k.Stamp)) { gone.Add(pos); if ((pos & 0xffff) < m.Width && pos >> 16 < m.Height) up[pos >> 16, pos & 0xffff] = -1; }
        }
        var taken = old.Where(k => !gone.Contains(k.Key) && k.Value.Stamp != null).Select(k => k.Value.Stamp).ToHashSet();
        if (a.List("standing") is { } standing)
        {
            var empty = Empty(set);
            foreach (var s in standing.Select(x => x as JsonObject ?? throw new ToolException("standing: objects")))
            {
                int x0 = (int)s["at"][0], y0 = (int)s["at"][1];
                var r = s["sheet"]?.AsArray().Select(v => (int)v).ToArray() ?? throw new ToolException("standing: sheet: [c, r, w, h]");
                int foot = (int?)s["foot"] is { } f ? f + 1 : y0 + r[3];
                string name = (string)s["name"] ?? $"thing {x0},{y0}";
                for (int i = 2; !taken.Add(name); i++) name = $"{(string)s["name"] ?? "thing"} {i}";
                for (int j = 0; j < r[3]; j++)
                    for (int i = 0; i < r[2]; i++)
                    {
                        int k = (r[1] + j) * cols + r[0] + i, x = x0 + i, y = y0 + j;
                        if (empty.Contains(k)) continue;
                        if (x < 0 || y < 0 || x >= m.Width || y >= m.Height) continue;   // (cut by the map's edge)
                        int t = Checked(BookMap.OwnBase + k, own), pos = y << 16 | x;
                        up[y, x] = t;
                        put[pos] = new Mark(low[y, x], foot, "wild:tree", name, Under: low[y, x], Crown: t, Detail: t);
                    }
                things++;
            }
        }
        if (a.List("water") is { } water)
            foreach (var s in water)
            {
                var r = s["rect"].AsArray().Select(v => (int)v).ToArray();
                var edges = (s["edges"] as JsonObject ?? new()).ToDictionary(e => Tile(JsonValue.Create(e.Key), cols, own), e => (string)e.Value is { Length: 4 } q && q.All(ch => "0189".Contains(ch)) ? (q[0] - '0') | (q[1] - '0') << 4 | (q[2] - '0') << 8 | (q[3] - '0') << 12 : throw new ToolException($"edges: \"{e.Value}\": four of 0 1 8 9"));
                for (int y = r[1]; y < r[1] + r[3]; y++)
                    for (int x = r[0]; x < r[0] + r[2]; x++)
                    {
                        if (x < 0 || y < 0 || x >= m.Width || y >= m.Height || low[y, x] < BookMap.OwnBase || low[y, x] >= BookMap.KeptBase) continue;
                        int pos = y << 16 | x;
                        if (put.ContainsKey(pos) || up[y, x] >= 0 && up[y, x] != low[y, x]) continue;   // (something lies over it)
                        up[y, x] = low[y, x];
                        put[pos] = new Mark(low[y, x], 0, "auto:lake", null, Under: low[y, x], Detail: low[y, x], Bank: 0, Surface: edges.GetValueOrDefault(low[y, x], -1));
                        wet++;
                    }
            }
        if (put.Count == 0 && gone.Count == 0) return "Nothing to do there.";
        WorldHost.Run(() => W.RemotePaint($"Depth on {m.Name}", key, null, up, d =>
        {
            if (!d.Depth.TryGetValue(MarkKey(m, 0), out var marks)) d.Depth[MarkKey(m, 0)] = marks = new();
            foreach (int pos in gone) marks.Remove(pos);
            foreach (var (pos, k) in put) marks[pos] = k;
            if (marks.Count == 0) d.Depth.Remove(MarkKey(m, 0));
        }));
        return $"{things} standing thing(s), {wet} water tile(s){(gone.Count > 0 ? $", {gone.Count} cells cleared" : "")}.";
    }

    [Tool("map_tiles", "Lays a whole project map from a JSON file a script of yours wrote (for worlds that are drawn and laid out by code; for a few tiles take tiles_paint). Its marks of depth, water and collision are laid anew too.", World = true)]
    [Arg("map", "any", "number or name")]
    [Arg("file", "string", "from the server's root: {\"lower\": [[n]], \"upper\": [[n or -1]], \"cells\": [{\"at\": [x,y], ...}]}: rows of the map's size, n a tile of its own tileset. A cell's \"depth\": its upper tile stands up, its foot so many tile rows under the tile's top (0-7), or 256 digits, one a pixel, where things overlap; \"name\": the thing it belongs to; \"solid\": \"1100\": its four quarters (top left, top right, bottom left, bottom right: 0 free, 1 wall, 8 deep, 9 shallow); \"water\": true: its lower tile moves; \"plant\": 4 a bush, 9 a rock: its upper tile can be cut or lifted")]
    internal static Answer MapTiles(Args a)
    {
        var m = Field(a["map"]);
        var set = m.Tileset == 0 ? throw new ToolException("the map has no tileset: map_set tileset") : TilesetOf(JsonValue.Create(m.Tileset));
        int own = set.Types.Length, key = 0x100000 + m.Id;
        var o = JsonNode.Parse(File.ReadAllText(There(a.Text("file")))) as JsonObject ?? throw new ToolException($"{a.Text("file")} holds no object: {{\"lower\": [[..]], \"upper\": [[..]], \"cells\": [..]}} is wanted.");
        int[,] Layer(string name)
        {
            var rows = o[name]?.AsArray() ?? throw new ToolException($"\"{name}\" is missing in the file: {m.Height} rows of {m.Width} tiles.");
            if (rows.Count != m.Height || rows.Any(r => r.AsArray().Count != m.Width)) throw new ToolException($"{name}: {m.Height} rows of {m.Width} tiles are wanted, the map's size (map_set changes it).");
            var t = new int[m.Height, m.Width];
            for (int y = 0; y < m.Height; y++)
                for (int x = 0; x < m.Width; x++)
                    t[y, x] = (int)rows[y][x] is var n && n < 0 ? -1 : n < own ? BookMap.OwnBase + n : throw new ToolException($"{name} {x},{y}: tile {n}, the tileset has {own}");
            return t;
        }
        int[,] low = Layer("lower"), up = Layer("upper");
        var marks = new Dictionary<int, Mark>();
        int stands = 0, wet = 0, solid = 0, plants = 0;
        foreach (var n in o["cells"]?.AsArray() ?? new())
        {
            int x = (int)n["at"][0], y = (int)n["at"][1];
            if (x < 0 || y < 0 || x >= m.Width || y >= m.Height) throw new ToolException($"cell {x},{y} is outside");
            int l = low[y, x], u = up[y, x], surface = -1;
            if ((string)n["solid"] is { } q)
            {
                if (q.Length != 4 || q.Any(c => !"0189".Contains(c))) throw new ToolException($"cell {x},{y}: solid \"{q}\"");
                surface = (q[0] - '0') | (q[1] - '0') << 4 | (q[2] - '0') << 8 | (q[3] - '0') << 12;
                solid++;
            }
            int rise = surface >= 0 ? 1 : 0;
            Mark k;
            if (n["depth"] is { } d)
            {
                if (u < 0) throw new ToolException($"cell {x},{y}: depth, but nothing on the upper layer");
                var by = d.GetValueKind() == JsonValueKind.Number ? new[] { (byte)(int)d } : ((string)d).Select(c => (byte)(c - '0')).ToArray();
                if (by.Length is not (1 or 256) || by.Any(v => v > 7 || y + v > m.Height)) throw new ToolException($"cell {x},{y}: depth is 0-7 (not under the map), or 256 of them");
                k = new Mark(l, y + by.Max(), "wild:tree", (string)n["name"] ?? $"thing {x},{y}", Under: l, Crown: u, Detail: u, Surface: surface, Rise: rise) { TreeDepth = by };
                stands++;
            }
            else if (n["plant"] is { } plant) { k = new Mark(l, 0, "wild:plant", null, Under: l, Detail: u, Plant: (int)plant); plants++; }
            else if ((bool?)n["water"] == true) { up[y, x] = l; k = new Mark(l, 0, "auto:lake", null, Under: l, Detail: l, Bank: 0, Surface: surface); wet++; }
            else k = new Mark(l, 0, null, null, Under: l, Surface: surface, Rise: rise);
            marks[y << 16 | x] = k;
        }
        WorldHost.Run(() => W.RemotePaint($"Lay {m.Name}", key, low, up, d => { if (marks.Count > 0) d.Depth[MarkKey(m, 0)] = marks; else d.Depth.Remove(MarkKey(m, 0)); }));
        return $"{m.Name}: {m.Width} x {m.Height} tiles, {stands} standing, {solid} with their own collision, {wet} of moving water, {plants} plants to cut or lift.";
    }
}
