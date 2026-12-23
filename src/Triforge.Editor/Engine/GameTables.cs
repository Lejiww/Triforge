using Triforge.Api;
namespace Triforge.Editor.Engine;

/// <summary>
/// A table of the game made of columns, one asset a column, a row a thing (an entrance, an exit, a starting point):
/// each column's values 1 or 2 bytes wide, some several to a row (an entrance's 8 camera bounds). Read from a game
/// data, changed, rows added (a copy of another), only the changed columns written back.
/// </summary>
public sealed class ColumnTable
{
    /// <summary>A column: its asset, its value's width (1 or 2 bytes), how many values a row has.</summary>
    public sealed record Column(string Asset, int Width, int PerRow = 1);

    private readonly Column[] _columns;
    private readonly Dictionary<string, byte[]> _data = new();
    private readonly HashSet<string> _changed = new();

    public int Count { get; private set; }
    public bool Changed => _changed.Count > 0;
    public IReadOnlyList<Column> Columns => _columns;

    public ColumnTable(GameDataFile f, params Column[] columns)
    {
        _columns = columns;
        Count = int.MaxValue;
        foreach (var c in columns)
        {
            _data[c.Asset] = (byte[])f.Get(c.Asset).Clone();
            Count = Math.Min(Count, _data[c.Asset].Length / (c.Width * c.PerRow));
        }
    }

    private Column Col(string asset) => _columns.First(c => c.Asset == asset);

    public int Get(string asset, int row, int k = 0)
    {
        var c = Col(asset);
        int o = (row * c.PerRow + k) * c.Width;
        var d = _data[asset];
        return c.Width == 2 ? d[o] | d[o + 1] << 8 : d[o];
    }

    public void Set(string asset, int row, int value, int k = 0)
    {
        if (Get(asset, row, k) == value) return;
        var c = Col(asset);
        int o = (row * c.PerRow + k) * c.Width;
        var d = _data[asset];
        d[o] = (byte)value;
        if (c.Width == 2) d[o + 1] = (byte)(value >> 8);
        _changed.Add(asset);
    }

    /// <summary>A row's values, every column's (a column of several: each of them), in the columns' order.</summary>
    public int[] Row(int row)
    {
        var r = new List<int>();
        foreach (var c in _columns)
            for (int k = 0; k < c.PerRow; k++) r.Add(Get(c.Asset, row, k));
        return r.ToArray();
    }

    public void SetRow(int row, int[] values)
    {
        int i = 0;
        foreach (var c in _columns)
            for (int k = 0; k < c.PerRow; k++) Set(c.Asset, row, values[i++], k);
    }

    /// <summary>A new row, a copy of <paramref name="like"/>'s; its number.</summary>
    public int Add(int like)
    {
        foreach (var c in _columns)
        {
            int size = c.Width * c.PerRow;
            var d = _data[c.Asset];
            var b = new byte[d.Length + size];
            d.CopyTo(b, 0);
            Array.Copy(d, like * size, b, Count * size, size);
            _data[c.Asset] = b;
            _changed.Add(c.Asset);
        }
        return Count++;
    }

    /// <summary>The last row taken away (a row added and undone).</summary>
    public void RemoveLast()
    {
        Count--;
        foreach (var c in _columns)
        {
            _data[c.Asset] = _data[c.Asset][..(Count * c.Width * c.PerRow)];
            _changed.Add(c.Asset);
        }
    }

    public void WriteTo(GameDataFile f)
    {
        foreach (var a in _changed) f.Set(a, (byte[])_data[a].Clone());
        _changed.Clear();
    }

    /// <summary>The table as it is (to put back: an undo, a window cancelled).</summary>
    public object Snapshot() => (_data.ToDictionary(kv => kv.Key, kv => (byte[])kv.Value.Clone()), Count);

    public static bool Same(object a, object b)
    {
        var (da, ca) = ((Dictionary<string, byte[]>, int))a;
        var (db, cb) = ((Dictionary<string, byte[]>, int))b;
        return ca == cb && da.Count == db.Count && da.All(k => db.TryGetValue(k.Key, out var v) && v.AsSpan().SequenceEqual(k.Value));
    }

    public static byte[] Bytes(object snap, string asset) => (((Dictionary<string, byte[]>, int))snap).Item1[asset];

    public void Restore(object snap)
    {
        var (data, count) = ((Dictionary<string, byte[]>, int))snap;
        foreach (var (k, v) in data)
            if (!v.AsSpan().SequenceEqual(_data[k])) { _data[k] = (byte[])v.Clone(); _changed.Add(k); }
        Count = count;
    }
}

/// <summary>
/// The game's tables behind the events, as the event window changes them:
/// <list type="bullet">
/// <item>entrances (kEntranceData_*: the room, Link's place, the view - scroll, camera, its bounds -, the quadrants,
/// the layer, the doorway, the floor, the dungeon, the graphics, the music; the game's 133, more added after);</item>
/// <item>exits (kExitData_*: the room left, the area, Link's place, the view, the doors drawn opened);</item>
/// <item>the game's starting points (kStartingPoint_*: the house, the sanctuary, the cave...: like an entrance, with
/// the entrance it stands for);</item>
/// <item>each area's sign text (kOverworld_SignText), each room's telepathy message (kDungeonRoomTeleMsg), the rooms
/// whose pits hurt Link instead of dropping him (kDungeonPitsHurtPlayer).</item>
/// </list>
/// </summary>
public sealed class EventTables
{
    public const string E = "kEntranceData_", X = "kExitData_", S = "kStartingPoint_";

    public ColumnTable Entrances { get; }
    public ColumnTable Exits { get; }
    public ColumnTable Starts { get; }
    public ColumnTable Signs { get; }
    public ColumnTable Telepathy { get; }
    /// <summary>The overworld's layout: kOverworldMapIsSmall (1 small, 0 each cell of a large area; the Light World, the Dark World, the special areas).</summary>
    public ColumnTable Layout { get; }
    /// <summary>
    /// Where the bird puts Link (kBirdTravel_*: an area and the view, as an exit has them): rows 0-7 the flute's 8 places,
    /// 8 the pyramid, 9 on where each whirlpool leads (whirlpool j: row 9 + j).
    /// </summary>
    public ColumnTable Birds { get; }
    /// <summary>The areas with a whirlpool (kWhirlpoolAreas: the area's top left screen; whirlpool j leads to bird row 9 + j).</summary>
    public ColumnTable Whirlpools { get; }
    public const string B = "kBirdTravel_";
    private readonly List<int> _pitsHurt = new();
    private bool _pitsChanged;

    public bool Changed => Entrances.Changed || Exits.Changed || Starts.Changed || Signs.Changed || Telepathy.Changed || Layout.Changed || Birds.Changed || Whirlpools.Changed || _pitsChanged;

    private static ColumnTable.Column[] EntranceColumns(string p, bool start) =>
        new ColumnTable.Column[]
        {
            new(p + "rooms", 2), new(p + "relativeCoords", 1, 8), new(p + "scrollX", 2), new(p + "scrollY", 2),
            new(p + "playerX", 2), new(p + "playerY", 2), new(p + "cameraX", 2), new(p + "cameraY", 2),
            new(p + "blockset", 1), new(p + "floor", 1), new(p + "palace", 1), new(p + "doorwayOrientation", 1),
            new(p + "startingBg", 1), new(p + "quadrant1", 1), new(p + "quadrant2", 1), new(p + "doorSettings", 2),
            new(p + "musicTrack", 1),
        }.Concat(start ? new ColumnTable.Column[] { new(p + "entrance", 1) } : Array.Empty<ColumnTable.Column>()).ToArray();

    public EventTables(GameDataFile f)
    {
        Entrances = new ColumnTable(f, EntranceColumns(E, false));
        Starts = new ColumnTable(f, EntranceColumns(S, true));
        Exits = new ColumnTable(f,
            new(X + "ScreenIndex", 1), new("kExitDataRooms", 2), new(X + "Map16LoadSrcOff", 2), new(X + "ScrollX", 2),
            new(X + "ScrollY", 2), new(X + "XCoord", 2), new(X + "YCoord", 2), new(X + "CameraXScroll", 2),
            new(X + "CameraYScroll", 2), new(X + "NormalDoor", 2), new(X + "FancyDoor", 2), new(X + "Unk1", 1), new(X + "Unk3", 1));
        Signs = new ColumnTable(f, new ColumnTable.Column("kOverworld_SignText", 2));
        Telepathy = new ColumnTable(f, new ColumnTable.Column("kDungeonRoomTeleMsg", 2));
        Layout = new ColumnTable(f, new ColumnTable.Column("kOverworldMapIsSmall", 1));
        Birds = new ColumnTable(f,
            new(B + "ScreenIndex", 2), new(B + "Map16LoadSrcOff", 2), new(B + "ScrollX", 2), new(B + "ScrollY", 2), new(B + "LinkXCoord", 2),
            new(B + "LinkYCoord", 2), new(B + "CameraXScroll", 2), new(B + "CameraYScroll", 2), new(B + "Unk1", 1), new(B + "Unk3", 1));
        Whirlpools = new ColumnTable(f, new ColumnTable.Column("kWhirlpoolAreas", 2));
        var pits = f.Get("kDungeonPitsHurtPlayer");
        for (int i = 0; i + 1 < pits.Length; i += 2) _pitsHurt.Add(pits[i] | pits[i + 1] << 8);
    }

    public bool PitsHurt(int room) => _pitsHurt.Contains(room);

    /// <summary>Every table as it is (to put back).</summary>
    public object Snapshot() => (Entrances.Snapshot(), Exits.Snapshot(), Starts.Snapshot(), Signs.Snapshot(), Telepathy.Snapshot(), _pitsHurt.ToList(), Layout.Snapshot(), Birds.Snapshot(), Whirlpools.Snapshot());

    /// <summary>Whether two snapshots hold the same values.</summary>
    public static bool Same(object a, object b)
    {
        var (e1, x1, st1, si1, te1, p1, l1, b1, w1) = ((object, object, object, object, object, List<int>, object, object, object))a;
        var (e2, x2, st2, si2, te2, p2, l2, b2, w2) = ((object, object, object, object, object, List<int>, object, object, object))b;
        return ColumnTable.Same(e1, e2) && ColumnTable.Same(x1, x2) && ColumnTable.Same(st1, st2) && ColumnTable.Same(si1, si2)
            && ColumnTable.Same(te1, te2) && ColumnTable.Same(l1, l2) && p1.SequenceEqual(p2) && ColumnTable.Same(b1, b2) && ColumnTable.Same(w1, w2);
    }

    /// <summary>The overworld's layout (kOverworldMapIsSmall) a snapshot holds.</summary>
    public static byte[] LayoutBytes(object snap)
    {
        var lay = (((object, object, object, object, object, List<int>, object, object, object))snap).Item7;
        return ColumnTable.Bytes(lay, "kOverworldMapIsSmall");
    }

    public void Restore(object snap)
    {
        var (e, x, st, si, te, pits, lay, birds, whirl) = ((object, object, object, object, object, List<int>, object, object, object))snap;
        Entrances.Restore(e); Exits.Restore(x); Starts.Restore(st); Signs.Restore(si); Telepathy.Restore(te); Layout.Restore(lay);
        Birds.Restore(birds); Whirlpools.Restore(whirl);
        if (!pits.SequenceEqual(_pitsHurt)) { _pitsHurt.Clear(); _pitsHurt.AddRange(pits); _pitsChanged = true; }
    }

    public void SetPitsHurt(int room, bool hurt)
    {
        if (PitsHurt(room) == hurt) return;
        if (hurt) _pitsHurt.Add(room); else _pitsHurt.Remove(room);
        _pitsChanged = true;
    }

    public void WriteTo(GameDataFile f)
    {
        Entrances.WriteTo(f);
        Exits.WriteTo(f);
        Starts.WriteTo(f);
        Signs.WriteTo(f);
        Telepathy.WriteTo(f);
        Layout.WriteTo(f);
        Birds.WriteTo(f);
        Whirlpools.WriteTo(f);
        if (_pitsChanged)
        {
            f.Set("kDungeonPitsHurtPlayer", _pitsHurt.SelectMany(r => new[] { (byte)r, (byte)(r >> 8) }).ToArray());
            _pitsChanged = false;
        }
    }

    // ---------------------------------------------------------------- the view, from Link's place

    /// <summary>
    /// An entrance's (or a starting point's) view made from Link's place in its room, as the game's own entrances
    /// have it: the scroll Link in the middle of the part of the room shown together (the layout's quadrants), the
    /// camera's thresholds 0x7F / 0x77 past it, the view's bounds (relativeCoords), the quadrants. Learned from the
    /// game's entrances where its own rule is not one (the quadrants' bytes by layout and quarter).
    /// </summary>
    public void PlaceLink(ColumnTable t, string p, int row, int room, int x, int y, int layout)
    {
        int col = room & 15, line = room >> 4;
        bool right = x >= 256, bottom = y >= 256;
        var (q1, q2, relY, relX) = LearnedView(layout, right, bottom);
        bool fullX = (q1 >> 4) == 2, fullY = (q1 & 15) == 2;
        int sx = fullX ? Math.Clamp(x - 0x78, 0, 0x100) : right ? 0x100 : 0;
        int sy = fullY ? Math.Clamp(y - 0x6d, 0, 0x110) : bottom ? 0x110 : 0x10;
        t.Set(p + "rooms", row, room);
        t.Set(p + "playerX", row, col * 512 + x);
        t.Set(p + "playerY", row, line * 512 + y);
        t.Set(p + "scrollX", row, col * 512 + sx);
        t.Set(p + "scrollY", row, line * 512 + sy);
        t.Set(p + "cameraX", row, sx + 0x7f);
        t.Set(p + "cameraY", row, sy + (t.Get(p + "doorwayOrientation", row) != 0 ? 0x77 : 0x78));   // in a doorway: a pixel less (the game's own)
        t.Set(p + "quadrant1", row, q1);
        t.Set(p + "quadrant2", row, q2);
        for (int k = 0; k < 4; k++) t.Set(p + "relativeCoords", row, line * 2 + relY[k], k);
        for (int k = 0; k < 4; k++) t.Set(p + "relativeCoords", row, col * 2 + relX[k], 4 + k);
    }

    private Dictionary<(int, bool, bool), (int, int, int[], int[])> _learned;
    private Func<int, int> _layoutOf;

    /// <summary>The rooms' layouts (the Rooms tool's, as changed), for the view's learning.</summary>
    public void UseLayouts(Func<int, int> layoutOf) { _layoutOf = layoutOf; _learned = null; }

    private (int Q1, int Q2, int[] RelY, int[] RelX) LearnedView(int layout, bool right, bool bottom)
    {
        if (_learned == null)
        {
            var votes = new Dictionary<(int, bool, bool), Dictionary<string, (int, int, int[], int[], int)>>();
            for (int i = 0; i < Entrances.Count; i++)
            {
                int room = Entrances.Get(E + "rooms", i);
                if (room >= MapCatalog.RoomCount || _layoutOf == null) continue;
                int px = Entrances.Get(E + "playerX", i) & 0x1ff, py = Entrances.Get(E + "playerY", i) & 0x1ff;
                int col = room & 15, line = room >> 4;
                var relY = Enumerable.Range(0, 4).Select(k => Entrances.Get(E + "relativeCoords", i, k) - line * 2).ToArray();
                var relX = Enumerable.Range(0, 4).Select(k => Entrances.Get(E + "relativeCoords", i, 4 + k) - col * 2).ToArray();
                var key = (_layoutOf(room), px >= 256, py >= 256);
                int q1 = Entrances.Get(E + "quadrant1", i), q2 = Entrances.Get(E + "quadrant2", i);
                string id = $"{q1} {q2} {string.Join(",", relY)} {string.Join(",", relX)}";
                if (!votes.TryGetValue(key, out var v)) votes[key] = v = new();
                v[id] = v.TryGetValue(id, out var o) ? (q1, q2, relY, relX, o.Item5 + 1) : (q1, q2, relY, relX, 1);
            }
            _learned = votes.ToDictionary(kv => kv.Key, kv =>
            {
                var best = kv.Value.Values.OrderByDescending(x => x.Item5).First();
                return (best.Item1, best.Item2, best.Item3, best.Item4);
            });
        }
        if (_learned.TryGetValue((layout, right, bottom), out var l)) return l;
        // a layout and quarter the game's entrances never use: the quarter alone, its own bounds
        int q2d = (right ? 0x10 : 0) | (bottom ? 2 : 0);
        return (0, q2d, bottom ? new[] { 1, 1, 1, 2 } : new[] { 0, 0, 0, 1 }, right ? new[] { 1, 1, 1, 2 } : new[] { 0, 0, 0, 1 });
    }

    /// <summary>
    /// An exit's view made from Link's place in an area (tile x, y of 16 pixels from its top left; a large area 64 x
    /// 64), as the API's ExitRegistry makes one: Link's world place, the view around him inside the area, the map's
    /// loading place, the camera's thresholds.
    /// </summary>
    public void PlaceExit(int row, int area, int tx, int ty, bool large)
    {
        // (a large area's: the screen named is the quarter the tile is in, the tile counted from the area's top left)
        int head = large ? area - (tx >= 32 ? 1 : 0) - (ty >= 32 ? 8 : 0) : area;
        PlaceExitAt(row, area, (head & 7) * 512 + tx * 16, (head >> 3 & 7) * 512 + ty * 16, large, head);
    }

    /// <summary>The same from Link's world place in pixels (kept exactly: an area's size changed).</summary>
    public void PlaceExitAt(int row, int area, int x, int y, bool large, int head = -1)
    {
        var (sx, sy, src) = ViewAt(area, x, y, large, head);
        Exits.Set(X + "ScreenIndex", row, area);
        Exits.Set(X + "XCoord", row, x);
        Exits.Set(X + "YCoord", row, y);
        Exits.Set(X + "ScrollX", row, sx);
        Exits.Set(X + "ScrollY", row, sy);
        Exits.Set(X + "Map16LoadSrcOff", row, src);
        Exits.Set(X + "CameraXScroll", row, sx + 0x85);
        Exits.Set(X + "CameraYScroll", row, sy + 0x6d);
    }

    // the view around Link's world place inside the area (its scroll, the map's loading place)
    private static (int Sx, int Sy, int Src) ViewAt(int area, int x, int y, bool large, int head)
    {
        int a = (head >= 0 ? head : area) & 0x3f;   // (the view's bounds: the area's, from its top left screen)
        int ox = (a & 7) * 512, oy = (a >> 3) * 512, size = large ? 1024 : 512;
        int sx = Math.Clamp(x - 0x78, ox, ox + size - 0x100) & ~15;
        int sy = Math.Clamp(y - 0x70, oy, oy + size - 0xe2) & ~15;   // (0xe2: the lowest view the game knows; below it, a walk south would never end)
        int vr = (sy - oy) / 16, vc = (sx - ox) / 16;
        return (sx, sy, vr * 0x80 + vc * 2);
    }

    /// <summary>
    /// Where the bird (a flute's place, a whirlpool) puts Link: tile x, y of an area (its top left screen, as the game's
    /// rows name it; a large area 64 x 64), the view around him (the fine offsets none).
    /// </summary>
    public void PlaceBird(int row, int area, int tx, int ty, bool large)
    {
        int x = (area & 7) * 512 + tx * 16, y = (area >> 3 & 7) * 512 + ty * 16;
        var (sx, sy, src) = ViewAt(area, x, y, large, area);
        Birds.Set(B + "ScreenIndex", row, area);
        Birds.Set(B + "LinkXCoord", row, x);
        Birds.Set(B + "LinkYCoord", row, y);
        Birds.Set(B + "ScrollX", row, sx);
        Birds.Set(B + "ScrollY", row, sy);
        Birds.Set(B + "Map16LoadSrcOff", row, src);
        Birds.Set(B + "CameraXScroll", row, sx + 0x85);
        Birds.Set(B + "CameraYScroll", row, sy + 0x6d);
        Birds.Set(B + "Unk1", row, 0);
        Birds.Set(B + "Unk3", row, 0);
    }

    /// <summary>
    /// An exit kept as it is for an area whose size changed (Link's place, the view, the camera, the loading place's
    /// fine offsets as the game set them): the map's loading place counted from the area's new top left screen
    /// (<paramref name="newHead"/>; it was <paramref name="oldHead"/>'s), the view moved inside the area's new bounds if
    /// it must (the camera and the loading place with it).
    /// </summary>
    public void KeepExit(int row, int oldHead, int newHead, bool large)
    {
        int oa = oldHead & 0x3f, na = newHead & 0x3f;
        int ox = (na & 7) * 512, oy = (na >> 3) * 512, size = large ? 1024 : 512;
        int src = Exits.Get(X + "Map16LoadSrcOff", row);
        src += ((oa >> 3) - (na >> 3)) * 32 * 0x80 + ((oa & 7) - (na & 7)) * 32 * 2;
        int sx = Exits.Get(X + "ScrollX", row), sy = Exits.Get(X + "ScrollY", row);
        int nx = Inside(sx, ox, ox + size - 0x100), ny = Inside(sy, oy, oy + size - 0xe2);
        if (nx != sx || ny != sy)
        {
            Exits.Set(X + "ScrollX", row, nx);
            Exits.Set(X + "ScrollY", row, ny);
            Exits.Set(X + "CameraXScroll", row, Exits.Get(X + "CameraXScroll", row) + nx - sx);
            Exits.Set(X + "CameraYScroll", row, Exits.Get(X + "CameraYScroll", row) + ny - sy);
            src += (ny - sy) / 16 * 0x80 + (nx - sx) / 16 * 2;
        }
        Exits.Set(X + "Map16LoadSrcOff", row, src);
    }

    // a view brought inside its bounds by whole tiles: its fine offset is the one the row's other values count with
    private static int Inside(int v, int low, int high) => v < low ? v + (low - v + 15 & ~15) : v > high ? v - (v - high + 15 & ~15) : v;

    /// <summary>
    /// How many of the game's entrances the view made from Link's place gives exactly (scroll, camera, bounds,
    /// quadrants): the self test's check of <see cref="PlaceLink"/>.
    /// </summary>
    public (int Same, int All) CheckViews()
    {
        int same = 0, all = 0;
        for (int i = 0; i < Entrances.Count; i++)
        {
            int room = Entrances.Get(E + "rooms", i);
            if (room >= MapCatalog.RoomCount || _layoutOf == null) continue;
            all++;
            var row = Entrances.Row(i);
            int n = Entrances.Add(i);
            PlaceLink(Entrances, E, n, room, Entrances.Get(E + "playerX", i) & 0x1ff, Entrances.Get(E + "playerY", i) & 0x1ff, _layoutOf(room));
            if (Entrances.Row(n).SequenceEqual(row)) same++;
            Entrances.RemoveLast();
        }
        return (same, all);
    }
}
