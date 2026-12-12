using Triforge.Api;

namespace Triforge.Editor.Engine;

/// <summary>
/// The game's three families of room objects (Dungeon_LoadRoom's reading of their 3 bytes): 1 the stretchable ones
/// (walls, floors, rails...: x, y and a size of 0-3 each way), 2 the single pieces (b0 0xFC on: the place packed),
/// 3 the special ones (chests, pots, stairs...: b2 0xF8 on, the id's low bits in the size's).
/// </summary>
public static class RoomObjectBytes
{
    public static int Family(RoomObject o) => o.B0 >= 0xfc ? 2 : o.B2 >= 0xf8 ? 3 : 1;

    public static int Id(RoomObject o) => Family(o) switch
    {
        2 => o.B2 & 0x3f,
        3 => (o.B2 - 0xf8) << 4 | (o.B1 & 3) << 2 | (o.B0 & 3),
        _ => o.B2,
    };

    public static int SizeX(RoomObject o) => Family(o) == 1 ? o.B0 & 3 : 0;
    public static int SizeY(RoomObject o) => Family(o) == 1 ? o.B1 & 3 : 0;

    /// <summary>The largest x a family's object can have (a stretchable or special one at x 63 would read as a single piece).</summary>
    public static int MaxX(int family) => family == 2 ? 63 : 62;

    /// <summary>An object made: family, id, place (8-pixel tiles), size (the stretchable ones).</summary>
    public static RoomObject Make(int family, int id, int x, int y, int sx = 0, int sy = 0)
    {
        x = Math.Clamp(x, 0, MaxX(family));
        y = Math.Clamp(y, 0, 63);
        var o = family switch
        {
            2 => new RoomObject((byte)(0xfc | (x >> 4) & 3), (byte)((x & 15) << 4 | (y >> 2) & 15), (byte)((y & 3) << 6 | id & 0x3f)),
            3 => new RoomObject((byte)(x << 2 | id & 3), (byte)(y << 2 | (id >> 2) & 3), (byte)(0xf8 + (id >> 4 & 7))),
            _ => new RoomObject((byte)(x << 2 | sx & 3), (byte)(y << 2 | sy & 3), (byte)id),
        };
        // never the list's own words: 0xFFF0 (the doors follow) or 0xFFFF (the layer ends)
        if (o.B1 == 0xff && o.B0 is 0xf0 or 0xff) o = Make(family, id, x, y - 1, sx, sy);
        return o;
    }

    public static RoomObject At(RoomObject o, int x, int y) => Make(Family(o), Id(o), x, y, SizeX(o), SizeY(o));
    public static RoomObject Sized(RoomObject o, int sx, int sy) => Make(Family(o), Id(o), o.X, o.Y, sx, sy);

    // The game's tables of a room's special pieces, each of a fixed size in its memory (the C's: star_shaped_switches_tile
    // 0x6A0, dung_inter_starcases 0x6B0, dung_stairs_table_1 0x6B8, dung_stairs_table_2 0x6EC): the pieces that fill each
    // (family, id, as LoadType1ObjectSubtype2 / 3 draw them). Past its size a room's loading writes over the game's
    // other variables (the game itself never does).
    public static bool IsChest(RoomObject o) => Family(o) == 3 && Id(o) is 0x19 or 0x31;
    public static bool IsBigChest(RoomObject o) => Family(o) == 3 && Id(o) == 0x31;
    public static bool IsPot(RoomObject o) => Family(o) == 3 && Id(o) == 0x2f;

    /// <summary>
    /// A pot's secret's place: the room's tilemap byte offset of its top left tile, 0x2000 when the pot is drawn on the
    /// room's other background (object layer 1: RoomDraw_SinglePot's mark, the place the game looks the secret up by).
    /// </summary>
    public static ushort PotPlace(RoomObject o, int layer) => (ushort)((o.Y * 64 + o.X) * 2 | (layer == 1 ? 0x2000 : 0));
}

/// <summary>
/// What the Rooms tool changes of one room: its floors' and layout's bytes, its objects and doors by layer (0 the
/// main one, 1 the lower, 2 the upper, as the game draws them one after the other), its pushable blocks and torches
/// (tilemap places: (y * 64 + x) * 2, 0x4000 the upper layer, a torch's 0x8000 lit from the start).
/// </summary>
public sealed class RoomShape
{
    public byte FloorByte, LayoutByte;
    public readonly List<RoomObject>[] Objects = { new(), new(), new() };
    public readonly List<RoomDoor>[] Doors = { new(), new(), new() };
    public List<ushort> Blocks = new();
    public List<ushort> Torches = new();

    public RoomShape Clone()
    {
        var c = new RoomShape { FloorByte = FloorByte, LayoutByte = LayoutByte, Blocks = Blocks.ToList(), Torches = Torches.ToList() };
        for (int l = 0; l < 3; l++) { c.Objects[l].AddRange(Objects[l]); c.Doors[l].AddRange(Doors[l]); }
        return c;
    }

    public bool SameAs(RoomShape o) => FloorByte == o.FloorByte && LayoutByte == o.LayoutByte
        && Enumerable.Range(0, 3).All(l => Objects[l].SequenceEqual(o.Objects[l]) && Doors[l].SequenceEqual(o.Doors[l]))
        && Blocks.SequenceEqual(o.Blocks) && Torches.SequenceEqual(o.Torches);

    /// <summary>
    /// The room's bytes as kDungeonRoom holds them: the floors, the layout, each layer's objects then 0xFFFF; the doors
    /// after 0xFFF0 in their layer (the game's rooms: always one list, maybe empty, in the last layer); and where the
    /// door list starts (kDungeonRoomDoorOffs points at it).
    /// </summary>
    public byte[] Encode(out int doorsAt)
    {
        var o = new List<byte> { FloorByte, LayoutByte };
        doorsAt = -1;
        int doorLayer = Doors[0].Count > 0 ? 0 : Doors[1].Count > 0 ? 1 : 2;
        for (int l = 0; l < 3; l++)
        {
            foreach (var ob in Objects[l]) { o.Add(ob.B0); o.Add(ob.B1); o.Add(ob.B2); }
            if (Doors[l].Count > 0 || l == doorLayer)
            {
                o.Add(0xf0); o.Add(0xff);
                if (doorsAt < 0) doorsAt = o.Count;
                foreach (var d in Doors[l]) { o.Add(d.Lo); o.Add(d.Type); }
            }
            o.Add(0xff); o.Add(0xff);
        }
        return o.ToArray();
    }

    /// <summary>A room read from kDungeonRoom at <paramref name="at"/> (its length in <paramref name="length"/>).</summary>
    public static RoomShape Decode(byte[] data, int at, out int length)
    {
        var s = new RoomShape { FloorByte = data[at], LayoutByte = data[at + 1] };
        int p = at + 2;
        for (int l = 0; l < 3; l++)
        {
            for (;;)
            {
                int w = data[p] | data[p + 1] << 8;
                if (w == 0xffff) { p += 2; break; }
                if (w == 0xfff0)
                {
                    p += 2;
                    for (; (data[p] | data[p + 1] << 8) != 0xffff; p += 2) s.Doors[l].Add(new RoomDoor(data[p], data[p + 1]));
                    p += 2;
                    break;
                }
                s.Objects[l].Add(new RoomObject(data[p], data[p + 1], data[p + 2]));
                p += 3;
            }
        }
        length = p - at;
        return s;
    }
}

/// <summary>
/// The rooms' objects of a game data, as the Rooms tool changes them, in the game's own tables:
/// <list type="bullet">
/// <item>kDungeonRoom (each room's floors, layout, objects by layer, doors), found through kDungeonRoomOffs and
/// kDungeonRoomDoorOffs (16-bit offsets): a changed room's bytes are added after the game's, its offsets pointed at
/// them (the game's bytes untouched); past 64 KB the table is laid again, each room once;</item>
/// <item>kMovableBlockDataInit: 99 pushable blocks (room, place), the game's fixed table: a block deleted gives its
/// line to no room (0xFFFF), a block added takes such a line;</item>
/// <item>kTorchDataInit: 0x120 bytes of lists (room, places, 0xFFFF), the game's fixed table; the game's own spare
/// list (room 0xFFFF, empty) keeps the places of the torches deleted, a torch added takes one.</item>
/// </list>
/// Nothing is written unless changed.
/// </summary>
public sealed class RoomObjects
{
    public const int NoRoom = 0xffff;
    private const int kTorchBytes = 0x120;

    private byte[] _data;
    private readonly int[] _dataAt, _doorsAt;
    private readonly RoomShape[] _rooms, _saved;
    private readonly HashSet<int> _dirty = new();   // the rooms that differ from the file as read
    private readonly byte[] _origOffs, _origDoorOffs;
    private bool _roomsWritten;
    private readonly List<(int Room, ushort Place)> _blocks = new();
    private readonly List<(int Room, List<ushort> Places)> _torches = new();
    private bool _blocksChanged, _torchesChanged;

    public bool Changed => _dirty.Count > 0 || _blocksChanged || _torchesChanged;
    public int Count => _rooms.Length;

    public RoomObjects(GameDataFile f)
    {
        _data = f.Get("kDungeonRoom");
        var offs = f.Get("kDungeonRoomOffs");
        var doors = f.Get("kDungeonRoomDoorOffs");
        int n = Math.Min(offs.Length, doors.Length) / 2;
        n = Math.Min(n, MapCatalog.RoomCount);
        _dataAt = new int[n];
        _doorsAt = new int[n];
        _rooms = new RoomShape[n];
        _saved = new RoomShape[n];
        for (int r = 0; r < n; r++)
        {
            _dataAt[r] = offs[r * 2] | offs[r * 2 + 1] << 8;
            _doorsAt[r] = doors[r * 2] | doors[r * 2 + 1] << 8;
            _rooms[r] = RoomShape.Decode(_data, _dataAt[r], out _);
            _saved[r] = _rooms[r].Clone();
        }
        var b = f.Get("kMovableBlockDataInit");
        for (int i = 0; i + 3 < b.Length; i += 4) _blocks.Add((b[i] | b[i + 1] << 8, (ushort)(b[i + 2] | b[i + 3] << 8)));
        var t = f.Get("kTorchDataInit");
        for (int i = 0; i + 1 < t.Length;)
        {
            int room = t[i] | t[i + 1] << 8;
            i += 2;
            var places = new List<ushort>();
            for (; i + 1 < t.Length && (t[i] | t[i + 1] << 8) != 0xffff; i += 2) places.Add((ushort)(t[i] | t[i + 1] << 8));
            i += 2;
            _torches.Add((room, places));
        }
        _origOffs = offs; _origDoorOffs = doors;
        foreach (var (room, place) in _blocks) if (room < n) _rooms[room].Blocks.Add(place);
        foreach (var (room, places) in _torches) if (room < n) _rooms[room].Torches.AddRange(places);
    }

    /// <summary>A room's shape as it is now (a copy: change it and give it to <see cref="Set"/>).</summary>
    public RoomShape Get(int room) => room >= 0 && room < _rooms.Length ? _rooms[room].Clone() : _extra[room].Clone();

    // the game data's own rooms past the game's (RoomBook, zelda3_rooms.json): their blocks and torches are theirs, not
    // in the game's tables
    private readonly Dictionary<int, RoomShape> _extra = new();

    /// <summary>A room the editor knows: one of the game's, or one made (past the game's).</summary>
    public bool Has(int room) => room >= 0 && room < _rooms.Length || _extra.ContainsKey(room);

    /// <summary>A room past the game's.</summary>
    public bool IsExtra(int room) => _extra.ContainsKey(room);

    /// <summary>The rooms made, past the game's.</summary>
    public IEnumerable<int> Extras => _extra.Keys.OrderBy(r => r);

    /// <summary>A room past the game's made (or replaced).</summary>
    public void PutExtra(int room, RoomShape s) => _extra[room] = s.Clone();

    /// <summary>A room past the game's taken away.</summary>
    public void DropExtra(int room) => _extra.Remove(room);

    /// <summary>Free lines of the game's block table (blocks that can still be added).</summary>
    public int FreeBlocks => _blocks.Count(b => b.Room == NoRoom);

    /// <summary>Free places of the game's torch table (torches that can still be added).</summary>
    public int FreeTorches => _torches.Where(t => t.Room == NoRoom).Sum(t => t.Places.Count);

    /// <summary>
    /// A room's new shape. Blocks and torches beyond the game's tables' free places are refused (false, nothing changed).
    /// </summary>
    public bool Set(int room, RoomShape s)
    {
        if (room >= _rooms.Length || room < 0) { _extra[room] = s.Clone(); return true; }
        var old = _rooms[room];
        if (s.Blocks.Count - old.Blocks.Count > FreeBlocks || TorchPlacesNeeded(old.Torches.Count, s.Torches.Count) > FreeTorches) return false;
        // the room's bytes written again only when they differ from the file's (undone: the file's bytes kept)
        var saved = _saved[room];
        if (s.FloorByte == saved.FloorByte && s.LayoutByte == saved.LayoutByte
            && Enumerable.Range(0, 3).All(l => s.Objects[l].SequenceEqual(saved.Objects[l]) && s.Doors[l].SequenceEqual(saved.Doors[l])))
            _dirty.Remove(room);
        else
            _dirty.Add(room);
        if (!s.Blocks.SequenceEqual(old.Blocks)) SetBlocks(room, s.Blocks);
        if (!s.Torches.SequenceEqual(old.Torches)) SetTorches(room, s.Torches);
        _rooms[room] = s.Clone();
        return true;
    }

    /// <summary>Spare torch places a room's torches going from <paramref name="had"/> to <paramref name="now"/> take (a new list: its two words too).</summary>
    public static int TorchPlacesNeeded(int had, int now) => now - had + (had == 0 && now > 0 ? 2 : 0) - (had > 0 && now == 0 ? 2 : 0);

    // a room's blocks into the table's lines: its own lines first (in order), then free ones; lines left free
    private void SetBlocks(int room, List<ushort> places)
    {
        int k = 0;
        for (int i = 0; i < _blocks.Count; i++)
            if (_blocks[i].Room == room)
                _blocks[i] = k < places.Count ? (room, places[k++]) : (NoRoom, (ushort)0);
        for (int i = 0; i < _blocks.Count && k < places.Count; i++)
            if (_blocks[i].Room == NoRoom) _blocks[i] = (room, places[k++]);
        _blocksChanged = true;
    }

    // a room's torches into its list (made in front of the spare one if it had none); the spare list keeps the size
    private void SetTorches(int room, List<ushort> places)
    {
        int spare = _torches.FindIndex(t => t.Room == NoRoom);
        int mine = _torches.FindIndex(t => t.Room == room);
        int had = mine < 0 ? 0 : _torches[mine].Places.Count;
        int bytesBefore = TorchBytes();
        if (mine < 0 && places.Count > 0)
        {
            // a new list costs its room word and its end word: two spare places
            _torches.Insert(spare, (room, new List<ushort>()));
            mine = spare++;
            _torches[spare].Places.RemoveRange(0, Math.Min(2, _torches[spare].Places.Count));
        }
        if (mine >= 0)
        {
            _torches[mine].Places.Clear();
            _torches[mine].Places.AddRange(places);
            int diff = places.Count - had;
            if (diff > 0) _torches[spare].Places.RemoveRange(0, Math.Min(diff, _torches[spare].Places.Count));
            else for (int i = 0; i < -diff; i++) _torches[spare].Places.Add(0);
            if (places.Count == 0 && _torches[mine].Room != NoRoom)
            {
                // an empty list given back: its two words become spare places
                _torches.RemoveAt(mine);
                spare = _torches.FindIndex(t => t.Room == NoRoom);
                _torches[spare].Places.Add(0);
                _torches[spare].Places.Add(0);
            }
        }
        if (TorchBytes() != bytesBefore) throw new InvalidOperationException("The torch table's size changed.");
        _torchesChanged = true;
    }

    private int TorchBytes() => _torches.Sum(t => 4 + t.Places.Count * 2);

    /// <summary>The changed tables into the game data's assets.</summary>
    public void WriteTo(GameDataFile f)
    {
        // the rooms as read: the file's own bytes again
        if (_dirty.Count == 0 && _roomsWritten)
        {
            f.Set("kDungeonRoom", _data); f.Set("kDungeonRoomOffs", _origOffs); f.Set("kDungeonRoomDoorOffs", _origDoorOffs);
            _roomsWritten = false;
        }
        // the rooms that differ from the file as read added after its bytes (made again from those each time: never growing)
        if (_dirty.Count > 0)
        {
            _roomsWritten = true;
            var data = new List<byte>(_data);
            var offs = (byte[])_origOffs.Clone();
            var doors = (byte[])_origDoorOffs.Clone();
            var at = (int[])_dataAt.Clone();
            var doorAt = (int[])_doorsAt.Clone();
            foreach (int room in _dirty.OrderBy(r => r))
            {
                byte[] bytes = _rooms[room].Encode(out int d);
                at[room] = data.Count;
                doorAt[room] = data.Count + d;
                data.AddRange(bytes);
            }
            if (data.Count > 0xffff)
            {
                // laid again: every room once (rooms sharing their bytes keep sharing them)
                data.Clear();
                var laid = new Dictionary<int, int>();
                for (int r = 0; r < _rooms.Length; r++)
                {
                    byte[] bytes;
                    int d;
                    if (_dirty.Contains(r)) bytes = _rooms[r].Encode(out d);
                    else
                    {
                        if (laid.TryGetValue(_dataAt[r], out int there)) { at[r] = there; doorAt[r] = there + (_doorsAt[r] - _dataAt[r]); continue; }
                        RoomShape.Decode(_data, _dataAt[r], out int len);
                        bytes = _data[_dataAt[r]..(_dataAt[r] + len)];
                        d = _doorsAt[r] - _dataAt[r];
                        laid[_dataAt[r]] = data.Count;
                    }
                    at[r] = data.Count;
                    doorAt[r] = data.Count + d;
                    data.AddRange(bytes);
                }
                if (data.Count > 0xffff) throw new InvalidOperationException("The rooms' objects no longer fit in the game's table (64 KB).");
            }
            for (int r = 0; r < _rooms.Length; r++)
            {
                offs[r * 2] = (byte)at[r]; offs[r * 2 + 1] = (byte)(at[r] >> 8);
                doors[r * 2] = (byte)doorAt[r]; doors[r * 2 + 1] = (byte)(doorAt[r] >> 8);
            }
            f.Set("kDungeonRoom", data.ToArray());
            f.Set("kDungeonRoomOffs", offs);
            f.Set("kDungeonRoomDoorOffs", doors);
        }
        if (_blocksChanged)
        {
            var b = new List<byte>();
            foreach (var (room, place) in _blocks) { b.Add((byte)room); b.Add((byte)(room >> 8)); b.Add((byte)place); b.Add((byte)(place >> 8)); }
            f.Set("kMovableBlockDataInit", b.ToArray());
            _blocksChanged = false;
        }
        if (_torchesChanged)
        {
            var t = new List<byte>();
            foreach (var (room, places) in _torches)
            {
                t.Add((byte)room); t.Add((byte)(room >> 8));
                foreach (var p in places) { t.Add((byte)p); t.Add((byte)(p >> 8)); }
                t.Add(0xff); t.Add(0xff);
            }
            if (t.Count != kTorchBytes) throw new InvalidOperationException("The torch table must stay 0x120 bytes.");
            f.Set("kTorchDataInit", t.ToArray());
            _torchesChanged = false;
        }
    }
}
