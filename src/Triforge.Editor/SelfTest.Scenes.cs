using Avalonia;
using Avalonia.Controls;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor;

/// <summary>
/// <c>--scenes</c> (GD Editor 2, phase 4): a copy of the game data made "The real game" as the launcher makes it, opened:
/// its 24 story scenes made events (on their characters' maps and tiles, or common events), written beside it at once,
/// not made twice; a scene event shown on its map, its page (the trigger, the scene, Back to the game's); then played by
/// the game's engine, scene by scene: what the C writes (its own expression, kept here as written in the C) against
/// what the scene's event writes, both from the same game file, byte for byte; a scene's event changed writes the
/// change, and the game no longer writes it.
/// </summary>
internal static partial class SelfTest
{
    private static void Scenes(MainWindow main, string folder, string assets, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"scenes {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        string real = Path.Combine(folder, "roms", "REAL");
        Directory.CreateDirectory(real);
        File.Copy(assets, Path.Combine(real, "zelda3_assets.dat"), true);
        File.WriteAllText(Path.Combine(real, "rom.json"), "{ \"sha1\": \"REAL\", \"name\": \"Real\", \"label\": \"USA\", \"language\": \"us\", \"builder\": 20 }");
        File.WriteAllText(Path.Combine(real, WorldBook.FileName), "{ \"Version\": 1, \"Kind\": \"Game\", \"Name\": \"My Hyrule\", \"NextMapId\": 1, \"NextFolderId\": 1 }");
        var w = new MainWindow(new GameDataChoice("A Link to the Past", "", Path.Combine(real, "zelda3_assets.dat"))) { Width = 1400, Height = 860 };
        w.Show();
        Pump(w.Ready);
        void Settle() { for (int i = 0; i < 800 && (i < 6 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        Settle();

        var book = EventBook.Beside(w.DataPath);
        var world = WorldBook.Beside(w.DataPath);
        int onMaps = book.Events.Count(e => e.Pages.Any(p => p.Trigger == EventTrigger.Scene)), common = book.Common.Count(c => c.Trigger == EventTrigger.Scene);
        Check("the 24 scenes made events at the first opening, written beside the game data", onMaps + common == GameScenes.All.Length && world.Scenes && w.TestScenesMade == 24, $"{onMaps} on maps, {common} common");
        foreach (var (name, map) in new[] { ("UncleGaveSword", "room:055"), ("UncleLeftHouse", "room:104"), ("ZeldaFreed", "room:080"), ("PriestDying", "room:012"), ("AgahnimBeaten", "room:020"), ("SahasrahlaSpoke", ""), ("HoboGaveBottle", "") })
        {
            var ev = book.Events.FirstOrDefault(e => e.Pages[0].Scene == name);
            Check($"{name}: on its character's map{(map.Length > 0 ? " " + map : "")}", ev != null && (map.Length == 0 || ev.Map == map), ev == null ? "none" : $"{ev.Name} on {ev.Map} at {ev.X},{ev.Y}");
        }
        Check("the pendants, the crystals, the maidens: common events", new[] { "PendantGot", "CrystalGot", "MaidenSpoke" }.All(s => book.Common.Any(c => c.Scene == s)));
        var uncle = book.Events.First(e => e.Pages[0].Scene == "UncleGaveSword");
        Check("the uncle's commands: starting point 3, the uncle's sword switch, chapter 1", string.Join("; ", uncle.Pages[0].Commands.Select(c => EventCommands.Describe(c, book))) is var said
            && said.Contains("9006: Starting point") && said.Contains("9002: Uncle gave the sword") && said.Contains("9001: Chapter"), said);
        Check("the uncle's words and gift: the game's message 0x0E, the sword and shield (0x73 gives item 0)", uncle.Pages[0].Commands.Any(c => c.Op == "gamewords" && c.Arg(0) == 0x0e)
            && uncle.Pages[0].Commands.Any(c => c.Op == "gamegift" && c.Arg(0) == 0x73 && c.Arg(1) == 0), said);
        Check("Insert offers no scene line (the game's words, the game's gift)", !EventCommands.All.Where(k => !k.SceneOnly).Any(k => k.Op is "gamewords" or "gamegift"));
        w.Close();

        // a project converted before the words and gifts (lot 1): they are put in at its opening
        var lot1 = EventBook.FromJson(book.ToJson());
        foreach (var p in lot1.Events.SelectMany(e => e.Pages)) p.Commands.RemoveAll(c => c.Op is "gamewords" or "gamegift");
        foreach (var c in lot1.Common) c.Commands.RemoveAll(x => x.Op is "gamewords" or "gamegift");
        lot1.WriteBeside(w.DataPath);
        world.ScenesLot = 1; world.WriteBeside(w.DataPath);
        var wu = new MainWindow(new GameDataChoice("A Link to the Past", "", Path.Combine(real, "zelda3_assets.dat"))) { Width = 1400, Height = 860 };
        wu.Show();
        Pump(wu.Ready);
        for (int i = 0; i < 100; i++) Pump(Task.Delay(10));
        wu.Close();
        Check("a project of lot 1 opened: its scenes' words and gifts put back, the same as made now", EventBook.Beside(w.DataPath).ToJson() == book.ToJson() && WorldBook.Beside(w.DataPath).ScenesLot == 2);

        // opened again: not made twice
        var w2 = new MainWindow(new GameDataChoice("A Link to the Past", "", Path.Combine(real, "zelda3_assets.dat"))) { Width = 1400, Height = 860 };
        w2.Show();
        Pump(w2.Ready);
        for (int i = 0; i < 100; i++) Pump(Task.Delay(10));
        Check("opened again: the scenes not made twice", EventBook.Beside(w2.DataPath).ToJson() == book.ToJson() && w2.TestScenesMade == 24);
        // the uncle's scene on its map, its page in the event window
        Pump(w2.Open(Find(w2.Maps, MapKind.Room, 0x55))); w2.SetEventMode(true);
        for (int i = 0; i < 200 && !w2.OpenEvents.Any(e => e.Source is ScriptRef); i++) Pump(Task.Delay(10));
        var mark = w2.OpenEvents.FirstOrDefault(e => e.Source is ScriptRef r && r.Id == uncle.Id);
        Check("in the secret passage: the scene's event on the map", mark != null, string.Join(", ", w2.OpenEvents.Select(e => e.Title)));
        string shot = Path.Combine(folder, "scenes_window.png");
        w2.TestEventWindow = win => { win.Show(); for (int i = 0; i < 30; i++) Pump(Task.Delay(10)); Snap(win, shot); win.Close(); };
        if (mark != null) { w2.TestChooseEvent(mark.Source); Pump(w2.EditEvent(mark)); }
        w2.TestEventWindow = null;
        Check("its page in the event window (pictured)", File.Exists(shot));
        // a gift's line: the database at its person's words and gifts
        string page = "";
        w2.TestDatabaseWindow = win => { win.Show(); for (int i = 0; i < 60; i++) Pump(Task.Delay(10)); page = win.TestPage; Snap(win, Path.Combine(folder, "scenes_person.png")); win.Close(); };
        Pump(w2.EditDatabase("Person", 0x73));
        string texts = "";
        w2.TestDatabaseWindow = win => { win.Show(); for (int i = 0; i < 30; i++) Pump(Task.Delay(10)); texts = win.TestPage; win.Close(); };
        Pump(w2.EditDatabase("Texts", 0x0e));
        w2.TestDatabaseWindow = null;
        Check("the gift's line: the database at the uncle's words and gifts; the words' line: the texts", page == "Sprites/115/Says" && texts.StartsWith("Texts"), page + " | " + texts);
        w2.Close();

        // played by the game's engine: the C's writes against the events', scene by scene
        var run = GameEngine.Run(() => PlayScenes(book));
        Pump(run);
        foreach (var (what, good, detail) in run.Result) Check(what, good, detail);
        Check("the game data alone (no project) not converted: no scene event", main.TestScenesMade == 0 && !File.Exists(WorldBook.PathBeside(main.DataPath)), main.TestScenesMade.ToString());
        Log($"scenes: {ok} OK, {failed} FAILED");
    }

    // the story's bytes compared
    private static byte[] StoryBytes() => new[] { 0xF3C5, 0xF3C6, 0xF3C7, 0xF3C8, 0xF3C9, 0xF3CA, 0xF374, 0xF37A, 0xF282, 0xF29B }.Select(a => g_ram[a]).ToArray();

    private static List<(string, bool, string)> PlayScenes(EventBook book)
    {
        var res = new List<(string, bool, string)>();
        var r = MapEventRunner.Instance;
        // what the C writes at each scene (the port's code at GameHost.Story.GameWritesEvent, as it is)
        var c = new Dictionary<StoryEvent, Action>
        {
            [StoryEvent.UncleLeftHouse] = () => sram_progress_flags |= 0x10,
            [StoryEvent.UncleGaveSword] = () => { which_starting_point = 3; sram_progress_flags |= 1; sram_progress_indicator = 1; },
            [StoryEvent.ZeldaFreed] = () => which_starting_point = 2,
            [StoryEvent.ZeldaAtSanctuary] = () => { which_starting_point = 1; sram_progress_indicator = 2; },
            [StoryEvent.PriestSentLink] = () => savegame_map_icons_indicator = 1,
            [StoryEvent.PriestDying] = () => sram_progress_flags |= 0x2,
            [StoryEvent.MantlePushed] = () => which_starting_point = 4,
            [StoryEvent.OldManFollows] = () => which_starting_point = 5,
            [StoryEvent.OldManHome] = () => which_starting_point = 1,
            [StoryEvent.AgahnimBeaten] = () => { sram_progress_indicator = 3; g_ram[save_ow_event_info_offset + 2] |= 0x20; },
            [StoryEvent.MasterSwordDrawn] = () => savegame_map_icons_indicator = 5,
            [StoryEvent.PyramidOpened] = () => g_ram[save_ow_event_info_offset + 0x1b] |= 32,
            [StoryEvent.PendantGot] = () => { if ((link_which_pendants & 7) == 7) savegame_map_icons_indicator = 4; },
            [StoryEvent.CrystalGot] = () => { if (!DungeonStore.IsMod(cur_palace_index_x2)) link_has_crystals |= (byte)Triforge.ZeldaGame.Dungeon.PrizeBit(); },
            [StoryEvent.MaidenSpoke] = () =>
            {
                int j = (byte)cur_palace_index_x2 - 10;
                if (j == 2 && savegame_map_icons_indicator < 7) savegame_map_icons_indicator = 7;
                if ((link_has_crystals & 0x7f) == 0x7f) savegame_map_icons_indicator = 8;
            },
            [StoryEvent.TroughBoySpoke] = () => savegame_map_icons_indicator = 2,
            [StoryEvent.SahasrahlaSpoke] = () => savegame_map_icons_indicator = 3,
            [StoryEvent.HoboGaveBottle] = () => sram_progress_indicator_3 |= 1,
            [StoryEvent.BottleVendorSold] = () => sram_progress_indicator_3 |= 2,
            [StoryEvent.FluteKidDone] = () => sram_progress_indicator_3 |= 8,
            [StoryEvent.LocksmithRewarded] = () => sram_progress_indicator_3 |= 0x10,
            [StoryEvent.SmithyPartnerHome] = () => sram_progress_indicator_3 |= 32,
            [StoryEvent.SmithyTookSword] = () => sram_progress_indicator_3 |= 128,
            [StoryEvent.SmithyGaveSword] = () => sram_progress_indicator_3 &= unchecked((byte)~0x80),
        };
        // game files to try each scene from: a new one, one far in the story, and others where the conditions fall either way
        var starts = new List<Action>
        {
            () => { },
            () => { sram_progress_indicator = 2; sram_progress_flags = 0x15; savegame_map_icons_indicator = 3; link_which_pendants = 7; cur_palace_index_x2 = 12; link_has_crystals = 0x02; },
            () => { sram_progress_indicator = 3; savegame_map_icons_indicator = 6; link_which_pendants = 3; cur_palace_index_x2 = 0x14; link_has_crystals = 0x7f; sram_progress_indicator_3 = 0xa0; },
            () => { savegame_map_icons_indicator = 8; cur_palace_index_x2 = 12; link_has_crystals = 0x7e; },
        };
        var game = new GameDataRam();
        r.Use(book);
        foreach (var scene in GameScenes.All)
        {
            int same = 0; string first = "";
            for (int s = 0; s < starts.Count; s++)
            {
                game.Clear(); starts[s]();
                var keep = g_ram.ToArray();
                c[scene.Event]();
                var byC = StoryBytes();
                Array.Copy(keep, g_ram, g_ram.Length);
                bool gameWrites = GameStory.Instance.OnEventForTest((int)scene.Event);
                var byEvent = StoryBytes();
                if (!gameWrites && byC.SequenceEqual(byEvent)) same++;
                else if (first.Length == 0) first = $"file {s}: C {Convert.ToHexString(byC)} event {Convert.ToHexString(byEvent)}{(gameWrites ? " (the game still writes)" : "")}";
                Array.Copy(keep, g_ram, g_ram.Length);
            }
            res.Add(($"{scene.Event}: the event writes what the C writes, from {starts.Count} game files", same == starts.Count, first));
        }
        // the people's words: said while the scene's event has them, skipped once taken away
        res.Add(("the uncle's words kept: the game shows them", !r.SkipsWords(0x0e) && TextRegistry.Instance.Opening(0x0e) == -1, ""));
        var up = book.Events.First(e => e.Pages[0].Scene == "UncleGaveSword").Pages[0];
        var keptWords = up.Commands.ToList();
        up.Commands.RemoveAll(c => c.Op == "gamewords");
        res.Add(("the uncle's words taken away from his event: skipped (as if read at once)", r.SkipsWords(0x0e) && TextRegistry.Instance.Opening(0x0e) == 0, ""));
        res.Add(("another scene's words, a message of no scene: shown", !r.SkipsWords(0x1d) && !r.SkipsWords(0x2b), ""));
        up.Commands = keptWords;

        // a scene's event changed: the change written, the game's write gone
        var uncle = book.Events.First(e => e.Pages[0].Scene == "UncleGaveSword");
        var kept = uncle.Pages[0].Commands.ToList();
        uncle.Pages[0].Commands = new List<EventCommand> { new() { Op = "variable", N = new[] { 9001, 9001, 0, 0, 2, 0 } }, new() { Op = "rupees", N = new[] { 50 } } };
        game.Clear();
        int rupees = link_rupees_goal;
        bool writes = GameStory.Instance.OnEventForTest((int)StoryEvent.UncleGaveSword);
        res.Add(("the uncle's event changed (chapter 2, 50 rupees): written so, the game's own write (the sword's mark, the starting point) gone",
            !writes && sram_progress_indicator == 2 && (sram_progress_flags & 1) == 0 && which_starting_point == 0 && link_rupees_goal == rupees + 50, $"step {sram_progress_indicator} flags {sram_progress_flags:X2} start {which_starting_point} rupees {rupees} -> {link_rupees_goal}"));
        uncle.Pages[0].Commands = kept;
        // a scene with no event: the game's again
        var less = EventBook.FromJson(book.ToJson());
        less.Events.RemoveAll(e => e.Pages[0].Scene == "HoboGaveBottle");
        r.Use(less);
        game.Clear();
        res.Add(("a scene's event deleted: the game writes that scene again", GameStory.Instance.OnEventForTest((int)StoryEvent.HoboGaveBottle), ""));
        r.Use(new EventBook());
        res.Add(("no scene events at all: the game writes every scene", GameStory.Instance.SceneHandler == null && GameStory.Instance.OnEventForTest((int)StoryEvent.UncleGaveSword), ""));
        r.Reset();
        game.Clear();
        return res;
    }

    // a clean game file's story bytes
    private sealed class GameDataRam
    {
        private readonly byte[] _start = g_ram.ToArray();
        public void Clear()
        {
            Array.Copy(_start, g_ram, g_ram.Length);
            foreach (int a in new[] { 0xF3C5, 0xF3C6, 0xF3C7, 0xF3C8, 0xF3C9, 0xF3CA, 0xF374, 0xF37A, 0xF282, 0xF29B }) g_ram[a] = 0;
            cur_palace_index_x2 = 0xff;
        }
    }
}
