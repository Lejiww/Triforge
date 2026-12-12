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
/// <c>--eventbugs</c> (the plan's phase 6.A): each bug of the events found, done again and checked. In the editor: a page
/// copied and pasted (its commands with it), the fields that showed 0001 and kept 0 (a conditional branch on a variable,
/// a variable's operand, a common event's switch, "Link is in the map"), fewer answers asked before their commands go,
/// a value the list has not kept as it is, ids never given twice, an event with no page. In the game: a text left open
/// two minutes, everything started again out of play (the erased events, the buttons), a fade stopped halfway, break
/// after another loop, the queue of the map left, one parallel process an event, erase in a common event, a look with no
/// place among the game's sprites.
/// </summary>
internal static partial class SelfTest
{
    private static void EventBugs(MainWindow w, string folder, Action<string> Log)
    {
        int ok = 0, failed = 0;
        void Check(string what, bool good, string detail = "")
        {
            if (good) ok++; else failed++;
            Log($"eventbugs: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        void Settle() { for (int i = 0; i < 20; i++) Pump(Task.Delay(20)); }
        var area = Find(w.Maps, MapKind.Area, 0x2c);
        w.Select(area); Pump(w.Open(area)); Settle();
        var book = w.BookModel;

        // ---------------------------------------------------------------- ids never given twice
        var first = (ScriptRef)w.TestNewScript(3, 3);
        book.Events.RemoveAll(e => e.Id == first.Id);
        var second = (ScriptRef)w.TestNewScript(3, 3);
        Check("an event deleted then made again: a new id", second.Id != first.Id, $"{first.Id} then {second.Id}");
        var ev = book.Events.First(e => e.Id == second.Id);

        // ---------------------------------------------------------------- the event's window
        MapEvent Mark() { Pump(w.Open(area)); Settle(); return w.OpenEvents.First(e => e.Source is ScriptRef r && r.Id == ev.Id); }
        void InWindow(Action<EventWindow> act)
        {
            w.TestEventWindow = win =>
            {
                try { win.Show(); win.ShowTab(1); Dispatcher.UIThread.RunJobs(); act(win); }
                catch (Exception e) { Log("eventbugs: the event window: " + e); }
                win.TestOk();
            };
            Pump(w.EditEvent(Mark())); Settle();
            w.TestEventWindow = null;
        }
        ListBox Commands(EventWindow win) { win.UpdateLayout(); return win.GetVisualDescendants().OfType<ListBox>().First(); }
        void InsertCommand(EventWindow win, string op, Action<EventWindow> set)
        {
            w.TestPickCommand = () => op;
            w.TestCommandWindow = cw => { cw.Show(); Dispatcher.UIThread.RunJobs(); set(cw); Dispatcher.UIThread.RunJobs(); cw.TestOk(); };
            var list = Commands(win);
            list.SelectedIndex = list.ItemCount - 1;
            Press(win, "Insert...");
            for (int i = 0; i < 10; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(10)); }
            w.TestPickCommand = null; w.TestCommandWindow = null;
        }
        void Pick(EventWindow cw, int combo, int index)
        {
            cw.UpdateLayout();
            cw.GetVisualDescendants().OfType<ComboBox>().Where(c => c.IsEffectivelyVisible).ElementAt(combo).SelectedIndex = index;
            Dispatcher.UIThread.RunJobs();
        }

        // the fields: a branch on a variable, on the map; a variable's operand from a variable
        InWindow(win =>
        {
            InsertCommand(win, "if", cw => Pick(cw, 0, 1));           // Condition: Variable
            InsertCommand(win, "if", cw => Pick(cw, 0, 8));           // Condition: Link is in the map
            InsertCommand(win, "variable", cw => Pick(cw, 1, 1));     // Operand: a variable
        });
        var cmds = ev.Pages[0].Commands;
        var ifs = cmds.Where(c => c.Op == "if").ToList();
        var vr = cmds.FirstOrDefault(c => c.Op == "variable");
        Check("a branch on a variable: the variable shown is the one kept", ifs.Count == 2 && ifs[0].Arg(0) == 1 && ifs[0].Arg(1) == 1, ifs.Count > 0 ? string.Join(",", ifs[0].N) : "none");
        Check("a branch on the map Link is in: the map shown is the one kept", ifs.Count == 2 && ifs[1].Arg(0) == 8 && !string.IsNullOrEmpty(ifs[1].T), ifs.Count > 1 ? $"\"{ifs[1].T}\"" : "none");
        Check("a variable's operand from a variable: the one shown is kept", vr != null && vr.Arg(3) == 1 && vr.Arg(4) == 1, vr == null ? "none" : string.Join(",", vr.N));

        // a page copied, pasted: its commands with it
        int had = cmds.Count;
        InWindow(win => { win.ShowTab(0); Press(win, "Copy page"); Press(win, "Paste page"); });
        Check("a page copied and pasted: its commands with it", ev.Pages.Count == 2 && ev.Pages[1].Commands.Count == had && had > 0, $"{ev.Pages.Count} pages, {(ev.Pages.Count > 1 ? ev.Pages[1].Commands.Count : -1)} of {had} commands");

        // a value the list has not (a deleted common event): kept by OK without a change
        ev.Pages[0].Commands = new() { new EventCommand { Op = "common", N = new[] { 77 } } };
        InWindow(win =>
        {
            w.TestCommandWindow = cw => { cw.Show(); Dispatcher.UIThread.RunJobs(); cw.TestOk(); };
            var list = Commands(win); list.SelectedIndex = 0;
            Press(win, "Edit...");
            for (int i = 0; i < 10; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(10)); }
            w.TestCommandWindow = null;
        });
        Check("OK on a call to a deleted common event: still that one", ev.Pages[0].Commands[0].Arg(0) == 77, string.Join(",", ev.Pages[0].Commands[0].N));

        // three answers to two: asked first, kept when kept
        var choices = EventCommands.Make("choices");
        choices[0].T = "Which?\nOne\nTwo\nThree";
        choices.Insert(3, new EventCommand { Op = "when", N = new[] { 2 } });
        choices.Insert(4, new EventCommand { Op = "rupees", N = new[] { 5 } });
        choices.Insert(5, new EventCommand { Op = "rupees", N = new[] { 6 } });
        ev.Pages[0].Commands = choices;
        string asked = null;
        void ToTwo(int answer)
        {
            w.TestAnswer = t => { asked = t; return answer; };
            InWindow(win =>
            {
                w.TestCommandWindow = cw => { cw.Show(); Dispatcher.UIThread.RunJobs(); cw.GetVisualDescendants().OfType<TextBox>().Last().Text = "Which?\nOne\nTwo"; Dispatcher.UIThread.RunJobs(); cw.TestOk(); };
                var list = Commands(win); list.SelectedIndex = 0;
                Press(win, "Edit...");
                for (int i = 0; i < 10; i++) { Dispatcher.UIThread.RunJobs(); Pump(Task.Delay(10)); }
                w.TestCommandWindow = null;
            });
            w.TestAnswer = null;
        }
        ToTwo(1);
        Check("three answers to two: asked, \"Keep the answers\" keeps them", asked != null && ev.Pages[0].Commands.Count(c => c.Op == "rupees") == 2 && ev.Pages[0].Commands[0].T.Contains("Three"), asked ?? "not asked");
        asked = null;
        ToTwo(0);
        Check("three answers to two: \"Delete them\" deletes the third's commands", asked != null && ev.Pages[0].Commands.Count(c => c.Op == "rupees") == 0 && ev.Pages[0].Commands.Count(c => c.Op == "when") == 2);

        // a common event's switch: shown 0001, kept 0001
        w.TestPropertiesWindow = win =>
        {
            win.Show();
            Press(win, "New");
            win.UpdateLayout();
            Pick(win, 0, 1);   // Runs: autorun while the switch is on
            win.Accept();
        };
        Pump(w.EditCommonEvents());
        w.TestPropertiesWindow = null;
        var ce = book.Common.LastOrDefault();
        Check("a common event on its own: its switch shown is kept", ce != null && ce.Trigger == EventTrigger.Autorun && ce.Switch == 1, ce == null ? "none" : $"{ce.Trigger}, switch {ce.Switch}");
        int cid = ce?.Id ?? 0;
        book.Common.Remove(ce);
        w.TestPropertiesWindow = win => { win.Show(); Press(win, "New"); win.Accept(); };
        Pump(w.EditCommonEvents());
        w.TestPropertiesWindow = null;
        Check("a common event deleted then made again: a new id", book.Common.LastOrDefault()?.Id != cid, $"{cid} then {book.Common.LastOrDefault()?.Id}");

        // an event with no page (a file written by hand): read with one, its window opens
        var noPage = EventBook.FromJson("{ \"Events\": [ { \"Id\": 5, \"Map\": \"area:2C\", \"Pages\": [] } ] }");
        Check("an event read with no page: given one", noPage.Events[0].Pages.Count == 1);
        ev.Pages.Clear();
        bool opened = false;
        w.TestEventWindow = win => { opened = true; win.Show(); Dispatcher.UIThread.RunJobs(); win.TestOk(); };
        try { Pump(w.EditEvent(Mark())); } catch (Exception e) { Log("eventbugs: " + e.Message); }
        w.TestEventWindow = null;
        Check("an event with no page: its window opens (one page)", opened && ev.Pages.Count == 1);
        book.Events.Remove(ev);

        // ---------------------------------------------------------------- in the game
        var t = GameEngine.Run(() => RunBugs());
        Pump(t);
        foreach (var (what, good, detail) in t.Result) Check(what, good, detail);
        Log($"eventbugs: {ok} OK, {failed} FAILED");
    }

    // the runner's bugs, each played: Link put in Link's House's area, the frames run as the game runs them
    private static List<(string, bool, string)> RunBugs()
    {
        var res = new List<(string, bool, string)>();
        var r = MapEventRunner.Instance;
        Buttons prev = Buttons.None;
        void Frame(Buttons held)
        {
            var b = r.Filter(held, prev);
            prev = held;
            ZeldaRtl.RunFrame((int)b);
            r.AfterFrame();
            TextRegistry.Instance.AfterFrame();
        }
        void Close(int most = 1500) { for (int f = 0; f < most && r.Busy; f++) Frame(f % 16 < 2 ? Buttons.A | Buttons.B : Buttons.None); }
        // Link where he walks
        (int X, int Y) PutLink()
        {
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
                if (moved > 4) break;
            }
            return MapEventRunner.LinkCell("area:2C");
        }
        EventCommand C(string op, params int[] n) => new() { Op = op, N = n };
        ScriptEvent E(int id, int x, int y, params EventPage[] pages) => new() { Id = id, Name = $"E{id}", Map = "area:2C", X = x, Y = y, Pages = pages.ToList() };
        void Play(EventBook b) { r.Reset(); r.Use(b); for (int f = 0; f < 4; f++) Frame(Buttons.None); }

        var (cx, cy) = PutLink();

        // a text left open two minutes: the event still at work, done when it closes, and it starts again
        {
            var b = new EventBook { Events = { E(1, cx, cy + 1, new EventPage { Commands = { new EventCommand { Op = "text", T = "Read me slowly." }, C("variable", 20, 20, 1, 0, 1, 0) } }) } };
            Play(b);
            int v0 = r.Variable(20);
            Frame(Buttons.A);
            for (int f = 0; f < 7300; f++) Frame(Buttons.None);
            bool still = r.Busy && main_module_index == 0x0e;
            Close();
            Frame(Buttons.None); for (int f = 0; f < 100; f++) Frame(Buttons.None);
            Frame(Buttons.A); Close();
            res.Add(("a text open two minutes: the event still at work, then done, then again", still && r.Variable(20) == v0 + 2, $"still {still}, variable 20: {v0} -> {r.Variable(20)}"));
        }

        // out of play: an erased event back, the buttons never held back there, the screen shown again
        {
            var b = new EventBook { Events = { E(2, cx, cy + 1, new EventPage { Commands = { C("variable", 21, 21, 1, 0, 1, 0), C("erase") } }),
                E(3, 0, 0, new EventPage { Trigger = EventTrigger.Parallel, Commands = { C("fade", 0, 600) } }) } };
            Play(b);
            Frame(Buttons.A); Close();
            int v = r.Variable(21);
            Frame(Buttons.None); Frame(Buttons.A); Close();
            bool erased = r.Variable(21) == v;
            for (int f = 0; f < 60; f++) Frame(Buttons.None);
            float mid = Game.Graphics.Grade.Fade;
            // the title (Link dead, a file chosen...): as the game does it, one frame there
            byte m = main_module_index;
            main_module_index = 0x12;
            r.AfterFrame();
            var through = r.Filter(Buttons.A, Buttons.None);
            float shown = Game.Graphics.Grade.Fade;
            main_module_index = m;
            b.Events.RemoveAll(e => e.Id == 3);
            for (int f = 0; f < 4; f++) Frame(Buttons.None);
            Frame(Buttons.A); Close();
            res.Add(("an erased event: erased until out of play, then back", erased && r.Variable(21) == v + 1, $"variable 21: {v} -> {r.Variable(21)}"));
            res.Add(("a fade halfway, out of play: the screen shown again", mid < 0.99f && mid > 0.01f && shown == 1f, $"{mid:0.00} -> {shown:0.00}"));
            res.Add(("out of play: the buttons go through", through == Buttons.A, ""));
        }

        // break after another loop: out of its own loop, not back into the first
        {
            var b = new EventBook { Events = { E(4, 0, 0,
                new EventPage { Trigger = EventTrigger.Autorun, Commands = { C("loop"), C("break"), C("end"), C("loop"), C("if", 2, 0, 0, 0), C("break"), C("else"), C("end"), C("end"), C("variable", 22, 22, 1, 0, 1, 0), C("selfswitch", 0, 1) } },
                new EventPage { SelfSwitch = "A" }) } };
            int v = r.Variable(22);
            Play(b);
            for (int f = 0; f < 60 && r.Busy; f++) Frame(Buttons.None);
            res.Add(("break in a branch after another loop: out of its loop", !r.Busy && r.Variable(22) == v + 1, $"busy {r.Busy}, variable 22: {v} -> {r.Variable(22)}"));
        }

        // one parallel process an event: the old page's stops when the page changes
        {
            var b = new EventBook { Events = { E(5, 0, 0,
                new EventPage { Trigger = EventTrigger.Parallel, Commands = { C("loop"), C("variable", 23, 23, 1, 0, 1, 0), C("wait", 1), C("end") } },
                new EventPage { Switch1 = 30, Trigger = EventTrigger.Parallel, Commands = { C("loop"), C("variable", 24, 24, 1, 0, 1, 0), C("wait", 1), C("end") } }) } };
            r.SetSwitch(30, false);
            Play(b);
            for (int f = 0; f < 20; f++) Frame(Buttons.None);
            r.SetSwitch(30, true);
            for (int f = 0; f < 4; f++) Frame(Buttons.None);
            int a = r.Variable(23), c2 = r.Variable(24);
            for (int f = 0; f < 30; f++) Frame(Buttons.None);
            res.Add(("a page changed: its old parallel process stops", r.Variable(23) == a && r.Variable(24) > c2, $"page 1's {a} -> {r.Variable(23)}, page 2's {c2} -> {r.Variable(24)}"));
            r.SetSwitch(30, false);
        }

        // erase in a common event: the caller stops too
        {
            var b = new EventBook { Common = { new CommonEvent { Id = 1, Commands = { C("erase") } } },
                Events = { E(6, cx, cy + 1, new EventPage { Commands = { C("common", 1), C("variable", 25, 25, 1, 0, 1, 0) } }) } };
            int v = r.Variable(25);
            Play(b);
            Frame(Buttons.A); Close();
            res.Add(("erase in a common event: the caller stops", r.Variable(25) == v, $"variable 25: {v} -> {r.Variable(25)}"));
        }

        // the queue of the map left: what waited its turn there never runs in the next one
        {
            var b = new EventBook { Events = {
                E(7, 0, 0, new EventPage { Trigger = EventTrigger.Enter, Commands = { C("transfer", 0, 0x18, 20, 20) } }),
                E(8, 1, 0, new EventPage { Trigger = EventTrigger.Enter, Commands = { C("variable", 26, 26, 1, 0, 1, 0) } }) } };
            int v = r.Variable(26);
            Play(b);
            for (int f = 0; f < 600 && (r.Busy || MapEventRunner.MapNow() == "area:2C"); f++) Frame(Buttons.None);
            for (int f = 0; f < 60; f++) Frame(Buttons.None);
            res.Add(("the map left: what waited there does not run in the next one", r.Variable(26) == v && MapEventRunner.MapNow() == "area:18", $"in {MapEventRunner.MapNow()}, variable 26: {v} -> {r.Variable(26)}"));
            r.Reset();
            (cx, cy) = PutLink();
        }

        // a look with no place among the game's sprites: walking onto its tile still starts it
        {
            var b = new EventBook { Events = { E(9, cx - 1, cy, new EventPage { Trigger = EventTrigger.Touch, Sprite = (int)SpriteId.LostOldMan, Commands = { C("variable", 27, 27, 1, 0, 1, 0) } }) } };
            int v = r.Variable(27);
            // every slot taken (as a crowded place: none left for its look)
            var keep = new (byte S, byte T)[16];
            for (int k = 0; k < 16; k++) { keep[k] = (sprite_state[k], sprite_type[k]); if (sprite_state[k] == 0) { sprite_state[k] = 9; sprite_type[k] = 0x0b; sprite_pause[k] = 1; } }
            Play(b);
            bool none = r.Where().Contains("E9");
            for (int f = 0; f < 60 && r.Variable(27) == v; f++) Frame(Buttons.Left);
            Close();
            for (int k = 0; k < 16; k++) (sprite_state[k], sprite_type[k], sprite_pause[k]) = (keep[k].S, keep[k].T, (byte)0);
            res.Add(("a look with no place: Link walking onto its tile starts it", r.Variable(27) == v + 1, $"variable 27: {v} -> {r.Variable(27)}{(none ? "" : " (not seen)")}"));
        }
        r.Reset();
        return res;
    }
}
