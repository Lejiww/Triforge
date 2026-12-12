using Triforge.Api;
namespace Triforge.Editor.Engine;

/// <summary>
/// The maps' properties of a game data, as the editor changes them, in the game's own tables:
/// <list type="bullet">
/// <item>an overworld area's music and ambient sound (kOwMusicSets: the Light World's 64 areas at four steps of the
/// story - 0x00 the beginning, 0x40 before the Master Sword, 0x80 after it, 0xC0 after the tower -; kOwMusicSets2: the
/// Dark World's and the special areas', 0x40 on; low 4 bits the music, high 4 the ambient sound, as
/// Overworld_SetSongList and the area loads read them), its tile graphics (kOverworldAuxTileThemeIndexes), colours
/// (kOverworldBgPalettes), sprites' graphics and colours (kOverworldSpriteGfx / kOverworldSpritePalettes: 0x00, 0x40,
/// 0x80 the Light World's three steps, 0xC0 the Dark World);</item>
/// <item>a room's header (kDungeonRoomHeadersOffs into kDungeonRoomHeaders, 14 bytes: lights, collision, layer 2,
/// colours, graphics, sprites' graphics, effect, two tags, stairs and hole); a changed room's header is added after the
/// game's (the game's shared headers stay as they are);</item>
/// <item>the music an entrance starts (kEntranceData_musicTrack).</item>
/// <item>what each weapon's damage class does to each sprite type (kEnemyDamageData: 16 classes a type, 4 bits each, two
/// a byte; the row of the class's eight effects in the game's kEnemyDamages) - the database's "Weak to".</item>
/// </list>
/// Only the tables changed are written.
/// </summary>
public sealed class MapProperties
{
    private static readonly string[] kTables =
    {
        "kOwMusicSets", "kOwMusicSets2", "kOverworldAuxTileThemeIndexes", "kOverworldBgPalettes",
        "kOverworldSpriteGfx", "kOverworldSpritePalettes", "kEnemyDamageData",
    };
    private readonly Dictionary<string, byte[]> _t = new();
    private readonly HashSet<string> _changed = new();
    private readonly byte[] _headers;
    private readonly int[] _headerAt;
    private readonly byte[] _headerOffs;
    private readonly Dictionary<int, byte[]> _newHeaders = new();
    private readonly HashSet<int> _dirtyHeaders = new();

    public bool Changed => _changed.Count > 0 || _dirtyHeaders.Count > 0;

    public MapProperties(GameDataFile f)
    {
        foreach (var n in kTables) _t[n] = (byte[])f.Get(n).Clone();
        _headers = f.Get("kDungeonRoomHeaders");
        var offs = f.Get("kDungeonRoomHeadersOffs");
        _headerOffs = offs;
        _headerAt = new int[offs.Length / 2];
        for (int r = 0; r < _headerAt.Length; r++) _headerAt[r] = offs[r * 2] | offs[r * 2 + 1] << 8;
    }

    public byte Get(string table, int i) => _t[table][i];
    public int Size(string table) => _t[table].Length;
    public void Set(string table, int i, byte v)
    {
        if (_t[table][i] == v) return;
        _t[table][i] = v;
        _changed.Add(table);
    }

    // ---------------------------------------------------------------- a sprite type's weaknesses

    /// <summary>The row (0-15; the game takes its low 3 bits) a weapon's damage class has for a sprite type.</summary>
    public int Weakness(int type, int cls)
    {
        int i = type * 16 + cls;
        byte b = _t["kEnemyDamageData"][i / 2];
        return i % 2 == 0 ? b >> 4 : b & 0xf;
    }

    public void SetWeakness(int type, int cls, int row)
    {
        int i = type * 16 + cls;
        byte b = _t["kEnemyDamageData"][i / 2];
        Set("kEnemyDamageData", i / 2, (byte)(i % 2 == 0 ? (b & 0x0f) | (row & 15) << 4 : (b & 0xf0) | (row & 15)));
    }

    // ---------------------------------------------------------------- an area's

    /// <summary>The places of an area's music byte: four steps for the Light World, one past it.</summary>
    public static (string Table, int Index, string Step)[] MusicPlaces(int area) => area < 0x40
        ? new[] { ("kOwMusicSets", area, "Beginning"), ("kOwMusicSets", 0x40 + area, "Before the sword"), ("kOwMusicSets", 0x80 + area, "After the sword"), ("kOwMusicSets", 0xc0 + area, "After the tower") }
        : area - 0x40 < 96 ? new[] { ("kOwMusicSets2", area - 0x40, "Always") } : Array.Empty<(string, int, string)>();

    /// <summary>The places of an area's sprites' graphics and colours: the Light World's three steps, the Dark World's one.</summary>
    public static (int Index, string Step)[] SpritePlaces(int area) => area < 0x40
        ? new[] { (area, "Beginning"), (0x40 + area, "Middle"), (0x80 + area, "End") }
        : area < 0x80 ? new[] { (0xc0 + area - 0x40, "Always") } : Array.Empty<(int, string)>();

    // ---------------------------------------------------------------- a room's header

    public byte[] Header(int room)
    {
        if (_newHeaders.TryGetValue(room, out var h)) return (byte[])h.Clone();
        var r = new byte[14];
        if (room < 0 || room >= _headerAt.Length) return r;   // (a room past the game's: its header is always a new one)
        int at = _headerAt[room];
        if (at < _headers.Length) Array.Copy(_headers, at, r, 0, Math.Min(14, _headers.Length - at));
        return r;
    }

    /// <summary>A room past the game's (RoomBook) given its header, or taken away (null).</summary>
    public void PutExtra(int room, byte[] header)
    {
        if (header == null) _newHeaders.Remove(room);
        else _newHeaders[room] = (byte[])header.Clone();
    }

    public void SetHeader(int room, byte[] header)
    {
        if (header.AsSpan().SequenceEqual(Header(room))) return;
        _newHeaders[room] = (byte[])header.Clone();
        _dirtyHeaders.Add(room);
    }

    /// <summary>Everything as it is (to put back: a window cancelled).</summary>
    public object Snapshot() => (_t.ToDictionary(k => k.Key, k => (byte[])k.Value.Clone()),
        _newHeaders.ToDictionary(k => k.Key, k => (byte[])k.Value.Clone()));

    /// <summary>Whether two snapshots hold the same values.</summary>
    public static bool Same(object a, object b)
    {
        var (ta, ha) = ((Dictionary<string, byte[]>, Dictionary<int, byte[]>))a;
        var (tb, hb) = ((Dictionary<string, byte[]>, Dictionary<int, byte[]>))b;
        return ta.All(k => k.Value.AsSpan().SequenceEqual(tb[k.Key]))
            && ha.Keys.Union(hb.Keys).All(r => (ha.TryGetValue(r, out var x) ? x : null) is var p && (hb.TryGetValue(r, out var y) ? y : null) is var q
                && (p == null ? q == null : q != null && p.AsSpan().SequenceEqual(q)));
    }

    /// <summary>The values put back; whatever differs from now is marked changed (written again, even after a Save).</summary>
    public void Restore(object snap)
    {
        var (t, headers) = ((Dictionary<string, byte[]>, Dictionary<int, byte[]>))snap;
        foreach (var (k, v) in t)
            if (!v.AsSpan().SequenceEqual(_t[k])) { v.CopyTo(_t[k], 0); _changed.Add(k); }
        foreach (int r in _newHeaders.Keys.Union(headers.Keys).ToList())
        {
            byte[] want = headers.TryGetValue(r, out var h) ? h : Original(r);
            if (want.AsSpan().SequenceEqual(Header(r))) continue;
            _newHeaders[r] = (byte[])want.Clone();
            _dirtyHeaders.Add(r);
        }
    }

    private byte[] Original(int room)
    {
        var r = new byte[14];
        if (room < 0 || room >= _headerAt.Length) return r;
        int at = _headerAt[room];
        if (at < _headers.Length) Array.Copy(_headers, at, r, 0, Math.Min(14, _headers.Length - at));
        return r;
    }

    /// <summary>The changed tables into the game data's assets (the rooms past the game's go to their own file).</summary>
    public void WriteTo(GameDataFile f)
    {
        _dirtyHeaders.RemoveWhere(r => r < 0 || r >= _headerAt.Length);
        foreach (var n in _changed) f.Set(n, (byte[])_t[n].Clone());
        if (_dirtyHeaders.Count > 0 && _newHeaders.Where(h => h.Key < _headerAt.Length).All(h => h.Value.AsSpan().SequenceEqual(Original(h.Key))))
        {
            // every header back as read: the file's own bytes
            _dirtyHeaders.Clear();
            f.Set("kDungeonRoomHeaders", _headers);
            f.Set("kDungeonRoomHeadersOffs", _headerOffs);
        }
        else if (_dirtyHeaders.Count > 0)
        {
            // the headers laid again, each different one once (not added after the game's at each save)
            var offs = (byte[])f.Get("kDungeonRoomHeadersOffs").Clone();
            var data = new List<byte>();
            var at = new Dictionary<string, int>();
            for (int room = 0; room < offs.Length / 2; room++)
            {
                var h = Header(room);
                string key = Convert.ToHexString(h);
                if (!at.TryGetValue(key, out int o)) { at[key] = o = data.Count; data.AddRange(h); }
                if (o > 0xffff) throw new InvalidOperationException("The rooms' headers do not fit the game's table.");
                offs[room * 2] = (byte)o;
                offs[room * 2 + 1] = (byte)(o >> 8);
            }
            _dirtyHeaders.Clear();
            f.Set("kDungeonRoomHeaders", data.ToArray());
            f.Set("kDungeonRoomHeadersOffs", offs);
        }
        _changed.Clear();
    }
}
