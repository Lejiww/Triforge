using Avalonia.Controls;
using Avalonia.Interactivity;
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
/// The events with commands' test (<c>--scripts</c>, on a copy of the game data): an event made with the right button's
/// "New event with commands", its commands put in through RPG Maker's list and each command's window (a text,
/// choices with an item and a switch in the first answer, a self switch, a variable), a second page on its self switch,
/// a touch event and a coming-in event, the switches' names, a common event; saved and read back; then the book run by
/// the game's engine (MapEventRunner): Link put on the place, A pressed, the text and the answers read, the item held up,
/// the switch, variable and self switch set, the second page at work, the touch and the coming-in events done.
/// </summary>
internal static partial class SelfTest
{
    private static void Scripts(MainWindow w, string folder, Action<string> Log)
    {
        void Settle() { for (int i = 0; i < 20; i++) Pump(Task.Delay(20)); }
        var area = Find(w.Maps, MapKind.Area, 0x2c);
        w.Select(area); Pump(w.Open(area)); w.SetEventMode(true); Settle();
        var book = w.BookModel;

        // the names
        w.TestNameWindow = win => { win.Show(); win.TestName(1, "Talked to the sage"); win.TestName(2, "Got the rupees"); Dispatcher.UIThread.RunJobs(); win.TestOk(); };
        Pump(w.EditNames());
        w.TestNameWindow = null;
        // RPG Maker's switch selector: switch 3 chosen and named in place, a picture of it
        {
            var pick = new Triforge.Editor.Views.NamePickWindow("Switch", book.Switches, 3);
            pick.Show(); Settle();
            var name = pick.GetVisualDescendants().OfType<TextBox>().First(t => t.IsEffectivelyVisible);
            name.Text = "Opened the gate"; Dispatcher.UIThread.RunJobs();
            Snap(pick, Path.Combine(folder, "namepick.png"));
            pick.Close(); Settle();
            Log($"scripts: switch selector: switch 3 named \"{book.SwitchName(3)}\"");
        }
        // a common event: 3 rupees
        w.TestPropertiesWindow = win =>
        {
            win.Show();
            Press(win, "New");
            win.ShowTab(1); Dispatcher.UIThread.RunJobs();
            book.Common[0].Commands.Add(new EventCommand { Op = "rupees", N = new[] { 3 } });
            win.Accept();
        };
        Pump(w.EditCommonEvents());
        w.TestPropertiesWindow = null;
        Log($"scripts: switches {string.Join(", ", book.Switches)}; common events {book.Common.Count}");

        // the event: its commands through the list's Insert and each command's window
        var queue = new Queue<(string Op, Action<EventWindow> Set)>(new (string, Action<EventWindow>)[]
        {
            ("text", cw => { cw.GetVisualDescendants().OfType<TextBox>().First(t => t.Name != "CommandSearch").Text = "Hello [Name]![2]I have something[3]for you."; }),
            ("choices", cw => { cw.GetVisualDescendants().OfType<TextBox>().First(t => t.Name != "CommandSearch").Text = "Do you want it?\nYes please\nNo thanks"; }),
            ("item", cw => { }),
            ("switch", cw => { }),
            ("selfswitch", cw => { }),
            ("common", cw => { }),
            ("variable", cw => { }),
        });
        w.TestPickCommand = () => queue.Peek().Op;
        w.TestCommandWindow = cw => { cw.Show(); Dispatcher.UIThread.RunJobs(); var q = queue.Dequeue(); q.Set(cw); Dispatcher.UIThread.RunJobs(); Snap(cw, Path.Combine(folder, $"script_cmd_{q.Op}.png")); cw.TestOk(); };
        w.TestEventWindow = win => { try { MakeEvent(win); } catch (Exception e) { Log("scripts: the event window: " + e); win.Close(); } };
        void MakeEvent(EventWindow win)
        {
            win.Show();
            win.ShowTab(1); Dispatcher.UIThread.RunJobs();   // Page 1
            void Insert(int at)
            {
                win.UpdateLayout();
                var list = win.GetVisualDescendants().OfType<ListBox>().First();
                list.SelectedIndex = at;
                Press(win, "Insert...");
                for (int i = 0; i < 10; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(10)); }
            }
            // RPG Maker's way: a command goes above the line chosen
            Insert(0);    // text
            Insert(1);    // choices: 1 choices, 2 when 1, 3 when 2, 4 end
            Insert(3);    // item: the end of the first answer (above "When answer 2")
            Insert(4);    // switch: after the item, still in the first answer
            Insert(7);    // self switch after the block (0 text, 1 choices, 2 when, 3 item, 4 switch, 5 when, 6 end, 7 the list's end)
            Insert(7);    // the common event, above the self switch
            Insert(9);    // variable, at the end
            Snap(win, Path.Combine(folder, "script_page1.png"));
            // RPG Maker's Copy and Paste: the text copied at the end, then deleted again
            var cmdList = win.GetVisualDescendants().OfType<ListBox>().First();
            var page1 = book.Events.Last().Pages[0].Commands;
            int before = page1.Count;
            cmdList.SelectedIndex = 0; Press(win, "Copy");
            cmdList.SelectedIndex = page1.Count; Press(win, "Paste");
            int pasted = page1.Count;
            cmdList.SelectedIndex = page1.Count - 1; Press(win, "Delete");
            Log($"scripts: copy and paste: {before} -> {pasted} commands -> deleted: {page1.Count}");
            // Apply: the name shown on the map at once, the window still open
            var nameBox = win.GetVisualDescendants().OfType<TextBox>().First();
            nameBox.Text = "The sage";
            Dispatcher.UIThread.RunJobs();
            Press(win, "Apply");
            for (int i = 0; i < 10; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(10)); }
            Log($"scripts: Apply: on the map now \"{w.OpenEvents.FirstOrDefault(e => e.Kind == EventKind.Script)?.Title}\", the window open: {win.IsVisible}");
            win.ShowTab(0); Dispatcher.UIThread.RunJobs();
            Press(win, "New page");
            Dispatcher.UIThread.RunJobs();
            Snap(win, Path.Combine(folder, "script_page2.png"));
            win.TestOk();
        }
        int x = 16, y = 22;
        Pump(w.TestNewEvent(() => w.TestNewScript(x, y)));
        Settle();
        var ev = book.Events.Last();
        ev.Pages[1].SelfSwitch = "A";
        ev.Pages[1].Commands.Add(new EventCommand { Op = "text", T = "Take care!" });
        // switch 1 / variable 1 as the commands' first ones: the test reads them
        Log("scripts: page 1: " + string.Join(" | ", ev.Pages[0].Commands.Select(c => EventCommands.Describe(c, book))));
        // a touch event below, a coming-in event
        book.Events.Add(new ScriptEvent { Id = 90, Name = "Touch", Map = ev.Map, X = x, Y = y + 2, Pages = { new EventPage { Trigger = EventTrigger.Touch, Commands = { new EventCommand { Op = "rupees", N = new[] { 10 } } } } } });
        book.Events.Add(new ScriptEvent { Id = 91, Name = "Enter", Map = ev.Map, X = 0, Y = 0, Pages = { new EventPage { Trigger = EventTrigger.Enter, Commands = { new EventCommand { Op = "variable", N = new[] { 2, 2, 1, 0, 5, 0 } } } } } });
        w.TestEventWindow = null; w.TestPickCommand = null; w.TestCommandWindow = null;
        ev.Pages[0].Sprite = (int)SpriteId.LostOldMan;   // its look: drawn on the map
        Pump(w.Open(area)); w.SetEventMode(true); Settle();
        for (int i = 0; i < 40 && !w.MapGrid.Markers.Any(m => m.Picture != null); i++) Pump(Task.Delay(30));
        Log($"scripts: the event's sprite drawn on the map: {w.MapGrid.Markers.Any(m => m.Picture != null)}");
        Snap(w, Path.Combine(folder, "script_map.png"));
        Log($"scripts: marks on the map: {w.OpenEvents.Count(e => e.Kind == EventKind.Script)}");
        bool saved = w.Save();
        var back = EventBook.Beside(w.DataPath);
        Log($"scripts: saved {saved}; read back: {(back.ToJson() == book.ToJson() ? "the same book" : "DIFFERENT")} ({back.Events.Count} events)");

        // run by the game's engine
        var t = GameEngine.Run(() => RunBook(back));
        Pump(t);
        foreach (var line in t.Result) Log("scripts: run: " + line);
    }

    // the book played: Link put on the event's place, frames run with the runner as the game runs it
    private static List<string> RunBook(EventBook book)
    {
        var log = new List<string>();
        var r = MapEventRunner.Instance;
        r.Use(book);
        var ev = book.Events.First(e => e.Pages.Count == 2);
        Buttons prev = Buttons.None;
        void Frame(Buttons held)
        {
            var b = r.Filter(held, prev);
            prev = held;
            ZeldaRtl.RunFrame((int)b);
            r.AfterFrame();
            TextRegistry.Instance.AfterFrame();
        }
        // a place where Link walks (left and back), in the event's area
        foreach (var (tx, ty) in new[] { (10, 12), (20, 12), (8, 24), (24, 26), (12, 8), (6, 16) })
        {
            Game.World.ModWorlds.Warp(null, 0x2c, tx, ty);
            for (int f = 0; f < 300 && !(main_module_index == 9 && submodule_index == 0 && f > 20); f++) ZeldaRtl.RunFrame(0);
            link_player_handler_state = 0;
            int bx = link_x_coord;
            for (int f = 0; f < 12; f++) ZeldaRtl.RunFrame((int)Buttons.Left);
            int moved = bx - link_x_coord;
            for (int f = 0; f < 12; f++) ZeldaRtl.RunFrame((int)Buttons.Right);
            for (int f = 0; f < 12; f++) ZeldaRtl.RunFrame((int)Buttons.Down);
            if (moved > 4) { log.Add($"Link put at tile ({tx},{ty}): he walks"); break; }
        }
        for (int f = 0; f < 10; f++) Frame(Buttons.None);
        log.Add($"Link in {MapEventRunner.MapNow()}, the coming-in event: variable 2 = {r.Variable(2)}");
        // the events where Link faces (down) and two tiles further down, from his own tile
        var (cx, cy) = MapEventRunner.LinkCell(ev.Map);
        ev.X = cx; ev.Y = cy + 1;
        var touch = book.Events.First(e => e.Name == "Touch");
        touch.X = cx - 1; touch.Y = cy;
        r.Reset();
        r.Use(book);
        for (int f = 0; f < 4; f++) Frame(Buttons.None);
        int rupees = PlayerCharacter.Instance.Rupees;
        // A on the event: the text, the question, the first answer, the item, the switch, the self switch
        log.Add("before A: " + r.Where());
        Frame(Buttons.A);
        int opened = 0, f2 = 0;
        for (; f2 < 3000 && r.Busy; f2++)
        {
            if (main_module_index == 0x0e) opened++;
            Frame(f2 % 16 < 2 ? Buttons.A | Buttons.B : Buttons.None);
        }
        log.Add($"after A: {f2} frames, the text box open {opened} frames; answer {TextRegistry.Instance.LastChoice}; switch 1 {r.Switch(1)}, self switch A {r.SelfSwitch(ev.Map, ev.Id, 0)}, variable 1 = {r.Variable(1)}; rupees {rupees} -> {PlayerCharacter.Instance.Rupees} (the common event's 3, the item's)");
        // the second page now: its text
        Frame(Buttons.None);
        Frame(Buttons.A);
        int f3 = 0;
        for (; f3 < 1500 && r.Busy; f3++) Frame(f3 % 16 < 2 ? Buttons.A | Buttons.B : Buttons.None);
        log.Add($"A again (page 2: its self switch A): done in {f3} frames");
        // walking onto the touch event
        rupees = PlayerCharacter.Instance.Rupees;
        int y0 = link_y_coord;
        log.Add("before walking: " + r.Where() + $"; Link's state {link_player_handler_state}, module {main_module_index:X2}/{submodule_index:X2}, immobilized {flag_is_link_immobilized}, held up {link_pose_for_item}");
        int x0 = link_x_coord;
        for (int f = 0; f < 120 && PlayerCharacter.Instance.Rupees == rupees; f++) Frame(Buttons.Left);
        for (int f = 0; f < 30; f++) Frame(Buttons.None);
        log.Add($"walked left {x0 - link_x_coord} pixels onto the touch event: rupees {rupees} -> {PlayerCharacter.Instance.Rupees}");
        r.Reset();
        return log;
    }
}
