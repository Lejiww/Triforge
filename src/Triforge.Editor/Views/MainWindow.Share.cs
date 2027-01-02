using Triforge.Api;
using System.Text.Json;
using Avalonia.Platform.Storage;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// File › Export / Import / Picture: the map open (an area: its tiles, sprites and secrets; a room: its pieces, sprites,
/// pots, chests and properties; a map of the project's own: all of it, its tileset too) or its events with commands,
/// written to a file of their own (.tfmap, .tfevents: JSON) to share or use again, and taken back onto the map open or as a
/// new map of the project's own (a step of the journal: Ctrl+Z takes it back). Picture: the map as the editor draws it, a PNG.
/// </summary>
public sealed partial class MainWindow
{
    internal string TestSharePath;   // (the self test: the file chosen)

    private static readonly JsonSerializerOptions kShareJson = new() { WriteIndented = true, DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };
    private static readonly JsonSerializerOptions kShareLong = new(kShareJson) { WriteIndented = false };   // (a map with marks: thousands of lines)

    /// <summary>A map in a file of its own.</summary>
    internal sealed class SharedMap
    {
        public string Kind { get; set; } = "";       // "area", "room", "map" (one of the project's own) or "events"
        public string Name { get; set; } = "";
        public bool Large { get; set; }
        public int[][] Tiles { get; set; }
        public List<OverworldSprite>[] Sprites { get; set; }
        public List<OverworldSecret> Secrets { get; set; }
        public string Pieces { get; set; }           // (a room: its pieces as the game stores them, hex)
        public List<RoomBook.PieceLook> PieceLooks { get; set; }
        public List<ushort> Blocks { get; set; }
        public List<ushort> Torches { get; set; }
        public List<RmSprite> RoomSprites { get; set; }
        public List<RmSecret> Pots { get; set; }
        public List<RmChest> Chests { get; set; }
        public string Header { get; set; }
        public List<ScriptEvent> Events { get; set; }
        /// <summary>The game area it is (a map of one's own made of it has its look); -1: a file from before 1.0.7, which does not say.</summary>
        public int Area { get; set; } = -1;
        /// <summary>The area's upper layer (<see cref="BookUpper"/>'s coding).</summary>
        public string Upper { get; set; }
        /// <summary>The tiles of its upper layer that stop Link.</summary>
        public List<int> UpperSolid { get; set; }
        /// <summary>A map of the project's own: its size, look, music, weather, its tiles on both layers.</summary>
        public BookMap Map { get; set; }
        /// <summary>The tileset its own tiles are of (blended surfaces: their recipes), and its picture (a PNG, base 64).</summary>
        public BookTileset Tileset { get; set; }
        public string TilesetPicture { get; set; }
        /// <summary>The same for a map painted with Paint, Build or Generate: its tiles as <see cref="BlendArt"/> keeps them (base 64), without the game's.</summary>
        public string TilesetBlend { get; set; }
        /// <summary>The tilesets it has beside that one (each with the number its tiles begin at), and their pictures (PNG, base 64).</summary>
        public List<BookTileset> MoreTilesets { get; set; }
        public List<string> MoreTilesetPictures { get; set; }
        /// <summary>What Paint, Build and Generate know of its tiles, on its two layers (<see cref="DecorBook.Depth"/>).</summary>
        public Dictionary<int, DecorBook.Mark>[] Marks { get; set; }
        /// <summary>The project's own maps its events' doors lead to: their names, by their numbers.</summary>
        public Dictionary<int, string> Doors { get; set; }
    }

    private async Task<string> SharePath(bool save, string title, string name, string ext)
    {
        if (TestSharePath != null) return TestSharePath;
        var type = new FilePickerFileType(ext == "png" ? "Picture" : !save ? "Maps and events" : ext == "tfmap" ? "Map" : "Events") { Patterns = save ? new[] { "*." + ext } : new[] { "*.tfmap", "*.tfevents" } };
        if (save)
        {
            var f = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions { Title = title, SuggestedFileName = name + "." + ext, DefaultExtension = ext, FileTypeChoices = new[] { type } });
            return f?.TryGetLocalPath();
        }
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = title, FileTypeFilter = new[] { type } });
        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }

    private string OpenName => _open == null ? "" : _open.Kind == MapKind.Field ? _project.Map(_open.Id)?.Name ?? _open.Name : _open.Kind == MapKind.Room ? MapCatalog.Title(_open.Id) : MapCatalog.AreaName(_open.Id);

    private static string FileName(string s) => string.Concat(s.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)).Trim();

    // said in a window: the line below the map is easily missed
    private async Task Tell(string title, string text)
    {
        _state.Text = text;
        if (!SelfTesting) await Dialogs.Ask(this, title, text, "OK");
    }

    /// <summary>The map open as a file (its events with commands too).</summary>
    internal SharedMap ShareOpen()
    {
        if (_open is not { Kind: MapKind.Area or MapKind.Room or MapKind.Field }) return null;
        int id = _open.Id;
        var m = new SharedMap { Name = OpenName, Events = _book.Events.Where(e => e.Map == OpenMapKey).Select(e => ScriptEvent(e)).ToList() };
        m.Doors = DoorNames(m.Events);
        if (_open.Kind == MapKind.Field) return ShareMine(m, _project.Map(id));
        if (_open.Kind == MapKind.Area)
        {
            m.Kind = "area";
            m.Large = MapCatalog.IsLarge(id);
            m.Area = id;
            m.Upper = BookUpper.Encode(UpperOf(id).Cast<int>().ToArray());
            m.UpperSolid = SolidOf(m.Upper);
            var t = (int[,])Capture($"tiles:{id}");
            m.Tiles = Enumerable.Range(0, t.GetLength(0)).Select(y => Enumerable.Range(0, t.GetLength(1)).Select(x => t[y, x]).ToArray()).ToArray();
            var ow = (OwPart)Capture($"ow:{id}");
            m.Sprites = ow.Sprites;
            m.Secrets = ow.Secrets;
        }
        else
        {
            m.Kind = "room";
            var s = _ro.Get(id);
            m.Pieces = Convert.ToHexString(s.Encode(out _));
            m.PieceLooks=RoomBook.PieceLook.Capture(s.Objects);
            m.Blocks = s.Blocks.ToList();
            m.Torches = s.Torches.ToList();
            m.RoomSprites = _rm.Sprites(id).ToList();
            m.Pots = _rm.Secrets(id).ToList();
            m.Chests = _rm.ChestsOf(id).ToList();
            m.Header = Convert.ToHexString(_props.Header(id));
        }
        return m;
    }

    private static ScriptEvent ScriptEvent(ScriptEvent e) => JsonSerializer.Deserialize<ScriptEvent>(JsonSerializer.Serialize(e));

    // a map of the project's own: the book's copy of it, its tileset with its picture
    private SharedMap ShareMine(SharedMap m, BookMap mine)
    {
        if (mine == null) return null;
        SyncWorldTiles();
        m.Kind = "map";
        m.Map = JsonSerializer.Deserialize<BookMap>(JsonSerializer.Serialize(mine));
        m.Map.Folder = 0;
        m.UpperSolid = SolidOf(mine.Upper);
        if (HasMarks(mine)) m.Marks = new[] { CopyMarks(MarksOf(mine, 0)) ?? new(), CopyMarks(MarksOf(mine, 1)) ?? new() };
        foreach (var (set, first) in _project.TilesetsOf(mine).Where(s => s.First > 0))
            if (TilesetFile(set) is { } file && File.Exists(file))
            {
                (m.MoreTilesets ??= new()).Add(JsonSerializer.Deserialize<BookTileset>(JsonSerializer.Serialize(set)));
                (m.MoreTilesetPictures ??= new()).Add(Convert.ToBase64String(File.ReadAllBytes(file)));
            }
        if (_project.Tilesets?.FirstOrDefault(t => t.Id == mine.Tileset) is not { } ts) return m;
        string picture = ts.Surfaces == null ? TilesetFile(ts) : null;
        if (ts.Surfaces == null && (picture == null || !File.Exists(picture))) return m;   // (its picture lost: its tiles are not shown here either)
        m.Tileset = JsonSerializer.Deserialize<BookTileset>(JsonSerializer.Serialize(ts));
        if (picture != null && BlendArt.Is(ts.Picture)) m.TilesetBlend = Convert.ToBase64String(BlendKept(ts, picture));
        else m.TilesetPicture = picture == null ? null : Convert.ToBase64String(File.ReadAllBytes(picture));
        return m;
    }

    // the tiles of an upper layer that stop Link (null: none)
    private List<int> SolidOf(string upper) =>
        _project.UpperSolid is { Count: > 0 } solid && upper != null && BookUpper.Decode(upper, WorldBook.MaxSize * WorldBook.MaxSize).Distinct().Where(solid.Contains).ToList() is { Count: > 0 } l ? l : null;

    private static IEnumerable<EventCommand> DoorsToMine(IEnumerable<ScriptEvent> events) =>
        events.SelectMany(e => e.Pages).SelectMany(p => p.Commands).Where(c => c.Op == "transfer" && c.Arg(0) == 3 && c.N.Length > 1);

    private Dictionary<int, string> DoorNames(IEnumerable<ScriptEvent> events)
    {
        var names = DoorsToMine(events).Select(c => c.N[1]).Distinct().Where(i => _project.Map(i) != null).ToDictionary(i => i, i => _project.Map(i).Name);
        return names.Count > 0 ? names : null;
    }

    private async Task ExportMap()
    {
        if (ShareOpen() is not { } m) { await Tell("Export the map", "Open a map first: it is the one written to a file."); return; }
        if (await SharePath(true, "Export the map", FileName(m.Name), "tfmap") is not { } path) return;
        File.WriteAllText(path, JsonSerializer.Serialize(m, m.Marks != null ? kShareLong : kShareJson));
        _state.Text = $"{m.Name}: written to {Path.GetFileName(path)}.";
    }

    private async Task ExportEvents()
    {
        if (_open is not { Kind: MapKind.Area or MapKind.Room or MapKind.Field }) { await Tell("Export its events", "Open a map first: its events are the ones written to a file."); return; }
        var chosen = _selEvents.Select(e => e.Source).OfType<ScriptRef>().Select(r => Script(r.Id)).Where(e => e != null).ToList();
        var events = chosen.Count > 0 ? chosen : _book.Events.Where(e => e.Map == OpenMapKey).ToList();
        if (events.Count == 0) { await Tell("Export its events", $"{OpenName} has no event with commands to export."); return; }
        if (await SharePath(true, "Export events", FileName(events.Count == 1 ? EventTitle(events[0]) : OpenName + " events"), "tfevents") is not { } path) return;
        File.WriteAllText(path, JsonSerializer.Serialize(new SharedMap { Kind = "events", Name = OpenName, Events = events.Select(ScriptEvent).ToList(), Doors = DoorNames(events) }, kShareJson));
        _state.Text = $"{(events.Count == 1 ? "1 event" : $"{events.Count} events")} written to {Path.GetFileName(path)}.";
    }

    /// <summary>Where a shared map goes: onto the map open, or as a new map of the project's own.</summary>
    internal enum ImportTo { Open, New }

    private async Task ImportShared()
    {
        if (await SharePath(false, "Import a map or events", "", "tfmap") is not { } path) return;
        if (ReadShared(path) is not { } m) { await Tell("Import a map or events", $"{Path.GetFileName(path)} is not a map or events exported by the editor."); return; }
        if (await AskWhere(m) is not { } to) return;
        _state.Text = await Import(m, to);
    }

    /// <summary>A file of the editor's read (null: not one, or one whose map cannot be).</summary>
    internal static SharedMap ReadShared(string path)
    {
        try
        {
            var m = JsonSerializer.Deserialize<SharedMap>(File.ReadAllText(path));
            if (m?.Kind is not ("area" or "room" or "map" or "events")) return null;
            if (m.Kind == "area" && (m.Tiles?.Length != (m.Large ? 64 : 32) || m.Tiles.Any(r => r?.Length != m.Tiles.Length))) return null;
            if (m.Kind == "map" && (m.Map == null || m.Map.Width is < WorldBook.MinWidth or > WorldBook.MaxSize || m.Map.Height is < WorldBook.MinHeight or > WorldBook.MaxSize)) return null;
            if (m.Marks != null)
                m.Marks = m.Kind != "map" ? null : m.Marks.Take(2).Select(l => (l ?? new()).Where(k => k.Value != null && k.Key >= 0 && (k.Key & 65535) < m.Map.Width && k.Key >> 16 < m.Map.Height)
                    .ToDictionary(k => k.Key, k => k.Value)).ToArray();
            if (m.MoreTilesets != null && (m.MoreTilesetPictures?.Count != m.MoreTilesets.Count || m.MoreTilesets.Any(t => t?.First is not > 0 || t.Types == null))) return null;
            if (m.Tileset?.Surfaces is { } s && (s.Count is < 1 or > SurfaceRecipe.MaxTiles || s.Any(r => r is not { Valid: true }))) return null;
            m.Events?.RemoveAll(e => e?.Pages == null || e.Pages.Any(p => p?.Commands == null || p.Commands.Any(c => c?.N == null)));
            return m;
        }
        catch (Exception) { return null; }
    }

    /// <summary>Why a shared map cannot be put on the map open (null: it can).</summary>
    private string WhyNotHere(SharedMap m)
    {
        if (_open is not { Kind: MapKind.Area or MapKind.Room or MapKind.Field }) return "Open the map to put it on first.";
        bool area = _open.Kind == MapKind.Area, room = _open.Kind == MapKind.Room;
        int side = area && MapCatalog.IsLarge(_open.Id) ? 64 : 32;
        return m.Kind switch
        {
            "room" when !room => $"\"{m.Name}\" is a room: open a room to put it on.",
            "area" when room => $"\"{m.Name}\" is an area: open an area to put it on.",
            "area" when area && m.Tiles.Length != side => $"\"{m.Name}\" is a {(m.Large ? "large" : "small")} area: open one of that size to put it on.",
            "area" when !area && !CanBeMine(m) => $"\"{m.Name}\" is one of the game's special places: open one of those to put it on.",
            "map" when room => $"\"{m.Name}\" is an outdoor map: open one of your maps to put it on.",
            "map" when area && (m.Map.Width != side || m.Map.Height != side) => $"\"{m.Name}\" has {m.Map.Width} × {m.Map.Height} tiles and {OpenName} {side} × {side}: open an area or a map of its size.",
            "map" when area && (m.Map.Own != null || HasOwn(m.Map)) => $"\"{m.Name}\" has tiles of its own tileset: the game's areas only have the game's.",
            _ => null,
        };
    }

    private static bool HasOwn(BookMap m) => BookUpper.Decode(m.Upper, m.Width * m.Height).Any(t => t is >= BookMap.OwnBase and < BookMap.KeptBase);
    // (the game's places past its two worlds have no look a map of one's own can take)
    private static bool CanBeMine(SharedMap m) => m.Kind == "map" || m.Kind == "area" && m.Area < 0x80;

    /// <summary>A file's place asked when there is a choice, or said why there is none (null: nothing to do).</summary>
    private async Task<ImportTo?> AskWhere(SharedMap m)
    {
        string why = WhyNotHere(m);
        bool mine = CanBeMine(m) && !_worldBroken;
        if (why == null && (!mine || _open.Kind == MapKind.Area && m.Kind == "area")) return ImportTo.Open;   // (events, a room, an area onto an area: at once)
        if (why != null && !mine) { await Tell("Import a map or events", why); return null; }
        if (SelfTesting) return why == null ? ImportTo.Open : ImportTo.New;
        string has = $"\"{m.Name}\": {(m.Map?.Width ?? m.Tiles.Length)} × {(m.Map?.Height ?? m.Tiles.Length)} tiles{(m.Events is { Count: > 0 } e ? e.Count == 1 ? ", 1 event" : $", {e.Count} events" : "")}.";
        int chosen = why == null
            ? await Dialogs.Ask(this, "Import a map", $"{has} Make a new map of it, or put it in place of the tiles of \"{OpenName}\"?", "A new map", "On the map open", "Cancel")
            : await Dialogs.Ask(this, "Import a map", $"{has} Make a new map of it, in {OwnRoot?.Name ?? "My maps"}?", "A new map", "Cancel");
        return chosen == 0 ? ImportTo.New : chosen == 1 && why == null ? ImportTo.Open : null;
    }

    /// <summary>A shared map (or events) put on the map open, or made a new map of the project's own; what was done (or why not).</summary>
    internal async Task<string> Import(SharedMap m, ImportTo to = ImportTo.Open)
    {
        if (to == ImportTo.New && !CanBeMine(m)) return $"\"{m.Name}\" cannot be a map of your own.";
        if (to == ImportTo.Open && WhyNotHere(m) is { } why) return why;
        if (to == ImportTo.New || _open.Kind == MapKind.Field && m.Kind is ("map" or "area")) return await ImportMine(m, to);
        int id = _open.Id;
        string on = OpenName;
        var parts = new List<string> { "book" };
        bool upper = m.Kind == "map" || m.Kind == "area" && m.Area >= 0;   // (a file from before 1.0.7 says nothing of it: the area's is kept)
        if (m.Kind is "area" or "map") parts.Add($"tiles:{id}");
        if (m.Kind == "area") parts.Add($"ow:{id}");
        if (upper) parts.AddRange(new[] { $"upper:{id}", "world" });
        if (m.Kind == "room") parts.AddRange(new[] { $"ro:{id}", $"rm:{id}", "props" });
        var s = Begin($"{on}: {m.Name} imported", parts);
        int lost = 0;
        if (m.Kind is "area" or "map")
        {
            int side = m.Kind == "map" ? m.Map.Width : m.Tiles.Length;
            var flat = Known(m.Kind == "map" ? m.Map.GetTiles().Select(BookMap.GameTile).ToArray() : m.Tiles.SelectMany(r => r).ToArray(), null, AreaGround(id), out lost);
            await Put($"tiles:{id}", Square(flat, side, side));
            if (upper) { await Put($"upper:{id}", Square(Known(BookUpper.Decode(m.Map?.Upper ?? m.Upper, side * side), null, -1, out _), side, side)); TakeSolid(m.UpperSolid); }
            if (m.Kind == "area") await Put($"ow:{id}", new OwPart(m.Sprites ?? new[] { new List<OverworldSprite>(), new(), new() }, id < 0x80 ? m.Secrets ?? new() : new()));
        }
        else if (m.Kind == "room")
        {
            var bytes = Convert.FromHexString(m.Pieces);
            var shape = RoomShape.Decode(bytes, 0, out _);
            RoomBook.PieceLook.Restore(shape.Objects,m.PieceLooks);
            shape.Blocks = m.Blocks ?? new();
            shape.Torches = m.Torches ?? new();
            await Put($"ro:{id}", shape);
            await Put($"rm:{id}", new RmPart(m.RoomSprites ?? new(), m.Pots ?? new(), (m.Chests ?? new()).Select(c => c with { Room = id }).ToList()));
            if (m.Header is { Length: > 0 }) _props.SetHeader(id, Convert.FromHexString(m.Header));
        }
        string events = TakeEvents(m, OpenMapKey, -1);
        End(s);
        await Refresh(s, true);
        return (m.Kind == "events" ? events is { Length: > 0 } ? $"{on}: {events}" : "No event in this file" : $"{m.Name} put on {on}{(events.Length > 0 ? ", " + events : "")}") + Lost(lost) + " (Ctrl+Z takes it back).";
    }

    private static string Lost(int tiles) => tiles == 0 ? "" : $"; {(tiles == 1 ? "1 tile this game data does not have is" : $"{tiles} tiles this game data does not have are")} left as the ground";

    private static int[,] Square(int[] flat, int w, int h)
    {
        var t = new int[h, w];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) t[y, x] = flat[y * w + x];
        return t;
    }

    // tiles this game data has (its map16 tiles; those of the map's tilesets as `own` numbers them here, -1: none), the others made `ground` and counted
    private int[] Known(int[] tiles, Func<int, int> own, int ground, out int lost)
    {
        int count = _tiles.Count, n = 0;
        var t = tiles.Select(x => x == -1 && ground == -1 || x >= 0 && x < count || x >= BookMap.KeptBase && BookMap.GameTile(x) < count ? x : Own(x)).ToArray();
        lost = n;
        return t;
        int Own(int x)
        {
            int here = IsOwnClipboardTile(x) && own != null ? own(x) : -1;
            if (here >= 0) return here;
            n++;
            return ground;
        }
    }

    private void TakeSolid(List<int> solid)
    {
        if (solid is not { Count: > 0 }) return;
        _project.UpperSolid = (_project.UpperSolid ?? new()).Union(solid).ToList();
    }

    /// <summary>A file's events added on a map: said how many, and which of their doors lead to a map this project does not have.</summary>
    private string TakeEvents(SharedMap m, string key, int made)
    {
        var astray = new List<string>();
        int events = 0;
        foreach (var e in m.Events ?? new())
        {
            var copy = ScriptEvent(e);
            copy.Id = _book.NewEventId();
            copy.Map = key;
            // its doors to the project's own maps: the map itself, or the one of that name here
            foreach (var c in DoorsToMine(new[] { copy }))
            {
                string name = m.Doors?.GetValueOrDefault(c.N[1]);
                if (made >= 0 && m.Map?.Id == c.N[1]) c.N[1] = made;
                else if (name != null && _project.Map(c.N[1])?.Name == name) { }
                else if (name != null && _project.Maps.FirstOrDefault(x => x.Name == name) is { } same) c.N[1] = same.Id;
                else astray.Add(name ?? $"map {c.N[1]}");
            }
            _book.Events.Add(copy);
            events++;
        }
        if (events == 0) return "";
        astray = astray.Distinct().ToList();
        return $"{(events == 1 ? "1 event" : $"{events} events")} added{(astray.Count == 0 ? "" : $"; doors lead to {string.Join(", ", astray.Select(a => $"\"{a}\""))}, not in this project: choose their map again")}";
    }

    /// <summary>A shared map made one of the project's own (a new one, or the one open: its size, look, tiles and tileset; its name stays).</summary>
    private async Task<string> ImportMine(SharedMap m, ImportTo to)
    {
        var from = m.Map;
        if (m.Kind == "area")
        {
            int look = m.Area >= 0 ? m.Area : Enumerable.Range(0, 0x80).Where(a => MapCatalog.AreaName(a) == m.Name).Append(LookArea).First();
            from = new BookMap { Width = m.Tiles.Length, Height = m.Tiles.Length, Look = look & 0x7f, Upper = m.Upper };
            from.SetTiles(m.Tiles.SelectMany(r => r).ToArray());
            from.Secrets = m.Secrets;
        }
        SyncWorldTiles();
        bool isNew = to == ImportTo.New;
        var mine = isNew ? null : _project.Map(_open.Id);
        var parts = new List<string> { "world", "book" };
        if (m.Marks != null || !isNew && AnyMarks([mine.Id])) parts.Add("decor");
        if (!isNew) parts.AddRange(new[] { $"tiles:{FieldKey(mine.Id)}", $"upper:{FieldKey(mine.Id)}" });
        var s = Begin(isNew ? $"{m.Name} imported" : $"{mine.Name}: {m.Name} imported", parts, isNew ? MapNode.None : null);
        if (isNew)
        {
            mine = _project.AddMap(NewName(string.IsNullOrWhiteSpace(m.Name) ? "New map" : m.Name.Trim(), _project.Maps.Select(x => x.Name)), FolderOfChoice(), from.Width, from.Height, from.Look, 0);
            if (EmptyProject && _project.Start == null) _project.Start = new BookStart { Map = mine.Id, X = mine.Width / 2, Y = mine.Height / 2 };
        }
        int key = FieldKey(mine.Id);
        if (!isNew) DropMarks([mine.Id]);
        mine.Width = from.Width; mine.Height = from.Height; mine.Look = from.Look & 0x7f;
        mine.Music = from.Music; mine.Weather = from.Weather;
        mine.Secrets = SecretsOfMine(from.Secrets, from.Width, from.Height);
        mine.MoreTilesets = null;
        mine.Tileset = TakeTileset(m, mine, out int own);
        DropLostSurfaces();
        // the tilesets beside it: theirs are the numbers this project gives them
        var added = new List<(int From, int Count, int Here)>();
        for (int i = 0; i < (m.MoreTilesets?.Count ?? 0); i++)
        {
            var ts = m.MoreTilesets[i];
            int id = TakePicture(ts, m.MoreTilesetPictures[i], mine.Name, out int count);
            if (id > 0 && _project.AddTileset(mine, id) && _project.TilesetsOf(mine).FirstOrDefault(s => s.Set.Id == id) is { Set: not null } here) added.Add((ts.First.Value, count, here.First));
        }
        int Own(int tile)
        {
            int n = tile - BookMap.OwnBase;
            if (n < own) return tile;
            foreach (var (first, count, to) in added) if (n >= first && n - first < count) return BookMap.OwnBase + to + n - first;
            return -1;
        }
        mine.SetTiles(Known(from.GetTiles(), Own, AreaGround(mine.Look), out int lost));
        mine.Upper = BookUpper.Encode(Known(BookUpper.Decode(from.Upper, from.Width * from.Height), Own, -1, out _));
        TakeSolid(m.UpperSolid?.Select(t => IsOwnClipboardTile(t) ? Own(t) : t).Where(t => t >= 0).ToList());
        for (int l = 0; l < 2; l++)
            if (m.Marks?.ElementAtOrDefault(l) is { Count: > 0 } marks) _decor.Depth[MarksKey(mine.Id, l, mine.Width, mine.Height)] = marks.ToDictionary(k => k.Key, k => Numbered(Copied(k.Value), t => IsOwnClipboardTile(t) ? Own(t) : t));
        _work.Remove(key); _upper.Remove(key);
        _drawn.Remove((MapKind.Field, mine.Id)); _thumbs.Remove((MapKind.Field, mine.Id));
        if (_project.Start is { Room: null } st && st.Map == mine.Id) { st.X = Math.Min(st.X, mine.Width - 1); st.Y = Math.Min(st.Y, mine.Height - 1); }
        string events = TakeEvents(m, EventBook.FieldKey(mine.Id), mine.Id);
        End(s);
        _treeOpen.Add("own:" + mine.Folder);
        FieldsInTree();
        if (isNew && Find(Maps, MapKind.Field, mine.Id) is { } node) { Select(node); ShowInTree(node); }
        else await Refresh(s, true);
        bool things = m.Kind == "area" && (m.Sprites?.Any(l => l is { Count: > 0 }) ?? false);
        return (isNew ? $"\"{mine.Name}\" is a map of your own now" : $"{m.Name} put on {mine.Name}") + (events.Length > 0 ? ", " + events : "") + Lost(lost)
            + (things ? "; the game's characters stay with its areas" : "") + " (Ctrl+Z takes it back).";
    }

    /// <summary>The tileset a shared map brings, among the project's (the same one already there: that one); 0: none. How many tiles it has.</summary>
    private int TakeTileset(SharedMap m, BookMap mine, out int count)
    {
        count = 0;
        string map = mine.Name;
        if (m.Tileset is not { } ts) return 0;
        if (m.TilesetBlend is { Length: > 0 })
        {
            string drawn;
            try { drawn = BlendPicture(Convert.FromBase64String(m.TilesetBlend)); } catch (FormatException) { return 0; }
            count = Math.Min(ts.Types?.Length ?? 0, CutTiles(drawn).Count);
            if (count == 0) return 0;
            _project.Tilesets ??= new();
            int id = _project.Tilesets.Select(t => t.Id).DefaultIfEmpty().Max() + 1;
            _project.Tilesets.Add(new BookTileset { Id = id, Name = "Terrain blends · " + map, Picture = BookTileset.BlendOf(mine.Id, id), Types = ts.Types[..count] });
            _tilesetSources[id] = drawn;
            return id;
        }
        if (ts.Surfaces != null)
        {
            _project.Tilesets ??= new();
            int id = _project.Tilesets.Count == 0 ? 1 : _project.Tilesets.Max(t => t.Id) + 1;
            count = ts.Surfaces.Count;
            var types = new int[count];
            Array.Copy(ts.Types ?? types, types, Math.Min(ts.Types?.Length ?? 0, count));
            _project.Tilesets.Add(new BookTileset { Id = id, Name = "Surface blends - " + map, Surfaces = ts.Surfaces.ToList(), Types = types });
            return id;
        }
        return TakePicture(ts, m.TilesetPicture, map, out count);
    }

    // a tileset of a PNG: the same one already in the project, or a new one
    private int TakePicture(BookTileset ts, string picture, string map, out int count)
    {
        count = 0;
        if (string.IsNullOrEmpty(picture)) return 0;
        byte[] png;
        try { png = Convert.FromBase64String(picture); } catch (FormatException) { return 0; }
        foreach (var t in _project.Tilesets ?? new())
            if (t.Surfaces == null && (t.Types ?? Array.Empty<int>()).SequenceEqual(ts.Types ?? Array.Empty<int>()) && TilesetFile(t) is { } f && File.Exists(f) && File.ReadAllBytes(f).AsSpan().SequenceEqual(png))
            { count = t.Types?.Length ?? 0; return t.Id; }
        string file = Path.Combine(Path.GetTempPath(), $"triforge_tileset_{Guid.NewGuid():N}.png");   // (copied beside the game data at the save, as any other)
        File.WriteAllBytes(file, png);
        int made = NewTileset(file, string.IsNullOrWhiteSpace(ts.Name) ? map : ts.Name);
        if (made < 0) return 0;
        var set = _project.Tilesets.First(t => t.Id == made);
        count = set.Types.Length;
        Array.Copy(ts.Types ?? set.Types, set.Types, Math.Min(ts.Types?.Length ?? 0, count));
        return made;
    }

    private async Task SavePicture()
    {
        if (_map.Bitmap == null || _open == null) { _state.Text = "Open a map first."; return; }
        if (await SharePath(true, "The map as a picture", FileName(OpenName), "png") is not { } path) return;
        _map.Bitmap.Save(path);
        _state.Text = $"{OpenName}: picture written to {Path.GetFileName(path)} ({_map.Bitmap.PixelSize.Width} × {_map.Bitmap.PixelSize.Height}).";
    }

    // ---- the self test's hands (--tools9)
    internal Task TestExportMap() => ExportMap();
    internal Task TestSavePicture() => SavePicture();
    internal void TestWriteInto(string dataPath) => WriteDataInto(dataPath);
    internal MapNode Find(MapKind kind, int id) => Find(Maps, kind, id);
    internal async Task<ToolListWindow> TestToolWindow(int which)
    {
        if (which == 0) await CheckMyGame(); else if (which == 1) FindOnMaps(); else await WhatIChanged();
        return which == 0 ? _checkWindow : which == 1 ? _findWindow : _changesWindow;
    }
}
