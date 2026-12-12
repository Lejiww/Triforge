using Avalonia;
using Avalonia.Input;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

/// <summary>
/// <c>--example8</c> (GD Editor 2, phase 8): the example project "The Lost Gem" made from the empty project with the
/// editor's own tools, as an author would - its name and simple title, a tileset of its own (a PNG drawn here: grass,
/// path, pond, hedge, tall grass, cave rock and floor), the first map grown to 40 x 30 and painted, a cave map, an elder
/// who asks for his gem (three pages: switches named), a sign, the ways between the maps, a chest with the gem (an own
/// item whose use calls a common event), the start - then saved. Its project files are copied into
/// <c>example_out</c> of the test's folder: the launcher's example (src/Triforge.Launcher/Example).
/// </summary>
internal static partial class SelfTest
{
    private static void Example8(MainWindow w, string folder, string assets, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"example8 {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle(int k = 12) { for (int i = 0; i < k; i++) Pump(Task.Delay(25)); }
        var g = w.MapGrid;
        Settle(40);

        // ---- the pictures: the tileset (8 tiles of 16 x 16 in a row) and the gem's icon
        string pics = Path.Combine(folder, "example_pics");
        Directory.CreateDirectory(pics);
        uint C(int r, int gg, int b) => (uint)(r | gg << 8 | b << 16 | 0xff << 24);
        uint Hash(int x, int y, int k) { unchecked { uint h = (uint)(x * 73856093 ^ y * 19349663 ^ k * 83492791); h ^= h >> 13; h *= 0x5bd1e995; return h ^ (h >> 15); } }
        var set = new uint[128 * 16];
        for (int tt = 0; tt < 8; tt++)
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    uint h = Hash(x, y, tt) % 100;
                    uint c = tt switch
                    {
                        // grass with flowers: the game's own grass colour, so its trees (on that grass) show no square around them
                        0 => (x == 4 && y == 4) || (x == 11 && y == 10) ? C(240, 220, 90) : (x == 4 && y is 3 or 5) || (x is 3 or 5 && y == 4) || (x == 11 && y is 9 or 11) || (x is 10 or 12 && y == 10) ? C(250, 250, 250) : h < 5 ? C(62, 138, 62) : C(74, 156, 74),
                        // stone path
                        1 => (x % 8 == 0 || (y % 8 == 0)) ? C(120, 108, 92) : h < 20 ? C(176, 164, 140) : C(196, 184, 160),
                        // pond (deep)
                        2 => (y + x / 4) % 6 == 0 && h < 60 ? C(120, 170, 240) : C(48, 96, 200),
                        // shallow water
                        3 => (y + x / 3) % 5 == 0 ? C(170, 210, 250) : C(96, 150, 230),
                        // hedge
                        4 => y >= 13 ? C(40, 70, 30) : h < 30 ? C(30, 100, 40) : (x + y) % 4 == 0 ? C(70, 150, 60) : C(44, 120, 48),
                        // tall grass
                        5 => (x % 3 == 0 && y > 2 + (int)(h % 4)) ? C(40, 120, 40) : C(96, 184, 80),
                        // cave rock
                        6 => (x % 8 == 0 && y % 4 == 0) || h < 15 ? C(70, 62, 60) : y % 8 == 7 ? C(80, 72, 70) : C(116, 104, 98),
                        // cave floor
                        _ => h < 10 ? C(120, 100, 78) : C(150, 128, 100),
                    };
                    set[y * 128 + tt * 16 + x] = c;
                }
        string setPng = Path.Combine(pics, "village_tiles.png"); Png.Write(setPng, set, 128, 16);
        var gem = new uint[256];
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                int dx = Math.Abs(x * 2 - 15), dy = y * 2 - 15;
                bool inside = y >= 2 && y <= 13 && dx + Math.Abs(dy) * 0.9 < 14;
                gem[y * 16 + x] = !inside ? 0 : (x + y < 12 ? C(200, 255, 250) : dx < 4 ? C(90, 220, 220) : C(40, 150, 170));
            }
        string gemPng = Path.Combine(pics, "gem.png"); Png.Write(gemPng, gem, 16, 16);

        // ---- the database: the name, the tileset and its types, the gem
        w.BookModel.Switches = new List<string> { "Gem found", "Gem given back" };
        int glows = w.BookModel.NewCommonId();
        w.BookModel.Common.Add(new CommonEvent
        {
            Id = glows, Name = "The gem glows", Trigger = EventTrigger.Call,
            Commands = { new() { Op = "sound", N = new[] { (int)SoundEffect.Secret } }, new() { Op = "flash" }, new() { Op = "text", T = "The gem glows softly in your hands.\nThe elder must miss it." } },
        });
        w.TestDatabaseWindow = win =>
        {
            win.Show(); Settle(30);
            win.ShowCategory("System"); Settle(10);
            win.TestProjectName("The Lost Gem"); Settle(5);
            win.ShowCategory("Tilesets"); Settle(10);
            Pump(win.TestImportTileset(setPng)); Settle(10);
            var ts = w.World.Tilesets[0];
            foreach (var (tile, type) in new[] { (2, 0x08), (3, 0x09), (4, 0x01), (5, 0x40), (6, 0x01) }) w.SetTilesetType(ts.Id, tile, type);
            w.RenameTileset(ts.Id, "Village");
            win.Checkpoint();
            win.ShowCategory("Items"); Settle(10);
            win.TestNewOwnItem("Lost Gem", "common", glows, gemPng); Settle(10);
            win.Accept();
            Settle();
        };
        Pump(w.EditDatabase()); Settle();
        w.TestDatabaseWindow = null;
        var tileset = w.World.Tilesets?.FirstOrDefault();
        Check("the name, the tileset with its types, the own item", w.World.Name == "The Lost Gem" && tileset?.Types.Length == 8 && tileset.Types[2] == 0x08 && tileset.Types[4] == 0x01, $"{w.World.Name} {tileset?.Types?.Length}");

        // ---- the maps: the green (40 x 30) and the cave (24 x 16), both with the tileset
        var green = w.World.Map(1);
        w.ChangeField(1, "Village Green", green.Folder, 40, 30, 0x2c, (int)MusicTrack.LightWorld, 0, tileset.Id); Settle(20);
        int cave = w.MakeField("Quiet Cave", green.Folder, 24, 16, 0x43, (int)MusicTrack.Cave, 0, tileset.Id); Settle(20);
        Check("two maps: the green and the cave", w.World.Maps.Count == 2 && w.World.Map(1).Width == 40 && w.World.Map(cave)?.Height == 16);

        void Rect(int tile, int x0, int y0, int x1, int y1)
        {
            w.ChooseTiles(0, new PixelRect(tile, 0, 1, 1));
            w.SetTool(PaintTool.Rectangle);
            var a = new PixelPoint(x0, y0); var b = new PixelPoint(x1, y1);
            g.TestMove(a); g.TestButton(MouseButton.Left, a);
            g.TestMove(new PixelPoint((x0 + x1) / 2, (y0 + y1) / 2)); Pump(Task.Delay(10));
            g.TestMove(b); g.TestUp(b); Settle(4);
        }
        // the green
        Pump(w.Open(FindNode(w, MapKind.Field, 1))); Settle(30);
        w.ShowTab(SideTab.Place); Settle(); w.ShowPalette(false); Settle();
        Rect(0, 0, 0, 39, 29);                     // grass and flowers
        Rect(4, 0, 0, 39, 0); Rect(4, 0, 29, 39, 29); Rect(4, 0, 0, 0, 29); Rect(4, 39, 0, 39, 29);   // the hedge around
        Rect(1, 19, 0, 20, 0);                     // its gap to the north: the way to the cave
        Rect(1, 19, 1, 20, 25);                    // the path from the village
        Rect(1, 12, 24, 27, 25);
        Rect(3, 4, 6, 13, 13); Rect(2, 5, 7, 12, 12);   // the pond
        Rect(5, 28, 16, 35, 22);                   // tall grass
        Rect(4, 25, 4, 33, 4); Rect(4, 25, 4, 25, 9);  // a hedge corner
        // a few of the area's own trees, as an author takes them from the palette
        Check("the palette's objects: trees", w.ObjectCount > 1, $"{w.ObjectCount}");
        foreach (var (x, y) in new[] { (2, 16), (7, 21), (28, 6), (34, 12), (13, 2), (31, 24), (2, 2) })
        {
            w.ChooseObject(1);
            var c = new PixelPoint(x, y);
            g.TestMove(c); g.TestButton(MouseButton.Left, c); g.TestUp(c); Settle(4);
        }
        int[,] t = w.OpenTiles;
        Check("the green painted: hedge, path, pond, tall grass", t[0, 0] == BookMap.OwnBase + 4 && t[10, 19] == BookMap.OwnBase + 1 && t[9, 8] == BookMap.OwnBase + 2 && t[18, 30] == BookMap.OwnBase + 5 && t[15, 15] == BookMap.OwnBase + 0,
            $"{t[0, 0]:X} {t[10, 19]:X} {t[9, 8]:X} {t[18, 30]:X} {t[15, 15]:X}");
        w.TestSetStart(new PixelPoint(20, 26)); Settle(5);
        Snap(w, Path.Combine(folder, "example_green.png"));
        // the cave
        Pump(w.Open(FindNode(w, MapKind.Field, cave))); Settle(30);
        w.ShowTab(SideTab.Place); Settle(); w.ShowPalette(false); Settle();
        Rect(6, 0, 0, 23, 15);
        Rect(7, 2, 2, 21, 13);
        Rect(7, 11, 14, 12, 15);                   // the way out, south
        Rect(6, 6, 6, 8, 9); Rect(6, 16, 4, 17, 8); // rocks
        t = w.OpenTiles;
        Check("the cave painted: rock around, its floor, the way out", t[0, 0] == BookMap.OwnBase + 6 && t[5, 5] == BookMap.OwnBase + 7 && t[15, 11] == BookMap.OwnBase + 7, $"{t[0, 0]:X} {t[5, 5]:X} {t[15, 11]:X}");
        Snap(w, Path.Combine(folder, "example_cave.png"));

        // ---- the events
        var book = w.BookModel;
        EventCommand Cmd(string op, string text = "", params int[] nums) => new() { Op = op, N = nums, T = text ?? "" };
        string greenKey = EventBook.FieldKey(1), caveKey = EventBook.FieldKey(cave);
        book.Events.Add(new ScriptEvent
        {
            Id = book.NewEventId(), Name = "Elder", Map = greenKey, X = 23, Y = 22,
            Pages =
            {
                new EventPage { Sprite = (int)SpriteId.Elder, Move = EventMove.Fixed, Trigger = EventTrigger.Action, Commands =
                {
                    Cmd("balloon", "", -1, 0, 1),
                    Cmd("text", "Ah, a traveller! I dropped my gem\nin the Quiet Cave, north of here.\nWould you bring it back to me?"),
                } },
                new EventPage { Switch1 = 1, Sprite = (int)SpriteId.Elder, Trigger = EventTrigger.Action, Commands =
                {
                    Cmd("text", "My gem! You found it!\nThank you, thank you.\nPlease, take these rupees."),
                    Cmd("ownitem", "", 1, 0),
                    Cmd("rupees", "", 50),
                    Cmd("sound", "", (int)SoundEffect.ItemGet),
                    Cmd("switch", "", 2, 2, 1),
                } },
                new EventPage { Switch1 = 2, Sprite = (int)SpriteId.Elder, Trigger = EventTrigger.Action, Commands = { Cmd("text", "Thank you again, young hero.\nThe village is peaceful today.") } },
            },
        });
        book.Events.Add(new ScriptEvent { Id = book.NewEventId(), Name = "Sign", Map = greenKey, X = 17, Y = 24, Pages = { new EventPage { Trigger = EventTrigger.Action, Commands = { Cmd("text", "North: the Quiet Cave.\nSouth: the village.") } } } });
        foreach (int x in new[] { 19, 20 })
            book.Events.Add(new ScriptEvent { Id = book.NewEventId(), Name = "To the cave", Map = greenKey, X = x, Y = 1, Pages = { new EventPage { Trigger = EventTrigger.Touch, Commands = { Cmd("transfer", "", 3, cave, x - 8, 12, 1, 1) } } } });
        book.Events.Add(new ScriptEvent
        {
            Id = book.NewEventId(), Name = "Gem chest", Map = caveKey, X = 12, Y = 3,
            Pages =
            {
                new EventPage { Sprite = (int)SpriteId.PurpleChest, Stepping = false, Trigger = EventTrigger.Action, Commands =
                {
                    Cmd("sound", "", (int)SoundEffect.ChestOpen),
                    Cmd("text", "You found the Lost Gem!\nPress Y to look at it."),
                    Cmd("ownitem", "", 1, 1),
                    Cmd("switch", "", 1, 1, 1),
                    Cmd("selfswitch", "", 0, 1),
                } },
                new EventPage { SelfSwitch = "A", Sprite = (int)SpriteId.PurpleChest, Stepping = false, Trigger = EventTrigger.Action, Commands = { Cmd("text", "It is empty.") } },
            },
        });
        foreach (int x in new[] { 11, 12 })
            book.Events.Add(new ScriptEvent { Id = book.NewEventId(), Name = "Out", Map = caveKey, X = x, Y = 14, Pages = { new EventPage { Trigger = EventTrigger.Touch, Commands = { Cmd("transfer", "", 3, 1, x + 8, 3, 2, 1) } } } });
        Check("the events: the elder (3 pages), the sign, the ways, the chest", book.Events.Count(e => e.Map == greenKey) == 4 && book.Events.Count(e => e.Map == caveKey) == 3 && book.Common.Count == 1);
        Pump(w.Open(FindNode(w, MapKind.Field, 1))); Settle(30);
        Snap(w, Path.Combine(folder, "example_events.png"));

        // ---- saved, the project's files copied out
        Check("saved", w.Save());
        string dir = Path.GetDirectoryName(assets), outDir = Path.Combine(folder, "example_out");
        if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
        Directory.CreateDirectory(outDir);
        foreach (var f in new[] { WorldBook.FileName, EventBook.FileName, GameDatabase.FileName })
            if (File.Exists(Path.Combine(dir, f))) File.Copy(Path.Combine(dir, f), Path.Combine(outDir, f));
        foreach (var d in new[] { GameDatabase.PicturesFolder, BookTileset.Folder })
            if (Directory.Exists(Path.Combine(dir, d)))
                foreach (var f in Directory.EnumerateFiles(Path.Combine(dir, d), "*", SearchOption.AllDirectories))
                {
                    string to = Path.Combine(outDir, Path.GetRelativePath(dir, f));
                    Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                    File.Copy(f, to);
                }
        var files = Directory.EnumerateFiles(outDir, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(outDir, f).Replace('\\', '/')).OrderBy(f => f).ToList();
        Check("the example's files", files.Contains("zelda3_world.json") && files.Contains("zelda3_events.json") && files.Contains("zelda3_database.json") && files.Contains("zelda3_tilesets/1.png") && files.Contains("zelda3_database/items/own_1.png"), string.Join(", ", files));
        Log($"example8: {ok} OK, {failed} FAILED of {ok + failed}");
    }
}
