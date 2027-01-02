using Triforge.Api;
using Avalonia.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// The one journal of changes (RPG Maker's undo): every change - tiles, events, a room's pieces, a map's properties, an
/// area's size, the switches' names, the common events, the texts, the database - is a step holding what its parts were
/// before and after it. Ctrl+Z undoes the last step wherever it was (the map it was on opened again), Ctrl+Y does it
/// again. A step's parts:
/// <list type="bullet">
/// <item><c>tiles:N</c> an area's tiles; <c>surfaces:N</c> a project map's blended surfaces; <c>ow:N</c> an area's events (sprites of the story's three moments, secrets,
/// entrances, holes); <c>rm:N</c> a room's events (sprites, pot secrets, chests' contents); <c>ro:N</c> a room's pieces;</item>
/// <item><c>tables</c> the game's tables behind the events (entrances, exits, starting points, signs, telepathy, the
/// overworld's layout, the pits); <c>props</c> the maps' properties; <c>book</c> the events with commands, the switches,
/// the variables, the common events; <c>texts</c> the game's texts; <c>db</c> the database (sheets, palettes, sprite sets,
/// Link, the sprites' numbers and looks, drops, shops, the HUD, music and sounds).</item>
/// </list>
/// Each part holds values (copies): putting one back sets the model to it and marks what differs as to be written, so a
/// step undone after a Save is written again. "Changed" (the dot of a map, the star of the title) is where the journal is
/// against where it was saved: undone back to the saved state, nothing is changed. After each step the game data in memory
/// is written and given to the editor's engine (all its assets, not only a few tables): the pictures are always the game's.
/// </summary>
public sealed partial class MainWindow
{
    internal sealed class Step
    {
        public string Label;
        public bool RedrawTerrain;
        public string Origin;   // (the self test: where it began)
        public (MapKind Kind, int Id)? Where;
        public readonly HashSet<(MapKind, int)> Maps = new();
        public readonly Dictionary<string, object> Before = new(), After = new();
    }

    private const int MaxSteps = 500;
    private readonly List<Step> _journal = new();
    private int _at;                    // the steps done: _journal[0.._at)
    private long _dropped;              // the steps forgotten at the start (more than MaxSteps)
    private long _savedAt;              // where the journal was saved (-1: no longer reachable)
    private readonly HashSet<(MapKind, int)> _lostMaps = new();   // the maps of steps no longer in the journal, since the save
    private readonly List<Step> _sessions = new();                // windows open on a change (OK keeps it, Cancel puts it back)
    private readonly SemaphoreSlim _gate = new(1, 1);             // one change, undo or redo at a time (clicks wait their turn)
    private readonly HashSet<(MapKind, int)> _thumbStale = new();  // the maps whose pictures in "Go to a map" are old

    private long Position => _dropped + _at;
    private bool AtSaved => _savedAt == Position;

    // ---------------------------------------------------------------- making steps

    /// <summary>A change begun on the map open (or none): its parts as they are now; then <see cref="End"/>, <see cref="Revert"/> or <see cref="Discard"/>.</summary>
    internal Step Begin(string label, IEnumerable<string> parts, MapNode where = null, bool session = true)
    {
        FinishInlineDialogue();
        where ??= _open;
        var s = new Step { Label = label, Where = where == null || where.Kind == MapKind.Folder ? null : (where.Kind, where.Id) };
        if (s.Where is { } w) s.Maps.Add(w);
        foreach (var p in parts.Distinct()) s.Before[p] = Capture(p);
        if (session) { _sessions.Add(s); if (SelfTesting) s.Origin = Environment.StackTrace; }
        return s;
    }

    /// <summary>The change kept as one step (its parts that did not change left out; nothing changed: no step).</summary>
    internal void End(Step s)
    {
        _sessions.Remove(s);
        foreach (var p in s.Before.Keys) s.After[p] = Capture(p);
        Push(s);
    }

    /// <summary>The change taken back: every part as it was when it began (a window's Cancel).</summary>
    internal async Task Revert(Step s)
    {
        _sessions.Remove(s);
        foreach (var (p, v) in s.Before)
            if (!Same(p, Capture(p), v)) await Put(p, v);
    }

    /// <summary>The change forgotten (nothing was changed, or it was put back by its own window).</summary>
    internal void Discard(Step s) => _sessions.Remove(s);

    /// <summary>A step whose before and after are known (a stroke of tiles).</summary>
    private void Push(Step s)
    {
        foreach (var p in s.Before.Keys.ToList())
            if (s.After.TryGetValue(p, out var a) && Same(p, s.Before[p], a)) { s.Before.Remove(p); s.After.Remove(p); }
        if (s.Before.Count == 0) return;
        // a window open on a change takes this one in (its OK keeps both, its Cancel puts both back)
        if (_sessions.Count > 0)
        {
            var outer = _sessions[^1];
            foreach (var (p, v) in s.Before) if (!outer.Before.ContainsKey(p)) outer.Before[p] = v;
            outer.Maps.UnionWith(s.Maps);
            return;
        }
        // the steps undone are forgotten (the saved state with them, if it was one of theirs)
        if (_at < _journal.Count)
        {
            if (_savedAt > Position || _savedAt < 0)
            {
                foreach (var t in _journal.Skip(_at)) _lostMaps.UnionWith(t.Maps);
                if (_savedAt > Position) { foreach (var t in _journal.Take(_at)) _lostMaps.UnionWith(t.Maps); _savedAt = -1; }
            }
            _journal.RemoveRange(_at, _journal.Count - _at);
        }
        _journal.Add(s);
        _at++;
        while (_journal.Count > MaxSteps)
        {
            if (_savedAt == _dropped && _savedAt >= 0) { foreach (var t in _journal.Take(_at)) _lostMaps.UnionWith(t.Maps); _savedAt = -1; }
            if (_savedAt < 0) _lostMaps.UnionWith(_journal[0].Maps);
            _journal.RemoveAt(0);
            _dropped++;
            _at--;
        }
        _thumbStale.UnionWith(s.Maps);
        if (!SyncAfter(s))
        {
            // a table of the game full: the step taken back at once
            _journal.RemoveAt(--_at);
            _ = TakeBack(s);
            return;
        }
        Changed();
    }

    // a step the game data cannot hold put back (its parts as they were), the map drawn again
    private async Task TakeBack(Step s)
    {
        foreach (var (p, v) in s.Before) await Put(p, v);
        WriteModels();
        await Refresh(s, true);
        Changed();
    }

    /// <summary>The marks (the maps' dots, the title's star) and the buttons as the journal says.</summary>
    private void Changed()
    {
        _practiceChanged?.Invoke();
        RefreshMarks();
        ShowTitle();
        UpdateButtons();
    }

    // ---------------------------------------------------------------- undo, redo

    public void Undo() => _ = UndoStep(true);
    public void Redo() => _ = UndoStep(false);

    private bool CanUndo(bool back) => _sessions.Count == 0 && (back ? _at > 0 : _at < _journal.Count);

    /// <summary>What Ctrl+Z (Ctrl+Y) would undo (do again), or null.</summary>
    internal string UndoLabel(bool back) => !CanUndo(back) ? null : (back ? _journal[_at - 1] : _journal[_at]).Label;

    internal async Task UndoStep(bool back)
    {
        FinishInlineDialogue();
        if (_painting || !CanUndo(back)) return;
        await _gate.WaitAsync();
        try
        {
            if (!CanUndo(back)) return;
            var s = back ? _journal[--_at] : _journal[_at++];
            // the map it was on, opened again (RPG Maker's: the undo shows where it happens)
            if (s.Where is { } w && (_open == null || (_open.Kind, _open.Id) != w) && Find(Maps, w.Kind, w.Id) is { } node)
            {
                Select(node);
                await Open(node);
            }
            foreach (var (p, v) in back ? s.Before : s.After) await Put(p, v);
            _thumbStale.UnionWith(s.Maps);
            if (s.Before.ContainsKey("world")) DropLooseTab();
            SyncAfter(null);
            await Refresh(s, back);
            Changed();
            _state.Text = (back ? "Undone: " : "Done again: ") + s.Label + ".";
        }
        finally { _gate.Release(); }
    }

    /// <summary>The map open shown again after parts were put back (the view kept where it was).</summary>
    private async Task Refresh(Step s, bool back)
    {
        bool layout = s.Before.ContainsKey("tables") && LayoutOf(s.Before["tables"]) is var a && LayoutOf(s.After.GetValueOrDefault("tables") ?? s.Before["tables"]) is var b && !a.AsSpan().SequenceEqual(b);
        if (layout) await LayoutChanged();
        foreach (var m in s.Maps) if (_open == null || m != (_open.Kind, _open.Id)) _drawn.Remove(m);
        if (_open == null) return;
        if (_typesView) ShowTypes();
        // only the open area's tiles: already drawn
        if (!s.RedrawTerrain && s.Before.Keys.All(p => p == $"tiles:{OpenKey}" || p.StartsWith("terrain:") || p.StartsWith("depth:")) && OpenPaints && _openPicture != null) return;
        var offset = _mapScroll.Offset;
        _drawn.Remove((_open.Kind, _open.Id));
        var n = _open;
        await Open(n);
        _mapScroll.Offset = offset;
        if (_open == n) { if (_tab == SideTab.Edit) BuildEditPanel(); BuildRoomPanel(); if (_tab == SideTab.Map) BuildMapPanel(); }
    }

    private byte[] LayoutOf(object tables) => EventTables.LayoutBytes(tables);

    // the overworld's layout changed (an area's size undone): the catalog made again, the areas' work forgotten
    private async Task LayoutChanged()
    {
        foreach (int id in _work.Keys.ToList())
            if (!IsFieldKey(id) && _work[id].GetLength(0) != (MapCatalog.IsLarge(id) ? 64 : 32)) { _work.Remove(id); _drawn.Remove((MapKind.Area, id)); }
        await BuildMaps();
        foreach (var k in _drawn.Keys.Where(k => k.Item1 == MapKind.Area).ToList()) _drawn.Remove(k);
        if (_open != null && Find(Maps, _open.Kind, _open.Id) is { } again) _open = again;
        else if (_open != null && _open.Kind == MapKind.Area && Find(Maps, MapKind.Area, HeadOf(_open.Id) | _open.Id & 0x40) is { } head) _open = head;
        _world = null;
    }

    // ---------------------------------------------------------------- "changed"

    /// <summary>The maps changed since the save (the journal between the saved state and now).</summary>
    private HashSet<(MapKind, int)> ChangedMaps()
    {
        var set = new HashSet<(MapKind, int)>(_lostMaps);
        if (_savedAt < 0) { foreach (var s in _journal) set.UnionWith(s.Maps); return set; }
        long lo = Math.Min(_savedAt, Position) - _dropped, hi = Math.Max(_savedAt, Position) - _dropped;
        for (long i = lo; i < hi; i++) set.UnionWith(_journal[(int)i].Maps);
        return set;
    }

    private void RefreshMarks()
    {
        var set = ChangedMaps();
        void Walk(IEnumerable<MapNode> nodes)
        {
            foreach (var n in nodes)
            {
                bool c = n.Kind != MapKind.Folder && set.Contains((n.Kind, n.Id));
                if (n.Changed != c) n.Changed = c;
                Walk(n.Children);
            }
        }
        if (Maps != null) Walk(Maps);
        RefreshTree();
    }

    /// <summary>Saved: the journal's place now is the saved state.</summary>
    private void JournalSaved()
    {
        _savedAt = Position;
        _lostMaps.Clear();
        RefreshMarks();
    }

    // ---------------------------------------------------------------- the engine follows

    /// <summary>
    /// The game data in memory written with the changes and given whole to the editor's engine (the assets that differ).
    /// False: a table of the game cannot hold the change (the step is taken back).
    /// </summary>
    private bool SyncAfter(Step s)
    {
        try { WriteModels(); }
        catch (InvalidOperationException e)
        {
            _state.Text = e.Message;
            if (!SelfTesting) _ = Dialogs.Ask(this, "The game's table is full", e.Message, "OK");
            return false;
        }
        var assets = _file.Names.Select(n => _file.Get(n)).ToArray();
        _ = GameEngine.Sync(_file.Names.ToList(), assets);
        return true;
    }

    // ---------------------------------------------------------------- the parts

    private IEnumerable<string> EventParts(MapNode n) => n.Kind == MapKind.Field
        ? new[] { "world", "book", "texts" }
        : n.Kind == MapKind.Room
        ? new[] { $"rm:{n.Id}", $"ro:{n.Id}", "tables", "book", "props", "texts" }.Concat(n.Place != 0 ? new[] { "world" } : Array.Empty<string>())   // (world: Link's start)
        : new[] { $"ow:{n.Id}", "doors", "tables", "book", "props", "texts", "db" };   // (db: the gravestones, the flute's marks)

    private object Capture(string part)
    {
        if(part.StartsWith("extra:")){var key=DecodeExtraPart(part);return (int[,])ExtraLayerOf(key.Map,key.Layer).Clone();}
        int colon = part.IndexOf(':');
        string kind = colon < 0 ? part : part[..colon];
        int id = colon < 0 || kind == "terrain" ? 0 : int.Parse(part[(colon + 1)..]);
        switch (kind)
        {
            case "sky": return _project.Map(id)?.Overlay;
            case "tiles": return _work.TryGetValue(id, out var t) ? (int[,])t.Clone() : LoadTiles(id);
            case "upper": return (int[,])UpperOf(id).Clone();
            case "world": return WorldJson();
            case "surfaces": return SurfacesOf(id);
            case "ow":
                return new OwPart(
                    Enumerable.Range(0, 3).Select(st => id < 0x90 ? _ow.Sprites(id, st).ToList() : new List<OverworldSprite>()).ToArray(),
                    id < 0x80 ? _ow.Secrets(id).ToList() : new List<OverworldSecret>());
            case "doors": { var (e, h) = _ow.AllDoors(); return new DoorsPart(e, h); }
            case "rm": return new RmPart(_rm.Sprites(id).ToList(), _rm.Secrets(id).ToList(), _rm.ChestsOf(id).ToList());
            case "rmall": return new RmAll(Enumerable.Range(0, MapCatalog.RoomCount).Select(r => _rm.Sprites(r).ToList()).ToArray(), _rm.Chests.ToList());
            case "ro": return _ro.Has(id) ? _ro.Get(id) : null;
            case "rooms": return RoomsJson();
            case "tables": return _tables.Snapshot();
            case "tileset": return _tiles.Snapshot();
            case "decor": return _decor.ToJson();
            case "terrain": return _decor.Terrain.GetValueOrDefault(part[(colon + 1)..]);   // (one map's marks: each stroke puts new ones, none is changed)
            case "props": return _props.Snapshot();
            case "book": return _book.ToJson();
            case "texts": return _texts == null ? null : new TextsPart(_texts.Language, _texts.Values());
            case "db": return DbCapture();
        }
        throw new ArgumentException(part);
    }

    private sealed record TextsPart(string Language, string[] Values);
    private sealed record OwPart(List<OverworldSprite>[] Sprites, List<OverworldSecret> Secrets);
    private sealed record DoorsPart(List<OverworldDoor> Entrances, List<OverworldDoor> Holes);
    private sealed record RmPart(List<RmSprite> Sprites, List<RmSecret> Secrets, List<RmChest> Chests);
    // every game room's sprites and the chests (the database's dungeons: their boss, their chests)
    private sealed record RmAll(List<RmSprite>[] Sprites, List<RmChest> Chests);
    private sealed record DbPart(byte[][] Sprites, byte[][] Scenery, uint[][] Palettes, int[][] Sets, byte[] Link, object Numbers);

    private static bool Same(string part, object a, object b)
    {
        if (a == null || b == null) return a == b;
        switch (a)
        {
            case int[,] x: { var y = (int[,])b; return x.GetLength(0) == y.GetLength(0) && x.GetLength(1) == y.GetLength(1) && x.Cast<int>().SequenceEqual(y.Cast<int>()); }
            case OwPart x: { var y = (OwPart)b; return Enumerable.Range(0, 3).All(i => x.Sprites[i].SequenceEqual(y.Sprites[i])) && x.Secrets.SequenceEqual(y.Secrets); }
            case DoorsPart x: { var y = (DoorsPart)b; return x.Entrances.SequenceEqual(y.Entrances) && x.Holes.SequenceEqual(y.Holes); }
            case RmPart x: { var y = (RmPart)b; return x.Sprites.SequenceEqual(y.Sprites) && x.Secrets.SequenceEqual(y.Secrets) && x.Chests.SequenceEqual(y.Chests); }
            case RmAll x: { var y = (RmAll)b; return x.Chests.SequenceEqual(y.Chests) && x.Sprites.Zip(y.Sprites).All(z => z.First.SequenceEqual(z.Second)); }
            case RoomShape x: return x.SameAs((RoomShape)b) && x.Blocks.SequenceEqual(((RoomShape)b).Blocks) && x.Torches.SequenceEqual(((RoomShape)b).Torches);
            case string x: return x == (string)b;
            case string[] x: return x.SequenceEqual((string[])b);
            case TextsPart x: { var y = (TextsPart)b; return x.Language == y.Language && x.Values.SequenceEqual(y.Values); }
            case ValueTuple<ushort[], byte[]> x: { var y = ((ushort[], byte[]))b; return x.Item1.AsSpan().SequenceEqual(y.Item1) && x.Item2.AsSpan().SequenceEqual(y.Item2); }   // (the overworld's tiles)
            case DbPart x:
            {
                var y = (DbPart)b;
                static bool Rows<T>(T[][] p, T[][] q) => p.Length == q.Length && p.Zip(q).All(z => ReferenceEquals(z.First, z.Second) || z.First.AsSpan().SequenceEqual(z.Second));
                return Rows(x.Sprites, y.Sprites) && Rows(x.Scenery, y.Scenery) && Rows(x.Palettes, y.Palettes) && Rows(x.Sets, y.Sets)
                    && (x.Link == null ? y.Link == null : y.Link != null && x.Link.AsSpan().SequenceEqual(y.Link)) && GameSprites.Same(x.Numbers, y.Numbers);
            }
        }
        if (part == "tables") return EventTables.Same(a, b);
        if (part == "props") return MapProperties.Same(a, b);
        return Equals(a, b);
    }

    private async Task Put(string part, object v)
    {
        if(part.StartsWith("extra:")){var key=DecodeExtraPart(part);PutExtraLayer(key.Map,key.Layer,(int[,])v);return;}
        if (part=="blends") { RestoreSheet((SheetState)v); return; }
        if (part=="sketchMaps") { InvalidateSketch((int[])v); return; }
        if (part=="continentSheets") { RestoreContinentSheets((Dictionary<int,string>)v); return; }
        if (part.StartsWith("depth:")) { PutDepth(part[6..], (Dictionary<int,DecorBook.Mark>)v); return; }
        int colon = part.IndexOf(':');
        string kind = colon < 0 ? part : part[..colon];
        int id = colon < 0 || kind == "terrain" ? 0 : int.Parse(part[(colon + 1)..]);
        switch (kind)
        {
            case "sky": _project.Map(id).Overlay=(FieldOverlay)v; return;
            case "tiles":
            {
                var tiles = (int[,])((int[,])v).Clone();
                if (OpenPaints && OpenKey == id) LeaveAfter();   // (the area's own tiles shown again)
                if (OpenPaints && OpenKey == id && _openPicture != null && _work.TryGetValue(id, out var now)
                    && now.GetLength(0) == tiles.GetLength(0) && now.GetLength(1) == tiles.GetLength(1))
                {
                    var changes = new List<(int, int, int)>();
                    for (int y = 0; y < now.GetLength(0); y++)
                        for (int x = 0; x < now.GetLength(1); x++)
                            if (now[y, x] != tiles[y, x]) changes.Add((x, y, tiles[y, x]));
                    var activeLayer = _layer;
                    try { _layer = EditLayer.Lower; Apply(changes); }
                    finally { _layer = activeLayer; }
                }
                else { _work[id] = tiles; _drawn.Remove(DrawnKey(id)); if (_strips.Any(s => s.Area == id)) ShowBeside(); }
                StoreTiles(id, _work[id]);
                break;
            }
            case "upper": PutUpper(id, (int[,])v); break;
            case "ow":
            {
                var o = (OwPart)v;
                if (id < 0x90) for (int st = 0; st < 3; st++) _ow.SetSprites(id, st, o.Sprites[st]);
                if (id < 0x80) _ow.SetSecrets(id, o.Secrets);
                break;
            }
            case "doors": { var d = (DoorsPart)v; _ow.SetAllDoors(d.Entrances, d.Holes); break; }
            case "rm":
            {
                var r = (RmPart)v;
                _rm.SetSprites(id, r.Sprites);
                _rm.SetSecrets(id, r.Secrets);
                _rm.SetChests(id, r.Chests);
                break;
            }
            case "rmall":
            {
                var r = (RmAll)v;
                for (int room = 0; room < r.Sprites.Length; room++)
                    if (!_rm.Sprites(room).SequenceEqual(r.Sprites[room])) _rm.SetSprites(room, r.Sprites[room]);
                if (!_rm.Chests.SequenceEqual(r.Chests) && r.Chests.Count > 0)
                {
                    _rm.SetChests(r.Chests[0].Room, r.Chests.Where(c => c.Room == r.Chests[0].Room));   // (marked changed)
                    _rm.Chests.Clear();
                    _rm.Chests.AddRange(r.Chests);   // (in the same order)
                }
                break;
            }
            case "ro":
                if (v != null && !_ro.Set(id, (RoomShape)v)) _state.Text = "The game's table of blocks or torches is full: the room's blocks and torches could not be put back.";
                break;
            case "tables": _tables.Restore(v); break;
            case "tileset": _tiles.Restore(v); _drawn.Clear(); break;
            case "decor": _decor = DecorBook.FromJson((string)v); BuildPalette(); break;
            case "terrain":
                if (v is Dictionary<int, DecorBook.TerrainMark> marks) _decor.Terrain[part[(colon + 1)..]] = marks;
                else _decor.Terrain.Remove(part[(colon + 1)..]);
                break;
            case "props": _props.Restore(v); break;
            case "book": _book = EventBook.FromJson((string)v); break;
            case "rooms": LoadPlacesJson((string)v); break;
            case "world": LoadWorldJson((string)v); break;
            case "surfaces": PutSurfaces(id, (SurfacesPart)v); break;
            case "texts":
            {
                var t = (TextsPart)v;
                if (_texts != null && t.Language != _texts.Language) await UseLanguage(t.Language);   // (the change's language shown again)
                _texts?.PutValues(t.Values);
                break;
            }
            case "db": await DbPut((DbPart)v); break;
        }
    }

    // (the sheets not loaded yet - a change to the database's numbers only, as after an area's event: none of theirs)
    private DbPart DbCapture() => _sheets == null && _sprites == null ? null : new DbPart(
        _sheets?.Sprites.Select(s => s.Raw).ToArray() ?? Array.Empty<byte[]>(), _sheets?.Scenery.Select(s => s.Raw).ToArray() ?? Array.Empty<byte[]>(),
        _sheets?.Palettes.Select(p => p.Colors).ToArray() ?? Array.Empty<uint[]>(), _sets?.Sets.Select(s => s.ToArray()).ToArray() ?? Array.Empty<int[]>(),
        _link?.Indexes?.ToArray(), _sprites?.Snapshot());

    private async Task DbPut(DbPart d)
    {
        if (d == null) return;
        if (_sheets == null) { if (_sprites != null && d.Numbers != null) { _sprites.Restore(d.Numbers); RefreshAfter(); if (_mirrorView) MarkMirror(); } return; }
        async Task Sheets(List<SheetPicture> list, byte[][] raws)
        {
            for (int i = 0; i < list.Count && i < raws.Length; i++)
                if (!ReferenceEquals(list[i].Raw, raws[i]) && !list[i].Raw.AsSpan().SequenceEqual(raws[i])) await _sheets.Restore(list[i], raws[i], true);
        }
        await Sheets(_sheets.Sprites, d.Sprites);
        await Sheets(_sheets.Scenery, d.Scenery);
        for (int i = 0; i < _sheets.Palettes.Count && i < d.Palettes.Length; i++)
            if (!_sheets.Palettes[i].Colors.AsSpan().SequenceEqual(d.Palettes[i])) await _sheets.SetColours(_sheets.Palettes[i], d.Palettes[i].Select((c, k) => (k, c)));
        if (_sets != null)
            for (int i = 0; i < _sets.Sets.Length && i < d.Sets.Length; i++)
                if (!_sets.Sets[i].AsSpan().SequenceEqual(d.Sets[i])) await _sets.Set(i, d.Sets[i].ToArray());
        if (_link != null && d.Link != null) _link.Indexes = d.Link.ToArray();
        if (_sprites != null && d.Numbers != null) { _sprites.Restore(d.Numbers); RefreshAfter(); if (_mirrorView) MarkMirror(); }
    }

    // ---- the self test's hands
    internal byte[] TestBytes() { WriteModels(); return _file.Bytes(); }
    internal int TileAt(int x, int y) => _work[OpenKey][y, x];
    internal void TestSetting(string table, int index, byte v)
    {
        var s = Begin("Change the properties of " + _open.Name, new[] { "props", "tables" }, _open, session: false);
        _props.Set(table, index, v);
        End(s);
        _ = PropertiesApplied(_open);
    }
    internal void TestBook(Action<EventBook> change) { var s = Begin("Change the switches' names", new[] { "book" }, MapNode.None); change(_book); End(s); }
    internal void TestText(int i, string text) { var s = Begin("Change a text", new[] { "texts" }, MapNode.None); _texts.Set(i, text); End(s); }
    internal int MarkedMaps { get { int n = 0; void W(IEnumerable<MapNode> l) { foreach (var m in l) { if (m.Changed) n++; W(m.Children); } } W(Maps); return n; } }
    internal MapNode OpenMap => _open;
    internal int JournalCount => _journal.Count;
    internal long JournalPosition => Position;
    internal string OpenSessions => string.Join(" | ", _sessions.Select(s => s.Label + " " + s.Origin));
    internal int JournalAt => _at;
    internal bool IsSavedState => AtSaved;
}

/// <summary>The maps' pictures kept (the last 40 opened: an older one is drawn again when it is opened).</summary>
internal sealed class PictureCache
{
    private const int Kept = 40;
    private readonly Dictionary<(MapKind, int), MapPicture> _all = new();
    private readonly LinkedList<(MapKind, int)> _order = new();

    public IEnumerable<(MapKind, int)> Keys => _all.Keys;
    public int Count => _all.Count;

    public bool TryGetValue((MapKind, int) k, out MapPicture p)
    {
        if (!_all.TryGetValue(k, out p)) return false;
        _order.Remove(k); _order.AddLast(k);
        return true;
    }

    public bool ContainsKey((MapKind, int) k) => _all.ContainsKey(k);

    public MapPicture this[(MapKind, int) k]
    {
        get => _all[k];
        set
        {
            _all[k] = value;
            _order.Remove(k); _order.AddLast(k);
            while (_order.Count > Kept) { _all.Remove(_order.First.Value); _order.RemoveFirst(); }
        }
    }

    public bool Remove((MapKind, int) k) { _order.Remove(k); return _all.Remove(k); }
    public void Clear() { _all.Clear(); _order.Clear(); }
}
