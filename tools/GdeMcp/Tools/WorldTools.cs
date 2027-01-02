using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using GdeMcp.Art;
using GdeMcp.Bridge;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace GdeMcp;

/// <summary>A world of the project's own: a GD Editor project in a folder (made here, opened, saved, checked, played).</summary>
internal static class WorldTools
{
    private const string Dat = "zelda3_assets.dat", Tables = "zelda3_assets.tables";
    internal static Triforge.Editor.Views.MainWindow W => WorldHost.W;

    private static string FolderOf(string given, bool made)
    {
        string at = given ?? (Project.IsOpen ? "World" : throw new ToolException(made ? $"folder: which world? {There()}" : "folder: a new folder's name for it, like \"My World\" (made in the server's root, as no project is open)."));
        return Project.IsOpen && !at.Contains('/') && !at.Contains('\\') && (given == null || !Directory.Exists(Project.InsideRoot(at))) ? Project.PathOf(at) : made ? Project.Known(at) : Project.InsideRoot(at);
    }

    /// <summary>The worlds that can be opened, for a message.</summary>
    private static string There()
    {
        string Name(string at) { try { return (string)Rom(Path.Combine(Settings.Root, at))?["name"] is { } n ? $" \"{n}\"" : ""; } catch (Exception e) when (e is IOException or JsonException or InvalidOperationException) { return ""; } }
        var l = Project.Holding(Dat).Where(f => Path.Combine(Settings.Root, f) is var at && (Project.InRoot(at) ? !f.EndsWith(".original") : Edited(at))).Take(40).Select(f => f + Name(f)).ToList();
        return l.Count == 0 ? "There is none yet: world_create makes one." : "There are: " + string.Join(", ", l);
    }

    private static JsonObject Rom(string folder) => File.Exists(Path.Combine(folder, "rom.json")) ? JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "rom.json")), new() { PropertyNameCaseInsensitive = true }, Project.Loose) as JsonObject : null;

    /// <summary>A project of somebody's, not the game's data as the launcher made it from a ROM.</summary>
    internal static bool Edited(string folder)
    {
        try { return File.Exists(Path.Combine(folder, WorldBook.FileName)) || Rom(folder)?["edited"] is JsonValue v && v.TryGetValue(out bool yes) && yes; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or ArgumentException) { return false; }
    }

    /// <summary>A world that is written to where it lies: never the game's own data, never one that is open elsewhere.</summary>
    internal static string Free(string folder)
    {
        if (!Project.InRoot(folder) && !Edited(folder)) throw new ToolException($"{folder} is the game as the ROM makes it, no project: it stays as it is. world_create with kind \"game\" makes a copy of the game to change.");
        string who = null;
        try
        {
            if (int.TryParse(File.ReadAllText(Path.Combine(folder, "editor.lock")).Trim(), out int pid) && pid != WorldLink.Pid)
            {
                using var p = Process.GetProcessById(pid);
                who = p.ProcessName.StartsWith("TriforgeEditor", StringComparison.OrdinalIgnoreCase) ? "the GD Editor: the person saves and closes it there" : p.ProcessName.StartsWith("gde-mcp", StringComparison.OrdinalIgnoreCase) ? "another chat of an AI app: world_save and world_close there" : null;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException) { }   // (no lock, or its program has ended)
        return who == null ? folder : throw new ToolException($"{folder} is open in {who}, then this again. (If it is not: delete editor.lock in that folder.)");
    }

    [Tool("world_create", "Makes a new GD Editor project (a world: maps, tilesets, events, rooms, dungeons, the database) and opens it. \"empty\": nothing of the game's own world is in it, a game of your own begins with one map; \"game\": the game's world, to change. Creatures with moves of their own (creature_set) are a mod's and do not come into a world; their looks do (look_set).", Half = "world")]
    [Arg("name", "string", "the world's name")]
    [Arg("kind", "string?", "empty (default) or game", OneOf = new[] { "empty", "game" })]
    [Arg("width", "integer?", "the first map's tiles across, 16 to 256 (64)")]
    [Arg("height", "integer?", "and down, 15 to 256 (64)")]
    [Arg("folder", "string?", "a new folder in the open project (default World), or from the server's root")]
    internal static Answer Create(Args a)
    {
        string folder = FolderOf(a.Text("folder"), false);
        if (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any()) throw new ToolException($"{folder} is not empty: world_open opens a world that is there; or take another folder.");
        Setup.Need("assets");
        string from = Path.GetDirectoryName(Settings.Assets), original = folder + ".original";
        // the game data it is made from, kept beside it as the launcher keeps a ROM's (the editor compares with it); neither is ever given away
        var rom = File.Exists(Path.Combine(from, "rom.json")) ? JsonNode.Parse(File.ReadAllText(Path.Combine(from, "rom.json"))) as JsonObject : null;
        rom ??= new() { ["sha1"] = "original", ["name"] = "Game data", ["label"] = "USA", ["language"] = "us", ["builder"] = 20 };
        foreach (string to in new[] { original, folder })
        {
            Directory.CreateDirectory(to);
            File.Copy(Settings.Assets, Path.Combine(to, Dat), true);
            string t = Path.Combine(from, Path.GetFileNameWithoutExtension(Settings.Assets) + ".tables");
            if (File.Exists(t)) File.Copy(t, Path.Combine(to, Tables), true);
        }
        foreach (string k in rom.Select(p => p.Key).Where(k => k.ToLowerInvariant() is "edited" or "base").ToList()) rom.Remove(k);
        File.WriteAllText(Path.Combine(original, "rom.json"), rom.ToJsonString(Project.Indented));
        var own = (JsonObject)rom.DeepClone();
        foreach (string k in own.Select(p => p.Key).Where(k => k.ToLowerInvariant() is "sha1" or "name").ToList()) own.Remove(k);
        own["sha1"] = Guid.NewGuid().ToString("N"); own["name"] = a.Text("name"); own["edited"] = true; own["base"] = Path.GetFileName(original);
        File.WriteAllText(Path.Combine(folder, "rom.json"), own.ToJsonString(Project.Indented));
        int w = Math.Clamp(a.Int("width", 64), WorldBook.MinWidth, WorldBook.MaxSize), h = Math.Clamp(a.Int("height", 64), WorldBook.MinHeight, WorldBook.MaxSize);
        var world = new JsonObject { ["Version"] = 1, ["Kind"] = a.Text("kind") == "game" ? "Game" : "Empty", ["Name"] = a.Text("name"), ["NextMapId"] = 1, ["NextFolderId"] = 1 };
        if (a.Text("kind") != "game")
        {
            world["Maps"] = new JsonArray(new JsonObject { ["Id"] = 1, ["Name"] = "Field", ["Folder"] = 0, ["Width"] = w, ["Height"] = h, ["Look"] = 0x2c });
            world["Start"] = new JsonObject { ["Map"] = 1, ["X"] = w / 2, ["Y"] = h / 2 };
            world["NextMapId"] = 2;
        }
        File.WriteAllText(Path.Combine(folder, WorldBook.FileName), world.ToJsonString(Project.Indented));
        if (Project.IsOpen && File.Exists(Project.PathOf(".gitignore")) && Path.GetRelativePath(Project.Folder, folder) is var rel && !rel.StartsWith("..") && !File.ReadAllText(Project.PathOf(".gitignore")).Contains(rel + ".original"))
            File.AppendAllText(Project.PathOf(".gitignore"), $"# the game's own data (from a ROM): never given away\n/{rel}.original/\n/{rel}/*.dat\n/{rel}/*.tables\n/{rel}/backups/\n");
        return Opened(folder);
    }

    [Tool("world_open", "Opens a GD Editor project in the editor this server holds (not shown). One at a time; unsaved changes of the one before are kept as its recovery copy.", Half = "world")]
    [Arg("folder", "string?", "its folder in the open project (default World), or from the server's root; or the full path of one in the config's \"folders\" (a project of the launcher's)")]
    internal static Answer Open(Args a)
    {
        string folder = FolderOf(a.Text("folder"), true);
        if (!File.Exists(Path.Combine(folder, Dat))) throw new ToolException($"{folder} is no world (no {Dat} in it). {There()}");
        return Opened(Free(folder));
    }

    private static Answer Opened(string folder)
    {
        WorldLink.Open(folder);
        var r = WorldLink.Call("world_status", new());
        var answer = new Answer();
        foreach (var c in r["content"].AsArray()) answer.Content.Add(c.DeepClone());
        return answer;
    }

    [Tool("world_close", "Closes the world open (save it first with world_save: what is not saved stays as its recovery copy).", Half = "world")]
    internal static Answer Close(Args a) { if (WorldLink.Folder is not { } f) return "No world is open."; WorldLink.Close(); return $"Closed: {f}"; }

    [Tool("world_status", "The world open: its maps, places, tilesets, start, what is not saved, and what the editor says.", ReadOnly = true, World = true)]
    internal static Answer StatusTool(Args a) => Status();

    internal static string Status()
    {
        var w = W.World;
        var o = new StringBuilder($"\"{w.Name}\" ({w.Kind.ToString().ToLowerInvariant()}) in {WorldHost.Folder}{(W.RemoteUnsaved ? ", changes NOT saved" : "")}\n");
        o.Append($"start: {(w.Start == null ? "the game's" : w.Start.Room is { } r ? $"room {r:X} at {w.Start.X},{w.Start.Y}" : $"map {w.Start.Map} at {w.Start.X},{w.Start.Y}")}\n");
        foreach (var f in w.Folders) o.Append($"folder {f.Id} \"{f.Name}\"{(f.Parent != 0 ? $" in {f.Parent}" : "")}\n");
        foreach (var m in w.Maps)
        {
            string key = EventBook.FieldKey(m.Id);
            o.Append($"map {m.Id} \"{m.Name}\" {m.Width} x {m.Height}{(m.Folder != 0 ? $", folder {m.Folder}" : "")}, tileset {MapTools.Sets(m)}, look {m.Look:X}{(m.Region is { } g ? $", region {g.Group} ({g.Column},{g.Row}{(g.Open ? ", open" : "")})" : "")}, {W.RemoteBook.Events.Count(e => e.Map == key)} events\n");
        }
        foreach (var t in w.Tilesets ?? new()) o.Append($"tileset {t.Id} \"{t.Name}\", {t.Types?.Length ?? 0} tiles\n");
        foreach (var p in W.RemotePlaces.Places) o.Append($"place {p.Id} \"{p.Name}\" ({p.Kind}): rooms {string.Join(", ", W.RemotePlaces.Rooms.Where(x => x.Place == p.Id).Select(x => $"{x.Id:X}{(string.IsNullOrEmpty(x.Name) ? "" : $" \"{x.Name}\"")}"))}\n");
        o.Append($"common events: {W.RemoteBook.Common.Count}\n");
        return o.Append(EditorTools.State()).ToString();
    }

    [Tool("world_save", "Saves the world, as the editor does (the version before goes into its backups).", World = true)]
    internal static Answer Save(Args a)
    {
        bool ok = WorldHost.Run(() => Task.FromResult(W.Save()));
        return ok ? "Saved. " + W.RemoteState : throw new ToolException($"Not saved: {W.RemoteState}\nNothing is lost: the work is still open. Put that right, then world_save again.");
    }

    [Tool("world_undo", "Takes back the last changes of the world (or puts them on again), one step for each tool's call or hand's action.", World = true)]
    [Arg("times", "integer?", "how many (1)")]
    [Arg("redo", "boolean?", "true: forward")]
    internal static Answer Undo(Args a)
    {
        bool back = !a.Flag("redo");
        var said = new List<string>();
        for (int i = 0; i < Math.Max(1, a.Int("times", 1)) && W.UndoLabel(back) is { } l; i++) { WorldHost.Run(() => W.UndoStep(back)); said.Add(l); }
        return said.Count == 0 ? $"Nothing to {(back ? "undo" : "redo")}." : $"{(back ? "Taken back" : "On again")}: {string.Join("; ", said)}";
    }

    [Tool("world_check", "The editor's own check of the whole world: doors that lead nowhere, events that cannot be reached, missing pictures... with its repairs; and data, names and doors that do nothing in the game.", World = true)]
    [Arg("fix", "array?", "numbers of the list to repair as the editor offers")]
    internal static Answer Check(Args a)
    {
        var found = WorldHost.Run(() => W.Problems());
        if (a.List("fix") is { Count: > 0 } fix)
        {
            foreach (int n in fix.Select(x => (int)x))
            {
                var p = n >= 1 && n <= found.Count ? found[n - 1] : throw new ToolException($"fix: there is no number {n} in the list ({(found.Count == 0 ? "it is empty" : $"1 to {found.Count}")}): world_check without \"fix\" shows it.");
                if (p.Fix == null) throw new ToolException($"{n}: the editor has no repair for \"{p.Title}\": change it yourself.");
                WorldHost.Run(p.Fix);
            }
            found = WorldHost.Run(() => W.Problems());
        }
        // what the editor's list does not look at: names and numbers that stand for nothing, files that are not there, plans, routes, sounds, doors off their wall
        var more = Checks.World();
        string rest = string.Concat(more.Take(80).Select(x => "\n" + x)) + (more.Count > 80 ? $"\n... ({more.Count} of these)" : "");
        string list = string.Join("\n", found.Take(120).Select((p, i) => $"{i + 1}. {p.Group}: {p.Title}. {p.Detail}{(p.Fix != null ? " (it can repair this)" : "")}")) + rest;
        return list == "" ? "Nothing wrong found." : list.TrimStart('\n');
    }

    [Tool("world_find", "Finds words in the whole world: events, texts, maps, rooms, the database (the editor's Find in the project). Or lists every change against the game (its What was changed).", ReadOnly = true, World = true)]
    [Arg("text", "string?", "what to find; none: the changes")]
    internal static Answer Find(Args a)
    {
        var rows = a.Has("text") ? W.Found(a.Text("text")) : WorldHost.Run(() => W.Changes());
        return rows.Count == 0 ? "Nothing." : string.Join("\n", rows.Take(200).Select(r => $"{r.Group}: {r.Title}{(string.IsNullOrEmpty(r.Detail) ? "" : " - " + Named(r.Title, r.Detail))}"));
    }

    // (the editor's list calls a map of the project's own by the name of the game's area with its number)
    private static string Named(string title, string detail)
    {
        foreach (var e in W.RemoteBook.Events.Where(e => e.Map.StartsWith("map:")).OrderByDescending(e => e.Name.Length))
            if (MapOf(e.Map) is var (_, id) && MapCatalog.AreaName(id) is var wrong && detail.StartsWith(wrong) && (e.Name == "" ? $"Event {e.Id}" : e.Name) is var name && (title.EndsWith(name) || detail.Contains(name)))
                return $"map {id} \"{W.World.Map(id).Name}\"{detail[wrong.Length..]}";
        return detail;
    }

    // ---------------------------------------------------------------- maps by name

    /// <summary>"3" or 3: the project's map; "area:2C", "room:104": the game's.</summary>
    internal static (MapKind Kind, int Id) MapOf(JsonNode v)
    {
        string s = v?.GetValueKind() == JsonValueKind.Number ? v.ToJsonString() : (string)v;
        (MapKind Kind, int Id) m;
        try
        {
            m = s == null ? (MapKind.Field, -1) : s.StartsWith("area:") ? (MapKind.Area, Convert.ToInt32(s[5..], 16)) : s.StartsWith("room:") ? (MapKind.Room, Convert.ToInt32(s[5..], 16))
                : int.TryParse(s, out int n) ? (MapKind.Field, n) : (MapKind.Field, Field(s));
        }
        catch (FormatException) { m = (MapKind.Field, -1); }
        if (m.Kind == MapKind.Field && W.World.Map(m.Id) == null) throw new ToolException($"No map \"{s}\": a map's number or name ({string.Join(", ", W.World.Maps.Select(x => $"{x.Id} {x.Name}"))}), \"area:2C\" or \"room:104\" (hexadecimal, the game's).");
        if (m.Kind == MapKind.Room && !W.RemoteHasRoom(m.Id)) throw new ToolException($"No room {m.Id:X}: game_list, maps, has the game's; world_status those made here.");
        if (m.Kind == MapKind.Area && m.Id is < 0 or > 0x9f) throw new ToolException("area: 00 to 9F, hexadecimal (game_list, maps).");
        return m;
    }

    // "map:1F" as the events have it, a name, "map:" and a name
    private static int Field(string s)
    {
        int? Called(string x) => (W.World.Maps.FirstOrDefault(m => m.Name == x) ?? W.World.Maps.FirstOrDefault(m => string.Equals(m.Name, x, StringComparison.OrdinalIgnoreCase)))?.Id;
        if (!s.StartsWith("map:")) return Called(s) ?? -1;
        return int.TryParse(s[4..], System.Globalization.NumberStyles.HexNumber, null, out int n) && W.World.Map(n) != null ? n : Called(s[4..]) ?? -1;
    }

    internal static int Key(JsonNode map) => MapOf(map) is var m && m.Kind == MapKind.Field ? 0x100000 + m.Id : m.Kind == MapKind.Area ? m.Id : throw new ToolException("A room has pieces, not tiles: room_get, room_set.");
    internal static string EventKey(JsonNode map) => MapOf(map) is var m && m.Kind == MapKind.Field ? EventBook.FieldKey(m.Id) : EventBook.MapKey(m.Kind == MapKind.Room, m.Id);

    [Tool("world_picture", "SHOWS a map, area or room of the world as the game draws it (both layers), with a grid of tile numbers and the events if asked. Look at it after every change.", ReadOnly = true, World = true)]
    [Arg("map", "any", "the map's number or name, \"area:2C\", \"room:104\"")]
    [Arg("crop", "array?", "[x, y, w, h] in tiles")]
    [Arg("zoom", "integer?", "1 to 6 (default: as big as fits)")]
    [Arg("grid", "boolean?", "true: lines every tile, numbers every 4")]
    [Arg("events", "boolean?", "true: the events marked with their numbers")]
    [Arg("walls", "boolean?", "true: what stops Link in red, water blue, ledges orange")]
    [Arg("name", "string?", "also kept as a file of this name (.gde/previews)")]
    internal static Answer Picture(Args a)
    {
        var (kind, id) = MapOf(a["map"]);
        var p = WorldHost.Run(() => W.RemotePicture(kind, id)) ?? throw new ToolException("The game shows nothing there: world_status lists the world's maps and rooms.");
        var (px, pw, ph) = WorldHost.Pixels(p);
        int tw = pw / 16, th = ph / 16;
        var c = a.List("crop");
        int cx = Math.Clamp((int?)c?[0] ?? 0, 0, tw - 1), cy = Math.Clamp((int?)c?[1] ?? 0, 0, th - 1), cw = Math.Clamp((int?)c?[2] ?? tw, 1, tw - cx), ch = Math.Clamp((int?)c?[3] ?? th, 1, th - cy);
        if (a.Flag("walls") && kind != MapKind.Room) Walls(px, pw, kind, id);
        int z = a.Has("zoom") ? Math.Clamp(a.Int("zoom"), 1, 6) : Math.Clamp(1400 / (Math.Max(cw, ch) * 16), 1, 4);
        var s = new Sheet(cw * 16 * z, ch * 16 * z, 0xff000000);
        for (int y = 0; y < s.H; y++) for (int x = 0; x < s.W; x++) s.Px[y * s.W + x] = px[(cy * 16 + y / z) * pw + cx * 16 + x / z] | 0xff000000;
        if (a.Flag("grid"))
        {
            for (int y = 0; y < s.H; y++) for (int x = 0; x < s.W; x++) if (x % (16 * z) == 0 || y % (16 * z) == 0) s.Px[y * s.W + x] = Mix(s.Px[y * s.W + x], x % (64 * z) == 0 || y % (64 * z) == 0 ? 0xff00ffff : 0xff000000, 0.35);
            for (int x = (4 - cx % 4) % 4; x < cw; x += 4) s.Text($"{cx + x}", x * 16 * z + 2, 2, 0xffffffff);
            for (int y = (4 - cy % 4) % 4; y < ch; y += 4) s.Text($"{cy + y}", 2, y * 16 * z + 2, 0xffffffff);
        }
        if (a.Flag("events"))
        {
            string key = kind == MapKind.Field ? EventBook.FieldKey(id) : EventBook.MapKey(kind == MapKind.Room, id);
            foreach (var e in W.RemoteBook.Events.Where(e => e.Map == key && e.X >= cx && e.Y >= cy && e.X < cx + cw && e.Y < cy + ch))
            {
                s.Rect((e.X - cx) * 16 * z, (e.Y - cy) * 16 * z, 16 * z, 16 * z, 0xff20e0ff);
                s.Text($"{e.Id}", (e.X - cx) * 16 * z + 2, (e.Y - cy) * 16 * z + 2, 0xff20e0ff);
            }
        }
        var png = s.Png();
        string kept = a.Has("name") ? "\n" + WorldHost.Keep($"previews/{Project.Name(a.Text("name"), "The picture")}.png", png) : "";
        return new Answer($"{a["map"]}: tiles {cx},{cy} to {cx + cw - 1},{cy + ch - 1} of {tw} x {th}{kept}").Picture(png);
    }

    internal static uint Mix(uint a, uint b, double t)
    {
        uint o = 0xff000000;
        for (int s = 0; s < 24; s += 8) o |= (uint)((a >> s & 255) * (1 - t) + (b >> s & 255) * t) << s;
        return o;
    }

    private static void Walls(uint[] px, int pw, MapKind kind, int id)
    {
        int key = kind == MapKind.Field ? 0x100000 + id : id;
        var (low, up) = (W.RemoteTiles(key, false), W.RemoteTiles(key, true));
        var types = kind == MapKind.Field ? W.World.TypesOf(W.World.Map(id)) : null;
        var solid = W.World.UpperSolid?.ToHashSet() ?? new();
        for (int y = 0; y < low.GetLength(0); y++)
            for (int x = 0; x < low.GetLength(1); x++)
                for (int q = 0; q < 4; q++)
                {
                    int t = low[y, x] - BookMap.OwnBase;
                    int type = up[y, x] >= 0 && solid.Contains(up[y, x]) ? 1 : t >= 0 && low[y, x] < BookMap.KeptBase ? types != null && t < types.Length ? types[t] : 0 : W.RemoteTileKinds.Types(BookMap.GameTile(low[y, x]))[q];
                    uint c = TileTypes.Of(type).Color;
                    if (c == 0) continue;
                    c = 0xff000000 | (c & 255) << 16 | (c & 0xff00) | c >> 16 & 255;
                    for (int v = 0; v < 8; v++) for (int u = 0; u < 8; u++) { int i = (y * 16 + (q >> 1) * 8 + v) * pw + x * 16 + (q & 1) * 8 + u; px[i] = Mix(px[i], c, 0.45); }
                }
    }
}
