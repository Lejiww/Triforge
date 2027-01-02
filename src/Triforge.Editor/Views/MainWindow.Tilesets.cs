using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// The project's own tilesets (GD Editor 2, phase 6): a PNG of 16 x 16 tiles in free colours, each tile with its type
/// (ground, wall, water...: the game's tile attributes), kept in the project's file (<see cref="BookTileset"/>) and its
/// picture beside the game data (zelda3_tilesets/, copied there on Save). A project map that has one (its properties)
/// paints its tiles from the palette's first section; the game draws them in place of its own (TileRegistry's pictures)
/// with their types.
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>The painted maps' pictures not yet beside the game data (made since the last save): where they are.</summary>
    private readonly Dictionary<int, string> _tilesetSources = new();

    /// <summary>The PNGs taken in since the editor opened, by their name in the project: a copy of each, so that the file
    /// chosen may be moved, changed or deleted before the save, and Undo finds the one before.</summary>
    private readonly Dictionary<string, (string File, byte[] Bytes)> _tilesetKept = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _tilesetUnsaved = new(StringComparer.OrdinalIgnoreCase);   // (those the save has still to write)
    private string _tilesetTemp;
    private const string TilesetTemps = "tf-tilesets-";

    /// <summary>Where a tileset's picture is now (made since the save: its PNG; else beside the game data; a painted
    /// map's: made again from what the project keeps of it).</summary>
    internal string TilesetFile(BookTileset ts)
    {
        if (_tilesetSources.TryGetValue(ts.Id, out var src)) return src;
        if (_data?.DataPath is not { } dp || ts.Picture is not { Length: > 0 }) return null;
        string file = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(dp)) ?? "", ts.Picture);
        if (!BlendArt.Is(file)) return (_tilesetUnsaved.Contains(ts.Picture) || !File.Exists(file)) && KeptFile(ts.Picture) is { } kept ? kept : file;
        // (taken away by a save while the edit was undone: still known here)
        return File.Exists(file) ? BlendPicture(File.ReadAllBytes(file)) : _blendNamed.GetValueOrDefault(ts.Picture);
    }

    /// <summary>A PNG chosen taken in for a tileset: copied, under a name of its own in the project (never one that Undo may
    /// still ask for). That name.</summary>
    private string KeepTileset(int id, string png)
    {
        string folder = Path.GetDirectoryName(Path.GetFullPath(_data.DataPath)) ?? "";
        string name = BookTileset.PictureOf(id);
        for (int n = 2; _tilesetKept.ContainsKey(name) || File.Exists(Path.Combine(folder, name)) || _project.Tilesets?.Any(t => t.Picture == name) == true; n++) name = BookTileset.PictureOf(id, n);
        KeepTileset(name, File.ReadAllBytes(png), Path.GetFileName(png));
        _tilesetUnsaved.Add(name);
        return name;
    }

    private void KeepTileset(string name, byte[] bytes, string fileName)
    {
        _tilesetTemp ??= Path.Combine(Path.GetTempPath(), TilesetTemps + Guid.NewGuid().ToString("N"));
        _tilesetKept[name] = (Path.Combine(_tilesetTemp, $"{_tilesetKept.Count}", fileName), bytes);
    }

    /// <summary>The copy kept of a tileset's picture (written again if something took it away); null: none.</summary>
    private string KeptFile(string name)
    {
        if (!_tilesetKept.TryGetValue(name, out var kept)) return null;
        if (!File.Exists(kept.File)) { Directory.CreateDirectory(Path.GetDirectoryName(kept.File)!); File.WriteAllBytes(kept.File, kept.Bytes); }
        return kept.File;
    }

    private void ReleaseTilesets() { if (_tilesetTemp != null) DropFolder(_tilesetTemp); }

    // What an editor closed by force left behind.
    internal static void ForgetOldTilesets()
    {
        try
        {
            foreach (var dir in Directory.EnumerateDirectories(Path.GetTempPath(), TilesetTemps + "*"))
                if (Directory.GetLastWriteTimeUtc(dir) < DateTime.UtcNow.AddDays(-2)) DropFolder(dir);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    private static void DropFolder(string dir)
    {
        try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>The tilesets whose picture is not there any more: their tiles cannot be shown, here nor in the game.</summary>
    internal List<BookTileset> TilesetsWithoutPicture() =>
        (_project.Tilesets ?? new()).Where(t => t.Surfaces == null && !File.Exists(TilesetFile(t))).ToList();

    /// <summary>A tileset's tiles (RGBA 16 x 16, row after row of its picture); empty when its picture cannot be read.</summary>
    internal static List<uint[]> CutTiles(string file)
    {
        var r = new List<uint[]>();
        if (file == null || !File.Exists(file)) return r;
        uint[] px; int w, h;
        try { (px, w, h) = Png.Read(file); }
        catch (Exception) { return r; }
        for (int ty = 0; ty < h / 16; ty++)
            for (int tx = 0; tx < w / 16; tx++)
            {
                var t = new uint[256];
                for (int y = 0; y < 16; y++)
                    for (int x = 0; x < 16; x++)
                    {
                        uint c = px[(ty * 16 + y) * w + tx * 16 + x];
                        t[y * 16 + x] = (c >> 24) < 128 ? 0 : c;
                    }
                r.Add(t);
            }
        return r;
    }

    /// <summary>The tilesets of a project map as the editor draws them, all its own tiles by their numbers on the map (null: it has none).</summary>
    private OwnTileset OwnOf(int mapId)
    {
        var sets = _project.TilesetsOf(_project.Map(mapId)).Select(s => (Drawn: DrawTileset(s.Set), s.First)).ToList();
        if (sets.Count == 0) return null;
        if (sets.Count == 1 && sets[0].First == 0) return sets[0].Drawn;
        int count = sets.Max(s => s.First + s.Drawn.Pictures.Count);
        var pictures = new List<uint[]>(count);
        var types = new int[count];
        for (int i = 0; i < count; i++) pictures.Add(null);
        var parts = new List<(int, string, int, int)>();
        foreach (var (set, first) in Enumerable.Reverse(sets))
            for (int i = 0; i < set.Pictures.Count; i++) { pictures[first + i] = set.Pictures[i]; types[first + i] = set.Types.ElementAtOrDefault(i); }
        foreach (var (set, first) in sets)
            foreach (var part in set.Parts)
            {
                string name = part.Name;
                for (int n = 2; parts.Any(p => p.Item2 == name); n++) name = $"{part.Name} ({n})";
                parts.Add((part.Id, name, first + part.First, part.Count));
            }
        return new OwnTileset(sets[0].Drawn.Name, pictures, types) { Parts = parts };
    }

    /// <summary>The map's main tileset alone: the one the painting tools add their tiles to (null: none).</summary>
    private OwnTileset MainOf(int mapId) => _project.Map(mapId) is { } m && _project.Tileset(m.Tileset) is { } ts ? DrawTileset(ts) : null;

    private OwnTileset DrawTileset(BookTileset ts)
    {
        List<uint[]> tiles;
        if (ts.Surfaces != null)
        {
            try { tiles = GameEngine.RunFirst(() => SurfaceRecipe.RenderAll(ts.Surfaces, SurfaceRecipe.LocalTile)).GetAwaiter().GetResult(); }
            catch (Exception ex) { throw new InvalidDataException("Cannot reconstruct local surface tiles: " + ex.Message, ex); }
        }
        else tiles = CutTiles(TilesetFile(ts));
        // (a painted map's sheet: its last row is filled with empty tiles, which are not of the set)
        if (BlendArt.Is(ts.Picture) && ts.Types != null && ts.Types.Length < tiles.Count) tiles.RemoveRange(ts.Types.Length, tiles.Count - ts.Types.Length);
        string name = string.IsNullOrWhiteSpace(ts.Name) ? $"{ts.Id}" : ts.Name;
        var parts = new List<(int, string, int, int)>();
        int from = OriginOf(ts) is { } origin ? Math.Min(ts.FromCount ?? 0, tiles.Count) : 0;
        if (from > 0) parts.Add((ts.From.Value, NameOf(_project.Tileset(ts.From.Value)), 0, from));
        if (from < tiles.Count) parts.Add((ts.Id, name, from, tiles.Count - from));
        return new OwnTileset(name, tiles, ts.Types ?? new int[tiles.Count]) { Parts = parts };
    }

    /// <summary>The picture a painted map's sheet began with (null: none, or it is gone).</summary>
    private BookTileset OriginOf(BookTileset ts) => !IsPicked(ts) && ts.From is int id && ts.FromCount > 0 && _project.Tileset(id) is { } o && IsPicked(o) ? o : null;

    private static bool HasTileset(BookMap m, int id) => id > 0 && (m.Tileset == id || m.MoreTilesets?.Contains(id) == true);
    private static bool HasTilesets(BookMap m) => m.Tileset > 0 || m.MoreTilesets is { Count: > 0 };

    /// <summary>A new tileset from a PNG (its width and height multiples of 16): its id, or -1 (not a picture of tiles).</summary>
    internal int NewTileset(string png, string name)
    {
        int count = CutTiles(png).Count;
        if (count == 0) return -1;
        _project.Tilesets ??= new();
        int id = _project.Tilesets.Count == 0 ? 1 : _project.Tilesets.Max(t => t.Id) + 1;
        _project.Tilesets.Add(new BookTileset { Id = id, Name = name, Picture = KeepTileset(id, png), Types = new int[count] });
        return id;
    }

    /// <summary>A tileset's picture taken again, from a PNG drawn further: its number, its name, its tiles' types and the
    /// maps that have it stay. Null when it is done, else why not.</summary>
    internal string TakeTilesetAgain(int id, string png)
    {
        if (_project.Tilesets?.FirstOrDefault(t => t.Id == id) is not { } ts) return "This tileset is not in the project any more.";
        int count = CutTiles(png).Count;
        if (count == 0) return "This picture has no 16 x 16 tile: its width and height must be 16 pixels or more (multiples of 16).";
        if (count > _project.MostTiles(ts)) return $"This picture has {count:n0} tiles; this tileset can have {_project.MostTiles(ts):n0} here, because maps have it together with other tilesets. Import it as a new tileset instead.";
        foreach (var m in _project.Maps.Where(m => HasTileset(m, id)))
        {
            int most = OwnTilesUsed(m, id).DefaultIfEmpty(-1).Max();
            if (most >= count) return $"This picture has {count} tile{(count > 1 ? "s" : "")}, and the map \"{m.Name}\" uses tile {most + 1}: keep at least that many.";
        }
        (ts.Surfaces, ts.Picture) = (null, KeepTileset(id, png));
        var types = ts.Types ?? Array.Empty<int>();
        Array.Resize(ref types, count);
        ts.Types = types;
        _tilesetSources.Remove(id);
        TilesetsChanged();
        return null;
    }

    /// <summary>A tileset's tile given a type (the game's tile attribute).</summary>
    internal void SetTilesetType(int id, int tile, int type)
    {
        if (_project.Tilesets?.FirstOrDefault(t => t.Id == id) is not { } ts || tile < 0 || ts.Types == null || tile >= ts.Types.Length || ts.Types[tile] == type) return;
        ts.Types[tile] = type;
        // (on a map whose ground was blended since, too)
        foreach (var sheet in _project.Tilesets.Where(t => OriginOf(t) == ts && tile < t.FromCount && tile < t.Types?.Length)) sheet.Types[tile] = type;
        TilesetsChanged();
    }

    internal void RenameTileset(int id, string name)
    {
        if (_project.Tilesets?.FirstOrDefault(t => t.Id == id) is not { } ts || ts.Name == name || string.IsNullOrWhiteSpace(name)) return;
        ts.Name = name.Trim();
        TilesetsChanged();
    }

    /// <summary>A tileset taken away (the maps that had it: none; their own tiles show their ground).</summary>
    internal void RemoveTileset(int id)
    {
        if (_project.Tilesets?.FirstOrDefault(t => t.Id == id) is not { } ts) return;
        SyncWorldTiles();
        _project.Tilesets.Remove(ts);
        if (_project.Tilesets.Count == 0) _project.Tilesets = null;
        bool here = false;
        foreach (var m in _project.Maps.Where(m => HasTileset(m, id))) here |= TakeOff(m, id);
        TilesetsChanged();
        if (here) _ = Redraw();
    }

    /// <summary>The tiles of a tileset a map uses (their place in the tileset), on all its layers.</summary>
    private IEnumerable<int> OwnTilesUsed(BookMap m, int set)
    {
        int first = BookMap.OwnBase + _project.TilesetsOf(m).FirstOrDefault(s => s.Set.Id == set).First, key = FieldKey(m.Id);
        int end = first + (_project.Tileset(set)?.Types?.Length ?? 0);
        return FieldTilesNow(m.Id).Cast<int>().Concat(UpperOf(key).Cast<int>())
            .Concat(m.Layers?.SelectMany(l => BookUpper.Decode(l.Tiles, l.Width * l.Height)) ?? Array.Empty<int>())
            .Where(t => t >= first && t < end).Select(t => t - first);
    }

    // A map without a tileset it had: its tiles there show the ground (they come back with it). True: it is the map open.
    private bool TakeOff(BookMap m, int id)
    {
        if (m.Tileset == id) m.Tileset = 0;
        m.MoreTilesets?.Remove(id);
        if (m.MoreTilesets?.Count == 0) m.MoreTilesets = null;
        _drawn.Remove((MapKind.Field, m.Id)); _thumbs.Remove((MapKind.Field, m.Id));
        return _open?.Kind == MapKind.Field && _open.Id == m.Id;
    }

    /// <summary>A tileset given to the map open, beside those it has: one step.</summary>
    internal void GiveTileset(int id)
    {
        if (_open?.Kind != MapKind.Field || _project.Map(_open.Id) is not { } m || _project.Tileset(id) is not { } set || HasTileset(m, id)) return;
        SyncWorldTiles();
        var step = Begin($"Add the tileset {set.Name}", new[] { "world" }, session: false);
        bool done = _project.AddTileset(m, id);
        End(step);
        if (!done) { _state.Text = NoRoom(NameOf(set)); return; }
        ShowAdded(m, id, NameOf(set));
    }

    /// <summary>A tileset taken off the map open: one step. Its tiles on the map show the ground.</summary>
    internal void TakeTilesetOff(int id)
    {
        if (_open?.Kind != MapKind.Field || _project.Map(_open.Id) is not { } m || _project.Tileset(id) is not { } set || !HasTileset(m, id)) return;
        int used = OwnTilesUsed(m, id).Count();
        bool main = m.Tileset == id;
        SyncWorldTiles();
        var step = Begin($"Take the tileset {set.Name} off {m.Name}", new[] { "world" }, session: false);
        TakeOff(m, id);
        End(step);
        _ = Redraw();
        _state.Text = $"\"{set.Name}\" is off this map" + (used > 0 ? $"; {used:n0} tile{(used == 1 ? "" : "s")} of it show{(used == 1 ? "s" : "")} the ground now. {(main ? "Choose it in Map properties" : "Add it again")} to get them back" : "") + ". Undo: Ctrl+Z.";
    }

    // ---- the project's own tiles taken from one of its maps to another

    /// <summary>The tileset a tile copied on a map is of (mainSet: that map's main one), and its place in it.</summary>
    private BookTileset TilesetOfTile(int tile, int mainSet, out int place)
    {
        place = tile - BookMap.OwnBase;
        int n = place;
        if (_project.Tileset(mainSet) is { } main && n < (main.Types?.Length ?? 0)) return main;
        var set = _project.Tilesets?.FirstOrDefault(s => s.First is int f && n >= f && n - f < (s.Types?.Length ?? 0));
        place -= set?.First ?? 0;
        return set;
    }

    /// <summary>A tile copied on a map as another has it; -1: that one has not its tileset.</summary>
    private int OwnOn(BookMap to, int tile, int mainSet)
    {
        if (to == null) return -1;
        if (TilesetOfTile(tile, mainSet, out int place) is not { } set) return mainSet > 0 && to.Tileset == mainSet ? tile : -1;
        foreach (var (s, first) in _project.TilesetsOf(to)) if (s == set) return BookMap.OwnBase + first + place;
        return -1;
    }

    // one drawn by the painting tools belongs to its map
    private static bool IsPicked(BookTileset t) => t is { Surfaces: null } && !BlendArt.Is(t.Picture);

    /// <summary>The tilesets a map needs for tiles copied on another.</summary>
    private List<BookTileset> TilesetsMissing(BookMap to, IEnumerable<int> tiles, int mainSet) =>
        tiles.Where(IsOwnClipboardTile).Distinct().Where(t => OwnOn(to, t, mainSet) < 0).Select(t => TilesetOfTile(t, mainSet, out _)).Distinct().ToList();

    /// <summary>The maps with a tileset drawn again (its tiles, types or name changed).</summary>
    private void TilesetsChanged()
    {
        foreach (var m in _project.Maps.Where(HasTilesets)) { _drawn.Remove((MapKind.Field, m.Id)); _thumbs.Remove((MapKind.Field, m.Id)); }
        if (_open?.Kind == MapKind.Field && _project.Map(_open.Id) is { } open && HasTilesets(open)) _ = Redraw();
    }

    /// <summary>The tilesets' pictures written beside the game data (those no longer used taken away).</summary>
    private void WriteTilesets(string dataPath)
    {
        string dir = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(dataPath)) ?? "", BookTileset.Folder);
        var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var ts in _project.Tilesets ?? new())
        {
            // Generated surfaces are reconstructed on demand by both the editor and game.
            if (ts.Surfaces != null) continue;
            string to = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(dataPath)) ?? "", ts.Picture);
            keep.Add(Path.GetFileName(to));
            if (!_tilesetSources.TryGetValue(ts.Id, out var src) && (_tilesetUnsaved.Contains(ts.Picture) || !File.Exists(to))) src = TilesetFile(ts);
            if (File.Exists(src) && !string.Equals(Path.GetFullPath(src), Path.GetFullPath(to), StringComparison.OrdinalIgnoreCase))
            {
                Directory.CreateDirectory(dir);
                if (BlendArt.Is(to)) { File.WriteAllBytes(to, BlendKept(ts, src)); _blendNamed[ts.Picture] = src; }
                else File.Copy(src, to, true);
            }
        }
        if (Directory.Exists(dir))
        {
            foreach (var f in Directory.GetFiles(dir))
            {
                string n = Path.GetFileName(f), name = $"{BookTileset.Folder}/{n}";
                if (keep.Contains(n)) continue;
                if (!BlendArt.Is(f) && !_tilesetKept.ContainsKey(name)) KeepTileset(name, File.ReadAllBytes(f), n);   // (Undo may bring it back)
                File.Delete(f);
            }
            if (Directory.GetFileSystemEntries(dir).Length == 0) Directory.Delete(dir);
        }
    }
}
