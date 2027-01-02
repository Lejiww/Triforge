using Avalonia;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// The project's own maps (RPG Maker's maps: zelda3_world.json beside the game data, <see cref="WorldBook"/>): outdoor
/// maps of any size, each drawn with the graphics and colours of a game area of its choice ("tiles from"), in folders
/// of the project's own tree; and where Link starts a new game. Their tiles are painted, undone and saved as an area's
/// are: in the work (<c>_work</c>) under their own keys (<see cref="FieldKey"/>), as the journal's <c>tiles:K</c> parts;
/// the book's other contents (names, folders, sizes, looks, the start) are its part <c>world</c>.
/// </summary>
public sealed partial class MainWindow
{
    /// <summary>The work's and the journal's keys of the project's maps: past every area and room.</summary>
    internal const int FieldBase = 0x100000;
    private WorldBook _project = new();
    private bool _worldBroken;

    private static int FieldKey(int id) => FieldBase + id;
    // Self-test only: model a rendered field whose working tile cache was evicted.
    internal bool TestEvictOpenFieldTiles() => _open?.Kind == MapKind.Field &&
        _drawn.ContainsKey((MapKind.Field,_open.Id)) && _work.Remove(OpenKey);
    internal async Task<bool> TestColdFieldDestinationPreview()
    {
        if(_open?.Kind!=MapKind.Field || _project.Map(_open.Id) is not {} field)return false;
        _work.Remove(OpenKey);_drawn.Remove((MapKind.Field,field.Id));
        var image=new Avalonia.Controls.Image();
        await ShowDestination(image,_open);
        return _drawn.TryGetValue((MapKind.Field,field.Id),out var mp) && image.Source!=null &&
            mp.Picture.Width==field.Width*16 && mp.Picture.Height==field.Height*16 && !_work.ContainsKey(OpenKey);
    }
    private static bool IsFieldKey(int key) => key >= FieldBase;
    /// <summary>The map open's key in the work: an area's number, a project map's <see cref="FieldKey"/>.</summary>
    private int OpenKey => _open == null ? -1 : _open.Kind == MapKind.Field ? FieldKey(_open.Id) : _open.Id;
    /// <summary>The picture's key of a work key.</summary>
    private static (MapKind, int) DrawnKey(int key) => IsFieldKey(key) ? (MapKind.Field, key - FieldBase) : (MapKind.Area, key);
    /// <summary>The map open paints tiles (an area or a project's map).</summary>
    private bool OpenPaints => _open?.Kind is MapKind.Area or MapKind.Field;
    /// <summary>The game area whose graphics and colours the map open has (a project's map: its "tiles from").</summary>
    private int LookArea => _open?.Kind == MapKind.Field ? _project.Map(_open.Id)?.Look ?? 0x2c : _open?.Id ?? 0;
    /// <summary>The game data is a project begun empty (no game maps shown but the places made).</summary>
    internal bool EmptyProject => _project.Kind == ProjectKind.Empty;
    internal WorldBook World => _project;

    private void LoadWorld()
    {
        _worldBroken = false;
        try { _project = WorldBook.Beside(_data.DataPath); }
        catch (Exception e) { _project = new WorldBook(); _worldBroken = true; _state.Text = "The project's own maps could not be read: " + e.Message; }
    }

    /// <summary>The maps the launcher made (a new project) given their tiles (the game up: its areas read).</summary>
    private void FillWorldTiles()
    {
        // a map made by the launcher (a new project): its tiles the ground of the area it takes them from
        foreach (var m in _project.Maps.Where(m => string.IsNullOrEmpty(m.Tiles) || m.Tiles == "area"))
        {
            if (m.Tiles == "area")
            {
                var a = _maps.Tiles(m.Look & 0x7f, MapCatalog.IsLarge(m.Look & 0x7f));
                var t = new int[m.Width * m.Height];
                for (int y = 0; y < m.Height; y++) for (int x = 0; x < m.Width; x++) t[y * m.Width + x] = a[y % a.GetLength(0), x % a.GetLength(1)];
                m.SetTiles(t);
            }
            else m.SetTiles(Enumerable.Repeat(AreaGround(m.Look), m.Width * m.Height).ToArray());
        }
    }

    /// <summary>A project map's tiles from the book (rows of columns).</summary>
    private int[,] BookTiles(int id)
    {
        var m = _project.Map(id);
        if (m == null) return new int[WorldBook.MinHeight, WorldBook.MinWidth];
        var flat = m.GetTiles();
        var t = new int[m.Height, m.Width];
        for (int y = 0; y < m.Height; y++)
            for (int x = 0; x < m.Width; x++) t[y, x] = flat[y * m.Width + x];
        return t;
    }

    /// <summary>The tiles of a work key as the game data has them (an area's from its tables, a project map's from the book).</summary>
    private int[,] LoadTiles(int key)
    {
        if (IsFieldKey(key)) return BookTiles(key - FieldBase);
        var tiles = _maps.Tiles(key, MapCatalog.IsLarge(key));
        if (_project.AreaLook(key) is { } saved && saved.Size == tiles.GetLength(0))
        {
            var looks = BookUpper.Decode(saved.Tiles, tiles.Length);
            for (int y = 0; y < tiles.GetLength(0); y++) for (int x = 0; x < tiles.GetLength(1); x++)
            {
                int t = looks[y * tiles.GetLength(1) + x];
                if (t >= BookMap.KeptBase && BookMap.KeptLook(t) < 128 && BookMap.GameTile(t) == tiles[y, x]) tiles[y, x] = t;
            }
        }
        return tiles;
    }

    private void SyncNativeLooks(int key, int[,] tiles)
    {
        if (key is < 0 or >= 128) return;
        string coded = BookUpper.Encode(tiles.Cast<int>().Select(t => t >= BookMap.KeptBase ? t : -1).ToArray());
        _project.AreaLooks?.RemoveAll(s => s.Area == key);
        if (coded != null)
        {
            _project.AreaLooks ??= new();
            _project.AreaLooks.Add(new BookUpper { Area = key, Size = tiles.GetLength(0), Tiles = coded });
        }
        if (_project.AreaLooks?.Count == 0) _project.AreaLooks = null;
    }

    /// <summary>The tiles of a work key written where they are kept (an area: its tables; a project map: the book at the save).</summary>
    private void StoreTiles(int key, int[,] tiles)
    {
        if (!IsFieldKey(key))
        {
            var raw = (int[,])tiles.Clone();
            for (int y = 0; y < raw.GetLength(0); y++) for (int x = 0; x < raw.GetLength(1); x++) raw[y, x] = BookMap.GameTile(raw[y, x]);
            _maps.SetTiles(key, MapCatalog.IsLarge(key), raw);
            SyncNativeLooks(key, tiles);
            return;
        }
        _work[key] = tiles;
    }

    /// <summary>The work's tiles of the project's maps into the book (before a save).</summary>
    private void SyncWorldTiles()
    {
        foreach (var (key, t) in _work)
        {
            if (!IsFieldKey(key)) { SyncNativeLooks(key, t); continue; }
            if (!IsFieldKey(key) || _project.Map(key - FieldBase) is not { } m) continue;
            if (t.GetLength(0) != m.Height || t.GetLength(1) != m.Width) continue;
            var flat = new int[m.Width * m.Height];
            for (int y = 0; y < m.Height; y++)
                for (int x = 0; x < m.Width; x++) flat[y * m.Width + x] = t[y, x];
            m.SetTiles(flat);
        }
        SyncUppers();
        SyncExtraLayers();
    }

    /// <summary>The book as it is now, its maps' tiles from the work: what the part <c>world</c> keeps.</summary>
    private string WorldJson()
    {
        SyncWorldTiles();
        return _project.ToJson();
    }

    /// <summary>The book put back as a step kept it (a map whose tiles are in the work at its size keeps them: the
    /// journal's <c>tiles:K</c> parts are theirs; one of another size takes the step's).</summary>
    private void LoadWorldJson(string json)
    {
        var old = _project;
        _project = WorldBook.FromJson(json);
        ResetExtraLayerWork();
        foreach (var key in _work.Keys.Where(IsFieldKey).ToList())
        {
            var m = _project.Map(key - FieldBase);
            if (m == null || _work[key].GetLength(0) != m.Height || _work[key].GetLength(1) != m.Width)
            { _work.Remove(key); _drawn.Remove((MapKind.Field, key - FieldBase)); _thumbs.Remove((MapKind.Field, key - FieldBase)); }
        }
        DropStaleUppers();
        // (a map whose look changed: drawn again)
        bool sets = System.Text.Json.JsonSerializer.Serialize(old.Tilesets) != System.Text.Json.JsonSerializer.Serialize(_project.Tilesets);
        foreach (var m in _project.Maps)
            if (old.Map(m.Id)?.Look != m.Look || old.Map(m.Id)?.Tileset != m.Tileset || !(old.Map(m.Id)?.MoreTilesets ?? new()).SequenceEqual(m.MoreTilesets ?? new()) || sets && HasTilesets(m)) { _drawn.Remove((MapKind.Field, m.Id)); _thumbs.Remove((MapKind.Field, m.Id)); }
        FieldsInTree();
        if (_open?.Kind == MapKind.Field && _project.Map(_open.Id) == null)
            _open = FirstField() ?? Find(Maps, MapKind.Area, 0x2c);
    }

    /// <summary>Written beside the game data (an empty book: the file taken away; one that could not be read: left as it is).</summary>
    private void WriteWorld(string dataPath)
    {
        if (_worldBroken && _project.IsEmpty) return;
        SyncWorldTiles();
        _project.WriteBeside(dataPath);
        WriteTilesets(dataPath);
    }

    // ---------------------------------------------------------------- the tree

    /// <summary>The project's own maps in the tree: its folder (the project's name) after the game's, its folders and
    /// maps inside, the dungeons, houses and caves made too; an empty project shows none of the game's maps.</summary>
    private void FieldsInTree()
    {
        Maps.RemoveAll(n => n.OwnFolder && n.Id == 0);
        if (Maps.Count > 0 && EmptyProject)
        {
            var game = Maps[0];
            game.Children.RemoveAll(c => c.Name is not ("Dungeons" or "Houses & Caves"));
            foreach (var f in game.Children) f.Children.RemoveAll(c => c.Place == 0);
        }
        // (always there: a map of the project's own can be made in any game data)
        var root = new MapNode { Name = string.IsNullOrWhiteSpace(_project.Name) ? "My maps" : _project.Name, Kind = MapKind.Folder, OwnFolder = true, Id = 0 };
        void Fill(MapNode into, int folder)
        {
            foreach (var f in _project.Folders.Where(f => f.Parent == folder))
                Fill(into.Add(new MapNode { Name = f.Name, Kind = MapKind.Folder, OwnFolder = true, Id = f.Id }), f.Id);
            foreach (var m in _project.Maps.Where(m => m.Folder == folder))
                into.Add(new MapNode { Name = m.Name, Kind = MapKind.Field, Id = m.Id });
            foreach (var (_, node) in _placeNodes.Where(p => FolderOf(p.Place) == folder)) into.Add(node);
        }
        Fill(root, 0);
        Maps.Add(root);
        if (_open?.Kind == MapKind.Field && Find(Maps, MapKind.Field, _open.Id) is { } again && again != _open)
        {
            _open = again;
            _mapName.Text = _where.Text = again.Label;
            _mapPath.Text = MapPlace(again);
        }
        RefreshMarks();   // (the tree drawn again)

    }

    // the project's folder a place made is in (one no longer there: the top)
    private int FolderOf(Triforge.Modding.BookPlace p) => _project.Folder(p.Folder) == null ? 0 : p.Folder;

    /// <summary>The first map of the project's own (the empty project opens on it).</summary>
    private MapNode FirstField() => _project.Maps.Count == 0 ? null : Find(Maps, MapKind.Field, _project.Maps[0].Id);

    /// <summary>The project's own folder of the tree (null: none).</summary>
    private MapNode OwnRoot => Maps.FirstOrDefault(n => n.OwnFolder && n.Id == 0);

    // ---------------------------------------------------------------- where Link starts

    /// <summary>The marks of a project's map: where a new game starts (the gold star), when it is there.</summary>
    private List<MapEvent> FieldMarks(int id)
    {
        var l = new List<MapEvent>();
        if (_project.Start is { Room: null } s && s.Map == id)
            l.Add(new MapEvent(EventKind.GameStart, s.X * 16 + 8, s.Y * 16 + 8, "Link starts here", "Where a new game starts (right click another tile: Link starts here)") { Source = new FieldStartRef() });
        foreach (var hidden in _project.Map(id)?.Secrets ?? new()) l.Add(Events.SecretMark(hidden));
        return l;
    }

    /// <summary>The marks of a room made: where a new game starts (the gold star), when it is there.</summary>
    private IEnumerable<MapEvent> RoomStartMark(int room)
    {
        if (_project.Start is { Room: int r } s && r == room)
            yield return new MapEvent(EventKind.GameStart, s.X * 16 + 8, s.Y * 16 + 8, "Link starts here", "Where a new game starts (right click another tile: Link starts here)") { Source = new FieldStartRef() };
    }

    /// <summary>Whether a new game can start on the map open: one of the project's own, a room made.</summary>
    private bool CanStartHere => _open?.Kind == MapKind.Field || _open?.Kind == MapKind.Room && _places.Room(_open.Id) != null;

    /// <summary>A new game starts on this tile of the project's map or room open (RPG Maker's "Set start position").</summary>
    private void SetStart(PixelPoint c)
    {
        if (_open?.Kind == MapKind.Room && _places.Room(_open.Id) is { } room)
        {
            if (c.X < 0 || c.Y < 0 || c.X > 31 || c.Y > 31) return;
            if (WallAt(true, c.X, c.Y) is { } why) { _state.Text = why; return; }
            var rs = Begin("Link starts here", new[] { "world" }, session: false);
            _project.Start = new BookStart { Room = room.Id, X = c.X, Y = c.Y };
            End(rs);
            _ = LoadEvents(_open);
            _state.Text = $"A new game starts in {MapCatalog.Title(room.Id)}, tile {c.X}, {c.Y}.";
            return;
        }
        if (_open?.Kind != MapKind.Field || _project.Map(_open.Id) is not { } m || c.X < 0 || c.Y < 0 || c.X >= m.Width || c.Y >= m.Height) return;
        var step = Begin("Link starts here", new[] { "world" }, session: false);
        _project.Start = new BookStart { Map = m.Id, X = c.X, Y = c.Y };
        End(step);
        _ = LoadEvents(_open);
        _state.Text = $"A new game starts on {m.Name}, tile {c.X}, {c.Y}.";
    }

    // ---------------------------------------------------------------- the self test's hands

    internal int[,] FieldTilesNow(int id) => _work.TryGetValue(FieldKey(id), out var t) ? t : BookTiles(id);
}
