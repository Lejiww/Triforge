using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// More › Find on the maps (Ctrl+F): where an enemy, a person, an item, a message's words, a switch or a variable, an
/// event, a map is - each place a click away. Sprites by their names (an area at each moment of the story, a room),
/// items in chests and under pots and bushes, words in the game's messages (the signs, the rooms' telepathy, the people
/// who say them, the events that show them) and in the events' own texts, switches and variables by their names.
/// </summary>
public sealed partial class MainWindow
{
    private ToolListWindow _findWindow;

    private void FindOnMaps()
    {
        if (_findWindow is { IsVisible: true }) { _findWindow.Activate(); return; }
        _findWindow = new ToolListWindow("Find on the maps", "Where it is: an enemy, a person, an item, words of a message, a switch, a variable, an event, a map.",
            find => Task.FromResult(Found(find)), search: true, hint: "Its name or words: soldier, bow, \"the master sword\", my switch...");
        _findWindow.Show(this);
    }

    private static readonly string[] kStoryWords = { "beginning", "middle", "end" };

    /// <summary>Every place the words are found (the rows of Find on the maps).</summary>
    internal List<ToolListWindow.Row> Found(string find)
    {
        var l = new List<ToolListWindow.Row>();
        if (find.Length < 2) return l;
        bool Has(string s) => s != null && s.Contains(find, StringComparison.OrdinalIgnoreCase);
        ToolListWindow.Row Row(string group, string title, string detail, MapKind kind, int id) => new(group, title, detail, () => GoToMap(kind, id));
        var rooms = Enumerable.Range(0, MapCatalog.RoomCount).Concat(MadeRooms()).ToList();

        // ---- maps by their names
        for (int a = 0; a < 0xa0; a++) if (Has(MapCatalog.AreaName(a))) l.Add(Row("Maps", MapCatalog.AreaName(a), a < 0x40 ? "Light World" : a < 0x80 ? "Dark World" : "a special area", MapKind.Area, a));
        foreach (int r in rooms.Where(r => Has(MapCatalog.Title(r)))) l.Add(Row("Maps", MapCatalog.Title(r), "a room", MapKind.Room, r));

        // ---- sprites by their names: the areas (each moment of the story) and the rooms they are put in
        var types = Enumerable.Range(0, 0x100).Where(t => Has(Events.SpriteName(t))).ToHashSet();
        if (types.Count > 0)
        {
            for (int a = 0; a < 0x80; a++)
                for (int step = 0; step < (a < 0x40 ? 3 : 1); step++)
                    foreach (var g in _ow.Sprites(a, step).Where(s => types.Contains(s.Type)).GroupBy(s => s.Type))
                        l.Add(Row("Sprites", $"{Events.SpriteName(g.Key)}{(g.Count() > 1 ? $" × {g.Count()}" : "")}", $"{MapCatalog.AreaName(a)}" + (a < 0x40 ? $" ({kStoryWords[step]})" : ""), MapKind.Area, a));
            foreach (int r in rooms)
                foreach (var g in _rm.Sprites(r).Where(s => !s.IsOverlord && types.Contains(s.Type)).GroupBy(s => (int)s.Type))
                    l.Add(Row("Sprites", $"{Events.SpriteName(g.Key)}{(g.Count() > 1 ? $" × {g.Count()}" : "")}", MapCatalog.Title(r), MapKind.Room, r));
        }

        // ---- items: in chests, under pots (rooms) and bushes, rocks... (areas)
        foreach (int r in rooms)
        {
            foreach (var c in _rm.ChestsOf(r).Where(c => Has(People.ItemName(c.Item))))
                l.Add(Row("Items", $"{People.ItemName(c.Item)}", $"{MapCatalog.Title(r)}: in {(c.Big ? "the big chest" : "a chest")}", MapKind.Room, r));
            foreach (var s in _rm.Secrets(r).Where(s => Has(RoomEvents.PotName(s.Data))))
                l.Add(Row("Items", RoomEvents.PotName(s.Data), $"{MapCatalog.Title(r)}: under a pot", MapKind.Room, r));
        }
        for (int a = 0; a < 0x80; a++)
            foreach (var s in _ow.Secrets(a).Where(s => Has(Events.SecretName((int)s.What))))
                l.Add(Row("Items", Events.SecretName((int)s.What), $"{MapCatalog.AreaName(a)}: under a bush, a rock or the ground", MapKind.Area, a));

        // ---- words of the game's messages: who says them, where
        if (_texts != null)
        {
            var messages = Enumerable.Range(0, _texts.Count).Where(m => Has(_texts.Get(m))).ToHashSet();
            foreach (int m in messages.Take(60))
            {
                string words = _texts.Short(m);
                for (int a = 0; a < 0x80 && a < _tables.Signs.Count; a++)
                    if (_tables.Signs.Get("kOverworld_SignText", a) == m) l.Add(Row("Words", $"“{words}”", $"{MapCatalog.AreaName(a)}: its signs", MapKind.Area, a));
                for (int r = 0; r < _tables.Telepathy.Count && r < MapCatalog.RoomCount; r++)
                    if (_tables.Telepathy.Get("kDungeonRoomTeleMsg", r) == m) l.Add(Row("Words", $"“{words}”", $"{MapCatalog.Title(r)}: a telepathic tile", MapKind.Room, r));
                foreach (int who in People.SayersOf(m))
                {
                    foreach (int r in rooms.Where(r => _rm.Sprites(r).Any(s => s.Type == who)).Take(4))
                        l.Add(Row("Words", $"“{words}”", $"{MapCatalog.Title(r)}: {Events.SpriteName(who)} says it", MapKind.Room, r));
                    for (int a = 0; a < 0x80; a++)
                        if (Enumerable.Range(0, a < 0x40 ? 3 : 1).Any(st => _ow.Sprites(a, st).Any(s => s.Type == who)))
                            l.Add(Row("Words", $"“{words}”", $"{MapCatalog.AreaName(a)}: {Events.SpriteName(who)} says it", MapKind.Area, a));
                }
            }
            foreach (var ev in _book.Events)
            {
                var (kind, id) = MapOfKey(ev.Map);
                foreach (var c in ev.Pages.SelectMany(p => p.Commands))
                    if (c.Op == "text" && Has(c.T) || c.Op == "message" && messages.Contains(c.Arg(0)))
                    { l.Add(Row("Words", $"“{(c.Op == "text" ? c.T : _texts.Short(c.Arg(0)))}”", $"{Where(ev)}: the event \"{EventTitle(ev)}\" shows it", kind, id)); break; }
            }
        }

        // ---- events by their names, switches and variables by theirs
        foreach (var ev in _book.Events.Where(e => Has(e.Name)))
        {
            var (kind, id) = MapOfKey(ev.Map);
            l.Add(Row("Events", EventTitle(ev), Where(ev), kind, id));
        }
        for (int n = 1; n <= _book.Switches.Count; n++)
            if (Has(_book.SwitchName(n))) l.AddRange(UseRows(false, n));
        for (int n = 1; n <= _book.Variables.Count; n++)
            if (Has(_book.VariableName(n))) l.AddRange(UseRows(true, n));
        return l.DistinctBy(r => (r.Group, r.Title, r.Detail)).ToList();   // (a large area's four screens: one row)
    }

    private static string Where(Triforge.Api.ScriptEvent ev)
    {
        var (kind, id) = MapOfKey(ev.Map);
        return id < 0 ? "a map" : kind == MapKind.Room ? MapCatalog.Title(id) : MapCatalog.AreaName(id);
    }

    // a switch's (or a variable's) uses (UsesOf: the events' pages and commands, the common events), each event's map a click away
    private IEnumerable<ToolListWindow.Row> UseRows(bool variable, int n)
    {
        string name = variable ? _book.VariableName(n) : _book.SwitchName(n);
        var uses = UsesOf(variable, n);
        foreach (string u in uses)
        {
            var ev = _book.Events.FirstOrDefault(e => u.StartsWith($"{e.Map} - {EventTitle(e)},"));
            var (kind, id) = ev == null ? (MapKind.Area, -1) : MapOfKey(ev.Map);
            string where = ev == null ? u : Where(ev) + u[ev.Map.Length..];
            yield return new(variable ? "Variables" : "Switches", name, where, ev == null ? null : () => GoToMap(kind, id));
        }
    }
}
