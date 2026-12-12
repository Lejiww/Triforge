using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

/// <summary>
/// <c>--tools9</c> (the plan's phase 9, a pro editor's tools): Check my game (nothing said of the game as it is; a door to
/// nowhere, a chest with nothing, sprites without their pictures said, the last fixed), Find on the maps (sprites, items,
/// words, each a click from its map), What I changed (each thing changed listed, put back as in the game, Ctrl+Z), a map
/// and its events exported and imported elsewhere, the map as a PNG, the game data's languages.
/// </summary>
internal static partial class SelfTest
{
    private static void Tools9(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"tools9 {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle(int k = 12) { for (int i = 0; i < k; i++) Pump(Task.Delay(25)); }
        void Go(MapKind kind, int id) { Pump(w.GoToMap(kind, id)); Settle(); }
        string Show(IEnumerable<MainWindow.Problem> ps) => string.Join("; ", ps.Take(10).Select(p => $"{p.Title} ({p.Detail})"));

        // ---------------------------------------------------------------- Check my game
        var t0 = System.Diagnostics.Stopwatch.StartNew();
        var problems = Run(w.Problems());
        Check("Check my game: the game data as it is says nothing (the original's own oddities are not the maker's)", problems.Count == 0, $"{problems.Count} in {t0.ElapsedMilliseconds} ms: {Show(problems)}");

        // a door to nowhere: an entrance to a room that is not there
        var tables = w.TablesModel;
        int entranceRoom = tables.Entrances.Get(EventTables.E + "rooms", 5);
        tables.Entrances.Set(EventTables.E + "rooms", 5, 0x7ff);
        // a chest with nothing in it: a second chest in the room of the Eastern Palace's big key
        var ro = w.RoomModel;
        var shape = ro.Get(0xc9);
        var shapeWas = shape.Clone();
        shape.Objects[0].Add(RoomObjectBytes.Make(3, 0x19, 10, 10, 0, 0));
        ro.Set(0xc9, shape);
        // sprites without their pictures: an Octorok and a Hinox in Hyrule Castle's first room
        var rm = w.RoomEventsModel;
        var spritesWas = rm.Sprites(0x55).ToList();
        rm.SetSprites(0x55, spritesWas.Append(new RmSprite(4, 8, 0x08)));
        problems = Run(w.Problems());
        Check("a door to nowhere said", problems.Any(p => p.Key.StartsWith("entrance:5:")), Show(problems));
        Check("a chest with nothing in it said, a click from its room", problems.FirstOrDefault(p => p.Key.StartsWith("chest:201:")) is { Kind: MapKind.Room, Map: 0xc9 }, Show(problems));
        var gfx = problems.FirstOrDefault(p => p.Key == "gfx:85");
        Check("sprites drawn with the wrong pictures said (their room's graphics set lacks them)", gfx != null, Show(problems));
        Check("an Octorok in a dungeon: no graphics set has its pictures, said so", gfx?.Fix == null && gfx?.Detail.Contains("no graphics set") == true, gfx?.Detail ?? "");
        // an enemy of the dungeons in an empty room whose set has not its pictures: another set has them (Fix)
        rm.SetSprites(0x55, spritesWas);
        int empty = -1;
        foreach (int r in Enumerable.Range(1, MapCatalog.RoomCount - 1).Where(r => rm.Sprites(r).Count == 0 && w.Find(MapKind.Room, r) != null))
        {
            rm.SetSprites(r, new[] { new RmSprite(6, 12, 0x8B) });
            problems = Run(w.Problems());
            gfx = problems.FirstOrDefault(p => p.Key == $"gfx:{r}");
            if (gfx?.Fix != null) { empty = r; break; }
            rm.SetSprites(r, Array.Empty<RmSprite>());
        }
        Check("a dungeon's enemy there: said, a Fix offered", gfx?.Fix != null, gfx?.Detail ?? Show(problems));
        if (gfx?.Fix != null)
        {
            Pump(gfx.Fix());
            Settle();
            var after = Run(w.Problems());
            Check("Fix: a graphics set that has them, the problem gone", !after.Any(p => p.Key == $"gfx:{empty}"), $"{gfx.Detail} → {Show(after.Where(p => p.Group == "Sprites"))}");
            Pump(w.UndoStep(true)); Settle();
            rm.SetSprites(empty, Array.Empty<RmSprite>());
        }
        rm.SetSprites(0x55, spritesWas.Append(new RmSprite(4, 8, 0x08)));   // (for What I changed)
        // the three windows as they look (a problem, a search, the changes)
        foreach (int k in new[] { 0, 1, 2 })
        {
            var tw = Run(w.TestToolWindow(k));
            if (k == 1) tw.TestSearch("octorok");
            Settle(30);
            Snap(tw, Path.Combine(folder, $"tools9_window{k}.png"));
            Check($"the {tw.Title} window: its rows", tw.Rows.Count > 0, $"{tw.Rows.Count} rows");
            tw.Close(); Settle();
        }
        Go(MapKind.Room, 0xc9);
        Check("a problem's map opened by a click", w.OpenNode is { Kind: MapKind.Room, Id: 0xc9 }, $"{w.OpenNode?.Kind} {w.OpenNode?.Id:X}");
        Snap(w, Path.Combine(folder, "tools9_check.png"));

        // ---------------------------------------------------------------- Find on the maps
        var found = w.Found("octorok");
        Check("find \"octorok\": the areas it lives in (each moment of the story)", found.Count(r => r.Group == "Sprites") >= 3, $"{found.Count}: {string.Join("; ", found.Take(6).Select(r => r.Title + " - " + r.Detail))}");
        found = w.Found("bow");
        Check("find \"bow\": the chests it is in", found.Any(r => r.Group == "Items" && r.Detail.Contains("chest")), string.Join("; ", found.Where(r => r.Group == "Items").Take(6).Select(r => r.Title + " - " + r.Detail)));
        int sign = Enumerable.Range(0, 0x40).Select(a => tables.Signs.Get("kOverworld_SignText", a)).First(m => w.TextsModel.Get(m).Length > 30);
        var words = w.TextsModel.Get(sign);
        string phrase = string.Join(" ", System.Text.RegularExpressions.Regex.Replace(words, @"\[[^\]]*\]", " ").Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(3));
        found = w.Found(phrase);
        Check($"find words of a sign (\"{phrase}\"): the areas whose signs say them", found.Any(r => r.Group == "Words" && r.Detail.Contains("its signs")), string.Join("; ", found.Where(r => r.Group == "Words").Take(6).Select(r => r.Detail)));
        var lw = w.Found("kakariko").FirstOrDefault(r => r.Group == "Maps");
        if (lw != null) { Pump(lw.Go()); Settle(); }
        Check("a map found by its name, opened by a click", lw != null && w.OpenNode?.Kind == MapKind.Area, lw?.Title ?? "none");

        // ---------------------------------------------------------------- What I changed
        var changes = Run(w.Changes());
        var room = changes.FirstOrDefault(r => r.Title == MapCatalog.Title(0xc9) && r.Detail.Contains("pieces"));
        Check("what I changed: the room's pieces, Hyrule Castle's sprites, the game's tables", room != null && changes.Any(r => r.Title == MapCatalog.Title(0x55) && r.Detail.Contains("sprites")) && changes.Any(r => r.Group == "Tables"),
            string.Join("; ", changes.Take(8).Select(r => r.Title + " - " + r.Detail)));
        if (room != null) { Pump(room.Act()); Settle(); }
        Check("put the game's back: the room as in the game", ro.Get(0xc9).SameAs(shapeWas), "");
        Pump(w.UndoStep(true)); Settle();
        Check("Ctrl+Z: the change back", ro.Get(0xc9).SameAs(shape), "");
        foreach (var r in Run(w.Changes()).Where(r => r.Act != null).ToList()) { Pump(r.Act()); Settle(2); }
        changes = Run(w.Changes());
        Check("every change put back: nothing left but what the original has not (made rooms, events)", !changes.Any(r => r.Act != null), string.Join("; ", changes.Take(6).Select(r => r.Title + " - " + r.Detail)));
        Check("the entrance and Hyrule Castle as in the game again", tables.Entrances.Get(EventTables.E + "rooms", 5) == entranceRoom && rm.Sprites(0x55).SequenceEqual(spritesWas), "");

        // ---------------------------------------------------------------- export, import
        Go(MapKind.Room, 0x12);
        var book = w.BookModel;
        int eventsBefore = book.Events.Count;
        var ev = new Triforge.Api.ScriptEvent { Id = book.NewEventId(), Name = "Shared one", Map = Triforge.Api.EventBook.MapKey(true, 0x12), X = 5, Y = 6 };
        book.Events.Add(ev);
        string file = Path.Combine(folder, "room12.tfmap");
        w.TestSharePath = file;
        Pump(w.TestExportMap()); Settle();
        Check("a room exported: its file", File.Exists(file) && File.ReadAllText(file).Contains("\"Pieces\"") && File.ReadAllText(file).Contains("Shared one"), File.Exists(file) ? new FileInfo(file).Length + " bytes" : "no file");
        book.Events.Remove(ev);
        Go(MapKind.Room, 0x13);
        var r13 = ro.Get(0x13);
        string said = Run(w.Import(System.Text.Json.JsonSerializer.Deserialize<MainWindow.SharedMap>(File.ReadAllText(file))));
        Settle();
        Check("imported onto another room: its pieces, sprites and event", ro.Get(0x13).SameAs(ro.Get(0x12)) && rm.Sprites(0x13).SequenceEqual(rm.Sprites(0x12)) && book.Events.Any(e => e.Name == "Shared one" && e.Map == Triforge.Api.EventBook.MapKey(true, 0x13)), said);
        Pump(w.UndoStep(true)); Settle();
        Check("Ctrl+Z: the room as it was, the event gone", ro.Get(0x13).SameAs(r13) && w.BookModel.Events.Count == eventsBefore, $"{w.BookModel.Events.Count} events");
        Go(MapKind.Area, 0x2c);
        string afile = Path.Combine(folder, "area2c.tfmap");
        w.TestSharePath = afile;
        Pump(w.TestExportMap()); Settle();
        int other = Enumerable.Range(0, 0x40).First(a => a != 0x2c && MapCatalog.IsLarge(a) == MapCatalog.IsLarge(0x2c) && w.Find(MapKind.Area, a) != null);
        Go(MapKind.Area, other);
        said = Run(w.Import(System.Text.Json.JsonSerializer.Deserialize<MainWindow.SharedMap>(File.ReadAllText(afile))));
        Settle();
        Check($"an area imported onto another of its size ({MapCatalog.AreaName(other)})", said.Contains("put on"), said);
        Pump(w.UndoStep(true)); Settle();
        var big = Enumerable.Range(0, 0x40).First(a => MapCatalog.IsLarge(a) != MapCatalog.IsLarge(0x2c) && w.Find(MapKind.Area, a) != null);
        Go(MapKind.Area, big);
        said = Run(w.Import(System.Text.Json.JsonSerializer.Deserialize<MainWindow.SharedMap>(File.ReadAllText(afile))));
        Check("an area of another size refused, said why", said.Contains("area: open one of that size"), said);

        // ---------------------------------------------------------------- the map as a picture
        string png = Path.Combine(folder, "map.png");
        w.TestSharePath = png;
        Pump(w.TestSavePicture()); Settle();
        Check("the map as a PNG", File.Exists(png) && new FileInfo(png).Length > 1000, File.Exists(png) ? new FileInfo(png).Length + " bytes" : "none");
        w.TestSharePath = null;

        // ---------------------------------------------------------------- the game data's languages
        var langs = GameEngine.Languages;
        if (langs.Count > 1)
        {
            var first = w.TextsModel;
            var second = Run(w.UseLanguage(langs[1]));
            Check($"another language read ({langs[1]})", second != first && second.Language == langs[1] && second.Count > 100 && second.Get(1) != "", $"{second.Count} messages, 1: {second.Short(1)}");
            string was = second.Get(1);
            second.Set(1, "Changed here.");
            string tmp = Path.Combine(folder, "lang", "zelda3_assets.dat");
            Directory.CreateDirectory(Path.GetDirectoryName(tmp));
            w.TestWriteInto(tmp);
            var before = GameDataFile.Unpack(new GameDataFile(w.DataPath).Get("kDialogue"));
            var written = GameDataFile.Unpack(new GameDataFile(tmp).Get("kDialogue"));
            int differ = Enumerable.Range(0, Math.Min(before.Count, written.Count)).Count(i => !before[i].AsSpan().SequenceEqual(written[i]));
            Check("its change written in its own dialogue only, the first language's unchanged", differ == 1 && first.Get(1) != "Changed here.", $"{differ} of {written.Count} dialogues differ");
            second.Set(1, was);
            Run(w.UseLanguage(langs[0]));
            Check("back to the game data's own language", w.TextsModel == first && GameEngine.Language == langs[0], GameEngine.Language);
        }
        else Check("one language in the game data: nothing to choose", langs.Count == 1, string.Join(",", langs));

        Log($"tools9: {ok} OK, {failed} FAILED of {n}");
    }

    private static T Run<T>(Task<T> t) { Pump(t); return t.Result; }

    // the game data given a second language (French from Canada: the first's letters), reading a copy of the first language's dialogue
    private const string Second = "fr-c";

    private static void TwoLanguages(string assets)
    {
        var f = new GameDataFile(assets);
        var dialogues = GameDataFile.Unpack(f.Get("kDialogue"));
        var map = GameDataFile.Unpack(f.Get("kDialogueMap"));
        var first = GameDataFile.Unpack(map[0]);
        dialogues.Add((byte[])dialogues[first[1][0]].Clone());
        map.Add(GameDataFile.Pack(new[] { System.Text.Encoding.UTF8.GetBytes(Second), new[] { (byte)(dialogues.Count - 1), first[1][1], first[1][2] } }));
        f.Set("kDialogue", GameDataFile.Pack(dialogues));
        f.Set("kDialogueMap", GameDataFile.Pack(map));
        f.Save(assets);
    }
}
