using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor;

/// <summary>
/// <c>--commands5</c> (GD Editor 2, phase 5): the commands RPG Maker 2003 has that the editor lacked - a shop, an inn,
/// an item's level, the follower, the camera, a place memorized and gone back to, the save menu, game over, the title,
/// the end of the game. In the editor: each offered by Insert in its group, its window, its line; then each played by
/// the game's engine from an event (Link coming into Link's House's area), what it did read from the game.
/// </summary>
internal static partial class SelfTest
{
    private static void Commands5(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"commands5 {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle() { for (int i = 0; i < 800 && (i < 6 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        Settle();
        var book = w.BookModel;

        // ---------------------------------------------------------------- the editor: Insert offers them, their windows, their lines
        string[] ops = { "shop", "inn", "itemlevel", "equip", "follower", "camera", "memorize", "recall", "savemenu", "gameover", "title", "endgame" };
        Check("every new command in the table, in a group Insert shows", ops.All(o => EventCommands.Kind(o) is { SceneOnly: false } k && EventCommands.Groups.Contains(k.Group)));
        var queue = new Queue<string>(new[] { "shop", "follower", "camera", "itemlevel" });
        w.TestPickCommand = () => queue.Peek();
        w.TestCommandWindow = cw =>
        {
            cw.Show(); Dispatcher.UIThread.RunJobs();
            var op = queue.Dequeue();
            if (op == "shop") cw.GetVisualDescendants().OfType<TextBox>().Last(t => t.Name != "CommandSearch").Text = "Bombs, anyone?";
            Dispatcher.UIThread.RunJobs();
            Snap(cw, Path.Combine(folder, $"commands5_{op}.png"));
            cw.TestOk();
        };
        w.TestEventWindow = win =>
        {
            win.Show();
            win.ShowTab(1); Dispatcher.UIThread.RunJobs();
            for (int i = 0; i < 4; i++)
            {
                win.UpdateLayout();
                var list = win.GetVisualDescendants().OfType<ListBox>().First();
                list.SelectedIndex = i;
                Press(win, "Insert...");
                for (int k = 0; k < 10; k++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(10)); }
            }
            Snap(win, Path.Combine(folder, "commands5_page.png"));
            win.TestOk();
        };
        Pump(w.TestNewEvent(() => w.TestNewScript(12, 20)));
        Settle();
        w.TestEventWindow = null; w.TestPickCommand = null; w.TestCommandWindow = null;
        var made = book.Events.Last().Pages[0].Commands;
        string lines = string.Join(" | ", made.Select(c => EventCommands.Describe(c, book)));
        Check("four inserted from the editor's windows: the shop (its question), the follower, the camera, an item's level", made.Count == 4 && made[0].Op == "shop" && made[0].T == "Bombs, anyone?"
            && made.Select(c => c.Op).SequenceEqual(new[] { "shop", "follower", "camera", "itemlevel" }), lines);
        Check("their lines in words", lines.Contains("Shop: ") && lines.Contains("Follower: Nobody") == false && lines.Contains("Follower: None") && lines.Contains("Camera: to (8, 7)"), lines);
        book.Events.RemoveAt(book.Events.Count - 1);

        // ---------------------------------------------------------------- played by the game's engine
        var run = GameEngine.Run(() => PlayCommands5());
        Pump(run);
        foreach (var (what, good, detail) in run.Result) Check(what, good, detail);
        Log($"commands5: {ok} OK, {failed} FAILED");
    }

    private static List<(string, bool, string)> PlayCommands5()
    {
        var res = new List<(string, bool, string)>();
        var r = MapEventRunner.Instance;
        var link = PlayerCharacter.Instance;
        Buttons prev = Buttons.None;
        int seenModule = -1;
        void Frame(Buttons held)
        {
            var b = r.Filter(held, prev);
            prev = held;
            ZeldaRtl.RunFrame((int)b);
            r.AfterFrame();
            TextRegistry.Instance.AfterFrame();
            if (main_module_index is 0x12 or 0x17 or 0x19 or 0x1a) seenModule = main_module_index;
        }
        void Arrive(int area, int tx, int ty)
        {
            Game.World.ModWorlds.Warp(null, area, tx, ty);
            for (int f = 0; f < 400 && !(main_module_index == 9 && submodule_index == 0 && f > 30); f++) Frame(Buttons.None);
            link_player_handler_state = 0;   // (the editor's engine: a new game, Link asleep in his bed)
        }
        // a book with one event: coming into area 2C runs its commands; A pressed now and then (texts, the first answers)
        int Play(List<EventCommand> cmds, int frames = 1500, Func<int, Buttons> press = null)
        {
            var book = new EventBook { Events = { new ScriptEvent { Id = 1, Name = "Test", Map = "area:2C", X = 0, Y = 0, Pages = { new EventPage { Trigger = EventTrigger.Enter, Commands = cmds } } } } };
            seenModule = -1;
            r.Use(book);
            Game.World.ModWorlds.Warp(null, 0x2c, 10, 12);
            int f = 0;
            for (; f < 60; f++) Frame(Buttons.None);
            for (; f < frames && (r.Busy || f < 90); f++) Frame(press?.Invoke(f) ?? (f % 16 < 2 ? Buttons.A : Buttons.None));
            return f;
        }
        Arrive(0x2c, 10, 12);
        link.MaxHealth = 24; link.Health = 24;
        for (int f = 0; f < 30; f++) Frame(Buttons.None);
        var start = ZeldaRtl.CaptureState();

        // an item's level, the follower
        Play(new() { new() { Op = "equip", N = new[] { (int)Equipment.Sword, 2 } }, new() { Op = "itemlevel", N = new[] { (int)ItemId.Hookshot, 1 } }, new() { Op = "follower", N = new[] { (int)Follower.Zelda } } });
        res.Add(("equipment: the Master Sword (sword 2); an item's level: the hookshot given", link_sword_type == 2 && ItemRegistry.Instance[ItemId.Hookshot].Has, $"sword {link_sword_type}"));
        res.Add(("the follower: Zelda", link.Follower == Follower.Zelda, link.Follower.ToString()));
        Play(new() { new() { Op = "itemlevel", N = new[] { (int)ItemId.Hookshot, 0 } }, new() { Op = "follower", N = new[] { 0 } } });
        res.Add(("level 0: the hookshot taken away; the follower: nobody", !ItemRegistry.Instance[ItemId.Hookshot].Has && link.Follower == Follower.None, ""));

        // the item command alone (ten bombs): to tell the shop's part from the item's
        int stateThen = link_player_handler_state;
        ZeldaRtl.RestoreState(start);
        Arrive(0x2c, 10, 12);
        int b0 = link.Bombs;
        Play(new() { new() { Op = "item", N = new[] { (int)ReceiptId.TenBombs } } });
        for (int f = 0; f < 200; f++) Frame(Buttons.None);
        res.Add(("(the item command alone: ten bombs)", link.Bombs > b0, $"bombs {b0} -> {link.Bombs}, state before {stateThen}, now {link_player_handler_state}, playing {WorldRegistry.Instance.IsPlaying}, module {main_module_index:X2}/{submodule_index:X2}, rupees {link.Rupees}"));

        // a shop: bought (paid, held up), then too few rupees
        link.Rupees = 120;
        for (int f = 0; f < 200; f++) Frame(Buttons.None);   // (the counter counts up)
        int bombs = link.Bombs, rupees = link.Rupees;
        int took = Play(new() { new() { Op = "shop", N = new[] { (int)ReceiptId.TenBombs, 50, (int)ReceiptId.Bottle, 80 } } });
        for (int f = 0; f < 200; f++) Frame(Buttons.None);
        res.Add(("a shop: ten bombs bought (the first answer), 50 rupees paid", link.Bombs == Math.Min(bombs + 10, 10 + link.BombUpgrades) && link.Rupees == rupees - 50, $"bombs {bombs} -> {link.Bombs} (filler {g_ram[0xF375]}, bombs item {g_ram[0xF343]}, upgrades {link.BombUpgrades}), rupees {rupees} -> {link.Rupees}, {took} frames, {r.Where()}"));
        link.Rupees = 5;
        for (int f = 0; f < 300; f++) Frame(Buttons.None);
        bombs = link.Bombs;
        int texts = 0;
        Play(new() { new() { Op = "shop", N = new[] { (int)ReceiptId.TenBombs, 50, 0, -1 } } }, press: f => { if (main_module_index == 0x0e) texts++; return f % 16 < 2 ? Buttons.A : Buttons.None; });
        res.Add(("too few rupees: nothing given, nothing paid, the shopkeeper says so", link.Bombs == bombs && link.Rupees == 5 && texts > 0, $"rupees {link.Rupees}"));

        // an inn
        link.Rupees = 60;
        for (int f = 0; f < 200; f++) Frame(Buttons.None);
        link.Health = 8; link.Magic = 0;
        Play(new() { new() { Op = "inn", N = new[] { 20 } } });
        for (int f = 0; f < 200; f++) Frame(Buttons.None);
        res.Add(("an inn: hearts and magic full, 20 rupees paid, the screen back", link.Health == link.MaxHealth && link.Magic == 128 && link.Rupees == 40 && Game.Graphics.Grade.Fade >= 0.99f, $"health {link.Health}/{link.MaxHealth} magic {link.Magic} rupees {link.Rupees} fade {Game.Graphics.Grade.Fade}"));

        // the camera to a tile, then back to Link
        int camX = Game.Camera.X, camY = Game.Camera.Y;
        Play(new() { new() { Op = "camera", N = new[] { 0, 2, 2, 4 } } });
        int awayX = Game.Camera.X, awayY = Game.Camera.Y;
        res.Add(("the camera to tile (2, 2): the view moved, the commands waited for it", (awayX, awayY) != (camX, camY) && Game.Camera.IsLed, $"({camX},{camY}) -> ({awayX},{awayY})"));
        Play(new() { new() { Op = "camera", N = new[] { 1, 0, 0, 4 } } });
        for (int f = 0; f < 120; f++) Frame(Buttons.None);
        res.Add(("back to Link: the camera follows him again", !Game.Camera.IsLed, $"({Game.Camera.X},{Game.Camera.Y})"));

        // a place memorized, Link taken away, then back there
        Play(new() { new() { Op = "memorize", N = new[] { 1, 2, 3 } } });
        var cell = MapEventRunner.LinkCell("area:2C");
        res.Add(("memorized: area 2C and Link's tile in variables 1-3", r.Variable(1) == 0x2c && (r.Variable(2), r.Variable(3)) == cell, $"{r.Variable(1):X} {r.Variable(2)},{r.Variable(3)} Link {cell}"));
        var keep = new[] { r.Variable(1), r.Variable(2), r.Variable(3) };
        var back = new EventBook { Events = { new ScriptEvent { Id = 2, Name = "Back", Map = "area:18", X = 0, Y = 0, Pages = { new EventPage { Trigger = EventTrigger.Enter, Commands = { new() { Op = "recall", N = new[] { 1, 2, 3 } } } } } } } };
        r.Use(back);
        for (int i = 0; i < 3; i++) r.SetVariable(i + 1, keep[i]);
        Game.World.ModWorlds.Warp(null, 0x18, 16, 16);
        for (int f = 0; f < 900 && !(f > 120 && !r.Busy && MapEventRunner.MapNow() == "area:2C"); f++) Frame(Buttons.None);
        for (int f = 0; f < 60; f++) Frame(Buttons.None);
        var at = MapEventRunner.LinkCell("area:2C");
        res.Add(("gone back to the place memorized (from area 18): area 2C, the same tile", MapEventRunner.MapNow() == "area:2C" && at == cell, $"{MapEventRunner.MapNow()} {at}"));

        // the save menu: opened, Continue (the first answer) closes it
        bool menu = false;
        Play(new() { new() { Op = "savemenu" } }, press: f => { if (main_module_index == 0x0e && submodule_index == 11) menu = true; return menu && f % 20 < 2 ? Buttons.A : Buttons.None; });
        res.Add(("the save menu: the game's own (Continue / Save and quit), Continue goes on", menu && main_module_index == 9 && !r.Busy, $"module {main_module_index:X2}"));

        // the title (save and quit), the end of the game, then game over: each from the same place
        ZeldaRtl.RestoreState(start);
        Arrive(0x2c, 10, 12);
        Play(new() { new() { Op = "title" } }, 300, _ => Buttons.None);
        res.Add(("save and go back to the title: the game's Save and quit", seenModule == 0x17 || main_module_index is 0x17, $"module {main_module_index:X2} seen {seenModule:X2}"));
        ZeldaRtl.RestoreState(start);
        Arrive(0x2c, 10, 12);
        Play(new() { new() { Op = "endgame" } }, 300, _ => Buttons.None);
        res.Add(("the end of the game: the ending begins", seenModule is 0x19 or 0x1a || main_module_index is 0x19 or 0x1a, $"module {main_module_index:X2} seen {seenModule:X2}"));
        ZeldaRtl.RestoreState(start);
        Arrive(0x2c, 10, 12);
        Play(new() { new() { Op = "gameover" } }, 400, _ => Buttons.None);
        res.Add(("game over: the game's game over", seenModule == 0x12 || main_module_index == 0x12, $"module {main_module_index:X2} seen {seenModule:X2}, health {link.Health}, state {link_player_handler_state}"));
        for (int f = 0; f < 200; f++) Frame(Buttons.None);
        ZeldaRtl.RestoreState(start);
        Game.Graphics.Grade.Fade = 1f;
        r.Use(new EventBook());
        r.Reset();
        return res;
    }
}
