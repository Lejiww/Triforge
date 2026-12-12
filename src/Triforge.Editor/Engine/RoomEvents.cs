using Triforge.Api;

namespace Triforge.Editor.Engine;

/// <summary>
/// A sprite of a room as the game stores it (B0: upper floor 0x80, subtype, y; B1: subtype, x; its type). B0 0xfd /
/// 0xfe: the sprite before drops the room's big / small key. B1's top three bits all set: an overlord.
/// </summary>
public sealed record RmSprite(byte B0, byte B1, byte Type)
{
    public int X => B1 & 31;
    public int Y => B0 & 31;
    public bool IsKeyDrop => B0 >= 0xfd;
    public bool IsOverlord => (B1 & 0xe0) == 0xe0;
    public RmSprite At(int x, int y) => this with { B0 = (byte)(B0 & 0xe0 | y & 31), B1 = (byte)(B1 & 0xe0 | x & 31) };
    /// <summary>The game data's own sprite made from its type (the database's variant number), 0 none.</summary>
    public int Variant { get; init; }
}

/// <summary>
/// What a pot of a room hides: its place (the room's tilemap byte offset; 0x2000 a pot of the room's other background,
/// object layer 1, as RoomDraw_SinglePot marks it), its code.
/// </summary>
public sealed record RmSecret(ushort Position, byte Data)
{
    public int X8 => (Position & 0x1fff) / 2 % 64;
    public int Y8 => (Position & 0x1fff) / 2 / 64;
}

/// <summary>A chest's content: the room (a big chest marked), the item.</summary>
public sealed record RmChest(int Room, bool Big, int Item);

/// <summary>
/// The rooms' events of a game data, as the editor changes them, in the game's own tables: sprites
/// (kDungeonSpriteOffs into kDungeonSprites: a sort byte, then 3 bytes a sprite, 0xff), the pots' secrets
/// (kDungeonSecrets: each room's place in its first part, then the place and code of each pot, 0xffff), the chests'
/// contents (kDungeonRoomChests: the room, 0x8000 a big chest, the item; a room's in the order of its chests). Lists
/// the game shares between rooms are given a room its own when it changes. Nothing is written unless changed.
/// </summary>
public sealed class RoomEvents
{
    private readonly int[] _spriteOf;
    private readonly List<(byte Sort, List<RmSprite> Sprites)> _spriteLists = new();
    private readonly int[] _secretOf;
    private readonly List<List<RmSecret>> _secretLists = new();
    private readonly int _secretHeader;
    public List<RmChest> Chests { get; } = new();
    private bool _spritesChanged, _secretsChanged, _chestsChanged;

    public bool Changed => _spritesChanged || _secretsChanged || _chestsChanged;

    public RoomEvents(GameDataFile f)
    {
        var offs = f.Get("kDungeonSpriteOffs");
        var spr = f.Get("kDungeonSprites");
        _spriteOf = new int[offs.Length / 2];
        var seen = new Dictionary<int, int>();
        for (int r = 0; r < _spriteOf.Length; r++)
        {
            int o = offs[r * 2] | offs[r * 2 + 1] << 8;
            if (!seen.TryGetValue(o, out int id))
            {
                var l = new List<RmSprite>();
                for (int p = o + 1; spr[p] != 0xff; p += 3) l.Add(new RmSprite(spr[p], spr[p + 1], spr[p + 2]));
                seen[o] = id = _spriteLists.Count;
                _spriteLists.Add((spr[o], l));
            }
            _spriteOf[r] = id;
        }
        var sec = f.Get("kDungeonSecrets");
        // the rooms' places come first: as many as fit before the first list
        int first = sec[0] | sec[1] << 8;
        for (int r = 1; r * 2 < first; r++) first = Math.Min(first, sec[r * 2] | sec[r * 2 + 1] << 8);
        _secretHeader = first;
        _secretOf = new int[first / 2];
        seen.Clear();
        for (int r = 0; r < _secretOf.Length; r++)
        {
            int o = sec[r * 2] | sec[r * 2 + 1] << 8;
            if (!seen.TryGetValue(o, out int id))
            {
                var l = new List<RmSecret>();
                for (int p = o; (sec[p] | sec[p + 1] << 8) != 0xffff; p += 3) l.Add(new RmSecret((ushort)(sec[p] | sec[p + 1] << 8), sec[p + 2]));
                seen[o] = id = _secretLists.Count;
                _secretLists.Add(l);
            }
            _secretOf[r] = id;
        }
        var ch = f.Get("kDungeonRoomChests");
        for (int i = 0; i + 2 < ch.Length; i += 3)
        {
            int r = ch[i] | ch[i + 1] << 8;
            Chests.Add(new RmChest(r & 0x7fff, (r & 0x8000) != 0, ch[i + 2]));
        }
        // as read: a table whose events are back to these is written back with the file's own bytes
        _origSpriteOf = _spriteOf.ToArray(); _origSprites = _spriteLists.Select(l => (l.Sort, l.Sprites.ToList())).ToList();
        _origSecretOf = _secretOf.ToArray(); _origSecrets = _secretLists.Select(l => l.ToList()).ToList();
        _origChests = Chests.ToList();
        foreach (var n in new[] { "kDungeonSprites", "kDungeonSpriteOffs", "kDungeonSecrets", "kDungeonRoomChests" }) _origBytes[n] = f.Get(n);
    }

    private readonly int[] _origSpriteOf, _origSecretOf;
    private readonly List<(byte Sort, List<RmSprite> Sprites)> _origSprites;
    private readonly List<List<RmSecret>> _origSecrets;
    private readonly List<RmChest> _origChests;
    private readonly Dictionary<string, byte[]> _origBytes = new();

    private bool SpritesAsRead() => Enumerable.Range(0, _spriteOf.Length).All(r =>
        _spriteLists[_spriteOf[r]].Sort == _origSprites[_origSpriteOf[r]].Sort && _spriteLists[_spriteOf[r]].Sprites.SequenceEqual(_origSprites[_origSpriteOf[r]].Sprites));
    private bool SecretsAsRead() => Enumerable.Range(0, _secretOf.Length).All(r => _secretLists[_secretOf[r]].SequenceEqual(_origSecrets[_origSecretOf[r]]));

    public IReadOnlyList<RmSprite> Sprites(int room) => room < _spriteOf.Length ? _spriteLists[_spriteOf[room]].Sprites
        : _xSprites.TryGetValue(room, out var x) ? x.Sprites : Array.Empty<RmSprite>();
    public IReadOnlyList<RmSecret> Secrets(int room) => room < _secretOf.Length ? _secretLists[_secretOf[room]]
        : _xSecrets.TryGetValue(room, out var x) ? x : Array.Empty<RmSecret>();
    public List<RmChest> ChestsOf(int room) => room < _spriteOf.Length ? Chests.Where(c => c.Room == room).ToList()
        : _xChests.TryGetValue(room, out var x) ? x.ToList() : new List<RmChest>();

    /// <summary>
    /// The sprites given the variants put at their places (the database's "placed": by room and tile), as read - the
    /// lists, and those as the game data had them, not marked changed.
    /// </summary>
    public void TagVariants(Func<int, RmSprite, int> variantOf)
    {
        static void Tag(List<RmSprite> l, int room, Func<int, RmSprite, int> of)
        {
            for (int i = 0; i < l.Count; i++)
                if (!l[i].IsOverlord && !l[i].IsKeyDrop && of(room, l[i]) is int v and > 0) l[i] = l[i] with { Variant = v };
        }
        for (int r = 0; r < _spriteOf.Length; r++)
        {
            Tag(_spriteLists[_spriteOf[r]].Sprites, r, variantOf);
            Tag(_origSprites[_origSpriteOf[r]].Sprites, r, variantOf);
        }
        foreach (var (r, x) in _xSprites) Tag(x.Sprites, r, variantOf);
    }

    /// <summary>Every sprite put with a variant: its room, the sprite.</summary>
    public IEnumerable<(int Room, RmSprite Sprite)> Variants()
    {
        for (int r = 0; r < _spriteOf.Length; r++)
            foreach (var s in _spriteLists[_spriteOf[r]].Sprites) if (s.Variant > 0) yield return (r, s);
        foreach (var (r, x) in _xSprites)
            foreach (var s in x.Sprites) if (s.Variant > 0) yield return (r, s);
    }

    /// <summary>A room's sprite sort byte (its sprites sorted by their floor: 1).</summary>
    public byte SpriteSort(int room) => room < _spriteOf.Length ? _spriteLists[_spriteOf[room]].Sort : _xSprites.TryGetValue(room, out var x) ? x.Sort : (byte)0;

    // the rooms past the game's (RoomBook): their sprites, pots and chests are theirs, not in the game's tables
    private readonly Dictionary<int, (byte Sort, List<RmSprite> Sprites)> _xSprites = new();
    private readonly Dictionary<int, List<RmSecret>> _xSecrets = new();
    private readonly Dictionary<int, List<RmChest>> _xChests = new();

    /// <summary>A room past the game's given its sprites, pots and chests.</summary>
    public void PutExtra(int room, byte sort, IEnumerable<RmSprite> sprites, IEnumerable<RmSecret> secrets, IEnumerable<RmChest> chests)
    {
        _xSprites[room] = (sort, sprites.ToList());
        _xSecrets[room] = secrets.ToList();
        _xChests[room] = chests.Select(c => c with { Room = room }).ToList();
    }

    /// <summary>A room past the game's taken away.</summary>
    public void DropExtra(int room) { _xSprites.Remove(room); _xSecrets.Remove(room); _xChests.Remove(room); }

    public void SetSprites(int room, IEnumerable<RmSprite> sprites)
    {
        if (room >= _spriteOf.Length) { _xSprites[room] = (SpriteSort(room), sprites.ToList()); return; }
        int id = _spriteOf[room];
        if (Enumerable.Range(0, _spriteOf.Length).Any(r => r != room && _spriteOf[r] == id))
        {
            _spriteLists.Add((_spriteLists[id].Sort, new List<RmSprite>()));
            _spriteOf[room] = id = _spriteLists.Count - 1;
        }
        _spriteLists[id] = (_spriteLists[id].Sort, sprites.ToList());
        _spritesChanged = true;
    }

    public void SetSecrets(int room, IEnumerable<RmSecret> secrets)
    {
        if (room >= _secretOf.Length) { _xSecrets[room] = secrets.ToList(); return; }
        int id = _secretOf[room];
        if (Enumerable.Range(0, _secretOf.Length).Any(r => r != room && _secretOf[r] == id))
        {
            _secretLists.Add(new List<RmSecret>());
            _secretOf[room] = id = _secretLists.Count - 1;
        }
        _secretLists[id] = secrets.ToList();
        _secretsChanged = true;
    }

    /// <summary>A room's chests' contents replaced (the others' kept in place, in order).</summary>
    public void SetChests(int room, IEnumerable<RmChest> chests)
    {
        var mine = chests.ToList();
        if (room >= _spriteOf.Length) { _xChests[room] = mine.Select(c => c with { Room = room }).ToList(); return; }
        int at = Chests.FindIndex(c => c.Room == room);
        Chests.RemoveAll(c => c.Room == room);
        Chests.InsertRange(at < 0 ? Chests.Count : at, mine);
        _chestsChanged = true;
    }

    /// <summary>The changed tables into the game data's assets.</summary>
    public void WriteTo(GameDataFile f)
    {
        if (_spritesChanged && SpritesAsRead())
        {
            _origSpriteOf.CopyTo(_spriteOf, 0);
            _spriteLists.Clear(); _spriteLists.AddRange(_origSprites.Select(l => (l.Sort, l.Sprites.ToList())));
            f.Set("kDungeonSprites", _origBytes["kDungeonSprites"]); f.Set("kDungeonSpriteOffs", _origBytes["kDungeonSpriteOffs"]);
        }
        else if (_spritesChanged)
        {
            // the lists in the rooms' order, the same list written once (the bytes depend on the sprites only)
            var data = new List<byte>();
            var seen = new Dictionary<string, int>();
            var offs = new byte[_spriteOf.Length * 2];
            for (int r = 0; r < _spriteOf.Length; r++)
            {
                var (sort, l) = _spriteLists[_spriteOf[r]];
                string key = sort + ":" + string.Join(";", l.Select(x => $"{x.B0},{x.B1},{x.Type}"));
                if (!seen.TryGetValue(key, out int o))
                {
                    seen[key] = o = data.Count;
                    data.Add(sort);
                    foreach (var s in l) { data.Add(s.B0); data.Add(s.B1); data.Add(s.Type); }
                    data.Add(0xff);
                }
                if (o > 0xffff) throw new InvalidOperationException("The rooms hold too many sprites for the game's table (its places are counted in 16 bits): take some away.");
                offs[r * 2] = (byte)o; offs[r * 2 + 1] = (byte)(o >> 8);
            }
            f.Set("kDungeonSprites", data.ToArray());
            f.Set("kDungeonSpriteOffs", offs);
        }
        if (_secretsChanged && SecretsAsRead())
        {
            _origSecretOf.CopyTo(_secretOf, 0);
            _secretLists.Clear(); _secretLists.AddRange(_origSecrets.Select(l => l.ToList()));
            f.Set("kDungeonSecrets", _origBytes["kDungeonSecrets"]);
        }
        else if (_secretsChanged)
        {
            var data = new List<byte>(new byte[_secretHeader]);
            var seen = new Dictionary<string, int>();
            for (int r = 0; r < _secretOf.Length; r++)
            {
                var l = _secretLists[_secretOf[r]];
                string key = string.Join(";", l.Select(x => $"{x.Position},{x.Data}"));
                if (!seen.TryGetValue(key, out int o))
                {
                    seen[key] = o = data.Count;
                    foreach (var s in l) { data.Add((byte)s.Position); data.Add((byte)(s.Position >> 8)); data.Add(s.Data); }
                    data.Add(0xff); data.Add(0xff);
                }
                if (o > 0xffff) throw new InvalidOperationException("The rooms hold too many pots' secrets for the game's table: take some away.");
                data[r * 2] = (byte)o; data[r * 2 + 1] = (byte)(o >> 8);
            }
            f.Set("kDungeonSecrets", data.ToArray());
        }
        if (_chestsChanged && Chests.SequenceEqual(_origChests)) f.Set("kDungeonRoomChests", _origBytes["kDungeonRoomChests"]);
        else if (_chestsChanged)
        {
            var data = new List<byte>();
            foreach (var c in Chests)
            {
                int r = c.Room | (c.Big ? 0x8000 : 0);
                data.Add((byte)r); data.Add((byte)(r >> 8)); data.Add((byte)c.Item);
            }
            f.Set("kDungeonRoomChests", data.ToArray());
        }
        _spritesChanged = _secretsChanged = _chestsChanged = false;
    }

    /// <summary>What a pot's code is, in words (the overworld's drops for an item; 0x88 a hole).</summary>
    public static string PotName(int code) => code switch
    {
        0 => "Nothing",
        0x88 => "A hole",
        >= 0x80 => "Something opens",
        _ => Events.SecretName(code),
    };

    /// <summary>The pot codes the editor offers.</summary>
    public static readonly int[] PotCodes = new[] { 0 }.Concat(Enumerable.Range(1, 21).Where(c => c != 4)).Concat(new[] { 4, 0x88 }).ToArray();
}
