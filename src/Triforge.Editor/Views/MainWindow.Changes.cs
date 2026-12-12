using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;
using BookKind = Triforge.Modding.PlaceKind;

namespace Triforge.Editor.Views;

/// <summary>
/// More › What I changed: every map, room, table and text that is no longer as in the game data it was made from (the
/// original game's, rom.json's base), each a click away, each with "Put the game's back": that one thing as in the
/// original, a step of the journal (Ctrl+Z takes it back). What the original game has not at all (made rooms, events
/// with commands, new messages) is listed too: a click shows it.
/// </summary>
public sealed partial class MainWindow
{
    private ToolListWindow _changesWindow;

    private async Task WhatIChanged()
    {
        if (_changesWindow is { IsVisible: true }) { _changesWindow.Activate(); await _changesWindow.Fill(); return; }
        _changesWindow = new ToolListWindow("What I changed", "What is no longer as in the game data this one was made from. A click goes there; Put the game's back makes that one as in the original (Ctrl+Z takes it back).",
            _ => Changes());
        _changesWindow.Show(this);
    }

    // the original game data's models (made once a window opens them)
    private sealed record Original(OverworldMaps Maps, OverworldPlaces Ow, RoomEvents Rm, RoomObjects Ro, MapProperties Props, EventTables Tables, GameTexts Texts);

    private async Task<Original> OriginalModels()
    {
        var f = new GameDataFile(OriginalDataPath() ?? _data.DataPath);
        var texts = new GameTexts(f);
        await texts.Load();
        return new Original(new OverworldMaps(f), new OverworldPlaces(f), new RoomEvents(f), new RoomObjects(f), new MapProperties(f), new EventTables(f), texts);
    }

    /// <summary>The rows of What I changed.</summary>
    internal async Task<List<ToolListWindow.Row>> Changes()
    {
        var l = new List<ToolListWindow.Row>();
        Original o;
        try { o = await OriginalModels(); }
        catch (Exception e) { l.Add(new("", "The original game data could not be read", e.Message, null)); return l; }
        const string back = "Put the game's back";
        ToolListWindow.Row Row(string group, string title, string detail, MapKind kind, int id, string part, object was) =>
            new(group, title, detail, () => GoToMap(kind, id), back, () => PutBack(title, part, was, kind, id));

        // ---- the areas: their tiles, their sprites and secrets
        for (int a = 0; a < 0xa0; a++)
        {
            if (Find(Maps, MapKind.Area, a) == null) continue;
            bool large = MapCatalog.IsLarge(a);
            int[,] was;
            try { was = o.Maps.Tiles(a, large); } catch (Exception) { continue; }
            if (!Same("tiles", Capture($"tiles:{a}"), was)) l.Add(Row("Areas", MapCatalog.AreaName(a), "its ground (tiles)", MapKind.Area, a, $"tiles:{a}", was));
            var ow = new OwPart(Enumerable.Range(0, 3).Select(st => a < 0x90 ? o.Ow.Sprites(a, st).ToList() : new List<OverworldSprite>()).ToArray(), a < 0x80 ? o.Ow.Secrets(a).ToList() : new List<OverworldSecret>());
            if (!Same("ow", Capture($"ow:{a}"), ow)) l.Add(Row("Areas", MapCatalog.AreaName(a), "its sprites and secrets", MapKind.Area, a, $"ow:{a}", ow));
        }
        var (de, dh) = o.Ow.AllDoors();
        var doors = new DoorsPart(de, dh);
        if (!Same("doors", Capture("doors"), doors)) l.Add(Row("Areas", "The doors and holes of the world", "where each area's doors and holes are, and where they lead", MapKind.Area, _open?.Kind == MapKind.Area ? _open.Id : 0, "doors", doors));

        // ---- the game's rooms: their pieces, sprites, pots, chests, properties
        for (int r = 0; r < MapCatalog.RoomCount; r++)
        {
            var shape = o.Ro.Get(r);
            if (!Same("ro", Capture($"ro:{r}"), shape)) l.Add(Row("Rooms", MapCatalog.Title(r), "its pieces (walls, floors, doors, blocks, torches)", MapKind.Room, r, $"ro:{r}", shape));
            var rm = new RmPart(o.Rm.Sprites(r).ToList(), o.Rm.Secrets(r).ToList(), o.Rm.ChestsOf(r).ToList());
            if (!Same("rm", Capture($"rm:{r}"), rm)) l.Add(Row("Rooms", MapCatalog.Title(r), "its sprites, pots and chests", MapKind.Room, r, $"rm:{r}", rm));
            var h = o.Props.Header(r);
            if (!_props.Header(r).AsSpan().SequenceEqual(h))
            {
                int room = r;
                l.Add(new("Rooms", MapCatalog.Title(r), "its properties (graphics, palette, floor, effects)", () => GoToMap(MapKind.Room, room), back, () => PutHeader(room, h)));
            }
        }

        // ---- made rooms and places, events with commands: the original has none
        foreach (var p in _places.Places)
            l.Add(new("Made by me", p.Name, $"a {(p.Kind == BookKind.Dungeon ? "dungeon" : "place")} of {_places.Rooms.Count(r => r.Place == p.Id)} rooms", () => GoToMap(MapKind.Room, _places.Rooms.FirstOrDefault(r => r.Place == p.Id)?.Id ?? 0)));
        foreach (var ev in _book.Events)
        {
            var (kind, id) = MapOfKey(ev.Map);
            l.Add(new("Made by me", $"Event: {EventTitle(ev)}", Where(ev), () => GoToMap(kind, id)));
        }
        foreach (var c in _book.Common) l.Add(new("Made by me", $"Common event: {c.Name}", $"{c.Commands.Count} commands", () => EditCommonEvents()));

        // ---- the game's tables, its texts
        if (!EventTables.Same(_tables.Snapshot(), o.Tables.Snapshot()))
            l.Add(new("Tables", "The entrances, exits, starting points, signs and telepathy", "the game's tables behind the doors and the messages", () => GoToMap(MapKind.Area, _open?.Kind == MapKind.Area ? _open.Id : 0), back, () => PutBack("The game's tables", "tables", o.Tables.Snapshot(), MapKind.Area, -1)));
        if (_texts != null)
        {
            for (int m = 0; m < _texts.Count; m++)
            {
                if (_texts.IsNew(m)) { int k = m; l.Add(new("Texts", $"Message {m + 1}: “{_texts.Short(m)}”", "a new message", () => EditTexts(k))); continue; }
                if (m >= o.Texts.Count || _texts.Get(m) == o.Texts.Get(m)) continue;
                int i = m;
                string was = o.Texts.Get(m);
                l.Add(new("Texts", $"Message {m + 1}: “{_texts.Short(m)}”", $"was: “{o.Texts.Short(m)}”", () => EditTexts(i), back, () => PutText(i, was)));
            }
        }
        // ---- the database: its own window shows each change (● before its name)
        if (_sprites?.Changed == true || DatabaseFileChanged())
            l.Add(new("Database", "The database", "sprites, items, pictures, palettes, music... (● before each changed one, and its own Put back)", () => EditDatabase()));
        return l;
    }

    private bool DatabaseFileChanged() => File.Exists(Path.Combine(Path.GetDirectoryName(_data.DataPath) ?? "", "zelda3_database.json"));

    // one part put back as the original has it: a step of the journal
    private async Task PutBack(string title, string part, object was, MapKind kind, int id)
    {
        var where = id >= 0 ? Find(Maps, kind, id) : null;
        var s = Begin($"{title}: as in the game", new[] { part }, where);
        await Put(part, was);
        End(s);
        await Refresh(s, true);
    }

    private async Task PutHeader(int room, byte[] h)
    {
        var s = Begin($"{MapCatalog.Title(room)}: its properties as in the game", new[] { "props" }, Find(Maps, MapKind.Room, room));
        _props.SetHeader(room, h);
        End(s);
        await Refresh(s, true);
    }

    private async Task PutText(int m, string was)
    {
        var s = Begin($"Message {m + 1} as in the game", new[] { "texts" }, null);
        var v = _texts.Values();
        v[m] = was;
        _texts.PutValues(v);
        End(s);
        await Refresh(s, true);
    }
}
