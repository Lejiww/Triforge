using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

/// <summary>A sprite put in an overworld area: its cell (16-pixel tiles from the area's top left) and its type.</summary>
public sealed record OverworldSprite(int X, int Y, int Type)
{
    /// <summary>The game data's own sprite made from its type (the database's variant number), 0 none.</summary>
    public int Variant { get; init; }
}

/// <summary>A door into rooms (an entrance) or a hole of the overworld: its area, its cell, the game's entrance it takes.</summary>
public sealed record OverworldDoor(int Area, int X, int Y, int Entrance);

/// <summary>
/// The places of the overworld's sprites, secrets, doors and holes of a game data, in the game's own tables (the
/// running game's, <see cref="GameData.Assets"/>, or a file's, <see cref="GameDataFile"/>):
/// <list type="bullet">
/// <item>sprites: kOverworldSpriteOffs (a list's place for each of the world's three steps x 144 areas) into
/// kOverworldSprites (y, x, type; 0xff ends a list), as Overworld's GetOverworldSpritePtr reads them;</item>
/// <item>secrets: kOverworldSecrets_Offs (each of the 128 areas) into kOverworldSecrets (the tile's place, what; 0xffff
/// ends a list);</item>
/// <item>entrances: kOverworld_Entrance_Area / _Pos / _Id (as Overworld_FindEntrance), holes: kFallHole_Area / _Pos /
/// _Entrances (as Overworld_GetPitDestination): the area, the map16 grid's byte offset, the entrance.</item>
/// </list>
/// Lists the game shares between areas (the empty one by most) are given an area its own when it changes; the steps of
/// one area sharing a list keep sharing it. Nothing is written back unless changed, so an unchanged file stays the
/// same bytes.
/// </summary>
public sealed partial class OverworldPlaces
{
    private const int Steps = 3, AreaSlots = 144;

    // sprites: each slot (step * 144 + area) -> a list, lists shared as the game shares them
    private readonly int[] _spriteSlot = new int[Steps * AreaSlots];
    private readonly List<List<OverworldSprite>> _spriteLists = new();
    private readonly int[] _secretSlot = new int[128];
    private readonly List<List<OverworldSecret>> _secretLists = new();
    /// <summary>The doors into rooms, every area's, in the game's order.</summary>
    public List<OverworldDoor> Entrances { get; } = new();
    /// <summary>The holes Link falls into rooms through, every area's.</summary>
    public List<OverworldDoor> Holes { get; } = new();
    private bool _spritesChanged, _secretsChanged, _doorsChanged, _holesChanged;

    /// <summary>Something was changed since read or last written.</summary>
    public bool Changed => _spritesChanged || _secretsChanged || _doorsChanged || _holesChanged;

    // the game's item drops by secret code (tables.py's kSpriteDropToNameIdx: the sprite each code makes)
    private static readonly int[] kDropSprite = { 0xd9, 0x3e, 0x79, 0xd9, 0xdc, 0xd8, 0xda, 0xe4, 0xe1, 0xdc, 0xd8, 0xdf, 0xe0, 0x0b, 0x42, 0xd3, 0x41, 0xd4, 0xd9, 0xe3, 0xd8 };

    /// <summary>The sprite a secret's code makes (a rupee, a bee...), or -1 (a hole, a warp, nothing...).</summary>
    public static int SecretSprite(int code) => code is >= 1 and <= 21 ? (OwnSecrets is { } own && own[code - 1] >= 0 ? own[code - 1] : kDropSprite[code - 1]) : -1;

    /// <summary>The game data's own secrets (the database's "drops"), by code - 1: a sprite type, 0 nothing, -1 the game's.</summary>
    internal static int[] OwnSecrets;

    /// <summary>The secret codes the editor offers.</summary>
    public static readonly int[] SecretCodes = Enumerable.Range(1, 21).Where(c => c != 4).Concat(new[] { 4, 0x80, 0x82, 0x84, 0x86, 0x88 }).ToArray();

    /// <summary>Reads them from a game data.</summary>
    public OverworldPlaces(IGameTables f)
    {
        // sprites
        var offs = f.Get("kOverworldSpriteOffs");
        var data = f.Get("kOverworldSprites");
        var byOffset = new Dictionary<int, int>();
        int slots = Math.Min(Steps * AreaSlots, offs.Length / 2);
        for (int s = 0; s < Steps * AreaSlots; s++)
        {
            int o = s < slots ? offs[s * 2] | offs[s * 2 + 1] << 8 : -1;
            if (o < 0 || o >= data.Length) { _spriteSlot[s] = -1; continue; }
            if (!byOffset.TryGetValue(o, out int id))
            {
                var l = new List<OverworldSprite>();
                for (int p = o; p + 2 < data.Length && data[p] != 0xff; p += 3) l.Add(new OverworldSprite(data[p + 1], data[p], data[p + 2]));
                byOffset[o] = id = _spriteLists.Count;
                _spriteLists.Add(l);
            }
            _spriteSlot[s] = id;
        }
        // secrets
        offs = f.Get("kOverworldSecrets_Offs");
        data = f.Get("kOverworldSecrets");
        byOffset.Clear();
        for (int a = 0; a < 128; a++)
        {
            int o = offs[a * 2] | offs[a * 2 + 1] << 8;
            if (!byOffset.TryGetValue(o, out int id))
            {
                var l = new List<OverworldSecret>();
                for (int p = o; data[p] != 0xff || data[p + 1] != 0xff; p += 3)
                {
                    int raw = data[p] | data[p + 1] << 8, pos = (raw & 0x7fff) / 2;
                    l.Add(new OverworldSecret(pos % 64, pos / 64, (SecretKind)data[p + 2], (raw & 0x8000) != 0));
                }
                byOffset[o] = id = _secretLists.Count;
                _secretLists.Add(l);
            }
            _secretSlot[a] = id;
        }
        // entrances, holes
        ReadDoors(f, "kOverworld_Entrance_Area", "kOverworld_Entrance_Pos", "kOverworld_Entrance_Id", Entrances);
        ReadDoors(f, "kFallHole_Area", "kFallHole_Pos", "kFallHole_Entrances", Holes);
        // as read: a table whose events are back to these is written back with the file's own bytes
        _origSpriteSlot = _spriteSlot.ToArray(); _origSprites = _spriteLists.Select(l => l.ToList()).ToList();
        _origSecretSlot = _secretSlot.ToArray(); _origSecrets = _secretLists.Select(l => l.ToList()).ToList();
        _origDoors = Entrances.ToList(); _origHoles = Holes.ToList();
        foreach (var n in kAssets) _origBytes[n] = f.Get(n);
    }

    private static readonly string[] kAssets = { "kOverworldSprites", "kOverworldSpriteOffs", "kOverworldSecrets", "kOverworldSecrets_Offs",
        "kOverworld_Entrance_Area", "kOverworld_Entrance_Pos", "kOverworld_Entrance_Id", "kFallHole_Area", "kFallHole_Pos", "kFallHole_Entrances" };
    private readonly int[] _origSpriteSlot, _origSecretSlot;
    private readonly List<List<OverworldSprite>> _origSprites;
    private readonly List<List<OverworldSecret>> _origSecrets;
    private readonly List<OverworldDoor> _origDoors, _origHoles;
    private readonly Dictionary<string, byte[]> _origBytes = new();

    private static bool SameSlots<T>(int[] slot, List<List<T>> lists, int[] oslot, List<List<T>> olists) =>
        slot.Length == oslot.Length && Enumerable.Range(0, slot.Length).All(s => (slot[s] < 0) == (oslot[s] < 0) && (slot[s] < 0 || lists[slot[s]].SequenceEqual(olists[oslot[s]])));

    private void Original(IGameTables f, params string[] names) { foreach (var n in names) f.Set(n, _origBytes[n]); }

    private static void ReadDoors(IGameTables f, string area, string pos, string id, List<OverworldDoor> into)
    {
        var a = f.Get(area);
        var p = f.Get(pos);
        var e = f.Get(id);
        int n = Math.Min(a.Length / 2, Math.Min(p.Length / 2, e.Length));
        for (int i = 0; i < n; i++)
        {
            int t = (p[i * 2] | p[i * 2 + 1] << 8) / 2;
            into.Add(new OverworldDoor(a[i * 2] | a[i * 2 + 1] << 8, t % 64, t / 64, e[i]));
        }
    }

    // ---------------------------------------------------------------- reading an area's

    private static int Slot(int area, int step) => step * AreaSlots + (area >= 0x80 ? area - 0x80 + 128 : area);

    /// <summary>An area's sprites at a step of the story (0 the start, 1 Zelda rescued, 2 Agahnim beaten; the Dark World's: any).</summary>
    public IReadOnlyList<OverworldSprite> Sprites(int area, int step)
    {
        if (area >= 0x90) return Array.Empty<OverworldSprite>();
        int id = _spriteSlot[Slot(area, step)];
        return id < 0 ? Array.Empty<OverworldSprite>() : _spriteLists[id];
    }

    /// <summary>
    /// The sprites given the variants put at their places (the database's "placed": by area and tile), as read - the
    /// lists, and those as the game data had them, not marked changed.
    /// </summary>
    public void TagVariants(Func<int, OverworldSprite, int> variantOf)
    {
        void Tag(List<List<OverworldSprite>> lists, int[] slots)
        {
            var done = new HashSet<int>();
            for (int area = 0; area < 0x90; area++)
                for (int step = 0; step < Steps; step++)
                {
                    int id = slots[Slot(area, step)];
                    if (id < 0 || !done.Add(id)) continue;
                    var l = lists[id];
                    for (int i = 0; i < l.Count; i++) if (variantOf(area, l[i]) is int v and > 0) l[i] = l[i] with { Variant = v };
                }
        }
        Tag(_spriteLists, _spriteSlot);
        Tag(_origSprites, _origSpriteSlot);
    }

    /// <summary>Every sprite put with a variant: its area, the sprite.</summary>
    public IEnumerable<(int Area, OverworldSprite Sprite)> Variants()
    {
        for (int area = 0; area < 0x90; area++)
            for (int step = 0; step < Steps; step++)
                foreach (var s in Sprites(area, step))
                    if (s.Variant > 0) yield return (area, s);
    }

    /// <summary>An area's secrets (under bushes, rocks...).</summary>
    public IReadOnlyList<OverworldSecret> Secrets(int area) => area < 0x80 ? _secretLists[_secretSlot[area]] : Array.Empty<OverworldSecret>();

    // ---------------------------------------------------------------- changing an area's

    /// <summary>An area's sprites of a step replaced (its list made its own when other areas shared it).</summary>
    public void SetSprites(int area, int step, IEnumerable<OverworldSprite> sprites)
    {
        int slot = Slot(area, step), id = _spriteSlot[slot];
        if (id < 0) return;
        // the slots sharing this list: this area's (other steps) keep sharing it; another area's keeps the old one
        var mine = Enumerable.Range(0, Steps).Select(s => Slot(area, s)).Where(s => _spriteSlot[s] == id).ToList();
        bool others = Enumerable.Range(0, Steps * AreaSlots).Any(s => _spriteSlot[s] == id && !mine.Contains(s));
        if (others)
        {
            id = _spriteLists.Count;
            _spriteLists.Add(new List<OverworldSprite>());
            foreach (int s in mine) _spriteSlot[s] = id;
        }
        _spriteLists[id] = sprites.ToList();
        _spritesChanged = true;
    }

    /// <summary>An area's secrets replaced (its list made its own when other areas shared it).</summary>
    public void SetSecrets(int area, IEnumerable<OverworldSecret> secrets)
    {
        int id = _secretSlot[area];
        if (Enumerable.Range(0, 128).Any(a => a != area && _secretSlot[a] == id))
        {
            id = _secretLists.Count;
            _secretLists.Add(new List<OverworldSecret>());
            _secretSlot[area] = id;
        }
        _secretLists[id] = secrets.ToList();
        _secretsChanged = true;
    }

    /// <summary>Every entrance and hole as they are (in their order).</summary>
    public (List<OverworldDoor> Entrances, List<OverworldDoor> Holes) AllDoors() => (Entrances.ToList(), Holes.ToList());
    /// <summary>Every entrance and hole put back as given.</summary>
    public void SetAllDoors(List<OverworldDoor> entrances, List<OverworldDoor> holes)
    {
        if (!Entrances.SequenceEqual(entrances)) { Entrances.Clear(); Entrances.AddRange(entrances); _doorsChanged = true; }
        if (!Holes.SequenceEqual(holes)) { Holes.Clear(); Holes.AddRange(holes); _holesChanged = true; }
    }

    /// <summary>The entrances (or holes) of one area replaced, the others' kept in place.</summary>
    public void SetDoors(bool holes, int area, IEnumerable<OverworldDoor> doors)
    {
        var list = holes ? Holes : Entrances;
        var keep = list.Where(d => d.Area != area).ToList();
        list.Clear();
        list.AddRange(keep);
        list.AddRange(doors.Select(d => d with { Area = area }));
        if (holes) _holesChanged = true; else _doorsChanged = true;
    }

    // ---------------------------------------------------------------- writing

    /// <summary>The changed tables written into the game data (a file is saved by <see cref="GameDataFile.Save"/>; the
    /// running game reads them as it next loads an area).</summary>
    public void WriteTo(IGameTables f)
    {
        if (_spritesChanged && SameSlots(_spriteSlot, _spriteLists, _origSpriteSlot, _origSprites))
        {
            _origSpriteSlot.CopyTo(_spriteSlot, 0);
            _spriteLists.Clear(); _spriteLists.AddRange(_origSprites.Select(l => l.ToList()));
            Original(f, "kOverworldSprites", "kOverworldSpriteOffs");
        }
        else if (_spritesChanged)
        {
            // the lists in the slots' order, the same list written once (the bytes depend on the sprites only)
            var data = new List<byte>();
            var seen = new Dictionary<string, int>();
            var offs = (byte[])_origBytes["kOverworldSpriteOffs"].Clone();
            for (int s = 0; s < offs.Length / 2 && s < _spriteSlot.Length; s++)
            {
                if (_spriteSlot[s] < 0) continue;
                var l = _spriteLists[_spriteSlot[s]];
                string key = string.Join(";", l.Select(x => $"{x.X},{x.Y},{x.Type}"));
                if (!seen.TryGetValue(key, out int o))
                {
                    seen[key] = o = data.Count;
                    foreach (var x in l) { data.Add((byte)x.Y); data.Add((byte)x.X); data.Add((byte)x.Type); }
                    data.Add(0xff);
                }
                if (o > 0xffff) throw new InvalidOperationException("The overworld holds too many sprites for the game's table (its places are counted in 16 bits): take some away.");
                offs[s * 2] = (byte)o; offs[s * 2 + 1] = (byte)(o >> 8);
            }
            f.Set("kOverworldSprites", data.ToArray());
            f.Set("kOverworldSpriteOffs", offs);
        }
        if (_secretsChanged && SameSlots(_secretSlot, _secretLists, _origSecretSlot, _origSecrets))
        {
            _origSecretSlot.CopyTo(_secretSlot, 0);
            _secretLists.Clear(); _secretLists.AddRange(_origSecrets.Select(l => l.ToList()));
            Original(f, "kOverworldSecrets", "kOverworldSecrets_Offs");
        }
        else if (_secretsChanged)
        {
            var data = new List<byte>();
            var seen = new Dictionary<string, int>();
            var offs = new byte[256];
            for (int a = 0; a < 128; a++)
            {
                var l = _secretLists[_secretSlot[a]];
                string key = string.Join(";", l.Select(x => $"{x.X},{x.Y},{(int)x.What},{x.TopBit}"));
                if (!seen.TryGetValue(key, out int o))
                {
                    seen[key] = o = data.Count;
                    foreach (var s in l)
                    {
                        int pos = (s.Y * 64 + s.X) * 2 | (s.TopBit ? 0x8000 : 0);
                        data.Add((byte)pos); data.Add((byte)(pos >> 8)); data.Add((byte)s.What);
                    }
                    data.Add(0xff); data.Add(0xff);
                }
                if (o > 0xffff) throw new InvalidOperationException("The overworld holds too many secrets for the game's table: take some away.");
                offs[a * 2] = (byte)o; offs[a * 2 + 1] = (byte)(o >> 8);
            }
            f.Set("kOverworldSecrets", data.ToArray());
            f.Set("kOverworldSecrets_Offs", offs);
        }
        if (_doorsChanged && Entrances.SequenceEqual(_origDoors)) Original(f, "kOverworld_Entrance_Area", "kOverworld_Entrance_Pos", "kOverworld_Entrance_Id");
        else if (_doorsChanged) WriteDoors(f, "kOverworld_Entrance_Area", "kOverworld_Entrance_Pos", "kOverworld_Entrance_Id", Entrances);
        if (_holesChanged && Holes.SequenceEqual(_origHoles)) Original(f, "kFallHole_Area", "kFallHole_Pos", "kFallHole_Entrances");
        else if (_holesChanged) WriteDoors(f, "kFallHole_Area", "kFallHole_Pos", "kFallHole_Entrances", Holes);
        _spritesChanged = _secretsChanged = _doorsChanged = _holesChanged = false;
    }

    private static void WriteDoors(IGameTables f, string area, string pos, string id, List<OverworldDoor> list)
    {
        var a = new byte[list.Count * 2];
        var p = new byte[list.Count * 2];
        var e = new byte[list.Count];
        if (list.Any(d => d.Entrance > 0xff)) throw new InvalidOperationException("A door or hole takes an entrance past the game's 256.");
        for (int i = 0; i < list.Count; i++)
        {
            var d = list[i];
            int t = (d.Y * 64 + d.X) * 2;
            a[i * 2] = (byte)d.Area; a[i * 2 + 1] = (byte)(d.Area >> 8);
            p[i * 2] = (byte)t; p[i * 2 + 1] = (byte)(t >> 8);
            e[i] = (byte)d.Entrance;
        }
        f.Set(area, a);
        f.Set(pos, p);
        f.Set(id, e);
    }
}
